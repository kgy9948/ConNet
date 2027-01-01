// 이동을 끊지 않고 주소만 바꿈: http → https, 추적용 꼬리 떼기. 끊고 새로 가면 기록이 한 칸 더 생겨 뒤로 가기가 그 자리로 되돌아오고, 어디서 왔는지(Referer)도 사라짐.
// 그래서 사이트가 넘겨준 것처럼(307) 답해 같은 이동 안에서 옮김. 사이트가 도로 되돌리면 사이트의 뜻을 따름. 스스로 넘어간 페이지는 뒤로 갈 때 건너뜀
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        readonly List<string> _chain = new List<string>(); ulong _chainId, _landed; string _turnFrom = "", _turnTo = ""; bool _byPage, _byUser;
        /// <summary>요즘 페이지가 스스로 한 이동을 바꾼 때. 페이지와 우리가 서로 되돌리며 도는 것을 알아챔</summary>
        readonly List<(string host, DateTime at)> _turns = new List<(string, DateTime)>();
        static readonly HashSet<string> KeepTail = new HashSet<string>();   // 꼬리를 떼면 되풀이해서 도로 붙이는 호스트 (켜 둔 동안만)

        /// <summary>이 이동이 갈 주소. 그대로면 u, 사이트가 http 만 고집하는데 암호화만 쓰기로 했으면 null</summary>
        string Turn(string u, CoreWebView2NavigationStartingEventArgs e, string site, string host, bool ours)
        {
            if (!e.IsRedirected || e.NavigationId != _chainId) { _chain.Clear(); _chainId = e.NavigationId; _byPage = !ours && Urls.IsWeb(Src); _byUser = e.IsUserInitiated; if (!ours || _want.Length == 0) { _upFrom = ""; _upTimer?.Stop(); } }
            bool self = _byPage && !_byUser; string at = self ? NoHash0(Src) : ""; bool Been(string x) { x = NoHash0(x); return _chain.Any(c => Alike(c, x)) || self && Alike(at, x); }   // 이미 거쳤거나, 바로 그 페이지가 스스로 떠나려는 것
            _turns.RemoveAll(t => (DateTime.UtcNow - t.at).TotalSeconds > 10); bool around = self && _turns.Count(t => t.host == host) >= 4; _chain.Add(NoHash0(u)); string v = u, mode = Profile.Sites.Https(site);
            if (mode != "off" && u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !Urls.IsLocal(host) && !(HttpOk.Contains(host) && PlainOk(u, mode)))
            {
                string s = Upgrade(u); if (mode == "try" && RiskHeld(s)) HttpOk.Add(host);   /* 인증서가 나쁜 것을 이미 아는 곳은 바꿔 보지 않음 */ if (!HttpOk.Contains(host) && !around && !Been(s)) { v = s; _upFrom = u; }
                else { if (HttpOk.Add(host)) Kit.Log("사이트가 http 로 되돌려 보내 그대로 엶"); _upFrom = ""; _upTimer?.Stop(); if (!PlainOk(u, mode)) return null; }
            }
            if (Profile.Sites.Shield(site) && Opts.On("clean.url") && !KeepTail.Contains(host)) { string c = CleanUrl(v, site); if (c != v) { if (!around && !Been(c)) v = c; else KeepTail.Add(host); } }
            if (v != u) { if (self) _turns.Add((host, DateTime.UtcNow)); _turnFrom = NoHash0(u); _turnTo = v; }
            return v;
        }
        string Src { get { try { return C == null ? "" : W.Source; } catch { return ""; } } }
        bool PlainOk(string u, string mode) => mode == "try" || Judge(Risks.KeyOf(u), "", "http", out _) == "ok";
        /// <summary>바꾸기로 한 주소의 요청이면 새 주소로 넘김</summary>
        bool Turned(CoreWebView2WebResourceRequestedEventArgs e)
        {
            if (_turnTo.Length == 0 || e.ResourceContext != CoreWebView2WebResourceContext.Document || !Same(e.Request.Uri, _turnFrom)) return false; string to = _turnTo; _turnFrom = _turnTo = "";
            e.Response = Web.Env.CreateWebResourceResponse(null, 307, "Temporary Redirect", "Location: " + to + "\nCache-Control: no-store"); return true;
        }
        /// <summary>떠나려다 멈춘 이동을 다른 주소로 다시: 페이지가 시작한 것이면 그 페이지가 다시 가게 해서 기록 · 온 곳이 그대로</summary>
        async void Redo(string u)
        {
            string here = Src; bool err = here.Length > 0 && Alike(NoHash0(here), NoHash0(_navUrl)); if (err && _want.Length == 0) _leftBy = Pages.Outer(here);   // 열리지 못한 자리가 기록에 남았으면 뒤로 갈 때 건너뜀
            if (!err && _byPage && _want.Length == 0 && Urls.IsWeb(here)) { int no = _goNo; string q = MiniJson.Write(u); var r = await Eval("(setTimeout(()=>location." + (_byUser ? "assign(" : "replace(") + q + "),0),1)", _byUser); if (no != _goNo || C == null || r != null) return; }
            _redo = u; Drive(u);
        }
        string _redo = "";

        // ── https 를 먼저 해 볼 때: 4초 안에 열리지 않으면 443 이 닫힌 것인지 느릴 뿐인지 가림 ──
        internal static Func<string, bool> TestPort; static async Task<bool> Answers(string host)
        {
            if (TestPort != null) return TestPort(host); if (Roads.On || Opts.Str("proxy").Trim().Length > 0) return false;
            try { using (var t = new System.Net.Sockets.TcpClient(System.Net.Sockets.AddressFamily.InterNetworkV6) { Client = { DualMode = true } }) { var c = t.ConnectAsync(host, 443); if (await Task.WhenAny(c, Task.Delay(1500)) != c) { _ = c.ContinueWith(x => x.Exception); return false; } await c; return true; } } catch { return false; }
        }

        // ── 뒤로: 사용자가 손대기 전에 스스로 넘어간 페이지는 건너뜀 ──
        readonly Dictionary<double, string> _hops = new Dictionary<double, string>(); string _leftBy = "";
        /// <summary>지금 페이지가 스스로 떠나려 함 (새 이동 또는 pushState). 기록에 남으면 건너뛸 자리로 적음</summary>
        void SelfMove(string from) { if (!Touched && Urls.IsWeb(from) && (DateTime.UtcNow - _landedAt).TotalSeconds < 10) _leftBy = from; }
        /// <summary>같은 문서 안에서 주소만 바뀐 것이 사용자가 방금 누른 까닭이면 건너뛸 자리가 아님 (도우미가 못 본 누름도 엔진은 앎)</summary>
        async void Acted(string from) { var c = C; if (!(await Eval("!!(navigator.userActivation&&navigator.userActivation.isActive)", false, false) is bool b && b) || C != c) return; Touched = true; _leftBy = ""; foreach (var k in _hops.Where(x => x.Value == from).Select(x => x.Key).ToList()) _hops.Remove(k); foreach (var h in _live) if (h.Url == from) h.Skip = false; }
        DateTime _landedAt; void MarkHops(List<Hop> l, int at) { if (_leftBy.Length > 0 && at > 0) { if (l[at - 1].Url == _leftBy) _hops[l[at - 1].Id] = _leftBy; if (l[at].Url != _leftBy || l[at - 1].Url == _leftBy) _leftBy = ""; } foreach (var h in l) h.Skip = _hops.TryGetValue(h.Id, out var u) && u == h.Url; }
        /// <summary>엔진 안에서 뒤로 갈 칸 수. 0 = 엔진 안에는 갈 곳이 없음</summary>
        int StepsBack() { int k = Math.Min(_at, _live.Count) - 1; if (k < 0 || _at >= _live.Count) return 1; while (k >= 0 && _live[k].Skip) k--; return k >= 0 ? _at - k : Past.Count > 0 ? 0 : 1; }
        /// <summary>알림이 가린 것이 아직 떠나지 않은 페이지인가 (막은 이동 · 열리지 못한 이동)</summary>
        bool Under => Notice != null && C != null && (Notice.Stay || Notice.Kind != "crash" && Notice.Kind != "engine" && Notice.Kind != "runtime" && _landed != _navId && !Alike(NoHash0(Src), NoHash0(_dead.Length > 0 ? _dead : _navUrl))) && Urls.IsWeb(Src);
    }
}
