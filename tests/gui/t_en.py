"""영어 화면: 내부 페이지 · 메뉴 · 안내에 한국어가 남아 있지 않은지, 넘치는 글이 없는지"""
from drv import *
import re
KO = re.compile('[가-힣]'); H = 'text/html; charset=utf-8'; s = Site({'/': (H, '<title>page</title><p>hello</p><a href="/x">link</a>')})
b = Browser('en', opts={'lang': 'en', 'style': 'connet', 'style.picked': True}); b.cmd('t.size', w=1100, h=760); E = lambda j: b.ev(j); bad = {}
PG = 'settings look shields privacy passwords clear sites search keys perf tasks bookmarks history downloads youtube sessions profiles extensions scripts sync flags labs dev about follow fixes path welcome'.split()
for p in PG:
    b.go('now://' + p); b.until(lambda: E('cur') == p, 6); time.sleep(.5)
    r = E("(()=>{const l=[];for(const e of document.querySelectorAll('*')){for(const n of e.childNodes)if(n.nodeType===3&&/[가-힣]/.test(n.data)&&!/^(SCRIPT|STYLE)$/.test(e.tagName))l.push(n.data.trim().slice(0,60));for(const a of ['title','placeholder','aria-label'])if(/[가-힣]/.test(e.getAttribute(a)||''))l.push(a+'='+e.getAttribute(a).slice(0,60))}return l})()") or []; r = [x for x in r if x not in ('한국어', 'Language / 언어') and '한국어' not in x and '/ 언어' not in x]
    w = E("[...document.querySelectorAll('button,select,.t,.d,h2,label,.chip')].filter(e=>e.clientWidth&&e.scrollWidth>e.clientWidth+2&&getComputedStyle(e).textOverflow!=='ellipsis').map(e=>e.tagName+':'+e.innerText.slice(0,40)).slice(0,5)") or []
    r = [x for x in r if not x.startswith('ConNet ©')]
    if r or w: bad[p] = (r[:8], w)
    if p in ('settings', 'shields', 'passwords', 'perf', 'youtube', 'welcome', 'about', 'keys'): b.shot('en_%s.png' % p)
ok(not bad, '내부 페이지 %d곳에 한국어 · 넘친 글 없음' % len(PG), json.dumps(bad, ensure_ascii=False))
b.go(s.a + '/'); time.sleep(.5); m = {}
for n in ('main', 'tab', 'site'): m[n] = [x for x in b.cmd('t.menu', open=n, shot=os.path.join(TMP, 'en_m_%s.png' % n).replace('\\', '/'))['items'] if KO.search(x)]
ok(not any(m.values()), '메뉴', m); b.cmd('t.set', k='style', v='normal'); time.sleep(.4); b.shot('en_normal.png'); m = [x for x in b.cmd('t.menu', open='main')['items'] if KO.search(x)]; ok(not m, '일반 방식 메뉴', m); b.cmd('t.set', k='style', v='connet')
b.go('http://no-such-host.invalid/'); b.until(lambda: b.cur()['notice'], 10); b.shot('en_error.png'); b.cmd('act', id='newtab'); time.sleep(.6); b.shot('en_start.png'); ok(not KO.search(b.cur()['t']), '새 탭 제목', b.cur()['t']); q = b.cmd('t.map', c='entry'); ok(not KO.search(json.dumps(q, ensure_ascii=False)), '입력 칸', q['does'])
b.cmd('t.entry', k='Escape'); b.go(s.a + '/'); b.cmd('t.side', p='bookmarks'); time.sleep(.4); b.shot('en_side.png'); print('exit', b.quit(), OK); sys.exit(OK[1])
