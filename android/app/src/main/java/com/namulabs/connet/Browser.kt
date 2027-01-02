// 탭 묶음 · 열기 / 닫기 / 되돌리기 · 세션 저장 · 메모리와 쉬는 탭
package com.namulabs.connet

import android.content.ComponentCallbacks2
import android.content.Context
import android.os.PowerManager
import androidx.compose.runtime.*
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject

class Group(val id: String, name: String, color: Int) { var name by mutableStateOf(name); var color by mutableIntStateOf(color); var folded by mutableStateOf(false) }
class Undo(val label: String, val run: () -> Unit)

object Browser {
    val tabs = mutableStateListOf<Tab>(); var cur by mutableStateOf<Tab?>(null); private set; var split by mutableStateOf<Tab?>(null); val groups = mutableStateListOf<Group>()
    var act: MainActivity? = null; private var ctx: PageCtx? = null; val undos = ArrayDeque<Undo>(); var changed by mutableIntStateOf(0)
    val plainOk = HashSet<String>()     // 이번 실행에서 암호화 연결이 안 되는 것을 확인한 곳
    private var loaded = false; val live get() = tabs.count { it.web != null }; val resting get() = tabs.count { it.web == null || it.resting }

    fun tab(id: String?) = if (id == null) null else tabs.find { it.id == id }
    fun byHost(h: String): Tab? { val c = cur; if (c != null && c.pageHost == h) return c; return tabs.toList().find { it.web != null && it.pageHost == h } }
    fun attach(a: MainActivity) {
        act = a; ctx = PageCtx(a); if (loaded) { cur?.wake(); return }; loaded = true; Sites.load(); Risks.open(); Marks.load(); UserScripts.load(); Rules.load(); Fast.load(); Yt.load(); Profiles.sweep(); Profiles.service("")
        Sites.changed = { s -> if (s == "youtube.com") Yt.changed(); for (t in tabs) if (t.site == s) { t.cfg = Shield.cfg(s); t.web?.apply(t.host) }; tabs.forEach { it.web?.let(Shield::early) } }; UserScripts.changed = { tabs.forEach { it.web?.let(Shield::early) } }
        Lists.ready = { tabs.forEach { t -> t.web?.let { it.primed.values.forEach { p -> p.second.forEach { s -> runCatching { s.remove() } } }; it.primed.clear(); Shield.prime(it, t.url) } } }
        Roads.apply(); Opts.watch { k -> Fast.load(); if (k.startsWith("net.")) Roads.apply(); if (k == "pip.leave") act?.pipReady(); if (k == "follow.wifi") Watch.plan(); if (k == "path.words" && !Opts.on(k)) Trail.forgetWords(); if (k == "fix.on") tabs.forEach { it.web?.fixes() }; if (k.startsWith("yt.") || k == "shield.on") Yt.changed(k == "yt.on" || k == "yt.mode" || k == "shield.on"); when { k == "dev.rules" -> Rules.load(); k == "filters.mine" -> App.bg.execute { Lists.compileMine() }; k.startsWith("shield") || k in setOf("cookies", "fp", "gpc", "https", "js.on", "ua", "desktop", "zoom.def", "dark.pages", "autoplay", "safebrowsing", "bfcache", "autofill") -> { tabs.forEach { t -> t.cfg = Shield.cfg(t.site); t.web?.let { it.apply(t.host); if (k == "fp" || k == "gpc" || k == "shield.on" || k == "desktop") Shield.early(it) } } } } }
        restore(); tick()
    }
    fun detach(a: MainActivity) { if (act !== a) return; Media.end(); Floats.tab?.let(Floats::gone); save(true); tabs.forEach { it.unload() }; act = null; ctx = null }
    fun makeWeb(t: Tab): PageView { val v = PageView(PageCtx(act!!), t); if (t.profile.isNotEmpty()) Profiles.service(t.profile); t.web = v; t.resting = false; return v }

