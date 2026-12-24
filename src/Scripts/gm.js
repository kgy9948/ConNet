// 사용자 스크립트용 GM_ 기능 (격리된 공간 'hnus'). 앱이 __gmQ.next() 로 받아 감
(() => {
  if (globalThis.__gm) return; let n = 0; const wait = new Map(), menu = new Map(), out = []; let wake = null; const post = (id, t, d) => { if (out.length < 2000) out.push(Object.assign({ id, t }, d)); if (wake) { const w = wake; wake = null; queueMicrotask(() => w(JSON.stringify(out.splice(0)))); } }; globalThis.__gmQ = { next: () => new Promise(r => { if (out.length) r(JSON.stringify(out.splice(0))); else wake = r; }) };
  globalThis.__gmBack = (k, m) => { const w = wait.get(k); if (w) { if (m.done) wait.delete(k); w(m); } }; globalThis.__gmMenu = k => { const f = menu.get(k); f && f(); };
  globalThis.__gm = inf => {
    const id = inf.id, st = inf.store; const parse = (k, d) => k in st ? st[k] : d;
    const api = {
      GM_info: { script: { name: inf.name, version: inf.version }, scriptHandler: 'Now', version: '1.0.0' }, unsafeWindow: window, GM_log: (...a) => console.log(...a),
      GM_getValue: parse, GM_setValue(k, v) { st[k] = v === undefined ? null : JSON.parse(JSON.stringify(v)); post(id, 'set', { k: String(k), v: st[k] }); }, GM_deleteValue(k) { delete st[k]; post(id, 'del', { k: String(k) }); }, GM_listValues: () => Object.keys(st),
      GM_addStyle(c) { const s = document.createElement('style'); s.textContent = c; (document.head || document.documentElement).append(s); return s; },
      GM_openInTab(u, o) { post(id, 'tab', { u: new URL(u, location.href).href, bg: o === true || !!(o && o.active === false) }); }, GM_setClipboard(t) { post(id, 'clip', { x: String(t) }); }, GM_notification(o, title) { const x = typeof o === 'object' ? o : { text: o, title }; post(id, 'note', { x: String(x.text || ''), h: String(x.title || inf.name) }); },
      GM_registerMenuCommand(name, f) { const k = id + ':' + ++n; menu.set(k, f); post(id, 'menu', { k, n: String(name) }); return k; },
      GM_xmlhttpRequest(o) { const k = id + ':' + ++n; let dead = false; wait.set(k, m => { if (dead) return; if (m.err) { (m.err === 'timeout' ? o.ontimeout || o.onerror : o.onerror)?.({ error: m.err, status: 0 }); return; } const r = { finalUrl: m.url, status: m.status, statusText: m.st, responseHeaders: m.h, readyState: 4, responseText: m.x, response: m.x, context: o.context }; if (o.responseType === 'json') try { r.response = JSON.parse(m.x); } catch (e) { r.response = null; } else if (o.responseType === 'arraybuffer' || o.responseType === 'blob') { const b = Uint8Array.from(atob(m.b || ''), c => c.charCodeAt(0)); r.response = o.responseType === 'blob' ? new Blob([b]) : b.buffer; } o.onreadystatechange?.(r); o.onload?.(r); o.onloadend?.(r); }); post(id, 'xhr', { k, u: new URL(o.url, location.href).href, m: String(o.method || 'GET'), hd: o.headers || {}, d: o.data === undefined || o.data === null ? null : String(o.data), bin: o.responseType === 'arraybuffer' || o.responseType === 'blob', to: o.timeout || 0 }); return { abort() { dead = true; wait.delete(k); } }; }
    };
    api.GM = { info: api.GM_info, getValue: async (k, d) => parse(k, d), setValue: async (k, v) => api.GM_setValue(k, v), deleteValue: async k => api.GM_deleteValue(k), listValues: async () => Object.keys(st), addStyle: api.GM_addStyle, openInTab: api.GM_openInTab, setClipboard: api.GM_setClipboard, notification: api.GM_notification, registerMenuCommand: api.GM_registerMenuCommand, xmlHttpRequest: o => new Promise((ok, no) => api.GM_xmlhttpRequest(Object.assign({}, o, { onload: r => { o.onload?.(r); ok(r); }, onerror: r => { o.onerror?.(r); no(r); } }))) };
    return api;
  };
})();
