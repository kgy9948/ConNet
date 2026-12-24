// 한눈에 보기: 페이지가 물러나 카드가 되고, 카드를 옮겨 차례 · 그룹 · 나란히 보기를 정함
package com.namulabs.connet

import androidx.compose.animation.core.*
import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.BasicTextField
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.*
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.semantics.*
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.unit.*
import com.namulabs.theme.*
import kotlinx.coroutines.launch
import kotlin.math.roundToInt

class Cell(val tab: Tab?, val group: Group?, val x: Float, val y: Float, val w: Float, val h: Float)
/** 카드 자리 계산 (dp): 그룹은 이름 줄 + 그 탭들. 손짓과 그리기가 같은 계산을 써서 페이지가 제자리로 들어감 */
object OverLayout {
    const val HEAD = 34f; const val GAP = 10f
    fun cols(w: Float, list: Boolean) = if (list) maxOf(1, (w / 380).toInt()) else maxOf(2, (w / 210).toInt())
    fun make(tabs: List<Tab>, groups: List<Group>, w: Float, ratio: Float, list: Boolean, folded: (Group) -> Boolean = { it.folded }): Pair<List<Cell>, Float> {
        val n = cols(w, list); val cw = (w - GAP * (n + 1)) / n; val ch = if (list) 60f else HEAD + cw * ratio; val out = ArrayList<Cell>(); var y = GAP; var k = 0; val done = HashSet<String>()
        fun line() { if (k > 0) { y += ch + GAP; k = 0 } }; fun put(t: Tab) { out.add(Cell(t, null, GAP + k * (cw + GAP), y, cw, ch)); if (++k == n) line() }
        for (t in tabs) { val g = groups.find { it.id == t.group }; if (g == null) { put(t); continue }; if (!done.add(g.id)) continue; line(); out.add(Cell(null, g, GAP, y, w - GAP * 2, 40f)); y += 44; if (!folded(g)) { for (x in tabs) if (x.group == g.id) put(x); line() }; y += 4 }
        line(); return out to y
    }
}

