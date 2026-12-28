"""잘 나오는 영상을 막힌 것으로 잘못 보고 다시 열지 않음. 정말 막힌 것은 알아봄. 모두 우리 시험 페이지. 갈래를 이름으로 골라 따로 돌릴 수 있음"""
import sys
from drv import *
V = 'abcdefghijk'; ARG = sys.argv[1:]; H = 'text/html; charset=utf-8'; hits = []
# T 가 흐르면(S.run) 재생 중. 광고는 길이 D 가 다름
PG = '''<!doctype html><title>yt</title><body style="margin:0;background:#0f0f0f;color:#fff">%s<div id=main class="html5-video-player" style="position:relative;width:860px;height:484px;background:#000"><video style="width:100%%;height:100%%"></video></div><script>
var ytInitialPlayerResponse={playabilityStatus:{status:'OK'},videoDetails:{videoId:'abcdefghijk',channelId:'UCaaaaaaaaaaaaaaaaaaaaaa',title:'t',lengthSeconds:'300'}};window.S={run:1,rs:4,pa:false,st:1};let T=0,D=300,R=1;
const P=document.querySelector('#main'),vd=P.querySelector('video');for(const [k,g,s] of [['currentTime',()=>T,x=>{T=x}],['duration',()=>D],['paused',()=>S.pa],['readyState',()=>S.rs],['playbackRate',()=>R,x=>{R=x}]])Object.defineProperty(vd,k,{get:g,set:s||(()=>{})});vd.play=()=>Promise.resolve();setInterval(()=>{if(S.run)T+=.2},200);
P.getVideoData=()=>({video_id:'abcdefghijk',author:'a'});P.getPlayerResponse=()=>ytInitialPlayerResponse;P.getPlayerState=()=>S.st;
const Q=document.querySelector('#pre');if(Q){Q.getVideoData=()=>({video_id:'zzzzzzzzzz1',author:'b'});Q.getPlayerResponse=()=>({playabilityStatus:{status:'OK'},videoDetails:{videoId:'zzzzzzzzzz1',lengthSeconds:'90'}});Q.getPlayerState=()=>-1}
const notice=()=>document.body.insertAdjacentHTML('beforeend','<tp-yt-paper-dialog><ytd-enforcement-message-view-model>x</ytd-enforcement-message-view-model></tp-yt-paper-dialog>'),err=()=>P.insertAdjacentHTML('beforeend','<div class=ytp-error style="display:block">x 282054944</div>');</script>'''
pre = {'v': ''}; s = Site({'/w': lambda h: (hits.append(h.path), (200, {'Content-Type': H}, PG % pre['v']))[1]})
RULES = 'redirect ||www.youtube.com/watch %s/w\nblock ||www.youtube.com/favicon.ico\nblock ||www.youtube.com/youtubei/\nblock ||i.ytimg.com' % s.a
def calm(n, js, say, wait=13, p='', mode=0):
    if ARG and n not in ARG: return
    pre['v'] = p; b = Browser('ytplay_' + n, opts={'dev.rules': RULES, 'style': 'connet', 'yt.sb': False, 'yt.wait': 3, 'yt.mode': mode}); b.cmd('t.ytnet', ok=True); hits.clear(); b.go('https://www.youtube.com/watch?v=' + V); time.sleep(5); js and b.ev(js); time.sleep(wait); ok(len(hits) == 1 and not any(x['id'] == 'yt' for x in b.cur()['bars']), n + ': ' + say, (len(hits), b.cur()['bars'])); 'err()' in js and ok(b.ev("[...document.querySelectorAll('.ytp-error')].every(x=>!x.getClientRects().length)"), n + ': 덮고 있던 오류 화면을 걷음'); b.quit()
def real(n, js, say):
    if ARG and n not in ARG: return
    pre['v'] = ''; b = Browser('ytplay_' + n, opts={'dev.rules': RULES, 'style': 'connet', 'yt.sb': False, 'yt.wait': 3}); b.cmd('t.ytnet', ok=True); hits.clear(); b.go('https://www.youtube.com/watch?v=' + V); time.sleep(5); b.ev(js); ok(b.until(lambda: len(hits) == 2, 25), n + ': ' + say, len(hits)); b.quit()
calm('play', '', '그냥 재생')
calm('notice', 'notice();1', '안내가 떴다가 치워지고 영상은 계속 나옴')
calm('notice2', 'S.run=0;S.pa=true;notice();setTimeout(()=>{S.run=1;S.pa=false},1500);1', '안내로 잠깐 멈췄다가 이어짐')
calm('paused', 'S.run=0;S.pa=true;notice();1', '사람이 멈춰 둔 영상')
calm('adclass', "P.classList.add('ad-showing');1", '광고 표시만 남고 영상이 나옴')
calm('ads', "P.classList.add('ad-showing');let k=0;const nx=()=>{D=k%2?15:20;T=0;S.run=0;if(++k>4){D=300;P.classList.remove('ad-showing');S.run=1}else setTimeout(nx,2000)};nx();1", '짧은 광고가 이어서 여러 개')
calm('error', 'err();1', '지난 오류 화면이 남아 있어도 영상이 나옴')
calm('errplay', 'S.run=0;S.pa=true;vd.play=()=>{S.run=1;S.pa=false;return Promise.resolve()};err();1', '오류 화면만 걷으면 나오는 영상은 다시 열지 않음')
calm('preview', '', '목록의 미리 보기 재생기가 앞에 있음', p='<div id=pre class="html5-video-player" style="width:320px;height:180px;position:absolute;left:900px"><video></video></div>')
calm('hidpre', '', '숨은 미리 보기 재생기가 앞에 있음', p='<div style="display:none"><div id=pre class="html5-video-player"><video></video></div></div>')
calm('v2notice', 'notice();1', 'v2 에서도', mode=4)
real('rnotice', 'S.run=0;S.rs=0;notice();1', '안내가 뜨고 영상이 끊기면 다른 방법으로')
real('rerror', 'S.run=0;err();1', '오류로 멈추면 다른 방법으로')
real('rad', "P.classList.add('ad-showing');D=40;S.run=0;1", '넘어가지 않는 광고면 다른 방법으로')
print('exit', OK); sys.exit(OK[1])
