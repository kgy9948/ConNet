// 페이지 고치기: 사이트마다 숨김 · 옮김 · 크기 · 색 · 글 바꿈 규칙 (형식은 FORMATS.md 5). 여기 있는 값 말고는 페이지에 아무것도 넣지 않음
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Fix
    {
        public string Id, Site, Path = "", Sel, Was = "", Do, Fg = "", Bg = "", Text = ""; public double M, X, Y, W, H, Z = 1; public bool On = true;
        static readonly Regex Col = new Regex("^#[0-9a-fA-F]{6}$"), IdRx = new Regex("^[A-Za-z0-9]{1,24}$"), SiteRx = new Regex(@"^[^\s/?#@\\:]{1,253}$"); static readonly string[] Kinds = { "hide", "move", "size", "zoom", "color", "name", "text" };
        static string C(string s, int n) => s.Length > n ? s.Substring(0, n) : s; static double N(Dictionary<string, object> o, string k, double lo, double hi) { double v = o.N(k); return double.IsNaN(v) || double.IsInfinity(v) ? 0 : Math.Round(Math.Max(lo, Math.Min(hi, v)), 2); }
        /// <summary>모르는 종류 · 이상한 값이면 null</summary>
        public static Fix Read(Dictionary<string, object> o)
        {
            var f = new Fix { Id = o.S("id"), M = o.N("m"), On = o.B("on", true), Site = o.S("site").ToLowerInvariant(), Path = o.S("path"), Sel = o.S("sel").Trim(), Was = C(o.S("was"), 60), Do = o.S("do") };
            if (!IdRx.IsMatch(f.Id) || !SiteRx.IsMatch(f.Site) || f.Path.Length > 1000 || f.Path.Length > 0 && f.Path[0] != '/' || f.Sel.Length == 0 || f.Sel.Length > 400 || f.Sel.IndexOfAny(new[] { '{', '}', '\n', '\r', '@', ';', '<' }) >= 0 || !Kinds.Contains(f.Do)) return null;
            switch (f.Do) { case "move": f.X = N(o, "x", -20000, 20000); f.Y = N(o, "y", -20000, 20000); break; case "size": f.W = N(o, "w", 0, 20000); f.H = N(o, "h", 0, 20000); break; case "zoom": f.Z = N(o, "z", 0, 3); if (f.Z < 0.3) f.Z = 0.3; break; case "color": f.Fg = o.S("fg"); f.Bg = o.S("bg"); if (f.Fg.Length > 0 && !Col.IsMatch(f.Fg)) f.Fg = ""; if (f.Bg.Length > 0 && !Col.IsMatch(f.Bg)) f.Bg = ""; break; case "name": case "text": f.Text = C(o.S("text"), 20000); break; } return f;
        }
        public Dictionary<string, object> Json() { var d = MiniJson.O("id", Id, "m", M, "on", On, "site", Site, "path", Path, "sel", Sel, "was", Was, "do", Do); switch (Do) { case "move": d["x"] = X; d["y"] = Y; break; case "size": d["w"] = W; d["h"] = H; break; case "zoom": d["z"] = Z; break; case "color": d["fg"] = Fg; d["bg"] = Bg; break; case "name": case "text": d["text"] = Text; break; } return d; }
        /// <summary>아무것도 바꾸지 않는 값 (제자리 · 100% · 색 없음)</summary>
        public bool Empty => Do == "move" && X == 0 && Y == 0 || Do == "size" && W == 0 && H == 0 || Do == "zoom" && Math.Abs(Z - 1) < 0.005 || Do == "color" && Fg.Length == 0 && Bg.Length == 0;
        public bool Hits(string host, string path) => (host == Site || host.EndsWith("." + Site, StringComparison.Ordinal)) && (Path.Length == 0 || (Path.EndsWith("*") ? path.StartsWith(Path.Substring(0, Path.Length - 1), StringComparison.Ordinal) : path == Path));
        /// <summary>사람이 읽는 한 줄</summary>
        public string Say()
        {
            string S(double v) => Math.Round(v).ToString("0"); switch (Do) { case "hide": return I18n.T("숨김"); case "move": { var l = new List<string>(); if (X != 0) l.Add(I18n.F(X > 0 ? "오른쪽으로 {0}" : "왼쪽으로 {0}", S(Math.Abs(X)))); if (Y != 0) l.Add(I18n.F(Y > 0 ? "아래로 {0}" : "위로 {0}", S(Math.Abs(Y)))); return I18n.T("옮김") + ": " + string.Join(", ", l); } case "size": return I18n.T("크기") + ": " + (W > 0 ? S(W) : I18n.T("그대로")) + " × " + (H > 0 ? S(H) : I18n.T("그대로")); case "zoom": return I18n.F("{0}% 로 보임", S(Z * 100)); case "color": return I18n.T("색") + ": " + string.Join(", ", new[] { Fg.Length > 0 ? I18n.T("글자") + " " + Fg : null, Bg.Length > 0 ? I18n.T("바탕") + " " + Bg : null }.Where(x => x != null)); default: { string t = Text.Replace('\n', ' '); return I18n.T("글 바꿈") + ": “" + (t.Length > 60 ? t.Substring(0, 60) + "…" : t) + "”"; } }
        }
    }

    public sealed class Fixes
    {
        readonly string _p; public readonly List<Fix> All = new List<Fix>(); readonly Dictionary<string, double> _gone = new Dictionary<string, double>(); readonly List<List<Fix>> _undo = new List<List<Fix>>(); public event Action Changed;
        public Fixes(string path) { _p = path; var d = Paths.ReadJson(path); foreach (var o in d.Objs("rules")) { var f = Fix.Read(o); if (f != null && All.All(x => x.Id != f.Id)) All.Add(f); } foreach (var g in d.O("gone")) if (g.Value is double t) _gone[g.Key] = t; }
        public List<Fix> For(string url, bool off = false) { string h = Urls.Host(url); if (h.Length == 0) return new List<Fix>(); string p; try { p = new Uri(url).AbsolutePath; } catch { p = "/"; } return All.Where(f => (f.On || off) && f.Hits(h, p)).ToList(); }
        static Fix Copy(Fix f) => Fix.Read(f.Json()); void Mark() { _undo.Add(All.Select(Copy).ToList()); if (_undo.Count > 50) _undo.RemoveAt(0); }
        public int UndoCount => _undo.Count;
        /// <summary>규칙 하나를 넣음. 같은 부분에 같은 종류가 있으면 바꿈. 바꾸는 것이 없는 값이면 뺌</summary>
        public Fix Put(Dictionary<string, object> o)
        {
            o["id"] = Guid.NewGuid().ToString("N").Substring(0, 8); o["m"] = J.Now; o["on"] = true; var f = Fix.Read(o); if (f == null) return null; bool text = f.Do == "text" || f.Do == "name"; var old = All.FirstOrDefault(x => x.Site == f.Site && x.Path == f.Path && x.Sel == f.Sel && (x.Do == f.Do || text && (x.Do == "text" || x.Do == "name"))); if (old == null && f.Empty || old == null && All.Count >= 3000) return null; Mark();
            if (old == null) All.Add(f); else if (f.Empty) { All.Remove(old); _gone[old.Id] = J.Now; } else { f.Id = old.Id; if (old.Was.Length > 0) f.Was = old.Was; All[All.IndexOf(old)] = f; } Save(); return f;
        }
        public void Turn(string id, bool on) { var f = All.FirstOrDefault(x => x.Id == id); if (f == null || f.On == on) return; Mark(); f.On = on; f.M = J.Now; Save(); }
        public void Remove(IEnumerable<string> ids) { var s = new HashSet<string>(ids); if (!All.Any(f => s.Contains(f.Id))) return; Mark(); foreach (var f in All.Where(f => s.Contains(f.Id)).ToList()) { All.Remove(f); _gone[f.Id] = J.Now; } Save(); }
        public bool Undo()
        {
            if (_undo.Count == 0) return false; var b = _undo[_undo.Count - 1]; _undo.RemoveAt(_undo.Count - 1); foreach (var f in All) if (b.All(x => x.Id != f.Id)) _gone[f.Id] = J.Now; foreach (var f in b) { var c = All.FirstOrDefault(x => x.Id == f.Id); if (c == null || MiniJson.Write(c.Json()) != MiniJson.Write(f.Json())) f.M = J.Now; _gone.Remove(f.Id); } All.Clear(); All.AddRange(b); Save(); return true;
        }
        public Dictionary<string, object> Json(string site = null) => MiniJson.O("v", 1, "kind", "connet-fixes", "rules", J.List(All.Where(f => site == null || f.Site == site).Select(f => (object)f.Json())), "gone", site != null ? new Dictionary<string, object>() : _gone.ToDictionary(x => x.Key, x => (object)x.Value));
        public int Merge(Dictionary<string, object> d)
        {
            int n = 0; bool marked = false; void M1() { if (!marked) { marked = true; Mark(); } } foreach (var g in d.O("gone")) if (g.Value is double t && t <= J.Now + 60000) { var x = All.FirstOrDefault(f => f.Id == g.Key); if (x != null && x.M < t) { M1(); All.Remove(x); n++; } if (!_gone.TryGetValue(g.Key, out var o) || o < t) _gone[g.Key] = t; }
            foreach (var o in d.Objs("rules").Take(3000)) { var f = Fix.Read(o); if (f == null || _gone.TryGetValue(f.Id, out var gt) && gt >= f.M) continue; int i = All.FindIndex(x => x.Id == f.Id); if (i < 0) { M1(); All.Add(f); n++; } else if (All[i].M < f.M || All[i].M == f.M && string.CompareOrdinal(MiniJson.Write(All[i].Json()), MiniJson.Write(f.Json())) < 0) { M1(); All[i] = f; n++; } }
            foreach (var k in _gone.Where(x => J.Now - x.Value > 180 * 86400000.0).Select(x => x.Key).ToList()) _gone.Remove(k); if (n > 0) Save(); return n;
        }
        void Save() { Paths.Write(_p, MiniJson.Write(Json())); Changed?.Invoke(); }
    }
}
