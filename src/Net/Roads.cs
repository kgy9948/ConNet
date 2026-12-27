// 브라우저만의 접속 길: 암호화 DNS 와 우회. 고르기 전에는 아무것도 돌지 않고, 고르면 우리 웹 엔진만 이 길을 씀 (PC 의 다른 프로그램과 설정은 그대로)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using ConNet.Filter;
using ConNet.Net;
using NowKit;

namespace ConNet
{
    public static class Roads
    {
        static Relay _r; static string _dns = "", _direct = ""; public static readonly HashSet<string> Once = new HashSet<string>();   // Once: 비공개 탭에서 고른 사이트 (남기지 않음)
        static string FileOf => Path.Combine(Paths.Data, "ways.json");
        public static bool Dns => Opts.Str("net.dns") != "off" && Server() != null; public static DnsServer Server() { string id = Opts.Str("net.dns"); return id == "own" ? Doh.Own(Opts.Str("net.dnsown")) : Doh.Known.FirstOrDefault(x => x.Id == id); }
        static string WayOf(string host) { string site = Psl.Site(host); if (site.Length == 0) return null; lock (Once) if (Once.Contains(site)) return "auto"; var w = _ways; if (w.TryGetValue(site, out var v)) return v == "off" ? null : v; return _all ? "auto" : null; }
        // 중계는 다른 줄에서 물어보므로 사이트 목록의 사본을 봄
        static volatile Dictionary<string, string> _ways = new Dictionary<string, string>(); static volatile bool _all; static void Copy() { var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); foreach (var p in Profile.All) foreach (var x in p.Sites.All) { var v = x.Value.S("way"); if (v.Length > 0 && !d.ContainsKey(x.Key)) d[x.Key] = v; } _ways = d; _all = Opts.On("net.way"); }
        /// <summary>고른 것이 하나라도 있는가. 직접 정한 프록시가 있으면 그것이 먼저</summary>
        public static bool Want { get { if (Opts.Str("proxy").Trim().Length > 0) return false; if (Dns || Opts.Str("net.dns") == "own" || Opts.On("net.way")) return true; lock (Once) if (Once.Count > 0) return true; return Profile.All.Any(p => p.Sites.All.Any(x => x.Value.S("way").Length > 0 && x.Value.S("way") != "off")); } }
        public static bool On => _r != null && _r.On && Web.Args.Contains("socks5://127.0.0.1:" + _r.Port); public static string Why(string host) => On ? _r.Why(host) : null; public static Relay Now => _r;
        internal static Func<string, int, System.Net.IPEndPoint> TestFake; public static bool Detours(string host) => On && WayOf(host) != null;
        public const string Home = "*.local *.lan *.home *.internal *.localdomain *.ts.net *.test";
        /// <summary>엔진에 줄 인자. 우리 길이 필요 없으면 빈 글</summary>
        public static string Arg()
        {
            Copy(); if (!Want) return ""; if (_r == null || !_r.On) { _r = new Relay { Fake = App.Quiet ? (h, p) => TestFake?.Invoke(h, p) : (Func<string, int, System.Net.IPEndPoint>)null, Ours = Ours, Bypass = WayOf, Log = s => Kit.Log("접속 길: " + s) }; LoadBook(); _r.Book.Changed = SaveBook; try { _r.Start(); } catch (Exception ex) { Kit.Log("접속 길을 열지 못함: " + ex.Message); } } Names();
            return "--proxy-server=socks5://127.0.0.1:" + Math.Max(1, _r.Port) + " --proxy-bypass-list=" + string.Join(";", (Home + " " + Opts.Str("net.direct")).Split(new[] { ' ', ',', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries).Where(x => System.Text.RegularExpressions.Regex.IsMatch(x, @"^(\*\.)?[A-Za-z0-9.\-]{1,100}$")).Concat(new[] { "<local>", "10.0.0.0/8", "172.16.0.0/12", "192.168.0.0/16", "169.254.0.0/16", "100.64.0.0/10", "[fc00::]/7", "[fe80::]/10" }).Distinct());
        }
        static void Names() { string k = Opts.Str("net.dns") + "|" + (Opts.Str("net.dns") == "own" ? Opts.Str("net.dnsown") : ""); if (_r == null || k == _dns && _r.Names != null == (Opts.Str("net.dns") != "off")) return; _dns = k; var s = Server(); _r.Names = Opts.Str("net.dns") == "off" ? null : new Doh(s ?? new DnsServer { Host = "", Path = "/" }); }   // 직접 적은 서버가 잘못되면 보통 DNS 로 새지 않고 오류
        static void LoadBook() { try { _r.Book.Load(Paths.ReadJson(FileOf).Where(x => x.Value is string).Select(x => new KeyValuePair<string, string>(x.Key, (string)x.Value))); } catch { } }
        /// <summary>사용자가 고른 사이트의 것만 남김. 저절로 찾은 다른 사이트와 비공개 탭의 것은 켠 동안만</summary>
        static void SaveBook() { try { var d = new Dictionary<string, object>(); foreach (var x in _r.Book.All) if (_ways.ContainsKey(Psl.Site(x.Key))) d[x.Key] = x.Value; Paths.Write(FileOf, MiniJson.Write(d)); } catch { } }

        /// <summary>설정이 바뀜: DNS 서버나 방법은 바로, 길을 새로 쓰거나 그만둘 때는 엔진을 다시 시작</summary>
        public static void Changed() { Copy(); if (_r != null) { Names(); } if (Web.Env != null && Web.NeedsRestart) App.Post(() => _ = App.FreshEngine(null)); }
        public static void After() { if (!Want && _r != null) { _r.Dispose(); _r = null; _dns = ""; } }
        /// <summary>이 사이트를 우회해서. 엔진이 아직 우리 길을 쓰지 않으면 엔진을 다시 시작한 뒤에 감</summary>
        public static void Detour(Tab t, string url) { string site = Psl.Site(Urls.Host(url)); if (site.Length == 0) return; if (t.Private) lock (Once) Once.Add(site); else t.Profile.Sites.Set(site, "way", "auto"); _r?.Book.Forget(Urls.Host(url)); if (On) t.Go(url); else _ = App.FreshEngine(() => t.Go(url)); }

        // ── 우리 엔진이 연 연결인가: 위로 올라가 ConNet 이 나오면 우리 것 ──
        [DllImport("ntdll.dll")] static extern int NtQueryInformationProcess(IntPtr h, int c, ref PBI i, int n, out int r); [StructLayout(LayoutKind.Sequential)] struct PBI { public IntPtr a, b, c, d; public IntPtr pid, parent; } [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int a, bool i, int pid); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        static readonly Dictionary<int, (bool ok, DateTime at)> _pids = new Dictionary<int, (bool, DateTime)>(); static readonly int Me = Process.GetCurrentProcess().Id;
        static int Parent(int pid) { var h = OpenProcess(0x1000, false, pid); if (h == IntPtr.Zero) return 0; try { var i = new PBI(); return NtQueryInformationProcess(h, 0, ref i, Marshal.SizeOf(i), out _) == 0 ? (int)i.parent : 0; } finally { CloseHandle(h); } }
        internal static bool Ours(int pid) { if (pid <= 4) return false; if (pid == Me) return true; lock (_pids) if (_pids.TryGetValue(pid, out var x) && (DateTime.UtcNow - x.at).TotalSeconds < 20) return x.ok; int p = pid; bool ok = false; for (int i = 0; i < 4 && p > 4; i++) { p = Parent(p); if (p == Me) { ok = true; break; } } lock (_pids) { if (_pids.Count > 200) _pids.Clear(); _pids[pid] = (ok, DateTime.UtcNow); } return ok; }
    }

