// 업데이트 창
package com.namulabs.connet

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.rememberScrollState
import androidx.compose.foundation.verticalScroll
import androidx.compose.material3.*
import androidx.compose.runtime.*
import androidx.compose.ui.Modifier
import androidx.compose.ui.platform.LocalContext
import androidx.compose.ui.unit.dp
import androidx.compose.ui.unit.sp
import com.namulabs.connet.Updater.State
import com.namulabs.theme.*

private fun mb(n: Long) = "%.1f MB".format(java.util.Locale.US, n / 1048576f)

@Composable
fun UpdateDialog() {
    if (!Updater.open) return
    val s = Updater.state
    val l = LocalLook.current
    val ctx = LocalContext.current
    val busy = Downloads.list.any { it.st == "run" }
    val close = { Updater.open = false }
    val title = when {
        Updater.needPermission -> T("설치를 허용해 주세요", "Allow installing")
        s is State.Found || s is State.Getting || s is State.Ready -> T("ConNet 새 버전", "New ConNet version")
        else -> T("업데이트", "Updates")
    }
    @Composable fun Notes(r: Release) {
        Text("${BuildConfig.VERSION_NAME} → ${r.version}" + (if (r.size > 0) " · " + mb(r.size) else ""), color = l.accent, fontSize = 15.sp)
        val n = UpdateCore.notes(r.notes, App.ko)
        Text(n.ifEmpty { T("이번에는 변경 내역을 불러오지 못했습니다.", "The change notes couldn't be loaded this time.") }, fontSize = 14.sp, color = l.text)
    }
    AlertDialog(
        onDismissRequest = close,
        title = { Text(title, fontSize = 20.sp) },
        text = {
            Column(Modifier.heightIn(max = 420.dp).verticalScroll(rememberScrollState()), verticalArrangement = Arrangement.spacedBy(10.dp)) {
                when (s) {
                    State.Idle, State.Checking -> { Text(T("확인하는 중…", "Checking…")); LinearProgressIndicator(Modifier.fillMaxWidth()) }
                    State.Latest -> Text(T("더 새로운 버전이 없습니다. 지금은 ${BuildConfig.VERSION_NAME} 입니다.", "Nothing newer than your ${BuildConfig.VERSION_NAME}."))
                    is State.Failed -> Text(s.text)
                    is State.Found -> Notes(s.r)
                    is State.Getting -> {
                        val part = if (s.total > 0) (s.done.toFloat() / s.total).coerceIn(0f, 1f) else null
                        Text(T("${s.r.version} 을 받고 있습니다", "Downloading ${s.r.version}"))
                        if (part != null) LinearProgressIndicator({ part }, Modifier.fillMaxWidth()) else LinearProgressIndicator(Modifier.fillMaxWidth())
                        Sub(mb(s.done) + (if (s.total > 0) " / " + mb(s.total) + " · ${(part!! * 100).toInt()}%" else ""))
                        Sub(T("닫고 페이지를 계속 봐도 됩니다. 다 받으면 설정 › 정보에서 설치합니다.", "Close this and keep browsing. Install it from Settings › About when it is here."))
                    }
                    is State.Ready -> if (Updater.needPermission) {
                        Text(T("Android 는 앱이 다른 앱을 설치하려면 먼저 허용하게 합니다. 다음 화면에서 ConNet 의 '이 출처 허용' 을 켜고 돌아오세요. 앱이 다시 시작되면 받아 둔 업데이트를 이어서 설치할 수 있습니다.",
                            "Android asks you to allow installs first. On the next screen turn on 'Allow from this source' for ConNet and come back. If the app restarts, the downloaded update is still here."))
                        Sub(T("ConNet 는 이 권한을 자기 업데이트에만 씁니다.", "ConNet uses this only for its own updates."))
                    } else {
                        Text(T("설치하는 동안 브라우저가 잠깐 닫히고, 다시 열면 탭이 그대로 있습니다. 개인 탭은 사라집니다.", "The browser closes for a moment. Your tabs are there when you open it again; private tabs are not."))
                        if (busy) Text(T("내려받는 파일이 있습니다. 설치하면 멈췄다가 다음에 이어 받습니다.", "A download is running. It pauses and continues afterwards."), color = l.warn)
                        HorizontalDivider(color = l.line)
                        Notes(s.r)
                    }
                }
            }
        },
        confirmButton = {
            when (s) {
                is State.Found -> NowBtn(T("받기", "Download"), kind = Kind.FILL) { com.namulabs.connet.AfterUpdate.ask(ctx); Updater.download(s.r) }
                is State.Getting -> NowBtn(T("멈추기", "Stop")) { Updater.cancel() }
                is State.Ready -> if (Updater.needPermission) NowBtn(T("허용 화면 열기", "Open settings"), kind = Kind.FILL) { Updater.askPermission(ctx) }
                    else NowBtn(T("설치", "Install"), kind = Kind.FILL, enabled = true) { Updater.install(ctx) }
                is State.Failed -> NowBtn(T("다시", "Try again"), kind = Kind.FILL) { s.again?.let { Updater.download(it) } ?: Updater.check() }
                else -> NowBtn(T("닫기", "Close"), kind = Kind.QUIET, onClick = close)
            }
        },
        dismissButton = {
            when (s) {
                is State.Found -> Row { NowBtn(T("이 버전 건너뛰기", "Skip this version"), kind = Kind.QUIET) { Updater.skip(s.r) }; NowBtn(T("나중에", "Later"), kind = Kind.QUIET, onClick = close) }
                is State.Getting, is State.Ready, is State.Failed -> NowBtn(T("닫기", "Close"), kind = Kind.QUIET, onClick = close)
                else -> {}
            }
        })
}
