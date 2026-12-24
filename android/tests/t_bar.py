"""일반 방식의 주소 표시줄: 위 / 아래. 옮겨도 탭 · 읽던 자리가 그대로인지, 글자판 · 찾기 · 손짓 · 창 크기마다의 모습"""
from drv import *
import re
def size(): return tuple(map(int, re.search(r'(\d+)x(\d+)$', sh('wm size')).groups()))
def pos(p): door('set', 'addr.pos=' + p); time.sleep(.8)
def field(): return ui('주소: 10.0.2.2')
def kb(): return 'mInputShown=true' in sh('dumpsys input_method | grep mInputShown')
W_, H_ = size(); D = dens(); fresh(style='normal'); BASE = sh('wm size') 
try:
    door('load', H + '/p1'); loaded('/p1'); door('open', H + '/'); loaded('8767/'); time.sleep(1); js("(()=>{document.body.style.minHeight='6000px';window.keep=7;scrollTo(0,700);return 1})()"); time.sleep(.6)
    top0 = int(door('top')); h0 = js('innerHeight'); y0 = js('Math.round(scrollY)'); shot('b_top'); ok(top0 > 56 * D, 'bar on top', top0)
    pos('bottom'); s = st(); ok(len(s['tabs']) == 2 and js('window.keep') == 7 and abs(js('scrollY') - y0) < 3, 'move: same tabs, page and place', (js('scrollY'), y0)); t1 = int(door('top')); ok(top0 - t1 > 50 * D, 'page starts under the status bar', (top0, t1)); ok(abs(js('innerHeight') - h0) <= 4, 'page keeps its height', (js('innerHeight'), h0)); shot('b_bottom')
    f = field(); ok(f and f[1] > H_ * .85, 'address at the bottom', f); by = f[1]; cx = f[0]
    # 주소 메뉴
    touch('700 %d,%d|%d,%d' % (cx, by, cx, by)); time.sleep(1.3); s = st(); ok(s['sheet'] == 'addr' and not s['ring'] and not s['input'], 'hold address = menu', s['sheet']); shot('b_menu'); hit('주소 표시줄을 위로 옮기기'); u = ui('되돌리기'); shot('b_moved'); ok(int(door('top')) == top0, 'moved to the top'); u and tap(*u); time.sleep(.8); ok(u and int(door('top')) == t1, 'undo', (u, door('top')))
    # 입력: 글자판 위, 가장 맞는 것이 손가락 옆
    tap(cx, by); time.sleep(1.6); ok(st()['input'] and kb(), 'tap = input'); sh('input text p1'); time.sleep(1); shot('b_input'); a = ui('p1'); b = ui('Google에서 검색'); c = ui('열린 탭으로  ·  10.0.2.2'); ok(b and c and c[1] < b[1], 'best hit is the lowest', (a, b, c)); key(4); time.sleep(.6); key(4) if st()['input'] else 0; time.sleep(.6); ok(not st()['input'], 'closed')
    # 손짓: 위로 = 입력, 옆 = 탭, 홈으로 쓸기와 겹치지 않음
    touch('300 %d,%d|%d,%d' % (cx, by, cx, by - 90 * D)); time.sleep(1.2); ok(st()['input'], 'pull up = input'); key(4); time.sleep(.5); key(4) if st()['input'] else 0; time.sleep(.6)
    touch('260 %d,%d|%d,%d' % (cx - 100, by, cx + 420, by)); ok(wait(lambda: st()['cur'] == 0, 4), 'swipe = other tab'); door('sel', '1'); time.sleep(.8)
    swipe(W_ // 2, H_ - 6, W_ // 2, H_ // 3, 180); time.sleep(1.5); s = st(); ok(not s['input'] and not s['overOpen'] and s['over'] == 0, 'home swipe does not open anything', s); start(); time.sleep(1.5)
    # 내려 읽으면 비켜 있음
    door('set', 'bar.autohide=true')
    for p in ('bottom', 'top'):
        pos(p); js('(scrollTo(0,300),1)'); time.sleep(.4); swipe(W_ // 2, H_ * .4, W_ // 2, H_ * .55, 200); time.sleep(.8); h1 = js('innerHeight'); swipe(W_ // 2, H_ * .7, W_ // 2, H_ * .3, 300); time.sleep(1.3); h2 = js('innerHeight'); ok(h2 - h1 > 50, p + ': hides while reading down', (h1, h2)); shot('b_hide_' + p); swipe(W_ // 2, H_ * .3, W_ // 2, H_ * .5, 300); time.sleep(1); ok(abs(js('innerHeight') - h1) < 3, p + ': comes back', js('innerHeight'))
    door('set', 'bar.autohide=false')
    for p in ('bottom', 'top'):
        pos(p); door('act', 'find'); time.sleep(3); shot('b_find_' + p); n = ui('찾기 닫기'); ok(n and (n[1] > H_ * .4) == (p == 'bottom'), p + ': find bar side', n); key(4); time.sleep(.5); hit('찾기 닫기', 3); time.sleep(.6)
    pos('bottom')
    for n in ('menu', 'site'): door('sheet', n); time.sleep(1); shot('b_' + n); door('sheet', ''); time.sleep(.4)
    door('ui', 'settings'); time.sleep(1); door('ui', ''); door('pair', '0'); time.sleep(1.5); shot('b_split'); door('act', 'unpair'); time.sleep(.8)
    # 페이지의 입력 칸: 막대는 비키고 칸이 보임
    js("(()=>{const i=document.createElement('input');i.id='zz';i.style.cssText='position:fixed;bottom:4px;left:20px;height:40px;width:200px';document.body.append(i);return 1})()"); tapjs('zz'); time.sleep(2); ok(kb(), 'keyboard for the page'); r = js('[innerHeight,zz.getBoundingClientRect().bottom]'); ok(r[1] <= r[0], 'field above the keyboard', r); shot('b_form'); key(4); time.sleep(1); ok(js('innerHeight') > r[0] + 100, 'page grows back')
    # 새 탭 · 한눈에 보기 · 처음 한 번
    door('act', 'newtab'); time.sleep(1.2); key(4) if kb() else 0; time.sleep(.6); door('act', 'overview') if st()['overOpen'] else 0; shot('b_start'); door('sel', '1'); time.sleep(.8); door('act', 'overview'); time.sleep(1.2); shot('b_over'); door('act', 'overview'); time.sleep(.8); door('set', 'firstrun.done=false'); time.sleep(1.2); shot('b_wiz'); door('set', 'firstrun.done=true'); time.sleep(.8)
    # 창 크기마다
    for n, wh, dp in (('small', '720x1280', 320), ('land', '1600x720', 320), ('tab', '1600x2560', 320), ('tabland', '2560x1600', 320), ('p600', '1200x1920', 320)):
        sh('wm size ' + wh); sh('wm density %d' % dp); time.sleep(3); pos('bottom'); ok(js('window.keep') == 7 and len(st()['tabs']) == 3, n + ': page kept'); shot('b_%s' % n, 900); w, h = map(int, wh.split('x')); f = ui('주소: 10.0.2.2'); ok(f and f[1] > h - 100 * dp / 160, n + ': bar at the bottom', f)
        door('act', 'input'); time.sleep(1.8); sh('input text p1'); time.sleep(1); shot('b_%s_in' % n, 900); ok(st()['input'], n + ': input stays open'); key(4); time.sleep(.5); key(4) if st()['input'] else 0; time.sleep(.5); door('sheet', 'addr'); time.sleep(.9); shot('b_%s_menu' % n, 900); door('sheet', ''); time.sleep(.4)
        if n in ('land', 'tabland'): pos('top'); shot('b_%s_top' % n, 900)
finally: sh('wm size reset'); sh('wm density reset')
print(sh('logcat -d -s AndroidRuntime:E | tail -8')); end()
