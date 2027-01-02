// 페이지 틀: WebView 한 개와 그 신호들. 기본 화면(메뉴 · 대화 상자 · 오류 · 권한 창)은 모두 앱의 것으로 바꿈
package com.namulabs.connet

import android.annotation.SuppressLint
import android.content.Context
import android.content.Intent
import android.content.res.Resources
import android.graphics.Bitmap
import android.graphics.Rect
import android.net.Uri
import android.net.http.SslError
import android.os.Message
import android.view.ActionMode
import android.view.ContextThemeWrapper
import android.view.Menu
import android.view.MenuInflater
import android.view.MenuItem
import android.view.View
import android.webkit.*
import androidx.compose.ui.graphics.toArgb
import androidx.webkit.*
import com.namulabs.connet.filter.Psl
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.NowThemes
import org.json.JSONObject

/** 페이지의 밝기(prefers-color-scheme)가 앱의 테마를 따르게 하는 틀 */
class PageCtx(base: Context) : ContextThemeWrapper(base, R.style.PageLight) {
    var dark = false; private val lt = base.resources.newTheme().apply { applyStyle(R.style.PageLight, true) }; private val dk = base.resources.newTheme().apply { applyStyle(R.style.PageDark, true) }
    override fun getTheme(): Resources.Theme = if (dark) dk else lt
}

@SuppressLint("SetJavaScriptEnabled", "ViewConstructor")
class PageView(val pc: PageCtx, var tab: Tab) : WebView(pc) {
    val early = ArrayList<ScriptHandler>(); var yt: ScriptHandler? = null; val primed = LinkedHashMap<String, Pair<String, List<ScriptHandler>>>(); var verdict = 0; var lastX = 0f; var lastY = 0f; var dead = false; var firstUrl = false; var ahead = false; var preview = false; /** 보이지 않게 글만 읽는 틀 */ var quiet: (() -> Unit)? = null; var status = 0; private var failed: Pair<String, Int>? = null
    /** 이 문서의 도우미와 잇는 줄 */ private var port: JavaScriptReplyProxy? = null; private var fixed: List<Fix> = emptyList(); private var asked = 0; private val answers = HashMap<Int, (JSONObject?) -> Unit>()

    val turns = Turns(this); /** 뒤로 갈 곳이 있는가 (스스로 넘어간 자리는 세지 않음) */ fun canBack() = canGoBack() && turns.back() > 0
    override fun dispatchTouchEvent(e: android.view.MotionEvent): Boolean { if (e.actionMasked == android.view.MotionEvent.ACTION_DOWN) turns.touched = true; return super.dispatchTouchEvent(e) }
    override fun dispatchKeyEvent(e: android.view.KeyEvent): Boolean { if (e.keyCode != android.view.KeyEvent.KEYCODE_BACK) turns.touched = true; return super.dispatchKeyEvent(e) }
    // 같은 값이라도 설정을 다시 넣으면 엔진이 남겨 둔 앞뒤 페이지를 모두 버리므로, 바뀐 것만 넣음
    private val was = HashMap<String, Any>()

    init {
        if (tab.profile.isNotEmpty() && Profiles.ok) WebViewCompat.setProfile(this, tab.profile)
        setBackgroundColor(NowThemes.lookNow(pc.baseContext).let { if (it.dark) 0xFF17181B.toInt() else -1 })
        settings.apply {
            javaScriptEnabled = true; domStorageEnabled = true; allowFileAccess = false; allowContentAccess = false; @Suppress("DEPRECATION") run { allowFileAccessFromFileURLs = false; allowUniversalAccessFromFileURLs = false; databaseEnabled = false }
            builtInZoomControls = true; displayZoomControls = false; setSupportZoom(true); useWideViewPort = true; loadWithOverviewMode = true; setSupportMultipleWindows(true); javaScriptCanOpenWindowsAutomatically = true; mixedContentMode = WebSettings.MIXED_CONTENT_COMPATIBILITY_MODE
            setGeolocationEnabled(true); @Suppress("DEPRECATION") run { saveFormData = false; savePassword = false }
        }
        fun f(x: String) = WebViewFeature.isFeatureSupported(x)
        if (f(WebViewFeature.REQUESTED_WITH_HEADER_ALLOW_LIST)) WebSettingsCompat.setRequestedWithHeaderOriginAllowList(settings, emptySet())       // 어떤 앱인지 사이트에 알리지 않음
        if (f(WebViewFeature.ATTRIBUTION_REGISTRATION_BEHAVIOR)) WebSettingsCompat.setAttributionRegistrationBehavior(settings, WebSettingsCompat.ATTRIBUTION_BEHAVIOR_DISABLED)
        if (f(WebViewFeature.WEB_AUTHENTICATION)) runCatching { WebSettingsCompat.setWebAuthenticationSupport(settings, WebSettingsCompat.WEB_AUTHENTICATION_SUPPORT_NONE) }
        if (f(WebViewFeature.WEBVIEW_MEDIA_INTEGRITY_API_STATUS)) WebSettingsCompat.setWebViewMediaIntegrityApiStatus(settings, WebViewMediaIntegrityApiStatusConfig.Builder(WebViewMediaIntegrityApiStatusConfig.WEBVIEW_MEDIA_INTEGRITY_API_DISABLED).build())
        isVerticalScrollBarEnabled = true; overScrollMode = OVER_SCROLL_NEVER; isLongClickable = true; setOnLongClickListener { held() }
        if (WebViewFeature.isFeatureSupported(WebViewFeature.OFF_SCREEN_PRERASTER) && Opts.on("preraster") && !Opts.on("engine.plain")) WebSettingsCompat.setOffscreenPreRaster(settings, true)
        cookies()?.setAcceptThirdPartyCookies(this, false); webViewClient = Client(); webChromeClient = Chrome()
        setDownloadListener { u, ua, cd, mime, len -> tab.trip = null; tab.notPage(); tab.aim = ""; if (!preview) Downloads.offer(tab, u, ua, cd, mime, len) }
        setFindListener { i, n, done -> Ui.find?.let { if (it.tab == tab) { it.at = if (n == 0) 0 else i + 1; it.n = n; it.done = done } } }
        apply(""); Shield.attach(this)
    }
    fun cookies(): CookieManager? = Profiles.cookies(tab.profile)
    private inline fun <T : Any> put(k: String, v: T, f: (T) -> Unit) { if (was[k] != v) { was[k] = v; f(v) } }
    /** 앞뒤로 한 걸음. 그 사이트의 이름표나 스크립트 설정이 지금과 다를 때만 먼저 맞춤 */
    fun step(d0: Int) { val d = if (d0 == -1) -maxOf(1, turns.back()) else d0; turns.stay(); val l = copyBackForwardList(); val u = (0 until l.size).let { r -> (l.currentIndex + d).takeIf { it in r } }?.let { l.getItemAtIndex(it).url }; if (u != null && Urls.isWeb(u)) { val h = Urls.host(u); val s = Psl.site(h); if (was["ua"] != uaFor(s) || was["js"] != (Sites.eff(s, "js", "js.on") == "on")) apply(h) }; if (d < -1) goBackOrForward(d) else if (d < 0) goBack() else goForward() }
    /** 까다로운 사이트에는 이 엔진의 이름표를 고치지 않고 그대로 (빈 글 = 엔진의 것) */
    private fun uaFor(site: String) = Opts.str("ua").ifBlank { if (Sites.eff(site, "desktop", "desktop") == "on") Agent.desktop else if (Refuse.calm(site)) "" else Agent.mobile }
    private var meta0: UserAgentMetadata? = null

