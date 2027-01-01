// 치거나 고른 주소는 반드시 간다 (PC 판 TabGo.cs 와 같은 약속). 새로 연 주소 · 뒤로 · 멈춤만 앞의 것을 거둘 수 있음
package com.namulabs.connet

import android.os.SystemClock
import androidx.webkit.WebViewCompat
import androidx.webkit.WebViewFeature
import com.namulabs.connet.filter.Urls

class Trip(val url: String, val view: PageView) { /** 넘겨진 곳까지 */ @Volatile var last = url; /** 되살린 옛 페이지처럼, 이 이동이 아닌 줄 아는 주소 */ var other = ""; var back = 0; val at = SystemClock.uptimeMillis(); /** 엔진이 받으러 나섬 */ @Volatile var sent = false; /** 떠나는 페이지가 대답 없음 */ var late = false; /** 그동안 우리 화면 줄이 멈춰 있던 시간: 페이지 탓으로 세지 않음 */ var lost = 0L; var step = 0; /** 갓 만든 화면: 엔진이 켜지는 중이라 더 기다림 */ val new = view.url.isNullOrEmpty() }

object Arrive {
    var last = ""      // 시험용
    fun same(a: String, b: String) = a.substringBefore('#').trimEnd('/') == b.substringBefore('#').trimEnd('/') || runCatching { val x = java.net.URI(a); val y = java.net.URI(b); x.host.equals(y.host, true) && x.path.trimEnd('/') == y.path.trimEnd('/') && x.query == y.query }.getOrDefault(false)
    /** 이 소식이 기다리는 이동의 것인가 */
    fun mine(p: Trip, u: String) = same(u, p.url) || same(u, p.last)
    /** 페이지가 열리기 시작함: 친 주소면 끝. 옛 페이지가 끼어든 것이면 친 주소로 다시 */
    fun started(t: Tab, v: PageView, u: String) { val p = t.trip ?: return; if (p.view !== v || u == "about:blank") return
        if (mine(p, u) || p.sent && !(p.other.isNotEmpty() && same(u, p.other))) { t.trip = null; return }
        if (p.back++ < 3) { Log.w("another page opened over a typed address, going again (${age(p)} ms, step ${p.step})"); App.main.post { if (t.trip === p && !v.dead) v.go(p.url) } } else t.trip = null }
    /** 옛 이동의 늦은 오류 · 경고인가 (친 주소를 기다리는 동안) */
    fun late(t: Tab, u: String): Boolean { val p = t.trip ?: return false; val x = !mine(p, u); if (x) Log.w("late news of an older page ignored (${age(p)} ms)"); return x }
    /** 사용자가 스스로 그만둠 */
    fun drop(t: Tab, why: String) { val p = t.trip ?: return; t.trip = null; Log.w("typed address given up: $why after ${age(p)} ms") }
    fun age(p: Trip) = SystemClock.uptimeMillis() - p.at - p.lost
    /** 가기로 함. 도착할 때까지 지켜봄 */
    fun go(t: Tab, v: PageView, u: String, step: Int = 0) {
        t.trip = null; if (!Urls.isWeb(u) || v.preview || v.quiet != null) return; val p = Trip(u, v); p.step = step; t.trip = p
        Ui.asks.filterIsInstance<Ask.Js>().filter { it.tab === t }.forEach { Ui.asks.remove(it); it.done(false, "") }      // 떠나는 페이지가 띄운 알림
        if (!v.url.isNullOrEmpty() && step == 0) { p.late = true; v.evaluateJavascript("1") { p.late = false } }; look(t, p)
    }
    private fun look(t: Tab, p: Trip) { val s = SystemClock.uptimeMillis(); App.main.postDelayed({ val over = SystemClock.uptimeMillis() - s - 700; if (over > 300) p.lost += over; if (t.trip === p) runCatching { check(t, p) }.onFailure { Log.w("arrive $it") } }, 700) }
    private fun check(t: Tab, p: Trip) {
        val v = p.view; if (t.error != null || t.web !== v || v.dead || age(p) > 60_000) { t.trip = null; return }
        if (Ui.asks.any { it.tab === t && it is Ask.Yes }) { look(t, p); return }      // 쓰던 글을 두고 떠날지 묻는 중
        when {
            p.late && age(p) > 2800 && p.step < 2 -> { Log.w("typed address held: page not answering, ${age(p)} ms"); renew(t, p, true); return }
            !p.sent && !p.late && age(p) > (if (p.new) 6000 else 1500) && p.step == 0 -> { Log.w("typed address not leaving: resting=${t.resting} ${age(p)} ms"); p.step = 1; last = "again"; v.onResume(); v.resumeTimers(); v.stopLoading(); v.go(p.url) }
            !p.sent && age(p) > (if (p.new) 9000 else 3500) && p.step == 1 -> { renew(t, p, false); return }
            !p.sent && age(p) in 600..12_000 && p.step == 2 -> v.go(p.url)      // 되살린 앞뒤 기록이 먼저 열리려 하므로 떠날 때까지 다시
            !p.sent && age(p) > 12_000 && p.step == 2 -> { t.trip = null; t.progress = 100; last = "told"; Log.w("typed address: engine silent"); t.error = PageError("other", p.url, T("웹 엔진이 대답하지 않습니다. 다시 시도하거나 새 탭으로 여세요.", "The web engine does not answer. Try again, or open it in a new tab.")); return }
        }
        look(t, p)
    }
    /** 새 탭처럼 엔진을 새로. 앞뒤 기록은 그대로. 멈춘 페이지는 그 프로세스까지 끝냄 (다른 탭은 다시 볼 때 읽어 옴) */
    @Suppress("RequiresFeature")
    private fun renew(t: Tab, p: Trip, kill: Boolean) {
        last = if (kill) "renew hung" else "renew"; val v = p.view; t.saveState(); t.web = null; t.sound = false
        val r = if (kill && WebViewFeature.isFeatureSupported(WebViewFeature.GET_WEB_VIEW_RENDERER) && WebViewFeature.isFeatureSupported(WebViewFeature.WEB_VIEW_RENDERER_TERMINATE)) runCatching { WebViewCompat.getWebViewRenderProcess(v) }.getOrNull() else null
        v.dead = true; val killed = r != null && runCatching { r.terminate() }.getOrDefault(false); Log.w("typed address: new engine, ended the stuck page=$killed"); t.aim = p.url; t.progress = 5; val mark = Trip(p.url, v); mark.step = 2; t.trip = mark
        App.main.postDelayed({ v.end(); if (t.trip !== mark || t !in Browser.tabs) return@postDelayed; val was = t.url; t.wake(); val n = t.web ?: Browser.makeWeb(t); t.stepping = false; t.aim = p.url; t.progress = 5; go(t, n, p.url, 2); t.trip?.other = was; n.go(p.url); Ui.stage?.sync() }, if (killed) 200 else 0)
    }
    /** 페이지가 스스로 옮겨 가려 함: 친 주소가 아직 도착하지 않았으면 그쪽이 먼저 */
    fun cuts(t: Tab, gesture: Boolean, redirect: Boolean): Boolean { val p = t.trip ?: return false; if (redirect) return false
        // 친 주소의 페이지가 이미 자리 잡고 스스로 옮겨 가는 것: '시작했다' 는 소식은 이보다 늦게 오기도 함. 막으면 넘겨주는 페이지에 멈춰 있게 됨
        if (p.sent && mine(p, p.view.copyBackForwardList().currentItem?.url.orEmpty())) { t.trip = null; return false }
        if (gesture && age(p) > 700) { drop(t, "a link was tapped"); return false }; if (age(p) < 15_000) { Log.w("the page tried to move while a typed address was on its way"); return true }; return false }
}
