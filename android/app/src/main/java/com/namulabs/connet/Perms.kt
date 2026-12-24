// 사이트 권한 묻기 · 파일 고르기에 필요한 시스템 권한
package com.namulabs.connet

import android.Manifest
import android.webkit.GeolocationPermissions
import android.webkit.PermissionRequest
import com.namulabs.connet.filter.Urls

object Perms {
    private val NAMES get() = mapOf("cam" to T("카메라", "Camera"), "mic" to T("마이크", "Microphone"), "geo" to T("내 위치", "Location"), "drm" to T("보호된 영상 재생", "Protected video"), "midi" to T("MIDI 악기", "MIDI devices"))
    fun name(k: String) = NAMES[k] ?: k
    val keys = listOf("cam", "mic", "geo", "drm", "midi")
    private val SYS = mapOf("cam" to arrayOf(Manifest.permission.CAMERA), "mic" to arrayOf(Manifest.permission.RECORD_AUDIO), "geo" to arrayOf(Manifest.permission.ACCESS_FINE_LOCATION, Manifest.permission.ACCESS_COARSE_LOCATION))
    private fun need(t: Tab, host: String, l: List<String>, req: PermissionRequest?, done: (Boolean) -> Unit) {
        val site = Urls.site("https://$host/"); val v = l.map { Sites.get(site, "perm.$it") }
        if (v.any { it == "block" } || Opts.str("perm.default") == "block" && v.any { it == null } || (t !== Browser.cur && t !== Browser.split)) { done(false); return }
        val sys = { ok: Boolean -> if (!ok) done(false) else { val s = l.flatMap { (SYS[it] ?: emptyArray()).toList() }.toTypedArray(); val a = Browser.act; if (a == null) done(false) else if (s.isEmpty()) done(true) else a.need(s) { r -> done(r); if (!r) Ui.toast(T("기기 설정에서 이 앱의 권한이 꺼져 있습니다", "The permission is off for this app in system settings")) } } }
        if (v.all { it == "allow" }) { sys(true); return }
        Ui.ask(Ask.Perm(t, host, l, req) { ok, keep -> if (keep) for (k in l) Sites.set(site, "perm.$k", if (ok) "allow" else "block", !t.hidden); sys(ok) })
    }
    fun web(t: Tab, r: PermissionRequest) {
        val host = r.origin.host.orEmpty(); val k = r.resources.mapNotNull { when (it) { PermissionRequest.RESOURCE_VIDEO_CAPTURE -> "cam"; PermissionRequest.RESOURCE_AUDIO_CAPTURE -> "mic"; PermissionRequest.RESOURCE_PROTECTED_MEDIA_ID -> "drm"; PermissionRequest.RESOURCE_MIDI_SYSEX -> "midi"; else -> null } }
        if (k.isEmpty() || host.isEmpty()) { r.deny(); return }; need(t, host, k, r) { ok -> runCatching { if (ok) r.grant(r.resources) else r.deny() } }
    }
    fun geo(t: Tab, o: String, cb: GeolocationPermissions.Callback) = need(t, Urls.host(if ("://" in o) o else "https://$o/"), listOf("geo"), null) { cb.invoke(o, it, false) }
}
