// 방문 기록(SQLite) · 모음(북마크) · 가져오기 / 내보내기
package com.namulabs.connet

import android.content.ContentValues
import android.database.sqlite.SQLiteDatabase
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateListOf
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject

class Visit(val id: Long, val url: String, val title: String, val time: Long, val count: Int)

object Hist {
    internal var db: SQLiteDatabase? = null; private set; @Volatile var size = 0; private set
    fun open() {
        runCatching {
            val d = SQLiteDatabase.openOrCreateDatabase(App.file("history.db"), null)
            d.execSQL("CREATE TABLE IF NOT EXISTS v(id INTEGER PRIMARY KEY, url TEXT UNIQUE, title TEXT, host TEXT, t INTEGER, n INTEGER, typed INTEGER DEFAULT 0)"); d.execSQL("CREATE INDEX IF NOT EXISTS vt ON v(t)"); db = d
            val days = Opts.int("history.days"); if (days > 0) (System.currentTimeMillis() - days * 86400000L).toString().let { d.delete("v", "t<?", arrayOf(it)); Trail.cut(d, "at<?", it) }; count(); learnt(d, days)
        }.onFailure { Log.w("history: $it") }
    }
    // ── 자주 쓰는 말과 사이트: 표 l = 배운 것, lx = 다시 추천하지 않을 것 ──
    val habits = Habits(); private var engKey: String? = null; private var eng: List<String> = emptyList()
    /** 검색 엔진 주소들 (검색 결과에서 찾은 말을 알아봄) */
    private fun engines(): List<String> { val k = Opts.str("search.engines"); if (engKey != k) { eng = Search.all().map { it.url }; engKey = k }; return eng }
    private fun row(d: SQLiteDatabase, h: Habit, gone: Boolean) { if (gone) d.execSQL("DELETE FROM l WHERE k=? AND x=?", arrayOf(h.kind.toString(), h.key)) else d.execSQL("INSERT OR REPLACE INTO l(k,x,title,typed,oldn,old,oldt,at) VALUES(?,?,?,?,?,?,?,?)", arrayOf<Any>(h.kind.toString(), h.key, h.title, h.typed, h.oldN, h.old, h.oldT, h.at.joinToString(","))) }
    private fun learnt(d: SQLiteDatabase, days: Int) = runCatching {
        fun sync() { habits.words = Opts.on("learn.words"); habits.sites = Opts.on("learn.sites") }; val first = d.rawQuery("SELECT 1 FROM sqlite_master WHERE name='l'", null).use { !it.moveToFirst() }
        if (first) { d.execSQL("CREATE TABLE l(k TEXT NOT NULL,x TEXT NOT NULL,title TEXT,typed INTEGER,oldn INTEGER,old REAL,oldt INTEGER,at TEXT,PRIMARY KEY(k,x))"); d.execSQL("CREATE TABLE lx(b TEXT PRIMARY KEY)") }; if (first && !Opts.on("suggest.history")) App.main.post { Opts.set("learn.words", false); Opts.set("learn.sites", false) }
        sync(); App.main.post { Opts.watch { if (it.startsWith("learn.")) sync() } }
        d.rawQuery("SELECT k,x,title,typed,oldn,old,oldt,at FROM l", null).use { c -> while (c.moveToNext()) habits.put(Habit(c.getString(0)[0], c.getString(1), c.getString(2) ?: "", c.getInt(3), c.getInt(4), c.getDouble(5), c.getLong(6)).also { h -> c.getString(7).orEmpty().split(',').forEach { x -> x.toLongOrNull()?.let(h.at::add) } }) }; d.rawQuery("SELECT b FROM lx", null).use { c -> while (c.moveToNext()) habits.loadBar(c.getString(0)) }
        habits.loadPages = { runCatching { db!!.rawQuery("SELECT url,title,t,n,typed FROM v ORDER BY t DESC LIMIT 4000", null).use { c -> buildList { while (c.moveToNext()) { val u = c.getString(0); if (Habits.phrase(u, engines()) == null) add(page(u, c.getString(1) ?: "", c.getLong(2), c.getInt(3), c.getInt(4))) } } } }.getOrDefault(emptyList()) }
        if (first) { seed(d); d.beginTransaction(); try { habits.all.forEach { row(d, it, false) }; d.setTransactionSuccessful() } finally { d.endTransaction() } }
        habits.saved = { h, gone -> val c = Habit(h.kind, h.key, h.title, h.typed, h.oldN, h.old, h.oldT).also { it.at.addAll(h.at) }; App.bg.execute { runCatching { db?.let { row(it, c, gone) } } } }; habits.barred = { b, on -> App.bg.execute { runCatching { if (on) db?.execSQL("INSERT OR IGNORE INTO lx(b) VALUES(?)", arrayOf(b)) else db?.execSQL("DELETE FROM lx WHERE b=?", arrayOf(b)) } } }
        if (days > 0) habits.clear(1, System.currentTimeMillis() - days * 86400000L); habits.warm()
    }.onFailure { Log.w("habits: $it") }
    private fun page(u: String, title: String, t: Long, n: Int, typed: Int) = Habit('p', u, title, typed, n, minOf(n, 40).toDouble(), t)
    /** 있던 방문 기록에서 배움. 여기에는 주소마다 횟수와 마지막 때만 남아 있음 */
    private fun seed(d: SQLiteDatabase) { d.rawQuery("SELECT url,title,t,n,typed FROM (SELECT * FROM v ORDER BY t DESC LIMIT 20000) ORDER BY t", null).use { c -> while (c.moveToNext()) { val n = c.getInt(3).coerceIn(1, 12); val t = c.getLong(2); for (i in n - 1 downTo 0) habits.learn(c.getString(0), c.getString(1) ?: "", c.getInt(4) > 0, t - i * 86400000L / 2, engines()) } } }
    private class Kept(val v: ContentValues, val steps: List<ContentValues>, val kids: List<Pair<String, String>>)
    /** 추천에서 고른 것들을 지움. 방문 기록의 같은 주소(찾은 말이면 그 검색 결과)도 함께. done 은 화면에서, 되돌리는 일을 받음 */
    fun forget(l: List<Habit>, done: (undo: (after: () -> Unit) -> Unit) -> Unit) {
        val words = l.filter { it.kind == 'w' }.map { it.key.lowercase() }.toHashSet(); val pages = l.filter { it.kind == 'p' }.map { it.key }.toHashSet(); val sites = l.filter { it.kind == 's' }.map { it.key }.toHashSet(); for (p in pages) Habits.address(p)?.let { (a, cut) -> if (!cut) sites.add(a) }
        val back = words.mapNotNull { habits.get('w', it) } + sites.mapNotNull { habits.get('s', it) }; habits.remove(back)
        App.bg.execute {
            val kept = ArrayList<Kept>(); runCatching { val d = db!!; val at = sites.map { Urls.host(it) }.toHashSet(); val hosts = engines().map { Urls.site(it.replace("%s", "")) }.toHashSet(); fun all(sql: String, vararg a: String) = d.rawQuery(sql, a).use { c -> buildList { while (c.moveToNext()) add(ContentValues().also { android.database.DatabaseUtils.cursorRowToContentValues(c, it) }) } }
                val hit = all("SELECT * FROM v").filter { r -> val u = r.getAsString("url"); u in pages || r.getAsString("host") in at && Habits.address(u)?.let { (a, cut) -> !cut && a in sites } == true || words.isNotEmpty() && (Urls.site(u) in hosts || "google." in u) && Habits.phrase(u, engines())?.lowercase() in words }
                for (r in hit) { val b = Follows.bare(r.getAsString("url")); val st = if (Trail.has(d)) all("SELECT * FROM n WHERE u=?", b) else emptyList(); kept.add(Kept(r, st, st.flatMap { s -> all("SELECT id,p FROM n WHERE p=?", s.getAsString("id")).map { it.getAsString("id") to it.getAsString("p") } })); d.delete("v", "id=?", arrayOf(r.getAsString("id"))) }
                for (r in hit) Trail.cut(d, "u=?", Follows.bare(r.getAsString("url"))); habits.pagesChanged(); count() }.onFailure { Log.w("forget: $it") }
            App.main.post { done { after -> habits.restore(back); App.bg.execute { runCatching { val d = db!!; for (k in kept) { k.v.remove("id"); d.insertWithOnConflict("v", null, k.v, SQLiteDatabase.CONFLICT_IGNORE); for (s in k.steps) d.insertWithOnConflict("n", null, s, SQLiteDatabase.CONFLICT_IGNORE); for ((id, p) in k.kids) d.execSQL("UPDATE n SET p=? WHERE id=?", arrayOf(p, id)) }; habits.pagesChanged(); count() }; App.main.post(after) } } }
        }
    }
    /** 자주 간 사이트 */
    fun often(n: Int): List<String> = runCatching { db?.rawQuery("SELECT host FROM v WHERE url LIKE 'https:%' GROUP BY host ORDER BY SUM(n) DESC LIMIT $n", null)?.use { c -> buildList { while (c.moveToNext()) add(c.getString(0)) } } }.getOrNull().orEmpty()
    private fun count() { size = db?.rawQuery("SELECT COUNT(*) FROM v", null)?.use { if (it.moveToFirst()) it.getInt(0) else 0 } ?: 0 }
    fun add(url: String, title: String, typed: Boolean = false) {
        if (!Opts.on("history.on") || !Urls.isWeb(url) || url.length > 4000) return; val now = System.currentTimeMillis()
        App.bg.execute { runCatching { val d = db ?: return@runCatching; val a = arrayOf<Any>(title.take(300), now, if (typed) 1 else 0, url); d.execSQL("INSERT OR IGNORE INTO v(url,title,host,t,n) VALUES(?,?,?,?,0)", arrayOf(url, title.take(300), Urls.host(url), now)); d.execSQL("UPDATE v SET title=CASE WHEN ?='' THEN title ELSE ? END,t=?,n=n+1,typed=typed+? WHERE url=?", arrayOf(a[0], a[0], a[1], a[2], a[3])); count(); habits.learn(url, title.take(300), typed, now, engines()); if (Habits.phrase(url, engines()) == null) d.rawQuery("SELECT title,t,n,typed FROM v WHERE url=?", arrayOf(url)).use { c -> if (c.moveToFirst()) habits.pageSeen(page(url, c.getString(0) ?: "", c.getLong(1), c.getInt(2), c.getInt(3))) } } }
    }
    fun title(url: String, title: String) { if (title.isBlank()) return; App.bg.execute { runCatching { db?.execSQL("UPDATE v SET title=? WHERE url=?", arrayOf(title.take(300), url)); habits.title(url, title.take(300)) } } }
    /** 낱말 모두가 주소나 제목에 있는 것. top = 자주 · 요즘 본 차례 */
    fun find(q: String, limit: Int = 200, before: Long = Long.MAX_VALUE, top: Boolean = false): List<Visit> = runCatching {
        val w = q.trim().split(' ').filter { it.isNotEmpty() }.take(6); val now = System.currentTimeMillis()
        val where = "t<?" + w.joinToString("") { " AND (url LIKE ? ESCAPE '\\' OR title LIKE ? ESCAPE '\\')" }
        val args = arrayListOf(before.toString()); for (x in w) { val e = "%" + x.replace("\\", "\\\\").replace("%", "\\%").replace("_", "\\_") + "%"; args.add(e); args.add(e) }
        val order = if (top) "(n+typed*4)*1.0/(1+($now-t)/86400000.0/7) DESC" else "t DESC"
        db!!.rawQuery("SELECT id,url,title,t,n FROM v WHERE $where ORDER BY $order LIMIT $limit", args.toTypedArray()).use { c -> val l = ArrayList<Visit>(); while (c.moveToNext()) l.add(Visit(c.getLong(0), c.getString(1), c.getString(2) ?: "", c.getLong(3), c.getInt(4))); l }
    }.getOrDefault(emptyList())
    fun remove(ids: List<Long>) = App.bg.execute { runCatching { val d = db ?: return@runCatching; for (i in ids) { d.rawQuery("SELECT url,t FROM v WHERE id=?", arrayOf(i.toString())).use { if (it.moveToFirst()) it.getString(0) to it.getLong(1) else null }?.let { (u, t) -> Trail.cut(d, "u=?", Follows.bare(u)); habits.unlearn(u, t, true, engines()) }; d.delete("v", "id=?", arrayOf(i.toString())) }; count() } }
    fun removeSince(t: Long) = App.bg.execute { habits.clear(t, Long.MAX_VALUE); App.bg.execute { runCatching { db?.delete("v", "t>=?", arrayOf(t.toString())); db?.let { Trail.cut(it, "at>=?", t.toString()) }; habits.pagesChanged(); db?.execSQL("VACUUM"); count() } } }
    fun import(l: List<Triple<String, String, Long>>) = App.bg.execute { runCatching { val d = db!!; d.beginTransaction(); try { for ((u, t, at) in l) { val v = ContentValues(); v.put("url", u); v.put("title", t); v.put("host", Urls.host(u)); v.put("t", at); v.put("n", 1); d.insertWithOnConflict("v", null, v, SQLiteDatabase.CONFLICT_IGNORE) }; d.setTransactionSuccessful() } finally { d.endTransaction() }; count(); for ((u, t, at) in l.sortedBy { it.third }) habits.learn(u, t, false, at, engines()); habits.pagesChanged() } }
}

