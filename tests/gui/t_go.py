"""주소 칸에 치고 Enter 를 누르면 언제나 간다: 탭이 어떤 처지에 있든. t_go.py [처지 …] [--long]"""
import os, sys, socket, random, threading
os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = '--host-resolver-rules="MAP *.example 127.0.0.1"'
from win import *
H = 'text/html; charset=utf-8'; ARG = [a for a in sys.argv[1:] if a[0] != '-']; LONG = '--long' in sys.argv; REST = not ARG; WAIT = 8; N = [0]
hang = '<script>window.go=()=>setTimeout(()=>{for(;;);},50)</script>'
P = {'/form': (H, '<title>검색</title><form action=/old><input name=q value=1 autofocus style="width:300px"></form>'), '/old': (H, '<title>옛 검색</title>x'), '/plain': (H, '<title>보통</title><body><a href=/two>two</a><p>글</p>'), '/two': (H, '<title>둘</title>둘'), '/hang': (H, '<title>멈춤</title>' + hang), '/hangbu': (H, '<title>멈춤 물음</title><input id=i>' + hang + '<script>onbeforeunload=e=>{e.preventDefault();return "x"}</script>'), '/dirty': (H, '<title>쓰는 중</title><textarea id=m style="width:300px;height:200px"></textarea><script>onbeforeunload=e=>{e.preventDefault();return "x"}</script>'),
  '/alert': (H, '<title>알림</title><script>setTimeout(()=>alert("a"),300)</script>'), '/jump': (H, '<title>돌기</title><script>setInterval(()=>{location.href="/jump?utm_source=a&n="+Math.random()},120)</script>'), '/jump2': (H, '<title>돌기2</title><script>let n=0;setInterval(()=>{location.href="/never?utm_source=a&n="+(n++)},150)</script>'),
  '/never': lambda h: (time.sleep(30), (200, {'Content-Type': H}, 'x'))[1], '/stream': lambda h: (time.sleep(12), (200, {'Content-Type': H}, '<title>늦음</title>x'))[1], '/basic': lambda h: (200, {'Content-Type': H}, '<title>들어옴</title>') if h.headers.get('Authorization') else (401, {'Content-Type': H, 'WWW-Authenticate': 'Basic realm="x"'}, '<title>401</title>'), '/perm': (H, '<title>허락</title><script>navigator.geolocation.getCurrentPosition(()=>{});Notification.requestPermission()</script>'),
  '/dl': lambda h: (200, {'Content-Type': 'application/zip', 'Content-Disposition': 'attachment; filename="f.zip"'}, b'PK' + b'0' * 3000), '/big': (H, '<title>무거움</title>' + '<div><p>a<b>b</b></p></div>' * 60000 + '<script>setInterval(()=>{const t=Date.now();while(Date.now()-t<400);document.body.append("x")},420)</script>'), '/full': (H, '<title>가득</title><div id=f style="background:#36c;height:100px">f</div>'), '/push': (H, '<title>앱</title><script>setInterval(()=>history.pushState({},"","/push?"+Math.random()),60)</script>'),
  '/sw': (H, '<title>일꾼</title><script>navigator.serviceWorker&&navigator.serviceWorker.register("/sw.js")</script>'), '/sw.js': ('text/javascript', 'onfetch=e=>e.respondWith(new Promise(()=>{}))')}
class To(dict):
    def __contains__(s, k): return dict.__contains__(s, k) or k.startswith('/to')
    def __getitem__(s, k): return dict.__getitem__(s, k) if dict.__contains__(s, k) else (lambda h: (time.sleep(1.5), (200, {'Content-Type': H}, '<title>%s</title>도착' % k[1:]))[1]) if k.endswith('w') else (H, '<title>%s</title>도착' % k[1:])
    def get(s, k, d=None): return s[k] if k in s else d
s = Site(To(P)); A = s.a; dead = socket.socket(); dead.bind(('127.0.0.1', 0)); DEAD = 'http://127.0.0.1:%d/' % dead.getsockname()[1]
def typed(b, url, slow=False): b.cmd('t.sug', open=True, s=''); b.cmd('t.sug', ch=url); slow and time.sleep(.25); b.cmd('t.sug', real='Enter')
class Hand(Exception): pass
def arrive(b, sec=WAIT, how=None, slow=False):
    w0 = b.st()['windows']; c0 = len(b.st()['tabs']); N[0] += 1; t = 'to%d' % N[0]; (how or typed)(b, A + '/' + t); t0 = time.time(); time.sleep(.1); q = b.st()
    if q['windows'] != w0 or len(q['tabs']) > c0: raise Hand()      # 바로 그때 사람이 진짜 Shift · Alt 를 누르고 있었음: 새 창이나 새 탭으로 열림
    good = b.until(lambda: any(x['t'] == t and x['cur'] for x in b.st()['tabs']), sec); return good, round(time.time() - t0, 1), (b.cur()['t'], b.cur()['s'], b.cur()['load'], b.cur()['notice'], b.cur()['u'][-30:])
