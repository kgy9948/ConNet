// 설정 한곳 정의: 열쇠 · 종류 · 기본값 · 허용 범위. 설정 페이지 · CLI · 동기화는 여기 있는 것만 바꿀 수 있음
using System;
using System.Collections.Generic;
using System.Linq;
using NowKit;

namespace ConNet
{
    public sealed class OptDef { public string Key; public char Kind; public object Def; public string[] Pick; public double Min, Max; public bool Sync = true, Restart; }

    public static class Opts
    {
        public static readonly Dictionary<string, OptDef> All = new Dictionary<string, OptDef>();
        public static event Action<string> Changed;
        static void B(string k, bool d, bool sync = true, bool restart = false) => All[k] = new OptDef { Key = k, Kind = 'b', Def = d, Sync = sync, Restart = restart };
        static void N(string k, double d, double min, double max, bool sync = true) => All[k] = new OptDef { Key = k, Kind = 'n', Def = d, Min = min, Max = max, Sync = sync };
        static void P(string k, string d, string pick, bool sync = true, bool restart = false) => All[k] = new OptDef { Key = k, Kind = 'p', Def = d, Pick = pick.Split(' '), Sync = sync, Restart = restart };
        static void T(string k, string d = "", bool sync = true, bool restart = false) => All[k] = new OptDef { Key = k, Kind = 's', Def = d, Sync = sync, Restart = restart };
        static Opts()
        {
            // 시작 · 탭
            P("start.mode", "session", "session start pages"); T("start.pages"); P("newtab.where", "end", "end next"); B("tab.closelast", true); P("tab.after", "parent", "parent right left recent"); B("tab.preview", true); B("confirm.closemany", true); B("tab.wheel", true);
            T("home.url"); B("home.show", true);
            // 모양
            P("style", "normal", "normal connet", false); B("style.picked", false, false); P("dock.pos", "bottom", "bottom top left right"); B("dock.hide", false); N("dock.width", 232, 180, 420, false); B("dock.mem", true); T("dock.btns", "back forward reload home"); P("over.view", "cards", "cards list"); P("touch.mode", "auto", "auto on off"); B("touch.edge", true); B("touch.pinch", true); T("touch.tap2", "undo"); T("touch.tap3", "address"); P("engine.host", "visual", "visual window", false); B("ime.watch", true, false);
            P("theme", "auto", "auto light dark lightplus darkplus claude-light claude-dark custom"); P("theme.light", "light", "light lightplus claude-light"); P("theme.dark", "dark", "dark darkplus claude-dark"); T("palette.light"); T("palette.dark"); T("skin.custom"); P("lang", "auto", "auto ko en"); B("boot.anim", true);
            P("tabs.pos", "top", "top left right"); B("tabs.tree", true); N("tabs.width", 230, 48, 520, false); B("tabs.narrow", false); P("density", "auto", "auto compact normal roomy"); P("bookbar", "start", "always start never"); P("toolbar.pos", "top", "top bottom"); T("toolbar.left", "back forward reload home"); T("toolbar.right", "shield star downloads side menu"); P("side.pos", "right", "left right"); T("side.items", "bookmarks history downloads notes board tasks"); N("side.width", 340, 240, 900, false); N("ui.scale", 100, 80, 200, false); B("status.bubble", true); B("url.full", false); P("page.scheme", "auto", "auto light dark"); B("page.forcedark", false);
            T("newtab.bg"); B("newtab.dial", true); B("newtab.recent", true); B("newtab.open", true); B("newtab.stats", true); N("newtab.cols", 6, 3, 10); T("menu.hide");
            // 검색
            T("search.engine", "google"); T("search.engines"); B("search.suggest", false); B("suggest.history", true); B("suggest.marks", true); B("suggest.tabs", true); B("learn.words", true); B("learn.sites", true);
            // 방패
            B("shield.on", true); P("shield.ads", "std", "off std strict"); B("shield.cosmetic", true); B("shield.scriptlets", true); P("cookies", "third", "all third none"); P("fp", "off", "off std strict"); P("https", "try", "off try only"); B("clean.url", true); B("gpc", false); P("webrtc", "public", "default public proxy", true, true); B("popup.block", true); P("autoplay", "sound", "allow sound block", true, true); B("smartscreen", true); P("referrer", "default", "default origin"); T("lists.on"); T("lists.custom"); B("lists.auto", true, false); T("filters.mine"); B("cookiebanner", false);
            B("yt.on", true); P("yt.level", "std", "weak std strong"); foreach (var k in new[] { "video", "overlay", "feed", "premium", "still", "notice" }) B("yt." + k, true); B("yt.shelf", false); B("yt.sb", false); T("yt.sbcats", "sponsor selfpromo interaction"); T("yt.allow", "{}"); B("yt.guest", false); B("yt.force", true); N("yt.wait", 8, 3, 60); N("yt.mode", 0, 0, 9, false); T("yt.front");
            B("js.on", true); P("perm.default", "ask", "ask block");
            // 개인 정보
            N("history.days", 90, 0, 3650); B("history.on", true); T("clear.exit"); B("passwords", true); P("pw.check", "5min", "always 5min off", false); B("autofill", true); P("translate.service", "none", "none papago google deepl");
            // 내려받기
            T("dl.dir", "", false); B("dl.ask", false); B("dl.warnexe", true); B("dl.openfolder", false); B("dl.panel", true);
            // 성능
            N("ram.soft", 0, 0, 65536, false); N("ram.hard", 0, 0, 65536, false); N("cpu.cap", 0, 0, 100, false); N("net.down", 0, 0, 10000000, false); N("net.up", 0, 0, 10000000, false); B("sleep.on", true); N("sleep.min", 10, 1, 1440); N("discard.min", 120, 5, 10080); T("sleep.never"); B("lazy.restore", true); B("eco.bg", true); B("preload", false, true, true); P("battery", "auto", "auto on off", false); N("battery.below", 30, 5, 100, false);
            N("follow.every", 60, 0, 10080); B("follow.tell", true); B("path.on", true); B("path.words", false);
            N("gone.min", 10, 0, 1440); B("gone.leave", false); B("snd.duck", false); N("snd.ducklevel", 20, 0, 90);
            B("now.on", true); B("now.lan", false); T("now.list", "[]", false); T("now.trust", "{}", false); B("pip.button", true); B("pip.auto", false); B("pip.game", true); N("pip.opacity", 100, 20, 100, false); T("pip.place", "{}", false);
            P("game", "auto", "auto on off", false); B("game.mute", false, false); N("game.cpu", 15, 1, 100, false); N("game.ram", 800, 200, 16384, false); B("game.keepaudio", true, false); B("gpu", true, false, true);
            // 조작
            T("keys"); B("gesture.on", true); B("gesture.rocker", true); T("gestures"); B("zoom.site", true); T("page.langs", "", true, true); N("zoom.def", 100, 25, 500); B("scroll.smooth", true, true, true);
            // 개발 · 실험
            T("flags", "", false, true); T("args", "", false, true); B("dev.menu", true); T("ua"); T("dev.rules", "", false); B("labs.on", false, false); P("net.dns", "off", "off cloudflare google quad9 adguard controld cloudflare-family own", false); T("net.dnsown", "", false); B("net.way", false, false); T("net.direct", "", false); T("proxy", "", false, true);
            // 동기화
            B("sync.on", false, false); N("sync.port", 0, 0, 65535, false); T("sync.name", "", false); B("sync.marks", true, false); B("sync.tabs", true, false); B("sync.opts", true, false); T("sync.last", "", false);
            B("firstrun.done", false, false); B("update.auto", true, false); B("update.install", true, false); B("update.relaunch", true, false); T("seen.version", "", false);
        }
        public static object Get(string k) { if (!All.TryGetValue(k, out var d)) return null; var v = Kit.GetRaw(k); return v != null && Fits(d, v) ? v : d.Def; }
        static bool Fits(OptDef d, object v) { switch (d.Kind) { case 'b': return v is bool; case 'n': return v is double n && !double.IsNaN(n) && n >= d.Min && n <= d.Max; case 'p': return v is string s && Array.IndexOf(d.Pick, s) >= 0; default: return v is string t && t.Length < 400000; } }
        public static bool On(string k) => (bool)Get(k);
        public static double Num(string k) => Convert.ToDouble(Get(k));
        public static int Int(string k) => (int)Num(k);
        public static string Str(string k) => (string)Get(k);
        /// <summary>값 바꾸기. 모르는 열쇠 · 맞지 않는 값이면 false</summary>
        public static bool Set(string k, object v)
        {
            if (v is int i) v = (double)i; if (!All.TryGetValue(k, out var d) || !Fits(d, v)) return false;
            if (Equals(Get(k), v) && Kit.GetRaw(k) != null) return true;
            Kit.Set(k, Equals(v, d.Def) ? null : v); Changed?.Invoke(k); return true;
        }
        public static void Reset(string k) { if (All.ContainsKey(k)) { Kit.Set(k, null); Changed?.Invoke(k); } }
        // ── 모두 처음 값으로: 되돌리기 전의 설정을 사본으로 남김 ──
        /// <summary>함께 되돌리지 않는 것: 화면 방식 · 언어 · 비밀번호 확인(약해지지 않게) · 이 기기의 연결과 업데이트 상태</summary>
        static readonly HashSet<string> Stay = new HashSet<string> { "firstrun.done", "style", "style.picked", "lang", "pw.check", "seen.version", "now.list", "now.trust", "pip.place", "sync.on", "sync.port", "sync.name", "sync.last", "update.auto", "update.install", "update.relaunch" };
        static string CopyDir => System.IO.Path.Combine(Paths.Data, "settings-copies"); static IEnumerable<string> Mine => All.Keys.Where(k => !Stay.Contains(k) && Kit.GetRaw(k) != null);
        public static int Touched => Mine.Count();
        static bool Copy() { var l = Mine.ToList(); if (l.Count == 0) return true; Paths.Dir(CopyDir); string id = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"); if (!Paths.Write(System.IO.Path.Combine(CopyDir, id + ".json"), MiniJson.Write(MiniJson.O("at", J.Now, "v", l.ToDictionary(k => k, k => Kit.GetRaw(k)))))) return false; foreach (var f in System.IO.Directory.GetFiles(CopyDir, "*.json").OrderByDescending(x => x).Skip(10)) try { System.IO.File.Delete(f); } catch { } return true; }
        public static List<(string id, double at, int n)> Copies() { var r = new List<(string, double, int)>(); try { foreach (var f in System.IO.Directory.GetFiles(CopyDir, "*.json").OrderByDescending(x => x)) { var d = Paths.ReadJson(f); if (d.O("v").Count > 0) r.Add((System.IO.Path.GetFileNameWithoutExtension(f), d.N("at"), d.O("v").Count)); } } catch { } return r; }
        /// <summary>바꾼 설정을 모두 처음 값으로. 사본을 남기지 못하면 아무것도 바꾸지 않음 (-1)</summary>
        public static int ResetAll() { if (!Copy()) return -1; var l = Mine.ToList(); foreach (var k in l) Reset(k); return l.Count; }
        /// <summary>사본의 설정으로. 지금 설정도 먼저 사본으로 남김</summary>
        public static bool Back(string id) { if (Copies().All(c => c.id != id)) return false; var v = Paths.ReadJson(System.IO.Path.Combine(CopyDir, id + ".json")).O("v"); if (!Copy()) return false; foreach (var k in Mine.Concat(v.Keys).Distinct().ToList()) { if (Stay.Contains(k)) continue; if (v.TryGetValue(k, out var x)) Set(k, x); else Reset(k); } return true; }
        /// <summary>글로 받은 값 (CLI)</summary>
        public static bool SetText(string k, string s) { if (!All.TryGetValue(k, out var d)) return false; switch (d.Kind) { case 'b': return s == "on" || s == "true" || s == "1" ? Set(k, true) : (s == "off" || s == "false" || s == "0") && Set(k, false); case 'n': return double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out double n) && Set(k, n); default: return Set(k, s); } }
        public static List<object> Obj(string k) { try { return MiniJson.Arr(MiniJson.Parse(Str(k))) ?? new List<object>(); } catch { return new List<object>(); } }
        public static List<string> Words(string k) => Str(k).Split(new[] { ' ', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries).ToList();
    }