    // ── 열기 ──
    fun child(p: Tab) = Tab(mode = p.mode, box = p.box, jar = p.profile.removePrefix("temp-").takeIf { p.mode == Mode.TEMP }.orEmpty()).also { it.parent = p.id; it.until = p.until; it.group = p.group; it.way.from = p.way.node; add(it, p) }
    private fun add(t: Tab, after: Tab?) { val i = if (after != null && Opts.str("newtab.where") == "next") { var j = tabs.indexOf(after) + 1; while (j in 1 until tabs.size && tabs[j].parent == after.id) j++; j } else tabs.size; tabs.add(i.coerceIn(0, tabs.size), t); touchSession() }
    fun open(url: String, from: Tab? = null, back: Boolean = false, mode: Mode? = null, box: String? = null): Tab? {
        val m = mode ?: from?.mode ?: Mode.NORMAL; if (m != Mode.NORMAL && !Profiles.ok) { Ui.toast(T("이 기기의 WebView 가 오래되어 개인 탭을 만들 수 없습니다", "This device's WebView is too old for private tabs")); return null }
        val t = Tab(mode = m, box = box ?: from?.box?.takeIf { m == Mode.NORMAL } ?: ""); if (from != null) { t.parent = from.id; t.way.from = from.way.node; if (m == from.mode) t.group = from.group }; add(t, from ?: cur)
        if (url.isNotEmpty()) { val how = if (from != null) "link" else "typed"; if (back) { t.url = url; t.load(url, how = how); governor() } else { t.load(url, how = how); select(t) } } else select(t); return t
    }
    fun newTab(mode: Mode = Mode.NORMAL, box: String = "") { val e = cur; if (e != null && e.start && e.mode == mode && e.box == box) { Ui.openInput(); return }; val t = open("", null, mode = mode, box = box) ?: return; t.parent = null; if (Opts.str("home.url").isNotEmpty() && mode == Mode.NORMAL) t.load(Opts.str("home.url")) else Ui.openInput() }
    /** 입력한 말로 가기 */
    fun enter(s: String, newTab: Boolean = false) { val u = Urls.fromInput(s) ?: Search.urlFor(s); val c = cur; if (newTab || c == null) open(u, null, mode = c?.mode) else c.load(u, true) }
    fun select(t: Tab) {
        val o = cur; if (o === t) return; if (t === split) { split = o; cur = t; return }; if (o != null && !closing && t !== Floats.tab) Floats.follow(o)
        o?.used = System.currentTimeMillis(); cur = t; t.used = System.currentTimeMillis(); t.rest(false); if (t.web == null && t.url.isNotEmpty()) { t.readState(); t.wake() }
        if (t === Floats.tab) Floats.end(); Ui.selected(t); act?.secure(t.mode == Mode.PRIVATE); act?.pipReady(); if (o != null && o.mode == Mode.TEMP) tempLater(o); governor(); touchSession()
    }
    fun step(d: Int): Tab? { val i = tabs.indexOf(cur); return tabs.getOrNull(i + d) }
    private fun tempLater(t: Tab) { if (t.until != 0L) return; val at = t.used; App.main.postDelayed({ if (t in tabs && t !== cur && t !== split && t !== Floats.tab && t.used == at && t.until == 0L) close(t, undo = false) }, Opts.int("temp.min") * 60000L) }

    /** 같은 저장 공간을 쓰는 임시 탭을 함께: 분 뒤에 (0 = 떠난 뒤, -1 = 직접 닫을 때까지) */
    fun tempSet(t: Tab, min: Int) { val u = if (min > 0) System.currentTimeMillis() + min * 60000L else min.toLong(); for (x in tabs) if (x.mode == Mode.TEMP && x.profile == t.profile) x.until = u; if (min > 0) App.main.postDelayed(::tempCheck, min * 60000L + 50) }
    /** 때가 지난 임시 탭을 닫음 (잠든 기기에서는 늦게 불릴 수 있어 돌아왔을 때도 봄) */
    fun tempCheck() { val n = System.currentTimeMillis(); val l = tabs.filter { it.mode == Mode.TEMP && it.until in 1..n }; if (l.isNotEmpty()) { closeAll(l, undo = false); Ui.toast(T("때가 되어 임시 탭을 닫았습니다", "Closed the temporary tab on time")) } }
    /** 주소와 보던 자리만 보통 탭으로. 로그인과 쿠키는 가져오지 않음 */
    fun tempKeep(t: Tab) { val u = t.url; if (t.mode != Mode.TEMP || !Urls.isWeb(u)) return; val go = { s: org.json.JSONObject? -> open("", null, mode = Mode.NORMAL)?.let { n -> n.goal = s; n.load(u, how = "link"); close(t, undo = false); Ui.toast(T("보통 탭으로 남겼습니다. 로그인은 옮기지 않았습니다", "Kept as a normal tab. Sign-ins were not carried over")) }; Unit }; val w = t.web; if (w == null) go(null) else w.ask("here", org.json.JSONArray(listOf("later", 0, 0))) { go(it as? org.json.JSONObject) } }
    /** 미리 보던 페이지를 탭 목록에 넣음 */
    fun adopt(t: Tab, from: Tab, back: Boolean) { t.way.from = from.way.node; if (!t.hidden) { Hist.add(t.url, t.title); Trail.came(t, t.url, t.title, "link") }; add(t, from); if (back) { t.used = System.currentTimeMillis(); governor() } else select(t) }
    /** 나란히 보기에서 다른 쪽을 고름: 자리는 그대로, 막대만 그 탭을 가리킴 */
    fun focusPane(t: Tab) { val o = cur ?: return; if (t !== split) return; Ui.stage?.swap(); split = o; cur = t; Ui.barHide = false; act?.secure(t.mode == Mode.PRIVATE); touchSession() }

