// 화면 전체의 배치: 페이지 자리 · 막대(두 방식) · 그 위에 뜨는 것들의 차례
package com.namulabs.connet

import androidx.compose.animation.core.animateFloatAsState
import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyRow
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.outlined.*
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.geometry.Size
import androidx.compose.ui.graphics.*
import androidx.compose.ui.input.pointer.*
import androidx.compose.ui.layout.*
import androidx.compose.ui.platform.*
import androidx.compose.ui.semantics.*
import androidx.compose.ui.text.*
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.*
import androidx.compose.ui.viewinterop.AndroidView
import androidx.core.view.WindowCompat
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*
import kotlin.math.abs

val BAR = 58.dp

@Composable
fun Root(a: MainActivity) {
    val l = LocalLook.current; val d = LocalDensity.current; val conf = LocalConfiguration.current; Browser.changed
    if (!Opts.on("firstrun.done")) { Wizard(a); return }
    LaunchedEffect(Unit) { kotlinx.coroutines.delay(1200); while (Ui.asks.isNotEmpty() || NowBoot.showing) kotlinx.coroutines.delay(500); Ends.tell(a) { report(a) }; kotlinx.coroutines.delay(2800); Updater.quiet() }; UpdateDialog()
    val c = Browser.cur; val connet = Opts.str("style") == "connet"; val ltr = LocalLayoutDirection.current
    val sys = WindowInsets.systemBars.union(WindowInsets.displayCutout).asPaddingValues(); val top = sys.calculateTopPadding(); val nav = sys.calculateBottomPadding(); val left = sys.calculateLeftPadding(ltr); val right = sys.calculateRightPadding(ltr)
    val ime = with(d) { WindowInsets.ime.getBottom(d).toDp() }; val typing = ime > 80.dp && !Ui.inputOpen && Ui.page == null && Ui.sheet == null && Ui.asks.isEmpty(); val full = Ui.full
    val gest = WindowInsets.systemGestures.getLeft(d, ltr) > 0 && WindowInsets.systemGestures.getRight(d, ltr) > 0; SideEffect { Ui.stage?.sysBack = gest }
    val pos = Opts.str("bar.pos"); val side = connet && pos != "bottom" && conf.screenWidthDp >= 600; val low = conf.screenHeightDp < 480
    val tint = if (c != null && c.tint != 0 && Opts.on("page.tint") && !c.start && c.error == null && Ui.page == null && Ui.over.value < .5f && !Ui.barTop) Color(c.tint) else l.window
    SideEffect { WindowCompat.getInsetsController(a.window, a.window.decorView).isAppearanceLightStatusBars = tint.luminance() > .45f }
    // 막대는 위 또는 아래 한 곳. 내려 읽거나 페이지에 글을 쓰는 동안(글자판) 비켜 있고, 글자판이 올라오는 동안 페이지 아래 끝이 튀지 않게 둘 중 높은 쪽을 따름
    val normalTop = Ui.barTop; val strip = !connet && conf.screenWidthDp >= 720 && !low; val barH = (if (normalTop) 56.dp else BAR) + (if (strip) 44.dp else 0.dp); val gone by animateFloatAsState(if (Ui.barHide && Ui.find == null || typing && (!normalTop || low)) 1f else 0f, label = "bar"); val hide = barH * gone
    val find = if (Ui.find != null && !normalTop) BAR else 0.dp; val pt = top + if (normalTop) barH - hide else 0.dp; val pb = maxOf(nav + maxOf(if (side || normalTop) 0.dp else barH - hide, find), if (typing) ime + find else 0.dp); val sideL = if (side && pos == "left") 68.dp else 0.dp; val sideR = if (side && pos == "right") 68.dp else 0.dp

    Box(Modifier.fillMaxSize().background(l.window)) {
        val area = if (Floats.sys && Floats.stageW > 0) Modifier.wrapContentSize(Alignment.TopStart, true).padding(start = left + sideL, top = pt).size(with(d) { Floats.stageW.toDp() }, with(d) { Floats.stageH.toDp() }) else Modifier.fillMaxSize().padding(start = left + sideL, end = right + sideR, top = pt, bottom = pb)      // 앱 밖의 작은 창이 되는 동안 페이지 크기는 그대로
        Box(Modifier.fillMaxWidth().height(top + 1.dp).background(tint))
        if (Ui.over.value > 0f || Ui.overOpen) Overview(Modifier.fillMaxSize().padding(top = top, start = left, end = right), pt - top, sideL, with(d) { conf.screenWidthDp.dp - left - right - sideL - sideR })
        // 페이지: 한눈에 보기가 다 열리면 아래로 내려가 카드가 눌리게
        Box(area.zIndex(if (Ui.over.value >= .999f) -1f else 1f)) {
            AndroidView({ Stage(a).also { it.sync() } }, Modifier.fillMaxSize(), update = { Browser.cur; Browser.split; Browser.cur?.web; Browser.split?.web; it.sync() })
            if (Browser.split != null) SplitHandle()
            if (Ui.over.value < .5f) { if (c != null && c.start) StartPage(c) else if (c?.error != null) ErrorPage(c, c.error!!) else if (c?.reader == true) Reader.art?.let { ReaderView(c, it) }; Ui.edit?.let { if (it.tab === c) EditLayer(it) }; Pins.picking?.let { if (it === c) PinLayer(it) }; PullMark(Modifier.align(Alignment.TopCenter)); Refuse.said?.let { if (it.tab === c && c?.error == null && c?.reader != true) RefuseBar(it, Modifier.align(if (normalTop) Alignment.TopCenter else Alignment.BottomCenter)) } }
        }
        Box(Modifier.zIndex(2f).fillMaxSize()) {
            val barAlpha = (1 - Ui.over.value * 2.2f).coerceIn(0f, 1f)
            if ((barAlpha > 0f || !Ui.overOpen) && (gone < 1f || !typing)) Box(      // 끄는 중에 막대가 사라지면 손짓이 끊기므로 투명해져도 남겨 둠
                Modifier.fillMaxSize().graphicsLayer { alpha = barAlpha }) {
                if (connet) { if (side) SideBar(Modifier.align(if (pos == "left") Alignment.CenterStart else Alignment.CenterEnd).padding(top = top, bottom = nav, start = if (pos == "left") left else 0.dp, end = if (pos == "right") right else 0.dp)) else BottomBar(Modifier.align(Alignment.BottomCenter).offset(y = hide), nav, left, right, gone) }
                else NormalBar(Modifier.align(if (normalTop) Alignment.TopCenter else Alignment.BottomCenter).offset(y = if (normalTop) -hide else hide), normalTop, strip, top, nav, left, right, gone)
            }
            Box(Modifier.fillMaxSize().zIndex(if (Floats.sys) 20f else 0f)) { FloatView(left + sideL, maxOf(top, pt), right + sideR, maxOf(pb, ime)) }
            Ui.find?.let { FindBar(it, if (normalTop) Modifier.align(Alignment.TopCenter).padding(top = pt - 56.dp, start = left, end = right) else Modifier.align(Alignment.BottomCenter).padding(bottom = maxOf(nav, ime), start = left, end = right)) }
            if (Ui.inp.value > 0f || Ui.inputOpen) InputPanel(normalTop, top, nav)
            Ui.pick?.takeIf { !Ui.pickAway }?.let { SelectBar(it, pt, pb) }
            Ui.page?.let { p -> Box(Modifier.fillMaxSize().background(l.window)) { Pages(p, a) } }
            when (Ui.sheet) { "site" -> c?.let { SiteSheet(it) }; "menu" -> MenuSheet(); "addr" -> c?.let { AddrSheet(it) }; "tab" -> c?.let { SiteSheet(it) } }
            Ui.image?.let { ImageSheet(it) }; Ui.peek?.let { PeekView(it) }; Ui.ring?.let { RingView(it) }
            // 자리를 미리 만들어 둠: 전체 화면 그림은 신호를 받은 그 자리에서 붙어야 페이지가 화면이 꺼진 줄 알고 멈추지 않음
            AndroidView({ FullBox(it).apply { setBackgroundColor(-0x1000000) }.also { f -> Ui.fullHost = f } }, if (full != null) Modifier.fillMaxSize() else Modifier.size(0.dp), update = { f -> if (full != null && f.getChildAt(0) !== full.v) { f.removeAllViews(); (full.v.parent as? android.view.ViewGroup)?.removeView(full.v); f.addView(full.v, android.widget.FrameLayout.LayoutParams(-1, -1)) } })
            Ui.asks.lastOrNull()?.let { key(it) { AskView(it, a) } }
            ToastView(if (Ui.asks.isNotEmpty() || Ui.sheet != null) Modifier.align(Alignment.TopCenter).padding(top = top + 10.dp) else Modifier.align(Alignment.BottomCenter).padding(bottom = (if (Ui.overOpen) maxOf(nav, ime) + 128.dp else if (Ui.page != null) maxOf(nav, ime) + BAR else maxOf(pb, ime)) + 14.dp))
        }
    }
    DisposableEffect(full != null) { val w = WindowCompat.getInsetsController(a.window, a.window.decorView); if (full != null) { w.systemBarsBehavior = androidx.core.view.WindowInsetsControllerCompat.BEHAVIOR_SHOW_TRANSIENT_BARS_BY_SWIPE; w.hide(androidx.core.view.WindowInsetsCompat.Type.systemBars()); a.window.addFlags(android.view.WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON) } else { w.show(androidx.core.view.WindowInsetsCompat.Type.systemBars()); a.window.clearFlags(android.view.WindowManager.LayoutParams.FLAG_KEEP_SCREEN_ON) }; a.pipReady(); onDispose { } }
}

