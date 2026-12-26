// 화면: 바뀐 곳 · 고친 페이지 · 방문 경로, 그리고 세 가지의 파일 주고받기
package com.namulabs.connet

import android.content.Intent
import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.automirrored.outlined.*
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.*
import androidx.compose.ui.graphics.drawscope.Stroke
import androidx.compose.ui.input.pointer.*
import androidx.compose.ui.semantics.*
import androidx.compose.ui.text.*
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextDecoration
import androidx.compose.ui.unit.*
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*
import kotlinx.coroutines.*
import org.json.JSONObject
import java.io.File

// ── 파일 ──
object Pack {
    fun save(name: String, j: JSONObject) = send(name, "application/octet-stream", j.toString().toByteArray())
    fun send(name: String, mime: String, b: ByteArray) { val n = Downloads.safe(name.replace('/', ' ').take(60), mime); Ui.ask(Ask.Pick(null, T("어디로 보낼까요?", "Send where?"), n, listOf("save" to T("이 기기의 다운로드 폴더에 저장", "Save to Downloads"), "share" to T("다른 앱으로 보내기", "Send to another app"))) { k -> when (k) { "save" -> Downloads.put(n, mime, b)
        "share" -> App.pool.execute { runCatching { val f = File(File(App.ctx.cacheDir, "share").apply { mkdirs() }, n); f.writeBytes(b); val u = androidx.core.content.FileProvider.getUriForFile(App.ctx, App.ctx.packageName + ".files", f); App.main.post { runCatching { Browser.act!!.startActivity(Intent.createChooser(Intent(Intent.ACTION_SEND).setType(mime).putExtra(Intent.EXTRA_STREAM, u).addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION), null)) } } } } } }) }
    fun open() { Browser.act?.openDoc { u -> if (u != null) App.pool.execute { val s = runCatching { App.ctx.contentResolver.openInputStream(u)!!.use { Boards.all(it, 200_000_000) } }.getOrNull(); if (s != null && s.size > 4 && s[0] == 'P'.code.toByte() && s[1] == 'K'.code.toByte()) { val p = Boards.peek(s); App.main.post { if (p == null) Ui.toast(T("ConNet 이 내보낸 파일이 아닙니다", "This file was not exported by ConNet")) else board(p.first, p.second) }; return@execute }; val j = runCatching { if (s == null || s.size > 60_000_000) null else JSONObject(String(s).trimStart('\uFEFF')) }.getOrNull(); App.main.post { if (j == null || !take(j)) Ui.toast(T("ConNet 이 내보낸 파일이 아닙니다", "This file was not exported by ConNet")) } } } }
    private fun names(l: List<String>) = l.distinct().let { it.take(6).joinToString(", ") + if (it.size > 6) T(" 외 ${it.size - 6}", " and ${it.size - 6} more") else "" }
    fun board(j: JSONObject, fs: Map<String, ByteArray>) { val n = objs(j, "items").count { BoardItem.read(it) != null }; Ui.ask(Ask.Yes(null, T("모음판을 가져올까요?", "Import this board?"), names(objs(j, "boards").map { it.optString("name").take(60) }) + "\n" + T("${n}개를 더합니다.", "Adds $n items."), T("가져오기", "Import")) { if (it) { Boards.take(j, fs); Ui.open("board") } }) }
    /** 무엇이 들었는지 먼저 보여 주고, 그러자고 할 때만 넣음 */
    fun take(j: JSONObject): Boolean {
        fun ask(t: String, s: String, go: () -> Unit) { Ui.ask(Ask.Yes(null, t, s, T("가져오기", "Import")) { if (it) go() }) }; fun none() = Ui.toast(T("새로 가져올 것이 없습니다", "Nothing new to import"))
        when (j.optString("kind")) {
            "connet-fixes" -> { val l = objs(j, "rules").mapNotNull(Fix::read); if (l.isEmpty()) return false; ask(T("고친 곳 ${l.size}개를 가져올까요?", "Import ${l.size} changes?"), names(l.map { it.site }) + "\n" + T("그 사이트를 열 때 바로 적용됩니다. 목록에서 언제든 끌 수 있습니다.", "They apply when you open those sites. You can switch them off in the list."), { val n = Fixes.merge(j); if (n == 0) none() else { Ui.fixSite = ""; Ui.open("fixes") } }) }
            "connet-follow" -> { val l = objs(j, "items").mapNotNull(Follow::read); if (l.isEmpty()) return false; ask(T("따라가는 페이지 ${l.size}개를 가져올까요?", "Import ${l.size} followed pages?"), names(l.map { it.name }) + "\n" + T("이 기기에서도 가끔 열어 보고 바뀌면 알려 드립니다.", "This device will check them too and tell you about changes."), { val n = Follows.merge(j); if (n == 0) none() else { Browser.act?.askNotify(); Ui.open("follows") } }) }
            "connet-path" -> { val l = Trail.read(j); if (l.isEmpty()) return false; val n = j.optString("name").ifBlank { l[0].label }; ask(T("방문 경로 \"${n.take(40)}\" 를 가져올까요?", "Import the path \"${n.take(40)}\"?"), T("페이지 ${l.size}개: ", "${l.size} pages: ") + names(l.map { Urls.host(it.u) }), { Trail.put(n, l) { ok -> if (ok) Ui.open("path") else none() } }) }
            "connet-pins" -> { val l = objs(j, "pins").mapNotNull(Pin::read); if (l.isEmpty()) return false; val a = l.count { it.k == "later" }; ask(T("가져올까요?", "Import?"), T("나중에 볼 자리 ${a}개, 쪽지 ${l.size - a}개", "$a saved places, ${l.size - a} notes") + "\n" + names(l.map { Urls.host(it.url) }), { j.remove("gone"); val n = Pins.merge(j); if (n == 0) none() else Ui.open(if (a > 0) "later" else "pins") }) }
            else -> return false
        }; return true
    }
}

