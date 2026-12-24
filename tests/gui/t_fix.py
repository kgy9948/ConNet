"""페이지 고치기: 눌러 고르기, 숨기기, 글(그림은 그대로), 색, 끌어 옮기기, 모서리로 크기, 범위, 되돌리기, 원래 모습, 늦게 생긴 부분, 뒤로 가기, 목록, 내보내기 · 가져오기, 비공개"""
from drv import *
H = 'text/html; charset=utf-8'; SH = '--shot' in sys.argv
P = '<title>%s</title><style>body{font:16px sans-serif;margin:30px}.card{width:300px;padding:12px;border:1px solid #ccc;margin:12px 0}</style><h1 id="head">오늘의 소식</h1><div class="ad">광고 자리입니다</div><button class="go"><svg width=16 height=16><circle cx=8 cy=8 r=7 fill=teal></svg> 구독하기</button><div class="card main">첫 글 내용</div><div class="card side">옆 글 내용</div><div id="late"></div><a href="/b">다음</a><script>window.n=0;setInterval(()=>{if(late.childElementCount<1)late.innerHTML="<p class=tick>늦은 글</p>"},500);document.addEventListener("click",e=>{window.n++;(window.nt=window.nt||[]).push(e.target.localName+" "+(e.target.id||e.target.className||"")+" "+e.clientX+","+e.clientY)},true)</script>'
s = Site({'/a': (H, P % 'A'), '/b': (H, P % 'B'), '/c': (H, '<title>C</title>c')})
b = Browser('fix', opts={'style': 'connet', 'style.picked': True, 'theme': 'dark' if '--dark' in sys.argv else 'light'}); b.cmd('t.size', w=1200, h=800, x=60, y=40)
F = lambda **a: b.cmd('t.fix', **a); vis = lambda q: b.ev('(e=>!!e&&e.getClientRects().length>0)(document.querySelector(%r))' % q); cs = lambda q, k_: b.ev('getComputedStyle(document.querySelector(%r)).%s' % (q, k_))
def at(q): return b.ev('(()=>{const r=document.querySelector(%r).getBoundingClientRect();return [r.x+Math.min(20,r.width/2),r.y+r.height/2]})()' % q)
def click(x, y): b.cmd('t.pmouse', ev='move', x=x, y=y); time.sleep(.06); b.cmd('t.pmouse', ev='down up', x=x, y=y); time.sleep(.25)
def press(t):
    l = b.until(lambda: next((x for x in F()['ed']['b'] if x[0].startswith(t)), None), 5)
    if not l: print('no button', t, str(F()['ed'])[:200]); return
    click(l[1], l[2])
def drag(x, y, dx, dy):
    b.cmd('t.pmouse', ev='move', x=x, y=y); b.cmd('t.pmouse', ev='down', x=x, y=y)
    for i in range(1, 6): b.cmd('t.pmouse', ev='drag', x=x + dx * i / 5, y=y + dy * i / 5)
    b.cmd('t.pmouse', ev='up', x=x + dx, y=y + dy); time.sleep(.35)
