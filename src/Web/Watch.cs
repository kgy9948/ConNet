// 바뀐 곳: 따라가는 페이지를 보이지 않는 탭으로 잠깐 열어 글을 읽고 닫음. 따라가는 것이 없으면 아무 일도 하지 않음
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using Timer = System.Windows.Forms.Timer;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public static class Watch
    {
        static readonly SemaphoreSlim _one = new SemaphoreSlim(1); public static string Now = "";   // 지금 읽고 있는 것
        static NoteWin _n; public static NoteWin Note => _n ?? (_n = new NoteWin());
        /// <summary>1분마다: 때가 된 것 하나. 게임 중이거나 인터넷이 없으면 다음에</summary>
        public static void Tick() { if (_one.CurrentCount == 0 || App.Quitting || GameMode.Active) return; foreach (var p in Profile.All) { if (!p.HasFollows) continue; var f = p.Follows.Due(J.Now); if (f == null) continue; if (!Urls.IsLocal(Urls.Host(f.Url)) && !System.Net.NetworkInformation.NetworkInterface.GetIsNetworkAvailable()) return; _ = Check(p, f, true); return; } }
        public static async Task<Dictionary<string, object>> Read(Tab t, string sel, string hint) => await t.Mine(Res.Text("js/text.js") + "(" + MiniJson.Write(sel ?? "") + "," + MiniJson.Write(hint ?? "") + ")") as Dictionary<string, object>;
        /// <summary>글이 더 바뀌지 않을 때까지 기다려 읽음 (늦게 차는 페이지)</summary>
        static async Task<Dictionary<string, object>> Settled(Tab t, Follow f, int ms)
        {
            Dictionary<string, object> last = null; var e = DateTime.UtcNow.AddMilliseconds(ms); while (DateTime.UtcNow < e && !t.Closed && t.C != null && t.Notice == null) { var r = await Read(t, f.Sel, f.Hint); if (r != null && !r.B("none") && last != null && !t.Loading && r.S("text").Trim().Length > 0 && Diff.Clean(r.S("text")) == Diff.Clean(last.S("text"))) return r; last = r ?? last; await Task.Delay(700); } return last;
        }
        /// <returns>same · changed · err</returns>
        public static async Task<string> Check(Profile p, Follow f, bool tell, bool first = false)
        {
            await _one.WaitAsync(); Tab t = null; string err = null; Dictionary<string, object> r = null; Now = f.Id; Tell2();
            try
            {
                t = new Tab(p, false) { Silent = true, Muted = true, Box = p.BoxOf(f.Box) != null ? f.Box : "" }; t.Init(f.Url); t.Pane = new WebPane(t) { Size = new Size(1280, 1400) }; await t.Ensure(); if (t.C != null) t.C.IsVisible = true;
                var e = DateTime.UtcNow.AddSeconds(30); while (t.Loading && t.Notice == null && DateTime.UtcNow < e) await Task.Delay(200);
                if (t.Notice != null) err = t.Notice.Title; else if (t.Code >= 400) err = I18n.F("사이트가 오류 {0} 을(를) 보냈습니다", t.Code); else if (!Near(t.Url, f.Url)) err = I18n.T("다른 주소로 넘어갔습니다. 로그인이 풀렸을 수 있습니다"); else { r = await Settled(t, f, 12000); if (t.Notice != null) err = t.Notice.Title; else if (r == null || r.S("text").Trim().Length == 0 && !r.B("none")) err = I18n.T("페이지에서 글을 읽지 못했습니다"); else if (r.B("none")) err = I18n.T("그 부분을 찾을 수 없음"); else if (!Near(t.Url, f.Url)) err = I18n.T("다른 주소로 넘어갔습니다. 로그인이 풀렸을 수 있습니다"); }
            }
            catch (Exception ex) { Kit.Log("바뀐 곳 확인: " + ex.Message); err = I18n.T("페이지에서 글을 읽지 못했습니다"); }
            finally { try { t?.Close(); } catch { } Now = ""; _one.Release(); }
            if (p.Follows.Get(f.Id) != f) return "err"; if (err != null) { p.Follows.Fail(f, err, J.Now); return "err"; }
            if (first && f.Snaps.Count == 1) { p.Follows.Rebase(f, r.S("text"), J.Now); return "same"; } if (f.Title.Length == 0) f.Title = r.S("title"); var d = p.Follows.Put(f, r.S("text"), J.Now); if (d == null) return "same"; if (tell && f.Tell) Note.Add(p, f, Diff.Say(d)); return "changed";
        }
        static void Tell2() { foreach (var t in App.Tabs.Where(t => t.Inside && t.C != null && t.Url.StartsWith("now://follow"))) Bridge.Push(t, "follow", true); }
        static bool Near(string a, string b) { try { var x = new Uri(a); var y = new Uri(b); string H(Uri u) => u.Host.StartsWith("www.") ? u.Host.Substring(4) : u.Host; return H(x) == H(y) && x.AbsolutePath.TrimEnd('/') == y.AbsolutePath.TrimEnd('/'); } catch { return a == b; } }
        static Watch() { Follows.Changed += () => { Tell2(); foreach (var w in App.Windows) if (w.StartV.Visible) w.StartV.Invalidate(); }; }

        // ── 보통 탭에서 ──
        /// <summary>지금 보는 페이지(또는 한 부분)를 따라가기 시작</summary>
        public static async Task<Follow> Start(Tab t, string sel)
        {
            var w = t.Win; if (t.Private) { w?.Toast(I18n.T("비공개 탭의 페이지는 기록하지 않으므로 따라갈 수 없습니다")); return null; } if (!Urls.IsWeb(t.Url)) { w?.Toast(I18n.T("웹 페이지에서 쓸 수 있습니다")); return null; }
            var old = t.Profile.Follows.For(t.Url).FirstOrDefault(x => x.Sel == sel); if (old != null) { w?.Open("now://follow/" + old.Id, null, true); return old; }
            var r = await Read(t, sel, ""); if (r == null || Diff.Clean(r.S("text")).Length == 0) { w?.Toast(I18n.T(sel.Length > 0 ? "고른 부분에 글이 없습니다" : "페이지에서 글을 읽지 못했습니다")); return null; }
            var f = t.Profile.Follows.Add(t.Url, t.ShownTitle, sel, r.S("text"), t.Box); w?.Toast(I18n.F("바뀌면 알려 드립니다. 확인: {0}", I18n.T(Every(f.Every))), I18n.T("고치기"), () => w.Open("now://follow/" + f.Id, null, true)); _ = Check(t.Profile, f, false, true); return f;
        }
        public static string Every(int m) => m == 0 ? "직접 할 때만" : m == 15 ? "15분마다" : m == 60 ? "1시간마다" : m == 360 ? "6시간마다" : m == 1440 ? "하루마다" : "일주일마다";
        public static async void Pick(Tab t) { if (t?.C == null || t.Inside) return; if (t.Private) { _ = Start(t, ""); return; } t.Win?.Toast(I18n.T("따라갈 부분을 누르세요. ↑ 키는 더 넓게, Esc 는 그만두기")); var s = await t.Mine(Res.Text("js/pick.js").Replace("/*ONE*/null", Res.Text("js/sel.js")), true) as string; if (!string.IsNullOrEmpty(s) && s.Length <= 400) await Start(t, s); }
        public static async void Selection(Tab t) { var s = await t.Mine("(()=>{const g=getSelection();if(!g.rangeCount)return '';let n=g.getRangeAt(0).commonAncestorContainer;if(n.nodeType!==1)n=n.parentElement;return (" + Res.Text("js/sel.js") + ")(n)})()") as string; if (string.IsNullOrEmpty(s)) t.Win?.Toast(I18n.T("이 부분은 따라갈 수 없습니다. 조금 다르게 골라 보세요")); else await Start(t, s); }
        /// <summary>따라가는 페이지를 직접 열었을 때: 그 자리에서 견주어 보고, 달라졌으면 한 줄로 알림</summary>
        public static async void Visit(Tab t)
        {
            var p = t.Profile; var l = p.Follows.For(t.Url); if (l.Count == 0 && t.MarkNow == null) return; string u = t.Url; await Task.Delay(1200); if (t.Closed || t.Url != u || t.C == null) return; var mk = t.MarkNow; t.MarkNow = null; if (mk != null) await Show(t, mk);
            // 보이는 탭의 글은 창 너비 · 펼친 메뉴에 따라 달라지므로, 견주기는 언제나 보이지 않는 탭으로 읽은 글끼리
            var all = new List<Diff.Row>(); foreach (var f in l) { if (f.Every > 0 && J.Now - f.Last > 30000) await Check(p, f, false); if (p.Follows.Get(f.Id) != f || !f.New) continue; if (t.Closed || t.Url != u || t.C == null) return; foreach (var x in Unseen(f)) if (!all.Any(y => y.A == x.A && y.B == x.B)) all.Add(x); f.Seen = J.Now; p.Follows.Save(); }
            if (mk == null && all.Count > 0) t.Win?.Toast(I18n.F("지난번과 달라진 곳: {0}", Diff.Say(all)), I18n.T("표시하기"), async () => await Show(t, New(all)));
        }
        public static List<string> New(IEnumerable<Diff.Row> l) => l.Where(x => x.B != null).Select(x => x.B).ToList();
        /// <summary>마지막으로 본 뒤에 달라진 줄들</summary>
        public static List<Diff.Row> Unseen(Follow f) { if (f.Snaps.Count < 2) return new List<Diff.Row>(); int i = f.Snaps.FindLastIndex(s => s.T <= f.Seen); if (i < 0) i = 0; if (i == f.Snaps.Count - 1) i--; return Diff.Compare(f.Snaps[i].Text, f.Snaps[f.Snaps.Count - 1].Text); }
        public static async Task Show(Tab t, List<string> lines) { var n = await t.Mine(Res.Text("js/mark.js") + "(" + MiniJson.Write(J.List(lines)) + "," + MiniJson.Write(Skin.Hex(Skin.Cur.Accent)) + ")"); if (!(n is double d) || d == 0) t.Win?.Toast(I18n.T("달라진 글이 지금 페이지에는 보이지 않습니다")); }
        /// <summary>페이지를 열고 달라진 곳에 표시</summary>
        public static void Open(BrowserForm w, Profile p, Follow f) { if (w == null) return; var l = New(Unseen(f)); f.Seen = J.Now; p.Follows.Save(); if (w.Private || w.Profile != p) w = App.Windows.FirstOrDefault(x => !x.Private && x.Profile == p) ?? App.NewWindow(p, false); var t = w.Open(f.Url, null, true, f.Box); t.MarkNow = l; }
    }

    /// <summary>바뀐 것을 알리는 작은 창: 화면 오른쪽 아래, 포커스를 받지 않고 12초 뒤 사라짐</summary>
    public sealed class NoteWin : Layer
    {
        sealed class It { public Profile P; public Follow F; public string Say; } readonly List<It> _l = new List<It>(); readonly Timer _t = new Timer { Interval = 12000 }; readonly List<(Rectangle r, Action a)> _hit = new List<(Rectangle, Action)>(); bool _in;
        [System.Runtime.InteropServices.DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int s);
        public NoteWin() { TopMost = true; _t.Tick += (s, e) => { if (!_in) Off(); }; MouseEnter += (s, e) => _in = true; MouseLeave += (s, e) => { _in = false; _t.Stop(); _t.Start(); }; }
        public List<string> Lines => _l.Select(x => x.F.Title + ": " + x.Say).ToList();
        public void Off() { _t.Stop(); _l.Clear(); if (IsHandleCreated) Hide(); }
        public void Add(Profile p, Follow f, string say)
        {
            // 전체 화면 · 발표 · 방해 금지 때는 띄우지 않음 (목록과 새 탭에는 남음)
            if (!App.Quiet && (SHQueryUserNotificationState(out int st) != 0 || st != 5)) return; _l.RemoveAll(x => x.F == f); _l.Insert(0, new It { P = p, F = f, Say = say }); if (_l.Count > 3) _l.RemoveAt(3); Draw(); _t.Stop(); _t.Start();
        }
        void Draw()
        {
            var sc = Screen.PrimaryScreen.WorkingArea; float k; using (var g0 = Graphics.FromHwnd(IntPtr.Zero)) k = g0.DpiX / 96f; int D(double v) => (int)Math.Round(v * k); var s = Skin.Cur; int w = D(372), rowH = D(66), hd = D(34), h = hd + rowH * _l.Count + D(8), m = D(10);
            _hit.Clear(); using (var b = new Bitmap(w + m * 2, h + m * 2, System.Drawing.Imaging.PixelFormat.Format32bppPArgb)) { using (var g = Graphics.FromImage(b)) { G.Hq(g); g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; for (int i = 0; i < 6; i++) G.Fill(g, Color.FromArgb(7, 0, 0, 0), new RectangleF(m - i, m - i + D(2), w + i * 2, h + i * 2), D(10) + i);
                G.Fill(g, s.Surface, new RectangleF(m, m, w, h), D(10)); G.Box(g, s.Line, new RectangleF(m, m, w, h), D(10)); void Tx(string t, Font f, Rectangle r, Color c, StringAlignment al = StringAlignment.Near) { using (var br = new SolidBrush(c)) using (var sf = new StringFormat(StringFormatFlags.NoWrap) { Trimming = StringTrimming.EllipsisCharacter, LineAlignment = StringAlignment.Center, Alignment = al }) g.DrawString(t, f, br, r, sf); }
                var fs = Fonts.Px(12 * k); var fb = Fonts.Px(13.5f * k, true); var fn = Fonts.Px(13.5f * k); Tx(I18n.T("바뀐 곳"), fs, new Rectangle(m + D(12), m + D(4), w - D(60), hd - D(4)), s.Sub); var x = new Rectangle(m + w - D(36), m + D(4), D(30), D(28)); Tx("\uE711", Fonts.Icon(11 * k), x, s.Sub, StringAlignment.Center); _hit.Add((x, Off)); int y = m + hd;
                foreach (var it in _l) { var r = new Rectangle(m + D(6), y, w - D(12), rowH); var im = it.P.Icons.Get(Urls.Host(it.F.Url)); if (im != null) g.DrawImage(im, new Rectangle(m + D(14), y + D(12), D(18), D(18))); string more = I18n.T("자세히"); int mw = (int)g.MeasureString(more, fs).Width + D(12); Tx(it.F.Title.Length > 0 ? it.F.Title : Urls.Pretty(it.F.Url), fb, new Rectangle(m + D(42), y + D(8), w - D(56) - mw, D(24)), s.Text); var mr = new Rectangle(m + w - mw - D(6), y + D(8), mw, D(24)); Tx(more, fs, mr, s.Accent, StringAlignment.Center); Tx(it.Say, fn, new Rectangle(m + D(42), y + D(33), w - D(54), D(24)), s.Text); var q = it; _hit.Add((mr, () => { Off(); var bw = App.Windows.FirstOrDefault(z => !z.Private && z.Profile == q.P) ?? App.NewWindow(q.P, false); bw.Open("now://follow/" + q.F.Id, null, true); bw.Front(); })); _hit.Add((r, () => { Off(); var bw = App.Windows.FirstOrDefault(z => !z.Private && z.Profile == q.P) ?? App.NewWindow(q.P, false); Watch.Open(bw, q.P, q.F); bw.Front(); })); y += rowH; } }
                Put(b, new Point(sc.Right - b.Width - D(6), sc.Bottom - b.Height - D(6))); }
        }
        public void Hit(int i) => _hit[i].a();   // 시험
        protected override void OnMouseUp(MouseEventArgs e) { foreach (var x in _hit) if (x.r.Contains(e.Location)) { x.a(); return; } base.OnMouseUp(e); }
    }
}
