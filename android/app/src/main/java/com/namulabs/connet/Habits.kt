// 추천이 배우는 것: 자주 찾는 말 · 자주 가는 곳. 방문 기록에서 배우고, 같은 파일에 두고, 함께 지움. 이 기기 밖으로 나가지 않음
// 규칙은 PC 판 src/Store/Habits.cs 와 같음 (시험 자료: tests/habits.tsv). 화면도 안드로이드도 모르는 순수한 부분
package com.namulabs.connet

import com.namulabs.connet.filter.Urls
import kotlin.math.ln
import kotlin.math.max
import kotlin.math.min
import kotlin.math.pow

/** kind: w 찾은 말 · s 간 곳 · p 방문 기록의 페이지 · b 모음 */
class Habit(val kind: Char, val key: String, var title: String = "", var typed: Int = 0, var oldN: Int = 0, var old: Double = 0.0, var oldT: Long = 0) {
    val at = ArrayList<Long>(); internal var h: Habits.Hay? = null
    val count get() = at.size + oldN; val last get() = at.lastOrNull() ?: oldT
    /** 쓴 때를 넣음. 10분 안에 다시 쓴 것은 한 번으로 셈 */
    fun use(t: Long): Boolean {
        var i = at.size; while (i > 0 && at[i - 1] > t) i--; if (i > 0 && t - at[i - 1] < Habits.GAP || i < at.size && at[i] - t < Habits.GAP) return false; at.add(i, t)
        while (at.size > 16) { val a = at.removeAt(0); old = old * Habits.fade(a - oldT) + 1; oldT = max(a, oldT); oldN++ }; return true
    }
    /** 그 사이에 쓴 것을 없앰. 합쳐 둔 옛것은 가장 나중 때로 판단 */
    fun cut(from: Long, to: Long): Boolean { val n = count; at.removeAll { it in from..to }; if (oldN > 0 && oldT in from..to) { oldN = 0; old = 0.0; oldT = 0 }; typed = min(typed, count); return count != n }
    fun score(now: Long): Double { var s = if (oldN > 0) old * Habits.fade(now - oldT) else 0.0; for (t in at) s += Habits.fade(now - t); return s * (1 + min(1.0, typed / max(1, count).toDouble())) }
    /** 눈에 보이는 글: 말 그대로, 주소는 https:// 와 www. 없이 */
    val text: String by lazy { if (kind == 'w') key else Habits.bare(key) }
    val root get() = kind != 'w' && key.indexOf("://").let { it > 0 && key.indexOf('/', it + 3) == key.length - 1 }
}

class Habits(private val maxWords: Int = 3000, private val maxSites: Int = 3000) {
    private val d = HashMap<String, Habit>(); private val no = HashSet<String>(); private var pages: HashMap<String, Habit>? = null; private var nw = 0; private var ns = 0
    /** 바뀐 것(없어졌으면 true) */
    var saved: ((Habit, Boolean) -> Unit)? = null; var barred: ((String, Boolean) -> Unit)? = null; var loadPages: (() -> List<Habit>)? = null
    @Volatile var words = true; @Volatile var sites = true
    private fun id(k: Char, key: String) = if (k == 'w') "w" + key.lowercase() else "s$key"
    val all: List<Habit> get() = synchronized(d) { d.values.toList() }
    fun get(k: Char, key: String): Habit? = synchronized(d) { d[id(k, key)] }