@Composable private fun Dot(c: Color) = Box(Modifier.size(9.dp).background(c, CircleShape))
private fun open(u: String) { Ui.page = null; if (Browser.cur?.start == true) Browser.cur!!.load(u) else Browser.open(u) }
private fun stamp(t: Long): String { val c = java.util.Calendar.getInstance(); val d = c.get(java.util.Calendar.DAY_OF_YEAR) + c.get(java.util.Calendar.YEAR) * 400; c.timeInMillis = t; val e = c.get(java.util.Calendar.DAY_OF_YEAR) + c.get(java.util.Calendar.YEAR) * 400; val hm = java.text.SimpleDateFormat("HH:mm", java.util.Locale.US).format(t); return if (e == d) T("오늘 ", "Today ") + hm else if (e == d - 1) T("어제 ", "Yesterday ") + hm else java.text.SimpleDateFormat(if (App.ko) "M월 d일 HH:mm" else "MMM d, HH:mm", if (App.ko) java.util.Locale.KOREAN else java.util.Locale.ENGLISH).format(t) }

// ── 바뀐 곳 ──
/** 지금 페이지에서: 전체 / 한 부분 */
fun followAsk(t: Tab) { val l = Follows.forUrl(t.url); if (t.hidden) { Watch.start(t, ""); return }
    Ui.ask(Ask.Pick(null, T("바뀌면 알리기", "Tell me when it changes"), T("가끔 다시 열어 보고 무엇이 달라졌는지 알려 드립니다. 읽은 글은 이 기기에만 남습니다.", "The page is opened again now and then and you're told what changed. The text stays on this device."), listOf("part" to T("한 부분 고르기 (가격 · 공지 · 표)", "Choose one part (price, notice, table)"), "all" to T("페이지 전체", "The whole page")) + if (l.isNotEmpty()) listOf("see" to T("이미 따라가는 것 보기", "See what is already followed")) else emptyList()) { k -> when (k) { "part" -> Edit.start(t, true); "all" -> Watch.start(t, ""); "see" -> if (l.size == 1) Ui.openFollow(l[0].id) else Ui.open("follows") } }) }

