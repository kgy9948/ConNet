// 사이트가 접속을 거부했을 때: 막던 것을 그 사이트에서만 쉬게 하고 한 번만 다시 열어 봄. 그래도 거부하면 해 볼 수 있는 것을 알려 줌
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
        /// <summary>이번에 켠 동안 거부당해 한 번 쉬게 해 본 사이트 (다시 되풀이하지 않게)</summary>
        static readonly HashSet<string> _calmTried = new HashSet<string>(); string _calmFor;
        async void RefuseCheck(int code, ulong nav)
        {
            if (Inside || Silent || C == null || !Urls.IsWeb(Url) || Notice != null || _want.Length > 0) return; string site = Site; if (site.Length == 0 || Urls.IsLocal(Urls.Host(Url)) && !Kit_Test) return;
            if (code < 400) { if (_calmFor == site) { _calmFor = null; if (!Private) Profile.Sites.Set(site, "calm", "on"); CalmBar(site, "calm", Ic.Info, I18n.T("이 사이트에서는 보호 기능 일부를 쉬게 했습니다"), (I18n.T("원래대로"), () => { _calmTried.Remove(site); Calmed.Remove(site); Profile.Sites.Set(site, "calm", null); Rev++; DropBar("calm"); }, false)); } return; }
            if (code != 403 && code != 429 && code != 503 && code != 406 && code != 405) return; for (int i = 0; i < 20 && _content == 0 && nav == _navId; i++) await Task.Delay(100); if (nav != _navId || C == null) return;
            var r = await Mine("[document.title.slice(0,300),(document.body?document.body.innerText:'').slice(0,3000),!!document.querySelector('#challenge-form,#challenge-running,script[src*=\"challenge-platform\"],iframe[src*=\"challenges.cloudflare.com\"],iframe[src*=\"captcha\"],script[src*=\"captcha\"],[class*=\"captcha\"]')]") as List<object>;
            if (nav != _navId || r == null || r.Count < 3 || !Calm.Refused(code, r[0] as string ?? "", r[1] as string ?? "", r[2] is bool b && b)) return;
            bool first = !_posts.Contains(Url) && _calmTried.Add(site), was = Profile.Sites.Calm(site); if (first && !was && Profile.Sites.Shield(site)) { Calmed.Add(site); _calmFor = site; Rev++; Kit.Log("접속 거부 " + code + ": 보호 기능을 쉬게 하고 한 번 다시 엶"); await Task.Delay(600); if (nav == _navId && C != null && _want.Length == 0) Reload(); return; }
            if (_calmFor == site) { _calmFor = null; if (!was) Calmed.Remove(site); } string u = Url; var l = new List<(string, Action, bool)>();
            if (Profile.Sites.Shield(site)) l.Add((I18n.T("보호 기능 없이 다시 열기"), () => { Profile.Sites.Set(site, "shield", "off"); Rev++; DropBar("refused"); Go(u); }, true)); l.Add((I18n.T("쿠키 지우고 다시"), async () => { if (Win != null && !Win.AskPlain(I18n.F("{0} 의 쿠키를 지울까요?", site) + "\n" + I18n.T("이 사이트에서 로그아웃됩니다. 다른 사이트는 그대로입니다."), "지우고 다시 열기")) return; DropBar("refused"); await SiteCookies(site); Go(u); }, l.Count == 0)); l.Add((I18n.T("다른 브라우저로 열기"), () => Shell.OpenElsewhere(u), false));
            CalmBar(site, "refused", Ic.Warn, I18n.F("{0} 이(가) 접속을 거부했습니다 ({1})", site, code), l.ToArray());
        }
        void CalmBar(string site, string id, string icon, string text, params (string, Action, bool)[] buttons) { Bars.RemoveAll(x => x.Id == "calm" || x.Id == "refused"); Bars.Add(new Bar { Id = id, Icon = icon, Text = text, Buttons = buttons }); Touch("bars"); }
        internal async Task SiteCookies(string site) { try { foreach (var k in await W.CookieManager.GetCookiesAsync(null)) { string d = k.Domain.TrimStart('.'); if (d == site || d.EndsWith("." + site)) W.CookieManager.DeleteCookie(k); } } catch (Exception ex) { Kit.Log("쿠키 지우기: " + ex.Message); } }
        /// <summary>이번에 켠 동안만 쉬게 한 사이트 (비공개 탭에서도 자료를 남기지 않음)</summary>
        public static readonly HashSet<string> Calmed = new HashSet<string>(); static bool Kit_Test => App.Quiet;
    }
}
