// 주소 다루기: 빠른 나누기 · 공용 접미사(PSL)로 사이트 이름 얻기 · 주소 표시줄 입력 해석 · 추적 매개변수 떼기
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace ConNet.Filter
{
    public static class Psl
    {
        static HashSet<long> _rules, _wild, _exc;
        static readonly object Lock = new object();
        /// <summary>publicsuffix.org 목록 (MPL 2.0, 주석을 뺀 한 줄에 하나)</summary>
        public static void Load(TextReader r)
        {
            var a = new HashSet<long>(); var w = new HashSet<long>(); var x = new HashSet<long>(); string s;
            while ((s = r.ReadLine()) != null)
            {
                s = s.Trim(); if (s.Length == 0 || s.StartsWith("//")) continue;
                if (s[0] == '!') x.Add(H(s.Substring(1))); else if (s.StartsWith("*.")) w.Add(H(s.Substring(2))); else a.Add(H(s));
            }
            _rules = a; _wild = w; _exc = x;
        }
        static void Need()
        {
            if (_rules != null) return;
            lock (Lock) { if (_rules != null) return; using (var s = typeof(Psl).Assembly.GetManifestResourceStream("js/psl.txt")) Load(s == null ? (TextReader)new StringReader("com\nnet\norg\nkr\nco.kr\n") : new StreamReader(s, Encoding.UTF8)); }
        }
        static long H(string s)
        {
            if (s.Any(c => c > 127)) try { s = new System.Globalization.IdnMapping().GetAscii(s); } catch { }
            return Hash.Dom(s.ToLowerInvariant());
        }
        /// <summary>등록할 수 있는 도메인의 시작 위치 (news.a.co.kr → "a.co.kr" 의 위치). IP · 한 단어 · 접미사뿐이면 0.
        /// 규칙대로: 맞는 규칙 중 가장 긴 것이 접미사(없으면 마지막 마디), 예외(!) 규칙이 있으면 그것이 이김</summary>
        public static int SiteStart(string host)
        {
            Need();
            if (host.Length == 0 || host[0] == '[' || IsIp(host)) return 0;
            ulong h = Hash.Seed; int site = -1; bool sfx = true, parentWild = false;   // sfx: 바로 앞(오른쪽)까지가 접미사
            for (int i = host.Length - 1; i >= -1; i--)
            {
                if (i >= 0 && host[i] != '.') { h = Hash.Step(h, host[i]); continue; }
                long k = (long)h; int at = i + 1; bool first = host.IndexOf('.', at) < 0;
                if (_exc.Contains(k)) return at;
                bool rule = first || _rules.Contains(k) || parentWild;
                if (rule) { sfx = true; site = -1; } else { if (sfx) site = at; sfx = false; }
                parentWild = _wild.Contains(k);
                if (i >= 0) h = Hash.Step(h, '.');
            }
            return site < 0 ? 0 : site;
        }
        public static string Site(string host) { if (string.IsNullOrEmpty(host)) return ""; int p = SiteStart(host); return p <= 0 ? host : host.Substring(p); }
        public static bool IsIp(string h)
        {
            if (h.Length == 0) return false; if (h[0] == '[') return true;
            int d = 0; foreach (char c in h) if (c == '.') d++; else if (c < '0' || c > '9') return false;
            return d == 3;
        }
    }

    public static class Hash
    {
        public const ulong Seed = 14695981039346656037UL;
        public static ulong Step(ulong h, int c) => (h ^ (byte)c) * 1099511628211UL;
        /// <summary>도메인 해시: 오른쪽부터 (한 번 훑으면 모든 상위 도메인 해시가 나옴)</summary>
        public static long Dom(string s) { ulong h = Seed; for (int i = s.Length - 1; i >= 0; i--) h = Step(h, s[i]); return (long)h; }
        public static uint Tok(byte[] b, int s, int n) { uint h = 2166136261; for (int i = s; i < s + n; i++) h = (h ^ b[i]) * 16777619; return h; }
        public static long Str(string s) { ulong h = Seed; foreach (char c in s) { h = Step(h, c & 255); if (c > 255) h = Step(h, c >> 8); } return (long)h; }
    }

    public static class Urls
    {
        /// <summary>주소에서 호스트 (소문자, 포트 · 계정 빼고). 없으면 ""</summary>
        public static string Host(string url) { return HostSpan(url, out int s, out int e) ? url.Substring(s, e - s).ToLowerInvariant() : ""; }
        public static bool HostSpan(string u, out int s, out int e)
        {
            s = e = 0; if (u == null) return false;
            int p = u.IndexOf("://", StringComparison.Ordinal); if (p <= 0 || p > 24) return false;
            s = p + 3; e = u.Length;
            for (int i = s; i < u.Length; i++) { char c = u[i]; if (c == '/' || c == '?' || c == '#' || c == '\\') { e = i; break; } }
            if (e <= s) return false; int at = u.LastIndexOf('@', e - 1, e - s);   /* "http://" 까지만 친 때 */ if (at >= s) s = at + 1;
            if (s < e && u[s] == '[') { int b = u.IndexOf(']', s); if (b > 0 && b < e) e = b + 1; return e > s; }
            for (int i = e - 1; i >= s; i--) if (u[i] == ':') { e = i; break; }
            while (e > s && u[e - 1] == '.') e--;
            return e > s;
        }
        public static string Site(string url) => Psl.Site(Host(url));
        /// <summary>scheme://host:port</summary>
        public static string Origin(string url)
        {
            int p = (url ?? "").IndexOf("://", StringComparison.Ordinal); if (p <= 0) return "";
            int e = url.IndexOfAny(new[] { '/', '?', '#', '\\' }, p + 3); string o = e < 0 ? url : url.Substring(0, e);
            int at = o.LastIndexOf('@'); if (at > p) o = o.Substring(0, p + 3) + o.Substring(at + 1);
            return o.ToLowerInvariant();
        }
        public static bool IsWeb(string u) => u != null && (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase));
        /// <summary>내 컴퓨터 · 집 안 주소 (HTTPS 전용에서 빼 줌)</summary>
        public static bool IsLocal(string host)
        {
            if (string.IsNullOrEmpty(host)) return false;
            if (host == "localhost" || host.EndsWith(".localhost") || host.EndsWith(".local") || host.EndsWith(".test") || host == "[::1]") return true;
            if (!Psl.IsIp(host)) return host.IndexOf('.') < 0;
            if (host[0] == '[') return host.StartsWith("[fe80") || host.StartsWith("[fd") || host.StartsWith("[fc");
            var p = host.Split('.'); int a = int.Parse(p[0]), b = int.Parse(p[1]);
            return a == 127 || a == 10 || (a == 192 && b == 168) || (a == 172 && b >= 16 && b < 32) || (a == 169 && b == 254);
        }

        // ── 주소 표시줄 ──
        /// <summary>입력이 주소면 완전한 주소를, 검색어면 null</summary>
        /// <summary>전각 영문 · 숫자 · 기호와 전각 빈칸을 보통 글자로 (주소 칸에 친 글에만 씀)</summary>
        public static string Half(string s)
        {
            if (s == null || !s.Any(c => c == 0x3000 || c >= 0xFF01 && c <= 0xFF5E)) return s; var a = s.ToCharArray(); for (int i = 0; i < a.Length; i++) if (a[i] == 0x3000) a[i] = ' '; else if (a[i] >= 0xFF01 && a[i] <= 0xFF5E) a[i] = (char)(a[i] - 0xFEE0); return new string(a);
        }
        public static string FromInput(string s)
        {
            s = (s ?? "").Trim(); if (s.Length == 0) return null;
            string l = s.ToLowerInvariant(); if (l.StartsWith("connet://")) return "now://" + s.Substring(9); if (Own.Of(s) is string own) return own;
            if (l.StartsWith("now://") || l.StartsWith("view-source:") || l.StartsWith("about:blank") || l.StartsWith("data:text/") || l.StartsWith("chrome-extension://")) return s;
            if (l.StartsWith("file:///")) return s;
            if (l.StartsWith("javascript:")) return null;   // 붙여넣기 속임수 막기: 검색으로 보냄
            if (s.Length > 2 && char.IsLetter(s[0]) && s[1] == ':' && (s[2] == '\\' || s[2] == '/')) { try { return new Uri(s).AbsoluteUri; } catch { return null; } }
            int sc = s.IndexOf("://", StringComparison.Ordinal);
            if (sc > 0 && s.Take(sc).All(c => char.IsLetterOrDigit(c) || c == '+' || c == '-' || c == '.')) return s.IndexOf(' ') < 0 || sc < 6 ? s.Replace(" ", "%20") : null;
            if (s.IndexOfAny(new[] { ' ', '\t', '"' }) >= 0) return null;
            int end = s.IndexOfAny(new[] { '/', '?', '#' }); string hp = end < 0 ? s : s.Substring(0, end), host = hp;
            int at = hp.LastIndexOf('@'); if (at >= 0) return null;   // 메일 주소 · 속임수 계정 주소는 검색으로
            int port = -1; int co = hp.LastIndexOf(':');
            if (co > 0 && !hp.EndsWith("]")) { if (!int.TryParse(hp.Substring(co + 1), out port) || port < 1 || port > 65535) return null; host = hp.Substring(0, co); }
            if (host.Length == 0) return null;
            string lh = host.ToLowerInvariant();
            if (lh == "localhost" || lh.EndsWith(".localhost") || Psl.IsIp(lh)) { if (Psl.IsIp(lh) && lh[0] != '[' && lh.Split('.').Any(x => x.Length > 3 || int.Parse(x) > 255)) return null; return "http://" + s; }
            if (port > 0 && host.IndexOf('.') < 0) return host.All(c => char.IsLetterOrDigit(c) || c == '-') ? "http://" + s : null;
            if (host.IndexOf('.') <= 0 || host.EndsWith(".") && host.Count(c => c == '.') == 1) return null;
            if (host.Contains("..") || !host.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '.' || c == '_')) return null;
            string tld = host.TrimEnd('.').Substring(host.TrimEnd('.').LastIndexOf('.') + 1);
            if (tld.All(char.IsDigit) || (!IsTld(tld) && end < 0 && port < 0)) return null;   // 3.14 · file.txt 같은 것은 검색
            return "https://" + s;
        }
        static bool IsTld(string t)
        {
            if (t.Length < 2) return false;
            if (_tlds == null)
            {
                var h = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                try { using (var s = typeof(Psl).Assembly.GetManifestResourceStream("js/psl.txt")) if (s != null) using (var r = new StreamReader(s, Encoding.UTF8)) { string x; while ((x = r.ReadLine()) != null) { x = x.TrimStart('*', '.', '!'); h.Add(x.Substring(x.LastIndexOf('.') + 1)); } } } catch { }
                if (h.Count == 0) foreach (var x in "com net org kr io dev app co jp cn uk de fr gov edu info biz me tv".Split(' ')) h.Add(x);
                _tlds = h;
            }
            return _tlds.Contains(t) || t.StartsWith("xn--", StringComparison.OrdinalIgnoreCase);
        }
        static HashSet<string> _tlds;

        /// <summary>표시용: https:// 와 끝 / 를 감추고 한글 도메인 · 경로를 읽기 쉽게 (섞인 글자 도메인은 퓨니코드 그대로)</summary>
        public static string Pretty(string url, bool full = false)
        {
            if (string.IsNullOrEmpty(url)) return ""; if (url.StartsWith("now://", StringComparison.Ordinal)) return Own.Show(url);
            string s = url;
            if (HostSpan(url, out int a, out int b))
            {
                string h = url.Substring(a, b - a), u = SafeIdn(h);
                string tail = url.Substring(b); try { tail = SafeUnescape(tail); } catch { }
                s = url.Substring(0, a) + u + tail;
            }
            if (!full && s.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) s = s.Substring(8);
            if (!full && s.EndsWith("/") && s.IndexOf('/') == s.Length - 1) s = s.Substring(0, s.Length - 1);
            return s;
        }
        static string SafeUnescape(string t)
        {
            if (t.IndexOf('%') < 0) return t;
            string u = Uri.UnescapeDataString(t); var sb = new StringBuilder(u.Length);
            foreach (char c in u)
                if (c <= ' ' || c == '%' || c == '"' || c == '<' || c == '>' || (c >= 0x7F && c <= 0xA0) || (c >= 0x2000 && c <= 0x206F) || c == 0x3000 || c == 0xFEFF || c == 0xFFFD || char.IsSurrogate(c) || char.IsControl(c) || char.IsWhiteSpace(c)) foreach (byte x in Encoding.UTF8.GetBytes(new[] { char.IsSurrogate(c) || c == 0xFFFD ? '?' : c })) sb.Append('%').Append(x.ToString("X2"));
                else sb.Append(c);
            return u.Any(c => char.IsSurrogate(c) || c == 0xFFFD) ? t : sb.ToString();
        }
        /// <summary>퓨니코드 도메인: 한글만이거나 한 가지 글자 체계면 풀어 보이고, 섞였으면(가짜 도메인 의심) 그대로</summary>
        public static string SafeIdn(string host)
        {
            if (host.IndexOf("xn--", StringComparison.OrdinalIgnoreCase) < 0) return host;
            try
            {
                string u = new System.Globalization.IdnMapping().GetUnicode(host.ToLowerInvariant());
                foreach (var lab in u.Split('.')) if (!lab.All(c => c < 128) && !lab.All(c => (c >= 0xAC00 && c <= 0xD7A3) || (c >= '0' && c <= '9') || c == '-') && !lab.All(c => (c >= 0x3040 && c <= 0x30FF) || (c >= 0x4E00 && c <= 0x9FFF) || (c >= '0' && c <= '9') || c == '-')) return host;
                return u;
            }
            catch { return host; }
        }

        // ── 추적 매개변수 ──
        static readonly HashSet<string> Track = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "fbclid", "gclid", "gclsrc", "dclid", "gbraid", "wbraid", "msclkid", "yclid", "ysclid", "twclid", "ttclid", "igshid", "igsh", "mc_cid", "mc_eid", "mkt_tok", "_hsenc", "_hsmi", "__hssc", "__hstc", "__hsfp", "hsctatracking",
            "vero_id", "vero_conv", "oly_enc_id", "oly_anon_id", "wickedid", "rb_clickid", "s_cid", "_openstat", "ml_subscriber", "ml_subscriber_hash", "srsltid", "li_fat_id", "epik", "_branch_match_id", "_branch_referrer", "ga_source", "ga_medium", "ga_campaign", "ga_content", "ga_term", "n_media", "n_query", "n_rank", "n_ad_group", "n_ad", "n_keyword_id", "n_keyword", "n_campaign_type", "NaPm", "napm", "unicorn_click_id", "guce_referrer", "guce_referrer_sig", "sc_cid", "irclickid", "mibextid", "cvid_tracking", "kakao_from_ad"
        };
        /// <summary>utm_ · fbclid 같은 꼬리표를 뗀 주소. 바뀐 것이 없으면 같은 문자열</summary>
        public static string Clean(string url, Func<string, bool> also = null)
        {
            int q = url.IndexOf('?'); if (q < 0) return url;
            int h = url.IndexOf('#', q); string frag = h < 0 ? "" : url.Substring(h), qs = h < 0 ? url.Substring(q + 1) : url.Substring(q + 1, h - q - 1);
            var keep = new List<string>(); bool cut = false;
            foreach (var kv in qs.Split('&'))
            {
                int eq = kv.IndexOf('='); string k = eq < 0 ? kv : kv.Substring(0, eq);
                if (k.Length > 0 && (Track.Contains(k) || k.StartsWith("utm_", StringComparison.OrdinalIgnoreCase) || (also != null && also(k)))) cut = true; else keep.Add(kv);
            }
            return !cut ? url : url.Substring(0, q) + (keep.Count > 0 ? "?" + string.Join("&", keep) : "") + frag;
        }
    }
}
