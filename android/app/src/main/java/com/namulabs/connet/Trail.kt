// 방문 경로: 어느 페이지에서 어느 페이지로 갔는지. 방문 기록과 같은 파일에 두고, 기록을 지우면 함께 지움 (형식은 FORMATS.md 7, PC 판 src/Store/Trail.cs 와 같음)
package com.namulabs.connet

import android.database.Cursor
import android.database.sqlite.SQLiteDatabase
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject

class Node(val id: String, var p: String, val u: String, val t: String, val at: Long, val how: String, val name: String = "") { var hit = false; val label get() = name.ifEmpty { t.ifBlank { Urls.pretty(u) } } }
/** 탭마다의 자리. 배경 줄(App.bg)에서만 만짐 */
class Way { @Volatile var node = ""; var url = ""; @Volatile var from = ""; var seat = ""; val ids = HashMap<String, String>() }

object Trail {
    private val db get() = Hist.db; private var made = false
    internal fun has(d: SQLiteDatabase): Boolean { if (!made) made = d.one("SELECT 1 FROM sqlite_master WHERE name='n'") != null; return made }
    private fun make(d: SQLiteDatabase) { if (has(d)) return; for (s in listOf("CREATE TABLE n(id TEXT PRIMARY KEY,p TEXT NOT NULL,u TEXT NOT NULL,t TEXT,host TEXT,at INTEGER,how TEXT,name TEXT)", "CREATE INDEX np ON n(p)", "CREATE INDEX na ON n(at)", "CREATE INDEX nu ON n(u)", "CREATE TABLE w(u TEXT PRIMARY KEY,at INTEGER,x TEXT)")) d.execSQL(s); made = true }
    private fun SQLiteDatabase.one(q: String, vararg a: String): String? = rawQuery(q, a).use { if (it.moveToFirst()) it.getString(0) else null }
    private const val COLS = "id,p,u,t,at,how,name"; private fun node(c: Cursor) = Node(c.getString(0), c.getString(1) ?: "", c.getString(2), c.getString(3) ?: "", c.getLong(4), c.getString(5) ?: "", c.getString(6) ?: "")
    private fun SQLiteDatabase.nodes(q: String, vararg a: String): ArrayList<Node> = rawQuery("SELECT $COLS FROM n $q", a).use { c -> val l = ArrayList<Node>(); while (c.moveToNext()) l.add(node(c)); l }
    private inline fun <T> SQLiteDatabase.tx(f: () -> T): T { beginTransaction(); try { return f().also { setTransactionSuccessful() } } finally { endTransaction() } }
    fun newId() = java.util.UUID.randomUUID().toString().replace("-", "").take(12)
    val on get() = Opts.on("history.on") && Opts.on("path.on")

