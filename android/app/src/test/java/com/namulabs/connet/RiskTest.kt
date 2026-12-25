package com.namulabs.connet

import android.net.http.SslError
import com.namulabs.connet.filter.Psl
import org.junit.Assert.*
import org.junit.BeforeClass
import org.junit.Test
import java.io.File
import java.security.cert.CertificateFactory
import java.security.cert.X509Certificate

/** 보안 위험을 허용한 주소: PC 판과 같은 시험 자료(tests/risks.tsv)와 같은 규칙 */
class RiskTest {
    companion object { @BeforeClass @JvmStatic fun up() { Psl.source = { File("../../src/Scripts/psl.txt").readLines().asSequence() } } }
    private val a = "A".repeat(64); private val b = "B".repeat(64)
    @Test fun table() {
        fun p(s: String) = when (s) { "A" -> a; "B" -> b; else -> "" }
        var n = 0
        for (l in File("../../tests/risks.tsv").readLines()) { if (l.isEmpty() || l[0] == '#') continue; val c = l.split('\t'); n++; if (c[0] == "key") assertEquals(l, if (c[2] == "-") "" else c[2], Risks.keyOf(c[1])) else assertEquals(l, c[5], Risks.judge(if (c[2] == "-") null else Risk("", p(c[1]), c[2], 0), p(c[3]), c[4])) }; assertTrue(n > 20); assertEquals("https://nas.example:443", Risks.keyOf("https://user:pw" + "@nas.example/"))
    }
    @Test fun store() {
        var saved: List<Risk> = emptyList(); val r = Risks { saved = it }; assertTrue(r.allow(Risk("https://nas.example:5001", a, "invalid", 1))); r.allow(Risk("https://nas.example:5002", a, "invalid", 2)); r.allow(Risk("http://old.example:80", "", "http", 3)); r.allow(Risk("https://x.nas.example:443", b, "name", 4)); assertEquals(4, saved.size)
        for (x in listOf(Risk("https://n.example:443", a, "revoked", 1), Risk("https://n.example:443", "", "invalid", 1), Risk("https://n.example:443", a, "http", 1), Risk("https://n.example/a:443", a, "invalid", 1), Risk("", a, "invalid", 1))) assertFalse(r.allow(x))
        val z = Risks(); z.load(Risks.pack(saved)); assertEquals(r.all, z.all); assertNull(z.get("https://nas.example:5003")); assertNull(z.get("http://nas.example:5001")); z.load("""{"l":[{"a":"https://q.example:443","p":"zz","k":"invalid"},{"a":"https://q.example:443","p":"$a","k":"revoked"},5]}"""); assertEquals(4, z.all.size)
        r.allow(Risk("https://nas.example:5001", b, "invalid", 5)); assertEquals(b, r.get("https://nas.example:5001")!!.print); assertEquals(4, r.all.size); val g = r.drop(listOf("https://nas.example:5002")); assertEquals(3, saved.size); r.restore(g); assertEquals(4, saved.size)
        assertEquals(3, r.clearSite("nas.example").size); assertTrue(saved.single().http); r.clear(); assertTrue(saved.isEmpty()); for (i in 0 until 520) r.allow(Risk("https://h$i.example:443", a, "name", i.toLong())); assertEquals(500, r.all.size); assertNull(r.get("https://h0.example:443"))
    }
    @Test fun certificate() {
        fun x(s: String) = CertificateFactory.getInstance("X.509").generateCertificate(java.util.Base64.getDecoder().decode(s).inputStream()) as X509Certificate
        val c = x(ONE); val at = 1780000000000L
        fun k(h: String, e: Int = SslError.SSL_UNTRUSTED, now: Long = at, d: X509Certificate = c) = Risks.kindOf(e, d, h, now)
        assertEquals("AEC305AA3A57C2DF68FF9BC581DBFD1184D1A9771EE9A57474D8EA49B781EB76", Risks.printOf(c)); assertEquals("invalid", k("nas.example")); assertEquals("invalid", k("NAS.example.")); assertEquals("invalid", k("a.home.example")); assertEquals("invalid name", k("b.a.home.example")); assertEquals("invalid name", k("home.example")); assertEquals("invalid", k("192.168.0.9")); assertEquals("invalid name", k("192.168.0.10")); assertEquals("invalid", k("[fe80::1]"))
        assertEquals("expired invalid", k("nas.example", now = 1800000000000L)); assertEquals("early invalid", k("nas.example", now = 1700000000000L)); assertEquals("invalid name", k("nas.example", d = x(TWO))); assertEquals("expired", k("nas.example", SslError.SSL_EXPIRED, 1800000000000L)); assertEquals("name", k("b.example", SslError.SSL_IDMISMATCH)); assertEquals("other", k("nas.example", SslError.SSL_INVALID)); assertTrue(Risks.never("other") && Risks.never("name revoked") && !Risks.never("invalid name"))
    }
}
private const val ONE = "MIIBwjCCAWmgAwIBAgIUT5RKrSLO1dilExH89ulopBrSMx4wCgYIKoZIzj0EAwIwFjEUMBIGA1UEAwwLbmFzLmV4YW1wbGUwHhcNMjYwMTAxMDAwMDAwWhcNMjcwMTAxMDAwMDAwWjAWMRQwEgYDVQQDDAtuYXMuZXhhbXBsZTBZMBMGByqGSM49AgEGCCqGSM49AwEHA0IABLyGaXPYoolscFx83KSF5NZG1Gy1p4CaCNBpocLEKSY5SToLkWLB4EOTSZoGg4D+O87Zvt7Lx+bGC9Y1quejHsajgZQwgZEwHQYDVR0OBBYEFOM9zCENpVxvZ4wmtgBZ76VHNwFwMB8GA1UdIwQYMBaAFOM9zCENpVxvZ4wmtgBZ76VHNwFwMA8GA1UdEwEB/wQFMAMBAf8wPgYDVR0RBDcwNYILbmFzLmV4YW1wbGWCDiouaG9tZS5leGFtcGxlhwTAqAAJhxD+gAAAAAAAAAAAAAAAAAABMAoGCCqGSM49BAMCA0cAMEQCIFo/TgY/6F1JboB/tLxfsgvWOKMi0v0sVoMHgpWaD3+JAiB++X0QT6vgJV/Q5quX3YFIffWX7/1E3FtFjYFMbkfIfg=="
private const val TWO = "MIIBgTCCASegAwIBAgIURvFggH1NDSUfNY7JQiJB6hD7tXowCgYIKoZIzj0EAwIwFjEUMBIGA1UEAwwLbmFzLmV4YW1wbGUwHhcNMjYwMTAxMDAwMDAwWhcNMjcwMTAxMDAwMDAwWjAWMRQwEgYDVQQDDAtuYXMuZXhhbXBsZTBZMBMGByqGSM49AgEGCCqGSM49AwEHA0IABBhs2oXsJQTXMThZgqYVwIaC/k+4Y2kRYw2+oxpORHGK1lrrXqDuT1+qlPaL3ZP4y9VA32d5ldc4uBwVSno+FaKjUzBRMB0GA1UdDgQWBBRw5ek9rNkViGxWVYF47kO9KJBbiDAfBgNVHSMEGDAWgBRw5ek9rNkViGxWVYF47kO9KJBbiDAPBgNVHRMBAf8EBTADAQH/MAoGCCqGSM49BAMCA0gAMEUCIB7Bd/C9HvdxI0WsS8O4NSRL7SxpaFe81W2cSDf8/obcAiEAutUlzEzhE+On5NHw0L64eyNYpWMiGda4351n95zCaak="
