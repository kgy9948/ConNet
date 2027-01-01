// 앱이 왜 닫혔는지: 기기가 적어 둔 까닭(앱 오류 · 엔진 오류 · 응답 없음 · 메모리)과 그때 하던 일. 이 기기 안에만 있고 주소는 적지 않음
package com.namulabs.connet

import android.app.ActivityManager
import android.app.ApplicationExitInfo
import android.os.Build
import com.namulabs.connet.filter.Psl
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.io.InputStream
import java.util.Locale

/** 하던 일의 낱말들. 파일에 이어 둔 메모리라, 엔진이 앱을 통째로 끝내도 남음 */
class Steps(f: File) {
    private val n = 40; private val w = 48; private var at = 0; private var last = 0L; val old: String
    private val b = java.io.RandomAccessFile(f, "rw").use { r -> if (r.length() != (n * w).toLong()) r.setLength((n * w).toLong()); r.channel.map(java.nio.channels.FileChannel.MapMode.READ_WRITE, 0, (n * w).toLong()) }
    private fun read(): String { val l = ArrayList<Pair<Long, String>>(); for (i in 0 until n) { val a = ByteArray(w); b.position(i * w); b.get(a); val s = String(a, Charsets.US_ASCII).trim(' ', '\u0000'); s.substringBefore(' ').toLongOrNull()?.let { l.add(it to s.substringAfter(' ', "")) } }; l.sortBy { it.first }; return l.joinToString(" · ") { "-" + ((l.last().first - it.first) / 100 / 10.0) + "s " + it.second } }
    init { old = read(); b.position(0); b.put(ByteArray(n * w) { 32 }) }
    @Synchronized fun now() = read()
    @Synchronized fun add(s: String) { val a = ByteArray(w) { 32 }; last = maxOf(System.currentTimeMillis(), last + 1); val x = ("$last $s").toByteArray(Charsets.US_ASCII); System.arraycopy(x, 0, a, 0, minOf(x.size, w)); b.position(at * w); b.put(a); at = (at + 1) % n }
}

object Ends {
    /** time 때 · why 갈래 · text 기기가 적은 말 · trace 머리 · did 하던 일 · app, view 그때의 판 */
    class End(val time: Long, val why: String, val front: Boolean, val text: String, val trace: String, val did: String, val app: String, val view: String) {
        fun json(): JSONObject = JSONObject().put("t", time).put("y", why).put("f", front).put("x", text).put("s", trace).put("d", did).put("a", app).put("v", view)
        val bad get() = front && why in BAD
        fun all() = "${stamp(time)}  $why${if (front) "" else " (background)"}  ConNet $app  WebView $view\n  $text\n" + (if (did.isEmpty()) "" else "  steps: $did\n") + (if (trace.isEmpty()) "" else trace.trimEnd().prependIndent("    ") + "\n")
    }
    private val BAD = setOf("java", "native", "anr", "memory", "limit", "resource", "signal", "engine-gone")
    @Volatile var list: List<End> = emptyList(); private set; /** 지난번에 쓰다가 닫힌 까닭. 한 번만 알림 */ var fresh: End? = null; @Volatile private var steps: Steps? = null; private var died = false
    private val f get() = File(App.dir, "ends.json"); private val going get() = File(App.dir, "going.json"); private val sp by lazy { App.ctx.getSharedPreferences("ends", 0) }
    fun stamp(t: Long): String = java.text.SimpleDateFormat("yyyy-MM-dd HH:mm:ss", Locale.US).format(java.util.Date(t))
    /** 지금 하는 일 (낱말만. 주소 · 이름은 넣지 말 것) */ fun step(s: String) { runCatching { steps?.add(s) } }
    fun why(y: String) = when (y) { "java" -> T("앱 안의 오류", "An error inside the app"); "native" -> T("페이지 엔진(WebView)이나 기기 코드의 오류", "A fault in the page engine (WebView) or device code"); "anr" -> T("앱이 오래 대답하지 않음", "The app did not respond"); "memory" -> T("기기의 메모리가 모자람", "The device ran out of memory"); "limit" -> T("앱 하나가 쓸 수 있는 메모리를 넘음", "Over the memory limit for one app"); "resource" -> T("기기가 지나친 사용으로 보고 끝냄", "Stopped by the device for using too much"); "signal" -> T("기기가 갑자기 끝냄", "Stopped suddenly by the device"); "engine-gone" -> T("페이지 엔진(WebView)이 바뀌거나 사라짐", "The page engine (WebView) was updated or went away"); else -> T("기기나 사용자가 닫음", "Closed by the device or by you") }

