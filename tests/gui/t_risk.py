"""보안 위험을 허용한 페이지: 인증서 문제(스스로 만듦 · 기간 지남 · 다른 이름), 이 페이지에서 띄우지 않기, 인증서가 바뀜, 다른 문제가 생김, 다른 포트, 페이지 안의 틀, 비공개 · 사라지는 탭, http, 목록, 비밀번호.
  나누어 돌리기: t_risk.py [cert once frame priv http list pw look] [--shot] [--en] [--dark]"""
import datetime, sys, os
os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = '--host-resolver-rules="MAP shop.example 127.0.0.1, MAP evil.example 127.0.0.1, MAP www.shop.example 127.0.0.1, MAP plain.example 127.0.0.1, MAP hstspreload.org 127.0.0.1"'
from drv import *
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..')); from tls import *
SH = '--shot' in sys.argv; PART = [a for a in sys.argv[1:] if a[0] != '-']; part = lambda n: not PART or n in PART
KEEP, ONCE, BACK = ('Always trust this site', 'Open anyway', 'Go back') if '--en' in sys.argv else ('이 사이트를 영구적으로 신뢰함', '그래도 열기', '돌아가기'); KEEPP = "Don't warn about this page again" if '--en' in sys.argv else '이 페이지에서 보안 위험 띄우지 않기'   # 비공개 · 사라지는 탭
G = lambda b: b.cmd('t.risks')
def warn(b, sec=9): return b.until(lambda: b.cur()['notice'] in ('risk', 'https') and G(b), sec)
def to(b, url, new=False):
    b.cmd('open', urls=[url]) if new else b.cmd('go', url=url); time.sleep(.3)
def shown(b, title, sec=9): return b.until(lambda: b.cur()['t'] == title and not b.cur()['notice'] and not b.cur()['load'] and b.cur(), sec)
def press(b, text):
    l = G(b)['b']; assert text in l, l; b.cmd('t.notice', i=l.index(text)); time.sleep(.2)
real = lambda s: [p for _, p in s.hits if 'favicon' not in p]
def done(b): 
    log = open(b.dir + '/log.txt', encoding='utf-8').read(); ok('오류:' not in log, '오류 없음', log[log.find('오류:'):][:700] if '오류:' in log else ''); b.quit()
KO = '--en' not in sys.argv; tx = lambda ko, en: ko if KO else en