@Composable
fun FollowsPage() {
    val l = LocalLook.current; Follows.ver; val all = Follows.all.sortedWith(compareByDescending<Follow> { it.fresh }.thenByDescending { it.snaps.lastOrNull()?.t ?: 0 })
    Frame(T("바뀐 곳", "Changes"), actions = { if (all.isNotEmpty()) { IconBtn(Icons.Outlined.Refresh, T("지금 모두 확인", "Check all now"), enabled = Watch.now.isEmpty()) { checkAll(all) }; IconBtn(Icons.Outlined.FileUpload, T("보내기", "Export")) { Pack.save("connet.cnfollow", Follows.json(all, emptyMap())) } }; IconBtn(Icons.Outlined.FileOpen, T("가져오기", "Import")) { Pack.open() } }) {
        if (all.isEmpty()) item { NowEmpty(T("가격, 공지, 재고처럼 바뀌기를 기다리는 페이지가 있으면 그 페이지에서 메뉴 › 바뀌면 알리기를 누르세요. 달라진 글과 숫자만 골라 알려 드립니다.", "Waiting for a price, a notice or stock to change? Open the page and choose menu › Tell me. You'll be told exactly which text and numbers changed.")) }
        items(all, key = { it.id }) { f -> val d by produceState<String?>(null, f, f.snaps.size, f.seen) { value = withContext(Dispatchers.Default) { if (f.snaps.size < 2) null else Diff.say(if (f.fresh) Watch.unseen(f) else Diff.compare(f.snaps[f.snaps.size - 2].text, f.snaps.last().text)) } }
            val busy = Watch.now == f.id; Row1(f.name, when { busy -> T("확인하는 중", "Checking"); f.err.isNotEmpty() -> f.err; d != null -> d + "\n" + stamp(f.snaps.last().t); else -> T("아직 바뀐 것이 없습니다", "No change yet") + "  ·  " + (if (f.last > 0) T(Fmt.ago(f.last) + " 확인", "checked " + Fmt.ago(f.last)) else "") }, lead = { Box { SiteIcon(Urls.host(f.url), null, 24.dp); if (f.fresh) Box(Modifier.align(Alignment.TopEnd).offset(4.dp, (-4).dp)) { Dot(l.accent) } } }, end = { if (f.nums.size > 1) Spark(f, Modifier.size(64.dp, 30.dp)) }) { Ui.openFollow(f.id) } }
        if (all.isNotEmpty()) item { Sub(T("앱을 닫아도 확인합니다. 기기의 배터리 절약이 켜져 있으면 늦어질 수 있습니다.", "Checks go on while the app is closed. Battery saving on the device can delay them."), Modifier.padding(14.dp)) }
    }
}
private fun checkAll(l: List<Follow>) { var i = 0; var n = 0; fun next() { val f = l.getOrNull(i++) ?: run { Ui.toast(if (n > 0) T("${n}개가 바뀌었습니다", "$n changed") else T("바뀐 곳이 없습니다", "Nothing changed")); return }; Watch.check(f, false) { if (it == "changed") n++; next() } }; next() }

@Composable
private fun Spark(f: Follow, m: Modifier) { val l = LocalLook.current; val v = f.nums.takeLast(30).map { it.second }; val lo = v.min(); val hi = v.max(); Canvas(m) { val p = Path(); val s = 2.dp.toPx(); v.forEachIndexed { i, x -> val px = s + (size.width - 2 * s) * i / (v.size - 1); val py = if (hi == lo) size.height / 2 else s + (size.height - 2 * s) * (1 - ((x - lo) / (hi - lo)).toFloat()); if (i == 0) p.moveTo(px, py) else p.lineTo(px, py) }; drawPath(p, l.accent, style = Stroke(s, cap = StrokeCap.Round, join = StrokeJoin.Round)) } }

private fun numText(v: Double, u: String): String { val s = (if (v == Math.rint(v) && Math.abs(v) < 1e15) "%,d".format(v.toLong()) else "%,.4f".format(v).trimEnd('0').trimEnd('.')); return if (u.isNotEmpty() && Character.getType(u[0]) == Character.CURRENCY_SYMBOL.toInt()) u + s else s + u }

