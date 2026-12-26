((n, q, r) => {
  // 페이지의 한 자리: 글 그대로 + 앞뒤 30자 + 선택자 + 높이 (FORMATS.md 8 의 spot)
  const D = document, sel = /*SEL*/null, flat = s => (s || '').replace(/\s+/g, ' ').trim(); let pre = '', post = '';
  /** 범위의 글 (스크립트 · 스타일은 빼고: 찾을 때도 세지 않으므로) */
  const words = (b, g) => { let s = ''; const w = D.createTreeWalker(b, 4); for (let t; s.length < 1e5 && (t = w.nextNode());) { if (!g.intersectsNode(t) || /^(script|style|noscript|template)$/.test(t.parentNode.localName)) continue; s += t.data.slice(t === g.startContainer ? g.startOffset : 0, t === g.endContainer ? g.endOffset : undefined); } return s; };
  if (r) { let b = r.commonAncestorContainer; if (b.nodeType !== 1) b = b.parentElement; for (let i = 0; i < 5 && b.parentElement && b !== D.body && b.textContent.length < q.length + 80; i++) b = b.parentElement; const a = D.createRange(), z = D.createRange(); a.setStart(b, 0); a.setEnd(r.startContainer, r.startOffset); z.setStart(r.endContainer, r.endOffset); z.setEnd(b, b.childNodes.length); pre = flat(words(b, a)).slice(-30); post = flat(words(b, z)).slice(0, 30); n = b; }
  return { q: flat(q).slice(0, 200), pre, post, sel: n ? sel(n) : '', y: Math.round(scrollY) };
})