    /** 사이트 값과 설정을 페이지 틀에 맞춤 */
    @Suppress("RequiresFeature")
    fun apply(host: String) {
        val site = Psl.site(host); val s = settings; put("js", Sites.eff(site, "js", "js.on") == "on") { s.javaScriptEnabled = it }
        val ask = Media.tab !== tab && Floats.tab !== tab && System.currentTimeMillis() > tab.playOnce && Sites.eff(site, "autoplay", "autoplay") != "allow"; if (s.mediaPlaybackRequiresUserGesture != ask) s.mediaPlaybackRequiresUserGesture = ask
        put("cookies", Sites.cookies(site) == "all") { cookies()?.setAcceptThirdPartyCookies(this, it) }
        val desk = Sites.eff(site, "desktop", "desktop") == "on"; 
        val own = uaFor(site).isEmpty(); put("ua", uaFor(site)) { s.userAgentString = it.ifEmpty { null } }
        if (WebViewFeature.isFeatureSupported(WebViewFeature.USER_AGENT_METADATA) && (!own || was["meta"] != null)) put("meta", if (own) "own" else desk.toString()) { runCatching { if (meta0 == null) meta0 = WebSettingsCompat.getUserAgentMetadata(s); WebSettingsCompat.setUserAgentMetadata(s, meta0.takeIf { own } ?: Agent.meta(desk)) } }
        importantForAutofill = if (Opts.on("autofill") && !tab.hidden && tab.unsafe == null) View.IMPORTANT_FOR_AUTOFILL_AUTO else View.IMPORTANT_FOR_AUTOFILL_NO_EXCLUDE_DESCENDANTS
        val z = (Sites.get(site, "zoom")?.toIntOrNull() ?: Opts.int("zoom.def")).coerceIn(50, 300); if (s.textZoom != z) s.textZoom = z
        val dark = NowThemes.isDark(pc.baseContext); pc.dark = dark
        if (WebViewFeature.isFeatureSupported(WebViewFeature.ALGORITHMIC_DARKENING)) put("dark", dark && (Sites.get(site, "dark") ?: if (Opts.on("dark.pages")) "on" else "off") == "on") { WebSettingsCompat.setAlgorithmicDarkeningAllowed(s, it) }
        if (WebViewFeature.isFeatureSupported(WebViewFeature.SAFE_BROWSING_ENABLE)) put("safe", Opts.on("safebrowsing")) { WebSettingsCompat.setSafeBrowsingEnabled(s, it) }
        val keep = Opts.on("bfcache") && !Opts.on("engine.plain")      // 몇 장을 둘지 정하면 끈 것이 다시 켜지므로, 켠 때만 정함
        if (WebViewFeature.isFeatureSupported(WebViewFeature.BACK_FORWARD_CACHE)) put("keep", keep) { WebSettingsCompat.setBackForwardCacheEnabled(s, it) }
        if (keep && WebViewFeature.isFeatureSupported(WebViewFeature.BACK_FORWARD_CACHE_SETTINGS_EXPERIMENTAL_V3)) put("pages", Browser.keepMax()) { n -> runCatching { WebSettingsCompat.getBackForwardCacheSettings(s).maxPagesInCache = n } }
        if (WebViewFeature.isFeatureSupported(WebViewFeature.MUTE_AUDIO)) put("mute", tab.muted || preview) { WebViewCompat.setAudioMuted(this, it) }
    }
    fun go(u: String, more: Boolean = false) { Ends.step(if (more) "load again" else "load"); if (asking) { if (direct) Ui.probe?.invoke("nested load") else { App.main.post { if (!dead) go(u, more) }; return } }; if (Roads.pending) { Roads.run { if (!dead) go(u, more) }; return }; if (!more) { turnNo++; turns.start(u) }; if (u.startsWith("view-source:") || u == "about:blank") { loadUrl(u); return }; if (!Urls.isWeb(u)) return; tab.left(u); tab.held(u)?.let { tab.riskPage(u, it); return }; tab.going = u; tab.pageHost = Urls.host(u); tab.cfg = Shield.cfg(Psl.site(tab.pageHost)); apply(tab.pageHost); Shield.prime(this, u); loadUrl(u) }
    /** 페이지가 시작한 이동을 이 주소로 다시: 그 페이지가 가게 하고, 그럴 수 없으면 우리가 감 */
    private var turnNo = 0; /** 다시 보낸 이동의 주소 · 엔진이 정말 받으러 나섰는가 */ @Volatile private var sentTo = ""; @Volatile private var sent = false
    /** 그 사이트의 이름표(UA)가 지금과 다른가. 이름표를 바꾸면 엔진이 보던 페이지를 다시 읽어, 페이지가 막 시작한 이동은 사라짐 → 우리가 가야 함 */
    private fun flips(h: String) = was["ua"].let { it != null && it != uaFor(Psl.site(h)) }
    /** 엔진이 이동을 묻는 자리 안에서 새로 가거나 이름표를 바꾸면, 다루던 이동이 그 자리에서 사라져 엔진이 앱까지 끝낼 수 있음 → 대답한 뒤에 */
    private fun later(f: () -> Unit) { val n = ++turnNo; if (direct) f() else App.main.post { if (!dead && n == turnNo) f() } }; private var asking = false; companion object { /** 시험용: 예전처럼 그 자리에서 */ var direct = false }
    private fun turn(x: String, gesture: Boolean) {
        val t = tab; if (flips(Urls.host(x)) && t.trip == null) { go(x, true); return }
        if (t.trip != null || !Urls.isWeb(url.orEmpty()) || !settings.javaScriptEnabled || Sites.eff(Psl.site(Urls.host(x)), "js", "js.on") != "on") { t.trip?.last = x; go(x, true); return }
        // 막 그만두게 한 이동의 뒷정리가 늦으면 새 이동까지 함께 사라질 수 있어, 떠나지 않았으면 우리가 감
        val no = ++turnNo; var left = 2; sent = false; sentTo = x
        fun ask() { turns.own = x; js("(setTimeout(()=>location.${if (gesture) "assign" else "replace"}(${JSONObject.quote(x)}),0),1)") }
        fun self() {
            if (dead || no != turnNo || t.trip != null || sent || Arrive.same(url.orEmpty(), x) || t.halted) return
            Log.w("the page did not leave, again"); if (--left > 0) { ask(); App.main.postDelayed(::self, 900) } else { turnNo++; turns.own = ""; turns.leaving(); go(x, true) }
        }
        ask(); App.main.postDelayed(::self, 900)
    }
    private fun askPlain(u: String, plain: String) { val t = tab; fun pass(keep: Boolean) { val x = Risk(Risks.keyOf(plain), "", "http", System.currentTimeMillis()); if (keep) t.allowed.allow(x) else t.once = x; t.error = null; go(plain) }; t.unsafe = null; t.progress = 100; t.url = plain; t.error = PageError("http", u, "", go = { pass(false) }, keep = { pass(true) }) }
    /** 우리가 https 로 바꾼 주소가 열리지 않음 (닫힘 · 낡은 인증서): 원래의 http 로. 바꾼 것이 아니면 false */
    private fun fallBack(u: String): Boolean {
        val t = tab; val up = t.upgraded; if (up == null || Urls.host(up) != Urls.host(u) || !u.startsWith("https://")) return false; t.upgraded = null; val plain = "http://" + u.substring(8); Browser.plainOk.add(Urls.host(u)); turns.fell = u
        if (!t.plain(plain, t.cfg.https)) { askPlain(u, plain); return true }; 
        // 열리지 못한 자리에는 엔진의 오류 페이지가 곧 들어섬: 들어선 뒤에 떠나고, 그 자리는 뒤로 갈 때 건너뜀
        val no = ++falls; fun leave() { if (dead || no != falls || Arrive.late(t, u)) return; falls++; t.trip?.last = plain; if (Urls.host(url.orEmpty()) == Urls.host(u)) { turns.leaving(); t.trip = null; turn(plain, false) } else turn(plain, byUser) };   /* 오류 페이지를 갈아 끼움. 안 되면 새로 가고 그 자리는 적어 둔 대로 건너뜀 */ fallen = ::leave; App.main.postDelayed(::leave, 700); return true
    }
    /** https 로 바꾼 주소가 4초 안에 열리지 않으면 443 이 닫힌 것인지 느릴 뿐인지 가림. 닫혔으면 원래 주소로, 느린 것이면 12초까지 기다림 */
    private var upNo = 0; fun upgradeWatch(u: String) {
        val no = ++upNo; val t = tab; val h = Urls.host(u); val n0 = turns.lands; fun stuck() = !dead && no == upNo && turns.lands == n0 && t.upgraded != null && !t.halted && t.error == null
        fun off() { if (stuck()) { Log.w("https does not answer, going back to http"); stopLoading(); fallBack(u) } }
        App.main.postDelayed({ if (stuck()) App.pool.execute { val open = !Roads.on && runCatching { java.net.Socket().use { it.connect(java.net.InetSocketAddress(h, 443), 1500) } }.isSuccess; App.main.post { if (!open) off() else App.main.postDelayed(::off, 12_000) } } }, 4000)
    }
    /** 사용자가 뒤로 · 멈춤을 누름: 우리가 다시 가려던 것은 거둠 */ fun leave() { turnNo++; falls++; upNo++; fallen = null }
    private var byUser = false; private var falls = 0; private var fallen: (() -> Unit)? = null
    fun end() { dead = true; (parent as? android.view.ViewGroup)?.removeView(this); stopLoading(); webChromeClient = null; destroy() }
    fun js(code: String, back: (String) -> Unit = {}) = evaluateJavascript(code) { back(it ?: "null") }
    /** 페이지가 원래 크기라 더 줄일 수 없는가 */
    @Suppress("DEPRECATION") fun smallest() = !canZoomOut()

