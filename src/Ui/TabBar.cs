// 탭 막대: 위(가로) · 옆(세로, 나무 모양) 한 부품. 고정 · 묶음 · 여러 개 고르기 · 끌어 옮기기/떼어 내기
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using NowKit;

namespace ConNet
{
    public sealed class TabBar : Ctl
    {
        enum K2 { Tab, Group, New }
        sealed class Cell { public K2 Kind; public Tab T; public Group G; public Rectangle R; public int Depth, Kids; public bool Last; }
        readonly BrowserForm _w; readonly List<Cell> _cells = new List<Cell>(); int _scroll, _max; Cell _hot; int _hotPart; Point _mouse; bool _in; Tab _dnTab; int _dnPart; Tab _drag; Point _down; bool _dragging; int _dropAt = -1; readonly Timer _spin = new Timer { Interval = 80 }; int _ang; readonly TabTip _tip; public readonly HashSet<Tab> Sel = new HashSet<Tab>(); bool _grip; int _w0;
        public bool Vertical => _w.TabsPos != "top"; public bool Narrow => Vertical && Opts.On("tabs.narrow");
        internal string TipOf(Tab t) => string.Join("\n", _tip.Lines(t));
        public TabBar(BrowserForm w) { _w = w; _spin.Tick += (s, e) => { _ang = (_ang + 40) % 360; bool any = false; foreach (var c in _cells) if (c.Kind == K2.Tab && c.T.Loading) { any = true; Invalidate(Rectangle.Inflate(Line(c), 1, 1)); } if (!any) _spin.Stop(); }; _tip = new TabTip(w); AllowDrop = true; }
        protected override void Dispose(bool d) { if (d) { _spin.Dispose(); _tip.Dispose(); } base.Dispose(d); }

