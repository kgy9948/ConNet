"""비밀번호 저장과 채우기: 제출 · 단추 · 두 단계 로그인 · 가입 · 틀린 비밀번호 · 비공개 탭 · 파일과 기록에 새지 않는지"""
from drv import *
H = 'text/html; charset=utf-8'; F = '''<title>login</title><body style="margin:0;font:16px sans-serif"><form id=f method=post action="%s"><p style="height:60px;margin:0"><input id=uid name=user style="position:absolute;left:40px;top:40px;width:240px;height:30px"></p><input id=pw type=password name=pass style="position:absolute;left:40px;top:90px;width:240px;height:30px"><button style="position:absolute;left:40px;top:140px;width:100px;height:32px">로그인</button></form>
<script>window.ev=0;for(const i of [uid,pw]){let last=i.value;const d=Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value');Object.defineProperty(i,'value',{configurable:true,get(){return d.get.call(this)},set(v){last=v;d.set.call(this,v)}});i.addEventListener('input',()=>{if(d.get.call(i)!==last){window.ev++;last=d.get.call(i)}})}</script>'''
SPA = '''<title>spa</title><body><div id=b><input id=uid type=email style="position:absolute;left:40px;top:40px;width:240px;height:30px"><input id=pw type=password style="position:absolute;left:40px;top:90px;width:240px;height:30px"><button id=go style="position:absolute;left:40px;top:140px;width:100px;height:32px" onclick="setTimeout(()=>b.remove(),500)">go</button></div>'''
S1 = '''<title>s1</title><body><form action="/s2"><input id=uid name=email type=email autocomplete=username style="position:absolute;left:40px;top:40px;width:240px;height:30px"><button style="position:absolute;left:40px;top:140px;width:100px;height:32px">다음</button></form>'''
S2 = '''<title>s2</title><body><form method=post action="/home2"><input id=pw type=password autocomplete=current-password style="position:absolute;left:40px;top:90px;width:240px;height:30px"><button style="position:absolute;left:40px;top:140px;width:100px;height:32px">로그인</button></form>'''
UP = '''<title>up</title><body><form method=post action="/home"><input id=uid name=user style="position:absolute;left:40px;top:40px;width:240px;height:30px"><input id=pw type=password autocomplete=new-password style="position:absolute;left:40px;top:90px;width:240px;height:30px"><input id=pw2 type=password autocomplete=new-password style="position:absolute;left:40px;top:140px;width:240px;height:30px"></form>'''
s = Site({'/': (H, F % '/home'), '/bad': (H, F % '/bad'), '/home': (H, '<title>home</title>들어옴'), '/home2': (H, '<title>home</title>들어옴'), '/spa': (H, SPA), '/s1': (H, S1), '/s2': (H, S2), '/up': (H, UP), '/fr': (H, '<title>fr</title><body style="margin:0"><iframe src="/" style="position:absolute;left:100px;top:100px;width:500px;height:300px;border:0"></iframe>')})
A, P1, P2 = s.b, 'Secret!123-가', 'Changed_987'
b = Browser('login', opts={'style': 'connet', 'style.picked': True}); b.cmd('t.size', w=1000, h=700); E = lambda j: b.ev(j); L = lambda: b.cmd('t.logins'); X = lambda **a: b.cmd('t.fill', **a)
def nav(u_):
    b.go(u_); b.until(lambda: E('location.href') == u_ and E('document.readyState') == 'complete' and b.cmd('t.mine', js='typeof __hn')['r'] == 'object', 10); time.sleep(.35)
def click(x, y): b.cmd('t.pmouse', ev='move down up', x=x, y=y); time.sleep(.25)
def typ(t): b.cmd('t.cdp', m='Input.insertText', a=json.dumps({'text': t})); time.sleep(.1)
def enter(): [b.cmd('t.cdp', m='Input.dispatchKeyEvent', a=json.dumps({'type': t, 'key': 'Enter', 'code': 'Enter', 'windowsVirtualKeyCode': 13, 'text': '\r' if t == 'keyDown' else ''})) for t in ('keyDown', 'keyUp')]; time.sleep(.2)
def login(u_, p_, how='enter'):
    if u_ is not None: click(100, 55); typ(u_)
    click(100, 105); typ(p_); enter() if how == 'enter' else click(80, 155)