    // ── 닫기 · 되돌리기 ──
    fun close(t: Tab, undo: Boolean = true) = closeAll(listOf(t), undo)
    private var closing = false
    /** 쓰던 글이 있는 탭을 사람이 닫으면 먼저 한 번 물음 (되돌려도 글은 돌아오지 않으므로). 앱이 스스로 닫는 것은 묻지 않음 */
    fun closeAll(l: List<Tab>, undo: Boolean = true, sure: Boolean = false) {
        val bad = if (sure || !undo) emptyList() else l.filter { it in tabs && it.dirty && it.web != null }
        if (bad.isNotEmpty()) { Ui.ask(Ask.Yes(null, if (l.size == 1) T("이 탭을 닫을까요?", "Close this tab?") else T("탭 ${l.size}개를 닫을까요?", "Close ${l.size} tabs?"), T("쓰던 글이 사라집니다: ", "What you typed will be lost: ") + bad.take(3).joinToString(", ") { it.name.take(24) } + if (bad.size > 3) T(" 등 ${bad.size}개", " and ${bad.size - 3} more") else "", T("닫기", "Close"), true) { if (it) closeAll(l, undo, true) }); return }
        val gone = l.filter { it in tabs }; if (gone.isEmpty()) return; val places = gone.map { tabs.indexOf(it) to it }.sortedBy { it.first }; val was = cur
        if (cur in gone) { val c = cur!!; val i = tabs.indexOf(c); val next = tab(c.parent)?.takeIf { it !in gone } ?: tabs.drop(i + 1).find { it !in gone } ?: tabs.take(i).findLast { it !in gone }; if (split in gone) split = null; if (split != null) { cur = split; split = null } else if (next != null) { closing = true; select(next); closing = false } else cur = null }
        if (split in gone) split = null; for (t in gone) { Media.gone(t); Floats.gone(t); t.saveState(); t.web?.let { v -> t.web = null; t.sound = false; v.end() } }; tabs.removeAll(gone); groups.removeAll { g -> tabs.none { it.group == g.id } }
        val keep = gone.filter { !it.hidden }; for (t in gone) if (t.hidden) { Pics.drop(t.id); if (t.mode == Mode.TEMP && tabs.none { it.profile == t.profile }) Profiles.wipe(t.profile) }; if (gone.any { it.mode == Mode.PRIVATE } && tabs.none { it.mode == Mode.PRIVATE }) Profiles.wipe(Profiles.priv)
        if (undo && keep.isNotEmpty()) { val gs = keep.map { it.group }.distinct(); val had = groupsOf(gs); push(if (keep.size == 1) T("닫은 탭: ", "Closed: ") + keep[0].name.take(20) else T("탭 ${keep.size}개를 닫았습니다", "Closed ${keep.size} tabs")) { for (g in had) if (groups.none { it.id == g.id }) groups.add(g); for ((i, t) in places) if (t in keep) tabs.add(i.coerceAtMost(tabs.size), t); (was?.takeIf { it in keep } ?: keep.last()).let(::select) } }
        if (tabs.isEmpty()) { val t = Tab(); tabs.add(t); cur = t; Ui.selected(t) }; touchSession()
    }
    private val lastGroups = HashMap<String, Group>(); private fun groupsOf(ids: List<String>) = ids.mapNotNull { lastGroups[it] }
    fun push(label: String, run: () -> Unit) { undos.addLast(Undo(label, run)); if (undos.size > 30) { undos.removeFirst() }; Ui.toast(label, T("되돌리기", "Undo")) { undo() } }
    fun undo() { val u = undos.removeLastOrNull(); if (u != null) { Ui.toastGone(); u.run() } else Ui.toast(T("되돌릴 것이 없습니다", "Nothing to undo")) }
    fun move(t: Tab, to: Int) { val i = tabs.indexOf(t); if (i < 0) return; tabs.removeAt(i); tabs.add(to.coerceIn(0, tabs.size), t); touchSession() }

