"""엔진의 기본 화면이 나오지 않는지: alert · confirm · prompt · beforeunload · 오류 페이지 · 인증서 · PDF · 끌어다 놓기 · 설정값"""
from drv import *
import ssl, subprocess
H = 'text/html; charset=utf-8'; PDF = b'%PDF-1.4\n1 0 obj<</Type/Catalog/Pages 2 0 R>>endobj\n2 0 obj<</Type/Pages/Kids[3 0 R]/Count 1>>endobj\n3 0 obj<</Type/Page/Parent 2 0 R/MediaBox[0 0 300 200]>>endobj\ntrailer<</Root 1 0 R>>\n'
s = Site({'/': (H, '<title>말</title><body style="height:600px"><textarea id=t style="width:300px;height:100px"></textarea><script>window.got="";ondragover=e=>e.preventDefault();ondrop=e=>{e.preventDefault();got=(e.dataTransfer.files[0]||{}).name||e.dataTransfer.getData("text")}</script>'), '/p.pdf': ('application/pdf', PDF)})
b = Browser('surf', opts={'style': 'connet', 'style.picked': True}); b.cmd('t.size', w=1100, h=720); b.go(s.a + '/'); A = lambda **k_: b.cmd('t.ask', **k_)
b.ev("setTimeout(()=>{alert('안녕하세요\\n두 줄');window.r1='done'},10)"); ok(b.until(lambda: A()['vis'], 5) and A()['host'] == '127.0.0.1' and '두 줄' in A()['text'], 'alert 는 우리 상자로', A()); b.shot('s_alert.png'); A(do='ok'); ok(b.until(lambda: b.ev('window.r1') == 'done', 5), 'alert 뒤에 이어짐')
b.ev("setTimeout(()=>{window.r2=confirm('지울까요?')},10)"); b.until(lambda: A()['vis'], 5); A(do='no'); ok(b.until(lambda: b.ev('window.r2') is False, 5), 'confirm 취소'); b.ev("setTimeout(()=>{window.r3=prompt('이름은?','홍')},10)"); b.until(lambda: A()['vis'], 5); b.shot('s_prompt.png'); A(**{'do': 'ok', 'in': '길동'}); ok(b.until(lambda: b.ev('window.r3') == '길동', 5), 'prompt 답', b.ev('window.r3'))
b.ev("setTimeout(()=>{alert('또');window.r4=1},10)"); b.until(lambda: A()['vis'], 5); A(do='mute'); A(do='ok'); b.ev("setTimeout(()=>{alert('계속');window.r5=1},10)"); ok(b.until(lambda: b.ev('window.r5') == 1, 5) and not A()['vis'], '더 묻지 못하게 하기')
f = os.path.join(TMP, 'drop.txt'); open(f, 'w').write('x'); b.cmd('t.drop', file=f, x=500, y=400); ok(b.until(lambda: b.ev('got') == 'drop.txt', 4), '파일을 페이지에 끌어다 놓기', b.ev('got')); b.cmd('t.drop', s='끌어온 글', x=500, y=400); ok(b.until(lambda: b.ev('got') == '끌어온 글', 4), '글을 끌어다 놓기', b.ev('got'))
b.cmd('t.pmouse', ev='move down up', x=100, y=50); time.sleep(.4); w = b.cmd('t.chars', s='가나 abc')['r']; ok(b.until(lambda: b.ev('t.value') == '가나 abc', 4), '페이지 글상자에 초점이 가고 글자가 들어감', (w, b.ev('t.value')))
s2 = Site({'/': (H, 'x')}); dead = s2.port; s2.s.shutdown(); s2.s.server_close(); b.go('http://127.0.0.1:%d/' % dead); ok(b.until(lambda: b.cur()['notice'] == 'error', 8), '연결 못 함: 우리 화면', b.cur()['err']); b.shot('s_error.png'); b.go('http://no-such-host.invalid/'); ok(b.until(lambda: b.cur()['notice'] in ('error', 'https'), 10), '없는 주소: 우리 화면', b.cur()['notice'])
k_ = os.path.join(TMP, 'k.pem'); subprocess.run(['openssl', 'req', '-x509', '-newkey', 'rsa:2048', '-nodes', '-keyout', k_, '-out', k_ + '.crt', '-days', '2', '-subj', '/CN=other.test'], capture_output=True, env=dict(os.environ, MSYS_NO_PATHCONV='1'))
if os.path.exists(k_ + '.crt'):
    s3 = Site({'/': (H, '<title>self</title>self')}); c = ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER); c.load_cert_chain(k_ + '.crt', k_); s3.s.socket = c.wrap_socket(s3.s.socket, server_side=True); s3.s.handle_error = lambda *a: None; u3 = 'https://127.0.0.1:%d/' % s3.port
    b.go(u3); ok(b.until(lambda: b.cur()['notice'] == 'error', 8) and b.cur()['cert'], '잘못된 인증서: 열지 않고 우리 화면', b.cur()['cert']); b.shot('s_cert.png'); ok(not s3.hits('/'), '인증서가 틀리면 요청도 가지 않음'); n = 2 if len(b.cur()['past']) else 1; b.cmd('t.notice', i=n); ok(b.until(lambda: b.cur()['t'] == 'self', 8), '내 네트워크 기기는 직접 골라 열 수 있음', b.cur()['notice'])
else: print('openssl 이 없어 인증서는 확인하지 못함')
b.go(s.a + '/p.pdf'); time.sleep(1.5); b.shot('s_pdf.png'); ok(b.cur()['u'].endswith('p.pdf') and not b.cur()['notice'], 'PDF 열기')
print('exit', b.quit(), OK); sys.exit(OK[1])
