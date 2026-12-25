// 웹 화면이 있는 Now 앱 찾기. 이 PC: 앱이 적어 둔 포트 파일, 없으면 우리 프로그램이 연 포트에 GET / 한 번. 집 네트워크: 앱마다 정해 둔 찾기 인사에 답한 것만(사용자가 목록을 열 때).
// 다른 기기의 포트를 훑지 않고, 집 네트워크 밖으로는 아무것도 보내지 않음
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class NowSite
    {
        public string Name = "", What = "", Url = "", Device = "", Print = "", Exe = ""; public bool Here, Own, On = true, Vouched; public int Port;   // Here: 이 PC · Own: 사용자가 넣음 · Print: 앱이 알려 준 인증서 지문 · Vouched: 이 PC 의 우리 프로그램이 연 포트임을 확인함
        public string Key => NowWeb.KeyOf(Url); public Dictionary<string, object> Json() => MiniJson.O("name", Name, "what", What, "url", Url, "device", Device, "here", Here, "own", Own, "on", On, "port", (double)Port, "https", Url.StartsWith("https:"), "known", NowWeb.Trusted(Key) != null);
    }
    public static class NowWeb
    {
        public static List<NowSite> Local = new List<NowSite>(), Lan = new List<NowSite>(); public static event Action Changed; static readonly object _l = new object(); static DateTime _at = DateTime.MinValue; static bool _run; public static bool Searching; public static DateTime LanAt = DateTime.MinValue;
        public static string KeyOf(string url) { try { var u = new Uri(url); return u.Host.ToLowerInvariant() + ":" + u.Port; } catch { return ""; } }

        // ── 이 PC ──
        sealed class Seen { public int Pid; public NowSite S; public DateTime At; } static readonly Dictionary<string, Seen> _seen = new Dictionary<string, Seen>();
        /// <summary>새 탭 화면 · 주소 칸 · 목록이 부름. 방금 살폈으면 그대로</summary>
        public static void Look(bool now = false) { if (!Opts.On("now.on")) { if (Local.Count > 0) { Local = new List<NowSite>(); Changed?.Invoke(); } return; } lock (_l) { if (_run || !now && (DateTime.UtcNow - _at).TotalSeconds < 15) return; _run = true; } Task.Run(() => { var l = new List<NowSite>(); try { l = Scan(); } catch (Exception ex) { Kit.Log("Now 앱 찾기: " + ex.Message); } lock (_l) { _run = false; _at = DateTime.UtcNow; } App.Post(() => { bool same = Local.Select(x => x.Name + x.Url).SequenceEqual(l.Select(x => x.Name + x.Url)); Local = l; if (!same || now) Changed?.Invoke(); }); }); }
        public static List<NowSite> Scan()
        {
            if (FakeHere != null) return FakeHere(); var l = new List<NowSite>(); var owned = PortFile.OwnedPorts(); int me = Process.GetCurrentProcess().Id; var done = new HashSet<string>();
            foreach (var a in PortFile.Read(null, owned)) foreach (var p in a.Ports) { if (p.Proto != "tcp") continue; string k = PortFile.Key("tcp", p.Port, a.Pid); if (p.Owned) done.Add(k); if (!p.Owned || p.WebPath == null || a.Pid == me) continue; l.Add(new NowSite { Here = true, Vouched = true, Name = p.WebTitle.Length > 0 ? p.WebTitle : a.Name.Length > 0 ? a.Name : a.Id, What = p.Text(I18n.En), Port = p.Port, Url = p.Url(), Exe = a.Exe }); }
            // 포트 파일을 쓰지 않는 앱: 우리 프로그램이 연 포트에 한 번만 물어봄 (같은 프로그램이면 다시 묻지 않음)
            var exe = new Dictionary<int, string>(); var ask = new List<(string k, int port, int pid)>(); foreach (var k in owned.Where(x => x.StartsWith("tcp:") && !done.Contains(x))) { var q = k.Split(':'); int port = int.Parse(q[1]), pid = int.Parse(q[2]); if (pid == me || pid < 8) continue; if (!exe.TryGetValue(pid, out var e)) { string f = PortFile.ExeOf(pid); exe[pid] = e = Ours(f) ? f : ""; } if (e.Length > 0) ask.Add((k, port, pid)); }
            foreach (var k in _seen.Keys.Where(k => !ask.Any(a => a.k == k)).ToList()) _seen.Remove(k);
            Parallel.ForEach(ask.Take(24), new ParallelOptions { MaxDegreeOfParallelism = 4 }, a => { Seen s; lock (_seen) _seen.TryGetValue(a.k, out s); if (s == null || s.S == null && (DateTime.UtcNow - s.At).TotalMinutes > 2) { s = new Seen { Pid = a.pid, S = Ask(a.port, exe[a.pid]), At = DateTime.UtcNow }; lock (_seen) _seen[a.k] = s; } if (s.S != null) lock (l) l.Add(s.S); });
            /* 한 프로그램이 같은 화면을 여러 문으로 열면(인터넷용 · 안에서만 쓰는 임의 포트) 하나만 */ return l.GroupBy(x => x.Exe + "|" + x.Name + "|" + x.What).Select(g => g.OrderBy(x => x.Port).First()).OrderBy(x => x.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(x => x.Port).ToList();
        }
        static readonly Dictionary<string, bool> _ours = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase); static bool Ours(string f) { if (string.IsNullOrEmpty(f) || f.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase)) return false; if (!_ours.TryGetValue(f, out bool b)) { if (_ours.Count > 2000) _ours.Clear(); _ours[f] = b = PortFile.IsOurs(f); } return b; }
        static NowSite Ask(int port, string exe) { foreach (bool tls in new[] { false, true }) { var r = Get("127.0.0.1", port, tls); if (r == null) continue; string pn = ""; try { pn = FileVersionInfo.GetVersionInfo(exe).ProductName ?? ""; } catch { } string name = PortFile.Clean(pn.Trim().Length > 0 ? pn : Path.GetFileNameWithoutExtension(exe), 40), t = PortFile.Clean(r.Value.title, 60); return new NowSite { Here = true, Vouched = true, Name = name, What = t.Length > 0 && t != name ? t : r.Value.code == 401 ? I18n.T("로그인해야 볼 수 있음") : "", Port = port, Url = (tls ? "https" : "http") + "://127.0.0.1:" + port + "/", Exe = exe }; } return null; }
        /// <summary>GET / 한 번. 웹 화면(HTML · 로그인 요구 · 다른 길로 안내)이면 제목</summary>
        static (int code, string title)? Get(string host, int port, bool tls)
        {
            try
            {
                using (var c = new TcpClient()) { if (!c.ConnectAsync(host, port).Wait(600)) return null; c.ReceiveTimeout = c.SendTimeout = 1500; Stream s = c.GetStream(); if (tls) { var ssl = new SslStream(s, false, (a, b, d, e) => true); if (!ssl.AuthenticateAsClientAsync(host, null, SslProtocols.Tls12, false).Wait(1500)) return null; s = ssl; }
                    var q = Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: " + host + ":" + port + "\r\nAccept: text/html\r\nUser-Agent: ConNet\r\nConnection: close\r\n\r\n"); s.Write(q, 0, q.Length); var m = new MemoryStream(); var b2 = new byte[8192]; var sw = Stopwatch.StartNew(); while (m.Length < 65536 && sw.ElapsedMilliseconds < 2000) { int n; try { n = s.Read(b2, 0, b2.Length); } catch { break; } if (n <= 0) break; m.Write(b2, 0, n); }
                    string x = Encoding.UTF8.GetString(m.ToArray()); var h = Regex.Match(x, @"^HTTP/1\.[01] (\d{3})"); if (!h.Success) return null; int code = int.Parse(h.Groups[1].Value); int cut = x.IndexOf("\r\n\r\n"); string hd = cut > 0 ? x.Substring(0, cut) : x; bool html = Regex.IsMatch(hd, @"(?im)^content-type:\s*text/html"); if (!(code == 200 && html || code >= 301 && code <= 308 && code != 304 || code == 401 && Regex.IsMatch(hd, "(?im)^www-authenticate:"))) return null; var t = Regex.Match(x, @"<title[^>]*>([^<]{1,200})</title>", RegexOptions.IgnoreCase); return (code, t.Success ? WebUtility.HtmlDecode(t.Groups[1].Value) : ""); }
            } catch { return null; }
        }

        // ── 집 네트워크: 앱마다 정해 둔 인사 ── (받는 앱의 소스에 맞춤: 파일 서버 7981 · 원격 48301 · 게임 스트리밍 mDNS)
        public static Func<List<NowSite>> FakeHere; public static Func<List<IPAddress>> FakeNets; public static int[] FakePorts;   // 시험
        static List<IPAddress> Nets() { if (FakeNets != null) return FakeNets(); var l = new List<IPAddress>(); try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback) foreach (var u in n.GetIPProperties().UnicastAddresses) if (u.Address.AddressFamily == AddressFamily.InterNetwork && Urls.IsLocal(u.Address.ToString()) && u.IPv4Mask != null) { byte[] a = u.Address.GetAddressBytes(), k = u.IPv4Mask.GetAddressBytes(); if (k[0] == 0) continue; for (int i = 0; i < 4; i++) a[i] |= (byte)~k[i]; l.Add(new IPAddress(a)); } } catch { } return l.Distinct().ToList(); }
        static HashSet<string> Mine() { var s = new HashSet<string>(); if (FakeNets != null) return s; try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) foreach (var u in n.GetIPProperties().UnicastAddresses) s.Add(u.Address.ToString()); } catch { } return s; }
        public static async Task<int> Search(int ms = 2200)
        {
            if (Searching) return Lan.Count; Searching = true; App.Post(() => Changed?.Invoke()); try
            {
                var got = new List<NowSite>(); var mine = Mine(); void Put(NowSite s) { lock (got) if (!got.Any(x => x.Url == s.Url)) got.Add(s); }
                await Task.WhenAll(Hello(FakePorts?[0] ?? 7981, "NOWDISCOVER1", ms, (ip, o) => { if (mine.Contains(ip)) return; string app = PortFile.Clean(New(o.S("app"), "SyncPier"), 30), dev = PortFile.Clean(o.S("name"), 40); int web = P(o, "web"), dav = P(o, "dav"); if (web > 0) Put(new NowSite { Name = app, What = I18n.T("관리 화면"), Device = dev, Port = web, Url = (o.B("webTls") ? "https" : "http") + "://" + ip + ":" + web + "/", Print = Hex(o.S("webFp")) }); if (dav > 0) Put(new NowSite { Name = app, What = I18n.T("파일 보기"), Device = dev, Port = dav, Url = (o.B("davTls") ? "https" : "http") + "://" + ip + ":" + dav + "/", Print = Hex(o.S("fp")) }); }),
                    Hello(FakePorts?[1] ?? 48301, "REMOTENOW_DISCOVER", ms, (ip, o) => { int p = P(o, "port"); if (mine.Contains(ip) || p == 0) return; Put(new NowSite { Name = PortFile.Clean(New(o.S("app"), "FarHand"), 30), What = I18n.T("원격 화면"), Device = PortFile.Clean(o.S("name"), 40), Port = p, Url = "https://" + ip + ":" + p + "/", Print = Hex(o.S("fp")) }); }), FakeNets != null ? Task.FromResult(0) : Mdns(ms, (ip, name, p) => { if (mine.Contains(ip) || p >= 65535) return; Put(new NowSite { Name = "StreamOn", What = I18n.T("관리 화면"), Device = PortFile.Clean(name, 40), Port = p + 1, Url = "https://" + ip + ":" + (p + 1) + "/" }); }));
                // 게임 스트리밍 인사는 다른 프로그램도 쓰므로 웹 화면 제목으로 우리 것인지 확인
                var check = got.Where(x => x.Name == "StreamOn").ToList(); foreach (var c in check) { var r = await Task.Run(() => Get(new Uri(c.Url).Host, c.Port, true)); if (r == null || r.Value.code != 401 && r.Value.title.IndexOf("PlayNow", StringComparison.OrdinalIgnoreCase) < 0 && r.Value.title.IndexOf("StreamOn", StringComparison.OrdinalIgnoreCase) < 0) lock (got) got.Remove(c); }
                App.Post(() => { Lan = got.OrderBy(x => x.Device).ThenBy(x => x.Name).ToList(); LanAt = DateTime.UtcNow; }); return got.Count;
            }
            finally { App.Post(() => { Searching = false; Changed?.Invoke(); }); }
        }
        /// <summary>인사에는 옛 이름이 적혀 옴 (기기끼리의 약속이라 그대로 둔 것): 화면에는 새 이름으로</summary>
        static string New(string a, string none) => a.Length == 0 ? none : a == "SNCNow" ? "SyncPier" : a == "RemoteNow" ? "FarHand" : a;
        static int P(Dictionary<string, object> o, string k) { double d = o.N(k); return d >= 1 && d <= 65535 ? (int)d : 0; } public static string Hex(string s) { s = Regex.Replace(s ?? "", "[^0-9A-Fa-f]", "").ToUpperInvariant(); return s.Length == 64 ? s : ""; }
        static async Task Hello(int port, string word, int ms, Action<string, Dictionary<string, object>> got)
        {
            try { using (var u = new UdpClient(AddressFamily.InterNetwork)) { u.EnableBroadcast = true; u.Client.Bind(new IPEndPoint(FakeNets != null ? IPAddress.Loopback : IPAddress.Any, 0)); try { u.Client.IOControl(unchecked((int)0x9800000C), new byte[4], null); } catch { } var b = Encoding.ASCII.GetBytes(word); var end = DateTime.UtcNow.AddMilliseconds(ms); async Task Say() { foreach (var n in Nets()) try { await u.SendAsync(b, b.Length, new IPEndPoint(n, port)); } catch { } }
                    await Say(); bool twice = false; var rx = u.ReceiveAsync(); int seen = 0; while (DateTime.UtcNow < end && seen < 200) { if (await Task.WhenAny(rx, Task.Delay(250)) != rx) { if (!twice && (end - DateTime.UtcNow).TotalMilliseconds < ms * .6) { twice = true; await Say(); } continue; } var r = await rx; seen++; string ip = r.RemoteEndPoint.Address.ToString(); if (r.Buffer.Length < 4096 && Urls.IsLocal(ip)) { Dictionary<string, object> o = null; try { o = MiniJson.Obj(MiniJson.Parse(Encoding.UTF8.GetString(r.Buffer))); } catch { } if (o != null) got(ip, o); } rx = u.ReceiveAsync(); } _ = rx.ContinueWith(t => { var _e = t.Exception; }); } }
            catch (Exception ex) { Kit.Log("Now 앱 찾기 " + port + ": " + ex.Message); }
        }
        static async Task Mdns(int ms, Action<string, string, int> got)
        {
            try { using (var u = new UdpClient(AddressFamily.InterNetwork)) { u.Client.Bind(new IPEndPoint(IPAddress.Any, 0)); var q = new List<byte> { 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0 }; foreach (var s in new[] { "_nvstream", "_tcp", "local" }) { q.Add((byte)s.Length); q.AddRange(Encoding.ASCII.GetBytes(s)); } q.AddRange(new byte[] { 0, 0, 12, 0x80, 1 }); var b = q.ToArray(); await u.SendAsync(b, b.Length, new IPEndPoint(IPAddress.Parse("224.0.0.251"), 5353)); var end = DateTime.UtcNow.AddMilliseconds(ms); var rx = u.ReceiveAsync(); while (DateTime.UtcNow < end) { if (await Task.WhenAny(rx, Task.Delay(250)) != rx) continue; var r = await rx; string ip = r.RemoteEndPoint.Address.ToString(); if (Urls.IsLocal(ip)) try { var (name, port) = Srv(r.Buffer); if (port > 0) got(ip, name, port); } catch { } rx = u.ReceiveAsync(); } _ = rx.ContinueWith(t => { var _e = t.Exception; }); } } catch (Exception ex) { Kit.Log("mDNS: " + ex.Message); }
        }
        /// <summary>mDNS 답에서 _nvstream._tcp 의 이름과 포트</summary>
        public static (string, int) Srv(byte[] b)
        {
            int U(int i) => b[i] << 8 | b[i + 1]; string Nm(ref int i) { var s = new List<string>(); int p = i, n = 0; bool j = false; while (b[p] != 0 && n++ < 40) { if ((b[p] & 0xC0) == 0xC0) { int to = (b[p] & 0x3F) << 8 | b[p + 1]; if (!j) i = p + 2; j = true; p = to; } else { s.Add(Encoding.UTF8.GetString(b, p + 1, b[p])); p += b[p] + 1; } } if (!j) i = p + 1; return string.Join(".", s); }
            int at = 12; for (int k = U(4); k > 0; k--) { Nm(ref at); at += 4; } for (int k = Math.Min(60, U(6) + U(8) + U(10)); k > 0 && at < b.Length; k--) { string n = Nm(ref at); int ty = U(at), len = U(at + 8); at += 10; if (ty == 33 && n.IndexOf("._nvstream._tcp", StringComparison.OrdinalIgnoreCase) > 0) return (n.Substring(0, n.IndexOf("._nvstream", StringComparison.OrdinalIgnoreCase)), U(at + 4)); at += len; } return ("", 0);
        }

        // ── 사용자가 넣은 것 · 인증서 지문 ──
        public static List<NowSite> Own() { var l = new List<NowSite>(); try { foreach (var o in (MiniJson.Parse(Opts.Str("now.list")) as List<object> ?? new List<object>()).OfType<Dictionary<string, object>>()) if (Urls.IsWeb(o.S("u"))) l.Add(new NowSite { Own = true, Name = o.S("n"), Url = o.S("u"), Device = Urls.Host(o.S("u")), Port = new Uri(o.S("u")).Port }); } catch { } return l; }
        public static bool AddOwn(string name, string url) { url = Urls.FromInput((url ?? "").Trim()); if (url == null || !Urls.IsWeb(url) || !Urls.IsLocal(Urls.Host(url))) return false; var l = Own().Where(x => x.Url != url).ToList(); l.Add(new NowSite { Name = PortFile.Clean(string.IsNullOrWhiteSpace(name) ? Urls.Pretty(url) : name, 40), Url = url }); Save(l); return true; } public static void DropOwn(string url) => Save(Own().Where(x => x.Url != url).ToList()); static void Save(List<NowSite> l) { Opts.Set("now.list", MiniJson.Write(J.List(l.Take(60).Select(x => (object)MiniJson.O("n", x.Name, "u", x.Url))))); Changed?.Invoke(); }
        public static List<NowSite> All() => Local.Concat(Lan).Concat(Own()).ToList(); public static NowSite Find(string key) => All().FirstOrDefault(x => x.Key == key);
        static Dictionary<string, object> Trust0() { try { return MiniJson.Obj(MiniJson.Parse(Opts.Str("now.trust"))) ?? new Dictionary<string, object>(); } catch { return new Dictionary<string, object>(); } }
        public static string Trusted(string key) { string s = Trust0().S(key); return s.Length == 64 ? s : null; } public static void Trust(string key, string print) { var d = Trust0(); if (print == null) d.Remove(key); else d[key] = print; while (d.Count > 100) d.Remove(d.Keys.First()); Opts.Set("now.trust", MiniJson.Write(d)); }
        public static string PrintOf(byte[] raw) { using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(raw)).Replace("-", ""); } public static string Short(string p) => p == null || p.Length < 16 ? "?" : string.Join(" ", Enumerable.Range(0, 4).Select(i => p.Substring(i * 4, 4))) + " …";
        /// <summary>직접 만든 인증서를 쓰는 주소. ok 그대로 엶 · new 처음 봄 · changed 지난번과 다름 · none 우리 목록에 없음</summary>
        public static string Judge(string key, string print, bool save = true)
        {
            string old = Trusted(key); if (old != null) return old == print ? "ok" : "changed"; var s = Find(key); if (s == null) return "none"; if (s.Print.Length == 64) { if (s.Print != print) return "changed"; if (save) Trust(key, print); return "ok"; }
            if (s.Here && s.Vouched && Alive(s)) { if (save) Trust(key, print); return "ok"; } return "new";   // 이 PC 의 우리 프로그램이 정말 그 포트를 열고 있으면 처음 한 번은 믿고 기억함
        }
        static bool Alive(NowSite s) { try { return PortFile.OwnedPorts().Any(k => { var q = k.Split(':'); return q[0] == "tcp" && q[1] == s.Port.ToString() && string.Equals(PortFile.ExeOf(int.Parse(q[2])), s.Exe, StringComparison.OrdinalIgnoreCase); }) && PortFile.IsOurs(s.Exe); } catch { return false; } }
        /// <summary>주소 칸: "now" 나 앱 이름의 앞부분</summary>
        public static IEnumerable<NowSite> Match(string q) { if (!Opts.On("now.on") || q.Length < 2) return new NowSite[0]; bool all = string.Equals(q, "now", StringComparison.OrdinalIgnoreCase); return All().Where(s => all || (s.Name + " " + s.Device + " " + s.What).Split(' ').Any(w => w.StartsWith(q, StringComparison.CurrentCultureIgnoreCase))).Take(5); }
        public static void Drop() { Lan = new List<NowSite>(); }
    }
}
