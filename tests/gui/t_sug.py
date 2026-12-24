"""추천: 이어 채우기 · 한글 조합 · 목록 · 지우기와 되돌리기 · 비공개 · 정리 화면 (--shot, --dark, --en)"""
from drv import *
H = 'text/html; charset=utf-8'; SH = '--shot' in sys.argv; TAG = ('_d' if '--dark' in sys.argv else '') + ('_en' if '--en' in sys.argv else ''); EN = '--en' in sys.argv
s = Site({p: (H, '<title>%s</title><body><h1>%s</h1><input id=i>' % (t, t)) for p, t in (('/', '첫 페이지'), ('/blog', '여행 이야기'), ('/find', '검색 결과'))})
shot = lambda n: SH and b.shot('s_%s%s.png' % (n, TAG)); U = lambda **a: b.cmd('t.sug', **a); texts = lambda r: [x['t'] for x in r['l']]
ENG = json.dumps([{'id': 'own1', 'name': '시험 검색', 'url': s.a + '/find?q=%s', 'word': 'zz'}])
def seed():
    for u, t, n, ty in (('https://www.naver.com/', 'NAVER', 9, True), ('https://github.com/', 'GitHub', 7, False), ('https://github.com/kgy9948/sample', 'sample', 4, False), ('https://map.naver.com/p', '네이버 지도', 5, False), ('https://www.google.com/search?q=%EB%82%A0%EC%94%A8%20%EC%84%9C%EC%9A%B8', '', 6, False), ('https://www.google.com/search?q=%EB%82%A0%EC%94%A8%20%EB%B6%80%EC%82%B0', '', 2, False), ('https://www.google.com/search?q=naver%20pay', '', 2, False)): b.cmd('t.learn', u=u, t=t, n=n, typed=ty)
