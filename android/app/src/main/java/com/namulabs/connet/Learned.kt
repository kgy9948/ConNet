// 자주 쓰는 말과 사이트: 배운 것을 보고, 찾고, 하나 · 여러 개 · 모두 지우기. 다시 추천하지 않을 것 풀기
package com.namulabs.connet

import androidx.compose.foundation.layout.*
import androidx.compose.foundation.lazy.items
import androidx.compose.material.icons.Icons
import androidx.compose.material.icons.outlined.*
import androidx.compose.material3.Icon
import androidx.compose.runtime.*
import androidx.compose.ui.*
import androidx.compose.ui.unit.*
import com.namulabs.connet.filter.Urls
import com.namulabs.theme.*

@OptIn(ExperimentalLayoutApi::class)
@Composable
fun LearnedPage() {
    val l = LocalLook.current; var q by remember { mutableStateOf("") }; var tab by remember { mutableIntStateOf(0) }; var ver by remember { mutableIntStateOf(0) }; val sel = remember(tab) { mutableStateListOf<String>() }; val hb = Hist.habits; val k = if (tab == 0) 'w' else 's'; val on = Opts.on("learn.words") to Opts.on("learn.sites")
    val list = remember(tab, ver, q) { val now = System.currentTimeMillis(); if (tab == 2) emptyList() else hb.all.filter { it.kind == k && (q.isBlank() || (it.text + " " + it.title).contains(q.trim(), true)) }.map { it to it.score(now) }.sortedByDescending { it.second }.map { it.first } }
    val bars = remember(tab, ver, q) { if (tab != 2) emptyList() else hb.bars.filter { q.isBlank() || it.drop(1).contains(q.trim(), true) } }; fun flip(s: String) { if (!sel.remove(s)) sel.add(s) }; val picked = list.filter { it.key in sel }; val redo = { sel.clear(); ver++; Unit }
    Frame(T("자주 쓰는 말과 사이트", "Frequent words and sites"), q, { q = it }, T("말이나 사이트 찾기", "Find a word or site"), {
        if (tab < 2 && list.isNotEmpty() && q.isBlank()) IconBtn(Icons.Outlined.DeleteSweep, T("모두 지우기", "Delete all")) { Ui.ask(Ask.Yes(null, if (tab == 0) T("찾던 말을 모두 지울까요?", "Delete all searched words?") else T("자주 가는 사이트를 모두 지울까요?", "Delete all frequent sites?"), T("방문 기록에 남은 같은 것도 함께 지웁니다.", "The same entries are removed from the history too."), T("모두 지우기", "Delete all"), true) { if (it) Find2.forget(list) { redo() } }) }
    }) {
        item { Column(Modifier.padding(horizontal = 12.dp), Arrangement.spacedBy(4.dp)) { NowToggle(T("자주 찾는 말 이어 채우기", "Complete frequent searches"), T("끄면 기억하지도 추천하지도 않습니다", "Off: neither remembered nor suggested"), on.first) { Opts.set("learn.words", it) }; NowToggle(T("자주 가는 사이트 이어 채우기", "Complete frequent sites"), T("끄면 기억하지도 추천하지도 않습니다", "Off: neither remembered nor suggested"), on.second) { Opts.set("learn.sites", it) }; Spacer(Modifier.height(6.dp)); NowSegments(listOf(T("찾는 말", "Searches"), T("사이트", "Sites"), T("추천 안 함", "Never")), tab) { tab = it } } }
        if (picked.isNotEmpty()) item("sel") { FlowRow(Modifier.padding(horizontal = 12.dp, vertical = 8.dp), Arrangement.spacedBy(7.dp), Arrangement.spacedBy(7.dp)) { Chip(T("${picked.size}개 지우기", "Delete ${picked.size}"), Icons.Outlined.DeleteOutline) { Find2.forget(picked) { redo() } }; Chip(T("다시 추천하지 않기", "Never suggest"), Icons.Outlined.Block) { val n = picked.size; for (h in picked) hb.setBar(k, h.key, true); redo(); Ui.toast(T("${n}개를 다시 추천하지 않습니다", "Won't suggest $n again")) }; Chip(T("고르기 풀기", "Clear selection"), Icons.Outlined.Close) { sel.clear() } } }
        if (tab < 2 && list.isEmpty() || tab == 2 && bars.isEmpty()) item { NowEmpty(if (q.isNotBlank()) T("찾는 것이 없습니다.", "Nothing found.") else if (tab == 2) T("추천에서 뺀 것이 없습니다.", "Nothing has been excluded.") else if (!(if (tab == 0) on.first else on.second)) T("기억하지 않도록 꺼져 있습니다.", "Remembering is turned off.") else if (!Opts.on("history.on")) T("방문 기록을 남기지 않는 동안에는 기억하지 않습니다.", "Nothing is remembered while the history is turned off.") else if (tab == 0) T("아직 기억한 말이 없습니다.", "No words yet.") else T("아직 기억한 사이트가 없습니다.", "No sites yet.")) }
        items(list, key = { it.kind + it.key }) { h -> val y = h.key in sel; Row1(h.text, listOfNotNull(h.title.ifBlank { null }, T("${h.count}번", "${h.count}×"), Fmt.ago(h.last)).joinToString("  ·  "), lead = { if (y) Icon(Icons.Outlined.CheckCircle, T("골랐음", "Selected"), Modifier.size(22.dp), tint = l.accent) else if (tab == 1) SiteIcon(Urls.host(h.key), null, 22.dp) else Icon(Icons.Outlined.Search, null, Modifier.size(22.dp), tint = l.sub) }, end = { IconBtn(Icons.Outlined.Close, T("지우기", "Delete") + ": " + h.text, size = 42.dp, tint = l.sub) { Find2.forget(listOf(h)) { redo() } } }) { flip(h.key) } }
        items(bars, key = { "x$it" }) { b -> val w = b[0] == 'w'; Row1(if (b[0] == 'u') Urls.pretty(b.drop(1)) else b.drop(1), if (w) T("단어", "Word") else if (b[0] == 's') T("사이트 전체", "Whole site") else T("주소 하나", "One address"), if (w) Icons.Outlined.Search else Icons.Outlined.Public, end = { Chip(T("다시 추천하기", "Suggest again")) { hb.dropBar(b); ver++ } }, run = null) }
        item("note") { Sub(T("방문 기록과 함께 이 기기에만 있고, 방문 기록을 지우면 같은 기간에 기억한 것도 지워집니다. 개인 탭과 임시 탭에서 한 일, 비밀번호 · 카드 번호 · 인증 번호처럼 보이는 글은 기억하지 않습니다.", "Kept on this device together with the history. Clearing the history also clears what was remembered in that period. Private and temporary tabs and anything that looks like a password, card number or one-time code are never remembered."), Modifier.padding(horizontal = 12.dp, vertical = 14.dp)) }
    }
}
