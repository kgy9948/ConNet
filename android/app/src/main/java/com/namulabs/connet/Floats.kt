// 작은 창: 영상이 있는 페이지를 옮겨 놓지 않고, 페이지가 영상을 화면 가득 올리면 그 부분만 잘라 보여 줌
//  · 탭 위(앱 안): 다른 탭을 보는 동안 구석에 떠 있음   · 앱 밖: 시스템의 작은 창. 어느 쪽이든 페이지의 크기는 그대로라 돌아오면 보던 자리
package com.namulabs.connet

import android.view.MotionEvent
import android.view.View
import android.view.ViewGroup
import android.widget.FrameLayout
import androidx.compose.animation.core.*
import androidx.compose.foundation.background
import androidx.compose.foundation.clickable
import androidx.compose.foundation.gestures.*
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.geometry.Offset
import androidx.compose.ui.graphics.Color
import androidx.compose.ui.input.pointer.*
import androidx.compose.ui.platform.LocalDensity
import androidx.compose.ui.res.painterResource
import androidx.compose.ui.semantics.*
import androidx.compose.ui.unit.*
import androidx.compose.ui.viewinterop.AndroidView
import kotlinx.coroutines.Job
import kotlinx.coroutines.delay
import kotlinx.coroutines.launch
import org.json.JSONObject
import kotlin.math.sqrt

object Floats {
    var tab by mutableStateOf<Tab?>(null); private set
    /** 앱 밖으로 나가는 중이거나 나가 있음: 창 전체가 영상 */ var sys by mutableStateOf(false); private set
    /** 페이지가 영상을 가득 올렸음 */ var ready by mutableStateOf(false); private set
    var ratio by mutableFloatStateOf(16 / 9f); private set; var on by mutableStateOf(false); private set; var show by mutableStateOf(true)
    var host: FloatBox? = null; private var frame: String? = null; private var inner = false; private var barred = false; private var then: (() -> Unit)? = null; private var turn = 0
    var stageW = 0; private set; var stageH = 0; private set
    // 구석(0 왼위 1 오위 2 왼아래 3 오아래)에서 벗어난 만큼과 크기
    var corner by mutableIntStateOf(-1); var size by mutableFloatStateOf(0f); var off by mutableStateOf(Offset.Zero); private var slide: Job? = null

    fun play(): Playing? = tab?.let { t -> frame?.let { t.media[it] } }
    private fun video(t: Tab): Map.Entry<String, Playing>? = t.media.entries.filter { it.value.ratio > 0 }.maxWithOrNull(compareBy({ it.value.run }, { it.value.at }))
    fun can(t: Tab?) = t != null && t.web != null && t.error == null && video(t) != null
    fun running(t: Tab) = if (t === tab) on else t.sound && video(t)?.value?.run == true
    /** 유튜브는 '유튜브에서도 이어 듣기'를 켠 때만 앱 밖으로 */ fun mayOut(t: Tab) = (!Media.yt(t) || Media.ytOn) && !(t === tab && barred)
    private fun none() = Ui.toast(T("띄울 영상이 없습니다. 영상을 재생한 뒤 다시 누르세요", "No video to float. Play one first"))
    private fun ask(v: Int) { val t = tab ?: return; val p = play() ?: return; runCatching { p.back.postMessage(JSONObject().put("media", "pip").put("v", v).toString()) }; if (v == 0) runCatching { t.web?.settings?.mediaPlaybackRequiresUserGesture = Sites.eff(t.site, "autoplay", "autoplay") != "allow" } }

    /** 페이지를 작은 창 자리로 옮김 */
    private fun take(t: Tab, id: String?, out: Boolean): Boolean {
        val w = t.web ?: return false; val h = host ?: return false; val s = Ui.stage ?: return false; if (tab != null) end()
        val v = id?.let { k -> t.media.entries.find { it.key == k } } ?: video(t) ?: return false; frame = v.key; ratio = shape(v.value.ratio); on = v.value.run; ready = false; show = true; off = Offset.Zero; stageW = s.width; stageH = s.height; sys = out; inner = false; turn++
        if (Browser.split === t) Browser.split = null; tab = t; if (!w.smallest()) runCatching { w.zoomBy(.02f) }; h.take(w, if (w.width > 0) w.width else s.width, if (w.height > 0) w.height else s.height); w.onResume(); t.resting = false; barred = false; w.settings.mediaPlaybackRequiresUserGesture = false; ask(if (out) 2 else 1)
        val n = turn; App.main.postDelayed({ if (turn == n && !ready) fail(null) }, 2500); Browser.act?.secure(Browser.cur?.mode == Mode.PRIVATE); return true
    }
    private fun shape(r: Float) = if (r > 0) r.coerceIn(.3f, 3.4f) else ratio
    private fun fail(why: String?) { if (Ui.pip) { ready = true; return }; val f = then != null || !sys; then = null; if (sys) say("freeze", 0.0); end(); if (f) Ui.toast(why ?: T("이 영상은 작은 창으로 띄울 수 없습니다", "This video can't be floated")) }
    private fun say(k: String, v: Double) { tab?.let { Media.say(it, k, v) } }

