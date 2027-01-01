// 창 하나: 화면 틀 · 시스템과 주고받기(권한 · 파일 고르기 · 다른 앱에서 온 주소 · 뒤로 손짓)
package com.namulabs.connet

import android.app.PictureInPictureParams
import android.content.Intent
import android.content.pm.PackageManager
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.view.KeyEvent
import android.view.WindowManager
import androidx.activity.BackEventCompat
import androidx.activity.ComponentActivity
import androidx.activity.OnBackPressedCallback
import androidx.activity.compose.setContent
import androidx.activity.enableEdgeToEdge
import androidx.activity.result.contract.ActivityResultContracts
import androidx.compose.runtime.*
import androidx.core.view.WindowCompat
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.NowLook
import com.namulabs.theme.NowThemes
import java.io.File

class MainActivity : ComponentActivity() {
    var shown = false; private var permDone: ((Boolean) -> Unit)? = null; private var fileDone: ((Array<Uri>?) -> Unit)? = null; private var shot: Uri? = null; private var docDone: ((Uri?) -> Unit)? = null
    private val perm = registerForActivityResult(ActivityResultContracts.RequestMultiplePermissions()) { r -> permDone?.invoke(r.isEmpty() || r.values.any { it }); permDone = null }
    private val files = registerForActivityResult(ActivityResultContracts.StartActivityForResult()) { r -> val d = r.data; val l = ArrayList<Uri>(); d?.clipData?.let { c -> for (i in 0 until c.itemCount) l.add(c.getItemAt(i).uri) }; if (l.isEmpty()) d?.data?.let(l::add); if (l.isEmpty() && r.resultCode == RESULT_OK) shot?.let(l::add); shot = null; val ok = l.filter { it.scheme == "content" }; fileDone?.invoke(if (r.resultCode == RESULT_OK && ok.isNotEmpty()) ok.toTypedArray() else null); fileDone = null }
    private val doc = registerForActivityResult(ActivityResultContracts.OpenDocument()) { docDone?.invoke(it); docDone = null }
    private val role = registerForActivityResult(ActivityResultContracts.StartActivityForResult()) { roleVer++ }
    var roleVer by mutableIntStateOf(0)

