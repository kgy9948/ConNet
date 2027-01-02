// 유튜브 광고 차단: 설정 → yt.js(PC 판과 같은 코드), 막혔을 때 다음 방법으로 바꾸기, 간단 재생기, 구간 건너뛰기(SponsorBlock), 상태와 기록
package com.namulabs.connet

import android.webkit.WebResourceResponse
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableIntStateOf
import androidx.compose.runtime.mutableStateListOf
import androidx.compose.runtime.setValue
import androidx.webkit.JavaScriptReplyProxy
import androidx.webkit.WebViewCompat
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject

object Yt {
    val ev = "y" + java.util.UUID.randomUUID().toString().replace("-", "").take(12); const val HOST = "player.connet.internal"
    private val YT = Regex("(^|\\.)(youtube\\.com|youtube-nocookie\\.com)$"); fun isYt(host: String) = host.isNotEmpty() && YT.containsMatchIn(host)
    private val ID = Regex("^[\\w-]{11}$"); private val CH = Regex("^UC[\\w-]{22}$"); val KINDS = listOf("video", "overlay", "feed", "shelf", "premium", "still", "notice")
    /** 설정이나 상태가 바뀔 때마다 (화면이 다시 그려지게) */
    var ver by mutableIntStateOf(0); val diary = mutableStateListOf<String>()

    // 방법 묶음. 0 = 고른 세기 그대로, 막히면 차례로 (PC 판과 같은 차례)
    private class Way(val ko: String, val en: String, val use: String, val lists: Boolean)
    private val WAYS = listOf(Way("고른 세기", "Chosen strength", "", true), Way("자료와 요청 함께", "Data and requests", "data req hide skip fast", true), Way("요청만 바꾸기", "Requests only", "req hide skip fast", true), Way("필터 목록 빼고 자료만", "Data only, without filter lists", "data hide skip fast", false), Way("광고 차단기 v2.5", "Ad blocker v2.5", "hide skip fast veil", false))
    /** v2: 유튜브의 자료 · 요청 · 목록을 전혀 건드리지 않고 나온 광고를 겉에서 덮고 넘김 (PC 판과 같음) */ private const val LIGHT = 4
    /** 거절당한 뒤 이번에 켠 동안만 쓰는 방법 */ private var now = -1
    /** 고르는 것: 1 광고 차단기 · 2 광고 차단기 v2.5 */ var way: Int get() = if (Opts.int("yt.mode") == LIGHT) 2 else 1; set(v) { now = -1; tries.clear(); val m = if (v == 2) LIGHT else 0; if (Opts.int("yt.mode") != m) Opts.set("yt.mode", m) else changed() }
    val count get() = WAYS.size; val mode get() = if (now >= 0) now else Opts.int("yt.mode").coerceIn(0, WAYS.size - 1); val modeName get() = WAYS[mode].let { T(it.ko, it.en) }
    private val use get() = if (mode > 0) WAYS[mode].use else when (Opts.str("yt.level")) { "weak" -> "hide skip"; "strong" -> "data req hide skip fast"; else -> "data hide skip fast" }
    val on: Boolean get() = Opts.on("yt.on") && Sites.eff("youtube.com", "shield", "shield.on") == "on"

    /** 로그인한 채인가 (쿠키 이름만 봄) */
    private fun signedIn(profile: String) = runCatching { Profiles.cookies(profile)?.getCookie("https://www.youtube.com/")?.let { Regex("(^|; )(__Secure-3PAPISID|SAPISID)=").containsMatchIn(it) } == true }.getOrDefault(false)
    // 요청을 보는 배경 줄에서 읽는 값. 끄거나 '로그인하지 않았을 때만'이면 필터 목록의 유튜브 규칙도 함께 쉼
    @Volatile private var fast = true; @Volatile private var guest = false; @Volatile private var signed = false; private var signedAt = 0L
    fun load() { fast = on && WAYS[mode].lists; guest = Opts.on("yt.guest"); signedAt = 0L; ver++ }
    fun lists(pageHost: String, profile: String): Boolean {
        if (!isYt(pageHost)) return true; if (!fast) return false; if (!guest) return true
        val n = System.currentTimeMillis(); if (n - signedAt > 3000) { signedAt = n; signed = signedIn(profile) }; return !signed
    }

