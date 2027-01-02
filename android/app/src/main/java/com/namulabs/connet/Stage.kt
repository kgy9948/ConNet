// 페이지를 놓는 자리 + 손짓. 페이지가 스스로 쓰는 손짓(지도 · 그림판 · 넘기는 그림)은 건드리지 않고,
// 우리 것으로 정해진 순간에만 페이지에 '취소'를 보내고 가져옴
package com.namulabs.connet

import android.animation.ValueAnimator
import android.annotation.SuppressLint
import android.content.Context
import android.graphics.*
import android.os.Build
import android.os.Handler
import android.os.HandlerThread
import android.view.*
import android.view.animation.DecelerateInterpolator
import android.widget.FrameLayout
import androidx.compose.ui.geometry.Offset
import androidx.webkit.WebViewCompat
import androidx.webkit.WebViewFeature
import com.namulabs.theme.NowThemes
import androidx.compose.runtime.getValue
import androidx.compose.runtime.setValue
import kotlin.math.abs
import kotlin.math.hypot

/** 페이지 그림 한 장 (없으면 이름만) */
class PicView(c: Context) : View(c) {
    var pic: Bitmap? = null; var name = ""; var shade = 0f; private val p = Paint(Paint.FILTER_BITMAP_FLAG or Paint.ANTI_ALIAS_FLAG); private val r = RectF()
    fun set(b: Bitmap?, n: String) { pic = b; name = n; invalidate() }
    override fun onDraw(c: Canvas) { val l = NowThemes.lookNow(context); c.drawColor(android.graphics.Color.rgb((l.surface.red * 255).toInt(), (l.surface.green * 255).toInt(), (l.surface.blue * 255).toInt())); val b = pic; if (b != null) { val h = width * b.height / b.width.toFloat(); r.set(0f, 0f, width.toFloat(), h); p.color = -1; c.drawBitmap(b, null, r, p) } else { p.color = if (l.dark) 0xFF9A9CAA.toInt() else 0xFF6A6F7E.toInt(); p.textSize = 17 * resources.displayMetrics.scaledDensity; p.textAlign = Paint.Align.CENTER; c.drawText(name.take(40), width / 2f, height * .42f, p) }; if (shade > 0) c.drawColor(((shade * 255).toInt() shl 24)) }
}

@SuppressLint("ViewConstructor")
class Stage(val a: MainActivity) : FrameLayout(a) {
    private val dp = resources.displayMetrics.density; private val under = PicView(a); private val pages = FrameLayout(a); var one = FrameLayout(a); var two = FrameLayout(a); private val cover = PicView(a); private var coverFor: Tab? = null
    private val edge = Paint().apply { color = 0x33000000 }; private val th = HandlerThread("pix").apply { start() }; private val pix = Handler(th.looper); var ratio by androidx.compose.runtime.mutableFloatStateOf(.5f)
    var horizontal by androidx.compose.runtime.mutableStateOf<Boolean?>(null)
        private set
    val wide get() = horizontal ?: (width > height)
    fun orient(sideBySide: Boolean?) { horizontal = sideBySide; split(.5f) }
    var sysBack = false          // 기기가 가장자리 손짓을 쓰는가
    init { addView(under, LayoutParams(-1, -1)); addView(pages, LayoutParams(-1, -1)); pages.addView(one); pages.addView(two); pages.addView(cover, LayoutParams(-1, -1)); under.visibility = INVISIBLE; cover.visibility = GONE; clipChildren = true; setWillNotDraw(true); Ui.stage = this }

