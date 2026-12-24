// 소리 이어 듣기: 앱을 나가거나 화면을 꺼도 소리가 나는 탭 하나를 살려 두고, 알림 · 잠금 화면 · 이어폰 단추로 멈춤 / 재생
package com.namulabs.connet

import android.app.*
import android.content.*
import android.content.pm.ServiceInfo
import android.media.AudioManager
import android.media.MediaMetadata
import android.media.session.MediaSession
import android.media.session.PlaybackState
import android.os.Build
import android.os.IBinder
import android.os.SystemClock
import androidx.core.app.ServiceCompat
import androidx.webkit.JavaScriptReplyProxy
import org.json.JSONObject

/** 페이지 안의 소리 · 동영상 하나 (틀마다) */
class Playing(var on: Boolean, var video: Boolean, var ratio: Float, var len: Double, var pos: Double, var speed: Float, var title: String, var by: String, var back: JavaScriptReplyProxy, var at: Long, val art: String = "", val run: Boolean = on, var seenAt: Long = SystemClock.elapsedRealtime())

object Media {
    /** 앱 밖에서 소리를 이어 내는 탭 */
    var tab: Tab? = null; private set; private var ses: MediaSession? = null; private var quiet = 0L; internal var svc: MediaService? = null

    fun heard(t: Tab, m: JSONObject, back: JavaScriptReplyProxy) {
        val id = m.optString("i").take(12); if (id.isEmpty() || t.media.size > 40 && id !in t.media) return; val on = m.optInt("v") == 1; val old = t.media[id]; fun d(k: String, z: Double) = m.optDouble(k, 0.0).let { if (it.isFinite()) it.coerceIn(0.0, z) else 0.0 }
        t.media[id] = Playing(on, m.optInt("w") == 1, d("r", 20.0).toFloat(), d("l", 1e7), d("p", 1e7), d("x", 16.0).toFloat(), m.optString("n").take(200), m.optString("b").take(200), back, if (on && old?.on != true) SystemClock.elapsedRealtime() else old?.at ?: 0L, m.optString("a"), m.optInt("y") == 1)
        t.sound = t.media.values.any { it.on }; t.video = t.media.values.any { it.video }; Floats.heard(t, id, t.media[id]!!); if (t === Browser.cur || t === Floats.tab) Browser.act?.pipReady(); if (t === tab) update()
    }
    /** 이 탭의 소리를 앱 밖에서도 이어도 되는가. 유튜브는 유료 회원에게만 주는 기능이라 직접 켜야 함 */
    fun allowed(t: Tab) = if (yt(t)) ytOn else (Sites.get(t.site, "bg") ?: if (Opts.on("bg.sound")) "on" else "off") == "on"
    val why get() = T("유튜브가 유료 회원에게만 주는 기능이라 처음에는 꺼 둡니다", "Off at first: YouTube offers this to paying members only")
    fun yt(t: Tab) = Yt.isYt(t.host) || t.host == Yt.HOST
    /** 유튜브는 따로 켜고 끔. 한 번이라도 직접 정하면 돌아왔을 때 다시 묻지 않음 */
    var ytOn: Boolean get() = Sites.get("youtube.com", "bg") == "on"; set(v) { Sites.set("youtube.com", "bg", if (v) "on" else null); Opts.set("bg.asked", true) }
    fun allow(t: Tab, on: Boolean) { if (yt(t)) ytOn = on else Sites.set(t.site, "bg", if (on == Opts.on("bg.sound")) null else if (on) "on" else "off", !t.hidden) }
    /** 유튜브를 틀어 둔 채 나갔는데 꺼져 있어 멈췄음: 돌아오면 한 번 물어봄 */
    private var missed = false; private fun miss() { if (!Opts.on("bg.asked") && Browser.tabs.any { it.sound && !it.muted && yt(it) } && !ytOn) missed = true }
    private fun askOnce() { if (!missed) return; missed = false; if (Opts.on("bg.asked")) return; Ui.offer(T("앱을 나가도 이어 들을까요?", "Keep playing when you leave the app?"), T("켜기", "Turn on"), T("괜찮아요", "No thanks")) { if (it) { ytOn = true; Ui.toast(T("이제 유튜브도 백그라운드에서 이어집니다", "YouTube now keeps playing in the background")) } else Opts.set("bg.asked", true) } }
    fun say(t: Tab, k: String, v: Double = 0.0) { val s = JSONObject().put("media", k).put("v", v).toString(); (if (k == "seek" || k == "skip") listOfNotNull(Floats.play()?.takeIf { t === Floats.tab } ?: t.lead()) else t.media.values.toList()).forEach { runCatching { it.back.postMessage(s) } } }

