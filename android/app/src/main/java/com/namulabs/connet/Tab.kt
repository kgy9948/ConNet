// 탭 하나: 주소 · 제목 · 그림 · 상태는 늘 있고, 페이지 틀(PageView)은 보고 있거나 쉬는 동안만 있음
package com.namulabs.connet

import android.graphics.Bitmap
import android.os.Bundle
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableLongStateOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import com.namulabs.connet.filter.Psl
import com.namulabs.connet.filter.Urls
import java.io.File

/** 페이지 하나에서 막은 것과 요청 기록. 뒤로 가면 그 페이지의 것이 그대로 돌아옴 */
class Tally(@Volatile var begun: Boolean = false) {
    val hosts = java.util.concurrent.ConcurrentHashMap<String, Int>(); val n = java.util.concurrent.atomic.AtomicInteger(); private val rows = ArrayDeque<Row>(); var mem = 0
    fun hit(h: String) { hosts.merge(h, 1, Int::plus); n.incrementAndGet() }
    fun log(r: Row) = synchronized(rows) { rows.addLast(r); if (rows.size > 500) rows.removeFirst() }
    fun rows(): List<Row> = synchronized(rows) { rows.toList() }
}
enum class Mode { NORMAL, PRIVATE, TEMP }
/** 화면에 보일 오류. kind: net · dns · offline · ssl · http(암호화 안 됨) · danger · blocked · crash */
class PageError(val kind: String, val url: String, val detail: String = "", val go: (() -> Unit)? = null, val back: (() -> Unit)? = null, /** 다시 알리지 않고 열기 */ val keep: (() -> Unit)? = null, val title: String? = null)

