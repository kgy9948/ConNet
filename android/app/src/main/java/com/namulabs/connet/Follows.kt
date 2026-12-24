// 바뀐 곳: 따라가는 페이지(또는 그 한 부분)의 글을 이 기기에만 남기고, 앞의 글과 견주어 새 줄 · 없어진 줄 · 달라진 숫자를 찾음 (형식은 FORMATS.md 6, PC 판 src/Store/Follows.cs 와 같음)
package com.namulabs.connet

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.setValue
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject

class Snap(val t: Long, val text: String)
class Follow(val id: String, val url: String) {
    var m = 0L; var title = ""; var sel = ""; var hint = ""; var unit = ""; var num = ""; var err = ""; var box = ""; var last = 0L; var seen = 0L; var every = 60; var tell = true
    var snaps: List<Snap> = emptyList(); var nums: List<Pair<Long, Double>> = emptyList()
    /** 아직 보지 않은 바뀐 곳이 있음 */ val fresh get() = snaps.size > 1 && snaps.last().t > seen
    val name get() = title.ifBlank { Urls.pretty(url) }
    fun copy() = Follow(id, url).also { it.m = m; it.title = title; it.sel = sel; it.hint = hint; it.unit = unit; it.num = num; it.err = err; it.box = box; it.last = last; it.seen = seen; it.every = every; it.tell = tell; it.snaps = snaps; it.nums = nums }
    fun json(): JSONObject = JSONObject().put("id", id).put("m", m).put("url", url).put("title", title).put("sel", sel).put("hint", hint).put("every", every).put("tell", tell).put("snaps", JSONArray(snaps.map { JSONObject().put("t", it.t).put("text", it.text) })).put("nums", JSONArray(nums.map { JSONArray().put(it.first).put(it.second) })).put("unit", unit).put("num", num).put("last", last).put("seen", seen).put("err", err).put("box", box)
    companion object {
        val STEPS = listOf(0, 15, 60, 360, 1440, 10080)
        fun every(m: Int) = when (m) { 0 -> T("직접 할 때만", "Only by hand"); 15 -> T("15분마다", "Every 15 minutes"); 60 -> T("1시간마다", "Every hour"); 360 -> T("6시간마다", "Every 6 hours"); 1440 -> T("하루마다", "Every day"); else -> T("일주일마다", "Every week") }
        fun read(o: JSONObject): Follow? {
            val u = o.optString("url"); val id = o.optString("id"); if (!Urls.isWeb(u) || u.length > 8000 || id.isEmpty() || id.length > 24 || !id.all { it.isLetterOrDigit() }) return null; val f = Follow(id, u)
            f.m = o.optLong("m"); f.title = o.optString("title").take(300); f.sel = o.optString("sel").take(400); f.hint = o.optString("hint").take(80); f.every = o.optInt("every", 60).let { if (it in STEPS) it else 60 }; f.tell = o.optBoolean("tell", true); f.unit = o.optString("unit").take(8); f.num = o.optString("num").take(300); f.last = o.optLong("last"); f.seen = o.optLong("seen"); f.err = o.optString("err").take(200); f.box = o.optString("box").take(24)
            val s = o.optJSONArray("snaps"); if (s != null) f.snaps = (maxOf(0, s.length() - 12) until s.length()).mapNotNull { k -> s.optJSONObject(k)?.let { Snap(it.optLong("t"), it.optString("text").take(200_000)) } }
            val n = o.optJSONArray("nums"); if (n != null) f.nums = (maxOf(0, n.length() - 1000) until n.length()).mapNotNull { k -> n.optJSONArray(k)?.takeIf { it.length() == 2 }?.let { it.optLong(0) to it.optDouble(1) } }.filter { !it.second.isNaN() }; return f
        }
    }
}

