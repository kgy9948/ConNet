// 모음판: 페이지에서 모은 글 · 그림 · 링크 · 표의 줄 · 쪽지 (형식은 FORMATS.md 8, PC 판 src/Store/Boards.cs 와 같음)
package com.namulabs.connet

import android.graphics.BitmapFactory
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.setValue
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject
import java.io.File
import java.io.InputStream
import java.net.HttpURLConnection
import java.net.URL
import java.util.zip.ZipEntry
import java.util.zip.ZipInputStream
import java.util.zip.ZipOutputStream

class Board(val id: String, val name: String, val m: Long)
class BoardItem(val id: String, val b: String, val m: Long, val at: Long, val k: String, val pos: Double, val text: String = "", val href: String = "", val file: String = "", val url: String = "", val title: String = "", val cols: List<String> = emptyList(), val heads: List<String> = emptyList(), val spot: JSONObject? = null) {
    fun json(): JSONObject = JSONObject().put("id", id).put("b", b).put("m", m).put("at", at).put("k", k).put("pos", pos).also { o -> for ((x, v) in listOf("text" to text, "href" to href, "file" to file, "url" to url, "title" to title)) if (v.isNotEmpty()) o.put(x, v); if (cols.isNotEmpty()) o.put("cols", JSONArray(cols)); if (heads.isNotEmpty()) o.put("heads", JSONArray(heads)); if (spot != null) o.put("spot", spot) }
    fun with(b: String = this.b, pos: Double = this.pos, text: String = this.text, m: Long = System.currentTimeMillis()) = BoardItem(id, b, m, at, k, pos, text, href, file, url, title, cols, heads, spot)
    fun head(i: Int) = heads.getOrNull(i)?.ifEmpty { null } ?: T("${i + 1}번째 칸", "Column ${i + 1}")
    companion object {
        val KINDS = setOf("text", "image", "link", "row", "note"); private val ID = Regex("^[A-Za-z0-9]{1,24}$"); private val FILE = Regex("""^[0-9a-f]{64}\.(png|jpg|webp|gif)$"""); fun idOk(s: String) = ID.matches(s); fun fileOk(s: String) = FILE.matches(s)
        private fun strs(o: JSONObject, k: String, n: Int) = o.optJSONArray(k)?.let { a -> (0 until minOf(60, a.length())).map { a.optString(it).trim().take(n) } } ?: emptyList()
        /** 모르는 종류 · 빈 것 · 이상한 값이면 null */
        fun read(o: JSONObject): BoardItem? {
            val id = o.optString("id"); val b = o.optString("b"); val k = o.optString("k"); if (!idOk(id) || !idOk(b) || k !in KINDS) return null
            fun web(x: String) = o.optString(x).takeIf { Urls.isWeb(it) && it.length <= 8000 }.orEmpty()
            val url = web("url"); val href = web("href"); val text = o.optString("text").replace("\r\n", "\n").trim().take(50000); val file = o.optString("file").takeIf(::fileOk).orEmpty()
            val cols = strs(o, "cols", 2000); val heads = strs(o, "heads", 200).takeIf { it.size == cols.size } ?: emptyList(); if (k == "image" && file.isEmpty() || k == "link" && href.isEmpty() || k == "row" && cols.all { it.isEmpty() } || k == "text" && text.isEmpty()) return null; val pos = o.optDouble("pos", 0.0).let { if (it.isNaN() || it.isInfinite()) 0.0 else it }
            val s = o.optJSONObject("spot"); val spot = if (url.isNotEmpty() && s != null && s.length() > 0) JSONObject().put("q", s.optString("q").take(200)).put("pre", s.optString("pre").take(30)).put("post", s.optString("post").take(30)).put("sel", s.optString("sel").take(400)).put("y", s.optDouble("y", 0.0).let { if (it.isNaN()) 0.0 else it.coerceIn(0.0, 1e7) }) else null
            return BoardItem(id, b, o.optLong("m"), o.optLong("at"), k, pos, text, href, file, url, o.optString("title").trim().take(300), cols, heads, spot)
        }
    }
}

