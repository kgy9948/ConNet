// 나중에 볼 자리(later) · 페이지에 붙인 쪽지(note). 형식은 FORMATS.md 10, PC 판 src/Store/Pins.cs 와 같음. 자리를 읽고 찾아가고 쪽지를 보이는 코드도 PC 판과 같은 파일
package com.namulabs.connet

import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.detectTapGestures
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.graphics.toArgb
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.semantics.*
import androidx.compose.ui.unit.*
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*
import org.json.JSONArray
import org.json.JSONObject

class Pin(val id: String, val k: String, val url: String, val m: Long, val at: Long, val title: String, val text: String, val spot: JSONObject, val dx: Double = 0.0, val dy: Double = 0.0, val shut: Boolean = false) {
    fun json(): JSONObject = JSONObject().put("id", id).put("k", k).put("m", m).put("at", at).put("url", url).put("title", title).put("spot", spot).also { if (text.isNotEmpty()) it.put("text", text); if (dx != 0.0 || dy != 0.0) it.put("dx", dx).put("dy", dy); if (shut) it.put("shut", true) }
    fun with(m: Long, text: String = this.text, dx: Double = this.dx, dy: Double = this.dy, shut: Boolean = this.shut) = Pin(id, k, url, m, at, title, text, spot, dx, dy, shut)
    val quote get() = spot.optString("q")
    /** 읽던 데까지: "42%" 또는 영상의 때 "12:30" */
    val where: String get() { val v = spot.optDouble("v", 0.0).toInt(); return if (v > 0) (if (v >= 3600) "${v / 3600}:%02d".format(java.util.Locale.ROOT, v % 3600 / 60) else "${v / 60}") + ":%02d".format(java.util.Locale.ROOT, v % 60) else if (spot.has("p")) "${spot.optDouble("p").toInt()}%" else "" }
    companion object {
        private val ID = Regex("^[A-Za-z0-9]{1,24}$"); private fun n(o: JSONObject, k: String, lo: Double, hi: Double): Double { val v = o.optDouble(k, 0.0); return if (v.isNaN() || v.isInfinite()) 0.0 else v.coerceIn(lo, hi) }
        /** 모르는 종류 · 이상한 값이면 null */
        fun read(o: JSONObject): Pin? {
            val id = o.optString("id"); val k = o.optString("k"); val u = o.optString("url"); val t = o.optString("text").replace("\r\n", "\n").trim().take(10000); if (!ID.matches(id) || k != "later" && k != "note" || !Urls.isWeb(u) || u.length > 8000 || k == "note" && t.isEmpty()) return null; val s = o.optJSONObject("spot") ?: JSONObject()
            val q = JSONObject().put("q", s.optString("q").take(200)).put("pre", s.optString("pre").take(30)).put("post", s.optString("post").take(30)).put("sel", s.optString("sel").take(400)).put("y", n(s, "y", 0.0, 1e7)); for ((x, hi) in listOf("p" to 100.0, "top" to 4000.0, "v" to 1e6, "d" to 1e6, "fx" to 1.0, "fy" to 1.0)) if (s.has(x)) q.put(x, n(s, x, 0.0, hi))
            return Pin(id, k, u, o.optLong("m"), o.optLong("at"), o.optString("title").trim().take(300), t, q, n(o, "dx", -4000.0, 4000.0), n(o, "dy", -4000.0, 4000.0), o.optBoolean("shut"))
        }
    }
}