    fun message(d: String, origin: String, main: Boolean, back: JavaScriptReplyProxy) {
        if (dead || d.length > 700_000) return; val t = tab; val m = runCatching { JSONObject(d) }.getOrNull() ?: return
        fun reply(f: () -> String?) = App.pool.execute { val r = runCatching(f).getOrElse { Log.w("page $it"); null }; if (r != null) App.main.post { if (!dead) runCatching { back.postMessage(r) } } }
        when (m.optString("t")) {
            "hi" -> { if (main) { port = back; fixed = emptyList(); pinned = false; pins(); tab.fixOff = false; if (Opts.on("fix.on")) { val p = m.optString("p").ifEmpty { "/" }; App.pool.execute { val l = Fixes.forPage(Urls.host("$origin/"), p); if (l.isNotEmpty()) App.main.post { if (!dead && port === back) sendFixes(l) } } } }; val pip = if (Opts.on("pip.btn") && !preview) JSONObject().put("out", T("작은 창", "Small window")).put("in", T("탭 위에 띄우기", "Over tabs")).put("w", resources.configuration.screenWidthDp) else null; reply { val h = Shield.hello(t, origin, main); if (pip == null) h else (if (h == null) JSONObject() else JSONObject(h)).put("pip", pip).toString() } }
            "cos" -> { val k = m.optJSONArray("k") ?: return; reply { Shield.classes(origin, k) } }
            "kept" -> if (main) { port = back; pins(true); tab.fixOff = false; kept(); fixed = listOf(NEVER); fixes() }
            "ed", "edr" -> if (main) Ui.edit?.takeIf { it.tab === t }?.told(m); "rd" -> if (main) answers.remove(m.optInt("id"))?.let { f -> App.main.post { f(m) } }; "mk" -> if (main && m.optInt("n") == 0) Ui.toast(T("달라진 글이 지금 페이지에는 보이지 않습니다", "The changed text is not visible on the page now"))
            "g" -> verdict = m.optInt("v").coerceIn(0, 2)
            "m" -> Media.heard(t, m, back)
            "pip" -> Floats.told(t, m); "pipb" -> if (!preview) { val id = m.optString("i").take(12); if (m.optString("k") == "in") Floats.inside(t, id) else Floats.outside(t, id) }
            "yt" -> Yt.take(t, origin, m.optString("d"), back)
            "an" -> if (main) answers.remove(m.optInt("id"))?.let { f -> App.main.post { f(m) } }; "pn" -> if (main) m.optJSONObject("o")?.let { Pins.told(t, it) }
            "d" -> t.dirty = m.optInt("v") == 1
        }
    }