/** 자료만 다루는 부분 (화면 없이 시험할 수 있게) */
class BoardData {
    val boards = ArrayList<Board>(); val items = ArrayList<BoardItem>(); val gone = HashMap<String, Long>(); var cur = ""
    fun load(d: JSONObject) { for (o in objs(d, "boards")) { val id = o.optString("id"); if (BoardItem.idOk(id) && boards.none { it.id == id }) boards.add(Board(id, name(o.optString("name")), o.optLong("m"))) }; val have = boards.map { it.id }.toSet(); val ids = HashSet<String>(); for (o in objs(d, "items")) { val i = BoardItem.read(o) ?: continue; if (i.b in have && ids.add(i.id)) items.add(i) }; gone.putAll(longs(d, "gone")); cur = d.optString("cur") }
    fun name(s: String) = s.replace(Regex("\\s+"), " ").trim().take(60)
    fun of(b: String) = items.filter { it.b == b }.sortedWith(compareBy({ it.pos }, { it.at }))
    fun json(only: String? = null): JSONObject = JSONObject().put("v", 1).put("kind", "connet-board").put("boards", JSONArray(boards.filter { only == null || it.id == only }.map { JSONObject().put("id", it.id).put("name", it.name).put("m", it.m) })).put("items", JSONArray(items.filter { only == null || it.b == only }.map { it.json() })).put("gone", if (only != null) JSONObject() else JSONObject(gone as Map<*, *>)).also { if (only == null) it.put("cur", cur) }
    /** before 앞으로 (null = 맨 뒤) */
    fun move(id: String, board: String, before: String?, now: Long) {
        val i = items.find { it.id == id } ?: return; if (boards.none { it.id == board }) return; var l = of(board).filter { it.id != id }; val at = l.indexOfFirst { it.id == before }.let { if (it < 0) l.size else it }; var a = if (at > 0) l[at - 1].pos else if (l.isNotEmpty()) l[0].pos - 2 else 0.0; var z = if (at < l.size) l[at].pos else a + 2
        if (!(a < (a + z) / 2 && (a + z) / 2 < z)) { l = l.mapIndexed { n, x -> x.with(pos = n + 1.0, m = now).also { y -> items[items.indexOf(x)] = y } }; a = at.toDouble(); z = at + 1.0 }; items[items.indexOf(i)] = i.with(b = board, pos = (a + z) / 2, m = now)
    }
    /** 파일의 모음판을 더함. 같은 것은 나중에 고친 쪽. has = 그림이 있는가 */
    fun merge(d: JSONObject, has: (String) -> Boolean): Int {
        var n = 0; for (o in objs(d, "boards").take(200)) { val id = o.optString("id"); if (!BoardItem.idOk(id)) continue; val i = boards.indexOfFirst { it.id == id }; val b = Board(id, name(o.optString("name")), o.optLong("m")); if (i < 0) { boards.add(b); gone.remove(id) } else if (boards[i].m < b.m) boards[i] = b; cur = id }
        for (o in objs(d, "items").take(20000)) { val i = BoardItem.read(o) ?: continue; if (boards.none { it.id == i.b } || i.file.isNotEmpty() && !has(i.file)) continue; val x = items.indexOfFirst { it.id == i.id }; if (x >= 0 && items[x].m >= i.m) continue; if (x >= 0) items[x] = i else items.add(i); gone.remove(i.id); n++ }; return n
    }
    private fun esc(s: String) = s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace("\"", "&quot;").replace("\n", "<br>")
    private fun time(t: Long) = java.text.SimpleDateFormat("yyyy-MM-dd HH:mm", java.util.Locale.US).format(t)
    fun html(b: String, pic: (String) -> ByteArray?): String { val nm = esc(boards.first { it.id == b }.name); val s = StringBuilder("<!DOCTYPE html>\n<html lang=\"${if (App.ko) "ko" else "en"}\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><meta name=\"referrer\" content=\"no-referrer\"><title>$nm</title><style>:root{color-scheme:light dark}body{font:15px/1.6 sans-serif;max-width:820px;margin:32px auto;padding:0 16px}article{border-top:1px solid #8885;padding:14px 0}img{max-width:100%;height:auto}table{border-collapse:collapse}td,th{border:1px solid #8886;padding:4px 10px;text-align:left}footer{font-size:12px;opacity:.75}</style></head><body><h1>$nm</h1>\n")
        for (i in of(b)) { s.append("<article>"); when (i.k) { "row" -> s.append("<table>" + (if (i.heads.isNotEmpty()) i.heads.joinToString("", "<tr>", "</tr>") { "<th>${esc(it)}</th>" } else "") + i.cols.joinToString("", "<tr>", "</tr>") { "<td>${esc(it)}</td>" } + "</table>"); "image" -> pic(i.file)?.let { s.append("<img alt=\"${esc(i.text)}\" src=\"data:image/${i.file.substringAfterLast('.').let { x -> if (x == "jpg") "jpeg" else x }};base64,${java.util.Base64.getEncoder().encodeToString(it)}\">") }; "link" -> s.append("<a href=\"${esc(i.href)}\">${esc(i.text.ifEmpty { i.href })}</a>"); "text" -> s.append("<blockquote>${esc(i.text)}</blockquote>"); else -> s.append("<p>${esc(i.text)}</p>") }
            if (i.url.isNotEmpty()) s.append("<footer><a href=\"${esc(i.url)}\">${esc(i.title.ifEmpty { Urls.host(i.url) })}</a> · ${time(i.at)}</footer>"); s.append("</article>\n") }; return s.append("</body></html>").toString() }
    /** 표 프로그램에서 수식으로 읽힐 글은 앞에 ' 를 붙임 (숫자는 그대로) */
    private fun cell(v: String): String { val s = if (v.isNotEmpty() && v[0] in "=+-@\t" && v.toDoubleOrNull() == null) "'$v" else v; return if (s.any { it == ',' || it == '"' || it == '\n' }) "\"" + s.replace("\"", "\"\"") + "\"" else s }
    fun csv(b: String): String { val l = of(b); val hs = l.flatMap { i -> i.cols.indices.map(i::head) }.distinct(); val other = l.any { it.k != "row" }; val s = StringBuilder("\uFEFF" + ((if (other) listOf(T("글", "Text"), T("주소", "Address")) else emptyList()) + hs + listOf(T("출처", "Source"), T("모은 때", "Collected"))).joinToString(",", transform = ::cell) + "\r\n"); for (i in l) s.append(((if (other) listOf(i.text, i.href) else emptyList()) + hs.map { h -> i.cols.indices.firstOrNull { i.head(it) == h }?.let { i.cols[it] }.orEmpty() } + listOf(i.url, time(i.at))).joinToString(",", transform = ::cell) + "\r\n"); return s.toString() }
}

