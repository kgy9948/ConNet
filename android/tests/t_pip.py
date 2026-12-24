"""작은 창: 탭 위(앱 안) · 앱 밖(시스템). 서버는 CN_MED=동영상 폴더로. YT=1 이면 진짜 유튜브도"""
from drv import *
import re
F = lambda: json.loads(door('flo')); fjs = lambda x: json.loads(door('fjs', x) or 'null'); home = lambda: key(3)
def adv(s=1.6): fjs('v.currentTime') > 54 and fjs('(v.currentTime=1,1)'); time.sleep(.3); a = fjs('v.currentTime'); time.sleep(s); return (fjs('v.currentTime') - a) % 60
def play(u='/float'): door('load', H + u); loaded(u); time.sleep(1); tapjs('window.b'); return wait(lambda: json.loads(door('media'))['sound'], 8, 'play')
PIN = lambda: sh('dumpsys activity activities | grep -m1 -i "pinned" | head -c 200'); W_, H_ = map(int, re.search(r'(\d+)x(\d+)$', sh('wm size')).groups()); q_ = dens()
def color(im, x, y): return im.getpixel((int(x), int(y)))
def box(): b = F()['box']; return b, (b[0] + b[2] / 2, b[1] + b[3] / 2)
adb('reverse', 'tcp:8767', 'tcp:8767'); fresh(); door('load', H + '/p1'); loaded('/p1'); door('open', H + '/float'); loaded('/float'); play(); time.sleep(1); shot('p_btn'); y0 = js('scrollY'); r0 = js('RS')
# 탭 위
door('act', 'float'); ok(wait(lambda: F()['ready'], 5), '탭 위에 띄움', F()); f = F(); ok(f['tab'] != f['cur'] and '/p1' in st()['tabs'][f['cur']]['u'], '앞에 보던 탭으로 옮겨 감', f); time.sleep(1.2); ok(adv() > 1 and fjs('H') == 0 and fjs('RS') == r0, '끊기지 않고 재생, 페이지는 모름', (fjs('H'), fjs('RS'))); b, _ = box(); ok(abs(b[2] / b[3] - 16 / 9) < .03, '영상 모양 그대로', b); shot('p_in')
wait(lambda: not F()['show'], 6); os.environ['KEEP'] = '1'; im = shot('p_in2', 2000); os.environ.pop('KEEP'); print('  ', b, F()['web'])
touch('300 %d,%d|%d,%d' % (b[0] + b[2] / 2, b[1] + b[3] / 2, b[2] / 2, 500)); time.sleep(1.2); f = F(); ok(f['corner'] == 0 and f['box'][0] < 60, '끌면 가까운 구석에 붙음', f); b = f['box']; cx, cy = b[0] + b[2] / 2, b[1] + b[3] / 2
touch('300 %d,%d;%d,%d|%d,%d;%d,%d' % (cx - 40, cy, cx + 40, cy, cx - 110, cy, cx + 110, cy)); time.sleep(1); f2 = F(); ok(f2['box'][2] > b[2] * 1.25, '두 손가락으로 키움', (b, f2['box'])); ok(f2['cur'] == f['cur'], '아래 탭은 그대로'); shot('p_big'); b = f2['box']; cx, cy = b[0] + b[2] / 2, b[1] + b[3] / 2
touch('300 %d,%d;%d,%d|%d,%d;%d,%d' % (cx - 160, cy, cx + 160, cy, cx - 100, cy, cx + 100, cy)); time.sleep(.8); b = F()['box']; cx, cy = b[0] + b[2] / 2, b[1] + b[3] / 2
if not F()['show']: tap(cx, cy); time.sleep(.5)
tap(cx, cy); ok(wait(lambda: not F()['on'], 4) and fjs('v.paused'), '멈춤 단추', F()); shot('p_ctl'); t = fjs('v.currentTime'); tap(cx + 46 * q_, cy); time.sleep(.8); ok(fjs('v.currentTime') - t > 9, '10초 앞으로', fjs('v.currentTime') - t); tap(cx, cy); ok(wait(lambda: F()['on'], 4), '다시 재생')
door('open', H + '/p2'); loaded('/p2'); ok(F()['tab'] >= 0 and adv() > 1, '새 탭을 열어도 이어짐'); door('sheet', 'menu'); time.sleep(1); shot('p_menu'); door('sheet', '')
f = F(); F()['show'] or (tap(cx, cy), time.sleep(.4)); tap(b[0] + 21 * q_, b[1] + 21 * q_); ok(wait(lambda: F()['tab'] < 0, 4), '탭으로 돌아가기', F()); time.sleep(1); f = F(); ok('/float' in st()['tabs'][f['cur']]['u'] and adv() > 1, '원래 탭에서 계속'); ok(abs(js('scrollY') - y0) < 4 and js('H') == 0 and js('document.querySelectorAll("[data-cnv],[popover]").length') == 0, '보던 자리 그대로, 손댄 것 없음', (y0, js('scrollY'), js('H'))); shot('p_back')
door('act', 'float'); wait(lambda: F()['ready']); time.sleep(.5); b, (cx, cy) = box(); F()['show'] or (tap(cx, cy), time.sleep(.4)); tap(b[0] + b[2] - 21 * q_, b[1] + 21 * q_); ok(wait(lambda: F()['tab'] < 0, 4), '닫기'); i = [k for k, x in enumerate(st()['tabs']) if '/float' in x['u']][0]; door('sel', str(i)); time.sleep(1); ok(js('v.paused'), '닫으면 멈춤')
# 탭을 옮기면 저절로
door('set', 'pip.tab=true'); tapjs('window.b'); wait(lambda: json.loads(door('media'))['sound']); door('sel', '0'); ok(wait(lambda: F()['ready'], 5) and adv() > 1, '탭을 옮기면 저절로 (설정)', F()); door('sel', str(i)); wait(lambda: F()['tab'] < 0); door('set', 'pip.tab=false'); door('sel', '0'); time.sleep(.8); ok(F()['tab'] < 0, '끄면 뜨지 않음'); door('sel', str(i)); time.sleep(.8)
# 앱 밖
js('v.paused') and tapjs('window.b'); time.sleep(1); y0 = js('scrollY'); hs = js('H'); r0 = js('RS'); door('act', 'pip'); ok(wait(lambda: F()['pip'], 10), '전체 화면을 거치지 않고 작은 창', F()); time.sleep(2.5); f = F(); ok(f['sys'] and f['ready'] and adv() > 1, '계속 재생', f); ok(abs(f['box'][2] / f['box'][3] - 16 / 9) < .05, '창의 모양', f['box']); shot('p_sys')
x = sh('dumpsys activity activities | grep -i -o -m3 "mPictureInPictureArgs[^}]*"'); print('  ', x[:300])
start(); ok(wait(lambda: not F()['pip'], 8), '앱으로 돌아옴'); ok(wait(lambda: F()['tab'] < 0, 5), '페이지의 제자리로'); time.sleep(1); ok(abs(js('scrollY') - y0) < 4 and js('H') == hs and js('RS') == r0 and adv() > 1, '보던 자리에서 계속', (y0, js('scrollY'), hs, js('H'), r0, js('RS'))); shot('p_ret')
home(); time.sleep(2); ok(not F()['pip'], '저절로 켜지지 않음 (기본)'); start(); time.sleep(1.5); door('set', 'pip.leave=true'); time.sleep(.5); home(); ok(wait(lambda: F()['pip'] and F()['ready'], 10), '나가면 저절로 (설정)', F()); time.sleep(2); ok(adv() > 1, '계속 재생'); shot('p_auto'); start(); wait(lambda: F()['tab'] < 0, 8); time.sleep(1); ok(abs(js('scrollY') - y0) < 4, '제자리'); door('set', 'pip.leave=false')
def closepip():      # 작은 창을 화면 아래로 끌어 닫음
    r = sh('dumpsys activity activities'); m = re.findall(r'mBounds=Rect\((\d+), (\d+) - (\d+), (\d+)\)', r); m = [list(map(int, x)) for x in m if 0 < int(x[2]) - int(x[0]) < W_ * .8 and int(x[3]) - int(x[1]) < H_ * .5]; print('   창', m[:2])
    x, y = (m[0][0] + m[0][2]) // 2, (m[0][1] + m[0][3]) // 2; sh('input draganddrop %d %d %d %d 900' % (x, y, W_ // 2, H_ - 90)); time.sleep(2.5)
