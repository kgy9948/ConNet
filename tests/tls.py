"""시험용 https 서버: 스스로 만든 인증서(이름 · 기간을 정해서), 도중에 인증서 바꾸기. PC 시험(tests/gui/t_risk.py)과 Android 시험(android/tests/t_risk.py)이 함께 씀. 127.0.0.1 에서만 들음"""
import datetime, hashlib, http.server, os, socketserver, ssl, subprocess, tempfile, threading
VP = '<meta name=viewport content="width=device-width">'; HT = 'text/html; charset=utf-8'; T = tempfile.mkdtemp(prefix='cn_certs')
now = datetime.datetime.now(datetime.timezone.utc); Z = lambda d: d.strftime('%Y%m%d%H%M%SZ'); H = lambda **k: datetime.timedelta(**k)
def cert(n, names='IP:127.0.0.1,DNS:localhost,DNS:shop.example,DNS:hstspreload.org', a=None, b=None):
    c, key = os.path.join(T, n + '.crt'), os.path.join(T, n + '.key')
    subprocess.run(['openssl', 'req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-keyout', key, '-out', c, '-not_before', Z(a or now - H(days=9)), '-not_after', Z(b or now + H(days=30)), '-subj', '/CN=' + n, '-addext', 'subjectAltName=' + names], check=True, capture_output=True, env={**os.environ, 'MSYS_NO_PATHCONV': '1'}); return c, key
sha = lambda c: hashlib.sha256(ssl.PEM_cert_to_DER_cert(open(c[0]).read())).hexdigest().upper()
class Tls:
    """https 시험 서버. swap(인증서)로 도중에 바꿈"""
    def __init__(t, c, pages=None, port=0):
        t.pages = {'/': '<title>기기</title>' + VP + '<h1>기기 화면</h1><a href=/two>two</a>', **(pages or {})}; t.hits = []; t.c = c
        class R(http.server.BaseHTTPRequestHandler):
            protocol_version = 'HTTP/1.1'
            def do_GET(h):
                p = h.path.split('?')[0]; t.hits.append((h.headers.get('Host'), p)); b = t.pages.get(p, '<title>%s</title>%s%s' % (p[1:], VP, p)).encode(); h.send_response(200)
                for k, v in (('Content-Type', HT), ('Content-Length', str(len(b))), ('Access-Control-Allow-Origin', '*'), ('Cache-Control', 'no-store')): h.send_header(k, v)
                h.end_headers(); h.wfile.write(b)
            def log_message(*a): pass
        class S(socketserver.ThreadingMixIn, http.server.HTTPServer):
            daemon_threads = True; handle_error = lambda *a: None
            def get_request(z): q, a = z.socket.accept(); q.settimeout(20); return q, a
            def finish_request(z, q, a):
                x = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); x.load_cert_chain(*t.c)
                try: q = x.wrap_socket(q, server_side=True)
                except (OSError, ssl.SSLError): return
                t.live.append(q)
                try: R(q, a, z)
                finally: q.close()      # 쉬다가 끊긴 연결을 열어 둔 채 두면 브라우저가 답을 기다리며 멈춤
        t.live = []; t.s = S(('127.0.0.1', port), R); t.port = t.s.server_address[1]; threading.Thread(target=t.s.serve_forever, daemon=True).start()
    def swap(t, c):
        t.c = c
        for q in t.live:
            try: q.shutdown(2)
            except OSError: pass
        t.live = []
    def at(t, host='127.0.0.1', path='/'): return 'https://%s:%d%s' % (host, t.port, path)
