"""작은 자리들: 옆 칸 자리, 나무 모양 옮기기, 최대화 기억, 나란한 새 탭, 확장 목록, 어두운 모양, 명령 찾기, 북마크 화면, 좁은 창, 글쇠 양보, 뒤에서 묻는 페이지, 권한, 대답 없는 페이지, 다시 받기"""
from win import *
H = 'text/html; charset=utf-8'; pg = lambda t, b='': (H, '<!doctype html><title>%s</title><h1>%s</h1>%s' % (t, t, b)); LOG = {}
def slowdl(h):
    LOG['dl'] = LOG.get('dl', 0) + 1; h.send_response(200); [h.send_header(*z) for z in (('Content-Type', 'application/octet-stream'), ('Content-Disposition', 'attachment; filename="up.bin"'), ('Content-Length', '9000000'))]; h.end_headers()
    try:
        for i in range(90): h.wfile.write(b'x' * 100000); time.sleep(.1 if LOG['dl'] == 1 else 0)
    except OSError: pass
    h.close_connection = True; raise OSError
P = {'/p%d' % i: pg('P%d' % i) for i in range(40)}; P.update({'/al': pg('AL', '<script>setTimeout(()=>{alert("hi")},1500)</script>'), '/ed': pg('ED', '<div id=t contenteditable style="width:400px;height:80px;border:1px solid">x</div>'), '/up': slowdl, '/d': pg('D', '<a id=f href=/up>f</a>'),
  '/geo': pg('GEO', '<button id=k style="width:200px;height:60px" onclick="window.r=window.r||[];navigator.geolocation.getCurrentPosition(()=>r.push(1),e=>r.push(\'e\'+e.code));navigator.permissions&&0">k</button>'), '/hang': pg('HANG', '<button style="width:300px;height:100px" onclick="setTimeout(()=>{const e=Date.now()+28000;while(Date.now()<e);},50)">x</button>')})
