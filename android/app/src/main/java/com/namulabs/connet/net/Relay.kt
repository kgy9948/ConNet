// 앱 안의 작은 중계: 127.0.0.1 의 빈 자리에서 우리 WebView 의 연결을 받아, 이름은 암호화 DNS 로 찾고 고른 사이트는 첫 조각을 나누어 보냄.
// 휴대폰의 다른 앱 · VPN · DNS 설정은 건드리지 않음. 내 기기와 집 안의 주소로는 이어 주지 않음 (그런 곳은 엔진이 바로 감)
package com.namulabs.connet.net

import java.io.IOException
import java.net.InetAddress
import java.net.InetSocketAddress
import java.net.ServerSocket
import java.net.Socket
import java.util.concurrent.ConcurrentHashMap

class Relay {
    private val srv = ServerSocket(0, 200, InetAddress.getByName("127.0.0.1")); val port = srv.localPort; @Volatile private var off = false; val on get() = !off; private val open: MutableSet<Socket> = ConcurrentHashMap.newKeySet()
    @Volatile var names: Doh? = null; @Volatile var bypass: (String) -> String? = { null }; val book = ConcurrentHashMap<String, String>(); @Volatile var changed: () -> Unit = {}; @Volatile var served = 0; @Volatile var helped = 0; /** 시험용 */ @Volatile var fake: ((String, Int) -> InetSocketAddress?)? = null
    private val whys = ConcurrentHashMap<String, Pair<String, Long>>(); fun why(h: String) = whys[h]?.takeIf { System.nanoTime() - it.second < 30_000_000_000L }?.first; private fun say(h: String, w: String) { if (whys.size > 300) whys.clear(); whys[h] = w to System.nanoTime() }
    init { Doh.pool.execute { while (!off) { val c = try { srv.accept() } catch (e: IOException) { if (off) break else continue }; Doh.pool.execute { serve(c) } } } }
    fun stop() { off = true; runCatching { srv.close() }; open.forEach { runCatching { it.close() } }; open.clear() }
    private fun need(c: Socket, b: ByteArray, at: Int, n: Int) { var p = 0; val i = c.getInputStream(); while (p < n) { val k = i.read(b, at + p, n - p); if (k < 0) throw IOException("closed"); p += k } }
    private fun reply(c: Socket, code: Int) { c.getOutputStream().apply { write(byteArrayOf(5, code.toByte(), 0, 1, 0, 0, 0, 0, 0, 0)); flush() } }
    private fun serve(c: Socket) { var s: Socket? = null; var host = ""; open.add(c)
        try { c.tcpNoDelay = true; c.soTimeout = 10_000; served++; val b = ByteArray(600); need(c, b, 0, 2); if (b[0].toInt() != 5) return; need(c, b, 2, b[1].toInt() and 255); c.getOutputStream().apply { write(byteArrayOf(5, 0)); flush() }; need(c, b, 0, 5); if (b[1].toInt() != 1) { reply(c, 7); return }
            var ip: InetAddress? = null; val e: Int; when (b[3].toInt()) { 3 -> { val l = b[4].toInt() and 255; need(c, b, 5, l + 2); host = String(b, 5, l, Charsets.US_ASCII).lowercase(); e = 5 + l }; 1, 4 -> { val l = if (b[3].toInt() == 1) 4 else 16; need(c, b, 5, l + 1); ip = InetAddress.getByAddress(b.copyOfRange(4, 4 + l)); host = ip.hostAddress.orEmpty(); e = 4 + l }; else -> { reply(c, 8); return } }; val port = (b[e].toInt() and 255) shl 8 or (b[e + 1].toInt() and 255)
            val to = try { where(host, ip, port) } catch (x: Exception) { say(host, "dns"); null }; if (to == null) { reply(c, 4); return }; val s1 = try { dial(to) } catch (x: Exception) { say(host, "connect"); reply(c, 5); return }; s = s1; open.add(s1); reply(c, 0); c.soTimeout = 0
            val how = if (port != 80) bypass(host) else null; if (how != null) { val r = help(c, s1, to, host, how); if (r !== s1) { open.remove(s1); runCatching { s1.close() }; s = r; if (r == null) { say(host, "cut"); c.setSoLinger(true, 0); return }; open.add(r) } }
            val t = s!!; t.soTimeout = 0; val up = Doh.pool.submit { pump(c, t) }; pump(t, c); runCatching { up.get() }
        } catch (x: Exception) { if (x.message?.contains("reset", true) == true && host.isNotEmpty()) say(host, "cut") } finally { open.remove(c); runCatching { c.close() }; s?.let { open.remove(it); runCatching { it.close() } } } }
    private fun mine(a: InetAddress) = a.isLoopbackAddress || a.isAnyLocalAddress || a.isLinkLocalAddress
    private fun where(h: String, ip: InetAddress?, port: Int): List<InetSocketAddress>? { fake?.invoke(h, port)?.let { return listOf(it) }; if (ip != null) return if (mine(ip)) null else listOf(InetSocketAddress(ip, port)); val d = names; val l = if (d == null) try { InetAddress.getAllByName(h).toList() } catch (e: java.net.UnknownHostException) { emptyList() } else { val r = d.find(h); if (r.ips.isEmpty()) { say(h, if (r.blocked) "blocked" else "none"); return null }; r.ips }; val o = l.filterNot(::mine).sortedBy { if (it is java.net.Inet4Address) 0 else 1 }; if (o.isEmpty()) { say(h, "none"); return null }; return o.map { InetSocketAddress(it, port) } }
    private fun dial(to: List<InetSocketAddress>): Socket { var last: Exception? = null; for ((i, a) in to.take(4).withIndex()) { val s = Socket(); try { s.connect(a, if (i == 0 && to.size > 1) 4000 else 8000); s.tcpNoDelay = true; return s } catch (e: Exception) { last = e; runCatching { s.close() } } }; throw last ?: IOException("connect") }
    private fun help(c: Socket, s: Socket, to: List<InetSocketAddress>, host: String, how: String): Socket? { val b = ByteArray(70_000); var n = 0; c.soTimeout = 60_000; val i = c.getInputStream(); var f: Hello.Found; do { val k = i.read(b, n, b.size - n); if (k < 0) throw IOException("closed"); n += k; f = Hello.find(b, n) } while (f.need > 0 && n < b.size); c.soTimeout = 0; val first = b.copyOf(n); if (f.n == 0) { s.getOutputStream().write(first); return s }
        val known = book[host]; val l = if (how != "auto") listOf(Way.of(how)) else (if (known == "-") listOf<Way?>(null) else listOfNotNull(known?.let { Way.of(it) })) + Way.ALL.filter { it.id != known } + (if (known != "-") listOf<Way?>(null) else emptyList())
        for ((k, w) in l.withIndex()) { var x: Socket? = null; try { x = if (k == 0) s else dial(to); if (w == null) x.getOutputStream().write(first) else w.send(x, first); x.soTimeout = if (k == l.size - 1) 15_000 else 4000; val a = ByteArray(16384); val m = x.getInputStream().read(a); if (m <= 0) throw IOException("closed"); if (how == "auto") { val id = w?.id ?: "-"; if (book.size > 1000) book.clear(); if (book.put(host, id) != id) changed() }; if (w != null) helped++; c.getOutputStream().apply { write(a, 0, m); flush() }; return x } catch (e: Exception) { if (x !== s) runCatching { x?.close() }; if (off || c.isClosed) return null } }
        if (how == "auto" && book.remove(host) != null) changed(); return null }
    private fun pump(a: Socket, z: Socket) { try { val b = ByteArray(16384); val i = a.getInputStream(); val o = z.getOutputStream(); while (true) { val k = i.read(b); if (k < 0) break; o.write(b, 0, k); o.flush() }; runCatching { z.shutdownOutput() } } catch (e: Exception) { runCatching { z.setSoLinger(true, 0) }; runCatching { z.close() }; runCatching { a.close() } } }
}
