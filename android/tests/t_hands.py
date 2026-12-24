"""손짓: 막대 · 가장자리 · 오므리기 · 누르고 있기 · 두드리기 (사진을 남김)"""
from drv import *
W_, H_ = map(int, re.search(r'(\d+)x(\d+)$', sh('wm size')).groups()) if (re := __import__('re')) else (0, 0); D = int(re.search(r'(\d+)$', sh('wm density')).group(1)) / 160
fresh(); by = H_ - 24 * D - 29 * D
door('load', H + '/'); loaded('8767/'); time.sleep(1); link('/p1'); loaded('/p1'); time.sleep(1.4)
for k in (2, 3): door('open', H + '/p%d' % k); loaded('/p%d' % k); time.sleep(1.3)
def T(s): touch(s)
cx = W_ / 2
# 막대를 옆으로
T('260 %d,%d|%d,%d' % (cx - 100, by, cx + 420, by)); ok(wait(lambda: st()['cur'] == 1, 4), 'bar swipe right = previous tab', st()['cur']); T('260 %d,%d|%d,%d' % (cx + 200, by, cx - 320, by)); time.sleep(.6); ok(wait(lambda: st()['cur'] == 2, 4), 'bar swipe left = next tab', st()['cur'])
T('1500 %d,%d|%d,%d|%d,%d' % (cx - 100, by, cx + 300, by, cx + 60, by)); time.sleep(.7); shot('h_slide'); time.sleep(1.4); ok(st()['cur'] == 2, 'returned slide keeps the tab')
# 막대를 위로
T('300 %d,%d|%d,%d' % (cx, by, cx, by - 90 * D)); time.sleep(1.2); s = st(); ok(s['input'] and not s['overOpen'], 'pull up = input', s); shot('h_input'); key(4); time.sleep(.5); key(4) if st()['input'] else 0; time.sleep(.6); ok(not st()['input'], 'back closes input')
T('1700 %d,%d|%d,%d|%d,%d' % (cx, by, cx, by - 380 * D, cx, by - 400 * D)); time.sleep(1.25); shot('h_pull'); time.sleep(1.6); s = st(); ok(s['overOpen'], 'pull further = overview', s); shot('over'); 
key(4); time.sleep(.9); ok(not st()['overOpen'], 'back closes overview')
# 누르고 있기
T('1500 %d,%d|%d,%d|%d,%d' % (cx, by, cx, by, cx + 1, by)); time.sleep(.9); shot('h_ring'); time.sleep(1.2); s = st(); ok(s['ring'], 'hold bar = quick menu stays', s); key(4); time.sleep(.4)
link('/p4'); loaded('/p4'); time.sleep(1.2)
T('900 %d,%d|%d,%d|%d,%d|%d,%d' % (cx, by, cx, by, cx, by, cx - 80 * D, by)); time.sleep(1.8); ok(wait(lambda: '/p3' in st()['tabs'][2]['u']), 'hold + left = back', st()['tabs'][2])
# 가장자리
link('/p4'); loaded('/p4'); time.sleep(1.4); s = st(); print('  sysBack', s['sysBack'], 'past', s['tabs'][2]['past'])
if s['sysBack']: swipe(4, H_ // 2, 700, H_ // 2, 300)
else: T('300 %d,%d|%d,%d' % (8 * D, H_ / 2, 300 * D, H_ / 2))
ok(wait(lambda: '/p3' in st()['tabs'][2]['u']), 'edge = back', st()['tabs'][2])
# 두 손가락
def pinch(a, b, y, ms=500): T('%d %d,%d;%d,%d|%d,%d;%d,%d' % (ms, cx - a * D, y, cx + a * D, y, cx - b * D, y, cx + b * D, y))
time.sleep(1); T('1600 %d,%d;%d,%d|%d,%d;%d,%d|%d,%d;%d,%d' % (cx - 150 * D, H_ / 2, cx + 150 * D, H_ / 2, cx - 80 * D, H_ / 2, cx + 80 * D, H_ / 2, cx - 70 * D, H_ / 2, cx + 70 * D, H_ / 2)); time.sleep(1.2); shot('h_pinch'); time.sleep(1.6); s = st(); ok(s['overOpen'], 'pinch out of the page = overview', s); key(4); time.sleep(.8)
door('load', H + '/map'); loaded('/map'); time.sleep(1); door('js', 'scrollTo(0,0)'); y = H_ * .35
pinch(150, 50, y); time.sleep(1.2); s = st(); g = js('G'); ok(not s['overOpen'] and g > 3, 'touch-action:none keeps the gesture', (s['over'], g, s['tabs'][2]['v'])); door('js', 'n.scrollIntoView()'); time.sleep(.5); pinch(150, 50, H_ * .4); time.sleep(1.2); s = st(); ok(not s['overOpen'], 'preventDefault keeps the gesture', (s['over'], js('G')))
n = len(st()['tabs']); door('act', 'closetab'); time.sleep(.8); T('60 %d,%d;%d,%d' % (cx - 90, H_ / 2, cx + 90, H_ / 2)); time.sleep(1.5); ok(len(st()['tabs']) == n, 'two-finger tap = undo', len(st()['tabs']))
# 링크 누르고 있기
door('sel', '0'); loaded('/p1'); door('load', H + '/'); loaded('8767/'); time.sleep(1); r = js('(()=>{const b=document.querySelector("a[href=\'/p2\']").getBoundingClientRect();return [b.x+b.width/2,b.y+b.height/2]})()'); lx, ly = r[0] * D, r[1] * D + int(door('top'))
T('2600 %d,%d|%d,%d|%d,%d' % (lx, ly, lx, ly, lx, ly + 1)); time.sleep(2.0); shot('h_peek'); time.sleep(1.6); s = st(); ok(s.get('peek'), 'hold link = preview', s); shot('h_peek2'); key(4); time.sleep(.6); ok(not st().get('peek'), 'back closes preview')
n = len(st()['tabs']); T('1700 %d,%d|%d,%d|%d,%d|%d,%d' % (lx, ly, lx, ly, lx, ly, lx + 130 * D, ly)); time.sleep(2.8); ok(len(st()['tabs']) == n + 1, 'hold link + side = new tab', len(st()['tabs']))
print(sh('logcat -d -s AndroidRuntime:E | tail -12')); end()