    fun say(k: String, v: Any): Boolean { val p = port ?: return false; return !dead && runCatching { p.postMessage(JSONObject().put(k, v).toString()) }.isSuccess }
    private fun sendFixes(l: List<Fix>) { if (l == fixed) return; fixed = l; say("fx", org.json.JSONArray(l.map { it.json() })) }
    /** 고친 규칙이 달라졌거나 페이지가 안에서 옮겨 갔을 때. 규칙이 없고 보낸 적도 없으면 아무 일도 하지 않음 */
    fun fixes() { val l = if (tab.fixOff || !Opts.on("fix.on")) emptyList() else Fixes.forUrl(tab.url); if (l.isNotEmpty() || fixed.isNotEmpty()) sendFixes(l) }
    /** 도우미에게 묻기: here · grab · spot · pins. 답은 값 (없으면 null) */
    fun ask(k: String, a: org.json.JSONArray, ms: Long = 4000, done: (Any?) -> Unit) { val id = ++asked; answers[id] = { done(it?.opt("v")?.takeIf { x -> x != JSONObject.NULL }) }; if (!say("ask", JSONObject().put("id", id).put("k", k).put("a", a))) { answers.remove(id); done(null); return }; App.main.postDelayed({ answers.remove(id)?.invoke(null) }, ms) }
    private var pinned = false
    /** 이 페이지의 쪽지를 보임. 쪽지가 없고 보낸 적도 없으면 아무 일도 하지 않음 */
    fun pins(force: Boolean = false) { if (tab.hidden || preview || quiet != null) return; val l = Pins.notes(tab.url); if (l.isEmpty() && !pinned && !force) return; pinned = l.isNotEmpty(); val id = tab.pinShow?.takeIf { x -> l.any { it.id == x } }; if (id != null) tab.pinShow = null; say("pins", JSONObject().put("l", org.json.JSONArray(l.map { it.json() })).put("c", Pins.colors()).put("w", Pins.words()).put("show", id)) }
    /** 모아 둔 자리로 가기 */
    fun goSpot(s: JSONObject) = ask("spot", org.json.JSONArray(listOf(s, com.namulabs.theme.Clr.hex(NowThemes.lookNow(App.ctx).accent.toArgb()))), 12000) { r -> if (!dead && (r == "near" || r == "y" && s.optString("q").isNotEmpty())) Ui.toast(if (r == "near") T("그 글은 페이지에서 바뀌었습니다. 있던 자리를 보여 줍니다", "That text has changed. Showing where it was") else T("그 글을 페이지에서 찾지 못했습니다", "Could not find that text on the page")) }
    /** 페이지(또는 한 부분)의 글. 답이 없으면 null */
    fun read(sel: String, hint: String, n: Int = 260000, done: (JSONObject?) -> Unit) { val id = ++asked; answers[id] = done; if (!say("rd", JSONObject().put("id", id).put("sel", sel).put("hint", hint).put("n", n))) { answers.remove(id); done(null); return }; App.main.postDelayed({ answers.remove(id)?.invoke(null) }, 4000) }

    /** 남겨 둔 페이지가 다시 읽지 않고 돌아옴: 받는 중 표시 · 제목 · 막은 수를 그 페이지의 것으로 */
    private fun kept() { val t = tab; t.kept(); t.progress = 100; t.loadedAt = System.currentTimeMillis(); t.error = null; copyBackForwardList().currentItem?.let { i -> if (!i.title.isNullOrBlank() && i.title != i.url && !i.title.startsWith("http")) t.title = i.title }; if (t.icon == null) t.icon = Icons.get(t.host); Ui.finished(t); Browser.touchSession() }

    // ── 길게 누르기 ──
    private fun held(): Boolean {
        val r = hitTestResult; val x = lastX; val y = lastY; if (preview) return true
        when (r.type) {
            HitTestResult.SRC_ANCHOR_TYPE, HitTestResult.SRC_IMAGE_ANCHOR_TYPE -> { val img = if (r.type == HitTestResult.SRC_IMAGE_ANCHOR_TYPE) r.extra else null; val h = object : android.os.Handler(android.os.Looper.getMainLooper()) { override fun handleMessage(m: Message) { val u = m.data.getString("url") ?: r.extra ?: return; Ui.holdLink(tab, u, m.data.getString("title")?.trim().orEmpty(), img, x, y) } }; requestFocusNodeHref(h.obtainMessage()); return true }
            HitTestResult.IMAGE_TYPE -> { r.extra?.let { Ui.holdImage(tab, it, x, y) }; return true }
            HitTestResult.EDIT_TEXT_TYPE -> return false
        }
        // 글자 위면 글 고르기가 시작됨. 아무것도 고르지 않았으면 빈 곳 → 빠른 메뉴
        acted = false; @Suppress("DEPRECATION") val k = scale
        js("(()=>{const x=${x / k},y=${y / k},e=document.elementFromPoint(x,y);if(!e)return 1;if(/^(IFRAME|CANVAS|VIDEO|INPUT|TEXTAREA|SELECT|EMBED|OBJECT)$/.test(e.tagName)||e.isContentEditable)return 0;const r=document.caretRangeFromPoint(x,y);if(!r||r.startContainer.nodeType!==3)return 1;const n=document.createRange();n.selectNodeContents(r.startContainer);for(const b of n.getClientRects())if(x>=b.left-6&&x<=b.right+6&&y>=b.top-4&&y<=b.bottom+4)return 0;return 1})()") { if (it == "1" && !acted && !dead) Ui.holdEmpty(x, y) }
        return false
    }
    private var acted = false

    // ── 글 고르기: 시스템의 떠 있는 줄 대신 앱의 줄 ──
    override fun startActionMode(cb: ActionMode.Callback, type: Int): ActionMode? = own(cb)
    override fun startActionMode(cb: ActionMode.Callback): ActionMode? = own(cb)
    private fun own(cb: ActionMode.Callback): ActionMode? { acted = true; Ui.ring?.let { if (it.held) Ui.ring = null }; val m = PickMode(cb); if (!cb.onCreateActionMode(m, m.menu)) return null; m.invalidate(); return m }
    inner class PickMode(val cb: ActionMode.Callback) : ActionMode() {
        private val popup = android.widget.PopupMenu(pc, this@PageView); private var open = true
        override fun getMenu(): Menu = popup.menu; override fun getMenuInflater(): MenuInflater = popup.menuInflater
        override fun invalidate() { if (!open) return; cb.onPrepareActionMode(this, menu); invalidateContentRect() }
        override fun invalidateContentRect() { if (!open) return; val r = Rect(); (cb as? Callback2)?.onGetContentRect(this, this@PageView, r); Ui.pick = Picked(this@PageView, this, r, (0 until menu.size()).map { menu.getItem(it) }.filter { it.isVisible && it.isEnabled }) }
        override fun hide(d: Long) { if (d > 0 || d == DEFAULT_HIDE_DURATION.toLong()) Ui.pickHide(d) else invalidateContentRect() }
        override fun finish() { if (!open) return; open = false; Ui.pick = null; cb.onDestroyActionMode(this) }
        fun click(i: MenuItem) { cb.onActionItemClicked(this, i) }
        override fun setTitle(t: CharSequence?) {}; override fun setTitle(r: Int) {}; override fun setSubtitle(t: CharSequence?) {}; override fun setSubtitle(r: Int) {}; override fun setCustomView(v: View?) {}; override fun getTitle(): CharSequence = ""; override fun getSubtitle(): CharSequence = ""; override fun getCustomView(): View? = null
    }
    /** 소리를 이어서 내는 동안에는 페이지에게 화면이 꺼졌다고 알리지 않음 (알리면 많은 사이트가 스스로 멈춤) */
    override fun onWindowVisibilityChanged(v: Int) { super.onWindowVisibilityChanged(if (v != View.VISIBLE && Media.keeps(tab)) View.VISIBLE else v) }
    /** 맨 위에서 더 내리려 한 때: 페이지 안의 다른 스크롤이 먼저 받고 남은 것만 옴 */
    var over = 0f
    override fun overScrollBy(dx: Int, dy: Int, x: Int, y: Int, rx: Int, ry: Int, mx: Int, my: Int, touch: Boolean): Boolean { if (dy < 0 && y <= 0) over -= dy; return super.overScrollBy(dx, dy, x, y, rx, ry, mx, my, touch) }
    fun reallyHidden() { super.onWindowVisibilityChanged(View.GONE); onPause() }
    override fun onScrollChanged(l: Int, t: Int, ol: Int, ot: Int) { super.onScrollChanged(l, t, ol, ot); Ui.scrolled(this, t - ot) }

