// 필터 목록 읽기 → 납작한 배열 (PC 판 src/Filter/Compile.cs 와 같은 문법). 폰에서 메모리를 아끼려고 규칙마다 객체를 남기지 않고 바로 배열에 씀
package com.namulabs.connet.filter

import java.io.ByteArrayOutputStream
import java.net.IDN

class ListText(val id: String, val trusted: Boolean = false, val text: () -> String) { constructor(id: String, t: String, trusted: Boolean = false) : this(id, trusted, { t }) }

internal class Ints(c: Int = 1024) { var a = IntArray(c); var n = 0; fun add(v: Int) { if (n == a.size) a = a.copyOf(n * 2); a[n++] = v }; fun arr(): IntArray = a.copyOf(n) }
internal class Longs(c: Int = 1024) { var a = LongArray(c); var n = 0; fun add(v: Long) { if (n == a.size) a = a.copyOf(n * 2); a[n++] = v }; fun arr(): LongArray = a.copyOf(n) }

internal class Compiler(private val ls: List<ListText>, private val mobile: Boolean) {
    private val e = Engine()
    // 규칙 표 (index 별 소속 · 고른 낱말은 나중에)
    private val flag = Ints(1 shl 16); private val pat = Ints(1 shl 16); private val opt = Ints(1 shl 16); private val src = Ints(1 shl 16); private val own = Ints(1 shl 16); private val tokAt = Ints(1 shl 16); private val toks = Ints(1 shl 17)
    private val pool = ByteArrayOutputStream(1 shl 20); private val o = Ints(); private val dom = Longs(1 shl 14); private val strs = ArrayList<String>(); private val sidx = HashMap<String, Int>()
    private val bad = HashSet<Long>()
    private val sels = HashMap<String, Int>(1 shl 16); private val selList = ArrayList<String>(1 shl 16); private val cDom = Longs(1 shl 15); private val cSel = Ints(1 shl 15); private val cKind = Ints(1 shl 15); private val generic = LinkedHashSet<Int>(); private val gExc = HashSet<String>()

    fun run(): Engine {
        for (l in ls) lines(l.text()) { line, _ -> if (line.indexOf("badfilter") > 0) norm(line).let { (k, b) -> if (b) bad.add(k) } }
        e.lists = Array(ls.size) { ls[it].id }
        for ((li, l) in ls.withIndex()) lines(l.text()) { line, no ->
            val c = cosAt(line)
            if (c != null) cosmetic(line.substring(0, c.first), c.second, line.substring(c.first + c.second.length).trim(), l.trusted)
            else { val s0 = (li shl 24) or (no and 0xFFFFFF); net(line, s0) }
        }
        build(); cosBuild(); return e
    }

    // ── 줄 나누기 (!#if 조건 처리) ──
    private inline fun lines(text: String, f: (String, Int) -> Unit) {
        val stack = ArrayDeque<Boolean>(); var on = true; var i = 0; val n = text.length; var no = 0
        while (i < n) {
            var x = text.indexOf('\n', i); if (x < 0) x = n; var a = i; var b = x; i = x + 1; no++
            while (a < b && text[a] <= ' ') a++; while (b > a && text[b - 1] <= ' ') b--
            if (a >= b) continue
            if (text[a] == '!') { if (b - a > 4 && text[a + 1] == '#') { val d = text.substring(a, b)
                if (d.startsWith("!#if ")) { stack.addLast(on); on = on && cond(d.substring(5), mobile) } else if (d.startsWith("!#else")) { if (stack.isNotEmpty()) on = stack.last() && !on } else if (d.startsWith("!#endif")) { if (stack.isNotEmpty()) on = stack.removeLast() } }
                continue }
            if (!on || (text[a] == '[' && text[b - 1] == ']' && text.substring(a, b).contains("Adblock", true))) continue
            if (text[a] == '#' && (a + 1 >= b || text[a + 1] == ' ' || text[a + 1] == '-' || text[a + 1] == '!')) continue
            f(text.substring(a, b), no)
        }
    }

