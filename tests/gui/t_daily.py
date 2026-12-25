"""날마다 쓰는 자리: 탭 줄(+ · × · 좁은 탭), 도구 막대 자리, 전체 화면에서 탭 바꾸기, 새 탭에서 바로 치기, 마우스 이전 단추, 메뉴가 여는 화면, 다시 받기"""
from win import *
H = 'text/html; charset=utf-8'; pg = lambda t, b='': (H, '<!doctype html><title>%s</title><h1>%s</h1>%s' % (t, t, b)); HIT = {'n': 0}
P = {'/p%d' % i: pg('P%d' % i, '<a id=n href=/p%d>next</a>' % (i + 1)) for i in range(40)}; P['/v'] = pg('V', '<div id=x onclick="this.requestFullscreen()" style="background:#8cf;height:300px">full</div>'); P['/t'] = pg('T', '<textarea id=t>long text</textarea>')
s = Site(P); part = sys.argv[1] if len(sys.argv) > 1 else 'all'; N = lambda: len(b.st()['tabs']); T = lambda: b.cur()['t']; R = lambda: b.cmd('t.rects'); KEY = lambda k_: (b.cmd('t.key', k=k_), time.sleep(.5))[0]
def strip(ev, x, y): b.cmd('t.mouse', c='strip', ev=ev, x=x, y=y); time.sleep(.3)
if part in ('all', 'tabs'):
    b = Browser('daily'); b.cmd('t.size', w=1280, h=800); b.go(s.a + '/p0'); K = lambda i: b.cmd('t.picks', id=b.st()['tabs'][i]['id'])['r']
    for i in range(1, 30): b.cmd('open', urls=[s.a + '/p%d' % i], background=True)
    time.sleep(1.5); b.cmd('select', tab=b.st()['tabs'][3]['id']); time.sleep(.3); b.cmd('select', tab=b.st()['tabs'][0]['id']); time.sleep(.4); b.shot('daily_many.png'); h = mains(b)[0]; W_ = R()['win'][2]
    n = N(); strip('move down up', 1099, 20); ok(N() == n + 1 and b.cur()['u'] == 'now://start', '탭이 많아도 + 는 새 탭', (n, N(), T())); KEY('Escape'); KEY('Ctrl+W'); b.cmd('select', tab=b.st()['tabs'][3]['id']); b.cmd('select', tab=b.st()['tabs'][0]['id']); time.sleep(.4)
    r = K(5); x = int(r[0] + r[2] - 16); y = int(r[1] + r[3] // 2); n = N(); c = T(); b.cmd('t.mouse', c='strip', ev='move down up down up', x=x, y=y); time.sleep(.5); ok(N() == n - 2 and T() == c, '마우스를 그대로 두고 × 를 두 번: 둘만 닫히고 지금 탭은 그대로', (n, N(), c, T()))
    b.cmd('t.mouse', c='strip', ev='move', x=600, y=300); r = K(9); n = N(); b.cmd('t.mouse', c='strip', ev='down up', x=int(r[0] + r[2] - 16), y=y); time.sleep(.5); ok(N() == n or N() == n - 1 and T() == c, '좁은 탭의 오른쪽 끝을 바로 누르기: 고르면서 닫지 않음', (n, N(), T()))
    for tp, bp in (('left', 'bottom'), ('right', 'bottom'), ('left', 'top')):
        b.cmd('t.set', k='tabs.pos', v=tp); b.cmd('t.set', k='toolbar.pos', v=bp); time.sleep(.4); bar = [z for z in kids(h) if u.IsWindowVisible(z) and rect(z)[2] > 1200 and rect(z)[3] < 60][0]; q = rect(bar); SX = lambda px, py: ((py & 0xFFFF) << 16) | (px & 0xFFFF); r1 = C.c_size_t(); u.SendMessageTimeoutW(bar, 0x84, 0, SX(q[0] + q[2] - 20, q[1] + 15), 2, 2000, C.byref(r1)); r2 = C.c_size_t(); u.SendMessageTimeoutW(bar, 0x84, 0, SX(q[0] + q[2] - 160, q[1] + 2), 2, 2000, C.byref(r2)); b.cmd('t.key', k='Ctrl+L'); b.cmd('t.type', s='p1'); time.sleep(.5); sg = b.cmd('t.type', s='p1')
        L_ = [rect(z) for z in kids(h) if u.IsWindowVisible(z) and 'sug' in text(z).lower()]; ok(r1.value & 0xFFFFFFFF == 0xFFFFFFFF, '옆 탭(%s) · 막대 %s: 창 단추와 끄는 자리' % (tp, bp), (r1.value, r2.value)); ok(sg['r'], '주소 추천이 뜸'); b.shot('daily_%s_%s.png' % (tp, bp)); KEY('Escape'); KEY('Escape')
    b.cmd('t.set', k='tabs.pos', v='top'); b.cmd('t.set', k='toolbar.pos', v='bottom'); time.sleep(.4); b.cmd('t.type', s='p1'); time.sleep(.4); b.shot('daily_top_bottom.png'); KEY('Escape'); b.cmd('t.set', k='toolbar.pos', v='top'); b.quit()
if part in ('all', 'full'):
    b = Browser('daily2'); b.cmd('t.size', w=1280, h=800); b.go(s.a + '/p0'); b.cmd('open', urls=[s.a + '/v']); b.until(lambda: T() == 'V' and not b.cur()['load']); time.sleep(.5); F = lambda: b.cmd('t.leave')['full']; w0 = R()['win']
    def fs(): b.cmd('t.pmouse', ev='move down up', x=300, y=200); return b.until(F, 6)
    ok(fs(), '영상 전체 화면'); KEY('Ctrl+Shift+Tab'); ok(T() == 'P0' and not F() and R()['win'] == w0, 'Ctrl+Tab 으로 옮기면 보통 화면', (T(), R())); KEY('Ctrl+Tab'); ok(not F() and not b.ev('!!document.fullscreenElement'), '돌아와도 어긋나지 않음')
    ok(fs(), '다시 전체 화면'); KEY('Escape'); ok(b.until(lambda: not F() and not b.ev('!!document.fullscreenElement'), 4), 'Esc 는 언제나 나감'); fs(); KEY('Ctrl+W'); time.sleep(.5); ok(T() == 'P0' and not F() and R()['win'] == w0, 'Ctrl+W 로 닫아도 보통 화면', T()); b.cmd('open', urls=[s.a + '/p7']); time.sleep(.6); SC = lambda: (lambda z: z[0] == 0 and z[1] == 0 and z != w0)(R()['win']); KEY('F11'); ok(SC(), 'F11'); KEY('Ctrl+Shift+Tab'); ok(SC(), '사용자가 켠 전체 화면은 탭을 바꿔도 그대로'); KEY('F11'); ok(R()['win'] == w0, 'F11 로 끔')
    # 마우스 이전 · 다음
    b.go(s.a + '/p1'); b.go(s.a + '/p2')
    def xb(n):
        z = [k_ for k_ in kids(mains(b)[0]) if u.IsWindowVisible(k_) and rect(k_)[2] > 1200 and rect(k_)[3] > 600][-1]; post(z, 0x20B, (n << 16) | (0x20 if n == 1 else 0x40), 400, 300); time.sleep(.05); post(z, 0x20C, n << 16, 400, 300); time.sleep(1.1); return T()
    ok(xb(1) == 'P1', '이전 단추', T()); ok(xb(2) == 'P2', '다음 단추', T()); b.cmd('go', url='now://settings'); time.sleep(1); ok(xb(1) == 'P2', '설정에서 앞 페이지로', T()); b.cmd('act', id='newtab'); KEY('Escape'); b.go(s.a + '/p5'); xb(1); ok(b.cur()['u'] == 'now://start', '첫 페이지에서 새 탭 화면으로', b.cur()['u'])
    # 메뉴가 여는 화면
    for u_, want in (('look#toolbar', '모양'), ('dev#1', '개발'), ('bookmarks#1', '북마크')): b.go('now://' + u_); time.sleep(.8); x = b.ev("document.querySelector('#menu a.on')?.dataset.p"); ok(x == u_.split('#')[0], 'now://' + u_ + ' 는 그 화면', x); b.shot('daily_%s.png' % u_.split('#')[0])
    b.quit()
if part in ('all', 'type'):
    for st in ('normal', 'connet'):
        b = Browser('daily_' + st, opts={'style': st}); b.cmd('t.size', w=1280, h=800); tx = lambda: (lambda r: (r['edit'], r['text']))(b.cmd('t.sug'))
        b.cmd('act', id='newtab'); time.sleep(.3); b.cmd('t.mouse', c='stage', ev='move down up', x=40, y=600); time.sleep(.3); b.cmd('t.chars', s='y'); time.sleep(.3); b.cmd('t.chars', s='outube'); time.sleep(.6); r = tx(); ok(r[0] and r[1].startswith('youtube'), st + ': 새 탭의 빈 곳을 누르고 치기', r)
        KEY('Escape'); KEY('Escape'); b.cmd('t.sug' if st == 'normal' else 't.entry', k='Escape'); b.cmd('act', id='newtab'); time.sleep(.3); b.cmd('t.sug' if st == 'normal' else 't.entry', k='Escape'); b.cmd('t.sug' if st == 'normal' else 't.entry', k='Escape'); time.sleep(.3); b.cmd('t.chars', s='y'); time.sleep(.3); b.cmd('t.chars', s='outube'); time.sleep(.4); r = tx(); ok(r[0] and r[1].startswith('youtube'), st + ': Esc 뒤에 치기 (첫 글자도)', r); b.quit()
if part in ('all', 'dl'):
    B = b'x' * 400000
    def flaky(h):
        HIT['n'] += 1; HIT['c'] = h.headers.get('Cookie')
        if HIT['n'] == 1:
            h.send_response(200); [h.send_header(*z) for z in (('Content-Type', 'application/octet-stream'), ('Content-Disposition', 'attachment; filename="once.bin"'), ('Content-Length', '900000'))]; h.end_headers(); h.wfile.write(B); h.wfile.flush(); time.sleep(.5); h.connection.shutdown(2); h.close_connection = True; raise OSError
        if HIT['n'] < 4 or HIT.get('bad'): return 403, {'Content-Type': H}, '<title>LINK EXPIRED</title>expired'
        return 200, {'Content-Type': 'application/octet-stream', 'Content-Disposition': 'attachment; filename="once.bin"'}, B
    P['/t'] = lambda h: (200, {'Content-Type': H, 'Set-Cookie': 'k=v1; Path=/'}, P0); P0 = pg('T', '<textarea id=t></textarea><a id=f href=/flaky>f</a>')[1]; P['/flaky'] = flaky
    b = Browser('daily_dl'); b.go(s.a + '/t'); b.ev("t.value='쓰던 글'"); b.ev('f.click()', g=True); L = lambda: b.cmd('t.dl')['l']; b.until(lambda: any(d['st'] == 'fail' for d in L()), 25); time.sleep(1); d = [z for z in L() if z['st'] == 'fail'][0]; b.cmd('open', urls=[s.a + '/p1']); time.sleep(1); HIT['n'] = 2; n0 = len(L())
    b.cmd('t.dlact', id=d['id'], a='retry'); ok(b.until(lambda: next(z for z in L() if z['id'] == d['id'])['st'] == 'fail', 12), '링크가 끝났으면 까닭을 알려 줌', [z['line'] for z in L()][:2]); ok([t['t'] for t in b.st()['tabs']] == ['T', 'P1'] and len(L()) == n0, '탭은 그대로 · 줄도 그대로', [t['t'] for t in b.st()['tabs']])
    b.cmd('select', tab=b.st()['tabs'][0]['id']); time.sleep(.5); ok(b.ev('t.value') == '쓰던 글', '쓰던 글도 그대로', b.ev('t.value')); HIT['n'] = 9; b.cmd('t.dlact', id=d['id'], a='retry'); ok(b.until(lambda: next(z for z in L() if z['id'] == d['id'])['st'] == 'done', 12), '다시 받아짐', [z['line'] for z in L()][:2]); ok(HIT['c'] == 'k=v1', '같은 쿠키로', HIT['c'])
    b.cmd('act', id='newtab'); KEY('Escape'); [b.cmd('close', tab=t['id']) for t in b.st()['tabs'] if not t['cur']]; time.sleep(1); os.remove(d['path']) if os.path.exists(d['path']) else None; n = N(); b.cmd('t.dlact', id=d['id'], a='retry'); time.sleep(.5); ok(b.until(lambda: os.path.exists(d['path']) and next(z for z in L() if z['id'] == d['id'])['st'] == 'done', 12) and N() == n, '열어 둔 웹 페이지가 없어도 받아지고 탭이 생기지 않음', (N(), [z['line'] for z in L()][:2])); b.quit()
print('exit', OK); sys.exit(OK[1])
