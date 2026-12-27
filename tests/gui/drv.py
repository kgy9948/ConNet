"""창 시험 도우미: 보이지 않는 데스크톱에서 ConNet 를 켜고 파이프로 부탁. 시험 자료는 임시 폴더에만.
  쓰는 쪽: from drv import *; b = Browser(); b.open(url); b.shot('a.png'); b.close()"""
import ctypes as C, json, os, sys, time, threading, shutil, tempfile, http.server, socketserver, urllib.parse
from ctypes import wintypes as W
u = C.windll.user32; k = C.windll.kernel32
EXE = os.environ.get('HN_EXE') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '..', '..', 'bin', 'ConNet.exe')
TMP = os.environ.get('HN_TMP') or os.path.join(tempfile.gettempdir(), 'hn-gui'); os.makedirs(TMP, exist_ok=True)
u.CreateDesktopW.restype = C.c_void_p; u.CreateDesktopW.argtypes = [W.LPCWSTR, C.c_void_p, C.c_void_p, W.DWORD, W.DWORD, C.c_void_p]
DESK = 'hntest%d' % os.getpid(); D = u.CreateDesktopW(DESK, None, None, 0, 0x10000000, None); assert D
class SI(C.Structure): _fields_ = [('cb', W.DWORD), ('a', W.LPWSTR), ('desk', W.LPWSTR), ('t', W.LPWSTR), ('n', W.DWORD * 7), ('fl', W.DWORD), ('sw', W.WORD), ('c2', W.WORD), ('r2', C.c_void_p), ('hi', W.HANDLE), ('ho', W.HANDLE), ('he', W.HANDLE)]
class PI(C.Structure): _fields_ = [('hp', W.HANDLE), ('ht', W.HANDLE), ('pid', W.DWORD), ('tid', W.DWORD)]
def start(args):
    si = SI(); si.cb = C.sizeof(SI); si.desk = DESK; pi = PI(); cmd = '"%s" %s' % (os.path.abspath(EXE), args)
    assert k.CreateProcessW(None, C.create_unicode_buffer(cmd), None, None, False, 0x4000, None, None, C.byref(si), C.byref(pi)), k.GetLastError(); return pi
