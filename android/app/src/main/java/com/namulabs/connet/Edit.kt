// 페이지 위에서 부분 고르기: 페이지 고치기(숨기기 · 옮기기 · 크기 · 색 · 글)와 바뀐 곳의 '한 부분 고르기'.
// 누르는 것은 모두 앱이 받아 페이지는 모름. 페이지 안에서는 도우미(content.js)가 요소를 찾고 자리만 알려 줌
package com.namulabs.connet

import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.outlined.*
import androidx.compose.material.icons.outlined.*
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.geometry.*
import androidx.compose.ui.graphics.*
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.input.pointer.*
import androidx.compose.ui.input.pointer.util.VelocityTracker
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.semantics.*
import androidx.compose.ui.unit.*
import com.namulabs.theme.*
import kotlinx.coroutines.delay
import org.json.JSONObject

class Edit(val tab: Tab, val follow: Boolean) {
    /** 고른 것의 자리 (페이지의 px) */ var r by mutableStateOf<Rect?>(null); var at by mutableStateOf<JSONObject?>(null); var color by mutableStateOf(false); private var scope by mutableStateOf<Boolean?>(null); var tick by mutableIntStateOf(0)
    val sel get() = at?.optString("s").orEmpty(); val page get() = scope ?: (at?.optBoolean("nth") == true)
    fun told(m: JSONObject) { if (m.optString("t") == "ed" && m.optInt("none") == 1) { r = null; at = null; color = false; if (m.optInt("miss") == 1) Ui.toast(T("이 부분은 고를 수 없습니다. 조금 옆을 눌러 보세요", "This part can't be chosen. Try right beside it")); return }
        m.optJSONArray("r")?.let { a -> r = Rect(Offset(a.optDouble(0).toFloat(), a.optDouble(1).toFloat()), Size(a.optDouble(2).toFloat(), a.optDouble(3).toFloat())) }; if (m.optString("t") == "ed") { if (m.optString("s") != sel) { color = false; scope = null }; at = m; tick++ } }
    fun op(k: String, f: JSONObject.() -> Unit = {}) { tab.web?.say("ed", JSONObject().put("op", k).apply(f)) }
    private val path get() = Fix.pathOf(tab.url)
    fun mine(act: String): Fix? = Fixes.forUrl(tab.url).lastOrNull { it.sel == sel && it.act == act }
    fun pageOnly(on: Boolean) { val l = Fixes.forUrl(tab.url).filter { it.sel == sel }; scope = on; val p = if (on) path else ""; Fixes.repath(l, p) }
    fun make(act: String): Fix { val o = mine(act) ?: if (act == "text" || act == "name") mine(if (act == "text") "name" else "text") else null; return (o ?: Fix("new", 0, true, tab.site, if (page) path else "", sel, at?.optString("was").orEmpty(), act)).copy(act = act) }
    fun put(f: Fix) { if (sel.isEmpty()) return; if (!Fixes.set(f)) op("undo") }
    fun prev(f: Fix) = op("prev") { put("r", f.json().apply { remove("id"); remove("sel") }) }
    fun text() { val a = at ?: return; Ui.ask(Ask.Write(null, if (a.optBoolean("keep")) T("글 바꾸기 (그림은 그대로 둡니다)", "Change the text (pictures stay)") else T("글 바꾸기", "Change the text"), a.optString("v"), many = true) { x -> if (x != null && x != a.optString("v")) put(make(if (a.optBoolean("keep")) "name" else "text").copy(text = x.replace("\r", ""))) }) }
    fun end() { op("off"); if (Ui.edit === this) Ui.edit = null }
    companion object {
        fun start(t: Tab, follow: Boolean) { if (!Shield.listen || t.web == null || t.start || t.error != null) { if (!Shield.listen) Ui.toast(T("이 기기의 WebView 가 오래되어 쓸 수 없습니다", "This device's WebView is too old for this")); return }
            if (t.hidden) { Ui.toast(if (follow) T("개인 탭의 페이지는 기록하지 않으므로 따라갈 수 없습니다", "Pages in private tabs are never recorded, so they can't be followed") else T("개인 탭에서는 고친 것을 남기지 않으므로 보통 탭에서 고쳐 주세요", "Changes made in private tabs are not kept. Use a normal tab")); return }
            Ui.sheet = null; Ui.page = null; Ui.closeInput(); if (t.reader) t.reader = false; Browser.unpair(); Ui.pick?.mode?.finish(); Ui.find = null; if (t.fixOff) { t.fixOff = false; t.web?.fixes() }; Ui.barHide = false; val e = Edit(t, follow); Ui.edit = e; e.op("on") }
        val COL = listOf("#000000", "#444444", "#888888", "#ffffff", "#c62828", "#ef6c00", "#f9a825", "#2e7d32", "#00838f", "#1565c0", "#6a1b9a", "#ad1457")
    }
}

