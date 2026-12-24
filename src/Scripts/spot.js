(async (s, color) => {
  // 모아 둔 글이 있던 자리로: 앞뒤 글까지 맞는 곳 → 선택자 → 높이. 늦게 그려지는 페이지는 6초까지 기다림
  const D = document, bare = t => (t || '').replace(/\s+/g, ''), q = bare(s.q), pre = bare(s.pre), post = bare(s.post), wait = ms => new Promise(r => setTimeout(r, ms));
  const find = () => {
    if (!q || !D.body) return null; const w = D.createTreeWalker(D.body, 4), ns = []; let all = ''; for (let n; (n = w.nextNode());) { if (/^(script|style|noscript|template)$/.test(n.parentNode.localName)) continue; const b = bare(n.data); if (b) { ns.push([all.length, n]); all += b; } if (all.length > 4e6) break; }
    let best = -1, bs = -1; for (let i = all.indexOf(q), c = 0; i >= 0 && c < 500; i = all.indexOf(q, i + 1), c++) { const k = (pre && all.slice(0, i).endsWith(pre) ? 2 : 0) + (post && all.startsWith(post, i + q.length) ? 2 : 0) + (pre && all.slice(Math.max(0, i - 8), i) === pre.slice(-8) ? 1 : 0); if (k > bs) { bs = k; best = i; } } if (best < 0) return null;
    const place = (p, end) => { let lo = 0, hi = ns.length - 1; while (lo < hi) { const m = (lo + hi + 1) >> 1; if (ns[m][0] <= p) lo = m; else hi = m - 1; } const n = ns[lo][1]; let k = p - ns[lo][0], i = 0; for (; i < n.data.length; i++) if (!/\s/.test(n.data[i]) && k-- === 0) break; return [n, end ? i + 1 : i]; };
    const r = D.createRange(); r.setStart(...place(best)); r.setEnd(...place(best + q.length - 1, true)); return r.getClientRects().length ? r : null;
  };
  let r = null; for (let i = 0; q && i < 24 && !(r = find()); i++) await wait(250);
  if (r) {
    (r.startContainer.parentElement || D.body).scrollIntoView({ block: 'center' }); const sh = new CSSStyleSheet(); sh.replaceSync(`::highlight(cn-spot){background-color:color-mix(in srgb,${color} 35%,transparent)}`); D.adoptedStyleSheets = [...D.adoptedStyleSheets, sh]; CSS.highlights.set('cn-spot', new Highlight(r));
    const off = () => { CSS.highlights.delete('cn-spot'); D.adoptedStyleSheets = D.adoptedStyleSheets.filter(x => x !== sh); removeEventListener('pointerdown', off, true); }; addEventListener('pointerdown', off, true); setTimeout(off, 15000); return 'text';
  }
  let e = null; try { e = s.sel && D.querySelector(s.sel); } catch (x) { } if (e && e.getClientRects().length) { e.scrollIntoView({ block: 'center' }); const o = e.style.outline; e.style.outline = '2px solid ' + color; setTimeout(() => { e.style.outline = o; }, 6000); return q ? 'near' : 'part'; } scrollTo(0, s.y || 0); return 'y';
})