    // ── 놓기 ──
    fun sync() {
        val c = Browser.cur; val s = Browser.split; put(one, c); put(two, s); layoutPages(); if (c != null && c.web != null && coverFor == null && c.pic != null && c.web?.url == null) coverOn(c, c.pic)
        one.visibility = if (c?.web != null && c !== Floats.tab) VISIBLE else INVISIBLE; two.visibility = if (s?.web != null) VISIBLE else GONE
    }
    private fun put(f: FrameLayout, t: Tab?) { val w = t?.web?.takeIf { t !== Floats.tab }; val old = f.getChildAt(0); if (old === w) return; f.removeAllViews(); if (w != null) { (w.parent as? ViewGroup)?.removeView(w); f.addView(w, LayoutParams(-1, -1)); w.onResume() } }
    private fun layoutPages() { val s = Browser.split != null; val gap = (6 * dp).toInt(); val w = width; val h = height; val lp1 = LayoutParams(-1, -1); val lp2 = LayoutParams(-1, -1)
        if (s && w > 0) { if (wide) { lp1.width = ((w - gap) * ratio).toInt(); lp2.width = w - gap - lp1.width; lp2.leftMargin = lp1.width + gap } else { lp1.height = ((h - gap) * ratio).toInt(); lp2.height = h - gap - lp1.height; lp2.topMargin = lp1.height + gap } }; if (!s) flip = false; val f = flip; (if (f) two else one).layoutParams = lp1; (if (f) one else two).layoutParams = lp2 }
    var flip by androidx.compose.runtime.mutableStateOf(false); private set
    /** 두 칸의 역할만 바꿈 (자리는 그대로) */
    fun swap() { val x = one; one = two; two = x; flip = !flip; layoutPages() }
    fun split(r: Float) { ratio = r.coerceIn(.2f, .8f); layoutPages() }
    override fun onSizeChanged(w: Int, h: Int, ow: Int, oh: Int) { super.onSizeChanged(w, h, ow, oh); post { layoutPages() } }

    // ── 덮개: 새 페이지가 그려질 때까지 앞서 본 그림을 둠 ──
    fun coverOn(t: Tab, b: Bitmap?) { if (b == null) return; coverFor = t; cover.animate().cancel(); cover.alpha = 1f; cover.shade = 0f; cover.set(b, t.name); cover.visibility = VISIBLE; val at = t; postDelayed({ if (coverFor === at) coverOff() }, 1800) }
    fun coverOff() { Ui.probe?.invoke("open"); coverFor = null; if (cover.visibility == VISIBLE) cover.animate().alpha(0f).setDuration(120).withEndAction { cover.visibility = GONE; cover.pic = null } }
    // 뒤로 · 앞으로: 누르는 순간 옮겨 가고, 그 페이지가 다 그려질 때까지만 그때의 모습을 둠. 남겨 둔 페이지면 그림이 나올 새도 없음
    private class Hop(val tab: Tab, val to: Past?, var sliding: Boolean) { var began = false; var ready = false }
    private var hop: Hop? = null; private var leave: Bitmap? = null
    fun hop(t: Tab, d: Int) {
        if (t !== Browser.cur || Browser.split != null) { hop = null; return }; val i = (t.web?.copyBackForwardList()?.currentIndex ?: return) + d; val h = Hop(t, t.past[i], busy && kind == "page"); hop = h
        if (!h.sliding) postDelayed({ if (hop === h && !h.ready) look(h) }, 160); postDelayed({ if (hop === h && !h.sliding) land(h) }, 5000)
    }
    private fun look(h: Hop) { val p = h.to; if (p == null) { if (coverFor === h.tab) coverOff(); return }; coverFor = h.tab; cover.animate().cancel(); cover.alpha = 1f; cover.shade = 0f; cover.set(p.pic, h.tab.name); cover.visibility = VISIBLE }
    private fun land(h: Hop, now: Boolean = false) { hop = null; if (coverFor !== h.tab) return; if (now) { Ui.probe?.invoke("open"); coverFor = null; cover.animate().cancel(); cover.visibility = GONE; cover.pic = null } else coverOff() }
    /** 그려짐. 읽던 자리로 내려가기 전이면 조금 더 기다림 */
    private fun arrive(h: Hop, t0: Long = android.os.SystemClock.uptimeMillis()) { if (hop !== h) return; val w = h.tab.web; val y = h.to?.y ?: 0; val ms = android.os.SystemClock.uptimeMillis() - t0; if (w != null && y > 0 && w.scrollY < y * .8f && ms < (if (h.began && h.tab.progress < 100) 900 else 300)) postDelayed({ arrive(h, t0) }, 40) else { h.ready = true; if (!h.sliding) land(h) } }
    fun began(t: Tab) { hop?.let { if (it.tab === t) it.began = true } }
    fun hopStop(t: Tab) { hop?.let { if (it.tab === t) { it.sliding = false; land(it) } } }
    private fun painted(w: PageView, f: () -> Unit) { if (WebViewFeature.isFeatureSupported(WebViewFeature.VISUAL_STATE_CALLBACK)) runCatching { WebViewCompat.postVisualStateCallback(w, 1) { f() } }.onFailure { f() } else f() }
    fun drawn(t: Tab) { hop?.let { h -> if (h.tab === t) { val w = t.web; if (w == null || t.error != null) { h.ready = true; if (!h.sliding) land(h) } else painted(w) { arrive(h) }; return } }; if (coverFor === t) t.web?.let { w -> if (WebViewFeature.isFeatureSupported(WebViewFeature.VISUAL_STATE_CALLBACK)) WebViewCompat.postVisualStateCallback(w, 1) { if (coverFor === t) coverOff() } else coverOff() } ?: coverOff() }