@Composable
fun EditLayer(e: Edit) {
    val l = LocalLook.current; val dp = LocalDensity.current.density; val w = e.tab.web ?: return; var size by remember { mutableStateOf(IntSize.Zero) }; var ph by remember { mutableIntStateOf(0) }; var high by remember { mutableStateOf(false) }; Fixes.ver
    @Suppress("DEPRECATION") fun k() = w.scale
    fun px(r: Rect) = k().let { Rect(r.left * it, r.top * it, r.right * it, r.bottom * it) }
    fun room(dy: Float): Int { val max = (w.contentHeight * k()).toInt() - w.height; return (w.scrollY + dy).toInt().coerceIn(0, maxOf(0, max)) - w.scrollY }
    // 고른 것이 아래 판에 가리면 페이지를 조금 올리고, 더 올릴 수 없으면 판을 위로
    LaunchedEffect(e.tick) { delay(50); val r = e.r?.let(::px); if (r == null) { high = false; return@LaunchedEffect }; val gap = 14 * dp; if (!high && r.bottom > size.height - ph - gap) { val d = room(minOf(r.bottom - (size.height - ph - gap), r.top - 40 * dp)); if (d > 0) w.scrollBy(0, d); delay(180); val q = e.r?.let(::px); if (q != null && q.top + 30 * dp > size.height - ph && q.top > ph) high = true } else if (high && r.top < ph + gap) high = false }
    Box(Modifier.fillMaxSize().onSizeChanged { size = it }.clipToBounds().semantics { contentDescription = T("페이지에서 고르기", "Choose on the page") }.pointerInput(e) {
        awaitEachGesture {
            val d = awaitFirstDown(); d.consume(); val r = e.r?.let(::px); val slop = viewConfiguration.touchSlop; val near = { x: Float, y: Float -> (d.position - Offset(x, y)).getDistance() < 26 * dp }; val fix = !e.follow && r != null && !e.tab.fixOff; val right = r != null && d.position.x > r.right - 9 * dp; val low = r != null && d.position.y > r.bottom - 9 * dp      // 작은 것도 가운데를 잡으면 옮겨지게
            val grip = if (!fix) "" else if (near(r!!.right, r.bottom) && right && low) "wh" else if (r.height > 56 * dp && near(r.right, r.center.y) && right) "w" else if (r.width > 56 * dp && near(r.center.x, r.bottom) && low) "h" else if (r.inflate(4 * dp).contains(d.position) && r.height < size.height * .7f) "m" else ""
            val vt = VelocityTracker(); var moved = false; var how = ""; var last = d.position; var f: Fix? = null; val base = if (grip == "m") e.make("move") else e.make("size"); val bw = e.at?.optDouble("w")?.toFloat() ?: 0f; val bh = e.at?.optDouble("h")?.toFloat() ?: 0f; val z = if (r != null && bw > 0) (r.width / k() / bw).coerceIn(.1f, 10f) else 1f; vt.addPosition(d.uptimeMillis, d.position)
            while (true) {
                val ev = awaitPointerEvent(); val c = ev.changes.find { it.id == d.id } ?: ev.changes.first(); val n = ev.changes.count { it.pressed }; ev.changes.forEach { it.consume() }; if (n == 0) break; val t = c.position - d.position
                if (!moved && t.getDistance() > slop) { moved = true; how = if (n > 1) "" else grip; last = c.position }; if (!moved) continue; if (n > 1 && how.isEmpty().not() && f == null) how = ""
                if (how.isEmpty()) { vt.addPosition(c.uptimeMillis, c.position); val dy = last.y - c.position.y; val dx = last.x - c.position.x; last = c.position; val go = room(dy); if (go != 0 || w.canScrollHorizontally(if (dx > 0) 1 else -1)) w.scrollBy(if (w.canScrollHorizontally(if (dx > 0) 1 else -1)) dx.toInt() else 0, go) else if (kotlin.math.abs(dy) > .5f) e.op("scr") { put("x", (d.position.x / k()).toDouble()); put("y", (d.position.y / k()).toDouble()); put("dy", (dy / k()).toDouble()) } }
                else { val x = t.x / k(); val y = t.y / k(); f = when (how) { "m" -> base.copy(x = Math.round(base.x + x).toDouble(), y = Math.round(base.y + y).toDouble()); else -> base.copy(w = if ('w' in how) maxOf(8.0, Math.round(bw + x / z).toDouble()) else base.w, h = if ('h' in how) maxOf(8.0, Math.round(bh + y / z).toDouble()) else base.h) }; e.prev(f!!) }
            }
            if (!moved) { Ui.buzz(); e.op("at") { put("x", (d.position.x / k()).toDouble()); put("y", (d.position.y / k()).toDouble()) } } else if (f != null) e.put(f!!) else if (how.isEmpty()) { val v = vt.calculateVelocity(); if (kotlin.math.abs(v.y) > 400) w.flingScroll(0, -v.y.toInt()) }
        }
    }) {
        val r = e.r; if (r != null && !e.tab.fixOff) Canvas(Modifier.fillMaxSize()) { val q = px(r).inflate(2 * dp); drawRoundRect(l.accent.copy(alpha = .10f), q.topLeft, q.size, CornerRadius(5 * dp)); drawRoundRect(l.accent, q.topLeft, q.size, CornerRadius(5 * dp), Stroke(2.5f * dp)); if (!e.follow) for (o in listOfNotNull(Offset(q.right, q.bottom), Offset(q.right, q.center.y).takeIf { q.height > 60 * dp }, Offset(q.center.x, q.bottom).takeIf { q.width > 60 * dp })) { val s = if (o.x == q.right && o.y == q.bottom) 9 * dp else 7 * dp; drawCircle(l.surface, s, o); drawCircle(l.accent, s, o, style = Stroke(2.5f * dp)) } }
        val m = Modifier.align(if (high) Alignment.TopCenter else Alignment.BottomCenter).padding(8.dp).widthIn(max = 560.dp).fillMaxWidth().onSizeChanged { ph = it.height }.shadow(12.dp, l.card).clip(l.card).background(l.surface).border(1.dp, l.line, l.card).pointerInput(Unit) { awaitEachGesture { awaitFirstDown(false).consume() } }.padding(10.dp)
        Column(m, Arrangement.spacedBy(8.dp)) { if (e.follow) FollowPick(e) else FixPanel(e) }
    }
}

