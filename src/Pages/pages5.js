// 내부 페이지: 나중에 볼 자리 · 붙인 쪽지, 모든 설정 되돌리기
'use strict';
PAGES.later = async (b, sub, g) => {
  let k = sub === 'notes' ? 'note' : 'later', d = { l: [], n: {} }, tm; const box = h('div'), bar = h('div.bar'), pk = picker(x => x.id, () => draw()), q = h('input', { type: 'search', placeholder: T('제목 · 글 · 주소로 찾기'), 'aria-label': T('제목 · 글 · 주소로 찾기'), oninput: () => { clearTimeout(tm); tm = setTimeout(load, 120); } });
  const seg = h('div.bar', { role: 'tablist' }), tab = (id, t, n) => h('button', { type: 'button', role: 'tab', 'aria-selected': String(k === id), cls: k === id ? 'p' : '', onclick: () => { k = id; pk.sel.clear(); history.replaceState(null, '', id === 'note' ? '#later/notes' : '#later'); load(); } }, T(t) + (n ? '  ' + n : ''));
  const load = async () => { const r = await call('pins', k, q.value); if (!alive(g)) return; d = r; for (const x of [...pk.sel]) if (!d.l.some(y => y.id === x)) pk.sel.delete(x); draw(); };
  const del = async ids => { const n = await call('pin.del', ids); pk.sel.clear(); toast(T(k === 'note' ? '쪽지 {0}개를 뗐습니다' : '{0}개를 뺐습니다', n), '되돌리기', () => call('pin.undo')); };
  const edit = async x => { const v = await form(k === 'note' ? '쪽지 고치기' : '메모', [['글', x.text, 'area']], '저장', v => k === 'note' && !v[0].trim() ? T('글을 적으세요') : ''); if (v) await call('pin.edit', x.id, v[0]); };
  const line = (x, i) => h('div.it.pin', { cls: pk.sel.has(x.id) ? 'sel' : '', onclick: e => { if (e.target.type === 'checkbox' || e.ctrlKey || e.shiftKey) pk.click(e, i, d.l); else call('pin.open', x.id); } }, h('input', { type: 'checkbox', checked: pk.sel.has(x.id), 'aria-label': T('고르기') + ': ' + (x.title || x.h) }), fav(x.h),
    h('div.g', k === 'note' ? h('div.pt', x.text) : null, h('a.t', { href: x.url, onclick: e => { e.preventDefault(); e.stopPropagation(); call('pin.open', x.id); } }, x.title || x.u), k === 'later' && x.text ? h('div.pm', x.text) : null, x.q ? h('div.d.pq', '“' + x.q + '”') : null, h('div.d', [x.h, when(x.at)].join(' · '))), x.w && k === 'later' ? h('span.pw', { title: T('읽은 데까지') }, x.w, x.p >= 0 ? h('i', { style: `--p:${x.p}%` }) : null) : null,
    h('div.acts', ib(G.edit, k === 'note' ? '쪽지 고치기' : '메모 쓰기', () => edit(x)), ib(G.del, k === 'note' ? '떼기' : '목록에서 빼기', () => del([x.id]))));
  const draw = () => {
    const n = pk.sel.size; seg.replaceChildren(tab('later', '나중에 볼 자리', d.n.later), tab('note', '붙인 쪽지', d.n.note)); const f = document.activeElement === q; bar.replaceChildren(...(n ? [h('b', T('{0}개 고름', n)), btn(k === 'note' ? '떼기' : '목록에서 빼기', () => del([...pk.sel]), 'no'), btn('고르기 풀기', () => pk.clear())] : [d.l.length || q.value ? q : null, h('span.sp'), d.l.length ? btn('파일로 저장', async () => { if (await call('pin.export', k)) toast(T('저장했습니다')); }, '', G.save) : null, btn('가져오기…', async () => { const r = await call('pin.import', false); if (r && await ask('가져오기', T('나중에 볼 자리 {0}개, 쪽지 {1}개를 더합니다.', r.later, r.note), '가져오기', 'p')) { const m = await call('pin.import', true); toast(T('{0}개를 가져왔습니다', m)); } }, '', G.open)])); if (f) q.focus();
    box.replaceChildren(d.l.length ? h('div.card.list', d.l.map(line)) : card(empty(q.value ? '찾는 것이 없습니다' : k === 'note' ? '붙인 쪽지가 없습니다. 페이지에서 글을 고르거나 빈 곳을 오른쪽 단추로 누르고 “쪽지 붙이기” 를 고르세요.' : '남긴 자리가 없습니다. 읽던 페이지에서 Alt+L 을 누르면 그 줄부터 다시 볼 수 있습니다.')));
  };
  b.append(seg, bar, box, h('p.d', T('이 PC 에만 있습니다. 비공개 탭의 페이지는 남기지 않습니다.'))); on('pins', () => { if (alive(g)) load(); }); await load();
};

/** 모든 설정을 처음 값으로. 되돌리기 전의 설정은 사본으로 남아 언제든 돌아갈 수 있음 */
const resetAll = async () => {
  const c = await call('reset.copies'); const r = await dialog(T('모든 설정을 처음 값으로'), end => [h('p', T('직접 바꾼 설정 {0}개를 처음 값으로 되돌립니다. 단축키 · 제스처 · 넣은 검색 엔진 · 내 필터도 함께입니다.', c.n)), h('p.d', T('북마크 · 기록 · 비밀번호 · 모음판 · 쪽지와 사이트마다 정한 것은 그대로 둡니다. 화면 방식 · 언어 · 비밀번호 확인 방법도 바꾸지 않습니다.')), h('p.d', T('지금 설정은 사본으로 남겨 두므로, 여기서 다시 돌아갈 수 있습니다.')),
    ...(c.l.length ? [h('h3', T('남겨 둔 사본')), h('div.card.list', c.l.map(x => h('div.it', h('div.g', h('div.t', when(x.at)), h('div.d', T('바꾼 설정 {0}개', x.n))), btn('이 설정으로', () => end(x.id)))))] : []), h('div.foot', btn('취소', () => end(null)), btn('처음 값으로', () => end('reset'), 'no', null))]);
  if (!r) return; const n = r === 'reset' ? await call('reset.all') : await call('reset.back', r); toast(r === 'reset' ? T('설정 {0}개를 처음 값으로 되돌렸습니다', n) : T('그때의 설정으로 돌아왔습니다')); setTimeout(() => location.reload(), 900);
};
