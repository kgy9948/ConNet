// 탭 하나: 필요할 때만 엔진을 만들고(게으른 탭), 재우고, 버리고, 되살림. 이전/다음 기록은 버린 뒤에도 이어짐
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public enum TabState { Empty, Live, Asleep, Off }
    public sealed class Hop { public string Url, Title; /// <summary>엔진의 번호 · 스스로 넘어간 자리 (뒤로 갈 때 건너뜀)</summary>
        public double Id; public bool Skip; }
    public sealed class Group { public string Id = Guid.NewGuid().ToString("N").Substring(0, 8), Name = ""; public Color Color; public bool Folded; }
    /// <summary>페이지 위에 덮는 안내 (막은 페이지 · HTTPS 없음 · 페이지 멈춤)</summary>
    public sealed class Notice { public string Kind, Icon, Title, Text; public bool Danger, Stay; public (string text, Action act, bool primary)[] Buttons; }   // Stay: 보던 페이지는 그대로 있고 새 이동만 막음
    /// <summary>도구 막대 아래 한 줄 안내 (권한 · 팝업 · 바깥 프로그램)</summary>
    public sealed class Bar { public string Id, Icon, Text; public (string text, Action act, bool primary)[] Buttons; public Action Closed; }

    public sealed partial class Tab
    {
        public const string Start = "now://start", Host = "connet.internal", Root = "https://" + Host + "/";
        public readonly string Id = Guid.NewGuid().ToString("N").Substring(0, 10); public readonly Profile Profile; public BrowserForm Win;
        public string Url = Start, Title = "", Error = ""; public Bitmap Icon; public bool Pinned, Muted, Audible, Loading, Private, Full, Typed, Dirty, Marked, Desktop; public float NX = float.NaN, NY; public string Box = "", Space = "", Status = "";
        public Group Group; public Tab Parent; public bool Folded; public DateTime Seen = DateTime.UtcNow, Born = DateTime.UtcNow; public TabState State = TabState.Empty; public int ScrollY; public double Zoom = 1;
        public readonly List<Hop> Past = new List<Hop>(), Next = new List<Hop>(); List<Hop> _live = new List<Hop>(); int _at;
        public Notice Notice; public readonly List<Bar> Bars = new List<Bar>();
        public CoreWebView2Controller C; public CoreWebView2 W => C?.CoreWebView2; public WebPane Pane; Task _making; public bool Inside; bool _closed;
        /// <summary>글만 읽으려고 창 없이 잠깐 연 탭 (바뀐 곳 확인): 기록 · 물음 · 받기 없음</summary>
        public bool Silent; public int Code; public List<string> MarkNow;
        public object Tag; public bool IsStart => Url == Start; public bool Closed => _closed;
        public string Site => Urls.Site(Url);
        public string ShownTitle => Aim.Length > 0 ? Urls.Pretty(Aim) : Title.Length > 0 ? Title : IsStart ? I18n.T(Private ? "비공개 새 탭" : "새 탭") : Urls.Pretty(Url);
        public Tab(Profile p, bool priv) { Profile = p; Private = priv; }
        internal void Touch(string what = "") => Win?.TabTouched(this, what);

        // ── 이동 ──
        /// <summary>새 탭의 첫 주소 (이전 기록 없이)</summary>
        public void Init(string url, string title = null) { Url = Norm(url); Title = title ?? (Url.StartsWith("now://") && Url != Start ? Pages.Title(Url) : ""); Icon = Profile.Icons.Get(Urls.Host(Url)); State = Url == Start ? TabState.Empty : TabState.Off; }
        static string Norm(string u) { u = (u ?? "").Trim(); if (u.Length == 0) return Start; if (u.StartsWith("connet://", StringComparison.OrdinalIgnoreCase)) u = "now://" + u.Substring(9); u = Own.Of(u) ?? u; return u.StartsWith(Start, StringComparison.OrdinalIgnoreCase) ? Start : u.StartsWith("now://", StringComparison.OrdinalIgnoreCase) ? u.ToLowerInvariant() : u; }
        /// <summary>주소로 가기 (주소 표시줄 · 링크 · 북마크). now:// 는 내부 페이지</summary>
        public string Aim = ""; public string AddrUrl => Aim.Length > 0 ? Aim : Url;   // Aim: 가려고 했지만 아직 열리지 않은 주소. 사이트가 대답할 때까지, 멈춰도 보여 줌
        public void Go(string url, bool typed = false)
        {
            url = Norm(url); Aim = ""; _halt = false; _way = "typed"; Typed = typed; Notice = null; Bars.Clear(); Gone?.Say(this); Error = ""; bool inside = url.StartsWith("now://");
            if (C != null && inside == Inside && url != Start) { Next.Clear(); if (!inside) Bound(url); else { _goNo++; Unwant(); } Quiet0(); if (_setting) { Url = url; Title = ""; Touch("nav"); return; } if (!inside && url != Url) { Aim = url; Touch("load"); } Nav(url); return; }
            _goNo++; Unwant(); if (C != null) { var p0 = Past.ToList(); Bank(); Shelve(p0, null); }   // 종류가 바뀌면 엔진을 새로 (저장 공간이 다름)
            if (Url != url) { Past.Add(new Hop { Url = Url, Title = Title }); Next.Clear(); }
            if (_shelf != null && Next.Count == 0 && _shelf.Url != Past.LastOrDefault()?.Url) DropShelf(); ScrollY = 0; Init(url); Loading = false; Touch("nav"); if (url != Start && Win != null && Win.IsShown(this)) { if (!inside) Bound(url); _ = Ensure(); }
        }
        void Nav(string url) { _halt = false; if (url.StartsWith("now://")) url = Root + "index.html#" + url.Substring(6); try { _ours = url; if (!Inside) { string h = Urls.Host(url); if (_primeRev != Rev || !_primed.ContainsKey(h) || _earlyRev != Rev) { _ = PrimeGo(url, h, _goNo); return; } } Drive(url); } catch (Exception ex) { Kit.Log("이동 실패: " + ex.Message); Notice = new Notice { Kind = "bad", Icon = Ic.Warn, Title = I18n.T("이 주소는 열 수 없습니다"), Text = url }; Unwant(); Loading = false; Touch("notice"); } }
        async Task PrimeGo(string url, string h, int no) { try { await Task.WhenAny(Task.WhenAll(Prime(h), Early()), Task.Delay(1200)); if (C != null && no == _goNo && _halt == false) Drive(url); } catch (Exception ex) { Kit.Log("이동 실패: " + ex.Message); if (no == _goNo && C != null) { Unwant(); Loading = false; Notice = new Notice { Kind = "bad", Icon = Ic.Warn, Title = I18n.T("이 주소는 열 수 없습니다"), Text = url }; Touch("notice"); } } }
        /// <summary>양식을 보내서 열린 주소들. 새로 고치면 같은 양식(주문 · 결제)이 또 보내지므로 먼저 물어봄</summary>
        readonly HashSet<string> _posts = new HashSet<string>();
        public void Reload(bool hard = false) { if (C != null && Notice == null && _posts.Contains(Url) && Win != null && !Win.AskPlain(I18n.T("양식을 다시 보낼까요?") + "\n" + I18n.T("이 페이지는 양식을 보내서 열린 것입니다. 새로 고치면 주문이나 결제가 한 번 더 될 수 있습니다."), "다시 보내기")) return; Notice = null; if (IsStart) { Touch("nav"); return; } if (C == null) { _ = Ensure(); return; } if (hard) _ = Cdp("Page.reload", "{\"ignoreCache\":true}"); else if (Aim.Length > 0) Nav(Aim); else if (!Inside && Urls.IsWeb(Url) && Blank) Nav(Url); else { _halt = false; W.Reload(); } }
        /// <summary>엔진에 아직 아무 페이지도 열리지 않음 (첫 이동을 멈췄거나 대답이 없었음)</summary>
        bool Blank { get { try { return W.Source.Length == 0 || W.Source == "about:blank"; } catch { return false; } } }
        bool _halt;   // 사용자가 멈춤: 가려던 주소를 지우지 않음
        int _haltAt; public void Stop() { _noErr = _halt = true; _haltAt = Environment.TickCount; _ours = ""; _goNo++; GiveUp("멈춤");  try { W?.Stop(); } catch { } Loading = false; Touch("load"); }
        public bool CanBack => EngBack || Past.Count > 0; public bool CanNext => EngNext || Next.Count > 0;
        // 엔진이 막 죽은 뒤에는 물어보기만 해도 예외가 나므로 '없음' 으로 침
        bool EngBack { get { try { return C != null && W.CanGoBack; } catch { return false; } } } bool EngNext { get { try { return C != null && W.CanGoForward; } catch { return false; } } }
        public void Back() { Aim = ""; _goNo++; GiveUp("뒤로"); if (Under && Uncover()) return; Notice = null; if (EngBack) { int n = StepsBack(); if (n == 1) { W.GoBack(); return; } if (n > 1) { _ = Jump(-n, _live[_at - n]); return; } } if (Past.Count == 0) return; if (Unshelve(Past[Past.Count - 1], true)) return; var p0 = Past.ToList(); var n0 = Next.ToList(); Bank(); Shelve(p0, n0); var h = Past[Past.Count - 1]; Past.RemoveAt(Past.Count - 1); Next.Insert(0, new Hop { Url = Url, Title = Title }); Jump(h); }
        public void Forward() { Aim = ""; _goNo++; GiveUp("앞으로"); Notice = null; if (EngNext) { W.GoForward(); return; } if (Next.Count == 0) return; if (Unshelve(Next[0], false)) return; var p0 = Past.ToList(); var n0 = Next.ToList(); Bank(); Shelve(p0, n0); var h = Next[0]; Next.RemoveAt(0); Past.Add(new Hop { Url = Url, Title = Title }); Jump(h); }
        /// <summary>기록에서 여러 칸 한 번에 (메뉴에서 고른 곳)</summary>
        public async Task Jump(int delta, Hop h) { int k = _at + delta; if (C != null && k >= 0 && k < _live.Count) { var r = await Cdp("Page.getNavigationHistory"); var e = r?.Objs("entries").ToList(); int cur = (int)(r?.N("currentIndex") ?? -1) + delta; if (e != null && cur >= 0 && cur < e.Count) { await Cdp("Page.navigateToHistoryEntry", MiniJson.O("entryId", e[cur].N("id"))); return; } } Go(h.Url); }
        public void ReloadUa() { try { ApplyUa(Site); } catch { } Reload(); }
        void Jump(Hop h) { Drop(); Url = h.Url; Title = h.Title ?? ""; ScrollY = 0; Icon = Profile.Icons.Get(Urls.Host(Url)); State = h.Url == Start ? TabState.Empty : TabState.Off; Touch("nav"); if (Url != Start && Win != null && Win.IsShown(this)) _ = Ensure(); }
        // ── 새 탭 화면 · 내부 페이지로 갈 때는 엔진이 달라 떠난 페이지를 엔진이 간직할 수 없음 → 엔진째로 잠시 옆에 둠. 돌아오면 그대로, 5분이 지나거나 다른 곳으로 가면 닫음 ──
        sealed class Shelf { public CoreWebView2Controller C; public WebPane Pane; public string Url, Title; public Bitmap Icon; public List<Hop> Past, Next; public Dictionary<string, string> Primed; public List<string> Early; public int EarlyRev, EarlyUs, PrimeRev, ScrollY; public bool Auto, Wall, Net, Dark, Inside; public string Stamp; public Dictionary<string, int> Hits; public int Blocked; }
        Shelf _shelf; Timer _shelfT; public bool Shelved => _shelf != null;
        void Shelve(List<Hop> past, List<Hop> next)
        {
            if (C == null || Pane == null || Floating || _setting || Loading || Notice != null || !Urls.IsWeb(Url) || Downloads.Busy(C)) { Drop(); return; } DropShelf(); var s = new Shelf { C = C, Pane = Pane, Url = Url, Title = Title, Icon = Icon, Past = past, Next = next, Primed = new Dictionary<string, string>(_primed), Early = _early.ToList(), EarlyRev = _earlyRev, EarlyUs = _earlyUs, PrimeRev = _primeRev, ScrollY = ScrollY, Auto = _auto, Wall = _wall, Net = _net, Dark = _dark };
            Keep(); var c = C; _ = Eval("for(const m of document.querySelectorAll('video,audio'))m.pause()", false, false); C = null; Drop(); Pane.Visible = false; Pane = null; _shelf = s; try { c.CoreWebView2.IsMuted = true; c.IsVisible = false; } catch { DropShelf(); return; }
            if (_shelfT == null) { _shelfT = new Timer { Interval = 300000 }; _shelfT.Tick += (o, e) => DropShelf(); } _shelfT.Stop(); _shelfT.Start();
        }
        bool Unshelve(Hop h, bool back)
        {
            var s = _shelf; if (s == null || h.Url != s.Url) return false; try { if (s.C.CoreWebView2.IsSuspended) s.C.CoreWebView2.Resume(); } catch { DropShelf(); return false; }
            if (back) s.Next = new List<Hop> { new Hop { Url = Url, Title = Title } }.Concat(Next).ToList(); _shelf = null; _shelfT.Stop(); Drop(); try { Pane?.Dispose(); } catch { } C = s.C; Pane = s.Pane; Inside = false; Url = s.Url; Title = s.Title; Icon = s.Icon; ScrollY = s.ScrollY; State = TabState.Live; Past.Clear(); Past.AddRange(s.Past); Next.Clear(); Next.AddRange(s.Next); foreach (var x in s.Primed) _primed[x.Key] = x.Value; _early.AddRange(s.Early); _earlyRev = s.EarlyRev; _earlyUs = s.EarlyUs; _primeRev = s.PrimeRev; _auto = s.Auto; _wall = s.Wall; _net = s.Net; _dark = s.Dark; _navUrl = Url; Touched = true; _shRev = -1; _hist = true; Marked = Profile.Marks.Has(Url);
            try { C.CoreWebView2.IsMuted = Muted; } catch { } Win?.Adopt(this); Attach(); PullHistory(); Touch("made"); Touch("nav"); return true;
        }
        internal void DropShelf() { var s = _shelf; if (s == null) return; _shelf = null; _shelfT?.Stop(); try { s.Pane.Detach(); Downloads.Close(s.C); } catch { } try { s.Pane.Dispose(); } catch { } }
        /// <summary>엔진 안의 이전/다음 목록을 우리 목록으로 옮김 (엔진을 버리기 전)</summary>
        void Bank() { if (C == null || _live.Count == 0) return; for (int i = 0; i < _at && i < _live.Count; i++) if (!_live[i].Skip) Past.Add(_live[i]); for (int i = _live.Count - 1; i > _at; i--) Next.Insert(0, _live[i]); _live = new List<Hop>(); _at = 0; if (Past.Count > 60) Past.RemoveRange(0, Past.Count - 60); }
        public List<Hop> AllPast() { var l = new List<Hop>(Past); for (int i = 0; i < _at && i < _live.Count; i++) l.Add(_live[i]); return l; }
        public List<Hop> AllNext() { var l = new List<Hop>(); for (int i = _at + 1; i < _live.Count; i++) l.Add(_live[i]); l.AddRange(Next); return l; }
        async void PullHistory()
        {
            var r = await Cdp("Page.getNavigationHistory"); if (r == null || C == null) return; int at = (int)r.N("currentIndex"); var l = r.Objs("entries").Select(e => new Hop { Url = Pages.Outer(e.S("url")), Title = e.S("title"), Id = e.N("id") }).ToList();
            // 처음의 about:blank 는 뺌
            while (l.Count > 0 && l[0].Url == "about:blank" && at > 0) { l.RemoveAt(0); at--; } int was = _at, n0 = _live.Count; if (!Inside && at < l.Count) MarkHops(l, at); _live = l; _at = at; Touch("hist"); if (n0 > 0 && !Inside) SoftMove(was, n0, at, l.Count);
        }

        // ── 엔진 만들기 · 재우기 · 버리기 ──
        public Task Ensure() { if (C != null || IsStart || _closed) return Task.CompletedTask; if (_making != null && !_making.IsCompleted) return _making; return _making = MakeAsync(); }
        bool _setting;
        async Task MakeAsync()
        {
            try
            {
                again: Loading = true; Touch("load"); await Web.Get(); if (_closed) return;
                Inside = Url.StartsWith("now://"); if (Pane == null || Pane.IsDisposed) Pane = new WebPane(this); if (!Pane.IsHandleCreated) { var _h = Pane.Handle; }
                Win?.Adopt(this); var c = await WebPane.Make(Pane, Web.Options(Profile.Id, Box, Private, Inside)); if (_closed || C != null) { c.Close(); return; } if (IsStart || Url.StartsWith("now://") != Inside) { c.Close(); if (IsStart) { Loading = false; State = TabState.Empty; return; } goto again; }   // 만드는 동안 다른 곳으로 감
                C = c; Pane.Attach(c); State = TabState.Live; c.AllowExternalDrop = true; c.Bounds = new Rectangle(Point.Empty, Pane.ClientSize); c.IsVisible = Win != null && Win.IsShown(this) && Win.Visible && Win.WindowState != FormWindowState.Minimized;
                Hook(); _toY = ScrollY; _setting = true; try { var su = Setup(); if (await Task.WhenAny(su, Task.Delay(5000)) != su) Kit.Log("준비가 끝나지 않아 먼저 감"); else await su; } catch (Exception ex) when (C != c) { Kit.Log("준비 중에 옮겨 감: " + ex.Message); } finally { if (C == c) _setting = false; } if (_closed || C != c) return; Nav(Url); Touch("made"); if (Win != null && Win.IsShown(this)) Win.PageReady(this);
            }
            catch (Exception ex)
            {
                Loading = false; Kit.Log("엔진 만들기 실패: " + ex); bool none = Web.RuntimeVersion() == null;
                Notice = none ? new Notice { Kind = "runtime", Icon = Ic.Warn, Title = I18n.T("웹 엔진이 설치되어 있지 않습니다"), Text = I18n.T("페이지를 보려면 Microsoft Edge WebView2 런타임이 필요합니다. Windows 11 에는 들어 있습니다. Microsoft 의 공식 페이지에서 받아 설치한 뒤 다시 시도하세요."), Buttons = new (string, Action, bool)[] { (I18n.T("Microsoft 페이지 열기"), () => Kit.Open("https://developer.microsoft.com/microsoft-edge/webview2/#download"), true), (I18n.T("다시 시도"), () => { Web.Reset(); Reload(); }, false) } }
                    : new Notice { Kind = "engine", Icon = Ic.Warn, Title = I18n.T("웹 엔진을 시작하지 못했습니다"), Text = ex.Message, Buttons = new (string, Action, bool)[] { (I18n.T("다시 시도"), () => { Web.Reset(); Reload(); }, true) } }; Touch("notice");
            }
        }
        /// <summary>엔진만 닫음. 주소 · 제목 · 기록은 남음</summary>
        void Drop() { Float?.Lost(); _kids.Clear(); _kidsOn = false; _vf = null; DropAsk(); var c = C; C = null; if (_setting) { _setting = false; _making = null; }   // 준비하던 엔진을 닫으면 그 답은 오지 않으므로 새로 만들게
             _content = 0; _gen++; _primed.Clear(); _early.Clear(); _earlyRev = -1; _auto = _wall = _net = _dark = false; _late = null; if (Audible) App.Post(Sound.Duck); Audible = false; Loading = false; Aim = ""; Dirty = false; Full = false; if (c != null) { try { Pane?.Detach(); Downloads.Close(c); } catch { } } _hops.Clear(); _leftBy = ""; State = IsStart ? TabState.Empty : TabState.Off; }
        /// <summary>메모리에서 내림 (탭은 남음). 다시 보면 읽어 옴</summary>
        public void Discard() { DropShelf(); if (C == null) return; Bank(); Drop(); Touch("state"); }
        public bool CanRest => C != null && Gone == null && !Floating && !Downloads.Busy(C) && !Loading && !Full && !(Audible && !Muted) && !Dirty && Profile.Sites.Get(Site, "sleep") != "never" && !Opts.Words("sleep.never").Any(h => Site == h);
        public async Task<bool> Sleep()
        {
            if (C == null || State != TabState.Live || await Unsaved() || C == null || Showing) return false; try { C.IsVisible = false; W.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low; bool ok = await W.TrySuspendAsync(); if (C != null && !C.IsVisible && ok) { State = TabState.Asleep; Touch("state"); } return ok; } catch { return false; }
        }
        public bool Showing;
        public void SetShown(bool on)
        {
            if (!on && Floating) return; Showing = on; if (on) { Seen = DateTime.UtcNow; if (C == null) { if (!IsStart && Notice?.Kind != "crash") _ = Ensure(); return; } }
            if (C == null) return; try { C.IsVisible = on; if (on) { if (W.IsSuspended) W.Resume(); W.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Normal; if (State == TabState.Asleep) { State = TabState.Live; Touch("state"); } } } catch { }
        }
        public void Close() { _closed = true; Unwant(); _wantT?.Dispose(); _wantT = null; DropShelf(); Gone?.Bye(this); _shelfT?.Dispose(); Drop(); try { Pane?.Dispose(); } catch { } Pane = null; }
        public void Fit() { if (C == null || Pane == null) return; try { C.Bounds = new Rectangle(Point.Empty, Pane.ClientSize); } catch { } }
        public void SetMute(bool m) { Muted = m; try { if (C != null) W.IsMuted = m; } catch { } Float?.Remute(); Sound.Duck(); Sound.Tell(); Touch("audio"); }
        public void SetZoom(double z) { if (Floating) return; z = Math.Max(0.25, Math.Min(5, Math.Round(z, 2))); Zoom = z; try { if (C != null) C.ZoomFactor = z; } catch { } if (Opts.On("zoom.site") && Urls.IsWeb(Url) && !Private) { double d = Opts.Num("zoom.def") / 100; Profile.Sites.Set(Site, "zoom", Math.Abs(z - d) < 0.005 ? null : z.ToString(System.Globalization.CultureInfo.InvariantCulture)); } Touch("zoom"); }
        static readonly double[] Steps = { .25, .33, .5, .67, .75, .8, .9, 1, 1.1, 1.25, 1.5, 1.75, 2, 2.5, 3, 4, 5 };
        public void ZoomStep(int d) { double z = C?.ZoomFactor ?? Zoom; SetZoom(d > 0 ? Steps.FirstOrDefault(s => s > z + 0.005) is double u && u > 0 ? u : 5 : Steps.LastOrDefault(s => s < z - 0.005) is double v && v > 0 ? v : .25); }

        // ── 엔진에 묻기 ──
        /// <summary>DevTools 프로토콜 호출. 실패하면 null</summary>
        public async Task<Dictionary<string, object>> Cdp(string method, string args = "{}") { var w = W; if (w == null) return null; try { return MiniJson.Obj(MiniJson.Parse(await w.CallDevToolsProtocolMethodAsync(method, args))); } catch (Exception ex) { if (!_closed && C != null) Kit.Log("CDP " + method + ": " + ex.Message.Split('\n')[0]); return null; } }
        public Task<Dictionary<string, object>> Cdp(string method, Dictionary<string, object> a) => Cdp(method, MiniJson.Write(a));
        /// <summary>페이지(메인 월드)에서 식을 계산한 값. gesture: 사용자가 누른 것으로 침 (PIP · 색 뽑기처럼 누름이 필요한 기능)</summary>
        public async Task<object> Eval(string js, bool gesture = false, bool wait = true, int ctx = 0)
        {
            var a = MiniJson.O("expression", js, "returnByValue", true, "awaitPromise", wait, "userGesture", gesture); if (ctx != 0) a["contextId"] = (double)ctx;
            var r = await Cdp("Runtime.evaluate", a); return r == null || r.ContainsKey("exceptionDetails") ? null : r.O("result").TryGetValue("value", out var v) ? v : null;
        }
        /// <summary>페이지의 전체 화면 끝내기 (탭을 떠나거나 Esc)</summary>
        public void ExitFull() { Full = false; _ = Eval("document.fullscreenElement&&document.exitFullscreen()", false, false); }
        public void Focus() { try { if (C != null && !Floating && Pane != null && Pane.Visible) C.MoveFocus(CoreWebView2MoveFocusReason.Programmatic); } catch { } }
    }
}