    // ── 묶음 · 분할 ──
    val COLORS = intArrayOf(0x4C8DF6, 0x2FA36B, 0xE0912F, 0xD9534F, 0x9A6BE0, 0x1FA3B5, 0xC24E93, 0x7C8796)
    fun together(a: Tab, b: Tab) { if (a === b || a.mode != b.mode) return; val before = tabs.map { it to it.group }; if (b.group.isEmpty()) { val g = Group(java.util.UUID.randomUUID().toString().take(8), Urls.site(b.url).let { if (com.namulabs.connet.filter.Psl.isIp(it)) b.title.take(16) else it.substringBefore('.') }.ifEmpty { T("그룹", "Group") }, COLORS[groups.size % COLORS.size]); groups.add(g); lastGroups[g.id] = g; b.group = g.id }; a.group = b.group; move(a, tabs.indexOf(b).let { if (tabs.indexOf(a) < it) it else it + 1 }); push(T("그룹으로 묶었습니다", "Grouped")) { for ((t, g) in before) t.group = g; clean() } }
    /** 여러 주소를 한 그룹으로. 페이지는 탭을 고를 때 읽음 */
    fun openGroup(name: String, l: List<Node>) { if (l.isEmpty()) return; val g = Group(java.util.UUID.randomUUID().toString().take(8), name.take(24).ifBlank { T("방문 경로", "Path") }, COLORS[groups.size % COLORS.size]); groups.add(g); lastGroups[g.id] = g; val n = l.take(30).map { x -> Tab().also { it.url = x.u; it.title = x.t; it.group = g.id; it.way.seat = x.id; it.used = 1; tabs.add(it) } }; select(n[0]); touchSession(); push(T("탭 ${n.size}개를 그룹으로 열었습니다", "Opened ${n.size} tabs as a group") + if (l.size > 30) T(" (앞의 30개만)", " (first 30 only)") else "") { closeAll(n, false) } }
    fun ungroup(g: Group) { val l = tabs.filter { it.group == g.id }; l.forEach { it.group = "" }; clean(); push(T("그룹을 풀었습니다", "Ungrouped")) { if (g !in groups) groups.add(g); l.forEach { it.group = g.id } } }
    private fun clean() { groups.removeAll { g -> tabs.none { it.group == g.id } }; touchSession() }
    fun group(id: String) = groups.find { it.id == id }
    /** 나란히 보기 */
    fun pair(a: Tab, b: Tab) { if (a === b) return; if (cur !== a) select(a); split = b; b.used = System.currentTimeMillis(); if (b.web == null) { b.readState(); b.wake() } else b.rest(false) }
    fun unpair() { val s = split ?: return; split = null; s.used = System.currentTimeMillis(); governor() }