/** 숫자의 지난 값. 손가락을 대면 그때의 값 */
@Composable
private fun Chart(f: Follow) {
    val l = LocalLook.current; val n = f.nums; val end = maxOf(f.last, n.last().first); val t0 = n.first().first; val span = (end - t0).coerceAtLeast(1).toFloat(); val lo = n.minOf { it.second }; val hi = n.maxOf { it.second }; var at by remember(f.id) { mutableStateOf<Int?>(null) }
    val now = n.last(); val i = at ?: (n.size - 1); val before = n.getOrNull(i - 1)?.second; val diff = before?.let { n[i].second - it }
    Column(Modifier.padding(horizontal = 12.dp).fillMaxWidth().clip(l.card).background(l.surface).border(1.dp, l.line, l.card).padding(14.dp), Arrangement.spacedBy(4.dp)) {
        Row(verticalAlignment = Alignment.Bottom, horizontalArrangement = Arrangement.spacedBy(10.dp)) { Txt(numText(n[i].second, f.unit), size = 26, bold = true); if (diff != null) Txt((if (diff > 0) "▲ " else "▼ ") + numText(Math.abs(diff), f.unit), Modifier.padding(bottom = 4.dp), 14, l.sub) }; Sub(if (at == null) T("지금 값", "Now") else stamp(n[i].first))
        Canvas(Modifier.fillMaxWidth().height(110.dp).padding(vertical = 8.dp).semantics { contentDescription = T("값의 변화", "How the value changed") + ": " + n.takeLast(12).joinToString(", ") { numText(it.second, f.unit) } }.pointerInput(f.id, n.size) { awaitEachGesture { var c = awaitFirstDown(); do { c.consume(); val t = t0 + (c.position.x / size.width).coerceIn(0f, 1f) * span; at = n.indexOfLast { it.first <= t }.coerceAtLeast(0); val e = awaitPointerEvent(); c = e.changes.first() } while (c.pressed); at = null } }) {
            val r = 4.5.dp.toPx(); fun x(t: Long) = r + (size.width - 2 * r) * ((t - t0) / span)
            fun y(v: Double) = if (hi == lo) size.height / 2 else r + (size.height - 2 * r) * (1 - ((v - lo) / (hi - lo)).toFloat())
            for (v in setOf(lo, hi)) drawLine(l.line, Offset(0f, y(v)), Offset(size.width, y(v)), 1.dp.toPx())
            // 다음 값이 나올 때까지는 그 값이었으므로 계단으로
            val p = Path(); n.forEachIndexed { k, (t, v) -> if (k == 0) p.moveTo(x(t), y(v)) else { p.lineTo(x(t), y(n[k - 1].second)); p.lineTo(x(t), y(v)) } }; p.lineTo(x(end), y(now.second)); drawPath(p, l.accent, style = Stroke(2.dp.toPx(), join = StrokeJoin.Round)); val q = if (at == null) Offset(x(end), y(now.second)) else Offset(x(n[i].first), y(n[i].second)); drawCircle(l.surface, r + 2.dp.toPx(), q); drawCircle(l.accent, r, q) }
        Row { Sub(T("가장 낮음 ", "Low ") + numText(lo, f.unit), Modifier.weight(1f)); Sub(T("가장 높음 ", "High ") + numText(hi, f.unit)) }; Sub(stamp(t0) + "  –  " + stamp(end))
    }
}

@Composable
private fun DiffLine(r: Diff.Row) { val l = LocalLook.current
    val s = buildAnnotatedString { when (r.k) { "new" -> append(r.b); "gone" -> withStyle(SpanStyle(l.sub, textDecoration = TextDecoration.LineThrough)) { append(r.a) }
        else -> { val a = Diff.numbers(r.a); val b = Diff.numbers(r.b); var at = 0; for (k in 0 until minOf(a.size, b.size)) if (a[k].text != b[k].text) { append(r.b.substring(at, b[k].at)); withStyle(SpanStyle(l.sub, textDecoration = TextDecoration.LineThrough)) { append(a[k].text) }; append(" "); withStyle(SpanStyle(fontWeight = FontWeight.Bold, background = l.marker)) { append(b[k].text) }; at = b[k].at + b[k].text.length }; append(r.b.substring(at)) } } }
    Row(Modifier.fillMaxWidth().padding(horizontal = 14.dp, vertical = 5.dp), Arrangement.spacedBy(10.dp)) { val (i, n) = when (r.k) { "new" -> Icons.Outlined.Add to T("새 글", "New"); "gone" -> Icons.Outlined.Remove to T("없어진 글", "Gone"); else -> Icons.Outlined.SwapVert to T("달라진 숫자", "Changed number") }; Icon(i, n, Modifier.padding(top = 2.dp).size(18.dp), tint = if (r.k == "gone") l.sub else l.accent); Txt(s, Modifier.weight(1f)) } }
@Composable private fun Txt(s: AnnotatedString, m: Modifier) { val l = LocalLook.current; androidx.compose.material3.Text(s, m, color = l.text, fontSize = 15.sp, lineHeight = 21.sp) }