    /// <summary>검색 엔진 (낱말을 앞에 쓰면 그 엔진으로: "n 날씨")</summary>
    public sealed class Search
    {
        public string Id, Name, Word, Url; public bool Builtin;
        static readonly Search[] Base =
        {
            new Search { Id = "google", Name = "Google", Word = "g", Url = "https://www.google.com/search?q=%s" }, new Search { Id = "naver", Name = "네이버", Word = "n", Url = "https://search.naver.com/search.naver?query=%s" }, new Search { Id = "daum", Name = "다음 (Daum)", Word = "d", Url = "https://search.daum.net/search?q=%s" },
            new Search { Id = "bing", Name = "Bing", Word = "b", Url = "https://www.bing.com/search?q=%s" }, new Search { Id = "duck", Name = "DuckDuckGo", Word = "dd", Url = "https://duckduckgo.com/?q=%s" }, new Search { Id = "brave", Name = "Brave Search", Word = "br", Url = "https://search.brave.com/search?q=%s" }, new Search { Id = "startpage", Name = "Startpage", Word = "s", Url = "https://www.startpage.com/do/search?q=%s" }, new Search { Id = "ecosia", Name = "Ecosia", Word = "e", Url = "https://www.ecosia.org/search?q=%s" },
            new Search { Id = "wiki", Name = "위키백과", Word = "w", Url = "https://ko.wikipedia.org/w/index.php?search=%s" }, new Search { Id = "youtube", Name = "YouTube", Word = "yt", Url = "https://www.youtube.com/results?search_query=%s" }, new Search { Id = "github", Name = "GitHub", Word = "gh", Url = "https://github.com/search?q=%s" }, new Search { Id = "maps", Name = "네이버 지도", Word = "map", Url = "https://map.naver.com/p/search/%s" }
        };
        public static List<Search> All()
        {
            var l = Base.Select(b => new Search { Id = b.Id, Name = I18n.T(b.Name), Word = b.Word, Url = b.Url, Builtin = true }).ToList();
            foreach (var o in Opts.Obj("search.engines").OfType<Dictionary<string, object>>()) { string id = o.S("id"), u = o.S("url"); if (id.Length == 0) continue; var x = l.FirstOrDefault(e => e.Id == id); if (o.B("off")) { if (x != null) l.Remove(x); continue; } if (x == null) { if (!Good(u)) continue; l.Add(x = new Search { Id = id }); } if (o.S("name").Length > 0) x.Name = o.S("name"); if (Good(u)) x.Url = u; if (o.ContainsKey("word")) x.Word = o.S("word"); }
            return l;
        }
        public static bool Good(string u) => ConNet.Filter.Urls.IsWeb(u) && u.Contains("%s") && !ConNet.Filter.Urls.Host(u).Contains("%s");
        public static Search Default() { var l = All(); return l.FirstOrDefault(x => x.Id == Opts.Str("search.engine")) ?? l.FirstOrDefault() ?? Base[0]; }
        public string For(string q) => Url.Replace("%s", Uri.EscapeDataString(q.Trim()));
        /// <summary>"n 날씨" 처럼 열쇠말로 시작하면 그 엔진과 나머지 말</summary>
        public static Search ByWord(string input, out string rest) { rest = null; int s = input.IndexOf(' '); if (s <= 0) return null; string w = input.Substring(0, s); var e = All().FirstOrDefault(x => x.Word.Length > 0 && string.Equals(x.Word, w, StringComparison.OrdinalIgnoreCase)); if (e == null) return null; rest = input.Substring(s + 1).Trim(); return rest.Length > 0 ? e : null; }
        public static string UrlFor(string input) { var e = ByWord(input, out var r); return e != null ? e.For(r) : Default().For(input); }
    }

