// 내부 페이지 바탕: 앱과 말하기(call) · 글(T) · 요소 만들기(h) · 설정 줄 · 이동. 글자는 언제나 textContent 로만 넣음
'use strict';
const S = { opts: {}, defs: {}, dict: null, en: false, pages: {} }, PAGES = {}, LISTEN = {};
let seq = 0; const waits = new Map();
const call = (m, ...a) => new Promise((ok, no) => { const id = ++seq; waits.set(id, [ok, no]); chrome.webview.postMessage({ id, m, a }); });
chrome.webview.addEventListener('message', e => { const d = e.data; if (!d) return; if (d.ev) { for (const f of LISTEN[d.ev] || []) f(d.d); return; } const w = waits.get(d.id); if (!w) return; waits.delete(d.id); d.e != null ? w[1](new Error(d.e)) : w[0](d.r); });
const on = (ev, f) => (LISTEN[ev] = LISTEN[ev] || []).push(f);
const T = (s, ...a) => { let t = (S.dict && S.dict[s]) || s; a.forEach((v, i) => { t = t.split('{' + i + '}').join(String(v)); }); return t; };
/** h('div.card', {onclick, title…}, 자식…) */
const h = (tag, p, ...c) => {
  const [n, ...cls] = tag.split('.'); const e = document.createElement(n); if (cls.length) e.className = cls.join(' ');
  if (p instanceof Node || typeof p === 'string' || typeof p === 'number' || Array.isArray(p)) { c.unshift(p); p = null; }
  for (const k in p || {}) { const v = p[k]; if (v == null || v === false) continue; if (k.startsWith('on')) e.addEventListener(k.slice(2), v); else if (k === 'style') e.style.cssText = v; else if (k === 'cls') e.classList.add(...v.split(' ').filter(Boolean)); else if (k in e && !k.startsWith('aria') && k !== 'list') e[k] = v; else e.setAttribute(k, v === true ? '' : v); }
  e.append(...c.flat(9).filter(x => x != null && x !== false).map(x => x instanceof Node ? x : String(x))); return e;
};
const swap = Element.prototype.replaceChildren; Element.prototype.replaceChildren = function (...c) { swap.apply(this, c.flat(9).filter(x => x != null && x !== false)); };   // 빈 칸은 건너뜀
const ic = g => h('i.i', { 'aria-hidden': 'true' }, g || '');
const G = { add: '\uE710', del: '\uE74D', edit: '\uE70F', open: '\uE8A7', folder: '\uE8B7', more: '\uE712', check: '\uE73E', warn: '\uE7BA', up: '\uE70E', down: '\uE70D', copy: '\uE8C8', stop: '\uE711', play: '\uE768', pause: '\uE769', reload: '\uE72C', page: '\uE7C3', find: '\uE721', save: '\uE74E' };
const btn = (t, f, cls = '', icon) => h('button', { cls, type: 'button', onclick: async e => { const b = e.currentTarget; b.disabled = true; try { await f(e); } catch (x) { toast(x.message); } finally { b.disabled = false; } } }, icon ? ic(icon) : null, T(t));
const ib = (icon, t, f, cls = '') => h('button.q', { cls, type: 'button', title: T(t), 'aria-label': T(t), onclick: async e => { e.stopPropagation(); try { await f(e); } catch (x) { toast(x.message); } } }, ic(icon));
const card = (...c) => h('div.card', ...c), h2 = t => h('h2', T(t)), lead = t => h('p.lead', T(t));
const empty = (t, b) => h('div.empty', h('div', T(t)), b);
const fav = host => { const i = h('img.fav', { alt: '', loading: 'lazy' }); i.onerror = () => { const g = ic(G.page); g.classList.add('fav'); i.replaceWith(g); }; i.src = 'icon/' + encodeURIComponent(host || '-'); return i; };
let toastT; const toast = (t, b, f) => { const e = document.getElementById('toast'); e.replaceChildren(h('span', t), ...(b ? [btn(b, () => { e.classList.remove('on'); return f(); })] : [])); e.classList.add('on'); clearTimeout(toastT); toastT = setTimeout(() => e.classList.remove('on'), b ? 8000 : 3500); };
/** 대화 상자. make(닫기) → 내용. 닫힐 때의 값을 돌려줌 */
const dialog = (title, make, big) => new Promise(r => { let v = null; const d = h(big ? 'dialog.big' : 'dialog', { 'aria-label': title }); const end = x => { v = x === undefined ? null : x; d.close(); }; d.append(h('h2', title), ...[make(end)].flat()); d.addEventListener('close', () => { d.remove(); r(v); }); d.addEventListener('mousedown', e => { if (e.target === d && !big) d.close(); }); document.body.append(d); d.showModal(); const f = d.querySelector('input:not([type=checkbox]),textarea,select'); if (f) { f.focus(); if (f.select) f.select(); } });
const foot = (end, okText, val, cls = 'p') => h('div.foot', btn('취소', () => end(null)), btn(okText, async () => { const x = await val(); if (x !== undefined) end(x); }, cls));
const ask = (title, text, okText, cls = 'no') => dialog(T(title), end => [h('p', text), foot(end, okText, () => true, cls)]);
/** 입력 칸 여러 개: [[이름, 값, 종류/고를 것]] → 값 목록 */
const form = (title, fields, okText = '저장', check) => dialog(T(title), end => {
  const els = fields.map(([n, v, k, ph]) => { const e = Array.isArray(k) ? h('select', k.map(([a, b]) => h('option', { value: a, selected: a === v }, b))) : k === 'area' ? h('textarea', { value: v || '' }) : h('input', { type: k || 'text', value: v || '', placeholder: ph || '', spellcheck: false }); return [n, e]; }); const err = h('p.d', { role: 'alert', style: 'color:var(--danger)' });
  const go = async () => { const v = els.map(x => x[1].value); if (check) try { const m = await check(v); if (m) { err.textContent = m; return; } } catch (x) { err.textContent = x.message; return; } return v; };
  const box = els.map(([n, e]) => { e.addEventListener('keydown', async x => { if (x.key === 'Enter' && e.tagName !== 'TEXTAREA' && !x.isComposing) { x.preventDefault(); const v = await go(); if (v) end(v); } }); return h('label', h('span', T(n)), e); }); return [...box, err, foot(end, okText, go)];
});

