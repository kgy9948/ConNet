// 저장 바탕: 폴더 위치 · 안전한 파일 쓰기 · Windows 에 든 SQLite(winsqlite3) · JSON 도우미
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using NowKit;

namespace ConNet
{
    public static class Paths
    {
        static string _engine; static bool _test;
        /// <summary>--data 폴더: 설정 · 기록 · 엔진 자료를 모두 그 폴더에 (시험 · 휴대용)</summary>
        public static void Override(string dir) { dir = Path.GetFullPath(dir); Directory.CreateDirectory(dir); typeof(Kit).GetField("_data", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, dir); _engine = Path.Combine(dir, "engine"); _test = true; }
        public static bool Overridden => _test;
        public static string Data => Kit.DataDir;
        /// <summary>엔진(Chromium) 자료: 캐시가 커서 로밍되지 않는 로컬 폴더에</summary>
        public static string Engine => _engine ?? (_engine = Kit.Portable ? Path.Combine(Kit.DataDir, "engine") : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NAMU.LABS", "ConNet"));
        public static string Lists => Dir(Path.Combine(Data, "lists"));
        public static string Dir(string d) { try { Directory.CreateDirectory(d); } catch { } return d; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHGetKnownFolderPath([MarshalAs(UnmanagedType.LPStruct)] Guid id, uint f, IntPtr t, out IntPtr p);
        public static string Downloads
        {
            get
            {
                string s = Kit.Get("dl.dir"); if (s.Length > 0 && Directory.Exists(s)) return s;
                if (_test) return Dir(Path.Combine(Data, "downloads"));
                try { if (SHGetKnownFolderPath(new Guid("374DE290-123F-4565-9164-39C4925E467B"), 0, IntPtr.Zero, out var p) == 0) { s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p); if (Directory.Exists(s)) return s; } } catch { }
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            }
        }
        /// <summary>쓰는 중에 꺼져도 옛 파일이 남게: 임시 파일에 다 쓴 뒤 바꿔 끼움. 앞의 것은 .bak</summary>
        public static bool Write(string path, string text)
        {
            try
            {
                string tmp = path + ".tmp"; using (var f = new FileStream(tmp, FileMode.Create)) { var b = new UTF8Encoding(false).GetBytes(text); f.Write(b, 0, b.Length); f.Flush(true); }
                if (File.Exists(path)) File.Replace(tmp, path, path + ".bak", true); else File.Move(tmp, path); return true;
            }
            catch (Exception ex) { Kit.Log("저장 실패 " + Path.GetFileName(path) + ": " + ex.Message); return false; }
        }
        /// <summary>JSON 읽기. 깨졌으면 .bak 으로</summary>
        public static Dictionary<string, object> ReadJson(string path)
        {
            foreach (var p in new[] { path, path + ".bak" }) try { if (File.Exists(p) && MiniJson.Obj(MiniJson.Parse(File.ReadAllText(p, Encoding.UTF8))) is Dictionary<string, object> d) return d; } catch { }
            return new Dictionary<string, object>();
        }
        public static string SafeName(string s, string def = "file")
        {
            var sb = new StringBuilder(); foreach (char c in s ?? "") sb.Append(c < 32 || "<>:\"/\\|?*".IndexOf(c) >= 0 || (c >= 0x202A && c <= 0x202E) || (c >= 0x2066 && c <= 0x2069) ? '_' : c);
            s = sb.ToString().Trim(' ', '.'); if (s.Length > 150) { string e = Path.GetExtension(s); if (e.Length > 12) e = ""; s = s.Substring(0, 150 - e.Length) + e; }
            string stem = s.Split('.')[0].ToUpperInvariant(); if (new[] { "CON", "PRN", "AUX", "NUL" }.Contains(stem) || (stem.Length == 4 && (stem.StartsWith("COM") || stem.StartsWith("LPT")) && char.IsDigit(stem[3]))) s = "_" + s;
            return s.Length == 0 ? def : s;
        }
        public static string Unique(string path) { if (!File.Exists(path) && !Directory.Exists(path)) return path; string d = Path.GetDirectoryName(path), n = Path.GetFileNameWithoutExtension(path), e = Path.GetExtension(path); for (int i = 1; ; i++) { string p = Path.Combine(d, n + " (" + i + ")" + e); if (!File.Exists(p) && !Directory.Exists(p)) return p; } }
    }

    /// <summary>MiniJson 값 꺼내기</summary>
    public static class J
    {
        public static string S(this Dictionary<string, object> d, string k, string def = "") => d != null && d.TryGetValue(k, out var v) && v is string s ? s : def;
        public static double N(this Dictionary<string, object> d, string k, double def = 0) => d != null && d.TryGetValue(k, out var v) && v is double n ? n : def;
        public static bool B(this Dictionary<string, object> d, string k, bool def = false) => d != null && d.TryGetValue(k, out var v) && v is bool b ? b : def;
        public static List<object> L(this Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) && v is List<object> l ? l : new List<object>();
        public static Dictionary<string, object> O(this Dictionary<string, object> d, string k) => d != null && d.TryGetValue(k, out var v) && v is Dictionary<string, object> o ? o : new Dictionary<string, object>();
        public static IEnumerable<Dictionary<string, object>> Objs(this Dictionary<string, object> d, string k) => d.L(k).OfType<Dictionary<string, object>>();
        public static List<string> Strs(this Dictionary<string, object> d, string k) => d.L(k).OfType<string>().ToList();
        public static List<object> List<T>(IEnumerable<T> s) => s.Cast<object>().ToList();
        static readonly DateTime E = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        public static double Now => Math.Floor((DateTime.UtcNow - E).TotalMilliseconds);
        public static DateTime Time(double ms) => E.AddMilliseconds(Math.Max(0, Math.Min(ms, 4e12))).ToLocalTime();
        public static double Ms(DateTime t) => Math.Floor((t.ToUniversalTime() - E).TotalMilliseconds);
    }