bars = lambda: [x['id'] + '|' + x['t'] + '|' + ','.join(x['b']) for x in b.cur()['bars']]
nav(A + '/'); click(100, 55); ok(not X()['on'], '저장한 것이 없으면 상자도 없음')
login('한글사용자', P1); ok(b.until(lambda: b.cur()['t'] == 'home' and bars(), 8), '로그인 뒤에 물음', bars()); ok(bars() and '한글사용자' in bars()[0] and P1 not in json.dumps(b.st(), ensure_ascii=False), '아이디는 보이고 비밀번호는 안 보임'); b.shot('lg_bar.png'); b.cmd('t.bar', id='keep-login', i=0); ok(L()['l'] == [A + ' 한글사용자 ' + P1], '저장함', L()['l'])
nav(A + '/'); click(100, 55); r = b.until(lambda: X()['on'] and X(), 4); ok(r and r['l'][0].startswith('한글사용자') and 40 <= r['r'][0] <= 60 and 70 <= r['r'][1] <= 90, '칸 바로 아래에 상자', r); b.shot('lg_box.png')
X(pick=0); time.sleep(.4); ok(E('[uid.value,pw.value,ev]') == ['한글사용자', P1, 2], '두 칸을 채우고 페이지도 알아챔', E('[uid.value,ev]'))
click(80, 155); time.sleep(1.8); ok(b.cur()['t'] == 'home' and not bars(), '같은 것이면 묻지 않음', bars())
nav(A + '/'); click(100, 105); b.until(lambda: X()['on'], 4); b.cmd('t.key', k='Down'); b.cmd('t.key', k='Enter'); time.sleep(.4); ok(E('pw.value') == P1, '화살표와 Enter 로 고르기'); click(100, 55); b.cmd('t.key', k='Escape'); ok(not X()['on'], 'Esc 로 닫기')
nav(A + '/bad'); login('한글사용자', 'wrong-pass'); time.sleep(2); ok(b.cur()['t'] == 'login' and not bars() and len(L()['l']) == 1, '틀려서 같은 페이지로 돌아오면 묻지 않음', bars())
nav(A + '/'); login('한글사용자', P2, 'button'); ok(b.until(lambda: bars() and '바꾸기' in bars()[0], 8), '비밀번호가 바뀌면 바꿀지 물음', bars()); b.cmd('t.bar', id='keep-login', i=0); ok(L()['l'] == [A + ' 한글사용자 ' + P2], '바꿈')
nav(A + '/spa'); login('spa@example.com', 'spa-pass-1', 'button'); ok(b.until(lambda: bars(), 6), '페이지를 옮기지 않는 로그인', bars()); b.cmd('t.bar', id='keep-login', i=0); ok(len(L()['l']) == 2, '저장함')
nav(A + '/s1'); click(100, 55); typ('step@example.com'); click(80, 155); b.until(lambda: b.cur()['t'] == 's2', 8); time.sleep(.6); click(100, 105); typ('step-pass-1'); enter(); ok(b.until(lambda: bars() and 'step@example.com' in bars()[0], 8), '두 단계 로그인의 아이디', bars()); b.cmd('t.bar', id='keep-login', i=1); ok(L()['never'] == [A], '이 사이트는 묻지 않기'); nav(A + '/'); login('other', 'other-pass'); time.sleep(2); ok(not bars() and len(L()['l']) == 2, '그 뒤로 묻지 않음')
nav(A + '/up'); click(100, 105); r = b.until(lambda: X()['on'] and X(), 3) or X(); ok(r['on'] and '강한 비밀번호' in r['l'][0], '가입 칸에서 강한 비밀번호', r['l']); X(pick=0); time.sleep(.4); v = E('[pw.value,pw2.value,uid.value]'); ok(len(v[0]) == 18 and v[0] == v[1] and v[2] == '', '두 칸에 같은 값')
nav(A + '/fr'); click(200, 155); r = b.until(lambda: X()['on'] and X(), 3); ok(r and 140 <= r['r'][0] <= 160 and 170 <= r['r'][1] <= 190, '같은 사이트 틀 안에서도 자리가 맞음', r)
nav(s.a + '/'); click(100, 55); ok(not X()['on'], '다른 주소에는 나오지 않음'); b.cmd('t.set', k='passwords', v=False); nav(A + '/'); click(100, 55); ok(not X()['on'], '끄면 나오지 않음'); b.cmd('t.set', k='passwords', v=True)
def VER(): b.cmd('t.verify', r='yes')
def VER2():
    n0 = b.cmd('t.verify')['n']; a = lambda i: E("[...document.querySelectorAll('.it')].find(x=>x.innerText.includes('한글사용자')).querySelectorAll('.acts button')[%d].click();1" % i); a(1); time.sleep(.5); ok(b.cmd('t.verify')['n'] == n0, '5분 안에는 다시 묻지 않음'); S = lambda v: (E("setOpt('pw.check','%s');1" % v), time.sleep(.5), b.cmd('get', key='pw.check')['value'])[2]
    ok(S('always') == 'always' and b.cmd('t.verify')['n'] == n0, '더 자주 묻기는 바로'); b.cmd('t.verify', r='no'); ok(S('off') == 'always', '확인 없이는 끌 수 없음'); ok(not b.cmd('set', key='pw.check', value='off')['ok'], '명령으로도 끌 수 없음'); a(1); time.sleep(.4); ok(b.cmd('t.verify')['n'] == n0 + 2, '볼 때마다')
    b.cmd('t.verify', r='none'); E("exp0=[...document.querySelectorAll('button')].find(x=>x.innerText.includes('내보내기'));exp0.click();1"); time.sleep(.4); E("[...document.querySelectorAll('dialog button')].pop().click();1"); time.sleep(.8); f = [os.path.join(d, x) for d, _, l in os.walk(b.dir) for x in l if x.endswith('.csv')]; ok(len(f) == 1 and P2 in open(f[0], encoding='utf-8').read(), 'CSV 로 내보내기', f); [os.remove(x) for x in f]; ok('PIN 도 비밀번호도 없어' in b.st()['toast'], 'PIN 도 비밀번호도 없는 PC', b.st()['toast']); ok(S('5min') == '5min', '되돌리기'); b.cmd('t.verify', r='yes')
