// 탭 여러 개 고르기 (Ctrl · Shift + 누름)와 한꺼번에 닫기, 한 번에 되돌리기
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using NowKit;

namespace ConNet
{
    public sealed partial class BrowserForm
    {
        public static Keys? FakeMods; public static Keys Mods => FakeMods ?? ModifierKeys; Tab _pickFrom, _setCur; bool _pickNote; string _set = "";
        public int Picked => Strip.Sel.Count > 1 ? VisibleTabs().Count(Strip.Sel.Contains) : 0; public bool IsPicked(Tab t) => Strip.Sel.Count > 1 && Strip.Sel.Contains(t);
        /// <summary>이 탭에 한 일이 닿는 탭들: 고른 것 가운데 하나면 고른 것 모두, 아니면 이 탭만</summary>
        public List<Tab> PickOf(Tab t) { var l = IsPicked(t) ? VisibleTabs().Where(Strip.Sel.Contains).ToList() : null; return l != null && l.Count > 1 ? l : new List<Tab> { t }; }
        /// <summary>고르는 누름이면 true. order: 화면에 보이는 차례 (Shift 로 이어 고르기)</summary>
        public bool PickClick(Tab t, List<Tab> order)
        {
            var sel = Strip.Sel; var k = Mods; if ((k & Keys.Control) != 0) { if (sel.Count == 0 && Cur != null) sel.Add(Cur); if (!sel.Remove(t)) sel.Add(t); _pickFrom = t; PicksChanged(); return true; }
            if ((k & Keys.Shift) == 0) return false; int a = order.IndexOf(_pickFrom != null && order.Contains(_pickFrom) ? _pickFrom : Cur), b = order.IndexOf(t); sel.Clear(); if (a >= 0 && b >= 0) for (int i = Math.Min(a, b); i <= Math.Max(a, b); i++) sel.Add(order[i]); PicksChanged(); return true;
        }
        public void PickFrom(Tab t) => _pickFrom = t;
        public void Unpick() { if (Strip.Sel.Count == 0) return; Strip.Sel.Clear(); PicksChanged(); }
        /// <summary>고른 것이 바뀜: 탭 줄 가까이에 몇 개인지와 닫기 단추</summary>
        void PicksChanged()
        {
            Strip.Invalidate(); if (Compact) Deck.Invalidate(); if (Views.Visible) Views.Invalidate(); int n = Picked; if (n < 2) { if (_pickNote) { _pickNote = false; _toast.Off(); } return; }
            Toast(I18n.F("탭 {0}개 선택", n), I18n.T("닫기"), () => ClosePicked(null), 600000, true); _pickNote = true;
        }
        /// <summary>단축키 · × · 가운데 단추 · Delete: 고른 탭이면 모두. 고정한 탭은 메뉴에서만</summary>
        public void ClosePicked(Tab t)
        {
            var l = t == null ? VisibleTabs().Where(Strip.Sel.Contains).ToList() : PickOf(t); if (l.Count == 0) return; if (l.Count == 1) { CloseTab(l[0]); return; }
            int pins = l.Count(x => x.Pinned); l.RemoveAll(x => x.Pinned); if (l.Count == 0) { Toast(I18n.T("고정한 탭은 오른쪽 단추 메뉴에서 닫을 수 있습니다")); return; } CloseMany(l, pins);
        }
        public void CloseMany(List<Tab> l, int left = 0)
        {
            if (l.Count == 0) return; if (l.Count > 8 && Opts.On("confirm.closemany") && !App.Quiet && !Dialogs.Confirm(this, I18n.F("탭 {0}개를 닫을까요?", l.Count), "닫기", "취소")) return;
            Leaving(this, l, () => CloseSet(l, left), l.Count > 1);
        }
        void CloseSet(List<Tab> l, int left)
        {
            l = Tabs.Where(l.Contains).ToList(); if (l.Count == 0) return; int n = l.Count; var cur = Cur; string set = _set = Guid.NewGuid().ToString("N").Substring(0, 8); _setCur = cur; Strip.Sel.Clear(); PicksChanged();
            try
            {
                // 지금 탭은 마지막에: 닫을 탭을 하나씩 차례로 띄우지 않게
                foreach (var t in l.Where(x => x != cur)) CloseNow(t); if (l.Contains(cur)) { if (Tabs.Count == 1 && Shuts(cur)) Bury(cur); CloseNow(cur); }
            }
            finally { _set = ""; _setCur = null; }
            if (IsDisposed || Tabs.Count == 0) return; string s = I18n.F("탭 {0}개를 닫았습니다", n) + (left > 0 ? "\n" + I18n.F("고정한 탭 {0}개는 남겨 두었습니다", left) : ""); var d = App.Closed.LastOrDefault(x => x.S("set") == set); if (d == null) Toast(s); else Toast(s, I18n.T("되돌리기"), () => { if (App.Closed.Contains(d)) Reopen(d); });
        }
        bool Shuts(Tab t) => Small || Opts.On("tab.closelast") && (App.Windows.Count > 1 || t.IsStart);
        /// <summary>닫은 탭 다시 열기. 한꺼번에 닫은 것은 한꺼번에, 차례와 묶음 그대로</summary>
        public void Reopen(Dictionary<string, object> d)
        {
            if (d == null) d = App.Closed.LastOrDefault(x => x.S("profile") == Profile.Id); if (d == null || Private) return; string set = d.S("set"); var all = set.Length == 0 ? new List<Dictionary<string, object>> { d } : App.Closed.Where(x => x.S("set") == set && x.S("profile") == Profile.Id).Reverse().ToList(); Tab show = null, last = null;
            foreach (var x in all)
            {
                App.Closed.Remove(x); var t = last = UnpackTab(x); t.Space = SpaceId; if (x.S("g").Length > 0 && !t.Pinned) t.Group = Tabs.Select(q => q.Group).FirstOrDefault(g => g != null && g.Id == x.S("g")) ?? (x.ContainsKey("gc") ? new Group { Id = x.S("g"), Name = x.S("gn"), Color = Skin.Hex(x.S("gc")) } : null);
                Tabs.Insert(Math.Max(0, Math.Min(Tabs.Count, (int)x.N("at", Tabs.Count))), t); if (x.B("cur")) show = t;
            }
            Tidy(); Select(show ?? last);
        }
        /// <summary>탭 줄에서 가까운 구석</summary>
        Rectangle Near(Rectangle a, Size n) { Control bar = Compact ? (Control)Deck : Strip; int m = D(12); bool wide = bar.Width > bar.Height, below = wide && bar.Top > a.Y + a.Height / 2, right = !wide && bar.Left > a.X + a.Width / 2; return new Rectangle(right ? a.Right - n.Width - m : below ? a.X + (a.Width - n.Width) / 2 : a.X + m, below ? a.Bottom - n.Height - m : a.Y + m, n.Width, n.Height); }
        static void GroupInto(Dictionary<string, object> d, Tab t) { if (t.Group == null) return; d["gn"] = t.Group.Name; d["gc"] = Skin.Hex(t.Group.Color); }
    }
}
