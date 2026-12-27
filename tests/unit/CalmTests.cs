using System.IO;
using System.Linq;
using ConNet.Filter;

namespace ConNet.Unit
{
    static class CalmTests
    {
        public static void List()
        {
            var a = Calm.Read(Res.Text("js/calm.txt")); T0.Is(a != null && a.Value.ver >= 1 && a.Value.l.Count >= 30 && a.Value.l.Contains("coupang.com"), "들어 있는 목록"); T0.Is(Calm.Has("coupang.com") && !Calm.Has("example.com") && !Calm.Has(""), "찾기");
            T0.Is(Calm.Read(null) == null && Calm.Read("<html>") == null && Calm.Read("! ConNet careful sites\nx.com") == null, "우리 목록이 아니면 쓰지 않음");
            var b = Calm.Read("! ConNet careful sites\r\n! Version: 7\r\nShop.com\r\nwww.shop.com\r\n*\r\nco.kr\r\n||x.com^\r\n").Value; T0.Is(b.ver == 7 && b.l.Count == 1 && b.l.Contains("shop.com"), "등록 도메인만: " + string.Join(",", b.l));
        }
        public static void Guard()
        {
            bool G(string u, bool own, bool calm) => Calm.Guard(u, Urls.Host(u), own, calm);
            T0.Is(G("https://a.com/akam/13/5f1c", true, false) && G("https://a.com/cdn-cgi/challenge-platform/h/b/x.js", true, false) && !G("https://a.com/ads/akam/13/x", true, false) && !G("https://a.com/ad.js", true, false), "사이트 자신의 확인 도구"); T0.Is(G("https://a.com/anything.js", true, true) && !G("https://ads.net/anything.js", false, true), "까다로운 사이트에서도 남의 광고는 막음");
            T0.Is(G("https://js.hcaptcha.com/1/api.js", false, false) && G("https://challenges.cloudflare.com/turnstile/v0/api.js", false, false) && G("https://www.google.com/recaptcha/api.js", false, false) && !G("https://www.google.com/ads/x.js", false, false) && !G("https://nothcaptcha.com/x", false, false), "사람 확인 도구");
        }
        public static void Refused()
        {
            string d = "Access Denied\nYou don't have permission to access \"http://www.shop.com/\" on this server.\nReference #18.1"; T0.Is(Calm.Refused(403, "Access Denied", d, false) && !Calm.Refused(200, "Access Denied", d, false) && !Calm.Refused(403, "Access Denied", d, true), "거부한 화면"); T0.Is(Calm.Refused(403, "쿠팡!", "요청하신 페이지의 사용권한이 없습니다.", false) && Calm.Refused(429, "", "Too Many Requests", false), "다른 말로도");
            T0.Is(!Calm.Refused(403, "게시판", "이 글은 회원만 볼 수 있습니다. " + new string('가', 700), false) && !Calm.Refused(404, "없음", "forbidden", false) && !Calm.Refused(403, "로그인", "로그인이 필요합니다", false), "로그인하라는 화면은 아님");
        }
    }
}
