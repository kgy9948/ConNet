// 차단: 요청마다 막을지 정하기 · 막은 자리에 해 없는 답 주기 · 숨기기 규칙과 스크립틀릿을 페이지보다 먼저 넣기
package com.namulabs.connet

import android.webkit.WebResourceRequest
import android.webkit.WebResourceResponse
import android.webkit.WebView
import androidx.webkit.*
import com.namulabs.connet.filter.*
import org.json.JSONArray
import org.json.JSONObject
import java.io.ByteArrayInputStream
import java.util.concurrent.atomic.AtomicLong

/** 기록 창의 한 줄 */
class Row(val time: Long, val url: String, val type: Int, val act: String, val engine: Engine?, val rule: Int, val method: String)

/** 지금 페이지에 쓰는 값 (배경 줄에서도 읽음) */
class SiteCfg(val site: String, val on: Boolean, val ads: String, val hide: Boolean, val js: Boolean, val https: String, val fp: String, val calm: Boolean = false)

object Shield {
    val total = AtomicLong(); var today = 0L
    private val req = object : ThreadLocal<Req>() { override fun initialValue() = Req() }
    fun cfg(site: String) = SiteCfg(site, Sites.eff(site, "shield", "shield.on") == "on", Sites.eff(site, "ads", "shield.ads"), Sites.eff(site, "cosmetic", "shield.cosmetic") == "on", Sites.eff(site, "js", "js.on") == "on", Sites.eff(site, "https", "https"), Sites.get(site, "fp") ?: if (Refuse.calm(site) || site in Sites.twins) "off" else Opts.str("fp"), Refuse.calm(site))

    // ── 요청 ──
    private val NONE = ByteArray(0)
    /** 시험할 때만: 정해 둔 답 */ @Volatile var fake: ((String) -> WebResourceResponse?)? = null
    /** 요청 종류 짐작: Accept · 확장자. WebView 가 알려 주지 않는 것은 가능한 종류를 모두 켬 */
    fun typeOf(url: String, accept: String?, main: Boolean, fetchDest: String?): Int {
        if (main) return RType.DOC
        when (fetchDest) { "script", "worker", "sharedworker", "serviceworker" -> return RType.SCRIPT; "style" -> return RType.STYLE; "image" -> return RType.IMAGE; "font" -> return RType.FONT; "video", "audio", "track" -> return RType.MEDIA; "iframe", "frame", "document" -> return RType.FRAME; "object", "embed" -> return RType.OBJECT; "empty" -> return RType.XHR or RType.PING }
        val a = accept ?: ""
        if (a.startsWith("text/css")) return RType.STYLE; if (a.startsWith("image/")) return RType.IMAGE; if (a.startsWith("text/html")) return RType.FRAME
        var e = url.length; for (i in url.indices) if (url[i] == '?' || url[i] == '#') { e = i; break }
        val dot = url.lastIndexOf('.', e - 1); val sl = url.lastIndexOf('/', e - 1)
        if (dot > sl && e - dot in 2..6) when (url.substring(dot + 1, e).lowercase()) { "js", "mjs" -> return RType.SCRIPT; "css" -> return RType.STYLE; "woff", "woff2", "ttf", "otf" -> return RType.FONT; "mp4", "webm", "m3u8", "ts", "mp3", "m4a", "ogg", "m4s", "mpd" -> return RType.MEDIA or RType.XHR; "png", "jpg", "jpeg", "gif", "webp", "avif", "svg", "ico" -> return RType.IMAGE; "json", "xml" -> return RType.XHR }
        return if (a.isEmpty() || a == "*/*") RType.SCRIPT or RType.XHR or RType.PING or RType.OTHER else RType.XHR or RType.OTHER
    }
    /** 허용하지 않은 위험한 연결: 빈 답 */
    fun no(): WebResourceResponse = WebResourceResponse("text/plain", "utf-8", 403, "Forbidden", emptyMap(), java.io.ByteArrayInputStream(NONE))
    private fun refuse(type: Int): WebResourceResponse = when {
        type and RType.FRAME != 0 -> resp("text/html", "<!DOCTYPE html><html><body></body></html>".toByteArray())
        else -> WebResourceResponse("text/plain", "utf-8", null)          // 내용 없는 답 = 진짜 실패로 보임 (net::ERR_FAILED)
    }
    private fun resp(mime: String, b: ByteArray) = WebResourceResponse(mime, "utf-8", 200, "OK", mapOf("Access-Control-Allow-Origin" to "*", "Cache-Control" to "no-store"), ByteArrayInputStream(b))

