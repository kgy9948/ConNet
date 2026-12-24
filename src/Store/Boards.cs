// 모음판: 페이지에서 모은 글 · 그림 · 링크 · 표의 줄 · 쪽지 (형식은 FORMATS.md 8). 그림은 받은 그대로 파일로 두고 다시 받지 않음
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Board { public string Id, Name; public double M; }
    public sealed class BoardItem
    {
        public string Id, B, K, Text = "", Href = "", File = "", Url = "", Title = ""; public double M, At, Pos; public List<string> Cols = new List<string>(), Heads = new List<string>(); public Dictionary<string, object> Spot;
        public static readonly string[] Kinds = { "text", "image", "link", "row", "note" }; static readonly Regex IdRx = new Regex("^[A-Za-z0-9]{1,24}$"), FileRx = new Regex(@"^[0-9a-f]{64}\.(png|jpg|webp|gif)$");
        static string C(string s, int n) => s.Length > n ? s.Substring(0, n) : s; public static bool IdOk(string s) => IdRx.IsMatch(s); public static bool FileOk(string s) => FileRx.IsMatch(s);
        /// <summary>모르는 종류 · 빈 것 · 이상한 값이면 null</summary>
        public static BoardItem Read(Dictionary<string, object> o)
        {
            var i = new BoardItem { Id = o.S("id"), B = o.S("b"), K = o.S("k"), M = o.N("m"), At = o.N("at"), Pos = o.N("pos"), Text = C(o.S("text").Replace("\r\n", "\n").Trim(), 50000), Title = C(o.S("title").Trim(), 300), File = o.S("file") }; string u = o.S("url"), h = o.S("href"); if (Urls.IsWeb(u) && u.Length <= 8000) i.Url = u; if (Urls.IsWeb(h) && h.Length <= 8000) i.Href = h;
            i.Cols = o.Strs("cols").Take(60).Select(x => C(x.Trim(), 2000)).ToList(); i.Heads = o.Strs("heads").Take(60).Select(x => C(x.Trim(), 200)).ToList(); if (i.Heads.Count != i.Cols.Count) i.Heads.Clear(); if (double.IsNaN(i.Pos) || double.IsInfinity(i.Pos)) i.Pos = 0;
            if (!IdOk(i.Id) || !IdOk(i.B) || !Kinds.Contains(i.K)) return null; if (i.File.Length > 0 && !FileOk(i.File)) i.File = ""; if (i.K == "image" && i.File.Length == 0 || i.K == "link" && i.Href.Length == 0 || i.K == "row" && i.Cols.All(x => x.Length == 0) || i.K == "text" && i.Text.Length == 0) return null;
            var s = o.O("spot"); if (i.Url.Length > 0 && s.Count > 0) i.Spot = MiniJson.O("q", C(s.S("q"), 200), "pre", C(s.S("pre"), 30), "post", C(s.S("post"), 30), "sel", C(s.S("sel"), 400), "y", Math.Max(0, Math.Min(1e7, s.N("y")))); return i;
        }
        public Dictionary<string, object> Json() { var o = MiniJson.O("id", Id, "b", B, "m", M, "at", At, "k", K, "pos", Pos); void P(string k, string v) { if (v.Length > 0) o[k] = v; } P("text", Text); P("href", Href); P("file", File); P("url", Url); P("title", Title); if (Cols.Count > 0) o["cols"] = J.List(Cols); if (Heads.Count > 0) o["heads"] = J.List(Heads); if (Spot != null) o["spot"] = Spot; return o; }
    }

    public sealed class Boards
    {
        readonly string _d, _p; public readonly List<Board> L = new List<Board>(); public readonly List<BoardItem> All = new List<BoardItem>(); readonly Dictionary<string, double> _gone = new Dictionary<string, double>(); public event Action Changed; string _cur = ""; List<BoardItem> _undo; Board _undoB;
        public Boards(string dir)
        {
            _d = dir; _p = Path.Combine(dir, "board.json"); var d = Paths.ReadJson(_p); Load(d); foreach (var g in d.O("gone")) if (g.Value is double t) _gone[g.Key] = t; _cur = d.S("cur");
            try { if (Directory.Exists(Files)) { var use = new HashSet<string>(All.Select(i => i.File)); foreach (var f in Directory.GetFiles(Files)) if (!use.Contains(Path.GetFileName(f)) && All.Count + _gone.Count > 0) File.Delete(f); } } catch { }
        }
        public string Files => Path.Combine(_d, "files"); public string PathOf(string file) => BoardItem.FileOk(file) ? Path.Combine(Files, file) : null;
        static string NewId() => Guid.NewGuid().ToString("N").Substring(0, 10);
        void Load(Dictionary<string, object> d) { foreach (var b in d.Objs("boards")) if (BoardItem.IdOk(b.S("id")) && L.All(x => x.Id != b.S("id"))) L.Add(new Board { Id = b.S("id"), Name = Name(b.S("name")), M = b.N("m") }); foreach (var o in d.Objs("items")) { var i = BoardItem.Read(o); if (i != null && L.Any(b => b.Id == i.B) && All.All(x => x.Id != i.Id)) All.Add(i); } }
        static string Name(string s) { s = Regex.Replace(s ?? "", @"\s+", " ").Trim(); return s.Length > 60 ? s.Substring(0, 60) : s; }
        public Board Cur { get { var b = L.FirstOrDefault(x => x.Id == _cur) ?? L.FirstOrDefault(); if (b == null) { L.Add(b = new Board { Id = NewId(), Name = I18n.T("내 모음"), M = J.Now }); _cur = b.Id; } return b; } }
        public void Pick(string id) { if (L.All(b => b.Id != id) || _cur == id) return; _cur = id; Save(); }
        public Board Make(string name) { name = Name(name); if (name.Length == 0 || L.Count >= 200) return null; var b = new Board { Id = NewId(), Name = name, M = J.Now }; L.Add(b); _cur = b.Id; Save(); return b; }
        public void Rename(string id, string name) { var b = L.FirstOrDefault(x => x.Id == id); name = Name(name); if (b == null || name.Length == 0) return; b.Name = name; b.M = J.Now; Save(); }
        public void Drop(string id) { var b = L.FirstOrDefault(x => x.Id == id); if (b == null) return; _undo = All.Where(i => i.B == id).ToList(); _undoB = b; foreach (var i in _undo) { All.Remove(i); _gone[i.Id] = J.Now; } L.Remove(b); _gone[id] = J.Now; Save(); }
        public List<BoardItem> In(string b) => All.Where(i => i.B == b).OrderBy(i => i.Pos).ThenBy(i => i.At).ToList();
        /// <summary>그림의 진짜 종류 (이름이나 서버의 말이 아니라 내용으로)</summary>
        public static string Kind(byte[] b) { bool A(int at, string s) => b.Length >= at + s.Length && Encoding.ASCII.GetString(b, at, s.Length) == s; return b == null || b.Length < 12 ? null : b[0] == 0x89 && A(1, "PNG") ? "png" : b[0] == 0xFF && b[1] == 0xD8 ? "jpg" : A(0, "GIF8") ? "gif" : A(0, "RIFF") && A(8, "WEBP") ? "webp" : null; }
        /// <summary>그림을 넣고 파일 이름을 돌려줌. 쓸 수 없는 종류면 null</summary>
        public string Put(byte[] b) { string k = Kind(b); if (k == null || b.Length > 40000000) return null; string n; using (var h = SHA256.Create()) n = string.Concat(h.ComputeHash(b).Select(x => x.ToString("x2"))) + "." + k; Directory.CreateDirectory(Files); string p = Path.Combine(Files, n); if (!File.Exists(p)) { File.WriteAllBytes(p + ".tmp", b); File.Move(p + ".tmp", p); } return n; }
        public BoardItem Add(Dictionary<string, object> o, string board = null) { if (All.Count >= 20000) return null; var b = L.FirstOrDefault(x => x.Id == board) ?? Cur; o["id"] = NewId(); o["b"] = b.Id; o["m"] = o["at"] = J.Now; o["pos"] = All.Where(i => i.B == b.Id).Select(i => i.Pos).DefaultIfEmpty(0).Max() + 1; var n = BoardItem.Read(o); if (n == null) return null; All.Add(n); Save(); return n; }
        public bool Edit(string id, string text) { var i = All.FirstOrDefault(x => x.Id == id); if (i == null) return false; var o = i.Json(); o["text"] = text ?? ""; o["m"] = J.Now; var n = BoardItem.Read(o); if (n == null) return false; All[All.IndexOf(i)] = n; Save(); return true; }
        /// <summary>자리 옮기기: before 앞으로 (빈 값이면 맨 뒤). 다른 모음판이면 그쪽으로</summary>
        public void Move(IEnumerable<string> ids, string board, string before)
        {
            if (L.All(b => b.Id != board)) return; foreach (var id in ids) { var i = All.FirstOrDefault(x => x.Id == id); if (i == null) continue; var l = In(board).Where(x => x != i).ToList(); int at = string.IsNullOrEmpty(before) ? l.Count : l.FindIndex(x => x.Id == before); if (at < 0) at = l.Count; double a = at > 0 ? l[at - 1].Pos : l.Count > 0 ? l[0].Pos - 2 : 0, z = at < l.Count ? l[at].Pos : a + 2; if (!(a < (a + z) / 2 && (a + z) / 2 < z)) { double k = 1; foreach (var x in l) { x.Pos = k++; x.M = J.Now; } a = at; z = at + 1; } i.B = board; i.Pos = (a + z) / 2; i.M = J.Now; } Save();
        }
        public void Remove(IEnumerable<string> ids) { var s = new HashSet<string>(ids); var l = All.Where(i => s.Contains(i.Id)).ToList(); if (l.Count == 0) return; _undo = l; _undoB = null; foreach (var i in l) { All.Remove(i); _gone[i.Id] = J.Now; } Save(); }
        public bool Undo() { if (_undo == null) return false; if (_undoB != null) { _undoB.M = J.Now; L.Add(_undoB); _gone.Remove(_undoB.Id); _cur = _undoB.Id; } foreach (var i in _undo) { i.M = J.Now; All.Add(i); _gone.Remove(i.Id); } _undo = null; _undoB = null; Save(); return true; }
        public Dictionary<string, object> Json(string only = null) => MiniJson.O("v", 1, "kind", "connet-board", "boards", J.List(L.Where(b => only == null || b.Id == only).Select(b => (object)MiniJson.O("id", b.Id, "name", b.Name, "m", b.M))), "items", J.List(All.Where(i => only == null || i.B == only).Select(i => (object)i.Json())), "gone", only != null ? new Dictionary<string, object>() : _gone.ToDictionary(x => x.Key, x => (object)x.Value));
        void Save() { foreach (var k in _gone.Where(x => J.Now - x.Value > 180 * 86400000.0).Select(x => x.Key).ToList()) _gone.Remove(k); var d = Json(); d["cur"] = _cur; Directory.CreateDirectory(_d); Paths.Write(_p, MiniJson.Write(d)); Changed?.Invoke(); }

        // ── 파일 ──
        public void Export(string path, string board)
        {
            string tmp = path + ".tmp"; using (var z = new ZipArchive(new FileStream(tmp, FileMode.Create), ZipArchiveMode.Create)) { using (var s = z.CreateEntry("board.json").Open()) { var b = new UTF8Encoding(false).GetBytes(MiniJson.Write(Json(board))); s.Write(b, 0, b.Length); } foreach (var f in All.Where(i => i.B == board && i.File.Length > 0).Select(i => i.File).Distinct()) if (File.Exists(PathOf(f))) using (var s = z.CreateEntry("files/" + f, CompressionLevel.NoCompression).Open()) using (var r = File.OpenRead(PathOf(f))) r.CopyTo(s); }
            if (File.Exists(path)) File.Delete(path); File.Move(tmp, path);
        }
        public static Dictionary<string, object> Peek(string path) { try { using (var z = ZipFile.OpenRead(path)) { var e = z.GetEntry("board.json"); if (e == null || e.Length > 60000000) return null; using (var r = new StreamReader(e.Open(), Encoding.UTF8)) { var d = MiniJson.Obj(MiniJson.Parse(r.ReadToEnd())); return d != null && d.S("kind") == "connet-board" ? d : null; } } } catch { return null; } }
        /// <summary>파일의 모음판을 더함. 같은 것은 나중에 고친 쪽</summary>
        public int Import(string path)
        {
            var d = Peek(path); if (d == null) return 0; int n = 0; foreach (var o in d.Objs("boards").Take(200)) { string id = o.S("id"); if (!BoardItem.IdOk(id)) continue; var b = L.FirstOrDefault(x => x.Id == id); if (b == null) { L.Add(new Board { Id = id, Name = Name(o.S("name")), M = o.N("m") }); _gone.Remove(id); } else if (b.M < o.N("m")) { b.Name = Name(o.S("name")); b.M = o.N("m"); } _cur = id; }
            using (var z = ZipFile.OpenRead(path)) foreach (var o in d.Objs("items").Take(20000))
            {
                var i = BoardItem.Read(o); if (i == null || L.All(b => b.Id != i.B)) continue; var old = All.FirstOrDefault(x => x.Id == i.Id); if (old != null && old.M >= i.M) continue;
                if (i.File.Length > 0 && !File.Exists(PathOf(i.File))) { var e = z.GetEntry("files/" + i.File); if (e == null || e.Length > 40000000) continue; using (var ms = new MemoryStream()) { using (var s = e.Open()) s.CopyTo(ms); if (Put(ms.ToArray()) != i.File) continue; } }   // 이름은 내용의 지문이라 다르면 버림
                if (old != null) All[All.IndexOf(old)] = i; else All.Add(i); _gone.Remove(i.Id); n++;
            }
            Save(); return n;
        }
        static string When(double t) => J.Time(t).ToString("yyyy-MM-dd HH:mm"); static string Cell(string s) => Regex.Replace(s, @"\s*\n\s*", " ").Replace("|", "\\|"); static string Md(string s) => Regex.Replace(s, @"([\\`*_\[\]<>])", "\\$1"); static string MdUrl(string u) => u.Replace("(", "%28").Replace(")", "%29").Replace(" ", "%20");
        public string Markdown(string board, string dir)
        {
            var b = new StringBuilder("# " + Md(L.First(x => x.Id == board).Name) + "\n"); foreach (var i in In(board)) { b.Append('\n'); switch (i.K) { case "row": var h = i.Heads.Count > 0 ? i.Heads : i.Cols.Select(x => "").ToList(); b.Append("| " + string.Join(" | ", h.Select(x => Cell(Md(x)))) + " |\n|" + string.Concat(h.Select(x => " --- |")) + "\n| " + string.Join(" | ", i.Cols.Select(x => Cell(Md(x)))) + " |\n"); break; case "image": b.Append("![" + Md(i.Text.Replace("\n", " ")) + "](" + MdUrl(dir) + "/" + i.File + ")\n"); break; case "link": b.Append("[" + Md(i.Text.Length > 0 ? i.Text.Replace("\n", " ") : i.Href) + "](" + MdUrl(i.Href) + ")\n"); break; case "text": b.Append(string.Join("\n", i.Text.Split('\n').Select(x => "> " + Md(x))) + "\n"); break; default: b.Append(Md(i.Text) + "\n"); break; } if (i.Url.Length > 0) b.Append("\n[" + Md(i.Title.Length > 0 ? i.Title : Urls.Host(i.Url)) + "](" + MdUrl(i.Url) + ") · " + When(i.At) + "\n"); } return b.ToString();
        }
        public string Html(string board)
        {
            string E(string s) => WebUtility.HtmlEncode(s).Replace("\n", "<br>"); string nm = L.First(x => x.Id == board).Name; var b = new StringBuilder("<!DOCTYPE html>\n<html lang=\"" + (I18n.En ? "en" : "ko") + "\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width\"><meta name=\"referrer\" content=\"no-referrer\"><title>" + E(nm) + "</title><style>:root{color-scheme:light dark}body{font:15px/1.6 'Segoe UI','Malgun Gothic',sans-serif;max-width:820px;margin:32px auto;padding:0 16px}article{border-top:1px solid #8885;padding:14px 0}img{max-width:100%;height:auto}table{border-collapse:collapse}td,th{border:1px solid #8886;padding:4px 10px;text-align:left}footer{font-size:12px;opacity:.75}</style></head><body><h1>" + E(nm) + "</h1>\n");
            foreach (var i in In(board)) { b.Append("<article>"); switch (i.K) { case "row": b.Append("<table>" + (i.Heads.Count > 0 ? "<tr>" + string.Concat(i.Heads.Select(x => "<th>" + E(x) + "</th>")) + "</tr>" : "") + "<tr>" + string.Concat(i.Cols.Select(x => "<td>" + E(x) + "</td>")) + "</tr></table>"); break; case "image": { string p = PathOf(i.File); if (File.Exists(p)) { string x = Path.GetExtension(p).Substring(1); b.Append("<img alt=\"" + E(i.Text) + "\" src=\"data:image/" + (x == "jpg" ? "jpeg" : x) + ";base64," + Convert.ToBase64String(File.ReadAllBytes(p)) + "\">"); } break; } case "link": b.Append("<a href=\"" + E(i.Href) + "\">" + E(i.Text.Length > 0 ? i.Text : i.Href) + "</a>"); break; case "text": b.Append("<blockquote>" + E(i.Text) + "</blockquote>"); break; default: b.Append("<p>" + E(i.Text) + "</p>"); break; } if (i.Url.Length > 0) b.Append("<footer><a href=\"" + E(i.Url) + "\">" + E(i.Title.Length > 0 ? i.Title : Urls.Host(i.Url)) + "</a> · " + When(i.At) + "</footer>"); b.Append("</article>\n"); } return b.Append("</body></html>\n").ToString();
        }
        /// <summary>표 프로그램에서 수식으로 읽힐 글은 앞에 ' 를 붙임 (숫자는 그대로)</summary>
        static string Q(string s) { if (s.Length > 0 && "=+-@\t".IndexOf(s[0]) >= 0 && !double.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out _)) s = "'" + s; return s.IndexOfAny(new[] { ',', '"', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
        public string Csv(string board)
        {
            var l = In(board); var hs = new List<string>(); string H(BoardItem i, int n) => i.Heads.Count > 0 && i.Heads[n].Length > 0 ? i.Heads[n] : I18n.F("{0}번째 칸", n + 1); foreach (var i in l) for (int n = 0; n < i.Cols.Count; n++) if (!hs.Contains(H(i, n))) hs.Add(H(i, n)); bool other = l.Any(i => i.K != "row"); var top = (other ? new[] { I18n.T("글"), I18n.T("주소") } : new string[0]).Concat(hs).Concat(new[] { I18n.T("출처"), I18n.T("모은 때") });
            var b = new StringBuilder(string.Join(",", top.Select(Q)) + "\r\n"); foreach (var i in l) { var r = new List<string>(); if (other) { r.Add(i.Text); r.Add(i.Href); } foreach (var h in hs) { int n = Enumerable.Range(0, i.Cols.Count).FirstOrDefault(k => H(i, k) == h, -1); r.Add(n < 0 ? "" : i.Cols[n]); } r.Add(i.Url); r.Add(When(i.At)); b.Append(string.Join(",", r.Select(Q)) + "\r\n"); } return b.ToString();
        }
    }
    static class SeqX { public static int FirstOrDefault(this IEnumerable<int> l, Func<int, bool> f, int def) { foreach (int x in l) if (f(x)) return x; return def; } }
}
