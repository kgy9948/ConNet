// 사용자 스크립트 · 스타일: 맞는 주소에서 페이지보다 먼저 돎. 앱의 기능(파일 · 다른 사이트 요청)은 주지 않음
package com.namulabs.connet

import androidx.compose.runtime.mutableStateListOf
import com.namulabs.connet.filter.Scriptlets
import org.json.JSONArray
import org.json.JSONObject

class UserScript(val id: String, val name: String, val css: Boolean, val code: String, val match: List<String>, val exclude: List<String>, val late: Boolean, val on: Boolean) { fun with(on: Boolean) = UserScript(id, name, css, code, match, exclude, late, on) }

object UserScripts {
    val list = mutableStateListOf<UserScript>(); private val f get() = App.file("scripts.json"); var changed: () -> Unit = {}
    fun load() { runCatching { if (f.exists()) { val a = JSONArray(f.readText()); for (i in 0 until a.length()) { val o = a.getJSONObject(i); list.add(parse(o.getString("code"), o.optBoolean("css"), o.optString("id")).with(o.optBoolean("on", true))) } } } }
    fun save() { val s = JSONArray(list.map { JSONObject().put("id", it.id).put("css", it.css).put("code", it.code).put("on", it.on) }).toString(); App.bg.execute { App.write(f, s) }; changed() }
    /** 머리말(@name · @match · @include · @exclude · @run-at) 읽기. 스타일은 @-moz-document 대신 같은 머리말을 씀 */
    fun parse(code: String, css: Boolean, id: String = java.util.UUID.randomUUID().toString().take(8)): UserScript {
        val m = Regex("""@([\w-]+)[ \t]+((?:[^\r\n*]|\*(?!/\s*(?:\r?\n|$)))+)""").findAll(code.substringBefore("==/User", code.take(4000))).map { it.groupValues[1] to it.groupValues[2].trim() }.toList(); fun a(k: String) = m.filter { it.first == k }.map { it.second }
        return UserScript(id, a("name").firstOrNull() ?: if (css) T("이름 없는 스타일", "Untitled style") else T("이름 없는 스크립트", "Untitled script"), css, code, (a("match") + a("include")).ifEmpty { listOf("*") }, a("exclude") + a("exclude-match"), a("run-at").firstOrNull().let { it != "document-start" }, true)
    }
    /** 주소 무늬 → 자바스크립트 정규식 글 */
    fun rx(p: String): String {
        if (p == "*" || p == "<all_urls>") return "^https?:"; if (p.length > 2 && p[0] == '/' && p.last() == '/') return p.substring(1, p.length - 1)
        val sb = StringBuilder("^"); var s = p; if (s.startsWith("*://")) { sb.append("https?://"); s = s.substring(4); if (s.startsWith("*.")) { sb.append("([^/]+\\.)?"); s = s.substring(2) } } else { val i = s.indexOf("://*."); if (i > 0) { sb.append(s.substring(0, i)).append("://([^/]+\\.)?"); s = s.substring(i + 5) } }
        for (c in s) if (c == '*') sb.append(".*") else { if (c in "\\^$.|?+()[]{}") sb.append('\\'); sb.append(c) }; return sb.append('$').toString()
    }
    fun wrap(s: UserScript): String {
        val m = JSONArray(s.match.map(::rx)); val x = JSONArray(s.exclude.map(::rx)); val test = "const u=location.href.split('#')[0],R=l=>l.some(p=>{try{return new RegExp(p).test(u)}catch(e){return false}});if(!R($m)||R($x))return;"
        if (s.css) return "(()=>{$test const c=${Scriptlets.json(s.code)};const f=()=>{const e=document.createElement('style');e.textContent=c;(document.head||document.documentElement).append(e)};document.documentElement?f():new MutationObserver((a,o)=>{if(document.documentElement){o.disconnect();f()}}).observe(document,{childList:true})})();"
        val api = "const unsafeWindow=window,GM_info={script:{name:${Scriptlets.json(s.name)}},scriptHandler:'ConNet'},GM_addStyle=c=>{const e=document.createElement('style');e.textContent=c;(document.head||document.documentElement).append(e);return e},GM_log=(...a)=>console.log(...a),K='gm:${s.id}:',GM_getValue=(k,d)=>{try{const v=localStorage.getItem(K+k);return v===null?d:JSON.parse(v)}catch(e){return d}},GM_setValue=(k,v)=>{try{localStorage.setItem(K+k,JSON.stringify(v))}catch(e){}},GM_deleteValue=k=>localStorage.removeItem(K+k),GM={info:GM_info,addStyle:async c=>GM_addStyle(c),getValue:async(k,d)=>GM_getValue(k,d),setValue:async(k,v)=>GM_setValue(k,v),deleteValue:async k=>GM_deleteValue(k)};"
        val run = "(function(){$api\n${s.code}\n}).call(window)"; return "(()=>{if(window!==window.top)return;$test const go=()=>{try{$run}catch(e){console.error(${Scriptlets.json(s.name)},e)}};${if (s.late) "document.readyState==='loading'?document.addEventListener('DOMContentLoaded',go,{once:true}):go()" else "go()"}})();"
    }
}
