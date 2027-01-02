"""유튜브 광고 차단: youtube.com 주소에 우리 시험 페이지를 돌려 주고 자료 · 요청 · 숨기기 · 재생기 · 안내 · 강제 우회 · 채널 예외를 확인"""
from drv import *
V, C = 'abcdefghijk', 'UC' + 'a' * 22; AD = {'adPlacements': [1], 'adSlots': [1], 'playerAds': [1], 'videoDetails': {'videoId': V, 'channelId': C, 'author': '시험 채널'}, 'streamingData': {'ok': 1}}; FEED = {'contents': {'list': [{'videoRenderer': {'id': 1}}, {'adSlotRenderer': {'x': 1}}, {'richItemRenderer': {'content': {'adSlotRenderer': {}}}}, {'videoRenderer': {'id': 2}}]}}
PAGE = '''<title>yt</title><body><div id=movie_player class="html5-video-player"><video></video><button class="ytp-skip-ad-button" onclick="window.sk=(window.sk||0)+1;movie_player.classList.remove('ad-showing')">skip</button><div class="ytp-ad-overlay-container">o</div></div><ytd-ad-slot-renderer style="display:block">AD</ytd-ad-slot-renderer><ytd-merch-shelf-renderer style="display:block">m</ytd-merch-shelf-renderer><p id=k>keep</p>
<script>var ytInitialPlayerResponse = %s;var ytInitialData = %s;movie_player.getVideoData=()=>({video_id:'%s',author:'시험 채널'});
window.r0=[Object.keys(ytInitialPlayerResponse).join(),ytInitialData.contents.list.length];
fetch('/youtubei/v1/player',{method:'POST',body:JSON.stringify({videoId:'%s',playbackContext:{contentPlaybackContext:{x:1}}})}).then(r=>r.json()).then(j=>window.r1=Object.keys(j).join());
const x=new XMLHttpRequest();x.open('POST','/youtubei/v1/player?x');x.onload=()=>{window.r2=Object.keys(JSON.parse(x.responseText)).join()};x.send(JSON.stringify({playbackContext:{contentPlaybackContext:{}}}));</script>''' % (json.dumps(AD), json.dumps(FEED), V, V)
EMB = '''<title>e</title><body><div id=movie_player class="html5-video-player ad-showing"><video></video><div class="ytp-ad-overlay-container">o</div></div><script>var ytInitialPlayerResponse = %s;fetch('/youtubei/v1/player',{method:'POST',body:'{}'}).then(r=>r.json()).then(j=>parent.postMessage(Object.keys(ytInitialPlayerResponse).join()+'|'+Object.keys(j).join()+'|'+getComputedStyle(document.querySelector('.ytp-ad-overlay-container')).display,'*'))</script>''' % json.dumps(AD)
s = Site({'/w': ('text/html; charset=utf-8', PAGE), '/p': ('application/json', json.dumps(AD)), '/e': ('text/html; charset=utf-8', EMB), '/host': ('text/html', '<title>h</title><iframe src="https://www.youtube-nocookie.com/embed/%s" width=600 height=400></iframe><script>onmessage=e=>window.m=e.data</script>' % V)}); body = []
G0 = s.s.RequestHandlerClass.do_GET
def do(h):
    n = int(h.headers.get('Content-Length') or 0)
    if n: h.took = 1; body.append(h.rfile.read(n).decode())
    G0(h)
