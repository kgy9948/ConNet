// 탭의 로그인 칸: 칸을 누르면 저장한 계정을 우리 상자로 보여 주고, 로그인이 끝나면 저장할지 한 줄로 물음. 비공개 탭에서는 아무것도 하지 않음
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        public bool LoginsOn => Opts.On("passwords") && !Private && !Inside; sealed class LoginTry { public string Origin, User, Pw, Path; public double At; }
        LoginTry _try; string _stepUser = "", _stepOrigin = ""; double _stepAt; int _barNavs; readonly Dictionary<int, string> _ctxOrigin = new Dictionary<int, string>();
        bool LoginMsg(Dictionary<string, object> m, int ctx)
        {
            string k = m.S("t"); if (k.Length != 2 || k[0] != 'l' || k == "ln") return false; if (!LoginsOn || !_ctxOrigin.TryGetValue(ctx, out var o) || !Logins.Ok(o) || o != Urls.Origin(Url)) return true;
            switch (k)
            {
                case "lf": { var l = Profile.Logins.For(o); if (Unsafe != null) l = l.Where(x => x.Origin == o).ToList(); bool nw = m.B("nw"); var r = m.L("r").OfType<double>().ToList(); if (r.Count != 4 || l.Count == 0 && !nw || Win == null) { Win?.FillB.Off(); return true; } Win.FillB.Show(this, ctx, o, r, l, nw); return true; }
                case "lx": Win?.FillB.Off(this); return true;
                case "lu": _stepUser = Cap(m.S("u"), 300); _stepOrigin = o; _stepAt = J.Now; return true;
                case "lt":
                {
                    string u = Cap(m.S("u"), 300).Trim(), p = m.S("p"); if (p.Length == 0 || p.Length > 2000) return true; if (u.Length == 0 && J.Now - _stepAt < 300000 && Psl.Site(Urls.Host(_stepOrigin)) == Psl.Site(Urls.Host(o))) u = _stepUser; Win?.FillB.Off(this);
                    _try = new LoginTry { Origin = o, User = u, Pw = p, Path = PathOf(Url), At = J.Now }; Drop60(_try); return true;
                }
                case "lg": if (_try != null && _try.Origin == o) OfferLogin(); return true;
            }
            return true;
        }
        async void Drop60(LoginTry t) { await Task.Delay(61000); if (_try == t) _try = null; }   // 쓰이지 않은 비밀번호를 메모리에 오래 두지 않음
        static string Cap(string s, int n) => s.Length > n ? s.Substring(0, n) : s; static string PathOf(string u) { int i = u.IndexOfAny(new[] { '?', '#' }); return i < 0 ? u : u.Substring(0, i); }
        /// <summary>로그인 뒤 다른 페이지로 갔을 때: 같은 곳에 비밀번호 칸이 그대로 있으면 틀린 것으로 보고 묻지 않음</summary>
        async void LoginNav()
        {
            if (Bars.Any(b => b.Id == "keep-login") && ++_barNavs > 3) DropBar("keep-login"); var t = _try; if (t == null) return; if (J.Now - t.At > 60000) { _try = null; return; } await Task.Delay(700); if (_try != t || C == null || _closed) return;
            if (PathOf(Url) == t.Path && await Mine("__hn.hasPw()") as bool? != false) { _try = null; return; } OfferLogin();
        }
        void OfferLogin()
        {
            var t = _try; _try = null; if (t == null || !LoginsOn) return; var s = Profile.Logins; if (s.IsNever(t.Origin)) return; int c = s.Compare(t.Origin, t.User, t.Pw); if (c == 2) { var x = s.For(t.Origin).FirstOrDefault(y => y.User == t.User); if (x != null) s.Touch(x); return; }
            Bars.RemoveAll(b => b.Id == "keep-login"); _barNavs = 0; string h = Urls.SafeIdn(Urls.Host(t.Origin)), who = t.User.Length > 0 ? t.User : I18n.T("아이디 없음"); var btn = new List<(string, Action, bool)> { (I18n.T(c == 1 ? "바꾸기" : "저장"), () => { DropBar("keep-login"); bool ok = s.Put(t.Origin, t.User, t.Pw) != null; Win?.Toast(I18n.T(ok ? "비밀번호를 저장했습니다" : "비밀번호를 저장하지 못했습니다")); }, true) }; if (c == 0) btn.Add((I18n.T("이 사이트는 묻지 않기"), () => { DropBar("keep-login"); s.SetNever(t.Origin, true); }, false));
            Bars.Add(new Bar { Id = "keep-login", Icon = Ic.Lock, Text = I18n.F(c == 1 ? "{0} 의 비밀번호를 새것으로 바꿀까요? ({1})" : "{0} 의 비밀번호를 저장할까요? ({1})", h, who), Buttons = btn.ToArray() }); Touch("bars");
        }
        /// <summary>고른 계정을 칸에 넣음. 그 사이 다른 곳으로 갔으면 넣지 않음</summary>
        public async void FillLogin(int ctx, string origin, string user, string pw, bool both) { if (!LoginsOn || Urls.Origin(Url) != origin || !_ctxOrigin.TryGetValue(ctx, out var o) || o != origin || pw == null) return; if (UnsafeAsk is string ask) { int n = _gen; if (Win == null || !Win.AskPlain(ask, "넣기") || C == null || n != _gen || Urls.Origin(Url) != origin) return; } await Eval("location.origin===" + MiniJson.Write(origin) + "&&__hn.fill(" + MiniJson.Write(MiniJson.O("u", user, "p", pw, "both", both)) + ")", false, false, ctx); Focus(); }
        /// <summary>페이지 안 자리(CSS px) → 창의 칸 안 자리</summary>
        public Rectangle PageRect(List<double> r) { double z = (C?.ZoomFactor ?? 1) * (Pane?.K ?? 1); return new Rectangle((int)(r[0] * z), (int)(r[1] * z), (int)(r[2] * z), (int)(r[3] * z)); }
    }
}
