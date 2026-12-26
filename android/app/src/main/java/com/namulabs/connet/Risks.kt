// 보안 위험을 알고도 열기로 한 주소. 주소(방식 + 이름 + 포트) · 인증서 지문 · 문제의 종류가 모두 같을 때만 다시 묻지 않음
// 이 기기의 앱 자료(risks.json)에만 있고 백업되지 않음. 규칙과 시험 자료는 PC 판 Risks.cs 와 같음 (tests/risks.tsv)
package com.namulabs.connet

import androidx.compose.ui.graphics.toArgb
import android.net.http.SslCertificate
import android.net.http.SslError
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.unit.dp
import com.namulabs.connet.filter.Psl
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*
import org.json.JSONArray
import org.json.JSONObject
import java.security.MessageDigest
import java.security.cert.CertificateFactory
import java.security.cert.X509Certificate
import java.util.concurrent.ConcurrentHashMap

/** kind: 문제를 낱말로 (빈칸으로 이음). invalid 믿을 수 없는 발급자 · name 다른 주소의 것 · expired · early · other, http 는 암호화 없음 */
data class Risk(val key: String, val print: String, val kind: String, val time: Long) { val http get() = kind == "http"; val shown get() = Urls.safeIdn(key.substringAfter("://")); val host get() = Urls.host("$key/") }

/** 허용한 것 묶음. 요청을 다루는 배경 줄에서도 읽음. save 가 없으면 메모리에만 (개인 · 임시 탭) */
class Risks(private val save: ((List<Risk>) -> Unit)? = null) {
    private val m = ConcurrentHashMap<String, Risk>(); var ver by mutableIntStateOf(0); private set
    val all: List<Risk> get() = m.values.sortedByDescending { it.time }
    fun get(key: String): Risk? = m[key]
    /** 한 주소에는 하나만: 새로 허용하면 앞의 것을 갈음함 */
    fun allow(r: Risk): Boolean { if (!good(r)) return false; m[r.key] = r; if (m.size > MAX) for (x in all.drop(MAX)) m.remove(x.key); done(); return true }
    fun drop(keys: Collection<String>) = cut { it.key in keys }
    fun clear() = cut { true }
    /** 그 사이트(등록 도메인)의 것 모두: 다른 포트 · 앞 이름까지 */
    fun clearSite(site: String) = cut { Psl.site(it.host) == site }
    fun restore(l: List<Risk>) { for (r in l) if (good(r)) m.putIfAbsent(r.key, r); done() }
    fun load(s: String) { val a = JSONObject(s).optJSONArray("l") ?: return; for (i in 0 until a.length()) { val o = a.optJSONObject(i) ?: continue; val r = Risk(o.optString("a"), o.optString("p"), o.optString("k"), o.optLong("t")); if (good(r)) m.putIfAbsent(r.key, r) } }
    private fun cut(f: (Risk) -> Boolean): List<Risk> { val l = m.values.filter(f); if (l.isNotEmpty()) { l.forEach { m.remove(it.key) }; done() }; return l }
    private fun done() { ver++; save?.invoke(all) }

