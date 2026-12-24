// 바뀐 곳 확인: 보이지 않는 틀로 잠깐 열어 글을 읽고 닫음. 앱이 꺼져 있을 때는 기기의 예약 작업으로. 따라가는 것이 없으면 예약도 없음
package com.namulabs.connet

import android.app.*
import android.app.job.*
import android.content.ComponentName
import android.content.Context
import android.content.Intent
import androidx.compose.runtime.getValue
import androidx.compose.runtime.mutableStateOf
import androidx.compose.runtime.setValue
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.NowThemes
import org.json.JSONArray
import org.json.JSONObject

object Watch {
    /** 지금 읽고 있는 것 */ var now by mutableStateOf(""); private set; private var stop: (() -> Unit)? = null; private var warm = false
    private fun near(a: String, b: String) = runCatching { val x = java.net.URI(Follows.bare(a).substringBefore('?')); val y = java.net.URI(Follows.bare(b).substringBefore('?')); x.host.removePrefix("www.") == y.host.removePrefix("www.") && x.path.trimEnd('/') == y.path.trimEnd('/') }.getOrDefault(a == b)
    /** 화면 없이 깨어났을 때 필요한 것만 */
    private fun prep() { if (warm || Browser.act != null) return; warm = true; Sites.load(); Rules.load(); Fast.load(); Yt.load() }
    /** 앱을 쓰는 동안 20초마다 불림: 때가 된 것 하나 */
    fun tick() { if (!Follows.any || now.isNotEmpty()) return; val f = Follows.due(System.currentTimeMillis()) ?: return; if (!Net.online() || Opts.on("follow.wifi") && Net.metered()) return; check(f, true) {} }

    /** done: same · changed · err */
    fun check(f: Follow, tell: Boolean, first: Boolean = false, done: (String) -> Unit) {
        if (now.isNotEmpty()) { done("busy"); return }; prep(); now = f.id; var over = false; val t = Tab(box = f.box.takeIf { it in Opts.words("boxes") }.orEmpty()); val t0 = System.currentTimeMillis(); var last: String? = null; var read0 = 0L
        fun end(err: String?, text: String?, rows: List<Diff.Row>?) {
            if (over) return; over = true; stop = null; t.web?.let { t.web = null; it.end() }; now = ""; if (Follows.get(f.id) !== f) { done("err"); return }
            if (err != null) { if (err.isNotEmpty()) Follows.fail(f, err); done("err"); return }; if (first && f.snaps.size == 1) { Follows.rebase(f, text!!); done("same"); return }; if (f.title.isEmpty()) f.title = t.title.take(300)
            val d = Follows.put(f, text!!, rows, System.currentTimeMillis()); if (d != null && tell && f.tell) note(f, d); done(if (d == null) "same" else "changed")
        }
        stop = { end("", null, null) }
        val v = runCatching { PageView(PageCtx(Browser.act ?: App.ctx), t) }.getOrElse { Log.w("watch $it"); end(T("페이지를 열지 못했습니다", "Could not open the page"), null, null); return }
        v.preview = true; v.quiet = { end(T("페이지를 열지 못했습니다", "Could not open the page"), null, null) }; t.web = v; v.settings.blockNetworkImage = true; val dp = App.ctx.resources.displayMetrics.density; val w = android.view.View.MeasureSpec.makeMeasureSpec((412 * dp).toInt(), android.view.View.MeasureSpec.EXACTLY); val h = android.view.View.MeasureSpec.makeMeasureSpec((1400 * dp).toInt(), android.view.View.MeasureSpec.EXACTLY); v.measure(w, h); v.layout(0, 0, v.measuredWidth, v.measuredHeight); v.onResume()
        val gone = T("그 부분을 찾을 수 없음", "That part is not on the page any more"); val empty = T("페이지에서 글을 읽지 못했습니다", "Could not read the page"); val away = T("다른 주소로 넘어갔습니다. 로그인이 풀렸을 수 있습니다", "Redirected to another address. You may have been signed out")
        fun take(text: String) = App.pool.execute { val c = Diff.clean(text); val old = f.snaps.lastOrNull()?.text.orEmpty(); val rows = runCatching { if (c.isEmpty() || c == old) null else Diff.compare(old, c) }.getOrNull(); App.main.post { if (c.isEmpty()) end(empty, null, null) else end(null, c, rows) } }
        fun step() {
            if (over) return; val ms = System.currentTimeMillis() - t0; val e = t.error
            if (e != null) { end(if (e.detail.isBlank() || e.kind == "net" || e.kind == "dns" || e.kind == "offline") T("페이지를 열지 못했습니다", "Could not open the page") else e.detail, null, null); return }
            if (v.status >= 400) { end(T("사이트가 오류 ${v.status} 을(를) 보냈습니다", "The site answered with error ${v.status}"), null, null); return }
            if (t.progress < 100 && ms < 30000 || t.url.isEmpty()) { if (ms > 32000) end(empty, null, null) else App.main.postDelayed(::step, 250); return }
            if (!near(t.url, f.url)) { if (ms < 4000) App.main.postDelayed(::step, 500) else end(away, null, null); return }; if (read0 == 0L) read0 = System.currentTimeMillis(); val late = System.currentTimeMillis() - read0 > 12000
            // 글이 더 바뀌지 않을 때까지 (늦게 차는 페이지)
            v.read(f.sel, f.hint) { r -> if (over) return@read; val x = r?.optString("text").orEmpty(); when { r != null && !r.optBoolean("none") && x.isNotBlank() && (x == last || late) -> take(x); late -> end(if (r?.optBoolean("none") == true) gone else empty, null, null); else -> { last = x.takeIf { it.isNotBlank() }; App.main.postDelayed(::step, 700) } } }
        }
        t.load(f.url); App.main.postDelayed(::step, 400)
    }
    fun cancel() { stop?.invoke() }