@Composable
fun FollowPage(id: String) {
    val l = LocalLook.current; Follows.ver; val f = Follows.get(id); if (f == null) { LaunchedEffect(id) { Ui.page = "follows" }; return }; var more by remember(id) { mutableIntStateOf(1) }; var show by remember(id) { mutableStateOf(false) }
    val diffs by produceState<List<Pair<Long, List<Diff.Row>>>?>(null, f, f.snaps.size) { val s = f.snaps; value = withContext(Dispatchers.Default) { (s.size - 1 downTo 1).map { s[it].t to Diff.compare(s[it - 1].text, s[it].text) } } }; LaunchedEffect(f.snaps.size) { delay(1200); Follows.see(f) }
    val nums = remember(f.snaps.lastOrNull()) { Diff.numbers(f.snaps.lastOrNull()?.text.orEmpty(), 80) }
    Frame(f.name, actions = { IconBtn(Icons.Outlined.Refresh, T("지금 확인", "Check now"), enabled = Watch.now.isEmpty()) { Watch.check(f, false) { r -> Ui.toast(when (r) { "same" -> T("그대로입니다", "No change"); "changed" -> T("바뀌었습니다", "It changed"); else -> f.err.ifEmpty { T("확인하지 못했습니다", "Could not check") } }) } }; IconBtn(Icons.Outlined.OpenInBrowser, T("페이지 열기", "Open the page")) { Watch.open(f) } }) {
        item { Row(Modifier.padding(horizontal = 14.dp, vertical = 8.dp), Arrangement.spacedBy(12.dp), Alignment.CenterVertically) { SiteIcon(Urls.host(f.url), null, 28.dp); Column(Modifier.weight(1f)) { Txt(f.name, size = 18, bold = true, lines = 3); Sub(Urls.host(f.url) + "  ·  " + (if (f.sel.isEmpty()) T("페이지 전체", "Whole page") else T("한 부분", "One part")) + "  ·  " + if (Watch.now == f.id) T("확인하는 중", "Checking") else T(Fmt.ago(f.last) + " 확인", "checked " + Fmt.ago(f.last))) } } }
        if (f.err.isNotEmpty()) item { Txt(f.err + ". " + T("앞서 읽은 글은 그대로 두었습니다.", "The earlier text is kept."), Modifier.padding(horizontal = 14.dp, vertical = 6.dp), 14, l.danger) }
        if (f.nums.isNotEmpty()) item { Chart(f) }
        if (nums.size > 1 || nums.isNotEmpty() && f.nums.isEmpty()) item { Row1(if (f.nums.isEmpty()) T("숫자를 그래프로 보기", "Show a number as a chart") else T("그래프로 볼 숫자 바꾸기", "Choose another number"), T("이 글에 있는 숫자 가운데 하나를 고릅니다", "Pick one of the numbers in this text"), Icons.Outlined.ShowChart) { Ui.ask(Ask.Pick(null, T("어느 숫자를 볼까요?", "Which number?"), "", nums.take(60).map { it.key to it.text + it.unit + "   " + it.line.take(60) }) { k -> if (k != null) Follows.pickNum(f, k) }) } }
        val d = diffs; if (d != null && d.isEmpty()) item { NowEmpty(T("아직 바뀐 것이 없습니다. 바뀌면 여기에 앞뒤가 나란히 남습니다.", "No change yet. When something changes, you'll see before and after here.")) }
        d?.take(more)?.forEach { (t, r) -> head(stamp(t) + T(" · ${r.size}곳", " · ${r.size} change" + if (r.size > 1) "s" else "")); items(r.take(200)) { DiffLine(it) } }; if (d != null && d.size > more) item { Row1(T("앞서 바뀐 것 ${d.size - more}번 더 보기", "Show ${d.size - more} earlier"), icon = Icons.Outlined.ExpandMore) { more = 99 } }
        head(T("확인", "Checks")); item { Box(Modifier.padding(horizontal = 12.dp)) { NowChips(Follow.STEPS.map { it.toString() to Follow.every(it) }, f.every.toString()) { f.every = it.toInt(); Follows.change(f) } } }
        item { Box(Modifier.padding(horizontal = 14.dp)) { NowToggle(T("바뀌면 알림 보내기", "Notify me"), T("끄면 목록에만 표시합니다", "Off: only marked in the list"), f.tell) { f.tell = it; Follows.change(f); if (it) Browser.act?.askNotify() } } }
        item { Row1(T("지금 글 보기", "See the current text"), icon = Icons.Outlined.Notes) { show = !show } }; if (show) item { Txt(f.snaps.lastOrNull()?.text.orEmpty().take(20000), Modifier.padding(horizontal = 14.dp), 14) }
        item { Row1(T("이름 바꾸기", "Rename"), icon = Icons.Outlined.Edit) { Ui.ask(Ask.Write(null, T("이름", "Name"), f.name) { x -> if (!x.isNullOrBlank()) { f.title = x.trim().take(300); Follows.change(f) } }) } }
        item { Row1(T("파일로 보내기", "Export as a file"), icon = Icons.Outlined.FileUpload) { Pack.save(f.name.take(40) + ".cnfollow", Follows.json(listOf(f), emptyMap())) } }; item { Row1(T("그만 따라가기", "Stop following"), icon = Icons.Outlined.NotificationsOff, tint = l.danger) { Ui.page = "follows"; Follows.remove(f) } }
    }
}

