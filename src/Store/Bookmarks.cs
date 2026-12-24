// 북마크: 폴더 나무 · 저장 · HTML 가져오기/내보내기 · 기기끼리 합치기 (Android 판과 같은 규칙)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using NowKit;

namespace ConNet
{
    public sealed class Mark
    {
        public string Id, Parent, Title = "", Url;   // Url 이 null 이면 폴더
        public double Pos, Mod, Added; public string Word = "";   // Word: 주소창에서 바로 여는 짧은 말
        public bool Folder => Url == null;
        public Dictionary<string, object> Json() { var d = MiniJson.O("id", Id, "p", Parent, "t", Title, "pos", Pos, "m", Mod, "a", Added); if (Url != null) d["u"] = Url; if (Word.Length > 0) d["w"] = Word; return d; }
        public static Mark From(Dictionary<string, object> d)
        {
            var m = new Mark { Id = d.S("id"), Parent = d.S("p"), Title = Cut(d.S("t"), 1000), Url = d.ContainsKey("u") ? d.S("u") : null, Pos = d.N("pos"), Mod = d.N("m"), Added = d.N("a"), Word = Cut(d.S("w"), 40) };
            return m.Id.Length == 0 || m.Id.Length > 64 || m.Parent.Length == 0 || m.Parent.Length > 64 || (m.Url != null && (m.Url.Length > 8000 || !Bookmarks.Safe(m.Url))) ? null : m;
        }
        static string Cut(string s, int n) => s.Length > n ? s.Substring(0, n) : s;
    }

    public sealed class Bookmarks
    {
        public const string Bar = "bar", Other = "other", Phone = "phone";
        public static readonly string[] Roots = { Bar, Other, Phone };
        readonly string _path; readonly Dictionary<string, Mark> _m = new Dictionary<string, Mark>(); readonly Dictionary<string, double> _gone = new Dictionary<string, double>();
        readonly Dictionary<string, int> _urls = new Dictionary<string, int>(); bool _dirty;
        public event Action Changed; public int Rev;
        public Bookmarks(string path)
        {
            _path = path; if (path == null) return; var d = Paths.ReadJson(path);
            foreach (var o in d.Objs("nodes")) { var m = Mark.From(o); if (m != null) _m[m.Id] = m; }
            foreach (var kv in d.O("gone")) if (kv.Value is double t) _gone[kv.Key] = t;
            Fix(); Count();
        }
        /// <summary>북마크로 넣어도 되는 주소 (javascript: 북마클릿은 받지 않음)</summary>
        public static bool Safe(string u) { var l = u.TrimStart().ToLowerInvariant(); return l.StartsWith("http://") || l.StartsWith("https://") || l.StartsWith("ftp://") || l.StartsWith("file:///") || l.StartsWith("now://") || l.StartsWith("about:") || l.StartsWith("view-source:"); }
        void Count() { _urls.Clear(); foreach (var m in _m.Values) if (m.Url != null) { _urls.TryGetValue(m.Url, out int n); _urls[m.Url] = n + 1; } }
        public bool Has(string url) => url != null && _urls.ContainsKey(url);
        public Mark ByUrl(string url) => Has(url) ? _m.Values.FirstOrDefault(x => x.Url == url) : null;
        public Mark Get(string id) => id != null && _m.TryGetValue(id, out var m) ? m : null;
        public IEnumerable<Mark> All => _m.Values;
        public int Total => _m.Values.Count(x => !x.Folder);
        public List<Mark> In(string parent) => _m.Values.Where(x => x.Parent == parent).OrderBy(x => x.Pos).ThenBy(x => x.Id, StringComparer.Ordinal).ToList();
        public static bool IsRoot(string id) => Array.IndexOf(Roots, id) >= 0;
        public static string RootName(string id) => I18n.T(id == Bar ? "북마크 바" : id == Phone ? "휴대폰 북마크" : "그 밖의 북마크");
        static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 20);
        double End(string p) { double x = 0; foreach (var m in _m.Values) if (m.Parent == p && m.Pos > x) x = m.Pos; return x + 1024; }
        internal void Changed0() => Touch();
        void Touch() { _dirty = true; Rev++; Count(); Changed?.Invoke(); }