object Boards {
    private var data: BoardData? = null; var ver by mutableIntStateOf(0); private set; private val f get() = App.file("board/board.json"); private val now get() = System.currentTimeMillis(); private fun id() = java.util.UUID.randomUUID().toString().replace("-", "").take(10)
    /** 처음 볼 때만 읽음 */
    val d: BoardData get() = data ?: BoardData().also { x -> data = x; runCatching { if (f.exists()) x.load(JSONObject(f.readText())) }.onFailure { Log.w("board $it") }; val use = x.items.map { it.file }.toHashSet(); App.bg.execute { if (x.items.size + x.gone.size > 0) dir.listFiles()?.forEach { if (it.name !in use && now - it.lastModified() > 600_000) it.delete() } } }
    val dir: File get() = App.file("board/files/x").parentFile!!; fun pic(n: String) = File(dir, n)
    val cur: Board get() { val x = d; return x.boards.find { it.id == x.cur } ?: x.boards.firstOrNull() ?: Board(id(), T("내 모음", "My board"), now).also { x.boards.add(it); x.cur = it.id } }
    private fun save() { ver++; d.gone.values.removeAll { now - it > 180 * 86400_000L }; val s = d.json().toString(); App.bg.execute { App.write(f, s) } }
    fun pick(b: String) { if (d.boards.any { it.id == b }) { d.cur = b; save() } }
    fun make(n: String) { val s = d.name(n); if (s.isNotEmpty() && d.boards.size < 200) { val b = Board(id(), s, now); d.boards.add(b); d.cur = b.id; save() } }
    fun rename(b: String, n: String) { val i = d.boards.indexOfFirst { it.id == b }; val s = d.name(n); if (i >= 0 && s.isNotEmpty()) { d.boards[i] = Board(b, s, now); save() } }
    fun drop(b: String) { val x = d.boards.find { it.id == b } ?: return; val l = d.items.filter { it.b == b }; d.items.removeAll(l.toSet()); d.boards.remove(x); for (i in l) d.gone[i.id] = now; d.gone[b] = now; save(); Browser.push(T("모음판을 지웠습니다", "Board deleted")) { d.boards.add(Board(x.id, x.name, now)); d.gone.remove(b); for (i in l) { d.gone.remove(i.id); d.items.add(i.with()) }; d.cur = b; save() } }
    fun add(o: JSONObject): BoardItem? { if (d.items.size >= 20000) return null; val b = cur; val i = BoardItem.read(o.put("id", id()).put("b", b.id).put("m", now).put("at", now).put("pos", (d.items.filter { it.b == b.id }.maxOfOrNull { it.pos } ?: 0.0) + 1)) ?: return null; d.items.add(i); save(); return i }
    fun edit(i: BoardItem, s: String) { val n = BoardItem.read(i.with(text = s).json()) ?: return; val x = d.items.indexOfFirst { it.id == i.id }; if (x >= 0) { d.items[x] = n; save() } }
    fun move(i: BoardItem, b: String, before: String?) { d.move(i.id, b, before, now); save() }
    fun remove(l: List<BoardItem>) { val g = d.items.filter { x -> l.any { it.id == x.id } }; if (g.isEmpty()) return; d.items.removeAll(g.toSet()); for (i in g) d.gone[i.id] = now; save(); Browser.push(T("${g.size}개를 지웠습니다", "Removed ${g.size}")) { for (i in g) { d.gone.remove(i.id); d.items.add(i.with()) }; save() } }

