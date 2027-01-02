// 페이지 위에 뜨는 앱의 화면들: 빠른 메뉴 · 미리 보기 · 글 고르기 줄 · 찾기 · 물어보기 · 오류 · 사이트 · 메뉴 · 시작 화면 · 읽기
package com.namulabs.connet

import androidx.compose.animation.core.*
import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.*
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.*
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.outlined.*
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.focus.*
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.*
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.*
import androidx.compose.ui.platform.*
import androidx.compose.ui.semantics.*
import androidx.compose.ui.text.TextStyle
import androidx.compose.ui.text.font.FontFamily
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.input.*
import androidx.compose.ui.unit.*
import androidx.compose.ui.viewinterop.AndroidView
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*
import kotlin.math.*

/** 빠른 메뉴: 누른 채 밀거나, 손을 떼고 눌러서 */
@Composable
fun RingView(r: Ring) {
    val l = LocalLook.current; val a = remember { Animatable(0f) }; LaunchedEffect(Unit) { a.animateTo(1f, if (Ui.still) snap() else spring(.8f, 900f)) }; val ids = Acts.ring(); val rad = 104.dp
    BoxWithConstraints(Modifier.fillMaxSize().then(if (!r.held) Modifier.clickable(remember { MutableInteractionSource() }, null) { Ui.ring = null } else Modifier).drawBehind { drawRect(Color.Black.copy(alpha = .30f * a.value)) }) {
        val d = LocalDensity.current; val m = with(d) { (rad + 46.dp).toPx() }; val cx = r.c.x.coerceIn(m, maxOf(m, constraints.maxWidth - m)); val cy = (if (r.c.y > constraints.maxHeight - m) constraints.maxHeight - m - with(d) { 40.dp.toPx() } else r.c.y).coerceAtLeast(m + with(d) { 30.dp.toPx() }); val sel = r.sel
        for (i in 0..7) { val act = Acts.get(ids[i]) ?: continue; if (act.id == "none") continue; val an = Math.toRadians(i * 45.0 - 90); val k = with(d) { rad.toPx() } * (.55f + .45f * a.value); val on = sel == i; val off = act.web && Browser.cur?.url.isNullOrEmpty() || act.id == "forward" && Browser.cur?.canForward != true
            Column(Modifier.offset { IntOffset((cx + cos(an) * k).toInt() - 39.dp.roundToPx(), (cy + sin(an) * k).toInt() - 33.dp.roundToPx()) }.size(78.dp, 66.dp).graphicsLayer { alpha = a.value * if (off) .5f else 1f; val s = if (on) 1.12f else 1f; scaleX = s; scaleY = s }.shadow(if (on) 14.dp else 5.dp, RoundedCornerShape(17.dp)).clip(RoundedCornerShape(17.dp)).background(if (on) l.accent else l.surface).clickable(enabled = !r.held, onClickLabel = act.name) { Ui.ring = null; Acts.run(act.id) }.semantics { role = Role.Button }, Arrangement.Center, Alignment.CenterHorizontally) { Icon(act.icon, null, Modifier.size(21.dp), tint = if (on) l.onAccent else l.text); Spacer(Modifier.height(3.dp)); androidx.compose.material3.Text(act.name, Modifier.padding(horizontal = 4.dp), color = if (on) l.onAccent else l.text, fontSize = 11.sp, lineHeight = 13.sp, maxLines = 2, textAlign = androidx.compose.ui.text.style.TextAlign.Center) } }
        if (!r.held) IconBtn(Icons.Outlined.Edit, T("빠른 메뉴 고치기", "Edit quick menu"), Modifier.offset { IntOffset(cx.toInt() - 24.dp.roundToPx(), cy.toInt() - 24.dp.roundToPx()) }.background(l.surface, CircleShape)) { Ui.ring = null; Ui.open("ring") }
    }
}

/** 링크 미리 보기: 손가락 자리에서 자라남. 누른 채 위로 = 여기서 열기, 옆으로 = 새 탭에 */
@Composable
fun PeekView(p: Peek) {
    val l = LocalLook.current; val a = remember { Animatable(0f) }; LaunchedEffect(Unit) { a.animateTo(1f, if (Ui.still) snap() else spring(.86f, 420f)) }; val v = p.view; val side = p.side; var bar by remember { mutableFloatStateOf(0f) }; val prog = p.tab?.progress ?: 0
    BoxWithConstraints(Modifier.fillMaxSize().then(if (!p.held) Modifier.clickable(remember { MutableInteractionSource() }, null) { Ui.closePreview() } else Modifier).drawBehind { drawRect(Color.Black.copy(alpha = .42f * a.value)) }.systemBarsPadding()) {
        val w = minOf(maxWidth - 24.dp, 560.dp); val h = minOf(maxHeight * .72f, 720.dp); val d = LocalDensity.current
        Column(Modifier.align(Alignment.Center).width(w).graphicsLayer { val k = .12f + .88f * a.value; scaleX = k; scaleY = k; val c = size; translationX = (p.x - with(d) { maxWidth.toPx() } / 2) * (1 - a.value) + p.dx * .25f; translationY = (p.y - with(d) { maxHeight.toPx() } / 2) * (1 - a.value) + p.dy * .25f; alpha = (a.value * 2).coerceAtMost(1f) }.shadow(24.dp, RoundedCornerShape(18.dp)).clip(RoundedCornerShape(18.dp)).background(l.surface).border(if (side.isEmpty()) 1.dp else 2.5.dp, if (side.isEmpty()) l.line else l.accent, RoundedCornerShape(18.dp)).clickable(remember { MutableInteractionSource() }, null) {}) {
            Row(Modifier.fillMaxWidth().padding(start = 15.dp, end = 4.dp).heightIn(min = 50.dp), Arrangement.spacedBy(10.dp), Alignment.CenterVertically) { SiteIcon(Urls.host(p.url), null, 20.dp); Column(Modifier.weight(1f).padding(vertical = 5.dp)) { Txt(if (side == "here") T("손을 떼면 여기서 엽니다", "Release to open here") else if (side == "tab") T("손을 떼면 새 탭에 열어 둡니다", "Release to open in a new tab") else p.title.ifBlank { Urls.host(p.url) }, size = 14, bold = true, lines = 1, color = if (side.isEmpty()) l.text else l.accent); Sub(Urls.pretty(p.url), lines = if (v == null) 3 else 1) }; if (!p.held) IconBtn(Icons.Outlined.Close, T("닫기", "Close"), tint = l.sub) { Ui.closePreview() } }
            if (Opts.str("hand.link") == "preview") Box(Modifier.fillMaxWidth().height(h - 170.dp).background(l.surface2)) { if (v != null) AndroidView({ android.widget.FrameLayout(it) }, Modifier.fillMaxSize().alpha(if (prog < 40) .4f else 1f), update = { f -> if (v.parent !== f && Ui.peek === p) { (v.parent as? android.view.ViewGroup)?.removeView(v); f.removeAllViews(); f.addView(v, android.widget.FrameLayout.LayoutParams(-1, -1)) } }); if (prog < 100) Box(Modifier.fillMaxWidth(prog / 100f).height(3.dp).background(l.accent)) }
            val big = Modifier.weight(1f)
            Column(Modifier.padding(8.dp).alpha(if (p.held) .45f else 1f)) {
                Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) { Tile(T("여기서 열기", "Open here"), Icons.Outlined.OpenInBrowser, big) { val u = p.url; val f = p.from; Ui.closePreview(); f.load(u, how = "link") }; Tile(T("새 탭", "New tab"), Icons.Outlined.Add, big) { Ui.takePreview(false) }; Tile(T("뒤에 열기", "In background"), Icons.Outlined.LibraryAdd, big) { Ui.takePreview(true); Ui.toast(T("새 탭으로 열어 두었습니다", "Opened in a new tab")) }; Tile(T("나란히", "Side by side"), Icons.Outlined.VerticalSplit, big) { val f = p.from; Ui.takePreview(true); Browser.tabs.lastOrNull { it.parent == f.id }?.let { Browser.pair(f, it) } } }
                Spacer(Modifier.height(6.dp)); Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) { Tile(T("주소 복사", "Copy"), Icons.Outlined.Link, big) { Ui.closePreview(); PageDo.copy(Shield.clean(p.url)) }; Tile(T("공유", "Share"), Icons.Outlined.Share, big) { Ui.closePreview(); PageDo.text(Shield.clean(p.url)) }; if (p.img != null) Tile(T("그림", "Image"), Icons.Outlined.Image, big) { Ui.closePreview(); Ui.image = ImageAt(p.from, p.img, p.x, p.y) } else Tile(T("받기", "Save"), Icons.Outlined.Download, big) { Ui.closePreview(); Downloads.offer(p.from, p.url, null, null, null, -1) }; Tile(T("개인 탭", "Private"), Icons.Outlined.VisibilityOff, big) { val u = p.url; Ui.closePreview(); Browser.open(u, null, mode = Mode.PRIVATE) } }
                Spacer(Modifier.height(6.dp)); Row(horizontalArrangement = Arrangement.spacedBy(6.dp)) { Tile(T("모음판에 넣기", "Add to board"), Icons.Outlined.DashboardCustomize, big) { val f = p.from; val u = p.url; Ui.closePreview(); collect(f, "link", href = u) }; Tile(T("임시 탭", "Temporary tab"), Icons.Outlined.Timer, big) { val u = p.url; Ui.closePreview(); Browser.open(u, null, mode = Mode.TEMP) } }
            }
        }
    }
}
@Composable
fun Tile(s: String, i: androidx.compose.ui.graphics.vector.ImageVector, m: Modifier = Modifier, on: Boolean = false, enabled: Boolean = true, run: () -> Unit) { val l = LocalLook.current; Column(m.clip(RoundedCornerShape(13.dp)).background(if (on) l.marker else l.surface2).then(if (on) Modifier.border(1.5.dp, l.accent, RoundedCornerShape(13.dp)) else Modifier).clickable(enabled, role = Role.Button, onClick = run).heightIn(min = 62.dp).padding(horizontal = 4.dp, vertical = 9.dp).alpha(if (enabled) 1f else .4f), Arrangement.spacedBy(5.dp, Alignment.CenterVertically), Alignment.CenterHorizontally) { Icon(i, null, Modifier.size(21.dp), tint = if (on) l.accent else l.text); androidx.compose.material3.Text(s, color = l.text, fontSize = 12.sp, lineHeight = 15.sp, maxLines = 2, textAlign = androidx.compose.ui.text.style.TextAlign.Center) } }