    // ── 배우기 ──
    fun learn(url: String, title: String, typed: Boolean, t: Long, engines: List<String>) {
        val q = phrase(url, engines); synchronized(d) {
            if (q != null) { if (words && q.isNotEmpty() && !secret(q) && !isBarred('w', q)) use('w', q, "", typed, t); return }
            if (!sites) return; val (a, cut) = address(url) ?: return; if (isBarred('s', a)) return; if (!cut) use('s', a, title, typed, t); val r = rootOf(a); if (cut || r != a) use('s', r, "", cut && typed, t)
        }
    }
    private fun use(k: Char, key: String, title: String, typed: Boolean, t: Long) {
        val i = id(k, key); var h = d[i]; val made = h == null; if (h == null) { h = Habit(k, key); d[i] = h; if (k == 'w') nw++ else ns++ }; var used = h.use(t); if (typed && used) h.typed++; val n = name(title); if (n.isNotEmpty() && n != h.title) { h.title = n; h.h = null; used = true }
        if (used) saved?.invoke(h, false); if (made && (if (k == 'w') nw > maxWords * 1.05 else ns > maxSites * 1.05)) { val m = if (k == 'w') maxWords else maxSites; d.values.filter { it.kind == k }.map { it to it.score(t) }.sortedByDescending { it.second }.drop(m).forEach { gone(it.first) } }
    }
    private fun gone(h: Habit) { if (d.remove(id(h.kind, h.key)) != null) { if (h.kind == 'w') nw-- else ns--; saved?.invoke(h, true) } }
    private fun name(t: String) = t.trim().take(120).let { if (secret(it)) "" else it }
    fun title(url: String, title: String) { val n = name(title); if (n.isEmpty()) return; synchronized(d) { pages?.get(url)?.let { it.title = n; it.h = null }; val (a, cut) = address(url) ?: return; if (cut) return; val h = d[id('s', a)] ?: return; if (h.title != n) { h.title = n; h.h = null; saved?.invoke(h, false) } } }
    /** 파일에서 읽은 것 */
    fun put(h: Habit) { synchronized(d) { if (d.put(id(h.kind, h.key), h) == null) if (h.kind == 'w') nw++ else ns++ } }

    // ── 지우기 ──
    fun remove(l: List<Habit>) { synchronized(d) { for (h in l) if (h.kind == 'w' || h.kind == 's') d[id(h.kind, h.key)]?.let(::gone) } }
    /** 지운 것을 되돌림. 그사이 다시 쓴 것은 합침 */
    fun restore(l: List<Habit>) { synchronized(d) { for (h in l) { val x = d[id(h.kind, h.key)]; if (x != null && x !== h) for (t in x.at) h.use(t); put(h); saved?.invoke(h, false) } } }
    /** 방문 기록 하나를 지웠을 때: 그 무렵 배운 것도 없앰. all = 그 주소의 기록이 하나도 남지 않음 */
    fun unlearn(url: String, t: Long, all: Boolean, engines: List<String>) { synchronized(d) {
        fun one(h: Habit?, whole: Boolean) { if (h == null) return; if (whole) gone(h) else if (h.cut(t - GAP, t + GAP)) { if (h.count == 0) gone(h) else saved?.invoke(h, false) } }
        pages?.remove(url); val q = phrase(url, engines); if (q != null) { one(d[id('w', q)], all); return }; val (a, cut) = address(url) ?: return; if (!cut) one(d[id('s', a)], all); if (cut || rootOf(a) != a) one(d[id('s', rootOf(a))], false)
    } }
    /** 그 사이에 배운 것을 지움. 방문 기록 지우기와 같은 때를 씀 */
    fun clear(from: Long, to: Long) { synchronized(d) { pages = null; for (h in d.values.toList()) if (h.cut(from, to)) { if (h.count == 0) gone(h) else saved?.invoke(h, false) } } }
    fun pagesChanged() { synchronized(d) { pages = null } }
    fun pageSeen(p: Habit) { synchronized(d) { val m = pages ?: return; if (showable(p.key)) m[p.key] = p } }

    // ── 다시 추천하지 않기: w 말 · s 사이트 전체 · u 그 주소 하나 ──
    private fun bar(k: Char, key: String) = when (k) { 'w' -> "w" + key.trim().lowercase(); 'u' -> "u$key"; else -> "s" + www(Urls.host(key)) }
    fun isBarred(k: Char, key: String): Boolean = synchronized(d) { no.isNotEmpty() && (bar(k, key) in no || k == 's' && "u$key" in no) }
    /** 돌려주는 값 = 함께 없어진 배운 것 (되돌리기에 씀) */
    fun setBar(k: Char, key: String, on: Boolean): List<Habit> = synchronized(d) { val b = bar(k, key); if (b.length < 2 || !(if (on) no.add(b) else no.remove(b))) return emptyList(); barred?.invoke(b, on); if (!on) return emptyList(); val l = d.values.filter { it.kind == b[0] && bar(it.kind, it.key) == b }; l.forEach(::gone); l }
    fun loadBar(b: String) { synchronized(d) { no.add(b) } }
    fun dropBar(b: String) { synchronized(d) { if (no.remove(b)) barred?.invoke(b, false) } }
    val bars: List<String> get() = synchronized(d) { no.sorted() }

