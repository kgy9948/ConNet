// 스크립틀릿 (##+js(이름, 인자…)): 지원하는 이름 확인과 페이지에 넣을 코드 만들기. 구현은 Scripts/scriptlets.js (직접 작성)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NowKit;

namespace ConNet.Filter
{
    public static class Scriptlets
    {
        /// <summary>별명 → scriptlets.js 안의 이름</summary>
        static readonly Dictionary<string, string> Alias = Make(
            "set:set,set-constant", "aopr:aopr,abort-on-property-read", "aopw:aopw,abort-on-property-write", "acs:acs,acis,abort-current-script,abort-current-inline-script", "aost:aost,abort-on-stack-trace",
            "aeld:aeld,addeventlistener-defuser,prevent-addeventlistener", "nostif:nostif,no-settimeout-if,prevent-settimeout,settimeout-defuser", "nosiif:nosiif,no-setinterval-if,prevent-setinterval,setinterval-defuser", "norafif:norafif,no-requestanimationframe-if,prevent-requestanimationframe",
            "nanostb:nano-stb,nano-settimeout-booster,adjust-settimeout", "nanosib:nano-sib,nano-setinterval-booster,adjust-setinterval", "nofetch:no-fetch-if,prevent-fetch", "noxhr:no-xhr-if,prevent-xhr", "nowoif:nowoif,window.open-defuser,no-window-open-if,prevent-window-open,window-open-defuser",
            "ra:ra,remove-attr", "rc:rc,remove-class", "rmnt:rmnt,remove-node-text", "rpnt:rpnt,replace-node-text", "jsonprune:json-prune", "jsonprunefetch:json-prune-fetch-response", "jsonprunexhr:json-prune-xhr-response", "setcookie:set-cookie", "setls:set-local-storage-item", "setss:set-session-storage-item", "rmcookie:remove-cookie,cookie-remover", "noeval:noeval,silent-noeval,prevent-eval", "noevalif:noeval-if,prevent-eval-if", "refresh:refresh-defuser,prevent-refresh",
            "href:href-sanitizer", "setattr:set-attr", "closewin:close-window,window-close-if", "nowebrtc:nowebrtc,prevent-rtc", "nobab:nobab,prevent-bab", "nofab:nofab,fuckadblock.js-3.2.0,prevent-fab-3.2.0", "popads:popads.net,popads-dummy,popads,prevent-popads-net", "nntl:disable-newtab-links", "aell:aell,addeventlistener-logger", "webrtcif:webrtc-if", "overlay:overlay-buster,remove-overlay");
        /// <summary>믿는 목록에서만 쓰는 것 (페이지 값을 마음대로 바꿀 수 있음)</summary>
        static readonly HashSet<string> TrustedOnly = new HashSet<string> { "rpnt" };
        static Dictionary<string, string> Make(params string[] a) { var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var x in a) { int c = x.IndexOf(':'); foreach (var n in x.Substring(c + 1).Split(',')) d[n] = x.Substring(0, c); } return d; }

        public static string Resolve(string name) { if (name.EndsWith(".js") && !Alias.ContainsKey(name)) name = name.Substring(0, name.Length - 3); return Alias.TryGetValue(name, out var v) ? v : null; }
        public static bool Supported(string call, bool trusted) { var a = Args(call); if (a.Count == 0) return false; var n = Resolve(a[0]); return n != null && (trusted || !TrustedOnly.Contains(n)); }
        /// <summary>인자 나누기: 쉼표 (\, 는 글자 쉼표), 따옴표로 감싼 인자</summary>
        public static List<string> Args(string s)
        {
            var l = new List<string>(); int i = 0, n = s.Length;
            while (i <= n)
            {
                while (i < n && s[i] == ' ') i++;
                if (i < n && (s[i] == '\'' || s[i] == '"' || s[i] == '`'))
                {
                    char q = s[i]; int e = i + 1; while (e < n && s[e] != q) e += s[e] == '\\' ? 2 : 1;
                    int z = e + 1; while (z < n && s[z] == ' ') z++;
                    if (e < n && (z >= n || s[z] == ',')) { l.Add(s.Substring(i + 1, e - i - 1).Replace("\\" + q, q.ToString())); i = z + 1; if (z >= n) break; continue; }
                }
                var sb = new StringBuilder(); while (i < n && s[i] != ',') { if (s[i] == '\\' && i + 1 < n && s[i + 1] == ',') i++; sb.Append(s[i++]); }
                l.Add(sb.ToString().Trim()); if (i >= n) break; i++;
            }
            while (l.Count > 0 && l[l.Count - 1].Length == 0) l.RemoveAt(l.Count - 1);
            return l;
        }
        static string _lib;
        static string Lib => _lib ?? (_lib = Res.Text("js/scriptlets.js"));
        /// <summary>문서가 시작될 때 페이지(메인 월드)에서 돌릴 코드. 호출이 없으면 null</summary>
        public static string Code(List<string> calls)
        {
            if (calls.Count == 0) return null; var l = new List<object>();
            foreach (var c in calls) { var a = Args(c); if (a.Count == 0) continue; var n = Resolve(a[0]); if (n == null) continue; l.Add(new List<object> { n, a.Skip(1).Cast<object>().ToList() }); }
            return l.Count == 0 ? null : Lib.Replace("/*CALLS*/[]", MiniJson.Write(l));
        }
    }
    /// <summary>exe 안에 든 글 · 그림</summary>
    public static class Res
    {
        /// <summary>페이지에 넣을 조각. 함께 쓰는 조각(선택자 · 자리 · 글 찾기)을 제자리에 끼움</summary>
        public static string Js(string name) => Text("js/" + name + ".js").Trim().Replace("/*CTX*/null", Text("js/ctx.js").Trim()).Replace("/*FIND*/null", Text("js/find.js").Trim()).Replace("/*SEL*/null", Text("js/sel.js").Trim());
        public static byte[] Bytes(string name) { using (var s = typeof(Res).Assembly.GetManifestResourceStream(name)) { if (s == null) return null; var b = new byte[s.Length]; int o = 0; while (o < b.Length) o += s.Read(b, o, b.Length - o); return b; } }
        public static string Text(string name) { var b = Bytes(name); if (b == null) return ""; int k = b.Length > 2 && b[0] == 0xEF ? 3 : 0; return Encoding.UTF8.GetString(b, k, b.Length - k); }
    }
}
