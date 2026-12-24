"""세션: 끄고 켜기 · 갑자기 꺼짐 · 묶음 · 고정 · 나란히 보기 · 이전 기록 · 비공개 창 · 닫은 탭 · 이름 붙인 세션 · 켤 때 열 것"""
from drv import *
H = 'text/html; charset=utf-8'; s = Site({'/%s' % n: (H, '<title>%s</title><body style="height:4000px">%s' % (n, n)) for n in 'abcdefg'}); u = lambda n: s.a + '/' + n
b = Browser('ses'); b.go(u('a')); b.go(u('b')); b.go(u('c')); b.cmd('act', id='back'); b.until(lambda: b.cur()['t'] == 'b'); b.ev('scrollTo(0,700)'); time.sleep(1); b.cmd('open', urls=[u('d'), u('e'), u('f')]); b.until(lambda: b.cur()['t'] == 'f' and not b.cur()['load']); time.sleep(.5)
b.until(lambda: all(t['t'] in 'bdef' for t in b.st()['tabs']), 15); I = lambda n: next(t for t in b.st()['tabs'] if t['u'].endswith('/' + n)); b.cmd('t.group', ids=[I('d')['id'], I('e')['id']], name='묶음'); b.cmd('select', tab=I('b')['id']); b.cmd('act', id='pintab'); b.cmd('select', tab=I('f')['id']); b.cmd('t.split', b=I('e')['id']); time.sleep(.8)
b.cmd('open', urls=[u('g')], private=True); time.sleep(1.5); w0 = b.st(); ok(w0['windows'] == 2, '비공개 창')
def shape(): x = b.st(); return [(t['t'], t['p'], t['g'], t['past'], t['next']) for t in x['tabs']], next(t['t'] for t in x['tabs'] if t['cur'])
for w in range(2):
    if not b.st()['private']: break
    b.cmd('act', id='closewindow'); time.sleep(.5)
A = shape(); print(A); print('exit', b.quit()); b = Browser('ses', fresh=False); time.sleep(1.5); B = shape(); ok(A == B, '끄고 켜면 같은 탭 · 순서 · 묶음 · 고정 · 기록', B if A != B else ''); ok(b.st()['windows'] == 1, '비공개 창은 되살리지 않음'); ok(len([t for t in b.st()['tabs'] if t['shown']]) == 2, '나란히 보기도 되살림'); ok(I('b')['s'] == 'Off', '안 보는 탭은 읽지 않고 둠', I('b')['s'])
b.cmd('select', tab=I('b')['id']); ok(b.until(lambda: (b.ev('scrollY') or 0) > 600, 8), '보던 자리', b.ev('scrollY')); b.cmd('act', id='forward'); ok(b.until(lambda: b.cur()['u'] == u('c')), '되살린 탭의 앞으로'); b.cmd('act', id='back'); b.until(lambda: b.cur()['t'] == 'b' and not b.cur()['load'])
time.sleep(10); A = shape()
for i in range(8):   # 파이프가 바쁘면 명령이 가지 않으므로 꺼질 때까지 다시
    try:
        with open(r'\\.\pipe' + '\\' + b.pipe, 'r+b', buffering=0) as f: f.write(b'{"cmd":"t.kill"}\n'); f.read(1)   # 답을 기다려야 명령이 버려지지 않음
    except OSError as e: print('     kill', e.errno, getattr(e, 'winerror', None))
    if b.gone(5): break
assert b.gone(); b = Browser('ses', fresh=False); time.sleep(1.5); B = shape(); ok([x[0] for x in A[0]] == [x[0] for x in B[0]] and A[1] == B[1], '갑자기 꺼져도 되살림', (A, B) if A != B else ''); ok(b.st()['crashed'] and '되살렸' in (b.st()['toast'] or ''), '갑자기 꺼졌다고 알림', b.st()['toast'])
n = len(b.st()['tabs']); b.cmd('select', tab=I('d')['id']); b.until(lambda: b.cur()['s'] == 'Live'); b.cmd('act', id='closetab'); time.sleep(.3); ok(len(b.st()['tabs']) == n - 1, '탭 닫기'); b.cmd('act', id='reopen'); time.sleep(.6); ok(len(b.st()['tabs']) == n and b.cur()['u'] == u('d'), '닫은 탭 다시 열기', b.cur()['u'])
b.go('now://sessions'); b.until(lambda: b.ev("cur") == 'sessions'); b.ev("call('ses','save','일')"); b.until(lambda: b.ev("call('sessions').then(l=>l.length)") >= 1); sid = b.ev("call('sessions').then(l=>l.find(x=>x.name==='일').id)"); b.ev("call('ses','open',%r)" % sid); time.sleep(1.5); ok(b.st()['windows'] == 2, '이름 붙인 세션 열기', b.st()['windows']); R = []
for i in range(6):
    b.cmd('open', urls=[u('a')]); time.sleep(.02 * i); b.cmd('go', url='now://about'); R.append(bool(b.until(lambda: b.ev('cur') == 'about', 6))); b.cmd('open', urls=['now://flags']); time.sleep(.02 * i); b.cmd('go', url=u('b')); R.append(bool(b.until(lambda: b.ev('document.title') == 'b', 6)))
ok(all(R), '탭이 만들어지는 도중에 다른 곳으로 가도 열림', R); b.cmd('t.set', k='start.mode', v='pages'); b.cmd('t.set', k='start.pages', v=u('g')); print('exit', b.quit())
b = Browser('ses', fresh=False); time.sleep(1); ok([t['u'] for t in b.st()['tabs']] == [u('g')], '정해 둔 페이지로 시작', [t['u'] for t in b.st()['tabs']]); print('exit', b.quit(), OK); sys.exit(OK[1])
