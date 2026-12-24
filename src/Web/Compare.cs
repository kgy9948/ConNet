// 나란히 비교: 나란히 놓은 두 페이지의 글을 짝짓고, 다른 낱말 · 숫자 · 한쪽에만 있는 글을 표시. 표는 줄의 이름으로 맞춤. 아무것도 저장하지 않음
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    /// <summary>두 글 덩어리 목록의 짝짓기와 낱말 견주기 (화면과 상관없는 계산)</summary>
    public static class Twin
    {
        static readonly Regex Tok = new Regex(@"\d[\d,.]*\d|\d|[\p{L}\p{M}]+|[^\s]", RegexOptions.CultureInvariant);
        public sealed class Pair { public int A = -1, B = -1; public List<int[]> Ra, Rb; }
        /// <summary>가장 긴 공통 차례. 앞뒤의 같은 부분은 미리 뺌</summary>
        static List<(int a, int b)> Lcs(IList<string> x, IList<string> y)
        {
            var r = new List<(int, int)>(); int s = 0, n = x.Count, m = y.Count; while (s < n && s < m && x[s] == y[s]) r.Add((s, s++)); var end = new List<(int, int)>(); while (n > s && m > s && x[n - 1] == y[m - 1]) end.Add((--n, --m)); int p = n - s, q = m - s; if (p > 0 && q > 0 && (long)p * q <= 16000000) { var L = new ushort[p + 1, q + 1]; for (int i = p - 1; i >= 0; i--) for (int j = q - 1; j >= 0; j--) L[i, j] = x[s + i] == y[s + j] ? (ushort)(L[i + 1, j + 1] + 1) : Math.Max(L[i + 1, j], L[i, j + 1]); for (int i = 0, j = 0; i < p && j < q;) if (x[s + i] == y[s + j]) { r.Add((s + i, s + j)); i++; j++; } else if (L[i + 1, j] >= L[i, j + 1]) i++; else j++; } end.Reverse(); r.AddRange(end); return r;
        }
        /// <summary>한 덩어리 안에서 다른 자리 (이어진 것은 하나로). 닮은 정도도 돌려줌</summary>
        public static double Words(string a, string b, out List<int[]> ra, out List<int[]> rb)
        {
            var x = Tok.Matches(a).Cast<System.Text.RegularExpressions.Match>().ToList(); var y = Tok.Matches(b).Cast<System.Text.RegularExpressions.Match>().ToList(); var l = Lcs(x.Select(t => t.Value).ToList(), y.Select(t => t.Value).ToList()); var sa = new HashSet<int>(l.Select(q => q.a)); var sb = new HashSet<int>(l.Select(q => q.b));
            List<int[]> R(List<System.Text.RegularExpressions.Match> t, HashSet<int> same) { var o = new List<int[]>(); for (int i = 0; i < t.Count; i++) { if (same.Contains(i)) continue; if (i > 0 && !same.Contains(i - 1) && o.Count > 0) o[o.Count - 1][1] = t[i].Index + t[i].Length; else o.Add(new[] { t[i].Index, t[i].Index + t[i].Length }); } return o; }
            ra = R(x, sa); rb = R(y, sb); return x.Count + y.Count == 0 ? 1 : 2.0 * l.Count / (x.Count + y.Count);
        }
        /// <summary>같은 것 · 조금 다른 것(닮은 정도 0.5 이상) · 한쪽에만 있는 것</summary>
        public static List<Pair> Blocks(IList<string> a, IList<string> b)
        {
            var r = new List<Pair>(); int i = 0, j = 0; void Gap(int ea, int eb)
            {
                int k = j; for (; i < ea; i++) { int best = -1; double bs = 0.5; List<int[]> ba = null, bb = null; for (int q = k; q < eb && q < k + 25; q++) { double s = Words(a[i], b[q], out var ra, out var rb); if (Diff.Zero(a[i]) == Diff.Zero(b[q])) s = 1; if (s > bs) { bs = s; best = q; ba = ra; bb = rb; if (s >= 1) break; } } if (best < 0) { r.Add(new Pair { A = i }); continue; } for (; k < best; k++) r.Add(new Pair { B = k }); r.Add(new Pair { A = i, B = best, Ra = ba, Rb = bb }); k = best + 1; } for (; k < eb; k++) r.Add(new Pair { B = k }); j = eb;
            }
            foreach (var (x, y) in Lcs(a, b)) { Gap(x, y); r.Add(new Pair { A = x, B = y }); i = x + 1; j = y + 1; } Gap(a.Count, b.Count);
            // 자리만 옮긴 덩어리는 다른 것이 아님
            var only = r.Where(p => p.A >= 0 && p.B < 0).GroupBy(p => a[p.A]).ToDictionary(g => g.Key, g => new Queue<Pair>(g)); foreach (var p in r.Where(p => p.A < 0).ToList()) if (only.TryGetValue(b[p.B], out var q) && q.Count > 0) { r.Remove(q.Dequeue()); r.Remove(p); } return r;
        }
        public static string Key(string s) => Regex.Replace(s.ToLowerInvariant(), @"[\s:：·*()\[\]]+", "");
    }

    public sealed class Compare
    {
        public Tab A, B; public bool Sync = true, Few; public List<string> Ta = new List<string>(), Tb = new List<string>(); public List<Twin.Pair> Dif = new List<Twin.Pair>(); public List<(string k, string a, string b, int ia, int ib)> Rows = new List<(string, string, string, int, int)>(); int _at = -1, _run; public static readonly List<Compare> All = new List<Compare>(); public int Id; static int _no; bool _over;
        public bool Has(Tab t) => t == A || t == B; public static Compare Of(Tab t) => All.FirstOrDefault(c => c.Has(t));
        public static void Start(BrowserForm w, Tab a, Tab b)
        {
            if (w == null || a == null || b == null || a == b) return; if (!Urls.IsWeb(a.Url) || !Urls.IsWeb(b.Url)) { w.Toast(I18n.T("웹 페이지 둘을 나란히 놓아야 비교할 수 있습니다")); return; } Of(a)?.End(); Of(b)?.End(); var s = w.SplitOf(a); if (s == null || !s.L.Contains(b) || s.L.Count != 2) { if (s != null) w.Splits.Remove(s); s = w.SplitOf(b); if (s != null) w.Splits.Remove(s); w.SplitWith(a, b); } if (a.C == null) _ = a.Ensure(); if (b.C == null) _ = b.Ensure(); var c = new Compare { A = w.SplitOf(a).L[0], B = w.SplitOf(a).L[1], Id = ++_no }; All.Add(c); _ = c.Run();
        }
        /// <summary>메뉴 · 단축키: 비교 중이면 끝, 나란히 둘이면 그 둘, 아니면 방금 보던 탭과</summary>
        public static void Toggle(BrowserForm w, Tab last) { var c = Of(w.Cur); if (c != null) { c.End(); return; } var s = w.SplitOf(w.Cur); var o = s != null && s.L.Count == 2 ? s.L.First(x => x != w.Cur) : last; if (o == null) { w.Toast(I18n.T("비교할 페이지를 탭으로 하나 더 열어 주세요")); return; } Start(w, w.Cur, o); }
        /// <summary>같은 주소를 새로 받아 지금 보고 있는 것과</summary>
        public static void Fresh(BrowserForm w, Tab t) { if (t == null || !Urls.IsWeb(t.Url)) return; Start(w, t, w.Open(t.Url, t, false, t.Box)); }
        bool Alive => !_over && !A.Closed && !B.Closed && A.Win != null && A.Win.SplitOf(A) is Split s && s.L.Contains(B);
        public static void Check() { foreach (var c in All.ToList()) if (!c.Alive) c.End(); }
        public static void Loaded(Tab t) { var c = Of(t); if (c != null) _ = c.Run(); }
        async Task Run()
        {
            int run = ++_run; Say(I18n.T("두 페이지를 견주는 중입니다"), false); for (int i = 0; i < 150 && Alive && (A.C == null || B.C == null || A.Loading || B.Loading); i++) await Task.Delay(100); await Task.Delay(500); if (run != _run) return; if (!Alive) { End(); return; }
            var ja = await A.Mine(Res.Text("js/cmp.js") + ";__cmp.read()") as Dictionary<string, object>; var jb = await B.Mine(Res.Text("js/cmp.js") + ";__cmp.read()") as Dictionary<string, object>; if (run != _run || !Alive) return; if (ja == null || jb == null) { Say(I18n.T("페이지의 글을 읽지 못했습니다"), false); return; }
            Ta = ja.Strs("b"); Tb = jb.Strs("b"); var ps = await Task.Run(() => Twin.Blocks(Ta, Tb)); if (run != _run || !Alive) return; var both = ps.Where(p => p.A >= 0 && p.B >= 0).ToList(); Few = both.Sum(p => Math.Min(Ta[p.A].Length, Tb[p.B].Length)) < 0.3 * Math.Min(Ta.Sum(x => x.Length), Tb.Sum(x => x.Length)); Dif = ps.Where(p => p.A < 0 || p.B < 0 || p.Ra != null).ToList();
            Rows.Clear(); var ra = Tab2(ja); var rb = Tab2(jb); foreach (var x in ra) { var y = rb.FirstOrDefault(q => q.key == x.key && q.n == x.n); if (y.key != null) Rows.Add((x.k, x.v, y.v, x.i, y.i)); } if (Few) { Dif.Clear(); both = both.Where(p => Ta[p.A].Length > 1).ToList(); } int un = Rows.Count(r => r.a != r.b);
            string M(bool a) => "__cmp.mark(" + MiniJson.Write(J.List(Dif.Where(p => (a ? p.A : p.B) >= 0).Select(p => (object)new List<object> { (double)(a ? p.A : p.B), (a ? p.B : p.A) < 0 ? null : (object)J.List((a ? p.Ra : p.Rb).Select(z => (object)new List<object> { (double)z[0], (double)z[1] })) }))) + "," + MiniJson.Write(J.List(Rows.Where(r => r.a != r.b).Select(r => (object)(double)(a ? r.ia : r.ib)))) + "," + MiniJson.Write(J.List(both.Select(p => (object)(double)(a ? p.A : p.B)))) + "," + MiniJson.Write(Skin.Hex(Skin.Cur.Accent)) + ")"; await A.Mine(M(true)); await B.Mine(M(false)); if (!Alive) return; _at = -1;
            string t = Few ? I18n.T("글이 거의 달라 표의 같은 항목만 맞춥니다") : Dif.Count == 0 ? I18n.T("글이 같습니다") : I18n.F("다른 곳 {0}", Dif.Count); if (Rows.Count > 0) t += "  ·  " + I18n.F("표의 같은 항목 {0}개 가운데 {1}개가 다름", Rows.Count, un); Say(t, true); foreach (var x in App.Tabs.Where(x => x.Inside && x.C != null && x.Url == "now://compare/" + Id)) Bridge.Push(x, "compare", true);
        }
        static List<(string key, int n, string k, string v, int i)> Tab2(Dictionary<string, object> d) { var l = new List<(string, int, string, string, int)>(); var no = new Dictionary<string, int>(); int i = 0; foreach (var r in d.L("r").OfType<List<object>>()) { string k = r[0] as string ?? "", key = Twin.Key(k); no.TryGetValue(key, out int n); no[key] = n + 1; if (key.Length > 0) l.Add((key, n, k, string.Join("  ·  ", ((r[1] as List<object>) ?? new List<object>()).OfType<string>().Where(x => x.Length > 0)), i)); i++; } return l; }
        void Say(string text, bool ready)
        {
            var bs = !ready ? new (string, Action, bool)[] { (I18n.T("비교 끝"), End, false) } : new (string, Action, bool)[] { (I18n.T("이전"), () => Step(-1), false), (I18n.T("다음"), () => Step(1), false), (I18n.T("목록 보기"), () => A.Win?.Open("now://compare/" + Id, null, true), true), (I18n.T(Sync ? "따로 움직이기" : "함께 움직이기"), () => { Sync = !Sync; _ = A.Mine("globalThis.__cmp&&__cmp.sync(" + (Sync ? "true" : "false") + ")"); _ = B.Mine("globalThis.__cmp&&__cmp.sync(" + (Sync ? "true" : "false") + ")"); Say(text, true); }, false), (I18n.T("비교 끝"), End, false) };
            if (ready && Steps.Count == 0) bs = bs.Skip(2).ToArray(); foreach (var t in new[] { A, B }) { t.Bars.RemoveAll(x => x.Id == "keep-cmp"); t.Bars.Add(new Bar { Id = "keep-cmp", Icon = Ic.Compare, Text = text, Buttons = bs, Closed = End }); t.Touch("bars"); }
        }
        /// <summary>차례로 볼 곳: 다른 덩어리, 글이 거의 다르면 표의 다른 줄</summary>
        List<(string k, int a, int b)> Steps => Dif.Count > 0 ? Dif.Select(p => ("block", p.A, p.B)).ToList() : Rows.Where(r => r.a != r.b).Select(r => ("row", r.ia, r.ib)).ToList();
        public void Step(int d) { var l = Steps; if (l.Count == 0) return; _at = _at < 0 ? d > 0 ? 0 : l.Count - 1 : (_at + d + l.Count) % l.Count; Go(l[_at].k, l[_at].a, l[_at].b); }
        public async void Go(string kind, int a, int b) { if (a >= 0) await A.Mine("__cmp.go('" + kind + "'," + a + ")"); if (b >= 0) await B.Mine("__cmp.go('" + kind + "'," + b + ")"); var from = a >= 0 ? A : B; if (Sync && (a < 0 || b < 0)) { var p = await from.Mine("__cmp.spot()"); if (p is Dictionary<string, object> q) Follow(from, q); } }
        public void Follow(Tab t, Dictionary<string, object> m) { if (!Sync || !Has(t)) return; var o = t == A ? B : A; if (o.C != null) _ = o.Mine("globalThis.__cmp&&__cmp.to(" + MiniJson.Write(MiniJson.O("k", m.N("k"), "n", m.N("n"), "f", m.N("f"))) + ")"); }
        public void End() { if (_over) return; _over = true; All.Remove(this); foreach (var t in new[] { A, B }) { if (t.Closed) continue; if (t.Bars.RemoveAll(x => x.Id == "keep-cmp") > 0) t.Touch("bars"); _ = t.Mine("globalThis.__cmp&&__cmp.end()"); } }
        public Dictionary<string, object> Json()
        {
            object R(string s, List<int[]> r) => r == null ? null : (object)J.List(r.Select(z => (object)new List<object> { (double)z[0], (double)z[1] })); return MiniJson.O("a", A.ShownTitle, "b", B.ShownTitle, "ha", Urls.Host(A.Url), "hb", Urls.Host(B.Url), "ua", A.Url, "ub", B.Url, "few", Few, "rows", J.List(Rows.Select(r => (object)MiniJson.O("k", r.k, "a", r.a, "b", r.b, "ia", (double)r.ia, "ib", (double)r.ib))), "dif", J.List(Dif.Take(1500).Select(p => (object)MiniJson.O("ia", (double)p.A, "ib", (double)p.B, "a", p.A < 0 ? "" : Ta[p.A], "b", p.B < 0 ? "" : Tb[p.B], "ra", R("", p.Ra), "rb", R("", p.Rb)))));
        }
    }
}