door('act', 'pip'); wait(lambda: F()['pip']); time.sleep(2.5); closepip(); f = F(); ok(not f['pip'] and f['bg'] and adv() > 1, '닫으면 소리만 이어짐 (백그라운드 재생 켬)', f); start(); time.sleep(2); ok(F()['tab'] < 0 and adv() > 1, '돌아오면 페이지에서 계속', F())
door('set', 'bg.sound=false'); door('act', 'pip'); wait(lambda: F()['pip']); time.sleep(2.5); closepip(); f = F(); start(); time.sleep(2); ok(not f['pip'] and not f['bg'] and js('v.paused'), '끄면 닫을 때 멈춤', f); door('set', 'bg.sound=true')
# 탭 위에서 앱 밖으로, 다시 탭 위로
tapjs('window.b'); time.sleep(1); door('act', 'float'); wait(lambda: F()['ready']); time.sleep(.5); web = F()['web']; home(); ok(wait(lambda: F()['pip'] and F()['sys'], 10), '탭 위의 영상은 나가면 앱 밖으로', F()); time.sleep(2); ok(adv() > 1, '계속'); start(); ok(wait(lambda: not F()['sys'], 8) and F()['tab'] >= 0 and F()['web'] == web, '돌아오면 다시 탭 위에', F()); time.sleep(.8); shot('p_in3'); door('sel', str(F()['tab'])); time.sleep(1)
# 다른 사이트의 틀 · 막아 둔 영상 · 다음 문서
door('load', H + '/floatx'); loaded('/floatx'); time.sleep(1.5); r = js('(()=>{const b=document.querySelector("iframe").getBoundingClientRect();return [b.x,b.y,b.width]})()'); js('scrollTo(0,%d)' % (r[1] - 60)); time.sleep(.6); r = js('(()=>{const b=document.querySelector("iframe").getBoundingClientRect();return [b.x,b.y,b.width]})()'); print('   틀', r)
for dy in (300, 320, 280):      # 틀 안의 재생 단추
    tap((r[0] + 45) * q_, (r[1] + dy) * q_ + int(door('top'))); time.sleep(1.2)
    if json.loads(door('media'))['sound']: break
