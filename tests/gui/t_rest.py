"""성능 옆 칸: 막대의 숫자를 눌러 열기, 탭마다의 몫, 한도, 쉬는 탭 찾기 · 되돌리기, 재우지 않기"""
from drv import *
H = 'text/html; charset=utf-8'; s = Site({'/%d' % i: (H, '<title>글 %d</title><h1>글 %d</h1><script>window.x="a".repeat(%d)</script>' % (i, i, 9000000 if i == 3 else 10)) for i in range(6)})
b = Browser('rest', opts={'style': 'connet', 'style.picked': True, 'theme': 'dark' if '--dark' in sys.argv else 'light'}); b.cmd('t.size', w=1200, h=780); b.go(s.a + '/0')
for i in range(1, 6): b.cmd('open', urls=[(s.a if i % 2 else s.b) + '/%d' % i]); b.until(lambda: b.cur()['t'] == '글 %d' % i and not b.cur()['load'])
L = lambda **k_: b.cmd('t.sidemap', **k_)['l']; I = lambda t: next((i for i, r in enumerate(L()) if r['t'] == t), None); row = lambda t: L()[I(t)]; id_ = lambda t: next(x['id'] for x in b.st()['tabs'] if x['t'] == t)
b.until(lambda: any(i.get('t') == 'mem' for i in b.cmd('t.map', c='deck')['l']), 10); m = next(i for i in b.cmd('t.map', c='deck')['l'] if i.get('t') == 'mem'); b.cmd('t.mouse', c='deck', ev='move down up', x=m['x'], y=m['y']); ok(b.until(lambda: I('켜진 탭 6') is not None, 8), '숫자를 누르면 옆 칸에 탭마다의 몫', [r['t'] for r in L()])
time.sleep(1.5); r = row('글 5'); ok('MB' in r['s'] and 'CPU' in r['s'], '탭마다 메모리와 CPU', r['s']); ok(I('메모리 한도 없음') is not None, '한도 없음')
b.cmd('sleep', tab=id_('글 1')); b.cmd('discard', tab=id_('글 2')); time.sleep(3.2); ok(I('쉬는 탭 2') is not None and '바로 이어짐' in row('글 1')['s'] and '다시 읽음' in row('글 2')['s'], '쉬는 탭', (row('글 1')['s'], row('글 2')['s'])); b.cmd('t.set', k='ram.soft', v=4096); time.sleep(3.2); r = row('메모리 한도 4.0 GB') if I('메모리 한도 4.0 GB') is not None else next(r for r in L() if '한도' in r['t']); ok(0 < r['p'] < 1, '한도와 지금 쓰는 만큼', (r['t'], round(r['p'], 2))); b.shot('re_side.png')
i = I('글 3'); L(i=i, b=0); ok('재우지 않음' in row('글 3')['s'], '이 사이트는 재우지 않기', row('글 3')['s']); n = L(i=I('글 2')); ok(b.until(lambda: b.cur()['t'] == '글 2' and b.cur()['s'] == 'Live', 6), '쉬는 탭을 누르면 이어짐')
b.cmd('t.set', k='ram.soft', v=60); ok(b.until(lambda: any('내렸습니다' in r['t'] for r in L()), 12), '한도를 넘으면 한 일을 한 문장으로', next((r['t'] for r in L() if '내렸' in r['t']), '')); st = {x['t']: x['s'] for x in b.st()['tabs']}; ok(st['글 3'] == 'Live' and st['글 2'] == 'Live' and st['글 4'] == 'Off', '재우지 않을 사이트와 보는 탭은 그대로', st); b.shot('re_over.png')
print('exit', b.quit(), OK); sys.exit(OK[1])
