// 개발 도구: 요청 규칙(막기 · 돌리기 · 머리글 바꾸기) · 기기 흉내 · 내 폴더 서버
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    /// <summary>요청 규칙. 한 줄에 하나:  block 무늬 · redirect 무늬 새주소 · set 무늬 머리글: 값 · remove 무늬 머리글</summary>
    public sealed class DevRules
    {
        public sealed class Act { public bool Block; public string To, Text; }
        sealed class Rule { public string Kind, Text, A, B; public Engine E; }
        readonly List<Rule> _r = new List<Rule>(); readonly Req _q = new Req(); public static DevRules Active; public readonly List<string> Bad = new List<string>();
        public static void Load() { var d = new DevRules(Opts.Str("dev.rules")); Active = d._r.Count > 0 ? d : null; }
        public DevRules(string text)
        {
            foreach (var l0 in (text ?? "").Split('\n'))
            {
                string l = l0.Trim(); if (l.Length == 0 || l[0] == '#') continue; var p = l.Split(new[] { ' ', '\t' }, 3, StringSplitOptions.RemoveEmptyEntries); string k = p[0].ToLowerInvariant(); var r = new Rule { Kind = k, Text = l };
                if (p.Length < 2 || !(k == "block" && p.Length == 2 || (k == "redirect" || k == "set" || k == "remove") && p.Length == 3)) { Bad.Add(l); continue; }
                r.E = Engine.Compile(new[] { new ListText { Id = "dev", Text = p[1].Contains("$") ? p[1] : p[1] + "$all" } }); if (r.E.NetRules == 0) { Bad.Add(l); continue; }
                if (k == "redirect") { r.A = p[2].Trim(); if (!Urls.IsWeb(r.A)) { Bad.Add(l); continue; } } else if (k == "set") { int c = p[2].IndexOf(':'); if (c <= 0) { Bad.Add(l); continue; } r.A = p[2].Substring(0, c).Trim(); r.B = p[2].Substring(c + 1).Trim(); } else if (k == "remove") r.A = p[2].Trim();
                if (r.Kind == "set" || r.Kind == "remove") if (!r.A.All(c => char.IsLetterOrDigit(c) || c == '-' || c == '_')) { Bad.Add(l); continue; } _r.Add(r);
            }
        }
        public Act Apply(string url, CoreWebView2WebResourceRequest rq, RType ty)
        {
            Act a = null; if (!_q.Set(url, "", ty)) return null; foreach (var r in _r) { if (!r.E.Check(_q).Block) continue; if (r.Kind == "block") return new Act { Block = true, Text = r.Text }; if (r.Kind == "redirect") { if (r.A == url) continue; return new Act { To = r.A, Text = r.Text }; } try { if (r.Kind == "set") rq.Headers.SetHeader(r.A, r.B); else if (rq.Headers.Contains(r.A)) rq.Headers.RemoveHeader(r.A); a = new Act { Text = r.Text }; } catch { } } return a;
        }
    }

    /// <summary>기기 · 망 흉내 (탭마다)</summary>
    public sealed class Emulation
    {
        public string Name = "", Ua; public int W, H; public double Dpr = 1; public bool Touch, Mobile, Offline; public int Delay; public double Down = -1, Up = -1;
        const string An = "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{v}.0.0.0 Mobile Safari/537.36", At = "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/{v}.0.0.0 Safari/537.36", Ip = "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1";
        public static readonly (string name, int w, int h, double dpr, bool mobile, string ua)[] Devices = { ("360 × 800 Android", 360, 800, 3, true, An), ("412 × 915 Android", 412, 915, 2.6, true, An), ("390 × 844 iPhone", 390, 844, 3, true, Ip), ("430 × 932 iPhone", 430, 932, 3, true, Ip), ("800 × 1280 Tablet", 800, 1280, 2, true, At), ("1280 × 800 Tablet", 1280, 800, 2, true, At), ("1024 × 1366 iPad", 1024, 1366, 2, true, "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15"), ("1366 × 768 Laptop", 1366, 768, 1, false, null), ("1920 × 1080 Desktop", 1920, 1080, 1, false, null) };
        public static readonly (string ko, double down, double up, int delay, bool off)[] Nets = { ("제한 없음", -1, -1, 0, false), ("빠른 4G", 1200, 600, 60, false), ("느린 4G", 180, 84, 150, false), ("3G", 50, 30, 400, false), ("오프라인", 0, 0, 0, true) };
        public static Emulation Device(int i) { var d = Devices[i]; string v = "159"; try { v = Web.Env.BrowserVersionString.Split('.')[0]; } catch { } return new Emulation { Name = d.name, W = d.w, H = d.h, Dpr = d.dpr, Mobile = d.mobile, Touch = d.mobile, Ua = d.ua?.Replace("{v}", v) }; }
        public async Task Apply(Tab t)
        {
            if (W > 0) { await t.Cdp("Emulation.setDeviceMetricsOverride", MiniJson.O("width", (double)W, "height", (double)H, "deviceScaleFactor", Dpr, "mobile", Mobile)); await t.Cdp("Emulation.setTouchEmulationEnabled", MiniJson.O("enabled", Touch, "maxTouchPoints", Touch ? 5.0 : 1.0)); } else { await t.Cdp("Emulation.clearDeviceMetricsOverride"); await t.Cdp("Emulation.setTouchEmulationEnabled", "{\"enabled\":false}"); }
            if (Ua != null) await t.Cdp("Emulation.setUserAgentOverride", MiniJson.O("userAgent", Ua, "platform", Ua.Contains("Android") ? "Linux armv81" : Ua.Contains("iPhone") ? "iPhone" : Ua.Contains("Mac") ? "MacIntel" : "Win32")); await t.NetLimit();
        }
    }

    /// <summary>고른 폴더를 http://127.0.0.1:포트 로 보여 주는 작은 서버 (읽기만, 이 PC 에서만)</summary>
    public sealed class FolderServer : IDisposable
    {
        public static readonly List<FolderServer> All = new List<FolderServer>(); public readonly string Dir; public readonly int Port; readonly TcpListener _l; volatile bool _stop; public string Url => "http://127.0.0.1:" + Port + "/";
        public FolderServer(string dir, int port = 0) { Dir = Path.GetFullPath(dir).TrimEnd('\\') + "\\"; _l = new TcpListener(IPAddress.Loopback, port); _l.Start(); Port = ((IPEndPoint)_l.LocalEndpoint).Port; All.Add(this); Task.Run(Loop); }
        async Task Loop() { while (!_stop) { TcpClient c; try { c = await _l.AcceptTcpClientAsync(); } catch { return; } _ = Task.Run(() => { try { using (c) Serve(c); } catch { } }); } }
        static readonly Dictionary<string, string> Mime = new Dictionary<string, string> { { ".html", "text/html; charset=utf-8" }, { ".htm", "text/html; charset=utf-8" }, { ".js", "text/javascript; charset=utf-8" }, { ".mjs", "text/javascript; charset=utf-8" }, { ".css", "text/css; charset=utf-8" }, { ".json", "application/json; charset=utf-8" }, { ".svg", "image/svg+xml" }, { ".png", "image/png" }, { ".jpg", "image/jpeg" }, { ".jpeg", "image/jpeg" }, { ".gif", "image/gif" }, { ".webp", "image/webp" }, { ".avif", "image/avif" }, { ".ico", "image/x-icon" }, { ".wasm", "application/wasm" }, { ".txt", "text/plain; charset=utf-8" }, { ".md", "text/plain; charset=utf-8" }, { ".mp4", "video/mp4" }, { ".webm", "video/webm" }, { ".mp3", "audio/mpeg" }, { ".woff2", "font/woff2" }, { ".woff", "font/woff" }, { ".ttf", "font/ttf" }, { ".pdf", "application/pdf" }, { ".xml", "text/xml; charset=utf-8" } };
        void Serve(TcpClient c)
        {
            c.ReceiveTimeout = c.SendTimeout = 15000; var s = c.GetStream(); var r = new StreamReader(s, Encoding.ASCII, false, 8192); string line = r.ReadLine(); if (line == null) return; string h, host = "", range = null; while (!string.IsNullOrEmpty(h = r.ReadLine())) { if (h.StartsWith("Host:", StringComparison.OrdinalIgnoreCase)) host = h.Substring(5).Trim(); else if (h.StartsWith("Range:", StringComparison.OrdinalIgnoreCase)) range = h.Substring(6).Trim(); }
            var p = line.Split(' '); void Send(string st, string type, byte[] b, string extra = "") { var hd = Encoding.ASCII.GetBytes("HTTP/1.1 " + st + "\r\nContent-Type: " + type + "\r\nContent-Length: " + b.Length + "\r\nCache-Control: no-store\r\nX-Content-Type-Options: nosniff\r\nConnection: close\r\n" + extra + "\r\n"); s.Write(hd, 0, hd.Length); if (p[0] != "HEAD") s.Write(b, 0, b.Length); }
            // 다른 사이트가 이름을 속여(DNS 다시 묶기) 읽지 못하게 Host 를 확인
            if (host != "127.0.0.1:" + Port && host != "localhost:" + Port) { Send("403 Forbidden", "text/plain", new byte[0]); return; } if (p.Length < 2 || (p[0] != "GET" && p[0] != "HEAD")) { Send("405 Method Not Allowed", "text/plain", new byte[0]); return; }
            string path = Uri.UnescapeDataString(p[1].Split('?')[0]).Replace('/', '\\').TrimStart('\\'); string f; try { f = Path.GetFullPath(Path.Combine(Dir, path)); } catch { Send("400 Bad Request", "text/plain", new byte[0]); return; } if (!(f + "\\").StartsWith(Dir, StringComparison.OrdinalIgnoreCase) || path.Contains(":")) { Send("403 Forbidden", "text/plain", new byte[0]); return; }
            if (Directory.Exists(f)) { if (!p[1].Split('?')[0].EndsWith("/")) { Send("302 Found", "text/plain", new byte[0], "Location: " + p[1].Split('?')[0] + "/\r\n"); return; } string ix = Path.Combine(f, "index.html"); if (File.Exists(ix)) f = ix; else { var sb = new StringBuilder("<!DOCTYPE html><meta charset=utf-8><meta name=viewport content='width=device-width'><title>" + WebUtility.HtmlEncode(path) + "</title><style>body{font:15px/1.8 sans-serif;margin:24px;color-scheme:light dark}a{text-decoration:none}</style><h3>/" + WebUtility.HtmlEncode(path.Replace('\\', '/')) + "</h3>"); if (path.Length > 0) sb.Append("<div><a href='../'>../</a></div>"); foreach (var d in Directory.GetDirectories(f)) { string n = Path.GetFileName(d); sb.Append("<div><a href='" + Uri.EscapeDataString(n) + "/'>" + WebUtility.HtmlEncode(n) + "/</a></div>"); } foreach (var d in Directory.GetFiles(f)) { string n = Path.GetFileName(d); sb.Append("<div><a href='" + Uri.EscapeDataString(n) + "'>" + WebUtility.HtmlEncode(n) + "</a></div>"); } Send("200 OK", "text/html; charset=utf-8", Encoding.UTF8.GetBytes(sb.ToString())); return; } }
            if (!File.Exists(f)) { Send("404 Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("404 " + p[1])); return; }
            if (!Mime.TryGetValue(Path.GetExtension(f).ToLowerInvariant(), out var mt)) mt = "application/octet-stream";
            using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                long a = 0, b = fs.Length - 1; bool part = false; if (range != null && range.StartsWith("bytes=")) { var q = range.Substring(6).Split('-'); if (q.Length == 2 && !range.Contains(",")) { if (q[0].Length == 0 && long.TryParse(q[1], out long suf)) { a = Math.Max(0, fs.Length - suf); part = true; } else if (long.TryParse(q[0], out long x)) { a = x; if (long.TryParse(q[1], out long y)) b = Math.Min(b, y); part = true; } } if (part && (a > b || a < 0)) { Send("416 Range Not Satisfiable", "text/plain", new byte[0]); return; } }
                var hd = Encoding.ASCII.GetBytes("HTTP/1.1 " + (part ? "206 Partial Content" : "200 OK") + "\r\nContent-Type: " + mt + "\r\nContent-Length: " + (b - a + 1) + "\r\nAccept-Ranges: bytes\r\n" + (part ? "Content-Range: bytes " + a + "-" + b + "/" + fs.Length + "\r\n" : "") + "Cache-Control: no-store\r\nConnection: close\r\n\r\n"); s.Write(hd, 0, hd.Length); if (p[0] == "HEAD") return; fs.Position = a; var buf = new byte[65536]; long left = b - a + 1; while (left > 0) { int n = fs.Read(buf, 0, (int)Math.Min(buf.Length, left)); if (n <= 0) break; s.Write(buf, 0, n); left -= n; }
            }
        }
        public void Dispose() { _stop = true; try { _l.Stop(); } catch { } All.Remove(this); }
        /// <summary>이 PC 에서 열려 있는 흔한 개발 서버 포트</summary>
        public static List<int> Running() { var want = new HashSet<int> { 80, 3000, 3001, 4000, 4200, 4321, 5000, 5173, 5174, 5500, 6006, 7000, 8000, 8080, 8081, 8088, 8443, 8787, 8888, 9000, 9090, 1313, 1420, 19006 }; try { return System.Net.NetworkInformation.IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners().Select(x => x.Port).Distinct().Where(p => want.Contains(p)).OrderBy(p => p).ToList(); } catch { return new List<int>(); } }
    }
}
