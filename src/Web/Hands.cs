// 터치: 가장자리에서 끌면 이전/다음 페이지, 두 손가락으로 오므리면 한눈에 보기, 두 · 세 손가락 두드리기. 나머지는 모두 페이지로
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using NowKit;

namespace ConNet
{
    /// <summary>탭의 지나온 페이지 그림 (가장자리 끌기에서 밑에 보임). 압축한 채로 조금만</summary>
    public static class Shots
    {
        static readonly List<(string key, byte[] jpg)> _l = new List<(string, byte[])>(); static string Key(Tab t, string url) => t.Id + "|" + url;
        public static void Put(Tab t, string url, byte[] jpg) { if (jpg.Length > 1500000) return; string k = Key(t, url); _l.RemoveAll(x => x.key == k); _l.Add((k, jpg)); while (_l.Count > 10) _l.RemoveAt(0); }
        public static Bitmap Get(Tab t, string url) { string k = Key(t, url); var b = _l.LastOrDefault(x => x.key == k).jpg; if (b == null) return null; try { using (var m = new MemoryStream(b)) using (var i = Image.FromStream(m)) return new Bitmap(i); } catch { return null; } }
        public static void Drop(Tab t) => _l.RemoveAll(x => x.key.StartsWith(t.Id + "|")); public static void Clear() => _l.Clear();
    }

    public sealed class Hands : IDisposable
    {
        enum Md { None, Page, Wait, Pull, Pinch, Eat }   // Wait: 가장자리에서 시작해 아직 모름 · Eat: 우리 것으로 정해 페이지에 안 보냄
        sealed class F { public Point S, P; public int T; public WebPane.Ptr Last; public bool Sent; }
        readonly WebPane _p; readonly Tab _t; readonly Dictionary<uint, F> _f = new Dictionary<uint, F>(); Md _m; int _dir, _most, _t0; double _d0; bool _moved, _can, _asked; float _v; int _vt; Point _vp; Bitmap _pic; readonly Timer _an = new Timer { Interval = 10 }; Action<double> _step; Action _end; int _at, _ms;
        public static bool LastTouch, Multi; public static int Downs;   // 손가락을 댄 횟수 (한 번 누름에 메뉴 소식이 두 번 와도 한 번만)
        public Hands(WebPane p, Tab t) { _p = p; _t = t; _an.Tick += (s, e) => { double k = Math.Min(1, (Environment.TickCount - _at) / (double)_ms); _step(1 - Math.Pow(1 - k, 3)); if (k >= 1) { _an.Stop(); var x = _end; _end = null; x?.Invoke(); } }; }
        public void Dispose() { _an.Dispose(); _pic?.Dispose(); _pic = null; }
        /// <summary>지금 우리 손짓 중인가</summary>
        public bool Mine => _m == Md.Pull || _m == Md.Pinch || _an.Enabled;
        int D(double v) => (int)(v * _p.K); void Run(int ms, Action<double> step, Action end) { _step = step; _end = end; _ms = ms; _at = Environment.TickCount; if (App.Quiet) { step(1); end?.Invoke(); } else _an.Start(); }

