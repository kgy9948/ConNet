// 사용자 스크립트(Greasemonkey 형식) · 사용자 스타일(CSS): 저장 · 머리말 읽기 · 주소 맞추기 · 페이지에 넣을 코드
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Script
    {
        public string Id, Name = "", Code = "", Kind = "js", RunAt = "end", Version = "", Desc = "", Source = ""; public string Lib = ""; public bool On = true, Page;   // Page: 페이지의 메인 월드에서 (grant 없음)
        public List<string> Match = new List<string>(), Include = new List<string>(), Exclude = new List<string>(), Grant = new List<string>(), Connect = new List<string>(), Require = new List<string>();
        public Dictionary<string, object> Store = new Dictionary<string, object>();

        public void Parse()
        {
            Match.Clear(); Include.Clear(); Exclude.Clear(); Grant.Clear(); Connect.Clear(); Require.Clear(); RunAt = "end"; string mode = "";
            if (Kind == "css") { ParseCss(); return; }
            var m = Regex.Match(Code, @"//\s*==UserScript==([\s\S]*?)//\s*==/UserScript=="); if (!m.Success) { Page = true; return; }
            foreach (Match x in Regex.Matches(m.Groups[1].Value, @"^\s*//\s*@([\w:-]+)[ \t]*(.*)$", RegexOptions.Multiline))
            {
                string k = x.Groups[1].Value, v = x.Groups[2].Value.Trim();
                switch (k)
                {
                    case "name": Name = v; break; case "name:ko": if (!I18n.En) Name = v; break; case "version": Version = v; break; case "description": Desc = v; break; case "match": Match.Add(v); break; case "include": Include.Add(v); break; case "exclude": case "exclude-match": Exclude.Add(v); break;
                    case "run-at": RunAt = v == "document-start" ? "start" : v == "document-idle" ? "idle" : "end"; break; case "grant": if (v != "none") Grant.Add(v); break; case "connect": Connect.Add(v.ToLowerInvariant()); break; case "require": Require.Add(v); break; case "inject-into": mode = v; break;
                }
            }
            Page = Grant.Count == 0 && mode != "content";
        }
        // /* ==UserStyle== … @name … ==/UserStyle== */ 와 @-moz-document domain(…) · 첫 줄 "@match" 도 읽음
        void ParseCss()
        {
            var n = Regex.Match(Code, @"@name\s+(.+)"); if (n.Success) Name = n.Groups[1].Value.Trim(); foreach (Match x in Regex.Matches(Code, @"@match\s+(\S+)")) Match.Add(x.Groups[1].Value);
        }
        public string CssFor(string url)
        {
            string c = Regex.Replace(Code, @"/\*[\s\S]*?\*/", ""); if (c.IndexOf("@-moz-document", StringComparison.Ordinal) < 0) return Hits(url) ? c : null;
            var sb = new StringBuilder(); int i = 0; string host = Urls.Host(url);
            while ((i = c.IndexOf("@-moz-document", i, StringComparison.Ordinal)) >= 0)
            {
                int b = c.IndexOf('{', i); if (b < 0) break; string cond = c.Substring(i + 14, b - i - 14); int d = 1, e = b + 1; while (e < c.Length && d > 0) { if (c[e] == '{') d++; else if (c[e] == '}') d--; e++; }
                foreach (Match x in Regex.Matches(cond, @"(url|url-prefix|domain|regexp)\(\s*[""']?(.*?)[""']?\s*\)")) { string k = x.Groups[1].Value, v = x.Groups[2].Value; bool ok = k == "url" ? url == v : k == "url-prefix" ? url.StartsWith(v) : k == "domain" ? host == v || host.EndsWith("." + v) : Rx("^(?:" + v.Replace("\\\\", "\\") + ")$", url); if (ok) { sb.Append(c, b + 1, Math.Max(0, e - b - 2)).Append('\n'); break; } }
                i = e;
            }
            return sb.Length == 0 ? null : sb.ToString();
        }
        static bool Rx(string p, string s) { try { return Regex.IsMatch(s, p, RegexOptions.IgnoreCase, TimeSpan.FromMilliseconds(50)); } catch { return false; } }
        public bool Hits(string url)
        {
            if (!Urls.IsWeb(url) && !url.StartsWith("file:///")) return false; if (Exclude.Any(x => One(x, url))) return false;
            return Match.Any(x => MatchPattern(x, url)) || Include.Any(x => One(x, url)) || (Match.Count == 0 && Include.Count == 0 && Kind == "js" && Code.IndexOf("==UserScript==", StringComparison.Ordinal) < 0);
        }
        static bool One(string p, string url) => p.Length > 2 && p[0] == '/' && p.EndsWith("/") ? Rx(p.Substring(1, p.Length - 2), url) : p.IndexOf("://", StringComparison.Ordinal) > 0 && MatchPattern(p, url) || Glob(p, url);
        static bool Glob(string p, string s) => Rx("^" + Regex.Escape(p).Replace("\\*", ".*").Replace("\\?", "\\?") + "$", s);
        /// <summary>주소 규칙을 JavaScript 정규식으로 (early.js 가 견줌. # 뒤는 뺀 주소)</summary>
        public IEnumerable<string> JsRules(bool exc)
        {
            if (exc) return Exclude.Select(Rule0).Where(x => x != null); var l = Match.Select(MatchRx).Concat(Include.Select(Rule0)).Where(x => x != null).ToList(); if (Match.Count == 0 && Include.Count == 0 && Code.IndexOf("==UserScript==", StringComparison.Ordinal) < 0) l.Add("^(https?|file)://"); return l;
        }
        static string Rule0(string p) => p.Length > 2 && p[0] == '/' && p.EndsWith("/") ? p.Substring(1, p.Length - 2) : MatchRx(p) ?? "^" + GlobRx(p) + "$";
        static string GlobRx(string p) => Regex.Replace(p, @"[.+?^${}()|\[\]\\]", @"\$0").Replace("*", ".*");
        static string MatchRx(string p)
        {
            if (p == "<all_urls>") return "^(https?|file)://"; int a = p.IndexOf("://", StringComparison.Ordinal); if (a < 0) return null; string s = p.Substring(0, a); int c = p.IndexOf('/', a + 3); if (c < 0) return null; string h = p.Substring(a + 3, c - a - 3), path = p.Substring(c); if (h.IndexOf('*') > 0) return null;
            return "^" + (s == "*" || s == "http*" ? "https?" : GlobRx(s)) + "://" + (h == "*" ? "[^/]+" : (h.StartsWith("*.") ? "([^/:]+\\.)?" + GlobRx(h.Substring(2)) : GlobRx(h)) + (h.IndexOf(':') < 0 ? "(:\\d+)?" : "")) + (path == "/*" ? "(/|$)" : GlobRx(path) + "$");
        }
        /// <summary>확장 프로그램의 match 규칙: scheme://host/path</summary>
        public static bool MatchPattern(string p, string url)
        {
            if (p == "<all_urls>") return Urls.IsWeb(url) || url.StartsWith("file:///"); int a = p.IndexOf("://", StringComparison.Ordinal), b = url.IndexOf("://", StringComparison.Ordinal); if (a < 0 || b < 0) return false;
            string ps = p.Substring(0, a), us = url.Substring(0, b).ToLowerInvariant(); if (ps == "*" ? us != "http" && us != "https" : ps != us) return false; int c = p.IndexOf('/', a + 3); if (c < 0) return false; string ph = p.Substring(a + 3, c - a - 3).ToLowerInvariant(), uh = Urls.Host(url); int pc = ph.LastIndexOf(':'); if (pc > 0 && !ph.EndsWith("]")) ph = ph.Substring(0, pc);
            if (ph != "*" && (ph.StartsWith("*.") ? uh != ph.Substring(2) && !uh.EndsWith(ph.Substring(1)) : ph != uh)) return us == "file" && Glob(p.Substring(c), url.Substring(b + 3).Substring(url.Substring(b + 3).IndexOf('/')));
            int d = url.IndexOfAny(new[] { '/', '?', '#' }, b + 3); string path = d < 0 ? "/" : url[d] == '/' ? url.Substring(d) : "/" + url.Substring(d); int h = path.IndexOf('#'); if (h >= 0) path = path.Substring(0, h); return Glob(p.Substring(c), path);
        }
    }

    public sealed class Scripts
    {
        readonly string _dir; public readonly List<Script> All = new List<Script>(); bool _dirty; public int Rev;
        string Idx => Path.Combine(_dir, "index.json");
        public Scripts(string dir)
        {
            _dir = Paths.Dir(dir); foreach (var o in Paths.ReadJson(Idx).Objs("s")) { string id = o.S("id"); string f = Path.Combine(_dir, id + ".txt"); if (!Regex.IsMatch(id, "^[a-z0-9]{6,20}$") || !File.Exists(f)) continue; try { var s = new Script { Id = id, Kind = o.S("k", "js"), Name = o.S("n"), On = o.B("on", true), Source = o.S("src"), Store = o.O("st"), Code = File.ReadAllText(f, Encoding.UTF8) }; if (File.Exists(Path.Combine(_dir, id + ".lib"))) s.Lib = File.ReadAllText(Path.Combine(_dir, id + ".lib"), Encoding.UTF8); s.Parse(); All.Add(s); } catch { } }
        }
        public Script Put(string id, string kind, string code, string src = "") { var s = All.FirstOrDefault(x => x.Id == id); if (s == null) { s = new Script { Id = Guid.NewGuid().ToString("N").Substring(0, 12), Kind = kind == "css" ? "css" : "js", Source = src }; All.Add(s); } s.Code = code; s.Name = ""; s.Parse(); if (s.Name.Length == 0) s.Name = I18n.T(s.Kind == "css" ? "이름 없는 스타일" : "이름 없는 스크립트"); Paths.Write(Path.Combine(_dir, s.Id + ".txt"), code); Touch(); return s; }
        /// <summary>@require 파일 받기 (https 만). 저장할 때 한 번</summary>
        public async System.Threading.Tasks.Task<string> FetchLibs(Script s)
        {
            string f = Path.Combine(_dir, s.Id + ".lib"); if (s.Require.Count == 0) { s.Lib = ""; try { File.Delete(f); } catch { } return null; }
            var sb = new StringBuilder(); foreach (var u in s.Require.Take(20)) { if (!u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return u; try { sb.Append(await ListStore.Http.GetStringAsync(u)).Append("\n;\n"); } catch { return u; } if (sb.Length > 8000000) return u; }
            s.Lib = sb.ToString(); Paths.Write(f, s.Lib); return null;
        }
        public void Turn(string id, bool on) { var s = All.FirstOrDefault(x => x.Id == id); if (s != null) { s.On = on; Touch(); } }
        public void Remove(string id) { All.RemoveAll(s => s.Id == id); try { File.Delete(Path.Combine(_dir, id + ".txt")); File.Delete(Path.Combine(_dir, id + ".txt.bak")); File.Delete(Path.Combine(_dir, id + ".lib")); } catch { } Touch(); }
        public void Touch() { _dirty = true; Rev++; Save(); }
        public void MarkDirty() => _dirty = true;
        public void Save() { if (_dirty && Paths.Write(Idx, MiniJson.Write(MiniJson.O("s", J.List(All.Select(s => (object)MiniJson.O("id", s.Id, "k", s.Kind, "n", s.Name, "on", s.On, "src", s.Source, "st", s.Store))))))) _dirty = false; }

        /// <summary>메인 월드에서 도는 것(grant 없는 것): 하나씩 미리 등록하고 안에서 주소를 견줌 (하나가 문법 오류여도 나머지는 돎)</summary>
        public IEnumerable<string> EarlyCode() => All.Where(x => x.On && x.Kind == "js" && x.Page).Select(s => "if(window===top&&((a,b)=>{const u=location.href.split('#')[0],t=l=>l.some(r=>{try{return new RegExp(r,'i').test(u)}catch(e){return false}});return t(a)&&!t(b)})(" + MiniJson.Write(J.List(s.JsRules(false))) + "," + MiniJson.Write(J.List(s.JsRules(true))) + ")){" + Wrap(s, false) + "}");
        /// <summary>GM_ 기능을 쓰는 것 (격리된 공간에서)</summary>
        public IEnumerable<string> GmCode(string url) => All.Where(x => x.On && x.Kind == "js" && !x.Page && x.Hits(url)).Select(s => Wrap(s, true));
        public string Css(string url) { var sb = new StringBuilder(); foreach (var s in All.Where(x => x.On && x.Kind == "css")) { var c = s.CssFor(url); if (c != null) sb.Append(c).Append('\n'); } return sb.Length == 0 ? null : sb.ToString(); }
        static string Wrap(Script s, bool gm)
        {
            string body = gm ? "const {GM,GM_info,GM_getValue,GM_setValue,GM_deleteValue,GM_listValues,GM_addStyle,GM_xmlhttpRequest,GM_openInTab,GM_setClipboard,GM_notification,GM_registerMenuCommand,GM_log,unsafeWindow}=__gm(" + MiniJson.Write(MiniJson.O("id", s.Id, "name", s.Name, "version", s.Version, "store", s.Store)) + ");\n" : "";
            string run = "(function(){" + body + (s.Lib.Length > 0 ? s.Lib + "\n;\n" : "") + s.Code + "\n})();"; string call = "try{" + run + "}catch(e){console.error(" + MiniJson.Write(s.Name) + ",e)}";
            return ";(()=>{const f=()=>{" + call + "};" + (s.RunAt == "start" ? "f()" : s.RunAt == "idle" ? "const g=()=>setTimeout(f,1);document.readyState==='complete'||document.readyState==='interactive'?g():document.addEventListener('DOMContentLoaded',g,{once:true})" : "document.readyState==='loading'?document.addEventListener('DOMContentLoaded',f,{once:true}):f()") + "})();\n";
        }
    }
}
