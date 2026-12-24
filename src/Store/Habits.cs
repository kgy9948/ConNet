// 추천이 배우는 것: 자주 찾는 말 · 자주 가는 곳. 방문 기록에서 배우고, 방문 기록과 같은 파일에 두고, 함께 지움. 이 PC 밖으로 나가지 않음
// 고르는 규칙과 배우지 않는 것은 Android 판 Habits.kt 와 같음 (시험 자료: tests/habits.tsv)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ConNet.Filter;

namespace ConNet
{
    /// <summary>배운 것 하나. Kind: w 찾은 말 · s 간 곳 · p 방문 기록의 페이지 · b 북마크</summary>
    public sealed class Habit
    {
        public char Kind; public string Key, Title = ""; public int Typed, OldN; public double Old, OldT; public readonly List<double> At = new List<double>();
        internal Habits.Hay H; internal string Shown;
        public int Count => At.Count + OldN;
        public double Last => At.Count > 0 ? At[At.Count - 1] : OldT;
        const int Keep = 16;
        /// <summary>쓴 때를 넣음. 10분 안에 다시 쓴 것은 한 번으로 셈</summary>
        public bool Use(double t)
        {
            int i = At.Count; while (i > 0 && At[i - 1] > t) i--; if (i > 0 && t - At[i - 1] < Habits.Gap || i < At.Count && At[i] - t < Habits.Gap) return false; At.Insert(i, t);
            while (At.Count > Keep) { double a = At[0]; At.RemoveAt(0); Old = Old * Habits.Fade(a - OldT) + 1; OldT = Math.Max(a, OldT); OldN++; } return true;
        }
        /// <summary>그 사이에 쓴 것을 없앰. 합쳐 둔 옛것은 가장 나중 때로 판단</summary>
        public bool Cut(double from, double to) { int n = Count; At.RemoveAll(t => t >= from && t <= to); if (OldN > 0 && OldT >= from && OldT <= to) { OldN = 0; Old = 0; OldT = 0; } Typed = Math.Min(Typed, Count); return Count != n; }
        public double Score(double now) { double s = OldN > 0 ? Old * Habits.Fade(now - OldT) : 0; foreach (var t in At) s += Habits.Fade(now - t); return s * (1 + Math.Min(1.0, Typed / (double)Math.Max(1, Count))); }
        public string AtText { get => string.Join(",", At.Select(t => t.ToString("0", System.Globalization.CultureInfo.InvariantCulture))); set { At.Clear(); foreach (var x in (value ?? "").Split(',')) if (double.TryParse(x, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var t)) At.Add(t); } }
        /// <summary>눈에 보이는 글: 말 그대로, 주소는 https:// 와 www. 없이</summary>
        public string Text => Shown ?? (Shown = Kind == 'w' ? Key : Habits.Bare(Key));
        public bool Root { get { int i = Key.IndexOf("://", StringComparison.Ordinal); return Kind != 'w' && i > 0 && Key.IndexOf('/', i + 3) == Key.Length - 1; } }
    }

    /// <summary>배운 것의 모음과 찾기. 화면도 파일도 모름: 바뀐 것은 Saved 로 알림</summary>
    public sealed class Habits
    {
        public const double Gap = 600000, Half = 21 * 86400000.0; public int MaxWords = 3000, MaxSites = 3000;
        public static double Fade(double age) => age <= 0 ? 1 : Math.Pow(0.5, age / Half);
        readonly Dictionary<string, Habit> _d = new Dictionary<string, Habit>(StringComparer.Ordinal); readonly HashSet<string> _no = new HashSet<string>(StringComparer.Ordinal); Dictionary<string, Habit> _pages; int _words, _sites;
        /// <summary>바뀐 것(없어졌으면 true) · 추천하지 않을 것이 바뀜</summary>
        public Action<Habit, bool> Saved; public Action<string, bool> Barred; public Func<IEnumerable<Habit>> LoadPages; public Action<Action> Batch = a => a(); public bool Words = true, Sites = true;
        static string Id(char k, string key) => (k == 'w' ? "w" : "s") + (k == 'w' ? key.ToLowerInvariant() : key);
        public IEnumerable<Habit> All { get { lock (_d) return _d.Values.ToList(); } }
        public Habit Get(char k, string key) { lock (_d) return _d.TryGetValue(Id(k, key), out var h) ? h : null; }

