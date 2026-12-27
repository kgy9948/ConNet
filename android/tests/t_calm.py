"""휴대폰: 까다로운 사이트(엔진 그대로 · 확인 도구를 막지 않음 · 거부당하면 한 번만 다시), 막대의 새로 고침 · 홈, 당겨서 새로 고침. t_calm.py [plain refuse btn pull]"""
import os, sys, http.server, threading
from drv import *
PART = [a for a in sys.argv[1:] if a[0] != '-']; part = lambda n: not PART or n in PART; HT = 'text/html; charset=utf-8'; VP = '<meta name=viewport content="width=device-width">'
DENY = '<title>Access Denied</title>' + VP + '<h1>Access Denied</h1>You don\'t have permission to access "http://shop/" on this server.<p>Reference #18.1c2d3e4f.1700000000.1a2b3c'; mode = {'v': 'open', 'n': 0}; LOG = []
class S(http.server.BaseHTTPRequestHandler):
    def do_GET(h):
        LOG.append((h.path, [k for k in h.headers.keys()], dict(h.headers))); p = h.path; c, t, b = 200, HT, ''
        if p == '/':
            mode['n'] += 1; good = mode['v'] == 'open' or mode['v'] == 'second' and mode['n'] > 1
            if mode['v'] == 'wait': c, b = 403, '<title>Just a moment...</title><form id=challenge-form></form>확인하고 있습니다'
            else: c, b = (200, '<title>가게</title>' + VP + '물건<script src=/akam/13/abc></script><img src=/ad/banner.png>') if good else (403, DENY)
        elif p == '/akam/13/abc': t, b = 'text/javascript', 'window.A=1'
        elif p == '/box': b = '<title>안쪽</title>' + VP + '<style>body{margin:0}#s{height:90vh;overflow:auto}</style><div id=s>' + '<p>줄</p>' * 200 + '</div>'
        elif p.startswith('/long'): b = '<title>긴</title>' + VP + '<p>줄</p>' * 200
        elif p == '/slow': time.sleep(5); b = '<title>느림</title>x'
        else: b = '<title>%s</title>%sx' % (p[1:], VP)
        b = b.encode(); h.send_response(c); h.send_header('Content-Type', t); h.send_header('Content-Length', str(len(b))); h.send_header('Cache-Control', 'no-store'); h.end_headers()
        try: h.wfile.write(b)
        except OSError: pass
    def log_message(*a): pass
srv = http.server.ThreadingHTTPServer(('127.0.0.1', 0), S); threading.Thread(target=srv.serve_forever, daemon=True).start(); P_ = srv.server_address[1]; A = 'http://10.0.2.2:%d' % P_; SHOP = 'http://shop.10.0.2.2.nip.io:%d' % P_; MALL = 'http://mall.10.0.2.2.sslip.io:%d' % P_
cur = lambda: (lambda s: s['tabs'][s['cur']])(st()); hits = lambda p: len([1 for x in LOG if x[0] == p]); said = lambda: door('calm')
_f = fresh
def fresh2(**o): _f(https='off', **o); wait(lambda: door('booting') == 'false', 20); time.sleep(.6)
def go(u, t=None): door('load', u); wait(lambda: cur()['p'] == 100 and cur()['u'].startswith(u.rstrip('/')) and (not t or cur()['t'] == t), 20, 'load ' + u); time.sleep(.8)
if part('plain'):
    fresh2(filters_mine='/akam/13/*\n/ad/banner'); go(SHOP + '/', '가게'); r = [x for x in LOG if x[0] == '/'][-1]; sw = door('feat', 'REQUESTED_WITH_HEADER_ALLOW_LIST').startswith('true'); ok('Sec-GPC' not in r[1] and (not sw or not any('requested' in k.lower() for k in r[1])), '표시를 붙이지 않음 (앱 이름은 엔진이 스위치를 줄 때만 뺄 수 있음)', {k: v for k, v in r[2].items() if 'requested' in k.lower()}); print('   머리글 스위치:', door('feat', 'REQUESTED_WITH_HEADER_ALLOW_LIST')); x = js("[HTMLCanvasElement.prototype.toDataURL.toString(),'globalPrivacyControl' in navigator,window.A||0]"); ok('toDataURL()' in x[0] and not x[1], '기능 그대로', x); ok(x[2] == 1 and hits('/akam/13/abc'), '확인 도구는 막지 않음', x); ok(not hits('/ad/banner.png'), '광고는 그대로 막음')