if part('cert'):
    c1 = cert('self'); a = Tls(c1); twin = Tls(c1); b = Browser('risk'); to(b, a.at()); r = warn(b)
    ok(r and r['b'] == [BACK, ONCE, KEEP], '스스로 만든 인증서: 알리고 고를 것 셋', r); ok(not real(a), '열기 전에는 아무것도 보내지 않음'); SH and b.shot('risk_new.png')
    r = b.cmd('t.risks', nkey='Tab Tab Tab'); ok(r['view'].startswith('2 '), '글쇠로 고르기', r['view']); SH and b.shot('risk_key.png'); b.cmd('t.risks', nkey='Enter'); x = shown(b, '기기'); ok(x and x['unsafe'].endswith('|invalid|kept'), 'Enter 로 열고 기억함, 주소 칸은 안전하지 않음', x and x['unsafe']); SH and b.shot('risk_open.png')
    ok(G(b)['l'] == ['https://127.0.0.1:%d|invalid|%s' % (a.port, sha(c1))], '주소 · 문제 · 지문을 기억함', G(b)['l']); to(b, a.at(path='/two')); ok(shown(b, 'two')['unsafe'], '같은 사이트의 다른 페이지는 그대로')
    to(b, twin.at()); r = warn(b); ok(r and not real(twin), '같은 인증서라도 다른 포트는 다시 알림', r and r['title']); press(b, BACK); ok(b.until(lambda: not b.cur()['notice'] and b.cur()['u'] != twin.at(), 6), '돌아가기')
    to(b, a.at('localhost')); ok(warn(b), '같은 서버의 다른 이름도 다시 알림')
    b.quit(); raw = open(b.dir + '/profiles/main/risks.dat').read(); ok('127' not in raw and not os.path.exists(b.dir + '/profiles/main/risks.dat.bak'), '파일은 잠겨 있고 옛 사본이 없음')
    b = Browser('risk', fresh=False); to(b, a.at(path='/again')); x = shown(b, 'again'); ok(x and x['unsafe'], '다시 켜도 기억함', b.cur()['notice'])
    c2 = cert('newer'); a.swap(c2); time.sleep(.3); to(b, a.at(path='/changed')); r = warn(b); ok(r and r['title'] == tx('전에 허용한 인증서와 다릅니다', 'Not the certificate you allowed before'), '인증서가 바뀌면 까닭과 함께 다시 알림', r and r['title']); ok(r and '/changed' not in real(a), '그 전에는 보내지 않음'); SH and b.shot('risk_changed.png')
    press(b, KEEP); x = shown(b, 'changed'); ok(x and G(b)['l'] == ['https://127.0.0.1:%d|invalid|%s' % (a.port, sha(c2))], '새 인증서로 갈음함', G(b)['l'])
    m = b.cmd('t.menu', open='site')['items']; ok(any(tx('부터 영구적으로 신뢰함', 'Always trusted since') in i for i in m) and any(i.startswith(tx('다시 경고하기', 'Warn me again')) for i in m), '주소 칸을 누르면 언제부터인지', m[:5]); SH and b.cmd('t.menu', open='site', shot=os.path.join(TMP, 'risk_menu.png').replace('\\', '/'))
    n = len(real(a)); b.cmd('t.menu', open='site', click=tx('다시 경고하기', 'Warn me again')); ok(warn(b) and not G(b)['l'] and len(real(a)) == n, '다시 경고하기: 바로 경고로', G(b)['l'])
    e = Tls(cert('old', a=now - H(days=60), b=now - H(days=2))); to(b, e.at()); r = warn(b); ok(r and tx('기간이 끝났습니다', 'has expired') in r['text'], '기간이 지난 인증서', r and r['text']); w = Tls(cert('wrong', 'DNS:else.example')); to(b, w.at()); b.until(lambda: b.cur()['u'] == w.at(), 5); r = warn(b); ok(r and tx('다른 주소의 인증서', 'another address') in r['text'], '이름이 다른 인증서', r and r['text']); press(b, KEEP); ok(shown(b, '기기')['unsafe'].endswith('|invalid name|kept'), '문제를 함께 기억함', b.cur()['unsafe'])
    z = Tls(cert('soon', b=datetime.datetime.now(datetime.timezone.utc) + H(seconds=14))); t0 = time.time(); to(b, z.at()); b.until(lambda: b.cur()['u'] == z.at(), 5); warn(b); press(b, KEEP); ok(shown(b, '기기'), '곧 끝날 인증서를 허용'); time.sleep(max(0, 16 - (time.time() - t0))); z.swap(z.c); to(b, z.at(path='/late')); r = warn(b); ok(r and r['title'] == tx('허용한 뒤에 다른 문제가 생겼습니다', 'A new problem since you allowed this page'), '같은 인증서라도 새 문제가 생기면 다시 알림', r and r['title']); SH and b.shot('risk_kind.png')
    g = a.at('shop.example'); to(b, g); b.until(lambda: b.cur()['u'] == g, 5); r = warn(b); press(b, KEEP); r = G(b); ok(len(r['b']) == 2 and not any('shop' in i for i in r['l']), '인터넷의 사이트는 한 번 더 물음', r['b']); SH and b.shot('risk_sure.png'); b.cmd('t.notice', i=1); ok(shown(b, '기기') and any('shop.example' in i for i in G(b)['l']), '그 뒤에 열고 기억함', G(b)['l'])
    g = a.at('hstspreload.org'); to(b, g); b.until(lambda: b.cur()['u'] == g, 5); warn(b); press(b, KEEP); b.cmd('t.notice', i=1); time.sleep(1.5); r = warn(b); ok(r and KEEP not in r['b'] and ONCE not in r['b'] and not any('hsts' in i for i in r['l']), 'HSTS 사이트: 엔진이 받아 주지 않으므로 고를 것을 없애고 그렇게 말함', r and r['text']); SH and b.shot('risk_hsts.png')
    b.quit(); f = b.dir + '/profiles/main/risks.dat'; s0 = open(f).read(); open(f, 'w').write(s0[:200] + ('A' if s0[200] != 'A' else 'B') + s0[201:]); b = Browser('risk', fresh=False); to(b, w.at()); ok(warn(b) and not G(b)['l'], '고친 파일은 믿지 않고 다시 알림'); done(b)