    // ── 메모리 · 쉬는 탭 ──
    fun saver(): Boolean = when (Opts.str("saver")) { "on" -> true; "off" -> false; else -> App.ctx.getSystemService(PowerManager::class.java).isPowerSaveMode }
    private fun free(t: Tab) = t.web != null && t !== cur && t !== split && t !== Floats.tab && t.id != cur?.parent && t !== Media.tab && !t.sound && !t.dirty && !t.keep && Sites.get(t.site, "sleep") != "never" && t.progress >= 100
    private val gb by lazy { val i = android.app.ActivityManager.MemoryInfo(); App.ctx.getSystemService(android.app.ActivityManager::class.java).getMemoryInfo(i); i.totalMem / 1e9 }
    /** 동시에 살려 둘 탭 수. 0 = 기기 메모리에 맞춤 */
    fun liveMax(): Int { val m = Opts.int("live.max"); if (m > 0) return m; val n = if (gb < 3.5) 3 else if (gb < 6.5) 6 else if (gb < 9) 9 else 14; return if (saver()) maxOf(2, n / 2) else n }
    /** 탭마다 앞뒤로 남겨 둘 페이지 수: 기기 메모리와 절약 설정을 따름 */
    fun keepMax(): Int { val n = if (gb < 3.5) 2 else if (gb < 6.5) 4 else 6; val lim = Opts.int("ram.mb"); return if (saver() || lim in 1..700) 1 else if (lim in 701..1000) minOf(n, 2) else n }
    fun governor() {
        val now = System.currentTimeMillis(); val on = Opts.on("sleep.on"); val rest = if (saver()) 0L else (Opts.num("sleep.min") * 60000).toLong(); val drop = (Opts.num("discard.min") * 60000).toLong()
        for (t in tabs) if (t.web != null && t !== cur && t !== split && t !== Floats.tab) { if (on && t !== Media.tab && !t.sound && !t.keep && t.progress >= 100 && now - t.used >= rest) t.rest(true); if (on && free(t) && now - t.used >= drop) t.unload() }
        var n = live - liveMax(); if (n > 0) for (t in tabs.filter(::free).sortedBy { it.used }) { if (n-- <= 0) break; t.unload() }
    }
    private fun tick() { App.main.postDelayed({ if (act != null) { tempCheck(); governor(); Watch.tick(); Mem.sample { mb -> val lim = Opts.int("ram.mb"); if (lim > 0 && mb > lim) tabs.filter(::free).minByOrNull { it.used }?.let { it.unload(); Mem.note = T("한도 ${lim} MB 를 넘어 쉬는 탭 하나를 내렸습니다", "Over $lim MB: unloaded one tab") } }; Stat.save() }; tick() }, 20000) }
    fun trim(level: Int) { if (act == null) return; @Suppress("DEPRECATION") val bad = level == ComponentCallbacks2.TRIM_MEMORY_RUNNING_CRITICAL || level == ComponentCallbacks2.TRIM_MEMORY_RUNNING_LOW || level >= ComponentCallbacks2.TRIM_MEMORY_BACKGROUND; if (bad) { Pics.trim(); val l = tabs.filter(::free).sortedBy { it.used }; l.take(if (level == ComponentCallbacks2.TRIM_MEMORY_RUNNING_LOW) (l.size + 1) / 2 else l.size).forEach { it.unload() } } }
    fun freeNow(): Int { val l = tabs.filter(::free); l.forEach { it.unload() }; Pics.trim(); return l.size }
    /** 페이지를 그리는 프로세스가 죽음 (탭마다 불림): 보던 탭만 보던 자리로 다시 엶. 같은 페이지가 또 죽으면 멈추고 고르게 함 */
    fun gone(t: Tab, crash: Boolean) {
        Media.gone(t); Floats.gone(t); t.progress = 100; if (Ui.full?.tab === t) { Ui.fullHost?.removeAllViews(); Ui.full = null }; if (Ui.pick?.v?.tab === t) Ui.pick = null; Ui.asks.filterIsInstance<Ask.Js>().filter { it.tab === t }.forEach { Ui.asks.remove(it) }; if (Ui.find?.tab === t) Ui.find = null
        if (t !== cur && t !== split) return; if (act?.shown != true) return      // 뒤에 있는 동안 기기가 거둔 것: 돌아올 때 읽음
        if (t.died() > 1) { t.error = PageError("crash", t.url, if (crash) "" else "memory", go = { t.error = null; t.wake() }); return }
        App.main.post { if (t.web == null && t in tabs && (t === cur || t === split)) t.wake() }; Ui.toast(if (crash) T("페이지가 멈춰 다시 열었습니다", "The page stopped, so it was opened again") else T("기기가 메모리를 거두어 페이지를 다시 열었습니다", "The device took back memory, so the page was opened again"))
    }
    fun pause() { val on = Media.leave(); for (t in tabs) if (t !== on) t.web?.onPause(); save(true); runCatching { android.webkit.CookieManager.getInstance().flush() } }
    fun resume() { tempCheck(); Media.back(); cur?.let { it.web?.onResume(); it.resting = false; if (it.web == null) it.wake() }; split?.web?.onResume(); Floats.tab?.web?.onResume() }

