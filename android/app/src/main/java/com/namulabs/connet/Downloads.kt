// 내려받기: 멈춤 · 이어받기 · 다시 시도 · 여러 개 함께. 받는 동안은 알림이 있는 서비스로 돎
package com.namulabs.connet

import android.app.*
import android.content.ContentValues
import android.content.Context
import android.content.Intent
import android.content.pm.ServiceInfo
import android.net.Uri
import android.os.Build
import android.os.Environment
import android.os.IBinder
import android.provider.MediaStore
import android.webkit.MimeTypeMap
import androidx.compose.runtime.*
import androidx.core.app.NotificationCompat
import androidx.core.app.ServiceCompat
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.io.FileOutputStream
import java.net.HttpURLConnection
import java.net.URL
import java.net.URLDecoder
import java.util.concurrent.Executors
import java.util.concurrent.Future

/** st: wait · run · pause · done · fail · net(와이파이 기다림) */
class Down(val id: String, val url: String, val from: String, val ua: String, val cookie: String, val hidden: Boolean) {
    var name by mutableStateOf(""); var mime by mutableStateOf(""); var size by mutableLongStateOf(-1L); var got by mutableLongStateOf(0L); var st by mutableStateOf("wait"); var why by mutableStateOf(""); var speed by mutableLongStateOf(0L); var uri by mutableStateOf(""); var time = System.currentTimeMillis()
    @Volatile var stop = false; var etag = ""; var job: Future<*>? = null; val part: File get() = App.file("dl/$id.part"); var tries = 0; var wild = false
}

object Downloads {
    val list = mutableStateListOf<Down>(); private val f get() = App.file("downloads.json"); private var pool = Executors.newCachedThreadPool(); private var loaded = false
    val busy get() = list.count { it.st == "run" || it.st == "wait" }
    fun load() { if (loaded) return; loaded = true; runCatching { val a = JSONArray(f.readText()); for (i in 0 until a.length()) { val o = a.getJSONObject(i); list.add(Down(o.getString("id"), o.getString("u"), o.optString("f"), o.optString("a"), "", false).apply { name = o.optString("n"); mime = o.optString("m"); size = o.optLong("s", -1); st = o.optString("st").let { if (it == "run" || it == "wait" || it == "net") "pause" else it }; uri = o.optString("uri"); time = o.optLong("t"); etag = o.optString("e"); got = if (st == "done") size else part.length() }) } }; val ids = list.map { it.id + ".part" }.toSet(); App.file("dl/x").parentFile?.listFiles()?.forEach { if (it.name !in ids) it.delete() } }
    private fun save() { val s = JSONArray(list.filter { !it.hidden }.map { JSONObject().put("id", it.id).put("u", it.url.take(8000)).put("f", it.from).put("a", it.ua).put("n", it.name).put("m", it.mime).put("s", it.size).put("st", it.st).put("uri", it.uri).put("t", it.time).put("e", it.etag) }).toString(); App.bg.execute { App.write(f, s) } }