// ── 고친 페이지 ──
@Composable
fun FixesPage() {
    val l = LocalLook.current; Fixes.ver; val by = Fixes.all.groupBy { it.site }.toSortedMap(); var only by remember { mutableStateOf(Ui.fixSite) }; if (only.isNotEmpty() && only !in by) only = ""
    Frame(if (only.isEmpty()) T("고친 페이지", "Changed pages") else only, actions = { if (Fixes.undo > 0) IconBtn(Icons.AutoMirrored.Outlined.Undo, T("되돌리기", "Undo")) { Fixes.undo() }; if (by.isNotEmpty()) IconBtn(Icons.Outlined.FileUpload, T("보내기", "Export")) { val x = if (only.isEmpty()) Fixes.all else by[only].orEmpty(); Pack.save((only.ifEmpty { "connet" }) + ".cnfix", Fixes.json(x, emptyMap())) }; IconBtn(Icons.Outlined.FileOpen, T("가져오기", "Import")) { Pack.open() } }) {
        if (by.isEmpty()) item { NowEmpty(T("페이지에서 메뉴 › 페이지 고치기를 누르면 거슬리는 것을 숨기고, 옮기고, 크기 · 색 · 글을 바꿀 수 있습니다. 다음에 열어도 그대로이고, PC 의 ConNet 과 파일로 주고받을 수 있습니다.", "Choose menu › Change page to hide, move, resize, recolour or rewrite parts of a page. It stays that way, and you can exchange the changes with ConNet on a PC as a file.")) }
        else item { Box(Modifier.padding(horizontal = 14.dp)) { NowToggle(T("고친 모습으로 보기", "Use my changes"), T("끄면 모든 사이트가 원래 모습으로 보입니다", "Off: every site looks original"), Opts.on("fix.on")) { Opts.set("fix.on", it) } } }
        if (only.isEmpty()) for ((s, r) in by) item(s) { Row1(s, T("고친 곳 ${r.size}개", "${r.size} changes") + r.count { !it.on }.let { if (it > 0) T("  ·  꺼 둔 것 $it", "  ·  $it off") else "" }, lead = { SiteIcon(s, null, 24.dp) }, end = { IconBtn(Icons.Outlined.DeleteOutline, T("모두 지우기", "Remove all"), size = 42.dp, tint = l.sub) { Fixes.remove(r); Ui.toast(T("$s 의 고친 것을 지웠습니다", "Removed the changes of $s"), T("되돌리기", "Undo")) { Fixes.undo() } } }) { only = s } }
        else { for (r in by[only].orEmpty()) item(r.id) { Row(Modifier.fillMaxWidth().padding(start = 14.dp), verticalAlignment = Alignment.CenterVertically) { Box(Modifier.weight(1f)) { NowToggle(r.say(), (if (r.was.isNotEmpty()) "“${r.was.take(40)}”  ·  " else "") + if (r.path.isEmpty()) T("사이트 전체", "Whole site") else r.path, r.on) { Fixes.turn(r, it) } }; IconBtn(Icons.Outlined.DeleteOutline, T("지우기", "Remove"), size = 42.dp, tint = l.sub) { Fixes.remove(listOf(r)) } } }
            item { Row1(T("모든 사이트 보기", "All sites"), icon = Icons.Outlined.Public) { only = ""; Ui.fixSite = "" } } }
    }
}