js('window.y1=scrollY'); door('act', 'float'); ok(wait(lambda: F()['ready'], 5), '다른 사이트의 틀 안 영상', F()); time.sleep(1.5); shot('p_frame'); ok(fjs('document.querySelector("iframe").matches(":popover-open")'), '바깥 문서가 틀을 올림'); door('sel', str(F()['tab'])); time.sleep(1); ok(js('Math.abs(scrollY-y1)') < 4 and js('document.querySelectorAll("[data-cnv],[popover]").length') == 0, '틀도 제자리', js('[scrollY,y1]')); shot('p_frame2')
play('/floatno'); door('act', 'pip'); time.sleep(1.2); f = F(); ok(f['tab'] < 0 and not f['pip'] and '못하게' in (f['toast'] or ''), '사이트가 막은 영상은 한 줄로 알림', f); i = [k for k, x in enumerate(st()['tabs']) if '/floatno' in x['u']][0]; door('sel', str(i))
play('/list1'); door('act', 'float'); wait(lambda: F()['ready']); fjs('(v.currentTime=v.duration-1.5,1)'); ok(wait(lambda: 'list2' in st()['tabs'][F()['tab']]['u'] and F()['ready'] and F()['on'], 14), '다음 문서의 영상도 이어서', F()); time.sleep(1); shot('p_next'); door('act', 'closetab'); door('sel', str(F()['tab'])); time.sleep(.5); door('act', 'closetab'); time.sleep(.6); ok(F()['tab'] < 0, '탭을 닫으면 끝', F())
# 넓은 화면
sh('wm size 1600x2560; wm density 320'); time.sleep(3); start(); time.sleep(1); play(); time.sleep(.8); shot('p_tab1', 900); door('set', 'lang=en'); door('act', 'float'); wait(lambda: F()['ready']); time.sleep(1); shot('p_tab2', 900); ok(adv() > 1, '태블릿 폭'); sh('wm size reset; wm density reset'); time.sleep(2)
sh('logcat -d -s ConNet:* AndroidRuntime:E | tail -12'); end()