    override fun onCreate(b: Bundle?) {
        super.onCreate(b); AfterUpdate.korean = { App.ko }; AfterUpdate.seen(this); enableEdgeToEdge(); if (Build.VERSION.SDK_INT >= 29) window.isNavigationBarContrastEnforced = false
        android.webkit.WebView.setWebContentsDebuggingEnabled(BuildConfig.DEBUG); Ui.dp = resources.displayMetrics.density; Ui.still = NowThemes.still(this)
        androidx.core.content.ContextCompat.registerReceiver(this, pipDo, android.content.IntentFilter("$packageName.PIP"), androidx.core.content.ContextCompat.RECEIVER_NOT_EXPORTED); Browser.attach(this); setContent { NowLook { Ui.scope = rememberCoroutineScope(); Root(this) } }
        onBackPressedDispatcher.addCallback(this, back); b?.getStringArrayList("cn.took")?.let(took::addAll); if (b == null || fresh(b, intent)) { take(intent); tookAt = android.os.SystemClock.uptimeMillis() }; note(intent); NowBoot.play(this, b, NowThemes.isDark(this))
        // 켤 때의 안내: 처음 설정 · 부팅 장면 · 물음 · 경고 화면 · 전체 화면 영상 위에는 나오지 않음
        FreeDroidWarn.korean = { App.ko }; FreeDroidWarn.attach(this, b, { warnLook(this) }, ready = { Opts.on("firstrun.done") && !NowBoot.showing && Ui.asks.isEmpty() && Ui.full == null && !Ui.pip && !Updater.open && !Ui.inputOpen && Browser.cur?.error == null })
    }
    override fun onNewIntent(i: Intent) { FreeDroidWarn.newIntent(this, i); super.onNewIntent(i); setIntent(i); if (mark(i) == took.lastOrNull() && android.os.SystemClock.uptimeMillis() - tookAt < 1000) return; take(i); note(i); tookAt = android.os.SystemClock.uptimeMillis() }
    /** 업데이트 뒤처럼 저장된 화면과 함께 다시 만들어지면서 새 링크를 받은 때: 이미 연 것인지는 저장해 둔 표시로 앎 (최근 앱에서 되돌아온 것은 새 링크가 아님) */
    private val took = ArrayList<String>(); private var tookAt = 0L; private fun note(i: Intent?) { val m = mark(i); took.remove(m); took.add(m); while (took.size > 30) took.removeAt(0) } private fun mark(i: Intent?) = i?.let { it.action + "|" + it.dataString?.let { x -> if (x.length > 300) x.take(200) + x.hashCode() else x } + "|" + (it.extras?.getCharSequence(Intent.EXTRA_TEXT)?.toString()?.take(200) ?: "") }.orEmpty()
    private fun fresh(b: Bundle, i: Intent?): Boolean = i != null && i.flags and Intent.FLAG_ACTIVITY_LAUNCHED_FROM_HISTORY == 0 && i.action != Intent.ACTION_MAIN && b.containsKey("cn.took") && mark(i) !in took
    override fun onSaveInstanceState(b: Bundle) { super.onSaveInstanceState(b); b.putStringArrayList("cn.took", took) }
    override fun onStart() { super.onStart(); shown = true; Ends.step("front"); Browser.resume() }
    override fun onStop() { shown = false; Ends.step("back"); Browser.pause(); super.onStop() }
    override fun onDestroy() { Ends.step("destroy"); Browser.detach(this); runCatching { unregisterReceiver(pipDo) }; Floats.host = null; pipWas = ""; Ui.stage = null; Ui.fullHost = null; super.onDestroy() }
    override fun onConfigurationChanged(c: android.content.res.Configuration) { super.onConfigurationChanged(c); Ui.dp = resources.displayMetrics.density; for (t in Browser.tabs) t.web?.apply(t.host) }
    /** 주소 칸에서 누른 Enter 는 뗄 때까지 주소 칸의 것: 칸이 닫힌 뒤의 되풀이와 뗌을 다른 단추나 페이지에 넘기지 않음 */
    private var boxKey = 0
    override fun dispatchKeyEvent(e: KeyEvent): Boolean {
        val go = e.keyCode == KeyEvent.KEYCODE_ENTER || e.keyCode == KeyEvent.KEYCODE_NUMPAD_ENTER || e.keyCode == KeyEvent.KEYCODE_DPAD_CENTER
        if (go && e.action == KeyEvent.ACTION_DOWN && e.repeatCount == 0) boxKey = if (Ui.inputOpen) e.keyCode else 0
        if (go && boxKey == e.keyCode && !Ui.inputOpen) { if (e.action == KeyEvent.ACTION_UP) boxKey = 0; return true }
        if (go && e.action == KeyEvent.ACTION_UP) boxKey = 0; return keyTo(e)
    }
    private fun keyTo(e: KeyEvent): Boolean = (Ui.asks.isEmpty() && Acts.key(e)) || super.dispatchKeyEvent(e)