        public Mark Add(string parent, string title, string url, int at = -1, bool quiet = false)
        {
            if (url != null && !Safe(url)) return null; if (!IsRoot(parent) && !(Get(parent)?.Folder ?? false)) parent = Other;
            var m = new Mark { Id = NewId(), Parent = parent, Title = (title ?? "").Trim(), Url = url, Mod = J.Now, Added = J.Now, Pos = at < 0 ? End(parent) : 0 }; if (at >= 0) m.Pos = Slot(parent, at, null);
            _m[m.Id] = m; if (!quiet) Touch(); return m;
        }
        /// <summary>정해진 이름표의 폴더 (새 탭 바로가기처럼 기기끼리 같은 것이어야 할 때)</summary>
        public Mark AddFixed(string id, string parent, string title) { var m = Get(id); if (m != null) return m; _m[id] = m = new Mark { Id = id, Parent = parent, Title = title, Mod = J.Now, Added = J.Now, Pos = End(parent) }; _gone.Remove(id); Touch(); return m; }
        /// <summary>at 번째 자리의 위치 값 (앞뒤 사이). 틈이 없어지면 다시 매김</summary>
        double Slot(string parent, int at, string self)
        {
            var l = In(parent).Where(x => x.Id != self).ToList(); if (l.Count == 0) return 1024; if (at >= l.Count) return l[l.Count - 1].Pos + 1024; if (at <= 0) return l[0].Pos - 1024;
            double a = l[at - 1].Pos, b = l[at].Pos; if (b - a > 1e-6) return (a + b) / 2;
            for (int i = 0; i < l.Count; i++) { l[i].Pos = (i + 1) * 1024; l[i].Mod = J.Now; } return (l[at - 1].Pos + l[at].Pos) / 2;
        }
        public bool Move(string id, string parent, int at)
        {
            var m = Get(id); if (m == null || (!IsRoot(parent) && !(Get(parent)?.Folder ?? false))) return false;
            for (string p = parent; p != null && !IsRoot(p); p = Get(p)?.Parent) if (p == id) return false;   // 자기 안으로는 못 옮김
            m.Pos = Slot(parent, at < 0 ? int.MaxValue : at, id); m.Parent = parent; m.Mod = J.Now; Touch(); return true;
        }
        public void Edit(string id, string title, string url, string word = null) { var m = Get(id); if (m == null) return; if (title != null) m.Title = title.Trim(); if (url != null && !m.Folder && Safe(url)) m.Url = url; if (word != null) m.Word = word.Trim(); m.Mod = J.Now; Touch(); }
        public void Remove(string id, bool quiet = false)
        {
            var m = Get(id); if (m == null) return; double now = J.Now; var st = new Stack<string>(); st.Push(id);
            while (st.Count > 0) { string x = st.Pop(); foreach (var c in _m.Values.Where(y => y.Parent == x).Select(y => y.Id).ToList()) st.Push(c); _m.Remove(x); _gone[x] = now; }
            if (!quiet) Touch();
        }
        /// <summary>지운 것 되돌리기용: 하위까지 복사</summary>
        public List<Mark> Copy(string id) { var l = new List<Mark>(); var m = Get(id); if (m == null) return l; l.Add(m); foreach (var c in In(id)) l.AddRange(Copy(c.Id)); return l; }
        public void Restore(List<Mark> l) { foreach (var m in l) { m.Mod = J.Now; _m[m.Id] = m; _gone.Remove(m.Id); } Touch(); }
        public List<Mark> Search(string q, int max = 200) { var w = (q ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries); return _m.Values.Where(m => m.Url != null && w.All(x => m.Title.IndexOf(x, StringComparison.CurrentCultureIgnoreCase) >= 0 || m.Url.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0)).OrderByDescending(m => m.Mod).Take(max).ToList(); }
        public string PathOf(Mark m) { var l = new List<string>(); for (string p = m.Parent; p != null;) { if (IsRoot(p)) { l.Insert(0, RootName(p)); break; } var f = Get(p); if (f == null) break; l.Insert(0, f.Title); p = f.Parent; } return string.Join(" › ", l); }

