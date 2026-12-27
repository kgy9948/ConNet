// ConNet 방식의 막대 하나: 왼쪽 = 열린 탭, 가운데 = 주소, 오른쪽 = 도구와 창 단추
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class TabDock : Ctl
    {
        enum Kd { Tab, New, Rest }
        sealed class Item { public Kd Kind; public Tab T; public int N; public Rectangle R; public bool Cur, First; }
        readonly BrowserForm _w; readonly List<Item> _l = new List<Item>(); readonly List<(Rectangle r, string id)> _b = new List<(Rectangle, string)>(); Rectangle _pill, _lock, _back, _fwd, _risk, _rel, _home; Item _hot, _down, _drop; string _hotB, _downB; bool _drag, _press, _dropAfter, _x; Point _dn; readonly Timer _hold = new Timer { Interval = 300 }, _spin = new Timer { Interval = 40 }; float _ang; public readonly QuickMenu Quick;
        public TabDock(BrowserForm w)
        {
            _w = w; Visible = false; Quick = new QuickMenu(w); _hold.Tick += (s, e) => { _hold.Stop(); if (_press) Quick.Open(PointToScreen(Mid(_pill)), false, true); };
            _spin.Tick += (s, e) => { _ang += .018f; if (_ang > 1) _ang -= 1; if (_w.Cur == null || !_w.Cur.Loading) _spin.Stop(); if (Slim) Invalidate(); else Invalidate(_pill); }; _away.Tick += (s, e) => Away(); AccessibleName = Tr("탭과 주소"); AccessibleRole = AccessibleRole.ToolBar;
        }
        static Point Mid(Rectangle r) => new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        protected override void Dispose(bool d) { if (d) { _hold.Dispose(); _spin.Dispose(); _away.Dispose(); Quick.Dispose(); } base.Dispose(d); }
        public string Side => Opts.Str("dock.pos"); public bool AtTop => Side == "top"; public bool Vert => Side == "left" || Side == "right"; public Rectangle Pill => _pill;
        // ── 저절로 숨기기: 숨은 동안에는 가장자리에 얇은 띠로 남아 있다가 마우스나 손가락이 닿으면 페이지 위로 나옴 ──
        public bool Hides => Opts.On("dock.hide"); bool _open; readonly Timer _away = new Timer { Interval = 350 }; int _keep; bool _in; public bool Slim => Hides && !_open;
        /// <summary>막대를 보이게. ms 뒤에(마우스가 없으면) 다시 숨음</summary>
        public void Reveal(int ms = 1200) { if (!Hides || !_w.Compact || _w.FullView) return; _keep = Environment.TickCount + ms; if (!_open) { _open = true; _w.DockMoved(); } _away.Stop(); _away.Start(); }
        void Away() { bool mouse = _in || !App.Quiet && RectangleToScreen(ClientRectangle).Contains(Cursor.Position); if (!Hides) { _away.Stop(); _open = false; return; } if (mouse || _drag || _press || _grip || Quick.On || _w.Entry.Visible || _w.Views.Visible || Menu.Last != null && !Menu.Last.IsDisposed && Menu.Last.Visible || Environment.TickCount - _keep < 0) return; _away.Stop(); _open = false; _w.DockMoved(); }
        bool _grip; Rectangle Grip => !Vert ? Rectangle.Empty : new Rectangle(Side == "left" ? Width - D(4) : 0, 0, D(4), Height);
        /// <summary>손가락으로 쓰는 중이면 누를 곳을 크게</summary>
        public bool Touch => _w.TouchMode;

        // ── 배치 ──
        public void Relayout()
        {
            _l.Clear(); _b.Clear(); var c = _w.Cur; if (c == null || Width < 10 && !Vert) return; if (Slim) { if (c.Loading && !_spin.Enabled) { _ang = 0; _spin.Start(); } Invalidate(); return; } if (Vert) { Column(c); return; } int h = Height, W = Width, bh = Math.Min(h - D(8), D(Touch ? 46 : 32)), bw = D(Touch ? 46 : 32);
            int x1 = _w.FullView ? W - D(6) : W - _w.CapW * 3 - D(6); void B(string id, int w = 0) { w = w == 0 ? bw : w; x1 -= w + D(2); _b.Add((new Rectangle(x1, (h - bh) / 2, w, bh), id)); }
            B("menu"); if (W > D(760) && Opts.On("dock.mem") && Procs.TotalMb > 1) B("mem", G.W(MemText, F(12)) + D(14)); if (_w.Private) B("private"); if (GameMode.Active) B("game"); if (Downloads.All.Any(d => d.Running || d.Paused)) B("downloads"); if (_w.Tabs.Any(t => t.Audible && !t.Muted)) B("audio"); if (_w.Side.Visible) B("side");
            var fb = F(13.5, true); var f = F(13.5); Name(c, out string a, out string dm, out string z); int nav = D(Touch ? 40 : 28) * Btns(c, 99).Count, need = nav + D(34) + G.W(a, f) + G.W(dm, fb) + Math.Min(D(190), G.W(z, f)) + D(20) + (c.Blocked > 0 ? D(34) : 0); int pw = Math.Max(Math.Min(D(330), W * 32 / 100), Math.Min(Math.Min(D(480), W * 44 / 100), need)); int want = D(18) + bw + _w.VisibleTabs().Sum(t => t.Pinned ? D(36) : D(172)); int px = Math.Max(D(8), Math.Min(Math.Max((W - pw) / 2, want), x1 - pw - D(8))); _pill = new Rectangle(px, (h - bh) / 2, pw, bh);
            int nw = D(Touch ? 40 : 28); Nav(c, px + D(3), _pill.Y, nw, bh, D(28));
            // 탭: 자리가 모자라면 이름을 줄이고, 다음은 아이콘만, 그래도 모자라면 나머지를 숫자로
            int x0 = D(8), room = px - D(10) - x0 - bw; var v = _w.VisibleTabs(); int n = v.Count, icon = D(Touch ? 46 : 34), g0 = D(2); int gaps = v.Where((t, i) => i > 0 && t.Group != v[i - 1].Group).Count() * D(8); int pin = v.Count(t => t.Pinned), free = n - pin; int each = free == 0 ? 0 : (room - gaps - pin * (icon + g0)) / free - g0; each = Math.Min(D(170), each); bool only = each < icon; if (only) each = icon; int curW = Math.Min(D(190), Math.Max(each, Math.Min(D(120), room / 2))); if (!only && curW > each && free > 1) each = Math.Max(icon, (room - gaps - pin * (icon + g0) - curW - g0) / (free - 1) - g0); each = Math.Min(each, D(170));
            int W1(Tab t) => t.Pinned ? icon : t == c ? curW : each; int total = v.Sum(t => W1(t) + g0) + gaps, from = 0, to = n; if (total > room) { int rest = icon; to = from = Math.Max(0, v.IndexOf(c)); int used = rest; if (n > 0) { used += W1(v[from]) + g0; to = from + 1; while (true) { bool any = false; if (from > 0 && used + W1(v[from - 1]) + D(8) <= room) { from--; used += W1(v[from]) + g0 + (v[from].Group != v[from + 1].Group ? D(8) : 0); any = true; } if (to < n && used + W1(v[to]) + D(8) <= room) { used += W1(v[to]) + g0 + (v[to].Group != v[to - 1].Group ? D(8) : 0); to++; any = true; } if (!any) break; } } }
            int x = x0; for (int i = from; i < to; i++) { var t = v[i]; bool first = t.Group != null && (i == from || v[i - 1].Group != t.Group); if (i > from && t.Group != v[i - 1].Group) x += D(8); int w = W1(t); if (x + w > px - D(6)) { if (_l.Count == 0) w = Math.Max(0, px - D(6) - x); else { to = i; break; } } if (w < D(20)) break; _l.Add(new Item { Kind = Kd.Tab, T = t, Cur = t == c, First = first, R = new Rectangle(x, (h - bh) / 2, w, bh) }); x += w + g0; }
            int hid = n - _l.Count; while (hid > 0 && x + icon > px - D(4) && _l.Count > 1) { var o = _l.Last(q => !q.Cur); _l.Remove(o); hid++; x = x0; for (int q = 0; q < _l.Count; q++) { _l[q].R = new Rectangle(x, _l[q].R.Y, _l[q].R.Width, bh); x += _l[q].R.Width + g0; } } if (hid > 0 && x + icon > px - D(4) && _l.Count == 1) { var o = _l[0]; o.R = new Rectangle(o.R.X, o.R.Y, Math.Max(D(20), px - D(4) - icon - g0 - o.R.X), bh); x = o.R.Right + g0; }   /* 아주 좁아도 나머지 탭으로 가는 단추는 남김 */ if (hid > 0) { _l.Add(new Item { Kind = Kd.Rest, N = hid, R = new Rectangle(x, (h - bh) / 2, icon, bh) }); x += icon + g0; } if (x + bw <= px - D(4)) _l.Add(new Item { Kind = Kd.New, R = new Rectangle(x, (h - bh) / 2, bw, bh) });
            if (c.Loading && !_spin.Enabled) { _ang = 0; _spin.Start(); } Invalidate();
        }
        /// <summary>주소 앞의 단추: 고른 것 가운데 지금 쓸 수 있는 것. 앞으로는 갈 곳이 있을 때만. 자리가 모자라면 홈 · 앞으로 · 새로 고침 차례로 접음 (메뉴와 단축키로는 늘 됨)</summary>
        List<string> Btns(Tab c, int max) { var l = Opts.Words("dock.btns").Where(x => x == "back" || x == "reload" || x == "home" || x == "forward" && c.CanNext).Distinct().ToList(); foreach (var k in new[] { "home", "forward", "reload", "back" }) if (l.Count > max) l.Remove(k); return l; }
        void Nav(Tab c, int x, int y, int nw, int h, int lk)
        {
            _back = _fwd = _rel = _home = Rectangle.Empty; int room = _pill.Width - lk - D(Vert ? 78 : 96); foreach (var k in Btns(c, Math.Max(1, room / nw))) { var r = new Rectangle(x, y, nw, h); if (k == "back") _back = r; else if (k == "forward") _fwd = r; else if (k == "reload") _rel = r; else _home = r; x += nw; } _lock = new Rectangle(x, y, lk, h);
        }
        /// <summary>옆에 세운 막대: 창 단추 · 주소 · 탭(고정한 탭은 아이콘만) · 맨 아래 도구</summary>
        void Column(Tab c)
        {
            int m = D(8), W = Width - m * 2, h = D(Touch ? 46 : 32), g0 = D(2), top = _w.FullView ? m : D(40); _pill = new Rectangle(m, top, W, h); int nw = D(Touch ? 40 : 28); Nav(c, m + D(2), top, nw, h, D(26));
            int by = Height - h - m, x1 = Width - m; bool B(string id, int w = 0) { w = w == 0 ? h : w; if (x1 - w < m) return false; x1 -= w; _b.Add((new Rectangle(x1, by, w, h), id)); x1 -= g0; return true; }
            B("menu"); if (GameMode.Active) B("game"); if (Downloads.All.Any(d => d.Running || d.Paused)) B("downloads"); if (_w.Tabs.Any(t => t.Audible && !t.Muted)) B("audio"); if (_w.Side.Visible) B("side"); if (_w.Private) B("private"); if (Opts.On("dock.mem") && Procs.TotalMb > 1) B("mem", G.W(MemText, F(12)) + D(14));
            var v = _w.VisibleTabs(); int y = _pill.Bottom + D(10), end = by - D(6), ic = D(Touch ? 46 : 34), per = Math.Max(1, (W + g0) / (ic + g0)), pin = v.TakeWhile(t => t.Pinned).Count(), n = v.Count; for (int i = 0; i < pin; i++) { var r = new Rectangle(m + i % per * (ic + g0), y + i / per * (h + g0), ic, h); if (r.Bottom > end) break; _l.Add(new Item { Kind = Kd.Tab, T = v[i], Cur = v[i] == c, R = r }); } if (pin > 0) y += ((pin - 1) / per + 1) * (h + g0) + D(6);
            int Gap(int i) => i > pin && v[i].Group != v[i - 1].Group ? D(8) : 0; int room = end - y - h - g0, all = 0; for (int i = pin; i < n; i++) all += Gap(i) + h + g0; int from = pin, to = n;
            if (all > room) { from = Math.Max(pin, Math.Min(n - 1, v.IndexOf(c))); to = Math.Min(n, from + 1); int used = h + g0; while (n > pin) { bool any = false; if (to < n && used + Gap(to) + h + g0 <= room) { used += Gap(to) + h + g0; to++; any = true; } if (from > pin && used + Gap(from) + h + g0 <= room) { used += Gap(from) + h + g0; from--; any = true; } if (!any) break; } }
            for (int i = from; i < to; i++) { if (i > from) y += Gap(i); if (y + h > end) { to = i; break; } _l.Add(new Item { Kind = Kd.Tab, T = v[i], Cur = v[i] == c, First = v[i].Group != null && (i == from || v[i - 1].Group != v[i].Group), R = new Rectangle(m, y, W, h) }); y += h + g0; }
            int hid = n - _l.Count, x = m; if (y + h <= end) { _l.Add(new Item { Kind = Kd.New, R = new Rectangle(x, y, ic, h) }); x += ic + g0; if (hid > 0) _l.Add(new Item { Kind = Kd.Rest, N = hid, R = new Rectangle(x, y, D(46), h) }); }
            if (c.Loading && !_spin.Enabled) { _ang = 0; _spin.Start(); } Invalidate();
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Relayout(); } public override void SkinChanged() { Relayout(); base.SkinChanged(); }
        static string MemText => Kit.Size(Procs.TotalMb * 1048576); string _mem = ""; public void Tick() { if (MemText != _mem) { _mem = MemText; if (!_drag && !_press) Relayout(); } }

        /// <summary>주소를 셋으로: 하위 도메인 · 등록 도메인 · 나머지</summary>
        static void Name(Tab t, out string a, out string dm, out string z)
        {
            a = z = ""; if (t.IsStart) { dm = Tr("주소 또는 검색"); return; } if (t.AddrUrl.StartsWith("now://")) { dm = Pages.Title(t.AddrUrl); return; } if (!Urls.IsWeb(t.AddrUrl)) { dm = Urls.Pretty(t.AddrUrl); return; }
            string host = Urls.SafeIdn(Urls.Host(t.AddrUrl)), site = Urls.SafeIdn(Urls.Site(t.AddrUrl)); if (site.Length == 0 || !host.EndsWith(site)) site = host; a = host.Substring(0, host.Length - site.Length); if (a == "www.") a = ""; dm = site; string p = Urls.Pretty(t.AddrUrl, true); int i = p.IndexOf("://"); i = p.IndexOfAny(new[] { ':', '/', '?' }, i < 0 ? 0 : i + 3); z = i < 0 ? "" : p.Substring(i).TrimEnd('/');
        }

        // ── 그리기 ──
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Window); var c = _w.Cur; if (c == null) return; if (Slim) { if (c.Loading) { int L = Vert ? Height : Width; float a = L * Math.Max(0, _ang - .3f), b = L * _ang; G.Fill(g, s.Accent, Vert ? new RectangleF(0, a, Width, b - a) : new RectangleF(a, 0, b - a, Height), 0); } return; }
            using (var pen = new Pen(s.Line, 1)) if (Vert) { int lx = Side == "left" ? Width - 1 : 0; g.DrawLine(pen, lx, 0, lx, Height); } else { int ly = AtTop ? Height - 1 : 0; g.DrawLine(pen, 0, ly, Width, ly); }
            foreach (var gr in _l.Where(i => i.Kind == Kd.Tab && i.T.Group != null).GroupBy(i => i.T.Group)) { if (Vert) { int t0 = gr.Min(i => i.R.Y), t1 = gr.Max(i => i.R.Bottom); G.Fill(g, gr.Key.Color, new RectangleF(D(3), t0 + D(3), D(2), t1 - t0 - D(6)), D(1)); continue; } int a = gr.Min(i => i.R.X), b = gr.Max(i => i.R.Right); G.Fill(g, gr.Key.Color, new RectangleF(a + D(4), AtTop ? D(1) : Height - D(3), b - a - D(8), D(2)), D(1)); }
            foreach (var i in _l) One(g, s, i, Same(i, _hot) && !_drag); if (_drop != null) { var r = _drop.R; if (Vert && r.Width > D(60)) G.Fill(g, s.Accent, new RectangleF(r.X, _dropAfter ? r.Bottom : r.Y - D(2), r.Width, D(3)), D(1)); else G.Fill(g, s.Accent, new RectangleF(_dropAfter ? r.Right : r.X - D(2), r.Y, D(3), r.Height), D(1)); }
            Address(g, s, c); foreach (var (r, id) in _b)
            {
                if (id == _hotB) G.Fill(g, _downB == id ? s.Press : s.HoverW, r, Rad); if (id == "mem") { G.Text(g, MemText, F(12), r, Over ? s.Warn : s.Sub, G.Mid); double lim = Opts.Num("ram.soft"); if (lim > 0) { float w0 = r.Width - D(12); G.Fill(g, s.Line, new RectangleF(r.X + D(6), r.Bottom - D(5), w0, D(2)), 0); G.Fill(g, Over ? s.Warn : s.Accent, new RectangleF(r.X + D(6), r.Bottom - D(5), w0 * (float)Math.Min(1, Procs.TotalMb / lim), D(2)), 0); } continue; } string gl = id == "menu" ? Ic.More : id == "audio" ? Ic.Sound : id == "game" ? Ic.Game : id == "private" ? Ic.Private : id == "side" ? Ic.Side : Ic.Down; G.Icon(g, gl, (Touch ? 17 : 14) * K, r, id == "game" || id == "side" ? s.Accent : s.Text);
                if (id == "downloads") { G.Fill(g, s.Line, new RectangleF(r.X + D(5), r.Bottom - D(4), r.Width - D(10), D(2)), 0); G.Fill(g, s.Accent, new RectangleF(r.X + D(5), r.Bottom - D(4), (float)((r.Width - D(10)) * Downloads.Progress), D(2)), 0); }
            }
            _w.PaintCaps(g, BackColor, new Point(Left, Top));
        }
        int Rad => D(Math.Min(8, S.Radius)); static bool Over { get { double m = Opts.Num("ram.soft"); return m > 0 && Procs.TotalMb > m; } }
        static bool Same(Item a, Item b) => a == b || a != null && b != null && a.Kind == b.Kind && a.T == b.T;   // 막대를 새로 짜도 같은 것으로
        void One(Graphics g, Skin s, Item i, bool hot)
        {
            var r = i.R; if (i.Kind != Kd.Tab) { if (hot) G.Fill(g, s.HoverW, r, Rad); if (i.Kind == Kd.New) G.Icon(g, Ic.Add, (Touch ? 14 : 11) * K, r, s.Text); else G.Text(g, "+" + i.N, F(12, true), r, s.Text, G.Mid); return; }
            var t = i.T; bool rest = t.State == TabState.Asleep || t.State == TabState.Off && !t.IsStart, shown = _w.IsShown(t); if (i.Cur) { G.Fill(g, s.Surface, r, Rad); G.Box(g, s.Ctl, r, Rad); } else if (shown) G.Box(g, s.Ctl, r, Rad); else if (hot) G.Fill(g, s.HoverW, r, Rad);
            bool wide = r.Width > D(Touch ? 60 : 48); int q = D(16); var ir = wide ? new Rectangle(r.X + D(9), r.Y + (r.Height - q) / 2, q, q) : new Rectangle(r.X + (r.Width - q) / 2, r.Y + (r.Height - q) / 2, q, q);
            if (t.Icon != null) { if (rest) using (var a = new System.Drawing.Imaging.ImageAttributes()) { a.SetColorMatrix(new System.Drawing.Imaging.ColorMatrix { Matrix33 = .45f }); g.DrawImage(t.Icon, ir, 0, 0, t.Icon.Width, t.Icon.Height, GraphicsUnit.Pixel, a); } else g.DrawImage(t.Icon, ir); } else G.Icon(g, TabBar.Glyph(t), 13 * K, ir, rest ? Skin.Mix(s.Window, s.Sub, .55) : s.Sub);
            if (t.Ask != null && !shown) { var qa = new Rectangle(ir.Right - D(7), ir.Y - D(4), D(11), D(11)); G.Fill(g, s.Accent, qa, D(6)); G.Text(g, "!", F(9, true), qa, s.OnAccent, G.Mid); } if (_w.IsPicked(t)) G.Box(g, s.Accent, RectangleF.Inflate(r, -K, -K), Rad, 2 * K); if (t.Loading && !i.Cur) G.Fill(g, s.Accent, new RectangleF(ir.X, ir.Bottom + D(3), q, D(2)), 0); if (t.Audible) G.Icon(g, t.Muted ? Ic.Mute : Ic.Sound, 9 * K, new Rectangle(ir.Right - D(5), ir.Y - D(5), D(12), D(12)), s.Accent);
            if (wide) { bool x = hot && !t.Pinned && r.Width > D(74); G.Text(g, t.BarTitle, F(12.5, i.Cur), new Rectangle(ir.Right + D(7), r.Y, r.Right - ir.Right - D(13) - (x ? D(20) : 0), r.Height), rest ? s.Sub : s.Text); if (x) { var xr = XR(i); if (_x) G.Fill(g, s.Press, xr, D(4)); G.Icon(g, Ic.Stop, 8 * K, xr, s.Text); } }
        }
        Rectangle XR(Item i) => new Rectangle(i.R.Right - D(24), i.R.Y + (i.R.Height - D(20)) / 2, D(20), D(20));
        void Address(Graphics g, Skin s, Tab c)
        {
            G.Fill(g, _hotB == "addr" ? Skin.Mix(s.Surface, s.Text, s.Dark ? .05 : .025) : s.Surface, _pill, Rad); G.Box(g, s.Ctl, _pill, Rad); foreach (var (k, bx, ic0, live) in new[] { ("back", _back, Ic.Back, c.CanBack), ("fwd", _fwd, Ic.Fwd, true), ("reload", _rel, c.Loading ? Ic.Stop : Ic.Reload, !c.IsStart), ("home", _home, Ic.Home, true) }) { if (bx.IsEmpty) continue; if (_hotB == k && live) G.Fill(g, s.Hover, Rectangle.Inflate(bx, 0, -D(3)), D(5)); G.Icon(g, ic0, 12 * K, bx, live ? s.Text : Skin.Mix(s.Surface, s.Sub, .4)); }
            var mk = c.Mark; string ic = Ic.Find; Color col = s.Sub; if (mk != null) { ic = mk.Icon; col = mk.Color; } else if (c.Aim.Length > 0) ic = Ic.Globe; else if (c.Url.StartsWith("https://")) { bool bad = c.Unsafe != null || c.Notice?.Danger == true || c.CertError.Length > 0 && c.Error.Length > 0; ic = bad ? Ic.Warn : Ic.Lock; if (bad) col = s.Danger; } else if (c.Url.StartsWith("http://")) { bool loc = Urls.IsLocal(Urls.Host(c.Url)); ic = loc ? Ic.Info : c.Unsafe != null ? Ic.Warn : Ic.Unlock; if (!loc) col = s.Danger; } else if (c.Url.StartsWith("now://") && !c.IsStart) ic = Pages.Glyph(c.Url); else if (!c.IsStart) ic = Ic.Page;
            string rk = mk?.Text ?? ""; int rw = mk != null ? G.W(rk, F(12, true)) + D(8) : 0; if (_pill.Right - _lock.Right - rw < D(130)) rw = 0; _risk = new Rectangle(_lock.X, _lock.Y, _lock.Width + rw, _lock.Height); if (_hotB == "lock") G.Fill(g, s.Hover, Rectangle.Inflate(_risk, 0, -D(3)), D(5)); G.Icon(g, ic, 12 * K, _lock, col); if (rw > 0) G.Text(g, rk, F(12, true), new Rectangle(_lock.Right, _lock.Y, rw, _lock.Height), mk.Color); Name(c, out string a, out string dm, out string z); var f = F(13.5); var fb = c.IsStart ? f : F(13.5, true); int x = _lock.Right + rw + D(3), right = _pill.Right - D(10); if (c.Blocked > 0) { string n = c.Blocked > 999 ? "999+" : c.Blocked.ToString(); int w = G.W(n, F(11.5)) + D(4); G.Text(g, n, F(11.5), new Rectangle(right - w, _pill.Y, w, _pill.Height), s.Sub, G.Mid); right -= w + D(6); }
            // 등록 도메인은 언제나 보이게: 모자라면 앞부분을 줄이고, 그래도 모자라면 도메인의 뒤쪽을 남김
            int wd = Math.Min(G.W0(dm, fb) + D(1), right - x), wa = G.W0(a, f); if (wa > 0) { int w = Math.Min(wa + D(1), right - x - wd); if (w > D(14)) { G.Text(g, a, f, new Rectangle(x, _pill.Y, w, _pill.Height), s.Sub); x += w; } } if (Urls.IsWeb(c.Url) && G.W0(dm, fb) > wd + D(1)) { string q = dm; while (q.Length > 4 && G.W0("…" + q, fb) > wd) q = q.Substring(1); dm = "…" + q; } G.Text(g, dm, fb, new Rectangle(x, _pill.Y, wd, _pill.Height), c.IsStart ? s.Sub : s.Text); x += wd; if (z.Length > 0 && right - x > D(16)) G.Text(g, z, f, new Rectangle(x, _pill.Y, right - x, _pill.Height), s.Sub);
            if (c.Loading) { float w = _pill.Width - D(8), k = 1 - (1 - _ang) * (1 - _ang); G.Fill(g, s.Accent, new RectangleF(_pill.X + D(4) + w * Math.Max(0, k - .35f), _pill.Bottom - D(2.5), w * (k - Math.Max(0, k - .35f)), D(2)), D(1)); }
        }

        // ── 누르기 ──
        Item At(Point p) => _l.FirstOrDefault(i => { var r = i.R; if (Vert) r.Inflate(D(1), D(1)); else r.Inflate(D(1), D(8)); return r.Contains(p); });
        public Point InfoAt => Pop(_pill);
        string Part(Point p) { if (_pill.Contains(p)) return _back.Contains(p) ? "back" : _fwd.Contains(p) ? "fwd" : _rel.Contains(p) ? "reload" : _home.Contains(p) ? "home" : _lock.Contains(p) || _risk.Contains(p) && _w.Cur?.Mark != null ? "lock" : "addr"; return _b.Where(x => x.r.Contains(p)).Select(x => x.id).FirstOrDefault(); }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x84 && !_w.FullView && !Slim) { var p = PointToClient(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF))); bool edge = _w.WindowState == FormWindowState.Normal && (AtTop || Vert ? p.Y < D(3) : p.Y > Height - D(3)); if (p.X >= Width - _w.CapW * 3 && (!Vert || p.Y < D(36)) || edge || Vert && !_grip && !Capture && p.Y < D(36) || (At(p) == null && Part(p) == null && !Grip.Contains(p))) { m.Result = (IntPtr)(-1); return; } } base.WndProc(ref m); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e); _in = true; if (Slim) { Reveal(); return; } if (_grip) { int x0 = _w.PointToClient(PointToScreen(e.Location)).X; _w.DockWidth(Side == "left" ? x0 : _w.ClientSize.Width - x0); return; } if (_press) { int dx = e.X - _dn.X, dy = e.Y - _dn.Y; if (!Quick.On && dx * dx + dy * dy > D(14) * D(14)) { _hold.Stop(); Quick.Open(PointToScreen(Mid(_pill)), false, false); } if (Quick.On) Quick.Aim(dx, dy); return; }
            if (_down != null && _down.Kind == Kd.Tab) { if (!_drag && Math.Abs(e.X - _dn.X) + Math.Abs(e.Y - _dn.Y) > D(10)) { _drag = true; _w.Hint(null, Point.Empty); } if (_drag) { DragTo(e.Location); return; } }
            var i = At(e.Location); string b = i != null ? null : Part(e.Location); bool x = i != null && i.Kind == Kd.Tab && i.R.Width > D(74) && XR(i).Contains(e.Location); if (i == _hot && b == _hotB && x == _x) { if (i == null && b == null && Vert) Cursor = Grip.Contains(e.Location) ? Cursors.SizeWE : Cursors.Default; return; } _hot = i; _hotB = b; _x = x; Cursor = i != null || b != null ? Cursors.Hand : Grip.Contains(e.Location) ? Cursors.SizeWE : Cursors.Default; Invalidate(); string tip = null; Rectangle at = Rectangle.Empty;
            if (i != null) { at = i.R; tip = Tip(i); } else if (b != null) { at = b == "back" ? _back : b == "fwd" ? _fwd : b == "reload" ? _rel : b == "home" ? _home : b == "lock" || b == "addr" ? _lock : _b.First(q => q.id == b).r; tip = b == "back" ? Actions.Tip("back") : b == "fwd" ? Actions.Tip("forward") : b == "reload" ? _w.Cur?.Loading == true ? Actions.Tip("stop") : Actions.Tip("reload") : b == "home" ? Actions.Tip("home") : b == "lock" ? _w.Cur?.Mark?.Hint ?? Tr("사이트 정보와 차단") : b == "addr" ? null : b == "mem" ? MemTip() : Tr(b == "menu" ? "메뉴" : b == "audio" ? "소리 나는 탭으로" : b == "downloads" ? "내려받기" : b == "game" ? "게임 모드" : b == "side" ? "옆 칸 닫기" : "비공개 창"); } _w.Hint(tip, tip == null ? Point.Empty : PointToScreen(new Point(at.X, Vert ? at.Bottom + D(4) : Height)));
        }
        string Tip(Item i) { if (i.Kind == Kd.New) return Actions.Tip("newtab"); if (i.Kind == Kd.Rest) return I18n.F("탭 {0}개 더 보기", i.N); var t = i.T; return t.BarTitle + "\n" + Urls.Pretty(t.Url) + (t.Mark != null ? "\n" + t.Mark.Text : "") + (t.State == TabState.Asleep ? "\n" + Tr("쉬는 탭 · 누르면 바로 이어집니다") : t.State == TabState.Off && !t.IsStart ? "\n" + Tr("쉬는 탭 · 누르면 다시 읽습니다") : ""); }
        public static string MemTip() => I18n.F("메모리 사용량 {0} · CPU {1}%", MemText, Procs.TotalCpu.ToString("0")) + (Governor.Last.Length > 0 ? "\n" + Governor.Last : "");
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _in = false; if (Hides && _open && !_away.Enabled) _away.Start(); if (_hot == null && _hotB == null) return; _hot = null; _hotB = null; _w.Hint(null, Point.Empty); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _w.Hint(null, Point.Empty); _dn = e.Location; if (Quick.On) { Quick.Shut(false); return; } if (Slim) { Reveal(3000); return; } if (e.Button != MouseButtons.Left) return; if (Grip.Contains(e.Location) && At(e.Location) == null && Part(e.Location) == null) { _grip = true; return; } _down = At(e.Location); _downB = _down != null ? null : Part(e.Location); if (_downB == "addr") { _press = true; _hold.Stop(); _hold.Start(); } Invalidate(); }
        // 다른 창이 마우스를 가져가면(메뉴 · 창 전환) 떼는 소식이 오지 않으므로 여기서 처음 상태로
        protected override void OnMouseCaptureChanged(EventArgs e) { base.OnMouseCaptureChanged(e); if (Capture) return; _hold.Stop(); BeginInvoke((Action)(() => { if (Capture || MouseButtons != MouseButtons.None || App.Quiet) return; _press = _drag = _grip = false; _down = null; _downB = null; _drop = null; _w.DropZone(null); Invalidate(); })); }
        Point Pop(Rectangle r) { if (Vert) { Menu.Up = r.Y > Height / 2; return PointToScreen(new Point(r.X, Menu.Up ? r.Y : r.Bottom)); } Menu.Up = !AtTop; return PointToScreen(new Point(r.X, AtTop ? Height : 0)); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); _hold.Stop(); if (_grip) { _grip = false; _w.SaveDockWidth(); return; } if (_press) { _press = false; _downB = null; if (Quick.On) { if (Quick.At < 0) { Quick.Shut(false); Quick.Open(PointToScreen(Mid(_pill)), true, true); } else Quick.Shut(true); return; } _w.EditAddress(); return; }
            var d = _down; string db = _downB; _down = null; _downB = null; if (_drag) { _drag = false; if (d?.T != null && _w.Tabs.Contains(d.T)) Drop(d.T, e.Location); else _w.DropZone(null); _drop = null; Invalidate(); return; } if (_w.Cur == null) return; var i = At(e.Location); string b = i != null ? null : Part(e.Location);
            if (e.Button == MouseButtons.Right) { if (b == "back" || b == "fwd") _w.HistoryMenu(b == "back", Pop(b == "back" ? _back : _fwd)); else if (b == "addr" || b == "lock") Quick.Open(PointToScreen(Mid(_pill)), true, true); else if (i?.Kind == Kd.Tab) { var q = PointToClient(Pop(i.R)); _w.TabMenu(i.T, this, q); } else if (i?.Kind == Kd.New) { var q = PointToClient(Pop(i.R)); _w.NewMenu(this, q); } return; }
            if (e.Button == MouseButtons.Middle) { if (i?.Kind == Kd.Tab) _w.ClosePicked(i.T); else if (b == "reload" && b == db) _w.Duplicate(_w.Cur, false); else if (b == "home" && b == db) _w.Open(Opts.Str("home.url").Length > 0 ? Opts.Str("home.url") : Tab.Start, null, false); return; } if (e.Button != MouseButtons.Left) return;
            if (i != null) { if (d == null || d.Kind != i.Kind || d.T != i.T || i.T != null && !_w.Tabs.Contains(i.T)) return; if (i.Kind == Kd.New) _w.NewTab(); else if (i.Kind == Kd.Rest) _w.ShowOverview(true); else if (_x) _w.ClosePicked(i.T); else if (_w.PickClick(i.T, _w.VisibleTabs())) { } else if (_w.Picked > 1) { _w.Unpick(); _w.PickFrom(i.T); if (!i.Cur) _w.Select(i.T); } else if (i.Cur) _w.ShowOverview(true); else _w.Select(i.T); return; } if (b == null || b != db) return;
            switch (b) { case "back": _w.Cur.Back(); break; case "fwd": _w.Cur.Forward(); break; case "reload": if (_w.Cur.Loading) _w.Cur.Stop(); else if (!_w.Cur.IsStart) Actions.Run(_w, (ModifierKeys & Keys.Control) != 0 ? "hardreload" : "reload"); break; case "lock": if (!_w.Cur.IsStart) _w.SiteMenu(Pop(_pill)); else _w.EditAddress(); break; case "menu": _w.MainMenu(Pop(_b.First(q => q.id == "menu").r)); break; case "mem": if (_w.Side.Visible && _w.Side.Page == "tasks") _w.ToggleSide(null); else _w.ToggleSide("tasks", true); break; case "audio": { var t = _w.Tabs.FirstOrDefault(q => q.Audible && !q.Muted); if (t != null) _w.Select(t); break; } case "side": _w.ToggleSide(null); break; case "private": break; default: Actions.Run(_w, b); break; }
        }
        int _acc; protected override void OnMouseWheel(MouseEventArgs e) { base.OnMouseWheel(e); _acc += e.Delta; if (Math.Abs(_acc) < 120) return; int d = _acc < 0 ? 1 : -1; _acc = 0; _w.Cycle(d, false); }

        // ── 끌기: 막대 안 = 순서, 페이지 가장자리 = 분할, 창 밖 = 새 창 ──
        /// <summary>끄는 탭이 놓일 자리를 정하고 표시. null 이면 표시를 지움</summary>
        public void Aim(Point? at) { var o = _drop; bool a = _dropAfter; _drop = null; if (at != null) { var p = at.Value; long Far(Item i) { long dx = Mid(i.R).X - p.X, dy = Mid(i.R).Y - p.Y; return Vert ? dy * dy * 4 + (i.T.Pinned ? dx * dx : 0) : Math.Abs(dx); } _drop = _l.Where(i => i.Kind == Kd.Tab).OrderBy(Far).FirstOrDefault(); if (_drop != null) _dropAfter = Vert && !_drop.T.Pinned ? p.Y > Mid(_drop.R).Y : p.X > Mid(_drop.R).X; } if (o != _drop || a != _dropAfter) Invalidate(); }
        /// <summary>표시한 자리의 앞 · 뒤 탭</summary>
        (Tab before, Tab after) Slot(Tab t) { if (_drop?.T == null || !_w.Tabs.Contains(_drop.T)) return (null, null); var v = _w.VisibleTabs(); int i = v.IndexOf(_drop.T); return (_dropAfter ? v.Skip(i + 1).FirstOrDefault(x => x != t) : _drop.T, _dropAfter ? _drop.T : v.Take(i).LastOrDefault(x => x != t)); }
        BrowserForm Other(Point sc) => _w.RectangleToScreen(_w.ClientRectangle).Contains(sc) ? null : App.Windows.FirstOrDefault(x => x != _w && !x.Small && x.Visible && x.WindowState != FormWindowState.Minimized && x.Compact && x.Bounds.Contains(sc)); BrowserForm _over;
        void DragTo(Point p) { var sc = PointToScreen(p); var to = ClientRectangle.Contains(p) ? null : Other(sc); if (_over != null && _over != to) { if (!_over.IsDisposed) _over.Deck.Aim(null); } _over = to; Aim(null); if (to != null) { _w.DropZone(null); var q0 = to.Deck.PointToClient(sc); if (to.Deck.Visible && to.Deck.ClientRectangle.Contains(q0)) { if (to.Deck.Slim) to.Deck.Reveal(3000); to.Deck.Aim(q0); } else to.Deck.Aim(null); } else if (ClientRectangle.Contains(p)) { Aim(p); _w.DropZone(null); } else { var q = _w.PointToClient(PointToScreen(p)); _w.DropZone(_w.StageRect.Contains(q) ? (Point?)q : null); } Invalidate(); }
        void Drop(Tab t, Point p)
        {
            var sc = PointToScreen(p); var to = ClientRectangle.Contains(p) ? null : Other(sc); if (_over != null && _over != to && !_over.IsDisposed) _over.Deck.Aim(null); _over = null; if (to != null)
            {
                _w.DropZone(null); var (bf, af) = to.Deck.Slot(t); to.Deck.Aim(null); if (to.Private != _w.Private || to.Profile != _w.Profile) { _w.Toast(Tr("비공개 창이나 다른 프로필의 창으로는 옮길 수 없습니다")); return; }
                to.TakeOver(t, to.Tabs.Count); if (bf != null || af != null) to.MoveTabs(new List<Tab> { t }, bf, af); to.Select(t); to.Front(); return;
            }
            var q = _w.PointToClient(sc); int z = _w.StageRect.Contains(q) ? _w.ZoneAt(q) : 0; _w.DropZone(null); if (ClientRectangle.Contains(p)) { if (_drop?.T == null || _drop.T == t || !_w.Tabs.Contains(_drop.T)) return; var (before, after) = Slot(t); _w.MoveTabs(new List<Tab> { t }, before, after); return; }
            if (z != 0) { var c = _w.Cur; if (c == t) { c = _w.VisibleTabs().Where(x => x != t).OrderByDescending(x => x.Seen).FirstOrDefault(); if (c == null) return; } _w.SplitWith(c, t, z == 3 || z == 4); return; }
            if (!_w.RectangleToScreen(_w.ClientRectangle).Contains(sc)) { if (_w.Tabs.Count == 1) _w.Location = new Point(_w.Left + sc.X - PointToScreen(_dn).X, _w.Top + sc.Y - PointToScreen(_dn).Y); else _w.TearOff(new List<Tab> { t }, sc); }
        }
        /// <summary>시험: 지금 보이는 것의 자리</summary>
        public List<object> Map() { if (Slim) return new List<object>(); var l = _l.Select(i => (object)MiniJson.O("k", i.Kind.ToString(), "t", i.T?.BarTitle ?? "", "x", (double)Mid(i.R).X, "y", (double)Mid(i.R).Y, "w", (double)i.R.Width, "cur", i.Cur, "n", (double)i.N)).ToList(); foreach (var (k, r) in new[] { ("Addr", new Rectangle(_lock.Right, _pill.Y, _pill.Right - _lock.Right, _pill.Height)), ("Lock", _lock), ("Back", _back), ("Fwd", _fwd), ("Reload", _rel), ("Home", _home) }) if (!r.IsEmpty) l.Add(MiniJson.O("k", k, "x", (double)Mid(r).X, "y", (double)Mid(r).Y, "w", (double)r.Width)); l.AddRange(_b.Select(b => (object)MiniJson.O("k", "Btn", "t", b.id, "x", (double)Mid(b.r).X, "y", (double)Mid(b.r).Y))); return l; }
    }
}
