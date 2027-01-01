// 이동을 바꿀 때 (http → https · 추적용 꼬리 떼기) 한 번에 가고 뒤로 한 번에 돌아오게. PC 판 TabHop.cs 와 같은 약속.
// 휴대폰의 엔진은 '넘겨줌' 으로 답할 수 없어, 페이지가 시작한 이동은 그 페이지가 다시 가게 함: 기록이 한 칸 더 생기지 않고 어디서 왔는지(Referer)도 그대로
package com.namulabs.connet

import android.os.SystemClock
import com.namulabs.connet.filter.Urls

class Turns(private val v: PageView) {
    private val seen = ArrayList<String>(); private val times = ArrayList<Pair<String, Long>>()
    /** 우리가 다시 보낸 주소 */ var own = ""; /** 인증서가 나빠 원래 주소로 되돌린 https 주소: 늦게 오는 오류 소식은 버림 */ var fell = ""
    private fun bare(u: String) = u.substringBefore('#')
    fun start(u: String) { newPage = true; seen.clear(); seen += bare(u) }
    private fun been(x: String, gesture: Boolean) = bare(x) in seen || !gesture && v.tab.trip == null && bare(v.url.orEmpty()) == bare(x)
    /** 이 이동이 갈 주소. 그대로면 u, 사이트가 http 만 고집하는데 암호화만 쓰기로 했으면 null */
    fun next(u: String, gesture: Boolean, redirect: Boolean, c: SiteCfg, h: String): String? {
        val now = SystemClock.uptimeMillis(); val ours = own == u; own = ""; if (!redirect && !ours) { seen.clear(); v.tab.upgraded = null }; times.removeAll { now - it.second > 10_000 }; val around = !gesture && times.count { it.first == h } >= 4; seen += bare(u); newPage = true; var x = u; val t = v.tab
        if (x.startsWith("http://", true) && c.https != "off" && !Urls.isLocal(h) && !t.plain(x, c.https)) {
            val s = "https://" + x.substring(7)
            if (h !in Browser.plainOk && !around && !been(s, gesture)) { x = s; t.upgraded = s } else { if (Browser.plainOk.add(h)) Log.w("the site sends https back to http, opened as it is"); t.upgraded = null; if (!t.plain(x, c.https)) return null }
        }
        if (h !in KEEP) { val k = Shield.clean(x); if (k != x) { if (!around && !been(k, gesture)) x = k else KEEP.add(h) } }
        if (x != u && !gesture) times += h to now; return x
    }

    // ── 뒤로: 사용자가 손대기 전에 스스로 넘어간 페이지는 건너뜀 ──
    private val hops = HashMap<Int, String>(); private var left: Pair<Int, String>? = null; private var was: Pair<Int, String>? = null; var touched = false; private var at = 0L
    var lands = 0; fun landed() { lands++; touched = false; at = SystemClock.uptimeMillis(); fell = "" }
    /** 열리자마자, 사용자가 손대기 전 */ val hasty get() = !touched && SystemClock.uptimeMillis() - at < 10_000
    /** 지금 자리는 열리지 못한 곳 */
    fun leaving() { val l = v.copyBackForwardList(); val u = l.currentItem?.url; left = if (Urls.isWeb(u.orEmpty())) l.currentIndex to u!! else null }
    fun stay() { left = null; newPage = true }
    /** 새 문서로 가는 중: 소식의 차례가 뒤바뀌어도 같은 문서 안의 일로 보지 않음 */ var newPage = false
    /** 기록이 바뀜. soft = 같은 문서 안에서 주소만 바뀜 */
    fun moved(soft: Boolean) {
        val l = v.copyBackForwardList(); val i = l.currentIndex; val u = l.currentItem?.url.orEmpty(); val w = was
        // 엔진도 손대지 않은 자리는 스스로 건너뜀. 바로 앞 페이지에서 누른 것이 이어져 엔진이 건너뛰지 않을 때만 우리가 적음 (둘 다 하면 너무 많이 돌아감)
        if (soft && !newPage && left == null && w != null && i == w.first + 1 && hasty) v.js("!!(navigator.userActivation&&navigator.userActivation.hasBeenActive)") { if (it == "true" && !touched) hops[w.first] = w.second }
        left?.let { if (i == it.first + 1) { if (l.getItemAtIndex(it.first)?.url == it.second) hops[it.first] = it.second }; if (u != it.second || i != it.first) left = null }; was = i to u; newPage = false
    }
    /** 뒤로 갈 칸 수. 0 = 갈 곳이 없음 (앞에는 스스로 넘어간 자리뿐) */
    fun back(): Int { val l = v.copyBackForwardList(); var n = 1; while (l.currentIndex - n >= 0 && hops[l.currentIndex - n]?.let { it == l.getItemAtIndex(l.currentIndex - n).url } == true) n++; return if (l.currentIndex - n < 0) 0 else n }
    /** 시험용 */ fun dump() = v.copyBackForwardList().let { l -> (0 until l.size).joinToString("\n") { k -> (if (k == l.currentIndex) "> " else "  ") + k + (if (hops[k] == l.getItemAtIndex(k).url) " hop " else " ") + l.getItemAtIndex(k).url.take(90) } }
    companion object { /** 꼬리를 떼면 되풀이해서 도로 붙이는 호스트 (켜 둔 동안만) */ private val KEEP = HashSet<String>() }
}