@Composable
fun ImageSheet(i: ImageAt) = Panel({ Ui.image = null }) { val done = { Ui.image = null }; Sub(Urls.pretty(i.url).take(200), Modifier.padding(horizontal = 12.dp, vertical = 4.dp), 2)
    Row1(T("그림 저장", "Save image"), icon = Icons.Outlined.Download) { done(); Downloads.offer(i.tab, i.url, null, null, null, -1) }
    Row1(T("모음판에 넣기", "Add to board"), icon = Icons.Outlined.DashboardCustomize) { done(); collect(i.tab, "image", src = i.url) }
    if (Urls.isWeb(i.url)) { Row1(T("새 탭에서 그림 열기", "Open image in new tab"), icon = Icons.Outlined.OpenInNew) { done(); Browser.open(i.url, i.tab) }; Row1(T("그림 주소 복사", "Copy image address"), icon = Icons.Outlined.Link) { done(); PageDo.copy(i.url) }; Row1(T("그림 주소 공유", "Share image address"), icon = Icons.Outlined.Share) { done(); PageDo.text(i.url) }
        Row1(T("이 그림으로 찾기", "Search with this image"), T("그림 주소를 Google에 보냅니다", "Sends the image address to Google"), Icons.Outlined.ImageSearch) { done(); Browser.open("https://lens.google.com/uploadbyurl?url=" + android.net.Uri.encode(i.url), i.tab) } } }

/** 고른 글 위의 줄 */
@Composable
fun SelectBar(p: Picked, pt: Dp, pb: Dp) {
    val l = LocalLook.current; val at = remember(p.rect) { IntArray(2).also { p.v.getLocationInWindow(it) } }; var more by remember { mutableStateOf(false) }; val d = LocalDensity.current
    fun text(f: (String) -> Unit) = p.v.js("(()=>{const e=document.activeElement;let s=String(getSelection());if(!s&&e&&'selectionStart' in e&&e.type!=='password')s=e.value.slice(e.selectionStart,e.selectionEnd);return s})()") { r -> val s = runCatching { org.json.JSONArray("[$r]").getString(0) }.getOrDefault(""); if (s.isNotBlank()) f(s.trim()) }
    BoxWithConstraints(Modifier.fillMaxSize()) {
        val top = with(d) { (at[1] + p.rect.top).toDp() }; val bot = with(d) { (at[1] + p.rect.bottom).toDp() }; val y = if (top > pt + 66.dp) top - 62.dp else minOf(bot + 34.dp, maxHeight - pb - 60.dp)
        Column(Modifier.align(Alignment.TopCenter).offset(y = y).padding(horizontal = 10.dp).shadow(12.dp, RoundedCornerShape(14.dp)).clip(RoundedCornerShape(14.dp)).background(l.surface).border(1.dp, l.line, RoundedCornerShape(14.dp))) {
            // 엔진이 주는 항목은 번호가 판마다 달라 시스템의 글자로도 알아봄
            val own = remember { val r = android.content.res.Resources.getSystem(); listOf(Triple(android.R.id.cut, r.getString(android.R.string.cut), T("잘라내기", "Cut")), Triple(android.R.id.copy, r.getString(android.R.string.copy), T("복사", "Copy")), Triple(android.R.id.paste, r.getString(android.R.string.paste), T("붙여넣기", "Paste")), Triple(android.R.id.pasteAsPlainText, "Paste as plain text", T("글만 붙여넣기", "Paste as text")), Triple(android.R.id.selectAll, r.getString(android.R.string.selectAll), T("모두 선택", "Select all")), Triple(android.R.id.shareText, "Share", "")) }
            fun of(i: android.view.MenuItem) = own.find { it.first == i.itemId || it.second.equals(i.title.toString(), true) }
            val sys = own.filter { it.third.isNotEmpty() }.mapNotNull { o -> p.items.find { of(it) === o }?.let { it to o.third } }; val rest = p.items.filter { of(it) == null }
            Row(Modifier.horizontalScroll(rememberScrollState())) {
                @Composable fun B(s: String, run: () -> Unit) = Box(Modifier.clickable(role = Role.Button, onClick = run).heightIn(min = 48.dp).padding(horizontal = 14.dp), Alignment.Center) { Txt(s, size = 14, lines = 1) }
                // 자르기 · 복사 · 붙여넣기 · 모두 선택은 페이지 엔진이 알려 준 것(지금 할 수 있는 것만), 나머지는 앱의 것
                for ((i, n) in sys) B(n) { p.mode.click(i) }
                if (p.rect.width() > 0) { B(T("검색", "Search")) { text { s -> p.mode.finish(); Browser.open(Search.default().of(s.take(1000)), p.v.tab) } }; B(T("모음판", "Board")) { collect(p.v.tab, "text") { p.mode.finish() } }; if (!p.v.tab.hidden && Urls.isWeb(p.v.tab.url)) B(T("쪽지", "Note")) { Pins.stick(p.v.tab, 0f, 0f) { p.mode.finish() } }; B(T("번역", "Translate")) { text { s -> p.mode.finish(); PageDo.translate(p.v.tab, s) } }; B(T("공유", "Share")) { text { s -> p.mode.finish(); PageDo.text(s) } }; B(T("읽어 주기", "Read aloud")) { text { s -> p.mode.finish(); Speak.start(s.split(Regex("(?<=[.!?。\\n])\\s+")).filter { it.isNotBlank() }) } }; B(T("여기서 찾기", "Find")) { text { s -> p.mode.finish(); PageDo.find(p.v.tab); Ui.find?.q = s.take(200) } } }
                if (rest.isNotEmpty()) B(if (more) "‹" else "…") { more = !more }
            }
            if (more) Column(Modifier.heightIn(max = 230.dp).verticalScroll(rememberScrollState()).widthIn(max = 320.dp)) { for (i in rest) Box(Modifier.fillMaxWidth().clickable { p.mode.click(i) }.heightIn(min = 46.dp).padding(horizontal = 15.dp), Alignment.CenterStart) { Txt(i.title.toString(), size = 14, lines = 1) } }
        }
    }
}

