// 화면 상태 한곳: 무엇이 열려 있는지 · 손짓이 얼마나 진행됐는지 · 물어볼 것들
package com.namulabs.connet

import android.content.Context
import android.view.MenuItem
import android.view.View
import android.view.HapticFeedbackConstants
import android.webkit.PermissionRequest
import android.webkit.WebChromeClient
import androidx.compose.animation.core.*
import androidx.compose.runtime.*
import androidx.compose.ui.geometry.Offset
import kotlinx.coroutines.CoroutineScope
import kotlinx.coroutines.launch

/** 물어볼 것: 어느 탭의 어느 사이트가 물었는지 늘 함께 보임 */
sealed class Ask(val tab: Tab?) {
    class Js(t: Tab, val host: String, val text: String, val input: String?, val two: Boolean, val many: Boolean, val done: (Boolean, String?) -> Unit) : Ask(t)
    class Yes(t: Tab?, val title: String, val text: String, val yes: String, val danger: Boolean = false, val done: (Boolean) -> Unit) : Ask(t)
    class Auth(t: Tab, val host: String, val realm: String, val done: (String?, String?) -> Unit) : Ask(t)
    class Perm(t: Tab, val host: String, val what: List<String>, val req: PermissionRequest?, val done: (Boolean, Boolean) -> Unit) : Ask(t)
    class File(t: Tab, val types: List<String>, val many: Boolean, val capture: Boolean, val done: (Array<android.net.Uri>?) -> Unit) : Ask(t)
    class App(t: Tab, val app: String?, val url: String, val back: String?, val done: (Boolean, Boolean) -> Unit) : Ask(t)
    class Down(t: Tab, val d: com.namulabs.connet.Down, val done: (Boolean, String) -> Unit) : Ask(t)
    class Pick(t: Tab?, val title: String, val text: String, val items: List<Pair<String, String>>, val done: (String?) -> Unit) : Ask(t)
    class Write(t: Tab?, val title: String, val value: String, val hint: String = "", val many: Boolean = false, val done: (String?) -> Unit) : Ask(t)
}
class Find(val tab: Tab) { var q by mutableStateOf(""); var at by mutableIntStateOf(0); var n by mutableIntStateOf(0); var done by mutableStateOf(true) }
class Picked(val v: PageView, val mode: PageView.PickMode, val rect: android.graphics.Rect, val items: List<MenuItem>)
class Full(val tab: Tab, val v: View, val cb: WebChromeClient.CustomViewCallback)
class Toast(val text: String, val act: String?, val run: (() -> Unit)?, val no: String? = null, val off: (() -> Unit)? = null)
/** 링크를 누르고 있는 중의 미리 보기. 손을 떼면 그대로 남아 단추로 고를 수 있음 */
class Peek(val from: Tab, val url: String, val title: String, val img: String?, val x: Float, val y: Float) { var view by mutableStateOf<PageView?>(null); var tab: Tab? = null; var held by mutableStateOf(true); var dx by mutableFloatStateOf(0f); var dy by mutableFloatStateOf(0f); val side: String get() = if (!held) "" else if (dy < -90 * Ui.dp && -dy > kotlin.math.abs(dx)) "here" else if (kotlin.math.abs(dx) > 70 * Ui.dp) "tab" else "" }
class ImageAt(val tab: Tab, val url: String, val x: Float, val y: Float)
/** 빠른 메뉴: 가운데와 손가락 움직임. sel = 방향(0 위부터 시계 방향), -1 = 아직 */
class Ring(val c: Offset, val held0: Boolean) { var held by mutableStateOf(held0); var d by mutableStateOf(Offset.Zero); val sel: Int get() = if (d.getDistance() < 30 * Ui.dp) -1 else ((Math.toDegrees(kotlin.math.atan2(d.x, -d.y).toDouble()) + 382.5) / 45).toInt() % 8 }