    /// <summary>사이트마다 다른 값 (등록 도메인 기준). 없는 값은 전체 설정을 따름</summary>
    public sealed class Sites
    {
        readonly string _path; readonly Dictionary<string, object> _d; bool _dirty;
        public event Action<string> Changed;
        static readonly Dictionary<string, string> Allowed = new Dictionary<string, string> { { "shield", "on off" }, { "ads", "off std strict" }, { "js", "on off" }, { "cookies", "all third none" }, { "fp", "off std strict" }, { "calm", "on off" }, { "https", "off try only" }, { "way", "auto off split record record-split many disorder record-disorder oob" }, { "cosmetic", "on off" }, { "sleep", "never" }, { "autoplay", "allow block" }, { "popup", "allow block" }, { "pip", "on off" }, { "gesture", "off" }, { "dark", "on off" }, { "reader", "on" }, { "desktop", "on" }, { "container", null }, { "zoom", null }, { "note", null } };
        public Sites(string path) { _path = path; _d = path == null ? new Dictionary<string, object>() : Paths.ReadJson(path); }
        public string Get(string site, string k) => _d.O(site).S(k, null);
        public bool Set(string site, string k, string v)
        {
            if (string.IsNullOrEmpty(site) || site.Length > 255 || !Allowed.TryGetValue(k, out var ok) || (v != null && ok != null && !ok.Split(' ').Contains(v)) || (v != null && v.Length > 200)) return false;
            if (!_d.TryGetValue(site, out var o) || !(o is Dictionary<string, object> s)) _d[site] = s = new Dictionary<string, object>();
            if (v == null) s.Remove(k); else s[k] = v; if (s.Count == 0) _d.Remove(site); _dirty = true; Changed?.Invoke(site); if (k == "way") Roads.Changed(); return true;
        }
        public IEnumerable<KeyValuePair<string, Dictionary<string, object>>> All => _d.Where(x => x.Value is Dictionary<string, object>).Select(x => new KeyValuePair<string, Dictionary<string, object>>(x.Key, (Dictionary<string, object>)x.Value)).OrderBy(x => x.Key);
        public void Forget(string site) { if (_d.Remove(site)) { _dirty = true; Changed?.Invoke(site); Roads.Changed(); } }
        public void Save() { if (_dirty && _path != null && Paths.Write(_path, MiniJson.Write(_d))) _dirty = false; }

