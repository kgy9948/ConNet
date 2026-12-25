"""잃지 않기: 쓰던 글이 있는 탭 · 여러 탭 · 창 · 끝내기를 닫기 전에 한 번 묻기, Windows 가 끝날 때 모든 창의 탭 남기기"""
from win import *
H = 'text/html; charset=utf-8'; pg = lambda t, b='': (H, '<!doctype html><title>%s</title><h1>%s</h1>%s' % (t, t, b))
P = {'/a': pg('A'), '/b': pg('B'), '/c': pg('C'), '/d': pg('D'), '/t': pg('T', '<textarea id=t style="width:300px;height:80px"></textarea>'), '/s': pg('S', '<input id=t name=q>'), '/one': pg('ONE', '<input id=t name=nick>'), '/log': pg('LOG', '<form><input id=t name=id><input name=mail id=m><input type=password></form>'),
     '/bu': pg('BU', '<button id=k>k</button><script>onbeforeunload=e=>{e.preventDefault();e.returnValue="x"}</script>'), '/bs': pg('BS', '<script>window.onbeforeunload=()=>"stay"</script>'), '/seen': pg('SEEN', '<script>window.n=0;addEventListener("beforeunload",()=>{n++;})</script>'),
     '/hang': pg('HANG', '<script>onclick=()=>setTimeout(()=>{const e=Date.now()+25000;while(Date.now()<e);},50)</script>'), '/clr': pg('CLR', '<textarea id=t></textarea><button onclick="t.value=\'\'">send</button>')}
s = Site(P); P['/fr'] = pg('FR', '<iframe src="/t" width=500 height=200></iframe>'); b = Browser('leave'); b.cmd('t.size', w=1200, h=760); TT = lambda: [t['t'] for t in b.st()['tabs']]
def go(u): b.cmd('open', urls=[s.a + u]); b.until(lambda: b.cur()['u'].endswith(u) and not b.cur()['load'], 10); time.sleep(.4)
def tap(x=60, y=110): b.cmd('t.pmouse', ev='move down up', x=x, y=y); time.sleep(.25)
def ins(txt, x=60, y=110): tap(x, y); b.cmd('t.cdp', m='Input.insertText', a=json.dumps({'text': txt})); time.sleep(.35)
key = lambda k_: (b.cmd('t.key', k=k_), time.sleep(1))[0]; ask = lambda: b.cmd('t.ask')['on']
b.go(s.a + '/a'); b.go(s.a + '/a')
for u, what in (('/b', '누르기만 한 페이지'), ('/seen', '떠날 때 일만 하는 페이지')): go(u); tap(); key('Ctrl+W'); ok(not ask() and TT() == ['A'], what + ': 묻지 않음', TT())
go('/b'); t0 = time.time(); b.cmd('t.key', k='Ctrl+W'); ok(b.until(lambda: TT() == ['A'], 2) and time.time() - t0 < .6, '평범한 탭은 바로 닫힘', '%.2f' % (time.time() - t0))
go('/s'); ins('날씨'); key('Ctrl+W'); ok(not ask() and TT() == ['A'], '찾기 칸에 친 말: 묻지 않음', TT()); go('/one'); ins('별명'); key('Ctrl+W'); ok(not ask() and TT() == ['A'], '짧은 칸 하나: 묻지 않음', TT())
go('/clr'); ins('hello'); b.ev("document.querySelector('button').click()"); key('Ctrl+W'); ok(not ask() and TT() == ['A'], '보내서 비워진 칸: 묻지 않음', TT())
go('/bu'); key('Ctrl+W'); ok(not ask() and TT() == ['A'], '손대지 않은 페이지는 스스로 막아도 묻지 않음', TT())
go('/t'); ins('길게 쓴 글'); key('Ctrl+W'); x = b.cmd('t.ask'); ok(x['on'] and x['vis'] and '닫을까요' in x['text'], '쓰던 글: 물어봄', x); b.shot('leave_ask.png'); b.cmd('t.key', k='Ctrl+W'); time.sleep(.5); ok(ask() and len(TT()) == 2, '한 번 더 눌러도 닫히지 않음', TT())
b.cmd('t.ask', do='no'); time.sleep(.3); ok(not ask() and b.ev('t.value') == '길게 쓴 글', '머무르기: 글이 그대로', b.ev('t.value'))
i = b.cur()['id']; b.cmd('select', tab=b.st()['tabs'][0]['id']); time.sleep(.4); b.cmd('close', tab=i); time.sleep(1); ok(ask() and b.cur()['id'] == i, '뒤에 있던 탭이면 앞으로 가져와 물음', b.cur()['t']); b.cmd('t.ask', do='ok'); time.sleep(.5); ok(TT() == ['A'], '나가기: 닫힘', TT())
for u in ('/bu', '/bs'): go(u); tap(); key('Ctrl+W'); ok(ask(), '페이지가 스스로 막음 ' + u); b.cmd('t.ask', do='ok'); time.sleep(.5); ok(TT() == ['A'], '나가기 ' + u, TT())
go('/fr'); ins('틀 안의 글', 50, 205); key('Ctrl+W'); ok(ask(), '틀(iframe) 안의 글'); b.cmd('t.ask', do='ok'); time.sleep(.5)
go('/hang'); tap(); time.sleep(.6); t0 = time.time(); b.cmd('t.key', k='Ctrl+W'); ok(b.until(lambda: TT() == ['A'], 5), '멈춘 페이지도 닫힘', '%.1f초' % (time.time() - t0))
go('/t'); ins('재우지 말 것'); i = b.cur()['id']; b.cmd('select', tab=b.st()['tabs'][0]['id']); time.sleep(.3); r = b.cmd('sleep', tab=i); b.cmd('free'); time.sleep(.3); ok(next(t for t in b.st()['tabs'] if t['id'] == i)['s'] == 'Live', '쓰던 탭은 재우거나 내리지 않음', r)
# 여러 탭 · 창 · 끝내기: 물음은 한 번
go('/bu'); tap(); b.cmd('t.leave', yes=False, zero=True); ids = [t['id'] for t in b.st()['tabs']]; b.cmd('select', tab=ids[0]); time.sleep(.3); b.cmd('act', id='closeright'); time.sleep(1.2); r = b.cmd('t.leave'); ok(r['ask'].count('저장하지 않은') == 1 and '2개' in r['ask'] and '· T' in r['ask'] and len(TT()) == 3, '여러 탭: 한 번만, 이름과 함께', r['ask'])
b.cmd('t.leave', yes=True, zero=True); b.cmd('act', id='closeright'); time.sleep(1.2); ok(TT() == ['A'], '닫기를 고르면 모두', TT())
b.cmd('open', urls=[s.a + '/t'], window=True); b.until(lambda: b.cur()['t'] == 'T' and not b.cur()['load']); time.sleep(.5); ins('창의 글'); b.cmd('t.leave', yes=False, zero=True, close=True); time.sleep(1.2); r = b.cmd('t.leave'); ok(r['windows'] == 2 and '저장하지 않은' in r['ask'], '창 닫기: 물어봄, 취소하면 남음', r); ok(b.ev('t.value') == '창의 글', '글도 그대로')
b.cmd('quit', ask=True); time.sleep(1.5); ok(b.cmd('t.leave')['windows'] == 2, '끝내기: 취소하면 그대로'); b.cmd('t.leave', yes=True, zero=True, close=True); time.sleep(1.5); r = b.cmd('t.leave'); ok(r['windows'] == 1, '창 닫기: 닫기를 고르면 닫힘', r['windows'])
go('/t'); ins('끝'); b.cmd('t.leave', yes=True, zero=True); b.cmd('quit', ask=True); ok(b.gone(10), '끝내기를 고르면 끝남')
# ── Windows 가 끝날 때 (창 소식만 보냄. 진짜로 끄지 않음) ──
J = lambda n: json.load(open(os.path.join(TMP, n, 'session.json'), encoding='utf-8')); US = lambda n: sorted(sorted(t['u'][-2:] for t in w['tabs']) for w in J(n)['windows'])
def two(n):
    x = Browser(n); x.go(s.a + '/a'); x.cmd('open', urls=[s.a + '/t']); x.until(lambda: x.cur()['t'] == 'T'); x.cmd('open', urls=[s.a + '/c'], window=True); x.cmd('open', urls=[s.a + '/d']); x.until(lambda: x.cur()['t'] == 'D' and not x.cur()['load']); time.sleep(.6); return x
