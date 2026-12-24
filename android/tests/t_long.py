"""화면을 끄고 도즈인 채 오래 재생 (LONG=초, 처음 값 660). 1분짜리 곡 셋이 이어지고 마지막은 되풀이. 15초마다 자리를 재어 멈춘 적을 셈"""
from drv import *
import re
M = lambda: json.loads(door('media')); LONG = int(os.environ.get('LONG', '660')); fresh(); door('load', H + '/list1'); loaded('/list1'); time.sleep(1); tapjs('window.b'); wait(lambda: M()['sound'], 6); key(3); ok(wait(lambda: M()['bg'] and M()['svc'], 6), '이어 내기 시작')
sh('input keyevent 223'); sh('dumpsys battery unplug'); time.sleep(1); sh('dumpsys deviceidle force-idle deep'); print('  ', sh('dumpsys deviceidle get deep')); t0 = time.time(); bad = n = 0; loop = False
try:
    while time.time() - t0 < LONG:
        time.sleep(13); a = js('[v.currentTime,v.paused,location.pathname]'); time.sleep(1.5); b = js('[v.currentTime,v.paused,location.pathname]'); n += 1
        if a[2] == b[2] and b[0] < a[0] + 1 and a[0] < 57: bad += 1; print('  멈춤?', int(time.time() - t0), a, b)
        if b[2] == '/list3' and not loop: loop = True; js('(v.loop=true,1)'); print('  셋째 곡까지', int(time.time() - t0), '초')
    ok(bad == 0 and loop, '%d초 동안 끊기지 않음 (%d번 잼)' % (time.time() - t0, n), bad); ok(M()['bg'] and M()['svc'] and 'connet:media' in sh('dumpsys power'), '서비스와 깨워 두기가 살아 있음', M()); print('  ', sh('dumpsys deviceidle get deep'), sh('dumpsys power | grep -m1 mWakefulness='))
finally: sh('dumpsys deviceidle unforce'); sh('dumpsys battery reset'); sh('input keyevent 224'); sh('wm dismiss-keyguard')
start(); ok(wait(lambda: not M()['bg'], 6), '돌아옴'); print(sh('logcat -d -s ConNet:* AndroidRuntime:E | tail -4')); end()
