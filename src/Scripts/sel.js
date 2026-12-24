(e => {
  // 요소 하나만 가리키는 선택자 (FORMATS.md 5): 고유한 #id → 태그 + 클래스 둘까지 → 위로 올라가며 nth-of-type
  const D = document, good = s => /^[A-Za-z_][\w-]{0,60}$/.test(s) && !/\d{4,}|[a-f0-9]{8,}/i.test(s), one = s => { try { const l = D.querySelectorAll(s); return l.length === 1 && l[0] === e; } catch (x) { return false; } };
  if (!e || e.nodeType !== 1 || e === D.documentElement) return ''; if (e === D.body) return 'body'; const cs = [...e.classList].filter(good).slice(0, 8), n = e.localName; if (e.id && good(e.id) && one('#' + e.id)) return '#' + e.id;
  for (const c of cs) if (one(n + '.' + c)) return n + '.' + c; for (let i = 0; i < cs.length; i++) for (let j = i + 1; j < cs.length; j++) if (one(n + '.' + cs[i] + '.' + cs[j])) return n + '.' + cs[i] + '.' + cs[j];
  const p = []; for (let x = e; x && x !== D.body && x !== D.documentElement; x = x.parentElement) { if (x !== e && x.id && good(x.id) && D.querySelectorAll('#' + x.id).length === 1) { const s = ['#' + x.id, ...p].join(' > '); if (one(s) && s.length <= 400) return s; } const l = x.parentElement ? [...x.parentElement.children].filter(y => y.localName === x.localName) : [x]; p.unshift(x.localName + (l.length > 1 ? `:nth-of-type(${l.indexOf(x) + 1})` : '')); }
  const s = ['body', ...p].join(' > '); return one(s) && s.length <= 400 ? s : '';
})
