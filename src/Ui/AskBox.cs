// 페이지가 띄우는 말(alert · confirm · prompt · 나가기 확인): 엔진의 창 대신 그 탭 위에, 어느 사이트의 말인지 밝혀서
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed class PageAsk { public CoreWebView2ScriptDialogKind Kind; public string Host, Text, Def; public Action<bool, string> Done; public int Count; public string Head, OkText, Typed; public bool Multi; /* 우리의 쪽지 쓰는 칸: 여러 줄 */ public bool Leave; /* 우리가 묻는 것: 이 탭을 닫을까요 */ }
    public sealed partial class Tab
    {
        public PageAsk Ask; int _asks; DateTime _askAt; bool _noAsk;
        void OnDialog(object o, CoreWebView2ScriptDialogOpeningEventArgs e)
        {
            if (_noAsk && e.Kind != CoreWebView2ScriptDialogKind.Beforeunload || _closed || Silent) return; if ((DateTime.UtcNow - _askAt).TotalSeconds > 10) _asks = 0; _askAt = DateTime.UtcNow; _asks++; var d = e.GetDeferral(); Ask?.Done(false, null); PageAsk a = null;
            a = new PageAsk { Kind = e.Kind, Host = Filter.Urls.SafeIdn(Filter.Urls.Host(e.Uri)), Text = e.Kind == CoreWebView2ScriptDialogKind.Beforeunload ? I18n.T("쓰던 내용이 저장되지 않았을 수 있습니다. 이 페이지에서 나갈까요?") : Cut0(e.Message), Def = e.DefaultText ?? "", Count = _asks };
            a.Done = (ok, s) => { if (Ask == a) Ask = null; try { if (ok) { if (a.Kind == CoreWebView2ScriptDialogKind.Prompt) e.ResultText = s ?? ""; e.Accept(); } d.Complete(); } catch { } Touch("notice"); }; Ask = a; Touch("notice");
        }
        static string Cut0(string s) => s.Length > 2000 ? s.Substring(0, 2000) + "…" : s;
        public void NoMoreAsks() { _noAsk = true; } void DropAsk() { var a = Ask; Ask = null; a?.Done(false, null); }
    }

    public sealed class AskBox : Ctl
    {
        public Tab Tab; PageAsk _a; readonly TextBox _in = new TextBox { BorderStyle = BorderStyle.None, Visible = false }; readonly List<(Rectangle r, string id, string text, bool main)> _b = new List<(Rectangle, string, string, bool)>(); int _hot = -1, _sel; bool _mute;
        public TextBox Input => _in; int Ih => _a != null && _a.Multi ? D(118) : D(36);
        public AskBox() { _in.TextChanged += (s, e) => { if (_a != null) _a.Typed = _in.Text; }; SetStyle(ControlStyles.Selectable, true); TabStop = true; Visible = false; Controls.Add(_in); _in.KeyDown += (s, e) => { if (Key(e.KeyData)) e.SuppressKeyPress = true; }; AccessibleRole = AccessibleRole.Alert; }
        public void Put(Tab t, Rectangle cell)
        {
            bool fresh = _a != t.Ask; Tab = t; _a = t.Ask; int w = Math.Min(cell.Width - D(24), D(460)); if (fresh) { _mute = false; _sel = 0; _in.Multiline = _in.AcceptsReturn = _a.Multi; _in.ScrollBars = _a.Multi ? ScrollBars.Vertical : ScrollBars.None; _in.MaxLength = _a.Multi ? 10000 : 32767; _in.Text = _a.Multi ? _a.Def.Replace("\n", "\r\n") : _a.Def; _in.Visible = _a.Kind == CoreWebView2ScriptDialogKind.Prompt; AccessibleName = (_a.Head ?? _a.Host) + ": " + _a.Text; } _in.Font = F(14); _in.BackColor = S.Surface; _in.ForeColor = S.Text;
            int th = Math.Min(cell.Height / 2, TextRenderer.MeasureText(_a.Text.Length == 0 ? " " : _a.Text, F(14), new Size(w - D(44), 9999), Wrap).Height), h = D(50) + th + D(18) + (_in.Visible ? Ih + D(12) : 0) + (_a.Count > 1 ? D(34) : 0) + D(54); Bounds = new Rectangle(cell.X + (cell.Width - w) / 2, cell.Y + D(16), w, Math.Min(h, cell.Height - D(20))); _th = th; Lay(); if (fresh) { bool busy = !_a.Multi && !_a.Leave && (FindForm() as BrowserForm)?.Typing == true; Visible = true; BringToFront(); if (busy) { }   /* 주소를 치는 중에는 페이지의 알림이 초점을 빼앗지 못함: 다 치면 그때 옮김 */ else if (_in.Visible) { _in.Focus(); if (_a.Multi) _in.Select(_in.TextLength, 0); else _in.SelectAll(); } else Focus(); } Invalidate();
        }
        int _th; const TextFormatFlags Wrap = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl | TextFormatFlags.ExpandTabs;
        void Lay()
        {
            _b.Clear(); int y = Height - D(46), x = Width - D(16); void B(string id, string t, bool m) { int w = Math.Max(D(84), G.W(t, F(13.5, true)) + D(32)); x -= w; _b.Add((new Rectangle(x, y, w, D(34)), id, t, m)); x -= D(8); } bool un = _a.Kind == CoreWebView2ScriptDialogKind.Beforeunload, one = _a.Kind == CoreWebView2ScriptDialogKind.Alert; if (un) { B("no", Tr("머무르기"), true); B("ok", Tr(_a.Leave ? "닫기" : "나가기"), false); } else { B("ok", _a.OkText ?? Tr("확인"), true); if (!one) B("no", Tr("취소"), false); }
            if (_a.Count > 1) _b.Add((new Rectangle(D(16), y - D(36), Width - D(32), D(28)), "mute", Tr("이 페이지가 더 묻지 못하게 하기"), false)); if (_in.Visible) _in.Bounds = _a.Multi ? new Rectangle(D(30), D(50) + _th + D(26), Width - D(54), Ih - D(16)) : new Rectangle(D(32), D(50) + _th + D(18) + (D(36) - _in.PreferredHeight) / 2, Width - D(64), _in.PreferredHeight);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            if (_a == null) return; var g = e.Graphics; var s = S; G.Hq(g); g.Clear(s.Surface); G.Box(g, s.Ctl, new RectangleF(0, 0, Width, Height), 0); G.Fill(g, s.Surface2, new RectangleF(1, 1, Width - 2, D(38)), 0); G.Text(g, _a.Head != null ? _a.Head : _a.Leave ? Tr("탭 닫기") : _a.Host.Length > 0 ? I18n.F("{0} 의 말", _a.Host) : Tr("이 페이지의 말"), F(13, true), new Rectangle(D(20), 0, Width - D(40), D(39)), s.Text);
            TextRenderer.DrawText(g, _a.Text, F(14), new Rectangle(D(20), D(52), Width - D(40), _th + D(4)), s.Text, Wrap | TextFormatFlags.EndEllipsis); if (_in.Visible) G.Box(g, s.Accent, new RectangleF(D(20), D(50) + _th + D(18), Width - D(40), Ih), D(Math.Min(6, s.Radius)), D(1.5));
            for (int i = 0; i < _b.Count; i++) { var (r, id, t, m) = _b[i]; int rad = D(Math.Min(8, s.Radius)); if (id == "mute") { var c = new Rectangle(r.X + D(4), r.Y + D(6), D(16), D(16)); G.Box(g, s.Ctl, c, D(3)); if (_mute) { G.Fill(g, s.Accent, c, D(3)); G.Icon(g, Ic.Check, 10 * K, c, s.OnAccent); } G.Text(g, t, F(13), new Rectangle(c.Right + D(8), r.Y, r.Width - D(30), r.Height), s.Sub); continue; } if (m) G.Fill(g, i == _hot ? Skin.Mix(s.Accent, s.Text, .12) : s.Accent, r, rad); else { G.Fill(g, i == _hot ? s.Hover : s.Surface, r, rad); G.Box(g, s.Ctl, r, rad); } if (i == _sel && Focused) G.Box(g, s.Text, Rectangle.Inflate(r, D(3), D(3)), rad + D(3), D(1.5)); G.Text(g, t, F(13.5, true), r, m ? s.OnAccent : s.Text, G.Mid); }
        }
        protected override bool IsInputKey(Keys k) => true;
        protected override void OnKeyDown(KeyEventArgs e) { base.OnKeyDown(e); if (Key(e.KeyData)) e.Handled = true; }
        public bool Key(Keys k) { switch (k) { case Keys.Escape: Do("no"); return true; case Keys.Control | Keys.Enter: if (!_a.Multi) return false; Do("ok"); return true; case Keys.Enter: if (_a.Multi) return false; Do(_in.Visible ? "ok" : _b[_sel].id); return true; case Keys.Space: if (_in.Visible) return false; Do(_b[_sel].id); return true; case Keys.Tab: case Keys.Left: case Keys.Right: if (_in.Visible && k != Keys.Tab) return false; _sel = (_sel + 1) % _b.Count; Invalidate(); return true; } return false; }
        public void Do(string id) { if (_a == null) return; if (id == "mute") { _mute = !_mute; Invalidate(); return; } var a = _a; var t = Tab; if (_mute) t.NoMoreAsks(); string v = _in.Text; _a = null; Visible = false; a.Done(id == "ok", v); t.Win?.FocusPage(); }
        int At(Point p) => _b.FindIndex(x => x.r.Contains(p)); protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); int i = At(e.Location); if (i != _hot) { _hot = i; Cursor = i >= 0 ? Cursors.Hand : Cursors.Default; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { base.OnMouseUp(e); int i = At(e.Location); if (i >= 0) Do(_b[i].id); }
        public void Off() { if (Visible) Visible = false; _a = null; }
    }
}