    /** 이 주소로 가도 되는지. true = 여기서 처리했음(가지 않음) */
    private fun steer(u: String, gesture: Boolean, redirect: Boolean): Boolean {
        if (u == "about:blank" || u.startsWith("about:srcdoc")) return false
        if (!Urls.isWeb(u)) { if (u.startsWith("javascript:") || u.startsWith("data:") || u.startsWith("blob:") || u.startsWith("file:") || u.startsWith("content:")) return !u.startsWith("blob:"); if (!preview) Outside.ask(tab, u, gesture); return true }
        if (Arrive.cuts(tab, gesture, redirect)) return true; if (redirect) tab.trip?.let { if (it.view === this) it.last = u }
        val h = Urls.host(u); val c = Shield.cfg(Psl.site(h)); if (!redirect && turns.own != u) { byUser = gesture; turns.stay() }; val skip = !redirect && !gesture && turns.own != u && turns.hasty && tab.trip == null && !firstUrl   // 스스로 넘어가는 페이지: 기록에 남지 않게 갈아 끼움
        val x = turns.next(u, gesture, redirect, c, h) ?.also { if (it.startsWith("https:") && u.startsWith("http:")) upgradeWatch(it) } ?: run { askPlain("https://" + u.substring(7), u); return true }
        if (firstUrl) { firstUrl = false; val parent = Browser.tab(tab.parent)
            if (parent != null && Opts.on("popup.block") && c.on && c.ads != "off" &&
                Sites.get(parent.site, "popup") != "allow" && Shield.popup(x, parent.pageHost)) { val t = tab; post { Browser.close(t, undo = false); Ui.toast(T("광고 창을 막았습니다", "Blocked an ad window")) }; return true } }
        tab.held(x)?.let { tab.riskPage(x, it); return true }; if (x != u || skip || flips(h)) { Ends.going(tab, x); Ends.step("turn" + (if (flips(h)) " name" else "") + if (skip) " skip" else ""); val g = byUser; later { turn(x, g) }; return true }; if (tab.trip == null) Ends.going(tab, x); apply(h); tab.going = x; tab.pageHost = h; tab.cfg = c; Shield.prime(this, x); return false
    }

