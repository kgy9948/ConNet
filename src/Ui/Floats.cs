// 작은 창: 탭의 영상을 다른 창 위에 띄움. 여러 개를 함께, 포커스를 빼앗지 않고, 자리와 크기를 모니터마다 기억함.
// 페이지를 다시 읽지 않고 탭의 칸(WebPane)을 통째로 옮겨 오므로 자막 · 유튜브 광고 차단 · 협찬 건너뛰기가 그대로 돎
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class FloatWin : Form
    {
        public static readonly List<FloatWin> All = new List<FloatWin>(); static FloatWin _heard;   // 소리를 내는 창
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f); [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n); [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int i); [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr h, int i, int v);
        public readonly Tab T; public bool Auto, Thru, Site, Gone; public Notice Note; double _aspect; readonly double _z0, _w0; readonly FloatBar _bar; readonly Timer _t = new Timer { Interval = 200 }; public Dictionary<string, object> St; bool _hold, _busy; int _still, _poll, _out; double _op; public string Say; int _sayN; Rectangle _before; bool _gamed;
        public static Func<(Point p, bool ctrl)> Fake; static (Point p, bool ctrl) Hand() => Fake != null ? Fake() : (Cursor.Position, GetAsyncKeyState(0x11) < 0);
        public float K => Dpi.Of(this); public int D(double v) => (int)Math.Round(v * K); public bool BarHold => _hold; public bool Heard => _heard == this || _heard == null; public bool Several => All.Count > 1; public bool BarOn => _bar.Visible; public FloatBar Bar => _bar; public double See => _op;
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x08000000 | 0x80 | 0x8; return c; } }   // 켜지지 않음 · 작업 표시줄에 없음 · 늘 위

        FloatWin(Tab t, Dictionary<string, object> s, bool auto)
        {
            T = t; Auto = auto; St = s; _aspect = Aspect(s); _z0 = t.C.ZoomFactor; _w0 = Math.Max(640, Math.Min(1600, t.Pane.ClientSize.Width / Math.Max(.1, _z0 * t.C.RasterizationScale))); _op = Opts.Num("pip.opacity") / 100;
            AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; BackColor = Color.Black; Text = t.ShownTitle; AccessibleName = I18n.T("영상 작은 창"); _bar = new FloatBar(this) { Owner = this }; _t.Tick += (o, e) => Tick();
            Note = new Notice { Kind = "float", Icon = Ic.Pip, Title = I18n.T("영상을 작은 창에서 보고 있습니다"), Text = I18n.T("되돌리면 보던 곳에서 이어집니다. 그동안 이 사이트를 더 보려면 새 탭으로 여세요."), Buttons = new (string, Action, bool)[] { (I18n.T("탭으로 되돌리기"), () => _ = Back(true), true), (I18n.T("새 탭으로 이 페이지 열기"), () => T.Win?.Open(T.Url, T, true), false) } };
        }
        static double Aspect(Dictionary<string, object> s) { double w = s.N("w"), h = s.N("h"); return w > 0 && h > 0 ? Math.Max(.4, Math.Min(3, w / h)) : 16 / 9.0; }

        // ── 열기 · 되돌리기 ──
        static readonly HashSet<Tab> _opening = new HashSet<Tab>();
        /// <returns>ok · none(영상 없음) · no(사이트가 막음) · back(이미 떠 있어 되돌림)</returns>
        public static async Task<string> Open(Tab t, bool auto = false)
        {
            if (t == null || t.Closed || t.Inside) return "none"; if (t.Float != null) { await t.Float.Back(true); return "back"; } if (t.C == null || !_opening.Add(t)) return "none"; try
            {
                if (t.Win?.PeekV.T == t) t.Win.PeekV.Keep(false); var s = await t.PipOpen(); if (s == null || t.C == null || t.Closed) return "none"; if (s.B("no")) return "no";
                var f = new FloatWin(t, s, auto); f.Bounds = f.First(); All.Add(f); t.Float = f; var h = f.Handle; int round = 2; try { DwmSetWindowAttribute(h, 33, ref round, 4); } catch { } f.Show(); f.ApplySee(); t.Win.Adopt(t); f.Lay(); t.SetShown(true); t.Win.FloatChanged(t);
                if (All.Count > 1) Hear(f); f._t.Start(); f.Watch(); if (GameMode.Active) f.Game(true); else if (!auto) { f.Wake(); f._out = -11; } return "ok";
            }
            finally { _opening.Remove(t); }
        }
        public async Task Back(bool show)
        {
            if (Gone) return; Gone = true; _t.Stop(); _bar.Hide(); FloatMenu.Shut(); All.Remove(this); if (_heard == this) Hear(All.LastOrDefault()); if (All.Count < 2 && _heard != null) Hear(null); var t = T; t.Float = null;
            if (!t.Closed && t.Win != null) { Mute(t, t.Muted); if (show) { t.Win.Front(); t.Win.Select(t); } t.SizeTo(t.Win.StageRect.Size, _z0); t.Win.Adopt(t); t.Win.FloatChanged(t); try { await t.PipClose(); } catch { } if (!t.Win.IsShown(t)) t.SetShown(false); }
            Hide(); foreach (Control c in Controls.OfType<WebPane>().ToList()) Controls.Remove(c); _bar.Dispose(); Dispose();
        }
        /// <summary>닫기 단추: 멈추고 탭으로 되돌려 둠 (탭은 닫지 않음)</summary>
        public async Task Shut() { try { await T.PipDo("pause"); } catch { } await Back(false); }
        /// <summary>탭이 닫히거나 엔진이 없어짐: 페이지에 말을 걸지 않고 창만 치움</summary>
        public void Lost() { if (Gone) return; Gone = true; _t.Stop(); _bar.Hide(); FloatMenu.Shut(); All.Remove(this); if (_heard == this) Hear(All.LastOrDefault()); if (All.Count < 2 && _heard != null) Hear(null); T.Float = null; Hide(); foreach (Control c in Controls.OfType<WebPane>().ToList()) Controls.Remove(c); if (!T.Closed) T.Win?.FloatChanged(T); App.Post(() => { _bar.Dispose(); Dispose(); }); }
        static void Mute(Tab t, bool m) { try { if (t.C != null) t.C.CoreWebView2.IsMuted = m; } catch { } }
        /// <summary>이 창의 소리만 들리게 (null = 모두)</summary>
        public static void Hear(FloatWin f) { _heard = f != null && All.Contains(f) ? f : null; foreach (var x in All) { Mute(x.T, x.T.Muted || !x.Heard); x._bar.Draw(); } }
        public void Remute() => Mute(T, T.Muted || !Heard);

        // ── 자리와 크기: 모니터마다 가까운 구석에서의 거리와 너비로 기억 ──
        static string Key(Screen s) => s.DeviceName.Replace("\\", "").Replace(".", "") + " " + s.Bounds.Width + "x" + s.Bounds.Height; static Dictionary<string, object> Places() { try { return MiniJson.Obj(MiniJson.Parse(Opts.Str("pip.place"))) ?? new Dictionary<string, object>(); } catch { return new Dictionary<string, object>(); } }
        int MinW => D(_aspect < 1 ? 140 : 200); int MaxW(Rectangle a) => Math.Max(MinW, Math.Min(a.Width, (int)(a.Height * _aspect))); Size Of(int w, Rectangle a) { w = Math.Max(MinW, Math.Min(MaxW(a), w)); return new Size(w, Math.Max(1, (int)Math.Round(w / _aspect))); }
        Rectangle First()
        {
            var p = Places(); var sc = Screen.AllScreens.FirstOrDefault(x => Key(x) == p.S("last")) ?? Screen.FromControl(T.Win); var a = sc.WorkingArea; var o = p.O(Key(sc)); double k = Dpi.Of(T.Win); double area = o.N("s", 0); if (area <= 0) area = Math.Sqrt(400 * 225); int c = (int)o.N("c", 3), m = (int)(12 * k), dx = o.ContainsKey("x") ? (int)(o.N("x") * k) : m, dy = o.ContainsKey("y") ? (int)(o.N("y") * k) : m;
            // 세로 영상도 같은 넓이로: 너비가 아니라 크기(넓이의 제곱근)를 기억함
            var z = Of((int)(area * Math.Sqrt(_aspect) * k), a); var r = new Rectangle(c % 2 == 0 ? a.X + dx : a.Right - dx - z.Width, c < 2 ? a.Y + dy : a.Bottom - dy - z.Height, z.Width, z.Height); return Free(Clamp(r, a), a, c, m);
        }
        /// <summary>다른 작은 창과 겹치지 않는 옆자리</summary>
        Rectangle Free(Rectangle r, Rectangle a, int c, int m)
        {
            var o = All.Where(x => x != this).Select(x => x.Bounds).ToList(); if (!o.Any(x => x.IntersectsWith(r))) return r; var cand = new List<Rectangle> { r }; foreach (var b in o) foreach (var q in new[] { new Rectangle(r.X, b.Y - m - r.Height, r.Width, r.Height), new Rectangle(b.X - m - r.Width, r.Y, r.Width, r.Height), new Rectangle(r.X, b.Bottom + m, r.Width, r.Height), new Rectangle(b.Right + m, r.Y, r.Width, r.Height), new Rectangle(b.X - m - r.Width, b.Bottom - r.Height, r.Width, r.Height), new Rectangle(b.Right + m, b.Y, r.Width, r.Height) }) cand.Add(q);
            var ok = cand.Where(q => a.Contains(q) && !o.Any(x => x.IntersectsWith(q))).OrderBy(q => Math.Abs(q.X - r.X) + Math.Abs(q.Y - r.Y)).ToList(); if (ok.Count > 0) return ok[0]; int n = o.Count; return Clamp(new Rectangle(r.X + (c % 2 == 0 ? 1 : -1) * n * D(26), r.Y + (c < 2 ? 1 : -1) * n * D(26), r.Width, r.Height), a);
        }
        static Rectangle Clamp(Rectangle r, Rectangle a) { r.X = Math.Max(a.X, Math.Min(a.Right - r.Width, r.X)); r.Y = Math.Max(a.Y, Math.Min(a.Bottom - r.Height, r.Y)); return r; }
        void Remember() { if (_gamed) return; var sc = Screen.FromRectangle(Bounds); var a = sc.WorkingArea; var b = Bounds; int c = (b.X + b.Width / 2 > a.X + a.Width / 2 ? 1 : 0) + (b.Y + b.Height / 2 > a.Y + a.Height / 2 ? 2 : 0); double k = K; var p = Places(); p["last"] = Key(sc); p[Key(sc)] = MiniJson.O("c", (double)c, "x", Math.Round((c % 2 == 0 ? b.X - a.X : a.Right - b.Right) / k), "y", Math.Round((c < 2 ? b.Y - a.Y : a.Bottom - b.Bottom) / k), "s", Math.Round(Math.Sqrt((double)b.Width * b.Height) / k)); while (p.Count > 9) p.Remove(p.Keys.First(x => x != "last" && x != Key(sc))); Opts.Set("pip.place", MiniJson.Write(p)); }
        Rectangle Snap(Rectangle r)
        {
            var a = Screen.FromRectangle(r).WorkingArea; int m = D(12), n = D(14); var xs = new List<int> { a.X + m, a.Right - m - r.Width, a.X + (a.Width - r.Width) / 2 }; var ys = new List<int> { a.Y + m, a.Bottom - m - r.Height, a.Y + (a.Height - r.Height) / 2 };
            foreach (var o in All.Where(x => x != this)) { var b = o.Bounds; if (r.Bottom > b.Y - m && r.Y < b.Bottom + m) { xs.Add(b.X - m - r.Width); xs.Add(b.Right + m); } if (r.Right > b.X - m && r.X < b.Right + m) { ys.Add(b.Y - m - r.Height); ys.Add(b.Bottom + m); } xs.Add(b.X); ys.Add(b.Y); ys.Add(b.Bottom - r.Height); }
            int bx = xs.OrderBy(x => Math.Abs(x - r.X)).First(), by = ys.OrderBy(y => Math.Abs(y - r.Y)).First(); if (Math.Abs(bx - r.X) <= n) r.X = bx; if (Math.Abs(by - r.Y) <= n) r.Y = by; return r;
        }
        /// <summary>모두 같은 넓이로 한 줄에 (자리가 모자라면 다음 줄)</summary>
        public static void Arrange()
        {
            var l = All.ToList(); if (l.Count == 0) return; var f0 = l[0]; var a = Screen.FromRectangle(f0.Bounds).WorkingArea; int m = f0.D(12); var b0 = f0.Bounds; bool right = b0.X + b0.Width / 2 > a.X + a.Width / 2, low = b0.Y + b0.Height / 2 > a.Y + a.Height / 2; int h = Math.Max(Math.Min(l.Min(f => f.Height), (a.Height - m * 3) / 2), l.Max(f => (int)Math.Ceiling(f.MinW / f._aspect))); int x = right ? a.Right - m : a.X + m, y = low ? a.Bottom - m - h : a.Y + m;
            foreach (var f in l) { var z = f.Of((int)(h * f._aspect), a); if (right ? x - z.Width < a.X : x + z.Width > a.Right) { x = right ? a.Right - m : a.X + m; y += low ? -(h + m) : h + m; } f.Put(Clamp(new Rectangle(right ? x - z.Width : x, y, z.Width, z.Height), a)); x += right ? -(z.Width + m) : z.Width + m; }
        }
        void Put(Rectangle r) { if (r == Bounds) return; SetWindowPos(Handle, (IntPtr)(-1), r.X, r.Y, r.Width, r.Height, 0x10); if (_bar.Visible) _bar.Draw(); }
        public void Lay() { if (T.Pane == null || T.Pane.Parent != this) return; if (T.C != null) try { T.SizeTo(ClientSize, Math.Max(.25, Math.Min(4, ClientSize.Width / (T.C.RasterizationScale * _w0)))); } catch { } if (T.Pane.Bounds != ClientRectangle) T.Pane.Bounds = ClientRectangle; T.Pane.Visible = true; }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (T?.Float == this) Lay(); }
        void Fit(double asp) { if (Math.Abs(asp - _aspect) < .01) return; var b = Bounds; double s = Math.Sqrt((double)b.Width * b.Height); _aspect = asp; var a = Screen.FromRectangle(b).WorkingArea; var z = Of((int)(s * Math.Sqrt(asp)), a); bool r = b.X + b.Width / 2 > a.X + a.Width / 2, l = b.Y + b.Height / 2 > a.Y + a.Height / 2; Put(Clamp(new Rectangle(r ? b.Right - z.Width : b.X, l ? b.Bottom - z.Height : b.Y, z.Width, z.Height), a)); }

        // ── 영상 지켜보기 ──
        TaskCompletionSource<bool> _nav; /// <summary>탭이 다른 문서로 넘어감 (떠난 문서는 잠들어 대답하지 않을 수 있음)</summary>
        public void Nav() => _nav?.TrySetResult(true);
        async void Watch()
        {
            while (!Gone)
            {
                Dictionary<string, object> s = null; _nav = new TaskCompletionSource<bool>(); try { var w = T.PipWait(); if (await Task.WhenAny(w, _nav.Task) == w) s = await w; } catch { } if (Gone) return; if (T.C == null || T.Closed) { Lost(); return; }
                if (App.Quiet) Kit.Log("작은 창 지켜보기 " + (s == null ? "문서 바뀜" : "gone " + s.N("gone"))); if (s == null || s.N("gone") >= 10) { bool ok = false; for (int i = 0; i < 30 && !Gone; i++) { await Task.Delay(500); if (App.Quiet) Kit.Log("작은 창 다시 찾기 " + i + " " + T.Loading + " " + (T.Notice != null)); if (Gone) return; if (T.C == null || T.Notice != null) break; if (T.Loading && i < 24) continue; try { var r = await T.PipOpen(); if (r != null && !r.B("no")) { s = r; ok = true; break; } } catch { } if (i > 12 && !T.Loading) break; } if (Gone) return; if (!ok) { if (T.C == null) Lost(); else await Back(false); return; } Text = T.ShownTitle; Lay(); }
                St = s; Fit(Aspect(s)); if (_bar.Visible) _bar.Draw();
            }
        }
        async void Tick()
        {
            if (Gone) return; var (p, ctrl) = Hand(); bool inside = Bounds.Contains(p) || FloatMenu.Over(this, p); if (Thru) { if (_hold ? !inside : inside && ctrl) { _hold = !_hold; Click2(!_hold); if (_hold) Wake(); else Rest(); } if (!_hold) { if (Say != null && --_sayN <= 0) { Say = null; Rest(); } return; } }
            if (Site && inside && !_bar.Visible) Wake(); if (!_bar.Visible) return; if (Say != null && --_sayN <= 0) { Say = null; _bar.Draw(); } if (_g != 0) { _still = 0; inside = true; } _out = inside ? 0 : _out + 1; if (_out > 1 || ++_still > 14 && !FloatMenu.On(this) && !Site) { if (!inside && FloatMenu.On(this)) FloatMenu.Shut(); if (Say == null) { Rest(); return; } }
            if (++_poll % 2 != 0 || _busy) return; _busy = true; try { var s = await T.PipState(); if (s != null && !Gone) { St = s; if (_bar.Visible) _bar.Draw(); } } finally { _busy = false; }
        }
        /// <summary>조작 단추를 보임. 움직이지 않으면 3초 뒤 사라짐</summary>
        public void Wake() { _still = 0; if (Gone || _bar.Visible) return; _poll = 1; _bar.Draw(true); ApplySee(); } void Rest() { _bar.Hide(); FloatMenu.Shut(); ApplySee(); }
        public void Tell(string s, double sec = 1.2) { Say = s; _sayN = (int)(sec * 5); if (!_bar.Visible) { _bar.Draw(true); } else _bar.Draw(); }

        // ── 투명도 · 클릭 지나가기 ──
        void ApplySee() { double v = _bar.Visible && !Thru ? 1 : _op; if (v >= 1 && AllowTransparency) v = .9999; if (Math.Abs(Opacity - v) > .004) Opacity = v; if (Thru && !_hold) Click2(true); }   // 마우스를 올리면 또렷하게
        public void SetSee(double v) { _op = Math.Max(.2, Math.Min(1, v)); Opts.Set("pip.opacity", Math.Round(_op * 100)); foreach (var f in All) { f._op = _op; f.ApplySee(); } }
        void Click2(bool on) { int x = GetWindowLongW(Handle, -20), y = on ? x | 0x80020 : x & ~0x20; if (x == y) return; if (on && (x & 0x80000) == 0) Opacity = Math.Min(_op, .996); SetWindowLongW(Handle, -20, GetWindowLongW(Handle, -20) & ~0x20 | (on ? 0x20 : 0)); }
        public void SetThru(bool on, bool tell = true) { if (Thru == on) return; Thru = on; _hold = false; FloatMenu.Shut(); if (on) { Site = false; _ = T.PipDo("site", false); } Click2(on); if (on) { _bar.Hide(); if (tell) Tell(I18n.T("클릭이 뒤로 지나갑니다. Ctrl 을 누른 채 마우스를 올리면 다시 잡힙니다"), 4); } ApplySee(); T.Win?.FloatChanged(T); }
        public async void SetSite(bool on) { Site = on; await T.PipDo("site", on); _bar.Draw(); if (on) Tell(I18n.T("사이트의 단추를 누를 수 있습니다. 위쪽 띠의 단추로 끝냅니다"), 3); }
        /// <summary>게임을 시작하면 작게, 클릭은 게임으로. 끝나면 되돌림</summary>
        public void Game(bool on) { if (on == _gamed || !Opts.On("pip.game")) return; if (on) { _gamed = true; _before = Bounds; var a = Screen.FromRectangle(Bounds).WorkingArea; double s = Math.Sqrt((double)Width * Height), want = 285 * K; if (s > want) { var z = Of((int)(want * Math.Sqrt(_aspect)), a); bool r = Left + Width / 2 > a.X + a.Width / 2, l = Top + Height / 2 > a.Y + a.Height / 2; Put(new Rectangle(r ? Right - z.Width : Left, l ? Bottom - z.Height : Top, z.Width, z.Height)); } SetThru(true, false); } else { SetThru(false); Put(_before); _gamed = false; } }

        // ── 마우스: 끌어 옮기기 · 가장자리로 크기 · 누르면 멈춤/재생 · 두 번 누르면 탭으로 · 바퀴로 소리 ──
        int _g; Point _p0; Rectangle _b0; string _down; bool _moved; DateTime _last = DateTime.MinValue; public string Hot; public double Drag = -1;
        int Edge(Point p) { int m = D(7), x = p.X < m ? 1 : p.X >= Width - m ? 2 : 0, y = p.Y < m ? 4 : p.Y >= Height - m ? 8 : 0; if (x != 0 && y == 0) { if (p.Y < D(18)) y = 4; else if (p.Y >= Height - D(18)) y = 8; } else if (y != 0 && x == 0) { if (p.X < D(18)) x = 1; else if (p.X >= Width - D(18)) x = 2; } return x | y; }
        static Cursor Cur(int e) => e == 5 || e == 10 ? Cursors.SizeNWSE : e == 6 || e == 9 ? Cursors.SizeNESW : (e & 3) != 0 ? Cursors.SizeWE : e != 0 ? Cursors.SizeNS : Cursors.Default;
        public void Mouse(string k, Point s, int d, Control on)
        {
            if (Gone) return; var p = new Point(s.X - Left, s.Y - Top); switch (k)
            {
                case "move":
                    if (_g == 0) { Wake(); _still = 0; int e = Site ? 0 : Edge(p); string h = _bar.At(p); on.Cursor = e != 0 && (h == null || h == "seek") ? Cur(e) : h != null ? Cursors.Hand : Cursors.Default; bool tip = h == "seek" || Hot == "seek"; if (h != Hot || tip) { Hot = h; _bar.Tip = h == "seek" ? _bar.Frac(p) : -1; _bar.Draw(); } return; }
                    if (_g == 1) { if (!_moved && Math.Abs(s.X - _p0.X) + Math.Abs(s.Y - _p0.Y) < D(5)) return; _moved = true; Put(Snap(new Rectangle(_b0.X + s.X - _p0.X, _b0.Y + s.Y - _p0.Y, _b0.Width, _b0.Height))); return; }
                    if (_g == 2) { Size2(s); return; } if (_g == 3) { Drag = _bar.Frac(p); _bar.Draw(); return; } if (_g == 4) { _ = Do("vol", _bar.VolAt(p)); return; } return;
                case "down": { FloatMenu.Shut(); _p0 = s; _b0 = Bounds; _moved = false; _down = _bar.Visible ? _bar.At(p) : null; int e = Site ? 0 : Edge(p); if (_down == "seek" && p.Y < Height - D(5) || _down == "seek" && e == 8) { _g = 3; Drag = _bar.Frac(p); _bar.Draw(); } else if (e != 0 && (_down == null || _down == "seek")) { _g = 2; _edge = e; } else if (_down == "vol") { _g = 4; _ = Do("vol", _bar.VolAt(p)); } else _g = _down == null || _down == "title" ? 1 : 5; on.Capture = true; return; }
                case "up":
                {
                    int g = _g; _g = 0; on.Capture = false; if (g == 3) { double f = Drag; Drag = -1; if (f >= 0) _ = Do("seek", St.N("a") + f * (St.N("b") - St.N("a"))); return; } if (g == 2 || g == 1 && _moved) { Remember(); return; }
                    if (g == 5) { if (_down != null && _bar.At(p) == _down) Press(_down); return; } if (g != 1) return; if ((DateTime.UtcNow - _last).TotalMilliseconds < SystemInformation.DoubleClickTime) { _last = DateTime.MinValue; _ = Back(true); return; } _last = DateTime.UtcNow; if (!Site) _ = Do("play"); return;
                }
                case "right": Wake(); FloatMenu.Open(this, s); return;
                case "wheel": { Wake(); _still = 0; if (_bar.At(p) == "seek") { _ = Do("by", d > 0 ? 5.0 : -5.0); return; } double v = St.B("m") ? 0 : St.N("v"), n = Math.Max(0, Math.Min(1, Math.Round(v + (d > 0 ? .05 : -.05), 2))); St["v"] = n; St["m"] = false; if (!Heard) Hear(this); Tell(I18n.F("소리 {0}%", Math.Round(n * 100))); _ = Do("vol", n); return; }
            }
        }
        int _edge; void Size2(Point s) { int dx = s.X - _p0.X, dy = s.Y - _p0.Y; var b = _b0; double w = b.Width; if ((_edge & 2) != 0) w = b.Width + dx; else if ((_edge & 1) != 0) w = b.Width - dx; if ((_edge & 3) == 0) w = (b.Height + ((_edge & 8) != 0 ? dy : -dy)) * _aspect; else if ((_edge & 12) != 0) w = Math.Max(w, (b.Height + ((_edge & 8) != 0 ? dy : -dy)) * _aspect); var a = Screen.FromRectangle(b).WorkingArea; var z = Of((int)w, a); Put(new Rectangle((_edge & 1) != 0 ? b.Right - z.Width : b.X, (_edge & 4) != 0 ? b.Bottom - z.Height : b.Y, z.Width, z.Height)); }
        public async Task Do(string k, object v = null) { var s = await T.PipDo(k, v); if (s != null && !Gone) { St = s; if (_bar.Visible) _bar.Draw(); } }
        public void Press(string id)
        {
            switch (id)
            {
                case "play": _ = Do("play"); break; case "b10": _ = Do("by", -10.0); break; case "f10": _ = Do("by", 10.0); break; case "next": _ = Do("next"); break; case "tab": _ = Back(true); break; case "x": _ = Shut(); break; case "cc": _ = Do("cc"); break; case "live": _ = Do("seek", 1e15); break; case "thru": SetThru(!Thru); break; case "sitex": SetSite(false); break;
                case "snd": if (Several && !Heard) { Hear(this); if (St.B("m")) _ = Do("mute"); } else _ = Do("mute"); break; case "rate": FloatMenu.Rates(this, PointToScreen(_bar.Spot("rate"))); break; case "more": FloatMenu.Open(this, PointToScreen(_bar.Spot("more"))); break;
            }
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); Mouse("move", PointToScreen(e.Location), 0, this); } protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) Mouse("down", PointToScreen(e.Location), 0, this); } protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); Mouse(e.Button == MouseButtons.Right ? "right" : "up", PointToScreen(e.Location), 0, this); } protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); Mouse("wheel", PointToScreen(e.Location), e.Delta, this); }
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; }   // 눌러도 켜지지 않음
            if (m.Msg == 0x2E0) { m.Result = IntPtr.Zero; BeginInvoke((Action)Lay); return; }   // 배율이 다른 모니터로 옮김: 보이는 크기는 그대로
            base.WndProc(ref m); if (m.Msg == 0x7E && !Gone) BeginInvoke((Action)(() => { if (!Gone) Put(Clamp(Bounds, Screen.FromRectangle(Bounds).WorkingArea)); })); if (m.Msg == 0x0047 && _bar != null && _bar.Visible) _bar.Follow();
        }
        protected override void Dispose(bool d) { if (d) _t.Dispose(); base.Dispose(d); }

        // ── 단축키 · 명령 · 저절로 ──
        public static FloatWin Main => _heard ?? All.LastOrDefault(); public static void Run(string k, object v = null) { var f = Main; if (f == null) { App.Active?.Toast(I18n.T("떠 있는 작은 창이 없습니다")); return; } _ = f.Do(k, v); }
        public static bool Wants(Tab t) { if (t == null || t.C == null || t.Floating || !t.Audible || t.Inside) return false; string s = t.Profile.Sites.Get(t.Site, "pip"); return s == "on" || s == null && Opts.On("pip.auto"); }
        public static async void AutoOpen(Tab t) { string r = await Open(t, true); if (t.Win == null || t.Closed) return; bool seen = t.Win.Shown().Contains(t) && t.Win.WindowState != FormWindowState.Minimized; if (r == "ok") { if (seen && t.Float != null) await t.Float.Back(false); } else if (!seen) t.SetShown(false); }
    }

    /// <summary>작은 창 위의 조작 단추 (반투명, 포커스를 받지 않음)</summary>
    public sealed class FloatBar : Layer
    {
        readonly FloatWin _f; readonly List<(Rectangle r, string id)> _z = new List<(Rectangle, string)>(); Rectangle _seek, _vol; public double Tip = -1; int D(double v) => _f.D(v);
        public FloatBar(FloatWin f) { _f = f; TopMost = true; }
        public string At(Point p) { for (int i = _z.Count - 1; i >= 0; i--) if (_z[i].r.Contains(p)) return _z[i].id; return null; } public Point Spot(string id) { var r = _z.FirstOrDefault(x => x.id == id).r; return new Point(r.X + r.Width / 2, r.Y + r.Height / 2); } public IEnumerable<string> Ids => _z.Select(x => x.id);
        public double Frac(Point p) => _seek.Width < 1 ? 0 : Math.Max(0, Math.Min(1, (p.X - _seek.X) / (double)_seek.Width)); public double VolAt(Point p) => _vol.Width < 1 ? 0 : Math.Round(Math.Max(0, Math.Min(1, (p.X - _vol.X) / (double)_vol.Width)), 2);
        public static string Time(double s) { if (double.IsNaN(s) || s < 0 || s > 1e7) return "--:--"; int t = (int)s; return t >= 3600 ? t / 3600 + ":" + (t / 60 % 60).ToString("00") + ":" + (t % 60).ToString("00") : t / 60 + ":" + (t % 60).ToString("00"); }
        public void Follow() { if (Location != _f.Location) Location = _f.Location; }
        public void Draw(bool show = false)
        {
            if (_f.Gone || !show && !Visible || _f.Width < 2) return; int W = _f.Width, H = _f.Height; float K = _f.K; var st = _f.St ?? new Dictionary<string, object>(); var ac = Skin.Cur.Accent; _z.Clear();
            using (var b = new Bitmap(W, H, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b)) using (var icf = new Font(Fonts.IconName, 15 * K, GraphicsUnit.Pixel)) using (var icb = new Font(Fonts.IconName, 26 * K, GraphicsUnit.Pixel)) using (var tf = new Font("Malgun Gothic", 12.5f * K, FontStyle.Regular, GraphicsUnit.Pixel)) using (var tb = new Font("Malgun Gothic", 12.5f * K, FontStyle.Bold, GraphicsUnit.Pixel)) using (var mid = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) using (var lf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                G.Hq(g); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; bool bare = _f.Thru && !_f.BarHold, site = _f.Site; int top = D(38), bot = D(58);
                void Btn(string id, string ic, Rectangle r, Font f, bool on = false) { bool hot = _f.Hot == id; if (hot) G.Fill(g, Color.FromArgb(70, 255, 255, 255), r, 6 * K); using (var br = new SolidBrush(on ? Skin.Mix(ac, Color.White, .6) : Color.White)) g.DrawString(ic, f, br, new RectangleF(r.X, r.Y + K, r.Width, r.Height), mid); _z.Add((r, id)); }
                void Txt(string s, Font f, RectangleF r, Color c, StringFormat a) { using (var sh = new SolidBrush(Color.FromArgb(150, 0, 0, 0))) g.DrawString(s, f, sh, new RectangleF(r.X, r.Y + K, r.Width, r.Height), a); using (var br = new SolidBrush(c)) g.DrawString(s, f, br, r, a); }
                if (!bare)
                {
                    if (!site) g.Clear(Color.FromArgb(96, 0, 0, 0)); using (var gr = new LinearGradientBrush(new Rectangle(0, -1, W, top + D(12)), Color.FromArgb(site ? 230 : 190, 0, 0, 0), Color.FromArgb(site ? 200 : 0, 0, 0, 0), 90f)) g.FillRectangle(gr, 0, 0, W, site ? top : top + D(10));
                    int s = D(30), y = D(4), x = W - D(5) - s; Btn("x", Ic.Stop, new Rectangle(x, y, s, s), icf); x -= s + D(1); Btn("more", Ic.More, new Rectangle(x, y, s, s), icf); if (!site && W >= D(250)) { x -= s + D(1); Btn("thru", "\uE8B0", new Rectangle(x, y, s, s), icf, _f.Thru); }
                    int l = D(5); if (site) { string dn = I18n.T("단추 그만 쓰기"); int w = (int)g.MeasureString(dn, tb).Width + D(14); var r = new Rectangle(l, y + D(2), w, s - D(4)); G.Fill(g, ac, r, 6 * K); Txt(dn, tb, r, Color.White, mid); _z.Add((r, "sitex")); l += w + D(6); } else { Btn("tab", "\uE8A7", new Rectangle(l, y, s, s), icf); l += s + D(6); }
                    if (x - l > D(40)) { var r = new Rectangle(l, y, x - l - D(4), s); Txt(_f.T.ShownTitle, tf, r, Color.White, lf); _z.Add((r, "title")); }
                    if (!site)
                    {
                        // 가운데: 10초 뒤로 · 재생 · 10초 앞으로 · 다음
                        using (var gr = new LinearGradientBrush(new Rectangle(0, H - bot - D(12) - 1, W, bot + D(14)), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(205, 0, 0, 0), 90f)) g.FillRectangle(gr, 0, H - bot - D(10), W, bot + D(12));
                        bool lk = st.B("lock"), live = st.B("live"); double a = st.N("a"), e = st.N("b"), span = e - a; bool can = !lk && span > 1; int cy = Math.Min(H / 2, H - bot - D(20)), q = D(48), cx = W / 2; if (H > D(130)) { Btn("play", st.B("e") ? Ic.Sync : st.B("p") ? Ic.Pause : Ic.Play, new Rectangle(cx - q / 2, cy - q / 2, q, q), icb); if (can) { Ten(g, "b10", new Rectangle(cx - q / 2 - D(52), cy - D(20), D(40), D(40)), tb, mid, K, false); Ten(g, "f10", new Rectangle(cx + q / 2 + D(12), cy - D(20), D(40), D(40)), tb, mid, K, true); } if (st.B("nx") && W >= D(280)) Btn("next", "\uE893", new Rectangle(cx + q / 2 + D(58), cy - D(18), D(36), D(36)), icf); }
                        // 아래: 시간 · 소리 · 속도 · 자막
                        int by = H - D(34), bs = D(28); int rx = W - D(6); void R(string id, int w) { rx -= w; } if (st.N("cc") > 0) { rx -= bs; Btn("cc", "\uE7F0", new Rectangle(rx, by, bs, bs), icf, st.N("cc") > 1); rx -= D(2); }
                        if (!live) { string sp = (Math.Round(st.N("r", 1), 2)).ToString(System.Globalization.CultureInfo.InvariantCulture) + "x"; int w = Math.Max(D(34), (int)g.MeasureString(sp, tb).Width + D(4)); rx -= w; var r = new Rectangle(rx, by, w, bs); if (_f.Hot == "rate") G.Fill(g, Color.FromArgb(70, 255, 255, 255), r, 6 * K); Txt(sp, tb, r, Math.Abs(st.N("r", 1) - 1) > .01 ? Skin.Mix(ac, Color.White, .6) : Color.White, mid); _z.Add((r, "rate")); rx -= D(2); }
                        bool mute = st.B("m") || st.N("v") <= 0 || _f.T.Muted || !_f.Heard; int lx = D(6); Btn("snd", mute ? Ic.Mute : Ic.Sound, new Rectangle(lx, by, bs, bs), icf); lx += bs + D(4); if (W >= D(330)) { _vol = new Rectangle(lx, by, D(54), bs); float vy = by + bs / 2f, vw = (float)(_vol.Width * (mute ? 0 : st.N("v"))); G.Fill(g, Color.FromArgb(110, 255, 255, 255), new RectangleF(lx, vy - 1.5f * K, _vol.Width, 3 * K), 1.5f * K); G.Fill(g, Color.White, new RectangleF(lx, vy - 1.5f * K, Math.Max(0.1f, vw), 3 * K), 1.5f * K); using (var br = new SolidBrush(Color.White)) g.FillEllipse(br, lx + vw - 5 * K, vy - 5 * K, 10 * K, 10 * K); _z.Add((new Rectangle(_vol.X - D(4), _vol.Y, _vol.Width + D(8), _vol.Height), "vol")); lx += _vol.Width + D(12); } else _vol = Rectangle.Empty;
                        double now = _f.Drag >= 0 ? a + _f.Drag * span : st.N("t"); if (live) { bool at = e - st.N("t") < 12 || span <= 1; var r = new Rectangle(lx, by, D(74), bs); G.Fill(g, at ? Color.FromArgb(230, 60, 60) : Color.FromArgb(150, 150, 150), new RectangleF(lx + D(2), by + bs / 2f - 3 * K, 6 * K, 6 * K), 3 * K); Txt(I18n.T("실시간"), tb, new RectangleF(lx + D(12), by, D(64), bs), Color.White, lf); if (!at) _z.Add((r, "live")); } else if (rx - lx > D(38)) { string tm = Time(now) + (rx - lx > D(92) ? " / " + Time(e) : ""); Txt(tm, tf, new RectangleF(lx, by, rx - lx, bs), Color.White, lf); }
                        if (can) { int sx = D(10), sw = W - D(20); _seek = new Rectangle(sx, H - D(50), sw, D(16)); bool h = _f.Hot == "seek" || _f.Drag >= 0; float sy = _seek.Y + _seek.Height / 2f, th = (h ? 5 : 3) * K; void Ln(double f0, double f1, Color c) { f0 = Math.Max(0, Math.Min(1, f0)); f1 = Math.Max(f0, Math.Min(1, f1)); if (f1 - f0 > 0.0005) G.Fill(g, c, new RectangleF((float)(sx + sw * f0), sy - th / 2, (float)(sw * (f1 - f0)), th), th / 2); } Ln(0, 1, Color.FromArgb(90, 255, 255, 255)); Ln(0, (st.N("q") - a) / span, Color.FromArgb(120, 255, 255, 255)); double fr = (now - a) / span; Ln(0, fr, Skin.Mix(ac, Color.White, .18)); if (h) using (var br = new SolidBrush(Color.White)) g.FillEllipse(br, (float)(sx + sw * Math.Max(0, Math.Min(1, fr))) - 6 * K, sy - 6 * K, 12 * K, 12 * K); _z.Add((new Rectangle(sx - D(4), _seek.Y, sw + D(8), _seek.Height), "seek"));
                            double tp = _f.Drag >= 0 ? _f.Drag : Tip; if (h && tp >= 0) { string s2 = live ? "-" + Time((1 - tp) * span) : Time(a + tp * span); int w = (int)g.MeasureString(s2, tb).Width + D(12); float px = Math.Max(D(4), Math.Min(W - w - D(4), (float)(sx + sw * tp) - w / 2f)); var r = new RectangleF(px, _seek.Y - D(24), w, D(22)); G.Fill(g, Color.FromArgb(225, 20, 22, 24), r, 5 * K); Txt(s2, tb, r, Color.White, mid); } } else _seek = Rectangle.Empty;
                    }
                    if (_f.Several && _f.Heard && !st.B("m")) G.Box(g, Skin.Mix(ac, Color.White, .2), new RectangleF(0, 0, W, H), 8 * K, 2 * K);
                }
                if (_f.Say != null) { var m = g.MeasureString(_f.Say, tb, W - D(40)); var r = new RectangleF((W - m.Width) / 2 - D(12), bare ? (H - m.Height) / 2 - D(8) : top + D(6), m.Width + D(24), m.Height + D(14)); G.Fill(g, Color.FromArgb(228, 20, 22, 24), r, 8 * K); using (var br = new SolidBrush(Color.White)) using (var c = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) g.DrawString(_f.Say, tb, br, r, c); }
                Put(b, _f.Location); Pass(bare);
            }
        }
        void Ten(Graphics g, string id, Rectangle r, Font f, StringFormat mid, float K, bool fwd)
        {
            if (_f.Hot == id) G.Fill(g, Color.FromArgb(70, 255, 255, 255), r, 6 * K); float cx = r.X + r.Width / 2f, cy = r.Y + r.Height / 2f + K, q = 13 * K; float d = fwd ? 1 : -1, ax = cx + d * 2 * K, ay = cy - q; using (var p = new Pen(Color.White, 2 * K) { EndCap = LineCap.Round }) g.DrawArc(p, cx - q, cy - q, q * 2, q * 2, -90, fwd ? -275 : 275); using (var br = new SolidBrush(Color.White)) { g.FillPolygon(br, new[] { new PointF(ax + d * 5 * K, ay), new PointF(ax - d * 2 * K, ay - 5 * K), new PointF(ax - d * 2 * K, ay + 5 * K) }); using (var sf = new Font("Segoe UI", 10.5f * K, FontStyle.Bold, GraphicsUnit.Pixel)) g.DrawString("10", sf, br, new RectangleF(r.X, r.Y + 1.5f * K, r.Width, r.Height), mid); } _z.Add((r, id));
        }
        [DllImport("user32.dll")] static extern int GetWindowLongW(IntPtr h, int i); [DllImport("user32.dll")] static extern int SetWindowLongW(IntPtr h, int i, int v); void Pass(bool on) { int x = GetWindowLongW(Handle, -20), y = on ? x | 0x20 : x & ~0x20; if (x != y) SetWindowLongW(Handle, -20, y); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); _f.Mouse("move", PointToScreen(e.Location), 0, this); } protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (e.Button == MouseButtons.Left) _f.Mouse("down", PointToScreen(e.Location), 0, this); } protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _f.Mouse(e.Button == MouseButtons.Right ? "right" : "up", PointToScreen(e.Location), 0, this); } protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); _f.Mouse("wheel", PointToScreen(e.Location), e.Delta, this); } protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_f.Hot != null) { _f.Hot = null; Tip = -1; Draw(); } }
    }

    /// <summary>작은 창의 목록 (속도 · 더 보기). 보통 메뉴는 앱을 앞으로 가져와야 닫히므로 직접 그림</summary>
    public sealed class FloatMenu : Layer
    {
        sealed class Row { public string T; public Action A; public bool On, Line, Keep; public Rectangle R; } static FloatMenu _m; readonly FloatWin _f; List<Row> _r = new List<Row>(); int _hot = -1; Point _at; Size _sz; Func<List<Row>> _make;
        FloatMenu(FloatWin f) { _f = f; Owner = f; TopMost = true; }
        public static void Shut() { var m = _m; _m = null; if (m == null) return; m.Hide(); App.Post(m.Dispose); } public static bool On(FloatWin f) => _m != null && _m._f == f; public static bool Over(FloatWin f, Point p) { if (!On(f)) return false; var b = _m.Bounds; b.Inflate(f.D(14), f.D(14)); return b.Contains(p); }
        public static List<string> Texts => _m?._r.Where(r => !r.Line).Select(r => r.T).ToList() ?? new List<string>(); public static bool Pick(int i) { var r = _m?._r.Where(x => !x.Line).ElementAtOrDefault(i); if (r == null) return false; _m.Go(r); return true; } public static FloatMenu Shown => _m;
        static void Pop(FloatWin f, Point at, Func<List<Row>> make) { Shut(); _m = new FloatMenu(f) { _at = at, _make = make }; _m._r = make(); _m.Draw(true); }
        public static void Rates(FloatWin f, Point at) => Pop(f, at, () => new[] { .5, .75, 1, 1.25, 1.5, 1.75, 2, 3 }.Select(v => new Row { T = v.ToString(System.Globalization.CultureInfo.InvariantCulture) + "x", On = Math.Abs(f.St.N("r", 1) - v) < .01, A = () => _ = f.Do("rate", v) }).ToList());
        public static async void Open(FloatWin f, Point at)
        {
            var tr = f.St.N("cc") > 0 ? await f.T.PipTracks() : new List<object>(); if (f.Gone) return; string site = f.T.Site;
            Pop(f, at, () =>
            {
                var l = new List<Row> { new Row { T = I18n.T("탭으로 되돌리기"), A = () => f.Press("tab") } }; void S() => l.Add(new Row { Line = true }); void A(string s, Action a, bool on = false, bool keep = false) => l.Add(new Row { T = s, A = a, On = on, Keep = keep }); S();
                if (tr.Count > 1) { for (int i = 0; i < Math.Min(8, tr.Count); i++) { int n = i; if (tr[i] is List<object> q && q.Count > 1) A(I18n.F("자막: {0}", q[0]), () => _ = f.Do("cc", (double)n), q[1] is bool b && b); } A(I18n.T("자막 끄기"), () => _ = f.Do("cc", -1.0)); S(); }
                foreach (var v in new[] { 100, 85, 70, 50, 30 }) { double w = v / 100.0; A(I18n.F("진하기 {0}%", v), () => f.SetSee(w), Math.Abs(f.See - w) < .01); } S();
                A(I18n.T("클릭이 뒤로 지나가게"), () => f.SetThru(!f.Thru), f.Thru); A(I18n.T("사이트의 단추 쓰기"), () => f.SetSite(!f.Site), f.Site); if (FloatWin.All.Count > 1) { A(I18n.T("작은 창 나란히 놓기"), FloatWin.Arrange); A(I18n.T("이 창의 소리만"), () => FloatWin.Hear(f), !f.Heard ? false : FloatWin.Main == f && FloatWin.All.Any(x => !x.Heard)); A(I18n.T("모든 창의 소리"), () => FloatWin.Hear(null), FloatWin.All.All(x => x.Heard)); } S();
                if (!f.T.Private && site.Length > 0) { string s = f.T.Profile.Sites.Get(site, "pip"); bool on = s == "on" || s == null && Opts.On("pip.auto"); A(I18n.F("{0}: 탭을 바꾸면 저절로 작은 창", site), () => f.T.Profile.Sites.Set(site, "pip", on ? Opts.On("pip.auto") ? "off" : null : Opts.On("pip.auto") ? null : "on"), on); } A(I18n.T("영상을 멈추고 닫기"), () => f.Press("x")); return l;
            });
        }
        void Go(Row r) { if (!r.Keep) Shut(); r.A?.Invoke(); }
        void Draw(bool place = false)
        {
            float K = _f.K; int D(double v) => (int)Math.Round(v * K); var s = Skin.Cur; using (var f = new Font("Malgun Gothic", 13 * K, GraphicsUnit.Pixel)) using (var ic = new Font(Fonts.IconName, 12 * K, GraphicsUnit.Pixel))
            {
                if (place) { int w = Math.Max(D(84), _r.Where(r => !r.Line).Max(r => G.W(r.T, f)) + D(50)), y = D(6); foreach (var r in _r) { int h = r.Line ? D(9) : D(29); r.R = new Rectangle(D(4), y, w - D(8), h); y += h; } _sz = new Size(w, y + D(6)); var a = Screen.FromPoint(_at).WorkingArea; _at = new Point(Math.Max(a.X + 4, Math.Min(a.Right - _sz.Width - 4, _at.X - _sz.Width / 2)), _at.Y + _sz.Height + D(10) > a.Bottom ? Math.Max(a.Y + 4, _at.Y - _sz.Height - D(10)) : _at.Y + D(10)); }
                using (var b = new Bitmap(_sz.Width, _sz.Height, PixelFormat.Format32bppPArgb)) using (var g = Graphics.FromImage(b)) using (var lf = new StringFormat { LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap }) { G.Hq(g); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; var all = new RectangleF(0, 0, _sz.Width, _sz.Height); G.Fill(g, s.Surface, all, 8 * K); G.Box(g, s.Line, all, 8 * K, K); for (int i = 0; i < _r.Count; i++) { var r = _r[i]; if (r.Line) { using (var p = new Pen(s.Line, K)) g.DrawLine(p, D(12), r.R.Y + r.R.Height / 2f, _sz.Width - D(12), r.R.Y + r.R.Height / 2f); continue; } if (i == _hot) G.Fill(g, s.Hover, r.R, 5 * K); using (var br = new SolidBrush(s.Text)) g.DrawString(r.T, f, br, new RectangleF(r.R.X + D(28), r.R.Y, r.R.Width, r.R.Height), lf); if (r.On) using (var br = new SolidBrush(s.Accent)) g.DrawString(Ic.Check, ic, br, new RectangleF(r.R.X + D(8), r.R.Y + K, D(20), r.R.Height), lf); } Put(b, _at); }
            }
        }
        int At2(Point p) => _r.FindIndex(r => !r.Line && r.R.Contains(p));
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); _f.Wake(); int i = At2(e.Location); if (i != _hot) { _hot = i; Draw(); } } protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); int i = At2(e.Location); if (i >= 0) Go(_r[i]); } protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_hot >= 0) { _hot = -1; Draw(); } }
    }
}