import atexit
RUN = []
atexit.register(lambda: [k.TerminateProcess(W.HANDLE(p.hp), 1) for p in RUN])   # 시험이 중간에 죽어도 켠 것은 끔
class Browser:
    def __init__(s, name='main', args='', opts=None, fresh=True, wait=True):
        s.dir = os.path.join(TMP, name)
        if fresh and os.path.isdir(s.dir): shutil.rmtree(s.dir, ignore_errors=True)
        os.makedirs(s.dir, exist_ok=True); f = os.path.join(s.dir, 'settings.json')
        if fresh or opts: o = {} if fresh or not os.path.exists(f) else json.load(open(f, encoding='utf-8')); o.update({'firstrun.done': True, 'boot.anim': False, 'lists.auto': False, 'lang': 'ko', 'theme': 'light', 'game': 'off'} if fresh else {}); o.update(opts or {}); o.update({'lang': 'en'} if '--en' in sys.argv else {}); o.update({'theme': 'dark'} if '--dark' in sys.argv else {}); json.dump(o, open(f, 'w', encoding='utf-8'))
        p = os.path.join(s.dir, 'pipe.txt')
        if os.path.exists(p): os.remove(p)
        s.t0 = time.time(); s.pi = start('--data "%s" --test --quiet-ui %s' % (s.dir, args)); s.pid = s.pi.pid; RUN.append(s.pi)
        if wait:
            for _ in range(2400):
                if os.path.exists(p) and os.path.getsize(p) > 5: break
                time.sleep(.05)
            s.pipe = open(p).read().strip(); s.cmd('ping'); s.up = time.time() - s.t0
    def cmd(s, _c, /, **a):
        a['cmd'] = _c
        for i in range(100):
            try:
                with open(r'\\.\pipe' + '\\' + s.pipe, 'r+b', buffering=0) as f:
                    f.write((json.dumps(a) + '\n').encode()); b = b''
                    while not b.endswith(b'\n'):
                        x = f.read(65536)
                        if not x: break
                        b += x
                    return json.loads(b.decode('utf-8'))
            except OSError as e: time.sleep(.05)
        raise RuntimeError('pipe ' + _c)
    def st(s): return s.cmd('t.state')
    def cur(s): return next(t for t in s.st()['tabs'] if t['cur'])
    def ev(s, js, **a): return s.cmd('t.eval', js=js, **a).get('r')
    def until(s, f, sec=12, what=''):
        e = time.time() + sec * float(os.environ.get('HN_SLOW', '1'))   # 바쁜 PC 에서는 더 기다림
        while time.time() < e:
            try:
                r = f()
                if r: return r
            except (StopIteration, KeyError, TypeError, PermissionError): pass      # 앱이 막 쓰고 있는 파일은 다음에 다시
            time.sleep(.12)
        return None
    def go(s, url, sec=20): s.cmd('go', url=url); time.sleep(.15); e = time.time() + 1; return s.until(lambda: s.cur()['notice'] or not s.cur()['load'] and (s.cur()['u'].rstrip('/') == url.rstrip('/') and s.cur()['s'] == 'Live' or time.time() > e), sec)
    def shot(s, name): p = os.path.join(TMP, name); s.cmd('t.real', path=p.replace('\\', '/')); return p
    def gone(s, sec=30):
        for _ in range(sec * 10):
            c = W.DWORD(); k.GetExitCodeProcess(W.HANDLE(s.pi.hp), C.byref(c))
            if c.value != 259: return True
            time.sleep(.1)
        return False
    def quit(s):
        try: s.cmd('quit')
        except Exception: pass
        for _ in range(60):
            c = W.DWORD(); k.GetExitCodeProcess(W.HANDLE(s.pi.hp), C.byref(c))
            if c.value != 259: return c.value
            time.sleep(.1)
        k.TerminateProcess(W.HANDLE(s.pi.hp), 1); return -1
OK = [0, 0]
def ok(c, what, extra=''):
    OK[0 if c else 1] += 1; print(('ok   ' if c else 'FAIL ') + what + (('   ' + str(extra)[:300]) if not c or extra else ''), flush=True); return c
class Site:
    """127.0.0.1 · localhost 시험 서버. pages: 길 → (종류, 내용 또는 함수(요청)→(코드, 머리글, 내용))"""
    def __init__(s, pages):
        s.log = []; me = s
        class H(http.server.BaseHTTPRequestHandler):
            protocol_version = 'HTTP/1.1'
            def do_GET(h):
                h.body = h.rfile.read(int(h.headers.get('Content-Length') or 0)) if h.command == 'POST' and not hasattr(h, 'took') else b''; p = urllib.parse.urlsplit(h.path); me.log.append((h.headers.get('Host'), h.path, dict(h.headers))); x = pages.get(p.path)
                if x is None: code, hd, b = 404, {'Content-Type': 'text/plain'}, b'404'
                elif callable(x): code, hd, b = x(h)
                else: code, hd, b = 200, {'Content-Type': x[0]}, x[1]
                if isinstance(b, str): b = b.encode()
                try:
                    h.send_response(code)
                    for a, v in hd.items():
                        for q in (v if isinstance(v, list) else [v]): h.send_header(a, q)
                    if 'Content-Length' not in hd: h.send_header('Content-Length', str(len(b)))
                    h.end_headers(); h.wfile.write(b)
                except OSError: pass
            do_POST = do_GET
            def log_message(*a): pass
        class S(socketserver.ThreadingMixIn, http.server.HTTPServer): daemon_threads = True; handle_error = lambda *a: None
        s.s = S(('127.0.0.1', 0), H); s.port = s.s.server_address[1]; threading.Thread(target=s.s.serve_forever, daemon=True).start(); s.a = 'http://127.0.0.1:%d' % s.port; s.b = 'http://localhost:%d' % s.port
    def hits(s, path): return [x for x in s.log if x[1].split('?')[0] == path]
