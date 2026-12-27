// 까다로운 사이트: 사이트 자신의 요청과 확인 도구를 건드리지 않음. 규칙과 목록은 PC 판 src/Filter/Calm.cs · src/Scripts/calm.txt 와 같음
package com.namulabs.connet.filter

import java.io.File

object Calm {
    const val URL = "https://kgy9948.github.io/ConNet/calm.txt"; /** 들어 있는 목록 · 받은 목록 (앱이 끼움) */ var source: () -> String? = { null }; var file: File? = null
    @Volatile private var list: Pair<Int, Set<String>>? = null; private val DOM = Regex("^[a-z0-9-]+(\\.[a-z0-9-]+)+$")
    /** 목록 글 → 판, 도메인들. 우리 목록이 아니면 null */
    fun read(t: String?): Pair<Int, Set<String>>? { if (t == null || t.length > 200_000 || !t.trimStart('\uFEFF').startsWith("! ConNet careful sites")) return null; val v = Regex("(?m)^! Version: (\\d{1,6})\\r?$").find(t)?.groupValues?.get(1)?.toInt() ?: return null; return v to t.lineSequence().map { it.trim().lowercase() }.filter { it.length in 4..99 && it[0] != '!' && DOM.matches(it) && Psl.site(it) == it && Psl.site("a.$it") == it }.take(2000).toSet() }
    private fun now(): Pair<Int, Set<String>> = list ?: run { val a = read(source()) ?: (0 to emptySet()); val b = runCatching { file?.takeIf { it.exists() }?.readText() }.getOrNull().let(::read); (if (b != null && b.first > a.first) b else a).also { list = it } }
    fun has(site: String) = site.isNotEmpty() && site in now().second; val all get() = now().second
    fun take(t: String): Boolean { val n = read(t) ?: return false; val f = file ?: return false; if (n.first <= now().first) return false; f.parentFile?.mkdirs(); f.writeText(t); list = null; return true }
    private val OWN = Regex("^/(akam/\\d+/|_?cdn-cgi/(challenge-platform|bm)/|_Incapsula_Resource|\\.well-known/|__zenedge/|_sec/(cp_challenge|verify)|149e9513-01fa-4fb0-aad4-566afd725d1b/|ips\\.js)", RegexOption.IGNORE_CASE)
    private val MAKERS = setOf("hcaptcha.com", "recaptcha.net", "arkoselabs.com", "funcaptcha.com", "perimeterx.net", "px-cdn.net", "px-cloud.net", "px-client.net", "captcha-delivery.com", "datadome.co", "queue-it.net", "kasada.io", "geetest.com")
    /** 막지 않을 요청인가. own = 사이트 자신의 주소로 가는 요청 */
    fun guard(url: String, host: String, own: Boolean, calm: Boolean): Boolean {
        if (own) { if (calm) return true; val i = url.indexOf('/', minOf(url.length, 8)); return i > 0 && OWN.containsMatchIn(url.substring(i)) }
        return Psl.site(host) in MAKERS || host == "challenges.cloudflare.com" || (host.endsWith("google.com") || host.endsWith("gstatic.com")) && url.contains("/recaptcha/")
    }
    private val SAID = Regex("Access Denied[\\s\\S]*(Reference\\s*#|permission to access)|사용권한이 없습니다|Pardon Our Interruption|you have been blocked|Request unsuccessful\\. Incapsula|비정상적인 (접근|접속)|접근이 (차단|제한)", RegexOption.IGNORE_CASE); private val SHORT = Regex("denied|forbidden|blocked|too many requests|차단|거부|권한", RegexOption.IGNORE_CASE)
    /** 서버가 접속 자체를 거부한 화면인가. 확인 중인 화면은 아님 */
    fun refused(code: Int, title: String, text: String, checking: Boolean): Boolean { if (checking || code !in setOf(403, 429, 503, 406, 405)) return false; val s = title + "\n" + text; return SAID.containsMatchIn(s) || (code == 403 || code == 429) && text.length < 600 && SHORT.containsMatchIn(s) }
}