        // ── 저장 · 합치기 ──
        public Dictionary<string, object> Json() => MiniJson.O("v", 1, "nodes", J.List(_m.Values.Select(x => (object)x.Json())), "gone", _gone.ToDictionary(k => k.Key, k => (object)k.Value));
        public void Save(bool force = false)
        {
            if (_path == null || (!_dirty && !force)) return; double old = J.Now - 180.0 * 86400000; foreach (var k in _gone.Where(x => x.Value < old).Select(x => x.Key).ToList()) _gone.Remove(k);
            if (Paths.Write(_path, MiniJson.Write(Json()))) _dirty = false;
        }
        /// <summary>다른 기기의 것과 합치기: 항목마다 나중에 고친 쪽이 이김. 지운 것도 시각을 비교. 바뀐 개수</summary>
        public int Merge(Dictionary<string, object> other)
        {
            int n = 0; double max = J.Now + 86400000;   // 시계가 많이 틀린 기기의 미래 시각은 믿지 않음
            var gone = other.O("gone").Where(k => k.Value is double).ToDictionary(k => k.Key, k => Math.Min((double)k.Value, max));
            foreach (var g in gone) { if (_gone.TryGetValue(g.Key, out double t) && t >= g.Value) continue; if (_m.TryGetValue(g.Key, out var m)) { if (m.Mod > g.Value) continue; _m.Remove(g.Key); n++; } _gone[g.Key] = g.Value; }
            foreach (var o in other.Objs("nodes"))
            {
                var x = Mark.From(o); if (x == null || IsRoot(x.Id)) continue; x.Mod = Math.Min(x.Mod, max);
                if (_gone.TryGetValue(x.Id, out double t)) { if (t >= x.Mod) continue; _gone.Remove(x.Id); }
                if (_m.TryGetValue(x.Id, out var m) && (m.Mod > x.Mod || (m.Mod == x.Mod && string.CompareOrdinal(MiniJson.Write(m.Json()), MiniJson.Write(x.Json())) >= 0))) continue;
                _m[x.Id] = x; n++;
            }
            if (n > 0) { Fix(); Touch(); }
            return n;
        }
        /// <summary>부모가 없거나 고리가 생긴 항목은 '그 밖의 북마크'로</summary>
        void Fix()
        {
            foreach (var m in _m.Values)
            {
                string p = m.Parent; int i = 0; bool bad = false;
                while (!IsRoot(p)) { var f = Get(p); if (f == null || !f.Folder || f.Id == m.Id || ++i > 200) { bad = true; break; } p = f.Parent; }
                if (bad) m.Parent = Other;
            }
        }