@Composable
fun FindBar(f: Find, m: Modifier) { val l = LocalLook.current; val fr = remember { FocusRequester() }; LaunchedEffect(f) { runCatching { fr.requestFocus() } }; LaunchedEffect(f.q) { val w = f.tab.web ?: return@LaunchedEffect; if (f.q.isEmpty()) { w.clearMatches(); f.n = 0; f.at = 0 } else w.findAllAsync(f.q) }; val close = { f.tab.web?.clearMatches(); Ui.find = null }
    Row(m.fillMaxWidth().widthIn(max = 720.dp).background(l.surface).drawBehind { drawRect(l.line, size = androidx.compose.ui.geometry.Size(size.width, 1.dp.toPx())) }.height(BAR).padding(horizontal = 6.dp), verticalAlignment = Alignment.CenterVertically) {
        Box(Modifier.weight(1f).padding(horizontal = 6.dp).height(44.dp).clip(RoundedCornerShape(12.dp)).background(l.surface2).padding(horizontal = 13.dp), Alignment.CenterStart) { if (f.q.isEmpty()) Sub(T("페이지에서 찾을 말", "Find in page")); BasicTextField(f.q, { f.q = it.take(300) }, Modifier.fillMaxWidth().focusRequester(fr).semantics { contentDescription = T("페이지에서 찾을 말", "Find in page") }, textStyle = TextStyle(l.text, 15.sp), singleLine = true, cursorBrush = SolidColor(l.accent), keyboardOptions = KeyboardOptions(imeAction = ImeAction.Search), keyboardActions = KeyboardActions(onSearch = { f.tab.web?.findNext(true) })) }
        if (f.q.isNotEmpty()) Txt(if (f.n == 0 && f.done) T("없음", "None") else "${f.at}/${f.n}", size = 13, color = if (f.n == 0 && f.done) l.danger else l.sub); IconBtn(Icons.Outlined.KeyboardArrowUp, T("이전 것", "Previous"), size = 44.dp, enabled = f.n > 0) { f.tab.web?.findNext(false) }; IconBtn(Icons.Outlined.KeyboardArrowDown, T("다음 것", "Next"), size = 44.dp, enabled = f.n > 0) { f.tab.web?.findNext(true) }; IconBtn(Icons.Outlined.Close, T("찾기 닫기", "Close find"), size = 44.dp) { close() } } }

// ── 물어보기 ──
@Composable
private fun AskHead(t: Tab?, host: String) { val l = LocalLook.current; if (host.isNotEmpty()) Row(Modifier.padding(horizontal = 12.dp, vertical = 6.dp), Arrangement.spacedBy(9.dp), Alignment.CenterVertically) { SiteIcon(host, t?.icon?.takeIf { t.host == host }, 20.dp, t?.mode ?: Mode.NORMAL); Txt(Urls.safeIdn(host).let { fitHost(it) { s -> s.length <= 40 } }, size = 14, color = l.sub, bold = true, lines = 1) } }
@Composable
private fun Btns(content: @Composable RowScope.() -> Unit) = Row(Modifier.fillMaxWidth().padding(horizontal = 8.dp, vertical = 8.dp), Arrangement.spacedBy(8.dp, Alignment.End), content = content)
@Composable
fun Field(v: String, on: (String) -> Unit, hint: String, m: Modifier = Modifier, pass: Boolean = false, many: Boolean = false, mono: Boolean = false, focus: Boolean = false, go: () -> Unit = {}) { val l = LocalLook.current; val fr = remember { FocusRequester() }; if (focus) LaunchedEffect(Unit) { runCatching { fr.requestFocus() } }
    Box(m.fillMaxWidth().clip(RoundedCornerShape(12.dp)).background(l.surface2).border(1.dp, l.line, RoundedCornerShape(12.dp)).heightIn(min = if (many) 130.dp else 50.dp).padding(horizontal = 14.dp, vertical = 13.dp), if (many) Alignment.TopStart else Alignment.CenterStart) { if (v.isEmpty()) Sub(hint); BasicTextField(v, on, Modifier.fillMaxWidth().focusRequester(fr).semantics { contentDescription = hint }, textStyle = TextStyle(l.text, if (mono) 13.sp else 15.sp, fontFamily = if (mono) FontFamily.Monospace else null, lineHeight = 21.sp), singleLine = !many, cursorBrush = SolidColor(l.accent), visualTransformation = if (pass) PasswordVisualTransformation() else VisualTransformation.None, keyboardOptions = KeyboardOptions(keyboardType = if (pass) KeyboardType.Password else KeyboardType.Text, imeAction = if (many) ImeAction.Default else ImeAction.Done), keyboardActions = KeyboardActions(onDone = { go() })) } }

@Composable
fun AskView(a: Ask, act: MainActivity) {
    fun end() { Ui.asks.remove(a) }; val l = LocalLook.current; val host = a.tab?.host.orEmpty()
    // 다른 탭이 물어본 것이면 먼저 그 탭임을 알림
    val other = a.tab != null && a.tab !== Browser.cur && a.tab !== Browser.split && a.tab in Browser.tabs
    Panel({ Ui.back() }, scroll = a !is Ask.Write) {
        if (other) Sub(T("다른 탭에서 묻습니다", "Asked by another tab"), Modifier.padding(start = 12.dp))
        when (a) {
            is Ask.Js -> { var x by remember { mutableStateOf(a.input ?: "") }; AskHead(a.tab, a.host); Txt(a.text, Modifier.padding(horizontal = 12.dp, vertical = 6.dp).heightIn(max = 300.dp).verticalScroll(rememberScrollState())); if (a.input != null) Field(x, { x = it }, T("답", "Answer"), Modifier.padding(horizontal = 8.dp), focus = true) { end(); a.done(true, x) }
                if (a.many) Row1(T("이 페이지가 더 묻지 못하게", "Stop this page from asking again"), icon = Icons.Outlined.Block) { a.tab?.let { Ui.muteDialogs.add(it.id + it.pageHost) }; end(); a.done(false, null) }; Btns { if (a.two) NowBtn(T("취소", "Cancel"), kind = Kind.QUIET) { end(); a.done(false, null) }; NowBtn(T("확인", "OK"), kind = Kind.FILL) { end(); a.done(true, x) } } }
            is Ask.Yes -> { AskHead(a.tab, host); Txt(a.title, Modifier.padding(horizontal = 12.dp, vertical = 4.dp), 18, bold = true); Sub(a.text, Modifier.padding(horizontal = 12.dp)); Btns { NowBtn(T("취소", "Cancel"), kind = Kind.QUIET) { end(); a.done(false) }; NowBtn(a.yes, kind = if (a.danger) Kind.DANGER else Kind.FILL) { end(); a.done(true) } } }
            is Ask.Auth -> { var n by remember { mutableStateOf("") }; var p by remember { mutableStateOf("") }; AskHead(a.tab, a.host); if (a.tab?.unsafe != null) Txt(T("안전한지 확인되지 않은 연결입니다. 넣는 비밀번호를 다른 사람이 볼 수 있습니다.", "This connection is not verified. Others may be able to see the password you enter."), Modifier.padding(horizontal = 12.dp, vertical = 4.dp), 14, LocalLook.current.danger); Txt(T("이 사이트는 이름과 비밀번호가 있어야 열립니다.", "This site needs a name and password."), Modifier.padding(horizontal = 12.dp, vertical = 4.dp)); if (a.realm.isNotBlank()) Sub(T("사이트가 보낸 말: ", "The site says: ") + a.realm.take(200), Modifier.padding(horizontal = 12.dp, vertical = 4.dp)); if (a.tab?.url?.startsWith("http://") == true) Sub(T("암호화되지 않은 연결이라 남이 볼 수 있습니다.", "Not encrypted: others on the network could read it."), Modifier.padding(horizontal = 12.dp)); Column(Modifier.padding(8.dp), Arrangement.spacedBy(8.dp)) { Field(n, { n = it }, T("이름", "Name"), focus = true); Field(p, { p = it }, T("비밀번호", "Password"), pass = true) { end(); a.done(n, p) } }; Btns { NowBtn(T("취소", "Cancel"), kind = Kind.QUIET) { end(); a.done(null, null) }; NowBtn(T("들어가기", "Sign in"), kind = Kind.FILL) { end(); a.done(n, p) } } }
            is Ask.Perm -> { AskHead(a.tab, a.host); Txt(T("${a.what.joinToString(" · ") { Perms.name(it) }}: 이 사이트가 쓰려고 합니다", "This site wants to use: ${a.what.joinToString { Perms.name(it) }}"), Modifier.padding(horizontal = 12.dp, vertical = 5.dp), 17, bold = true); Row1(T("이번만 허용", "Allow this time"), icon = Icons.Outlined.Check) { end(); a.done(true, false) }; Row1(T("이 사이트는 늘 허용", "Always allow here"), icon = Icons.Outlined.DoneAll) { end(); a.done(true, true) }; Row1(T("이번에는 거절", "Not now"), icon = Icons.Outlined.Close) { end(); a.done(false, false) }; Row1(T("이 사이트는 늘 거절", "Never allow here"), icon = Icons.Outlined.Block) { end(); a.done(false, true) } }
            is Ask.File -> { AskHead(a.tab, host); Txt(T("사이트에 보낼 파일", "File for this site"), Modifier.padding(horizontal = 12.dp, vertical = 4.dp), 17, bold = true); val any = a.types.isEmpty() || a.types.any { it == "*/*" }; val img = any || a.types.any { it.startsWith("image") }; val vid = any || a.types.any { it.startsWith("video") }; fun pick(h: String) { end(); act.pickFiles(h, a.types, a.many, a.done) }
                Row(Modifier.padding(8.dp), Arrangement.spacedBy(8.dp)) { if (!a.capture) { if (img || vid) Tile(T("사진 · 동영상", "Photos"), Icons.Outlined.PhotoLibrary, Modifier.weight(1f)) { pick("gallery") }; Tile(T("파일", "Files"), Icons.Outlined.FolderOpen, Modifier.weight(1f)) { pick("file") } }; if (img) Tile(T("사진 찍기", "Take photo"), Icons.Outlined.PhotoCamera, Modifier.weight(1f)) { pick("photo") }; if (vid) Tile(T("영상 찍기", "Record video"), Icons.Outlined.Videocam, Modifier.weight(1f)) { pick("video") } } }
            is Ask.App -> { var al by remember { mutableStateOf(false) }; AskHead(a.tab, host); Txt(if (a.app != null) T("${a.app} 앱을 열까요?", "Open ${a.app}?") else T("다른 앱을 열까요?", "Open another app?"), Modifier.padding(horizontal = 12.dp, vertical = 4.dp), 18, bold = true); Sub(a.url, Modifier.padding(horizontal = 12.dp), 3); Box(Modifier.padding(horizontal = 12.dp)) { NowToggle(T("이 사이트에서는 다시 묻지 않기", "Don't ask again on this site"), on = al) { al = it } }; Btns { NowBtn(if (a.back != null) T("웹에서 계속", "Stay on web") else T("열지 않기", "Don't open"), kind = Kind.QUIET) { end(); a.done(false, al) }; NowBtn(T("열기", "Open"), kind = Kind.FILL) { end(); a.done(true, al) } } }
            is Ask.Down -> { var n by remember { mutableStateOf(a.d.name) }; AskHead(a.tab, Urls.host(a.d.url).ifEmpty { host }); Txt(T("이 파일을 받을까요?", "Download this file?"), Modifier.padding(horizontal = 12.dp, vertical = 4.dp), 18, bold = true); Field(n, { n = it }, T("파일 이름", "File name"), Modifier.padding(8.dp)); Sub((if (a.d.size > 0) Fmt.size(a.d.size) else T("크기 모름", "Unknown size")) + "  ·  " + T("다운로드 폴더의 ConNet", "Downloads/ConNet"), Modifier.padding(horizontal = 12.dp)); if (n.substringAfterLast('.').lowercase() in Downloads.RISKY) Txt(T("이 기기를 바꿀 수 있는 파일입니다. 믿는 곳에서만 받으세요.", "This file can change your device. Only take it from places you trust."), Modifier.padding(horizontal = 12.dp, vertical = 6.dp), 14, l.warn); if (Downloads.list.any { it.name == n && it.st == "done" }) Sub(T("같은 이름의 파일을 이미 받았습니다.", "You already have a file with this name."), Modifier.padding(horizontal = 12.dp, vertical = 2.dp)); Btns { NowBtn(T("받지 않기", "Cancel"), kind = Kind.QUIET) { end(); a.done(false, "") }; NowBtn(T("받기", "Download"), kind = Kind.FILL) { end(); a.done(true, n) } } }
            is Ask.Pick -> { Txt(a.title, Modifier.padding(horizontal = 12.dp, vertical = 4.dp), 18, bold = true); if (a.text.isNotEmpty()) Sub(a.text, Modifier.padding(horizontal = 12.dp)); for ((k, n) in a.items) Row1(n, icon = Acts.get(k)?.icon) { end(); a.done(k) } }
            is Ask.Write -> { var x by remember { mutableStateOf(a.value) }; Txt(a.title, Modifier.padding(horizontal = 12.dp, vertical = 4.dp), 18, bold = true); Field(x, { x = it }, a.hint.ifEmpty { a.title }, Modifier.padding(8.dp).heightIn(max = 380.dp), many = a.many, mono = a.many, focus = true) { end(); a.done(x) }; Btns { NowBtn(T("취소", "Cancel"), kind = Kind.QUIET) { end(); a.done(null) }; NowBtn(T("저장", "Save"), kind = Kind.FILL) { end(); a.done(x) } } }
        }
    }
}