// ── 설정 줄: {k:열쇠, t:제목, d:설명, pick|unit|area|ph …}. 종류는 앱의 표(defs)가 정함 ──
const BOUND = new Map(); // 열쇠 → 화면의 칸을 새 값으로 바꾸는 함수들
async function setOpt(k, v) { try { const r = await call('set', k, v); S.opts[k] = v; if (r && r.restart) needRestart(); (BOUND.get(k) || []).forEach(f => f(v)); return true; } catch (e) { toast(e.message === 'value' ? T('쓸 수 없는 값입니다') : e.message); (BOUND.get(k) || []).forEach(f => f(S.opts[k])); return false; } }
function needRestart() { if (document.getElementById('re')) return; document.getElementById('main').prepend(h('div', { id: 're', role: 'status' }, h('span', T('바꾼 것 가운데 일부는 브라우저를 다시 시작해야 적용됩니다. 열린 탭은 그대로 돌아옵니다.')), btn('지금 다시 시작', () => call('restart'), 'p'))); }
function control(r) {
  const k = r.k, d = S.defs[k] || {}, v = S.opts[k]; let e, put; const lab = { 'aria-label': T(r.t) };
  if (r.pick) { e = h('select', { ...lab, onchange: () => setOpt(k, typeof v === 'number' ? +e.value : e.value) }, r.pick.map(([a, b]) => h('option', { value: String(a) }, T(b)))); put = x => { e.value = String(x); }; }
  else if (typeof v === 'boolean') { e = h('input.sw', { ...lab, type: 'checkbox', role: 'switch', onchange: () => setOpt(k, e.checked) }); put = x => { e.checked = x; }; }
  else if (typeof v === 'number') { const n = h('input', { ...lab, type: 'number', min: d.min, max: d.max, onchange: () => { const q = Math.max(d.min, Math.min(d.max, +n.value || 0)); n.value = q; setOpt(k, q); } }); e = r.unit ? h('div.ctl', n, h('span.d', T(r.unit))) : n; put = x => { n.value = x; }; }
  else if (r.area) { e = h('textarea', { ...lab, cls: r.code ? 'code' : '', spellcheck: false, placeholder: r.ph ? T(r.ph) : '', onchange: () => setOpt(k, e.value) }); put = x => { e.value = x; }; }
  else { e = h('input', { ...lab, type: 'text', spellcheck: false, placeholder: r.ph ? T(r.ph) : '', style: 'width:270px', onchange: () => setOpt(k, e.value.trim()) }); put = x => { e.value = x; }; }
  put(v); if (!BOUND.has(k)) BOUND.set(k, []); BOUND.get(k).push(put); return e;
}
function row(r) {
  if (r instanceof Node) return r; if (r.el) return h('div.row', { cls: r.col ? 'col' : '' }, h('div.g', r.t ? h('div.t', T(r.t)) : null, r.d ? h('div.d', T(r.d)) : null), h('div.ctl', r.el()));
  const d = S.defs[r.k] || {}, w = h('div.row', { cls: r.area ? 'col' : '', 'data-k': r.k }, h('div.g', h('div.t', T(r.t), d.r ? h('span.re', T('다시 시작 필요')) : null), r.d ? h('div.d', T(r.d)) : null)); w.append(r.area ? control(r) : h('div.ctl', control(r))); if (r.on) { const [k, v] = r.on, f = x => { w.hidden = x !== v; }; f(S.opts[k]); if (!BOUND.has(k)) BOUND.set(k, []); BOUND.get(k).push(f); } return w;
}
const rows = l => card(...l.map(row));
/** 설정 묶음 [[제목, 줄…]…] 을 그림. 찾기에도 쓰임 */
const SETS = {}; const sets = page => SETS[page].flatMap(([t, ...l]) => [t ? h2(t) : null, rows(l)]);