class Tab(val id: String = java.util.UUID.randomUUID().toString().replace("-", "").take(12), val mode: Mode = Mode.NORMAL, val box: String = "", private val jar: String = "") {
    var url by mutableStateOf(""); var title by mutableStateOf(""); var icon by mutableStateOf<Bitmap?>(null); var progress by mutableIntStateOf(100); var group by mutableStateOf(""); var pinned by mutableStateOf(false)
    var error by mutableStateOf<PageError?>(null); var canBack by mutableStateOf(false); var canForward by mutableStateOf(false); var blocked by mutableIntStateOf(0); var sound by mutableStateOf(false); var video = false; var muted by mutableStateOf(false)
    var web by mutableStateOf<PageView?>(null); var resting by mutableStateOf(false); var tint by mutableIntStateOf(0); var picVer by mutableIntStateOf(0); var reader by mutableStateOf(false)
    var state: ByteArray? = null; var parent: String? = null; var used = System.currentTimeMillis(); var dirty = false; var keep = false; var mem = 0; var memRes = 0; var memHeap = 0; var loadedAt = 0L; var fromApp = false; var savedY = 0
    /** 고친 모습 대신 원래 모습 보기 (페이지를 떠날 때까지) */ var fixOff by mutableStateOf(false); var newDoc = false; /** 열린 뒤 표시할 바뀐 줄 */ var marks: List<String>? = null; /** 열린 뒤 갈 자리 · 보일 쪽지 */ var goal: org.json.JSONObject? = null; var pinShow: String? = null
    // 보안 위험: 이번만 연 것 · 이 탭에서만 기억하는 것(개인 · 임시 탭) · 지금 보이는 페이지를 연 허용
    @Volatile var once: Risk? = null; val allowed: Risks by lazy { if (hidden) Risks() else Risks.kept }; var unsafe by mutableStateOf<Risk?>(null); @Volatile var going = ""
    /** 임시 탭이 스스로 닫히는 때: 0 = 다른 탭으로 간 뒤, -1 = 직접 닫을 때까지, 그 밖 = 그 시각 */ var until by mutableLongStateOf(0L)
    // 방문 경로
    val way = Way(); var how = "link"; var stepping = false; private var sizeWas = 0; private var atWas = 0
    fun stepping() { stepping = true }
    fun walked(v: PageView, u: String, s: String, reload: Boolean) {
        val l = v.copyBackForwardList(); val i = l.currentIndex; val n = l.size; val soft = !newDoc; val k = when { stepping || reload || i < atWas || i != atWas && n == sizeWas && i < n - 1 -> "hist"; how == "typed" -> "typed"; i == atWas && n == sizeWas && n in 1..49 -> if (soft) "" else "moved"; else -> "link" }
        stepping = false; atWas = i; sizeWas = n; how = "link"; if (k.isEmpty()) return
        // 주소만 바꾸며 옮겨 가는 곳은 1초 머물렀을 때만 한 걸음으로
        if (soft && k == "link") App.main.postDelayed({ if (url == u && web === v) Trail.came(this, u, title, k) }, 1000) else Trail.came(this, u, s, k)
    }
    // 배경 줄에서 읽는 값
    @Volatile var pageHost = ""; @Volatile var cfg = SiteCfg("", true, "std", true, true, "try", "std"); @Volatile var passHost = ""; @Volatile var trusted = false
    val console = ArrayDeque<Triple<Int, String, String>>()
    /** 암호화 연결로 바꿔 본 주소 (안 되면 원래 주소로) */
    var upgraded: String? = null; var typed = false
    /** 유튜브에서 알려 온 지금 동영상 */ var yt: Yt.Seen? = null
    /** 이때까지 여는 페이지는 누르지 않아도 재생 (강제 우회로 다시 열 때) */ var playOnce = 0L
    /** 페이지 안의 소리 · 동영상 (틀마다 하나) */ val media = LinkedHashMap<String, Playing>()
    fun lead(): Playing? = media.values.filter { it.on }.maxByOrNull { it.at } ?: media.values.maxByOrNull { it.at }
    val start get() = url.isEmpty() && error == null
    /** 가려고 했지만 아직 열리지 않은 주소: 사이트가 대답할 때까지, 멈춰도 보여 줌 */
    /** 친 주소가 도착할 때까지 */ @Volatile var trip: Trip? = null
    var aim by mutableStateOf(""); val addr get() = if (aim.isEmpty() || error != null) url else aim
    val host get() = Urls.host(url); val site get() = Psl.site(host); val hidden get() = mode != Mode.NORMAL
    val name: String get() = title.ifBlank { if (url.isEmpty()) T("새 탭", "New tab") else Urls.pretty(url) }
    /** 저장 공간 이름. 임시 탭이 연 새 창은 같은 공간을 씀 */
    val profile: String get() = when { mode == Mode.PRIVATE -> Profiles.priv; mode == Mode.TEMP -> "temp-" + jar.ifEmpty { id }; box.isNotEmpty() -> "box-$box"; else -> "" }
    // 새 문서의 요청은 '페이지가 시작했다'는 신호보다 먼저 떠나므로, 셈은 문서를 달라고 할 때(배경 줄) 새로 시작함
    @Volatile private var tally = Tally(); @Volatile private var before: Tally? = null; private val old = HashMap<Int, Tally>(); private var at = 0; private var here = tally; @Volatile private var posted = false
    val hosts get() = tally.hosts
    fun hit(h: String) { tally.hit(h); if (!posted) { posted = true; App.main.postDelayed({ posted = false; blocked = tally.n.get() }, 200) } }
    fun log(r: Row) = tally.log(r)
    fun rows(): List<Row> = tally.rows()
    fun begin() { if (!tally.begun) before = tally; tally = Tally(true) }
    /** 달라고 한 것이 문서가 아니라 파일이었음: 보던 페이지의 셈으로 되돌림 */
    fun notPage() { val b = before ?: return; if (tally.begun) { tally = b; before = null } }
    fun fresh() { val c = tally; if (c.begun) c.begun = false else tally = Tally(); before = null; blocked = tally.n.get() }
    /** 기록의 자리가 바뀜 (새 문서든 같은 문서 안이든) */
    fun stepped(i: Int) { if (i != at) { here.mem = mem; old[at] = here; old.keys.removeAll { it > maxOf(i, at) + 20 || it < i - 60 }; at = i }; here = tally }
    /** 남겨 둔 페이지가 그대로 돌아옴 */
    fun kept() { old[at]?.let { tally = it; here = it; blocked = it.n.get(); mem = it.mem } }
    /** 앞뒤로 남겨 둔 페이지가 쓰는 메모리 어림 */
    fun keptMem(): Int { val n = Browser.keepMax(); return old.entries.filter { it.key != at }.sortedBy { kotlin.math.abs(it.key - at) }.take(n).sumOf { it.value.mem } }
    fun blockedPage(u: String, rule: String) = App.main.post { error = PageError("blocked", u, rule, go = { passHost = Urls.host(u); error = null; web?.go(u) }) }