    // ── 그림 뜨기 ──
    fun snap(k: Float, done: (Bitmap?) -> Unit) {
        val w = one.width; val h = one.height; if (w < 2 || h < 2 || !isAttachedToWindow || busy || pages.scaleX != 1f || Browser.cur?.web == null || cover.visibility == VISIBLE) { done(null); return }; val at = IntArray(2); one.getLocationInWindow(at); val b = runCatching { Bitmap.createBitmap((w * k).toInt().coerceAtLeast(1), (h * k).toInt().coerceAtLeast(1), if (k < 1f) Bitmap.Config.RGB_565 else Bitmap.Config.ARGB_8888) }.getOrNull() ?: return done(null)
        runCatching { PixelCopy.request(a.window, Rect(at[0], at[1], at[0] + w, at[1] + h), b, { r -> App.main.post { done(if (r == PixelCopy.SUCCESS) b else null) } }, pix) }.onFailure { done(null) }
    }
    fun topColor(b: Bitmap): Int { var r = 0; var g = 0; var bl = 0; val n = 9; val y = minOf(2, b.height - 1); for (i in 0 until n) { val c = b.getPixel(b.width * (i * 2 + 1) / (n * 2), y); r += Color.red(c); g += Color.green(c); bl += Color.blue(c) }; return Color.rgb(r / n, g / n, bl / n) }
    /** 앞뒤로 갔을 때: 떠난 페이지의 그림을 그 자리에 */
    fun moved(t: Tab, v: PageView) { val l = v.copyBackForwardList(); val i = l.currentIndex; val o = t.lastIndex; if (o != i) { t.livePic?.let { t.past[o] = Past(it, t.liveY) }; t.lastIndex = i; while (t.past.size > 6) t.past.remove(t.past.keys.maxBy { abs(it - i) }) }
        // 같은 문서 안에서 옮긴 것(유튜브 같은 곳)은 새 문서가 왔다는 신호가 없음
        hop?.let { h -> if (h.tab === t && !h.began) painted(v) { if (!h.began) arrive(h) } } }