// ── 오류 화면 ──
@Composable
fun ErrorPage(t: Tab, e: PageError) {
    val l = LocalLook.current; val host = Urls.host(e.url); val warn = e.kind in setOf("ssl", "danger", "blocked", "http"); var sure by remember(e) { mutableStateOf<(() -> Unit)?>(null) }; val local = Urls.isLocal(host); val site = Risks.keyOf(e.url).substringAfter("://").let { Urls.safeIdn(it.removeSuffix(":443")) }
    val road = if (e.kind == "net" || e.kind == "dns") Roads.said(e.url, e.detail) else null; val (title, text) = road ?: when (e.kind) {
        "offline" -> T("인터넷에 연결되어 있지 않습니다", "You're offline") to T("와이파이나 모바일 데이터를 확인한 뒤 다시 시도하세요.", "Check Wi-Fi or mobile data, then try again."); "dns" -> T("이 주소를 찾을 수 없습니다", "Address not found") to T("주소를 잘못 적었거나 없어진 사이트일 수 있습니다.", "It may be mistyped, or the site is gone."); "ssl" -> (e.title ?: T("이 사이트가 맞는지 확인할 수 없습니다", "Can't confirm this is the real site")) to e.detail.ifEmpty { T("보안 연결을 맺지 못했습니다.", "A secure connection could not be made.") }
        "http" -> T("암호화 연결이 되지 않습니다", "No encrypted connection") to T("이대로 열면 오가는 내용을 같은 네트워크의 다른 사람이 볼 수 있습니다.", "If you continue, others on the network could read what you send."); "danger" -> T("위험한 사이트입니다", "Dangerous site") to e.detail; "blocked" -> T("차단 목록에 있는 페이지입니다", "This page is on a block list") to T("규칙: ", "Rule: ") + e.detail; "crash" -> T("페이지가 자꾸 멈춥니다", "This page keeps stopping") to if (e.detail == "memory") T("기기의 메모리가 모자랍니다. 다른 탭을 닫고 다시 열어 보세요.", "The device ran out of memory. Close other tabs and try again.") else T("이 페이지를 그리다가 두 번 멈췄습니다. 되풀이해서 열지 않고 기다립니다.", "The page engine stopped twice here. ConNet will not keep reopening it.")
        else -> T("사이트에 연결하지 못했습니다", "Couldn't connect") to T("사이트가 꺼져 있거나 연결이 불안정합니다.", "The site is down or the connection is unstable.") }
    Column(Modifier.fillMaxSize().background(l.window).verticalScroll(rememberScrollState()).padding(horizontal = 26.dp), Arrangement.Center) {
        Icon(if (warn) Icons.Outlined.GppMaybe else if (e.kind == "offline") Icons.Outlined.WifiOff else Icons.Outlined.LinkOff, null, Modifier.size(44.dp), tint = if (warn) l.danger else l.sub); Spacer(Modifier.height(16.dp)); Txt(title, size = 23, bold = true); Spacer(Modifier.height(4.dp)); Txt(if (e.kind == "ssl") site else host, color = l.sub, bold = true); Spacer(Modifier.height(12.dp)); Txt(text, color = l.sub)
        Spacer(Modifier.height(20.dp)); FlowRow(horizontalArrangement = Arrangement.spacedBy(8.dp), verticalArrangement = Arrangement.spacedBy(8.dp)) {
            if (warn) NowBtn(T("돌아가기", "Go back"), kind = Kind.FILL) { val b = e.back; if (b != null) b() else { t.error = null; val w = t.web; if (w != null && Urls.isWeb(w.url.orEmpty()) && w.url != e.url) { t.url = w.url!!; t.title = w.title.orEmpty() } else if (w?.canBack() == true) w.step(-1) else Browser.close(t, undo = false) } }
            else NowBtn(T("다시 시도", "Try again"), kind = Kind.FILL, icon = Icons.Outlined.Refresh) { if (e.go != null) e.go.invoke() else t.reload() }
            if (e.kind == "crash") { if (t.canBack) NowBtn(T("앞 페이지로", "Previous page")) { t.wakeBack() }; NowBtn(T("탭 닫기", "Close tab")) { Browser.close(t) }; if (!Opts.on("engine.plain")) NowBtn(T("엔진 부담 줄이고 다시", "Retry with lighter engine use")) { Opts.set("engine.plain", true); t.calmDown(); e.go?.invoke() } }
            if (e.kind == "net" && Roads.offer(e.url, e.detail)) NowBtn(T("우회해서 열기", "Open with bypass")) { Roads.detour(t, e.url) }; if (road != null && Roads.on && Roads.why(host) in setOf("dns", "blocked")) NowBtn(T("DNS 서버 고르기", "Choose a DNS server")) { Roads.choose { t.reload() } }
            if (e.kind == "dns" || e.kind == "net") { NowBtn(T("이 이름으로 검색", "Search for it")) { t.load(Search.default().of(host)) }; if (Urls.isWeb(e.url)) NowBtn(T("보관된 페이지 찾기", "Find an archived copy")) { t.load("https://web.archive.org/web/" + e.url) } }
            val direct = e.kind == "blocked" || e.kind == "http" || e.kind == "ssl" && local; if (warn && e.go != null) { if (direct) NowBtn(T("그래도 열기", "Open anyway")) { e.go.invoke() } else NowBtn(T("그래도 열기…", "Open anyway…"), kind = if (e.kind == "danger") Kind.QUIET else Kind.LINE) { sure = e.go } }
            if (e.keep != null) NowBtn(if (t.hidden) T("이 페이지에서 보안 위험 띄우지 않기", "Don't warn about this page again") else T("이 사이트를 영구적으로 신뢰함", "Always trust this site")) { if (direct) e.keep.invoke() else sure = e.keep }
        }
        if (e.keep != null) { Spacer(Modifier.height(10.dp)); Sub(if (t.hidden) T("개인 · 임시 탭이라, 띄우지 않기를 골라도 이 탭을 닫을 때까지만 기억합니다.", "This is a private or temporary tab: \"Don't warn\" is remembered only until you close it.") else if (e.kind == "http") T("영구적으로 신뢰하면 이 주소는 다시 묻지 않고 엽니다.", "If you always trust it, this address opens without asking again.") else T("영구적으로 신뢰하면 이 주소는 다시 묻지 않고 엽니다. 인증서가 바뀌거나 다른 문제가 생기면 다시 알립니다.", "If you always trust it, this address opens without asking again. You are warned again if the certificate changes or something else goes wrong.")) }
        sure?.let { run -> Spacer(Modifier.height(16.dp)); Txt(T("위험을 알고 있고, 이 사이트를 직접 확인할 수 있을 때만 여세요.", "Only continue if you understand the risk and can verify this site yourself."), size = 14, color = l.danger); NowBtn(T("위험을 알고 열기", "I understand, open"), kind = Kind.DANGER, modifier = Modifier.padding(top = 8.dp)) { run() }; if (run === e.keep) Sub(T("다음부터 이 문제로는 알리지 않습니다.", "You won't be warned about this problem again."), Modifier.padding(top = 6.dp)) }
        if (e.detail.isNotEmpty() && !warn && e.detail != "memory") { Spacer(Modifier.height(18.dp)); Sub(e.detail) }
    }
}