    private fun pick(): Tab? = Browser.tabs.filter { it.web != null && it.sound && !it.muted && allowed(it) }.let { l -> l.find { it === Floats.tab } ?: l.find { it === Browser.cur } ?: l.maxByOrNull { it.lead()?.at ?: 0 } }
    /** 창이 사라졌다는 신호가 onStop 보다 먼저 올 때가 있음: 이어 낼 탭이면 페이지에 알리지 않고 기억해 둠 */
    private var held: Tab? = null
    fun keeps(t: Tab): Boolean { if (tab === t) return true; if (tab != null || Browser.act?.away != true) return false; if (pick() !== t) { miss(); return false }; held = t; return true }
    /** 앱이 화면에서 사라짐: 이어 낼 탭을 고름 (하나만). null = 모두 쉼 */
    fun leave(): Tab? {
        val h = held; held = null; val t = start(); if (h != null && h !== t) h.web?.reallyHidden(); return t
    }
    /** 홈이나 다른 앱으로 막 나가려는 때. 아직 앞에 있는 동안 서비스를 켜 두면, 기기가 바빠 onStop 이 늦게 와도 '뒤에서는 켤 수 없음' 으로 거절되지 않음 */
    fun leaving() { if (tab == null && pick() != null) start() }
    /** 화면에서 사라지지 않고 돌아옴 (공유 창 등) */
    fun stayed() { if (tab != null) back() }
    private fun start(): Tab? {
        tab?.let { return it }
        val t = pick() ?: run { if (!Ui.pip) miss(); return null }; tab = t; quiet = 0; t.web?.settings?.mediaPlaybackRequiresUserGesture = false      // 이어지는 다음 곡 · 다음 영상도 저절로 시작되게
        val c = App.ctx; ses = MediaSession(c, "ConNet").apply { setCallback(object : MediaSession.Callback() { override fun onPlay() = play(); override fun onPause() = this@Media.pause(); override fun onStop() = close(); override fun onSeekTo(p: Long) { tab?.let { say(it, "seek", p / 1000.0) } }
            override fun onCustomAction(a: String, b: android.os.Bundle?) { when (a) { "back10" -> skip(-10.0); "fwd10" -> skip(10.0); "close" -> close() } }
            // 이어폰 · 블루투스의 앞뒤 단추 = 10초
            override fun onMediaButtonEvent(i: Intent): Boolean { val e = androidx.core.content.IntentCompat.getParcelableExtra(i, Intent.EXTRA_KEY_EVENT, android.view.KeyEvent::class.java); val d = when (e?.keyCode) { android.view.KeyEvent.KEYCODE_MEDIA_NEXT, android.view.KeyEvent.KEYCODE_MEDIA_FAST_FORWARD, android.view.KeyEvent.KEYCODE_MEDIA_SKIP_FORWARD -> 10.0; android.view.KeyEvent.KEYCODE_MEDIA_PREVIOUS, android.view.KeyEvent.KEYCODE_MEDIA_REWIND, android.view.KeyEvent.KEYCODE_MEDIA_SKIP_BACKWARD -> -10.0; else -> return super.onMediaButtonEvent(i) }; if (e.action == android.view.KeyEvent.ACTION_DOWN && e.repeatCount == 0) skip(d); return true } }); setSessionActivity(open()); isActive = true }
        update(); runCatching { androidx.core.content.ContextCompat.startForegroundService(c, Intent(c, MediaService::class.java)) }.onFailure { Log.w("media $it"); end(); return null }; return t
    }
    /** 앱으로 돌아옴: 알림만 거두고 소리는 그대로 */
    fun back() { held = null; end(); askOnce() }
    fun skip(d: Double) { tab?.let { say(it, "skip", d) } }
    fun play() { tab?.let { it.playOnce = System.currentTimeMillis() + 5000; it.web?.settings?.mediaPlaybackRequiresUserGesture = false; say(it, "play") } }
    fun pause() { tab?.let { say(it, "pause") } }
    /** 닫기: 소리를 멈추고 페이지도 쉬게 */
    fun close() { val t = tab ?: return; say(t, "pause"); end(); App.main.postDelayed({ if (Browser.act?.shown != true) t.web?.reallyHidden() }, 300) }
    fun gone(t: Tab) { if (t === tab) end() }
    fun end() { tab?.let { t -> t.web?.settings?.mediaPlaybackRequiresUserGesture = Sites.eff(t.site, "autoplay", "autoplay") != "allow" }; tab = null; art = null; artOf = ""; ses?.let { it.isActive = false; it.release() }; ses = null; svc?.finish() }

