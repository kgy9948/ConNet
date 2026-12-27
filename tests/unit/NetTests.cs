using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ConNet.Net;

namespace ConNet.Unit
{
    static class NetTests
    {
        static X509Certificate2 _cert; static X509Certificate2 Cert { get { if (_cert != null) return _cert; using (var k = RSA.Create(2048)) { var r = new CertificateRequest("CN=test.example", k, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); using (var c = r.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(2))) return _cert = new X509Certificate2(c.Export(X509ContentType.Pfx, "x"), "x", X509KeyStorageFlags.Exportable); } } }
        /// <summary>TLS 서버. look: 첫 조각을 보고 끊을까. 답은 fn(요청 머리, 몸)</summary>
        sealed class Srv : IDisposable
        {
            readonly TcpListener _l = new TcpListener(IPAddress.Loopback, 0); public int Port, Hits, Cuts; public Func<byte[], bool> Look; public Func<string, byte[], byte[]> Fn = (h, b) => Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Length: 2\r\nConnection: close\r\n\r\nok");
            public Srv() { _l.Start(); Port = ((IPEndPoint)_l.LocalEndpoint).Port; Task.Run(async () => { while (true) { Socket s; try { s = await _l.AcceptSocketAsync(); } catch { return; } _ = Task.Run(() => One(s)); } }); }
            async Task One(Socket s)
            {
                try
                {
                    var first = new byte[70000]; int n = s.Receive(first, 0, first.Length, SocketFlags.Peek); if (Look != null && Look(first.Take(n).ToArray())) { Cuts++; s.LingerState = new LingerOption(true, 0); s.Dispose(); return; } Hits++;
                    using (var t = new SslStream(new NetworkStream(s, true))) { await t.AuthenticateAsServerAsync(Cert, false, SslProtocols.Tls12, false); while (true) { var b = new byte[65536]; int k = 0, e = -1; while (e < 0) { int r = await t.ReadAsync(b, k, b.Length - k); if (r <= 0) return; k += r; e = Encoding.ASCII.GetString(b, 0, k).IndexOf("\r\n\r\n"); } string h = Encoding.ASCII.GetString(b, 0, e); int len = 0; foreach (var x in h.Split('\n')) if (x.StartsWith("Content-Length:")) len = int.Parse(x.Substring(15).Trim()); while (k < e + 4 + len) k += await t.ReadAsync(b, k, b.Length - k); var o = Fn(h, b.Skip(e + 4).Take(len).ToArray()); if (o == null) return; await t.WriteAsync(o, 0, o.Length); if (h.StartsWith("GET")) return; } }
                }
                catch { }
            }
            public void Dispose() { try { _l.Stop(); } catch { } }
        }
        static byte[] HelloOf(string name) { byte[] got = null; var l = new TcpListener(IPAddress.Loopback, 0); l.Start(); var t = Task.Run(() => { using (var s = l.AcceptSocket()) { var b = new byte[9000]; int n = s.Receive(b); got = b.Take(n).ToArray(); } }); try { using (var c = new TcpClient()) { c.Connect(IPAddress.Loopback, ((IPEndPoint)l.LocalEndpoint).Port); using (var x = new SslStream(c.GetStream())) x.AuthenticateAsClient(name, null, SslProtocols.Tls12, false); } } catch { } t.Wait(3000); l.Stop(); return got; }
        static bool Shows(byte[] b, string name) => Encoding.ASCII.GetString(b).Contains(name);

