"""만들어 두고 확인하지 못했던 기능: 쪽지 · 프로필 · 컨테이너 · 암호 파일(동기화) · 작은 창 · 읽어 주기 · QR · PDF · 어둡게 · 읽기 모드"""
from drv import *
from PIL import Image
import re, zlib
H = 'text/html; charset=utf-8'
def jar(h): c = h.headers.get('Cookie') or ''; return 200, {'Content-Type': H, 'Set-Cookie': 'who=x%d; Path=/' % len(s.log)}, '<title>jar</title><p id=c>%s</p>' % c
VID = '''<title>vid</title><canvas id=c width=320 height=180></canvas><video id=v muted autoplay playsinline></video><script>const x=c.getContext('2d');let i=0;setInterval(()=>{x.fillStyle='hsl('+(i++*9%360)+' 80%% 50%%)';x.fillRect(0,0,320,180)},50);v.srcObject=c.captureStream(20);v.play()</script>'''.replace('%%', '%')
TXT = '<title>글 하나</title><article><h1>제목입니다</h1>' + ''.join('<p>%d번째 문단입니다. 소리 내어 읽을 글이 여기에 있습니다. 둘째 문장도 있습니다.</p>' % i for i in range(1, 30)) + '</article>'
s = Site({'/jar': jar, '/v': (H, VID), '/t': (H, TXT), '/m': (H, '<title>m</title>x')})
b = Browser('feat', opts={'style': 'connet', 'style.picked': True}); b.cmd('t.size', w=1100, h=720); E = lambda j, **a: b.ev(j, **a); act = lambda i: b.cmd('act', id=i); dl = os.path.join(b.dir, 'downloads')
def nav(u_, t): b.go(u_); b.until(lambda: E('document.title') == t and b.cmd('t.mine', js='typeof __hn')['r'] == 'object', 10); time.sleep(.3)
# 쪽지
nav(s.a + '/t', '글 하나'); b.cmd('t.side', p='notes'); time.sleep(.5); r = b.cmd('t.note', s='첫 줄 메모\r\n둘째 줄'); ok(r['l'] == [s.a + '/t 첫 줄 메모\r\n둘째 줄'] or r['l'] == [s.a + '/t 첫 줄 메모\n둘째 줄'], '이 페이지의 쪽지', r['l']); b.shot('fe_note.png'); nav(s.a + '/m', 'm'); ok(b.until(lambda: b.cmd('t.note')['r'] == '', 3) is not None or b.cmd('t.note')['r'] == '', '다른 페이지에서는 빈 쪽지', b.cmd('t.note')['r']); nav(s.a + '/t', '글 하나'); ok(b.until(lambda: '둘째 줄' in b.cmd('t.note')['r'], 4), '돌아오면 다시 보임', b.cmd('t.note')['r']); b.cmd('t.side', p='notes'); act('side')
# PDF
act('pdf'); f = os.path.join(dl, '글 하나.pdf'); ok(b.until(lambda: os.path.exists(f) and os.path.getsize(f) > 3000, 15), 'PDF 로 저장', os.listdir(dl) if os.path.isdir(dl) else ''); time.sleep(.5); d = open(f, 'rb').read() if os.path.exists(f) else b''; ok(d[:5] == b'%PDF-' and b'%%EOF' in d[-1200:] and len(re.findall(rb'/Type\s*/Page\b', d)) >= 1, '온전한 PDF', (len(d), b.st()['toast']))
# QR: 그림을 직접 풀어 봄 (오류 정정 값까지 맞는지)
def qr(path):
    im = Image.open(path).convert('L'); w = im.width; px = next(p for p in range(2, 40) if w % p == 0 and (w // p - 8 - 17) % 4 == 0 and all(im.getpixel((4 * p + p // 2 + i * p, 4 * p + p // 2)) < 128 for i in range(7)) and im.getpixel((4 * p + p // 2 + 7 * p, 4 * p + p // 2)) > 128); n = w // px - 8; g = [[im.getpixel(((x + 4) * px + px // 2, (y + 4) * px + px // 2)) < 128 for x in range(n)] for y in range(n)]; v = (n - 17) // 4
    fm = 0
    for i in [(0, 8), (1, 8), (2, 8), (3, 8), (4, 8), (5, 8), (7, 8), (8, 8), (8, 7), (8, 5), (8, 4), (8, 3), (8, 2), (8, 1), (8, 0)]: fm = fm << 1 | g[i[1]][i[0]]
    fm ^= 0x5412; assert fm >> 13 == 0, 'EC level'; mk = fm >> 10 & 7; F = [[False] * n for _ in range(n)]
    def box(x0, y0, x1, y1):
        for y in range(max(0, y0), min(n, y1)):
            for x in range(max(0, x0), min(n, x1)): F[y][x] = True
    box(0, 0, 9, 9); box(n - 8, 0, n, 9); box(0, n - 8, 9, n); box(6, 0, 7, n); box(0, 6, n, 7)
    A = {1: [], 2: [6, 18], 3: [6, 22], 4: [6, 26], 5: [6, 30], 6: [6, 34], 7: [6, 22, 38], 8: [6, 24, 42], 9: [6, 26, 46], 10: [6, 28, 50]}[v]
    for a in A:
        for c in A:
            if not (a == 6 and c in (6, n - 7) or c == 6 and a == n - 7): box(a - 2, c - 2, a + 3, c + 3)
    if v >= 7: box(n - 11, 0, n - 8, 6); box(0, n - 11, 6, n - 8)
    K = [lambda x, y: (x + y) % 2, lambda x, y: y % 2, lambda x, y: x % 3, lambda x, y: (x + y) % 3, lambda x, y: (x // 3 + y // 2) % 2, lambda x, y: x * y % 2 + x * y % 3, lambda x, y: (x * y % 2 + x * y % 3) % 2, lambda x, y: ((x + y) % 2 + x * y % 3) % 2][mk]; bits = []; x = n - 1; up = True
    while x > 0:
        if x == 6: x -= 1
        for i in range(n):
            y = n - 1 - i if up else i
            for q in (x, x - 1):
                if not F[y][q]: bits.append(g[y][q] ^ (K(q, y) == 0))
        x -= 2; up = not up
    cw = [int(''.join('1' if t else '0' for t in bits[i:i + 8]), 2) for i in range(0, len(bits) // 8 * 8, 8)]; ec, blocks = {1: (10, [16]), 2: (16, [28]), 3: (26, [44]), 4: (18, [32] * 2), 5: (24, [43] * 2), 6: (16, [27] * 4), 7: (18, [31] * 4), 8: (22, [38] * 2 + [39] * 2)}[v]; D = [[] for _ in blocks]; p = 0
    for j in range(max(blocks)):
        for i, l in enumerate(blocks):
            if j < l: D[i].append(cw[p]); p += 1
    for j in range(ec):
        for i in range(len(blocks)): D[i].append(cw[p]); p += 1
    ex = [1]
    for _ in range(254): t = ex[-1] << 1; ex.append(t ^ 0x11D if t > 255 else t)
    for blk in D:
        for z in range(ec): assert __import__('functools').reduce(lambda a, c: (0 if a == 0 else ex[(ex.index(a) + z) % 255]) ^ c, blk, 0) == 0, 'syndrome'
    m = ''.join('%08d' % int(bin(c)[2:]) for i, l in enumerate(blocks) for c in D[i][:l]); assert m[:4] == '0100'; ln = int(m[4:12], 2); return bytes(int(m[12 + i * 8:20 + i * 8], 2) for i in range(ln)).decode()
for path in ('/t', '/t?' + 'q=' + 'abc123' * 12):
    nav(s.a + path, '글 하나'); act('qr'); time.sleep(.6)
    try: r = qr(os.path.join(dl, 'qr.png'))
    except Exception as e: r = repr(e)
    ok(r == s.a + path, 'QR 을 풀면 이 페이지 주소', r)
# 읽어 주기 (시험에서는 소리 크기 0)
nav(s.a + '/t', '글 하나'); b.cmd('t.mine', js="const U0=SpeechSynthesisUtterance;globalThis.uu=[];globalThis.SpeechSynthesisUtterance=class extends U0{constructor(t){super(t);this.volume=0;this.rate=4;uu.push(this);this.onend=()=>{globalThis.ended=(globalThis.ended||0)+1};this.onerror=e=>{globalThis.uerr=e.error}}};1"); vo = b.cmd('t.mine', js="new Promise(r=>{const f=()=>speechSynthesis.getVoices().filter(v=>/^ko/.test(v.lang)).length;if(f())r(f());else{speechSynthesis.onvoiceschanged=()=>r(f());setTimeout(()=>r(f()),3000)}})")['r']; act('speak'); ok(b.until(lambda: b.cmd('t.mine', js='speechSynthesis.speaking')['r'], 6), '읽기 시작', (vo, b.st()['toast'])); r = b.until(lambda: b.cmd('t.mine', js='globalThis.ended')['r'], 25); ok(r, '문장을 끝까지 읽고 다음으로', b.cmd('t.mine', js="JSON.stringify([uu.length,uu[0].text,uu[0].lang,globalThis.ended,globalThis.uerr])")['r']); act('speak'); ok(b.until(lambda: b.cmd('t.mine', js='!speechSynthesis.speaking')['r'], 4), '한 번 더 누르면 멈춤', b.st()['toast'])
# 읽기 모드 · 어둡게
act('reader'); time.sleep(1.2); b.shot('fe_reader.png'); act('reader'); time.sleep(.5); act('darkpage'); time.sleep(1.5); b.shot('fe_dark.png'); im = Image.open(os.path.join(TMP, 'fe_dark.png')).convert('L'); ok(im.getpixel((900, 300)) < 90, '이 사이트 어둡게', im.getpixel((900, 300))); act('darkpage')
# 작은 창
nav(s.a + '/v', 'vid'); b.until(lambda: E('v.readyState') > 1, 6); FL = lambda: b.cmd('t.float', wait=1)['l']; act('pip'); ok(b.until(lambda: len(FL()) == 1, 6), '영상 작은 창', b.st()['toast']); act('pip'); ok(b.until(lambda: not FL(), 5), '작은 창 닫기'); E('v.disablePictureInPicture=true'); act('pip'); ok(b.until(lambda: '막아' in (b.st()['toast'] or ''), 5) and not FL(), '사이트가 막아 두면 띄우지 않음'); nav(s.a + '/t', '글 하나'); act('pip'); ok(b.until(lambda: '영상이 없습니다' in (b.st()['toast'] or ''), 4), '영상이 없으면 말해 줌')
# 컨테이너 · 프로필
b.cmd('bookmark', url=s.a + '/m', title='표시')
b.go('now://profiles'); b.until(lambda: E('cur') == 'profiles'); E("call('prof','box+','p0','일','#3B82F6')"); me = E("call('profiles').then(d=>d.me)"); E("call('prof','box+',%s,'집','#E2703A')" % json.dumps(me)); bx = E("call('profiles').then(d=>d.l.find(p=>p.id===d.me).boxes)"); ok(bx and any(x['n'] == '집' for x in bx), '컨테이너 만들기', bx); bid = next(x['id'] for x in bx if x['n'] == '집'); b.until(lambda: '집' in E("document.getElementById('main').innerText"), 3); b.shot('fe_prof.png')
nav(s.a + '/jar', 'jar'); c1 = E('document.cookie'); b.cmd('open', urls=[s.a + '/jar'], container=bid); b.until(lambda: b.cur()['box'] == bid and E('document.title') == 'jar', 10); c2 = E('c.textContent'); ok(b.cur()['box'] == bid and c2 == '' and c1 and E('document.cookie') != c1, '컨테이너마다 쿠키가 따로', (c1, c2, E('document.cookie'))); c3 = E('document.cookie'); b.shot('fe_box.png')
b.go('now://profiles'); b.until(lambda: E('cur') == 'profiles'); E("call('prof','new','회사')"); pr = E("call('profiles').then(d=>d.l)"); p2 = next((x['id'] for x in pr if x['n'] == '회사'), None); ok(p2, '프로필 만들기', pr); E("call('prof','open',%s)" % json.dumps(p2)); ok(b.until(lambda: any(w['p'] == p2 for w in b.cmd('t.wins')['l']), 8), '프로필 창 열기', b.cmd('t.wins')['l']); wi = next(i for i, w in enumerate(b.cmd('t.wins')['l']) if w['p'] == p2); time.sleep(.5); b.cmd('go', url=s.a + '/jar'); r = b.until(lambda: b.ev('document.title', win=wi) == 'jar' and b.ev("c.textContent+'|'", win=wi), 10); ok(r == '|', '프로필마다 쿠키가 따로', r); ok(b.cmd('t.marks', win=wi)['n'] == 0, '새 프로필은 북마크가 빔')
# 암호 파일
b.cmd('t.set', k='tab.wheel', v=False); w0 = next(i for i, w in enumerate(b.cmd('t.wins')['l']) if w['p'] == me); t_ = b.cmd('t.state', win=w0); b.cmd('t.eval', win=w0, js='1'); b.cmd('open', urls=['now://sync']); time.sleep(1)
wn = w0; r = b.ev("call('sync.export','짧음').catch(e=>e.message)", win=wn); ok('8자' in str(r), '짧은 비밀번호는 거절', r); r = b.ev("call('sync.export','긴 비밀번호 1234')", win=wn); f = os.path.join(dl, 'browser.cnsync'); d = open(f, 'rb').read() if os.path.exists(f) else b''; ok(len(d) > 100 and s.a.encode() not in d and b'tab.wheel' not in d, '암호 파일로 내보내기 (내용이 보이지 않음)', (r, len(d))); b.cmd('t.file', s=f); r = b.ev("call('sync.import','틀린 비밀번호').catch(e=>e.message)", win=wn); ok('틀렸' in str(r), '틀린 비밀번호', r); b.shot('fe_sync.png'); print('exit', b.quit())
q = Browser('feat2'); q.go('now://sync'); q.until(lambda: q.ev('cur') == 'sync'); q.cmd('t.file', s=f); r = q.ev("call('sync.import','긴 비밀번호 1234').catch(e=>e.message)"); mk = q.cmd('t.marks'); ok(r and q.cmd('get', key='tab.wheel').get('value') is False and s.a + '/m' in mk['urls'], '다른 곳에서 가져오기: 설정과 북마크', (r, mk)); print('exit', q.quit(), OK); sys.exit(OK[1])
