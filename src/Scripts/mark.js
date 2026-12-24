((lines, color) => {
  // 바뀐 줄을 페이지에서 표시: 그 글이 든 가장 작은 요소에 테두리
  const flat = s => (s || '').replace(/\s+/g, ''), D = document; let n = 0, first = null; for (const x of globalThis.__mk || []) { x.style.outline = x.__o || ''; x.style.outlineOffset = ''; } const done = globalThis.__mk = [];
  for (const l of lines.slice(0, 40)) { const w = flat(l); if (w.length < 1) continue; let at = D.body; if (!flat(at.textContent).includes(w)) continue; for (let go = true; go;) { go = false; for (const c of at.children) if (!/^(script|style|noscript|template)$/.test(c.localName) && c.getClientRects().length && flat(c.textContent).includes(w)) { at = c; go = true; break; } } if (at === D.body) continue; n++; if (done.includes(at)) continue; at.__o = at.style.outline; at.style.outline = '2px solid ' + color; at.style.outlineOffset = '2px'; done.push(at); first = first || at; }
  if (first) first.scrollIntoView({ block: 'center' }); return n;
})