        // ── 배우기 ──
        public void Learn(string url, string title, bool typed, double t, IEnumerable<string> engines)
        {
            string q = Phrase(url, engines); lock (_d)
            {
                if (q != null) { if (Words && q.Length > 0 && !Secret(q) && !IsBarred('w', q)) Use('w', q, "", typed, t); return; }
                if (!Sites) return; string a = Address(url, out bool cut); if (a == null || IsBarred('s', a)) return; if (!cut) Use('s', a, title, typed, t); string root = RootOf(a); if (cut || root != a) Use('s', root, "", cut && typed, t);
            }
        }
        void Use(char k, string key, string title, bool typed, double t)
        {
            string id = Id(k, key); bool made = !_d.TryGetValue(id, out var h); if (made) { _d[id] = h = new Habit { Kind = k, Key = key }; if (k == 'w') _words++; else _sites++; } bool used = h.Use(t); if (typed && used) h.Typed++; string n = Name(title); if (n.Length > 0 && n != h.Title) { h.Title = n; h.H = null; used = true; }
            if (used) Saved?.Invoke(h, false); if (made && (k == 'w' ? _words > MaxWords * 1.05 : _sites > MaxSites * 1.05)) Trim(k, t);
        }
        void Trim(char k, double now) { int max = k == 'w' ? MaxWords : MaxSites; foreach (var h in _d.Values.Where(x => x.Kind == k).Select(x => (x, s: x.Score(now))).OrderByDescending(x => x.s).Skip(max).Select(x => x.x).ToList()) Gone(h); }
        void Gone(Habit h) { if (_d.Remove(Id(h.Kind, h.Key))) { if (h.Kind == 'w') _words--; else _sites--; Saved?.Invoke(h, true); } }
        static string Name(string t) { t = (t ?? "").Trim(); if (t.Length > 120) t = t.Substring(0, 120); return Secret(t) ? "" : t; }
        public void Title(string url, string title) { lock (_d) { string n = Name(title); if (n.Length == 0) return; if (_pages != null && _pages.TryGetValue(url, out var p)) { p.Title = n; p.H = null; } string a = Address(url, out bool cut); if (a != null && !cut && _d.TryGetValue(Id('s', a), out var h) && h.Title != n) { h.Title = n; h.H = null; Saved?.Invoke(h, false); } } }
        /// <summary>파일에서 읽은 것 · 되돌린 것</summary>
        public void Put(Habit h) { lock (_d) { string id = Id(h.Kind, h.Key); if (!_d.ContainsKey(id)) if (h.Kind == 'w') _words++; else _sites++; _d[id] = h; } }

