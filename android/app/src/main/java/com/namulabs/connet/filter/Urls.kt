// 주소 다루기: 공용 접미사(PSL)로 사이트 이름 얻기 · 입력 해석 · 보기 좋은 주소 · 추적 매개변수 떼기 (PC 판 src/Filter/Url.cs 와 같은 규칙)
package com.namulabs.connet.filter

import java.net.IDN
import java.net.URLDecoder

object Hash {
    const val SEED = -3750763034362895579L          // FNV-1a 64
    private const val P = 1099511628211L
    fun step(h: Long, c: Int) = (h xor (c and 255).toLong()) * P
    /** 도메인 해시: 오른쪽부터 (한 번 훑으면 모든 상위 도메인 해시가 나옴) */
    fun dom(s: String): Long { var h = SEED; for (i in s.length - 1 downTo 0) h = step(h, s[i].code); return h }
    fun tok(b: ByteArray, s: Int, n: Int): Int { var h = -2128831035; for (i in s until s + n) h = (h xor (b[i].toInt() and 255)) * 16777619; return h }
    fun str(s: String): Long { var h = SEED; for (c in s) { h = step(h, c.code and 255); if (c.code > 255) h = step(h, c.code shr 8) }; return h }
}

/** long 집합 (상자에 담지 않음) */
class LongSet(cap: Int = 16) {
    private var k = LongArray(size(cap)); private var zero = false; var n = 0; private set
    private fun size(c: Int): Int { var m = 16; while (m < c * 2) m = m shl 1; return m }
    fun add(v: Long): Boolean { if (v == 0L) { val r = !zero; zero = true; return r }; if (n * 2 >= k.size) { val o = k; k = LongArray(o.size * 2); n = 0; for (x in o) if (x != 0L) put(x) }; return put(v) }
    private fun put(v: Long): Boolean { val m = k.size - 1; var p = mix(v) and m; while (k[p] != 0L) { if (k[p] == v) return false; p = (p + 1) and m }; k[p] = v; n++; return true }
    operator fun contains(v: Long): Boolean { if (v == 0L) return zero; val m = k.size - 1; var p = mix(v) and m; while (k[p] != 0L) { if (k[p] == v) return true; p = (p + 1) and m }; return false }
    companion object { fun mix(k: Long): Int { val x = k xor (k ushr 32); return ((x * 0x9E3779B1L).toInt()) xor (x ushr 15).toInt() } }
}

object Psl {
    /** 목록을 주는 곳 (앱은 assets, 시험은 파일). publicsuffix.org, MPL 2.0 */
    @Volatile var source: () -> Sequence<String> = { sequenceOf("com", "net", "org", "kr", "co.kr") }
    private class Data(val rules: LongSet, val wild: LongSet, val exc: LongSet, val tlds: Set<String>)
    private val d: Data by lazy {
        val a = LongSet(12000); val w = LongSet(); val x = LongSet(); val t = HashSet<String>()
        for (l in source()) { val s = l.trim(); if (s.isEmpty() || s.startsWith("//")) continue
            when { s[0] == '!' -> x.add(h(s.substring(1))); s.startsWith("*.") -> w.add(h(s.substring(2))); else -> a.add(h(s)) }
            t.add(s.substringAfterLast('.').lowercase()) }
        Data(a, w, x, t)
    }
    private fun h(s: String) = Hash.dom((if (s.any { it.code > 127 }) runCatching { IDN.toASCII(s, IDN.ALLOW_UNASSIGNED) }.getOrDefault(s) else s).lowercase())
    fun isTld(t: String) = t.length > 1 && (t.lowercase() in d.tlds || t.startsWith("xn--", true))
    /** 등록할 수 있는 도메인의 시작 위치 (news.a.co.kr → "a.co.kr"). IP · 한 단어 · 접미사뿐이면 0 */
    fun siteStart(host: String): Int {
        if (host.isEmpty() || host[0] == '[' || isIp(host)) return 0
        val d = d; var h = Hash.SEED; var site = -1; var sfx = true; var parentWild = false; var first = true
        for (i in host.length - 1 downTo -1) {
            if (i >= 0 && host[i] != '.') { h = Hash.step(h, host[i].code); continue }
            val at = i + 1; if (h in d.exc) return at
            if (first || h in d.rules || parentWild) { sfx = true; site = -1 } else { if (sfx) site = at; sfx = false }
            first = false; parentWild = h in d.wild; if (i >= 0) h = Hash.step(h, '.'.code)
        }
        return if (site < 0) 0 else site
    }
    fun site(host: String): String { val p = siteStart(host); return if (p <= 0) host else host.substring(p) }
    fun isIp(h: String): Boolean { if (h.isEmpty()) return false; if (h[0] == '[') return true; var d = 0; for (c in h) if (c == '.') d++ else if (c < '0' || c > '9') return false; return d == 3 }
}

