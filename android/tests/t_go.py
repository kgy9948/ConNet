"""휴대폰: 연 주소는 탭이 어떤 처지에 있든 도착함. 막대의 새로 고침 · 홈. t_go.py [처지 …|ui|btn|long]"""
import os, sys, random, http.server, threading
from drv import *
ARG = [a for a in sys.argv[1:] if a[0] != '-']; HT = 'text/html; charset=utf-8'; VP = '<meta name=viewport content="width=device-width">'; LOG = []
G = '<script>window.go=()=>setTimeout(()=>{for(;;);},50)</script>'
PG = {'/plain': '<title>보통</title>x', '/two': '<title>둘</title>x', '/hang': '<title>멈춤</title>' + G, '/hangbu': '<title>멈춤 물음</title>' + G + '<script>onbeforeunload=e=>{e.preventDefault();return "x"}</script>', '/alert': '<title>알림</title><script>setTimeout(()=>alert("a"),500)</script>', '/jump': '<title>돌기</title><script>setInterval(()=>{location.href="/jump?utm_source=a&n="+Math.random()},150)</script>', '/jump2': '<title>돌기2</title><script>setInterval(()=>{location.href="/never?utm_source=a&n="+Math.random()},200)</script>', '/big': '<title>무거움</title><script>setInterval(()=>{const t=Date.now();while(Date.now()-t<400);},420)</script>'}
class Q(http.server.BaseHTTPRequestHandler):
    def do_GET(h):
        p = h.path.split('?')[0]; LOG.append(p)
        if p in ('/never', '/slow'): time.sleep(25 if p == '/never' else 5)
        b = (VP + PG.get(p, '<title>%s</title>도착' % p[1:])).encode(); h.send_response(200); h.send_header('Content-Type', HT); h.send_header('Content-Length', str(len(b))); h.send_header('Cache-Control', 'no-store'); h.end_headers()
        try: h.wfile.write(b)
        except OSError: pass
    def log_message(*a): pass
class T_(http.server.ThreadingHTTPServer): daemon_threads = True; handle_error = lambda *a: None
srv = T_(('127.0.0.1', 0), Q); threading.Thread(target=srv.serve_forever, daemon=True).start(); A = 'http://10.0.2.2:%d' % srv.server_address[1]; N = [0]
cur = lambda: (lambda s: s['tabs'][s['cur']])(st()); hits = lambda p: LOG.count(p)
def go(u, t): door('load', A + u); wait(lambda: cur()['t'] == t, 15, 'load ' + u); time.sleep(.7)
def raw(u): door('load', A + u)
S = {}
def state(f): S[f.__name__] = f; return f
@state
def plain(): go('/plain', '보통')
@state
def hung(): go('/hang', '멈춤'); js('go()'); time.sleep(.6)
@state
def hungask(): go('/hangbu', '멈춤 물음'); js('go()'); time.sleep(.6)
@state
def alerting(): go('/alert', '알림'); time.sleep(1)
@state
def looping(): raw('/jump'); time.sleep(1.5)
@state
def looping2(): raw('/jump2'); time.sleep(1.5)
@state
def loading(): raw('/slow'); time.sleep(.8)
@state
def stopped(): go('/plain', '보통'); raw('/never'); time.sleep(.6); door('act', 'reload')
@state
def refused(): door('load', 'http://10.0.2.2:9/'); time.sleep(2)
@state
def heavy(): go('/big', '무거움')
@state
def away(): go('/plain', '보통'); sh('input keyevent 3'); time.sleep(2); sh('am start -n %s' % ACT if 'ACT' in globals() else 'monkey -p com.namulabs.connet.test 1'); time.sleep(1.2)
@state
def backed(): go('/plain', '보통'); go('/two', '둘'); door('act', 'back')
@state
def twice(): go('/plain', '보통'); raw('/never'); time.sleep(.1)
@state
def fresh_(): door('act', 'newtab'); time.sleep(.5)
def arrive(sec=12): N[0] += 1; t = 'to%d' % N[0]; t0 = time.time(); raw('/' + t); g = wait(lambda: cur()['t'] == t, sec); return bool(g), round(time.time() - t0, 1), door('rescue')
fresh(https='off'); wait(lambda: door('booting') == 'false', 20); time.sleep(.6)
for n in [x for x in ARG if x in S] or ([] if ARG else S):
    try: S[n]()
    except Exception as e: print('   준비', n, type(e).__name__, str(e)[:90])
    g, t, r = arrive(); ok(g, n, (t, r, cur()['t'], cur()['u'][-16:]) if not g else ''); print('   ', n, t, r)
    if not g: print('   받은 것:', LOG[-8:], '| 화면:', js('document.title+location.href'))
    if n == 'hung': door('act', 'back'); ok(wait(lambda: cur()['t'] in ('멈춤', '멈춤 물음'), 12), '엔진을 새로 만들어도 뒤로 가기가 됨', cur()['t'])
if not ARG or 'ui' in ARG:
    go('/jump', '돌기') if 0 else raw('/jump'); time.sleep(1.5); door('input', '') if 0 else None; tapped = sh('input tap 337 2258'); time.sleep(1); sh('input text %s' % (A + '/typed1')); time.sleep(.6); sh('input keyevent 66'); ok(wait(lambda: cur()['t'] == 'typed1', 12), '진짜 자판으로 치고 Enter: 스스로 옮겨 다니는 페이지에서', (tapped, cur()['t']))
if not ARG or 'btn' in ARG:
    for style in ('connet', 'normal'):
        fresh(https='off', style=style); wait(lambda: door('booting') == 'false', 20); time.sleep(.6); go('/one', 'one'); shot('btn_' + style); k_ = hits('/one'); ok(hit('새로 고침') and wait(lambda: hits('/one') == k_ + 1, 10), style + ': 새로 고침'); time.sleep(.5); raw('/slow'); time.sleep(1); ok(hit('멈춤', 3) and wait(lambda: cur()['p'] == 100, 3), style + ': 여는 중에는 멈춤'); ok(hit('홈') and wait(lambda: cur()['u'] == '', 6), style + ': 홈은 새 탭 화면', cur()['u']); door('set', 'home.url=' + A + '/two'); go('/one', 'one'); hit('홈'); ok(wait(lambda: cur()['t'] == '둘', 10), style + ': 정한 홈 주소'); sh('wm size 720x1280; wm density 360'); time.sleep(2); shot('btn_small_' + style); ok(ui('메뉴') is not None, style + ': 좁은 화면에도 메뉴가 남음'); sh('wm size reset; wm density reset'); time.sleep(2)
    door('run', 'bar.btns'); time.sleep(.8); hit('○  뒤로'); time.sleep(.6); ok('back' in door('opt', 'bar.btns'), '고를 수 있음', door('opt', 'bar.btns'))
if 'long' in ARG:
    random.seed(5); miss = []; T = []; [door('open', A + '/plain?%d' % i) for i in range(8)]
    for i in range(100):
        n = random.choice([x for x in S if x != 'fresh_'])
        try: S[n]()
        except Exception: pass
        g, t, r = arrive(15); T.append(t); g or miss.append((i, n, cur()['t'])); g or print('MISS', i, n, r, flush=True)
    ok(not miss, '섞어서 100번', miss[:5]); print('   가운데 %.1f, 가장 긴 %.1f' % (sorted(T)[50], max(T)))
end()