        // ── 지우기 ──
        public void Remove(IEnumerable<Habit> l) { lock (_d) Batch(() => { foreach (var h in l.ToList()) if (h.Kind == 'w' || h.Kind == 's') { var m = Get(h.Kind, h.Key); if (m != null) Gone(m); } }); }
        /// <summary>지운 것을 되돌림. 그사이 다시 쓴 것은 합침</summary>
        public void Restore(IEnumerable<Habit> l) { lock (_d) Batch(() => { foreach (var h in l) { var x = Get(h.Kind, h.Key); if (x != null && x != h) foreach (var t in x.At) h.Use(t); Put(h); Saved?.Invoke(h, false); } }); }
        /// <summary>방문 기록 하나를 지웠을 때: 그 무렵 배운 것도 없앰. gone = 그 주소의 기록이 하나도 남지 않음</summary>
        public void Unlearn(string url, double t, bool gone, IEnumerable<string> engines)
        {
            lock (_d)
            {
                _pages?.Remove(url); string q = Phrase(url, engines); var l = new List<Habit>(); Habit h; if (q != null) { if ((h = Get('w', q)) != null) l.Add(h); } else { string a = Address(url, out bool cut); if (a != null) { if (!cut && (h = Get('s', a)) != null) l.Add(h); if ((cut || RootOf(a) != a) && (h = Get('s', RootOf(a))) != null) { if (h.Cut(t - Gap, t + Gap)) if (h.Count == 0) Gone(h); else Saved?.Invoke(h, false); } } }
                foreach (var x in l) { if (gone) { Gone(x); continue; } if (x.Cut(t - Gap, t + Gap)) if (x.Count == 0) Gone(x); else Saved?.Invoke(x, false); }
            }
        }
        /// <summary>그 사이에 배운 것을 지움. 방문 기록 지우기와 같은 때를 씀</summary>
        public void Clear(double from, double to) { lock (_d) { _pages = null; Batch(() => { foreach (var h in _d.Values.ToList()) if (h.Cut(from, to)) if (h.Count == 0) Gone(h); else Saved?.Invoke(h, false); }); } }
        public void ClearHost(string host) { lock (_d) { _pages = null; foreach (var h in _d.Values.Where(x => x.Kind == 's').ToList()) { string z = Urls.Host(h.Key); if (z == host || z.EndsWith("." + host)) Gone(h); } } }
        public void PagesChanged() { lock (_d) _pages = null; }
        public void PageSeen(Habit p) { lock (_d) if (_pages != null && Showable(p.Key)) _pages[p.Key] = p; }

        // ── 다시 추천하지 않기 ──
        /// <summary>w 말 · s 사이트 전체 · u 그 주소 하나</summary>
        static string Bar(char k, string key) => k == 'w' ? "w" + key.Trim().ToLowerInvariant() : k == 'u' ? "u" + key : "s" + Www(Urls.Host(key));
        public bool IsBarred(char k, string key) => _no.Count > 0 && (_no.Contains(Bar(k, key)) || k == 's' && _no.Contains(Bar('u', key)));
        public void SetBar(char k, string key, bool on) { lock (_d) { string b = Bar(k, key); if (b.Length < 2 || !(on ? _no.Add(b) : _no.Remove(b))) return; Barred?.Invoke(b, on); if (on) foreach (var h in _d.Values.Where(x => x.Kind == b[0] && Bar(x.Kind, x.Key) == b).ToList()) Gone(h); } }
        public void LoadBar(string b, bool save = false) { lock (_d) if (_no.Add(b) && save) Barred?.Invoke(b, true); }
        public void DropBar(string b) { lock (_d) if (_no.Remove(b)) Barred?.Invoke(b, false); }
        public List<string> Bars { get { lock (_d) return _no.OrderBy(x => x, StringComparer.CurrentCulture).ToList(); } }

