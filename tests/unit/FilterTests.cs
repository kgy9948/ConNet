using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using ConNet.Filter;
using static ConNet.Unit.T0;

namespace ConNet.Unit
{
    static class Psls
    {
        public static void Sites()
        {
            foreach (var t in new[] { "www.example.com=example.com", "example.com=example.com", "a.b.example.co.kr=example.co.kr", "news.naver.com=naver.com", "com=com", "co.kr=co.kr", "localhost=localhost", "10.0.0.1=10.0.0.1", "foo.github.io=foo.github.io", "a.foo.github.io=foo.github.io", "www.ck=www.ck", "x.www.ck=www.ck", "a.b.foo.ck=b.foo.ck", "x.city.kawasaki.jp=city.kawasaki.jp", "a.b.c.kawasaki.jp=b.c.kawasaki.jp", "bucket.s3.amazonaws.com=bucket.s3.amazonaws.com", "x.unknowntld=x.unknowntld", "a.x.unknowntld=x.unknowntld", "[::1]=[::1]" })
            { var p = t.Split('='); Eq(Psl.Site(p[0]), p[1], p[0]); }
        }
        public static void Input()
        {
            foreach (var t in new[] { "naver.com|https://naver.com", "example.com/a b|", "hello world|", "localhost:3000|http://localhost:3000", "127.0.0.1:8080/x|http://127.0.0.1:8080/x", "3.14|", "file.txt|", "readme.md|https://readme.md", "https://a.com/x|https://a.com/x", "javascript:alert(1)|", "me@site.com|", "now://settings|now://settings", "한글.한국|https://한글.한국", "a..b.com|", "1.2.3.999|", "myserver:8080|http://myserver:8080", "foo|", "what is c++?|", "github.com/x?y=1#z|https://github.com/x?y=1#z", "user:pw@evil.com|" })
            { var p = t.Split('|'); Eq(Urls.FromInput(p[0]) ?? "", p[1], p[0]); }
            foreach (var t in new[] { "ｅｓｐ８２６６|esp8266", "ｎａｖｅｒ．ｃｏｍ／ａ？ｂ＝１|naver.com/a?b=1", "ｅｓｐ　８２６６|esp 8266", "한글 그대로|한글 그대로", "abc|abc", "￦１，０００|￦1,000", "|" }) { var p = t.Split('|'); Eq(Urls.Half(p[0]), p[1], "반각 " + p[0]); }
            foreach (var t in new[] { "edge://settings/|now://settings", "edge://settings|now://settings", "EDGE://Settings/Privacy|now://privacy", "edge://settings/clearBrowserData|now://clear", "edge://settings/privacy/clearBrowsingData|now://clear", "edge://settings/content/camera|now://sites", "chrome://settings/content/location|now://sites", "edge://settings/languages|now://settings/page", "edge://settings/downloads|now://settings/dl", "edge://settings/appearance|now://look", "edge://settings/profiles/passwords|now://passwords", "edge://settings/defaultBrowser|now://settings/app", "edge://settings/nothing/like/this|now://settings", "edge://settings/?search=abc|now://settings",
                "edge://history/all|now://history", "chrome://downloads/|now://downloads", "edge://favorites|now://bookmarks", "chrome://bookmarks/?id=3|now://bookmarks", "edge://extensions/|now://extensions", "edge://apps|now://engine/apps", "edge://newtab/|now://start", "chrome://version|now://about", "edge://print|now://engine/print", "edge://inspect/#devices|now://dev", "edge://discards|now://tasks", "edge://net-export|now://engine/net-export", "edge://gpu/|now://engine/gpu", "edge://wallet/passwords|now://passwords", "whale://settings|now://settings", "edge://<b>x</b>|now://engine/bx",
                "about:settings|now://settings", "about:config|now://flags", "about:preferences|now://settings", "about:blank|", "about:srcdoc|", "about:me|", "about: x|", "opera:music|", "edge:x y|", "https://edge.com/|", "connet|", "", "microsoft-edge:https://example.com/a?b=1|https://example.com/a?b=1", "microsoft-edge:?launch=1&url=https%3A%2F%2Fexample.com%2F|https://example.com/", "microsoft-edge:|now://start", "microsoft-edge://settings/privacy|now://settings", "view-source:edge://settings|now://settings", "view-source:https://a.com|" }) { var p = t.Split('|'); Eq(Own.Of(p[0]) ?? "", p.Length > 1 ? p[1] : "", "엔진 주소 " + p[0]); }
            Eq(Urls.FromInput("connet://look"), "now://look", "connet 주소"); Eq(Urls.FromInput("edge://settings/privacy"), "now://privacy", "주소 칸"); Eq(Urls.Pretty("now://look"), "connet://look", "보이는 이름"); Eq(Own.Inner("now://settings") && Own.Inner("connet://x") && Own.Inner("edge://gpu") && !Own.Inner("https://a.com") && !Own.Inner("about:blank"), true, "페이지가 못 여는 것"); Eq(ConNet.Web.Langs("ko, en-US;ja --x \"y\""), "ko,en-US,ja", "언어 차례");
            // 앱 안의 업데이트: 지금 설치된 범위와 폴더 그대로 (설치는 하지 않고 넘길 말만 봄)
            string td = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "cn-upd-" + Guid.NewGuid().ToString("N").Substring(0, 8), "My Apps", "ConNet"); System.IO.Directory.CreateDirectory(td); string te = System.IO.Path.Combine(td, "ConNet.exe"), dat = System.IO.Path.Combine(td, "uninstall.dat"); try
            {
                System.IO.File.WriteAllText(dat, "name=ConNet\r\nversion=0.9.13\r\nscope=all\r\n"); Eq(NowKit.Updater.SetupArgs(te, true), "/S /allusers \"/D=" + td + "\" /run", "모두를 위해 고른 폴더에 설치됨"); Eq(NowKit.Updater.SetupArgs(te, false), "/S /allusers \"/D=" + td + "\"", "다시 켜지 않음");
                System.IO.File.WriteAllText(dat, "name=ConNet\r\nscope=me\r\n"); Eq(NowKit.Updater.SetupArgs(te, true), "/S /me \"/D=" + td + "\" /run", "나만 쓰게 설치됨"); System.IO.File.Delete(dat); Eq(NowKit.Updater.SetupArgs(te, true), "/S /me /run", "설치 기록이 없으면 폴더를 넘기지 않음");
            }
            finally { try { System.IO.Directory.Delete(System.IO.Path.GetDirectoryName(System.IO.Path.GetDirectoryName(td)), true); } catch { } }
            Eq(Urls.Half(null) == null, true, "null"); Eq(ConNet.Half.Clear(8), 0, "영어 전각"); Eq(ConNet.Half.Clear(9), 1, "한글 전각: 한글은 그대로"); Eq(ConNet.Half.Clear(0x101), 0x101, "끌 것이 없음");
        }
        public static void Clean()
        {
            Eq(Urls.Clean("https://a.com/x?utm_source=a&id=3&fbclid=zz#h"), "https://a.com/x?id=3#h", "clean"); Eq(Urls.Clean("https://a.com/?gclid=1"), "https://a.com/", "all gone"); Eq(Urls.Clean("https://a.com/?q=utm_source"), "https://a.com/?q=utm_source", "value kept");
            foreach (var half in new[] { "http://", "https://", "ftp://@", "http:///x", "a://" }) { Urls.Pretty(half); Urls.Host(half); Urls.HostSpan(half, out _, out _); } Eq(Urls.Pretty("http://"), "http://", "치다 만 주소"); Eq(Urls.Pretty("https://ko.wikipedia.org/wiki/%ED%95%9C%EA%B5%AD"), "ko.wikipedia.org/wiki/한국", "pretty"); Eq(Urls.Pretty("https://xn--pple-43d.com/"), "xn--pple-43d.com", "mixed script kept as punycode"); Eq(Urls.Pretty("https://a.com/%2F%20%E2%80%AE"), "a.com/%2F%20%E2%80%AE".Replace("%2F", "/"), "bidi stays escaped");
            Eq(Urls.Host("https://user:pw@Example.COM:8443/x@y"), "example.com", "host"); Eq(Urls.Origin("https://u@Ex.com:1/x"), "https://ex.com:1", "origin"); Is(Urls.IsLocal("192.168.0.3") && Urls.IsLocal("nas") && !Urls.IsLocal("8.8.8.8") && !Urls.IsLocal("a.com"), "local");
        }
    }

    static class Filters
    {
        public static void LastGoodList()
        {
            string dir = Path.Combine(Path.GetTempPath(), "cn-" + Guid.NewGuid().ToString("N")); Paths.Override(dir);
            try
            {
                var x = ListStore.Builtin[0]; string good = "! Title\n||old.example^\n", next = "! Title\n||new.example^\n"; T0.Is(ListStore.Read(x) == null, "없는 목록"); Paths.Write(x.File, good); Paths.Write(x.File, next); T0.Eq(ListStore.Read(x), next, "새 목록"); T0.Is(ListStore.HasPrev(x.Id), "앞의 것이 남음");
                File.WriteAllText(x.File, new string('\0', 500)); T0.Eq(ListStore.Read(x), good, "0 으로 채워진 파일이면 앞의 것"); T0.Eq(File.ReadAllText(x.File), good, "파일도 되돌림");
                File.WriteAllText(x.File, "<html>login</html>"); T0.Eq(ListStore.Read(x), good, "다른 것이 들어 있으면 앞의 것"); File.Delete(x.File); T0.Eq(ListStore.Read(x), good, "파일이 사라져도 앞의 것");
                Paths.Write(x.File, next); T0.Is(ListStore.Back(x.Id) && File.ReadAllText(x.File) == good && File.ReadAllText(x.File + ".bak") == next, "손으로 되돌리기"); T0.Is(ListStore.Current.NetRules == 1, "되돌린 목록으로 엮음");
                string big = string.Join("\n", Enumerable.Range(0, 1000).Select(i => "||a" + i + ".example^")); T0.Is(ListStore.Shrunk(big, good) && !ListStore.Shrunk(good, "! x\n") && !ListStore.Shrunk(big, big.Substring(0, big.Length * 2 / 3)), "갑자기 줄어든 목록");
            }
            finally { try { Directory.Delete(dir, true); } catch { } }
        }
        static Engine E(params string[] l) => Engine.Compile(new[] { new ListText { Id = "t", Text = string.Join("\n", l) } });
        static bool B(Engine e, string url, string src = "site.com", RType t = RType.Script) { var q = new Req(); return q.Set(url, src, t) && e.Check(q).Block; }
        public static void Basics()
        {
            var e = E("||ads.com^", "@@||ads.com/ok^", "/banner/*/img^", "|https://start.", ".swf|", "||ex.com/ad*.js$script,domain=a.com|~b.a.com", "&adid=$image", "||tp.com^$third-party", "||only.com^$1p", "bad.host.net", "0.0.0.0 hosts.file.org", "||nodoc.com^$script,image", "||imp.com^$important", "@@||imp.com^", "/^https:\\/\\/rx\\d+\\.com\\//", "||caps.com/AdS$match-case", "$xhr,domain=xhr.com,3p", "||deny.com^$denyallow=ok.deny.com", "*$script,domain=dx.com,denyallow=good.com", "||ent.com^$domain=google.*", "||onlypop.com^$popup", "||bf.com^", "||bf.com^$badfilter", "||한글.com^", "foo^$other");
            Is(B(e, "https://ads.com/x"), "host"); Is(B(e, "https://a.b.ads.com/x"), "subhost"); Is(!B(e, "https://notads.com/x"), "not suffix"); Is(!B(e, "https://ads.com.kr/x"), "other tld"); Is(!B(e, "https://ads.com/ok/x"), "exception"); Is(!B(e, "https://z.com/?u=ads.com"), "host only in host");
            Is(B(e, "https://z.com/banner/foo/img"), "wildcard + sep at end"); Is(B(e, "https://z.com/banner/foo/bar/img?x"), "wildcard long"); Is(!B(e, "https://z.com/banner/img"), "wildcard no"); Is(B(e, "https://start.me/"), "left anchor"); Is(B(e, "https://z.com/a.swf"), "right anchor"); Is(!B(e, "https://z.com/a.swf?x"), "right anchor no");
            Is(B(e, "https://ex.com/adfoo.js", "a.com"), "domain opt"); Is(B(e, "https://ex.com/adfoo.js", "x.a.com"), "domain opt sub"); Is(!B(e, "https://ex.com/adfoo.js", "b.a.com"), "domain excluded"); Is(!B(e, "https://ex.com/adfoo.js", "c.com"), "domain other"); Is(!B(e, "https://ex.com/adfoo.js", "a.com", RType.Image), "type");
            Is(B(e, "https://z.com/x?b=1&adid=3", "s.com", RType.Image), "query"); Is(B(e, "https://tp.com/", "x.com") && !B(e, "https://tp.com/", "www.tp.com"), "third party"); Is(B(e, "https://a.only.com/", "only.com") && !B(e, "https://only.com/", "x.com"), "first party");
            Is(B(e, "https://bad.host.net/") && B(e, "https://bad.host.net/", "", RType.Document) && B(e, "https://hosts.file.org/x"), "hosts lines"); Is(!B(e, "https://ads.com/", "", RType.Document), "plain rule does not block pages"); Is(B(e, "https://nodoc.com/x") && !B(e, "https://nodoc.com/x", "s.com", RType.Xhr), "types");
            Is(B(e, "https://imp.com/x"), "important beats exception"); Is(B(e, "https://rx12.com/a") && !B(e, "https://rx.com/a"), "regex"); Is(B(e, "https://caps.com/AdS") && !B(e, "https://caps.com/ads"), "match-case");
            Is(B(e, "https://q.com/", "xhr.com", RType.Xhr) && !B(e, "https://q.com/", "xhr.com", RType.Script), "no pattern + domain"); Is(B(e, "https://deny.com/") && !B(e, "https://ok.deny.com/"), "denyallow"); Is(B(e, "https://zz.com/a.js", "dx.com") && !B(e, "https://good.com/a.js", "dx.com"), "denyallow 2");
            Is(B(e, "https://ent.com/", "www.google.co.kr") && B(e, "https://ent.com/", "google.de") && !B(e, "https://ent.com/", "notgoogle.de"), "entity"); Is(B(e, "https://onlypop.com/", "a.com", RType.Popup) && !B(e, "https://onlypop.com/", "a.com"), "popup"); Is(!B(e, "https://bf.com/"), "badfilter"); Is(B(e, "https://xn--bj0bj06e.com/"), "idn");
            Is(B(e, "https://z.com/foo", "a.com", RType.Other) && B(e, "https://z.com/foo?1", "a.com", RType.Other) && !B(e, "https://z.com/food", "a.com", RType.Other), "sep at end");
        }
        public static void Extras()
        {
            var e = E("||r.com/a.js$script,redirect=noopjs", "||s.com^", "||s.com/x.js$script,redirect-rule=google-ima.js:5", "*$removeparam=gclid", "||p.com^$removeparam=/^trk/", "@@||np.com^$removeparam", "@@||g.com^$ghide", "@@||all.com^$document", "@@||eh.com^$elemhide", "!#if env_mobile", "||mob.com^", "!#else", "||desk.com^", "!#endif", "!#if !(env_firefox || env_safari) && ext_ublock", "||cond.com^", "!#endif", "||unk.com^$frobnicate");
            var q = new Req(); q.Set("https://r.com/a.js", "z.com", RType.Script); Eq(e.Check(q).Redirect, "noopjs", "redirect"); q.Set("https://s.com/x.js", "z.com", RType.Script); Eq(e.Check(q).Redirect, "google-ima.js", "redirect-rule"); q.Set("https://s.com/y.js", "z.com", RType.Script); Is(e.Check(q).Block && e.Check(q).Redirect == null, "no redirect");
            q.Set("https://p.com/?gclid=1&trk_a=3", "p.com", RType.Document); var p = e.Params(q); Is(p != null && p.Contains("gclid") && p.Contains("/^trk/"), "removeparam"); q.Set("https://np.com/?gclid=1", "np.com", RType.Document); Is(e.Params(q) == null, "removeparam exception");
            q.Set("https://g.com/", "g.com", RType.Document); Eq(e.PageFlags(q), 2, "ghide"); q.Set("https://all.com/", "all.com", RType.Document); Eq(e.PageFlags(q), 8, "document allow"); q.Set("https://eh.com/", "eh.com", RType.Document); Eq(e.PageFlags(q), 1, "ehide");
            var x = E("/^https:\\/\\/toon[0-9]+\\.com\\/bann\\/(a|b)c?\\//", "/foo|bar/", "/\\/x{2}yy\\/zz?\\//$to=t.com", "*%2Fcamp%2F*$image"); Is(B(x, "https://toon12.com/bann/ac/") && B(x, "https://q.com/bar") && B(x, "https://t.com/xxyy/z/") && !B(x, "https://u.com/xxyy/z/") && B(x, "https://q.com/%2Fcamp%2Fz", "a.com", RType.Image), "regex tokens, to= index"); Eq(x.Block.Loose.Length, 1, "one loose");
            Is(!B(e, "https://mob.com/") && B(e, "https://desk.com/") && B(e, "https://cond.com/") && !B(e, "https://unk.com/"), "if/else, unknown option dropped");
        }
        public static void Cosmetic()
        {
            var e = E("##.ad-box", "###top-ad", "##.ad-x > div", "##a[href^=\"https://ad.\"]", "ex.com##.mine", "ex.com,~sub.ex.com##.two", "ex.com#@#.ad-box", "#@#.gone", "##.gone", "ex.com##.p:has-text(광고)", "ex.com##.s:style(color: red)", "ex.com##.x:style(background: url(//a))", "ex.com##+js(set, foo.bar, false)", "ex.com##+js(unknown-thing, 1)", "google.*##.ent", "ex.com#$#.adg { margin: 0 }", "a.com#%#//scriptlet('abort-on-property-read', 'x')", "~no.com##.neg", "js.com#@#+js()", "js.com##+js(noeval)", "bad.com##.a{}body", "ex.com##^script");
            var g = new List<string>(); e.Generic(new[] { ".ad-box", "#top-ad", ".ad-x", ".gone", ".neg", ".zz" }, null, g); g.Sort(StringComparer.Ordinal); Eq(string.Join("|", g), "#top-ad|.ad-box|.ad-x > div|.neg", "generic"); var c = new List<string>(); e.GenericComplex(null, c); Eq(string.Join("|", c), "a[href^=\"https://ad.\"]", "complex");
            var h = e.ForHost("www.ex.com"); h.Hide.Sort(); Eq(string.Join("|", h.Hide), ".mine|.two", "host"); Is(h.Except.Contains(".ad-box"), "exception"); Eq(string.Join("|", h.Proc), ".p:has-text(광고)", "procedural"); h.Style.Sort(StringComparer.Ordinal); Eq(string.Join("|", h.Style), ".adg\tmargin: 0|.s\tcolor: red", "style (no url)"); Eq(string.Join("|", h.Scriptlets), "set, foo.bar, false", "scriptlet");
            Eq(string.Join("|", e.ForHost("sub.ex.com").Hide), ".mine", "~sub"); Eq(string.Join("|", e.ForHost("www.google.co.kr").Hide), ".ent", "entity"); Is(e.ForHost("no.com").Except.Contains(".neg"), "~no.com"); Eq(string.Join("|", e.ForHost("a.com").Scriptlets), "abort-on-property-read, x", "adguard"); Eq(e.ForHost("js.com").Scriptlets.Count, 0, "all scriptlets off"); Eq(e.ForHost("bad.com").Hide.Count, 0, "css escape dropped");
            Eq(string.Join("|", Scriptlets.Args("acs, a\\,b, 'q, r', /x\\,y/, ")), "acs|a,b|q, r|/x,y/", "args");
        }
        public static void Snapshot()
        {
            var e = E("||ads.com^", "x.com##.a", "/track/*$image,domain=a.com"); string p = Path.GetTempFileName(); e.Save(p, "k1"); Is(Engine.Load(p, "k2") == null, "other key"); var f = Engine.Load(p, "k1"); Is(f != null && B(f, "https://ads.com/") && f.ForHost("x.com").Hide.Count == 1 && B(f, "https://z.com/track/1", "a.com", RType.Image), "roundtrip");
            var b = File.ReadAllBytes(p); File.WriteAllBytes(p, b.Take(b.Length - 9).ToArray()); Is(Engine.Load(p, "k1") == null, "truncated"); File.Delete(p);
        }
        /// <summary>실제 목록으로: 엮는 시간 · 저장본 여는 시간 · 요청 하나를 판단하는 시간</summary>
        public static void RealLists()
        {
            if (Lists == null) { Console.WriteLine("  (--lists 없음, 건너뜀)"); return; }
            var ls = new[] { "easylist", "easyprivacy", "listkr", "ubo", "ubo-privacy", "ubo-badware", "ubo-unbreak", "cookie" }.Select(n => new ListText { Id = n, Text = File.ReadAllText(Path.Combine(Lists, n + ".txt")), Trusted = n.StartsWith("ubo") }).ToList();
            var w = Stopwatch.StartNew(); var e = Engine.Compile(ls); long tc = w.ElapsedMilliseconds; string p = Path.GetTempFileName(); e.Save(p, "k"); long size = new FileInfo(p).Length;
            long tl = 0; Engine f = null; for (int i = 0; i < 5; i++) { w.Restart(); f = Engine.Load(p, "k"); tl = w.ElapsedMilliseconds; }
            Console.WriteLine($"  rules net={e.NetRules} cosmetic={e.CosRules} compile={tc}ms snapshot={size / 1024}KB load={tl}ms  loose: block={e.Block.Loose.Length} allow={e.Allow.Loose.Length} important={e.Important.Loose.Length} redir={e.Redir.Loose.Length} param={e.Param.Loose.Length}");
            if (Environment.GetEnvironmentVariable("LOOSE") != null) foreach (int r in e.Block.Loose) { var src = e.RuleSource(r, out int ln0); Console.WriteLine("L " + ls.First(x => x.Id == src).Text.Split('\n')[ln0 - 1].Trim()); }
            var urls = new[] { "https://www.google-analytics.com/analytics.js|naver.com|4", "https://securepubads.g.doubleclick.net/tag/js/gpt.js|nytimes.com|4", "https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js|blog.com|4", "https://s.pstatic.net/static/www/mobile/edit/2016/0705/mobile_212852414260.png|www.naver.com|16", "https://ssl.pstatic.net/tveta/libs/glad/prod/gfp-core.js|www.naver.com|4", "https://www.youtube.com/s/player/12ab/player_ias.vflset/ko_KR/base.js|www.youtube.com|4", "https://i.ytimg.com/vi/abcdefghijk/hqdefault.jpg?sqp=-oaymwEcCOADEI4CSFXyq4qpAw4IARUAAIhCGAFwAcABBg==&rs=AOn4CLD|www.youtube.com|16", "https://cdn.jsdelivr.net/npm/vue@3/dist/vue.global.prod.js|example.com|4", "https://connect.facebook.net/en_US/fbevents.js|shop.com|4", "https://upload.wikimedia.org/wikipedia/commons/thumb/a/a9/Example.jpg/440px-Example.jpg|ko.wikipedia.org|16", "https://api.github.com/repos/x/y/issues?page=2&per_page=30|github.com|128", "https://t1.daumcdn.net/kas/static/ba.min.js|blog.tistory.com|4" };
            var q = new Req(); int n = 0, bl = 0; w.Restart(); const int R = 20000; double worst = 0;
            for (int r = 0; r < R; r++) foreach (var u in urls) { }
            var parts = urls.Select(u => u.Split('|')).ToArray(); w.Restart();
            for (int r = 0; r < R; r++) foreach (var u in parts) { q.Set(u[0], u[1], (RType)int.Parse(u[2])); if (f.Check(q).Block) bl++; n++; }
            double us = w.Elapsed.TotalMilliseconds * 1000 / n; Console.WriteLine($"  {us:0.00} us per request ({n} checks, {bl * 100 / n}% blocked)"); Is(us < 50, "under 50 us");
            foreach (var u in parts) { q.Set(u[0], u[1], (RType)int.Parse(u[2])); w.Restart(); Hit h = default; for (int i = 0; i < 2000; i++) h = f.Check(q); double t = w.Elapsed.TotalMilliseconds / 2; worst = Math.Max(worst, t); string by = h.Rule >= 0 ? f.RuleSource(h.Rule, out int ln) + ":" + ln + " " + ls.First(x => x.Id == f.RuleSource(h.Rule, out _)).Text.Split('\n').ElementAtOrDefault(ln - 1)?.Trim() : ""; Console.WriteLine($"    {(h.Block ? "BLOCK" : "ok   ")} {t:0.0}us {u[0].Substring(0, Math.Min(70, u[0].Length))}  {by} {h.Redirect}"); }
            w.Restart(); for (int i = 0; i < 200; i++) f.ForHost("www.naver.com"); Console.WriteLine($"  host cosmetics {w.Elapsed.TotalMilliseconds * 1000 / 200:0} us: hide={f.ForHost("www.naver.com").Hide.Count} js={f.ForHost("www.youtube.com").Scriptlets.Count}");
            long m0 = GC.GetTotalMemory(true); var g2 = Engine.Load(p, "k"); long m1 = GC.GetTotalMemory(true); Console.WriteLine($"  memory {(m1 - m0) / 1024} KB"); GC.KeepAlive(g2); File.Delete(p);
            Is(B(f, "https://www.google-analytics.com/analytics.js", "x.com") && !B(f, "https://www.youtube.com/s/player/12ab/player_ias.vflset/ko_KR/base.js", "www.youtube.com"), "sane results");
        }
    }
}
