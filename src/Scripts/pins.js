(say => {
  // 페이지에 붙인 쪽지를 보여 줌. 글은 닫힌 그늘 뿌리 안에 있어 페이지가 읽을 수 없고, 쓰고 고치는 일은 페이지 밖(앱)에서 함
  const D = document, look = /*FIND*/null, HL = globalThis.Highlight && globalThis.CSS && CSS.highlights, el = (t, c, x) => { const e = D.createElement(t); if (c) e.className = c; if (x) e.textContent = x; return e; };
  let L = [], host = null, root = null, C = {}, W = {}, tm = 0, tries = 0, sheet = null, hs = null, raf = 0, ob = null, drag = null, want = null, wait = 0; const at = new Map(), cards = new Map();
  const look0 = c => `:host{all:initial}.n{position:absolute;box-sizing:border-box;font:14px/1.5 'Segoe UI','Malgun Gothic',Roboto,sans-serif;color:${c.text}}.m{all:unset;box-sizing:border-box;display:block;width:30px;height:30px;cursor:pointer;background:${c.accent};border:2px solid ${c.surface};border-radius:4px 4px 4px 14px;box-shadow:0 1px 4px #0006}.m::after{content:'';display:block;margin:7px 5px;height:8px;border:solid ${c.onAccent};border-width:2px 0}.k{width:min(250px,86vw);background:${c.surface};border:1px solid ${c.ctl};border-left:4px solid ${c.accent};border-radius:6px;box-shadow:0 2px 10px #0004;overflow:hidden}.t{padding:9px 12px 4px;white-space:pre-wrap;word-break:keep-all;overflow-wrap:anywhere;max-height:min(260px,50vh);overflow:auto;user-select:text}.l{padding:6px 12px 0;color:${c.sub};font-size:12px}.b{display:flex;gap:2px;padding:2px 4px 4px;align-items:center;cursor:move;touch-action:none}.b button{all:unset;box-sizing:border-box;padding:6px 9px;border-radius:6px;font-size:12.5px;color:${c.sub};cursor:pointer;min-height:32px;display:flex;align-items:center}.b button:hover{background:${c.surface2};color:${c.text}}button:focus-visible{outline:2px solid ${c.accent};outline-offset:-2px}.b i{flex:1}[hidden]{display:none}@media print{.n{display:none}}`;
  const make = () => {
    if (!host) { host = el('div'); host.style.cssText = 'all:initial;position:absolute;left:0;top:0;width:0;height:0;z-index:2147483600'; root = host.attachShadow({ mode: 'closed' }); sheet = new CSSStyleSheet(); root.adoptedStyleSheets = [sheet]; for (const t of ['pointerdown', 'pointerup', 'mousedown', 'mouseup', 'click', 'dblclick', 'touchstart', 'touchend', 'keydown', 'keyup', 'contextmenu']) host.addEventListener(t, e => e.stopPropagation()); } if (!host.isConnected) D.documentElement.append(host);
  };
  /** 붙은 자리 (보이는 화면의 좌표). 글이 없으면 부분, 부분도 없으면 높이만 */
  const seat = n => {
    const a = at.get(n.id), s = n.spot || {}; if (a) { const l = [...a.getClientRects()].filter(b => b.width || b.height), b = l[l.length - 1]; if (b) return { x: b.right, y: l[0].top, b, ok: true }; }
    let e = null; try { e = s.sel ? D.querySelector(s.sel) : null; } catch (x) { } if (e && !s.q && e.getClientRects().length) { const b = e.getBoundingClientRect(); return { x: b.left + b.width * (s.fx || 0), y: b.top + b.height * (s.fy || 0), ok: true }; }
    return { x: 8, y: (s.y || 0) - scrollY, ok: !s.q && !s.sel };
  };
  const card = n => {
    const d = el('div', 'n'); if (n.shut) { const m = el('button', 'm'); m.type = 'button'; m.setAttribute('aria-label', W.open + ': ' + n.text.slice(0, 60)); m.title = n.text.slice(0, 200); m.onclick = e => { if (e.isTrusted) { n.shut = false; draw(); say({ op: 'shut', id: n.id, v: false }); } }; d.append(m); return d; }
    d.classList.add('k'); d.setAttribute('role', 'note'); const lost = el('div', 'l', W.lost), b = el('div', 'b'), B = (t, f) => { const x = el('button', '', t); x.type = 'button'; x.onclick = e => { if (e.isTrusted) f(); }; b.append(x); }; lost.hidden = true; d.append(el('div', 't', n.text), lost, b); d.lost = lost;
    B(W.edit, () => say({ op: 'edit', id: n.id })); B(W.fold, () => { n.shut = true; draw(); say({ op: 'shut', id: n.id, v: true }); }); b.append(el('i')); B(W.del, () => say({ op: 'del', id: n.id })); b.title = W.move;
    b.addEventListener('pointerdown', e => { if (!e.isTrusted || e.target.localName === 'button') return; drag = [n, e.clientX, e.clientY, n.dx || 0, n.dy || 0]; b.setPointerCapture(e.pointerId); }); const to = e => { if (!drag) return; n.dx = Math.round(drag[3] + e.clientX - drag[1]); n.dy = Math.round(drag[4] + e.clientY - drag[2]); place(); }; b.addEventListener('pointermove', to);
    const up = () => { const q = drag; drag = null; if (q && (q[3] !== (n.dx || 0) || q[4] !== (n.dy || 0))) say({ op: 'move', id: n.id, dx: n.dx, dy: n.dy }); }; b.addEventListener('pointerup', e => { to(e); up(); });   // 마지막 움직임이 합쳐져 빠져도 손을 뗀 자리에
    b.addEventListener('pointercancel', up); return d;
  };
  const place = () => {
    raf = 0; const vw = D.documentElement.clientWidth, o = host.getBoundingClientRect(); let miss = 0; for (const n of L) {
      const d = cards.get(n.id); if (!d) continue; const s = seat(n); if (!s.ok) miss++; if (d.lost) d.lost.hidden = s.ok; const w = d.offsetWidth || 30; let x = s.x + 8 + (n.dx || 0), y = s.y + (n.dy || 0); if (x + w > vw - 6) { x = vw - w - 6; if (s.b && !n.dy) y = s.b.bottom + 6; }
      d.style.left = Math.round(Math.max(4, x) - o.left) + 'px'; d.style.top = Math.round(Math.max(4 - scrollY, y) - o.top) + 'px';
    } return miss;
  };
  const soon = () => { if (!raf) raf = requestAnimationFrame(place); };
  const seek = () => { const f = look(), rs = []; at.clear(); for (const n of L) { const r = n.spot && n.spot.q ? f(n.spot) : null; if (r) { at.set(n.id, r); rs.push(r); } } if (HL) rs.length ? HL.set('cn-pin', new Highlight(...rs)) : HL.delete('cn-pin'); };
  const draw = () => { root.replaceChildren(); cards.clear(); for (const n of L) { const d = card(n); cards.set(n.id, d); root.append(d); } place(); };
  const paint = () => { sheet.replaceSync(look0(C)); try { if (!hs) { hs = new CSSStyleSheet(); D.adoptedStyleSheets = [...D.adoptedStyleSheets, hs]; } hs.replaceSync(`::highlight(cn-pin){background-color:color-mix(in srgb,${C.accent} 22%,transparent)}`); } catch (e) { } };
  /** 늦게 그려지거나 스스로 바뀌는 페이지: 못 찾은 것이 있으면 조금씩 더 찾아 봄 */
  const later = () => { clearTimeout(tm); if (L.length) tm = setTimeout(() => { if (!D.hidden && !drag) { make(); if (place() && tries++ < 12 || [...at.values()].some(r => !r.getClientRects().length)) { seek(); place(); } } later(); }, tries < 12 ? 700 : 3000); };
  const end = () => { clearTimeout(tm); if (host) host.remove(); at.clear(); cards.clear(); if (HL) HL.delete('cn-pin'); if (ob) { ob.disconnect(); ob = null; removeEventListener('scroll', soon, true); removeEventListener('resize', soon); } };
  /** 문서가 아직 비어 있을 때(뿌리나 몸통이 없음) 부르면 생기는 대로 */
  const set = (l, c, w) => { clearTimeout(wait); L = l; C = c; W = w; tries = 0; if (!l.length) { end(); return 0; } if (!D.body) { L = []; wait = setTimeout(() => set(l, c, w), 40); return 0; } make(); paint(); seek(); draw(); if (!ob) { ob = new ResizeObserver(soon); ob.observe(D.body || D.documentElement); addEventListener('scroll', soon, { capture: true, passive: true }); addEventListener('resize', soon); } later(); if (want) { const id = want; want = null; show(id); } return L.filter(n => !seat(n).ok).length; };
  const show = id => { const n = L.find(x => x.id === id); if (!n) { want = id; return false; } if (D.readyState === 'loading') { D.addEventListener('DOMContentLoaded', () => show(id), { once: true }); return false; } if (n.shut) { n.shut = false; draw(); } const a = at.get(id); if (a) (a.startContainer.parentElement || D.body).scrollIntoView({ block: 'center' }); else scrollBy(0, seat(n).y - innerHeight * .35); place(); const d = cards.get(id); if (d) d.animate([{ outline: '3px solid ' + C.accent }, { outline: '3px solid transparent' }], 1600); return seat(n).ok; };
  return {
    set, show,
    test() { return L.map(n => { const d = cards.get(n.id), b = d.getBoundingClientRect(), k = x => { const q = x.getBoundingClientRect(); return [x.textContent, Math.round(q.x + q.width / 2), Math.round(q.y + q.height / 2)]; }; return { id: n.id, text: n.text, shut: !!n.shut, ok: seat(n).ok, at: at.has(n.id) ? String(at.get(n.id)) : '', r: [b.x, b.y, b.width, b.height].map(Math.round), b: [...d.querySelectorAll('button,.b i')].map(k) }; }); }
  };
})
