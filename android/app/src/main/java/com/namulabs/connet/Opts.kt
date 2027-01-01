// 설정 한곳 정의: 열쇠 · 종류 · 기본값 · 범위 (열쇠 이름은 PC 판과 같음). 화면 · 검색 · 동기화가 모두 이 표를 씀
package com.namulabs.connet

import androidx.compose.runtime.mutableStateMapOf
import com.namulabs.connet.filter.Hash
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject

class Opt(val key: String, val kind: Char, val def: Any, val pick: List<String> = emptyList(), val min: Double = 0.0, val max: Double = 0.0)

object Opts {
    val all = LinkedHashMap<String, Opt>(); private val v = mutableStateMapOf<String, Any>(); private val on = ArrayList<(String) -> Unit>(); private var dirty = false
    private fun b(k: String, d: Boolean) { all[k] = Opt(k, 'b', d) }
    private fun n(k: String, d: Double, a: Double, z: Double) { all[k] = Opt(k, 'n', d, min = a, max = z) }
    private fun p(k: String, d: String, l: String) { all[k] = Opt(k, 'p', d, l.split(' ')) }
    private fun t(k: String, d: String = "") { all[k] = Opt(k, 's', d) }
    init {
        // 모양 · 방식
        p("style", "normal", "normal connet"); b("style.picked", false); p("bar.pos", "bottom", "bottom left right"); b("bar.autohide", false); b("bar.numbers", true); t("bar.btns", "reload home"); b("pull.reload", true); p("addr.pos", "top", "top bottom"); p("over.view", "cards", "cards list"); p("lang", "auto", "auto ko en"); b("motion", true); b("haptic", true); b("page.tint", true)
        // 시작 · 탭
        p("start.mode", "session", "session start"); t("home.url"); p("newtab.where", "next", "end next"); b("newtab.dial", true); b("newtab.open", true); b("confirm.closemany", true); n("temp.min", 10.0, 1.0, 1440.0)
        // 검색
        t("search.engine", "google"); t("search.engines"); b("search.suggest", false); b("suggest.history", true); b("suggest.marks", true); b("learn.words", true); b("learn.sites", true)
        // 차단
        b("shield.on", true); p("shield.ads", "std", "off std strict"); b("shield.cosmetic", true); b("shield.scriptlets", true); p("cookies", "third", "all third"); p("fp", "off", "off std strict"); p("https", "try", "off try only"); b("clean.url", true); b("gpc", false); p("net.dns", "off", "off cloudflare google quad9 adguard controld cloudflare-family own"); t("net.dnsown"); b("net.way", false); b("popup.block", true); p("autoplay", "sound", "allow sound"); b("safebrowsing", true)
        t("lists.on"); t("lists.custom"); b("lists.auto", true); b("engine.plain", false); t("filters.mine"); b("cookiebanner", false); b("js.on", true)
        // 유튜브 광고 (열쇠와 기본값은 PC 판과 같음)
        b("yt.on", true); p("yt.level", "std", "weak std strong"); for (k in listOf("video", "overlay", "feed", "premium", "still", "notice")) b("yt.$k", true); b("yt.shelf", false); b("yt.sb", false); t("yt.sbcats", "sponsor selfpromo interaction"); t("yt.allow", "{}"); b("yt.guest", false); b("yt.force", true); n("yt.wait", 8.0, 3.0, 60.0); n("yt.mode", 0.0, 0.0, 9.0); t("yt.front")
        // 소리: 앱을 나가도 이어서
        b("bg.sound", true); b("bg.asked", false)
        // 작은 창
        b("pip.btn", true); b("pip.leave", false); b("pip.tab", false); n("pip.size", 165.0, 60.0, 900.0); n("pip.corner", 3.0, 0.0, 3.0)
        // 기록
        n("history.days", 90.0, 0.0, 3650.0); b("history.on", true); b("autofill", true); p("translate.service", "none", "none papago google deepl"); b("shots.hide", false)
        // 바뀐 곳 · 방문 경로 (열쇠는 PC 판과 같음)
        n("follow.every", 60.0, 0.0, 10080.0); b("follow.tell", true); b("follow.wifi", false); b("path.on", true); b("path.words", false); b("fix.on", true)
        // 알림 · 권한
        p("perm.default", "ask", "ask block");
        // 내려받기
        b("dl.ask", true); b("dl.wifi", false); n("dl.max", 3.0, 1.0, 8.0)
        // 성능
        n("ram.mb", 0.0, 0.0, 16384.0); b("sleep.on", true); n("sleep.min", 5.0, 0.0, 1440.0); n("discard.min", 60.0, 1.0, 10080.0); n("live.max", 0.0, 0.0, 60.0); p("saver", "auto", "auto on off"); b("img.off", false); b("bfcache", true); b("preraster", false)
        // 조작
        t("ring", "newtab,closetab,forward,find,reload,star,back,reopen"); t("hand.edgeL", "back"); t("hand.edgeR", "forward"); t("hand.pinch", "overview"); t("hand.hold", "ring"); t("hand.tap2", "undo"); t("hand.tap3", "input"); t("hand.barside", "tabs"); t("hand.barup", "pull"); t("hand.link", "preview"); b("hand.on", true); n("hand.edge", 24.0, 12.0, 48.0)
        // 페이지
        n("zoom.def", 100.0, 50.0, 300.0); b("dark.pages", false); b("desktop", false); t("ua"); t("scripts"); b("reader.serif", true); n("reader.size", 19.0, 13.0, 34.0)
        // 개발 · 실험
        t("dev.rules"); b("dev.reqlog", true)
        b("firstrun.done", false); t("boxes")
    }
    private val f get() = App.file("opts.json")
    fun load() { runCatching { if (f.exists()) { val j = JSONObject(f.readText()); for (k in j.keys()) { val o = all[k] ?: continue; val x = j.get(k).let { if (it is Number) it.toDouble() else it }; if (fits(o, x)) v[k] = x } } }.onFailure { Log.w("opts: $it") } }
    private fun fits(o: Opt, x: Any) = when (o.kind) { 'b' -> x is Boolean; 'n' -> x is Double && !x.isNaN() && x in o.min..o.max; 'p' -> x is String && x in o.pick; else -> x is String && x.length < 400_000 }
    operator fun get(k: String): Any = v[k] ?: all.getValue(k).def
    fun on(k: String) = get(k) as Boolean
    fun num(k: String) = get(k) as Double
    fun int(k: String) = num(k).toInt()
    fun str(k: String) = get(k) as String
    fun set(k: String, x0: Any): Boolean {
        val o = all[k] ?: return false; val x = if (x0 is Number) x0.toDouble() else x0; if (!fits(o, x)) return false; if (get(k) == x) return true
        if (x == o.def) v.remove(k) else v[k] = x; save(); on.toList().forEach { it(k) }; return true
    }
    fun reset(k: String) { val o = all[k] ?: return; if (v.remove(k) != null) { save(); on.toList().forEach { it(o.key) } } }
    /** 함께 되돌리지 않는 것: 화면 방식 · 언어 · 나눈 상자와 스크립트(설정이 아니라 자료) */
    private val STAY = setOf("firstrun.done", "style", "style.picked", "lang", "boxes", "scripts", "bg.asked"); private val copies get() = App.file("settings-copies/x").parentFile!!; private fun mine() = v.keys.filter { it !in STAY }
    val touched get() = mine().size
    private fun copy(): Boolean { val l = mine(); if (l.isEmpty()) return true; val n = java.text.SimpleDateFormat("yyyyMMdd-HHmmss-SSS", java.util.Locale.US).format(System.currentTimeMillis()); val x = java.io.File(copies, "$n.json"); App.write(x, JSONObject().put("at", System.currentTimeMillis()).put("v", JSONObject().also { o -> for (k in l) o.put(k, v[k]) }).toString()); copies.listFiles()?.sortedByDescending { it.name }?.drop(10)?.forEach { it.delete() }; return x.exists() }
    class Copy(val id: String, val at: Long, val n: Int)
    fun copyList(): List<Copy> = copies.listFiles()?.filter { it.name.endsWith(".json") }?.sortedByDescending { it.name }?.mapNotNull { f -> runCatching { val j = JSONObject(f.readText()); Copy(f.name, j.getLong("at"), j.getJSONObject("v").length()) }.getOrNull() } ?: emptyList()
    private fun swap(n: Map<String, Any>) { val l = (mine() + n.keys).distinct().filter { it in all && it !in STAY && v[it] != n[it] }; for (k in l) { val x = n[k]; if (x == null) v.remove(k) else v[k] = x }; save(); l.forEach { k -> on.toList().forEach { it(k) } } }
    /** 바꾼 설정을 모두 처음 값으로. 사본을 남기지 못하면 아무것도 바꾸지 않음 */
    fun resetAll(): Boolean { if (!copy()) return false; swap(emptyMap()); return true }
    /** 사본의 설정으로. 지금 설정도 먼저 사본으로 남김 */
    fun back(id: String): Boolean { val j = runCatching { JSONObject(java.io.File(copies, id.substringAfterLast('/')).readText()).getJSONObject("v") }.getOrNull() ?: return false; if (!copy()) return false; val m = HashMap<String, Any>(); for (k in j.keys()) { val o = all[k] ?: continue; val x = j.get(k).let { if (it is Number) it.toDouble() else it }; if (fits(o, x)) m[k] = x }; swap(m); return true }
    fun isDefault(k: String) = v[k] == null
    fun watch(x: (String) -> Unit) { on.add(x) }
    private fun save() { if (dirty) return; dirty = true; App.main.postDelayed({ dirty = false; val s = pack().toString(); App.bg.execute { App.write(f, s) } }, 250) }
    fun pack() = JSONObject().apply { for ((k, x) in v.toMap()) put(k, x) }
    fun words(k: String) = str(k).split(' ', ',', '\n').filter { it.isNotEmpty() }
    fun arr(k: String): List<JSONObject> = runCatching { val a = JSONArray(str(k)); (0 until a.length()).mapNotNull { a.optJSONObject(it) } }.getOrDefault(emptyList())
}

