"""까다로운 사이트: 엔진 그대로의 요청과 스크립트, 사이트 자신의 확인 도구를 막지 않음, 거부당하면 한 번만 다시, 해 볼 수 있는 것. 새로 고침 · 홈 단추도 여기서"""
import os, sys
os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = '--host-resolver-rules="MAP *.example 127.0.0.1"'
from win import *
H = 'text/html; charset=utf-8'; SH = '--shot' in sys.argv; PART = [a for a in sys.argv[1:] if a[0] != '-']; part = lambda n: not PART or n in PART
DENY = '<title>Access Denied</title><h1>Access Denied</h1>You don\'t have permission to access "http://shop.example/" on this server.<p>Reference #18.1c2d3e4f.1700000000.1a2b3c'
seen = {'akam': 0, 'ad': 0, 'n': 0}; mode = {'v': 'check'}
def shop(h):
    seen['n'] += 1; v = mode['v']; ok_ = v == 'open' or v == 'check' and seen['akam'] > 0 or v == 'gpc' and not h.headers.get('Sec-GPC') or v == 'second' and seen['n'] > 1
    if v == 'wait': return 403, {'Content-Type': H}, '<title>Just a moment...</title><form id=challenge-form></form>확인하고 있습니다'
    return (200, {'Content-Type': H}, '<title>가게</title>물건<script src=/akam/13/abc></script><script src=/api/guard.js></script><img src=/ad/banner.png>') if ok_ else (403, {'Content-Type': H}, DENY + '<script src=/akam/13/abc></script>')
def hit(k, t, b): return lambda h: (seen.__setitem__(k, seen[k] + 1), (200, {'Content-Type': t}, b))[1]
s = Site({'/': shop, '/akam/13/abc': hit('akam', 'text/javascript', 'window.A=1'), '/api/guard.js': (('text/javascript'), 'window.G=1'), '/ad/banner.png': hit('ad', 'image/png', 'x'), '/plain': (H, '<title>보통</title><a href=/two>two</a>'), '/two': (H, '<title>둘</title>2'), '/slow': lambda h: (time.sleep(4), (200, {'Content-Type': H}, '<title>느림</title>x'))[1]})
U = lambda host='shop': 'http://%s.example:%d/' % (host, s.port); O = {'https': 'off'}; bars = lambda: b.cur()['bars']
def go(u, t=None): b.cmd('go', url=u); time.sleep(.3); return b.until(lambda: not b.cur()['load'] and (not t or b.cur()['t'] == t), 12)
if part('plain'):
    b = Browser('calm_plain', opts={**O, 'filters.mine': '/akam/13/*\n/ad/banner'}); mode['v'] = 'open'; go(U(), '가게'); h = [x for x in s.log if x[1] == '/'][-1][2]; k = [x for x in h]; ok('Sec-GPC' not in h and k.index('User-Agent') > k.index('Upgrade-Insecure-Requests') and k.index('Accept') > k.index('User-Agent'), '머리글이 엔진의 차례 그대로', k)
    r = b.ev("[HTMLCanvasElement.prototype.toDataURL.toString(),Object.getOwnPropertyDescriptor(Navigator.prototype,'hardwareConcurrency').get.toString(),typeof navigator.getBattery,'globalPrivacyControl' in navigator,(()=>{const g=document.createElement('canvas').getContext('webgl');return g?[g.getParameter(37446),g.getError()]:0})()]", g=True); ok('toDataURL()' in r[0] and 'get hardwareConcurrency()' in r[1] and r[2] == 'function' or r[2] == 'undefined' and not r[3], '페이지에서 보이는 기능도 그대로', r); ok(not r[3], '표시를 더하지 않음', r)
    ok(b.ev('window.A', g=True) == 1 and seen['akam'], '사이트 자신의 확인 도구는 막지 않음'); ok(not seen['ad'], '광고는 그대로 막음', seen); b.quit()