if part('once'):
    a = Tls(cert('self')); s = Site({'/': (HT, '<title>딴 곳</title>x')}); b = Browser('risk_once'); to(b, a.at()); warn(b); press(b, ONCE); x = shown(b, '기기'); ok(x and x['unsafe'].endswith('|once') and not G(b)['l'], '그래도 열기는 기억하지 않음', G(b)['l']); to(b, a.at(path='/two')); ok(shown(b, 'two'), '그 사이트에 있는 동안은 묻지 않음')
    n = len(real(a)); to(b, a.at(path='/other'), True); ok(warn(b) and len(real(a)) == n, '다른 탭에서는 다시 알리고, 이어 둔 연결로도 보내지 않음', real(a)[n:]); b.cmd('t.key', k='Ctrl+W'); time.sleep(.5)
    to(b, s.b + '/'); ok(shown(b, '딴 곳') and not b.cur()['unsafe'], '다른 곳에서는 표시가 없음'); n = len(real(a)); to(b, a.at(path='/back')); ok(warn(b) and len(real(a)) == n, '떠났다가 다시 가면 다시 알림', real(a)[n:]); done(b)
if part('frame'):
    c = cert('self'); evil = Tls(cert('bad', 'DNS:evil.example')); same = Tls(c); a = Tls(c, {'/': '<title>틀</title><iframe id=f src="%s"></iframe><img src="%s"><script>window.r=[];for(const u of [%s])fetch(u).then(x=>r.push("ok"),x=>r.push("no"));try{new WebSocket("%s")}catch(e){}</script>' % ('@E/frame', '@E/pic', '"@E/js","@S/js"', '@W/ws')})
    a.pages['/'] = a.pages['/'].replace('@E', evil.at('evil.example', '')).replace('@S', same.at('127.0.0.1', '')).replace('@W', evil.at('evil.example', '').replace('https', 'wss')); b = Browser('risk_frame'); to(b, a.at()); warn(b); press(b, KEEP); ok(shown(b, '틀'), '허용한 페이지가 열림'); b.until(lambda: len(b.ev('r') or []) == 2, 8); time.sleep(.6)
    ok(b.ev('r') == ['no', 'no'] and not evil.hits and not same.hits, '페이지 안의 다른 주소는 틀 · 그림 · 요청 · 소켓 모두 열리지 않음', (b.ev('r'), evil.hits, same.hits))
    to(b, evil.at('evil.example', '/own'), True); warn(b); press(b, ONCE); b.cmd('t.notice', i=1); ok(shown(b, 'own'), '그 주소를 다른 탭에서만 엶'); n = len(real(evil)); to(b, a.at(path='/'), True); shown(b, '틀'); b.until(lambda: len(b.ev('r') or []) == 2, 8); time.sleep(.6); ok(len(real(evil)) == n, '그래도 이 페이지 안에서는 열리지 않음', real(evil)[n:]); done(b)
if part('priv'):
    a = Tls(cert('self')); b = Browser('risk_priv'); b.cmd('t.key', k='Ctrl+Shift+N'); b.until(lambda: b.st()['private'], 6); to(b, a.at()); r = warn(b); ok(r and tx('이 탭을 닫을 때까지만', 'only until you close it') in r['text'], '비공개: 닫을 때까지만이라고 알림', r and r['text']); SH and b.shot('risk_priv.png'); press(b, KEEPP); x = shown(b, '기기'); ok(x and x['unsafe'].endswith('|tab') and not G(b)['l'] and len(G(b)['own']) == 1, '이 탭에만', G(b)['own'])
    b.cmd('go', url='about:blank'); time.sleep(.6); to(b, a.at(path='/two')); ok(shown(b, 'two'), '떠났다 와도 닫기 전에는 묻지 않음'); n = len(real(a)); b.cmd('t.key', k='Ctrl+T'); time.sleep(.6); to(b, a.at(path='/three')); ok(warn(b) and len(real(a)) == n, '다른 비공개 탭은 다시 알림', real(a)[n:])
    b.cmd('t.key', k='Ctrl+Shift+W'); b.until(lambda: not b.st()['private'], 6); b.cmd('t.key', k='Ctrl+Alt+N'); time.sleep(1); to(b, a.at(path='/van')); ok(warn(b), '사라지는 탭: 알림'); press(b, KEEPP); x = shown(b, 'van'); ok(x and x['unsafe'].endswith('|tab') and not G(b)['l'], '사라지는 탭도 그 탭에만', x); b.cmd('t.key', k='Ctrl+W'); time.sleep(.8); to(b, a.at(path='/norm'), True); ok(warn(b), '닫은 뒤에는 다시 알림'); ok(not os.path.exists(b.dir + '/profiles/main/risks.dat'), '파일이 생기지 않음'); done(b)
