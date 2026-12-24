// 차단 엔진 (PC 판 src/Filter/Engine.cs 를 옮긴 것): Adblock Plus / uBlock Origin 문법의 필터를 납작한 배열로 엮어 요청 하나를 수십 마이크로초 안에 판단
//  - 규칙마다 객체를 만들지 않음 → 20만 개가 몇 MB, 저장본(filters.bin)은 그대로 읽어 바로 씀
package com.namulabs.connet.filter

import java.io.*
import java.nio.ByteBuffer
import java.nio.ByteOrder

object RType {
    const val DOC = 1; const val FRAME = 2; const val SCRIPT = 4; const val STYLE = 8; const val IMAGE = 16; const val MEDIA = 32; const val FONT = 64; const val XHR = 128
    const val OBJECT = 256; const val PING = 512; const val WS = 1024; const val OTHER = 2048; const val POPUP = 4096; const val NET = 0xFFE; const val ALL = 0x1FFF
}

/** 요청 하나 (되풀이해 씀). type 은 여러 비트일 수 있음: WebView 는 종류를 다 알려 주지 않아 모르면 가능한 것을 모두 켬 */
class Req {
    var url = ""; var b = ByteArray(2048); var n = 0; var hostS = 0; var hostE = 0
    val host = LongArray(24); val src = LongArray(24); var hostN = 0; var srcN = 0
    val tok = IntArray(256); var tokN = 0; var type = 0; var third = false; var strict3 = false; var hostName = ""; var srcHost = ""
    private var lastSrc: String? = null; private var srcSite = 0
    fun set(u: String, from: String, t: Int): Boolean {
        url = u; type = t; tokN = 0; hostN = 0; val x = Urls.hostSpan(u); if (x < 0) return false; hostS = (x shr 32).toInt(); hostE = x.toInt()
        n = minOf(u.length, 8192); if (b.size < n) b = ByteArray(n + 1024); if (hostE > n) return false
        var st = -1; var h = 0; val b = b
        for (i in 0..n) {
            var c = 0; if (i < n) { c = u[i].code; if (c in 65..90) c += 32 else if (c > 255) c = 63; b[i] = c.toByte() }
            if (i < n && (c in 97..122 || c in 48..57)) { if (st < 0) { st = i; h = -2128831035 }; h = (h xor c) * 16777619 }
            else if (st >= 0) { if (i - st >= 2 && tokN < tok.size) { var dup = false; for (j in 0 until tokN) if (tok[j] == h) { dup = true; break }; if (!dup) tok[tokN++] = h }; st = -1 }
        }
        hostName = u.substring(hostS, hostE).lowercase(); val site = Psl.siteStart(hostName); hostN = suffixes(hostName, site, host)
        if (lastSrc != from) { srcSite = Psl.siteStart(from); srcN = suffixes(from, srcSite, src); lastSrc = from }
        srcHost = from; third = from.isNotEmpty() && !(hostName.length - site == from.length - srcSite && hostName.regionMatches(site, from, srcSite, hostName.length - site)); strict3 = from.isNotEmpty() && hostName != from
        return true
    }
    companion object {
        /** 모든 상위 도메인 해시 + google.* 같은 개체 해시. 짧은 것부터 */
        fun suffixes(host: String, site: Int, to: LongArray): Int {
            var n = 0; if (Psl.isIp(host)) { to[0] = Hash.dom(host); return if (host.isNotEmpty()) 1 else 0 }; if (host.isEmpty()) return 0
            var h = Hash.SEED; var i = host.length - 1
            while (i >= -1 && n < to.size - 6) { if (i >= 0 && host[i] != '.') h = Hash.step(h, host[i].code) else { to[n++] = h; if (i >= 0) h = Hash.step(h, 46) }; i-- }
            val dot = host.indexOf('.', site)
            if (dot > 0) { var x = Hash.step(Hash.step(Hash.SEED, 42), 46); i = dot - 1; while (i >= -1 && n < to.size) { if (i >= 0 && host[i] != '.') x = Hash.step(x, host[i].code) else { to[n++] = x; if (i >= 0) x = Hash.step(x, 46) }; i-- } }
            return n
        }
        fun isTok(c: Int) = c in 97..122 || c in 48..57
    }
}

