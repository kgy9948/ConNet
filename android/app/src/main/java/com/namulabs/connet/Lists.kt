// 필터 목록: 공식 주소에서 받기 · 새로 고침 · 엮기 (PC 판 ListStore 와 같은 목록)
package com.namulabs.connet

import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import com.namulabs.connet.filter.*
import org.json.JSONObject
import java.io.File
import java.net.HttpURLConnection
import java.net.URL

class ListInfo(val id: String, val name: String, val url: String, val license: String, val ko: String, val en: String, val on: Boolean = false, val trusted: Boolean = false, val own: Boolean = false) { val file: File get() = App.file("lists/$id.txt") }

object Lists {
    private const val UA = "https://ublockorigin.github.io/uAssets/filters/"
    val builtin = listOf(
        ListInfo("easylist", "EasyList", "https://easylist.to/easylist/easylist.txt", "GPLv3 / CC BY-SA 3.0", "전 세계 광고", "Ads worldwide", true), ListInfo("easyprivacy", "EasyPrivacy", "https://easylist.to/easylist/easyprivacy.txt", "GPLv3 / CC BY-SA 3.0", "추적기 · 분석 도구", "Trackers and analytics", true),
        ListInfo("listkr", "List-KR", "https://cdn.jsdelivr.net/npm/@list-kr/filterslists@latest/dist/filterslist-uBlockOrigin.txt", "GPLv3", "한국 사이트 광고 · 추적 · 차단 방해", "Korean sites", true), ListInfo("ubo", "uBlock filters", UA + "filters.txt", "GPLv3", "까다로운 광고 · 차단 방해 풀기", "Stubborn ads, anti-blocker walls", true, true),
        ListInfo("ubo-unbreak", "uBlock filters – Unbreak", UA + "unbreak.txt", "GPLv3", "잘못 막혀 깨지는 사이트 고치기", "Fixes sites broken by blocking", true, true), ListInfo("ubo-badware", "uBlock filters – Badware risks", UA + "badware.txt", "GPLv3", "위험한 사이트 막기", "Risky sites", true, true), ListInfo("ubo-privacy", "uBlock filters – Privacy", UA + "privacy.txt", "GPLv3", "추적 매개변수 · 추적기 더 막기", "More trackers and tracking parameters", true, true),
        ListInfo("ubo-mobile", "uBlock filters – Mobile", UA + "filters-mobile.txt", "GPLv3", "모바일 사이트 광고", "Ads on mobile sites", true, true), ListInfo("cookie", "EasyList Cookie List", "https://secure.fanboy.co.nz/fanboy-cookiemonster.txt", "GPLv3 / CC BY-SA 3.0", "쿠키 동의 창 숨기기", "Hides cookie consent notices"), ListInfo("annoy", "Fanboy's Annoyance List", "https://secure.fanboy.co.nz/fanboy-annoyance.txt", "GPLv3 / CC BY-SA 3.0", "알림 권유 · 소셜 단추 · 떠다니는 창", "Nags, social buttons, floating boxes"),
        ListInfo("urlhaus", "Malicious URL Blocklist", "https://malware-filter.gitlab.io/malware-filter/urlhaus-filter-ag-online.txt", "CC BY-SA 4.0 / MIT", "악성 코드 주소", "Malware addresses"), ListInfo("lowe", "Peter Lowe's list", "https://pgl.yoyo.org/adservers/serverlist.php?hostformat=adblockplus&showintro=1&mimetype=plaintext", "McRae GPL", "광고 · 추적 서버 이름", "Ad and tracking servers"))
    @Volatile var current: Engine? = null; private set
    @Volatile var mine: Engine? = null; private set
    var state by mutableStateOf(""); private set; var ver by mutableStateOf(0); private set; var ready: () -> Unit = {}; private var busy = false

    fun all() = builtin + Opts.arr("lists.custom").mapNotNull { val u = it.optString("url"); if (u.startsWith("https://", true)) ListInfo("c" + Hash.str(u).toULong().toString(16), it.optString("name").ifEmpty { Urls.host(u) }, u, "—", "직접 넣은 목록", "Added by you", true, false, true) else null }
    fun isOn(x: ListInfo): Boolean { val w = Opts.words("lists.on"); return "-${x.id}" !in w && (x.on || "+${x.id}" in w || (x.id == "cookie" && Opts.on("cookiebanner"))) }
    fun turn(x: ListInfo, on: Boolean) { val w = Opts.words("lists.on").toMutableList(); w.remove("+" + x.id); w.remove("-" + x.id); if (on != x.on) w.add((if (on) "+" else "-") + x.id); Opts.set("lists.on", w.joinToString(" ")); refresh(false) }
    private fun key() = "1" + all().filter(::isOn).joinToString("") { "|${it.id}${it.file.length()}.${it.file.lastModified()}" }
    private val bin get() = App.file("lists/filters.bin"); private val meta get() = App.file("lists/lists.json")

