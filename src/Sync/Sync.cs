// 같은 네트워크의 휴대폰과 맞추기: 북마크 · 열린 탭 · 설정 · '이 페이지 보내기'. 기본은 꺼짐, 바깥 서버 없음
//  짝짓기 코드(100비트, 10분 · 한 번) → 기기마다 다른 열쇠를 나눠 가짐. 연결마다 새 ECDH 열쇠 + AES-256-GCM
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    /// <summary>암호화된 연결 하나 (양쪽 공용). 길이(4) + 암호문. 순번이 nonce 라 되풀이 · 순서 바꾸기는 풀리지 않음</summary>
    public sealed class SyncLink : IDisposable
    {
        const int Max = 24 * 1024 * 1024; readonly Stream _s; byte[] _tx, _rx; ulong _nt, _nr; public byte[] KeyId; SyncLink(Stream s) { _s = s; }
        static byte[] Take(Stream s, int n) { var b = new byte[n]; int o = 0; while (o < n) { int r = s.Read(b, o, n - o); if (r <= 0) throw new EndOfStreamException(); o += r; } return b; } static byte[] N(ulong c) { var b = new byte[12]; for (int i = 0; i < 8; i++) b[11 - i] = (byte)(c >> (8 * i)); return b; }
        static readonly byte[] Hello = Kdf.U("HNS1");
        /// <summary>거는 쪽</summary>
        public static SyncLink Client(Stream s, byte[] key, byte[] keyId) { using (var e = new Ecdh()) { var h = Kdf.Cat(Hello, keyId, Kdf.Rand(32), e.Public); s.Write(h, 0, h.Length); s.Flush(); var r = Take(s, 32 + 64 + 32); var tr = Kdf.Sha(h, r.Take(96).ToArray()); if (!Kdf.Same(r.Skip(96).ToArray(), Kdf.Hmac(key, Kdf.U("srv"), tr))) throw new CryptographicException("auth"); var t = Kdf.Hmac(key, Kdf.U("cli"), tr); s.Write(t, 0, 32); s.Flush(); var k = Kdf.Hkdf(key, e.Shared(r.Skip(32).Take(64).ToArray()), Kdf.Cat(Kdf.U("hn-sync/1"), tr), 64); return new SyncLink(s) { _tx = k.Take(32).ToArray(), _rx = k.Skip(32).ToArray(), KeyId = keyId }; } }
        /// <summary>받는 쪽. find: 열쇠 번호 → 열쇠 (모르면 null → 끊음)</summary>
        public static SyncLink Server(Stream s, Func<byte[], byte[]> find) { var h = Take(s, 4 + 8 + 32 + 64); if (!h.Take(4).SequenceEqual(Hello)) throw new CryptographicException("hello"); var id = h.Skip(4).Take(8).ToArray(); var key = find(id); if (key == null) throw new CryptographicException("unknown"); using (var e = new Ecdh()) { var r = Kdf.Cat(Kdf.Rand(32), e.Public); var tr = Kdf.Sha(h, r); var sh = e.Shared(h.Skip(44).ToArray()); var a = Kdf.Cat(r, Kdf.Hmac(key, Kdf.U("srv"), tr)); s.Write(a, 0, a.Length); s.Flush(); if (!Kdf.Same(Take(s, 32), Kdf.Hmac(key, Kdf.U("cli"), tr))) throw new CryptographicException("auth"); var k = Kdf.Hkdf(key, sh, Kdf.Cat(Kdf.U("hn-sync/1"), tr), 64); return new SyncLink(s) { _rx = k.Take(32).ToArray(), _tx = k.Skip(32).ToArray(), KeyId = id }; } }
        public void Send(Dictionary<string, object> d) { var c = Gcm.Seal(_tx, N(_nt++), Kdf.U(MiniJson.Write(d))); var f = Kdf.Cat(Kdf.B(c.Length), c); _s.Write(f, 0, f.Length); _s.Flush(); }
        public Dictionary<string, object> Read() { var l = Take(_s, 4); int n = (l[0] << 24) | (l[1] << 16) | (l[2] << 8) | l[3]; if (n < 16 || n > Max) throw new InvalidDataException(); var p = Gcm.Open(_rx, N(_nr++), Take(_s, n)); if (p == null) throw new CryptographicException("frame"); return MiniJson.Obj(MiniJson.Parse(Encoding.UTF8.GetString(p))) ?? new Dictionary<string, object>(); }
        public void Dispose() { try { _s.Dispose(); } catch { } }
    }

    public sealed class Peer { public string Id, Name; public byte[] Key; public double Last; public List<object> Tabs = new List<object>(); public List<string> Outbox = new List<string>(); }

    public static class Sync
    {
        public const int DefPort = 47820; static TcpListener _l; static UdpClient _u; public static int Port; static volatile bool _stop; public static readonly List<Peer> Peers = new List<Peer>(); static string _code; static byte[] _codeKey; static DateTime _codeTill; public static event Action Changed; static int _bad; static DateTime _badAt; static bool _loaded; static int _busy;
        static string F => Path.Combine(Paths.Data, "sync.bin"); public static bool On => _l != null; public static string Error = "";
        static void LoadPeers() { if (_loaded) return; _loaded = true; try { if (File.Exists(F)) foreach (var o in MiniJson.Obj(MiniJson.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(F), Kdf.U("ConNet sync"), DataProtectionScope.CurrentUser)))).Objs("p")) Peers.Add(new Peer { Id = o.S("id"), Name = o.S("n"), Key = Convert.FromBase64String(o.S("k")), Last = o.N("t"), Tabs = o.L("tabs"), Outbox = o.Strs("out") }); } catch (Exception ex) { Kit.Log("맞춘 기기 목록을 읽지 못함: " + ex.Message); } }
        /// <summary>기기 열쇠는 이 Windows 사용자만 풀 수 있게 잠가 저장 (DPAPI)</summary>
        static void SavePeers() { try { File.WriteAllBytes(F, ProtectedData.Protect(Kdf.U(MiniJson.Write(MiniJson.O("p", J.List(Peers.Select(p => (object)MiniJson.O("id", p.Id, "n", p.Name, "k", Convert.ToBase64String(p.Key), "t", p.Last, "tabs", p.Tabs, "out", J.List(p.Outbox))))))), Kdf.U("ConNet sync"), DataProtectionScope.CurrentUser)); } catch (Exception ex) { Kit.Log("맞춘 기기 저장: " + ex.Message); } }
        public static void Start()
        {
            LoadPeers(); if (!Opts.On("sync.on") || _l != null) return; _stop = false; Error = ""; var ip = Paths.Overridden ? IPAddress.Loopback : IPAddress.Any; int want = Opts.Int("sync.port") > 0 ? Opts.Int("sync.port") : Paths.Overridden ? 0 : DefPort;
            foreach (int p in new[] { want, 0 }) try { _l = new TcpListener(ip, p); _l.Start(8); break; } catch (Exception ex) { _l = null; Error = ex.Message; } if (_l == null) return; Port = ((IPEndPoint)_l.LocalEndpoint).Port; Task.Run(Loop); if (!Paths.Overridden) try { _u = new UdpClient(new IPEndPoint(IPAddress.Any, DefPort + 1)); Task.Run(Finder); } catch { _u = null; } Changed?.Invoke();
        }
        public static void Stop() { _stop = true; try { _l?.Stop(); } catch { } _l = null; try { _u?.Close(); } catch { } _u = null; _code = null; }
        public static string MyName => Opts.Str("sync.name").Length > 0 ? Opts.Str("sync.name") : "PC";
        /// <summary>새 코드 (10분, 한 번만). 주소와 함께 QR 로 보여 줌</summary>
        public static string NewCode() { _code = PairCode.New(); _codeKey = PairCode.Key(_code); _codeTill = DateTime.UtcNow.AddMinutes(10); return _code; }
        public static string Code => _code != null && DateTime.UtcNow < _codeTill ? _code : null;
        public static List<string> Addresses() { if (Paths.Overridden) return new List<string> { "127.0.0.1" }; try { return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).OrderBy(n => n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork) ? 0 : 1).SelectMany(n => n.GetIPProperties().UnicastAddresses).Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && Urls.IsLocal(a.Address.ToString())).Select(a => a.Address.ToString()).Distinct().Take(4).ToList(); } catch { return new List<string>(); } }
        public static string QrText() => "cnsync:1:" + _code + ":" + string.Join(",", Addresses()) + ":" + Port;
        static byte[] FindKey(byte[] id) { lock (Peers) { var p = Peers.FirstOrDefault(x => x.Id == Hex(id)); if (p != null) return p.Key; } return Code != null && Kdf.Same(PairCode.Id(_codeKey), id) ? _codeKey : null; }
        static string Hex(byte[] b) => BitConverter.ToString(b).Replace("-", "").ToLowerInvariant();
        static async Task Loop() { var l = _l; while (!_stop) { TcpClient c; try { c = await l.AcceptTcpClientAsync(); } catch { return; } string from = ((IPEndPoint)c.Client.RemoteEndPoint).Address.ToString(); if ((DateTime.UtcNow - _badAt).TotalSeconds > 60) _bad = 0; if (_bad > 8 || !Urls.IsLocal(from) || Interlocked.Increment(ref _busy) > 4) { if (_busy > 4) Interlocked.Decrement(ref _busy); c.Close(); continue; } _ = Task.Run(() => { try { c.ReceiveTimeout = c.SendTimeout = 20000; c.NoDelay = true; using (c) using (var k = SyncLink.Server(c.GetStream(), FindKey)) Talk(k); } catch (CryptographicException) { _bad++; _badAt = DateTime.UtcNow; } catch { } finally { Interlocked.Decrement(ref _busy); } }); } }
        static async Task Finder() { var u = _u; while (!_stop) try { var r = await u.ReceiveAsync(); if (r.Buffer.Length != 13 || Encoding.ASCII.GetString(r.Buffer, 0, 5) != "HNS1?" || !Urls.IsLocal(r.RemoteEndPoint.Address.ToString()) || FindKey(r.Buffer.Skip(5).ToArray()) == null) continue; var a = Kdf.U("HNS1!" + Port); await u.SendAsync(a, a.Length, r.RemoteEndPoint); } catch { if (_stop) return; await Task.Delay(500); } }
        static void Talk(SyncLink k)
        {
            Peer p; lock (Peers) p = Peers.FirstOrDefault(x => x.Id == Hex(k.KeyId)); for (int i = 0; i < 20; i++)
            {
                Dictionary<string, object> q; try { q = k.Read(); } catch (IOException) { return; }
                if (p == null) { if (q.S("m") != "pair" || Code == null) return; p = new Peer { Id = Hex(Kdf.Rand(8)), Name = Cut(q.S("name", "phone"), 40), Key = Kdf.Rand(32), Last = J.Now }; k.Send(MiniJson.O("ok", true, "id", p.Id, "key", Convert.ToBase64String(p.Key), "name", MyName)); _code = null; lock (Peers) { Peers.Add(p); SavePeers(); } App.Post(() => Changed?.Invoke()); continue; }
                Dictionary<string, object> a = null; var pp = p; var done = new ManualResetEvent(false); App.Post(() => { try { a = Handle(pp, q); } catch (Exception ex) { Kit.Log("맞추기: " + ex.Message); a = MiniJson.O("ok", false); } done.Set(); }); if (!done.WaitOne(15000)) return; k.Send(a); if (q.S("m") == "bye") return;
            }
        }
        static string Cut(string s, int n) => s.Length > n ? s.Substring(0, n) : s;
        /// <summary>UI 스레드에서: 받은 것을 합치고 합친 것을 돌려줌</summary>
        public static Dictionary<string, object> Handle(Peer p, Dictionary<string, object> q)
        {
            var r = MiniJson.O("ok", true); var pr = Profile.All[0]; switch (q.S("m"))
            {
                case "sync": { int n = 0; if (Opts.On("sync.marks") && q.ContainsKey("marks")) { n = pr.Marks.Merge(q.O("marks")); r["marks"] = pr.Marks.Json(); } if (Opts.On("sync.tabs")) { if (q.ContainsKey("tabs")) p.Tabs = CleanTabs(q.L("tabs")); r["tabs"] = OpenTabs(); } if (Opts.On("sync.opts") && q.ContainsKey("opts")) { SyncOpts.Merge(q.O("opts")); r["opts"] = SyncOpts.Json(); } r["inbox"] = J.List(p.Outbox); p.Outbox.Clear(); p.Last = J.Now; SavePeers(); pr.Marks.Save(); Changed?.Invoke(); r["changed"] = (double)n; return r; }
                case "send": { string u = q.S("url"); if (Urls.IsWeb(u) && u.Length < 8000) { var w = App.Active; if (w != null) { w.Open(u, null, false); w.Toast(I18n.F("{0} 에서 보낸 페이지를 열었습니다", p.Name)); } } return r; }
                case "rename": p.Name = Cut(q.S("name", p.Name), 40); SavePeers(); return r; case "bye": return r; default: r["ok"] = false; return r;
            }
        }
        static List<object> CleanTabs(List<object> l) => l.OfType<Dictionary<string, object>>().Where(t => Urls.IsWeb(t.S("u"))).Take(300).Select(t => (object)MiniJson.O("u", Cut(t.S("u"), 4000), "t", Cut(t.S("t"), 300))).ToList();
        public static List<object> OpenTabs() => App.Windows.Where(w => !w.Private && w.Profile == Profile.All[0]).SelectMany(w => w.Tabs).Where(t => Urls.IsWeb(t.Url) && !t.Private).Take(300).Select(t => (object)MiniJson.O("u", t.Url, "t", t.ShownTitle)).ToList();
        public static bool SendTo(string id, string url) { var p = Peers.FirstOrDefault(x => x.Id == id); if (p == null || !Urls.IsWeb(url)) return false; p.Outbox.Add(url); if (p.Outbox.Count > 50) p.Outbox.RemoveAt(0); SavePeers(); return true; }
        public static void Forget(string id) { lock (Peers) Peers.RemoveAll(p => p.Id == id); SavePeers(); Changed?.Invoke(); }

        // ── 파일로 ──
        public static byte[] Export(string pw, Profile of = null) => SealedFile.Make(MiniJson.Write(MiniJson.O("v", 1, "marks", (of ?? Profile.All[0]).Marks.Json(), "opts", SyncOpts.Json(), "tabs", OpenTabs())), pw);
        public static int Import(byte[] b, string pw, Profile to = null) { to = to ?? Profile.All[0]; var s = SealedFile.Read(b, pw); if (s == null) return -1; var d = MiniJson.Obj(MiniJson.Parse(s)); int n = to.Marks.Merge(d.O("marks")); SyncOpts.Merge(d.O("opts")); to.Marks.Save(); return n; }
    }

    /// <summary>설정 맞추기: 바꾼 시각이 늦은 쪽이 이김. 기기마다 달라야 하는 것(램 상한 · 폴더 …)은 빠짐</summary>
    public static class SyncOpts
    {
        static Dictionary<string, object> _t; static string F => Path.Combine(Paths.Data, "opts.time.json"); static bool _in; static Dictionary<string, object> T { get { if (_t == null) { _t = Paths.ReadJson(F); } return _t; } }
        public static void Watch() { Opts.Changed += k => { if (_in || !Opts.All[k].Sync) return; T[k] = J.Now; Paths.Write(F, MiniJson.Write(T)); }; }
        public static Dictionary<string, object> Json() { var d = new Dictionary<string, object>(); foreach (var k in T.Keys.ToList()) if (Opts.All.TryGetValue(k, out var o) && o.Sync) d[k] = new List<object> { Opts.Get(k), T[k] }; return d; }
        /// <summary>보안에 관한 값은 느슨해지는 쪽으로는 받지 않음 (방패 · https · 쿠키 …는 이 기기에서 직접)</summary>
        static bool Loosens(string k, object v) => (k == "args" || k == "flags" || k == "proxy" || k == "smartscreen" || k == "dl.warnexe" || k == "popup.block") || (k == "shield.on" && v is bool b && !b) || (k == "https" && v is string s && s == "off");
        public static int Merge(Dictionary<string, object> o) { int n = 0; double max = J.Now + 86400000; _in = true; try { foreach (var kv in o) { if (!(kv.Value is List<object> l) || l.Count != 2 || !(l[1] is double t) || !Opts.All.TryGetValue(kv.Key, out var d) || !d.Sync || Loosens(kv.Key, l[0])) continue; t = Math.Min(t, max); if (T.TryGetValue(kv.Key, out var mine) && mine is double m && m >= t) continue; if (Opts.Set(kv.Key, l[0])) { T[kv.Key] = t; n++; } } } finally { _in = false; } if (n > 0) Paths.Write(F, MiniJson.Write(T)); return n; }
    }
}
