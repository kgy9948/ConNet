// 사용자 스크립트의 GM_ 요청 처리. 스크립트에 적힌 권한(@grant · @connect)만 들어줌
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public static class Gm
    {
        public static readonly List<(Tab tab, int ctx, string key, string name)> Menu = new List<(Tab, int, string, string)>();
        public static void Handle(Tab t, Dictionary<string, object> m, int ctx)
        {
            var s = t.Profile.Scripts.All.FirstOrDefault(x => x.Id == m.S("id") && x.On && !x.Page); if (s == null) return; bool G(params string[] g) => g.Any(x => s.Grant.Contains(x));
            switch (m.S("t"))
            {
                case "set": if (G("GM_setValue", "GM.setValue") && m.S("k").Length < 500 && MiniJson.Write(m.TryGetValue("v", out var v) ? v : null).Length < 2000000 && s.Store.Count < 5000) { s.Store[m.S("k")] = v; if (!t.Private) t.Profile.Scripts.MarkDirty(); } break;
                case "del": s.Store.Remove(m.S("k")); if (!t.Private) t.Profile.Scripts.MarkDirty(); break;
                case "tab": if (G("GM_openInTab", "GM.openInTab") && Urls.IsWeb(m.S("u"))) t.Win?.Open(m.S("u"), t, !m.B("bg")); break;
                case "clip": if (G("GM_setClipboard", "GM.setClipboard") && t.Showing) try { Clipboard.SetText(m.S("x").Length == 0 ? " " : m.S("x")); } catch { } break;
                case "note": if (G("GM_notification", "GM.notification")) t.Win?.Toast(m.S("h") + (m.S("x").Length > 0 ? " — " + m.S("x") : "")); break;
                case "menu": if (G("GM_registerMenuCommand", "GM.registerMenuCommand")) { Menu.RemoveAll(x => x.tab == t && (x.ctx != ctx || x.key == m.S("k"))); if (Menu.Count < 300) Menu.Add((t, ctx, m.S("k"), m.S("n"))); } break;
                case "xhr": if (G("GM_xmlhttpRequest", "GM.xmlHttpRequest")) _ = Xhr(t, s, m, ctx); else Back(t, ctx, m.S("k"), MiniJson.O("err", "grant")); break;
            }
        }
        static void Back(Tab t, int ctx, string k, Dictionary<string, object> r) { r["done"] = true; _ = t.Eval("__gmBack(" + MiniJson.Write(k) + "," + MiniJson.Write(r) + ")", false, false, ctx); }
        static bool Allowed(Script s, string page, string url) { string h = Urls.Host(url); if (!Urls.IsWeb(url)) return false; if (Urls.IsLocal(h) && !s.Connect.Contains(h) && h != Urls.Host(page)) return false; return h == Urls.Host(page) || s.Connect.Any(c => c == "*" || c == h || h.EndsWith("." + c) || (c == "self" && h == Urls.Host(page))); }
        /// <summary>쿠키 없이 보내는 요청 (로그인 정보가 새지 않게). 넘어간 주소도 @connect 로 다시 확인</summary>
        static async Task Xhr(Tab t, Script s, Dictionary<string, object> m, int ctx)
        {
            string k = m.S("k"), u = m.S("u"), page = t.Url; if (!Allowed(s, page, u)) { Back(t, ctx, k, MiniJson.O("err", "@connect")); return; }
            try
            {
                using (var h = new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, AutomaticDecompression = System.Net.DecompressionMethods.GZip | System.Net.DecompressionMethods.Deflate }) using (var c = new HttpClient(h) { Timeout = TimeSpan.FromMilliseconds(Math.Max(1000, Math.Min(120000, m.N("to") > 0 ? m.N("to") : 60000))) })
                {
                    string method = m.S("m", "GET").ToUpperInvariant(); for (int hop = 0; hop < 6; hop++)
                    {
                        var rq = new HttpRequestMessage(new HttpMethod(method), u); if (m.S("d").Length > 0 && method != "GET" && method != "HEAD") rq.Content = new StringContent(m.S("d"), Encoding.UTF8, "application/x-www-form-urlencoded");
                        foreach (var x in m.O("hd")) { string n = x.Key, v = Convert.ToString(x.Value); if (n.IndexOfAny(new[] { '\r', '\n' }) >= 0 || v.IndexOfAny(new[] { '\r', '\n' }) >= 0) continue; if (n.Equals("content-type", StringComparison.OrdinalIgnoreCase)) { if (rq.Content != null) { rq.Content.Headers.Remove("Content-Type"); rq.Content.Headers.TryAddWithoutValidation("Content-Type", v); } } else if (!n.Equals("host", StringComparison.OrdinalIgnoreCase)) rq.Headers.TryAddWithoutValidation(n, v); }
                        if (rq.Headers.UserAgent.Count == 0) rq.Headers.TryAddWithoutValidation("User-Agent", "Mozilla/5.0");
                        var r = await c.SendAsync(rq); int st = (int)r.StatusCode; if (st >= 300 && st < 400 && r.Headers.Location != null) { u = new Uri(new Uri(u), r.Headers.Location).AbsoluteUri; if (!Allowed(s, page, u)) { Back(t, ctx, k, MiniJson.O("err", "@connect")); return; } if (st == 303) method = "GET"; continue; }
                        if ((r.Content.Headers.ContentLength ?? 0) > 50000000) { Back(t, ctx, k, MiniJson.O("err", "too big")); return; }
                        var b = await r.Content.ReadAsByteArrayAsync(); string text = ""; if (!m.B("bin")) { Encoding enc = Encoding.UTF8; try { var cs = r.Content.Headers.ContentType?.CharSet; if (!string.IsNullOrEmpty(cs)) enc = Encoding.GetEncoding(cs.Trim('"')); } catch { } text = enc.GetString(b); }
                        var o = MiniJson.O("status", (double)st, "st", r.ReasonPhrase ?? "", "url", u, "h", r.Headers.ToString() + r.Content.Headers, "x", text); if (m.B("bin")) o["b"] = Convert.ToBase64String(b); Back(t, ctx, k, o); return;
                    }
                    Back(t, ctx, k, MiniJson.O("err", "redirects"));
                }
            }
            catch (TaskCanceledException) { Back(t, ctx, k, MiniJson.O("err", "timeout")); }
            catch (Exception ex) { Back(t, ctx, k, MiniJson.O("err", ex.GetBaseException().Message)); }
        }
    }
}
