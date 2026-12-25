// 마우스 포인터: 합성 방식의 엔진(159 에서 확인)은 페이지가 cursor:none 을 푼 뒤의 첫 포인터를 알려 주지 않음 (CursorChanged 가 안 오고 Cursor 도 0 그대로).
// 영상 플레이어가 숨겼던 포인터를 되살려도 안 보이게 되므로, 엔진이 "없음" 이라는데 마우스가 움직이는 동안에만 포인터 밑의 틀에 직접 물어봄
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using NowKit;

namespace ConNet
{
    public sealed class PagePointer
    {
        [DllImport("user32.dll")] static extern IntPtr SetCursor(IntPtr c); [DllImport("user32.dll")] static extern IntPtr LoadCursorW(IntPtr i, IntPtr n); [DllImport("user32.dll")] public static extern IntPtr GetCursor();
        /// <summary>시험: 보이지 않는 데스크톱에는 진짜 마우스가 없으므로 늘 이 칸 위에 있다고 봄</summary>
        public static bool Fake;
        readonly WebPane _p; readonly Tab _t; IntPtr _own, _last; Point _at = new Point(int.MinValue, 0); int _seq, _none, _moved, _hold; bool _busy, _rest, _hid; public int Asked;
        public PagePointer(WebPane p, Tab t) { _p = p; _t = t; }
        bool Here { get { if (_p.IsDisposed || _p.Hands.Mine) return false; return Fake || _p.ClientRectangle.Contains(_p.PointToClient(Cursor.Position)); } }
        static int Now => Environment.TickCount;
        /// <summary>지금 보여야 할 포인터. 움직이는 중에 갑자기 온 "없음" 은 페이지에 확인할 때까지 앞의 것을 그대로 둠 (깜박이지 않게)</summary>
        IntPtr Want { get { if (_hid) return IntPtr.Zero; var e = _p.Engine; if (e != IntPtr.Zero) return e; return _own != IntPtr.Zero ? _own : _hold != 0 ? _last : IntPtr.Zero; } }
        public void Show() { if (_p.Hands.Mine) return; var c = Want; if (c != IntPtr.Zero) _last = c; SetCursor(c); }
        /// <summary>엔진이 알려 온 것이 언제나 먼저</summary>
        public void Changed() { bool none = _p.Engine == IntPtr.Zero, move = Now - _moved < 200; _hold = none && move && _last != IntPtr.Zero && !_hid ? Now + 160 | 1 : 0; _own = IntPtr.Zero; _seq++; _none = 0; if (!none) _hid = false; if (Here) Show(); if (none && move) Ask(); }
        public void Reset() { _own = _last = IntPtr.Zero; _hold = 0; _hid = false; _seq++; _none = 0; }
        /// <summary>페이지에 움직임을 넘긴 바로 뒤</summary>
        public void Moved(Point p) { if (p == _at) return; _at = p; _moved = Now; if (_hid) { _hid = false; if (Here) Show(); } if (_p.Engine == IntPtr.Zero) Ask(); if (!_rest && (_t.Audible || _t.Full)) Rest(); }
        async void Ask()
        {
            if (_busy) return; _busy = true; try
            {
                while (true)
                {
                    int seq = _seq, at = Now; var c = await _t.CursorAt(_at); if (_p.IsDisposed || _p.Engine != IntPtr.Zero) return; Asked++; bool wait = _hold != 0 && _hold - Now > 0;
                    if (seq == _seq && c != null) { if (c != "none") { _none = 0; _own = Load(c); _hold = 0; } else if (!wait) { _none++; _own = IntPtr.Zero; } } if (!wait && seq == _seq) _hold = 0; if (Here) Show();
                    await Task.Delay(wait && _own == IntPtr.Zero ? 30 : _own != IntPtr.Zero || _none > 12 ? 250 : 60); if (_p.IsDisposed || _p.Engine != IntPtr.Zero) return;
                    if (_moved - at < 0 && _hold == 0 && (_own == IntPtr.Zero || Now - _moved > 6000)) return;   // 그 사이에 더 움직이지 않았으면 끝. 우리가 보여 주는 동안에는 페이지가 다시 숨기는지 조금 더 봄
                }
            }
            catch (Exception ex) { Kit.Log("포인터 모양: " + ex.Message); }
            finally { _busy = false; }
        }
        /// <summary>가만히 있는 동안에는 페이지가 포인터를 숨겨도 엔진이 알려 주지 않음: 소리가 나거나 전체 화면일 때만, 멈춘 뒤 몇 초 동안 살펴 숨김</summary>
        async void Rest()
        {
            _rest = true; try
            {
                while (true)
                {
                    await Task.Delay(500); int still = Now - _moved; if (_p.IsDisposed || still > 8000 || !Here || _p.Engine == IntPtr.Zero) return; if (still < 900) continue;
                    int m = _moved, seq = _seq; var c = await _t.CursorAt(_at); if (_p.IsDisposed || c == null) return; if (c == "none" && m == _moved && seq == _seq) { _hid = true; if (Here) Show(); return; }
                }
            }
            catch (Exception ex) { Kit.Log("포인터 모양: " + ex.Message); }
            finally { _rest = false; }
        }
        public static int Id(string c)
        {
            switch (c)
            {
                case "pointer": case "grab": case "grabbing": return 32649; case "text": case "vertical-text": return 32513; case "wait": return 32514; case "progress": return 32650; case "crosshair": case "cell": return 32515; case "help": return 32651; case "move": case "all-scroll": return 32646; case "not-allowed": case "no-drop": return 32648;
                case "ew-resize": case "e-resize": case "w-resize": case "col-resize": return 32644; case "ns-resize": case "n-resize": case "s-resize": case "row-resize": return 32645; case "nwse-resize": case "nw-resize": case "se-resize": return 32642; case "nesw-resize": case "ne-resize": case "sw-resize": return 32643; default: return 32512;
            }
        }
        static IntPtr Load(string c) => LoadCursorW(IntPtr.Zero, (IntPtr)Id(c));
    }

