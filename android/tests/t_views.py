"""읽기 · 찾기 · 앱 화면들 · 개인 탭 · 일반 방식 · 태블릿 크기 (사진을 남김)"""
from drv import *
fresh()
door('load', H + '/p7'); loaded('/p7'); time.sleep(.6); door('act', 'reader'); time.sleep(1.5); shot('reader'); door('act', 'reader'); door('act', 'find'); time.sleep(1.2); sh('input text 9'); time.sleep(1); shot('find'); key(4); key(4); time.sleep(.5)
for p in ('settings', 'practice', 'lists', 'devlog', 'history', 'about', 'ring', 'theme'): door('ui', p); time.sleep(.9); shot('p_' + p)
door('ui', ''); door('sheet', 'site'); time.sleep(.8); shot('s_site'); door('sheet', 'menu'); time.sleep(.8); shot('s_menu'); door('sheet', '')
door('act', 'private'); time.sleep(1.5); shot('start_private'); key(4); time.sleep(.4); door('load', H + '/p8'); loaded('/p8'); door('js', 'document.cookie="a=1"'); s = st(); ok(s['tabs'][s['cur']]['m'] == 'PRIVATE', 'private tab'); door('act', 'closetab'); time.sleep(.6); ok(H + '/p8' not in door('state'), 'private tab gone')
door('set', 'style=normal'); time.sleep(.8); shot('normal'); ok(len(st()['tabs']) >= 1, 'style switch keeps tabs'); door('act', 'input'); time.sleep(1.2); shot('normal_input'); key(4); key(4)
for k in (1, 2, 3, 4): door('open', H + '/p%d' % k); loaded('/p%d' % k); time.sleep(1)
door('group', '1 2 3'); time.sleep(.4); door('act', 'overview'); time.sleep(1.2); shot('over_group'); key(4); time.sleep(.6)
sh('wm size 1280x800'); sh('wm density 160'); time.sleep(2); shot('tab_normal', 1000); door('set', 'style=connet'); time.sleep(.8); door('pair', '1'); time.sleep(1.5); shot('tab_split', 1000); door('act', 'unpair'); door('set', 'bar.pos=left'); time.sleep(1); shot('tab_side', 1000); door('act', 'overview'); time.sleep(1.2); shot('tab_over', 1000); key(4); door('ui', 'settings'); time.sleep(.8); shot('tab_settings', 1000); sh('wm size reset'); sh('wm density reset')
print(sh('logcat -d -s AndroidRuntime:E | tail -12')); end()
