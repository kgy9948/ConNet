"""창 크기: 최대화 · 최소화 · 전체 화면에서 돌아와도, 껐다 켜도 그대로"""
from win import *
for st in ('normal', 'connet'):
    b = Browser('size_' + st, opts={'style': st, 'start.mode': 'session'}); b.cmd('t.size', w=1200, h=760, x=60, y=50); b.go('now://settings'); W_ = lambda: [int(x) for x in b.cmd('t.rects')['win']]; r = []; F = lambda: (b.cmd('t.key', k='F11'), time.sleep(.5))
    def to(s_): b.cmd('t.perm', state=s_); time.sleep(.5)
    w0 = W_()
    for a in ('max', 'min'):
        for i in range(3): to(a); to('normal'); r.append((a, W_()))
    for i in range(2): F(); F(); r.append(('F11', W_()))
    to('max'); to('min'); to('max'); to('normal'); r.append(('max-min-max', W_())); to('max'); F(); F(); mx = b.cmd('t.perm')['max']; to('normal'); r.append(('max-F11', W_())); ok(mx and all(z[1] == w0 for z in r), st + ': 돌아와도 같은 크기 (%d번)' % len(r), [z for z in r if z[1] != w0][:3])
    b.quit(); b = Browser('size_' + st, fresh=False); time.sleep(1); ok(W_() == w0, st + ': 다시 켜도 같은 크기', W_()); to('max'); b.quit(); b = Browser('size_' + st, fresh=False); time.sleep(1); mx = b.cmd('t.perm')['max']; to('normal'); ok(mx and W_() == w0, st + ': 최대화한 채 껐다 켜고 되돌려도', (mx, W_())); b.quit()
f = b.dir + '/session.json'; j = json.load(open(f, encoding='utf-8')); j['windows'][0].update(h=4000, y=50, max=False); json.dump(j, open(f, 'w', encoding='utf-8')); b = Browser('size_connet', fresh=False); time.sleep(1); z = W_(); ok(z[3] <= u.GetSystemMetrics(1) and z[1] >= 0, '화면보다 크게 저장된 창은 화면에 맞춤', z); b.quit()
print('exit', OK); sys.exit(OK[1])
