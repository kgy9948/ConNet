// 탭의 엔진 사건: 이동 · 제목 · 아이콘 · 새 창 · 권한 · 내려받기 · 오른쪽 메뉴 · 전체 화면 · 오류
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        string _ours = "", _navUrl = "", _upFrom = ""; bool _redirecting; Timer _upTimer; ulong _navId;
        static readonly HashSet<string> HttpOk = new HashSet<string>();   // 이번 실행 동안 http 로 열기로 한 호스트
        static readonly HashSet<string> BlockOk = new HashSet<string>();   // '그래도 열기' 를 누른 호스트

        void Hook()
        {
            var w = W; var s = w.Settings; var my = C;   // 세워 둔 옛 엔진(받기가 남은 것)의 소식은 듣지 않음
            s.AreBrowserAcceleratorKeysEnabled = false; s.IsStatusBarEnabled = false; s.AreHostObjectsAllowed = false; s.IsWebMessageEnabled = Inside; s.IsSwipeNavigationEnabled = false; s.IsPinchZoomEnabled = true; s.IsZoomControlEnabled = true; s.AreDevToolsEnabled = !Inside; s.AreDefaultScriptDialogsEnabled = false; s.IsBuiltInErrorPageEnabled = Inside; s.HiddenPdfToolbarItems = (CoreWebView2PdfToolbarItems)0x1FFF;
            s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = Opts.On("autofill") && !Private && !Inside; s.IsReputationCheckingRequired = Opts.On("smartscreen");
            try { w.Profile.PreferredColorScheme = Scheme(); w.Profile.DefaultDownloadFolderPath = Paths.Downloads; if (!Inside) { w.Profile.IsPasswordAutosaveEnabled = false; w.Profile.IsGeneralAutofillEnabled = Opts.On("autofill"); w.Profile.PreferredTrackingPreventionLevel = Opts.Str("cookies") == "all" ? CoreWebView2TrackingPreventionLevel.Basic : CoreWebView2TrackingPreventionLevel.Balanced; } } catch { }
            w.IsMuted = Muted; C.AcceleratorKeyPressed += OnKey; C.GotFocus += (o, e) => Win?.PageFocused(this); C.ZoomFactorChanged += (o, e) => { if (C != null && Math.Abs(C.ZoomFactor - Zoom) > 0.004) SetZoom(C.ZoomFactor); };
            w.NavigationStarting += (o, e) => { if (C == my) OnStarting(o, e); }; w.SourceChanged += (o, e) => { if (C != my) return; string u = Pages.Outer(W.Source); if (u.Length == 0 || u == "about:blank" && Url != u && _navUrl != u) return; SetUrl(u); };
            w.DOMContentLoaded += (o, e) => { if (C == my) Frames(); }; w.FrameNavigationCompleted += (o, e) => { if (C == my) FramesSoon(); }; w.ContentLoading += (o, e) => { if (C != my) return; if (!e.IsErrorPage) Attach(); if (Notice != null && Notice.Kind != "crash") { Notice = null; Touch("notice"); } }; w.HistoryChanged += (o, e) => { if (C == my) PullHistory(); }; w.DocumentTitleChanged += (o, e) => { if (C != my) return; Title = Inside ? Pages.Title(Url) : Trim(W.DocumentTitle); Touch("title"); if (!Private && !Inside) { Profile.History.Title(Url, Title); if (Node.Length > 0 && NoHash(Url) == NodeUrl && !Loading) Profile.History.StepTitle(Node, Title); } };
            w.NavigationCompleted += (o, e) => { if (C == my) OnDone(o, e); }; w.FaviconChanged += (o, e) => { if (C == my) OnIcon(o, e); }; w.StatusBarTextChanged += (o, e) => { if (C != my) return; Status = C == null ? "" : W.StatusBarText; Touch("status"); };
            w.IsDocumentPlayingAudioChanged += (o, e) => { if (C != my) return; Audible = C != null && W.IsDocumentPlayingAudio; Sound.Changed(this); Touch("audio"); }; w.ContainsFullScreenElementChanged += (o, e) => { Full = C != null && W.ContainsFullScreenElement; Win?.PageFull(this, Full); };
            w.NewWindowRequested += OnNewWindow; w.WindowCloseRequested += (o, e) => { if (_opened) Win?.CloseTab(this); }; w.ProcessFailed += (o, e) => { if (C == my) OnFail(o, e); else if (_shelf?.C == my) Win?.BeginInvoke((Action)DropShelf); }; w.ContextMenuRequested += (o, e) => Win?.PageMenu(this, e);
            w.WebResourceRequested += OnRequest; w.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
            if (Inside) { w.WebMessageReceived += OnMessage; w.PermissionRequested += (o, e) => { e.State = CoreWebView2PermissionState.Deny; e.Handled = true; }; w.DownloadStarting += (o, e) => e.Cancel = true; return; }
            w.ScriptDialogOpening += OnDialog; w.PermissionRequested += OnPermission; w.DownloadStarting += (o, e) => { _noErr = true; if (Silent) { e.Cancel = true; return; } Downloads.Take(this, e); }; w.LaunchingExternalUriScheme += OnExternal; w.ServerCertificateErrorDetected += OnCert; w.NotificationReceived += (o, e) => { if (GameMode.Active && Opts.On("game.mute")) e.Handled = true; };
            w.BasicAuthenticationRequested += OnAuth; w.WebResourceResponseReceived += OnResponse;
        }
        public static CoreWebView2PreferredColorScheme Scheme() { string p = Opts.Str("page.scheme"); return p == "light" ? CoreWebView2PreferredColorScheme.Light : p == "dark" || (p == "auto" && Skin.Cur.Dark) ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Light; }
        static string Trim(string s) { s = (s ?? "").Replace('\n', ' ').Trim(); return s.Length > 300 ? s.Substring(0, 300) : s; }
        void SetUrl(string u) { if (Url == u) return; bool host = Urls.Host(u) != Urls.Host(Url); Url = u; if (host) { Icon = Inside ? null : Profile.Icons.Get(Urls.Host(u)); } Dirty = false; Marked = Profile.Marks.Has(u); Touch("url"); if (_content != 0 && !Loading && Profile.HasFixes) _ = FixSend(); }

        void OnStarting(object o, CoreWebView2NavigationStartingEventArgs e)
        {
            string u = e.Uri; _navId = e.NavigationId; bool ours = u == _ours; _redirecting = e.IsRedirected; 
            if (Inside) { if (!u.StartsWith(Root, StringComparison.OrdinalIgnoreCase)) { e.Cancel = true; if (Urls.IsWeb(u)) Win?.Open(u, this, true); } return; }
            if (Urls.Host(u) == Host || (u.StartsWith("file:", StringComparison.OrdinalIgnoreCase) && !ours && Urls.IsWeb(Url))) { e.Cancel = true; return; }
            bool web = Urls.IsWeb(u), post = false; string site = Urls.Site(u), host = Urls.Host(u);
            try { post = e.RequestHeaders.Contains("Content-Type"); } catch { }
            if (web && !post)
            {
                string v = u, mode = Profile.Sites.Https(site);
                if (mode != "off" && u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !Urls.IsLocal(host) && !HttpOk.Contains(host)) { v = Upgrade(u); _upFrom = u; }
                if (Profile.Sites.Shield(site) && Opts.On("clean.url")) v = CleanUrl(v, site);
                if (v != u) { if (e.NavigationKind == CoreWebView2NavigationKind.NewDocument) _way = _way ?? (e.IsUserInitiated ? "link" : "moved"); e.Cancel = true; _dead = u; string t = v; App.Post((Action)(() => { if (C != null) { _ours = t; try { W.Navigate(t); } catch { } StartUpTimer(); } })); return; }
                if (Profile.Sites.Shield(site) && !BlockOk.Contains(host) && BlockedPage(u, out string rule)) { e.Cancel = true; _dead = u; Loading = false; ShowBlocked(u, host, rule); return; }
            }
            WayOf(e); Keep(); _hist = e.NavigationKind == CoreWebView2NavigationKind.BackOrForward; ScrollY = _toY; FixOff = Fixing = false; _dead = ""; _navUrl = u; _noErr = false; Loading = true; DropAsk(); _noAsk = false; Error = ""; CertError = ""; _cert = _certSha = ""; Offline = false; Hits.Clear(); Blocked = 0; Audible = false; Bars.RemoveAll(b => !b.Id.StartsWith("keep")); Win?.FillB.Off(this);
            if (web) { try { W.Settings.IsScriptEnabled = Profile.Sites.Js(site); ApplyUa(site); if (Opts.On("gpc") && Profile.Sites.Shield(site)) e.RequestHeaders.SetHeader("Sec-GPC", "1"); } catch { } }
            _ready = BeforeLoad(u); Touch("load");
        }
        static string Upgrade(string u) { try { var b = new UriBuilder(u); b.Scheme = "https"; if (b.Port == 80) b.Port = -1; return b.Uri.AbsoluteUri; } catch { return u; } }
        void StartUpTimer()
        {
            // 'https 먼저' 인데 443 이 대답하지 않는 서버: 4초 뒤 http 로 되돌림
            _upTimer?.Stop(); if (_upFrom.Length == 0) return; if (_upTimer == null) { _upTimer = new Timer { Interval = 4000 }; _upTimer.Tick += (s, e) => { _upTimer.Stop(); if (Loading && _upFrom.Length > 0 && C != null && Urls.Host(_navUrl) == Urls.Host(_upFrom) && W.Source != _navUrl) { try { W.Stop(); } catch { } NoHttps(); } }; } _upTimer.Start();
        }
        void NoHttps()
        {
            string u = _upFrom, h = Urls.Host(u); _upFrom = ""; _upTimer?.Stop(); if (u.Length == 0) return;
            if (Profile.Sites.Https(Urls.Site(u)) == "try") { HttpOk.Add(h); _ours = u; W.Navigate(u); return; }
            Loading = false; Notice = new Notice { Kind = "https", Icon = Ic.Unlock, Danger = true, Title = I18n.F("{0} 은(는) 암호화 연결을 지원하지 않습니다", h), Text = I18n.T("http 로 열면 같은 네트워크의 다른 사람이 내용을 보거나 바꿀 수 있습니다. 비밀번호나 카드 번호는 넣지 마세요."), Buttons = new (string, Action, bool)[] { (I18n.T("돌아가기"), () => Leave(), true), (I18n.T("이번 실행 동안 http 로 열기"), () => { HttpOk.Add(h); Notice = null; _ours = u; W?.Navigate(u); }, false) } }; Touch("notice");
        }
        void Leave() { Notice = null; if (CanBack) Back(); else Go(Start); }
        void ShowBlocked(string u, string host, string rule) { Notice = new Notice { Kind = "blocked", Icon = Ic.Shield, Danger = true, Title = I18n.F("{0} 을(를) 막았습니다", host), Text = I18n.T("켜 둔 필터 목록이 이 페이지를 위험하거나 원하지 않는 곳으로 봅니다.") + "\n" + rule, Buttons = new (string, Action, bool)[] { (I18n.T("돌아가기"), () => Leave(), true), (I18n.T("그래도 열기"), () => { BlockOk.Add(host); Notice = null; Go(u); }, false) } }; Touch("notice"); }

        void OnDone(object o, CoreWebView2NavigationCompletedEventArgs e)
        {
            if (C == null || e.NavigationId != _navId) return; var st = e.WebErrorStatus; Code = e.HttpStatusCode;
            if (!e.IsSuccess && _upFrom.Length > 0 && Urls.Host(_navUrl) == Urls.Host(_upFrom) && e.HttpStatusCode == 0 && st != CoreWebView2WebErrorStatus.OperationCanceled && st != CoreWebView2WebErrorStatus.ConnectionAborted) { NoHttps(); return; }
            if (st == CoreWebView2WebErrorStatus.OperationCanceled && !e.IsSuccess && Notice != null) return;
            if (!e.IsSuccess && e.HttpStatusCode == 0 && st != CoreWebView2WebErrorStatus.OperationCanceled && !Inside && Notice == null && !_noErr) { if (st == CoreWebView2WebErrorStatus.ConnectionAborted || st == CoreWebView2WebErrorStatus.Unknown) Later0(st, _navId); else NetError(st); }
            _upFrom = ""; _upTimer?.Stop(); Loading = false; Error = e.IsSuccess || e.HttpStatusCode > 0 ? "" : st.ToString(); if (e.IsSuccess && !Private && !Inside && !Silent && Notice == null && Profile.HasFollows) Watch.Visit(this); if (e.IsSuccess && !Private && !Inside && !Silent && Opts.On("history.on") && Notice == null) { Profile.History.Add(Url, Title, Typed); StepOn(_how); } Typed = false; Marked = Profile.Marks.Has(Url);
            if (_toY > 0 && !Inside) { int y = _toY; _toY = 0; _ = Eval("scrollTo(0," + y + ")"); } if (!Inside && !Floating && Opts.On("zoom.site")) { var z = Profile.Sites.Get(Site, "zoom"); double v = z != null && double.TryParse(z, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double q) ? q : Opts.Num("zoom.def") / 100; if (Math.Abs(C.ZoomFactor - v) > 0.004) { Zoom = v; C.ZoomFactor = v; } }
            if (SpotNow != null && !Inside && e.IsSuccess) SpotSoon(); if (Compare.All.Count > 0) Compare.Loaded(this); Touch("done"); if (e.IsSuccess || e.HttpStatusCode > 0) LoginNav();
        }
        /// <summary>열지 못했을 때: 엔진의 오류 페이지 대신 까닭과 할 일을 우리 말로</summary>
        void NetError(CoreWebView2WebErrorStatus st)
        {
            string u = _navUrl, h = Urls.Host(u); bool name = st == CoreWebView2WebErrorStatus.HostNameNotResolved, off = st == CoreWebView2WebErrorStatus.Disconnected || !System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable(), cert = st == CoreWebView2WebErrorStatus.CertificateCommonNameIsIncorrect || st == CoreWebView2WebErrorStatus.CertificateExpired || st == CoreWebView2WebErrorStatus.CertificateIsInvalid || st == CoreWebView2WebErrorStatus.CertificateRevoked || st == CoreWebView2WebErrorStatus.ClientCertificateContainsErrors || CertError.Length > 0;
            string t, x; if (off && !Urls.IsLocal(h)) { t = "인터넷에 연결되어 있지 않습니다"; x = "Wi-Fi 나 랜선을 확인하세요. 연결되면 저절로 다시 엽니다."; } else if (cert) { t = "이 연결은 안전하지 않습니다"; x = st == CoreWebView2WebErrorStatus.CertificateExpired ? "사이트의 보안 인증서가 만료되었습니다. 이 PC 의 날짜가 틀려도 이렇게 보일 수 있습니다." : "사이트가 자신을 증명하지 못했습니다. 누군가 연결을 가로채고 있을 수도 있어 열지 않았습니다."; } else if (name) { t = "이 주소를 찾을 수 없습니다"; x = "주소를 잘못 적었거나 사이트가 없어졌을 수 있습니다."; } else if (st == CoreWebView2WebErrorStatus.Timeout) { t = "사이트가 대답하지 않습니다"; x = "사이트가 바쁘거나 연결이 느립니다."; } else if (st == CoreWebView2WebErrorStatus.CannotConnect || st == CoreWebView2WebErrorStatus.ServerUnreachable || st == CoreWebView2WebErrorStatus.ConnectionReset || st == CoreWebView2WebErrorStatus.Unknown && Urls.IsLocal(h)) { t = "사이트에 연결하지 못했습니다"; x = Urls.IsLocal(h) ? "이 주소에서 돌고 있는 서버가 없습니다." : "사이트가 꺼져 있거나 방화벽 · 프록시가 막고 있을 수 있습니다."; } else { t = "페이지를 열지 못했습니다"; x = "잠시 뒤에 다시 시도하세요."; }
            string key = NowWeb.KeyOf(u), sha = _certSha; if (cert && Urls.IsLocal(h) && (_cert == "new" || _cert == "changed"))
            {
                bool ch = _cert == "changed"; string old = NowWeb.Trusted(key) ?? NowWeb.Find(key)?.Print; Notice = new Notice { Kind = "error", Icon = ch ? Ic.Warn : Ic.Unlock, Danger = ch, Title = I18n.T(ch ? "이 기기의 인증서가 달라졌습니다" : "처음 여는 기기입니다"), Text = h + "\n" + (ch ? I18n.F("앱을 다시 설치했거나 인증서를 새로 만들었다면 정상입니다. 그런 적이 없다면 다른 기기가 그 주소를 쓰고 있을 수 있으니 열지 마세요.\n기억한 지문  {0}\n지금 지문  {1}", NowWeb.Short(old), NowWeb.Short(sha)) : I18n.F("이 앱은 스스로 만든 인증서를 씁니다. 그 기기의 앱에 보이는 인증서 지문이 아래와 같으면 여세요. 다음부터는 묻지 않고, 달라지면 알립니다.\n지문  {0}", NowWeb.Short(sha))),
                    Buttons = new (string, Action, bool)[] { (I18n.T("돌아가기"), () => Leave(), ch), (I18n.T(ch ? "새 인증서로 기억하고 열기" : "이 기기가 맞으니 열기"), () => { NowWeb.Trust(key, sha); Notice = null; Go(u); }, !ch) } }; Offline = false; SetUrl(u); Touch("notice"); return;
            }
            var b = new List<(string, Action, bool)> { (I18n.T("다시 시도"), () => { Notice = null; Go(u); }, true) }; if (CanBack || Past.Count > 0) b.Add((I18n.T("돌아가기"), () => Leave(), false)); if (name) b.Add((I18n.F("“{0}” 검색", h), () => { Notice = null; Go(Search.UrlFor(h)); }, false)); if (cert && Urls.IsLocal(h)) b.Add((I18n.T("내 네트워크의 기기이니 열기"), () => { CertOk.Add(h); Notice = null; Go(u); }, false));
            Notice = new Notice { Kind = "error", Icon = cert ? Ic.Unlock : off ? Ic.Globe : Ic.Warn, Danger = cert, Title = I18n.T(t), Text = (h.Length > 0 ? h + "\n" : "") + I18n.T(x) + "\n(" + (CertError.Length > 0 && cert ? CertError : st.ToString()) + ")", Buttons = b.ToArray() }; Offline = off && !Urls.IsLocal(h); SetUrl(u); Touch("notice");
        }
        // 내려받기가 된 이동은 끊긴 것처럼 끝나고, 받기 시작 소식이 조금 늦게 올 수 있음
        async void Later0(CoreWebView2WebErrorStatus st, ulong nav) { await System.Threading.Tasks.Task.Delay(500); if (C != null && nav == _navId && !_noErr && Notice == null && !Loading) NetError(st); }
        public void Reload0() { string u = _navUrl; Offline = false; Notice = null; Go(u); }
        bool _noErr;   // 내려받기로 끝난 이동 · 사용자가 멈춘 이동은 오류가 아님
        public bool Offline; static readonly HashSet<string> CertOk = new HashSet<string>();
        async void OnIcon(object o, object e)
        {
            if (C == null || Inside) return; string host = Urls.Host(Url); if (string.IsNullOrEmpty(W.FaviconUri)) return;
            try { using (var s = await W.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png)) { if (s == null || C == null || Urls.Host(Url) != host) return; using (var ms = new MemoryStream()) { s.CopyTo(ms); if (ms.Length < 60) return; ms.Position = 0; using (var i = Image.FromStream(ms)) Icon = Icons.Shrink(i); } Profile.Icons.Put(host, Icon, !Private); Touch("icon"); } } catch { }
        }

        // ── 새 창 · 팝업 ──
        bool _opened;
        async void OnNewWindow(object o, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true; string u = e.Uri; var win = Win; if (win == null) return; if (Urls.Host(u) == Host || u.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) return;
            if (Inside) { if (Urls.IsWeb(u)) win.Open(u, this, true); return; }
            if (e.IsUserInitiated && (Control.ModifierKeys & (Keys.Shift | Keys.Control)) == Keys.Shift && Urls.IsWeb(u)) { win.BeginInvoke((Action)(() => win.PeekV.Open(u, this))); return; }
            string site = Site; bool allow = Profile.Sites.Get(site, "popup") == "allow";
            if (!allow && ((!e.IsUserInitiated && Opts.On("popup.block")) || Profile.Sites.Get(site, "popup") == "block" || PopupAd(u)))
            {
                Count("popup", u, -1); var old = Bars.FirstOrDefault(b => b.Id == "popup"); if (old != null) Bars.Remove(old);
                Bars.Add(new Bar { Id = "popup", Icon = Ic.Window, Text = I18n.F("팝업을 막았습니다: {0}", Short(u)), Buttons = new (string, Action, bool)[] { (I18n.T("한 번 열기"), () => { DropBar("popup"); Win.Open(u, this, true); }, false), (I18n.F("{0} 은(는) 항상 허용", site), () => { Profile.Sites.Set(site, "popup", "allow"); DropBar("popup"); Win.Open(u, this, true); }, false) } }); Touch("bars"); return;
            }
            var d = e.GetDeferral();
            try
            {
                var f = e.WindowFeatures; bool small = f.HasSize && f.Width < 900 && f.Height < 900; bool bg = (Control.ModifierKeys & Keys.Control) != 0 && (Control.ModifierKeys & Keys.Shift) == 0 || Win.MiddleDown;
                var t = win.NewChild(this, small, small ? new Size((int)Math.Max(320, f.Width), (int)Math.Max(240, f.Height)) : Size.Empty, bg); t._opened = true; t.Url = "about:blank"; t.State = TabState.Off; await t.EnsureFor(); if (t.C != null) e.NewWindow = t.W;
            }
            catch (Exception ex) { Kit.Log("새 창 실패: " + ex.Message); }
            finally { d.Complete(); }
        }
        /// <summary>스스로 이동하지 않고 엔진만 만듦 (window.open 이 이 엔진을 받아 감)</summary>
        async System.Threading.Tasks.Task EnsureFor()
        {
            await Web.Get(); if (Pane == null) Pane = new WebPane(this); var _h = Pane.Handle; Win?.Adopt(this); var c = await WebPane.Make(Pane, Web.Options(Profile.Id, Box, Private, false)); if (_closed) { c.Close(); return; }
            C = c; Pane.Attach(c); State = TabState.Live; c.Bounds = new Rectangle(Point.Empty, Pane.ClientSize); c.IsVisible = Win != null && Win.IsShown(this); Hook(); await Setup(); Touch("made");
        }
        static string Short(string u) { u = Urls.Pretty(u); return u.Length > 70 ? u.Substring(0, 70) + "…" : u; }
        public void DropBar(string id) { var b = Bars.FirstOrDefault(x => x.Id == id); if (b == null) return; Bars.Remove(b); b.Closed?.Invoke(); Touch("bars"); }

        // ── 권한 ──
        static readonly Dictionary<CoreWebView2PermissionKind, (string icon, string ko)> Perms = new Dictionary<CoreWebView2PermissionKind, (string, string)>
        {
            { CoreWebView2PermissionKind.Microphone, (Ic.Mic, "마이크 사용") }, { CoreWebView2PermissionKind.Camera, (Ic.Camera, "카메라 사용") }, { CoreWebView2PermissionKind.Geolocation, (Ic.Loc, "위치 보기") }, { CoreWebView2PermissionKind.Notifications, (Ic.Bell, "알림 보내기") }, { CoreWebView2PermissionKind.OtherSensors, (Ic.Phone, "움직임 센서 읽기") }, { CoreWebView2PermissionKind.ClipboardRead, (Ic.Copy, "클립보드 읽기") },
            { CoreWebView2PermissionKind.MultipleAutomaticDownloads, (Ic.Down, "파일 여러 개를 잇달아 받기") }, { CoreWebView2PermissionKind.FileReadWrite, (Ic.Folder, "내가 고른 파일 고치기") }, { CoreWebView2PermissionKind.Autoplay, (Ic.Play, "소리 나는 영상 자동 재생") }, { CoreWebView2PermissionKind.LocalFonts, (Ic.Doc, "내 PC 글꼴 목록 읽기") }, { CoreWebView2PermissionKind.MidiSystemExclusiveMessages, (Ic.Music, "MIDI 악기 제어") }, { CoreWebView2PermissionKind.WindowManagement, (Ic.Window, "여러 모니터에 창 놓기") }, { CoreWebView2PermissionKind.LocalNetwork, (Ic.Globe, "내 네트워크의 기기에 접속") }, { CoreWebView2PermissionKind.LoopbackNetwork, (Ic.Window, "내 컴퓨터의 프로그램에 접속") }, { CoreWebView2PermissionKind.PersistentStorage, (Ic.Save, "자료를 오래 보관") }
        };
        public static string PermName(CoreWebView2PermissionKind k) => I18n.T(Perms.TryGetValue(k, out var p) ? p.ko : "이 기능 사용");
        void OnPermission(object o, CoreWebView2PermissionRequestedEventArgs e)
        {
            e.Handled = true; if (Silent) { e.State = CoreWebView2PermissionState.Deny; e.SavesInProfile = false; return; } string origin = Urls.Origin(e.Uri), host = Urls.Host(e.Uri); var k = e.PermissionKind;
            if (k == CoreWebView2PermissionKind.Autoplay) { var a = Profile.Sites.Get(Urls.Site(e.Uri), "autoplay"); e.State = a == "allow" || (a == null && Opts.Str("autoplay") == "allow") ? CoreWebView2PermissionState.Allow : a == "block" ? CoreWebView2PermissionState.Deny : CoreWebView2PermissionState.Default; e.SavesInProfile = false; return; }
            if (Opts.Str("perm.default") == "block" || (!e.IsUserInitiated && k == CoreWebView2PermissionKind.Notifications && Opts.Str("shield.ads") == "strict")) { e.State = CoreWebView2PermissionState.Deny; e.SavesInProfile = false; return; }
            var d = e.GetDeferral(); bool done = false; string id = "perm" + (int)k + origin; void End(CoreWebView2PermissionState st, bool save) { if (done) return; done = true; try { e.State = st; e.SavesInProfile = save && !Private; d.Complete(); } catch { } DropBar(id); }
            Bars.RemoveAll(b => b.Id == id); Bars.Add(new Bar { Id = id, Icon = Perms.TryGetValue(k, out var p) ? p.icon : Ic.Info, Text = I18n.F("{0} 의 요청: {1}", host, PermName(k)), Closed = () => End(CoreWebView2PermissionState.Deny, false), Buttons = new (string, Action, bool)[] { (I18n.T("이번만"), () => End(CoreWebView2PermissionState.Allow, false), false), (I18n.T("허용"), () => End(CoreWebView2PermissionState.Allow, true), true), (I18n.T("차단"), () => End(CoreWebView2PermissionState.Deny, true), false) } }); Touch("bars");
        }
        // 새 방식(화면 합성)에서 한글 조합이 시작되지 않는 PC: 예전 방식으로 바꿀지 한 줄로 물음
        static bool _imeAsked; void ImeTrouble()
        {
            if (_imeAsked || Pane == null || !Pane.Composed) return; _imeAsked = true; Kit.Log("한글 조합이 시작되지 않음"); Bars.Add(new Bar { Id = "keep-ime", Icon = Ic.Keyb, Text = I18n.T("이 페이지에 한글이 입력되지 않나요? 페이지를 띄우는 방식을 바꾸면 됩니다."), Buttons = new (string, Action, bool)[] { (I18n.T("방식 바꾸기"), () => { DropBar("keep-ime"); Opts.Set("engine.host", "window"); foreach (var t in App.Tabs.ToList()) t.Discard(); foreach (var w in App.Windows) w.WakeShown(); }, true), (I18n.T("입력됩니다"), () => { DropBar("keep-ime"); Opts.Set("ime.watch", false); }, false) } }); Touch("bars");
        }
        void OnExternal(object o, CoreWebView2LaunchingExternalUriSchemeEventArgs e)
        {
            e.Cancel = true; string u = e.Uri, from = Urls.Host(e.InitiatingOrigin ?? ""); int c = u.IndexOf(':'); if (c <= 0) return; string sc = u.Substring(0, c).ToLowerInvariant();
            if (new[] { "javascript", "file", "data", "vbscript", "ms-msdt", "search-ms", "ms-officecmd", "ms-appinstaller", "shell", "res" }.Contains(sc)) { Bars.Add(new Bar { Id = "ext", Icon = Ic.Warn, Text = I18n.F("위험할 수 있는 연결({0}:)을 막았습니다", sc) }); Touch("bars"); return; }
            string app = Shell.AppFor(sc); if (app == null) { Bars.RemoveAll(b => b.Id == "ext"); Bars.Add(new Bar { Id = "ext", Icon = Ic.Info, Text = I18n.F("{0}: 주소를 여는 프로그램이 없습니다", sc) }); Touch("bars"); return; }
            Bars.RemoveAll(b => b.Id == "ext"); Bars.Add(new Bar { Id = "ext", Icon = Ic.Window, Text = I18n.F("{0} 에서 {1} 을(를) 열려고 합니다", from.Length > 0 ? from : I18n.T("이 페이지"), app), Buttons = new (string, Action, bool)[] { (I18n.T("열기"), () => { DropBar("ext"); Kit.Open(u); }, true), (I18n.T("열지 않기"), () => DropBar("ext"), false) } }); Touch("bars");
        }
        void OnCert(object o, CoreWebView2ServerCertificateErrorDetectedEventArgs e) {
            // 인증서가 잘못되면 언제나 열지 않음. 내 네트워크 안의 기기(공유기 · NAS)만 사용자가 직접 골라 이번 실행 동안 열 수 있음
            string h = Urls.Host(e.RequestUri), key = NowWeb.KeyOf(e.RequestUri), sha = ""; try { sha = NowWeb.PrintOf(e.ServerCertificate.ToX509Certificate2().RawData); } catch { } if (Urls.IsLocal(h) && sha.Length == 64) { string j = NowWeb.Judge(key, sha); if (j == "ok") { e.Action = CoreWebView2ServerCertificateErrorAction.AlwaysAllow; return; } if (h == Urls.Host(_navUrl)) { _cert = j; _certSha = sha; } if (j == "changed") { if (h == Urls.Host(_navUrl)) CertError = e.ErrorStatus.ToString(); e.Action = CoreWebView2ServerCertificateErrorAction.Cancel; return; } } if (Urls.IsLocal(h) && CertOk.Contains(h)) { e.Action = CoreWebView2ServerCertificateErrorAction.AlwaysAllow; return; } if (h == Urls.Host(_navUrl)) CertError = e.ErrorStatus.ToString(); e.Action = CoreWebView2ServerCertificateErrorAction.Cancel;
        }
        string _cert = "", _certSha = ""; public string CertError = "";
        void OnAuth(object o, CoreWebView2BasicAuthenticationRequestedEventArgs e)
        {
            if (Silent || Win == null) { e.Cancel = true; return; } var d = e.GetDeferral(); string h = Urls.Host(e.Uri); Win.BeginInvoke((Action)(() => { try { if (!Win.AskLogin(h, e.Uri.StartsWith("https"), out var user, out var pw)) e.Cancel = true; else { e.Response.UserName = user; e.Response.Password = pw; } } catch { e.Cancel = true; } finally { d.Complete(); } }));
        }
        int _crashes; DateTime _lastCrash;
        void OnFail(object o, CoreWebView2ProcessFailedEventArgs e)
        {
            Kit.Log("프로세스 문제: " + e.ProcessFailedKind + " " + e.Reason + " exit=" + e.ExitCode);
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited) { App.EngineDied(); return; }
            if (e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessUnresponsive) return;
            bool hung = e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive; if (hung) { if (Bars.Any(b => b.Id == "hung")) return; Bars.Add(new Bar { Id = "hung", Icon = Ic.Clock, Text = I18n.T("페이지가 대답하지 않습니다"), Buttons = new (string, Action, bool)[] { (I18n.T("기다리기"), () => DropBar("hung"), false), (I18n.T("다시 읽기"), () => { Bars.Clear(); Bank(); Drop(); _ = Ensure(); }, true) } }); Touch("bars"); return; }
            bool oom = e.Reason == CoreWebView2ProcessFailedReason.OutOfMemory; Win.BeginInvoke((Action)(() => { if (_closed) return; Bank(); Drop(); if ((DateTime.UtcNow - _lastCrash).TotalSeconds > 60) _crashes = 0; _lastCrash = DateTime.UtcNow; Notice = new Notice { Kind = "crash", Icon = Ic.Warn, Title = I18n.T(oom ? "메모리가 모자라 페이지가 멈췄습니다" : "페이지가 멈췄습니다"), Text = I18n.T(oom ? "메모리 상한을 올리거나 다른 탭을 닫은 뒤 다시 읽어 보세요." : "다른 탭에는 영향이 없습니다."), Buttons = new (string, Action, bool)[] { (I18n.T("다시 읽기"), () => { Notice = null; _ = Ensure(); Touch("notice"); }, true), (I18n.T("탭 닫기"), () => Win.CloseTab(this), false) } }; Touch("notice"); }));
        }
        void OnKey(object o, CoreWebView2AcceleratorKeyPressedEventArgs e)
        {
            if (e.KeyEventKind != CoreWebView2KeyEventKind.KeyDown && e.KeyEventKind != CoreWebView2KeyEventKind.SystemKeyDown) return; var k = (Keys)e.VirtualKey | (Control.ModifierKeys & Keys.Modifiers); if (Win != null && Win.HandleKey(k, true, e.PhysicalKeyStatus.WasKeyDown != 0)) e.Handled = true;
        }
    }
}