    fun load(raw: String, typed: Boolean = false, how: String = "typed") {
        halted = false; var u = Shield.clean(raw); this.typed = typed; this.how = how; error = null; reader = false; upgraded = null
        if (Urls.isWeb(u)) { val h = Urls.host(u); val c = Shield.cfg(Psl.site(h)); if (u.startsWith("http://", true) && c.https != "off" && !Urls.isLocal(h) && !plain(u, c.https)) { u = "https://" + u.substring(7); upgraded = u } }
        val v = web ?: Browser.makeWeb(this); Ends.going(this, u); aim = if (url.isNotEmpty() && u != url && Urls.isWeb(u)) u else ""; if (url.isEmpty()) url = u; progress = 5; Arrive.go(this, v, u); v.go(u); if (upgraded == u) v.upgradeWatch(u)      // 먼저 적어 두고 보냄: 엔진의 다른 줄이 요청을 바로 내보냄
    }
    fun back(): Boolean { web?.leave(); Arrive.drop(this, "back"); error?.let { if (it.back != null) { it.back.invoke(); return true }; error = null; val w = web; if (w?.url == null) { url = ""; return true }; if (w.url == it.url && w.canBack()) { stepping = true; w.step(-1) } else { url = w.url!!; title = w.title.orEmpty() }; return true }; val v = web ?: return false; if (!v.canBack()) return false; Ui.probe?.invoke("go"); Ui.stage?.hop(this, -1); stepping = true; v.step(-1); return true }
    fun forward() { Arrive.drop(this, "forward"); web?.takeIf { it.canGoForward() }?.let { Ui.stage?.hop(this, 1); stepping = true; it.step(1) } }
    /** 정해 둔 홈 주소, 없으면 새 탭 화면 */
    fun home() { Arrive.drop(this, "home"); val h = Opts.str("home.url"); if (h.isNotEmpty()) { load(h); return }; error = null; web?.let { v -> web = null; sound = false; v.end() }; url = ""; title = ""; icon = null; aim = ""; state = null; unsafe = null; progress = 100; canBack = false; canForward = false; reader = false; Ui.stage?.sync(); Browser.touchSession() }
    fun reload() { halted = false; val e = error; error = null; if (e != null && e.kind != "crash") { load(e.url); return }; if (aim.isNotEmpty()) { load(aim); return }; if (web != null && url.isNotEmpty() && web?.url.let { it.isNullOrEmpty() || it == "about:blank" }) { load(url); return }; if (web == null) wake() else web?.reload() }
    /** 멈춘 뒤에 늦게 오는 진행 소식이 다시 여는 중으로 되돌리지 않게 */
    var halted = false
    fun stop() { web?.leave(); halted = true; Arrive.drop(this, "stop"); web?.stopLoading(); progress = 100 }
    fun saveState() { val v = web ?: return; val b = Bundle(); runCatching { v.saveState(b) }; for (k in b.keySet()) { val x = b.getByteArray(k) ?: continue; if (x.size < 2_000_000) state = k.toByteArray().let { n -> byteArrayOf(n.size.toByte()) + n + x } }; savedY = v.scrollY }
    /** 다시 살린 페이지에서 갈 자리 · 페이지가 죽은 때들 (같은 주소) */ private var backY = 0; private val deaths = ArrayList<Pair<String, Long>>()
    /** 이 페이지가 3분 안에 몇 번째 죽었나 */ fun died(): Int { val n = android.os.SystemClock.elapsedRealtime(); deaths.removeAll { n - it.second > 180_000 || it.first != url }; deaths.add(url to n); return deaths.size }
    fun calmDown() = deaths.clear()
    /** 다 읽음: 엔진이 읽던 자리로 돌려놓지 못했으면 우리가 */
    fun settle(v: PageView) { val y = backY; backY = 0; if (y < 40 || v !== web) return; App.main.postDelayed({ if (!v.dead && v === web && !v.turns.touched && v.scrollY < y / 2) @Suppress("DEPRECATION") v.js("scrollTo(0,${(y / v.scale).toInt()})") }, 250) }
    /** 다시 살리기: 저장해 둔 앞뒤 기록까지 */
    fun wake() {
        if (web != null || (url.isEmpty() && state == null)) return; if (Roads.pending) { Roads.run { if (this in Browser.tabs && (Browser.cur === this || Browser.split === this)) wake() }; return }; val v = Browser.makeWeb(this); val s = state; stepping = true; backY = savedY
        if (s != null && s.size > 2) { val n = s[0].toInt(); val b = Bundle(); b.putByteArray(String(s, 1, n), s.copyOfRange(1 + n, s.size)); if (runCatching { v.restoreState(b) }.getOrNull() != null) { Shield.prime(v, url); return } }
        if (url.isNotEmpty()) v.go(url)
    }
    /** 메모리에서 내리기: 주소 · 앞뒤 기록 · 그림은 남음 */
    fun unload() { val v = web ?: return; saveState(); web = null; sound = false; resting = false; v.end(); if (state != null && mode == Mode.NORMAL) { val s = state!!; App.bg.execute { App.write(App.file("state/$id"), s) } } }
    fun rest(on: Boolean) { val v = web ?: return; if (resting == on) return; resting = on; if (on) v.onPause() else v.onResume() }
    /** 자꾸 죽는 페이지를 두고 그 앞 페이지로 */
    fun wakeBack() { error = null; wake(); web?.let { if (it.canGoBack()) { backY = 0; stepping = true; it.step(-1) } } }
    fun readState() { if (state == null) state = runCatching { File(App.dir, "state/$id").readBytes() }.getOrNull() }