        // 전체 설정과 합친 값
        public bool Shield(string site) { var v = Get(site, "shield"); return v == null ? Opts.On("shield.on") : v == "on"; }
        public string Ads(string site) => !Shield(site) ? "off" : Get(site, "ads") ?? Opts.Str("shield.ads");
        /// <summary>한 회사의 로그인이 두 이름에 걸쳐 있는 곳: 유튜브의 로그인은 google.com 의 쿠키로 이어짐. 이것을 막으면 로그인이 새로 고쳐지지 않아 재생을 거절당함</summary>
        static readonly HashSet<string> Twins = new HashSet<string> { "youtube.com", "google.com", "google.co.kr" };
        public string Cookies(string site) { if (!Shield(site)) return "all"; string v = Get(site, "cookies"), d = Opts.Str("cookies"); return v ?? (d == "third" && Twins.Contains(site) ? "all" : d); }
        public string Fp(string site) => !Shield(site) ? "off" : Get(site, "fp") ?? (Calm(site) || Twins.Contains(site) ? "off" : Opts.Str("fp"));
        /// <summary>까다로운 사이트: 사이트 자신의 요청 · 스크립트를 건드리지 않음 (목록에 있거나, 접속을 거부당해 배운 곳)</summary>
        /// <summary>표시(GPC)도 붙이지 않을 곳</summary>
        public bool Plain(string site) => Calm(site) || Twins.Contains(site); public bool Calm(string site) { var v = Get(site, "calm"); return v != null ? v == "on" : Filter.Calm.Has(site) || Tab.Calmed.Contains(site); }
        public string Https(string site) => Get(site, "https") ?? Opts.Str("https");
        public bool Js(string site) { var v = Get(site, "js"); return v == null ? Opts.On("js.on") : v == "on"; }
        public bool Cosmetic(string site) { var v = Get(site, "cosmetic"); return Shield(site) && (v == null ? Opts.On("shield.cosmetic") : v == "on"); }
    }
}
