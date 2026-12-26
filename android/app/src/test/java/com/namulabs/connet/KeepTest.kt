package com.namulabs.connet

import org.json.JSONObject
import org.junit.Assert.*
import org.junit.Test

/** 나중에 볼 자리 · 쪽지 · 모음판의 자료 규칙 (PC 판 PinTests · BoardTests 와 같은 경우) */
class KeepTest {
    private fun pin(s: String) = Pin.read(JSONObject(s))
    @Test fun pins() {
        assertEquals("42%", pin("""{"id":"a","k":"later","url":"https://a.example/x","spot":{"q":"첫 줄","p":42}}""")!!.where); assertEquals("1:02:05", pin("""{"id":"a","k":"later","url":"https://v.example/","spot":{"v":3725,"d":7000}}""")!!.where); assertEquals("1:05", pin("""{"id":"a","k":"later","url":"https://v.example/","spot":{"v":65,"d":700}}""")!!.where)
        for (bad in listOf("""{"id":"x","k":"note","url":"https://a.example/","text":" "}""", """{"id":"x","k":"run","url":"https://a.example/","text":"a"}""", """{"id":"x","k":"note","url":"javascript:alert(1)","text":"a"}""", """{"id":"../x","k":"note","url":"https://a.example/","text":"a"}""")) assertNull(bad, pin(bad))
        assertEquals(4000.0, pin("""{"id":"x","k":"note","url":"https://a.example/","text":"a","dy":1e9}""")!!.dy, 0.0)
        val l = mutableListOf(pin("""{"id":"x","k":"note","m":10,"url":"https://a.example/","text":"a"}""")!!, pin("""{"id":"y","k":"later","m":10,"url":"https://a.example/#one"}""")!!); val g = HashMap<String, Long>()
        val d = JSONObject("""{"kind":"connet-pins","pins":[{"id":"x","k":"note","m":9,"url":"https://a.example/","text":"old"},{"id":"z","k":"later","m":20,"url":"https://a.example/#two","spot":{"q":"새 자리"}}],"gone":{}}""")
        assertEquals(1, Pins.merge(l, g, d, 1000)); assertEquals("a", l.first { it.id == "x" }.text); assertEquals(listOf("z"), l.filter { it.k == "later" }.map { it.id }); assertEquals("다시 넣으면 그대로", 0, Pins.merge(l, g, d, 1000)); assertEquals(1, Pins.merge(l, g, JSONObject("""{"gone":{"x":50}}"""), 1000)); assertEquals("지운 것은 돌아오지 않음", 0, Pins.merge(l, g, JSONObject("""{"pins":[{"id":"x","k":"note","m":40,"url":"https://a.example/","text":"a"}]}"""), 1000))
        assertEquals(l[0].json().toString(), Pin.read(JSONObject(l[0].json().toString()))!!.json().toString())
    }
    private val board = """{"v":1,"kind":"connet-board","boards":[{"id":"b1","name":" 의자  고르기 ","m":1}],"items":[{"id":"i1","b":"b1","m":1,"at":1,"k":"row","pos":1,"cols":["파란 의자","12,900원"],"heads":["이름","값"],"url":"https://a.example/","title":"가"},{"id":"i2","b":"b1","m":1,"at":2,"k":"text","pos":2,"text":"=1+1"},{"id":"i3","b":"b1","m":1,"at":3,"k":"note","pos":3,"text":"a,\"b\""},{"id":"i4","b":"none","m":1,"k":"note","pos":3,"text":"x"},{"id":"i5","b":"b1","m":1,"k":"image","pos":9,"file":"../x.png"},{"id":"i6","b":"b1","m":1,"k":"link","pos":9,"href":"javascript:1"}],"gone":{}}"""
    @Test fun boards() {
        val d = BoardData(); d.load(JSONObject(board)); assertEquals(listOf("i1", "i2", "i3"), d.of("b1").map { it.id }); assertEquals("의자 고르기", d.boards[0].name)
        d.move("i3", "b1", "i1", 5); assertEquals(listOf("i3", "i1", "i2"), d.of("b1").map { it.id }); repeat(80) { d.move(if (it % 2 == 0) "i2" else "i3", "b1", "i1", 5L) }; assertEquals("좁아지면 자리를 다시 매김", 3, d.of("b1").map { it.pos }.distinct().size); assertEquals(listOf("i2", "i3", "i1"), d.of("b1").map { it.id })
        val c = d.csv("b1"); assertTrue(c, c.startsWith("\uFEFF")); assertTrue(c, "'=1+1" in c); assertTrue(c, "\"a,\"\"b\"\"\"" in c); assertTrue(c, "\"12,900원\"" in c); val h = d.html("b1") { null }; assertTrue(h, "<th>이름</th>" in h && "a,&quot;b&quot;" in h)
        val e = BoardData(); assertEquals(3, e.merge(d.json("b1")) { false }); assertEquals(0, e.merge(d.json("b1")) { false }); assertEquals(d.of("b1").map { it.json().toString() }, e.of("b1").map { it.json().toString() })
        val png = byteArrayOf(0x89.toByte()) + "PNG\r\n\u001a\n".toByteArray() + ByteArray(8); assertEquals("png", Boards.kind(png)); assertNull(Boards.kind("<svg xmlns=...".toByteArray())); assertNull(Boards.all(ByteArray(100).inputStream(), 50)); assertEquals(100, Boards.all(ByteArray(100).inputStream(), 100)!!.size)
    }
}
