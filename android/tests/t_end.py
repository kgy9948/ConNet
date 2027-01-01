"""휴대폰: 페이지나 앱이 갑자기 끝날 때. 앱이 살아 있고 보던 자리로 돌아오는가, 되풀이하지 않는가, 까닭이 남는가. t_end.py [page|app|load]"""
import sys, http.server, threading
from drv import *
W_ = sys.argv[1:] or ['load', 'page', 'app']; HT = 'text/html; charset=utf-8'
class Q(http.server.BaseHTTPRequestHandler):
    def do_GET(h):
        p, _, a = h.path.partition('?'); time.sleep(6 if p == '/lost' else 0); b = ('<title>%s</title><meta name=viewport content="width=device-width"><p style="font-size:30px">words to select here and more words</p><a id=go href="/to?utm_source=x" style="font-size:40px">go</a><input type=file id=f><div style="height:6000px">tall</div>' % p[1:]).encode()
        h.send_response(200); h.send_header('Content-Type', HT); h.send_header('Content-Length', str(len(b))); h.end_headers(); h.wfile.write(b)
    def log_message(*a): pass
s_ = http.server.ThreadingHTTPServer(('127.0.0.1', 0), Q); threading.Thread(target=s_.serve_forever, daemon=True).start(); B = 'http://10.0.2.2:%d/' % s_.server_address[1]
pid = lambda: sh('pidof ' + PK) or sh('sleep 1; pidof ' + PK); cur = lambda: (lambda s: s['tabs'][s['cur']])(st()); err = lambda: (cur().get('e') or '').split(' ')[0]
def front(): start(); wait(lambda: door('booting') == 'false', 30); time.sleep(1.5)
def go(n): door('open', B + n); loaded('/' + n); time.sleep(.6)
sh('svc power stayon true; input keyevent 224'); fresh(); front()
if 'load' in W_:      # 엔진이 이동을 묻는 자리 안에서 새로 가지 않는가 (direct = 예전처럼: 시험이 잘못을 알아보는지)
    for d_ in ('on', 'off'):
        door('direct', d_); door('calm!', 'example.com') if d_ == 'on' else 0; go('base'); door('trace', 'on'); js('(document.querySelector("#go").href="https://example.com/?utm_source=x",1)'); tapjs('document.querySelector("#go")'); wait(lambda: 'example.com' in cur()['u'] and cur()['p'] == 100, 20); t = door('trace'); ok(('nested load' in t) == (d_ == 'on') and 'example.com' in cur()['u'] and 'utm_' not in cur()['u'], '고친 주소는 엔진에게 대답한 뒤에 감' if d_ == 'off' else '(예전 방식이면 시험이 알아봄)', t[-300:])
if 'page' in W_:
    def case(n, prep=lambda: 0, asks='[]'):
        go(n); js('scrollTo(0,1500)'); time.sleep(.5); y0 = js('Math.round(scrollY)'); p0 = pid(); prep(); time.sleep(.6); door('kill'); back = wait(lambda: cur()['web'] and cur()['p'] == 100 and js('document.title') == n, 15, n); time.sleep(1); s = st(); y = js('Math.round(scrollY)') or 0; y0 = y0 or 0
        ok(back and pid() == p0 and s['asks'] == asks and not s['pick'] and abs(y - y0) < 400, '페이지가 죽어도 보던 자리로: ' + n, (pid() == p0, s['asks'], s['pick'], y0, y))
    case('one'); case('many', lambda: ([door('open', B + 'm%d' % i) or time.sleep(.8) for i in range(4)], door('sel', str([t['t'] for t in st()['tabs']].index('many'))), time.sleep(1))); case('select', lambda: sh('input swipe 200 900 200 900 900'))
    case('full', lambda: (js('(document.body.onclick=()=>document.body.requestFullscreen(),1)'), tap(500, 1500), time.sleep(1))); ok('"full":false' in door('media').replace(' ', ''), '전체 화면이 남지 않음', door('media')[:200])
    go('again'); p0 = pid(); door('kill'); wait(lambda: cur()['web'] and cur()['p'] == 100, 15); time.sleep(17); door('kill'); ok(wait(lambda: err() == 'crash', 10), '같은 페이지가 또 죽으면 (17초 뒤라도) 멈추고 고르게 함', cur()); shot('end_page'); time.sleep(3); ok(not cur()['web'] and pid() == p0, '저절로 되풀이하지 않음'); hit('다시 시도'); ok(wait(lambda: cur()['web'] and not err(), 10), '다시 시도')
    door('act', 'home'); key(3); time.sleep(1); front()
if 'app' in W_:
    for k_, why_ in (('segv', '엔진'), ('throw', '앱 안의 오류')):
        front(); go('first'); time.sleep(2); door('load', B + 'lost?q'); time.sleep(.3); p0 = pid(); door(k_); wait(lambda: pid() != p0, 12, 'end'); time.sleep(1); front(); ok(wait(lambda: 'Pick' in st()['asks'], 12), k_ + ': 다음에 켤 때 까닭을 물음', st()['asks']); shot('end_' + k_); ok(ui('열려던 페이지 열기: 10.0.2.2'), k_ + ': 열려던 주소를 잃지 않고 물어봄'); e = door('ends').split('\n\n')[0]
        ok(('native' if k_ == 'segv' else 'java') in e.splitlines()[0] and 'background' not in e.splitlines()[0] and 'steps:' in e and ('SIGSEGV' in e or 'IllegalState' in e), k_ + ': 까닭 · 하던 일 · 머리', e[:400]); ok('10.0.2.2' not in e and 'secret' not in e and 'lost' not in e, k_ + ': 기록에 주소 없음', e[:600]); key(4); time.sleep(.6); sh('am force-stop ' + PK); front(); time.sleep(3); ok(st()['asks'] == '[]', k_ + ': 한 번만 물음', st()['asks'])
    door('set', 'engine.plain=true'); time.sleep(1.5); sh('am force-stop ' + PK); front(); go('plain'); ok(door('bfc').startswith('false') and js('document.title') == 'plain', '엔진 부담 줄이기: 다시 켜도 남고 페이지가 열림', door('bfc')); door('set', 'engine.plain=false')
end()
