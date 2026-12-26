(async (s, color) => {
  // 모아 둔 글이 있던 자리로: 앞뒤 글까지 맞는 곳 → 선택자 → 높이. 늦게 그려지는 페이지는 6초까지 기다림
  const D = document, look = /*FIND*/null, q = (s.q || '').trim(), wait = ms => new Promise(r => setTimeout(r, ms));
  if (s.v > 0) (async () => { for (let i = 0; i < 60; i++) { const v = [...D.querySelectorAll('video')].find(e => Math.abs(e.duration - s.d) < 3); if (v) { if (Math.abs(v.currentTime - s.v) > 3) v.currentTime = s.v; return; } await wait(500); } })();   // 보던 영상의 때
  let r = null; for (let i = 0; q && i < 24 && !(r = look()(s)); i++) await wait(250);
  if (r) {
    const h = r.startContainer.parentElement || D.body;
    if (s.top >= 0) { const go = () => { const b = r.getClientRects()[0]; if (b) scrollBy(0, b.top - Math.min(s.top, innerHeight * .7)); }; h.scrollIntoView({ block: 'start' }); go(); const at = scrollY; setTimeout(() => { if (Math.abs(scrollY - at) < 2) go(); }, 900); }   // 읽던 줄이 화면의 같은 높이에. 그림이 늦게 와서 밀렸으면 한 번 더
    else h.scrollIntoView({ block: 'center' });
    const sh = new CSSStyleSheet(); sh.replaceSync(`::highlight(cn-spot){background-color:color-mix(in srgb,${color} 35%,transparent)}`); D.adoptedStyleSheets = [...D.adoptedStyleSheets, sh]; CSS.highlights.set('cn-spot', new Highlight(r));
    const off = () => { CSS.highlights.delete('cn-spot'); D.adoptedStyleSheets = D.adoptedStyleSheets.filter(x => x !== sh); removeEventListener('pointerdown', off, true); }; addEventListener('pointerdown', off, true); setTimeout(off, 15000); return 'text';
  }
  let e = null; try { e = s.sel && D.querySelector(s.sel); } catch (x) { } if (e && e.getClientRects().length) { e.scrollIntoView({ block: 'center' }); const o = e.style.outline; e.style.outline = '2px solid ' + color; setTimeout(() => { e.style.outline = o; }, 6000); return q ? 'near' : 'part'; } scrollTo(0, s.y || 0); return 'y';
})