        // ── 자리 잡기 ──
        List<Tab> Shown() => _w.VisibleTabs();
        public void Relayout() { _w.Side?.Refresh2("tabs"); if (_w.Compact) { _w.Deck?.Relayout(); if (_w.Views != null && _w.Views.Visible) _w.Views.Invalidate(); return; } Build(); Invalidate(); if (_cells.Any(c => c.Kind == K2.Tab && c.T.Loading)) _spin.Start(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Build(); }
        int RowH => D(S.Density == "compact" ? 28 : S.Density == "roomy" ? 42 : S.Claude ? 36 : 34);
        void Build()
        {
            _cells.Clear(); var tabs = Shown(); if (Vertical) Rows(tabs); else Cols(tabs); _hot = _in ? At(_mouse, out _hotPart) : null;   // 칸이 새로 만들어졌으므로 마우스 밑의 것을 다시 찾음
        }
        static int DepthOf(Tab t, HashSet<Tab> have) { int d = 0; for (var p = t.Parent; p != null && d < 8 && have.Contains(p); p = p.Parent) d++; return d; }
        static bool Hidden(Tab t, HashSet<Tab> have) { int i = 0; for (var p = t.Parent; p != null && i++ < 20; p = p.Parent) if (have.Contains(p) && p.Folded) return true; return false; }
        void Rows(List<Tab> tabs)
        {
            bool nar = Narrow, tree = Opts.On("tabs.tree") && !nar; int w = Width, y = D(6) - _scroll, x0 = D(6), rh = nar ? D(S.Claude ? 52 : 40) : RowH; var have = new HashSet<Tab>(tabs); Group last = null;
            var pins = tabs.Where(t => t.Pinned).ToList(); if (pins.Count > 0) { int cw = D(nar ? 40 : 38), per = Math.Max(1, (w - x0 * 2) / cw), i = 0; if (nar) cw = w - x0 * 2; foreach (var t in pins) { _cells.Add(new Cell { Kind = K2.Tab, T = t, R = new Rectangle(x0 + i % per * cw, y + i / per * (rh + D(2)), cw - D(3), rh) }); i++; } y += ((pins.Count + per - 1) / per) * (rh + D(2)) + D(6); }
            foreach (var t in tabs.Where(t => !t.Pinned))
            {
                if (t.Group != last) { last = t.Group; if (last != null) { _cells.Add(new Cell { Kind = K2.Group, G = last, R = new Rectangle(x0, y, w - x0 * 2, D(26)) }); y += D(28); } }
                if (t.Group != null && t.Group.Folded && t != _w.Cur) continue; if (tree && Hidden(t, have) && t != _w.Cur) continue; int dep = tree ? DepthOf(t, have) : 0; if (t.Group != null) dep++;
                _cells.Add(new Cell { Kind = K2.Tab, T = t, Depth = dep, Kids = tree ? tabs.Count(z => z.Parent == t) : 0, R = new Rectangle(x0 + (nar ? 0 : dep * D(14)), y, w - x0 * 2 - (nar ? 0 : dep * D(14)), rh) }); y += rh + D(2);
            }
            _cells.Add(new Cell { Kind = K2.New, R = new Rectangle(x0, y + D(2), nar ? w - x0 * 2 : Math.Min(w - x0 * 2, D(120)), D(32)) }); y += D(40); _max = Math.Max(0, y + _scroll - Height); if (_scroll > _max) { _scroll = _max; }
        }
        void Cols(List<Tab> tabs)
        {
            int right = _w.FullView ? D(8) : _w.CapW * 3 + D(8), h = Height - D(S.Claude ? 0 : 6), top = Height - h, x = D(8), av = Width - x - right - D(38), pinW = D(40), n = 0, gw = 0; Group last = null; var show = new List<object>();
            foreach (var t in tabs) { if (t.Group != last) { last = t.Group; if (last != null) { show.Add(last); gw += GroupW(last); } } if (t.Group != null && t.Group.Folded && t != _w.Cur) continue; show.Add(t); if (t.Pinned) av -= pinW; else n++; }
            av -= gw; int min = D(64), max = D(S.Density == "roomy" ? 260 : 226), tw = n == 0 ? max : Math.Max(min, Math.Min(max, av / n)); int total = tw * n + gw + tabs.Count(t => t.Pinned) * pinW; _max = Math.Max(0, tw * n - av); if (_scroll > _max) _scroll = _max; x -= _scroll;
            foreach (var o in show) if (o is Group g) { _cells.Add(new Cell { Kind = K2.Group, G = g, R = new Rectangle(x + D(4), top + D(6), GroupW(g) - D(8), h - D(12)) }); x += GroupW(g); } else { var t = (Tab)o; int cw = t.Pinned ? pinW : tw; _cells.Add(new Cell { Kind = K2.Tab, T = t, R = new Rectangle(x, top, cw, h) }); x += cw; }
            _cells.Add(new Cell { Kind = K2.New, R = new Rectangle(Math.Min(x + D(4), Width - right - D(32)), top + (h - D(28)) / 2, D(28), D(28)) });
        }
        /// <summary>가로 탭이 차지할 수 있는 끝 (그 뒤는 + 와 창 단추)</summary>
        int TabsEnd => NewRect.X - D(2);
        int GroupW(Group g) => Math.Max(D(26), G.W(g.Name, F(12, true)) + D(18)) + D(8);
        public void ShowTab(Tab t) { var c = _cells.FirstOrDefault(x => x.T == t); if (c == null) return; if (Vertical) { if (c.R.Top < 0) _scroll += c.R.Top - D(6); else if (c.R.Bottom > Height - D(40)) _scroll += c.R.Bottom - Height + D(40); } else { int right = Width - (_w.FullView ? 0 : _w.CapW * 3) - D(44); if (c.R.Left < 0) _scroll += c.R.Left - D(8); else if (c.R.Right > right) _scroll += c.R.Right - right; } _scroll = Math.Max(0, Math.Min(_max, _scroll)); Relayout(); }
        public Rectangle RectOf(Tab t) => _cells.FirstOrDefault(c => c.T == t)?.R ?? Rectangle.Empty;
        public Rectangle NewRect => _cells.FirstOrDefault(c => c.Kind == K2.New)?.R ?? Rectangle.Empty;
        /// <summary>끌면 창이 움직이는 빈 곳인가</summary>
        public bool Empty(Point p0) => Empty1(Top(p0)); bool Empty1(Point p) => !_cells.Any(c => c.R.Contains(p)) && !(Vertical && Grip(p));
        bool Grip(Point p) => Vertical && (_w.TabsPos == "left" ? p.X >= Width - D(4) : p.X < D(4));

        // ── 그리기 ──
        Rectangle Ico(Cell c) { int s = D(16); if (c.T.Pinned || Narrow) return new Rectangle(c.R.X + (c.R.Width - s) / 2, S.Claude && Narrow ? c.R.Y + D(9) : c.R.Y + (c.R.Height - s) / 2, s, s); return new Rectangle(c.R.X + D(10), c.R.Y + (c.R.Height - s) / 2, s, s); }
        /// <summary>여는 중 표시가 지나는 자리 (아이콘 바로 아래). 그리기와 다시 그릴 자리가 같은 값을 씀</summary>
        Rectangle Line(Cell c) { var r = Ico(c); return new Rectangle(r.X, r.Bottom + D(1), r.Width, D(2)); }
        Rectangle _dirty; public int Lines, Wide; public bool Spinning => _spin.Enabled;   // 시험: 표시만 다시 그린 횟수, 그보다 넓게 그린 횟수
        Rectangle CloseR(Cell c) { if (c.T.Pinned || Narrow) return Rectangle.Empty; int s = D(20); return new Rectangle(c.R.Right - s - D(6), c.R.Y + (c.R.Height - s) / 2, s, s); }
        Rectangle SndR(Cell c) { if (!(c.T.Audible || c.T.Muted)) return Rectangle.Empty; int s = D(20); if (c.T.Pinned || Narrow) return new Rectangle(c.R.Right - D(15), c.R.Y + D(2), D(14), D(14)); return new Rectangle(CloseR(c).X - s, c.R.Y + (c.R.Height - s) / 2, s, s); }
        bool ShowClose(Cell c) => c.T == _w.Cur || c == _hot || c.R.Width > D(120);
        protected override void OnPaint(PaintEventArgs e)
        {
            _dirty = e.ClipRectangle; var g = e.Graphics; var s = S; g.Clear(_w.Private ? Skin.Mix(s.Window, Color.FromArgb(110, 70, 170), s.Dark ? 0.22 : 0.16) : s.Window); G.Hq(g); bool v = Vertical; if (v && !s.Claude) { using (var pen = new Pen(s.Line)) { int x = _w.TabsPos == "left" ? Width - 1 : 0; g.DrawLine(pen, x, 0, x, Height); } }
            int line = _w.TabsPos == "left" ? Width - D(8) : D(8); if (v && s.Claude) using (var pen = new Pen(s.Line)) g.DrawLine(pen, line, 0, line, Height);   // 공책의 여백 선
            if (!v && !_w.FullView) g.SetClip(new Rectangle(0, 0, Width - _w.CapW * 3 - D(4), Height)); G.Clipped = !v; foreach (var c in _cells) { if (c.Kind == K2.New) g.ResetClip(); else if (!v) g.SetClip(new Rectangle(0, 0, TabsEnd, Height)); if (c.R.Bottom < 0 || c.R.Top > Height || c.R.Right < 0 || c.R.Left > Width || c.T == _w.Cur) continue; Draw(g, c); } var cur = _cells.FirstOrDefault(c => c.T != null && c.T == _w.Cur); if (cur != null) { if (!v) g.SetClip(new Rectangle(0, 0, TabsEnd, Height)); Draw(g, cur); } g.ResetClip(); G.Clipped = false;
            if (_dragging && _dropAt >= 0) { var l = _cells.Where(c => c.Kind == K2.Tab).ToList(); var a = _dropAt < l.Count ? l[_dropAt].R : l.Count > 0 ? (v ? new Rectangle(l[l.Count - 1].R.X, l[l.Count - 1].R.Bottom, l[l.Count - 1].R.Width, 1) : new Rectangle(l[l.Count - 1].R.Right, l[l.Count - 1].R.Y, 1, l[l.Count - 1].R.Height)) : Rectangle.Empty; G.Fill(g, s.Accent, v ? new RectangleF(a.X, a.Y - D(2), a.Width, D(3)) : new RectangleF(a.X - D(1), a.Y + D(4), D(3), a.Height - D(8)), D(1.5)); }
            if (!v) _w.PaintCaps(g, BackColor);
        }
        void Draw(Graphics g, Cell c)
        {
            var s = S; bool hot = c == _hot, v = Vertical;
            if (c.Kind == K2.New) { if (hot) G.Fill(g, s.HoverW, c.R, D(Math.Min(8, s.Radius))); if (v && !Narrow) { G.Icon(g, Ic.Add, 12 * K, new Rectangle(c.R.X, c.R.Y, D(34), c.R.Height), s.Sub); G.Text(g, Tr("새 탭"), F(12.5), new Rectangle(c.R.X + D(32), c.R.Y, c.R.Width - D(32), c.R.Height), s.Sub); } else G.Icon(g, Ic.Add, 12 * K, c.R, s.Text); return; }
            if (c.Kind == K2.Group) { var gc = c.G.Color; if (v) { if (hot) G.Fill(g, s.HoverW, c.R, D(6)); G.Icon(g, c.G.Folded ? Ic.ChRight : Ic.ChDown, 9 * K, new Rectangle(c.R.X, c.R.Y, D(20), c.R.Height), s.Sub); G.Fill(g, gc, new RectangleF(c.R.X + D(22), c.R.Y + c.R.Height / 2f - D(4), D(8), D(8)), D(4)); if (!Narrow) G.Text(g, (c.G.Name.Length > 0 ? c.G.Name : Tr("묶음")) + (c.G.Folded ? "  " + _w.Tabs.Count(t => t.Group == c.G) : ""), F(12, true), new Rectangle(c.R.X + D(36), c.R.Y, c.R.Width - D(38), c.R.Height), s.Text); } else { if (hot) G.Fill(g, s.HoverW, c.R, D(6)); G.Text(g, c.G.Name.Length > 0 ? c.G.Name : c.G.Folded ? _w.Tabs.Count(t => t.Group == c.G).ToString() : "·", F(12, true), c.R, Skin.Mix(gc, s.Text, .35), G.Mid); G.Fill(g, gc, new RectangleF(c.R.X, Height - D(2), c.R.Width + D(8), D(2)), D(1)); } return; }
            var t0 = c.T; bool on = t0 == _w.Cur, sel = _w.IsPicked(t0), pair = !on && _w.IsShown(t0); int rad = D(Math.Min(10, s.Radius)); Color fgc = on ? s.Text : Skin.Mix(s.Text, s.Window, 0.25), bg = s.Window;
            if (on)
            {
                bg = s.Surface; if (s.Claude) { bg = s.Accent; fgc = s.OnAccent; RectangleF r; if (v) { r = _w.TabsPos == "left" ? new RectangleF(c.R.X, c.R.Y, Width - c.R.X, c.R.Height) : new RectangleF(0, c.R.Y, c.R.Right, c.R.Height); using (var p = G.Round(r, rad, _w.TabsPos == "left", _w.TabsPos != "left", _w.TabsPos != "left", _w.TabsPos == "left")) using (var b = new SolidBrush(bg)) g.FillPath(b, p); } else { r = new RectangleF(c.R.X + D(1), c.R.Y + D(6), c.R.Width - D(2), c.R.Height - D(6)); using (var p = G.Round(r, rad, true, true, false, false)) using (var b = new SolidBrush(bg)) g.FillPath(b, p); } }   // 책갈피
                else if (v) { G.Fill(g, bg, c.R, rad); if (!s.Dark) G.Box(g, s.Line, c.R, rad); } else { var q = Inset(c); G.Fill(g, bg, q, D(Math.Min(8, s.Radius))); G.Box(g, s.Ctl, q, D(Math.Min(8, s.Radius))); }
            }
            else if (sel || pair) { bg = sel ? s.Marker : s.Window; if (sel) G.Fill(g, bg, Inset(c), rad); else G.Box(g, s.Ctl, Inset(c), D(Math.Min(8, s.Radius))); if (sel) fgc = s.Text; }
            else if (hot) { bg = s.HoverW; G.Fill(g, bg, Inset(c), rad); }
            else if (pair) { }
            if (t0.Group != null && !v) G.Fill(g, t0.Group.Color, new RectangleF(c.R.X + D(8), Height - D(2), c.R.Width - D(16), D(2)), D(1)); if (t0.Group != null && v && !Narrow) G.Fill(g, t0.Group.Color, new RectangleF(D(9), c.R.Y, D(2), c.R.Height), D(1));
            if (t0.Box.Length > 0) { var b = t0.Profile.BoxOf(t0.Box); if (b != null) G.Fill(g, b.Color, v ? new RectangleF(c.R.X + D(2), c.R.Y + D(8), D(3), c.R.Height - D(16)) : new RectangleF(c.R.X + D(10), c.R.Y + D(1), c.R.Width - D(20), D(3)), D(1.5)); }
            if (sel) G.Box(g, on && s.Claude ? s.OnAccent : s.Accent, RectangleF.Inflate(Inset(c), -K, -K), D(Math.Min(7, s.Radius)), 2 * K);   // 고른 탭: 지금 탭도 테두리로
            var ir = Ico(c); bool dim = t0.State == TabState.Off || t0.State == TabState.Asleep; if (t0.Loading) { if (!_spin.Enabled) _spin.Start(); var ln = Line(c); if (_dirty.IntersectsWith(ln)) { if (_dirty.Width <= ln.Width + D(4)) Lines++; else Wide++; } if (t0.Icon != null) DrawIcon(g, t0.Icon, ir, true); else G.Icon(g, Glyph(t0), 14 * K, ir, s.Sub); float w = ln.Width, k = _ang / 360f, a = Math.Max(0, k * 1.3f - .3f), b1 = Math.Min(1, k * 1.3f); G.Fill(g, on && s.Claude ? s.OnAccent : s.Accent, new RectangleF(ln.X + w * a, ln.Y, w * (b1 - a), ln.Height), 0); }
            else if (t0.Notice != null && t0.Notice.Danger) G.Icon(g, Ic.Warn, 14 * K, ir, on ? fgc : s.Danger); else if (t0.Icon != null) DrawIcon(g, t0.Icon, ir, dim && !on); else G.Icon(g, Glyph(t0), 14 * K, ir, on ? fgc : s.Sub);
            if (t0.Ask != null && !_w.IsShown(t0)) { var q = new Rectangle(ir.Right - D(7), ir.Y - D(4), D(11), D(11)); G.Fill(g, s.Accent, q, D(6)); G.Text(g, "!", F(9, true), q, s.OnAccent, G.Mid); }   // 뒤에서 말을 걸고 기다리는 페이지
            if (dim && !on && !Narrow && !t0.Pinned && t0.State == TabState.Asleep) G.Icon(g, Ic.Sleep, 8 * K, new Rectangle(ir.Right - D(5), ir.Bottom - D(6), D(10), D(10)), s.Accent2);
            if (Narrow && s.Claude) G.Text(g, t0.BarTitle, F(10), new Rectangle(c.R.X + D(2), ir.Bottom + D(4), c.R.Width - D(4), D(16)), fgc, G.Mid); if (t0.Audible || t0.Muted) { var sr = SndR(c); if (hot && _hotPart == 2) G.Fill(g, Skin.Mix(bg, fgc, 0.12), sr, D(4)); G.Icon(g, t0.Muted ? Ic.Mute : Ic.Sound, (t0.Pinned || Narrow ? 9 : 12) * K, sr, t0.Muted ? s.Danger : fgc); }
            if (t0.Pinned || Narrow) return; int right = ShowClose(c) ? CloseR(c).X : c.R.Right - D(8); if (t0.Audible || t0.Muted) right = Math.Min(right, SndR(c).X); var tr = new Rectangle(ir.Right + D(8), c.R.Y, right - ir.Right - D(10), c.R.Height); if (c.Kids > 0) { var kr = KidR(c); if (hot && _hotPart == 3) G.Fill(g, Skin.Mix(bg, fgc, 0.12), kr, D(4)); tr.Width -= kr.Width + D(2); G.Icon(g, t0.Folded ? Ic.ChRight : Ic.ChDown, 8 * K, kr, fgc); }
            if (tr.Width > D(10)) G.Text(g, t0.BarTitle, F(12.5), tr, dim && !on ? Skin.Mix(fgc, bg, 0.35) : fgc); if (ShowClose(c)) { var cr = CloseR(c); if (hot && _hotPart == 1) G.Fill(g, Skin.Mix(bg, fgc, 0.14), cr, D(4)); G.Icon(g, Ic.Stop, 9 * K, cr, fgc); }
        }
        Rectangle KidR(Cell c) { int s = D(18); int r = ShowClose(c) ? CloseR(c).X : c.R.Right - D(8); if (c.T.Audible || c.T.Muted) r = Math.Min(r, SndR(c).X); return new Rectangle(r - s, c.R.Y + (c.R.Height - s) / 2, s, s); }
        RectangleF Inset(Cell c) => Vertical ? c.R : new RectangleF(c.R.X + D(2), c.R.Y + D(S.Claude ? 6 : 2), c.R.Width - D(4), c.R.Height - D(S.Claude ? 8 : 6));
        public static string Glyph(Tab t) => t.IsStart ? (t.Private ? Ic.Private : Ic.Globe) : t.Url.StartsWith("now://") ? Pages.Glyph(t.Url) : t.Url.StartsWith("file:") ? Ic.Page : Ic.Globe;
        public static void DrawIcon(Graphics g, Bitmap b, Rectangle r, bool dim) { if (!dim) { g.DrawImage(b, r); return; } using (var a = new System.Drawing.Imaging.ImageAttributes()) { a.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix(new[] { new[] { .45f, .2f, .2f, 0, 0 }, new[] { .35f, .6f, .35f, 0, 0 }, new[] { .2f, .2f, .45f, 0, 0 }, new[] { 0, 0, 0, .5f, 0 }, new[] { 0, 0, 0, 0, 1f } })); g.DrawImage(b, r, 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, a); } }

