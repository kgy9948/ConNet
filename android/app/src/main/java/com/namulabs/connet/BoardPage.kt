// 화면: 모음판. 카드와 표, 고르기 · 비교, 옮기기, 파일로 보내고 받기. 페이지에서 넣는 일도 여기서
package com.namulabs.connet

import android.graphics.BitmapFactory
import androidx.compose.foundation.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.items
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.graphics.asImageBitmap
import androidx.compose.ui.layout.ContentScale
import androidx.compose.ui.semantics.*
import androidx.compose.ui.unit.*
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import org.json.JSONArray
import org.json.JSONObject

/** 페이지에서 모음판으로. kind: text · image · link · row · page. x, y = 페이지 틀 안의 px */
fun collect(t: Tab, kind: String, x: Float = 0f, y: Float = 0f, src: String = "", href: String = "", ready: () -> Unit = {}) {
    val v = t.web; if (v == null || !Urls.isWeb(t.url) || t.error != null) { ready(); Ui.toast(T("웹 페이지에서 쓸 수 있습니다", "This works on web pages")); return }; val u = t.url; val tt = t.title; @Suppress("DEPRECATION") val k = v.scale; val ua = v.settings.userAgentString; val jar = v.cookies()
    fun no() = Ui.toast(T("이 부분은 모음판에 넣을 수 없습니다", "This part can't go on the board"))
    fun put(o: JSONObject, lost: Boolean) { if (!t.hidden) o.put("url", u).put("title", tt) else o.remove("spot"); if (Boards.add(o) == null) { no(); return }; Ui.toast(if (lost) T("그림을 받지 못해 주소만 넣었습니다", "Could not get the image, so only its address was added") else T("“${Boards.cur.name}” 에 넣었습니다", "Added to “${Boards.cur.name}”"), T("보기", "Show")) { Ui.open("board") } }
    v.ask("grab", JSONArray(listOf(kind, (x / k).toDouble(), (y / k).toDouble(), src, href))) { r ->
        ready(); val o = r as? JSONObject ?: (if (kind == "image" && src.isNotEmpty()) JSONObject().put("k", "image").put("src", src) else if (kind == "link" && href.isNotEmpty()) JSONObject().put("k", "link").put("href", href) else null); if (o == null) { no(); return@ask }
        if (o.optString("k") != "image") { put(o, false); return@ask }; val s = o.optString("src"); App.pool.execute { val f = Boards.load(s, u, ua, jar)?.let(Boards::put); App.main.post { if (f != null) put(o.put("file", f), false) else if (Urls.isWeb(s)) put(o.put("k", "link").put("href", s), true) else no() } }
    }
}
private fun spotOpen(i: BoardItem) {
    if (i.url.isEmpty()) return; Ui.page = null; val b = Follows.bare(i.url); val live = Browser.tabs.find { !it.hidden && it.web != null && it.progress == 100 && it.error == null && Follows.bare(it.url) == b }; if (live != null) { Browser.select(live); i.spot?.let { live.web?.goSpot(it) }; return }
    val c = Browser.cur; val t = if (c != null && c.start && c.mode == Mode.NORMAL) c else Browser.open("", null, mode = Mode.NORMAL) ?: return; t.goal = i.spot; t.load(i.url, how = "link")
}

@Composable
private fun Pic(n: String, desc: String, m: Modifier = Modifier) { val b by produceState<android.graphics.Bitmap?>(null, n) { value = withContext(Dispatchers.IO) { runCatching { val f = Boards.pic(n).path; val o = BitmapFactory.Options().apply { inJustDecodeBounds = true }; BitmapFactory.decodeFile(f, o); var s = 1; while (o.outWidth / s > 1400 || o.outHeight / s > 1800) s *= 2; BitmapFactory.decodeFile(f, BitmapFactory.Options().apply { inSampleSize = s }) }.getOrNull() } }
    val x = b; if (x != null) Image(x.asImageBitmap(), desc.ifEmpty { T("그림", "Image") }, m.heightIn(max = 260.dp).clip(RoundedCornerShape(6.dp)), contentScale = ContentScale.Fit, alignment = Alignment.TopStart) else Box(m.height(60.dp)) }

