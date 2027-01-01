"""휴대폰: 새 탭으로 열리는 링크에서 앱이 닫히지 않는가 (0.11.0 · 0.12.0 에서 앱이 통째로 닫히던 잘못). 시험용 문을 쓰지 않아 배포판에도 됨.
t_blank.py [꾸러미] [몇 번] [사례 이름의 한 조각 …]   진짜로 두드리고, 두드림이 앱에 닿았는지도 셈"""
import subprocess, sys, os, time, threading, http.server, urllib.parse
PK = sys.argv[1] if len(sys.argv) > 1 else 'com.namulabs.connet.test'; N = int(sys.argv[2]) if len(sys.argv) > 2 else 6; ONLY = sys.argv[3:]
def sh(c): return subprocess.run(['adb', '-s', os.environ.get('CN_SER', 'emulator-5580'), 'shell', c], capture_output=True, timeout=60).stdout.decode('utf-8', 'replace').strip()
HIT = []      # 페이지가 정말 눌렸는가 (앱의 창이 위를 덮고 있으면 눌리지 않음)
class Q(http.server.BaseHTTPRequestHandler):
    def do_GET(h):
        k, _, a = h.path.partition('?'); k = k.split('/')[1]; a = urllib.parse.unquote(a)
        if k == 'slow.png': time.sleep(20)
        if k == 'hit': HIT.append(1)
        if k == 'r': h.send_response(302); h.send_header('Location', a); h.send_header('Content-Length', '0'); h.end_headers(); return
        at = {'noopener': 'target=_blank rel=noopener', 'opener': 'target=_blank rel=opener', 'same': '', 'script': 'target=_self', 'busy': 'target=_blank'}.get(k, 'target=_blank')
        b = ('<title>base</title><meta name=viewport content="width=device-width"><a href="%s" %s onclick="new Image().src=\'/hit?\'+Math.random();%s" style="display:block;height:95vh;background:#fcc;font-size:40px">go</a>%s' % (a, at, 'event.preventDefault();window.open(this.href)' if k == 'script' else '', '<img src=/slow.png>' if k == 'busy' else '')).encode()
        try: h.send_response(200); h.send_header('Content-Type', 'text/html'); h.send_header('Content-Length', str(len(b))); h.end_headers(); h.wfile.write(b)
        except OSError: pass
    def log_message(*a): pass
class T(http.server.ThreadingHTTPServer): daemon_threads = True; handle_error = lambda *a: None
s = T(('127.0.0.1', 0), Q); threading.Thread(target=s.serve_forever, daemon=True).start(); B = '10.0.2.2:%d/' % s.server_address[1]
E = 'example.com/'; C = {'http': ('blank', 'http://' + E), 'tail': ('blank', 'https://' + E + '?utm_source=x'), 'http+tail': ('blank', 'http://' + E + '?utm_source=x'), 'noopener': ('noopener', 'http://' + E + '?utm_source=x'), 'opener': ('opener', 'http://' + E + '?utm_source=x'), 'window.open': ('script', 'http://' + E + '?utm_source=x'),
     'redirect': ('blank', 'http://' + B + 'r?' + urllib.parse.quote('http://' + E + '?utm_source=x')), 'busy page': ('busy', 'http://' + E + '?utm_source=x'), 'strict site': ('blank', 'https://www.11st.co.kr/'), 'strict+http': ('opener', 'http://www.11st.co.kr/?utm_source=x'), 'private': ('blank', 'http://' + E + '?utm_source=x'), 'same tab': ('same', 'http://' + E + '?utm_source=x'), 'plain': ('blank', 'https://' + E)}
pid = lambda: sh('pidof ' + PK); AM = 'am start -n %s/com.namulabs.connet.MainActivity' % PK; go = lambda x='': sh(AM + x); bad = 0
ver = sh('dumpsys package %s | grep -m1 versionName' % PK); print(PK, ver, flush=True); sh('input keyevent 224; svc power stayon true'); go(); time.sleep(5)
for n, (k, x) in C.items():
    if ONLY and not any(o in n for o in ONLY): continue
    died = reach = 0
    for i in range(N):
        u = B + '%s/%d?%s' % (k, time.time_ns() % 10**9, urllib.parse.quote(x))
        if n == 'private': go(' -a com.namulabs.connet.PRIVATE'); time.sleep(1.5); sh("input text '%s'; input keyevent 66" % ('http://' + u)); time.sleep(2.4)
        else: go(" -a android.intent.action.VIEW -d 'http://%s'" % u); time.sleep(2)
        h0 = len(HIT); p0 = pid()
        for _ in range(3):
            sh('input tap 500 1300'); time.sleep(.9)
            if len(HIT) > h0: break
        time.sleep(1.8); reach += len(HIT) > h0
        if pid() != p0: died += 1; go(); time.sleep(4)
    bad += died > 0 or reach < N; print('%-4s %-12s 닫힘 %d / %d   (페이지가 눌린 것 %d)' % ('FAIL' if died or reach < N else 'ok', n, died, N, reach), flush=True)
print('bad', bad); sys.exit(1 if bad else 0)
