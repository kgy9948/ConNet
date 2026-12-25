// 제목 표시줄 없이 탭이 맨 위까지 오는 창. 크기 조절 · 그림자 · 스냅(Win11 배치 창 포함)은 Windows 것을 그대로
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace ConNet
{
    public class ChromeForm : Form
    {
        [DllImport("dwmapi.dll")] static extern int DwmExtendFrameIntoClientArea(IntPtr h, ref MG m); [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int a, ref int v, int n);
        [DllImport("user32.dll")] static extern int GetSystemMetricsForDpi(int i, uint dpi); [DllImport("user32.dll")] static extern bool IsZoomed(IntPtr h); [DllImport("user32.dll")] static extern IntPtr DefWindowProc(IntPtr h, int m, IntPtr w, IntPtr l); [DllImport("user32.dll")] protected static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f); [DllImport("user32.dll")] static extern bool ReleaseCapture(); [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);
        [StructLayout(LayoutKind.Sequential)] struct MG { public int l, r, t, b; } [StructLayout(LayoutKind.Sequential)] struct RC { public int L, T, R, B; }
        public float K => Dpi.Of(this); public int D(double v) => (int)Math.Round(v * K); public bool FullView;
        protected int Cap = -1, _capDown = -1; public virtual int CaptionH => D(38); public int CapW => D(46);
        public ChromeForm() { AutoScaleMode = AutoScaleMode.None; FormBorderStyle = FormBorderStyle.Sizable; SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); BackColor = Skin.Cur.Window; }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Frame(); }
        protected void Frame() { if (!IsHandleCreated) return; try { int v = 2; DwmSetWindowAttribute(Handle, 33, ref v, 4); v = Skin.Cur.Dark ? 1 : 0; DwmSetWindowAttribute(Handle, 20, ref v, 4); var m = new MG { t = 1 }; DwmExtendFrameIntoClientArea(Handle, ref m); } catch { } SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x37); }
        /// <summary>창 단추 자리 (최소화 · 최대화 · 닫기)</summary>
        public virtual Rectangle CapRect(int i) => new Rectangle(ClientSize.Width - CapW * (3 - i), 0, CapW, CaptionH - (Skin.Cur.Claude ? 0 : D(4)));
        protected virtual bool DragArea(Point p) => p.Y < CaptionH;
        protected virtual void DpiMoved() { }
        int HitCap(Point p) { if (FullView) return -1; for (int i = 0; i < 3; i++) if (CapRect(i).Contains(p)) return i; return -1; }
        public void PaintCaps(Graphics g, Color back, Point off = default(Point))
        {
            if (FullView) return; string[] ic = { "\uE921", WindowState == FormWindowState.Maximized ? "\uE923" : "\uE922", "\uE8BB" };
            for (int i = 0; i < 3; i++) { var r = CapRect(i); r.Offset(-off.X, -off.Y); Color fg = Skin.Cur.Text; if (Cap == i) { G.Fill(g, i == 2 ? Color.FromArgb(196, 43, 28) : _capDown == i ? Skin.Cur.Press : Skin.Cur.HoverW, r, 0); if (i == 2) fg = Color.White; } G.Icon(g, ic[i], 10 * K, r, ActiveForm == this || Cap == i ? fg : Skin.Cur.Sub); }
        }
        void CapHover(int i) { if (Cap == i) return; Cap = i; for (int k = 0; k < 3; k++) Invalidate(CapRect(k), true); }
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RC r); [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h); bool _big, _restoring;
        /// <summary>최대화 · 최소화에서 돌아올 때 WinForms 가 제목 표시줄 높이(31점)를 더해 다시 놓는 것을 막음: Windows 가 이미 되돌린 자리를 그대로 씀</summary>
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified) { if (_restoring && GetWindowRect(Handle, out var r)) { x = r.L; y = r.T; width = r.R - r.L; height = r.B - r.T; } base.SetBoundsCore(x, y, width, height, specified); }
        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x47: { bool big = IsZoomed(m.HWnd) || IsIconic(m.HWnd); _restoring = _big && !big; _big = big; try { base.WndProc(ref m); } finally { _restoring = false; } return; }
                case 0x83 when m.WParam != IntPtr.Zero:
                {
                    var r = (RC)Marshal.PtrToStructure(m.LParam, typeof(RC)); int top = r.T; if (FullView) { m.Result = IntPtr.Zero; return; } DefWindowProc(m.HWnd, m.Msg, m.WParam, m.LParam); var n = (RC)Marshal.PtrToStructure(m.LParam, typeof(RC)); uint dpi = (uint)ThemedForm.WindowDpi(Handle);
                    n.T = top + (IsZoomed(m.HWnd) ? GetSystemMetricsForDpi(33, dpi) + GetSystemMetricsForDpi(92, dpi) : 0); Marshal.StructureToPtr(n, m.LParam, false); m.Result = IntPtr.Zero; return;
                }
                case 0x84:
                {
                    base.WndProc(ref m); if ((int)m.Result != 1 || FullView) return; var p = PointToClient(new Point((short)((long)m.LParam & 0xFFFF), (short)(((long)m.LParam >> 16) & 0xFFFF))); int c = HitCap(p);
                    if (c >= 0) { m.Result = (IntPtr)(c == 0 ? 8 : c == 1 ? 9 : 20); return; } if (p.Y < D(4) && WindowState == FormWindowState.Normal) { m.Result = (IntPtr)12; return; } if (DragArea(p)) m.Result = (IntPtr)2; return;
                }
                case 0xA0: { int h = (int)m.WParam; CapHover(h == 8 ? 0 : h == 9 ? 1 : h == 20 ? 2 : -1); break; }
                case 0x2A2: CapHover(-1); break;
                case 0xA1: { int h = (int)m.WParam; if (h == 8 || h == 9 || h == 20) { _capDown = h == 8 ? 0 : h == 9 ? 1 : 2; Invalidate(CapRect(_capDown), true); return; } break; }
                case 0xA2: { int h = (int)m.WParam, i = h == 8 ? 0 : h == 9 ? 1 : h == 20 ? 2 : -1; if (i >= 0) { bool ok = _capDown == i; _capDown = -1; CapHover(-1); if (ok) { if (i == 0) WindowState = FormWindowState.Minimized; else if (i == 1) WindowState = WindowState == FormWindowState.Maximized ? FormWindowState.Normal : FormWindowState.Maximized; else Close(); } return; } break; }
                case 0x2E0: { var r = (RC)Marshal.PtrToStructure(m.LParam, typeof(RC)); if (!FullView) SetWindowPos(Handle, IntPtr.Zero, r.L, r.T, r.R - r.L, r.B - r.T, 0x14); DpiMoved(); m.Result = IntPtr.Zero; return; }
            }
            base.WndProc(ref m);
        }
        /// <summary>빈 곳을 끌어 창 옮기기 (자식 컨트롤에서 부름)</summary>
        public void DragMove() { ReleaseCapture(); SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero); }
        protected override void OnActivated(EventArgs e) { base.OnActivated(e); Caps(); } protected override void OnDeactivate(EventArgs e) { base.OnDeactivate(e); Caps(); } void Caps() { for (int k = 0; k < 3; k++) Invalidate(CapRect(k), true); }
    }
}
