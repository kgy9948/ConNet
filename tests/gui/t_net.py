"""접속: 막는 장비가 이름을 보고 끊는 사이트 → 알림 → 우회해서 열기, 기억, 비공개, 암호화 DNS, 새지 않음, 우리 엔진만"""
import os, sys, ssl, socket, threading, subprocess
from win import *
SH = '--shot' in sys.argv; ARG = [a for a in sys.argv[1:] if a[0] != '-']; part = lambda n: not ARG or n in ARG; CN = os.path.join(TMP, 'net'); os.makedirs(CN, exist_ok=True)
LOOK = {'on': True, 'cuts': 0, 'seen': []}
def cert():
    k, c, f = (os.path.join(CN, x) for x in ('k.pem', 'c.pem', 'o.cnf'))
    if not os.path.exists(c):
        open(f, 'w').write('[req]\ndistinguished_name=d\nx509_extensions=e\nprompt=no\n[d]\nCN=test\n[e]\nsubjectAltName=DNS:*.blocked-shop.example,DNS:blocked-shop.example,DNS:*.free-shop.example\n'); o = next(p for p in ('C:/Program Files/Git/usr/bin/openssl.exe', 'C:/Program Files/Git/mingw64/bin/openssl.exe') if os.path.exists(p)); subprocess.run([o, 'req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-days', '3', '-keyout', k, '-out', c, '-config', f], check=True, capture_output=True, creationflags=0x08000000)
    x = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); x.load_cert_chain(c, k); return x
CTX = cert(); L = socket.socket(); L.bind(('127.0.0.1', 0)); L.listen(50); PORT = L.getsockname()[1]
def one(q):
    try:
        q.settimeout(15); b = q.recv(65536, socket.MSG_PEEK); LOOK['seen'].append(len(b))
        if LOOK['on'] and b'blocked-shop.example' in b: LOOK['cuts'] += 1; q.setsockopt(socket.SOL_SOCKET, socket.SO_LINGER, b'\1\0\0\0'); q.close(); return
        t = CTX.wrap_socket(q, server_side=True); r = t.recv(65536).decode('latin1')
        if not r: return
        h = r.split('Host: ')[1].split('\r')[0]; o = ('<title>열림 %s</title>열림' % h).encode(); t.sendall(('HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: %d\r\nConnection: close\r\n\r\n' % len(o)).encode() + o); t.close()
    except (OSError, IndexError): pass
def loop():
    while True: q, _ = L.accept(); threading.Thread(target=one, args=(q,), daemon=True).start()
threading.Thread(target=loop, daemon=True).start()
FAKE = {h: PORT for h in ('www.blocked-shop.example', 'www.free-shop.example')}; U = 'https://www.blocked-shop.example/'; F = 'https://www.free-shop.example/'
os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = '--ignore-certificate-errors --host-resolver-rules="MAP *.blocked-shop.example 127.0.0.1:%d, MAP *.free-shop.example 127.0.0.1:%d"' % (PORT, PORT)
def see(t, n=12): return b.until(lambda: b.cur()['t'] == '열림 ' + t, n)
def card(): return b.cmd('t.card') if False else b.cur()['notice']
s = Site({'/p': ('text/html; charset=utf-8', '<title>안쪽</title>home')})
if part('off'):
    b = Browser('net_off'); n = b.cmd('t.net'); ok(not n['on'] and n['port'] == 0 and 'proxy' not in n['args'], '고르기 전에는 아무것도 없음', n['args'][:160]); b.go(F); ok(see('www.free-shop.example'), '보통 길', b.cur()['t']); b.quit()
if part('way'):
    for st in ('normal', 'connet'):
        LOOK.update(on=True, cuts=0); b = Browser('net_' + st, opts={'style': st}); b.cmd('t.net', fake=FAKE); b.cmd('open', urls=[s.a + '/p']); time.sleep(.6); b.cmd('open', urls=[U]); ok(b.until(lambda: b.cur()['notice'], 15), st + ': 끊기면 알림', (b.cur()['notice'], b.cur()['err'])); time.sleep(1.2); c = b.cmd('t.card'); ok('우회해서 열기' in str(c), st + ': 우회를 권함', str(c)[:300]); SH and b.shot('net_cut_%s.png' % st); cuts = LOOK['cuts']; ok(b.cmd('t.net')['port'] == 0, st + ': 누르기 전에는 켜지지 않음')
        b.cmd('t.card', do='우회해서 열기'); ok(see('www.blocked-shop.example', 25), st + ': 우회해서 열림', (b.cur()['t'], b.cur()['notice'], LOOK['cuts'])); n = b.cmd('t.net'); ok(n['on'] and n['helped'] > 0 and n['book'].get('www.blocked-shop.example'), st + ': 통한 방법', n['book']); b.go(F); ok(see('www.free-shop.example') and 'www.free-shop.example' not in b.cmd('t.net')['book'], st + ': 다른 사이트는 그대로'); b.go(s.a + '/p'); ok(b.until(lambda: b.cur()['t'] == '안쪽', 12), st + ': 이 PC 의 주소는 거치지 않음')
        p = n['port']; q = socket.create_connection(('127.0.0.1', p)); q.settimeout(3)
        try: q.send(b'\5\1\0'); r = q.recv(2)
        except OSError: r = b''
        ok(r == b'' and b.cmd('t.net')['refused'] > 0, st + ': 다른 프로그램은 받지 않음', r); a = subprocess.run(['netstat', '-ano', '-p', 'TCP'], capture_output=True, creationflags=0x08000000).stdout.decode('cp949', 'replace'); ok(all('127.0.0.1:%d' % p in l for l in a.split('\n') if ':%d ' % p in l and 'LISTEN' in l), st + ': 127.0.0.1 에서만 들음')
        b.cmd('t.net', do='stop'); b.cmd('go', url=F + 'x'); time.sleep(3); ok(b.cur()['t'] != '열림 www.free-shop.example' and b.cur()['notice'], st + ': 길이 멈추면 새지 않고 오류', (b.cur()['t'], b.cur()['notice'])); b.quit(); LOOK['cuts'] = 0; b = Browser('net_' + st, fresh=False); b.cmd('t.net', fake=FAKE); b.go(U); ok(see('www.blocked-shop.example') and LOOK['cuts'] == 0, st + ': 다음에 켜도 기억', (b.cur()['t'], LOOK['cuts'])); b.quit()