    // ── 네트워크 규칙 ──
    private fun net(line: String, source: Int) {
        var s = line; var exc = false
        if (bad.isNotEmpty()) { if (line.indexOf('$') > 0) { val (k, b) = norm(line); if (b || k in bad) return } else if (Hash.str(line) in bad) return }
        if (s.startsWith("@@")) { exc = true; s = s.substring(2) }
        var ix = if (exc) Engine.ALLOW else Engine.BLOCK; var fl = 0; var types = 0; var not = 0; var imp = false; var redirect: String? = null; var hide = 0; var str: String? = null
        var inc: Longs? = null; var ex: Longs? = null; var to: Longs? = null; var tox: Longs? = null
        fun doms(v: String?, neg: Boolean, target: Boolean): Boolean {
            if (v.isNullOrEmpty()) return false; var any = false; var hadInc = false; var gotInc = false
            for (d0 in v.split('|')) { var d = d0.trim().lowercase(); val n = d.startsWith("~"); if (n) d = d.substring(1); if (d.isEmpty()) continue; if (!n) hadInc = true; if (d[0] == '/') continue
                val out = n != neg; if (!n) gotInc = true
                val l = if (target) (if (out) tox ?: Longs(4).also { tox = it } else to ?: Longs(4).also { to = it }) else (if (out) ex ?: Longs(4).also { ex = it } else inc ?: Longs(4).also { inc = it }); l.add(domKey(d)); any = true }
            return any && !(hadInc && !gotInc)
        }
        var d = optAt(line); if (d >= 0 && exc) d -= 2
        if (d >= 0) {
            val opts = s.substring(d + 1); s = s.substring(0, d)
            for (o0 in splitOpts(opts)) {
                var k = o0; val neg = k.startsWith("~"); if (neg) k = k.substring(1); val eq = k.indexOf('='); val v = if (eq < 0) null else k.substring(eq + 1); if (eq >= 0) k = k.substring(0, eq); k = k.lowercase()
                val ty = TYPES[k]; if (ty != null) { if (neg) not = not or ty else types = types or ty; continue }
                when (k) {
                    "third-party", "3p" -> fl = fl or if (neg) Engine.F1 else Engine.F3
                    "first-party", "1p" -> fl = fl or if (neg) Engine.F3 else Engine.F1
                    "strict3p" -> fl = fl or Engine.F3 or Engine.STRICT; "strict1p" -> fl = fl or Engine.F1 or Engine.STRICT
                    "important" -> imp = true; "match-case" -> fl = fl or Engine.CASE; "all" -> types = types or RType.ALL
                    "domain", "from" -> if (!doms(v, false, false)) return
                    "to" -> if (!doms(v, false, true)) return
                    "denyallow" -> if (!doms(v, true, true)) return
                    "redirect" -> redirect = cut(v); "redirect-rule" -> { redirect = cut(v); ix = if (exc) Engine.REDIRX else Engine.REDIR }
                    "rewrite" -> redirect = abpRes(v ?: ""); "empty" -> redirect = "nooptext"; "mp4" -> { redirect = "noopmp4-1s"; types = types or 32 }
                    "removeparam", "queryprune" -> { if (neg || v?.startsWith("~") == true) return; ix = if (exc) Engine.PARAMX else Engine.PARAM; str = v ?: ""; if (types == 0) types = RType.DOC or RType.FRAME or RType.XHR }
                    "elemhide", "ehide" -> hide = hide or 1; "generichide", "ghide" -> hide = hide or 2; "specifichide", "shide" -> hide = hide or 4
                    "cname", "reason" -> {}
                    else -> if (k.trim('_').isNotEmpty()) return            // 모르는 옵션이 있는 규칙은 쓰지 않음 (잘못 막지 않게)
                }
            }
        }
        if (hide != 0) { if (!exc) return; ix = Engine.HIDE; str = hide.toString(); types = RType.DOC or RType.FRAME }
        else if (exc && types and 1 != 0 && ix == Engine.ALLOW) { ix = Engine.HIDE; str = "8"; types = RType.DOC or RType.FRAME; if (!s.startsWith("||") && inc == null) return }
        else if (imp && !exc && ix == Engine.BLOCK) ix = Engine.IMPORTANT
        if (redirect != null) str = redirect
        types = if (types == 0) RType.NET and not.inv() else types and not.inv(); if (types == 0) return
        fl = fl or types
        fun put(p: ByteArray?, hostKey: Long, t: IntArray?) {
            if (inc != null || ex != null || to != null || tox != null || str != null) {
                fl = fl or Engine.OPT; opt.add(o.n); val at = dom.n
                for (l in arrayOf(inc, ex, to, tox)) if (l != null) { java.util.Arrays.sort(l.a, 0, l.n); for (i in 0 until l.n) dom.add(l.a[i]) }
                val si = str?.let { x -> sidx.getOrPut(x) { strs.add(x); strs.size - 1 } } ?: -1
                o.add(at); o.add(inc?.n ?: 0); o.add(ex?.n ?: 0); o.add(to?.n ?: 0); o.add(tox?.n ?: 0); o.add(si)
            } else opt.add(0)
            if (p == null) { pat.add(dom.n); dom.add(hostKey) } else { pat.add(pool.size()); pool.write(p.size and 255); pool.write(p.size shr 8); pool.write(p, 0, p.size) }
            flag.add(fl); src.add(source); own.add(ix); tokAt.add(toks.n); if (t != null) for (x in t) toks.add(x)
        }
        if (s.length > 2 && s[0] == '/' && s[s.length - 1] == '/') { fl = fl or Engine.RX; val x = s.substring(1, s.length - 1); val b = x.toByteArray(); if (b.size <= 2000) put(b, 0, rxToks(x)); return }
        if (fl and Engine.CASE == 0) s = s.lowercase()
        if (d < 0 && !exc) { val h = plainHost(s); if (h != null) { fl = fl or Engine.HOSTONLY or 1; put(null, Hash.dom(h), null); return } }
        if (s.startsWith("||")) { fl = fl or Engine.HOSTA; s = s.substring(2) } else if (s.startsWith("|")) { fl = fl or Engine.LEFT; s = s.substring(1) }
        if (s.endsWith("|")) { fl = fl or Engine.RIGHT; s = s.dropLast(1) }
        while (s.startsWith("*") && fl and Engine.HOSTA == 0) { s = s.substring(1); fl = fl and Engine.LEFT.inv() }
        while (s.endsWith("*")) { s = s.dropLast(1); fl = fl and Engine.RIGHT.inv() }
        if (s.isEmpty() || s == "^") {
            if (fl and (Engine.HOSTA or Engine.LEFT) != 0 && s == "^") return
            fl = (fl or Engine.EMPTY) and (Engine.HOSTA or Engine.LEFT or Engine.RIGHT).inv(); if (inc == null && to == null && ix != Engine.PARAM && (ix != Engine.ALLOW || types == RType.NET)) return
            put(ByteArray(0), 0, null); return
        }
        if (fl and Engine.HOSTA != 0 && fl and (Engine.RIGHT or Engine.CASE) == 0 && s.endsWith("^") && isHost(s, s.length - 1)) { fl = (fl and Engine.HOSTA.inv()) or Engine.HOSTONLY; put(null, Hash.dom(idn(s.dropLast(1))), null); return }
        if (s.any { it.code > 127 }) { if (fl and Engine.HOSTA != 0) { val sl = s.indexOfAny(charArrayOf('/', '^', '*')); val h = if (sl < 0) s else s.substring(0, sl); s = idn(h) + if (sl < 0) "" else s.substring(sl) }
            val sb = StringBuilder(); for (b in s.toByteArray()) if (b >= 0) sb.append(b.toInt().toChar()) else sb.append('%').append("%02x".format(b)); s = sb.toString() }
        if ('*' in s) { while ("**" in s) s = s.replace("**", "*"); fl = fl or Engine.WILD }
        val p = ByteArray(s.length) { s[it].code.toByte() }; if (p.size > 4000 || (p.size < 3 && inc == null && to == null)) return
        put(p, 0, patToks(p, fl and (Engine.HOSTA or Engine.LEFT) != 0, fl and Engine.RIGHT != 0))
    }

