"""탭 여러 개 고르기 · 한꺼번에 닫기 · 한 번에 되돌리기, 입력 칸의 반각 시작과 전각 주소"""
from drv import *
P = {'/%s' % c: ('text/html; charset=utf-8', '<!doctype html><title>%s</title>%s' % (c, c)) for c in 'abcdefghij'}; s = Site(P); b = Browser('picks', opts={'touch.on': False})
b.cmd('t.size', w=1400, h=800); b.go(s.a + '/a'); b.cmd('open', urls=[s.a + '/' + c for c in 'bcdefgh']); b.until(lambda: len(b.st()['tabs']) == 8 and all(not t['load'] for t in b.st()['tabs']), 20)
N = lambda: ''.join(t['u'][-1] for t in b.st()['tabs']); I = lambda c: next(t['id'] for t in b.st()['tabs'] if t['u'].endswith('/' + c)); Q = lambda **k_: b.cmd('t.picks', **k_)
def clk(c, mods='none', ev='down up', part=None):
    r = Q(id=I(c))['r']; x = r[0] + (r[2] - 16 if part == 'x' else r[2] // 2); b.cmd('t.mods', k=mods); b.cmd('t.mouse', c='strip', ev=ev, x=int(x), y=int(r[1] + r[3] // 2)); time.sleep(.25); b.cmd('t.mods', k='none')
KEY = lambda k_: (b.cmd('t.key', k=k_), time.sleep(.35))[0]
def menu(): b.cmd('t.menu', open='tab'); return b.cmd('t.menu')['items']
clk('b'); clk('d', 'ctrl'); clk('f', 'ctrl'); r = Q(); ok(r['n'] == 3 and '3' in r['toast'], 'Ctrl+누름으로 셋 고름 · 안내', r); b.shot('picks_bar.png')
m = b.cmd('t.menu', open='tab')['items']; ok(any('선택한 탭 3개 닫기' in x for x in m), '메뉴에 몇 개인지', [x for x in m if '닫기' in x])
KEY('Escape'); ok(Q()['n'] == 0, 'Esc 로 풀림'); clk('b'); clk('e', 'shift'); ok(Q()['n'] == 4, 'Shift: b 부터 e 까지', Q()); clk('g'); ok(Q()['n'] == 0 and N() == 'abcdefgh', '그냥 누르면 풀림')
clk('b'); clk('c', 'ctrl'); clk('f', 'ctrl'); KEY('Ctrl+W'); ok(N() == 'adegh', 'Ctrl+W 로 셋 모두', N()); KEY('Ctrl+Shift+T'); ok(N() == 'abcdefgh', '한 번에 모두 제자리로', N())
clk('d'); clk('e', 'ctrl'); clk('a', ev='mdown mup'); ok(N() == 'bcdefgh', '고르지 않은 탭의 가운데 단추: 그 탭만', N()); clk('d', ev='mdown mup'); ok(N() == 'bcfgh', '고른 탭의 가운데 단추: 모두', N()); Q(do=True); time.sleep(.4); ok(N() == 'bcdefgh', '안내의 되돌리기', N()); KEY('Ctrl+Shift+T'); ok(N() == 'abcdefgh', '그 앞의 하나도', N())
clk('g'); clk('h', 'ctrl'); clk('g', part='x'); ok(N() == 'abcdef', '고른 탭의 ×', N()); KEY('Ctrl+Shift+T'); clk('b'); clk('c', 'ctrl'); Q(focus=True); KEY('Delete'); ok(N() == 'adefgh', '탭 줄에서 Delete', N()); KEY('Ctrl+Shift+T'); ok(N() == 'abcdefgh', '되돌림', N())
clk('b'); clk('c', 'ctrl'); Q(do=True); time.sleep(.4); ok(N() == 'adefgh', '안내의 닫기', N()); KEY('Ctrl+Shift+T')
b.cmd('t.group', ids=[I('c'), I('d'), I('e')], name='묶음1') ; time.sleep(.3); g0 = Q()['groups']; clk('b'); clk('c', 'ctrl'); clk('d', 'ctrl'); clk('e', 'ctrl'); KEY('Ctrl+W'); ok(N() == 'afgh', '묶음까지 닫음', N()); KEY('Ctrl+Shift+T'); g1 = Q()['groups']; ok(N() == 'abcdefgh' and g1 == g0 and any(g0), '차례와 묶음 그대로', (N(), g0, g1))
clk('a'); b.cmd('act', id='pintab'); time.sleep(.3); clk('a'); clk('b', 'ctrl'); clk('f', 'ctrl'); m = b.cmd('t.menu', open='tab')['items']; ok(any('고정한 탭 1개 포함' in x for x in m), '메뉴: 고정한 탭을 알려 줌', [x for x in m if '닫기' in x]); KEY('Escape'); clk('a'); clk('b', 'ctrl'); clk('f', 'ctrl'); KEY('Ctrl+W'); ok(N() == 'acdegh' and '고정' in Q()['toast'], '고정한 탭은 남음', (N(), Q()['toast'])); KEY('Ctrl+Shift+T'); ok(N() == 'abcdefgh', '되돌림', N())
b.cmd('t.set', k='tabs.pos', v='left'); time.sleep(.6); clk('b'); clk('g', 'ctrl'); ok(Q()['n'] == 2, '세로 탭에서도'); b.shot('picks_side.png'); clk('g', ev='mdown mup'); ok(N() == 'acdefh', '세로 탭: 모두 닫음', N()); KEY('Ctrl+Shift+T'); b.cmd('t.set', k='tabs.pos', v='top'); time.sleep(.5)
clk('h'); clk('b', 'shift'); KEY('Ctrl+W'); ok(N() == 'a', '하나만 남기고', N()); KEY('Ctrl+Shift+T'); ok(N() == 'abcdefgh', '일곱 개를 한 번에', N())
# 반각: 전각을 켜 둔 채 칸에 들어오면 전각만 꺼짐
b.cmd('t.type', s=''); b.cmd('t.ime', s='', k=''); CV = lambda v=-1: int(b.cmd('t.conv', set=v)['conv'])
def leave(): KEY('Escape'); KEY('Escape'); Q(focus=True); time.sleep(.2)
ok(CV(9) == 9, '칸 안에서 전자로 바꾸면 그대로', CV()); leave(); CV(9); b.cmd('t.type', s=''); time.sleep(.3); ok(CV() == 1, '주소 칸에 들어오면: 한글 상태는 두고 전각만 끔', CV()); leave(); CV(8); b.cmd('t.type', s=''); time.sleep(.3); ok(CV() == 0, '영어 전각도', CV()); leave(); CV(1); b.cmd('t.type', s=''); time.sleep(.3); ok(CV() == 1, '반각이면 건드리지 않음', CV())
leave(); CV(8); b.cmd('act', id='find'); time.sleep(.4); ok(CV() == 0, '페이지에서 찾기 칸', CV()); leave(); CV(8); b.cmd('act', id='palette'); time.sleep(.4); ok(CV() == 0, '명령 찾기 칸', CV()); KEY('Escape')
R = lambda q: b.cmd('t.resolve', s=q)['r']; ok(R('ｎａｖｅｒ．ｃｏｍ') == 'https://naver.com', '전각 주소', R('ｎａｖｅｒ．ｃｏｍ')); ok(R('ｅｓｐ８２６６') == R('esp8266') and 'esp8266' in R('esp8266'), '전각 검색어', R('ｅｓｐ８２６６'))
# ConNet 모양
b.cmd('t.set', k='style', v='connet'); time.sleep(1)
def deck(c, mods='none', ev='down up'):
    r = next((z for z in b.cmd('t.map')['l'] if z.get('t') == c), None); b.cmd('t.mods', k=mods); r and b.cmd('t.mouse', c='deck', ev=ev, x=int(r['x']), y=int(r['y'])); time.sleep(.3); b.cmd('t.mods', k='none'); return r
deck('c'); deck('d', 'ctrl'); deck('e', 'ctrl'); ok(Q()['n'] == 3, 'ConNet 탭 줄에서 고름', Q()); b.shot('picks_dock.png'); KEY('Ctrl+W'); ok(N() == 'abfgh', 'ConNet: 모두 닫음', N()); KEY('Ctrl+Shift+T'); ok(N() == 'abcdefgh', 'ConNet: 되돌림', N())
b.cmd('act', id='overview'); time.sleep(.7)
def card(c, mods='none', ev='down up'):
    r = next(z for z in b.cmd('t.map', c='over')['l'] if z.get('t') == c and 'nx' in z); b.cmd('t.mods', k=mods); b.cmd('t.mouse', c='over', ev=ev, x=int(r['x']), y=int(r['y'])); time.sleep(.3); b.cmd('t.mods', k='none')
card('b', 'ctrl'); card('g', 'ctrl'); n = int(Q()['n']); b.shot('picks_over.png'); ok(n == 3, '한눈에 보기에서 고름 (지금 탭 포함)', n); KEY('Escape'); ok(Q()['n'] == 0, '한눈에 보기: Esc 는 고른 것부터 풂'); card('b', 'ctrl'); card('g', 'ctrl'); KEY('Delete'); ok(len(N()) == 5, '한눈에 보기: Delete 로 모두', N()); KEY('Ctrl+Shift+T'); ok(N() == 'abcdefgh', '되돌림', N())
print('exit', b.quit(), OK); sys.exit(OK[1])
