// 보안 위험을 알고도 열기로 한 주소. 주소(방식 + 이름 + 포트) · 인증서 지문 · 문제의 종류가 모두 같을 때만 다시 묻지 않음.
// 프로필마다 파일 하나(risks.dat)를 Windows 계정 열쇠(DPAPI)로 잠가 둠: 밖에서 고치거나 다른 PC 에서 가져온 파일은 풀리지 않아 다시 경고함. 동기화 · 백업에는 넣지 않음
// 규칙과 시험 자료는 Android 판 Risks.kt 와 같음 (tests/risks.tsv)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    /// <summary>Kind: 문제를 낱말로 (빈칸으로 이음). invalid 믿을 수 없는 발급자 · name 다른 주소의 것 · expired · early · other, http 는 암호화 없음</summary>
    public sealed class Risk { public string Key = "", Print = "", Kind = ""; public double T; public bool Http => Kind == "http"; public string Shown => Urls.SafeIdn(Key.Substring(Key.IndexOf("://", StringComparison.Ordinal) + 3)); }

    public sealed class Risks
    {
        static readonly byte[] Salt = Encoding.UTF8.GetBytes("ConNet.risks.1"); const int Max = 500;
        /// <summary>여는 것을 고를 수 없는 문제: 취소됨, 그리고 무엇인지 모르는 것</summary>
        public static bool Never(string kind) => kind.Length == 0 || kind.Split(' ').Any(x => x == "revoked" || x == "other");
        readonly string _path; List<Risk> _l; public event Action Changed;
        /// <param name="path">null: 메모리에만 (비공개 탭)</param>
        public Risks(string path) { _path = path; }
        public List<Risk> All { get { if (_l == null) Load(); return _l; } }

        /// <summary>https://이름:포트. 웹 주소가 아니면 빈 글</summary>
        public static string KeyOf(string url)
        {
            if (!Uri.TryCreate(url ?? "", UriKind.Absolute, out var u)) return ""; string s = u.Scheme == "https" || u.Scheme == "wss" ? "https" : u.Scheme == "http" || u.Scheme == "ws" ? "http" : ""; if (s.Length == 0) return "";
            int port = u.IsDefaultPort ? (s == "https" ? 443 : 80) : u.Port; string h = u.HostNameType == UriHostNameType.IPv6 ? "[" + u.DnsSafeHost.ToLowerInvariant() + "]" : u.IdnHost.ToLowerInvariant(); return h.Length == 0 || port <= 0 ? "" : s + "://" + h + ":" + port;
        }
        /// <summary>ok 허용한 그대로 · new 처음 · cert 인증서가 다름 · kind 허용한 뒤에 다른 문제가 생김</summary>
        public static string Judge(Risk old, string print, string kind) => Never(kind) || old == null ? "new" : old.Print != print ? "cert" : kind.Split(' ').Except(old.Kind.Split(' ')).Any() ? "kind" : "ok";
        public Risk Get(string key) => key.Length == 0 ? null : All.FirstOrDefault(x => x.Key == key);
        static bool Good(Risk r) => Regex.IsMatch(r.Key, @"^https?://[^/\s@?#]{1,260}:\d{1,5}$") && !Never(r.Kind) && Regex.IsMatch(r.Kind, "^[a-z ]{1,60}$") && (r.Key.StartsWith("https:") ? Regex.IsMatch(r.Print, "^[0-9A-F]{64}$") && !r.Http : r.Http && r.Print.Length == 0);
        /// <summary>한 주소에는 하나만: 새로 허용하면 앞의 것을 갈음함</summary>
        public Risk Allow(string key, string print, string kind, double now) { var r = new Risk { Key = key, Print = print, Kind = kind, T = now }; if (!Good(r)) return null; All.RemoveAll(x => x.Key == key); All.Add(r); if (All.Count > Max) All.RemoveRange(0, All.Count - Max); Save(); return r; }
        public List<Risk> Drop(IEnumerable<string> keys) { var k = new HashSet<string>(keys); return Cut(x => k.Contains(x.Key)); }
        /// <summary>그때 뒤에 허용한 것 (0 = 모두)</summary>
        public List<Risk> Clear(double from) => Cut(x => x.T >= from);
        /// <summary>그 사이트(등록 도메인)의 것 모두: 다른 포트 · 앞 이름까지</summary>
        public List<Risk> ClearSite(string site) => Cut(x => Urls.Site(x.Key + "/") == site);
        public void Restore(IEnumerable<Risk> l) { foreach (var r in l) if (Good(r) && Get(r.Key) == null) All.Add(r); Save(); }
        List<Risk> Cut(Predicate<Risk> p) { var l = All.FindAll(p); if (l.Count > 0) { All.RemoveAll(p); Save(); } return l; }
        void Load()
        {
            _l = new List<Risk>(); if (_path == null || !File.Exists(_path)) return;
            try { var d = MiniJson.Obj(MiniJson.Parse(Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(File.ReadAllText(_path).Trim()), Salt, DataProtectionScope.CurrentUser)))); foreach (var o in d.Objs("l")) { var r = new Risk { Key = o.S("a"), Print = o.S("p"), Kind = o.S("k"), T = o.N("t") }; if (Good(r) && !_l.Any(x => x.Key == r.Key)) _l.Add(r); } }
            catch (Exception ex) { _l.Clear(); Kit.Log("허용한 위험을 읽을 수 없어 다시 경고함: " + ex.GetType().Name); }
        }
        // 앞의 파일(.bak)은 두지 않음: 되살아나면 거둔 허용이 돌아옴
        void Save() { if (_path != null) try { var b = Encoding.UTF8.GetBytes(MiniJson.Write(MiniJson.O("l", J.List(_l.Select(x => (object)MiniJson.O("a", x.Key, "p", x.Print, "k", x.Kind, "t", x.T)))))); if (!Paths.Write(_path, Convert.ToBase64String(ProtectedData.Protect(b, Salt, DataProtectionScope.CurrentUser)))) File.Delete(_path); File.Delete(_path + ".bak"); } catch (Exception ex) { Kit.Log("허용한 위험 저장: " + ex.Message); } Changed?.Invoke(); }

        // ── 무엇이 문제인가 ──
        /// <summary>엔진은 가장 큰 문제 하나만 알려 주므로, 기간과 이름은 인증서에서 직접 더 봄</summary>
        public static string KindOf(string status, X509Certificate2 c, string host, DateTime now)
        {
            var k = new SortedSet<string>(StringComparer.Ordinal); switch (status) { case "CertificateCommonNameIsIncorrect": k.Add("name"); break; case "CertificateExpired": if (c.NotBefore <= now) k.Add("expired"); break; case "CertificateIsInvalid": k.Add("invalid"); break; case "CertificateRevoked": k.Add("revoked"); break; default: k.Add("other"); break; }
            if (c.NotBefore > now) k.Add("early"); if (c.NotAfter < now) k.Add("expired"); if (!Names(c, host)) k.Add("name"); return string.Join(" ", k);
        }
        public static string Say(string kind) { switch (kind) { case "invalid": return I18n.T("믿을 수 있는 곳이 발급한 인증서가 아닙니다."); case "name": return I18n.T("다른 주소의 인증서입니다."); case "expired": return I18n.T("인증서의 기간이 끝났습니다."); case "early": return I18n.T("인증서의 기간이 아직 시작되지 않았습니다. 이 PC 의 날짜를 확인하세요."); case "revoked": return I18n.T("발급한 곳이 취소한 인증서입니다."); case "http": return I18n.T("암호화하지 않는 연결입니다."); default: return I18n.T("인증서가 올바르지 않거나 취소되어 열 수 없습니다."); } }
        public static string SayAll(string kinds) => string.Join(" ", kinds.Split(' ').Select(Say));
        /// <summary>인증서에 적힌 이름(SAN)에 이 주소가 있는가. 없는 것은 엔진도 이름이 다른 것으로 봄</summary>
        public static bool Names(X509Certificate2 c, string host)
        {
            host = (host ?? "").Trim('[', ']').TrimEnd('.').ToLowerInvariant(); var x = c.Extensions["2.5.29.17"]; if (x == null) return false; bool isIp = IPAddress.TryParse(host, out var ip); var b = x.RawData; int i = 0;
            int Len() { int n = b[i++]; if (n < 128) return n; int k = n & 127, v = 0; while (k-- > 0) v = v << 8 | b[i++]; return v; }
            try
            {
                if (b[i++] != 0x30) return false; int end = Len() + i; while (i < end)
                {
                    int tag = b[i++], n = Len(); if (isIp && tag == 0x87 && b.Skip(i).Take(n).SequenceEqual(ip.GetAddressBytes())) return true;
                    if (!isIp && tag == 0x82) { string s = Encoding.ASCII.GetString(b, i, n).TrimEnd('.').ToLowerInvariant(); if (s == host || s.StartsWith("*.") && host.IndexOf('.') > 0 && host.Substring(host.IndexOf('.')) == s.Substring(1)) return true; } i += n;
                }
            }
            catch { } return false;
        }
    }
}