if part('fp'):
    b = Browser('calm_fp', opts={**O, 'fp': 'std', 'gpc': True}); mode['v'] = 'open'; go(U(), '가게'); h = [x for x in s.log if x[1] == '/'][-1][2]; ok(h.get('Sec-GPC') == '1', '켜면 표시를 붙임'); r = b.ev("navigator.userAgentData?navigator.userAgentData.getHighEntropyValues(['platformVersion']).then(x=>x.platformVersion):''", g=True); ok(r != '15.0.0', '엔진의 머리글과 어긋나는 값을 말하지 않음', r)
    # 이 사이트는 표시가 붙으면 거부함 → 한 번만 다시, 배운 것을 기억
    mode['v'] = 'gpc'; seen['n'] = 0; b.cmd('go', url=U('mall')); ok(b.until(lambda: b.cur()['t'] == '가게' and '보호 기능 일부' in str(bars()), 14), '거부당하면 쉬게 하고 다시 엶', (b.cur()['t'], bars())); ok(seen['n'] == 2, '다시 여는 것은 한 번', seen['n']); SH and b.shot('calm_bar.png'); b.quit(); b = Browser('calm_fp', fresh=False); seen['n'] = 0; go(U('mall'), '가게'); ok(seen['n'] == 1 and not bars(), '다음부터는 처음부터 열림', (seen['n'], bars())); b.quit()
if part('refuse'):
    for st in ('normal', 'connet'):
        b = Browser('calm_ref_' + st, opts={**O, 'style': st}); mode['v'] = 'never'; seen['n'] = 0; b.cmd('go', url=U()); ok(b.until(lambda: '접속을 거부했습니다' in str(bars()), 14), st + ': 거부한다고 알림', bars()); time.sleep(1.5); ok(seen['n'] == 2, st + ': 되풀이하지 않음', seen['n']); SH and b.shot('calm_refused_%s.png' % st); go(U()); time.sleep(1); ok(seen['n'] == 3, st + ': 또 열어도 한 번뿐', seen['n'])
        b.cmd('t.leave', yes=True); b.cmd('t.bar', id='refused', i=1); ok(b.until(lambda: seen['n'] == 4, 8), st + ': 쿠키 지우고 다시', seen['n']); b.until(lambda: bars(), 8); b.cmd('t.bar', id='refused', i=2); b.cmd('t.bar', id='refused', i=0); ok(b.until(lambda: seen['n'] == 5, 8), st + ': 보호 기능 없이 다시', seen['n']); b.quit()
    b = Browser('calm_wait', opts=O); mode['v'] = 'wait'; seen['n'] = 0; go(U()); time.sleep(2); ok(seen['n'] == 1 and not bars(), '확인 중인 화면은 건드리지 않음', (seen['n'], bars())); mode['v'] = 'second'; seen['n'] = 0; b.cmd('open', urls=[U('priv')], private=True); ok(b.until(lambda: b.cur()['t'] == '가게', 12), '비공개 탭에서도 한 번 다시'); time.sleep(.5); f = b.dir + '/profiles/main/sites.json'; b.quit(); ok('priv.example' not in (open(f, encoding='utf-8').read() if os.path.exists(f) else ''), '비공개 탭에서 배운 것은 남기지 않음')
if part('post'):
    b = Browser('calm_post', opts=O); mode['v'] = 'never'; b.go(U() + 'plain'); seen['n'] = 0; b.ev("(()=>{const f=document.createElement('form');f.method='post';f.action='/';document.body.append(f);f.submit()})()"); ok(b.until(lambda: '접속을 거부했습니다' in str(bars()), 12), '보낸 양식이 거부당하면 알리기만'); time.sleep(1.5); ok(seen['n'] == 1, '양식을 저절로 또 보내지 않음', seen['n']); b.quit()
if part('btn'):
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
if __name__ == '__main__': print('exit', OK); sys.exit(OK[1])
