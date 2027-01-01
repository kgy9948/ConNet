"""이동 시험용 사이트 (PC 시험 tests/gui/t_nav.py 와 휴대폰 시험 android/tests/t_nav.py 가 함께 씀): 넘겨주기 · 스스로 옮기기 · http 만 되는 곳 · 낡은 인증서 · 늦는 곳. 127.0.0.1 에서만 들음"""
import ssl, time
from tls import cert
import http.server, socketserver, threading, urllib.parse, socket
HT = 'text/html; charset=utf-8'; LOG = []
def page(t, x=''): return 200, {'Content-Type': HT}, '<title>%s</title><body>%s' % (t, x or 'some text here ' * 20)
def redir(u, c=302): return c, {'Location': u}, ''
E_ = 'https://b.example/end'; U = E_ + '?utm_source=x&id=1'
def serve(h, tls):
    host = h.headers.get('Host', ''); p = urllib.parse.urlsplit(h.path); LOG.append((('https' if tls else 'http') + '://' + host + h.path, h.headers.get('Referer'), h.headers.get('Cookie')))
    q = dict(urllib.parse.parse_qsl(p.query)); js = lambda c: page('hop', '<p>hop</p><script>%s</script>' % c)
    if host.startswith(('onlyhttp', 'strict')): return redir('http://' + host + h.path) if tls else page('end')
    if host.startswith('badcert'): return page('bad') if tls else redir('https://b.example/end')
    if host.startswith('closed'): return page('end')
    if host.startswith('jshttp'): return js('if(location.protocol=="https:")location.href="http://"+location.host+"%s"' % ('/x' if p.path == '/' else p.path)) if tls else page('end')
    if host.startswith('pingpong'): return js('location.href="http://pingpong.example/%d"' % (int(p.path[1:] or 0) + 1)) if tls else page('end')
    if host.startswith('slowtls'): return (time.sleep(7), page('end'))[1]
    if p.path == '/adds': return page('end') if 'utm_source=z' in p.query else redir('/adds?utm_source=z')
    if p.path == '/jsadds': return page('end') if 'utm_source=z' in p.query else js('location.search="utm_source=z"')
    if host.startswith('wwwhttp'): return redir('http://www.onlyhttp.example/') if tls else page('end')
    if host.startswith('flaky') and p.path == '/403': n = sum(1 for x in LOG if '/403' in x[0]); return page('end') if n > 1 else (403, {'Content-Type': HT}, '<title>403</title>Access Denied. You do not have permission to access this. Reference #1')
    r = {'/base': lambda: page('base', '<a id=go href="%s"%s style="font-size:40px">go</a>' % (q.get('to', '/end'), ' target=_blank' if q.get('tb') else '')),
         '/r302': lambda: redir(E_), '/r302utm': lambda: redir(U), '/r302http': lambda: redir('http://b.example/end'), '/chain': lambda: redir('/chain2?utm_source=a'), '/chain2': lambda: redir('http://c.example/chain3?utm_source=b'), '/chain3': lambda: redir(U),
         '/jsrep': lambda: js('location.replace("%s")' % U), '/jshref': lambda: js('location.href="%s"' % U), '/jstimer': lambda: js('setTimeout(()=>location.href="%s",800)' % U), '/jstimerclean': lambda: js('setTimeout(()=>location.href="%s",800)' % E_), '/jstimerhttp': lambda: js('setTimeout(()=>location.href="http://b.example/end",800)'),
         '/meta0': lambda: page('hop', '<meta http-equiv=refresh content="0;url=%s">' % U), '/meta1': lambda: page('hop', '<meta http-equiv=refresh content="1;url=%s">' % U),
         '/slowchain': lambda: redir('https://c.example/slow'), '/r302dead': lambda: redir('https://dead.example/x'), '/selfcookie': lambda: page('end') if 'sc=1' in (h.headers.get('Cookie') or '') else (302, {'Location': '/selfcookie', 'Set-Cookie': 'sc=1; Path=/'}, ''), '/slowbody': lambda: ('slow', 5, page('end')), '/untyped': lambda: ('slow', 4, (200, {}, '<title>end</title>x')),
         '/slow': lambda: (time.sleep(6), page('end'))[1], '/push': lambda: page('end', 'x<script>setTimeout(()=>history.pushState({},"","/push?a"),300);addEventListener("popstate",()=>history.pushState({},"","/push?a"))</script>'),
         '/ref': lambda: page('end', 'ref=%s' % h.headers.get('Referer')), '/opener': lambda: page('end', 'op<script>document.body.dataset.o=String(!!window.opener)</script>'), '/ad': lambda: redir(E_),
         '/half': lambda: page('half', '<a id=go href="%s" style="font-size:40px">go</a><img src=/never.png>' % q.get('to', '/end')), '/never.png': lambda: (time.sleep(9), (404, {}, ''))[1],
         '/opens': lambda: page('opens', '<button id=go style="font-size:40px" onclick="window.open(\'https://b.example/opener?utm_source=1\')">o</button>'), '/login': lambda: (302, {'Location': 'https://sso.example/check?utm_source=q&back=https://a.example/cb', 'Set-Cookie': 'st=1; Path=/; Secure; SameSite=Lax'}, ''), '/check': lambda: js('location.replace("https://a.example/cb?fbclid=1&code=9")'), '/cb': lambda: page('end' if 'st=1' in (h.headers.get('Cookie') or '') else 'nocookie')}.get(p.path)
    return r() if r else page('end') if p.path in ('/end', '/') else (404, {'Content-Type': HT}, 'no')