def mini(b, on): h = mains(b)[0] if mains(b) else None; b.cmd('t.win', s='min' if on else 'normal')
S = {}
def state(f): S[f.__name__] = f; return f
@state
def plain(b): b.go(A + '/plain')
@state
def hung(b): b.go(A + '/hang'); b.cmd('t.eval', js='go()'); time.sleep(.6)
@state
def hungask(b): b.go(A + '/hangbu'); click(b, 20, 20); b.cmd('t.eval', js='go()'); time.sleep(.6)
@state
def hungnew(b): hung(b); b.cmd('t.set', k='filters.mine', v='||x%d.example^' % N[0]); time.sleep(.4)      # 멈춘 페이지에서 설정이 바뀌어 시작 코드를 다시 넣어야 함
@state
def dirty(b): b.go(A + '/dirty'); click(b, 60, 60); b.cmd('t.cdp', m='Input.insertText', a='{"text":"쓰던 글"}'); time.sleep(.3)
@state
def alerting(b): b.cmd('go', url=A + '/alert'); time.sleep(1.2)
@state
def alertnow(b): b.cmd('go', url=A + '/alert'); time.sleep(.22)       # 알림이 뜨는 바로 그때 Enter
@state
def alertnow2(b): b.cmd('go', url=A + '/alert'); time.sleep(.3)
@state
def slept(b): b.go(A + '/plain'); me = b.cur()['id']; b.cmd('open', urls=[A + '/two']); time.sleep(.8); print('   재움:', b.cmd('t.tsleep', id=me).get('r')); time.sleep(1.2); b.cmd('select', tab=me); time.sleep(.2)
@state
def sleeprace(b): b.go(A + '/plain'); me = b.cur()['id']; b.cmd('open', urls=[A + '/two']); time.sleep(.6); b.cmd('t.tsleep', id=me, nowait=True); b.cmd('select', tab=me)
@state
def dropped(b): b.go(A + '/plain'); me = b.cur()['id']; b.cmd('open', urls=[A + '/two']); time.sleep(.6); b.cmd('t.tdrop', id=me); b.cmd('select', tab=me)
@state
def minimised(b): b.go(A + '/plain'); mini(b, True); time.sleep(1.5); mini(b, False); time.sleep(.1)
@state
def stillmin(b): b.go(A + '/plain'); mini(b, True); time.sleep(.6)
@state
def loading(b): b.cmd('go', url=A + '/stream'); time.sleep(.8)
@state
def looping(b): b.cmd('go', url=A + '/jump'); time.sleep(1)
@state
def looping2(b): b.cmd('go', url=A + '/jump2'); time.sleep(1.2)
@state
def pushing(b): b.go(A + '/push'); time.sleep(.5)
@state
def stopped(b): b.cmd('go', url=A + '/never'); time.sleep(.7); b.cmd('t.tstop')
@state
def refused(b): b.go(DEAD); time.sleep(.5)
@state
def nohttps(b): b.cmd('t.set', k='https', v='try'); b.go('http://shop.example:%d/plain' % s.port, 12); b.cmd('t.set', k='https', v='off')
@state
def crashed(b): b.go(A + '/plain'); b.cmd('t.crash', nowait=True); time.sleep(1.5)
@state
def asking(b): b.go(A + '/perm'); time.sleep(.8)
@state
def download(b): b.go(A + '/plain'); b.cmd('go', url=A + '/dl'); time.sleep(1.5)
@state
def heavy(b): b.cmd('go', url=A + '/big'); time.sleep(3)
@state
def fresh(b): b.cmd('act', id='newtab'); time.sleep(.3)
@state
def making(b): b.cmd('open', urls=[A + '/hang'])                     # 엔진을 만드는 바로 그때
@state
def inner(b): b.go('now://settings'); time.sleep(.5)
@state
def worker(b): b.go('http://localhost:%d/sw' % s.port); time.sleep(1); b.cmd('go', url='http://localhost:%d/plain' % s.port); time.sleep(1)
@state
def twice(b): b.go(A + '/plain'); typed(b, A + '/never'); time.sleep(.15)
@state
def paused(b): b.go(A + '/plain'); b.cmd('t.cdp', m='Debugger.enable'); b.cmd('t.cdp', m='Debugger.pause'); b.cmd('t.cdp', m='Runtime.evaluate', a='{"expression":"setTimeout(()=>{let a=1;a++},0)"}'); time.sleep(.5)
@state
def backed(b): b.go(A + '/plain'); b.go(A + '/two'); b.cmd('t.key', k='Alt+Left'); time.sleep(.05)
nt = C.windll.ntdll
def freeze(b, kinds, on):
    for p in b.cmd('t.procs')['l'] if on else b.froze:
        if on and p['k'] not in kinds: continue
        h = k.OpenProcess(0x800, False, int(p['pid'])); (nt.NtSuspendProcess if on else nt.NtResumeProcess)(W.HANDLE(h)); k.CloseHandle(W.HANDLE(h)); on and b.__dict__.setdefault('froze', []).append(p)