/** 전체 화면 동영상 자리. 작은 창이 되면 페이지 크기는 그대로 두고 그림만 줄여 보임 (크기가 바뀌면 전체 화면을 스스로 끝내고 멈추는 사이트가 있음) */
class FullBox(c: android.content.Context) : android.widget.FrameLayout(c) {
    private var fw = 0; private var fh = 0
    fun freeze(on: Boolean) { val c = getChildAt(0); if (on) { if (fw == 0 && c != null && c.width > 0) { fw = c.width; fh = c.height } } else if (fw != 0) { fw = 0; fh = 0; c?.apply { scaleX = 1f; scaleY = 1f; translationX = 0f; translationY = 0f }; requestLayout() } }
    override fun onViewRemoved(v: android.view.View) { super.onViewRemoved(v); v.scaleX = 1f; v.scaleY = 1f; v.translationX = 0f; v.translationY = 0f; fw = 0; fh = 0 }
    override fun onMeasure(w: Int, h: Int) { if (fw == 0) { super.onMeasure(w, h); return }; setMeasuredDimension(MeasureSpec.getSize(w), MeasureSpec.getSize(h)); getChildAt(0)?.measure(MeasureSpec.makeMeasureSpec(fw, MeasureSpec.EXACTLY), MeasureSpec.makeMeasureSpec(fh, MeasureSpec.EXACTLY)) }
    override fun onLayout(ch: Boolean, l: Int, t: Int, r: Int, b: Int) { if (fw == 0) { super.onLayout(ch, l, t, r, b); return }; val c = getChildAt(0) ?: return; c.layout(0, 0, fw, fh); val k = minOf((r - l) / fw.toFloat(), (b - t) / fh.toFloat()); c.pivotX = 0f; c.pivotY = 0f; c.scaleX = k; c.scaleY = k; c.translationX = (r - l - fw * k) / 2; c.translationY = (b - t - fh * k) / 2 }
}

