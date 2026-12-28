  // 손님 재생기: 페이지는 로그인한 그대로 두고, 재생만 쿠키를 쓰지 않는 유튜브의 삽입용 재생기로. 페이지의 재생기는 세워 두고 자리만 씀.
  // 계정의 쿠키나 자료는 읽지도 옮기지도 않음. 삽입을 허락하지 않은 영상은 앱에 알림 (yt.js 안에 끼워 넣음: $ · vis · say · count 를 함께 씀)
  const guest = (() => {
    const O = 'https://www.youtube-nocookie.com', G = { on: '', no: '' }; let f = null, id = '', info = {}, seen = false, ended = false, quiet = 0, last = 0, big = false;
    const cmd = (func, ...args) => { try { f && f.contentWindow.postMessage(JSON.stringify({ event: 'command', func, args, id: 1, channel: 'widget' }), O); } catch (e) { } };
    const sec = u => { const m = /[?&#]t=(?:(\d+)h)?(?:(\d+)m)?(?:(\d+)s?)?(?:&|$)/.exec(u || ''); return m ? (+m[1] || 0) * 3600 + (+m[2] || 0) * 60 + (+m[3] || 0) : 0; };
    const spot = () => ['#movie_player', 'ytd-player', '#error-screen', '#player-container', '#player'].map($).find(e => { if (!e) return false; const r = e.getBoundingClientRect(); return r.width > 200 && r.height > 100; });
    const place = () => { if (!f || big) return; const e = spot(); if (!e) return; const r = e.getBoundingClientRect(), s = [r.left + scrollX, r.top + scrollY, r.width, r.height].map(Math.round).join(); if (f.dataset.at === s) return; f.dataset.at = s; const [x, y, w, h] = s.split(','); Object.assign(f.style, { left: x + 'px', top: y + 'px', width: w + 'px', height: h + 'px' }); };
    // 페이지의 재생기: 멈추고 소리도 끔. 다시 틀려고 하면 또 멈춤
    const hush = () => { const p = $('#movie_player'); if (!p) return; try { const s = p.getPlayerState && p.getPlayerState(); if (s === 1 || s === 3 || !quiet) { p.mute && p.mute(); p.stopVideo && p.stopVideo(); quiet = 1; } } catch (e) { } const v = p.querySelector('video'); if (v && !v.paused) v.pause(); };
    const drop = () => { if (f) f.remove(); f = null; id = ''; info = {}; seen = ended = false; quiet = 0; };
    const open = (v, at) => {
      drop(); id = v; const x = D.createElement('iframe'); x.id = 'cn-guest'; x.allow = 'autoplay; fullscreen; encrypted-media; picture-in-picture'; x.allowFullscreen = true; x.referrerPolicy = 'strict-origin-when-cross-origin'; x.title = 'YouTube'; x.style.cssText = 'position:absolute;border:0;background:#000;z-index:1000;border-radius:inherit';
      x.src = O + '/embed/' + v + '?autoplay=1&enablejsapi=1&rel=0&origin=' + encodeURIComponent(location.origin) + (at > 0 ? '&start=' + at : '') + (D.documentElement.lang ? '&hl=' + encodeURIComponent(D.documentElement.lang) : ''); x.addEventListener('load', () => { const hi = () => { if (f === x && info.playerState === undefined) { x.contentWindow.postMessage(JSON.stringify({ event: 'listening', id: 1, channel: 'widget' }), O); setTimeout(hi, 500); } }; hi(); for (const e of ['onStateChange', 'onError']) cmd('addEventListener', e); }); f = x; D.body.append(x); place();
    };
    const next = () => { const p = $('#movie_player'), was = ID(); try { p.nextVideo(); } catch (e) { } setTimeout(() => { if (ID() !== was) return; const a = $('ytd-playlist-panel-video-renderer[selected] + ytd-playlist-panel-video-renderer a[href*="watch?v="],ytd-watch-next-secondary-results-renderer a[href*="/watch?v="]'); if (a) a.click(); }, 700); };
    const auto = () => { const b = $('.ytp-autonav-toggle-button'); return /[?&]list=/.test(location.search) || !b || b.getAttribute('aria-checked') !== 'false'; };
    window.addEventListener('message', e => {
      if (!f || e.source !== f.contentWindow || e.origin !== O) return; let m; try { m = typeof e.data === 'string' ? JSON.parse(e.data) : e.data; } catch (x) { return; } if (!m) return;
      if (m.info && typeof m.info === 'object') { Object.assign(info, m.info); last = Date.now(); } if (m.event === 'onStateChange') info.playerState = m.info;
      if (m.event === 'onError' || info.videoData && info.videoData.errorCode && /^(101|150|100|2|5|153)$/.test(info.videoData.errorCode)) { if (G.no !== id) { G.no = id; const v = id, s = Math.floor(info.currentTime || sec(location.search)); drop(); say({ t: 'guestno', v, s, n: count }); } return; }
      if (info.playerState === 1 && !seen) { seen = true; say({ t: 'guest', v: id, n: count }); } if (info.playerState === 0 && seen && !ended) { ended = true; if (auto()) next(); } else if (info.playerState === 1) ended = false;
    });
    const typing = e => { const t = e.composedPath ? e.composedPath()[0] : e.target; return t && (t.isContentEditable || /^(INPUT|TEXTAREA|SELECT)$/.test(t.tagName)); }, seek = s => { s = Math.max(0, info.duration ? Math.min(s, info.duration - .5) : s); info.currentTime = s; cmd('seekTo', s, true); };
    // 페이지에 초점이 있을 때의 자판 (재생기를 누른 뒤에는 재생기가 스스로 받음). t(영화관) 는 페이지의 것 그대로
    window.addEventListener('keydown', e => {
      if (!f || e.ctrlKey || e.altKey || e.metaKey || typing(e)) return; const k = e.key, t = info.currentTime || 0; let did = true;
      if (k === ' ' || k === 'k' || k === 'K') { if (k === ' ' && /^(BUTTON|A|TP-YT-PAPER-ITEM)$/.test((e.target || {}).tagName || '')) return; cmd(info.playerState === 1 ? 'pauseVideo' : 'playVideo'); info.playerState = info.playerState === 1 ? 2 : 1; } else if (k === 'ArrowLeft') seek(t - 5); else if (k === 'ArrowRight') seek(t + 5); else if (k === 'j' || k === 'J') seek(t - 10); else if (k === 'l' || k === 'L') seek(t + 10); else if (k === 'm' || k === 'M') { cmd(info.muted ? 'unMute' : 'mute'); info.muted = !info.muted; }
      else if (k === 'f' || k === 'F') { if (D.fullscreenElement) D.exitFullscreen(); else f.requestFullscreen().then(() => f && f.focus()).catch(() => { }); } else if (k === 'N' && e.shiftKey) next(); else if ((k === '>' || k === '<') && e.shiftKey) { const r = Math.max(.25, Math.min(2, (info.playbackRate || 1) + (k === '>' ? .25 : -.25))); info.playbackRate = r; cmd('setPlaybackRate', r); } else if (/^[0-9]$/.test(k) && info.duration) seek(info.duration * +k / 10); else did = false;
      if (did) { e.preventDefault(); e.stopImmediatePropagation(); }
    }, true);
    // 설명 · 댓글의 시간 링크
    window.addEventListener('click', e => { if (!f || e.button || e.ctrlKey || e.shiftKey || e.metaKey) return; const a = (e.composedPath ? e.composedPath() : []).find(x => x.tagName === 'A' && x.href); if (!a) return; let u; try { u = new URL(a.href, location.href); } catch (x) { return; } if (!/(^|\.)youtube\.com$/.test(u.hostname) || u.searchParams.get('v') !== id || !u.searchParams.get('t')) return; e.preventDefault(); e.stopImmediatePropagation(); seek(sec(u.search)); cmd('playVideo'); scrollTo({ top: 0, behavior: 'smooth' }); }, true);
    D.addEventListener('fullscreenchange', () => { big = !!f && D.fullscreenElement === f; if (!big && f) { f.dataset.at = ''; place(); } }); window.addEventListener('resize', () => place());
    // 사이트가 다시 열 때 이어 보도록 자리를 알려 줌
    G.at = () => f ? info.currentTime || 0 : 0; G.tick = () => { const v = location.pathname === '/watch' ? ID() : ''; if (!v || G.no === v) { if (f) drop(); return; } if (v !== id) { if (!D.body || !spot()) return; open(v, sec(location.search)); } vid = v; hush(); place(); if (segV === v) for (const [a, b] of segs) if (info.currentTime >= a && info.currentTime < b - .4 && Date.now() - last < 1500) { seek(b); count.seg++; } }; return G;
  })();
