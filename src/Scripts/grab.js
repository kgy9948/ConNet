((kind, x, y, src, href) => {
  // 모음판에 넣을 것 하나를 페이지에서 읽음: 고른 글 · 그림 · 링크 · 표의 줄 (FORMATS.md 8). drag = 방금 끌기 시작한 것
  const D = document, flat = s => (s || '').replace(/\s+/g, ' ').trim(), g = getSelection(), hn = globalThis.__hn, dr = hn && hn.dr, at = () => (kind === 'drag' ? dr && dr[0].deref() : D.elementFromPoint(x, y)) || null; let e = at(); if (e && e.nodeType !== 1) e = e.parentElement;
  const spot = /*CTX*/null;
  const text = () => { if (!g.rangeCount || g.isCollapsed || !flat(String(g))) return null; const r = g.getRangeAt(0); return { k: 'text', text: String(g).replace(/\u00a0/g, ' ').replace(/\n{3,}/g, '\n\n').trim(), spot: spot(null, String(g), r) }; };
  const image = () => { const im = src ? [...D.images].filter(i => i.currentSrc === src || i.src === src).sort((a, b) => (b === e) - (a === e))[0] : e && (e.localName === 'img' ? e : e.querySelector && e.querySelector('img')); const u = im ? im.currentSrc || im.src : src; return u ? { k: 'image', text: flat(im && (im.alt || im.title)), src: u, w: im ? im.naturalWidth : 0, spot: spot(im && im.closest('figure,li,article') || im, '') } : null; };
  const link = () => { const a = href ? [...D.links].filter(l => l.href === href).sort((p, q) => q.contains(e) - p.contains(e))[0] : e && e.closest && e.closest('a[href]'), u = a ? a.href : href; return u ? { k: 'link', text: flat(a && (a.innerText || a.title || (a.querySelector('img') || {}).alt)).slice(0, 300), href: u, spot: spot(a, a ? a.innerText : '') } : null; };
  const row = () => {
    const tr = e && e.closest && e.closest('tr,[role=row]'); if (!tr) return null; const cells = t => { const o = []; for (const c of t.localName === 'tr' ? t.cells : t.querySelectorAll('[role=cell],[role=gridcell],[role=columnheader],[role=rowheader]')) { o.push(flat(c.innerText)); for (let i = 1; i < Math.min(20, c.colSpan || 1); i++) o.push(''); } return o; };
    const cols = cells(tr), t = tr.closest('table,[role=table],[role=grid]'); if (!cols.some(c => c)) return null; const all = t ? [...t.querySelectorAll('tr,[role=row]')].filter(q => q.closest('table,[role=table],[role=grid]') === t) : [], h = all.filter(q => q !== tr && (q.closest('thead') || [...(q.cells || q.children)].every(c => c.localName === 'th' || c.getAttribute('role') === 'columnheader')) && cells(q).length === cols.length).pop();
    return { k: 'row', cols, heads: h ? cells(h) : [], spot: spot(tr, tr.innerText) };
  };
  const page = () => ({ k: 'link', text: flat(D.title), href: location.href });
  if (kind === 'drag') { if (!dr || Date.now() - dr[1] > 120000) return null; const s = text(); if (s && dr[2]) return s; const m = e && e.localName === 'img' ? image() : null; return m || link() || image(); }
  return kind === 'text' ? text() : kind === 'image' ? image() : kind === 'link' ? link() : kind === 'row' ? row() : text() || page();
})