        public static void Names()
        {
            var b = HelloOf("www.test-site.co.kr"); T0.Eq(Hello.Name(b, b.Length, out int at, out int n, out int need), "www.test-site.co.kr", "첫 인사에서 이름"); T0.Is(at > 0 && n == 19 && need == 0, "자리"); Hello.Name(b, 40, out _, out n, out need); T0.Is(n == 0 && need > 0 && need == b.Length - 40, "모자라면 더: " + need); Hello.Name(Encoding.ASCII.GetBytes("GET / HTTP/1.1"), 14, out _, out n, out need); T0.Is(n == 0 && need == 0, "다른 것"); for (int i = 0; i < b.Length; i++) { var x = (byte[])b.Clone(); x[i] ^= 0xFF; Hello.Name(x, x.Length, out _, out _, out _); }
            T0.Eq(Hello.Middle("www.example.com"), 8, "가운데"); T0.Is(Hello.Middle("shop.co.kr") < 5 && Hello.Middle("a.b") >= 1 && Hello.Middle("x") >= 1, "짧은 이름");
            foreach (var w in Way.All) { var p = w.Pieces(b); var all = p.SelectMany(x => x).ToArray(); if (!w.Rec) T0.Is(all.SequenceEqual(b), w.Id + ": 내용 그대로"); else { var body = new List<byte>(); int q = 0; while (q < all.Length) { int l = all[q + 3] << 8 | all[q + 4]; body.AddRange(all.Skip(q + 5).Take(l)); q += 5 + l; } T0.Is(body.SequenceEqual(b.Skip(5)), w.Id + ": 기록을 합치면 그대로"); } T0.Is(p.All(x => !Shows(x, "www.test-site.co.kr")) , w.Id + ": 어느 조각에도 이름이 통째로 없음"); }
        }
        public static void Dns()
        {
            var q = Doh.Query("www.example.com", 1); T0.Is(q.Length == 12 + 17 + 4 && q[12] == 3 && q[2] == 1, "물음"); foreach (var bad in new[] { "", "a..b", new string('x', 64) + ".com", string.Join(".", Enumerable.Repeat("abcdefghi", 30)) }) T0.Is(Throws(() => Doh.Query(bad, 1)), "이상한 이름: " + bad.Length);
            var a = Doh.Parse(Ans(q, 1, 60, new byte[] { 1, 2, 3, 4 }), 1); T0.Is(a.Ips.Count == 1 && a.Ips[0].ToString() == "1.2.3.4" && a.Ttl == 60 && !a.Blocked, "대답"); T0.Is(Doh.Parse(Ans(q, 1, 60, new byte[4]), 1).Blocked, "막은 이름"); T0.Is(Throws(() => Doh.Parse(new byte[3], 1)) && Throws(() => Doh.Parse(q, 1)), "대답이 아닌 것"); var full = Ans(q, 1, 60, new byte[] { 1, 2, 3, 4 }); var rnd = new Random(1); for (int i = 0; i < 3000; i++) { var x = (byte[])full.Clone(); x[rnd.Next(x.Length)] = (byte)rnd.Next(256); try { Doh.Parse(x, 1); } catch (IOException) { } }
            T0.Is(Doh.Own("https://dns.example/dns-query")?.Host == "dns.example" && Doh.Own("https://1.2.3.4/q").Ips[0] == "1.2.3.4" && Doh.Own("http://a/") == null && Doh.Own("https://u:p@a/") == null && Doh.Own("x") == null, "직접 적은 서버");
            using (var s = new Srv())
            {
                int asked = 0; string mode = "len"; s.Fn = (h, b) => { asked++; int t = b[b.Length - 3]; var r = Ans(b, t, 300, t == 1 ? new byte[] { 127, 0, 0, 9 } : null); if (mode == "bad") return Encoding.ASCII.GetBytes("HTTP/1.1 500 no\r\nContent-Length: 0\r\n\r\n"); var hd = mode == "chunk" ? "Transfer-Encoding: chunked\r\n\r\n" + r.Length.ToString("x") + "\r\n" : "Content-Length: " + r.Length + "\r\n\r\n"; return Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\n" + hd).Concat(r).Concat(mode == "chunk" ? Encoding.ASCII.GetBytes("\r\n0\r\n\r\n") : new byte[0]).ToArray(); };
                Doh D(bool trust = true) => new Doh(new DnsServer { Id = "t", Name = "t", Host = "test.example", Path = "/q", Ips = new[] { "127.0.0.1" } }) { Port = s.Port, Trust = trust ? (o, c, ch, e) => true : (RemoteCertificateValidationCallback)null }; var d = D(); T0.Eq(d.Find("A.example.").Result.Ips.Single().ToString(), "127.0.0.9", "암호화해서 물음"); int k = asked; d.Find("a.example").Wait(); T0.Eq(asked, k, "기억한 것은 다시 묻지 않음"); d.Find("b.example").Wait(); T0.Is(s.Hits <= 2, "연결을 다시 씀: " + s.Hits); mode = "chunk"; T0.Is(D().Find("c.example").Result.Ips.Count == 1, "나누어 온 대답"); mode = "bad"; T0.Is(Throws(() => D().Find("d.example").Wait()), "서버가 잘못되면 실패 (보통 DNS 로 새지 않음)"); T0.Is(Throws(() => D(false).Find("e.example").Wait()), "인증서가 맞지 않으면 쓰지 않음");
            }
        }
        static byte[] Ans(byte[] q, int type, int ttl, byte[] ip) { var o = q.ToList(); o[2] = 0x81; o[3] = 0x80; o[7] = (byte)(ip == null ? 0 : 1); if (ip != null) { o.AddRange(new byte[] { 0xC0, 12, 0, (byte)type, 0, 1, 0, 0, (byte)(ttl >> 8), (byte)ttl, 0, (byte)ip.Length }); o.AddRange(ip); } return o.ToArray(); }
        static bool Throws(Action a) { try { a(); return false; } catch { return true; } }

        static string Through(Relay r, string host, int port = 443, int ms = 20000)
        {
            using (var c = new TcpClient()) { c.ReceiveTimeout = ms; c.Connect(IPAddress.Loopback, r.Port); var n = c.GetStream(); n.Write(new byte[] { 5, 1, 0 }, 0, 3); var b = new byte[10]; if (n.Read(b, 0, 2) != 2) return "shut"; var h = Encoding.ASCII.GetBytes(host); var q = new byte[] { 5, 1, 0, 3, (byte)h.Length }.Concat(h).Concat(new[] { (byte)(port >> 8), (byte)port }).ToArray(); n.Write(q, 0, q.Length); int k = 0; while (k < 10) { int x = n.Read(b, k, 10 - k); if (x <= 0) return "shut"; k += x; } if (b[1] != 0) return "no" + b[1]; using (var t = new SslStream(n, false, (o, ce, ch, e) => true)) { t.AuthenticateAsClient(host, null, SslProtocols.Tls12, false); var g = Encoding.ASCII.GetBytes("GET / HTTP/1.1\r\nHost: " + host + "\r\n\r\n"); t.Write(g, 0, g.Length); return new StreamReader(t).ReadToEnd().EndsWith("ok") ? "ok" : "?"; } }
        }
        static string Try(Relay r, string host, int port = 443) { try { return Through(r, host, port); } catch (Exception ex) { return ex.GetBaseException().GetType().Name; } }
        public static void RelayTest()
        {
            int me = System.Diagnostics.Process.GetCurrentProcess().Id; using (var s = new Srv()) using (var r = new Relay { Ours = p => p == me, Fake = (h, p) => h.EndsWith(".example") ? new IPEndPoint(IPAddress.Loopback, s.Port) : h == "gone.test" ? new IPEndPoint(IPAddress.Loopback, 1) : null })
            {
                r.Start(); T0.Is(r.Port > 0 && r.On, "켜짐"); T0.Eq(Try(r, "free.example"), "ok", "그냥 지나감"); T0.Is(r.Book.All.Count == 0 && r.Helped == 0, "고르지 않은 사이트는 건드리지 않음"); T0.Eq(Try(r, "gone.test"), "no5", "닫힌 곳"); T0.Eq(r.Why("gone.test"), "connect", "까닭");
                s.Look = b => Shows(b, "blocked.example"); T0.Is(Try(r, "blocked.example") != "ok" && s.Cuts == 1, "막는 장비가 이름을 보고 끊음"); r.Bypass = h => h == "blocked.example" ? "auto" : null; T0.Eq(Try(r, "blocked.example"), "ok", "우회: 저절로 찾음"); T0.Eq(r.Book.Of("blocked.example"), "split", "통한 방법을 기억"); int cuts = s.Cuts; T0.Eq(Try(r, "blocked.example"), "ok", "다음에도"); T0.Eq(s.Cuts, cuts, "다음부터는 끊기지 않음");
                s.Look = b => Hello.Name(b, b.Length, out _, out int n, out _) == "blocked.example" || b.Length < 300 && n == 0; Try(r, "blocked.example"); T0.Is(r.Book.Of("blocked.example") != "split" || s.Cuts == cuts, "앞의 방법이 안 통하면 다음 방법: " + r.Book.Of("blocked.example")); s.Look = b => true; T0.Is(Try(r, "blocked.example") != "ok" && r.Why("blocked.example") == "cut" && r.Book.Of("blocked.example") == null, "모두 안 되면 끊김으로 알리고 잊음"); s.Look = null;
                r.Ours = p => false; T0.Is(Try(r, "free.example") != "ok" && r.Refused > 0, "우리 엔진이 아니면 받지 않음"); r.Ours = p => p == me; r.Names = new Doh(new DnsServer { Host = "x", Path = "/", Ips = new[] { "127.0.0.1" } }) { Port = 1 }; T0.Eq(Try(r, "real.test"), "no4", "DNS 가 안 되면 실패 (보통 DNS 로 새지 않음)"); T0.Eq(r.Why("real.test"), "dns", "까닭: dns");
                ThreadPool.SetMinThreads(200, 200); var l = Enumerable.Range(0, 60).Select(i => Task.Run(() => Try(r, "many" + i + ".example"))).ToArray(); Task.WaitAll(l); T0.Is(l.All(x => x.Result == "ok"), "한꺼번에 60개"); r.Dispose(); T0.Is(Try(r, "free.example") != "ok" && !r.On, "멈추면 연결되지 않음");
            }
        }
    }
}