object Urls {
    /** 호스트의 시작 · 끝을 long 하나로 (없으면 -1) */
    fun hostSpan(u: String): Long {
        val p = u.indexOf("://"); if (p <= 0 || p > 24) return -1
        var s = p + 3; var e = u.length
        for (i in s until u.length) { val c = u[i]; if (c == '/' || c == '?' || c == '#' || c == '\\') { e = i; break } }
        val at = u.lastIndexOf('@', e - 1); if (at >= s) s = at + 1
        if (s < e && u[s] == '[') { val b = u.indexOf(']', s); if (b in 1 until e) e = b + 1; return if (e > s) pack(s, e) else -1 }
        for (i in e - 1 downTo s) if (u[i] == ':') { e = i; break }
        while (e > s && u[e - 1] == '.') e--
        return if (e > s) pack(s, e) else -1
    }
    private fun pack(s: Int, e: Int) = (s.toLong() shl 32) or e.toLong()
    fun host(url: String?): String { if (url == null) return ""; val x = hostSpan(url); return if (x < 0) "" else url.substring((x shr 32).toInt(), x.toInt()).lowercase() }
    fun site(url: String?) = Psl.site(host(url))
    fun origin(url: String): String {
        val p = url.indexOf("://"); if (p <= 0) return ""
        val e = url.indexOfAny(charArrayOf('/', '?', '#', '\\'), p + 3); var o = if (e < 0) url else url.substring(0, e)
        val at = o.lastIndexOf('@'); if (at > p) o = o.substring(0, p + 3) + o.substring(at + 1); return o.lowercase()
    }
    fun isWeb(u: String?) = u != null && (u.startsWith("http://", true) || u.startsWith("https://", true))
    fun isLocal(host: String): Boolean {
        if (host.isEmpty()) return false
        if (host == "localhost" || host.endsWith(".localhost") || host.endsWith(".local") || host.endsWith(".test") || host == "[::1]") return true
        if (!Psl.isIp(host)) return !host.contains('.')
        if (host[0] == '[') return host.startsWith("[fe80") || host.startsWith("[fd") || host.startsWith("[fc")
        val p = host.split('.').map { it.toIntOrNull() ?: 999 }; val a = p[0]; val b = p[1]
        return a == 127 || a == 10 || (a == 192 && b == 168) || (a == 172 && b in 16..31) || (a == 169 && b == 254)
    }

    /** 입력이 주소면 완전한 주소를, 검색어면 null */
    fun fromInput(raw: String): String? {
        val s = raw.trim(); if (s.isEmpty()) return null; val l = s.lowercase()
        if (l.startsWith("view-source:http") || l == "about:blank") return s
        if (l.startsWith("javascript:") || l.startsWith("data:") || l.startsWith("file:") || l.startsWith("content:") || l.startsWith("intent:")) return null
        val sc = s.indexOf("://")
        if (sc > 0 && s.take(sc).all { it.isLetterOrDigit() || it in "+-." }) return if (!l.startsWith("http://") && !l.startsWith("https://")) null else if (hostSpan(s) < 0) null else s.replace(" ", "%20")
        if (s.any { it == ' ' || it == '\t' || it == '"' || it == '\n' }) return null
        val end = s.indexOfAny(charArrayOf('/', '?', '#')); val hp = if (end < 0) s else s.substring(0, end)
        if ('@' in hp) return null
        var host = hp; var port = -1; val co = hp.lastIndexOf(':')
        if (co > 0 && !hp.endsWith("]")) { port = hp.substring(co + 1).toIntOrNull() ?: return null; if (port !in 1..65535) return null; host = hp.substring(0, co) }
        if (host.isEmpty()) return null; val lh = host.lowercase()
        if (lh == "localhost" || lh.endsWith(".localhost") || Psl.isIp(lh)) { if (Psl.isIp(lh) && lh[0] != '[' && lh.split('.').any { it.length > 3 || (it.toIntOrNull() ?: 999) > 255 }) return null; return "http://$s" }
        if (port > 0 && '.' !in host) return if (host.all { it.isLetterOrDigit() || it == '-' }) "http://$s" else null
        if (host.indexOf('.') <= 0 || (host.endsWith(".") && host.count { it == '.' } == 1)) return null
        if (".." in host || !host.all { it.isLetterOrDigit() || it in "-._" }) return null
        val tld = host.trimEnd('.').substringAfterLast('.')
        if (tld.all { it.isDigit() } || (!Psl.isTld(tld) && end < 0 && port < 0)) return null
        return "https://$s"
    }