    // ── 보통 탭에서 ──
    fun start(t: Tab, sel: String) {
        if (t.hidden) { Ui.toast(T("개인 탭의 페이지는 기록하지 않으므로 따라갈 수 없습니다", "Pages in private tabs are never recorded, so they can't be followed")); return }; if (!Urls.isWeb(t.url)) return
        Follows.forUrl(t.url).find { it.sel == sel }?.let { Ui.openFollow(it.id); return }; val v = t.web ?: return; val u = t.url
        v.read(sel, "") { r -> val x = r?.optString("text").orEmpty(); if (Diff.clean(x).isEmpty()) { Ui.toast(if (sel.isNotEmpty()) T("고른 부분에 글이 없습니다", "There is no text in that part") else T("페이지에서 글을 읽지 못했습니다", "Could not read the page")); return@read }
            val f = Follows.add(u, t.title, sel, x, t.box); Browser.act?.askNotify(); Ui.toast(T("바뀌면 알려 드립니다 · ", "You'll be told when it changes · ") + Follow.every(f.every), T("고치기", "Change")) { Ui.openFollow(f.id) }; check(f, false, true) {} }
    }
    /** 따라가는 페이지를 직접 열었을 때. 보이는 탭의 글은 화면 너비 · 펼친 메뉴에 따라 달라지므로, 견주기는 언제나 보이지 않는 틀로 읽은 글끼리 */
    fun visit(t: Tab) {
        val l = Follows.forUrl(t.url); val mk = t.marks; if (l.isEmpty() && mk == null) return; val u = t.url; val v = t.web ?: return; val ok = { !v.dead && t.web === v && t.url == u }; val all = ArrayList<Diff.Row>()
        fun next(i: Int, n: Int = 0) {
            if (now.isNotEmpty() && n < 30 && ok()) { App.main.postDelayed({ next(i, n + 1) }, 700); return }; val f = l.getOrNull(i); if (f == null) { if (all.isNotEmpty() && mk == null && ok() && t === Browser.cur) Ui.toast(T("지난번과 달라진 곳: ", "Changed since last time: ") + Diff.say(all), T("표시", "Show")) { mark(t, news(all)) }; return }
            val look = { if (Follows.get(f.id) === f && f.fresh && ok()) { all.addAll(unseen(f)); Follows.see(f) }; next(i + 1) }; if (f.every > 0 && System.currentTimeMillis() - f.last > 30000 && !(Opts.on("follow.wifi") && Net.metered())) check(f, false) { look() } else look()
        }
        App.main.postDelayed({ if (ok()) { t.marks = null; if (mk != null) mark(t, mk); next(0) } }, 1200)
    }
    fun news(l: List<Diff.Row>) = l.filter { it.b.isNotEmpty() }.map { it.b }
    /** 마지막으로 본 뒤에 달라진 줄들 */
    fun unseen(f: Follow): List<Diff.Row> { val s = f.snaps; if (s.size < 2) return emptyList(); var i = s.indexOfLast { it.t <= f.seen }.coerceAtLeast(0); if (i == s.size - 1) i--; return Diff.compare(s[i].text, s.last().text) }
    fun mark(t: Tab, l: List<String>) { if (l.isEmpty()) return; val c = NowThemes.lookNow(App.ctx).accent; t.web?.say("mk", JSONObject().put("l", JSONArray(l.take(40))).put("c", "#%02x%02x%02x".format((c.red * 255).toInt(), (c.green * 255).toInt(), (c.blue * 255).toInt()))) }
    /** 페이지를 열고 달라진 곳에 표시 */
    fun open(f: Follow) { val l = news(unseen(f)); Follows.see(f); Ui.page = null; Ui.closeInput(); if (Ui.overOpen) Ui.overview(false); val c = Browser.cur; val t = if (c != null && c.start && c.mode == Mode.NORMAL && c.box == f.box) { c.load(f.url); c } else Browser.open(f.url, null, mode = Mode.NORMAL, box = f.box) ?: return; t.marks = l }