        // ── 찾기 ──
        /// <summary>비교하기 좋게 미리 만든 글: 그대로 · 두벌식 자판 글자로 푼 것 · 첫소리만</summary>
        internal sealed class Hay { public string P, K, C, TP, TK, TC; public ulong M; }
        static Hay HayOf(Habit h) { if (h.H != null) return h.H; var y = new Hay(); y.P = h.Text.ToLowerInvariant(); y.K = Strokes(y.P); y.C = Initials(y.P); y.TP = (h.Title ?? "").ToLowerInvariant(); if (y.TP == y.P) y.TP = ""; y.TK = Strokes(y.TP); y.TC = Initials(y.TP); y.M = Mask(y.K) | Mask(y.TK); return h.H = y; }
        static ulong Mask(string s) { ulong m = 0; foreach (char c in s) m |= 1UL << (c >= 'a' && c <= 'z' ? c - 'a' : c >= '0' && c <= '9' ? 26 + c - '0' : 36 + c % 28); return m; }
        sealed class Tok { public string P, K; public bool Han, Ini; public ulong M; public Tok(string s) { P = s; K = Strokes(s); Han = s.Any(IsHan); Ini = s.All(c => c >= 'ㄱ' && c <= 'ㅎ'); M = Mask(K); } }
        static bool Edge(string s, int i) => i == 0 || !char.IsLetterOrDigit(s[i - 1]);
        /// <summary>s 안에서 t 의 자리: 2 맨 앞 · 1 낱말의 앞 · 0 가운데 · -1 없음</summary>
        static int Where(string s, string t) { int i = s.IndexOf(t, StringComparison.Ordinal); if (i < 0) return -1; if (i == 0) return 2; for (int k = i; k >= 0; k = s.IndexOf(t, k + 1, StringComparison.Ordinal)) if (Edge(s, k)) return 1; return 0; }
        static double One(Tok t, string p, string k, string c)
        {
            if (p.Length == 0) return 0; int w = Where(p, t.P); if (w > 0) return w == 2 ? 4 : 3; double r = w == 0 && (t.P.Length > 1 || t.Han) ? 1.2 : 0;
            if (t.Ini && c != null) { int z = Where(c, t.K); r = Math.Max(r, z == 2 ? 3 : z == 1 ? 2.4 : z == 0 && t.K.Length > 1 ? 1 : 0); }
            bool cross = !t.Han || ReferenceEquals(k, p); if (r < 2 && (t.Han || !ReferenceEquals(k, p)) && (!cross || t.K.Length > 2)) { int z = Where(k, t.K); r = Math.Max(r, z == 2 ? cross ? 1.8 : 3.2 : z == 1 ? cross ? 1.3 : 2.6 : 0); }
            return r;
        }
        /// <summary>얼마나 맞는지 (0 = 아님). 낱말이 모두 있어야 함</summary>
        static double Fit(Habit h, List<Tok> q, string whole, ulong m) { var y = HayOf(h); if ((y.M & m) != m) return 0; if (whole.Length > 0 && y.P.StartsWith(whole, StringComparison.Ordinal)) return 4.4; double s = 0; foreach (var t in q) { double a = Math.Max(One(t, y.P, y.K, y.C), 0.9 * One(t, y.TP, y.TK, y.TC)); if (a <= 0) return 0; s += a; } return s / q.Count; }
        static List<Tok> Toks(ref string q) { q = Lead(q.Trim().ToLowerInvariant()); return q.Split(new[] { ' ', '\u3000' }, StringSplitOptions.RemoveEmptyEntries).Take(6).Select(x => new Tok(x)).ToList(); }
        static string Lead(string q) { if (q.StartsWith("https://", StringComparison.Ordinal)) q = q.Substring(8); else if (q.StartsWith("http://", StringComparison.Ordinal)) q = q.Substring(7); return Www(q); }
        internal static string Www(string s) => s.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? s.Substring(4) : s;
        /// <summary>말과 곳을 함께, 맞는 정도 × 자주 · 요즘 쓴 정도 순. pages = 방문 기록의 다른 페이지도</summary>
        public List<Habit> Find(string q, int max, double now, bool pages = true, IEnumerable<Habit> more = null)
        {
            var w = Toks(ref q); if (w.Count == 0) return new List<Habit>(); ulong m = 0; foreach (var t in w) m |= t.M; string whole = q; var l = new List<(Habit h, double r)>();
            void Try(Habit h) { double f = Fit(h, w, whole, m); if (f > 0) l.Add((h, f * Math.Log(1.5 + h.Score(now)))); }
            lock (_d) { foreach (var h in _d.Values) if (h.Kind == 'w' ? Words : Sites) Try(h); if (pages) foreach (var h in Pages().Values) Try(h); } if (more != null) foreach (var h in more) Try(h);
            return Pick(l, max);
        }
        List<Habit> Pick(List<(Habit h, double r)> l, int max)
        {
            var o = new List<Habit>(); var seen = new HashSet<string>(StringComparer.Ordinal); int words = 0; var deep = new Dictionary<string, int>(StringComparer.Ordinal); foreach (var x in l) if (x.h.Kind == 's' && !x.h.Root) { string r = RootOf(x.h.Key); deep.TryGetValue(r, out int n); deep[r] = Math.Max(n, x.h.Count); }
            // 아래 페이지 하나 때문에만 알게 된 사이트는 그 페이지와 겹치므로 뺌
            foreach (var x in l.OrderByDescending(x => x.r).ThenBy(x => x.h.Key.Length)) { var h = x.h; if (IsBarred(h.Kind == 'w' ? 'w' : 's', h.Key)) continue; if (h.Kind == 's' && h.Title.Length == 0 && deep.TryGetValue(h.Key, out int c) && h.Count <= c * 1.3) continue; if (h.Kind == 'w') { if (words >= (max + 1) / 2 && l.Count > max) continue; words++; } if (!seen.Add(h.Kind == 'w' ? "w" + h.Key.ToLowerInvariant() : h.Key.TrimEnd('/'))) continue; o.Add(h); if (o.Count == max) break; } return o;
        }
        /// <summary>아무것도 치지 않았을 때: 가장 자주 쓰는 것</summary>
        public List<Habit> Top(int max, double now) { var l = new List<(Habit h, double r)>(); lock (_d) foreach (var h in _d.Values) if (h.Kind == 'w' ? Words && h.Count > 1 : Sites && (h.Count > 1 || h.Typed > 0)) l.Add((h, h.Score(now) * (h.Kind == 'w' || h.Title.Length > 0 ? 1 : 0.8))); return Pick(l, max); }
        /// <summary>치던 글을 이어 채울 가장 그럴듯한 것. 두 번 이상 썼거나 직접 친 곳만</summary>
        public Habit Best(string typed, double now)
        {
            if (string.IsNullOrWhiteSpace(typed) || typed.Length > 80 || char.IsWhiteSpace(typed[0])) return null; string all = typed.ToLowerInvariant(), site = Lead(all); bool path = site.IndexOf('/') >= 0, sch = all.StartsWith("http"); Habit b = null; double top = 0, same = 0;
            lock (_d) foreach (var h in _d.Values)
                {
                    bool w = h.Kind == 'w'; if (w ? !Words : !Sites || site.Length == 0 || !path && !h.Root) continue; string p = w ? all : site, y = HayOf(h).P; if (!y.StartsWith(p, StringComparison.Ordinal)) continue; if (y.Length == p.Length) { same = Math.Max(same, h.Score(now)); continue; }
                    if (h.Count < 2 && h.Typed == 0 || h.Text.Length != y.Length || !w && sch && all.IndexOf("://") > 0 && !h.Key.StartsWith(all.Substring(0, all.IndexOf("://") + 3))) continue; double s = h.Score(now) * (w ? 1 : 1.3); if (s > top || s == top && b != null && h.Key.Length < b.Key.Length) { top = s; b = h; }
                }
            return b == null || top < 0.15 || same * 2 >= top || IsBarred(b.Kind, b.Key) ? null : b;
        }
        /// <summary>친 글 뒤에 이어 붙일 나머지</summary>
        public static string Rest(Habit h, string typed) { int n = h.Kind == 'w' ? typed.Length : Lead(typed.ToLowerInvariant()).Length; return h.Text.Substring(Math.Min(n, h.Text.Length)); }
        Dictionary<string, Habit> Pages() { if (_pages == null) { _pages = new Dictionary<string, Habit>(StringComparer.Ordinal); if (LoadPages != null) foreach (var p in LoadPages()) if (Showable(p.Key)) _pages[p.Key] = p; } return _pages; }
        /// <summary>처음 칠 때 기다리지 않게 미리 만들어 둠</summary>
        public void Warm() { lock (_d) { foreach (var h in _d.Values) HayOf(h); foreach (var h in Pages().Values) HayOf(h); } }

