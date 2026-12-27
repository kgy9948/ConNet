// 입력 칸 하나: 주소 · 검색 · 열린 페이지 · 기록 · 북마크 · 명령을 한 칸에서. Enter 가 무엇을 할지 늘 글로 보여 줌
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class InputBox : Ctl
    {
        sealed class It { public string Group = "", Icon, Text, Sub, Key, Does; public Bitmap Img; public Action<int> Run; public string Url; public Habit H; }   // Run(0 여기 · 1 새 페이지 · 2 나란히)
        readonly BrowserForm _w; public readonly TypeBox Box = new TypeBox { BorderStyle = BorderStyle.None }; List<It> _l = new List<It>(); int _at; bool _set, _picked; bool _hotX; Point _m;
        public InputBox(BrowserForm w)
        {
            _w = w; Visible = false; Controls.Add(Half.Start(Box)); Box.AccessibleName = Tr("주소, 검색, 명령"); Box.Ask = s => Suggest.Best(_w, s); Box.TextChanged += (s, e) => { if (!_set) { _picked = false; Fill(); } }; Box.KeyDown += Key; Box.LostFocus += (s, e) => { if (Visible && !_down) BeginInvoke((Action)(() => { if (Visible && !Box.Focused && !_down) Shut(false); })); };
        }
        public bool Editing => Visible; bool _down; bool Up => !_w.Deck.AtTop && !_w.Deck.Vert; int RowH => D(S.Density == "roomy" ? 44 : S.Density == "compact" ? 32 : 37); int InH => D(50); int FootH => D(26);
        /// <summary>null = 지금 주소를 고른 채로, "" = 빈 칸, 그 밖 = 그 글로 시작</summary>
        public void Open(string text)
        {
            var t = _w.Cur; _set = true; Box.Text = text ?? (t == null || t.IsStart ? "" : t.Url); _set = false; _picked = false; Fit(); Visible = true; BringToFront(); Fill(text == null); Box.Focus(); if (text == null) Box.SelectAll(); else Box.SelectionStart = Box.TextLength;
        }
        public void Shut(bool back) { if (!Visible) return; _w.Unfocus(Box); Visible = false; if (back) _w.FocusAfterKey(); }
        void Fit() { Box.Font = F(15.5); Box.BackColor = S.Surface; Box.ForeColor = S.Text; }
        public override void SkinChanged() { Fit(); base.SkinChanged(); }
        public void Place()
        {
            int n = _l.Count, W = Math.Min(D(720), _w.ClientSize.Width - D(24)), h = InH + (n > 0 ? n * RowH + D(12) + FootH : 0); var ln = _w.Deck.Bounds; bool v = _w.Deck.Vert; int py = ln.Y + _w.Deck.Pill.Y - D(6); h = Math.Min(h, _w.ClientSize.Height - (v ? py : ln.Height) - D(16)); int x = v ? (_w.Deck.Side == "left" ? D(6) : _w.ClientSize.Width - W - D(6)) : (_w.ClientSize.Width - W) / 2, y = v ? py : Up ? ln.Top - h - D(8) : ln.Bottom + D(8); var r = new Rectangle(x, y, W, h); if (Bounds != r) Bounds = r;
            int iy = Up ? h - InH : 0; Box.Bounds = new Rectangle(D(50), iy + (InH - Box.PreferredHeight) / 2, W - D(70), Box.PreferredHeight); Invalidate();
        }
        Rectangle Row(int i) { int y = Up ? Height - InH - D(6) - (i + 1) * RowH : InH + D(6) + i * RowH; return new Rectangle(D(6), y, Width - D(12), RowH); }

        // ── 찾기 ──
        bool Has(string q, string s) => q.Split(' ').All(w => w.Length == 0 || s.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0);
        void Fill(bool fresh = false)
        {
            _fresh = fresh; string raw = Urls.Half(Box.Typed), q = raw.Trim(); var got = fresh ? null : Box.Take; var l = new List<It>(); _at = 0; bool cmd = q.StartsWith(">"), open = q.StartsWith("@"), all = q == ">"; if (cmd || open) q = q.Substring(1).Trim(); Tab c = _w.Cur; bool idle = fresh || q.Length == 0 && !cmd && !open;
            It Go(string url, string text, string sub, string grp, string icon, Bitmap img = null) => new It { Group = grp, Icon = icon, Text = text, Sub = sub, Img = img, Url = url, Does = I18n.F("가기: {0}", Urls.Pretty(url)), Run = m => Send(url, m) };
            It Of(Habit h) { var x = Go(Suggest.UrlOf(h), Suggest.TextOf(h), Suggest.SubOf(h), h.Kind == 'w' ? Tr("찾던 말") : h.Kind == 'b' ? Tr("북마크") : h.Kind == 'p' ? Tr("기록") : Tr("자주 가는 곳"), Suggest.IconOf(h), Suggest.ImgOf(_w, h)); x.H = h; if (h.Kind == 'w') x.Does = I18n.F("검색: {0}", h.Key); return x; }
            Bitmap Ico(string u) => _w.Profile.Icons.Get(Urls.Host(u)); var seen = new HashSet<string>();
            IEnumerable<It> Pages(int n) => App.Windows.Where(z => z.Private == _w.Private).SelectMany(z => z.Tabs).Where(t => t != c && !t.IsStart && (q.Length == 0 || fresh || Has(q, t.ShownTitle + " " + t.Url))).OrderByDescending(t => t.Seen).Take(n).Select(t => new It { Group = Tr("열린 탭"), Icon = TabBar.Glyph(t), Img = t.Icon, Text = t.ShownTitle, Sub = t.State == TabState.Live ? Urls.Pretty(t.Url) : Tr("쉬는 탭") + " · " + Urls.Pretty(t.Url), Url = t.Url, Does = Tr("열린 탭으로 옮기기"), Run = m => { if (m == 2) _w.SplitWith(_w.Cur, t); else { t.Win.Select(t); t.Win.Front(); } } });
            IEnumerable<It> Acts(int n) => Actions.All.Where(a => !a.Hide && (all || Has(q, I18n.T(a.Name) + " " + a.Name + " " + a.Id))).Take(n).Select(a => new It { Group = Tr("할 일"), Icon = a.Icon, Text = I18n.T(a.Name), Key = Keymap.Show(a.Id), Sub = "", Does = I18n.F("하기: {0}", I18n.T(a.Name)), Run = m => Actions.Run(_w, a.Id) });
            if (cmd) l.AddRange(Acts(12)); else if (open) l.AddRange(Pages(12));
            else if (idle)
            {
                l.AddRange(Pages(4)); foreach (var h in Suggest.Top(_w, 7)) if (l.All(x => x.Url != Suggest.UrlOf(h))) l.Add(Of(h)); l.Add(new It { Group = "", Icon = Ic.More, Text = Tr("모든 기능"), Sub = Tr("“>” 로 시작해도 됩니다"), Does = Tr("모든 기능 보기"), Run = m => Open(">") });
            }
            else
            {
                if (got != null) { l.Add(Of(got)); seen.Add(l[0].Url); } string u = Urls.FromInput(q); var word = Search.ByWord(q, out var rest); string res = _w.Bar.Addr.Resolve(q); bool site = u != null || res != (word != null ? Search.UrlFor(q) : Search.UrlFor(q)); if (site && seen.Add(res)) l.Add(Go(res, Urls.Pretty(res), Tr("이 주소로"), "", Ic.Globe, Ico(res)));
                l.Add(new It { Icon = Ic.Find, Text = word != null ? rest : q, Sub = I18n.F("{0} 에서 검색", (word ?? Search.Default()).Name), Does = I18n.F("검색: {0}", word != null ? rest : q), Url = Search.UrlFor(q), Run = m => Send(Search.UrlFor(q), m) }); seen.Add(Search.UrlFor(q));
                foreach (var x in NowWeb.Match(q)) if (seen.Add(x.Url)) l.Add(Go(x.Url, SuggestList.NowLine(x), Urls.Pretty(x.Url), "Now 앱", Ic.Window)); NowWeb.Look();
                foreach (var p in Pages(4)) if (seen.Add(p.Url)) l.Add(p); if (q.Length > 1) l.AddRange(Acts(3)); foreach (var h in Suggest.Find(_w, q, 8)) if (seen.Add(Suggest.UrlOf(h))) l.Add(Of(h));
            }
            int room = (_w.ClientSize.Height - (_w.Deck.Vert ? _w.Deck.Pill.Y : _w.Deck.Height) - InH - FootH - D(40)) / Math.Max(1, RowH); _l = l.Take(Math.Max(1, Math.Min(12, room))).ToList(); if (idle) _at = -1; Place();
        }
        void Forget(int i) { if (i >= 0 && i < _l.Count && _l[i].H != null) Suggest.Forget(_w, _l[i].H, Again); }
        void Again() { if (Visible) { bool all = _fresh; Box.Drop(); Fill(all); } } bool _fresh;
        Rectangle X(Rectangle r) => new Rectangle(r.Right - D(34), r.Y, D(34), r.Height);
        void Send(string url, int how) { if (how == 1) _w.Open(url, _w.Cur, true); else if (how == 2) { var t = _w.Open(url, _w.Cur, false); _w.SplitWith(_w.Cur, t); } else _w.Cur?.Go(url, true); }
        void Key(object o, KeyEventArgs e)
        {
            int up = Up ? 1 : -1; switch (e.KeyCode)
            {
                case Keys.Escape: Shut(true); break; case Keys.Up: Step(up); break; case Keys.Down: Step(-up); break; case Keys.Tab: Step(e.Shift ? -1 : 1); break;
                case Keys.Enter: Go(_at, e.Alt ? 1 : e.Shift ? 2 : 0); break; case Keys.Delete when e.Shift && _at >= 0 && _at < _l.Count && _l[_at].H != null: Forget(_at); break; case Keys.Apps when _at >= 0 && _at < _l.Count && _l[_at].H != null: Suggest.Menu(_w, this, new Point(D(40), Row(_at).Bottom), _l[_at].H, Again); break;
                default: if ((e.Control && !"ACVXZ".Contains(e.KeyCode.ToString()) && e.KeyCode != Keys.Back && e.KeyCode != Keys.Left && e.KeyCode != Keys.Right || e.KeyCode >= Keys.F1 && e.KeyCode <= Keys.F12) && _w.HandleKey(e.KeyData, false, false)) break; return;
            }
            e.Handled = e.SuppressKeyPress = true;
        }
        void Step(int d) { if (_l.Count == 0) return; _picked = true; _at += d; if (_at >= _l.Count) _at = _l.Count - 1; if (_at < -1) _at = -1; Invalidate(); }
        void Go(int i, int how) { string q = Box.Text.Trim(); if (i < 0 || i >= _l.Count) { q = Urls.Half(Box.Typed).Trim(); if (q.Length == 0) { Shut(true); return; } string u = _w.Bar.Addr.Resolve(q); Shut(true); Send(u, how); return; } var x = _l[i]; if (x.Text == Tr("모든 기능") && x.Group == "") { x.Run(0); return; } Shut(true); x.Run(how); }
        /// <summary>Enter 가 할 일 (늘 글로)</summary>
        public string Does() { if (_at >= 0 && _at < _l.Count) return _l[_at].Does; string q = Urls.Half(Box.Typed).Trim(); if (q.Length == 0) return Tr("닫기"); string u = _w.Bar.Addr.Resolve(q); return u == Search.UrlFor(q) ? I18n.F("검색: {0}", q) : I18n.F("가기: {0}", Urls.Pretty(u)); }

        // ── 그리기 ──
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Surface); G.Box(g, s.Ctl, new RectangleF(0, 0, Width, Height), 0); int iy = Up ? Height - InH : 0; G.Icon(g, Box.Text.StartsWith(">") ? Ic.More : Ic.Find, 16 * K, new Rectangle(D(10), iy, D(34), InH), s.Accent); if (Box.TextLength == 0) G.Text(g, Tr("주소, 검색어, 기능 이름"), F(15.5), new Rectangle(D(52), iy, Width - D(70), InH), s.Sub);
            if (_l.Count == 0) return; int ly = Up ? iy : InH; using (var pen = new Pen(s.Line)) g.DrawLine(pen, 0, ly, Width, ly); int fy = Up ? 0 : Height - FootH; string does = "Enter  " + Does(), keys = Tr("Alt+Enter 새 탭 · Shift+Enter 분할"); int kw = G.W(keys, F(11.5)); G.Text(g, does, F(11.5, true), new Rectangle(D(16), fy + (Up ? D(3) : 0), Width - kw - D(48), FootH), s.Accent); G.Text(g, keys, F(11.5), new Rectangle(Width - kw - D(14), fy + (Up ? D(3) : 0), kw + D(2), FootH), s.Sub);
            for (int i = 0; i < _l.Count; i++)
            {
                var x = _l[i]; var r = Row(i); if (i == _at) G.Fill(g, s.Marker, r, D(6)); var ir = new Rectangle(r.X + D(12), r.Y + (r.Height - D(16)) / 2, D(16), D(16)); if (x.Img != null) g.DrawImage(x.Img, ir); else G.Icon(g, x.Icon ?? Ic.Globe, 14 * K, ir, s.Sub);
                string gr = i == 0 || _l[i - 1].Group != x.Group ? x.Group : ""; string rt = x.Key ?? gr; bool del = x.H != null; if (del) { var xr = X(r); if (_hotX && i == _at) G.Fill(g, Skin.Mix(s.Surface, s.Text, 0.14), Rectangle.Inflate(xr, -D(4), -D(5)), D(5)); G.Icon(g, Ic.Stop, 9.5f * K, xr, i == _at ? s.Text : s.Sub); r.Width -= D(30); } int rw = string.IsNullOrEmpty(rt) ? 0 : G.W(rt, F(11.5)) + D(10); int sw = string.IsNullOrEmpty(x.Sub) ? 0 : Math.Min(G.W(x.Sub, F(12)) + D(4), r.Width * 2 / 5), tw = Math.Min(G.W(x.Text, F(13.5)) + D(4), r.Width - sw - rw - D(64)); G.Text(g, x.Text, F(13.5), new Rectangle(ir.Right + D(14), r.Y, tw, r.Height), s.Text); if (sw > 0) G.Text(g, x.Sub, F(12), new Rectangle(ir.Right + D(14) + tw + D(12), r.Y, Math.Min(sw, r.Right - rw - (ir.Right + D(26) + tw)), r.Height), s.Sub); if (rw > 0) G.Text(g, rt, F(11.5), new Rectangle(r.Right - rw, r.Y, rw, r.Height), s.Sub);
            }
        }
        int AtP(Point p) { for (int i = 0; i < _l.Count; i++) if (Row(i).Contains(p)) return i; return -1; }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (e.Location == _m) return; bool first = _m.IsEmpty; _m = e.Location; if (first) return; int i = AtP(e.Location); bool hx = i >= 0 && _l[i].H != null && X(Row(i)).Contains(e.Location); if (i >= 0 && i != _at || hx != _hotX) { if (i >= 0) _at = i; _hotX = hx; Invalidate(); } }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e); _m = Point.Empty; }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _down = true; } protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _down = false; int i = AtP(e.Location); if (i >= 0 && _l[i].H != null && (e.Button == MouseButtons.Right || X(Row(i)).Contains(e.Location))) { if (e.Button == MouseButtons.Right) Suggest.Menu(_w, this, e.Location, _l[i].H, Again); else Forget(i); } else if (i >= 0) Go(i, e.Button == MouseButtons.Middle || ModifierKeys == Keys.Control ? 1 : ModifierKeys == Keys.Shift ? 2 : 0); else Box.Focus(); }
        public List<object> Map() => _l.Select(x => (object)MiniJson.O("t", x.Text, "s", x.Sub ?? "", "g", x.Group, "u", x.Url ?? "", "k", x.H == null ? "" : x.H.Kind.ToString(), "x", (double)(Row(_l.IndexOf(x)).Right - D(17)), "y", (double)(Row(_l.IndexOf(x)).Y + RowH / 2))).ToList();
    }
}