    // 그림: 지금 모습 하나 + 지나온 페이지 몇 장
    val past = HashMap<Int, Past>(); var lastIndex = 0; var livePic: Bitmap? = null; var liveY = 0
    var pic: Bitmap? get() = Pics.get(id); set(v) { if (v != null) { livePic = v; Pics.put(this, v); picVer++ } }
}

/** 지나온 페이지의 모습과 그때 읽던 자리 */
class Past(val pic: Bitmap, val y: Int)

/** 탭 그림: 메모리에는 최근 것만, 나머지는 디스크에 (개인 탭 그림은 디스크에 쓰지 않음) */
object Pics {
    private val m = object : LinkedHashMap<String, Bitmap>(32, .75f, true) { override fun removeEldestEntry(e: MutableMap.MutableEntry<String, Bitmap>?) = size > 36 }; private val wait = HashSet<String>()
    fun put(t: Tab, b: Bitmap) { synchronized(m) { m[t.id] = b }; if (t.mode == Mode.NORMAL) App.pool.execute { runCatching { val o = java.io.ByteArrayOutputStream(); @Suppress("DEPRECATION") b.compress(Bitmap.CompressFormat.WEBP, 60, o); App.write(App.file("pics/${t.id}"), o.toByteArray()) } } }
    fun get(id: String): Bitmap? { synchronized(m) { m[id]?.let { return it } }; if (!wait.add(id)) return null; App.pool.execute { val b = runCatching { android.graphics.BitmapFactory.decodeFile(File(App.dir, "pics/$id").path) }.getOrNull(); App.main.post { if (b != null) { wait.remove(id); synchronized(m) { m[id] = b }; Browser.tab(id)?.let { it.picVer++ } } } }; return null }
    fun drop(id: String) { synchronized(m) { m.remove(id) }; wait.remove(id); App.bg.execute { File(App.dir, "pics/$id").delete(); File(App.dir, "state/$id").delete() } }
    fun trim() = synchronized(m) { val i = m.entries.iterator(); var n = m.size - 8; while (n-- > 0 && i.hasNext()) { val e = i.next(); wait.remove(e.key); i.remove() } }
}
