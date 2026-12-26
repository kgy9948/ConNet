(() => {
  // 페이지의 글을 한 벌 읽어 두고, 같은 글이 여럿이면 앞뒤 글까지 맞는 곳을 찾음 (모음판 · 나중에 볼 자리 · 붙인 쪽지가 함께 씀)
  const D = document, bare = t => (t || '').replace(/\s+/g, ''), ns = []; let all = '';
  if (D.body) { const w = D.createTreeWalker(D.body, 4); for (let n; (n = w.nextNode());) { if (/^(script|style|noscript|template)$/.test(n.parentNode.localName)) continue; const b = bare(n.data); if (b) { ns.push([all.length, n]); all += b; } if (all.length > 4e6) break; } }
  const place = (p, end) => { let lo = 0, hi = ns.length - 1; while (lo < hi) { const m = (lo + hi + 1) >> 1; if (ns[m][0] <= p) lo = m; else hi = m - 1; } const n = ns[lo][1]; let k = p - ns[lo][0], i = 0; for (; i < n.data.length; i++) if (!/\s/.test(n.data[i]) && k-- === 0) break; return [n, end ? i + 1 : i]; };
  return s => {
    const q = bare(s.q), pre = bare(s.pre), post = bare(s.post); if (!q || !all) return null; let best = -1, bs = -1;
    for (let i = all.indexOf(q), c = 0; i >= 0 && c < 500; i = all.indexOf(q, i + 1), c++) { const k = (pre && all.slice(0, i).endsWith(pre) ? 2 : 0) + (post && all.startsWith(post, i + q.length) ? 2 : 0) + (pre && all.slice(Math.max(0, i - 8), i) === pre.slice(-8) ? 1 : 0); if (k > bs) { bs = k; best = i; } }
    if (best < 0) return null; const r = D.createRange(); r.setStart(...place(best)); r.setEnd(...place(best + q.length - 1, true)); return r.getClientRects().length ? r : null;
  };
})
