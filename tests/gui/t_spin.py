"""탭의 여는 중 표시: 마우스가 탭 위에 없어도 계속 움직이고(표시 자리만 다시 그림), 페이지를 쓸 수 있는데 끝나지 않는 연결이 있으면 끝남"""
from drv import *
H = 'text/html; charset=utf-8'; GO = threading.Event()
def slow(kind, body=b'', sec=170):
    def f(h): GO.wait(sec); return 200, {'Content-Type': kind}, body
    return f
def sse(h):
    h.send_response(200); h.send_header('Content-Type', 'text/event-stream'); h.send_header('Connection', 'close'); h.end_headers()
    for i in range(80):
        try: h.wfile.write(b'data: x\n\n'); h.wfile.flush()
        except OSError: break
        if GO.wait(.5): break
    raise OSError
B = '<!doctype html><title>%s</title><body><h1>%s</h1>%s'
P = {'/plain': (H, B % ('plain', 'x', '')), '/wait': slow(H, B % ('wait', 'x', '')), '/hang': slow('image/png'), '/sse': sse,
     '/poll': (H, B % ('poll', 'x', '<script>const f=()=>fetch("/hang?"+Math.random()).then(f,()=>0);f()</script>')), '/es': (H, B % ('es', 'x', '<script>new EventSource("/sse").onmessage=()=>window.n=(window.n||0)+1</script>')),
     '/img': (H, B % ('img', 'x', '<img src="/hang">')), '/frame': (H, B % ('frame', 'x', '<iframe src="/wait"></iframe>'))}
s = Site(P); b = Browser('spin'); b.cmd('t.size', w=1300, h=800); L = lambda: b.cur()['load']
def spin(sec=1.6): b.cmd('t.spin', zero=True); time.sleep(sec); return b.cmd('t.spin')
b.go(s.a + '/plain'); time.sleep(.8); r = spin(); ok(r['lines'] == 0 and not r['on'], '다 열린 탭: 움직이지 않음', r)
b.cmd('go', url=s.a + '/wait'); time.sleep(1); r = spin(); ok(r['lines'] >= 8 and L(), '여는 중: 마우스 없이도 표시만 계속 다시 그림', r); ok(r['wide'] <= 2, '줄 전체를 다시 그리지 않음', r)
b.cmd('open', urls=[s.a + '/plain']); time.sleep(1.2); r = spin(); ok(r['lines'] >= 8, '뒤에 있는 탭에서도', r)
for pos in ('left', 'right'): b.cmd('t.set', k='tabs.pos', v=pos); time.sleep(.6); r = spin(); ok(r['lines'] >= 8 and r['wide'] <= 2, '세로 탭 ' + pos, r)
b.cmd('t.set', k='tabs.pos', v='top')
for i in range(14): b.cmd('open', urls=[s.a + '/plain?%d' % i])
time.sleep(1.5); r = spin(); ok(r['on'], '탭이 많아도', r); GO.set(); b.until(lambda: not any(x['load'] for x in b.st()['tabs']), 15); time.sleep(.3); r = spin(.8); ok(not r['on'] and r['lines'] == 0, '다 열리면 멈춤', r); GO.clear()
for u, sec, what in (('/poll', 3, '긴 대기(fetch)'), ('/es', 3, '이어지는 연결(EventSource)'), ('/img', 14, '끝나지 않는 그림'), ('/frame', 14, '끝나지 않는 틀')):
    t0 = time.time(); b.cmd('go', url=s.a + u); time.sleep(.5); ok(b.until(lambda: not L() and b.cur()['u'].endswith(u), sec), what + ': 표시가 끝남', '%.1f초' % (time.time() - t0)); ok((b.ev('document.body.innerText') or '').strip() == 'x' and not b.cur()['notice'], what + ': 페이지는 그대로', b.cur()['notice'])
b.cmd('go', url=s.a + '/wait'); time.sleep(11); ok(L(), '아직 아무것도 안 온 페이지는 계속 여는 중')
GO.set(); print('exit', b.quit(), OK); sys.exit(OK[1])