    companion object {
        private const val MAX = 500; private val KEY = Regex("^https?://[^/\\s@?#]{1,260}:\\d{1,5}$"); private val HEX = Regex("^[0-9A-F]{64}$"); private val KIND = Regex("^[a-z ]{1,60}$")
        /** 보통 탭에서 기억한 것 */
        val kept = Risks { l -> val s = pack(l); App.bg.execute { App.write(App.file("risks.json"), s) } }
        fun pack(l: List<Risk>) = JSONObject().put("l", JSONArray(l.map { JSONObject().put("a", it.key).put("p", it.print).put("k", it.kind).put("t", it.time) })).toString()
        fun open() { runCatching { val f = App.file("risks.json"); if (f.exists()) kept.load(f.readText()) }.onFailure { Log.w("risks $it") } }
        fun good(r: Risk) = KEY.matches(r.key) && !never(r.kind) && KIND.matches(r.kind) && if (r.key.startsWith("https:")) HEX.matches(r.print) && !r.http else r.http && r.print.isEmpty()
        /** 여는 것을 고를 수 없는 문제: 취소됨, 그리고 무엇인지 모르는 것 (WebView 는 취소된 것을 따로 알려 주지 않음) */
        fun never(kind: String) = kind.isEmpty() || kind.split(' ').any { it == "revoked" || it == "other" }
        /** https://이름:포트. 웹 주소가 아니면 빈 글 */
        fun keyOf(url: String): String { val u = if (url.startsWith("wss:", true)) "https" + url.substring(3) else if (url.startsWith("ws:", true)) "http" + url.substring(2) else url; if (!u.startsWith("http://", true) && !u.startsWith("https://", true)) return ""
            return runCatching { val x = java.net.URL(u); val p = if (x.port > 0) x.port else x.defaultPort; val h = x.host.lowercase().let { if (it.startsWith("[")) it else java.net.IDN.toASCII(it) }; if (h.isEmpty()) "" else "${x.protocol.lowercase()}://$h:$p" }.getOrDefault("") }
        /** ok 허용한 그대로 · new 처음 · cert 인증서가 다름 · kind 허용한 뒤에 다른 문제가 생김 */
        fun judge(old: Risk?, print: String, kind: String) = if (never(kind) || old == null) "new" else if (old.print != print) "cert" else if ((kind.split(' ') - old.kind.split(' ').toSet()).isNotEmpty()) "kind" else "ok"
        fun day(t: Long): String = java.text.SimpleDateFormat("yyyy-MM-dd HH:mm", java.util.Locale.US).format(java.util.Date(t))
        fun short(p: String) = if (p.length < 16) "?" else p.take(16).chunked(4).joinToString(" ") + " …"

        // ── 무엇이 문제인가 ──
        fun x509(c: SslCertificate?): X509Certificate? = runCatching { SslCertificate.saveState(c).getByteArray("x509-certificate")!!.let { CertificateFactory.getInstance("X.509").generateCertificate(it.inputStream()) as X509Certificate } }.getOrNull()
        fun printOf(c: X509Certificate) = MessageDigest.getInstance("SHA-256").digest(c.encoded).joinToString("") { "%02X".format(it) }
        /** 엔진은 가장 큰 문제 하나만 알려 주므로, 기간과 이름은 인증서에서 직접 더 봄 */
        fun kindOf(e: Int, c: X509Certificate, host: String, now: Long): String { val k = java.util.TreeSet<String>(); val early = c.notBefore.time > now; val late = c.notAfter.time < now
            when (e) { SslError.SSL_UNTRUSTED -> k.add("invalid"); SslError.SSL_IDMISMATCH -> k.add("name"); SslError.SSL_EXPIRED, SslError.SSL_DATE_INVALID -> if (!early) k.add("expired"); SslError.SSL_NOTYETVALID -> k.add("early"); else -> k.add("other") }
            if (early) k.add("early"); if (late) k.add("expired"); if (!names(c, host)) k.add("name"); return k.joinToString(" ") }
        /** 인증서에 적힌 이름(SAN)에 이 주소가 있는가. 없는 것은 엔진도 이름이 다른 것으로 봄 */
        fun names(c: X509Certificate, host: String): Boolean { val h = host.trim('[', ']').trimEnd('.').lowercase(); val ip = if (':' in h || Regex("[\\d.]+").matches(h)) runCatching { java.net.InetAddress.getByName(h) }.getOrNull() else null
            return runCatching { c.subjectAlternativeNames }.getOrNull().orEmpty().any { x -> val v = x.getOrNull(1) as? String ?: return@any false; if (x[0] == 7) ip != null && runCatching { java.net.InetAddress.getByName(v) == ip }.getOrDefault(false) else if (x[0] == 2 && ip == null) v.trimEnd('.').lowercase().let { it == h || it.startsWith("*.") && '.' in h && h.substring(h.indexOf('.')) == it.substring(1) } else false } }
        fun say(kinds: String) = kinds.split(' ').joinToString(" ") { when (it) { "invalid" -> T("믿을 수 있는 곳이 발급한 인증서가 아닙니다.", "The certificate was not issued by a trusted authority."); "name" -> T("다른 주소의 인증서입니다.", "The certificate belongs to another address."); "expired" -> T("인증서의 기간이 끝났습니다.", "The certificate has expired."); "early" -> T("인증서의 기간이 아직 시작되지 않았습니다. 이 기기의 날짜를 확인하세요.", "The certificate is not valid yet. Check this device's date."); "http" -> T("암호화하지 않는 연결입니다.", "The connection is not encrypted."); else -> T("인증서가 올바르지 않거나 취소되어 열 수 없습니다.", "The certificate is invalid or was revoked, so this page can't be opened.") } }

        /** 이번 실행에서 문제가 있던 주소 → 마지막으로 본 인증서. 엔진은 이어 둔 연결을 다시 쓸 때 알려 주지 않으므로 */
        class Bad(val key: String, val print: String, val kind: String, @Volatile var open: Long)
        val seen = ConcurrentHashMap<String, Bad>()
    }
}

