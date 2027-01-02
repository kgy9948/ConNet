// 유튜브 광고 차단: 설정 → yt.js, 막혔을 때 다음 방법으로 바꾸기, 구간 건너뛰기(SponsorBlock), 진단
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public static class Yt
    {
        public static readonly string Ev = "y" + Guid.NewGuid().ToString("N").Substring(0, 12); public const string Host = "player.connet.internal"; public static bool Is(string host) => Regex.IsMatch(host ?? "", @"(^|\.)(youtube\.com|youtube-nocookie\.com)$");
        public static bool On => Opts.On("yt.on") && Opts.On("shield.on");
        // 방법 묶음. 0 = 고른 세기 그대로, 막히면 차례로
        static readonly (string name, string use, bool lists)[] Modes = { ("고른 세기", "", true), ("자료와 요청 함께", "data req hide skip fast", true), ("요청만 바꾸기", "req hide skip fast", true), ("필터 목록 빼고 자료만", "data hide skip fast", false), ("광고 차단기 v2.5", "hide skip fast veil", false), ("손님 재생기", "data hide skip fast guest", false) };
        /// <summary>Light: v2 (유튜브의 자료 · 요청 · 머리글 · 목록을 전혀 건드리지 않고 나온 광고를 겉에서 덮고 넘김) · Guest: 로그인하지 않은 재생기 (저절로 돌아가는 차례에는 넣지 않음)</summary>
        const int Light = 4, Guest = 5;
        static int _now = -1;   // 거절당한 뒤 이번에 켠 동안만 쓰는 방법 (통하면 그대로, 다음에 켜면 다시 고른 것부터)
        internal static void ResetRetry() { _now = -1; _tries.Clear(); Tab.Rev++; }
        static int Preferred => Math.Min(Modes.Length - 1, Opts.Int("yt.mode"));
        public static int Mode => _now >= 0 ? _now : Preferred; public static bool Lists => Modes[Mode].lists; static string Use => Mode > 0 ? Modes[Mode].use : Opts.Str("yt.level") == "weak" ? "hide skip" : Opts.Str("yt.level") == "strong" ? "data req hide skip fast" : "data hide skip fast";
        static string _allowS; static Dictionary<string, object> _allow; static Dictionary<string, object> Allow { get { string s = Opts.Str("yt.allow"); if (_allow != null && (object)s == _allowS) return _allow; _allowS = s; try { return _allow = MiniJson.Obj(MiniJson.Parse(s)) ?? new Dictionary<string, object>(); } catch { return _allow = new Dictionary<string, object>(); } } }
        // ── 필터 목록과 함께 쓰기: 유튜브를 막지 않기로 한 때에는 목록도 유튜브에서 아무것도 지우지 않음 (내가 만든 규칙은 그대로) ──
        static readonly HashSet<Profile> _signed = new HashSet<Profile>();
        /// <summary>'로그인하지 않았을 때만 막기' 를 골랐으면 쿠키 이름으로 로그인했는지 미리 봄</summary>
        public static async Task Look(Tab t, string host) { if (!Is(host) || !Opts.On("yt.guest")) return; try { var l = await t.W.CookieManager.GetCookiesAsync("https://www.youtube.com/"); if (l.Any(c => c.Name == "__Secure-3PAPISID" || c.Name == "SAPISID")) _signed.Add(t.Profile); else _signed.Remove(t.Profile); } catch { } }
        static bool Rest(Profile p) => !On || !Lists || p.Sites.Ads("youtube.com") == "off" || Opts.On("yt.guest") && _signed.Contains(p);
        /// <summary>목록의 숨기기 규칙</summary>
        public static bool Hides(Profile p, string host) => !Is(host) || !Rest(p) && Allow.Count == 0;
        /// <summary>목록의 스크립트: 광고 정보를 통째로 지우므로 약하게 쓸 때도 쉼</summary>
        public static bool Runs(Profile p, string host) => Hides(p, host) && (!Is(host) || Mode > 0 || Opts.Str("yt.level") != "weak");
        /// <summary>목록의 요청 막기: 광고를 볼 채널의 영상이거나 아직 어느 채널인지 모르면 쉼</summary>
        public static bool Nets(Tab t, string host) { if (!Is(host)) return true; if (_free.Count > 0 && _free.Any(v => t.Url.Contains(v) || t.AddrUrl.Contains(v))) return false; if (Rest(t.Profile)) return false; if (Allow.Count == 0) return true; if (Is(Urls.Host(t.Url)) && !Regex.IsMatch(t.Url, @"/(watch|embed|shorts|live)\b")) return true; string c = Last(t)?.S("c") ?? ""; return c.Length > 0 && !Allow.ContainsKey(c); }
        /// <summary>이번에 켠 동안 광고 차단 없이 보기로 한 영상</summary>
        static readonly List<string> _free = new List<string>(); /// <summary>목록의 스크립트도 그 영상에서는 쉬게 하는 조건</summary>
        public static string FreeIf => _free.Count == 0 ? "" : "&&!/[?&]v=(" + string.Join("|", _free) + ")(&|$)/.test(location.search)";
        internal static void FreeTest(string v) { _free.Add(v); Tab.Rev++; } static void Free(Tab t, string v, int s) { if (!IdOk(v)) return; _free.Remove(v); _free.Add(v); if (_free.Count > 30) _free.RemoveAt(0); Tab.Rev++; Note(I18n.T("이 영상만 광고 차단 없이")); t.DropBar("yt"); t.Go(At(t, s)); }
        static string At(Tab t, int s) { string u = Regex.Replace(t.Url.Split('#')[0], @"([?&])t=[^&]*&?", "$1").TrimEnd('&', '?'); return s > 3 && u.Contains("watch") ? u + (u.Contains("?") ? "&" : "?") + "t=" + s + "s" : u; }
        public static string Code(Profile p, bool away = false)
        {
            if (!On || !p.Sites.Shield("youtube.com") || p.Sites.Ads("youtube.com") == "off") return null; var u = (away && Mode == Guest ? "data hide skip fast" : Use).Split(' ');   /* 비공개 · 사라지는 탭은 이미 로그인이 없으므로 손님 재생기가 필요 없음 */ Dictionary<string, object> F(IEnumerable<string> on, params string[] all) => all.ToDictionary(k => k, k => (object)on.Contains(k)); var kinds = new[] { "video", "overlay", "feed", "shelf", "premium", "still", "notice" };
            return Res.Text("js/yt.js").Replace("/*GUEST*/", Res.Text("js/yt_guest.js")).Replace("/*CFG*/{}", MiniJson.Write(MiniJson.O("ev", Ev, "m", F(u, "data", "req", "hide", "skip", "fast", "guest", "veil"), "b", F(kinds.Where(k => Opts.On("yt." + k)), kinds), "allow", J.List(Allow.Keys), "guest", Opts.On("yt.guest"), "wait", Opts.Num("yt.wait"), "free", J.List(_free), "gone", _gone.Count > 0)));
        }
        // ── 페이지가 알려 오는 것 (페이지도 흉내 낼 수 있는 말이므로 모양을 확인하고, 할 수 있는 일은 다시 읽기뿐) ──
        static readonly Dictionary<Tab, Dictionary<string, object>> _last = new Dictionary<Tab, Dictionary<string, object>>(); static readonly Dictionary<string, int> _tries = new Dictionary<string, int>(); public static readonly List<string> Diary = new List<string>(); static void Note(string s) { Diary.Insert(0, DateTime.Now.ToString("HH:mm:ss") + "  " + s); if (Diary.Count > 40) Diary.RemoveAt(40); }
        static readonly Dictionary<string, string> Why = new Dictionary<string, string> { { "ad", "광고가 넘어가지 않음" }, { "notice", "광고 차단 안내가 뜸" }, { "refused", "재생을 거절함" }, { "dead", "재생이 시작되지 않음" }, { "buffer", "재생이 멈춰 있음" }, { "hand", "직접 누름" } };
        /// <summary>재생기와 로그인이 돌아가는 데 쓰는 요청: 어느 방법에서도 목록으로 막지 않음 (광고 요청은 아님)</summary>
        public static bool Vital(string host, string u) => Is(host) ? Regex.IsMatch(u, @"^https://[^/]+/(youtubei/v1/(player|next|att|log_event|guide|browse|search|get_watch|verify_session)\b(?!/ad)|api/stats/(qoe|playback|watchtime|delayplay)\b|ptracking\b|s/|sw\.js|generate_204)") : host.EndsWith(".googlevideo.com") || host == "accounts.google.com" || host == "accounts.youtube.com" || host == "jnn-pa.googleapis.com" || host == "www.google.com" && u.Contains(".com/js/");
        /// <summary>설정과 메뉴에서 고르는 것: off · 1 광고 차단기 · 2 광고 차단기 v2.5 · 3 손님 재생기</summary>
        public static string Way { get { return !Opts.On("yt.on") ? "off" : Preferred == Guest ? "3" : Preferred == Light ? "2" : "1"; } set { _now = -1; _tries.Clear(); if (value == "off") { Opts.Set("yt.on", false); Tab.Rev++; return; } Opts.Set("yt.mode", value == "2" ? (double)Light : 0); Opts.Set("yt.on", true); if (!Opts.On("shield.on")) Opts.Set("shield.on", true); Tab.Rev++; } }
        public static bool IdOk(string v) => Regex.IsMatch(v ?? "", @"^[\w-]{11}$");
        public static void Take(Tab t, string json)
        {
            if (!Is(Urls.Host(t.Url)) || json.Length > 4000) return; Dictionary<string, object> m; try { m = MiniJson.Obj(MiniJson.Parse(json)); } catch { return; } if (m == null || !IdOk(m.S("v"))) return; foreach (var k in _last.Keys.Where(k => k.Closed).ToList()) _last.Remove(k); var old = Last(t); bool first = old == null || old.S("v") != m.S("v"); if (!first && m.S("c").Length == 0 && old.S("c").Length > 0) { m["c"] = old.S("c"); m["cn"] = old.S("cn"); } m["at"] = J.Now; _last[t] = m;
            if (m.S("t") == "video") { if (first && Opts.On("yt.sb")) _ = Segments(t, m.S("v")); } else if (m.S("t") == "runs") { _tries.Remove(m.S("v")); if (t.Bars.RemoveAll(b => b.Id == "yt") > 0) t.Touch("bars"); } else if (m.S("t") == "guest") Seen(t); else if (m.S("t") == "guestno") Alone(t, m.S("v"), (int)m.N("s")); else if (m.S("t") == "need") Need(t); else if (m.S("t") == "stuck" && Why.ContainsKey(m.S("why"))) { if (m.S("why") == "buffer" || m.S("why") == "dead" || m.S("why") == "ad" && m.B("idle")) _ = Slow(t, m); else Stuck(t, m); }
        }
        static void Stuck(Tab t, Dictionary<string, object> m) { Note(I18n.T(Why[m.S("why")]) + " · " + I18n.T(Modes[Mode].name)); if (m.S("why") == "refused" || m.S("why") == "dead") Refused(t, m); else if (Opts.On("yt.force")) Next(t, m.S("why")); }
        /// <summary>재생기가 오류를 냄: 한 번만 저절로, 재생기의 자료와 요청을 전혀 고치지 않는 방법으로 보던 초부터 다시. 그것도 안 되면 고를 것을 보여 줌. 검은 화면으로 두지 않음</summary>
        static void Refused(Tab t, Dictionary<string, object> m)
        {
            string v = m.S("v"); int s = (int)Math.Max(0, Math.Min(360000, m.N("s"))), to = Light; if (m.B("signed")) _in.Add(t.Profile); if (!Opts.On("yt.force") || Mode >= to || _tries.ContainsKey(v)) { _tries.Remove(v); Note(I18n.T("다시 열어도 거절함")); Offer(t, v, s, true); return; }
            if (_tries.Count > 200) _tries.Clear(); _tries[v] = 1; _now = to; Tab.Rev++; Note("→ " + I18n.T(Modes[to].name)); t.Win?.Toast(I18n.F("유튜브가 재생을 거절해 {0} 로 다시 엽니다", I18n.T(Modes[to].name))); App.Post(() => { if (!t.Closed) t.Go(At(t, s)); });
        }
        /// <summary>받은 것이 없어 멈춰 있음: 잘 나오다가 멈춘 것이나 인터넷이 느린 것은 막힌 것이 아니므로 그대로 둠</summary>
        static async Task Slow(Tab t, Dictionary<string, object> m)
        {
            if (m.S("why") == "buffer" && m.B("ran")) { Note(I18n.T("보던 중에 멈춤 · 연결이 느린 것으로 보고 그대로 둠")); return; } double net = m.N("net"), cap = Opts.Num("net.down"); int mode = Mode; string v = m.S("v");
            bool good = await Quick(net, cap); if (t.Closed || Mode != mode || Last(t)?.S("v") != v) return; if (!good) Note(I18n.T("재생이 시작되지 않음 · 연결이 느려 그대로 둠")); else Stuck(t, m);
        }
        /// <summary>연결이 넉넉한지: 엔진이 어림한 속도(Mbps, 0 = 모름)와 우리가 건 속도 제한(KB/s)이 낮지 않고, 유튜브가 빨리 대답함 (쿠키 없이, 내용 없는 답)</summary>
        public static Func<double, double, Task<bool>> Quick = async (net, cap) => { if (net > 0 && net < .7 || cap > 0 && cap < 100) return false; var w = System.Diagnostics.Stopwatch.StartNew(); try { using (var c = new System.Threading.CancellationTokenSource(1500)) using (var r = await ListStore.Http.GetAsync("https://www.youtube.com/generate_204", c.Token)) return (int)r.StatusCode == 204 && w.ElapsedMilliseconds < 1500; } catch { return false; } };
        public static Dictionary<string, object> Last(Tab t) => t != null && _last.TryGetValue(t, out var m) && t.Url.Contains(m.S("v")) ? m : null;
        /// <summary>강제 우회: 다음 방법으로 바꾸고 보던 초부터 다시 읽음. 다 해 봤으면 간단 재생기를 권함</summary>
        public static async void Next(Tab t, string why)
        {
            var m = Last(t); string v = m?.S("v") ?? Regex.Match(t.Url, @"[?&]v=([\w-]{11})").Groups[1].Value; if (!IdOk(v)) { t.Win?.Toast(I18n.T("동영상을 튼 뒤에 눌러 주세요")); return; } _tries.TryGetValue(v, out int n); if (_tries.Count > 200) _tries.Clear();
            if (n >= Light) { _tries.Remove(v); _now = -1; Tab.Rev++; Note(I18n.T("모든 방법이 막힘")); Offer(t, v, (int)(m?.N("s") ?? 0)); return; }
            _tries[v] = n + 1; int next = Mode >= Light ? 0 : Mode + 1; _now = next; Tab.Rev++; Note("→ " + I18n.T(Modes[next].name)); int s = (int)Math.Max(0, Math.Min(360000, m?.N("s") ?? 0)); t.Win?.Toast(I18n.F("유튜브가 광고 차단을 막아 다른 방법으로 다시 엽니다: {0}", I18n.T(Modes[next].name))); int attempt = _now; await Task.Delay(300); if (t.Closed || !On || _now != attempt || !Is(Urls.Host(t.Url)) || (Last(t)?.S("v") ?? v) != v) return;
            t.Go(At(t, s));
        }
        static void Offer(Tab t, string v, int s, bool refused = false)
        {
            t.Bars.RemoveAll(b => b.Id == "yt" || b.Id == "ytguest"); if (refused && _in.Contains(t.Profile) && !t.Private) { t.Bars.Add(new Bar { Id = "yt", Icon = Ic.Warn, Text = I18n.T("로그인한 상태에서 유튜브가 재생을 거절합니다"), Buttons = new (string, Action, bool)[] { (I18n.T("로그인 없이 재생"), () => { t.DropBar("yt"); _tries.Remove(v); OpenAlone(t, v, s); }, true), (I18n.T("YouTube 자료 지우고 다시 로그인"), () => Fresh(t, v, s), false), (I18n.T("다시 시도"), () => { t.DropBar("yt"); _tries.Remove(v); _now = -1; Tab.Rev++; t.Go(At(t, s)); }, false) } }); t.Touch("bars"); return; }
            var l = new List<(string, Action, bool)> { (I18n.T("간단 재생기로 보기"), () => { t.DropBar("yt"); t.Go(Small(v, s)); }, true), refused ? (I18n.T("이 영상만 광고 차단 없이"), (Action)(() => Free(t, v, s)), false) : (I18n.T("처음 방법으로 다시"), (Action)(() => { t.DropBar("yt"); t.Reload(); }), false) }; if (refused) l.Add((I18n.T("다시 시도"), () => { t.DropBar("yt"); _tries.Remove(v); _now = -1; Tab.Rev++; t.Go(At(t, s)); }, false)); string f = Opts.Str("yt.front").Trim(); if (f.StartsWith("https://") && f.Contains("%s")) l.Insert(1, (I18n.T("내가 정한 곳에서 열기"), () => { t.DropBar("yt"); t.Go(f.Replace("%s", v)); }, false)); t.Bars.Add(new Bar { Id = "yt", Icon = Ic.Warn, Text = I18n.T(refused ? "유튜브가 이 영상을 틀어 주지 않습니다" : "지금은 유튜브 광고를 막지 못합니다. 유튜브가 바뀐 것일 수 있습니다."), Buttons = l.ToArray() }); t.Touch("bars");
        }
        // ── 손님 재생기 ──
        static readonly HashSet<Profile> _in = new HashSet<Profile>(); static readonly HashSet<string> _alone = new HashSet<string>(); static readonly Dictionary<Tab, Tab> _gone = new Dictionary<Tab, Tab>(); static bool _told;
        /// <summary>처음 나온 때 한 번: 무엇이 다른지, 늘 이렇게 할지</summary>
        static void Seen(Tab t)
        {
            string v = Last(t)?.S("v") ?? ""; _tries.Remove(v); t.Bars.RemoveAll(b => b.Id == "yt"); t.Touch("bars"); if (_told || Mode != Guest) return; _told = true; var l = new List<(string, Action, bool)>(); if (_now == Guest) l.Add((I18n.T("항상 이렇게"), () => { t.DropBar("ytguest"); _now = -1; Opts.Set("yt.mode", (double)Guest); }, true)); l.Add((I18n.T("유튜브 재생기로 돌아가기"), () => { t.DropBar("ytguest"); int s = (int)(Last(t)?.N("s") ?? 0); _now = -1; if (Mode == Guest) Opts.Set("yt.mode", 0.0); Tab.Rev++; t.Go(At(t, s)); }, false));
            t.Bars.Add(new Bar { Id = "ytguest", Icon = Ic.Info, Text = I18n.T("재생만 로그인 없이 합니다. 시청 기록과 추천에는 남지 않습니다"), Buttons = l.ToArray() }); t.Touch("bars");
        }
        /// <summary>끼워 넣을 수 없는 영상(음악 · 주인이 막은 것): 따로 된 빈 저장 공간의 탭에서. 영상마다 한 번만 저절로</summary>
        static void Alone(Tab t, string v, int s) { if (!_alone.Add(v)) { Offer(t, v, s, true); return; } if (_alone.Count > 200) _alone.Clear(); Note(I18n.T("끼워 넣을 수 없는 영상 · 로그인 없는 탭에서")); OpenAlone(t, v, s); }
        static void OpenAlone(Tab t, string v, int s)
        {
            if (t.Win == null || !IdOk(v)) return; foreach (var k in _gone.Keys.Where(k => k.Closed).ToList()) _gone.Remove(k); if (t.Gone != null || t.Private) return; bool first = _gone.Count == 0; var x = Vanish.Open(t.Win, "https://www.youtube.com/watch?v=" + v + (s > 3 ? "&t=" + s + "s" : ""), true, t); x.Gone.Set(0); x.Gone.Leave = false; x.Gone.Hush = true; x.Gone.Say(x); _gone[x] = t; if (first) Tab.Rev++; Back(x, I18n.T("로그인 없이 보는 탭입니다. 닫으면 사라지고 시청 기록에 남지 않습니다"));
        }
        static void Back(Tab x, string text) { x.Bars.RemoveAll(b => b.Id == "keep-guest"); x.Bars.Add(new Bar { Id = "keep-guest", Icon = Ic.Info, Text = text, Buttons = new (string, Action, bool)[] { (I18n.T("로그인한 페이지로 돌아가기"), () => { var w = x.Win; _gone.TryGetValue(x, out var t); w?.CloseTab(x); if (t != null && !t.Closed) t.Win?.Select(t); }, true) } }); x.Touch("bars"); }
        static void Need(Tab x) { if (_gone.ContainsKey(x)) Back(x, I18n.T("나이 제한 · 회원 전용 · 비공개 · 구매한 영상은 로그인해야 볼 수 있습니다")); }
        /// <summary>유튜브의 쿠키와 자료만 지우고 다시 엶. Google 계정이나 다른 사이트는 그대로</summary>
        static async void Fresh(Tab t, string v, int s)
        {
            if (t.Win == null || !t.Win.AskPlain(I18n.T("YouTube 자료를 지울까요?") + "\n" + I18n.T("이 브라우저에 있는 YouTube 의 쿠키와 저장된 자료만 지웁니다. YouTube 에서 로그아웃되니 다시 로그인하세요. 계정과 구독, 재생목록은 그대로입니다."), "지우고 다시 열기")) return;
            t.DropBar("yt"); await t.SiteCookies("youtube.com"); foreach (var o in new[] { "https://www.youtube.com", "https://youtube.com" }) await t.Cdp("Storage.clearDataForOrigin", MiniJson.O("origin", o, "storageTypes", "all")); _tries.Remove(v); _now = -1; _in.Remove(t.Profile); Tab.Rev++; Note(I18n.T("YouTube 자료를 지움")); t.Go(At(t, s));
        }
        public static string Small(string v, int s) => "https://" + Host + "/?v=" + v + (s > 3 ? "&s=" + s : "");
        /// <summary>간단 재생기: 유튜브의 삽입용(쿠키를 쓰지 않는) 재생기를 우리 빈 페이지에 담음</summary>
        public static byte[] SmallPage(string url) { var v = Regex.Match(url, @"[?&]v=([\w-]{11})(&|$)").Groups[1].Value; var s = Regex.Match(url, @"[?&]s=(\d{1,6})(&|$)").Groups[1].Value; if (v.Length == 0) return null; return Encoding.UTF8.GetBytes("<!DOCTYPE html><meta charset=utf-8><title>" + I18n.T("간단 재생기") + "</title><style>html,body{margin:0;height:100%;background:#000}iframe{border:0;width:100%;height:100%;display:block}</style><iframe allow=\"autoplay; fullscreen; encrypted-media; picture-in-picture\" allowfullscreen referrerpolicy=\"strict-origin-when-cross-origin\" src=\"https://www.youtube-nocookie.com/embed/" + v + "?autoplay=1" + (s.Length > 0 ? "&start=" + s : "") + "\"></iframe>"); }
        // ── 이 채널은 광고 보기 ──
        public static bool Allowed(string ch) => Allow.ContainsKey(ch); public static void SetAllow(string ch, string name, bool on) { if (!Regex.IsMatch(ch ?? "", @"^UC[\w-]{22}$")) return; var a = new Dictionary<string, object>(Allow); if (on) a[ch] = (name ?? "").Length > 80 ? name.Substring(0, 80) : name ?? ""; else a.Remove(ch); Opts.Set("yt.allow", MiniJson.Write(a)); }
        // ── 구간 건너뛰기: 영상 번호 해시의 앞 네 글자만 보냄 (어느 영상인지 서버는 알 수 없음) ──
        static async Task Segments(Tab t, string v)
        {
            try
            {
                string h; using (var sh = System.Security.Cryptography.SHA256.Create()) h = BitConverter.ToString(sh.ComputeHash(Encoding.UTF8.GetBytes(v))).Replace("-", "").ToLowerInvariant().Substring(0, 4); string q = Uri.EscapeDataString("[" + string.Join(",", Opts.Words("yt.sbcats").Where(c => Regex.IsMatch(c, "^[a-z_]{3,20}$")).Select(c => "\"" + c + "\"")) + "]"); string s = await ListStore.Http.GetStringAsync("https://sponsor.ajay.app/api/skipSegments/" + h + "?categories=" + q); if (s.Length > 3000000) return;
                var e = (MiniJson.Arr(MiniJson.Parse(s)) ?? new List<object>()).OfType<Dictionary<string, object>>().FirstOrDefault(x => x.S("videoID") == v); if (e == null) return; var l = e.Objs("segments").Where(x => x.S("actionType", "skip") == "skip").Select(x => x.L("segment").OfType<double>().ToList()).Where(x => x.Count == 2 && x[1] > x[0]).Select(x => (object)new List<object> { x[0], x[1] }).ToList(); if (l.Count > 0) await Tell(t, MiniJson.O("v", v, "segs", l));
            } catch (Exception ex) { if (!ex.Message.Contains("404")) Note(I18n.T("구간 정보를 받지 못함")); }
        }
        public static Task<object> Tell(Tab t, Dictionary<string, object> o) => t.Mine("document.dispatchEvent(new CustomEvent(" + MiniJson.Write(Ev + "i") + ",{detail:" + MiniJson.Write(MiniJson.Write(o)) + "}));1");
        public static async Task<object> State() { foreach (var t in App.Tabs.Where(x => x.C != null && Is(Urls.Host(x.Url))).Take(6)) await Tell(t, MiniJson.O("stat", true)); await Task.Delay(120); return MiniJson.O("way", Way, "on", On, "mode", I18n.T(Modes[Mode].name), "at", (double)Mode, "of", (double)Modes.Length, "tabs", J.List(App.Tabs.Where(x => Last(x) != null).Select(x => { var m = Last(x); return (object)MiniJson.O("t", x.ShownTitle, "cn", m.S("cn"), "n", m.O("n"), "s", m.N("s"), "ad", m.B("ad")); })), "allow", J.List(Allow.Select(a => (object)new List<object> { a.Key, a.Value as string ?? "" })), "diary", J.List(Diary)); }
    }
}