class Hit(@JvmField val block: Boolean, @JvmField val rule: Int, @JvmField val allow: Int, @JvmField val redirect: String?)
/** 꾸미기(숨기기) 결과: 이 호스트에만 해당하는 것 */
class HostCos { val hide = ArrayList<String>(); val proc = ArrayList<String>(); val style = ArrayList<String>(); val js = ArrayList<String>(); val except = HashSet<String>() }

class Engine {
    internal class Index {
        var mask = 0; var start = IntArray(2); var rule = IntArray(0); var tok = IntArray(0)
        var hMask = 0; var hKey = LongArray(1); var hRule = intArrayOf(-1); var hNext = IntArray(0); var loose = IntArray(0)
        var dMask = 0; var dKey = LongArray(1); var dHead = intArrayOf(-1); var dNext = IntArray(0); var dRule = IntArray(0)
    }
    internal var rFlag = IntArray(0); internal var rPat = IntArray(0); internal var rOpt = IntArray(0); internal var rSrc = IntArray(0); internal var pool = ByteArray(0)
    internal var o = IntArray(0); internal var d = LongArray(0); internal var s = arrayOf<String>()
    internal val ix = Array(8) { Index() }          // BLOCK … HIDE
    internal var selPool = ByteArray(0); internal var selOff = IntArray(1); internal var cDom = LongArray(0); internal var cSel = IntArray(0); internal var cKind = ByteArray(0)
    internal var gKey = LongArray(0); internal var gSel = IntArray(0); internal var gComplex = IntArray(0)
    private val rx = java.util.concurrent.ConcurrentHashMap<Int, Rx>(); var cosRules = 0; var lists = arrayOf<String>(); var key = ""
    val netRules get() = rFlag.size


