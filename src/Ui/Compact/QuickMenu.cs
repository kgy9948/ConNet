// 빠른 메뉴: 주소를 누르고 있으면(또는 오른쪽 단추) 여덟 방향에 늘 같은 일. 기다리지 않고 바로 끌어도 됨
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NowKit;

namespace ConNet
{
    /// <summary>투명한 그림 그대로 떠 있는 창 (포커스를 받지 않음)</summary>
    public class Layer : Form
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int x, y; } [StructLayout(LayoutKind.Sequential)] struct SZ { public int w, h; } [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BF { public byte op, fl, a, fmt; }
        [DllImport("user32.dll", SetLastError = true)] static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT p, ref SZ s, IntPtr src, ref PT sp, int key, ref BF b, int f);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h); [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr d); [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr d); [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr d); [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr d, IntPtr o); [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o); [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
        public Bitmap Last; public Point LastAt;   // 시험에서 화면 찍기
        public Layer() { FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual; }
        protected override bool ShowWithoutActivation => true;
        protected override CreateParams CreateParams { get { var c = base.CreateParams; c.ExStyle |= 0x80000 | 0x80 | 0x08000000; return c; } }
        protected override void WndProc(ref Message m) { if (m.Msg == 0x21) { m.Result = (IntPtr)3; return; } base.WndProc(ref m); }   // WM_MOUSEACTIVATE → 켜지지 않게
        public void Put(Bitmap b, Point at)
        {
            if (App.Quiet) { Last?.Dispose(); Last = new Bitmap(b); LastAt = at; }
            if (!IsHandleCreated) { var _ = Handle; } IntPtr sc = GetDC(IntPtr.Zero), dc = CreateCompatibleDC(sc), hb = b.GetHbitmap(Color.FromArgb(0)), old = SelectObject(dc, hb);
            var p = new PT { x = at.X, y = at.Y }; var s = new SZ { w = b.Width, h = b.Height }; var z = new PT(); var f = new BF { a = 255, fmt = 1 }; UpdateLayeredWindow(Handle, sc, ref p, ref s, dc, ref z, 0, ref f, 2); SelectObject(dc, old); DeleteObject(hb); DeleteDC(dc); ReleaseDC(IntPtr.Zero, sc);
            Size = b.Size; if (!Visible) Show(Owner); SetWindowPos(Handle, IntPtr.Zero, at.X, at.Y, 0, 0, 0x11);
        }
    }

    public sealed class QuickMenu : Layer
    {
        // 위에서부터 시계 방향으로 여덟 자리 (늘 같은 곳)
        public static readonly (string act, string icon, string ko)[] Slots = { ("overview", "\uE8A9", "한눈에 보기"), ("splitright", Ic.Split, "멀티 뷰"), ("forward", Ic.Fwd, "앞으로"), ("side", Ic.Side, "옆 칸"), ("newtab", Ic.Add, "새 탭"), ("closetab", Ic.Stop, "탭 닫기"), ("back", Ic.Back, "뒤로"), ("palette", Ic.More, "모든 기능") };
        readonly BrowserForm _w; public int At = -1; public bool Sticky; Point _c; readonly Timer _lab = new Timer { Interval = 250 }; bool _names; float K => Dpi.Of(_w); int R => (int)(150 * K);
        public QuickMenu(BrowserForm w) { _w = w; Owner = w; _lab.Tick += (s, e) => { _lab.Stop(); _names = true; Draw(); }; }
        public bool On => Visible;
        /// <summary>가운데가 화면 밖으로 나가지 않게 놓음</summary>
        public void Open(Point screen, bool sticky, bool names) { Sticky = sticky; At = -1; _names = names; var a = Screen.FromPoint(screen).Bounds; _c = new Point(Math.Max(a.Left + R, Math.Min(a.Right - R, screen.X)), Math.Max(a.Top + R, Math.Min(a.Bottom - R, screen.Y))); Draw(); if (!names) _lab.Start(); if (sticky) Capture = true; }
        /// <summary>누른 곳에서 움직인 만큼으로 방향을 고름</summary>
        public void Aim(int dx, int dy) { int n = Dir(dx, dy, 26 * K); if (n != At) { At = n; Draw(); } }
        public static int Dir(int dx, int dy, double dead) { if (dx * (double)dx + dy * (double)dy < dead * dead) return -1; double a = Math.Atan2(dx, -dy); if (a < 0) a += Math.PI * 2; return (int)Math.Round(a / (Math.PI / 4)) % 8; }
        public void Shut(bool run) { _lab.Stop(); int i = At; At = -1; Capture = false; Hide(); if (run && i >= 0) Run(_w, i); }
        public static void Run(BrowserForm w, int i) { if (Slots[i].act == "splitright") w.MultiViewPicker(); else Actions.Run(w, Slots[i].act); }
        public bool Key(Keys k) { if (!Visible) return false; if (k == Keys.Escape) { Shut(false); return true; } if (k == Keys.Enter || k == Keys.Space) { Shut(true); return true; } int n = k == Keys.Up ? 0 : k == Keys.Right ? 2 : k == Keys.Down ? 4 : k == Keys.Left ? 6 : -1; if (n < 0) { Shut(false); return false; } At = At < 0 ? n : (At + (n == 2 || n == 4 ? 1 : 7)) % 8; Draw(); return true; }
        bool Can(int i) { var t = _w.Cur; switch (Slots[i].act) { case "back": return t != null && t.CanBack; case "forward": return t != null && t.CanNext; default: return true; } }
        void Draw()
        {
            var s = Skin.Cur; int n = R * 2; using (var b = new Bitmap(n, n, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(b))
                {
                    G.Hq(g); g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit; float ro = 142 * K, ri = 40 * K; var o = new RectangleF(R - ro, R - ro, ro * 2, ro * 2); using (var sh = new SolidBrush(Color.FromArgb(s.Dark ? 60 : 26, 0, 0, 0))) g.FillEllipse(sh, o.X - 2 * K, o.Y, o.Width + 4 * K, o.Height + 3 * K);
                    using (var br = new SolidBrush(Color.FromArgb(246, s.Surface))) g.FillEllipse(br, o); using (var pen = new Pen(s.Line, K)) g.DrawEllipse(pen, o);
                    if (At >= 0) using (var p = new GraphicsPath()) { p.AddArc(o, At * 45 - 112.5f, 45); p.AddArc(new RectangleF(R - ri, R - ri, ri * 2, ri * 2), At * 45 - 67.5f, -45); p.CloseFigure(); using (var br = new SolidBrush(s.Accent)) g.FillPath(br, p); }
                    using (var f = new Font(Fonts.IconName, 18 * K, GraphicsUnit.Pixel)) using (var ft = new Font("Segoe UI", 12 * K * s.FontScale, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                        for (int i = 0; i < 8; i++) { double a = i * Math.PI / 4; float x = R + (float)(Math.Sin(a) * 94 * K), y = R - (float)(Math.Cos(a) * 94 * K); Color c = i == At ? s.OnAccent : Can(i) ? s.Text : Skin.Mix(s.Surface, s.Sub, 0.5); using (var br = new SolidBrush(c)) { g.DrawString(Slots[i].icon, f, br, new RectangleF(x - 40 * K, y - (_names ? 21 : 12) * K, 80 * K, 24 * K), sf); if (_names) g.DrawString(I18n.T(Slots[i].ko), ft, br, new RectangleF(x - 48 * K, y + 4 * K, 96 * K, 18 * K), sf); } }
                    using (var br = new SolidBrush(s.Window)) g.FillEllipse(br, R - ri, R - ri, ri * 2, ri * 2); using (var pen = new Pen(s.Line, K)) g.DrawEllipse(pen, R - ri, R - ri, ri * 2, ri * 2); G2(g, s, ri);
                }
                Put(b, new Point(_c.X - R, _c.Y - R));
            }
        }
        void G2(Graphics g, Skin s, float ri) { using (var f = new Font(Fonts.IconName, 13 * K, GraphicsUnit.Pixel)) using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center }) using (var br = new SolidBrush(s.Sub)) g.DrawString(Ic.Stop, f, br, new RectangleF(R - ri, R - ri, ri * 2, ri * 2), sf); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); if (!Sticky) return; int dx = e.X - R, dy = e.Y - R; if (dx * dx + dy * dy > R * R) { if (At != -1) { At = -1; Draw(); } } else Aim(dx, dy); }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); if (Sticky) Shut(true); }
        protected override void Dispose(bool d) { if (d) _lab.Dispose(); base.Dispose(d); }
    }
}
