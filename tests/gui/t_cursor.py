"""마우스 포인터: 플레이어가 숨겼다가(cursor:none) 되살릴 때 정말 다시 보이는가. 엔진 159 는 none 다음의 첫 포인터를 알려 주지 않음"""
from drv import *
HERE = os.path.dirname(os.path.abspath(__file__))
PLAY = '''<!doctype html><title>pl</title><style>body{margin:0;background:#222}#p{position:relative;width:900px;height:500px;background:#000}.ah{cursor:none}video{width:100%%;height:100%%}#l{position:absolute;left:20px;bottom:20px;color:#fff}</style>
<div id=p><video src="/clip.mp4" muted loop autoplay></video><a id=l href="#x">link link link</a></div><script>const p=document.getElementById('p');let t=0,lx=-1,ly=-1;window.hid=0;window.woke=0;const hide=()=>{p.classList.add('ah');hid++},wake=()=>{if(p.classList.contains('ah'))woke++;p.classList.remove('ah');clearTimeout(t);t=setTimeout(hide,%d)};
p.addEventListener('mousemove',e=>{if(e.clientX===lx&&e.clientY===ly)return;lx=e.clientX;ly=e.clientY;wake()});p.addEventListener('mouseleave',()=>{clearTimeout(t);hide()})</script>'''
BOX = '''<!doctype html><title>box</title><body style="margin:0"><div id=q style="width:900px;height:600px;background:#345;font:40px/60px sans-serif;color:#fff">%s</div>'''
P = {'/clip.mp4': ('video/mp4', open(os.path.join(HERE, 'clip.mp4'), 'rb').read())}; H = 'text/html; charset=utf-8'; s = Site(P)
P.update({'/p': (H, PLAY % 1500), '/q': (H, BOX % ''), '/text': (H, BOX % ('가나다라 글자 ' * 60)), '/same': (H, '<!doctype html><title>same</title><body style="margin:0"><iframe src="/p" style="border:5px solid red;margin:30px;width:950px;height:560px"></iframe>'),
  '/cross': (H, '<!doctype html><title>cross</title><body style="margin:0"><iframe src="%s/p" allow="fullscreen" style="border:5px solid red;margin:30px;width:950px;height:560px"></iframe>' % s.b),
  '/shadow': (H, '''<!doctype html><title>sh</title><body style="margin:0"><div id=h></div><script>const r=h.attachShadow({mode:'open'});r.innerHTML='<div id=q style="width:900px;height:600px;background:#345"></div>';window.q=r.getElementById('q')</script>''')})
b = Browser('cursor'); b.cmd('t.size', w=1300, h=900); E = lambda j: b.ev(j)
def mv(x=300, y=300, dx=1, dy=1, n=40, ms=25, idle=0, **k_):
    for _ in range(3):
        r = b.cmd('t.move', x=x, y=y, dx=dx, dy=dy, n=n, ms=ms, idle=idle, **k_)
        if 'cur' in r: break   # 바쁜 PC 에서 부탁이 15초를 넘기면 다시
    return r
def go(u): b.go(s.a + u); time.sleep(.8)
go('/p'); A = int(mv()['cur']); ok(A != 0, '처음: 화살표', A)
bad = eng = gap = 0; late = []
for i in range(4):
    time.sleep(1.9); r = mv(n=60); up = [t for t, c in r['l'] if c]; gap += [c for t, c in r['l'][1:]].count(0); bad += r['cur'] != A; eng += r['eng'] == 0; late.append(int(up[-1]) if up else -1)