if part('http'):
    s = Site({'/': (HT, '<title>옛 사이트</title>x')}); b = Browser('risk_http', opts={'https': 'only'}); u1 = 'http://plain.example:%d/' % s.port; to(b, u1); r = warn(b, 14); ok(r and r['b'] == [BACK, ONCE, KEEP], '암호화 없음: 고를 것 셋', r and r['b']); SH and b.shot('risk_http.png'); press(b, ONCE); x = shown(b, '옛 사이트'); ok(x and x['unsafe'].endswith('|http|once'), '이번만', x and x['unsafe'])
    to(b, s.b + '/'); time.sleep(1); to(b, u1); ok(warn(b, 14), '떠났다 오면 다시 알림'); press(b, KEEP); ok(shown(b, '옛 사이트')['unsafe'].endswith('|http|kept'), '기억함'); b.quit(); b = Browser('risk_http', fresh=False); to(b, u1); x = shown(b, '옛 사이트', 14); ok(x and x['unsafe'], '다시 켜도 묻지 않음', b.cur()['notice']); to(b, u1.replace('plain', 'shop')); ok(warn(b, 14), '다른 사이트는 다시 알림'); b.cmd('set', key='https', value='try'); to(b, u1.replace('plain', 'evil')); x = shown(b, '옛 사이트', 14); ok(x and not x['unsafe'], '먼저 시도에서는 예전처럼 바로 엶'); done(b)
if part('list'):
    a = Tls(cert('self')); b = Browser('risk_list'); hs = ['127.0.0.1', 'localhost', 'shop.example', 'www.shop.example']
    for h_ in hs:
        g = a.at(h_); to(b, g); b.until(lambda: b.cur()['u'] == g and b.cur()['notice'] == 'risk', 8); press(b, KEEP)
        if 'shop' in h_: b.cmd('t.notice', i=1)
        shown(b, '기기')
    ok(len(G(b)['l']) == 4, '넷을 허용', G(b)['l']); b.cmd('open', urls=['now://risks']); items = lambda: b.ev("[...document.querySelectorAll('.it .t')].map(x=>x.textContent)") or []; ok(b.until(lambda: len(items()) == 4, 8), '목록 화면', items()); time.sleep(.3); SH and b.shot('risk_list.png')
    b.ev("(q=>{q.value='shop';q.dispatchEvent(new Event('input'))})(document.querySelector('#main input[type=search]'))"); ok(b.until(lambda: len(items()) == 2, 5), '찾기', items()); b.ev("(q=>{q.value='';q.dispatchEvent(new Event('input'))})(document.querySelector('#main input[type=search]'))"); b.until(lambda: len(items()) == 4, 5)
    b.ev("document.querySelector('.it .acts button').click()"); ok(b.until(lambda: len(G(b)['l']) == 3, 5), '하나 지우기'); b.until(lambda: len(items()) == 3, 5); b.ev("[...document.querySelectorAll('.it input')].slice(0,2).forEach(x=>x.click())"); time.sleep(.2)
    B_ = lambda t_: b.ev("(x=>x&&(x.click(),1))([...document.querySelectorAll('button')].find(x=>x.textContent.trim().startsWith(%s)))" % json.dumps(t_)); SH and b.shot('risk_pick.png'); b.ev("document.querySelector('#main .bar button.no').click()"); ok(b.until(lambda: len(G(b)['l']) == 1, 5), '여러 개 지우기', G(b)['l']); ok(B_(tx('되돌리기', 'Undo')) and b.until(lambda: len(G(b)['l']) == 3, 5), '되돌리기', G(b)['l'])
    b.until(lambda: len(items()) == 3, 5); B_(tx('모두 지우기', 'Delete all')); time.sleep(.4); SH and b.shot('risk_all.png'); b.ev("(l=>l[l.length-1].click())([...document.querySelectorAll('dialog button,.dlg button')].filter(x=>x.textContent.startsWith(%s)))" % json.dumps(tx('모두 지우기', 'Delete all'))); ok(b.until(lambda: not G(b)['l'], 5), '모두 지우기', G(b)['l']); ok(B_(tx('되돌리기', 'Undo')) and b.until(lambda: len(G(b)['l']) == 3, 5), '모두 지운 것도 되돌리기')
    sh = [x for x in G(b)['l'] if 'shop' in x]; to(b, 'https://' + sh[0].split('|')[0][8:] + '/', True) if sh else None; shown(b, '기기'); b.cmd('t.key', k='F5'); time.sleep(.5); b.cmd('act', id='clearsite'); ok(b.until(lambda: not any('shop' in x for x in G(b)['l']), 6), '사이트 자료를 지우면 그 사이트의 것이 함께', G(b)['l']); ok(G(b)['l'], '다른 사이트의 것은 남음')
    b.cmd('open', urls=['now://clear']); b.until(lambda: b.ev("!!document.getElementById('ccookies')"), 6); b.ev("document.getElementById('ccookies').checked=true;for(const k of ['history','downloads','cache'])document.getElementById('c'+k).checked=false;document.querySelector('#main select').value='0'"); b.ev("document.querySelector('#main button.p').click()"); ok(b.until(lambda: not G(b)['l'], 10), '쿠키와 사이트 자료를 지우면 모두', G(b)['l']); done(b)
