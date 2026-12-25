// 방문 경로: 어느 페이지에서 어느 페이지로 갔는지. 방문 기록과 같은 파일에 두고, 기록을 지우면 함께 지움 (형식은 FORMATS.md 7)
using System;
using System.Collections.Generic;
using System.Linq;
using ConNet.Filter;

namespace ConNet
{
    public sealed class Node { public string Id, P, U, T, How, Name; public double At; public bool Hit; }
    public sealed partial class History
    {
        bool _tr; bool HasTrail { get { if (!_tr) _tr = _db.One("SELECT 1 FROM sqlite_master WHERE name='n'") != null; return _tr; } }
        void MakeTrail() { if (HasTrail) return; _db.Exec("CREATE TABLE n(id TEXT PRIMARY KEY,p TEXT NOT NULL,u TEXT NOT NULL,t TEXT,host TEXT,at INTEGER,how TEXT,name TEXT)"); _db.Exec("CREATE INDEX np ON n(p)"); _db.Exec("CREATE INDEX na ON n(at)"); _db.Exec("CREATE INDEX nu ON n(u)"); _db.Exec("CREATE TABLE w(u TEXT PRIMARY KEY,at INTEGER,x TEXT)"); _tr = true; }
        const string Cols = "id,p,u,t,at,how,name"; static Node N(object[] r) => new Node { Id = (string)r[0], P = r[1] as string ?? "", U = (string)r[2], T = r[3] as string ?? "", At = Convert.ToDouble(r[4]), How = r[5] as string ?? "", Name = r[6] as string ?? "" };
        /// <summary>한 걸음. 같은 곳에서 같은 주소를 다시 열면 때만 고침. 돌려주는 값 = 그 자리의 번호</summary>
        public string Step(string p, string url, string title, string how)
        {
            if (!Keep(url) || url.Length > 8000) return ""; MakeTrail(); double now = J.Now; p = p ?? ""; title = title ?? ""; if (title.Length > 300) title = title.Substring(0, 300); if (p.Length > 0 && _db.One("SELECT 1 FROM n WHERE id=?", p) == null) p = "";
            // 주소를 거듭 친 곳은 30분 안이고 아직 이어진 곳이 없으면 새 줄기를 만들지 않음
            var old = p.Length > 0 ? _db.One("SELECT id FROM n WHERE p=? AND u=? LIMIT 1", p, url) : _db.One("SELECT id FROM n WHERE p='' AND u=? AND at>? AND NOT EXISTS(SELECT 1 FROM n c WHERE c.p=n.id) ORDER BY at DESC LIMIT 1", url, now - 1800000);
            if (old is string id) { _db.Exec("UPDATE n SET at=?,t=CASE WHEN ?<>'' THEN ? ELSE t END WHERE id=?", now, title, title, id); return id; } id = Guid.NewGuid().ToString("N").Substring(0, 12); _db.Exec("INSERT INTO n(id,p,u,t,host,at,how,name) VALUES(?,?,?,?,?,?,?,'')", id, p, url, title, Urls.Host(url), now, p.Length == 0 ? "typed" : how); return id;
        }
        public string LastStep(string url) => HasTrail ? _db.One("SELECT id FROM n WHERE u=? ORDER BY at DESC LIMIT 1", url) as string : null;
        public void StepTitle(string id, string title) { if (HasTrail && !string.IsNullOrEmpty(title)) _db.Exec("UPDATE n SET t=? WHERE id=?", title.Length > 300 ? title.Substring(0, 300) : title, id); }
        public void Words(string url, string text) { if (string.IsNullOrWhiteSpace(text) || !Keep(url)) return; MakeTrail(); text = Diff.Clean(text); _db.Exec("INSERT INTO w(u,at,x) VALUES(?,?,?) ON CONFLICT(u) DO UPDATE SET at=excluded.at,x=excluded.x", url, J.Now, text.Length > 20000 ? text.Substring(0, 20000) : text); }
        public void ForgetWords() { if (HasTrail) _db.Exec("DELETE FROM w"); }
        /// <summary>최근의 줄기들. q 가 있으면 제목 · 주소 · (켰다면) 본문에서 찾은 자리와 그 앞쪽까지</summary>
        public List<Node> Trail(string q, int max, out bool more)
        {
            more = false; if (!HasTrail) return new List<Node>(); var w = (q ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Take(8).ToArray(); var a = new List<object>(); string c = ""; foreach (var x in w) { c += (c.Length > 0 ? " AND " : " WHERE ") + "(u LIKE ? ESCAPE '\\' OR t LIKE ? ESCAPE '\\' OR name LIKE ? ESCAPE '\\' OR u IN(SELECT u FROM w WHERE x LIKE ? ESCAPE '\\'))"; for (int i = 0; i < 4; i++) a.Add(Like(x)); } a.Add(max + 1);
            var l = _db.All("SELECT " + Cols + " FROM n" + c + " ORDER BY at DESC LIMIT ?", a.ToArray()).Select(N).ToList(); if (l.Count > max) { more = true; l.RemoveAt(max); } var by = l.ToDictionary(x => x.Id); if (w.Length > 0) foreach (var x in l) x.Hit = true;
            foreach (var x in l.ToList()) { var y = x; for (int i = 0; i < 2000 && y.P.Length > 0 && !by.ContainsKey(y.P); i++) { var up = One(y.P); if (up == null) { y.P = ""; break; } by[up.Id] = up; l.Add(up); y = up; } } return l;
        }
        public Node One(string id) => HasTrail ? _db.All("SELECT " + Cols + " FROM n WHERE id=?", id).Select(N).FirstOrDefault() : null;
        /// <summary>그 자리에서 이어진 모든 곳 (자신 먼저, 앞에서 뒤로)</summary>
        public List<Node> Branch(string id, int max = 3000) { var r = One(id); var l = new List<Node>(); if (r == null) return l; l.Add(r); var seen = new HashSet<string> { id }; for (int i = 0; i < l.Count && l.Count < max; i++) foreach (var k in _db.All("SELECT " + Cols + " FROM n WHERE p=? ORDER BY at,rowid", l[i].Id).Select(N)) if (seen.Add(k.Id)) l.Add(k); return l; }
        public string Root(string id) { var n = One(id); for (int i = 0; i < 5000 && n != null && n.P.Length > 0; i++) { var p = One(n.P); if (p == null) break; n = p; } return n?.Id; }
        public void StepName(string id, string name) { if (HasTrail) _db.Exec("UPDATE n SET name=? WHERE id=?", name.Length > 80 ? name.Substring(0, 80) : name, id); }
        /// <summary>자리를 지우고, 거기서 이어진 곳은 그 앞자리에 붙임</summary>
        void Cut(string where, params object[] a)
        {
            if (!HasTrail) return; var d = _db.All("SELECT id,p FROM n WHERE " + where, a).ToDictionary(r => (string)r[0], r => r[1] as string ?? ""); if (d.Count == 0) return; string Up(string p) { for (int i = 0; i < 100000 && d.TryGetValue(p, out var q); i++) p = q; return p; }
            _db.Tx(() => { foreach (var k in d) { _db.Exec("UPDATE n SET p=? WHERE p=?", Up(k.Value), k.Key); } foreach (var k in d) _db.Exec("DELETE FROM n WHERE id=?", k.Key); }); _db.Exec("DELETE FROM w WHERE u NOT IN(SELECT u FROM n)");
        }
        public void CutBranch(string id, bool all) { if (!all) { Cut("id=?", id); return; } var l = Branch(id, 100000); _db.Tx(() => { foreach (var n in l) _db.Exec("DELETE FROM n WHERE id=?", n.Id); }); _db.Exec("DELETE FROM w WHERE u NOT IN(SELECT u FROM n)"); }
        /// <summary>파일에서: 번호를 새로 붙여 한 줄기로 넣음</summary>
        public string PutTree(string name, List<Node> l) { MakeTrail(); var map = new Dictionary<string, string>(); foreach (var n in l) if (!map.ContainsKey(n.Id)) map[n.Id] = Guid.NewGuid().ToString("N").Substring(0, 12); string root = null; _db.Tx(() => { foreach (var n in l) { string p = root == null || !map.TryGetValue(n.P ?? "", out var q) || q == map[n.Id] ? root ?? "" : q; bool first = root == null; if (first) root = map[n.Id]; if (_db.One("SELECT 1 FROM n WHERE id=?", map[n.Id]) != null) continue; _db.Exec("INSERT INTO n(id,p,u,t,host,at,how,name) VALUES(?,?,?,?,?,?,?,?)", map[n.Id], p, n.U, n.T, Urls.Host(n.U), n.At, n.How, first ? name : ""); } }); return root; }
        public static Dictionary<string, object> Json(List<Node> l, string name) => NowKit.MiniJson.O("v", 1, "kind", "connet-path", "name", name, "nodes", J.List(l.Select((n, i) => (object)NowKit.MiniJson.O("id", n.Id, "p", i == 0 ? "" : n.P, "u", n.U, "t", n.T, "at", n.At, "how", i == 0 ? "typed" : n.How))));
        public static List<Node> ReadTree(Dictionary<string, object> d) => d.Objs("nodes").Take(3000).Where(o => Urls.IsWeb(o.S("u")) && o.S("u").Length <= 8000 && o.S("id").Length > 0 && o.S("id").Length <= 40).Select(o => new Node { Id = o.S("id"), P = o.S("p"), U = o.S("u"), T = o.S("t").Length > 300 ? o.S("t").Substring(0, 300) : o.S("t"), At = Math.Max(0, Math.Min(J.Now, o.N("at"))), How = new[] { "link", "new", "typed", "moved" }.Contains(o.S("how")) ? o.S("how") : "link" }).ToList();
    }
}