// ── 막대의 손짓: 옆으로 = 옆 탭, 위로 = 입력 판 → 한눈에 보기, 누르고 있기 = 빠른 메뉴. 가벼운 누르기는 안쪽 단추가 받음 ──
/** pill: 누르고 있으면 주소 메뉴가 열리는 가로 자리(px). 손짓을 꺼도 이것은 됨 */
fun Modifier.barHands(up: Float = -1f, pill: FloatArray? = null) = pointerInput(up, pill) {
    awaitEachGesture {
        val e0 = awaitFirstDown(false, PointerEventPass.Initial); val p0 = e0.position; var m = ""; val vt = Speed(); var last = p0; val slop = viewConfiguration.touchSlop; val t0 = e0.uptimeMillis; vt.add(t0, p0); val on = Ui.practice != null || Opts.on("hand.on"); val menu = pill != null && p0.x >= pill[0] && p0.x < pill[1]; if (!on && !menu) return@awaitEachGesture; var lost = false
        while (true) {
            val ev = if (m == "") withTimeoutOrNull(maxOf(1L, 340 - (System.nanoTime() / 1_000_000 - start(t0)))) { awaitPointerEvent(PointerEventPass.Initial) } else awaitPointerEvent(PointerEventPass.Initial)
            if (ev == null) { if (!menu && !on) break; Ui.buzz(android.view.HapticFeedbackConstants.LONG_PRESS); if (menu) { m = "menu"; Ui.sheet = "addr"; continue }; m = "hold"; val o = Ui.barAt + p0; Ui.ring = Ring(o, true); continue }
            val c = ev.changes.firstOrNull { it.id == e0.id } ?: break; vt.add(c.uptimeMillis, c.position); last = c.position; val d = c.position - p0
            if (m == "" && d.getDistance() > slop * 1.2f) m = if (!on) "no" else if (abs(d.x) > abs(d.y)) (if (Opts.str("hand.barside") == "tabs") "side" else "no") else if (d.y * up > 0) (if (Opts.str("hand.barup") == "pull") "pull" else "no") else "no"
            if (!c.pressed) { lost = c.isConsumed; if (m != "" && m != "no") c.consume(); break }      // 이미 쓰인 떼기 = 시스템이 손가락을 가져감(홈으로 쓸어 올리기)
            when (m) { "side" -> { c.consume(); Ui.stage?.barDrag(d.x) }; "pull" -> { c.consume(); Ui.pull(d.y * up) }; "hold" -> { c.consume(); Ui.holdMove(d.x, d.y) }; "menu" -> c.consume() }
        }
        val v = vt.now(); val d = last - p0
        when (m) { "side" -> Ui.stage?.barEnd(v.x, !lost); "pull" -> if (lost) Ui.pullEnd(0f, 0f) else Ui.pullEnd(d.y * up, v.y * up); "hold" -> if (lost) Ui.ring = null else Ui.holdUp() }
    }
}
/** 마지막 0.1초 동안 움직인 빠르기 (px/초). 곡선 맞추기 방식은 화면이 잠깐 밀리면 방향까지 거꾸로 나와 쓰지 않음 */
internal class Speed { private val l = ArrayDeque<Pair<Long, Offset>>(); fun add(t: Long, p: Offset) { l.addLast(t to p); while (l.size > 2 && t - l.first().first > 100) l.removeFirst() }; fun now(): Offset { if (l.size < 2) return Offset.Zero; val a = l.first(); val b = l.last(); val dt = maxOf(b.first - a.first, 8L); return (b.second - a.second) * (1000f / dt) } }
private fun start(uptime: Long) = uptime + (System.nanoTime() / 1_000_000 - android.os.SystemClock.uptimeMillis())

