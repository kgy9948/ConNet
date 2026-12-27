(() => {
  // 문서가 시작되기 전에 페이지에서 도는 준비: 이 사이트의 설정을 고르고 지문 흐리기 · 쿠키 막기를 돌림
  'use strict'; if (!/^(https?|file|about|blob|data):$/.test(location.protocol)) return; const CFG = /*CFG*/{};
  let top = location.hostname; if (window !== window.top) try { const a = location.ancestorOrigins; if (a && a.length) top = new URL(a[a.length - 1]).hostname; } catch (e) { }
  const calm = new Set((CFG.calm || '').split(' ')); let easy = false, o = {}; for (let h = top; h;) { if (calm.has(h)) easy = true; const v = CFG.sites && CFG.sites[h]; if (v) { o = v; break; } const i = h.indexOf('.'); if (i < 0) break; h = h.slice(i + 1); }
  const on = o.shield || CFG.shield, ck = o.cookies || CFG.cookies, fp = o.fp || (easy ? 'off' : CFG.fp);
  if (on === 'on' && CFG.gpc && !easy) try { Object.defineProperty(Navigator.prototype, 'globalPrivacyControl', { get: () => true, configurable: true, enumerable: true }); } catch (e) { }
  if (on === 'on' && ck === 'none') try { Object.defineProperty(Document.prototype, 'cookie', { get: () => '', set() { }, configurable: true, enumerable: true }); if (window.cookieStore) delete window.cookieStore; } catch (e) { }
  if (on === 'on' && fp !== 'off') { let s = 0x811C9DC5; const k = CFG.seed + top; for (let i = 0; i < k.length; i++) { s ^= k.charCodeAt(i); s = Math.imul(s, 0x01000193) >>> 0; } try { FP(fp, s || 1); } catch (e) { } }
  function FP(L, s) {/*FP*/}
})();
