// ConNet 안의 작은 중계: 127.0.0.1 의 아무 빈 자리에서 우리 웹 엔진의 연결만 받음 (연 프로세스를 확인). 이름을 암호화 DNS 로 찾고, 고른 사이트는 첫 조각을 나누어 보냄.
// PC 의 프록시 · DNS · 방화벽 · 경로는 건드리지 않음. 멈추면 엔진은 보통 길로 새지 않고 오류를 냄. 내용은 사이트와 엔진 사이에서 암호화된 그대로 지나감
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ConNet.Net
{
    /// <summary>사이트마다 통했던 방법</summary>
    public sealed class Book
    {
        readonly ConcurrentDictionary<string, string> _d = new ConcurrentDictionary<string, string>(StringComparer.OrdinalIgnoreCase); public Action Changed;
        public string Of(string host) => _d.TryGetValue(host, out var v) ? v : null; public void Put(string host, string id) { if (Of(host) == id) return; if (_d.Count > 2000) _d.Clear(); _d[host] = id; Changed?.Invoke(); } public void Forget(string host) { if (_d.TryRemove(host, out _)) Changed?.Invoke(); }
        public Dictionary<string, string> All => _d.ToDictionary(x => x.Key, x => x.Value); public void Load(IEnumerable<KeyValuePair<string, string>> l) { foreach (var x in l) if (x.Value == "-" || Way.Of(x.Value) != null) _d[x.Key] = x.Value; }
    }

    public sealed class Relay : IDisposable
    {
        TcpListener _l; volatile bool _off; public int Port { get; private set; } public bool On => _l != null && !_off;
        /// <summary>암호화 DNS. null 이면 PC 의 보통 DNS</summary>
        public volatile Doh Names; /// <summary>이 이름을 나누어 보낼까: null 아니오 · "auto" · 방법 이름</summary>
        public Func<string, string> Bypass = h => null; /// <summary>이 PC 의 어느 프로세스를 받을까</summary>
        public Func<int, bool> Ours = p => false; public readonly Book Book = new Book(); public Action<string> Log = s => { }; public int Refused, Served, Helped; internal Func<string, int, IPEndPoint> Fake;
        readonly ConcurrentDictionary<string, (string why, DateTime at)> _why = new ConcurrentDictionary<string, (string, DateTime)>(StringComparer.OrdinalIgnoreCase);
        /// <summary>조금 전에 그 이름으로 가지 못한 까닭: dns · none · blocked · connect · cut</summary>
        public string Why(string host) => _why.TryGetValue(host, out var x) && (DateTime.UtcNow - x.at).TotalSeconds < 30 ? x.why : null; void Say(string host, string why) { if (_why.Count > 500) _why.Clear(); _why[host] = (why, DateTime.UtcNow); }

        public void Start() { if (_l != null) return; _l = new TcpListener(IPAddress.Loopback, 0) { ExclusiveAddressUse = true }; _l.Start(200); Port = ((IPEndPoint)_l.LocalEndpoint).Port; _ = Accept(); }
        public void Dispose() { _off = true; try { _l?.Stop(); } catch { } foreach (var s in _open.Keys) try { s.Dispose(); } catch { } _open.Clear(); }
        readonly ConcurrentDictionary<Socket, byte> _open = new ConcurrentDictionary<Socket, byte>();
        async Task Accept() { while (!_off) { Socket s; try { s = await _l.AcceptSocketAsync().ConfigureAwait(false); } catch { if (_off) return; await Task.Delay(50).ConfigureAwait(false); continue; } _ = Task.Run(() => Serve(s)); } }

        async Task Serve(Socket c)
        {
            Socket s = null; _open[c] = 0; string host = ""; try
            {
                c.NoDelay = true; int pid = Pid(((IPEndPoint)c.RemoteEndPoint).Port, Port); if (!Ours(pid)) { Refused++; return; } Served++; var b = new byte[70000];
                // SOCKS5: 5 n 방법들 → 5 0, 5 1 0 형 주소 자리
                await Need(c, b, 0, 2, 10000).ConfigureAwait(false); if (b[0] != 5) return; await Need(c, b, 2, b[1], 5000).ConfigureAwait(false); await Wire.Send(c, new byte[] { 5, 0 }, 2).ConfigureAwait(false); await Need(c, b, 0, 5, 10000).ConfigureAwait(false); if (b[0] != 5 || b[1] != 1) { await Reply(c, 7).ConfigureAwait(false); return; }
                IPAddress ip = null; int rest; if (b[3] == 3) { rest = b[4]; await Need(c, b, 5, rest + 2, 5000).ConfigureAwait(false); host = Encoding.ASCII.GetString(b, 5, rest).ToLowerInvariant(); rest += 5; } else if (b[3] == 1 || b[3] == 4) { rest = b[3] == 1 ? 8 : 20; await Need(c, b, 5, rest + 1, 5000).ConfigureAwait(false); var a = new byte[rest - 4]; Buffer.BlockCopy(b, 4, a, 0, a.Length); ip = new IPAddress(a); host = ip.ToString(); } else { await Reply(c, 8).ConfigureAwait(false); return; }
                int port = b[rest] << 8 | b[rest + 1]; List<IPEndPoint> to; try { to = await Where(host, ip, port).ConfigureAwait(false); } catch (Exception ex) { Say(host, "dns"); Log("이름을 찾지 못함: " + ex.GetBaseException().GetType().Name); await Reply(c, 4).ConfigureAwait(false); return; } if (to == null) { await Reply(c, 4).ConfigureAwait(false); return; }
                try { s = await Dial(to).ConfigureAwait(false); } catch { Say(host, "connect"); await Reply(c, 5).ConfigureAwait(false); return; } _open[s] = 0; await Reply(c, 0).ConfigureAwait(false);
                string how = port != 80 ? Bypass(host) : null; if (how != null) { var r = await Open(c, s, to, host, how).ConfigureAwait(false); if (!ReferenceEquals(r, s)) { _open.TryRemove(s, out _); try { s.Dispose(); } catch { } s = r; if (s == null) { Say(host, "cut"); Cut(c); return; } _open[s] = 0; } }
                var up = Pump(c, s); var down = Pump(s, c); await Task.WhenAll(up, down).ConfigureAwait(false);
            }
            catch (Exception ex) { if (ex is SocketException se && se.SocketErrorCode == SocketError.ConnectionReset && host.Length > 0) Say(host, "cut"); }
            finally { _open.TryRemove(c, out _); try { c.Dispose(); } catch { } if (s != null) { _open.TryRemove(s, out _); try { s.Dispose(); } catch { } } }
        }
        static async Task Need(Socket c, byte[] b, int at, int n, int ms) { int p = 0; while (p < n) { int k = await Wire.In(Wire.Read(c, b, at + p, n - p), ms, c).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); p += k; } }
        static Task Reply(Socket c, byte code) => Wire.Send(c, new byte[] { 5, code, 0, 1, 0, 0, 0, 0, 0, 0 }, 10);
        /// <summary>엔진에도 '끊김' 으로 보이게 닫음</summary>
        static void Cut(Socket c) { try { c.LingerState = new LingerOption(true, 0); } catch { } }

        async Task<List<IPEndPoint>> Where(string host, IPAddress ip, int port)
        {
            var f = Fake?.Invoke(host, port); if (f != null) return new List<IPEndPoint> { f }; if (ip != null || IPAddress.TryParse(host, out ip)) return new List<IPEndPoint> { new IPEndPoint(ip, port) }; var d = Names;
            if (d == null) { var l = await Wire.In(System.Net.Dns.GetHostAddressesAsync(host), 10000, null).ConfigureAwait(false); if (l.Length == 0) { Say(host, "none"); return null; } return l.OrderBy(x => x.AddressFamily == AddressFamily.InterNetwork ? 0 : 1).Select(x => new IPEndPoint(x, port)).ToList(); }
            var r = await d.Find(host).ConfigureAwait(false); if (r.Ips.Count == 0) { Say(host, r.Blocked ? "blocked" : "none"); return null; } return r.Ips.Select(x => new IPEndPoint(x, port)).ToList();
        }
        /// <summary>주소가 여럿이면 차례로, 앞의 것이 늦으면 다음 것도 함께. 먼저 붙은 것을 씀</summary>
        static async Task<Socket> Dial(List<IPEndPoint> to)
        {
            var run = new List<Task<Socket>>(); Exception last = null; int i = 0; while (i < to.Count && i < 6 || run.Count > 0)
            {
                if (i < to.Count && i < 6) { var e = to[i++]; run.Add(Wire.Connect(e.Address, e.Port, 12000)); } var wait = i < to.Count && i < 6 ? Task.Delay(300) : Task.Delay(-1); var t = await Task.WhenAny(run.Cast<Task>().Concat(new[] { wait })).ConfigureAwait(false); if (t == wait) continue;
                var x = (Task<Socket>)t; run.Remove(x); if (x.Status == TaskStatus.RanToCompletion) { foreach (var o in run) _ = o.ContinueWith(z => { if (z.Status == TaskStatus.RanToCompletion) z.Result.Dispose(); else { var _x = z.Exception; } }); return x.Result; } last = x.Exception?.GetBaseException();
            }
            throw last ?? new IOException("connect");
        }

        /// <summary>엔진의 첫 인사를 받아 방법대로 보내고 첫 대답까지 확인. 끊기면 다음 방법으로. 통한 연결을 돌려주고(대답은 엔진에 넘겨 둠), 모두 안 되면 null</summary>
        async Task<Socket> Open(Socket c, Socket s, List<IPEndPoint> to, string host, string how)
        {
            var b = new byte[70000]; int n = 0; while (true) { int k = await Wire.In(Wire.Read(c, b, n, b.Length - n), 60000, c).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); n += k; Hello.Name(b, n, out _, out int len, out int need); if (need <= 0 || n == b.Length) break; }
            var first = new byte[n]; Buffer.BlockCopy(b, 0, first, 0, n); Hello.Name(first, n, out _, out int nl, out _); if (nl == 0) { await Wire.Send(s, first, n).ConfigureAwait(false); return s; }
            var list = new List<Way>(); if (how != "auto") list.Add(Way.Of(how)); else { var known = Book.Of(host); if (known == "-") list.Add(null); else if (known != null) list.Add(Way.Of(known)); foreach (var w in Way.All) if (w.Id != known) list.Add(w); if (known != "-") list.Add(null); }
            for (int i = 0; i < list.Count; i++)
            {
                var w = list[i]; Socket x = i == 0 ? s : null; try
                {
                    if (x == null) x = await Dial(to).ConfigureAwait(false); if (w == null) await Wire.Send(x, first, n).ConfigureAwait(false); else await w.Send(x, first).ConfigureAwait(false);
                    var ans = new byte[16384]; int k = await Wire.In(Wire.Read(x, ans, 0, ans.Length), i == list.Count - 1 ? 15000 : 4000, x).ConfigureAwait(false); if (k <= 0) throw new IOException("closed"); if (how == "auto") Book.Put(host, w?.Id ?? "-"); if (w != null) Helped++; await Wire.Send(c, ans, k).ConfigureAwait(false); return x;
                }
                catch (Exception ex) when (!(ex is ObjectDisposedException) || !_off) { if (x != null && !ReferenceEquals(x, s)) x.Dispose(); if (!c.Connected || _off) return null; }
            }
            if (how == "auto") Book.Forget(host); return null;
        }
        /// <summary>한쪽 방향으로 흘려 보냄. 끝나면 받는 쪽에 끝을 알림</summary>
        async Task Pump(Socket from, Socket to)
        {
            var b = new byte[32768]; try { while (true) { int k = await Wire.Read(from, b, 0, b.Length).ConfigureAwait(false); if (k <= 0) break; await Wire.Send(to, b, k).ConfigureAwait(false); } try { to.Shutdown(SocketShutdown.Send); } catch { } } catch { try { from.Dispose(); } catch { } Cut(to); try { to.Dispose(); } catch { } throw; }
        }

        // ── 누가 연 연결인가 ──
        [DllImport("iphlpapi.dll")] static extern int GetExtendedTcpTable(IntPtr t, ref int size, bool sort, int af, int cls, int r);
        /// <summary>127.0.0.1:client → 127.0.0.1:server 연결을 연 프로세스 (모르면 0)</summary>
        public static int Pid(int client, int server)
        {
            int size = 65536; for (int t = 0; t < 4; t++) { var p = Marshal.AllocHGlobal(size); try { int r = GetExtendedTcpTable(p, ref size, false, 2, 4, 0); if (r == 122) continue; if (r != 0) return 0; int n = Marshal.ReadInt32(p); for (int i = 0; i < n; i++) { int o = 4 + i * 24; int lp = Swap(Marshal.ReadInt32(p, o + 8)), rp = Swap(Marshal.ReadInt32(p, o + 16)); if (lp == client && rp == server) return Marshal.ReadInt32(p, o + 20); } return 0; } finally { Marshal.FreeHGlobal(p); } } return 0;
        }
        static int Swap(int v) => (v & 0xFF) << 8 | (v >> 8) & 0xFF;
    }
}