// ── 방문 경로 ──
@Composable
fun WaySwitch(i: Int) = NowSegments(listOf(T("시간 순", "By time"), T("방문 경로", "Paths")), i, Modifier.padding(horizontal = 12.dp, vertical = 4.dp).fillMaxWidth()) { Ui.page = if (it == 0) "history" else "path" }

private fun nodeAsk(n: Node, ver: () -> Unit) { val l = LocalScopeHold; l.launch { val kids = withContext(Dispatchers.IO) { Trail.branch(n.id) }; val many = kids.size > 1
    Ui.ask(Ask.Pick(null, n.label, Urls.pretty(n.u) + if (many) "\n" + T("여기서 이어진 페이지 ${kids.size - 1}개", "${kids.size - 1} pages follow from here") else "", listOfNotNull("open" to T("새 탭에서 열기", "Open in new tab"), if (many) "group" to T("여기부터 ${minOf(kids.size, 30)}개를 탭 그룹으로 열기", "Open ${minOf(kids.size, 30)} from here as a tab group") else null, "name" to T("이름 붙이기", "Give it a name"), "cp" to T("주소 복사", "Copy address"), "file" to T("파일로 보내기", "Export as a file"), "del" to T("이 자리만 지우기", "Remove only this"), if (many) "all" to T("여기부터 모두 지우기", "Remove everything from here") else null)) { k -> when (k) { "open" -> { Browser.open(n.u, null, true)?.way?.seat = n.id; Ui.toast(T("새 탭으로 열어 두었습니다", "Opened in a new tab")) }; "group" -> { Ui.page = null; Browser.openGroup(n.label, kids) }; "name" -> Ui.ask(Ask.Write(null, T("이름", "Name"), n.name.ifEmpty { n.label }) { x -> if (x != null) { Trail.name(n.id, x); App.main.postDelayed(ver, 80) } }); "cp" -> PageDo.copy(n.u); "file" -> Pack.save(n.label.take(40) + ".cnpath", Trail.json(kids, n.label)); "del" -> Trail.remove(n.id, false, ver); "all" -> Ui.ask(Ask.Yes(null, T("${kids.size}개를 지울까요?", "Remove ${kids.size} pages?"), T("방문 경로에서만 지워지고 되돌릴 수 없습니다.", "They are removed from the paths and can't be restored."), T("지우기", "Remove"), true) { if (it) Trail.remove(n.id, true, ver) }) } }) } }
private val LocalScopeHold = CoroutineScope(Dispatchers.Main.immediate)