/** 모음: 폴더 이름은 "a/b" 꼴 */
class Mark(val url: String, val title: String, val folder: String = "", val time: Long = System.currentTimeMillis())

object Marks {
    val list = mutableStateListOf<Mark>(); private val f get() = App.file("bookmarks.json"); var ver by mutableStateOf(0); private set
    fun load() { runCatching { if (f.exists()) { val a = JSONArray(f.readText()); for (i in 0 until a.length()) { val o = a.getJSONObject(i); list.add(Mark(o.getString("u"), o.optString("n"), o.optString("f"), o.optLong("t"))) } } } }
    private fun save() { ver++; val s = JSONArray(list.map { JSONObject().put("u", it.url).put("n", it.title).put("f", it.folder).put("t", it.time) }).toString(); App.bg.execute { App.write(f, s) } }
    fun has(u: String) = list.any { it.url == u }
    fun toggle(u: String, t: String): Boolean { val i = list.indexOfFirst { it.url == u }; if (i >= 0) { list.removeAt(i); save(); return false }; if (!Urls.isWeb(u)) return false; list.add(0, Mark(u, t.ifBlank { Urls.host(u) })); save(); return true }
    fun put(old: Mark?, m: Mark) { val i = if (old == null) -1 else list.indexOf(old); if (i >= 0) list[i] = m else list.add(0, m); save() }
    fun remove(m: Mark) { list.remove(m); save() }
    fun addAll(l: List<Mark>): Int { val have = list.map { it.url }.toHashSet(); val n = l.filter { have.add(it.url) }; list.addAll(n); if (n.isNotEmpty()) save(); return n.size }
    val folders get() = list.map { it.folder }.filter { it.isNotEmpty() }.distinct().sorted()
}

