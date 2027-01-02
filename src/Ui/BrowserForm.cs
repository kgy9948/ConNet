// 브라우저 창: 배치 · 탭 목록 · 분할 · 작업 공간 · 세션 담기/풀기
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;
using NowKit.UI;

namespace ConNet
{
    public sealed class Space { public string Id = "", Name = ""; public string Last = ""; }
    public sealed class Split { public List<Tab> L = new List<Tab>(); public bool Rows; public double A = 0.5, B = 0.5; }

    public sealed partial class BrowserForm : ChromeForm
    {
        public readonly List<Tab> Tabs = new List<Tab>(); public Tab Cur; public readonly Profile Profile; public readonly bool Private; public bool Small; public readonly List<Space> Spaces = new List<Space> { new Space() }; public string SpaceId = "";
        public readonly TabBar Strip; public readonly ToolBar Bar; readonly MarkBar _marks; readonly InfoStrip _info; readonly Stage _stage; readonly StartView _start; readonly NoticeView _notice; public readonly SidePanel Side; public readonly TabDock Deck; public readonly InputBox Entry; public readonly Overview Views; public readonly Peek PeekV; public readonly FindBar FindB; public readonly Palette Cmd; readonly Bubble _status = new Bubble(), _toast = new Bubble(), _hint = new Bubble(), _gest = new Bubble(); public readonly List<Split> Splits = new List<Split>(); readonly List<Tab> _recent = new List<Tab>();
        int _tabsW = Opts.Int("tabs.width"), _sideW = Opts.Int("side.width"); public bool SideOpen => Side.Visible; bool _booted, _cold = true; FormWindowState _before; Rectangle _beforeR; bool _pageFull; public bool MiddleDown;
        /// <summary>ConNet 방식(막대 하나 · 한눈에 보기)인가. 작은 팝업 창은 늘 일반</summary>
        public bool Compact => !Small && Opts.Str("style") == "connet";
        public string TabsPos { get { if (Small) return "none"; var r = Kit.GetRaw("tabs.pos"); return r is string s && (s == "top" || s == "left" || s == "right") ? s : Skin.Cur.Claude ? "left" : "top"; } }
        public override int CaptionH => Compact ? D(DockH) : D(TabsPos == "top" ? (Skin.Cur.Density == "compact" ? 34 : Skin.Cur.Density == "roomy" ? 46 : 40) : BarH);
        public bool TouchMode { get { string m = Opts.Str("touch.mode"); return m == "on" || m == "auto" && _touch; } } bool _touch; public void Used(bool finger) { if (_touch == finger) return; _touch = finger; if (Opts.Str("touch.mode") != "auto") return; Layout2(); _start.Invalidate(); }
        double DockH => TouchMode ? 56 : Skin.Cur.Density == "compact" ? 38 : Skin.Cur.Density == "roomy" ? 56 : 44;
        public override Rectangle CapRect(int i) { if (!Compact) return base.CapRect(i); var l = Deck.Bounds; if (Deck.Slim) return new Rectangle(-1, -1, 0, 0); return Deck.Vert ? new Rectangle(l.Right - CapW * (3 - i), l.Y, CapW, D(36)) : new Rectangle(ClientSize.Width - CapW * (3 - i), l.Y, CapW, l.Height); }
        protected override bool DragArea(Point p) => Compact ? Deck.Visible && Deck.Bounds.Contains(p) : base.DragArea(p);
        double BarH => Skin.Cur.Density == "compact" ? 36 : Skin.Cur.Density == "roomy" ? 52 : Skin.Cur.Claude ? 46 : 42;

