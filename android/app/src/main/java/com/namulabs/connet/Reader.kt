// 읽기 모드 · 소리 내어 읽기 · 페이지 그림 저장 · 인쇄 · 번역 · 공유
package com.namulabs.connet

import android.content.Intent
import android.graphics.Bitmap
import android.graphics.Canvas
import android.print.PrintAttributes
import android.print.PrintManager
import android.speech.tts.TextToSpeech
import android.speech.tts.UtteranceProgressListener
import androidx.compose.runtime.*
import com.namulabs.connet.filter.Scriptlets
import com.namulabs.connet.filter.Psl
import com.namulabs.connet.filter.Urls
import org.json.JSONArray
import org.json.JSONObject
import java.util.Locale

/** 본문만 추려 앱이 그림 (페이지의 스크립트 · 틀은 쓰지 않음). b = 종류(h p li q pre img) + 글 */
class Article(val title: String, val by: String, val blocks: List<Pair<String, String>>, val minutes: Int)

object Reader {
    var art by mutableStateOf<Article?>(null)
    fun toggle(t: Tab) {
        if (t.reader) { t.reader = false; Speak.stop(); return }; val v = t.web ?: return
        v.js("""(()=>{try{const module={};${App.asset("js/readability.js")};const a=new Readability(document.cloneNode(true),{charThreshold:200}).parse();if(!a||!a.content||a.textContent.trim().length<120)return null;const d=new DOMParser().parseFromString('<body>'+a.content,'text/html'),o=[];const T={H1:'h',H2:'h',H3:'h',H4:'h',H5:'h',P:'p',LI:'li',BLOCKQUOTE:'q',PRE:'pre',FIGCAPTION:'c',TD:'p',DIV:'p'};const w=e=>{for(const n of e.childNodes){if(n.nodeType===3){const s=n.data.replace(/\s+/g,' ').trim();if(s)o.push(['p',s]);continue}if(n.nodeType!==1)continue;if(n.tagName==='IMG'){let u=n.getAttribute('src')||n.dataset.src;try{u=new URL(u,location.href).href}catch(e){u=''}if(/^https?:/.test(u))o.push(['img',u,n.alt||'']);continue}const k=T[n.tagName];const inner=n.querySelector('p,li,h1,h2,h3,h4,img,pre,blockquote,div,figure,table');if(k&&!inner){const s=n.tagName==='PRE'?n.textContent:n.innerText===undefined?n.textContent.replace(/\s+/g,' ').trim():n.textContent.replace(/\s+/g,' ').trim();if(s)o.push([k,s])}else w(n)}};w(d.body);return {t:a.title||document.title,b:a.byline||a.siteName||'',l:o.slice(0,3000)}}catch(e){return null}})()""") { r ->
            App.pool.execute { val a = runCatching { val j = JSONObject(r); val l = j.getJSONArray("l"); val b = (0 until l.length()).map { l.getJSONArray(it).let { x -> x.getString(0) to x.getString(1) } }; val n = b.filter { it.first != "img" }.sumOf { it.second.length }; Article(j.getString("t"), j.optString("b"), b, maxOf(1, n / if (b.any { x -> x.second.any { it in '가'..'힣' } }) 500 else 1000)) }.getOrNull()
                App.main.post { if (a == null || a.blocks.isEmpty()) Ui.toast(T("본문을 찾지 못했습니다", "No article found on this page")) else if (t === Browser.cur) { art = a; t.reader = true } } } }
    }
}

object Speak {
    private var tts: TextToSpeech? = null; var at by mutableIntStateOf(-1); private var l = emptyList<String>()
    fun start(x: List<String>, from: Int = 0) { l = x; if (tts == null) tts = TextToSpeech(App.ctx) { ok -> if (ok == TextToSpeech.SUCCESS) { tts?.setOnUtteranceProgressListener(object : UtteranceProgressListener() { override fun onStart(id: String?) { App.main.post { at = id?.toIntOrNull() ?: -1 } }; override fun onDone(id: String?) { if (id?.toIntOrNull() == l.size - 1) App.main.post { at = -1 } }; @Deprecated("") override fun onError(id: String?) { App.main.post { at = -1 } } }); say(from) } else { tts = null; App.main.post { Ui.toast(T("이 기기에 읽어 주는 기능이 없습니다", "No speech engine on this device")) } } } else say(from) }
    private fun say(from: Int) { val t = tts ?: return; t.stop(); for (i in from until l.size) { val s = l[i].take(3900); t.language = if (s.any { it in '가'..'힣' }) Locale.KOREAN else Locale.getDefault(); t.speak(s, if (i == from) TextToSpeech.QUEUE_FLUSH else TextToSpeech.QUEUE_ADD, null, i.toString()) } }
    fun stop() { tts?.stop(); at = -1 }
}