ok(not bad, '가만히 있어 숨은 뒤 움직이면 다시 보임 (4번)', 'ms %s · 엔진은 %d번 모른 채' % (late, eng)); ok(max(late) < 500, '바로 (0.5초 안)', late)
ok(gap == 0, '되살아날 때 깜박이지 않음', gap)
b.cmd('t.snd', aud=True); mv(x=52, y=462, dx=.3, dy=.2, n=20); mv(n=20); r = mv(n=20, idle=4000); ok(r['cur'] == 0 and r['l'][0][1] and r['l'][-1][0] > 1200, '엔진이 화살표라고 해도 소리 나는 영상에서 가만히 있으면 숨음', r); r = mv(n=30); ok(0 not in [c for t, c in r['l'][1:]] and r['cur'] == A, '다시 움직이면 바로 보임', r); b.cmd('t.snd', aud=False)
time.sleep(1.9); mv(n=30); l = []; h0 = E('hid')
for i in range(12): l += [c for t, c in mv(n=(200, 60, 10)[i % 3], ms=(16, 40, 400)[i % 3], dx=(.4, 3, 1)[i % 3], dy=(.3, 2, 0)[i % 3])['l']]
h = E('hid') - h0; ok(l.count(0) <= h and l[-1] == A, '40초 동안 천천히 · 빠르게 · 띄엄띄엄 움직여도 사라지지 않음', '플레이어가 숨긴 횟수 %d, 안 보인 횟수 %d' % (h, l.count(0)))
r = mv(n=30, idle=2600); ok(r['cur'] == 0, '정말 가만히 있으면 숨음', r)
r = mv(n=4, ms=40, idle=700); ok(r['cur'] == A, '조금만 움직여도 보임', r)
r = mv(x=52, y=462, dx=.3, dy=.2, n=30); ok(r['cur'] not in (0, A), '링크 위: 손', r['cur']); HAND = r['cur']; ok(mv()['cur'] == A, '링크에서 돌아오면 화살표')
r = mv(x=430, y=22, dx=.3, dy=.2, n=30); ok(r['cur'] == HAND, "'작은 창' 단추 위: 손", r['cur']); r = mv(n=40); ok(r['cur'] == A, '단추에서 플레이어로 돌아와도 보임 (떠날 때 플레이어가 숨김)', r)
r = mv(n=40, b=1); ok(r['cur'] == A, '누른 채 움직임', r['cur'])
# 포인터 종류: none 다음에 무엇이 와도
go('/q'); mv()
for css, same in (('pointer', HAND), ('auto', A), ('text', None), ('ew-resize', None), ('nwse-resize', None), ('crosshair', None), ('not-allowed', None), ('grab', None), ('url(data:image/svg+xml;base64,PHN2ZyB4bWxucz0naHR0cDovL3d3dy53My5vcmcvMjAwMC9zdmcnIHdpZHRoPScyMCcgaGVpZ2h0PScyMCc+PC9zdmc+) 2 2, auto', A)):
    E("q.style.cursor='default';1"); mv(n=12); E("q.style.cursor=%s;1" % json.dumps(css)); w = mv(n=12)['cur']; E("q.style.cursor='default';1"); mv(n=12); E("q.style.cursor='none';1"); z = mv(n=12)['cur']; E("q.style.cursor=%s;1" % json.dumps(css)); r = mv(n=16)['cur']
    ok(z == 0 and r and (r == same if same else css == 'grab' or r == w), 'none → ' + css[:12], (z, r, w))
E("q.style.cursor='none';1"); r = mv(n=80); ok(r['cur'] == 0 and all(c == 0 for t, c in r['l'][-1:]), '늘 숨기는 페이지(게임 · 그림판)는 그대로 숨김', r); n0 = r['asked']; time.sleep(1); ok(mv(n=1)['asked'] - n0 <= 2, '멈추면 묻지 않음')
E("q.style.cursor='default';1"); mv(); E("q.style.cursor='pointer';1"); mv(); n0 = mv(n=1)['asked']; ok(mv(n=60)['asked'] == n0, '포인터가 보일 때는 페이지에 묻지 않음')
go('/text'); E("q.style.cursor='auto';1"); w = mv(y=30, dy=0)['cur']; E("q.style.cursor='default';1"); mv(y=30, dy=0); E("q.style.cursor='none';1"); mv(y=30, dy=0); E("q.style.cursor='auto';1"); r = mv(y=30, dy=0)['cur']; ok(r == w and r not in (0, A), '글자 위: 세로줄', (r, w))
go('/shadow'); mv(); E("window.q.style.cursor='none';1"); mv(); E("window.q.style.cursor='pointer';1"); r = mv()['cur']; ok(r == HAND, '섀도 DOM 안', r)
for u, what in (('/same', '같은 사이트 틀'), ('/cross', '다른 사이트 틀')):
    go(u); mv(); time.sleep(1.9); r = mv(n=60); ok(r['cur'] == A, what + ' 안의 플레이어', r)
b.cmd('t.size', w=1000, h=700); go('/p'); mv(); time.sleep(1.9); ok(mv(n=50)['cur'] == A, '창 크기를 바꾼 뒤')
E("p.onclick=()=>p.requestFullscreen();1"); b.cmd('t.pmouse', ev='move down up', x=300, y=300); b.until(lambda: E('!!document.fullscreenElement'), 6); time.sleep(.6); mv(); time.sleep(1.9); r = mv(n=50); ok(E('!!document.fullscreenElement') and r['cur'] == A, '전체 화면', (E('!!document.fullscreenElement'), r))
print('exit', b.quit(), OK); sys.exit(OK[1])