    /** 다른 앱에서 온 것: 주소는 새 탭으로, 글은 검색으로 */
    private fun take(i: Intent?) {
        i ?: return; fun go(u: String) { val c = Browser.cur; if (c != null && c.start && c.mode == Mode.NORMAL) c.load(u) else Browser.open(u)?.fromApp = true; Ui.page = null; Ui.closeInput(); if (Ui.overOpen) Ui.overview(false)
            // 첫 실행처럼 바쁠 때 링크가 사라지지 않게: 잠시 뒤에도 빈 화면이면 한 번 더
            App.main.postDelayed({ if (Browser.cur?.start == true && Browser.undos.isEmpty() && Browser.tabs.all { it.start }) { Log.w("link from outside was lost, opening again"); Browser.cur?.load(u) } }, 1500) }
        when (i.action) {
            Intent.ACTION_VIEW -> i.dataString?.takeIf { Urls.isWeb(it) && it.length < 100_000 }?.let(::go)
            Intent.ACTION_WEB_SEARCH -> i.getStringExtra("query")?.take(2000)?.let { go(Urls.fromInput(it) ?: Search.urlFor(it)) }
            Intent.ACTION_SEND -> i.getStringExtra(Intent.EXTRA_TEXT)?.take(5000)?.let { s -> val u = Regex("https?://\\S+").find(s)?.value; go(u ?: Urls.fromInput(s) ?: Search.urlFor(s.take(500))) }
            Intent.ACTION_PROCESS_TEXT -> i.getCharSequenceExtra(Intent.EXTRA_PROCESS_TEXT)?.toString()?.take(500)?.let { go(Urls.fromInput(it) ?: Search.urlFor(it)) }
            "com.namulabs.connet.FOLLOW" -> { val id = i.getStringExtra("id").orEmpty(); val pg = i.getBooleanExtra("page", false); Follows.whenReady { Follows.get(id)?.let { f -> if (pg) Watch.open(f) else Ui.openFollow(id) } } }; "com.namulabs.connet.NEW" -> Browser.newTab(); "com.namulabs.connet.PRIVATE" -> Browser.newTab(Mode.PRIVATE); "com.namulabs.connet.TEMP" -> Browser.newTab(Mode.TEMP); "com.namulabs.connet.DOWNLOADS" -> Ui.open("downloads")
        }
    }
    fun need(p: Array<String>, done: (Boolean) -> Unit) { if (p.any { checkSelfPermission(it) == PackageManager.PERMISSION_GRANTED }) { done(true); return }; permDone = done; perm.launch(p) }
    private var asked = false
    fun askNotify() { if (Build.VERSION.SDK_INT >= 33 && !asked && checkSelfPermission(android.Manifest.permission.POST_NOTIFICATIONS) != PackageManager.PERMISSION_GRANTED) { asked = true; perm.launch(arrayOf(android.Manifest.permission.POST_NOTIFICATIONS)) }; if (Build.VERSION.SDK_INT <= 28) need(arrayOf(android.Manifest.permission.WRITE_EXTERNAL_STORAGE)) {} }
    fun pickFiles(how: String, types: List<String>, many: Boolean, done: (Array<Uri>?) -> Unit) {
        fileDone = done; val mimes = types.flatMap { it.split(',') }.map { it.trim() }.filter { it.isNotEmpty() }.map { if (it.startsWith(".")) android.webkit.MimeTypeMap.getSingleton().getMimeTypeFromExtension(it.substring(1).lowercase()) ?: "*/*" else it }.distinct()
        fun out(ext: String): Uri { val f = File(File(cacheDir, "share").apply { mkdirs() }, "p" + System.currentTimeMillis() + ext); return androidx.core.content.FileProvider.getUriForFile(this, "$packageName.files", f).also { shot = it } }
        val i = when (how) { "photo" -> Intent(android.provider.MediaStore.ACTION_IMAGE_CAPTURE).putExtra(android.provider.MediaStore.EXTRA_OUTPUT, out(".jpg")).addFlags(Intent.FLAG_GRANT_WRITE_URI_PERMISSION); "video" -> Intent(android.provider.MediaStore.ACTION_VIDEO_CAPTURE).putExtra(android.provider.MediaStore.EXTRA_OUTPUT, out(".mp4")).addFlags(Intent.FLAG_GRANT_WRITE_URI_PERMISSION)
            "gallery" -> if (Build.VERSION.SDK_INT >= 33) Intent(android.provider.MediaStore.ACTION_PICK_IMAGES).apply { if (many) putExtra(android.provider.MediaStore.EXTRA_PICK_IMAGES_MAX, 50); if (mimes.all { it.startsWith("image/") } && mimes.isNotEmpty()) type = "image/*" else if (mimes.all { it.startsWith("video/") } && mimes.isNotEmpty()) type = "video/*" } else Intent(Intent.ACTION_GET_CONTENT).setType(if (mimes.isNotEmpty() && mimes.all { it.startsWith("video/") }) "video/*" else "image/*").addCategory(Intent.CATEGORY_OPENABLE).putExtra(Intent.EXTRA_ALLOW_MULTIPLE, many)
            else -> Intent(Intent.ACTION_OPEN_DOCUMENT).setType(if (mimes.size == 1) mimes[0] else "*/*").addCategory(Intent.CATEGORY_OPENABLE).putExtra(Intent.EXTRA_ALLOW_MULTIPLE, many).apply { if (mimes.size > 1 && "*/*" !in mimes) putExtra(Intent.EXTRA_MIME_TYPES, mimes.toTypedArray()) } }
        val run = { runCatching { files.launch(i) }.onFailure { shot = null; fileDone?.invoke(null); fileDone = null; Ui.toast(T("열 수 있는 앱이 없습니다", "No app can open this")) }; Unit }
        if (how == "photo" || how == "video") need(arrayOf(android.Manifest.permission.CAMERA)) { if (it) run() else { fileDone?.invoke(null); fileDone = null } } else run()
    }
    fun openDoc(done: (Uri?) -> Unit) { docDone = done; runCatching { doc.launch(arrayOf("*/*")) }.onFailure { docDone = null } }
    fun isDefault(): Boolean = runCatching { packageManager.resolveActivity(Intent(Intent.ACTION_VIEW, Uri.parse("https://example.com")), PackageManager.MATCH_DEFAULT_ONLY)?.activityInfo?.packageName == packageName }.getOrDefault(false)
    fun askDefault() { runCatching { if (Build.VERSION.SDK_INT >= 29) { val r = getSystemService(android.app.role.RoleManager::class.java); if (r.isRoleAvailable(android.app.role.RoleManager.ROLE_BROWSER) && !r.isRoleHeld(android.app.role.RoleManager.ROLE_BROWSER)) { role.launch(r.createRequestRoleIntent(android.app.role.RoleManager.ROLE_BROWSER)); return } }; role.launch(Intent(android.provider.Settings.ACTION_MANAGE_DEFAULT_APPS_SETTINGS)) } }
    /** 개인 탭을 보는 동안은 최근 앱 화면과 화면 캡처에 남지 않음 */
    fun secure(on: Boolean) { if (on || Opts.on("shots.hide")) window.addFlags(WindowManager.LayoutParams.FLAG_SECURE) else if (Floats.tab?.mode == Mode.PRIVATE) window.addFlags(WindowManager.LayoutParams.FLAG_SECURE) else window.clearFlags(WindowManager.LayoutParams.FLAG_SECURE) }

