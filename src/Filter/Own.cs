// 엔진(Edge)의 내부 주소를 우리 화면으로: edge:// · chrome:// · about: · microsoft-edge: … → now://. 엔진의 설정 화면은 이 앱에서 열리지 않거나 우리 설정과 어긋남
using System;
using System.Collections.Generic;
using System.Linq;

namespace ConNet.Filter
{
    public static class Own
    {
        static readonly string[] Schemes = { "edge", "chrome", "chromium", "brave", "opera", "vivaldi", "whale", "about" };
        // edge://settings/… : 앞에서부터 맞는 가장 긴 것
        static readonly Dictionary<string, string> Sets = Map("=settings|profiles=profiles|people=profiles|profiles/passwords=passwords|passwords=passwords|autofill/passwords=passwords|profiles/addresses=privacy/autofill|profiles/payments=privacy/autofill|profiles/personalinfo=privacy/autofill|autofill=privacy/autofill|addresses=privacy/autofill|payments=privacy/autofill|profiles/importbrowsingdata=welcome|importdata=welcome|profiles/sync=sync|syncsetup=sync|privacy=privacy|security=privacy|privacy/security=privacy|privacy/clearbrowserdata=clear|privacy/clearbrowsingdata=clear|clearbrowserdata=clear|clearbrowsingdata=clear|privacy/trackingprevention=shields/cookies|trackingprevention=shields/cookies|cookies=shields/cookies|privacy/cookies=shields/cookies|privacy/sitepermissions=sites|appearance=look|appearance/toolbar=look/toolbar|toolbar=look/toolbar|sidebar=look|appearance/fonts=settings/page|fonts=settings/page|starthomentp=settings/start|onstartup=settings/start|startup=settings/start|newtabpage=look|sharecopypaste=settings/page|content=sites|cookiesandsitepermissions=sites|sitepermissions=sites|permissions=sites|sitedata=sites|content/cookies=shields/cookies|content/zoomlevels=settings/page|defaultbrowser=settings/app|downloads=settings/dl|languages=settings/page|printers=engine/print|printing=engine/print|print=engine/print|system=perf|systemandperformance=perf|performance=perf|phone=sync|accessibility=look|search=search|searchengines=search|privacy/services=search|help=about|about=about|reset=engine/reset|resetprofilesettings=engine/reset|family=engine/family|familysafety=engine/family|edgegames=engine/surf|ai=engine/copilot|copilot=engine/copilot");
        // 그 밖의 이름
        static readonly Dictionary<string, string> Names = Map("history=history|history/syncedtabs=sync|downloads=downloads|favorites=bookmarks|bookmarks=bookmarks|bookmarks-side-panel.top-chrome=bookmarks|read-later.top-chrome=bookmarks|extensions=extensions|addons=extensions|newtab=start|new-tab-page=start|ntp=start|home=start|version=about|help=about|about=about|edge-urls=about|chrome-urls=about|credits=about|terms=about|whats-new=about|support=about|updater=about|print=engine/print|inspect=dev|devtools=dev|debugging=dev|discards=tasks|process-internals=tasks|processes=tasks|performance=tasks|system=tasks|memory=tasks|memory-internals=tasks|flags=flags|config=flags|preferences=settings|logins=passwords|wallet=engine/wallet|wallet/passwords=passwords|password-manager=passwords|password-manager-internals=passwords|collections=board|sync-internals=sync|tabs-from-other-devices.top-chrome=sync|apps=engine/apps|web-app-internals=engine/apps|surf=engine/surf|dino=engine/surf|games=engine/surf|welcome=welcome|pre-launch-fre=welcome|profile-internals=profiles|subresource-filter-internals=shields|accessibility=look");
        /// <summary>개발 화면에서 따로 눌렀을 때만 여는 엔진의 진단 화면</summary>
        public static readonly string[] Diag = { "gpu", "crashes", "net-export", "net-internals", "media-internals", "webrtc-internals", "serviceworker-internals", "indexeddb-internals", "quota-internals", "histograms", "tracing", "components", "sandbox", "policy" };
        static Dictionary<string, string> Map(string s) => s.Split('|').Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]);

        /// <summary>엔진의 내부 주소면 우리 주소(now://…)나 그 안에 든 웹 주소를, 아니면 null. about:blank 는 그대로 둠</summary>
        public static string Of(string url)
        {
            string u = (url ?? "").Trim(), l = u.ToLowerInvariant(); if (l.StartsWith("view-source:")) { var v = Of(u.Substring(12)); return v != null && v.StartsWith("now://") ? v : null; }
            if (l.StartsWith("microsoft-edge:"))
            {
                string r = u.Substring(15); while (r.StartsWith("/")) r = r.Substring(1); int q = r.IndexOf("url=", StringComparison.OrdinalIgnoreCase); if (r.StartsWith("?") && q > 0) { r = r.Substring(q + 4); int e = r.IndexOf('&'); if (e >= 0) r = r.Substring(0, e); try { r = Uri.UnescapeDataString(r); } catch { } }
                if (r.Length == 0) return "now://start"; if (Urls.IsWeb(r)) return r; return Of(r) ?? (r.IndexOf(':') < 0 && Urls.FromInput(r) is string w && Urls.IsWeb(w) ? w : "now://settings");
            }
            int c = l.IndexOf(':'); if (c <= 0 || !Schemes.Contains(l.Substring(0, c))) return null; bool about = c == 5 && l.StartsWith("about"), pair = l.StartsWith("edge:") || l.StartsWith("chrome:"); if (!about && !pair && l.IndexOf("://", StringComparison.Ordinal) != c || l.IndexOf(' ') >= 0) return null; if (l.StartsWith("about:blank") || l.StartsWith("about:srcdoc")) return null; string p = l.Substring(c + 1).Trim('/');
            int cut = p.IndexOfAny(new[] { '?', '#' }); if (cut >= 0) p = p.Substring(0, cut); p = string.Join("/", p.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries)); if (p.Length == 0) return "now://settings";
            if (p == "settings" || p.StartsWith("settings/")) return "now://" + (Best(Sets, p.Length > 9 ? p.Substring(9) : "") ?? "settings");
            string own = Best(Names, p); if (own != null) return "now://" + own; if (about && !Diag.Contains(p)) return null; string n = new string(p.Split('/')[0].Where(x => x >= 'a' && x <= 'z' || x >= '0' && x <= '9' || x == '-' || x == '.').Take(40).ToArray()); return "now://" + (n.Length == 0 ? "settings" : "engine/" + n);
        }
        static string Best(Dictionary<string, string> m, string p) { while (true) { if (m.TryGetValue(p, out var v)) return v; int i = p.LastIndexOf('/'); if (i < 0) return null; p = p.Substring(0, i); } }
        /// <summary>페이지가 스스로 열 수 없는 주소인가 (우리 화면과 엔진 화면)</summary>
        public static bool Inner(string u) { string l = (u ?? "").TrimStart().ToLowerInvariant(); return l.StartsWith("now:") || l.StartsWith("connet:") || Of(l) is string o && o.StartsWith("now://"); }
        /// <summary>보이는 주소: 우리 화면은 connet://</summary>
        public static string Show(string u) => u != null && u.StartsWith("now://", StringComparison.OrdinalIgnoreCase) ? "connet://" + u.Substring(6) : u;
    }
}