        public void Pointer(int msg, WebPane.Ptr r)
        {
            _t.Win?.Used(!r.Pen); LastTouch = !r.Pen; if (r.Pen) { if (msg == 0x246) _t.Focus(); _p.Forward(msg, r); return; } uint id = r.P.id; var q = _p.PointToClient(r.P.px); if (_an.Enabled) { if (msg == 0x246) _m = Md.Eat; }
            if (msg == 0x246) Down(id, q, r); else if (_f.TryGetValue(id, out var f)) { f.P = q; f.Last = r; if (msg == 0x245) Move(f, r); else Up(id, f, r, msg == 0x24C); }
        }
        void Down(uint id, Point q, WebPane.Ptr r)
        {
            Downs++; var f = new F { S = q, P = q, T = Environment.TickCount, Last = r }; _f[id] = f; int n = _f.Count; Multi = n > 1; if (n == 1) { _most = 1; _moved = false; _t0 = f.T; _asked = _can = false; if (_m != Md.Eat || !_an.Enabled) _m = Md.Page; _t.Focus(); int e = D(22); if (Opts.On("touch.edge") && !_an.Enabled && (q.X < e || q.X > _p.Width - e)) { _m = Md.Wait; _dir = q.X < e ? -1 : 1; } } else _most = Math.Max(_most, n);
            if (n == 2) { _d0 = Gap(); if (_m == Md.Wait) { _m = Md.Page; Late(); } if (Opts.On("touch.pinch")) Ask(); } if (n == 3 && _m == Md.Page) { Take(); _m = Md.Eat; _d0 = Gap(); }   // 세 손가락은 언제나 우리 것
            if (_m == Md.Page) { f.Sent = true; _p.Forward(0x246, r); }
        }
        // 가장자리에서 시작했지만 끌기가 아니었음: 늦게라도 페이지에
        void Late() { foreach (var f in _f.Values.Where(x => !x.Sent)) { f.Sent = true; _p.Forward(0x246, f.Last); } }
        void Take() { foreach (var f in _f.Values.Where(x => x.Sent)) { f.Sent = false; _p.Forward(0x247, f.Last, true); } }
        double Gap() { var l = _f.Values.Select(x => x.P).ToList(); double s = 0; int n = 0; for (int i = 0; i < l.Count; i++) for (int j = i + 1; j < l.Count; j++) { s += Math.Sqrt(Math.Pow(l[i].X - l[j].X, 2) + Math.Pow(l[i].Y - l[j].Y, 2)); n++; } return n == 0 ? 0 : s / n; }
        /// <summary>두 손가락 오므리기를 우리가 써도 되는가: 페이지가 더 줄일 수 없는 크기이고, 지도 · 그림판처럼 스스로 쓰는 자리가 아닐 때</summary>
        async void Ask() { if (_asked) return; _asked = true; var l = _f.Values.ToList(); double z = _t.C?.ZoomFactor ?? 1; int x = (int)(l.Average(f => f.S.X) / z / Px), y = (int)(l.Average(f => f.S.Y) / z / Px); var r = await _t.Mine("(()=>{if(visualViewport&&visualViewport.scale>1.02)return 0;let e=document.elementFromPoint(" + x + "," + y + ");for(;e;e=e.parentElement){const t=getComputedStyle(e).touchAction;if(t==='none'||t.includes('pan')&&!t.includes('pinch'))return 0}return 1})()"); if (_f.Count >= 2) _can = r is double d && d == 1; }
        double Px => _p.DeviceDpi / 96.0;
        void Move(F f, WebPane.Ptr r)
        {
            int dx = f.P.X - f.S.X, dy = f.P.Y - f.S.Y; if (Math.Abs(dx) + Math.Abs(dy) > D(12)) _moved = true;
            if (_m == Md.Wait) { if (Math.Abs(dy) > D(14) && Math.Abs(dy) > Math.Abs(dx)) { _m = Md.Page; Late(); } else if (dx * -_dir > D(10)) StartPull(); else return; }
            if (_m == Md.Pull) { Pull(f); return; } if (_f.Count >= 2 && (_m == Md.Page && _can || _m == Md.Eat && _most >= 3 && Opts.On("touch.pinch")) && _d0 > D(60)) { double k = Gap() / _d0; if (k < .88 && !_t.Full) { if (_m == Md.Page) Take(); _m = Md.Pinch; _d0 = Gap(); _p.Behind = g => g.Clear(Overview.Back0); } }
            if (_m == Md.Pinch) { Pinch(); return; } if (_m == Md.Page && f.Sent) _p.Forward(0x245, r);
        }
        void Up(uint id, F f, WebPane.Ptr r, bool lost)
        {
            var m = _m; _f.Remove(id); if (m == Md.Page && f.Sent) _p.Forward(0x247, r, lost); if (m == Md.Wait) { _m = Md.None; if (!lost) { _p.Send(Microsoft.Web.WebView2.Core.CoreWebView2MouseEventKind.Move, 0, 0, f.P); _p.Send(Microsoft.Web.WebView2.Core.CoreWebView2MouseEventKind.LeftButtonDown, 1, 0, f.P); _p.Send(Microsoft.Web.WebView2.Core.CoreWebView2MouseEventKind.LeftButtonUp, 0, 0, f.P); } return; }
            if (m == Md.Pull) { EndPull(f, lost); _m = Md.Eat; } else if (m == Md.Pinch && _f.Count < 2) { EndPinch(lost); _m = Md.Eat; }
            if (_f.Count > 0) return; _m = Md.None; if (lost || _moved || Environment.TickCount - _t0 > 450 || m == Md.Pull || m == Md.Pinch) return; if (_most == 2) Do(Opts.Str("touch.tap2")); else if (_most == 3) Do(Opts.Str("touch.tap3"));
        }
        void Do(string act) { var w = _t.Win; if (w == null || act.Length == 0 || act == "none") return; w.BeginInvoke((Action)(() => { if (act == "undo") w.UndoLast(); else Actions.Run(w, act); })); }

