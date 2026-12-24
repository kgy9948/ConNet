using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using static ConNet.Unit.T0;

namespace ConNet.Unit
{
    /// <summary>자주 쓰는 말과 사이트: 배우기 · 순서 · 지우기 · 배우지 않는 것 · 한글 조합 규칙</summary>
    static class Learned
    {
        const double Day = 86400000; static readonly string[] Eng = { "https://www.google.com/search?q=%s", "https://search.naver.com/search.naver?query=%s", "https://www.youtube.com/results?search_query=%s" };
        static string G(string q) => "https://www.google.com/search?q=" + Uri.EscapeDataString(q);
        static Habits New(params (string url, int n, double ago)[] l) { var h = new Habits(); double now = J.Now; foreach (var (u, n, ago) in l) for (int i = 0; i < n; i++) h.Learn(u, "", false, now - ago * Day - i * 3600000, Eng); return h; }
        static string Keys(IEnumerable<Habit> l) => string.Join("|", l.Select(x => x.Text));
        public static void Cases()
        {
            string f = null; for (var p = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); p != null; p = p.Parent) if (File.Exists(Path.Combine(p.FullName, "tests", "habits.tsv"))) { f = Path.Combine(p.FullName, "tests", "habits.tsv"); break; } Is(f != null, "habits.tsv"); if (f == null) return; int n = 0;
            foreach (var line in File.ReadAllLines(f)) { if (line.Length == 0 || line[0] == '#') continue; var c = line.Split('\t'); n++; switch (c[0]) {
                case "secret": Eq(Habits.Secret(c[1]) ? "1" : "0", c[2], "secret " + c[1]); break;
                case "address": { string a = Habits.Address(c[1], out bool cut); Eq((a ?? "-") + (cut ? 1 : 0), c[2] + c[3], "address " + c[1]); break; }
                case "show": Eq(Habits.Showable(c[1]) ? "1" : "0", c[2], "show " + c[1]); break;
                case "phrase": Eq(Habits.Phrase(c[1], Eng) ?? "-", c[2], "phrase " + c[1]); break;
                case "keys": Eq(Habits.Strokes(c[1]) + "/" + (Habits.Initials(c[1]) ?? "-"), c[2] + "/" + c[3], "keys " + c[1]); break;
                case "find": { var h = New(c[2].Split(';').Select(x => (G(x), 2, 1.0)).ToArray()); Eq(h.Find(c[1], 5, J.Now).Select(x => x.Key).FirstOrDefault() ?? "-", c[3], "find " + c[1]); break; } default: Is(false, "모르는 줄 " + c[0]); break; } } Is(n > 60, "줄 수");
        }
        public static void Order()
        {
            double now = J.Now; var h = New(("https://www.naver.com/", 12, 0), ("https://navigate.example.com/", 3, 0), ("https://github.com/", 10, 0), ("https://github.com/a/b", 4, 0), (G("날씨"), 6, 0), (G("날개"), 2, 40)); Eq(h.Best("na", now)?.Text, "naver.com", "자주 가는 곳"); Eq(h.Best("https://nav", now)?.Text, "naver.com", "https:// 를 쳐도"); Eq(h.Best("www.nav", now)?.Text, "naver.com", "www. 을 쳐도"); Eq(Habits.Rest(h.Best("NAV", now), "NAV"), "er.com", "나머지"); Eq(Habits.Rest(h.Best("https://nav", now), "https://nav"), "er.com", "나머지 (https)");
            Eq(h.Best("gith", now)?.Text, "github.com", "길 없이 치면 사이트까지"); Eq(h.Best("github.com/", now)?.Text, "github.com/a/b", "/ 까지 치면 그 아래"); Is(h.Best("http://gith", now) == null, "http 로 치면 https 로 바꾸지 않음"); Is(h.Best("aver", now) == null && h.Best(" na", now) == null && h.Best("", now) == null, "가운데 글자로는 채우지 않음"); Eq(h.Best("날", now)?.Key, "날씨", "말"); Eq(Keys(h.Find("날", 5, now)), "날씨|날개", "자주 · 요즘 차례");
            Is(New((G("하나"), 1, 0)).Best("하", now) == null, "한 번 찾은 말은 채우지 않음"); var t = new Habits(); t.Learn("https://typed.example/", "", true, now, Eng); Eq(t.Best("ty", now)?.Text, "typed.example", "직접 친 곳은 한 번이라도"); var e = New((G("java"), 5, 0), (G("javascript"), 6, 0)); Is(e.Best("java", now) == null, "친 것 자체가 자주 쓰는 말이면 채우지 않음"); Eq(e.Best("jav", now)?.Key, "javascript", "아직 다 치지 않았으면 채움");
            var r = New(("https://old.example/", 8, 120), ("https://ole.example/", 3, 0)); Eq(r.Best("ol", now)?.Text, "ole.example", "오래된 것은 뒤로"); Eq(Keys(r.Top(5, now).Take(1)), "ole.example", "빈 칸의 차례"); var x = new Habit { Kind = 'w', Key = "a" }; x.Use(now - 21 * Day); Is(Math.Abs(x.Score(now) - 0.5) < 0.01, "3주에 절반"); Is(!x.Use(now - 21 * Day + 60000) && x.Count == 1, "10분 안은 한 번"); for (int i = 0; i < 60; i++) x.Use(now - (60 - i) * 3600000); Is(x.Count == 61 && x.At.Count == 16 && x.Score(now) > 50 && x.Score(now) < 61, "오래 써도 자료가 늘지 않음");
            var m = new Habits(); m.Learn("https://blog.example/post", "겨울 여행 준비", false, now, Eng); Eq(Keys(m.Find("여행", 3, now)), "blog.example/post", "제목으로"); Eq(Keys(m.Find("ㄱㅇ ㅇㅎ", 3, now)), "blog.example/post", "제목의 첫소리로"); Eq(h.Best("n", now)?.Text, "naver.com", "한 글자");
        }
        public static void Never()
        {
            double now = J.Now; var h = New((G("비밀 선물"), 4, 0), ("https://shop.example/", 4, 0), ("https://shop.example/a", 3, 0)); h.SetBar('w', "비밀 선물", true); Is(h.Get('w', "비밀 선물") == null && h.Find("비밀", 5, now).Count == 0, "뺀 말"); h.Learn(G("비밀 선물"), "", false, now + Day, Eng); Is(h.Get('w', "비밀 선물") == null, "다시 배우지 않음"); h.SetBar('s', "https://shop.example/a", true); Is(h.All.Count() == 0, "사이트 전체"); h.Learn("https://www.shop.example/b", "", true, now + Day, Eng); Is(h.All.Count() == 0, "www 도 같은 곳"); Eq(string.Join(",", h.Bars), "sshop.example,w비밀 선물", "목록");
            var mark = new Habit { Kind = 'b', Key = "https://m.example/x", Title = "표", OldN = 1, Old = 1, OldT = now }; Is(h.Find("표", 3, now, false, new[] { mark }).Count == 1, "북마크"); h.SetBar('u', mark.Key, true); Is(h.Find("표", 3, now, false, new[] { mark }).Count == 0, "북마크 하나만 뺌"); h.DropBar("w비밀 선물"); h.Learn(G("비밀 선물"), "", false, now + 2 * Day, Eng); Is(h.Get('w', "비밀 선물") != null, "풀면 다시 배움");
            h = new Habits { Words = false }; h.Learn(G("가"), "", false, now, Eng); h.Learn("https://a.example/", "", false, now, Eng); Is(h.All.Count() == 1, "말만 끔"); h.Sites = false; h.Learn("https://b.example/", "", true, now, Eng); Is(h.All.Count() == 1 && h.Top(5, now).Count == 0 && h.Best("a.", now) == null && h.Find("example", 5, now).Count == 0, "사이트도 끔: 보이지 않음");
        }
        static string Tmp() { string d = Path.Combine(Path.GetTempPath(), "cn-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(d); return d; }
        public static void File0()
        {
            string d = Tmp(), f = Path.Combine(d, "h.db"); try
            {
                double now = J.Now; using (var h = new History(f)) { h.Add(G("떡볶이 레시피"), "떡볶이 레시피 - 검색", true); h.Add("https://cook.example/a", "요리", false); h.Add("https://cook.example/b?id=3", "찌개", false); h.Add("https://cook.example/cb?token=zzz", "토큰", false); h.Add(G("4111 1111 1111 1111"), "", true); Is(h.Habits.Get('w', "떡볶이 레시피") != null && h.Habits.All.Count(x => x.Kind == 'w') == 1, "찾은 말을 배움, 카드 번호는 아님"); Eq(Keys(h.Habits.Find("찌개", 5, now)), "cook.example/b?id=3", "방문 기록의 페이지도 제목으로"); Is(h.Habits.Find("토큰", 5, now).Count == 0, "토큰이 든 주소는 추천하지 않음"); Is(h.Habits.Get('s', "https://cook.example/") != null, "아래 페이지에 가면 사이트도"); }
                using (var h = new History(f))
                {
                    Is(h.Habits.Get('w', "떡볶이 레시피")?.Typed == 1, "다시 켜도 남음"); long n = h.Count; h.Step("", "https://cook.example/a", "요리", "typed"); string kid = h.Step(h.LastStep("https://cook.example/a"), "https://cook.example/z", "다음", "link"); h.Add("https://cook.example/z", "다음", false); var l = new[] { h.Habits.Get('w', "떡볶이 레시피"), h.Habits.Get('s', "https://cook.example/a") }; var undo = h.Forget(l);
                    Is(h.Habits.Find("떡볶이", 5, now).Count == 0 && h.Habits.Find("요리", 5, now).Count == 0 && !h.Seen("https://cook.example/a") && !h.Seen(G("떡볶이 레시피")) && h.Seen("https://cook.example/b?id=3"), "지우면 추천과 기록에서 함께"); Eq(h.One(kid)?.P, "", "경로에서도 빠짐"); undo(); Is(h.Habits.Get('w', "떡볶이 레시피")?.Typed == 1 && h.Seen("https://cook.example/a") && h.Count == n + 1 && h.One(kid)?.P.Length > 0, "되돌리기"); using (var h2 = new History(f)) Is(h2.Habits.Get('s', "https://cook.example/a") != null && h2.Habits.Find("요리", 5, now).Count == 1, "되돌린 것이 파일에도"); h.Habits.SetBar('w', "막은 말", true);
                }
                using (var h = new History(f)) { Is(h.Habits.IsBarred('w', "막은 말"), "뺀 것도 다시 켜면 그대로"); var v = h.List("떡볶이", 1e15, 5)[0]; h.Remove(v.Id); Is(h.Habits.Get('w', "떡볶이 레시피") == null, "방문 기록에서 하나 지우면 배운 것도"); h.RemoveHost("cook.example"); Is(h.Habits.All.Count(x => x.Kind == 's') == 0, "사이트의 기록을 지우면 배운 것도"); }
            }
            finally { try { Directory.Delete(d, true); } catch { } }
        }
        public static void ClearRange()
        {
            string d = Tmp(), f = Path.Combine(d, "h.db"); try
            {
                double now = J.Now; using (var db = new Db(f)) { db.Exec("CREATE TABLE u(id INTEGER PRIMARY KEY,url TEXT UNIQUE NOT NULL,title TEXT,host TEXT,n INTEGER DEFAULT 0,typed INTEGER DEFAULT 0,last INTEGER)"); db.Exec("CREATE TABLE v(id INTEGER PRIMARY KEY,u INTEGER NOT NULL,t INTEGER NOT NULL)"); void Put(int id, string u, params double[] t) { db.Exec("INSERT INTO u VALUES(?,?,?,?,?,0,?)", id, u, "", "", t.Length, now - t[0]); foreach (var x in t) db.Exec("INSERT INTO v(u,t) VALUES(?,?)", id, now - x); } Put(1, G("어제 말"), Day * 1.5, Day * 3); Put(2, G("방금 말"), 600000); Put(3, "https://both.example/", 600000, Day * 2, Day * 5); }
                using (var h = new History(f)) { Is(h.Habits.Get('w', "어제 말")?.Count == 2 && h.Habits.Get('s', "https://both.example/")?.Count == 3, "있던 방문 기록에서 배움"); h.Clear(now - 3600000, 1e15); Is(h.Habits.Get('w', "방금 말") == null && h.Habits.Get('w', "어제 말")?.Count == 2 && h.Habits.Get('s', "https://both.example/")?.Count == 2, "지난 1시간만"); }
                using (var h = new History(f)) { Is(h.Habits.Get('w', "방금 말") == null && h.Habits.Get('s', "https://both.example/")?.Count == 2, "파일에도 지워짐"); h.Clear(1, now - Day * 4); Is(h.Habits.Get('s', "https://both.example/")?.Count == 1, "오래된 기록을 정리할 때도"); h.Clear(0, 1e15); Is(h.Habits.All.Count() == 0 && h.Habits.Find("example", 5, now).Count == 0, "전체"); } Is(!System.Text.Encoding.UTF8.GetString(File.ReadAllBytes(f)).Contains("어제 말"), "파일에 글자가 남지 않음");
            }
            finally { try { Directory.Delete(d, true); } catch { } }
        }
        public static void Typing()
        {
            Is(TypeBox.May('a', false, 3, 3) && TypeBox.May(' ', false, 3, 3), "보통 글자"); Is(!TypeBox.May('a', true, 3, 3), "조합 중에는 채우지 않음"); Is(!TypeBox.May('가', false, 1, 1) && !TypeBox.May('ㄱ', false, 1, 1), "조합이 끝나며 들어온 한글도"); Is(!TypeBox.May(8, false, 3, 3) && !TypeBox.May(22, false, 3, 3) && !TypeBox.May(127, false, 3, 3), "Backspace · 붙여넣기"); Is(!TypeBox.May('a', false, 2, 3), "가운데에 칠 때");
            using (var b = new TypeBox()) { var h = b.Handle; var hb = New(("https://www.naver.com/", 5, 0), (G("날씨 서울"), 4, 0)); b.Ask = s => hb.Best(s, J.Now); void Key(char c) => Send(h, 0x102, (IntPtr)c, (IntPtr)1);
                foreach (char c in "nav") Key(c); Eq(b.Text + "/" + b.Typed + "/" + b.SelectedText, "naver.com/nav/er.com", "이어 채움"); Key('e'); Eq(b.Text + "/" + b.Typed + "/" + b.SelectedText, "naver.com/nave/r.com", "이어 치면 줄어듦"); Is(b.Take?.Key == "https://www.naver.com/", "Enter 로 갈 곳"); Key((char)8); Eq(b.Text + "/" + (b.Take == null), "nave/True", "Backspace 로 사라짐"); Key((char)8); Eq(b.Text, "nav", "다시 채우지 않음"); Key('x'); Eq(b.Text, "navx", "맞는 것이 없음"); b.Text = "na"; Eq(b.Text + (b.Take == null), "naTrue", "앱이 넣은 글에는 채우지 않음");
                b.Text = ""; foreach (char c in "nav") Key(c); b.Drop(); Eq(b.Text, "nav", "채운 것 버리기"); b.Text = ""; Send(h, 0x10D, IntPtr.Zero, IntPtr.Zero); Key('n'); Eq(b.Text, "n", "조합 중"); Send(h, 0x10E, IntPtr.Zero, IntPtr.Zero); b.Text = "날씨"; b.SelectionStart = 2; Key(' '); Eq(b.Text + "/" + b.SelectedText, "날씨 서울/서울", "띄어 쓰면 이어 채움"); }
        }
        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "SendMessageW")] static extern IntPtr Send(IntPtr h, int m, IntPtr w, IntPtr l);
        public static void Speed()
        {
            var r = new Random(5); string[] a = "news shop cafe blog game map mail docs video music photo weather bank travel food".Split(' '), b = "날씨 뉴스 맛집 노래 영화 게임 지도 환율 버스 시간표 레시피 여행 숙소 번역".Split(' '); var h = new Habits { MaxWords = 6000, MaxSites = 6000 }; double now = J.Now; string N() => b[r.Next(b.Length)] + " " + b[r.Next(b.Length)] + " " + a[r.Next(a.Length)] + r.Next(99999);
            for (int i = 0; i < 5000; i++) { h.Learn(G(N()), "", false, now - r.NextDouble() * 60 * Day, Eng); h.Learn("https://" + a[r.Next(a.Length)] + r.Next(999999) + ".com/", N(), false, now - r.NextDouble() * 60 * Day, Eng); } Is(h.All.Count() > 9900, "만 개"); h.Warm(); foreach (var q in new[] { "n", "news", "날", "ㄴㅆ", "날씨 뉴스", "없는말이다" }) { h.Find(q, 9, now); h.Best(q, now); var w = System.Diagnostics.Stopwatch.StartNew(); for (int i = 0; i < 10; i++) { h.Find(q, 9, now); h.Best(q, now); } double ms = w.Elapsed.TotalMilliseconds / 10; Console.WriteLine("  " + q + ": " + ms.ToString("0.00") + " ms"); Is(ms < 25, "빠르기 " + q); }
            var s = new Habits { MaxWords = 100, MaxSites = 100 }; int gone = 0; s.Saved = (x, g) => { if (g) gone++; }; for (int i = 0; i < 500; i++) s.Learn("https://s" + i + ".example/", "", false, now - (500 - i) * 3600000.0, Eng); Is(s.All.Count() <= 106 && gone >= 394 && s.Get('s', "https://s499.example/") != null && s.Get('s', "https://s1.example/") == null, "정한 수를 넘지 않음");
        }
    }
}