    /** 다른 탭 위에 띄움. 보던 탭이면 바로 앞에 보던 탭으로 옮겨 감 */
    fun inside(t: Tab?, id: String? = null) { if (t == null || !can(t)) return none(); if (t === tab) return; if (!take(t, id, false)) return none(); if (t === Browser.cur) { val to = Browser.tabs.filter { it !== t && it.mode == t.mode }.maxByOrNull { it.used }; if (to != null) Browser.select(to) else Browser.open("", mode = t.mode)?.let { it.parent = null } } else Ui.stage?.sync() }
    /** 탭을 옮기면 저절로 (설정) */
    fun follow(o: Tab) { if (Opts.on("pip.tab") && tab == null && Ui.full == null && Browser.split == null && Ui.stage?.isAttachedToWindow == true && can(o) && running(o)) take(o, null, false) }
    /** 앱 밖의 작은 창으로 */
    fun outside(t: Tab?, id: String? = null) {
        val a = Browser.act ?: return; if (!a.pipOk) return Ui.toast(T("이 기기는 앱 밖의 작은 창을 지원하지 않습니다", "This device has no picture-in-picture")); if (t == null || !can(t)) return none()
        if (Media.yt(t) && !Media.ytOn) return Ui.offer(T("유튜브를 앱 밖에서도 볼까요? '유튜브에서도 이어 듣기'가 함께 켜집니다", "Watch YouTube outside the app? This also turns on YouTube background playback"), T("켜기", "Turn on"), T("괜찮아요", "No thanks")) { if (it) { Media.ytOn = true; outside(t, id) } }
        val go = { if (!a.enterPip()) { back(0); Ui.toast(T("작은 창을 열지 못했습니다. 기기 설정에서 이 앱의 '화면 속 화면'이 켜져 있는지 확인하세요", "Couldn't open it. Check that picture-in-picture is allowed for this app in system settings")) } }
        if (Ui.full != null) { a.enterPip(); return }; if (t === tab) { leave(t); go(); return }; if (!take(t, id, true)) return none(); then = { say("freeze", 1.0); go() }
    }
    /** 앱을 나가는 순간 (홈 손짓): 기다릴 틈이 없으므로 먼저 자리를 옮기고 페이지는 뒤따라옴 */
    fun leave(t: Tab) { if (sys) return; if (t === tab) { inner = true; stageW = Ui.stage?.width ?: 0; stageH = Ui.stage?.height ?: 0; sys = true } else if (!take(t, null, true)) return; say("freeze", 1.0) }
    /** 앱으로 돌아옴: 탭 위에 떠 있던 것은 다시 탭 위로, 아니면 페이지의 제자리로 */
    fun back(wait: Long = 300) { if (!sys) return; val n = turn; val f = { if (sys && turn == n && Browser.act?.isInPictureInPictureMode != true) { say("freeze", 0.0); if (inner) { sys = false; inner = false; off = Offset.Zero } else end() } }; if (wait == 0L) f() else Ui.stage?.postDelayed(f, wait) }
    /** 끝: 페이지를 원래 자리로 */
    fun end(pause: Boolean = false) { val t = tab ?: return; if (pause) say("pause", 0.0); ask(0); gone(t); t.used = System.currentTimeMillis(); Ui.stage?.sync() }
    fun gone(t: Tab) { if (t !== tab) return; turn++; host?.removeAllViews(); tab = null; frame = null; sys = false; inner = false; ready = false; then = null; Browser.act?.let { it.secure(Browser.cur?.mode == Mode.PRIVATE); it.pipReady() } }

