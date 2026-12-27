"""새로 고침 · 멈춤 · 홈 · 앞으로 단추: 두 방식, 세운 막대, 좁은 창, 단축키"""
import sys
from win import *
H = 'text/html; charset=utf-8'; SH = '--shot' in sys.argv; O = {'https': 'off'}
s = Site({'/plain': (H, '<title>보통</title><a href=/two>two</a>'), '/two': (H, '<title>둘</title>2'), '/slow': lambda h: (time.sleep(4), (200, {'Content-Type': H}, '<title>느림</title>x'))[1]}); U = lambda: s.a + '/'
def go(u, t=None): b.cmd('go', url=u); time.sleep(.3); return b.until(lambda: not b.cur()['load'] and (not t or b.cur()['t'] == t), 12)
for st, pos in (('connet', 'bottom'), ('connet', 'left'), ('normal', '')):
    n = st + (' ' + pos if pos else ''); b = Browser('btn_' + st + pos, opts={**O, 'style': st, **({'dock.pos': pos} if pos else {})}); b.cmd('t.size', w=1200, h=760); go(U() + 'plain', '보통'); mp = lambda: {z['k']: z for z in b.cmd('t.map')['l'] if z['k'] in ('Back', 'Fwd', 'Reload', 'Home', 'Lock')}; hits = lambda p: len(s.hits(p))
    if st == 'connet':
        def click(k): z = mp()[k]; [b.cmd('t.mouse', c='deck', ev=e, x=int(z['x']), y=int(z['y'])) for e in ('move', 'down', 'up')]
        m = mp(); ok({'Back', 'Reload', 'Home', 'Lock'} <= set(m) and 'Fwd' not in m, n + ': 뒤로 · 새로 고침 · 홈', list(m)); SH and b.shot('btn_%s%s.png' % (st, pos)); k = hits('/plain'); click('Reload'); ok(b.until(lambda: hits('/plain') == k + 1, 6), n + ': 새로 고침'); go(U() + 'two', '둘'); click('Back'); ok(b.until(lambda: b.cur()['t'] == '보통' and 'Fwd' in mp(), 6), n + ': 갈 곳이 있으면 앞으로도'); click('Fwd'); ok(b.until(lambda: b.cur()['t'] == '둘', 6), n + ': 앞으로')
        b.cmd('go', url=U() + 'slow'); time.sleep(.8); click('Reload'); ok(b.until(lambda: not b.cur()['load'], 2.5), n + ': 여는 중에는 멈춤'); click('Home'); ok(b.until(lambda: b.cur()['u'].startswith('now://start') or b.cur()['u'] == 'now://newtab' or 'now://' in b.cur()['u'], 6), n + ': 홈', b.cur()['u'])
        b.cmd('t.set', k='home.url', v=U() + 'two'); click('Home'); ok(b.until(lambda: b.cur()['t'] == '둘', 8), n + ': 정한 홈 주소로'); b.cmd('t.set', k='dock.btns', v='back reload'); time.sleep(.3); ok('Home' not in mp(), n + ': 고른 것만'); b.cmd('t.set', k='dock.btns', v='back forward reload home')
        if pos == 'bottom':
            b.cmd('t.size', w=430, h=600); time.sleep(.5); m = mp(); ok('Back' in m and 'Lock' in m and m['Lock']['x'] > 0, n + ': 좁은 창에서는 접음', list(m)); SH and b.shot('btn_narrow.png')
        else: b.cmd('t.set', k='dock.width', v=180); time.sleep(.4); m = mp(); ok('Lock' in m and 'Back' in m, n + ': 좁은 막대', list(m)); SH and b.shot('btn_left_narrow.png')
    else: SH and b.shot('btn_normal.png'); x = [z for z in b.cmd('t.btns')['l']] ; ok('home' in x and 'reload' in x and 'back' in x, n + ': 단추', x)
    k = hits('/plain'); go(U() + 'plain', '보통'); k = hits('/plain'); b.cmd('t.key', k='F5'); ok(b.until(lambda: hits('/plain') == k + 1, 6), n + ': F5'); b.cmd('t.key', k='Ctrl+F5'); ok(b.until(lambda: hits('/plain') == k + 2, 6), n + ': Ctrl+F5'); b.cmd('t.set', k='home.url', v=''); b.cmd('t.key', k='Alt+Home'); ok(b.until(lambda: b.cur()['u'].startswith('now://'), 6), n + ': Alt+Home', b.cur()['u']); b.quit()
print('exit', OK); sys.exit(OK[1])