    /** 표시용: https:// 와 끝 / 를 감추고 한글 도메인 · 경로를 읽기 쉽게 (섞인 글자 도메인은 퓨니코드 그대로) */
    fun pretty(url: String?, full: Boolean = false): String {
        if (url.isNullOrEmpty()) return ""; var s: String = url; val x = hostSpan(url)
        if (x >= 0) { val a = (x shr 32).toInt(); val b = x.toInt(); s = url.substring(0, a) + safeIdn(url.substring(a, b)) + runCatching { unescape(url.substring(b)) }.getOrDefault(url.substring(b)) }
        if (!full && s.startsWith("https://", true)) s = s.substring(8)
        if (!full && s.endsWith("/") && s.indexOf('/') == s.length - 1) s = s.dropLast(1)
        return s
    }
    private fun unescape(t: String): String {
        if ('%' !in t) return t
        val u = URLDecoder.decode(t.replace("+", "%2B"), "UTF-8"); if (u.any { it.isSurrogate() || it == '\uFFFD' }) return t
        val sb = StringBuilder(u.length)
        for (c in u) { val o = c.code; if (c <= ' ' || c in "%\"<>" || o in 0x7F..0xA0 || o in 0x2000..0x206F || o == 0x3000 || o == 0xFEFF || c.isISOControl() || c.isWhitespace()) for (b in c.toString().toByteArray()) sb.append('%').append("%02X".format(b)) else sb.append(c) }
        return sb.toString()
    }
    fun safeIdn(host: String): String {
        if (!host.contains("xn--", true)) return host
        return runCatching { val u = IDN.toUnicode(host.lowercase(), IDN.ALLOW_UNASSIGNED)
            for (lab in u.split('.')) if (!lab.all { it.code < 128 } && !lab.all { it in '\uAC00'..'\uD7A3' || it in '0'..'9' || it == '-' } && !lab.all { it in '\u3040'..'\u30FF' || it in '\u4E00'..'\u9FFF' || it in '0'..'9' || it == '-' }) return host
            u }.getOrDefault(host)
    }

    private val TRACK = ("fbclid gclid gclsrc dclid gbraid wbraid msclkid yclid ysclid twclid ttclid igshid igsh mc_cid mc_eid mkt_tok _hsenc _hsmi __hssc __hstc __hsfp hsctatracking vero_id vero_conv oly_enc_id oly_anon_id wickedid rb_clickid s_cid _openstat ml_subscriber ml_subscriber_hash " +
        "srsltid li_fat_id epik _branch_match_id _branch_referrer ga_source ga_medium ga_campaign ga_content ga_term n_media n_query n_rank n_ad_group n_ad n_keyword_id n_keyword n_campaign_type napm unicorn_click_id guce_referrer guce_referrer_sig sc_cid irclickid mibextid cvid_tracking kakao_from_ad").split(' ').toHashSet()
    /** utm_ · fbclid 같은 꼬리표를 뗀 주소. 바뀐 것이 없으면 같은 문자열 */
    fun clean(url: String, also: ((String) -> Boolean)? = null): String {
        val q = url.indexOf('?'); if (q < 0) return url
        val h = url.indexOf('#', q); val frag = if (h < 0) "" else url.substring(h); val qs = if (h < 0) url.substring(q + 1) else url.substring(q + 1, h)
        val parts = qs.split('&'); val keep = parts.filterNot { kv -> val k = kv.substringBefore('='); k.isNotEmpty() && (k.lowercase() in TRACK || k.startsWith("utm_", true) || (also != null && also(k))) }
        return if (keep.size == parts.size) url else url.substring(0, q) + (if (keep.isNotEmpty()) "?" + keep.joinToString("&") else "") + frag
    }
}