    /** shouldInterceptRequest 에서 (여러 배경 줄). null = 그대로 보냄 */
    fun request(t: Tab, r: WebResourceRequest): WebResourceResponse? {
        if (r.isForMainFrame) t.begin()
        fake?.let { f -> f(r.url.toString())?.let { return it } }
        val t0 = android.os.Debug.threadCpuTimeNanos(); val url = r.url.toString(); if (!url.startsWith("http")) return null
        val main = r.isForMainFrame; if (main) { val h = Urls.host(url); if (h != t.pageHost) { t.pageHost = h; t.cfg = cfg(Psl.site(h)) } }
        if (Urls.host(url) == Yt.HOST) return if (main) Yt.page(url) else refuse(RType.IMAGE)
        val c = t.cfg; val log = Fast.log; val hd = r.requestHeaders
        val type = typeOf(url, hd["Accept"], main, hd["Sec-Fetch-Dest"]); val eng = Lists.current; val mine = Lists.mine
        var act = "pass"; var rule = -1; var by: Engine? = null; var out: WebResourceResponse? = null
        Rules.find(url)?.let { x -> if (x == "block") { t.hit(Urls.host(url)); if (log) t.log(Row(System.currentTimeMillis(), url, type, "block", null, -1, r.method)); return refuse(type) } }
        if (Fast.noImg && type == RType.IMAGE && !main) { if (log) t.log(Row(System.currentTimeMillis(), url, type, "img", null, -1, r.method)); return resp("image/gif", GIF) }
        if (c.on && c.ads != "off" && (eng != null || mine != null) && !t.trusted && Yt.lists(t.pageHost, t.profile) && !Yt.freed(t.going.ifEmpty { t.url })) {
            val q = req.get()!!; val ref = hd["Referer"]; val from = if (main) "" else ref?.let { Urls.host(it) }?.ifEmpty { null } ?: t.pageHost
            if (q.set(url, from, type) && !(!main && Calm.guard(url, q.hostName, Psl.site(q.hostName) == Psl.site(t.pageHost), c.calm)) && !(!main && Yt.vital(q.hostName, url))) {
                var h: Hit? = null
                if (mine != null) { val x = mine.check(q); if (x.block || x.allow >= 0) { h = x; by = mine } }
                if (h == null && eng != null && (main || c.ads == "strict" || q.third || Yt.isYt(t.pageHost))) { h = eng.check(q); by = eng }
                if (h != null && h.block) {
                    if (main) { if (t.passHost != q.hostName) { t.blockedPage(url, Lists.ruleText(by, h.rule)); out = resp("text/html", "<!DOCTYPE html><title></title>".toByteArray()); act = "block"; rule = h.rule } }
                    else { out = h.redirect?.let { Neutral.of(it) } ?: refuse(type); act = if (h.redirect != null) "neutral" else "block"; rule = h.rule }
                } else if (h != null && h.allow >= 0) { act = "allow"; rule = h.allow }
                else if (c.ads == "strict" && type and RType.FRAME != 0 && q.third) { out = refuse(type); act = "frame" }
                if (out != null) { t.hit(q.hostName); total.incrementAndGet(); Stat.block() }
            }
        }
        if (log) t.log(Row(System.currentTimeMillis(), url, type, act, by, rule, r.method))
        val dt = android.os.Debug.threadCpuTimeNanos() - t0; Stat.time(dt); return out
    }
    /** 새 창으로 열려는 주소를 막을지 */
    fun popup(url: String, from: String): Boolean { if (from.isEmpty()) return false; val source = cfg(Psl.site(from)); if (!source.on || source.ads == "off") return false; val e = Lists.current ?: return false; val q = Req(); return q.set(url, from, RType.POPUP) && e.check(q).block }
    /** 갈 주소에서 추적용 꼬리표 떼기 */
    fun clean(url: String): String {
        if (!Opts.on("clean.url") || '?' !in url) return url; var p: List<String>? = null
        val target = cfg(Psl.site(Urls.host(url)))
        if (target.on && target.ads != "off") Lists.current?.let { e -> val q = Req(); if (q.set(url, Urls.host(url), RType.DOC)) p = e.params(q) }
        val rx = p?.filter { it.length > 2 && it[0] == '/' && it.last() == '/' }?.mapNotNull { runCatching { Regex(it.substring(1, it.length - 1)) }.getOrNull() }; val names = p?.toHashSet()
        return Urls.clean(url) { k -> names != null && (k in names || rx!!.any { it.containsMatchIn(k) }) }
    }