private var table by mutableStateOf(false); private var sort by mutableStateOf("pos"); private var byCol by mutableStateOf(""); private var up by mutableStateOf(true)
private val NUMBER = Regex("""-?\d+(?:\.\d+)?"""); private fun num(s: String) = NUMBER.find(s.replace(",", ""))?.value?.toDoubleOrNull()

@Composable
fun BoardPage() {
    val l = LocalLook.current; Boards.ver; val d = Boards.d; val b = Boards.cur; val sel = remember(b.id) { mutableStateListOf<String>() }; var q by remember { mutableStateOf("") }; val of = d.of(b.id); val rows = of.filter { it.k == "row" }
    val list = of.filter { i -> q.isBlank() || (listOf(i.text, i.title, i.href, i.url) + i.cols).any { it.contains(q.trim(), true) } }.let { x -> when (sort) { "new" -> x.sortedByDescending { it.at }; "from" -> x.sortedBy { Urls.host(it.url).ifEmpty { "~" } }; "name" -> x.sortedBy { (it.text.ifEmpty { it.cols.firstOrNull().orEmpty() }).lowercase() }; else -> x } }; val picked = of.filter { it.id in sel }
    fun note() = Ui.ask(Ask.Write(null, T("쪽지 쓰기", "Write a note"), "", many = true) { s -> if (!s.isNullOrBlank()) Boards.add(JSONObject().put("k", "note").put("text", s)) })
    fun name(old: String, f: (String) -> Unit) = Ui.ask(Ask.Write(null, T("모음판 이름", "Board name"), old) { s -> if (!s.isNullOrBlank()) f(s) })
    fun choose() = Ui.ask(Ask.Pick(null, T("모음판", "Boards"), "", d.boards.map { x -> x.id to (if (x.id == b.id) "✓  " else "") + x.name + d.items.count { it.b == x.id }.let { if (it > 0) "   $it" else "" } } + ("+" to T("새 모음판…", "New board…"))) { k -> if (k == "+") name("") { Boards.make(it) } else if (k != null) Boards.pick(k) })
    fun more() = Ui.ask(Ask.Pick(null, b.name, "", listOf("sort" to T("차례 바꾸기", "Change order"), "name" to T("이름 바꾸기", "Rename"), "file" to T("모음판 파일로 보내기 (PC · 다른 휴대폰)", "Export as a board file (PC, other phones)"), "html" to T("HTML 로 보내기", "Export as HTML"), "csv" to T("CSV 로 보내기", "Export as CSV"), "in" to T("모음판 파일 가져오기", "Import a board file"), "del" to T("이 모음판 지우기", "Delete this board"))) { k -> when (k) {
        "sort" -> Ui.ask(Ask.Pick(null, T("차례", "Order"), "", listOf("pos" to T("놓은 차례", "As arranged"), "new" to T("최근 것부터", "Newest first"), "from" to T("출처별", "By source"), "name" to T("이름 · 글", "By text"))) { if (it != null) sort = it }); "name" -> name(b.name) { Boards.rename(b.id, it) }; "in" -> Pack.open(); "del" -> Boards.drop(b.id)
        "file" -> App.pool.execute { val x = Boards.export(b.id); App.main.post { Pack.send(b.name + ".cnboard", "application/octet-stream", x) } }; "html" -> App.pool.execute { val x = d.html(b.id) { n -> runCatching { Boards.pic(n).readBytes() }.getOrNull() }.toByteArray(); App.main.post { Pack.send(b.name + ".html", "text/html", x) } }; "csv" -> Pack.send(b.name + ".csv", "text/csv", d.csv(b.id).toByteArray()) } })
    fun menu(i: BoardItem) { val x = d.of(b.id); val n = x.indexOfFirst { it.id == i.id }; Ui.ask(Ask.Pick(null, i.text.ifEmpty { i.cols.joinToString(" · ") }.ifEmpty { T("그림", "Image") }.take(80), "", listOfNotNull(if (i.url.isNotEmpty()) "from" to T("있던 자리로", "Go to where it was") else null, if (i.k == "link") "open" to T("링크 열기", "Open link") else null, if (i.k != "row") "edit" to T("글 고치기", "Edit text") else null, if (i.k != "image") "copy" to T("복사", "Copy") else null, if (sort == "pos" && n > 0) "up" to T("위로", "Move up") else null, if (sort == "pos" && n in 0 until x.size - 1) "down" to T("아래로", "Move down") else null, if (d.boards.size > 1) "to" to T("다른 모음판으로", "Move to another board") else null, "del" to T("지우기", "Remove"))) { k -> when (k) {
        "from" -> spotOpen(i); "open" -> { Ui.page = null; Browser.open(i.href) }; "edit" -> Ui.ask(Ask.Write(null, T("글 고치기", "Edit text"), i.text, many = true) { s -> if (s != null) Boards.edit(i, s) }); "copy" -> PageDo.copy(if (i.k == "row") i.cols.joinToString("\t") else i.text.ifEmpty { i.href }); "up" -> Boards.move(i, b.id, x[n - 1].id); "down" -> Boards.move(i, b.id, x.getOrNull(n + 2)?.id); "del" -> Boards.remove(listOf(i))
        "to" -> Ui.ask(Ask.Pick(null, T("어느 모음판으로?", "Which board?"), "", d.boards.filter { it.id != b.id }.map { it.id to it.name }) { t -> if (t != null) Boards.move(i, t, null) }) } }) }
    Frame(b.name, if (of.size > 5) q else null, { q = it }, T("모음판에서 찾기", "Search this board"), {
        if (picked.isNotEmpty()) { Sub("${picked.size}"); if (picked.size in 2..6) IconBtn(Icons.Outlined.CompareArrows, T("비교", "Compare")) { Ui.compare = picked.map { it.id } }; IconBtn(Icons.Outlined.DeleteOutline, T("지우기", "Remove")) { Boards.remove(picked); sel.clear() }; IconBtn(Icons.Outlined.Close, T("고르기 끝", "Done selecting")) { sel.clear() } }
        else { IconBtn(Icons.Outlined.FolderOpen, T("모음판 고르기", "Choose board")) { choose() }; if (rows.isNotEmpty()) IconBtn(if (table) Icons.Outlined.ViewAgenda else Icons.Outlined.TableRows, if (table) T("카드로 보기", "View as cards") else T("표로 보기", "View as table")) { table = !table }; IconBtn(Icons.Outlined.PostAdd, T("쪽지 쓰기", "Write a note")) { note() }; IconBtn(Icons.Outlined.MoreHoriz, T("더 보기", "More")) { more() } }
    }) {
        if (list.isEmpty()) item { NowEmpty(if (q.isNotBlank()) T("찾는 것이 없습니다.", "Nothing found.") else T("페이지의 글을 고르거나 그림 · 링크를 길게 누르고 '모음판'을 고르면 여기에 모입니다. PC 의 ConNet 과 파일로 주고받을 수 있습니다.", "Select text, or hold an image or link on a page, then choose 'Board'. You can exchange boards with ConNet on a PC as a file."), if (q.isBlank()) T("쪽지 쓰기", "Write a note") else null) { note() } }
        else if (table && rows.isNotEmpty()) item { Grid(rows, ::menu) }
        else items(list, key = { it.id }) { i -> val on = i.id in sel; fun flip() { if (!sel.remove(i.id)) sel.add(i.id) }
            Column(Modifier.padding(vertical = 4.dp, horizontal = 4.dp).fillMaxWidth().clip(l.card).background(if (on) l.marker else l.surface).border(1.dp, if (on) l.accent else l.line, l.card).combinedClickable(role = Role.Button, onLongClick = { Ui.buzz(); flip() }) { if (sel.isNotEmpty()) flip() else if (i.k == "link") { Ui.page = null; Browser.open(i.href) } else if (i.url.isNotEmpty()) spotOpen(i) else menu(i) }.padding(start = 14.dp, top = 11.dp, bottom = 3.dp, end = 4.dp), Arrangement.spacedBy(6.dp)) {
                when (i.k) { "image" -> { Pic(i.file, i.text, Modifier.padding(end = 10.dp)); if (i.text.isNotEmpty()) Sub(i.text, lines = 2) }; "row" -> for (n in i.cols.indices) if (i.cols[n].isNotEmpty()) Row(Modifier.padding(end = 10.dp), Arrangement.spacedBy(12.dp)) { Sub(i.head(n), Modifier.width(92.dp)); Txt(i.cols[n], Modifier.weight(1f)) }; "link" -> Txt(i.text.ifEmpty { Urls.pretty(i.href) }, Modifier.padding(end = 10.dp), color = l.accent, lines = 3); else -> Txt(i.text, Modifier.padding(end = 10.dp), lines = 12) }
                Row(verticalAlignment = Alignment.CenterVertically) { if (on) Icon(Icons.Outlined.CheckCircle, T("골랐음", "Selected"), Modifier.size(18.dp), tint = l.accent) else if (i.url.isNotEmpty()) SiteIcon(Urls.host(i.url), null, 18.dp); Sub((if (i.url.isNotEmpty()) i.title.ifEmpty { Urls.host(i.url) } else if (i.k == "note") T("직접 쓴 글", "Written by you") else T("출처 없음", "No source")) + "  ·  " + Fmt.ago(i.at), Modifier.weight(1f).padding(horizontal = 8.dp), 1); IconBtn(Icons.Outlined.MoreHoriz, T("더 보기", "More"), size = 42.dp, tint = l.sub) { menu(i) } }
            } }
    }
    val c = Ui.compare; if (c.isNotEmpty()) of.filter { it.id in c }.let { x -> if (x.size > 1) Panel({ Ui.compare = emptyList() }) { Txt(T("고른 것 비교", "Compare selected"), Modifier.padding(8.dp), 18, bold = true); Grid(x, null) } else Ui.compare = emptyList() }
}