/** 검색 엔진 (낱말을 앞에 쓰면 그 엔진으로: "n 날씨") */
class Search(val id: String, val name: String, val word: String, val url: String, val own: Boolean = false) {
    fun of(q: String) = url.replace("%s", android.net.Uri.encode(q.trim()))
    companion object {
        private val BASE = listOf(Search("google", "Google", "g", "https://www.google.com/search?q=%s"), Search("naver", "네이버", "n", "https://search.naver.com/search.naver?query=%s"), Search("daum", "다음", "d", "https://search.daum.net/search?q=%s"), Search("bing", "Bing", "b", "https://www.bing.com/search?q=%s"), Search("duck", "DuckDuckGo", "dd", "https://duckduckgo.com/?q=%s"),
            Search("brave", "Brave Search", "br", "https://search.brave.com/search?q=%s"), Search("wiki", "위키백과", "w", "https://ko.wikipedia.org/w/index.php?search=%s"), Search("youtube", "YouTube", "yt", "https://www.youtube.com/results?search_query=%s"), Search("github", "GitHub", "gh", "https://github.com/search?q=%s"))
        fun good(u: String) = Urls.isWeb(u) && "%s" in u && "%s" !in Urls.host(u)
        fun all(): List<Search> { val own = Opts.arr("search.engines").mapNotNull { val u = it.optString("url"); if (good(u)) Search("x" + Hash.str(u).toString(16), it.optString("name", Urls.host(u)), it.optString("word"), u, true) else null }; return BASE + own }
        fun default() = all().let { l -> l.find { it.id == Opts.str("search.engine") } ?: l[0] }
        /** "n 날씨" → 네이버, "날씨" */
        fun byWord(s: String): Pair<Search, String>? { val i = s.indexOf(' '); if (i <= 0 || i == s.length - 1) return null; val w = s.substring(0, i); val e = all().find { it.word.isNotEmpty() && it.word.equals(w, true) } ?: return null; return e to s.substring(i + 1) }
        fun urlFor(s: String) = byWord(s)?.let { (e, q) -> e.of(q) } ?: default().of(s)
    }
}

