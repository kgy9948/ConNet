// 앱 전체: 창들 · 세션 저장과 되살리기 · 한 번만 켜기(파이프) · 통계
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public static partial class App
    {
        public static readonly List<BrowserForm> Windows = new List<BrowserForm>(); public static BrowserForm Active => _act != null && Windows.Contains(_act) ? _act : Windows.FirstOrDefault(w => !w.Private) ?? Windows.FirstOrDefault(); static BrowserForm _act;
        public static IEnumerable<Tab> Tabs => Windows.SelectMany(w => w.Tabs); public static Thread UiThread; public static bool Quitting, Quiet; public static Control Ui;
        public static readonly List<Dictionary<string, object>> Closed = new List<Dictionary<string, object>>();   // 닫은 탭 (다시 열기)
        static ApplicationContext _ctx; static bool _dirty; static readonly Stopwatch Up = Stopwatch.StartNew(); public static double StartMs;
        public static void SetActive(BrowserForm f) => _act = f;

        // ── 시작 ──
        public static void Run(List<string> urls, bool priv)
        {
            UiThread = Thread.CurrentThread; Application.EnableVisualStyles(); try { Application.SetCompatibleTextRenderingDefault(false); } catch { } Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => { Kit.Log("오류: " + e.Exception); if (!Quiet) Active?.Toast(I18n.T("문제가 생겼습니다") + ": " + e.Exception.Message); }; AppDomain.CurrentDomain.UnhandledException += (s, e) => { Kit.Log("치명적 오류: " + e.ExceptionObject); try { SaveSession(false); } catch { } };
            I18n.Init(Opts.Str("lang")); Ui = new Control(); var _h = Ui.Handle; Skin.Load(); Downloads.Load(); DevRules.Load(); LoadStats(); Tab.TotalBlocked = (long)_stat.N("blocked"); ListStore.Ready += () => Post(() => { Tab.Rev++; foreach (var w in Windows) w.ListsChanged(); }); ListStore.Start(); NowWeb.Changed += () => { foreach (var w in Windows) { if (w.StartV.Visible) w.StartV.Invalidate(); foreach (var t in w.Tabs.Where(x => x.Inside && x.C != null && x.Url.StartsWith("now://nowapps"))) Bridge.Push(t, "now", null); } };
            _ctx = new ApplicationContext(); Opts.Changed += OnOpt; Opts.Changed += k => { if (k.StartsWith("snd.")) Sound.Again(); }; Skin.Changed += () => { foreach (var w in Windows.ToList()) w.SkinChanged(); }; GameMode.Changed += () => { foreach (var w in Windows) w.GameChanged(); foreach (var f in FloatWin.All.ToList()) f.Game(GameMode.Active); };
            Downloads.Done += d => { Active?.DownloadDone(d); }; Microsoft.Win32.SystemEvents.UserPreferenceChanged += (s, e) => { if (e.Category == Microsoft.Win32.UserPreferenceCategory.General) Post(Skin.SystemChanged); }; System.Net.NetworkInformation.NetworkChange.NetworkAvailabilityChanged += (s, e) => { if (e.IsAvailable) Post(async () => { await Task.Delay(1500); foreach (var t in Tabs.Where(x => x.Offline && x.Notice?.Kind == "error").ToList()) t.Reload0(); }); };
            bool any = !priv && Restore(); Post(Downloads.Again); if (urls.Count > 0 || !any) { var w = any && !priv ? Active : NewWindow(Profile.All[0], priv, null, false); if (urls.Count > 0) foreach (var u in urls) w.Open(u, null, true); else if (w.Tabs.Count == 0) StartTabs(w); w.ShowSoon(); }
            if (!Opts.On("firstrun.done") && !priv && urls.Count == 0) { var c0 = Active?.Cur; if (c0 != null && c0.IsStart) c0.Go("now://welcome"); else Active?.Open("now://welcome", null, true); } StartMs = Up.Elapsed.TotalMilliseconds; Governor.Start(); Listen(); Sync.Start(); Application.Run(_ctx); Sync.Stop();
        }
        static void StartTabs(BrowserForm w) { if (Opts.Str("start.mode") == "pages") foreach (var u in Opts.Str("start.pages").Split('\n').Select(x => Urls.FromInput(x)).Where(x => x != null).Take(30)) w.Open(u, null, w.Tabs.Count == 0, null, true); if (w.Tabs.Count == 0) w.Open(Tab.Start, null, true); }
        public static void Post(Action a) { try { Ui.BeginInvoke(a); } catch { } }
        static void OnOpt(string k)
        {
            if (k == "yt.on" || k == "yt.mode" || k == "shield.on") Yt.ResetRetry();
            if (k == "now.on") NowWeb.Look(true); if (k == "path.words" && !Opts.On(k)) foreach (var p in Profile.All) p.History.ForgetWords(); if (!k.StartsWith("pip.") && !k.StartsWith("now.") && !k.StartsWith("follow.") && !k.StartsWith("path.")) Tab.Rev++; if (k == "theme" || k.StartsWith("theme.") || k.StartsWith("palette.") || k == "density" || k == "ui.scale" || k == "skin.custom") Skin.Load(); if (k == "lang") { I18n.Init(Opts.Str("lang")); foreach (var w in Windows) w.SkinChanged(); }
            if (k == "filters.mine") Task.Run(() => { ListStore.CompileMine(); Tab.Rev++; }); if (k == "lists.on" || k == "lists.custom" || k == "cookiebanner") Task.Run(() => ListStore.Update(false)); if (k == "dev.rules") DevRules.Load(); if (k == "keys") Keymap.Load(); if (k == "page.scheme" || k == "theme") foreach (var t in Tabs.Where(x => x.C != null)) try { t.W.Profile.PreferredColorScheme = Tab.Scheme(); } catch { }
            foreach (var w in Windows.ToList()) w.OptChanged(k); if (k.StartsWith("net.") || k == "proxy" && Roads.Now != null) Roads.Changed();
        }
        public static BrowserForm NewWindow(Profile p, bool priv, Rectangle? at = null, bool show = true) { var w = new BrowserForm(p, priv); if (at != null) { w.StartPosition = FormStartPosition.Manual; w.Bounds = at.Value; } Windows.Add(w); if (show) w.ShowSoon(); return w; }
        /// <summary>창이 닫힘. 마지막 창이면 끝냄 (그 창의 탭은 세션에 남겨 둠)</summary>
        public static void WindowGone(BrowserForm w)
        {
            if (Windows.Count == 1 && !Quitting) { Quitting = true; SaveLast(); } Windows.Remove(w); if (!Quitting && !w.Private) { _dirty = true; }
            w.Dispose0(); if (!Windows.Any(x => x.Private)) BrowserForm.PrivateNotes = null; if (Windows.Count == 0) Finish();
        }
        /// <summary>모두 끝냄. 저장하지 않은 내용이 있으면 먼저 한 번 물음 (ready: 끝내기로 정해진 뒤에 할 일)</summary>
        public static void Quit(Action ready = null) { if (Quitting) return; BrowserForm.Leaving(Active, Tabs.ToList(), () => { ready?.Invoke(); QuitNow(); }, true, "끝내기"); }
        public static Task<bool> MayQuit() { var r = new TaskCompletionSource<bool>(); BrowserForm.Leaving(Active, Tabs.ToList(), () => r.TrySetResult(true), true, "끝내기", () => r.TrySetResult(false)); return r.Task; }
        public static void QuitNow() { if (Quitting) return; Quitting = true; SaveLast(); foreach (var w in Windows.ToList()) w.Close(); if (Windows.Count == 0) Finish(); }
        /// <summary>실행 인자(실험 스위치)를 적용하려고 다시 시작</summary>
        public static void Restart() => Quit(() => _again = true); static bool _again;
        // ── Windows 가 끝날 때: 창마다 소식이 오고 창이 하나씩 닫히므로, 다 있을 때 한 번만 저장하고 다시는 쓰지 않음 ──
        static bool _ended;
        /// <summary>끝내도 되는지 물어 옴: 언제나 됨 (기다리게 하지 않음). 취소될 수 있으니 여기서는 저장만</summary>
        public static bool QueryEnd() { if (!_ended && !Quitting) { SaveLast(); _dirty = true; } return true; }
        /// <summary>정말 끝남 (또는 취소됨)</summary>
        public static void EndSession(bool yes) { if (!yes) { _dirty = true; return; } if (_ended || Quitting) return; _ended = Quitting = true; SaveLast(); try { foreach (var p in Profile.All) p.Save(); Downloads.Save(); SaveStats(); } catch (Exception ex) { Kit.Log("끝낼 때 저장: " + ex.Message); } }
        static async void Finish()
        {
            foreach (var p in Profile.All) { try { if (Opts.Num("history.days") > 0) p.History.Trim(Opts.Int("history.days")); } catch { } p.Save(); } Downloads.Save(); SaveStats(); foreach (var s in FolderServer.All.ToList()) s.Dispose();
            try { await ClearOnExit(); } catch (Exception ex) { Kit.Log("끌 때 지우기: " + ex.Message); } if (_again) try { _mx?.ReleaseMutex(); _mx?.Dispose(); } catch { } if (_again) try { Process.Start(new ProcessStartInfo(Kit.ExePath, Paths.Overridden ? "--data " + Kit.Quote(Paths.Data) : "") { UseShellExecute = false }); } catch (Exception ex) { Kit.Log("다시 시작: " + ex.Message); } if (!_again && !_ended) Upd.AtExit(); _ctx?.ExitThread();
        }
        /// <summary>설정에서 고른 것을 끌 때마다 지움 (history cookies cache …)</summary>
        static async Task ClearOnExit() { var w = Opts.Words("clear.exit"); if (w.Count == 0) return; if (w.Contains("history")) foreach (var p in Profile.All) p.History.Clear(0, 1e15); if (w.Contains("downloads")) { Downloads.All.Clear(); Paths.Write(Path.Combine(Paths.Data, "downloads.json"), "{}"); } if (Web.Env == null) return; if (w.Contains("cookies") || w.Contains("cache")) await Cleaner.Run(w.Where(x => x == "cookies" || x == "cache").ToList(), 0); }
        /// <summary>엔진 본체가 죽음: 모든 탭을 내려 두고 보이는 것만 다시 만듦</summary>
        static DateTime _died; public static void EngineDied() { if ((DateTime.UtcNow - _died).TotalSeconds < 2) return; _died = DateTime.UtcNow; Post(() => { Web.Kill(); Downloads.EngineGone(); foreach (var t in Tabs) t.DropShelf(); foreach (var t in Tabs.Concat(Windows.SelectMany(w => new[] { w.Side.WebTab, w.PeekV.T })).Where(x => x?.C != null).ToList()) try { t.Discard(); } catch (Exception ex) { Kit.Log("엔진 정리: " + ex.Message); } foreach (var w in Windows.ToList()) { w.Toast(I18n.T("웹 엔진이 멈춰 다시 시작했습니다")); w.WakeShown(); } }); }

        // ── 통계 ──
        static Dictionary<string, object> _stat = new Dictionary<string, object>(); static string StatF => Path.Combine(Paths.Data, "stats.json"); static void LoadStats() => _stat = Paths.ReadJson(StatF); public static double Since => _stat.N("since", J.Now);
        static void SaveStats() { _stat["blocked"] = (double)Tab.TotalBlocked; if (!_stat.ContainsKey("since")) _stat["since"] = J.Now; Paths.Write(StatF, MiniJson.Write(_stat)); }
        public static void Touch() => _dirty = true;
        public static void Tick(int n) { if (n % 1200 == 40) Upd.Look(); foreach (var w in Windows) if (w.Compact) w.Deck.Tick(); if (n == 1) foreach (var hs in Windows.Where(w => !w.Private).Select(w => w.Profile.History).Distinct().ToList()) Task.Run(() => { try { hs.Habits.Warm(); } catch (Exception ex) { Kit.Log("추천 준비: " + ex.Message); } }); if (n % 3 == 0 && _dirty) { _dirty = false; SaveSession(false); } if (n % 10 == 0) { foreach (var p in Profile.All) p.Save(); Downloads.Save(); } if (n % 20 == 0) Watch.Tick(); if (n % 100 == 0) SaveStats(); if (n % 1200 == 1199 && Opts.On("lists.auto")) Task.Run(() => ListStore.Update(false)); }

        // ── 세션 ──
        static string SesF => Path.Combine(Paths.Data, "session.json"); public static bool Crashed, Updated;   // Updated: 새 버전을 설치하며 꺼진 것 (고장이 아님)
        public static Dictionary<string, object> Pack() => MiniJson.O("v", 1, "ver", Kit.Version, "clean", false, "t", J.Now, "windows", J.List(Windows.Where(w => !w.Private && !w.Small && w.Tabs.Count > 0).Select(w => (object)w.Pack())));
        public static void SaveSession(bool clean, bool keep = false) { if (_restoring) return; var d = keep ? Paths.ReadJson(SesF) : Pack(); d["clean"] = clean; if (!keep && d.L("windows").Count == 0 && !clean) return; Paths.Write(SesF, MiniJson.Write(d)); }
        /// <summary>끝낼 때 한 번. 남길 창이 없으면(비공개 창 · 팝업만) 앞서 저장한 것을 지우지 않음</summary>
        static void SaveLast() => SaveSession(true, !Windows.Any(w => !w.Private && !w.Small && w.Tabs.Count > 0));
        static bool _restoring;
        static bool Restore()
        {
            var d = Paths.ReadJson(SesF); Crashed = d.Count > 0 && !d.B("clean", true); Updated = d.Count > 0 && d.S("ver", "0") != Kit.Version; if (d.L("windows").Count == 0) return false; bool keep = Upd.Keep(); if (Opts.Str("start.mode") != "session" && !Crashed && !keep) { try { File.Copy(SesF, Path.Combine(Paths.Data, "session.last.json"), true); } catch { } return false; }
            // 되살리다가 거듭 죽으면 이번에는 빈 창으로 (탭은 '지난 세션' 에 남김)
            int bad = (int)d.N("tries"); if (Crashed && bad >= 2) { try { File.Copy(SesF, Path.Combine(Paths.Data, "session.last.json"), true); } catch { } return false; } if (Crashed) { d["tries"] = (double)bad + 1; Paths.Write(SesF, MiniJson.Write(d)); }
            return Unpack(d) > 0;
        }
        public static int Unpack(Dictionary<string, object> d) { int n = 0; _restoring = true; try { foreach (var w in d.Objs("windows").Take(20)) { var f = NewWindow(Profile.Get(w.S("profile")), false, null, false); f.Unpack(w); if (f.Tabs.Count == 0) { Windows.Remove(f); f.Dispose(); continue; } f.ShowSoon(); n++; } } finally { _restoring = false; } if (Updated) Active?.Toast(I18n.F("ConNet {0} 으로 바뀌었습니다. 열려 있던 탭은 그대로입니다", Kit.Version)); else if (Crashed) Active?.Toast(I18n.T("지난번에 갑자기 꺼져서 열려 있던 탭을 되살렸습니다")); return n; }
        // 이름 붙여 저장한 세션
        static string SesDir => Paths.Dir(Path.Combine(Paths.Data, "sessions"));
        public static List<Dictionary<string, object>> Saved() { var l = new List<Dictionary<string, object>>(); foreach (var f in Directory.GetFiles(SesDir, "*.json")) { var d = Paths.ReadJson(f); l.Add(MiniJson.O("id", Path.GetFileNameWithoutExtension(f), "name", d.S("name"), "t", d.N("t"), "windows", (double)d.L("windows").Count, "tabs", (double)d.Objs("windows").Sum(w => w.L("tabs").Count))); } string last = Path.Combine(Paths.Data, "session.last.json"); if (File.Exists(last)) { var d = Paths.ReadJson(last); l.Add(MiniJson.O("id", "last", "name", I18n.T("지난번에 열어 둔 탭"), "t", d.N("t"), "windows", (double)d.L("windows").Count, "tabs", (double)d.Objs("windows").Sum(w => w.L("tabs").Count))); } return l.OrderByDescending(x => x.N("t")).ToList(); }
        static string SesPath(string id) => id == "last" ? Path.Combine(Paths.Data, "session.last.json") : id.Length > 0 && id.All(char.IsLetterOrDigit) ? Path.Combine(SesDir, id + ".json") : null;
        public static void SaveNamed(string name) { var d = Pack(); d["name"] = name; Paths.Write(SesPath(DateTime.Now.ToString("yyyyMMddHHmmss")), MiniJson.Write(d)); }
        public static bool OpenNamed(string id) { var p = SesPath(id); if (p == null || !File.Exists(p)) return false; Unpack(Paths.ReadJson(p)); return true; }
        public static void DeleteNamed(string id) { var p = SesPath(id); if (p != null) try { File.Delete(p); File.Delete(p + ".bak"); } catch { } }

        // ── 한 번만 켜기: 이 사용자만 쓸 수 있는 파이프 ──
        static string PipeName => "ConNet." + Hash.Str(WindowsIdentity.GetCurrent().User.Value + "|" + Paths.Data.ToLowerInvariant()).ToString("x"); static Mutex _mx;
        public static bool First() { _mx = new Mutex(true, @"Local\" + PipeName, out bool first); return first; }
        /// <summary>켜져 있는 창에 부탁. 답(JSON)을 돌려줌. 켜져 있지 않으면 null</summary>
        public static Dictionary<string, object> Ask(Dictionary<string, object> q, int ms = 4000)
        {
            try { using (var p = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut)) { p.Connect(Math.Min(ms, 1500)); var w = new StreamWriter(p, new UTF8Encoding(false)) { AutoFlush = true }; w.WriteLine(MiniJson.Write(q)); var r = new StreamReader(p, Encoding.UTF8); var t = r.ReadLineAsync(); return t.Wait(ms) && t.Result != null ? MiniJson.Obj(MiniJson.Parse(t.Result)) : null; } } catch { return null; }
        }
        static void Listen()
        {
            if (Remote.Test != null) File.WriteAllText(Path.Combine(Paths.Data, "pipe.txt"), PipeName);
            new Thread(() =>
            {
                while (!Quitting) try
                    {
                        var sec = new PipeSecurity(); sec.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow)); sec.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.NetworkSid, null), PipeAccessRights.FullControl, AccessControlType.Deny));
                        using (var p = new NamedPipeServerStream(PipeName, PipeDirection.InOut, 4, PipeTransmissionMode.Byte, PipeOptions.None, 65536, 65536, sec))
                        {
                            p.WaitForConnection(); var r = new StreamReader(p, Encoding.UTF8); string line = r.ReadLine(); if (line == null || line.Length > 1000000) continue; Dictionary<string, object> a = null; var done = new ManualResetEvent(false);
                            Post(async () => { try { a = await Remote.Do(MiniJson.Obj(MiniJson.Parse(line))); } catch (Exception ex) { a = MiniJson.O("ok", false, "error", ex.Message); } done.Set(); }); if (!done.WaitOne(15000) && Quiet) Kit.Log("창이 멈춤:\n" + Tests.Stack(UiThread)); var w = new StreamWriter(p, new UTF8Encoding(false)) { AutoFlush = true }; w.WriteLine(MiniJson.Write(a ?? MiniJson.O("ok", false, "error", "timeout"))); p.WaitForPipeDrain();
                        }
                    }
                    catch (IOException) { } catch (Exception ex) { if (Quitting) return; Kit.Log("파이프: " + ex.Message); Thread.Sleep(500); }
            }) { IsBackground = true, Name = "pipe" }.Start();
        }
    }

    /// <summary>인터넷 사용 기록 지우기 (모든 프로필 · 컨테이너의 엔진 자료)</summary>
    public static class Cleaner
    {
        /// <param name="hours">0 = 전체</param>
        public static async Task Run(List<string> what, double hours)
        {
            double from = hours > 0 ? J.Now - hours * 3600000 : 0; if (what.Contains("history")) foreach (var p in Profile.All) p.History.Clear(from, 1e15); if (what.Contains("downloads")) Downloads.ClearDone(); if (what.Contains("passwords")) foreach (var p in Profile.All) p.Logins.Clear(from); if (what.Contains("cookies")) { foreach (var p in Profile.All) p.Risks.Clear(from); foreach (var t in App.Tabs.ToList()) t.Forgetful(); } var k = (Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds)0;
            if (what.Contains("cookies")) k |= Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.Cookies | Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.AllDomStorage | Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.AllSite; if (what.Contains("cache")) k |= Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.DiskCache; if (what.Contains("passwords")) k |= Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.PasswordAutosave; if (what.Contains("autofill")) k |= Microsoft.Web.WebView2.Core.CoreWebView2BrowsingDataKinds.GeneralAutofill;
            if (k == 0) return; await Web.Get(); using (var host = new Control()) { var h = host.Handle; foreach (var p in Profile.All) foreach (var b in new[] { "" }.Concat(p.Boxes.Select(x => x.Id))) try { var c = await Web.Env.CreateCoreWebView2ControllerAsync(h, Web.Options(p.Id, b, false, false)); try { if (hours > 0) await c.CoreWebView2.Profile.ClearBrowsingDataAsync(k, DateTime.Now.AddHours(-hours), DateTime.Now.AddMinutes(1)); else await c.CoreWebView2.Profile.ClearBrowsingDataAsync(k); } finally { c.Close(); } } catch (Exception ex) { Kit.Log("지우기 " + p.Id + "/" + b + ": " + ex.Message); } }
        }
    }
}
