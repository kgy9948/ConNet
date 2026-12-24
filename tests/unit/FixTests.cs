using System.Collections.Generic;
using System.IO;
using System.Linq;
using NowKit;

namespace ConNet.Unit
{
    static class FixTests
    {
        static Dictionary<string, object> R(string d, params object[] kv) { var o = MiniJson.O("site", "a.example", "sel", "#x", "do", d, "was", "처음 글"); for (int i = 0; i < kv.Length; i += 2) o[(string)kv[i]] = kv[i + 1]; return o; }
        public static void Rules()
        {
            string p = Path.Combine(Path.GetTempPath(), "cn-fix-" + System.Guid.NewGuid().ToString("N") + ".json"); try
            {
                var f = new Fixes(p); T0.Is(f.Put(R("hide")) != null && f.For("https://www.a.example/x?y=1").Count == 1 && f.For("https://ba.example/").Count == 0, "사이트"); f.Put(R("move", "x", 10.0, "y", 5.0)); f.Put(R("move", "x", 20.0, "y", -5.0)); T0.Eq(f.All.Count, 2, "같은 종류는 바꿈"); T0.Eq(f.All[1].Say(), "옮김: 오른쪽으로 20, 위로 5", "읽는 글"); f.Put(R("move", "x", 0.0, "y", 0.0)); T0.Eq(f.All.Count, 1, "제자리면 뺌");
                T0.Is(f.Undo() && f.All.Count == 2 && f.All[1].X == 20 && f.Undo() && f.All[1].X == 10 && f.Undo() && f.All.Count == 1 && f.Undo() && f.All.Count == 0 && !f.Undo(), "되돌리기"); f.Put(R("text", "text", "가\n나", "path", "/news/*")); T0.Is(f.For("https://a.example/news/1#z").Count == 1 && f.For("https://a.example/newsx").Count == 0, "길 무늬"); f.Put(R("name", "text", "다", "path", "/news/*")); T0.Is(f.All.Count == 1 && f.All[0].Do == "name", "글은 한 가지만");
                foreach (var bad in new[] { "#x{color:red}", "#x;y", "", "a\nb", "@import", "<b>" }) T0.Is(f.Put(R("hide", "sel", bad)) == null, "나쁜 선택자 " + bad); T0.Is(f.Put(R("run")) == null && f.Put(R("hide", "site", "a/b")) == null && f.Put(R("hide", "path", "x")) == null, "나쁜 값"); var c = f.Put(R("color", "fg", "url(x)", "bg", "#ff0000")); T0.Is(c.Fg == "" && c.Bg == "#ff0000", "색"); T0.Eq(f.Put(R("zoom", "z", 99.0)).Z, 3.0, "크기 한도");
                var g = new Fixes(p + "2"); T0.Eq(g.Merge(f.Json()), 3, "합치기"); T0.Eq(g.Merge(f.Json()), 0, "두 번은 그대로"); System.Threading.Thread.Sleep(20); f.Remove(new[] { f.All[0].Id }); T0.Eq(g.Merge(f.Json()), 1, "지운 것"); T0.Eq(new Fixes(p + "2").All.Count, 2, "다시 읽기"); T0.Is(g.Undo() && g.All.Count == 3, "합친 것도 되돌림");
            }
            finally { foreach (var q in new[] { p, p + "2" }) foreach (var e in new[] { "", ".bak", ".tmp" }) File.Delete(q + e); }
        }
    }
}