    // ── 찾기 ──
    /** 비교하기 좋게 미리 만든 글: 그대로 · 두벌식 자판 글자로 푼 것 · 첫소리만 */
    internal class Hay(val p: String, t: String) { val k = strokes(p); val c = initials(p); val tp = if (t == p) "" else t; val tk = strokes(tp); val tc = initials(tp); val m = mask(k) or mask(tk) }
    private fun hay(h: Habit) = h.h ?: Hay(h.text.lowercase(), h.title.lowercase()).also { h.h = it }
    private class Tok(val p: String) { val k = strokes(p); val han = p.any(::isHan); val ini = p.all { it in 'ㄱ'..'ㅎ' }; val m = mask(k) }
    /** 2 맨 앞 · 1 낱말의 앞 · 0 가운데 · -1 없음 */
    private fun where(s: String, t: String): Int { val i = s.indexOf(t); if (i <= 0) return if (i == 0) 2 else -1; var k = i; while (k >= 0) { if (!s[k - 1].isLetterOrDigit()) return 1; k = s.indexOf(t, k + 1) }; return 0 }
    private fun one(t: Tok, p: String, k: String, c: String?): Double {
        if (p.isEmpty()) return 0.0; val w = where(p, t.p); if (w > 0) return if (w == 2) 4.0 else 3.0; var r = if (w == 0 && (t.p.length > 1 || t.han)) 1.2 else 0.0
        if (t.ini && c != null) { val z = where(c, t.k); r = max(r, if (z == 2) 3.0 else if (z == 1) 2.4 else if (z == 0 && t.k.length > 1) 1.0 else 0.0) }
        val cross = !t.han || k === p; if (r < 2 && (t.han || k !== p) && (!cross || t.k.length > 2)) { val z = where(k, t.k); r = max(r, if (z == 2) (if (cross) 1.8 else 3.2) else if (z == 1) (if (cross) 1.3 else 2.6) else 0.0) }
        return r
    }
    /** 얼마나 맞는지 (0 = 아님). 낱말이 모두 있어야 함 */
    private fun fit(h: Habit, q: List<Tok>, whole: String, m: Long): Double { val y = hay(h); if (y.m and m != m) return 0.0; if (y.p.startsWith(whole)) return 4.4; var s = 0.0; for (t in q) { val a = max(one(t, y.p, y.k, y.c), .9 * one(t, y.tp, y.tk, y.tc)); if (a <= 0) return 0.0; s += a }; return s / q.size }
    /** 말과 곳을 함께, 맞는 정도 × 자주 · 요즘 쓴 정도 순. withPages = 방문 기록의 다른 페이지도 */
    fun find(q0: String, n: Int, now: Long, withPages: Boolean = true, more: List<Habit> = emptyList()): List<Habit> {
        val q = lead(q0.trim().lowercase()); val w = q.split(' ', '\u3000').filter { it.isNotEmpty() }.take(6).map(::Tok); if (w.isEmpty()) return emptyList(); val m = w.fold(0L) { a, t -> a or t.m }; val l = ArrayList<Pair<Habit, Double>>()
        fun go(h: Habit) { val f = fit(h, w, q, m); if (f > 0) l.add(h to f * ln(1.5 + h.score(now))) }
        synchronized(d) { for (h in d.values) if (if (h.kind == 'w') words else sites) go(h); if (withPages) for (h in pages().values) go(h) }; more.forEach(::go); return pick(l, n)
    }
    private fun pick(l: List<Pair<Habit, Double>>, n: Int): List<Habit> {
        val o = ArrayList<Habit>(); val seen = HashSet<String>(); var ws = 0; val deep = HashMap<String, Int>(); for ((h, _) in l) if (h.kind == 's' && !h.root) { val r = rootOf(h.key); deep[r] = max(deep[r] ?: 0, h.count) }
        for ((h, _) in l.sortedWith(compareByDescending<Pair<Habit, Double>> { it.second }.thenBy { it.first.key.length })) {
            if (isBarred(if (h.kind == 'w') 'w' else 's', h.key)) continue; if (h.kind == 's' && h.title.isEmpty() && (deep[h.key] ?: 0) * 1.3 >= h.count) continue      // 아래 페이지 하나 때문에만 알게 된 사이트는 그 페이지와 겹침
            if (h.kind == 'w') { if (ws >= (n + 1) / 2 && l.size > n) continue; ws++ }; if (!seen.add(if (h.kind == 'w') "w" + h.key.lowercase() else h.key.trimEnd('/'))) continue; o.add(h); if (o.size == n) break
        }
        return o
    }
    /** 아무것도 치지 않았을 때: 가장 자주 쓰는 것 */
    fun top(n: Int, now: Long): List<Habit> { val l = ArrayList<Pair<Habit, Double>>(); synchronized(d) { for (h in d.values) if (if (h.kind == 'w') words && h.count > 1 else sites && (h.count > 1 || h.typed > 0)) l.add(h to h.score(now) * if (h.kind == 'w' || h.title.isNotEmpty()) 1.0 else .8) }; return pick(l, n) }
    /** 치던 글을 이어 채울 가장 그럴듯한 것. 두 번 이상 썼거나 직접 친 곳만 */
    fun best(typed: String, now: Long): Habit? {
        if (typed.isBlank() || typed.length > 80 || typed[0].isWhitespace()) return null; val a = typed.lowercase(); val site = lead(a); val path = '/' in site; val sch = if (a.startsWith("http") && "://" in a) a.substring(0, a.indexOf("://") + 3) else null; var b: Habit? = null; var top = 0.0; var same = 0.0
        synchronized(d) { for (h in d.values) {
            val w = h.kind == 'w'; if (if (w) !words else !sites || site.isEmpty() || !path && !h.root) continue; val p = if (w) a else site; val y = hay(h).p; if (!y.startsWith(p)) continue; if (y.length == p.length) { same = max(same, h.score(now)); continue }
            if (h.count < 2 && h.typed == 0 || h.text.length != y.length || !w && sch != null && !h.key.startsWith(sch)) continue; val s = h.score(now) * if (w) 1.0 else 1.3; if (s > top || s == top && b != null && h.key.length < b!!.key.length) { top = s; b = h }
        } }
        return b?.takeIf { top >= .15 && same * 2 < top && !isBarred(it.kind, it.key) }
    }
    private fun pages(): HashMap<String, Habit> = pages ?: HashMap<String, Habit>().also { m -> loadPages?.invoke()?.forEach { if (showable(it.key)) m[it.key] = it }; pages = m }
    /** 처음 칠 때 기다리지 않게 미리 만들어 둠 */
    fun warm() { synchronized(d) { d.values.forEach(::hay); pages().values.forEach(::hay) } }

