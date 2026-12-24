"""탭 30개: 살아 있는 수 · 메모리 · 프로세스가 죽은 뒤 · 카드 옮기기 · 글 고르기 · 빈 곳 누르기"""
from drv import *
import re
fresh(); D = dens(); W_, H_ = map(int, re.search(r'(\d+)x(\d+)$', sh('wm size')).groups())
door('many', '30 ' + H + '/p'); s = wait(lambda: (lambda s: len(s['tabs']) >= 30 and s)(st()), 60, '30 tabs'); time.sleep(3); s = st(); ok(s['live'] <= 7, 'few tabs stay loaded', s['live']); print('  live', s['live'], 'mem(app, pages est)', door('mem')); time.sleep(1); print('  ', door('mem'), re.sub(r'\s+', ' ', sh('dumpsys meminfo | grep -E "^ +[0-9,]+K: com.(google.android.webview|namulabs.connet)" | tail -2')))
door('act', 'overview'); time.sleep(1.6); shot('t_over30'); key(4); time.sleep(.6)
sh('input keyevent 3'); time.sleep(2); sh('am kill ' + PK); time.sleep(1.5); start(); wait(lambda: st()['cur'] >= 0, 25); time.sleep(2); s = st(); ok(len(s['tabs']) >= 30 and s['live'] == 1, 'all tabs back after process death, one loaded', (len(s['tabs']), s['live']))
door('sel', '3'); ok(loaded('/p'), 'old tab wakes'); s = st(); print('  ', s['tabs'][3]['u'])
# 글 고르기: 문단을 길게
door('js', 'scrollTo(0,0)'); r = js('(()=>{const b=document.querySelector("p").getBoundingClientRect();return [b.x+60,b.y+12]})()'); top = int(door('top')); x, y = r[0] * D, r[1] * D + top; swipe(int(x), int(y), int(x), int(y), 900); time.sleep(1.5); s = st(); ok(s['pick'], 'own selection bar', s); shot('t_select'); hit('복사'); time.sleep(.6); ok(not st()['pick'], 'copy closes it')
# 빈 곳
r = js('(()=>{const b=document.querySelector("img").getBoundingClientRect();return [b.x+b.width/2,b.bottom+4]})()'); door('js', 'document.body.style.paddingBottom="900px";scrollTo(0,1e6)'); time.sleep(.6); swipe(W_ // 2, int(H_ * .7), W_ // 2, int(H_ * .7), 900); time.sleep(1); s = st(); ok(s['ring'], 'hold empty spot = quick menu', s); shot('t_ring'); key(4) if s['ring'] else 0
# 카드 옮기기: 첫 카드를 둘째 카드 가운데로 = 그룹
door('sel', '0'); loaded(); door('act', 'overview'); time.sleep(1.6)
a = ui('0번째 글') or (W_ * .25, 400); print('  card', a); sh('input draganddrop %d %d %d %d 1500' % (W_ * .25, 400, W_ * .74, 420)); time.sleep(1.2); shot('t_group'); s = st(); print('  groups', [t['g'] for t in s['tabs'][:5]]); ok(any(t['g'] for t in s['tabs']), 'drag card on card = group')
door('act', 'reopen'); time.sleep(.8); ok(not any(t['g'] for t in st()['tabs']), 'undo grouping'); print(sh('logcat -d -s AndroidRuntime:E ConNet:* | tail -4')); end()