    /** 필터 목록의 유튜브 스크립트도 함께 쓸지. 약하게 쓰거나 광고를 볼 채널이 있으면 목록 쪽이 광고 정보를 지워 버리므로 쉼 */
    fun scripts(host: String, profile: String) = !isYt(host) || lists(host, profile) && allow().length() == 0 && (mode > 0 || Opts.str("yt.level") != "weak")

    /** 재생기와 로그인이 돌아가는 데 쓰는 요청: 어느 방법에서도 목록으로 막지 않음 (광고 요청은 아님) */
    private val VITAL = Regex("^https://[^/]+/(youtubei/v1/(player|next|att|log_event|guide|browse|search|get_watch|verify_session)\\b(?!/ad)|api/stats/(qoe|playback|watchtime|delayplay)\\b|ptracking\\b|s/|sw\\.js|generate_204)")
    fun vital(host: String, u: String) = if (isYt(host)) VITAL.containsMatchIn(u) else host.endsWith(".googlevideo.com") || host == "accounts.google.com" || host == "accounts.youtube.com" || host == "jnn-pa.googleapis.com" || host == "www.google.com" && ".com/js/" in u
    /** 이번에 켠 동안 광고 차단 없이 보기로 한 영상 */ private val free = java.util.concurrent.CopyOnWriteArrayList<String>(); val freeVer get() = free.size * 31 + free.hashCode()
    fun freed(u: String) = free.isNotEmpty() && isYt(Urls.host(u)) && free.any { it in u }
    fun unlessFreed(host: String, js: String) = if (!isYt(host) || free.isEmpty()) js else "if(!/[?&]v=(" + free.joinToString("|") + ")(&|$)/.test(location.search)){" + js + "}"

    // ── 페이지에 넣기 ──
    private val ORIGINS = setOf("https://youtube.com", "https://*.youtube.com", "https://youtube-nocookie.com", "https://*.youtube-nocookie.com")
    private fun code(): String? {
        if (!on) return null; val u = use.split(' '); fun flags(l: List<String>, yes: (String) -> Boolean) = JSONObject().apply { for (k in l) put(k, yes(k)) }
        val cfg = JSONObject().put("ev", ev).put("m", flags(listOf("data", "req", "hide", "skip", "fast", "veil")) { it in u }).put("b", flags(KINDS) { Opts.on("yt.$it") }).put("allow", JSONArray(allow().keys().asSequence().toList())).put("guest", Opts.on("yt.guest")).put("wait", Opts.int("yt.wait")).put("free", JSONArray(free.toList())).toString()
        return App.asset("js/yt.js").replace("/*CFG*/{}", cfg) + "\n" + App.asset("js/yt_m.js").replace("/*CFG*/{}", cfg)
    }
    @Suppress("RequiresFeature")
    fun attach(v: PageView) { if (!Shield.start) return; v.yt?.let { runCatching { it.remove() } }; v.yt = null; val c = code() ?: return; v.yt = runCatching { WebViewCompat.addDocumentStartJavaScript(v, c, ORIGINS) }.onFailure { Log.w("yt $it") }.getOrNull() }
    /** 설정이 바뀜: 열린 페이지 틀 모두에 새 코드를 걸어 둠 (다시 읽을 때부터 적용) */
    fun changed(resetRetry: Boolean = false) { if (resetRetry) { now = -1; tries.clear() }; load(); Browser.tabs.forEach { it.web?.let(::attach) } }

