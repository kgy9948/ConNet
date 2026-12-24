// 고친 규칙을 페이지에 적용 (격리된 공간). 색 · 숫자는 앱이 확인한 값만 오고, 글은 글로만 들어감
if (!globalThis.__fx) globalThis.__fx = (() => {
  const D = document, sheet = new CSSStyleSheet(), saved = new Map(), inline = new Set(), looked = new Set(); let rules = [], mo = null, tm = 0;
  const q = s => { try { return D.querySelector(s); } catch (e) { return null; } }, flat = s => (s || '').replace(/\s+/g, ' ').trim(), px = v => Math.round(v * 100) / 100 + 'px';
  const css = () => {
    const out = []; for (const r of rules) {
      const s = r.sel; if ((r.do === 'move' || r.do === 'size') && !looked.has(s)) { const e = q(s); if (e) { looked.add(s); if (getComputedStyle(e).display === 'inline') inline.add(s); } } const il = inline.has(s) ? 'display:inline-block!important;' : '';
      if (r.do === 'hide') out.push(`${s}{display:none!important}`); else if (r.do === 'move') out.push(`${s}{${il}translate:${px(r.x)} ${px(r.y)}!important}`); else if (r.do === 'size') out.push(`${s}{${il}box-sizing:border-box!important;${r.w > 0 ? `width:${px(r.w)}!important;min-width:0!important;max-width:none!important;` : ''}${r.h > 0 ? `height:${px(r.h)}!important;min-height:0!important;max-height:none!important;` : ''}}`);
      else if (r.do === 'zoom') out.push(`${s}{zoom:${+r.z}!important}`); else if (r.do === 'color') { if (r.fg) out.push(`${s},${s} *{color:${r.fg}!important}`); if (r.bg) out.push(`${s}{background:${r.bg}!important}`); } else if (r.do === 'text') out.push(`${s}{white-space:pre-line!important}`);
    }
    sheet.replaceSync(''); for (const x of out) try { sheet.insertRule(x, sheet.cssRules.length); } catch (e) { } const has = D.adoptedStyleSheets.includes(sheet); if (out.length && !has) D.adoptedStyleSheets = [...D.adoptedStyleSheets, sheet]; else if (!out.length && has) D.adoptedStyleSheets = D.adoptedStyleSheets.filter(x => x !== sheet);
  };
  const texts = e => { const l = [], w = D.createTreeWalker(e, NodeFilter.SHOW_TEXT); while (w.nextNode()) if (w.currentNode.data.trim() && !/^(script|style)$/i.test(w.currentNode.parentElement?.localName || '')) l.push(w.currentNode); return l; };
  const put = r => {
    const e = q(r.sel); if (!e) return; let s = saved.get(e); if (s && (s.n > 300 || s.r.id !== r.id && s.r.do !== r.do)) { if (s.n > 300) return; back(e); s = null; } if (/^input$/i.test(e.localName)) { if (e.value !== r.text) { if (!s) saved.set(e, s = { r, n: 0, v: e.value }); s.n++; e.value = r.text; } return; }
    if (r.do === 'text') { if (e.textContent === r.text) return; if (!s) saved.set(e, s = { r, n: 0 }); s.nodes = [...e.childNodes].length === 1 && s.mine === e.firstChild && s.nodes ? s.nodes : [...e.childNodes]; s.n++; e.textContent = r.text; s.mine = e.firstChild; }
    else { const l = texts(e); if (!s && !l.length) { const t = D.createTextNode(r.text); saved.set(e, { r, n: 1, add: t }); e.append(t); return; } const mk = n => /^\s*/.exec(n.data)[0] + r.text + /\s*$/.exec(n.data)[0]; if (l.length === 1 && l[0].data.trim() === r.text.trim()) return; if (!s) saved.set(e, s = { r, n: 0, vals: new Map() }); if (!s.vals) return; s.n++; l.forEach((n, i) => { if (!i && n.data.trim() === r.text.trim()) return; s.vals.set(n, n.data); n.data = i ? '' : mk(n); }); }
  };
  const back = e => { const s = saved.get(e); saved.delete(e); if (!s) return; if (s.v !== undefined) e.value = s.v; else if (s.add) s.add.remove(); else if (s.vals) for (const [n, v] of s.vals) n.data = v; else if (s.nodes && (e.firstChild === s.mine || !e.firstChild)) e.replaceChildren(...s.nodes); };
  const run = () => { tm = 0; const t = rules.filter(r => r.do === 'text' || r.do === 'name'); for (const r of t) put(r); if (rules.some(r => (r.do === 'move' || r.do === 'size') && !looked.has(r.sel) && q(r.sel))) css(); if (mo) mo.takeRecords(); };
  const set = l => {
    rules = l; for (const [e, s] of [...saved]) { const r = l.find(x => x.id === s.r.id); if (!r || r.sel !== s.r.sel || r.text !== s.r.text) back(e); } css(); const need = l.some(r => r.do === 'text' || r.do === 'name' || (r.do === 'move' || r.do === 'size') && !looked.has(r.sel)); if (mo) { mo.disconnect(); mo = null; } run();
    if (need) { mo = new MutationObserver(() => { if (!tm) tm = setTimeout(run, 60); }); mo.observe(D, { childList: true, subtree: true, characterData: true }); } return state();
  };
  /** 찾지 못한 것 · 처음과 글이 달라진 것의 수 */
  const state = () => { let none = 0, diff = 0; const z = s => flat(s).replace(/\d+/g, '0').slice(0, 60); for (const r of rules) { const e = q(r.sel); if (!e) none++; else if (r.was && r.do !== 'text' && r.do !== 'name' && !saved.has(e) && z(e.textContent) !== z(r.was)) diff++; } return { none, diff }; };
  return { set, state, rules: () => rules, orig: e => { const s = saved.get(e); return s ? s.r.text : null; } };
})();