b.go(s.a + '/a'); b.until(lambda: vis('.tick')); r = F(); ok(not r['mem'] and not os.path.exists(os.path.join(b.dir, 'profiles', 'main', 'fixes.json')), '쓰지 않으면 페이지에 아무것도 없음')
b.cmd('act', id='fixpage'); ok(b.until(lambda: F()['ed']), '고치기 시작'); click(*at('.ad')); e = F()['ed']; ok(e['sel'] == 'div.ad' and e['pal'], '눌러 고르기', e['sel']); ok(b.ev('n') == 0, '페이지는 눌리지 않음')
if SH: b.shot('x_pick.png')
press('숨기기'); ok(b.until(lambda: not vis('.ad')), '숨기기'); l = F()['l']; ok(l[0]['do'] == 'hide' and l[0]['path'] == '' and l[0]['was'] == '광고 자리입니다', '규칙', l)
click(*at('.go')); ok(F()['ed']['sel'].endswith('svg'), '그림 안쪽이 아니라 그림째로', F()['ed']['sel']); press('더 넓게'); press('글 바꾸기'); time.sleep(.2);
if SH: b.shot('x_text.png')
r = b.cmd('t.cdp', m='Input.insertText', a=json.dumps({'text': '새 소식 받기'})); press('바꾸기'); ok(b.until(lambda: b.ev('document.querySelector(".go").innerText.trim()') == '새 소식 받기'), '글 바꾸기', b.ev('document.querySelector(".go").outerHTML')); ok(b.ev('!!document.querySelector(".go svg")') and F()['l'][1]['do'] == 'name', '그림은 그대로')
click(*at('#head')); press('색'); 
if SH: b.shot('x_color.png')
press('#c62828'); ok(b.until(lambda: cs('#head', 'color') == 'rgb(198, 40, 40)'), '색', cs('#head', 'color')); press('다 됐음')
click(900, 520); x, y = at('.main'); drag(x, y, 200, 40); ok(b.until(lambda: cs('.main', 'translate') == '200px 40px'), '끌어 옮기기', cs('.main', 'translate')); g = F()['ed']['g']; w0 = b.ev('document.querySelector(".main").offsetWidth'); drag(g[0], g[1], 60, 30); ok(b.until(lambda: b.ev('document.querySelector(".main").offsetWidth') == w0 + 60), '모서리로 크기', (w0, b.ev('document.querySelector(".main").offsetWidth')))
if SH: b.shot('x_edit.png')
press('이 페이지만'); press('+'); ok(b.until(lambda: abs(float(cs('.main', 'zoom')) - 1.1) < .01), '크게', cs('.main', 'zoom')); l = F()['l']; ok(l[-1]['do'] == 'zoom' and l[-1]['path'] == '/a', '이 페이지만', l[-1]); n = len(l)
press('되돌리기'); ok(len(F()['l']) == n - 1 and b.until(lambda: float(cs('.main', 'zoom')) == 1), '되돌리기'); press('원래 모습'); ok(b.until(lambda: vis('.ad') and '구독하기' in b.ev('document.querySelector(".go").innerText') and cs('.main', 'translate') == 'none'), '원래 모습'); press('원래 모습'); ok(b.until(lambda: not vis('.ad')), '다시 고친 모습')
click(*at('.tick')); press('글 바꾸기'); b.cmd('t.cdp', m='Input.insertText', a=json.dumps({'text': '고친 늦은 글'})); press('바꾸기'); b.until(lambda: b.ev('document.querySelector(".tick").textContent') == '고친 늦은 글'); b.ev('late.innerHTML=""'); ok(b.until(lambda: b.ev('(document.querySelector(".tick")||{}).textContent') == '고친 늦은 글', 6), '나중에 다시 생겨도 적용')
press('끝'); ok(not F()['on'] and F()['ed'] is None, '끝'); click(*at('#head')); ok(b.ev('n') == 1, '끝나면 페이지가 눌림', b.ev('nt'))
b.go(s.a + '/b'); ok(b.until(lambda: not vis('.ad') and '새 소식 받기' in b.ev('document.querySelector(".go").innerText')), '같은 사이트의 다른 페이지에도'); b.go(s.b + '/b'); time.sleep(.8); ok(vis('.ad'), '다른 사이트는 그대로'); b.go(s.a + '/a'); b.go(s.a + '/c'); hid = next(x['id'] for x in F()['l'] if x['do'] == 'hide'); F(do='turn', id=hid, on=False); b.cmd('act', id='back'); ok(b.until(lambda: vis('.ad') and '새 소식 받기' in b.ev('document.querySelector(".go").innerText')), '뒤로 가도 지금 규칙으로'); F(do='turn', id=hid, on=True); ok(b.until(lambda: not vis('.ad')), '켜면 바로')
ok('이 페이지에서 고친 것' in ' '.join(b.cmd('t.menu', open='site')['items']), '사이트 메뉴'); b.go('now://fixes'); t = b.until(lambda: (lambda q: q if '숨김' in q else None)(b.ev('document.body.innerText'))); ok(t and '옮김: 오른쪽으로 200, 아래로 40' in t and '글 바꿈: “새 소식 받기”' in t and '사이트 전체' in t, '목록', t and t[:300])
if SH: time.sleep(.6); b.shot('x_list.png')
n = len(F()['l']); b.ev('call("fix.export","")'); p = os.path.join(b.dir, 'downloads', 'ConNet.cnfix'); ok(b.until(lambda: os.path.exists(p)), '내보내기'); d = json.load(open(p, encoding='utf-8')); ok(d['kind'] == 'connet-fixes' and len(d['rules']) == n, '파일 형식')
d['rules'] = [dict(d['rules'][0], id='abcd1234', site='localhost'), dict(d['rules'][0], id='bad00001', sel='x{}*{display:none}')]; q = os.path.join(TMP, 'in.cnfix').replace('\\', '/'); json.dump(d, open(q, 'w', encoding='utf-8')); b.cmd('t.file', s=q); b.ev('[...document.querySelectorAll("button")].find(x=>x.textContent.startsWith("가져오기")).click()'); ok(b.until(lambda: '1개를 더합니다' in (b.ev('(document.querySelector("dialog")||{}).innerText') or '')), '가져오기 전에 보여 줌', b.ev('(document.querySelector("dialog")||{}).innerText')); ok(len(F()['l']) == n, '아직 넣지 않음'); b.ev('document.querySelector("dialog button.p").click()'); ok(b.until(lambda: len(F()['l']) == n + 1), '가져오기')
b.go(s.b + '/a'); ok(b.until(lambda: not vis('.ad')), '가져온 규칙 적용'); b.cmd('act', id='private'); time.sleep(1); b.go(s.a + '/a'); b.cmd('act', id='fixpage'); time.sleep(.4); ok(not F()['on'] and '비공개' in b.st()['toast'], '비공개 탭에서는 고치지 않음', b.st()['toast']); b.quit()
b = Browser('fix', fresh=False); b.go(s.a + '/a'); ok(b.until(lambda: not vis('.ad')), '다시 켜도 남음'); b.quit(); print(OK)