def end(x, yes=1):
    hs = tops(x.pid); ans = [tell(h, 0x11) for h in hs if text(h).endswith('- ConNet')]
    for h in hs: tell(h, 0x16, yes)
    return ans
WANT = [['/a', '/t'], ['/c', '/d']]; b = two('end1'); b.cmd('open', urls=[s.a + '/b'], private=True); time.sleep(1.5)
i = next(t['id'] for w_ in [0] for t in b.st()['tabs']); t0 = time.time(); r = end(b); ok(all(z == (True, 1) for z in r) and time.time() - t0 < 4, '끝내도 된다고 바로 답함', r); g = b.gone(8); time.sleep(.3); ok(US('end1') == WANT and J('end1')['clean'], '두 창의 탭이 모두 남음, 비공개 창은 저장 안 함', US('end1'))
b = Browser('end1', fresh=False); b.until(lambda: b.st()['windows'] == 2, 8); ok(b.st()['windows'] == 2, '다시 켜면 두 창', b.st()['windows']); end(b, 0); time.sleep(.5); ok(b.st()['windows'] == 2, '취소되면 그대로 씀'); b.cmd('open', urls=[s.a + '/b']); ok(b.until(lambda: sum(len(w_) for w_ in US('end1')) == 5 and not J('end1')['clean'], 20), '취소된 뒤에도 계속 저장', US('end1'))
b.cmd('t.leave', close=True); time.sleep(1)
try: b.cmd('t.leave', close=True)
except ValueError: pass   # 마지막 창이라 답하기 전에 끝날 수 있음
b.gone(8)
b = Browser('end2'); b.go(s.a + '/t'); b.cmd('t.pmouse', ev='move down up', x=60, y=110); b.cmd('t.cdp', m='Input.insertText', a=json.dumps({'text': 'x'})); time.sleep(.4); r = end(b); ok(r and r[0] == (True, 1) and b.gone(8), '쓰던 글이 있어도 Windows 끄기를 막지 않음', r); ok(US('end2') == [['/t']], '창 하나', US('end2'))
b = Browser('end2', fresh=False, args='--private'); time.sleep(1); n = b.st(); r = end(b); b.gone(8); ok(any('/t' in w_ for w_ in US('end2')), '비공개 창만 있을 때 끄면 앞서 저장한 탭이 지워지지 않음', US('end2'))
print('exit', OK); sys.exit(OK[1])
