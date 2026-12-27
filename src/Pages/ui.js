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
  if (r instanceof Node) return r; if (r.el) return h('div.row', { cls: r.col ? 'col' : '', 'data-s': r.s }, h('div.g', r.t ? h('div.t', T(r.t)) : null, r.d ? h('div.d', T(r.d)) : null), h('div.ctl', r.el()));
  const d = S.defs[r.k] || {}, w = h('div.row', { cls: r.area ? 'col' : '', 'data-k': r.k }, h('div.g', h('div.t', T(r.t), d.r ? h('span.re', T('다시 시작 필요')) : null), r.d ? h('div.d', T(r.d)) : null)); w.append(r.area ? control(r) : h('div.ctl', control(r))); if (r.on) { const [k, v] = r.on, f = x => { w.hidden = x !== v; }; f(S.opts[k]); if (!BOUND.has(k)) BOUND.set(k, []); BOUND.get(k).push(f); } return w;
}
const rows = l => card(...l.map(row));
/** 설정 묶음 [[제목, 줄…]…] 을 그림. 찾기에도 쓰임 */
const SETS = {}; const sets = page => SETS[page].flatMap(([t, ...l]) => [t ? h2(t) : null, rows(l)]);

// ── 때 · 크기 ──
const loc = () => S.en ? 'en-US' : 'ko-KR', day = t => new Date(t).toLocaleDateString(loc(), { year: 'numeric', month: 'long', day: 'numeric', weekday: 'short' }), hm = t => new Date(t).toLocaleTimeString(loc(), { hour: '2-digit', minute: '2-digit' }), when = t => t ? new Date(t).toLocaleString(loc(), { dateStyle: 'medium', timeStyle: 'short' }) : '—';
const mb = v => v >= 1024 ? (v / 1024).toFixed(1) + ' GB' : Math.round(v) + ' MB', size = b => b >= 1048576 ? mb(b / 1048576) : Math.ceil(b / 1024) + ' KB', nf = n => Number(n || 0).toLocaleString(loc());

