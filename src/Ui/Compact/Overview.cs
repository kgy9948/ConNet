// 한눈에 보기: 열린 탭을 미리 보기로 펼쳐 놓고 옮기고 묶고 찾음. 놓은 자리를 기억함
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    /// <summary>페이지의 작은 그림. 메모리에만, 오래된 것부터 버림</summary>
    public static class Thumbs
    {
        static readonly Dictionary<string, (Bitmap b, string url, int n)> _m = new Dictionary<string, (Bitmap, string, int)>(); static int _n; const int W = 400, H = 240;
        public static Bitmap Get(Tab t) => _m.TryGetValue(t.Id, out var x) ? x.b : null;
        public static bool Fresh(Tab t) => _m.TryGetValue(t.Id, out var x) && x.url == t.Url;
        public static async Task Take(Tab t)
        {
            if (t?.C == null || !t.Showing || t.IsStart || t.Notice != null) return; string url = t.Url; try
            {
                using (var ms = new MemoryStream()) { await t.W.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Jpeg, ms); if (t.C == null || t.Url != url || ms.Length < 200) return; Shots.Put(t, url, ms.ToArray()); ms.Position = 0; using (var i = Image.FromStream(ms)) { var b = new Bitmap(W, H, System.Drawing.Imaging.PixelFormat.Format16bppRgb565); using (var g = Graphics.FromImage(b)) { g.InterpolationMode = InterpolationMode.HighQualityBilinear; g.Clear(Color.White); double k = (double)W / i.Width; g.DrawImage(i, new Rectangle(0, 0, W, (int)(i.Height * k))); } if (_m.TryGetValue(t.Id, out var o)) o.b.Dispose(); _m[t.Id] = (b, url, ++_n); } }
                int max = GameMode.Active || Governor.Saver ? 8 : 40; while (_m.Count > max) { var k = _m.OrderBy(x => x.Value.n).First(); k.Value.b.Dispose(); _m.Remove(k.Key); }
            } catch { }
        }
        public static void Drop(Tab t) { if (_m.TryGetValue(t.Id, out var x)) { _m.Remove(t.Id); x.b.Dispose(); } }
        public static void Trim(int keep) { while (_m.Count > keep) { var k = _m.OrderBy(x => x.Value.n).First(); k.Value.b.Dispose(); _m.Remove(k.Key); } }
    }

    public sealed class Overview : Ctl
    {
        const float CW = 220, CH = 160, TH = 132, GX = 22, GY = 22;   // 카드 · 그림 · 사이 (판의 단위 = 100% 픽셀)
        readonly BrowserForm _w; float _z = 1, _px, _py; Tab _sel, _drag, _hot; Group _gHot, _gDrag; bool _pan, _moved; Point _dn; PointF _grab; string _q = ""; bool _list; int _scroll; int _zone; Tab _over; readonly Timer _an = new Timer { Interval = 15 }; int _t0; (float z, float x, float y) _a0, _a1; Action _end; readonly List<(Rectangle r, string id)> _b = new List<(Rectangle, string)>(); string _hotB; bool _xHot; bool _used;
        public Overview(BrowserForm w) { _w = w; Visible = false; SetStyle(ControlStyles.Selectable, true); TabStop = true; AccessibleName = Tr("한눈에 보기"); AccessibleRole = AccessibleRole.List; _an.Tick += (s, e) => Step(); _list = Opts.Str("over.view") == "list"; }
        protected override void Dispose(bool d) { if (d) _an.Dispose(); base.Dispose(d); }
        public bool Used => _used;
        List<Tab> All => _w.VisibleTabs(); bool Match(Tab t) => _q.Length == 0 || _q.Split(' ').All(w => (t.ShownTitle + " " + t.Url + " " + (t.Group?.Name ?? "")).IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0);
        public RectangleF From = RectangleF.Empty; public static Color Back0 => Skin.Mix(Skin.Cur.Window, Skin.Cur.Text, Skin.Cur.Dark ? .015 : .03);
        Color Water => Skin.Mix(S.Window, S.Text, S.Dark ? .015 : .03);

        // ── 자리 ──
        /// <summary>자리가 없는 탭에 자리를 줌: 연 탭의 옆 빈칸, 없으면 다음 빈칸. 이미 놓은 것은 움직이지 않음. all = 처음부터 다시 줄 맞춤 (그룹끼리 모음)</summary>
        void Lay(bool all = false)
        {
            var l = All; if (all) foreach (var t in l) t.NX = float.NaN; float sx = CW + GX, sy = CH + GY; var taken = l.Where(t => !float.IsNaN(t.NX)).ToList(); bool Free(float x, float y) => taken.All(o => Math.Abs(o.NX - x) >= CW + 6 || Math.Abs(o.NY - y) >= CH + 6); if (l.All(t => !float.IsNaN(t.NX))) return;
            if (taken.Count == 0)
            {
                int cols = Math.Max(2, (int)Math.Ceiling(Math.Sqrt(l.Count * 1.5 * Math.Max(.6, (double)Width / Math.Max(1, Height)) / 1.6))); float y = 0; foreach (var gr in l.GroupBy(t => t.Group).OrderBy(x => x.Key == null ? 1 : 0)) { int i = 0; foreach (var t in gr) { t.NX = i % cols * sx; t.NY = y + i / cols * sy; i++; } y += (i + cols - 1) / cols * sy + (gr.Key != null || l.Any(t => t.Group != null) ? 46 : 0); } return;
            }
            float right = Math.Max(taken.Max(o => o.NX), sx * 3); foreach (var t in l.Where(t => float.IsNaN(t.NX)).ToList())
            {
                var near = t.Parent != null && taken.Contains(t.Parent) && t.Parent.Group == t.Group ? t.Parent : t.Group != null ? taken.LastOrDefault(o => o.Group == t.Group) : null; float x = 0, y = 0; bool ok = false; if (near != null) foreach (var (dx, dy) in new[] { (1, 0), (0, 1), (2, 0), (1, 1), (0, 2), (2, 1), (3, 0) }) { x = near.NX + dx * sx; y = near.NY + dy * sy; if (Free(x, y)) { ok = true; break; } }
                if (!ok) { var gs = taken.Where(o => o.Group != null).GroupBy(o => o.Group).Select(m => (m.Min(o => o.NX) - 30, m.Min(o => o.NY) - 46, m.Max(o => o.NX) + CW + 30, m.Max(o => o.NY) + CH + 30)).ToList(); bool Clear(float a, float b) => Free(a, b) && gs.All(q => a + CW < q.Item1 || a > q.Item3 || b + CH < q.Item2 || b > q.Item4); float y0 = t.Group != null ? taken.Max(o => o.NY) + sy + 46 : taken.Where(o => o.Group == null).Select(o => o.NY).DefaultIfEmpty(taken.Max(o => o.NY) + sy + 46).Min(); for (y = y0; !ok; y += sy) { for (x = 0; x <= right; x += sx) if (Clear(x, y)) { ok = true; break; } if (ok) break; } }
                t.NX = x; t.NY = y; taken.Add(t);
            }
        }
        RectangleF Card(Tab t) => new RectangleF((t.NX + _px) * _z * K, (t.NY + _py) * _z * K, CW * _z * K, CH * _z * K);
        PointF World(Point p) => new PointF(p.X / (_z * K) - _px, p.Y / (_z * K) - _py);
        int HeadH => D(52);
        (float, float, float) FitAll() { var l = All; if (l.Count == 0) return (1, 0, 0); float x0 = l.Min(t => t.NX) - 50, y0 = l.Min(t => t.NY) - 60, x1 = l.Max(t => t.NX) + CW + 50, y1 = l.Max(t => t.NY) + CH + 40, w = Width / K, h = (Height - HeadH) / K; float z = Math.Max(.2f, Math.Min(1.15f, Math.Min(w / (x1 - x0), h / (y1 - y0)))); return (z, (w / z - (x0 + x1)) / 2, (h / z - (y0 + y1)) / 2 + HeadH / K / z); }
        /// <summary>그 카드가 화면을 가득 채우는 눈의 자리 (줄어들고 커지는 움직임의 끝)</summary>
        (float, float, float) Into(Tab t) { float z = Width / K / CW; return (z, -t.NX, -t.NY + 0); }

        // ── 열고 닫기 ──
        public void Open(bool typed)
        {
            if (Visible) return; _q = ""; _sel = _w.Cur; _scroll = 0; _hot = null; _over = null; var cur = _w.Cur; Lay(); Bounds = _w.StageRect; foreach (var t in All) if (float.IsNaN(t.NX)) Lay(); _ = Snap(cur); (float z, float x, float y) to = _used ? Near() : FitAll(); _used = true; Visible = true; BringToFront(); Focus(); if (cur != null && !_list) { (_z, _px, _py) = Into(cur); if (!From.IsEmpty) { float z = From.Width / K / CW; (_z, _px, _py) = (z, From.X / K / z - cur.NX, From.Y / K / z - cur.NY); } From = RectangleF.Empty; Fly(to, null); } else (_z, _px, _py) = to; Invalidate();
        }
        async Task Snap(Tab t) { await Thumbs.Take(t); if (Visible) Invalidate(); }
        (float, float, float) Near() { var a = FitAll(); return a; }
        void Fly((float, float, float) to, Action end) { _a0 = (_z, _px, _py); _a1 = to; _end = end; if (!SystemInformation.UIEffectsEnabled || App.Quiet) { (_z, _px, _py) = to; Invalidate(); end?.Invoke(); return; } _t0 = Environment.TickCount; _an.Start(); }
        void Step()
        {
            double k = Math.Min(1, (Environment.TickCount - _t0) / 170.0); k = 1 - (1 - k) * (1 - k) * (1 - k); double z = _a0.z * Math.Pow(_a1.z / _a0.z, k); double s = Math.Abs(_a1.z - _a0.z) < 1e-4 ? k : (1 / _a0.z - 1 / z) / (1 / _a0.z - 1 / _a1.z); _z = (float)z; _px = (float)(_a0.x + (_a1.x - _a0.x) * s); _py = (float)(_a0.y + (_a1.y - _a0.y) * s); if (k >= 1) { _an.Stop(); (_z, _px, _py) = _a1; var e = _end; _end = null; Invalidate(); e?.Invoke(); return; } Invalidate(); Update();
        }
        public void Shut(Tab to = null) { if (!Visible) return; void Done() { Visible = false; if (to != null) _w.Select(to); _w.OverviewGone(); } if (to != null && !_list && All.Contains(to)) { Fly(Into(to), Done); } else Done(); }

        // ── 그리기 ──
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var s = S; G.Hq(g); g.Clear(Water); if (_list) { List(g, s); Head(g, s); return; } g.InterpolationMode = _an.Enabled || _pan || _drag != null ? InterpolationMode.Low : InterpolationMode.HighQualityBilinear; var l = All; float k = _z * K;
            // 그룹
            foreach (var gr in l.Where(t => t.Group != null).GroupBy(t => t.Group)) { var r = Isle(gr.ToList()); if (!r.IntersectsWith(ClientRectangle)) continue; G.Fill(g, Skin.Mix(Water, gr.Key.Color, s.Dark ? .16 : .10), r, 18 * k); G.Box(g, Skin.Mix(Water, gr.Key.Color, _gHot == gr.Key ? .8 : .4), r, 18 * k, 1.5f * K); if (_z > .3) G.Text(g, gr.Key.Name.Length > 0 ? gr.Key.Name : Tr("이름 없는 그룹"), Hd(Math.Max(11, Math.Min(16, 15 * _z))), Rectangle.Round(new RectangleF(r.X + 14 * k, r.Y + 5 * k, r.Width - 28 * k, Math.Max(D(16), 26 * k))), Skin.Mix(gr.Key.Color, s.Text, .35)); }
            // 분할로 함께 보는 탭은 테두리 하나로
            foreach (var sp in _w.Splits) if (sp.L.All(l.Contains)) { float bx = sp.L.Min(t => Card(t).X), by = sp.L.Min(t => Card(t).Y), rx = sp.L.Max(t => Card(t).Right), ry = sp.L.Max(t => Card(t).Bottom); if (rx - bx < sp.L.Count * (CW + 40) * k + D(20)) G.Box(g, s.Accent, new RectangleF(bx - D(5), by - D(5), rx - bx + D(10), ry - by + D(10)), 10 * k, 1.5f * K); }
            foreach (var t in l.OrderBy(t => t == _drag ? 1 : 0)) Draw(g, s, t, Card(t)); if (_over != null) { var r = Card(_over); if (_zone == 5) G.Box(g, s.Accent, RectangleF.Inflate(r, D(6), D(6)), 14 * k, 3 * K); else { var q = _zone == 1 ? new RectangleF(r.X - D(7), r.Y, D(5), r.Height) : _zone == 2 ? new RectangleF(r.Right + D(2), r.Y, D(5), r.Height) : new RectangleF(); G.Fill(g, s.Accent, q, D(2)); } } if (!_an.Enabled) Head(g, s);
        }
        RectangleF Isle(List<Tab> m) { float x0 = m.Min(t => t.NX) - 18, y0 = m.Min(t => t.NY) - 34, x1 = m.Max(t => t.NX) + CW + 18, y1 = m.Max(t => t.NY) + CH + 18, k = _z * K; return new RectangleF((x0 + _px) * k, (y0 + _py) * k, (x1 - x0) * k, (y1 - y0) * k); }
        void Draw(Graphics g, Skin s, Tab t, RectangleF r)
        {
            if (!r.IntersectsWith(ClientRectangle)) return; float k = _z * K, rad = (s.Claude ? 4 : 10) * k; bool dim = _q.Length > 0 && !Match(t), hot = t == _hot || t == _sel; G.Fill(g, s.Surface, r, rad); var im = new RectangleF(r.X, r.Y, r.Width, TH * k); var b = Thumbs.Get(t); if (b != null) { var st = g.Save(); using (var p = G.Round(im, rad, true, true, false, false)) { g.SetClip(p, CombineMode.Intersect); g.DrawImage(b, new RectangleF(im.X, im.Y, im.Width, im.Width * b.Height / b.Width)); if (t.State == TabState.Off || t.State == TabState.Asleep) using (var br = new SolidBrush(Color.FromArgb(110, s.Surface))) g.FillRectangle(br, im); } g.Restore(st); }
            else { using (var p = G.Round(im, rad, true, true, false, false)) using (var br = new SolidBrush(s.Surface2)) g.FillPath(br, p); if (_z > .28) { int q = (int)(34 * k); var ir = new Rectangle((int)(im.X + (im.Width - q) / 2), (int)(im.Y + im.Height / 2 - q * .8), q, q); if (t.Icon != null) g.DrawImage(t.Icon, ir); else G.Icon(g, TabBar.Glyph(t), 26 * k, ir, s.Sub); if (_z > .5) G.Text(g, t.IsStart ? Tr("새 탭") : t.Site.Length > 0 ? t.Site : Urls.Pretty(t.Url), F(Math.Max(9, 12 * _z)), Rectangle.Round(new RectangleF(im.X + 6 * k, ir.Bottom + 6 * k, im.Width - 12 * k, 20 * k)), s.Sub, G.Mid); } }
            if (_z > .3) { var tr = Rectangle.Round(new RectangleF(r.X + 10 * k, r.Y + TH * k, r.Width - 20 * k, (CH - TH) * k)); bool rest = t.State != TabState.Live && !t.IsStart; float q0 = 14 * k; var o = Rectangle.Round(new RectangleF(tr.X, tr.Y + (tr.Height - q0) / 2f, q0, q0)); if (t.Icon != null) g.DrawImage(t.Icon, o); else G.Icon(g, TabBar.Glyph(t), 12 * k, o, s.Sub); G.Text(g, t.ShownTitle, F(Math.Max(8.5, 12.5 * _z), t == _w.Cur), new Rectangle(tr.X + (int)(20 * k), tr.Y, tr.Width - (int)(20 * k), tr.Height), rest ? s.Sub : s.Text); }
            G.Box(g, t == _w.Cur ? s.Accent : hot ? s.Ctl : s.Line, r, rad, (t == _w.Cur || t == _sel ? 2 : 1) * K); if (t == _sel && t != _w.Cur) G.Box(g, s.Accent, RectangleF.Inflate(r, 3 * K, 3 * K), rad + 3 * K, 1.5f * K); if (_w.IsPicked(t)) G.Box(g, s.Accent, RectangleF.Inflate(r, 2 * K, 2 * K), rad + 2 * K, 3 * K); if (dim) G.Fill(g, Color.FromArgb(190, Water), RectangleF.Inflate(r, 4 * K, 4 * K), rad); if (t == _hot && _drag == null && _z > .3 && !dim) { var x = XR(r); G.Fill(g, _xHot ? s.Danger : s.Text, x, x.Height / 2f); G.Icon(g, Ic.Stop, 9 * K, x, s.Surface); }
        }
        Rectangle XR(RectangleF r) => new Rectangle((int)r.Right - D(28), (int)r.Y + D(6), D(22), D(22));
        void Head(Graphics g, Skin s)
        {
            _b.Clear(); int h = HeadH; using (var br = new SolidBrush(Color.FromArgb(_list ? 255 : 225, Water))) g.FillRectangle(br, 0, 0, Width, h); var l = All; string t = _q.Length > 0 ? "“" + _q + "”  " + I18n.F("{0}개", l.Count(Match)) : Tr("한눈에 보기"); int tw = G.W(t, Hd(17)); int x = Width - D(12); void B(string id, string text) { int w = G.W(text, F(12.5)) + D(22); x -= w; var r = new Rectangle(x, (h - D(30)) / 2, w, D(30)); if (_hotB == id) G.Fill(g, s.HoverW, r, D(8)); G.Box(g, s.Line, r, D(Math.Min(8, s.Radius))); G.Text(g, text, F(12.5), r, s.Text, G.Mid); _b.Add((r, id)); x -= D(6); }
            B("close", Tr("닫기")); B("view", Tr(_list ? "카드로" : "목록으로")); if (!_list) { B("tidy", Tr("줄 맞춤")); B("fit", Tr("전체")); } B("new", Tr("새 탭")); G.Text(g, t, Hd(17), new Rectangle(D(18), 0, Math.Min(tw + D(6), x - D(30)), h), s.Text); int nx = D(18) + tw + D(18); if (x - nx > D(120)) G.Text(g, _q.Length > 0 ? Tr("Enter 로 가기 · Esc 로 지우기") : TabDock.MemTip().Split('\n')[0] + " · " + Tr("글자를 치면 찾습니다"), F(12), new Rectangle(nx, 0, x - nx - D(8), h), s.Sub);
        }

        // ── 목록 ──
        sealed class Line { public Tab T; public Group G; } List<Line> Lines() { var o = new List<Line>(); var l = All.Where(Match).ToList(); foreach (var gr in l.GroupBy(t => t.Group).OrderBy(x => x.Key == null ? 1 : 0)) { if (gr.Key != null || l.Any(t => t.Group != null)) o.Add(new Line { G = gr.Key }); foreach (var t in gr) o.Add(new Line { T = t }); } return o; }
        int LH => D(40);
        void List(Graphics g, Skin s)
        {
            var l = Lines(); int y = HeadH + D(6) - _scroll, W = Math.Min(Width - D(24), D(980)), x0 = (Width - W) / 2; foreach (var i in l) { var r = new Rectangle(x0, y, W, LH); y += LH; if (r.Bottom < 0 || r.Y > Height) continue; if (i.T == null) { G.Text(g, i.G == null ? Tr("그룹 없음") : i.G.Name.Length > 0 ? i.G.Name : Tr("이름 없는 그룹"), Hd(14), new Rectangle(r.X + D(8), r.Y + D(6), r.Width, r.Height - D(6)), i.G == null ? s.Sub : Skin.Mix(i.G.Color, s.Text, .35)); continue; } var t = i.T; if (t == _sel) G.Fill(g, s.Marker, r, D(6)); else if (t == _hot) G.Fill(g, s.HoverW, r, D(6)); int x = r.X + D(12); var ir = new Rectangle(x, r.Y + (LH - D(16)) / 2, D(16), D(16)); if (t.Icon != null) g.DrawImage(t.Icon, ir); else G.Icon(g, TabBar.Glyph(t), 13 * K, ir, s.Sub); double mb = Procs.MbOf(t); string st = t.State == TabState.Live ? (mb > 0 ? Kit.Size(mb * 1048576) : Tr("쓰는 중")) : Tr(t.IsStart ? "" : "쉬는 탭"); G.Text(g, st, F(12), new Rectangle(r.Right - D(110), r.Y, D(70), LH), s.Sub, TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix); if (t == _hot) G.Icon(g, Ic.Stop, 10 * K, new Rectangle(r.Right - D(34), r.Y, D(28), LH), _xHot ? s.Danger : s.Sub); int uw = Math.Min(D(260), r.Width / 3); G.Text(g, t.ShownTitle, F(13.5, t == _w.Cur), new Rectangle(ir.Right + D(12), r.Y, r.Right - D(120) - uw - ir.Right - D(12), LH), s.Text); G.Text(g, Urls.Pretty(t.Url), F(12), new Rectangle(r.Right - D(116) - uw, r.Y, uw, LH), s.Sub); }
            if (l.Count == 0) G.Text(g, Tr("찾는 탭이 없습니다"), F(14), new Rectangle(0, HeadH, Width, D(80)), s.Sub, G.Mid);
        }
        Tab ListAt(Point p, out bool x) { x = false; int i = (p.Y - HeadH - D(6) + _scroll) / LH; var l = Lines(); if (p.Y < HeadH || i < 0 || i >= l.Count) return null; int W = Math.Min(Width - D(24), D(980)), r = (Width + W) / 2; x = p.X > r - D(36) && p.X < r; return p.X > (Width - W) / 2 && p.X < r ? l[i].T : null; }

        // ── 마우스 ──
        Tab CardAt(Point p) => All.Where(t => Card(t).Contains(p)).OrderByDescending(t => t == _sel).FirstOrDefault(); string BtnAt(Point p) => _b.Where(b => b.r.Contains(p)).Select(b => b.id).FirstOrDefault();
        Group IsleAt(Point p) => All.Where(t => t.Group != null).GroupBy(t => t.Group).Where(x => Isle(x.ToList()).Contains(p)).Select(x => x.Key).FirstOrDefault();
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); if (_an.Enabled) return; if ((_drag != null || _gDrag != null || _pan) && !_moved && Math.Abs(e.X - _dn.X) + Math.Abs(e.Y - _dn.Y) > D(6)) _moved = true;
            if (_moved && _drag != null) { var w = World(e.Location); _drag.NX = w.X - _grab.X; _drag.NY = w.Y - _grab.Y; Over(e.Location); Cursor = Cursors.SizeAll; Invalidate(); return; } if (_moved && _gDrag != null) { var w = World(e.Location); float dx = w.X - _grab.X, dy = w.Y - _grab.Y; foreach (var t in All.Where(t => t.Group == _gDrag)) { t.NX += dx; t.NY += dy; } _grab = w; Invalidate(); return; }
            if (_pan) { _px += (e.X - _dn.X) / (_z * K); _py += (e.Y - _dn.Y) / (_z * K); _dn = e.Location; Invalidate(); return; }
            string b = BtnAt(e.Location); bool x = false; Tab h = b != null ? null : _list ? ListAt(e.Location, out x) : CardAt(e.Location); if (!_list && h != null) x = XR(Card(h)).Contains(e.Location); var gr = h == null && !_list ? IsleAt(e.Location) : null; Cursor = b != null || h != null ? Cursors.Hand : Cursors.Default; if (b == _hotB && h == _hot && x == _xHot && gr == _gHot) return; _hotB = b; _hot = h; _xHot = x; _gHot = gr; Invalidate();
        }
        // 다른 카드의 옆 가장자리 = 분할, 가운데 = 그룹으로 묶기
        void Over(Point p) { _over = null; _zone = 0; var o = All.Where(t => t != _drag && Card(t).Contains(p)).FirstOrDefault(); if (o == null) return; var r = Card(o); float f = (p.X - r.X) / r.Width; _over = o; _zone = f < .25 ? 1 : f > .75 ? 2 : 5; }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); Focus(); if (_an.Enabled) return; _dn = e.Location; _moved = false; if (e.Button == MouseButtons.Middle) return; if (BtnAt(e.Location) != null || e.Button != MouseButtons.Left || _list) return; var t = CardAt(e.Location); if (t != null) { if (!XR(Card(t)).Contains(e.Location)) { _drag = t; _grab = new PointF(World(e.Location).X - t.NX, World(e.Location).Y - t.NY); _keep = (t.NX, t.NY); } return; } var g = IsleAt(e.Location); if (g != null) { _gDrag = g; _grab = World(e.Location); return; } _pan = true;
        }
        (float x, float y) _keep;
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); var d = _drag; var gd = _gDrag; bool mv = _moved, pan = _pan; _drag = null; _gDrag = null; _pan = false; _moved = false; if (_an.Enabled) return; if (d != null && !All.Contains(d)) { _over = null; Invalidate(); return; } if (_over != null && !All.Contains(_over)) _over = null;
            if (mv && d != null)
            {
                var o = _over; int z = _zone; _over = null; if (o != null && z == 5) { if (o.Group == null) _w.GroupTabs(new List<Tab> { o }, ""); d.Group = o.Group; d.NX = o.NX; d.NY = o.NY + CH + 24; int n = 0; while (All.Any(t => t != d && Math.Abs(t.NX - d.NX) < CW + 10 && Math.Abs(t.NY - d.NY) < CH + 10) && n++ < 50) d.NY += CH + 24; _w.GroupChanged(); if (o.Group.Name.Length == 0) Rename(o.Group); }
                else if (o != null) { d.NX = z == 1 ? o.NX - CW - 12 : o.NX + CW + 12; d.NY = o.NY; var l = z == 1 ? (d, o) : (o, d); _w.SplitWith(l.Item1, l.Item2); }
                else if (d.Group != null) { var rest = All.Where(t => t.Group == d.Group && t != d).ToList(); if (rest.Count > 0 && !Isle(rest).Contains(e.Location)) { d.Group = null; _w.GroupChanged(); } }
                else { var g = IsleAt(e.Location); if (g != null) { d.Group = g; _w.GroupChanged(); } }
                App.Touch(); Invalidate(); return;
            }
            if (mv) { App.Touch(); Invalidate(); return; }
            string b = BtnAt(e.Location); if (b != null && e.Button == MouseButtons.Left) { Do(b); return; } var h = _list ? ListAt(e.Location, out bool lx) : CardAt(e.Location); bool x = h != null && (_list ? ListX(e.Location) : XR(Card(h)).Contains(e.Location));
            if (e.Button == MouseButtons.Middle || x && e.Button == MouseButtons.Left) { if (h != null) Kill(h); return; } if (e.Button == MouseButtons.Right) { if (h != null) { _sel = h; Invalidate(); _w.TabMenu(h, this, e.Location); } else if (IsleAt(e.Location) is Group g && !_list) _w.GroupMenu(g, this, e.Location); return; }
            if (h != null && _w.PickClick(h, _list ? Lines().Where(i => i.T != null).Select(i => i.T).ToList() : _w.VisibleTabs())) { _sel = h; Invalidate(); return; } if (_w.Picked > 1) { _w.Unpick(); if (h == null) return; }
            if (h != null) Shut(h); else if (gd != null && !_list) Rename(gd); else if (pan && ModifierKeys == Keys.None && e.Clicks > 1) Do("new");
        }
        bool ListX(Point p) { ListAt(p, out bool x); return x; }
        void Rename(Group g) { if (App.Quiet) return; var s = Dialogs.Input(_w, "그룹 이름", g.Name, "이름 짓기"); if (s != null) { g.Name = s.Trim(); _w.GroupChanged(); Invalidate(); } }
        void Kill(Tab t) { bool last = All.Count == 1; var p = t.Parent; if (_sel == t) _sel = p; if (_w.IsPicked(t)) { _w.ClosePicked(t); last = !_w.IsDisposed && All.Count == 0; if (_sel != null && !All.Contains(_sel)) _sel = null; } else _w.CloseTab(t); if (last || _w.IsDisposed) { if (!_w.IsDisposed) Shut(); return; } Lay(); Invalidate(); Focus(); }
        public void Do(string id) { switch (id) { case "close": Shut(); break; case "view": _list = !_list; Opts.Set("over.view", _list ? "list" : "cards"); _scroll = 0; if (!_list) (_z, _px, _py) = FitAll(); Invalidate(); break; case "tidy": Lay(true); Fly(FitAll(), null); App.Touch(); break; case "fit": Fly(FitAll(), null); break; case "new": Shut(); _w.NewTab(); break; } }
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e); if (_an.Enabled) return; if (_list) { _scroll = Math.Max(0, Math.Min(Math.Max(0, Lines().Count * LH + HeadH + D(20) - Height), _scroll - e.Delta * D(80) / 120)); Invalidate(); return; }
            var w = World(e.Location); float z = Math.Max(.15f, Math.Min(6, _z * (float)Math.Pow(1.18, e.Delta / 120.0))); if (z > 2.2f && e.Delta > 0) { var t = CardAt(e.Location); if (t != null) { Shut(t); return; } z = 2.2f; } _z = z; _px = e.X / (_z * K) - w.X; _py = e.Y / (_z * K) - w.Y; Invalidate();
        }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = null; _hotB = null; _gHot = null; Invalidate(); }

        // ── 키보드 ──
        protected override bool IsInputKey(Keys k) => true;
        protected override void OnKeyPress(KeyPressEventArgs e) { base.OnKeyPress(e); if (char.IsControl(e.KeyChar)) return; Query(_q + e.KeyChar); e.Handled = true; }
        public void Query(string q) { _q = q; _scroll = 0; if (_q.Length > 0) { var m = All.Where(Match).ToList(); if (m.Count > 0 && (_sel == null || !m.Contains(_sel))) _sel = m.OrderByDescending(t => t.Seen).First(); } Invalidate(); }
        public bool Key(Keys k)
        {
            switch (k)
            {
                case Keys.Escape: if (_q.Length > 0) Query(""); else if (_w.Picked > 1) _w.Unpick(); else Shut(); return true; case Keys.Back: if (_q.Length > 0) Query(_q.Substring(0, _q.Length - 1)); return true; case Keys.Enter: if (_sel != null && Match(_sel)) Shut(_sel); return true; case Keys.Delete: if (_sel != null) Kill(_sel); return true; case Keys.F2: if (_sel?.Group != null) Rename(_sel.Group); return true;
                case Keys.Up: case Keys.Down: case Keys.Left: case Keys.Right: Walk(k); return true; default: return false;
            }
        }
        void Walk(Keys k)
        {
            if (_list) { var l = Lines().Where(i => i.T != null).Select(i => i.T).ToList(); if (l.Count == 0) return; int i0 = l.IndexOf(_sel); _sel = l[Math.Max(0, Math.Min(l.Count - 1, i0 + (k == Keys.Down || k == Keys.Right ? 1 : -1)))]; int y = Lines().FindIndex(i => i.T == _sel) * LH; if (y < _scroll) _scroll = y; else if (y + LH > _scroll + Height - HeadH - D(12)) _scroll = y + LH - Height + HeadH + D(12); Invalidate(); return; }
            var c = _sel ?? _w.Cur; if (c == null) return; bool h = k == Keys.Left || k == Keys.Right; int d = k == Keys.Right || k == Keys.Down ? 1 : -1; var n = All.Where(t => t != c && Match(t)).Select(t => (t, a: (h ? t.NX - c.NX : t.NY - c.NY) * d, o: Math.Abs(h ? t.NY - c.NY : t.NX - c.NX))).Where(x => x.a > 20).OrderBy(x => x.a + x.o * 2).Select(x => x.t).FirstOrDefault(); if (n == null) return; _sel = n; var r = Card(n); if (!ClientRectangle.Contains(Rectangle.Round(r))) { _px += (Width / 2f - r.X - r.Width / 2) / (_z * K); _py += (Height / 2f - r.Y - r.Height / 2) / (_z * K); } Invalidate();
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (Visible && !_an.Enabled && !_list) { (_z, _px, _py) = FitAll(); } }
        public List<object> Map() => All.Select(t => { var r = Card(t); return (object)MiniJson.O("t", t.ShownTitle, "x", (double)(r.X + r.Width / 2), "y", (double)(r.Y + r.Height / 2), "w", (double)r.Width, "nx", (double)t.NX, "ny", (double)t.NY, "pic", Thumbs.Get(t) != null, "g", t.Group?.Name); }).Concat(_b.Select(b => (object)MiniJson.O("btn", b.id, "x", (double)b.r.X + 8, "y", (double)b.r.Y + 8))).ToList();
    }
}
