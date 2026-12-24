// 배운 것(Habits)을 방문 기록 파일에 두는 쪽: 표 l = 배운 것, lx = 다시 추천하지 않을 것. 지우기와 되돌리기
using System;
using System.Collections.Generic;
using System.Linq;
using ConNet.Filter;

namespace ConNet
{
    public sealed partial class History
    {
        Habits _hb; readonly object _hbLock = new object();
        /// <summary>검색 엔진 주소들 (검색 결과에서 찾은 말을 알아봄)</summary>
        static List<string> _eng; static string _engKey; static List<string> Engines { get { string k = Opts.Str("search.engines"); if (_eng == null || _engKey != k) { _eng = Search.All().Select(x => x.Url).ToList(); _engKey = k; } return _eng; } }
        /// <summary>자주 찾는 말과 자주 가는 곳. 처음 부를 때 읽고, 처음 생긴 것이면 있던 방문 기록에서 배움</summary>
        public Habits Habits
        {
            get
            {
                lock (_hbLock)
                {
                    if (_hb == null)
                    {
                        var h = new Habits(); bool first = _db.One("SELECT 1 FROM sqlite_master WHERE name='l'") == null; if (first) { _db.Exec("CREATE TABLE l(k TEXT NOT NULL,x TEXT NOT NULL,title TEXT,typed INTEGER,oldn INTEGER,old REAL,oldt INTEGER,at TEXT,PRIMARY KEY(k,x))"); _db.Exec("CREATE TABLE lx(b TEXT PRIMARY KEY)"); if (!Opts.On("suggest.history")) { NowKit.Kit.Set("learn.words", false); NowKit.Kit.Set("learn.sites", false); } }
                        foreach (var r in _db.All("SELECT k,x,title,typed,oldn,old,oldt,at FROM l")) h.Put(Row(r)); foreach (var r in _db.All("SELECT b FROM lx")) h.LoadBar((string)r[0]); h.LoadPages = () => _db.All("SELECT id,url,title,last,n,typed FROM u ORDER BY last DESC LIMIT 4000").Select(V).Where(v => Habits.Phrase(v.Url, Engines) == null).Select(PageOf).ToList();
                        if (first) { foreach (var r in _db.All("SELECT u.url,u.title,v.t,u.typed FROM v JOIN u ON u.id=v.u ORDER BY v.t DESC LIMIT 20000").AsEnumerable().Reverse()) h.Learn((string)r[0], r[1] as string, Convert.ToInt32(r[3]) > 0, Convert.ToDouble(r[2]), Engines); _db.Tx(() => { foreach (var x in h.All) Store(x, false); }); }
                        h.Saved = (x, gone) => { Store(x, gone); }; h.Batch = _db.Tx; h.Barred = (b, on) => { if (on) _db.Exec("INSERT OR IGNORE INTO lx(b) VALUES(?)", b); else _db.Exec("DELETE FROM lx WHERE b=?", b); }; _hb = h;
                    }
                    _hb.Words = Opts.On("learn.words"); _hb.Sites = Opts.On("learn.sites"); return _hb;
                }
            }
        }
        /// <summary>시험: 방문 기록을 한꺼번에 많이</summary>
        internal void Fill(int n, Func<int, (string u, string t)> make) { var hb = Habits; var l = Enumerable.Range(0, n).Select(make).ToList(); var r = new Random(3); double now = J.Now; _db.Tx(() => { foreach (var x in l) { double t = Math.Floor(now - r.NextDouble() * 60 * 86400000); _db.Exec("INSERT OR IGNORE INTO u(url,title,host,n,typed,last) VALUES(?,?,?,1,0,?)", x.u, x.t, Urls.Host(x.u), t); _db.Exec("INSERT INTO v(u,t) SELECT id,? FROM u WHERE url=?", t, x.u); } }); var s = hb.Saved; hb.Saved = null; foreach (var x in l) hb.Learn(x.u, x.t, false, now - r.NextDouble() * 60 * 86400000, Engines); hb.Saved = s; _db.Tx(() => { foreach (var h in hb.All) Store(h, false); }); hb.PagesChanged(); }
        static Habit PageOf(Visit v) => new Habit { Kind = 'p', Key = v.Url, Title = v.Title, OldN = v.Count, Old = Math.Min(v.Count, 40), OldT = v.Time, Typed = v.Typed };
        static Habit Row(object[] r) { var h = new Habit { Kind = ((string)r[0])[0], Key = (string)r[1], Title = r[2] as string ?? "", Typed = Convert.ToInt32(r[3]), OldN = Convert.ToInt32(r[4]), Old = Convert.ToDouble(r[5]), OldT = Convert.ToDouble(r[6]) }; h.AtText = r[7] as string; return h; }
        void Store(Habit h, bool gone) { if (gone) _db.Exec("DELETE FROM l WHERE k=? AND x=?", h.Kind.ToString(), h.Key); else _db.Exec("INSERT OR REPLACE INTO l(k,x,title,typed,oldn,old,oldt,at) VALUES(?,?,?,?,?,?,?,?)", h.Kind.ToString(), h.Key, h.Title, h.Typed, h.OldN, h.Old, h.OldT, h.AtText); }

