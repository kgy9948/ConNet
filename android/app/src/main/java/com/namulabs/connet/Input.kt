// 입력 하나로: 주소 · 검색 · 열린 탭 · 방문 기록 · 모음 · 설정 · 할 일. 맨 앞 줄이 '이동'을 눌렀을 때 일어나는 일
package com.namulabs.connet

import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.detectVerticalDragGestures
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.LazyColumn
import androidx.compose.foundation.lazy.itemsIndexed
import androidx.compose.foundation.lazy.rememberLazyListState
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.foundation.text.*
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.focus.*
import androidx.compose.ui.graphics.*
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.input.key.*
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.layout.onSizeChanged
import androidx.compose.ui.platform.*
import androidx.compose.ui.semantics.*
import androidx.compose.ui.text.*
import androidx.compose.ui.text.input.*
import androidx.compose.ui.unit.*
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*
import kotlinx.coroutines.*
import org.json.JSONArray

class Res(val title: String, val sub: String, val icon: ImageVector?, val host: String = "", val fill: String? = null, val habit: Habit? = null, val run: () -> Unit)

object Find2 {
    private fun hit(s: String, w: List<String>) = w.all { s.contains(it, true) }
    /** 순서: 이어 채운 것(got) → 주소로 이동 또는 검색 → 열린 탭 → 할 일 · 설정. 자주 쓰는 것과 모음은 learned() */
    fun query(q0: String, inNew: Boolean, got: Habit? = null): List<Res> {
        val q = q0.trim(); val out = ArrayList<Res>(); val c = Browser.cur; val w = q.split(' ').filter { it.isNotEmpty() }; val hidden = c?.hidden == true
        if (got != null) out.add(of(got, inNew))
        if (q.isNotEmpty()) {
            val u = Urls.fromInput(q); val by = Search.byWord(q)
            if (u != null) out.add(Res(Urls.pretty(u), T("이 주소로 이동", "Go to this address"), Icons.Outlined.ArrowOutward) { Browser.enter(q, inNew) }) else { val e = by?.first ?: Search.default(); val s = by?.second ?: q; out.add(Res(s, T("${e.name}에서 검색", "Search ${e.name}"), Icons.Outlined.Search) { Browser.enter(q, inNew) }) }
            if (u != null) out.add(Res(q, T("${Search.default().name}에서 검색", "Search ${Search.default().name}"), Icons.Outlined.Search) { val s = Search.default().of(q); if (inNew || c == null) Browser.open(s, null, mode = c?.mode) else c.load(s, true) })
        }
        if (w.isNotEmpty()) {
            for (t in Browser.tabs.filter { it !== c && !it.start && (it.mode != Mode.PRIVATE || hidden) && hit(it.title + " " + it.url, w) }.take(4)) out.add(Res(t.name, T("열린 탭으로", "Switch to tab") + "  ·  " + t.host, null, t.host) { Browser.select(t) })
            for (a in Acts.all.filter { it.id != "none" && it.id != "undo" && (hit(it.ko, w) || hit(it.en, w)) }.take(3)) out.add(Res(a.name, T("하기", "Do it"), a.icon) { Acts.run(a.id) })
            for (s in SETS.filter { hit(it.ko + " " + it.descKo + " " + it.en, w) }.take(3)) out.add(Res(s.name, T("설정", "Settings") + "  ·  " + s.valueText(), Icons.Outlined.Tune) { if (s.cat == "yt") Ui.open("youtube") else { Ui.open("settings"); Ui.settingAt = s.key } })
        }
        return out
    }
    private fun go(u: String, inNew: Boolean) { val c = Browser.cur; if (inNew || c == null) Browser.open(u, null, mode = c?.mode) else c.load(u, true) }
    private val hidden get() = Browser.cur?.hidden == true
    fun urlOf(h: Habit) = if (h.kind == 'w') Search.default().of(h.key) else h.key
    /** 배운 것 한 줄: 말은 돋보기, 곳은 사이트 그림 */
    fun of(h: Habit, inNew: Boolean) = if (h.kind == 'w') Res(h.key, T("${Search.default().name}에서 검색", "Search ${Search.default().name}"), Icons.Outlined.Search, fill = h.key, habit = h) { go(urlOf(h), inNew) }
        else Res(h.title.ifBlank { h.text }, h.text, if (h.kind == 'b') Icons.Outlined.Star else Icons.Outlined.History, Urls.host(h.key), if (h.kind == 's' && h.key.startsWith("https:")) h.text else h.key, h) { go(h.key, inNew) }
    private var marksOf = -1; private var marksL: List<Habit> = emptyList()
    fun marks(): List<Habit> { if (!Opts.on("suggest.marks")) return emptyList(); if (marksOf != Marks.ver || marksL.size != Marks.list.size) { marksL = Marks.list.map { Habit('b', it.url, it.title, 0, 1, 1.5, Long.MAX_VALUE) }; marksOf = Marks.ver }; return marksL }
    /** 자주 쓰는 말 · 사이트 · 방문 기록 · 모음. 개인 탭과 임시 탭에서는 모음만 */
    fun learned(q: String, marks: List<Habit>, n: Int): List<Habit> { val now = System.currentTimeMillis(); return if (hidden) (if (q.isBlank()) emptyList() else Habits().find(q, 4, now, false, marks)) else if (q.isBlank()) Hist.habits.top(n, now) else Hist.habits.find(q, n, now, Opts.on("suggest.history"), marks) }
    /** 이어 채울 것 */
    fun best(q: String): Habit? = if (hidden || Search.byWord(q) != null) null else Hist.habits.best(q, System.currentTimeMillis())
    /** 한 줄 지우기 (되돌릴 수 있음). 모음과 검색 회사의 추천 단어는 추천에서만 뺌 */
    fun forget(l: List<Habit>, after: () -> Unit) {
        val h = l.singleOrNull(); if (h != null && (h.kind == 'b' || h.kind == 'r')) { val k = if (h.kind == 'b') 'u' else 'w'; Hist.habits.setBar(k, h.key, true); Browser.push(if (k == 'u') T("추천에서만 뺐습니다. 모음에는 그대로 있습니다", "Removed from suggestions only. It stays in the collection") else T("이 단어를 다시 추천하지 않습니다", "This word won't be suggested again")) { Hist.habits.setBar(k, h.key, false); after() }; after(); return }
        Hist.forget(l) { undo -> Browser.push(if (h != null) T("추천과 방문 기록에서 지웠습니다: ", "Removed from suggestions and history: ") + (if (h.kind == 'w') h.key else h.text).take(18) else T("${l.size}개를 추천과 방문 기록에서 지웠습니다", "Removed ${l.size} from suggestions and history")) { undo(after) }; after() }
    }
    /** 지우고, 다시 나오지 않게 함 (사이트는 그 사이트 전체) */
    fun never(h: Habit, after: () -> Unit) {
        val word = h.kind == 'w' || h.kind == 'r'; val k = if (word) 'w' else 's'; val say = if (word) T("이 단어를 다시 추천하지 않습니다", "This word won't be suggested again") else T("이 사이트를 다시 추천하지 않습니다", "This site won't be suggested again")
        val had = Hist.habits.setBar(k, h.key, true); Browser.push(say) { Hist.habits.setBar(k, h.key, false); Hist.habits.restore(had); after() }; after()
    }
    /** 검색 추천 (설정에서 켠 경우에만 입력한 글이 검색 회사로 감) */
    fun online(q: String, inNew: Boolean): List<Res> = runCatching {
        val e = Search.default(); val u = when (e.id) { "naver" -> "https://mac.search.naver.com/mobile/ac?st=1&frm=mobile_nv&r_format=json&r_enc=UTF-8&r_unicode=0&t_koreng=1&q=" ; "duck" -> "https://duckduckgo.com/ac/?type=list&q="; "bing" -> "https://api.bing.com/osjson.aspx?query="; else -> "https://suggestqueries.google.com/complete/search?client=firefox&ie=utf-8&oe=utf-8&q=" } + android.net.Uri.encode(q)
        val h = java.net.URL(u).openConnection() as java.net.HttpURLConnection; h.connectTimeout = 2500; h.readTimeout = 2500; val s = h.inputStream.use { it.readBytes().take(60000).toByteArray().toString(Charsets.UTF_8) }; h.disconnect()
        val l = if (e.id == "naver") { val a = org.json.JSONObject(s).getJSONArray("items").getJSONArray(0); (0 until a.length()).map { a.getJSONArray(it).getString(0) } } else { val a = JSONArray(s).getJSONArray(1); (0 until a.length()).map { a.getString(it) } }
        l.filter { it != q && !Hist.habits.isBarred('w', it) }.take(4).map { x -> Res(x, T("${e.name} 추천", "${e.name} suggestion"), Icons.Outlined.Search, fill = x, habit = Habit('r', x)) { val c = Browser.cur; if (inNew || c == null) Browser.open(e.of(x), null, mode = c?.mode) else c.load(e.of(x), true) } }
    }.getOrDefault(emptyList())
}

