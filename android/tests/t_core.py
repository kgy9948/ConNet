"""둘러보기 · 탭 · 뒤로 · 차단 · 내리기 · 세션"""
from drv import *
fresh(); door('set', 'https=try'); shot('start')
door('load', H + '/'); ok(loaded('8767/'), 'page loads', door('state')[:400]); time.sleep(1); shot('page')
s = st(); ok(s['tabs'][s['cur']]['t'] == '시험 페이지', 'title', s['tabs']); ok(js('[...document.images].every(i=>i.complete)'), 'images')
link('/p1'); ok(loaded('/p1'), 'link click'); time.sleep(1.2); s = st(); ok(s['tabs'][s['cur']]['back'], 'can go back'); 
key(4); ok(wait(lambda: st()['tabs'][0]['u'].endswith('8767/')), 'system back goes back'); door('act', 'forward'); ok(wait(lambda: st()['tabs'][0]['u'].endswith('/p1')), 'forward')
# 차단
for _ in range(4):      # 에뮬레이터의 인터넷이 큰 목록(EasyList)을 받다가 가끔 깨짐
    if int((wait(lambda: st().get('rules'), 90, 'filter lists') or '0').split('+')[0]) > 100000: break
    door('lists'); time.sleep(3); wait(lambda: not st()['lists'], 90, 'lists')
r = st().get('rules'); print('  rules', r)
door('load', H + '/ads'); loaded('/ads'); time.sleep(2.5); r = js('window.R'); print('  ', r, js('getComputedStyle(ad1).display'), door('rows')[:600], door('speed')); s = st(); nb = sum(x.startswith(('block', 'neutral')) for x in json.loads(door('rows'))); ok(s['tabs'][0]['b'] == nb >= 2, 'counted, same as in the log', (nb, s['tabs'][0])); ok(js('getComputedStyle(ad1).display') == 'none', 'cosmetic'); ok(r.get('f') == 'fail' or r.get('f') == 'ok', 'fetch answered', r); shot('ads')
door('load', H + '/fp'); loaded('/fp'); time.sleep(.5); print(js('o.textContent'))
# 탭 여러 개
for k in range(2, 6): door('open', H + '/p%d' % k); loaded('/p%d' % k); time.sleep(1.2)
s = st(); ok(len(s['tabs']) == 5 and s['live'] >= 4, 'five tabs', s); shot('bar')
door('act', 'closetab'); time.sleep(.6); ok(len(st()['tabs']) == 4, 'close'); door('act', 'reopen'); time.sleep(1.5); s = st(); ok(len(s['tabs']) == 5 and s['tabs'][s['cur']]['u'].endswith('/p5'), 'undo close', s['tabs'])
print('  mem', door('mem')); door('act', 'free'); time.sleep(.8); s = st(); ok(s['live'] == 1, 'unload others', s['live']); door('sel', '2'); ok(loaded('/p3'), 'wake'); 
door('sel', '0'); loaded('/fp'); time.sleep(.8); s = st(); ok(s['tabs'][0]['back'], 'history kept after unload', s['tabs'][0])
# 프로세스가 죽은 뒤
time.sleep(2); sh('input keyevent 3'); time.sleep(1.5); sh('am kill ' + PK); time.sleep(1); sh('am force-stop ' + PK); start(); time.sleep(3); s = st(); ok(len(s['tabs']) == 5 and s['tabs'][s['cur']]['u'].endswith('/fp'), 'session restored', s['tabs']); ok(wait(lambda: st()['tabs'][0]['back']), 'back history restored')
# 렌더러가 죽음
door('sel', '1'); loaded('/p2'); door('kill'); time.sleep(3); s = st(); ok(s['tabs'][1]['u'].endswith('/p2') and s['tabs'][1]['web'], 'renderer crash: reloaded', s['tabs'][1])
# 앞에서 온 주소
start(H + '/p9'); ok(loaded('/p9'), 'VIEW intent opens a tab'); print(sh('logcat -d -s ConNet:* AndroidRuntime:E | tail -15')); end()