        // ── 한글 ──
        const string Ls = "r R s e E f a q Q t T d w W c z x v g", Vs = "k o i O j p u P h hk ho hl y n nj np nl b m ml l", Ts = "_ r R rt s sw sg e f fr fa fq ft fx fv fg a q qt t T d w c z x v g", Js = "r R rt s sw sg e E f fr fa fq ft fx fv fg a q Q qt t T d w W c z x v g";
        static readonly string[] L = Ls.ToLowerInvariant().Split(' '), V = Vs.ToLowerInvariant().Split(' '), T = Ts.ToLowerInvariant().Replace("_", "").Split(' '), Jm = (Js + " " + Vs).ToLowerInvariant().Split(' ');
        static bool IsHan(char c) => c >= 0xAC00 && c <= 0xD7A3 || c >= 0x3131 && c <= 0x3163;
        /// <summary>한글을 두벌식 자판의 글자로 (네이버 → spdlqj). 조합하다 만 글자와 한/영을 잘못 둔 글도 이것으로 찾음</summary>
        public static string Strokes(string s)
        {
            int i = 0; while (i < s.Length && !IsHan(s[i])) i++; if (i == s.Length) return s; var b = new StringBuilder(s.Length * 3).Append(s, 0, i);
            for (; i < s.Length; i++) { char c = s[i]; if (c >= 0xAC00 && c <= 0xD7A3) { int x = c - 0xAC00; b.Append(L[x / 588]).Append(V[x / 28 % 21]).Append(T[x % 28]); } else if (c >= 0x3131 && c <= 0x3163) b.Append(Jm[c - 0x3131]); else b.Append(c); } return b.ToString();
        }
        /// <summary>글자마다 첫소리만 (네이버 지도 → sdq we). 한글이 없으면 null</summary>
        public static string Initials(string s) { if (!s.Any(IsHan)) return null; var b = new StringBuilder(s.Length); foreach (char c in s) if (c >= 0xAC00 && c <= 0xD7A3) b.Append(L[(c - 0xAC00) / 588]); else if (c >= 0x3131 && c <= 0x3163) b.Append(Jm[c - 0x3131]); else b.Append(c); return b.ToString(); }

