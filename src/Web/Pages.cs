// 내부 페이지 now://… : exe 안의 HTML 을 https://connet.internal/ 로 보여 줌. 다른 저장 공간 · 엄한 CSP · 바깥 접속 없음
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public static class Pages
    {
        static readonly Dictionary<string, (string ko, string icon)> P = new Dictionary<string, (string, string)>
        {
            { "settings", ("설정", Ic.Gear) }, { "look", ("모양과 테마", Ic.Color) }, { "shields", ("차단과 필터", Ic.Shield) }, { "privacy", ("개인 정보", Ic.Lock) }, { "network", ("접속", Ic.Globe) }, { "passwords", ("비밀번호", Ic.Lock) }, { "clear", ("사용 기록 지우기", Ic.Trash) }, { "sites", ("사이트 설정", Ic.Globe) }, { "risks", ("신뢰하는 사이트 목록", Ic.Person) }, { "search", ("검색 엔진", Ic.Find) }, { "learned", ("자주 쓰는 말과 사이트", Ic.Clock) }, { "keys", ("단축키와 제스처", Ic.Keyb) }, { "perf", ("성능", Ic.Gauge) }, { "tasks", ("작업 관리자", Ic.Task) }, { "bookmarks", ("북마크", Ic.Marks) }, { "history", ("방문 기록", Ic.Clock) }, { "downloads", ("내려받기", Ic.Down) },
            { "youtube", ("유튜브 광고", Ic.Video) }, { "sessions", ("세션", Ic.Tabs) }, { "profiles", ("프로필과 컨테이너", Ic.Person) }, { "extensions", ("확장 프로그램", Ic.Ext) }, { "scripts", ("스크립트와 스타일", Ic.Code) }, { "sync", ("휴대폰과 맞추기", Ic.Sync) }, { "nowapps", ("Now 앱 웹", Ic.Window) }, { "path", ("방문 경로", Ic.Link) }, { "follow", ("바뀐 곳", Ic.Bell) }, { "fixes", ("고친 페이지", Ic.Edit) }, { "board", ("모음판", Ic.Board) }, { "later", ("나중에 볼 자리", Ic.Marks) }, { "compare", ("나란히 비교", Ic.Compare) }, { "sound", ("소리", Ic.Sound) }, { "flags", ("실험 스위치", Ic.Flag) }, { "labs", ("실험실", Ic.Bulb) }, { "dev", ("개발 · 요청 기록", Ic.Dev) }, { "about", ("정보", Ic.Info) }, { "welcome", ("처음 설정", Ic.Star) }, { "engine", ("브라우저 화면", Ic.Info) }
        };
        static string Key(string url) { string s = url.StartsWith("now://") ? url.Substring(6) : ""; int e = s.IndexOfAny(new[] { '#', '/', '?' }); return e < 0 ? s : s.Substring(0, e); }
        public static bool Known(string url) => P.ContainsKey(Key(url)); public static string Title(string url) => I18n.T(P.TryGetValue(Key(url), out var p) ? p.ko : "설정"); public static string Glyph(string url) => P.TryGetValue(Key(url), out var p) ? p.icon : Ic.Gear;
        public static IEnumerable<(string key, string ko, string icon)> All => P.Select(x => (x.Key, x.Value.ko, x.Value.icon));
        /// <summary>엔진의 주소 → 보이는 주소</summary>
        public static string Outer(string u) => u != null && u.StartsWith(Tab.Root, StringComparison.OrdinalIgnoreCase) ? "now://" + (u.IndexOf('#') >= 0 ? u.Substring(u.IndexOf('#') + 1) : "settings") : u != null && Own.Inner(u) ? "now://engine/" + (Own.Of(u).StartsWith("now://engine/") ? Own.Of(u).Substring(13) : "") : u ?? "";
        const string Csp = "default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'none'; frame-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'; frame-ancestors 'none'";
        static readonly Dictionary<string, string> Types = new Dictionary<string, string> { { ".html", "text/html; charset=utf-8" }, { ".js", "text/javascript; charset=utf-8" }, { ".css", "text/css; charset=utf-8" }, { ".svg", "image/svg+xml" }, { ".png", "image/png" } };
        public static void Serve(Tab t, CoreWebView2WebResourceRequestedEventArgs e)
        {
            string u = e.Request.Uri; CoreWebView2WebResourceResponse R(int code, string type, byte[] b) => Web.Env.CreateWebResourceResponse(b == null ? null : new MemoryStream(b), code, code == 200 ? "OK" : "No", "Content-Type: " + type + "\nContent-Security-Policy: " + Csp + "\nX-Content-Type-Options: nosniff\nReferrer-Policy: no-referrer\nCache-Control: no-store\nCross-Origin-Opener-Policy: same-origin\nPermissions-Policy: camera=(), microphone=(), geolocation=()");
            if (u.StartsWith("data:")) return; if (!u.StartsWith(Tab.Root, StringComparison.OrdinalIgnoreCase)) { e.Response = R(403, "text/plain", null); return; } string p = u.Substring(Tab.Root.Length); int c = p.IndexOfAny(new[] { '?', '#' }); if (c >= 0) p = p.Substring(0, c); if (p.Length == 0) p = "index.html";
            if (p.StartsWith("icon/")) { var png = t.Profile.Icons.Png(Uri.UnescapeDataString(p.Substring(5))); e.Response = png == null ? R(404, "text/plain", null) : R(200, "image/png", png); return; }
            if (p.StartsWith("board/")) { var f = t.Profile.Boards.PathOf(p.Substring(6)); bool has = f != null && File.Exists(f); e.Response = has ? R(200, "image/" + (f.EndsWith("jpg") ? "jpeg" : Path.GetExtension(f).Substring(1)), File.ReadAllBytes(f)) : R(404, "text/plain", null); return; }
            if (p == "app.png") { using (var i = System.Drawing.Icon.ExtractAssociatedIcon(Kit.ExePath)) using (var b = i.ToBitmap()) using (var ms = new MemoryStream()) { b.Save(ms, System.Drawing.Imaging.ImageFormat.Png); e.Response = R(200, "image/png", ms.ToArray()); } return; }
            var d = p.IndexOf('/') < 0 ? Res.Bytes("pages/" + p) : null; e.Response = d == null ? R(404, "text/plain", null) : R(200, Types.TryGetValue(Path.GetExtension(p), out var ty) ? ty : "application/octet-stream", d);
        }
    }
    public sealed partial class Tab { void OnMessage(object o, CoreWebView2WebMessageReceivedEventArgs e) { if (!Inside || C == null || !e.Source.StartsWith(Root, StringComparison.OrdinalIgnoreCase)) return; string j; try { j = e.WebMessageAsJson; } catch { return; } if (j.Length > 5000000) return; Bridge.Take(this, j); } }
}