@Composable
fun PathPage() {
    val l = LocalLook.current; var q by remember { mutableStateOf("") }; var max by remember { mutableIntStateOf(400) }; var ver by remember { mutableIntStateOf(0) }; val here = Browser.cur?.way?.node.orEmpty(); val open = remember { mutableStateMapOf<String, Boolean>() }
    val got by produceState<List<List<Trail.Line>>?>(null, q, max, ver) { delay(if (q.isEmpty()) 0 else 150); value = withContext(Dispatchers.IO) { Trail.lines(Trail.list(q, max)).let { x -> val i = x.indexOfFirst { t -> here.isNotEmpty() && t.any { it.n.id == here } }; if (i > 0) listOf(x[i]) + (x - setOf(x[i])) else x } } }; val list = got.orEmpty(); val on = Trail.on
    Frame(T("방문 경로", "Paths"), q, { q = it; max = 400 }, if (Opts.on("path.words")) T("제목 · 주소 · 본 글로 찾기", "Search titles, addresses and text") else T("제목이나 주소로 찾기", "Search title or address"), { IconBtn(Icons.Outlined.FileOpen, T("가져오기", "Import")) { Pack.open() } }) {
        item { WaySwitch(1) }; if (got?.isEmpty() == true) item { NowEmpty(if (!on) T("방문 경로를 남기지 않도록 되어 있습니다.", "Paths are not being recorded.") else if (q.isNotEmpty()) T("찾는 것이 없습니다.", "Nothing found.") else T("링크를 따라 다니면 어디에서 어디로 갔는지 여기에 이어서 남습니다.", "Follow some links and you'll see here which page led to which."), if (!on) T("남기기 켜기", "Turn on") else null) { Opts.set("history.on", true); Opts.set("path.on", true); ver++ } }
        list.forEachIndexed { ti, t -> val r = t[0]; val full = open[r.root] ?: (q.isNotEmpty() || ti < 3 || t.size <= 4); val cur = t.any { it.n.id == here && here.isNotEmpty() }
            item(r.n.id) { WayRow(r, t.size, full, r.n.id == here, { ver++ }) { open[r.root] = !full } }; if (full) items(t.drop(1), key = { it.n.id }) { WayRow(it, 0, true, it.n.id == here, { ver++ }) {} }
            item { Spacer(Modifier.height(if (cur && ti == 0) 18.dp else 10.dp)) } }
        if (list.sumOf { it.size } >= max) item { Row1(T("더 앞의 것 보기", "Show earlier"), icon = Icons.Outlined.ExpandMore) { max += 600 } }
    }
}
/** 한 자리. 왼쪽 줄은 이어진 길, 갈라진 곳은 한 칸 들어감 */
@Composable
private fun WayRow(x: Trail.Line, n: Int, full: Boolean, here: Boolean, ver: () -> Unit, fold: () -> Unit) {
    val l = LocalLook.current; val d = minOf(x.d, 6); val step = 18.dp; val hm = remember(x.n.at) { if (x.first && x.d == 0) stamp(x.n.at) else java.text.SimpleDateFormat("HH:mm", java.util.Locale.US).format(x.n.at) }; val rail = if (here) l.accent else l.ctl
    Row(Modifier.fillMaxWidth().clip(l.btn).then(if (here) Modifier.background(l.marker) else Modifier).combinedClickable(role = Role.Button, onLongClick = { Ui.buzz(); nodeAsk(x.n, ver) }) { Ui.page = null; val c = Browser.cur; if (c?.start == true && c.mode == Mode.NORMAL) { c.way.seat = x.n.id; c.load(x.n.u) } else Browser.open(x.n.u, null, mode = Mode.NORMAL)?.way?.seat = x.n.id }.height(IntrinsicSize.Min).heightIn(min = 50.dp), verticalAlignment = Alignment.CenterVertically) {
        Canvas(Modifier.width(step * d + 34.dp).fillMaxHeight()) { val w = 2.dp.toPx(); fun rx(k: Int) = 16.dp.toPx() + step.toPx() * k
            val cy = size.height / 2; val c = l.ctl.copy(alpha = .55f); for (k in 0 until d) drawLine(c, Offset(rx(k), 0f), Offset(rx(k), size.height), w)
            if (x.first && d > 0) drawLine(c, Offset(rx(d - 1), cy), Offset(rx(d), cy), w); if (!x.first) drawLine(c, Offset(rx(d), 0f), Offset(rx(d), cy), w); if (!x.last && full) drawLine(c, Offset(rx(d), cy), Offset(rx(d), size.height), w); drawCircle(l.window, 7.dp.toPx(), Offset(rx(d), cy)); if (x.first && x.d == 0 || here || x.n.hit) drawCircle(if (x.n.hit) l.accent else rail, 5.5.dp.toPx(), Offset(rx(d), cy)) else drawCircle(rail, 4.5.dp.toPx(), Offset(rx(d), cy), style = Stroke(w)) }
        SiteIcon(Urls.host(x.n.u), null, 20.dp); Column(Modifier.weight(1f).padding(horizontal = 10.dp, vertical = 6.dp)) { Txt(x.n.label, size = 15, bold = x.n.name.isNotEmpty(), lines = 2); Sub((if (here) T("지금 여기", "You are here") + "  ·  " else "") + Urls.host(x.n.u) + "  ·  " + hm, lines = 1) }
        if (n > 1) Row(Modifier.clip(l.btn).clickable(onClickLabel = null, onClick = fold).heightIn(min = 48.dp).padding(horizontal = 10.dp).semantics { contentDescription = if (full) T("접기", "Fold") else T("펴기", "Unfold") }, verticalAlignment = Alignment.CenterVertically) { Sub("$n"); Icon(if (full) Icons.Outlined.ExpandLess else Icons.Outlined.ExpandMore, null, Modifier.size(20.dp), tint = l.sub) }
        IconBtn(Icons.Outlined.MoreHoriz, T("더 보기", "More"), size = 42.dp, tint = l.sub) { nodeAsk(x.n, ver) } }
}