s = Site(P); part = sys.argv[1] if len(sys.argv) > 1 else 'all'; T = lambda: b.cur()['t']; TT = lambda: [t['t'] for t in b.st()['tabs']]; R = lambda: b.cmd('t.rects'); PM = lambda **k_: b.cmd('t.perm', **k_)
if part in ('all', 'a'):
    b = Browser('small_a', opts={'theme': 'dark'}); b.cmd('t.size', w=1200, h=760); b.go(s.a + '/p0'); b.cmd('t.set', k='style', v='connet'); b.cmd('t.set', k='side.pos', v='left'); b.cmd('t.side', p='notes'); time.sleep(.6); r = R(); ok(r['page'][0] > r['win'][0] + 200, 'ConNet 모양에서도 옆 칸이 왼쪽', (r['page'], r['win'])); b.cmd('t.note', s='\n'.join('줄 %d' % i for i in range(60))); time.sleep(.6); p = b.shot('small_note_dark.png')
    from PIL import Image
    im = Image.open(p).convert('RGB'); white = sum(1 for x in range(312, 332, 2) for y in range(90, 366, 2) if min(im.getpixel((x, y))) > 225); ok(white < 60, '어두운 모양의 쪽지에 하얀 막대가 없음', white); b.cmd('act', id='side')
    b.cmd('t.set', k='side.pos', v='right')
    for i in range(1, 30): b.cmd('open', urls=[s.a + '/p%d' % i], background=True)
    b.cmd('t.size', w=430, h=600); time.sleep(.8); k0 = [z['k'] for z in b.cmd('t.map')['l']]; ok('Rest' in k0, '좁은 창 · 탭 서른: 나머지 탭 단추가 남음', k0); b.shot('small_narrow.png'); b.cmd('t.size', w=1200, h=760); b.cmd('t.set', k='style', v='normal'); time.sleep(.6)
    c = T(); r0 = b.cmd('t.picks', id=b.cur()['id'])['r']; b.cmd('open', urls=[s.a + '/p31'], background=True); time.sleep(.5); r1 = b.cmd('t.picks', id=b.cur()['id'])['r']; ok(r1[0] >= 0 and r1[0] == r0[0], '뒤에서 열어도 지금 탭이 밀려나지 않음', (r0, r1)); b.shot('small_addr.png')
    h = mains(b)[0]; PM(state='max'); time.sleep(.6); ok(PM()['max'], '최대화'); r = b.cmd('t.picks', id=b.st()['tabs'][3]['id'])['r']; b.cmd('t.mouse', c='strip', ev='down up', x=int(r[0] + 20), y=0); time.sleep(.4); ok(T() == TT()[3], '최대화한 창: 화면 맨 위를 눌러도 탭이 골라짐', T())
    PM(state='min'); time.sleep(.5); b.quit(); b = Browser('small_a', fresh=False); time.sleep(1); ok(PM()['max'], '최대화 → 최소화 → 끔: 다시 켜면 최대화', PM()['max']); b.quit()
    b = Browser('small_b'); b.cmd('t.size', w=1200, h=760); b.cmd('act', id='newtab'); b.cmd('t.key', k='Escape'); ids = [t['id'] for t in b.st()['tabs']]; b.cmd('t.split', b=ids[0]); time.sleep(.6); st = PM()['starts']; ok(len(st) == 2 and st[0][0] != st[1][0], '나란히 놓은 새 탭 두 개가 모두 보임', st); b.shot('small_two.png'); b.quit()
    b = Browser('small_c', opts={'tabs.pos': 'left', 'tabs.tree': True}); b.cmd('t.size', w=1200, h=760); b.go(s.a + '/p1'); b.cmd('open', urls=[s.a + '/p2']); i1 = b.st()['tabs'][0]['id']; b.cmd('select', tab=i1); b.ev("open('/p3')", g=True); time.sleep(1.5); b.cmd('select', tab=i1); q = lambda t: b.cmd('t.picks', id=next(x['id'] for x in b.st()['tabs'] if x['t'] == t))['r']; ok(TT() == ['P1', 'P3', 'P2'], '차례', TT()); r = q('P1'); z = q('P2'); y1 = int(z[1] + z[3] + 20); X_ = int(r[0] + 60)
    b.cmd('t.mouse', c='strip', ev='down', x=X_, y=int(r[1] + 12)); [b.cmd('t.mouse', c='strip', ev='drag', x=X_, y=yy) for yy in (int(r[1] + 40), y1 - 10, y1)]; b.cmd('t.mouse', c='strip', ev='up', x=X_, y=y1); time.sleep(.5); ok(TT() == ['P2', 'P1', 'P3'], '나무 모양: 딸린 탭도 함께 옮겨짐', TT()); b.quit()
