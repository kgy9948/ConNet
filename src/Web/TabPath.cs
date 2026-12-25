// 탭의 방문 경로: 지금 페이지가 어디에서 이어졌는지 기억하고 한 걸음씩 남김. 비공개 탭 · 기록 끔 · 글만 읽는 탭은 남기지 않음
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
        public string Node = "", NodeUrl = "", NodeFrom = ""; string _way, _how = ""; readonly Dictionary<string, string> _ids = new Dictionary<string, string>();   // NodeFrom: 링크를 새 탭으로 열었을 때 그 링크가 있던 자리
        bool Trails => !Private && !Inside && !Silent && Opts.On("history.on") && Opts.On("path.on");
        void WayOf(CoreWebView2NavigationStartingEventArgs e) { if (e.IsRedirected) return; _how = e.NavigationKind == CoreWebView2NavigationKind.BackOrForward ? "hist" : e.NavigationKind == CoreWebView2NavigationKind.Reload ? "reload" : _way ?? (e.IsUserInitiated ? "link" : "moved"); _way = null; }
        static string NoHash(string u) { int h = u.IndexOf('#'); return h < 0 || h + 1 < u.Length && (u[h + 1] == '/' || u[h + 1] == '!') ? u : u.Substring(0, h); }
        void StepOn(string how)
        {
            if (!Trails || !Urls.IsWeb(Url)) return; string u = NoHash(Url); if (u == NodeUrl && Node.Length > 0) return; try
            {
                if (how == "hist" || how == "reload") { Node = _ids.TryGetValue(u, out var o) ? o : Profile.History.LastStep(u) ?? ""; NodeUrl = u; if (Node.Length > 0) { App.Touch(); return; } }
                string from = Node.Length > 0 ? Node : NodeFrom; if (how == "typed") from = ""; else if (Node.Length == 0 && NodeFrom.Length > 0) how = "new"; Node = Profile.History.Step(from, u, Title, how); NodeFrom = ""; NodeUrl = u; if (_ids.Count > 500) _ids.Clear(); _ids[u] = Node; App.Touch(); if (Opts.On("path.words")) WordsSoon(u);
            }
            catch (Exception ex) { Kit.Log("방문 경로: " + ex.Message); }
        }
        async void WordsSoon(string u) { await Task.Delay(2000); if (_closed || C == null || NoHash(Url) != u || !Trails) return; if (await Mine("document.body?document.body.innerText.slice(0,40000):''") is string s && Opts.On("path.words")) try { Profile.History.Words(u, s); } catch { } }
        /// <summary>페이지를 새로 읽지 않고 주소만 바꾸는 사이트(유튜브 등)의 이동도 한 걸음으로</summary>
        string _softWas = "";   // 기록에 마지막으로 적은 주소 (방문 경로를 끈 때에도)
        async void SoftMove(int was, int n0, int at, int n1)
        {
            bool tr() => Trails && Node.Length > 0; if (Loading || Inside || Private || Silent || !Urls.IsWeb(Url) || NoHash(Url) == (tr() ? NodeUrl : _softWas)) return; if (at == was + 1 && at == n1 - 1) { string u = Url; await Task.Delay(1000); if (_closed || C == null || Url != u || Loading || NoHash(u) == (tr() ? NodeUrl : _softWas)) return; _softWas = NoHash(u); if (Opts.On("history.on")) Profile.History.Add(u, Title, false); if (tr()) StepOn("link"); if (Profile.HasFollows) Watch.Visit(this); } else if (n0 == n1 && at != was) { _softWas = NoHash(Url); if (tr()) StepOn("hist"); }
        }
    }
}
