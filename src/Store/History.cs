// 방문 기록 (SQLite): 하루 안에 찾기 · 자주 간 곳 (주소창 추천은 Learned.cs · Habits.cs)
using System;
using System.Collections.Generic;
using System.Linq;
using ConNet.Filter;

namespace ConNet
{
    public sealed class Visit { public long Id; public string Url, Title; public double Time; public int Count, Typed; }

    public sealed partial class History : IDisposable
    {
        readonly Db _db;
        public History(string path)
        {
            _db = new Db(path);
            _db.Exec("PRAGMA journal_mode=WAL"); _db.Exec("PRAGMA synchronous=NORMAL");
            _db.Exec("CREATE TABLE IF NOT EXISTS u(id INTEGER PRIMARY KEY,url TEXT UNIQUE NOT NULL,title TEXT,host TEXT,n INTEGER DEFAULT 0,typed INTEGER DEFAULT 0,last INTEGER)");
            _db.Exec("CREATE TABLE IF NOT EXISTS v(id INTEGER PRIMARY KEY,u INTEGER NOT NULL,t INTEGER NOT NULL)"); _db.Exec("CREATE INDEX IF NOT EXISTS vt ON v(t)"); _db.Exec("CREATE INDEX IF NOT EXISTS vu ON v(u)"); _db.Exec("CREATE INDEX IF NOT EXISTS ul ON u(last)");
        }
        static bool Keep(string url) => Urls.IsWeb(url) || url.StartsWith("file:///", StringComparison.OrdinalIgnoreCase);
        public void Add(string url, string title, bool typed)
        {
            if (!Keep(url) || url.Length > 8000) return; double now = J.Now; var hb = Habits;
            _db.Tx(() =>
            {
                _db.Exec("INSERT INTO u(url,title,host,n,typed,last) VALUES(?,?,?,1,?,?) ON CONFLICT(url) DO UPDATE SET n=n+1,typed=typed+excluded.typed,last=excluded.last,title=CASE WHEN excluded.title<>'' THEN excluded.title ELSE title END", url, title ?? "", Urls.Host(url), typed ? 1 : 0, now);
                _db.Exec("INSERT INTO v(u,t) SELECT id,? FROM u WHERE url=?", now, url);
            });
            hb.Learn(url, title, typed, now, Engines); if (Habits.Phrase(url, Engines) == null) { var r = _db.All("SELECT id,url,title,last,n,typed FROM u WHERE url=?", url).FirstOrDefault(); if (r != null) hb.PageSeen(PageOf(V(r))); }
        }
        public void Title(string url, string title) { if (string.IsNullOrEmpty(title)) return; _db.Exec("UPDATE u SET title=? WHERE url=?", title.Length > 500 ? title.Substring(0, 500) : title, url); Habits.Title(url, title); }
        static Visit V(object[] r) => new Visit { Id = Convert.ToInt64(r[0]), Url = (string)r[1], Title = r[2] as string ?? "", Time = Convert.ToDouble(r[3]), Count = Convert.ToInt32(r[4]), Typed = Convert.ToInt32(r[5]) };
        static string Like(string s) => "%" + s.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";
        public List<Visit> List(string q, double before, int max)
        {
            var w = (q ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Take(8).ToArray(); var a = new List<object> { before }; string c = "";
            foreach (var x in w) { c += " AND (u.url LIKE ? ESCAPE '\\' OR u.title LIKE ? ESCAPE '\\')"; a.Add(Like(x)); a.Add(Like(x)); } a.Add(max);
            return _db.All("SELECT v.id,u.url,u.title,v.t,u.n,u.typed FROM v JOIN u ON u.id=v.u WHERE v.t<?" + c + " ORDER BY v.t DESC LIMIT ?", a.ToArray()).Select(V).ToList();
        }
        public List<Visit> Top(int max) { var seen = new HashSet<string>(); return _db.All("SELECT id,url,title,last,n,typed FROM u WHERE last>? ORDER BY typed*3+n DESC LIMIT 200", J.Now - 60.0 * 86400000).Select(V).Where(v => !Habits.IsBarred('s', v.Url) && seen.Add(Urls.Site(v.Url))).Take(max).ToList(); }
        public bool Seen(string url) => _db.One("SELECT 1 FROM u WHERE url=?", url) != null;
        public void Remove(long visit) { var at = _db.All("SELECT u.url,v.t FROM v JOIN u ON u.id=v.u WHERE v.id=?", visit).FirstOrDefault(); _db.Tx(() => { var u = _db.One("SELECT u FROM v WHERE id=?", visit); _db.Exec("DELETE FROM v WHERE id=?", visit); if (u != null) _db.Exec("DELETE FROM u WHERE id=? AND NOT EXISTS(SELECT 1 FROM v WHERE u=?)", u, u); }); if (at != null) { Cut("u=? AND at BETWEEN ? AND ?", at[0], Convert.ToDouble(at[1]) - 5000, Convert.ToDouble(at[1]) + 5000); bool gone = !Seen((string)at[0]); if (gone) Cut("u=?", at[0]); Habits.Unlearn((string)at[0], Convert.ToDouble(at[1]), gone, Engines); } }
        public void RemoveHost(string host) { Habits.ClearHost(host); Tx("DELETE FROM u WHERE host=? OR host LIKE ? ESCAPE '\\'", host, "%." + host.Replace("_", "\\_")); Cut("host=? OR host LIKE ? ESCAPE '\\'", host, "%." + host.Replace("_", "\\_")); }
        public void Clear(double from, double to) { _db.Tx(() => { _db.Exec("DELETE FROM v WHERE t>=? AND t<=?", from, to); _db.Exec("DELETE FROM u WHERE id NOT IN(SELECT u FROM v)");}); Habits.Clear(from, to); if (HasTrail) { if (from <= 0 && to >= J.Now) { _db.Exec("DELETE FROM n"); _db.Exec("DELETE FROM w"); } else Cut("at>=? AND at<=?", from, to); } if (from <= 0) _db.Exec("VACUUM"); }
        void Tx(string s, params object[] a) => _db.Tx(() => { _db.Exec(s, a); _db.Exec("DELETE FROM v WHERE u NOT IN(SELECT id FROM u)"); });
        public long Count => Convert.ToInt64(_db.One("SELECT COUNT(*) FROM v"));
        public void Trim(int days) { if (days > 0) Clear(1, J.Now - days * 86400000.0); }
        public void Dispose() => _db.Dispose();
    }
}