    fun check(q: Req): Hit {
        var r = find(IMPORTANT, q); if (r >= 0) return Hit(true, r, -1, redirectFor(q, r))
        r = find(BLOCK, q); if (r < 0) return NONE
        val a = find(ALLOW, q); return if (a >= 0) Hit(false, r, a, null) else Hit(true, r, -1, redirectFor(q, r))
    }
    private fun redirectFor(q: Req, rule: Int): String? { optStr(rule)?.let { return it }; val r = find(REDIR, q); return if (r < 0 || find(REDIRX, q) >= 0) null else optStr(r) }
    private fun optStr(r: Int): String? { if (rFlag[r] and OPT == 0) return null; val i = o[rOpt[r] + 5]; return if (i < 0) null else s[i] }
    /** 숨기기를 끄는 예외: 1 = 전부, 2 = 공통, 4 = 사이트 전용, 8 = 페이지 전체 허용 */
    fun pageFlags(q: Req): Int { var f = 0; scan(ix[HIDE], q) { val i = o[rOpt[it] + 5]; if (i >= 0) f = f or (s[i][0] - '0') }; return f }
    fun params(q: Req): List<String>? {
        val l = ArrayList<String>(); scan(ix[PARAM], q) { l.add(optStr(it) ?: "") }; if (l.isEmpty()) return null
        val x = HashSet<String>(); scan(ix[PARAMX], q) { x.add(optStr(it) ?: "") }; if ("" in x) return null; l.removeAll(x); return l.ifEmpty { null }
    }
    private fun find(i: Int, q: Req) = scan(ix[i], q, null)
    private fun scan(x: Index, q: Req, each: ((Int) -> Unit)?): Int {
        var found = -1
        if (x.hNext.isNotEmpty()) for (i in 0 until q.hostN) {
            val k = q.host[i]; var p = LongSet.mix(k) and x.hMask
            while (x.hRule[p] >= 0) { if (x.hKey[p] == k) { var e = x.hRule[p]; while (e >= 0) { val r = x.hNext[e * 2]; if (opts(r, q)) { found = r; if (each == null) return r; each(r) }; e = x.hNext[e * 2 + 1] }; break }; p = (p + 1) and x.hMask }
        }
        if (x.rule.isNotEmpty()) for (i in 0 until q.tokN) {
            val t = q.tok[i]; val bk = t and x.mask; val e = x.start[bk + 1]
            for (j in x.start[bk] until e) if (x.tok[j] == t) { val r = x.rule[j]; if (opts(r, q) && pattern(r, q)) { found = r; if (each == null) return r; each(r) } }
        }
        if (x.dNext.isNotEmpty()) for (i in 0 until q.srcN + q.hostN) {
            val k = if (i < q.srcN) q.src[i] else q.host[i - q.srcN].inv(); var p = LongSet.mix(k) and x.dMask
            while (x.dHead[p] >= 0) { if (x.dKey[p] == k) { var e = x.dHead[p]; while (e >= 0) { val r = x.dRule[e]; if (opts(r, q) && pattern(r, q)) { found = r; if (each == null) return r; each(r) }; e = x.dNext[e] }; break }; p = (p + 1) and x.dMask }
        }
        for (r in x.loose) if (opts(r, q) && pattern(r, q)) { found = r; if (each == null) return r; each(r) }
        return found
    }
    private fun opts(r: Int, q: Req): Boolean {
        val f = rFlag[r]; if (f and q.type == 0) return false
        if (f and (F3 or F1) != 0) { val third = if (f and STRICT != 0) q.strict3 else q.third; if (if (f and F3 != 0) !third else third) return false }
        if (f and OPT == 0) return true
        val i = rOpt[r]; val a = o[i]; val ni = o[i + 1]; val nx = o[i + 2]; val ti = o[i + 3]; val tx = o[i + 4]
        if (nx > 0 && any(a + ni, nx, q.src, q.srcN)) return false
        if (ni > 0 && !any(a, ni, q.src, q.srcN)) return false
        if (tx > 0 && any(a + ni + nx + ti, tx, q.host, q.hostN)) return false
        return !(ti > 0 && !any(a + ni + nx, ti, q.host, q.hostN))
    }
    private fun any(off: Int, n: Int, set: LongArray, m: Int): Boolean {
        if (n > 16) { for (j in 0 until m) if (java.util.Arrays.binarySearch(d, off, off + n, set[j]) >= 0) return true; return false }
        for (i in off until off + n) { val k = d[i]; for (j in 0 until m) if (set[j] == k) return true }; return false
    }
    private fun pattern(r: Int, q: Req): Boolean {
        val f = rFlag[r]; if (f and EMPTY != 0) return true
        if (f and HOSTONLY != 0) { val k = d[rPat[r]]; for (i in 0 until q.hostN) if (q.host[i] == k) return true; return false }
        var p = rPat[r]; val n = (pool[p].toInt() and 255) or ((pool[p + 1].toInt() and 255) shl 8); p += 2
        if (f and RX != 0) return rxMatch(r, p, n, q, f and CASE != 0)
        var u = q.b; if (f and CASE != 0) { u = ByteArray(q.n) { val c = q.url[it].code; (if (c < 256) c else 63).toByte() } }
        val right = f and RIGHT != 0
        if (f and HOSTA != 0) { for (i in q.hostS until q.hostE) if ((i == q.hostS || u[i - 1] == DOT) && at(u, q.n, i, p, n, right)) return true; return false }
        if (f and LEFT != 0) return at(u, q.n, 0, p, n, right)
        if (f and WILD == 0 && !right) return search(u, q.n, p, n)
        var i = 0; while (i < q.n) { i = nextFirst(u, q.n, i, p); if (i < 0) return false; if (at(u, q.n, i, p, n, right)) return true; i++ }
        return false
    }
    private fun nextFirst(u: ByteArray, un: Int, from: Int, p: Int): Int { val c = pool[p]; var i = from; if (c == HAT) { while (i < un) { if (isSep(u[i])) return i; i++ }; return -1 }; while (i < un) { if (u[i] == c) return i; i++ }; return -1 }
    /** 무늬 [p0, p0+n) 가 u 의 i0 에서 시작해 맞는가 (* = 아무 글자, ^ = 구분 글자 또는 끝) */
    private fun at(u: ByteArray, un: Int, i0: Int, p0: Int, n: Int, right: Boolean): Boolean {
        val e = p0 + n; var p = p0; while (p < e && pool[p] != STAR) p++
        var i = lit(u, un, i0, p0, p - p0); if (i < 0) return false
        if (p >= e) return !right || i >= un
        while (true) {
            p++; val s = p; while (p < e && pool[p] != STAR) p++; val m = p - s
            if (p >= e) { if (m == 0) return true
                if (right) { for (j in i..un) if (lit(u, un, j, s, m) >= un) return true; return false }
                return from(u, un, i, s, m) >= 0 }
            if (m == 0) continue
            i = from(u, un, i, s, m); if (i < 0) return false
        }
    }
    private fun lit(u: ByteArray, un: Int, i0: Int, s0: Int, m: Int): Int {
        var i = i0; val e = s0 + m
        for (s in s0 until e) { val c = pool[s]
            if (c == HAT) { if (i >= un) return if (s == e - 1) un else -1; if (!isSep(u[i])) return -1; i++ }
            else { if (i >= un || u[i] != c) return -1; i++ } }
        return i
    }
    private fun from(u: ByteArray, un: Int, i0: Int, s: Int, m: Int): Int { for (i in i0..un) { val z = lit(u, un, i, s, m); if (z >= 0) return z }; return -1 }
    private fun search(u: ByteArray, un: Int, s: Int, m: Int): Boolean {
        val c = pool[s]; if (c == HAT) return from(u, un, 0, s, m) >= 0
        val last = un - m + if (pool[s + m - 1] == HAT) 1 else 0; for (i in 0..last) if (u[i] == c && lit(u, un, i, s, m) >= 0) return true; return false
    }
    /** 정규식 하나: 꼭 들어 있어야 하는 글자 조각이 없으면 돌리지 않고, Matcher 는 줄마다 되풀이해 씀 (폰에서는 만드는 값이 비쌈) */
    private class Rx(val p: java.util.regex.Pattern, val lit: ByteArray?) { @Volatile var slow = false; val m = object : ThreadLocal<java.util.regex.Matcher>() { override fun initialValue() = p.matcher("") } }
    private fun rxMatch(r: Int, p: Int, n: Int, q: Req, cs: Boolean): Boolean {
        val x = (if (rx.containsKey(r)) rx[r] else synchronized(this) { rx.getOrPut(r) { runCatching { val t = String(pool, p, n); Rx(java.util.regex.Pattern.compile(t, if (cs) 0 else java.util.regex.Pattern.CASE_INSENSITIVE), Compiler.rxLiteral(t)) }.getOrElse { Rx(java.util.regex.Pattern.compile("(?!)"), null).also { it.slow = true } } } })!!
        if (x.slow || (x.lit != null && !has(q.b, q.n, x.lit))) return false
        val t = System.nanoTime(); val m = runCatching { x.m.get()!!.reset(if (q.url.length > 2048) q.url.substring(0, 2048) else q.url).find() }.getOrDefault(false)
        if (System.nanoTime() - t > 60_000_000) x.slow = true        // 너무 느린 정규식은 이번 실행 동안 끔
        return m
    }
    private fun has(u: ByteArray, un: Int, l: ByteArray): Boolean { val c = l[0]; for (i in 0..un - l.size) if (u[i] == c) { var k = 1; while (k < l.size && u[i + k] == l[k]) k++; if (k == l.size) return true }; return false }

