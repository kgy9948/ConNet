"""방패: 막기 · 바꿔치기 · 숨기기 · 스크립틀릿 · 쿠키 · 지문 · https · 추적 꼬리표 · 웹소켓/워커"""
from drv import *
import base64
H = 'text/html; charset=utf-8'
def setck(h): return 200, {'Content-Type': 'image/gif', 'Set-Cookie': 'tp=1; Path=/; SameSite=None; Secure'}, base64.b64decode('R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7')
P = {'/': (H, '<title>p</title><script src="/ads/blocked.js" onerror="window.bl=1"></script><script src="/lib/neutral.js"></script><div class="ad-banner" id=a1>AD</div><div class="keep" id=k>k</div><div class=wrap id=w1><span>광고입니다</span></div><script>window.sc=window.testFlag;window.ev=0;setTimeout(()=>{const d=document.createElement("div");d.className="late-ad";d.id="l1";d.textContent="x";document.body.append(d)},300);fetch("/track/pixel?x=1").then(()=>window.tr="ok",()=>window.tr="blocked");</script>'),
     '/ads/blocked.js': ('text/javascript', 'window.adran=1'), '/lib/neutral.js': ('text/javascript', 'window.realneutral=1'), '/track/pixel': ('text/plain', 'px'), '/plain': (H, '<title>plain</title>ok'),
     '/fp': (H, '<title>fp</title><canvas id=c width=200 height=50></canvas><script>const x=c.getContext("2d");x.font="20px Arial";x.fillStyle="#357";x.fillText("fp test 가나다",5,30);window.d1=c.toDataURL();window.d2=c.toDataURL();window.hc=navigator.hardwareConcurrency;window.gpc=navigator.globalPrivacyControl;</script>'),
     '/w': (H, '<title>w</title><script>const w=new Worker("/w.js");w.onmessage=e=>window.wk=e.data;navigator.serviceWorker.register("/sw.js").catch(e=>window.swe=String(e))</script>'), '/w.js': ('text/javascript', 'fetch("/track/pixel?w=1").then(()=>postMessage("ok"),()=>postMessage("blocked"))'), '/sw.js': ('text/javascript', ''),
     '/third': (H, ''), '/setck': setck, '/evil': (H, '<title>evil</title>evil')}
