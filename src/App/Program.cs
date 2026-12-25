// ConNet: 시작 · 명령 줄
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    internal static class Program
    {
        [STAThread]
        static int Main(string[] args)
        {
            Kit.Meta = new AppMeta { Name = "ConNet", Repo = "kgy9948/ConNet", Brand = Skin.Brand, BrandDark = Skin.Hex("#6993EA"), DescKo = "빠르고 가벼운 나만의 웹 브라우저", DescEn = "A light, fully adjustable web browser", SelfUpdate = true, ExtraThemes = false, Cli = true, UpdateKo = "브라우저가 잠깐 닫혔다가 열려 있던 탭과 함께 다시 열립니다. 개인 창의 탭은 되살아나지 않고, 받던 파일은 다시 켜진 뒤 처음부터 다시 받습니다.", UpdateEn = "The browser closes for a moment and comes back with your tabs. Private windows are not restored; running downloads start again from the beginning." };
            if (Updater.HandleApplyUpdate(args)) return 0;
            int sep = Array.IndexOf(args, "--"); var a = (sep >= 0 ? args.Take(sep) : args).ToList(); var urls = new List<string>();
            // 기본 브라우저로 불릴 때: "--" 뒤는 무조건 주소 하나 (주소에 숨긴 옵션이 실행되지 않게)
            if (sep >= 0) urls.AddRange(args.Skip(sep + 1)); string data = Cli.Opt(a, "--data"); if (data != null) Paths.Override(data);
            bool quiet = Cli.Flag(a, "--quiet-ui"); App.Quiet = quiet && data != null; if (Cli.Flag(a, "--test") && data != null) Tests.Hook();
            bool priv = Cli.Flag(a, "--private"); string first = a.Count > 0 ? a[0] : ""; if (first == "--unregister") { Shell.Unregister(); return 0; }
            if (first == "--help" || first == "-h" || first == "/?") return CliMain(new List<string> { "help" }); if (first.Length > 0 && !first.StartsWith("--") && Urls.FromInput(first) == null && !File.Exists(first)) return CliMain(a);
            foreach (var x in a.Where(x => !x.StartsWith("--"))) urls.Add(x); urls = urls.Select(Fix).Where(u => u != null).ToList();
            if (!App.First()) { Allow(); var r = App.Ask(MiniJson.O("cmd", "open", "urls", J.List(urls), "private", priv, "window", urls.Count == 0 && !priv)); if (r != null) return r.B("ok") ? 0 : 1; if (!WaitFirst()) return 1; }
            SyncOpts.Watch(); App.Run(urls, priv); return 0;
        }
        static bool WaitFirst() { for (int i = 0; i < 20; i++) { Thread.Sleep(250); if (App.First()) return true; } return false; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid); static void Allow() { try { AllowSetForegroundWindow(-1); } catch { } }
        static string Fix(string s) { s = s.Trim().Trim('"'); if (File.Exists(s)) try { s = new Uri(Path.GetFullPath(s)).AbsoluteUri; } catch { return null; } s = Urls.FromInput(s) ?? s; return Remote.OpenOk(s) ? s : null; }

        // ═══ 명령 줄 ═══
        static int CliMain(List<string> argv)
        {
            Cli.Begin(); I18n.Init(Opts.Str("lang")); var a = Cli.Parse(argv.ToArray()); string cmd = a.Count > 0 ? a[0].ToLowerInvariant() : "help"; if (a.Count > 0) a.RemoveAt(0); string A(int i) => i < a.Count ? a[i] : "";
            Dictionary<string, object> Ask(Dictionary<string, object> q, bool start = false) { var r = App.Ask(q, 20000); if (r != null || !start) return r; System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Exe(), Paths.Overridden ? "--data " + Kit.Quote(Paths.Data) + (App.Quiet ? " --quiet-ui" : "") : "") { UseShellExecute = false }); for (int i = 0; i < 40; i++) { Thread.Sleep(300); if (App.Ask(MiniJson.O("cmd", "ping"), 1000) != null) return App.Ask(q, 20000); } return null; }
            int Out(Dictionary<string, object> r, Action<Dictionary<string, object>> show = null) { if (r == null) { if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", false, "error", "not running")); else Cli.Err("ConNet 이 켜져 있지 않습니다."); return 3; } if (Cli.Json) Cli.JsonOut(r); else if (!r.B("ok")) Cli.Err(r.S("error")); else show?.Invoke(r); return r.B("ok") ? 0 : 1; }
            switch (cmd)
            {
                case "open": { bool pr = Cli.Flag(a, "--private"), win = Cli.Flag(a, "--window"), bg = Cli.Flag(a, "--background"); string box = Cli.Opt(a, "--container"), pf = Cli.Opt(a, "--profile"); var us = a.Select(Fix).ToList(); if (us.Any(u => u == null)) { Cli.Err("열 수 없는 주소입니다."); return 2; } return Out(Ask(MiniJson.O("cmd", "open", "urls", J.List(us), "private", pr, "window", win, "background", bg, "container", box ?? "", "profile", pf ?? ""), true)); }
                case "status": return Out(Ask(MiniJson.O("cmd", "status")), r => { Cli.Out(I18n.F("탭 {0}개 (켜짐 {1} · 재움 {2} · 내려둠 {3})", r.N("tabs"), r.N("live"), r.N("asleep"), r.N("unloaded"))); Cli.Out(I18n.F("메모리 {0} MB · CPU {1}% · 프로세스 {2}개", r.N("memoryMB"), r.N("cpuPercent"), r.N("processes"))); Cli.Out(I18n.F("막은 요청 {0} · 규칙 {1}", r.N("blocked"), r.N("rules"))); Cli.Out(I18n.T("게임 모드") + ": " + I18n.T(r.B("gameMode") ? "켜짐" : "꺼짐")); });
                case "nowapps": return Out(Ask(MiniJson.O("cmd", "nowapps", "network", A(0) == "network")), r => Cli.Table(new[] { I18n.T("이름"), I18n.T("기기"), I18n.T("주소") }, r.Objs("here").Concat(r.Objs("network")).Select(t => (IList<string>)new[] { t.S("name"), t.B("here") ? I18n.T("이 PC") : t.S("device"), t.S("url") }).ToList()));
                case "tabs": return Out(Ask(MiniJson.O("cmd", "tabs")), r => Cli.Table(new[] { "ID", I18n.T("상태"), I18n.T("제목"), I18n.T("주소") }, r.Objs("tabs").Select(t => (IList<string>)new[] { t.S("id"), t.S("state"), t.S("title").Length > 40 ? t.S("title").Substring(0, 40) + "…" : t.S("title"), t.S("url") })));
                case "close": case "select": case "reload": case "sleep": case "discard": return Out(Ask(MiniJson.O("cmd", cmd, "tab", A(0)))); case "mute": case "unmute": return Out(Ask(MiniJson.O("cmd", "mute", "tab", A(0), "on", cmd == "mute"))); case "go": return Out(Ask(MiniJson.O("cmd", "go", "url", Fix(A(0)) ?? "", "tab", A(1))));
                case "free": return Out(Ask(MiniJson.O("cmd", "free")), r => Cli.Out(I18n.F("탭 {0}개를 내렸습니다", r.N("tabs")))); case "game": return Out(Ask(MiniJson.O("cmd", "game", "mode", A(0).Length > 0 ? A(0) : "auto")), r => Cli.Out(I18n.T("게임 모드") + ": " + I18n.T(r.B("active") ? "켜짐" : "꺼짐")));
                case "shield": return Out(Ask(MiniJson.O("cmd", "shield", "site", A(0), "on", A(1))), r => Cli.Out(r.S("site") + ": " + I18n.T(r.B("shield") ? "켜짐" : "꺼짐"))); case "lists": return Out(App.Ask(MiniJson.O("cmd", "lists"), 120000), r => Cli.Out(I18n.F("규칙 {0}개", r.N("rules")))); case "bookmark": return Out(Ask(MiniJson.O("cmd", "bookmark", "url", Fix(A(0)) ?? "", "title", A(1)))); case "action": return Out(Ask(MiniJson.O("cmd", "act", "id", A(0)))); case "quit": return Out(Ask(MiniJson.O("cmd", "quit")));
                case "get": { var v = Opts.Get(A(0)); if (v == null) { Cli.Err("없는 설정입니다."); return 2; } if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", true, "value", v)); else Console.WriteLine(v is bool b ? (b ? "on" : "off") : Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture)); return 0; }
                case "set": { var r = Ask(MiniJson.O("cmd", "set", "key", A(0), "value", A(1))); if (r == null) r = MiniJson.O("ok", A(0) != "pw.check" && Opts.SetText(A(0), A(1)), "error", "bad key or value"); return Out(r); }
                case "settings": if (Cli.Json) Cli.JsonOut(Opts.All.Keys.ToDictionary(k => k, k => Opts.Get(k))); else Cli.Table(new[] { "key", "value" }, Opts.All.Keys.OrderBy(k => k).Select(k => (IList<string>)new[] { k, Convert.ToString(Opts.Get(k)).Replace("\n", " ") })); return 0;
                case "version": if (Cli.Json) Cli.JsonOut(MiniJson.O("ok", true, "version", Kit.Version, "engine", Web.RuntimeVersion() ?? "")); else Cli.Out("ConNet " + Kit.Version + "  (WebView2 " + (Web.RuntimeVersion() ?? "-") + ")"); return 0;
                case "help": Help(); return 0; default: Cli.Err(I18n.F("알 수 없는 명령: {0}", cmd)); Help(); return 2;
            }
        }
        /// <summary>connet.com(콘솔 사본)에서 창을 켤 때는 exe 로</summary>
        static string Exe() { string e = Path.ChangeExtension(Kit.ExePath, ".exe"); return File.Exists(e) ? e : Kit.ExePath; }
        static void Help() { Cli.Out("connet open <주소…> [--private] [--window] [--background] [--container 이름] [--profile 이름]\nconnet nowapps [network]\nconnet status · tabs · select|close|reload|sleep|discard|mute <탭 ID>\nconnet free · game on|off|auto · shield <사이트> on|off|default · lists\nconnet bookmark <주소> [제목] · get <설정> · set <설정> <값> · settings · action <이름> · quit · version\n모든 명령에 --json 을 붙일 수 있습니다."); }
    }
}
