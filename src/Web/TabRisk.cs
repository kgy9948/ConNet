// 탭의 보안 위험: 인증서 문제 · 암호화 없음을 알리고, 그래도 열기(이 사이트에 있는 동안) 또는 이 주소는 다시 알리지 않기. 열린 뒤에도 주소 칸은 '안전하지 않음'
using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    /// <summary>위험을 알고 연 페이지의 표시: 이번만 연 것은 빨간 "안전하지 않음", 영구적으로 신뢰한 것은 주황 "신뢰하는 사이트". 자물쇠나 확인 표시는 쓰지 않음 (확인된 사이트가 아니므로)</summary>
    public sealed class RiskMark
    {
        public const string Yes = "신뢰하는 사이트", No = "안전하지 않음"; public readonly bool Trusted; public readonly string Hint; public string Text => I18n.T(Trusted ? Yes : No); public string Icon => Trusted ? Ic.Person : Ic.Warn; public Color Color => Trusted ? Skin.Cur.Trust : Skin.Cur.Danger;
        public RiskMark(bool trusted, string hint) { Trusted = trusted; Hint = hint; }
    }
    public sealed partial class Tab
    {
        sealed class Bad { public string Key, Print, Kind, Status; public DateTime Open; }
        Bad _bad; Risk _once; Risks _own; 
        /// <summary>이번 실행에서 문제가 있던 주소 → 마지막으로 본 인증서. 엔진이 이미 이어 둔 연결을 다시 쓰면 알려 주지 않으므로</summary>
        static readonly Dictionary<string, Bad> _seenBad = new Dictionary<string, Bad>();
        /// <summary>지금 보이는 페이지를 연 허용 (없으면 문제없는 페이지)</summary>
        public Risk Unsafe { get; private set; }
        /// <summary>비공개 · 사라지는 탭은 이 탭을 닫을 때까지만, 파일에 쓰지 않음. 보통 탭에서 허용한 것도 보지 않음</summary>
        public Risks Allowed => Private ? _own ?? (_own = new Risks(null)) : Profile.Risks;
        public bool UnsafeOnce => Unsafe != null && Unsafe == _once; public bool UnsafeKept => Unsafe != null && !Private && Unsafe != _once;
        /// <summary>주소 칸에 보일 표시. 없으면 null (가려는 주소를 보여 주는 동안에도: 앞 페이지의 표시가 다른 주소 옆에 서지 않게)</summary>
        public RiskMark Mark => Unsafe == null || Aim.Length > 0 ? null : new RiskMark(UnsafeKept, I18n.F("{0} · {1}", I18n.T(UnsafeKept ? RiskMark.Yes : RiskMark.No), Risks.SayAll(Unsafe.Kind).Replace("\n", " ")) + "\n" + (UnsafeOnce ? I18n.T("이 사이트에 있는 동안만 열어 둠") : I18n.F(Private ? "{0} 부터 띄우지 않음 (이 탭을 닫을 때까지)" : "{0} 부터 신뢰함", J.Time(Unsafe.T).ToString("yyyy-MM-dd HH:mm")) + (UnsafeKept ? "\n" + I18n.T("인증서나 문제가 달라지면 다시 알립니다") : "")));
        string Judge(string key, string print, string kind, out Risk by) { by = _once?.Key == key ? _once : null; if (by != null && Risks.Judge(by, print, kind) == "ok") return "ok"; by = Allowed.Get(key); return Risks.Judge(by, print, kind); }

        /// <summary>보이지 않는 엔진(다시 받기)용: 사용자가 이미 허용한 주소 · 인증서 · 문제일 때만</summary>
        public static void CertFor(Risks allowed, CoreWebView2ServerCertificateErrorDetectedEventArgs e)
        {
            e.Action = CoreWebView2ServerCertificateErrorAction.Cancel; try { string h = Urls.Host(e.RequestUri), key = Risks.KeyOf(e.RequestUri), sha, kind; using (var c = e.ServerCertificate.ToX509Certificate2()) { sha = NowWeb.PrintOf(c.RawData); kind = Risks.KindOf(e.ErrorStatus.ToString(), c, h, DateTime.Now); } if (sha.Length == 64 && key.Length > 0 && (Risks.Judge(allowed?.Get(key), sha, kind) == "ok" || Urls.IsLocal(h) && NowWeb.Judge(NowWeb.KeyOf(e.RequestUri), sha, false) == "ok")) e.Action = CoreWebView2ServerCertificateErrorAction.AlwaysAllow; } catch (Exception ex) { Kit.Log("인증서 읽기: " + ex.Message); }
        }
        void OnCert(object o, CoreWebView2ServerCertificateErrorDetectedEventArgs e)
        {
            // 언제나 막는 것이 기본. 사용자가 허용한 바로 그 주소 · 그 인증서 · 그 문제일 때만 엶 (페이지 안의 틀 · 그림이 다른 주소면 그 주소로 따로 봄)
            e.Action = CoreWebView2ServerCertificateErrorAction.Cancel; string h = Urls.Host(e.RequestUri), key = Risks.KeyOf(e.RequestUri), sha = "", kind = ""; bool top = key.Length > 0 && key == Risks.KeyOf(_navUrl);
            try { using (var c = e.ServerCertificate.ToX509Certificate2()) { sha = NowWeb.PrintOf(c.RawData); kind = Risks.KindOf(e.ErrorStatus.ToString(), c, h, DateTime.Now); } } catch (Exception ex) { Kit.Log("인증서 읽기: " + ex.Message); }
            if (sha.Length == 64 && key.Length > 0)
            {
                if (Judge(key, sha, kind, out var by) == "ok") { _seenBad[key] = new Bad { Key = key, Print = sha, Kind = kind, Status = e.ErrorStatus.ToString(), Open = DateTime.UtcNow }; if (top) _bad = _seenBad[key]; e.Action = CoreWebView2ServerCertificateErrorAction.AlwaysAllow; Forgetful(); return; }
                if (Urls.IsLocal(h)) { string j = NowWeb.Judge(NowWeb.KeyOf(e.RequestUri), sha, !Private); if (j == "ok") { _seenBad.Remove(key); e.Action = CoreWebView2ServerCertificateErrorAction.AlwaysAllow; Forgetful(); return; } if (top) { _cert = j; _certSha = sha; } }
                _seenBad[key] = new Bad { Key = key, Print = sha, Kind = kind, Status = e.ErrorStatus.ToString(), Open = _seenBad.TryGetValue(key, out var was) ? was.Open : default }; if (top) _bad = _seenBad[key];
            }
            if (top) CertError = e.ErrorStatus.ToString();
        }
        bool _clearing;
        /// <summary>엔진은 허락을 이름만으로 기억해 다른 포트 · 다른 탭까지 열어 줌 → 바로 잊게 하고 매번 우리가 판단함</summary>
        internal void Forgetful() { if (_clearing) return; _clearing = true; App.Post(async () => { _clearing = false; try { if (C != null) await W.ClearServerCertificateErrorActionsAsync(); } catch (Exception ex) { Kit.Log("인증서 허락 잊기: " + ex.Message); } }); }

        /// <summary>새 문서가 자리 잡을 때: 허용으로 열린 것인지</summary>
        void RiskCommit(bool error)
        {
            string u = W?.Source ?? "", key = Risks.KeyOf(u); Unsafe = null; if (_once != null && Urls.Host(_once.Key + "/") != Urls.Host(u)) _once = null; if (error || key.Length == 0) { Touch("url"); return; }
            if (key.StartsWith("http:")) { if (Judge(key, "", "http", out var h) == "ok") Unsafe = h; }
            else if (_seenBad.TryGetValue(key, out var b)) { bool ok = Judge(key, b.Print, b.Kind, out var by) == "ok"; if (ok) { Unsafe = by; b.Open = DateTime.UtcNow; } if (_bad?.Key != key) _ = RiskCheck(u, key, ok); }   // 이번 이동에서 엔진이 알려 주지 않음: 남겨 둔 페이지이거나, 이어 둔 연결이거나, 인증서를 고친 것
            Touch("url");
        }
        /// <summary>다른 탭이 허용해 이어 둔 연결을 엔진이 그대로 다시 쓰면 아무것도 묻지 않음 → 이 탭이 허용하지 않은 주소면 보내기 전에 막음 (연결은 쉬면 5분 뒤 끊김)</summary>
        bool RiskHeld(string u) { if (_seenBad.Count == 0 || !u.StartsWith("https:", StringComparison.OrdinalIgnoreCase) && !u.StartsWith("wss:", StringComparison.OrdinalIgnoreCase)) return false; string key = Risks.KeyOf(u); return _seenBad.TryGetValue(key, out var b) && (DateTime.UtcNow - b.Open).TotalMinutes < 6 && Judge(key, b.Print, b.Kind, out _) != "ok"; }
        void RiskStop(string u) { _bad = _seenBad[Risks.KeyOf(u)]; Loading = false; CertNotice(u, _bad.Status, null, true); }
        System.Threading.Tasks.TaskCompletionSource<string> _secT; CoreWebView2 _secW;
        async System.Threading.Tasks.Task RiskCheck(string u, string key, bool ok)
        {
            var w = W; if (w == null) return; if (_secW != w) { _secW = w; w.GetDevToolsProtocolEventReceiver("Security.visibleSecurityStateChanged").DevToolsProtocolEventReceived += (o, e) => { var c = MiniJson.Obj(MiniJson.Parse(e.ParameterObjectAsJson)).O("visibleSecurityState").O("certificateSecurityState"); _secT?.TrySetResult(c.Count == 0 ? null : c.S("certificateNetworkError")); }; }
            var t = _secT = new System.Threading.Tasks.TaskCompletionSource<string>(); await Cdp("Security.disable"); await Cdp("Security.enable"); await System.Threading.Tasks.Task.WhenAny(t.Task, System.Threading.Tasks.Task.Delay(1500)); _ = Cdp("Security.disable"); if (C == null || W != w || Risks.KeyOf(w.Source) != key || !t.Task.IsCompleted || t.Task.Result == null) return;
            if (t.Task.Result.Length == 0) { _seenBad.Remove(key); if (Unsafe?.Key == key) { Unsafe = null; Touch("url"); } } else if (!ok && Notice == null && _seenBad.TryGetValue(key, out var b)) { Kit.Log("허용하지 않은 연결이 이어져 있어 닫음"); _bad = b; Bank(); Drop(); CertNotice(u, b.Status); }
        }

        // ── 알림 ──
        /// <summary>인증서 문제. sure: 인터넷의 사이트를 열려고 해 한 번 더 묻는 중 (null 처음 · false 이번만 · true 기억)</summary>
        void CertNotice(string u, string status, bool? sure = null, bool stay = false)
        {
            var x = _bad; string why = x == null ? "new" : Judge(x.Key, x.Print, x.Kind, out _), h = Urls.Host(u); var old = x == null ? null : _once?.Key == x.Key ? _once : Allowed.Get(x.Key); bool local = Urls.IsLocal(h), no = x == null || Risks.Never(x.Kind), stuck = !no && why == "ok";
            var t = new List<string> { x == null ? h : Urls.SafeIdn(x.Key.Substring(8)), x == null || no && x.Kind.Length == 0 ? I18n.T("사이트가 자신을 증명하지 못했습니다.") : Risks.SayAll(x.Kind) };
            if (stuck) { t.Add(I18n.T("이 사이트는 안전한 연결로만 열도록 정해져 있어, 엔진이 예외를 받아 주지 않습니다.")); if (_once?.Key == x.Key) _once = null; else Allowed.Drop(new[] { x.Key }); no = true; }
            else if (why == "cert") t.Add(I18n.F("허용한 인증서  {0}  ({1})\n지금 인증서  {2}\n기기를 초기화했거나 인증서를 새로 만들었다면 정상입니다. 그런 적이 없다면 누군가 연결을 가로채고 있을 수 있으니 열지 마세요.", NowWeb.Short(old.Print), J.Time(old.T).ToString("yyyy-MM-dd"), NowWeb.Short(x.Print)));
            else if (!no) t.Add((local ? I18n.T("공유기나 NAS 처럼 내 네트워크에 있는 기기는 스스로 만든 인증서를 써서 이렇게 보이곤 합니다. 내 기기가 맞을 때만 여세요.") : I18n.T("누군가 연결을 가로채고 있을 수 있습니다. 비밀번호나 카드 번호를 넣지 마세요.")) + "\n" + I18n.F("인증서 지문  {0}", NowWeb.Short(x.Print)));
            if (!no) t.Add(sure == null ? KeepText() : I18n.T("위험을 알고 있고, 이 사이트가 맞는지 직접 확인할 수 있을 때만 여세요."));
            var b = new List<(string, Action, bool)> { (I18n.T("돌아가기"), () => Leave(), true) }; void Open(bool keep) { if (keep) Allowed.Allow(x.Key, x.Print, x.Kind, J.Now); else _once = new Risk { Key = x.Key, Print = x.Print, Kind = x.Kind, T = J.Now }; Notice = null; Go(u); }
            Unsafe = null; if (no) b.Add((I18n.T("다시 시도"), () => { Notice = null; Go(u); }, false)); else if (sure != null) b.Add((I18n.T(sure == true ? Private ? "위험을 알고 열고, 다시 띄우지 않기" : "위험을 알고 영구적으로 신뢰함" : "위험을 알고 열기"), () => Open(sure == true), false)); else { void Ask(bool keep) { if (local) Open(keep); else CertNotice(u, status, keep, stay); } b.Add((I18n.T("그래도 열기"), () => Ask(false), false)); b.Add((I18n.T(KeepBtn), () => Ask(true), false)); }
            Notice = new Notice { Kind = "risk", Icon = Ic.Warn, Danger = true, Title = I18n.T(stuck || why != "cert" && why != "kind" ? "이 연결은 안전하지 않습니다" : why == "cert" ? "전에 허용한 인증서와 다릅니다" : "허용한 뒤에 다른 문제가 생겼습니다"), Text = string.Join("\n", t) + "\n(" + status + ")", Buttons = b.ToArray(), Stay = stay }; Offline = false; SetUrl(u); Touch("notice");
        }
        string KeepBtn => Private ? "이 페이지에서 보안 위험 띄우지 않기" : "이 사이트를 영구적으로 신뢰함";
        string KeepText() => Private ? I18n.T("비공개 탭이라, 띄우지 않기를 골라도 이 탭을 닫을 때까지만 기억합니다.") : I18n.T("영구적으로 신뢰하면 이 주소는 다시 묻지 않고 엽니다. 인증서가 바뀌거나 다른 문제가 생기면 다시 알립니다.");
        void HttpNotice(string u)
        {
            string h = Urls.Host(u), key = Risks.KeyOf(u); void Open(bool keep) { if (keep) Allowed.Allow(key, "", "http", J.Now); else _once = new Risk { Key = key, Kind = "http", T = J.Now }; Notice = null; Bound(u); if (C != null) Drive(u); }
            Unsafe = null; Loading = false; Notice = new Notice { Kind = "https", Icon = Ic.Unlock, Danger = true, Title = I18n.F("{0} 은(는) 암호화 연결을 지원하지 않습니다", h), Text = I18n.T("http 로 열면 같은 네트워크의 다른 사람이 내용을 보거나 바꿀 수 있습니다. 비밀번호나 카드 번호는 넣지 마세요.") + "\n" + (Private ? KeepText() : I18n.T("영구적으로 신뢰하면 이 주소는 다시 묻지 않고 엽니다.")), Buttons = new (string, Action, bool)[] { (I18n.T("돌아가기"), () => Leave(), true), (I18n.T("그래도 열기"), () => Open(false), false), (I18n.T(KeepBtn), () => Open(true), false) } }; Touch("notice");
        }

        /// <summary>주소 칸의 '다시 경고하기'</summary>
        public void WarnAgain() { var r = Unsafe; if (r == null) return; if (_once?.Key == r.Key) _once = null; Allowed.Drop(new[] { r.Key }); RiskGone(); Reload(); }
        /// <summary>사이트 자료를 지울 때 함께</summary>
        public void ForgetRisks(string site) { if (_once != null && Urls.Site(_once.Key + "/") == site) _once = null; Allowed.ClearSite(site); RiskGone(); }
        void RiskGone() { Forgetful(); }
        string UnsafeAsk => Unsafe == null ? null : I18n.F("{0} 은(는) 안전한지 확인되지 않은 연결입니다. 비밀번호를 넣으면 다른 사람이 볼 수 있습니다.\n그래도 넣을까요?", Unsafe.Shown);
    }
}
