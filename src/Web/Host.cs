// 페이지를 붙이는 방식: 엔진의 창을 그대로 얹지 않고, 엔진이 그린 화면을 우리 창에 넣음(DirectComposition).
// 그래서 손가락 · 펜 · 마우스가 페이지보다 먼저 우리에게 오고, 페이지를 밀고 줄이는 움직임도 우리가 정함
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    [ComImport, Guid("C37EA93A-E7AA-450D-B16F-9746CB0407F3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDCompositionDevice { void Commit(); void WaitForCommitCompletion(); void GetFrameStatistics(IntPtr s); void CreateTargetForHwnd(IntPtr h, [MarshalAs(UnmanagedType.Bool)] bool top, out IDCompositionTarget t); void CreateVisual(out IDCompositionVisual v); }
    [ComImport, Guid("EACDD04C-117E-4E17-88F4-D1B12B0E3D89"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDCompositionTarget { void SetRoot(IDCompositionVisual v); }
    [StructLayout(LayoutKind.Sequential)] struct M32 { public float a, b, c, d, x, y; } [StructLayout(LayoutKind.Sequential)] struct RF { public float l, t, r, b; }
    // 이름이 같은 함수 둘은 표에 거꾸로 놓임 (움직임을 받는 것이 먼저, 값이 나중)
    [ComImport, Guid("4D93059D-097B-4651-9A60-F0F25116E2F3"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDCompositionVisual
    {
        void SetOffsetXA(IntPtr a); void SetOffsetX(float v); void SetOffsetYA(IntPtr a); void SetOffsetY(float v); void SetTransformO(IntPtr t); void SetTransform(ref M32 m); void SetTransformParent(IDCompositionVisual v); void SetEffect(IntPtr e); void SetBitmapInterpolationMode(int m); void SetBorderMode(int m);
        void SetClipO(IntPtr c); void SetClip(ref RF r); void SetContent([MarshalAs(UnmanagedType.IUnknown)] object c); void AddVisual(IDCompositionVisual v, [MarshalAs(UnmanagedType.Bool)] bool above, IDCompositionVisual refv); void RemoveVisual(IDCompositionVisual v); void RemoveAllVisuals(); void SetCompositeMode(int m);
    }

    /// <summary>페이지 위로 파일 · 글을 끌어다 놓기 (합성 방식에서는 우리가 넘겨야 함. .NET 쪽에 없는 함수라 직접 부름)</summary>
    [ComImport, Guid("9570570E-4D76-4361-9EE1-F04D0DBDFB1E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IDropPage { void B0(); void B1(); void B2(); void B3(); void B4(); void B5(); void B6(); void B7(); void B8();   /* 앞의 아홉은 물려받은 자리 (부르지 않음) */ void DragEnter(System.Runtime.InteropServices.ComTypes.IDataObject d, uint keys, Point p, ref uint fx); void DragLeave(); void DragOver(uint keys, Point p, ref uint fx); void Drop(System.Runtime.InteropServices.ComTypes.IDataObject d, uint keys, Point p, ref uint fx); }

    /// <summary>페이지를 담는 칸. 입력을 받아 우리 손짓이 아니면 페이지에 넘김</summary>
    public sealed class WebPane : Panel
    {
        [DllImport("dcomp.dll")] static extern int DCompositionCreateDevice2(IntPtr r, ref Guid iid, out IDCompositionDevice d);
        [DllImport("user32.dll")] static extern bool ScreenToClient(IntPtr h, ref Point p); [DllImport("user32.dll")] static extern IntPtr GetMessageExtraInfo();
        [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref TME t); [StructLayout(LayoutKind.Sequential)] struct TME { public int cb; public int fl; public IntPtr h; public int time; }
        static IDCompositionDevice _dev; static bool _bad; IDCompositionTarget _target; IDCompositionVisual _root, _web; readonly Tab _t; CoreWebView2CompositionController _c; bool _track; public readonly Hands Hands; public readonly PagePointer Pointer; public IntPtr Engine { get { try { return _c?.Cursor ?? IntPtr.Zero; } catch { return IntPtr.Zero; } } }
        /// <summary>새 방식을 쓸 수 있는가. 안 되면 예전 방식(엔진 창을 그대로 얹음)</summary>
        public static bool Visual { get { if (_bad || Opts.Str("engine.host") == "window") return false; if (_dev != null) return true; try { var g = typeof(IDCompositionDevice).GUID; int r = DCompositionCreateDevice2(IntPtr.Zero, ref g, out _dev); if (r != 0 || _dev == null) { Kit.Log("화면 합성 장치 0x" + r.ToString("X")); _bad = true; } } catch (Exception ex) { Kit.Log("화면 합성: " + ex.Message); _bad = true; } return !_bad; } }
        public WebPane(Tab t) { _t = t; BackColor = Skin.Cur.Dark ? Skin.Cur.Surface : Color.White; SetStyle(ControlStyles.Selectable, false); SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint, true); Hands = new Hands(this, t); Pointer = new PagePointer(this, t); }
        public bool Composed => _c != null; public float K => Dpi.Of(this);
        public static async System.Threading.Tasks.Task<CoreWebView2Controller> Make(Control c, CoreWebView2ControllerOptions o)
        {
            if (c is WebPane && Visual) try { return await Web.Env.CreateCoreWebView2CompositionControllerAsync(c.Handle, o); } catch (Exception ex) { Kit.Log("합성 방식 실패, 예전 방식으로: " + ex.Message); _bad = true; }
            return await Web.Env.CreateCoreWebView2ControllerAsync(c.Handle, o);
        }
        /// <summary>엔진의 화면을 이 칸에 끼움</summary>
        public void Attach(CoreWebView2Controller c)
        {
            _c = c as CoreWebView2CompositionController; if (_c == null) return; if (_target == null) { _dev.CreateTargetForHwnd(Handle, false, out _target); _dev.CreateVisual(out _root); _dev.CreateVisual(out _web); _root.AddVisual(_web, true, null); _target.SetRoot(_root); } _c.RootVisualTarget = _web; Place(0, 0, 1); AllowDrop = true; var me = _c; Pointer.Reset(); _c.CursorChanged += (s, e) => { try { if (_c == me) Pointer.Changed(); } catch { } };
        }
        IDropPage _drop; IDropPage Dropper { get { if (_drop != null || _c == null) return _drop; try { var o = typeof(CoreWebView2CompositionController).GetProperty("_nativeICoreWebView2CompositionController", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(_c); _drop = (IDropPage)o; } catch (Exception ex) { Kit.Log("끌어다 놓기: " + ex.Message); AllowDrop = false; } return _drop; } }
        void DragDo(DragEventArgs e, int what) { if (_t.TakesDrop) { e.Effect = e.AllowedEffect & DragDropEffects.Copy; if (e.Effect == 0) e.Effect = e.AllowedEffect & DragDropEffects.Link; Bridge.Push(_t, "over", what < 2); if (what == 2) _ = _t.DropHere(e.Data); return; } var d = Dropper; if (d == null) return; var p = PointToClient(new Point(e.X, e.Y)); uint fx = (uint)e.AllowedEffect; try { var data = e.Data as System.Runtime.InteropServices.ComTypes.IDataObject; if (what == 0) d.DragEnter(data, (uint)e.KeyState, p, ref fx); else if (what == 1) d.DragOver((uint)e.KeyState, p, ref fx); else d.Drop(data, (uint)e.KeyState, p, ref fx); e.Effect = (DragDropEffects)fx; } catch (Exception ex) { Kit.Log("끌어다 놓기: " + ex.Message); e.Effect = DragDropEffects.None; } }
        protected override void OnDragEnter(DragEventArgs e) { base.OnDragEnter(e); DragDo(e, 0); } protected override void OnDragOver(DragEventArgs e) { base.OnDragOver(e); DragDo(e, 1); } protected override void OnDragDrop(DragEventArgs e) { base.OnDragDrop(e); DragDo(e, 2); if (!_t.TakesDrop) _t.Focus(); } protected override void OnDragLeave(EventArgs e) { base.OnDragLeave(e); if (_t.TakesDrop) { Bridge.Push(_t, "over", false); return; } try { Dropper?.DragLeave(); } catch { } }
        public void TestDrop(DataObject d, Point p) { var s = PointToScreen(p); foreach (int k in new[] { 0, 1, 2 }) { var e = new DragEventArgs(d, 1, s.X, s.Y, DragDropEffects.Copy | DragDropEffects.Link, DragDropEffects.Copy); DragDo(e, k); } }
        public void Detach() { _drop = null; if (_c == null) return; try { _c.RootVisualTarget = null; } catch { } _c = null; try { _dev.Commit(); } catch { } }
        float _x, _y, _z = 1; public (float x, float y, float z) At => (_x, _y, _z);
        /// <summary>페이지를 옮기고 줄임 (손가락을 따라가는 움직임)</summary>
        public void Place(float x, float y, float z) { bool was = _x != 0 || _y != 0 || _z != 1; _x = x; _y = y; _z = z; if (_root == null) return; try { var m = new M32 { a = z, d = z, x = x, y = y }; _root.SetTransform(ref m); _dev.Commit(); } catch (Exception ex) { Kit.Log("움직임: " + ex.Message); } if (was || x != 0 || y != 0 || z != 1) Invalidate(); }
        public Action<Graphics> Behind;   // 페이지가 비켜난 자리에 그릴 것
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(BackColor); Behind?.Invoke(e.Graphics); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); _t.Fit(); }
        protected override void OnHandleDestroyed(EventArgs e) { _target = null; _root = _web = null; base.OnHandleDestroyed(e); }
        protected override void Dispose(bool d) { if (d) Hands.Dispose(); base.Dispose(d); }
        static Point L(IntPtr l) => new Point((short)((long)l & 0xFFFF), (short)(((long)l >> 16) & 0xFFFF));
        public void Send(CoreWebView2MouseEventKind k, int keys, uint data, Point p) { try { _c?.SendMouseInput(k, (CoreWebView2MouseEventVirtualKeys)keys, data, p); } catch { } }
        protected override void WndProc(ref Message m)
        {
            int id = m.Msg; if (id == 0x0003 || id == 0x0047) { base.WndProc(ref m); try { _t.C?.NotifyParentWindowPositionChanged(); } catch { } return; } if (id == 0x84 && _t.Floating && !_t.Float.Site) { m.Result = (IntPtr)(-1); return; } if (_c == null) { base.WndProc(ref m); return; }
            if (id == 0x245 || id == 0x246 || id == 0x247 || id == 0x24C) { uint pid = (uint)((long)m.WParam & 0xFFFF); if (Read(pid, out var i)) { Hands.Pointer(id, i); m.Result = IntPtr.Zero; return; } }
            if (id == 0x20 && ((long)m.LParam & 0xFFFF) == 1) { Pointer.Show(); m.Result = (IntPtr)1; return; }
            if (id == 0x20B || id == 0x20C || id == 0x20D) { if (id != 0x20C && !Hands.Mine) { _t.Win?.Used(false); bool next = ((long)m.WParam >> 16 & 0xFFFF) == 2; App.Post(() => { if (_t.Closed) return; if (next) { if (_t.CanNext) _t.Forward(); } else if (_t.CanBack) _t.Back(); }); } m.Result = (IntPtr)1; return; }   // 마우스의 이전 · 다음: 새 탭 화면 · 내부 페이지까지 이어지는 우리 기록으로
            if (id >= 0x200 && id <= 0x20E)
            {
                if ((GetMessageExtraInfo().ToInt64() & 0xFFFFFF00) == 0xFF515700) { m.Result = IntPtr.Zero; return; }   // 손가락이 만들어 낸 마우스 소식 (이미 포인터로 넘김)
                int w = (int)((long)m.WParam & 0xFFFF), hi = (short)(((long)m.WParam >> 16) & 0xFFFF); bool wheel = id == 0x20A || id == 0x20E; var p = L(m.LParam); if (wheel) ScreenToClient(Handle, ref p); if (id != 0x200) { _t.Win?.Used(false); Hands.LastTouch = false; }
                bool down = id == 0x201 || id == 0x203 || id == 0x204 || id == 0x206 || id == 0x207 || id == 0x209 || id == 0x20B || id == 0x20D; if (down) { _t.Touched = true; Capture = true; _t.Focus(); } if (id == 0x200 && !_track && !PagePointer.Fake) { _track = true; var t = new TME { cb = Marshal.SizeOf(typeof(TME)), fl = 2, h = Handle }; TrackMouseEvent(ref t); }
                Send((CoreWebView2MouseEventKind)id, w, wheel || id >= 0x20B && id <= 0x20D ? unchecked((uint)hi) : 0, p); if (id == 0x200) Pointer.Moved(p); if ((id == 0x202 || id == 0x205 || id == 0x208 || id == 0x20C) && (w & 0x73) == 0) Capture = false; m.Result = id >= 0x20B && id <= 0x20D ? (IntPtr)1 : IntPtr.Zero; return;
            }
            if (id == 0x2A3) { if (PagePointer.Fake) return; _track = false; Send(CoreWebView2MouseEventKind.Leave, 0, 0, Point.Empty); return; } base.WndProc(ref m);
        }

        // ── 포인터(손가락 · 펜)를 페이지에 넘기기 ──
        [StructLayout(LayoutKind.Sequential)] public struct PI { public uint type, id, frame, flags; public IntPtr dev, hwnd; public Point px, hm, pxRaw, hmRaw; public uint time, hist; public int input; public uint keys; public ulong perf; public int change; }
        [StructLayout(LayoutKind.Sequential)] public struct RC { public int l, t, r, b; public Rectangle R => Rectangle.FromLTRB(l, t, r, b); }
        [StructLayout(LayoutKind.Sequential)] struct PTI { public PI p; public uint flags, mask; public RC contact, contactRaw; public uint orient, pressure; }
        [StructLayout(LayoutKind.Sequential)] struct PPI { public PI p; public uint flags, mask, pressure, rotation; public int tx, ty; }
        [DllImport("user32.dll")] static extern bool GetPointerType(uint id, out uint t); [DllImport("user32.dll")] static extern bool GetPointerTouchInfo(uint id, out PTI i); [DllImport("user32.dll")] static extern bool GetPointerPenInfo(uint id, out PPI i); [DllImport("user32.dll")] static extern bool GetPointerDeviceRects(IntPtr d, out RC a, out RC b);
        /// <summary>한 손가락의 지금 상태 (시험에서는 손으로 만듦)</summary>
        public sealed class Ptr { public PI P; public uint Flags, Mask, Orient, Pressure, Rotation; public int Tx, Ty; public RC Contact, ContactRaw; public bool Pen => P.type == 3; }
        static bool Read(uint id, out Ptr r) { r = null; if (!GetPointerType(id, out uint t)) return false; if (t == 2 && GetPointerTouchInfo(id, out var a)) { r = new Ptr { P = a.p, Flags = a.flags, Mask = a.mask, Contact = a.contact, ContactRaw = a.contactRaw, Orient = a.orient, Pressure = a.pressure }; return true; } if (t == 3 && GetPointerPenInfo(id, out var n)) { r = new Ptr { P = n.p, Flags = n.flags, Mask = n.mask, Pressure = n.pressure, Rotation = n.rotation, Tx = n.tx, Ty = n.ty }; return true; } return false; }
        int _errs;
        /// <summary>cancel: 우리가 가져가므로 페이지는 없던 일로</summary>
        public void Forward(int msg, Ptr r, bool cancel = false)
        {
            if (_c == null) return; if (msg == 0x246) _t.Touched = true; var p = r.P; try
            {
                var i = Web.Env.CreateCoreWebView2PointerInfo(); Point C(Point q) { ScreenToClient(Handle, ref q); return q; } Rectangle Q(RC c) { var a = C(new Point(c.l, c.t)); return new Rectangle(a.X, a.Y, c.r - c.l, c.b - c.t); }
                i.PointerKind = p.type; i.PointerId = p.id; i.FrameId = p.frame; i.PointerFlags = cancel ? (p.flags & ~0x26u) | 0x48000u : p.flags; if (p.dev != IntPtr.Zero && GetPointerDeviceRects(p.dev, out var a1, out var b1)) { i.PointerDeviceRect = a1.R; i.DisplayRect = b1.R; } else { var s = Screen.FromControl(this).Bounds; i.DisplayRect = s; i.PointerDeviceRect = new Rectangle(0, 0, s.Width * 26, s.Height * 26); }
                i.PixelLocation = C(p.px); i.PixelLocationRaw = C(p.pxRaw); i.HimetricLocation = p.hm; i.HimetricLocationRaw = p.hmRaw; i.Time = p.time; i.HistoryCount = p.hist; i.InputData = p.input; i.KeyStates = p.keys; i.PerformanceCount = p.perf; i.ButtonChangeKind = p.change;
                if (!r.Pen) { i.TouchFlags = r.Flags; i.TouchMask = r.Mask; i.TouchContact = Q(r.Contact); i.TouchContactRaw = Q(r.ContactRaw); i.TouchOrientation = r.Orient; i.TouchPressure = r.Pressure; } else { i.PenFlags = r.Flags; i.PenMask = r.Mask; i.PenPressure = r.Pressure; i.PenRotation = r.Rotation; i.PenTiltX = r.Tx; i.PenTiltY = r.Ty; }
                _c.SendPointerInput((CoreWebView2PointerEventKind)(cancel ? 0x247 : msg), i);
            } catch (Exception ex) { if (_errs++ < 5) Kit.Log("포인터: " + ex.Message); }
        }
    }
}