object Ui {
    /** 시험할 때만: 뒤로 가는 동안의 일을 차례로 알려 줌 */ @Volatile var probe: ((String) -> Unit)? = null
    var dp = 3f; var stage: Stage? = null; var scope: CoroutineScope? = null; var ctx: Context? = null; var still = false
    // 한눈에 보기 0 → 1, 입력 판 0 → 1
    val over = Animatable(0f); val inp = Animatable(0f); var overOpen by mutableStateOf(false); var inputOpen by mutableStateOf(false); var inputText by mutableStateOf(""); var inputSel by mutableStateOf(true); var inputNew by mutableStateOf(false)
    var page by mutableStateOf<String?>(null); var sheet by mutableStateOf<String?>(null); val asks = mutableStateListOf<Ask>(); var toast by mutableStateOf<Toast?>(null); var find by mutableStateOf<Find?>(null); var pick by mutableStateOf<Picked?>(null); var pickAway by mutableStateOf(false)
    var full by mutableStateOf<Full?>(null); var fullHost: FullBox? = null; var ring by mutableStateOf<Ring?>(null); var peek by mutableStateOf<Peek?>(null); var image by mutableStateOf<ImageAt?>(null); /** 모음판에서 나란히 견줄 것 */ var compare by mutableStateOf<List<String>>(emptyList()); /** 당겨서 새로 고침 */ var pull by mutableFloatStateOf(0f); var pip by mutableStateOf(false); val muteDialogs = HashSet<String>(); var barHide by mutableStateOf(false); var practice: ((String) -> Unit)? = null; var barAt = Offset.Zero; /** 페이지 위에서 부분을 고르는 중 */ var edit by mutableStateOf<Edit?>(null); var fixSite = ""; var settingAt by mutableStateOf(""); private var direct = ""
    private fun spec(): AnimationSpec<Float> = if (still || !Opts.on("motion")) snap() else spring(1f, 520f, .001f)

    /** 일반 방식의 주소 표시줄이 위에 있는가 (ConNet 방식의 막대는 늘 아래나 옆) */
    val barTop get() = Opts.str("style") != "connet" && addrTop; val addrTop get() = Opts.str("addr.pos") == "top"
    fun moveBar() { val to = if (Opts.str("addr.pos") == "top") "bottom" else "top"; Opts.set("addr.pos", to); barHide = false; toast(if (to == "bottom") T("주소 표시줄을 아래로 옮겼습니다", "Address bar moved to the bottom") else T("주소 표시줄을 위로 옮겼습니다", "Address bar moved to the top"), T("되돌리기", "Undo")) { Opts.set("addr.pos", if (to == "bottom") "top" else "bottom") } }
    fun buzz(k: Int = HapticFeedbackConstants.KEYBOARD_TAP) { if (Opts.on("haptic")) stage?.performHapticFeedback(k) }
    fun toast(s: String, act: String? = null, run: (() -> Unit)? = null) { val t = Toast(s, act, run); toast = t; App.main.postDelayed({ if (toast === t) toast = null }, if (act != null) 5000 else 2600) }
    /** 한 줄로 묻기: 대답하거나 20초가 지나면 사라짐 */
    fun offer(s: String, yes: String, no: String, done: (Boolean) -> Unit) { val t = Toast(s, yes, { done(true) }, no) { done(false) }; toast = t; App.main.postDelayed({ if (toast === t) toast = null }, 20000) }
    fun toastGone() { toast = null }
    fun ask(a: Ask) { asks.add(a) }
    fun openFollow(id: String) { open("follow:$id"); direct = "follows" }
    fun open(p: String) { closeInput(); sheet = null; if (p != "settings") settingAt = ""; direct = p; page = p }

    // ── 입력 판 · 한눈에 보기 ──
    fun openInput(text: String? = null, newTab: Boolean = false) { val c = Browser.cur; inputText = text ?: c?.addr?.let { if (it.isEmpty()) "" else com.namulabs.connet.filter.Urls.pretty(it, true) }.orEmpty(); inputSel = text == null; inputNew = newTab; inputOpen = true; sheet = null; find = null; pick?.mode?.finish(); if (overOpen) overview(false); scope?.launch { inp.animateTo(1f, spec()) } }
    fun closeInput() { if (!inputOpen && inp.value == 0f) return; inputOpen = false; scope?.launch { inp.animateTo(0f, spec()) } }
    fun overview(on: Boolean, v: Float = 0f) { if (on) { edit?.end(); Browser.cur?.let(::shoot); inputOpen = false; sheet = null; page = null; find = null; pick?.mode?.finish(); scope?.launch { inp.animateTo(0f, spec()) } }; overOpen = on; scope?.launch { over.animateTo(if (on) 1f else 0f, spec(), v) } }
    fun overDrag(p: Float) { scope?.launch { over.snapTo(p.coerceIn(0f, 1f)) } }
    fun overEnd(v: Float = 0f) { overview(if (v > .8f) true else if (v < -.8f) false else over.value > .33f, 0f) }
    /** 막대를 위로 끄는 중: 입력 판이 손을 따라 올라오고, 더 끌면 페이지가 물러나 한눈에 보기로 */
    fun pull(up: Float) { val a = 150 * dp; val b = 210 * dp; scope?.launch { inp.snapTo(if (up > b) (1 - (up - b) / (60 * dp)).coerceIn(0f, 1f) else (up / a).coerceIn(0f, 1f)); over.snapTo(((up - b) / (300 * dp)).coerceIn(0f, 1f)) } }
    fun pullEnd(up: Float, v: Float) { if (up > 250 * dp || (up > 210 * dp && v > 0)) { scope?.launch { inp.snapTo(0f) }; overview(true) } else if ((up > 50 * dp && v > -300 * dp) || v > 700 * dp) { if (over.value > 0) scope?.launch { over.animateTo(0f, spec()) }; openInput() } else { overview(false); closeInput() } }