@Composable
private fun What(e: Edit, a: JSONObject) = Row(verticalAlignment = Alignment.CenterVertically) { Txt(a.optString("x").ifEmpty { if (a.optBoolean("pic")) T("그림", "Picture") else T("글이 없는 칸", "A box without text") }, Modifier.weight(1f).padding(horizontal = 6.dp), 14, lines = 2)
    IconBtn(Icons.Outlined.UnfoldLess, T("더 좁게 고르기", "Choose less"), enabled = a.optBoolean("dn")) { e.op("down") }; IconBtn(Icons.Outlined.UnfoldMore, T("더 넓게 고르기", "Choose more"), enabled = a.optBoolean("up")) { e.op("up") } }

@Composable
private fun FollowPick(e: Edit) { val a = e.at
    if (a == null) Txt(T("따라갈 부분을 누르세요. 가격, 공지, 표 한 줄처럼 작을수록 정확합니다.", "Tap the part to follow. Smaller is better: a price, a notice, a table row."), Modifier.padding(6.dp), 14) else What(e, a)
    Row(Modifier.fillMaxWidth(), Arrangement.spacedBy(8.dp, Alignment.End)) { NowBtn(T("그만두기", "Cancel"), kind = Kind.QUIET) { e.end() }; NowBtn(T("이 부분 따라가기", "Follow this part"), kind = Kind.FILL, enabled = a != null && a.optString("x").isNotEmpty()) { val s = e.sel; e.end(); Watch.start(e.tab, s) } } }

