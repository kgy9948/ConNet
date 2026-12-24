"""게임 모드: 켜지면 안 보는 탭을 멈추고 상한을 낮춤, 끝나면 되돌림, 소리 나는 탭은 남김"""
from drv import *
H = 'text/html; charset=utf-8'; s = Site({'/n': (H, '<title>n</title><script>let n=0;setInterval(()=>n++,50)</script>'), '/s': (H, '<title>s</title><script>let n=0;setInterval(()=>n++,50);function go(){const c=new AudioContext(),o=c.createOscillator(),g=c.createGain();g.gain.value=.0002;o.connect(g).connect(c.destination);o.start()}</script>'), '/v': (H, '<title>v</title><script>let n=0;setInterval(()=>n++,50)</script>')})
b = Browser('game', opts={'game': 'auto', 'game.cpu': 12}); T = lambda i: next(t for t in b.st()['tabs'] if t['id'] == i); b.go(s.a + '/n'); n = b.cur()['id']; b.cmd('mute', on=True)
b.cmd('open', urls=[s.a + '/s']); time.sleep(1); a = b.cur()['id']; b.ev('go()', g=True); time.sleep(1.5); aud = T(a)['aud']; b.cmd('open', urls=[s.b + '/v']); time.sleep(1); v = b.cur()['id']
ok(not b.cmd('t.gamefake', g='')['r'], '게임이 없으면 꺼짐'); ok(b.cmd('t.gamefake', g='testgame')['r'], '전체 화면 게임을 알아보면 켜짐'); time.sleep(1); ok(T(n)['s'] == 'Asleep', '안 보는 탭 멈춤', T(n)['s']); l = b.cmd('t.limits'); ok(l['cap'] == 12, 'CPU 상한이 게임 값으로', l['cap'])
if aud: ok(T(a)['s'] == 'Live', '소리 나는 탭은 그대로', T(a)['s'])
else: print('소리 장치가 없어 소리 탭은 확인하지 못함')
b.cmd('t.gamefake', g=''); time.sleep(.5); ok(not b.st()['game'] and b.cmd('t.limits')['cap'] <= 0, '게임이 끝나면 풀림', b.cmd('t.limits')['cap']); x = b.ev('n'); time.sleep(.5); ok(x is not None and b.ev('n') > x, '보던 탭은 이어서 돎'); b.cmd('select', tab=n); x = b.ev('n'); time.sleep(.5); ok(b.ev('n') > x, '멈췄던 탭도 누르면 이어서 돎')
b.cmd('act', id='game'); time.sleep(.8); ok(b.st()['game'], '단추로 켜기'); b.cmd('act', id='game'); time.sleep(.5); ok(not b.st()['game'], '단추로 끄기'); print('exit', b.quit(), OK); sys.exit(OK[1])
