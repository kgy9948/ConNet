using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using static ConNet.Unit.T0;

namespace ConNet.Unit
{
    static class Store
    {
        static string Dir() { string d = Path.Combine(Path.GetTempPath(), "cn-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
        public static void Passwords()
        {
            string d = Dir(), f = Path.Combine(d, "logins.dat"); try
            {
                var s = new Logins(f); T0.Is(s.All.Count == 0 && !s.Locked, "처음은 빔"); string pw = "가나다-Pa$$\"'\\ 한글"; T0.Is(s.Put("https://www.example.com", "홍길동", pw) != null, "저장"); s.Put("https://login.example.com", "kim", "p2"); s.Put("http://example.com", "old", "p3"); T0.Is(s.Put("javascript:x", "a", "b") == null && s.Put("https://a.com", "u", "") == null, "이상한 값은 거절");
                string raw = File.ReadAllText(f); T0.Is(!raw.Contains("example") && !raw.Contains("Pa$$"), "파일에 그대로 남지 않음"); byte[] all = Convert.FromBase64String(raw); T0.Is(Encoding.UTF8.GetString(all).IndexOf("example", StringComparison.Ordinal) < 0, "풀어도 읽을 수 없음");
                s = new Logins(f); T0.Eq(Logins.Open(s.For("https://www.example.com")[0]), pw, "다시 읽어 풂"); T0.Eq(string.Join(",", s.For("https://www.example.com").Select(x => x.User)), "홍길동,kim", "같은 출처가 먼저, 같은 사이트의 https 까지"); T0.Eq(string.Join(",", s.For("http://example.com").Select(x => x.User)), "old", "http 는 똑같은 출처만"); T0.Is(s.For("https://example.com.evil.net").Count == 0 && s.For("https://notexample.com").Count == 0 && s.For("https://other.github.io").Count == 0, "닮은 주소에는 없음");
                T0.Eq(s.Compare("https://www.example.com", "홍길동", pw), 2, "같음"); T0.Eq(s.Compare("https://www.example.com", "홍길동", "x"), 1, "바뀜"); T0.Eq(s.Compare("https://www.example.com", "new", "x"), 0, "새 것"); s.Put("https://www.example.com", "홍길동", "n2"); T0.Is(s.All.Count == 3 && Logins.Open(s.For("https://www.example.com")[0]) == "n2", "같은 아이디면 바꿈");
                s.SetNever("https://bank.example", true); T0.Is(new Logins(f).IsNever("https://bank.example"), "묻지 않는 사이트"); File.WriteAllText(f, "깨짐"); s = new Logins(f); T0.Is(s.All.Count == 3 && !s.Locked, "깨지면 앞의 파일로"); File.WriteAllText(f, "AAAA"); File.Delete(f + ".bak"); s = new Logins(f); T0.Is(s.All.Count == 0 && s.Locked, "풀 수 없는 파일"); s.Put("https://a.com", "u", "p"); T0.Is(!s.Locked && Directory.GetFiles(d, "logins.dat.locked-*").Length == 1 && new Logins(f).All.Count == 1, "새로 저장해도 옛 파일을 남김");
                T0.Eq(s.Import("name,url,username,password,note\r\nSite,https://b.com/login?x=1,\"kim, lee\",\"a\"\"b,c\",\r\nBad,,x,y,\r\n"), 1, "CSV"); var x1 = s.For("https://b.com")[0]; T0.Is(x1.User == "kim, lee" && Logins.Open(x1) == "a\"b,c", "따옴표와 쉼표"); T0.Eq(s.Import("a,b\n1,2"), -1, "다른 CSV"); T0.Eq(Logins.Tidy("example.com/a?b"), "https://example.com", "주소 다듬기"); T0.Is(Logins.Tidy("file:///c:/x") == null && Logins.Tidy("a b") == null, "이상한 주소");
                string csv = s.Export(); var s2 = new Logins(Path.Combine(d, "b.dat")); T0.Eq(s2.Import(csv), s.All.Count, "내보내기 → 가져오기"); T0.Is(Logins.Open(s2.For("https://b.com")[0]) == "a\"b,c", "내보낸 값이 같음");
                s.Clear(0); T0.Is(new Logins(f).All.Count == 0 && !File.Exists(f + ".bak"), "모두 지우기"); var g = Enumerable.Range(0, 200).Select(i => Logins.Strong()).ToList(); T0.Is(g.Distinct().Count() == 200 && g.All(z => z.Length == 18 && z.Any(char.IsDigit) && z.Any(char.IsUpper) && z.Any(char.IsLower) && z.Any(c => !char.IsLetterOrDigit(c))), "강한 비밀번호");
            }
            finally { try { Directory.Delete(d, true); } catch { } }
        }

        /// <summary>Windows 비밀번호 확인 과정: 지금 로그인한 채로는 맞고(비밀번호 없이), 없는 사람은 틀림. 창은 띄우지 않음</summary>
        public static void Windows() { T0.Is(Verify.Password.Good(null, null, null, 0), "스스로에게 로그인해 같은 사람인지"); T0.Is(!Verify.Password.Good("no-such-user-cn", ".", "x".ToCharArray(), 1), "없는 사람"); bool hi = System.Threading.Tasks.Task.Run(() => Verify.Hello.Ready()).Result; Console.WriteLine("  Windows Hello: " + hi); Verify.Hello.Probe(); System.Threading.Tasks.Task.Run(() => Verify.Hello.Probe()).Wait(); T0.Is(Verify.Hello.CanAsk && !Verify.Hello.Broken, "Windows Hello 를 쓸 수 있는지 물어보기 (창 없음)"); T0.Is(Verify.Rank("always") > Verify.Rank("5min") && Verify.Rank("5min") > Verify.Rank("off"), "느슨해지는 차례"); }
        // ── 기본 브라우저 등록 · 제거: 진짜 레지스트리 대신 임시 파일(hive)에 연결해서 확인 ──
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)] static extern int RegLoadAppKeyW(string f, out SafeRegistryHandle k, int sam, int opt, int r); [DllImport("advapi32.dll")] static extern int RegOverridePredefKey(IntPtr k, SafeRegistryHandle to); [DllImport("advapi32.dll", EntryPoint = "RegOverridePredefKey")] static extern int RegRestore(IntPtr k, IntPtr zero);
        public static void Register()
        {
            string d = Dir(); var cu = new IntPtr(unchecked((int)0x80000001)); if (RegLoadAppKeyW(Path.Combine(d, "test.hiv"), out var h, 0xF003F, 0, 0) != 0) { T0.Is(false, "임시 레지스트리"); return; }
            try
            {
                if (RegOverridePredefKey(cu, h) != 0) { T0.Is(false, "연결"); return; } try
                {
                    using (var probe = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft")) if (probe != null) { T0.Is(false, "진짜 레지스트리에 연결되어 있어 그만둠"); return; }
                    using (var k = Registry.CurrentUser.CreateSubKey(@"Software\RegisteredApplications")) k.SetValue("Other", "keep"); T0.Is(!Shell.Registered, "처음은 없음"); Shell.Register(); T0.Is(Shell.Registered && !Shell.IsDefault, "등록");
                    using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\ConNetURL\shell\open\command")) T0.Eq(k.GetValue("") as string, "\"" + NowKit.Kit.ExePath + "\" -- \"%1\"", "주소를 여는 명령"); using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Clients\StartMenuInternet\ConNet\Capabilities\URLAssociations")) T0.Is((k.GetValue("https") as string) == "ConNetURL" && (k.GetValue("http") as string) == "ConNetURL", "http · https"); Shell.Register(); T0.Is(Shell.Registered, "두 번 해도 됨");
                    Shell.Unregister(); T0.Is(!Shell.Registered, "지움"); using (var k = Registry.CurrentUser.OpenSubKey("Software")) T0.Eq(string.Join(",", k.GetSubKeyNames().Where(x => x != "Microsoft").OrderBy(x => x)) + "/" + string.Join(",", k.OpenSubKey("Clients")?.OpenSubKey("StartMenuInternet")?.GetSubKeyNames() ?? new string[0]) + "/" + string.Join(",", k.OpenSubKey("Classes")?.GetSubKeyNames() ?? new string[0]), "Classes,Clients,RegisteredApplications//", "남긴 것 없음"); using (var k = Registry.CurrentUser.OpenSubKey(@"Software\RegisteredApplications")) T0.Eq(k.GetValue("Other") as string, "keep", "남의 것은 그대로"); Shell.Unregister();
                }
                finally { RegRestore(cu, IntPtr.Zero); }
            }
            finally { h.Dispose(); try { Directory.Delete(d, true); } catch { } }
        }
        public static void SetupFile()
        {
            string f = null; for (var p = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); p != null; p = p.Parent) if (File.Exists(Path.Combine(p.FullName, "setup.ini"))) { f = Path.Combine(p.FullName, "setup.ini"); break; } if (f == null) { Console.WriteLine("  (setup.ini 없음, 건너뜀)"); return; }
            var d = File.ReadAllLines(f).Where(x => x.Length > 0 && x[0] != '#').Select(x => x.Split(new[] { '=' }, 2)).ToDictionary(x => x[0].Trim(), x => x[1].Trim()); T0.Eq(d["exe"], "ConNet.exe", "실행 파일"); T0.Eq(d["cleanup.exec"], "--unregister", "제거 때 부를 명령"); T0.Eq(d["cli"], "connet", "명령 이름");
            var dirs = d["data"].Split('|').Select(Environment.ExpandEnvironmentVariables).ToList(); string a = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "NAMU.LABS", "ConNet"), b = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "NAMU.LABS", "ConNet"); T0.Is(dirs.Contains(a, StringComparer.OrdinalIgnoreCase) && dirs.Contains(b, StringComparer.OrdinalIgnoreCase), "모두 지우기가 앱이 쓰는 두 폴더를 가리킴"); T0.Is(dirs.All(x => x.EndsWith(@"\NAMU.LABS\ConNet", StringComparison.OrdinalIgnoreCase)), "다른 앱 폴더는 건드리지 않음");
        }
    }
}
