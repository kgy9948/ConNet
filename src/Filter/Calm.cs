// 까다로운 사이트: 접속한 것이 사람의 브라우저인지 살피는 쇼핑 · 은행 · 예매 사이트에서는 사이트 자신의 요청과 스크립트를 건드리지 않음.
// 봇 확인을 풀거나 흉내 내는 일은 하지 않고, 확인하는 일을 막지 않을 뿐임. 목록은 src/Scripts/calm.txt (필터를 갱신할 때 docs/calm.txt 로 함께 갱신)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NowKit;

namespace ConNet.Filter
{
    public static class Calm
    {
        static HashSet<string> _l; static int _ver; static string FileOf => Path.Combine(Paths.Data, "lists", "calm.txt"); public const string Url = "https://kgy9948.github.io/ConNet/calm.txt";
        static readonly Regex Dom = new Regex(@"^[a-z0-9-]+(\.[a-z0-9-]+)+$");
        /// <summary>목록 글 → (판, 도메인들). 우리 목록이 아니거나 이상하면 null</summary>
        public static (int ver, HashSet<string> l)? Read(string t)
        {
            if (t == null || t.Length > 200000 || !t.TrimStart('\uFEFF').StartsWith("! ConNet careful sites")) return null; var m = Regex.Match(t, @"^! Version: (\d{1,6})\r?$", RegexOptions.Multiline); if (!m.Success) return null;
            var l = new HashSet<string>(t.Split('\n').Select(x => x.Trim().ToLowerInvariant()).Where(x => x.Length > 3 && x.Length < 100 && x[0] != '!' && Dom.IsMatch(x) && Psl.Site(x) == x && Psl.Site("a." + x) == x).Take(2000)); return (int.Parse(m.Groups[1].Value), l);
        }
        static HashSet<string> List { get { if (_l != null) return _l; var a = Read(Res.Text("js/calm.txt")) ?? (0, new HashSet<string>()); try { if (File.Exists(FileOf) && Read(File.ReadAllText(FileOf)) is (int, HashSet<string>) b && b.Item1 > a.ver) a = b; } catch { } _ver = a.ver; return _l = a.l; } }
        /// <summary>새 목록을 받았을 때. 더 새것일 때만 씀</summary>
        public static bool Take(string t) { var n = Read(t); var _ = List; if (n == null || n.Value.ver <= _ver || !Paths.Write(FileOf, t)) return false; _l = null; return true; }
        public static bool Has(string site) => site.Length > 0 && List.Contains(site); public static IEnumerable<string> All => List;
        // 사이트가 스스로 넣은 확인 도구의 요청: 어느 사이트에서도 막지 않음 (막으면 사이트가 접속을 거부함)
        static readonly Regex OwnPath = new Regex(@"^/(akam/\d+/|_?cdn-cgi/(challenge-platform|bm)/|_Incapsula_Resource|\.well-known/|__zenedge/|_sec/(cp_challenge|verify)|149e9513-01fa-4fb0-aad4-566afd725d1b/|ips\.js)", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        static readonly HashSet<string> Makers = new HashSet<string> { "hcaptcha.com", "recaptcha.net", "arkoselabs.com", "funcaptcha.com", "perimeterx.net", "px-cdn.net", "px-cloud.net", "px-client.net", "captcha-delivery.com", "datadome.co", "queue-it.net", "kasada.io", "geetest.com" };
        /// <summary>막지 않을 요청인가. own = 사이트 자신의 주소로 가는 요청, calm = 까다로운 사이트에서</summary>
        public static bool Guard(string url, string host, bool own, bool calm)
        {
            if (own) { if (calm) return true; int i = url.IndexOf('/', Math.Min(url.Length, 8)); return i > 0 && OwnPath.IsMatch(url.Substring(i)); }
            if (Makers.Contains(Psl.Site(host)) || host == "challenges.cloudflare.com") return true; return host.EndsWith("google.com") || host.EndsWith("gstatic.com") ? url.IndexOf("/recaptcha/", StringComparison.Ordinal) > 0 : false;
        }
        /// <summary>서버가 접속 자체를 거부한 화면인가: 짧은 글 + 그런 답 번호. 확인 중인 화면(잠시 기다리면 열리는 것)은 아님</summary>
        public static bool Refused(int code, string title, string text, bool checking)
        {
            if (checking || code != 403 && code != 429 && code != 503 && code != 406 && code != 405) return false; string s = (title + "\n" + text); if (Regex.IsMatch(s, @"Access Denied[\s\S]*(Reference\s*#|permission to access)|사용권한이 없습니다|Pardon Our Interruption|you have been blocked|Request unsuccessful\. Incapsula|비정상적인 (접근|접속)|접근이 (차단|제한)", RegexOptions.IgnoreCase)) return true;
            return (code == 403 || code == 429) && text.Length < 600 && Regex.IsMatch(s, @"denied|forbidden|blocked|too many requests|차단|거부|권한", RegexOptions.IgnoreCase);
        }
    }
}