    inner class Client : WebViewClient() {
        override fun shouldOverrideUrlLoading(v: WebView, r: WebResourceRequest): Boolean { if (!r.isForMainFrame) { val u = r.url.toString(); if (!Urls.isWeb(u) && !u.startsWith("about:") && !u.startsWith("blob:") && !u.startsWith("data:")) { if (r.hasGesture()) Outside.ask(tab, u, true); return true }; return false }; Ends.step("ask" + (if (r.hasGesture()) " tap" else "") + if (r.isRedirect) " redirect" else ""); asking = true; return runCatching { steer(r.url.toString(), r.hasGesture(), r.isRedirect) }.also { asking = false }.getOrElse { Log.w("steer ${it.javaClass.simpleName}: ${Ends.clean(it.message.orEmpty())}"); false } }
        override fun shouldInterceptRequest(v: WebView, r: WebResourceRequest): WebResourceResponse? = runCatching { look(r) }.getOrElse { Log.w("req ${it.javaClass.simpleName}: ${Ends.clean(it.message.orEmpty())}"); null }
        private fun look(r: WebResourceRequest): WebResourceResponse? { Ui.probe?.invoke("req " + r.url); if (r.isForMainFrame) { Ends.step("request"); tab.going = r.url.toString(); if (sentTo.isNotEmpty() && Arrive.same(tab.going, sentTo)) sent = true; tab.trip?.let { if (it.view === this@PageView && (it.sent || Arrive.same(r.url.toString(), it.url))) it.sent = true } }; tab.held(r.url.toString())?.let { b -> if (r.isForMainFrame) App.main.post { if (!dead && !Arrive.late(tab, r.url.toString())) { stopLoading(); tab.riskPage(r.url.toString(), b) } }; return Shield.no() }; return runCatching { Shield.request(tab, r) }.getOrElse { Log.w("req $it"); null } }
        override fun onPageStarted(v: WebView, u: String, icon: Bitmap?) {
            Ui.probe?.invoke("start"); if (dead) return; val t = tab; Ends.step("start"); if (t === Browser.cur && u != "about:blank") Ends.there(); Arrive.started(t, this@PageView, u); turns.landed(); val h = Urls.host(u); val other = h != t.host; if (h != t.pageHost && Urls.isWeb(u)) { t.pageHost = h; t.cfg = Shield.cfg(Psl.site(h)); apply(h) }
            status = failed?.takeIf { it.first == u }?.second ?: 0; failed = null; setBackgroundColor(-1)          // 바탕색을 정하지 않은 페이지는 흰 바탕이 약속. 어두운 바탕은 첫 페이지가 오기 전에만
            risk(u); t.fresh(); t.halted = false; t.aim = ""; t.url = if (u == "about:blank") t.url else u; t.error = t.error?.takeIf { (it.kind == "blocked" || it.kind == "http" || it.kind == "ssl" && it.go != null) && it.url == u }; t.sound = false; t.media.clear(); t.newDoc = true; Floats.fresh(t); t.dirty = false; t.reader = false; t.icon = if (other) null else icon; t.progress = maxOf(10, v.progress); t.console.clear(); Ui.pick = null; Ui.pageStarted(t)
        }
        override fun doUpdateVisitedHistory(v: WebView, u: String, reload: Boolean) { Ui.probe?.invoke("hist"); if (dead) return; Ends.step(if (tab.newDoc) "commit" else "moved"); val t = tab; fallen?.let { f -> fallen = null; App.main.postDelayed(f, 60) }; if (u != "about:blank") t.url = u; turns.moved(!t.newDoc); t.canBack = canBack(); t.canForward = v.canGoForward(); t.stepped(copyBackForwardList().currentIndex); Ui.moved(t, this@PageView); if (!t.hidden && !preview && t.error == null) { val s = v.title?.takeIf { it != u }.orEmpty(); if (!reload) Hist.add(u, s, t.typed); t.walked(this@PageView, u, s, reload) }; if (!preview && !t.newDoc) { fixes(); pins() }; t.typed = false; t.newDoc = false; Browser.touchSession() }
        override fun onPageCommitVisible(v: WebView, u: String) { Ui.probe?.invoke("seen"); Ui.drawn(tab) }
        override fun onPageFinished(v: WebView, u: String) { Ui.probe?.invoke("done"); if (dead) return; val t = tab; Ends.step("done"); t.settle(this@PageView); t.progress = 100; t.loadedAt = System.currentTimeMillis(); if (!t.hidden && !preview) { Hist.title(u, v.title.orEmpty()); Trail.title(t, u, v.title.orEmpty()); if (Follows.any || t.marks != null) Watch.visit(t); if (Opts.on("path.words") && Trail.on) App.main.postDelayed({ if (!dead && t.url == u) read("", "", 40000) { r -> r?.optString("text")?.let { x -> Trail.words(u, x) } } }, 2000) }; if (Sites.get(t.site, "reader") == "on" && !t.reader) Reader.toggle(t); Ui.finished(t); t.goal?.let { g -> t.goal = null; goSpot(g) }; if (!preview && quiet == null) Refuse.check(t, this@PageView, if (status == 0) 200 else status); if (quiet == null) { t.saveState(); Shield.ahead(this@PageView) } }
        override fun onReceivedError(v: WebView, r: WebResourceRequest, e: WebResourceError) {
            if (!r.isForMainFrame || dead) return; val t = tab; val u = r.url.toString(); if (Arrive.late(t, u)) return
            if (t.error?.kind == "blocked") return
            if (u == turns.fell || fallBack(u)) return
            t.held(u)?.let { if (t.error?.kind == "ssl") return }; if (e.errorCode == ERROR_FAILED_SSL_HANDSHAKE) { if (t.error?.kind == "ssl") return; Risks.seen[Risks.keyOf(u)]?.let { if (t.judge(it.key, it.print, it.kind) == "ok") { t.riskPage(u, it); return } } }
            val k = when (e.errorCode) { ERROR_HOST_LOOKUP -> if (Net.online()) "dns" else "offline"; ERROR_FAILED_SSL_HANDSHAKE -> "ssl"; ERROR_UNSUPPORTED_SCHEME -> return; else -> if (Net.online() || Urls.isLocal(Urls.host(u))) "net" else "offline" }
            if (e.description?.contains("ERR_ABORTED") == true || e.description?.contains("ERR_CACHE_MISS") == true && false) return
            t.progress = 100; t.url = u; t.error = PageError(k, u, e.description?.toString().orEmpty()); Ui.drawn(t)
        }
        override fun onReceivedHttpError(v: WebView, r: WebResourceRequest, e: WebResourceResponse) { if (r.isForMainFrame) { status = e.statusCode; failed = r.url.toString() to e.statusCode } }      // onPageStarted 보다 먼저 옴
        // 언제나 막는 것이 기본. 사용자가 허용한 바로 그 주소 · 그 인증서 · 그 문제일 때만 엶 (페이지 안의 틀 · 그림이 다른 주소면 그 주소로 따로 봄)
        override fun onReceivedSslError(v: WebView, h: SslErrorHandler, e: SslError) {
            val u = e.url; val t = tab; val key = Risks.keyOf(u); val c = Risks.x509(e.certificate); val top = key.isNotEmpty() && key == Risks.keyOf(t.going.ifEmpty { v.url.orEmpty() })
            if (c == null || key.isEmpty()) { h.cancel(); if (top) { t.progress = 100; t.url = u; t.unsafe = null; t.error = PageError("ssl", u, Risks.say("other")) }; return }
            val b = Risks.Companion.Bad(key, Risks.printOf(c), Risks.kindOf(e.primaryError, c, Urls.host(u), System.currentTimeMillis()), Risks.seen[key]?.open ?: 0)
            Risks.seen[key] = b; if (t.judge(key, b.print, b.kind) == "ok") { b.open = System.currentTimeMillis(); h.proceed(); post { if (!dead) clearSslPreferences() }; return }     // 엔진이 허락을 기억하지 않게 하고 매번 여기서 판단함
            h.cancel(); if (top && !fallBack(u)) t.riskPage(u, b)
        }
        /** 새 문서가 자리 잡을 때: 허용으로 열린 것인지. 같은 연결을 다시 쓰면 엔진이 알려 주지 않으므로 보이는 인증서로도 견줌 */
        private fun risk(u: String) { val t = tab; val key = Risks.keyOf(u); if (u != "about:blank") t.left(u); var r: Risk? = null
            if (key.startsWith("http:")) { if (t.judge(key, "", "http") == "ok") r = t.riskOf(key) } else Risks.seen[key]?.let { b -> val now = Risks.x509(certificate)?.let(Risks::printOf); if (now != null && now != b.print) Risks.seen.remove(key) else if (t.judge(key, b.print, b.kind) == "ok") { b.open = System.currentTimeMillis(); r = t.riskOf(key) } }
            if (t.unsafe != r) { t.unsafe = r; apply(Urls.host(u)) } }
        override fun onReceivedHttpAuthRequest(v: WebView, h: HttpAuthHandler, host: String, realm: String) { if (preview) { h.cancel(); return }; Ui.ask(Ask.Auth(tab, host, realm) { n, p -> if (n == null) h.cancel() else h.proceed(n, p.orEmpty()) }) }
        override fun onReceivedClientCertRequest(v: WebView, r: ClientCertRequest) { val a = Browser.act; if (a == null || preview) { r.ignore(); return }; runCatching { android.security.KeyChain.choosePrivateKeyAlias(a, { al -> if (al == null) r.ignore() else App.pool.execute { runCatching { val k = android.security.KeyChain.getPrivateKey(a, al); val c = android.security.KeyChain.getCertificateChain(a, al); r.proceed(k, c) }.onFailure { r.ignore() } } }, r.keyTypes, r.principals, r.host, r.port, null) }.onFailure { r.ignore() } }
        override fun onFormResubmission(v: WebView, no: Message, yes: Message) { Ui.stage?.hopStop(tab); Ui.ask(Ask.Yes(tab, T("쓴 내용을 다시 보낼까요?", "Send the form again?"), T("이 페이지는 보낸 내용으로 만들어진 것이라 새로 고치려면 다시 보내야 합니다.", "This page was made from a form you sent."), T("다시 보내기", "Send again")) { if (it) yes.sendToTarget() else no.sendToTarget() }) }
        override fun onSafeBrowsingHit(v: WebView, r: WebResourceRequest, type: Int, cb: SafeBrowsingResponse) {
            if (!r.isForMainFrame) { cb.backToSafety(false); return }; val t = tab
            val why = when (type) { WebViewClient.SAFE_BROWSING_THREAT_MALWARE -> T("악성 코드를 퍼뜨리는 것으로 알려진 곳입니다.", "Known to spread malware."); WebViewClient.SAFE_BROWSING_THREAT_PHISHING -> T("비밀번호나 돈을 노리는 가짜 사이트로 알려진 곳입니다.", "Known as a fake site that steals passwords or money."); WebViewClient.SAFE_BROWSING_THREAT_UNWANTED_SOFTWARE -> T("원하지 않는 프로그램을 깔게 하는 곳입니다.", "Known to push unwanted software."); else -> T("위험한 곳으로 알려져 있습니다.", "Known to be harmful.") }
            val was = v.url.orEmpty(); t.url = r.url.toString(); t.progress = 100; var done = false; t.error = PageError("danger", r.url.toString(), why, go = { if (!done) { done = true; t.error = null; cb.proceed(false) } }, back = { if (!done) { done = true; t.error = null; t.url = was; cb.backToSafety(false); if (!canGoBack()) Browser.close(t) } })
        }
        override fun onRenderProcessGone(v: WebView, d: RenderProcessGoneDetail): Boolean { Log.w("renderer gone crash=${d.didCrash()}"); Ends.step(if (d.didCrash()) "page died" else "page ended"); val t = tab; quiet?.let { q -> dead = true; t.web = null; destroy(); q(); return true }; if (preview) { Ui.closePreview(); return true }; if (dead) return true; t.saveState(); dead = true; t.web = null; t.sound = false; (parent as? android.view.ViewGroup)?.removeView(this@PageView); destroy(); Browser.gone(t, d.didCrash()); return true }
    }