if part('leak'):
    # 엔진 자신의 기록으로: 암호화 DNS 를 켜면 페이지의 이름을 PC 의 DNS 에 묻지 않음 (미리 찾기 · 미리 연결 · 웹소켓까지)
    import re; P0 = {'/n': ('text/html; charset=utf-8', '<title>n</title><link rel=dns-prefetch href="//only-prefetch.example"><link rel=preconnect href="https://only-connect.example"><img src="https://only-image.example/x.png"><script>fetch("https://only-fetch.example/").catch(()=>{});new WebSocket("wss://only-socket.example/")</script>')}; s2 = Site(P0); keep = os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS']; asked = {}
    for mode in ('off', 'own'):
        lg = os.path.join(TMP, 'net_%s.json' % mode); os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = '--log-net-log="%s"' % lg; b = Browser('net_leak_' + mode, opts={'net.dns': mode, 'net.dnsown': 'https://127.0.0.1:1/x'}); b.go(s2.a + '/n'); time.sleep(5); b.quit(); time.sleep(2); t = open(lg, encoding='utf-8', errors='replace').read(); asked[mode] = set(re.findall(r'"hostname":"(only-[a-z]+)\.example', t)) | set(re.findall(r'"qname":"(only-[a-z]+)\.example', t))
    os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = keep; ok(len(asked['off']) >= 3, '끄면 엔진이 PC 의 DNS 에 물음 (시험이 맞는지)', asked['off']); ok(not asked['own'], '켜면 아무 이름도 PC 의 DNS 에 묻지 않음', asked['own'])
if part('priv'):
    LOOK.update(on=True, cuts=0); b = Browser('net_priv'); b.cmd('t.net', fake=FAKE); b.cmd('open', urls=[U], private=True); b.until(lambda: b.cur()['notice'], 15); time.sleep(1.2); b.cmd('t.card', do='우회해서 열기'); ok(see('www.blocked-shop.example', 25), '비공개: 우회해서 열림', b.cur()['t']); b.quit(); d = ''.join(open(os.path.join(r_, f), encoding='utf-8', errors='replace').read() for r_, _, fs in os.walk(b.dir) if 'engine' not in r_.lower() and 'EBWebView' not in r_ for f in fs if f.endswith(('.json', '.txt'))); ok('blocked-shop' not in d, '비공개: 아무 데도 남지 않음')
if part('dns'):
    b = Browser('net_dns', opts={'net.dns': 'own', 'net.dnsown': 'https://127.0.0.1:1/x'}); b.cmd('t.net', fake={}); n = b.cmd('t.net'); b.go(F); b.until(lambda: b.cur()['notice'], 20); time.sleep(1); c = str(b.cmd('t.card')); ok('암호화 DNS 서버가 대답하지' in c, 'DNS 가 안 되면 멈추고 알림', c[:300]); SH and b.shot('net_dns.png'); ok(b.cmd('t.net')['on'], '켜짐'); b.cmd('t.card', do='암호화 DNS 끄기'); ok(b.until(lambda: not b.cmd('t.net')['on'] and 'proxy' not in b.cmd('t.net')['args'], 15), '끄면 길도 거둠', b.cmd('t.net')); b.go(F); ok(see('www.free-shop.example', 15), '보통 길로 열림', b.cur()['t']); b.quit()
if part('page'):
    for th in ('light', 'dark'):
        b = Browser('net_page_' + th, opts={'theme': th, 'style': 'connet'}); b.cmd('t.size', w=1180, h=900); b.go('now://network'); ok(b.until(lambda: 'Cloudflare' in (b.ev('document.body.innerText') or ''), 8), th + ': 접속 화면'); SH and b.shot('net_page_%s.png' % th); b.cmd('t.net', fake=FAKE); b.ev("[...document.querySelectorAll('input[type=text]')].find(x=>x.placeholder=='사이트 주소').value='https://www.blocked-shop.example'"); b.ev("[...document.querySelectorAll('button')].find(x=>x.textContent.includes('사이트 더하기')).click()"); ok(b.until(lambda: b.cmd('t.net')['on'], 15), th + ': 사이트를 더하면 켜짐'); ok(b.until(lambda: 'blocked-shop.example' in (b.ev('document.body.innerText') or ''), 12), th + ': 화면이 다시 열리고 목록에 있음', (b.ev('document.body.innerText') or '')[-300:]); SH and b.ev('scrollTo(0,600)') is None; time.sleep(.4); SH and b.shot('net_page2_%s.png' % th); b.quit()
if __name__ == '__main__': print('exit', OK); sys.exit(OK[1])