    // ── 페이지에서 오는 신호 ──
    fun shoot(t: Tab) { val w = t.web ?: return; val u = w.url; if (t !== Browser.cur || t === Floats.tab || over.value > .02f || page != null || t.progress < 60) return; val y = w.scrollY; stage?.snap(.4f) { b -> if (b != null && t === Browser.cur && t.web === w && w.url == u && stage?.busy == false) { t.pic = b; t.liveY = y; if (Opts.on("page.tint")) t.tint = stage?.topColor(b) ?: 0 } } }
    fun pageStarted(t: Tab) { edit?.let { if (it.tab === t) edit = null }; stage?.began(t); if (find?.tab == t) find = null; if (t.reader) t.reader = false; image = null; if (t === Browser.cur) barHide = false }
    fun moved(t: Tab, v: PageView) { stage?.moved(t, v) }
    fun drawn(t: Tab) { stage?.drawn(t); if (t.livePic == null) App.main.postDelayed({ if (t.livePic == null) shoot(t) }, 250) }
    fun finished(t: Tab) { if (t === Browser.cur) App.main.postDelayed({ if (t === Browser.cur) shoot(t) }, 500) }
    fun selected(t: Tab) { edit?.end(); Pins.picking = null; find = null; pick?.mode?.finish(); barHide = false; peek?.let { closePreview() }; ring = null; image = null; stage?.sync() }
    private var idle: Runnable? = null; private var acc = 0
    fun scrolled(v: PageView, d: Int) { if (v.tab !== Browser.cur) return; if (Opts.on("bar.autohide") && edit == null) { acc = if ((acc > 0) == (d > 0)) acc + d else d; if (acc > 40 * dp && v.scrollY > 100 * dp) barHide = true else if (acc < -24 * dp || v.scrollY < 20 * dp) barHide = false }; idle?.let(App.main::removeCallbacks); idle = Runnable { idle = null; shoot(v.tab) }.also { App.main.postDelayed(it, 700) } }
    /** 화면을 두드리는 때: 방금 움직여 아직 찍지 않은 모습이 있으면 지금 찍어 둠 (뒤로 올 때 보일 그림) */
    fun shootNow() { val r = idle ?: return; idle = null; App.main.removeCallbacks(r); r.run() }
    fun pickHide(ms: Long) { pickAway = true; App.main.removeCallbacks(pickBack); App.main.postDelayed(pickBack, minOf(ms, 3000L).coerceAtLeast(50)) }
    private val pickBack = Runnable { pickAway = false }