object Follows {
    var all: List<Follow> = emptyList(); private set; private val gone = HashMap<String, Long>(); var ver by mutableIntStateOf(0); private set
    private var loaded = false; private val wait = ArrayList<() -> Unit>(); private val f get() = App.file("follow.json"); internal val now get() = System.currentTimeMillis()
    val any get() = all.isNotEmpty(); val fresh get() = all.count { it.fresh }
    /** 파일이 없으면 하는 일도 없음 (배경 줄에서) */
    fun load() { val d = runCatching { if (f.exists()) JSONObject(f.readText()) else null }.onFailure { Log.w("follow $it") }.getOrNull(); val l = if (d == null) emptyList() else objs(d, "items").mapNotNull(Follow::read).distinctBy { it.id }; val g = if (d == null) emptyMap() else longs(d, "gone"); App.main.post { if (!loaded) { loaded = true; all = l + all; gone.putAll(g); if (l.isNotEmpty()) { ver++; Watch.plan() }; wait.forEach { it() }; wait.clear() } } }
    fun whenReady(r: () -> Unit) { if (loaded) r() else wait.add(r) }
    fun get(id: String) = all.find { it.id == id }
    fun bare(u: String): String { val h = u.indexOf('#'); return if (h > 0 && !(h + 1 < u.length && (u[h + 1] == '/' || u[h + 1] == '!'))) u.substring(0, h) else u }
    fun forUrl(u: String): List<Follow> { if (all.isEmpty()) return emptyList(); val b = bare(u); return all.filter { bare(it.url) == b } }
    fun due(t: Long) = all.filter { it.every > 0 && t - it.last >= (if (it.err.isNotEmpty()) minOf(it.every, 60) else it.every) * 60000L }.minByOrNull { it.last }
    fun add(url: String, title: String, sel: String, raw: String, box: String): Follow {
        val f = Follow(newId(), url); val text = Diff.clean(raw); f.title = title.take(300); f.sel = sel; f.box = box; f.tell = Opts.on("follow.tell"); f.every = Opts.int("follow.every").let { if (it in Follow.STEPS) it else 60 }; if (sel.isNotEmpty()) f.hint = text.replace('\n', ' ').take(80)
        f.m = now; f.last = f.m; f.seen = f.m; f.snaps = listOf(Snap(f.m, text)); count(f, text, f.m); all = listOf(f) + all; save(); return f
    }
    fun newId() = java.util.UUID.randomUUID().toString().take(8)
    /** 그래프로 볼 숫자: 고른 것, 아니면 부분에 숫자가 하나뿐일 때 그것 */
    internal fun count(f: Follow, text: String, t: Long) {
        val l = Diff.numbers(text); val n = (if (f.num.isNotEmpty()) l.find { it.key == f.num } else if (f.sel.isNotEmpty() && l.size == 1) l[0] else null) ?: return
        if (n.unit.isNotEmpty()) f.unit = n.unit; if (f.nums.isEmpty() || f.nums.last().second != n.value) f.nums = (f.nums + (t to n.value)).takeLast(1000)
    }
    fun pickNum(f: Follow, key: String) { f.num = key; f.nums = emptyList(); f.unit = ""; for (s in f.snaps) count(f, s.text, s.t); change(f) }
    /** 새로 읽은 글을 넣음. 달라졌으면 달라진 줄들 (같으면 null). 견주기는 배경 줄에서 끝낸 것을 받음 */
    fun put(f: Follow, text: String, d: List<Diff.Row>?, t: Long): List<Diff.Row>? { f.last = t; f.err = ""; if (d.isNullOrEmpty()) { save(); return null }; f.snaps = (f.snaps + Snap(t, text)).takeLast(12); count(f, text, t); f.m = t; save(); return d }
    /** 따라가기 시작한 직후: 앞으로 견줄 때와 같은 방식으로 읽은 글을 처음 글로 삼음 */
    fun rebase(f: Follow, text: String) { if (text.isEmpty()) return; val t = now; f.snaps = listOf(Snap(t, text)); f.last = t; f.seen = t; f.err = ""; f.nums = emptyList(); count(f, text, t); save() }
    fun fail(f: Follow, why: String) { f.last = now; f.err = why; save() }
    fun change(f: Follow) { f.m = now; save() }
    fun see(f: Follow) { if (f.fresh) { f.seen = now; save() }; Watch.quiet(f) }
    fun remove(f: Follow) { val i = all.indexOf(f); if (i < 0) return; all = all - f; gone[f.id] = now; save(); Watch.quiet(f); Browser.push(T("더는 따라가지 않습니다", "No longer following")) { if (get(f.id) == null) { f.m = now; gone.remove(f.id); all = all.toMutableList().also { it.add(i.coerceAtMost(it.size), f) }; save() } } }
    fun json(l: List<Follow>, g: Map<String, Long>): JSONObject = JSONObject().put("v", 1).put("kind", "connet-follow").put("items", JSONArray(l.map { it.json() })).put("gone", JSONObject(g))
    /** 파일의 목록을 합침: 나중에 바뀐 것이 이김 */
    fun merge(d: JSONObject): Int {
        var n = 0; val l = all.toMutableList(); for ((k, t) in longs(d, "gone")) { if (t > now + 60000) continue; val x = l.find { it.id == k }; if (x != null && x.m < t) { l.remove(x); n++ }; gone[k] = maxOf(gone[k] ?: 0, t) }
        for (o in objs(d, "items").take(500)) { val f = Follow.read(o) ?: continue; if ((gone[f.id] ?: -1) >= f.m) continue; if (f.box !in Opts.words("boxes")) f.box = ""; val i = l.indexOfFirst { it.id == f.id }; if (i < 0) { l.add(f); n++ } else if (l[i].m < f.m) { l[i] = f; n++ } }
        all = l; if (n > 0) save(); return n
    }
    private var pend = false
    private fun save() { ver++; Watch.plan(); if (pend) return; pend = true; App.main.postDelayed(::flush, 600) }
    /** 배경에서 확인한 뒤 앱이 바로 꺼져도 남도록 */
    fun flush() { if (!pend) return; pend = false; val l = all.map { it.copy() }; gone.values.removeAll { now - it > 180 * 86400_000L }; val g = HashMap(gone); App.bg.execute { if (l.isEmpty() && g.isEmpty()) f.delete() else App.write(f, json(l, g).toString()) } }
}
internal fun objs(d: JSONObject, k: String): List<JSONObject> { val a = d.optJSONArray(k) ?: return emptyList(); return (0 until a.length()).mapNotNull { a.optJSONObject(it) } }
internal fun longs(d: JSONObject, k: String): Map<String, Long> { val o = d.optJSONObject(k) ?: return emptyMap(); return o.keys().asSequence().associateWith { o.optLong(it) } }

