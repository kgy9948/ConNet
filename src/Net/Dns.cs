// 암호화 DNS (DNS over HTTPS): 이름을 찾는 물음을 암호화된 연결로 고른 서버에 물음. 이 PC 의 DNS 설정은 읽지도 바꾸지도 않음
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ConNet.Net
{
    public static class Wire
    {
        public static Task<int> Read(Socket s, byte[] b, int at, int n) => Task<int>.Factory.FromAsync((c, o) => s.BeginReceive(b, at, n, SocketFlags.None, c, o), s.EndReceive, null);
        public static async Task Send(Socket s, byte[] b, int n) { int p = 0; while (p < n) { int q = p, k = await Task<int>.Factory.FromAsync((c, o) => s.BeginSend(b, q, n - q, SocketFlags.None, c, o), s.EndSend, null).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); p += k; } }
        /// <summary>정한 시간 안에 끝나지 않으면 닫고 TimeoutException</summary>
        public static async Task<T> In<T>(Task<T> t, int ms, IDisposable kill) { if (await Task.WhenAny(t, Task.Delay(ms)).ConfigureAwait(false) == t) return await t.ConfigureAwait(false); try { kill?.Dispose(); } catch { } _ = t.ContinueWith(x => x.Exception, TaskContinuationOptions.OnlyOnFaulted); throw new TimeoutException(); }
        public static async Task In(Task t, int ms, IDisposable kill) => await In(Wrap(t), ms, kill).ConfigureAwait(false); static async Task<bool> Wrap(Task t) { await t.ConfigureAwait(false); return true; }
        public static async Task<Socket> Connect(IPAddress ip, int port, int ms) { var s = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp) { NoDelay = true }; try { await In(Task.Factory.FromAsync((c, o) => s.BeginConnect(ip, port, c, o), s.EndConnect, null), ms, s).ConfigureAwait(false); return s; } catch { s.Dispose(); throw; } }
    }

    public sealed class DnsServer { public string Id, Name, NameEn, Host, Path; public string[] Ips = new string[0]; public bool Ads; /* DNS over TLS (853): 웹 방식의 옛 판을 받지 않는 서버 */ public bool Dot; }
    public sealed class DnsAnswer { public List<IPAddress> Ips = new List<IPAddress>(); public int Code, Ttl; /// <summary>서버가 일부러 막은 이름 (0.0.0.0)</summary>
        public bool Blocked; }

    public sealed class Doh
    {
        public static readonly DnsServer[] Known = {
            new DnsServer { Id = "cloudflare", Name = "Cloudflare", Host = "cloudflare-dns.com", Path = "/dns-query", Ips = new[] { "1.1.1.1", "1.0.0.1" } }, new DnsServer { Id = "google", Name = "Google", Host = "dns.google", Path = "/dns-query", Ips = new[] { "8.8.8.8", "8.8.4.4" } }, new DnsServer { Id = "quad9", Name = "Quad9", Host = "dns.quad9.net", Path = "", Dot = true, Ips = new[] { "9.9.9.9", "149.112.112.112" } },
            new DnsServer { Id = "adguard", Name = "AdGuard", Host = "dns.adguard-dns.com", Path = "/dns-query", Ips = new[] { "94.140.14.14", "94.140.15.15" }, Ads = true }, new DnsServer { Id = "controld", Name = "Control D", Host = "freedns.controld.com", Path = "/p2", Ips = new[] { "76.76.2.2", "76.76.10.2" }, Ads = true }, new DnsServer { Id = "cloudflare-family", Name = "Cloudflare 가족", NameEn = "Cloudflare Family", Host = "family.cloudflare-dns.com", Path = "/dns-query", Ips = new[] { "1.1.1.3", "1.0.0.3" } } };
        /// <summary>직접 적은 서버: https://이름[/길] 만</summary>
        public static DnsServer Own(string s) { if (!Uri.TryCreate((s ?? "").Trim(), UriKind.Absolute, out var u) || u.Scheme != "https" && u.Scheme != "tls" || u.UserInfo.Length > 0 || u.Host.Length == 0) return null; return new DnsServer { Id = "own", Dot = u.Scheme == "tls", Name = u.Host, Host = u.IdnHost, Path = u.PathAndQuery.Length > 1 ? u.PathAndQuery : "/dns-query", Ips = IPAddress.TryParse(u.Host.Trim('[', ']'), out var ip) ? new[] { ip.ToString() } : new string[0] }; }

        public readonly DnsServer At; readonly ConcurrentDictionary<string, (DnsAnswer a, DateTime till)> _mem = new ConcurrentDictionary<string, (DnsAnswer, DateTime)>(); readonly ConcurrentDictionary<string, Task<DnsAnswer>> _now = new ConcurrentDictionary<string, Task<DnsAnswer>>();
        readonly ConcurrentBag<Line> _idle = new ConcurrentBag<Line>(); internal int Port; internal RemoteCertificateValidationCallback Trust; int _good;
        public Doh(DnsServer s) { At = s; }
        sealed class Line : IDisposable { public Socket S; public SslStream T; public DateTime Used; public void Dispose() { try { T?.Dispose(); } catch { } try { S?.Dispose(); } catch { } } }

        public void Forget() { _mem.Clear(); }
        public Task<DnsAnswer> Find(string host)
        {
            host = host.TrimEnd('.').ToLowerInvariant(); if (_mem.TryGetValue(host, out var m) && m.till > DateTime.UtcNow) return Task.FromResult(m.a); if (_mem.Count > 4000) _mem.Clear();
            return _now.GetOrAdd(host, h => Task.Run(async () => { try { var a4 = Ask(h, 1); var a6 = Ask(h, 28); var x = await a4.ConfigureAwait(false); DnsAnswer y; try { y = await Wire.In(a6, 1500, null).ConfigureAwait(false); } catch { y = new DnsAnswer(); } var r = new DnsAnswer { Code = x.Code, Blocked = x.Blocked || x.Ips.Count == 0 && y.Blocked, Ttl = Math.Min(x.Ttl, y.Ips.Count > 0 ? y.Ttl : x.Ttl) }; r.Ips.AddRange(x.Ips); r.Ips.AddRange(y.Ips); _mem[h] = (r, DateTime.UtcNow.AddSeconds(r.Ips.Count == 0 ? 15 : Math.Max(20, Math.Min(3600, r.Ttl)))); return r; } finally { _now.TryRemove(h, out var _); } }));
        }
        /// <summary>물음 한 번. 서버 주소가 여럿이면 되는 것으로, 놀던 연결이 끊겨 있으면 새로</summary>
        async Task<DnsAnswer> Ask(string host, int type)
        {
            var q = Query(host, type); Exception last = null; for (int i = 0; i < 4; i++)
            {
                Line l = null; bool old = false; try
                {
                    while (_idle.TryTake(out l)) { if ((DateTime.UtcNow - l.Used).TotalSeconds < 25 && l.S.Connected) { old = true; break; } l.Dispose(); l = null; }
                    if (l == null) l = await Dial(i).ConfigureAwait(false); var r = await Wire.In(Talk(l, q), 5000, l).ConfigureAwait(false); l.Used = DateTime.UtcNow; if (r.keep) _idle.Add(l); else l.Dispose(); return Parse(r.body, type);
                }
                catch (Exception ex) { l?.Dispose(); last = ex; if (ex is AuthenticationException) break; if (old) i--; else _good++; }
            }
            throw new IOException("dns: " + (last?.GetBaseException().Message ?? "?"), last);
        }
        async Task<Line> Dial(int k)
        {
            var ips = At.Ips.Select(IPAddress.Parse).ToList(); if (ips.Count == 0) { if (At.Host == "") throw new IOException("no server"); ips = (await new Doh(Known[0]).Find(At.Host).ConfigureAwait(false)).Ips; if (ips.Count == 0) throw new IOException("server name not found"); }
            var s = await Wire.Connect(ips[Math.Abs(_good + k) % ips.Count], Port > 0 ? Port : At.Dot ? 853 : 443, 4000).ConfigureAwait(false); var l = new Line { S = s }; try { l.T = new SslStream(new NetworkStream(s, false), false, Trust); await Wire.In(l.T.AuthenticateAsClientAsync(At.Host, null, SslProtocols.Tls12, false), 5000, l).ConfigureAwait(false); return l; } catch { l.Dispose(); throw; }
        }
        async Task<(byte[] body, bool keep)> Talk(Line l, byte[] q)
        {
            if (At.Dot) { var w = new byte[q.Length + 2]; w[0] = (byte)(q.Length >> 8); w[1] = (byte)q.Length; q.CopyTo(w, 2); await l.T.WriteAsync(w, 0, w.Length).ConfigureAwait(false); async Task<byte[]> Get(int c) { var z = new byte[c]; int m = 0; while (m < c) { int k = await l.T.ReadAsync(z, m, c - m).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); m += k; } return z; } var s2 = await Get(2).ConfigureAwait(false); return (await Get(s2[0] << 8 | s2[1]).ConfigureAwait(false), true); }
            var h = Encoding.ASCII.GetBytes("POST " + At.Path + " HTTP/1.1\r\nHost: " + At.Host + "\r\nAccept: application/dns-message\r\nContent-Type: application/dns-message\r\nContent-Length: " + q.Length + "\r\n\r\n"); var o = new byte[h.Length + q.Length]; h.CopyTo(o, 0); q.CopyTo(o, h.Length); await l.T.WriteAsync(o, 0, o.Length).ConfigureAwait(false);
            var b = new byte[65536]; int n = 0, e = -1; while (e < 0) { int k = await l.T.ReadAsync(b, n, b.Length - n).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); n += k; e = End(b, n); if (n == b.Length && e < 0) throw new IOException("too long"); }
            string head = Encoding.ASCII.GetString(b, 0, e); var lines = head.Split(new[] { "\r\n" }, StringSplitOptions.None); if (!lines[0].Contains(" 200")) throw new IOException("answer " + (lines[0].Length > 12 ? lines[0].Substring(9, 3) : "?")); string H(string k) => lines.Skip(1).FirstOrDefault(x => x.StartsWith(k + ":", StringComparison.OrdinalIgnoreCase))?.Substring(k.Length + 1).Trim(); int p = e + 4; bool keep = !string.Equals(H("connection"), "close", StringComparison.OrdinalIgnoreCase);
            if (int.TryParse(H("content-length") ?? "", out int len)) { if (len > 60000 || len < 0) throw new IOException("too long"); while (n - p < len) { int k = await l.T.ReadAsync(b, n, b.Length - n).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); n += k; } var r = new byte[len]; Buffer.BlockCopy(b, p, r, 0, len); return (r, keep); }
            if ((H("transfer-encoding") ?? "").ToLowerInvariant().Contains("chunked")) { var ms = new MemoryStream(); while (true) { int c; while ((c = Line2(b, p, n)) < 0) { int k = await l.T.ReadAsync(b, n, b.Length - n).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); n += k; } int size = Convert.ToInt32(Encoding.ASCII.GetString(b, p, c - p).Split(';')[0].Trim(), 16); p = c + 2; if (size < 0 || ms.Length + size > 60000) throw new IOException("too long"); while (n - p < size + 2) { int k = await l.T.ReadAsync(b, n, b.Length - n).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); n += k; } if (size == 0) return (ms.ToArray(), keep); ms.Write(b, p, size); p += size + 2; } }
            throw new IOException("no length");
        }
        static int End(byte[] b, int n) { for (int i = 3; i < n; i++) if (b[i] == 10 && b[i - 1] == 13 && b[i - 2] == 10 && b[i - 3] == 13) return i - 3; return -1; } static int Line2(byte[] b, int p, int n) { for (int i = p; i + 1 < n; i++) if (b[i] == 13 && b[i + 1] == 10) return i; return -1; }

        // ── DNS 글 ──
        public static byte[] Query(string host, int type)
        {
            var o = new List<byte> { 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 0 }; foreach (var part in host.Split('.')) { var x = Encoding.ASCII.GetBytes(part); if (x.Length == 0 || x.Length > 63) throw new IOException("name"); o.Add((byte)x.Length); o.AddRange(x); } if (o.Count > 266) throw new IOException("name"); o.Add(0); o.Add(0); o.Add((byte)type); o.Add(0); o.Add(1); return o.ToArray();
        }
        public static DnsAnswer Parse(byte[] b, int type)
        {
            var r = new DnsAnswer { Ttl = 3600 }; if (b.Length < 12 || (b[2] & 0x80) == 0) throw new IOException("bad answer"); r.Code = b[3] & 15; int qd = b[4] << 8 | b[5], an = b[6] << 8 | b[7], p = 12; for (int i = 0; i < qd; i++) p = Skip(b, p) + 4;
            for (int i = 0; i < an && p < b.Length; i++) { p = Skip(b, p); if (p + 10 > b.Length) break; int t = b[p] << 8 | b[p + 1], l = b[p + 8] << 8 | b[p + 9]; long ttl = (uint)(b[p + 4] << 24 | b[p + 5] << 16 | b[p + 6] << 8 | b[p + 7]); p += 10; if (p + l > b.Length) break; if (t == type && l == (type == 1 ? 4 : 16)) { var ip = new byte[l]; Buffer.BlockCopy(b, p, ip, 0, l); r.Ttl = (int)Math.Min(r.Ttl, ttl); if (ip.All(x => x == 0)) r.Blocked = true; else r.Ips.Add(new IPAddress(ip)); } p += l; } return r;
        }
        static int Skip(byte[] b, int p) { while (p < b.Length) { int l = b[p]; if (l == 0) return p + 1; if ((l & 0xC0) == 0xC0) return p + 2; if (l > 63) throw new IOException("bad answer"); p += l + 1; } throw new IOException("bad answer"); }
    }
}