// ── 때 · 크기 ──
const loc = () => S.en ? 'en-US' : 'ko-KR', day = t => new Date(t).toLocaleDateString(loc(), { year: 'numeric', month: 'long', day: 'numeric', weekday: 'short' }), hm = t => new Date(t).toLocaleTimeString(loc(), { hour: '2-digit', minute: '2-digit' }), when = t => t ? new Date(t).toLocaleString(loc(), { dateStyle: 'medium', timeStyle: 'short' }) : '—';
const mb = v => v >= 1024 ? (v / 1024).toFixed(1) + ' GB' : Math.round(v) + ' MB', size = b => b >= 1048576 ? mb(b / 1048576) : Math.ceil(b / 1024) + ' KB', nf = n => Number(n || 0).toLocaleString(loc());

// ── 이동 ──
const NAV = [['내 자료', ['bookmarks', 'history', 'path', 'downloads', 'follow', 'fixes', 'board', 'sessions', 'profiles', 'nowapps', 'sync']], ['설정', ['settings', 'shields', 'youtube', 'sites', 'risks', 'privacy', 'passwords', 'search', 'learned', 'keys', 'look', 'about']], ['도구', ['tasks', 'sound', 'perf', 'extensions', 'scripts', 'dev', 'flags', 'labs']]];
let cur = '', stopPage = null, gen = 0; const alive = g => g === gen;
/** 화면을 떠날 때까지만 되풀이 */
const every = (ms, f) => { const g = gen; const go = async () => { if (!alive(g)) return; if (!document.hidden) try { await f(); } catch (e) { } if (alive(g)) setTimeout(go, ms); }; setTimeout(go, ms); };
const parts = () => { const s = decodeURIComponent(location.hash.slice(1)) || 'settings', i = s.search(/[/?#]/); return i < 0 ? [s, ''] : [s.slice(0, i), s.slice(i + 1)]; };
async function show() {
  const [p, sub] = parts(), g = ++gen, main = document.getElementById('main'); cur = PAGES[p] ? p : 'settings'; BOUND.clear(); document.querySelectorAll('#menu a').forEach(a => { const o = a.dataset.p === cur; a.classList.toggle('on', o); o ? a.setAttribute('aria-current', 'page') : a.removeAttribute('aria-current'); });
  document.body.classList.toggle('wide', ['bookmarks', 'history', 'tasks', 'dev', 'board'].includes(cur)); const box = h('div'), info = S.pages[cur]; document.title = info ? T(info[0]) : 'ConNet'; if (cur !== 'welcome' && sub !== 'side') box.append(h('h1', info ? T(info[0]) : ''));
  document.getElementById('nav').hidden = cur === 'welcome' || sub === 'side'; document.body.classList.toggle('side', sub === 'side'); 
  try { await PAGES[cur](box, sub, g); } catch (e) { box.append(h('p', T('이 화면을 여는 중에 문제가 생겼습니다') + ': ' + e.message)); console.error(e); } if (!alive(g)) return; main.replaceChildren(box); scrollTo(0, 0); if (S.restart) needRestart(); main.focus({ preventScroll: true });
}
const again = () => show(), goto = p => { location.hash = p; };
function find(q) {
  const main = document.getElementById('main'), w = q.toLowerCase().split(/\s+/).filter(Boolean); ++gen; BOUND.clear(); const out = []; let n = 0;
  for (const p in SETS) { const l = SETS[p].flatMap(([t, ...r]) => r.filter(x => !(x instanceof Node) && x.t).filter(x => { const s = [t, x.t, x.d || '', S.pages[p][0]].map(y => T(y)).join(' ').toLowerCase(); return w.every(z => s.includes(z)); })); if (l.length) { n += l.length; out.push(h('h2', h('a', { href: '#' + p }, T(S.pages[p][0]))), rows(l)); } }
  main.replaceChildren(h('h1', T('설정 찾기')), h('p.lead', T('{0}개를 찾았습니다', n)), ...out);
}
function skin(s) { const r = document.documentElement, c = s.c; for (const k in c) r.style.setProperty('--' + k, c[k]); r.style.setProperty('--r', s.radius + 'px'); r.style.setProperty('--hover', `color-mix(in srgb,${c.surface},${c.text} ${s.dark ? 9 : 5}%)`); r.style.setProperty('--hoverw', `color-mix(in srgb,${c.window},${c.text} ${s.dark ? 9 : 6}%)`); r.style.colorScheme = s.dark ? 'dark' : 'light'; r.dataset.density = s.density; s.claude ? r.dataset.claude = '1' : delete r.dataset.claude; S.skin = s; }
async function boot() {
  const d = await call('init'); Object.assign(S, { opts: d.opts, defs: d.defs, dict: d.dict, en: d.en, ver: d.ver, engine: d.engine, priv: d.priv }); d.pages.forEach(p => { S.pages[p[0]] = [p[1], p[2]]; }); skin(d.skin); document.documentElement.lang = d.en ? 'en' : 'ko'; S.restart = await call('restart?');
  const nav = document.getElementById('nav'), q = h('input', { type: 'search', placeholder: T('설정 찾기'), 'aria-label': T('설정 찾기'), oninput: () => { q.value.trim() ? find(q.value.trim()) : show(); } });
  const menu = h('div', { id: 'menu', hidden: true }, NAV.map(([t, l]) => h('div', h('h3', T(t)), l.map(p => h('a', { href: '#' + p, 'data-p': p, onclick: () => { q.value = ''; flip(false); if (parts()[0] === p) show(); } }, ic(S.pages[p][1]), T(S.pages[p][0]))))));
  const mb0 = h('button.open', { type: 'button', 'aria-expanded': 'false', 'aria-controls': 'menu', onclick: () => flip(menu.hidden) }, ic('\uE8FD'), T('화면 고르기')), flip = o => { menu.hidden = !o; mb0.setAttribute('aria-expanded', String(o)); if (o) (menu.querySelector('.on') || menu.querySelector('a')).focus(); };
  addEventListener('mousedown', e => { if (!menu.hidden && !menu.contains(e.target) && !mb0.contains(e.target)) flip(false); }); menu.addEventListener('keydown', e => { const l = [...menu.querySelectorAll('a')], i = l.indexOf(document.activeElement); if (e.key === 'Escape') { flip(false); mb0.focus(); } else if (e.key === 'ArrowDown' || e.key === 'ArrowUp') { e.preventDefault(); l[(i + (e.key === 'ArrowDown' ? 1 : l.length - 1)) % l.length].focus(); } });
  nav.setAttribute('aria-label', T('페이지')); nav.replaceChildren(mb0, q, menu);
  addEventListener('hashchange', () => { q.value = ''; show(); }); on('skin', skin); on('opt', async k => { if (k === 'lang') { location.reload(); return; } const v = await call('get', k); if (S.opts[k] === v) return; S.opts[k] = v; (BOUND.get(k) || []).forEach(f => f(v)); });
  addEventListener('keydown', e => { if (e.key === 'f' && e.ctrlKey) { const s = document.querySelector('main input[type=search]') || q; s.focus(); s.select(); e.preventDefault(); } }); await show();
}