    /** 배경 줄에서: 저장본이 맞으면 바로, 아니면 엮고, 없거나 오래된 목록은 받기 */
    fun start() { compileMine(); val e = Engine.load(bin, key()); if (e != null) set(e) else if (all().any { isOn(it) && it.file.exists() }) rebuild(); if (Opts.on("lists.auto") || current == null) App.main.postDelayed({ refresh(false) }, 1500) }
    /** 처음 몇 번이 느리지 않게 미리 몇 번 돌려 둠 (공용 접미사 읽기 포함) */
    private fun warm(e: Engine) { val q = Req(); repeat(150) { for (u in arrayOf("https://www.example.co.kr/a/b.js?x=1", "https://i.example.com/img/1.png")) if (q.set(u, "news.example.org", 4)) e.check(q) } }
    private fun set(e: Engine) { runCatching { warm(e) }; current = e; App.main.post { ver++; ready() } }
    private fun rebuild() { val t = System.nanoTime(); val k = key(); val l = all().filter { isOn(it) && it.file.exists() }; say(T("차단 목록 정리 중", "Preparing block lists")); val e = Engine.compile(l.map { x -> ListText(x.id, x.trusted) { x.file.readText() } }); e.key = k; if (l.isNotEmpty()) runCatching { e.save(bin, k) }.onFailure { Log.w("filter save $it") }; Log.w("filters ${l.size} lists ${e.netRules}+${e.cosRules} ${(System.nanoTime() - t) / 1000000} ms"); set(e); say("") }
    fun compileMine() { val t = Opts.str("filters.mine"); mine = if (t.isBlank()) null else runCatching { Engine.compile(listOf(ListText("mine", t, true))) }.getOrNull(); App.main.post { ready() } }
    private fun say(s: String) { App.main.post { state = s } }
    fun refresh(force: Boolean, done: (Int) -> Unit = {}) { if (busy) return; busy = true; App.bg.execute { val bad = runCatching { update(force) }.getOrElse { Log.w("lists $it"); 1 }; busy = false; say(""); App.main.post { done(bad); if (bad > 0 && Opts.on("lists.auto")) App.main.postDelayed({ refresh(false) }, 660_000) } } }
    private fun update(force: Boolean): Int {
        val m = runCatching { JSONObject(meta.readText()) }.getOrDefault(JSONObject()); var bad = 0; val now = System.currentTimeMillis()
        for (x in all().filter(::isOn)) {
            val o = m.optJSONObject(x.id) ?: JSONObject(); val has = x.file.exists(); if (has && !force && now - o.optLong("t") < o.optDouble("days", 1.0) * 86400000) continue; if (!has && !force && now - o.optLong("try") < 600000) continue
            say(T("받는 중: ", "Getting ") + x.name)
            val get = {
                val c = URL(x.url).openConnection() as HttpURLConnection; c.connectTimeout = 15000; c.readTimeout = 30000; c.setRequestProperty("User-Agent", "Mozilla/5.0"); if (has && o.optString("etag").isNotEmpty()) c.setRequestProperty("If-None-Match", o.getString("etag"))
                try { when (c.responseCode) { 304 -> o.put("t", now)
                    200 -> { if (c.url.protocol != "https") error("http"); val b = c.inputStream.use { s -> val out = java.io.ByteArrayOutputStream(); val buf = ByteArray(65536); while (true) { val n = s.read(buf); if (n < 0) break; out.write(buf, 0, n); if (out.size() > 40_000_000) error("big") }; out.toByteArray() }
                        if (!looksList(String(b, 0, minOf(b.size, 2000)))) error("not a list"); if (!has || !x.file.readBytes().contentEquals(b)) App.write(x.file, b); o.put("t", now).put("etag", c.getHeaderField("ETag") ?: "").put("days", expires(String(b, 0, minOf(b.size, 3000)))) }
                    else -> error("HTTP ${c.responseCode}") } } finally { c.disconnect() }
            }
            runCatching(get).recoverCatching { Thread.sleep(1500); get() }.onFailure { bad++; o.put("try", now); Log.w("list ${x.id}: ${it.message}") }
            m.put(x.id, o)
        }
        val cm = m.optJSONObject("calm") ?: JSONObject(); if (force || now - cm.optLong("t") > 7 * 86400_000L && now - cm.optLong("try") > 3600_000) { cm.put("try", now); runCatching { val c = URL(com.namulabs.connet.filter.Calm.URL).openConnection() as HttpURLConnection; c.connectTimeout = 10000; c.readTimeout = 10000; if (c.responseCode == 200) c.inputStream.use { com.namulabs.connet.filter.Calm.take(String(Boards.all(it, 200_000) ?: ByteArray(0))) }; cm.put("t", now) }.onFailure { Log.w("calm ${it.message}") }; m.put("calm", cm) }
        App.write(meta, m.toString()); if (current?.key != key()) rebuild(); return bad
    }
    fun updated(id: String) = runCatching { JSONObject(meta.readText()).getJSONObject(id).getLong("t") }.getOrDefault(0L)
    fun looksList(t: String): Boolean { val h = t.trimStart('\uFEFF', ' ', '\r', '\n'); return h.length >= 10 && !h.startsWith("<") && (h[0] in "![#" || h.startsWith("||") || h.startsWith("0.0.0.0") || h.startsWith("127.0.0.1")) }
    fun expires(t: String): Double { val m = Regex("Expires:\\s*(\\d+)\\s*(hour|day)?", RegexOption.IGNORE_CASE).find(t) ?: return 2.0; var n = m.groupValues[1].toDouble(); if (m.groupValues[2].equals("hour", true)) n /= 24; return n.coerceIn(0.5, 7.0) }
    fun ruleText(e: Engine?, rule: Int): String { if (e == null || rule < 0) return ""; val (id, line) = e.ruleSource(rule); return runCatching { if (id == "mine") Opts.str("filters.mine").lineSequence().elementAt(line - 1).trim() else all().first { it.id == id }.let { x -> x.file.useLines { it.elementAt(line - 1).trim() } + "  · " + x.name } }.getOrDefault("") }
}
