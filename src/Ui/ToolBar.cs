// 도구 막대: 단추(설정에서 고르고 순서를 바꿀 수 있음) + 주소 상자 + 추천 목록 · 북마크 막대 · 한 줄 안내
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class ToolBar : Ctl
    {
        readonly BrowserForm _w; public readonly AddressBox Addr; sealed class Btn { public string Id; public Rectangle R; } readonly List<Btn> _b = new List<Btn>(); Btn _hot, _down;
        public ToolBar(BrowserForm w) { _w = w; Addr = new AddressBox(w); Controls.Add(Addr); }
        public bool IsCaption => _w.TabsPos != "top";
        public void Relayout()
        {
            string hot = _hot?.Id, down = _down?.Id; _b.Clear(); int bw = D(S.Density == "compact" ? 30 : S.Density == "roomy" ? 44 : 34), gap = D(2), x = D(6), h = Height, by = (h - Math.Min(bw, h - D(4))) / 2, bh = Math.Min(bw, h - D(4)); var left = Opts.Words("toolbar.left").Where(Actions.Has).ToList(); if (Opts.On("home.show") && !left.Contains("home")) left.Add("home"); else if (!Opts.On("home.show")) left.Remove("home"); var right = Opts.Words("toolbar.right").Where(Actions.Has).ToList(); if (!right.Contains("menu")) right.Add("menu");
            if (_w.Private) right.Insert(Math.Max(0, right.Count - 1), "privatechip"); else if (Profile.All.Count > 1) right.Insert(Math.Max(0, right.Count - 1), "profile"); if (GameMode.Active) right.Insert(0, "game"); if (Downloads.Active > 0 && !right.Contains("downloads")) right.Insert(0, "downloads");
            int rgt = Width - D(6) - (IsCaption && !_w.FullView ? _w.CapW * 3 + D(6) : 0); while (right.Count > 1 && rgt - right.Count * (bw + gap) - left.Count * (bw + gap) < D(180)) right.RemoveAt(0);
            foreach (var id in left) { _b.Add(new Btn { Id = id, R = new Rectangle(x, by, bw, bh) }); x += bw + gap; } int rx = rgt; foreach (var id in Enumerable.Reverse(right)) { rx -= bw; _b.Add(new Btn { Id = id, R = new Rectangle(rx, by, bw, bh) }); rx -= gap; } x += D(4); rx -= D(4); int ah = Math.Min(h - D(8), D(S.Density == "roomy" ? 40 : 32)), aw = Math.Max(D(60), rx - x); if (S.Claude && aw > D(760)) { x += (aw - D(760)) / 2; aw = D(760); } Addr.Bounds = new Rectangle(x, (h - ah) / 2, aw, ah); _hot = hot == null ? null : _b.FirstOrDefault(b => b.Id == hot); _down = down == null ? null : _b.FirstOrDefault(b => b.Id == down); Invalidate();   // 단추를 새로 만들어도 누르던 것 · 밝혀 둔 것은 그대로
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Relayout(); }
        public Rectangle RectOf(string id) => _b.FirstOrDefault(x => x.Id == id)?.R ?? Rectangle.Empty;
        public Point Below(string id) { var r = RectOf(id); return PointToScreen(new Point(r.IsEmpty ? Width - D(300) : r.X, Height)); }
        public override void SkinChanged() { Relayout(); base.SkinChanged(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Window); using (var pen = new Pen(s.Line)) g.DrawLine(pen, 0, Height - 1, Width, Height - 1); var t = _w.Cur; foreach (var b in _b)
            {
                string id = b.Id, ic = Actions.IconOf(id); Color c = s.Text; bool on = true; string badge = null; switch (id) { case "back": on = t != null && t.CanBack; break; case "forward": on = t != null && t.CanNext; break; case "reload": if (t != null && t.Loading) ic = Ic.Stop; on = t != null && !t.IsStart; break; case "star": if (t != null && t.Marked) { ic = Ic.StarOn; c = s.Accent; } on = t != null && Bookmarks.Safe(t.Url) && !t.IsStart; break; case "shield": on = t != null && Urls.IsWeb(t.Url); if (on && !t.Profile.Sites.Shield(t.Site)) c = s.Sub; else if (on) { c = s.Accent; if (t.Blocked > 0) badge = t.Blocked > 999 ? "1k" : t.Blocked.ToString(); } break; case "downloads": if (Downloads.Active > 0) { c = s.Accent; var r = b.R; r.Inflate(-D(4), -D(4)); using (var p1 = new Pen(s.Line, D(2))) g.DrawEllipse(p1, r); using (var p2 = new Pen(s.Accent, D(2))) g.DrawArc(p2, r, -90, (float)(360 * Math.Max(0.03, Downloads.Progress))); } break; case "side": if (_w.SideOpen) c = s.Accent; break; case "game": c = s.Good; break; case "privatechip": c = Color.FromArgb(140, 95, 210); break; case "mute": if (t != null && t.Muted) ic = Ic.Mute; break; }
                if (_down == b) G.Fill(g, s.Press, b.R, D(Math.Min(10, s.Radius))); else if (_hot == b && on) G.Fill(g, s.Claude ? s.Surface2 : s.HoverW, b.R, D(Math.Min(10, s.Radius))); if (id == "profile") { var r = new Rectangle(b.R.X + (b.R.Width - D(22)) / 2, b.R.Y + (b.R.Height - D(22)) / 2, D(22), D(22)); G.Fill(g, _w.Profile.Color, r, D(11)); G.Text(g, _w.Profile.Shown.Substring(0, 1).ToUpper(), F(11, true), r, Color.White, G.Mid); continue; }
                G.Icon(g, ic, (id == "downloads" && Downloads.Active > 0 ? 11 : 15) * K, b.R, on ? c : Skin.Mix(c, s.Window, 0.65)); if (badge != null) { var f = F(9, true); int bw = Math.Max(D(14), G.W(badge, f) + D(6)); var r = new Rectangle(b.R.Right - bw + D(1), b.R.Bottom - D(14), bw, D(13)); G.Fill(g, s.Accent, r, D(6)); G.Text(g, badge, f, r, s.OnAccent, G.Mid); }
            }
            if (IsCaption) _w.PaintCaps(g, BackColor);
        }
        Btn At(Point p) => _b.FirstOrDefault(b => b.R.Contains(p));
        protected override void WndProc(ref Message m) { if (m.Msg == 0x84 && IsCaption && !_w.FullView) { var p = PointToClient(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF))); if (p.X >= Width - _w.CapW * 3 || (p.Y < D(4) && _w.WindowState == FormWindowState.Normal) || At(p) == null) { m.Result = (IntPtr)(-1); return; } } base.WndProc(ref m); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); var b = At(e.Location); if (b != _hot) { _hot = b; Invalidate(); _w.Hint(b == null ? null : Actions.Tip(b.Id), b == null ? Point.Empty : PointToScreen(new Point(b.R.X, Height))); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = _down = null; _w.Hint(null, Point.Empty); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _w.Hint(null, Point.Empty); if (e.Button == MouseButtons.Left) { _down = At(e.Location); Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); var b = At(e.Location); bool ok = b != null && b == _down; _down = null; Invalidate(); if (e.Button == MouseButtons.Right) { if (b != null && (b.Id == "back" || b.Id == "forward")) _w.HistoryMenu(b.Id == "back", PointToScreen(new Point(b.R.X, Height))); else _w.BarMenu(this, e.Location); return; }
            if (e.Button == MouseButtons.Middle && b != null) { if (b.Id == "reload") _w.Duplicate(_w.Cur, false); else if (b.Id == "home") _w.Open(Opts.Str("home.url").Length > 0 ? Opts.Str("home.url") : Tab.Start, null, false); return; } if (!ok) return; if (b.Id == "reload" && _w.Cur != null && _w.Cur.Loading) { _w.Cur.Stop(); return; } Actions.Run(_w, b.Id);
        }
    }

    /// <summary>주소 상자: 평소에는 보기 좋은 주소, 누르면 고칠 수 있는 전체 주소</summary>
    public sealed class AddressBox : Ctl
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessageW(IntPtr h, int m, IntPtr w, string l);
        readonly BrowserForm _w; public readonly TypeBox Box = new TypeBox { BorderStyle = BorderStyle.None, Visible = false }; readonly SuggestList _sug; bool _set, _hotL, _hotR; string _typed = ""; CancellationTokenSource _cts; readonly System.Windows.Forms.Timer _t = new System.Windows.Forms.Timer { Interval = 130 }; bool _del;
        public bool Editing => Box.Visible;
        public AddressBox(BrowserForm w)
        {
            _w = w; Controls.Add(Half.Start(Box)); _sug = new SuggestList(w, this); Box.Ask = s => Suggest.Best(_w, s); Box.TextChanged += (s, e) => { if (_set) return; _typed = Box.Typed; _sug.Local(Urls.Half(_typed), Box.Take); _t.Stop(); _t.Start(); }; _t.Tick += (s, e) => { _t.Stop(); if (Opts.On("search.suggest") && !Suggest.Hidden(_w)) _ = Remote2(Urls.Half(_typed)); };
            Box.LostFocus += (s, e) => { if (!_sug.Pressing) End(false); }; Box.KeyDown += Key; Box.AccessibleName = Tr("주소와 검색"); Cursor = Cursors.IBeam;
        }
        public SuggestList Rows => _sug;
        public void Begin(string text = null, bool select = true)
        {
            var t = _w.Cur; _set = true; Box.Text = text ?? (t == null || t.IsStart ? "" : Own.Show(t.AddrUrl)); _set = false; _typed = Box.Text; Fit(); Box.Visible = true; Box.Focus(); if (select) Box.SelectAll(); else Box.SelectionStart = Box.TextLength; Invalidate(); if (text != null && text.Length > 0) _sug.Local(text); else _sug.Local("");
        }
        public void End(bool back) { if (!Box.Visible) return; _t.Stop(); _cts?.Cancel(); _sug.Hide(); if (back) _w.FocusPage(); _w.Unfocus(Box); Box.Visible = false; Invalidate(); }
        void Fit() { Box.Font = F(13.5); Box.BackColor = S.Dark || S.Claude ? S.Surface : Color.White; Box.ForeColor = S.Text; int h = Box.PreferredHeight; Box.Bounds = new Rectangle(D(36), (Height - h) / 2, Math.Max(10, Width - D(36) - D(14)), h); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Fit(); if (_sug.Visible) _sug.Place(); }
        public override void SkinChanged() { Fit(); base.SkinChanged(); }
        void Key(object o, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Down: _sug.Step(1); e.Handled = e.SuppressKeyPress = true; break; case Keys.Up: _sug.Step(-1); e.Handled = e.SuppressKeyPress = true; break; case Keys.Tab when _sug.Visible: _sug.Step(e.Shift ? -1 : 1); e.Handled = e.SuppressKeyPress = true; break;
                case Keys.Escape: e.Handled = e.SuppressKeyPress = true; if (_sug.Visible && _sug.At >= 0) { _sug.Hide(); Put(_typed); } else End(true); break; case Keys.Delete when e.Shift && (_sug.At >= 0 && Box.SelectionLength == 0 || Box.Take != null): _sug.Forget(_sug.At >= 0 ? _sug.At : 0); e.Handled = e.SuppressKeyPress = true; break; case Keys.Apps when _sug.At >= 0: _sug.Menu(_sug.At); e.Handled = e.SuppressKeyPress = true; break;
                case Keys.Enter: { e.Handled = e.SuppressKeyPress = true; if (_sug.At >= 0) { _sug.Accept(e.Alt, e.Shift); break; } if (Box.Take is Habit h && !e.Control) { Send(Suggest.UrlOf(h), e.Alt, e.Shift); break; } string s = Urls.Half(Box.Typed).Trim(); if (s.Length == 0) { End(true); break; } if (e.Control && s.IndexOf('.') < 0 && s.IndexOf(' ') < 0) s = "www." + s + ".com"; Send(Resolve(s), e.Alt, e.Shift); break; }
            }
        }
        public string Resolve(string s) { s = Urls.Half(s); var m = _w.Profile.Marks.All.FirstOrDefault(x => x.Word.Length > 0 && x.Url != null && (x.Word == s || (x.Url.Contains("%s") && s.StartsWith(x.Word + " ")))); if (m != null) return m.Url.Contains("%s") ? m.Url.Replace("%s", Uri.EscapeDataString(s.Length > m.Word.Length ? s.Substring(m.Word.Length + 1) : "")) : m.Url; if (Search.ByWord(s, out _) != null) return Search.UrlFor(s); return Urls.FromInput(s) ?? Search.UrlFor(s); }
        public void Send(string url, bool newTab, bool newWin) { End(false); if (newWin) { var w = App.NewWindow(_w.Profile, _w.Private); w.Open(url, null, true); } else if (newTab) _w.Open(url, null, true); else { _w.Cur.Go(url, true); } _w.FocusAfterKey(); }
        public void Put(string s) { _set = true; Box.Text = s; Box.SelectionStart = s.Length; _set = false; }
        static HttpClient _http;
        /// <summary>검색어 추천 (켰을 때만): 고른 검색 엔진에 입력한 글자를 보냄</summary>
        async Task Remote2(string q)
        {
            if (q.Trim().Length < 2 || Urls.FromInput(q) != null) return; string id = Search.Default().Id, u = id == "naver" ? "https://ac.search.naver.com/nx/ac?con=0&frm=nv&ans=2&r_format=json&r_enc=UTF-8&r_unicode=0&t_koreng=1&q_enc=UTF-8&st=100&q=" : id == "duck" ? "https://duckduckgo.com/ac/?type=list&q=" : id == "bing" ? "https://api.bing.com/osjson.aspx?query=" : id == "brave" ? "https://search.brave.com/api/suggest?q=" : id == "google" || id == "youtube" ? "https://suggestqueries.google.com/complete/search?client=firefox&ie=utf-8&oe=utf-8&q=" : null; if (u == null) return; _cts?.Cancel(); var c = _cts = new CancellationTokenSource(3000);
            try { if (_http == null) { _http = new HttpClient(new HttpClientHandler { UseCookies = false, AllowAutoRedirect = false }); _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0"); } var r = await _http.GetAsync(u + Uri.EscapeDataString(q), c.Token); var b = await r.Content.ReadAsByteArrayAsync(); if (b.Length > 200000) return; var j = MiniJson.Parse(System.Text.Encoding.UTF8.GetString(b)); List<string> l; if (id == "naver") l = (MiniJson.Obj(j).L("items").FirstOrDefault() as List<object> ?? new List<object>()).OfType<List<object>>().Select(x => x.FirstOrDefault() as string).Where(x => x != null).ToList(); else l = ((MiniJson.Arr(j) ?? new List<object>()).ElementAtOrDefault(1) as List<object> ?? new List<object>()).OfType<string>().ToList(); if (!c.IsCancellationRequested && Editing && _typed == q) _sug.Remote(l.Take(5).ToList()); } catch { }
        }
        /// <summary>위험을 알고 연 페이지: 자물쇠 자리 옆에 글로도 알림 (칸이 좁으면 그림만)</summary>
        int RiskW => !Editing && _w.Cur?.Mark != null && Width > D(230) ? G.W(_w.Cur.Mark.Text, F(12.5, true)) + D(8) : 0;
        Rectangle Info => new Rectangle(D(3), D(3), D(30) + RiskW, Height - D(6)); 
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Window); int rad = s.Claude ? 0 : D(Math.Min(8, s.Radius)); Color bg = s.Surface; if (s.Claude) { G.Fill(g, s.Surface, ClientRectangle, D(6)); G.Fill(g, Editing ? s.Accent : s.Ctl, new RectangleF(D(2), Height - D(Editing ? 2 : 1), Width - D(4), D(Editing ? 2 : 1)), 0); } else { G.Fill(g, bg, ClientRectangle, rad); G.Box(g, Editing ? s.Accent : s.Ctl, ClientRectangle, rad, Editing ? D(2) : 1); }
            var t = _w.Cur; string ic = Ic.Find; Color c = s.Sub; if (Editing || t == null || t.IsStart) ic = Ic.Find; else if (t.Aim.Length > 0) ic = Ic.Globe; else if (t.Mark is RiskMark mk) { ic = mk.Icon; c = mk.Color; } else if (t.Url.StartsWith("https://")) { bool bad = t.Unsafe != null || t.Notice?.Danger == true || t.CertError.Length > 0 && t.Error.Length > 0; ic = bad ? Ic.Warn : Ic.Lock; if (bad) c = s.Danger; } else if (t.Url.StartsWith("http://")) { bool loc = Urls.IsLocal(Urls.Host(t.Url)); ic = loc ? Ic.Info : t.Unsafe != null ? Ic.Warn : Ic.Unlock; if (!loc) c = s.Danger; } else if (t.Url.StartsWith("now://")) ic = Pages.Glyph(t.Url); else ic = Ic.Page;
            if (_hotL && !Editing && t != null && !t.IsStart) G.Fill(g, s.Hover, Info, D(6)); int rw = RiskW; G.Icon(g, ic, 13 * K, new Rectangle(D(3), D(3), D(30), Height - D(6)), c); if (Editing) return; if (rw > 0) G.Text(g, t.Mark.Text, F(12.5, true), new Rectangle(D(32), 0, rw, Height), t.Mark.Color); var r = new Rectangle(D(36) + rw, 0, Width - D(46) - rw, Height); var f = F(13.5);
            if (t != null && !Editing) { var chips = new List<(string, Color)>(); if (t.C != null && Math.Abs(t.Zoom - Opts.Num("zoom.def") / 100) > 0.01) chips.Add(((int)Math.Round(t.Zoom * 100) + "%", s.Sub)); if (t.Box.Length > 0 && t.Profile.BoxOf(t.Box) is Box bx) chips.Add((bx.Name, bx.Color)); if (t.Emu != null && t.Emu.Name.Length > 0) chips.Add((t.Emu.Name, s.Accent2)); foreach (var x in chips) { int w = G.W(x.Item1, F(11, true)) + D(14); var cr = new Rectangle(r.Right - w, (Height - D(20)) / 2, w, D(20)); G.Fill(g, Skin.Mix(bg, x.Item2, 0.18), cr, D(10)); G.Text(g, x.Item1, F(11, true), cr, Skin.Mix(x.Item2, s.Text, 0.3), G.Mid); r.Width -= w + D(4); } }
            if (t == null || t.IsStart) { G.Text(g, I18n.F("{0} 검색 또는 주소", Search.Default().Name), f, r, s.Sub); return; }
            string full = Urls.Pretty(t.AddrUrl, Opts.On("url.full")), site = t.Aim.Length > 0 ? Urls.Site(t.Aim) : t.Site; int i = site.Length > 0 ? full.IndexOf(Urls.SafeIdn(site), StringComparison.OrdinalIgnoreCase) : -1; int host = full.IndexOf('/', full.IndexOf("://") >= 0 ? full.IndexOf("://") + 3 : 0); if (i < 0 || (host >= 0 && i > host) || !Urls.IsWeb(t.Url)) { G.Text(g, full, f, r, s.Text); return; }
            // 등록 도메인만 진하게: 가짜 주소를 알아보기 쉽게
            string a = full.Substring(0, i), b = full.Substring(i, Urls.SafeIdn(site).Length), z = full.Substring(i + b.Length); int x0 = r.X; foreach (var p in new[] { (a, s.Sub), (b, s.Text), (z, s.Sub) }) { if (p.Item1.Length == 0) continue; int w = G.W0(p.Item1, f); var pr = new Rectangle(x0, 0, Math.Min(w + D(1), r.Right - x0), Height); if (pr.Width <= 0) break; G.Text(g, p.Item1, f, pr, p.Item2); x0 += w; }
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); bool l = Info.Contains(e.Location); if (l != _hotL) { _hotL = l; Cursor = l ? Cursors.Default : Cursors.IBeam; Invalidate(); var mk = l && !Editing ? _w.Cur?.Mark : null; _w.Hint(mk?.Hint, mk == null ? Point.Empty : PointToScreen(new Point(0, Height + D(2)))); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_hotL) _w.Hint(null, Point.Empty); _hotL = _hotR = false; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (Editing || _w.Cur == null) return; if (e.Button == MouseButtons.Left) { if (Info.Contains(e.Location) && !_w.Cur.IsStart) _w.SiteMenu(PointToScreen(new Point(0, Height))); else Begin(); } else if (e.Button == MouseButtons.Right) _w.AddrMenu(this, e.Location); }
    }

    public sealed class Sug { public string Icon, Text, Sub, Url; public Bitmap Img; public Tab Tab; public Habit H; public bool Search; }
    /// <summary>주소 추천: 열린 탭 · 북마크 · 기록 · 검색. 주소 상자 아래에 겹쳐 뜸 (포커스를 받지 않음)</summary>
    public sealed class SuggestList : Ctl
    {
        readonly BrowserForm _w; readonly AddressBox _a; List<Sug> _l = new List<Sug>(), _rem = new List<Sug>(); public int At = -1; int _hot = -1; public bool Pressing; string _q = "";
        public SuggestList(BrowserForm w, AddressBox a) { _w = w; _a = a; Visible = false; }
        int RowH => D(S.Density == "roomy" ? 46 : 36);
        static Sug Of(BrowserForm w, Habit h) => new Sug { H = h, Icon = Suggest.IconOf(h), Text = Suggest.TextOf(h), Sub = Suggest.SubOf(h), Url = Suggest.UrlOf(h), Img = Suggest.ImgOf(w, h), Search = h.Kind == 'w' };
        public void Place() { if (Parent == null) return; var r = Parent.RectangleToClient(_a.RectangleToScreen(_a.ClientRectangle)); int n = Math.Min(_l.Count, 12), h = n * RowH + D(12); bool up = _w.BarLow; int w = Math.Min(Math.Max(r.Width, D(480)), Parent.ClientSize.Width - D(12)), x = Math.Max(D(6), Math.Min(r.X, Parent.ClientSize.Width - D(6) - w)); h = Math.Min(h, up ? r.Y - D(8) : Parent.ClientSize.Height - r.Bottom - D(8)); Bounds = new Rectangle(x, up ? r.Y - h - D(4) : r.Bottom + D(4), w, h); }   /* 좁은 창에서는 입력 칸보다 넓게 */
        /// <param name="got">입력 칸에 이어 채운 것: 맨 위에 두어 Enter 가 무엇을 할지 보이게</param>
        public void Local(string q, Habit got = null)
        {
            _q = q.Trim(); At = -1; _rem.Clear(); var l = new List<Sug>(); if (_q.Length == 0) foreach (var h in Suggest.Top(_w, 8)) l.Add(Of(_w, h));
            else
            {
                if (got != null) l.Add(Of(_w, got)); string u = Urls.FromInput(_q); if (u != null) l.Add(new Sug { Icon = Ic.Globe, Text = Urls.Pretty(u), Sub = Tr("이 주소로 가기"), Url = u }); var e = Search.ByWord(_q, out var rest); l.Add(new Sug { Icon = Ic.Find, Text = e != null ? rest : _q, Sub = I18n.F("{0} 에서 검색", (e ?? Search.Default()).Name), Url = Search.UrlFor(_q), Search = true }); var seen = new HashSet<string>(l.Select(x => x.Url));
                foreach (var x in NowWeb.Match(_q)) if (seen.Add(x.Url)) l.Add(new Sug { Icon = Ic.Window, Text = NowLine(x), Sub = Urls.Pretty(x.Url), Url = x.Url }); NowWeb.Look();
                if (Opts.On("suggest.tabs")) foreach (var t in _w.Tabs.Where(t => t != _w.Cur && !t.IsStart && (Has(t.ShownTitle) || Has(t.Url))).Take(3)) { if (seen.Add(t.Url)) l.Add(new Sug { Icon = Ic.Tabs, Text = t.ShownTitle, Sub = Tr("열린 탭으로 바꾸기"), Tab = t, Img = t.Icon, Url = t.Url }); }
                foreach (var h in Suggest.Find(_w, _q, 9)) if (seen.Add(Suggest.UrlOf(h))) l.Add(Of(_w, h));
            }
            _l = l.Take(12).ToList(); Pop();
        }
        public static string NowLine(NowSite x) => x.Name + (x.What.Length > 0 ? " · " + x.What : "") + (x.Here ? "" : " · " + x.Device);
        bool Has(string s) => _q.Split(' ').All(w => s.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0);
        public void Remote(List<string> s) { int at = _l.FindIndex(x => x.Search) + 1; _l.RemoveAll(x => _rem.Contains(x)); var hb = _w.Profile.History.Habits; _rem = s.Where(x => x != _q && !hb.IsBarred('w', x) && !_l.Any(y => y.Search && string.Equals(y.Text, x, StringComparison.OrdinalIgnoreCase))).Select(x => new Sug { Icon = Ic.Find, Text = x, Sub = "", Url = Search.Default().For(x), Search = true, H = new Habit { Kind = 'r', Key = x } }).ToList(); if (At < 0) { _l.InsertRange(Math.Min(at, _l.Count), _rem); _l = _l.Take(12).ToList(); Pop(); } }
        void Pop() { if (_l.Count == 0 || !_a.Editing) { Hide(); return; } if (Parent != _w) _w.Controls.Add(this); Place(); Visible = true; BringToFront(); Invalidate(); }
        public new void Hide() { Visible = false; At = -1; _hot = -1; _hotX = false; }
        public void Step(int d) { if (!Visible || _l.Count == 0) { Local(_q); return; } if (Got && At < 0 && d > 0 && _l.Count > 1) At = 0; At = At + d; if (At >= _l.Count) At = -1; if (At < -1) At = _l.Count - 1; _a.Put(At < 0 ? _q : _l[At].Search ? _l[At].Text : _l[At].Url); Invalidate(); }
        public void Accept(bool newTab, bool newWin) { if (At < 0 || At >= _l.Count) return; var s = _l[At]; if (s.Tab != null) { _a.End(false); _w.Select(s.Tab); return; } _a.Send(s.Url, newTab, newWin); }
        void Again() { if (!_a.Editing) return; _a.Put(_q); Local(_q); }
        public void Forget(int i) { if (i >= 0 && i < _l.Count && _l[i].H != null) Suggest.Forget(_w, _l[i].H, Again); }
        public void Menu(int i) { if (i < 0 || i >= _l.Count || _l[i].H == null) return; Suggest.Menu(_w, this, new Point(D(40), Row(i).Bottom), _l[i].H, Again); }
        bool Got => _a.Box.Take != null; bool _hotX; Rectangle Row(int i) => new Rectangle(D(6), D(6) + i * RowH, Width - D(12), RowH); Rectangle X(Rectangle r) => new Rectangle(r.Right - D(34), r.Y, D(34), r.Height);
        int AtP(Point p) { int i = (p.Y - D(6)) / Math.Max(1, RowH); return p.Y < D(6) || i >= _l.Count ? -1 : i; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Surface); G.Box(g, s.Line, new RectangleF(0, 0, Width, Height), 0); for (int i = 0; i < _l.Count; i++) { var x = _l[i]; var r = Row(i); if (i == At || At < 0 && i == 0 && Got) G.Fill(g, s.Marker, r, D(6)); else if (i == _hot) G.Fill(g, s.Hover, r, D(6)); var ir = new Rectangle(r.X + D(10), r.Y + (r.Height - D(16)) / 2, D(16), D(16)); if (x.Img != null) g.DrawImage(x.Img, ir); else G.Icon(g, x.Icon, 14 * K, ir, s.Sub); int rw = r.Width - (x.H != null ? D(34) : D(6)) - D(50), sw = string.IsNullOrEmpty(x.Sub) ? 0 : Math.Min(G.W(x.Sub, F(12)) + D(4), rw * 45 / 100), tw = Math.Min(G.W(x.Text, F(13.5)) + D(4), rw - (sw > 0 ? sw + D(12) : 0)); G.Text(g, x.Text, F(13.5), new Rectangle(ir.Right + D(12), r.Y, tw, r.Height), s.Text); if (sw > 0) G.Text(g, x.Sub, F(12), new Rectangle(ir.Right + D(24) + tw, r.Y, sw, r.Height), x.Tab != null ? s.Accent : s.Sub); if (x.H != null) { var xr = X(r); if (_hotX && i == _hot) G.Fill(g, Skin.Mix(s.Surface, s.Text, 0.14), Rectangle.Inflate(xr, -D(4), -D(5)), D(5)); G.Icon(g, Ic.Stop, 9.5f * K, xr, i == _hot || i == At ? s.Text : s.Sub); } }
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int i = AtP(e.Location); bool x = i >= 0 && _l[i].H != null && X(Row(i)).Contains(e.Location); if (i != _hot || x != _hotX) { _hot = i; if (x != _hotX) _w.Hint(x ? Tr("추천에서 지우기") + "  Shift+Delete" : null, PointToScreen(new Point(Width - D(150), i < 0 ? 0 : Row(i).Bottom))); _hotX = x; Invalidate(); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); if (_hotX) _w.Hint(null, Point.Empty); _hot = -1; _hotX = false; Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); Pressing = true; }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); Pressing = false; int i = AtP(e.Location); if (i < 0) return; if (e.Button == MouseButtons.Right) { if (_l[i].H != null) Suggest.Menu(_w, this, e.Location, _l[i].H, Again); return; } if (_l[i].H != null && X(Row(i)).Contains(e.Location)) { _w.Hint(null, Point.Empty); Forget(i); return; } At = i; Accept(e.Button == MouseButtons.Middle || ModifierKeys == Keys.Control, ModifierKeys == Keys.Shift); }
        public List<object> Map() => _l.Select((x, i) => (object)MiniJson.O("t", x.Text, "s", x.Sub ?? "", "u", x.Url, "k", x.H == null ? "" : x.H.Kind.ToString(), "x", (double)(Row(i).Right - D(17)), "y", (double)(Row(i).Y + RowH / 2))).ToList();
    }

    /// <summary>북마크 막대</summary>
    public sealed class MarkBar : Ctl
    {
        readonly BrowserForm _w; readonly List<(Mark m, Rectangle r)> _c = new List<(Mark, Rectangle)>(); int _hot = -1, _down = -1; Point _p; bool _drag; int _more = int.MaxValue; int _drop = -1; public MarkBar(BrowserForm w) { _w = w; AllowDrop = true; }
        public void Relayout() { _c.Clear(); int x = D(8), h = Height - D(6); _more = int.MaxValue; var l = _w.Profile.Marks.In(Bookmarks.Bar); int i = 0; foreach (var m in l) { int tw = m.Title.Length == 0 ? 0 : Math.Min(D(150), G.W(m.Title, F(12.5))), w = D(28) + (tw > 0 ? tw + D(8) : 0); if (x + w > Width - D(34)) { _more = i; break; } _c.Add((m, new Rectangle(x, D(3), w, h))); x += w + D(2); i++; } Invalidate(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Relayout(); } public override void SkinChanged() { Relayout(); base.SkinChanged(); }
        Rectangle MoreR => new Rectangle(Width - D(32), D(3), D(26), Height - D(6));
        protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Claude ? s.Window : s.Surface); if (_c.Count == 0) G.Text(g, Tr("자주 가는 곳을 별 단추로 넣어 두면 여기 나옵니다"), F(12), new Rectangle(D(14), 0, Width - D(20), Height), s.Sub); for (int i = 0; i < _c.Count; i++) { var (m, r) = _c[i]; if (i == _hot) G.Fill(g, s.Hover, r, D(6)); var ir = new Rectangle(r.X + D(7), r.Y + (r.Height - D(16)) / 2, D(16), D(16)); var im = m.Folder ? null : _w.Profile.Icons.Get(Urls.Host(m.Url)); if (im != null) g.DrawImage(im, ir); else G.Icon(g, m.Folder ? Ic.Folder : Ic.Globe, 13 * K, ir, s.Sub); if (m.Title.Length > 0) G.Text(g, m.Title, F(12.5), new Rectangle(ir.Right + D(6), r.Y, r.Right - ir.Right - D(8), r.Height), s.Text); if (_drag && _drop == i) G.Fill(g, s.Accent, new RectangleF(r.X - D(2), r.Y, D(3), r.Height), 1); } if (_more < int.MaxValue) { if (_hot == -2) G.Fill(g, s.Hover, MoreR, D(6)); G.Icon(g, Ic.ChDown, 10 * K, MoreR, s.Sub); } }
        int At(Point p) { if (_more < int.MaxValue && MoreR.Contains(p)) return -2; for (int i = 0; i < _c.Count; i++) if (_c[i].r.Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int i = At(e.Location); if (_down >= 0 && e.Button == MouseButtons.Left && Math.Abs(e.X - _p.X) > D(8)) { _drag = true; _drop = i >= 0 ? i : e.X > 0 && _c.Count > 0 && e.X > _c[_c.Count - 1].r.Right ? _c.Count : _drop; Invalidate(); return; } if (i != _hot) { _hot = i; Invalidate(); _w.Hint(i >= 0 && _c[i].m.Url != null ? _c[i].m.Title + "\n" + Urls.Pretty(_c[i].m.Url) : null, i >= 0 ? PointToScreen(new Point(_c[i].r.X, Height)) : Point.Empty); } }
        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = -1; _w.Hint(null, Point.Empty); Invalidate(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _p = e.Location; _down = e.Button == MouseButtons.Left ? At(e.Location) : -1; }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e); _w.Hint(null, Point.Empty); int d = _down; _down = -1; if (_drag) { _drag = false; if (d >= 0 && d < _c.Count && _drop >= 0 && _drop != d) _w.Profile.Marks.Move(_c[d].m.Id, Bookmarks.Bar, _drop > d ? _drop - 1 : _drop); Relayout(); return; } int i = At(e.Location); if (i == -2) { _w.MarkMenu(_w.Profile.Marks.In(Bookmarks.Bar).Skip(_more).ToList(), PointToScreen(new Point(MoreR.X, Height))); return; }
            if (i < 0) { if (e.Button == MouseButtons.Right) _w.MarkContext(null, PointToScreen(e.Location)); return; } var m = _c[i].m; if (e.Button == MouseButtons.Right) _w.MarkContext(m, PointToScreen(e.Location)); else if (m.Folder) { if (e.Button == MouseButtons.Middle) _w.OpenAll(m); else _w.MarkMenu(_w.Profile.Marks.In(m.Id), PointToScreen(new Point(_c[i].r.X, Height)), m); } else _w.OpenLink(m.Url, e.Button == MouseButtons.Middle);
        }
        protected override void OnDragEnter(DragEventArgs e) { base.OnDragEnter(e); e.Effect = e.Data.GetDataPresent(DataFormats.UnicodeText) ? DragDropEffects.Link | DragDropEffects.Copy : DragDropEffects.None; }
        protected override void OnDragDrop(DragEventArgs e) { base.OnDragDrop(e); if (e.Data.GetData(DataFormats.UnicodeText) is string s && Urls.IsWeb(s.Trim())) { string u = s.Trim().Split('\n')[0].Trim(); var p = PointToClient(new Point(e.X, e.Y)); int i = At(p); _w.Profile.Marks.Add(Bookmarks.Bar, Urls.Pretty(u), u, i); } }
    }

    /// <summary>한 줄 안내 막대 (권한 · 팝업 · 바깥 프로그램 · 안 끝난 일)</summary>
    public sealed class InfoStrip : Ctl
    {
        readonly BrowserForm _w; List<Bar> _l = new List<Bar>(); readonly List<(Rectangle r, Action a, string t, bool p)> _b = new List<(Rectangle, Action, string, bool)>(); int _hot = -1; public InfoStrip(BrowserForm w) { _w = w; }
        public int Want => _l.Count * D(44); public void Set(List<Bar> l) { _l = l.ToList(); Lay(); }
        void Lay() { _b.Clear(); int y = 0; foreach (var b in _l) { int x = Width - D(10); var cr = new Rectangle(x - D(26), y + D(9), D(26), D(26)); _b.Add((cr, () => _w.Cur?.DropBar(b.Id), null, false)); x = cr.X - D(8); foreach (var q in (b.Buttons ?? new (string, Action, bool)[0]).Reverse()) { int w = G.W(q.text, F(12.5, true)) + D(26); x -= w; _b.Add((new Rectangle(x, y + D(7), w, D(30)), q.act, q.text, q.primary)); x -= D(6); } y += D(44); } Invalidate(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Lay(); }
        protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Claude ? s.Surface : Skin.Mix(s.Surface, s.Accent, s.Dark ? 0.12 : 0.07)); int y = 0; foreach (var b in _l) { G.Icon(g, b.Icon ?? Ic.Info, 15 * K, new Rectangle(D(10), y, D(28), D(44)), s.Accent); int right = _b.Where(z => z.r.Y >= y && z.r.Y < y + D(44)).Select(z => z.r.X).DefaultIfEmpty(Width).Min(); G.Text(g, b.Text, F(13), new Rectangle(D(44), y, Math.Max(0, right - D(52)), D(44)), s.Text); y += D(44); using (var pen = new Pen(s.Line)) g.DrawLine(pen, 0, y - 1, Width, y - 1); } for (int i = 0; i < _b.Count; i++) { var (r, _, t, p) = _b[i]; if (t == null) { if (i == _hot) G.Fill(g, s.Hover, r, D(6)); G.Icon(g, Ic.Stop, 10 * K, r, s.Sub); continue; } int rad = D(Math.Min(10, s.Radius)); if (p) G.Fill(g, i == _hot ? Skin.Mix(s.Accent, s.Text, 0.12) : s.Accent, r, rad); else { G.Fill(g, i == _hot ? s.Hover : s.Surface, r, rad); G.Box(g, s.Ctl, r, rad); } G.Text(g, t, F(12.5, true), r, p ? s.OnAccent : s.Text, G.Mid); } }
        int At(Point p) { for (int i = 0; i < _b.Count; i++) if (_b[i].r.Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int i = At(e.Location); if (i != _hot) { _hot = i; Invalidate(); } } protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = -1; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); int i = At(e.Location); if (i >= 0 && e.Button == MouseButtons.Left) _b[i].a?.Invoke(); }
    }
}
