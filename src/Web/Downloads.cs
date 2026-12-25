// 내려받기: 목록 · 일시 정지/이어받기/다시 · 실행 파일 경고 · 다른 Now 앱으로 열기
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed class Dl
    {
        public string Id = Guid.NewGuid().ToString("N").Substring(0, 10), Url = "", From = "", Path = "", State = "run", Error = ""; public long Got, Total = -1; public double Time = J.Now, Speed; public bool Private; public CoreWebView2DownloadOperation Op; internal long _g0; internal int _t0; public Profile Profile; public string Box = ""; internal CoreWebView2Controller Host;
        public string Name => System.IO.Path.GetFileName(Path); public bool Running => State == "run"; public bool Paused => State == "pause"; public double Part => Total > 0 ? Math.Min(1, (double)Got / Total) : 0;
        public bool Exists => File.Exists(Path);
        public string Line()
        {
            string sz = Total > 0 && State != "done" ? Kit.Size(Got) + " / " + Kit.Size(Total) : Kit.Size(Math.Max(Got, State == "done" ? Total : 0));
            if (State == "run" && Total > 0 && Got >= Total) return sz + " · " + I18n.T("Windows 보안이 검사하는 중");
            if (State == "run") { string left = ""; if (Speed > 1 && Total > 0) { double s = (Total - Got) / Speed; left = " · " + (s < 60 ? I18n.F("{0}초 남음", (int)Math.Ceiling(s)) : s < 3600 ? I18n.F("{0}분 남음", (int)Math.Ceiling(s / 60)) : I18n.F("{0}시간 남음", (s / 3600).ToString("0.0"))); } return sz + (Speed > 1 ? " · " + Kit.Size(Speed) + "/s" : "") + left; }
            if (State == "pause") return I18n.T("멈춤") + " · " + sz; if (State == "cancel") return I18n.T("취소함"); if (State == "fail") return I18n.T("실패") + " · " + Error; return Exists ? sz + " · " + Urls.Host(Url) : I18n.T("파일이 옮겨졌거나 지워졌습니다");
        }
        public Dictionary<string, object> Json() => MiniJson.O("id", Id, "u", Private ? "" : Url, "from", Private ? "" : From, "path", Path, "name", Name, "st", State, "err", Error, "got", (double)Got, "total", (double)Total, "t", Time, "line", Line(), "part", Part, "exe", Downloads.Risky(Path), "zip", Downloads.IsZip(Path), "hwp", Downloads.IsHwp(Path), "exists", Exists, "canResume", Op != null);
    }

    public static class Downloads
    {
        public static readonly List<Dl> All = new List<Dl>(); public static event Action<Dl> Changed; static bool _dirty; static string F => Path.Combine(Paths.Data, "downloads.json"); static Timer _tick;
        public static void Load() { foreach (var o in Paths.ReadJson(F).Objs("d").Take(500)) All.Add(new Dl { Id = o.S("id"), Url = o.S("u"), From = o.S("from"), Path = o.S("path"), State = o.S("st") == "run" || o.S("st") == "pause" ? "fail" : o.S("st"), Error = o.S("st") == "run" || o.S("st") == "pause" ? I18n.T("브라우저가 꺼져 끊김") : o.S("err"), Got = (long)o.N("got"), Total = (long)o.N("total"), Time = o.N("t") }); }
        /// <summary>업데이트하려고 끌 때: 받던 것을 적어 두었다가 다시 켜지면 처음부터 다시 받음</summary>
        public static void KeepIds() => Kit.Set("dl.again", string.Join(" ", All.Where(d => d.Running && !d.Private && Urls.IsWeb(d.Url)).Take(20).Select(d => d.Id)));
        public static void Again() { string s = Kit.Get("dl.again", ""); if (s.Length == 0) return; Kit.Set("dl.again", null); foreach (var id in s.Split(' ')) { var d = Get(id); if (d != null && d.State != "done") { d.State = "fail"; Retry(d); } } }
        public static void Save() { if (_dirty && Paths.Write(F, MiniJson.Write(MiniJson.O("d", J.List(All.Where(d => !d.Private).Take(500).Select(d => (object)d.Json())))))) _dirty = false; }
        public static int Active => All.Count(d => d.Running); public static double Progress { get { var r = All.Where(d => d.Running && d.Total > 0).ToList(); return r.Count == 0 ? 0 : (double)r.Sum(d => d.Got) / r.Sum(d => d.Total); } }
        static readonly HashSet<string> Exe = new HashSet<string>(".exe .msi .msix .appx .bat .cmd .com .scr .pif .ps1 .psm1 .vbs .vbe .js .jse .wsf .wsh .hta .cpl .reg .lnk .url .jar .msc .inf .gadget .application .appref-ms .iso .img .vhd .vhdx .dll .sys .chm .xll .settingcontent-ms .library-ms .search-ms .one .apk".Split(' '));
        public static bool Risky(string p) => Exe.Contains(Path.GetExtension(p ?? "").ToLowerInvariant());
        public static bool IsZip(string p) => ".zip .7z .rar .tar .gz .tgz .xz .zst .bz2 .alz .egg .cab .iso".Split(' ').Contains(Path.GetExtension(p ?? "").ToLowerInvariant());
        public static bool IsHwp(string p) => ".hwp .hwpx".Split(' ').Contains(Path.GetExtension(p ?? "").ToLowerInvariant());
        static readonly Dictionary<string, string> _to = new Dictionary<string, string>();   // 다른 이름으로 저장 · 다시 받기: 주소 → 정한 파일
        public static void Expect(string url, string path) => _to[url] = path;
        static void Mark(Dl d) { _dirty = true; Changed?.Invoke(d); }

        public static void Take(Tab t, CoreWebView2DownloadStartingEventArgs e)
        {
            e.Handled = true; var op = e.DownloadOperation; string name = Paths.SafeName(Path.GetFileName(e.ResultFilePath), "download"); string url = op.Uri; string path = Free(Path.Combine(Paths.Downloads, name));
            // 연결이 끊기면 엔진이 스스로 이어 받으며 새 작업으로 다시 알림: 같은 줄에 이어 붙임
            // (이어 받기를 못 하는 서버면 0 부터 다시 받으므로 받은 크기로 가리지 않음)
            { var old = All.FirstOrDefault(x => x.Url == url && x.Op != null && x.Op != op && (x.Running || x.Paused) && Broken(x.Op)); if (old != null) { e.ResultFilePath = old.Path; old.Host = t.C; old.State = "run"; Wire(old, op); return; } }
            if (_to.TryGetValue(url, out var want)) { _to.Remove(url); path = want; Start(t, e, op, path); return; }
            if (!Opts.On("dl.ask")) { Start(t, e, op, path); return; }
            var d = e.GetDeferral(); t.Win.BeginInvoke((Action)(() => { try { using (var f = new SaveFileDialog { InitialDirectory = Paths.Downloads, FileName = name, Filter = I18n.T("모든 파일") + "|*.*", OverwritePrompt = true }) if (f.ShowDialog(t.Win) == DialogResult.OK) Start(t, e, op, f.FileName); else e.Cancel = true; } catch (Exception ex) { Kit.Log("저장 창: " + ex.Message); e.Cancel = true; } finally { d.Complete(); } }));
        }
        static bool Broken(CoreWebView2DownloadOperation op) { try { return op.InterruptReason != CoreWebView2DownloadInterruptReason.None && op.InterruptReason != CoreWebView2DownloadInterruptReason.UserPaused; } catch { return true; } }
        /// <summary>엔진 본체가 죽음: 받던 것은 모두 끊긴 것으로 (다시 받기는 남음)</summary>
        public static void EngineGone() { _park.Clear(); foreach (var d in All.Where(x => x.Op != null || x.Running || x.Paused).ToList()) { d.Op = null; d.Host = null; d.Speed = 0; if (d.Running || d.Paused) { d.State = "fail"; d.Error = I18n.T("웹 엔진이 멈춰 끊겼습니다"); } Mark(d); } Save(); }
        /// <summary>지금 받고 있는 파일과도 겹치지 않는 이름</summary>
        static string Free(string p) { string d = Path.GetDirectoryName(p), n = Path.GetFileNameWithoutExtension(p), x = Path.GetExtension(p); for (int i = 0; ; i++) { string q = i == 0 ? p : Path.Combine(d, n + " (" + i + ")" + x); if (Paths.Unique(q) == q && !All.Any(o => (o.Running || o.Paused) && string.Equals(o.Path, q, StringComparison.OrdinalIgnoreCase))) return q; } }
        static void Start(Tab t, CoreWebView2DownloadStartingEventArgs e, CoreWebView2DownloadOperation op, string path)
        {
            e.ResultFilePath = path; var d = new Dl { Url = op.Uri, From = t.Url, Path = path, Host = t.C, Private = t.Private, Profile = t.Profile, Box = t.Box, Total = (long)(op.TotalBytesToReceive ?? 0) > 0 ? (long)op.TotalBytesToReceive : -1, _t0 = Environment.TickCount }; All.Insert(0, d);
            Wire(d, op); t.Win?.DownloadBegan(d);
        }
        static void Wire(Dl d, CoreWebView2DownloadOperation op)
        {
            d.Op = op; op.BytesReceivedChanged += (s, a) => { if (d.Op != op) return; d.Got = op.BytesReceived; if (d.Total <= 0 && op.TotalBytesToReceive > 0) d.Total = (long)op.TotalBytesToReceive; };
            op.StateChanged += (s, a) => { if (d.Op == op) Sync(d); }; Tick(); Mark(d);
        }
        static void Sync(Dl d)
        {
            var op = d.Op; if (op == null) return; d.Got = op.BytesReceived;
            switch (op.State)
            {
                case CoreWebView2DownloadState.Completed: d.State = "done"; d.Total = d.Got; d.Speed = 0; d.Op = null; Done?.Invoke(d); break;
                case CoreWebView2DownloadState.InProgress: d.State = "run"; break;
                default: if (op.InterruptReason == CoreWebView2DownloadInterruptReason.UserPaused) d.State = "pause"; else if (op.InterruptReason == CoreWebView2DownloadInterruptReason.UserCanceled) { d.State = "cancel"; d.Op = null; } else { d.State = "fail"; d.Error = Why(op.InterruptReason); if (!op.CanResume) d.Op = null; } d.Speed = 0; break;
            }
            Mark(d); Save(); Unpark();
        }
        // 탭을 닫으면 엔진이 그 탭의 받기도 끊으므로, 다 받을 때까지 빈 페이지로 바꿔 보이지 않게 세워 둠
        static readonly List<CoreWebView2Controller> _park = new List<CoreWebView2Controller>(); static Control _yard;
        public static bool Busy(CoreWebView2Controller c) => c != null && All.Any(d => d.Host == c && d.Op != null && (d.Running || d.Paused));
        public static void Close(CoreWebView2Controller c) { if (!Busy(c)) { c.Close(); return; } Yard(); c.IsVisible = false; c.ParentWindow = _yard.Handle; _park.Add(c); try { c.CoreWebView2.IsMuted = true; c.CoreWebView2.Navigate("about:blank"); } catch { } }
        static void Unpark() { foreach (var c in _park.Where(x => !Busy(x)).ToList()) { _park.Remove(c); App.Post(() => { foreach (var d in All.Where(z => z.Host == c)) { d.Host = null; d.Op = null; } try { c.Close(); } catch { } }); } }
        public static event Action<Dl> Done;
        static string Why(CoreWebView2DownloadInterruptReason r) { string s = r.ToString(); return I18n.T(r == CoreWebView2DownloadInterruptReason.FileNoSpace ? "디스크에 자리가 없습니다" : r == CoreWebView2DownloadInterruptReason.FileAccessDenied ? "저장 폴더에 쓸 수 없습니다" : r == CoreWebView2DownloadInterruptReason.FileMalicious || r == CoreWebView2DownloadInterruptReason.FileSecurityCheckFailed ? "위험한 파일로 보여 막혔습니다" : r == CoreWebView2DownloadInterruptReason.FileNameTooLong ? "파일 이름이 너무 깁니다" : s.StartsWith("Network") ? "인터넷 연결이 끊겼습니다" : r == CoreWebView2DownloadInterruptReason.ServerForbidden || r == CoreWebView2DownloadInterruptReason.ServerUnauthorized ? "서버가 허락하지 않았습니다" : s.StartsWith("Server") ? "서버가 파일을 주지 않습니다" : "받지 못했습니다"); }
        static void Tick()
        {
            if (_tick == null) { _tick = new Timer { Interval = 1000 }; _tick.Tick += (s, e) => { int now = Environment.TickCount; bool any = false; foreach (var d in All.Where(x => x.Running)) { any = true; double sp = (d.Got - d._g0) * 1000.0 / Math.Max(1, now - d._t0); d.Speed = d.Speed <= 0 ? sp : d.Speed * 0.6 + sp * 0.4; d._g0 = d.Got; d._t0 = now; Changed?.Invoke(d); } if (!any) _tick.Stop(); }; } _tick.Start();
        }
        /// <summary>받는 중이면 끄기 전에 물음</summary>
        public static bool OkToQuit(IWin32Window w) => Active == 0 || App.Quiet || Dialogs.Confirm(w, I18n.F("파일 {0}개를 받고 있습니다. 지금 끄면 끊깁니다.", Active), "끄기", "계속 받기", true, "받는 중");
        public static Dl Get(string id) => All.FirstOrDefault(d => d.Id == id);
        public static void Pause(Dl d) { try { d.Op?.Pause(); d.State = "pause"; } catch { } Mark(d); }
        public static void Resume(Dl d) { if (d.Op != null) { try { d.Op.Resume(); d.State = "run"; d._t0 = Environment.TickCount; d._g0 = d.Got; Tick(); } catch { d.Op = null; } Mark(d); } if (d.Op == null && d.State != "run") Retry(d); }
        public static void Cancel(Dl d) { try { d.Op?.Cancel(); } catch { } d.Op = null; d.State = "cancel"; d.Speed = 0; Mark(d); Save(); Unpark(); }
        /// <summary>다시 받기: 보고 있는 탭은 건드리지 않고, 같은 프로필 · 컨테이너(쿠키)의 보이지 않는 엔진으로. 줄은 그대로 두고 이어서 보여 줌</summary>
        public static async void Retry(Dl d)
        {
            if (d.Running) return; if (!Urls.IsWeb(d.Url)) { d.State = "fail"; d.Error = I18n.T("받은 페이지에서 다시 눌러 주세요"); Mark(d); return; } if (!_again.Add(d)) return; string was = d.State, why = d.Error; CoreWebView2Controller c = null; bool got = false; var end = new System.Threading.Tasks.TaskCompletionSource<string>();
            d.State = "run"; d.Error = ""; d.Got = 0; d.Speed = 0; d._g0 = 0; d._t0 = Environment.TickCount; Mark(d); try
            {
                await Web.Get(); Yard(); c = await Web.Env.CreateCoreWebView2ControllerAsync(_yard.Handle, Web.Options((d.Profile ?? App.Active?.Profile ?? Profile.All[0]).Id, d.Box, d.Private, false)); c.IsVisible = false; var w = c.CoreWebView2; w.IsMuted = true; w.Settings.IsScriptEnabled = false; w.Settings.AreDefaultScriptDialogsEnabled = false; if (Opts.Str("ua").Length > 0) w.Settings.UserAgent = Opts.Str("ua");
                w.NewWindowRequested += (o, e) => e.Handled = true; w.PermissionRequested += (o, e) => { e.State = CoreWebView2PermissionState.Deny; e.Handled = true; }; w.ServerCertificateErrorDetected += (o, e) => Tab.CertFor((d.Profile ?? Profile.All[0]).Risks, e); var host = c;
                w.DownloadStarting += (o, e) => { e.Handled = true; if (got || d.State != "run") { e.Cancel = true; end.TrySetResult(""); return; } got = true; if (File.Exists(d.Path)) d.Path = Free(d.Path); e.ResultFilePath = d.Path; d.Host = host; d.Total = (long)(e.DownloadOperation.TotalBytesToReceive ?? 0) > 0 ? (long)e.DownloadOperation.TotalBytesToReceive : -1; d.Time = J.Now; Wire(d, e.DownloadOperation); end.TrySetResult(""); };
                w.NavigationCompleted += async (o, e) => { if (!e.IsSuccess && e.HttpStatusCode == 0) await System.Threading.Tasks.Task.Delay(700); if (got) return; end.TrySetResult(e.HttpStatusCode == 404 || e.HttpStatusCode == 410 ? "파일이 서버에 더는 없습니다" : e.HttpStatusCode == 401 || e.HttpStatusCode == 403 ? "서버가 허락하지 않았습니다" : e.IsSuccess ? "파일 대신 웹 페이지가 왔습니다. 받은 페이지에서 다시 눌러 주세요" : "인터넷 연결이 끊겼습니다"); };
                w.Navigate(d.Url); if (await System.Threading.Tasks.Task.WhenAny(end.Task, System.Threading.Tasks.Task.Delay(45000)) != end.Task) end.TrySetResult("서버가 대답하지 않습니다"); string r = await end.Task; if (r.Length > 0) throw new IOException(r); _park.Add(c); Unpark();
            }
            catch (Exception ex) { if (!got) { d.State = "fail"; d.Error = I18n.T(ex is IOException ? ex.Message : "받지 못했습니다"); if (!(ex is IOException)) Kit.Log("다시 받기: " + ex.Message); Mark(d); Save(); } try { c?.Close(); } catch { } }
            finally { _again.Remove(d); }
        }
        static readonly HashSet<Dl> _again = new HashSet<Dl>(); static void Yard() { if (_yard == null) { _yard = new Control(); var _h = _yard.Handle; } }
        public static void Forget(Dl d) { if (d.Running) return; All.Remove(d); Mark(d); Save(); }
        public static void ClearDone() { All.RemoveAll(d => !d.Running && !d.Paused); _dirty = true; Changed?.Invoke(null); Save(); }
        /// <summary>열기. 실행 파일은 한 번 더 물음</summary>
        public static void Open(Dl d, IWin32Window owner) { if (!d.Exists) { Mark(d); return; } if (Risky(d.Path) && Opts.On("dl.warnexe") && !Dialogs.Confirm(owner, I18n.F("{0} 은(는) 이 PC 를 바꿀 수 있는 파일입니다.\n받은 곳: {1}\n\n믿을 수 있는 곳에서 받았을 때만 여세요.", d.Name, Urls.Host(d.Url)), "열기", "취소", true, "실행 파일 열기")) return; Kit.Open(d.Path); }
        public static void Trash(Dl d) { if (d.Running) return; try { if (d.Exists) Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(d.Path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); } catch (Exception ex) { Kit.Log("휴지통: " + ex.Message); } All.Remove(d); Mark(d); Save(); }
    }
}
