"""사이트로 들어가는 길: 넘겨주기 · 스스로 옮기는 페이지 · http 만 되는 곳 · 늦는 곳 · 막힌 곳에서 한 번에 열리고, 뒤로 한 번에 떠나온 곳으로. 시험 서버(127.0.0.1)만 씀. t_nav.py [link|typed|more] [사례 …]"""
import os, sys, ssl, random
os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = ''
from win import *
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..'))
from navsite import *
os.environ['WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS'] = ' '.join(flags())
def cdp(b, m, **a): return b.cmd('t.cdp', m=m, a=json.dumps(a)).get('r') or {}
def hist(b): r = cdp(b, 'Page.getNavigationHistory'); return [x['url'] for x in r.get('entries', [])], int(r.get('currentIndex', -1))
def click(b, sel='#go'):
    q = b.until(lambda: b.ev('(()=>{const r=document.querySelector(%s).getBoundingClientRect();return [r.x+r.width/2,r.y+r.height/2]})()' % json.dumps(sel)), 5)
    for k_, n in (('mouseMoved', 0), ('mousePressed', 1), ('mouseReleased', 0)): cdp(b, 'Input.dispatchMouseEvent', type=k_, x=q[0], y=q[1], button='none' if k_ == 'mouseMoved' else 'left', buttons=n, clickCount=0 if k_ == 'mouseMoved' else 1)
def still(b, sec, quiet):
    t0 = at = time.time(); last = None
    while time.time() - t0 < sec:
        c = b.cur(); q = (c['u'], c['load'], c['notice'])
        if q != last: last, at = q, time.time()
        elif not c['load'] and time.time() - at > quiet: break
        time.sleep(.1)
    return round(at - t0, 1)
NOTE = {'dead': 'error', 'r302dead': 'error', 'blocked': 'blocked'}
def run(b, name, way, tag=''):
    url = CASES[name]; b.cmd('go', url=BASE + '?' + urllib.parse.urlencode({'to': url, 'n': random.random()})); b.until(lambda: b.cur()['t'] == 'base' and not b.cur()['load'], 8); u0 = b.cur()['u']; LOG.clear()
    b.cmd('go', url=url) if way == 'typed' else click(b); time.sleep(.3); t = still(b, 20, 1.6 if name in ('f403', 'pingpong') else 1.1); c = b.cur(); title = b.ev('document.title'); text = b.ev('document.body.innerText.slice(0,80)') or ''; n = len([x for x in LOG if 'favicon' not in x[0]]); backs = 99; h_ = hist(b); way_ = []
    for i in range(1, 5):
        was = b.cur()['u'], b.cur()['notice']; b.cmd('act', id='back'); b.until(lambda: (b.cur()['u'], b.cur()['notice']) != was, 4); still(b, 4, .9); way_.append((b.cur()['u'][-22:], hist(b)[1]))
        if b.cur()['u'] == u0 and not b.cur()['notice']: backs = i; break
    want = NOTE.get(name); good = c['notice'] == want if want else title == 'end' and not c['notice']
    ok(good and backs == 1 and n <= 7, '%s%s · %s' % (tag, way, name), (title, c['notice'], '뒤로 %s' % backs, '요청 %d' % n, '%.1f초' % t, [x[-22:] for x in h_[0][-4:]], h_[1], way_) if not (good and backs == 1) else '%.1f초' % t); return text