b.go('now://passwords'); ok(b.until(lambda: '한글사용자' in (E("document.getElementById('main').innerText") or ''), 6), '비밀번호 화면'); ok(P2 not in E("document.body.innerHTML"), '누르기 전에는 값이 없음'); b.shot('lg_page.png')
E("[...document.querySelectorAll('.it')].find(x=>x.innerText.includes('한글사용자')).querySelector('.acts button').click();1"); time.sleep(1); ok(P2 not in E("document.body.innerHTML") and b.cmd('t.verify')['n'] == 1, '본인 확인이 안 되면 보여 주지 않음'); VER()
E("[...document.querySelectorAll('.it')].find(x=>x.innerText.includes('한글사용자')).querySelector('.acts button').click();1"); ok(b.until(lambda: P2 in E("document.getElementById('main').innerText"), 4), '보기'); VER2(); n = b.st()['windows']; b.cmd('open', urls=[A + '/'], private=True); time.sleep(2.5)
if b.st()['private']:
    click(100, 55); ok(not X()['on'], '비공개 창: 상자 없음'); login('priv', 'priv-pass'); time.sleep(2); ok(b.cur()['t'] == 'home' and not bars() and len(L()['l']) == 2, '비공개 창: 묻지 않음')
else: ok(False, '비공개 창을 열지 못함', b.st()['windows'])
print('exit', b.quit()); leak = []
for d, _, fs in os.walk(b.dir):
    for f in fs:
        try: x = open(os.path.join(d, f), 'rb').read()
        except OSError: continue
        for p in (P1, P2, 'spa-pass-1', 'step-pass-1', 'other-pass', 'priv-pass'):
            if p.encode() in x or p.encode('utf-16-le') in x: leak.append((os.path.relpath(os.path.join(d, f), b.dir), p[:4]))
ok(not leak, '파일 어디에도 비밀번호가 그대로 남지 않음', leak); b = Browser('login', fresh=False); ok(len(b.cmd('t.logins')['l']) == 2, '다시 켜도 그대로'); print('exit', b.quit(), OK); sys.exit(OK[1])
