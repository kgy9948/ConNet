"""영어 + 큰 글자(1.3배) 화면 모음: 잘린 글이 있는지 눈으로 볼 것"""
from drv import *
try:
    sh('settings put system font_scale 1.3'); fresh(lang='en'); door('load', H + '/p1'); loaded('/p1'); time.sleep(1); shot('k_page')
    for n in ('menu', 'site'): door('sheet', n); time.sleep(1.2); shot('k_' + n); door('sheet', '')
    for n in ('settings', 'learned', 'youtube', 'downloads', 'practice', 'about'): door('ui', n); time.sleep(1.3); shot('k_' + n)
    door('ui', ''); door('act', 'overview'); time.sleep(1.2); shot('k_over'); door('act', 'overview'); time.sleep(.6); door('act', 'input'); time.sleep(1.5); shot('k_input'); door('act', 'overview'); time.sleep(.8); door('act', 'overview'); time.sleep(.8); door('act', 'reader'); time.sleep(2); shot('k_read'); door('act', 'reader'); door('set', 'style=normal'); door('load', 'https://m.youtube.com/watch?v=aqz-KE-bpKQ'); door('act', 'mute'); loaded('youtube', 20); time.sleep(5); door('sheet', 'site'); time.sleep(1.5); shot('k_ytsite'); door('sheet', ''); door('set', 'firstrun.done=false'); time.sleep(1.2); shot('k_wiz'); door('set', 'firstrun.done=true')
finally: sh('settings put system font_scale 1.0')
print(sh('logcat -d -s AndroidRuntime:E | tail -5')); end()
