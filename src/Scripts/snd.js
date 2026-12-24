((K, o) => {
  // 소리 나누기 (페이지의 공간): 탭의 소리 크기 · 좌우 · 빠르기. 사이트가 정한 크기는 그대로 두고 그 위에 곱함 (사이트의 음량 막대는 변하지 않음)
  let S = window[K]; if (!S) {
    const P = HTMLMediaElement.prototype, V = Object.getOwnPropertyDescriptor(P, 'volume'), R = Object.getOwnPropertyDescriptor(P, 'playbackRate'), play = P.play, C = AudioNode.prototype.connect, X = AudioNode.prototype.disconnect, st = new WeakMap(), all = new Set(), outs = new Map(); let ctx = null;
    S = { v: 1, b: 0, r: 1, was: [] }; Object.defineProperty(window, K, { value: S });
    const get = e => { let s = st.get(e); if (!s) { st.set(e, s = { v: V.get.call(e) }); all.add(new WeakRef(e)); } return s; }, put = e => { const s = get(e), x = Math.max(0, Math.min(1, s.v * S.v)); s.x = x; if (Math.abs(V.get.call(e) - x) > .0005) V.set.call(e, x); }, rate = e => { const s = get(e); if (S.r !== 1 || s.r) { s.r = S.r !== 1; if (R.get.call(e) !== S.r) R.set.call(e, S.r); } };
    const pan = async e => {
      const s = get(e); if (s.p) { s.p.pan.value = S.b; ctx.resume(); return; } if (!S.b || s.no || s.busy) return; const u = e.currentSrc; if (!u) return; const t = performance.getEntriesByName(u).pop(); let same = false; try { same = new URL(u).origin === location.origin; } catch (x) { }
      // 다른 곳에서 온 소리를 가르면 아예 들리지 않게 되므로, 확실한 것만
      if (e.mediaKeys || e.srcObject || !(/^(blob|data):/.test(u) || e.crossOrigin != null || same && t && t.responseStart > 0)) { s.no = true; return; } s.busy = true; try { ctx = ctx || new AudioContext(); await Promise.race([ctx.resume(), new Promise(r => setTimeout(r, 1000))]); if (ctx.state === 'running') { const n = ctx.createMediaElementSource(e), p = ctx.createStereoPanner(); C.call(C.call(n, p), ctx.destination); s.p = p; p.pan.value = S.b; } } catch (x) { s.no = true; } s.busy = false;
    };
    const one = e => { put(e); rate(e); pan(e); }; S.all = () => { const l = new Set(document.querySelectorAll('video,audio')); for (const w of all) { const e = w.deref(); if (e) l.add(e); else all.delete(w); } return [...l]; };
    Object.defineProperty(P, 'volume', { configurable: true, enumerable: true, get() { return get(this).v; }, set(x) { x = +x; if (!(x >= 0 && x <= 1)) { V.set.call(this, x); return; } get(this).v = x; put(this); if (S.v === 1) return; } });
    P.play = function () { one(this); return play.apply(this, arguments); };
    addEventListener('volumechange', e => { const m = e.target; if (!(m instanceof HTMLMediaElement)) return; const s = get(m), x = V.get.call(m); if (s.x !== undefined && Math.abs(x - s.x) > .002) { s.v = S.v > .01 ? Math.min(1, x / S.v) : x; put(m); } }, true); for (const n of ['playing', 'loadeddata']) addEventListener(n, e => { if (!(e.target instanceof HTMLMediaElement)) return; if (n === 'loadeddata') get(e.target).no = false; one(e.target); }, true);
    // 게임처럼 WebAudio 로 내는 소리: 지금부터 스피커에 이어지는 것을 사이에서 받음
    const out = c => { let g = outs.get(c); if (!g) { g = [c.createGain(), c.createStereoPanner()]; C.call(C.call(g[0], g[1]), c.destination); outs.set(c, g); g[0].gain.value = S.v; g[1].pan.value = S.b; } return g[0]; }, real = d => d instanceof AudioDestinationNode && d.context instanceof AudioContext && d.context !== ctx;
    AudioNode.prototype.connect = function (d, ...a) { if (!real(d)) return C.call(this, d, ...a); C.call(this, out(d.context), ...(a.length ? [a[0]] : [])); return d; }; AudioNode.prototype.disconnect = function (d, ...a) { return d && real(d) && outs.has(d.context) ? X.call(this, outs.get(d.context)[0], ...a) : X.call(this, ...arguments); };
    S.bad = l => l.filter(e => (st.get(e) || {}).no).length; S.apply = () => { for (const e of S.all()) one(e); for (const [c, g] of outs) { if (c.state === 'closed') { outs.delete(c); continue; } g[0].gain.value = S.v; g[1].pan.value = S.b; } }; S.outs = outs;
    S.stop = () => { const l = S.all().filter(e => !e.paused && !e.ended); l.forEach(e => e.pause()); if (l.length) S.was = l; try { speechSynthesis.cancel(); } catch (e) { } return l.length; }; S.go = () => { const l = S.was; S.was = []; l.forEach(e => { const p = e.play(); if (p) p.catch(() => { }); }); return l.length; };
  }
  let n = 0; const run = S => { if (!S) return; if (o.set) { Object.assign(S, o.set); S.apply(); } if (o.stop) n += S.stop(); if (o.go) n += S.go(); }; run(S);
  const l = S.all(); return { n: l.length + S.outs.size, p: l.filter(e => !e.paused && !e.ended).length, was: S.was.length, no: S.bad(l), did: n };
})
