"""백그라운드 재생: 설정 · 메뉴 · 처음 한 번 묻기 · 알림 단추 · 이어폰 · 다음 곡 · 다른 앱의 소리 · 개인 탭 · 화면을 끈 채 오래 (LONG=초)"""
from drv import *
import re
M = lambda: json.loads(door('media')); home = lambda: key(3); LONG = int(os.environ.get('LONG', '40'))
cur = lambda: js('v.currentTime')
def adv(s=1.5): a = cur(); time.sleep(s); return cur() - a
def ses(): x = sh('dumpsys media_session'); i = x.find('ConNet ' + PK); return x[i:i + 1600] if i >= 0 else ''
def lock(): return bool(re.search(r'PARTIAL_WAKE_LOCK\s+.connet:media', sh('dumpsys power')))
def fgs(): return 'isForeground=true' in sh('dumpsys activity services %s/com.namulabs.connet.MediaService' % PK)
def play(u): door('load', H + u); loaded(u); time.sleep(1); tapjs('window.b'); wait(lambda: M()['sound'], 6)
W_, H_ = map(int, re.search(r'(\d+)x(\d+)$', sh('wm size')).groups()); fresh(); play('/list1'); sw = lambda: (door('sheet', 'menu'), time.sleep(1.3), shot('g_menu'), tap(W_ * .88, H_ * .362), time.sleep(.6), door('sheet', ''), time.sleep(.5))      # 동영상이 움직이는 동안은 uiautomator 가 화면을 읽지 못해 자리로 누름
ok(M()['may'], '처음에는 켜져 있음'); sw(); ok(not M()['may'], '재생 중의 메뉴에 스위치'); home(); time.sleep(1.5); ok(not M()['bg'], '메뉴에서 끄면 이어 내지 않음', M()); start(); time.sleep(1); js('v.paused') and tapjs('window.b'); time.sleep(1); sw(); ok(M()['may'], '다시 켬')
tapjs('window.b') if js('v.paused') else 0; wait(lambda: M()['sound']); ok(not lock(), '앱 안에서는 깨워 두지 않음'); home(); ok(wait(lambda: M()['bg'] and M()['svc'], 6), '나가면 이어 냄', M()); time.sleep(2.5); ok(lock() and fgs(), '깨워 둠 + 앞에 나선 서비스', (lock(), fgs())); s = ses(); ok('목록 1' in s, '알림의 제목', s[-500:]); ok('10초 앞으로' in s or 'fwd10' in s, '10초 단추', s[-600:]); sh('cmd statusbar expand-notifications'); time.sleep(4); shot('g_note', 720); sh('cmd statusbar collapse'); time.sleep(.8)
js('(v.currentTime=10,1)'); time.sleep(.8); a = cur(); key(87); time.sleep(.8); b = cur(); ok(b - a > 9, '이어폰 다음 = 10초 앞으로', (a, b)); key(88); time.sleep(.8); c = cur(); ok(c < b - 7, '이전 = 10초 뒤로', (b, c))
key(85); ok(wait(lambda: js('v.paused'), 4), '재생/멈춤 단추: 멈춤'); time.sleep(1); ok(lock(), '멈춘 직후에는 아직 깨워 둠'); key(85); ok(wait(lambda: not js('v.paused'), 4), '다시 재생')
print('  소리 차지:', [l.strip()[:170] for l in sh('dumpsys audio | grep -A8 "Audio Focus stack"').split('\n') if 'pack' in l])
# 화면을 끄고 다음 곡으로
sh('input keyevent 223'); time.sleep(1); js('(v.currentTime=57,1)'); ok(wait(lambda: '/list2' in st()['tabs'][0]['u'] and not js('v.paused'), 15), '화면이 꺼진 채 다음 곡 시작', (st()['tabs'][0]['u'], js('window.NO||0'))); time.sleep(1.5); ok(adv() > 1 and M()['bg'] and lock(), '다음 곡이 이어짐', M()); ok(wait(lambda: '목록 2' in ses(), 5), '제목이 바뀜')
js('(v.loop=true,1)'); sh('dumpsys battery unplug'); sh('dumpsys deviceidle force-idle deep'); t0 = time.time(); a = cur(); bad = 0; w0 = time.time()
while time.time() - t0 < LONG: time.sleep(min(20, LONG / 2)); bad += adv(1.2) < .7 and js('v.currentTime') > 2
print('  %d초 동안 화면 꺼짐 + 도즈, 멈춘 적 %d' % (time.time() - t0, bad)); ok(not bad and M()['bg'] and M()['svc'] and lock() and st()['tabs'][0]['web'], '화면을 끄고 오래 두어도 재생', M()); sh('dumpsys deviceidle unforce'); sh('dumpsys battery reset'); sh('input keyevent 224'); sh('wm dismiss-keyguard'); time.sleep(1.5)
# 전화
adb('emu', 'gsm', 'call', '5551234'); r = wait(lambda: js('v.paused'), 12, 'call'); ok(r, '전화가 오면 멈춤', M()); time.sleep(1); adb('emu', 'gsm', 'cancel', '5551234'); ok(wait(lambda: not js('v.paused'), 12), '전화가 끝나면 다시', M()); start(); ok(wait(lambda: not M()['bg'], 6), '돌아오면 거둠'); time.sleep(.6); ok(not lock() and not fgs(), '깨워 두기도 끝')
# 개인 탭
door('act', 'private'); time.sleep(1.5); st()['input'] and key(4); time.sleep(.6); st()['input'] and key(4); time.sleep(.6); play('/list1'); home(); ok(wait(lambda: M()['bg'] and M()['svc'], 6), '개인 탭도 이어 냄'); time.sleep(1.5); s = ses() + sh('dumpsys notification --noredact | grep -A40 "pkg=%s"' % PK); ok('개인 탭' in s and '목록' not in s and '10.0.2.2' not in s, '제목 · 사이트를 보이지 않음', re.findall('.*(?:목록|10\\.0\\.2\\.2).*', s)[:3]); sh('cmd statusbar expand-notifications'); time.sleep(4); shot('g_private', 720); sh('cmd statusbar collapse'); door('medo', 'close'); time.sleep(1); ok(not M()['bg'], '닫기'); start(); time.sleep(1); door('act', 'closetab'); time.sleep(.6)
# 설정
door('ui', 'settings'); time.sleep(1.2); shot('g_set'); ok(ui('유튜브에서도 이어 듣기') and ui('백그라운드 재생'), '설정 위쪽에 있음'); door('ui', '')
# 유튜브: 처음 한 번만 물음. 진짜 주소, 소리를 낮춰서
if os.environ.get('YT', '1') == '1':
    door('load', 'https://m.youtube.com/watch?v=aqz-KE-bpKQ'); loaded('youtube', 30); time.sleep(6); V = "document.querySelector('video')"
    js(V + '.volume=.02'); js(V + '.paused') and tapjs("document.querySelector('#movie_player')"); time.sleep(2); js("!!document.querySelector('.ytp-unmute')") and tapjs("document.querySelector('.ytp-unmute')"); time.sleep(1.5); js(V + '.volume=.02'); print('  소리 꺼짐', js(V + '.muted')); r = wait(lambda: M()['sound'], 20); print('  유튜브 재생', bool(r), js(V + '.currentTime')); shot('g_yt')
    if ok(r, '유튜브 소리'):
        home(); time.sleep(3); ok(not M()['bg'], '처음에는 이어 내지 않음'); start(); time.sleep(1.2); shot('g_ask'); u = ui('켜기'); ok('이어 들을까요' in str(M().get('toast')), '돌아오면 한 번 물음', M().get('toast')); print('  단추', u); u and tap(*u); time.sleep(1); ok(M()['may'], '켜기를 누르면 켜짐'); M()['may'] or door('sites', 'bg'); js(V + '.paused') and tapjs("document.querySelector('#movie_player')"); time.sleep(1); js(V + '.paused') and js('(%s.play(),1)' % V); wait(lambda: M()['sound'], 10)
        home(); ok(wait(lambda: M()['bg'], 6), '켠 뒤에는 이어 냄', M()); a = js(V + '.currentTime'); time.sleep(4); b = js(V + '.currentTime'); ok(b - a > 2.5, '유튜브가 밖에서 계속', (a, b)); print('   ', re.findall(r'description=.*', ses())[:1]); sh('cmd statusbar expand-notifications'); time.sleep(4); shot('g_ytnote', 720); sh('cmd statusbar collapse'); start(); time.sleep(1); door('sites', ''); home(); time.sleep(2); start(); time.sleep(1.2); ok('이어 들을까요' not in str(M().get('toast')), '대답한 뒤에는 다시 묻지 않음')
print(sh('logcat -d -s ConNet:* AndroidRuntime:E | tail -8')); end()