    // ── 배열 · 색인 만들기 ──
    private fun build() {
        e.rFlag = flag.arr(); e.rPat = pat.arr(); e.rOpt = opt.arr(); e.rSrc = src.arr(); e.o = o.arr(); e.d = dom.arr(); e.pool = pool.toByteArray(); e.s = strs.toTypedArray()
        val pop = HashMap<Int, Int>(); for (i in 0 until toks.n) pop.merge(toks.a[i], 1, Int::plus)
        val by = Array(8) { Ints(64) }; for (i in 0 until own.n) by[own.a[i]].add(i)
        for (k in 0 until 8) index(e.ix[k], by[k], pop)
    }
    private fun index(x: Engine.Index, rules: Ints, pop: Map<Int, Int>) {
        val host = Ints(); val tk = Ints(); val tr = Ints(); val loose = Ints(16); val dk = Longs(16); val dr = Ints(16)
        for (j in 0 until rules.n) {
            val i = rules.a[j]; if (e.rFlag[i] and Engine.HOSTONLY != 0) { host.add(i); continue }
            val a = tokAt.a[i]; val b = if (i + 1 < tokAt.n) tokAt.a[i + 1] else toks.n; var best = 0; var bs = Int.MAX_VALUE
            for (t in a until b) { val v = toks.a[t]; val sc = (pop[v] ?: 0) + if (v in COMMON) 1_000_000 else 0; if (sc < bs) { bs = sc; best = v } }
            val op = e.rFlag[i] and Engine.OPT != 0; val q = e.rOpt[i]; val at = if (op) e.o[q] else 0; val ni = if (op) e.o[q + 1] else 0; val ti = if (op) e.o[q + 3] else 0; val off = if (op) at + ni + e.o[q + 2] else 0
            if (b > a && (bs < 1_000_000 || (ni == 0 && ti == 0))) { tk.add(best); tr.add(i) }
            else if (ni > 0) for (z in at until at + ni) { dk.add(e.d[z]); dr.add(i) }
            else if (ti > 0) for (z in off until off + ti) { dk.add(e.d[z].inv()); dr.add(i) }
            else loose.add(i)
        }
        x.loose = loose.arr()
        if (tk.n > 0) { var m = 1; while (m < tk.n) m = m shl 1; x.mask = m - 1; x.start = IntArray(m + 1); x.rule = IntArray(tk.n); x.tok = IntArray(tk.n)
            for (i in 0 until tk.n) x.start[(tk.a[i] and x.mask) + 1]++; for (i in 0 until m) x.start[i + 1] += x.start[i]
            val at = x.start.copyOf(); for (i in 0 until tk.n) { val p = at[tk.a[i] and x.mask]++; x.rule[p] = tr.a[i]; x.tok[p] = tk.a[i] } }
        if (host.n > 0) { var m = 1; while (m < host.n * 2) m = m shl 1; x.hMask = m - 1; x.hKey = LongArray(m); x.hRule = IntArray(m) { -1 }; x.hNext = IntArray(host.n * 2)
            for (i in 0 until host.n) { val k = e.d[e.rPat[host.a[i]]]; var p = LongSet.mix(k) and x.hMask; while (x.hRule[p] >= 0 && x.hKey[p] != k) p = (p + 1) and x.hMask; x.hNext[i * 2] = host.a[i]; x.hNext[i * 2 + 1] = x.hRule[p]; x.hKey[p] = k; x.hRule[p] = i } }
        if (dk.n > 0) { var m = 1; while (m < dk.n * 2) m = m shl 1; x.dMask = m - 1; x.dKey = LongArray(m); x.dHead = IntArray(m) { -1 }; x.dNext = IntArray(dk.n); x.dRule = IntArray(dk.n)
            for (i in 0 until dk.n) { val k = dk.a[i]; var p = LongSet.mix(k) and x.dMask; while (x.dHead[p] >= 0 && x.dKey[p] != k) p = (p + 1) and x.dMask; x.dRule[i] = dr.a[i]; x.dNext[i] = x.dHead[p]; x.dKey[p] = k; x.dHead[p] = i } }
    }