    // ── 그림 ──
    /** 그림의 진짜 종류 (이름이나 서버의 말이 아니라 내용으로) */
    fun kind(b: ByteArray): String? {
        fun a(at: Int, s: String) = b.size >= at + s.length && s.indices.all { b[at + it].toInt() == s[it].code }
        return if (b.size < 12) null else if (b[0] == 0x89.toByte() && a(1, "PNG")) "png" else if (b[0] == 0xFF.toByte() && b[1] == 0xD8.toByte()) "jpg" else if (a(0, "GIF8")) "gif" else if (a(0, "RIFF") && a(8, "WEBP")) "webp" else null }
    /** 내용의 지문을 이름으로 넣고 이름을 돌려줌. 모르는 종류는 이 기기가 풀 수 있으면 png 로 */
    fun put(b0: ByteArray): String? {
        if (b0.size > MAX) return null; val b = if (kind(b0) != null) b0 else runCatching { val o = java.io.ByteArrayOutputStream(); BitmapFactory.decodeByteArray(b0, 0, b0.size)!!.compress(android.graphics.Bitmap.CompressFormat.PNG, 100, o); o.toByteArray() }.getOrNull() ?: return null
        val n = java.security.MessageDigest.getInstance("SHA-256").digest(b).joinToString("") { "%02x".format(it) } + "." + (kind(b) ?: return null); val t = pic(n); if (!t.exists()) App.write(t, b); return n
    }
    const val MAX = 40_000_000
    internal fun all(i: InputStream, max: Int): ByteArray? { val o = java.io.ByteArrayOutputStream(); val b = ByteArray(65536); while (true) { val n = i.read(b); if (n < 0) return o.toByteArray(); if (o.size() + n > max) return null; o.write(b, 0, n) } }
    /** 휴대폰의 엔진은 이미 받은 그림을 내주지 않아, 그 페이지가 받던 것과 같은 방식으로 한 번 더 받음 */
    fun load(src: String, page: String, ua: String, cookies: android.webkit.CookieManager?): ByteArray? = runCatching {
        if (src.startsWith("data:")) { val c = src.indexOf(','); val h = src.substring(5, c); return@runCatching if (h.endsWith(";base64", true)) android.util.Base64.decode(src.substring(c + 1), android.util.Base64.DEFAULT) else android.net.Uri.decode(src.substring(c + 1)).toByteArray() }
        var u = src; for (hop in 0..5) { if (!Urls.isWeb(u)) return@runCatching null; val c = URL(u).openConnection() as HttpURLConnection; c.connectTimeout = 10000; c.readTimeout = 15000; c.instanceFollowRedirects = false; c.setRequestProperty("User-Agent", ua); c.setRequestProperty("Referer", if (Urls.host(page) == Urls.host(u)) page else android.net.Uri.parse(page).run { "$scheme://$authority/" }); cookies?.getCookie(u)?.let { c.setRequestProperty("Cookie", it) }
            try { if (c.responseCode in 300..399) { u = URL(URL(u), c.getHeaderField("Location") ?: return@runCatching null).toString(); continue }; return@runCatching if (c.responseCode == 200) c.inputStream.use { all(it, MAX) } else null } finally { c.disconnect() } }; null
    }.onFailure { Log.w("board pic $it") }.getOrNull()