    // ── 끌기: 이전 / 다음 페이지 · 옆 탭 ──
    var busy = false; private var kind = ""; private var go: (() -> Unit)? = null; private var tabTo: Tab? = null; private var dir = 0
    /** dir: -1 이전, +1 다음. 할 것이 없으면 false (그래도 살짝 끌려오는 저항은 보임) */
    private fun prepare(k: String, d: Int) {
        if (k == "page") copyLook(); kind = k; dir = d; busy = true; now = false; anim?.cancel(); val c = Browser.cur; go = null; tabTo = null; var b: Bitmap? = null; var n = ""
        if (k == "tab") { val t = Browser.step(d); if (t != null) { b = t.pic; n = t.name; tabTo = t; go = { val p = t.pic; Browser.select(t); if (p != null && t.web != null) coverOn(t, p) } } }
        else if (c != null) { val l = c.web?.copyBackForwardList(); val i = (l?.currentIndex ?: 0) + d; val it = l?.takeIf { x -> i in 0 until x.size }?.getItemAtIndex(i); if (it != null) { b = c.past[i]?.pic; now = true; n = it.title?.ifBlank { null } ?: com.namulabs.connet.filter.Urls.pretty(it.url); go = { if (d < 0) c.back() else c.forward() } } else if (d < 0 && c.parent != null) Browser.tab(c.parent)?.let { q -> b = q.pic; n = q.name; go = { val p = q.pic; Browser.close(c, undo = true); if (p != null) coverOn(q, p) } } }
        under.set(b, n); under.visibility = if (go != null) VISIBLE else INVISIBLE; if (k == "page" && d > 0) under.bringToFront() else pages.bringToFront(); elevate(true)
    }
    private var now = false       // 손을 떼는 순간 옮겨 가도 되는가 (같은 탭의 앞뒤 페이지)
    /** 떠나는 페이지의 지금 모습: 밀려나는 동안 보여 주고, 그 아래에서 페이지는 이미 옮겨 감 */
    private fun copyLook() { leave = null; val w = one.width; val h = one.height; if (w < 2 || h < 2 || !isAttachedToWindow || cover.visibility == VISIBLE) return; val at = IntArray(2); one.getLocationInWindow(at); val b = runCatching { Bitmap.createBitmap(w / 2, h / 2, Bitmap.Config.RGB_565) }.getOrNull() ?: return; runCatching { PixelCopy.request(a.window, Rect(at[0], at[1], at[0] + w, at[1] + h), b, { r -> if (r == PixelCopy.SUCCESS) App.main.post { if (busy) leave = b } }, pix) } }
    private fun elevate(on: Boolean) { pages.elevation = if (on) 0f else 0f }
    /** x: 손가락이 움직인 거리 (오른쪽 +) */
    private fun drag(x0: Float) {
        val w = width.toFloat(); val x = if (go == null) x0 * .22f else x0.coerceIn(-w, w)
        when { kind == "tab" -> { pages.translationX = x; under.translationX = x + if (dir < 0) -w - 12 * dp else w + 12 * dp }
            dir < 0 -> { val p = maxOf(0f, x); pages.translationX = p; under.translationX = (p - w) * .25f; under.shade = .28f * (1 - p / w); under.invalidate() }
            else -> { val p = minOf(0f, x); if (go == null) pages.translationX = p else { pages.translationX = p * .25f; under.translationX = w + p; under.shade = 0f } } }
        invalidate()
    }
    override fun dispatchDraw(c: Canvas) { super.dispatchDraw(c); if (busy && kind == "page" && go != null) { val x = if (dir < 0) pages.translationX else under.translationX; if (x > 1) { val g = LinearGradient(x - 14 * dp, 0f, x, 0f, 0, 0x40000000, Shader.TileMode.CLAMP); edge.shader = g; c.drawRect(x - 14 * dp, 0f, x, height.toFloat(), edge) } } }
    private var anim: ValueAnimator? = null; private var at = 0f
    private fun settle(ok: Boolean, x0: Float) {
        val w = width.toFloat(); val yes = ok && go != null; val from = if (go == null) x0 else x0; val to = if (yes) (if (dir < 0) w + if (kind == "tab") 12 * dp else 0f else -w - if (kind == "tab") 12 * dp else 0f) else 0f; val f = go
        val pic = leave; val early = yes && now && pic != null; if (early) { coverFor = Browser.cur; cover.animate().cancel(); cover.alpha = 1f; cover.shade = 0f; cover.set(pic, ""); cover.visibility = VISIBLE; Ui.buzz(); f?.invoke() }
        val end = { leave = null; pages.translationX = 0f; under.translationX = 0f; under.visibility = INVISIBLE; under.pic = null; pages.bringToFront(); busy = false; go = null; invalidate(); if (early) hop.let { h -> if (h == null) { if (coverFor != null) coverOff() } else { h.sliding = false; if (h.ready) land(h, true) else look(h) } } }
        if (yes && !early) Ui.buzz()
        val dur = if (Ui.still || !Opts.on("motion")) 0L else (120 + 160 * abs(to - from) / w).toLong()
        anim = ValueAnimator.ofFloat(from, to).apply { duration = dur; interpolator = DecelerateInterpolator(1.8f); var gone = false; addUpdateListener { if (!gone) drag(it.animatedValue as Float) }; addListener(object : android.animation.AnimatorListenerAdapter() { override fun onAnimationCancel(x: android.animation.Animator) { gone = true; end() }; override fun onAnimationEnd(x: android.animation.Animator) { if (gone) return; end(); if (yes && !early) f?.invoke() } }); start() }
    }
    // 막대에서 옆 탭으로
    fun barDrag(x: Float) { val d = if (x > 0) -1 else 1; if (kind != "tab" || !busy || d != dir) { if (busy && kind == "tab") { pages.translationX = 0f }; prepare("tab", d) }; at = x; drag(x) }
    fun barEnd(v: Float, ok: Boolean = true) { if (!busy) return; val w = width; settle(ok && (abs(at) > w * .33f && v * at >= -200 || abs(v) > 700 * dp && v * at > 0 && abs(at) > 24 * dp), if (go == null) at else at); at = 0f }
    // 기기의 뒤로 손짓 (예측 뒤로)
    fun backStart() { prepare("page", -1); at = 0f }
    fun backMove(p: Float) { at = p * width * .55f; drag(at) }
    fun backEnd(ok: Boolean): Boolean { if (!busy) return false; val had = go != null; settle(ok, at); at = 0f; return had }

