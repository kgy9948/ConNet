// 탭의 방패 · 페이지 안 도우미: 요청 막기/바꾸기, 숨기기, 스크립틀릿, 지문 흐리기, 사용자 스크립트, 요청 기록
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    /// <summary>요청 기록 한 줄 (개발 › 요청)</summary>
    public sealed class LogRow { public double T; public string Url, Method, Type, Rule = "", Act = ""; public int Status; }

    public sealed partial class Tab
    {
        public int Blocked; public readonly Dictionary<string, int> Hits = new Dictionary<string, int>();   // 막은 호스트 → 횟수
        readonly Req _q = new Req(), _q2 = new Req(); string _shSite = null, _shHost = "", _shAds = "off", _shCookies = "all"; bool _shOn, _gpc; int _shRev = -1; public static int Rev;   // 설정이 바뀌면 Rev++
        public List<LogRow> Log; public static long TotalBlocked, SessionBlocked; public static double ReqMicros; public static long ReqCount;
        int _content; string _ua = null;

        // ── 뒤로 · 앞으로: 떠난 페이지가 그대로 돌아오면(엔진이 메모리에 둔 것) 도우미를 두 번 넣지 않고, 막은 수를 되돌리고, 그 사이 이 사이트의 설정이 바뀌었으면 다시 읽음 ──
        sealed class Left { public string Url, Stamp; public int Blocked, Y; public Dictionary<string, int> Hits; }
        readonly List<Left> _left = new List<Left>(); string _stamp = "", _stampUrl = ""; bool _hist; int _toY;
        string Stamp(string url) { string h = Urls.Host(url), s = Psl.Site(h); var st = Profile.Sites; return string.Join("|", st.Shield(s), st.Ads(s), st.Cookies(s), st.Js(s), st.Cosmetic(s), st.Get(s, "fp") ?? Opts.Str("fp"), Opts.On("gpc"), HostCode(Profile, h)?.GetHashCode(), Yt.Is(h) ? Yt.Code(Profile, Private || Gone != null)?.GetHashCode() : 0, Profile.Scripts.Rev, ListStore.Mine?.GetHashCode()); }
        void Keep() { if (_stampUrl.Length == 0 || !Urls.IsWeb(Url)) return; _left.RemoveAll(x => x.Url == Url); _left.Add(new Left { Url = Url, Stamp = _stamp, Blocked = Blocked, Y = ScrollY, Hits = new Dictionary<string, int>(Hits) }); if (_left.Count > 12) _left.RemoveAt(0); _stampUrl = ""; }
        /// <summary>그대로 돌아온 페이지. 다시 읽어야 하면 false</summary>
        bool Again() { var l = _left.LastOrDefault(x => x.Url == Url); string now = Stamp(Url); if (l != null && l.Stamp != now) { Kit.Log("설정이 바뀌어 다시 읽음"); W.Reload(); return false; } _stamp = now; _stampUrl = Url; if (l != null) { Blocked = l.Blocked; foreach (var x in l.Hits) Hits[x.Key] = x.Value; Touch("count"); } if (Yt.Is(Urls.Host(Url))) _ = Yt.Tell(this, MiniJson.O("stat", true)); return true; }
        void Shields() { string h = Urls.Host(_navUrl.Length > 0 ? _navUrl : Url); if (_shRev == Rev && _shHost == h) return; _shRev = Rev; _shHost = h; _shSite = Psl.Site(h); _shOn = Profile.Sites.Shield(_shSite); _shAds = Profile.Sites.Ads(_shSite); _shCookies = Profile.Sites.Cookies(_shSite); _calmHere = _shOn && Profile.Sites.Calm(_shSite); _gpc = Opts.On("gpc") && _shOn && !Profile.Sites.Plain(_shSite); var e = ListStore.Current; if (e != null && _shOn && _q2.Set(_navUrl.Length > 0 ? _navUrl : Url, "", RType.Document)) { int f = e.PageFlags(_q2); if (ListStore.Mine != null) f |= ListStore.Mine.PageFlags(_q2); _page = f; } else _page = 0; }
        bool _calmHere; int _page;   // 이 페이지의 예외 (1 elemhide · 2 generichide · 4 specifichide · 8 전체 허용)

        static RType TypeOf(CoreWebView2WebResourceContext c)
        {
            switch (c) { case CoreWebView2WebResourceContext.Script: return RType.Script; case CoreWebView2WebResourceContext.Image: return RType.Image; case CoreWebView2WebResourceContext.Stylesheet: return RType.Style; case CoreWebView2WebResourceContext.Font: return RType.Font; case CoreWebView2WebResourceContext.Media: case CoreWebView2WebResourceContext.TextTrack: return RType.Media; case CoreWebView2WebResourceContext.XmlHttpRequest: case CoreWebView2WebResourceContext.Fetch: case CoreWebView2WebResourceContext.EventSource: return RType.Xhr; case CoreWebView2WebResourceContext.Websocket: return RType.WebSocket; case CoreWebView2WebResourceContext.Ping: case CoreWebView2WebResourceContext.CspViolationReport: return RType.Ping; case CoreWebView2WebResourceContext.Document: return RType.Frame; default: return RType.Other; }
        }
        void OnRequest(object o, CoreWebView2WebResourceRequestedEventArgs e)
        {
            if (Inside) { Pages.Serve(this, e); return; }
            long t0 = Stopwatch.GetTimestamp(); var rq = e.Request; string u = rq.Uri; if (u.StartsWith(Root, StringComparison.OrdinalIgnoreCase)) { e.Response = Deny(); return; } if (u.StartsWith("https://" + Yt.Host + "/")) { var pg = e.ResourceContext == CoreWebView2WebResourceContext.Document && Same(u, _navUrl) ? Yt.SmallPage(u) : null; e.Response = pg == null ? Deny() : Web.Env.CreateWebResourceResponse(new MemoryStream(pg), 200, "OK", "Content-Type: text/html; charset=utf-8\nCache-Control: no-store\nContent-Security-Policy: default-src 'none'; style-src 'unsafe-inline'; frame-src https://www.youtube-nocookie.com\nReferrer-Policy: strict-origin-when-cross-origin"); return; } if (u.StartsWith("data:") || u.StartsWith("blob:")) return;
            if (_dead.Length > 0 && e.ResourceContext == CoreWebView2WebResourceContext.Document && Same(u, _dead)) { Refuse(e); return; }   // 이동을 취소해도 엔진이 요청을 먼저 내보내므로 여기서도 끊음
            if (Turned(e)) return; if (_seenBad.Count > 0 && RiskHeld(u)) { Refuse(e); return; }
            Shields(); var ty = TypeOf(e.ResourceContext); bool main = ty == RType.Frame && Same(u, _navUrl); if (main) ty = RType.Document; var h = rq.Headers; string src = _shHost;
            // 요청을 낸 문서: Referer 의 호스트 (iframe 안의 요청이면 iframe 의 호스트), 없으면 탭의 호스트
            if (main) { if (rq.Method == "POST") _posts.Add(u); else _posts.Remove(u); }
            if (!main) try { if (h.Contains("Referer")) { string r = Urls.Host(h.GetHeader("Referer")); if (r.Length > 0) src = r; } } catch { }
            LogRow row = null; if (Log != null) { Log.Add(row = new LogRow { T = J.Now, Url = u, Method = rq.Method, Type = main ? "document" : e.ResourceContext.ToString().ToLowerInvariant() }); if (Log.Count > 3000) Log.RemoveRange(0, 500); }
            var dev = DevRules.Active; if (dev != null) { var a = dev.Apply(u, rq, main ? RType.Document : ty); if (a != null) { if (a.Block) { Refuse(e); if (row != null) { row.Act = "block"; row.Rule = a.Text; } return; } if (a.To != null) { rq.Uri = a.To; if (row != null) { row.Act = "redirect"; row.Rule = a.Text; } return; } if (row != null) { row.Act = "header"; row.Rule = a.Text; } } }
            if (!main && _shOn && _shAds != "off" && (_page & 8) == 0 && _q.Set(u, src, ty) && !Calm.Guard(u, _q.HostName, Psl.Site(_q.HostName) == _shSite, _calmHere) && !Yt.Vital(_q.HostName, u))
            {
                // 표준: 다른 사이트에서 오는 것만 막음 (사이트 자신의 기능이 깨지지 않게) · 엄격: 모두
                var hit = default(Hit); var eng = ListStore.Mine; bool mine = false; if (eng != null) { hit = eng.Check(_q); mine = hit.Rule >= 0; if (hit.Allow >= 0) goto pass; }
                if (!hit.Block && ListStore.Current != null && (_shAds == "strict" || _q.Third || Yt.Is(src)) && Yt.Nets(this, src)) { eng = ListStore.Current; hit = eng.Check(_q); mine = false; }
                if (hit.Block)
                {
                    string res = hit.Redirect; var alt = res != null ? Neutral.Response(res) : ty == RType.Frame ? Neutral.Response("noopframe") : null; if (alt != null) e.Response = alt; else Refuse(e); Count(_q.HostName, u, hit.Rule); if (row != null) { row.Act = res != null ? "neutral" : "block"; row.Rule = ListStore.RuleText(eng, hit.Rule); } Tick(t0); return;
                }
                pass:;
            }
            if (_gpc && ty != RType.Image && ty != RType.Font && ty != RType.Media) try { h.SetHeader("Sec-GPC", "1"); } catch { }
            if (_shOn && !main && Opts.Str("referrer") == "origin") try { if (h.Contains("Referer")) { string r = h.GetHeader("Referer"); if (Urls.Site(r) != Urls.Site(u)) h.SetHeader("Referer", Urls.Origin(r) + "/"); } } catch { }
            Tick(t0);
            // 문서는 페이지 시작 전 코드(스크립틀릿 · 지문 흐리기)가 다 들어간 뒤에 받음
            if (main && _ready != null && !_ready.IsCompleted) Hold(e.GetDeferral(), _ready, _shCookies == "none" ? 3000 : 400);   // 쿠키를 모두 막는 사이트는 지우기가 끝난 뒤에만 보냄
        }
        static async void Hold(CoreWebView2Deferral d, Task t, int ms) { try { await Task.WhenAny(t, Task.Delay(ms)); } catch { } finally { d.Complete(); } }
        static bool Same(string a, string b) { int h = b.IndexOf('#'); return h < 0 ? a == b : a.Length == h && string.CompareOrdinal(a, 0, b, 0, h) == 0 || a == b; }
        /// <summary>연결 자체가 실패한 것처럼: 막힌 포트로 돌려 엔진이 접속 없이 오류를 냄 (fetch 가 성공으로 끝나지 않게)</summary>
        static void Refuse(CoreWebView2WebResourceRequestedEventArgs e) { try { e.Request.Uri = "https://127.0.0.1:1/"; } catch { e.Response = Deny(); } }
        Task _ready; string _dead = "";
        static void Tick(long t0) { double us = (Stopwatch.GetTimestamp() - t0) * 1e6 / Stopwatch.Frequency; ReqCount++; ReqMicros += us; }
        static CoreWebView2WebResourceResponse Deny() => Web.Env.CreateWebResourceResponse(null, 403, "Blocked", "Cache-Control: no-store");
        void Count(string host, string url, int rule) { Blocked++; TotalBlocked++; SessionBlocked++; Hits.TryGetValue(host, out int n); Hits[host] = n + 1; if (Blocked < 100 || Blocked % 10 == 0) Touch("count"); }
        bool PopupAd(string u) { Shields(); return _shOn && _shAds != "off" && u.Length > 0 && _q2.Set(u, _shHost, RType.Popup) && ((ListStore.Mine?.Check(_q2).Block ?? false) || Yt.Nets(this, _shHost) && (ListStore.Current?.Check(_q2).Block ?? false)); }
        bool BlockedPage(string u, out string rule) { rule = ""; if (Profile.Sites.Ads(Urls.Site(u)) == "off" || !_q2.Set(u, "", RType.Document)) return false; foreach (var e in new[] { ListStore.Mine, ListStore.Current }) { if (e == null) continue; var h = e.Check(_q2); if (!h.Block || (e.PageFlags(_q2) & 8) != 0) continue; rule = ListStore.RuleText(e, h.Rule); return true; } return false; }
        string CleanUrl(string u, string site)
        {
            List<string> p = null; if (Profile.Sites.Ads(site) != "off" && ListStore.Current != null && _q2.Set(u, Urls.Host(u), RType.Document)) p = ListStore.Current.Params(_q2);
            return Urls.Clean(u, p == null ? null : (Func<string, bool>)(k => p.Any(x => x == k || (x.Length > 2 && x[0] == '/' && Rx(x, k)))));
        }
        static bool Rx(string x, string k) { int e = x.LastIndexOf('/'); if (e <= 0) return false; try { return System.Text.RegularExpressions.Regex.IsMatch(k, x.Substring(1, e - 1), System.Text.RegularExpressions.RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(20)); } catch { return false; } }
        void OnResponse(object o, CoreWebView2WebResourceResponseReceivedEventArgs e) { if (_shCookies == "none") try { if (e.Response.Headers.Contains("Set-Cookie")) _ = Forget(e.Request.Uri); } catch { } if (Log == null) return; try { string u = e.Request.Uri; for (int i = Log.Count - 1; i >= 0 && i > Log.Count - 400; i--) if (Log[i].Status == 0 && Log[i].Url == u) { Log[i].Status = e.Response.StatusCode; break; } } catch { } }
        void ApplyUa(string site) { string ua = Emu?.Ua ?? (Opts.Str("ua").Length > 0 ? Opts.Str("ua") : null); if (ua == _ua) return; if (_ua0 == null) _ua0 = W.Settings.UserAgent; _ua = ua; W.Settings.UserAgent = ua ?? _ua0; }
        static string _ua0; public Emulation Emu;

        // ═══ 페이지 안 도우미 (격리된 공간) ═══
        static string _contentJs; static readonly string Seed = Guid.NewGuid().ToString("N");
        async Task Setup()
        {
            if (Inside) return; var w = W;
            await Cdp("Page.enable");
            await Early(); await Prime(Urls.Host(Url)); foreach (var h in Hot(Profile)) _ = Prime(h);
            if (!_auto) { _auto = true; w.GetDevToolsProtocolEventReceiver("Target.attachedToTarget").DevToolsProtocolEventReceived += OnChild; w.GetDevToolsProtocolEventReceiver("Target.detachedFromTarget").DevToolsProtocolEventReceived += KidOut; } await CookieWall(true);
            if (Emu != null) await Emu.Apply(this); await NetLimit();
        }
        // 엔진은 이동이 시작된 뒤 등록한 코드를 다음 문서부터만 돌림. 그래서
        //  · 어느 사이트에나 쓰는 것(지문 흐리기 · 쿠키 · 사용자 스크립트)은 하나로 묶어 미리 등록하고 안에서 사이트를 가림 (Early)
        //  · 사이트마다 다른 스크립틀릿은 가기 전에 호스트별로 등록: 주소 입력 · 자주 가는 곳 · 마우스를 올린 링크 (Prime)
        //  · 그래도 처음 보는 곳(넘겨주기 등)이면 문서가 열리는 순간 바로 돌림 (Attach 의 _late)
        readonly List<string> _early = new List<string>(); int _earlyRev = -1, _earlyUs = -1, _primeRev = -1; readonly Dictionary<string, string> _primed = new Dictionary<string, string>(); string _late; bool _auto;
        static int _hotRev = -1; static Profile _hotP; static List<string> _hot = new List<string>();
        static List<string> Hot(Profile p) { if (_hotRev == Rev && _hotP == p) return _hot; _hotRev = Rev; _hotP = p; try { _hot = p.History.Top(40).Select(v => Urls.Host(v.Url)).Where(h => HostCode(p, h) != null).Take(8).ToList(); } catch { _hot = new List<string>(); } return _hot; }
        static string HostCode(Profile p, string host)
        {
            string site = Psl.Site(host); if (host.Length == 0 || !p.Sites.Shield(site) || p.Sites.Calm(site) || p.Sites.Ads(site) == "off" || !Opts.On("shield.scriptlets")) return null;
            var q = new Req(); if (q.Set("https://" + host + "/", "", RType.Document) && (((ListStore.Current?.PageFlags(q) ?? 0) | (ListStore.Mine?.PageFlags(q) ?? 0)) & 8) != 0) return null;
            var l = new[] { Yt.Runs(p, host) ? ListStore.Current : null, ListStore.Mine }.Where(e => e != null).SelectMany(e => e.ForHost(host).Scriptlets).Distinct().ToList(); var c = Scriptlets.Code(l); return c == null ? null : "if(location.hostname===" + MiniJson.Write(host) + (Yt.Is(host) && Opts.On("yt.guest") ? "&&!/(^|; )(__Secure-3PAPISID|SAPISID)=/.test(document.cookie)" : "") + (Yt.Is(host) ? Yt.FreeIf : "") + "){" + c + "}";
        }
        async Task Early()
        {
            if (Inside || C == null || (_earlyRev == Rev && _earlyUs == Profile.Scripts.Rev)) return; _earlyRev = Rev; _earlyUs = Profile.Scripts.Rev; var stale = _early.ToList(); _early.Clear();   // 새것을 먼저 넣고 나서 옛것을 뺌: 사이에 연 페이지도 빈손이 되지 않게
            var st = Profile.Sites; var sites = new Dictionary<string, object>(); foreach (var x in st.All) { var o = new Dictionary<string, object>(); foreach (var k in new[] { "shield", "cookies", "fp" }) if (x.Value.S(k).Length > 0) o[k] = x.Value.S(k); if (o.Count > 0) sites[x.Key] = o; }
            var cfg = MiniJson.O("seed", Seed, "shield", Opts.On("shield.on") ? "on" : "off", "gpc", Opts.On("gpc"), "fp", Opts.Str("fp"), "cookies", Opts.Str("cookies"), "sites", sites);
            string js; int rev = _earlyRev, us = _earlyUs; if (Opts.Str("fp") != "off" || Opts.On("gpc") || Opts.Str("cookies") == "none" || sites.Count > 0) { cfg["calm"] = string.Join(" ", new[] { "youtube.com", "google.com", "google.co.kr" }.Concat(Calm.All).Concat(Calmed).Concat(st.All.Where(x => x.Value.S("calm") == "on").Select(x => x.Key))); js = Res.Text("js/early.js").Replace("/*CFG*/{}", MiniJson.Write(cfg)).Replace("/*FP*/", Res.Text("js/fp.js")); } else js = null;   // 할 일이 없으면 페이지에 아무것도 넣지 않음
            foreach (var c in new[] { Yt.Code(Profile, Private || Gone != null), js }.Where(x => x != null).Concat(Profile.Scripts.EarlyCode()).ToList()) try { var id = await W.AddScriptToExecuteOnDocumentCreatedAsync(c); if (rev != _earlyRev || us != _earlyUs) { W.RemoveScriptToExecuteOnDocumentCreated(id); return; } _early.Add(id); } catch { return; } foreach (var id in stale) try { W?.RemoveScriptToExecuteOnDocumentCreated(id); } catch { }
        }
        public async Task Prime(string host)
        {
            if (Inside || C == null || string.IsNullOrEmpty(host)) return; if (_primeRev != Rev || _primed.Count > 60) { _primeRev = Rev; foreach (var id in _primed.Values) if (id != null) try { W.RemoveScriptToExecuteOnDocumentCreated(id); } catch { } _primed.Clear(); }
            if (_primed.ContainsKey(host)) return; _primed[host] = null; var c = HostCode(Profile, host); if (c == null) return; int rev = _primeRev; try { var id = await W.AddScriptToExecuteOnDocumentCreatedAsync(c); if (rev == _primeRev) _primed[host] = id; else W?.RemoveScriptToExecuteOnDocumentCreated(id); } catch (Exception ex) { Kit.Log("스크립틀릿 준비: " + ex.Message); }
        }
        async Task BeforeLoad(string u)
        {
            if (Inside || C == null) return; _shRev = -1; Shields(); string host = Urls.Host(u); _late = null; _ = Early(); if (_primeRev != Rev || !_primed.ContainsKey(host)) { _late = HostCode(Profile, host); _ = Prime(host); }
            await Yt.Look(this, host); await CookieWall(false); if (_shCookies == "none") await Forget(u);
            string dk = Profile.Sites.Get(_shSite, "dark"); bool on = dk == "on" || (dk == null && Opts.On("page.forcedark") && Skin.Cur.Dark); if (on != _dark) { _dark = on; _ = Cdp("Emulation.setAutoDarkModeOverride", on ? "{\"enabled\":true}" : "{}"); }
        }
        bool _dark;

        // ── 다른 사이트 쿠키 ── 요청 머리글의 Cookie 는 엔진이 나중에 붙여 지울 수 없으므로, 엔진의 쿠키 규칙을 탭마다 켬. 다른 사이트 틀(iframe)은 따로 붙여서 켬
        bool _wall; const string WallArgs = "{\"enableThirdPartyCookieRestriction\":true,\"disableThirdPartyCookieMetadata\":true,\"disableThirdPartyCookieHeuristics\":true}", NetArgs = "{\"maxTotalBufferSize\":0,\"maxResourceBufferSize\":0,\"maxPostDataSize\":0}", AutoArgs = "{\"autoAttach\":true,\"waitForDebuggerOnStart\":true,\"flatten\":true,\"filter\":[{\"type\":\"iframe\",\"exclude\":false}]}";
        async Task CookieWall(bool first)
        {
            Shields(); bool on = _shCookies != "all"; if (on == _wall) return; _wall = on;
            if (on) { await Cdp("Network.enable", NetArgs); await Task.WhenAll(Cdp("Network.setCookieControls", WallArgs), Cdp("Target.setAutoAttach", AutoArgs)); }
            else { _kids.Clear(); _kidsOn = false; await Task.WhenAll(Cdp("Network.setCookieControls", "{\"enableThirdPartyCookieRestriction\":false,\"disableThirdPartyCookieMetadata\":false,\"disableThirdPartyCookieHeuristics\":false}"), Cdp("Target.setAutoAttach", "{\"autoAttach\":false,\"waitForDebuggerOnStart\":false,\"flatten\":true}")); if (!_net) await Cdp("Network.disable"); }
        }
        async void OnChild(object o, CoreWebView2DevToolsProtocolEventReceivedEventArgs e)
        {
            var w = W; if (w == null) return; string sid = null; try { var m = MiniJson.Obj(MiniJson.Parse(e.ParameterObjectAsJson)); sid = m.S("sessionId"); KidIn(e, m); } catch { } if (string.IsNullOrEmpty(sid)) return;
            async Task S(string m, string a = "{}") { try { await w.CallDevToolsProtocolMethodForSessionAsync(sid, m, a); } catch { } }
            var t = new List<Task>(); if (_wall) { t.Add(S("Network.enable", NetArgs)); t.Add(S("Network.setCookieControls", WallArgs)); } t.Add(S("Target.setAutoAttach", AttachArgs)); t.Add(S("Runtime.runIfWaitingForDebugger")); await Task.WhenAll(t);
        }
        /// <summary>'모두 막기' 인 사이트: 가기 전과 받는 즉시 쿠키를 지움</summary>
        async Task Forget(string u) { try { var m = W.CookieManager; foreach (var c in await m.GetCookiesAsync(u)) m.DeleteCookie(c); } catch { } }

        IEnumerable<HostCos> Cos(string host) { if (ListStore.Current != null && Yt.Hides(Profile, host)) yield return ListStore.Current.ForHost(host); if (ListStore.Mine != null) yield return ListStore.Mine.ForHost(host); }
        readonly Dictionary<int, HashSet<string>> _exc = new Dictionary<int, HashSet<string>>();

        int _gen; string _frame;
        /// <summary>문서가 바뀌면: 격리된 공간을 얻어 도우미를 넣고, 약속(promise)을 기다리는 방식으로 말을 주고받음.
        /// Runtime.enable 을 쓰지 않으므로 페이지가 '개발 도구가 붙었다' 고 알아챌 길이 없고, 통로가 페이지에 보이지도 않음</summary>
        async void Attach()
        {
            if (Inside || C == null) return; int gen = ++_gen; _content = 0; Float?.Nav(); var late = _late; _late = null; bool hist = _hist; _hist = false; if (late != null && !hist) _ = Eval(late, false, false); var tree = await Cdp("Page.getFrameTree"); if (gen != _gen || tree == null) return; _frame = tree.O("frameTree").O("frame").S("id"); _exc.Clear(); _ctxOrigin.Clear(); _content = 0; var (ctx, fresh) = await World(_frame, "hn", _contentJs ?? (_contentJs = Res.Text("js/content.js")), "__hn"); if (ctx == 0 || gen != _gen) return; _content = ctx; bool back = hist && !fresh; if (back) { Touched = true; if (!Again()) return; } else { if (late != null && hist) _ = Eval(late, false, false); _stamp = Stamp(Url); _stampUrl = Url; }
            Hello(Url, true, ctx, back); _fxOn = false; if (back || Profile.HasFixes) _ = FixSend(back); _pinOn = false; if (back || Profile.HasPins) { _pinOn = back; _ = PinSend(back); } SndLoad(back); if (FixNext) { FixNext = false; _ = FixSoon(ctx); } if (hist && !back) { int y = _left.LastOrDefault(x => x.Url == Url)?.Y ?? 0; if (y > 0) _ = Eval("__hn.to(" + y + ")", false, false, ctx); } _ = Pump(ctx, "__hn", gen); if (Profile.Scripts.All.Any(x => x.On && x.Kind == "js" && !x.Page && x.Hits(Url))) { var (g, gf) = await World(_frame, "hnus", Res.Text("js/gm.js"), "__gmQ"); if (g != 0 && gen == _gen) { _ = Pump(g, "__gmQ", gen); if (gf) foreach (var c in Profile.Scripts.GmCode(Url)) { if (gen != _gen) return; await Eval(c, false, false, g); } } }
        }
        async Task<(int, bool)> World(string frame, string name, string js, string probe) { var r = await Cdp("Page.createIsolatedWorld", MiniJson.O("frameId", frame, "worldName", name)); int ctx = r == null ? 0 : (int)r.N("executionContextId"); if (ctx == 0) return (0, false); bool f = await Eval("typeof " + probe, false, false, ctx) as string == "undefined"; if (f) await Eval(js + "\n;0", false, false, ctx); return (ctx, f); }
        /// <summary>안쪽 틀(iframe)에도 숨기기를: 같은 프로세스에 있는 틀만 (다른 사이트 틀은 네트워크에서 막음)</summary>
        bool _fsoon; async void FramesSoon() { if (_fsoon) return; _fsoon = true; await Task.Delay(250); _fsoon = false; if (C != null && !_closed) Frames(); }
        async void Frames() { if (Inside || C == null || !_shOn && !LoginsOn) return; int gen = _gen; var tree = await Cdp("Page.getFrameTree"); if (tree == null || gen != _gen) return; var l = new List<(string id, string url)>(); void Go(Dictionary<string, object> t) { foreach (var c in t.Objs("childFrames")) { l.Add((c.O("frame").S("id"), c.O("frame").S("url"))); Go(c); } } Go(tree.O("frameTree")); foreach (var f in l.Take(20)) { if (!Urls.IsWeb(f.url) || gen != _gen) continue; var (ctx, ff) = await World(f.id, "hn", _contentJs, "__hn"); if (ctx == 0 || _exc.ContainsKey(ctx)) continue; Hello(f.url, false, ctx, !ff); _ = Pump(ctx, "__hn", gen); } }
        async Task Pump(int ctx, string q, int gen)
        {
            while (gen == _gen && C != null)
            {
                string s; try { var w = W; if (w == null) return; var r = MiniJson.Obj(MiniJson.Parse(await w.CallDevToolsProtocolMethodAsync("Runtime.evaluate", MiniJson.Write(MiniJson.O("expression", q + ".next()", "contextId", (double)ctx, "awaitPromise", true, "returnByValue", true))))); if (r == null || r.ContainsKey("exceptionDetails")) return; s = r.O("result").S("value"); } catch { return; }
                if (gen != _gen || s.Length > 3000000) return; object o; try { o = MiniJson.Parse(s); } catch { return; } if (!(o is List<object> l)) return; foreach (var m in l.OfType<Dictionary<string, object>>().Take(2000)) try { if (q == "__hn") OnMsg(m, ctx); else Gm.Handle(this, m, ctx); } catch (Exception ex) { Kit.Log("페이지 말: " + ex.Message); }
            }
        }
        void OnMsg(Dictionary<string, object> m, int ctx)
        {
            switch (m.S("t"))
            {
                case "cos":
                {
                    Shields(); if (!_shOn || _shAds == "off" || !Profile.Sites.Cosmetic(_shSite) || (_page & 11) != 0) return;
                    var e = ListStore.Current; if (e == null) return; if (_ctxOrigin.TryGetValue(ctx, out var og) && !Yt.Hides(Profile, Urls.Host(og))) e = null; _exc.TryGetValue(ctx, out var ex); var l = new List<string>(); var keys = m.Strs("k"); e?.Generic(keys, ex, l); if (ListStore.Mine != null) { ListStore.Mine.Generic(keys, ex, l); }
                    if (m.B("first")) { e?.GenericComplex(ex, l); ListStore.Mine?.GenericComplex(ex, l); } if (l.Count > 0) _ = Eval("__hn.hide(" + MiniJson.Write(J.List(l)) + ")", false, false, ctx); break;
                }
                case "sc": ScrollY = (int)Math.Max(0, Math.Min(1e7, m.N("y"))); break; case "yt": Yt.Take(this, m.S("d")); break; case "ln": if (Urls.IsWeb(m.S("u"))) _ = Prime(Urls.Host(m.S("u"))); break; case "dirty": Dirty = Touched = true; break; case "act": Touched = true; break; case "ed": Editing = m.B("v"); break; case "clean": Dirty = false; break;
                case "ime": ImeTrouble(); break; case "fx": FixMsg(m); break; case "pn": PinMsg(m); break; case "pip": Win?.FloatTab(this); break; case "pipf": PipAsk(); break; case "row": RowAt = DateTime.UtcNow; break; case "dr": DragMsg(); break; case "cmp": Compare.Of(this)?.Follow(this, m); break;
                case "lf": case "lx": case "lu": case "lt": case "lg": LoginMsg(m, ctx); break;
                case "gs": Win?.GestureHint(this, Safe(m.S("d")), false); break; case "ge": Win?.GestureHint(this, Safe(m.S("d")), true); break;
                case "do": Win?.PageGesture(this, m.S("a")); break; case "read": Win?.ReaderState(this, m); break;
            }
        }
        static string Safe(string s) => new string(s.Where(c => "LRUD".IndexOf(c) >= 0).Take(8).ToArray());
        async void Hello(string url, bool top, int ctx, bool back = false)
        {
            _ctxOrigin[ctx] = Urls.Origin(url); Shields(); string host = Urls.Host(url), css = null; var proc = new List<string>(); bool cos = _shOn && _shAds != "off" && Profile.Sites.Cosmetic(_shSite) && (_page & 9) == 0 && host.Length > 0;
            if (cos)
            {
                var ex = new HashSet<string>(); var sb = new StringBuilder(); foreach (var h in Cos(host)) { ex.UnionWith(h.Except); if ((_page & 4) != 0) continue; foreach (var s in h.Hide) sb.Append(s).Append("{display:none!important}\n"); foreach (var s in h.Style) { int t = s.IndexOf('\t'); sb.Append(s, 0, t).Append('{').Append(Important(s.Substring(t + 1))).Append("}\n"); } proc.AddRange(h.Proc); }
                _exc[ctx] = ex; css = sb.ToString();
            }
            var us = top ? Profile.Scripts.Css(url) : null; if (us != null) css = (css ?? "") + us;
            bool hands = Profile.Sites.Get(Site, "gesture") != "off"; var cfg = MiniJson.O("gesture", Opts.On("gesture.on") && hands, "rocker", Opts.On("gesture.rocker") && hands, "wheel", Opts.On("tab.wheel") && hands, "color", Skin.Hex(Skin.Cur.Accent), "en", I18n.En, "pip", Opts.On("pip.button"), "yt", top && Yt.On && Yt.Is(host) ? Yt.Ev : "", "lg", LoginsOn, "ime", Pane != null && Pane.Composed && Opts.On("ime.watch"), "cos", cos && (_page & 2) == 0, "proc", J.List(proc));
            await Eval((back || string.IsNullOrEmpty(css) ? "" : "__hn.css(" + MiniJson.Write(css) + ");") + (back ? "__hn.back(" : "__hn.cfg(") + MiniJson.Write(cfg) + ")", false, false, ctx);
        }
        static string Important(string css) => string.Join(";", css.Split(';').Where(x => x.Trim().Length > 0).Select(x => x.IndexOf("!important", StringComparison.OrdinalIgnoreCase) >= 0 ? x : x + "!important"));
        /// <summary>격리된 공간에서 계산 (페이지가 볼 수 없음)</summary>
        public Task<object> Mine(string js, bool gesture = false) => _content == 0 ? Task.FromResult<object>(null) : Eval(js, gesture, true, _content);
        public async Task NetLimit()
        {
            double dn = Opts.Num("net.down"), up = Opts.Num("net.up"); if (Emu != null && Emu.Down >= 0) { dn = Emu.Down; up = Emu.Up; } bool on = dn > 0 || up > 0 || (Emu != null && (Emu.Offline || Emu.Delay > 0)); if (!on && !_net) return; _net = on;
            if (on) await Cdp("Network.enable", "{\"maxTotalBufferSize\":0,\"maxResourceBufferSize\":0,\"maxPostDataSize\":0}"); await Cdp("Network.emulateNetworkConditions", MiniJson.O("offline", Emu?.Offline ?? false, "latency", (double)(Emu?.Delay ?? 0), "downloadThroughput", dn > 0 ? dn * 1024 : -1.0, "uploadThroughput", up > 0 ? up * 1024 : -1.0)); if (!on && !_wall) await Cdp("Network.disable");
        }
        bool _net;
    }

    /// <summary>막는 대신 돌려주는 해 없는 답 (사이트가 '광고 막음' 으로 멈추지 않게). 내용은 직접 작성</summary>
    public static class Neutral
    {
        static readonly byte[] Gif = Convert.FromBase64String("R0lGODlhAQABAIAAAAAAAP///yH5BAEAAAAALAAAAAABAAEAAAIBRAA7"), Png2 = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAYAAABytg0kAAAAC0lEQVQI12NgQAcAABIAAe+JVKQAAAAASUVORK5CYII=");
        const string Ga = "(function(){var n=function(){},t={get:n,set:n,send:n};var ga=window.ga=window[window.GoogleAnalyticsObject||'ga']=function(){for(var i=0;i<arguments.length;i++){var a=arguments[i];if(typeof a==='function'){try{a(t)}catch(e){}}else if(a&&typeof a==='object'&&typeof a.hitCallback==='function')setTimeout(a.hitCallback,1)}};ga.create=function(){return t};ga.getByName=function(){return t};ga.getAll=function(){return[t]};ga.remove=n;ga.loaded=true;var d=window.dataLayer;if(d&&typeof d.push==='function')d.push=function(o){if(o&&typeof o.eventCallback==='function')setTimeout(o.eventCallback,1)}})();";
        const string Gpt = "(function(){var n=function(){},s=function(){return this},nl=function(){return null},ar=function(){return[]};var P={addEventListener:s,removeEventListener:n,clear:n,clearCategoryExclusions:s,clearTargeting:s,collapseEmptyDivs:n,definePassback:function(){return S()},disableInitialLoad:n,display:n,enableAsyncRendering:n,enableLazyLoad:n,enableServices:n,enableSingleRequest:n,enableSyncRendering:n,enableVideoAds:n,get:nl,getAttributeKeys:ar,getTargeting:ar,getTargetingKeys:ar,getSlots:ar,isInitialLoadDisabled:function(){return true},refresh:n,set:s,setCategoryExclusion:s,setCentering:n,setCookieOptions:s,setForceSafeFrame:s,setLocation:s,setPrivacySettings:s,setPublisherProvidedId:s,setRequestNonPersonalizedAds:s,setSafeFrameConfig:s,setTagForChildDirectedTreatment:s,setTargeting:s,setVideoContent:s,updateCorrelator:n},pa=new Proxy(P,{get:function(t,k){return k in t?t[k]:n}}),S=function(){return new Proxy({getSlotElementId:function(){return''},getAdUnitPath:function(){return''},getTargeting:ar,getTargetingKeys:ar,getResponseInformation:nl},{get:function(t,k){return k in t?t[k]:s}})};var g=window.googletag=window.googletag||{},q=g.cmd||[];g.apiReady=g.pubadsReady=true;g.pubads=function(){return pa};g.companionAds=g.content=function(){return pa};g.defineSlot=g.defineOutOfPageSlot=function(){return S()};g.destroySlots=n;g.display=n;g.enableServices=n;g.disablePublisherConsole=n;g.getVersion=function(){return''};g.openConsole=n;g.setAdIframeTitle=n;g.sizeMapping=function(){var o={addSize:function(){return o},build:nl};return o};g.enums={};g.cmd={push:function(){for(var i=0;i<arguments.length;i++)try{arguments[i]()}catch(e){}return 1}};for(var i=0;i<q.length;i++)g.cmd.push(q[i])})();";
        const string Ads = "(function(){var a=window.adsbygoogle;window.adsbygoogle={loaded:true,push:function(){}};var f=function(){document.querySelectorAll('.adsbygoogle').forEach(function(e,i){e.setAttribute('data-adsbygoogle-status','done')})};document.readyState==='loading'?document.addEventListener('DOMContentLoaded',f):f()})();";
        const string Ima = "(function(){if(window.google&&google.ima)return;var n=function(){},E=function(){};var L=function(){this.l={}};L.prototype={addEventListener:function(t,f,o,s){([].concat(t)).forEach(function(k){(this.l[k]=this.l[k]||[]).push([f,s])},this)},removeEventListener:n,fire:function(t,e){(this.l[t]||[]).forEach(function(x){try{x[0].call(x[1],e)}catch(z){}})}};var T={ALL_ADS_COMPLETED:'allAdsCompleted',CLICK:'click',COMPLETE:'complete',CONTENT_PAUSE_REQUESTED:'contentPauseRequested',CONTENT_RESUME_REQUESTED:'contentResumeRequested',LOADED:'loaded',STARTED:'started',SKIPPED:'skip',IMPRESSION:'impression',FIRST_QUARTILE:'firstQuartile',MIDPOINT:'midpoint',THIRD_QUARTILE:'thirdQuartile',PAUSED:'pause',RESUMED:'resume',USER_CLOSE:'userClose',LOG:'log',AD_BREAK_READY:'adBreakReady',AD_PROGRESS:'adProgress',AD_BUFFERING:'adBuffering'};var AL=function(){L.call(this)};AL.prototype=Object.create(L.prototype);AL.prototype.contentComplete=n;AL.prototype.destroy=n;AL.prototype.getSettings=function(){return S};AL.prototype.requestAds=function(){var t=this;setTimeout(function(){t.fire('adError',{getError:function(){return{getErrorCode:function(){return 1009},getVastErrorCode:function(){return 303},getMessage:function(){return'none'},getType:function(){return'adLoadError'},getInnerError:function(){return null},toString:function(){return'none'}}},getUserRequestContext:function(){return{}}})},1)};var S=new Proxy({},{get:function(){return n},set:function(){return true}});var D=function(){};D.prototype={initialize:n,destroy:n};var gen=function(){return function(){return new Proxy({},{get:function(t,k){return k in t?t[k]:n},set:function(t,k,v){t[k]=v;return true}})}};window.google=window.google||{};google.ima={AdDisplayContainer:D,AdsLoader:AL,AdsRequest:gen(),AdsRenderingSettings:gen(),AdError:{Type:{AD_LOAD:'adLoadError',AD_PLAY:'adPlayError'},ErrorCode:{}},AdErrorEvent:{Type:{AD_ERROR:'adError'}},AdEvent:{Type:T},AdsManagerLoadedEvent:{Type:{ADS_MANAGER_LOADED:'adsManagerLoaded'}},ImaSdkSettings:{VpaidMode:{DISABLED:0,ENABLED:1,INSECURE:2},CompanionBackfillMode:{ALWAYS:'always'}},ViewMode:{FULLSCREEN:'fullscreen',NORMAL:'normal'},UiElements:{AD_ATTRIBUTION:'adAttribution',COUNTDOWN:'countdown'},OmidAccessMode:{},OmidVerificationVendor:{},settings:S,VERSION:'3.600.0',CompanionAdSelectionSettings:gen()}})();";
        public static string Js(string n)
        {
            switch (n)
            {
                case "noopjs": case "noop.js": case "blank-js": return "(function(){})();"; case "google-analytics_analytics.js": case "google-analytics.com/analytics.js": case "google-analytics_ga.js": return Ga; case "googletagmanager_gtm.js": case "googletagmanager.com/gtm.js": return Ga; case "googletagservices_gpt.js": case "googletagservices.com/gpt.js": return Gpt; case "googlesyndication_adsbygoogle.js": case "googlesyndication.com/adsbygoogle.js": return Ads; case "google-ima.js": return Ima;
                case "fuckadblock.js-3.2.0": case "nofab.js": return Scriptlets.Code(new List<string> { "nofab" }); case "nobab.js": case "bab-defuser.js": return Scriptlets.Code(new List<string> { "nobab" }); case "popads.net.js": case "popads-dummy.js": return Scriptlets.Code(new List<string> { "popads" });
                case "amazon_apstag.js": return "(function(){var n=function(){};window.apstag={fetchBids:function(a,b){if(typeof b==='function')b([])},init:n,setDisplayBids:n,targetingKeys:function(){return[]},_Q:[]}})();"; case "scorecardresearch_beacon.js": case "scorecardresearch.com/beacon.js": return "window.COMSCORE={purge:function(){window._comscore=[]},beacon:function(){}};"; case "outbrain-widget.js": return "(function(){var n=function(){};window.OBR=window.OBR||{};['callClick','callLoadMore','callRecs','callUserZapping','callWhatIs','cancelRecommendation','cancelRecs','closeCard','closeModal','closeTbx','errorInjectionHandler','getCountOfRecs','getStat','imageError','manualVideoClicked','onOdbReturn','onVideoClick','pagerLoad','recClicked','refreshWidget','renderSpaWidgets','refreshSpecificWidget','reloadWidget','researchWidget','returnedError','returnedHtmlData','returnedIrdData','returnedJsonData','scrollLoad','showDescription','showRecInIframe','userZappingMessage','zappingFormAction'].forEach(function(k){window.OBR.extern=window.OBR.extern||{};window.OBR.extern[k]=n})})();";
                case "fingerprint2.js": case "fingerprint3.js": return "(function(){var F=function(){};F.get=function(o,c){(c||o)([])};F.getPromise=F.load=function(){return Promise.resolve({get:function(){return Promise.resolve({visitorId:'0',components:{}})}})};F.prototype={get:F.get};window.Fingerprint2=window.FingerprintJS=F})();"; case "prebid-ads.js": return "window.canRunAds=true;window.isAdBlockActive=false;"; case "sensors-analytics.js": return "(function(){var n=function(){};window.sensorsDataAnalytic201505=new Proxy({},{get:function(){return n}})})();"; case "optimizely.js": return "window.optimizely={push:function(){},get:function(){return{}}};"; case "click2load.html": return null;
                default: return n.EndsWith(".js") ? "(function(){})();" : null;
            }
        }
        static byte[] Wav() { int n = 800; var m = new MemoryStream(); var w = new BinaryWriter(m); w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n); w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(8000); w.Write(8000); w.Write((short)1); w.Write((short)8); w.Write(Encoding.ASCII.GetBytes("data")); w.Write(n); for (int i = 0; i < n; i++) w.Write((byte)128); return m.ToArray(); }
        public static CoreWebView2WebResourceResponse Response(string n)
        {
            string js = Js(n); byte[] b; string t; if (js != null) { b = Encoding.UTF8.GetBytes(js); t = "application/javascript"; }
            else if (n.StartsWith("1x1")) { b = Gif; t = "image/gif"; } else if (n.StartsWith("2x2") || n.StartsWith("3x2") || n.StartsWith("32x32")) { b = Png2; t = "image/png"; } else if (n.StartsWith("noopcss") || n == "noop.css") { b = new byte[0]; t = "text/css"; } else if (n.StartsWith("noopframe") || n == "noop.html" || n.EndsWith(".html")) { b = Encoding.ASCII.GetBytes("<!DOCTYPE html><html><head></head><body></body></html>"); t = "text/html"; }
            else if (n.StartsWith("noopmp3") || n.StartsWith("noop-0")) { b = Wav(); t = "audio/wav"; } else if (n.StartsWith("noopjson")) { b = Encoding.ASCII.GetBytes("{}"); t = "application/json"; } else if (n.Contains("vmap")) { b = Encoding.ASCII.GetBytes("<vmap:VMAP xmlns:vmap=\"http://www.iab.net/videosuite/vmap\" version=\"1.0\"></vmap:VMAP>"); t = "text/xml"; } else if (n.Contains("vast")) { b = Encoding.ASCII.GetBytes("<VAST version=\"4.0\"></VAST>"); t = "text/xml"; } else if (n.Contains("mp4")) return null; else { b = new byte[0]; t = "text/plain"; }
            return Web.Env.CreateWebResourceResponse(new MemoryStream(b), 200, "OK", "Content-Type: " + t + "; charset=utf-8\nAccess-Control-Allow-Origin: *\nCache-Control: no-cache");
        }
    }
}