    // ── 파일 ──
    fun export(b: String): ByteArray { val o = java.io.ByteArrayOutputStream(); ZipOutputStream(o).use { z -> z.putNextEntry(ZipEntry("board.json")); z.write(d.json(b).toString().toByteArray()); z.closeEntry(); for (n in d.of(b).map { it.file }.filter { it.isNotEmpty() }.distinct()) { val p = pic(n); if (!p.exists()) continue; z.putNextEntry(ZipEntry("files/$n")); p.inputStream().use { it.copyTo(z) }; z.closeEntry() } }; return o.toByteArray() }
    /** 파일을 풀어 봄: 내용과 그림들. 모음판 파일이 아니면 null */
    fun peek(b: ByteArray): Pair<JSONObject, Map<String, ByteArray>>? = runCatching { var j: JSONObject? = null; val fs = HashMap<String, ByteArray>(); var sum = 0L; ZipInputStream(b.inputStream()).use { z -> while (true) { val e = z.nextEntry ?: break; if (e.name == "board.json") j = JSONObject(String(all(z, 60_000_000) ?: return@runCatching null)) else if (e.name.startsWith("files/") && BoardItem.fileOk(e.name.substring(6))) { val x = all(z, MAX) ?: continue; sum += x.size; if (sum > 300_000_000) return@runCatching null; fs[e.name.substring(6)] = x } } }; j?.takeIf { it.optString("kind") == "connet-board" }?.to(fs) }.getOrNull()
    /** 그림은 내용의 지문과 이름이 같은 것만 */
    fun take(j: JSONObject, fs: Map<String, ByteArray>): Int { val good = fs.filter { (n, b) -> pic(n).exists() || put(b) == n }.keys; val n = d.merge(j) { it in good || pic(it).exists() }; save(); return n }
}