if part('ua'):
    fresh2(); go(SHOP + '/one', 'one'); a = [x for x in LOG if x[0] == '/one'][-1][2]; ok('; wv' not in a['User-Agent'], '보통 사이트: 우리 이름표', a['User-Agent']); door('calm!', cur()['u'].split('/')[2].split(':')[0]); door('calm!', '2.nip.io'); door('calm!', 'nip.io'); go(SHOP + '/two', 'two'); a = [x for x in LOG if x[0] == '/two'][-1][2]; b_ = js("[navigator.userAgent,JSON.stringify(navigator.userAgentData||0)]"); ok('; wv' in a['User-Agent'] and b_[0] == a['User-Agent'], '까다로운 사이트: 엔진의 이름표 그대로', (a['User-Agent'], b_)); go(MALL + '/three', 'three'); a = [x for x in LOG if x[0] == '/three'][-1][2]; ok('; wv' not in a['User-Agent'], '다른 사이트로 가면 다시 우리 것', a['User-Agent'])
if part('refuse'):
    fresh2(); mode.update(v='second', n=0); go(SHOP + '/'); ok(wait(lambda: cur()['t'] == '가게' and said().endswith('|0'), 15), '거부당하면 쉬게 하고 다시', (cur()['t'], said())); ok(mode['n'] == 2, '한 번만', mode['n']); time.sleep(.5); shot('calm_ok'); mode.update(v='never', n=0); go(MALL + '/'); ok(wait(lambda: said().endswith('|403'), 15), '그래도 거부하면 알림', said()); time.sleep(1); ok(mode['n'] == 2, '되풀이하지 않음', mode['n']); shot('calm_refused'); ok(hit('해 볼 것'), '해 볼 것'); time.sleep(.8); shot('calm_options'); ok(hit('보호 기능 없이 다시 열기') and wait(lambda: mode['n'] == 3, 10), '보호 기능 없이 다시', mode['n']); mode.update(v='wait', n=0); go(SHOP + '/'); time.sleep(1.5); ok(mode['n'] == 1, '확인 중인 화면은 그대로 둠', mode['n'])
if part('btn'):
    for style in ('connet', 'normal'):
        fresh2(style=style); go(A + '/one', 'one'); shot('btn_' + style); k = hits('/one'); ok(hit('새로 고침') and wait(lambda: hits('/one') == k + 1, 10), style + ': 새로 고침'); time.sleep(.5); door('load', A + '/slow'); time.sleep(1); ok(hit('멈춤', 3) and wait(lambda: cur()['p'] == 100, 3), style + ': 여는 중에는 멈춤'); ok(hit('홈') and wait(lambda: cur()['u'] == '', 6), style + ': 홈은 새 탭 화면', cur()['u']); time.sleep(.6); shot('btn_home_' + style); door('set', 'home.url=' + A + '/two'); go(A + '/one', 'one'); hit('홈'); ok(wait(lambda: cur()['t'] == 'two', 10), style + ': 정한 홈 주소'); sh('wm size 720x1280; wm density 360'); time.sleep(2); shot('btn_small_' + style); ok(ui('메뉴') is not None, style + ': 좁은 화면에도 메뉴가 남음'); sh('wm size reset; wm density reset'); time.sleep(2)
    door('run', 'bar.btns'); time.sleep(.8); shot('btn_set'); hit('○  뒤로'); time.sleep(.6); ok('back' in door('opt', 'bar.btns'), '고를 수 있음', door('opt', 'bar.btns'))
if part('pull'):
    fresh2(); d = dens(); W_ = 540; pull = lambda px=1000, ms=800: (sh('input swipe 540 500 540 %d %d' % (500 + px, ms)), print('   당김:', door('over')), time.sleep(1.2)); go(A + '/long', '긴'); k = hits('/long'); pull(); ok(wait(lambda: hits('/long') == k + 1, 6), '맨 위에서 당기면 새로 고침', hits('/long') - k); k = hits('/long'); pull(130); ok(hits('/long') == k, '조금만 당기면 그대로'); js('scrollTo(0,1500)'); time.sleep(.5); pull(500); ok(hits('/long') == k, '아래에서 올리는 중에는 그대로'); go(A + '/box', '안쪽'); js('s.scrollTop=2000'); time.sleep(.5); k = hits('/box'); pull(600); ok(hits('/box') == k, '안쪽 스크롤이 먼저'); js('s.scrollTop=0'); time.sleep(1.5); pull(); print('   안쪽 상자가 맨 위일 때:', hits('/box') - k, '(엔진이 알려 주지 않으면 0)'); go(A + '/tiny', 'tiny'); k = hits('/tiny'); pull(); print('   짧은 페이지:', hits('/tiny') - k)
    go(A + '/long', '긴'); door('set', 'pull.reload=false'); k = hits('/long'); pull(); ok(hits('/long') == k, '끄면 쓰지 않음')
end()