    // ── 페이지가 알려 오는 것 (페이지도 흉내 낼 수 있는 말이므로 모양을 확인하고, 할 수 있는 일은 다시 읽기뿐) ──
    class Seen(val v: String, var sec: Int, var chan: String, var name: String, var n: JSONObject, var ad: Boolean, val back: JavaScriptReplyProxy, var ran: Boolean = false)
    private val tries = HashMap<String, Int>(); private var said = 0L; private fun note(s: String) { diary.add(0, java.text.SimpleDateFormat("HH:mm:ss", java.util.Locale.US).format(java.util.Date()) + "  " + s); if (diary.size > 40) diary.removeAt(40) }
    private val WHY get() = mapOf("ad" to T("광고가 넘어가지 않음", "An ad did not pass"), "notice" to T("광고 차단 안내가 뜸", "Ad blocker notice shown"), "refused" to T("재생을 거절함", "Playback refused"), "dead" to T("재생이 시작되지 않음", "Playback did not start"), "buffer" to T("재생이 멈춰 있음", "Playback stalled"))
    fun take(t: Tab, origin: String, d: String, back: JavaScriptReplyProxy) {
        if (!on || !isYt(Urls.host("$origin/")) || !(isYt(t.host) || t.host == HOST)) return; val m = runCatching { JSONObject(d) }.getOrNull() ?: return; val v = m.optString("v"); if (!ID.matches(v)) return
        val s = Seen(v, m.optInt("s").coerceIn(0, 360000), m.optString("c").takeIf { CH.matches(it) }.orEmpty(), m.optString("cn").take(80), m.optJSONObject("n") ?: JSONObject(), m.optBoolean("ad"), back); val old = t.yt; if (old != null && old.v == v) { if (s.chan.isEmpty()) s.chan = old.chan; if (s.name.isEmpty()) s.name = old.name; if (s.sec == 0) s.sec = old.sec; if (m.optString("t") == "pos") { old.sec = s.sec; old.ran = true; return }; if (m.optString("t") != "video") s.ran = old.ran }; t.yt = s; ver++
        when (m.optString("t")) {
            "video" -> if (Opts.on("yt.sb")) segments(s); "runs" -> tries.remove(v)
            "stuck" -> { val w = WHY[m.optString("why")] ?: return; if (Ui.asks.any { it is Ask.Pick && it.tab === t }) return; val n = System.currentTimeMillis(); if (n - said < 1500) return; said = n; val y = m.optString("why"); if (m.optBoolean("ran")) s.ran = true; if (y == "buffer" || y == "dead" || y == "ad" && m.optBoolean("idle")) slow(t, s, w, y) else stuck(t, s, w, y) }
        }
    }
    /** 재생이 멈춰 있음: 잘 나오다가 멈춘 것이나 인터넷이 느린 것은 막힌 것이 아니므로 그대로 둠 */
    private fun slow(t: Tab, s: Seen, w: String, why: String) {
        if (s.ran && why == "buffer") { note(T("재생 중에 멈춤 · 연결이 느린 것으로 보고 그대로 둠", "Stalled while playing · left alone, looks like a slow connection")); return }
        App.pool.execute { val t0 = System.nanoTime(); val good = runCatching { val c = java.net.URL("https://www.youtube.com/generate_204").openConnection() as java.net.HttpURLConnection; c.connectTimeout = 1500; c.readTimeout = 1500; c.setRequestProperty("User-Agent", Agent.mobile); val r = c.responseCode; c.disconnect(); r == 204 }.getOrDefault(false) && System.nanoTime() - t0 < 2_000_000_000
            App.main.post { if (!good) note(T("재생이 시작되지 않음 · 연결이 느려 그대로 둠", "Did not start · left alone, the connection is slow")) else if (t in Browser.tabs && last(t)?.let { it.v == s.v && (!it.ran || why != "buffer") } == true) stuck(t, s, w, why) } }
    }
    private fun stuck(t: Tab, s: Seen, w: String, why: String) { note("$w · $modeName"); if (why == "refused" || why == "dead") refused(t, s) else if (Opts.on("yt.force")) next(t) }
    /** 재생기가 오류를 냄: 한 번만 저절로, 유튜브의 자료와 요청을 고치지 않는 방법(v2)으로 보던 초부터 다시. 그것도 안 되면 고를 것을 보여 줌 */
    private fun refused(t: Tab, s: Seen) {
        if (!Opts.on("yt.force") || mode >= LIGHT || tries.containsKey(s.v)) { tries.remove(s.v); note(T("다시 열어도 거절함", "Refused again")); offer(t, s.v, s.sec, true); return }
        if (tries.size > 200) tries.clear(); tries[s.v] = 1; now = LIGHT; changed(); note("→ $modeName"); Ui.toast(T("유튜브가 재생을 거절해 다른 방법으로 다시 엽니다: ", "YouTube refused to play, trying another way: ") + modeName); again(t, s.v, s.sec)
    }
    private fun again(t: Tab, v: String, s: Int) { val from = t.url; val attempt = now; val u = at(from, v, s); App.main.postDelayed({ if (on && now == attempt && t.url == from && t in Browser.tabs) { t.playOnce = System.currentTimeMillis() + 15000; t.load(u) } }, 300) }
    fun last(t: Tab?): Seen? = t?.yt?.takeIf { it.v in t.url }

