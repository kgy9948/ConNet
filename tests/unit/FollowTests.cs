using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ConNet.Unit
{
    static class FollowTests
    {
        static string R(List<Diff.Row> l) => string.Join("|", l.Select(r => r.K + ":" + r.A + ">" + r.B));
        public static void Compare()
        {
            T0.Eq(R(Diff.Compare("가\n12,900원\n나", "가\n11,500원\n나")), "num:12,900원>11,500원", "숫자만"); T0.Eq(R(Diff.Compare("가\n나\n다", "가\n라\n나\n다")), "new:>라", "새 줄"); T0.Eq(R(Diff.Compare("가\n나\n다", "가\n다")), "gone:나>", "없어진 줄"); T0.Eq(R(Diff.Compare("가\n나", "나\n가")), "", "자리만");
            T0.Eq(R(Diff.Compare("x\n댓글 3\n글 A", "x\n새 공지\n댓글 4\n글 B")), "new:>새 공지|num:댓글 3>댓글 4|gone:글 A>|new:>글 B", "섞임"); T0.Eq(R(Diff.Compare("", "가")), "new:>가", "빈 글에서"); T0.Eq(R(Diff.Compare("v 1.2 가", "v 1.2 나")), "gone:v 1.2 가>|new:>v 1.2 나", "숫자가 같고 글이 다름");
            var a = string.Join("\n", Enumerable.Range(0, 3000).Select(i => "a" + (char)(0xAC00 + i))); var b = string.Join("\n", Enumerable.Range(0, 3000).Select(i => "b" + (char)(0xAC00 + i))); double C() => System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime.TotalMilliseconds; double w = C(); T0.Eq(Diff.Compare(a, b).Count, 6000, "아주 다름"); w = C() - w; T0.Is(w < 2000, "오래 걸리지 않음 (CPU ms) " + w);
        }
        public static void Clean() { T0.Eq(Diff.Clean(" 가  나 \r\n\r\n3분 전\n2 hours ago\n어제\n방금\n\u00A0다\t라 "), "가 나\n다 라", "다듬기"); T0.Eq(Diff.Clean("3분 전에 올림"), "3분 전에 올림", "때가 섞인 글은 둠"); }
        public static void Numbers()
        {
            string N(string s) => string.Join("|", Diff.Numbers(s).Select(n => n.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + n.Unit)); T0.Eq(N("12,900원"), "12900원", "원"); T0.Eq(N("$1,234.50"), "1234.5$", "달러"); T0.Eq(N("-3.5 °C"), "-3.5°C", "온도"); T0.Eq(N("재고 7개 / 남은 날 12일"), "7개|12일", "둘"); T0.Eq(N("10%"), "10%", "퍼센트"); T0.Eq(N("없음"), "", "없음");
            T0.Eq(Diff.Numbers("가격 1,000원 배송 3,000원")[1].Key, Diff.Numbers("가격 990원 배송 2,500원")[1].Key, "값이 달라도 같은 자리");
        }
        public static void Store()
        {
            string f = Path.Combine(Path.GetTempPath(), "cn-follow-" + System.Guid.NewGuid().ToString("N") + ".json"); try
            {
                var s = new Follows(f); var x = s.Add("https://a.example/p#top", "물건", "#price", "12,900원"); T0.Is(s.For("https://a.example/p").Count == 1 && x.Nums.Count == 1 && x.Unit == "원" && !x.New, "넣기"); T0.Is(s.Put(x, "12,900원", J.Now + 5) == null && x.Snaps.Count == 1, "같음"); T0.Eq(Diff.Say(s.Put(x, "11,500원", J.Now + 10)), "12,900원 → 11,500원", "알림 글"); T0.Eq(Diff.Say(Diff.Compare("재고 12개 남음", "재고 9개 남음")), "재고 12 → 9개 남음", "글이 붙은 숫자"); T0.Is(x.New && x.Nums.Count == 2, "바뀜");
                for (int i = 0; i < 20; i++) s.Put(x, (i + 100) + "원", J.Now + 20 + i); T0.Is(x.Snaps.Count == 12 && x.Nums.Count == 22, "열두 개까지"); T0.Is(s.Due(J.Now) == null && s.Due(J.Now + 61 * 60000) == x, "때"); s.Fail(x, "오류", J.Now); T0.Is(x.Snaps.Count == 12 && new Follows(f).Get(x.Id).Err == "오류", "못 읽어도 옛 글은 그대로");
                var o = new Follows(f + "2"); T0.Eq(o.Merge(s.Json()), 1, "합치기"); T0.Eq(o.Get(x.Id).Snaps.Count, 12, "글도"); System.Threading.Thread.Sleep(80); s.Remove(x.Id); T0.Eq(o.Merge(s.Json()), 1, "지운 것도"); T0.Eq(o.All.Count, 0, "없음"); T0.Is(Follow.Read(NowKit.MiniJson.O("id", "../x", "url", "https://a.example/")) == null && Follow.Read(NowKit.MiniJson.O("id", "ab", "url", "javascript:1")) == null, "나쁜 값");
                var p = s.Add("https://a.example/t", "표", "", "가격 1,000원\n배송 3,000원"); T0.Eq(p.Nums.Count, 0, "숫자가 둘이면 고르기 전에는 없음"); s.PickNum(p, Diff.Numbers(p.Snaps[0].Text)[1].Key); s.Put(p, "새 줄\n가격 900원\n배송 2,500원", J.Now + 50); T0.Eq(string.Join(",", p.Nums.Select(n => n.v)), "3000,2500", "고른 숫자를 따라감");
            }
            finally { foreach (var q in new[] { f, f + "2" }) foreach (var e in new[] { "", ".bak", ".tmp" }) File.Delete(q + e); }
        }
    }
}
