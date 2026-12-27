// 암호화 DNS (PC 판 src/Net/Dns.cs 와 같은 규칙). 서버가 대답하지 않으면 실패로 끝남: 보통 DNS 로 바꾸지 않음
package com.namulabs.connet.net

import java.io.ByteArrayOutputStream
import java.io.IOException
import java.io.InputStream
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.Socket
import java.net.URI
import java.util.concurrent.ConcurrentHashMap
import java.util.concurrent.ConcurrentLinkedDeque
import java.util.concurrent.Executors
import java.util.concurrent.TimeUnit
import javax.net.ssl.HttpsURLConnection
import javax.net.ssl.SSLSocket
import javax.net.ssl.SSLSocketFactory

class DnsServer(val id: String, val name: String, val host: String, val path: String, val ips: List<String>, val ads: Boolean = false, val dot: Boolean = false)
class DnsAnswer(val ips: List<InetAddress>, val ttl: Long, val blocked: Boolean)

class Doh(val at: DnsServer) {
    private class Line(val s: SSLSocket) { var used = System.nanoTime(); fun end() = runCatching { s.close() } }
    private val mem = ConcurrentHashMap<String, Pair<DnsAnswer, Long>>(); private val idle = ConcurrentLinkedDeque<Line>(); @Volatile private var good = 0
    fun find(host0: String): DnsAnswer { val h = host0.trimEnd('.').lowercase(); mem[h]?.let { if (it.second > System.nanoTime()) return it.first }; if (mem.size > 3000) mem.clear()
        val six = pool.submit<DnsAnswer> { ask(h, 28) }; val a = ask(h, 1); val b = runCatching { six.get(1500, TimeUnit.MILLISECONDS) }.getOrNull(); val r = DnsAnswer(a.ips + (b?.ips ?: emptyList()), minOf(a.ttl, b?.ttl ?: a.ttl), a.blocked || a.ips.isEmpty() && b?.blocked == true); mem[h] = r to System.nanoTime() + 1_000_000_000L * (if (r.ips.isEmpty()) 15 else r.ttl.coerceIn(20, 3600)); return r }
    private fun ask(h: String, type: Int): DnsAnswer { val q = query(h, type); var last: Exception? = null; var i = 0
        while (i < 4) { var l: Line? = null; var old = false; try { while (true) { val x = idle.pollFirst() ?: break; if (System.nanoTime() - x.used < 25_000_000_000L && !x.s.isClosed) { l = x; old = true; break }; x.end() }; val c = l ?: dial(i).also { l = it }; val (b, keep) = talk(c, q); c.used = System.nanoTime(); if (keep) idle.addFirst(c) else c.end(); return parse(b, type) } catch (e: Exception) { l?.end(); last = e; if (e is javax.net.ssl.SSLHandshakeException) break; if (!old) { good++; i++ } } }
        throw IOException("dns", last) }
    private fun dial(k: Int): Line { val ips = at.ips.map { InetAddress.getByName(it) }.ifEmpty { if (at.host.isEmpty()) throw IOException("no server"); Doh(KNOWN[0]).find(at.host).ips }; if (ips.isEmpty()) throw IOException("no server"); val s = Socket(); s.connect(InetSocketAddress(ips[Math.floorMod(good + k, ips.size)], if (at.dot) 853 else 443), 4000); s.soTimeout = 5000; s.tcpNoDelay = true
        val t = (SSLSocketFactory.getDefault() as SSLSocketFactory).createSocket(s, at.host, if (at.dot) 853 else 443, true) as SSLSocket; try { t.startHandshake(); if (!HttpsURLConnection.getDefaultHostnameVerifier().verify(at.host, t.session)) throw javax.net.ssl.SSLHandshakeException("name"); return Line(t) } catch (e: Exception) { runCatching { t.close() }; throw e } }
    private fun talk(l: Line, q: ByteArray): Pair<ByteArray, Boolean> { val i = l.s.inputStream; val o = l.s.outputStream
        if (at.dot) { o.write(byteArrayOf((q.size shr 8).toByte(), q.size.toByte()) + q); o.flush(); val h = full(i, 2); return full(i, (h[0].toInt() and 255) shl 8 or (h[1].toInt() and 255)) to true }
        o.write(("POST ${at.path} HTTP/1.1\r\nHost: ${at.host}\r\nAccept: application/dns-message\r\nContent-Type: application/dns-message\r\nContent-Length: ${q.size}\r\n\r\n").toByteArray() + q); o.flush(); val st = line(i); if (!st.contains(" 200")) throw IOException("answer"); var len = -1; var chunk = false; var keep = true
        while (true) { val x = line(i); if (x.isEmpty()) break; val v = x.substringAfter(':').trim(); when (x.substringBefore(':').lowercase()) { "content-length" -> len = v.toIntOrNull() ?: -1; "transfer-encoding" -> chunk = v.contains("chunked", true); "connection" -> keep = !v.equals("close", true) } }
        if (len in 0..60000) return full(i, len) to keep; if (!chunk) throw IOException("length"); val b = ByteArrayOutputStream(); while (true) { val n = line(i).substringBefore(';').trim().toInt(16); if (n < 0 || b.size() + n > 60000) throw IOException("long"); if (n > 0) b.write(full(i, n)); line(i); if (n == 0) return b.toByteArray() to keep } }
    companion object {
        val pool = Executors.newCachedThreadPool { r -> Thread(null, r, "cn-net", 192 * 1024).apply { isDaemon = true } }
        val KNOWN = listOf(DnsServer("cloudflare", "Cloudflare", "cloudflare-dns.com", "/dns-query", listOf("1.1.1.1", "1.0.0.1")), DnsServer("google", "Google", "dns.google", "/dns-query", listOf("8.8.8.8", "8.8.4.4")), DnsServer("quad9", "Quad9", "dns.quad9.net", "", listOf("9.9.9.9", "149.112.112.112"), dot = true), DnsServer("adguard", "AdGuard", "dns.adguard-dns.com", "/dns-query", listOf("94.140.14.14", "94.140.15.15"), true), DnsServer("controld", "Control D", "freedns.controld.com", "/p2", listOf("76.76.2.2", "76.76.10.2"), true), DnsServer("cloudflare-family", "Cloudflare 가족", "family.cloudflare-dns.com", "/dns-query", listOf("1.1.1.3", "1.0.0.3")))
        fun own(s: String): DnsServer? { val u = runCatching { URI(s.trim()) }.getOrNull() ?: return null; val h = u.host ?: return null; if (u.scheme != "https" && u.scheme != "tls" || u.userInfo != null) return null; return DnsServer("own", h, h, (u.rawPath.orEmpty() + (u.rawQuery?.let { "?$it" } ?: "")).let { if (it.length > 1) it else "/dns-query" }, if (h.all { it.isDigit() || it == '.' }) listOf(h) else emptyList(), dot = u.scheme == "tls") }
        private fun full(i: InputStream, n: Int): ByteArray { val b = ByteArray(n); var p = 0; while (p < n) { val k = i.read(b, p, n - p); if (k < 0) throw IOException("closed"); p += k }; return b }
        private fun line(i: InputStream): String { val b = StringBuilder(); while (true) { val c = i.read(); if (c < 0) throw IOException("closed"); if (c == 10) return b.toString().trimEnd('\r'); b.append(c.toChar()); if (b.length > 8000) throw IOException("long") } }
        fun query(host: String, type: Int): ByteArray { val o = ByteArrayOutputStream(); o.write(byteArrayOf(0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0)); for (x in host.split('.')) { val b = x.toByteArray(Charsets.US_ASCII); if (b.isEmpty() || b.size > 63) throw IOException("name"); o.write(b.size); o.write(b) }; if (o.size() > 266) throw IOException("name"); o.write(byteArrayOf(0, 0, type.toByte(), 0, 1)); return o.toByteArray() }
        fun parse(b: ByteArray, type: Int): DnsAnswer { fun u(p: Int) = if (p < b.size) b[p].toInt() and 255 else throw IOException("bad")
            fun skip(p0: Int): Int { var p = p0; while (true) { val l = u(p); if (l == 0) return p + 1; if (l and 0xC0 == 0xC0) return p + 2; if (l > 63) throw IOException("bad"); p += l + 1 } }
            if (b.size < 12 || u(2) and 0x80 == 0) throw IOException("bad"); var p = 12; repeat(u(4) shl 8 or u(5)) { p = skip(p) + 4 }; val l = ArrayList<InetAddress>(); var ttl = 3600L; var no = false
            for (i in 0 until (u(6) shl 8 or u(7))) { if (p >= b.size) break; p = skip(p); if (p + 10 > b.size) break; val t = u(p) shl 8 or u(p + 1); val n = u(p + 8) shl 8 or u(p + 9); val tl = u(p + 4).toLong() shl 24 or (u(p + 5).toLong() shl 16) or (u(p + 6).toLong() shl 8) or u(p + 7).toLong(); p += 10; if (p + n > b.size) break; if (t == type && n == (if (type == 1) 4 else 16)) { val x = b.copyOfRange(p, p + n); ttl = minOf(ttl, tl); if (x.all { it.toInt() == 0 }) no = true else l.add(InetAddress.getByAddress(x)) }; p += n }
            return DnsAnswer(l, ttl, no) }
    }
}