    inner class Chrome : WebChromeClient() {
        override fun onProgressChanged(v: WebView, p: Int) { if (!dead) tab.progress = if (p >= 100 || tab.halted || tab.error?.kind == "ssl" || tab.error?.kind == "http") 100 else maxOf(p, 5) }
        override fun onReceivedTitle(v: WebView, s: String?) { if (dead) return; tab.title = if (s == null || s == v.url || s.startsWith("http") && s.length > 60) "" else s; if (!tab.hidden && !preview) { Hist.title(v.url.orEmpty(), tab.title); Trail.title(tab, v.url.orEmpty(), tab.title) }; Browser.touchSession() }
        private var iconOf: Bitmap? = null; private var iconSite = ""
        // 그림이 없는 사이트로 가면 엔진이 앞 사이트의 그림을 다시 알려 옴
        override fun onReceivedIcon(v: WebView, b: Bitmap?) { val o = iconOf; if (b != null) { if (o != null && iconSite != tab.site && b.sameAs(o)) return; iconOf = b; iconSite = tab.site }; if (!dead) { tab.icon = b; if (b != null && !tab.hidden) Icons.put(tab.host, b) } }
        // 새 창: 사용자가 누른 것만
        override fun onCreateWindow(v: WebView, dialog: Boolean, gesture: Boolean, m: Message): Boolean {
            if (preview) return false; val p = Sites.get(tab.site, "popup"); if (p == "block" || (p != "allow" && !gesture && Opts.on("popup.block"))) { val s = tab.site; Ui.toast(T("새 창을 막았습니다", "Blocked a new window"), T("이 사이트는 허용", "Allow here")) { Sites.set(s, "popup", "allow", !tab.hidden) }; return false }
            val t = Browser.child(tab); val w = Browser.makeWeb(t); w.firstUrl = true; (m.obj as WebViewTransport).webView = w; m.sendToTarget(); App.main.post { if (t in Browser.tabs) Browser.select(t) }; return true
        }
        override fun onCloseWindow(v: WebView) { val t = tab; if (t.parent != null) App.main.post { if (t.web === v) Browser.close(t, undo = false) } }
        override fun onJsAlert(v: WebView, u: String, m: String?, r: JsResult) = dlg(u, m, r, null)
        override fun onJsConfirm(v: WebView, u: String, m: String?, r: JsResult) = dlg(u, m, r, null, true)
        override fun onJsPrompt(v: WebView, u: String, m: String?, d: String?, r: JsPromptResult) = dlg(u, m, r, d ?: "", true)
        override fun onJsBeforeUnload(v: WebView, u: String, m: String?, r: JsResult): Boolean { Ui.stage?.hopStop(tab); Ui.ask(Ask.Yes(tab, T("이 페이지를 떠날까요?", "Leave this page?"), T("쓰던 내용이 사라질 수 있습니다.", "What you typed may be lost."), T("떠나기", "Leave")) { if (it) r.confirm() else r.cancel() }); return true }
        private var many = 0; private var lastT = 0L
        private fun dlg(u: String, m: String?, r: JsResult, input: String?, two: Boolean = false): Boolean {
            if (preview || tab != Browser.cur && tab != Browser.split) { r.cancel(); return true }; val now = System.currentTimeMillis(); many = if (now - lastT < 1500) many + 1 else 0; if (Ui.inputOpen || tab.trip != null || many < 0 || Ui.muteDialogs.contains(tab.id + tab.pageHost)) { r.cancel(); return true }
            Ui.ask(Ask.Js(tab, Urls.host(u).ifEmpty { tab.host }, m.orEmpty().take(5000), input, two, many > 0) { ok, x -> lastT = System.currentTimeMillis(); if (!ok) r.cancel() else if (r is JsPromptResult) r.confirm(x) else r.confirm() }); return true
        }
        override fun onPermissionRequest(r: PermissionRequest) { if (preview) r.deny() else Perms.web(tab, r) }
        override fun onPermissionRequestCanceled(r: PermissionRequest) { Ui.asks.removeAll { it is Ask.Perm && it.req === r } }
        override fun onGeolocationPermissionsShowPrompt(o: String, cb: GeolocationPermissions.Callback) { if (preview) cb.invoke(o, false, false) else Perms.geo(tab, o, cb) }
        override fun onShowFileChooser(v: WebView, cb: ValueCallback<Array<Uri>>, p: FileChooserParams): Boolean { Ui.ask(Ask.File(tab, p.acceptTypes.filter { it.isNotBlank() }, p.mode == FileChooserParams.MODE_OPEN_MULTIPLE, p.isCaptureEnabled) { cb.onReceiveValue(it) }); return true }
        override fun onShowCustomView(v: View, cb: CustomViewCallback) { Ui.fullHost?.let { h -> h.removeAllViews(); (v.parent as? android.view.ViewGroup)?.removeView(v); h.addView(v, android.widget.FrameLayout.LayoutParams(-1, -1)) }; Ui.full = Full(tab, v, cb) }
        override fun onHideCustomView() { Ui.fullHost?.removeAllViews(); Ui.full = null }
        override fun onConsoleMessage(m: ConsoleMessage): Boolean { val c = tab.console; synchronized(c) { c.addLast(Triple(m.messageLevel().ordinal, m.message().take(4000), m.sourceId().substringAfterLast('/').take(80) + ":" + m.lineNumber())); if (c.size > 300) c.removeFirst() }; return true }
        override fun getDefaultVideoPoster(): Bitmap = Bitmap.createBitmap(1, 1, Bitmap.Config.ARGB_8888)
    }
}

private val NEVER = Fix("x", 0, false, "", "", "", "", "")

/** 브라우저 이름표 (User-Agent): 앱 안에 끼운 화면이라는 표시를 뺀, 이 엔진의 진짜 버전 */
object Agent {
    private val raw by lazy { WebSettings.getDefaultUserAgent(App.ctx) }; private val ver by lazy { Regex("Chrome/([\\d.]+)").find(raw)?.groupValues?.get(1) ?: "120.0.0.0" }; private val major get() = ver.substringBefore('.')
    val mobile by lazy { "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/$major.0.0.0 " + (if (App.ctx.resources.configuration.smallestScreenWidthDp < 600) "Mobile " else "") + "Safari/537.36" }
    val desktop get() = "Mozilla/5.0 (X11; Linux x86_64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/$major.0.0.0 Safari/537.36"
    fun meta(desk: Boolean): UserAgentMetadata { fun b(n: String, m: String, f: String) = UserAgentMetadata.BrandVersion.Builder().setBrand(n).setMajorVersion(m).setFullVersion(f).build()
        return UserAgentMetadata.Builder().setBrandVersionList(listOf(b("Chromium", major, ver), b("Not.A/Brand", "24", "24.0.0.0"))).setFullVersion(ver).setPlatform(if (desk) "Linux" else "Android").setPlatformVersion(if (desk) "" else android.os.Build.VERSION.RELEASE.let { v -> (v.split(".") + listOf("0", "0")).take(3).joinToString(".") { it.filter(Char::isDigit).ifEmpty { "0" } } }).setModel("").setArchitecture("").setMobile(!desk && App.ctx.resources.configuration.smallestScreenWidthDp < 600).build() }
}

