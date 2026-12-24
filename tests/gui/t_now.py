"""Now 앱 웹: 포트 파일, 포트 파일이 없는 앱, 집 네트워크 인사에 답한 기기, 주소 칸 · 새 탭 · 목록, 직접 만든 인증서(처음 · 기억 · 달라짐), 끄기"""
from drv import *
import subprocess, socket, ssl
H = 'text/html; charset=utf-8'; T = os.path.join(TMP, 'now_certs'); os.makedirs(T, exist_ok=True); SH = '--shot' in sys.argv
s = Site({'/': (H, '<title>파일 서버 관리</title><h1>관리 화면</h1>')})
def udp(answer):
    q = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); q.bind(('127.0.0.1', 0)); got = []
    def run():
        while True:
            try: b, a = q.recvfrom(2000)
            except OSError: return
            got.append(b); q.sendto(json.dumps(answer).encode(), a)
    threading.Thread(target=run, daemon=True).start(); return q.getsockname()[1], got
def cert(n):
    c, k_ = os.path.join(T, n + '.crt'), os.path.join(T, n + '.key')
    subprocess.run(['openssl', 'req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-keyout', k_, '-out', c, '-days', '30', '-subj', '/CN=' + n], check=True, capture_output=True, env={**os.environ, 'MSYS_NO_PATHCONV': '1'}); import hashlib; return c, k_, hashlib.sha256(ssl.PEM_cert_to_DER_cert(open(c).read())).hexdigest().upper()
class Tls:
    def __init__(t, c, port=0):
        x = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); x.load_cert_chain(c[0], c[1])
        class R(http.server.BaseHTTPRequestHandler):
            def do_GET(h): b = '<title>원격 화면</title>열림'.encode(); h.send_response(200); h.send_header('Content-Type', H); h.send_header('Content-Length', str(len(b))); h.end_headers(); h.wfile.write(b)
            def log_message(*a): pass
        class S(socketserver.ThreadingMixIn, http.server.HTTPServer): daemon_threads = True; handle_error = lambda *a: None
        t.s = S(('127.0.0.1', port), R); t.s.socket = x.wrap_socket(t.s.socket, server_side=True); t.port = t.s.server_address[1]; threading.Thread(target=t.s.serve_forever, daemon=True).start()
    def stop(t): t.s.shutdown(); t.s.server_close()
c1, c2, c3 = cert('one'), cert('two'), cert('three'); tls = Tls(c1); tls2 = Tls(c2)
p1, g1 = udp({'name': '거실 PC', 'app': 'SNCNow', 'dav': s.port, 'davTls': False}); p2, g2 = udp({'app': 'RemoteNow', 'name': '작은방 PC', 'port': tls.port, 'fp': c1[2]})
b = Browser('now', opts={'style': 'connet', 'style.picked': True, 'theme': 'dark' if '--dark' in sys.argv else 'light'}); b.cmd('t.size', w=1200, h=780, x=60, y=40)
def fake(**a): return b.cmd('t.now', **a)
r = fake(ports=os.path.join(T, 'ports').replace('\\', '/'), web=s.port, udp=[p1, p2]); L = lambda: b.cmd('nowapps'); l = L(); ok(any(x['url'] == s.a + '/' and x['name'] == '파일 서버' for x in l['here']), '포트 파일로 찾음', l['here'][:3])
b.cmd('open', urls=['now://start']) ; b.cmd('t.key', k='Ctrl+T'); time.sleep(1); b.cmd('t.entry', k='Escape'); time.sleep(.5); SH and b.shot('now_start.png')
b.cmd('t.key', k='Ctrl+L'); b.cmd('t.entry', s='now'); time.sleep(.3); m = b.cmd('t.now'); ok('파일 서버' in str(m['match']), '주소 칸: now', m['match']); SH and b.shot('now_entry.png'); b.cmd('t.entry', k='Escape'); ok('파일 서버' in str(b.cmd('t.now', q='파일')['match']), '주소 칸: 앱 이름')
ok(not g1 and not g2, '찾기를 누르기 전에는 네트워크에 묻지 않음'); b.cmd('open', urls=['now://nowapps']); b.until(lambda: '파일 서버' in (b.ev('document.body.innerText') or ''), 8); ok('파일 서버' in b.ev('document.body.innerText'), '목록 화면'); b.ev("[...document.querySelectorAll('button')].find(x=>x.textContent.includes('집 네트워크')).click()"); ok(b.until(lambda: '작은방 PC' in b.ev('document.body.innerText') and '거실 PC' in b.ev('document.body.innerText'), 8), '집 네트워크: 답한 기기만'); ok(g1[0] == b'NOWDISCOVER1' and g2[0] == b'REMOTENOW_DISCOVER' and len(g1) <= 2, '인사말만 보냄', (len(g1), len(g2))); SH and b.shot('now_list.png')
u = 'https://127.0.0.1:%d/' % tls.port; b.cmd('open', urls=[u]); ok(b.until(lambda: b.cur()['t'] == '원격 화면', 8), '앱이 알려 준 지문과 같으면 바로 열림', b.cur()['notice'])
v = 'https://127.0.0.1:%d/' % tls2.port; ok(not b.cmd('t.now', add='ftp://a')['ok2'] and not b.cmd('t.now', add='https://example.com/')['ok2'] and b.cmd('t.now', add=v)['ok2'], '주소로 넣기: 집 네트워크 안의 주소만'); b.cmd('open', urls=[v]); ok(b.until(lambda: b.cur()['notice'], 8), '처음 보는 인증서는 지문을 보이고 물음', b.cur()['notice']); SH and b.shot('now_new.png'); b.cmd('t.notice', i=1); ok(b.until(lambda: b.cur()['t'] == '원격 화면', 8), '확인하면 열림'); b.cmd('open', urls=[v + '?2']); ok(b.until(lambda: b.cur()['t'] == '원격 화면', 8) and not b.cur()['notice'], '다음부터는 묻지 않음')
port = tls2.port; tls2.stop(); time.sleep(.3); tls3 = Tls(c3, port); b.cmd('open', urls=[v + '?3']); ok(b.until(lambda: b.cur()['notice'], 10), '인증서가 달라지면 알림', b.cur()['notice']); SH and b.shot('now_changed.png'); ok(b.cur()['t'] != '원격 화면', '그대로 열지 않음')
b.cmd('set', key='now.on', value='false'); time.sleep(.5); ok(not b.cmd('t.now', q='now')['match'], '끄면 보이지 않음')
log = open(b.dir + '/log.txt', encoding='utf-8').read(); ok('오류:' not in log, '오류 없음', log[log.find('오류:'):][:900] if '오류:' in log else ''); print('exit', b.quit(), OK); sys.exit(OK[1])