    // ── 화면 속 화면 ──
    val pipOk by lazy { packageManager.hasSystemFeature(PackageManager.FEATURE_PICTURE_IN_PICTURE) }; private var pipWas = ""
    private val pipDo = object : android.content.BroadcastReceiver() { override fun onReceive(c: android.content.Context, i: Intent) { when (i.getStringExtra("k")) { "back" -> Floats.skip(-10.0); "fwd" -> Floats.skip(10.0); "play" -> Floats.toggle() } } }
    /** 앱을 나갈 때 작은 창이 될 영상: 전체 화면 → 탭 위에 띄운 것 → 보던 탭(설정을 켠 때) */
    private fun pipTab(): Tab? = Ui.full?.tab ?: Floats.tab ?: Browser.cur?.takeIf { Opts.on("pip.leave") && it.sound && Floats.can(it) && it.error == null }
    private fun pipAuto(t: Tab?) = t != null && pipOk && Floats.mayOut(t) && (if (t === Floats.tab) Floats.on else t.sound)
    private fun pipShape(t: Tab, auto: Boolean): PictureInPictureParams { val f = Ui.full; val r = if (t === Floats.tab) Floats.ratio else t.media.values.filter { it.ratio > 0 }.maxWithOrNull(compareBy({ it.run }, { it.at }))?.ratio ?: f?.let { it.v.width.coerceAtLeast(1) / it.v.height.coerceAtLeast(1).toFloat() } ?: (16 / 9f); val on = if (t === Floats.tab) Floats.on else t.sound
        fun act(k: String, n: Int, i: Int, s: String) = android.app.RemoteAction(android.graphics.drawable.Icon.createWithResource(this, i), s, s, android.app.PendingIntent.getBroadcast(this, n, Intent("$packageName.PIP").setPackage(packageName).putExtra("k", k), android.app.PendingIntent.FLAG_IMMUTABLE or android.app.PendingIntent.FLAG_UPDATE_CURRENT))
        return PictureInPictureParams.Builder().setAspectRatio(android.util.Rational((r.coerceIn(.42f, 2.38f) * 1000).toInt(), 1000)).setActions(listOf(act("back", 41, R.drawable.ic_back10, T("10초 뒤로", "Back 10 s")), if (on) act("play", 42, android.R.drawable.ic_media_pause, T("멈춤", "Pause")) else act("play", 42, android.R.drawable.ic_media_play, T("재생", "Play")), act("fwd", 43, R.drawable.ic_fwd10, T("10초 앞으로", "Forward 10 s"))))
            .apply { if (f == null && Floats.sys && !Ui.pip) { val w = window.decorView.width; val h = window.decorView.height; val vw = minOf(w.toFloat(), h * r).toInt(); val vh = (vw / r).toInt(); setSourceRectHint(android.graphics.Rect((w - vw) / 2, (h - vh) / 2, (w + vw) / 2, (h + vh) / 2)) }; if (Build.VERSION.SDK_INT >= 31) { setAutoEnterEnabled(auto); setSeamlessResizeEnabled(true) } }.build() }
    /** 전체 화면 동영상의 모양에 맞춰 화면을 돌리고, 나갈 때 작은 창이 될 준비 */
    fun pipReady() { val t = pipTab(); val auto = pipAuto(t); val k = if (t == null) "" else "${t.id} $auto ${Floats.sys} ${t.sound} ${Floats.on} ${Floats.ratio} ${Ui.full != null} ${t.lead()?.ratio}"
        if (pipOk && k != pipWas) { pipWas = k; runCatching { setPictureInPictureParams(if (t != null) pipShape(t, auto) else PictureInPictureParams.Builder().apply { if (Build.VERSION.SDK_INT >= 31) setAutoEnterEnabled(false) }.build()) }.onFailure { Log.w("pip $it") } }
        val r = Ui.full?.tab?.lead()?.ratio ?: 0f; val o = if (r > 1.05f && resources.configuration.smallestScreenWidthDp < 600) android.content.pm.ActivityInfo.SCREEN_ORIENTATION_SENSOR_LANDSCAPE else android.content.pm.ActivityInfo.SCREEN_ORIENTATION_UNSPECIFIED; if (!Ui.pip && requestedOrientation != o) requestedOrientation = o }
    /** 지금 작은 창으로 (단추 · 메뉴) */
    fun enterPip(): Boolean { val t = pipTab() ?: return false; if (Ui.full != null) freeze(); return runCatching { enterPictureInPictureMode(pipShape(t, false)) }.onFailure { Log.w("pip $it") }.getOrDefault(false) }
    private var frozen: Tab? = null
    /** 작은 창으로 나가는 동안 페이지의 크기와 방향을 그대로 둠 */
    private fun freeze() { val f = Ui.full ?: return; if (!pipAuto(f.tab) || frozen != null) return; frozen = f.tab; Media.say(f.tab, "freeze", 1.0); Ui.fullHost?.freeze(true) }
    private fun float() { if (Ui.full == null) pipTab()?.let { if (pipAuto(it)) Floats.leave(it) } }
    private fun thaw(wait: Long = 500) { Floats.back(); val t = frozen ?: return; Ui.stage?.postDelayed({ if (frozen === t && !isInPictureInPictureMode) { frozen = null; Ui.fullHost?.freeze(false); Ui.stage?.postDelayed({ if (frozen == null) Media.say(t, "freeze", 0.0) }, 500) } }, wait) }
    /** onPause 와 onResume 사이 */ var away = false; private set
    override fun onPause() { away = true; freeze(); if (isInPictureInPictureMode) float(); super.onPause() }
    override fun onResume() { away = false; super.onResume(); thaw(); Media.stayed(); Updater.resumed(this) }
    override fun onUserLeaveHint() { super.onUserLeaveHint(); val t = pipTab(); if (!pipAuto(t)) { Media.leaving(); return }; freeze(); float(); if (Build.VERSION.SDK_INT < 31) runCatching { enterPictureInPictureMode(pipShape(t!!, false)) } }
    override fun onPictureInPictureModeChanged(on: Boolean, c: android.content.res.Configuration) { super.onPictureInPictureModeChanged(on, c); Ui.pip = on; pipWas = ""; if (on) float() else thaw(); pipReady()
        // 작은 창을 닫음: 백그라운드 재생을 켠 사이트면 소리만 이어지고, 아니면 멈춤
        if (!on && !lifecycle.currentState.isAtLeast(androidx.lifecycle.Lifecycle.State.STARTED)) { val t = Floats.tab ?: Ui.full?.tab; if (t != null && Media.tab !== t) Media.say(t, "pause") } }