/** 사이트마다 다른 값 (등록 도메인 기준). 없는 값은 전체 설정을 따름 */
object Sites {
    private val OK = mapOf("shield" to "on off", "ads" to "off std strict", "js" to "on off", "cookies" to "all third", "fp" to "off std strict", "calm" to "on off", "way" to "auto off", "https" to "off try only", "cosmetic" to "on off", "sleep" to "never", "popup" to "allow block", "autoplay" to "allow sound", "dark" to "on off", "desktop" to "on off", "zoom" to null, "reader" to "on", "container" to null, "apps" to "allow block", "bg" to "on off",
        "perm.cam" to "allow block", "perm.mic" to "allow block", "perm.geo" to "allow block", "perm.drm" to "allow block", "perm.midi" to "allow block", "ssl" to null)
    private val d = mutableStateMapOf<String, Map<String, String>>(); private var dirty = false; private val f get() = App.file("sites.json"); var changed: (String) -> Unit = {}
    /** 개인 탭에서 고른 것은 저장하지 않음 */
    private val temp = HashMap<String, Map<String, String>>()
    fun load() { runCatching { if (f.exists()) { val j = JSONObject(f.readText()); for (s in j.keys()) { val o = j.getJSONObject(s); d[s] = o.keys().asSequence().filter { it in OK }.associateWith { o.getString(it) } } } } }
    fun get(site: String, k: String): String? = temp[site]?.get(k) ?: d[site]?.get(k)
    fun set(site: String, k: String, x: String?, keep: Boolean = true): Boolean {
        if (site.isEmpty() || site.length > 255 || k !in OK) return false; val ok = OK[k]; if (x != null && ((ok != null && x !in ok.split(' ')) || x.length > 200)) return false
        val m = if (keep) d else temp; val o = (m[site] ?: emptyMap()).toMutableMap(); if (x == null) o.remove(k) else o[k] = x; if (o.isEmpty()) m.remove(site) else m[site] = o
        if (!keep && x == null) d[site]?.let { if (k in it) { val z = it - k; if (z.isEmpty()) d.remove(site) else d[site] = z } }
        changed(site); if (keep && !dirty) { dirty = true; App.main.postDelayed({ dirty = false; val s = JSONObject(d.toMap().mapValues { JSONObject(it.value) }).toString(); App.bg.execute { App.write(f, s) } }, 300) }; return true
    }
    fun all(): Map<String, Map<String, String>> = d.toSortedMap()
    fun forget(site: String) { for (k in d[site]?.keys?.toList() ?: return) set(site, k, null) }
    fun dropTemp() = temp.clear()
    /** 한 회사의 로그인이 두 이름에 걸쳐 있는 곳: 유튜브의 로그인은 google.com 의 쿠키로 이어짐. 이것을 막으면 로그인이 새로 고쳐지지 않아 재생을 거절당함 */
    val twins = setOf("youtube.com", "google.com", "google.co.kr")
    fun cookies(site: String): String = get(site, "cookies") ?: if (site in twins) "all" else Opts.str("cookies")
    /** 설정과 합친 값 */
    fun eff(site: String, k: String, opt: String): String = get(site, k) ?: Opts[opt].let { if (it is Boolean) (if (it) "on" else "off") else it.toString() }
}