b = Browser('sug' + TAG, opts={'search.engines': ENG, 'search.engine': 'own1'}); b.cmd('t.size', w=1000, h=700); seed()
b.go(s.a + '/blog'); b.go(s.a + '/')
# 빈 칸: 자주 쓰는 것
r = U(open=True, s=''); ok(r['edit'] and 'NAVER' in texts(r) and '날씨 서울' in texts(r), '빈 칸에 자주 쓰는 것', texts(r)); shot('empty')
# 이어 채우기
r = U(ch='na'); ok((r['text'], r['typed'], r['sel']) == ('naver.com', 'na', 'ver.com') and r['got'] == 'https://www.naver.com/', '이어 채움', r); ok(r['l'][0]['u'] == 'https://www.naver.com/' and any('naver pay' == x for x in texts(r)), '맨 위가 갈 곳', texts(r)); shot('inline')
r = U(real='Back'); r = U(); ok(r['text'] == 'na' and not r['got'] and r['l'][0]['u'] != 'https://www.naver.com/', 'Backspace 로 사라짐', (r['text'], texts(r)[:2])); r = U(ch='v'); ok(r['text'] == 'naver.com', '이어 치면 다시'); r = U(real='Delete'); r = U(); ok(r['text'] == 'nav', 'Delete 로 사라짐', r['text']); r = U(ch='x'); ok(r['text'] == 'navx', '맞지 않으면 그대로')
r = U(open=True, s=''); r = U(ch='github.com/'); ok(r['text'] == 'github.com/kgy9948/sample', '길까지 이어 채움', r['text']); r = U(k='Down'); ok(r['at'] == 1 and r['text'] != 'github.com/kgy9948/sample', '아래 화살표는 다음 줄로', (r['at'], r['text'])); r = U(k='Up'); r = U(k='Up'); ok(r['at'] == -1 and r['text'] == 'github.com/', '위로 돌아오면 친 글', (r['at'], r['text']))
# 빨리 치기: 한 글자마다 바로 맞음
r = U(open=True, s=''); [U(ch=c) for c in 'naver.co']; r = U(ch='m'); ok(r['text'] == 'naver.com' and not r['sel'], '끝까지 치면 남는 것이 없음', r['text'])
# 한글 조합 중에는 채우지 않음
r = U(open=True, s=''); z = b.cmd('t.ime', s='날', k=''); r = U(); ok(r['text'] == '날' and not r['got'], '조합한 글은 그대로', (z['r'], r['text'])); ok(texts(r)[1:2] == ['날씨 서울'], '목록은 나옴', texts(r)); r = U(open=True, s=''); r = U(ch='ㄴㅆ'); ok('날씨 서울' in texts(r) and r['text'] == 'ㄴㅆ', '첫소리', texts(r)); shot('cho')
r = U(open=True, s=''); r = U(ch='날씨 '); ok(r['text'].startswith('날씨 서울') and r['sel'] == '서울', '띄어 쓰면 말도 이어 채움', r['text']); shot('word')
# 엔터로 가기: 채운 말 → 검색
b.cmd('t.sug', k='Enter'); ok(b.until(lambda: b.cur()['u'].startswith(s.a + '/find?q=%EB%82%A0%EC%94%A8%20%EC%84%9C%EC%9A%B8') or '날씨' in b.cur()['u'], 8), 'Enter 로 검색', b.cur()['u']); b.until(lambda: not b.cur()['load']); r = b.cmd('t.learn'); ok('날씨 서울' in r['w'] and not any('find' in x for x in r['s']), '찾은 말을 배움', (r['w'], r['s']))
r = U(open=True, s=''); r = U(ch='날씨 '); r = U(real='Back'); r = U(); b.cmd('t.sug', k='Enter'); ok(b.until(lambda: b.cur()['u'].rstrip('/').endswith('q=%EB%82%A0%EC%94%A8') or b.cur()['u'].endswith('q=날씨'), 8), '채운 것을 버리면 친 말로 검색', b.cur()['u'])
# 지우기: × · Shift+Delete · 되돌리기
b.go(s.a + '/'); r = U(open=True, s=''); r = U(ch='날씨'); i = next(k for k, x in enumerate(r['l']) if x['t'] == '날씨 부산'); x = r['l'][i]; b.cmd('t.mouse', c='sug', ev='move', x=x['x'], y=x['y']); shot('del'); b.cmd('t.mouse', c='sug', ev='down up', x=x['x'], y=x['y']); r = U(); ok(r['edit'] and '날씨 부산' not in texts(r) and '날씨 부산' in r['toast'], '× 로 지움 (입력 칸은 그대로)', (r['edit'], texts(r), r['toast'])); shot('gone'); r = U(undo=True); ok('날씨 부산' in texts(r), '되돌리기', texts(r))
r = U(open=True, s=''); r = U(ch='gith'); r = U(k='Shift+Delete'); ok('GitHub' not in texts(r) and r['text'] == 'gith' and 'https://github.com/' not in b.cmd('t.learn')['s'], '채운 줄에서 Shift+Delete', (r['text'], texts(r))); r = U(undo=True); ok('GitHub' in texts(r), '되돌림')
r = U(open=True, s=''); r = U(ch='여행'); ok(any('여행 이야기' == t for t in texts(r)), '제목으로 찾음', texts(r)); r = U(k='Down'); 
while r['at'] >= 0 and r['l'][int(r['at'])]['k'] == '': r = U(k='Down')
r = U(k='Shift+Delete'); ok('여행 이야기' not in texts(r), '고른 줄에서 Shift+Delete', texts(r)); U(undo=True)
r = U(open=True, s=''); r = U(ch='naver p'); r = U(menu=True, i=0, click='Never' if EN else '이 단어 다시'); ok(len(r['items']) >= 3 and 'naver pay' not in texts(r) and 'wnaver pay' in b.cmd('t.learn')['bars'], '다시 추천하지 않기', (r['items'], texts(r))); shot('never')
b.cmd('t.learn', u='https://www.google.com/search?q=naver%20pay', n=5); ok('naver pay' not in b.cmd('t.learn')['w'], '다시 배우지 않음'); U(k='Escape')
# 비공개 창 · 사라지는 탭
n = b.cmd('t.learn')['n']; b.cmd('act', id='gone'); time.sleep(.6); b.go(s.b + '/blog'); r = U(open=True, s=''); ok(not r['l'], '사라지는 탭: 아무것도 보이지 않음', texts(r)); r = U(ch='na'); ok(r['text'] == 'na' and 'NAVER' not in texts(r), '채우지 않음', r['text']); U(ch='zq'); U(k='Enter'); time.sleep(1.2); q = b.cmd('t.learn'); ok(q['n'] == n and not any('localhost' in x for x in q['s']) and 'nazq' not in q['w'], '배우지 않음', (q['n'], n)); b.cmd('close', tab=b.cur()['id']); time.sleep(.4)
b.cmd('open', urls=[s.b + '/blog'], private=True); time.sleep(1.8); ok(b.st()['private'], '비공개 창'); r = U(open=True, s=''); r = U(ch='na'); ok(r['text'] == 'na' and 'NAVER' not in texts(r), '비공개 창: 보이지도 채우지도 않음', texts(r)); ok(b.cmd('t.learn')['n'] == n, '비공개 창: 배우지 않음'); b.cmd('t.key', k='Alt+F4'); b.cmd('close', tab=b.cur()['id']); time.sleep(.8)
# 정리 화면
b.go('now://learned'); b.until(lambda: b.ev('cur') == 'learned'); time.sleep(.5); J_ = lambda js: b.ev('(async()=>{%s})()' % js); L = lambda: J_("return [...document.querySelectorAll('.list .it .t')].map(x=>x.textContent)"); ok('날씨 서울' in L(), '찾는 말 목록', L()); b.cmd('t.shot', path=os.path.join(TMP, 's_page%s.png' % TAG)) if SH else 0
J_("document.querySelectorAll('.list .it input')[0].click();document.querySelectorAll('.list .it input')[1].click()"); time.sleep(.3); b.cmd('t.shot', path=os.path.join(TMP, 's_pick%s.png' % TAG)) if SH else 0; n0 = len(L()); J_("document.querySelector('.bar button.no').click()"); ok(b.until(lambda: len(L()) == n0 - 2, 5), '여러 개 지우기', (n0, len(L()))); J_("document.querySelector('#toast button').click()"); ok(b.until(lambda: len(L()) == n0, 5), '되돌리기', len(L()))
J_("document.querySelectorAll('.scale button')[1].click()"); ok(b.until(lambda: 'naver.com' in L(), 5), '사이트 목록', L()); b.cmd('t.shot', path=os.path.join(TMP, 's_sites%s.png' % TAG)) if SH else 0
J_("[...document.querySelectorAll('.bar button')].at(-1).click()"); time.sleep(.4); b.cmd('t.shot', path=os.path.join(TMP, 's_ask%s.png' % TAG)) if SH else 0; J_("document.querySelector('dialog button.no').click()"); ok(b.until(lambda: not b.cmd('t.learn')['s'], 5) and b.cmd('t.learn')['w'], '사이트 모두 지우기', b.cmd('t.learn')['s'])
J_("document.querySelector('#toast button').click()"); ok(b.until(lambda: 'https://www.naver.com/' in b.cmd('t.learn')['s'], 5), '모두 지운 것도 되돌림'); J_("document.querySelectorAll('.scale button')[2].click()"); ok(b.until(lambda: L() == ['naver pay'], 5), '추천하지 않는 것', L()); b.cmd('t.shot', path=os.path.join(TMP, 's_bars%s.png' % TAG)) if SH else 0; J_("document.querySelector('.list .it button').click()"); ok(b.until(lambda: not b.cmd('t.learn')['bars'], 5), '다시 추천하기')
b.cmd('t.set', k='learn.sites', v=False); r = U(open=True, s=''); r = U(ch='na'); ok(r['got'] is None, '사이트 끔', r['text']); b.cmd('t.set', k='learn.sites', v=True); U(k='Escape'); U(k='Escape')
# ConNet 방식
b.cmd('t.set', k='style', v='connet'); time.sleep(.8); b.go(s.a + '/'); r = U(open=True, s=''); shot('c_empty'); r = U(ch='na'); ok(r['text'] == 'naver.com' and r['l'][0]['u'] == 'https://www.naver.com/', 'ConNet 방식: 이어 채움', (r['text'], texts(r))); shot('c_inline'); r = U(k='Shift+Delete'); ok(r['text'] == 'na' and 'https://www.naver.com/' not in b.cmd('t.learn')['s'], 'ConNet 방식: Shift+Delete', r['text']); r = U(undo=True); ok('https://www.naver.com/' in b.cmd('t.learn')['s'], 'ConNet 방식: 되돌리기')
r = U(open=True, s=''); r = U(ch='날씨'); x = next(x for x in r['l'] if x['t'] == '날씨 부산'); b.cmd('t.mouse', c='entry', ev='move', x=x['x'] - 3, y=x['y']); b.cmd('t.mouse', c='entry', ev='move', x=x['x'], y=x['y']); shot('c_del'); b.cmd('t.mouse', c='entry', ev='down up', x=x['x'], y=x['y']); r = U(); ok(r['edit'] and '날씨 부산' not in texts(r), 'ConNet 방식: ×', texts(r)); r = U(k='Escape'); b.cmd('t.set', k='style', v='normal'); time.sleep(.6)
# 좁은 창
b.cmd('t.size', w=420, h=600); time.sleep(.3); r = U(open=True, s=''); U(ch='na'); shot('narrow'); U(k='Escape'); b.cmd('t.set', k='ui.scale', v=200); b.cmd('t.size', w=1100, h=760); time.sleep(.6); r = U(open=True, s=''); U(ch='na'); shot('big'); U(k='Escape'); b.cmd('t.set', k='ui.scale', v=100); b.cmd('t.size', w=1000, h=700)
# 방문 기록을 지우면 함께, 만 개에서의 빠르기
b.cmd('t.learn', many=10000); r = U(open=True, s=''); r = U(q='날씨', n=30); print('만 개: 찾기 %.2f ms, 이어 채우기 %.2f ms' % (r['ms'], r['best'])); ok(r['ms'] < 20, '빠르기'); U(k='Escape'); b.go('now://settings'); J_("await call('clear',['history'],0)"); q = b.cmd('t.learn'); ok(q['n'] == 0 and q['visits'] <= 1, '방문 기록을 지우면 배운 것도', (q['n'], q['visits'])); print('exit', b.quit(), OK); sys.exit(OK[1])
