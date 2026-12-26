"""영구적으로 신뢰한 사이트의 표시: 주황 "신뢰하는 사이트"(사람 그림), 이번만 연 것 · 비공개는 빨간 "안전하지 않음". 두 모양 · 좁은 창 · 모든 테마, 달라지면 바로 사라짐"""
import os, sys, datetime
os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = '--host-resolver-rules="MAP evil.example 127.0.0.1, MAP plain.example 127.0.0.1"'
from win import *
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); from tls import *
SHOT = '--shot' in sys.argv; PART = [x for x in sys.argv[1:] if x[0] != '-']; KEEP, OLD, ONCE = '이 사이트를 영구적으로 신뢰함', '이 페이지에서 보안 위험 띄우지 않기', '그래도 열기'; RED, ORANGE = '안전하지 않음', '신뢰하는 사이트'; PERSON, TRI = '\ue77b', None
M = lambda: b.cmd('t.mark'); warn = lambda: b.until(lambda: b.cur()['notice'] in ('risk', 'https') and b.cmd('t.risks'), 12)
def press(x): l = b.until(lambda: b.cmd('t.risks')['b'], 12) or []; assert x in l, l; b.cmd('t.notice', i=l.index(x)); time.sleep(.3)
def to(u_, t=None, new=False):
    b.cmd('open', urls=[u_]) if new else b.cmd('go', url=u_); time.sleep(.3)
    if t: return b.until(lambda: b.cur()['t'] == t and not b.cur()['notice'] and not b.cur()['load'], 12)
    b.until(lambda: b.cur()['notice'], 12)
    if b.cur()['notice'] == 'error': print('  (연결이 끊긴 순간에 걸림: 한 번 더)', b.cur()['err']); b.cmd('go', url=u_); time.sleep(.3)   # 서버가 인증서를 바꾸며 연결을 끊는 순간
    return warn()
def hue(h): import colorsys; h = h.lstrip('#'); return colorsys.rgb_to_hsv(*[int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)])[0] * 360
orange = lambda m: m['text'] == ORANGE and m['trusted'] and m['icon'] == PERSON and 18 <= hue(m['color']) <= 40; red = lambda m: m['text'] == RED and not m['trusted'] and m['icon'] != PERSON and (hue(m['color']) < 15 or hue(m['color']) > 340)
def look(): return b.cmd('t.risks')['l']
for st in [x for x in ('normal', 'connet') if not PART or x in PART]:
    c1 = cert('self'); a = Tls(c1); twin = Tls(c1); evil = Tls(cert('bad', 'DNS:evil.example')); a.pages['/fr'] = '<title>틀</title><iframe src="%s"></iframe><script>window.r=[];fetch("%s").then(()=>r.push("ok"),()=>r.push("no"))</script>' % (evil.at('evil.example', '/frame'), evil.at('evil.example', '/js'))
    b = Browser('trust_' + st, opts={'style': st}); b.cmd('t.size', w=1200, h=760); r = to(a.at()); ok(r and KEEP in r['b'] and ONCE in r['b'] and '다시 묻지 않고' in r['text'] and '인증서가 바뀌거나' in r['text'], st + ': 고를 것과 한 줄 설명', r and r['b']); ok(not M()['text'], st + ': 경고 화면에는 표시 없음'); SHOT and b.shot('trust_%s_warning.png' % st)
    press(ONCE); b.until(lambda: b.cur()['t'] == '기기' and not b.cur()['notice'] and not b.cur()['load']); m = M(); ok(red(m) and '이 사이트에 있는 동안만' in m['hint'], st + ': 이번만 열면 빨간 표시', m); SHOT and b.shot('trust_%s_once.png' % st)
    b.cmd('t.menu', open='site', click='다시 경고하기'); warn(); press(KEEP); b.until(lambda: b.cur()['t'] == '기기' and not b.cur()['notice'] and not b.cur()['load']); m = M(); ok(orange(m) and m['ratio'] >= 4.5, st + ': 영구적으로 신뢰하면 주황 표시', m); ok('믿을 수 있는 곳이 발급한' in m['hint'] and datetime.date.today().isoformat() in m['hint'], st + ': 무엇을 언제부터', m['hint']); SHOT and b.shot('trust_%s.png' % st)
    # 마우스를 올리면
    def hover(): lock = next((z for z in b.cmd('t.map')['l'] if z['k'] == 'Lock'), None) if st == 'connet' else {'x': 15, 'y': 15}; b.cmd('t.mark', hx=600, hy=10); return b.cmd('t.mark', hx=int(lock['x']), hy=int(lock['y']))['shown']
    h_ = hover(); ok(h_ == M()['hint'] and h_.startswith(ORANGE) and '부터 신뢰함' in h_, st + ': 올리면 무엇을 언제부터 신뢰했는지', h_); SHOT and b.shot('trust_%s_hint.png' % st); b.cmd('t.mark', hx=600, hy=10)
    if st == 'connet': z = next(z for z in b.cmd('t.map')['l'] if z['k'] == 'Tab'); th = b.cmd('t.mark', hx=int(z['x']), hy=int(z['y']))['shown']; b.cmd('t.mark', hx=600, hy=10)
    else: th = M()['tab']
    ok(th.split('\n').count(ORANGE) == 1 and '기기' in th, st + ': 탭에 올린 설명에도', th)
    b.cmd('t.peek', url=a.at(path='/two')); pk = b.until(lambda: b.cmd('t.peek')['t'] == 'two' and M()['peek'], 12); ok(pk == ORANGE, st + ': 미리보기 머리에도', pk); SHOT and b.shot('trust_%s_peek.png' % st); b.cmd('t.key', k='Escape'); b.until(lambda: not b.cmd('t.peek')['on'], 5)
    it = b.cmd('t.menu', open='site')['items']; ok(any('부터 영구적으로 신뢰함' in x for x in it) and any(x.startswith('다시 경고하기') for x in it) and any('신뢰하는 사이트 모두 보기' in x for x in it), st + ': 사이트 메뉴', it[:5]); SHOT and b.cmd('t.menu', open='site', shot=os.path.join(TMP, 'trust_%s_menu.png' % st).replace('\\', '/')); b.cmd('t.key', k='Escape')
    to(a.at(path='/two'), 'two'); ok(orange(M()), st + ': 같은 사이트의 다른 페이지'); to(a.at(path='/fr'), '틀'); b.until(lambda: b.ev('r&&r.length'), 8); ok(orange(M()) and b.ev('r') == ['no'] and not evil.hits, st + ': 안에 든 다른 곳은 열리지 않음', (b.ev('r'), evil.hits))
    for w_, h0 in ((430, 600), (520, 600)):
        b.cmd('t.size', w=w_, h=h0); time.sleep(.5); ok(orange(M()) and hover().startswith(ORANGE), st + ': 좁은 창 %d 에서도 그림과 설명' % w_); SHOT and b.shot('trust_%s_%d.png' % (st, w_))
    b.cmd('t.size', w=1200, h=760)
    for th in ('light', 'dark', 'claude-light', 'claude-dark'):
        b.cmd('t.set', k='theme', v=th); time.sleep(.5); m = M(); ok(orange(m) and m['ratio'] >= 4.5, st + ': ' + th + ' 에서 주황이고 잘 읽힘', (m['color'], round(m['ratio'], 2))); SHOT and b.shot('trust_%s_%s.png' % (st, th))
    b.cmd('t.set', k='theme', v='light')
    # 달라지면
    r = to(twin.at()); ok(r and not M()['text'], st + ': 다른 포트는 다시 경고'); press(ONCE); b.until(lambda: b.cur()['t'] == '기기' and not b.cur()['notice'] and not b.cur()['load']); ok(red(M()), st + ': 거기서는 빨간 표시', M()); to(a.at(path='/two'), 'two'); ok(orange(M()), st + ': 돌아오면 다시 주황')
    b.cmd('go', url='https://127.0.0.1:%d/late' % 9); ok(b.cmd('t.mark')['text'] in ('',), st + ': 다른 주소로 가는 동안에는 표시 없음', M()); b.cmd('t.aim', stop=True); to(a.at(path='/two'), 'two')
    f = b.dir + '/profiles/main'; b.quit(); b = Browser('trust_' + st, fresh=False); to(a.at(path='/again'), 'again'); ok(orange(M()), st + ': 다시 켜도 주황 (0.9.11 부터 저장한 것 그대로)', M())
    c2 = cert('newer'); a.swap(c2); time.sleep(.4); r = to(a.at(path='/changed')); ok(r and '전에 허용한' in r['title'] and not M()['text'], st + ': 인증서가 바뀌면 다시 경고', r and r['title'] or ({x: b.cur()[x] for x in ('u', 't', 'notice', 'load', 'err', 'cert', 'unsafe')}, b.cmd('t.aim'), a.hits[-3:])); press(ONCE); b.until(lambda: b.cur()['t'] == 'changed'); ok(red(M()), st + ': 이번만 열면 빨간 표시', M())
    b.cmd('t.menu', open='site', click='다시 경고하기'); warn(); ok(not look() and not M()['text'], st + ': 다시 경고하기', look()); b.quit()
