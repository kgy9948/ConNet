// 앱의 화면 조각: 아래에서 올라오는 판 · 줄 · 아이콘 단추 · 사이트 그림
package com.namulabs.connet

import androidx.compose.animation.core.*
import androidx.compose.foundation.*
import androidx.compose.foundation.gestures.*
import androidx.compose.foundation.interaction.MutableInteractionSource
import androidx.compose.foundation.layout.*
import androidx.compose.foundation.shape.CircleShape
import androidx.compose.foundation.shape.RoundedCornerShape
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.material3.Text
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.draw.*
import androidx.compose.ui.graphics.*
import androidx.compose.ui.graphics.vector.ImageVector
import androidx.compose.ui.input.pointer.pointerInput
import androidx.compose.ui.semantics.*
import androidx.compose.ui.text.font.FontWeight
import androidx.compose.ui.text.style.TextOverflow
import androidx.compose.ui.unit.*
import com.namulabs.theme.*
import kotlinx.coroutines.launch

@Composable fun Txt(s: String, m: Modifier = Modifier, size: Int = 15, color: Color = LocalLook.current.text, bold: Boolean = false, lines: Int = Int.MAX_VALUE) = Text(s, m, color = color, fontSize = size.sp, lineHeight = (size * 1.42f).sp, fontWeight = if (bold) FontWeight.SemiBold else FontWeight.Normal, maxLines = lines, overflow = TextOverflow.Ellipsis)
@Composable fun Sub(s: String, m: Modifier = Modifier, lines: Int = Int.MAX_VALUE) = Txt(s, m, 13, LocalLook.current.sub, lines = lines)

@Composable fun IconBtn(i: ImageVector, label: String, m: Modifier = Modifier, on: Boolean = false, size: Dp = 48.dp, tint: Color? = null, enabled: Boolean = true, run: () -> Unit) { val l = LocalLook.current
    Box(m.size(size).clip(RoundedCornerShape(12.dp)).then(if (on) Modifier.background(l.marker) else Modifier).clickable(enabled = enabled, role = Role.Button, onClickLabel = null, onClick = run).semantics { contentDescription = label }, Alignment.Center) { Icon(i, null, Modifier.size(22.dp), tint = (tint ?: l.text).copy(alpha = if (enabled) 1f else .38f)) } }

/** 사이트 그림. 없으면 도메인 첫 글자 */
@Composable fun SiteIcon(host: String, bmp: android.graphics.Bitmap?, size: Dp = 20.dp, mode: Mode = Mode.NORMAL) { val l = LocalLook.current; val b = bmp ?: remember(host) { if (mode == Mode.NORMAL) Icons2.get(host) else null }
    if (b != null) Image(b.asImageBitmap(), null, Modifier.size(size).clip(RoundedCornerShape(size / 5)), filterQuality = FilterQuality.High)
    else Box(Modifier.size(size).clip(RoundedCornerShape(size / 4)).background(l.surface2), Alignment.Center) { if (host.isEmpty()) Icon(Icons.Outlined.Add, null, Modifier.size(size * .8f), tint = l.sub) else Text(com.namulabs.connet.filter.Psl.site(host).take(1).uppercase(), color = l.sub, fontSize = (size.value * .55f).sp, lineHeight = (size.value * .7f).sp, fontWeight = FontWeight.Bold) } }
private val Icons2 = com.namulabs.connet.Icons

/** 누르는 줄 */
@Composable fun Row1(title: String, sub: String? = null, icon: ImageVector? = null, lead: (@Composable () -> Unit)? = null, tint: Color? = null, end: (@Composable () -> Unit)? = null, m: Modifier = Modifier, onLong: (() -> Unit)? = null, run: (() -> Unit)?) { val l = LocalLook.current
    Row(m.fillMaxWidth().clip(l.btn).then(if (run != null) Modifier.combinedClickable(role = Role.Button, onLongClick = onLong, onClick = run) else Modifier).heightIn(min = 52.dp).padding(horizontal = 12.dp, vertical = 7.dp), Arrangement.spacedBy(14.dp), Alignment.CenterVertically) {
        if (lead != null) lead() else if (icon != null) Icon(icon, null, Modifier.size(22.dp), tint = tint ?: l.sub); Column(Modifier.weight(1f)) { Txt(title, color = tint ?: l.text, lines = 2); if (!sub.isNullOrEmpty()) Sub(sub, lines = 3) }; end?.invoke() } }

/** 판: 끌어내려 닫음. 넓은 화면에서는 가운데 폭만 씀 */
@Composable
fun Panel(onClose: () -> Unit, m: Modifier = Modifier, max: Dp = 560.dp, scrim: Boolean = true, scroll: Boolean = true, content: @Composable ColumnScope.() -> Unit) {
    val l = LocalLook.current; val y = remember { Animatable(1f) }; val sc = rememberCoroutineScope(); val still = still() || !Opts.on("motion"); LaunchedEffect(Unit) { if (still) y.snapTo(0f) else y.animateTo(0f, spring(1f, 600f)) }
    var h by remember { mutableIntStateOf(1) }; var drag by remember { mutableFloatStateOf(0f) }
    Box(Modifier.fillMaxSize().then(if (scrim) Modifier.drawBehind { drawRect(Color.Black.copy(alpha = .38f * (1 - y.value))) } else Modifier).clickable(remember { MutableInteractionSource() }, null, onClick = onClose), Alignment.BottomCenter) {
        Column(m.widthIn(max = max).fillMaxWidth().statusBarsPadding().padding(top = 24.dp).graphicsLayer { translationY = y.value * size.height + drag; h = size.height.toInt().coerceAtLeast(1) }.shadow(18.dp, RoundedCornerShape(topStart = 20.dp, topEnd = 20.dp)).clip(RoundedCornerShape(topStart = 20.dp, topEnd = 20.dp)).background(l.surface).border(1.dp, l.line, RoundedCornerShape(topStart = 20.dp, topEnd = 20.dp)).clickable(remember { MutableInteractionSource() }, null) {}
            .pointerInput(Unit) { detectVerticalDragGestures(onDragEnd = { if (drag > 90 * density) onClose() else { val d = drag; sc.launch { animate(d, 0f) { v, _ -> drag = v } } } }, onDragCancel = { drag = 0f }) { c, d -> c.consume(); drag = maxOf(0f, drag + d) } }.imePadding().navigationBarsPadding()) {
            Box(Modifier.fillMaxWidth().padding(top = 9.dp, bottom = 5.dp), Alignment.Center) { Box(Modifier.size(34.dp, 4.dp).background(l.ctl.copy(alpha = .5f), CircleShape)) }
            Column((if (scroll) Modifier.weight(1f, false).verticalScroll(rememberScrollState()) else Modifier.weight(1f, false)).padding(start = 16.dp, end = 16.dp, bottom = 14.dp), content = content)
        }
    }
}
/** 도메인을 자리에 맞게: 앞을 줄이고 진짜 도메인은 끝까지 보임 */
fun fitHost(host: String, fits: (String) -> Boolean): String { if (fits(host)) return host; var s = host; val site = com.namulabs.connet.filter.Psl.site(host); while (s.length > site.length) { val i = s.indexOf('.'); if (i < 0 || s.length - i - 1 < site.length) break; s = s.substring(i + 1); if (fits("…$s")) return "…$s" }; var k = site; while (k.length > 4) { k = k.substring(1); if (fits("…$k")) return "…$k" }; return "…$k" }