/** 임시 탭의 남은 시간. 마지막 1분은 초로 */
@Composable
fun tempLeft(t: Tab): String { val s by produceState(0L, t.until) { while (true) { value = (t.until - System.currentTimeMillis() + 999) / 1000; kotlinx.coroutines.delay(if (value < 90) 1000 else 10000) } }; val n = s.coerceAtLeast(0); return if (n < 60) T("${n}초 뒤 닫힘", "closes in $n s") else if (n < 3600) T("${(n + 59) / 60}분 뒤 닫힘", "closes in ${(n + 59) / 60} min") else T("${n / 3600}시간 ${n % 3600 / 60}분 뒤 닫힘", "closes in ${n / 3600} h ${n % 3600 / 60} min") }
@Composable
private fun HostText(t: Tab, m: Modifier, size: Int = 15, center: Boolean = true) {
    if (t.riskMark) Column(m, horizontalAlignment = if (center) Alignment.CenterHorizontally else Alignment.Start) { Text(if (t.riskKept) T("신뢰하는 사이트", "Trusted site") else T("안전하지 않음", "Not secure"), color = LocalLook.current.let { if (t.riskKept) it.trust else it.danger }, fontSize = 11.sp, lineHeight = 13.sp, fontWeight = FontWeight.SemiBold, maxLines = 1); HostLine(t, Modifier, 14, center) }
    else if (t.mode == Mode.TEMP && t.until > 0) Column(m, horizontalAlignment = if (center) Alignment.CenterHorizontally else Alignment.Start) { Text(T("임시 · ", "Temporary · ") + tempLeft(t), color = LocalLook.current.sub, fontSize = 11.sp, lineHeight = 13.sp, maxLines = 1); HostLine(t, Modifier, 14, center) } else HostLine(t, m, size, center)
}
@Composable
private fun HostLine(t: Tab, m: Modifier, size: Int, center: Boolean) {
    val l = LocalLook.current; val tm = rememberTextMeasurer(); val host = if (t.url.startsWith("view-source:")) Urls.host(t.url.removePrefix("view-source:")) else Urls.host(t.addr); val shown = if (host == Yt.HOST) T("간단 재생기", "Simple player") else remember(host) { Urls.safeIdn(host) }
    BoxWithConstraints(m, if (center) Alignment.Center else Alignment.CenterStart) { val w = constraints.maxWidth; val st = TextStyle(fontSize = size.sp, fontWeight = FontWeight.Medium); val s = remember(shown, w) { fitHost(shown) { tm.measure(it, st, maxLines = 1, softWrap = false).size.width <= w } }
        val site = com.namulabs.connet.filter.Psl.site(shown); val i = if (s.endsWith(site)) s.length - site.length else 0
        Text(buildAnnotatedString { withStyle(SpanStyle(color = l.sub)) { append(s.substring(0, i)) }; withStyle(SpanStyle(color = l.text)) { append(s.substring(i)) } }, style = st, maxLines = 1, softWrap = false, modifier = Modifier.semantics { contentDescription = T("주소: ", "Address: ") + shown }) }
}
@Composable
private fun LockIcon(t: Tab, m: Modifier = Modifier) { val l = LocalLook.current; val u = t.addr; val bad = t.aim.isEmpty() && t.error?.kind in setOf("ssl", "danger", "http") || t.riskMark || u.startsWith("http://"); val tr = t.riskKept; val off = !t.cfg.on
    IconBtn(if (t.start) Icons.Outlined.Search else if (tr) Icons.Outlined.Person else if (bad) Icons.Outlined.NoEncryption else if (off) Icons.Outlined.RemoveModerator else Icons.Outlined.Shield, if (tr) T("신뢰하는 사이트. 사이트 정보", "Trusted site. Site info") else if (t.riskMark || t.error?.kind == "ssl") T("안전하지 않음. 사이트 정보", "Not secure. Site info") else if (bad) T("암호화되지 않은 연결. 사이트 정보", "Not encrypted. Site info") else T("사이트 정보 · 막은 것 ${t.blocked}개", "Site info, ${t.blocked} blocked"), m, size = 44.dp, tint = if (tr) l.trust else if (bad) l.danger else l.sub) { if (t.start) Ui.openInput() else Ui.sheet = "site" } }