s.s.RequestHandlerClass.do_GET = s.s.RequestHandlerClass.do_POST = do
RULES = 'redirect ||www.youtube.com/watch %s/w\nredirect ||www.youtube.com/youtubei/ %s/p\nblock ||www.youtube.com/favicon.ico' % (s.a, s.a); U = 'https://www.youtube.com/watch?v=' + V
b = Browser('yt', opts={'dev.rules': RULES, 'style': 'connet', 'style.picked': True, 'yt.wait': 3}); b.cmd('t.ytnet', ok=True); go = lambda u=U: (b.go(u), time.sleep(1.2)); E = lambda j: b.ev(j)
go(); ok(E('r0') == ['videoDetails,streamingData', 2], '처음 자료에서 광고 정보와 광고 칸 지움', E('r0')); ok(E('r1') == E('r2') == 'videoDetails,streamingData', '뒤이은 응답(fetch · XHR)에서도 지움', (E('r1'), E('r2'))); ok(body and all('isInlinePlaybackNoAd' not in x for x in body), '보통에서는 요청을 바꾸지 않음', body[:1])
d = lambda q: E("getComputedStyle(document.querySelector('%s')).display" % q); ok(d('ytd-ad-slot-renderer') == d('.ytp-ad-overlay-container') == 'none' and d('ytd-merch-shelf-renderer') == 'block' and d('#k') == 'block', '광고 칸만 가림'); b.cmd('t.set', k='yt.shelf', v=True)
E("movie_player.classList.add('ad-showing')"); ok(b.until(lambda: E('window.sk') == 1, 4), '남은 광고는 건너뛰기를 누름'); ok(b.until(lambda: E("document.querySelector('video').muted") is False, 4), '소리를 원래대로')
b.cmd('t.set', k='yt.level', v='strong'); body.clear(); go(); ok(len(body) == 2 and all('"isInlinePlaybackNoAd":true' in x for x in body), '세게: 요청도 바꿈', body[:1]); ok(d('ytd-merch-shelf-renderer') == 'none', '상품 칸 끄고 켜기'); b.cmd('t.set', k='yt.level', v='weak'); go(); ok('adPlacements' in E('r0')[0], '약하게: 자료는 그대로'); b.cmd('t.set', k='yt.level', v='std')
go()
E('''(()=>{
const modal=document.createElement('tp-yt-paper-dialog'); modal.id='test-dialog';
modal.innerHTML='<ytd-enforcement-message-view-model style="display:block">notice</ytd-enforcement-message-view-model>';
const back=document.createElement('tp-yt-iron-overlay-backdrop');back.id='other-backdrop';
document.body.style.overflow='hidden';
modal.close=()=>{window.closedModal=true;modal.remove();document.body.style.overflow='auto'};
document.body.append(back,modal);
})()''')
ok(b.until(lambda:E("!!window.closedModal"), 2), 'dialog uses close')
ok(E("!!document.getElementById('other-backdrop') && document.body.style.overflow==='auto'"),'unrelated backdrop and restored scroll preserved')
go(); E("document.body.insertAdjacentHTML('beforeend','<tp-yt-paper-dialog><ytd-enforcement-message-view-model>x</ytd-enforcement-message-view-model></tp-yt-paper-dialog>')"); G = lambda k_: b.cmd('t.ytstate')['r']['at']; ok(b.until(lambda: G('yt.mode') == 1, 8), '안내가 뜨면 저절로 다음 방법', (G('yt.mode'), b.st()['toast'])); ok(b.until(lambda: E('window.r0') and E("!document.querySelector('ytd-enforcement-message-view-model')"), 8), '다시 열림')
for i in range(9):
    if b.cur()['bars']: break
    time.sleep(1.5); b.until(lambda: not b.cur()['load'] and E("!!window.r0&&!!document.querySelector('.ytp-skip-ad-button')"), 15); m0 = G('yt.mode'); E("document.querySelector('.ytp-skip-ad-button').remove();movie_player.classList.add('ad-showing')"); b.until(lambda: G('yt.mode') != m0 or b.cur()['bars'], 9)
