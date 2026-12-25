// 명령 줄 · 다른 창이 켜져 있는 브라우저에 부탁하는 일
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public static class Remote
    {
        public static bool OpenOk(string u) => Urls.IsWeb(u) || u.StartsWith("now://") || (u.StartsWith("file:///", StringComparison.OrdinalIgnoreCase) && ".htm .html .xhtml .svg .pdf .txt .json .xml .png .jpg .jpeg .gif .webp .avif .mp4 .webm .mp3 .md .mht .mhtml".Split(' ').Contains(Path.GetExtension(u.Split('?', '#')[0]).ToLowerInvariant()));
        public static async Task<Dictionary<string, object>> Do(Dictionary<string, object> q)
        {
            var ok = MiniJson.O("ok", true); Dictionary<string, object> Err(string s) => MiniJson.O("ok", false, "error", s); var w = App.Active; var t = w?.Cur; if (q.S("tab").Length > 0) { t = App.Tabs.FirstOrDefault(x => x.Id == q.S("tab")); if (t == null) return Err("no such tab"); }
            switch (q.S("cmd"))
            {
                case "open":
                {
                    var us = q.Strs("urls").Select(z => Own.Of(z) ?? (z.StartsWith("connet://", StringComparison.OrdinalIgnoreCase) ? "now://" + z.Substring(9) : z)).Where(OpenOk).ToList(); if (us.Count == 0 && q.Strs("urls").Count > 0) return Err("bad url"); bool priv = q.B("private"); Profile p = q.S("profile").Length > 0 ? Profile.All.FirstOrDefault(x => x.Id == q.S("profile") || x.Shown == q.S("profile")) : null; if (q.S("profile").Length > 0 && p == null) return Err("no such profile");
                    var f = q.B("window") || (priv && !App.Windows.Any(x => x.Private)) ? App.NewWindow(p ?? w?.Profile ?? Profile.All[0], priv) : priv ? App.Windows.First(x => x.Private) : (p == null ? w : App.Windows.FirstOrDefault(x => x.Profile == p && !x.Private) ?? App.NewWindow(p, false)); if (f == null || (f.Private && !priv)) f = App.Windows.FirstOrDefault(x => !x.Private) ?? App.NewWindow(p ?? Profile.All[0], false); var ids = new List<object>(); string box = q.S("container"); if (box.Length > 0) { var b = f.Profile.Boxes.FirstOrDefault(x => x.Id == box || x.Name == box); if (b == null) return Err("no such container"); box = b.Id; }
                    foreach (var u in us) ids.Add(f.Open(u, null, !q.B("background"), box).Id); if (us.Count == 0) { if (f.Tabs.Count == 0) f.Open(Tab.Start, null, true); } if (!q.B("background")) f.Front(); ok["tabs"] = ids; return ok;
                }
                case "status": { await Procs.Full(); var e = ListStore.Current; ok["version"] = Kit.Version; ok["engine"] = Web.RuntimeVersion() ?? ""; ok["windows"] = (double)App.Windows.Count; ok["tabs"] = (double)App.Tabs.Count(); ok["live"] = (double)App.Tabs.Count(x => x.State == TabState.Live); ok["asleep"] = (double)App.Tabs.Count(x => x.State == TabState.Asleep); ok["unloaded"] = (double)App.Tabs.Count(x => x.State == TabState.Off); ok["memoryMB"] = Math.Round(Procs.TotalMb, 1); ok["cpuPercent"] = Math.Round(Procs.TotalCpu, 1); ok["processes"] = (double)Procs.Rows.Count; ok["blocked"] = (double)Tab.TotalBlocked; ok["blockedSession"] = (double)Tab.SessionBlocked; ok["rules"] = (double)(e == null ? 0 : e.NetRules + e.CosRules); ok["requestMicros"] = Tab.ReqCount == 0 ? 0 : Math.Round(Tab.ReqMicros / Tab.ReqCount, 1); ok["requests"] = (double)Tab.ReqCount; ok["gameMode"] = GameMode.Active; ok["ramLimitMB"] = Opts.Num("ram.soft"); ok["cpuLimitPercent"] = Opts.Num("cpu.cap"); ok["limitedProcesses"] = (double)Governor.Limited; ok["downloads"] = (double)Downloads.Active; ok["startMs"] = Math.Round(App.StartMs); return ok; }
                case "tabs": ok["tabs"] = J.List(App.Windows.SelectMany((f, i) => f.Private ? new object[0] : f.Tabs.Where(x => !x.Private).Select(x => (object)MiniJson.O("id", x.Id, "window", (double)i, "url", x.Url, "title", x.ShownTitle, "active", f.Cur == x, "pinned", x.Pinned, "muted", x.Muted, "audible", x.Audible, "state", x.State.ToString().ToLowerInvariant(), "blocked", (double)x.Blocked)))); return ok;
                case "close": if (t == null) return Err("no tab"); t.Win.CloseTab(t); return ok; case "select": if (t == null) return Err("no tab"); t.Win.Select(t); t.Win.Front(); return ok; case "reload": t?.Reload(q.B("hard")); return ok; case "go": { string gu = Own.Of(q.S("url")) ?? (q.S("url").StartsWith("connet://") ? "now://" + q.S("url").Substring(9) : q.S("url")); if (t == null || !OpenOk(gu)) return Err("bad url"); t.Go(gu); return ok; }
                case "mute": if (t == null) return Err("no tab"); t.SetMute(q.B("on", true)); return ok; case "free": ok["tabs"] = (double)await Governor.FreeNow(); return ok; case "sleep": if (t == null) return Err("no tab"); ok["ok"] = await t.Sleep(); return ok; case "discard": if (t == null) return Err("no tab"); t.Discard(); return ok;
                case "set": if (q.S("key") == "pw.check") return Err("change this one on the passwords page"); if (!Opts.SetText(q.S("key"), q.S("value"))) return Err("bad key or value"); return ok; case "get": { var v = Opts.Get(q.S("key")); if (v == null) return Err("bad key"); ok["value"] = v; return ok; }
                case "game": Opts.Set("game", q.S("mode")); GameMode.Poll(); ok["active"] = GameMode.Active; return ok; case "lists": ok["failed"] = J.List(await ListStore.Update(true)); ok["rules"] = (double)(ListStore.Current?.NetRules + ListStore.Current?.CosRules ?? 0); return ok;
                case "shield": { var p = (t?.Profile ?? Profile.All[0]).Sites; string s = Psl.Site(q.S("site").Contains("/") ? Urls.Host(q.S("site")) : q.S("site").ToLowerInvariant()); if (s.Length == 0) return Err("site"); if (q.S("on").Length > 0) p.Set(s, "shield", q.S("on") == "default" ? null : q.S("on")); Tab.Rev++; ok["site"] = s; ok["shield"] = p.Shield(s); return ok; }
                case "bookmark": { if (!Urls.IsWeb(q.S("url"))) return Err("bad url"); var m = (w?.Profile ?? Profile.All[0]).Marks.Add(Bookmarks.Other, q.S("title").Length > 0 ? q.S("title") : Urls.Pretty(q.S("url")), q.S("url")); ok["id"] = m.Id; return ok; }
                case "nowapps": { if (q.B("network")) await NowWeb.Search(); var here = await Task.Run(() => NowWeb.Scan()); NowWeb.Local = here; ok["here"] = J.List(here.Select(x => (object)x.Json())); ok["network"] = J.List(NowWeb.Lan.Concat(NowWeb.Own()).Select(x => (object)x.Json())); return ok; }
                case "act": if (w == null || !Actions.Run(w, q.S("id"), q.S("arg"))) return Err("unknown action"); return ok; case "quit": App.Post(() => { if (App.Quiet && !q.B("ask")) App.QuitNow(); else App.Quit(); }); return ok; case "ping": return ok;
                default: return Test != null ? await Test(q) : Err("unknown command");
            }
        }
        /// <summary>시험용 명령 (--test 로 켰을 때만 있음)</summary>
        public static Func<Dictionary<string, object>, Task<Dictionary<string, object>>> Test;
    }
}
