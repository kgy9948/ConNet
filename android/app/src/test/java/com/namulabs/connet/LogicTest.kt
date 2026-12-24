package com.namulabs.connet

import com.namulabs.connet.filter.*
import org.junit.Assert.*
import org.junit.BeforeClass
import org.junit.Test
import java.io.File

class LogicTest {
    companion object { @BeforeClass @JvmStatic fun up() { Psl.source = { File("../../src/Scripts/psl.txt").readLines().asSequence() } } }
    @Test fun bookmarksHtml() {
        val s = """<!DOCTYPE NETSCAPE-Bookmark-file-1><DL><p><DT><H3 ADD_DATE="1" PERSONAL_TOOLBAR_FOLDER="true">북마크바</H3><DL><p><DT><A HREF="https://a.com/?x=1&amp;y=2" ADD_DATE="1700000000" ICON="data:image/png;base64,AA">가 &amp; 나</A><DT><H3>일/회사</H3><DL><p><DT><A HREF="https://b.com/">B</A><DT><A HREF="javascript:alert(1)">나쁨</A></DL><p><DT><A HREF="https://c.com/">C</A></DL><p></DL><p>"""
        val l = Import.html(s); assertEquals(3, l.size); assertEquals("https://a.com/?x=1&y=2", l[0].url); assertEquals("가 & 나", l[0].title); assertEquals("", l[0].folder); assertEquals(1700000000000L, l[0].time); assertEquals("일·회사", l[1].folder); assertEquals("", l[2].folder)
        val again = Import.html(Import.export(listOf(Mark("https://a.com/?q=\"&", "<가>", "x/y", 5000), Mark("https://b.com/", "B", "", 0)))); assertEquals(2, again.size); assertEquals("https://a.com/?q=\"&", again.first { it.folder == "x/y" }.url); assertEquals("<가>", again.first { it.folder == "x/y" }.title)
    }
    @Test fun importJson() {
        val (m, _) = Import.json("""{"roots":{"bookmark_bar":{"children":[{"type":"url","name":"A","url":"https://a.com/","date_added":"13344473600000000"},{"type":"folder","name":"F","children":[{"type":"url","name":"B","url":"https://b.com/"}]}],"name":"북마크바"}}}"""); assertEquals(listOf("", "F"), m.map { it.folder })
        val (f, _) = Import.json("""{"root":"placesRoot","children":[{"root":"toolbarFolder","title":"toolbar","children":[{"title":"X","children":[{"uri":"https://c.com/","title":"C","dateAdded":1700000000000000}]}]}]}"""); assertEquals("X", f[0].folder); assertEquals(1700000000000L, f[0].time)
        val (_, h) = Import.json("""{"Browser History":[{"title":"T","url":"https://d.com/","time_usec":1700000000000000},{"url":"chrome://x"}]}"""); assertEquals(1, h.size); assertEquals(1700000000000L, h[0].third)
    }
    @Test fun names() {
        assertEquals("한글 문서.txt", Downloads.nameOf("https://a.com/x", "attachment; filename=\"x.txt\"; filename*=UTF-8''%ED%95%9C%EA%B8%80%20%EB%AC%B8%EC%84%9C.txt", null)); assertEquals("passwd", Downloads.nameOf("https://a.com/x", "attachment; filename=\"../../etc/passwd\"", null)); assertEquals("a b+c.pdf", Downloads.nameOf("https://a.com/d/a%20b+c.pdf?x=/y.exe", null, "application/pdf")); assertEquals("download", Downloads.nameOf("https://a.com/", null, null))
        val raw = String("문서.hwp".toByteArray(charset("EUC-KR")), Charsets.ISO_8859_1); assertEquals("문서.hwp", Downloads.nameOf("https://a.com/x", "attachment; filename=$raw", null)); assertEquals("agpj.exe", Downloads.safe("a\u202Egpj.exe", null)); assertTrue(Downloads.safe("가".repeat(300) + ".zip", null).let { it.length <= 120 && it.endsWith(".zip") })
    }
    @Test fun layout() {
        val g = Group("g", "G", 0); val t = List(5) { Tab() }; t[1].group = "g"; t[3].group = "g"; val (c, h) = OverLayout.make(t, listOf(g), 400f, 1.3f, false); assertEquals(6, c.size); val a = c.filter { it.tab != null }; for (i in a.indices) for (j in a.indices) if (i < j) assertFalse(a[i].x < a[j].x + a[j].w && a[j].x < a[i].x + a[i].w && a[i].y < a[j].y + a[j].h && a[j].y < a[i].y + a[i].h); assertTrue(c.all { it.x >= 0 && it.x + it.w <= 400f && it.y + it.h <= h }); val gi = c.indexOfFirst { it.group != null }; assertSame(t[1], c[gi + 1].tab); assertSame(t[3], c[gi + 2].tab)
        g.folded = true; assertEquals(4, OverLayout.make(t, listOf(g), 400f, 1.3f, false).first.size)
    }
    @Test fun host() {
        fun f(n: Int): (String) -> Boolean = { it.length <= n }
        assertEquals("a.b.example.co.kr", fitHost("a.b.example.co.kr", f(30))); assertEquals("…b.example.co.kr", fitHost("a.b.example.co.kr", f(16))); assertEquals("…example.co.kr", fitHost("paypal.com.login.example.co.kr", f(15))); assertTrue(fitHost("paypal.com.very-long-evil-domain.com", f(12)).endsWith("domain.com")) }
    @Test fun scripts() { val s = UserScripts.parse("// ==UserScript==\n// @name  시험\n// @match *://*.a.com/x/*\n// @exclude https://b.a.com/*\n// @run-at document-start\n// ==/UserScript==\n1", false); assertEquals("시험", s.name); assertFalse(s.late); val r = Regex(UserScripts.rx(s.match[0])); assertTrue(r.containsMatchIn("https://a.com/x/1") && r.containsMatchIn("http://z.a.com/x/") && !r.containsMatchIn("https://evil.com/a.com/x/") && !r.containsMatchIn("https://aa.com/x/")); val c = UserScripts.parse("/* ==UserStyle==\n@name  밤\n@match https://a.com/*\n==/UserStyle== */ body{}", true); assertEquals("밤", c.name); assertEquals(listOf("https://a.com/*"), c.match) }
    @Test fun types() { assertEquals(RType.STYLE, Shield.typeOf("https://a.com/x", "text/css,*/*;q=0.1", false, null)); assertEquals(RType.SCRIPT, Shield.typeOf("https://a.com/x.js?v=1", "*/*", false, null)); assertEquals(RType.DOC, Shield.typeOf("https://a.com/", "text/html", true, null)); assertTrue(Shield.typeOf("https://a.com/collect", "*/*", false, null) and RType.XHR != 0) }
    @Test fun diff() {
        val a = Diff.clean("공지\r\n\n  가격   12,000원 \n3분 전\n재고 5개\n끝"); assertEquals("공지\n가격 12,000원\n재고 5개\n끝", a)
        val r = Diff.compare(a, "공지\n새 소식\n가격 11,500원\n끝"); assertEquals("new|num|gone", r.joinToString("|") { it.k }); assertEquals("가격 12,000 → 11,500원", Diff.line(r[1])); assertTrue(Diff.say(r).startsWith("가격 12,000 → 11,500원"))
        assertEquals(0, Diff.compare("가\n나\n다", "나\n다\n가").size); assertEquals(1, Diff.compare("", "가").size); assertEquals("gone", Diff.compare("가\n나", "나")[0].k)
        val n = Diff.numbers("$ 1,234.5 off\n기온 -3.5℃, 습도 40 %"); assertEquals(listOf(1234.5, -3.5, 40.0), n.map { it.value }); assertEquals(listOf(1, 1, 1), n.map { it.unit.length }); assertEquals("기온 -0℃, 습도 0 %|1", n[2].key); assertEquals("$", Diff.numbers("$ 20")[0].unit)
    }
    @Test fun followJson() {
        val f = Follow.read(org.json.JSONObject("""{"id":"ab12cd34","m":5.0,"url":"https://a.com/x","sel":"#p","every":77,"snaps":[{"t":1,"text":"값 10원"},{"t":2.0,"text":"값 9원"}],"nums":[[1,10],[2,9.5]],"seen":1}"""))!!; assertEquals(60, f.every); assertTrue(f.fresh); assertEquals(9.5, f.nums[1].second, 0.0)
        val g = Follow.read(f.json())!!; assertEquals(f.json().toString(), g.json().toString()); assertNull(Follow.read(org.json.JSONObject("""{"id":"a","url":"javascript:1"}"""))); f.nums = emptyList(); Follows.count(f, "값 8원", 9); assertEquals("원", f.unit); assertEquals(8.0, f.nums[0].second, 0.0)
        assertTrue(Follows.bare("https://a.com/x#y") == "https://a.com/x" && Follows.bare("https://a.com/#/y") == "https://a.com/#/y")
    }
    @Test fun fixJson() {
        fun r(s: String) = Fix.read(org.json.JSONObject("""{"id":"ab","m":1,"site":"A.com","path":"/n/*","sel":"#x","was":"글",$s}"""))
        val f = r(""""do":"move","x":1.234,"y":99999""")!!; assertEquals(1.23, f.x, 0.0); assertEquals(20000.0, f.y, 0.0); assertEquals(f, Fix.read(f.json()))
        assertTrue(f.hits("www.a.com", "/n/1") && !f.hits("ba.com", "/n/1") && !f.hits("a.com", "/m")); assertNull(r(""""do":"script"""")); assertNull(Fix.read(f.json().put("sel", "a{}"))); assertEquals("", r(""""do":"color","fg":"red","bg":"#00ff00"""")!!.fg); assertEquals(.3, r(""""do":"zoom","z":0""")!!.z, 0.0); assertTrue(r(""""do":"zoom","z":1""")!!.empty)
        assertEquals("/a/b", Fix.pathOf("https://a.com/a/b?x=1#y")); assertEquals("/", Fix.pathOf("https://a.com"))
    }
    @Test fun pathLines() {
        fun n(id: String, p: String, at: Long) = Node(id, p, "https://a.com/$id", id, at, "link")
        val l = Trail.lines(listOf(n("a", "", 1), n("b", "a", 2), n("c", "b", 3), n("d", "b", 5), n("e", "c", 4), n("x", "gone", 9)))
        assertEquals("x", l[0][0].n.id); assertEquals("a0 b0 c1 e1 d0", l[1].joinToString(" ") { it.n.id + it.d }); assertTrue(l[1][2].first && l[1][3].last && l[1][4].last && !l[1][4].first)
        val s = Trail.read(Trail.json(l[1].map { it.n }, "이름")); assertEquals(5, s.size); assertEquals("", s[0].p); assertEquals("b", s[2].p)
    }
    /** PC 판이 내보낸 파일(test/resources/pc)을 읽고, 이 앱이 내보낸 것은 build/xfer 에 두어 PC 판으로 읽어 볼 수 있게 */
    @Test fun filesFromPc() {
        fun j(n: String) = org.json.JSONObject(File("src/test/resources/pc/$n").readText())
        fun out(n: String, o: org.json.JSONObject) { File("build/xfer").mkdirs(); File("build/xfer/$n").writeText(o.toString()) }
        val a = j("a.cnfix"); val r = objs(a, "rules").map { Fix.read(it) }; assertTrue(r.size >= 6 && r.all { it != null }); out("a.cnfix", Fixes.json(r.filterNotNull() + r[0]!!.copy(id = "zoom1", act = "zoom", z = 1.3) + r[0]!!.copy(id = "txt1", act = "text", text = "가\n\"나\" <b>", path = "/n/*", on = false), emptyMap()))
        val b = j("a.cnfollow"); val f = objs(b, "items").map { Follow.read(it)!! }; assertTrue(f.size >= 2 && f.all { it.snaps.isNotEmpty() }); assertEquals("개", f[1].unit); assertEquals(8.0, f[1].nums.last().second, 0.0); assertEquals("맨 아래 재고 12 → 11개", Diff.say(Diff.compare(f[1].snaps[0].text, f[1].snaps[1].text))); out("a.cnfollow", Follows.json(f, emptyMap()))
        val c = Trail.read(j("a.cnpath")); assertEquals(6, c.size); assertEquals("의자 찾기", j("a.cnpath").getString("name")); assertEquals(1, Trail.lines(c).size); out("a.cnpath", Trail.json(c, "의자 찾기"))
    }
}