@Composable
fun Overview(m: Modifier, pageTop: Dp, pageLeft: Dp, pageW: Dp) {
    val l = LocalLook.current; val d = LocalDensity.current; var q by remember { mutableStateOf("") }; val list = Opts.str("over.view") == "list"; val sc = rememberScrollState(); val scope = rememberCoroutineScope(); Browser.changed
    BoxWithConstraints(m.background(l.window)) {
        val w = maxWidth.value; val stage = Ui.stage; val pr = if (stage != null && stage.width > 0) (stage.height / stage.width.toFloat()).coerceIn(.5f, 1.45f) else 1.35f; val tabs = Browser.tabs.filter { q.isBlank() || it.name.contains(q, true) || it.url.contains(q, true) }
        val (cells, total) = remember(tabs.map { it.id + it.group }, Browser.groups.map { it.folded }, w, pr, list) { OverLayout.make(tabs, Browser.groups, w, pr, list) }; val foot = 128f; val cur = cells.find { it.tab === Browser.cur }; val px = d.density; val vh = maxHeight.value
        // 처음 열 때 지금 탭이 보이는 자리로
        var placed by remember { mutableStateOf(false) }; if (!placed && cur != null) LaunchedEffect(Unit) { sc.scrollTo(((cur.y - (vh - foot - cur.h) / 2) * px).toInt().coerceAtLeast(0)); placed = true }
        val p = Ui.over.value
        SideEffect { if (stage != null) { if (cur == null || list) stage.toward(p, stage.width * .1f, stage.height * .1f, stage.width * .8f, stage.height * .8f) else { val sy = if (placed) sc.value.toFloat() else ((cur.y - (vh - foot - cur.h) / 2) * px).coerceIn(0f, maxOf(0f, (total + foot - vh) * px)); stage.toward(p, (cur.x - pageLeft.value) * px, (cur.y + OverLayout.HEAD - pageTop.value) * px - sy, cur.w * px, (cur.h - OverLayout.HEAD) * px) } } }
        DisposableEffect(Unit) { onDispose { Ui.stage?.toward(0f, 0f, 0f, 1f, 1f) } }
        // 옮기기
        var drag by remember { mutableStateOf<Tab?>(null) }; var at by remember { mutableStateOf(Offset.Zero) }; var grab by remember { mutableStateOf(Offset.Zero) }; var act by remember { mutableStateOf("") }; var over by remember { mutableStateOf<Cell?>(null) }
        fun hover() { val c = cells.find { it.tab != null && it.tab !== drag && at.x / px in it.x - 5..it.x + it.w + 5 && (at.y + sc.value) / px in it.y - 5..it.y + it.h + 5 }; over = c; val bottom = at.y / px > vh - foot; act = when { bottom -> when ((at.x / px / w * 3).toInt()) { 0 -> "pair"; 1 -> "out"; else -> "close" }; c == null -> cells.find { it.group != null && (at.y + sc.value) / px in it.y..it.y + it.h }?.let { over = it; "into" } ?: ""; else -> { val f = (at.x / px - c.x) / c.w; if (list) { val g = ((at.y + sc.value) / px - c.y) / c.h; if (g < .28f) "before" else if (g > .72f) "after" else "group" } else if (f < .26f) "before" else if (f > .74f) "after" else "group" } } }
        fun drop() { val t = drag ?: return; val o = over; drag = null; when (act) { "pair" -> { val c = Browser.cur; if (c != null && c !== t) { Browser.pair(c, t); Ui.overview(false) } else Ui.toast(T("다른 탭을 끌어다 놓으세요", "Drop another tab here")) }; "out" -> if (t.group.isNotEmpty()) { t.group = ""; Browser.move(t, Browser.tabs.size) }; "close" -> Browser.close(t); "group" -> o?.tab?.let { Browser.together(t, it) }; "into" -> o?.group?.let { g -> Browser.tabs.lastOrNull { it.group == g.id && it !== t }?.let { x -> t.group = g.id; Browser.move(t, Browser.tabs.indexOf(x) + if (Browser.tabs.indexOf(t) < Browser.tabs.indexOf(x)) 0 else 1) } }; "before", "after" -> o?.tab?.let { x -> t.group = x.group; val a = Browser.tabs.indexOf(t); var b = Browser.tabs.indexOf(x) + if (act == "after") 1 else 0; if (a < b) b--; Browser.move(t, b) } }; act = ""; over = null; if (!list) Ui.buzz() }
        val show = ((p - .25f) / .75f).coerceIn(0f, 1f)
        Box(Modifier.fillMaxSize().pointerInput(cells) { dragAfterHold(onDragStart = { o -> val c = cells.find { it.tab != null && o.x / px in it.x..it.x + it.w && (o.y + sc.value) / px in it.y..it.y + it.h }; if (c != null) { drag = c.tab; at = o; grab = Offset(o.x - c.x * px, o.y + sc.value - c.y * px); Ui.buzz(android.view.HapticFeedbackConstants.LONG_PRESS); hover() } }, onDragEnd = { drop() }, onDragCancel = { drag = null; act = "" }) { dd -> if (drag != null) { at += dd; hover(); val e = 70 * px; if (at.y < e) scope.launch { sc.scrollBy(-14 * px) } else if (at.y / px > vh - foot - 60 && at.y / px < vh - foot) scope.launch { sc.scrollBy(14 * px) } } } }.verticalScroll(sc)) {
            Box(Modifier.fillMaxWidth().height((total + foot).coerceAtLeast(vh).dp)) {
                val y0 = sc.value / px - 300; val y1 = y0 + vh + 600
                for (c in cells) if (c.y + c.h > y0 && c.y < y1) key(c.tab?.id ?: ("g" + c.group!!.id)) {
                    val ax by animateFloatAsState(c.x, spring(1f, 500f), label = "x"); val ay by animateFloatAsState(c.y, spring(1f, 500f), label = "y")
                    Box(Modifier.offset(ax.dp, ay.dp).size(c.w.dp, c.h.dp).graphicsLayer { alpha = if (c.tab != null && c.tab === drag) .25f else show; if (c.tab !== Browser.cur) { val k = .92f + .08f * show; scaleX = k; scaleY = k } }) {
                        if (c.group != null) GroupHead(c.group, act == "into" && over === c) else if (list) ListCard(c.tab!!) else Card(c.tab!!, c === cur && p < .999f)
                        if (over === c && drag != null && c.tab != null) when (act) { "group" -> Box(Modifier.fillMaxSize().border(3.dp, l.accent, RoundedCornerShape(15.dp)).background(l.accent.copy(alpha = .16f), RoundedCornerShape(15.dp)), Alignment.Center) { Box(Modifier.background(l.surface, RoundedCornerShape(9.dp)).padding(horizontal = 10.dp, vertical = 5.dp)) { Txt(T("그룹으로", "Group"), size = 13) } }; "before", "after" -> Box(Modifier.align(if (list) (if (act == "before") Alignment.TopCenter else Alignment.BottomCenter) else if (act == "before") Alignment.CenterStart else Alignment.CenterEnd).then(if (list) Modifier.fillMaxWidth().height(4.dp) else Modifier.fillMaxHeight().width(4.dp)).background(l.accent, CircleShape)) }
                    }
                }
                if (cells.isEmpty()) Sub(T("맞는 탭이 없습니다.", "No matching tabs."), Modifier.align(Alignment.TopCenter).padding(top = 60.dp))
            }
        }
        drag?.let { t -> val c = cells.find { it.tab === t }; if (c != null) Box(Modifier.offset { IntOffset((at.x - grab.x).roundToInt(), (at.y - grab.y).roundToInt()) }.size(c.w.dp, c.h.dp).graphicsLayer { scaleX = .94f; scaleY = .94f; alpha = .94f }.shadow(18.dp, RoundedCornerShape(15.dp))) { if (list) ListCard(t) else Card(t, false) } }
        // 아래: 찾기 + 할 일 (엄지 자리). 옮기는 동안은 놓을 자리로 바뀜
        Column(Modifier.align(Alignment.BottomCenter).fillMaxWidth().graphicsLayer { alpha = show; translationY = (1 - show) * 60 * density }.background(Brush.verticalGradient(0f to l.window.copy(alpha = 0f), .16f to l.window, 1f to l.window)).padding(top = 18.dp).imePadding().navigationBarsPadding().padding(horizontal = 10.dp, vertical = 6.dp), horizontalAlignment = Alignment.CenterHorizontally) {
            if (drag != null) Row(Modifier.widthIn(max = 640.dp).fillMaxWidth().height(96.dp), Arrangement.spacedBy(8.dp)) { for ((k, n, i) in listOf(Triple("pair", T("지금 탭과 나란히", "Side by side"), Icons.Outlined.VerticalSplit), Triple("out", T("그룹에서 빼기", "Out of group"), Icons.Outlined.FolderOff), Triple("close", T("닫기", "Close"), Icons.Outlined.Close))) Column(Modifier.weight(1f).fillMaxHeight().clip(RoundedCornerShape(15.dp)).background(if (act == k) l.marker else l.surface).border(1.5.dp, if (act == k) l.accent else l.line, RoundedCornerShape(15.dp)), Arrangement.Center, Alignment.CenterHorizontally) { Icon(i, null, tint = l.text); Spacer(Modifier.height(5.dp)); Txt(n, size = 13) } }
            else { Row(Modifier.widthIn(max = 640.dp).fillMaxWidth().height(48.dp).clip(RoundedCornerShape(14.dp)).background(l.surface).border(1.dp, l.line, RoundedCornerShape(14.dp)), verticalAlignment = Alignment.CenterVertically) { Icon(Icons.Outlined.Search, null, Modifier.padding(start = 13.dp, end = 10.dp).size(20.dp), tint = l.sub); Box(Modifier.weight(1f)) { if (q.isEmpty()) Sub(T("열린 탭 찾기", "Search open tabs")); BasicTextField(q, { q = it }, Modifier.fillMaxWidth().semantics { contentDescription = T("열린 탭 찾기", "Search open tabs") }, textStyle = TextStyle(l.text, 15.sp), singleLine = true, cursorBrush = SolidColor(l.accent)) }; if (q.isNotEmpty()) IconBtn(Icons.Outlined.Close, T("지우기", "Clear"), size = 44.dp) { q = "" }; Sub(T("탭 ${Browser.tabs.size} · 쉬는 탭 ${Browser.resting}", "${Browser.tabs.size} tabs · ${Browser.resting} resting"), Modifier.padding(end = 13.dp), 1) }
                Row(Modifier.widthIn(max = 640.dp).fillMaxWidth().padding(top = 4.dp), Arrangement.SpaceBetween, Alignment.CenterVertically) {
                    IconBtn(if (list) Icons.Outlined.GridView else Icons.Outlined.ViewAgenda, if (list) T("그림으로 보기", "Show as cards") else T("목록으로 보기", "Show as list")) { Opts.set("over.view", if (list) "cards" else "list") }; IconBtn(Icons.Outlined.VisibilityOff, T("개인 탭", "Private tab")) { Ui.overview(false); Browser.newTab(Mode.PRIVATE) }
                    Row(Modifier.height(48.dp).clip(RoundedCornerShape(15.dp)).background(l.fill).clickable { Ui.overview(false); Browser.newTab() }.padding(horizontal = 20.dp), Arrangement.spacedBy(7.dp), Alignment.CenterVertically) { Icon(Icons.Outlined.Add, null, Modifier.size(20.dp), tint = l.onAccent); Txt(T("새 탭", "New tab"), size = 15, color = l.onAccent, bold = true, lines = 1) }
                    IconBtn(Icons.Outlined.Timer, T("임시 탭", "Temporary tab")) { Ui.overview(false); Browser.newTab(Mode.TEMP) }; IconBtn(Icons.Outlined.DeleteSweep, T("탭 모두 닫기", "Close all tabs")) { val n = tabs.filter { !it.pinned }; if (n.size > 1 && Opts.on("confirm.closemany")) Ui.ask(Ask.Yes(null, T("탭 ${n.size}개를 닫을까요?", "Close ${n.size} tabs?"), T("닫은 뒤에도 바로 되돌릴 수 있습니다. 개인 탭은 되돌릴 수 없습니다.", "You can undo right after. Private tabs can't be restored."), T("닫기", "Close"), true) { if (it) Browser.closeAll(n) }) else Browser.closeAll(n) }
                } }
        }
    }
}
/** 누르고 있다가 끌기. 시작된 뒤에는 안쪽(카드 밀기 · 목록 넘기기)보다 먼저 받음 */
private suspend fun androidx.compose.ui.input.pointer.PointerInputScope.dragAfterHold(onDragStart: (Offset) -> Unit, onDragEnd: () -> Unit, onDragCancel: () -> Unit, onDrag: (Offset) -> Unit) = awaitEachGesture {
    val first = androidx.compose.ui.input.pointer.PointerEventPass.Initial; val d = awaitFirstDown(false, first); var stop = false
    withTimeoutOrNull(viewConfiguration.longPressTimeoutMillis) { while (true) { val e = awaitPointerEvent(first); val c = e.changes.find { it.id == d.id }; if (c == null || !c.pressed || e.changes.size > 1 || (c.position - d.position).getDistance() > viewConfiguration.touchSlop) { stop = true; break } } }
    if (stop) return@awaitEachGesture; onDragStart(d.position); var p = d.position
    while (true) { val c = awaitPointerEvent(first).changes.find { it.id == d.id }; if (c == null) { onDragCancel(); break }; c.consume(); if (!c.pressed) { onDragEnd(); break }; onDrag(c.position - p); p = c.position }
}
@Composable
private fun GroupHead(g: Group, hot: Boolean) { val l = LocalLook.current; val c = Color(0xFF000000.toInt() or g.color); val n = Browser.tabs.count { it.group == g.id }
    Row(Modifier.fillMaxSize().clip(RoundedCornerShape(11.dp)).background(if (hot) l.marker else Color.Transparent).clickable { g.folded = !g.folded; Browser.touchSession() }.padding(start = 6.dp), Arrangement.spacedBy(9.dp), Alignment.CenterVertically) { Box(Modifier.size(12.dp).background(c, CircleShape)); Txt(g.name, Modifier.weight(1f, false), 15, bold = true, lines = 1); Sub(n.toString()); Icon(if (g.folded) Icons.Outlined.ExpandMore else Icons.Outlined.ExpandLess, if (g.folded) T("펼치기", "Expand") else T("접기", "Collapse"), Modifier.size(20.dp), tint = l.sub); Spacer(Modifier.weight(1f))
        IconBtn(Icons.Outlined.Edit, T("그룹 이름 바꾸기", "Rename group"), size = 40.dp, tint = l.sub) { Ui.ask(Ask.Write(null, T("그룹 이름", "Group name"), g.name) { if (!it.isNullOrBlank()) { g.name = it.trim().take(40); Browser.touchSession() } }) }; IconBtn(Icons.Outlined.Palette, T("그룹 색 바꾸기", "Change group colour"), size = 40.dp, tint = l.sub) { g.color = Browser.COLORS[(Browser.COLORS.indexOf(g.color) + 1).mod(Browser.COLORS.size)]; Browser.touchSession() }; IconBtn(Icons.Outlined.FolderOff, T("그룹 풀기", "Ungroup"), size = 40.dp, tint = l.sub) { Browser.ungroup(g) } } }
