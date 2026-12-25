// 성능 제어: 프로세스별 메모리 · CPU 재기, 램/CPU 상한, 탭 재우기 · 내리기, 게임 모드, 배터리 절약
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed class ProcRow { public int Pid; public string Kind = "", Title = ""; public List<string> Tabs = new List<string>(); public double Mb, Cpu; }

    public static class Native
    {
        [DllImport("kernel32.dll", SetLastError = true)] public static extern IntPtr OpenProcess(uint a, bool i, int pid);
        [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern bool GetProcessTimes(IntPtr h, out long c, out long e, out long k, out long u);
        [DllImport("kernel32.dll")] public static extern bool SetPriorityClass(IntPtr h, uint c);
        [DllImport("psapi.dll")] public static extern bool EmptyWorkingSet(IntPtr h);
        [StructLayout(LayoutKind.Sequential)] struct PMC { public uint cb, pf; public UIntPtr pws, ws, qpp, qp, qpn, qn, pg, ppg, priv; public UIntPtr privWs; public ulong shared; }
        [DllImport("psapi.dll")] static extern bool GetProcessMemoryInfo(IntPtr h, out PMC m, uint cb);
        [StructLayout(LayoutKind.Sequential)] struct PT { public uint v, mask, state; }
        [DllImport("kernel32.dll")] static extern bool SetProcessInformation(IntPtr h, int c, ref PT p, int n);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateJobObjectW(IntPtr a, string n);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(IntPtr j, int c, ref CpuRate r, int n);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool SetInformationJobObject(IntPtr j, int c, ref ExtLimit r, int n);
        [DllImport("kernel32.dll", SetLastError = true)] public static extern bool AssignProcessToJobObject(IntPtr j, IntPtr p);
        [StructLayout(LayoutKind.Sequential)] struct CpuRate { public uint flags, rate; }
        [StructLayout(LayoutKind.Sequential)] struct ExtLimit { public long t1, t2; public uint flags; public UIntPtr minWs, maxWs; public uint active; public UIntPtr aff; public uint prio, sched; public ulong r1, r2, r3, r4, r5, r6; public UIntPtr procMem, jobMem, peakP, peakJ; }
        public const uint Query = 0x1000, SetInfo = 0x0200, Quota = 0x0100, Term = 0x0001;
        public static bool Sample(int pid, out double mb, out long ticks) { mb = 0; ticks = 0; var h = OpenProcess(Query, false, pid); if (h == IntPtr.Zero) return false; try { uint n = (uint)Marshal.SizeOf(typeof(PMC)); if (GetProcessMemoryInfo(h, out var m, n) && m.privWs != UIntPtr.Zero) mb = m.privWs.ToUInt64() / 1048576.0; else if (GetProcessMemoryInfo(h, out m, n - 16)) mb = m.priv.ToUInt64() / 1048576.0; if (GetProcessTimes(h, out _, out _, out long k, out long u)) ticks = k + u; return true; } finally { CloseHandle(h); } }
        /// <summary>효율 모드(EcoQoS): 전력을 아끼는 코어 · 클럭으로</summary>
        public static void Eco(int pid, bool on, bool idle = false) { var h = OpenProcess(SetInfo | Query, false, pid); if (h == IntPtr.Zero) return; try { var p = new PT { v = 1, mask = on ? 1u : 0u, state = on ? 1u : 0u }; try { SetProcessInformation(h, 4, ref p, Marshal.SizeOf(p)); } catch { } SetPriorityClass(h, idle ? 0x40u : on ? 0x4000u : 0x20u); } finally { CloseHandle(h); } }
        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(uint f, uint pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr h, ref PE e);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr h, ref PE e);
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct PE { public uint size, usage, pid; public UIntPtr heap; public uint mod, threads, parent; public int prio; public uint flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string exe; }
        /// <summary>이 프로세스가 직접 띄운 웹 엔진들</summary>
        public static List<int> Children(int me) { var l = new List<int>(); var h = CreateToolhelp32Snapshot(2, 0); if (h == new IntPtr(-1)) return l; try { var e = new PE { size = (uint)Marshal.SizeOf(typeof(PE)) }; if (Process32FirstW(h, ref e)) do { if (e.parent == me && string.Equals(e.exe, "msedgewebview2.exe", StringComparison.OrdinalIgnoreCase)) l.Add((int)e.pid); } while (Process32NextW(h, ref e)); } finally { CloseHandle(h); } return l; }
        [DllImport("kernel32.dll")] static extern bool IsProcessInJob(IntPtr p, IntPtr j, out bool r);
        public static bool InJob(int pid, IntPtr j) { var h = OpenProcess(Query, false, pid); if (h == IntPtr.Zero) return false; IsProcessInJob(h, j, out bool r); CloseHandle(h); return r; }
        public static IntPtr Job() => CreateJobObjectW(IntPtr.Zero, null);
        /// <summary>CPU 상한 (PC 전체의 몇 %). 0 = 풀기</summary>
        public static bool CpuCap(IntPtr j, double pct) { var r = new CpuRate { flags = pct > 0 && pct < 100 ? 1u | 4u : 0u, rate = (uint)Math.Max(100, Math.Min(10000, pct * 100)) }; if (r.flags == 0) r.rate = 0; return SetInformationJobObject(j, 15, ref r, Marshal.SizeOf(r)); }
        /// <summary>메모리 상한 (프로세스 하나의 커밋, MB). 0 = 풀기</summary>
        public static bool MemCap(IntPtr j, double mb) { var e = new ExtLimit(); if (mb > 0) { e.flags = 0x100; e.procMem = (UIntPtr)(ulong)(mb * 1048576); } return SetInformationJobObject(j, 9, ref e, Marshal.SizeOf(e)); }
        [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rc r);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassNameW(IntPtr h, System.Text.StringBuilder s, int n);
        [StructLayout(LayoutKind.Sequential)] struct Rc { public int L, T, R, B; }
        /// <summary>다른 프로그램이 화면 전체를 쓰는 게임(또는 D3D 전체 화면)인가. 게임 이름(실행 파일)</summary>
        public static string FullGame()
        {
            try
            {
                var h = GetForegroundWindow(); if (h == IntPtr.Zero) return null; GetWindowThreadProcessId(h, out uint pid); if (pid == Process.GetCurrentProcess().Id || pid == Web.BrowserPid) return null; int st; bool d3d = SHQueryUserNotificationState(out st) == 0 && st == 3;
                var sb = new System.Text.StringBuilder(64); GetClassNameW(h, sb, 64); string cls = sb.ToString(); if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls.StartsWith("Windows.UI") || cls == "XamlExplorerHostIslandWindow") return null;
                if (!d3d) { if (!GetWindowRect(h, out var r)) return null; var s = Screen.FromHandle(h).Bounds; if (r.L > s.Left || r.T > s.Top || r.R < s.Right || r.B < s.Bottom) return null; }
                using (var p = Process.GetProcessById((int)pid)) { string n = p.ProcessName; string l = n.ToLowerInvariant(); if (new[] { "explorer", "chrome", "msedge", "firefox", "brave", "opera", "vivaldi", "whale", "vlc", "potplayermini64", "potplayer", "mpc-hc64", "powerpnt", "applicationframehost", "lockapp", "logonui", "devenv", "code", "obs64", "searchhost", "mstsc", "wmplayer", "video.ui", "netflix" }.Contains(l)) return null; return d3d || GpuBusy(p) ? n : null; }
            }
            catch { return null; }
        }
        // 테두리 없는 전체 화면: 그래픽 라이브러리를 쓰는 큰 프로그램만 게임으로 봄 (읽을 수 없으면 게임 보호 프로그램으로 보고 게임 취급)
        static bool GpuBusy(Process p) { try { return p.WorkingSet64 > 500L * 1048576 && p.Threads.Count > 20; } catch { return true; } }
    }

    /// <summary>지금 쓰는 양 재기 (엔진 프로세스 나무 + 우리 창)</summary>
    public static class Procs
    {
        static readonly Dictionary<int, long> _last = new Dictionary<int, long>(); static long _at; public static double TotalMb, TotalCpu; public static List<ProcRow> Rows = new List<ProcRow>();
        public static List<ProcRow> Quick()
        {
            var l = new List<ProcRow>(); long now = Stopwatch.GetTimestamp(); double dt = _at == 0 ? 0 : (now - _at) * 1e7 / Stopwatch.Frequency * Environment.ProcessorCount; var keep = new Dictionary<int, long>();
            void Add(int pid, string kind) { if (!Native.Sample(pid, out double mb, out long t)) return; double c = dt > 0 && _last.TryGetValue(pid, out long o) ? Math.Max(0, (t - o) * 100.0 / dt) : 0; keep[pid] = t; l.Add(new ProcRow { Pid = pid, Kind = kind, Mb = mb, Cpu = c }); }
            Add(Process.GetCurrentProcess().Id, "app"); if (Web.Env != null) try { foreach (var p in Web.Env.GetProcessInfos()) Add(p.ProcessId, p.Kind.ToString()); } catch { }
            _last.Clear(); foreach (var k in keep) _last[k.Key] = k.Value; _at = now; TotalMb = l.Sum(x => x.Mb); TotalCpu = l.Sum(x => x.Cpu); Rows = l; return l;
        }
        /// <summary>렌더러가 어느 탭의 것인지까지</summary>
        public static async Task<List<ProcRow>> Full()
        {
            var l = Quick(); if (Web.Env == null) return l; try
            {
                var tabs = App.Windows.SelectMany(w => w.Tabs).Where(t => t.C != null).ToList(); var byFrame = new Dictionary<uint, Tab>(); foreach (var t in tabs) try { byFrame[t.W.FrameId] = t; } catch { }
                foreach (var x in await Web.Env.GetProcessExtendedInfosAsync())
                {
                    var row = l.FirstOrDefault(r => r.Pid == x.ProcessInfo.ProcessId); if (row == null) continue;
                    foreach (var f in x.AssociatedFrameInfos) { var top = f; int i = 0; while (top.ParentFrameInfo != null && i++ < 40) top = top.ParentFrameInfo; if (byFrame.TryGetValue(top.FrameId, out var t)) { if (!row.Tabs.Contains(t.Id)) row.Tabs.Add(t.Id); if (f.ParentFrameInfo == null) row.Title = row.Title.Length == 0 ? t.ShownTitle : row.Title + " · " + t.ShownTitle; else if (row.Title.Length == 0) row.Title = I18n.T("안쪽 틀") + ": " + Urls.Host(f.Source); } }
                }
            }
            catch (Exception ex) { Kit.Log("프로세스 정보: " + ex.Message); }
            return l;
        }
        public static double MbOf(Tab t) => Rows.Where(r => r.Tabs.Contains(t.Id)).Sum(r => r.Mb / Math.Max(1, r.Tabs.Count));
    }

    /// <summary>상한 지키기 · 탭 재우기</summary>
    public static class Governor
    {
        static Timer _t; static IntPtr _job; static double _cpu = -1, _mem = -1; static int _n; public static string Last = ""; public static int Slept, Dropped; static bool _busy;
        static readonly HashSet<int> _eco = new HashSet<int>();
        public static void Start() { if (_t != null) return; _t = new Timer { Interval = 3000 }; _t.Tick += (s, e) => { try { Tick(); } catch (Exception ex) { Kit.Log("성능 관리: " + ex.Message); } }; _t.Start(); Web.ProcsChanged += () => Limits(true); Opts.Changed += k => { if (k.StartsWith("cpu") || k.StartsWith("ram") || k.StartsWith("game") || k.StartsWith("battery") || k == "eco.bg") Limits(true); if (k.StartsWith("net.")) foreach (var t in App.Tabs.Where(x => x.C != null)) _ = t.NetLimit(); }; }
        public static bool Saver { get { string b = Opts.Str("battery"); if (b == "on") return true; if (b == "off") return false; var p = SystemInformation.PowerStatus; return p.PowerLineStatus == PowerLineStatus.Offline && p.BatteryLifePercent <= Opts.Num("battery.below") / 100 && (p.BatteryChargeStatus & BatteryChargeStatus.NoSystemBattery) == 0; } }
        static double CpuNow { get { double c = Opts.Num("cpu.cap"); if (GameMode.Active) c = c > 0 ? Math.Min(c, Opts.Num("game.cpu")) : Opts.Num("game.cpu"); else if (Saver) c = c > 0 ? Math.Min(c, 40) : 40; return c >= 100 ? 0 : c; } }
        static double SoftNow { get { double r = Opts.Num("ram.soft"); if (GameMode.Active) r = r > 0 ? Math.Min(r, Opts.Num("game.ram")) : Opts.Num("game.ram"); return r; } }

        // 엔진의 모든 자식(페이지 · GPU · 네트워크)은 샌드박스마다 자기 작업 개체에 들어 있어서, 나중에 한 작업으로 모을 수 없음.
        // 그래서 엔진 본체가 막 켜졌을 때(자식을 만들기 전) 본체를 우리 작업에 넣음: 그 뒤의 자식은 저절로 따라 들어옴 → CPU 상한이 전체에 걸림
        /// <summary>엔진을 켜는 동안 부름: 우리 자식으로 뜨는 엔진 본체를 찾아 작업에 넣음</summary>
        public static void Catch()
        {
            if (_catching) return; _catching = true; if (_job == IntPtr.Zero) _job = Native.Job(); int me = Process.GetCurrentProcess().Id; var skip = new HashSet<int>(Native.Children(me));
            var th = new System.Threading.Thread(() =>
            {
                try
                {
                    var sw = Stopwatch.StartNew(); while (sw.ElapsedMilliseconds < 15000)
                    {
                        foreach (int pid in Native.Children(me)) if (!skip.Contains(pid)) { var h = Native.OpenProcess(Native.Quota | Native.Term | Native.Query, false, pid); bool ok = h != IntPtr.Zero && Native.AssignProcessToJobObject(_job, h); if (h != IntPtr.Zero) Native.CloseHandle(h); Caught = ok ? pid : 0; if (!ok) Kit.Log("엔진을 작업에 넣지 못함 " + Marshal.GetLastWin32Error()); App.Post(() => { _cpu = -1; Limits(true); }); return; }
                        System.Threading.Thread.Sleep(2);
                    }
                }
                catch (Exception ex) { Kit.Log("엔진 작업: " + ex.Message); } finally { _catching = false; }
            }) { IsBackground = true, Priority = System.Threading.ThreadPriority.AboveNormal }; th.Start();
        }
        static volatile bool _catching; public static volatile int Caught; static readonly Dictionary<int, IntPtr> _ram = new Dictionary<int, IntPtr>();
        /// <summary>CPU: 엔진 전체 작업에. 램 상한: 페이지 프로세스마다 따로 (넘은 페이지만 멈추고 브라우저 본체는 살아 있게)</summary>
        public static void Limits(bool force = false)
        {
            double c = CpuNow, m = Opts.Num("ram.hard"); if (m > 0) m = Math.Max(256, m);
            if (_job != IntPtr.Zero && c != _cpu && (c > 0 || _cpu > 0)) { if (Native.CpuCap(_job, c)) _cpu = c; else Kit.Log("CPU 상한 실패 " + Marshal.GetLastWin32Error()); }
            if ((m > 0 || _ram.Count > 0) && Web.Env != null) try
            {
                var live = new HashSet<int>(); foreach (var p in Web.Env.GetProcessInfos()) { if (p.Kind != CoreWebView2ProcessKind.Renderer) continue; live.Add(p.ProcessId); if (m <= 0 || _ram.ContainsKey(p.ProcessId)) continue; var h = Native.OpenProcess(Native.Quota | Native.Term | Native.Query, false, p.ProcessId); if (h == IntPtr.Zero) continue; var j = Native.Job(); if (Native.MemCap(j, m) && Native.AssignProcessToJobObject(j, h)) _ram[p.ProcessId] = j; else { Kit.Log("램 상한 실패 " + Marshal.GetLastWin32Error()); Native.CloseHandle(j); } Native.CloseHandle(h); }
                foreach (var k in _ram.Keys.Where(k => !live.Contains(k)).ToList()) { Native.CloseHandle(_ram[k]); _ram.Remove(k); } if (m != _mem) foreach (var j in _ram.Values) Native.MemCap(j, m); _mem = m;
            } catch (Exception ex) { Kit.Log("램 상한: " + ex.Message); }
            Eco();
        }
        public static int Limited => _cpu > 0 ? (_eng?.Count ?? 0) : _ram.Count; static List<ProcRow> _eng => Procs.Rows.Where(r => r.Kind != "app").ToList(); public static double CpuCapNow => _cpu; public static bool Holds(int pid) => _job != IntPtr.Zero && Native.InJob(pid, _job); public static bool RamHeld(int pid) => _ram.TryGetValue(pid, out var j) && Native.InJob(pid, j);
        static void Eco()
        {
            if (Web.Env == null) return; bool all = GameMode.Active || Saver, bg = Opts.On("eco.bg"); try
            {
                bool shown = App.Windows.Any(w => w.Visible && w.WindowState != FormWindowState.Minimized); var live = new HashSet<int>();
                foreach (var p in Web.Env.GetProcessInfos()) { live.Add(p.ProcessId); bool want = all || (bg && !shown && p.Kind == CoreWebView2ProcessKind.Renderer && !App.Tabs.Any(t => t.Audible)); if (want == _eco.Contains(p.ProcessId)) continue; Native.Eco(p.ProcessId, want, GameMode.Active); if (want) _eco.Add(p.ProcessId); else _eco.Remove(p.ProcessId); }
                _eco.IntersectWith(live);
            }
            catch { }
        }
        static async void Tick()
        {
            GameMode.Poll(); if (_busy) return; _busy = true; try
            {
                _n++; Procs.Quick(); if (_n % 3 == 0) Eco(); if (_n % 5 == 0) Limits(); await Rest(); double lim = SoftNow; if (lim > 0 && Procs.TotalMb > lim) await Squeeze(lim); App.Tick(_n);
            }
            finally { _busy = false; }
        }
        /// <summary>안 보는 탭: 정한 시간이 지나면 재우고, 더 지나면 메모리에서 내림</summary>
        static async Task Rest()
        {
            if (!Opts.On("sleep.on")) return; double k = Saver ? 0.3 : 1; double sm = Opts.Num("sleep.min") * k, dm = Opts.Num("discard.min") * k; var now = DateTime.UtcNow; foreach (var t in App.Tabs.Where(x => x.C != null && !x.Showing && !x.Inside).ToList()) { double idle = (now - t.Seen).TotalMinutes; if (t.State == TabState.Asleep && idle > dm && t.CanRest) { t.Discard(); Dropped++; } else if (t.State == TabState.Live && idle > sm && t.CanRest) { if (await t.Sleep()) Slept++; } }
        }
        /// <summary>메모리 상한을 넘으면: 가장 오래 안 본 탭부터 내림. 그래도 넘으면 남은 것을 절약 상태로</summary>
        public static async Task Squeeze(double lim)
        {
            await Procs.Full(); double need = Procs.TotalMb - lim; if (need <= 0) return; int n = 0; foreach (var t in App.Tabs.Where(x => x.C != null && !x.Showing && !x.Inside && x.CanRest).OrderBy(x => x.Seen).ToList()) { double mb = Procs.MbOf(t); if (await t.Unsaved() || t.Showing) continue; t.Discard(); Dropped++; n++; need -= Math.Max(20, mb); if (need <= 0) break; }
            if (need > 0) foreach (var t in App.Tabs.Where(x => x.C != null && !(GameMode.Active && x.Audible))) try { t.W.MemoryUsageTargetLevel = CoreWebView2MemoryUsageTargetLevel.Low; } catch { }
            if (n > 0) { Last = I18n.F("{0} 한도를 넘어 탭 {1}개를 내렸습니다", DateTime.Now.ToString("HH:mm"), n); Kit.Log(Last); GC.Collect(2, GCCollectionMode.Optimized); }
        }
        public static async Task<int> FreeNow() { int n = 0; foreach (var t in App.Tabs.Where(x => x.C != null && !x.Showing && !x.Inside && x.CanRest).ToList()) { if (await t.Unsaved() || t.Showing) continue; t.Discard(); n++; } Dropped += n; await Task.Delay(300); GC.Collect(); foreach (var p in Procs.Quick()) { var h = Native.OpenProcess(Native.SetInfo | Native.Query | Native.Quota, false, p.Pid); if (h != IntPtr.Zero) { Native.EmptyWorkingSet(h); Native.CloseHandle(h); } } return n; }
    }

    /// <summary>게임 모드: 전체 화면 게임을 하는 동안 탭을 재우고 CPU · 램을 낮춤. 소리 나는 탭은 남길 수 있음</summary>
    public static class GameMode
    {
        public static bool Active; public static string Game = ""; public static event Action Changed; static int _miss; public static Func<string> Detect = Native.FullGame;
        public static void Poll()
        {
            string m = Opts.Str("game"); string g = m == "off" ? null : m == "on" ? "" : Detect(); if (g != null) { _miss = 0; if (!Active) On(g); else Game = g; } else if (Active && (m == "off" || ++_miss >= 2)) Off();
        }
        static async void On(string game)
        {
            Active = true; Game = game; Kit.Log("게임 모드 켬 " + game); Governor.Limits(true); bool forced = Opts.Str("game") == "on"; Changed?.Invoke();
            foreach (var t in App.Tabs.Where(x => x.C != null && !x.Inside).ToList()) { if (t.Audible && !t.Muted && Opts.On("game.keepaudio")) continue; if (t.Showing && (forced || t.Win.OnOtherScreen())) continue; if (t.Dirty || t.Loading) continue; await t.Sleep(); }
            GC.Collect();
        }
        static void Off() { Active = false; Game = ""; _miss = 0; Kit.Log("게임 모드 끔"); Governor.Limits(true); foreach (var w in App.Windows) w.WakeShown(); Changed?.Invoke(); }
    }
}
