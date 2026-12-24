// 스크립틀릿 (##+js(이름, 인자…)): 지원하는 이름 확인과 페이지에 넣을 코드. 구현은 PC 판과 같은 src/Scripts/scriptlets.js
package com.namulabs.connet.filter

object Scriptlets {
    var lib: () -> String = { "" }
    private val ALIAS = HashMap<String, String>().apply { for (x in arrayOf("set:set,set-constant", "aopr:aopr,abort-on-property-read", "aopw:aopw,abort-on-property-write", "acs:acs,acis,abort-current-script,abort-current-inline-script", "aost:aost,abort-on-stack-trace", "aeld:aeld,addeventlistener-defuser,prevent-addeventlistener",
        "nostif:nostif,no-settimeout-if,prevent-settimeout,settimeout-defuser", "nosiif:nosiif,no-setinterval-if,prevent-setinterval,setinterval-defuser", "norafif:norafif,no-requestanimationframe-if,prevent-requestanimationframe", "nanostb:nano-stb,nano-settimeout-booster,adjust-settimeout", "nanosib:nano-sib,nano-setinterval-booster,adjust-setinterval",
        "nofetch:no-fetch-if,prevent-fetch", "noxhr:no-xhr-if,prevent-xhr", "nowoif:nowoif,window.open-defuser,no-window-open-if,prevent-window-open,window-open-defuser", "ra:ra,remove-attr", "rc:rc,remove-class", "rmnt:rmnt,remove-node-text", "rpnt:rpnt,replace-node-text", "jsonprune:json-prune", "jsonprunefetch:json-prune-fetch-response", "jsonprunexhr:json-prune-xhr-response",
        "setcookie:set-cookie", "setls:set-local-storage-item", "setss:set-session-storage-item", "rmcookie:remove-cookie,cookie-remover", "noeval:noeval,silent-noeval,prevent-eval", "noevalif:noeval-if,prevent-eval-if", "refresh:refresh-defuser,prevent-refresh", "href:href-sanitizer", "setattr:set-attr", "closewin:close-window,window-close-if", "nowebrtc:nowebrtc,prevent-rtc",
        "nobab:nobab,prevent-bab", "nofab:nofab,fuckadblock.js-3.2.0,prevent-fab-3.2.0", "popads:popads.net,popads-dummy,popads,prevent-popads-net", "nntl:disable-newtab-links", "aell:aell,addeventlistener-logger", "webrtcif:webrtc-if", "overlay:overlay-buster,remove-overlay")) { val v = x.substringBefore(':'); for (n in x.substringAfter(':').split(',')) put(n, v) } }
    fun resolve(name: String): String? { val n = name.lowercase(); return ALIAS[n] ?: ALIAS[n.removeSuffix(".js")] }
    fun supported(call: String, trusted: Boolean): Boolean { val a = args(call); if (a.isEmpty()) return false; val n = resolve(a[0]) ?: return false; return trusted || n != "rpnt" }
    /** 인자 나누기: 쉼표 (\, 는 글자 쉼표), 따옴표로 감싼 인자 */
    fun args(s: String): List<String> {
        val l = ArrayList<String>(); var i = 0; val n = s.length
        while (i <= n) {
            while (i < n && s[i] == ' ') i++
            if (i < n && s[i] in "'\"`") { val q = s[i]; var e = i + 1; while (e < n && s[e] != q) e += if (s[e] == '\\') 2 else 1; var z = e + 1; while (z < n && s[z] == ' ') z++
                if (e < n && (z >= n || s[z] == ',')) { l.add(s.substring(i + 1, e).replace("\\$q", q.toString())); i = z + 1; if (z >= n) break; continue } }
            val sb = StringBuilder(); while (i < n && s[i] != ',') { if (s[i] == '\\' && i + 1 < n && s[i + 1] == ',') i++; sb.append(s[i++]) }
            l.add(sb.toString().trim()); if (i >= n) break; i++
        }
        while (l.isNotEmpty() && l.last().isEmpty()) l.removeAt(l.size - 1); return l
    }
    fun json(s: String): String { val b = StringBuilder("\""); for (c in s) when { c == '"' || c == '\\' -> b.append('\\').append(c); c < ' ' || c == '\u2028' || c == '\u2029' || c == '<' -> b.append("\\u%04x".format(c.code)); else -> b.append(c) }; return b.append('"').toString() }
    /** 문서가 시작될 때 페이지에서 돌릴 코드. 쓸 것이 없으면 null */
    fun code(calls: List<String>): String? {
        val l = calls.mapNotNull { c -> val a = args(c); val n = a.firstOrNull()?.let(::resolve) ?: return@mapNotNull null; "[" + json(n) + ",[" + a.drop(1).joinToString(",") { json(it) } + "]]" }
        return if (l.isEmpty()) null else lib().replace("/*CALLS*/[]", "[" + l.joinToString(",") + "]")
    }
}
