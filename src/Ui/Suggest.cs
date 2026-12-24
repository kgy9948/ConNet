// 추천 바탕: 치던 글을 그 자리에서 이어 채우는 입력 칸, 두 입력 칸(일반 · ConNet 방식)이 함께 쓰는 찾기와 지우기
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    /// <summary>이어 채우는 입력 칸. 채운 부분은 고른 채로 두어, 이어 치면 바뀌고 Backspace · Delete 면 바로 사라짐.
    /// 한글을 조합하는 동안에는 글을 건드리지 않음</summary>
    public sealed class TypeBox : TextBox
    {
        [DllImport("imm32.dll")] static extern IntPtr ImmGetContext(IntPtr h); [DllImport("imm32.dll")] static extern bool ImmReleaseContext(IntPtr h, IntPtr c); [DllImport("imm32.dll", CharSet = CharSet.Unicode)] static extern int ImmGetCompositionStringW(IntPtr c, int i, IntPtr b, int n);
        /// <summary>친 글을 주면 이어 채울 것 (없으면 null)</summary>
        public Func<string, Habit> Ask; public Habit Got { get; private set; } string _typed = "", _full = ""; bool _own, _key, _ime;
        /// <summary>실제로 친 글 (채운 부분은 빼고)</summary>
        public string Typed => Got != null ? _typed : Text;
        public bool Composing { get { if (_ime) return true; if (!IsHandleCreated) return false; var c = ImmGetContext(Handle); if (c == IntPtr.Zero) return false; try { return ImmGetCompositionStringW(c, 8, IntPtr.Zero, 0) > 0; } finally { ImmReleaseContext(Handle, c); } } }
        /// <summary>이어 채워도 되는 때: 자판으로 보통 글자를 맨 끝에 쳤고, 조합 중이 아님</summary>
        public static bool May(int ch, bool composing, int caret, int length) => ch >= 32 && ch != 127 && ch < 0x1100 && !composing && length > 0 && caret == length;
        int _ch;
        protected override void WndProc(ref Message m)
        {
            switch (m.Msg)
            {
                case 0x10D: _ime = true; break;
                case 0x10E: base.WndProc(ref m); _ime = false; return;
                case 0x102: _ch = (int)(long)m.WParam; _key = true; try { base.WndProc(ref m); } finally { _key = false; } return;
            }
            base.WndProc(ref m);
        }
        protected override void OnTextChanged(EventArgs e)
        {
            if (_own) return; Got = null; _typed = Text; if (_key && Ask != null && May(_ch, Composing, SelectionStart + SelectionLength, TextLength)) { var h = Ask(_typed); string rest = h == null ? "" : Habits.Rest(h, _typed); if (rest.Length > 0) { _own = true; try { int n = TextLength; SelectedText = rest; Select(n, rest.Length); Got = h; _full = Text; } finally { _own = false; } } }
            base.OnTextChanged(e);
        }
        /// <summary>지금 Enter 를 누르면 갈, 이어 채운 것</summary>
        public Habit Take => Got != null && Text == _full ? Got : null;
        /// <summary>채운 부분을 없애고 친 글만 남김</summary>
        public void Drop() { if (Got == null) return; string s = _typed; Got = null; _own = true; try { Text = s; SelectionStart = s.Length; } finally { _own = false; } }
    }

    static class Suggest
    {
        /// <summary>비공개 창이나 사라지는 탭: 배운 것을 보이지도 남기지도 않음</summary>
        public static bool Hidden(BrowserForm w) => w.Private || w.Cur?.Private == true;
        static int _rev = -1; static Bookmarks _of; static List<Habit> _marks;
        static List<Habit> Marks(BrowserForm w) { var b = w.Profile.Marks; if (_marks == null || _of != b || _rev != b.Rev) { _of = b; _rev = b.Rev; _marks = b.All.Where(m => m.Url != null).Select(m => new Habit { Kind = 'b', Key = m.Url, Title = m.Title, OldN = 1, Old = 1.5, OldT = 4e12 }).ToList(); } return _marks; }
        public static List<Habit> Find(BrowserForm w, string q, int max)
        {
            var marks = Opts.On("suggest.marks") ? Marks(w) : null; try { if (Hidden(w)) return marks == null ? new List<Habit>() : new Habits().Find(q, Math.Min(max, 4), J.Now, false, marks); return w.Profile.History.Habits.Find(q, max, J.Now, Opts.On("suggest.history"), marks); } catch (Exception ex) { Kit.Log("추천 찾기: " + ex.Message); return new List<Habit>(); }
        }
        public static List<Habit> Top(BrowserForm w, int max) { try { return Hidden(w) ? new List<Habit>() : w.Profile.History.Habits.Top(max, J.Now); } catch (Exception ex) { Kit.Log("추천: " + ex.Message); return new List<Habit>(); } }
        public static Habit Best(BrowserForm w, string typed) { try { return Hidden(w) || typed.StartsWith(">") || typed.StartsWith("@") || Search.ByWord(typed, out _) != null ? null : w.Profile.History.Habits.Best(typed, J.Now); } catch (Exception ex) { Kit.Log("이어 채우기: " + ex.Message); return null; } }
        public static string UrlOf(Habit h) => h.Kind == 'w' ? Search.Default().For(h.Key) : h.Key;
        public static string TextOf(Habit h) => h.Kind == 'w' ? h.Key : h.Title.Length > 0 ? h.Title : h.Text;
        public static string SubOf(Habit h) => h.Kind == 'w' ? I18n.F("{0} 에서 검색", Search.Default().Name) : h.Title.Length > 0 ? h.Text : "";
        public static string IconOf(Habit h) => h.Kind == 'w' ? Ic.Find : h.Kind == 'b' ? Ic.StarOn : h.Kind == 'p' ? Ic.Clock : Ic.Globe;
        public static Bitmap ImgOf(BrowserForm w, Habit h) => h.Kind == 'w' ? null : w.Profile.Icons.Get(Urls.Host(h.Key));

        /// <summary>한 줄 지우기 (되돌릴 수 있음). 북마크와 검색 회사의 추천 단어는 추천에서만 뺌</summary>
        public static void Forget(BrowserForm w, Habit h, Action again)
        {
            var hb = w.Profile.History.Habits; if (h.Kind == 'b' || h.Kind == 'r') { char k = h.Kind == 'b' ? 'u' : 'w'; hb.SetBar(k, h.Key, true); w.Toast(I18n.T(h.Kind == 'b' ? "추천에서만 뺐습니다. 북마크는 그대로입니다" : "이 단어를 다시 추천하지 않습니다"), I18n.T("되돌리기"), () => { hb.SetBar(k, h.Key, false); again(); }); again(); return; }
            var undo = w.Profile.History.Forget(new[] { h }); w.Toast(I18n.F("추천과 방문 기록에서 지웠습니다: {0}", Short(TextOf(h))), I18n.T("되돌리기"), () => { undo(); again(); }); again();
        }
        /// <summary>지우고, 다시 나오지 않게 함</summary>
        public static void Never(BrowserForm w, Habit h, Action again)
        {
            var hb = w.Profile.History.Habits; bool word = h.Kind == 'w' || h.Kind == 'r'; char k = word ? 'w' : 's'; Action undo = h.Kind == 'w' || h.Kind == 's' || h.Kind == 'p' ? w.Profile.History.Forget(new[] { h }) : null; var also = word ? new List<Habit>() : hb.All.Where(x => x.Kind == 's' && Habits.Www(Urls.Host(x.Key)) == Habits.Www(Urls.Host(h.Key))).ToList(); hb.SetBar(k, h.Key, true);
            w.Toast(I18n.T(word ? "이 단어를 다시 추천하지 않습니다" : "이 사이트를 다시 추천하지 않습니다"), I18n.T("되돌리기"), () => { hb.SetBar(k, h.Key, false); hb.Restore(also); undo?.Invoke(); again(); }); again();
        }
        static string Short(string s) => s.Length > 24 ? s.Substring(0, 23) + "…" : s;
        public static void Menu(BrowserForm w, Control on, Point at, Habit h, Action again)
        {
            bool word = h.Kind == 'w' || h.Kind == 'r'; var m = new Menu(w); if (h.Kind != 'r') m.Add(h.Kind == 'b' ? "추천에서 빼기" : "추천에서 지우기", () => Forget(w, h, again), Ic.Trash, "Shift+Delete"); m.Add(word ? "이 단어 다시 추천하지 않기" : "이 사이트 다시 추천하지 않기", () => Never(w, h, again), Ic.Stop); m.Sep(); m.Add("자주 쓰는 말과 사이트 정리", () => w.Open("now://learned", null, true), Ic.Gear); m.Pop(on.PointToScreen(at));
        }
    }
}