    // ── 남기기 ──
    /** 탭이 새 자리에 옴. how: typed · link · moved · hist(앞뒤 · 새로 고침 · 되살리기) */
    fun came(t: Tab, url0: String, title: String, how0: String) {
        if (t.hidden || !Urls.isWeb(url0) || url0.length > 8000 || !on) return; val u = Follows.bare(url0); App.bg.execute { runCatching {
            val d = db ?: return@runCatching; val w = t.way; if (u == w.url && w.node.isNotEmpty()) return@runCatching; var how = how0
            if (w.seat.isNotEmpty()) { val s = w.seat; w.seat = ""; if (has(d) && d.one("SELECT 1 FROM n WHERE id=? AND u=?", s, u) != null) { d.execSQL("UPDATE n SET at=? WHERE id=?", arrayOf<Any>(System.currentTimeMillis(), s)); w.node = s; w.url = u; w.ids[u] = s; return@runCatching }; w.node = s; how = "moved" }
            if (how == "hist") { w.node = w.ids[u] ?: (if (has(d)) d.one("SELECT id FROM n WHERE u=? ORDER BY at DESC LIMIT 1", u) else null) ?: ""; w.url = u; if (w.node.isNotEmpty()) return@runCatching; how = "link" }
            val from = if (how == "typed") "" else w.node.ifEmpty { w.from }; if (w.node.isEmpty() && from.isNotEmpty()) how = "new"; w.node = step(d, from, u, title, how); w.from = ""; w.url = u; if (w.ids.size > 500) w.ids.clear(); w.ids[u] = w.node
        }.onFailure { Log.w("path $it") } }
    }
    /** 한 걸음. 같은 곳에서 같은 주소를 다시 열면 때만 고침 */
    private fun step(d: SQLiteDatabase, p0: String, u: String, title: String, how: String): String {
        make(d); val now = System.currentTimeMillis(); val t = title.take(300); val p = if (p0.isNotEmpty() && d.one("SELECT 1 FROM n WHERE id=?", p0) == null) "" else p0
        // 주소를 거듭 친 곳은 30분 안이고 아직 이어진 곳이 없으면 새 줄기를 만들지 않음
        val old = if (p.isNotEmpty()) d.one("SELECT id FROM n WHERE p=? AND u=? LIMIT 1", p, u) else d.one("SELECT id FROM n WHERE p='' AND u=? AND at>? AND NOT EXISTS(SELECT 1 FROM n c WHERE c.p=n.id) ORDER BY at DESC LIMIT 1", u, (now - 1800_000).toString())
        if (old != null) { d.execSQL("UPDATE n SET at=?,t=CASE WHEN ?<>'' THEN ? ELSE t END WHERE id=?", arrayOf<Any>(now, t, t, old)); return old }
        val id = newId(); d.execSQL("INSERT INTO n(id,p,u,t,host,at,how,name) VALUES(?,?,?,?,?,?,?,'')", arrayOf<Any>(id, p, u, t, Urls.host(u), now, if (p.isEmpty()) "typed" else how)); return id
    }
    fun title(t: Tab, url: String, s: String) { if (t.hidden || s.isBlank() || !on) return; val u = Follows.bare(url); App.bg.execute { runCatching { val w = t.way; if (w.node.isNotEmpty() && w.url == u) db?.execSQL("UPDATE n SET t=? WHERE id=?", arrayOf(s.take(300), w.node)) } } }
    /** 본문 낱말로 찾기 (켠 때만) */
    fun words(url: String, x: String) = App.bg.execute { runCatching { val d = db ?: return@runCatching; val s = Diff.clean(x).take(20000); if (s.isEmpty() || !on) return@runCatching; make(d); d.execSQL("INSERT OR REPLACE INTO w(u,at,x) VALUES(?,?,?)", arrayOf<Any>(Follows.bare(url), System.currentTimeMillis(), s)) } }
    fun forgetWords() = App.bg.execute { runCatching { db?.let { if (has(it)) it.execSQL("DELETE FROM w") } } }

    // ── 보기 ──
    private fun like(x: String) = "%" + x.replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_") + "%"
    /** 최근의 줄기들. q 가 있으면 제목 · 주소 · (켰다면) 본문에서 찾은 자리와 그 앞쪽까지 */
    fun list(q: String, max: Int): List<Node> = runCatching {
        val d = db ?: return emptyList(); if (!has(d)) return emptyList(); val w = q.split(' ').filter { it.isNotEmpty() }.take(8); val a = ArrayList<String>(); val c = w.joinToString(" AND ") { x -> repeat(4) { a.add(like(x)) }; "(u LIKE ? ESCAPE '\\' OR t LIKE ? ESCAPE '\\' OR name LIKE ? ESCAPE '\\' OR u IN(SELECT u FROM w WHERE x LIKE ? ESCAPE '\\'))" }
        val l = d.nodes((if (c.isEmpty()) "" else "WHERE $c ") + "ORDER BY at DESC LIMIT $max", *a.toTypedArray()); val by = l.associateByTo(HashMap()) { it.id }; if (w.isNotEmpty()) l.forEach { it.hit = true }
        for (x in l.toList()) { var y = x; var i = 0; while (i++ < 2000 && y.p.isNotEmpty() && y.p !in by) { val up = d.nodes("WHERE id=?", y.p).firstOrNull(); if (up == null) { y.p = ""; break }; by[up.id] = up; l.add(up); y = up } }; l
    }.onFailure { Log.w("path $it") }.getOrDefault(emptyList())
    /** 그 자리에서 이어진 모든 곳 (자신 먼저, 앞에서 뒤로) */
    fun branch(id: String, max: Int = 3000): List<Node> = runCatching { val d = db!!; val l = d.nodes("WHERE id=?", id); val seen = hashSetOf(id); var i = 0; while (i < l.size && l.size < max) { for (k in d.nodes("WHERE p=? ORDER BY at", l[i].id)) if (seen.add(k.id)) l.add(k); i++ }; l }.getOrDefault(emptyList())
    fun name(id: String, s: String) = App.bg.execute { runCatching { db?.execSQL("UPDATE n SET name=? WHERE id=?", arrayOf(s.trim().take(80), id)) } }