// ── 새 탭: 조용하고 쓸모 있게 ──
@Composable
fun StartPage(t: Tab) {
    val l = LocalLook.current; var top by remember { mutableStateOf(emptyList<Visit>()) }; Marks.ver; LaunchedEffect(Browser.changed) { top = kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.IO) { Hist.find("", 40, top = true).filter { !Hist.habits.isBarred('s', it.url) }.distinctBy { Urls.site(it.url) }.take(8) } }
    Column(Modifier.fillMaxSize().background(l.window).verticalScroll(rememberScrollState(), reverseScrolling = !Ui.barTop).padding(horizontal = 18.dp, vertical = 14.dp), Arrangement.spacedBy(8.dp, if (Ui.barTop) Alignment.Top else Alignment.Bottom), Alignment.CenterHorizontally) {
        Column(Modifier.widthIn(max = 640.dp).fillMaxWidth(), Arrangement.spacedBy(8.dp)) {
            if (t.mode != Mode.NORMAL) { Icon(if (t.mode == Mode.TEMP) Icons.Outlined.Timer else Icons.Outlined.VisibilityOff, null, Modifier.size(34.dp), tint = l.sub); Txt(if (t.mode == Mode.TEMP) T("임시 탭", "Temporary tab") else T("개인 탭", "Private tab"), size = 22, bold = true); Txt(if (t.mode == Mode.TEMP) T("이 탭은 다른 탭으로 옮겨 가고 ${Opts.int("temp.min")}분이 지나면 스스로 닫힙니다. 쿠키와 방문 기록은 남지 않습니다.", "Closes by itself ${Opts.int("temp.min")} minutes after you leave it. Cookies and history are not kept.") else T("방문 기록과 쿠키가 이 기기에 남지 않습니다. 회사 · 학교 · 통신사와 사이트는 여전히 접속을 볼 수 있습니다. 받은 파일은 남습니다.", "History and cookies are not kept on this device. Your network and the sites can still see your visits. Downloaded files stay."), color = l.sub); Spacer(Modifier.height(10.dp)) }
            else {
                if (Opts.on("newtab.open")) { val rest = Browser.tabs.filter { it !== t && !it.start && !it.hidden }.sortedByDescending { it.used }.take(3); if (rest.isNotEmpty()) { Sub(T("열어 둔 탭", "Open tabs"), Modifier.padding(start = 12.dp, top = 6.dp)); for (x in rest) Row1(x.name, x.host, lead = { SiteIcon(x.host, x.icon, 22.dp) }, end = { Sub(Fmt.ago(x.used)) }) { Browser.select(x); if (t.start) Browser.close(t, undo = false) } } }
                if (Opts.on("newtab.dial")) { val pins = Marks.list.filter { it.folder == T("새 탭", "New tab") }.map { it.url to it.title }; val l2 = (pins + top.map { it.url to it.title }).distinctBy { Urls.site(it.first) }.take(8); if (l2.isNotEmpty()) { Sub(T("자주 가는 곳", "Frequently visited"), Modifier.padding(start = 12.dp, top = 6.dp)); val n = if (LocalConfiguration.current.screenWidthDp >= 600) 8 else 4; for (r in l2.chunked(n)) Row(Modifier.fillMaxWidth(), Arrangement.spacedBy(8.dp)) { for ((u, n2) in r) Column(Modifier.weight(1f).clip(RoundedCornerShape(14.dp)).background(l.surface).border(1.dp, l.line, RoundedCornerShape(14.dp)).combinedClickable(onLongClick = { Ui.buzz(); Ui.ask(Ask.Pick(null, n2.ifBlank { Urls.host(u) }, Urls.pretty(u), listOf("pin" to if (pins.any { it.first == u }) T("고정 풀기", "Unpin") else T("여기 고정", "Pin here"), "hide" to T("방문 기록에서 지우기", "Remove from history"))) { k -> val f = T("새 탭", "New tab"); if (k == "pin") { val m = Marks.list.find { it.url == u && it.folder == f }; if (m != null) Marks.remove(m) else Marks.put(null, Mark(u, n2.ifBlank { Urls.host(u) }, f)) } else if (k == "hide") { Hist.remove(Hist.find(Urls.host(u), 500).filter { Urls.site(it.url) == Urls.site(u) }.map { it.id }); Browser.changed++ } }) }) { t.load(u) }.padding(horizontal = 4.dp, vertical = 12.dp), Arrangement.spacedBy(7.dp), Alignment.CenterHorizontally) { SiteIcon(Urls.host(u), null, 26.dp); Txt(Urls.site(u).substringBefore('.'), size = 12, lines = 1) }; repeat(n - r.size) { Spacer(Modifier.weight(1f)) } } } }
                if (top.isEmpty() && Browser.tabs.size < 2 && Marks.list.isEmpty()) { Txt(T(if (Ui.barTop) "위의 주소 표시줄을 눌러 주소나 검색어를 입력하세요." else "아래 막대를 눌러 주소나 검색어를 입력하세요.", "Tap the bar to enter an address or search."), color = l.sub, m = Modifier.padding(12.dp)) }
            }
            if (Lists.state.isNotEmpty()) Sub(Lists.state, Modifier.padding(start = 12.dp))
        }
    }
}

