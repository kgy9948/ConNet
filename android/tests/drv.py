"""에뮬레이터 시험 도우미: 앱의 시험용 문(TestDoor, 시험판에만 있음)과 adb"""
import subprocess, json, time, os, sys, base64
S = ['adb', '-s', os.environ.get('CN_SER', 'emulator-5580')]; PK = 'com.namulabs.connet.test'; OUT = os.environ.get('CN_OUT', '.'); H = 'http://10.0.2.2:8767'
def adb(*a, t=60, raw=False):
    r = subprocess.run(S + list(a), capture_output=True, timeout=t, env=dict(os.environ, MSYS_NO_PATHCONV='1')); return r.stdout if raw else r.stdout.decode('utf-8', 'replace').strip()
def sh(c, **k): return adb('shell', c, **k)
def q(s): return "'" + s.replace("'", "'\\''") + "'"
def door(c, a=''):
    r = sh('am broadcast -n %s/com.namulabs.connet.TestDoor --es c %s --es a %s' % (PK, c, q(a))); i = r.find('data="'); return r[i + 6:r.rfind('"')] if i >= 0 else r[-200:]
def st(): return json.loads(door('state'))
def js(x): return json.loads(door('js', x) or 'null')
def shot(n, w=None):
    b = adb('exec-out', 'screencap', '-p', raw=True); p = os.path.join(OUT, n + '.png'); open(p, 'wb').write(b)
    from PIL import Image; im = Image.open(p).convert('RGB'); im.thumbnail((w or 540, 1200)); im.save(p.replace('.png', '.jpg'), quality=80); os.remove(p) if not os.environ.get('KEEP') else 0; return im
def wait(f, t=12, what=''):
    e = time.time() + t; x = None
    while time.time() < e:
        try:
            x = f()
            if x: return x
        except Exception as z: x = z
        time.sleep(.35)
    print('  TIMEOUT', what, str(x)[:200]); return None
def loaded(u='', t=15): return wait(lambda: (lambda s: (lambda c: c['p'] == 100 and u in c['u'] and s)(s['tabs'][s['cur']]))(st()), t, 'load ' + u)
def start(url=None): sh('am start -n %s/com.namulabs.connet.MainActivity' % PK + (' -a android.intent.action.VIEW -d ' + q(url) if url else ''))
def touch(s): door('touch', s); 
def key(k): sh('input keyevent ' + str(k))
def swipe(*a): sh('input swipe ' + ' '.join(map(str, a)))
def tap(x, y): sh('input tap %d %d' % (x, y))
def dens(): import re; return int(re.search(r'(\d+)$', sh('wm density')).group(1)) / 160
def tapjs(expr):
    'sel 또는 자바스크립트 식의 요소를 진짜로 누름'
    r = js('(()=>{const e=%s;e.scrollIntoView({block:"center"});const b=e.getBoundingClientRect();return [b.x+b.width/2,b.y+b.height/2]})()' % expr); d = dens(); time.sleep(.25); top = int(door('top')); tap(r[0] * d, r[1] * d + top)
def follow(u):
    '사람이 누른 것처럼 옮겨 감 (누르지 않고 옮긴 페이지는 엔진이 뒤로 갈 곳으로 치지 않음)'
    cur = lambda: (lambda s: s['tabs'][s['cur']])(st()); was = cur()['u']
    js('(()=>{const a=document.createElement("div");a.id="cn_go";a.style.cssText="position:fixed;left:20px;top:200px;width:160px;height:90px;background:#f0f;z-index:2147483647";a.onclick=e=>{e.stopPropagation();a.remove();location.href=%s};document.documentElement.append(a);return 1})()' % json.dumps(u)); time.sleep(.3); d = dens(); y = 245 * d + int(door('top')); tap(100 * d, y)
    for _ in range(3):      # 느린 에뮬레이터에서 첫 두드림을 놓칠 때
        time.sleep(.8)
        c = cur()
        if c['u'] != was or c['p'] < 100: return      # 옮겨 가는 중에는 페이지에 묻지 않음 (답이 오지 않을 수 있음)
        tap(100 * d, y)
def link(h): tapjs('document.querySelector("a[href=\'%s\']")' % h)
BAD = []; N = [0]
def ok(c, name, info=''):
    N[0] += 1; print(('ok   ' if c else 'FAIL ') + name + ('' if c else '  ' + str(info)[:300])); c or BAD.append(name); return c
def ui(text):
    sh('rm -f /sdcard/u.xml; uiautomator dump /sdcard/u.xml'); x = sh('cat /sdcard/u.xml'); import re
    for m in re.finditer(r'<node[^>]*>', x):
        n = m[0]
        if ('text="%s"' % text) in n or ('content-desc="%s"' % text) in n: b = list(map(int, re.findall(r'\d+', re.search(r'bounds="([^"]*)"', n)[1]))); return (b[0] + b[2]) // 2, (b[1] + b[3]) // 2
    return None
def hit(text, t=6): p = wait(lambda: ui(text), t, 'ui ' + text); p and tap(*p); return p
def fresh(**o):
    sh('settings put global hide_error_dialogs 1'); sh('settings put secure long_press_timeout 400')
    '차단 목록만 남기고 처음 상태로'
    sh('am force-stop ' + PK); d = dict([('firstrun.done', True), ('style', 'connet'), ('style.picked', True), ('dev.reqlog', True), ('dl.ask', False), ('lists.auto', False), ('lang', 'ko')]); d.update({k.replace('_', '.'): v for k, v in o.items()})
    if 'not debuggable' in sh('run-as %s ls 2>&1' % PK):      # 줄인 시험판: 파일을 만질 수 없어 모두 지우고 문으로 설정
        sh('pm clear ' + PK); sh('pm grant %s android.permission.POST_NOTIFICATIONS' % PK); start(); wait(lambda: 'rules' in st() and not st()['lists'], 120, 'rules'); door('set', '\n'.join('%s=%s' % (k, str(v).lower() if isinstance(v, bool) else v) for k, v in d.items())); time.sleep(1.5); return
    have = 'filters.bin' in sh('run-as %s ls files/lists' % PK); sh('run-as %s sh -c "cd /data/data/%s; mkdir -p files; rm -rf files/session.json files/risks.json files/pins.json files/board files/settings-copies files/state files/pics files/history.db* files/sites.json files/downloads.json files/bookmarks.json app_webview/Default/Cookies* cache/*"' % (PK, PK))
    open(os.path.join(OUT, 'opts.json'), 'w').write(json.dumps(d)); adb('push', os.path.join(OUT, 'opts.json'), '/data/local/tmp/opts.json'); sh('run-as %s cp /data/local/tmp/opts.json files/opts.json' % PK)
    start(); wait(lambda: st()['cur'] >= 0, 25, 'start'); wait(lambda: st().get('rules') and not st()['lists'], 90 if not have else 20, 'rules'); time.sleep(1)

def end(): print('%d checks, %d bad %s' % (N[0], len(BAD), BAD)); sys.exit(1 if BAD else 0)
