// 미리 보기: 링크를 탭으로 열지 않고 페이지 위에 띄워 봄. 위쪽을 끌어 옮기고, 마음에 들면 탭으로
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Peek : Ctl
    {
        readonly BrowserForm _w; public Tab T; Tab _from; readonly List<(Rectangle r, string id, string text)> _b = new List<(Rectangle, string, string)>(); int _hot = -1; Point _g; bool _mv; int HeadH => D(_w.TouchMode ? 52 : 40);
        public Peek(BrowserForm w) { _w = w; Visible = false; AccessibleName = Tr("미리 보기"); }
        public void Open(string url, Tab from)
        {
            if (!Urls.IsWeb(url)) return; Shut(false); _from = from; T = new Tab(_w.Profile, _w.Private) { Win = _w, Box = from?.Box ?? "", NodeFrom = from?.Node ?? "" }; T.Init(url); var a = _w.StageRect; int w = Math.Min(a.Width - D(40), Math.Max(D(420), a.Width * 6 / 10)), h = a.Height - D(48); Bounds = new Rectangle(a.Right - w - D(20), a.Y + D(24), w, h); Visible = true; BringToFront(); Lay(); _ = T.Ensure();
        }
        public void Shut(bool focus = true) { var t = T; T = null; if (Visible) Visible = false; if (t != null) { t.Close(); if (focus) _w.FocusPage(); } }
        /// <summary>탭으로: 이미 읽은 페이지를 그대로 옮김</summary>
        public void Keep(bool front = true) { var t = T; if (t == null) return; T = null; Visible = false; _w.Take(t, _from, front); }
        public void Split() { var f = _w.Cur; var t = T; if (t == null) return; Keep(false); if (f != null) _w.SplitWith(f, t); }
        public void Lay() { if (T?.Pane != null && T.Pane.Parent == this) { T.Pane.Bounds = new Rectangle(D(1), HeadH, Width - D(2), Height - HeadH - D(1)); T.Pane.Visible = true; } _b.Clear(); int x = Width - D(6); void B(string id, string s, string ic) { int w = s.Length > 0 ? G.W(s, F(12.5)) + D(26) : D(36); x -= w; _b.Add((new Rectangle(x, D(5), w, HeadH - D(10)), id, s.Length > 0 ? s : ic)); x -= D(4); } B("x", "", Ic.Stop); B("split", Tr("분할"), null); B("tab", Tr("탭으로 열기"), null); Invalidate(); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Lay(); }
        public void Changed() { if (T != null) { T.SetShown(true); Lay(); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (T == null) return; var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Surface); G.Box(g, s.Ctl, new RectangleF(0, 0, Width, Height), 0); int right = _b.Min(b => b.r.X) - D(8), h = HeadH; string ic = T.Mark != null ? T.Mark.Icon : T.Url.StartsWith("https://") ? Ic.Lock : Ic.Unlock; G.Icon(g, T.Loading ? Ic.Sync : ic, 12 * K, new Rectangle(D(6), 0, D(28), h), T.Mark != null && !T.Loading ? T.Mark.Color : s.Sub); string dm = Urls.SafeIdn(T.Site.Length > 0 ? T.Site : Urls.Host(T.Url)); int w = Math.Min(G.W(dm, F(13, true)) + D(2), right - D(36)); G.Text(g, dm, F(13, true), new Rectangle(D(36), 0, w, h), s.Text); if (T.Title.Length > 0 && right - D(48) - w > D(30)) G.Text(g, T.Title, F(12.5), new Rectangle(D(46) + w, 0, right - D(48) - w, h), s.Sub);
            for (int i = 0; i < _b.Count; i++) { var (r, id, t) = _b[i]; if (i == _hot) G.Fill(g, s.Hover, r, D(6)); if (id == "x") G.Icon(g, t, 10 * K, r, s.Text); else { G.Box(g, s.Line, r, D(6)); G.Text(g, t, F(12.5), r, s.Text, G.Mid); } } if (T.Notice != null) G.Text(g, T.Notice.Title, F(14), new Rectangle(D(20), h, Width - D(40), D(80)), s.Text, G.Mid); using (var pen = new Pen(s.Line)) g.DrawLine(pen, 0, h - 1, Width, h - 1);
        }
        int At(Point p) => _b.FindIndex(b => b.r.Contains(p));
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (_mv) { var a = _w.StageRect; Location = new Point(Math.Max(a.X - Width + D(120), Math.Min(a.Right - D(120), Left + e.X - _g.X)), Math.Max(a.Y, Math.Min(a.Bottom - HeadH, Top + e.Y - _g.Y))); return; } int i = At(e.Location); if (i != _hot) { _hot = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.SizeAll; Invalidate(); } }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); if (At(e.Location) < 0) { _mv = true; _g = e.Location; } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (_mv) { _mv = false; return; } int i = At(e.Location); if (i < 0) return; switch (_b[i].id) { case "x": Shut(); break; case "tab": Keep(); break; case "split": Split(); break; } }
    }
}
