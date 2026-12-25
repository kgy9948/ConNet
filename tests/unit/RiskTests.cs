using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace ConNet.Unit
{
    /// <summary>보안 위험을 허용한 주소: 기억하는 것 · 맞춰 보기 · 지우기 · 파일</summary>
    public static class RiskTests
    {
        static readonly string A = new string('A', 64), B = new string('B', 64);
        static string Up(string name) { for (var d = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); d != null; d = d.Parent) { string f = Path.Combine(d.FullName, name); if (File.Exists(f)) return f; } throw new FileNotFoundException(name); }
        /// <summary>Android 판과 함께 쓰는 표</summary>
        public static void Table()
        {
            string P(string s) => s == "A" ? A : s == "B" ? B : ""; int n = 0; foreach (var l in File.ReadAllLines(Up("risks.tsv")).Where(x => x.Length > 0 && x[0] != '#')) { var c = l.Split('\t'); n++; if (c[0] == "key") T0.Eq(Risks.KeyOf(c[1]), c[2] == "-" ? "" : c[2], "이름 " + c[1]); else T0.Eq(Risks.Judge(c[2] == "-" ? null : new Risk { Print = P(c[1]), Kind = c[2] }, P(c[3]), c[4]), c[5], l); } T0.Is(n > 20, "표를 읽음"); T0.Eq(Risks.KeyOf("https://user:pw" + "@nas.example/"), "https://nas.example:443", "주소에 적힌 아이디는 빼고");
        }
        public static void Store()
        {
            string d = Path.Combine(Path.GetTempPath(), "cn-" + Guid.NewGuid().ToString("N")), f = Path.Combine(d, "risks.dat"); Directory.CreateDirectory(d); try
            {
                var r = new Risks(f); int ch = 0; r.Changed += () => ch++; T0.Is(r.All.Count == 0 && r.Allow("https://nas.example:5001", A, "invalid", 1000) != null && ch == 1, "허용"); r.Allow("https://nas.example:5002", A, "invalid", 2000); r.Allow("http://old.example:80", "", "http", 3000); r.Allow("https://a.nas.example:443", B, "expired name", 4000);
                T0.Is(r.Allow("https://x.example:443", A, "revoked", 1) == null && r.Allow("https://x.example:443", A, "invalid revoked", 1) == null && r.Allow("https://x.example:443", "", "invalid", 1) == null && r.Allow("https://x.example:443", A, "http", 1) == null && r.Allow("https://x.example/a:443", A, "invalid", 1) == null && r.Allow("", A, "invalid", 1) == null, "취소된 인증서 · 지문 없는 것 · 엉뚱한 것은 기억하지 않음");
                string raw = File.ReadAllText(f); T0.Is(!raw.Contains("nas") && Encoding.UTF8.GetString(Convert.FromBase64String(raw)).IndexOf("nas.example", StringComparison.Ordinal) < 0 && !File.Exists(f + ".bak"), "파일은 잠겨 있고 옛 사본이 없음");
                r = new Risks(f); T0.Eq(r.All.Count, 4, "다시 읽음"); T0.Is(r.Get("https://nas.example:5003") == null && r.Get("https://nas.example.evil:5001") == null && r.Get("http://nas.example:5001") == null, "포트 · 이름 · 방식이 다르면 없음"); T0.Eq(Risks.Judge(r.Get("https://nas.example:5001"), B, "invalid"), "cert", "다른 인증서");
                r.Allow("https://nas.example:5001", B, "invalid", 5000); T0.Is(r.All.Count == 4 && r.Get("https://nas.example:5001").Print == B, "새 인증서로 갈음"); var gone = r.Drop(new[] { "https://nas.example:5002" }); T0.Is(gone.Count == 1 && new Risks(f).All.Count == 3, "하나 지우기"); r.Restore(gone); T0.Is(new Risks(f).Get("https://nas.example:5002") != null, "되돌리기"); r.Allow("https://nas.example:5002", B, "invalid", 1); r.Restore(gone); T0.Eq(r.Get("https://nas.example:5002").Print, B, "그사이 다시 허용한 것은 두고 되돌림");
                T0.Eq(r.ClearSite("nas.example").Count, 3, "사이트 자료 지우기: 모든 포트와 앞 이름"); T0.Is(r.All.Count == 1 && r.All[0].Http, "다른 사이트는 남음"); r.Allow("https://b.example:443", A, "name", 9000); T0.Eq(r.Clear(8000).Count, 1, "그때 뒤의 것만"); r.Clear(0); T0.Is(new Risks(f).All.Count == 0, "모두 지우기");
                r.Allow("https://b.example:443", A, "name", 1); raw = File.ReadAllText(f); var b = Convert.FromBase64String(raw); b[b.Length / 2] ^= 1; File.WriteAllText(f, Convert.ToBase64String(b)); T0.Is(new Risks(f).All.Count == 0, "고친 파일은 믿지 않음"); File.WriteAllText(f, "{\"l\":[{\"a\":\"https://b.example:443\",\"p\":\"" + A + "\",\"k\":\"name\",\"t\":1}]}"); T0.Is(new Risks(f).All.Count == 0, "잠기지 않은 파일도");
                var many = new Risks(null); for (int i = 0; i < 520; i++) many.Allow("https://h" + i + ".example:443", A, "name", i); T0.Is(many.All.Count == 500 && many.Get("https://h0.example:443") == null && many.Get("https://h519.example:443") != null, "많으면 오래된 것부터"); var m = new Risks(null); m.Allow("https://p.example:443", A, "name", 1); T0.Is(m.All.Count == 1 && Directory.GetFiles(d).Length == 1, "비공개 탭의 것은 파일이 없음");
            }
            finally { try { Directory.Delete(d, true); } catch { } }
        }
        public static void Certificate()
        {
            DateTime now = DateTime.Now; X509Certificate2 Make(double from, double to, params string[] names) { using (var k = RSA.Create()) { k.KeySize = 2048; var q = new CertificateRequest("CN=t", k, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1); if (names.Length > 0) { var s = new SubjectAlternativeNameBuilder(); foreach (var n in names) if (System.Net.IPAddress.TryParse(n, out var ip)) s.AddIpAddress(ip); else s.AddDnsName(n); q.CertificateExtensions.Add(s.Build()); } return q.CreateSelfSigned(now.AddDays(from), now.AddDays(to)); } }
            string K(X509Certificate2 c, string h, string st = "CertificateIsInvalid") => Risks.KindOf(st, c, h, now); var a = Make(-5, 5, "nas.example", "*.home.example", "192.168.0.9", "fe80::1");
            T0.Eq(K(a, "nas.example"), "invalid", "이름이 맞음"); T0.Eq(K(a, "NAS.example."), "invalid", "큰 글자 · 끝의 점"); T0.Eq(K(a, "x.home.example"), "invalid", "별표"); T0.Eq(K(a, "y.x.home.example"), "invalid name", "별표는 한 마디만"); T0.Eq(K(a, "home.example"), "invalid name", "별표에 자신은 없음"); T0.Eq(K(a, "192.168.0.9"), "invalid", "IP"); T0.Eq(K(a, "192.168.0.10"), "invalid name", "다른 IP"); T0.Eq(K(a, "[fe80::1]"), "invalid", "IPv6");
            T0.Eq(K(Make(-9, -2, "nas.example"), "nas.example"), "expired invalid", "끝남"); T0.Eq(K(Make(2, 9, "nas.example"), "nas.example"), "early invalid", "아직"); T0.Eq(K(Make(-5, 5), "nas.example"), "invalid name", "이름이 적히지 않음"); T0.Eq(K(a, "nas.example", "CertificateRevoked"), "revoked", "취소됨"); T0.Eq(K(a, "nas.example", "Unknown"), "other", "모르는 문제"); T0.Eq(K(Make(-9, -2, "nas.example"), "nas.example", "CertificateExpired"), "expired", "기간만"); T0.Eq(K(a, "b.example", "CertificateCommonNameIsIncorrect"), "name", "이름만");
        }
    }
}