    // ── 알림 ──
    private fun nm() = App.ctx.getSystemService(NotificationManager::class.java)
    private fun go(f: Follow, page: Boolean) = PendingIntent.getActivity(App.ctx, f.id.hashCode() * 2 + if (page) 1 else 0, Intent(App.ctx, MainActivity::class.java).setAction("com.namulabs.connet.FOLLOW").putExtra("id", f.id).putExtra("page", page).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK), PendingIntent.FLAG_IMMUTABLE or PendingIntent.FLAG_UPDATE_CURRENT)
    private fun note(f: Follow, d: List<Diff.Row>) { runCatching { val c = App.ctx; val n = nm(); n.createNotificationChannel(NotificationChannel("follow", T("바뀐 곳", "Changes"), NotificationManager.IMPORTANCE_DEFAULT))
        n.notify(f.id, 21, Notification.Builder(c, "follow").setSmallIcon(R.drawable.ic_stat).setContentTitle(f.name).setContentText(Diff.say(d)).setStyle(Notification.BigTextStyle().bigText(d.take(6).joinToString("\n") { Diff.line(it) } + if (d.size > 6) "\n" + T("외 ${d.size - 6}곳", "and ${d.size - 6} more") else "")).setContentIntent(go(f, true)).setAutoCancel(true).setShowWhen(true).setGroup(f.id).setCategory(Notification.CATEGORY_STATUS)
            .addAction(Notification.Action.Builder(null, T("자세히", "Details"), go(f, false)).build()).build()) }.onFailure { Log.w("note $it") } }
    fun quiet(f: Follow) { runCatching { nm().cancel(f.id, 21) } }

    // ── 예약: 따라가는 것이 있을 때만. 기기는 15분보다 잦게는 깨우지 않음 ──
    private var planned = -1
    fun plan() {
        val m = Follows.all.filter { it.every > 0 }.minOfOrNull { it.every } ?: 0; val k = m * 2 + if (Opts.on("follow.wifi")) 1 else 0; if (k == planned) return; planned = k
        runCatching { val s = App.ctx.getSystemService(JobScheduler::class.java); if (m == 0) { if (s.getPendingJob(JOB) != null) s.cancel(JOB); return }; val p = maxOf(15, m) * 60000L; val net = if (Opts.on("follow.wifi")) JobInfo.NETWORK_TYPE_UNMETERED else JobInfo.NETWORK_TYPE_ANY; val old = s.getPendingJob(JOB)
            if (old != null && old.intervalMillis == p && @Suppress("DEPRECATION") (old.networkType == net)) return; s.schedule(JobInfo.Builder(JOB, ComponentName(App.ctx, WatchJob::class.java)).setPeriodic(p).setRequiredNetworkType(net).setRequiresBatteryNotLow(true).setPersisted(true).build()) }.onFailure { Log.w("plan $it") }
    }
    const val JOB = 77
}

class WatchJob : JobService() {
    private var off = false
    override fun onStartJob(p: JobParameters): Boolean {
        off = false; Follows.whenReady { val t0 = System.currentTimeMillis()
            // 예약은 조금 이르게 올 수 있으므로 2분 안에 때가 되는 것도 함께
            fun next() { val now = System.currentTimeMillis(); val f = if (off || now - t0 > 5 * 60000) null else Follows.due(now + 120_000); if (f == null) { Follows.flush(); jobFinished(p, false); return }; Watch.check(f, true) { r -> if (r == "busy") App.main.postDelayed(::next, 5000) else if (f.last < t0 && r == "err") { Follows.flush(); jobFinished(p, false) } else next() } }; next() }
        return true
    }
    override fun onStopJob(p: JobParameters): Boolean { off = true; Watch.cancel(); Follows.flush(); return false }
}
