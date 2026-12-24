"""캡처 · 인쇄 · 번역 고르기 · 소리 내어 읽기 · 북마크 파일 가져오기 · 로그인 창 · 카메라/마이크/위치 · 나뉜 저장 공간 · 기본 브라우저"""
from drv import *
import re
adb('reverse', 'tcp:8767', 'tcp:8767'); L = 'http://localhost:8767'; focus = lambda: sh('dumpsys window | grep mCurrentFocus'); only = sys.argv[1:]; part = lambda n: not only or n in only
fresh(); sh('rm -rf /sdcard/Download/ConNet'); door('set', 'https=try')
if part('auth'):
    door('load', H + '/auth'); ok(wait(lambda: 'Auth' in st()['asks']), '로그인 창'); time.sleep(.8); shot('x_auth'); sh('input text user'); key(61); sh('input text pass'); time.sleep(.6); shot('x_auth2'); hit('들어가기') ; ok(wait(lambda: st()['tabs'][0]['t'] == '들어왔습니다', 8), '이름과 비밀번호로 들어감', st()['tabs'][0]); key(4) if st()['asks'] != '[]' else 0
if part('capture'):
    door('load', H + '/p1'); loaded('/p1'); time.sleep(1); h = js('document.documentElement.scrollHeight') * dens(); door('act', 'capture'); ok(wait(lambda: any('.png' in d and 'done' in d for d in st()['downs']), 20), '전체 캡처', st()['downs']); n = sh('ls /sdcard/Download/ConNet/*.png'); open(os.path.join(OUT, 'cap.png'), 'wb').write(adb('exec-out', 'cat', n.split('\n')[0], raw=True)); from PIL import Image; im = Image.open(os.path.join(OUT, 'cap.png')).convert('RGB'); print('  ', im.size, h); ok(abs(im.height - h) < 40, '페이지 끝까지', (im.size, h)); im.thumbnail((400, 1600)); im.save(os.path.join(OUT, 'cap.jpg'))
if part('print'):
    door('load', H + '/p1'); loaded('/p1'); door('act', 'print'); ok(wait(lambda: 'printspooler' in focus(), 15), '인쇄 화면', focus()); time.sleep(5); shot('x_print'); key(4); time.sleep(1.5); key(4) if 'printspooler' in focus() else 0
if part('translate'):      # 인터넷이 있어야 함
    for k, n in (('none', 'Google'), ('papago', ''), ('deepl', '')):
        start(); door('set', 'translate.service=' + k); door('load', 'https://example.com/'); loaded('example.com'); time.sleep(.5); door('act', 'translate')
        if k == 'none': ok(wait(lambda: 'Pick' in st()['asks']), '번역할 곳 고르기'); time.sleep(.7); shot('x_tr'); hit('Google')
        ok(wait(lambda: any(w in t['u'] and t['p'] == 100 for t in st()['tabs'] for w in ('translate.google', 'papago', 'deepl')), 25), '번역 화면', [t['u'] for t in st()['tabs']]); time.sleep(6); shot('x_tr_' + k); door('act', 'closetab')
if part('speak'):
    door('load', H + '/p1'); loaded('/p1'); time.sleep(.5); door('act', 'reader'); time.sleep(2.5); shot('x_read'); hit('소리 내어 읽기'); print('  engines', sh('settings get secure tts_default_synth'), sh('cmd package query-services -a android.intent.action.TTS_SERVICE | grep -o "packageName=[a-z.]*" | sort -u')); r = wait(lambda: int(door('speak')) >= 0, 12, 'speak'); ok(r, '소리 내어 읽기', (door('speak'), st().get('toast'))); a = int(door('speak')); r and ok(wait(lambda: int(door('speak')) > a, 40), '다음 문단으로'); hit('읽기 멈춤'); ok(wait(lambda: door('speak') == '-1'), '멈춤'); key(4)
if part('import'):
    open(os.path.join(OUT, 'bm.html'), 'w', encoding='utf-8').write('<!DOCTYPE NETSCAPE-Bookmark-file-1><DL><p><DT><H3>뉴스</H3><DL><p><DT><A HREF="https://example.com/a">가</A><DT><A HREF="https://example.org/b">나</A></DL><p><DT><A HREF="https://example.net/">다</A></DL>'); adb('push', os.path.join(OUT, 'bm.html'), '/sdcard/Download/bm.html'); sh('content call --uri content://media --method scan_volume --arg external_primary'); a = door('marks'); door('run', 'import'); ok(wait(lambda: 'documentsui' in focus(), 10), '파일 고르기', focus()); time.sleep(2.5); ui('bm.html') or (shot('x_imp0'), hit('Show roots'), time.sleep(1), hit('Downloads'), time.sleep(1.5)); shot('x_imp'); hit('bm.html', 10); ok(wait(lambda: door('marks').split()[0] == str(int(a.split()[0]) + 3), 8), '북마크 세 개', (a, door('marks'), st().get('toast')))
if part('perm'):
    for p in ('CAMERA', 'RECORD_AUDIO', 'ACCESS_FINE_LOCATION', 'ACCESS_COARSE_LOCATION'): sh('pm revoke %s android.permission.%s' % (PK, p))
    start(); door('load', L + '/perm'); loaded('/perm'); time.sleep(1)
    for b, n in (('c', '카메라'), ('m', '마이크'), ('g', '위치')):
        tapjs('window.' + b); ok(wait(lambda: 'Perm' in st()['asks'], 6), n + ': 앱이 먼저 물음', js('window.R')); time.sleep(.8); shot('x_perm_' + b); hit('이번만 허용'); w = wait(lambda: 'permissioncontroller' in focus(), 8, 'system ask'); time.sleep(1.2); w and (shot('x_sys_' + b), hit('While using the app', 3) or hit('앱 사용 중에만 허용', 3)); b == 'g' and adb('emu', 'geo', 'fix', '127.0', '37.5'); r = wait(lambda: js('window.R'), 20, 'answer'); ok(r and r.startswith('ok'), n + ' 허용', r); time.sleep(1); shot('x_perm2_' + b)
if part('box'):
    door('set', 'boxes=work'); door('open', L + '/p1'); loaded('/p1'); js('document.cookie="who=main;max-age=999";localStorage.x="main"'); door('box', 'work ' + L + '/p2'); loaded('/p2'); time.sleep(.5); r = js('[document.cookie,localStorage.x||""]'); ok(r == ['', ''], '공간끼리 섞이지 않음', r); js('document.cookie="who=work;max-age=999"'); door('act', 'closetab'); door('open', L + '/p3'); loaded('/p3'); ok('who=main' in js('document.cookie'), '보통 공간은 그대로', js('document.cookie')); door('box', 'work ' + L + '/p4'); loaded('/p4'); ok('who=work' in js('document.cookie'), '닫았다 열어도 남음', js('document.cookie')); door('ui', 'boxes'); time.sleep(1); shot('x_box'); door('ui', '')
if part('default'):
    start(); time.sleep(1); print('  ', door('default')); door('run', 'default'); ok(wait(lambda: 'permissioncontroller' in focus() or 'settings' in focus(), 10), '기본 브라우저 묻기', focus()); time.sleep(1.5); shot('x_def'); hit('ConNet', 4); hit('Set as default', 4); ok(wait(lambda: door('default') == 'true', 8), '기본 브라우저가 됨', door('default'))
print(sh('logcat -d -s ConNet:* AndroidRuntime:E | tail -10')); end()
