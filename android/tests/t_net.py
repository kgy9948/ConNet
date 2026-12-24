"""바깥 사이트로: HTTPS 먼저 · 인증서 오류 · 위험한 사이트 · PC 화면 · 사용자 스크립트 · 소리/동영상 (인터넷 필요)"""
from drv import *
fresh(); cur = lambda: (lambda s: s['tabs'][s['cur']])(st())
door('load', 'http://neverssl.com/'); r = wait(lambda: cur()['p'] == 100 and cur()['u'].startswith('http') and cur()['t'], 40); print('  neverssl', cur()['u'], cur().get('e'))
ok(cur()['u'].startswith('http'), 'http-only site opens')
door('set', 'https=only'); door('load', 'http://http.badssl.com/'); r = wait(lambda: (cur().get('e') or '').startswith('http') or cur().get('e'), 30); print('  only:', cur().get('e'), cur()['u']); door('set', 'https=try')
door('load', 'https://expired.badssl.com/'); ok(wait(lambda: (cur().get('e') or '').startswith('ssl'), 25), 'expired certificate stops', cur()); shot('e_ssl')
door('load', 'https://testsafebrowsing.appspot.com/s/phishing.html'); r = wait(lambda: (cur().get('e') or '').startswith('danger'), 25); print('  safe browsing page:', bool(r), cur().get('e'), cur()['u']); shot('e_danger')
door('load', 'https://example.com/?utm_source=x&fbclid=1&a=2'); ok(loaded('example.com', 25) and cur()['u'].endswith('/?a=2'), 'tracking tags removed', cur()['u'])
door('act', 'desktop'); time.sleep(1); loaded('example', 20); ok('X11' in js('navigator.userAgent') and js('innerWidth') > 800, 'desktop site', (js('navigator.userAgent'), js('innerWidth'))); door('act', 'desktop'); time.sleep(1); loaded('example', 20); ok('Mobile' in js('navigator.userAgent'), 'back to mobile')
door('script', '// @name t\n// @match https://example.com/*\n// @run-at document-start\nwindow.US=document.readyState;'); door('act', 'reload'); time.sleep(1); loaded('example', 20); ok(js('window.US') == 'loading', 'user script at document start', js('window.US')); door('script', '')
door('load', 'https://www.youtube.com/watch?v=aqz-KE-bpKQ'); loaded('youtube', 40); time.sleep(6); shot('yt'); print('  youtube', cur()['t'], 'blocked', cur()['b'], 'sound', cur()['snd'])
door('load', 'https://www.google.com/search?q=weather'); loaded('google', 30); time.sleep(3); shot('google'); door('load', 'https://news.daum.net/'); loaded('daum', 30); time.sleep(3); shot('daum'); door('load', 'https://www.nytimes.com/'); loaded('nytimes', 40); time.sleep(4); shot('nyt'); print('  nyt blocked', cur()['b']); print('  check', door('speed'), door('bench')); print(sh('logcat -d -s AndroidRuntime:E ConNet:* | tail -4')); end()