    private fun open() = PendingIntent.getActivity(App.ctx, 31, Intent(App.ctx, MainActivity::class.java).setAction("com.namulabs.connet.BACK").addFlags(Intent.FLAG_ACTIVITY_NEW_TASK), PendingIntent.FLAG_IMMUTABLE)
    private fun act(a: String) = PendingIntent.getService(App.ctx, 32, Intent(App.ctx, MediaService::class.java).setAction(a), PendingIntent.FLAG_IMMUTABLE)
    private fun title(t: Tab) = if (t.hidden) T("개인 탭", "Private tab") else t.lead()?.title?.ifBlank { null } ?: t.name.removeSuffix(" - YouTube"); private fun by(t: Tab) = if (t.hidden) "" else t.lead()?.by?.ifBlank { null } ?: t.host
    // 그림: 페이지가 알려 준 앨범 그림이나 영상 그림. 개인 탭은 제목도 그림도 내보내지 않음
    private var art: android.graphics.Bitmap? = null; private var artOf = ""
    private fun picture(t: Tab) { val u = if (t.hidden) "" else t.lead()?.art.orEmpty().takeIf { it.startsWith("https://") || t.url.startsWith("http://") }.orEmpty(); if (u == artOf || u.isEmpty() && t.lead() == null) return; artOf = u; art = null; if (u.isEmpty()) return
        App.pool.execute { val b = runCatching { val c = java.net.URL(u).openConnection() as java.net.HttpURLConnection; c.connectTimeout = 8000; c.readTimeout = 8000; c.setRequestProperty("User-Agent", Agent.mobile); val o = java.io.ByteArrayOutputStream(); c.inputStream.use { s -> val x = ByteArray(16384); while (o.size() < 4_000_000) { val n = s.read(x); if (n < 0) break; o.write(x, 0, n) } }; val d = o.toByteArray(); val f = android.graphics.BitmapFactory.Options(); f.inJustDecodeBounds = true; android.graphics.BitmapFactory.decodeByteArray(d, 0, d.size, f); f.inJustDecodeBounds = false; f.inSampleSize = maxOf(1, Integer.highestOneBit(maxOf(1, maxOf(f.outWidth, f.outHeight) / 512))); android.graphics.BitmapFactory.decodeByteArray(d, 0, d.size, f) }.getOrNull(); App.main.post { if (tab === t && artOf == u && b != null) { art = b; update() } } } }
    private fun update() {
        tab?.let(::picture)
        val t = tab ?: return; val p = t.lead(); val on = t.sound; val s = ses ?: return; val len = ((p?.len ?: 0.0) * 1000).toLong()
        s.setMetadata(MediaMetadata.Builder().putString(MediaMetadata.METADATA_KEY_TITLE, title(t)).putString(MediaMetadata.METADATA_KEY_ARTIST, by(t)).putLong(MediaMetadata.METADATA_KEY_DURATION, if (len > 0) len else -1).apply { if (!t.hidden) (art ?: t.icon)?.let { putBitmap(MediaMetadata.METADATA_KEY_ALBUM_ART, it) } }.build())
        s.setPlaybackState(PlaybackState.Builder().setActions(PlaybackState.ACTION_PLAY or PlaybackState.ACTION_PAUSE or PlaybackState.ACTION_PLAY_PAUSE or PlaybackState.ACTION_STOP or if (len > 0) PlaybackState.ACTION_SEEK_TO else 0).addCustomAction(PlaybackState.CustomAction.Builder("back10", T("10초 뒤로", "Back 10 s"), R.drawable.ic_back10).build()).addCustomAction(PlaybackState.CustomAction.Builder("fwd10", T("10초 앞으로", "Forward 10 s"), R.drawable.ic_fwd10).build()).addCustomAction(PlaybackState.CustomAction.Builder("close", T("닫기", "Close"), android.R.drawable.ic_menu_close_clear_cancel).build()).setState(if (on) PlaybackState.STATE_PLAYING else PlaybackState.STATE_PAUSED, ((p?.pos ?: 0.0) * 1000).toLong(), if (on) p?.speed ?: 1f else 0f, p?.seenAt ?: SystemClock.elapsedRealtime()).build())
        if (on) quiet = 0L else if (quiet == 0L) { val q = System.nanoTime(); quiet = q; App.main.postDelayed({ if (quiet == q && tab === t) close() }, 10 * 60_000L) }      // 10분 넘게 멈춰 있으면 놓아 줌
        svc?.show(); svc?.awake(on)
    }
    internal fun channel(c: Context) = c.getSystemService(NotificationManager::class.java).createNotificationChannel(NotificationChannel("media", T("백그라운드 재생", "Background playback"), NotificationManager.IMPORTANCE_LOW).apply { setShowBadge(false) })
    internal fun note(c: Context): Notification? {
        val t = tab ?: return null; val s = ses ?: return null; val on = t.sound; channel(c)
        fun a(i: Int, n: String, k: String) = Notification.Action.Builder(android.graphics.drawable.Icon.createWithResource(c, i), n, act(k)).build()
        return Notification.Builder(c, "media").setSmallIcon(R.drawable.ic_stat).setContentTitle(title(t)).setContentText(by(t)).setContentIntent(open()).setDeleteIntent(act("close")).setOngoing(on).setOnlyAlertOnce(true).setVisibility(Notification.VISIBILITY_PUBLIC).setCategory(Notification.CATEGORY_TRANSPORT)
            .apply { if (!t.hidden) art?.let { setLargeIcon(it) } }.addAction(a(R.drawable.ic_back10, T("10초 뒤로", "Back 10 s"), "back10")).addAction(if (on) a(android.R.drawable.ic_media_pause, T("멈춤", "Pause"), "pause") else a(android.R.drawable.ic_media_play, T("재생", "Play"), "play")).addAction(a(R.drawable.ic_fwd10, T("10초 앞으로", "Forward 10 s"), "fwd10")).addAction(a(android.R.drawable.ic_menu_close_clear_cancel, T("닫기", "Close"), "close")).setStyle(Notification.MediaStyle().setMediaSession(s.sessionToken).setShowActionsInCompactView(0, 1, 2)).build()
    }
}