object Pins {
    private var list: List<Pin>? = null; private val gone = HashMap<String, Long>(); private val f get() = App.file("pins.json"); var ver by mutableIntStateOf(0); private set; private val now get() = System.currentTimeMillis()
    val all: List<Pin> get() = list ?: (runCatching { if (f.exists()) JSONObject(f.readText()) else null }.onFailure { Log.w("pins $it") }.getOrNull()?.let { d -> gone.putAll(longs(d, "gone")); objs(d, "pins").mapNotNull(Pin::read).distinctBy { it.id } } ?: emptyList()).also { list = it }
    private var has: Boolean? = null; /** 쓴 적이 없으면 파일도 읽지 않음 */ val any: Boolean get() = if (list != null) list!!.isNotEmpty() else (has ?: f.exists().also { has = it }) && all.isNotEmpty()
    fun get(id: String) = all.find { it.id == id }
    fun notes(u: String): List<Pin> { if (!any) return emptyList(); val b = Follows.bare(u); return all.filter { it.k == "note" && Follows.bare(it.url) == b } }
    fun later(u: String): Pin? { if (!any) return null; val b = Follows.bare(u); return all.find { it.k == "later" && Follows.bare(it.url) == b } }
    private fun put(l: List<Pin>) { list = l; ver++; val s = l.toList(); gone.values.removeAll { now - it > 180 * 86400_000L }; val g = HashMap(gone); App.bg.execute { if (s.isEmpty() && g.isEmpty()) f.delete() else App.write(f, json(s, g).toString()) }; for (t in Browser.tabs) t.web?.pins() }
    /** 넣기. 같은 페이지의 나중에 볼 자리는 하나: 새 자리로 바꿈 */
    fun add(k: String, u: String, title: String, spot: JSONObject, text: String = ""): Pin? { val old = if (k == "later") later(u) else null; if (old == null && all.size >= 5000) return null; val p = Pin.read(JSONObject().put("id", old?.id ?: java.util.UUID.randomUUID().toString().replace("-", "").take(10)).put("k", k).put("m", now).put("at", now).put("url", u).put("title", title).put("text", text).put("spot", spot)) ?: return null; put(listOf(p) + all.filter { it.id != p.id }); return p }
    private fun swap(id: String, f: (Pin) -> Pin?): Boolean { val p = get(id) ?: return false; val n = f(p) ?: return false; put(all.map { if (it.id == id) n else it }); return true }
    fun edit(id: String, text: String): Boolean { val s = text.replace("\r\n", "\n").trim().take(10000); return swap(id) { if (it.k == "note" && s.isEmpty() || it.text == s) null else it.with(now, text = s) } }
    fun move(id: String, dx: Double, dy: Double) { if (!dx.isNaN() && !dy.isNaN()) swap(id) { it.with(now, dx = dx.coerceIn(-4000.0, 4000.0), dy = dy.coerceIn(-4000.0, 4000.0)) } }
    fun shut(id: String, v: Boolean) { swap(id) { if (it.shut == v) null else it.with(now, shut = v) } }
    fun remove(ids: Collection<String>, say: String) { val g = all.filter { it.id in ids }; if (g.isEmpty()) return; for (p in g) gone[p.id] = now; put(all - g.toSet()); Browser.push(say) { for (p in g) gone.remove(p.id); put((all + g.filter { get(it.id) == null }.map { it.with(now) }).sortedByDescending { it.at }) } }
    fun json(l: List<Pin>, g: Map<String, Long>): JSONObject = JSONObject().put("v", 1).put("kind", "connet-pins").put("pins", JSONArray(l.map { it.json() })).put("gone", JSONObject(g))
    /** 파일의 것을 합침: 나중에 바뀐 것이 이김 */
    fun merge(d: JSONObject): Int { val l = all.toMutableList(); val n = merge(l, gone, d, now); if (n > 0) put(l.sortedByDescending { it.at }); return n }
    internal fun merge(l: MutableList<Pin>, gone: MutableMap<String, Long>, d: JSONObject, now: Long): Int {
        var n = 0; for ((k, t) in longs(d, "gone")) { if (t > now + 60000) continue; val x = l.find { it.id == k }; if (x != null && x.m < t) { l.remove(x); n++ }; gone[k] = maxOf(gone[k] ?: 0, t) }
        for (o in objs(d, "pins").take(5000)) { val p = Pin.read(o) ?: continue; if ((gone[p.id] ?: -1) >= p.m) continue; val x = l.find { it.id == p.id } ?: if (p.k == "later") l.find { it.k == "later" && Follows.bare(it.url) == Follows.bare(p.url) } else null; if (x != null && x.m >= p.m) continue; if (x != null) l.remove(x); l.add(p); n++ }; return n
    }

