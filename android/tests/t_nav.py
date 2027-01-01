"""휴대폰: 사이트로 들어가는 길 (PC 시험 tests/gui/t_nav.py 와 같은 사이트): 한 번에 열리고, 뒤로 한 번에 떠나온 곳으로. t_nav.py [link|typed|more] [사례 …]"""
import os, sys, random, urllib.parse
from drv import *
sys.path.insert(0, os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'tests'))
from navsite import *
import navsite; N[0] = 0
A_ = [a for a in sys.argv[1:] if a[0] != '-']; W_ = [a for a in A_ if a in ('link', 'typed', 'more')] or ['link', 'typed', 'more']; ONLY = [a for a in A_ if a in CASES] or list(CASES); NOTE = {'dead': 'net', 'r302dead': 'net', 'blocked': 'blocked'}
MAP = ','.join('%s=%d' % x for x in navsite.ROADS); HOSTS = ','.join(h + '.example' for h in 'a b c sso jshttp pingpong slowtls onlyhttp www.onlyhttp wwwhttp flaky strictonlyhttp strictbadcert strictclosed strictjshttp blocked'.split())
cur = lambda: (lambda s: s['tabs'][s['cur']])(st())
err = lambda c: (c.get('e') or '').split(' ')[0]
def still(sec, quiet):
    t0 = at = time.time(); last = None
    while time.time() - t0 < sec:
        c = cur(); q_ = (c['u'], c['p'] >= 100, err(c))
        if q_ != last: last, at = q_, time.time()
        elif q_[1] and time.time() - at > quiet: break
        time.sleep(.15)
    return round(at - t0, 1)
def base(to):
    door('load', BASE + '?' + urllib.parse.urlencode({'to': to, 'n': random.random()})); wait(lambda: cur()['t'] == 'base' and cur()['p'] == 100, 12, 'base'); time.sleep(.5); return cur()['u']
def press(): tapjs('document.querySelector("#go")')
def run(name, way):
    url = CASES[name]; u0 = base(url); LOG.clear(); door('load', url) if way == 'typed' else press(); time.sleep(.5); t = still(22, 2.2 if name in ('f403', 'pingpong', 'jstimer') else 1.6); c = cur(); title = js('document.title'); text = js('document.body.innerText.slice(0,80)') or ''; n = len([x for x in LOG if 'favicon' not in x[0]]); backs = 99; w = []
    for i in range(1, 5):
        was = (cur()['u'], err(cur())); key(4); wait_(lambda: (cur()['u'], err(cur())) != was, 4); still(5, 1); c2 = cur(); w.append(c2['u'][-24:])
        if c2['u'] == u0 and not err(c2) and js('document.title') == 'base': backs = i; break
    want = NOTE.get(name); good = err(c) == want if want else title == 'end' and not err(c)
    ok(good and backs == 1 and n <= 7, '%s · %s   %.1f초' % (way, name, t), (title, err(c), c['u'], '뒤로 %s' % backs, '요청 %d' % n, w)); return text
def wait_(f, t):
    e = time.time() + t
    while time.time() < e and not f(): time.sleep(.15)
for w_ in W_:
    fresh(filters_mine='||blocked.example^$document', net_way=True); wait(lambda: door('booting') == 'false', 20); door('netmap', MAP); door('allow', navsite.PRINT + ' ' + HOSTS); time.sleep(1.5); door('load', A + '/end?first'); wait(lambda: cur()['t'] == 'end', 15, 'first')
    if w_ != 'more':
        for n_ in ONLY:
            x = run(n_, w_)
            if n_ == 'ref' and w_ == 'link': ok(x == 'ref=https://a.example/', '꼬리를 떼도 어디서 왔는지는 그대로', x)
            if n_ == 'utm': ok(not any('b.example/end?' in l[0] and 'utm_' in l[0].split('b.example')[1] and l[0].startswith('https://b.') for l in LOG), '꼬리는 사이트로 가지 않음', LOG[:2])
    else:
        u1 = base(A + '/base?to=' + A + '/end?q'); press(); wait(lambda: 'to=' in cur()['u'] and cur()['u'] != u1 and cur()['p'] == 100, 10); u2 = cur()['u']; time.sleep(1); press(); wait(lambda: cur()['t'] == 'end', 10); time.sleep(.6); key(4); ok(wait(lambda: cur()['u'] == u2, 6), '누른 링크에서 뒤로: 바로 앞 페이지', cur()['u'])
        # 아직 받는 중인 페이지에서 누른 꼬리 붙은 링크: 떠나온 페이지가 기록에서 사라지지 않음
        door('load', A + '/half?to=' + urllib.parse.quote(U)); wait(lambda: cur()['t'] == 'half', 8); time.sleep(.6); uh = cur()['u']; press(); wait(lambda: cur()['t'] == 'end', 12); time.sleep(.6); key(4); ok(wait(lambda: cur()['u'] == uh, 8), '받는 중에 누른 링크에서도 뒤로 한 번', cur()['u'])
        # 까다로운 사이트는 이름표(UA)가 달라짐: 엔진은 이름표가 바뀌면 보던 페이지를 다시 읽어, 막 떠나려던 이동이 사라질 수 있음
        door('calm!', 'c.example')
        for k_ in range(3):
            u0 = base('https://c.example/ref'); press(); ok(wait(lambda: cur()['t'] == 'end', 7), '이름표가 다른 사이트로 가는 링크 %d' % k_, cur()['u']); key(4); ok(wait(lambda: cur()['u'] == u0, 6), '거기서 뒤로 한 번', cur()['u'])
        door('load', A + '/opens'); wait(lambda: cur()['t'] == 'opens', 8); time.sleep(.5); press(); ok(wait(lambda: cur()['t'] == 'end' and js('document.body.dataset.o') == 'true' and 'utm_' not in cur()['u'], 12), '꼬리가 붙은 새 창도 연 페이지와 이어짐', (js('document.body.dataset.o'), cur()['u'])); key(4); time.sleep(1)
        door('set', 'https=only')
        for n_ in ('onlyhttp', 'badcert', 'closed', 'jshttp'): base(A + '/end'); door('load', CASES[n_].replace('onlyhttp.', 'strict%s.' % n_)); ok(wait(lambda: err(cur()) == 'http', 14), 'https 만: %s 은 물어봄' % n_, (err(cur()), cur()['u']))
end()
