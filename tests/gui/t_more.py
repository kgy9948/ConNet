"""자주 만나는 자리 2: 끊긴 내려받기 · 엔진이 죽을 때, 막대 단추, 뒤에서 열기, 제스처와 웹 앱, 쪽지, 주소와 새로 고침, 사이트 크기, 설정 찾기, 옆 칸 탭, 기록, 팝업 창"""
from win import *
import subprocess
H = 'text/html; charset=utf-8'; pg = lambda t, b='': (H, '<!doctype html><title>%s</title><h1>%s</h1>%s' % (t, t, b)); GO = threading.Event()
def dl(size, rate, name, cut=None):
    def f(h):
        h.send_response(200); [h.send_header(*z) for z in (('Content-Type', 'application/octet-stream'), ('Content-Disposition', 'attachment; filename="%s"' % name), ('Content-Length', str(size)))]; h.end_headers(); n = 0
        try:
            while n < size:
                k_ = min(rate // 10, size - n); h.wfile.write(b'x' * k_); n += k_; time.sleep(.1)
                if cut and n >= cut: h.connection.shutdown(2); break
        except OSError: pass
        h.close_connection = True; raise OSError
    return f
def drip(sec):
    def f(h):
        h.send_response(200); h.send_header('Content-Type', H); h.send_header('Connection', 'close'); h.end_headers(); t = time.time()
        try:
            h.wfile.write(b'<!doctype html><title>slow</title><h1>slow</h1>' + b' ' * 2000); h.wfile.flush()
            while time.time() - t < sec and not GO.is_set(): time.sleep(.2); h.wfile.write(b' '); h.wfile.flush()
        except OSError: pass
        h.close_connection = True; raise OSError
    return f
def never(h): GO.wait(60); return 200, {'Content-Type': H}, 'late'
P = {'/p%d' % i: pg('P%d' % i) for i in range(12)}; P.update({'/two': dl(2_000_000, 1_500_000, 'two.bin', 600_000), '/big': dl(80_000_000, 900_000, 'big.bin'), '/d': pg('D', '<a id=f href=/two>f</a><a id=g href=/big>g</a>'), '/never': never, '/drip': drip(6),
  '/spa': pg('SPA', '<a id=n href=# onclick="history.pushState({},\'\',\'/watch?v=\'+(window.k=(window.k||1)+1));document.title=\'video \'+k;return false">n</a>'), '/map': pg('MAP', '<canvas id=c width=900 height=400 style="background:#cde"></canvas><script>c.oncontextmenu=e=>e.preventDefault();window.n=0;c.onmousemove=e=>{if(e.buttons&2)n++}</script>'),
  '/pop': pg('POP', '<button id=a style="width:200px;height:60px" onclick="window.open(\'/in\',\'x\',\'width=420,height=320\')">small</button>'), '/in': pg('IN', '<button id=b style="width:200px;height:60px" onclick="window.open(\'/p3\')">tab</button>')})
s = Site(P); part = sys.argv[1] if len(sys.argv) > 1 else 'all'; T = lambda: b.cur()['t']; TT = lambda: [t['t'] for t in b.st()['tabs']]; L = lambda: b.cmd('t.dl')['l']
def pane(): return [z for z in kids(mains(b)[0]) if u.IsWindowVisible(z) and rect(z)[2] > 900 and rect(z)[3] > 400][-1]
if part in ('all', 'dl'):
    b = Browser('more_dl', opts={'dl.panel': False}); b.cmd('t.size', w=1280, h=800); b.go(s.a + '/d'); b.ev('f.click()', g=True); ok(b.until(lambda: L() and L()[0]['st'] == 'fail', 40), '자꾸 끊기는 받기는 실패로 끝남', [(d['name'], d['st'], d['line']) for d in L()]); ok(len(L()) == 1, '줄은 하나뿐', len(L())); ok(b.cmd('status').get('downloads', 0) == 0, '받는 중인 것 없음')
    b.ev('g.click()', g=True); time.sleep(1.8); ok(not b.cur()['notice'] and b.cur()['u'].endswith('/d'), '두 번째 받기를 물어보는 동안 페이지가 오류로 바뀌지 않음', (b.cur()['notice'], [z['t'] for z in b.cur()['bars']])); b.cur()['bars'] and b.cmd('t.bar', id='perm', i=1); b.until(lambda: L()[0]['name'] == 'big.bin' and L()[0]['got'] > 0); bar = [z for z in kids(mains(b)[0]) if u.IsWindowVisible(z) and rect(z)[3] == 42 and rect(z)[2] > 1000][0]; bad = 0; X = None
    for x in range(1190, 1230, 4):
        v0 = b.cmd('t.rects')['page'][2]; post(bar, 0x201, 1, x, 21); post(bar, 0x202, 0, x, 21); time.sleep(.3)
        if b.cmd('t.rects')['page'][2] != v0: X = x; break
    for i in range(50):
        v0 = b.cmd('t.rects')['page'][2]; post(bar, 0x201, 1, X, 21); time.sleep(.12); post(bar, 0x202, 0, X, 21); time.sleep(.16 + i % 5 * .03); bad += b.cmd('t.rects')['page'][2] == v0
    ok(X and bad == 0, '받는 중에도 막대 단추를 놓치지 않음 (50번)', bad)
    pr = [z for z in b.cmd('t.procs')['l'] if z['k'] == 'Browser']; subprocess.run(['taskkill', '/PID', str(int(pr[0]['pid'])), '/F'], capture_output=True); ok(b.until(lambda: L()[0]['st'] == 'fail', 15), '엔진이 죽으면 받던 것은 끊김으로', L()[0]['line']); time.sleep(2); ok(b.st()['tabs'][0]['u'].endswith('/d'), '탭은 보던 페이지로 돌아옴', b.st()['tabs'][0]['u']); b.quit()
if part in ('all', 'page'):
    b = Browser('more_page', opts={'path.on': False, 'gesture.on': True}); b.cmd('t.size', w=1280, h=800); b.go(s.a + '/p0'); b.cmd('open', urls=[s.a + '/p1'], background=True); ok(b.until(lambda: next(t for t in b.st()['tabs'] if t['u'].endswith('/p1'))['t'] == 'P1', 6), '뒤에서 연 탭도 바로 읽음', TT())
    b.go(s.a + '/spa')
    for i in range(3): b.ev('n.click()', g=True); time.sleep(1.5)
    b.cmd('t.side', p='history'); time.sleep(.4); hs = [r['t'] for r in b.cmd('t.sidemap')['l']]; ok(sum('video' in x for x in hs) == 3, '방문 경로를 꺼도 주소만 바뀌는 이동이 기록에 남음', hs)
    b.cmd('t.set', k='side.items', v='bookmarks tabs notes'); b.cmd('t.side', p='tabs'); time.sleep(.3); b.cmd('open', urls=[s.a + '/p2'], background=True); b.until(lambda: 'P2' in TT()); time.sleep(.6); ok([r['t'] for r in b.cmd('t.sidemap')['l']] == TT(), '옆 칸의 탭 목록이 따라옴', [r['t'] for r in b.cmd('t.sidemap')['l']]); b.cmd('close', tab=next(t['id'] for t in b.st()['tabs'] if t['t'] == 'P2')); time.sleep(.6); ok([r['t'] for r in b.cmd('t.sidemap')['l']] == TT(), '닫은 탭도 빠짐')
    # 쪽지
    b.go(s.a + '/p3'); b.cmd('t.side', p='notes'); time.sleep(.3); b.cmd('go', url=s.a + '/drip'); time.sleep(.6); b.cmd('t.note', s='쓰기 시작한 쪽지'); time.sleep(.3); b.until(lambda: not b.cur()['load'], 12); time.sleep(.8); r = b.cmd('t.note'); ok(r['r'] == '쓰기 시작한 쪽지' and len(r['l']) == 1, '페이지가 다 열려도 쓰던 쪽지가 갈라지지 않음', r)
    b.cmd('act', id='side')
    # 제스처
    def drag():
        z = pane(); post(z, 0x200, 0, 300, 200); time.sleep(.05); post(z, 0x204, 2, 300, 200); time.sleep(.05)
        for y in range(200, 340, 10): post(z, 0x200, 2, 300, y); time.sleep(.01)
        for x in range(300, 460, 10): post(z, 0x200, 2, x, 340); time.sleep(.01)
        post(z, 0x205, 0, 460, 340); time.sleep(1)
    b.cmd('open', urls=[s.a + '/map']); b.until(lambda: T() == 'MAP' and not b.cur()['load']); time.sleep(.5); drag(); ok(T() == 'MAP' and b.ev('n') > 5, '오른쪽 단추를 스스로 쓰는 페이지: 제스처가 끼어들지 않음', (T(), b.ev('n')))
    b.cmd('open', urls=[s.a + '/p5']); b.until(lambda: T() == 'P5' and not b.cur()['load']); time.sleep(.5); b.cmd('t.site', site='127.0.0.1', k='gesture', v='off'); b.go(s.a + '/p5'); time.sleep(.5); drag(); ok(T() == 'P5', '이 사이트에서 끔'); b.cmd('t.site', site='127.0.0.1', k='gesture', v=None); b.go(s.a + '/p6'); time.sleep(.5); drag(); ok(T() != 'P6', '보통 페이지에서는 그대로 듣음 (↓→ 탭 닫기)', TT())
    # 주소 · 새로 고침
    b.go(s.a + '/p7'); b.cmd('go', url=s.b + '/never'); time.sleep(1); r = b.cmd('t.aim'); ok('/never' in r['shown'] and 'never' in r['title'], '대답을 기다리는 동안 가려는 주소를 보여 줌', r); b.shot('more_aim.png'); b.cmd('t.key', k='Escape'); b.cmd('t.aim', stop=True); time.sleep(.5); r = b.cmd('t.aim'); ok('/never' in r['shown'], '멈춰도 남음', r); n = len(s.hits('/never')); b.cmd('reload'); time.sleep(1.2); ok(len(s.hits('/never')) == n + 1, '새로 고침은 그 주소로 다시', len(s.hits('/never')) - n); b.cmd('t.aim', stop=True); b.go(s.a + '/p8'); ok(b.cmd('t.aim')['shown'].endswith('/p8'), '열리면 진짜 주소')
    b.cmd('open', urls=[s.b + '/never']); time.sleep(1.5); b.cmd('t.aim', stop=True); time.sleep(.4); n = len(s.hits('/never')); b.cmd('reload'); time.sleep(1.2); ok(len(s.hits('/never')) == n + 1, '새 탭에서도 새로 고침이 됨', len(s.hits('/never')) - n); b.cmd('t.aim', stop=True)
    # 사이트 크기
    b.go(s.a + '/p1'); b.cmd('t.key', k='Ctrl+Oemplus'); b.cmd('t.key', k='Ctrl+Oemplus'); time.sleep(.4); z = b.ev('devicePixelRatio'); b.cmd('open', urls=[s.a + '/drip']); b.until(lambda: b.cur()['load'] and b.ev('document.title') == 'slow', 8); ok(b.cur()['load'] and b.ev('devicePixelRatio') == z > 1, '느린 페이지도 처음부터 그 사이트의 크기', (z, b.ev('devicePixelRatio'))); b.cmd('go', url=s.b + '/drip'); b.until(lambda: b.cur()['load'] and 'localhost' in (b.ev('location.host') or ''), 8); time.sleep(.3); ok(b.cur()['load'] and b.ev('devicePixelRatio') == 1, '다음 사이트에 묻어가지 않음', b.ev('devicePixelRatio')); b.quit()
if part in ('all', 'win'):
    b = Browser('more_win'); b.cmd('t.size', w=1280, h=800); b.go(s.a + '/pop'); b.cmd('t.pmouse', ev='move down up', x=60, y=110); b.until(lambda: any(x['title'] == 'IN' for x in b.cmd('tabs')['tabs']), 10); time.sleep(.6); wi = next(i for i in range(2) if (b.cmd('t.aim', win=i)['title'] or '') == 'IN'); b.cmd('t.pmouse', win=wi, ev='move down up', x=60, y=110); b.until(lambda: any(x['title'] == 'P3' for x in b.cmd('tabs')['tabs']), 6); W_ = b.cmd('tabs')['tabs']; ok(b.st()['windows'] == 2 and sorted((x['window'], x['title']) for x in W_) == [(0, 'P3'), (0, 'POP'), (1, 'IN')], '팝업 안에서 연 새 탭은 보통 창에', [(x['window'], x['title']) for x in W_])
    b.cmd('go', url='now://settings'); time.sleep(1); F = lambda q: b.ev("(()=>{const i=document.querySelector('#nav input,input[type=search]');i.value=%s;i.dispatchEvent(new Event('input',{bubbles:true}));return 1})()" % json.dumps(q)); miss = []
    for q in ('확장', '프로필', '컨테이너', '세션', '업데이트', '작업 관리자', '기록 지우기', '캐시', '카메라', '다크', '가져오기', '개발자', '탭 위치', '배율', 'cache', 'dark'):
        F(q); time.sleep(.35); n = b.ev("document.querySelectorAll('#main a.tile,#main .row').length")
        if not n: miss.append(q)
    ok(not miss, '설정 찾기: 화면과 흔한 말도 찾음', miss); F('다크'); time.sleep(.3); b.shot('more_find.png'); F('뷁뷁'); time.sleep(.35); ok('짧은 낱말' in b.ev("document.getElementById('main').innerText"), '없으면 어떻게 찾을지 알려 줌'); b.shot('more_find0.png')
    b.cmd('open', urls=[s.a + '/p1'], private=True); time.sleep(1.5); b.cmd('t.side', p='notes'); time.sleep(.4); b.cmd('t.note', s='비밀 쪽지'); time.sleep(.6); b.shot('more_privnote.png'); r = b.cmd('t.note'); ok(b.st()['private'] and r['r'] == '비밀 쪽지' and not r['l'], '비공개 창의 쪽지는 프로필에 남지 않음', r); b.cmd('t.key', k='Ctrl+Shift+W'); time.sleep(1); f = [os.path.join(q_, z_) for q_, _, zs in os.walk(b.dir) for z_ in zs if z_ == 'notes.json']; b.quit(); ok(not any('비밀' in open(x, encoding='utf-8').read() for x in f), '파일에도 없음', f)
GO.set(); print('exit', OK); sys.exit(OK[1])
