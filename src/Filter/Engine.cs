// 차단 엔진: Adblock Plus / uBlock Origin 문법의 필터를 납작한 배열로 엮어 요청 하나를 몇 마이크로초에 판단
//  - 규칙마다 객체를 만들지 않음 → 20만 개가 몇 MB, 저장본(filters.bin)은 그대로 읽어 바로 씀
//  - 찾기: ||호스트^ 규칙은 호스트 해시, 나머지는 가장 드문 낱말(토큰) 해시, 낱말이 없으면 domain= 해시, 그래도 없으면 늘 확인
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace ConNet.Filter
{
    [Flags]
    public enum RType { None = 0, Document = 1, Frame = 2, Script = 4, Style = 8, Image = 16, Media = 32, Font = 64, Xhr = 128, Object = 256, Ping = 512, WebSocket = 1024, Other = 2048, Popup = 4096, Net = 0xFFE, All = 0x1FFF }

    /// <summary>요청 하나 (한 개를 만들어 되풀이해 씀 — 요청마다 새로 만들지 않게)</summary>
    public sealed class Req
    {
        public string Url; public byte[] B = new byte[2048]; public int N, HostS, HostE;
        public readonly long[] Host = new long[24], Src = new long[24]; public int HostN, SrcN;
        public readonly uint[] Tok = new uint[256]; public int TokN;
        public RType Type; public bool Third, Strict3; public string HostName = "", SrcHost = "";
        string _lastSrc; int _srcSite;

        /// <param name="srcHost">요청을 일으킨 문서의 호스트 (소문자)</param>
        public bool Set(string url, string srcHost, RType type)
        {
            Url = url; Type = type; TokN = 0; HostN = 0;
            if (!Urls.HostSpan(url, out HostS, out HostE)) return false;
            int n = Math.Min(url.Length, 8192); if (B.Length < n) B = new byte[n + 1024];
            for (int i = 0; i < n; i++) { char c = url[i]; B[i] = (byte)(c >= 'A' && c <= 'Z' ? c + 32 : c < 256 ? c : '?'); }
            N = n; if (HostE > n) return false;
            int st = -1;
            for (int i = 0; i <= n; i++)
            {
                bool t = i < n && IsTok(B[i]);
                if (t) { if (st < 0) st = i; }
                else if (st >= 0) { if (i - st >= 2 && TokN < Tok.Length) { uint h = Hash.Tok(B, st, i - st); bool dup = false; for (int j = 0; j < TokN && !dup; j++) dup = Tok[j] == h; if (!dup) Tok[TokN++] = h; } st = -1; }
            }
            HostName = LowerHost(url, HostS, HostE);
            int site = Psl.SiteStart(HostName); HostN = Suffixes(HostName, site, Host);
            srcHost = srcHost ?? "";
            if (!ReferenceEquals(_lastSrc, srcHost) && _lastSrc != srcHost) { _srcSite = Psl.SiteStart(srcHost); SrcN = Suffixes(srcHost, _srcSite, Src); _lastSrc = srcHost; }
            SrcHost = srcHost;
            Third = srcHost.Length > 0 && !SameTail(HostName, site, srcHost, _srcSite); Strict3 = srcHost.Length > 0 && HostName != srcHost;
            return true;
        }
        static string LowerHost(string u, int s, int e) { for (int i = s; i < e; i++) if (u[i] >= 'A' && u[i] <= 'Z') return u.Substring(s, e - s).ToLowerInvariant(); return u.Substring(s, e - s); }
        static bool SameTail(string a, int i, string b, int j) => a.Length - i == b.Length - j && string.CompareOrdinal(a, i, b, j, a.Length - i) == 0;
        /// <summary>모든 상위 도메인 해시 + google.* 같은 개체(entity) 해시. 짧은 것부터</summary>
        public static int Suffixes(string host, int site, long[] to)
        {
            int n = 0; ulong h = Hash.Seed;
            if (Psl.IsIp(host)) { to[0] = Hash.Dom(host); return host.Length > 0 ? 1 : 0; }
            for (int i = host.Length - 1; i >= -1 && n < to.Length - 6; i--)
            {
                if (i >= 0 && host[i] != '.') { h = Hash.Step(h, host[i]); continue; }
                to[n++] = (long)h; if (i >= 0) h = Hash.Step(h, '.');
            }
            int dot = host.IndexOf('.', site);
            if (dot > 0)
            {
                ulong x = Hash.Step(Hash.Step(Hash.Seed, '*'), '.');
                for (int i = dot - 1; i >= -1 && n < to.Length; i--) { if (i >= 0 && host[i] != '.') { x = Hash.Step(x, host[i]); continue; } to[n++] = (long)x; if (i >= 0) x = Hash.Step(x, '.'); }
            }
            return n;
        }
        internal static bool IsTok(byte c) => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9');
    }

    public struct Hit { public bool Block; public int Rule, Allow; public string Redirect; }

    /// <summary>꾸미기(숨기기) 결과: 이 호스트에만 해당하는 것</summary>
    public sealed class HostCos
    {
        public readonly List<string> Hide = new List<string>(), Proc = new List<string>(), Style = new List<string>(), Scriptlets = new List<string>();
        public readonly HashSet<string> Except = new HashSet<string>();
    }

    public sealed partial class Engine
    {
        // 규칙 깃발 (아래 13비트 = 종류)
        internal const int F3 = 1 << 13, F1 = 1 << 14, Case = 1 << 15, HostA = 1 << 16, LeftA = 1 << 17, RightA = 1 << 18, Rx = 1 << 19, Opt = 1 << 20, HostOnly = 1 << 21, Wild = 1 << 22, Strict = 1 << 23, Empty = 1 << 24;
        // 규칙 표
        internal int[] RFlag = new int[0], RPat = new int[0], ROpt = new int[0], RSrc = new int[0]; internal byte[] Pool = new byte[0];
        // 옵션: Dom[off..] = 포함 도메인, 제외 도메인, 대상 포함, 대상 제외 (O 에 개수), 글자(Redirect · removeparam) 번호
        internal int[] O = new int[0]; internal long[] D = new long[0]; internal string[] S = new string[0];
        internal readonly Index Block = new Index(), Important = new Index(), Allow = new Index(), Redir = new Index(), RedirX = new Index(), Param = new Index(), ParamX = new Index(), Hide = new Index();
        readonly Dictionary<int, Regex> _rx = new Dictionary<int, Regex>();
        public int NetRules => RFlag.Length; public int CosRules; public string[] Lists = new string[0]; public string Key = "";

        /// <summary>낱말 · 호스트 · 출처 도메인 색인 (CSR 배열)</summary>
        internal sealed class Index
        {
            public int Mask; public int[] Start = new int[2], Rule = new int[0]; public uint[] Tok = new uint[0];
            public int HMask = 0; public long[] HKey = new long[1]; public int[] HRule = new int[] { -1 }, HNext = new int[0]; // HRule: 첫 규칙(+연결)
            public int[] Loose = new int[0];
            public int DMask = 0; public long[] DKey = new long[1]; public int[] DHead = new int[] { -1 }; public int[] DNext = new int[0], DRule = new int[0];
        }

        // ═══ 판단 ═══
        public Hit Check(Req q)
        {
            var h = new Hit { Rule = -1, Allow = -1 };
            int r = Find(Important, q); if (r >= 0) { h.Block = true; h.Rule = r; h.Redirect = RedirectFor(q, r); return h; }
            r = Find(Block, q); if (r < 0) return h;
            h.Rule = r; h.Allow = Find(Allow, q); h.Block = h.Allow < 0;
            if (h.Block) h.Redirect = RedirectFor(q, r);
            return h;
        }
        string RedirectFor(Req q, int rule)
        {
            string s = OptStr(rule); if (s != null) return s;
            int r = Find(Redir, q); if (r < 0) return null;
            return Find(RedirX, q) >= 0 ? null : OptStr(r);
        }
        string OptStr(int r) { if ((RFlag[r] & Opt) == 0) return null; int s = O[ROpt[r] + 5]; return s < 0 ? null : S[s]; }
        /// <summary>이 문서에서 숨기기를 끄는 예외: 1 = 전부(elemhide), 2 = 공통(generichide), 4 = 사이트 전용(specifichide), 8 = 페이지 전체 허용(document)</summary>
        public int PageFlags(Req q)
        {
            int f = 0; EachHit(Hide, q, r => { int s = O[ROpt[r] + 5]; if (s >= 0) f |= S[s][0] - '0'; });
            return f;
        }
        /// <summary>removeparam 필터로 떼어 낼 매개변수 (이름 또는 /정규식/). 없으면 null</summary>
        public List<string> Params(Req q)
        {
            List<string> l = null; EachHit(Param, q, r => { var s = OptStr(r) ?? ""; (l ?? (l = new List<string>())).Add(s); });
            if (l != null) { var x = new HashSet<string>(); EachHit(ParamX, q, r => x.Add(OptStr(r) ?? "")); if (x.Contains("")) return null; l.RemoveAll(x.Contains); }
            return l == null || l.Count == 0 ? null : l;
        }

        int Find(Index ix, Req q) { int f = -1; Scan(ix, q, null, ref f); return f; }
        void EachHit(Index ix, Req q, Action<int> a) { int f = -1; Scan(ix, q, a, ref f); }
        void Scan(Index ix, Req q, Action<int> each, ref int found)
        {
            // 1) ||호스트^
            if (ix.HNext.Length > 0)
                for (int i = 0; i < q.HostN; i++)
                {
                    long k = q.Host[i]; int p = (int)(Mix(k) & (uint)ix.HMask);
                    while (ix.HRule[p] >= 0) { if (ix.HKey[p] == k) { for (int e = ix.HRule[p]; e >= 0; e = ix.HNext[e * 2 + 1]) { int r = ix.HNext[e * 2]; if (Opts(r, q)) { found = r; if (each == null) return; each(r); } } break; } p = (p + 1) & ix.HMask; }
                }
            // 2) 낱말
            if (ix.Rule.Length > 0)
                for (int i = 0; i < q.TokN; i++)
                {
                    uint t = q.Tok[i]; int b = (int)(t & (uint)ix.Mask), e = ix.Start[b + 1];
                    for (int j = ix.Start[b]; j < e; j++) if (ix.Tok[j] == t) { int r = ix.Rule[j]; if (Opts(r, q) && Pattern(r, q)) { found = r; if (each == null) return; each(r); } }
                }
            // 3) 낱말이 없고 domain= · to= 가 있는 규칙 (to= 열쇠는 뒤집어 넣음)
            if (ix.DNext.Length > 0)
                for (int i = 0; i < q.SrcN + q.HostN; i++)
                {
                    long k = i < q.SrcN ? q.Src[i] : ~q.Host[i - q.SrcN]; int p = (int)(Mix(k) & (uint)ix.DMask);
                    while (ix.DHead[p] >= 0) { if (ix.DKey[p] == k) { for (int e = ix.DHead[p]; e >= 0; e = ix.DNext[e]) { int r = ix.DRule[e]; if (Opts(r, q) && Pattern(r, q)) { found = r; if (each == null) return; each(r); } } break; } p = (p + 1) & ix.DMask; }
                }
            // 4) 나머지
            foreach (int r in ix.Loose) if (Opts(r, q) && Pattern(r, q)) { found = r; if (each == null) return; each(r); }
        }
        internal static uint Mix(long k) { ulong x = (ulong)k; x ^= x >> 32; return (uint)(x * 0x9E3779B1) ^ (uint)(x >> 15); }

        bool Opts(int r, Req q)
        {
            int f = RFlag[r];
            if ((f & (int)q.Type) == 0) return false;
            if ((f & (F3 | F1)) != 0) { bool third = (f & Strict) != 0 ? q.Strict3 : q.Third; if ((f & F3) != 0 ? !third : third) return false; }
            if ((f & Opt) == 0) return true;
            int o = ROpt[r], d = O[o], ni = O[o + 1], nx = O[o + 2], ti = O[o + 3], tx = O[o + 4];
            if (nx > 0 && Any(d + ni, nx, q.Src, q.SrcN)) return false;
            if (ni > 0 && !Any(d, ni, q.Src, q.SrcN)) return false;
            if (tx > 0 && Any(d + ni + nx + ti, tx, q.Host, q.HostN)) return false;
            if (ti > 0 && !Any(d + ni + nx, ti, q.Host, q.HostN)) return false;
            return true;
        }
        bool Any(int off, int n, long[] set, int m)
        {
            if (n > 16) { for (int j = 0; j < m; j++) if (Array.BinarySearch(D, off, n, set[j]) >= 0) return true; return false; }   // 긴 목록은 정렬돼 있음
            for (int i = off; i < off + n; i++) { long k = D[i]; for (int j = 0; j < m; j++) if (set[j] == k) return true; }
            return false;
        }

        // ═══ 무늬 맞추기 ═══
        internal static bool IsSep(byte c) => !((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || c == '_' || c == '-' || c == '.' || c == '%');
        bool Pattern(int r, Req q)
        {
            int f = RFlag[r]; if ((f & (HostOnly | Empty)) != 0) return (f & Empty) != 0 || HostEq(r, q);
            int p = RPat[r], n = Pool[p] | (Pool[p + 1] << 8); p += 2;
            if ((f & Rx) != 0) return RxMatch(r, p, n, q, (f & Case) != 0);
            byte[] u = q.B;
            if ((f & Case) != 0) { u = new byte[q.N]; for (int i = 0; i < q.N; i++) { char c = q.Url[i]; u[i] = (byte)(c < 256 ? c : '?'); } }
            bool right = (f & RightA) != 0;
            if ((f & HostA) != 0)
            {
                for (int i = q.HostS; i < q.HostE; i++)
                    if ((i == q.HostS || u[i - 1] == '.') && At(u, q.N, i, p, n, right)) return true;
                return false;
            }
            if ((f & LeftA) != 0) return At(u, q.N, 0, p, n, right);
            if ((f & Wild) == 0 && !right) return Search(u, q.N, 0, p, n) >= 0;
            for (int i = 0; i < q.N; i++) { i = NextFirst(u, q.N, i, p, n); if (i < 0) return false; if (At(u, q.N, i, p, n, right)) return true; }
            return false;
        }
        int NextFirst(byte[] u, int un, int i, int p, int n)
        {
            byte c = Pool[p]; if (c == '^') { for (; i < un; i++) if (IsSep(u[i])) return i; return -1; }
            for (; i < un; i++) if (u[i] == c) return i; return -1;
        }
        bool HostEq(int r, Req q) { long k = D[RPat[r]]; for (int i = 0; i < q.HostN; i++) if (q.Host[i] == k) return true; return false; }
        /// <summary>무늬 [p, p+n) 가 u 의 i 에서 시작해 맞는가 (* = 아무 글자, ^ = 구분 글자 또는 끝)</summary>
        bool At(byte[] u, int un, int i, int p, int n, bool right)
        {
            int e = p + n;
            while (true)
            {
                int s = p; while (p < e && Pool[p] != '*') p++;
                // 조각 [s,p) 를 i 에 맞춤
                int k = Lit(u, un, i, s, p - s); if (k < 0) return false; i = k;
                if (p >= e) return !right || i >= un;
                // * 다음 조각들: 가장 왼쪽에서 찾기, 마지막 조각은 오른쪽 고정이면 끝에 맞춤
                while (true)
                {
                    p++; s = p; while (p < e && Pool[p] != '*') p++;
                    int m = p - s;
                    if (p >= e)
                    {
                        if (m == 0) return true;
                        if (right) { for (int j = i; j <= un; j++) { int z = Lit(u, un, j, s, m); if (z >= un) return true; } return false; }
                        return SearchFrom(u, un, i, s, m) >= 0;
                    }
                    if (m == 0) continue;
                    int w = SearchFrom(u, un, i, s, m); if (w < 0) return false; i = w;
                }
            }
        }
        /// <summary>글자 조각이 i 에서 맞으면 끝 위치, 아니면 -1</summary>
        int Lit(byte[] u, int un, int i, int s, int m)
        {
            for (int e = s + m; s < e; s++)
            {
                byte c = Pool[s];
                if (c == '^') { if (i >= un) { if (s == e - 1) return un; return -1; } if (!IsSep(u[i])) return -1; i++; }
                else { if (i >= un || u[i] != c) return -1; i++; }
            }
            return i;
        }
        int SearchFrom(byte[] u, int un, int i, int s, int m) { for (; i <= un; i++) { int z = Lit(u, un, i, s, m); if (z >= 0) return z; } return -1; }
        int Search(byte[] u, int un, int i, int s, int m)
        {
            byte c = Pool[s]; if (c == '^') return SearchFrom(u, un, i, s, m);
            int last = un - m + (Pool[s + m - 1] == '^' ? 1 : 0);
            for (; i <= last; i++) if (u[i] == c && Lit(u, un, i, s, m) >= 0) return i;
            return -1;
        }
        bool RxMatch(int r, int p, int n, Req q, bool cs)
        {
            Regex x; lock (_rx) if (!_rx.TryGetValue(r, out x)) { try { x = new Regex(Encoding.UTF8.GetString(Pool, p, n), RegexOptions.CultureInvariant | (cs ? 0 : RegexOptions.IgnoreCase), TimeSpan.FromMilliseconds(25)); } catch { x = null; } _rx[r] = x; }
            if (x == null) return false;
            try { return x.IsMatch(q.Url.Length > 4096 ? q.Url.Substring(0, 4096) : q.Url); } catch (RegexMatchTimeoutException) { lock (_rx) _rx[r] = null; return false; }   // 너무 느린 정규식은 이번 실행 동안 끔
        }
    }
}