    // ── 꾸미기 묻기 ──
    private fun sel(i: Int) = String(selPool, selOff[i], selOff[i + 1] - selOff[i])
    fun forHost(host: String): HostCos {
        val h = HostCos(); val keys = LongArray(25); var n = Req.suffixes(host, Psl.siteStart(host), keys); if (n > 24) n = 24; keys[n++] = 0
        val add = LinkedHashMap<Int, Int>(); val exc = HashSet<Int>()
        for (i in 0 until n) { var p = lower(cDom, keys[i]); while (p < cDom.size && cDom[p] == keys[i]) { val k = cKind[p].toInt(); if (k and K_EXC != 0) exc.add(cSel[p]) else if (cSel[p] !in add) add[cSel[p]] = k; p++ } }
        var noJs = false; for (x in exc) { val t = sel(x); if (t.isEmpty()) noJs = true; h.except.add(t) }
        for ((k, v) in add) { if (k in exc) continue; val t = sel(k); when (v) { K_HIDE -> h.hide.add(t); K_PROC -> h.proc.add(t); K_STYLE -> h.style.add(t); K_JS -> if (!noJs) h.js.add(t) } }
        return h
    }
    fun generic(keys: Iterable<String>, except: Set<String>?, to: MutableList<String>) { for (k in keys) { val h = Hash.str(k); var p = lower(gKey, h); while (p < gKey.size && gKey[p] == h) { val t = sel(gSel[p]); if (except == null || t !in except) to.add(t); p++ } } }
    fun genericComplex(except: Set<String>?, to: MutableList<String>) { for (i in gComplex) { val t = sel(i); if (except == null || t !in except) to.add(t) } }
    fun ruleSource(rule: Int): Pair<String, Int> { val x = rSrc[rule]; return (lists.getOrNull(x ushr 24) ?: "") to (x and 0xFFFFFF) }