object PageDo {
    fun share(t: Tab) { val a = Browser.act ?: return; if (Urls.isWeb(t.url)) text(Shield.clean(t.url), t.title) }
    fun text(s: String, title: String? = null) { runCatching { Browser.act!!.startActivity(Intent.createChooser(Intent(Intent.ACTION_SEND).setType("text/plain").putExtra(Intent.EXTRA_TEXT, s).apply { if (title != null) putExtra(Intent.EXTRA_SUBJECT, title) }, null)) } }
    fun copy(s: String) { val c = App.ctx.getSystemService(android.content.ClipboardManager::class.java); c.setPrimaryClip(android.content.ClipData.newPlainText("", s)); if (android.os.Build.VERSION.SDK_INT < 33) Ui.toast(T("복사했습니다", "Copied")) }
    /** PDF 저장도 여기서 (시스템 인쇄 화면의 'PDF로 저장') */
    fun print(t: Tab) { val v = t.web ?: return; val n = t.name.take(80); runCatching { Browser.act!!.getSystemService(PrintManager::class.java).print(n, v.createPrintDocumentAdapter(n), PrintAttributes.Builder().build()) } }
    /** 처음부터 끝까지 한 장으로. 너무 길면 폭을 줄이고, 그래도 길면 잘라서 알림 */
    fun capture(t: Tab, whole: Boolean) {
        val v = t.web ?: return; val w = v.width; if (w <= 0) return
        if (!whole) { Ui.stage?.snap(1f) { b -> if (b != null) save(t, b) }; return }
        @Suppress("DEPRECATION") val h = (v.contentHeight * v.scale).toInt().coerceAtLeast(v.height); val k = if (h > 20000) 0.5f else 1f; val lim = minOf((h * k).toInt(), 24000)
        Ui.toast(T("페이지 전체를 담는 중", "Capturing the whole page")); val b = runCatching { Bitmap.createBitmap((w * k).toInt(), lim, Bitmap.Config.RGB_565) }.getOrNull() ?: run { Ui.toast(T("메모리가 모자랍니다", "Not enough memory")); return }
        val c = Canvas(b); c.scale(k, k); val y0 = v.scrollY; val step = v.height; var y = 0; val parts = (lim / k / step).toInt() + 1
        fun next(i: Int) { if (i >= parts || v.dead) { if (!v.dead) v.js(UNPIN); v.scrollTo(0, y0); save(t, b); if (h * k > lim) Ui.toast(T("페이지가 길어 앞부분만 담았습니다", "Very long page: only the first part was captured")); return }; y = i * step; v.scrollTo(0, y); v.postDelayed({ c.save(); c.translate(-v.scrollX.toFloat(), (y - v.scrollY).toFloat().coerceAtLeast(0f)); c.clipRect(v.scrollX.toFloat(), maxOf(y, v.scrollY).toFloat(), v.scrollX + w.toFloat(), y + step.toFloat()); v.draw(c); c.restore(); next(i + 1) }, 130) }
        // 화면에 붙어 따라다니는 머리말과 단추가 장마다 다시 찍히지 않게: 자리에 놓거나 잠시 감춤
        v.js(PIN) { v.postDelayed({ next(0) }, 120) }
    }
    private const val PIN = "(()=>{const l=[];for(const e of document.querySelectorAll('body *')){const p=getComputedStyle(e).position;if(p==='fixed'||p==='sticky'){l.push([e,e.getAttribute('style')]);e.style.setProperty(p==='fixed'?'visibility':'position',p==='fixed'?'hidden':'static','important')}}window.__cnPin=l;return l.length})()"
    private const val UNPIN = "(()=>{for(const [e,s] of window.__cnPin||[])s===null?e.removeAttribute('style'):e.setAttribute('style',s);delete window.__cnPin})()"
    private fun save(t: Tab, b: Bitmap) = App.pool.execute { val o = java.io.ByteArrayOutputStream(); b.compress(Bitmap.CompressFormat.PNG, 100, o); Downloads.put(Downloads.safe((t.title.ifBlank { t.host }).take(60) + ".png", "image/png"), "image/png", o.toByteArray(), t.hidden) }
    /** 고른 곳의 번역 화면으로 (고르기 전에는 아무 곳에도 보내지 않음). 주소로 페이지를 통째로 번역하는 화면은 번역 회사들이 막아 두어, 페이지의 글을 보냄 */
    fun translate(t: Tab, text: String? = null) {
        val s = Opts.str("translate.service"); if (s == "none") { Ui.ask(Ask.Pick(t, T("어디에서 번역할까요?", "Which translator?"), T("고른 곳으로 글이 보내집니다.", "The text is sent to the one you pick."), listOf("papago" to "Papago", "google" to "Google", "deepl" to "DeepL")) { if (it != null) { Opts.set("translate.service", it); translate(t, text) } }); return }
        if (text == null) { t.web?.js("(()=>{const e=document.querySelector('article,main,[role=main]')||document.body;return (e.innerText||'').replace(/\\n{3,}/g,'\\n\\n').trim().slice(0,6000)})()") { r -> val x = runCatching { JSONArray("[$r]").getString(0) }.getOrDefault(""); if (x.isBlank()) Ui.toast(T("번역할 글이 없습니다", "No text to translate")) else translate(t, x) }; return }
        var x = text.take(4500); while (android.net.Uri.encode(x).length > 7000) x = x.take(x.length * 9 / 10); if (x.length < text.length) Ui.toast(T("글이 길어 앞부분만 보냅니다. 다른 곳은 글을 고른 뒤 번역을 누르세요", "Long text: only the first part is sent. Select text to translate other parts"))
        val to = if (App.ko) "ko" else "en"; val q = android.net.Uri.encode(x); Browser.open(when (s) { "papago" -> "https://papago.naver.com/?sk=auto&tk=$to&st=$q"; "deepl" -> "https://www.deepl.com/$to/translator#${script(x)}/${if (script(x) == to) (if (to == "ko") "en" else "ko") else to}/" + q.replace("%2F", "%5C%2F"); else -> "https://translate.google.com/?sl=auto&tl=$to&op=translate&text=$q" }, t)
    }
    /** DeepL 은 주소로 넘길 때 원래 언어를 적어야 함: 글자 모양으로 짐작 (화면에서 바꿀 수 있음) */
    private fun script(x: String): String { val n = HashMap<String, Int>(); for (c in x) { val k = when (c) { in '가'..'힣' -> "ko"; in '\u3040'..'\u30ff' -> "ja"; in '\u4e00'..'\u9fff' -> "zh"; in '\u0400'..'\u04ff' -> "ru"; in 'a'..'z', in 'A'..'Z' -> "en"; else -> null } ?: continue; n.merge(k, 1, Int::plus) }; if ((n["ja"] ?: 0) > 5) return "ja"; return n.maxByOrNull { it.value }?.key ?: "en" }
    fun find(t: Tab) { if (t.web != null) Ui.find = Find(t) }
    fun source(t: Tab) { if (Urls.isWeb(t.url)) Browser.open("view-source:" + t.url, t) }
    fun clearSite(t: Tab, done: () -> Unit) {
        if (t.once != null && Psl.site(Urls.host(t.once!!.key + "/")) == t.site) t.once = null; t.allowed.clearSite(t.site); val h = t.host; val c = Profiles.cookies(t.profile); if (c != null) for (u in listOf("https://$h/", "http://$h/")) c.getCookie(u)?.split(';')?.forEach { val n = it.substringBefore('=').trim(); val parts = h.split('.'); for (i in 0 until maxOf(1, parts.size - 1)) { val d = parts.drop(i).joinToString("."); c.setCookie(u, "$n=; Max-Age=0; Path=/; Domain=$d") }; c.setCookie(u, "$n=; Max-Age=0; Path=/") }
        t.web?.js("(()=>{try{localStorage.clear();sessionStorage.clear();indexedDB.databases&&indexedDB.databases().then(l=>l.forEach(d=>indexedDB.deleteDatabase(d.name)));window.caches&&caches.keys().then(l=>l.forEach(k=>caches.delete(k)));navigator.serviceWorker&&navigator.serviceWorker.getRegistrations().then(l=>l.forEach(r=>r.unregister()))}catch(e){}})()") { done() } ?: done()
    }
}
