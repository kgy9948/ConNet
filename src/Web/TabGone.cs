// 사라지는 탭: 보통 창 안의 한 탭만 저장 공간을 따로 쓰고, 시간이 지나거나 떠나면 닫히며 쿠키 · 기록 · 캐시를 남기지 않음. 거기서 연 탭은 같은 공간을 함께 씀
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Vanish
    {
        public readonly string Key = "gone-" + Guid.NewGuid().ToString("N").Substring(0, 10); public DateTime? Until; public bool Leave; /// <summary>시간을 정하지 않고 자기 안내도 띄우지 않음 (로그인 없이 보는 탭: 영상을 보는 중에 닫히지 않게)</summary>
        public bool Hush; public int Minutes; public DateTime AwayAt; public static readonly int[] Steps = { 5, 10, 30, 60, 180, 0 };
        static Timer _t; IEnumerable<Tab> Mine => App.Tabs.Where(t => t.Gone == this);
        public Vanish() { Set(Opts.Int("gone.min")); Leave = Opts.On("gone.leave"); if (_t == null) { _t = new Timer { Interval = 1000 }; _t.Tick += (s, e) => Tick(DateTime.UtcNow); } _t.Start(); }
        public void Set(int min) { Minutes = min; Until = min > 0 ? DateTime.UtcNow.AddMinutes(min) : (DateTime?)null; }
        /// <summary>같은 저장 공간을 쓰게 함 (거기서 연 탭 · 창)</summary>
        public static void Join(Tab t, Tab from) { if (from?.Gone == null || t.Url.StartsWith("now://") && t.Url != Tab.Start) return; t.Private = true; t.Gone = from.Gone; t.Box = from.Gone.Key; t.Gone.Say(t); }
        public static Tab Open(BrowserForm w, string url, bool front, Tab from = null) { var v = new Vanish(); var t = w.Open(Tab.Start, null, false, ""); t.Private = true; t.Gone = v; t.Box = v.Key; if (from != null && w.Tabs.Contains(from)) { w.Tabs.Remove(t); w.Tabs.Insert(w.Tabs.IndexOf(from) + 1, t); } v.Say(t); if (url != Tab.Start) t.Go(url); if (front) w.Select(t); else { w.Strip.Relayout(); if (w.Compact) w.Deck.Relayout(); _ = t.Ensure(); } return t; }
        /// <summary>남은 시간 (없으면 빈 글)</summary>
        public string Left { get { if (Until == null) return ""; var d = Until.Value - DateTime.UtcNow; int s = Math.Max(0, (int)Math.Ceiling(d.TotalSeconds)); return s < 60 ? I18n.F("{0}초", s) : s < 3600 ? I18n.F("{0}분", (s + 59) / 60) : I18n.F("{0}시간 {1}분", s / 3600, s % 3600 / 60); } }
        string Text => (Until != null ? I18n.F("사라지는 탭  ·  {0} 뒤에 닫힘", Left) : Leave ? I18n.T("사라지는 탭  ·  떠나면 닫힘") : I18n.T("사라지는 탭  ·  닫으면 모두 지워짐")) + (Until != null && Leave ? I18n.T(", 떠나도 닫힘") : "");
        public void Say(Tab t)
        {
            if (Hush) { if (t.Bars.RemoveAll(x => x.Id == "keep-gone") > 0) t.Touch("bars"); return; } string s = Text; var b = t.Bars.FirstOrDefault(x => x.Id == "keep-gone"); if (b != null && b.Text == s) return; if (b == null) t.Bars.Insert(0, b = new Bar { Id = "keep-gone", Icon = Ic.Timer, Closed = () => App.Post(() => { if (!t.Closed) t.Gone?.Say(t); }), Buttons = new (string, Action, bool)[] { (I18n.T("닫는 때"), () => Menu(t), false), (I18n.T("보통 탭으로 남기기"), () => _ = Keep(t), true) } }); b.Text = s; t.Touch("bars");
        }
        void Menu(Tab t)
        {
            var w = t.Win; if (w == null) return; var m = new Menu(w); foreach (var n in Steps) { int k = n; m.Add(k == 0 ? I18n.T("시간 정하지 않음") : k < 60 ? I18n.F("{0}분 뒤", k) : I18n.F("{0}시간 뒤", k / 60), () => { Set(k); Opts.Set("gone.min", (double)k); All(); }, null, null, true, Minutes == k); } m.Sep(); m.Add("다른 탭으로 가면 닫기", () => { Leave = !Leave; Opts.Set("gone.leave", Leave); All(); }, null, null, true, Leave); m.Add("지금 닫기", () => End(), Ic.Stop); m.Pop(Cursor.Position);
        }
        void All() { foreach (var t in Mine.ToList()) Say(t); }
        /// <summary>주소와 보던 자리만 보통 탭으로. 로그인과 쿠키는 가져오지 않음</summary>
        public static async System.Threading.Tasks.Task<Tab> Keep(Tab t) { double y = t.C != null && !t.IsStart && await t.Mine("scrollY") is double v ? v : t.ScrollY; var w = t.Win; if (w == null || t.Closed) return null; if (t.IsStart || !Urls.IsWeb(t.Url)) { w.CloseTab(t); return null; } var n = w.Open(t.Url, null, false, ""); n.ScrollY = (int)y; n.Title = t.Title; w.Tabs.Remove(n); w.Tabs.Insert(w.Tabs.IndexOf(t), n); if (w.Cur == t) w.Select(n); w.CloseNow(t); w.Toast(I18n.T("보통 탭으로 다시 열었습니다. 로그인은 가져오지 않습니다")); return n; }
        public void End() { foreach (var t in Mine.ToList()) t.Win?.CloseNow(t); }
        public static void Tick(DateTime now)
        {
            var l = App.Tabs.Where(t => t.Gone != null).Select(t => t.Gone).Distinct().ToList(); if (l.Count == 0) { _t?.Stop(); return; }
            foreach (var v in l) { bool shown = v.Mine.Any(t => t.Win != null && t.Win.IsShown(t)); if (shown || !v.Leave) v.AwayAt = default; else if (v.AwayAt == default) v.AwayAt = now; if (v.Until != null && now >= v.Until || v.AwayAt != default && (now - v.AwayAt).TotalSeconds >= 8) { v.End(); continue; } v.All(); if (v.Until != null && (v.Until.Value - now).TotalSeconds < 62) foreach (var w in v.Mine.Select(t => t.Win).Where(w => w != null).Distinct().ToList()) { w.Strip.Invalidate(); if (w.Compact) w.Deck.Invalidate(); } }
        }
        /// <summary>그 공간을 쓰던 마지막 탭이 닫힐 때: 엔진의 프로필째로 지움</summary>
        public void Bye(Tab t) { try { if (t.C == null || t.Inside || Downloads.Busy(t.C) || Mine.Any(x => x != t)) return; t.C.CoreWebView2.Profile.Delete(); } catch (Exception ex) { Kit.Log("사라지는 탭 지우기: " + ex.Message); } }
        /// <summary>엔진을 켜기 전에: 갑자기 꺼져 남은 폴더를 지움</summary>
        public static async void Sweep(string engine)
        {
            var l = new List<string>(); try { foreach (var b in Directory.GetDirectories(engine)) l.AddRange(Directory.GetDirectories(b, "*gone-*")); } catch { }   // 켤 때 이미 있던 것만: 그 뒤에 생긴 것은 지금 쓰는 것
            for (int n = 0; n < 12 && l.Count > 0; n++) { if (n > 0) await System.Threading.Tasks.Task.Delay(n < 5 ? 1500 : 30000); foreach (var d in l.ToList()) try { if (Directory.Exists(d)) Directory.Delete(d, true); l.Remove(d); } catch (Exception ex) { if (n == 11) Kit.Log("남은 폴더: " + ex.Message); } }   // 앞서 죽은 엔진이 아직 붙잡고 있으면 조금 뒤에 다시
        }
    }
    public sealed partial class Tab { public Vanish Gone; /// <summary>탭 줄에 보일 이름: 사라지는 탭은 남은 시간이 앞에</summary>
        public string BarTitle => Gone == null ? ShownTitle : (Gone.Until != null ? Gone.Left + " · " : "") + (IsStart ? I18n.T("사라지는 탭") : ShownTitle); }
}