// ── 읽기 모드 ──
@Composable
fun ReaderView(t: Tab, a: Article) {
    val l = LocalLook.current; val st = rememberLazyListState(); val size = Opts.num("reader.size").toFloat(); val serif = Opts.on("reader.serif"); val at = Speak.at; LaunchedEffect(at) { if (at >= 0) st.animateScrollToItem(maxOf(0, at)) }; val fam = if (serif) FontFamily.Serif else null; val spoken = remember(a) { listOf(a.title) + a.blocks.map { if (it.first == "img") "" else it.second } }
    Column(Modifier.fillMaxSize().background(l.window)) {
        Box(Modifier.weight(1f)) { androidx.compose.foundation.text.selection.SelectionContainer { LazyColumn(Modifier.fillMaxSize(), st, contentPadding = PaddingValues(vertical = 28.dp)) {
            item { Column(Modifier.fillMaxWidth().wrapContentWidth().widthIn(max = 720.dp).fillMaxWidth().background(if (at == 0) l.marker else Color.Transparent).padding(horizontal = 22.dp)) { androidx.compose.material3.Text(a.title, color = l.text, fontSize = (size * 1.45f).sp, lineHeight = (size * 1.95f).sp, fontFamily = fam, fontWeight = FontWeight.Bold); Sub(listOf(a.by, t.host, T("${a.minutes}분 읽기", "${a.minutes} min read")).filter { it.isNotBlank() }.joinToString("  ·  "), Modifier.padding(top = 9.dp, bottom = 20.dp)) } }
            itemsIndexed(a.blocks) { i, (k, s) -> Box(Modifier.fillMaxWidth().wrapContentWidth().widthIn(max = 720.dp).fillMaxWidth().background(if (at == i + 1) l.marker else Color.Transparent).padding(horizontal = 22.dp, vertical = (size * .42f).dp)) { when (k) { "img" -> NetImage(s, t); "h" -> androidx.compose.material3.Text(s, color = l.text, fontSize = (size * 1.2f).sp, lineHeight = (size * 1.7f).sp, fontFamily = fam, fontWeight = FontWeight.Bold, modifier = Modifier.padding(top = 12.dp)); "pre" -> androidx.compose.material3.Text(s, Modifier.fillMaxWidth().background(l.surface2, RoundedCornerShape(10.dp)).horizontalScroll(rememberScrollState()).padding(13.dp), color = l.text, fontSize = (size * .78f).sp, fontFamily = FontFamily.Monospace); else -> androidx.compose.material3.Text(if (k == "li") "•  $s" else s, Modifier.then(if (k == "q") Modifier.padding(start = 16.dp) else Modifier), color = if (k == "q" || k == "c") l.sub else l.text, fontSize = (if (k == "c") size * .82f else size).sp, lineHeight = (size * 1.72f).sp, fontFamily = fam) } } }
        } } }
        Row(Modifier.fillMaxWidth().background(l.surface).horizontalScroll(rememberScrollState()).padding(horizontal = 6.dp), verticalAlignment = Alignment.CenterVertically) { IconBtn(Icons.Outlined.TextDecrease, T("글자 작게", "Smaller text")) { Opts.set("reader.size", maxOf(13.0, size - 1.0)) }; IconBtn(Icons.Outlined.TextIncrease, T("글자 크게", "Larger text")) { Opts.set("reader.size", minOf(34.0, size + 1.0)) }; IconBtn(Icons.Outlined.FontDownload, T("글꼴 바꾸기", "Change font"), on = serif) { Opts.set("reader.serif", !serif) }; IconBtn(if (at >= 0) Icons.Outlined.Stop else Icons.AutoMirrored.Outlined.VolumeUp, if (at >= 0) T("읽기 멈춤", "Stop reading") else T("소리 내어 읽기", "Read aloud"), on = at >= 0) { if (at >= 0) Speak.stop() else Speak.start(spoken, st.firstVisibleItemIndex) }; val on = Sites.get(t.site, "reader") == "on"; IconBtn(Icons.Outlined.PushPin, T("이 사이트는 늘 읽기 모드로", "Always use reader here"), on = on) { Sites.set(t.site, "reader", if (on) null else "on", !t.hidden); Ui.toast(if (on) T("이 사이트의 자동 읽기 모드를 껐습니다", "Automatic reader off for this site") else T("이 사이트의 글은 늘 읽기 모드로 엽니다", "Articles here will open in reader")) }; IconBtn(Icons.Outlined.Close, T("읽기 모드 끄기", "Close reader")) { t.reader = false; Speak.stop() } }
    }
}
/** 본문 그림: 차단을 거쳐 받고 화면 폭에 맞게 줄여 둠 */
@Composable
private fun NetImage(u: String, t: Tab) { val b by produceState<android.graphics.Bitmap?>(null, u) { value = kotlinx.coroutines.withContext(kotlinx.coroutines.Dispatchers.IO) { runCatching { val c = java.net.URL(u).openConnection() as java.net.HttpURLConnection; c.connectTimeout = 9000; c.readTimeout = 9000; c.setRequestProperty("User-Agent", Agent.mobile); c.setRequestProperty("Referer", Urls.origin(t.url) + "/"); val d = c.inputStream.use { it.readNBytes2(12_000_000) }; val o = android.graphics.BitmapFactory.Options(); o.inJustDecodeBounds = true; android.graphics.BitmapFactory.decodeByteArray(d, 0, d.size, o); o.inJustDecodeBounds = false; o.inSampleSize = maxOf(1, Integer.highestOneBit(maxOf(1, o.outWidth / 1080))); android.graphics.BitmapFactory.decodeByteArray(d, 0, d.size, o) }.getOrNull() } }
    b?.takeIf { it.width > 60 }?.let { Image(it.asImageBitmap(), null, Modifier.fillMaxWidth().clip(RoundedCornerShape(10.dp)), contentScale = ContentScale.FillWidth) } }
private fun java.io.InputStream.readNBytes2(max: Int): ByteArray { val o = java.io.ByteArrayOutputStream(); val b = ByteArray(32768); while (o.size() < max) { val n = read(b); if (n < 0) break; o.write(b, 0, n) }; return o.toByteArray() }

// ── 사이트 판 ──
/** 임시 탭: 언제 닫히는지, 바꾸기, 보통 탭으로 남기기 */
@Composable
private fun TempCard(t: Tab) { val l = LocalLook.current; val m = Opts.int("temp.min")
    Column(Modifier.fillMaxWidth().clip(RoundedCornerShape(12.dp)).background(l.surface2).padding(horizontal = 13.dp, vertical = 10.dp)) { Txt(T("임시 탭", "Temporary tab"), size = 14, bold = true); Txt(if (t.until > 0) tempLeft(t) else if (t.until < 0) T("직접 닫을 때까지 둡니다", "Stays until you close it") else T("다른 탭으로 가고 ${m}분이 지나면 닫힙니다", "Closes $m min after you leave it"), size = 14); Sub(T("닫히면 쿠키와 기록이 함께 지워집니다.", "Cookies and history go with it.")) }
    FlowRow(Modifier.padding(vertical = 8.dp), Arrangement.spacedBy(8.dp), Arrangement.spacedBy(8.dp)) { NowBtn(T("닫는 때", "When to close")) { Ui.ask(Ask.Pick(null, T("언제 닫을까요?", "When should it close?"), "", listOf("0" to T("다른 탭으로 가고 ${m}분 뒤", "$m min after leaving it")) + listOf(5, 10, 30, 60, 180).map { "$it" to if (it < 60) T("지금부터 ${it}분 뒤", "In $it minutes") else T("지금부터 ${it / 60}시간 뒤", "In ${it / 60} h") } + ("-1" to T("직접 닫을 때까지", "When I close it"))) { k -> if (k != null) Browser.tempSet(t, k.toInt()) }) }; if (Urls.isWeb(t.url)) NowBtn(T("보통 탭으로 남기기", "Keep as a normal tab"), kind = Kind.QUIET) { Ui.sheet = null; Browser.tempKeep(t) } } }