if part in ('all', 'b'):
    b = Browser('small_d', opts={'path.on': True}); b.cmd('t.size', w=1200, h=760); b.go('now://extensions'); time.sleep(1.5); x = b.ev("document.getElementById('main').innerText"); ok('Clipboard' not in x and 'PDF Viewer' not in x, '확장 목록에 엔진의 것이 없음', x[:200]); b.shot('small_ext.png')
    b.go('now://bookmarks/other'); time.sleep(1); b.cmd('bookmark', url='https://example.com/zz', title='새 북마크'); ok(b.until(lambda: '새 북마크' in b.ev("document.getElementById('main').innerText"), 5), '열어 둔 북마크 화면에 바로 나타남'); mid = b.cmd('bookmark', url='https://example.com/zz')['id']
    r = b.ev("call('mark.edit','%s','이름','이건 주소 아님','')" % mid); ok(r is False, '잘못된 주소는 알려 줌', r); r = b.ev("call('mark.edit','%s','이름','https://example.com/yy','')" % mid); ok(r is True and 'https://example.com/yy' in b.cmd('t.marks')['urls'], '맞는 주소는 바뀜')
    b.cmd('t.size', w=520, h=700); bad = []
    for u_ in ('dev', 'settings', 'look', 'privacy', 'shields', 'engine/gpu', 'engine/reset', 'bookmarks', 'keys'):
        b.go('now://' + u_); time.sleep(.9); n = b.ev('document.documentElement.scrollWidth-innerWidth'); n and n > 0 and bad.append((u_, n))
    ok(not bad, '좁은 창에서 옆으로 구르지 않음', bad); b.cmd('t.size', w=1000, h=420); b.cmd('act', id='palette'); time.sleep(.5); b.shot('small_palette.png'); b.cmd('t.key', k='Escape'); b.cmd('t.size', w=1200, h=760)
    b.go(s.a + '/ed'); g = lambda: PM()['l'][0]; b.cmd('t.pmouse', ev='move down up', x=100, y=120); time.sleep(.4); ok(g()['edit'], '글을 쓰는 칸에 있음을 앎', g()); b.ev('document.activeElement.blur()'); time.sleep(.4); ok(not g()['edit'], '나오면 풀림')
    b.cmd('open', urls=[s.a + '/al']); time.sleep(.5); b.cmd('open', urls=[s.a + '/p1']); time.sleep(2.2); ok(any(z['ask'] and z['t'] == 'AL' for z in PM()['l']), '뒤에서 묻는 페이지'); b.shot('small_alert.png'); b.cmd('close', tab=next(t['id'] for t in b.st()['tabs'] if t['t'] == 'AL')); time.sleep(.9); ok('AL' not in TT(), '묻고 있어도 닫힘', TT())
    b.go(s.b + '/geo'); b.cmd('t.pmouse', ev='move down up', x=80, y=110); time.sleep(.8); b.ev("navigator.geolocation.getCurrentPosition(()=>r.push(2),e=>r.push('x'+e.code));1", g=True); time.sleep(1); n = len(b.cur()['bars']); ok(n == 1, '같은 권한은 한 줄로만 물음', n); b.cur()['bars'] and b.cmd('t.bar', id='perm', i=2); time.sleep(1); r = b.ev('r'); ok(r and len(r) == 2, '앞의 물음에도 답이 감', r); b.quit()
if part in ('all', 'c'):
    b = Browser('small_g'); b.go(s.a + '/p1'); b.cmd('act', id='pintab'); b.cmd('t.set', k='start.mode', v='session'); b.quit(); f = b.dir + '/session.json'; j = json.load(open(f, encoding='utf-8')); w_ = j['windows'][0]; w_['spaces'] = [{'id': '', 'n': ''}, {'id': 'w2', 'n': '일'}]; w_['space'] = 'w2'; w_['tabs'].append({'u': s.a + '/p2', 't': 'P2', 'sp': 'w2'}); w_['cur'] = 0; json.dump(j, open(f, 'w', encoding='utf-8')); b = Browser('small_g', fresh=False); time.sleep(1); ok(PM()['space'] == 'w2' and T() == 'P1', '고정 탭을 보던 중이어도 작업 공간이 그대로', (PM()['space'], T())); b.quit()
    b = Browser('small_e'); b.cmd('t.size', w=1200, h=760); b.go(s.a + '/hang'); b.cmd('t.pmouse', ev='move down up', x=100, y=120); time.sleep(.5)
    for i in range(6): b.cmd('t.pmouse', ev='move down up', x=100, y=120); time.sleep(.4)
    up = b.until(lambda: any(z['id'] == 'hung' for z in b.cur()['bars']), 24); ok(up, '대답 없는 페이지를 알림'); ok(b.until(lambda: not any(z['id'] == 'hung' for z in b.cur()['bars']), 45), '다시 대답하면 알림이 사라짐'); b.quit()
    b = Browser('small_f', opts={'dl.panel': False}); b.go(s.a + '/d'); b.ev('f.click()', g=True); b.until(lambda: b.cmd('t.dl')['l']); time.sleep(1); b.cmd('t.leave', again=True); b.quit(); b = Browser('small_f', fresh=False); L = lambda: b.cmd('t.dl')['l']; ok(b.until(lambda: L() and L()[0]['st'] == 'done', 15) and len(L()) == 1, '업데이트로 껐다 켜면 받던 것을 다시 받음', [(z['name'], z['st'], z['line']) for z in L()]); b.quit()
print('exit', OK); sys.exit(OK[1])