    /** 이름: Content-Disposition(filename* 먼저) → 주소 끝 → 종류에 맞는 확장자. 폴더를 벗어나는 글자는 뺌 */
    fun nameOf(url: String, cd: String?, mime: String?): String {
        var n: String? = null
        if (cd != null) { Regex("""filename\*\s*=\s*([\w-]+)'[^']*'([^;]+)""", RegexOption.IGNORE_CASE).find(cd)?.let { m -> n = runCatching { URLDecoder.decode(m.groupValues[2].trim().trim('"').replace("+", "%2B"), m.groupValues[1]) }.getOrNull() }
            if (n == null) Regex("""filename\s*=\s*("(?:[^"\\]|\\.)*"|[^;]+)""", RegexOption.IGNORE_CASE).find(cd)?.let { m -> var x = m.groupValues[1].trim().trim('"').replace("\\\"", "\""); if (x.any { it.code in 0x80..0xFF } && x.all { it.code < 256 }) runCatching { val b = x.toByteArray(Charsets.ISO_8859_1); val u = String(b, Charsets.UTF_8); x = if ('\uFFFD' in u) String(b, charset("EUC-KR")) else u }; if ('%' in x) x = runCatching { URLDecoder.decode(x.replace("+", "%2B"), "UTF-8") }.getOrDefault(x); n = x } }
        if (n.isNullOrBlank()) n = if (url.startsWith("http")) runCatching { URLDecoder.decode(url.substringBefore('?').substringBefore('#').substringAfter("://").substringAfter('/', "").substringAfterLast('/').replace("+", "%2B"), "UTF-8") }.getOrNull() else null
        return safe(n.orEmpty().ifBlank { "download" }, mime)
    }
    fun safe(n0: String, mime: String?): String {
        var n = n0.substringAfterLast('/').substringAfterLast('\\').filter { it >= ' ' && it !in "\"*:<>?|" && it.code !in 0x202A..0x202E && it.code !in 0x2066..0x2069 }.trim().trimStart('.').trimEnd('.', ' '); if (n.isEmpty()) n = "download"
        val e = n.substringAfterLast('.', ""); val m = mime?.substringBefore(';')?.trim()?.lowercase(); if (e.isEmpty() || e.length > 8) ext(m)?.let { n = "$n.$it" }
        if (n.length > 120) { val x = n.substringAfterLast('.', ""); n = n.take(118 - x.length).trim() + if (x.isNotEmpty()) ".$x" else "" }; return n
    }
    private fun ext(m: String?): String? = when (m) { null, "", "application/octet-stream", "binary/octet-stream" -> null; "image/jpeg" -> "jpg"; "text/plain" -> "txt"; "application/pdf" -> "pdf"; "application/zip" -> "zip"; "image/png" -> "png"; "image/webp" -> "webp"; "video/mp4" -> "mp4"; else -> runCatching { MimeTypeMap.getSingleton()?.getExtensionFromMimeType(m) }.getOrNull() }
    val RISKY = setOf("apk", "apks", "xapk", "exe", "msi", "bat", "cmd", "scr", "ps1", "vbs", "jar", "dex", "sh")

    /** 페이지가 파일을 주려 할 때: 묻고 시작 */
    fun offer(t: Tab, url: String, ua: String?, cd: String?, mime: String?, len: Long) {
        load(); if (url.startsWith("blob:")) { blob(t, url, mime); return }; if (!Urls.isWeb(url) && !url.startsWith("data:")) return
        val n = nameOf(url, cd, mime); val ck = if (Urls.isWeb(url)) runCatching { Profiles.cookies(t.profile)?.getCookie(url) }.getOrNull().orEmpty() else ""
        val d = Down(java.util.UUID.randomUUID().toString().take(8), url, t.url, ua ?: Agent.mobile, ck, t.hidden); d.name = n; d.mime = mime.orEmpty().substringBefore(';'); d.size = if (len > 0) len else -1
        if (Opts.on("dl.ask") || n.substringAfterLast('.').lowercase() in RISKY) Ui.ask(Ask.Down(t, d) { ok, name -> if (ok) { d.name = safe(name, d.mime); begin(d) } }) else begin(d)
        if (t.start || t.url.isEmpty() || (t.parent != null && !t.canBack && t.loadedAt == 0L && t.web?.url == null)) App.main.postDelayed({ if (t.web?.url.isNullOrEmpty() || t.web?.url == "about:blank") Browser.close(t, undo = false) }, 300)
    }
    fun begin(d: Down) { load(); list.add(0, d); d.st = "wait"; save(); pump(); Ui.toast(T("받는 중: ", "Downloading ") + d.name, T("보기", "Show")) { Ui.open("downloads") }; Browser.act?.askNotify() }
    private fun pump() {
        val run = list.count { it.st == "run" }; var room = Opts.int("dl.max") - run
        for (d in list.reversed()) if (d.st == "wait" && room > 0) { if (Opts.on("dl.wifi") && Net.metered()) { d.st = "net"; continue }; room--; d.stop = false; d.st = "run"; d.why = ""; d.job = pool.submit { work(d) } }
        if (busy > 0) DownloadService.up() else DownloadService.down()
    }
    fun pause(d: Down) { d.stop = true; if (d.st != "run") d.st = "pause"; save(); pump() }
    fun resume(d: Down) { d.st = "wait"; d.tries = 0; save(); pump() }
    fun cancel(d: Down) { d.stop = true; list.remove(d); App.pool.execute { Thread.sleep(300); d.part.delete() }; save(); pump() }
    fun forget(d: Down) { list.remove(d); d.part.delete(); save() }
    fun wifi() { list.filter { it.st == "net" }.forEach { it.st = "wait" }; pump() }
    private fun ui(f: () -> Unit) = App.main.post(f)

