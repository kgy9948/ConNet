"""시험용 페이지 (127.0.0.1 에서만). 에뮬레이터에서는 http://10.0.2.2:8767/"""
import http.server, re, sys, time, json, os, hashlib
BIG = bytes(range(256)) * 4096 * 24      # 24 MB
SVG = lambda n: ('<svg xmlns="http://www.w3.org/2000/svg" width="640" height="360"><rect width="640" height="360" fill="hsl(%d 55%% 55%%)"/><circle cx="320" cy="180" r="90" fill="#fff8"/></svg>' % (n * 47 % 360)).encode()
CSS = '<meta name=viewport content="width=device-width,initial-scale=1"><style>:root{color-scheme:light dark}body{font:17px/1.7 sans-serif;margin:0;padding:0 18px 60px;max-width:760px}header{position:sticky;top:0;margin:0 -18px;padding:14px 18px;background:%s;color:#fff;font-weight:700}a{color:#0a7f73;display:inline-block;padding:7px 0}img{max-width:100%%;border-radius:12px}.above-header-advert{background:#fc3;padding:20px}</style>'
LOREM = '바닷가 마을의 도서관은 아침 아홉 시에 문을 연다. 창가 자리에 앉으면 고깃배가 드나드는 모습이 보이고, 오래된 책 냄새와 커피 향이 섞인다. 사서는 새로 들어온 책을 닦아 선반에 꽂는다. '
def page(n, title, body, color=None): return ('<!doctype html><html lang=ko><head><meta charset=utf-8><title>%s</title><link rel=icon href="/icon%d.svg">%s</head><body><header>%s</header>%s</body></html>' % (title, n, CSS % (color or 'hsl(%d 45%% 38%%)' % (n * 47 % 360)), title, body)).encode()
PAGES = {
 '/': lambda: page(0, '시험 페이지', '<p>%s</p>' % LOREM + ''.join('<p><a href="%s">%s</a></p>' % x for x in [('/p1', '첫째 글로 가기'), ('/p2', '둘째 글로 가기'), ('/ads', '광고 페이지'), ('/map', '지도 (두 손가락)'), ('/dialogs', '대화 상자'), ('/files', '파일'), ('/big.bin', '큰 파일 받기')]) + '<img src="/pic1.svg"><p>%s</p>' % (LOREM * 5)),
 '/ads': lambda: page(5, '광고 시험', '<div class="above-header-advert" id="ad1">광고 자리 (사라져야 함)</div><p id=r>?</p><script>window.R={};fetch("https://www.google-analytics.com/collect?v=1").then(()=>R.f="ok",e=>R.f="fail");window.ga&&(R.ga=1)</script><script src="https://www.google-analytics.com/analytics.js" onload="R.s=\'load\'" onerror="R.s=\'error\'"></script><iframe src="https://ad.doubleclick.net/x" onload="R.i=1" width=300 height=60></iframe><p>%s</p>' % LOREM),
 '/map': lambda: page(6, '지도 흉내', '<div id=m style="touch-action:none;height:420px;background:#8cc;border-radius:14px">지도</div><div id=n style="height:420px;background:#cc8;margin-top:12px">막는 자리</div><script>window.G=0;m.addEventListener("touchmove",e=>{G++});n.addEventListener("touchmove",e=>{e.preventDefault();G++},{passive:false})</script>'),
 '/dialogs': lambda: page(7, '대화 상자', '<p><button onclick="window.A=confirm(\'정말 할까요?\')">confirm</button> <button onclick="window.A=prompt(\'이름은?\',\'홍길동\')">prompt</button> <button onclick="window.open(\'/p3\')">새 창</button></p><p><select><option>하나<option>둘</select> <input id=t placeholder="글 쓰기"> <input type=file accept="image/*"></p><p><a href="tel:0212345678">전화</a> <a href="intent://x#Intent;scheme=nope;package=com.none.app;S.browser_fallback_url=http%3A%2F%2F10.0.2.2%3A8767%2Fp4;end">앱 열기</a></p><p><button onclick="navigator.geolocation.getCurrentPosition(p=>window.A=1,e=>window.A=e.code)">위치</button> <a id=b download="메모.txt" href="#">blob</a></p><script>b.href=URL.createObjectURL(new Blob(["안녕"],{type:"text/plain"}))</script>'),
 '/files': lambda: page(8, '파일', '<p><a href="/named">한글 이름 파일</a></p><p><a href="/big.bin">24 MB</a></p>'),
 '/fp': lambda: page(9, '정보', '<pre id=o></pre><script>o.textContent=JSON.stringify({ua:navigator.userAgent,br:(navigator.userAgentData||{}).brands,mob:(navigator.userAgentData||{}).mobile,gpc:navigator.globalPrivacyControl,hw:navigator.hardwareConcurrency,cn:typeof cnPort,keys:Object.getOwnPropertyNames(window).filter(k=>/cn|_/.test(k)).slice(-9)},null,1)</script>'),
}
# 유튜브 흉내 (t_yt.py): 광고 정보가 든 자료와 광고 칸
YV, YC = 'abcdefghijk', 'UC' + 'a' * 22; YAD = {'adPlacements': [1], 'adSlots': [1], 'playerAds': [1], 'videoDetails': {'videoId': YV, 'channelId': YC, 'author': '시험 채널'}, 'streamingData': {'ok': 1}, 'pad': 'x' * 0}; YAD.pop('pad'); YF = {'contents': {'list': [{'videoRenderer': {'id': 1}}, {'adSlotRenderer': {'x': 1}}, {'richItemRenderer': {'content': {'adSlotRenderer': {}}}}, {'videoRenderer': {'id': 2}}]}}
YP = '''<!doctype html><meta charset=utf-8><title>yt</title><style>ytm-promoted-sparkles-web-renderer,ad-slot-renderer,ytm-merch-shelf-renderer{display:block}</style><body><div id=movie_player class="html5-video-player"><video></video><button class="ytp-skip-ad-button" onclick="window.sk=(window.sk||0)+1;movie_player.classList.remove('ad-showing')">skip</button><div class="ytp-ad-overlay-container">o</div></div><ytm-promoted-sparkles-web-renderer>AD</ytm-promoted-sparkles-web-renderer><ad-slot-renderer>AD</ad-slot-renderer><ytm-merch-shelf-renderer>m</ytm-merch-shelf-renderer><p id=k>keep</p>
<script>var ytInitialPlayerResponse = %s;var ytInitialData = %s;movie_player.getVideoData=()=>({video_id:'%s',author:'시험 채널'});
const K=o=>Object.keys(o).filter(k=>o[k]!==undefined).join();window.r0=[K(ytInitialPlayerResponse),ytInitialData.contents.list.length];const Q=JSON.stringify({playbackContext:{contentPlaybackContext:{x:1}}});
fetch('/youtubei/v1/player',{method:'POST',body:Q}).then(r=>r.json()).then(j=>{window.r1=Object.keys(j).join();const x=new XMLHttpRequest();x.open('POST','/youtubei/v1/player?x');x.onload=()=>{window.r2=Object.keys(JSON.parse(x.responseText)).join()};x.send(Q)})</script>''' % (json.dumps(YAD), json.dumps(YF), YV)
PAGES['/yt/w'] = lambda: YP.encode()
# 소리 · 동영상 (t_media.py). 동영상 파일은 CN_MED 폴더의 v.mp4: ffmpeg -f lavfi -i testsrc2=s=640x360:r=24 -f lavfi -i sine=440 -t 60 -c:v libx264 -pix_fmt yuv420p -c:a aac -movflags +faststart v.mp4
import struct, math
WAV = (lambda d: b'RIFF' + struct.pack('<I', 36 + len(d)) + b'WAVEfmt ' + struct.pack('<IHHIIHH', 16, 1, 1, 8000, 8000, 1, 8) + b'data' + struct.pack('<I', len(d)) + d)(bytes(int(128 + 20 * math.sin(i * .3)) for i in range(8000)) * 90)
MED = lambda: open(os.path.join(os.environ.get('CN_MED', '.'), 'v.mp4'), 'rb').read()
PAGES['/video'] = lambda: page(11, '동영상 시험', '<div id=w><video id=v src="/v.mp4" controls playsinline style="width:100%"></video></div><p><button id=b onclick="v.play()">재생</button> <button id=f onclick="w.requestFullscreen()">전체 화면</button></p><script>window.H=0;document.addEventListener("visibilitychange",()=>{H++;if(document.hidden)v.pause()});navigator.mediaSession.metadata=new MediaMetadata({title:"바닷가 영상",artist:"시험 가수"})</script>')
PAGES['/audio'] = lambda: page(12, '소리 시험', '<p><button id=b onclick="window.A=new Audio(\'/a.wav\');A.play()">재생</button></p>')
PAGES['/perm'] = lambda: page(14, '권한 시험', '<p><button id=c onclick="go({video:true})">카메라</button> <button id=m onclick="go({audio:true})">마이크</button> <button id=g onclick="navigator.geolocation.getCurrentPosition(p=>window.R=\'ok \'+p.coords.latitude,e=>window.R=\'no \'+e.code)">위치</button></p><video id=v autoplay muted playsinline style="width:100%"></video><script>function go(o){window.R=null;navigator.mediaDevices.getUserMedia(o).then(s=>{R="ok "+s.getTracks().map(t=>t.kind);if(o.video)v.srcObject=s},e=>R="no "+e.name)}</script>')
# 이어지는 목록: 끝나면 다음 문서로 옮겨 가 저절로 시작 (/list1 → /list2 → /list3). 그림은 /art.png
for _k in (1, 2, 3): PAGES['/list%d' % _k] = lambda k=_k: page(20 + k, '목록 %d' % k, '<video id=v src="/v.mp4" controls playsinline style="width:100%%"></video><p><button id=b onclick="v.play()">재생</button></p><meta property="og:image" content="/art.png"><script>window.kk=%d;v.onended=()=>%d<3&&(location="/list%d");if(%d>1)v.play().catch(e=>window.NO=e.name)</script>' % (k, k, k + 1, k))
ART = lambda: (lambda b: __import__('PIL.Image', fromlist=['x']).new('RGB', (512, 512), (240, 120, 40)).save(b, 'PNG') or b.getvalue())(__import__('io').BytesIO())
PAGES['/frame'] = lambda: page(13, '끼워 넣은 동영상', '<iframe src="/video" style="width:100%;height:420px" allow="autoplay;fullscreen"></iframe>')
# 작은 창 (t_pip.py): 글 가운데의 영상. 넘치면 자르는 칸 · 변형 · 위에 덮인 단추와 자막
PAGES['/float'] = lambda: page(15, '글 속의 영상', '<p>%s</p>' % (LOREM * 6) + '<div style="overflow:hidden;transform:translateZ(0);border-radius:12px;position:relative"><div id=w style="position:relative"><video id=v src="/v.mp4" loop playsinline style="width:100%;display:block"></video><div class=captions style="position:absolute;bottom:6%;left:0;right:0;text-align:center;color:#fff;font-weight:700">자막 한 줄</div><button id=c style="position:absolute;left:8px;bottom:8px">사이트 단추</button></div></div><p><button id=b onclick="v.play()">재생</button></p>' + '<p>%s</p>' % (LOREM * 14) + '<script>window.H=0;window.RS=0;document.addEventListener("visibilitychange",()=>{H++;if(document.hidden)v.pause()});window.RL=[];addEventListener("resize",()=>{RS++;RL.push([innerWidth,innerHeight,devicePixelRatio,Math.round(performance.now())])})</script>')
PAGES['/floatin'] = lambda: page(18, '틀', '<video id=v src="/v.mp4" loop playsinline style="width:100%;display:block"></video><button id=b style="width:100%;height:80px" onclick="v.play()">재생</button>')
PAGES['/floatno'] = lambda: page(16, '막은 영상', '<video id=v src="/v.mp4" disablepictureinpicture playsinline style="width:100%"></video><p><button id=b onclick="v.play()">재생</button></p>')
PAGES['/floatx'] = lambda: page(17, '다른 곳의 영상', '<p>%s</p><iframe src="http://localhost:8767/floatin" style="width:100%%;height:420px" allow="autoplay;fullscreen"></iframe><p>%s</p>' % (LOREM * 5, LOREM * 9))
# 바뀐 곳 · 페이지 고치기 (t_new.py): /shopset?price=..&stock=..&news=.. 로 내용을 바꿈
SHOP = {'price': '12,000', 'stock': '5', 'news': '겨울 옷 정리', 'gone': ''}
PAGES['/shop'] = lambda: b'' if SHOP['gone'] == 'all' else page(19, '동네 가게', '<p class=promo style="background:#fc8;padding:12px">오늘만 특가! 지금 앱을 받으세요</p><h2 id=name>손뜨개 장갑</h2>' + ('' if SHOP['gone'] else '<p>가격 <b class=price>%s원</b></p>' % SHOP['price']) + '<p class=stock>재고 %s개</p><h3>공지</h3><ul id=news><li>%s</li><li>매주 월요일은 쉽니다</li></ul><p><a href="/p1">첫째 글로 가기</a></p><script>setTimeout(()=>{const p=document.createElement("p");p.className="late";p.textContent="늦게 온 글";document.body.append(p)},700)</script><p>%s</p>' % (SHOP['stock'], SHOP['news'], LOREM * 6))
class H(http.server.BaseHTTPRequestHandler):
    protocol_version = 'HTTP/1.1'
    def log_message(self, *a): print(self.path, self.headers.get('Range', ''), file=sys.stderr, flush=True)
    def out(self, b, t='text/html; charset=utf-8', code=200, h={}):
        self.send_response(code); self.send_header('Content-Type', t); self.send_header('Content-Length', str(len(b)))
        for k, v in h.items(): self.send_header(k, v)
        self.end_headers(); self.wfile.write(b)
    def do_GET(self):
        p = self.path.split('?')[0]
        if p == '/shopset': import urllib.parse as U; SHOP.update(dict(U.parse_qsl(self.path.split('?', 1)[1], keep_blank_values=True))); return self.out(b'ok')
        if p in PAGES: return self.out(PAGES[p]())
        m = re.match(r'/p(\d+)$', p)
        if m: n = int(m[1]); return self.out(page(n + 1, '%d번째 글' % n, '<article><h1>바닷가 도서관 %d</h1><img src="/pic%d.svg">' % (n, n) + ''.join('<p>%s</p>' % (LOREM * 2) for _ in range(9)) + '</article><p><a href="/p%d">다음 글</a> <a href="/">처음으로</a></p>' % (n + 1)))
        m = re.match(r'/(pic|icon)(\d+)\.svg$', p)
        if m: return self.out(SVG(int(m[2])), 'image/svg+xml')
        if p == '/yt/p': return self.out(json.dumps(YAD).encode(), 'application/json')
        if p == '/art.png': return self.out(ART(), 'image/png')
        if p in ('/v.mp4', '/a.wav'):
            b = MED() if p == '/v.mp4' else WAV; r = re.match(r'bytes=(\d+)-(\d*)', self.headers.get('Range', '')); a = int(r[1]) if r else 0; z = int(r[2]) if r and r[2] else len(b) - 1; h = {'Accept-Ranges': 'bytes'}
            if r: h['Content-Range'] = 'bytes %d-%d/%d' % (a, z, len(b))
            return self.out(b[a:z + 1], 'video/mp4' if p == '/v.mp4' else 'audio/wav', 206 if r else 200, h)
        if p == '/named': return self.out('내용'.encode(), 'application/octet-stream', h={'Content-Disposition': "attachment; filename*=UTF-8''%ED%95%9C%EA%B8%80%20%EB%AC%B8%EC%84%9C.txt"})
        if p == '/auth': return self.out(page(3, '들어왔습니다', ''), code=200) if self.headers.get('Authorization') else self.out(b'no', code=401, h={'WWW-Authenticate': 'Basic realm="test"'})
        if p == '/big.bin':
            r = re.match(r'bytes=(\d+)-', self.headers.get('Range', '')); a = int(r[1]) if r else 0
            self.send_response(206 if r else 200); self.send_header('Content-Type', 'application/octet-stream'); self.send_header('Accept-Ranges', 'bytes'); self.send_header('ETag', '"v1"'); self.send_header('Content-Disposition', 'attachment; filename="big.bin"'); self.send_header('Content-Length', str(len(BIG) - a))
            if r: self.send_header('Content-Range', 'bytes %d-%d/%d' % (a, len(BIG) - 1, len(BIG)))
            self.end_headers()
            try:
                while a < len(BIG): self.wfile.write(BIG[a:a + 65536]); a += 65536; time.sleep(.04)
            except OSError: pass
            return
        self.out(b'not found', code=404)
print(hashlib.sha256(BIG).hexdigest(), flush=True); http.server.ThreadingHTTPServer(('127.0.0.1', 8767), H).serve_forever()
