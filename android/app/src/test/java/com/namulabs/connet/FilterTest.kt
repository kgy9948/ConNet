package com.namulabs.connet

import com.namulabs.connet.filter.*
import org.junit.Assert.*
import org.junit.BeforeClass
import org.junit.Test
import java.io.File

/** PC 판 tests/unit/FilterTests.cs 와 같은 경우들 */
class FilterTest {
    companion object {
        @BeforeClass @JvmStatic fun up() { Psl.source = { File("../../src/Scripts/psl.txt").readLines().asSequence() }; Scriptlets.lib = { File("../../src/Scripts/scriptlets.js").readText() } }
        fun e(vararg l: String) = Engine.compile(listOf(ListText("t", l.joinToString("\n"))), false)
        fun b(e: Engine, u: String, src: String = "site.com", t: Int = RType.SCRIPT): Boolean { val q = Req(); return q.set(u, src, t) && e.check(q).block }
    }
    @Test fun sites() { for (t in "www.example.com=example.com example.com=example.com a.b.example.co.kr=example.co.kr news.naver.com=naver.com com=com co.kr=co.kr localhost=localhost 10.0.0.1=10.0.0.1 foo.github.io=foo.github.io a.foo.github.io=foo.github.io www.ck=www.ck x.www.ck=www.ck".split(' ')) { val (a, b) = t.split('='); assertEquals(a, b, Psl.site(a)) } }
    @Test fun input() {
        for (t in listOf("naver.com|https://naver.com", "example.com/a b|", "hello world|", "localhost:3000|http://localhost:3000", "127.0.0.1:8080/x|http://127.0.0.1:8080/x", "3.14|", "file.txt|", "https://a.com/x|https://a.com/x", "javascript:alert(1)|", "me@site.com|", "file:///sdcard/a|", "content://x/y|", "intent://x|", "data:text/html,a|", "nas:5000|http://nas:5000", "한국.com|https://한국.com", "300.1.1.1|", "a..com|")) { val (a, b) = t.split('|'); assertEquals(a, b, Urls.fromInput(a) ?: "") }
        assertEquals("https://a.com/x?id=3#h", Urls.clean("https://a.com/x?utm_source=a&id=3&fbclid=zz#h")); assertEquals("https://a.com/", Urls.clean("https://a.com/?gclid=1")); assertEquals("https://a.com/?q=utm_source", Urls.clean("https://a.com/?q=utm_source"))
        assertEquals("ko.wikipedia.org/wiki/한국", Urls.pretty("https://ko.wikipedia.org/wiki/%ED%95%9C%EA%B5%AD")); assertEquals("xn--pple-43d.com", Urls.pretty("https://xn--pple-43d.com/")); assertEquals("a.com/%20%E2%80%AE", Urls.pretty("https://a.com/%20%E2%80%AE")); assertEquals("a.com/x+y", Urls.pretty("https://a.com/x+y"))
        assertEquals("example.com", Urls.host("https://user:pw@Example.COM:8443/x@y")); assertEquals("https://ex.com:1", Urls.origin("https://u@Ex.com:1/x")); assertTrue(Urls.isLocal("192.168.0.3") && Urls.isLocal("nas") && !Urls.isLocal("8.8.8.8") && !Urls.isLocal("a.com"))
    }
    @Test fun basics() {
        val e = e("||ads.com^", "@@||ads.com/ok^", "/banner/*/img^", "|https://start.", ".swf|", "||ex.com/ad*.js\$script,domain=a.com|~b.a.com", "&adid=\$image", "||tp.com^\$third-party", "||only.com^\$1p", "bad.host.net", "0.0.0.0 hosts.file.org", "||nodoc.com^\$script,image", "||imp.com^\$important", "@@||imp.com^", "/^https:\\/\\/rx[0-9]+\\.com\\//", "||caps.com/AdS\$match-case",
            "*\$xhr,domain=xhr.com", "||deny.com^\$denyallow=ok.deny.com", "*\$script,domain=dx.com,denyallow=good.com", "||ent.com^\$domain=google.*", "||onlypop.com^\$popup", "||bf.com^", "||bf.com^\$badfilter", "||광고.com^", "/foo^", "||x.com^\$unknownopt")
        assertTrue(b(e, "https://ads.com/x")); assertTrue(b(e, "https://a.b.ads.com/x")); assertFalse(b(e, "https://notads.com/x")); assertFalse(b(e, "https://ads.com.kr/x")); assertFalse(b(e, "https://ads.com/ok/x")); assertFalse(b(e, "https://z.com/?u=ads.com"))
        assertTrue(b(e, "https://z.com/banner/foo/img")); assertTrue(b(e, "https://z.com/banner/foo/bar/img?x")); assertFalse(b(e, "https://z.com/banner/img")); assertTrue(b(e, "https://start.me/")); assertTrue(b(e, "https://z.com/a.swf")); assertFalse(b(e, "https://z.com/a.swf?x"))
        assertTrue(b(e, "https://ex.com/adfoo.js", "a.com")); assertTrue(b(e, "https://ex.com/adfoo.js", "x.a.com")); assertFalse(b(e, "https://ex.com/adfoo.js", "b.a.com")); assertFalse(b(e, "https://ex.com/adfoo.js", "c.com")); assertFalse(b(e, "https://ex.com/adfoo.js", "a.com", RType.IMAGE))
        assertTrue(b(e, "https://z.com/x?b=1&adid=3", "s.com", RType.IMAGE)); assertTrue(b(e, "https://tp.com/", "x.com")); assertFalse(b(e, "https://tp.com/", "www.tp.com")); assertTrue(b(e, "https://a.only.com/", "only.com")); assertFalse(b(e, "https://only.com/", "x.com"))
        assertTrue(b(e, "https://bad.host.net/")); assertTrue(b(e, "https://bad.host.net/", "", RType.DOC)); assertTrue(b(e, "https://hosts.file.org/x")); assertFalse(b(e, "https://ads.com/", "", RType.DOC)); assertTrue(b(e, "https://nodoc.com/x")); assertFalse(b(e, "https://nodoc.com/x", "s.com", RType.XHR))
        assertTrue(b(e, "https://imp.com/x")); assertTrue(b(e, "https://rx12.com/a")); assertFalse(b(e, "https://rx.com/a")); assertTrue(b(e, "https://caps.com/AdS")); assertFalse(b(e, "https://caps.com/ads"))
        assertTrue(b(e, "https://q.com/", "xhr.com", RType.XHR)); assertFalse(b(e, "https://q.com/", "xhr.com", RType.SCRIPT)); assertTrue(b(e, "https://deny.com/")); assertFalse(b(e, "https://ok.deny.com/")); assertTrue(b(e, "https://zz.com/a.js", "dx.com")); assertFalse(b(e, "https://good.com/a.js", "dx.com"))
        assertTrue(b(e, "https://ent.com/", "www.google.co.kr")); assertFalse(b(e, "https://ent.com/", "notgoogle.de")); assertTrue(b(e, "https://onlypop.com/", "a.com", RType.POPUP)); assertFalse(b(e, "https://onlypop.com/", "a.com")); assertFalse(b(e, "https://bf.com/")); assertFalse(b(e, "https://x.com/a"))
        assertTrue(b(e, "https://z.com/foo", "a.com", RType.OTHER)); assertTrue(b(e, "https://z.com/foo?1", "a.com", RType.OTHER)); assertFalse(b(e, "https://z.com/food", "a.com", RType.OTHER)); assertTrue(b(e, "https://" + java.net.IDN.toASCII("광고.com") + "/x"))
    }
    @Test fun extras() {
        val e = e("||r.com/a.js\$script,redirect=noopjs", "||s.com^", "||s.com/x.js\$script,redirect-rule=google-ima.js:5", "*\$removeparam=gclid", "||p.com^\$removeparam=/^trk/", "@@||np.com^\$removeparam", "@@||g.com^\$ghide", "@@||all.com^\$document", "@@||eh.com^\$elemhide", "!#if env_mobile", "||mob.com^", "!#else", "||desk.com^", "!#endif", "!#if (ext_ublock && !env_mobile) || false", "||cond.com^", "!#endif")
        val q = Req(); q.set("https://r.com/a.js", "z.com", RType.SCRIPT); assertEquals("noopjs", e.check(q).redirect); q.set("https://s.com/x.js", "z.com", RType.SCRIPT); assertEquals("google-ima.js", e.check(q).redirect); q.set("https://s.com/y.js", "z.com", RType.SCRIPT); assertTrue(e.check(q).block && e.check(q).redirect == null)
        q.set("https://p.com/?gclid=1&trk_a=3", "p.com", RType.DOC); assertEquals(setOf("gclid", "/^trk/"), e.params(q)!!.toSet()); q.set("https://np.com/?gclid=1", "np.com", RType.DOC); assertNull(e.params(q))
        q.set("https://g.com/", "g.com", RType.DOC); assertEquals(2, e.pageFlags(q)); q.set("https://all.com/", "all.com", RType.DOC); assertEquals(8, e.pageFlags(q)); q.set("https://eh.com/", "eh.com", RType.DOC); assertEquals(1, e.pageFlags(q))
        assertFalse(b(e, "https://mob.com/")); assertTrue(b(e, "https://desk.com/")); assertTrue(b(e, "https://cond.com/"))
    }
    @Test fun cosmetic() {
        val e = e("##.ad-box", "###top-ad", "##.ad-x > div", "##a[href^=\"https://ad.\"]", "ex.com##.mine", "ex.com,~sub.ex.com##.two", "ex.com#@#.ad-box", "#@#.gone", "##.gone", "ex.com##.p:has-text(광고)", "ex.com##.s:style(color: red)", "ex.com##.x:style(background: url(//a))", "ex.com##+js(set, foo.bar, false)", "google.*##.ent", "a.com#%#//scriptlet('ubo-aopr.js', 'x')", "ex.com##.bad{color:red}")
        val g = ArrayList<String>(); e.generic(listOf(".ad-box", "#top-ad", ".ad-x", ".gone", ".zz"), null, g); assertEquals("#top-ad|.ad-box|.ad-x > div", g.sorted().joinToString("|")); val c = ArrayList<String>(); e.genericComplex(null, c); assertEquals(1, c.size)
        val h = e.forHost("www.ex.com"); assertEquals(listOf(".mine", ".two"), h.hide.sorted()); assertTrue(".ad-box" in h.except); assertEquals(".p:has-text(광고)", h.proc.single()); assertEquals(".s\tcolor: red", h.style.single()); assertEquals("set, foo.bar, false", h.js.single())
        assertEquals(listOf(".mine"), e.forHost("sub.ex.com").hide); assertEquals(listOf(".ent"), e.forHost("www.google.co.kr").hide); assertEquals("aopr, x", e.forHost("a.com").js.single()); assertEquals("acs|a,b|q, r|/x,y/", Scriptlets.args("acs, a\\,b, 'q, r', /x\\,y/, ").joinToString("|"))
        assertTrue(Scriptlets.code(h.js)!!.contains("[[\"set\",[\"foo.bar\",\"false\"]]]"))
    }
    @Test fun snapshot() {
        val e = e("||ads.com^", "x.com##.a", "/track/*\$image,domain=a.com"); val f = File.createTempFile("cnt", ".bin"); e.save(f, "k1"); assertNull(Engine.load(f, "k2")); val g = Engine.load(f, "k1")!!
        assertTrue(b(g, "https://ads.com/") && g.forHost("x.com").hide.size == 1 && b(g, "https://z.com/track/1", "a.com", RType.IMAGE)); f.writeBytes(f.readBytes().let { it.copyOf(it.size - 9) }); assertNull(Engine.load(f, "k1")); f.delete()
    }
    @Test fun regexLiteral() { fun l(x: String) = Compiler.rxLiteral(x)?.let { String(it) }
        assertEquals("/m/js", l("\\/m\\/js(?:drive|nom)\\.js\\b")); assertNull(l("foo|bar")); assertNull(l("^https:\\/\\/[a-z]+\\.[a-z]+")); assertEquals("abc", l("abcd?e[x-z]f")); assertEquals("jusoyo", l("^https:\\/\\/jusoyo[0-9]+\\.(net|com)")); assertNull(l("(?:abcdef)")) }
    /** 실제 목록: CN_LISTS=폴더 */
    @Test fun real() {
        val dir = System.getProperty("lists") ?: ""; if (dir.isEmpty()) return
        val ls = listOf("easylist", "easyprivacy", "listkr", "ubo", "ubo-privacy", "ubo-badware", "ubo-unbreak").map { n -> ListText(n, n.startsWith("ubo")) { File(dir, "$n.txt").readText() } }
        val t = System.nanoTime(); val e = Engine.compile(ls); val tc = (System.nanoTime() - t) / 1000000; val f = File.createTempFile("cnt", ".bin"); e.save(f, "k"); val t2 = System.nanoTime(); val g = Engine.load(f, "k")!!; val tl = (System.nanoTime() - t2) / 1000000
        println("rules ${e.netRules}+${e.cosRules} compile ${tc}ms load ${tl}ms ${f.length() / 1024} KB loose ${e.ix.map { it.loose.size }}")
        if (System.getenv("LOOSE") != null) for (i in 0..7) for (r in e.ix[i].loose) { val (id, n) = e.ruleSource(r); println("L$i " + File(dir, "$id.txt").useLines { it.elementAt(n - 1) }.take(150)) }
        val us = listOf("https://www.google-analytics.com/analytics.js|naver.com|4", "https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js|blog.com|4", "https://s.pstatic.net/static/www/mobile/edit/2016/0705/mobile_212852414260.png|www.naver.com|16", "https://www.youtube.com/s/player/12ab/player_ias.vflset/ko_KR/base.js|www.youtube.com|4", "https://i.ytimg.com/vi/abc/hq720.jpg?sqp=-oaymwEcCNAFEJQDSFXyq4qpAw4&rs=AOn4|www.youtube.com|16").map { it.split('|') }
        val uf = File(System.getenv("CN_URLS") ?: "-"); if (uf.exists()) { val l = uf.readLines().map { it.split(' ', limit = 4) }.filter { it.size == 4 && it[2] != "1" }; val q = Req(); fun run(p: (Req) -> Unit): Double { repeat(30) { for (x in l) if (q.set(x[3], x[0], x[2].toInt())) p(q) }; val t = System.nanoTime(); repeat(30) { for (x in l) if (q.set(x[3], x[0], x[2].toInt())) p(q) }; return (System.nanoTime() - t) / 1000.0 / 30 / l.size }; println("real urls ${l.size}: set %.1f us, all %.1f us, blocked ${l.count { q.set(it[3], it[0], it[2].toInt()) && g.check(q).block }}".format(run { }, run { g.check(it) })) }
        val q = Req(); repeat(4000) { for (u in us) { q.set(u[0], u[1], u[2].toInt()); g.check(q) } }; val t3 = System.nanoTime(); repeat(4000) { for (u in us) { q.set(u[0], u[1], u[2].toInt()); g.check(q) } }; println("%.2f us/request".format((System.nanoTime() - t3) / 20000 / 1000.0))
        assertTrue(b(g, us[0][0], us[0][1])); assertTrue(b(g, us[1][0], us[1][1])); assertFalse(b(g, us[3][0], us[3][1])); assertFalse(b(g, us[2][0], us[2][1], RType.IMAGE)); f.delete()
    }
}