    private fun work(d: Down) {
        try { if (d.url.startsWith("data:")) data(d) else http(d); if (d.stop) { ui { d.st = "pause"; d.speed = 0; save(); pump() }; return }
            val u = publish(d.part, d.name, d.mime); d.part.delete(); ui { d.uri = u.first; d.name = u.second; if (d.size < 0) d.size = d.got; d.st = "done"; d.speed = 0; d.time = System.currentTimeMillis(); save(); pump(); Ui.toast(T("받았습니다: ", "Saved ") + d.name, T("열기", "Open")) { open(d) }; DownloadService.finished(d) }
        } catch (e: Throwable) {
            Log.w("download ${e.javaClass.simpleName}: ${e.message}"); if (!d.stop && e is java.io.IOException && e !is Fatal && d.tries++ < 4) { runCatching { Thread.sleep(1500L * d.tries) }; if (!d.stop) { work(d); return } }
            ui { d.speed = 0; if (d.stop) d.st = "pause" else { d.st = "fail"; d.why = if (e is Fatal) e.message.orEmpty() else if (!Net.online()) T("인터넷 연결이 끊겼습니다", "No internet connection") else T("받지 못했습니다", "Download failed") }; save(); pump() }
        }
    }
    private class Fatal(m: String) : java.io.IOException(m)
    private fun data(d: Down) { val c = d.url.indexOf(','); if (c < 0) throw Fatal("data"); val b = if (d.url.substring(0, c).endsWith(";base64")) android.util.Base64.decode(d.url.substring(c + 1), 0) else Uri.decode(d.url.substring(c + 1)).toByteArray(); d.part.writeBytes(b); ui { d.got = b.size.toLong(); d.size = d.got } }
    private fun http(d: Down) {
        var u = d.url; var have = d.part.length(); if (d.size in 1..have) have = 0; var c: HttpURLConnection; var hop = 0
        while (true) {
            c = URL(u).openConnection() as HttpURLConnection; c.connectTimeout = 20000; c.readTimeout = 30000; c.instanceFollowRedirects = false; c.setRequestProperty("User-Agent", d.ua); c.setRequestProperty("Accept-Encoding", "identity")
            if (d.from.startsWith("http")) c.setRequestProperty("Referer", if (Urls.origin(d.from) == Urls.origin(u)) d.from.substringBefore('#') else Urls.origin(d.from) + "/")
            if (d.cookie.isNotEmpty() && Urls.site(u) == Urls.site(d.url) && Urls.host(u) == Urls.host(d.url)) c.setRequestProperty("Cookie", d.cookie)
            if (have > 0) { c.setRequestProperty("Range", "bytes=$have-"); if (d.etag.isNotEmpty()) c.setRequestProperty("If-Range", d.etag) }
            val code = c.responseCode; if (code in 301..308 && code != 304) { val l = c.getHeaderField("Location"); c.disconnect(); if (l == null || hop++ > 10) throw Fatal(T("주소가 자꾸 바뀝니다", "Too many redirects")); val n = URL(URL(u), l).toString(); if (!Urls.isWeb(n)) throw Fatal("redirect"); u = n; continue }
            if (code == 416) { c.disconnect(); d.part.delete(); have = 0; if (hop++ > 3) throw Fatal("416"); continue }
            if (code != 200 && code != 206) { c.disconnect(); throw if (code >= 500 || code == 429) java.io.IOException("HTTP $code") else Fatal(T("사이트가 파일을 주지 않았습니다 (HTTP $code)", "The site refused (HTTP $code)")) }
            if (code == 200) have = 0; break
        }
        val len = c.getHeaderField("Content-Length")?.toLongOrNull() ?: -1; val whole = c.getHeaderField("Content-Range")?.substringAfter('/')?.toLongOrNull() ?: if (len >= 0) have + len else -1
        d.etag = c.getHeaderField("ETag")?.takeIf { !it.startsWith("W/") } ?: c.getHeaderField("Last-Modified").orEmpty(); val free = App.dir.usableSpace; if (whole > 0 && whole - have > free - 50_000_000) { c.disconnect(); throw Fatal(T("저장 공간이 모자랍니다", "Not enough storage")) }
        ui { d.size = whole; d.got = have; save() }
        c.inputStream.use { s -> FileOutputStream(d.part, have > 0).use { o -> val b = ByteArray(1 shl 16); var got = have; var t = System.nanoTime(); var g0 = got
            while (!d.stop) { val n = s.read(b); if (n < 0) break; o.write(b, 0, n); got += n; val now = System.nanoTime(); if (now - t > 400_000_000) { val sp = ((got - g0) * 1e9 / (now - t)).toLong(); t = now; g0 = got; val x = got; ui { d.got = x; d.speed = sp }; DownloadService.tick() } }
            val x = got; ui { d.got = x }; if (!d.stop && whole > 0 && got < whole) throw java.io.IOException("short") } }
    }
    /** 받은 파일을 기기의 '다운로드' 폴더에 */
    fun publish(src: File, name: String, mime: String): Pair<String, String> {
        val m = mime.ifEmpty { MimeTypeMap.getSingleton().getMimeTypeFromExtension(name.substringAfterLast('.').lowercase()) ?: "application/octet-stream" }
        if (Build.VERSION.SDK_INT >= 29) { val r = App.ctx.contentResolver; val v = ContentValues(); v.put(MediaStore.Downloads.DISPLAY_NAME, name); v.put(MediaStore.Downloads.MIME_TYPE, if (name.substringAfterLast('.').lowercase().let { MimeTypeMap.getSingleton().getMimeTypeFromExtension(it) } == m) m else "application/octet-stream"); v.put(MediaStore.Downloads.RELATIVE_PATH, Environment.DIRECTORY_DOWNLOADS + "/ConNet"); v.put(MediaStore.Downloads.IS_PENDING, 1)
            val u = r.insert(MediaStore.Downloads.EXTERNAL_CONTENT_URI, v) ?: throw java.io.IOException("insert"); try { r.openOutputStream(u)!!.use { o -> src.inputStream().use { it.copyTo(o, 1 shl 17) } } } catch (e: Throwable) { r.delete(u, null, null); throw e }; v.clear(); v.put(MediaStore.Downloads.IS_PENDING, 0); r.update(u, v, null, null)
            return u.toString() to (r.query(u, arrayOf(MediaStore.Downloads.DISPLAY_NAME), null, null, null)?.use { if (it.moveToFirst()) it.getString(0) else null } ?: name) }
        @Suppress("DEPRECATION") val dir = File(Environment.getExternalStoragePublicDirectory(Environment.DIRECTORY_DOWNLOADS), "ConNet"); dir.mkdirs(); var o = File(dir, name); var i = 1; while (o.exists()) o = File(dir, name.substringBeforeLast('.', name) + " (${i++})" + if ('.' in name) "." + name.substringAfterLast('.') else ""); src.copyTo(o); android.media.MediaScannerConnection.scanFile(App.ctx, arrayOf(o.path), null, null); return o.path to o.name
    }
    /** 앱이 만든 파일(그림 · PDF)을 바로 저장 */
    fun put(name: String, mime: String, b: ByteArray, hidden: Boolean = false) = App.pool.execute { runCatching { val t = App.file("dl/x${System.nanoTime()}.part"); t.writeBytes(b); val r = publish(t, name, mime); t.delete(); ui { load(); val d = Down(java.util.UUID.randomUUID().toString().take(8), "", "", "", "", hidden); d.name = r.second; d.mime = mime; d.size = b.size.toLong(); d.got = d.size; d.uri = r.first; d.st = "done"; list.add(0, d); save(); Ui.toast(T("저장했습니다: ", "Saved ") + d.name, T("열기", "Open")) { open(d) } } }.onFailure { Log.w("put $it"); ui { Ui.toast(T("저장하지 못했습니다", "Could not save")) } } }
    fun uriOf(d: Down): Uri = if (d.uri.startsWith("content:")) Uri.parse(d.uri) else androidx.core.content.FileProvider.getUriForFile(App.ctx, App.ctx.packageName + ".files", File(d.uri))
    fun open(d: Down) { val a = Browser.act ?: return; if (d.st != "done") return; val m = d.mime.ifEmpty { MimeTypeMap.getSingleton().getMimeTypeFromExtension(d.name.substringAfterLast('.').lowercase()) ?: "*/*" }; runCatching { a.startActivity(Intent(Intent.ACTION_VIEW).setDataAndType(uriOf(d), if (d.name.endsWith(".apk", true)) "application/vnd.android.package-archive" else m).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION or Intent.FLAG_ACTIVITY_NEW_TASK)) }.onFailure { Ui.toast(T("이 파일을 열 앱이 없습니다", "No app can open this file")) } }
    fun share(d: Down) { val a = Browser.act ?: return; runCatching { a.startActivity(Intent.createChooser(Intent(Intent.ACTION_SEND).setType(d.mime.ifEmpty { "*/*" }).putExtra(Intent.EXTRA_STREAM, uriOf(d)).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION), null)) } }
    fun delete(d: Down) { runCatching { if (d.uri.startsWith("content:")) App.ctx.contentResolver.delete(Uri.parse(d.uri), null, null) else File(d.uri).delete() }; forget(d) }
    /** 페이지 안에서 만들어진 파일(blob): 페이지가 직접 읽어 넘김 */
    private fun blob(t: Tab, url: String, mime: String?) {
        val v = t.web ?: return; v.js("(()=>{window.__cnb=null;fetch(${com.namulabs.connet.filter.Scriptlets.json(url)}).then(r=>r.blob()).then(b=>{if(b.size>60e6){window.__cnb='big';return}const f=new FileReader();f.onload=()=>window.__cnb=f.result;f.readAsDataURL(b)}).catch(()=>window.__cnb='err');const a=[...document.querySelectorAll('a[download]')].find(x=>x.href===${com.namulabs.connet.filter.Scriptlets.json(url)});return a?a.download:''})()") { nm ->
            val name = runCatching { JSONArray("[$nm]").optString(0) }.getOrDefault(""); var n = 0
            fun poll() { v.js("(()=>{const x=window.__cnb;if(x)delete window.__cnb;return x})()") { r -> if (r == "null") { if (n++ < 60) App.main.postDelayed(::poll, 250) else Ui.toast(T("파일을 읽지 못했습니다", "Could not read the file")) } else App.pool.execute { val s = runCatching { JSONArray("[$r]").getString(0) }.getOrDefault("err"); if (!s.startsWith("data:")) { App.main.post { Ui.toast(if (s == "big") T("60 MB 가 넘는 파일이라 받을 수 없습니다", "Files made in the page over 60 MB can't be saved") else T("파일을 읽지 못했습니다", "Could not read the file")) }; return@execute }; put(safe(name.ifEmpty { "download" }, mime), mime.orEmpty(), android.util.Base64.decode(s.substringAfter(','), 0), t.hidden) } } }
            App.main.postDelayed(::poll, 150) }
    }
}