    /** 단추로 누른 강제 우회: 지금 몇 초인지 물어본 뒤에 */
    fun hand(t: Tab) { last(t)?.let(::ask); App.main.postDelayed({ if (t in Browser.tabs) { note(T("직접 누름", "Pressed by hand") + " · $modeName"); next(t) } }, 250) }
    /** 강제 우회: 다음 방법으로 바꾸고 보던 초부터 다시 읽음. 다 해 봤으면 간단 재생기를 권함 */
    fun next(t: Tab) {
        val m = last(t); val v = m?.v ?: idOf(t.url) ?: run { Ui.toast(T("동영상을 튼 뒤에 눌러 주세요", "Open a video first")); return }; val n = tries[v] ?: 0; if (tries.size > 200) tries.clear()
        if (n >= WAYS.size - 1) { tries.remove(v); now = -1; changed(); note(T("모든 방법이 막힘", "Every method failed")); offer(t, v, m?.sec ?: 0); return }
        val to = (mode + 1) % WAYS.size; tries[v] = n + 1; now = to; changed(); note("→ $modeName"); Ui.toast(T("유튜브가 광고 차단을 막아 다른 방법으로 다시 엽니다: ", "Trying another way: ") + modeName); again(t, v, m?.sec ?: 0)
    }
    fun idOf(u: String) = (Regex("[?&]v=([\\w-]{11})(?:[&#]|$)").find(u) ?: Regex("/(?:shorts|embed|live)/([\\w-]{11})(?:[/?#]|$)").find(u))?.groupValues?.get(1)
    /** 같은 주소를 보던 초부터. 간단 재생기에서는 원래 페이지로 */
    fun at(url: String, v: String, s: Int): String { if (Urls.host(url) == HOST) return "https://m.youtube.com/watch?v=$v" + if (s > 3) "&t=${s}s" else ""; val u = url.substringBefore('#').replace(Regex("([?&])t=[^&]*&?"), "$1").trimEnd('&', '?'); return if (s > 3 && "/watch" in u) u + (if ('?' in u) "&" else "?") + "t=${s}s" else u }
    private fun offer(t: Tab, v: String, s: Int, refused: Boolean = false) {
        val f = Opts.str("yt.front").trim().takeIf { it.startsWith("https://") && "%s" in it }
        Ui.ask(Ask.Pick(t, if (refused) T("유튜브가 이 영상을 틀어 주지 않습니다", "YouTube refuses to play this video") else T("지금은 유튜브 광고를 막지 못합니다", "YouTube ads can't be blocked right now"), if (refused) T("광고 차단 때문인지, 로그인이나 영상 때문인지는 아래에서 하나씩 해 보면 알 수 있습니다.", "Try these one by one to see whether blocking, the sign-in or the video is the reason.") else T("유튜브가 바뀐 것일 수 있습니다.", "YouTube may have changed."), listOfNotNull("small" to T("간단 재생기로 보기", "Watch in the simple player"), if (f != null) "front" to T("내가 정한 곳에서 열기", "Open at my own site") else null, if (refused) "free" to T("이 영상만 광고 차단 없이", "This video without ad blocking") else null, if (refused) "retry" to T("다시 시도", "Try again") else "again" to T("처음 방법으로 다시", "Try the first method again"))) { k ->
            when (k) { "small" -> small(t, v, s); "front" -> t.load(f!!.replace("%s", v)); "again" -> t.reload(); "free" -> { free.remove(v); free.add(v); if (free.size > 30) free.removeAt(0); changed(); again(t, v, s) }; "retry" -> { now = -1; changed(); again(t, v, s) } } })
    }

