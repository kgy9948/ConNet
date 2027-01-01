// 앱 전체: 언어 · 기록 파일 · 데이터 폴더 · 배경 작업 줄
package com.namulabs.connet

import android.app.Application
import android.content.Context
import android.os.Handler
import android.os.Looper
import com.namulabs.connet.filter.Psl
import com.namulabs.connet.filter.Scriptlets
import com.namulabs.theme.Look
import com.namulabs.theme.NowThemes
import java.io.File
import java.util.Locale
import java.util.concurrent.Executors

class App : Application() {
    override fun onCreate() {
        super.onCreate(); ctx = this
        // WebView 는 화면 갈래마다 다른 프로세스를 띄우지 않으므로 여기는 주 프로세스뿐
        val old = Thread.getDefaultUncaughtExceptionHandler()
        Thread.setDefaultUncaughtExceptionHandler { t, e -> Ends.crash(t.name, e); Log.w("crash ${t.name}: " + android.util.Log.getStackTraceString(e)); Log.flush(); old?.uncaughtException(t, e) }
        Psl.source = { assets.open("js/psl.txt").bufferedReader().readLines().asSequence() }
        com.namulabs.connet.filter.Calm.source = { asset("js/calm.txt") }; com.namulabs.connet.filter.Calm.file = File(filesDir, "lists/calm.txt")
        Scriptlets.lib = { asset("js/scriptlets.js") }
        Opts.load(); NowThemes.init(this, Look.simple(false, 0x1F5BD8), Look.simple(true, 0x6993EA)) { ko }
        Ends.open(); Updater.init(this)
        bg.execute { Hist.open(); Follows.load(); Lists.start() }
    }
    override fun onTrimMemory(level: Int) { super.onTrimMemory(level); Browser.trim(level) }

    companion object {
        lateinit var ctx: Context; private set
        val main = Handler(Looper.getMainLooper())
        /** 파일 · 목록 일 하나씩 */
        val bg = Executors.newSingleThreadExecutor { Thread(it, "bg").apply { priority = Thread.MIN_PRIORITY + 1 } }
        val pool = Executors.newFixedThreadPool(3) { Thread(it, "work") }
        val dir: File get() = ctx.filesDir
        fun file(n: String) = File(dir, n).also { it.parentFile?.mkdirs() }
        val ko: Boolean get() = when (Opts.str("lang")) { "ko" -> true; "en" -> false; else -> Locale.getDefault().language == "ko" }
        private val cache = HashMap<String, String>()
        fun asset(n: String): String = synchronized(cache) { cache.getOrPut(n) { ctx.assets.open(n).bufferedReader().readText() } }
        /** 반쯤 쓰인 파일이 남지 않게 */
        fun write(f: File, s: ByteArray) { runCatching { val t = File(f.path + ".tmp"); t.outputStream().use { it.write(s); it.fd.sync() }; if (!t.renameTo(f)) { f.delete(); t.renameTo(f) } }.onFailure { Log.w("write ${f.name}: ${it.message}") } }
        fun write(f: File, s: String) = write(f, s.toByteArray())
    }
}

/** 화면 글: 한국어 · 영어 */
fun T(ko: String, en: String) = if (App.ko) ko else en

/** 문제가 생겼을 때 보낼 기록 (주소는 도메인까지만, 이 기기 안에만) */
object Log {
    private val l = ArrayDeque<String>(); private val f get() = File(App.dir, "log.txt")
    fun w(s: String) { android.util.Log.i("ConNet", s); synchronized(l) { l.addLast(java.text.SimpleDateFormat("MM-dd HH:mm:ss", Locale.US).format(java.util.Date()) + " " + s.take(3000)); while (l.size > 400) l.removeFirst() } }
    fun flush() { runCatching { val s = synchronized(l) { l.joinToString("\n").also { l.clear() } }; if (s.isNotEmpty()) { if (f.length() > 300_000) f.renameTo(File(App.dir, "log.old.txt")); f.appendText(s + "\n") } } }
    fun text(): String { flush(); return runCatching { File(App.dir, "log.old.txt").takeIf { it.exists() }?.readText().orEmpty() + f.readText() }.getOrDefault("") }
}