@Composable
fun SiteSheet(t: Tab) = Panel({ Ui.sheet = null }) {
    val l = LocalLook.current; val s = t.site; val keep = !t.hidden; Sites.get(s, "shield"); val risk = t.unsafe; val bad = t.url.startsWith("http://") || t.error?.kind == "ssl" || risk != null
    fun set(k: String, v: String?) { Sites.set(s, k, v, keep) }
    Row(Modifier.padding(horizontal = 8.dp, vertical = 6.dp), Arrangement.spacedBy(13.dp), Alignment.CenterVertically) { SiteIcon(t.host, t.icon, 34.dp, t.mode); Column(Modifier.weight(1f)) { Txt(Urls.safeIdn(t.host), size = 18, bold = true, lines = 3); Txt(if (t.riskKept) T("신뢰하는 사이트", "Trusted site") else if (risk != null) T("안전하지 않음", "Not secure") else if (t.error?.kind == "ssl") T("인증서를 믿을 수 없음", "Untrusted certificate") else if (bad) T("암호화되지 않은 연결", "Not encrypted") else { val c = t.web?.certificate; T("암호화된 연결", "Encrypted") + (c?.issuedBy?.oName?.takeIf { it.isNotBlank() }?.let { "  ·  $it" } ?: "") }, size = 13, color = if (t.riskKept) l.trust else if (bad) l.danger else l.sub, lines = 2) } }
    if (risk != null) { Column(Modifier.fillMaxWidth().clip(RoundedCornerShape(12.dp)).background(l.surface2).padding(horizontal = 13.dp, vertical = 10.dp)) { Txt(risk.shown, size = 14, bold = true); Txt(Risks.say(risk.kind), size = 14); if (!risk.http) Sub(T("인증서 지문  ", "Certificate fingerprint  ") + Risks.short(risk.print)); Sub(if (risk === t.once) T("이 사이트에 있는 동안만 열어 둠", "Open only while you stay on this site") else if (t.riskKept) T("${Risks.day(risk.time)} 부터 영구적으로 신뢰함", "Always trusted since ${Risks.day(risk.time)}") else T("${Risks.day(risk.time)} 부터 띄우지 않음", "No warning since ${Risks.day(risk.time)}") + if (t.hidden) T(" (이 탭을 닫을 때까지)", " (until this tab closes)") else ""); Sub(T("이 페이지에서는 비밀번호를 자동으로 채우지 않습니다.", "Passwords are not filled in automatically on this page.")) }
        FlowRow(Modifier.padding(vertical = 8.dp), Arrangement.spacedBy(8.dp), Arrangement.spacedBy(8.dp)) { NowBtn(T("다시 경고하기", "Warn me again")) { Ui.sheet = null; t.warnAgain() }; if (!t.hidden) NowBtn(T("신뢰하는 사이트 목록", "Trusted sites"), kind = Kind.QUIET) { Ui.open("risks") } } }
    if (t.mode == Mode.TEMP) TempCard(t)
    NowToggle(T("이 사이트에서 차단", "Blocking on this site"), if (t.cfg.on) T("이 페이지에서 ${t.blocked}개를 막았습니다", "Blocked ${t.blocked} on this page") else T("꺼져 있음 · 광고와 추적기가 그대로 보입니다", "Off · ads and trackers load"), t.cfg.on) { set("shield", if (it == Opts.on("shield.on")) null else if (it) "on" else "off"); t.reload() }
    if (Yt.isYt(t.host) || t.host == Yt.HOST) { Yt.ver; val y = Yt.on; LaunchedEffect(Unit) { Yt.last(t)?.let(Yt::ask) }
        if (t.cfg.on || t.host == Yt.HOST) NowToggle(T("유튜브 광고 차단", "Block YouTube ads"), if (y) T("지금 쓰는 방법: ", "Current method: ") + Yt.modeName else null, y) { Opts.set("yt.on", it); t.reload() }
        if (y) Column(Modifier.padding(vertical = 4.dp)) { YtWay { t.reload() } }
        if (y) { val m = Yt.last(t); if (m != null && m.chan.isNotEmpty()) NowToggle(T("이 채널은 광고 보기", "Show ads for this channel"), m.name.ifEmpty { m.chan }, Yt.allowed(m.chan)) { Yt.setAllow(m.chan, m.name, it); t.reload() } }
        FlowRow(Modifier.padding(vertical = 6.dp), Arrangement.spacedBy(8.dp), Arrangement.spacedBy(8.dp)) { if (y) NowBtn(T("강제 우회 (다른 방법으로 다시 열기)", "Force another method")) { Ui.sheet = null; Yt.hand(t) }; if (t.host != Yt.HOST) NowBtn(T("간단 재생기로 보기", "Simple player")) { Ui.sheet = null; Yt.small(t) }; NowBtn(T("유튜브 광고 설정", "YouTube ad settings"), kind = Kind.QUIET) { Ui.open("youtube") } } }
    if (t.hosts.isNotEmpty()) { var all by remember { mutableStateOf(false) }; val h = t.hosts.entries.sortedByDescending { it.value }; Column(Modifier.fillMaxWidth().clip(RoundedCornerShape(12.dp)).background(l.surface2).clickable { all = !all }.padding(horizontal = 13.dp, vertical = 9.dp)) { for (e in h.take(if (all) 40 else 3)) Row { Txt(e.key, Modifier.weight(1f), 13, lines = 1); Sub(e.value.toString()) }; if (h.size > 3 && !all) Sub(T("${h.size - 3}곳 더 보기", "${h.size - 3} more")) } }
    Spacer(Modifier.height(8.dp)); Row(horizontalArrangement = Arrangement.spacedBy(7.dp)) { val z = Sites.get(s, "zoom")?.toIntOrNull() ?: Opts.int("zoom.def"); val m = Modifier.weight(1f); Tile("−", Icons.Outlined.TextDecrease, m) { Acts.zoom(-10) }; Tile("$z%", Icons.Outlined.FormatSize, m) { Acts.zoom(0) }; Tile("+", Icons.Outlined.TextIncrease, m) { Acts.zoom(10) }; Tile(T("PC 화면", "Desktop"), Icons.Outlined.DesktopWindows, m, Sites.eff(s, "desktop", "desktop") == "on") { Acts.run("desktop") }; Tile(T("어둡게", "Darken"), Icons.Outlined.DarkMode, m, (Sites.get(s, "dark") ?: if (Opts.on("dark.pages")) "on" else "off") == "on") { Acts.run("darkpage") } }
    @Composable fun tog(k: String, opt: String, title: String, sub: String?, onV: String, offV: String) { val v = (if (k == "cookies") Sites.cookies(s) else Sites.eff(s, k, opt)) == onV; NowToggle(title, sub, v) { x -> val n = if (x) onV else offV; val d = if (k == "cookies" && s in Sites.twins) "all" else Opts[opt].let { if (it is Boolean) (if (it) "on" else "off") else it.toString() }; set(k, if (n == d) null else n); t.reload() } }
    tog("js", "js.on", T("자바스크립트", "JavaScript"), T("끄면 많은 사이트가 제대로 움직이지 않습니다", "Many sites break without it"), "on", "off"); if (Roads.can) NowToggle(T("막힌 사이트 우회", "Bypass for blocked sites"), T("이름을 나누어 보냅니다. 페이지를 다시 엽니다", "Sends the name in pieces. The page reloads"), Roads.detours(t.pageHost)) { Roads.site(s, it); t.reload() }; tog("cookies", "cookies", T("다른 회사의 쿠키 막기", "Block third-party cookies"), T("끼워 넣은 로그인이 안 되면 끄세요", "Turn off if embedded sign-in fails"), "third", "all"); tog("fp", "fp", T("기기 정보 흐리기", "Blur device details"), T("그림 · 소리로 기기를 알아보는 것을 방해합니다", "Hinders canvas and audio fingerprinting"), "std", "off"); tog("cosmetic", "shield.cosmetic", T("광고 자리 숨기기", "Hide ad spaces"), null, "on", "off")
    val pk = Perms.keys.filter { Sites.get(s, "perm.$it") != null }; for (k in pk) { val v = Sites.get(s, "perm.$k") == "allow"; NowToggle(Perms.name(k), if (v) T("허용됨", "Allowed") else T("거절됨", "Blocked"), v) { set("perm.$k", if (it) "allow" else "block") } }
    Fixes.ver; if (Opts.on("fix.on") && Fixes.forUrl(t.url).isNotEmpty()) NowToggle(T("고친 모습으로 보기", "Use my changes"), T("끄면 이 페이지를 떠날 때까지 원래 모습으로 보입니다", "Off: shows the original until you leave this page"), !t.fixOff) { t.fixOff = !it; t.web?.fixes() }
    val bg = Media.allowed(t); NowToggle(T("백그라운드 재생", "Background playback"), if (Media.yt(t)) Media.why else T("앱을 나가거나 화면을 꺼도 이어 냅니다", "Keeps playing outside the app or with the screen off"), bg) { Media.allow(t, it) }
    NowToggle(T("이 사이트의 탭은 내리지 않기", "Never unload tabs of this site"), on = Sites.get(s, "sleep") == "never") { set("sleep", if (it) "never" else null) }
    FlowRow(Modifier.padding(top = 8.dp), Arrangement.spacedBy(8.dp), Arrangement.spacedBy(8.dp)) { NowBtn(T("쿠키와 저장된 자료 지우기", "Clear cookies and data")) { Ui.ask(Ask.Yes(t, T("$s 의 자료를 지울까요?", "Clear data of $s?"), T("이 사이트에서 로그아웃되고 장바구니 같은 것이 사라집니다.", "You'll be signed out and things like carts are lost."), T("지우기", "Clear"), true) { if (it) PageDo.clearSite(t) { Ui.sheet = null; t.reload(); Ui.toast(T("지웠습니다", "Cleared")) } }) }; NowBtn(T("요청 기록", "Requests")) { Ui.sheet = null; Ui.open("devlog") }; if (Sites.all()[s] != null) NowBtn(T("이 사이트 설정 되돌리기", "Reset this site"), kind = Kind.QUIET) { Sites.forget(s); t.reload() } }
}