/** 다른 사이트로 떠남: 이번만 연 것은 끝 */
fun Tab.left(u: String) { val o = once; if (o != null && o.host != Urls.host(u)) once = null }
/** 탭이 보는 허용: 이번만 열어 둔 것이 먼저, 다음은 기억한 것. 개인 · 임시 탭은 자기 것만 */
fun Tab.riskOf(key: String): Risk? = once?.takeIf { it.key == key } ?: allowed.get(key)
fun Tab.judge(key: String, print: String, kind: String): String = once?.takeIf { it.key == key && Risks.judge(it, print, kind) == "ok" }?.let { "ok" } ?: Risks.judge(allowed.get(key), print, kind)
/** 다른 탭이 허용해 이어 둔 연결을 엔진이 그대로 다시 쓰면 묻지 않고 열리므로, 이 탭이 허용하지 않은 주소면 보내기 전에 막음 (쉬는 연결은 5분 뒤 끊김) */
fun Tab.held(u: String): Risks.Companion.Bad? { if (Risks.seen.isEmpty() || !(u.startsWith("https:", true) || u.startsWith("wss:", true))) return null; val b = Risks.seen[Risks.keyOf(u)] ?: return null; return b.takeIf { System.currentTimeMillis() - it.open < 360_000 && judge(it.key, it.print, it.kind) != "ok" } }
/** 인증서 문제 화면 */
fun Tab.riskPage(u: String, b: Risks.Companion.Bad) {
    val why = judge(b.key, b.print, b.kind); val old = riskOf(b.key); val local = Urls.isLocal(Urls.host(u)); progress = 100; if (Urls.isWeb(u)) url = u; unsafe = null
    if (why == "ok") { if (once?.key == b.key) once = null; allowed.drop(listOf(b.key)); error = PageError("ssl", u, Risks.say(b.kind) + " " + T("이 사이트는 안전한 연결로만 열도록 정해져 있어, 엔진이 예외를 받아 주지 않습니다.", "This site must always be opened over a secure connection, so the engine accepts no exception.")); return }
    if (Risks.never(b.kind)) { error = PageError("ssl", u, Risks.say(b.kind)); return }
    val hint = when (why) { "cert" -> T("허용한 인증서  ${Risks.short(old!!.print)}  (${Risks.day(old.time)})\n지금 인증서  ${Risks.short(b.print)}\n기기를 초기화했거나 인증서를 새로 만들었다면 정상입니다. 그런 적이 없다면 누군가 연결을 가로채고 있을 수 있으니 열지 마세요.", "Allowed certificate  ${Risks.short(old.print)}  (${Risks.day(old.time)})\nCertificate now  ${Risks.short(b.print)}\nThis is normal if the device was reset or got a new certificate. If not, someone may be intercepting the connection: don't open it.")
        else -> (if (local) T("공유기나 NAS 처럼 내 네트워크에 있는 기기는 스스로 만든 인증서를 써서 이렇게 보이곤 합니다. 내 기기가 맞을 때만 여세요.", "Devices on your own network, such as a router or NAS, often use a certificate they made themselves. Open it only if this is your device.") else T("누군가 연결을 가로채고 있을 수 있습니다. 비밀번호나 카드 번호를 넣지 마세요.", "Someone may be intercepting the connection. Don't enter passwords or card numbers.")) + "\n" + T("인증서 지문  ", "Certificate fingerprint  ") + Risks.short(b.print) }
    fun pass(keep: Boolean) { val r = Risk(b.key, b.print, b.kind, System.currentTimeMillis()); if (keep) allowed.allow(r) else once = r; error = null; web?.go(u) ?: load(u) }
    error = PageError("ssl", u, Risks.say(b.kind) + "\n" + hint, go = { pass(false) }, keep = { pass(true) }, title = when (why) { "cert" -> T("전에 허용한 인증서와 다릅니다", "Not the certificate you allowed before"); "kind" -> T("허용한 뒤에 다른 문제가 생겼습니다", "A new problem since you allowed this page"); else -> null })
}
/** 암호화 없는 주소: 'https 를 해 보았고 안 되는 곳' 이면서 먼저 시도 설정이거나 허용한 곳 */
fun Tab.plain(u: String, https: String) = Urls.host(u) in Browser.plainOk && (https == "try" || judge(Risks.keyOf(u), "", "http") == "ok")
/** 영구적으로 신뢰한 주소로 열렸는가. 이번만 연 것과 개인 · 임시 탭의 것은 아님 (Tab.trusted 는 다른 뜻: 막지 않는 페이지) */
val Tab.riskKept get() = unsafe != null && unsafe !== once && !hidden && aim.isEmpty()
/** 주소 옆에 표시를 보일 때인가 (가려는 주소를 보여 주는 동안에는 앞 페이지의 표시를 거둠) */
val Tab.riskMark get() = unsafe != null && aim.isEmpty()
/** 신뢰하는 사이트의 주황: 어느 테마에서든 막대 위에서 읽히게 밝기를 맞춤 */
val com.namulabs.theme.Look.trust: androidx.compose.ui.graphics.Color get() {
    fun orange(l: Double): Int { val q = (1 - kotlin.math.abs(2 * l - 1)) * .95; val x = q * 26 / 60; val m = l - q / 2
        fun c(v: Double) = Math.round((v + m) * 255).toInt().coerceIn(0, 255)
        return c(q) shl 16 or (c(x) shl 8) or c(0.0) }
    val on = listOf(surface, surface2, window).map { it.toArgb() and 0xFFFFFF }; var l = if (dark) .62 else .46; while (l > .1 && l < .95) { val c = orange(l); if (on.all { com.namulabs.theme.Clr.contrast(c, it) >= 4.5 }) return androidx.compose.ui.graphics.Color(0xFF000000.toInt() or c); l += if (dark) .01 else -.01 }; return text
}
fun Tab.warnAgain() { val r = unsafe ?: return; if (once?.key == r.key) once = null; allowed.drop(listOf(r.key)); unsafe = null; Risks.seen[r.key]?.let { riskPage(url, it) } ?: load(url) }