    /** 켤 때 한 번: 지난번의 까닭을 읽어 둠 */
    fun open() {
        list = runCatching { val a = JSONArray(f.readText()); (0 until a.length()).map { a.getJSONObject(it).let { o -> End(o.getLong("t"), o.getString("y"), o.optBoolean("f"), o.optString("x"), o.optString("s"), o.optString("d"), o.optString("a"), o.optString("v")) } } }.getOrDefault(emptyList())
        val app = sp.getString("app", "?")!!; val view = sp.getString("view", "?")!!; runCatching { steps = Steps(File(App.dir, "steps.bin")) }; val did = steps?.old.orEmpty(); val since = sp.getLong("seen", 0L); val now = ArrayList<End>()
        if (Build.VERSION.SDK_INT >= 30) runCatching { val am = App.ctx.getSystemService(ActivityManager::class.java); val l = am.getHistoricalProcessExitReasons(App.ctx.packageName, 0, 16).filter { it.processName == App.ctx.packageName && it.timestamp > since }.sortedBy { it.timestamp }
            l.forEachIndexed { i, x -> now.add(End(x.timestamp, kind(x), x.importance <= ActivityManager.RunningAppProcessInfo.IMPORTANCE_VISIBLE || i == l.size - 1 && did.lastIndexOf(" front") > did.lastIndexOf(" back"), clean("reason ${x.reason} status ${x.status} importance ${x.importance} rss ${x.rss / 1024} MB ${x.description.orEmpty()}"), runCatching { trace(x) }.getOrElse { "no trace: ${it.javaClass.simpleName}" }, if (i == l.size - 1) did else "", app, view)) } }.onFailure { Log.w("ends $it") }
        // 우리가 직접 적어 둔 앱 오류에는 까닭이 더 자세함
        val mine = list.filter { it.time > since && it.why == "java" }; val add = now.filter { x -> !(x.why == "java" && mine.any { kotlin.math.abs(it.time - x.time) < 10_000 }) }; // 이 기록이 처음 생긴 판에서는, 기기가 전부터 적어 둔 것에서 찾음 (앞 판에서 갑자기 닫힌 까닭)
        fresh = (if (since == 0L) now.filter { it.bad && System.currentTimeMillis() - it.time < 14 * 86_400_000L } else now + mine).maxByOrNull { it.time }?.takeIf { it.bad }?.let { x -> mine.lastOrNull { x.why == "java" } ?: x }
        list = (list + add).sortedBy { it.time }.takeLast(12); val seen = (now + mine).maxOfOrNull { it.time } ?: since; if (add.isNotEmpty()) save()
        val v = runCatching { androidx.webkit.WebViewCompat.getCurrentWebViewPackage(App.ctx)?.let { "${it.versionName} ${it.packageName}" } }.getOrNull() ?: "?"; sp.edit().putString("app", BuildConfig.VERSION_NAME).putString("view", v).putLong("seen", seen).apply(); for (x in add) Log.w("last end: ${x.why} ${x.text}")
    }
    private fun save() { val a = JSONArray(list.map { it.json() }).toString(); runCatching { val t = File(f.path + ".tmp"); t.writeText(a); t.renameTo(f) } }
    /** 앱 안의 오류: 끝나기 전에 바로 적음 */
    fun crash(thread: String, e: Throwable) { if (died) return; died = true; runCatching { val s = StringBuilder(); var x: Throwable? = e; var n = 0; while (x != null && n++ < 4) { s.append(if (n > 1) "caused by " else "").append(x.javaClass.name).append(": ").append(clean(x.message.orEmpty().take(300))).append('\n'); x.stackTrace.take(18).forEach { s.append("  at ").append(it).append('\n') }; x = x.cause }
        list = (list + End(System.currentTimeMillis(), "java", Browser.act?.shown == true, "thread $thread", s.toString(), steps?.now().orEmpty(), BuildConfig.VERSION_NAME, sp.getString("view", "?")!!)).takeLast(12); save() } }
    @Suppress("NewApi")
    private fun kind(x: ApplicationExitInfo) = if (x.reason == 17 || x.description.orEmpty().contains("MemoryLimiter")) "limit" else when (x.reason) { ApplicationExitInfo.REASON_CRASH -> "java"; ApplicationExitInfo.REASON_CRASH_NATIVE -> "native"; ApplicationExitInfo.REASON_ANR -> "anr"; ApplicationExitInfo.REASON_LOW_MEMORY -> "memory"; ApplicationExitInfo.REASON_EXCESSIVE_RESOURCE_USAGE -> "resource"; ApplicationExitInfo.REASON_SIGNALED -> if (x.status == 9 && x.importance > 125) "closed" else "signal"; ApplicationExitInfo.REASON_DEPENDENCY_DIED -> "engine-gone"; else -> "closed" }
    @Suppress("NewApi")
    private fun trace(x: ApplicationExitInfo): String { val i = x.traceInputStream ?: return ""; val b = i.use { Boards.all(it, 6_000_000) } ?: return "(trace too large)"; return if (x.reason == ApplicationExitInfo.REASON_CRASH_NATIVE) Tomb.head(b) else anr(String(b)) }
    /** 응답 없음: 화면을 맡은 줄이 서 있던 곳 */
    fun anr(s: String): String { val l = s.lineSequence().dropWhile { !it.startsWith("\"main\"") }.takeWhile { it.isNotBlank() }.filter { !it.trimStart().startsWith("|") || "state=" in it }.toList(); return clean((s.lineSequence().filter { it.startsWith("Subject:") }.take(1) + l.take(45)).joinToString("\n") { it.trim().take(200) }) }

