package com.namulabs.connet

import android.content.BroadcastReceiver
import android.content.Context
import android.content.Intent
import android.os.SystemClock
import android.view.InputDevice
import android.view.MotionEvent
import org.json.JSONArray
import org.json.JSONObject

/** 시험용 문: adb shell am broadcast -n …/.TestDoor --es c "명령" --es a "값" */
class TestDoor : BroadcastReceiver() {
    companion object { private var conn: android.view.inputmethod.InputConnection? = null; private var connOf: android.view.View? = null }
    override fun onReceive(c: Context, i: Intent) {
        val a = i.getStringExtra("a").orEmpty(); val r = runCatching { when (i.getStringExtra("c")) {
            "state" -> state().toString()
            "set" -> a.split('\n').map { val (k, v) = it.split('=', limit = 2); Opts.set(k, when (Opts.all[k]?.kind) { 'b' -> v == "true"; 'n' -> v.toDouble(); else -> v }) }.toString()
            // 배운 것: "주소|제목|횟수|직접(0/1)" 줄마다. 비우면 보기만. ime: 글자판인 척 (comp 조합 · done 끝 · put 넣기 · del 지우기)
            "learn" -> { val e = Search.all().map { it.url }; for (x in a.split('\n').filter { it.isNotEmpty() }) { val c = x.split('|'); for (k in c[2].toInt() downTo 1) Hist.habits.learn(c[0], c[1], c[3] == "1", System.currentTimeMillis() - k * 3600000L, e) }; JSONObject().put("w", JSONArray(Hist.habits.all.filter { it.kind == 'w' }.map { it.key })).put("s", JSONArray(Hist.habits.all.filter { it.kind == 's' }.map { it.key })).put("bars", JSONArray(Hist.habits.bars)).put("hist", Hist.size).toString() }
            // 보안 위험: 보기 · go 이번만 · keep 기억 · again 다시 경고 · mode <PRIVATE|TEMP> 주소
            "risk" -> { val t = Browser.cur!!; when (a.substringBefore(' ')) { "go" -> t.error!!.go!!(); "keep" -> t.error!!.keep!!(); "again" -> t.warnAgain(); "drop" -> Risks.kept.clear(); "clear" -> PageDo.clearSite(t) {}; "reload" -> { val f = App.file("risks.json").readText(); val r = Risks(); r.load(f); return@runCatching r.all.joinToString("\n") { it.toString() } }; "mode" -> { Browser.open(a.split(' ')[2], null, mode = Mode.valueOf(a.split(' ')[1])) } }
                JSONObject().put("e", t.error?.kind).put("title", t.error?.title).put("detail", t.error?.detail).put("keep", t.error?.keep != null).put("go", t.error?.go != null).put("unsafe", t.unsafe?.let { it.key + "|" + it.kind + "|" + if (it === t.once) "once" else if (t.hidden) "tab" else "kept" } ?: "").put("kept", JSONArray(Risks.kept.all.map { it.key + "|" + it.kind + "|" + it.print })).put("mark", if (t.riskKept) "trusted" else if (t.riskMark) "red" else "").put("af", t.web?.importantForAutofill).put("file", App.file("risks.json").exists()).toString() }
            "clearask" -> { clearAsk(); "ok" }
            "ime" -> { val v = Browser.act!!.window.decorView.findFocus(); val ic = conn?.takeIf { connOf === v } ?: v.onCreateInputConnection(android.view.inputmethod.EditorInfo())!!.also { conn = it; connOf = v }; val t = a.substringAfter(' ', ""); when (a.substringBefore(' ')) { "comp" -> t.split('|').forEach { ic.setComposingText(it, 1) }; "done" -> ic.finishComposingText(); "put" -> ic.commitText(t, 1); "del" -> ic.deleteSurroundingText(1, 0); "new" -> { conn = null } }; "ok" }
            "yes" -> { (Ui.asks.lastOrNull() as? Ask.Yes)?.let { x -> Ui.asks.remove(x); x.done(a == "1"); x.title + "|" + x.text } ?: "none" }
            "shut" -> { Browser.closeAll(a.split(',').map { Browser.tabs[it.toInt()] }); "ok" }; "stop" -> { Browser.cur!!.stop(); "ok" }
            "act" -> { Acts.run(a); "ok" }; "open" -> { Browser.open(a); "ok" }; "load" -> { Browser.cur!!.load(a); "ok" }; "sel" -> { Browser.select(Browser.tabs[a.toInt()]); "ok" }
            "js" -> { val p = goAsync(); var over = false; val end = { r: String -> if (!over) { over = true; p.resultData = r; p.finish() } }; Browser.cur!!.web!!.js(a) { end(it) }; App.main.postDelayed({ end("null") }, 8000); return }
            "many" -> { val n = a.substringBefore(' ').toInt(); val u = a.substringAfter(' '); repeat(n) { k -> App.main.postDelayed({ Browser.open("$u$k", null) }, k * 900L) }; "ok" }
            "rows" -> JSONArray(Browser.cur!!.rows().map { "${it.act} ${it.type} ${it.url}" }).toString()
            "mem" -> { val p = goAsync(); Mem.sample { p.resultData = "${Mem.app} ${Mem.pages}"; p.finish() }; return }
            "touch" -> { touch(a); "ok" }; "group" -> { val l = a.split(' ').map { Browser.tabs[it.toInt()] }; for (t in l.drop(1)) Browser.together(t, l[0]); "ok" }; "pair" -> { Browser.pair(Browser.cur!!, Browser.tabs[a.toInt()]); "ok" }; "kill" -> { Browser.cur!!.web!!.loadUrl("chrome://crash"); "ok" }
            "hello" -> { val t = Browser.cur!!; Log.w("hello [" + Shield.hello(t, a, true)?.take(300) + "] classes [" + Shield.classes(a, JSONArray(listOf(".ad-banner", "#ad1", ".adsbygoogle"))) + "] worlds ${Shield.worlds}"); "ok" }
            "bench" -> { val u = listOf("https://www.google-analytics.com/analytics.js|4", "https://s.pstatic.net/static/www/mobile/a.png|16", "https://i.ytimg.com/vi/abc/hq720.jpg?sqp=-oaymwEcCNAFEJQDSFXyq4qpAw4&rs=AOn4|16", "https://news.example.co.kr/api/v1/list?page=2&size=30|2692").map { it.split('|') }; val q = com.namulabs.connet.filter.Req(); val e = Lists.current!!; fun run(n: Int): Double { val t = System.nanoTime(); repeat(n) { for (x in u) { q.set(x[0], "www.naver.com", x[1].toInt()); e.check(q) } }; return (System.nanoTime() - t) / 1000.0 / n / 4 }; "first ${run(1)} next ${run(20)} warm ${run(3000)} us" }
            "script" -> { UserScripts.list.clear(); if (a.isNotEmpty()) UserScripts.list.add(UserScripts.parse(a, false)); UserScripts.save(); "ok" }
            "yt" -> { val t = Browser.cur!!; Yt.last(t)?.let(Yt::ask); val p = goAsync(); App.main.postDelayed({ val s = Yt.last(t); p.resultData = JSONObject().put("on", Yt.on).put("mode", Yt.mode).put("v", s?.v).put("s", s?.sec).put("c", s?.chan).put("cn", s?.name).put("n", s?.n).put("ad", s?.ad).put("diary", JSONArray(Yt.diary.toList())).toString(); p.finish() }, 250); return }
            "run" -> { SETS.find { it.key == a }!!.run!!.invoke(); "ok" }; "box" -> { Browser.open(a.substringAfter(' '), box = a.substringBefore(' ')); "ok" }; "speak" -> "${Speak.at}"; "default" -> Browser.act!!.isDefault().toString(); "marks" -> "${Marks.list.size} ${Hist.size}"
            "sites" -> { Sites.set("youtube.com", "bg", if (a.isEmpty()) null else "on"); "ok" }; "ytnext" -> { Yt.hand(Browser.cur!!); "ok" }; "ytsmall" -> { Yt.small(Browser.cur!!); "ok" }
            "fake" -> { val m = a.split('\n').filter { ' ' in it }.map { it.substringBefore(' ') to it.substringAfter(' ') }; Shield.fake = if (m.isEmpty()) null else { u -> m.find { u.startsWith(it.first) }?.let { (_, to) -> val c = java.net.URL(to).openConnection(); val b = c.getInputStream().readBytes(); android.webkit.WebResourceResponse(c.contentType.substringBefore(';'), "utf-8", 200, "OK", mapOf("Access-Control-Allow-Origin" to "*"), b.inputStream()) } }; "ok" }
            "media" -> { val t = Media.tab ?: Browser.cur!!; val p = t.lead(); JSONObject().put("bg", Media.tab != null).put("svc", Media.svc != null).put("sound", t.sound).put("pip", Ui.pip).put("full", Ui.full != null).put("title", p?.title).put("len", p?.len).put("pos", p?.pos).put("ratio", p?.ratio).put("frames", t.media.size).put("may", Media.allowed(t)).put("toast", Ui.toast?.text).toString() }
            "flo" -> { val l = IntArray(2); val h = Floats.host!!; h.getLocationInWindow(l); JSONObject().put("tab", Browser.tabs.indexOf(Floats.tab)).put("sys", Floats.sys).put("ready", Floats.ready).put("on", Floats.on).put("ratio", Floats.ratio.toDouble()).put("corner", Floats.corner).put("size", Floats.size.toDouble()).put("show", Floats.show).put("box", JSONArray(listOf(l[0], l[1], h.width, h.height))).put("pip", Ui.pip).put("bg", Media.tab != null).put("cur", Browser.tabs.indexOf(Browser.cur)).put("n", Browser.tabs.size).put("toast", Ui.toast?.text).put("pos", Floats.play()?.pos).put("scroll", (Floats.tab ?: Browser.cur)?.web?.scrollY).put("web", (Floats.tab ?: Browser.cur)?.web?.let { "${it.width}x${it.height}" }).toString() }
            "fjs" -> { val p = goAsync(); (Floats.tab ?: Browser.cur)!!.web!!.js(a) { p.resultData = it; p.finish() }; return }
            "yes" -> { Ui.toast?.let { Ui.toastGone(); it.run?.invoke() }; "ok" }
            "medo" -> { when (a) { "play" -> Media.play(); "pause" -> Media.pause(); "close" -> Media.close() }; "ok" }
            // 뒤로 가기 재기: 값 = 손짓(slide) 또는 단추(key), 기다릴 ms. 답 = 누른 때부터의 ms
            "back" -> { val p = goAsync(); val how = a.substringBefore(' '); val ms = a.substringAfter(' ', "3000").toLong(); val t0 = SystemClock.uptimeMillis(); val e0 = System.currentTimeMillis(); val o = JSONObject(); var n = 0; val w = Browser.cur!!.web!!; val b = Browser.act!!.back
                fun put(k: String) { val t = SystemClock.uptimeMillis() - t0; if (k.startsWith("req ")) synchronized(o) { n++; if (n <= 3) o.put("r$n", k.substring(4).take(80)) } else App.main.post { if (!o.has(k)) o.put(k, t) } }
                Ui.probe = { k -> put(k); if (k == "hist" && !o.has("draw")) App.main.post { androidx.webkit.WebViewCompat.postVisualStateCallback(w, 7) { put("draw") } } }
                if (how == "slide") { b.handleOnBackStarted(androidx.activity.BackEventCompat(0f, 900f, 0f, 0)); for (k in 1..8) App.main.postDelayed({ b.handleOnBackProgressed(androidx.activity.BackEventCompat(k * 60f, 900f, k / 10f, 0)) }, k * 16L); App.main.postDelayed({ o.put("lift", SystemClock.uptimeMillis() - t0); b.handleOnBackPressed() }, 145) } else b.handleOnBackPressed()
                App.main.postDelayed({ Ui.probe = null; w.js("(()=>{const x=performance.getEntriesByType('navigation')[0]||{},f=performance.getEntriesByName('first-contentful-paint')[0];return JSON.stringify({kept:window.__m===1,y:Math.round(scrollY),fcp:f?Math.round(performance.timeOrigin+f.startTime-$e0):-1,type:x.type,why:JSON.stringify(x.notRestoredReasons||null)})})()") { r -> val j = JSONObject(org.json.JSONTokener(r).nextValue().toString()); for (k in j.keys()) o.put(k, j.get(k)); o.put("reqs", n).put("prog", Browser.cur!!.progress).put("url", Browser.cur!!.url); p.resultData = o.toString(); p.finish() } }, ms); return }
            "lists" -> { Lists.refresh(true); "ok" }
            "fol" -> JSONArray(Follows.all.map { f -> JSONObject().put("id", f.id).put("sel", f.sel).put("n", f.snaps.size).put("nums", f.nums.joinToString(",") { it.second.toString() }).put("unit", f.unit).put("err", f.err).put("fresh", f.fresh).put("ago", System.currentTimeMillis() - f.last).put("say", Diff.say(Watch.unseen(f))) }).toString()
            "folcheck" -> { val p = goAsync(); Watch.check(Follows.all[a.toInt()], true) { p.resultData = it; p.finish() }; return }
            "folset" -> { val f = Follows.all[0]; f.every = a.toInt(); f.last = 0; Follows.change(f); "ok" }
            "fixes" -> Fixes.json(Fixes.all, emptyMap()).toString()
            "path" -> Trail.lines(Trail.list(a, 400)).joinToString("|") { t -> t.joinToString(" ") { it.n.u.substringAfterLast('/') + ":" + it.d + it.n.how[0] + if (it.n.id == Browser.cur?.way?.node) "*" else "" } }
            "ed" -> Ui.edit.let { e -> JSONObject().put("on", e != null).put("at", e?.at).put("r", e?.r?.let { JSONArray(listOf(it.left.toDouble(), it.top.toDouble(), it.right.toDouble(), it.bottom.toDouble())) }) }.toString()
            "take" -> Pack.take(JSONObject(a)).toString()
            "groups" -> Browser.groups.map { g -> g.name + ":" + Browser.tabs.count { it.group == g.id } }.toString()
            "inspect" -> { android.webkit.WebView.setWebContentsDebuggingEnabled(a == "on"); "ok" }
            "bfc" -> { val s = Browser.cur!!.web!!.settings; "" + androidx.webkit.WebSettingsCompat.getBackForwardCacheEnabled(s) + " " + runCatching { androidx.webkit.WebSettingsCompat.getBackForwardCacheSettings(s).let { "${it.maxPagesInCache} pages ${it.timeoutSeconds} s" } }.getOrElse { it.toString() } }
            "top" -> { val l = IntArray(2); Browser.cur!!.web!!.getLocationInWindow(l); l[1].toString() }
            "speed" -> Stat.speed().toString(); "ui" -> { Ui.page = a.ifEmpty { null }; "ok" }; "sheet" -> { Ui.sheet = a.ifEmpty { null }; "ok" }; else -> "?" } }.getOrElse { it.toString() }
        runCatching { resultData = r }
    }
    private fun state() = JSONObject().put("cur", Browser.tabs.indexOf(Browser.cur)).put("live", Browser.live).put("over", Ui.over.value.toDouble()).put("overOpen", Ui.overOpen).put("input", Ui.inputOpen).put("ring", Ui.ring != null).put("peek", Ui.peek?.url).put("page", Ui.page).put("sheet", Ui.sheet).put("asks", Ui.asks.map { when (it) { is Ask.Js -> "Js"; is Ask.Yes -> "Yes"; is Ask.Auth -> "Auth"; is Ask.Perm -> "Perm"; is Ask.File -> "File"; is Ask.App -> "App"; is Ask.Down -> "Down"; is Ask.Pick -> "Pick"; is Ask.Write -> "Write" } }.toString()).put("toast", Ui.toast?.text).put("pick", Ui.pick != null).put("rules", Lists.current?.let { "${it.netRules}+${it.cosRules}" }).put("lists", Lists.state).put("sysBack", Ui.stage?.sysBack)
        .put("downs", JSONArray(Downloads.list.map { "${it.name} ${it.st} ${it.got}/${it.size} ${it.why}" }))
        .put("tabs", JSONArray(Browser.tabs.map { JSONObject().put("u", it.url).put("a", it.addr).put("t", it.title).put("m", it.mode.name).put("web", it.web != null).put("rest", it.resting).put("p", it.progress).put("b", it.blocked).put("e", it.error?.let { e -> e.kind + " " + e.detail }).put("back", it.canBack).put("fwd", it.canForward).put("g", it.group).put("snd", it.sound).put("dirty", it.dirty).put("pic", it.livePic != null).put("past", it.past.keys.toString()).put("v", it.web?.verdict) }))
    /** "hold"(ms) 와 점들: x1,y1[;x2,y2] 를 | 로 이어 걸음마다 12ms 로 보간. 예: "300,900;700,900|480,900;520,900" */
    private fun touch(s: String) {
        val v = Browser.act!!.window.decorView; val (opt, pts) = if (' ' in s) s.substringBefore(' ') to s.substringAfter(' ') else "400" to s; val ms = opt.toLong(); val key = pts.split('|').map { f -> f.split(';').map { p -> p.split(',').map { it.toFloat() } } }; val n = key[0].size; val t0 = SystemClock.uptimeMillis()
        fun ev(act: Int, count: Int, at: List<List<Float>>, t: Long) { val pp = Array(count) { k -> MotionEvent.PointerProperties().apply { id = k; toolType = MotionEvent.TOOL_TYPE_FINGER } }; val pc = Array(count) { k -> MotionEvent.PointerCoords().apply { x = at[k][0]; y = at[k][1]; pressure = 1f; size = 1f } }; val e = MotionEvent.obtain(t0, t, act, count, pp, pc, 0, 0, 1f, 1f, 5, 0, InputDevice.SOURCE_TOUCHSCREEN, 0); v.dispatchTouchEvent(e); e.recycle() }
        val steps = (ms / 12).toInt().coerceAtLeast(1); ev(MotionEvent.ACTION_DOWN, 1, key[0], t0); for (k in 1 until n) App.main.postDelayed({ ev(MotionEvent.ACTION_POINTER_DOWN or (k shl 8), k + 1, key[0], SystemClock.uptimeMillis()) }, 10L * k)
        if (key.size > 1) for (q in 1..steps) App.main.postDelayed({ val f = q / steps.toFloat() * (key.size - 1); val j = minOf(f.toInt(), key.size - 2); val z = f - j; ev(MotionEvent.ACTION_MOVE, n, List(n) { k -> List(2) { d -> key[j][k][d] + (key[j + 1][k][d] - key[j][k][d]) * z } }, SystemClock.uptimeMillis()) }, 60 + q * 12L)
        App.main.postDelayed({ for (k in n - 1 downTo 1) ev(MotionEvent.ACTION_POINTER_UP or (k shl 8), k + 1, key.last(), SystemClock.uptimeMillis()); ev(MotionEvent.ACTION_UP, 1, key.last(), SystemClock.uptimeMillis()) }, if (key.size > 1) 60 + steps * 12L + 20 else ms)
    }
}
