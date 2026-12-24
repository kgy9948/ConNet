// 탭의 페이지 고치기: 규칙을 페이지에 보내고, 고치는 화면이 하는 말을 받음. 이 사이트에 규칙이 없으면 페이지에 아무것도 넣지 않음
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        bool _fxOn; /// <summary>원래 모습으로 보는 중 (페이지를 떠날 때까지)</summary>
        public bool FixOff; public bool Fixing, FixNext;
        /// <summary>지금 주소의 규칙을 페이지에 적용</summary>
        public async Task FixSend(bool force = false)
        {
            if (Inside || C == null || _content == 0 || !force && !_fxOn && !Profile.HasFixes) return; var l = Profile.HasFixes && !FixOff && !Silent ? Profile.Fixes.For(Url) : new List<Fix>(); if (l.Count == 0 && !_fxOn && !force && !Fixing) return; int ctx = _content; _fxOn = l.Count > 0; string set = "__fx.set(" + MiniJson.Write(J.List(l.Select(f => (object)f.Json()))) + ")";
            var s = await Eval(l.Count == 0 && !Fixing ? "globalThis.__fx?" + set + ":0" : Res.Text("js/fix.js") + "\n;" + set, false, true, ctx) as Dictionary<string, object>; if (!Fixing || _content != ctx || C == null) return; if (FixOff) s = null;
            await Mine("globalThis.__fxe&&__fxe.sync(" + MiniJson.Write(MiniJson.O("n", (double)Profile.Fixes.For(Url).Count, "undo", (double)Profile.Fixes.UndoCount, "none", s.N("none"), "diff", s.N("diff"), "off", FixOff)) + ")");
        }
        static readonly string[] Words = { "숨기기", "글 바꾸기", "색", "더 넓게 고르기", "이 페이지만", "사이트 전체", "바꾸기", "취소", "글자", "바탕", "원래 색", "다 됐음", "되돌리기", "원래 모습", "고친 목록", "끝", "그림은 그대로 둡니다", "이 부분은 고칠 수 없습니다. 조금 옆을 눌러 보세요", "원래 모습입니다", "달라졌거나 찾지 못한 곳 {0}", "누르면 고르고, 끌면 옮깁니다" };
        /// <summary>고치기 시작. x, y = 먼저 골라 둘 곳 (페이지의 CSS px)</summary>
        public async Task FixStart(double x = -1, double y = -1)
        {
            if (Inside || C == null || !Urls.IsWeb(Url)) { Win?.Toast(I18n.T("웹 페이지에서 쓸 수 있습니다")); return; } if (Private) { Win?.Toast(I18n.T("비공개 탭에서는 고친 것을 남기지 않으므로 고칠 수 없습니다")); return; }
            Fixing = true; FixOff = false; await FixSend(true); var css = Skin.Cur.Css().O("c"); await Mine(Res.Text("js/fixedit.js").Replace("/*SEL*/null", Res.Text("js/sel.js")) + "(" + MiniJson.Write(Words.ToDictionary(w => w, w => (object)I18n.T(w))) + "," + MiniJson.Write(css) + "," + MiniJson.Write(Site) + "," + (x < 0 ? "null" : "[" + x.ToString(System.Globalization.CultureInfo.InvariantCulture) + "," + y.ToString(System.Globalization.CultureInfo.InvariantCulture) + "]") + ")"); await FixSend(true); Focus();
        }
        async Task FixSoon(int ctx) { for (int i = 0; i < 100 && Loading; i++) await Task.Delay(100); if (_content == ctx) await FixStart(); }
        public async void FixEnd() { if (!Fixing) return; Fixing = false; bool off = FixOff; FixOff = false; await Mine("globalThis.__fxe&&__fxe.end()"); if (off) await FixSend(true); }
        public void FixView(bool off) { FixOff = off; _ = FixSend(true); }
        void FixMsg(Dictionary<string, object> m)
        {
            if (!Fixing || Private) return; switch (m.S("op")) { case "set": { var r = m.O("r"); r["site"] = Site; if (Profile.Fixes.Put(r) == null) _ = FixSend(true); break; } case "undo": Profile.Fixes.Undo(); break; case "off": FixView(m.B("v")); break; case "list": Win?.Open("now://fixes/" + Site, null, true); break; case "end": FixEnd(); break; }
        }
    }
}
