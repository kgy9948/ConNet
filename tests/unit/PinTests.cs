using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;

namespace ConNet.Unit
{
    static class PinTests
    {
        static Dictionary<string, object> S(string q, params object[] kv) { var o = MiniJson.O("q", q, "pre", "", "post", "", "sel", "#a", "y", 10.0); for (int i = 0; i < kv.Length; i += 2) o[(string)kv[i]] = kv[i + 1]; return o; }
        public static void Rules()
        {
            string p = Path.Combine(Path.GetTempPath(), "cn-pin-" + System.Guid.NewGuid().ToString("N") + ".json"); try
            {
                var f = new Pins(p); var a = f.Add("later", "https://a.example/x#one", "글", S("첫 줄", "p", 42.0)); T0.Eq(a.Where, "42%", "읽은 데까지"); var b = f.Add("later", "https://a.example/x#two", "글", S("둘째 줄", "p", 60.0)); T0.Is(f.All.Count == 1 && b.Id == a.Id && f.Later("https://a.example/x").Spot.S("q") == "둘째 줄", "같은 페이지의 자리는 하나"); T0.Is(f.Add("later", "https://a.example/#/y", "", S("")) != null && f.All.Count == 2, "앱 같은 주소(#/)는 다른 페이지");
                T0.Eq(Pin.Read(MiniJson.O("id", "v1", "k", "later", "url", "https://v.example/", "spot", S("", "v", 3725.0, "d", 7000.0))).Where, "1:02:05", "영상의 때"); T0.Eq(Pin.Read(MiniJson.O("id", "v1", "k", "later", "url", "https://v.example/", "spot", S("", "v", 65.0, "d", 700.0))).Where, "1:05", "영상의 때 (분)");
                foreach (var bad in new[] { MiniJson.O("id", "x", "k", "note", "url", "https://a.example/", "text", " "), MiniJson.O("id", "x", "k", "run", "url", "https://a.example/", "text", "a"), MiniJson.O("id", "x", "k", "note", "url", "javascript:alert(1)", "text", "a"), MiniJson.O("id", "../x", "k", "note", "url", "https://a.example/", "text", "a") }) T0.Is(Pin.Read(bad) == null, "이상한 값은 버림"); T0.Eq(Pin.Read(MiniJson.O("id", "x", "k", "note", "url", "https://a.example/", "text", "a", "dx", double.NaN, "dy", 1e9)).Dy, 4000.0, "자리의 한계");
                var n = f.Add("note", "https://a.example/x", "글", S("첫 줄"), "쪽지\r\n둘"); T0.Is(n.Text == "쪽지\n둘" && f.Notes("https://a.example/x#z").Count == 1 && f.Notes("https://a.example/y").Count == 0, "페이지의 쪽지"); T0.Is(f.Edit(n.Id, "고침") && !f.Edit(n.Id, "  ") && f.Get(n.Id).Text == "고침", "고치기"); f.Move(n.Id, 12, -8); f.Shut(n.Id, true); var r = new Pins(p); T0.Is(r.Get(n.Id).Dx == 12 && r.Get(n.Id).Dy == -8 && r.Get(n.Id).Shut && r.All.Count == 3, "파일에서 그대로");
                var g = new Pins(p + "2"); T0.Eq(g.Merge(f.Json()), 3, "합치기"); T0.Eq(g.Merge(f.Json()), 0, "두 번은 그대로"); System.Threading.Thread.Sleep(20); T0.Eq(f.Remove(new[] { n.Id, "none" }), 1, "떼기"); T0.Eq(g.Merge(f.Json()), 1, "뗀 것도 전해짐"); T0.Is(g.Notes("https://a.example/x").Count == 0 && f.Undo() && f.Get(n.Id) != null && !f.Undo(), "되돌리기"); System.Threading.Thread.Sleep(20); T0.Is(g.Merge(f.Json()) == 1 && g.Get(n.Id) != null, "되돌린 것도 전해짐"); T0.Is(((List<object>)f.Json("note")["pins"]).Count == 1, "종류만 내보내기");
            }
            finally { foreach (var q in new[] { p, p + "2" }) foreach (var e in new[] { "", ".bak", ".tmp" }) File.Delete(q + e); }
        }
    }
}