        // ── HTML (Netscape 형식) ──
        public string ExportHtml()
        {
            var sb = new StringBuilder("<!DOCTYPE NETSCAPE-Bookmark-file-1>\n<META HTTP-EQUIV=\"Content-Type\" CONTENT=\"text/html; charset=UTF-8\">\n<TITLE>Bookmarks</TITLE>\n<H1>Bookmarks</H1>\n<DL><p>\n"); string E(string s) => WebUtility.HtmlEncode(s ?? "");
            void Go(string p, string ind) { foreach (var m in In(p)) if (m.Folder) { sb.Append(ind).Append("<DT><H3 ADD_DATE=\"" + (long)(m.Added / 1000) + "\">" + E(m.Title) + "</H3>\n" + ind + "<DL><p>\n"); Go(m.Id, ind + "    "); sb.Append(ind + "</DL><p>\n"); } else sb.Append(ind).Append("<DT><A HREF=\"" + E(m.Url) + "\" ADD_DATE=\"" + (long)(m.Added / 1000) + "\"" + (m.Word.Length > 0 ? " SHORTCUTURL=\"" + E(m.Word) + "\"" : "") + ">" + E(m.Title) + "</A>\n"); }
            sb.Append("    <DT><H3 PERSONAL_TOOLBAR_FOLDER=\"true\">" + E(RootName(Bar)) + "</H3>\n    <DL><p>\n"); Go(Bar, "        "); sb.Append("    </DL><p>\n"); Go(Other, "    "); if (In(Phone).Count > 0) { sb.Append("    <DT><H3>" + E(RootName(Phone)) + "</H3>\n    <DL><p>\n"); Go(Phone, "        "); sb.Append("    </DL><p>\n"); }
            return sb.Append("</DL><p>\n").ToString();
        }
    }

    /// <summary>가져온 북마크 나무 (브라우저 종류와 상관없이)</summary>
    public sealed class Imported
    {
        public string Title = "", Url, Word = ""; public bool IsBar; public double Added; public readonly List<Imported> Kids = new List<Imported>();
        public int Count => Url != null ? 1 : Kids.Sum(k => k.Count);
    }

    public static class Importer
    {
        public sealed class Source { public string Name, Path, Kind; }
        /// <summary>이 PC 에 있는 브라우저의 북마크 파일 (북마크만. 비밀번호 · 쿠키는 읽지 않음)</summary>
        public static List<Source> Find()
        {
            var l = new List<Source>(); string lo = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), ro = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            void Chromium(string name, string dir, bool flat = false)
            {
                try
                {
                    if (!Directory.Exists(dir)) return;
                    if (File.Exists(Path.Combine(dir, "Bookmarks"))) l.Add(new Source { Name = name, Path = Path.Combine(dir, "Bookmarks"), Kind = "chromium" });
                    foreach (var p in Directory.GetDirectories(dir)) { string f = Path.Combine(p, "Bookmarks"), n = Path.GetFileName(p); if (File.Exists(f) && (n == "Default" || n.StartsWith("Profile "))) l.Add(new Source { Name = name + (n == "Default" ? "" : " · " + n), Path = f, Kind = "chromium" }); }
                }
                catch { }
            }
            Chromium("Chrome", Path.Combine(lo, @"Google\Chrome\User Data")); Chromium("Edge", Path.Combine(lo, @"Microsoft\Edge\User Data")); Chromium("Brave", Path.Combine(lo, @"BraveSoftware\Brave-Browser\User Data")); Chromium("Vivaldi", Path.Combine(lo, @"Vivaldi\User Data")); Chromium("Whale", Path.Combine(lo, @"Naver\Naver Whale\User Data")); Chromium("Chromium", Path.Combine(lo, @"Chromium\User Data"));
            Chromium("Opera", Path.Combine(ro, @"Opera Software\Opera Stable")); Chromium("Opera GX", Path.Combine(ro, @"Opera Software\Opera GX Stable"));
            try { string ff = Path.Combine(ro, @"Mozilla\Firefox\Profiles"); if (Directory.Exists(ff)) foreach (var p in Directory.GetDirectories(ff)) if (File.Exists(Path.Combine(p, "places.sqlite"))) l.Add(new Source { Name = "Firefox · " + Path.GetFileName(p).Split('.').Last(), Path = Path.Combine(p, "places.sqlite"), Kind = "firefox" }); } catch { }
            return l;
        }
        public static Imported Read(string path, string kind = null)
        {
            if (kind == null) { string n = Path.GetFileName(path).ToLowerInvariant(); kind = n.EndsWith(".sqlite") ? "firefox" : n.EndsWith(".html") || n.EndsWith(".htm") ? "html" : "chromium"; }
            if (kind == "firefox") return Firefox(path);
            using (var f = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) { if (f.Length > 200 * 1024 * 1024) throw new IOException(I18n.T("파일이 너무 큽니다.")); using (var r = new StreamReader(f, Encoding.UTF8)) { string t = r.ReadToEnd(); return kind == "html" || t.TrimStart().StartsWith("<") ? Html(t) : Chromium(t); } }
        }
        public static Imported Chromium(string json)
        {
            var root = new Imported(); var r = MiniJson.Obj(MiniJson.Parse(json)).O("roots");
            double T(string s) => double.TryParse(s, out double v) && v > 0 ? v / 1000 - 11644473600000 : 0;
            Imported Node(Dictionary<string, object> d) { var x = new Imported { Title = d.S("name"), Added = T(d.S("date_added")) }; if (d.S("type") == "url") { x.Url = d.S("url"); return x; } foreach (var c in d.Objs("children")) x.Kids.Add(Node(c)); return x; }
            foreach (var kv in r) if (kv.Value is Dictionary<string, object> d && d.S("type") == "folder") { var n = Node(d); if (n.Count == 0) continue; n.IsBar = kv.Key == "bookmark_bar"; if (kv.Key == "other") root.Kids.AddRange(n.Kids); else root.Kids.Add(n); }
            if (r.TryGetValue("custom_root", out var cr) && cr is Dictionary<string, object> co) foreach (var kv in co) if (kv.Value is Dictionary<string, object> d && d.S("type") == "folder" && kv.Key != "trash") { var n = Node(d); if (n.Count > 0) root.Kids.Add(n); }   // Opera
            return root;
        }
        static Imported Firefox(string path)
        {
            // 켜져 있는 Firefox 가 잠근 파일일 수 있어 복사본을 읽음 (끝나면 지움)
            string dir = Path.Combine(Path.GetTempPath(), "hn-import-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
            try
            {
                string tmp = Path.Combine(dir, "p.sqlite"); foreach (var s in new[] { "", "-wal" }) if (File.Exists(path + s)) using (var a = new FileStream(path + s, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)) using (var b = File.Create(tmp + s)) a.CopyTo(b);
                using (var db = new Db(tmp))
                {
                    var rows = db.All("SELECT b.id,b.parent,b.type,b.title,p.url,b.dateAdded,b.guid,k.keyword FROM moz_bookmarks b LEFT JOIN moz_places p ON p.id=b.fk LEFT JOIN moz_keywords k ON k.place_id=b.fk ORDER BY b.parent,b.position");
                    var by = rows.GroupBy(r => Convert.ToInt64(r[1])).ToDictionary(g => g.Key, g => g.ToList()); var root = new Imported();
                    Imported Node(object[] r, int depth) { var x = new Imported { Title = r[3] as string ?? "", Added = r[5] is long t ? t / 1000.0 : 0, Word = r[7] as string ?? "" }; if (Convert.ToInt64(r[2]) == 1) { x.Url = r[4] as string ?? ""; return x; } if (depth < 60 && by.TryGetValue(Convert.ToInt64(r[0]), out var k)) foreach (var c in k) if (Convert.ToInt64(c[2]) != 3) x.Kids.Add(Node(c, depth + 1)); return x; }
                    foreach (var g in new[] { "toolbar_____", "menu________", "unfiled_____", "mobile______" }) { var r = rows.FirstOrDefault(z => (string)z[6] == g); if (r == null) continue; var n = Node(r, 0); if (n.Count == 0) continue; n.IsBar = g[0] == 't'; if (n.IsBar) root.Kids.Add(n); else root.Kids.AddRange(n.Kids); }
                    return root;
                }
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }
        public static Imported Html(string s)
        {
            var root = new Imported(); var st = new Stack<Imported>(); st.Push(root); Imported folder = null; int i = 0;
            string Attr(string tag, string n) { int p = tag.IndexOf(n + "=\"", StringComparison.OrdinalIgnoreCase); if (p < 0) return ""; p += n.Length + 2; int e = tag.IndexOf('"', p); return e < 0 ? "" : WebUtility.HtmlDecode(tag.Substring(p, e - p)); }
            while (i < s.Length)
            {
                int a = s.IndexOf('<', i); if (a < 0) break; int e = s.IndexOf('>', a); if (e < 0) break; string tag = s.Substring(a + 1, e - a - 1), l = tag.ToLowerInvariant(); i = e + 1;
                if (l.StartsWith("h3") || l.StartsWith("a ")) { string end = l[0] == 'h' ? "</h3" : "</a"; int z = s.IndexOf(end, i, StringComparison.OrdinalIgnoreCase); if (z < 0) z = s.Length; string t = WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(s.Substring(i, z - i), "<[^>]*>", "")).Trim(); i = z; double.TryParse(Attr(tag, "add_date"), out double ad); var n = new Imported { Title = t, Added = ad * 1000 }; if (l[0] == 'a') { n.Url = Attr(tag, "href"); n.Word = Attr(tag, "shortcuturl"); } else { n.IsBar = l.Contains("personal_toolbar_folder=\"true\""); folder = n; } st.Peek().Kids.Add(n); }
                else if (l.StartsWith("dl")) { st.Push(folder ?? st.Peek()); folder = null; } else if (l.StartsWith("/dl") && st.Count > 1) st.Pop();
            }
            return root;
        }
        /// <summary>넣기. 막대 폴더는 내 막대에(비어 있지 않으면 폴더로), 나머지는 '이름에서 가져옴' 폴더에. 넣은 개수와 뺀 개수(이상한 주소)</summary>
        public static int Put(Bookmarks b, Imported r, string from, out int skipped)
        {
            int n = 0, sk = 0; bool barEmpty = b.In(Bookmarks.Bar).Count == 0; string box = null; string Box() => box ?? (box = b.Add(Bookmarks.Other, I18n.F("{0}에서 가져옴", from) + " " + DateTime.Now.ToString("yyyy-MM-dd"), null, -1, true).Id);
            void Go(Imported x, string p, int depth) { if (x.Url != null) { var m = b.Add(p, x.Title, x.Url, -1, true); if (m == null) { sk++; return; } if (x.Added > 0) m.Added = x.Added; m.Word = x.Word ?? ""; n++; return; } if (x.Count == 0 || depth > 60) return; var f = b.Add(p, x.Title, null, -1, true); foreach (var k in x.Kids) Go(k, f.Id, depth + 1); }
            foreach (var k in r.Kids) if (k.IsBar && barEmpty) foreach (var c in k.Kids) Go(c, Bookmarks.Bar, 0); else Go(k, Box(), 0);
            skipped = sk; b.Merge(new Dictionary<string, object>()); b.Changed0(); return n;
        }
    }
}
