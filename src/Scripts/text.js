((sel, hint) => {
  // 따라가는 부분의 글. 선택자로 못 찾으면 처음 글과 비슷하게 시작하는 가장 작은 요소를 찾음
  const D = document, flat = s => (s || '').replace(/\s+/g, ' ').trim(), zero = s => flat(s).replace(/\d[\d,.]*/g, '0'); let e = null; if (!D.body) return null;
  if (!sel) e = D.body; else { try { e = D.querySelector(sel); } catch (x) { } if (!e && hint) { const h = zero(hint).slice(0, 24); if (h.length > 3) { let at = D.body; for (let go = true; go;) { go = false; for (const c of at.children) if (zero(c.textContent).includes(h)) { at = c; go = true; break; } } if (at !== D.body) { while (at.parentElement !== D.body && !zero(at.textContent).startsWith(h)) at = at.parentElement; if (zero(at.textContent).startsWith(h)) e = at; } } } }
  if (e && e.localName === 'iframe') try { e = e.contentDocument.body || e; } catch (x) { }
  return e ? { text: String(e.innerText || '').slice(0, 600000), title: D.title.slice(0, 300) } : { none: true, title: D.title.slice(0, 300) };
})