    companion object {
        const val GAP = 600_000L; private const val HALF = 21 * 86400000.0
        fun fade(age: Long) = if (age <= 0) 1.0 else .5.pow(age / HALF)
        internal fun mask(s: String): Long { var m = 0L; for (c in s) m = m or (1L shl if (c in 'a'..'z') c - 'a' else if (c in '0'..'9') 26 + (c - '0') else 36 + c.code % 28); return m }
        private fun www(s: String) = if (s.startsWith("www.", true)) s.substring(4) else s
        private fun lead(q: String) = www(if (q.startsWith("https://")) q.substring(8) else if (q.startsWith("http://")) q.substring(7) else q)
        /** 친 글 뒤에 이어 붙일 나머지 */
        fun rest(h: Habit, typed: String) = h.text.drop(if (h.kind == 'w') typed.length else lead(typed.lowercase()).length)
        /** 이어 채워도 되는 때: 맨 끝에 한 글자씩 늘어날 때만. 한글(또는 다른 문자)을 조합하는 동안에는 채우지 않음. 영문 자판의 밑줄은 괜찮음 */
        fun may(was: String, now: String, caret: Int, composing: String?) = now.length == was.length + 1 && now.startsWith(was) && caret == now.length && (composing.isNullOrEmpty() || composing.all { it.code < 0x250 })

        // ── 한글 ──
        private const val VS = "k o i o j p u p h hk ho hl y n nj np nl b m ml l"
        private val L = "r r s e e f a q q t t d w w c z x v g".split(' '); private val V = VS.split(' '); private val E = " r r rt s sw sg e f fr fa fq ft fx fv fg a q qt t t d w c z x v g".split(' ')
        private val J = ("r r rt s sw sg e e f fr fa fq ft fx fv fg a q q qt t t d w w c z x v g $VS").split(' ')
        internal fun isHan(c: Char) = c in '\uAC00'..'\uD7A3' || c in '\u3131'..'\u3163'
        /** 한글을 두벌식 자판의 글자로 (네이버 → spdlqj). 조합하다 만 글자와 한/영을 잘못 둔 글도 이것으로 찾음 */
        fun strokes(s: String): String { if (s.none(::isHan)) return s; val b = StringBuilder(s.length * 3); for (c in s) if (c in '\uAC00'..'\uD7A3') { val x = c - '\uAC00'; b.append(L[x / 588]).append(V[x / 28 % 21]).append(E[x % 28]) } else if (c in '\u3131'..'\u3163') b.append(J[c - '\u3131']) else b.append(c); return b.toString() }
        /** 글자마다 첫소리만 (네이버 지도 → sdq we). 한글이 없으면 null */
        fun initials(s: String): String? { if (s.none(::isHan)) return null; val b = StringBuilder(s.length); for (c in s) if (c in '\uAC00'..'\uD7A3') b.append(L[(c - '\uAC00') / 588]) else if (c in '\u3131'..'\u3163') b.append(J[c - '\u3131']) else b.append(c); return b.toString() }

        // ── 배우지 않는 것 ──
        private val MAIL = Regex("""[^\s@/]+@[^\s@/]+\.[^\s@/]{2,}"""); private val LONG = Regex("""(?:\d[ \-.]?){12,}\d"""); private val PHONE = Regex("""(?<!\d)01[016789][ \-.]?\d{3,4}[ \-.]?\d{4}(?!\d)"""); private val RRN = Regex("""(?<!\d)\d{6}\s*-\s*[1-8]"""); private val CODE = Regex("""(?<!\d)\d{4,8}(?!\d)""")
        private val CODEW = Regex("""인증|보안\s*코드|일회용|비밀번호|비번|암호|password|passcode|\botp\b|\bpin\b|verification|security code|\bcode\b""", RegexOption.IGNORE_CASE); private val PATHW = Regex("""^(log-?in|log-?out|sign-?in|sign-?out|sign-?up|auth\w*|oauth\d?|sso|callback|reset\S*|verify\S*|verification|confirm\S*|activate\S*|token\S*|invite\S*|otp|2fa|password\S*|magic-?link)$""", RegexOption.IGNORE_CASE)
        private val PARAM = Regex("""tok|secret|passw|^pw|^key|apikey|api_key|sess|^sid$|auth|^code$|^otp|sig|ticket|jwt|nonce|credential|^e?mail""", RegexOption.IGNORE_CASE); private val SPACE = Regex("\\s+")
        private fun az(c: Char) = c in 'a'..'z' || c in 'A'..'Z'; private fun no(c: Char) = c in '0'..'9'; private fun turns(s: String) = (1 until s.length).count { no(s[it]) != no(s[it - 1]) }
        /** 사람이 지은 이름이 아니라 만들어 낸 글자 (열쇠 · 토큰 · 해시) */
        private fun token(s: String): Boolean {
            if (s.length < 12 || s.any { it.code > 126 || it.code <= 32 }) return false; if (s.length > 200) return true; val x = s.replace("-", "").replace("_", ""); if (x.length >= 13 && x.all(::no)) return true; if (x.none(::no) || x.none(::az)) return false; if (x.length >= 16 && x.all { no(it) || it in 'a'..'f' || it in 'A'..'F' }) return true
            if (x.length >= 16 && (1 until x.length).count { x[it].isUpperCase() && x[it - 1].isLowerCase() } >= 4) return true; if (x.length >= 20 && x.any { it.isUpperCase() } && x.any { it.isLowerCase() } && turns(x) >= 4) return true; return s.split('-', '_', '.', '~').any { p -> p.length >= 12 && p.any(::az) && (turns(p) >= 4 || p.length >= 24 && p.any(::no)) }
        }
        private fun likePassword(s: String) = s.length >= 8 && s.all { it.code in 33..126 } && s.any(::no) && s.any(::az) && (s.any { it in "!@#$%^&*?~=|\\<>{}[]" } || turns(s) >= 4 || token(s))
        /** 비밀번호 · 카드 · 주민등록번호 · 전화번호 · 메일 · 일회용 번호로 보이는 글 */
        fun secret(s: String): Boolean {
            if (s.isEmpty()) return false; if (MAIL.containsMatchIn(s) || LONG.containsMatchIn(s) || PHONE.containsMatchIn(s) || RRN.containsMatchIn(s)) return true; val n = s.count { it.isDigit() }; if (n >= 4 && s.all { it.isDigit() || it in " -.+()/,:#*·" }) return true; if (n >= 4 && CODE.containsMatchIn(s) && CODEW.containsMatchIn(s)) return true
            return s.split(' ', '\t', '\n').any(::likePassword)
        }
        private fun un(s: String) = runCatching { java.net.URLDecoder.decode(s.replace("+", "%2B"), "UTF-8") }.getOrDefault(s)
        /** 검색 결과 주소면 찾은 말, 아니면 null. 아주 길거나 읽을 수 없으면 "" */
        fun phrase(url: String, engines: List<String>): String? {
            if (!Urls.isWeb(url)) return null; val host = flat(Urls.host(url)); val s = url.indexOf('/', 8); if (s < 0) return null; val rest = url.substring(s).substringBefore('#'); val qi = rest.indexOf('?'); val path = if (qi < 0) rest else rest.substring(0, qi)
            for (e in engines) {
                val b = e.indexOf('/', 8); if (b < 0) continue; val eh = flat(Urls.host(e)); if (eh != host && !(eh == "google.com" && host.startsWith("google.") && host.length < 14)) continue; val er = e.substring(b); val at = er.indexOf("%s"); val eq = er.indexOf('?'); if (at < 0) continue; var got: String? = null
                if (eq < 0 || at < eq) { val pre = er.substring(0, at); if (path.startsWith(pre)) got = path.substring(pre.length).substringBefore('/') }
                else { if (path.trimEnd('/') != er.substring(0, eq).trimEnd('/') || qi < 0) continue; val k0 = max(er.lastIndexOf('&', at), eq); val key = er.substring(k0 + 1, at); got = rest.substring(qi + 1).split('&').firstOrNull { it.startsWith(key) }?.substring(key.length)?.replace('+', ' ') }
                if (got == null) continue; got = un(got).replace(SPACE, " ").trim(); return if (got.length > 80 || '\uFFFD' in got) "" else got
            }
            return null
        }
        private fun flat(h: String) = www(h).removePrefix("m.").replace(".m.", ".")
        /** 배워도 되는 주소: ? 와 # 뒤를 버림. 그 뒤가 있어야 열리는 곳이나 길에 토큰 같은 것이 있으면 사이트까지만 (둘째 값 true) */
        fun address(url: String): Pair<String, Boolean>? {
            if (!Urls.isWeb(url) || url.length > 4000) return null; var u = Urls.clean(url).substringBefore('#'); var cut = false; val q = u.indexOf('?'); if (q >= 0) { cut = q < u.length - 1; u = u.substring(0, q) }; val a = u.indexOf("://") + 3; val s = u.indexOf('/', a); val auth = if (s < 0) u.substring(a) else u.substring(a, s); val path = if (s < 0) "/" else u.substring(s); if (auth.isEmpty() || '@' in auth || Urls.host(u).isEmpty()) return null
            if (!cut && path.length > 1) cut = path.length > 300 || ';' in path || path.split('/').map(::un).any { PATHW.containsMatchIn(it) || token(it) || MAIL.containsMatchIn(it) || LONG.containsMatchIn(it) }; return (u.substring(0, a).lowercase() + auth.lowercase() + if (cut) "/" else path) to cut
        }
        private fun rootOf(a: String) = a.substring(0, a.indexOf('/', a.indexOf("://") + 3) + 1)
        /** 방문 기록의 이 주소를 추천에 보여도 되는지 (토큰 · 로그인 자료가 든 주소는 빼고) */
        fun showable(url: String): Boolean {
            val (_, cut) = address(url) ?: return false; if (!cut) return !MAIL.containsMatchIn(url); val q = url.indexOf('?'); if (address(if (q < 0) url else url.substring(0, q))?.second != false || MAIL.containsMatchIn(un(url))) return false; if (q < 0) return true
            return url.substring(q + 1).substringBefore('#').split('&').none { kv -> val e = kv.indexOf('='); e >= 0 && (PARAM.containsMatchIn(kv.substring(0, e)) || kv.length - e > 60 && '%' !in kv) }
        }
        internal fun bare(url: String): String { var s = Urls.pretty(url); if (s.startsWith("http://", true)) { s = s.substring(7); if (s.endsWith("/") && s.indexOf('/') == s.length - 1) s = s.dropLast(1) }; return www(s) }
    }
}
