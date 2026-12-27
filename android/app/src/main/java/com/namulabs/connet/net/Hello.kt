// 접속의 첫 조각에서 사이트 이름을 찾고 나누어 보내는 방법들 (PC 판 src/Net/Hello.cs 와 같음). 내용은 건드리지 않음
package com.namulabs.connet.net

import android.os.ParcelFileDescriptor
import android.system.Os
import android.system.OsConstants
import java.net.Inet6Address
import java.net.Socket

object Hello {
    class Found(val name: String, val at: Int, val n: Int, val need: Int); private val NONE = Found("", 0, 0, 0)
    private fun u(b: ByteArray, p: Int) = b[p].toInt() and 255; private fun u16(b: ByteArray, p: Int) = u(b, p) shl 8 or u(b, p + 1)
    /** TLS 첫 인사에서 이름. n=0 없음, need = 더 받아야 아는 바이트 수 */
    fun find(b: ByteArray, len: Int): Found {
        if (len < 5) return Found("", 0, 0, 5 - len); if (u(b, 0) != 22 || u(b, 1) != 3) return NONE; val rl = u16(b, 3); if (len >= 9 && u(b, 5) == 1 && (u(b, 6) shl 16 or u16(b, 7)) > 65536) return NONE; if (len < 5 + rl) return Found("", 0, 0, 5 + rl - len)
        var p = 43; val end = 5 + rl; if (rl < 1 || u(b, 5) != 1 || p + 1 > end) return NONE; p += 1 + u(b, p); if (p + 2 > end) return NONE; p += 2 + u16(b, p); if (p + 1 > end) return NONE; p += 1 + u(b, p); p += 2
        while (p + 4 <= end) { val t = u16(b, p); val l = u16(b, p + 2); p += 4; if (p + l > end) break; if (t == 0 && l > 5 && u(b, p + 2) == 0) { val k = u16(b, p + 3); if (k > 0 && 5 + k <= l) return Found(String(b, p + 5, k, Charsets.US_ASCII), p + 5, k, 0) }; p += l }; return NONE
    }
    fun middle(name: String): Int { var e = name.lastIndexOf('.'); if (e <= 0) return maxOf(1, name.length / 2); var s = name.lastIndexOf('.', e - 1) + 1; if (e - s < 4 && s > 1) { e = s - 1; s = if (e > 0) name.lastIndexOf('.', e - 1) + 1 else 0 }; return maxOf(1, s + (e - s + 1) / 2) }
    fun records(b: ByteArray, at: Int): ByteArray { if (b.size < 6 || u(b, 0) != 22 || at <= 5) return b; val l = u16(b, 3); if (at >= 5 + l || 5 + l > b.size) return b; val a = at - 5; val z = 5 + l - at; return b.copyOf(3) + byteArrayOf((a shr 8).toByte(), a.toByte()) + b.copyOfRange(5, at) + b.copyOf(3) + byteArrayOf((z shr 8).toByte(), z.toByte()) + b.copyOfRange(at, b.size) }
}

class Way(val id: String, val ko: String, val en: String, private val rec: Boolean = false, private val ttl: Boolean = false, private val oob: Boolean = false, private val many: Boolean = false, private val gap: Long = 0) {
    fun pieces(b0: ByteArray): List<ByteArray> {
        val f = Hello.find(b0, b0.size); if (f.n == 0) return listOf(b0); var b = b0; val cut = f.at + Hello.middle(f.name); val cuts = ArrayList<Int>()
        if (rec) { b = Hello.records(b, cut); if (gap == 0L && !ttl) return listOf(b); cuts.add(cut + 2) } else if (many) { cuts.add(1); for (i in f.at until f.at + f.n step 3) cuts.add(i); cuts.add(f.at + f.n) } else cuts.add(cut)
        val l = ArrayList<ByteArray>(); var p = 0; for (x in cuts + b.size) if (x > p && x <= b.size) { l.add(b.copyOfRange(p, x)); p = x }; return l
    }
    fun send(s: Socket, b: ByteArray) { s.tcpNoDelay = true; val o = s.getOutputStream(); val l = pieces(b)
        l.forEachIndexed { i, x ->
            if (i == 0 && ttl && l.size > 1) { hops(s, 1); try { o.write(x); o.flush(); Thread.sleep(1) } finally { hops(s, 64) } } else if (i == 0 && oob && l.size > 1) { o.write(x); s.sendUrgentData('a'.code) } else { o.write(x); o.flush() }; if (gap > 0 && i < l.size - 1) Thread.sleep(gap) }
    }
    private fun hops(s: Socket, n: Int) { ParcelFileDescriptor.fromSocket(s).use { if (s.inetAddress is Inet6Address) Os.setsockoptInt(it.fileDescriptor, OsConstants.IPPROTO_IPV6, OsConstants.IPV6_UNICAST_HOPS, n) else Os.setsockoptInt(it.fileDescriptor, OsConstants.IPPROTO_IP, 2, n) } }
    companion object { val ALL = listOf(Way("split", "이름 나누기", "Split the name"), Way("record", "기록 나누기", "Split the record", rec = true), Way("record-split", "기록과 조각", "Record and pieces", rec = true, gap = 1), Way("many", "잘게 나누기", "Many small pieces", many = true, gap = 2), Way("disorder", "순서 바꾸기", "Wrong order", ttl = true), Way("record-disorder", "기록과 순서", "Record and wrong order", rec = true, ttl = true), Way("oob", "긴급 바이트", "Urgent byte", oob = true)); fun of(id: String) = ALL.find { it.id == id } }
}
