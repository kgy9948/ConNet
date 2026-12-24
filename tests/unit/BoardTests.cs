using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;

namespace ConNet.Unit
{
    static class BoardTests
    {
        static readonly byte[] Png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 13, 10, 26, 10, 0, 0, 0, 13, 1, 2, 3 };
        public static void Items()
        {
            string d = Path.Combine(Path.GetTempPath(), "cn-board-" + System.Guid.NewGuid().ToString("N")); try
            {
                var b = new Boards(d); T0.Is(!Directory.Exists(d), "읽기만 하면 만들지 않음"); string A(string s) => b.Add(MiniJson.O("k", "text", "text", s, "url", "https://a.example/")).Id; string x = A("하나"), y = A("둘"), z = A("셋"); string Order() => string.Join(" ", b.In(b.Cur.Id).Select(i => i.Text)); b.Move(new[] { z }, b.Cur.Id, x); T0.Eq(Order(), "셋 하나 둘", "앞으로"); b.Move(new[] { z }, b.Cur.Id, y); T0.Eq(Order(), "하나 셋 둘", "사이로"); b.Move(new[] { x }, b.Cur.Id, ""); T0.Eq(Order(), "셋 둘 하나", "맨 뒤로");
                for (int i = 0; i < 120; i++) b.Move(new[] { i % 2 == 0 ? y : x }, b.Cur.Id, i % 2 == 0 ? x : y); T0.Is(b.In(b.Cur.Id).Select(i => i.Pos).Distinct().Count() == 3, "자리 값이 겹치지 않음"); T0.Is(b.Add(MiniJson.O("k", "link", "text", "x", "href", "javascript:alert(1)")) == null && b.Add(MiniJson.O("k", "row", "cols", J.List(new[] { "", " " }))) == null, "이상한 것은 넣지 않음");
                string f = b.Put(Png); T0.Is(f.EndsWith(".png") && b.Put(new byte[20]) == null && b.PathOf("../x.png") == null, "그림"); b.Add(MiniJson.O("k", "image", "file", f, "text", "a|b")); b.Add(MiniJson.O("k", "row", "heads", J.List(new[] { "이름", "값" }), "cols", J.List(new[] { "가|나", "=1+1" }))); string id = b.Cur.Id; T0.Is(b.Csv(id).Contains("'=1+1") && !b.Csv(id).Contains(",=1"), "CSV 수식"); T0.Is(b.Markdown(id, "x").Contains("가\\|나"), "MD 표"); b.Add(MiniJson.O("k", "text", "text", "<script>alert(1)</script>")); T0.Is(!b.Html(id).Contains("<script>"), "HTML 은 글로만");
                string p = Path.Combine(d, "o.cnboard"); b.Export(p, id); int n = b.All.Count; b.Drop(id); T0.Eq(b.All.Count, 0, "판 지우기"); b.Undo(); T0.Eq(b.All.Count, n, "판 되돌리기"); var c = new Boards(Path.Combine(d, "2")); T0.Eq(c.Import(p), n, "가져오기"); T0.Is(File.Exists(c.PathOf(f)) && c.Import(p) == 0, "그림도, 두 번은 그대로"); var again = new Boards(d); T0.Is(again.All.Count == n && again.Cur.Id == id, "다시 읽기");
            }
            finally { try { Directory.Delete(d, true); } catch { } }
        }
        public static void Pairs()
        {
            var a = new[] { "머리", "가격은 12,900원 입니다", "같은 글", "중간 글", "앞에만 있는 아주 다른 글", "옮긴 글", "끝" }; var b = new[] { "머리", "옮긴 글", "가격은 9,900원 입니다", "같은 글", "중간 글", "끝" }; var r = Twin.Blocks(a, b); var num = r.Single(p => p.Ra != null); T0.Is(num.A == 1 && num.B == 2 && a[1].Substring(num.Ra[0][0], num.Ra[0][1] - num.Ra[0][0]) == "12,900" && b[2].Substring(num.Rb[0][0], num.Rb[0][1] - num.Rb[0][0]) == "9,900", "다른 숫자"); T0.Eq(string.Join(",", r.Where(p => p.B < 0 || p.A < 0).Select(p => p.A + ":" + p.B)), "4:-1", "한쪽에만, 옮긴 글은 빼고");
            T0.Eq(Twin.Key(" 무게 : "), Twin.Key("무게"), "이름"); T0.Is(Twin.Blocks(new string[0], b).Count == 6 && Twin.Blocks(a, new string[0]).Count == 7 && Twin.Blocks(a, a).All(p => p.Ra == null && p.A == p.B), "빈 것과 같은 것"); var big = Enumerable.Range(0, 3500).Select(i => "줄 " + i).ToList(); var big2 = big.Where((s, i) => i % 7 != 0).ToList(); var w = System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime; T0.Is(Twin.Blocks(big, big2).Count(p => p.B < 0) >= 400, "긴 페이지"); T0.Is((System.Diagnostics.Process.GetCurrentProcess().TotalProcessorTime - w).TotalSeconds < 6, "긴 페이지도 빨리");
        }
    }
}
