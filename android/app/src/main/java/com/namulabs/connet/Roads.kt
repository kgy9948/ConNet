// 브라우저만의 접속 길: 암호화 DNS 와 우회 (PC 판 src/Net/Roads.cs 와 같은 약속). 고르기 전에는 아무것도 돌지 않음.
// Android 의 WebView 는 켠 채로 바꿀 수 있어 페이지를 모두 다시 읽지 않아도 됨. 길이 멈추면 보통 길로 새지 않고 오류가 남
package com.namulabs.connet

import androidx.webkit.ProxyConfig
import androidx.webkit.ProxyController
import androidx.webkit.WebViewFeature
import com.namulabs.connet.filter.Psl
import com.namulabs.connet.filter.Urls
import com.namulabs.connet.net.*
import org.json.JSONObject

object Roads {
    var relay: Relay? = null; private set; private var dns = ""; private val once: MutableSet<String> = java.util.concurrent.ConcurrentHashMap.newKeySet(); var fake: ((String, Int) -> java.net.InetSocketAddress?)? = null
    val can by lazy { WebViewFeature.isFeatureSupported(WebViewFeature.PROXY_OVERRIDE) }; private val file get() = App.file("ways.json")
    fun server(): DnsServer? = Opts.str("net.dns").let { if (it == "own") Doh.own(Opts.str("net.dnsown")) else Doh.KNOWN.find { x -> x.id == it } }
    private fun wayOf(host: String): String? { val s = Psl.site(host); if (s in once) return "auto"; val v = Sites.get(s, "way"); return if (v != null) v.takeIf { it != "off" } else if (Opts.on("net.way")) "auto" else null }
    val want get() = can && (Opts.str("net.dns") != "off" || Opts.on("net.way") || once.isNotEmpty() || Sites.all().any { it.value["way"].let { w -> w != null && w != "off" } })
    val on get() = relay?.on == true; fun why(h: String) = relay?.why(h); fun detours(h: String) = on && wayOf(h) != null
    /** 새 길이 자리 잡는 중. 그동안 여는 페이지는 기다림: 켜자마자 연 첫 페이지가 보통 길로 새지 않게 */
    var pending = false; private set; private val queue = ArrayList<() -> Unit>(); fun run(f: () -> Unit) { if (pending) queue.add(f) else f() }
    private fun settled() { pending = false; val l = queue.toList(); queue.clear(); l.forEach { it() } }
    /** 설정에 맞춤. done 은 엔진이 새 길을 쓰기 시작한 뒤에 */
    fun apply(done: () -> Unit = {}) {
        if (!can) { done(); return }; if (!want) { val r = relay; relay = null; dns = ""; if (r != null) { pending = true; ProxyController.getInstance().clearProxyOverride({ it.run() }) { App.main.post { r.stop(); settled(); done() } } } else done(); return }
        var r = relay; val fresh = r == null; if (r == null) { r = Relay(); r.bypass = ::wayOf; r.fake = { h, p -> fake?.invoke(h, p) }; runCatching { val j = JSONObject(file.readText()); for (k in j.keys()) r.book[k] = j.getString(k) }; r.changed = ::keep; relay = r }
        val k = Opts.str("net.dns") + "|" + Opts.str("net.dnsown"); if (k != dns) { dns = k; r.names = if (Opts.str("net.dns") == "off") null else Doh(server() ?: DnsServer("own", "", "", "/", emptyList())) }      // 잘못 적은 서버면 보통 DNS 로 새지 않고 오류
        if (!fresh) { done(); return }; val c = ProxyConfig.Builder().addProxyRule("socks5://127.0.0.1:${r.port}"); for (x in listOf("*.local", "*.lan", "*.home", "*.internal", "*.ts.net", "*.test", "10.*", "192.168.*", "172.16.0.0/12", "169.254.*", "100.64.0.0/10")) c.addBypassRule(x); c.bypassSimpleHostnames(); pending = true; ProxyController.getInstance().setProxyOverride(c.build(), { it.run() }) { App.main.post { settled(); done() } }
    }
    /** 사용자가 고른 사이트의 것만 남김 */
    private fun keep() { val r = relay ?: return; val j = JSONObject(); for ((h, w) in r.book) if (Sites.get(Psl.site(h), "way") != null) j.put(h, w); App.bg.execute { runCatching { App.write(file, j.toString()) } } }
    fun detour(t: Tab, u: String) { val s = Psl.site(Urls.host(u)); if (t.hidden) once.add(s) else Sites.set(s, "way", "auto"); relay?.book?.remove(Urls.host(u)); t.error = null; apply { t.load(u, how = "link") } }
    fun choose(then: () -> Unit) { val d = SETS.first { it.key == "net.dns" }; Ui.ask(Ask.Pick(null, d.name, d.desc, d.pick.map { it.first to T(it.second, it.third) }) { k -> if (k != null) { Opts.set("net.dns", k); then() } }) }
    fun site(s: String, on: Boolean) { Sites.set(s, "way", if (on) "auto" else if (Opts.on("net.way")) "off" else null); once.remove(s); apply() }
    /** 오류 화면의 제목 · 까닭. 우리 길 때문이 아니면 null */
    fun said(u: String, detail: String): Pair<String, String>? { val h = Urls.host(u); return when {
        on && why(h) == "dns" -> T("암호화 DNS 서버가 대답하지 않습니다", "The encrypted DNS server does not answer") to T("보통 DNS 로 몰래 바꾸지 않고 멈췄습니다. 다른 서버를 고르거나 잠시 뒤에 다시 시도하세요.", "ConNet stopped instead of quietly using normal DNS. Choose another server, or try again in a moment.")
        on && why(h) == "blocked" -> T("고른 DNS 서버가 이 주소를 막았습니다", "The DNS server you chose blocks this address") to T("광고나 위험한 사이트로 등록된 이름입니다.", "The name is listed as advertising or dangerous.")
        on && why(h) == "none" -> T("이 주소를 찾을 수 없습니다", "Address not found") to T("주소를 잘못 적었거나 없어진 사이트일 수 있습니다.", "It may be mistyped, or the site is gone.")
        detours(h) && why(h) == "cut" -> T("우회해도 열리지 않았습니다", "The bypass did not help") to T("아는 방법을 모두 써 보았지만 연결이 끊겼습니다. 사이트가 꺼져 있거나 주소 자체가 막혔을 수 있습니다.", "Every known way was tried and the connection was cut. The site may be down, or its address itself may be blocked.")
        offer(u, detail) -> T("연결이 중간에 끊겼습니다", "The connection was cut off") to T("사이트 이름을 보고 연결을 끊는 망에서 막힌 사이트로 보입니다. 우회하면 이름을 나누어 보내 열릴 수 있습니다. 내용은 암호화된 그대로입니다.", "This looks like a site that your network blocks by its name. The bypass sends the name in pieces, which may open it. The contents stay encrypted.")
        else -> null } }
    fun offer(u: String, detail: String): Boolean { val h = Urls.host(u); return can && u.startsWith("https:") && !Urls.isLocal(h) && !detours(h) && (detail.contains("CONNECTION_RESET") || detail.contains("CONNECTION_ABORTED") || detail.contains("EMPTY_RESPONSE") || why(h) == "cut") }
}