    // ── 페이지 안 ──
    private val canWorld by lazy { WebViewFeature.isFeatureSupported(WebViewFeature.JS_INJECTION_IN_FRAME_AND_WORLD) }; val worlds get() = canWorld && !Opts.on("engine.plain")
    val start by lazy { WebViewFeature.isFeatureSupported(WebViewFeature.DOCUMENT_START_SCRIPT) }; val listen by lazy { WebViewFeature.isFeatureSupported(WebViewFeature.WEB_MESSAGE_LISTENER) }
    private val ANY = setOf("*"); private val MD = "m" + java.util.UUID.randomUUID().toString().replace("-", "").take(12); private val seed = java.util.UUID.randomUUID().toString()

    /** 새로 만든 페이지 틀에 도우미를 붙임 */
    @Suppress("RequiresFeature")
    fun attach(v: PageView) {
        if (!listen) return; val name = if (worlds) "cnPort" else "_" + seed.replace("-", "").take(14)
        val on = WebViewCompat.WebMessageListener { _, m, origin, main, back -> v.message(m.data ?: return@WebMessageListener, origin.toString(), main, back) }
        val code = App.asset("js/content.js").replace("/*NAME*/", name).replace("/*YT*/", Yt.ev).replace("/*MD*/", MD).replace("/*TOK*/", "p$MD").replace("/*FIX*/", App.asset("js/fix.js")).let { listOf("HERE", "GRAB", "SPOT", "PINS", "CTX", "FIND", "SEL").fold(it) { s, k -> s.replace("/*$k*/null", App.asset("js/${k.lowercase()}.js").trim()) } }.replace("/*TEXT*/null", App.asset("js/text.js").trim()).replace("/*MARK*/null", App.asset("js/mark.js").trim())
        if (worlds) { val w = WebViewCompat.getExecutionWorld(v, "cn"); WebViewCompat.addWebMessageListener(v, name, ANY, w, on); WebViewCompat.addJavaScriptOnEvent(v, code, WebViewCompat.INJECTION_EVENT_DOCUMENT_START, ANY, w) }
        else { WebViewCompat.addWebMessageListener(v, name, ANY, on); if (start) WebViewCompat.addDocumentStartJavaScript(v, code, ANY) }
        early(v); Yt.attach(v)
    }
    /** 모든 페이지에서 먼저 도는 것: 지문 흐리기 · 사용자 스크립트. 설정이 바뀌면 다시 */
    @Suppress("RequiresFeature")
    fun early(v: PageView) {
        if (!start) return; v.early.forEach { runCatching { it.remove() } }; v.early.clear()
        val sites = JSONObject(); for ((s, o) in Sites.all()) { val j = JSONObject(); for (k in arrayOf("shield", "fp")) o[k]?.let { j.put(k, it) }; if (j.length() > 0) sites.put(s, j) }
        val cfg = JSONObject().put("sites", sites).put("shield", if (Opts.on("shield.on")) "on" else "off").put("cookies", "all").put("fp", Opts.str("fp")).put("gpc", Opts.on("gpc")).put("seed", seed); val calm = (Calm.all + Refuse.calmed + Sites.all().filter { it.value["calm"] == "on" }.map { it.key }).joinToString(" "); cfg.put("calm", calm + " " + Sites.twins.joinToString(" "))
        if (Opts.str("fp") != "off" || Opts.on("gpc") || sites.length() > 0) v.early.add(WebViewCompat.addDocumentStartJavaScript(v, App.asset("js/early.js").replace("/*CFG*/{}", cfg.toString()).replace("/*FP*/", App.asset("js/fp.js")), ANY))
        // 문서에 붙이지 않은 소리(new Audio)는 신호가 문서로 오지 않으므로 틀 때 도우미에게 알림
        v.early.add(WebViewCompat.addDocumentStartJavaScript(v, "(()=>{for(let h=location.hostname,c=new Set('$calm'.split(' '));h;){if(c.has(h))return;const i=h.indexOf('.');if(i<0)break;h=h.slice(i+1)}const P=HTMLMediaElement.prototype,d=document;P.play=new Proxy(P.play,{apply(t,h,a){const r=Reflect.apply(t,h,a);try{if(!h.isConnected)d.dispatchEvent(new MouseEvent('$MD',{relatedTarget:h}))}catch(e){}return r}})})()", ANY))
        // PC 화면으로 보기: 모바일 폭을 고집하는 viewport 를 넓은 폭으로 바꿈
        val desk = JSONObject(); for ((s, o) in Sites.all()) o["desktop"]?.let { desk.put(s, it) }
        if (Opts.on("desktop") || desk.length() > 0) v.early.add(WebViewCompat.addDocumentStartJavaScript(v, "(()=>{if(window!==window.top)return;const S=$desk;let on=${if (Opts.on("desktop")) "'on'" else "'off'"};for(let h=location.hostname;h;){if(S[h]){on=S[h];break}const i=h.indexOf('.');if(i<0)break;h=h.slice(i+1)}if(on!=='on')return;const f=()=>{for(const m of document.querySelectorAll('meta[name=viewport i]'))if(m.content!=='width=1100')m.content='width=1100'};new MutationObserver(f).observe(document,{childList:true,subtree:true,attributes:true,attributeFilter:['content']})})()", ANY))
        for (s in UserScripts.list) if (s.on) v.early.add(WebViewCompat.addDocumentStartJavaScript(v, UserScripts.wrap(s), ANY))
    }
    /** 그 호스트로 가기 전에: 전용 숨기기 규칙과 스크립틀릿을 문서 시작에 걸어 둠 */
    @Suppress("RequiresFeature")
    fun prime(v: PageView, url: String) { runCatching { hang(v, url) }.onFailure { Log.w("prime ${it.javaClass.simpleName}: ${Ends.clean(it.message.orEmpty())}") } }      // 이상한 이름의 사이트 하나 때문에 앱이 닫히지 않게
    @Suppress("RequiresFeature")
    private fun hang(v: PageView, url: String) {
        if (!start || !Urls.isWeb(url)) return; val o = Urls.origin(url); val host = Urls.host(url); val e = Lists.current ?: return; val c = cfg(Psl.site(host)); val yt = Yt.lists(host, v.tab.profile); val sc = Yt.scripts(host, v.tab.profile); val key = "$yt|$sc|${e.key}|${c.calm}|${c.on}|${c.ads}|${c.hide}|${Lists.mine != null}|${if (Yt.isYt(host)) Yt.freeVer else 0}"
        val old = v.primed[o]; if (old != null && old.first == key) { v.primed.remove(o); v.primed[o] = old; return }; old?.second?.forEach { runCatching { it.remove() } }; val l = ArrayList<ScriptHandler>()
        if (c.on && c.ads != "off" && yt) {
            val h = both(host); val f = flags(host, url)
            if (c.hide && f and 13 == 0) { val css = css(h); if (css.isNotEmpty()) { val js = "(()=>{const c=${Scriptlets.json(css)};try{const s=new CSSStyleSheet();s.replaceSync(c);document.adoptedStyleSheets=[...document.adoptedStyleSheets,s]}catch(e){}})()"; l.add(if (worlds) WebViewCompat.addJavaScriptOnEvent(v, js, WebViewCompat.INJECTION_EVENT_DOCUMENT_START, setOf(o), WebViewCompat.getExecutionWorld(v, "cn")) else WebViewCompat.addDocumentStartJavaScript(v, js, setOf(o))) } }
            if (Opts.on("shield.scriptlets") && sc && !c.calm && f and 8 == 0) Scriptlets.code(h.js)?.let { l.add(WebViewCompat.addDocumentStartJavaScript(v, Yt.unlessFreed(host, it), setOf(o))) }
        }
        v.primed[o] = key to l
        if (Yt.isYt(host)) Yt.attach(v)          // 목록의 스크립트보다 나중에 돌아야 우리 것이 덮이지 않음
        if (v.primed.size > 60) v.primed.entries.iterator().let { val x = it.next(); x.value.second.forEach { s -> runCatching { s.remove() } }; it.remove() }
    }
    /** 자주 가는 사이트의 것은 미리 걸어 둠: 나중에 새로 걸면 엔진이 남겨 둔 앞 페이지를 모두 버림. 남겨 둔 것이 아직 없을 때만 */
    fun ahead(v: PageView) {
        if (v.ahead || !start || Opts.on("engine.plain") || Lists.current == null || v.copyBackForwardList().size > 1) return; v.ahead = true; App.pool.execute { val l = (listOf("m.youtube.com", "www.google.com", "m.naver.com", "m.search.naver.com") + Hist.often(36)).distinct(); // 몇 개씩 나누어: 화면을 맡은 줄이 한꺼번에 오래 잡히지 않게
            fun some(i: Int) { App.main.postDelayed({ if (!v.dead && v.copyBackForwardList().size <= 1) { for (h in l.drop(i).take(4)) prime(v, "https://$h/"); if (i + 4 < l.size) some(i + 4) } else if (i == 0) v.ahead = false }, 30) }; some(0) }
    }
    private fun both(host: String): HostCos { val h = Lists.current?.forHost(host) ?: HostCos(); Lists.mine?.forHost(host)?.let { m -> h.hide.addAll(m.hide); h.proc.addAll(m.proc); h.style.addAll(m.style); h.js.addAll(m.js); h.except.addAll(m.except) }; return h }
    private fun flags(host: String, url: String): Int { val q = Req(); return if (q.set(url, host, RType.DOC)) (Lists.current?.pageFlags(q) ?: 0) or (Lists.mine?.pageFlags(q) ?: 0) else 0 }
    /** 하나가 틀려도 나머지가 살도록 선택자마다 한 줄 */
    private fun css(h: HostCos) = buildString { for (s in h.hide) append(s).append("{display:none!important}\n"); for (s in h.style) append(s.substringBefore('\t')).append('{').append(s.substringAfter('\t')).append("}\n") }
    private class Page(val except: Set<String>); private val pages = object : LinkedHashMap<String, Page>(16, .75f, true) { override fun removeEldestEntry(e: MutableMap.MutableEntry<String, Page>?) = size > 40 }
    /** 페이지가 시작했다고 알려 옴 → 숨길 것 돌려주기 (배경 줄에서) */
    fun hello(t: Tab, origin: String, main: Boolean): String? {
        val host = Urls.host("$origin/"); if (host.isEmpty()) return null; val c = t.cfg; if (!c.on || c.ads == "off" || !c.hide || t.trusted || !Yt.lists(host, t.profile)) return null; val f = flags(host, "$origin/"); if (f and 9 != 0) return null
        val h = both(host); synchronized(pages) { pages[host] = Page(h.except) }; val j = JSONObject()
        if (f and 4 == 0) { j.put("css", css(h)); if (h.proc.isNotEmpty()) j.put("proc", JSONArray(h.proc)) }
        if (f and 2 == 0) { val l = ArrayList<String>(); Lists.current?.genericComplex(h.except, l); if (l.isNotEmpty()) j.put("css", j.optString("css") + l.joinToString("\n") { "$it{display:none!important}" }); j.put("gen", true) }
        return if (j.length() == 0) null else j.toString()
    }
    fun classes(origin: String, k: JSONArray): String? {
        val host = Urls.host("$origin/"); val p = synchronized(pages) { pages[host] } ?: return null; val l = ArrayList<String>(); val keys = ArrayList<String>(); for (i in 0 until minOf(k.length(), 4000)) k.optString(i).let { if (it.length in 2..80) keys.add(it) }
        Lists.current?.generic(keys, p.except, l); Lists.mine?.generic(keys, p.except, l); return if (l.isEmpty()) null else JSONObject().put("css", l.joinToString("\n") { "$it{display:none!important}" }).toString()
    }
    internal val GIF = android.util.Base64.decode("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7", 0)