    // ── 지우기: 거기서 이어진 곳은 그 앞자리에 붙임 ──
    internal fun cut(d: SQLiteDatabase, where: String, vararg a: String) {
        if (!has(d)) return; val g = HashMap<String, String>(); d.rawQuery("SELECT id,p FROM n WHERE $where", a).use { while (it.moveToNext()) g[it.getString(0)] = it.getString(1) ?: "" }; if (g.isEmpty()) return
        fun up(p0: String): String { var p = p0; var i = 0; while (i++ < 100_000) p = g[p] ?: return p; return "" }
        d.tx { for ((k, p) in g) d.execSQL("UPDATE n SET p=? WHERE p=?", arrayOf(up(p), k)); for (k in g.keys) d.execSQL("DELETE FROM n WHERE id=?", arrayOf(k)) }; d.execSQL("DELETE FROM w WHERE u NOT IN(SELECT u FROM n)")
    }
    fun remove(id: String, all: Boolean, done: () -> Unit) = App.bg.execute { runCatching { val d = db!!; if (!all) cut(d, "id=?", id) else { val l = branch(id, 100_000); d.tx { for (n in l) d.execSQL("DELETE FROM n WHERE id=?", arrayOf(n.id)) }; d.execSQL("DELETE FROM w WHERE u NOT IN(SELECT u FROM n)") } }; App.main.post(done) }

    // ── 파일 ──
    fun json(l: List<Node>, name: String): JSONObject = JSONObject().put("v", 1).put("kind", "connet-path").put("name", name).put("nodes", JSONArray(l.mapIndexed { i, n -> JSONObject().put("id", n.id).put("p", if (i == 0) "" else n.p).put("u", n.u).put("t", n.t).put("at", n.at).put("how", if (i == 0) "typed" else n.how) }))
    fun read(d: JSONObject): List<Node> = objs(d, "nodes").take(3000).filter { Urls.isWeb(it.optString("u")) && it.optString("u").length <= 8000 && it.optString("id").length in 1..40 }.map { o -> Node(o.optString("id"), o.optString("p"), o.optString("u"), o.optString("t").take(300), o.optLong("at").coerceIn(0, System.currentTimeMillis()), o.optString("how").let { if (it in setOf("link", "new", "typed", "moved")) it else "link" }) }
    /** 파일에서: 번호를 새로 붙여 한 줄기로 넣음 */
    fun put(name: String, l: List<Node>, done: (Boolean) -> Unit) = App.bg.execute { val ok = runCatching { val d = db!!; make(d); val map = l.associate { it.id to newId() }; var root = ""; val seen = HashSet<String>(); d.tx { for (n in l) { if (!seen.add(n.id)) continue; val me = map.getValue(n.id); val p = if (root.isEmpty()) "" else map[n.p]?.takeIf { it != me } ?: root; val first = root.isEmpty(); if (first) root = me; d.execSQL("INSERT INTO n(id,p,u,t,host,at,how,name) VALUES(?,?,?,?,?,?,?,?)", arrayOf<Any>(me, p, n.u, n.t, Urls.host(n.u), n.at, n.how, if (first) name.take(80) else "")) } } }.onFailure { Log.w("path $it") }.isSuccess; App.main.post { done(ok) } }

    // ── 그리기 차례 ──
    /** 한 줄: 깊이 · 이 줄기의 처음/끝. 외길은 들여쓰지 않고, 갈라진 곳만 한 칸 들여 앞에 놓음 (좁은 화면에서도 깊이가 얼마 되지 않음) */
    class Line(val n: Node, val d: Int, val first: Boolean, val last: Boolean, val root: String)
    fun lines(l: List<Node>): List<List<Line>> {
        val by = l.associateBy { it.id }; val kids = HashMap<String, ArrayList<Node>>(); val roots = ArrayList<Node>(); for (n in l) if (n.p.isNotEmpty() && n.p in by) kids.getOrPut(n.p) { ArrayList() }.add(n) else roots.add(n)
        val seen = HashSet<String>(); val out = ArrayList<List<Line>>()
        for (r in roots) { val o = ArrayList<Line>(); class Job(val n: Node, val d: Int, val first: Boolean); val st = ArrayDeque<Job>(); st.addLast(Job(r, 0, true)); while (st.isNotEmpty()) { val j = st.removeLast(); if (!seen.add(j.n.id)) continue; val c = kids[j.n.id].orEmpty().sortedBy { it.at }; o.add(Line(j.n, j.d, j.first, c.isEmpty(), r.id)); if (c.isNotEmpty()) { st.addLast(Job(c.last(), j.d, false)); for (k in c.dropLast(1).asReversed()) st.addLast(Job(k, j.d + 1, true)) } }; out.add(o) }
        return out.sortedByDescending { t -> t.maxOf { it.n.at } }
    }
}
