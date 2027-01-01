// 치거나 고른 주소는 반드시 간다. 페이지가 멈춰 있든, 알림을 띄웠든, 스스로 자꾸 옮겨 다니든, 엔진이 잠들었든.
// 새로 친 주소나 사용자의 '멈춤' 만 앞의 것을 거둘 수 있음. 엔진이 이동을 시작하지 않으면 깨워서 다시, 그래도 아니면 새 탭처럼 엔진을 새로 (기록은 그대로), 그래도 아니면 말로 알림
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        string _want = "";                       // 가기로 한 주소 (떠날 때까지). 비면 기다리는 것이 없음
        int _login;                              // 이름과 암호를 묻는 창이 떠 있음
        int _goNo, _wantStep, _wantHits, _wantBack; bool _wantSeen, _wantLate, _wantSame, _wantCut; ulong _wantNav, _wantDead; Timer _wantT; DateTime _wantAt, _wantGot = DateTime.MaxValue;
        public static string LastRescue = ""; internal static int Deaf;    // Deaf: 엔진이 말을 듣지 않는 것을 흉내 낼 횟수 · 시험용: 마지막으로 무엇을 했는지
        static bool Goable(string u) => Urls.IsWeb(u) || u.StartsWith("file:", StringComparison.OrdinalIgnoreCase);
        static string NoHash0(string u) { int h = u.IndexOf('#'); return h < 0 ? u : u.Substring(0, h); }
        static string Canon(string u) { try { var x = new Uri(u); return x.GetComponents(UriComponents.HttpRequestUrl | UriComponents.Fragment, UriFormat.Unescaped); } catch { return u; } }
        static bool Alike(string a, string b) => a == b || string.Equals(Canon(a), Canon(b), StringComparison.Ordinal);

        /// <summary>이 주소로 가기로 함. 엔진이 떠났다고 알릴 때까지 지켜봄</summary>
        void Bound(string url)
        {
            _goNo++; Unwant(); _upFrom = ""; _upTimer?.Stop(); if (!Goable(url)) return; _want = url; _wantStep = _wantHits = _wantBack = 0; _wantSeen = _wantLate = _wantCut = false; _wantNav = 0; _wantAt = DateTime.UtcNow; _wantSame = C != null && url.IndexOf('#') > 0 && NoHash0(url) == NoHash0(Url); Watch0(); Ping(_goNo);
        }
        /// <summary>도착했거나, 말로 알렸거나, 사용자가 그만둠</summary>
        void GiveUp(string why) { if (_want.Length > 0) Kit.Log("친 주소를 그만둠: " + why + " · " + (int)(DateTime.UtcNow - _wantAt).TotalMilliseconds + "ms"); Unwant(); }
        void Unwant() { if (_want.Length > 0) _noAsk = false; _want = ""; _wantNav = 0; _wantT?.Stop(); }
        void Watch0() { if (_wantT == null) { _wantT = new Timer(); _wantT.Tick += (s, e) => { _wantT.Stop(); try { Rescue(); } catch (Exception ex) { Kit.Log("이동 돕기: " + ex.Message); } }; } _wantT.Stop(); _wantT.Interval = C == null || _setting ? 12000 : _wantStep >= 2 ? 6000 : _wantNav != 0 ? 750 : 1500; _wantT.Start(); }
        async void Ping(int no) { if (C == null || _setting) return; _wantLate = true; var r = await Eval("1"); if (no == _goNo && r != null) _wantLate = false; }

        /// <summary>엔진에 가라고 함. 실패해도 조용히 버리지 않음</summary>
        void Drive(string u) { if (C == null) return; _ours = u; if (_want.Length > 0) _want = u; if (Deaf > 0) { Deaf--; return; } try { W.Navigate(u); } catch (ArgumentException) { throw; } catch (Exception ex) { Kit.Log("엔진이 이동을 받지 않음: " + ex.Message.Split('\n')[0]); if (_want.Length > 0) App.Post(() => { if (_want == u) Renew("engine"); }); } }

        /// <summary>제때 떠나지 않았을 때</summary>
        void Rescue()
        {
            if (_want.Length == 0 || _closed) return; if (_wantCut) { _wantCut = false; if (_answered == _wantDead) { Unwant(); return; } Kit.Log("친 주소가 대답도 받기 전에 끊겨 다시 감 · " + (int)(DateTime.UtcNow - _wantAt).TotalMilliseconds + "ms"); Quiet0(); Redrive(); return; }   // 대답을 받고 끝난 것(내용 없음 · 내려받기)만 끝으로 침
            string u = _want; if (_wantNav != 0)
            {
                // 떠나기는 했음. 사이트가 느린 것은 기다리고, 떠나는 페이지가 멈춰 새 페이지까지 붙들고 있을 때만 엔진을 새로
                if (_login > 0) { Watch0(); return; } double calm = Urls.Site(u) == Urls.Site(Url) ? 3 : 1.4;   /* 같은 사이트 안이면 조금 더 기다림: 새 엔진에서는 그 탭에만 두는 자료가 사라짐 */
                if (_answered == _wantNav && _wantGot == DateTime.MaxValue) _wantGot = DateTime.UtcNow; bool held = _wantGot != DateTime.MaxValue && (DateTime.UtcNow - _wantGot).TotalSeconds > calm, dead = _wantLate && (DateTime.UtcNow - _wantAt).TotalSeconds > calm;
                if (Ask != null || _wantStep >= 2 || !held && !dead) { Watch0(); return; } Kit.Log("친 주소가 도착하지 못함: " + (dead ? "떠나는 페이지가 대답 없음" : "답은 왔는데 열리지 않음") + " · " + (int)(DateTime.UtcNow - _wantAt).TotalMilliseconds + "ms"); Renew(dead ? "hung" : "held"); return;
            } if (Ask != null && Ask.Kind == CoreWebView2ScriptDialogKind.Beforeunload) { Touch("notice"); Watch0(); return; }   // 쓰던 글을 두고 나갈지 묻는 중: 답을 기다림
            if (_wantSame && !_wantLate && Ask == null) { Unwant(); return; }   // 같은 페이지 안의 자리로: 엔진이 이동으로 치지 않음
            bool sus = false; try { sus = C != null && W.IsSuspended; } catch { }
            Kit.Log("친 주소가 떠나지 않음 " + (_wantStep + 1) + ": 엔진 " + (C == null ? "없음" : _setting ? "준비 중" : State.ToString()) + (sus ? " · 잠듦" : "") + (Showing ? "" : " · 안 보임") + (_wantLate ? " · 페이지가 대답 없음" : "") + (Ask != null ? " · 물음 " + Ask.Kind : "") + (Loading ? " · 여는 중" : "") + " · 가로챈 이동 " + _wantHits + " · " + (int)(DateTime.UtcNow - _wantAt).TotalMilliseconds + "ms");
            if (C != null && !_setting && _wantStep == 0 && (sus || !_wantLate)) { _wantStep = 1; Quiet0(); try { if (Showing) C.IsVisible = true; if (W.IsSuspended) W.Resume(); W.Stop(); } catch { } LastRescue = "again"; Drive(u); Watch0(); return; }
            if (_wantStep < 2) { Renew(_wantLate ? "hung" : "again"); return; }
            Unwant(); Loading = false; LastRescue = "told"; Notice = new Notice { Kind = "error", Icon = Ic.Warn, Title = I18n.T("이 탭에서 주소를 열지 못했습니다"), Text = I18n.T("웹 엔진이 대답하지 않습니다. 새 탭으로 열거나, 잠시 뒤에 다시 시도하세요."), Buttons = new (string, Action, bool)[] { (I18n.T("새 탭으로 열기"), () => { Notice = null; Touch("notice"); Win?.Open(u, this, true); }, true), (I18n.T("다시 시도"), () => { Notice = null; Go(u); }, false) } }; Touch("load"); Touch("notice");
        }
        /// <summary>새 탭이 하는 것과 똑같이: 엔진을 새로 만들어 감. 뒤로 가기 목록은 그대로</summary>
        void Renew(string why)
        {
            string u = _want; var at = _wantAt; int no = _goNo; Kit.Log("엔진을 새로 만들어 감 (" + why + ")"); LastRescue = "renew " + why; Quiet0(); string from = Url, title = Title; Bank(); _making = null; Drop(); if (Pane != null) { var p = Pane; Pane = null; App.Post(() => { try { p.Dispose(); } catch { } }); }
            if (from != u && from != Start) Past.Add(new Hop { Url = from, Title = title }); Next.Clear(); Init(u); ScrollY = 0; Aim = u; Loading = true; _want = u; _wantAt = at; _wantStep = 2; _wantNav = 0; _wantLate = _wantSame = false; _goNo = no; Touch("nav"); Touch("load"); _ = Ensure(); Watch0();
        }
        /// <summary>떠나는 페이지가 띄운 알림은 닫고, 떠날 때까지 새로 띄우지 못하게. 쓰던 글이 있어 묻는 것은 그대로</summary>
        void Quiet0() { _noAsk = true; if (Ask != null && Ask.Kind != CoreWebView2ScriptDialogKind.Beforeunload) DropAsk(); }

        /// <summary>이동이 시작될 때. true 면 페이지가 스스로 하려던 이동이라 멈춤 (친 주소가 먼저)</summary>
        bool Cuts(CoreWebView2NavigationStartingEventArgs e, bool ours)
        {
            if (_want.Length == 0) return false; if (ours || Alike(e.Uri, _want)) { if (_wantNav != e.NavigationId) _wantGot = DateTime.MaxValue; _wantNav = e.NavigationId; _wantSeen = true; Watch0(); return false; }
            if (e.NavigationId == _wantNav) return false;   // 그 이동이 넘겨진 것
            double age = (DateTime.UtcNow - _wantAt).TotalMilliseconds; if (e.IsUserInitiated && age > 700 && !BrowserForm.Held()) { GiveUp("링크를 누름"); return false; }   // 바로 뒤의 것은 주소 칸에서 누른 Enter 가 페이지로 흘러든 것
            if (_wantStep > 0 && !_wantSeen) { Unwant(); return false; }   // 우리가 보낸 것을 엔진이 다른 글로 적었을 수 있음: 막지 않음
            if (_wantCut) { _wantCut = false; _wantHits = 1; Kit.Log("페이지가 친 주소를 밀어내 다시 감 · " + (int)age + "ms"); Redrive(); return true; } if (_wantHits++ == 0) Kit.Log("페이지가 친 주소를 밀어내려 해 멈춤 · " + (int)age + "ms"); return true;
        }
        void Redrive() { _wantBack++; _wantHits = 0; _wantNav = 0; int no = _goNo; string u = _want; Watch0(); App.Post(() => { if (no == _goNo && _want == u && C != null) Drive(u); }); }
        /// <summary>이동이 끝날 때. 페이지가 끼어들어 끊긴 것이면 다시 감</summary>
        void WantDone(ulong nav, bool good, int code, CoreWebView2WebErrorStatus st)
        {
            if (_want.Length == 0 || nav != _wantNav) return; bool cut = !good && code == 0 && CertError.Length == 0 && (st == CoreWebView2WebErrorStatus.OperationCanceled || st == CoreWebView2WebErrorStatus.ConnectionAborted); if (!cut || _wantBack >= 3) { if (cut) Kit.Log("친 주소가 여러 번 끊김"); Unwant(); return; }
            if (_wantHits == 0) { _wantDead = nav; _wantNav = 0; _wantCut = true; _wantT.Stop(); _wantT.Interval = 600; _wantT.Start(); return; }   // 엔진은 '끊겼다' 를 먼저, 끼어든 이동의 시작을 나중에 알림
            Redrive();
        }
    }
}
