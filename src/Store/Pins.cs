// 나중에 볼 자리(later) · 페이지에 붙인 쪽지(note): 어느 페이지의 어느 글이었는지와 함께 (형식은 FORMATS.md 10, 휴대폰 판 Pins.kt 와 같음)
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Pin
    {
        public string Id, K, Url, Title = "", Text = ""; public double M, At, Dx, Dy; public bool Shut; public Dictionary<string, object> Spot = new Dictionary<string, object>();
        static readonly Regex IdRx = new Regex("^[A-Za-z0-9]{1,24}$"); static string C(string s, int n) => s.Length > n ? s.Substring(0, n) : s; static double N(Dictionary<string, object> o, string k, double lo, double hi) { double v = o.N(k); return double.IsNaN(v) || double.IsInfinity(v) ? 0 : Math.Max(lo, Math.Min(hi, v)); }
        /// <summary>모르는 종류 · 이상한 값이면 null</summary>
        public static Pin Read(Dictionary<string, object> o)
        {
            var p = new Pin { Id = o.S("id"), K = o.S("k"), M = o.N("m"), At = o.N("at"), Url = o.S("url"), Title = C(o.S("title").Trim(), 300), Text = C(o.S("text").Replace("\r\n", "\n").Trim(), 10000), Dx = N(o, "dx", -4000, 4000), Dy = N(o, "dy", -4000, 4000), Shut = o.B("shut") };
            if (!IdRx.IsMatch(p.Id) || p.K != "later" && p.K != "note" || !Urls.IsWeb(p.Url) || p.Url.Length > 8000 || p.K == "note" && p.Text.Length == 0) return null; var s = o.O("spot");
            p.Spot = MiniJson.O("q", C(s.S("q"), 200), "pre", C(s.S("pre"), 30), "post", C(s.S("post"), 30), "sel", C(s.S("sel"), 400), "y", N(s, "y", 0, 1e7)); foreach (var (k, hi) in new[] { ("p", 100.0), ("top", 4000.0), ("v", 1e6), ("d", 1e6), ("fx", 1.0), ("fy", 1.0) }) if (s.ContainsKey(k)) p.Spot[k] = N(s, k, 0, hi); return p;
        }
        public Dictionary<string, object> Json() { var o = MiniJson.O("id", Id, "k", K, "m", M, "at", At, "url", Url, "title", Title, "spot", Spot); if (Text.Length > 0) o["text"] = Text; if (Dx != 0 || Dy != 0) { o["dx"] = Dx; o["dy"] = Dy; } if (Shut) o["shut"] = true; return o; }
        /// <summary>읽던 데까지: "42%" 또는 영상의 때 "12:30"</summary>
        public string Where { get { double v = Spot.N("v"); return v > 0 ? (v >= 3600 ? (int)(v / 3600) + ":" + ((int)v % 3600 / 60).ToString("00") : ((int)v / 60).ToString()) + ":" + ((int)v % 60).ToString("00") : Spot.ContainsKey("p") ? (int)Spot.N("p") + "%" : ""; } }
    }

    public sealed class Pins
    {
        readonly string _p; public readonly List<Pin> All = new List<Pin>(); readonly Dictionary<string, double> _gone = new Dictionary<string, double>(); List<Pin> _undo; public event Action Changed;
        public Pins(string path) { _p = path; var d = Paths.ReadJson(path); foreach (var o in d.Objs("pins")) { var p = Pin.Read(o); if (p != null && All.All(x => x.Id != p.Id)) All.Add(p); } foreach (var g in d.O("gone")) if (g.Value is double t) _gone[g.Key] = t; }
        public Pin Get(string id) => All.FirstOrDefault(p => p.Id == id);
        public List<Pin> Notes(string url) => All.Where(p => p.K == "note" && Follows.Same(p.Url, url)).ToList();
        public Pin Later(string url) => All.FirstOrDefault(p => p.K == "later" && Follows.Same(p.Url, url));
        /// <summary>넣기. 같은 페이지의 나중에 볼 자리는 하나: 새 자리로 바꿈</summary>
        public Pin Add(string k, string url, string title, Dictionary<string, object> spot, string text = "")
        {
            var old = k == "later" ? Later(url) : null; if (old == null && All.Count >= 5000) return null; var p = Pin.Read(MiniJson.O("id", old?.Id ?? Guid.NewGuid().ToString("N").Substring(0, 10), "k", k, "m", J.Now, "at", J.Now, "url", url, "title", title ?? "", "text", text, "spot", spot)); if (p == null) return null; if (old != null) All.Remove(old); All.Insert(0, p); Save(); return p;
        }
        public bool Edit(string id, string text) { var p = Get(id); text = (text ?? "").Replace("\r\n", "\n").Trim(); if (p == null || p.K == "note" && text.Length == 0) return false; if (p.Text == text) return true; p.Text = text.Length > 10000 ? text.Substring(0, 10000) : text; p.M = J.Now; Save(); return true; }
        public void Move(string id, double dx, double dy) { var p = Get(id); if (p == null || double.IsNaN(dx) || double.IsNaN(dy)) return; p.Dx = Math.Max(-4000, Math.Min(4000, dx)); p.Dy = Math.Max(-4000, Math.Min(4000, dy)); p.M = J.Now; Save(); }
        public void Shut(string id, bool v) { var p = Get(id); if (p == null || p.Shut == v) return; p.Shut = v; p.M = J.Now; Save(); }
        public int Remove(IEnumerable<string> ids) { var s = new HashSet<string>(ids); var l = All.Where(p => s.Contains(p.Id)).ToList(); if (l.Count == 0) return 0; _undo = l; foreach (var p in l) { All.Remove(p); _gone[p.Id] = J.Now; } Save(); return l.Count; }
        public bool Undo() { if (_undo == null) return false; foreach (var p in _undo) if (Get(p.Id) == null) { p.M = J.Now; _gone.Remove(p.Id); All.Add(p); } _undo = null; All.Sort((a, b) => b.At.CompareTo(a.At)); Save(); return true; }
        public Dictionary<string, object> Json(string k = null) => MiniJson.O("v", 1, "kind", "connet-pins", "pins", J.List(All.Where(p => k == null || p.K == k).Select(p => (object)p.Json())), "gone", k != null ? new Dictionary<string, object>() : _gone.ToDictionary(x => x.Key, x => (object)x.Value));
        /// <summary>파일의 것을 합침: 나중에 바뀐 것이 이김</summary>
        public int Merge(Dictionary<string, object> d)
        {
            int n = 0; foreach (var g in d.O("gone")) if (g.Value is double t && t <= J.Now + 60000) { var x = Get(g.Key); if (x != null && x.M < t) { All.Remove(x); n++; } if (!_gone.TryGetValue(g.Key, out var o) || o < t) _gone[g.Key] = t; }
            foreach (var o in d.Objs("pins").Take(5000)) { var p = Pin.Read(o); if (p == null || _gone.TryGetValue(p.Id, out var gt) && gt >= p.M) continue; var x = Get(p.Id) ?? (p.K == "later" ? Later(p.Url) : null); if (x != null && x.M >= p.M) continue; if (x != null) All.Remove(x); All.Add(p); n++; }
            if (n > 0) { All.Sort((a, b) => b.At.CompareTo(a.At)); Save(); } return n;
        }
        void Save() { foreach (var k in _gone.Where(x => J.Now - x.Value > 180 * 86400000.0).Select(x => x.Key).ToList()) _gone.Remove(k); Paths.Write(_p, MiniJson.Write(Json())); Changed?.Invoke(); }
    }
}
