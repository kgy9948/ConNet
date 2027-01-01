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
        static readonly HashSet<string> HttpOk = new HashSet<string>();   // 이번 실행에서 https 가 안 되는 것을 확인한 호스트
        static readonly HashSet<string> BlockOk = new HashSet<string>();   // '그래도 열기' 를 누른 호스트

        void Hook()
        {
            var w = W; var s = w.Settings; var my = C;   // 세워 둔 옛 엔진(받기가 남은 것)의 소식은 듣지 않음
            s.AreBrowserAcceleratorKeysEnabled = false; s.IsStatusBarEnabled = false; s.AreHostObjectsAllowed = false; s.IsWebMessageEnabled = Inside; s.IsSwipeNavigationEnabled = false; s.IsPinchZoomEnabled = true; s.IsZoomControlEnabled = true; s.AreDevToolsEnabled = !Inside; s.AreDefaultScriptDialogsEnabled = false; s.IsBuiltInErrorPageEnabled = Inside; s.HiddenPdfToolbarItems = (CoreWebView2PdfToolbarItems)0x1FFF;
            s.IsPasswordAutosaveEnabled = false; s.IsGeneralAutofillEnabled = Opts.On("autofill") && !Private && !Inside; s.IsReputationCheckingRequired = Opts.On("smartscreen");
            try { w.Profile.PreferredColorScheme = Scheme(); w.Profile.DefaultDownloadFolderPath = Paths.Downloads; if (!Inside) { w.Profile.IsPasswordAutosaveEnabled = false; w.Profile.IsGeneralAutofillEnabled = Opts.On("autofill"); w.Profile.PreferredTrackingPreventionLevel = Opts.Str("cookies") == "all" ? CoreWebView2TrackingPreventionLevel.Basic : CoreWebView2TrackingPreventionLevel.Balanced; } } catch { }
            w.IsMuted = Muted; C.AcceleratorKeyPressed += OnKey; C.GotFocus += (o, e) => Win?.PageFocused(this); C.ZoomFactorChanged += (o, e) => { if (C != null && Math.Abs(C.ZoomFactor - Zoom) > 0.004) SetZoom(C.ZoomFactor); };
            w.NavigationStarting += (o, e) => { if (C == my) OnStarting(o, e); }; w.SourceChanged += (o, e) => { if (C != my) return; if (!e.IsNewDocument && !Inside) { SelfMove(Url); if (_leftBy.Length > 0) Acted(_leftBy); } string u = Pages.Outer(W.Source); if (u.Length == 0 || u == "about:blank" && Url != u && _navUrl != u) return; SetUrl(u); };
            w.DOMContentLoaded += (o, e) => { if (C != my) return; Frames(); if (Loading && e.NavigationId == _navId) Usable(e.NavigationId); }; w.FrameNavigationCompleted += (o, e) => { if (C == my) FramesSoon(); }; w.ContentLoading += (o, e) => { if (C != my) return; _landed = e.NavigationId; _landedAt = DateTime.UtcNow; if (!Inside) _ours = ""; if (_want.Length > 0 && e.NavigationId == _wantNav) Unwant(); Touched = Dirty = Editing = false; try { bool au = W.IsDocumentPlayingAudio; if (Audible != au) { Audible = au; Sound.Changed(this); Touch("audio"); } } catch { } if (Aim.Length > 0) { Aim = ""; Touch("url"); } SiteZoom(); if (!e.IsErrorPage) Attach(); RiskCommit(e.IsErrorPage); if (Notice != null && Notice.Kind != "crash") { Notice = null; Touch("notice"); } }; w.HistoryChanged += (o, e) => { if (C == my) PullHistory(); }; w.DocumentTitleChanged += (o, e) => { if (C != my) return; Title = Inside ? Pages.Title(Url) : Trim(W.DocumentTitle); Touch("title"); if (!Private && !Inside) { Profile.History.Title(Url, Title); if (Node.Length > 0 && NoHash(Url) == NodeUrl && !Loading) Profile.History.StepTitle(Node, Title); } };
            w.NavigationCompleted += (o, e) => { if (C == my) OnDone(o, e); }; w.FaviconChanged += (o, e) => { if (C == my) OnIcon(o, e); }; w.StatusBarTextChanged += (o, e) => { if (C != my) return; Status = C == null ? "" : W.StatusBarText; Touch("status"); };
            w.IsDocumentPlayingAudioChanged += (o, e) => { if (C != my) return; Audible = C != null && W.IsDocumentPlayingAudio; Sound.Changed(this); Touch("audio"); }; w.ContainsFullScreenElementChanged += (o, e) => { Full = C != null && W.ContainsFullScreenElement; Win?.PageFull(this, Full); };
            w.NewWindowRequested += OnNewWindow; w.WindowCloseRequested += (o, e) => { if (_opened) Win?.CloseNow(this); }; w.ProcessFailed += (o, e) => { if (C == my) OnFail(o, e); else if (_shelf?.C == my) Win?.BeginInvoke((Action)DropShelf); }; w.ContextMenuRequested += (o, e) => Win?.PageMenu(this, e);
            w.WebResourceRequested += OnRequest; w.AddWebResourceRequestedFilter("*", CoreWebView2WebResourceContext.All, CoreWebView2WebResourceRequestSourceKinds.All);
            if (Inside) { w.WebMessageReceived += OnMessage; w.PermissionRequested += (o, e) => { e.State = CoreWebView2PermissionState.Deny; e.Handled = true; }; w.DownloadStarting += (o, e) => e.Cancel = true; return; }
            w.ScriptDialogOpening += OnDialog; w.PermissionRequested += OnPermission; w.DownloadStarting += (o, e) => { _noErr = true; Unwant(); if (Notice != null && Notice.Kind == "error" && _errNav == _navId) { Notice = null; SetUrl(Pages.Outer(W.Source)); Touch("notice"); }   /* 받기 소식이 늦게 와서 이미 오류로 보였으면 되돌림 */ if (Aim.Length > 0) { Aim = ""; Touch("url"); } if (Silent) { e.Cancel = true; return; } Downloads.Take(this, e); }; w.LaunchingExternalUriScheme += OnExternal; w.ServerCertificateErrorDetected += OnCert; w.NotificationReceived += (o, e) => { if (GameMode.Active && Opts.On("game.mute")) e.Handled = true; };
            w.BasicAuthenticationRequested += OnAuth; w.WebResourceResponseReceived += OnResponse; w.WebResourceResponseReceived += (o, e) => { if (C == my && Loading && _answered != _navId && Same(e.Request.Uri, _navUrl)) try { int sc = e.Response.StatusCode; if (sc < 300 || sc > 399 || sc == 304) _answered = _navId; } catch { _answered = _navId; } };
        }
        public static CoreWebView2PreferredColorScheme Scheme() { string p = Opts.Str("page.scheme"); return p == "light" ? CoreWebView2PreferredColorScheme.Light : p == "dark" || (p == "auto" && Skin.Cur.Dark) ? CoreWebView2PreferredColorScheme.Dark : CoreWebView2PreferredColorScheme.Light; }
        static string Trim(string s) { s = (s ?? "").Replace('\n', ' ').Trim(); return s.Length > 300 ? s.Substring(0, 300) : s; }
        void SetUrl(string u) { if (Url != u || !_halt) Aim = ""; if (Url == u) return; bool host = Urls.Host(u) != Urls.Host(Url); Url = u; if (host) { Icon = Inside ? null : Profile.Icons.Get(Urls.Host(u)); } Dirty = false; Marked = Profile.Marks.Has(u); Touch("url"); if (_content != 0 && !Loading && Profile.HasFixes) _ = FixSend(); if (_content != 0 && !Loading && (_pinOn || Profile.HasPins)) _ = PinSend(); }

        void OnStarting(object o, CoreWebView2NavigationStartingEventArgs e)
        {
            if (!Inside && Phone(e.Uri)) { e.Cancel = true; if (_want == e.Uri) Unwant(); PhoneBar(e.Uri); return; }   // 휴대폰 앱 전용 주소: 보던 페이지는 그대로
            if (!Inside && Elsewhere(e.Uri)) return;   // 다른 프로그램을 여는 주소는 페이지 이동이 아님: 물어보는 것은 OnExternal, 보던 페이지에 오류를 덮지 않음
            string u = e.Uri; bool ours = u == _ours; if (!Inside && Cuts(e, ours)) { e.Cancel = true; return; } if (e.IsRedirected && e.NavigationId == _navId) { _answered = 0; _wantGot = DateTime.MaxValue; } /* 넘겨준 곳의 답은 아직 */ _navId = e.NavigationId; _redirecting = e.IsRedirected; if (!Inside && !e.IsRedirected && !ours && !e.IsUserInitiated && e.NavigationKind == CoreWebView2NavigationKind.NewDocument) SelfMove(Pages.Outer(Src)); else if (!e.IsRedirected && !(ours && _redo == u)) _leftBy = ""; _redo = "";
            if (Inside && _diag.Length > 0 && u.StartsWith(_diag, StringComparison.OrdinalIgnoreCase)) { Loading = true; Touch("load"); return; } if (Inside && _diag.Length > 0 && u.StartsWith(Root, StringComparison.OrdinalIgnoreCase)) _diag = "";
            if (Inside) { if (!u.StartsWith(Root, StringComparison.OrdinalIgnoreCase)) { e.Cancel = true; if (Urls.IsWeb(u)) Win?.Open(u, this, true); } return; }
            if (Urls.Host(u) == Host || (u.StartsWith("file:", StringComparison.OrdinalIgnoreCase) && !ours && Urls.IsWeb(Url))) { e.Cancel = true; return; }
            if (Own.Inner(u)) { e.Cancel = true; OwnAsk(u); return; }   // 페이지나 엔진이 우리 화면 · 엔진 화면을 스스로 열지 못함
            _turnFrom = _turnTo = ""; bool web = Urls.IsWeb(u), post = false; string site = Urls.Site(u), host = Urls.Host(u);
            try { post = e.RequestHeaders.Contains("Content-Type"); } catch { }
            if (web && !post)
            {
                string v = Turn(u, e, site, host, ours); if (v == null) { e.Cancel = true; _dead = u; Unwant(); HttpNotice(u); return; } if (v != u && u.StartsWith("http:", StringComparison.OrdinalIgnoreCase)) StartUpTimer();
                if (Profile.Sites.Shield(site) && !BlockOk.Contains(host) && BlockedPage(u, out string rule)) { e.Cancel = true; _dead = u; Loading = false; Unwant(); ShowBlocked(u, host, rule); return; }
            }
            if (web && RiskHeld(u)) { e.Cancel = true; _dead = u; Unwant(); RiskStop(u); return; }
            if (Aim.Length > 0 && !ours && !e.IsRedirected && Urls.Host(u) != Urls.Host(Aim)) Aim = "";   // 기다리는 동안 다른 곳으로 감
            if (_halt && Aim.Length > 0 && (u == Aim || u == Upgrade(Aim)) && Environment.TickCount - _haltAt < 3000) { e.Cancel = true; _dead = u; return; }   // 멈춘 바로 뒤에 늦게 온 그 이동의 소식
            _halt = false; WayOf(e); Keep(); _hist = e.NavigationKind == CoreWebView2NavigationKind.BackOrForward; ScrollY = _toY; FixOff = Fixing = false; _dead = ""; _navUrl = u; _noErr = false; Loading = true; DropAsk(); if (_want.Length == 0) _noAsk = false; Error = ""; CertError = ""; _cert = _certSha = ""; _bad = null; Offline = false; Hits.Clear(); Blocked = 0; Bars.RemoveAll(b => !b.Id.StartsWith("keep")); Win?.FillB.Off(this);
            if (web) { try { W.Settings.IsScriptEnabled = Profile.Sites.Js(site); ApplyUa(site); if (Opts.On("gpc") && Profile.Sites.Shield(site) && !Profile.Sites.Plain(site)) e.RequestHeaders.SetHeader("Sec-GPC", "1"); } catch { } }
            _ready = BeforeLoad(u); Touch("load");
        }
        static string Upgrade(string u) { try { var b = new UriBuilder(u); b.Scheme = "https"; if (b.Port == 80) b.Port = -1; return b.Uri.AbsoluteUri; } catch { return u; } }
        void StartUpTimer()
        {
            // 'https 먼저' 인데 443 이 대답하지 않는 서버: 4초 뒤 http 로 되돌림. 문은 열렸는데 느린 곳은 더 기다림
            _upTimer?.Stop(); if (_upFrom.Length == 0) return; if (_upTimer == null) { _upTimer = new Timer(); _upTimer.Tick += async (s, e) => { _upTimer.Stop(); ulong nav = _navId; bool Stuck() => Loading && nav == _navId && _upFrom.Length > 0 && C != null && _landed != nav && _answered != nav && Urls.Host(_navUrl) == Urls.Host(_upFrom); if (!Stuck()) return; if (_upTimer.Interval < 9000 && await Answers(Urls.Host(_upFrom))) { if (Stuck()) { _upTimer.Interval = 12000; _upTimer.Start(); } return; } if (!Stuck()) return; _noErr = true; try { W.Stop(); } catch { } NoHttps(); }; } _upTimer.Interval = 4000; _upTimer.Start();
        }
        void NoHttps()
        {
            string u = _upFrom, h = Urls.Host(u); _upFrom = ""; _upTimer?.Stop(); if (u.Length == 0) return; HttpOk.Add(h);
            if (PlainOk(u, Profile.Sites.Https(Urls.Site(u)))) { _wantNav = 0; if (_want.Length > 0) Watch0(); Redo(u); return; }
            Unwant(); HttpNotice(u);
        }
        bool Uncover() { string u = C == null ? "" : W.Source; if (!Urls.IsWeb(u)) return false; Notice = null; SetUrl(u); RiskCommit(false); Touch("notice"); return true; }
        void Leave() { _goNo++; GiveUp("돌아가기"); if (Under && Uncover()) return; Notice = null; if (CanBack) Back(); else Go(Start); }
        void ShowBlocked(string u, string host, string rule) { Notice = new Notice { Kind = "blocked", Icon = Ic.Shield, Danger = true, Title = I18n.F("{0} 을(를) 막았습니다", host), Text = I18n.T("켜 둔 필터 목록이 이 페이지를 위험하거나 원하지 않는 곳으로 봅니다.") + "\n" + rule, Buttons = new (string, Action, bool)[] { (I18n.T("돌아가기"), () => Leave(), true), (I18n.T("그래도 열기"), () => { BlockOk.Add(host); Notice = null; Go(u); }, false) } }; Touch("notice"); }

        void OnDone(object o, CoreWebView2NavigationCompletedEventArgs e)
        {
            int code = !e.IsSuccess && e.HttpStatusCode >= 300 && e.HttpStatusCode < 400 && e.HttpStatusCode != 304 ? 0 : e.HttpStatusCode;   // 넘겨준 답의 번호만 남고 넘겨받은 곳이 열리지 않음: 열리지 않은 것으로 침
            if (C != null) WantDone(e.NavigationId, e.IsSuccess, code, e.WebErrorStatus);
            if (C == null || e.NavigationId != _navId) return; var st = e.WebErrorStatus; if (_dead.Length > 0 && !e.IsSuccess && st == CoreWebView2WebErrorStatus.OperationCanceled) return;   // 우리가 멈추고 다른 주소로 바꾼 이동의 끝: 이것을 실패로 치면 http 로 되돌아가는 길이 끊김
            Code = code; RefuseCheck(Code, _navId);
            if (!e.IsSuccess && _upFrom.Length > 0 && Urls.Host(_navUrl) == Urls.Host(_upFrom) && code == 0 && (CertError.Length > 0 || st != CoreWebView2WebErrorStatus.OperationCanceled && st != CoreWebView2WebErrorStatus.ConnectionAborted)) { NoHttps(); return; }   /* 우리가 https 로 바꾼 것이면 그 인증서가 낡았어도 원래 주소로 */
            if (st == CoreWebView2WebErrorStatus.OperationCanceled && !e.IsSuccess && Notice != null) return;
            if (!e.IsSuccess && code == 0 && st != CoreWebView2WebErrorStatus.OperationCanceled && !Inside && Notice == null && !_noErr) { if (CertError.Length == 0 && (st == CoreWebView2WebErrorStatus.ConnectionAborted || st == CoreWebView2WebErrorStatus.Unknown)) Later0(st, _navId); else NetError(st); }
            if (!_halt && _want.Length == 0) Aim = ""; _softWas = NoHash(Url); _upFrom = ""; _upTimer?.Stop(); Loading = false; Error = e.IsSuccess || code > 0 ? "" : st.ToString(); if (e.IsSuccess && !Private && !Inside && !Silent && Notice == null && Profile.HasFollows) Watch.Visit(this); if (e.IsSuccess && !Private && !Inside && !Silent && Opts.On("history.on") && Notice == null) { Profile.History.Add(Url, Title, Typed); StepOn(_how); } Typed = false; Marked = Profile.Marks.Has(Url);
            if (_toY > 0 && !Inside) { int y = _toY; _toY = 0; _ = Eval("scrollTo(0," + y + ")"); } SiteZoom();
            if (SpotNow != null && !Inside && e.IsSuccess) SpotSoon(); if (Compare.All.Count > 0) Compare.Loaded(this); Touch("done"); if (e.IsSuccess || code > 0) LoginNav();
        }
        /// <summary>이 사이트에 정해 둔 크기. 페이지가 그려지기 전에(내용이 오기 시작할 때) 맞춤</summary>
        void SiteZoom()
        {
            if (C != null && !Inside && !Floating && Opts.On("zoom.site")) { var z = Profile.Sites.Get(Site, "zoom"); double v = z != null && double.TryParse(z, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double q) ? q : Opts.Num("zoom.def") / 100; if (Math.Abs(C.ZoomFactor - v) > 0.004) { Zoom = v; C.ZoomFactor = v; } }
        }
        /// <summary>열지 못했을 때: 엔진의 오류 페이지 대신 까닭과 할 일을 우리 말로</summary>
        void NetError(CoreWebView2WebErrorStatus st)
        {
            string u = _navUrl, h = Urls.Host(u); bool name = st == CoreWebView2WebErrorStatus.HostNameNotResolved, off = st == CoreWebView2WebErrorStatus.Disconnected || !System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable(), cert = st == CoreWebView2WebErrorStatus.CertificateCommonNameIsIncorrect || st == CoreWebView2WebErrorStatus.CertificateExpired || st == CoreWebView2WebErrorStatus.CertificateIsInvalid || st == CoreWebView2WebErrorStatus.CertificateRevoked || st == CoreWebView2WebErrorStatus.ClientCertificateContainsErrors || CertError.Length > 0;
            string t, x; if (off && !Urls.IsLocal(h)) { t = "인터넷에 연결되어 있지 않습니다"; x = "Wi-Fi 나 랜선을 확인하세요. 연결되면 저절로 다시 엽니다."; } else if (name) { t = "이 주소를 찾을 수 없습니다"; x = "주소를 잘못 적었거나 사이트가 없어졌을 수 있습니다."; } else if (st == CoreWebView2WebErrorStatus.Timeout) { t = "사이트가 대답하지 않습니다"; x = "사이트가 바쁘거나 연결이 느립니다."; } else if (st == CoreWebView2WebErrorStatus.CannotConnect || st == CoreWebView2WebErrorStatus.ServerUnreachable || st == CoreWebView2WebErrorStatus.ConnectionReset || st == CoreWebView2WebErrorStatus.Unknown && Urls.IsLocal(h)) { t = "사이트에 연결하지 못했습니다"; x = Urls.IsLocal(h) ? "이 주소에서 돌고 있는 서버가 없습니다." : "사이트가 꺼져 있거나 방화벽 · 프록시가 막고 있을 수 있습니다."; } else { t = "페이지를 열지 못했습니다"; x = "잠시 뒤에 다시 시도하세요."; }
            string key = NowWeb.KeyOf(u), sha = _certSha; if (cert && Urls.IsLocal(h) && (_cert == "new" || _cert == "changed"))
            {
                bool ch = _cert == "changed"; string old = NowWeb.Trusted(key) ?? NowWeb.Find(key)?.Print; Notice = new Notice { Kind = "error", Icon = ch ? Ic.Warn : Ic.Unlock, Danger = ch, Title = I18n.T(ch ? "이 기기의 인증서가 달라졌습니다" : "처음 여는 기기입니다"), Text = h + "\n" + (ch ? I18n.F("앱을 다시 설치했거나 인증서를 새로 만들었다면 정상입니다. 그런 적이 없다면 다른 기기가 그 주소를 쓰고 있을 수 있으니 열지 마세요.\n기억한 지문  {0}\n지금 지문  {1}", NowWeb.Short(old), NowWeb.Short(sha)) : I18n.F("이 앱은 스스로 만든 인증서를 씁니다. 그 기기의 앱에 보이는 인증서 지문이 아래와 같으면 여세요. 다음부터는 묻지 않고, 달라지면 알립니다.\n지문  {0}", NowWeb.Short(sha))),
                    Buttons = new (string, Action, bool)[] { (I18n.T("돌아가기"), () => Leave(), ch), (I18n.T(ch ? "새 인증서로 기억하고 열기" : "이 기기가 맞으니 열기"), () => { if (Private && _bad != null) Allowed.Allow(_bad.Key, _bad.Print, _bad.Kind, J.Now); else NowWeb.Trust(key, sha); Notice = null; Go(u); }, !ch) } }; Offline = false; SetUrl(u); Touch("notice"); return;
            }
            if (cert) { CertNotice(u, CertError.Length > 0 ? CertError : st.ToString()); return; }
            string road = Roads.Why(h); bool sec = u.StartsWith("https:", StringComparison.OrdinalIgnoreCase) && !Urls.IsLocal(h) && !off; (string, Action, bool)? extra = null, extra2 = null;
            if (road == "dns") { t = "암호화 DNS 서버가 대답하지 않습니다"; x = "보통 DNS 로 몰래 바꾸지 않고 멈췄습니다. 다른 서버를 고르거나 잠시 뒤에 다시 시도하세요."; extra = (I18n.T("접속 설정"), () => Win?.Open("now://network", this, true), false); extra2 = (I18n.T("암호화 DNS 끄기"), () => { Notice = null; Opts.Set("net.dns", "off"); if (!Web.NeedsRestart) Go(u); }, false); }
            else if (road == "blocked") { t = "고른 DNS 서버가 이 주소를 막았습니다"; x = "광고나 위험한 사이트로 등록된 이름입니다. 꼭 열어야 하면 다른 DNS 서버를 고르세요."; extra = (I18n.T("접속 설정"), () => Win?.Open("now://network", this, true), false); }
            else if (road == "none") { t = "이 주소를 찾을 수 없습니다"; x = "주소를 잘못 적었거나 사이트가 없어졌을 수 있습니다."; name = true; }
            else if (road == "cut" && Roads.Detours(h)) { t = "우회해도 열리지 않았습니다"; x = "아는 방법을 모두 써 보았지만 연결이 끊겼습니다. 사이트가 꺼져 있거나 주소 자체가 막혔을 수 있습니다."; }
            else if (sec && !name && !Roads.Detours(h) && Opts.Str("proxy").Trim().Length == 0 && (st == CoreWebView2WebErrorStatus.ConnectionReset || st == CoreWebView2WebErrorStatus.ConnectionAborted || road == "cut")) { t = "연결이 중간에 끊겼습니다"; x = "사이트 이름을 보고 연결을 끊는 망에서 막힌 사이트로 보입니다. 우회하면 이름을 나누어 보내 열릴 수 있습니다. 내용은 암호화된 그대로입니다."; extra = (I18n.T("우회해서 열기"), () => { Notice = null; Touch("notice"); Roads.Detour(this, u); }, false); }
            var b = new List<(string, Action, bool)> { (I18n.T("다시 시도"), () => { Notice = null; Go(u); }, true) }; if (extra != null) b.Add(extra.Value); if (extra2 != null) b.Add(extra2.Value); if (CanBack || Past.Count > 0) b.Add((I18n.T("돌아가기"), () => Leave(), false)); if (name) b.Add((I18n.F("“{0}” 검색", h), () => { Notice = null; Go(Search.UrlFor(h)); }, false));
            Notice = new Notice { Kind = "error", Icon = off ? Ic.Globe : Ic.Warn, Title = I18n.T(t), Text = (h.Length > 0 ? h + "\n" : "") + I18n.T(x) + "\n(" + st + ")", Buttons = b.ToArray() }; Offline = off && !Urls.IsLocal(h); _errNav = _navId; SetUrl(u); Touch("notice");
        }
        // 내려받기가 된 이동은 끊긴 것처럼 끝나고, 받기 시작 소식이 조금 늦게 올 수 있음
        /// <summary>글은 다 왔는데 끝나지 않는 그림 · 틀 · 실시간 연결이 남은 페이지: 10초 뒤에는 여는 중 표시만 끝냄 (받는 일은 그대로 이어짐)</summary>
        async void Usable(ulong nav) { await System.Threading.Tasks.Task.Delay(10000); if (C != null && nav == _navId && Loading) { Loading = false; Touch("load"); } }
        async void Later0(CoreWebView2WebErrorStatus st, ulong nav) { await System.Threading.Tasks.Task.Delay(900); if (C != null && nav == _navId && !_noErr && _answered != nav && Notice == null && !Loading && _want.Length == 0) NetError(st); }
        public void Reload0() { string u = _navUrl; Offline = false; Notice = null; Go(u); }
        ulong _errNav, _answered; /* 서버가 대답한 이동: 페이지가 안 열렸으면 내려받기나 빈 답이지 오류가 아님 */ bool _noErr;   // 내려받기로 끝난 이동 · 사용자가 멈춘 이동은 오류가 아님
        public bool Offline;
        async void OnIcon(object o, object e)
        {
            if (C == null || Inside) return; string host = Urls.Host(Url); if (string.IsNullOrEmpty(W.FaviconUri)) return;
            try { using (var s = await W.GetFaviconAsync(CoreWebView2FaviconImageFormat.Png)) { if (s == null || C == null || Urls.Host(Url) != host) return; using (var ms = new MemoryStream()) { s.CopyTo(ms); if (ms.Length < 60) return; ms.Position = 0; using (var i = Image.FromStream(ms)) Icon = Icons.Shrink(i); } Profile.Icons.Put(host, Icon, !Private); Touch("icon"); } } catch { }
        }

        // ── 새 창 · 팝업 ──
        bool _opened; DateTime _popUntil;
        /// <summary>막았던 창을 그 페이지가 다시 열게 함: 로그인 · 결제 창이 연 페이지에 결과를 돌려줄 수 있음. 빈 창(글이나 양식을 나중에 넣는 것)은 단추를 다시 눌러야 함</summary>
        void PopOnce(string u, string name, string size) { DropBar("popup"); if (C == null) return; if (!Urls.IsWeb(u)) { _popUntil = DateTime.UtcNow.AddSeconds(90); Win?.Toast(I18n.T("창을 허용했습니다. 페이지의 단추를 다시 눌러 주세요")); return; } _popUntil = DateTime.UtcNow.AddSeconds(4); _ = Eval("void window.open(" + MiniJson.Write(u) + "," + MiniJson.Write(name) + "," + MiniJson.Write(size) + ")", true, false); }
        async void OnNewWindow(object o, CoreWebView2NewWindowRequestedEventArgs e)
        {
            e.Handled = true; string u = e.Uri; var win = Win; if (win == null) return; if (!Inside && Own.Inner(u)) { OwnAsk(u); return; } if (Urls.Host(u) == Host || u.StartsWith("file:", StringComparison.OrdinalIgnoreCase)) return;
            if (Inside) { if (Urls.IsWeb(u)) win.Open(u, this, true); return; }
            if (e.IsUserInitiated && (Control.ModifierKeys & (Keys.Shift | Keys.Control)) == Keys.Shift && Urls.IsWeb(u)) { win.BeginInvoke((Action)(() => win.PeekV.Open(u, this))); return; }
            string site = Site; bool allow = Profile.Sites.Get(site, "popup") == "allow";
            if (!allow && DateTime.UtcNow > _popUntil && ((!e.IsUserInitiated && Opts.On("popup.block")) || Profile.Sites.Get(site, "popup") == "block" || PopupAd(u)))
            {
                string pn = e.Name ?? "", ps = e.WindowFeatures.HasSize ? "width=" + e.WindowFeatures.Width + ",height=" + e.WindowFeatures.Height : ""; Count("popup", u, -1); var old = Bars.FirstOrDefault(b => b.Id == "popup"); if (old != null) Bars.Remove(old);
                Bars.Add(new Bar { Id = "popup", Icon = Ic.Window, Text = I18n.F("팝업을 막았습니다: {0}", Short(u)), Buttons = new (string, Action, bool)[] { (I18n.T("한 번 열기"), () => PopOnce(u, pn, ps), false), (I18n.F("{0} 은(는) 항상 허용", site), () => { Profile.Sites.Set(site, "popup", "allow"); PopOnce(u, pn, ps); }, false) } }); Touch("bars"); return;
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
            DropBar(id);   // 같은 것을 또 물으면 앞의 물음에는 아니라고 답함 (답을 못 받은 페이지가 멈춰 기다리지 않게)
            Bars.Add(new Bar { Id = id, Icon = Perms.TryGetValue(k, out var p) ? p.icon : Ic.Info, Text = I18n.F("{0} 의 요청: {1}", host, PermName(k)), Closed = () => End(CoreWebView2PermissionState.Deny, false), Buttons = new (string, Action, bool)[] { (I18n.T("이번만"), () => End(CoreWebView2PermissionState.Allow, false), false), (I18n.T("허용"), () => End(CoreWebView2PermissionState.Allow, true), true), (I18n.T("차단"), () => End(CoreWebView2PermissionState.Deny, true), false) } }); Touch("bars");
        }
        // 새 방식(화면 합성)에서 한글 조합이 시작되지 않는 PC: 예전 방식으로 바꿀지 한 줄로 물음
        static bool _imeAsked; void ImeTrouble()
        {
            if (_imeAsked || Pane == null || !Pane.Composed) return; _imeAsked = true; Kit.Log("한글 조합이 시작되지 않음"); Bars.Add(new Bar { Id = "keep-ime", Icon = Ic.Keyb, Text = I18n.T("이 페이지에 한글이 입력되지 않나요? 페이지를 띄우는 방식을 바꾸면 됩니다."), Buttons = new (string, Action, bool)[] { (I18n.T("방식 바꾸기"), () => { DropBar("keep-ime"); Opts.Set("engine.host", "window"); foreach (var t in App.Tabs.ToList()) t.Discard(); foreach (var w in App.Windows) w.WakeShown(); }, true), (I18n.T("입력됩니다"), () => { DropBar("keep-ime"); Opts.Set("ime.watch", false); }, false) } }); Touch("bars");
        }
        /// <summary>개발 화면에서 고른 엔진의 진단 화면만 (주소 칸에는 우리 이름으로 보임)</summary>
        string _diag = ""; public bool OpenDiag(string name) { if (!Inside || C == null || !Own.Diag.Contains(name)) return false; _diag = "edge://" + name; W.Navigate(_diag); return true; }
        void OwnAsk(string u) { string n = Own.Of(u); if (n == null || Bars.Any(b => b.Id == "own")) return; Bars.Add(new Bar { Id = "own", Icon = Ic.Gear, Text = I18n.F("이 페이지가 {0} 화면을 열려고 했습니다", Pages.Title(n)), Buttons = new (string, Action, bool)[] { (I18n.T("열기"), () => { DropBar("own"); Win?.Open(n, this, true); }, false), (I18n.T("닫기"), () => DropBar("own"), false) } }); Touch("bars"); }
        static readonly HashSet<string> OwnSchemes = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "http", "https", "file", "data", "blob", "about", "javascript", "view-source", "edge", "chrome", "chrome-extension", "chrome-error", "devtools", "ftp", "filesystem", "now", "connet", "microsoft-edge" };
        static bool Elsewhere(string u) { int c = u.IndexOf(':'); return c > 1 && !OwnSchemes.Contains(u.Substring(0, c)); }
        /// <summary>휴대폰에서만 뜻이 있는 주소 (카드 · 은행 앱을 부르는 intent: 등)</summary>
        static bool Phone(string u) => u.StartsWith("intent:", StringComparison.OrdinalIgnoreCase) || u.StartsWith("market:", StringComparison.OrdinalIgnoreCase) || u.StartsWith("android-app:", StringComparison.OrdinalIgnoreCase);
        void PhoneBar(string u) { Bars.RemoveAll(b => b.Id == "ext"); string back = null; try { var m = System.Text.RegularExpressions.Regex.Match(u, @"S\.browser_fallback_url=([^;]+)"); if (m.Success) back = Uri.UnescapeDataString(m.Groups[1].Value); } catch { } var l = new List<(string, Action, bool)>(); if (back != null && Urls.IsWeb(back)) l.Add((I18n.T("대신 웹으로 열기"), () => { DropBar("ext"); Go(back); }, true)); Bars.Add(new Bar { Id = "ext", Icon = Ic.Phone, Text = I18n.T("휴대폰 앱을 여는 주소라 PC 에서는 열 수 없습니다. 페이지에서 다른 방법을 고르세요"), Buttons = l.ToArray() }); Touch("bars"); }
        void OnExternal(object o, CoreWebView2LaunchingExternalUriSchemeEventArgs e)
        {
            e.Cancel = true; string u = e.Uri, from = Urls.Host(e.InitiatingOrigin ?? ""); int c = u.IndexOf(':'); if (c <= 0) return; string sc = u.Substring(0, c).ToLowerInvariant(); if (sc == "now" || sc == "connet") return; if (sc == "microsoft-edge") { string to = Own.Of(u); if (to == null) return; if (to.StartsWith("now://")) { OwnAsk(u); return; } Bars.RemoveAll(b => b.Id == "ext"); Bars.Add(new Bar { Id = "ext", Icon = Ic.Globe, Text = I18n.F("다른 주소를 열려고 합니다: {0}", Short(to)), Buttons = new (string, Action, bool)[] { (I18n.T("열기"), () => { DropBar("ext"); Win?.Open(to, this, true); }, true), (I18n.T("열지 않기"), () => DropBar("ext"), false) } }); Touch("bars"); return; }
            if (new[] { "javascript", "file", "data", "vbscript", "ms-msdt", "search-ms", "ms-officecmd", "ms-appinstaller", "shell", "res" }.Contains(sc)) { Bars.Add(new Bar { Id = "ext", Icon = Ic.Warn, Text = I18n.F("위험할 수 있는 연결({0}:)을 막았습니다", sc) }); Touch("bars"); return; }
            string app = Shell.AppFor(sc); if (app == null) { Bars.RemoveAll(b => b.Id == "ext"); Bars.Add(new Bar { Id = "ext", Icon = Ic.Info, Text = I18n.F("{0}: 주소를 여는 프로그램이 없습니다", sc) }); Touch("bars"); return; }
            Bars.RemoveAll(b => b.Id == "ext"); Bars.Add(new Bar { Id = "ext", Icon = Ic.Window, Text = I18n.F("{0} 에서 {1} 을(를) 열려고 합니다", from.Length > 0 ? from : I18n.T("이 페이지"), app), Buttons = new (string, Action, bool)[] { (I18n.T("열기"), () => { DropBar("ext"); Kit.Open(u); }, true), (I18n.T("열지 않기"), () => DropBar("ext"), false) } }); Touch("bars");
        }
        string _cert = "", _certSha = ""; public string CertError = "";
        void OnAuth(object o, CoreWebView2BasicAuthenticationRequestedEventArgs e)
        {
            if (Silent || Win == null) { e.Cancel = true; return; } var d = e.GetDeferral(); string h = Urls.Host(e.Uri); _login++; Win.BeginInvoke((Action)(() => { try { if (!Win.AskLogin(h, e.Uri.StartsWith("https") && !_seenBad.ContainsKey(Risks.KeyOf(e.Uri)), out var user, out var pw)) e.Cancel = true; else { e.Response.UserName = user; e.Response.Password = pw; } } catch { e.Cancel = true; } finally { _login--; _wantAt = DateTime.UtcNow; _wantGot = DateTime.MaxValue; _answered = 0; d.Complete(); } }));
        }
        int _crashes; DateTime _lastCrash;
        void OnFail(object o, CoreWebView2ProcessFailedEventArgs e)
        {
            Kit.Log("프로세스 문제: " + e.ProcessFailedKind + " " + e.Reason + " exit=" + e.ExitCode);
            if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited) { App.EngineDied(); return; }
            if (e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessExited && e.ProcessFailedKind != CoreWebView2ProcessFailedKind.RenderProcessUnresponsive) return;
            bool hung = e.ProcessFailedKind == CoreWebView2ProcessFailedKind.RenderProcessUnresponsive; if (hung) { if (Bars.Any(b => b.Id == "hung")) return; Bars.Add(new Bar { Id = "hung", Icon = Ic.Clock, Text = I18n.T("페이지가 대답하지 않습니다"), Buttons = new (string, Action, bool)[] { (I18n.T("기다리기"), () => DropBar("hung"), false), (I18n.T("다시 읽기"), () => { Bars.Clear(); Bank(); Drop(); _ = Ensure(); }, true) } }); Touch("bars"); Awake(); return; }
            bool oom = e.Reason == CoreWebView2ProcessFailedReason.OutOfMemory; Win.BeginInvoke((Action)(() => { if (_closed) return; Bank(); Drop(); if ((DateTime.UtcNow - _lastCrash).TotalSeconds > 60) _crashes = 0; _lastCrash = DateTime.UtcNow; Notice = new Notice { Kind = "crash", Icon = Ic.Warn, Title = I18n.T(oom ? "메모리가 모자라 페이지가 멈췄습니다" : "페이지가 멈췄습니다"), Text = I18n.T(oom ? "메모리 상한을 올리거나 다른 탭을 닫은 뒤 다시 읽어 보세요." : "다른 탭에는 영향이 없습니다."), Buttons = new (string, Action, bool)[] { (I18n.T("다시 읽기"), () => { Notice = null; _ = Ensure(); Touch("notice"); }, true), (I18n.T("탭 닫기"), () => Win.CloseTab(this), false) } }; Touch("notice"); }));
        }
        /// <summary>대답하지 않던 페이지가 다시 대답하면 알림을 거둠</summary>
        async void Awake() { var c = C; if (await Eval("1") != null && C == c) DropBar("hung"); }
        void OnKey(object o, CoreWebView2AcceleratorKeyPressedEventArgs e)
        {
            if (e.KeyEventKind != CoreWebView2KeyEventKind.KeyDown && e.KeyEventKind != CoreWebView2KeyEventKind.SystemKeyDown) return; var k = (Keys)e.VirtualKey | (Control.ModifierKeys & Keys.Modifiers); if (Win != null && Win.HandleKey(k, true, e.PhysicalKeyStatus.WasKeyDown != 0)) e.Handled = true;
        }
    }
}