    // ── 손짓 ──
    private var overY = -1f; /** 당긴 만큼 (0..1, 1 이면 놓을 때 새로 고침) */ private fun pull(v: Float) { Ui.pull = v }
    private enum class M { PTR, PAGE, EDGE, PULL, PINCH, HOLD, EAT }
    private var m = M.PAGE; private var x0 = 0f; private var y0 = 0f; private var t0 = 0L; private var most = 0; private var moved = false; private var gap0 = 0f; private var vt: VelocityTracker? = null; var down = false; private var hx = 0f; private var hy = 0f; private var lx = 0f; private var ly = 0f; private var fx = 0f; private var fy = 0f
    private val slop = ViewConfiguration.get(a).scaledTouchSlop
    /** 지금부터 이 손가락은 우리 것: 페이지에는 취소를 보냄 */
    fun take() { if (m != M.PAGE && m != M.EDGE) return; cancelPage(); m = M.HOLD; hx = lx; hy = ly }
    private var lastEv: MotionEvent? = null
    /** 손가락 수가 맞는 취소를 보냄 (하나만 취소하면 페이지는 나머지 손가락이 아직 눌린 줄 앎) */
    private fun cancelPage() { val l = lastEv ?: return; val e = MotionEvent.obtain(l); e.action = MotionEvent.ACTION_CANCEL; super.dispatchTouchEvent(e); e.recycle() }
    fun toRoot(x: Float, y: Float): Offset { val l = IntArray(2); (Browser.cur?.web ?: this).getLocationInWindow(l); return Offset(l[0] + x, l[1] + y) }
    private fun gap(e: MotionEvent): Float { if (e.pointerCount < 2) return 0f; var s = 0f; var n = 0; for (i in 0 until e.pointerCount) for (j in i + 1 until e.pointerCount) { s += hypot(e.getX(i) - e.getX(j), e.getY(i) - e.getY(j)); n++ }; return s / n }
    private fun web(x: Float, y: Float): PageView? { val s = Browser.split?.web; if (s != null) { val f = two; if (x >= f.left && y >= f.top && x < f.right && y < f.bottom) return s }; return Browser.cur?.web }

