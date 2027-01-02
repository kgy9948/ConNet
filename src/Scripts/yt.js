(() => {
  // 유튜브 광고 차단 (직접 작성). 페이지보다 먼저 돎. 겹겹이: 자료 → 요청 → 숨기기 → 재생기 → 안내 치우기. CFG 는 앱이 넣음
  'use strict'; if (!/(^|\.)(youtube\.com|youtube-nocookie\.com)$/.test(location.hostname) || location.pathname.startsWith('/live_chat')) return; const CFG = /*CFG*/{}, M = CFG.m || {}, B = CFG.b || {}; let GUEST = !!M.guest && self === top && location.hostname === 'www.youtube.com'; if (GUEST) M.data = M.req = M.skip = M.fast = false;   // 페이지의 재생기는 손대지 않고, 차단은 안에 넣은 재생기에서
  if (CFG.guest && /(^|; )(__Secure-3PAPISID|SAPISID)=/.test(document.cookie)) return;
  // 이 영상만 광고 차단 없이: 아무것도 건드리지 않고, 다른 영상으로 넘어가면 다시 읽어 차단을 되살림
  const ID = () => (/[?&]v=([\w-]{11})/.exec(location.search) || /^\/(?:embed|shorts|live)\/([\w-]{11})/.exec(location.pathname) || [])[1] || ''; if ((CFG.free || []).includes(ID())) { document.addEventListener('yt-navigate-finish', () => { const v = ID(); if (v && !CFG.free.includes(v)) location.reload(); }); return; }
  const D = document, WATCH = /^\/(watch|embed|shorts|live)/, say = o => { try { D.dispatchEvent(new CustomEvent(CFG.ev, { detail: JSON.stringify(o) })); } catch (e) { } }, count = { data: 0, req: 0, skip: 0, jump: 0, fast: 0, note: 0, seg: 0 }; let allow = new Set(CFG.allow || []), chan = '', chanName = '', vid = '', told = '', ran = 0; const seeing = () => allow.size > 0 && allow.has(chan) && WATCH.test(location.pathname);
  const VIDEO = ['adPlacements', 'adSlots', 'playerAds', 'adBreakHeartbeatParams'], FEED = ['adSlotRenderer', 'promotedSparklesWebRenderer', 'promotedVideoRenderer', 'searchPyvRenderer', 'inFeedAdLayoutRenderer', 'bannerPromoRenderer', 'statementBannerRenderer', 'compactPromotedVideoRenderer', 'promotedSparklesTextSearchRenderer'];
  const KEY = /"(adPlacements|adSlots|playerAds|adBreakHeartbeatParams|adSlotRenderer|promoted\w+Renderer|searchPyvRenderer|inFeedAdLayoutRenderer|bannerPromoRenderer|statementBannerRenderer|bkaEnforcementMessageViewModel)"/;
  const player = p => {
    if (!p || typeof p !== 'object') return; const v = p.videoDetails; if (v && v.videoId) { vid = v.videoId; chan = v.channelId || ''; chanName = v.author || ''; } if (allow.has(chan)) return; let n = 0; if (B.video) for (const k of VIDEO) if (k in p) { delete p[k]; n++; }
    if (B.notice) try { const m = p.auxiliaryUi.messageRenderers; if (m && m.bkaEnforcementMessageViewModel) { delete m.bkaEnforcementMessageViewModel; n++; } } catch (e) { } count.data += n;
  };
  const bad = x => x && typeof x === 'object' && (FEED.some(k => k in x) || x.richItemRenderer && x.richItemRenderer.content && FEED.some(k => k in x.richItemRenderer.content) || x.command && x.command.reelWatchEndpoint && x.command.reelWatchEndpoint.adClientParams);
  const feed = (o, d) => { if (!o || typeof o !== 'object' || d > 40) return; if (Array.isArray(o)) { for (let i = o.length - 1; i >= 0; i--) if (bad(o[i])) { o.splice(i, 1); count.data++; } else feed(o[i], d + 1); return; } for (const k in o) { const v = o[k]; if (v && typeof v === 'object') feed(v, d + 1); } };
  const clean = o => { try { if (!o || typeof o !== 'object') return o; if (Array.isArray(o)) { for (const x of o) clean(x); return o; } if (o.videoDetails || o.adPlacements || o.playerAds || o.adSlots) player(o); if (o.playerResponse) player(o.playerResponse); if (B.feed && !seeing() && (o.contents || o.onResponseReceivedActions || o.onResponseReceivedCommands || o.onResponseReceivedEndpoints || o.entries)) feed(o, 0); } catch (e) { } return o; };
  const API = /\/youtubei\/v1\/(player|next|browse|search|get_watch|reel\/)|\/playlist\?|\/watch\?/;
  if (M.data) {
    for (const n of ['ytInitialPlayerResponse', 'ytInitialData']) { const d = Object.getOwnPropertyDescriptor(window, n); let v = clean(window[n]); try { Object.defineProperty(window, n, { configurable: true, enumerable: true, get: () => d && d.get ? d.get.call(window) : v, set: x => { x = clean(x); if (d && d.set) d.set.call(window, x); else v = x; } }); } catch (e) { } }
    const P = JSON.parse; JSON.parse = new Proxy(P, { apply(t, th, a) { const r = Reflect.apply(t, th, a); return typeof a[0] === 'string' && a[0].length > 200 && KEY.test(a[0]) ? clean(r) : r; } });
    const R = Response.prototype; R.json = new Proxy(R.json, { apply(t, th, a) { const p = Reflect.apply(t, th, a); return API.test(th.url) ? p.then(clean) : p; } });
    R.text = new Proxy(R.text, { apply(t, th, a) { const p = Reflect.apply(t, th, a); return API.test(th.url) ? p.then(s => { if (!KEY.test(s)) return s; try { return JSON.stringify(clean(P(s))); } catch (e) { return s; } }) : p; } });
    const X = XMLHttpRequest.prototype, seen = new WeakMap(), url = new WeakMap(); X.open = new Proxy(X.open, { apply(t, th, a) { url.set(th, String(a[1])); return Reflect.apply(t, th, a); } });
    for (const n of ['responseText', 'response']) { const d = Object.getOwnPropertyDescriptor(X, n), g = d.get; d.get = new Proxy(g, { apply(t, th, a) { const r = Reflect.apply(t, th, a); if (th.readyState !== 4 || !API.test(url.get(th) || '')) return r; if (r && typeof r === 'object') { if (th.responseType === 'json' && !seen.has(th)) { seen.set(th, 1); clean(r); } return r; } if (typeof r !== 'string' || !KEY.test(r)) return r; let c = seen.get(th); if (!c || c.a !== r) { try { c = { a: r, b: JSON.stringify(clean(P(r))) }; } catch (e) { c = { a: r, b: r }; } seen.set(th, c); } return c.b; } }); Object.defineProperty(X, n, d); }
  }
  // 요청 바꾸기: 목록에서 미리 보기로 틀 때처럼 광고 없는 재생을 요청. 광고를 볼 채널이 있으면 쉼 (요청할 때는 어느 채널인지 알 수 없음)
  if (M.req && B.video && !allow.size) {
    const edit = s => { try { if (typeof s !== 'string' || !s.includes('"contentPlaybackContext"')) return s; const o = JSON.parse(s), c = o.playbackContext && o.playbackContext.contentPlaybackContext; if (!c || c.isInlinePlaybackNoAd) return s; c.isInlinePlaybackNoAd = true; count.req++; return JSON.stringify(o); } catch (e) { return s; } }, PL = /\/youtubei\/v1\/(player|get_watch)/;
    window.fetch = new Proxy(window.fetch, { apply(t, th, a) { try { const q = a[0], u = q instanceof Request ? q.url : String(q); if (PL.test(u)) { if (a[1] && typeof a[1].body === 'string') a[1] = { ...a[1], body: edit(a[1].body) }; else if (q instanceof Request && q.method === 'POST' && !q.headers.get('content-encoding')) return q.clone().text().then(s => Reflect.apply(t, th, [new Request(q, { body: edit(s) })])); } } catch (e) { } return Reflect.apply(t, th, a); } });
    const X = XMLHttpRequest.prototype, u = new WeakMap(); X.open = new Proxy(X.open, { apply(t, th, a) { u.set(th, String(a[1])); return Reflect.apply(t, th, a); } }); X.send = new Proxy(X.send, { apply(t, th, a) { if (PL.test(u.get(th) || '')) a[0] = edit(a[0]); return Reflect.apply(t, th, a); } });
  }
  const CSS = { feed: '#masthead-ad,ytd-ad-slot-renderer,ytd-in-feed-ad-layout-renderer,ytd-display-ad-renderer,ytd-promoted-sparkles-web-renderer,ytd-promoted-sparkles-text-search-renderer,ytd-promoted-video-renderer,ytd-compact-promoted-video-renderer,ytd-search-pyv-renderer,ytd-banner-promo-renderer,ytd-statement-banner-renderer,ytd-rich-item-renderer:has(ytd-ad-slot-renderer),ytd-reel-video-renderer:has(ytd-ad-slot-renderer),ytm-promoted-sparkles-web-renderer,ytm-companion-ad-renderer', overlay: '.ytp-ad-overlay-container,.ytp-ad-image-overlay,.ytp-ad-overlay-slot,#player-ads,ytd-companion-slot-renderer,ytd-action-companion-ad-renderer,ytd-player-legacy-desktop-watch-ads-renderer,ytd-engagement-panel-section-list-renderer[target-id="engagement-panel-ads"]', shelf: 'ytd-merch-shelf-renderer,ytd-ticket-shelf-renderer,.ytp-featured-product,.ytp-suggested-action', premium: 'ytd-mealbar-promo-renderer,yt-mealbar-promo-renderer,ytmusic-mealbar-promo-renderer' };
  let sheet = null; const style = () => { if (!M.hide) return; const s = D.createElement('style'); s.textContent = Object.keys(CSS).filter(k => B[k]).map(k => CSS[k] + '{display:none!important}').join('\n'); (D.head || D.documentElement).append(s); sheet = s; }; if (D.documentElement) style(); else new MutationObserver((_, o) => { if (D.documentElement) { o.disconnect(); style(); } }).observe(D, { childList: true });
  // 재생기 살피기: 남은 광고 넘기기 · 안내 치우기 · 막힘 알아보기
  const $ = q => D.querySelector(q), vis = e => !!e && e.getClientRects().length > 0; let adAt = 0, kept = null, lastT = -1, stall = 0, noteAt = 0, segs = [], segV = '', segC = '', tm = 300;
  // ran: 광고가 아닌 영상이 나온 적이 있음 · idle: 받은 것이 없어 못 나오는 중 · net: 엔진이 어림한 속도(Mbps). 느린 것을 막힌 것으로 보지 않도록 앱이 판단
  const report = why => { if (told === vid + why) return; told = vid + why; const q = pick(), v = q && q.querySelector('video') || $('video'), c = navigator.connection; say({ t: 'stuck', why, v: vid, s: Math.floor(v && !adAt && v.currentTime || 0), n: count, ran: ran > 1, idle: !v || v.readyState < 3, net: c && c.downlink || 0, signed: /(^|; )(__Secure-3PAPISID|SAPISID)=/.test(D.cookie) }); };
  // 막힌 것 같아도 바로 알리지 않고 잠깐 지켜봄: 그 사이 영상이 나아가면 막힌 것이 아님 (안내가 떴다가 치워짐 · 지난 오류 화면이 남음)
  let pend = null, movedAt = 0, noteN = 0, adFrom = 0, adKey = '', adT = 0, lastV = null; const stuck = why => { const now = Date.now(); if (told === vid + why || why !== 'notice' && now - movedAt < 2000) return; if (!pend || pend.v !== vid) pend = { why, v: vid, at: now }; else if (why === 'refused') pend.why = why; /* 둘이 함께 잡혀도 처음부터 다시 세지 않음 */ pend.seen = now; };
  const settle = (v, now) => { if (!pend) return; if (pend.v !== vid || movedAt > pend.at + (pend.why === 'notice' ? 1000 : 0) || pend.why !== 'notice' && now - pend.seen > 3000) { pend = null; return; } if (now - pend.at < (ran > 3 ? 5000 : 2500)) return; const w = pend.why; pend = null; if (w === 'notice' && noteN < 3 && v && v.paused && v.readyState > 2) return; /* 받아 둔 채 멈춰 있음 = 사람이 멈춘 것 */ report(w); };
  // 살펴볼 재생기: 목록의 미리 보기 재생기도 같은 모양이므로, 보는 페이지의 것이나 화면에 가장 크게 보이는 것
  const pick = () => { const l = D.querySelectorAll('#movie_player,.html5-video-player'); if (l.length < 2) return l[0] || null; if (location.pathname === '/watch') { const m = D.querySelector('ytd-watch-flexy #movie_player,ytd-watch-grid #movie_player'); if (vis(m)) return m; } let best = l[0], top = 0; for (const e of l) { const b = e.getBoundingClientRect(), n = b.width * b.height * (b.bottom > 0 && b.top < innerHeight ? 1 : .01); if (n > top) { top = n; best = e; } } return best; };
  // 광고 표시만 남아 있고 나오는 것은 본편 (길이가 그 영상과 같음)
  const main = (p, v) => { try { const n = +p.getPlayerResponse().videoDetails.lengthSeconds; return n > 60 && Math.abs(v.duration - n) <= 1.5; } catch (e) { return false; } };
  // 재생기의 오류 화면: 옛 모양(.ytp-error)과 새 모양(#error-screen). 말이나 번호는 보지 않음. 없는 · 비공개 · 나라 제한 영상처럼 유튜브가 처음부터 못 튼다고 한 것은 우리 탓이 아님
  const errs = () => [...D.querySelectorAll('.ytp-error,#error-screen yt-player-interstitial-renderer,#error-screen yt-interstitial-view-model,yt-player-error-message-renderer,ytd-player-error-message-renderer')].filter(x => vis(x) && x.textContent.trim()); const wrong = p => { const e = errs()[0]; if (!e) return false; let r = null; try { r = p.getPlayerResponse(); } catch (x) { } const s = r && r.playabilityStatus && r.playabilityStatus.status, d = r && r.videoDetails; return !s || s === 'OK' || s === 'ERROR' && !!(d && d.title) || /(^|\D)\d{6,12}(\D|$)/.test(e.textContent); };
  // 영상은 준비되어 있는데 오류 화면이 위를 덮고만 있을 때가 있음: 걷고 틀어 봄. 3초 안에 나아가지 않으면 되돌려 놓고 다음 방법으로
  let hid = [], hidAt = 0, bare = ''; const back = () => { for (const x of hid) x.style.removeProperty('display'); hid = []; hidAt = 0; }, lift = now => { for (const e of errs()) { const x = e.closest('#error-screen,#player-error-message-container') || e; x.style.setProperty('display', 'none', 'important'); hid.push(x); } count.note++; hidAt = now; };
  let needs = ''; const need = p => { try { return /LOGIN_REQUIRED|AGE_|CONTENT_CHECK/.test(p.getPlayerResponse().playabilityStatus.status); } catch (e) { return false; } }; let wrongN = 0, deadAt = 0, runs = '';
  // 손님 재생기를 쓰는 페이지: 어느 영상인지만 알리고 안내 상자를 치움
  // Never detach a modal. Its owner must release focus, backdrop and scroll lock.
  const notices = new WeakSet();
  const closeNotice = en => {
    const dialog = en.closest('tp-yt-paper-dialog,dialog');
    if (!dialog || notices.has(en) || !vis(dialog)) return;
    notices.add(en);
    if (typeof dialog.close === 'function') {
      try { dialog.close(); count.note++; } catch (_) { /* keep visible and interactive */ }
    }
  };
  const lean = () => { if (vid && vid !== segV) { segV = vid; segs = []; say({ t: 'video', v: vid, c: '', cn: '', n: count }); } const en = $('ytd-enforcement-message-view-model'); if (!M.veil && en && B.notice) { closeNotice(en); } };
  // v2: 광고가 나오는 동안 재생기 위에 그 영상의 정지 그림을 덮고, 끝나면 걷음. 재생기의 것은 고치지 않음
  let cover = null; const veil = (p, on) => { if (!on) { if (cover) { cover.remove(); cover = null; } return; } if (cover && cover.isConnected) return; cover = D.createElement('div'); cover.setAttribute('aria-hidden', 'true'); cover.style.cssText = 'position:absolute;inset:0;z-index:58;background:#000 center/contain no-repeat;pointer-events:none'; if (vid) cover.style.backgroundImage = 'url("https://i.ytimg.com/vi/' + vid + '/hqdefault.jpg")'; p.append(cover); };
  // v2.5 owns only the active ad. Never seek a reused content video.
  let activeAd = null;
  function releaseAd() {
    const a = activeAd;
    activeAd = null;
    veil(null, false);
    if (!a) return;
    a.observer.disconnect();
    a.v.removeEventListener('emptied', releaseAd);
    try { if (a.v.playbackRate === a.speed) a.v.playbackRate = a.rate; } catch (_) {}
    if (a.v.muted && !a.muted) a.v.muted = false;
    adAt = 0;
  }
  function handleAd(p, v, now) {
    if (activeAd && (activeAd.v !== v || activeAd.p !== p || activeAd.src !== v.currentSrc)) releaseAd();
    if (!v) return;
    if (!activeAd) {
      const observer = new MutationObserver(() => {
        if (activeAd && activeAd.p === p && (!p.isConnected || !p.contains(v) ||
            !(p.classList.contains('ad-showing') || p.classList.contains('ad-interrupting')))) releaseAd();
      });
      activeAd = {p, v, src:v.currentSrc, muted:v.muted, rate:v.playbackRate, speed:0, observer, next:0, at:v.currentTime, moved:now};
      observer.observe(p, {attributes:true, attributeFilter:['class'], childList:true, subtree:true});
      v.addEventListener('emptied', releaseAd);
      adAt = now;
      v.muted = true;
      if (M.fast && !v.paused && Number.isFinite(v.duration) && v.duration > 0 && v.duration < 400 && v.playbackRate < 8) {
        try { v.playbackRate = 8; activeAd.speed = 8; count.fast++; } catch (_) {}
      }
      veil(p, true);
    }
    const a = activeAd;
    if (!a) return;
    const waiting = !v.paused || (!v.currentSrc && v.readyState === 0);
    if (!waiting || v.currentTime !== a.at) { a.at = v.currentTime; a.moved = now; }
    if (now - adAt > Math.max(5, CFG.wait || 8) * 1000) veil(p, false);
    if (waiting && now - a.moved > (CFG.wait || 8) * 1000) report('ad');
    if (now < a.next) return;
    const buttons = p.querySelectorAll('.ytp-skip-ad-button,.ytp-ad-skip-button-modern,.ytp-ad-skip-button,.ytp-ad-skip-button-container button,.ytp-skip-ad-button__text');
    for (const el of buttons) {
      const b = el.closest('button') || el;
      if (!vis(b) || b.disabled || b.getAttribute('aria-disabled') === 'true' || getComputedStyle(b).visibility === 'hidden') continue;
      a.next = now + 750;
      b.click(); count.skip++; break;
    }
  }
  if (M.veil) {
    window.addEventListener('pagehide', releaseAd);
    D.addEventListener('yt-navigate-start', releaseAd);
  }
  const tick = () => {
    const p = pick(), v = p && p.querySelector('video'), now = Date.now(); if (p && p.getVideoData) try { const d = p.getVideoData(); if (d && d.video_id && !p.classList.contains('ad-showing') && d.video_id !== vid) { vid = d.video_id; chan = ''; chanName = d.author || ''; } } catch (e) { }
    if ((allow.size || !chan) && p && p.getPlayerResponse) try { const d = p.getPlayerResponse().videoDetails; if (d && d.videoId === vid && d.channelId) chan = d.channelId; } catch (e) { }
    if (vid && vid !== segV) { segV = vid; segC = ''; segs = []; told = ''; ran = 0; wrongN = 0; deadAt = 0; noteN = 0; pend = null; movedAt = 0; back(); bare = ''; } if (vid && segC !== vid + chan) { segC = vid + chan; say({ t: 'video', v: vid, c: chan, cn: chanName, n: count }); } const see = seeing(); if (sheet && sheet.disabled !== see) sheet.disabled = see; if (see) { if (activeAd) releaseAd(); return; } const ad = !!p && (p.classList.contains('ad-showing') || p.classList.contains('ad-interrupting')) && !(v && main(p, v));
    if (v !== lastV) { lastV = v; lastT = -1; } if (v && !ad && lastT >= 0 && v.currentTime > lastT) movedAt = now;
    if (M.veil) { if (ad && B.video) { handleAd(p, v, now); return; } if (activeAd) releaseAd(); }
    if (ad && B.video) {
      // 여러 광고가 이어지면 하나씩 셈 (길이가 바뀜 · 처음으로 돌아감). 되감기만 되풀이하면 모두 합쳐 네 배까지
      const key = v ? v.currentSrc + Math.round(v.duration || 0) : '', at = v ? v.currentTime : 0; if (!adAt) { adAt = adFrom = now; } else if ((key !== adKey || at < adT - 1) && now - adFrom < CFG.wait * 4000) { adAt = now; } adKey = key; adT = at; if (M.skip) { const b = p.querySelector('.ytp-skip-ad-button,.ytp-ad-skip-button-modern,.ytp-ad-skip-button'); if (vis(b)) { b.click(); count.skip++; } }
      if (M.fast && v) { if (!kept) kept = { v, m: v.muted, r: v.playbackRate }; v.muted = true; if (isFinite(v.duration) && v.duration > 0 && v.duration < 400) { if (v.currentTime < v.duration - .3) { v.currentTime = v.duration - .1; count.jump++; } } else if (v.playbackRate < 8) { try { v.playbackRate = 16; count.fast++; } catch (e) { } } }
      if (now - adAt > CFG.wait * 1000) { report('ad'); if (!v || v.readyState < 3) { adAt = now; told = ''; } }
    } else { adAt = 0; if (kept) { kept.v.muted = kept.m; kept.v.playbackRate = kept.r; kept = null; } }
    const en = $('ytd-enforcement-message-view-model'); if (!M.veil && en && B.notice) { closeNotice(en); if (v && v.paused) v.play().catch(() => { }); if (now - noteAt > 4000) { noteAt = now; noteN++; stuck('notice'); } }
    if (!M.veil && B.still) { window._lact = now; const c = $('yt-confirm-dialog-renderer'); if (v && v.paused && vis(c)) { const k = c.querySelector('#confirm-button button,#confirm-button'); if (k) k.click(); } }
    if (p && !ad && /^\/(watch|embed|shorts)/.test(location.pathname)) { if (hidAt && now - hidAt > 3000) { if (movedAt > hidAt) hidAt = 0; else back(); }
      if (wrong(p)) { if (B.notice && v && vis(p) && now - movedAt < 2000) lift(now); else if (B.notice && v && vis(p) && v.readyState > 2 && bare !== vid) { bare = vid; lift(now); v.play().catch(() => { }); } else if (++wrongN > 2) stuck('refused'); } else if (CFG.gone && needs !== vid && need(p)) { needs = vid; say({ t: 'need', v: vid }); } else wrongN = 0;
      // 오류 화면조차 없이 검은 채로 시작하지 않음 (누르기를 기다리는 것 · 예고된 방송 · 못 트는 영상은 빼고): 연결이 느린 것인지는 앱이 확인
      let ok = false, st = 0; try { ok = p.getPlayerResponse().playabilityStatus.status === 'OK'; st = p.getPlayerState(); } catch (x) { } if (ok && st === -1 && !D.hidden && (!v || v.readyState === 0) && !vis(p.querySelector('.ytp-cued-thumbnail-overlay,.ytp-large-play-button'))) { if (!deadAt) deadAt = now; if (now - deadAt > CFG.wait * 1000) stuck('dead'); } else deadAt = 0;
      if (ran > 3 && runs !== vid) { runs = vid; say({ t: 'runs', v: vid }); } if (v && !v.paused && !v.ended && !D.hidden && p.classList.contains('buffering-mode') && v.currentTime === lastT) { stall += tm; if (stall > CFG.wait * 1500) { report('buffer'); stall = -CFG.wait * 3000; if (told === vid + 'buffer') told = ''; } } else if (stall > 0) stall = 0; if (v && !v.paused && lastT >= 0 && v.currentTime > lastT && v.currentTime - lastT < 3) { ran += v.currentTime - lastT; stall = 0; } lastT = v ? v.currentTime : -1; }
    settle(v, now);
    if (v && !ad) for (const [a, b] of segs) if (v.currentTime >= a && v.currentTime < b - .4) { v.currentTime = b; count.seg++; }
  };
  /*GUEST*/
  const loop = () => { tm = D.hidden ? 2000 : adAt ? 120 : /^\/(watch|embed|shorts)/.test(location.pathname) ? 400 : 1500; try { if (GUEST) { guest.tick(); lean(); } else tick(); } catch (e) { } setTimeout(loop, tm); }; setTimeout(loop, 300);
  D.addEventListener(CFG.ev + 'i', e => { let o; try { o = JSON.parse(e.detail); } catch (x) { return; } if (o.segs && o.v === vid) segs = o.segs; if (o.stat) { const v = $('video'); say({ t: 'stat', v: vid, c: chan, cn: chanName, n: count, s: Math.floor(GUEST ? guest.at() : v ? v.currentTime : 0), ad: !!adAt }); } });
})();
