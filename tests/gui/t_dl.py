"""내려받기: 이름 · 겹친 이름 · 멈춤/이어 받기 · 끊김 뒤 다시 · 탭을 닫아도 계속 · 빈 탭 정리 · 위험한 이름 · 웹에서 온 표시 · 비공개"""
from drv import *
import hashlib
D = os.urandom(3 << 20); cut = {'n': 1}
def big(h, slow=True):
    a = 0; r = h.headers.get('Range')
    if r: a = int(r.split('=')[1].split('-')[0])
    n = urllib.parse.parse_qs(urllib.parse.urlsplit(h.path).query).get('n', ['big.bin'])[0]; b = (open('C:/Windows/System32/where.exe', 'rb').read() if 'exe' in n else D)[a:]; h.send_response(206 if r else 200); hd = {'Content-Type': 'application/octet-stream', 'Accept-Ranges': 'bytes', 'ETag': '"v1"', 'Content-Length': len(b), 'Content-Disposition': "attachment; filename*=UTF-8''" + urllib.parse.quote(n)}
    if r: hd['Content-Range'] = 'bytes %d-%d/%d' % (a, len(D) - 1, len(D))
    for k_, v in hd.items(): h.send_header(k_, v)
    h.end_headers(); i = 0; lim = 1 << 20 if 'cut' in h.path and cut['n'] and not r else 1 << 30
    try:
        while i < len(b):
            h.wfile.write(b[i:i + 65536]); i += 65536
            if i >= lim: cut['n'] = 0; h.connection.shutdown(2); h.close_connection = True; return
            if 'fast' not in h.path: time.sleep(.05)
    except OSError: pass
s = Site({'/': ('text/html; charset=utf-8', '<title>dl</title><a id=a href="/get?fast">a</a><a id=b href="/get?n=blank.bin&fast" target=_blank>b</a>')})
import http.server as HS; G0 = s.s.RequestHandlerClass.do_GET
def do(h):
    if h.path.startswith('/get'): s.log.append((h.headers.get('Host'), h.path, dict(h.headers))); big(h)
    else: G0(h)
s.s.RequestHandlerClass.do_GET = do; s.s.handle_error = lambda *a: None
b = Browser('dl'); dd = os.path.join(b.dir, 'downloads'); b.go(s.a + '/'); L = lambda: b.cmd('t.dl')['l']; st = lambda n: next((x['st'] for x in L() if x['name'] == n), None); good = lambda n: hashlib.md5(open(os.path.join(dd, n), 'rb').read()).digest() == hashlib.md5(D).digest(); gid = lambda n: next(x['id'] for x in L() if x['name'] == n)
b.ev('a.click()', g=True); b.until(lambda: L()); ok(b.until(lambda: st('big.bin') == 'done', 15) and good('big.bin'), '받기', L()); ok(b.cur()['u'] == s.a + '/' and '받았습니다' in (b.st()['toast'] or ''), '페이지는 그대로 · 알림', b.st()['toast'])
z = os.path.join(dd, 'big.bin') + ':Zone.Identifier'; ok(open(z).read().count('ZoneId=3') == 1 if os.path.exists(z) else False, '웹에서 온 파일 표시(Zone.Identifier)')
b.ev("location.href='/get?n=big.bin'", g=True); ok(b.until(lambda: b.cur()['bars'], 5), '누르지 않은 두 번째 파일은 물어봄', b.cur()['bars']); b.cmd('t.bar', id='perm', i=1); time.sleep(.6); b.ev("location.href='/get?n=big.bin&2'", g=True); time.sleep(.6); N = sorted(x['name'] for x in L()); ok(N == ['big (1).bin', 'big (2).bin', 'big.bin'], '같은 이름을 함께 받아도 겹치지 않음', N)
b.cmd('t.dlact', id=gid('big (1).bin'), a='pause'); time.sleep(.5); g = next(x['got'] for x in L() if x['name'] == 'big (1).bin'); time.sleep(1); ok(st('big (1).bin') == 'pause' and g == next(x['got'] for x in L() if x['name'] == 'big (1).bin'), '멈춤', g); b.cmd('t.dlact', id=gid('big (1).bin'), a='resume'); ok(b.until(lambda: st('big (1).bin') == 'done' and st('big (2).bin') == 'done', 15) and good('big (1).bin') and good('big (2).bin'), '이어 받기')
b.ev("location.href='/get?n=cut.bin&cut'", g=True); b.until(lambda: st('cut.bin') in ('fail', 'done'), 15); x = st('cut.bin'); print('끊긴 뒤', x, [y['line'] for y in L()][:1])
if x == 'fail': b.cmd('t.dlact', id=gid('cut.bin'), a='resume')
ok(b.until(lambda: st('cut.bin') == 'done', 15) and good('cut.bin'), '연결이 끊긴 파일 이어 받기', L()[0]['line'])
n = len(b.st()['tabs']); b.ev('b.click()', g=True); ok(b.until(lambda: st('blank.bin') == 'done', 15), '새 탭 링크로 받기'); time.sleep(.6); ok(len(b.st()['tabs']) == n and b.cur()['u'] == s.a + '/', '받기만 한 빈 탭은 닫힘', [t['u'] for t in b.st()['tabs']])
b.cmd('open', urls=[s.a + '/']); time.sleep(1); i = b.cur()['id']; b.ev("location.href='/get?n=closed.bin'", g=True); b.until(lambda: st('closed.bin')); b.cmd('close', tab=i); ok(b.until(lambda: st('closed.bin') == 'done', 15) and good('closed.bin'), '탭을 닫아도 계속 받음', st('closed.bin'))
b.ev("location.href='/get?fast&n=%s'" % urllib.parse.quote('사진\u202egpj.exe'), g=True); b.until(lambda: any('gpj' in x['name'] and x['st'] == 'done' for x in L())); x = next(x for x in L() if 'gpj' in x['name']); ok('\u202e' not in x['name'] and x['name'].endswith('.exe') and x['exe'], '글자 방향을 속인 이름', ascii(x['name']))
b.ev("location.href='/get?n=stop.bin'", g=True); b.until(lambda: st('stop.bin')); b.cmd('t.dlact', id=gid('stop.bin'), a='cancel'); time.sleep(.6); ok(st('stop.bin') == 'cancel' and not os.path.exists(dd + '/stop.bin') and not [f for f in os.listdir(dd) if f.endswith('.crdownload')], '취소하면 조각도 지움', os.listdir(dd)); b.cmd('t.dlact', id=gid('stop.bin'), a='retry'); ok(b.until(lambda: st('stop.bin') == 'done', 15) and good('stop.bin') and b.cur()['u'] == s.a + '/', '다시 받기', (st('stop.bin'), b.cur()['u']))
print('exit', b.quit()); b = Browser('dl', fresh=False); ok(st('big.bin') == 'done' and len(L()) == 8, '다시 켜도 목록이 남음', len(L())); b.go('now://downloads'); b.until(lambda: b.ev("document.querySelectorAll('.it').length") == 8); b.cmd('t.size', w=1000, h=760); time.sleep(.5); b.shot('dl.png'); print('exit', b.quit(), OK); sys.exit(OK[1])