    // ── 저장본 ──
    fun save(f: File, k: String) {
        val tmp = File(f.path + ".tmp")
        DataOutputStream(BufferedOutputStream(FileOutputStream(tmp), 1 shl 16)).use { w ->
            fun i(a: IntArray) { w.writeInt(a.size); val b = ByteBuffer.allocate(minOf(a.size, 1 shl 14) * 4).order(ByteOrder.nativeOrder()); var p = 0; while (p < a.size) { val c = minOf(a.size - p, 1 shl 14); b.clear(); b.asIntBuffer().put(a, p, c); w.write(b.array(), 0, c * 4); p += c } }
            fun l(a: LongArray) { w.writeInt(a.size); val b = ByteBuffer.allocate(minOf(a.size, 1 shl 13) * 8).order(ByteOrder.nativeOrder()); var p = 0; while (p < a.size) { val c = minOf(a.size - p, 1 shl 13); b.clear(); b.asLongBuffer().put(a, p, c); w.write(b.array(), 0, c * 8); p += c } }
            fun y(a: ByteArray) { w.writeInt(a.size); w.write(a) }; fun t(a: Array<String>) { w.writeInt(a.size); for (x in a) y(x.toByteArray()) }
            w.writeInt(MAGIC); y(k.toByteArray()); w.writeInt(cosRules); t(lists); t(s); i(rFlag); i(rPat); i(rOpt); i(rSrc); i(o); l(d); y(pool)
            for (x in ix) { w.writeInt(x.mask); i(x.start); i(x.rule); i(x.tok); w.writeInt(x.hMask); l(x.hKey); i(x.hRule); i(x.hNext); i(x.loose); w.writeInt(x.dMask); l(x.dKey); i(x.dHead); i(x.dNext); i(x.dRule) }
            y(selPool); i(selOff); l(cDom); i(cSel); y(cKind); l(gKey); i(gSel); i(gComplex); w.writeInt(MAGIC)
        }
        if (!tmp.renameTo(f)) { f.delete(); tmp.renameTo(f) }
    }