class MediaService : Service() {
    private var ear: BroadcastReceiver? = null; override fun onBind(i: Intent?): IBinder? = null
    override fun onStartCommand(i: Intent?, f: Int, id: Int): Int {
        when (i?.action) { "play" -> { Media.play(); return START_NOT_STICKY }; "pause" -> { Media.pause(); return START_NOT_STICKY }; "close" -> { Media.close(); return START_NOT_STICKY }; "back10" -> { Media.skip(-10.0); return START_NOT_STICKY }; "fwd10" -> { Media.skip(10.0); return START_NOT_STICKY } }
        // 앱이 곧바로 돌아왔어도 앞에 나서겠다는 약속은 지켜야 함
        Media.channel(this); val n = Media.note(this) ?: Notification.Builder(this, "media").setSmallIcon(R.drawable.ic_stat).build(); val ok = runCatching { ServiceCompat.startForeground(this, 8, n, if (Build.VERSION.SDK_INT >= 29) ServiceInfo.FOREGROUND_SERVICE_TYPE_MEDIA_PLAYBACK else 0) }.onFailure { Log.w("media fgs $it") }.isSuccess
        if (!ok || Media.tab == null) { if (!ok) Media.close(); finish(); return START_NOT_STICKY }; Media.svc = this; awake(Media.tab?.sound == true)
        // 이어폰이 빠지면 멈춤
        if (ear == null) { ear = object : BroadcastReceiver() { override fun onReceive(c: Context, i: Intent) = Media.pause() }; registerReceiver(ear, IntentFilter(AudioManager.ACTION_AUDIO_BECOMING_NOISY)) }
        return START_NOT_STICKY
    }
    /** 소리가 나는 동안만 기기를 깨워 둠. 다음 곡으로 넘어가는 틈을 위해 멈춘 뒤 40초까지 */
    private val lock by lazy { getSystemService(android.os.PowerManager::class.java).newWakeLock(android.os.PowerManager.PARTIAL_WAKE_LOCK, "connet:media").apply { setReferenceCounted(false) } }; private val rest = Runnable { if (lock.isHeld) lock.release() }
    @android.annotation.SuppressLint("WakelockTimeout") fun awake(on: Boolean) { App.main.removeCallbacks(rest); if (on) { if (!lock.isHeld) lock.acquire() } else if (lock.isHeld) App.main.postDelayed(rest, 40_000) }
    fun show() { Media.note(this)?.let { getSystemService(NotificationManager::class.java).notify(8, it) } }
    fun finish() { App.main.removeCallbacks(rest); rest.run(); Media.svc = null; ServiceCompat.stopForeground(this, ServiceCompat.STOP_FOREGROUND_REMOVE); stopSelf() }
    override fun onTaskRemoved(i: Intent?) { Media.close() }
    override fun onDestroy() { App.main.removeCallbacks(rest); rest.run(); ear?.let { runCatching { unregisterReceiver(it) } }; ear = null; if (Media.svc === this) Media.svc = null; super.onDestroy() }
}