/** ConNet 방식: 지금 탭의 자리가 곧 주소이고, 양옆에 이웃한 탭 */
@Composable
fun BottomBar(m: Modifier, nav: Dp, left: Dp, right: Dp, gone: Float = 0f) {
    val l = LocalLook.current; val cur = Browser.cur ?: return; val tabs = Browser.tabs; val i = tabs.indexOf(cur)
    BoxWithConstraints(m.fillMaxWidth().background(l.surface).drawBehind { drawRect(l.line, size = Size(size.width, 1.dp.toPx())) }.onGloballyPositioned { Ui.barAt = it.positionInWindow() }.barHands().padding(start = left, end = right, bottom = nav).height(BAR)) {
        val bn = barBtns(cur, ((maxWidth - 88.dp - 12.dp - 150.dp) / 42.dp).toInt()); val room = maxWidth - 88.dp - 12.dp - 42.dp * bn.size; val n = ((room - 188.dp) / 44.dp).toInt().coerceIn(0, 14); val nl = minOf(i, maxOf(n / 2, n - (tabs.size - 1 - i))); val nr = minOf(tabs.size - 1 - i, n - nl)
        Row(Modifier.fillMaxSize().graphicsLayer { alpha = 1 - gone }.padding(start = 6.dp, end = 4.dp), verticalAlignment = Alignment.CenterVertically) {
            for (k in i - nl until i) MiniTab(tabs[k]); CurrentTab(cur, Modifier.weight(1f)); for (k in i + 1..i + nr) MiniTab(tabs[k])
            BarBtns(cur, bn); CountBtn(); IconBtn(Icons.Outlined.MoreHoriz, T("메뉴", "Menu"), size = 44.dp) { Ui.sheet = "menu" }
        }
    }
}
/** 막대의 단추: 고른 것 가운데 지금 쓸 수 있는 것. 좁으면 홈 · 앞으로 · 뒤로 · 새로 고침 차례로 접음 */
private fun barBtns(t: Tab, max: Int, skip: Set<String> = emptySet()): List<String> { val on = Opts.words("bar.btns"); val l = listOf("back", "forward", "reload", "home").filter { it in on && it !in skip && (it != "forward" || t.canForward) }.toMutableList(); for (k in listOf("home", "forward", "back", "reload")) if (l.size > maxOf(0, max)) l.remove(k); return l }
@Composable
private fun BarBtns(t: Tab, l: List<String>) { for (k in l) when (k) { "back" -> IconBtn(Icons.AutoMirrored.Outlined.ArrowBack, T("뒤로", "Back"), size = 42.dp, enabled = t.canBack || Browser.tab(t.parent) != null) { Acts.run("back") }; "forward" -> IconBtn(Icons.AutoMirrored.Outlined.ArrowForward, T("앞으로", "Forward"), size = 42.dp) { Acts.run("forward") }; "reload" -> IconBtn(if (t.progress < 100) Icons.Outlined.Close else Icons.Outlined.Refresh, if (t.progress < 100) T("멈춤", "Stop") else T("새로 고침", "Reload"), size = 42.dp, enabled = !t.start) { Acts.run("reload") }; "home" -> IconBtn(Icons.Outlined.Home, T("홈", "Home"), size = 42.dp) { Acts.run("home") } } }
/** 당겨서 새로 고침: 끝까지 당기면 채워짐 */
@Composable
fun PullMark(m: Modifier) { val l = LocalLook.current; val p = Ui.pull; if (p <= 0f) return; val on = p >= 1f; Box(m.offset(y = 14.dp + 46.dp * minOf(p, 1f)).size(44.dp).shadow(6.dp, CircleShape).background(if (on) l.accent else l.surface, CircleShape).semantics { contentDescription = if (on) T("놓으면 새로 고침", "Release to reload") else T("당겨서 새로 고침", "Pull to reload") }, Alignment.Center) { Icon(Icons.Outlined.Refresh, null, Modifier.size(24.dp).graphicsLayer { rotationZ = p * 270f; alpha = .4f + .6f * minOf(p, 1f) }, tint = if (on) l.onAccent else l.text) } }
@Composable
private fun CurrentTab(t: Tab, m: Modifier) { val l = LocalLook.current; val g = Browser.group(t.group)
    val p by animateFloatAsState(if (t.progress < 100) t.progress / 100f else 0f, label = "p")
    Row(m.padding(horizontal = 3.dp).height(44.dp).clip(RoundedCornerShape(13.dp)).background(if (t.hidden) l.text.copy(alpha = .10f) else l.surface2).drawBehind { if (p > 0) drawRect(l.accent.copy(alpha = .22f), size = Size(size.width * p, size.height)); if (g != null) drawRect(Color(0xFF000000.toInt() or g.color), Offset(0f, size.height - 2.5.dp.toPx()), Size(size.width, 2.5.dp.toPx())) }.clickable(onClickLabel = T("주소와 검색 열기", "Open address and search")) { Ui.openInput() }, verticalAlignment = Alignment.CenterVertically) {
        LockIcon(t); if (t.start) Txt(T("검색 · 주소", "Search or address"), Modifier.weight(1f), 15, l.sub, lines = 1) else HostText(t, Modifier.weight(1f))
        Box(Modifier.width(38.dp), Alignment.Center) { if (t.sound || t.muted) Icon(if (t.muted) Icons.AutoMirrored.Outlined.VolumeOff else Icons.AutoMirrored.Outlined.VolumeUp, T("소리 끄기 / 켜기", "Mute or unmute"), Modifier.size(36.dp).clip(CircleShape).clickable { Acts.run("mute") }.padding(8.dp), tint = l.accent) else if (t.mode != Mode.NORMAL) Icon(if (t.mode == Mode.TEMP) Icons.Outlined.Timer else Icons.Outlined.VisibilityOff, if (t.mode == Mode.TEMP) T("임시 탭", "Temporary tab") else T("개인 탭", "Private tab"), Modifier.size(18.dp), tint = l.sub) else if (Opts.on("bar.numbers") && t.blocked > 0) Txt(if (t.blocked > 999) "999+" else t.blocked.toString(), size = 12, color = l.sub, lines = 1) }
    }
}
@Composable
private fun MiniTab(t: Tab) { val l = LocalLook.current; val g = Browser.group(t.group)
    Box(Modifier.size(44.dp).clip(RoundedCornerShape(13.dp)).clickable { Browser.select(t) }.semantics { contentDescription = T("탭: ", "Tab: ") + t.name }.drawBehind { if (g != null) drawRect(Color(0xFF000000.toInt() or g.color), Offset(10.dp.toPx(), size.height - 5.dp.toPx()), Size(size.width - 20.dp.toPx(), 2.5.dp.toPx())) }.alpha(if (t.web == null || t.resting) .55f else 1f), Alignment.Center) { SiteIcon(t.host, t.icon, 22.dp, t.mode); if (t.sound) Box(Modifier.align(Alignment.TopEnd).padding(7.dp).size(7.dp).background(l.accent, CircleShape)) } }
