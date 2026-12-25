// 쓰던 내용이 있는 탭을 닫기 전에 한 번 묻기: 탭 하나 · 여러 개 · 창 · 끝내기 · 업데이트. 평범한 페이지는 묻지 않고 바로 닫음
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed partial class BrowserForm
    {
        public static Notes PrivateNotes;
        static readonly HashSet<Tab> _asking = new HashSet<Tab>(); bool _leaveOk;
        /// <summary>이 탭들을 없애도 되는지 페이지에 물어보고, 괜찮으면 go. whole: 창이나 앱 전체 (하나뿐이어도 창으로 물음)</summary>
        public static async void Leaving(BrowserForm w, List<Tab> l, Action go, bool whole = false, string yes = "닫기", Action no = null)
        {
            if (l.Any(_asking.Contains)) { no?.Invoke(); return; } if (!whole && l.Count == 1 && l[0].Ask?.Leave == true) { l[0].Win?.Select(l[0]); l[0].Win?.FocusPage(); return; } var q = l.Where(t => t.MayAsk).ToList(); if (q.Count == 0) { go(); return; }
            List<Tab> bad; foreach (var t in q) _asking.Add(t); try { var r = await Task.WhenAll(q.Select(t => t.Unsaved())); bad = q.Where((t, i) => r[i] && !t.Closed).ToList(); } finally { foreach (var t in q) _asking.Remove(t); }
            if (bad.Count == 0) { go(); return; } var b = bad[0]; w = w == null || w.IsDisposed ? b.Win : w;
            if (!whole && bad.Count == 1 && b.Win != null && !b.Win.IsDisposed && b.C != null) { b.Win.Select(b); b.AskLeave(ok => { if (ok) go(); else no?.Invoke(); }); return; }
            string names = string.Join("\n", bad.Take(5).Select(t => "· " + Cut(t.ShownTitle, 50))) + (bad.Count > 5 ? "\n" + I18n.F("그 밖에 {0}개", bad.Count - 5) : ""); if (w != null && !w.IsDisposed) { if (w.WindowState == FormWindowState.Minimized && !App.Quiet) w.Front(); if (!w.AskPlain(I18n.F("저장하지 않은 내용이 있는 탭이 {0}개 있습니다. 닫으면 쓰던 내용이 사라집니다.", bad.Count) + "\n\n" + names, yes)) { no?.Invoke(); return; } } go();
        }
        public void CloseTab(Tab t) { if (t == null || !Tabs.Contains(t)) return; Leaving(this, new List<Tab> { t }, () => CloseNow(t)); }
        /// <summary>메모리에서 내리기: 쓰던 내용이 있으면 먼저 물음</summary>
        public void DropTabs(List<Tab> l, Action then = null) => Leaving(this, l, () => { foreach (var t in l) if (!IsShown(t)) t.Discard(); then?.Invoke(); }, l.Count > 1, "내리기");
        /// <summary>창을 닫아도 되는가. 물어봐야 하면 false 를 주고, 괜찮다는 답을 들은 뒤 스스로 다시 닫음</summary>
        bool MayLeave() { if (_leaveOk) return true; var l = Tabs.ToList(); if (!l.Any(t => t.MayAsk)) return true; Leaving(this, l, () => { if (IsDisposed) return; _leaveOk = true; Close(); }, true); return false; }
    }

    public sealed partial class Tab
    {
        public bool Touched, Editing;   // Touched: 이 문서를 누르거나 글쇠를 친 적이 있음 (없으면 잃을 것도 없음)
        /// <summary>물어볼 필요가 있을 수 있는가 (바로 답함)</summary>
        public bool MayAsk => C != null && !Inside && !Closed && State == TabState.Live && (Touched || Dirty);
        // 페이지가 스스로 막는지(beforeunload) 살피고, 없으면 도우미가 본 쓰다 만 글. 진짜로 떠나는 것이 아니므로 창은 뜨지 않음
        const string Guard = "(()=>{try{if(!navigator.userActivation||navigator.userActivation.hasBeenActive){const e=document.createEvent('BeforeUnloadEvent');e.initEvent('beforeunload',false,true);window.dispatchEvent(e);if(e.defaultPrevented||typeof e.returnValue==='string'&&e.returnValue!=='')return true}}catch(_){}return !!(globalThis.__hn&&__hn.unsaved&&__hn.unsaved())})()";
        /// <summary>저장하지 않은 내용이 정말 있는가. 대답하지 않는 페이지는 0.7초만 기다림</summary>
        public async Task<bool> Unsaved()
        {
            if (!MayAsk) return false; if (Ask != null) return Dirty || Ask.Leave; var l = _ctxOrigin.Keys.Where(c => c != _content).Take(20).ToList(); if (_content != 0) l.Insert(0, _content); var all = l.Select(c => Eval(Guard, false, false, c)).Concat(_kids.Select(k => Probe(k.Sid))).ToArray(); var done = Task.WhenAll(all);
            if (await Task.WhenAny(done, Task.Delay(700)) != done) return Dirty || all.Any(x => x.Status == TaskStatus.RanToCompletion && x.Result is bool a && a); return done.Result.Any(x => x is bool b && b);
        }
        async Task<object> Probe(string sid) { var r = await CdpIn(sid, "Runtime.evaluate", MiniJson.O("expression", Guard, "returnByValue", true)); return r != null && r.O("result").TryGetValue("value", out var v) ? v : null; }
        /// <summary>이 탭 위에서 묻기 (나가기 · 머무르기)</summary>
        public void AskLeave(Action<bool> then)
        {
            Ask?.Done(false, null); PageAsk a = null; a = new PageAsk { Kind = CoreWebView2ScriptDialogKind.Beforeunload, Host = Filter.Urls.SafeIdn(Filter.Urls.Host(Url)), Text = I18n.T("쓰던 내용이 저장되지 않았을 수 있습니다. 이 탭을 닫을까요?"), Def = "", Count = 1, Leave = true }; bool said = false;
            a.Done = (ok, s) => { if (said) return; said = true; if (Ask == a) Ask = null; Touch("notice"); then(ok); }; Ask = a; Touch("notice");
        }
    }
}