/** 주소 표시줄을 누르고 있을 때 (일반 방식) */
@Composable
fun AddrSheet(t: Tab) = Panel({ Ui.sheet = null }) {
    val clip = remember { runCatching { App.ctx.getSystemService(android.content.ClipboardManager::class.java).takeIf { it.primaryClipDescription?.hasMimeType("text/*") == true } }.getOrNull() }
    if (!t.start) { Row1(T("주소 복사", "Copy address"), Urls.pretty(t.url).take(120), Icons.Outlined.ContentCopy) { Ui.sheet = null; Acts.run("copyurl") }; Row1(T("공유", "Share"), icon = Icons.Outlined.Share) { Ui.sheet = null; Acts.run("share") } }
    if (clip != null) Row1(T("붙여넣고 이동", "Paste and go"), icon = Icons.Outlined.ContentPaste) { val s = clip.primaryClip?.getItemAt(0)?.coerceToText(App.ctx)?.toString()?.trim()?.take(4000); Ui.sheet = null; if (!s.isNullOrEmpty()) Browser.enter(s, false) }
    Row1(if (Ui.barTop) T("주소 표시줄을 아래로 옮기기", "Move address bar to the bottom") else T("주소 표시줄을 위로 옮기기", "Move address bar to the top"), icon = if (Ui.barTop) Icons.Outlined.VerticalAlignBottom else Icons.Outlined.VerticalAlignTop) { Ui.sheet = null; Ui.moveBar() }
    if (Opts.on("hand.on")) Row1(T("빠른 메뉴", "Quick menu"), icon = Icons.Outlined.Adjust) { Ui.sheet = null; Ui.ring = Ring(Ui.barAt + Offset((Ui.stage?.width ?: 0) / 2f, 0f), false) }
}

// ── 메뉴: 자주 쓰는 것은 큰 자리, 나머지는 묶음별 ──
@Composable
fun MenuSheet() = Panel({ Ui.sheet = null }) {
    val t = Browser.cur; val l = LocalLook.current; val pg = t != null && !t.start; val m = Modifier.weight(1f); @Composable fun RowScope.A(id: String, label: String? = null, on: Boolean = false, en: Boolean = true) { val a = Acts.get(id)!!; Tile(label ?: a.name, a.icon, Modifier.weight(1f), on, en && (!a.web || pg)) { Ui.sheet = null; Acts.run(id) } }; val gap = Arrangement.spacedBy(7.dp)
    if (pg) Row(Modifier.fillMaxWidth().padding(horizontal = 6.dp, vertical = 4.dp), Arrangement.spacedBy(10.dp), Alignment.CenterVertically) { SiteIcon(t!!.host, t.icon, 22.dp, t.mode); Column(Modifier.weight(1f)) { Txt(t.name, size = 14, lines = 1); Sub(t.host, lines = 1) } }
    if (t != null && t.sound) NowToggle(T("백그라운드 재생", "Background playback"), if (Media.yt(t)) Media.why else T("앱을 나가거나 화면을 꺼도 이어 냅니다", "Keeps playing outside the app or with the screen off"), Media.allowed(t)) { Media.allow(t, it) }
    if (pg && Floats.can(t)) Row(Modifier.padding(bottom = 7.dp), gap) { A("pip"); A("float") }
    Column(verticalArrangement = gap) {
        Row(horizontalArrangement = gap) { A("back", en = t?.canBack == true); A("forward", en = t?.canForward == true); A("reload", if (t != null && t.progress < 100) T("멈춤", "Stop") else null); A("star", if (t != null && Marks.has(t.url)) T("모음에 있음", "In collection") else T("모음에 넣기", "Collect"), t != null && Marks.has(t.url)) }
        Row(horizontalArrangement = gap) { A("newtab"); A("private"); A("temp"); A("reopen", en = Browser.undos.isNotEmpty()) }
        Row(horizontalArrangement = gap) {
            Tile(T("멀티 뷰", "Multi-view"), Icons.Outlined.VerticalSplit, Modifier.weight(1f), on = Browser.split != null) {
                Ui.sheet = null
                val c = Browser.cur
                val choices = Browser.tabs.filter { it !== c && it !== Browser.split && it.mode == c?.mode && !it.start && it !== Floats.tab }
                if (c == null || c.start || choices.isEmpty()) {
                    Ui.toast(T("같은 모드에서 웹페이지를 두 개 이상 열어 주세요", "Open at least two pages in the same mode"))
                } else {
                    val title = if (Browser.split == null) T("함께 볼 탭", "Choose another tab") else T("옆 탭 바꾸기", "Replace the other tab")
                    Ui.ask(Ask.Pick(null, title, "", choices.map { it.id to it.name }) { id ->
                        val other = choices.find { it.id == id }
                        if (Browser.cur === c && other != null && other in Browser.tabs && !other.start && other !== Floats.tab) Browser.pair(c, other)
                    })
                }
            }
            if (Browser.split != null) {
                Tile(T("반반 보기", "Equal panes"), Icons.Outlined.VerticalSplit, Modifier.weight(1f)) { Ui.stage?.split(.5f); Ui.sheet = null }
                A("unpair", T("멀티 뷰 끝내기", "End multi-view"))
            }

        }
        if (Browser.split != null) Row(horizontalArrangement = gap) {
            val stage = Ui.stage
            Tile(T("2분할 좌우", "Side by side"), Icons.Outlined.VerticalSplit, Modifier.weight(1f), on = stage?.horizontal == true) { stage?.orient(true); Ui.sheet = null }
            Tile(T("2분할 상하", "Stacked"), Icons.Outlined.HorizontalSplit, Modifier.weight(1f), on = stage?.horizontal == false) { stage?.orient(false); Ui.sheet = null }
            Tile(T("자동 배치", "Automatic"), Icons.Outlined.ScreenRotation, Modifier.weight(1f), on = stage?.horizontal == null) { stage?.orient(null); Ui.sheet = null }
        }
        Row(horizontalArrangement = gap) { A("find", T("찾기", "Find")); A("reader"); A("translate"); A("share") }
        Row(horizontalArrangement = gap) { A("marks"); A("history"); A("downloads", if (Downloads.busy > 0) T("받는 중 ${Downloads.busy}", "Getting ${Downloads.busy}") else null, Downloads.busy > 0); A("settings") }
        Row(horizontalArrangement = gap) { A("follow", T("바뀌면 알리기", "Tell me")); Follows.ver; A("follows", T("바뀐 곳", "Changes") + Follows.fresh.let { if (it > 0) " $it" else "" }, Follows.fresh > 0); A("fix", T("페이지 고치기", "Change page"), pg && t!!.let { Fixes.ver; !it.fixOff && Fixes.forUrl(it.url).isNotEmpty() }); A("path") }
        Row(horizontalArrangement = gap) { A("later"); A("laterlist"); A("pinnote"); A("board") }
        Row(horizontalArrangement = gap) { A("desktop", T("PC 화면", "Desktop site"), pg && Sites.eff(t!!.site, "desktop", "desktop") == "on"); A("capture", T("전체 캡처", "Capture")); A("print") }
    }
    Row(Modifier.fillMaxWidth().padding(top = 10.dp).clip(RoundedCornerShape(12.dp)).clickable { Ui.open("settings"); Ui.settingAt = "ram.mb" }.padding(horizontal = 8.dp, vertical = 8.dp), Arrangement.spacedBy(10.dp), Alignment.CenterVertically) { LaunchedEffect(Unit) { Mem.sample() }; Icon(Icons.Outlined.Memory, null, Modifier.size(18.dp), tint = l.sub); Sub(T("메모리 사용량 ", "Memory ") + (if (Mem.mb > 0) T("약 ${Mem.mb} MB", "about ${Mem.mb} MB") else "…") + T("  ·  살아 있는 탭 ${Browser.live}  ·  쉬는 탭 ${Browser.resting}", "  ·  ${Browser.live} live  ·  ${Browser.resting} resting"), Modifier.weight(1f)) }
}
