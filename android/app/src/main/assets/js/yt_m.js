// 유튜브 광고 차단의 휴대폰 화면(m.youtube.com) 몫: PC 판 yt.js 가 다루지 않는 ytm-* 조각. CFG 는 앱이 넣음
(() => {
  'use strict'; if (!/(^|\.)(youtube\.com|youtube-nocookie\.com)$/.test(location.hostname)) return; const CFG = /*CFG*/{}, M = CFG.m || {}, B = CFG.b || {}; if (CFG.guest && /(^|; )(__Secure-3PAPISID|SAPISID)=/.test(document.cookie)) return;
  if ((CFG.free || []).includes((/[?&]v=([\w-]{11})/.exec(location.search) || [])[1])) return;
  const D = document, CSS = {
    feed: 'ad-slot-renderer,ytm-ad-slot-renderer,ytm-rich-item-renderer:has(ad-slot-renderer),ytm-item-section-renderer:has(>lazy-list>ad-slot-renderer:only-child),ytm-promoted-sparkles-text-search-renderer,ytm-promoted-video-renderer,ytm-compact-promoted-video-renderer,ytm-in-feed-ad-layout-renderer,ytm-search-pyv-renderer,ytm-statement-banner-renderer,ytm-display-ad-renderer,ytm-brand-video-singleton-renderer',
    overlay: 'ytm-companion-slot,ytm-companion-slot-renderer,ytm-action-companion-ad-renderer,.ytp-ad-action-interstitial',
    shelf: 'ytm-merch-shelf-renderer,ytm-product-list-renderer,ytm-ticket-shelf-renderer,ytm-shopping-carousel-renderer',
    premium: 'ytm-mealbar-promo-renderer,ytm-premium-promo-renderer,ytm-upsell-dialog-renderer', notice: 'ytm-enforcement-message-view-model' };
  // 보던 초를 가끔 알려 둠: 중간 광고에서 막혀도 그 자리부터 다시 열 수 있게
  let last = -1; if (B.video) setInterval(() => { try { const p = D.querySelector('#movie_player,.html5-video-player'), v = p && p.querySelector('video'); if (!v || v.paused || p.classList.contains('ad-showing') || p.classList.contains('ad-interrupting') || Math.abs(v.currentTime - last) < 2) return; const d = p.getVideoData && p.getVideoData(); if (d && d.video_id && v.currentTime > 3) { last = v.currentTime; D.dispatchEvent(new CustomEvent(CFG.ev, { detail: JSON.stringify({ t: 'pos', v: d.video_id, s: Math.floor(last) }) })); } } catch (e) { } }, 3000);
  if (M.hide) { const f = () => { const s = D.createElement('style'); s.textContent = Object.keys(CSS).filter(k => B[k]).map(k => CSS[k].split(/,(?![^(]*\))/).map(x => x + '{display:none!important}').join('\n')).join('\n'); (D.head || D.documentElement).append(s); }; if (D.documentElement) f(); else new MutationObserver((_, o) => { if (D.documentElement) { o.disconnect(); f(); } }).observe(D, { childList: true }); }
})();