        public BrowserForm(Profile p, bool priv)
        {
            Profile = p; Private = priv; Text = "ConNet"; StartPosition = FormStartPosition.Manual; try { Icon = Icon.ExtractAssociatedIcon(Kit.ExePath); } catch { } MinimumSize = new Size(D(420), D(300)); var wa = Screen.FromPoint(Cursor.Position).WorkingArea; int w = Math.Min(wa.Width - D(80), D(1280)), h = Math.Min(wa.Height - D(60), D(820)); Bounds = new Rectangle(wa.X + (wa.Width - w) / 2 + App.Windows.Count % 6 * D(24), wa.Y + (wa.Height - h) / 2 + App.Windows.Count % 6 * D(24), w, h); KeyPreview = true;
            Strip = new TabBar(this); Bar = new ToolBar(this); _marks = new MarkBar(this); _info = new InfoStrip(this); _stage = new Stage(this); _start = new StartView(this) { Visible = false }; _notice = new NoticeView { Visible = false }; Side = new SidePanel(this); Deck = new TabDock(this); Entry = new InputBox(this); Views = new Overview(this); PeekV = new Peek(this); FillB = new FillBox(this); FindB = new FindBar(this); Cmd = new Palette(this); _toast.Cursor = Cursors.Hand;
            _stage.Controls.Add(FillB); _stage.Controls.Add(_ask); _stage.Controls.Add(_start); _stage.Controls.Add(_notice); Controls.AddRange(new Control[] { Strip, Bar, _marks, _info, Deck, Side, Entry, Views, PeekV, _stage, FindB, Cmd, _status, _toast, _gest, _hint }); foreach (var b in new[] { _status, _toast, _hint, _gest, }) b.BringToFront(); _hintT.Tick += (s, e) => { _hintT.Stop(); HintNow(); }; Profile.Marks.Changed += MarksChanged; Downloads.Changed += DlChanged; Layout2();
        }
        public void ShowSoon() { if (Visible) return; if (App.Quiet) NoFocusShow(); else Show(); }
        void NoFocusShow() { Show(); }
        protected override void OnShown(EventArgs e) { base.OnShown(e); if (!_booted) { _booted = true; NowBoot.Load = () => Opts.On("boot.anim"); NowBoot.Quiet = () => App.Quiet; if (App.Windows.Count == 1 && !Small) NowBoot.Play(this, null, true, Skin.Cur.Window); } ShowCur(); }
        bool _wasMax; protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); if (WindowState != FormWindowState.Minimized && !FullView) _wasMax = WindowState == FormWindowState.Maximized; }
        protected override void OnActivated(EventArgs e) { base.OnActivated(e); App.SetActive(this); Strip.Invalidate(); if (Cur != null && !Bar.Addr.Editing && !Cmd.Visible && !_typing()) FocusPage(); }
        public bool Typing => _typing(); bool _typing() => ActiveControl is TextBox || ContainsFocusBox(this); static bool ContainsFocusBox(Control c) { foreach (Control x in c.Controls) if ((x is TextBox && x.Focused) || ContainsFocusBox(x)) return true; return false; }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e); if (e.Cancel || App.Quitting || e.CloseReason == CloseReason.WindowsShutDown) return; if (!MayLeave()) { e.Cancel = true; return; } _leaveOk = false; var run = Downloads.All.Count(d => d.Running); if (App.Windows.Count == 1 && run > 0 && !App.Quiet && !Dialogs.Confirm(this, I18n.F("파일 {0}개를 받는 중입니다. 지금 끝내면 내려받기가 멈춥니다.", run), "끝내기", "계속 받기", true)) { e.Cancel = true; return; }
            int n = Tabs.Count; if (App.Windows.Count > 1 && !Private && n > 1 && Opts.On("confirm.closemany") && !App.Quiet && !Small && !Dialogs.Confirm(this, I18n.F("이 창의 탭 {0}개를 모두 닫을까요?", n), "닫기", "취소")) { e.Cancel = true; return; }
        }
        protected override void OnFormClosed(FormClosedEventArgs e) { base.OnFormClosed(e); if (App.Windows.Count > 1 && !Private && !App.Quitting) foreach (var t in Tabs) Bury(t); App.WindowGone(this); }
        public void Dispose0() { Profile.Marks.Changed -= MarksChanged; Downloads.Changed -= DlChanged; Side.Closed(); PeekV.Shut(false); foreach (var t in Tabs.ToList()) t.Close(); Tabs.Clear(); }
        void MarksChanged() { foreach (var t in Tabs) if (t.Inside && t.C != null && t.Url.StartsWith("now://bookmarks")) Bridge.Push(t, "marks", null); _marks.Relayout(); if (Cur != null) { Cur.Marked = Profile.Marks.Has(Cur.Url); Bar.Invalidate(); } Side.Refresh2("bookmarks"); if (_start.Visible) _start.Invalidate(); }
        void DlChanged(Dl d) { Bar.Relayout(); Side.Refresh2("downloads"); }

        // ── 배치 ──
        public readonly FillBox FillB; readonly AskBox _ask = new AskBox(); public AskBox AskB => _ask; public StartView StartV => _start; public Rectangle StageRect => _stage.Bounds; /* 도구 막대가 정말 아래에 있는가: 탭이 옆이면 설정과 상관없이 위 */ public bool BarLow => TabsPos == "top" && Opts.Str("toolbar.pos") == "bottom"; public int BookbarOn { get { string m = Opts.Str("bookbar"); return Small ? 0 : m == "always" || (m == "start" && Cur != null && Cur.IsStart && Cur.Notice == null) ? 1 : 0; } }
        void Layout2()
        {
            if (_stage == null) return; SuspendLayout(); int W = ClientSize.Width, H = ClientSize.Height, x = 0, r = W, y = 0, b = H; bool full = _pageFull; string tp = TabsPos; bool bottom = BarLow;
            if (Compact) { LayCompact(full, W, H); ResumeLayout(); _stage.Arrange(); if (FindB.Visible) FindB.Place(); if (Entry.Visible) Entry.Place(); if (Views.Visible) Views.Bounds = _stage.Bounds; return; } Deck.Visible = false; if (Entry.Visible) Entry.Shut(false);
            Strip.Visible = !full && !Small; Bar.Visible = !full; int bh = D(BarH); if (!full)
            {
                if (tp == "top") { Strip.Bounds = new Rectangle(0, 0, W, CaptionH); y = CaptionH; if (bottom) { b -= bh; Bar.Bounds = new Rectangle(0, b, W, bh); } else { Bar.Bounds = new Rectangle(0, y, W, bh); y += bh; } }
                else { Bar.Bounds = new Rectangle(0, 0, W, bh); y = bh; if (!Small) { int tw = Opts.On("tabs.narrow") ? D(Skin.Cur.Claude ? 84 : 52) : D(Math.Max(140, Math.Min(520, _tabsW))); tw = Math.Min(tw, W / 2); if (tp == "left") { Strip.Bounds = new Rectangle(0, y, tw, H - y); x = tw; } else { Strip.Bounds = new Rectangle(W - tw, y, tw, H - y); r = W - tw; } } }
                bool mb = BookbarOn == 1; _marks.Visible = mb; if (mb) { _marks.Bounds = new Rectangle(x, y, r - x, D(32)); y += D(32); }
            }
            else _marks.Visible = false;
            if (Side.Visible && !full) { int sw = Math.Min(D(Math.Max(240, _sideW)), Math.Max(D(200), (r - x) * 2 / 3)); if (Opts.Str("side.pos") == "right") { Side.Bounds = new Rectangle(r - sw, y, sw, b - y); r -= sw; } else { Side.Bounds = new Rectangle(x, y, sw, b - y); x += sw; } }
            int ih = full ? 0 : _info.Want; _info.Visible = ih > 0; if (ih > 0) { _info.Bounds = new Rectangle(x, y, r - x, ih); y += ih; } _stage.Bounds = new Rectangle(x, y, Math.Max(1, r - x), Math.Max(1, b - y)); ResumeLayout(); _stage.Arrange(); if (FindB.Visible) FindB.Place(); Strip.Relayout();
        }
        void LayCompact(bool full, int W, int H)
        {
            Strip.Visible = Bar.Visible = _marks.Visible = false; int y = 0, b = H, x = 0, r = W; bool top = Deck.AtTop || Deck.Vert, hides = Deck.Hides; string at = Deck.Side; if (!full)
            {
                // 저절로 숨기면 페이지는 얇은 띠만큼만 비키고, 나온 막대는 페이지 위에 얹힘 (나왔다 들어가도 페이지 크기는 그대로)
                int thick = Deck.Vert ? Math.Min(D(_dockW), W * 45 / 100) : CaptionH, take = hides ? D(TouchMode ? 10 : 4) : thick, w = Deck.Slim ? take : thick; bool lift = WindowState == FormWindowState.Normal && at != "top" ; if (lift) y = D(4);
                Deck.Bounds = at == "top" ? new Rectangle(0, 0, W, w) : at == "left" ? new Rectangle(0, 0, w, H) : at == "right" ? new Rectangle(W - w, 0, w, H) : new Rectangle(0, H - w, W, w); if (at == "top") y = take; else if (at == "left") x = take; else if (at == "right") r -= take; else b -= take; if (hides && !Deck.Slim) { Deck.BringToFront(); if (Entry.Visible) Entry.BringToFront(); foreach (var z in new[] { _hint, _gest }) z.BringToFront(); }
            }
            Deck.Visible = !full;
            if (Side.Visible && !full) { int sw = Math.Min(D(Math.Max(240, _sideW)), Math.Max(D(200), W * 2 / 3)); if (Opts.Str("side.pos") == "right") { Side.Bounds = new Rectangle(r - sw, y, sw, b - y); r -= sw; } else { Side.Bounds = new Rectangle(x, y, sw, b - y); x += sw; } } int ih = full ? 0 : _info.Want; _info.Visible = ih > 0; if (ih > 0) { if (top) { _info.Bounds = new Rectangle(x, y, r - x, ih); y += ih; } else { b -= ih; _info.Bounds = new Rectangle(x, b, r - x, ih); } } var nb = new Rectangle(x, y, Math.Max(1, r - x), Math.Max(1, b - y)); if (_stage.Bounds != nb) _stage.Bounds = nb; if (Deck.Visible) Deck.Relayout();
        }
        int _dockW = Opts.Int("dock.width"); public void DockWidth(int px) { _dockW = Math.Max(180, Math.Min(420, (int)(px / K))); Layout2(); } public void SaveDockWidth() => Opts.Set("dock.width", (double)_dockW); public void DockMoved() { Layout2(); Invalidate(); }
        /// <summary>한눈에 보기 열기/닫기 (두 방식 모두)</summary>
        public void ShowOverview(bool on) { if (on) { if (Views.Visible || Cur == null) return; if (Bar.Addr.Editing) Bar.Addr.End(false); Entry.Shut(false); if (FindB.Visible) FindB.Close(); Views.Open(false); } else Views.Shut(); }
        public void OverviewFrom(RectangleF page) { if (Views.Visible || Cur == null) return; Entry.Shut(false); Views.From = page; Views.Open(false); }
        /// <summary>마지막 일 되돌리기: 방금 닫은 탭</summary>
        public void UndoLast() { if (App.Closed.Any(x => x.S("profile") == Profile.Id) && !Private) Reopen(null); else Toast(I18n.T("되돌릴 것이 없습니다")); }
        public void OverviewGone() { _stage.Arrange(); Deck.Relayout(); FocusPage(); }
        public void GroupChanged() { Tidy(); Strip.Relayout(); App.Touch(); }
        /// <summary>두 방식 바꾸기: 탭 · 묶음 · 분할는 그대로, 겉만 바뀜</summary>
        public void SwitchStyle() { bool c = Opts.Str("style") == "connet"; Opts.Set("style", c ? "normal" : "connet"); Opts.Set("style.picked", true); App.Active?.Toast(I18n.T(c ? "일반 브라우저 방식으로 바꿨습니다" : "ConNet 방식으로 바꿨습니다"), I18n.T("되돌리기"), () => Opts.Set("style", c ? "connet" : "normal")); }
        // 탭을 페이지 위로 끌 때: 놓으면 분할가 될 쪽 (1 왼쪽 2 오른쪽 3 위 4 아래)
        readonly Bubble _zone = new Bubble(); public int ZoneAt(Point p) { var a = StageRect; double x = (p.X - a.X) / (double)Math.Max(1, a.Width), y = (p.Y - a.Y) / (double)Math.Max(1, a.Height); double m = Math.Min(Math.Min(x, 1 - x), Math.Min(y, 1 - y)); return m > .3 ? 0 : m == x ? 1 : m == 1 - x ? 2 : m == y ? 3 : 4; }
        public void DropZone(Point? p) { int z = p == null ? 0 : ZoneAt(p.Value); if (z == 0) { _zone.Off(); return; } string s = I18n.T("놓으면 분할"); var a = StageRect; var n = _zone.Need(s, a.Width); int cx = z == 1 ? a.X + a.Width / 4 : z == 2 ? a.X + a.Width * 3 / 4 : a.X + a.Width / 2, cy = z == 3 ? a.Y + a.Height / 4 : z == 4 ? a.Y + a.Height * 3 / 4 : a.Y + a.Height / 2; if (_zone.Parent == null) Controls.Add(_zone); _zone.Put(s, new Rectangle(cx - n.Width / 2, cy - n.Height / 2, n.Width, n.Height), 0); }
        protected override void OnResize(EventArgs e) { base.OnResize(e); if (_stage == null) return; FillB.Off(); Layout2(); bool min = WindowState == FormWindowState.Minimized; if (min) foreach (var t in Shown()) { if (FloatWin.Wants(t)) FloatWin.AutoOpen(t); else t.SetShown(false); } else if (_cold) { _cold = false; } else if (Visible) foreach (var t in Shown()) { if (!t.Showing) t.SetShown(true); if (t.Float != null && t.Float.Auto) _ = t.Float.Back(false); } if (Cur != null && !min) App.Touch(); }
        protected override void DpiMoved() { Fonts.Reset(); SkinChanged(); }
        public void SkinChanged() { BackColor = Skin.Cur.Window; Frame(); Layout2(); foreach (Control c in Controls) (c as Ctl)?.SkinChanged(); foreach (var t in Tabs) if (t.Pane != null) t.Pane.BackColor = Skin.Cur.Dark ? Skin.Cur.Surface : Color.White; foreach (var t in Tabs.Concat(new[] { Side?.WebTab }).Where(t => t != null && t.Inside && t.C != null)) Bridge.Push(t, "skin", Skin.Cur.Css()); Invalidate(true); }
        public void OptChanged(string k) { if (k.StartsWith("tabs.") || k.StartsWith("toolbar") || k.StartsWith("side.") || k == "bookbar" || k == "home.show" || k == "density" || k == "touch.mode" || k == "dock.mem" || k == "style" || k.StartsWith("dock.")) { if (k == "dock.width") _dockW = Opts.Int(k); if (k == "style" || k == "dock.pos" || k == "dock.hide") { if (Bar.Addr.Editing) Bar.Addr.End(false); Views.Shut(); Frame(); } if (k == "tabs.width") _tabsW = Opts.Int(k); if (k == "side.width") _sideW = Opts.Int(k); Layout2(); Bar.Relayout(); Side.Relayout(); } if (k.StartsWith("newtab")) _start.Invalidate(); Bar.Invalidate(); foreach (var t in Tabs.Concat(new[] { Side?.WebTab }).Where(t => t != null && t.Inside && t.C != null)) Bridge.Push(t, "opt", k); }
        public void GameChanged() { Bar.Relayout(); if (GameMode.Active && Opts.Str("game") == "on") Toast(I18n.T("게임 모드를 켰습니다. 안 보는 탭은 멈추고 CPU 와 램을 아낍니다")); } public void ListsChanged() { Bar.Invalidate(); foreach (var t in Tabs.Where(t => t.Inside && t.C != null)) Bridge.Push(t, "lists", ListStore.State); }
        public void SetTabsWidth(int w) { bool nar = w < 110; if (nar != Opts.On("tabs.narrow")) { Opts.Set("tabs.narrow", nar); } _tabsW = Math.Max(140, Math.Min(520, w)); Layout2(); } public void SaveTabsWidth() => Opts.Set("tabs.width", (double)_tabsW); public void SetSideWidth(int w) { _sideW = Math.Max(240, Math.Min(900, w)); Layout2(); }

        // ── 탭 ──
        public List<Tab> VisibleTabs() => Tabs.Where(t => t.Space == SpaceId || t.Pinned && t.Space == "").ToList();
        public Split SplitOf(Tab t) => Splits.FirstOrDefault(s => s.L.Contains(t)); public List<Tab> Shown() { if (Cur == null) return new List<Tab>(); var s = SplitOf(Cur); return s != null ? s.L : new List<Tab> { Cur }; } public bool IsShown(Tab t) => t?.Float != null || (Side?.WebTab == t && t != null) || (PeekV?.T == t && t != null) || Shown().Contains(t);
        /// <summary>영상을 작은 창으로 띄우거나 되돌림</summary>
        public async void FloatTab(Tab t) { if (t == null) return; try { string r = await FloatWin.Open(t); if (r == "none") Toast(I18n.T("이 페이지에는 작은 창으로 볼 영상이 없습니다")); else if (r == "no") Toast(I18n.T("이 사이트는 영상을 작은 창으로 보지 못하게 막아 두었습니다")); } catch (Exception ex) { Kit.Log("작은 창: " + ex); Toast(I18n.T("하지 못했습니다")); } }
        public void FloatChanged(Tab t) { if (IsDisposed) return; _stage.Arrange(); Strip.Invalidate(); if (Compact) Deck.Relayout(); if (t == Cur && !t.Floating && ActiveForm == this) FocusPage(); }
        /// <summary>엔진 창을 담을 칸을 이 창에 붙임</summary>
        public void Adopt(Tab t) { if (t.Pane == null) return; Control to = t.Float != null ? t.Float : PeekV.T == t ? PeekV : Side.WebTab == t ? (Control)Side : _stage; if (t.Pane.Parent != to) to.Controls.Add(t.Pane); t.Pane.Visible = false; try { if (t.C != null) t.C.ParentWindow = t.Pane.Handle; } catch { } if (t.Float != null) t.Float.Lay(); else if (to == _stage) _stage.Arrange(); else if (to == PeekV) PeekV.Lay(); else { t.Pane.Visible = true; Side.Relayout(); } }
        public void PageReady(Tab t) { _stage.Arrange(); if (t == Cur && !_typing() && ActiveForm == this) t.Focus(); }
        /// <summary>팝업 창에는 탭 줄이 없으므로 새 탭은 보통 창에</summary>
        BrowserForm Main() => !Small ? this : App.Windows.LastOrDefault(w => !w.Small && w.Private == Private && w.Profile == Profile) ?? App.NewWindow(Profile, Private);
        /// <param name="lazy">여러 개를 한꺼번에 되살릴 때: 볼 때까지 읽지 않음</param>
        public Tab Open(string url, Tab from, bool front, string box = null, bool lazy = false)
        {
            if (Small) { var m = Main(); var o = m.Open(url, null, front || m.Tabs.Count == 0, box ?? from?.Box, lazy); if (front) m.Front(); return o; }
            var t = new Tab(Profile, Private) { Win = this, Box = box ?? from?.Box ?? "", Space = SpaceId, NodeFrom = from != null && !from.Inside && Urls.IsWeb(from.Url) ? from.Node : "" }; t.Init(url); if (box == null) Vanish.Join(t, from); if (box == null && from == null && Urls.IsWeb(url)) { var sb = Profile.Sites.Get(t.Site, "container"); if (sb != null && Profile.BoxOf(sb) != null) t.Box = sb; } int at = Tabs.Count; if (from != null && Tabs.Contains(from)) { t.Parent = from; t.Group = from.Group; at = Tabs.IndexOf(from) + 1; while (at < Tabs.Count && Under(Tabs[at], from)) at++; if (from.Pinned) { t.Parent = null; at = Math.Max(at, Tabs.Count(x => x.Pinned)); } } else if (Opts.Str("newtab.where") == "next" && Cur != null) { at = Math.Max(Tabs.IndexOf(Cur) + 1, Tabs.Count(x => x.Pinned)); t.Group = Cur.Group; }
            Tabs.Insert(at, t); if (front || Cur == null) Select(t); else { Strip.Relayout(); if (Compact) Deck.Relayout(); if (!lazy || !Opts.On("lazy.restore")) _ = t.Ensure(); } App.Touch(); return t;
        }
        static bool Under(Tab t, Tab p) { int i = 0; for (var x = t.Parent; x != null && i++ < 40; x = x.Parent) if (x == p) return true; return false; }
        /// <summary>window.open 으로 생기는 탭 · 작은 창</summary>
        public Tab NewChild(Tab from, bool small, Size sz, bool bg)
        {
            if (small) { var w = App.NewWindow(Profile, Private, null, false); w.Small = true; var p = Location; w.Bounds = new Rectangle(p.X + D(60), p.Y + D(60), sz.Width + D(20), sz.Height + D(60)); var t = new Tab(Profile, Private) { Win = w, Box = from.Box, NodeFrom = from.Node }; Vanish.Join(t, from); w.Tabs.Add(t); w.Cur = t; w.Layout2(); w.ShowSoon(); return t; }
            if (Small) { var m = Main(); var o = m.NewChild(from, false, sz, bg); if (!bg) m.Front(); return o; } bool mine = Tabs.Contains(from);
            var n = new Tab(Profile, Private) { Win = this, Box = from.Box, Space = mine ? from.Space : SpaceId, Parent = mine ? from : null, Group = mine ? from.Group : null, NodeFrom = from.Node }; Vanish.Join(n, from); int at = mine ? Tabs.IndexOf(from) + 1 : Tabs.Count; while (at < Tabs.Count && Under(Tabs[at], from)) at++; if (from.Pinned) { n.Parent = null; at = Math.Max(at, Tabs.Count(x => x.Pinned)); } Tabs.Insert(at, n); n.Url = "about:blank"; if (!bg) Select(n); else Strip.Relayout(); App.Touch(); return n;
        }
        /// <summary>미리 보기의 페이지를 탭으로 받음 (다시 읽지 않음)</summary>
        public void Take(Tab t, Tab from, bool front) { t.Space = SpaceId; if (from != null && Tabs.Contains(from)) { t.Parent = from; t.Group = from.Group; } int at = t.Parent == null ? Tabs.Count : Tabs.IndexOf(from) + 1; Tabs.Insert(at, t); Adopt(t); if (front) Select(t); else { Strip.Relayout(); if (Compact) Deck.Relayout(); } App.Touch(); }
        string _seenHost = ""; void HostSeen() { if (!Compact || !Deck.Hides || Cur == null) return; string h = Cur.Id + Urls.Host(Cur.Url); if (h == _seenHost) return; _seenHost = h; Deck.Reveal(1800); }
        public void NewTab() { if (Small) { var m = Main(); m.NewTab(); m.Front(); return; } Open(Tab.Start, null, true); EditAddress(""); }
        public void Select(Tab t)
        {
            if (t == null || !Tabs.Contains(t)) return; if (t.Space != SpaceId && !(t.Pinned && t.Space == "")) { SpaceId = t.Space; } if (Cur == t) { ShowCur(); return; } if (PeekV.T != null) PeekV.Shut(false); var old = Shown(); if (FindB.Visible) FindB.Close(); FillB.Off(); Cur = t; _recent.Remove(t); _recent.Insert(0, t); var now = Shown(); foreach (var o in old) if (!now.Contains(o)) { if (o.Full && !o.Floating) o.ExitFull(); o.Seen = DateTime.UtcNow; if (FloatWin.Wants(o)) FloatWin.AutoOpen(o); else o.SetShown(false); } if (t.Float != null && t.Float.Auto) _ = t.Float.Back(false);
            for (var p = t.Parent; p != null; p = p.Parent) p.Folded = false; if (t.Group != null && t.Group.Folded) { } ShowCur(); Strip.ShowTab(t); _status.Off(); if (Entry.Visible) Entry.Shut(false); if (Bar.Addr.Editing) Bar.Addr.End(false); if (Side.Visible && Side.Page == "notes") Side.Fill(); App.Touch();
        }
        /// <summary>지금 탭을 화면에: 새 탭 화면 · 안내 · 웹 칸 중 맞는 것</summary>
        public void ShowCur()
        { if (Compare.All.Count > 0) Compare.Check();
            if (Cur == null) return; if (_pageFull && !Cur.Full) SetFull(false, true); Layout2(); _info.Set(Cur.Bars); Layout2(); bool vis = Visible && WindowState != FormWindowState.Minimized; foreach (var t in Shown()) t.SetShown(vis); Text = (Private ? "[" + I18n.T("비공개") + "] " : "") + Cur.ShownTitle + " - ConNet"; Bar.Relayout(); if (Compact) Deck.Relayout(); Bar.Addr.Invalidate(); _stage.Arrange(); HostSeen(); if (ActiveForm == this && !Bar.Addr.Editing && !_typing()) FocusPage();
        }
        public void TabTouched(Tab t, string what)
        {
            if (Side.WebTab == t) return; if (PeekV.T == t) { if (what == "made") PeekV.Changed(); PeekV.Invalidate(); return; } bool cur = t == Cur, sh = IsShown(t); if (Compact) { if (what == "count") Deck.Invalidate(); else if (what != "status") Deck.Relayout(); } if (Views.Visible) Views.Invalidate(); if (what == "done" && cur && !t.Inside && (Compact || Views.Used || _touch)) Later(t); switch (what)
            {
                case "status": if (sh) StatusText(t.Status); return; case "count": if (cur) Bar.Invalidate(); return; case "hist": if (cur) Bar.Invalidate(); App.Touch(); return; case "bars": case "notice": if (cur) { _info.Set(t.Bars); Layout2(); } if (sh) _stage.Arrange(); Strip.Invalidate(); if (cur && what == "notice") Bar.Addr.Invalidate(); return;
                case "nav": case "made": if (cur) ShowCur(); else if (sh) _stage.Arrange(); Strip.Relayout(); App.Touch(); return; case "state": Strip.Invalidate(); if (sh) _stage.Arrange(); return;
            }
            Strip.Relayout(); if (cur) { if (what == "url") HostSeen(); Text = (Private ? "[" + I18n.T("비공개") + "] " : "") + t.ShownTitle + " - ConNet"; Bar.Invalidate(); Bar.Addr.Invalidate(); if (what == "done" || what == "url") { Layout2(); if (Side.Visible && Side.Page == "notes") Side.Fill(); } if (what == "load" && t.Bars.Count != _info.Want / Math.Max(1, D(44))) { _info.Set(t.Bars); Layout2(); } } if (sh) _stage.Tick2(); if (what == "url" || what == "title") App.Touch(); if (what == "done" && Side.Visible && Side.Page == "history") Side.Fill();
        }
        /// <summary>다 읽고 잠시 뒤에 한눈에 보기에 쓸 작은 그림 한 장</summary>
        async void Later(Tab t) { await System.Threading.Tasks.Task.Delay(1200); if (t == Cur && !t.Loading && t.Win == this && !Views.Visible && !GameMode.Active) await Thumbs.Take(t); }
        static readonly string[] SkipClosed = { "about:blank" };
        void Bury(Tab t) { if (Private || t.Gone != null || t.IsStart && t.AllPast().Count == 0 || SkipClosed.Contains(t.Url)) return; var d = PackTab(t); d["profile"] = Profile.Id; d["at"] = (double)Tabs.IndexOf(t); d["t0"] = J.Now; GroupInto(d, t); if (_set.Length > 0) { d["set"] = _set; if (t == _setCur) d["cur"] = true; } App.Closed.Add(d); if (App.Closed.Count > 60) App.Closed.RemoveAt(0); }
        /// <summary>묻지 않고 바로 닫음</summary>
        public void CloseNow(Tab t)
        {
            if (t == null || !Tabs.Contains(t)) return; if (Tabs.Count == 1) { if (Small || (Opts.On("tab.closelast") && App.Windows.Count > 1) || (Opts.On("tab.closelast") && t.IsStart)) { _leaveOk = true; Close(); return; } Bury(t); var n = new Tab(Profile, Private) { Win = this }; Tabs.Add(n); Remove(t); Select(n); return; }
            Bury(t); var next = t == Cur ? NextAfter(t) : null; Remove(t); if (next != null) { Select(next); } else { ShowCur(); Strip.Relayout(); } App.Touch();
        }
        Tab NextAfter(Tab t) { var v = VisibleTabs(); if (v.Count <= 1) return Tabs.FirstOrDefault(x => x != t); int i = v.IndexOf(t); Tab R() => i + 1 < v.Count ? v[i + 1] : v[i - 1]; Tab L() => i > 0 ? v[i - 1] : v[i + 1]; var sp = SplitOf(t); if (sp != null) return sp.L.First(x => x != t); switch (Opts.Str("tab.after")) { case "left": return L(); case "right": return R(); case "recent": return _recent.FirstOrDefault(x => x != t && v.Contains(x)) ?? R(); default: if (i + 1 < v.Count && v[i + 1].Parent == t.Parent && t.Parent != null) return v[i + 1]; if (t.Parent != null && v.Contains(t.Parent)) return t.Parent; return R(); } }
        void Remove(Tab t) { foreach (var c in Tabs.Where(x => x.Parent == t)) c.Parent = t.Parent; var s = SplitOf(t); if (s != null) { s.L.Remove(t); if (s.L.Count < 2) Splits.Remove(s); } Tabs.Remove(t); _recent.Remove(t); if (Strip.Sel.Remove(t) && _set.Length == 0) PicksChanged(); if (Cur == t) Cur = null; Thumbs.Drop(t); Shots.Drop(t); t.Close(); }
        public void Duplicate(Tab t, bool front) { if (t == null) return; if (t.Gone != null) { Open(t.Url, t, front); return; } var d = PackTab(t); var n = UnpackTab(d); n.Pinned = false; n.Space = t.Space; n.Group = t.Group; n.Box = t.Box; Tabs.Insert(Math.Max(Tabs.IndexOf(t) + 1, Tabs.Count(x => x.Pinned)), n); if (front) Select(n); else Strip.Relayout(); }
        public void Pin(Tab t) { if (t == null) return; t.Pinned = !t.Pinned; t.Group = null; t.Parent = null; Tidy(); Strip.Relayout(); App.Touch(); }
        /// <summary>고정 탭은 맨 앞, 같은 묶음은 붙어 있게</summary>
        void Tidy() { var l = Tabs.Where(t => t.Pinned).ToList(); var done = new HashSet<Group>(); foreach (var t in Tabs.Where(t => !t.Pinned)) { if (t.Group == null) l.Add(t); else if (done.Add(t.Group)) l.AddRange(Tabs.Where(x => !x.Pinned && x.Group == t.Group)); } Tabs.Clear(); Tabs.AddRange(l); }
        public void MoveTabs(List<Tab> l, Tab before, Tab after) { if (!Compact && TabsPos != "top" && Opts.On("tabs.tree")) l = l.SelectMany(t => new[] { t }.Concat(Tabs.Where(x => x != t && Under(x, t)))).Distinct().ToList();   /* 나무 모양: 딸린 탭도 함께 */ if (before != null && l.Contains(before)) { var v = VisibleTabs(); int i = v.IndexOf(before); before = v.Skip(i).FirstOrDefault(x => !l.Contains(x)); } var g = before != null && after != null && before.Group == after.Group && !before.Pinned ? before.Group : null; foreach (var t in l) { Tabs.Remove(t); t.Group = g; if (t.Parent != null && !l.Contains(t.Parent)) t.Parent = null; bool pinZone = before?.Pinned ?? false; if (t.Pinned && !pinZone && before != null) t.Pinned = false; } int at = before == null ? Tabs.Count : Tabs.IndexOf(before); Tabs.InsertRange(at, l); Tidy(); Strip.Relayout(); App.Touch(); }
        public void Shift(int d) { var v = VisibleTabs().Where(t => t.Pinned == Cur.Pinned).ToList(); int i = v.IndexOf(Cur) + d; if (i < 0 || i >= v.Count) return; Tabs.Remove(Cur); int at = Tabs.IndexOf(v[i]) + (d > 0 ? 1 : 0); Tabs.Insert(at, Cur); Cur.Group = v[i].Group; Tidy(); Strip.Relayout(); }
        public void Cycle(int d, bool wrap) { var v = VisibleTabs(); if (v.Count < 2) return; int i = v.IndexOf(Cur) + d; if (!wrap && (i < 0 || i >= v.Count)) return; Select(v[(i + v.Count) % v.Count]); } public void LastTab() { var t = _recent.Skip(1).FirstOrDefault(); if (t != null) Select(t); } public void Nth(int n) { var v = VisibleTabs(); if (v.Count == 0) return; Select(n == 9 ? v[v.Count - 1] : n <= v.Count ? v[n - 1] : Cur); }
        public void CloseOthers(Tab t) => CloseMany(VisibleTabs().Where(x => x != t && !x.Pinned).ToList()); public void CloseAfter(Tab t) { var v = VisibleTabs(); CloseMany(v.Skip(v.IndexOf(t) + 1).Where(x => !x.Pinned).ToList()); } public void CloseDuplicates() { var seen = new HashSet<string>(); var l = new List<Tab>(); foreach (var t in VisibleTabs().OrderByDescending(t => t == Cur).ThenByDescending(t => t.Pinned).ThenByDescending(t => t.Seen)) if (!seen.Add(t.Url + "|" + t.Box) && !t.Pinned) l.Add(t); if (l.Count == 0) Toast(I18n.T("겹치는 탭이 없습니다")); else CloseMany(l); }
        static readonly string[] GColors = { "#3B82F6", "#E2703A", "#2E9E6B", "#8B5CF6", "#D9468F", "#C79A1B", "#0EA5B7", "#7A7F87" };
        public void GroupTabs(List<Tab> l, string name = "") { l = l.Where(t => !t.Pinned).ToList(); if (l.Count == 0) return; var g = new Group { Name = name, Color = Skin.Hex(GColors[Tabs.Select(t => t.Group).Where(x => x != null).Distinct().Count() % GColors.Length]) }; foreach (var t in l) t.Group = g; Tidy(); Strip.Relayout(); App.Touch(); } public void GroupSel() { GroupTabs(Strip.Sel.Count > 1 ? Tabs.Where(Strip.Sel.Contains).ToList() : new List<Tab> { Cur }); Unpick(); }
        /// <summary>방문 경로의 한 가지를 탭 묶음으로. 처음 탭만 읽고 나머지는 볼 때 읽음</summary>
        public void OpenBranch(List<Node> l, string name)
        {
            if (Private) { var w = App.Windows.FirstOrDefault(x => !x.Private && x.Profile == Profile) ?? App.NewWindow(Profile, false); w.OpenBranch(l, name); return; } var map = new Dictionary<string, Tab>(); var ts = new List<Tab>(); foreach (var n in l.Take(60)) { var t = new Tab(Profile, false) { Win = this, Space = SpaceId, Node = n.Id, NodeUrl = n.U }; t.Init(n.U, n.T); if (map.TryGetValue(n.P, out var p)) t.Parent = p; map[n.Id] = t; ts.Add(t); Tabs.Add(t); } if (ts.Count == 0) return; if (ts.Count > 1) GroupTabs(ts, name); Select(ts[0]); Toast(l.Count > 60 ? I18n.T("앞의 60곳만 열었습니다") : I18n.F("탭 {0}개를 묶음으로 열었습니다", ts.Count));
        }
        public void GroupBySite() { foreach (var g in VisibleTabs().Where(t => !t.Pinned && Urls.IsWeb(t.Url)).GroupBy(t => t.Site).Where(g => g.Count() > 1).ToList()) GroupTabs(g.ToList(), g.Key.Split('.')[0]); } public void Ungroup(Tab t) { if (t?.Group == null) return; var g = t.Group; foreach (var x in Tabs.Where(x => x.Group == g)) x.Group = null; Strip.Relayout(); App.Touch(); } public void SortTabs() { var v = VisibleTabs().Where(t => !t.Pinned).ToList(); foreach (var t in v) Tabs.Remove(t); Tabs.AddRange(v.OrderBy(t => t.Site).ThenBy(t => t.ShownTitle)); Tidy(); Strip.Relayout(); }
        public async void SleepOthers() { int n = 0; foreach (var t in Tabs.Where(t => !IsShown(t) && t.State == TabState.Live).ToList()) if (await t.Sleep()) n++; Toast(I18n.F("탭 {0}개를 쉬게 했습니다", n)); }
        // 다른 창으로
        public void TakeOver(Tab t, int at) { var o = t.Win; if (o == this) return; bool cur = o.Cur == t; var nx = cur && o.Tabs.Count > 1 ? o.NextAfter(t) : null; var s = o.SplitOf(t); if (s != null) { s.L.Remove(t); if (s.L.Count < 2) o.Splits.Remove(s); } foreach (var c in o.Tabs.Where(x => x.Parent == t)) c.Parent = t.Parent; o.Tabs.Remove(t); o._recent.Remove(t); o.Strip.Sel.Remove(t); if (cur) o.Cur = null; t.Win = this; t.Parent = null; t.Group = null; t.Space = SpaceId; Tabs.Insert(Math.Max(0, Math.Min(at, Tabs.Count)), t); Tidy(); Adopt(t); if (o.Tabs.Count == 0) o.Close(); else { if (nx != null) o.Select(nx); o.Strip.Relayout(); if (o.Compact) o.Deck.Relayout(); } Strip.Relayout(); if (Compact) Deck.Relayout(); App.Touch(); }
        public void TearOff(List<Tab> l, Point at) { var w = App.NewWindow(Profile, Private, new Rectangle(at.X - D(160), at.Y - D(20), Width, Height), false); int i = 0; foreach (var t in l.ToList()) w.TakeOver(t, i++); w.Select(l[0]); w.ShowSoon(); }

        // ── 분할 ──
        public void SplitWith(Tab a, Tab b, bool rows = false) { if (a == b || a == null || b == null) return; var s = SplitOf(a); if (s == null) Splits.Add(s = new Split { L = { a }, Rows = rows }); if (!s.L.Contains(b) && s.L.Count >= 4) { Toast(I18n.T("한 번에 4칸까지 나란히 볼 수 있습니다")); return; } var o = SplitOf(b); if (o != null && o != s) { o.L.Remove(b); if (o.L.Count < 2) Splits.Remove(o); } if (!s.L.Contains(b)) { s.L.Add(b); } if (Cur != a) Select(a); ShowCur(); Strip.Relayout(); App.Touch(); }
        public void LayoutPanes(int count, bool rows)
        {
            var active = Cur;
            if (active == null || Small || count < 2 || count > 4) return;
            var group = SplitOf(active);
            if (Entry.Visible) Entry.Shut(false);
            if (Bar.Addr.Editing) Bar.Addr.End(false);
            var panes = group == null ? new List<Tab> { active } : group.L.ToList();
            // Keep the current page even when it was the last pane in a larger grid.
            while (panes.Count > count) panes.RemoveAt(panes.FindLastIndex(t => t != active));
            var visible = VisibleTabs();
            foreach (var t in visible.Where(Strip.Sel.Contains).Concat(_recent).Concat(visible))
            {
                if (panes.Count >= count) break;
                if (!panes.Contains(t) && visible.Contains(t) && !t.Floating && SplitOf(t) == null && t != Side.WebTab)
                    panes.Add(t);
            }
            while (panes.Count < count) panes.Add(Open(Tab.Start, active, false));
            if (group == null) Splits.Add(group = new Split());
            foreach (var t in group.L.Except(panes)) t.SetShown(false);
            group.L.Clear();
            group.L.AddRange(panes);
            group.Rows = rows;
            group.A = group.B = .5;
            Unpick();
            ShowCur();
            Strip.Relayout();
            App.Touch();
        }
        public void SplitMenuOrToggle() { if (SplitOf(Cur) != null) { Unsplit(); return; } if (Strip.Sel.Count > 1) { var l = Tabs.Where(Strip.Sel.Contains).Take(4).ToList(); foreach (var t in l.Skip(1)) SplitWith(l[0], t); Unpick(); return; } var b = _recent.FirstOrDefault(t => t != Cur && SplitOf(t) == null && t.Space == SpaceId) ?? Open(Tab.Start, Cur, false); SplitWith(Cur, b); }
        public void CompareToggle() => Compare.Toggle(this, _recent.FirstOrDefault(t => t != Cur && Urls.IsWeb(t.Url) && t.Space == SpaceId));
        public void Unsplit() { var s = SplitOf(Cur); if (s == null) return; var l = s.L.ToList(); Splits.Remove(s); foreach (var t in l) if (t != Cur) t.SetShown(false); ShowCur(); Strip.Relayout(); App.Touch(); } public void TurnSplit() { var s = SplitOf(Cur); if (s != null) { s.Rows = !s.Rows; _stage.Arrange(); } } public void NextPane() { var s = SplitOf(Cur); if (s == null) return; FocusIn(s.L[(s.L.IndexOf(Cur) + 1) % s.L.Count]); FocusPage(); }
        void FocusIn(Tab t) { if (t == null || Cur == t || !Tabs.Contains(t)) return; if (IsShown(t) && Side.WebTab != t) { Cur = t; _recent.Remove(t); _recent.Insert(0, t); _info.Set(t.Bars); Layout2(); Strip.Relayout(); Bar.Relayout(); Bar.Addr.Invalidate(); Text = t.ShownTitle + " - ConNet"; } }
        public void PageFocused(Tab t) { _toast_hide(); if (Cmd.Visible) Cmd.Visible = false; if (Entry.Visible) Entry.Shut(false); if (Bar.Addr.Editing) Bar.Addr.End(false); FocusIn(t); } void _toast_hide() { _hint.Off(); }
        // ── 작업 공간 ──
        public void SetSpace(string id) { if (SpaceId == id || Spaces.All(s => s.Id != id)) return; var o = Spaces.First(s => s.Id == SpaceId); o.Last = Cur?.Id ?? ""; SpaceId = id; var v = Tabs.Where(t => t.Space == id).ToList(); var l = v.FirstOrDefault(t => t.Id == Spaces.First(s => s.Id == id).Last) ?? v.FirstOrDefault(); if (l == null) Open(Tab.Start, null, true); else Select(l); Strip.Relayout(); Toast(I18n.F("작업 공간: {0}", SpaceName(id))); App.Touch(); }
        public string SpaceName(string id) { var s = Spaces.FirstOrDefault(x => x.Id == id); return s == null || s.Name.Length == 0 ? I18n.T("기본") : s.Name; } public void CycleSpace(int d) { if (Spaces.Count > 1) SetSpace(Spaces[(Spaces.FindIndex(s => s.Id == SpaceId) + d + Spaces.Count) % Spaces.Count].Id); } public string AddSpace(string name) { var s = new Space { Id = Guid.NewGuid().ToString("N").Substring(0, 6), Name = name }; Spaces.Add(s); return s.Id; }

        // ── 세션 ──
        static Dictionary<string, object> PackTab(Tab t) { var d = MiniJson.O("u", t.Url, "t", t.Title); if (t.Pinned) d["pin"] = true; if (t.Muted) d["mute"] = true; if (t.Vol != 100) d["vol"] = (double)t.Vol; if (t.Bal != 0) d["bal"] = (double)t.Bal; if (t.Box.Length > 0) d["box"] = t.Box; if (t.Space.Length > 0) d["sp"] = t.Space; if (!float.IsNaN(t.NX)) { d["nx"] = Math.Round((double)t.NX); d["ny"] = Math.Round((double)t.NY); } if (t.Node.Length > 0) { d["nd"] = t.Node; d["nu"] = t.NodeUrl; } if (t.ScrollY > 0) d["y"] = (double)t.ScrollY; if (t.Group != null) d["g"] = t.Group.Id; if (t.Folded) d["fold"] = true; d["seen"] = J.Ms(t.Seen); var p = t.AllPast(); if (p.Count > 0) d["past"] = J.List(p.Skip(Math.Max(0, p.Count - 20)).Select(h => (object)new List<object> { h.Url, h.Title ?? "" })); var n = t.AllNext(); if (n.Count > 0) d["next"] = J.List(n.Take(10).Select(h => (object)new List<object> { h.Url, h.Title ?? "" })); return d; }
        Tab UnpackTab(Dictionary<string, object> d) { var t = new Tab(Profile, Private) { Win = this, Pinned = d.B("pin"), Muted = d.B("mute"), Vol = (int)Math.Max(0, Math.Min(100, d.N("vol", 100))), Bal = (int)Math.Max(-100, Math.Min(100, d.N("bal"))), Box = Profile.BoxOf(d.S("box")) != null ? d.S("box") : "", Space = d.S("sp"), ScrollY = (int)d.N("y"), Folded = d.B("fold"), Node = d.S("nd"), NodeUrl = d.S("nu") }; string u = d.S("u", Tab.Start); bool old = Own.Of(u) != null; u = Own.Of(u) ?? u; t.Init(Remote.OpenOk(u) || u.StartsWith("view-source:") ? u : Tab.Start, old ? null : d.S("t")); if (d.ContainsKey("nx")) { t.NX = (float)d.N("nx"); t.NY = (float)d.N("ny"); } if (d.N("seen") > 0) t.Seen = J.Time(d.N("seen")).ToUniversalTime(); void H(string k, List<Hop> to) { foreach (var x in d.L(k).OfType<List<object>>()) if (x.Count > 0 && x[0] is string s0 && (Own.Of(s0) ?? s0) is string s && (Remote.OpenOk(s) || s == Tab.Start)) to.Add(new Hop { Url = s, Title = x.Count > 1 ? x[1] as string : "" }); } H("past", t.Past); H("next", t.Next); return t; }
        public Dictionary<string, object> Pack() { var Tabs = this.Tabs.Where(t => t.Gone == null).ToList(); var r = WindowState == FormWindowState.Normal && !FullView ? Bounds : FullView ? _beforeR : RestoreBounds; var gs = Tabs.Select(t => t.Group).Where(g => g != null).Distinct(); return MiniJson.O("x", (double)r.X, "y", (double)r.Y, "w", (double)r.Width, "h", (double)r.Height, "max", FullView ? _before == FormWindowState.Maximized : WindowState == FormWindowState.Minimized ? _wasMax : WindowState == FormWindowState.Maximized, "profile", Profile.Id, "space", SpaceId, "spaces", J.List(Spaces.Select(s => (object)MiniJson.O("id", s.Id, "n", s.Name))), "side", Side.Visible ? Side.Page : "", "cur", (double)Math.Max(0, Tabs.IndexOf(Cur)), "groups", J.List(gs.Select(g => (object)MiniJson.O("id", g.Id, "n", g.Name, "c", Skin.Hex(g.Color), "f", g.Folded))), "splits", J.List(Splits.Where(s => s.L.All(t => t.Gone == null)).Select(s => (object)MiniJson.O("l", J.List(s.L.Select(t => (object)(double)Tabs.IndexOf(t))), "r", s.Rows))), "tabs", J.List(Tabs.Select(t => { var d = PackTab(t); if (t.Parent != null && t.Parent.Gone == null) d["par"] = (double)Tabs.IndexOf(t.Parent); return (object)d; }))); }
        public void Unpack(Dictionary<string, object> d)
        {
            var r = new Rectangle((int)d.N("x"), (int)d.N("y"), (int)d.N("w"), (int)d.N("h")); if (r.Width > 200 && r.Height > 150 && Screen.AllScreens.Any(s => { var q = Rectangle.Intersect(s.WorkingArea, r); return q.Width > 120 && q.Height > 80; })) { var wa = Screen.FromRectangle(r).WorkingArea; if (r.Height > wa.Height) r.Height = wa.Height; if (r.Width > wa.Width) r.Width = wa.Width; if (r.Bottom > wa.Bottom && r.Height + D(40) > wa.Height) r.Y = Math.Max(wa.Y, wa.Bottom - r.Height); Bounds = r; }   /* 화면보다 커진 채로 저장된 창은 화면에 맞춤 */ if (d.B("max")) WindowState = FormWindowState.Maximized; Spaces.Clear(); foreach (var s in d.Objs("spaces")) Spaces.Add(new Space { Id = s.S("id"), Name = s.S("n") }); if (Spaces.All(s => s.Id != "")) Spaces.Insert(0, new Space()); var gs = d.Objs("groups").GroupBy(g => g.S("id")).ToDictionary(g => g.Key, g => new Group { Id = g.Key, Name = g.First().S("n"), Color = Skin.Hex(g.First().S("c")), Folded = g.First().B("f") });
            var l = d.Objs("tabs").Take(2000).ToList(); foreach (var o in l) { var t = UnpackTab(o); if (gs.TryGetValue(o.S("g"), out var g)) t.Group = g; if (Spaces.All(s => s.Id != t.Space)) t.Space = ""; Tabs.Add(t); } for (int i = 0; i < l.Count; i++) { int p = (int)l[i].N("par", -1); if (p >= 0 && p < i) Tabs[i].Parent = Tabs[p]; } foreach (var s in d.Objs("splits")) { var x = s.L("l").OfType<double>().Select(v => (int)v).Where(v => v >= 0 && v < Tabs.Count).Distinct().Select(v => Tabs[v]).ToList(); if (x.Count > 1 && x.Count <= 4) Splits.Add(new Split { L = x, Rows = s.B("r") }); }
            SpaceId = Spaces.Any(s => s.Id == d.S("space")) ? d.S("space") : ""; int c = (int)d.N("cur"); if (Tabs.Count == 0) return; Cur = c >= 0 && c < Tabs.Count ? Tabs[c] : Tabs[0]; if (!(Cur.Pinned && Cur.Space == "")) SpaceId = Cur.Space;   /* 어디서나 보이는 고정 탭이면 보던 작업 공간 그대로 */ _recent.Add(Cur); if (d.S("side").Length > 0 && !d.S("side").StartsWith("web:")) { Side.Visible = true; Side.Go(d.S("side")); } Layout2();
        }

        // ── 보이는 말 ──
        void StatusText(string s) { if (!Opts.On("status.bubble") || string.IsNullOrEmpty(s) || _pageFull) { _status.Off(); return; } s = Urls.Pretty(s, true); var a = _stage.Bounds; var n = _status.Need(s, Math.Max(D(200), a.Width * 6 / 10)); _status.Put(s, new Rectangle(a.X, a.Bottom - n.Height, n.Width, n.Height), 0); }
        public void Toast(string s, string btn = null, Action act = null, int ms = 0, bool near = false) { if (!IsHandleCreated || IsDisposed) return; _pickNote = false; _toast.Btn = btn; _toast.Click2 = act; var a = _stage.Bounds; var n = _toast.Need(s, a.Width - D(40)); _toast.Put(s, near ? Near(a, n) : new Rectangle(a.X + (a.Width - n.Width) / 2, a.Bottom - n.Height - D(28), n.Width, n.Height), ms > 0 ? ms : btn != null ? 7000 : 3500); LastToast = s; } public string LastToast = ""; public void ToastDo() { var a = _toast.Click2; _toast.Off(); a?.Invoke(); }
        readonly Timer _hintT = new Timer { Interval = 550 }; string _hs; Point _hp; public string HintText => _hint.Visible ? _hs : ""; public void Hint(string s, Point screen) { _hintT.Stop(); if (s == null) { _hint.Off(); return; } _hs = s; _hp = screen; if (_hint.Visible) HintNow(); else _hintT.Start(); } void HintNow() { var n = _hint.Need(_hs, D(420)); var p = PointToClient(_hp); _hint.Put(_hs, new Rectangle(Math.Max(D(4), Math.Min(p.X, ClientSize.Width - n.Width - D(4))), Compact && !Deck.AtTop && !Deck.Vert ? Math.Min(p.Y, Deck.Top) - n.Height - D(4) : Math.Min(p.Y + D(2), ClientSize.Height - n.Height), n.Width, n.Height), 6000); }
        public void Front() { if (App.Quiet) return; if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal; Show(); Activate(); }
        /// <summary>숨기는 입력 칸에 글쇠가 남지 않게 (남으면 친 글이 보이지 않는 칸으로 들어감)</summary>
        public void Unfocus(Control box) { if (!box.Focused) return; ActiveControl = null; if (box.Focused) Focus(); }
        // 주소 칸에서 누른 Enter 를 떼기 전에 페이지로 옮겨 가면, 되풀이된 Enter 가 떠나는 페이지의 검색 칸이나 링크를 눌러 친 주소를 밀어냄 → 뗀 뒤에 옮김
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int k); internal static Func<bool> Held = () => !App.Quiet && (GetAsyncKeyState(13) & 0x8000) != 0; Timer _afterKey; int _keyAt;
        public void FocusAfterKey() { if (!Held()) { FocusPage(); return; } _keyAt = Environment.TickCount; if (_afterKey == null) { _afterKey = new Timer { Interval = 25 }; _afterKey.Tick += (s, e) => { if (Held() && Environment.TickCount - _keyAt < 5000) return; _afterKey.Stop(); if (!IsDisposed && !Bar.Addr.Editing && !_typing()) FocusPage(); }; } _afterKey.Start(); }
        public void FocusPage() { if (_ask.Visible) { _ask.Focus(); return; } if (Cur?.C != null && Cur.Card == null) Cur.Focus(); else if (IsHandleCreated) { if (_notice.Visible && _notice.Tab == Cur && Cur?.Card?.Buttons != null) _notice.Focus(); else ActiveControl = null; } }
        /// <summary>안전하지 않은 페이지에 비밀번호를 넣기 전에 물음. 기본은 넣지 않음</summary>
        public bool AskPlain(string text, string yes) { LastAsk = text; return App.Quiet ? AskAnswer : Dialogs.Confirm(this, text, yes, "취소", true); } public string LastAsk = ""; public bool AskAnswer; public NoticeView NoticeB => _notice;
        public void EditAddress(string text = null, bool select = true) { if (Compact) { if (Deck.Visible) { Deck.Reveal(); Views.Shut(); Entry.Open(text); } return; } if (!Bar.Visible) return; Bar.Addr.Begin(text, select); }
        public void WakeShown() { if (Visible && WindowState != FormWindowState.Minimized) foreach (var t in Shown().Concat(new[] { Side.Visible ? Side.WebTab : null, PeekV.T }).Where(t => t != null).ToList()) t.SetShown(true); }
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow(); public bool OnOtherScreen() { try { return Visible && WindowState != FormWindowState.Minimized && Screen.FromHandle(GetForegroundWindow()).DeviceName != Screen.FromHandle(Handle).DeviceName; } catch { return false; } }
        // ── 전체 화면 ──
        public void ToggleFull() => SetFull(!FullView, false); public void PageFull(Tab t, bool on) { if (t == Cur && !t.Floating) SetFull(on, true); }
        void SetFull(bool on, bool page) { if (on) { if (!FullView) { _before = WindowState; _beforeR = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds; } _pageFull = page; FullView = true; WindowState = FormWindowState.Normal; Bounds = Screen.FromControl(this).Bounds; } else { if (!FullView) return; if (page && !_pageFull) return; FullView = false; _pageFull = false; Bounds = _beforeR; WindowState = _before; } SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0, 0x37); Layout2(); Bar.Relayout(); Strip.Relayout(); if (on && !page) Toast(I18n.F("전체 화면입니다. {0} 로 돌아옵니다", Keymap.Show("fullscreen"))); }

        // ── 키 ──
        static readonly HashSet<Keys> Yield = new HashSet<Keys> { Keys.Control | Keys.Up, Keys.Control | Keys.G, Keys.Control | Keys.M, Keys.Alt | Keys.B, Keys.Alt | Keys.S, Keys.Alt | Keys.P };
        public bool HandleKey(Keys k, bool fromPage, bool repeat)
        {
            if (Deck.Quick.On && Deck.Quick.Key(k)) return true; if (Views.Visible && !fromPage && Views.Key(k)) return true; if (_ask.Visible && _ask.Focused && _ask.Key(k)) return true; if (FillB.Visible && FillB.Key(k)) return true;
            if (k == Keys.Delete && !fromPage && Strip.Focused && Cur != null) { ClosePicked(Picked > 1 ? null : Cur); return true; }
            if (k == Keys.Escape) { if (PeekV.T != null) { PeekV.Shut(); return true; } if (FindB.Visible && !FindB.Box.Focused) { FindB.Close(); return true; } if (Strip.Sel.Count > 1 && !_typing()) { Unpick(); if (!fromPage) return true; } if (_pageFull) { if (fromPage && Cur?.Full == true) return false; Cur?.ExitFull(); SetFull(false, true); return true; } if (Cur != null && Cur.Loading && fromPage) { Cur.Stop(); return false; } if (FullView && !fromPage) { SetFull(false, false); return true; } return false; }
            if (fromPage && Cur?.Editing == true && Yield.Contains(k)) return false;   // 글을 쓰는 칸 · 온라인 표에서는 페이지가 쓰는 글쇠
            if (!Keymap.Allowed(k)) return false; string id = Keymap.Find(k); if (id == null) return false; if (repeat && !new[] { "nexttab", "prevtab", "zoomin", "zoomout", "findnext", "findprev", "back", "forward" }.Contains(id)) return true; if (fromPage) BeginInvoke((Action)(() => Actions.Run(this, id))); else Actions.Run(this, id); return true;
        }
        // 빈 페이지에서 글자를 치면 바로 한 줄이 열림
        protected override void OnKeyPress(KeyPressEventArgs e) { base.OnKeyPress(e); if (e.Handled || Views.Visible || Cur == null || !Cur.IsStart || _typing() || char.IsControl(e.KeyChar) || e.KeyChar == ' ') return; e.Handled = true; EditAddress(e.KeyChar.ToString(), false); }
        protected override bool ProcessCmdKey(ref Message m, Keys k) { if (HandleKey(k, false, ((long)m.LParam & 0x40000000) != 0)) return true; return base.ProcessCmdKey(ref m, k); }
        // 빈 새 탭에서 바로 한글을 치면: 글자를 받을 칸이 없어 조합 창이 엉뚱한 곳에 뜨므로, 입력 칸을 열고 거기서 이어 치게 함
        protected override void WndProc(ref Message m) { if (m.Msg == 0x10D && Cur != null && Cur.IsStart && !_typing() && !Views.Visible) { BeginInvoke((Action)(() => { if (!_typing()) EditAddress(""); })); return; } if (m.Msg == 0x11 && App.QueryEnd()) { } if (m.Msg == 0x16) App.EndSession(m.WParam != IntPtr.Zero); if (m.Msg == 0x319) { int c = (int)(((long)m.LParam >> 16) & 0xFFF); if (c == 1) { Cur?.Back(); m.Result = (IntPtr)1; return; } if (c == 2) { Cur?.Forward(); m.Result = (IntPtr)1; return; } } base.WndProc(ref m); }
        protected override void OnPaint(PaintEventArgs e) { e.Graphics.Clear(Skin.Cur.Window); if (Small) PaintCaps(e.Graphics, BackColor); }
    }

    /// <summary>페이지가 놓이는 곳: 한 칸 또는 2~4칸</summary>
    public sealed class Stage : Ctl
    {
        readonly BrowserForm _w; int _grab; public Stage(BrowserForm w) { _w = w; }
        protected override void OnResize(EventArgs e) { base.OnResize(e); Arrange(); }
        Rectangle[] Cells(Split s) { int W = Width, H = Height, g = D(6), n = s.L.Count; if (n == 2) return s.Rows ? new[] { new Rectangle(0, 0, W, (int)(H * s.A) - g / 2), new Rectangle(0, (int)(H * s.A) + g / 2, W, H - (int)(H * s.A) - g / 2) } : new[] { new Rectangle(0, 0, (int)(W * s.A) - g / 2, H), new Rectangle((int)(W * s.A) + g / 2, 0, W - (int)(W * s.A) - g / 2, H) }; int x = (int)(W * s.A), y = (int)(H * s.B); if (n == 3) return s.Rows ? new[] { new Rectangle(0, 0, W, y - g / 2), new Rectangle(0, y + g / 2, x - g / 2, H - y - g / 2), new Rectangle(x + g / 2, y + g / 2, W - x - g / 2, H - y - g / 2) } : new[] { new Rectangle(0, 0, x - g / 2, H), new Rectangle(x + g / 2, 0, W - x - g / 2, y - g / 2), new Rectangle(x + g / 2, y + g / 2, W - x - g / 2, H - y - g / 2) }; return new[] { new Rectangle(0, 0, x - g / 2, y - g / 2), new Rectangle(x + g / 2, 0, W - x - g / 2, y - g / 2), new Rectangle(0, y + g / 2, x - g / 2, H - y - g / 2), new Rectangle(x + g / 2, y + g / 2, W - x - g / 2, H - y - g / 2) }; }
        public void Arrange()
        {
            if (_w.Cur == null || Controls.Count == 0) return; var sv = Controls.OfType<StartView>().ToList(); var st = sv[0]; int more = 0; var no = Controls.OfType<NoticeView>().First(); var l = _w.Shown(); var sp = _w.SplitOf(_w.Cur); var cells = sp == null ? new[] { ClientRectangle } : Cells(sp); bool start = false, notice = false; int i = 0; foreach (var t in l) { var r = cells[Math.Min(i++, cells.Length - 1)]; if (sp != null) { r.Inflate(-D(2), -D(2)); } if (t.Card != null && (!notice || t == _w.Cur)) { no.Tab = t; no.Bounds = r; notice = true; if (t.Pane != null && t.Pane.Parent == this) t.Pane.Visible = false; no.Invalidate(); continue; } if (t.IsStart) { var v = st; if (start) { if (sv.Count <= ++more) { v = new StartView(_w); Controls.Add(v); sv.Add(v); } v = sv[more]; } start = true; v.For = t; v.Bounds = r; v.Visible = true; v.Invalidate(); continue; } if (t.Pane != null && t.Pane.Parent == this) { if (t.Pane.Bounds != r) t.Pane.Bounds = r; t.Pane.Visible = true; } }
            foreach (var p in Controls.OfType<WebPane>()) if (!l.Any(t => t.Pane == p && t.Card == null)) p.Visible = false; for (int z = 0; z < sv.Count; z++) sv[z].Visible = start && z <= more; no.Visible = notice; if (start) st.Invalidate(); if (notice) no.BringToFront(); var ab = _w.AskB; int q = l.FindIndex(t => t.Ask != null); if (q >= 0) { ab.Put(l[q], cells[Math.Min(q, cells.Length - 1)]); ab.BringToFront(); } else ab.Off(); Invalidate();
        }
        public void Tick2() { if (_w.SplitOf(_w.Cur) != null) Invalidate(); }
        protected override void OnPaint(PaintEventArgs e) { var g = e.Graphics; g.Clear(S.Dark || S.Claude ? S.Surface : Color.White); var s = _w.SplitOf(_w.Cur); if (s == null) return; g.Clear(S.Window); var c = Cells(s); int i = s.L.IndexOf(_w.Cur); if (i >= 0 && i < c.Length) G.Box(g, S.Accent, c[i], 0, D(2)); }
        int Hit(Point p) { var s = _w.SplitOf(_w.Cur); if (s == null) return 0; int x = (int)(Width * s.A), y = (int)(Height * s.B); if (s.L.Count == 2) return s.Rows ? (Math.Abs(p.Y - (int)(Height * s.A)) < D(6) ? 1 : 0) : Math.Abs(p.X - x) < D(6) ? 1 : 0; return (Math.Abs(p.X - x) < D(6) ? 1 : 0) | (Math.Abs(p.Y - y) < D(6) ? 2 : 0); }
        protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); var s = _w.SplitOf(_w.Cur); if (s == null) { Cursor = Cursors.Default; return; } int h = _grab != 0 ? _grab : Hit(e.Location); bool two = s.L.Count == 2 && s.Rows; Cursor = h == 3 ? Cursors.SizeAll : h == 2 || (h == 1 && two) ? Cursors.SizeNS : h == 1 ? Cursors.SizeWE : Cursors.Default; if (_grab == 0) return; double fx = Math.Max(.15, Math.Min(.85, (double)e.X / Width)), fy = Math.Max(.15, Math.Min(.85, (double)e.Y / Height)); if (s.L.Count == 2) s.A = s.Rows ? fy : fx; else { if ((_grab & 1) != 0) s.A = fx; if ((_grab & 2) != 0) s.B = fy; } Arrange(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); _grab = e.Button == MouseButtons.Left ? Hit(e.Location) : 0; } protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); _grab = 0; if (e.Button == MouseButtons.Right && Hit(e.Location) != 0) _w.MultiViewPicker(); App.Touch(); }
    }
}