    // ── 누르고 있기 ──
    fun holdEmpty(x: Float, y: Float) { val s = stage ?: return; if (!s.down || pick != null) return; val a = Opts.str("hand.hold"); if (!Opts.on("hand.on") || a == "none") return; s.take(); buzz(HapticFeedbackConstants.LONG_PRESS); if (a == "ring") ring = Ring(s.toRoot(x, y), true) else Acts.run(a) }
    fun holdLink(t: Tab, u: String, title: String, img: String?, x: Float, y: Float) {
        val s = stage ?: return; if (!com.namulabs.connet.filter.Urls.isWeb(u)) return; val held = s.down; if (held) s.take(); buzz(HapticFeedbackConstants.LONG_PRESS); val o = s.toRoot(x, y); val p = Peek(t, u, title, img, o.x, o.y); p.held = held; peek = p
        if (Opts.str("hand.link") == "preview") App.main.postDelayed({ if (peek === p && Browser.act != null) { val pt = Tab(mode = t.mode, box = t.box).also { it.url = u; it.group = t.group; it.parent = t.id }; p.tab = pt; val v = PageView(PageCtx(Browser.act!!), pt).also { it.preview = true }; pt.web = v; v.apply(com.namulabs.connet.filter.Urls.host(u)); v.go(Shield.clean(u)); p.view = v } }, 120)
    }
    fun holdImage(t: Tab, u: String, x: Float, y: Float) { val s = stage ?: return; if (s.down) s.take(); buzz(HapticFeedbackConstants.LONG_PRESS); val o = s.toRoot(x, y); image = ImageAt(t, u, o.x, o.y) }
    fun closePreview() { val p = peek ?: return; peek = null; p.tab?.web?.end(); p.tab?.web = null }
    /** 미리 보던 것을 그대로 탭으로 (다시 읽지 않음) */
    fun takePreview(back: Boolean) { val p = peek ?: return; peek = null; val v = p.view; val t = p.tab; if (v == null || t == null) { Browser.open(p.url, p.from, back); return }; (v.parent as? android.view.ViewGroup)?.removeView(v); v.preview = false; Browser.adopt(t, p.from, back); v.apply(t.host) }
    fun holdMove(dx: Float, dy: Float) { ring?.takeIf { it.held }?.let { val o = it.sel; it.d = Offset(dx, dy); if (it.sel != o) buzz() }; peek?.takeIf { it.held }?.let { val o = it.side; it.dx = dx; it.dy = dy; if (it.side != o) buzz() } }
    fun holdUp() {
        ring?.takeIf { it.held }?.let { val s = it.sel; if (s < 0) it.held = false else { ring = null; Acts.run(Acts.ring()[s]) } }
        peek?.takeIf { it.held }?.let { val s = it.side; it.held = false; when (s) { "here" -> { val u = it.url; val f = it.from; closePreview(); f.load(u, how = "link") }; "tab" -> takePreview(true).also { toast(T("새 탭으로 열어 두었습니다", "Opened in a new tab")) } } }
    }
    /** 뒤로 단추가 닫을 것이 있는가 */
    fun back(): Boolean {
        when { asks.isNotEmpty() -> { val a = asks.last(); asks.remove(a); when (a) { is Ask.Js -> a.done(false, null); is Ask.Yes -> a.done(false); is Ask.Auth -> a.done(null, null); is Ask.Perm -> a.done(false, false); is Ask.File -> a.done(null); is Ask.App -> a.done(false, false); is Ask.Down -> a.done(false, ""); is Ask.Pick -> a.done(null); is Ask.Write -> a.done(null) } }
            full != null -> full?.cb?.onCustomViewHidden(); ring != null -> ring = null; peek != null -> closePreview(); image != null -> image = null; pick != null -> pick?.mode?.finish(); sheet != null -> sheet = null; compare.isNotEmpty() -> compare = emptyList(); inputOpen -> closeInput(); page != null -> page = pageParent(page!!); overOpen -> overview(false); Pins.picking != null -> Pins.picking = null; edit != null -> edit?.let { if (it.color) it.color = false else if (it.at != null) { it.op("drop"); it.at = null; it.r = null } else it.end() }
            find != null -> { find?.tab?.web?.clearMatches(); find = null }; Browser.cur?.reader == true -> { Browser.cur?.reader = false; Speak.stop() }; else -> return false }
        return true
    }
    val covered get() = asks.isNotEmpty() || full != null || ring != null || peek != null || image != null || pick != null || sheet != null || inputOpen || page != null || overOpen || edit != null || Pins.picking != null || find != null || Browser.cur?.reader == true
    private fun pageParent(p: String) = if (p == direct) null else if (p.startsWith("follow:")) "follows" else when (p) { "youtube", "theme", "practice", "ring", "lists", "sites", "scripts", "engines", "all", "about", "dev", "boxes" -> "settings"; else -> null }
}

/** 할 수 있는 일 한 표: 메뉴 · 빠른 메뉴 · 손짓 · 단축키 · 입력 판이 모두 이것을 씀 */
class Act(val id: String, val ko: String, val en: String, val icon: androidx.compose.ui.graphics.vector.ImageVector, val web: Boolean = false, val run: () -> Unit) { val name get() = T(ko, en) }