        /// <summary>추천에서 고른 것들을 지움. 방문 기록의 같은 주소(찾은 말이면 그 검색 결과)도 함께. 되돌리는 일을 돌려줌</summary>
        public Action Forget(IEnumerable<Habit> what)
        {
            var l = what.ToList(); var hb = Habits; var words = new HashSet<string>(l.Where(h => h.Kind == 'w').Select(h => h.Key), StringComparer.OrdinalIgnoreCase); var sites = new HashSet<string>(l.Where(h => h.Kind == 's').Select(h => h.Key)); var pages = new HashSet<string>(l.Where(h => h.Kind == 'p').Select(h => h.Key));
            foreach (var p in l.Where(h => h.Kind == 'p')) { string a = Habits.Address(p.Key, out bool cut); if (a != null && !cut) sites.Add(a); }
            var back = new List<Habit>(); foreach (var w in words) if (hb.Get('w', w) is Habit h) back.Add(h); foreach (var s in sites) if (hb.Get('s', s) is Habit h) back.Add(h); var hosts = new HashSet<string>(Engines.Select(e => Urls.Site(e))); var at = new HashSet<string>(sites.Select(s => Urls.Host(s))); var ids = new List<object[]>();
            _db.Each("SELECT id,url,title,host,n,typed,last FROM u", r => { string u = (string)r[1]; bool hit = pages.Contains(u); if (!hit && at.Contains(r[3] as string ?? "")) { string a = Habits.Address(u, out bool cut); hit = !cut && a != null && sites.Contains(a); } if (!hit && words.Count > 0 && (hosts.Contains(Urls.Site(u)) || u.IndexOf("google.", StringComparison.Ordinal) > 0)) { string q = Habits.Phrase(u, Engines); hit = !string.IsNullOrEmpty(q) && words.Contains(q); } if (hit) ids.Add(r); return false; });
            var visits = new List<object[]>(); var steps = new List<object[]>(); var kids = new List<object[]>(); foreach (var r in ids) { visits.AddRange(_db.All("SELECT id,u,t FROM v WHERE u=?", r[0])); if (HasTrail) foreach (var n in _db.All("SELECT id,p,u,t,host,at,how,name FROM n WHERE u=?", r[1])) { steps.Add(n); kids.AddRange(_db.All("SELECT id,p FROM n WHERE p=?", n[0])); } }
            _db.Tx(() => { foreach (var r in ids) { _db.Exec("DELETE FROM v WHERE u=?", r[0]); _db.Exec("DELETE FROM u WHERE id=?", r[0]); } }); hb.Remove(back); for (int i = 0; i < ids.Count; i += 200) { var u = ids.Skip(i).Take(200).Select(r => r[1]).ToArray(); Cut("u IN(" + string.Join(",", u.Select(x => "?")) + ")", u); } hb.PagesChanged();
            return () =>
            {
                _db.Tx(() =>
                {
                    foreach (var r in ids) { var now = _db.One("SELECT id FROM u WHERE url=?", r[1]); if (now == null) _db.Exec("INSERT INTO u(url,title,host,n,typed,last) VALUES(?,?,?,?,?,?)", r[1], r[2], r[3], r[4], r[5], r[6]); else _db.Exec("UPDATE u SET n=n+?,typed=typed+? WHERE id=?", r[4], r[5], now); now = now ?? _db.One("SELECT id FROM u WHERE url=?", r[1]); foreach (var v in visits.Where(v => Equals(v[1], r[0]))) _db.Exec("INSERT INTO v(u,t) VALUES(?,?)", now, v[2]); }
                    if (HasTrail) { foreach (var n in steps) _db.Exec("INSERT OR IGNORE INTO n(id,p,u,t,host,at,how,name) VALUES(?,?,?,?,?,?,?,?)", n); foreach (var k in kids) _db.Exec("UPDATE n SET p=? WHERE id=?", k[1], k[0]); }
                }); hb.Restore(back); hb.PagesChanged();
            };
        }
    }
}