    // ── 뒤로 (예측 뒤로 손짓이면 페이지가 손을 따라 움직임) ──
    private var sliding = false
    val back = object : OnBackPressedCallback(true) {
        private fun page() = !Ui.covered && Browser.cur?.let { it.error == null && (it.web?.canBack() == true || Browser.tab(it.parent) != null) } == true && Browser.split == null
        override fun handleOnBackStarted(e: BackEventCompat) { sliding = page() && Opts.str("hand.edgeL") == "back"; if (sliding) Ui.stage?.backStart() }
        override fun handleOnBackProgressed(e: BackEventCompat) { if (sliding) Ui.stage?.backMove(e.progress) }
        override fun handleOnBackCancelled() { if (sliding) Ui.stage?.backEnd(false); sliding = false }
        override fun handleOnBackPressed() { if (sliding) { sliding = false; if (Ui.stage?.backEnd(true) == true) return }; if (Ui.back()) return; val c = Browser.cur ?: return; if (c.back()) return; if (Browser.tab(c.parent) != null) { Browser.close(c); return }; if (c.fromApp) { val x = c; moveTaskToBack(true); Browser.close(x, undo = false); return }; moveTaskToBack(true) }
    }
}
/** 안내 창의 색: 앱 테마 */
fun warnLook(c: android.content.Context): FreeDroidWarn.Look { val l = NowThemes.lookNow(c); fun a(x: androidx.compose.ui.graphics.Color) = android.graphics.Color.argb((x.alpha * 255).toInt(), (x.red * 255 + .5f).toInt(), (x.green * 255 + .5f).toInt(), (x.blue * 255 + .5f).toInt())
    return FreeDroidWarn.Look(a(l.surface), a(l.text), a(l.sub), a(l.line), a(l.accent)) }
