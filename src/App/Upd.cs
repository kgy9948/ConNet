// 새 버전: 뒤에서 하루 한 번 확인하고 받아 둠 → 창에 한 줄로 알림 → 업데이트 창에서 바로 바꾸거나 브라우저를 끌 때 설치. 열려 있던 탭은 다시 열림
using System;

using NowKit;

namespace ConNet
{
    public static class Upd
    {
        static bool _on, _told, _now;
        /// <summary>가끔 불림 (App.Tick). 하루 한 번만 실제로 확인하는 것은 Updater 가 지킴</summary>
        public static void Look()
        {
            if (App.Quiet || !Kit.Meta.SelfUpdate) return;
            if (!_on) { _on = true; Updater.StateChanged += () => App.Post(Changed); }
            if (!GameMode.Active) { var _ = Updater.CheckAsync(false); }
        }
        static void Changed()
        {
            if (_told || Updater.Pending == null || App.Active == null || GameMode.Active) return; _told = true;
            App.Active.Toast(I18n.F("ConNet {0} 을 받아 두었습니다", Updater.Pending.VerText), I18n.T("달라진 점 보기"), Open);
        }
        public static void Open() { var w = App.Active; UpdateForm.Ready = App.MayQuit; if (w != null) App.Post(() => UpdateForm.Open(w, () => { _now = true; Kit.Set("session.keep", true); Downloads.KeepIds(); App.QuitNow(); })); }
        /// <summary>마지막 창이 닫힌 뒤: 받아 둔 새 버전이 있으면 조용히 설치</summary>
        public static void AtExit() { if (_now || App.Quiet || Updater.Pending == null || !Updater.AutoInstall) return; Updater.ApplyPending(false); }
        /// <summary>업데이트하려고 껐다 켠 것이면 한 번만 참 (설정과 상관없이 탭을 되살림)</summary>
        public static bool Keep() { if (!Kit.GetBool("session.keep", false)) return false; Kit.Set("session.keep", null); return true; }
    }
}