s = Site(P); P['/third'] = (H, '<title>third</title><img src="%s/setck?1"><script>setTimeout(()=>{const i=new Image();i.src="%s/setck?2";i.onload=()=>window.done=1},500)</script>' % (s.b, s.b))
F = '\n'.join(['/ads/blocked.js', '/lib/neutral.js$script,redirect=noopjs', '##.ad-banner', '##.late-ad', '127.0.0.1##.wrap:has-text(광고)', '127.0.0.1##+js(set, testFlag, true)', '/track/pixel', '||127.0.0.1^*/evil$doc'])
b = Browser('shield', opts={'fp': 'std', 'gpc': True, 'filters.mine': F}); b.go(s.a + '/'); time.sleep(1.2)
ok(b.ev('window.bl') == 1 and not s.hits('/ads/blocked.js'), '스크립트 막힘 (서버에 가지 않음)'); ok(b.ev('typeof window.realneutral') == 'undefined' and not s.hits('/lib/neutral.js'), 'redirect=noopjs'); ok(b.ev('window.tr') == 'blocked', 'fetch 막힘')
g = lambda i: b.ev('getComputedStyle(document.getElementById("%s")).display' % i); ok(g('a1') == 'none' and g('k') == 'block', '공통 숨기기'); ok(g('l1') == 'none', '나중에 생긴 광고 숨기기'); ok(g('w1') == 'none', ':has-text'); ok(b.ev('window.sc') is True, '스크립틀릿이 페이지보다 먼저', b.ev('window.sc'))
ok(b.cur()['blk'] >= 3, '막은 개수', b.cur()['blk']); ok(b.ev('typeof __hn + typeof hnSend') == 'undefinedundefined', '도우미가 페이지에 보이지 않음')
b.go(s.a + '/evil'); ok(b.cur()['notice'] == 'blocked' and not s.hits('/evil'), '페이지 막기 안내', b.cur()['notice']); b.shot('blocked.png'); b.cmd('t.notice', i=1); b.until(lambda: b.cur()['t'] == 'evil'); ok(b.cur()['t'] == 'evil', '그래도 열기')
b.go(s.a + '/plain?utm_source=x&id=3&fbclid=9'); ok(b.cur()['u'].endswith('/plain?id=3'), '추적 꼬리표', b.cur()['u'])
b.go(s.a + '/fp'); ok(b.ev('d1===d2'), '지문: 같은 페이지에서는 같은 값'); d1 = b.ev('d1'); ok(b.ev('hc') <= 8 and b.ev('gpc') is True, 'hardwareConcurrency · GPC', (b.ev('hc'), b.ev('gpc'))); b.go(s.b + '/fp'); ok(b.ev('d1') != d1, '사이트마다 다른 캔버스')
ok(any({k.lower(): v for k, v in x[2].items()}.get('sec-gpc') == '1' for x in s.hits('/fp')), 'Sec-GPC 머리글')
b.go(s.a + '/w'); b.until(lambda: b.ev('window.wk')); ok(b.ev('window.wk') == 'blocked', '워커의 요청도 막음', b.ev('window.wk'))
b.go(s.a + '/third'); b.until(lambda: b.ev('window.done')); h2 = [x for x in s.hits('/setck') if x[1].endswith('2')]; ok(h2 and 'Cookie' not in h2[0][2], '다른 사이트 쿠키가 가지 않음', h2 and h2[0][2].get('Cookie'))
P['/fr'] = (H, '<title>fr</title><iframe src="%s/in"></iframe>' % s.b); P['/in'] = (H, '<img src="/setck?1"><script>setTimeout(()=>{const i=new Image();i.src="/setck?2"},400)</script>')
s.log.clear(); b.go(s.a + '/fr'); b.until(lambda: len(s.hits('/setck')) > 1); ok(len(s.hits('/setck')) == 2 and s.hits('/in') and not any('Cookie' in x[2] for x in s.hits('/setck') + s.hits('/in')), '다른 사이트 틀 안에서도 쿠키가 가지 않음', [x[2].get('Cookie') for x in s.hits('/setck')])
P['/me'] = lambda h: (200, {'Content-Type': H, 'Set-Cookie': 'own=1; Path=/'}, '<title>me</title><script>window.dc=document.cookie</script>')
b.go(s.a + '/me'); b.go(s.a + '/me?2'); ok('own=1' in s.hits('/me')[-1][2].get('Cookie', '') and 'own=1' in b.ev('dc'), '(비교) 이 사이트의 쿠키는 감'); b.cmd('shield', site='127.0.0.1', on='default'); b.cmd('t.site', site='127.0.0.1', k='cookies', v='none'); b.go(s.a + '/me?3'); time.sleep(.3); b.go(s.a + '/me?4'); ok(not any('Cookie' in x[2] for x in s.hits('/me')[-2:]) and b.ev('dc') == '', '쿠키 모두 막기', [x[2].get('Cookie') for x in s.hits('/me')[-2:]]); b.cmd('t.site', site='127.0.0.1', k='cookies', v=None)
P['/links'] = (H, '<title>links</title><a id=q href="%s/x1">go</a>' % s.b); P['/x1'] = (H, '<title>x1</title><script>window.sc=window.lateFlag</script>'); P['/redir'] = lambda h: (302, {'Location': s.b + '/x1'}, '')
b.cmd('t.set', k='filters.mine', v=F + '\nlocalhost##+js(set, lateFlag, true)'); time.sleep(.6); b.go(s.a + '/links'); b.ev("document.getElementById('q').dispatchEvent(new MouseEvent('mouseover',{bubbles:true}))"); time.sleep(.3); b.ev("document.getElementById('q').click()"); b.until(lambda: b.cur()['t'] == 'x1'); ok(b.ev('window.sc') is True, '링크로 처음 가는 사이트에도 스크립틀릿이 먼저', b.ev('window.sc'))
b.cmd('t.set', k='cookies', v='all'); s.log.clear(); b.go(s.a + '/third?b'); b.until(lambda: b.ev('window.done')); h2 = [x for x in s.hits('/setck') if x[1].endswith('2')]; ok(h2 and 'Cookie' in h2[0][2], '(비교) 모두 허용이면 감', h2 and h2[0][2].get('Cookie'))
b.cmd('shield', site='127.0.0.1', on='off'); s.log.clear(); b.go(s.a + '/?off'); time.sleep(.8); ok(s.hits('/ads/blocked.js') and g('a1') == 'block', '이 사이트에서 끄면 모두 통과')
b.cmd('shield', site='127.0.0.1', on='default'); b.go('http://localhost.test-nohttps.invalid/'); print(b.cur()['notice'], b.cur()['err'])
st = b.cmd('status'); print('요청 판단 평균 us', st['requestMicros'], 'requests', st['requests']); print('exit', b.quit(), OK); sys.exit(OK[1])