/** 머리글로 맞춘 표. 누르면 그 칸으로 차례 맞춤 (숫자는 숫자로) */
@Composable
private fun Grid(l0: List<BoardItem>, menu: ((BoardItem) -> Unit)?) {
    val l = LocalLook.current; val hs = l0.filter { it.k == "row" }.flatMap { i -> i.cols.indices.map(i::head) }.distinct(); val other = l0.any { it.k != "row" }; fun at(i: BoardItem, h: String) = i.cols.indices.firstOrNull { i.k == "row" && i.head(it) == h }?.let { i.cols[it] }.orEmpty()
    val rows = if (byCol !in hs) l0 else { val n = l0.all { at(it, byCol).isEmpty() || num(at(it, byCol)) != null }; val c = if (n) compareBy<BoardItem> { num(at(it, byCol)) ?: Double.MAX_VALUE } else compareBy { at(it, byCol).lowercase() }; if (up) l0.sortedWith(c) else l0.sortedWith(c.reversed()) }
    Column(Modifier.fillMaxWidth().horizontalScroll(rememberScrollState()).padding(6.dp)) {
        @Composable fun Cell(s: String, bold: Boolean = false, dim: Boolean = false, m: Modifier = Modifier) = Box(m.width(132.dp).heightIn(min = 42.dp).padding(horizontal = 8.dp, vertical = 7.dp), Alignment.CenterStart) { Txt(s, size = 14, bold = bold, color = if (dim) l.sub else l.text, lines = 6) }
        Row { if (other) Cell(T("글", "Text"), true); for (h in hs) Cell(h + if (byCol == h) (if (up) "  ↑" else "  ↓") else "", true, m = Modifier.clickable(role = Role.Button) { if (byCol == h) up = !up else { byCol = h; up = true } }); Cell(T("출처", "Source"), true) }
        for (i in rows) { Box(Modifier.height(1.dp).width(132.dp * (hs.size + 1 + if (other) 1 else 0)).background(l.line)); Row(Modifier.then(if (menu != null) Modifier.clickable(role = Role.Button) { menu(i) } else Modifier)) { if (other) Cell(if (i.k == "row") "" else i.text.ifEmpty { i.href }); for (h in hs) { val v = at(i, h); Cell(v, dim = rows.size > 1 && rows.all { at(it, h) == v }) }; Cell(i.title.ifEmpty { Urls.host(i.url) }, dim = true) } }
    }
}