class DownloadService : Service() {
    override fun onBind(i: Intent?): IBinder? = null
    override fun onStartCommand(i: Intent?, f: Int, id: Int): Int {
        if (i?.action == "pause") { Downloads.list.filter { it.st == "run" || it.st == "wait" }.forEach { Downloads.pause(it) }; return START_NOT_STICKY }
        runCatching { ServiceCompat.startForeground(this, 7, note(), if (Build.VERSION.SDK_INT >= 29) ServiceInfo.FOREGROUND_SERVICE_TYPE_DATA_SYNC else 0) }.onFailure { Log.w("fgs $it"); stopSelf() }; me = this; if (Downloads.busy == 0) end(); return START_NOT_STICKY
    }
    override fun onTimeout(id: Int, type: Int) { Downloads.list.filter { it.st == "run" }.forEach { Downloads.pause(it) }; end() }
    override fun onDestroy() { me = null; super.onDestroy() }
    private fun end() { ServiceCompat.stopForeground(this, ServiceCompat.STOP_FOREGROUND_REMOVE); stopSelf(); me = null }
    companion object {
        private var me: DownloadService? = null; private var last = 0L; private const val CH = "downloads"; private val nm get() = App.ctx.getSystemService(NotificationManager::class.java)
        private fun chan() = nm.createNotificationChannel(NotificationChannel(CH, T("내려받기", "Downloads"), NotificationManager.IMPORTANCE_LOW))
        private fun pi(a: String) = PendingIntent.getActivity(App.ctx, a.hashCode(), Intent(App.ctx, MainActivity::class.java).setAction(a).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK), PendingIntent.FLAG_IMMUTABLE)
        private fun note(): Notification { chan(); val l = Downloads.list.toList().filter { it.st == "run" || it.st == "wait" }; val hid = l.any { it.hidden }; val all = l.sumOf { maxOf(0, it.size) }; val got = l.sumOf { it.got }; val pct = if (l.isNotEmpty() && l.all { it.size > 0 } && all > 0) (got * 100 / all).toInt() else -1
            return NotificationCompat.Builder(App.ctx, CH).setSmallIcon(R.drawable.ic_stat).setContentTitle(if (l.size == 1 && !hid) l[0].name else T("파일 ${l.size}개 받는 중", "Downloading ${l.size} files")).setContentText(if (pct >= 0) "$pct%  ·  ${Fmt.size(got)} / ${Fmt.size(all)}" else Fmt.size(got)).setProgress(100, maxOf(0, pct), pct < 0).setOngoing(true).setOnlyAlertOnce(true).setContentIntent(pi("com.namulabs.connet.DOWNLOADS"))
                .addAction(0, T("모두 멈추기", "Pause all"), PendingIntent.getService(App.ctx, 1, Intent(App.ctx, DownloadService::class.java).setAction("pause"), PendingIntent.FLAG_IMMUTABLE)).build() }
        fun up() { if (me == null) runCatching { androidx.core.content.ContextCompat.startForegroundService(App.ctx, Intent(App.ctx, DownloadService::class.java)) }.onFailure { Log.w("fgs $it") } }
        fun down() { me?.end() }
        fun tick() { val n = System.currentTimeMillis(); if (n - last < 900 || me == null) return; last = n; App.main.post { if (me != null) runCatching { nm.notify(7, note()) } } }
        fun finished(d: Down) { if (Browser.act?.shown == true || d.hidden) return; chan(); runCatching { nm.notify(d.id.hashCode(), NotificationCompat.Builder(App.ctx, CH).setSmallIcon(R.drawable.ic_stat).setContentTitle(d.name).setContentText(T("다 받았습니다", "Finished")).setAutoCancel(true).setContentIntent(pi("com.namulabs.connet.DOWNLOADS")).build()) } }
    }
}

object Fmt {
    fun size(b: Long) = if (b < 0) "?" else if (b < 1000) "$b B" else if (b < 1_000_000) "%.0f KB".format(b / 1e3) else if (b < 1_000_000_000) "%.1f MB".format(b / 1e6) else "%.2f GB".format(b / 1e9)
    fun left(d: Down): String { if (d.speed <= 0 || d.size <= 0) return ""; val s = (d.size - d.got) / d.speed; return if (s < 60) T("${s + 1}초 남음", "${s + 1}s left") else if (s < 3600) T("${s / 60 + 1}분 남음", "${s / 60 + 1} min left") else T("${s / 3600}시간 ${s % 3600 / 60}분 남음", "${s / 3600} h ${s % 3600 / 60} min left") }
    fun ago(t: Long): String { val m = (System.currentTimeMillis() - t) / 60000; return if (m < 1) T("방금", "now") else if (m < 60) T("${m}분 전", "${m} min ago") else if (m < 1440) T("${m / 60}시간 전", "${m / 60} h ago") else T("${m / 1440}일 전", "${m / 1440} d ago") }
}