    private val URL = Regex("[a-zA-Z][a-zA-Z0-9+.-]{1,20}:/{1,3}[^\\s\"'<>)]+"); private val MAIL = Regex("[\\w.+-]+@[\\w-]+\\.[\\w.]+"); private val HOST = Regex("(?<![\\w./$-])(?:[a-z0-9_-]+\\.)+([a-z]{2,24})(?![\\w.(-])"); private val CODE = setOf("com", "org", "net", "java", "javax", "kotlin", "kotlinx", "android", "androidx", "dalvik", "libcore", "sun", "jdk", "base", "split"); private val FILES = setOf("so", "apk", "java", "kt", "art", "oat", "jar", "dex", "cc", "h", "vdex", "odex", "js", "pb")
    /** 주소 · 메일 · 사이트 이름을 지움 (코드와 파일의 이름은 남김) */
    fun clean(s: String) = s.replace(URL, "(address)").replace(MAIL, "(mail)").replace(HOST) { m -> if (m.value.substringBefore('.') in CODE || m.groupValues[1] in FILES || !Psl.isTld(m.groupValues[1])) m.value else "(site)" }
    fun text() = list.reversed().joinToString("\n") { it.all() }

    // ── 열려던 주소: 여는 사이에 앱이 닫히면 잃지 않게. 저절로 열지는 않고 물어봄 (열자마자 닫히는 페이지가 되풀이되지 않게) ──
    private var wrote = ""
    fun going(t: Tab, u: String) { if (t.hidden || t !== Browser.cur && t.parent != Browser.cur?.id || !com.namulabs.connet.filter.Urls.isWeb(u) || u.length > 8000 || u == wrote) return; wrote = u; App.bg.execute { App.write(going, JSONObject().put("u", u).put("i", t.id).put("t", System.currentTimeMillis()).toString()) } }
    fun there() { if (wrote.isEmpty()) return; wrote = ""; App.bg.execute { going.delete() } }
    /** 지난번에 열다가 만 주소 (한 번만) */
    fun lost(): Pair<String, String>? { val r = runCatching { JSONObject(going.readText()).let { it.getString("u") to it.optString("i") } }.getOrNull(); going.delete(); return r }
    /** 이 판에서 엔진의 오류로 하루 안에 거듭 닫혔는가 (앞 판의 것은 이미 고쳤을 수 있음) */
    val often get() = list.count { it.bad && it.why == "native" && it.app == BuildConfig.VERSION_NAME && System.currentTimeMillis() - it.time < 86_400_000 } >= 2