/** 다른 브라우저에서 내보낸 파일 읽기 (순수 글 처리: 단위 시험 있음) */
object Import {
    private val TOK = Regex("""<h3[^>]*>(.*?)</h3>|<a\s([^>]*)>(.*?)</a>|<(/?)dl[^>]*>""", setOf(RegexOption.IGNORE_CASE, RegexOption.DOT_MATCHES_ALL)); private val ATT = Regex("""([a-z_]+)\s*=\s*"([^"]*)"""", RegexOption.IGNORE_CASE)
    fun unesc(s: String) = s.replace(Regex("<[^>]+>"), "").replace(Regex("&#(x?)([0-9a-fA-F]+);")) { m -> runCatching { String(Character.toChars(m.groupValues[2].toInt(if (m.groupValues[1].isEmpty()) 10 else 16))) }.getOrDefault("") }.replace("&lt;", "<").replace("&gt;", ">").replace("&quot;", "\"").replace("&#39;", "'").replace("&amp;", "&").trim()
    /** 크롬 · 파이어폭스 · 엣지 · 사파리가 내보내는 북마크 HTML */
    fun html(s: String): List<Mark> {
        val out = ArrayList<Mark>(); val path = ArrayList<String>(); var next: String? = null
        for (m in TOK.findAll(s)) when {
            m.groups[1] != null -> next = unesc(m.groupValues[1]).replace('/', '·')
            m.groups[2] != null -> { val a = ATT.findAll(m.groupValues[2]).associate { it.groupValues[1].lowercase() to unesc(it.groupValues[2]) }; val u = a["href"] ?: continue; if (Urls.isWeb(u)) out.add(Mark(u, unesc(m.groupValues[3]).ifEmpty { Urls.host(u) }, folder(path), (a["add_date"]?.toLongOrNull() ?: 0) * 1000)) }
            m.groupValues[4].isEmpty() -> { path.add(next ?: ""); next = null }
            else -> if (path.isNotEmpty()) path.removeAt(path.size - 1)
        }
        return out
    }
    private val ROOT = setOf("bookmarks bar", "북마크바", "북마크 표시줄", "즐겨찾기 모음", "favorites bar", "bookmarks toolbar", "북마크 도구 모음", "other bookmarks", "기타 북마크", "mobile bookmarks", "모바일 북마크", "bookmarks menu", "북마크 메뉴")
    private fun folder(p: List<String>) = p.filter { it.isNotEmpty() && it.lowercase() !in ROOT }.joinToString("/")
    /** 파이어폭스 백업 JSON · 크롬 Bookmarks 파일 · 크롬 테이크아웃 방문 기록 · 이 앱의 백업. 북마크와 방문 기록을 돌려줌 */
    fun json(s: String): Pair<List<Mark>, List<Triple<String, String, Long>>> {
        val marks = ArrayList<Mark>(); val hist = ArrayList<Triple<String, String, Long>>(); val j = JSONObject(s)
        fun ff(o: JSONObject, path: List<String>) { val u = o.optString("uri"); if (Urls.isWeb(u)) marks.add(Mark(u, o.optString("title").ifEmpty { Urls.host(u) }, folder(path), o.optLong("dateAdded") / 1000)); val c = o.optJSONArray("children") ?: return; val p = if (o.optString("root").isNotEmpty()) path else path + o.optString("title").replace('/', '·'); for (i in 0 until c.length()) c.optJSONObject(i)?.let { ff(it, p) } }
        fun cr(o: JSONObject, path: List<String>, top: Boolean) { val u = o.optString("url"); if (Urls.isWeb(u)) marks.add(Mark(u, o.optString("name").ifEmpty { Urls.host(u) }, folder(path), (o.optString("date_added").toLongOrNull() ?: 0) / 1000 - 11644473600000L)); val c = o.optJSONArray("children") ?: return; val p = if (top) path else path + o.optString("name").replace('/', '·'); for (i in 0 until c.length()) c.optJSONObject(i)?.let { cr(it, p, false) } }
        if (j.has("roots")) { val r = j.getJSONObject("roots"); for (k in r.keys()) r.optJSONObject(k)?.let { cr(it, emptyList(), true) } }
        else if (j.has("children")) ff(j, emptyList())
        val h = j.optJSONArray("Browser History"); if (h != null) for (i in 0 until h.length()) { val o = h.optJSONObject(i) ?: continue; val u = o.optString("url"); if (Urls.isWeb(u)) hist.add(Triple(u, o.optString("title"), o.optLong("time_usec") / 1000)) }
        val b = j.optJSONArray("marks"); if (b != null) for (i in 0 until b.length()) { val o = b.optJSONObject(i) ?: continue; val u = o.optString("u"); if (Urls.isWeb(u)) marks.add(Mark(u, o.optString("n"), o.optString("f"), o.optLong("t"))) }
        return marks to hist
    }
    fun export(l: List<Mark>): String {
        fun e(s: String) = s.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;").replace("\"", "&quot;")
        val sb = StringBuilder("<!DOCTYPE NETSCAPE-Bookmark-file-1>\n<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">\n<TITLE>Bookmarks</TITLE>\n<H1>Bookmarks</H1>\n<DL><p>\n")
        fun put(path: String, depth: Int) {
            val pad = "    ".repeat(depth); val subs = l.map { it.folder }.filter { it != path && (path.isEmpty() || it.startsWith("$path/")) && it.isNotEmpty() }.map { it.removePrefix(if (path.isEmpty()) "" else "$path/").substringBefore('/') }.distinct()
            for (s in subs) { sb.append("$pad<DT><H3>${e(s)}</H3>\n$pad<DL><p>\n"); put(if (path.isEmpty()) s else "$path/$s", depth + 1); sb.append("$pad</DL><p>\n") }
            for (m in l) if (m.folder == path) sb.append("$pad<DT><A HREF=\"${e(m.url)}\" ADD_DATE=\"${m.time / 1000}\">${e(m.title)}</A>\n")
        }
        put("", 1); return sb.append("</DL><p>\n").toString()
    }
}