    public static partial class App
    {
        static bool _fresh;
        /// <summary>엔진만 다시 시작 (창과 탭은 그대로, 페이지는 다시 읽음). 쓰던 글이나 받는 중인 파일이 있으면 먼저 물어봄</summary>
        public static async Task FreshEngine(Action then)
        {
            if (_fresh) return; _fresh = true; try
            {
                var busy = Tabs.Where(t => t.C != null && (t.Dirty || Downloads.Busy(t.C))).ToList(); if (busy.Count > 0) { var w = Active ?? Windows.FirstOrDefault(); if (w != null && !w.AskPlain(I18n.T("웹 엔진을 다시 시작할까요?") + "\n" + I18n.F("탭 {0}개에 쓰던 글이나 받는 중인 파일이 있습니다. 다시 시작하면 사라질 수 있습니다.", busy.Count), "다시 시작")) return; }
                var gone = new TaskCompletionSource<bool>(); uint pid = Web.BrowserPid; void G() => gone.TrySetResult(true); Web.BrowserGone += G; bool had = Web.Env != null; _died = DateTime.UtcNow; SaveSession(false);
                foreach (var t in Tabs) t.DropShelf(); foreach (var t in Tabs.Concat(Windows.SelectMany(w => new[] { w.Side.WebTab, w.PeekV.T })).Where(x => x?.C != null).ToList()) try { t.Discard(); } catch (Exception ex) { Kit.Log("엔진 정리: " + ex.Message); } Downloads.EngineGone();
                if (had) { if (await Task.WhenAny(gone.Task, Task.Delay(6000)) != gone.Task && pid != 0) try { using (var p = Process.GetProcessById((int)pid)) if (Roads.Ours((int)pid)) { Kit.Log("엔진이 스스로 닫히지 않아 끝냄"); p.Kill(); p.WaitForExit(3000); } } catch { } } Web.BrowserGone -= G; _died = DateTime.UtcNow; Web.Kill(); Roads.After();
                foreach (var w in Windows.ToList()) w.WakeShown(); then?.Invoke();
            }
            finally { _fresh = false; }
        }
    }
}
