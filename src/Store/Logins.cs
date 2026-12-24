// 저장한 비밀번호: 프로필마다 파일 하나(logins.dat). Windows 계정 열쇠(DPAPI)로 통째로 잠그고, 비밀번호는 그 안에서 한 번 더 잠가 쓸 때만 풂.
// 다른 PC · 다른 Windows 계정에서는 풀리지 않음. 기록(log) · 동기화 · 백업 파일에는 넣지 않음
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Login { public string Id, Origin, User = ""; public byte[] Pw; public double T, Used; public string Host => Urls.Host(Origin); }

    public sealed class Logins
    {
        static readonly byte[] SaltA = Encoding.UTF8.GetBytes("ConNet.logins.1"), SaltB = Encoding.UTF8.GetBytes("ConNet.logins.2");
        readonly string _path; List<Login> _l; readonly HashSet<string> _never = new HashSet<string>(); public event Action Changed;
        /// <summary>파일은 있는데 풀 수 없음 (다른 PC · 다른 계정에서 가져온 폴더)</summary>
        public bool Locked { get; private set; }
        public Logins(string path) { _path = path; }
        public List<Login> All { get { if (_l == null) Load(); return _l; } } public IEnumerable<string> Never { get { var _ = All; return _never.OrderBy(x => x); } }

        void Load()
        {
            _l = new List<Login>(); foreach (var p in new[] { _path, _path + ".bak" })
            {
                if (!File.Exists(p)) continue; byte[] b = null; try { b = ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(p).Trim()), SaltA, DataProtectionScope.CurrentUser); var d = MiniJson.Obj(MiniJson.Parse(Encoding.UTF8.GetString(b))); if (d == null) continue;
                    foreach (var o in d.Objs("l")) { if (!Ok(o.S("o"))) continue; _l.Add(new Login { Id = o.S("id"), Origin = o.S("o"), User = o.S("u"), Pw = Convert.FromBase64String(o.S("p")), T = o.N("t"), Used = o.N("n") }); } foreach (var s in d.Strs("never")) _never.Add(s); Locked = false; return; }
                catch (Exception ex) { Locked = true; Kit.Log("비밀번호 파일을 풀 수 없음: " + ex.GetType().Name); } finally { if (b != null) Array.Clear(b, 0, b.Length); }
            }
        }
        bool Save()
        {
            if (Locked) { try { File.Move(_path, _path + ".locked-" + DateTime.Now.ToString("yyyyMMddHHmmss")); File.Delete(_path + ".bak"); } catch { } Locked = false; }
            var b = Encoding.UTF8.GetBytes(MiniJson.Write(MiniJson.O("l", J.List(_l.Select(x => (object)MiniJson.O("id", x.Id, "o", x.Origin, "u", x.User, "p", Convert.ToBase64String(x.Pw), "t", x.T, "n", x.Used))), "never", J.List(_never)))); bool ok = Paths.Write(_path, Convert.ToBase64String(ProtectedData.Protect(b, SaltA, DataProtectionScope.CurrentUser))); Array.Clear(b, 0, b.Length); Changed?.Invoke(); return ok;
        }
        static byte[] Seal(string pw) => ProtectedData.Protect(Encoding.UTF8.GetBytes(pw), SaltB, DataProtectionScope.CurrentUser);
        public static string Open(Login x) { try { return Encoding.UTF8.GetString(ProtectedData.Unprotect(x.Pw, SaltB, DataProtectionScope.CurrentUser)); } catch { return null; } }

        public static bool Ok(string origin) => System.Text.RegularExpressions.Regex.IsMatch(origin ?? "", @"^https?://[^/\s@]{1,253}$");
        /// <summary>적어 넣은 주소 → 출처. "example.com" 처럼 적으면 https 로</summary>
        public static string Tidy(string s) { s = (s ?? "").Trim(); if (s.Length == 0) return null; if (!s.Contains("://")) s = "https://" + s; string o = Urls.Origin(s); return Ok(o) && Urls.Host(o).Length > 0 ? o : null; }
        public Login Get(string id) => All.FirstOrDefault(x => x.Id == id);
        /// <summary>이 페이지에 채울 수 있는 것: 같은 출처가 먼저, 다음은 같은 사이트의 다른 이름(둘 다 https 일 때만)</summary>
        public List<Login> For(string origin)
        {
            if (!Ok(origin)) return new List<Login>(); var a = All.Where(x => x.Origin == origin).OrderByDescending(x => x.Used).ToList(); if (!origin.StartsWith("https://")) return a; string host = Urls.Host(origin), site = Psl.Site(host); if (site.Length == 0 || Urls.IsLocal(host)) return a;
            return a.Concat(All.Where(x => x.Origin != origin && x.Origin.StartsWith("https://") && Psl.Site(x.Host) == site && !a.Any(y => y.User == x.User)).OrderByDescending(x => x.Used)).ToList();
        }
        /// <summary>0 = 새 것 · 1 = 비밀번호가 바뀜 · 2 = 이미 있음</summary>
        public int Compare(string origin, string user, string pw) { var x = All.FirstOrDefault(y => y.Origin == origin && y.User == user); return x == null ? For(origin).Any(y => y.User == user && Open(y) == pw) ? 2 : 0 : Open(x) == pw ? 2 : 1; }
        public Login Put(string origin, string user, string pw, string id = null)
        {
            if (!Ok(origin) || string.IsNullOrEmpty(pw) || pw.Length > 2000) return null; user = user ?? ""; if (user.Length > 300) user = user.Substring(0, 300); var x = (id != null ? Get(id) : null) ?? All.FirstOrDefault(y => y.Origin == origin && y.User == user); if (x == null) All.Add(x = new Login { Id = Guid.NewGuid().ToString("N").Substring(0, 12), T = J.Now });
            All.RemoveAll(y => y != x && y.Origin == origin && y.User == user); x.Origin = origin; x.User = user; x.Pw = Seal(pw); x.Used = J.Now; return Save() ? x : null;
        }
        public void Touch(Login x) { x.Used = J.Now; Save(); }
        public void Del(string id) { if (All.RemoveAll(x => x.Id == id) > 0) Save(); }
        public bool IsNever(string origin) { var _ = All; return _never.Contains(origin); }
        public void SetNever(string origin, bool on) { var _ = All; if (Ok(origin) && (on ? _never.Add(origin) : _never.Remove(origin))) Save(); }
        /// <summary>그 시각 뒤에 저장한 것을 지움 (0 = 모두)</summary>
        public void Clear(double from) { if (All.RemoveAll(x => x.T >= from) > 0 || Locked) Save(); try { File.Delete(_path + ".bak"); } catch { } }

        /// <summary>다른 브라우저가 내보낸 CSV (name,url,username,password …). 넣은 개수</summary>
        public int Import(string csv)
        {
            var rows = Csv(csv); if (rows.Count < 2) return 0; var h = rows[0].Select(x => x.Trim().Trim('\uFEFF').ToLowerInvariant()).ToList(); int Col(params string[] n) => h.FindIndex(x => n.Contains(x)); int u = Col("url", "login_uri", "website", "web site"), us = Col("username", "login_username", "user", "login"), p = Col("password", "login_password"); if (u < 0 || p < 0) return -1; int c = 0;
            foreach (var r in rows.Skip(1).Take(20000)) { string G(int i) => i >= 0 && i < r.Count ? r[i] : ""; string o = Tidy(G(u)); if (o == null || G(p).Length == 0) continue; var x = All.FirstOrDefault(y => y.Origin == o && y.User == G(us)); if (x == null) All.Add(x = new Login { Id = Guid.NewGuid().ToString("N").Substring(0, 12), T = J.Now, Origin = o, User = G(us) }); x.Pw = Seal(G(p)); c++; }
            if (c > 0) Save(); return c;
        }
        /// <summary>다른 브라우저가 읽는 CSV. 암호화되지 않음</summary>
        public string Export() { string Q(string v) => "\"" + (v ?? "").Replace("\"", "\"\"") + "\""; var b = new StringBuilder("name,url,username,password\r\n"); foreach (var x in All.OrderBy(y => y.Host)) b.Append(Q(x.Host)).Append(',').Append(Q(x.Origin + "/")).Append(',').Append(Q(x.User)).Append(',').Append(Q(Open(x))).Append("\r\n"); return b.ToString(); }
        public static List<List<string>> Csv(string s)
        {
            var all = new List<List<string>>(); var row = new List<string>(); var b = new StringBuilder(); bool q = false; void Cell() { row.Add(b.ToString()); b.Clear(); } void Row() { Cell(); if (row.Count > 1 || row[0].Length > 0) all.Add(row); row = new List<string>(); }
            for (int i = 0; i < s.Length; i++) { char c = s[i]; if (q) { if (c == '"') { if (i + 1 < s.Length && s[i + 1] == '"') { b.Append('"'); i++; } else q = false; } else b.Append(c); } else if (c == '"') q = true; else if (c == ',') Cell(); else if (c == '\n') Row(); else if (c != '\r') b.Append(c); }
            if (b.Length > 0 || row.Count > 0) Row(); return all;
        }
        /// <summary>강한 비밀번호: 헷갈리는 글자(0 O 1 l I)를 빼고 대소문자 · 숫자 · 기호를 모두 넣음</summary>
        public static string Strong(int n = 18)
        {
            string[] k = { "ABCDEFGHJKLMNPQRSTUVWXYZ", "abcdefghijkmnpqrstuvwxyz", "23456789", "-_!@#%+=" }; string all = string.Concat(k); using (var r = RandomNumberGenerator.Create())
            {
                int Next(int m) { var b = new byte[4]; uint lim = uint.MaxValue - uint.MaxValue % (uint)m, v; do { r.GetBytes(b); v = BitConverter.ToUInt32(b, 0); } while (v >= lim); return (int)(v % (uint)m); }
                while (true) { var c = new char[n]; for (int i = 0; i < n; i++) c[i] = all[Next(all.Length)]; if (k.All(z => c.Any(x => z.IndexOf(x) >= 0)) && char.IsLetter(c[0])) return new string(c); }
            }
        }
    }
}