    /** 켠 뒤 한 번: 갑자기 닫혔으면 까닭과 할 수 있는 일 */
    fun tell(a: MainActivity, report: () -> Unit) {
        val x = fresh ?: run { lost(); return }; fresh = null; val u = lost(); val past = x.app != BuildConfig.VERSION_NAME; val plain = !past && x.why == "native" && !Opts.on("engine.plain"); if (plain && often) Opts.set("engine.plain", true); val on = plain && often
        val host = u?.first?.let { com.namulabs.connet.filter.Urls.host(it) }.orEmpty(); val items = ArrayList<Pair<String, String>>(); if (host.isNotEmpty()) items.add("open" to T("열려던 페이지 열기: ", "Open the page you were going to: ") + host); if (plain && !on) items.add("plain" to T("엔진 부담 줄이기 켜기", "Turn on Lighter engine use")); items.add("report" to T("기록을 메일로 보내기", "Send the record by mail"))
        Ui.ask(Ask.Pick(null, T("지난번에 앱이 갑자기 닫혔습니다", "The app closed suddenly last time"), T("까닭: ", "Reason: ") + why(x.why) + "." + (if (on) T(" 되풀이되어 '엔진 부담 줄이기'를 켰습니다. 설정 > 메모리와 속도에서 끌 수 있습니다.", " It happened again, so Lighter engine use was turned on. You can turn it off in Settings > Memory and speed.") else "") + (if (past) T(" 업데이트하기 전에 있었던 일이라 이미 고쳐졌을 수 있습니다.", " This was before the update, so it may already be fixed.") else "") + T(" 기록에는 방문한 주소가 들어가지 않습니다.", " The record contains no visited addresses."), items) { k ->
            when (k) { "open" -> { val t = Browser.tab(u!!.second) ?: Browser.cur; if (t != null) { if (t !== Browser.cur) Browser.select(t); t.load(u.first, how = "link") } }; "plain" -> { Opts.set("engine.plain", true); for (t in Browser.tabs) if (t !== Browser.cur) t.unload(); Browser.cur?.let { it.unload(); it.wake() } }; "report" -> report() } })
    }
}

/** 기기가 남긴 기계어 오류 기록(tombstone.proto)에서 머리만: 신호 · 까닭 · 죽은 줄의 부른 차례 */
object Tomb {
    private class P(val b: ByteArray, var p: Int = 0, val e: Int = b.size) {
        fun v(): Long { var r = 0L; var s = 0; while (p < e && s < 64) { val x = b[p++].toLong(); r = r or ((x and 127) shl s); if (x and 128 == 0L) break; s += 7 }; return r }
        /** 칸마다: 번호, 값(정수) 또는 안쪽 */
        inline fun each(f: (Int, Long, P?) -> Unit) { while (p < e) { val k = v().toInt(); when (k and 7) { 0 -> f(k ushr 3, v(), null); 2 -> { val n = v().toInt(); if (n < 0 || p + n > e) return; f(k ushr 3, 0, P(b, p, p + n)); p += n }; 1 -> p += 8; 5 -> p += 4; else -> return } } }
        fun s() = String(b, p, e - p)
    }
    fun head(b: ByteArray): String = runCatching {
        var tid = -1L; var sig = ""; var abort = ""; val why = ArrayList<String>(); val th = HashMap<Long, P>()
        P(b).each { k, v, x -> when (k) { 6 -> tid = v; 10 -> { var n = ""; var c = ""; var a = ""; x?.each { i, w, y -> when (i) { 2 -> n = y?.s().orEmpty(); 4 -> c = y?.s().orEmpty(); 9 -> a = " addr 0x" + w.toString(16) } }; sig = "$n $c$a" }; 14 -> abort = x?.s().orEmpty(); 15 -> x?.each { i, _, y -> if (i == 1) why.add(y?.s().orEmpty()) }; 16 -> { var id = 0L; var t: P? = null; x?.each { i, w, y -> if (i == 1) id = w else if (i == 2) t = y }; t?.let { th[id] = it } } } }
        val o = StringBuilder("$sig\n"); if (abort.isNotEmpty()) o.append("abort: ").append(Ends.clean(abort.take(600))).append('\n'); for (x in why.take(3)) o.append("cause: ").append(Ends.clean(x.take(200))).append('\n'); var n = 0; val ids = LinkedHashSet<String>()
        th[tid]?.each { k, v, x -> if (k == 2) o.append("thread ").append(x?.s()).append(if (tid == 0L) "" else "").append('\n') else if (k == 4 && n < 32) { var pc = 0L; var fn = ""; var off = 0L; var file = ""; var id = ""; x?.each { i, w, y -> when (i) { 1 -> pc = w; 4 -> fn = y?.s().orEmpty(); 5 -> off = w; 6 -> file = y?.s().orEmpty(); 8 -> id = y?.s().orEmpty() } }; val m = file.substringAfterLast('/'); if (id.isNotEmpty() && ids.size < 4) ids.add("$m $id"); o.append("#%02d %x %s%s\n".format(n++, pc, m, if (fn.isEmpty()) "" else " ($fn+$off)")) } }
        for (x in ids) o.append("build ").append(x).append('\n'); o.toString()
    }.getOrElse { "unreadable: ${it.javaClass.simpleName}" }
}