    override fun dispatchTouchEvent(e: MotionEvent): Boolean {
        val on = Opts.on("hand.on"); val w = web(e.x, e.y); lastEv?.recycle(); lastEv = MotionEvent.obtain(e)
        when (e.actionMasked) {
            MotionEvent.ACTION_DOWN -> {
                if (busy) anim?.end(); hop?.let { if (it.began && it.tab.progress >= 60) land(it, true) }; m = M.PAGE; down = true; x0 = e.x; y0 = e.y; lx = x0; ly = y0; t0 = e.eventTime; most = 1; moved = false; vt?.recycle(); vt = VelocityTracker.obtain(); vt!!.addMovement(e); w?.over = 0f; w?.let { it.verdict = 0; it.lastX = e.x - (if (it === Browser.split?.web) two.left else one.left); it.lastY = e.y - (if (it === Browser.split?.web) two.top else one.top) }
                if (Ui.pick != null) Ui.pickAway = false; if (Browser.split != null && w != null && w.tab !== Browser.cur && e.source and InputDevice.SOURCE_MOUSE != InputDevice.SOURCE_MOUSE) { val s = w.tab; post { focusOther(s) } }
                val ew = Opts.int("hand.edge") * dp; if (on && !sysBack && e.getToolType(0) == MotionEvent.TOOL_TYPE_FINGER && Browser.split == null && ((e.x < ew && Opts.str("hand.edgeL") != "none") || (e.x > width - ew && Opts.str("hand.edgeR") != "none"))) m = M.EDGE
                super.dispatchTouchEvent(e); return true
            }
            MotionEvent.ACTION_POINTER_DOWN -> { most = maxOf(most, e.pointerCount); gap0 = gap(e); if (m == M.EDGE) m = M.PAGE; if (on && e.pointerCount == 3 && m == M.PAGE) { cancelPage(); m = M.EAT; gap0 = gap(e) } }
            MotionEvent.ACTION_MOVE -> {
                vt?.addMovement(e); lx = e.x; ly = e.y; val dx = e.x - x0; val dy = e.y - y0; if (abs(dx) + abs(dy) > slop * 1.6f) moved = true
                when (m) {
                    M.EDGE -> if (abs(dy) > slop && abs(dy) > abs(dx)) m = M.PAGE else if (abs(dx) > slop * 1.3f && (dx > 0) == (x0 < width / 2)) { val k = Opts.str(if (x0 < width / 2) "hand.edgeL" else "hand.edgeR"); cancelPage(); if (k == "back" || k == "forward") { m = M.PULL; prepare("page", if (k == "back") -1 else 1); fx = e.x } else { m = M.EAT; Ui.buzz(); Acts.run(k) }; return true }
                    M.PULL -> { val x = e.x - fx; at = if (dir < 0) abs(x) else -abs(x); drag(at); return true }
                    M.PINCH -> { val r = gap(e) / gap0; if (e.pointerCount >= 2) Ui.overDrag((1 - r) / .55f); return true }
                    M.HOLD -> { Ui.holdMove(e.x - hx, e.y - hy); return true }
                    M.EAT -> { if (e.pointerCount >= 3 && gap0 > 0 && gap(e) / gap0 < .8f && Opts.str("hand.pinch") != "none") startPinch(e); return true }
                    M.PTR -> { pull(((e.y - overY) / (96 * dp)).coerceIn(0f, 1.25f)); return true }
                    M.PAGE -> if (e.pointerCount == 1 && most == 1 && w != null && w.over > 20 * dp && w.scrollY <= 0 && dy > slop && dy > abs(dx) * 1.5f && Browser.cur?.start == false && Opts.on("pull.reload")) { overY = e.y - minOf(w.over, dy); cancelPage(); m = M.PTR; pull(((e.y - overY) / (96 * dp)).coerceIn(0f, 1.25f)); return true } else if (on && e.pointerCount == 2 && w != null && w.verdict == 1 && Opts.str("hand.pinch") != "none" && gap0 > 70 * dp && gap(e) / gap0 < .86f && w.smallest()) { cancelPage(); startPinch(e); return true }
                }
            }
            MotionEvent.ACTION_POINTER_UP -> { if (m == M.PINCH && e.pointerCount <= 2) { m = M.EAT; Ui.overEnd(); return true } }
            MotionEvent.ACTION_UP, MotionEvent.ACTION_CANCEL -> {
                down = false; Ui.shootNow(); val was = m; m = M.PAGE; vt?.addMovement(e); vt?.computeCurrentVelocity(1000); val v = vt?.xVelocity ?: 0f; val quick = e.eventTime - t0 < 320 && !moved && e.actionMasked == MotionEvent.ACTION_UP
                when (was) {
                    M.PULL -> { val f = if (dir < 0) abs(v) * (if (v * (e.x - fx) >= 0) 1 else -1) else abs(v) * (if (v * (e.x - fx) >= 0) 1 else -1); settle(e.actionMasked == MotionEvent.ACTION_UP && (abs(at) > width * .33f && f > -400 * dp || f > 800 * dp), at); at = 0f; return true }
                    M.PINCH -> { Ui.overEnd(); return true }
                    M.PTR -> { val go = Ui.pull >= 1f && e.actionMasked == MotionEvent.ACTION_UP; pull(0f); if (go) { Ui.buzz(); Browser.cur?.reload() }; return true }
                    M.HOLD -> { if (e.actionMasked == MotionEvent.ACTION_UP) Ui.holdUp() else { Ui.ring = null }; return true }
                    M.EAT -> { if (quick && most == 3) hand("hand.tap3"); return true }
                    else -> if (on && quick && most == 2 && (w == null || w.verdict != 2)) hand("hand.tap2")
                }
            }
        }
        if (m == M.PAGE || m == M.EDGE) super.dispatchTouchEvent(e)
        return true
    }
    private fun startPinch(e: MotionEvent) { m = M.PINCH; gap0 = gap(e); val k = Opts.str("hand.pinch"); if (k != "overview") { m = M.EAT; Ui.buzz(); Acts.run(k); return }; Browser.cur?.livePic?.let { p -> Browser.cur?.pic = p }; Ui.buzz() }
    private fun hand(k: String) { val a = Opts.str(k); if (a != "none") { Ui.buzz(); Acts.run(a) } }
    private fun focusOther(t: Tab) { if (t !== Browser.split) return; Browser.focusPane(t) }