        // ── 가장자리 끌기 ──
        bool Can => _dir < 0 ? _t.CanBack : _t.CanNext;
        void StartPull() { _m = Md.Pull; _v = 0; _vt = Environment.TickCount; _pic?.Dispose(); _pic = null; if (Can) { var l = _dir < 0 ? _t.AllPast() : _t.AllNext(); var h = l.Count == 0 ? null : _dir < 0 ? l[l.Count - 1] : l[0]; if (h != null) { _pic = Shots.Get(_t, h.Url); _name = h.Title?.Length > 0 ? h.Title : ConNet.Filter.Urls.Pretty(h.Url); } } _p.Behind = Under; }
        string _name = "";
        void Under(Graphics g)
        {
            var s = Skin.Cur; g.Clear(s.Window); if (!Can) return; float x = _p.At.x, w = _p.Width, k = Math.Min(1, Math.Abs(x) / w), off = (_dir < 0 ? -1 : 1) * w * .25f * (1 - k); if (_pic != null) { g.InterpolationMode = InterpolationMode.Low; g.DrawImage(_pic, off, 0, w, (float)_pic.Height * w / _pic.Width); }
            else { int a = (int)Math.Abs(x); var r = _dir < 0 ? new Rectangle(0, 0, a, _p.Height) : new Rectangle(_p.Width - a, 0, a, _p.Height); if (a > D(60)) TextRenderer.DrawText(g, _name, Fonts.Px(15 * _p.K), Rectangle.Inflate(r, -D(16), 0), s.Sub, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis); }
            using (var b = new SolidBrush(Color.FromArgb((int)(70 * (1 - k)), 0, 0, 0))) g.FillRectangle(b, 0, 0, w, _p.Height); int sh = D(14); var e = _dir < 0 ? new RectangleF(x - sh, 0, sh, _p.Height) : new RectangleF(w + x, 0, sh, _p.Height); if (e.Width > 0 && Math.Abs(x) > 1) using (var br = new LinearGradientBrush(RectangleF.Inflate(e, 1, 0), Color.FromArgb(_dir < 0 ? 0 : 60, 0, 0, 0), Color.FromArgb(_dir < 0 ? 60 : 0, 0, 0, 0), 0f)) g.FillRectangle(br, e);
        }
        void Pull(F f) { int n = Environment.TickCount; if (n - _vt >= 16) { _v = (f.P.X - _vp.X) / (float)(n - _vt); _vp = f.P; _vt = n; } float dx = (f.P.X - f.S.X) * -_dir; dx = Math.Max(0, dx); if (!Can) dx = D(70) * (1 - (float)Math.Exp(-dx / (double)D(160))); _p.Place(-_dir * dx, 0, 1); }
        void EndPull(F f, bool lost)
        {
            float x0 = _p.At.x, w = _p.Width; bool go = Can && !lost && (Math.Abs(x0) > w * .33f || _v * -_dir > .7f * _p.K && Math.Abs(x0) > D(30)); float x1 = go ? -_dir * w : 0; int dir = _dir;
            Run(go ? 170 : 220, k => _p.Place((float)(x0 + (x1 - x0) * k), 0, 1), () => { if (!go) { Rest(); return; } if (dir < 0) _t.Back(); else _t.Forward(); var tm = new Timer { Interval = 30 }; int t0 = Environment.TickCount; string u = _t.Url; tm.Tick += (s, e) => { if (Environment.TickCount - t0 < 900 && (_t.Url == u || _t.Loading)) return; tm.Dispose(); Rest(); }; tm.Start(); });
        }
        void Rest() { if (_p.IsDisposed) return; _p.Place(0, 0, 1); _p.Behind = null; _pic?.Dispose(); _pic = null; _p.Invalidate(); }

        // ── 오므려서 한눈에 보기 ──
        Point Mid() { var l = _f.Values.ToList(); return l.Count == 0 ? new Point(_p.Width / 2, _p.Height / 2) : new Point((int)l.Average(x => x.P.X), (int)l.Average(x => x.P.Y)); }
        void Pinch() { float z = (float)Math.Max(.2, Math.Min(1, Gap() / Math.Max(1, _d0))); var c = Mid(); _p.Place(c.X * (1 - z), c.Y * (1 - z), z); }
        void EndPinch(bool lost) { var a = _p.At; if (!lost && a.z < .78f && _t.Win != null) { var r = new RectangleF(a.x, a.y, _p.Width * a.z, _p.Height * a.z); _t.Win.OverviewFrom(new RectangleF(_p.Left + r.X, _p.Top + r.Y, r.Width, r.Height)); Rest(); } else Run(200, k => _p.Place((float)(a.x * (1 - k)), (float)(a.y * (1 - k)), (float)(a.z + (1 - a.z) * k)), Rest); }
        public string State => _m.ToString();
    }
}
