"""다른 앱에서 온 링크: 꺼져 있을 때 · 화면만 없어졌을 때 · 프로세스만 죽었을 때 · 여러 번, 언제나 한 번씩 열림"""
import http.server, threading, sys, time
from drv import *
LOG = []
class H(http.server.BaseHTTPRequestHandler):
    def do_GET(h):
        if h.path.startswith('/l'): LOG.append(h.path)
        b = ('<title>%s</title>x' % h.path[1:]).encode(); h.send_response(200); h.send_header('Content-Type', 'text/html'); h.send_header('Content-Length', str(len(b))); h.send_header('Cache-Control', 'no-store'); h.end_headers(); h.wfile.write(b)
    def log_message(*a): pass
s = http.server.ThreadingHTTPServer(('127.0.0.1', 0), H); threading.Thread(target=s.serve_forever, daemon=True).start(); A = 'http://10.0.2.2:%d/' % s.server_address[1]; n = 0
def link(what, pre=None):
    global n
    n += 1; p = 'l%d' % n
    if pre: pre()
    sh("am start -a android.intent.action.VIEW -d '%s' %s" % (A + p, PK)); got = wait(lambda: '/' + p in LOG, 12); time.sleep(2.2); x = st(); c = x['tabs'][x['cur']]; ok(got and LOG.count('/' + p) == 1 and c['t'] == p, what, (LOG[-3:], c['t'], len(x['tabs'])))
fresh(); wait(lambda: door('booting') == 'false', 20)
link('꺼져 있을 때', lambda: (sh('am force-stop ' + PK), time.sleep(1))); link('켜져 있을 때'); link('뒤에 있을 때', lambda: (key(3), time.sleep(1)))
sh('settings put global always_finish_activities 1'); link('화면이 없어진 뒤', lambda: (key(3), time.sleep(2))); link('화면이 없어진 뒤 또', lambda: (key(3), time.sleep(2))); sh('settings put global always_finish_activities 0')
link('프로세스만 죽은 뒤', lambda: (key(3), time.sleep(2.5), sh('am kill ' + PK), time.sleep(1.5))); k = len(LOG); m = len(st()['tabs']); key(3); time.sleep(2); sh('am kill ' + PK); time.sleep(1); sh('am start -n %s/com.namulabs.connet.MainActivity' % PK); time.sleep(5); ok(len(st()['tabs']) == m, '아이콘으로 켜면 링크를 다시 열지 않음', (m, len(st()['tabs'])))
sh('cmd uimode night yes'); time.sleep(2); sh('cmd uimode night no'); time.sleep(2); ok(len(st()['tabs']) == m, '화면을 다시 만들어도 다시 열지 않음'); end()
