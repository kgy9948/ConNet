package com.namulabs.connet

import com.namulabs.connet.filter.*
import org.junit.Assert.*
import org.junit.BeforeClass
import org.junit.Test
import java.io.File

/** 자주 쓰는 말과 사이트: PC 판과 같은 시험 자료(tests/habits.tsv)와 같은 규칙 */
class HabitTest {
    companion object { @BeforeClass @JvmStatic fun up() { Psl.source = { File("../../src/Scripts/psl.txt").readLines().asSequence() } } }
    private val eng = listOf("https://www.google.com/search?q=%s", "https://search.naver.com/search.naver?query=%s", "https://www.youtube.com/results?search_query=%s"); private val now = System.currentTimeMillis(); private val day = 86400000L
    private fun g(q: String) = "https://www.google.com/search?q=" + java.net.URLEncoder.encode(q, "UTF-8")
    private fun make(vararg l: Triple<String, Int, Long>) = Habits().apply { for ((u, n, ago) in l) for (i in 0 until n) learn(u, "", false, now - ago * day - i * 3600000L, eng) }
    @Test fun cases() {
        var n = 0; for (line in File("../../tests/habits.tsv").readLines()) { if (line.isEmpty() || line[0] == '#') continue; val c = line.split('\t'); n++; when (c[0]) {
            "secret" -> assertEquals(line, c[2], if (Habits.secret(c[1])) "1" else "0")
            "address" -> { val a = Habits.address(c[1]); assertEquals(line, c[2] + c[3], (a?.first ?: "-") + if (a?.second == true) 1 else 0) }
            "show" -> assertEquals(line, c[2], if (Habits.showable(c[1])) "1" else "0")
            "phrase" -> assertEquals(line, c[2], Habits.phrase(c[1], eng) ?: "-")
            "keys" -> assertEquals(line, c[2] + "/" + c[3], Habits.strokes(c[1]) + "/" + (Habits.initials(c[1]) ?: "-"))
            "find" -> assertEquals(line, c[3], make(*c[2].split(';').map { Triple(g(it), 2, 1L) }.toTypedArray()).find(c[1], 5, now).firstOrNull()?.key ?: "-")
            else -> fail(line) } }; assertTrue(n > 60)
    }
    @Test fun order() {
        val h = make(Triple("https://www.naver.com/", 12, 0L), Triple("https://navigate.example.com/", 3, 0L), Triple("https://github.com/", 10, 0L), Triple("https://github.com/a/b", 4, 0L), Triple(g("날씨"), 6, 0L), Triple(g("날개"), 2, 40L))
        assertEquals("naver.com", h.best("na", now)?.text); assertEquals("er.com", Habits.rest(h.best("https://nav", now)!!, "https://nav")); assertEquals("github.com", h.best("gith", now)?.text); assertEquals("github.com/a/b", h.best("github.com/", now)?.text); assertNull(h.best("http://gith", now)); assertNull(h.best("aver", now)); assertNull(h.best("", now)); assertEquals(listOf("날씨", "날개"), h.find("날", 5, now).map { it.key })
        assertNull(make(Triple(g("하나"), 1, 0L)).best("하", now)); assertNull(make(Triple(g("java"), 5, 0L), Triple(g("javascript"), 6, 0L)).best("java", now)); val r = make(Triple("https://old.example/", 8, 120L), Triple("https://ole.example/", 3, 0L)); assertEquals("ole.example", r.best("ol", now)?.text); assertEquals("ole.example", r.top(5, now)[0].text)
        val x = Habit('w', "a"); x.use(now - 21 * day); assertEquals(.5, x.score(now), .01); assertFalse(x.use(now - 21 * day + 60000)); for (i in 0 until 60) x.use(now - (60 - i) * 3600000L); assertEquals(61, x.count); assertEquals(16, x.at.size); assertTrue(x.score(now) in 50.0..61.0)
        val m = Habits(); m.learn("https://blog.example/post", "겨울 여행 준비", false, now, eng); assertEquals(1, m.find("ㄱㅇ ㅇㅎ", 3, now).size)
    }
    @Test fun deleting() {
        val log = ArrayList<String>(); val h = make(Triple(g("선물"), 4, 0L), Triple("https://shop.example/a", 3, 0L)); h.saved = { x, gone -> log.add((if (gone) "-" else "+") + x.key) }; val w = h.get('w', "선물")!!; h.remove(listOf(w)); assertTrue(h.find("선물", 5, now).isEmpty()); h.learn(g("선물"), "", false, now + day, eng); h.restore(listOf(w)); assertEquals(5, h.get('w', "선물")!!.count); assertEquals(listOf("-선물", "+선물", "+선물"), log)
        val gone = h.setBar('w', "선물", true); assertEquals(1, gone.size); h.learn(g("선물"), "", false, now + 2 * day, eng); assertNull(h.get('w', "선물")); h.setBar('w', "선물", false); h.restore(gone); assertNotNull(h.get('w', "선물")); h.setBar('s', "https://shop.example/a", true); h.learn("https://www.shop.example/b", "", true, now, eng); assertTrue(h.all.none { it.kind == 's' }); assertEquals(listOf("sshop.example"), h.bars)
        val mark = Habit('b', "https://m.example/x", "표", 0, 1, 1.0, now); assertEquals(1, h.find("표", 3, now, false, listOf(mark)).size); h.setBar('u', mark.key, true); assertEquals(0, h.find("표", 3, now, false, listOf(mark)).size)
    }
    @Test fun clearing() {
        val h = Habits(); for (t in listOf(0L, 2L, 5L)) h.learn("https://both.example/", "", false, now - t * day - 600000, eng); h.learn(g("방금"), "", false, now - 600000, eng); h.learn(g("어제"), "", false, now - day, eng); h.clear(now - 3600000, Long.MAX_VALUE); assertNull(h.get('w', "방금")); assertNotNull(h.get('w', "어제")); assertEquals(2, h.get('s', "https://both.example/")!!.count); h.clear(1, now - 4 * day); assertEquals(1, h.get('s', "https://both.example/")!!.count); h.clear(0, Long.MAX_VALUE); assertTrue(h.all.isEmpty())
        h.learn(g("하나"), "", false, now, eng); h.unlearn(g("하나"), now, true, eng); assertTrue(h.all.isEmpty())
        h.words = false; h.learn(g("하나"), "", false, now, eng); assertTrue(h.all.isEmpty()); h.words = true; h.learn(g("하나"), "", false, now, eng); h.learn(g("하나"), "", false, now + day, eng); assertNotNull(h.best("하", now)); h.words = false; assertNull(h.best("하", now)); assertTrue(h.top(5, now).isEmpty())
    }
    @Test fun composing() {
        assertTrue(Habits.may("na", "nav", 3, null)); assertTrue("영문 자판의 밑줄", Habits.may("na", "nav", 3, "nav")); assertFalse("한글 조합 중", Habits.may("", "날", 1, "날")); assertFalse(Habits.may("날", "날ㅆ", 2, "ㅆ")); assertTrue("띄어 쓴 뒤", Habits.may("날씨", "날씨 ", 3, null)); assertFalse("지울 때", Habits.may("nav", "na", 2, null)); assertFalse("붙여넣기", Habits.may("", "naver", 5, null)); assertFalse("가운데", Habits.may("nav", "nxav", 2, null))
    }
    @Test fun speed() {
        val r = java.util.Random(5); val h = Habits(6000, 6000); val a = "news shop cafe blog game map mail docs".split(' '); val b = "날씨 뉴스 맛집 노래 영화 게임 지도 환율".split(' '); fun n() = b[r.nextInt(8)] + " " + a[r.nextInt(8)] + r.nextInt(99999)
        repeat(5000) { h.learn(g(n()), "", false, now - (r.nextDouble() * 60 * day).toLong(), eng); h.learn("https://" + a[r.nextInt(8)] + r.nextInt(999999) + ".com/", n(), false, now - (r.nextDouble() * 60 * day).toLong(), eng) }; assertTrue(h.all.size > 9800); h.warm(); for (q in listOf("n", "news", "ㄴㅆ", "날씨 뉴스")) { repeat(5) { h.find(q, 9, now); h.best(q, now) }; val t = System.nanoTime(); repeat(10) { h.find(q, 9, now); h.best(q, now) }; val ms = (System.nanoTime() - t) / 1e7; println("$q $ms ms"); assertTrue("$q $ms", ms < 40) }
        val s = Habits(100, 100); for (i in 0 until 500) s.learn("https://s$i.example/", "", false, now - (500 - i) * 3600000L, eng); assertTrue(s.all.size <= 106); assertNotNull(s.get('s', "https://s499.example/"))
    }
}
