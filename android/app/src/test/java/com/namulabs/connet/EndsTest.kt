package com.namulabs.connet

import com.namulabs.connet.filter.Psl
import org.junit.Assert.*
import org.junit.BeforeClass
import org.junit.Test
import java.io.ByteArrayOutputStream
import java.io.File

class EndsTest {
    companion object { @BeforeClass @JvmStatic fun up() { Psl.source = { File("../../src/Scripts/psl.txt").readLines().asSequence() } } }
    /** 시험용 protobuf 쓰기 */
    private class W { val o = ByteArrayOutputStream(); fun v(x0: Long) { var x = x0; while (true) { val b = (x and 127).toInt(); x = x ushr 7; if (x == 0L) { o.write(b); return }; o.write(b or 128) } }; fun n(k: Int, x: Long) = apply { v((k shl 3).toLong()); v(x) }; fun s(k: Int, x: String) = b(k, x.toByteArray()); fun b(k: Int, x: ByteArray) = apply { v((k shl 3 or 2).toLong()); v(x.size.toLong()); o.write(x) }; val a get() = o.toByteArray() }
    @Test fun noAddresses() {
        val s = Ends.clean("open https://www.shop.co.kr/a?q=1 failed for me@mail.com on secret-site.co.kr: java.io.IOException at com.namulabs.connet.PageView.go(PageView.kt:90) in libwebviewchromium.so android.os.Looper.loop")
        for (x in listOf("shop", "mail.com", "secret-site", "q=1")) assertFalse(s, x in s); for (x in listOf("java.io.IOException", "com.namulabs.connet.PageView.go(PageView.kt:90)", "libwebviewchromium.so", "android.os.Looper.loop")) assertTrue(s, x in s)
    }
    @Test fun nativeHead() {
        val f = { pc: Long, fn: String, file: String -> W().n(1, pc).n(2, 99).s(4, fn).n(5, 48).s(6, file).s(8, "abcd").a }
        val t = W().n(1, 7).s(2, "main").b(4, f(0x3ad68b0, "", "/data/app/x/base.apk!libwebviewchromium.so")).b(4, f(0x10, "pollOnce", "/system/lib64/libutils.so")).a
        val b = W().n(5, 7).n(6, 7).b(10, W().n(1, 11).s(2, "SIGSEGV").s(4, "SEGV_MAPERR").n(8, 1).n(9, 0x18).a).s(14, "bad https://a.example.com/x").b(15, W().s(1, "null pointer dereference").a).b(16, W().n(1, 7).b(2, t).a).a; val h = Tomb.head(b)
        for (x in listOf("SIGSEGV SEGV_MAPERR addr 0x18", "abort: bad (address)", "null pointer dereference", "#00 3ad68b0", "#01 10 libutils.so (pollOnce+48)")) assertTrue("$x\n$h", x in h); Tomb.head(b.copyOf(b.size / 2)); assertEquals(" ", Tomb.head(ByteArray(0)).trim('\n').ifEmpty { " " })
    }
    @Test fun notResponding() { val s = Ends.anr("Subject: Input dispatching timed out\n\n\"main\" prio=5 tid=1 Native\n  | group=\"main\"\n  | state=S x\n  at android.os.MessageQueue.nativePollOnce(Native method)\n\n\"other\" prio=5\n  at a.b"); assertTrue(s, "nativePollOnce" in s && "state=S" in s && "Subject" in s); assertFalse(s, "other" in s || "group=" in s) }
    @Test fun stepsStay() { val f = File.createTempFile("steps", "bin"); val a = Steps(f); for (i in 1..50) a.add("load $i"); val b = Steps(f); assertTrue(b.old, b.old.endsWith("-0.0s load 50") && "load 11 " in b.old && "load 10 " !in b.old); assertEquals("", Steps(f).old); f.deleteOnExit() }
}