    // ── 한눈에 보기로 물러나기: 페이지 전체를 카드 자리로 ──
    private val clip = Rect(); private val ol = object : ViewOutlineProvider() { override fun getOutline(v: View, o: Outline) { o.setRoundRect(0, 0, v.width, clip.height().takeIf { it > 0 } ?: v.height, rad) } }; private var rad = 0f
    /** p 0..1, 카드 자리(이 자리 기준 왼쪽 · 위 · 폭 · 높이) */
    fun toward(p: Float, x: Float, y: Float, w: Float, h: Float) {
        if (width == 0) return; if (p <= 0f) { if (pages.scaleX != 1f || pages.alpha != 1f || pages.clipToOutline) { pages.scaleX = 1f; pages.scaleY = 1f; pages.translationX = 0f; pages.translationY = 0f; pages.alpha = 1f; pages.clipToOutline = false; pages.clipBounds = null; pages.visibility = VISIBLE }; return }
        val k = 1 + (w / width - 1) * p; pages.pivotX = 0f; pages.pivotY = 0f; pages.scaleX = k; pages.scaleY = k; pages.translationX = x * p; pages.translationY = y * p; val full = height.toFloat(); val hh = (full + (h / (w / width) - full) * p).toInt(); clip.set(0, 0, width, hh.coerceIn(1, height)); rad = 14 * dp * p / k; pages.outlineProvider = ol; pages.clipToOutline = true; pages.invalidateOutline(); pages.visibility = if (p >= .999f) INVISIBLE else VISIBLE
    }
}
