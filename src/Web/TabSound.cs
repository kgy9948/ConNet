// 소리 나누기: 탭마다 크기 · 좌우 · 빠르기, 다른 탭이 소리를 낼 때 줄이기, 모두 멈추기. 손대지 않은 탭에는 아무것도 넣지 않음
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        public int Vol = 100, Bal; public double Rate = 1; public bool Lead, Ducked, SndNo; public DateTime HeardAt; public int Halted; static readonly string SndKey = "_" + Guid.NewGuid().ToString("N").Substring(0, 12); bool _sndIn; public bool SndIn => _sndIn;
        public bool SndOn => Vol != 100 || Bal != 0 || Rate != 1 || Ducked; static string Js(double v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>모든 틀(다른 사이트의 플레이어까지)에서 실행</summary>
        async Task<(int n, int p, int was, int no, int did)> Snd(string o)
        {
            if (Inside || C == null) return default; if (!_wall && !_kidsOn) { _kidsOn = true; await Cdp("Target.setAutoAttach", AttachArgs); await Task.Delay(150); } string js = "(" + Res.Text("js/snd.js").Trim() + ")(" + MiniJson.Write(SndKey) + "," + o + ")"; int n = 0, p = 0, was = 0, no = 0, did = 0; _sndIn = _sndEver = true;
            foreach (var sid in new string[] { null }.Concat(_kids.Select(k => k.Sid)).Distinct().Take(30).ToList()) { var r = await CdpIn(sid, "Runtime.evaluate", MiniJson.O("expression", js, "returnByValue", true, "userGesture", true)); var v = r?.O("result").O("value"); if (v == null) continue; n += (int)v.N("n"); p += (int)v.N("p"); was += (int)v.N("was"); no += (int)v.N("no"); did += (int)v.N("did"); } return (n, p, was, no, did);
        }
        string SndArg => "{set:{v:" + Js(Vol / 100.0 * (Ducked ? Opts.Num("snd.ducklevel") / 100 : 1)) + ",b:" + Js(Bal / 100.0) + ",r:" + Js(Rate) + "}}";
        /// <summary>지금 값을 페이지에 적용. 모두 처음 값이고 넣은 적도 없으면 아무 일도 하지 않음</summary>
        public async Task SndSend() { if (!SndOn && !_sndIn) return; var r = await Snd(SndArg); if (Bal != 0) { await Task.Delay(300); r = await Snd("{}"); } SndNo = Bal != 0 && r.no > 0; Sound.Tell(); }
        /// <summary>새 문서: 값이 있을 때만 다시 넣음</summary>
        void SndLoad(bool back) { _sndIn = back && _sndEver; Halted = 0; SndNo = false; if (SndOn || _sndIn) _ = SndSend(); } bool _sndEver;
        /// <summary>나중에 생긴 다른 사이트의 틀에도</summary>
        async void SndKid() { if (!SndOn) return; await Task.Delay(1200); if (!_closed && C != null && SndOn) await SndSend(); }
        public async Task<int> SndStop() { var r = await Snd("{stop:1}"); Halted = r.was; await Task.Delay(App.Quiet ? 50 : 900); if (Audible && !Muted && C != null) { SetMute(true); _byUs = true; } return r.did; }
        bool _byUs; public async Task SndGo() { Halted = 0; if (_byUs) { _byUs = false; SetMute(false); } if (C != null) await Snd("{go:1}"); }
    }

    public static class Sound
    {
        static bool _on; static readonly List<Tab> _stopped = new List<Tab>(); public static bool Stopped => _stopped.Any(t => !t.Closed && (t.Halted > 0 || t.Muted));
        public static IEnumerable<Tab> All => App.Tabs.Concat(App.Windows.SelectMany(w => new[] { w.Side.WebTab, w.PeekV.T })).Where(t => t != null && !t.Inside && !t.Closed).Distinct();
        public static List<Tab> List => All.Where(t => t.C != null && (t.Audible || t.HeardAt != default || t.Halted > 0) || t.Vol != 100 || t.Bal != 0 || t.Rate != 1 || t.Muted).OrderByDescending(t => t.Audible).ThenByDescending(t => t.HeardAt).ToList();
        /// <summary>어느 탭의 소리가 나기 시작하거나 그침</summary>
        public static void Changed(Tab t) { if (t.Inside || t.Silent) return; if (t.Audible) { MixerLabel.Refresh(); t.HeardAt = DateTime.UtcNow; if (t.SndOn) _ = t.SndSend(); } Duck(); Tell(); }
        /// <summary>둘 이상이 함께 소리를 내면 하나만 그대로: 사용자가 고른 탭, 없으면 가장 나중에 시작한 탭</summary>
        public static void Duck()
        {
            var on = Opts.On("snd.duck") ? All.Where(t => t.Audible && !t.Muted).ToList() : new List<Tab>(); var lead = on.Count < 2 ? null : on.FirstOrDefault(t => t.Lead) ?? on.OrderByDescending(t => t.HeardAt).First(); foreach (var t in All.ToList()) { bool d = lead != null && t != lead && on.Contains(t); if (t.Ducked == d) continue; t.Ducked = d; _ = t.SndSend(); }
        }
        public static void Again() { foreach (var t in All.Where(t => t.Ducked).ToList()) _ = t.SndSend(); Duck(); }
        public static void Tell() { if (_on) return; _on = true; App.Post(() => { _on = false; foreach (var w in App.Windows) foreach (var x in w.Tabs.Concat(new[] { w.Side.WebTab })) if (x != null && x.C != null && x.Inside && x.Url.StartsWith("now://sound")) Bridge.Push(x, "sound", true); }); }
        public static async Task<int> StopAll() { _stopped.Clear(); var l = All.Where(t => t.C != null && (t.Audible || t.HeardAt != default || t.Floating)).ToList(); int n = 0; foreach (var r in await Task.WhenAll(l.Select(async t => { bool m = t.Muted; int k = await t.SndStop(); if (k > 0 || t.Muted != m) _stopped.Add(t); return k > 0 || t.Muted != m ? 1 : 0; }))) n += r; Tell(); return n; }
        public static async Task GoAll() { var l = _stopped.Where(t => !t.Closed).ToList(); _stopped.Clear(); foreach (var t in l) { if (t.Halted > 0) await t.SndGo(); else await t.SndGo(); } Tell(); }
    }
}
