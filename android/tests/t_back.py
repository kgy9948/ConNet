"""뒤로 · 앞으로: 앞 페이지가 다시 읽히지 않고 보던 자리 그대로 곧바로 나오는지 (두 사이트를 오가며), 차단 · 숫자 · 소리도 그대로인지"""
from drv import *
A, L = H, 'http://localhost:8767'; sh('true'); adb('reverse', 'tcp:8767', 'tcp:8767')      # localhost = 다른 사이트
fresh(); cur = lambda: (lambda s: s['tabs'][s['cur']])(st())
def mark(y=900): js('(window.__m=1,scrollTo(0,%d),1)' % y); time.sleep(.9)
def go(u): follow(u); loaded(u[8:], 10); time.sleep(1)
page = lambda r: [r[k] for k in ('r1', 'r2', 'r3') if k in r and '/icon' not in r[k] and 'favicon' not in r[k]]      # 사이트 그림 말고 받은 것
def back(how='key', ms=2500): r = json.loads(door('back', '%s %d' % (how, ms))); print('  ', {k: v for k, v in r.items() if k != 'url'}); return r
print('  cache', door('bfc')); door('load', A + '/p1'); loaded('/p1'); mark()
go(A + '/p2'); mark(500); r = back(); ok(r['kept'] and r['y'] == 900 and not page(r), 'back: page kept, same place, nothing loaded', r); ok(r['prog'] == 100 and cur()['p'] == 100, 'not shown as loading', cur()); ok(cur()['u'].endswith('/p1') and cur()['t'] == '1번째 글' and cur()['fwd'], 'address and title', cur()); ok(r.get('draw', 9999) < 400, 'button: drawn at once', r)
door('act', 'forward'); time.sleep(1.5); ok(js('window.__m') == 1 and js('Math.round(scrollY)') == 500, 'forward too'); r = back('slide'); ok(r['kept'] and r.get('open', 9999) - r['lift'] < 700, 'swipe: picture goes away at once', r)
# 다른 사이트를 거쳐 여러 걸음
go(L + '/p3'); mark(300); go(A + '/p4'); mark(700); go(L + '/ads'); mark(0); time.sleep(1); b = cur()['b']; ads = js('getComputedStyle(ad1).display'); go(A + '/p5'); time.sleep(.5)
r = back(); ok(r['kept'] and '/ads' in r['url'], 'back over another site', r); ok(js('getComputedStyle(ad1).display') == ads, 'hidden ads stay hidden', ads); ok(cur()['b'] == b, 'blocked count comes back', (b, cur()['b']))
r = back(); ok(r['kept'] and r['y'] == 700, 'second step', r); r = back(); ok(r['kept'] and r['y'] == 300, 'third step', r); js('(fetch("https://www.google-analytics.com/collect?v=9").then(()=>window.Q="ok",()=>window.Q="fail"),1)'); time.sleep(1); ok(js('window.Q') == 'fail', 'blocking still works on the kept page', js('window.Q')); ok(cur()['b'] >= 1, 'and is counted', cur()['b'])
# 설정을 바꾸면 옛 모습이 남지 않아야 함
door('load', A + '/p1'); loaded('/p1'); mark(); go(A + '/p2'); door('set', 'zoom.def=120'); time.sleep(.5); r = back(); ok(not r['kept'] and r['url'].endswith('/p1'), 'changed settings: loaded again', r); door('set', 'zoom.def=100')
# 소리는 떠나면 멈춤
door('load', A + '/audio'); loaded('/audio'); tapjs('document.querySelector("#b")'); wait(lambda: cur()['snd'], 6, 'sound'); js('(window.__m=1,1)'); go(A + '/p6'); time.sleep(1); ok(not cur()['snd'], 'sound sign gone'); r = back(); ok(not js('window.A?!A.paused:false') if r['kept'] else True, 'sound stopped on leaving', r)
print(sh('logcat -d -s AndroidRuntime:E ConNet:* | tail -4')); end()
