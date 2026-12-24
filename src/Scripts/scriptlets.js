// 스크립틀릿 구현 (직접 작성). 문서가 시작될 때 페이지의 메인 월드에서 돎. calls = [[이름, [인자…]], …]
(function (calls) {
  'use strict';
  if (!calls.length) return;
  const W = window, D = document, OP = Object, FN = Function.prototype, RX = /^\/((?:\\.|[^\\/])+)\/([gimsu]*)$/;
  const defineP = OP.defineProperty, getD = OP.getOwnPropertyDescriptor, apply = Reflect.apply;
  const toRx = (s, all) => {
    if (s === undefined || s === '' || s === '*') return { test: () => !!all || s === '*' || s === '' || s === undefined };
    let neg = false; if (s[0] === '!') { neg = true; s = s.slice(1); }
    const m = RX.exec(s); let r;
    try { r = m ? new RegExp(m[1], m[2].replace('g', '')) : new RegExp(s.replace(/[.*+?^${}()|[\]\\]/g, '\\$&')); } catch (e) { r = /(?!)/; }
    return neg ? { test: x => !r.test(x) } : r;
  };
  const token = Math.random().toString(36).slice(2) + Date.now().toString(36);
  const stop = () => { throw new ReferenceError(token); };
  W.addEventListener('error', e => { if (typeof e.message === 'string' && e.message.includes(token)) { e.preventDefault(); e.stopImmediatePropagation(); } }, true);
  const fakeSrc = (fn, orig) => { try { defineP(fn, 'toString', { value: () => FN.toString.call(orig), configurable: true }); } catch (e) { } return fn; };
  const wrap = (obj, name, make) => { const o = obj && obj[name]; if (typeof o !== 'function') return; const p = new Proxy(o, make(o)); try { obj[name] = p; } catch (e) { } if (obj[name] !== p) try { defineP(obj, name, { value: p, writable: true, configurable: true }); } catch (e) { } };

  // a.b.c 를 따라가며, 아직 없는 중간 객체는 만들어질 때 이어서 건다
  const chain = (root, path, last) => {
    const i = path.indexOf('.');
    if (i < 0) return last(root, path);
    const head = path.slice(0, i), rest = path.slice(i + 1); let v = root[head];
    if (v instanceof OP || (typeof v === 'object' && v !== null) || typeof v === 'function') return chain(v, rest, last);
    const d = getD(root, head); if (d && !d.configurable) return;
    // 같은 이름에 이미 걸린 것(다른 규칙 · 우리 유튜브 코드)이 있으면 그것을 거쳐서: 나중 것이 앞의 것을 지우지 않게
    try { defineP(root, head, { configurable: true, enumerable: true, get: () => d && d.get ? d.get.call(root) : v, set: x => { if (d && d.set) d.set.call(root, x); v = d && d.get ? d.get.call(root) : x; if (v !== null && (typeof v === 'object' || typeof v === 'function')) chain(v, rest, last); } }); } catch (e) { }
  };
  const constant = v => {
    switch (v) {
      case 'undefined': return undefined; case 'false': return false; case 'true': return true; case 'null': return null; case '': case "''": return ''; case '[]': case 'emptyArr': return []; case '{}': case 'emptyObj': return {};
      case 'noopFunc': return function () { }; case 'trueFunc': return function () { return true; }; case 'falseFunc': return function () { return false; }; case 'throwFunc': return function () { throw ''; }; case 'noopCallbackFunc': return function () { return function () { }; };
      case 'noopPromiseResolve': return () => Promise.resolve(new Response()); case 'noopPromiseReject': return () => Promise.reject(); case 'yes': case 'no': case 'on': case 'off': case 'accept': case 'reject': return v;
    }
    if (/^-?\d+(\.\d+)?$/.test(v)) { const n = +v; if (Math.abs(n) <= 0x7FFF) return n; }
    return stop;   // 허용하지 않는 값
  };
  const pathsOf = s => (s || '').split(/\s+/).filter(Boolean);
  const pick = (o, path, cut) => {   // a.b.[].c · {} · * 를 따라가 있으면 true, cut 이면 지움
    const ks = path.split('.'); let hit = false;
    (function go(x, i) {
      if (x === null || typeof x !== 'object') return; const k = ks[i], end = i === ks.length - 1;
      const each = (k === '[]' && Array.isArray(x)) || k === '*' || (k === '{}' && !Array.isArray(x));
      if (each) { for (const j of OP.keys(x)) end ? (hit = true, cut && delete x[j]) : go(x[j], i + 1); return; }
      if (k === '[-]' && Array.isArray(x)) { for (let j = x.length - 1; j >= 0; j--) { const before = hit; hit = false; goTest(x[j], i + 1); if (hit && cut) x.splice(j, 1); hit = hit || before; } return; }
      if (!(k in x)) return; if (end) { hit = true; if (cut) delete x[k]; } else go(x[k], i + 1);
    })(o, 0);
    function goTest(x, i) { if (x === null || typeof x !== 'object') return; const k = ks[i]; if (!(k in x)) return; if (i === ks.length - 1) hit = true; else goTest(x[k], i + 1); }
    return hit;
  };
  const prune = (o, props, needs) => { const n = pathsOf(needs); if (n.length && !n.every(p => pick(o, p, false))) return o; for (const p of pathsOf(props)) pick(o, p, true); return o; };
  const reqMatch = (spec, url, method) => { if (!spec || spec === '*') return true; return spec.split(/\s+/).every(t => { const c = t.indexOf(':'); const k = c > 0 ? t.slice(0, c) : ''; if (k === 'method') return toRx(t.slice(c + 1)).test(method || 'GET'); if (k === 'url') return toRx(t.slice(c + 1)).test(url); if (/^[a-z]+$/i.test(k) && ['mode', 'credentials', 'cache', 'body', 'headers'].includes(k)) return false; return toRx(t).test(url); }); };
  const fakeBody = d => d === 'emptyArr' ? '[]' : d === 'emptyObj' ? '{}' : d && d.startsWith('length:') ? 'x'.repeat(Math.min(500000, parseInt(d.slice(7)) || 0)) : d === 'true' ? 'true' : '';
  const watch = (fn, when) => {
    const run = () => { try { fn(); } catch (e) { } };
    const start = () => { run(); let t = 0; new MutationObserver(() => { if (t) return; t = setTimeout(() => { t = 0; run(); }, 60); }).observe(D.documentElement || D, { childList: true, subtree: true, attributes: !!when }); };
    if (D.readyState === 'loading') D.addEventListener('DOMContentLoaded', start, { once: true }); else start();
  };
  const nodeText = (node, cb) => { const f = n => { if (n.nodeName && n.nodeName.toLowerCase() === node.toLowerCase()) cb(n); }; const mo = new MutationObserver(ms => { for (const m of ms) for (const n of m.addedNodes) { f(n); if (n.firstElementChild) for (const c of n.querySelectorAll(node === '#text' ? '*' : node)) f(c); } }); mo.observe(D, { childList: true, subtree: true }); D.addEventListener('DOMContentLoaded', () => setTimeout(() => mo.disconnect(), 4000)); };
  const timer = (name, a, boost) => {
    if (boost) { const rx = toRx(a[0], true), dl = a[1] === '*' ? -1 : (parseInt(a[1]) || 1000), k = Math.min(50, Math.max(0.001, parseFloat(a[2]) || 0.05)); wrap(W, name, o => ({ apply(t, th, x) { if ((dl === -1 || x[1] === dl) && rx.test(String(x[0]))) x[1] = x[1] * k; return apply(t, th, x); } })); return; }
    const rx = toRx(a[0]); let d = a[1], neg = false; if (d && d[0] === '!') { neg = true; d = d.slice(1); } const dn = d === undefined || d === '' ? NaN : parseInt(d);
    wrap(W, name, o => ({ apply(t, th, x) { const m = rx.test(typeof x[0] === 'function' ? FN.toString.call(x[0]) : String(x[0])) && (isNaN(dn) || (Number(x[1]) === dn) !== neg); if (m && (a[0] || !isNaN(dn))) x[0] = function () { }; return apply(t, th, x); } }));
  };
  const okCookie = v => ['true', 'false', 'yes', 'no', 'y', 'n', 'ok', 'on', 'off', 'accept', 'reject', 'accepted', 'rejected', 'allow', 'deny', 'necessary', 'required', 'essential', 'approved', 'disapproved', 'hide', 'hidden', 'closed', 'dismiss', 'dismissed', '', 'checked', 'unchecked'].includes(v.toLowerCase()) || (/^\d{1,5}$/.test(v));
  const store = (s, a) => { let v = a[1] || ''; const m = { 'emptyArr': '[]', 'emptyObj': '{}', '$remove$': null }; if (v in m) v = m[v]; else if (!okCookie(v) && v !== 'undefined' && v !== 'null') return; try { if (v === null) { const rx = toRx(a[0]); if (RX.test(a[0])) { for (const k of OP.keys(s)) if (rx.test(k)) s.removeItem(k); } else s.removeItem(a[0]); } else s.setItem(a[0], v); } catch (e) { } };

  const F = {
    set(a) {
      const v = constant(a[1]); if (v === stop) return;
      chain(W, a[0], (o, p) => {
        const d = getD(o, p); if (d && d.configurable === false) { if (d.writable) try { o[p] = v; } catch (e) { } return; }
        const cur = o[p]; if (cur !== undefined && cur !== null && v !== undefined && v !== null && typeof cur !== typeof v && a[2] === undefined && typeof v !== 'function' && typeof cur === 'function') return;
        try { defineP(o, p, { configurable: true, enumerable: d ? d.enumerable : true, get: () => v, set() { } }); } catch (e) { }
      });
    },
    aopr(a) { chain(W, a[0], (o, p) => { const d = getD(o, p); if (d && !d.configurable) return; try { defineP(o, p, { configurable: false, get: stop, set() { } }); } catch (e) { } }); },
    aopw(a) { chain(W, a[0], (o, p) => { const d = getD(o, p); if (d && !d.configurable) return; let v = o[p]; try { delete o[p]; defineP(o, p, { configurable: false, get: () => v, set: stop }); } catch (e) { } }); },
    aost(a) { const rx = toRx(a[1], true); chain(W, a[0], (o, p) => { const d = getD(o, p); if (d && !d.configurable) return; let v = o[p]; const chk = () => { const st = (new Error().stack || '').split('\n').slice(2).join('\n').replace(/<anonymous>/g, 'inlineScript'); if (rx.test(st)) stop(); }; try { defineP(o, p, { configurable: true, get() { chk(); return d && d.get ? d.get.call(this) : v; }, set(x) { chk(); v = x; } }); } catch (e) { } }); },
    acs(a) {
      const rx = toRx(a[1], true), src = toRx(a[2], true);
      const chk = () => { const s = D.currentScript; if (!(s instanceof HTMLScriptElement)) return; if (a[2] && !(s.src && src.test(s.src))) return; if (!a[2] && s.src) return; let t = s.textContent || ''; if (!t && s.src.startsWith('data:')) try { t = atob(s.src.split(',')[1]); } catch (e) { } if (rx.test(t)) stop(); };
      chain(W, a[0], (o, p) => { const d = getD(o, p); if (d && !d.configurable) return; let v = o[p]; try { defineP(o, p, { configurable: true, get() { chk(); return d && d.get ? d.get.call(o) : v; }, set(x) { chk(); if (d && d.set) d.set.call(o, x); else v = x; } }); } catch (e) { } });
    },
    aeld(a) { const ty = toRx(a[0], true), rx = toRx(a[1], true); wrap(EventTarget.prototype, 'addEventListener', o => ({ apply(t, th, x) { let s = ''; try { s = typeof x[1] === 'function' ? FN.toString.call(x[1]) : x[1] && typeof x[1].handleEvent === 'function' ? FN.toString.call(x[1].handleEvent) : String(x[1]); } catch (e) { } if ((a[0] || a[1]) && ty.test(String(x[0])) && rx.test(s)) return; return apply(t, th, x); } })); },
    aell() { },
    nostif(a) { timer('setTimeout', a); }, nosiif(a) { timer('setInterval', a); }, norafif(a) { timer('requestAnimationFrame', a); }, nanostb(a) { timer('setTimeout', a, true); }, nanosib(a) { timer('setInterval', a, true); },
    nofetch(a) { if (!a[0]) return; wrap(W, 'fetch', o => ({ apply(t, th, x) { let u = '', m = 'GET'; try { const r = x[0]; u = r instanceof Request ? r.url : String(r); m = (x[1] && x[1].method) || (r instanceof Request && r.method) || 'GET'; } catch (e) { } if (!reqMatch(a[0], u, m)) return apply(t, th, x); const r = new Response(fakeBody(a[1]), { status: 200, statusText: 'OK', headers: { 'content-type': 'text/plain' } }); try { defineP(r, 'url', { value: u }); if (a[2] && a[2] !== 'basic') defineP(r, 'type', { value: a[2] }); } catch (e) { } return Promise.resolve(r); } })); },
    noxhr(a) {
      if (!a[0]) return; const X = W.XMLHttpRequest, hit = new WeakMap();
      wrap(X.prototype, 'open', o => ({ apply(t, th, x) { try { const u = new URL(x[1], location.href).href; if (reqMatch(a[0], u, x[0]) || reqMatch(a[0], String(x[1]), x[0])) hit.set(th, u); else hit.delete(th); } catch (e) { } return apply(t, th, x); } }));
      wrap(X.prototype, 'send', o => ({ apply(t, th, x) { if (!hit.has(th)) return apply(t, th, x); const b = fakeBody(a[1]), u = hit.get(th); let r = b; try { if (th.responseType === 'json') r = JSON.parse(b || '{}'); else if (th.responseType === 'arraybuffer') r = new ArrayBuffer(0); else if (th.responseType === 'blob') r = new Blob([]); } catch (e) { r = {}; } for (const [k, v] of [['readyState', 4], ['status', 200], ['statusText', 'OK'], ['response', r], ['responseText', b], ['responseURL', u]]) try { defineP(th, k, { value: v, configurable: true }); } catch (e) { } setTimeout(() => { for (const n of ['readystatechange', 'load', 'loadend']) th.dispatchEvent(new Event(n)); }, 1); } }));
    },
    nowoif(a) {
      let pat = a[0] || ''; const old = pat === '0' || pat === '1'; let neg = false; if (old) { neg = pat === '0'; pat = a[1] || ''; } else if (pat[0] === '!') { neg = true; pat = pat.slice(1); }
      const rx = toRx(pat, true), decoy = old ? a[2] : a[2], delay = parseInt(old ? '' : a[1]);
      wrap(W, 'open', o => ({ apply(t, th, x) { if (rx.test(String(x[0])) === neg) return apply(t, th, x); if (decoy || !isNaN(delay)) { const f = D.createElement('iframe'); f.style.cssText = 'position:fixed;top:-9999px;height:1px;width:1px;border:0'; (D.body || D.documentElement).appendChild(f); setTimeout(() => f.remove(), (isNaN(delay) ? 10 : delay) * 1000); try { return f.contentWindow; } catch (e) { } } return new Proxy({}, { get: (q, k) => k === 'closed' ? false : k === Symbol.toPrimitive ? () => '' : function () { return null; }, set: () => true }); } }));
    },
    ra(a) { const at = pathsOf((a[0] || '').replace(/\|/g, ' ')), sel = a[1] || at.map(x => '[' + x + ']').join(','); watch(() => { for (const e of D.querySelectorAll(sel)) for (const x of at) e.removeAttribute(x); }, true); },
    rc(a) { const c = pathsOf((a[0] || '').replace(/\|/g, ' ')), sel = a[1] || c.map(x => '.' + CSS.escape(x)).join(','); watch(() => { for (const e of D.querySelectorAll(sel)) e.classList.remove(...c); }, true); },
    setattr(a) { const v = a[2] || ''; if (!(v === '' || okCookie(v) || /^\[[\w-]+\]$/.test(v))) return; if (/^on/i.test(a[1])) return; watch(() => { for (const e of D.querySelectorAll(a[0])) { const w = v[0] === '[' ? e.getAttribute(v.slice(1, -1)) || '' : v; if (e.getAttribute(a[1]) !== w) e.setAttribute(a[1], w); } }); },
    rmnt(a) { const rx = toRx(a[1], true); nodeText(a[0], n => { if (rx.test(n.textContent)) n.textContent = ''; }); },
    rpnt(a) { let rx = RX.exec(a[1]); try { rx = rx ? new RegExp(rx[1], rx[2]) : new RegExp(a[1].replace(/[.*+?^${}()|[\]\\]/g, '\\$&')); } catch (e) { return; } const cond = a[3] === 'condition' || a[3] === 'includes' ? toRx(a[4]) : null; nodeText(a[0], n => { const t = n.textContent; if (cond && !cond.test(t)) return; const u = t.replace(rx, a[2] || ''); if (u === t) return; if (n.nodeName === 'SCRIPT' && W.trustedTypes) { try { n.textContent = W.trustedTypes.createPolicy('n' + token, { createScript: x => x }).createScript(u); return; } catch (e) { } } n.textContent = u; }); },
    jsonprune(a) { wrap(JSON, 'parse', o => ({ apply(t, th, x) { const r = apply(t, th, x); return r && typeof r === 'object' ? prune(r, a[0], a[1]) : r; } })); wrap(Response.prototype, 'json', o => ({ apply(t, th, x) { return apply(t, th, x).then(r => r && typeof r === 'object' ? prune(r, a[0], a[1]) : r); } })); },
    jsonprunefetch(a) { const m = a.indexOf('propsToMatch'), spec = m > 0 ? a[m + 1] : ''; wrap(W, 'fetch', o => ({ apply(t, th, x) { const p = apply(t, th, x); let u = ''; try { u = x[0] instanceof Request ? x[0].url : String(x[0]); } catch (e) { } if (!reqMatch(spec, u, x[1] && x[1].method)) return p; return p.then(r => r.clone().json().then(j => { const q = new Response(JSON.stringify(prune(j, a[0], a[1])), { status: r.status, statusText: r.statusText, headers: r.headers }); try { defineP(q, 'url', { value: r.url }); } catch (e) { } return q; }).catch(() => r)); } })); },
    jsonprunexhr(a) { const m = a.indexOf('propsToMatch'), spec = m > 0 ? a[m + 1] : '', P = XMLHttpRequest.prototype, hit = new WeakMap(), rt = getD(P, 'responseText'), rs = getD(P, 'response'); if (!rt || !rs) return; wrap(P, 'open', o => ({ apply(t, th, x) { if (reqMatch(spec, String(x[1]), x[0])) hit.set(th, null); else hit.delete(th); return apply(t, th, x); } })); const fix = (x, v) => { if (!hit.has(x) || x.readyState !== 4) return v; const c = hit.get(x); if (c) return typeof v === 'string' ? c.s : c.o; try { const o = prune(typeof v === 'string' ? JSON.parse(v) : v, a[0], a[1]); const n = { o, s: JSON.stringify(o) }; hit.set(x, n); return typeof v === 'string' ? n.s : o; } catch (e) { return v; } }; defineP(P, 'responseText', { configurable: true, enumerable: true, get() { return fix(this, rt.get.call(this)); } }); defineP(P, 'response', { configurable: true, enumerable: true, get() { return fix(this, rs.get.call(this)); } }); },
    setcookie(a) { const v = a[1] || ''; if (!okCookie(v)) return; const p = a[2] === undefined ? '/' : a[2]; let s = encodeURIComponent(a[0]) + '=' + v; if (p) s += '; path=' + p; if (/^__(Secure|Host)-/.test(a[0])) s += '; secure'; D.cookie = s; },
    setls(a) { store(W.localStorage, a); }, setss(a) { store(W.sessionStorage, a); },
    rmcookie(a) { const rx = toRx(a[0], true), go = () => { for (const c of D.cookie.split(';')) { const n = c.split('=')[0].trim(); if (!n || !rx.test(n)) continue; const h = location.hostname.split('.'); for (let i = 0; i <= h.length; i++) for (const dm of ['', '; domain=' + h.slice(i).join('.'), '; domain=.' + h.slice(i).join('.')]) D.cookie = n + '=; expires=Thu, 01 Jan 1970 00:00:00 GMT; path=/' + dm; } }; go(); W.addEventListener('beforeunload', go); D.addEventListener('DOMContentLoaded', go); },
    noeval() { W.eval = fakeSrc(function () { }, W.eval); }, noevalif(a) { const rx = toRx(a[0]); wrap(W, 'eval', o => ({ apply(t, th, x) { return rx.test(String(x[0])) ? undefined : apply(t, th, x); } })); },
    refresh(a) { D.addEventListener('DOMContentLoaded', () => { const m = D.querySelector('meta[http-equiv="refresh" i][content]'); if (!m) return; const s = a[0] ? +a[0] * 1000 : 0; setTimeout(() => W.stop(), s); }, { once: true }); },
    href(a) {
      const src = a[1] || 'text'; watch(() => { for (const e of D.querySelectorAll(a[0])) { const at = e.tagName === 'A' ? 'href' : null; if (!at) continue; let v = ''; if (src === 'text') v = (e.textContent.match(/https?:\/\/\S+/) || [''])[0]; else if (/^\[[\w-]+\]$/.test(src)) v = e.getAttribute(src.slice(1, -1)) || ''; else if (src[0] === '?') { try { let u = e.href; for (const st of src.split(/\s+/)) { if (st[0] === '?') u = new URL(u).searchParams.get(st.slice(1)) || ''; else if (st === '-base64') u = atob(u); else if (st === '-uricomponent') u = decodeURIComponent(u); } v = u; } catch (x) { } } try { const u = new URL(v); if (/^https?:$/.test(u.protocol) && e.href !== u.href) e.href = u.href; } catch (x) { } } });
    },
    closewin(a) { if (!a[0] || toRx(a[0]).test(location.pathname + location.search)) W.close(); },
    nowebrtc() { for (const n of ['RTCPeerConnection', 'webkitRTCPeerConnection']) if (W[n]) { const C = function () { }; C.prototype = { close() { }, createDataChannel() { return { close() { } }; }, createOffer() { return Promise.resolve({}); }, setLocalDescription() { return Promise.resolve(); }, setRemoteDescription() { return Promise.resolve(); }, addEventListener() { }, toString: () => '[object RTCPeerConnection]' }; W[n] = C; } },
    nntl() { D.addEventListener('click', e => { const t = e.target && e.target.closest && e.target.closest('a[target]'); if (t && t.target === '_blank') t.target = '_self'; }, true); },
    webrtcif() { },
    overlay() { const go = () => { const w = innerWidth, h = innerHeight; for (let i = 0; i < 4; i++) { const e = D.elementFromPoint(w / 2, h / 2); if (!e || e === D.body || e === D.documentElement) return; const s = getComputedStyle(e), r = e.getBoundingClientRect(); if ((s.position === 'fixed' || s.position === 'absolute') && +s.zIndex > 999 && r.width >= w * .9 && r.height >= h * .9) { e.remove(); D.body.style.setProperty('overflow', 'auto', 'important'); D.documentElement.style.setProperty('overflow', 'auto', 'important'); } else return; } }; W.addEventListener('load', () => { let n = 0; const t = setInterval(() => { go(); if (++n > 20) clearInterval(t); }, 500); }); },
    nobab() { const o = W.eval; W.eval = fakeSrc(function (s) { if (typeof s === 'string' && ['.bab_elementid', 'babasbm', 'blockadblock'].filter(x => s.includes(x)).length > 1) return; return o.call(W, s); }, o); for (const n of ['blockAdBlock', 'bab', 'BlockAdBlock']) F.set([n, 'noopFunc']); },
    nofab() { const f = function () { }, I = { check: () => true, clearEvent: () => I, emitEvent: () => I, on(d, c) { if (!d && c) setTimeout(c, 1); return I; }, onDetected: () => I, onNotDetected(c) { if (c) setTimeout(c, 1); return I; }, setOption: () => I, options: { set: f, get: f } }; const C = function () { return I; }; C.prototype = I; for (const n of ['FuckAdBlock', 'BlockAdBlock', 'SniffAdBlock']) if (!W[n]) W[n] = C; for (const n of ['fuckAdBlock', 'blockAdBlock', 'sniffAdBlock']) if (!W[n]) W[n] = I; },
    popads() { for (const n of ['PopAds', 'popns']) try { defineP(W, n, { value: {}, configurable: false }); } catch (e) { } }
  };
  for (const [n, a] of calls) try { F[n] && F[n](a); } catch (e) { }
})(/*CALLS*/[]);
