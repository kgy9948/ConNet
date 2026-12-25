using System.IO;
using System.Linq;
using NowKit;

namespace ConNet.Unit
{
    static class TrailTests
    {
        public static void Tree()
        {
            string p = Path.Combine(Path.GetTempPath(), "cn-trail-" + System.Guid.NewGuid().ToString("N") + ".db"); try
            {
                using (var h = new History(p))
                {
                    T0.Is(h.Trail("", 100, out _).Count == 0 && h.One("x") == null, "처음에는 표도 없음"); string U(string s) => "https://a.example/" + s; string S(string f, string s, string how = "link") { h.Add(U(s), "제목 " + s, false); return h.Step(f, U(s), "제목 " + s, how); }
                    var a = S("", "a", "typed"); var b = S(a, "b"); var c = S(b, "c", "new"); var d = S(a, "d"); T0.Eq(S(a, "b"), b, "다시 열면 같은 자리"); { string br = string.Join(",", h.Branch(a).Select(n => n.U.Substring(18))); T0.Is(br == "a,b,d,c" || br == "a,d,b,c", "가지: " + br); }   // b 를 방금 다시 열었으므로 같은 순간이면 b 가, 조금 지났으면 d 가 앞
                    T0.Eq(h.Root(c), a, "뿌리"); T0.Eq(h.One(c).How, "new", "어떻게"); T0.Eq(S("없는것", "z"), h.LastStep(U("z")), "없는 앞자리는 새 줄기"); T0.Eq(h.One(h.LastStep(U("z"))).P, "", "뿌리로");
                    var q = h.Trail("제목 c", 100, out _); T0.Is(q.Count == 3 && q.Count(n => n.Hit) == 1, "찾기: 앞쪽까지"); h.Words(U("d"), "본문에만 있는 말"); T0.Eq(h.Trail("본문에만", 100, out _).Count(n => n.Hit), 1, "본문"); h.ForgetWords(); T0.Eq(h.Trail("본문에만", 100, out _).Count, 0, "본문 지우기");
                    var j = History.Json(h.Branch(b), "이름"); var r = History.ReadTree(MiniJson.Obj(MiniJson.Parse(MiniJson.Write(j)))); T0.Is(r.Count == 2 && r[0].P == "" && r[1].P == r[0].Id, "파일"); var nr = h.PutTree("가져온 것", r); T0.Is(h.Branch(nr).Count == 2 && h.One(nr).Name == "가져온 것" && nr != b, "가져오기"); h.CutBranch(nr, true); T0.Is(h.One(nr) == null, "가지째 지우기");
                    h.Remove(h.List("", 1e15, 100).First(v => v.Url == U("b")).Id); foreach (var v in h.List("", 1e15, 100).Where(v => v.Url == U("b")).ToList()) h.Remove(v.Id); T0.Is(h.One(b) == null && h.One(c).P == a, "기록을 지우면 아래 자리는 앞자리에"); h.Step(a, "https://b.other/x", "", "link"); h.RemoveHost("a.example"); T0.Is(h.One(a) == null && h.Trail("", 100, out _).Count == 1 && h.Trail("", 100, out _)[0].P == "", "사이트 지우기"); h.Clear(0, 1e15); T0.Eq(h.Trail("", 100, out _).Count, 0, "모두 지우기");
                    string f = ""; for (int i = 0; i < 1500; i++) f = h.Step(f, U("n" + i), "", "link"); var w = System.Diagnostics.Stopwatch.StartNew(); T0.Is(h.Trail("n1499", 10, out _).Count == 1500 && h.Branch(h.Root(f)).Count == 1500, "긴 줄기"); T0.Is(w.ElapsedMilliseconds < 4000, "빠르기 " + w.ElapsedMilliseconds);
                }
            }
            finally { foreach (var e in new[] { "", "-wal", "-shm" }) File.Delete(p + e); }
        }
    }
}