    // ── 꾸미기 규칙 ──
    private fun id(t: String) = sels.getOrPut(t) { selList.add(t); selList.size - 1 }
    private fun cos(d: Long, s: Int, k: Int) { cDom.add(d); cSel.add(s); cKind.add(k) }
    private fun cosmetic(doms: String, mark: String, body: String, trusted: Boolean) {
        if (body.isEmpty() || body[0] == '^') return; val exc = '@' in mark; var kind = Engine.K_HIDE; var sel = body
        if (body.startsWith("+js(") && body.endsWith(")")) { kind = Engine.K_JS; sel = body.substring(4, body.length - 1).trim(); if (!exc && (sel.isEmpty() || !Scriptlets.supported(sel, trusted))) return }
        else if ('%' in mark) { sel = adgJs(body) ?: return; kind = Engine.K_JS; if (!Scriptlets.supported(sel, trusted)) return }
        else if ('$' in mark) { val b = body.lastIndexOf('{'); if (b <= 0 || !body.endsWith("}")) return; val css = body.substring(b + 1, body.length - 1).trim(); if (css.contains("url(", true) || '\\' in css) return
            kind = Engine.K_STYLE; sel = body.substring(0, b).trim() + "\t" + css; if (procedural(sel)) { kind = Engine.K_PROC; sel = body.substring(0, b).trim() + ":style(" + css + ")" } }
        else if (procedural(body)) { val st = body.lastIndexOf(":style(")
            if (st > 0 && body.endsWith(")") && !procedural(body.substring(0, st))) { val css = body.substring(st + 7, body.length - 1); if (css.contains("url(", true) || '\\' in css) return; kind = Engine.K_STYLE; sel = body.substring(0, st) + "\t" + css }
            else { kind = Engine.K_PROC; if (st >= 0 && body.contains("url(", true)) return } }
        if (kind == Engine.K_HIDE && ('{' in sel || '}' in sel || "/*" in sel)) return          // CSS 를 빠져나가는 선택자 막기
        val inc = ArrayList<String>(); val ex = ArrayList<String>(); var skipped = false
        if (doms.isNotEmpty()) for (d0 in doms.split(',')) { val d = d0.trim().lowercase(); if (d.isEmpty() || d == "*") continue; if (d[0] == '[' || d[0] == '/') { skipped = true; continue }; if (d[0] == '~') ex.add(d.substring(1)) else inc.add(d) }
        if (inc.isEmpty()) { if (skipped) return
            if (exc) { if (ex.isEmpty()) gExc.add(sel); return }
            val i = id(sel); if (kind == Engine.K_HIDE) generic.add(i) else cos(0, i, kind); for (d in ex) cos(domKey(d), i, kind or Engine.K_EXC); return }
        val i = id(sel); for (d in inc) cos(domKey(d), i, if (exc) kind or Engine.K_EXC else kind); for (d in ex) cos(domKey(d), i, kind or Engine.K_EXC)
    }
    private fun cosBuild() {
        val gk = ArrayList<Pair<Long, Int>>(generic.size); val gc = Ints(256)
        for (s in generic) { val t = selList[s]; if (t in gExc) continue; val k = simpleKey(t); if (k != null) gk.add(Hash.str(k) to s) else gc.add(s) }
        gk.sortBy { it.first }; e.gKey = LongArray(gk.size) { gk[it].first }; e.gSel = IntArray(gk.size) { gk[it].second }; e.gComplex = gc.arr()
        val or = arrayOfNulls<Int>(cDom.n); for (i in or.indices) or[i] = i; java.util.Arrays.sort(or) { a, b -> cDom.a[a!!].compareTo(cDom.a[b!!]) }
        e.cDom = LongArray(or.size) { cDom.a[or[it]!!] }; e.cSel = IntArray(or.size) { cSel.a[or[it]!!] }; e.cKind = ByteArray(or.size) { cKind.a[or[it]!!].toByte() }
        val ms = ByteArrayOutputStream(1 shl 20); val off = IntArray(selList.size + 1); for (i in selList.indices) { val b = selList[i].toByteArray(); ms.write(b, 0, b.size); off[i + 1] = ms.size() }
        e.selPool = ms.toByteArray(); e.selOff = off; e.cosRules = generic.size + cDom.n
    }