def server(ctx=None):
    class H(http.server.BaseHTTPRequestHandler):
        protocol_version = 'HTTP/1.1'
        def do_GET(h):
            r = serve(h, ctx is not None); wait = 0
            if r[0] == 'slow': wait, r = r[1], r[2]
            c, hd, b = r; b = b.encode()
            try:
                h.send_response(c); [h.send_header(k, v) for k, v in {**hd, 'Content-Length': str(len(b)), 'Cache-Control': 'no-store'}.items()]; h.end_headers(); h.wfile.flush(); time.sleep(wait); h.wfile.write(b)
            except OSError: pass
        def log_message(*a): pass
    class S(socketserver.ThreadingMixIn, http.server.HTTPServer):
        daemon_threads = True; handle_error = lambda *a: None
        def finish_request(z, q, a):
            if ctx:
                q.settimeout(20)
                try: q = ctx.wrap_socket(q, server_side=True)
                except OSError: return
            H(q, a, z)
    s = S(('127.0.0.1', 0), H); threading.Thread(target=s.serve_forever, daemon=True).start(); return s.server_address[1]
import base64, hashlib, subprocess
GOOD = cert('any', 'DNS:*.example'); BADC = cert('bad', 'DNS:else.example')
def ctx(c): x = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); x.load_cert_chain(*c); return x
pk = subprocess.run(['openssl', 'x509', '-in', GOOD[0], '-pubkey', '-noout'], capture_output=True).stdout; SPKI = base64.b64encode(hashlib.sha256(subprocess.run(['openssl', 'pkey', '-pubin', '-outform', 'der'], input=pk, capture_output=True).stdout).digest()).decode()
P1, P2, P0 = server(ctx(GOOD)), server(ctx(BADC)), server()
dead = socket.socket(); dead.bind(('127.0.0.1', 0)); DP = dead.getsockname()[1]
hole = socket.socket(); hole.bind(('127.0.0.1', 0)); hole.listen(50); HP = hole.getsockname()[1]
PRINT = hashlib.sha256(ssl.PEM_cert_to_DER_cert(open(GOOD[0]).read())).hexdigest().upper()
ROADS = [('badcert.example:443', P2), ('closed.example:443', DP), ('dead.example', DP), ('hole.example:443', HP), ('*.example:443', P1), ('*.example:80', P0)]
def flags(ip='127.0.0.1'):
    """PC 의 엔진에 줄 인자: *.example 을 시험 서버로. 이름을 다른 곳에서 찾지 않음"""
    return ['--ignore-certificate-errors-spki-list=' + SPKI, '--host-resolver-rules="' + ', '.join('MAP %s %s:%d' % (h, ip, p) for h, p in ROADS) + ', MAP * ~NOTFOUND, EXCLUDE %s"' % ip]
A = 'https://a.example'; BASE = A + '/base'
CASES = {n: A + '/' + n for n in 'r302dead slowchain selfcookie slowbody untyped adds jsadds r302 r302utm r302http chain jsrep jshref jstimer jstimerclean jstimerhttp meta0 meta1 slow push login'.split()}
CASES.update(badcert='http://badcert.example/', closed='http://closed.example/x', jshttp='https://jshttp.example/', pingpong='https://pingpong.example/1', slowtls='http://slowtls.example/', blocked='https://blocked.example/end', dead='https://dead.example/end', onlyhttp='http://onlyhttp.example/', onlyhttps='https://onlyhttp.example/', wwwhttp='http://wwwhttp.example/', hole='http://hole.example/end', f403='https://flaky.example/403', utm=U, ref='https://b.example/ref?utm_source=a', opener='https://b.example/opener?utm_source=1')
