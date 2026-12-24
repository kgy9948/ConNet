// 페이지 고치기: 사이트마다 숨김 · 옮김 · 크기 · 색 · 글 바꿈 규칙 (형식은 FORMATS.md 5, PC 판 src/Store/Fixes.cs 와 같음). 여기 있는 값 말고는 페이지에 아무것도 넣지 않음
package com.namulabs.connet

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.setValue
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject

data class Fix(val id: String, val m: Long, val on: Boolean, val site: String, val path: String, val sel: String, val was: String, val act: String, val x: Double = 0.0, val y: Double = 0.0, val w: Double = 0.0, val h: Double = 0.0, val z: Double = 1.0, val fg: String = "", val bg: String = "", val text: String = "") {
    fun json(): JSONObject { val d = JSONObject().put("id", id).put("m", m).put("on", on).put("site", site).put("path", path).put("sel", sel).put("was", was).put("do", act); when (act) { "move" -> d.put("x", x).put("y", y); "size" -> d.put("w", w).put("h", h); "zoom" -> d.put("z", z); "color" -> d.put("fg", fg).put("bg", bg); "name", "text" -> d.put("text", text) }; return d }
    /** 아무것도 바꾸지 않는 값 (제자리 · 100% · 색 없음) */
    val empty get() = act == "move" && x == 0.0 && y == 0.0 || act == "size" && w == 0.0 && h == 0.0 || act == "zoom" && kotlin.math.abs(z - 1) < .005 || act == "color" && fg.isEmpty() && bg.isEmpty()
    fun hits(host: String, p: String) = (host == site || host.endsWith(".$site")) && (path.isEmpty() || if (path.endsWith("*")) p.startsWith(path.dropLast(1)) else p == path)
    val words get() = act == "name" || act == "text"
    /** 사람이 읽는 한 줄 */
    fun say(): String { fun s(v: Double) = Math.round(v).toString()
        return when (act) { "hide" -> T("숨김", "Hidden"); "move" -> T("옮김: ", "Moved: ") + listOfNotNull(if (x > 0) T("오른쪽으로 ${s(x)}", "right ${s(x)}") else if (x < 0) T("왼쪽으로 ${s(-x)}", "left ${s(-x)}") else null, if (y > 0) T("아래로 ${s(y)}", "down ${s(y)}") else if (y < 0) T("위로 ${s(-y)}", "up ${s(-y)}") else null).joinToString(", ")
        "size" -> { val k = T("그대로", "same"); T("크기: ", "Size: ") + (if (w > 0) s(w) else k) + " × " + if (h > 0) s(h) else k }; "zoom" -> T("${s(z * 100)}% 로 보임", "Shown at ${s(z * 100)}%"); "color" -> T("색: ", "Colour: ") + listOfNotNull(fg.takeIf { it.isNotEmpty() }?.let { T("글자 ", "text ") + it }, bg.takeIf { it.isNotEmpty() }?.let { T("바탕 ", "back ") + it }).joinToString(", "); else -> T("글 바꿈: ", "Text: ") + "“" + text.replace('\n', ' ').let { if (it.length > 60) it.take(60) + "…" else it } + "”" } }
    companion object {
        private val COL = Regex("^#[0-9a-fA-F]{6}$"); private val ID = Regex("^[A-Za-z0-9]{1,24}$"); private val SITE = Regex("""^[^\s/?#@\\:]{1,253}$"""); private val KINDS = setOf("hide", "move", "size", "zoom", "color", "name", "text")
        /** 모르는 종류 · 이상한 값이면 null */
        fun read(o: JSONObject): Fix? {
            fun n(k: String, lo: Double, hi: Double): Double { val v = o.optDouble(k, 0.0); return if (v.isNaN() || v.isInfinite()) 0.0 else Math.round(v.coerceIn(lo, hi) * 100) / 100.0 }; fun c(k: String) = o.optString(k).let { if (COL.matches(it)) it else "" }
            val sel = o.optString("sel").trim(); val path = o.optString("path"); val site = o.optString("site").lowercase(); val act = o.optString("do"); val id = o.optString("id")
            if (!ID.matches(id) || !SITE.matches(site) || path.length > 1000 || path.isNotEmpty() && path[0] != '/' || sel.isEmpty() || sel.length > 400 || sel.any { it in "{}\n\r@;<" } || act !in KINDS) return null
            val f = Fix(id, o.optLong("m"), o.optBoolean("on", true), site, path, sel, o.optString("was").take(60), act)
            return when (act) { "move" -> f.copy(x = n("x", -20000.0, 20000.0), y = n("y", -20000.0, 20000.0)); "size" -> f.copy(w = n("w", 0.0, 20000.0), h = n("h", 0.0, 20000.0)); "zoom" -> f.copy(z = n("z", 0.0, 3.0).coerceAtLeast(.3)); "color" -> f.copy(fg = c("fg"), bg = c("bg")); "name", "text" -> f.copy(text = o.optString("text").take(20000)); else -> f }
        }
        fun pathOf(u: String): String = runCatching { java.net.URI(u.substringBefore('#').substringBefore('?')).rawPath }.getOrNull().let { if (it.isNullOrEmpty()) "/" else it }
    }
}