    companion object {
        val TYPES = mapOf("script" to 4, "image" to 16, "stylesheet" to 8, "css" to 8, "object" to 256, "object-subrequest" to 256, "xmlhttprequest" to 128, "xhr" to 128, "subdocument" to 2, "frame" to 2, "document" to 1, "doc" to 1, "popup" to 4096, "popunder" to 4096, "websocket" to 1024, "ping" to 512, "beacon" to 512, "media" to 32, "font" to 64, "other" to 2048)
        private val COMMON = "http https www com net org js css png jpg gif html php api static assets cdn images img js2 co kr io".split(' ').map { Hash.tok(it.toByteArray(), 0, it.length) }.toHashSet()
        private val OPTS = TYPES.keys + "third-party 3p first-party 1p strict1p strict3p domain from to denyallow important match-case badfilter redirect redirect-rule rewrite removeparam queryprune csp permissions elemhide ehide generichide ghide specifichide shide genericblock all empty mp4 inline-script inline-font webrtc method header cname replace urltransform uritransform urlskip ipaddress reason app network extension jsonprune cookie stealth content urlblock jsinject noop sitekey".split(' ')
        fun cond(s0: String, mobile: Boolean): Boolean {
            val s = s0.trim(); var p = 0
            fun sp() { while (p < s.length && s[p] == ' ') p++ }
            fun eat(t: String): Boolean { sp(); if (!s.startsWith(t, p)) return false; p += t.length; return true }
            fun or(): Boolean {
                fun un(): Boolean { sp(); if (p < s.length && s[p] == '!') { p++; return !un() }; if (p < s.length && s[p] == '(') { p++; val v = or(); eat(")"); return v }
                    val a = p; while (p < s.length && (s[p].isLetterOrDigit() || s[p] == '_')) p++; if (p == a) { p = s.length; return false }
                    return when (s.substring(a, p)) { "ext_ublock", "env_chromium", "true", "cap_user_stylesheet" -> true; "env_mobile" -> mobile; else -> false } }
                fun and(): Boolean { var v = un(); while (eat("&&")) { val w = un(); v = v && w }; return v }
                var v = and(); while (eat("||")) { val w = and(); v = v || w }; return v
            }
            return or()
        }
        private fun norm(line: String): Pair<Long, Boolean> { val d = optAt(line); if (d < 0) return Hash.str(line) to false; val o = line.substring(d + 1).split(',').toMutableList(); val b = o.remove("badfilter"); o.sort(); return Hash.str(line.substring(0, d) + if (o.isNotEmpty()) "$" + o.joinToString(",") else "") to b }
        private fun looksOpt(s: String, i0: Int): Boolean { var i = i0; if (i < s.length && s[i] == '~') i++; var e = i; while (e < s.length && s[e] != ',' && s[e] != '=') e++; return s.substring(i, e) in OPTS }
        fun optAt(s: String): Int {
            val st = if (s.startsWith("@@")) 2 else 0
            if (s.length > st + 1 && s[st] == '/') { val d2 = s.lastIndexOf("/$"); if (d2 > st) return d2 + 1; if (s.lastIndexOf('/') == s.length - 1) return -1 }
            val d = s.lastIndexOf('$'); if (d < 0 || d == s.length - 1) return -1
            var i = s.indexOf('$'); while (i in 0 until d) { val c = s[i + 1]; if ((c.isLetterOrDigit() || c == '~') && looksOpt(s, i + 1)) return i; i = s.indexOf('$', i + 1) }
            val c = s[d + 1]; return if (c.isLetterOrDigit() || c == '~' || c == '_') d else -1
        }
        private fun splitOpts(s: String): List<String> {
            val l = ArrayList<String>(); var st = 0; var rx = false; var i = 0
            while (i < s.length) { val c = s[i]
                if (c == '\\') { i += 2; continue }
                if (c == '/' && (rx || (i > 0 && s[i - 1] in "=|~"))) { if (!rx) { if (s.indexOf('/', i + 1) >= 0) rx = true } else rx = false; i++; continue }
                if (c == ',' && !rx) { if (i > st) l.add(s.substring(st, i).trim()); st = i + 1 }; i++ }
            if (st < s.length) l.add(s.substring(st).trim()); return l
        }
        private val FILES = setOf("js", "css", "png", "gif", "jpg", "php", "html", "htm", "asp", "aspx", "cgi", "swf", "json", "xml", "txt")
        private fun plainHost(s: String): String? {
            val sp = s.indexOfAny(charArrayOf(' ', '\t'))
            if (sp > 0) { if (s.substring(0, sp) !in setOf("0.0.0.0", "127.0.0.1", "::", "::1")) return null; val h = s.substring(sp).substringBefore('#').trim(); return if ('.' in h && isHost(h, h.length)) h else null }
            if (s.indexOf('.') <= 0 || s.last() == '.' || !isHost(s, s.length)) return null
            val t = s.substringAfterLast('.'); return if (t.length > 1 && t.all { it in 'a'..'z' } && t !in FILES) s else null
        }
        private fun isHost(s: String, n: Int): Boolean { if (n == 0 || s[0] == '.') return false; for (i in 0 until n) { val c = s[i]; if (!(c in 'a'..'z' || c in '0'..'9' || c == '-' || c == '.' || c == '_' || c.code > 127)) return false }; return true }
        private fun idn(h: String) = if (h.all { it.code < 128 }) h else runCatching { IDN.toASCII(h, IDN.ALLOW_UNASSIGNED) }.getOrDefault(h)
        private fun cut(v: String?): String? { if (v == null) return null; val c = v.lastIndexOf(':'); return if (c > 0 && c < v.length - 1 && v.substring(c + 1).all { it.isDigit() || it == '-' }) v.substring(0, c) else v }
        private fun abpRes(v0: String): String { val v = v0.substringAfter(':'); return when (v) { "blank-js" -> "noopjs"; "blank-css" -> "noopcss"; "blank-html" -> "noopframe"; "blank-text" -> "nooptext"; "blank-mp3" -> "noopmp3-0.1s"; "blank-mp4" -> "noopmp4-1s"; else -> if (v.startsWith("1x1")) "1x1.gif" else if (v.startsWith("2x2")) "2x2.png" else if (v.startsWith("3x2")) "32x32.png" else "nooptext" } }
        fun domKey(d0: String): Long { val d = d0.trimEnd('.'); return Hash.dom(if (d.endsWith(".*")) d else idn(d)) }
        private fun patToks(p: ByteArray, left: Boolean, right: Boolean): IntArray? {
            val b = p.copyOf(); for (i in b.indices) if (b[i] in 65..90) b[i] = (b[i] + 32).toByte(); val l = Ints(4); var st = -1
            for (i in 0..b.size) { if (i < b.size && Req.isTok(b[i].toInt())) { if (st < 0) st = i; continue }
                if (st >= 0) { val a = if (st > 0) b[st - 1] != 42.toByte() else left; val z = if (i < b.size) b[i] != 42.toByte() else right; if (a && z && i - st >= 2) l.add(Hash.tok(b, st, i - st)); st = -1 } }
            return if (l.n == 0) null else l.arr()
        }
        /** 정규식에 꼭 들어 있어야 하는 낱말 (선택 · 반복 · 묶음은 건너뜀) */
        fun rxToks(x: String): IntArray? {
            val l = Ints(4); val run = StringBuilder(); var depth = 0; var cls = false; var i = 0
            fun end() { if (run.isNotEmpty()) patToks(ByteArray(run.length) { run[it].code.toByte() }, false, false)?.forEach { l.add(it) }; run.clear() }
            while (i < x.length) { var c = x[i]
                if (cls) { if (c == '\\') i++ else if (c == ']') cls = false; i++; continue }
                if (c == '[') { end(); cls = true; if (i + 1 < x.length && x[i + 1] == '^') i++; if (i + 1 < x.length && x[i + 1] == ']') i++; i++; continue }
                if (c == '(') { end(); depth++; i++; continue }; if (c == ')') { end(); depth--; i++; continue }
                if (c == '|' && depth == 0) return null
                if (depth > 0) { if (c == '\\') i++; i++; continue }
                if (c == '?' || c == '*' || c == '{') { if (run.isNotEmpty()) run.deleteCharAt(run.length - 1); end(); if (c == '{') while (i < x.length && x[i] != '}') i++; i++; continue }
                if (c in "+.^$") { if (c == '+' && run.isNotEmpty()) run.deleteCharAt(run.length - 1); end(); i++; continue }
                if (c == '\\') { if (++i >= x.length) break; c = x[i]; if (c.isLetterOrDigit()) { end(); i++; continue } }
                if (c.code > 127) { end(); i++; continue }; run.append(c); i++ }
            end(); return if (l.n == 0) null else l.arr()
        }
        /** 정규식에 꼭 들어 있는 가장 긴 글자 조각 (소문자). 고르기(|)가 바깥에 있거나 짧으면 null */
        fun rxLiteral(x: String): ByteArray? {
            var best = ""; val run = StringBuilder(); var depth = 0; var i = 0; fun end() { var r = run.toString(); if (r.startsWith("https://")) r = r.substring(8); if (r.length > best.length) best = r; run.clear() }
            while (i < x.length) { var c = x[i]; when {
                c == '[' -> { end(); i++; if (i < x.length && x[i] == '^') i++; if (i < x.length && x[i] == ']') i++; while (i < x.length && x[i] != ']') { if (x[i] == '\\') i++; i++ } }
                c == '(' -> { end(); depth++ }; c == ')' -> { end(); depth-- }; c == '|' && depth == 0 -> return null
                depth > 0 -> { if (c == '\\') i++ }
                c == '?' || c == '*' || c == '{' -> { if (run.isNotEmpty()) run.deleteCharAt(run.length - 1); end(); if (c == '{') while (i < x.length && x[i] != '}') i++ }
                c == '+' || c == '.' || c == '^' || c == '$' -> end()
                c == '\\' -> { if (++i < x.length) { c = x[i]; if (c.isLetterOrDigit()) end() else run.append(c) } }
                c.code > 127 -> end(); else -> run.append(c.lowercaseChar()) }; i++ }
            end(); return if (best.length < 3) null else best.toByteArray()
        }
        private val MARKS = arrayOf("#@$?#", "#$?#", "#@$#", "#@%#", "#@?#", "#@#", "#$#", "#%#", "#?#", "##")
        private fun cosAt(s: String): Pair<Int, String>? {
            var i = s.indexOf('#')
            while (i >= 0 && i < s.length - 1) {
                for (m in MARKS) if (s.startsWith(m, i)) { for (j in 0 until i) { val c = s[j]; if (!(c.isLetterOrDigit() || c in ".-,~*_ []:" || c.code > 127)) return null }; return i to m }
                if (i > 0 && (s[i - 1] == '/' || s[i - 1] == '?')) return null; i = s.indexOf('#', i + 1)
            }
            return null
        }
        private val OPS = arrayOf(":has-text(", ":matches-path(", ":upward(", ":xpath(", ":style(", ":remove(", ":remove-attr(", ":remove-class(", ":matches-css(", ":matches-css-before(", ":matches-css-after(", ":matches-attr(", ":matches-media(", ":min-text-length(", ":others(", ":watch-attr(", ":-abp-contains(", ":-abp-has(", ":-abp-properties(", ":contains(", ":if(", ":if-not(", ":nth-ancestor(", ":matches-prop(", ":shadow(")
        private fun procedural(s: String) = ':' in s && (OPS.any { it in s } || s.endsWith(":remove()"))
        private fun adgJs(b0: String): String? {
            if (!b0.startsWith("//scriptlet(") || b0.lastIndexOf(')') < 12) return null; val b = b0.substring(12, b0.lastIndexOf(')')); val a = ArrayList<String>(); var i = 0
            while (i < b.length) { while (i < b.length && (b[i] == ' ' || b[i] == ',')) i++; if (i >= b.length) break; val q = b[i]; if (q != '\'' && q != '"') return null; var e = i + 1; val sb = StringBuilder(); while (e < b.length && b[e] != q) { if (b[e] == '\\' && e + 1 < b.length && b[e + 1] == q) e++; sb.append(b[e]); e++ }; a.add(sb.toString().replace(",", "\\,")); i = e + 1 }
            if (a.isEmpty()) return null; a[0] = a[0].removePrefix("ubo-").removeSuffix(".js"); return a.joinToString(", ")
        }
        fun simpleKey(s: String): String? { if (s.length < 2 || (s[0] != '.' && s[0] != '#') || ',' in s) return null; var i = 1; while (i < s.length && (s[i].isLetterOrDigit() || s[i] == '-' || s[i] == '_')) i++; return if (i < 2 || (i < s.length && s[i] == '\\')) null else s.substring(0, i) }
    }
}