    // ── 간단 재생기: 유튜브의 삽입용(쿠키를 쓰지 않는) 재생기를 우리 빈 페이지에 담음 ──
    fun small(t: Tab, v: String? = null, s: Int = 0) { val m = last(t); val id = v ?: m?.v ?: idOf(t.url) ?: run { Ui.toast(T("동영상을 튼 뒤에 눌러 주세요", "Open a video first")); return }; m?.let { ask(it) }; val go = { val x = maxOf(s, last(t)?.sec ?: 0); t.playOnce = System.currentTimeMillis() + 15000; t.load("https://$HOST/?v=$id" + if (x > 3) "&s=$x" else "") }; if (m == null) go() else App.main.postDelayed(go, 200) }
    fun page(url: String): WebResourceResponse {
        val v = Regex("[?&]v=([\\w-]{11})(&|$)").find(url)?.groupValues?.get(1); val s = Regex("[?&]s=(\\d{1,6})(&|$)").find(url)?.groupValues?.get(1)
        val b = if (v == null) "<!DOCTYPE html><title></title>" else "<!DOCTYPE html><html><head><meta charset=utf-8><meta name=viewport content=\"width=device-width,initial-scale=1\"><title>" + T("간단 재생기", "Simple player") + "</title><style>html,body{margin:0;height:100%;background:#000}iframe{border:0;width:100%;height:100%;display:block}</style></head><body><iframe allow=\"autoplay; fullscreen; encrypted-media; picture-in-picture\" allowfullscreen referrerpolicy=\"strict-origin-when-cross-origin\" src=\"https://www.youtube-nocookie.com/embed/$v?autoplay=1&playsinline=1" + (if (s != null) "&start=$s" else "") + "\"></iframe></body></html>"
        return WebResourceResponse("text/html", "utf-8", 200, "OK", mapOf("Cache-Control" to "no-store", "Referrer-Policy" to "strict-origin-when-cross-origin"), b.toByteArray().inputStream())
    }

    // ── 이 채널은 광고 보기 ──
    fun allow(): JSONObject = runCatching { JSONObject(Opts.str("yt.allow")) }.getOrDefault(JSONObject())
    fun allowed(ch: String) = allow().has(ch)
    fun setAllow(ch: String, name: String, yes: Boolean) { if (!CH.matches(ch)) return; val a = allow(); if (yes) a.put(ch, name.take(80)) else a.remove(ch); Opts.set("yt.allow", a.toString()) }

    // ── 구간 건너뛰기: 영상 번호 해시의 앞 네 글자만 보냄 (어느 영상인지 서버는 알 수 없음) ──
    private fun segments(s: Seen) = App.pool.execute {
        try {
            val h = java.security.MessageDigest.getInstance("SHA-256").digest(s.v.toByteArray()).joinToString("") { "%02x".format(it) }.take(4); val q = android.net.Uri.encode(JSONArray(Opts.words("yt.sbcats").filter { Regex("^[a-z_]{3,20}$").matches(it) }).toString())
            val c = java.net.URL("https://sponsor.ajay.app/api/skipSegments/$h?categories=$q").openConnection() as java.net.HttpURLConnection; c.connectTimeout = 9000; c.readTimeout = 9000; c.setRequestProperty("User-Agent", "ConNet"); if (c.responseCode == 404) return@execute; val a = JSONArray(c.inputStream.use { String(it.readBytes()) })
            val out = JSONArray(); for (i in 0 until a.length()) { val o = a.getJSONObject(i); if (o.optString("videoID") != s.v) continue; val l = o.getJSONArray("segments"); for (j in 0 until l.length()) { val x = l.getJSONObject(j); val g = x.optJSONArray("segment") ?: continue; if (x.optString("actionType", "skip") == "skip" && g.length() == 2 && g.getDouble(1) > g.getDouble(0)) out.put(g) } }
            if (out.length() > 0) App.main.post { tell(s, JSONObject().put("v", s.v).put("segs", out)) }
        } catch (e: Exception) { App.main.post { note(T("구간 정보를 받지 못함", "Could not get sponsor segments")) } }
    }
    private fun tell(s: Seen, o: JSONObject) { runCatching { s.back.postMessage(JSONObject().put("yt", o.toString()).toString()) } }
    /** 지금 숫자를 알려 달라고 함 */
    fun ask(s: Seen) = tell(s, JSONObject().put("stat", true)); fun askAll() = Browser.tabs.filter { it.web != null && !it.resting }.mapNotNull(::last).take(6).forEach(::ask)
}
