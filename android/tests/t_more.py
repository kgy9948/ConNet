"""대화 상자 · 내려받기 · 개인/임시 탭 · 읽기 · 일반 방식 · 설정 화면 · 태블릿 크기"""
from drv import *
fresh(); sh('rm -rf /sdcard/Download/ConNet'); door('load', H + '/dialogs'); loaded('/dialogs'); time.sleep(1)
def click(sel): door('js', 'setTimeout(()=>{%s.click()},50)' % sel)
def btn(t): return '[...document.querySelectorAll("button,a")].find(x=>x.textContent==="%s")' % t
click(btn('confirm')); ok(wait(lambda: 'Js' in st()['asks']), 'confirm uses own dialog'); time.sleep(.5); shot('d_confirm'); hit('확인'); ok(wait(lambda: js('window.A') is True), 'confirm answers true', js('window.A'))
click(btn('prompt')); wait(lambda: 'Js' in st()['asks']); time.sleep(.6); hit('확인'); ok(wait(lambda: js('window.A') == '홍길동'), 'prompt default', js('window.A'))
click(btn('위치')); r = wait(lambda: 'Perm' in st()['asks'], 5); print('  geolocation asks on http:', bool(r)); r and (shot('d_perm'), key(4)); time.sleep(.5)
door('js', 'window.open("/p3")'); time.sleep(1); s = st(); ok(len(s['tabs']) == 1, 'pop-up without a tap is blocked', s['toast'])
tapjs(btn('새 창')); ok(wait(lambda: len(st()['tabs']) == 2), 'tapped new window opens a tab'); ok(loaded('/p3'), 'new window loads'); key(4); ok(wait(lambda: len(st()['tabs']) == 1), 'back closes the child tab')
tapjs(btn('전화')); ok(wait(lambda: 'App' in st()['asks']), 'tel: asks first'); time.sleep(.4); shot('d_app'); key(4); time.sleep(.4)
tapjs(btn('앱 열기')); wait(lambda: 'App' in st()['asks']); hit('웹에서 계속'); ok(loaded('/p4'), 'intent fallback url'); door('act', 'back'); loaded('/dialogs'); time.sleep(.5)
tapjs('document.querySelector("input[type=file]")'); ok(wait(lambda: 'File' in st()['asks']), 'file input: own entry'); time.sleep(.4); shot('d_file'); key(4)
tapjs(btn('blob')); ok(wait(lambda: any('메모' in d for d in st()['downs'])), 'blob download', st()['downs'])
door('load', H + '/files'); loaded('/files'); time.sleep(.5); tapjs(btn('한글 이름 파일')); ok(wait(lambda: any(d.startswith('한글 문서') and 'done' in d for d in st()['downs'])), 'korean file name', st()['downs'])
time.sleep(1.5); tapjs(btn('24 MB')); wait(lambda: any('big' in d and ' run ' in d for d in st()['downs'])); time.sleep(1.2); door('ui', 'downloads'); time.sleep(.7); shot('downs'); p = hit('멈추기'); time.sleep(1); d = [x for x in st()['downs'] if 'big' in x][0]; ok('pause' in d and not d.split()[2].startswith('0/'), 'pause', d); hit('이어받기'); ok(wait(lambda: any('big' in d and 'done' in d for d in st()['downs']), 30), 'resume to the end', st()['downs']); print('  ', sh('sha256sum /sdcard/Download/ConNet/big.bin'), sh('ls /sdcard/Download/ConNet')); door('ui', '')
door('load', H + '/auth'); wait(lambda: 'Auth' in st()['asks']); time.sleep(.5); shot('d_auth'); key(4); time.sleep(.5); key(4) if st()['asks'] != '[]' else 0
door('load', 'http://10.0.2.2:1/'); ok(wait(lambda: st()['tabs'][0]['e']), 'connection error page', st()['tabs'][0]); time.sleep(.5); shot('e_net'); door('load', 'https://nope.invalid.example/'); wait(lambda: (st()['tabs'][0]['e'] or '').startswith('dns')); print('  ', st()['tabs'][0]['e'])
end()