    /// <summary>Windows 10 이상에 들어 있는 SQLite. 한 연결을 잠가 가며 씀</summary>
    public sealed class Db : IDisposable
    {
        const string L = "winsqlite3.dll";
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_open_v2(byte[] f, out IntPtr db, int flags, IntPtr vfs);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_close_v2(IntPtr db);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_prepare_v2(IntPtr db, byte[] sql, int n, out IntPtr st, IntPtr tail);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_step(IntPtr st);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_finalize(IntPtr st);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_bind_text(IntPtr st, int i, byte[] v, int n, IntPtr d);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_bind_int64(IntPtr st, int i, long v);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_bind_double(IntPtr st, int i, double v);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_bind_null(IntPtr st, int i);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_column_count(IntPtr st);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_column_type(IntPtr st, int i);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern long sqlite3_column_int64(IntPtr st, int i);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern double sqlite3_column_double(IntPtr st, int i);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern IntPtr sqlite3_column_text(IntPtr st, int i);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_column_bytes(IntPtr st, int i);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern IntPtr sqlite3_errmsg(IntPtr db);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern long sqlite3_last_insert_rowid(IntPtr db);
        [DllImport(L, CallingConvention = CallingConvention.StdCall)] static extern int sqlite3_busy_timeout(IntPtr db, int ms);
        IntPtr _db; readonly object _lock = new object();
        static byte[] U(string s) => Encoding.UTF8.GetBytes(s + "\0");
        public Db(string path, bool readOnly = false)
        {
            int r = sqlite3_open_v2(U(path), out _db, readOnly ? 1 : 6, IntPtr.Zero); if (r != 0) { string m = Err(); sqlite3_close_v2(_db); _db = IntPtr.Zero; throw new IOException("sqlite: " + m); }
            sqlite3_busy_timeout(_db, 2000);
        }
        string Err() { var p = sqlite3_errmsg(_db); if (p == IntPtr.Zero) return "?"; int n = 0; while (Marshal.ReadByte(p, n) != 0) n++; var b = new byte[n]; Marshal.Copy(p, b, 0, n); return Encoding.UTF8.GetString(b); }
        /// <summary>한 줄씩 콜백 (true 를 돌려주면 멈춤). 바뀐 값은 ? 로만 넣음</summary>
        public void Each(string sql, Func<object[], bool> row, params object[] a)
        {
            lock (_lock)
            {
                if (_db == IntPtr.Zero) return; var s = U(sql);
                if (sqlite3_prepare_v2(_db, s, s.Length, out var st, IntPtr.Zero) != 0) throw new IOException("sqlite: " + Err());
                try
                {
                    for (int i = 0; i < a.Length; i++)
                        if (a[i] == null) sqlite3_bind_null(st, i + 1); else if (a[i] is string t) { var b = Encoding.UTF8.GetBytes(t); sqlite3_bind_text(st, i + 1, b.Length == 0 ? new byte[1] : b, b.Length, new IntPtr(-1)); } else if (a[i] is double d && d != Math.Floor(d)) sqlite3_bind_double(st, i + 1, d); else sqlite3_bind_int64(st, i + 1, Convert.ToInt64(a[i]));
                    while (true)
                    {
                        int r = sqlite3_step(st); if (r == 101) return; if (r != 100) throw new IOException("sqlite: " + Err()); if (row == null) continue;
                        var v = new object[sqlite3_column_count(st)];
                        for (int i = 0; i < v.Length; i++) switch (sqlite3_column_type(st, i)) { case 1: v[i] = sqlite3_column_int64(st, i); break; case 2: v[i] = sqlite3_column_double(st, i); break; case 5: v[i] = null; break; default: { var p = sqlite3_column_text(st, i); int n = sqlite3_column_bytes(st, i); var b = new byte[n]; if (n > 0) Marshal.Copy(p, b, 0, n); v[i] = Encoding.UTF8.GetString(b); break; } }
                        if (row(v)) return;
                    }
                }
                finally { sqlite3_finalize(st); }
            }
        }
        public void Exec(string sql, params object[] a) => Each(sql, null, a);
        public long Insert(string sql, params object[] a) { lock (_lock) { Each(sql, null, a); return sqlite3_last_insert_rowid(_db); } }
        public List<object[]> All(string sql, params object[] a) { var l = new List<object[]>(); Each(sql, r => { l.Add(r); return false; }, a); return l; }
        public object One(string sql, params object[] a) { object o = null; Each(sql, r => { o = r[0]; return true; }, a); return o; }
        public void Tx(Action a) { lock (_lock) { Exec("BEGIN"); try { a(); Exec("COMMIT"); } catch { try { Exec("ROLLBACK"); } catch { } throw; } } }
        public void Dispose() { lock (_lock) { if (_db != IntPtr.Zero) sqlite3_close_v2(_db); _db = IntPtr.Zero; } }
    }
}
