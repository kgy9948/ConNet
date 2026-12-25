"""보이지 않는 데스크톱의 창에 진짜 창 소식을 보내는 도우미"""
from drv import *
u.SetThreadDesktop.argtypes = [C.c_void_p]; u.SetThreadDesktop(D); EN = C.WINFUNCTYPE(W.BOOL, W.HWND, W.LPARAM)
u.PostMessageW.argtypes = [W.HWND, W.UINT, W.WPARAM, W.LPARAM]; u.SendMessageTimeoutW.argtypes = [W.HWND, W.UINT, W.WPARAM, W.LPARAM, W.UINT, W.UINT, C.c_void_p]
def rect(h): r = W.RECT(); u.GetWindowRect(h, C.byref(r)); return r.left, r.top, r.right - r.left, r.bottom - r.top
def text(h): b = C.create_unicode_buffer(300); u.GetWindowTextW(h, b, 300); return b.value
def tops(pid):
    r = []
    def f(h, _):
        d = W.DWORD(); u.GetWindowThreadProcessId(h, C.byref(d))
        if d.value == pid: r.append(h)
        return True
    u.EnumDesktopWindows(C.c_void_p(D), EN(f), 0); return r
def kids(h): r = []; u.EnumChildWindows(h, EN(lambda x, _: (r.append(x), True)[1]), 0); return r
def mains(b): return [h for h in tops(b.pid) if ' - ConNet' in text(h) and u.IsWindowVisible(h)]
def post(h, m, w, x, y): u.PostMessageW(h, m, w, ((y & 0xFFFF) << 16) | (x & 0xFFFF))
def tell(h, m, w=0, ms=4000): r = C.c_size_t(); return bool(u.SendMessageTimeoutW(h, m, w, 0, 2, ms, C.byref(r))), r.value
