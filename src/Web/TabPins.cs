// 탭의 나중에 볼 자리 · 붙인 쪽지: 자리를 읽어 두고, 쪽지를 페이지 위에 보여 줌. 이 페이지에 쪽지가 없으면 페이지에 아무것도 넣지 않음
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        bool _pinOn; public string PinShow; bool PinOk() { if (Inside || C == null || !Urls.IsWeb(Url)) { Win?.Toast(I18n.T("웹 페이지에서 쓸 수 있습니다")); return false; } if (Private) { Win?.Toast(I18n.T("비공개 탭의 페이지는 남기지 않습니다")); return false; } return true; }
        /// <summary>막 열린 페이지: 도우미가 들어갈 때까지 잠깐 기다림</summary>
        async Task Helper() { for (int i = 0; i < 30 && _content == 0 && C != null && !_closed; i++) await Task.Delay(100); }
        async Task<Dictionary<string, object>> Here(string kind, double x, double y) { double w = Math.Max(1, Pane?.Width ?? 1), h = Math.Max(1, Pane?.Height ?? 1); string js = "(" + Res.Js("here") + ")(" + MiniJson.Write(kind) + "," + Num(x) + "*innerWidth/" + Num(w) + "," + Num(y) + "*innerHeight/" + Num(h) + ")"; for (int i = 0; i < 3; i++) { await Helper(); if (await Mine(js) is Dictionary<string, object> r) return r; if (C == null) break; await Task.Delay(250); } return null; }
        /// <summary>지금 읽던 자리를 남김. 이미 남긴 페이지면 새 자리로 바꿈</summary>
        public async Task<Pin> KeepSpot()
        {
            if (!PinOk()) return null; string u = Url, tt = Title; var s = await Here("later", 0, 0); if (s == null || C == null) { Win?.Toast(I18n.T("이 페이지의 자리를 읽지 못했습니다")); return null; } bool had = Profile.Pins.Later(u) != null; var p = Profile.Pins.Add("later", u, tt, s); if (p == null) return null;
            string wh = p.Where; Win?.Toast(I18n.T(had ? "읽던 자리를 새로 남겼습니다" : "나중에 볼 자리로 남겼습니다") + (wh.Length > 0 ? "  ·  " + wh : ""), I18n.T("보기"), () => Win?.Open("now://later", null, true)); return p;
        }
        /// <summary>고른 글이나 누른 곳에 쪽지 붙이기. x, y 는 창 안의 자리 (없으면 화면 가운데쯤)</summary>
        public async Task PinNote(double x = -1, double y = -1)
        {
            if (!PinOk()) return; string u = Url, tt = Title; if (x < 0) { x = (Pane?.Width ?? 0) * .4; y = (Pane?.Height ?? 0) * .4; } var s = await Here("note", x, y); if (s == null || C == null || Url != u) { Win?.Toast(I18n.T("이 페이지의 자리를 읽지 못했습니다")); return; }
            string q = s.S("q"); NoteAsk(I18n.T("쪽지 붙이기"), q.Length > 0 ? "“" + (q.Length > 90 ? q.Substring(0, 90) + "…" : q) + "”" : I18n.T("누른 자리에 붙입니다"), "", I18n.T("붙이기"), t => { if (t.Trim().Length > 0) Profile.Pins.Add("note", u, tt, s, t); });
        }
        /// <summary>쪽지 쓰는 칸 (페이지 밖이라 페이지가 글을 볼 수 없음). 쓰던 중에 페이지가 바뀌어도 쓴 글은 남김</summary>
        void NoteAsk(string head, string about, string text, string okText, Action<string> done)
        {
            Ask?.Done(false, null); PageAsk a = null; a = new PageAsk { Kind = CoreWebView2ScriptDialogKind.Prompt, Host = "", Head = head, OkText = okText, Text = about, Def = text, Typed = text, Multi = true }; a.Done = (ok, s) => { if (Ask == a) Ask = null; if (ok || s == null && a.Typed.Trim().Length > 0 && a.Typed != text) done((s ?? a.Typed).Replace("\r\n", "\n")); Touch("notice"); }; Ask = a; Touch("notice");
        }
        public async Task PinSend(bool force = false)
        {
            if (Inside || C == null || _content == 0 || !force && !_pinOn && !Profile.HasPins) return; var l = Profile.HasPins && !Private && !Silent ? Profile.Pins.Notes(Url) : new List<Pin>(); if (l.Count == 0 && !_pinOn) return; int ctx = _content; _pinOn = l.Count > 0; var words = MiniJson.O("open", I18n.T("쪽지 펴기"), "edit", I18n.T("고치기"), "fold", I18n.T("접기"), "del", I18n.T("떼기"), "lost", I18n.T("붙였던 글을 페이지에서 찾지 못했습니다"), "move", I18n.T("끌어서 옮기기"));
            await Eval("(globalThis.__pn" + (l.Count > 0 ? "=globalThis.__pn||(" + Res.Js("pins") + ")(o=>__hn.say('pn',o))" : "||{set(){}}") + ").set(" + MiniJson.Write(J.List(l.Select(p => (object)p.Json()))) + "," + MiniJson.Write(Skin.Cur.Css().O("c")) + "," + MiniJson.Write(words) + ")", false, true, ctx);
            string id = PinShow; if (id != null && l.Any(p => p.Id == id)) { PinShow = null; await Task.Delay(300); await Mine("__pn.show(" + MiniJson.Write(id) + ")"); }
        }
        void PinMsg(Dictionary<string, object> m)
        {
            if (Private) return; var ps = Profile.Pins; var p = ps.Get(m.S("id")); if (p == null || p.K != "note" || !Follows.Same(p.Url, Url)) return; switch (m.S("op")) { case "shut": ps.Shut(p.Id, m.B("v")); break; case "move": ps.Move(p.Id, m.N("dx"), m.N("dy")); break; case "del": ps.Remove(new[] { p.Id }); Win?.Toast(I18n.T("쪽지를 뗐습니다"), I18n.T("되돌리기"), () => ps.Undo()); break; case "edit": NoteAsk(I18n.T("쪽지 고치기"), p.Spot.S("q").Length > 0 ? "“" + p.Spot.S("q") + "”" : p.Title, p.Text, I18n.T("저장"), t => ps.Edit(p.Id, t)); break; }
        }
        /// <summary>목록에서 열기: 열려 있는 탭이 있으면 그 탭에서</summary>
        public static void PinOpen(BrowserForm w, Profile pf, Pin p)
        {
            if (w == null || p == null) return; if (w.Private || w.Profile != pf) w = App.Windows.FirstOrDefault(x => !x.Private && x.Profile == pf) ?? App.NewWindow(pf, false); var t = w.Tabs.FirstOrDefault(x => x.C != null && !x.Private && !x.Loading && Follows.Same(x.Url, p.Url)); bool live = t != null; if (live) w.Select(t); else t = w.Open(p.Url, null, true);
            if (p.K == "note") { t.PinShow = p.Id; if (live) _ = t.PinSend(true); } else { if (live) _ = t.SpotShow(p.Spot); else t.SpotNow = p.Spot; string id = p.Id; w.Toast(I18n.T("읽던 자리로 갑니다"), I18n.T("목록에서 빼기"), () => pf.Pins.Remove(new[] { id })); }
        }
    }
}