    // ── 페이지에서 ──
    /** 다음 두드림에 쪽지를 붙일 탭 */ var picking by mutableStateOf<Tab?>(null)
    private fun ok(t: Tab): Boolean { if (t.hidden) { Ui.toast(T("개인 · 임시 탭의 페이지는 남기지 않습니다", "Pages in private and temporary tabs are not kept")); return false }; if (t.web == null || !Urls.isWeb(t.url) || t.error != null) { Ui.toast(T("웹 페이지에서 쓸 수 있습니다", "This works on web pages")); return false }; return true }
    private fun lost() = Ui.toast(T("이 페이지의 자리를 읽지 못했습니다", "Could not read your place on this page"))
    fun keep(t: Tab) { if (!ok(t)) return; val u = t.url; val tt = t.title; val had = later(u) != null; t.web!!.ask("here", JSONArray(listOf("later", 0, 0))) { v -> val s = v as? JSONObject; val p = s?.let { add("later", u, tt, it) }; if (p == null) lost() else Ui.toast((if (had) T("읽던 자리를 새로 남겼습니다", "Your place was updated") else T("나중에 볼 자리로 남겼습니다", "Your place was saved")) + (if (p.where.isNotEmpty()) "  ·  " + p.where else ""), T("보기", "Show")) { Ui.open("later") } } }
    /** x, y = 페이지 틀 안의 px. 고른 글이 있으면 그 글에. ready = 자리를 읽은 뒤 (글 고르기를 끝내도 되는 때) */
    fun stick(t: Tab, x: Float, y: Float, ready: () -> Unit = {}) {
        if (!ok(t)) { ready(); return }; val v = t.web!!; @Suppress("DEPRECATION") val k = v.scale; val u = t.url; val tt = t.title
        v.ask("here", JSONArray(listOf("note", (x / k).toDouble(), (y / k).toDouble()))) { r -> ready(); val s = r as? JSONObject; if (s == null) lost() else Ui.ask(Ask.Write(null, T("쪽지 붙이기", "Stick a note"), "", s.optString("q").let { if (it.isNotEmpty()) "“" + it.take(80) + "”" else T("누른 자리에 붙입니다", "It goes where you tapped") }, many = true) { x1 -> if (!x1.isNullOrBlank()) add("note", u, tt, s, x1) }) }
    }
    fun told(t: Tab, o: JSONObject) { if (t.hidden) return; val p = get(o.optString("id")) ?: return; if (p.k != "note" || Follows.bare(p.url) != Follows.bare(t.url)) return; when (o.optString("op")) { "shut" -> shut(p.id, o.optBoolean("v")); "move" -> move(p.id, o.optDouble("dx"), o.optDouble("dy")); "del" -> remove(listOf(p.id), T("쪽지를 뗐습니다", "Note removed")); "edit" -> write(p) } }
    fun write(p: Pin) = Ui.ask(Ask.Write(null, if (p.k == "note") T("쪽지 고치기", "Edit note") else T("메모", "Memo"), p.text, p.quote.take(80), many = true) { x -> if (x != null) edit(p.id, x) })
    fun words(): JSONObject = JSONObject().put("open", T("쪽지 펴기", "Open note")).put("edit", T("고치기", "Edit")).put("fold", T("접기", "Fold")).put("del", T("떼기", "Remove")).put("lost", T("붙였던 글을 페이지에서 찾지 못했습니다", "The text it was stuck to is no longer on the page")).put("move", T("끌어서 옮기기", "Drag to move"))
    fun colors(): JSONObject { val l = NowThemes.lookNow(App.ctx)
        fun h(c: androidx.compose.ui.graphics.Color) = Clr.hex(c.toArgb())
        return JSONObject().put("surface", h(l.surface)).put("surface2", h(l.surface2)).put("text", h(l.text)).put("sub", h(l.sub)).put("ctl", h(l.ctl)).put("accent", h(l.accent)).put("onAccent", h(l.onAccent)) }
    /** 목록에서 열기: 열려 있는 탭이 있으면 그 탭에서 */
    fun open(p: Pin) {
        Ui.page = null; Ui.closeInput(); if (Ui.overOpen) Ui.overview(false); val b = Follows.bare(p.url); val live = Browser.tabs.find { !it.hidden && it.web != null && it.progress == 100 && it.error == null && Follows.bare(it.url) == b }
        if (live != null) { Browser.select(live); if (p.k == "note") { live.pinShow = p.id; live.web?.pins(true) } else live.web?.goSpot(p.spot) }
        else { val c = Browser.cur; val go: (Tab) -> Unit = { t -> if (p.k == "note") t.pinShow = p.id else t.goal = p.spot }; if (c != null && c.start && c.mode == Mode.NORMAL) { go(c); c.load(p.url, how = "link") } else Browser.open("", null, mode = Mode.NORMAL)?.let { go(it); it.load(p.url, how = "link") } }
        if (p.k == "later") Ui.toast(T("읽던 자리로 갑니다", "Going to where you left off"), T("목록에서 빼기", "Take off the list")) { remove(listOf(p.id), T("목록에서 뺐습니다", "Taken off the list")) }
    }
}

/** 쪽지를 붙일 곳 고르기: 한 번 두드리면 그 자리에 */
@Composable
fun PinLayer(t: Tab) { val l = LocalLook.current
    Box(Modifier.fillMaxSize().semantics { contentDescription = T("쪽지 붙일 곳 고르기", "Choose where the note goes") }.pointerInput(t) { detectTapGestures { p -> Pins.picking = null; Pins.stick(t, p.x, p.y) } }) {
        Row(Modifier.align(Alignment.TopCenter).padding(12.dp).shadow(8.dp, RoundedCornerShape(14.dp)).clip(RoundedCornerShape(14.dp)).background(l.surface).border(1.dp, l.accent, RoundedCornerShape(14.dp)).padding(start = 16.dp, end = 4.dp), verticalAlignment = Alignment.CenterVertically) { Txt(T("붙일 곳을 두드리세요", "Tap where the note should go"), size = 14); IconBtn(Icons.Outlined.Close, T("그만두기", "Cancel"), size = 46.dp) { Pins.picking = null } }
    }
}