    companion object {
        internal const val F3 = 1 shl 13; internal const val F1 = 1 shl 14; internal const val CASE = 1 shl 15; internal const val HOSTA = 1 shl 16; internal const val LEFT = 1 shl 17; internal const val RIGHT = 1 shl 18; internal const val RX = 1 shl 19
        internal const val OPT = 1 shl 20; internal const val HOSTONLY = 1 shl 21; internal const val WILD = 1 shl 22; internal const val STRICT = 1 shl 23; internal const val EMPTY = 1 shl 24
        internal const val BLOCK = 0; internal const val IMPORTANT = 1; internal const val ALLOW = 2; internal const val REDIR = 3; internal const val REDIRX = 4; internal const val PARAM = 5; internal const val PARAMX = 6; internal const val HIDE = 7
        internal const val K_HIDE = 0; internal const val K_PROC = 1; internal const val K_STYLE = 2; internal const val K_JS = 3; internal const val K_EXC = 8
        private const val DOT = '.'.code.toByte(); private const val STAR = '*'.code.toByte(); private const val HAT = '^'.code.toByte(); private const val MAGIC = 0x434E4631
        private val NONE = Hit(false, -1, -1, null)
        internal fun isSep(b: Byte): Boolean { val c = b.toInt(); return !(c in 97..122 || c in 48..57 || c in 65..90 || c == 95 || c == 45 || c == 46 || c == 37) }
        internal fun lower(a: LongArray, k: Long): Int { var lo = 0; var hi = a.size; while (lo < hi) { val m = (lo + hi) ushr 1; if (a[m] < k) lo = m + 1 else hi = m }; return lo }
        /** 저장본 읽기. 열쇠가 다르거나 깨졌으면 null (다시 엮음) */
        fun load(f: File, k: String?): Engine? = runCatching {
            if (!f.exists()) return null
            DataInputStream(BufferedInputStream(FileInputStream(f), 1 shl 16)).use { r ->
                fun lim(): Int { val n = r.readInt(); if (n < 0 || n > 60_000_000 || n > f.length()) throw IOException(); return n }
                fun y(): ByteArray { val b = ByteArray(lim()); r.readFully(b); return b }
                fun i(): IntArray { val a = IntArray(lim()); val b = ByteArray(minOf(a.size, 1 shl 14) * 4); val v = ByteBuffer.wrap(b).order(ByteOrder.nativeOrder()); var p = 0; while (p < a.size) { val c = minOf(a.size - p, 1 shl 14); r.readFully(b, 0, c * 4); v.clear(); v.asIntBuffer().get(a, p, c); p += c }; return a }
                fun l(): LongArray { val a = LongArray(lim()); val b = ByteArray(minOf(a.size, 1 shl 13) * 8); val v = ByteBuffer.wrap(b).order(ByteOrder.nativeOrder()); var p = 0; while (p < a.size) { val c = minOf(a.size - p, 1 shl 13); r.readFully(b, 0, c * 8); v.clear(); v.asLongBuffer().get(a, p, c); p += c }; return a }
                fun t() = Array(lim()) { String(y()) }
                if (r.readInt() != MAGIC) return null; val key = String(y()); if (k != null && key != k) return null
                val e = Engine(); e.key = key; e.cosRules = r.readInt(); e.lists = t(); e.s = t(); e.rFlag = i(); e.rPat = i(); e.rOpt = i(); e.rSrc = i(); e.o = i(); e.d = l(); e.pool = y()
                for (x in e.ix) { x.mask = r.readInt(); x.start = i(); x.rule = i(); x.tok = i(); x.hMask = r.readInt(); x.hKey = l(); x.hRule = i(); x.hNext = i(); x.loose = i(); x.dMask = r.readInt(); x.dKey = l(); x.dHead = i(); x.dNext = i(); x.dRule = i() }
                e.selPool = y(); e.selOff = i(); e.cDom = l(); e.cSel = i(); e.cKind = y(); e.gKey = l(); e.gSel = i(); e.gComplex = i()
                if (r.readInt() == MAGIC) e else null
            }
        }.getOrNull()
        fun compile(l: List<ListText>, mobile: Boolean = true) = Compiler(l, mobile).run()
    }
}
