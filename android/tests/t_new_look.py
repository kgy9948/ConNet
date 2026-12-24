"""새 화면 셋의 모습: 밝은 테마 · 영어 · 큰 글자 · 태블릿. 눈으로 볼 것"""
from drv import *
import urllib.request, urllib.parse
SET = lambda **k: urllib.request.urlopen('http://127.0.0.1:8767/shopset?' + urllib.parse.urlencode(k)).read()
def tour(p):
    global D; D = dens(); SET(price='12,000', stock='5', news='겨울 옷 정리', gone=''); door('load', H + '/shop'); loaded('/shop'); time.sleep(1); door('sheet', 'menu'); time.sleep(1); shot(p + 'menu'); door('sheet', '')
    time.sleep(.4); door('act', 'fix'); time.sleep(.8); r = js('(()=>{const b=document.querySelector("#news").getBoundingClientRect();return [b.x+90,b.y+14]})()'); tap(r[0] * D, r[1] * D + int(door('top'))); time.sleep(.9); shot(p + 'fix'); door('act', 'follows'); time.sleep(.5); door('ui', '')
    key(4); time.sleep(.3); key(4) if json.loads(door('ed'))['on'] else 0; print('  edit still on:', json.loads(door('ed'))['on'])
    door('take', json.dumps({'v': 1, 'kind': 'connet-follow', 'items': [{'id': 'aa11', 'm': 5, 'url': H + '/shop', 'title': '손뜨개 장갑 가격', 'sel': 'b.price', 'every': 1440, 'unit': '원', 'last': int(time.time() * 1000), 'seen': 9e12, 'snaps': [{'t': int(time.time() * 1000) - 864e5 * 9, 'text': '13,000원'}, {'t': int(time.time() * 1000) - 864e5, 'text': '12,000원'}], 'nums': [[int(time.time() * 1000 - 864e5 * d), v] for d, v in ((60, 15000), (47, 14200), (31, 14900), (20, 13000), (9, 12500), (1, 12000))]}]})); time.sleep(.8); shot(p + 'ask'); hit('가져오기') or hit('Import'); time.sleep(1); shot(p + 'follows'); door('ui', 'follow:aa11'); time.sleep(1); shot(p + 'follow'); door('ui', ''); time.sleep(.5)
    for u in ('/p1', '/p2'): follow(H + u); loaded(u); time.sleep(.6)
    door('act', 'back'); time.sleep(.8); follow(H + '/p3'); loaded('/p3'); time.sleep(.8); door('act', 'path'); time.sleep(1); shot(p + 'path'); door('ui', '')
try:
    sh('cmd uimode night no'); fresh(lang='ko', style='normal'); J = lambda: sh('cmd jobscheduler get-job-state %s 77' % PK); x = J(); ok('unknown' in x, 'nothing planned without a follow', x); tour('L_'); x = J(); ok('unknown' not in x, 'planned with one', x)
    sh('settings put system font_scale 1.3'); fresh(lang='en'); tour('E_')
    sh('settings put system font_scale 1.0'); sh('cmd uimode night yes'); sh('wm size 2560x1600'); sh('wm density 320'); fresh(lang='ko'); tour('T_')
finally: sh('settings put system font_scale 1.0'); sh('wm size reset'); sh('wm density reset'); sh('cmd uimode night yes')
print(sh('logcat -d -s AndroidRuntime:E | tail -5')); end()
