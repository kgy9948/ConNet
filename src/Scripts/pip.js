// 작은 창: 영상과 자막만 창 가득 보이게 함. 격리된 공간에서 돌고, 누를 때만 들어감.
// 영상이 든 칸을 옮기지 않고 맨 위 층(popover)으로 올리므로 재생이 끊기지 않고, 사이트의 전체 화면 규칙도 건드리지 않음. 닫으면 손댄 것을 모두 되돌림
(() => {
  'use strict';
  if (globalThis.__pip) return;
  const D = document, A = 'data-cnv', CAP = /caption|subtitle|sub-title|texttrack|text-track|(^|[-_ ])cues?([-_ ]|$)|vtt|libjass|danmaku|자막/i, NOT = /button|btn|menu|setting|control|toggle|popup|tooltip/i;
  let v = null, box = null, path = [], roots = [], sheets = [], frames = [], obs = null, site = false, keepY = 0, wake = null, beat = 0, tm = 0, seq = 0;
  const up = e => e.parentElement || (e.getRootNode && e.getRootNode().host) || null, rect = e => e.getBoundingClientRect(), cls = e => (e.id || '') + ' ' + (typeof e.className === 'string' ? e.className : e.getAttribute && e.getAttribute('class') || '') + ' ' + e.localName;
  const all = (q, root = D, n = 0) => { let l = [...root.querySelectorAll(q)]; if (n < 4) for (const e of root.querySelectorAll('*')) if (e.shadowRoot) l = l.concat(all(q, e.shadowRoot, n + 1)); return l; };
  const vids = () => { const l = [...D.querySelectorAll('video')]; return l.length ? l : all('video'); };
  const live = x => x.duration === Infinity || !isFinite(x.duration);
  const score = x => { const r = rect(x); if (!x.videoWidth && x.readyState < 1) return 0; const s = r.width * r.height; if (s < 2000) return 0; return s + (x.paused ? 0 : 1e8) + (x.muted ? 0 : 2e7) + (x.currentTime > 0 ? 1e6 : 0); };
  const best = () => { const h = globalThis.__hn && __hn.pv; if (h && h.isConnected && h.localName === 'video' && score(h)) return h; return vids().map(x => [score(x), x]).filter(x => x[0]).sort((a, b) => b[0] - a[0]).map(x => x[1])[0] || null; };
  const shut = () => { try { const p = D.permissionsPolicy || D.featurePolicy; return !!p && window !== window.top && p.features().includes('picture-in-picture') && !p.allowsFeature('picture-in-picture'); } catch (e) { return false; } };
  const no = x => x.disablePictureInPicture === true || x.hasAttribute('disablepictureinpicture') || shut();
  const probe = () => { const x = best(); return x ? { s: score(x) + (globalThis.__hn && __hn.pv === x ? 1e12 : 0), w: x.videoWidth, h: x.videoHeight, no: no(x), p: !x.paused } : null; };
  // ── 모양 ──
  const css = () => `[${A}~=c]{position:fixed!important;inset:0!important;width:100vw!important;height:100vh!important;min-width:0!important;min-height:0!important;max-width:none!important;max-height:none!important;margin:0!important;padding:0!important;border:0!important;border-radius:0!important;transform:none!important;translate:none!important;scale:none!important;rotate:none!important;filter:none!important;clip-path:none!important;opacity:1!important;visibility:visible!important;overflow:hidden!important;background:#000!important;box-shadow:none!important;outline:0!important;z-index:2147483647!important;aspect-ratio:auto!important;zoom:1!important}
[${A}~=c]::backdrop{background:#000!important}
[${A}~=p]{position:absolute!important;inset:0!important;width:100%!important;height:100%!important;min-width:0!important;min-height:0!important;max-width:none!important;max-height:none!important;margin:0!important;padding:0!important;border:0!important;border-radius:0!important;transform:none!important;translate:none!important;scale:none!important;clip-path:none!important;opacity:1!important;visibility:visible!important;overflow:visible!important;aspect-ratio:auto!important}
[${A}~=v]{width:100%!important;height:100%!important;min-width:0!important;min-height:0!important;max-width:none!important;max-height:none!important;margin:0!important;padding:0!important;border:0!important;border-radius:0!important;object-fit:contain!important;transform:none!important;translate:none!important;scale:none!important;clip-path:none!important;opacity:1!important;visibility:visible!important}
[${A}~=v]:not([${A}~=c]){position:absolute!important;inset:0!important}
html[${A}~=r],html[${A}~=r]>body{overflow:hidden!important}
${site ? '' : `[${A}~=x],[${A}~=x] *{opacity:0!important;pointer-events:none!important}`}`;
  const dress = () => { roots.forEach((r, i) => { try { if (!sheets[i]) sheets[i] = new CSSStyleSheet(); sheets[i].replaceSync(css()); if (!r.adoptedStyleSheets.includes(sheets[i])) r.adoptedStyleSheets = [...r.adoptedStyleSheets, sheets[i]]; } catch (e) { } }); };
  const tag = (e, k) => { if (e.getAttribute(A) !== k) e.setAttribute(A, k); }, bare = () => { const l = []; for (const r of roots) l.push(...r.querySelectorAll('[' + A + ']')); for (const e of l) e.removeAttribute(A); D.documentElement.removeAttribute(A); };
  // 영상 · 자막 말고는 투명하게 (사이트의 단추 · 제목 · 광고판)
  const cap = e => { const c = cls(e); return CAP.test(c) && !NOT.test(c); };
  const sift = (e, n) => { for (const k of e.children) { if (path.includes(k)) continue; const c = k.localName; if (c === 'style' || c === 'script' || c === 'source' || c === 'track' || c === 'canvas' && !NOT.test(cls(k))) continue; if (cap(k)) { if (k.getAttribute(A)) k.removeAttribute(A); continue; } let some = false; if (n < 7) for (const q of k.querySelectorAll('*')) if (cap(q)) { some = true; break; } if (some) { if (k.getAttribute(A)) k.removeAttribute(A); sift(k, n + 1); } else tag(k, 'x'); } };
  const mark = () => { if (!box) return; for (const e of path) if (e !== v) sift(e, 0); };
  const later = () => { if (!tm) tm = setTimeout(() => { tm = 0; dress(); mark(); }, 300); };
  const raise = e => { try { e.setAttribute('popover', 'manual'); e.showPopover(); return true; } catch (x) { return false; } }, lower = e => { try { e.hidePopover(); } catch (x) { } e.removeAttribute('popover'); };
  const start = () => { if (roots.length === 0) { keepY = scrollY; } tag(D.documentElement, 'r'); };
  const rootsOf = e => { const l = []; for (let r = e.getRootNode(); r; r = r.host ? r.host.getRootNode() : null) { l.push(r); if (!r.host) break; } return l; };
  const show = x => {
    v = x; const rv = rect(v), av = Math.max(1, rv.width * rv.height); box = v; path = [v]; const chain = [v];
    for (let p = up(v); p && p !== D.body && p !== D.documentElement; p = up(p)) { chain.push(p); const q = rect(p); if (q.width < 2 || q.height < 2) continue; if (p.localName === 'dialog' || p.hasAttribute('popover')) break; const n = p.getElementsByTagName('video').length; if (n > 1 || q.width * q.height > 1.4 * av && !(q.height <= 1.25 * rv.height)) break; box = p; path = chain.slice(); }
    if (D.fullscreenElement) D.exitFullscreen().catch(() => { }); start(); roots = [...new Set([...rootsOf(v), D])]; sheets = []; dress(); for (const e of path) tag(e, e === box ? e === v ? 'c v' : 'c' : e === v ? 'v' : 'p'); if (!raise(box)) { } mark();
    obs = new MutationObserver(later); if (box !== v) obs.observe(box, { childList: true, subtree: true }); for (const t of EV) v.addEventListener(t, ring, true); clearInterval(beat); beat = setInterval(check, 1000); seq++;
  };
  const EV = ['play', 'pause', 'ended', 'emptied', 'volumechange', 'ratechange', 'resize', 'loadedmetadata', 'seeked', 'encrypted'];
  const ring = () => { if (wake) { const w = wake; wake = null; setTimeout(() => w(JSON.stringify(state())), 30); } };
  // 사이트가 영상을 갈아 끼우면 새것으로
  let lost = 0; const check = () => { if (!v) return; if (v.isConnected && box.isConnected && (!box.hasAttribute('popover') || box.matches(':popover-open'))) { lost = 0; if (roots.some((r, i) => !r.adoptedStyleSheets.includes(sheets[i]))) dress(); return; } if (v.isConnected && box.isConnected) { raise(box); return; } const n = vids().filter(x => x !== v && score(x)).sort((a, b) => score(b) - score(a))[0]; if (n) { undo(false); show(n); lost = 0; ring(); return; } if (++lost === 1 || lost === 10) ring(); };
  const undo = full => { clearInterval(beat); clearTimeout(tm); tm = 0; if (obs) obs.disconnect(); obs = null; if (v) for (const t of EV) v.removeEventListener(t, ring, true); if (box) lower(box); if (full) { for (const f of frames) lower(f); frames = []; } bare(); roots.forEach((r, i) => { try { r.adoptedStyleSheets = r.adoptedStyleSheets.filter(s => s !== sheets[i]); } catch (e) { } }); roots = []; sheets = []; v = box = null; path = []; };
  const close = () => { const y = keepY; undo(true); site = false; const w = wake; wake = null; if (w) w('null'); const b = () => { if (Math.abs(scrollY - y) > 2) scrollTo({ top: y, behavior: 'instant' }); }; b(); let n = 0; const t = setInterval(() => { b(); if (++n > 5) clearInterval(t); }, 60); };
  // 안쪽 틀(다른 사이트의 재생기)이 든 칸을 창 가득
  const frame = f => { start(); frames.push(f); roots = [...new Set([...roots, ...rootsOf(f), D])]; dress(); tag(f, 'c'); raise(f); return true; };
  // ── 상태와 조작 ──
  const lockSeek = () => !!(v && v.mediaKeys && /(^|\.)netflix\.com$/.test(location.hostname));   // 여기서 자리를 옮기면 재생기가 오류로 멈춤
  const range = () => { const s = v.seekable; if (!live(v)) return [0, v.duration || 0]; return s.length ? [s.start(0), s.end(s.length - 1)] : [0, 0]; };
  const tracks = () => [...v.textTracks].filter(t => t.kind === 'subtitles' || t.kind === 'captions');
  const ytcc = () => { const b = D.querySelector('.ytp-subtitles-button'); return b && b.getClientRects().length && box && box.contains(b) ? b : null; };
  const cc = () => { if (/(^|\.)youtube(-nocookie)?\.com$/.test(location.hostname)) { const b = D.querySelector('.ytp-subtitles-button'); if (!b || getComputedStyle(b).display === 'none' || b.getAttribute('aria-disabled') === 'true') return 0; return b.getAttribute('aria-pressed') === 'true' ? 2 : 1; } const l = tracks(); return !l.length ? 0 : l.some(t => t.mode === 'showing') ? 2 : 1; };
  const next = () => { const y = D.querySelector('.ytp-next-button'); if (y) return y.getAttribute('aria-disabled') === 'true' || getComputedStyle(y).display === 'none' && !/[?&]v=|\/shorts\//.test(y.href || '') ? null : y; const r = box || D, l = [...r.querySelectorAll('.ytp-next-button,button,a[role=button],[role=button]')]; return l.find(b => { if (b.disabled || b.getAttribute('aria-disabled') === 'true' || getComputedStyle(b).display === 'none') return false; const s = cls(b) + ' ' + (b.getAttribute('aria-label') || '') + ' ' + (b.title || ''); return /ytp-next-button|next[-_ ]?(video|episode|button)|(video|episode)[-_ ]?next|다음 ?(화|영상|동영상|회|에피소드)/i.test(s) && !/slide|page|preview|미리/i.test(s.replace('ytp-next-button', '')); }) || null; };
  const state = () => { if (!v) return null; const [a, b] = range(); let q = 0; for (let i = 0; i < v.buffered.length; i++) if (v.buffered.start(i) <= v.currentTime + .5) q = Math.max(q, v.buffered.end(i)); return { p: !v.paused && !v.ended, e: v.ended, t: v.currentTime, a, b, q, live: live(v), v: v.volume, m: v.muted, r: v.playbackRate, w: v.videoWidth, h: v.videoHeight, cc: cc(), nx: !!next(), lock: lockSeek(), gone: lost > 0 ? lost : 0, no: no(v), wait: v.readyState < 3 && !v.paused, seq }; };
  const act = (k, x) => {
    if (!v) return null; const seek = t => { if (lockSeek()) return; const [a, b] = range(); v.currentTime = Math.max(a, Math.min(live(v) ? b - .5 : Math.max(a, b - .1), t)); };
    switch (k) {
      case 'play': v.paused || v.ended ? v.play().catch(() => { }) : v.pause(); break; case 'pause': v.pause(); break; case 'go': v.play().catch(() => { }); break; case 'seek': seek(x); break; case 'by': seek(v.currentTime + x); break;
      case 'vol': v.volume = Math.max(0, Math.min(1, x)); if (x > 0) v.muted = false; break; case 'mute': v.muted = !v.muted; break; case 'rate': v.playbackRate = Math.max(.25, Math.min(4, x)); v.preservesPitch = true; break;
      case 'next': { const b = next(); if (b) b.click(); break; } case 'site': site = !!x; dress(); break;
      case 'cc': { if (/(^|\.)youtube(-nocookie)?\.com$/.test(location.hostname)) { const b = D.querySelector('.ytp-subtitles-button'); if (b) b.click(); break; } const l = tracks(); if (typeof x === 'number') { l.forEach((t, i) => t.mode = i === x ? 'showing' : 'disabled'); break; } const on = l.find(t => t.mode === 'showing'); if (on) { v.__cnvt = on; on.mode = 'hidden'; } else { const t = v.__cnvt || l.find(t => (t.language || '').startsWith((navigator.language || 'ko').slice(0, 2))) || l[0]; if (t) t.mode = 'showing'; } break; }
      case 'tracks': return tracks().map(t => [t.label || t.language || '?', t.mode === 'showing']);
    }
    return state();
  };
  addEventListener('pagehide', () => { if (wake) { const w = wake; wake = null; w('null'); } if (v || frames.length) { undo(true); site = false; } });
  globalThis.__pip = { probe, open: () => { const x = best(); if (!x) return null; if (no(x)) return { no: true }; if (v) undo(false); show(x); return state(); }, frame, aim: f => !!(globalThis.__hn && __hn.pv === f), close, state, act, wait: () => { if (wake) wake('null'); return new Promise(r => { wake = r; }); }, on: () => !!v };
})();