@Composable
fun InputPanel(top: Boolean, sysTop: Dp, nav: Dp) {
    val l = LocalLook.current; val p = Ui.inp.value; val focus = remember { FocusRequester() }; val fm = LocalFocusManager.current; val kb = LocalSoftwareKeyboardController.current; val open = Ui.inputOpen; val cur = Browser.cur
    var v by remember { mutableStateOf(TextFieldValue(Ui.inputText, TextRange(0, Ui.inputText.length))) }; LaunchedEffect(open, Ui.inputText) { if (open) { v = TextFieldValue(Ui.inputText, if (Ui.inputSel) TextRange(0, Ui.inputText.length) else TextRange(Ui.inputText.length)); runCatching { focus.requestFocus() }; kb?.show() } else { fm.clearFocus(); kb?.hide() } }
    val same = v.text == Ui.inputText && Ui.inputSel; var res by remember { mutableStateOf(emptyList<Res>()) }; var ver by remember { mutableIntStateOf(0) }; var more by remember { mutableStateOf<String?>(null) }
    var ghost by remember { mutableStateOf<Habit?>(null) }; var right by remember { mutableFloatStateOf(0f) }; var wide by remember { mutableIntStateOf(0) }; LaunchedEffect(open) { ghost = null; more = null }      // ghost = 이어 채운 것. 입력 칸의 글은 건드리지 않고 뒤에 그리기만 하므로 글자판과 다투지 않음
    fun set(n: TextFieldValue) { if (ghost != null && v.text.isNotEmpty() && v.selection.collapsed && n.text == v.text.dropLast(1)) { ghost = null; v = v.copy(composition = null); return }   // 지우기: 이어 채운 것만 사라지고 친 글은 그대로
        if (n.text != v.text) { more = null; val c = n.composition; ghost = if (Habits.may(v.text.removeRange(v.selection.min, v.selection.max), n.text, if (n.selection.collapsed) n.selection.end else -1, if (c == null) null else n.text.substring(c.start, c.end))) Find2.best(n.text)?.takeIf { right < wide * .8f } else null } else if (!n.selection.collapsed || n.selection.end != n.text.length) ghost = null; v = n }
    LaunchedEffect(v.text, open, Browser.changed, ver, ghost) {
        if (!open) return@LaunchedEffect; val q = if (same) "" else v.text; val got = ghost; val base = Find2.query(q, Ui.inputNew, got); if (q.isNotBlank()) res = base; val inNew = Ui.inputNew; val marks = Find2.marks(); val h = withContext(Dispatchers.Default) { Find2.learned(q, marks, 9) }.filter { got == null || it.key.trimEnd('/') != got.key.trimEnd('/') }.map { Find2.of(it, inNew) }; res = base + h
        if (q.length > 1 && Opts.on("search.suggest") && cur?.hidden != true && Urls.fromInput(q) == null) { delay(180); val o = withContext(Dispatchers.IO) { Find2.online(q.trim(), Ui.inputNew) }; val k = if (got == null) 1 else 2; res = base.take(k) + o.filter { x -> h.none { it.title.equals(x.title, true) } } + base.drop(k) + h }
    }
    // 글자판을 내리면(뒤로) 판도 함께 닫힘
    var typed by remember { mutableStateOf(false) }; val vis = WindowInsets.isImeVisible; LaunchedEffect(vis, open) { if (!open) typed = false else if (vis) typed = true else if (typed) { delay(120); Ui.closeInput() } }
    fun run(r: Res) { Ui.closeInput(); r.run() }
    fun enter() { if (same || v.text.isBlank()) { Ui.closeInput(); if (cur?.start == false && v.text.isNotBlank()) cur.reload() } else run(Find2.query(v.text, Ui.inputNew, ghost).firstOrNull() ?: return) }      // 목록이 아직 따라오지 못했어도 지금 친 글로
    val sh = if (top) RoundedCornerShape(bottomStart = 20.dp, bottomEnd = 20.dp) else RoundedCornerShape(topStart = 20.dp, topEnd = 20.dp)
    Box(Modifier.fillMaxSize().then(if (open) Modifier.clickable(remember { MutableInteractionSource() }, null) { Ui.closeInput() } else Modifier).drawBehind { drawRect(Color.Black.copy(alpha = .40f * p)) }.imePadding().windowInsetsPadding(WindowInsets.safeDrawing.only(WindowInsetsSides.Horizontal)), if (top) Alignment.TopCenter else Alignment.BottomCenter) {
        BoxWithConstraints(Modifier.widthIn(max = 720.dp)) { val hMax = if (maxHeight < 360.dp) maxHeight - (if (top) 0.dp else sysTop) else maxHeight * .78f; val tight = maxHeight - sysTop < 136.dp;      // 가로로 든 전화 + 글자판: 줄이 반쯤 잘려 보이느니 입력 칸만
            val d = LocalDensity.current; val ime = with(d) { WindowInsets.ime.getBottom(d).toDp() }
            Column(Modifier.fillMaxWidth().heightIn(max = hMax).graphicsLayer { translationY = (if (top) -1 else 1) * (1 - p) * size.height; alpha = (p * 3).coerceIn(0f, 1f) }.shadow(20.dp, sh).clip(sh).background(l.surface).border(1.dp, l.line, sh).clickable(remember { MutableInteractionSource() }, null) {}.padding(top = if (top) sysTop else 6.dp, bottom = if (top) 8.dp else maxOf(6.dp, nav - ime))) {
                val field = @Composable {
                    Row(Modifier.fillMaxWidth().padding(horizontal = 10.dp, vertical = 5.dp).height(52.dp).clip(RoundedCornerShape(15.dp)).background(l.surface2).pointerInput(top) { detectVerticalDragGestures { c, d -> if ((d > 14 && !top) || (d < -14 && top)) { c.consume(); Ui.closeInput() } } }, verticalAlignment = Alignment.CenterVertically) {
                        Icon(if (cur?.hidden == true) Icons.Outlined.VisibilityOff else Icons.Outlined.Search, null, Modifier.padding(start = 15.dp, end = 11.dp).size(20.dp), tint = l.sub)
                        Box(Modifier.weight(1f).clipToBounds().onSizeChanged { wide = it.width }) { if (v.text.isEmpty()) Txt(T("주소, 검색, 열린 탭, 설정, 할 일", "Address, search, tabs, settings, actions"), color = l.sub, lines = 1)
                            BasicTextField(v, ::set, Modifier.fillMaxWidth().focusRequester(focus).semantics { contentDescription = T("주소와 검색 입력", "Address and search") }.onPreviewKeyEvent { if (it.type == KeyEventType.KeyDown && it.key == Key.Escape) { Ui.closeInput(); true } else if (it.type == KeyEventType.KeyDown && it.key == Key.Enter) { enter(); true } else false }, textStyle = TextStyle(l.text, 16.sp), singleLine = true, onTextLayout = { right = it.getLineRight(0) }, cursorBrush = SolidColor(l.accent),
                                keyboardOptions = KeyboardOptions(KeyboardCapitalization.None, false, KeyboardType.Uri, ImeAction.Go, PlatformImeOptions(if (cur?.hidden == true) "flagNoPersonalizedLearning" else null)), keyboardActions = KeyboardActions(onGo = { enter() }))
                            ghost?.let { g -> BasicText(Habits.rest(g, v.text), Modifier.offset { IntOffset(right.toInt(), 0) }.background(l.accent.copy(alpha = .22f), RoundedCornerShape(3.dp)).clickable { val s = v.text + Habits.rest(g, v.text); ghost = null; v = TextFieldValue(s, TextRange(s.length)) }, style = TextStyle(l.text, 16.sp), maxLines = 1) } }
                        if (v.text.isNotEmpty()) IconBtn(Icons.Outlined.Close, T("모두 지우기", "Clear"), size = 46.dp, tint = l.sub) { ghost = null; v = TextFieldValue("") }
                    }
                }
                val chips = @Composable { if (v.text.isEmpty() || same) Row(Modifier.fillMaxWidth().horizontalScroll(rememberScrollState()).padding(horizontal = 10.dp, vertical = 3.dp), Arrangement.spacedBy(7.dp)) {
                    val clip = remember { runCatching { App.ctx.getSystemService(android.content.ClipboardManager::class.java).let { if (it.primaryClipDescription?.hasMimeType("text/*") == true) it else null } }.getOrNull() }
                    if (cur?.start == false) { Chip(T("주소 복사", "Copy address"), Icons.Outlined.ContentCopy) { Ui.closeInput(); Acts.run("copyurl") }; Chip(T("공유", "Share"), Icons.Outlined.Share) { Ui.closeInput(); Acts.run("share") } }
                    if (clip != null) Chip(T("붙여넣고 이동", "Paste and go"), Icons.Outlined.ContentPaste) { val s = clip.primaryClip?.getItemAt(0)?.coerceToText(App.ctx)?.toString()?.trim()?.take(4000); if (!s.isNullOrEmpty()) { Ui.closeInput(); Browser.enter(s, Ui.inputNew) } }
                    Chip(if (Ui.inputNew) T("새 탭에 열기", "In a new tab") else T("지금 탭에 열기", "In this tab"), if (Ui.inputNew) Icons.Outlined.AddBox else Icons.Outlined.CropSquare) { Ui.inputNew = !Ui.inputNew }; Chip(T("방문 기록", "History"), Icons.Outlined.History) { Ui.open("history") }; Chip(T("모음", "Collection"), Icons.Outlined.CollectionsBookmark) { Ui.open("marks") }; Chip(T("설정", "Settings"), Icons.Outlined.Tune) { Ui.open("settings") } } }
                val list = @Composable { m: Modifier -> val st = rememberLazyListState(); LaunchedEffect(res.firstOrNull()?.title) { st.scrollToItem(0) }
                    LazyColumn(m.fillMaxWidth(), st, reverseLayout = !top, contentPadding = PaddingValues(horizontal = 6.dp, vertical = 4.dp)) { itemsIndexed(res) { i, r ->
                        Row(Modifier.fillMaxWidth().clip(RoundedCornerShape(12.dp)).background(if (i == 0 && !same && v.text.isNotBlank()) l.marker else Color.Transparent).combinedClickable(onLongClickLabel = if (r.habit != null) T("지우기와 더 하기", "Delete and more") else null, onLongClick = if (r.habit != null) ({ more = if (more == r.habit.key) null else r.habit.key }) else null) { run(r) }.heightIn(min = 50.dp).padding(start = 13.dp), Arrangement.spacedBy(13.dp), Alignment.CenterVertically) {
                            if (r.host.isNotEmpty()) SiteIcon(r.host, null, 20.dp) else if (r.icon != null) Icon(r.icon, null, Modifier.size(20.dp), tint = l.sub); Column(Modifier.weight(1f).padding(vertical = 5.dp)) { Txt(r.title, size = 15, lines = 1); Sub(r.sub, lines = 1)
                                if (r.habit != null && more == r.habit.key) FlowRow(Modifier.padding(vertical = 6.dp), Arrangement.spacedBy(7.dp), Arrangement.spacedBy(7.dp)) { val word = r.habit.kind == 'w' || r.habit.kind == 'r'; Chip(if (word) T("이 단어 다시 추천하지 않기", "Never suggest this word") else T("이 사이트 다시 추천하지 않기", "Never suggest this site"), Icons.Outlined.Block) { more = null; ghost = null; Find2.never(r.habit) { ver++ } }; if (r.habit.kind != 'r') Chip(T("추천에서 지우기", "Delete from suggestions"), Icons.Outlined.DeleteOutline) { more = null; ghost = null; Find2.forget(listOf(r.habit)) { ver++ } }; Chip(T("모두 보기", "See all"), Icons.Outlined.Tune) { Ui.open("learned") } } }
                            Row { if (r.fill != null) IconBtn(Icons.Outlined.NorthWest, T("입력 칸에 넣기", "Put in the field"), size = 42.dp, tint = l.sub) { ghost = null; v = TextFieldValue(r.fill, TextRange(r.fill.length)) }
                                if (r.habit != null) IconBtn(Icons.Outlined.Close, T("추천에서 지우기", "Delete from suggestions") + ": " + r.title, size = 42.dp, tint = l.sub) { ghost = null; Find2.forget(listOf(r.habit)) { ver++ } } } } } } }
                if (top) { field(); if (!tight) { chips(); list(Modifier.weight(1f, false)) } } else { if (!tight) { list(Modifier.weight(1f, false)); chips() }; field() }      // 입력 칸은 늘 같은 자리에서 그려야 초점을 잃지 않음
            } }
    }
}
@Composable
fun Chip(s: String, i: ImageVector? = null, on: Boolean = false, run: () -> Unit) { val l = LocalLook.current; Row(Modifier.clip(RoundedCornerShape(11.dp)).background(if (on) l.marker else l.surface).border(1.dp, if (on) l.accent else l.line, RoundedCornerShape(11.dp)).clickable(role = Role.Button, onClick = run).heightIn(min = 44.dp).padding(horizontal = 13.dp), Arrangement.spacedBy(7.dp), Alignment.CenterVertically) { if (i != null) Icon(i, null, Modifier.size(17.dp), tint = l.sub); Txt(s, size = 14, lines = 1) } }