@state
def frozen(b): b.go(A + '/plain'); b.froze = []; freeze(b, KINDS, True); assert b.froze                                  # 페이지 프로세스가 통째로 멎음
@state
def napped(b): b.go(A + '/plain'); b.froze = []; freeze(b, KINDS | {'Browser', 'Gpu', 'Utility'}, True); time.sleep(4); freeze(b, None, False); time.sleep(.1)      # PC 가 잠들었다 깸
@state
def deaf1(b): b.go(A + '/plain'); b.cmd('t.deaf', n=1)
@state
def deaf2(b): b.go(A + '/plain'); b.cmd('t.deaf', n=2)
KINDS = {'Renderer'}
def click(b, x, y): [b.cmd('t.cdp', m='Input.dispatchMouseEvent', a=json.dumps({'type': k, 'x': x, 'y': y, 'button': 'left', 'buttons': n, 'clickCount': 1})) for k, n in (('mousePressed', 1), ('mouseReleased', 0))]
ASK = {'hungask', 'dirty'}      # 나갈지 물어보는 것이 맞는 곳
def one(b, n, tag=''):
    try: S[n](b)
    except Exception as e: print('   준비', n, type(e).__name__, str(e)[:100])
    g, t, x = arrive(b, 2 if n == 'dirty' else WAIT)
    if not g and n in ASK: b.cmd('t.ask', do='ok'); g = b.until(lambda: b.cur()['t'] == 'to%d' % N[0], WAIT)
    if n == 'stillmin': mini(b, False)
    return g, t, x