object Fixes {
    /** 어느 줄에서든 읽을 수 있음 (바꾸는 것은 화면 줄에서만) */
    @Volatile private var list: List<Fix>? = null; private val gone = HashMap<String, Long>(); private val undos = ArrayDeque<List<Fix>>(); private val f get() = App.file("fixes.json"); var ver by mutableIntStateOf(0); private set; val undo get() = undos.size
    val all: List<Fix> get() = list ?: synchronized(this) { list ?: (runCatching { if (f.exists()) JSONObject(f.readText()) else null }.onFailure { Log.w("fixes $it") }.getOrNull()?.let { d -> gone.putAll(longs(d, "gone")); objs(d, "rules").mapNotNull(Fix::read).distinctBy { it.id } } ?: emptyList()).also { list = it } }
    fun forPage(host: String, path: String, off: Boolean = false): List<Fix> { val l = all; if (l.isEmpty() || host.isEmpty()) return emptyList(); return l.filter { (it.on || off) && it.hits(host, path) } }
    fun forUrl(u: String, off: Boolean = false) = if (all.isEmpty() || !Urls.isWeb(u)) emptyList() else forPage(Urls.host(u), Fix.pathOf(u), off)
    private fun put(l: List<Fix>, mark: Boolean = true) { if (mark) { undos.addLast(all); if (undos.size > 50) undos.removeFirst() }; list = l; ver++; val g = synchronized(this) { HashMap(gone) }; App.bg.execute { if (l.isEmpty() && g.isEmpty()) f.delete() else App.write(f, json(l, g).toString()) }; for (t in Browser.tabs) t.web?.fixes() }
    private val now get() = System.currentTimeMillis()
    /** 규칙 하나를 넣음. 같은 부분에 같은 종류가 있으면 바꿈. 바꾸는 것이 없는 값이면 뺌 */
    fun set(n: Fix): Boolean {
        val l = all; val r = Fix.read(n.copy(id = Follows.newId(), m = now, on = true).json()) ?: return false; val i = l.indexOfFirst { it.site == r.site && it.path == r.path && it.sel == r.sel && (it.act == r.act || it.words && r.words) }
        if (i < 0) { if (r.empty || l.size >= 3000) return false; put(l + r) } else if (r.empty) { gone[l[i].id] = now; put(l - l[i]) } else put(l.toMutableList().also { it[i] = r.copy(id = l[i].id, was = l[i].was.ifEmpty { r.was }) }); return true
    }
    fun turn(x: Fix, on: Boolean) { val i = all.indexOfFirst { it.id == x.id }; if (i >= 0 && all[i].on != on) put(all.toMutableList().also { it[i] = it[i].copy(on = on, m = now) }) }
    /** 이미 고친 것의 범위를 이 페이지만 ↔ 사이트 전체로 */
    fun repath(l: List<Fix>, path: String) { val s = l.filter { it.path != path }.map { it.id }.toSet(); if (s.isNotEmpty()) put(all.map { if (it.id in s) it.copy(path = path, m = now) else it }) }
    fun remove(l: List<Fix>) { val s = l.map { it.id }.toSet(); val left = all.filter { it.id !in s }; if (left.size == all.size) return; for (x in s) gone[x] = now; put(left) }
    fun undo(): Boolean { val b = undos.removeLastOrNull() ?: return false; val c = all; for (x in c) if (b.none { it.id == x.id }) gone[x.id] = now; put(b.map { x -> gone.remove(x.id); if (c.any { it == x }) x else x.copy(m = now) }, false); return true }
    fun json(l: List<Fix>, g: Map<String, Long>): JSONObject = JSONObject().put("v", 1).put("kind", "connet-fixes").put("rules", JSONArray(l.map { it.json() })).put("gone", JSONObject(g))
    fun merge(d: JSONObject): Int {
        var n = 0; val l = all.toMutableList(); for ((k, t) in longs(d, "gone")) { if (t > now + 60000) continue; val x = l.find { it.id == k }; if (x != null && x.m < t) { l.remove(x); n++ }; gone[k] = maxOf(gone[k] ?: 0, t) }
        for (o in objs(d, "rules").take(3000)) { val r = Fix.read(o) ?: continue; if ((gone[r.id] ?: -1) >= r.m) continue; val i = l.indexOfFirst { it.id == r.id }; if (i < 0) { l.add(r); n++ } else if (l[i].m < r.m) { l[i] = r; n++ } }
        if (n > 0) put(l); return n
    }
}