    public sealed partial class Tab
    {
        // 답: 포인터 이름, 다른 사이트 틀 위면 [x, y] (그 틀 안의 자리), 모르면 빈 글
        const string CursorJs = @"((x,y)=>{const V=window===top&&visualViewport;if(V){x=x/V.scale+V.offsetLeft;y=y/V.scale+V.offsetTop}let d=document,e;for(let n=0;n<8;n++){if(d.pointerLockElement)return'none';e=d.elementFromPoint(x,y);while(e&&e.shadowRoot){const i=e.shadowRoot.elementFromPoint(x,y);if(!i||i===e)break;e=i}
if(!e)return'';if(e.localName!=='iframe'&&e.localName!=='frame')break;const r=e.getBoundingClientRect(),s=getComputedStyle(e),k=e.offsetWidth?r.width/e.offsetWidth:1,h=e.offsetHeight?r.height/e.offsetHeight:1;x=(x-r.left)/k-e.clientLeft-parseFloat(s.paddingLeft);y=(y-r.top)/h-e.clientTop-parseFloat(s.paddingTop);let c=null;try{c=e.contentDocument}catch(_){}if(!c){globalThis.__hnf=e;return[x,y]}d=c}
const s=d.defaultView.getComputedStyle(e),c=s.cursor.split(',').pop().trim();if(c!=='auto')return c;if(e.isContentEditable||e.localName==='textarea'||e.localName==='input'&&!/^(button|submit|reset|checkbox|radio|range|color|file|image)$/.test(e.type))return'text';if(s.userSelect==='none')return'default';const g=d.caretRangeFromPoint(x,y),t=g&&g.startContainer;if(!t||t.nodeType!==3||t.parentNode!==e)return'default';const a=d.createRange();a.selectNodeContents(t);for(const b of a.getClientRects())if(x>=b.left&&x<=b.right&&y>=b.top&&y<=b.bottom)return'text';return'default'})";
        /// <summary>이 자리(칸 안의 화소)에서 페이지가 바라는 포인터. 다른 사이트의 틀(iframe) 안까지. 모르면 null</summary>
        public async Task<string> CursorAt(Point p)
        {
            if (Inside || C == null || _content == 0 || Pane == null) return null; double z = C.ZoomFactor * Pane.DeviceDpi / 96.0, x = p.X / z, y = p.Y / z; string sid = null; int ctx = _content, gen = _gen;
            for (int n = 0; n < 5; n++)
            {
                var r = await CdpIn(sid, "Runtime.evaluate", MiniJson.O("expression", CursorJs + "(" + Js(x) + "," + Js(y) + ")", "contextId", (double)ctx, "returnByValue", true)); if (gen != _gen || r == null || r.ContainsKey("exceptionDetails") || !r.O("result").TryGetValue("value", out var v)) return null;
                if (v is string s) return s.Length > 0 ? s : null; if (!(v is List<object> l) || l.Count != 2) return null; x = Convert.ToDouble(l[0]); y = Convert.ToDouble(l[1]);
                r = await CdpIn(sid, "Runtime.evaluate", MiniJson.O("expression", "__hnf", "contextId", (double)ctx)); string id = r?.O("result").S("objectId"); if (string.IsNullOrEmpty(id)) return null; r = await CdpIn(sid, "DOM.describeNode", MiniJson.O("objectId", id)); _ = CdpIn(sid, "Runtime.releaseObject", MiniJson.O("objectId", id)); string f = r?.O("node").S("frameId"); if (string.IsNullOrEmpty(f)) return null;
                if (!_wall && !_kidsOn) { _kidsOn = true; await Cdp("Target.setAutoAttach", AttachArgs); await Task.Delay(150); } sid = _kids.FirstOrDefault(k => k.Frame == f)?.Sid ?? sid; r = await CdpIn(sid, "Page.createIsolatedWorld", MiniJson.O("frameId", f, "worldName", "hn")); ctx = r == null ? 0 : (int)r.N("executionContextId"); if (ctx == 0 || gen != _gen) return null;
            }
            return null;
        }
    }
}
