// WebView2 환경 하나(브라우저 프로세스 나무 하나)를 모든 창 · 프로필 · 비공개 창이 함께 씀. 실행 인자와 실험 스위치도 여기
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed class FlagDef { public string Id, Name, NameEn, Desc, DescEn, Arg, Risk = ""; public string[] Vals; }

    public static class Web
    {
        public static CoreWebView2Environment Env; static Task<CoreWebView2Environment> _t;
        public static string Args = ""; public static event Action ProcsChanged; public static event Action BrowserGone;
        public static uint BrowserPid;

        // ── 실험 스위치 (now://flags). 웹 보안 · 샌드박스 · 인증서 검사를 끄는 것은 넣지 않고, 직접 입력도 막음 ──
        public static readonly FlagDef[] Flags =
        {
            F("rpl", "페이지 프로세스 개수 줄이기", "Share page processes", "한 번에 만드는 페이지 프로세스 수를 제한해 메모리를 아낍니다. 탭이 많으면 조금 느려질 수 있습니다.", "Caps how many page processes are created. Saves memory; many tabs may feel slower.", "--renderer-process-limit={0}", "2 4 8 16"),
            F("nobfc", "뒤로 가기 캐시 끄기", "Turn off back-forward cache", "떠난 페이지를 메모리에 두지 않습니다. 뒤로 갈 때 다시 읽습니다.", "Pages you leave are not kept in memory; going back loads them again.", "-BackForwardCache"),
            F("jitless", "JavaScript 즉시 컴파일 끄기", "JavaScript without JIT", "메모리와 공격 표면이 줄지만 무거운 사이트는 많이 느려집니다.", "Less memory and attack surface, but heavy sites get much slower.", "js:--jitless", null, "slow"),
            F("jssize", "JavaScript 메모리 우선", "JavaScript: prefer memory", "속도보다 메모리를 먼저 아끼도록 V8 을 돌립니다.", "Runs V8 tuned for size instead of speed.", "js:--optimize-for-size"),
            F("pdl", "나누어 내려받기", "Parallel downloading", "큰 파일을 여러 조각으로 동시에 받습니다.", "Downloads large files in several pieces at once.", "+ParallelDownloading"),
            F("noquic", "QUIC(HTTP/3) 끄기", "Turn off QUIC (HTTP/3)", "공유기 · 회사망에서 접속이 끊길 때 써 보세요.", "Try this when a router or office network drops connections.", "--disable-quic"),
            F("gpur", "GPU 래스터 강제", "Force GPU raster", "화면 그리기를 그래픽 카드로 넘깁니다. 화면이 깨지면 끄세요.", "Draws pages on the graphics card. Turn off if the page looks broken.", "--enable-gpu-rasterization", null, "gpu"),
            F("igb", "GPU 제외 목록 무시", "Ignore the GPU blocklist", "문제가 알려진 그래픽 카드에서도 가속을 켭니다.", "Uses acceleration even on cards with known problems.", "--ignore-gpu-blocklist", null, "gpu"),
            F("novdec", "영상 하드웨어 해독 끄기", "Software video decoding", "영상이 초록색 · 검은색으로 나올 때 써 보세요. CPU 를 더 씁니다.", "Try this when videos are green or black. Uses more CPU.", "--disable-accelerated-video-decode"),
            F("nofps", "화면 주사율 제한 풀기", "No frame-rate limit", "시험용입니다. 발열과 전력 사용이 크게 늘어납니다.", "For testing. Heat and power use rise a lot.", "--disable-frame-rate-limit", null, "power"),
            F("srgb", "색 공간 sRGB 고정", "Force sRGB colours", "광색역 모니터에서 색이 과하게 진할 때 씁니다.", "Use when colours look oversaturated on wide-gamut screens.", "--force-color-profile=srgb"),
            F("nolcd", "글자 색 번짐 끄기", "Greyscale text", "글자를 회색 톤으로만 부드럽게 합니다.", "Smooths text in grey only.", "--disable-lcd-text"),
            F("overlay", "얇은 스크롤 막대", "Thin scroll bars", "내용 위에 겹치는 얇은 막대를 씁니다.", "Uses thin bars that float over the page.", "scroll:fluent"),
            F("nowebgl", "WebGL 끄기", "Turn off WebGL", "3D 그래픽을 막아 지문 수집과 GPU 사용을 줄입니다. 지도 · 게임이 안 될 수 있습니다.", "Blocks 3D graphics to cut fingerprinting and GPU use. Maps and games may not work.", "--disable-webgl", null, "break"),
            F("nofont", "웹 글꼴 받지 않기", "No web fonts", "내 PC 의 글꼴만 씁니다. 데이터가 줄지만 아이콘이 네모로 보이는 사이트가 있습니다.", "Uses only installed fonts. Saves data; some icons may show as boxes.", "--disable-remote-fonts", null, "break"),
            F("nocanvasread", "캔버스 읽기 막기", "Block canvas reading", "캔버스 지문 수집을 완전히 막습니다. 그림 편집 사이트가 안 될 수 있습니다.", "Fully blocks canvas fingerprinting. Image editors may not work.", "--disable-reading-from-canvas", null, "break"),
            F("expweb", "실험 중인 웹 기능", "Experimental web features", "아직 확정되지 않은 웹 기능을 켭니다. 사이트 개발 시험용입니다.", "Turns on unfinished web platform features, for site developers.", "--enable-experimental-web-platform-features", null, "exp"),
            F("expjs", "실험 중인 JavaScript", "Experimental JavaScript", "V8 의 다음 문법을 켭니다.", "Turns on upcoming V8 syntax.", "js:--harmony", null, "exp"),
            F("webgpu", "WebGPU 개발자 기능", "WebGPU developer features", "WebGPU 의 자세한 시간 측정 등을 켭니다.", "Enables extra WebGPU features such as fine timing.", "--enable-webgpu-developer-features", null, "exp"),
            F("noanim", "이미지 움직임 멈추기", "Freeze animated images", "GIF 같은 움직이는 그림을 멈춰 CPU 를 아낍니다.", "Stops GIFs and similar images to save CPU.", "--animated-image-resume=never", null, "exp"),
            F("nospec", "미리 연결 · 미리 읽기 끄기", "No speculative loading", "링크를 누르기 전에 미리 접속하지 않습니다.", "Never connects ahead of a click.", "-Prerender2,SpeculationRulesPrefetchFuture,LoadingPredictorTableConfig,NavigationPredictor"),
            F("h1", "HTTP/2 끄기", "Turn off HTTP/2", "오래된 프록시 문제를 가려낼 때 씁니다.", "For tracking down old proxy problems.", "--disable-http2"),
        };
        static FlagDef F(string id, string n, string ne, string d, string de, string arg, string vals = null, string risk = "") => new FlagDef { Id = id, Name = n, NameEn = ne, Desc = d, DescEn = de, Arg = arg, Vals = vals?.Split(' '), Risk = risk };
        static readonly string[] Forbidden = { "disable-web-security", "no-sandbox", "disable-sandbox", "disable-setuid", "disable-seccomp", "disable-gpu-sandbox", "disable-namespace-sandbox", "ignore-certificate", "ignore-ssl", "allow-running-insecure", "allow-insecure-localhost", "test-type", "disable-site-isolation", "isolateorigins", "site-per-process", "remote-debugging", "remote-allow", "user-data-dir", "load-extension", "disable-extensions-except", "allow-file-access", "unsafely-treat", "unsafely-", "disable-popup-blocking", "disable-client-side-phishing", "host-resolver-rules", "host-rules", "ssl-key-log", "single-process", "in-process-gpu", "renderer-cmd-prefix", "utility-cmd-prefix", "gpu-launcher", "browser-subprocess-path", "enable-automation", "headless", "auto-select", "use-fake", "auto-accept", "auto-grant", "enable-logging", "log-net-log", "net-log", "disable-features", "enable-features", "js-flags", "proxy-pac", "allow-cross-origin", "disable-cors", "trusted-", "add-origin", "webview-", "edge-webview", "embedded-browser", "allowlisted-extension", "whitelisted", "enable-blink-test", "expose-internals" };
        /// <summary>직접 넣은 실행 인자 검사: 막은 것이 있으면 그 이름</summary>
        public static string BadArg(string line) { foreach (var a in SplitArgs(line)) { string l = a.TrimStart('-', '/').ToLowerInvariant(); if (!a.StartsWith("--")) return a; string n = l.Split('=')[0]; if (Forbidden.Any(f => n.Contains(f))) return a; if (a.IndexOfAny(new[] { '"', '\'', '\r', '\n' }) >= 0) return a; } return null; }
        public static List<string> SplitArgs(string s) => (s ?? "").Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries).ToList();
        public static Dictionary<string, string> FlagsOn() { var d = new Dictionary<string, string>(); foreach (var w in Opts.Words("flags")) { int e = w.IndexOf('='); string id = e < 0 ? w : w.Substring(0, e); var f = Flags.FirstOrDefault(x => x.Id == id); if (f == null) continue; string v = e < 0 ? "" : w.Substring(e + 1); if (f.Vals != null && !f.Vals.Contains(v)) continue; d[id] = v; } return d; }

        public static string BuildArgs()
        {
            var a = new List<string>(); var on = new List<string>(); var off = new List<string>(); var js = new List<string>();
            a.Add("--disable-touch-drag-drop");   // 손가락으로 오래 누르기는 끌기가 아니라 우리 미리 보기
            switch (Opts.Str("webrtc")) { case "public": a.Add("--force-webrtc-ip-handling-policy=default_public_interface_only"); break; case "proxy": a.Add("--force-webrtc-ip-handling-policy=disable_non_proxied_udp"); break; }
            switch (Opts.Str("autoplay")) { case "allow": a.Add("--autoplay-policy=no-user-gesture-required"); break; case "block": a.Add("--autoplay-policy=user-gesture-required"); break; }
            if (!Opts.On("gpu")) a.Add("--disable-gpu"); if (!Opts.On("scroll.smooth")) a.Add("--disable-smooth-scrolling");
            if (!Opts.On("preload")) { off.Add("Prerender2"); off.Add("NavigationPredictor"); a.Add("--dns-prefetch-disable"); }
            if (!FlagsOn().ContainsKey("nobfc")) { on.Add("BackForwardCache"); on.Add("BackForwardCacheSize:cache_size/" + KeepPages + "/foreground_cache_size/" + Math.Min(3, KeepPages)); if (KeepPages >= 4) off.Add("BFCachePerformanceManagerPolicy"); }   // 떠난 페이지를 잠깐 그대로 두어 뒤로 · 앞으로가 바로 (WebView2 는 꺼 둔 채로 나옴). 램이 넉넉한 PC 에서는 엔진이 잠깐의 메모리 압박에 모두 버리지 않게 함
            string al = Langs(Opts.Str("page.langs")); if (al.Length > 0) a.Add("--accept-lang=" + al);
            string px = Opts.Str("proxy").Trim(); if (px.Length > 0 && ProxyOk(px)) a.Add("--proxy-server=" + px); else { string road = Roads.Arg(); if (road.Length > 0) a.Add(road); }
            foreach (var kv in FlagsOn()) { var f = Flags.First(x => x.Id == kv.Key); string s = string.Format(f.Arg, kv.Value); if (s[0] == '+') on.AddRange(s.Substring(1).Split(',')); else if (s.StartsWith("js:")) js.Add(s.Substring(3)); else if (s.StartsWith("scroll:")) { } else if (s[0] == '-' && s[1] != '-') off.AddRange(s.Substring(1).Split(',')); else a.Add(s); }
            if (Opts.On("labs.on")) foreach (var x in SplitArgs(Opts.Str("args"))) if (BadArg(x) == null) a.Add(x);
            if (App.Quiet) a.Add("--mute-audio"); if (on.Count > 0) a.Add("--enable-features=" + string.Join(",", on.Distinct())); if (off.Count > 0) a.Add("--disable-features=" + string.Join(",", off.Distinct())); if (js.Count > 0) a.Add("--js-flags=\"" + string.Join(" ", js) + "\"");
            return string.Join(" ", a);
        }
        /// <summary>뒤로 가려고 남겨 둘 페이지 수: 메모리 한도가 있거나 램이 적으면 적게. 켤 때 한 번 정함</summary>
        static int KeepPages { get { if (_keep > 0) return _keep; double lim = Opts.Num("ram.soft"), ram = 16; try { ram = new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory / 1073741824.0; } catch { } return _keep = lim > 0 && lim <= 2048 ? 1 : lim > 0 && lim <= 4096 || ram < 6 ? 2 : lim > 0 && lim <= 8192 || ram < 12 ? 4 : 6; } } static int _keep;
        /// <summary>사이트에 알려 줄 언어 차례: "ko, en-US" 처럼. 언어 이름 모양만 통과</summary>
        public static string Langs(string s) => string.Join(",", (s ?? "").Split(new[] { ',', ' ', ';' }, StringSplitOptions.RemoveEmptyEntries).Where(x => System.Text.RegularExpressions.Regex.IsMatch(x, "^[A-Za-z]{2,3}(-[A-Za-z0-9]{2,8})?$")).Distinct().Take(8));
        /// <summary>프록시 값: [scheme://]host:port 하나만 (공백 · 따옴표로 다른 인자를 끼워 넣지 못하게)</summary>
        public static bool ProxyOk(string s) => System.Text.RegularExpressions.Regex.IsMatch(s, @"^((http|https|socks4|socks5)://)?[A-Za-z0-9.\-\[\]:]+:\d{1,5}$");

        public static string RuntimeVersion() { try { return CoreWebView2Environment.GetAvailableBrowserVersionString(); } catch { return null; } }
        public static Task<CoreWebView2Environment> Get()
        {
            if (_t != null) return _t; return _t = Make();
        }
        public static void Kill() { _t = null; Env = null; BrowserPid = 0; }
        /// <summary>시작에 실패했을 때 다음에 새로 만들게</summary>
        public static void Reset() { if (Env == null || (_t != null && _t.IsFaulted)) { _t = null; Env = null; } }
        static async Task<CoreWebView2Environment> Make()
        {
            Args = BuildArgs(); Directory.CreateDirectory(Paths.Engine);
            string lang = I18n.En ? "en-US" : "ko";
            var o = new CoreWebView2EnvironmentOptions(Args) { AreBrowserExtensionsEnabled = true, IsCustomCrashReportingEnabled = true, EnableTrackingPrevention = true, Language = lang, ScrollBarStyle = FlagsOn().ContainsKey("overlay") ? CoreWebView2ScrollbarStyle.FluentOverlay : CoreWebView2ScrollbarStyle.Default };
            Vanish.Sweep(Path.Combine(Paths.Engine, "EBWebView0")); Governor.Catch(); Env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(Paths.Engine, "EBWebView0"), o);
            Env.ProcessInfosChanged += (s, e) => { try { foreach (var p in Env.GetProcessInfos()) if (p.Kind == CoreWebView2ProcessKind.Browser) BrowserPid = (uint)p.ProcessId; } catch { } ProcsChanged?.Invoke(); };
            Env.BrowserProcessExited += (s, e) => { Kit.Log("엔진 종료: " + e.BrowserProcessExitKind); BrowserPid = 0; BrowserGone?.Invoke(); };
            return Env;
        }
        /// <summary>지금 실행 인자가 설정과 달라 다시 시작해야 하는가</summary>
        public static bool NeedsRestart => Env != null && Args != BuildArgs();

        /// <summary>엔진 안의 저장 공간 이름: 프로필 + 컨테이너. 내부 페이지는 따로(확장 · 쿠키와 섞이지 않게)</summary>
        public static CoreWebView2ControllerOptions Options(string profile, string container, bool priv, bool inside)
        {
            var o = Env.CreateCoreWebView2ControllerOptions(); o.ProfileName = inside ? "now-internal" : Name(profile, container); o.IsInPrivateModeEnabled = priv && !inside; o.DefaultBackgroundColor = Skin.Cur.Dark && (inside || Opts.On("page.forcedark")) ? Skin.Cur.Surface : inside ? Skin.Cur.Window : System.Drawing.Color.White;
            return o;
        }
        public static string Name(string profile, string container) => "p-" + profile + (string.IsNullOrEmpty(container) ? "" : "~" + container);
    }
}