ok(b.cur()['bars'] and '간단 재생기' in b.cur()['bars'][0]['b'][0], '모두 막히면 간단 재생기를 권함', b.cur()['bars']); ok(b.cmd('get', key='yt.mode').get('value') == 0, '저장한 방법 유지')
b.cmd('t.set', k='yt.allow', v=json.dumps({C: '시험 채널'})); go(); ok('adPlacements' in E('r0')[0], '이 채널은 광고 보기', E('r0')); b.cmd('t.set', k='yt.allow', v='{}'); b.cmd('t.set', k='yt.on', v=False); go(); ok('adPlacements' in E('r0')[0] and d('#k') == 'block', '끄면 아무것도 하지 않음'); b.cmd('t.set', k='yt.on', v=True)
b.cmd('t.set', k='dev.rules', v=RULES + '\nredirect ||music.youtube.com/watch %s/w\nredirect ||music.youtube.com/youtubei/ %s/p\nredirect ||www.youtube-nocookie.com/embed/ %s/e\nredirect ||www.youtube-nocookie.com/youtubei/ %s/p\nredirect ||www.youtube.com/shorts/ %s/w' % ((s.a,) * 5)); go('https://music.youtube.com/watch?v=' + V); ok(E('r0') == ['videoDetails,streamingData', 2] and E('r1') == 'videoDetails,streamingData', 'YouTube Music 주소에서도 지움', E('r0'))
go('https://www.youtube.com/shorts/' + V); E("window.r3=JSON.parse(JSON.stringify({entries:[{command:{reelWatchEndpoint:{videoId:'a'}}},{command:{reelWatchEndpoint:{adClientParams:{isAd:true}}}}],pad:'x'.repeat(300),adSlotRenderer:0})).entries.length;1"); ok(E('r3') == 1, '쇼츠 순서에서 광고를 뺌', E('r3'))
E("history.pushState({},'','/watch?v=zzzzzzzzzzz');fetch('/youtubei/v1/next',{method:'POST',body:'{}'}).then(r=>r.json()).then(j=>window.r4=Object.keys(j).join());1"); ok(b.until(lambda: E('r4') == 'videoDetails,streamingData', 4), '재생목록처럼 다시 읽지 않고 옮겨도 지움', E('r4'))
s.got = []; b.go(s.b + '/host'); ok(b.until(lambda: E('window.m'), 8) == 'videoDetails,streamingData|videoDetails,streamingData|none', '다른 사이트에 끼워 넣은 영상', E('window.m'))
b.go('now://youtube'); ok(b.until(lambda: '지금 쓰는 방법' in (E("document.getElementById('main').innerText") or ''), 6), '설정 화면'); b.shot('yt_set.png')
# 막대에서 마우스가 어긋날 때 (떼기만 옴 · 끄는 중에 탭이 닫힘 · 줄을 다시 만듦)
b.cmd('open', urls=[s.a + '/p', s.a + '/w']); time.sleep(1); l = [i for i in b.cmd('t.map', c='deck')['l'] if i['k'] == 'Tab']; P = lambda ev, i, dx=0: b.cmd('t.mouse', c='deck', ev=ev, x=i['x'] + dx, y=i['y'])
for ev in ('up', 'rup', 'mup'): [P(ev, i) for i in b.cmd('t.map', c='deck')['l']]; b.cmd('t.key', k='Escape'); b.cmd('t.entry', k='Escape')
l = [i for i in b.cmd('t.map', c='deck')['l'] if i['k'] == 'Tab']; n = len(b.st()['tabs']); P('down', l[-1]); P('drag', l[-1], -40); b.cmd('close', tab=b.st()['tabs'][-1]['id']); P('up', l[0]); P('down', l[0]); P('drag', l[0], 30); P('drag', l[0], 60); b.cmd('t.mouse', c='deck', ev='rdown rup', x=l[0]['x'], y=l[0]['y']); P('up', l[0]); b.cmd('t.key', k='Escape'); time.sleep(.5); log = open(b.dir + '/log.txt', encoding='utf-8').read(); ok('오류:' not in log, '마우스가 어긋나도 오류 없음', log[log.find('오류:'):][:300] if '오류:' in log else ''); ok(len(b.st()['tabs']) >= 1 and b.cmd('ping')['ok'], '계속 움직임')
print('exit', b.quit(), OK); sys.exit(OK[1])
