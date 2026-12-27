// Windows · 다른 Now 앱과 잇기: 앱 찾기, 보내기, 기본 브라우저 등록, 바깥 주소 프로그램 이름
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using NowKit;

namespace ConNet
{
    public static class Shell
    {
        const string Uninst = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\"; static readonly Dictionary<string, string> _apps = new Dictionary<string, string>();
        /// <summary>설치된(또는 나란히 둔 포터블) Now 앱의 exe. 없으면 null</summary>
        // 이름이 바뀐 앱: 새 이름을 먼저, 아직 옛 이름으로 설치된 것도 찾음
        static readonly Dictionary<string, string> NewName = new Dictionary<string, string> { ["ShareNow"] = "PassOver", ["ZipNow"] = "PackRat" };
        public static string FindApp(string name) => (NewName.TryGetValue(name, out var n) ? Find(n) : null) ?? Find(name);
        static string Find(string name)
        {
            if (_apps.TryGetValue(name, out var c) && c != null && File.Exists(c)) return c; string exe = name + ".exe", hit = null;
            foreach (var hive in new[] { Registry.CurrentUser, Registry.LocalMachine }) try { using (var k = hive.OpenSubKey(Uninst + name)) { string d = k?.GetValue("InstallLocation") as string; if (!string.IsNullOrEmpty(d) && File.Exists(Path.Combine(d, exe))) { hit = Path.Combine(d, exe); break; } } } catch { }
            if (hit == null) try { string up = Path.GetDirectoryName(Kit.ExeDir); foreach (var d in up == null ? new string[0] : Directory.GetDirectories(up, name + "*")) if (File.Exists(Path.Combine(d, exe))) { hit = Path.Combine(d, exe); break; } } catch { }
            return _apps[name] = hit;
        }
        public static bool Run(string exe, params string[] args) { try { Process.Start(new ProcessStartInfo(exe, Kit.JoinArgs(args)) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) }); return true; } catch (Exception ex) { Kit.Log("실행 실패 " + Path.GetFileName(exe) + ": " + ex.Message); return false; } }
        public static bool Share(string fileOrUrl) { var e = FindApp("ShareNow"); return e != null && Run(e, fileOrUrl); }
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)] static extern int AssocQueryString(int f, int s, string a, string x, StringBuilder o, ref int n);
        /// <summary>zoommtg 같은 주소를 여는 프로그램 이름</summary>
        /// <summary>다른 브라우저로 열기: 기본 브라우저가 우리가 아니면 그것, 아니면 설치된 것 가운데 하나 (Edge 는 Windows 에 늘 있음)</summary>
        public static bool OpenElsewhere(string url)
        {
            if (!Filter.Urls.IsWeb(url)) return false; LastElse = url; if (App.Quiet) return true; string me = System.Windows.Forms.Application.ExecutablePath; var l = new List<string>(); foreach (var root in new[] { Registry.CurrentUser, Registry.LocalMachine }) try { using (var k = root.OpenSubKey(@"SOFTWARE\Clients\StartMenuInternet")) foreach (var n in k?.GetSubKeyNames() ?? new string[0]) using (var c = k.OpenSubKey(n + @"\shell\open\command")) { string p = (c?.GetValue(null) as string ?? "").Trim().Trim('"'); if (p.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && File.Exists(p) && !string.Equals(p, me, StringComparison.OrdinalIgnoreCase) && p.IndexOf("ConNet", StringComparison.OrdinalIgnoreCase) < 0) l.Add(p); } } catch { }
            string best = l.OrderByDescending(p => p.EndsWith("chrome.exe", StringComparison.OrdinalIgnoreCase) ? 2 : p.EndsWith("firefox.exe", StringComparison.OrdinalIgnoreCase) ? 1 : 0).FirstOrDefault() ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Microsoft\Edge\Application\msedge.exe"); try { Process.Start(new ProcessStartInfo(best, "\"" + url.Replace("\"", "%22") + "\"") { UseShellExecute = false }); return true; } catch (Exception ex) { Kit.Log("다른 브라우저로 열기: " + ex.Message); return false; }
        }
        public static string LastElse;
        public static string AppFor(string scheme) { foreach (int k in new[] { 4, 2 }) { int n = 520; var sb = new StringBuilder(n); if (AssocQueryString(0x1000, k, scheme, "open", sb, ref n) == 0 && sb.Length > 0) return k == 2 ? Path.GetFileName(sb.ToString()) : sb.ToString(); } return null; }

        // ── 기본 브라우저 (사용자가 눌렀을 때만 등록) ──
        const string Cli = @"Software\Clients\StartMenuInternet\ConNet", Cls = @"Software\Classes\ConNetURL";
        public static bool Registered { get { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications")) return k?.GetValue("ConNet") != null; } catch { return false; } } }
        public static bool IsDefault { get { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice")) return (k?.GetValue("ProgId") as string) == "ConNetURL"; } catch { return false; } } }
        public static void Register()
        {
            string exe = Kit.ExePath, cmd = "\"" + exe + "\" -- \"%1\"";
            using (var k = Registry.CurrentUser.CreateSubKey(Cls)) { k.SetValue("", "ConNet Document"); k.SetValue("URL Protocol", ""); k.SetValue("FriendlyTypeName", "ConNet Document"); using (var i = k.CreateSubKey("DefaultIcon")) i.SetValue("", exe + ",0"); using (var a = k.CreateSubKey("Application")) { a.SetValue("ApplicationName", "ConNet"); a.SetValue("ApplicationIcon", exe + ",0"); a.SetValue("ApplicationCompany", "NAMU.LABS"); } using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", cmd); }
            using (var k = Registry.CurrentUser.CreateSubKey(Cli)) { k.SetValue("", "ConNet"); using (var i = k.CreateSubKey("DefaultIcon")) i.SetValue("", exe + ",0"); using (var c = k.CreateSubKey(@"shell\open\command")) c.SetValue("", "\"" + exe + "\""); using (var c = k.CreateSubKey("Capabilities")) { c.SetValue("ApplicationName", "ConNet"); c.SetValue("ApplicationIcon", exe + ",0"); c.SetValue("ApplicationDescription", I18n.T("NAMU.LABS 웹 브라우저")); using (var u = c.CreateSubKey("URLAssociations")) { u.SetValue("http", "ConNetURL"); u.SetValue("https", "ConNetURL"); } using (var f = c.CreateSubKey("FileAssociations")) foreach (var e in new[] { ".htm", ".html", ".xhtml", ".svg", ".webp", ".pdf" }) f.SetValue(e, "ConNetURL"); using (var s = c.CreateSubKey("StartMenu")) s.SetValue("StartMenuInternet", "ConNet"); } }
            using (var k = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications")) k.SetValue("ConNet", Cli + @"\Capabilities"); SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }
        public static void Unregister() { try { using (var k = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications", true)) k?.DeleteValue("ConNet", false); Registry.CurrentUser.DeleteSubKeyTree(Cli, false); Registry.CurrentUser.DeleteSubKeyTree(Cls, false); SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); } catch (Exception ex) { Kit.Log("등록 지우기: " + ex.Message); } }
        public static void OpenDefaultApps() => Kit.Open("ms-settings:defaultapps?registeredAppUser=ConNet");
        [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, int f, IntPtr a, IntPtr b);
    }
}
