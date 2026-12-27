"""휴대폰: 이름을 보고 끊는 망 → 알림 → 우회해서 열기, 기억, 개인 탭, 암호화 DNS, 새지 않음"""
import os, sys, ssl, socket, struct, subprocess, tempfile, threading
from drv import *
ARG = [a for a in sys.argv[1:] if a[0] != '-']; part = lambda n: not ARG or n in ARG; D = tempfile.mkdtemp(); NAME = 'shop.10.0.2.2.nip.io'; LOOK = {'cuts': 0, 'ok': 0, 'on': True}
k, c, f = (os.path.join(D, x) for x in ('k.pem', 'c.pem', 'o.cnf')); open(f, 'w').write('[req]\ndistinguished_name=d\nx509_extensions=e\nprompt=no\n[d]\nCN=test\n[e]\nsubjectAltName=DNS:*.10.0.2.2.nip.io\n'); subprocess.run([next(p for p in ('C:/Program Files/Git/usr/bin/openssl.exe', 'C:/Program Files/Git/mingw64/bin/openssl.exe') if os.path.exists(p)), 'req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-days', '3', '-keyout', k, '-out', c, '-config', f], check=True, capture_output=True)
X = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); X.load_cert_chain(c, k); L = socket.socket(); L.bind(('127.0.0.1', 0)); L.listen(50); P_ = L.getsockname()[1]; U = 'https://%s:%d/' % (NAME, P_)
def one(q):
    try:
        q.settimeout(15); b = q.recv(65536, socket.MSG_PEEK)
        for _ in range(40):      # 첫 인사가 여러 조각으로 오면 다 올 때까지. 나누어 보낸 우회는 첫 조각만 보고 판단하는 장비처럼 바로 지나감
            if len(b) < 5 or b[0] != 22 or len(b) >= 5 + int.from_bytes(b[3:5], 'big') or len(b) < 1200: break
            time.sleep(.02); b = q.recv(65536, socket.MSG_PEEK)
        if not b: q.close(); return      # 미리 붙어 보기만 한 연결은 세지 않음
        if LOOK['on'] and NAME.encode() in b: LOOK['cuts'] += 1; q.setsockopt(socket.SOL_SOCKET, socket.SO_LINGER, struct.pack('hh', 1, 0)); q.close(); return
        t = X.wrap_socket(q, server_side=True); LOOK['ok'] += 1; t.recv(65536); o = '<title>열림</title>ok'.encode(); t.sendall(b'HTTP/1.1 200 OK\r\nContent-Type: text/html; charset=utf-8\r\nContent-Length: %d\r\nConnection: close\r\n\r\n' % len(o) + o); t.close()
    except OSError: LOOK['tls'] = LOOK.get('tls', 0) + 1
def loop():
    while True: q, _ = L.accept(); threading.Thread(target=one, args=(q,), daemon=True).start()
threading.Thread(target=loop, daemon=True).start(); cur = lambda: (lambda s: s['tabs'][s['cur']])(st()); net = lambda: door('net').split('|')
def ready(**o): sh('am force-stop ' + PK); sh('run-as %s sh -c "rm -f files/ways.json files/sites.json"' % PK); fresh(**o); wait(lambda: door('booting') == 'false', 20); time.sleep(.6)
arrived = lambda: LOOK['ok'] + LOOK.get('tls', 0)       # 시험 인증서라 엔진이 인증서에서 멈추면, 거기까지 간 것이 곧 우회가 된 것
if part('way'):
    ready(); ok(net()[0] == '0', '고르기 전에는 아무것도 돌지 않음'); door('load', U); ok(wait(lambda: ui('우회해서 열기'), 15), '끊기면 우회를 권함'); shot('net_cut'); n = LOOK['cuts']; ok(n > 0 and arrived() == 0 and net()[0] == '0', '누르기 전에는 켜지지 않음', (LOOK, net())); hit('우회해서 열기'); ok(wait(lambda: arrived() > 0, 20), '우회해서 사이트까지 감', (LOOK, net())); ok(wait(lambda: any('=' + w in net()[3] for w in ('split', 'record', 'many', 'disorder', 'oob')), 8), '통한 방법', net()); time.sleep(1.5); shot('net_open'); print('   화면:', cur()['t'], cur()['u'][:40])
    a = arrived(); n = LOOK['cuts']; sh('am force-stop ' + PK); start(); time.sleep(5); wait(lambda: door('booting') == 'false', 20); door('load', U + 'again'); ok(wait(lambda: arrived() > a, 20) and LOOK['cuts'] == n, '다시 켜도 기억', (LOOK, net()))
if part('start'):
    ready(net_dns='own', net_dnsown='https://127.0.0.1:1/x'); LOOK.update(on=False, ok=0, tls=0); bad = 0
    for i in range(6): sh('am force-stop ' + PK); time.sleep(.5); sh("am start -a android.intent.action.VIEW -d '%s' %s" % (U + 's%d' % i, PK)); time.sleep(4)
    ok(arrived() == 0, '켜자마자 연 페이지도 보통 길로 새지 않음 (여섯 번)', LOOK); LOOK['on'] = True
if part('priv'):
    ready(); LOOK.update(cuts=0, ok=0, tls=0); door('act', 'private'); time.sleep(1.2); key(111); time.sleep(.8); door('load', U);  ok(wait(lambda: ui('우회해서 열기'), 15), '개인 탭에서도 권함'); hit('우회해서 열기'); ok(wait(lambda: arrived() > 0, 20), '개인 탭에서 우회', LOOK); time.sleep(1); fs = sh('run-as com.namulabs.connet.test sh -c "cat files/ways.json files/sites.json 2>/dev/null"'); ok('nip.io' not in fs, '남기지 않음', fs[:100])
if part('dns'):
    ready(net_dns='own', net_dnsown='https://127.0.0.1:1/x'); door('load', 'https://example.com/'); ok(wait(lambda: ui('암호화 DNS 서버가 대답하지 않습니다'), 25), 'DNS 가 안 되면 멈추고 알림', cur()['t']); shot('net_dns'); door('set', 'net.dns=cloudflare'); time.sleep(1); door('load', 'https://example.com/'); ok(wait(lambda: 'Example' in cur()['t'], 20), '서버를 바꾸면 바로 열림', (cur()['t'], net())); ok(int(net()[1]) > 0, '우리 길로 감', net()); door('set', 'net.dns=adguard'); time.sleep(1); door('load', 'https://doubleclick.net/'); ok(wait(lambda: ui('고른 DNS 서버가 이 주소를 막았습니다'), 20), '광고 이름은 막힘'); door('set', 'net.dns=off'); time.sleep(1.5); ok(net()[0] == '0', '끄면 길도 거둠', net()); door('load', 'https://example.com/?2'); ok(wait(lambda: 'Example' in cur()['t'], 20), '보통 길로')
end()