private fun go(t: Tab) { if (t !== Browser.cur) Browser.select(t); Ui.overview(false) }
/** 카드 하나: 옆으로 밀면 닫힘 */
@Composable
private fun Card(t: Tab, hole: Boolean) { val l = LocalLook.current; val on = t === Browser.cur; val x = remember { Animatable(0f) }; val sc = rememberCoroutineScope(); t.picVer; val sh = RoundedCornerShape(14.dp)
    Column(Modifier.fillMaxSize().graphicsLayer { translationX = x.value; alpha = 1 - (kotlin.math.abs(x.value) / size.width).coerceIn(0f, .8f) }.pointerInput(t.id) { detectHorizontalDragGestures(onDragEnd = { sc.launch { if (kotlin.math.abs(x.value) > size.width * .38f) { x.animateTo(if (x.value > 0) size.width * 1.2f else -size.width * 1.2f, tween(130)); Browser.close(t) } else x.animateTo(0f) } }, onDragCancel = { sc.launch { x.animateTo(0f) } }) { c, d -> c.consume(); sc.launch { x.snapTo(x.value + d) } } }.clickable(onClickLabel = T("이 탭 열기", "Open tab")) { go(t) }) {
        Row(Modifier.fillMaxWidth().height(OverLayout.HEAD.dp).padding(start = 4.dp), Arrangement.spacedBy(7.dp), Alignment.CenterVertically) { SiteIcon(t.host, t.icon, 16.dp, t.mode); Txt(t.name, Modifier.weight(1f), 13, if (on) l.accent else l.text, on, 1); if (t.sound) Icon(Icons.Outlined.VolumeUp, null, Modifier.size(15.dp), tint = l.accent); if (t.pinned) Icon(Icons.Outlined.PushPin, T("고정됨", "Pinned"), Modifier.size(14.dp), tint = l.sub); IconBtn(Icons.Outlined.Close, T("닫기: ", "Close: ") + t.name, size = 34.dp, tint = l.sub) { Browser.close(t) } }
        Box(Modifier.fillMaxWidth().weight(1f).clip(sh).background(l.surface).border(if (on) 2.dp else 1.dp, if (on) l.accent else l.line, sh)) {
            val b = t.pic; if (b != null && !hole && t.mode != Mode.PRIVATE) Image(b.asImageBitmap(), null, Modifier.fillMaxSize(), Alignment.TopCenter, ContentScale.Crop, alpha = if (t.web == null) .62f else 1f) else if (!hole) Column(Modifier.align(Alignment.Center).padding(10.dp), Arrangement.spacedBy(8.dp), Alignment.CenterHorizontally) { if (t.mode == Mode.PRIVATE) Icon(Icons.Outlined.VisibilityOff, null, Modifier.size(28.dp), tint = l.sub) else SiteIcon(t.host, t.icon, 32.dp, t.mode); Sub(if (t.mode == Mode.PRIVATE) T("개인 탭", "Private tab") else t.host, lines = 1) }
            if (t.web == null && t.url.isNotEmpty()) Box(Modifier.align(Alignment.BottomStart).padding(7.dp).background(l.surface.copy(alpha = .92f), RoundedCornerShape(7.dp)).padding(horizontal = 7.dp, vertical = 2.dp)) { Txt(T("쉬는 탭", "Resting"), size = 11, color = l.sub) }
        } } }
@Composable
private fun ListCard(t: Tab) { val l = LocalLook.current; val on = t === Browser.cur
    Row(Modifier.fillMaxSize().clip(RoundedCornerShape(13.dp)).background(if (on) l.marker else l.surface).border(1.dp, if (on) l.accent else l.line, RoundedCornerShape(13.dp)).clickable { go(t) }.padding(start = 13.dp), Arrangement.spacedBy(12.dp), Alignment.CenterVertically) { SiteIcon(t.host, t.icon, 24.dp, t.mode); Column(Modifier.weight(1f)) { Txt(t.name, size = 14, lines = 1); Sub(if (t.start) "" else t.host + if (t.web == null) "  ·  " + T("쉬는 탭", "resting") else "", lines = 1) }; IconBtn(Icons.Outlined.Close, T("닫기: ", "Close: ") + t.name, size = 46.dp, tint = l.sub) { Browser.close(t) } } }