if __name__ == '__main__':
    for st in ('normal', 'connet'):
        for n in [x for x in ARG or S if x != 'more']:
            for again in range(4):
                b = Browser('go_' + st, opts={'style': st, 'https': 'off', 'sleep.on': True})
                try: g, t, x = one(b, n); ok(g, '%s · %s' % (st, n), (t, x, b.cmd('t.rescue').get('r'))); again = 9
                except Hand: print('   (사람 손이 닿음, 다시)')
                except Exception as e: ok(False, '%s · %s' % (st, n), type(e).__name__ + ' ' + str(e)[:120]); again = 9
                try: b.quit()
                except Exception: pass
                if again == 9: break
    if REST or 'more' in ARG:
        for st in ('normal', 'connet'):
            b = Browser('go_more', opts={'style': st, 'https': 'off'}); b.go(A + '/plain'); hung(b); b.cmd('t.rescue'); g, t, x = arrive(b); ok(g and 'renew' in b.cmd('t.rescue')['r'], st + ': 멈춘 페이지는 엔진을 새로 만들어 감', x); b.cmd('t.key', k='Alt+Left'); ok(b.until(lambda: b.cur()['t'] == '멈춤', 8), st + ': 그래도 뒤로 가기가 됨', b.cur()['t']); b.cmd('t.key', k='Alt+Left'); ok(b.until(lambda: b.cur()['t'] == '보통', 8), st + ': 그 앞으로도', (b.cur()['t'], b.cur()['past']))
            b.cmd('t.deaf', n=9); b.cmd('t.sug', open=True, s=''); b.cmd('t.sug', ch=A + '/to900'); b.cmd('t.sug', real='Enter'); ok(b.until(lambda: b.cur()['notice'], 20), st + ': 끝내 안 되면 말로 알림', b.cur()['notice']); b.cmd('t.deaf', n=0); g, t, x = arrive(b); ok(g, st + ': 그 뒤에 다시 치면 감', x)
            typed(b, A + '/to901'); typed(b, A + '/to902'); ok(b.until(lambda: b.cur()['t'] == 'to902', 8), st + ': 두 번 치면 나중 것', b.cur()['t']); b.cmd('t.sug', open=True, s=''); b.cmd('t.sug', ch=A + '/stream'); b.cmd('t.sug', real='Enter'); time.sleep(.5); b.cmd('t.tstop'); time.sleep(3); ok(not b.cur()['load'] and not b.cur()['notice'], st + ': 사용자가 멈추면 다시 가지 않음', (b.cur()['load'], b.cur()['notice'])); n = len(s.hits('/two')); b.go(A + '/two'); b.cmd('t.rescue'); b.cmd('t.sug', open=True, s=''); b.cmd('t.sug', ch=A + '/two#x'); b.cmd('t.sug', real='Enter'); time.sleep(4); ok(len(s.hits('/two')) == n + 1 and b.cmd('t.rescue')['r'] in ('', None), st + ': 같은 페이지 안의 자리는 다시 받지 않음', (len(s.hits('/two')) - n, b.cur()['u'][-8:]))
            b.cmd('t.rescue'); b.cmd('t.authwait', ms=6000); b.cmd('t.sug', open=True, s=''); b.cmd('t.sug', ch=A + '/basic'); b.cmd('t.sug', real='Enter'); time.sleep(5); ok(not b.cmd('t.rescue')['r'], st + ': 이름과 암호를 묻는 동안 엔진을 바꾸지 않음'); ok(b.until(lambda: b.cur()['t'] == '들어옴', 10), st + ': 넣으면 열림', b.cur()['t'])
            # 주소 칸의 Enter 가 길게 눌려 떠나는 페이지로 흘러듦: 그 페이지의 검색 칸이 먼저 보내지려 함
            for z in range(5): b.go(A + '/form'); click(b, 40, 20); time.sleep(.2); N[0] += 1; typed(b, A + '/to%dw' % N[0]); [b.cmd('t.cdp', m='Input.dispatchKeyEvent', a=json.dumps({'type': 'keyDown', 'key': 'Enter', 'code': 'Enter', 'windowsVirtualKeyCode': 13, 'text': '\r', 'autoRepeat': k_ > 0})) for k_ in range(3)]; time.sleep(1); ok(b.until(lambda: b.cur()['t'] == 'to%dw' % N[0], 8), st + ': 길게 누른 Enter 가 페이지로 가도 친 주소로 %d' % z, b.cur()['t'])
            b.go(A + '/plain'); b.cmd('t.held', ms=1500); typed(b, A + '/two'); time.sleep(.5); q = b.cmd('t.where'); ok(not q['page'], st + ': Enter 를 떼기 전에는 페이지로 옮겨 가지 않음', q); time.sleep(1.6); b.cmd('t.held', ms=0); ok(b.cur()['t'] == '둘', st + ': 길게 눌러도 감', b.cur()['t'])
            # 엔진이 준비되는 동안 치고 있던 글을 빼앗지 않음
            b.cmd('open', urls=[A + '/plain?z']); b.cmd('t.sug', open=True, s=''); b.cmd('t.sug', ch=A + '/to9'); time.sleep(2.5); r = b.cmd('t.sug'); ok(r['edit'] and r['typed'].endswith('/to9'), st + ': 페이지가 열려도 치던 칸은 그대로', (r['edit'], r['typed'])); b.cmd('t.sug', ch='03'); b.cmd('t.sug', real='Enter'); ok(b.until(lambda: b.cur()['t'] == 'to903', 8), st + ': 이어서 치고 Enter', b.cur()['t'])
            b.cmd('t.set', k='search.engine', v='google'); b.cmd('t.sug', open=True, s=''); r = b.cmd('t.ime', s='한글', k=''); r2 = b.cmd('t.sug')['typed']; b.cmd('t.sug', real='Enter'); ok(b.until(lambda: '%ED%95%9C%EA%B8%80' in b.cur()['u'].upper() or '한글' in b.cur()['t'] or '한글' in str(b.cur()), 8), st + ': 한글 조합 중에 Enter', (r['r'], r2, b.cur()['u'])); L = open(b.dir + '/log.txt', encoding='utf-8-sig').read(); ok('떠나지 않음' in L and '127.0.0.1' not in ''.join(l for l in L.split('\n') if '친 주소' in l or '새로 만들어' in l), st + ': 까닭은 남기고 주소는 남기지 않음'); b.quit()
    if LONG:
        random.seed(7); b = Browser('go_long', opts={'style': 'connet', 'https': 'off', 'sleep.on': True}); [b.cmd('open', urls=[A + '/plain?%d' % i]) for i in range(30)]; miss = []; hands = 0; T = []; L = [n for n in S if n not in ('crashed', 'making', 'fresh')]
        for i in range(200):
            n = random.choice(L + ['crashed'] if i % 10 == 0 else L); 
            try: g, t, x = one(b, n)
            except Hand: hands += 1; [b.cmd('close', tab=q['id']) for q in b.st()['tabs'] if q['t'] == 'to%d' % N[0]]; continue
            T.append(t); g or miss.append((i, n, x)); g or print('MISS', i, n, x)
            if len(b.st()['tabs']) > 45: [b.cmd('close', tab=q['id'], ask=False) for q in b.st()['tabs'][30:44] if not q['cur']]
        ok(not miss, '탭 30개로 섞어서 200번', (len(miss), miss[:5])); print('   걸린 시간: 가운데 %.1f, 가장 긴 %.1f · 사람 손 %d' % (sorted(T)[len(T) // 2], max(T), hands)); b.quit()
    print('exit', OK); sys.exit(OK[1])