// ── 이동 ──
const NAV = [['내 자료', ['bookmarks', 'history', 'path', 'downloads', 'follow', 'fixes', 'board', 'later', 'sessions', 'profiles', 'nowapps', 'sync']], ['설정', ['settings', 'shields', 'youtube', 'sites', 'risks', 'privacy', 'network', 'passwords', 'search', 'learned', 'keys', 'look', 'about']], ['도구', ['tasks', 'sound', 'perf', 'extensions', 'scripts', 'dev', 'flags', 'labs']]];
let cur = '', stopPage = null, gen = 0; const alive = g => g === gen;
/** 화면을 떠날 때까지만 되풀이 */
const every = (ms, f) => { const g = gen; const go = async () => { if (!alive(g)) return; if (!document.hidden) try { await f(); } catch (e) { } if (alive(g)) setTimeout(go, ms); }; setTimeout(go, ms); };
const parts = () => { const s = decodeURIComponent(location.hash.slice(1)) || 'settings', i = s.search(/[/?#]/); return i < 0 ? [s, ''] : [s.slice(0, i), s.slice(i + 1)]; };
async function show() {
  const [p, sub] = parts(), g = ++gen, main = document.getElementById('main'); cur = PAGES[p] ? p : 'settings'; BOUND.clear(); document.querySelectorAll('#menu a').forEach(a => { const o = a.dataset.p === cur; a.classList.toggle('on', o); o ? a.setAttribute('aria-current', 'page') : a.removeAttribute('aria-current'); });
  document.body.classList.toggle('wide', ['bookmarks', 'history', 'tasks', 'dev', 'board'].includes(cur)); const box = h('div'), info = S.pages[cur]; document.title = info ? T(info[0]) : 'ConNet'; if (cur !== 'welcome' && sub !== 'side') box.append(h('h1', info ? T(info[0]) : ''));
  document.getElementById('nav').hidden = cur === 'welcome' || sub === 'side'; document.body.classList.toggle('side', sub === 'side'); 
  try { await PAGES[cur](box, sub, g); } catch (e) { box.append(h('p', T('이 화면을 여는 중에 문제가 생겼습니다') + ': ' + e.message)); console.error(e); } if (!alive(g)) return; main.replaceChildren(box); scrollTo(0, 0); spot(sub); if (S.restart) needRestart(); main.focus({ preventScroll: true });
}
/** 주소의 뒷부분이 가리키는 자리로: now://settings/dl · now://privacy/autofill */
const spot = sub => { if (!/^[a-z0-9.]+$/.test(sub || '')) return; const e = document.querySelector(`#main [data-s="${sub}"],#main [data-k="${sub}"]`); if (!e) return; if (e.localName === 'details') e.open = true; e.scrollIntoView({ block: 'center' }); e.classList.add('spot'); setTimeout(() => e.classList.remove('spot'), 2400); };
const again = () => show(), goto = p => { location.hash = p; };
// 화면 이름만으로는 찾기 어려운 말들 (사람들이 치는 말 → 그 화면)
const WORDS = {
  look: '다크 어둡게 밝게 라이트 색 테마 글꼴 크기 배율 탭 위치 세로 탭 옆 도구 막대 아이콘 dark light theme color font size tabs toolbar vertical', settings: '초기화 되돌리기 처음 값 reset 시작 홈 새 탭 언어 번역 확대 배율 줌 start home language translate zoom', shields: '광고 차단 필터 추적 막기 애드블록 adblock ads filter tracker', privacy: '쿠키 권한 카메라 마이크 위치 알림 지문 https dns 비공개 cookie permission camera microphone location notification fingerprint',
  network: 'DNS 암호화 우회 차단 막힌 사이트 접속 DoH warning 광고 차단 dns encrypted bypass blocked https sni', sites: '권한 카메라 마이크 위치 알림 팝업 배율 확대 줌 자바스크립트 쿠키 사이트마다 permission camera microphone location notification popup zoom javascript', passwords: '비밀번호 암호 로그인 계정 자동 채우기 password login autofill', clear: '기록 지우기 캐시 쿠키 삭제 청소 cache cookies delete clear history', risks: '보안 위험 허용 신뢰 인증서 안전하지 않음 경고 trusted certificate warning', search: '검색 엔진 구글 네이버 주소 추천 search engine google suggestions', learned: '자주 추천 자동 완성 completion', keys: '단축키 글쇠 제스처 마우스 키보드 shortcut hotkey gesture mouse keyboard',
  perf: '메모리 속도 느림 재우기 cpu 램 memory speed slow sleep ram', tasks: '작업 관리자 메모리 cpu 프로세스 느림 task manager process memory', bookmarks: '즐겨찾기 가져오기 내보내기 크롬 엣지 favorites import export chrome edge', history: '방문 기록 지난 페이지 history visited', downloads: '다운로드 받은 파일 폴더 downloads files folder', youtube: '유튜브 광고 스폰서 youtube ads sponsor', sessions: '세션 지난 탭 되살리기 복원 창 저장 restore session last tabs', profiles: '프로필 컨테이너 계정 나누기 여러 개 profile container account',
  extensions: '확장 애드온 플러그인 add-on plugin extension', scripts: '스크립트 스타일 유저스크립트 css userscript style', sync: '휴대폰 폰 안드로이드 동기화 맞추기 phone android sync', nowapps: '공유기 내 앱 네트워크 기기 device network', path: '방문 경로 온 길 trail', follow: '바뀌면 알리기 새 글 재고 watch change notify', fixes: '숨긴 요소 고친 페이지 hidden element', board: '모음판 스크랩 clip collect', later: '읽기 목록 이어 보기 책갈피 쪽지 메모 붙이기 포스트잇 reading list read later sticky note', compare: '비교 다른 점 compare diff', sound: '소리 음량 볼륨 음소거 volume mute', flags: '그래픽 gpu 하드웨어 가속 실험 hardware acceleration webgl', labs: '실험실 시험 기능 beta', dev: '개발자 도구 요청 네트워크 f12 developer devtools request', about: '버전 업데이트 문의 오류 신고 라이선스 version update bug report license', welcome: '처음 설정 기본 브라우저 가져오기 default browser setup import'
};
function find(q) {
  const main = document.getElementById('main'), w = q.toLowerCase().split(/\s+/).filter(Boolean); ++gen; BOUND.clear(); const out = []; let n = 0; const hit = s => w.every(z => s.toLowerCase().includes(z));
  const pages = Object.keys(S.pages).filter(p => PAGES[p] && p !== 'engine').map(p => [p, S.pages[p][0], T(S.pages[p][0]) + ' ' + S.pages[p][0]]).filter(([p, k, s]) => hit(s + ' ' + (WORDS[p] || ''))).sort((a, b) => hit(b[2]) - hit(a[2]));
  if (pages.length) { n += pages.length; out.push(h2('화면'), h('div.tiles', pages.map(([p, k]) => h('a.tile', { href: '#' + p }, T(k), ic('\uE76C'))))); }
  for (const p in SETS) { const l = SETS[p].flatMap(([t, ...r]) => r.filter(x => !(x instanceof Node) && x.t).filter(x => hit([t, x.t, x.d || '', S.pages[p][0]].map(y => T(y)).join(' ')))); if (l.length) { n += l.length; out.push(h('h2', h('a', { href: '#' + p }, T(S.pages[p][0]))), rows(l)); } }
  main.replaceChildren(h('h1', T('설정 찾기')), h('p.lead', n ? T('{0}개를 찾았습니다', n) : T('찾는 것이 없습니다. 짧은 낱말로 찾아 보세요. 예: 다크, 확장, 카메라, 캐시')), ...out);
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