/** 글 다듬기 · 견주기 · 숫자 찾기 */
object Diff {
    private val AGO = Regex("""^(방금( ?전)?|어제|오늘|조금 전|\d+\s*(초|분|시간|일|주일?|개월|달|년)\s*전|just now|yesterday|(about |an? |\d+\s*)(s|sec|second|m|min|minute|h|hr|hour|d|day|w|week|mo|month|y|yr|year)s?\.?\s+ago)$""", RegexOption.IGNORE_CASE)
    val NUM = Regex("""(?<![\d.,])\d{1,3}(?:,\d{3})+(?:\.\d+)?|\d+(?:\.\d+)?"""); private val SP = Regex("[\\s\\u00A0\\u200B\\u200C\\u200D\\uFEFF]+")
    /** 줄마다 빈칸을 하나로. 빈 줄과 '3분 전' 처럼 때만 적힌 줄은 뺌 */
    fun clean(s: String): String { val sb = StringBuilder(); var n = 0; for (l0 in s.replace('\r', '\n').split('\n')) { val l = SP.replace(l0, " ").trim().take(2000); if (l.isEmpty() || AGO.matches(l)) continue; if (++n > 3000 || sb.length + l.length > 200_000) break; if (sb.isNotEmpty()) sb.append('\n'); sb.append(l) }; return sb.toString() }
    /** k: new(새 줄 b) · gone(없어진 줄 a) · num(숫자만 달라짐 a → b) */
    class Row(val k: String, val a: String = "", val b: String = "")
    fun zero(s: String) = NUM.replace(s, "0")
    fun compare(old: String, now: String): List<Row> {
        val a = if (old.isEmpty()) emptyList() else old.split('\n'); val b = if (now.isEmpty()) emptyList() else now.split('\n'); var s = 0; var ea = a.size; var eb = b.size; while (s < ea && s < eb && a[s] == b[s]) s++; while (ea > s && eb > s && a[ea - 1] == b[eb - 1]) { ea--; eb-- }
        val n = ea - s; val m = eb - s; val r = ArrayList<Row>(); val gone = ArrayList<String>(); val add = ArrayList<String>()
        fun flush() {      // 같은 자리에서 숫자만 다른 줄끼리 짝을 지음
            var k = 0; for (g in gone) { val z = zero(g); val j = if (g.any { it.isDigit() }) (k until add.size).firstOrNull { zero(add[it]) == z } ?: -1 else -1; if (j < 0) { r.add(Row("gone", a = g)); continue }; while (k < j) r.add(Row("new", b = add[k++])); r.add(Row("num", g, add[j])); k = j + 1 }
            while (k < add.size) r.add(Row("new", b = add[k++])); gone.clear(); add.clear()
        }
        val w = m + 1; val L = ShortArray((n + 1) * w); for (i in n - 1 downTo 0) for (j in m - 1 downTo 0) L[i * w + j] = if (a[s + i] == b[s + j]) (L[(i + 1) * w + j + 1] + 1).toShort() else maxOf(L[(i + 1) * w + j], L[i * w + j + 1])
        var x = 0; var y = 0; while (x < n || y < m) { if (x < n && y < m && a[s + x] == b[s + y]) { flush(); x++; y++ } else if (y >= m || x < n && L[(x + 1) * w + y] >= L[x * w + y + 1]) gone.add(a[s + x++]) else add.add(b[s + y++]) }; flush()
        // 자리만 옮긴 줄은 바뀐 것이 아님
        for (g in r.filter { it.k == "gone" }) { val q = r.find { it.k == "new" && it.b == g.a } ?: continue; r.remove(g); r.remove(q) }; return r
    }
    class Num(val key: String, val text: String, val unit: String, val line: String, val value: Double, val at: Int)
    /** 글 안의 숫자들. key = 숫자를 0 으로 바꾼 줄 + 그 줄에서 몇 번째 (값이 달라져도 같은 숫자를 찾게) */
    fun numbers(text: String, max: Int = 200): List<Num> { val l = ArrayList<Num>(); for (line in text.split('\n')) { var i = 0; var z: String? = null; for (m in NUM.findAll(line)) { if (l.size >= max) return l; val v = m.value.replace(",", "").toDoubleOrNull() ?: continue; val k = z ?: zero(line).take(280).also { z = it }; val s = m.range.first; val neg = s > 0 && (line[s - 1] == '-' || line[s - 1] == '\u2212') && (s == 1 || line[s - 2] == ' '); l.add(Num(k + "|" + i++, m.value, unit(line, s, m.range.last + 1), line, if (neg) -v else v, s)) } }; return l }
    private fun unit(s: String, a: Int, b: Int): String { var e = b; if (e + 1 < s.length && s[e] == ' ' && s[e + 1] in "%°℃℉원개명건점") e++; val q = e; while (e < s.length && e - q < 6 && (s[e].isLetter() || s[e] in "%°℃℉/")) e++; if (e > q) return s.substring(q, e); var p = a - 1; if (p >= 0 && s[p] == ' ') p--; return if (p >= 0 && Character.getType(s[p]) == Character.CURRENCY_SYMBOL.toInt()) s[p].toString() else "" }
    private fun cut(s: String, n: Int) = if (s.length > n) s.take(n).trimEnd() + "…" else s
    /** 알림에 쓸 한 줄: 바뀐 것 자체 */
    fun say(l: List<Row>): String {
        if (l.isEmpty()) return ""; val more = if (l.size > 1) T("  외 ${l.size - 1}곳", "  and ${l.size - 1} more") else ""; val n = l.find { it.k == "num" }; if (n != null) return line(n) + more
        val w = l.find { it.k == "new" }; return if (w != null) T("새 글: ", "New: ") + cut(w.b, 60) + more else T("없어짐: ", "Gone: ") + cut(l[0].a, 60) + more
    }
    /** 숫자가 달라진 줄 하나: "가격 12,000 → 11,000원" */
    fun line(r: Row): String { if (r.k != "num") return if (r.k == "new") "+ " + cut(r.b, 80) else "− " + cut(r.a, 80); val a = numbers(r.a); val b = numbers(r.b); val i = (0 until minOf(a.size, b.size)).firstOrNull { a[it].text != b[it].text }; if (i == null || r.b.length <= b[i].text.length + b[i].unit.length + 1) return cut(r.a, 40) + " → " + cut(r.b, 40); val pre = r.b.take(b[i].at).let { if (it.length > 30) "…" + it.takeLast(30) else it }; return pre + a[i].text + " → " + cut(r.b.substring(b[i].at), 34) }
}