        // ── 배우지 않는 것 ──
        static readonly Regex Mail = new Regex(@"[^\s@/]+@[^\s@/]+\.[^\s@/]{2,}", RegexOptions.Compiled), LongNo = new Regex(@"(?:\d[ \-.]?){12,}\d", RegexOptions.Compiled), Phone = new Regex(@"(?<!\d)01[016789][ \-.]?\d{3,4}[ \-.]?\d{4}(?!\d)", RegexOptions.Compiled), Resident = new Regex(@"(?<!\d)\d{6}\s*-\s*[1-8]", RegexOptions.Compiled), Code = new Regex(@"(?<!\d)\d{4,8}(?!\d)", RegexOptions.Compiled),
            CodeWord = new Regex(@"인증|보안\s*코드|일회용|비밀번호|비번|암호|password|passcode|\botp\b|\bpin\b|verification|security code|\bcode\b", RegexOptions.Compiled | RegexOptions.IgnoreCase), PathWord = new Regex(@"^(log-?in|log-?out|sign-?in|sign-?out|sign-?up|auth\w*|oauth\d?|sso|callback|reset\S*|verify\S*|verification|confirm\S*|activate\S*|token\S*|invite\S*|otp|2fa|password\S*|magic-?link)$", RegexOptions.Compiled | RegexOptions.IgnoreCase), Param = new Regex(@"tok|secret|passw|^pw|^key|apikey|api_key|sess|^sid$|auth|^code$|^otp|sig|ticket|jwt|nonce|credential|^e?mail", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        static bool Az(char c) => c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z'; static bool No(char c) => c >= '0' && c <= '9';
        static int Turns(string s) { int n = 0; for (int i = 1; i < s.Length; i++) if (No(s[i]) != No(s[i - 1])) n++; return n; }
        /// <summary>사람이 지은 이름이 아니라 만들어 낸 글자 (열쇠 · 토큰 · 해시)</summary>
        static bool Token(string s)
        {
            if (s.Length < 12 || s.Any(c => c > 126 || c <= 32)) return false; if (s.Length > 200) return true; string x = s.Replace("-", "").Replace("_", ""); bool d = x.Any(No), a = x.Any(Az); if (x.Length >= 13 && x.All(No)) return true; if (!d || !a) return false; if (x.Length >= 16 && x.All(c => No(c) || c >= 'a' && c <= 'f' || c >= 'A' && c <= 'F')) return true;
            int up = 0; for (int i = 1; i < x.Length; i++) if (char.IsUpper(x[i]) && char.IsLower(x[i - 1])) up++; if (x.Length >= 16 && up >= 4) return true; if (x.Length >= 20 && x.Any(char.IsUpper) && x.Any(char.IsLower) && Turns(x) >= 4) return true; foreach (var p in s.Split('-', '_', '.', '~')) if (p.Length >= 12 && p.Any(Az) && (Turns(p) >= 4 || p.Length >= 24 && p.Any(No))) return true; return false;
        }
        static bool LikePassword(string s) { if (s.Length < 8 || s.Any(c => c > 126 || c <= 32) || !s.Any(No) || !s.Any(Az)) return false; return s.IndexOfAny("!@#$%^&*?~=|\\<>{}[]".ToCharArray()) >= 0 || Turns(s) >= 4 || Token(s); }
        /// <summary>비밀번호 · 카드 · 주민등록번호 · 전화번호 · 메일 · 일회용 번호로 보이는 글</summary>
        public static bool Secret(string s)
        {
            if (s.Length == 0) return false; if (Mail.IsMatch(s) || LongNo.IsMatch(s) || Phone.IsMatch(s) || Resident.IsMatch(s)) return true; int d = 0; bool only = true; foreach (char c in s) if (char.IsDigit(c)) d++; else if (" -.+()/,:#*·".IndexOf(c) < 0) only = false; if (only && d >= 4) return true; if (d >= 4 && Code.IsMatch(s) && CodeWord.IsMatch(s)) return true;
            foreach (var w in s.Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries)) if (LikePassword(w)) return true; return false;
        }
        static string Un(string s) { try { return Uri.UnescapeDataString(s); } catch { return s; } }
        /// <summary>검색 결과 주소면 찾은 말, 아니면 null. 아주 길거나 읽을 수 없으면 ""</summary>
        public static string Phrase(string url, IEnumerable<string> engines)
        {
            if (!Urls.IsWeb(url)) return null; string host = Flat(Urls.Host(url)); int s = url.IndexOf('/', 8); if (s < 0) return null; string rest = url.Substring(s); int f = rest.IndexOf('#'); if (f >= 0) rest = rest.Substring(0, f); int qi = rest.IndexOf('?'); string path = qi < 0 ? rest : rest.Substring(0, qi);
            foreach (var e in engines)
            {
                int b = e.IndexOf('/', 8); if (b < 0) continue; string eh = Flat(Urls.Host(e)); if (eh != host && !(eh == "google.com" && host.StartsWith("google.") && host.Length < 14)) continue; string er = e.Substring(b); int at = er.IndexOf("%s", StringComparison.Ordinal), eq = er.IndexOf('?'); if (at < 0) continue; string got = null;
                if (eq < 0 || at < eq) { string pre = er.Substring(0, at); if (path.StartsWith(pre, StringComparison.Ordinal)) { got = path.Substring(pre.Length); int c = got.IndexOf('/'); if (c >= 0) got = got.Substring(0, c); } }
                else { if (path.TrimEnd('/') != er.Substring(0, eq).TrimEnd('/') || qi < 0) continue; int k0 = er.LastIndexOf('&', at); if (k0 < eq) k0 = eq; string key = er.Substring(k0 + 1, at - k0 - 1); foreach (var kv in rest.Substring(qi + 1).Split('&')) if (kv.StartsWith(key, StringComparison.Ordinal)) { got = kv.Substring(key.Length).Replace('+', ' '); break; } }
                if (got == null) continue; got = Regex.Replace(Un(got), @"\s+", " ").Trim(); return got.Length > 80 || got.IndexOf('\uFFFD') >= 0 ? "" : got;
            }
            return null;
        }
        static string Flat(string h) { h = Www(h); if (h.StartsWith("m.")) h = h.Substring(2); return h.Replace(".m.", "."); }
        /// <summary>배워도 되는 주소: ? 와 # 뒤를 버림. 그 뒤가 있어야 열리는 곳이나 길에 토큰 같은 것이 있으면 사이트까지만 (cut)</summary>
        public static string Address(string url, out bool cut)
        {
            cut = false; if (!Urls.IsWeb(url) || url.Length > 4000) return null; string u = Urls.Clean(url); int f = u.IndexOf('#'); if (f >= 0) u = u.Substring(0, f); int q = u.IndexOf('?'); if (q >= 0) { cut = q < u.Length - 1; u = u.Substring(0, q); } int a = u.IndexOf("://", StringComparison.Ordinal) + 3, s = u.IndexOf('/', a); string auth = s < 0 ? u.Substring(a) : u.Substring(a, s - a), path = s < 0 ? "/" : u.Substring(s); if (auth.Length == 0 || auth.IndexOf('@') >= 0 || Urls.Host(u).Length == 0) return null;
            string root = u.Substring(0, a).ToLowerInvariant() + auth.ToLowerInvariant(); if (!cut && path.Length > 1) cut = path.Length > 300 || path.IndexOf(';') >= 0 || path.Split('/').Select(Un).Any(x => PathWord.IsMatch(x) || Token(x) || Mail.IsMatch(x) || LongNo.IsMatch(x)); return root + (cut ? "/" : path);
        }
        static string RootOf(string a) => a.Substring(0, a.IndexOf('/', a.IndexOf("://", StringComparison.Ordinal) + 3) + 1);
        /// <summary>방문 기록의 이 주소를 추천에 보여도 되는지 (토큰 · 로그인 자료가 든 주소는 빼고)</summary>
        public static bool Showable(string url)
        {
            Address(url, out bool cut); if (!cut) return url.IndexOf('@') < 0 || !Mail.IsMatch(url); int q = url.IndexOf('?'); string p = q < 0 ? url : url.Substring(0, q); Address(p, out bool bad); if (bad || Mail.IsMatch(Un(url))) return false; if (q < 0) return true; string z = url.Substring(q + 1); int h = z.IndexOf('#'); if (h >= 0) z = z.Substring(0, h);
            foreach (var kv in z.Split('&')) { int e = kv.IndexOf('='); if (e < 0) continue; if (Param.IsMatch(kv.Substring(0, e)) || kv.Length - e > 60 && kv.IndexOf("%", StringComparison.Ordinal) < 0) return false; } return true;
        }
        /// <summary>https:// · www. · 맨 끝의 / 를 뺀 주소</summary>
        internal static string Bare(string url) { string s = Urls.Pretty(url); if (s.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) { s = s.Substring(7); if (s.EndsWith("/") && s.IndexOf('/') == s.Length - 1) s = s.Substring(0, s.Length - 1); } return Www(s); }
    }
}
