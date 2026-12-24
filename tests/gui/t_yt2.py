"""유튜브와 필터 목록 함께 쓰기: 같은 이름에 걸린 규칙 여럿, 끔 · 채널 예외 · 약하게일 때 아무것도 지우지 않기, 느린 연결은 막힘이 아님"""
from drv import *
V, C = 'abcdefghijk', 'UC' + 'a' * 22; AD = {'adPlacements': [1], 'adSlots': [1], 'playerAds': [1], 'other1': 1, 'other2': 1, 'videoDetails': {'videoId': V, 'channelId': C, 'author': '시험 채널'}}
PAGE = '''<title>yt</title><body><div id=movie_player class="html5-video-player"><video></video><div class="ytp-ad-overlay-container">o</div></div><ytd-ad-slot-renderer style="display:block">AD</ytd-ad-slot-renderer><div id=lst class=listad>L</div>
<script>var ytInitialPlayerResponse = %s;const pr=%s;movie_player.getVideoData=()=>({video_id:'%s',author:'a'});movie_player.getPlayerResponse=()=>pr;window.r0=Object.keys(ytInitialPlayerResponse).filter(k=>ytInitialPlayerResponse[k]!==undefined).join();
const v=document.querySelector('video');Object.defineProperty(v,'paused',{get:()=>false});Object.defineProperty(v,'currentTime',{get:()=>window.now||0,set(){}});
setTimeout(()=>fetch('HOSTB/adhit?1',{mode:'no-cors'}).then(()=>window.n1='ok',()=>window.n1='blocked'),window.wait||900)</script>''' % (json.dumps(AD), json.dumps(AD), V)
P = {}; s = Site(P); P.update({'/w': ('text/html; charset=utf-8', PAGE.replace('HOSTB', s.b)), '/adhit': ('text/plain', 'x')}); U = 'https://www.youtube.com/watch?v=' + V
RULES = '\n'.join('redirect ||www.youtube.com/%s %s/%s' % (a, s.a, b) for a, b in (('watch', 'w'),)) + '\nblock ||www.youtube.com/favicon.ico'
L = '[Adblock Plus 2.0]\n! Title: t\n' + '\n'.join(['www.youtube.com##+js(set, ytInitialPlayerResponse.%s, undefined)' % k for k in ('playerAds', 'other1', 'other2')] + ['www.youtube.com##.listad', '/adhit?', '! end']) + '\n'
import shutil as sh
d = os.path.join(TMP, 'yt2'); sh.rmtree(d, ignore_errors=True); os.makedirs(d + '/lists'); open(d + '/lists/ubo.txt', 'w', encoding='utf-8').write(L); json.dump({'firstrun.done': True, 'boot.anim': False, 'lists.auto': False, 'lang': 'ko', 'theme': 'light', 'game': 'off', 'dev.rules': RULES, 'yt.wait': 3, 'yt.force': True}, open(d + '/settings.json', 'w'))
b = Browser('yt2', fresh=False); E = lambda j: b.ev(j); G = lambda k_: b.cmd('get', key=k_).get('value'); SET = lambda k_, v: b.cmd('t.set', k=k_, v=v)
def go(): b.go(U); b.until(lambda: E('window.n1') and E('window.r0'), 15); time.sleep(.5); return E('r0'), E("getComputedStyle(lst).display"), E('window.n1'), E("getComputedStyle(document.querySelector('ytd-ad-slot-renderer')).display")
ALL = 'adPlacements,adSlots,playerAds,other1,other2,videoDetails'
b.go(U); time.sleep(1); r = go(); ok(r[0] == 'videoDetails', '목록의 규칙 여럿과 우리 코드가 모두 들음', r[0]); ok(r[1:] == ('none', 'blocked', 'none'), '목록의 숨기기 · 막기도 함께', r)
SET('yt.on', False); r = go(); ok(r == (ALL, 'block', 'ok', 'block'), '끄면 목록도 아무것도 지우지 않음', r); SET('yt.on', True)
SET('yt.level', 'weak'); r = go(); ok(r[0] == ALL and r[1] == 'none', '약하게: 광고 정보는 그대로', r); SET('yt.level', 'std')
SET('yt.allow', json.dumps({C: 'x'})); r = go(); ok(r == (ALL, 'block', 'ok', 'block'), '광고를 볼 채널: 아무것도 지우지 않음', r); SET('yt.level', 'strong'); r = go(); ok(r == (ALL, 'block', 'ok', 'block'), '광고를 볼 채널: 세게여도', r); SET('yt.level', 'std')
SET('yt.allow', json.dumps({'UC' + 'b' * 22: 'x'})); r = go(); ok(r[0] == 'other1,other2,videoDetails' and r[2:] == ('blocked', 'none'), '다른 채널에서는 그대로 막음', r); SET('yt.allow', '{}')
b.cmd('t.site', site='youtube.com', k='ads', v='off'); r = go(); ok(r == (ALL, 'block', 'ok', 'block'), '이 사이트 광고 막기 끔', r); b.cmd('t.site', site='youtube.com', k='ads', v=None)
# 멈춤: buffering-mode 이고 시간이 가지 않음
ST = "movie_player.classList.add('buffering-mode');1"
b.cmd('t.ytnet', ok=False); go(); E(ST); time.sleep(7); ok(G('yt.mode') == 0, '느린 연결: 그대로 둠', G('yt.mode'))
b.cmd('t.ytnet', ok=True); go(); E("window.now=1;setInterval(()=>{if(window.now<3.5)window.now+=.3},300);1"); time.sleep(4); E(ST); time.sleep(6.5); ok(G('yt.mode') == 0, '잘 나오다가 멈춤: 그대로 둠', G('yt.mode'))
go(); E(ST); ok(b.until(lambda: G('yt.mode') == 1, 12), '빠른 연결인데 시작도 못 함: 다음 방법', G('yt.mode'))
b.go('now://youtube'); ok(b.until(lambda: '연결이 느' in (E("document.getElementById('main').innerText") or ''), 10), '기록에 이유가 남음')
print('exit', b.quit(), OK); sys.exit(OK[1])