        // ── 마우스 ──
        /// <summary>최대화한 창에서는 화면 맨 위까지가 탭 (모서리로 밀어 올린 마우스도 탭을 누름)</summary>
        Point Top(Point p) => !Vertical && _w.WindowState == FormWindowState.Maximized && p.Y < D(7) ? new Point(p.X, D(7)) : p;
        Cell At(Point p, out int part) { p = Top(p); part = 0; if (!Vertical && p.X > Width - (_w.FullView ? 0 : _w.CapW * 3)) return null; var c = _cells.FirstOrDefault(x => x.Kind == K2.New && x.R.Contains(p)) ?? _cells.FirstOrDefault(x => x.R.Contains(p)); if (c != null && c.Kind != K2.New && !Vertical && p.X >= TabsEnd) return null; if (c?.Kind == K2.Tab) { if (ShowClose(c) && CloseR(c).Contains(p)) part = 1; else if (SndR(c).Contains(p)) part = 2; else if (c.Kids > 0 && KidR(c).Contains(p)) part = 3; } return c; }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x84 && !DesignMode) { var p = PointToClient(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF))); if (!Vertical && !_w.FullView && (p.X >= Width - _w.CapW * 3 || (p.Y < D(4) && _w.WindowState == FormWindowState.Normal) || Empty(p)) && !_dragging) { m.Result = (IntPtr)(-1); return; } } base.WndProc(ref m); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); _mouse = e.Location; _in = true; if (_grip) { int w = _w.TabsPos == "left" ? _w0 + (Cursor.Position.X - _down.X) : _w0 - (Cursor.Position.X - _down.X); _w.SetTabsWidth((int)(w / K)); return; }
            if (_drag != null && (e.Button == MouseButtons.Left || App.Quiet)) { if (!_dragging && Math.Abs(e.X - _down.X) + Math.Abs(e.Y - _down.Y) > D(8)) { _dragging = true; _tip.Drop(); Capture = true; } if (_dragging) { _dropAt = ClientRectangle.Contains(e.Location) ? DropIndex(e.Location) : -1; Cursor = _dropAt < 0 && BarUnder(PointToScreen(e.Location)) == null ? Cursors.SizeAll : Cursors.Default; Invalidate(); } return; }
            Cursor = Grip(e.Location) ? Cursors.SizeWE : Cursors.Default; var c = At(e.Location, out int part); if (c != _hot || part != _hotPart) { bool other = c != _hot; _hot = c; _hotPart = part; Invalidate(); if (other) { if (c?.Kind == K2.Tab && e.Button == MouseButtons.None) _tip.For(c.T, RectangleToScreen(c.R), Vertical); else _tip.Drop(); } }
        }
        int DropIndex(Point p) { var l = _cells.Where(c => c.Kind == K2.Tab).ToList(); for (int i = 0; i < l.Count; i++) if (Vertical ? p.Y < l[i].R.Y + l[i].R.Height / 2 : p.X < l[i].R.X + l[i].R.Width / 2) return i; return l.Count; }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _in = false; _hot = null; _tip.Drop(); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e); _tip.Drop(); if (Grip(e.Location) && e.Button == MouseButtons.Left) { _grip = true; _down = Cursor.Position; _w0 = Width; return; }
            _mouse = e.Location; _in = true; _hot = _cells.FirstOrDefault(x => x == _hot) ?? null; var c = At(e.Location, out int part); if (c != _hot) { _hot = c; c = At(e.Location, out part); _hotPart = part; } _dnTab = c?.T; _dnPart = part; _down = e.Location; if (c == null) return; if (c.Kind == K2.Tab && e.Button == MouseButtons.Left && part == 0)
            {
                if (_w.PickClick(c.T, Shown())) { Focus(); return; }
                if (!Sel.Contains(c.T)) _w.Unpick(); _w.PickFrom(c.T); _drag = c.T; _w.Select(c.T);
            }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); if (_grip) { _grip = false; _w.SaveTabsWidth(); return; } var c = At(e.Location, out int part); bool was = _dragging; var dr = _drag; _drag = null; _dragging = false; Cursor = Cursors.Default; if (was && dr != null && _w.Tabs.Contains(dr)) { DropTab(dr, e.Location); _dropAt = -1; Invalidate(); return; }
            if (c == null) { if (e.Button == MouseButtons.Right) _w.BarMenu(this, e.Location); else if (e.Button == MouseButtons.Middle) _w.Open(Tab.Start, null, true); return; }
            if (e.Button == MouseButtons.Left && c.Kind == K2.Tab && (c.T != _dnTab || part != _dnPart)) return;   // 누른 자리와 뗀 자리가 다르면 아무 일도 하지 않음
            switch (c.Kind)
            {
                case K2.New: if (e.Button == MouseButtons.Left) _w.NewTab(); else if (e.Button == MouseButtons.Right) _w.NewMenu(this, e.Location); else if (e.Button == MouseButtons.Middle) _w.PasteOpen(); break;
                case K2.Group: if (e.Button == MouseButtons.Left) { c.G.Folded = !c.G.Folded; App.Touch(); Relayout(); } else if (e.Button == MouseButtons.Right) _w.GroupMenu(c.G, this, e.Location); else if (e.Button == MouseButtons.Middle) _w.CloseMany(_w.Tabs.Where(t => t.Group == c.G).ToList()); break;
                default: if (e.Button == MouseButtons.Middle) { _w.ClosePicked(c.T); break; } if (e.Button == MouseButtons.Right) { if (!Sel.Contains(c.T)) _w.Unpick(); _w.TabMenu(c.T, this, e.Location); break; } if (part == 1) _w.ClosePicked(c.T); else if (part == 2) c.T.SetMute(!c.T.Muted); else if (part == 3) { c.T.Folded = !c.T.Folded; Relayout(); } else if (Sel.Count > 1 && BrowserForm.Mods == Keys.None) _w.Unpick(); break;
            }
        }
        protected override void OnMouseDoubleClick(MouseEventArgs e) { base.OnMouseDoubleClick(e); var c = At(e.Location, out int part); if (c == null && e.Button == MouseButtons.Left && Vertical) _w.Open(Tab.Start, null, true); else if (c?.Kind == K2.Tab && part == 0 && Vertical) _w.RenameHint(c.T); }
        protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); (e as HandledMouseEventArgs)?.Equals(null); if (Vertical || (ModifierKeys & Keys.Shift) != 0) { _scroll = Math.Max(0, Math.Min(_max, _scroll - e.Delta * D(60) / 120)); Relayout(); } else if (Opts.On("tab.wheel")) _w.Cycle(e.Delta < 0 ? 1 : -1, false); }
        static TabBar BarUnder(Point p) { foreach (var w in App.Windows) if (w.Visible && !w.FullView && w.Strip.Visible && w.Strip.RectangleToScreen(w.Strip.ClientRectangle).Contains(p)) return w.Strip; return null; }
        void DropTab(Tab t, Point p)
        {
            var many = Sel.Count > 1 && Sel.Contains(t) ? _w.Tabs.Where(Sel.Contains).ToList() : new List<Tab> { t }; var sc = PointToScreen(p); var bar = BarUnder(sc); if (bar != null && bar != this) { if (bar._w.Private != _w.Private || bar._w.Profile != _w.Profile) { _w.Toast(Tr("비공개 창이나 다른 프로필의 창으로는 옮길 수 없습니다")); return; } int at = bar.DropIndex(bar.PointToClient(sc)); foreach (var x in many) bar._w.TakeOver(x, at++); bar._w.Select(t); return; }
            if (ClientRectangle.Contains(p) || bar == this) { int i = DropIndex(p); var l = _cells.Where(c => c.Kind == K2.Tab).Select(c => c.T).ToList(); Tab before = i < l.Count ? l[i] : null; _w.MoveTabs(many, before, i > 0 ? l[i - 1] : null); return; }
            if (_w.Tabs.Count == many.Count) { _w.Location = new Point(sc.X - D(120), sc.Y - D(16)); return; } _w.TearOff(many, sc);
        }
        protected override void OnDragEnter(DragEventArgs e) { base.OnDragEnter(e); e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) || e.Data.GetDataPresent(DataFormats.UnicodeText) ? DragDropEffects.Copy | DragDropEffects.Link : DragDropEffects.None; }
        protected override void OnDragDrop(DragEventArgs e) { base.OnDragDrop(e); if (e.Data.GetData(DataFormats.FileDrop) is string[] fs) foreach (var f in fs.Take(20)) { string u = null; try { u = new Uri(f).AbsoluteUri; } catch { } if (u != null && Remote.OpenOk(u)) _w.Open(u, null, true); } else if (e.Data.GetData(DataFormats.UnicodeText) is string s) _w.Open(Filter.Urls.FromInput(s.Trim()) ?? Search.UrlFor(s.Trim()), null, true); }
    }

    /// <summary>탭에 올려 두면 나오는 작은 설명 (제목 · 주소 · 메모리 · 상태). 포커스를 받지 않음</summary>
    public sealed class TabTip : Form
    {
        readonly BrowserForm _w; readonly Timer _t = new Timer { Interval = 450 }; Tab _tab; Rectangle _r; bool _v;
        public TabTip(BrowserForm w) { _w = w; FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); _t.Tick += (s, e) => { _t.Stop(); Pop(); }; }
        protected override bool ShowWithoutActivation => true; protected override CreateParams CreateParams { get { var p = base.CreateParams; p.ExStyle |= 0x08000080 | 0x20; p.ClassStyle |= 0x20000; return p; } }
        public void For(Tab t, Rectangle r, bool v) { if (!Opts.On("tab.preview")) return; _tab = t; _r = r; _v = v; if (Visible) Pop(); else { _t.Stop(); _t.Start(); } }
        public void Drop() { _t.Stop(); if (Visible) Hide(); }
        internal string[] Lines(Tab t) { _tab = t; return Lines(); }
        string[] Lines() { var l = new List<string> { _tab.BarTitle }; if (!_tab.IsStart) l.Add(Filter.Urls.Pretty(_tab.Url)); if (_tab.Mark != null) l.Add(_tab.Mark.Text); string st = _tab.State == TabState.Asleep ? I18n.T("자는 중") : _tab.State == TabState.Off && !_tab.IsStart ? I18n.T("메모리에서 내려둠 · 누르면 다시 읽습니다") : ""; double mb = Procs.MbOf(_tab); if (mb > 1) st = (st.Length > 0 ? st + " · " : "") + Kit.Size(mb * 1048576); if (_tab.Blocked > 0) st = (st.Length > 0 ? st + " · " : "") + I18n.F("{0}개 막음", _tab.Blocked); if (st.Length > 0) l.Add(st); return l.ToArray(); }
        void Pop() { if (_tab == null || _tab.Closed || !_w.Visible || ActiveForm != _w) return; float k = Dpi.Of(_w); int w = (int)(300 * k), h = (int)((16 + 20 * Lines().Length) * k); var s = Screen.FromRectangle(_r).WorkingArea; var p = _v ? new Point(_w.TabsPos == "left" ? _r.Right + (int)(8 * k) : _r.Left - w - (int)(8 * k), _r.Top) : new Point(_r.Left, _r.Bottom + (int)(4 * k)); p.X = Math.Max(s.Left, Math.Min(p.X, s.Right - w)); p.Y = Math.Min(p.Y, s.Bottom - h); Bounds = new Rectangle(p, new Size(w, h)); if (!Visible) Show(_w); Invalidate(); _ = Procs.Full(); }
        protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; var s = Skin.Cur; g.Clear(s.Surface); G.Box(g, s.Line, new RectangleF(0, 0, Width, Height), 0); if (_tab == null) return; float k = Dpi.Of(_w); int y = (int)(8 * k), i = 0; foreach (var l in Lines()) { G.Text(g, l, Fonts.Px((i == 0 ? 13 : 12) * k, i == 0), new Rectangle((int)(12 * k), y, Width - (int)(24 * k), (int)(20 * k)), i == 0 ? s.Text : _tab.Mark != null && l == _tab.Mark.Text ? _tab.Mark.Color : s.Sub); y += (int)(20 * k); i++; } }
    }
}