@Composable
private fun FixPanel(e: Edit) {
    val l = LocalLook.current; val a = e.at; val t = e.tab; val n = Fixes.forUrl(t.url, true).size
    if (t.fixOff) Txt(T("고치기 전의 원래 모습입니다.", "This is the page before your changes."), Modifier.padding(6.dp), 14)
    else if (a == null) Txt(T("고칠 곳을 누르세요. 고른 것을 끌면 옮겨지고, 동그라미를 끌면 크기가 바뀝니다.", "Tap what you want to change. Drag it to move it, drag a circle to resize it."), Modifier.padding(6.dp), 14)
    else if (e.color) { What(e, a); val c = e.make("color"); for ((fg, s) in listOf(true to T("글자", "Text"), false to T("바탕", "Back"))) { val v = if (fg) c.fg else c.bg; fun set(x: String) = e.put(if (fg) c.copy(fg = x) else c.copy(bg = x))
            Row(Modifier.horizontalScroll(rememberScrollState()), Arrangement.spacedBy(2.dp), Alignment.CenterVertically) { Sub(s, Modifier.width(44.dp).padding(start = 6.dp)); for (x in Edit.COL) Box(Modifier.size(44.dp).clickable { set(if (v == x) "" else x) }.semantics { contentDescription = "$s $x"; selected = v == x }, Alignment.Center) { Box(Modifier.size(30.dp).then(if (v == x) Modifier.border(2.5.dp, l.accent, CircleShape) else Modifier).padding(4.dp).background(Color(android.graphics.Color.parseColor(x)), CircleShape).border(1.dp, l.ctl, CircleShape)) }
                NowBtn(if (v.isNotEmpty() && v !in Edit.COL) v else "#", kind = Kind.QUIET) { Ui.ask(Ask.Write(null, T("색 (#rrggbb)", "Colour (#rrggbb)"), v) { x -> if (x != null) set(x.trim().lowercase().let { if (it.startsWith("#") || it.isEmpty()) it else "#$it" }) }) } } }
        Row(Modifier.fillMaxWidth(), Arrangement.spacedBy(8.dp, Alignment.End)) { NowBtn(T("원래 색", "Original colours"), kind = Kind.QUIET, enabled = e.mine("color") != null) { e.put(c.copy(fg = "", bg = "")) }; NowBtn(T("됐음", "Done")) { e.color = false } } }
    else { What(e, a); val z = e.mine("zoom")?.z ?: 1.0; fun zoom(d: Double) = e.put(e.make("zoom").copy(z = (Math.round((z + d) * 10) / 10.0).coerceIn(.3, 3.0)))
        Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) { Tile(T("숨기기", "Hide"), Icons.Outlined.VisibilityOff, Modifier.weight(1f)) { e.put(e.make("hide")) }; Tile(T("글 바꾸기", "Text"), Icons.Outlined.Edit, Modifier.weight(1f), enabled = !a.optBoolean("pic")) { e.text() }; Tile(T("색", "Colour"), Icons.Outlined.Palette, Modifier.weight(1f), e.mine("color") != null) { e.color = true }; Tile(T("작게", "Smaller"), Icons.Outlined.Remove, Modifier.weight(1f), enabled = z > .3) { zoom(-.1) }; Tile(if (z == 1.0) T("크게", "Bigger") else "${Math.round(z * 100)}%", Icons.Outlined.Add, Modifier.weight(1f), z != 1.0, z < 3) { zoom(.1) } }
        NowSegments(listOf(T("이 페이지만", "This page"), T("사이트 전체", "Whole site")), if (e.page) 0 else 1, Modifier.fillMaxWidth()) { e.pageOnly(it == 0) } }
    Row(verticalAlignment = Alignment.CenterVertically) { IconBtn(Icons.AutoMirrored.Outlined.Undo, T("되돌리기", "Undo"), enabled = Fixes.undo > 0 && !t.fixOff) { Fixes.undo() }; IconBtn(if (t.fixOff) Icons.Outlined.Visibility else Icons.Outlined.Compare, T("원래 모습 보기", "Show the original"), on = t.fixOff, enabled = n > 0) { e.op("drop"); e.r = null; e.at = null; t.fixOff = !t.fixOff; t.web?.fixes() }
        NowBtn(T("고친 목록", "Changes") + if (n > 0) " $n" else "", kind = Kind.QUIET, enabled = n > 0) { e.end(); Ui.fixSite = t.site; Ui.open("fixes") }; Spacer(Modifier.weight(1f)); NowBtn(T("끝", "Done"), kind = Kind.FILL) { e.end() } }
}