    // ── 세션 ──
    private var pend = false; private val f get() = App.file("session.json")
    fun touchSession() { changed++; if (pend || !loaded) return; pend = true; App.main.postDelayed({ pend = false; save(false) }, 1500) }
    fun pack(): JSONObject { val a = JSONArray(); for (t in tabs) if (!t.hidden && (t.url.isNotEmpty() || t === cur)) a.put(JSONObject().put("id", t.id).put("u", t.url).put("n", t.title).put("g", t.group).put("p", t.pinned).put("b", t.box).put("t", t.used).put("o", t.parent ?: "").put("k", t.keep)); return JSONObject().put("v", 1).put("cur", cur?.id).put("split", split?.id ?: "").put("tabs", a).put("groups", JSONArray(groups.map { JSONObject().put("id", it.id).put("n", it.name).put("c", it.color).put("f", it.folded) })) }
    fun save(state: Boolean) { if (!loaded) return; val s = pack().toString(); val st = if (state) tabs.filter { it.mode == Mode.NORMAL && it.web != null }.mapNotNull { t -> t.saveState(); t.state?.let { t.id to it } } else emptyList(); App.bg.execute { App.write(f, s); for ((i, b) in st) App.write(App.file("state/$i"), b); Log.flush() } }
    private fun restore() {
        val j = runCatching { JSONObject(f.readText()) }.getOrNull(); if (j != null && Opts.str("start.mode") == "session") runCatching { val a = j.getJSONArray("tabs"); for (i in 0 until a.length()) { val o = a.getJSONObject(i); tabs.add(Tab(o.getString("id"), box = o.optString("b")).apply { url = o.optString("u"); title = o.optString("n"); group = o.optString("g"); pinned = o.optBoolean("p"); used = o.optLong("t"); parent = o.optString("o").ifEmpty { null }; keep = o.optBoolean("k") }) }
            val g = j.optJSONArray("groups"); if (g != null) for (i in 0 until g.length()) { val o = g.getJSONObject(i); if (tabs.any { it.group == o.getString("id") }) groups.add(Group(o.getString("id"), o.optString("n"), o.optInt("c")).apply { folded = o.optBoolean("f"); lastGroups[id] = this }) } }.onFailure { Log.w("session $it") }
        val c = tab(j?.optString("cur")) ?: tabs.lastOrNull(); if (c == null) { val t = Tab(); tabs.add(t); cur = t } else { cur = c; c.readState(); c.wake(); tab(j?.optString("split"))?.let { pair(c, it) } }
        val ids = tabs.map { it.id }.toHashSet(); App.bg.execute { for (d in arrayOf("state", "pics")) App.file("$d/x").parentFile?.listFiles()?.forEach { if (it.name !in ids) it.delete() } }
    }
}

/** 메모리 사용량. 페이지를 그리는 프로세스의 값은 기기가 앱에 알려 주지 않아 어림함. 탭들은 프로세스 하나를 나눠 쓰므로(저장 공간마다 하나)
 *  바탕은 프로세스마다 한 번만 세고, 탭마다는 요소 · 그림 · 받은 조각 · 동영상으로 늘어난 만큼만 더함 (숫자는 실제로 재어 맞춘 값) */
object Mem {
    var mb by mutableIntStateOf(0); var app by mutableIntStateOf(0); var pages by mutableIntStateOf(0); var note by mutableStateOf("")
    private const val JS = "(()=>{let i=0;for(const x of document.images)i+=x.naturalWidth*x.naturalHeight*4;return [Math.round(2+document.getElementsByTagName('*').length/500+Math.min(i/1e6*.6,60)+(document.querySelector('video')?25:0)),Math.round(Math.min(performance.getEntriesByType('resource').length*.6,100)),Math.round(((performance.memory||{}).totalJSHeapSize||1e7)/1e6)].join()})()"
    /** 같은 프로세스가 그리는 탭끼리 묶음 */
    private fun host(t: Tab): Any = (if (android.os.Build.VERSION.SDK_INT >= 29) runCatching { t.web?.webViewRenderProcess }.getOrNull() else null) ?: t.profile
    fun pageMb(): Int = Browser.tabs.filter { it.web != null }.groupBy(::host).values.sumOf { l -> 78 + l.sumOf { (if (it.mem > 0) it.mem else 6) + it.keptMem() } + maxOf(l.sumOf { it.memRes }, l.maxOf { it.memHeap } - 10) }
    fun sample(done: (Int) -> Unit = {}) {
        for (t in Browser.tabs) if (!t.resting && t.progress >= 100) t.web?.let { v -> if (!v.dead) v.js(JS) { r -> val x = r.trim('"').split(',').mapNotNull { it.toIntOrNull() }; if (x.size == 3) { t.mem = x[0]; t.memRes = x[1]; t.memHeap = x[2] } } }
        App.pool.execute { val own = (android.os.Debug.getPss() / 1024).toInt(); App.main.post { app = own; pages = pageMb(); mb = app + pages; done(mb) } }
    }
}
