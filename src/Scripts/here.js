((kind, x, y) => {
  // 지금 자리 하나 (FORMATS.md 10). later = 지금 읽고 있는 줄 · note = 고른 글이나 누른 곳
  const D = document, ctx = /*CTX*/null, flat = s => (s || '').replace(/\s+/g, ' ').trim(), H = innerHeight, g = getSelection();
  const words = r => { const t = flat(String(r)); return t && r.getClientRects().length ? t : ''; }, stuck = e => { for (; e && e !== D.body && e !== D.documentElement; e = e.parentElement) if (/fixed|sticky/.test(getComputedStyle(e).position)) return true; return false; };
  const block = n => { let e = n.parentElement; while (e && e !== D.body && /^(inline|contents)/.test(getComputedStyle(e).display)) e = e.parentElement; return e || D.body; };
  /** 그 점의 글자에서 문단의 끝까지 (max 자) */
  const line = (px, py, max) => {
    const c = D.caretRangeFromPoint(px, py), n = c && c.startContainer; if (!n || n.nodeType !== 3 || !flat(n.data)) return null; const b = block(n), r = D.createRange(); let o = c.startOffset, left = max;
    const a = D.caretRangeFromPoint(Math.max(1, b.getBoundingClientRect().left + 2), py); let from = n; if (a && a.startContainer.nodeType === 3 && b.contains(a.startContainer) && a.compareBoundaryPoints(0, c) < 0) { from = a.startContainer; o = a.startOffset; }   // 그 줄의 첫 글자부터
    r.setStart(from, o); const w = D.createTreeWalker(b, 4); w.currentNode = from; let last = from, end = o; for (let m = from; m && left > 0; m = w.nextNode(), o = 0) { const k = Math.min(left, m.data.length - o); last = m; end = o + k; left -= k; } r.setEnd(last, end); return r;
  };
  if (kind === 'note') {
    if (g.rangeCount && !g.isCollapsed) { const r = g.getRangeAt(0), t = words(r); if (t) return ctx(null, t, r); }
    const c = D.caretRangeFromPoint(x, y), n = c && c.startContainer; if (n && n.nodeType === 3 && flat(n.data)) {
      const r = D.createRange(); r.selectNodeContents(n); if ([...r.getClientRects()].some(b => y >= b.top - 4 && y <= b.bottom + 4 && x >= b.left - 40 && x <= b.right + 40)) { const d = n.data, at = c.startOffset; let a = at, z = at; while (a > 0 && at - a < 60 && !/[.!?。\n]/.test(d[a - 1])) a--; while (z < d.length && z - at < 60 && !/[.!?。\n]/.test(d[z])) z++; r.setStart(n, a); r.setEnd(n, z); const t = words(r); if (t.length > 1) return ctx(null, t, r); }
    }
    const e = D.elementFromPoint(x, y), s = e && e !== D.documentElement ? ctx(e, '') : { q: '', pre: '', post: '', sel: '' }; s.y = Math.round(scrollY + y); if (s.sel) { const b = e.getBoundingClientRect(), f = (v, m) => m ? Math.round(v / m * 1000) / 1000 : 0; s.fx = f(x - b.left, b.width); s.fy = f(y - b.top, b.height); } return s;
  }
  let s = null, box = null; for (const min of [25, 4]) for (let py = 6; py < H * .75 && !s; py += 14) for (const f of [.5, .3, .7]) {
    const e = D.elementFromPoint(innerWidth * f, py); if (!e || e.closest('nav,header,aside,button,[role=navigation],[role=toolbar]') || stuck(e)) continue; const r = line(innerWidth * f, py, 120); if (!r) continue; const k = block(r.startContainer), b = r.getClientRects()[0], t = words(r); if (!b || b.top < 0 || t.length < 2 || flat(k.innerText).length < min) continue; s = ctx(null, t, r); s.top = Math.round(b.top); box = k; break;
  }
  s = s || { q: '', pre: '', post: '', sel: '', y: Math.round(scrollY) }; let sc = box; while (sc && sc !== D.body && sc !== D.documentElement && !(sc.scrollHeight > sc.clientHeight + 40 && /auto|scroll/.test(getComputedStyle(sc).overflowY))) sc = sc.parentElement; if (!sc || sc === D.body) sc = D.scrollingElement || D.documentElement;
  s.p = Math.max(0, Math.min(100, Math.round((sc.scrollTop + sc.clientHeight) / Math.max(1, sc.scrollHeight) * 100)));
  const v = [...D.querySelectorAll('video')].filter(e => e.currentTime > 5 && e.duration > 60 && isFinite(e.duration)).map(e => [e, e.getBoundingClientRect()]).filter(([, r]) => r.width > 200).sort((a, b) => b[1].width * b[1].height - a[1].width * a[1].height)[0]; if (v) { s.v = Math.floor(v[0].currentTime); s.d = Math.round(v[0].duration); }
  return s;
})