    /** 막는 대신 돌려주는 해 없는 답 (사이트가 멈추지 않게) */
    object Neutral {
        private val JS = mapOf("google-analytics_analytics.js" to "ga", "google-analytics.com/analytics.js" to "ga", "google-analytics_ga.js" to "ga", "googletagmanager_gtm.js" to "ga", "googletagmanager.com/gtm.js" to "ga", "googletagservices_gpt.js" to "gpt", "googletagservices.com/gpt.js" to "gpt", "googlesyndication_adsbygoogle.js" to "ads", "googlesyndication.com/adsbygoogle.js" to "ads", "google-ima.js" to "ima",
            "amazon_apstag.js" to "apstag", "scorecardresearch_beacon.js" to "comscore", "scorecardresearch.com/beacon.js" to "comscore", "outbrain-widget.js" to "outbrain", "fingerprint2.js" to "fp", "fingerprint3.js" to "fp", "prebid-ads.js" to "prebid", "sensors-analytics.js" to "sensors", "optimizely.js" to "optimizely")
        fun of(n: String): WebResourceResponse? {
            val js = "application/javascript"; JS[n]?.let { return resp(js, App.asset("neutral/$it.js").toByteArray()) }
            when (n) { "fuckadblock.js-3.2.0", "nofab.js" -> "nofab"; "nobab.js", "bab-defuser.js" -> "nobab"; "popads.net.js", "popads-dummy.js" -> "popads"; else -> null }?.let { return resp(js, (Scriptlets.code(listOf(it)) ?: "").toByteArray()) }
            return when { n == "noopjs" || n == "blank-js" || n.endsWith(".js") -> resp(js, "(function(){})();".toByteArray()); n.startsWith("1x1") -> resp("image/gif", GIF); n.startsWith("2x2") || n.startsWith("3x2") || n.startsWith("32x32") -> resp("image/gif", GIF); n.startsWith("noopcss") || n == "noop.css" -> resp("text/css", NONE); n.startsWith("noopframe") || n.endsWith(".html") -> refuse(RType.FRAME)
                n.startsWith("noopjson") -> resp("application/json", "{}".toByteArray()); "vmap" in n -> resp("text/xml", "<vmap:VMAP xmlns:vmap=\"http://www.iab.net/videosuite/vmap\" version=\"1.0\"></vmap:VMAP>".toByteArray()); "vast" in n -> resp("text/xml", "<VAST version=\"4.0\"></VAST>".toByteArray()); "mp3" in n || "mp4" in n || n.startsWith("noop-") -> null; else -> resp("text/plain", NONE) }
        }
    }
}