@Composable
fun RisksPage() {
    val l = LocalLook.current; var q by remember { mutableStateOf("") }; val sel = remember { mutableStateListOf<String>() }; val s = Risks.kept; val v = s.ver
    val list = remember(v, q) { s.all.filter { q.isBlank() || it.shown.contains(q.trim(), true) || it.key.contains(q.trim(), true) } }; val picked = list.filter { it.key in sel }
    fun del(l: List<Risk>) { val g = s.drop(l.map { it.key }); sel.clear(); Browser.push(T("${g.size}곳을 지웠습니다. 다음에 열 때 다시 경고합니다", "Removed ${g.size}. You'll be warned again next time")) { s.restore(g) } }
    Frame(T("신뢰하는 사이트 목록", "Trusted sites"), q, { q = it }, T("사이트 찾기", "Find a site"), {
        if (list.isNotEmpty() && q.isBlank()) IconBtn(Icons.Outlined.DeleteSweep, T("모두 지우기", "Delete all")) { Ui.ask(Ask.Yes(null, T("신뢰하는 사이트를 모두 지울까요?", "Remove all trusted sites?"), T("다음에 열 때 다시 경고합니다.", "You will be warned again next time."), T("모두 지우기", "Delete all"), true) { if (it) del(s.all) }) }
    }) {
        item { Sub(T("경고 화면에서 ‘이 사이트를 영구적으로 신뢰함’ 을 고른 주소입니다. 확인된 사이트라는 뜻은 아닙니다. 그때의 인증서와 문제에만 적용되고, 달라지면 다시 알립니다.", "Addresses where you chose \"Always trust this site\". It does not mean the site was verified. It covers only the certificate and problem of that moment; you are warned again when they change."), Modifier.padding(12.dp)) }
        if (picked.isNotEmpty()) item("sel") { FlowRow(Modifier.padding(horizontal = 12.dp, vertical = 8.dp), Arrangement.spacedBy(7.dp), Arrangement.spacedBy(7.dp)) { Chip(T("${picked.size}개 지우기", "Delete ${picked.size}"), Icons.Outlined.DeleteOutline) { del(picked) }; Chip(T("고르기 풀기", "Clear selection"), Icons.Outlined.Close) { sel.clear() } } }
        if (list.isEmpty()) item { NowEmpty(if (q.isNotBlank()) T("찾는 것이 없습니다.", "Nothing found.") else T("신뢰하는 사이트가 없습니다.", "No trusted sites.")) }
        items(list, key = { it.key }) { r -> val y = r.key in sel; Row1(r.shown, Risks.say(r.kind) + "\n" + Risks.day(r.time) + (if (r.http) "" else "  ·  " + T("지문 ", "Fingerprint ") + Risks.short(r.print)), lead = { if (y) Icon(Icons.Outlined.CheckCircle, T("골랐음", "Selected"), Modifier.size(22.dp), tint = l.accent) else Icon(Icons.Outlined.Person, T("신뢰하는 사이트", "Trusted site"), Modifier.size(22.dp), tint = l.trust) }, end = { IconBtn(Icons.Outlined.Delete, T("지우고 다시 경고하기", "Remove and warn again") + ": " + r.shown, size = 42.dp, tint = l.sub) { del(listOf(r)) } }) { if (!sel.remove(r.key)) sel.add(r.key) } }
        item("note") { Sub(T("이 기기에만 있습니다. 쿠키와 사이트 자료를 지우면 함께 지워지고, 개인 탭과 임시 탭에서 고른 것은 여기에 남지 않습니다.", "Kept on this device only. Clearing cookies and site data removes them too, and choices made in private or temporary tabs are never listed here."), Modifier.padding(horizontal = 12.dp, vertical = 14.dp)) }
    }
}
