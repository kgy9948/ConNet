// 필터 목록 읽기 → 납작한 배열 (Engine). Adblock Plus · uBlock Origin 문법 + AdGuard 의 흔한 꾸미기 문법
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ConNet.Filter
{
    public sealed class ListText { public string Id, Text; public bool Trusted; }

    public sealed partial class Engine
    {
        sealed class Raw
        {
            public int Flag, Src; public byte[] Pat; public long HostKey; public List<long> Inc, Exc, To, ToX; public string Str; public Index Ix; public uint[] Toks;
        }
        sealed class Cos { public long Dom; public int Sel; public byte Kind; }

        // 꾸미기 규칙: 선택자 글자 묶음 + 도메인 해시 정렬표 + class · id 해시 정렬표
        internal byte[] SelPool = new byte[0]; internal int[] SelOff = new int[] { 0 };
        internal long[] CDom = new long[0]; internal int[] CSel = new int[0]; internal byte[] CKind = new byte[0];
        internal long[] GKey = new long[0]; internal int[] GSel = new int[0]; internal int[] GComplex = new int[0];
        const byte KHide = 0, KProc = 1, KStyle = 2, KJs = 3, KExcept = 8;

        static readonly Dictionary<string, int> TypeName = new Dictionary<string, int>
        {
            { "script", 4 }, { "image", 16 }, { "stylesheet", 8 }, { "css", 8 }, { "object", 256 }, { "object-subrequest", 256 }, { "xmlhttprequest", 128 }, { "xhr", 128 }, { "subdocument", 2 }, { "frame", 2 }, { "document", 1 }, { "doc", 1 },
            { "popup", 4096 }, { "popunder", 4096 }, { "websocket", 1024 }, { "ping", 512 }, { "beacon", 512 }, { "media", 32 }, { "font", 64 }, { "other", 2048 }
        };
        // 낱말로 고르면 너무 흔해 느려지는 것
        static readonly HashSet<uint> Bad = new HashSet<uint>("http https www com net org js css png jpg gif html php api static assets cdn images img js2 co kr io".Split(' ').Select(x => Hash.Tok(Encoding.ASCII.GetBytes(x), 0, x.Length)));

        public static Engine Compile(IEnumerable<ListText> lists, bool mobile = false)
        {
            var e = new Engine(); var raws = new List<Raw>(); var bad = new HashSet<long>(); var ls = lists.ToList();
            var sels = new Dictionary<string, int>(); var selList = new List<string>(); var cos = new List<Cos>(); var generic = new List<int>(); var gExc = new HashSet<string>();
            foreach (var l in ls) foreach (var line in Lines(l.Text, mobile)) if (line.IndexOf("badfilter", StringComparison.Ordinal) > 0) { var k = Norm(line, out bool isBad); if (isBad) bad.Add(k); }
            e.Lists = ls.Select(x => x.Id).ToArray();
            var pop = new Dictionary<uint, int>();
            for (int li = 0; li < ls.Count; li++)
            {
                int no = 0;
                foreach (var line0 in Lines(ls[li].Text, mobile, () => no++))
                {
                    var line = line0; int src = (li << 24) | (no & 0xFFFFFF);
                    int c = CosAt(line, out int len, out string mark);
                    if (c >= 0) { ParseCos(line.Substring(0, c), mark, line.Substring(c + len).Trim(), ls[li].Trusted, sels, selList, cos, generic, gExc); continue; }
                    var r = ParseNet(line, e, bad); if (r == null) continue;
                    r.Src = src; raws.Add(r);
                    if (r.Toks != null) foreach (var t in r.Toks) { pop.TryGetValue(t, out int n); pop[t] = n + 1; }
                }
            }
            e.Build(raws, pop);
            // 꾸미기
            var special = new List<long>(); var gk = new List<KeyValuePair<long, int>>(); var gc = new List<int>();
            foreach (int s in generic.Distinct())
            {
                string t = selList[s]; if (gExc.Contains(t)) continue;
                string k = SimpleKey(t); if (k != null) gk.Add(new KeyValuePair<long, int>(Hash.Str(k), s)); else gc.Add(s);
            }
            gk.Sort((a, b) => a.Key.CompareTo(b.Key)); e.GKey = gk.Select(x => x.Key).ToArray(); e.GSel = gk.Select(x => x.Value).ToArray(); e.GComplex = gc.ToArray();
            var cs = cos.OrderBy(x => x.Dom).ToList(); e.CDom = cs.Select(x => x.Dom).ToArray(); e.CSel = cs.Select(x => x.Sel).ToArray(); e.CKind = cs.Select(x => x.Kind).ToArray();
            var ms = new MemoryStream(); var off = new int[selList.Count + 1];
            for (int i = 0; i < selList.Count; i++) { var b = Encoding.UTF8.GetBytes(selList[i]); ms.Write(b, 0, b.Length); off[i + 1] = (int)ms.Length; }
            e.SelPool = ms.ToArray(); e.SelOff = off; e.CosRules = generic.Count + cos.Count;
            return e;
        }

        // ── 줄 나누기 (!#if 조건 처리) ──
        static IEnumerable<string> Lines(string text, bool mobile, Action count = null)
        {
            var stack = new Stack<bool>(); bool on = true; int i = 0, n = text.Length;
            while (i < n)
            {
                int e = text.IndexOf('\n', i); if (e < 0) e = n;
                int a = i, b = e; i = e + 1; count?.Invoke();
                while (a < b && text[a] <= ' ') a++; while (b > a && text[b - 1] <= ' ') b--;
                if (a >= b) continue;
                if (text[a] == '!')
                {
                    if (b - a > 4 && text[a + 1] == '#')
                    {
                        string d = text.Substring(a, b - a);
                        if (d.StartsWith("!#if ")) { stack.Push(on); on = on && Cond(d.Substring(5), mobile); }
                        else if (d.StartsWith("!#else")) { if (stack.Count > 0) on = stack.Peek() && !on; }
                        else if (d.StartsWith("!#endif")) { if (stack.Count > 0) on = stack.Pop(); }
                    }
                    continue;
                }
                if (!on || (text[a] == '[' && text[b - 1] == ']' && text.IndexOf("Adblock", a, b - a, StringComparison.OrdinalIgnoreCase) > 0)) continue;
                if (text[a] == '#' && (a + 1 >= b || text[a + 1] == ' ' || text[a + 1] == '-' || text[a + 1] == '!')) continue;   // hosts 파일 주석
                yield return text.Substring(a, b - a);
            }
        }
        internal static bool Cond(string s, bool mobile)
        {
            int p = 0; s = s.Trim();
            bool Or() { bool v = And(); while (Eat("||")) { bool w = And(); v = v || w; } return v; }
            bool And() { bool v = Un(); while (Eat("&&")) { bool w = Un(); v = v && w; } return v; }
            bool Un() { Sp(); if (p < s.Length && s[p] == '!') { p++; return !Un(); } if (p < s.Length && s[p] == '(') { p++; bool v = Or(); Eat(")"); return v; } int a = p; while (p < s.Length && (char.IsLetterOrDigit(s[p]) || s[p] == '_')) p++; if (p == a) { p = s.Length; return false; } string t = s.Substring(a, p - a); return t == "ext_ublock" || t == "env_chromium" || t == "env_mv3" && false || t == "true" || t == "adguard" && false || (t == "env_mobile" && mobile) || t == "cap_user_stylesheet"; }
            void Sp() { while (p < s.Length && s[p] == ' ') p++; }
            bool Eat(string t) { Sp(); if (string.CompareOrdinal(s, p, t, 0, t.Length) != 0) return false; p += t.Length; return true; }
            return Or();
        }
        static long Norm(string line, out bool isBad)
        {
            isBad = false; int d = OptAt(line); if (d < 0) return Hash.Str(line);
            var o = line.Substring(d + 1).Split(',').ToList(); isBad = o.Remove("badfilter"); o.Sort(StringComparer.Ordinal);
            return Hash.Str(line.Substring(0, d) + (o.Count > 0 ? "$" + string.Join(",", o) : ""));
        }
        static int OptAt(string s)
        {
            // 정규식 규칙이면 닫는 / 뒤의 $ 만 옵션
            int from = 0; int st = s.StartsWith("@@") ? 2 : 0;
            if (s.Length > st + 1 && s[st] == '/') { int e = s.LastIndexOf('/'); int d2 = s.LastIndexOf("/$", StringComparison.Ordinal); if (d2 > st) return d2 + 1; if (e == s.Length - 1) return -1; }
            int d = s.LastIndexOf('$'); if (d < from || d == s.Length - 1) return -1;
            // 값 안에 $ 가 있는 옵션(removeparam=/..$/) 을 위해 가장 앞의 '옵션처럼 보이는' $ 를 찾음
            for (int i = s.IndexOf('$'); i >= 0 && i < d; i = s.IndexOf('$', i + 1)) if (i + 1 < s.Length && (char.IsLetter(s[i + 1]) || s[i + 1] == '~' || char.IsDigit(s[i + 1])) && LooksOpt(s, i + 1)) return i;
            char c = s[d + 1]; return char.IsLetterOrDigit(c) || c == '~' || c == '_' ? d : -1;
        }
        static readonly HashSet<string> OptNames = new HashSet<string>(TypeName.Keys.Concat("third-party 3p first-party 1p strict1p strict3p domain from to denyallow important match-case badfilter redirect redirect-rule rewrite removeparam queryprune csp permissions elemhide ehide generichide ghide specifichide shide genericblock all empty mp4 inline-script inline-font webrtc method header cname replace urltransform uritransform urlskip ipaddress reason app network extension jsonprune cookie stealth content urlblock jsinject noop sitekey".Split(' ')));
        static bool LooksOpt(string s, int i) { if (i < s.Length && s[i] == '~') i++; int e = i; while (e < s.Length && s[e] != ',' && s[e] != '=') e++; return OptNames.Contains(s.Substring(i, e - i)); }

        // ── 네트워크 규칙 ──
        static Raw ParseNet(string line, Engine e, HashSet<long> bad)
        {
            string s = line; bool exc = false;
            if (bad.Count > 0 && line.IndexOf('$') > 0) { if (bad.Contains(Norm(line, out bool isBad)) || isBad) return null; } else if (bad.Count > 0 && bad.Contains(Hash.Str(line))) return null;
            if (s.StartsWith("@@")) { exc = true; s = s.Substring(2); }
            var r = new Raw { Ix = exc ? e.Allow : e.Block }; int types = 0, not = 0; bool imp = false; string redirect = null; int hideKind = 0;
            int d = OptAt(line); if (d >= 0) d -= exc ? 2 : 0;
            if (d >= 0)
            {
                string opts = s.Substring(d + 1); s = s.Substring(0, d);
                foreach (var o0 in SplitOpts(opts))
                {
                    string o = o0; bool neg = o.StartsWith("~"); if (neg) o = o.Substring(1);
                    int eq = o.IndexOf('='); string v = eq < 0 ? null : o.Substring(eq + 1); if (eq >= 0) o = o.Substring(0, eq); o = o.ToLowerInvariant();
                    if (TypeName.TryGetValue(o, out int ty)) { if (neg) not |= ty; else types |= ty; continue; }
                    switch (o)
                    {
                        case "third-party": case "3p": r.Flag |= neg ? F1 : F3; break;
                        case "first-party": case "1p": r.Flag |= neg ? F3 : F1; break;
                        case "strict3p": r.Flag |= F3 | Strict; break;
                        case "strict1p": r.Flag |= F1 | Strict; break;
                        case "important": imp = true; break;
                        case "match-case": r.Flag |= Case; break;
                        case "all": types |= (int)RType.All; break;
                        case "domain": case "from": if (!Doms(v, ref r.Inc, ref r.Exc)) return null; break;
                        case "to": if (!Doms(v, ref r.To, ref r.ToX)) return null; break;
                        case "denyallow": { List<long> none = null; if (!Doms(v, ref r.ToX, ref none)) return null; break; }
                        case "redirect": redirect = Cut(v); break;
                        case "redirect-rule": redirect = Cut(v); r.Ix = exc ? e.RedirX : e.Redir; break;
                        case "rewrite": redirect = AbpRes(v); break;
                        case "empty": redirect = "nooptext"; break;
                        case "mp4": redirect = "noopmp4-1s"; types |= 32; break;
                        case "removeparam": case "queryprune": if (neg || (v != null && v.StartsWith("~"))) return null; r.Ix = exc ? e.ParamX : e.Param; r.Str = v ?? ""; if (types == 0) types = (int)(RType.Document | RType.Frame | RType.Xhr); break;
                        case "elemhide": case "ehide": hideKind |= 1; break;
                        case "generichide": case "ghide": hideKind |= 2; break;
                        case "specifichide": case "shide": hideKind |= 4; break;
                        case "cname": case "reason": case "_": break;
                        case "stealth": case "content": case "urlblock": case "jsinject": case "genericblock": if (exc) return null; return null;
                        default: if (o.Trim('_').Length == 0) break; return null;   // 모르는 옵션이 있는 규칙은 쓰지 않음 (잘못 막지 않게)
                    }
                }
            }
            if (hideKind != 0) { if (!exc) return null; r.Ix = e.Hide; r.Str = hideKind.ToString(); types = (int)(RType.Document | RType.Frame); }
            else if (exc && (types & 1) != 0 && r.Ix == e.Allow) { r.Ix = e.Hide; r.Str = "8"; types = (int)(RType.Document | RType.Frame); if (!s.StartsWith("||") && r.Inc == null) return null; }
            else if (imp && !exc && r.Ix == e.Block) r.Ix = e.Important;
            if (redirect != null) r.Str = redirect;
            if (types == 0) types = (int)RType.Net & ~not; else types &= ~not;
            if (types == 0) return null;
            r.Flag |= types;
            // 무늬
            if (s.Length > 2 && s[0] == '/' && s[s.Length - 1] == '/') { r.Flag |= Rx; r.Pat = Encoding.UTF8.GetBytes(s.Substring(1, s.Length - 2)); r.Toks = RxToks(s.Substring(1, s.Length - 2)); return r.Pat.Length > 2000 ? null : r; }
            if ((r.Flag & Case) == 0) s = s.ToLowerInvariant();
            if (d < 0 && !exc && PlainHost(ref s)) { r.Flag |= HostOnly; r.HostKey = Hash.Dom(s); r.Flag |= 1; return r; }   // hosts 파일 · 도메인 목록: 페이지도 막음
            if (s.StartsWith("||")) { r.Flag |= HostA; s = s.Substring(2); } else if (s.StartsWith("|")) { r.Flag |= LeftA; s = s.Substring(1); }
            if (s.EndsWith("|")) { r.Flag |= RightA; s = s.Substring(0, s.Length - 1); }
            while (s.StartsWith("*") && (r.Flag & HostA) == 0) { s = s.Substring(1); r.Flag &= ~LeftA; }
            while (s.EndsWith("*")) { s = s.Substring(0, s.Length - 1); r.Flag &= ~RightA; }
            if (s.Length == 0 || s == "^") { if ((r.Flag & (HostA | LeftA)) != 0 && s == "^") return null; r.Flag |= Empty; r.Flag &= ~(HostA | LeftA | RightA); if (r.Inc == null && r.To == null && r.Ix != e.Param && (r.Ix != e.Allow || types == (int)RType.Net)) return null; r.Pat = new byte[0]; return r; }
            if ((r.Flag & HostA) != 0 && (r.Flag & (RightA | Case)) == 0 && s.EndsWith("^") && IsHost(s, s.Length - 1)) { string h = Idn(s.Substring(0, s.Length - 1)); r.Flag = (r.Flag & ~HostA) | HostOnly; r.HostKey = Hash.Dom(h); return r; }
            if (s.Any(ch => ch > 127)) { if ((r.Flag & HostA) != 0) { int sl = s.IndexOfAny(new[] { '/', '^', '*' }); string h = sl < 0 ? s : s.Substring(0, sl); s = Idn(h) + (sl < 0 ? "" : s.Substring(sl)); } var sb = new StringBuilder(); foreach (byte b in Encoding.UTF8.GetBytes(s)) if (b < 128) sb.Append((char)b); else sb.Append('%').Append(b.ToString("x2")); s = sb.ToString(); }
            if (s.IndexOf('*') >= 0) { while (s.Contains("**")) s = s.Replace("**", "*"); r.Flag |= Wild; }
            r.Pat = Encoding.ASCII.GetBytes(s); if (r.Pat.Length > 4000) return null;
            r.Toks = PatToks(r.Pat, (r.Flag & (HostA | LeftA)) != 0, (r.Flag & RightA) != 0, (r.Flag & Case) != 0);
            // 너무 짧고 조건도 없는 무늬는 아무거나 막을 수 있어 버림
            if (r.Pat.Length < 3 && r.Inc == null && r.To == null) return null;
            return r;
        }
        static bool PlainHost(ref string s)
        {
            int sp = s.IndexOfAny(new[] { ' ', '\t' });
            if (sp > 0) { string ip = s.Substring(0, sp); if (ip != "0.0.0.0" && ip != "127.0.0.1" && ip != "::" && ip != "::1") return false; string h = s.Substring(sp).Trim(); int c = h.IndexOf('#'); if (c >= 0) h = h.Substring(0, c).Trim(); if (h.IndexOf('.') < 0 || !IsHost(h, h.Length)) return false; s = h; return true; }
            if (s.IndexOf('.') <= 0 || s[s.Length - 1] == '.' || !IsHost(s, s.Length)) return false;
            string tld = s.Substring(s.LastIndexOf('.') + 1); return tld.Length > 1 && tld.All(c => c >= 'a' && c <= 'z') && !new[] { "js", "css", "png", "gif", "jpg", "php", "html", "htm", "asp", "aspx", "cgi", "swf", "json", "xml", "txt" }.Contains(tld);
        }
        static bool IsHost(string s, int n) { if (n == 0 || s[0] == '.') return false; for (int i = 0; i < n; i++) { char c = s[i]; if (!((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '-' || c == '.' || c == '_' || c > 127)) return false; } return true; }
        static string Idn(string h) { if (h.All(c => c < 128)) return h; try { return new System.Globalization.IdnMapping().GetAscii(h); } catch { return h; } }
        static string Cut(string v) { if (v == null) return null; int c = v.LastIndexOf(':'); return c > 0 && c < v.Length - 1 && v.Skip(c + 1).All(x => char.IsDigit(x) || x == '-') ? v.Substring(0, c) : v; }
        static string AbpRes(string v) { v = v ?? ""; int c = v.IndexOf(':'); if (c >= 0) v = v.Substring(c + 1); switch (v) { case "blank-js": return "noopjs"; case "blank-css": return "noopcss"; case "blank-html": return "noopframe"; case "blank-text": return "nooptext"; case "blank-mp3": return "noopmp3-0.1s"; case "blank-mp4": return "noopmp4-1s"; default: return v.StartsWith("1x1") ? "1x1.gif" : v.StartsWith("2x2") ? "2x2.png" : v.StartsWith("3x2") || v.StartsWith("32x32") ? "32x32.png" : "nooptext"; } }
        static IEnumerable<string> SplitOpts(string s)
        {
            int st = 0; bool rx = false;
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i]; if (c == '\\') { i++; continue; }
                if (c == '/' && (rx || (i > 0 && (s[i - 1] == '=' || s[i - 1] == '|' || s[i - 1] == '~')))) { if (!rx) { int e = s.IndexOf('/', i + 1); if (e < 0) continue; rx = true; } else rx = false; continue; }
                if (c == ',' && !rx) { if (i > st) yield return s.Substring(st, i - st).Trim(); st = i + 1; }
            }
            if (st < s.Length) yield return s.Substring(st).Trim();
        }
        static bool Doms(string v, ref List<long> inc, ref List<long> exc)
        {
            if (string.IsNullOrEmpty(v)) return false; bool any = false, hadInc = false;
            foreach (var d0 in v.Split('|'))
            {
                string d = d0.Trim().ToLowerInvariant(); bool neg = d.StartsWith("~"); if (neg) d = d.Substring(1); if (d.Length == 0) continue;
                if (!neg) hadInc = true; if (d[0] == '/') continue;   // 정규식 도메인은 지원하지 않음
                (neg ? (exc ?? (exc = new List<long>())) : (inc ?? (inc = new List<long>()))).Add(DomKey(d)); any = true;
            }
            return any && !(hadInc && inc == null);
        }
        /// <summary>도메인 해시. google.* 은 개체 해시 (Req.Suffixes 와 같은 규칙)</summary>
        static long DomKey(string d) { d = d.TrimEnd('.'); if (d.EndsWith(".*")) return Hash.Dom(d); return Hash.Dom(Idn(d)); }
        static uint[] PatToks(byte[] p, bool left, bool right, bool cs)
        {
            var l = new List<uint>(); int st = -1; byte[] b = p; if (cs) { b = (byte[])p.Clone(); for (int i = 0; i < b.Length; i++) if (b[i] >= 'A' && b[i] <= 'Z') b[i] += 32; }
            for (int i = 0; i <= b.Length; i++)
            {
                if (i < b.Length && Req.IsTok(b[i])) { if (st < 0) st = i; continue; }
                if (st >= 0)
                {
                    bool a = st > 0 ? b[st - 1] != '*' : left, z = i < b.Length ? b[i] != '*' : right;
                    if (a && z && i - st >= 2) l.Add(Hash.Tok(b, st, i - st));
                    st = -1;
                }
            }
            return l.Count == 0 ? null : l.ToArray();
        }

        /// <summary>정규식에서 꼭 들어 있어야 하는 낱말: 양옆이 구분 글자인 글자 그대로의 조각만 (선택 · 반복 · 묶음은 건너뜀)</summary>
        internal static uint[] RxToks(string x)
        {
            var l = new List<uint>(); var run = new List<byte>(); int depth = 0; bool cls = false;
            void End() { if (run.Count > 0) { var t = PatToks(run.ToArray(), false, false, true); if (t != null) l.AddRange(t); } run.Clear(); }
            for (int i = 0; i < x.Length; i++)
            {
                char c = x[i];
                if (cls) { if (c == '\\') i++; else if (c == ']') cls = false; continue; }
                if (c == '[') { End(); cls = true; if (i + 1 < x.Length && x[i + 1] == '^') i++; if (i + 1 < x.Length && x[i + 1] == ']') i++; continue; }
                if (c == '(') { End(); depth++; continue; }
                if (c == ')') { End(); depth--; continue; }
                if (c == '|' && depth == 0) return null;
                if (depth > 0) { if (c == '\\') i++; continue; }
                if (c == '?' || c == '*' || c == '{') { if (run.Count > 0) run.RemoveAt(run.Count - 1); End(); if (c == '{') while (i < x.Length && x[i] != '}') i++; continue; }
                if (c == '+' || c == '.' || c == '^' || c == '$') { if (c == '+' && run.Count > 0) run.RemoveAt(run.Count - 1); End(); continue; }
                if (c == '\\') { if (++i >= x.Length) break; c = x[i]; if (char.IsLetterOrDigit(c)) { End(); continue; } }
                if (c > 127) { End(); continue; }
                run.Add((byte)c);
            }
            End(); return l.Count == 0 ? null : l.ToArray();
        }

        // ── 배열 · 색인 만들기 ──
        void Build(List<Raw> raws, Dictionary<uint, int> pop)
        {
            int n = raws.Count; RFlag = new int[n]; RPat = new int[n]; ROpt = new int[n]; RSrc = new int[n];
            var pool = new MemoryStream(); var o = new List<int>(); var dom = new List<long>(); var strs = new List<string>(); var sidx = new Dictionary<string, int>(); var seen = new Dictionary<string, int>();
            var by = new Dictionary<Index, List<int>>(); foreach (var ix in AllIx) by[ix] = new List<int>();
            for (int i = 0; i < n; i++)
            {
                var r = raws[i];
                if (r.Inc != null || r.Exc != null || r.To != null || r.ToX != null || r.Str != null)
                {
                    r.Flag |= Opt; ROpt[i] = o.Count; int off = dom.Count;
                    foreach (var l in new[] { r.Inc, r.Exc, r.To, r.ToX }) if (l != null) { l.Sort(); dom.AddRange(l); }
                    int si = -1; if (r.Str != null && !sidx.TryGetValue(r.Str, out si)) { si = strs.Count; strs.Add(r.Str); sidx[r.Str] = si; }
                    o.Add(off); o.Add(r.Inc?.Count ?? 0); o.Add(r.Exc?.Count ?? 0); o.Add(r.To?.Count ?? 0); o.Add(r.ToX?.Count ?? 0); o.Add(r.Str == null ? -1 : si);
                }
                if ((r.Flag & HostOnly) != 0) { RPat[i] = dom.Count; dom.Add(r.HostKey); }
                else { RPat[i] = (int)pool.Length; pool.WriteByte((byte)(r.Pat.Length & 255)); pool.WriteByte((byte)(r.Pat.Length >> 8)); pool.Write(r.Pat, 0, r.Pat.Length); }
                RFlag[i] = r.Flag; RSrc[i] = r.Src; by[r.Ix].Add(i);
            }
            Pool = pool.ToArray(); O = o.ToArray(); D = dom.ToArray(); S = strs.ToArray();
            foreach (var kv in by) BuildIx(kv.Key, kv.Value, raws, pop);
        }
        IEnumerable<Index> AllIx => new[] { Block, Important, Allow, Redir, RedirX, Param, ParamX, Hide };
        void BuildIx(Index ix, List<int> rules, List<Raw> raws, Dictionary<uint, int> pop)
        {
            var host = new List<int>(); var tok = new List<KeyValuePair<uint, int>>(); var loose = new List<int>(); var dk = new List<KeyValuePair<long, int>>();
            foreach (int i in rules)
            {
                var r = raws[i]; if ((r.Flag & HostOnly) != 0) { host.Add(i); continue; }
                uint best = 0; long bs = long.MaxValue;
                if (r.Toks != null) foreach (var t in r.Toks) { pop.TryGetValue(t, out int c); long sc = c + (Bad.Contains(t) ? 1000000 : 0); if (sc < bs) { bs = sc; best = t; } }
                if (r.Toks != null && (bs < 1000000 || (r.Inc == null && r.To == null))) tok.Add(new KeyValuePair<uint, int>(best, i));
                else if (r.Inc != null) foreach (var d in r.Inc) dk.Add(new KeyValuePair<long, int>(d, i));
                else if (r.To != null) foreach (var d in r.To) dk.Add(new KeyValuePair<long, int>(~d, i));
                else loose.Add(i);
            }
            ix.Loose = loose.ToArray();
            if (tok.Count > 0)
            {
                int m = 1; while (m < tok.Count) m <<= 1; ix.Mask = m - 1; ix.Start = new int[m + 1]; ix.Rule = new int[tok.Count]; ix.Tok = new uint[tok.Count];
                foreach (var t in tok) ix.Start[(t.Key & (uint)ix.Mask) + 1]++;
                for (int i = 0; i < m; i++) ix.Start[i + 1] += ix.Start[i];
                var at = (int[])ix.Start.Clone(); foreach (var t in tok) { int p = at[t.Key & (uint)ix.Mask]++; ix.Rule[p] = t.Value; ix.Tok[p] = t.Key; }
            }
            if (host.Count > 0)
            {
                int m = 1; while (m < host.Count * 2) m <<= 1; ix.HMask = m - 1; ix.HKey = new long[m]; ix.HRule = Enumerable.Repeat(-1, m).ToArray(); ix.HNext = new int[host.Count * 2];
                for (int i = 0; i < host.Count; i++) { long k = raws[host[i]].HostKey; int p = (int)(Mix(k) & (uint)ix.HMask); while (ix.HRule[p] >= 0 && ix.HKey[p] != k) p = (p + 1) & ix.HMask; ix.HNext[i * 2] = host[i]; ix.HNext[i * 2 + 1] = ix.HRule[p]; ix.HKey[p] = k; ix.HRule[p] = i; }
            }
            if (dk.Count > 0)
            {
                int m = 1; while (m < dk.Count * 2) m <<= 1; ix.DMask = m - 1; ix.DKey = new long[m]; ix.DHead = Enumerable.Repeat(-1, m).ToArray(); ix.DNext = new int[dk.Count]; ix.DRule = new int[dk.Count];
                for (int i = 0; i < dk.Count; i++) { long k = dk[i].Key; int p = (int)(Mix(k) & (uint)ix.DMask); while (ix.DHead[p] >= 0 && ix.DKey[p] != k) p = (p + 1) & ix.DMask; ix.DRule[i] = dk[i].Value; ix.DNext[i] = ix.DHead[p]; ix.DKey[p] = k; ix.DHead[p] = i; }
            }
        }

        // ── 꾸미기 규칙 ──
        static readonly string[] Marks = { "#@$?#", "#$?#", "#@$#", "#@%#", "#@?#", "#@#", "#$#", "#%#", "#?#", "##" };
        static int CosAt(string s, out int len, out string mark)
        {
            for (int i = s.IndexOf('#'); i >= 0 && i < s.Length - 1; i = s.IndexOf('#', i + 1))
            {
                foreach (var m in Marks) if (string.CompareOrdinal(s, i, m, 0, m.Length) == 0) { bool ok = true; for (int j = 0; j < i && ok; j++) { char c = s[j]; ok = char.IsLetterOrDigit(c) || c == '.' || c == '-' || c == ',' || c == '~' || c == '*' || c == '_' || c == ' ' || c > 127 || c == '[' || c == ']' || c == ':'; } if (!ok) break; len = m.Length; mark = m; return i; }
                if (i > 0 && (s[i - 1] == '/' || s[i - 1] == '?')) break;
            }
            len = 0; mark = null; return -1;
        }
        static void ParseCos(string doms, string mark, string body, bool trusted, Dictionary<string, int> sels, List<string> list, List<Cos> cos, List<int> generic, HashSet<string> gExc)
        {
            if (body.Length == 0 || body[0] == '^') return;   // HTML 필터(^)는 브라우저 밖에서 할 수 없음
            bool exc = mark.IndexOf('@') >= 0; byte kind = KHide; string sel = body;
            if (body.StartsWith("+js(") && body.EndsWith(")")) { kind = KJs; sel = body.Substring(4, body.Length - 5).Trim(); if (sel.Length == 0) { if (!exc) return; } if (!Scriptlets.Supported(sel, trusted)) { if (!exc) return; } }
            else if (mark.IndexOf('%') >= 0) { var a = AdgJs(body); if (a == null) return; kind = KJs; sel = a; if (!Scriptlets.Supported(sel, trusted)) return; }
            else if (mark.IndexOf('$') >= 0) { int b = body.LastIndexOf('{'); if (b <= 0 || !body.EndsWith("}")) return; string css = body.Substring(b + 1, body.Length - b - 2).Trim(); if (css.IndexOf("url(", StringComparison.OrdinalIgnoreCase) >= 0 || css.IndexOf('\\') >= 0) return; kind = KStyle; sel = body.Substring(0, b).Trim() + "\t" + css; if (Procedural(sel)) kind = KProc; if (kind == KProc) sel = body.Substring(0, b).Trim() + ":style(" + css + ")"; }
            else if (Procedural(body) || mark.IndexOf('?') >= 0 && HasOp(body))
            {
                int st = body.LastIndexOf(":style(", StringComparison.Ordinal);
                if (st > 0 && body.EndsWith(")") && !Procedural(body.Substring(0, st))) { string css = body.Substring(st + 7, body.Length - st - 8); if (css.IndexOf("url(", StringComparison.OrdinalIgnoreCase) >= 0 || css.IndexOf('\\') >= 0) return; kind = KStyle; sel = body.Substring(0, st) + "\t" + css; }
                else { kind = KProc; if (body.IndexOf("url(", StringComparison.OrdinalIgnoreCase) >= 0 && st >= 0) return; }
            }
            if (kind == KHide && (sel.IndexOf('{') >= 0 || sel.IndexOf('}') >= 0 || sel.IndexOf("/*", StringComparison.Ordinal) >= 0)) return;   // CSS 를 빠져나가는 선택자 막기
            int Id(string t) { if (!sels.TryGetValue(t, out int i)) { i = list.Count; list.Add(t); sels[t] = i; } return i; }
            var inc = new List<string>(); var ex = new List<string>(); bool skipped = false;
            foreach (var d0 in doms.Split(',')) { var d = d0.Trim().ToLowerInvariant(); if (d.Length == 0 || d == "*") continue; if (d[0] == '[' || d[0] == '/') { skipped = true; continue; } if (d[0] == '~') ex.Add(d.Substring(1)); else inc.Add(d); }
            if (skipped && inc.Count == 0) return;
            if (inc.Count == 0)
            {
                if (exc) { if (ex.Count == 0) gExc.Add(sel); return; }
                if (kind == KHide) generic.Add(Id(sel)); else if (ex.Count >= 0 && kind != KHide) cos.Add(new Cos { Dom = 0, Sel = Id(sel), Kind = kind });   // 모든 사이트에 쓰는 절차식 · 스크립트
                foreach (var d in ex) cos.Add(new Cos { Dom = DomKey(d), Sel = Id(sel), Kind = (byte)(kind | KExcept) });
                return;
            }
            foreach (var d in inc) cos.Add(new Cos { Dom = DomKey(d), Sel = Id(sel), Kind = (byte)(exc ? kind | KExcept : kind) });
            foreach (var d in ex) cos.Add(new Cos { Dom = DomKey(d), Sel = Id(sel), Kind = (byte)(kind | KExcept) });
        }
        static readonly string[] Ops = { ":has-text(", ":matches-path(", ":upward(", ":xpath(", ":style(", ":remove(", ":remove-attr(", ":remove-class(", ":matches-css(", ":matches-css-before(", ":matches-css-after(", ":matches-attr(", ":matches-media(", ":min-text-length(", ":others(", ":watch-attr(", ":-abp-contains(", ":-abp-has(", ":-abp-properties(", ":contains(", ":if(", ":if-not(", ":nth-ancestor(", ":matches-prop(", ":shadow(" };
        static bool Procedural(string s) { if (s.IndexOf(':') < 0) return false; foreach (var o in Ops) if (s.IndexOf(o, StringComparison.Ordinal) >= 0) return true; return s.EndsWith(":remove()"); }
        static bool HasOp(string s) => Procedural(s);
        /// <summary>AdGuard: //scriptlet('name', 'a', 'b') → name, a, b</summary>
        static string AdgJs(string b)
        {
            if (!b.StartsWith("//scriptlet(") || b.LastIndexOf(')') < 12) return null; b = b.Substring(12, b.LastIndexOf(')') - 12);
            var a = new List<string>(); int i = 0;
            while (i < b.Length) { while (i < b.Length && (b[i] == ' ' || b[i] == ',')) i++; if (i >= b.Length) break; char q = b[i]; if (q != '\'' && q != '"') return null; int e = i + 1; var sb = new StringBuilder(); while (e < b.Length && b[e] != q) { if (b[e] == '\\' && e + 1 < b.Length && b[e + 1] == q) e++; sb.Append(b[e]); e++; } a.Add(sb.ToString().Replace(",", "\\,")); i = e + 1; }
            if (a.Count == 0) return null; if (a[0].StartsWith("ubo-")) a[0] = a[0].Substring(4); if (a[0].EndsWith(".js")) a[0] = a[0].Substring(0, a[0].Length - 3); return string.Join(", ", a);
        }
        /// <summary>.class 또는 #id 하나로 시작하는 선택자의 열쇠 (".ad-box", "#banner > a" → "#banner"). 아니면 null</summary>
        internal static string SimpleKey(string s)
        {
            if (s.Length < 2 || (s[0] != '.' && s[0] != '#') || s.IndexOf(',') >= 0) return null;
            int i = 1; while (i < s.Length && (char.IsLetterOrDigit(s[i]) || s[i] == '-' || s[i] == '_')) i++;
            return i < 2 || (i < s.Length && s[i] == '\\') ? null : s.Substring(0, i);
        }

        // ═══ 꾸미기 묻기 ═══
        string Sel(int i) => Encoding.UTF8.GetString(SelPool, SelOff[i], SelOff[i + 1] - SelOff[i]);
        public HostCos ForHost(string host)
        {
            var h = new HostCos(); var keys = new long[25]; int n = Req.Suffixes(host, Psl.SiteStart(host), keys); keys[n++] = 0;
            var add = new List<KeyValuePair<int, byte>>(); var seen = new HashSet<int>(); var exc = new HashSet<int>();
            for (int i = 0; i < n; i++)
            {
                int p = Lower(CDom, keys[i]);
                for (; p < CDom.Length && CDom[p] == keys[i]; p++) if ((CKind[p] & KExcept) != 0) exc.Add(CSel[p]); else if (seen.Add(CSel[p])) add.Add(new KeyValuePair<int, byte>(CSel[p], CKind[p]));
            }
            bool noJs = false; foreach (int x in exc) { var t = Sel(x); if (t.Length == 0) noJs = true; h.Except.Add(t); }
            foreach (var a in add)
            {
                if (exc.Contains(a.Key)) continue; string t = Sel(a.Key);
                switch (a.Value) { case KHide: h.Hide.Add(t); break; case KProc: h.Proc.Add(t); break; case KStyle: h.Style.Add(t); break; case KJs: if (!noJs) h.Scriptlets.Add(t); break; }
            }
            return h;
        }
        static int Lower(long[] a, long k) { int lo = 0, hi = a.Length; while (lo < hi) { int m = (lo + hi) >> 1; if (a[m] < k) lo = m + 1; else hi = m; } return lo; }
        /// <summary>페이지에 있는 class(.x) · id(#x) 에 맞는 공통 숨김 선택자</summary>
        public void Generic(IEnumerable<string> keys, HashSet<string> except, List<string> to)
        {
            foreach (var k in keys)
            {
                long h = Hash.Str(k);
                for (int p = Lower(GKey, h); p < GKey.Length && GKey[p] == h; p++) { var t = Sel(GSel[p]); if (except == null || !except.Contains(t)) to.Add(t); }
            }
        }
        public void GenericComplex(HashSet<string> except, List<string> to) { foreach (int i in GComplex) { var t = Sel(i); if (except == null || !except.Contains(t)) to.Add(t); } }

        // ═══ 저장본 ═══
        const int Magic = 0x314E4846;   // FHN1
        public void Save(string path, string key)
        {
            string tmp = path + ".tmp";
            using (var f = new BinaryWriter(new BufferedStream(File.Create(tmp), 1 << 16), Encoding.UTF8))
            {
                f.Write(Magic); f.Write(3); f.Write(key); f.Write(CosRules); W(f, Lists); W(f, S);
                W(f, RFlag); W(f, RPat); W(f, ROpt); W(f, RSrc); W(f, O); W(f, D); W(f, Pool);
                foreach (var x in AllIx) { f.Write(x.Mask); W(f, x.Start); W(f, x.Rule); W(f, x.Tok); f.Write(x.HMask); W(f, x.HKey); W(f, x.HRule); W(f, x.HNext); W(f, x.Loose); f.Write(x.DMask); W(f, x.DKey); W(f, x.DHead); W(f, x.DNext); W(f, x.DRule); }
                W(f, SelPool); W(f, SelOff); W(f, CDom); W(f, CSel); W(f, CKind); W(f, GKey); W(f, GSel); W(f, GComplex); f.Write(Magic);
            }
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }
        /// <summary>저장본 읽기. 형식 · 열쇠가 다르거나 깨졌으면 null (다시 엮음)</summary>
        public static Engine Load(string path, string key)
        {
            try
            {
                if (!File.Exists(path)) return null;
                using (var f = new BinaryReader(new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 16), Encoding.UTF8))
                {
                    if (f.ReadInt32() != Magic || f.ReadInt32() != 3) return null; string k = f.ReadString(); if (key != null && k != key) return null;
                    var e = new Engine { Key = k, CosRules = f.ReadInt32(), Lists = Rs(f), S = Rs(f), RFlag = R<int>(f), RPat = R<int>(f), ROpt = R<int>(f), RSrc = R<int>(f), O = R<int>(f), D = R<long>(f), Pool = R<byte>(f) };
                    foreach (var x in e.AllIx) { x.Mask = f.ReadInt32(); x.Start = R<int>(f); x.Rule = R<int>(f); x.Tok = R<uint>(f); x.HMask = f.ReadInt32(); x.HKey = R<long>(f); x.HRule = R<int>(f); x.HNext = R<int>(f); x.Loose = R<int>(f); x.DMask = f.ReadInt32(); x.DKey = R<long>(f); x.DHead = R<int>(f); x.DNext = R<int>(f); x.DRule = R<int>(f); }
                    e.SelPool = R<byte>(f); e.SelOff = R<int>(f); e.CDom = R<long>(f); e.CSel = R<int>(f); e.CKind = R<byte>(f); e.GKey = R<long>(f); e.GSel = R<int>(f); e.GComplex = R<int>(f);
                    return f.ReadInt32() == Magic ? e : null;
                }
            }
            catch { return null; }
        }
        static void W(BinaryWriter f, Array a) { int sz = Buffer.ByteLength(a); f.Write(a.Length); var b = a as byte[]; if (b == null) { b = new byte[sz]; Buffer.BlockCopy(a, 0, b, 0, sz); } f.Write(b, 0, sz); }
        static void W(BinaryWriter f, string[] a) { f.Write(a.Length); foreach (var s in a) f.Write(s); }
        static string[] Rs(BinaryReader f) { var a = new string[Lim(f.ReadInt32())]; for (int i = 0; i < a.Length; i++) a[i] = f.ReadString(); return a; }
        static int Lim(int n) { if (n < 0 || n > 60000000) throw new InvalidDataException(); return n; }
        static T[] R<T>(BinaryReader f) where T : struct
        {
            var a = new T[Lim(f.ReadInt32())]; int sz = Buffer.ByteLength(a); var b = a as byte[] ?? new byte[sz]; int o = 0;
            while (o < sz) { int n = f.Read(b, o, sz - o); if (n <= 0) throw new EndOfStreamException(); o += n; }
            if (!ReferenceEquals(b, a)) Buffer.BlockCopy(b, 0, a, 0, sz); return a;
        }
        public string RuleSource(int rule, out int line) { line = RSrc[rule] & 0xFFFFFF; int l = RSrc[rule] >> 24; return l >= 0 && l < Lists.Length ? Lists[l] : ""; }
    }
}