if part('pw'):
    F = '<title>login</title><body><form><input id=uid name=user style="position:absolute;left:40px;top:40px;width:240px;height:30px"><input id=pw type=password style="position:absolute;left:40px;top:90px;width:240px;height:30px"></form>'
    a = Tls(cert('self'), {'/login': F}); b = Browser('risk_pw'); b.cmd('t.size', w=1000, h=700); b.cmd('t.logins', o=a.at(path='').rstrip('/'), u='kim', p='pw-1'); to(b, a.at(path='/login')); warn(b); press(b, KEEP); shown(b, 'login'); time.sleep(1); b.cmd('t.risks', answer=False); X = lambda **k: b.cmd('t.fill', **k)
    def box(): b.cmd('t.pmouse', ev='move down up', x=100, y=105); return b.until(lambda: X()['on'], 5)
    ok(box(), '저장한 계정을 보여 줌', X()); X(pick=0); time.sleep(.5); r = G(b); ok(r['ask'] and b.ev('pw.value') == '', '넣기 전에 물음, 아니라고 하면 넣지 않음', r['ask']); b.ev('document.activeElement.blur()'); b.cmd('t.risks', answer=True); b.cmd('t.pmouse', ev='move down up', x=500, y=400); ok(box(), '다시'); X(pick=0); time.sleep(.5); ok(b.ev('pw.value') == 'pw-1', '그렇다고 하면 넣음'); done(b)
if part('look'):
    a = Tls(cert('self')); n = '_' + ('en' if not KO else 'ko') + ('_dark' if '--dark' in sys.argv else '') + ('_dock' if '--dock' in sys.argv else ''); b = Browser('risk_look' + n, opts={'style': 'connet', 'style.picked': True} if '--dock' in sys.argv else None); g = a.at('shop.example', '/two')
    for w_, h_ in ((1100, 760), (480, 560), (420, 420)): b.cmd('t.size', w=w_, h=h_); b.cmd('go', url=g); b.until(lambda: b.cur()['notice'] == 'risk', 8); time.sleep(.3); b.shot('look%s_%d.png' % (n, w_))
    v = G(b)['view']; b.cmd('t.risks', nkey='Tab Tab Tab'); time.sleep(.2); b.shot('look%s_420key.png' % n); press(b, KEEP); b.cmd('t.notice', i=1); shown(b, 'two')
    for w_ in (480, 1100): b.cmd('t.size', w=w_, h=600); time.sleep(.4); b.shot('look%s_open%d.png' % (n, w_))
    b.cmd('t.menu', open='site', shot=os.path.join(TMP, 'look%s_menu.png' % n).replace('\\', '/')); b.cmd('open', urls=['now://risks']); time.sleep(1.5); b.shot('look%s_list.png' % n); done(b)
print(OK); sys.exit(OK[1])
