// 사이트가 접속을 거부했을 때: 막던 것을 그 사이트에서만 쉬게 하고 한 번만 다시. 그래도 거부하면 해 볼 수 있는 것 (PC 판 TabRefuse.cs 와 같음)
package com.namulabs.connet

import androidx.compose.foundation.*
import androidx.compose.foundation.layout.*
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.unit.*
import com.namulabs.connet.filter.Calm
import com.namulabs.connet.filter.Psl
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*

object Refuse {
    /** 이번에 켠 동안 쉬게 한 곳 · 한 번 해 본 곳 */ val calmed: MutableSet<String> = java.util.concurrent.ConcurrentHashMap.newKeySet(); private val tried = HashSet<String>(); private var trying = ""
    class Said(val tab: Tab, val site: String, val code: Int); /** code 0 = 쉬게 했다는 알림 */ var said by mutableStateOf<Said?>(null)
    fun calm(site: String): Boolean = Sites.get(site, "calm")?.let { it == "on" } ?: (Calm.has(site) || site in calmed)
    fun early() { Browser.tabs.forEach { t -> t.web?.let(Shield::early); t.cfg = Shield.cfg(Psl.site(t.pageHost)) } }
    fun check(t: Tab, v: PageView, code: Int) {
        val u = v.url ?: return; if (!Urls.isWeb(u) || t.error != null || t.trip != null) return; val site = Psl.site(Urls.host(u))
        if (code < 400) { if (trying == site) { trying = ""; if (!t.hidden) Sites.set(site, "calm", "on"); said = Said(t, site, 0) } else if (said?.tab === t && said?.site != site) said = null; return }
        if (code !in setOf(403, 429, 503, 406, 405)) return
        v.ask("page", org.json.JSONArray(listOf("", 0, 0))) { r -> val a = r as? org.json.JSONArray ?: return@ask; if (v.dead || t.web !== v || v.url != u || !Calm.refused(code, a.optString(0), a.optString(1), a.optBoolean(2))) return@ask
            val was = calm(site); if (tried.add(site) && !was && t.cfg.on) { calmed.add(site); trying = site; early(); Log.w("refused $code: retry once"); App.main.postDelayed({ if (!v.dead && t.web === v && v.url == u && t.trip == null) t.reload() }, 600) } else { if (trying == site) { trying = ""; if (!was) calmed.remove(site) }; said = Said(t, site, code) } }
    }
    fun undo(s: Said) { calmed.remove(s.site); tried.remove(s.site); Sites.set(s.site, "calm", null); early(); said = null }
    fun ask(s: Said) { val t = s.tab; val u = t.url; Ui.ask(Ask.Pick(null, T("${s.site} 이(가) 접속을 거부했습니다", "${s.site} refused access"), T("답 번호 ${s.code}. 다른 브라우저에서도 같으면 사이트가 이 인터넷 주소를 잠시 막은 것일 수 있습니다.", "Answer ${s.code}. If other browsers get the same, the site may be blocking this internet address for a while."), listOfNotNull(if (t.cfg.on) "bare" to T("보호 기능 없이 다시 열기", "Reopen without protection") else null, "cookie" to T("이 사이트의 쿠키를 지우고 다시 (로그아웃됩니다)", "Clear this site's cookies and retry (signs you out)"), "other" to T("다른 브라우저로 열기", "Open in another browser"))) { k -> if (k != null) said = null
        when (k) { "bare" -> { Sites.set(s.site, "shield", "off", !t.hidden); t.cfg = Shield.cfg(s.site); early(); t.reload() }; "cookie" -> PageDo.clearSite(t) { t.load(u, how = "link") }; "other" -> elsewhere(u) } }) }
    private fun elsewhere(u: String) = runCatching { val a = Browser.act!!; val i = android.content.Intent(android.content.Intent.ACTION_VIEW, android.net.Uri.parse(u)); val c = android.content.Intent.createChooser(i, null); if (android.os.Build.VERSION.SDK_INT >= 24) c.putExtra(android.content.Intent.EXTRA_EXCLUDE_COMPONENTS, arrayOf(android.content.ComponentName(a, MainActivity::class.java))); a.startActivity(c) }.onFailure { Ui.toast(T("열 수 있는 앱이 없습니다", "No app can open this")) }
}

/** 페이지 위의 한 줄: 거부당했거나, 보호 기능을 쉬게 했을 때 */
@Composable
fun RefuseBar(s: Refuse.Said, m: Modifier) { val l = LocalLook.current
    Row(m.fillMaxWidth().background(l.surface).border(1.dp, l.line).padding(start = 14.dp, end = 2.dp), Arrangement.spacedBy(8.dp), Alignment.CenterVertically) {
        Icon(if (s.code > 0) Icons.Outlined.Block else Icons.Outlined.Info, null, Modifier.size(20.dp), tint = if (s.code > 0) l.danger else l.accent); Txt(if (s.code > 0) T("이 사이트가 접속을 거부했습니다", "This site refused access") else T("이 사이트에서는 보호 기능 일부를 쉬게 했습니다", "Some protection is paused on this site"), Modifier.weight(1f).padding(vertical = 10.dp), 14, lines = 3)
        NowBtn(if (s.code > 0) T("해 볼 것", "Options") else T("원래대로", "Undo"), kind = Kind.QUIET) { if (s.code > 0) Refuse.ask(s) else Refuse.undo(s) }; IconBtn(Icons.Outlined.Close, T("닫기", "Close"), size = 44.dp, tint = l.sub) { Refuse.said = null }
    }
}