@Composable
private fun CountBtn() { val l = LocalLook.current; val n = Browser.tabs.size; Box(Modifier.size(44.dp).clip(RoundedCornerShape(12.dp)).clickable { Ui.overview(true) }.semantics { contentDescription = T("한눈에 보기, 탭 ${n}개", "Overview, $n tabs") }, Alignment.Center) { Box(Modifier.height(24.dp).widthIn(min = 24.dp).border(1.7.dp, l.text, RoundedCornerShape(7.dp)).padding(horizontal = 4.dp), Alignment.Center) { Text(if (n > 99) "99+" else n.toString(), color = l.text, fontSize = 12.sp, lineHeight = 14.sp, fontWeight = FontWeight.Bold) } } }

/** 태블릿에서 막대를 옆에 둘 때 */
@Composable
fun SideBar(m: Modifier) { val l = LocalLook.current; val cur = Browser.cur ?: return
    Column(m.fillMaxHeight().width(68.dp).background(l.surface).onGloballyPositioned { Ui.barAt = it.positionInWindow() }.padding(vertical = 6.dp), horizontalAlignment = Alignment.CenterHorizontally) {
        CountBtn(); IconBtn(Icons.Outlined.Add, T("새 탭", "New tab")) { Browser.newTab() }; val st = rememberScrollState()
        Column(Modifier.weight(1f).verticalScroll(st), Arrangement.spacedBy(2.dp), Alignment.CenterHorizontally) { for (t in Browser.tabs) if (t === cur) Box(Modifier.size(50.dp).clip(RoundedCornerShape(13.dp)).background(l.marker).clickable { Ui.openInput() }.semantics { contentDescription = T("지금 탭: ", "Current tab: ") + t.name }, Alignment.Center) { SiteIcon(t.host, t.icon, 24.dp, t.mode) } else MiniTab(t) }
        LockIcon(cur); Text(Urls.site(cur.url).let { if (it.length > 11) "…" + it.takeLast(10) else it }, color = l.text, fontSize = 10.sp, lineHeight = 13.sp, maxLines = 1); IconBtn(Icons.AutoMirrored.Outlined.ArrowBack, T("뒤로", "Back"), enabled = cur.canBack) { Acts.run("back") }; IconBtn(Icons.Outlined.Search, T("주소 · 검색", "Address and search")) { Ui.openInput() }; IconBtn(Icons.Outlined.MoreHoriz, T("메뉴", "Menu")) { Ui.sheet = "menu" }
    } }

