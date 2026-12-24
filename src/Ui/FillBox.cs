// 로그인 칸 아래에 뜨는 상자: 저장한 계정 · 강한 비밀번호 만들기. 페이지가 아니라 앱이 그리므로 페이지가 읽거나 가짜로 누를 수 없음
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class FillBox : Ctl
    {
        readonly BrowserForm _w; Tab _t; int _ctx, _hot = -1; string _o; public readonly List<(string icon, string text, string sub, Action act)> Rows = new List<(string, string, string, Action)>();
        public FillBox(BrowserForm w) { _w = w; Visible = false; Cursor = Cursors.Hand; AccessibleRole = AccessibleRole.List; AccessibleName = Tr("저장한 비밀번호"); }
        public void Show(Tab t, int ctx, string origin, List<double> r, List<Login> l, bool fresh)
        {
            if (!_w.IsShown(t) || t.Pane == null || !t.Pane.Visible || t.Pane.Parent != Parent) { Off(); return; } _t = t; _ctx = ctx; _o = origin; _hot = -1; Rows.Clear(); string here = Urls.Host(origin);
            if (fresh) Rows.Add((Ic.Lock, Tr("강한 비밀번호 만들어 넣기"), Tr("가입한 뒤 저장할지 물어봅니다"), () => t.FillLogin(ctx, origin, null, Logins.Strong(), true)));
            foreach (var x in l.Take(6)) { var y = x; Rows.Add((Ic.Person, x.User.Length > 0 ? x.User : Tr("아이디 없음"), x.Host == here ? "••••••••" : Urls.SafeIdn(x.Host), () => { t.FillLogin(ctx, origin, y.User, Logins.Open(y), false); _w.Profile.Logins.Touch(y); })); }
            Rows.Add((Ic.Gear, Tr("비밀번호 관리"), null, () => _w.Open("now://passwords", null, true)));
            var a = t.PageRect(r); a.Offset(t.Pane.Location); var c = t.Pane.Bounds; int w = Math.Min(c.Width - D(8), Math.Max(D(270), Math.Min(a.Width, D(420)))), h = Rows.Sum(z => H(z.sub)) + D(8), yy = a.Bottom + D(4); if (yy + h > c.Bottom && a.Y - h - D(4) >= c.Y) yy = a.Y - h - D(4); Bounds = new Rectangle(Math.Max(c.X + D(4), Math.Min(a.X, c.Right - w - D(4))), Math.Max(c.Y, Math.Min(yy, c.Bottom - D(40))), w, h); Visible = true; BringToFront(); Invalidate();
        }
        int H(string sub) => D(sub == null ? 36 : 48);
        public void Off(Tab t = null) { if (t != null && t != _t) return; if (Visible) Visible = false; _t = null; Rows.Clear(); }
        public Tab Of => _t;
        Rectangle Row(int i) { int y = D(4); for (int k = 0; k < i; k++) y += H(Rows[k].sub); return new Rectangle(D(4), y, Width - D(8), H(Rows[i].sub)); }
        int At(Point p) { for (int i = 0; i < Rows.Count; i++) if (Row(i).Contains(p)) return i; return -1; }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Surface); for (int i = 0; i < Rows.Count; i++) { var r = Row(i); var x = Rows[i]; if (i == _hot) G.Fill(g, s.Hover, r, D(Math.Min(6, s.Radius))); if (i == Rows.Count - 1 && i > 0) using (var p = new Pen(s.Line)) g.DrawLine(p, D(12), r.Y, Width - D(12), r.Y); G.Icon(g, x.icon, 14 * K, new Rectangle(r.X + D(6), r.Y, D(28), r.Height), i == Rows.Count - 1 ? s.Sub : s.Accent); var tr = new Rectangle(r.X + D(40), r.Y, r.Width - D(48), r.Height); if (x.sub == null) G.Text(g, x.text, F(13), tr, s.Sub); else { G.Text(g, x.text, F(13.5, true), new Rectangle(tr.X, r.Y + D(5), tr.Width, D(20)), s.Text); G.Text(g, x.sub, F(12), new Rectangle(tr.X, r.Y + D(25), tr.Width, D(18)), s.Sub); } }
            G.Box(g, s.Ctl, new RectangleF(0, 0, Width, Height), 0);
        }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int i = At(e.Location); if (i != _hot) { _hot = i; Invalidate(); } } protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hot = -1; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (e.Button == MouseButtons.Left) Pick(At(e.Location)); }
        public void Pick(int i) { if (i < 0 || i >= Rows.Count) return; var a = Rows[i].act; Off(); a(); }
        /// <summary>상자가 떠 있는 동안 페이지에서 누른 키: 위 · 아래로 고르고 Enter 로 넣음</summary>
        public bool Key(Keys k) { switch (k) { case Keys.Escape: Off(); return true; case Keys.Down: _hot = (_hot + 1) % Rows.Count; Invalidate(); return true; case Keys.Up: _hot = _hot <= 0 ? Rows.Count - 1 : _hot - 1; Invalidate(); return true; case Keys.Enter: if (_hot < 0) return false; Pick(_hot); return true; case Keys.Tab: Off(); return false; } return false; }
    }
}
