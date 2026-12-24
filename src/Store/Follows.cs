// 바뀐 곳: 따라가는 페이지(또는 그 한 부분)의 글을 이 PC 에만 남기고, 앞의 글과 견주어 새 줄 · 없어진 줄 · 달라진 숫자를 찾음 (형식은 FORMATS.md 6)
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Snap { public double T; public string Text; }
    public sealed class Follow
    {
        public string Id, Url, Title = "", Sel = "", Hint = "", Unit = "", Num = "", Err = "", Box = ""; public double M, Last, Seen; public int Every = 60; public bool Tell = true;
        public readonly List<Snap> Snaps = new List<Snap>(); public readonly List<(double t, double v)> Nums = new List<(double, double)>();
        /// <summary>아직 보지 않은 바뀐 곳이 있음</summary>
        public bool New => Snaps.Count > 1 && Snaps[Snaps.Count - 1].T > Seen;
        public Dictionary<string, object> Json() => MiniJson.O("id", Id, "m", M, "url", Url, "title", Title, "sel", Sel, "hint", Hint, "every", (double)Every, "tell", Tell, "snaps", J.List(Snaps.Select(s => (object)MiniJson.O("t", s.T, "text", s.Text))), "nums", J.List(Nums.Select(n => (object)new List<object> { n.t, n.v })), "unit", Unit, "num", Num, "last", Last, "seen", Seen, "err", Err, "box", Box);
        public static readonly int[] Steps = { 0, 15, 60, 360, 1440, 10080 };
        public static Follow Read(Dictionary<string, object> o)
        {
            string u = o.S("url"), id = o.S("id"); if (!Urls.IsWeb(u) || u.Length > 8000 || id.Length == 0 || id.Length > 24 || !id.All(char.IsLetterOrDigit)) return null; string C(string s, int n) => s.Length > n ? s.Substring(0, n) : s;
            var f = new Follow { Id = id, M = o.N("m"), Url = u, Title = C(o.S("title"), 300), Sel = C(o.S("sel"), 400), Hint = C(o.S("hint"), 80), Every = Steps.Contains((int)o.N("every", 60)) ? (int)o.N("every", 60) : 60, Tell = o.B("tell", true), Unit = C(o.S("unit"), 8), Num = C(o.S("num"), 300), Last = o.N("last"), Seen = o.N("seen"), Err = C(o.S("err"), 200), Box = C(o.S("box"), 24) };
            foreach (var s in o.Objs("snaps").Skip(Math.Max(0, o.L("snaps").Count - 12))) f.Snaps.Add(new Snap { T = s.N("t"), Text = C(s.S("text"), 200000) }); foreach (var n in o.L("nums").OfType<List<object>>()) if (n.Count == 2 && n[0] is double t && n[1] is double v) f.Nums.Add((t, v)); if (f.Nums.Count > 1000) f.Nums.RemoveRange(0, f.Nums.Count - 1000); return f;
        }
    }

    public sealed class Follows
    {
        readonly string _p; public readonly List<Follow> All = new List<Follow>(); readonly Dictionary<string, double> _gone = new Dictionary<string, double>(); public static event Action Changed;
        public Follows(string path) { _p = path; var d = Paths.ReadJson(path); foreach (var o in d.Objs("items")) { var f = Follow.Read(o); if (f != null && All.All(x => x.Id != f.Id)) All.Add(f); } foreach (var g in d.O("gone")) if (g.Value is double t) _gone[g.Key] = t; }
        public static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 8);
        public Follow Get(string id) => All.FirstOrDefault(f => f.Id == id);
        static string Bare(string u) { int h = u.IndexOf('#'); return h > 0 && !(h + 1 < u.Length && (u[h + 1] == '/' || u[h + 1] == '!')) ? u.Substring(0, h) : u; }
        public static bool Same(string a, string b) => Bare(a) == Bare(b);
        public List<Follow> For(string url) => All.Where(f => Same(f.Url, url)).ToList();
        public int NewCount => All.Count(f => f.New);
        public Follow Due(double now) => All.Where(f => f.Every > 0 && now - f.Last >= (f.Err.Length > 0 ? Math.Min(f.Every, 60) : f.Every) * 60000.0).OrderBy(f => f.Last).FirstOrDefault();
        public Follow Add(string url, string title, string sel, string text, string box = "")
        {
            var f = new Follow { Id = NewId(), Url = url, Title = title ?? "", Sel = sel ?? "", Every = Opts.Int("follow.every"), Tell = Opts.On("follow.tell"), Box = box ?? "" }; text = Diff.Clean(text); string one = text.Replace('\n', ' '); f.Hint = f.Sel.Length == 0 ? "" : one.Length > 80 ? one.Substring(0, 80) : one;
            f.M = f.Last = f.Seen = J.Now; f.Snaps.Add(new Snap { T = f.M, Text = text }); Count(f, text, f.M); All.Insert(0, f); Save(); return f;
        }
        /// <summary>그래프로 볼 숫자: 고른 것, 아니면 부분에 숫자가 하나뿐일 때 그것</summary>
        static void Count(Follow f, string text, double t)
        {
            var l = Diff.Numbers(text); Diff.Num n = null; if (f.Num.Length > 0) n = l.FirstOrDefault(x => x.Key == f.Num); else if (f.Sel.Length > 0 && l.Count == 1) n = l[0]; if (n == null) return;
            if (n.Unit.Length > 0) f.Unit = n.Unit; if (f.Nums.Count == 0 || f.Nums[f.Nums.Count - 1].v != n.Value) f.Nums.Add((t, n.Value)); if (f.Nums.Count > 1000) f.Nums.RemoveAt(0);
        }
        public void PickNum(Follow f, string key) { f.Num = key ?? ""; f.Nums.Clear(); f.Unit = ""; foreach (var s in f.Snaps) Count(f, s.Text, s.T); f.M = J.Now; Save(); }
        /// <summary>새로 읽은 글을 넣음. 달라졌으면 달라진 줄들을 돌려줌 (같으면 null)</summary>
        public List<Diff.Row> Put(Follow f, string raw, double now)
        {
            string text = Diff.Clean(raw); f.Last = now; f.Err = ""; string old = f.Snaps.Count > 0 ? f.Snaps[f.Snaps.Count - 1].Text : ""; if (text.Length == 0 || text == old) { Save(); return null; }
            var d = Diff.Compare(old, text); if (d.Count == 0) { Save(); return null; }   // 순서만 바뀐 것 등은 알리지 않음
            f.Snaps.Add(new Snap { T = now, Text = text }); if (f.Snaps.Count > 12) f.Snaps.RemoveAt(0); Count(f, text, now); f.M = now; Save(); return d;
        }
        /// <summary>따라가기 시작한 직후: 앞으로 견줄 때와 같은 방식(보이지 않는 탭)으로 읽은 글을 처음 글로 삼음. 창 너비에 따라 글이 다른 페이지가 있어서</summary>
        public void Rebase(Follow f, string raw, double now) { string text = Diff.Clean(raw); if (f.Snaps.Count != 1 || text.Length == 0) return; f.Snaps[0].Text = text; f.Snaps[0].T = f.Last = f.Seen = now; f.Err = ""; f.Nums.Clear(); Count(f, text, now); Save(); }
        public void Fail(Follow f, string why, double now) { f.Last = now; f.Err = why; Save(); }
        public void Remove(string id) { var f = Get(id); if (f == null) return; All.Remove(f); _gone[id] = J.Now; Save(); }
        public void Restore(Follow f, int at) { if (Get(f.Id) != null) return; f.M = J.Now; _gone.Remove(f.Id); All.Insert(Math.Max(0, Math.Min(All.Count, at)), f); Save(); }
        public Dictionary<string, object> Json() => MiniJson.O("v", 1, "kind", "connet-follow", "items", J.List(All.Select(f => (object)f.Json())), "gone", _gone.ToDictionary(x => x.Key, x => (object)x.Value));
        /// <summary>다른 기기 · 파일의 목록을 합침: 나중에 바뀐 것이 이김</summary>
        public int Merge(Dictionary<string, object> d)
        {
            int n = 0; foreach (var g in d.O("gone")) if (g.Value is double t && t <= J.Now + 60000) { var x = Get(g.Key); if (x != null && x.M < t) { All.Remove(x); n++; } if (!_gone.TryGetValue(g.Key, out var o) || o < t) _gone[g.Key] = t; }
            foreach (var o in d.Objs("items").Take(500)) { var f = Follow.Read(o); if (f == null || _gone.TryGetValue(f.Id, out var gt) && gt >= f.M) continue; if (Profile0 != null && Profile0.BoxOf(f.Box) == null) f.Box = ""; int i = All.FindIndex(x => x.Id == f.Id); if (i < 0) { All.Add(f); n++; } else if (All[i].M < f.M) { All[i] = f; n++; } }
            foreach (var k in _gone.Where(x => J.Now - x.Value > 180 * 86400000.0).Select(x => x.Key).ToList()) _gone.Remove(k); if (n > 0) Save(); return n;
        }
        public Profile Profile0;
        public void Save() { Paths.Write(_p, MiniJson.Write(Json())); Changed?.Invoke(); }
    }

    /// <summary>글 다듬기 · 견주기 · 숫자 찾기</summary>
    public static class Diff
    {
        static readonly Regex Ago = new Regex(@"^(방금( ?전)?|어제|오늘|조금 전|\d+\s*(초|분|시간|일|주일?|개월|달|년)\s*전|just now|yesterday|(about |an? |\d+\s*)(s|sec|second|m|min|minute|h|hr|hour|d|day|w|week|mo|month|y|yr|year)s?\.?\s+ago)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        static readonly Regex NumRx = new Regex(@"(?<![\d.,])\d{1,3}(?:,\d{3})+(?:\.\d+)?|\d+(?:\.\d+)?", RegexOptions.CultureInvariant); static readonly Regex Sp = new Regex(@"[\s\u00A0\u200B\u200C\u200D\uFEFF]+");
        /// <summary>줄마다 빈칸을 하나로. 빈 줄과 '3분 전' 처럼 때만 적힌 줄은 뺌</summary>
        public static string Clean(string s)
        {
            var sb = new StringBuilder(); int n = 0; foreach (var l0 in (s ?? "").Replace('\r', '\n').Split('\n')) { string l = Sp.Replace(l0, " ").Trim(); if (l.Length == 0 || Ago.IsMatch(l)) continue; if (l.Length > 2000) l = l.Substring(0, 2000); if (++n > 3000 || sb.Length + l.Length > 200000) break; if (sb.Length > 0) sb.Append('\n'); sb.Append(l); } return sb.ToString();
        }
        /// <summary>K: new(새 줄 B) · gone(없어진 줄 A) · num(숫자만 달라짐 A → B)</summary>
        public sealed class Row { public string K, A, B; }
        public static string Zero(string s) => NumRx.Replace(s, "0");
        public static List<Row> Compare(string old, string now)
        {
            var a = old.Length == 0 ? new string[0] : old.Split('\n'); var b = now.Length == 0 ? new string[0] : now.Split('\n'); int s = 0, ea = a.Length, eb = b.Length; while (s < ea && s < eb && a[s] == b[s]) s++; while (ea > s && eb > s && a[ea - 1] == b[eb - 1]) { ea--; eb--; }
            int n = ea - s, m = eb - s; var r = new List<Row>(); var gone = new List<string>(); var add = new List<string>();
            void Flush()
            {
                // 같은 자리에서 숫자만 다른 줄끼리 짝을 지음
                int k = 0; foreach (var g in gone) { int j = -1; string z = Zero(g); if (z != g || g.Any(char.IsDigit)) for (int i = k; i < add.Count; i++) if (Zero(add[i]) == z) { j = i; break; } if (j < 0) { r.Add(new Row { K = "gone", A = g }); continue; } for (; k < j; k++) r.Add(new Row { K = "new", B = add[k] }); r.Add(new Row { K = "num", A = g, B = add[j] }); k = j + 1; } for (; k < add.Count; k++) r.Add(new Row { K = "new", B = add[k] }); gone.Clear(); add.Clear();
            }
            var L = new ushort[n + 1, m + 1]; for (int i = n - 1; i >= 0; i--) for (int j = m - 1; j >= 0; j--) L[i, j] = a[s + i] == b[s + j] ? (ushort)(L[i + 1, j + 1] + 1) : Math.Max(L[i + 1, j], L[i, j + 1]);
            int x = 0, y = 0; while (x < n || y < m) { if (x < n && y < m && a[s + x] == b[s + y]) { Flush(); x++; y++; } else if (y >= m || x < n && L[x + 1, y] >= L[x, y + 1]) gone.Add(a[s + x++]); else add.Add(b[s + y++]); } Flush();
            // 자리만 옮긴 줄은 바뀐 것이 아님
            foreach (var g in r.Where(q => q.K == "gone").ToList()) { var w = r.FirstOrDefault(q => q.K == "new" && q.B == g.A); if (w != null) { r.Remove(g); r.Remove(w); } } return r;
        }
        public sealed class Num { public string Key, Text, Unit, Line; public double Value; }
        /// <summary>글 안의 숫자들. Key = 숫자를 0 으로 바꾼 줄 + 그 줄에서 몇 번째 (값이 달라져도 같은 숫자를 찾게)</summary>
        public static List<Num> Numbers(string text, int max = 200)
        {
            var l = new List<Num>(); foreach (var line in text.Split('\n')) { int i = 0; string z = null; foreach (Match m in NumRx.Matches(line)) { if (l.Count >= max) return l; if (!double.TryParse(m.Value.Replace(",", ""), NumberStyles.Float, CultureInfo.InvariantCulture, out var v)) continue; z = z ?? Zero(line); if (z.Length > 280) z = z.Substring(0, 280); bool neg = m.Index > 0 && (line[m.Index - 1] == '-' || line[m.Index - 1] == '\u2212') && (m.Index == 1 || line[m.Index - 2] == ' '); l.Add(new Num { Key = z + "|" + i++, Text = m.Value, Unit = UnitOf(line, m.Index, m.Index + m.Length), Line = line, Value = neg ? -v : v }); } } return l;
        }
        static string UnitOf(string s, int a, int b)
        {
            int e = b; if (e < s.Length && s[e] == ' ' && e + 1 < s.Length && "%°℃℉원개명건점".IndexOf(s[e + 1]) >= 0) e++; int q = e; while (e < s.Length && e - q < 6 && (char.IsLetter(s[e]) || "%°℃℉/".IndexOf(s[e]) >= 0)) e++; string u = s.Substring(q, e - q); if (u.Length > 0) return u; int p = a - 1; if (p >= 0 && s[p] == ' ') p--; return p >= 0 && char.GetUnicodeCategory(s[p]) == UnicodeCategory.CurrencySymbol ? s[p].ToString() : "";
        }
        static string Cut(string s, int n) => s.Length > n ? s.Substring(0, n).TrimEnd() + "…" : s;
        /// <summary>알림에 쓸 한 줄: 바뀐 것 자체</summary>
        public static string Say(List<Row> l)
        {
            var n = l.FirstOrDefault(r => r.K == "num"); if (n != null) { string more = l.Count > 1 ? "  " + I18n.F("외 {0}곳", l.Count - 1) : ""; var a = Numbers(n.A); var b = Numbers(n.B); int i = Enumerable.Range(0, Math.Min(a.Count, b.Count)).FirstOrDefault(k => a[k].Text != b[k].Text); if (i >= b.Count || n.B.Length <= b[i].Text.Length + b[i].Unit.Length + 1) return Cut(n.A, 40) + " → " + Cut(n.B, 40) + more; int at = NumRx.Matches(n.B)[i].Index; string pre = n.B.Substring(0, at); if (pre.Length > 30) pre = "…" + pre.Substring(pre.Length - 30); return pre + a[i].Text + " → " + Cut(n.B.Substring(at), 34) + more; }
            var w = l.FirstOrDefault(r => r.K == "new"); int c = l.Count(r => r.K == "new"), g = l.Count - c; if (w != null) return I18n.F("새 글: {0}", Cut(w.B, 60)) + (l.Count > 1 ? "  " + I18n.F("외 {0}곳", l.Count - 1) : ""); return I18n.F("없어짐: {0}", Cut(l[0].A, 60)) + (g > 1 ? "  " + I18n.F("외 {0}곳", g - 1) : "");
        }
    }
}