/** 일반 방식: 위(또는 아래)에 주소 표시줄, 넓은 화면은 탭 줄까지 */
@Composable
fun NormalBar(m: Modifier, atTop: Boolean, strip: Boolean, top: Dp, nav: Dp, left: Dp, right: Dp, gone: Float = 0f) {
    val l = LocalLook.current; val t = Browser.cur ?: return; val wide = LocalConfiguration.current.screenWidthDp >= 600; val pill = remember { FloatArray(2) }
    Column(m.fillMaxWidth().background(l.surface).drawBehind { drawRect(l.line, Offset(0f, if (atTop) size.height - 1.dp.toPx() else 0f), Size(size.width, 1.dp.toPx())) }.padding(top = if (atTop) top else 0.dp, bottom = if (atTop) 0.dp else nav, start = left, end = right).graphicsLayer { alpha = 1 - gone }) {      // 비켜 있는 동안 시계 · 홈 줄 뒤로 비치지 않게
        if (strip) TabStrip()
        Row(Modifier.fillMaxWidth().height(if (atTop) 56.dp else BAR).onGloballyPositioned { Ui.barAt = it.positionInWindow() }.barHands(if (atTop) 1f else -1f, pill).padding(horizontal = 4.dp), verticalAlignment = Alignment.CenterVertically) {
            IconBtn(Icons.AutoMirrored.Outlined.ArrowBack, T("뒤로", "Back"), size = 44.dp, enabled = t.canBack || Browser.tab(t.parent) != null) { Acts.run("back") }; BarBtns(t, barBtns(t, ((LocalConfiguration.current.screenWidthDp - 44 - 88 - 150) / 42), setOf("back")))
            val p by animateFloatAsState(if (t.progress < 100) t.progress / 100f else 0f, label = "p")
            Row(Modifier.weight(1f).onGloballyPositioned { val x = it.positionInParent().x; pill[0] = x; pill[1] = x + it.size.width }.semantics { onLongClick(T("주소 메뉴", "Address menu")) { Ui.sheet = "addr"; true } }.padding(horizontal = 3.dp).height(44.dp).clip(RoundedCornerShape(22.dp)).background(if (t.hidden) l.text.copy(alpha = .10f) else l.surface2).drawBehind { if (p > 0) drawRect(l.accent, Offset(0f, size.height - 3.dp.toPx()), Size(size.width * p, 3.dp.toPx())) }.clickable { Ui.openInput() }, verticalAlignment = Alignment.CenterVertically) { LockIcon(t); if (t.start) Txt(T("검색하거나 주소 입력", "Search or enter address"), Modifier.weight(1f), 15, l.sub, lines = 1) else HostText(t, Modifier.weight(1f), center = false); if (t.sound || t.muted) IconBtn(if (t.muted) Icons.AutoMirrored.Outlined.VolumeOff else Icons.AutoMirrored.Outlined.VolumeUp, T("소리 끄기 / 켜기", "Mute or unmute"), size = 40.dp, tint = l.accent) { Acts.run("mute") } else if (t.hidden) Icon(Icons.Outlined.VisibilityOff, T("개인 탭", "Private tab"), Modifier.padding(end = 12.dp).size(18.dp), tint = l.sub) }
            CountBtn(); IconBtn(Icons.Outlined.MoreVert, T("메뉴", "Menu"), size = 44.dp) { Ui.sheet = "menu" }
        }
    }
}
@Composable
private fun TabStrip() { val l = LocalLook.current; val st = rememberLazyListState(); val i = Browser.tabs.indexOf(Browser.cur); LaunchedEffect(i) { if (i >= 0) st.animateScrollToItem(maxOf(0, i - 1)) }
    LazyRow(Modifier.fillMaxWidth().height(44.dp).padding(horizontal = 6.dp), st, verticalAlignment = Alignment.CenterVertically) { itemsIndexed(Browser.tabs, key = { _, t -> t.id }) { _, t -> val on = t === Browser.cur; val g = Browser.group(t.group)
        Row(Modifier.padding(end = 3.dp, top = 4.dp).width(188.dp).height(40.dp).clip(RoundedCornerShape(topStart = 11.dp, topEnd = 11.dp)).background(if (on) l.surface2 else Color.Transparent).drawBehind { if (g != null) drawRect(Color(0xFF000000.toInt() or g.color), size = Size(size.width, 2.5.dp.toPx())) }.clickable { Browser.select(t) }.padding(start = 10.dp), Arrangement.spacedBy(8.dp), Alignment.CenterVertically) { SiteIcon(t.host, t.icon, 18.dp, t.mode); Txt(t.name, Modifier.weight(1f).alpha(if (t.web == null || t.resting) .6f else 1f), 13, lines = 1); IconBtn(Icons.Outlined.Close, T("탭 닫기", "Close tab"), size = 36.dp, tint = l.sub) { Browser.close(t) } } }
        item { IconBtn(Icons.Outlined.Add, T("새 탭", "New tab"), size = 40.dp) { Browser.newTab() } } } }