    // ── 페이지에서 오는 신호 ──
    fun told(t: Tab, m: JSONObject) { if (t !== tab) return; if (m.optInt("v") == 1) { if (m.optBoolean("no")) { barred = true; Browser.act?.pipReady() }; val f = then; then = null; ready = true; f?.let { Ui.stage?.post(it) } } else if (!ready) fail(if (m.optBoolean("no")) T("이 사이트가 이 영상을 작은 창으로 앱 밖에 띄우지 못하게 했습니다. 탭 위에는 띄울 수 있습니다", "This site doesn't allow this video outside the app. It can still float over tabs") else null) }
    fun heard(t: Tab, id: String, p: Playing) { if (t !== tab) return; if (frame == null && p.ratio > 0) { frame = id; ask(1) }; if (id == frame) { if (p.ratio > 0) ratio = shape(p.ratio); on = p.run } }
    /** 다음 영상으로 문서가 바뀜: 새 문서의 영상을 다시 가득 올릴 때까지 검은 화면 */
    fun fresh(t: Tab) { if (t !== tab) return; frame = null; ready = false; on = false; turn++; val n = turn; App.main.postDelayed({ if (turn == n && tab === t) ready = true }, 8000) }
    fun toggle() { val t = tab ?: Ui.full?.tab ?: return; if (if (t === tab) on else t.sound) Media.say(t, "pause") else { t.playOnce = System.currentTimeMillis() + 5000; t.web?.settings?.mediaPlaybackRequiresUserGesture = false; Media.say(t, "play") } }
    fun skip(d: Double) { Media.say(tab ?: Ui.full?.tab ?: return, "skip", d) }

    // ── 자리 ──
    fun load() { if (corner < 0) { corner = Opts.int("pip.corner"); size = Opts.num("pip.size").toFloat() } }
    fun drag(d: Offset) { slide?.cancel(); off += d }
    fun zoom(z: Float, min: Float, max: Float) { size = (size.coerceIn(min, max) * z).coerceIn(min, max) }
    /** 놓음: 가던 쪽의 구석으로 */
    fun settle(at: (Int) -> Offset, v: Offset, mid: Offset) { val now = at(corner) + off; val to = (0..3).minBy { (at(it) + mid - (now + mid + v * .16f)).getDistance() }; off = now - at(to); if (to != corner) Ui.buzz(); corner = to; Opts.set("pip.corner", to.toDouble()); if (size.toInt() != Opts.int("pip.size")) Opts.set("pip.size", size.toInt().toDouble())
        slide?.cancel(); val o = off; if (Ui.still || !Opts.on("motion")) off = Offset.Zero else slide = Ui.scope?.launch { animate(1f, 0f, 0f, spring(.86f, 420f)) { k, _ -> off = o * k } } }
}

/** 페이지의 크기를 그대로 둔 채, 가운데에 비율대로 놓인 영상만 이 칸에 맞춰 보임 */
class FloatBox(c: android.content.Context) : FrameLayout(c) {
    private var fw = 0; private var fh = 0; init { setBackgroundColor(-0x1000000); clipChildren = true; importantForAccessibility = IMPORTANT_FOR_ACCESSIBILITY_NO_HIDE_DESCENDANTS; descendantFocusability = FOCUS_BLOCK_DESCENDANTS }
    fun take(v: View, w: Int, h: Int) { fw = maxOf(w, 1); fh = maxOf(h, 1); (v.parent as? ViewGroup)?.removeView(v); addView(v, LayoutParams(fw, fh)) }
    override fun onViewRemoved(v: View) { super.onViewRemoved(v); v.scaleX = 1f; v.scaleY = 1f; v.translationX = 0f; v.translationY = 0f }
    override fun onMeasure(w: Int, h: Int) { setMeasuredDimension(MeasureSpec.getSize(w), MeasureSpec.getSize(h)); getChildAt(0)?.measure(MeasureSpec.makeMeasureSpec(fw, MeasureSpec.EXACTLY), MeasureSpec.makeMeasureSpec(fh, MeasureSpec.EXACTLY)) }
    override fun onLayout(ch: Boolean, l: Int, t: Int, r: Int, b: Int) { getChildAt(0)?.layout(0, 0, fw, fh); fit() }
    fun fit() { val c = getChildAt(0) ?: return; if (width == 0 || height == 0) return; val r = Floats.ratio; val vw = minOf(fw.toFloat(), fh * r); val vh = vw / r; val k = minOf(width / vw, height / vh); c.pivotX = 0f; c.pivotY = 0f; c.scaleX = k; c.scaleY = k; c.translationX = (width - fw * k) / 2; c.translationY = (height - fh * k) / 2 }
    override fun dispatchTouchEvent(e: MotionEvent) = false
}