/** 요청 규칙 (실험): 한 줄에 하나, "block 글자" 가 들어 있는 주소를 막음 */
object Rules { @Volatile private var l = emptyList<String>(); fun load() { l = Opts.str("dev.rules").lines().map { it.trim() }.filter { it.startsWith("block ") && it.length > 9 }.map { it.substring(6).trim() } }; fun find(u: String): String? { val x = l; if (x.isEmpty()) return null; return if (x.any { it in u }) "block" else null } }

/** 요청마다 읽는 설정 (표를 뒤지지 않게) */
object Fast { @Volatile var log = true; @Volatile var noImg = false; fun load() { log = Opts.on("dev.reqlog"); noImg = Opts.on("img.off") } }

/** 이 기기 안에서만 세는 숫자 */
object Stat {
    private val n = AtomicLong(); private val ns = AtomicLong(); private val worst = AtomicLong(); private val blocked = AtomicLong(); private val sp by lazy { App.ctx.getSharedPreferences("stat", 0) }
    fun time(t: Long) { n.incrementAndGet(); ns.addAndGet(t); while (true) { val w = worst.get(); if (t <= w || worst.compareAndSet(w, t)) break } }
    fun block() { blocked.incrementAndGet() }
    val all: Long get() = sp.getLong("blocked", 0) + blocked.get()
    fun save() { val b = blocked.getAndSet(0); if (b > 0) sp.edit().putLong("blocked", sp.getLong("blocked", 0) + b).apply() }
    fun speed() = Triple(n.get(), if (n.get() == 0L) 0.0 else ns.get() / 1000.0 / n.get(), worst.get() / 1000.0)
}