/** 나뉜 저장 공간: 보통 · 개인 · 임시 · 컨테이너. 낡은 WebView 에서는 보통 것뿐 */
object Profiles {
    val ok by lazy { WebViewFeature.isFeatureSupported(WebViewFeature.MULTI_PROFILE) }; var priv = "private-" + System.currentTimeMillis().toString(36); private set; private val used = HashSet<String>()
    fun cookies(p: String): CookieManager? = if (p.isEmpty() || !ok) CookieManager.getInstance() else runCatching { used.add(p); ProfileStore.getInstance().getOrCreateProfile(p).cookieManager }.getOrNull()
    /** 켤 때: 지난번에 남은 개인 · 임시 저장 공간을 지움 */
    fun sweep() { if (!ok) return; runCatching { val s = ProfileStore.getInstance(); for (n in s.allProfileNames) if ((n.startsWith("private-") || n.startsWith("temp-")) && n != priv && n !in used) runCatching { s.deleteProfile(n) } }.onFailure { Log.w("profiles $it") } }
    /** 다 쓴 저장 공간 비우기. 완전히 지우는 것은 다음에 켤 때 (엔진이 쥐고 있는 동안은 지울 수 없음) */
    fun wipe(p: String) { if (!ok || p.isEmpty()) return; if (p == priv) { priv = "private-" + System.currentTimeMillis().toString(36); Sites.dropTemp() }; runCatching { val x = ProfileStore.getInstance().getProfile(p) ?: return; x.cookieManager.removeAllCookies(null); x.geolocationPermissions.clearAll(); if (WebViewFeature.isFeatureSupported(WebViewFeature.DELETE_BROWSING_DATA)) WebStorageCompat.deleteBrowsingData(x.webStorage) {} else x.webStorage.deleteAllData(); used.remove(p); runCatching { ProfileStore.getInstance().deleteProfile(p) } } }
    fun service(p: String) { runCatching { val c = object : ServiceWorkerClient() { override fun shouldInterceptRequest(r: WebResourceRequest): WebResourceResponse? { val o = Urls.host(r.requestHeaders["Referer"] ?: r.requestHeaders["Origin"]); val t = Browser.byHost(o) ?: return null; return runCatching { Shield.request(t, r) }.getOrNull() } }
        val s = if (p.isEmpty() || !ok) ServiceWorkerController.getInstance() else ProfileStore.getInstance().getOrCreateProfile(p).serviceWorkerController; s.setServiceWorkerClient(c); s.serviceWorkerWebSettings.allowFileAccess = false; s.serviceWorkerWebSettings.allowContentAccess = false } }
}

object Net { fun online(): Boolean = runCatching { val c = App.ctx.getSystemService(android.net.ConnectivityManager::class.java); c.getNetworkCapabilities(c.activeNetwork)?.hasCapability(android.net.NetworkCapabilities.NET_CAPABILITY_INTERNET) == true }.getOrDefault(true)
    fun metered(): Boolean = runCatching { App.ctx.getSystemService(android.net.ConnectivityManager::class.java).isActiveNetworkMetered }.getOrDefault(false) }

/** 사이트 그림: 도메인마다 하나 */
object Icons {
    private val m = HashMap<String, Bitmap?>()
    fun put(h: String, b: Bitmap) { if (h.isEmpty()) return; val old = m[h]; if (old != null && old.width >= b.width) return; m[h] = b; App.bg.execute { runCatching { val o = java.io.ByteArrayOutputStream(); b.compress(Bitmap.CompressFormat.PNG, 100, o); App.write(App.file("icons/$h"), o.toByteArray()) } } }
    fun get(h: String): Bitmap? = if (m.containsKey(h)) m[h] else runCatching { android.graphics.BitmapFactory.decodeFile(App.file("icons/$h").path) }.getOrNull().also { m[h] = it }
}

/** 웹이 아닌 주소: 다른 앱으로 넘기기 전에 묻기 */
object Outside {
    private var last = 0L; /** 누르지 않았는데 앱을 열려고 해 이미 한 번 물어본 사이트 (켜 둔 동안) */ private val once = HashSet<String>()
    fun ask(t: Tab, u: String, gesture: Boolean) {
        val site = t.site; val rule = Sites.get(site, "apps"); if (rule == "block" || (!gesture && System.currentTimeMillis() - last < 3000)) return; last = System.currentTimeMillis(); val a = Browser.act ?: return
        val i = runCatching { if (u.startsWith("intent:")) Intent.parseUri(u, Intent.URI_INTENT_SCHEME) else Intent(Intent.ACTION_VIEW, Uri.parse(u)) }.getOrNull() ?: return
        val back = i.getStringExtra("browser_fallback_url")?.takeIf { Urls.isWeb(it) }; val sch = i.data?.scheme?.lowercase(); if (sch in setOf("file", "content", "javascript", "data")) return
        // 페이지가 앱의 속을 가리키거나 권한을 넘기지 못하게
        i.addCategory(Intent.CATEGORY_BROWSABLE); i.component = null; i.selector = null; i.clipData = null; i.flags = Intent.FLAG_ACTIVITY_NEW_TASK; i.removeExtra("browser_fallback_url")
        val pm = a.packageManager; val r = runCatching { pm.resolveActivity(i, 0) }.getOrNull(); val name = r?.loadLabel(pm)?.toString()?.takeIf { r.activityInfo.packageName != "android" }
        val pk = i.`package`; if (r?.activityInfo?.packageName == a.packageName) return
        val go = { runCatching { a.startActivity(i) }.onFailure { if (back != null) t.load(back) else if (pk != null && Regex("[\\w.]+").matches(pk)) runCatching { a.startActivity(Intent(Intent.ACTION_VIEW, Uri.parse("market://details?id=$pk")).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK)) }.onFailure { Ui.toast(T("열 수 있는 앱이 없습니다", "No app can open this")) } else Ui.toast(T("열 수 있는 앱이 없습니다", "No app can open this")) } }
        if (rule == "allow" && gesture) { go(); return }; if (!gesture && back == null && !once.add(site)) return
        Ui.ask(Ask.App(t, name, u.take(300), back) { ok, always -> if (always) Sites.set(site, "apps", if (ok) "allow" else "block", !t.hidden); if (ok) go() else if (back != null) t.load(back) })
    }
}