@Composable
private fun BoxScope.SplitHandle() { val l = LocalLook.current; val s = Ui.stage; var r by remember { mutableFloatStateOf(s?.ratio ?: .5f) }
    BoxWithConstraints(Modifier.fillMaxSize()) { val wide = maxWidth > maxHeight; val k = if (wide) constraints.maxWidth else constraints.maxHeight
        // 막대가 가리키는 쪽: 위에 가는 줄
        val second = s?.flip == true; Box((if (wide) Modifier.width(maxWidth * (if (second) 1 - r else r)).offset(x = if (second) maxWidth * r else 0.dp) else Modifier.fillMaxWidth().offset(y = if (second) maxHeight * r else 0.dp)).height(3.dp).background(l.accent))
        Box((if (wide) Modifier.fillMaxHeight().width(28.dp).offset(x = maxWidth * r - 14.dp) else Modifier.fillMaxWidth().height(28.dp).offset(y = maxHeight * r - 14.dp)).draggable(rememberDraggableState { d -> r = (r + d / k).coerceIn(.2f, .8f); s?.split(r) }, if (wide) Orientation.Horizontal else Orientation.Vertical).semantics { contentDescription = T("두 페이지의 크기 조절", "Resize split view") }, Alignment.Center) { Box((if (wide) Modifier.size(5.dp, 46.dp) else Modifier.size(46.dp, 5.dp)).background(l.ctl, CircleShape)) } } }

@Composable
fun ToastView(m: Modifier) { val l = LocalLook.current; val t = Ui.toast ?: return
    Row(m.zIndex(9f).padding(horizontal = 14.dp).widthIn(max = 520.dp).shadow(10.dp, RoundedCornerShape(13.dp)).clip(RoundedCornerShape(13.dp)).background(l.text).heightIn(min = 46.dp).padding(start = 16.dp, end = if (t.act == null) 16.dp else 4.dp).semantics { liveRegion = LiveRegionMode.Polite }, Arrangement.spacedBy(8.dp), Alignment.CenterVertically) { Txt(t.text, Modifier.weight(1f, false).padding(vertical = 11.dp), 14, l.window, lines = 3); if (t.no != null) Text(t.no, Modifier.clip(RoundedCornerShape(9.dp)).clickable { Ui.toastGone(); t.off?.invoke() }.padding(horizontal = 12.dp, vertical = 13.dp), color = l.window, fontSize = 14.sp); if (t.act != null) Text(t.act, Modifier.clip(RoundedCornerShape(9.dp)).clickable { Ui.toastGone(); t.run?.invoke() }.padding(horizontal = 14.dp, vertical = 13.dp), color = l.window, fontSize = 14.sp, fontWeight = FontWeight.Bold) } }