# 목록 · http · 비공개
if not PART or 'rest' in PART:
    sv = Site({'/': ('text/html; charset=utf-8', '<title>옛 사이트</title>x')}); a = Tls(cert('self')); b = Browser('trust_rest', opts={'https': 'only'}); b.cmd('t.size', w=1200, h=760); u1 = 'http://plain.example:%d/' % sv.port; r = to(u1); ok(r and KEEP in r['b'], '암호화 없음에서도 고를 수 있음', r and r['b']); press(KEEP); b.until(lambda: b.cur()['t'] == '옛 사이트' and not b.cur()['notice'], 12); m = M(); ok(orange(m) and '암호화하지 않는' in m['hint'], '암호화 없음을 신뢰함', m); SHOT and b.shot('trust_http.png')
    to(a.at()); press(KEEP); b.until(lambda: b.cur()['t'] == '기기' and not b.cur()['notice'] and not b.cur()['load']); b.cmd('open', urls=['now://risks']); b.until(lambda: ORANGE in (b.ev("document.getElementById('main')?.innerText") or ''), 12); time.sleep(.5); x = b.ev("document.getElementById('main').innerText"); ok(b.cur()['t'] == '신뢰하는 사이트 목록' and x.count(ORANGE + ' ·') == 2 and '확인된 사이트라는 뜻은' in x, '목록 화면', x[:300]); cs = b.ev("getComputedStyle(document.querySelector('.trust')).color"); SHOT and b.shot('trust_list.png'); ok(cs and hue('%02x%02x%02x' % tuple(int(z) for z in __import__('re').findall(r'\d+', cs)[:3])) > 15, '목록의 주황', cs)
    b.cmd('open', urls=[a.at(path='/two')], private=True); warn(); r = b.cmd('t.risks'); ok(OLD in r['b'] and KEEP not in r['b'], '비공개: 영구적이라는 말을 쓰지 않음', r['b']); press(OLD); b.until(lambda: b.cur()['t'] == 'two' and not b.cur()['notice'] and not b.cur()['load']); m = M(); ok(red(m) and '이 탭을 닫을 때까지' in m['hint'], '비공개는 빨간 표시 그대로', m); b.quit()
print('exit', OK); sys.exit(OK[1])
