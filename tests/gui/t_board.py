"""모음판: 글 · 그림 · 링크 · 표의 줄 넣기, 끌어다 놓기, 있던 자리로, 차례 · 옮기기 · 지우기 · 되돌리기, 표 · 비교, 내보내기 · 가져오기, 비공개"""
from drv import *
import struct, zlib, zipfile, csv, io
H = 'text/html; charset=utf-8'; SH = '--shot' in sys.argv; EN = '--en' in sys.argv
def png(w=120, h_=80, c=(15, 157, 138)):
    raw = b''.join(b'\0' + bytes(c) * w for _ in range(h_)); f = lambda t, d: struct.pack('>I', len(d)) + t + d + struct.pack('>I', zlib.crc32(t + d)); return b'\x89PNG\r\n\x1a\n' + f(b'IHDR', struct.pack('>IIBBBBB', w, h_, 8, 2, 0, 0, 0)) + f(b'IDAT', zlib.compress(raw)) + f(b'IEND', b'')
T_ = lambda n, p, w: '<title>%s 의자</title><style>body{font:16px sans-serif;margin:30px}td,th{border:1px solid #bbb;padding:6px 14px}table{border-collapse:collapse}</style><h1>%s 의자</h1><p id=a>앉는 부분이 넓고 <b>등받이</b>가 높습니다. 조립은 십 분이면 됩니다.</p><img id=im src="/p.png" alt="%s 의자 사진"><p><a id=ln href="/two">다른 의자 보기</a></p><div style="height:1500px"></div><p>같은 글입니다. 첫째.</p><p id=b>같은 글입니다. 둘째.</p><table><thead><tr><th>이름</th><th>값</th><th>무게</th></tr></thead><tbody><tr id=r><td>%s 의자</td><td>%s</td><td>%s</td></tr></tbody></table><div style="height:900px"></div>' % (n, n, n, n, p, w)
s = Site({'/one': (H, T_('파란', '12,900원', '4 kg')), '/two': (H, T_('검은', '9,900원', '4 kg')), '/three': (H, '<p>다른 곳</p>'), '/p.png': ('image/png', png())})
b = Browser('board', opts={'style': 'connet', 'style.picked': True}); b.cmd('t.size', w=1240, h=820, x=60, y=40); B = lambda **a: b.cmd('t.board', **a); ev = lambda js: B(do='ev', js=js).get('r')
b.go(s.a + '/one'); ok(not os.path.exists(os.path.join(b.dir, 'profiles', 'main', 'board')), '쓰지 않으면 파일도 없음')
sel = lambda q: b.ev('(()=>{const e=document.querySelector(%r);e.scrollIntoView({block:"center"});getSelection().selectAllChildren(e);const r=e.getBoundingClientRect();return [r.x+20,r.y+r.height/2]})()' % q); mid = lambda q: b.ev('(()=>{getSelection().removeAllRanges();const e=document.querySelector(%r);e.scrollIntoView({block:"center"});const r=e.getBoundingClientRect();return [r.x+20,r.y+r.height/2]})()' % q)
add = lambda k_, p, **a: B(do='add', k=k_, x=p[0], y=p[1], **a).get('r')
r = add('text', sel('#a')); ok(r and r['text'].startswith('앉는 부분이') and r['url'] == s.a + '/one' and r['title'] == '파란 의자' and r['spot']['q'], '글', r); r = add('text', sel('#b')); ok('둘째' in r['text'] and '첫째' in r['spot']['pre'], '앞뒤 글도 기억', r['spot'])
n0 = len(s.hits('/p.png')); r = add('image', mid('#im'), src=s.a + '/p.png'); ok(r and r['k'] == 'image' and r['file'].endswith('.png') and r['text'] == '파란 의자 사진', '그림', r); ok(len(s.hits('/p.png')) == n0, '그림을 다시 받지 않음'); ok(open(os.path.join(b.dir, 'profiles', 'main', 'board', 'files', r['file']), 'rb').read() == png(), '받은 그대로')
r = add('link', mid('#ln'), href=s.a + '/two'); ok(r and r['href'] == s.a + '/two' and r['text'] == '다른 의자 보기' and r['url'] == s.a + '/one', '링크', r); r = add('row', mid('#r td')); ok(r and r['cols'] == ['파란 의자', '12,900원', '4 kg'] and r['heads'] == ['이름', '값', '무게'], '표의 줄', r); tw = r['id']; ok(EN or '넣었습니다' in b.st()['toast'], '한 줄 알림', b.st()['toast'])
b.go(s.a + '/two'); add('row', mid('#r td')); b.cmd('act', id='board'); ok(b.until(lambda: ev('document.querySelectorAll(".bi").length') == 6), '옆 칸', ev('document.body.innerText'))
if SH: time.sleep(.5); b.shot('b_side.png')
mid('#im'); B(do='drop', drag='#im', text='주소'); ok(b.until(lambda: B()['l'][-1]['k'] == 'image' and B()['l'][-1]['url'] == s.a + '/two'), '페이지에서 끌어다 놓은 그림', B()['l'][-1]); B(do='del1'); sel('#a'); B(do='drop', drag='#a b', text='x'); ok(b.until(lambda: B()['l'][-1].get('text', '').startswith('앉는') and B()['l'][-1]['url'] == s.a + '/two'), '끌어다 놓은 글', B()['l'][-1]); B(do='del1')
B(do='drop', text='다른 프로그램의 글'); ok(b.until(lambda: B()['l'][-1]['text'] == '다른 프로그램의 글') and 'url' not in B()['l'][-1], '바깥에서 놓은 글'); f = os.path.join(TMP, 'dropme.png'); open(f, 'wb').write(png(60, 60, (200, 60, 40))); B(do='drop', file=f); ok(b.until(lambda: B()['l'][-1]['k'] == 'image' and B()['l'][-1]['text'] == 'dropme'), '바깥에서 놓은 그림')
ok(b.until(lambda: ev('[...document.querySelectorAll(".pic")].filter(i=>i.complete&&i.naturalWidth>0).length') == 2), '그림이 보임')
# 있던 자리로
it = B()['l']; b.go(s.a + '/three'); n = len(b.st()['tabs']); ev('call("board.jump",%s)' % json.dumps(it[1]['id'])); ok(b.until(lambda: b.cur()['u'] == s.a + '/one' and B()['mark'] == '같은글입니다.둘째.' or '둘째' in (B()['mark'] or '')), '같은 글이 둘이면 앞뒤로 가림', B()['mark']); y = b.ev('scrollY'); ok(y > 900, '그 자리로 내려감', y); ev('call("board.jump",%s)' % json.dumps(it[0]['id'])); ok(b.until(lambda: '앉는' in (B()['mark'] or '')) and len(b.st()['tabs']) == n + 1, '열린 탭을 다시 씀')
# 차례 · 지우기 · 되돌리기 · 다른 모음판
ids = lambda: [x['id'] for x in B()['l']]; a = ids(); ev('(async()=>{const d=await call("board");await call("board.move",["%s"],d.cur,"%s")})()' % (a[4], a[0])); ok(ids()[0] == a[4], '옮기기'); ev('call("board.del",["%s","%s"])' % (a[0], a[1])); ok(len(ids()) == 6, '지우기'); ev('call("board.undo")'); ok(len(ids()) == 8 and ids()[0] == a[4], '되돌리기')
ev('call("board.note","4 kg 이하만")'); ok(B()['l'][-1]['k'] == 'note', '쪽지'); ev('(async()=>{const d=await call("board");globalThis.b0=d.cur;await call("board.new","둘째 판")})()'); ok(B()['l'] == [], '새 모음판'); ev('call("board.cur",b0)'); ok(len(ids()) == 9, '돌아옴')
# 크게 보기: 표, 비교
b.cmd('act', id='board'); b.go('now://board'); ok(b.until(lambda: b.ev('document.querySelectorAll(".bi").length') == 9), '크게 보기')
if SH: time.sleep(.5); b.shot('b_page.png')
click = lambda t: b.ev('(()=>{const e=[...document.querySelectorAll("button")].find(x=>x.textContent.trim().startsWith(%s)&&x.offsetParent);if(e)e.click();return !!e})()' % json.dumps(t)); click('View as table' if EN else '표로 보기'); ok(b.until(lambda: b.ev('document.querySelectorAll(".cmp tr").length') == 3), '표'); b.ev('document.querySelectorAll(".cmp th button")[1].click()'); ok('9,900' in b.ev('document.querySelectorAll(".cmp tr")[1].innerText'), '숫자로 차례 맞추기'); ok(b.ev('document.querySelectorAll(".cmp td.same").length') == 2, '같은 값은 흐리게')
if SH: b.shot('b_table.png')
click('View as cards' if EN else '카드로 보기'); b.ev('[...document.querySelectorAll(".bi.k-row input")].forEach(x=>x.click())'); click('Compare' if EN else '비교'); ok(b.until(lambda: b.ev('document.querySelectorAll("dialog tr.dif").length') == 2 and b.ev('document.querySelectorAll("dialog tr.same").length') == 1), '비교', b.ev('(document.querySelector("dialog")||{}).innerText'))
if SH: b.shot('b_cmp.png')
b.ev('document.querySelector("dialog").close()')
# 파일
dl = os.path.join(b.dir, 'downloads'); g = lambda k_: next((os.path.join(dl, x) for x in os.listdir(dl) if x.endswith('.' + k_)), None) if os.path.isdir(dl) else None
for k_ in ('md', 'html', 'csv', 'cnboard'): b.ev('call("board").then(d=>call("board.export",d.cur,"%s"))' % k_); ok(b.until(lambda: g(k_)), '저장 ' + k_)
m = open(g('md'), encoding='utf-8').read(); ok('| 파란 의자 | 12,900원 | 4 kg |' in m and '> 앉는' in m and os.path.isdir(g('md')[:-3] + '_files'), 'Markdown', m[:200]); h_ = open(g('html'), encoding='utf-8').read(); ok(h_.count('data:image/png') == 2 and '<th>무게</th>' in h_, 'HTML'); c = list(csv.reader(open(g('csv'), encoding='utf-8-sig'))); ok(any('12,900원' in x for x in c) and len(c) == 10 and len({len(x) for x in c}) == 1, 'CSV', c[:3])
z = zipfile.ZipFile(g('cnboard')); d = json.loads(z.read('board.json')); ok(d['kind'] == 'connet-board' and len(d['items']) == 9 and len([x for x in z.namelist() if x.startswith('files/')]) == 2, '모음판 파일')
q = os.path.join(TMP, 'in.cnboard'); o = zipfile.ZipFile(q, 'w'); w_ = dict(d, boards=[{'id': 'zz1', 'name': '받은 판', 'm': 1}], items=[dict(d['items'][0], id='n1', b='zz1'), {'id': 'n2', 'b': 'zz1', 'k': 'image', 'file': 'a' * 64 + '.png', 'm': 1, 'at': 1, 'pos': 1}, {'id': 'n3', 'b': 'zz1', 'k': 'link', 'href': 'javascript:alert(1)', 'm': 1}]); o.writestr('board.json', json.dumps(w_)); o.writestr('files/' + 'a' * 64 + '.png', b'<html>not a picture</html>'); o.close()
b.cmd('t.file', s=q.replace('\\', '/')); r = b.ev('call("board.import",false)'); ok(r and r['names'] == ['받은 판'], '가져오기 전에 보여 줌', r); b.ev('call("board.import",true)'); ok([x['id'] for x in B()['l']] == ['n1'], '속인 그림과 위험한 주소는 빼고 가져옴', B()['l'])
# 메뉴 · 비공개 · 다시 켜기
b.cmd('act', id='private'); time.sleep(1); b.go(s.a + '/one'); r = add('text', sel('#a')); ok(r and 'url' not in r and 'title' not in r and 'spot' not in r, '비공개 탭은 출처를 남기지 않음', r); b.quit()
b = Browser('board', fresh=False); b.go(s.a + '/one'); ok(len(B()['l']) == 2, '다시 켜도 남음'); b.quit(); print(OK)