@Composable
fun PinsPage(k: String) {
    val l = LocalLook.current; var q by remember { mutableStateOf("") }; Pins.ver; val of = Pins.all.filter { it.k == k }; val list = of.filter { q.isBlank() || listOf(it.title, it.text, it.url, it.quote).any { s -> s.contains(q.trim(), true) } }; val note = k == "note"
    fun more(p: Pin) = Ui.ask(Ask.Pick(null, p.title.ifBlank { Urls.pretty(p.url) }, Urls.pretty(p.url), listOf("edit" to if (note) T("쪽지 고치기", "Edit note") else T("메모 쓰기", "Write a memo"), "file" to T("파일로 보내기", "Export as a file"), "del" to if (note) T("떼기", "Remove") else T("목록에서 빼기", "Take off the list"))) { when (it) { "edit" -> Pins.write(p); "file" -> Pack.save(p.title.ifBlank { "ConNet" }.take(40) + ".cnpins", Pins.json(listOf(p), emptyMap())); "del" -> Pins.remove(listOf(p.id), if (note) T("쪽지를 뗐습니다", "Note removed") else T("목록에서 뺐습니다", "Taken off the list")) } })
    Frame(if (note) T("붙인 쪽지", "Notes on pages") else T("나중에 볼 자리", "Read later"), if (of.isEmpty()) null else q, { q = it }, T("제목 · 글 · 주소로 찾기", "Search title, text or address"), { if (of.isNotEmpty()) IconBtn(Icons.Outlined.FileUpload, T("보내기", "Export")) { Pack.save((if (note) T("붙인 쪽지", "notes") else T("나중에 볼 자리", "later")) + ".cnpins", Pins.json(of, emptyMap())) }; IconBtn(Icons.Outlined.FileOpen, T("가져오기", "Import")) { Pack.open() } }) {
        item { NowSegments(listOf(T("나중에 볼 자리", "Read later"), T("붙인 쪽지", "Notes")), if (note) 1 else 0, Modifier.padding(horizontal = 12.dp, vertical = 4.dp).fillMaxWidth()) { Ui.page = if (it == 0) "later" else "pins" } }
        if (list.isEmpty()) item { NowEmpty(if (q.isNotBlank()) T("찾는 것이 없습니다.", "Nothing found.") else if (note) T("붙인 쪽지가 없습니다. 페이지의 글을 고르고 '쪽지 붙이기'를 누르거나, 메뉴에서 쪽지 붙이기를 고르세요.", "No notes yet. Select text on a page and tap 'Stick a note', or choose it in the menu.") else T("남긴 자리가 없습니다. 읽던 페이지에서 메뉴 › 나중에 이 자리를 누르면 그 줄부터 다시 볼 수 있습니다.", "Nothing saved yet. On a page, choose menu › Read later to come back to that exact line.")) }
        for (p in list) item(p.id) {
            Row(Modifier.fillMaxWidth().clip(l.btn).combinedClickable(role = Role.Button, onLongClick = { more(p) }) { Pins.open(p) }.padding(start = 12.dp, top = 9.dp, bottom = 9.dp), Arrangement.spacedBy(14.dp)) {
                SiteIcon(Urls.host(p.url), null, 24.dp); Column(Modifier.weight(1f), Arrangement.spacedBy(2.dp)) { if (note) Txt(p.text, lines = 8); if (note) Sub(p.title.ifBlank { Urls.pretty(p.url) }, lines = 1) else Txt(p.title.ifBlank { Urls.pretty(p.url) }, lines = 2); if (!note && p.text.isNotEmpty()) Txt(p.text, size = 14, lines = 6); if (p.quote.isNotEmpty()) Sub("“${p.quote}”", lines = 2); Sub(listOf(Urls.host(p.url), Fmt.ago(p.at), if (note) "" else p.where).filter { it.isNotEmpty() }.joinToString("  ·  "), lines = 1) }
                IconBtn(Icons.Outlined.MoreHoriz, T("더 보기", "More"), size = 42.dp, tint = l.sub) { more(p) }
            }
        }
        item("note") { Sub(T("이 기기에만 있습니다. 개인 · 임시 탭의 페이지는 남기지 않습니다.", "Kept on this device only. Pages in private and temporary tabs are not kept."), Modifier.padding(horizontal = 12.dp, vertical = 14.dp)) }
    }
}