@Composable
fun FloatView(left: Dp, top: Dp, right: Dp, bottom: Dp) {
    val t = Floats.tab; val sys = Floats.sys; val d = LocalDensity.current; remember { Floats.load() }
    BoxWithConstraints(if (t == null || sys) Modifier.fillMaxSize() else Modifier.fillMaxSize().padding(left, top, right, bottom)) {
        val q = d.density; val w0 = constraints.maxWidth.toFloat(); val h0 = constraints.maxHeight.toFloat(); val m = 10 * q; val k = sqrt(Floats.ratio); val max = (minOf((w0 - 2 * m) / k, h0 * .72f * k) / q).coerceAtLeast(60f); val min = minOf(118f, max)
        val s = Floats.size.coerceIn(min, max) * q; val w = s * k; val h = s / k; val at = { c: Int -> Offset(if (c % 2 == 0) m else w0 - w - m, if (c < 2) m else h0 - h - m) }
        val put by rememberUpdatedState(at); val mid by rememberUpdatedState(Offset(w / 2, h / 2)); val lo by rememberUpdatedState(min); val hi by rememberUpdatedState(max); val round = RoundedCornerShape(12.dp)
        Box(when { t == null -> Modifier.size(0.dp); sys -> Modifier.fillMaxSize().background(Color.Black); else -> Modifier.offset { (at(Floats.corner.coerceAtLeast(0)) + Floats.off).let { IntOffset(it.x.toInt(), it.y.toInt()) } }.size((w / q).dp, (h / q).dp).shadow(12.dp, round).clip(round).background(Color.Black).semantics { contentDescription = T("탭 위의 영상: ", "Floating video: ") + if (t.hidden) T("개인 탭", "Private tab") else t.name; customActions = listOf(CustomAccessibilityAction(T("다른 구석으로 옮기기", "Move to another corner")) { Floats.corner = (Floats.corner + 1) % 4; true }) }
            .pointerInput(Unit) { awaitEachGesture {
                val a = awaitFirstDown(false); val free = !a.isConsumed; var sum = Offset.Zero; var moved = false; var two = false; val v = Speed(); v.add(a.uptimeMillis, sum)
                do { val e = awaitPointerEvent(); val n = e.changes.count { it.pressed }; val p = e.calculatePan(); if (n >= 2) { two = true; val z = e.calculateZoom(); if (z != 1f) Floats.zoom(z, lo, hi) }; sum += p; if (!moved && sum.getDistance() > viewConfiguration.touchSlop) { moved = true; Floats.drag(sum) } else if (moved) Floats.drag(p); v.add(e.changes[0].uptimeMillis, sum); if (moved || two) e.changes.forEach { it.consume() } } while (e.changes.any { it.pressed })
                if (moved || two) Floats.settle(put, if (two) Offset.Zero else v.now(), mid) else if (free) Floats.show = !Floats.show } } }) {
            AndroidView({ FloatBox(it).also { f -> Floats.host = f } }, Modifier.fillMaxSize(), update = { Floats.ratio; it.requestLayout() })
            if (t != null && !Floats.ready) Box(Modifier.fillMaxSize().background(Color.Black))
            if (t != null && !sys) {
                LaunchedEffect(Floats.show, Floats.on, Floats.ready) { if (Floats.show && Floats.on && Floats.ready) { delay(3200); Floats.show = false } }
                if (Floats.show) Box(Modifier.fillMaxSize().background(Color.Black.copy(alpha = .38f))) { val white = Color.White; val wide = w / q >= 156 && h / q >= 96
                    IconBtn(Icons.Outlined.OpenInFull, T("탭으로 돌아가기", "Back to its tab"), Modifier.align(Alignment.TopStart), size = 42.dp, tint = white) { Browser.select(t) }
                    IconBtn(Icons.Outlined.Close, T("영상 닫기", "Close video"), Modifier.align(Alignment.TopEnd), size = 42.dp, tint = white) { Floats.end(true) }
                    Row(Modifier.align(Alignment.Center), Arrangement.spacedBy(4.dp), Alignment.CenterVertically) {
                        if (wide) Ten(R.drawable.ic_back10, T("10초 뒤로", "Back 10 s")) { Floats.skip(-10.0) }
                        IconBtn(if (Floats.on) Icons.Outlined.Pause else Icons.Outlined.PlayArrow, if (Floats.on) T("멈춤", "Pause") else T("재생", "Play"), Modifier.background(Color.Black.copy(alpha = .35f), CircleShape), size = 46.dp, tint = white) { Floats.toggle() }
                        if (wide) Ten(R.drawable.ic_fwd10, T("10초 앞으로", "Forward 10 s")) { Floats.skip(10.0) }
                    } }
            }
        }
    }
}
@Composable private fun Ten(i: Int, label: String, run: () -> Unit) = Box(Modifier.size(42.dp).clip(CircleShape).clickable(role = Role.Button, onClick = run).semantics { contentDescription = label }, Alignment.Center) { Icon(painterResource(i), null, Modifier.size(24.dp), tint = Color.White) }