if __name__ == '__main__':
    A_ = [a for a in sys.argv[1:] if a[0] != '-']; W_ = [a for a in A_ if a in ('link', 'typed', 'more')] or ['link', 'typed', 'more']; ONLY = [a for a in A_ if a in CASES] or list(CASES)
    for w in W_:
        b = Browser('nav_' + w, opts={'style': 'connet' if w == 'typed' else 'normal', 'filters.mine': '||blocked.example^$document'}); b.cmd('t.port', hosts='slowtls.example'); b.cmd('go', url=A + '/end?first'); b.until(lambda: b.cur()['t'] == 'end', 10)
        if w != 'more':
            for n in ONLY:
                x = run(b, n, w)
                if n == 'ref' and w == 'link': ok(x == 'ref=https://a.example/', '꼬리를 떼도 어디서 왔는지는 그대로', x)
                if n == 'utm': ok(not any('utm_' in l[0] for l in LOG), '꼬리는 사이트로 가지 않음', LOG[:2])
        else:
            # 스스로 넘어간 자리는 탭을 내렸다가 다시 열어도 뒤로 갈 때 나오지 않음
            b.cmd('go', url=BASE); b.until(lambda: b.cur()['t'] == 'base', 8); b.cmd('go', url=CASES['jstimer']); b.until(lambda: b.cur()['t'] == 'end' and not b.cur()['load'], 8); time.sleep(.6); b.cmd('t.tdrop', id=b.cur()['id']); b.cmd('act', id='back'); ok(b.until(lambda: b.cur()['u'] == BASE, 8), '내린 탭에서도 뒤로 한 번에', b.cur()['past'])
            # 사람이 누른 이동은 건너뛰지 않음
            b.cmd('go', url=BASE); b.until(lambda: b.cur()['u'] == BASE, 8); b.cmd('go', url=BASE + '?to=' + A + '/end?q'); b.until(lambda: 'to=' in b.cur()['u'] and not b.cur()['load'], 8); time.sleep(.5); click(b); b.until(lambda: b.cur()['t'] == 'end' and not b.cur()['load'], 8); time.sleep(.5); b.cmd('act', id='back'); ok(b.until(lambda: 'to=' in b.cur()['u'], 6), '누른 링크에서 뒤로: 바로 앞 페이지', b.cur()['u'])
            b.cmd('go', url=A + '/half?to=' + urllib.parse.quote(U)); b.until(lambda: b.cur()['t'] == 'half', 8); time.sleep(.6); uh = b.cur()['u']; click(b); b.until(lambda: b.cur()['t'] == 'end' and not b.cur()['load'], 12); time.sleep(.5); b.cmd('act', id='back'); ok(b.until(lambda: b.cur()['u'] == uh, 6), '받는 중에 누른 링크에서도 뒤로 한 번', b.cur()['u'])
            # 막힌 창 · 여는 창: 연 페이지와 이어져 있어야 로그인 · 결제 창이 결과를 돌려줌
            b.cmd('go', url=A + '/opens'); b.until(lambda: b.cur()['t'] == 'opens', 8); time.sleep(.4); click(b); ok(b.until(lambda: b.cur()['t'] == 'end' and not b.cur()['load'], 8) and b.ev('document.body.dataset.o') == 'true' and 'utm_' not in b.cur()['u'], '꼬리가 붙은 새 창도 연 페이지와 이어짐', (b.ev('document.body.dataset.o'), b.cur()['u'])); b.cmd('close', tab=b.cur()['id'])
            # 암호화만 쓰기로 한 때: 사이트가 http 로 되돌리면 몰래 가지 않고 물어봄. 뒤로는 보던 페이지
            b.cmd('t.set', k='https', v='only'); b.cmd('go', url=BASE); b.until(lambda: b.cur()['u'] == BASE, 8)
            for n in ('onlyhttp', 'badcert', 'closed', 'jshttp'): b.cmd('go', url=CASES[n].replace('onlyhttp.', 'strict%s.' % n).replace('badcert.', 'badcert.')); ok(b.until(lambda: b.cur()['notice'] == 'https', 12), 'https 만: %s 은 물어봄' % n, (b.cur()['notice'], b.cur()['u'])); b.cmd('act', id='back'); time.sleep(1); b.cmd('go', url=BASE); b.until(lambda: b.cur()['u'] == BASE and not b.cur()['notice'], 8)
        b.quit()
    print('exit', OK); sys.exit(OK[1])
