// 할 수 있는 일 한 표: 메뉴 · 도구 막대 · 단축키 · 제스처 · 명령 팔레트 · CLI 가 모두 이 표를 씀
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed class Act { public string Id, Name, Icon, Keys; public Action<BrowserForm, string> Run; public bool Hide; }

    public static class Actions
    {
        public static readonly List<Act> All = new List<Act>(); static readonly Dictionary<string, Act> M = new Dictionary<string, Act>();
        static void A(string id, string name, string icon, string keys, Action<BrowserForm, string> run, bool hide = false) { var a = new Act { Id = id, Name = name, Icon = icon, Keys = keys, Run = run, Hide = hide }; All.Add(a); M[id] = a; }
        static void A(string id, string name, string icon, string keys, Action<BrowserForm> run, bool hide = false) => A(id, name, icon, keys, (w, x) => run(w), hide);
        static Actions()
        {
            // 탭
            A("newtab", "새 탭", Ic.Add, "Ctrl+T", w => w.NewTab()); A("closetab", "탭 닫기", Ic.Stop, "Ctrl+W|Ctrl+F4", w => w.ClosePicked(w.Cur)); A("reopen", "닫은 탭 다시 열기", Ic.Undo, "Ctrl+Shift+T", w => w.Reopen(null)); A("duptab", "탭 복제", Ic.Copy, "Ctrl+Shift+K", w => w.Duplicate(w.Cur, true)); A("pintab", "탭 고정", Ic.Pin, "", w => w.Pin(w.Cur)); A("mute", "탭 소리 끄기/켜기", Ic.Sound, "Ctrl+M", w => w.Cur?.SetMute(!w.Cur.Muted));
            A("nexttab", "다음 탭", Ic.ChRight, "Ctrl+Tab|Ctrl+PageDown", w => w.Cycle(1, true)); A("prevtab", "이전 탭", Ic.ChLeft, "Ctrl+Shift+Tab|Ctrl+PageUp", w => w.Cycle(-1, true)); A("lasttab", "방금 보던 탭", Ic.Undo, "", w => w.LastTab()); A("movenext", "탭을 뒤로 옮기기", Ic.ChRight, "Ctrl+Shift+PageDown", w => w.Shift(1)); A("moveprev", "탭을 앞으로 옮기기", Ic.ChLeft, "Ctrl+Shift+PageUp", w => w.Shift(-1));
            for (int i = 1; i <= 8; i++) { int n = i; A("tab" + i, i + "번째 탭", Ic.Tabs, "Ctrl+D" + i, w => w.Nth(n), true); } A("tab9", "마지막 탭", Ic.Tabs, "Ctrl+D9", w => w.Nth(9), true);
            A("closeothers", "다른 탭 모두 닫기", Ic.Stop, "", w => w.CloseOthers(w.Cur)); A("closeright", "뒤쪽 탭 닫기", Ic.Stop, "", w => w.CloseAfter(w.Cur)); A("closedup", "같은 주소의 탭 정리", Ic.Tabs, "", w => w.CloseDuplicates()); A("grouptab", "탭 묶기", Ic.Folder, "Ctrl+G", w => w.GroupSel()); A("groupsite", "사이트끼리 묶기", Ic.Folder, "", w => w.GroupBySite()); A("ungroup", "묶음 풀기", Ic.Folder, "Ctrl+Shift+G", w => w.Ungroup(w.Cur)); A("searchtabs", "탭 찾기", Ic.Tabs, "Ctrl+Shift+A", w => { if (w.Compact) w.ShowOverview(true); else w.Cmd.Open(true); }); A("sorttabs", "탭을 사이트 순서로", Ic.List, "", w => w.SortTabs());
            A("sleepothers", "다른 탭 쉬게 하기", Ic.Sleep, "", w => w.SleepOthers()); A("discardothers", "안 보는 탭 메모리에서 내리기", Ic.Sleep, "", async w => { int n = await Governor.FreeNow(); w.Toast(I18n.F("탭 {0}개를 내렸습니다", n)); });
            // 이동
            A("back", "뒤로", Ic.Back, "Alt+Left|BrowserBack", w => w.Cur?.Back()); A("forward", "앞으로", Ic.Fwd, "Alt+Right|BrowserForward", w => w.Cur?.Forward()); A("reload", "새로 고침", Ic.Reload, "F5|Ctrl+R|BrowserRefresh", w => w.Cur?.Reload()); A("hardreload", "캐시 없이 새로 고침", Ic.Reload, "Ctrl+F5|Ctrl+Shift+R", w => w.Cur?.Reload(true)); A("stop", "멈추기", Ic.Stop, "", w => w.Cur?.Stop()); A("home", "홈", Ic.Home, "Alt+Home|BrowserHome", w => w.Cur?.Go(Opts.Str("home.url").Length > 0 ? Opts.Str("home.url") : Tab.Start)); A("address", "주소 상자로", Ic.Find, "Ctrl+L|Alt+D|F6", w => w.EditAddress()); A("websearch", "검색하기", Ic.Find, "Ctrl+E|Ctrl+K|BrowserSearch", w => w.EditAddress("")); A("up", "한 단계 위 주소", Ic.ChUp, "Alt+Up", w => w.GoUp()); A("pastego", "붙여 넣고 가기", Ic.Link, "", w => w.PasteGo());
            // 창
            A("gone", "사라지는 탭", Ic.Timer, "Ctrl+Alt+N", w => { Vanish.Open(w, Tab.Start, true); w.EditAddress(""); });
            A("newwindow", "새 창", Ic.Window, "Ctrl+N", w => { var n = App.NewWindow(w.Profile, false); n.Open(Tab.Start, null, true); }); A("private", "새 비공개 창", Ic.Private, "Ctrl+Shift+N", w => { var n = App.NewWindow(w.Profile, true); n.Open(Tab.Start, null, true); }); A("closewindow", "창 닫기", Ic.Stop, "Ctrl+Shift+W|Alt+F4", w => w.Close()); A("fullscreen", "전체 화면", Ic.Full, "F11", w => w.ToggleFull()); A("quit", "끝내기", Ic.Stop, "Ctrl+Shift+Q", w => { if (Downloads.OkToQuit(w)) App.Quit(); }); A("splitlr", "2분할 좌우", Ic.Split, "Ctrl+Shift+F2", w => w.LayoutPanes(2, false));
            A("splittb", "2분할 상하", Ic.Split, "Ctrl+Shift+F3", w => w.LayoutPanes(2, true));
            A("splitthree", "3분할", Ic.Split, "Ctrl+Shift+F4", w => w.LayoutPanes(3, false));
            A("splitfour", "4분할", Ic.Split, "Ctrl+Shift+F5", w => w.LayoutPanes(4, false));
            A("splitright", "분할", Ic.Split, "Ctrl+Shift+E", w => w.SplitMenuOrToggle()); A("splitclose", "분할 끝내기", Ic.Split, "", w => w.Unsplit()); A("splitturn", "분할 방향 바꾸기", Ic.Split, "", w => w.TurnSplit()); A("nextpane", "다음 칸으로", Ic.Split, "F8", w => w.NextPane()); A("workspaces", "작업 공간", Ic.Box, "Ctrl+Shift+S", w => w.SpaceMenu(w.Bar.Below("workspaces"))); A("nextspace", "다음 작업 공간", Ic.Box, "", w => w.CycleSpace(1));
            // 페이지
            A("find", "페이지에서 찾기", Ic.Find, "Ctrl+F", w => w.FindOpen()); A("findnext", "다음 찾기", Ic.ChDown, "F3", w => w.FindStep(true)); A("findprev", "이전 찾기", Ic.ChUp, "Shift+F3", w => w.FindStep(false)); A("print", "인쇄", Ic.Print, "Ctrl+P", w => w.Print()); A("pdf", "PDF 로 저장", Ic.Doc, "", w => w.SavePdf()); A("savepage", "페이지 저장", Ic.Save, "Ctrl+S", w => w.SavePage()); A("zoomin", "크게", Ic.Zoom, "Ctrl+Oemplus|Ctrl+Add", w => w.Cur?.ZoomStep(1)); A("zoomout", "작게", Ic.Zoom, "Ctrl+OemMinus|Ctrl+Subtract", w => w.Cur?.ZoomStep(-1)); A("zoomreset", "원래 크기", Ic.Zoom, "Ctrl+D0|Ctrl+NumPad0", w => w.Cur?.SetZoom(Opts.Num("zoom.def") / 100));
            A("reader", "읽기 모드", Ic.Read, "F9", w => w.Reader()); A("speak", "소리 내어 읽기", Ic.Sound, "Ctrl+Shift+U", w => w.Speak()); A("pip", "영상을 작은 창으로", Ic.Pip, "Alt+P", w => w.Pip()); A("pip.play", "작은 창: 재생/멈춤", Ic.Play, "", w => FloatWin.Run("play")); A("pip.back", "작은 창: 10초 뒤로", Ic.Back, "", w => FloatWin.Run("by", -10.0)); A("pip.fwd", "작은 창: 10초 앞으로", Ic.Fwd, "", w => FloatWin.Run("by", 10.0)); A("pip.next", "작은 창: 다음 영상", Ic.ChRight, "", w => FloatWin.Run("next")); A("pip.thru", "작은 창: 클릭이 뒤로 지나가게", Ic.Pip, "", w => FloatWin.Main?.SetThru(!FloatWin.Main.Thru)); A("pip.line", "작은 창 나란히 놓기", Ic.Pip, "", w => FloatWin.Arrange()); A("pip.shut", "작은 창 모두 닫기", Ic.Stop, "", async w => { foreach (var f in FloatWin.All.ToList()) await f.Shut(); }); A("capture", "페이지 전체 찍기", Ic.Camera, "Ctrl+Shift+X", w => w.Capture(true)); A("captureview", "보이는 부분 찍기", Ic.Camera, "", w => w.Capture(false)); A("qr", "이 페이지 QR", Ic.Qr, "", w => w.ShowQr()); A("translate", "고른 글 번역", Ic.Lang, "", w => w.TranslateSel(null)); A("copyurl", "주소 복사", Ic.Copy, "Ctrl+Shift+C", w => w.CopyUrl()); A("share", "PassOver 로 보내기", Ic.Share, "", w => w.ShareUrl(w.Cur?.Url)); A("shield", "이 사이트 차단 설정", Ic.Shield, "", w => w.SiteMenu(w.Bar.Below("shield"))); A("darkpage", "이 사이트 어둡게", Ic.Bulb, "", w => w.DarkPage()); A("clearsite", "이 사이트 자료 지우기", Ic.Trash, "", w => w.ClearSite());
            // 북마크 · 기록 · 옆 칸
            A("star", "북마크에 넣기", Ic.Star, "Ctrl+D", w => w.Star()); A("starall", "모든 탭 북마크", Ic.Star, "Ctrl+Shift+D", w => w.StarAll()); A("bookbar", "북마크 막대 보이기/숨기기", Ic.Marks, "Ctrl+Shift+B", w => Opts.Set("bookbar", Opts.Str("bookbar") == "always" ? "never" : "always")); A("bookmarks", "북마크 관리", Ic.Marks, "Ctrl+Shift+O", w => w.Open("now://bookmarks", null, true)); A("history", "방문 기록", Ic.Clock, "Ctrl+H", w => w.Open("now://history", null, true)); A("downloads", "내려받기", Ic.Down, "Ctrl+J", w => w.ToggleSide("downloads")); A("cleardata", "사용 기록 지우기", Ic.Trash, "Ctrl+Shift+Delete", w => w.Open("now://clear", null, true)); A("side", "옆 칸", Ic.Side, "F4", w => w.ToggleSide(null)); A("notes", "쪽지", Ic.Note, "Ctrl+Shift+Y", w => w.ToggleSide("notes")); A("sessions", "세션", Ic.Tabs, "", w => w.Open("now://sessions", null, true));
            // 도구
            A("board", "모음판", Ic.Board, "Alt+B", w => w.ToggleSide("board")); A("boardadd", "고른 글이나 이 페이지를 모음판에 넣기", Ic.Board, "Alt+Shift+B", w => { if (w.Cur != null) _ = w.Cur.Collect("page"); }); A("boardpage", "모음판 크게 보기", Ic.Board, "", w => w.Open("now://board", null, true));
            A("later", "나중에 이 자리부터 보기", Ic.Marks, "Alt+L", w => { if (w.Cur != null) _ = w.Cur.KeepSpot(); }); A("laterlist", "나중에 볼 자리 목록", Ic.Marks, "Alt+Shift+L", w => w.Open("now://later", null, true)); A("pinnote", "페이지에 쪽지 붙이기", Ic.Note, "Alt+N", w => { if (w.Cur != null) _ = w.Cur.PinNote(); }); A("pinlist", "붙인 쪽지 목록", Ic.Note, "", w => w.Open("now://later/notes", null, true));
            A("compare", "나란히 비교", Ic.Compare, "", w => w.CompareToggle()); A("comparefresh", "새로 받은 것과 비교", Ic.Compare, "", w => Compare.Fresh(w, w.Cur));
            A("sound", "소리 조절", Ic.Sound, "Alt+S", w => w.ToggleSide("sound")); A("soundstop", "소리 나는 것 모두 멈추기", Ic.Mute, "Alt+Shift+S", async w => { int n = await Sound.StopAll(); w.Toast(n > 0 ? I18n.F("탭 {0}개의 소리를 멈췄습니다", n) : I18n.T("멈출 소리가 없습니다"), n > 0 ? I18n.T("이어 듣기") : null, () => _ = Sound.GoAll()); });
            A("fixpage", "이 페이지 고치기", Ic.Edit, "", w => { if (w.Cur != null) { if (w.Cur.Fixing) w.Cur.FixEnd(); else _ = w.Cur.FixStart(); } }); A("fixview", "고친 것 끄고 원래 모습 보기", Ic.Undo, "", w => { if (w.Cur != null) w.Cur.FixView(!w.Cur.FixOff); }); A("fixlist", "고친 페이지", Ic.Edit, "", w => w.Open("now://fixes", null, true));
            A("paths", "방문 경로", Ic.Link, "", w => w.Open("now://path", null, true)); A("pathtab", "이 탭이 온 길", Ic.Link, "", w => { var t = w.Cur; if (t == null || t.Node.Length == 0) w.Toast(I18n.T(t != null && t.Private ? "비공개 탭은 방문 경로를 남기지 않습니다" : "이 탭에는 아직 방문 경로가 없습니다")); else w.Open("now://path/" + t.Node, null, true); });
            A("follow", "이 페이지가 바뀌면 알리기", Ic.Bell, "", w => { if (w.Cur?.C != null) _ = Watch.Start(w.Cur, ""); }); A("follow.part", "한 부분이 바뀌면 알리기…", Ic.Crop, "", w => Watch.Pick(w.Cur)); A("followlist", "바뀐 곳", Ic.Bell, "", w => w.Open("now://follow", null, true));
            A("siteinfo", "사이트 정보 (자물쇠)", Ic.Lock, "Alt+Shift+I", w => w.SiteMenu()); A("risks", "신뢰하는 사이트 목록", Ic.Person, "", w => w.Open("now://risks", null, true));
            A("nowapps", "Now 앱 웹 열기", Ic.Window, "", w => w.Open("now://nowapps", null, true));
            A("menu", "메뉴", Ic.More, "Alt+F|F10", w => w.MainMenu(w.Bar.Below("menu"))); A("overview", "한눈에 보기", "\uE8A9", "Ctrl+Up", w => w.ShowOverview(!w.Views.Visible)); A("style", "일반 방식 / ConNet 방식 바꾸기", Ic.Window, "", w => w.SwitchStyle()); A("palette", "명령 찾기", Ic.Find, "F2|Ctrl+Shift+P", w => { if (w.Compact) w.EditAddress(">"); else w.Cmd.Open(false); }); A("settings", "설정", Ic.Gear, "Ctrl+Oemcomma", w => w.Open("now://settings", null, true)); A("tasks", "성능과 작업 관리자", Ic.Task, "Shift+Escape", w => w.Open("now://tasks", null, true)); A("shields", "차단과 필터", Ic.Shield, "", w => w.Open("now://shields", null, true)); A("game", "게임 모드", Ic.Game, "", w => { Opts.Set("game", GameMode.Active ? "off" : "on"); GameMode.Poll(); }); A("saver", "배터리 절약 켜기/끄기", Ic.Battery, "", w => { Opts.Set("battery", Governor.Saver ? "off" : "on"); w.Toast(I18n.T(Governor.Saver ? "배터리 절약을 켰습니다" : "배터리 절약을 껐습니다")); }); A("themes", "테마", Ic.Color, "", w => w.Open("now://look", null, true)); A("extensions", "확장 프로그램", Ic.Ext, "", w => w.Open("now://extensions", null, true)); A("scripts", "스크립트와 스타일", Ic.Code, "", w => w.Open("now://scripts", null, true)); A("sync", "휴대폰과 맞추기", Ic.Sync, "", w => w.Open("now://sync", null, true)); A("profile", "프로필", Ic.Person, "", w => w.ProfileMenu(w.Bar.Below("profile"))); A("privatechip", "비공개 창", Ic.Private, "", w => w.Toast(I18n.T("이 창의 기록과 쿠키는 창을 닫으면 사라집니다")), true); A("tabsside", "탭 위치 바꾸기 (위/옆)", Ic.SideL, "", w => Opts.Set("tabs.pos", w.TabsPos == "top" ? "left" : "top"));
            // 개발
            A("devtools", "개발자 도구", Ic.Dev, "F12|Ctrl+Shift+I", w => w.DevTools()); A("source", "소스 보기", Ic.Code, "Ctrl+U", w => w.ViewSource()); A("devpage", "개발 · 요청 기록", Ic.Dev, "", w => w.DevPage()); A("emulate", "기기 흉내", Ic.Phone, "Ctrl+Shift+J", w => w.EmuMenu(w.Bar.Below("menu"))); A("picker", "화면 색 뽑기", Ic.Drop, "", w => w.PickColor()); A("flags", "실험 스위치", Ic.Flag, "", w => w.Open("now://flags", null, true));
        }
        public static bool Has(string id) => M.ContainsKey(id); public static Act Get(string id) => M.TryGetValue(id, out var a) ? a : null; public static string IconOf(string id) => Get(id)?.Icon ?? Ic.More;
        public static string Tip(string id) { var a = Get(id); if (a == null) return null; string k = Keymap.Show(id); return I18n.T(a.Name) + (k.Length > 0 ? "  (" + k + ")" : ""); }
        public static bool Run(BrowserForm w, string id, string arg = null) { var a = Get(id); if (a == null || w == null) return false; try { a.Run(w, arg); } catch (Exception ex) { Kit.Log("동작 " + id + ": " + ex); w.Toast(I18n.T("하지 못했습니다") + ": " + ex.Message); } return true; }
    }

    /// <summary>단축키: 기본표 + 사용자가 바꾼 것</summary>
    public static class Keymap
    {
        static Dictionary<Keys, string> _m; static Dictionary<string, string> _own;
        public static void Load()
        {
            _own = new Dictionary<string, string>(); try { foreach (var kv in MiniJson.Obj(MiniJson.Parse(Opts.Str("keys"))) ?? new Dictionary<string, object>()) if (kv.Value is string s && Actions.Has(kv.Key)) _own[kv.Key] = s; } catch { }
            var m = new Dictionary<Keys, string>(); foreach (var a in Actions.All.OrderBy(a => _own.ContainsKey(a.Id) ? 0 : 1)) foreach (var k in Of(a.Id).Split('|')) { var x = Parse(k); if (x != Keys.None && !m.ContainsKey(x)) m[x] = a.Id; } _m = m;
        }
        public static string Of(string id) { if (_own == null) Load(); return _own.TryGetValue(id, out var s) ? s : Actions.Get(id)?.Keys ?? ""; }
        public static bool Own(string id) => _own != null && _own.ContainsKey(id);
        public static string Find(Keys k) { if (_m == null) Load(); return _m.TryGetValue(k, out var s) ? s : null; }
        public static Keys Parse(string s) { var r = Keys.None; if (string.IsNullOrEmpty(s)) return r; foreach (var p in s.Split('+')) { switch (p) { case "Ctrl": r |= Keys.Control; break; case "Shift": r |= Keys.Shift; break; case "Alt": r |= Keys.Alt; break; default: if (Enum.TryParse(p, true, out Keys k)) r |= k; else return Keys.None; break; } } return (r & Keys.KeyCode) == Keys.None ? Keys.None : r; }
        public static string Text(Keys k) => ((k & Keys.Control) != 0 ? "Ctrl+" : "") + ((k & Keys.Shift) != 0 ? "Shift+" : "") + ((k & Keys.Alt) != 0 ? "Alt+" : "") + (k & Keys.KeyCode);
        /// <summary>글자를 넣는 데 쓰는 키를 빼앗지 않게: Ctrl · Alt 가 있거나 F 키 · 미디어 키만</summary>
        public static bool Allowed(Keys k) { var c = k & Keys.KeyCode; return c != Keys.None && c != Keys.ControlKey && c != Keys.ShiftKey && c != Keys.Menu && ((k & (Keys.Control | Keys.Alt)) != 0 || (c >= Keys.F1 && c <= Keys.F24) || (c >= Keys.BrowserBack && c <= Keys.LaunchApplication2) || (c == Keys.Escape && (k & Keys.Shift) != 0)) && !(k == (Keys.Control | Keys.C) || k == (Keys.Control | Keys.V) || k == (Keys.Control | Keys.X) || k == (Keys.Control | Keys.Z) || k == (Keys.Control | Keys.A) || k == (Keys.Alt | Keys.Tab) || k == (Keys.Control | Keys.Alt | Keys.Delete)); }
        public static string Set(string id, string keys)
        {
            if (!Actions.Has(id)) return "id"; if (_own == null) Load(); if (keys == null) _own.Remove(id); else { foreach (var p in keys.Split('|').Where(x => x.Length > 0)) { var k = Parse(p); if (!Allowed(k)) return "key"; foreach (var o in Actions.All) if (o.Id != id) { var l = Of(o.Id).Split('|').ToList(); if (l.RemoveAll(x => Parse(x) == k) > 0) _own[o.Id] = string.Join("|", l); } } _own[id] = keys; }
            Opts.Set("keys", MiniJson.Write(_own.ToDictionary(x => x.Key, x => (object)x.Value))); Load(); return null;
        }
        public static void Reset() { _own = new Dictionary<string, string>(); Opts.Reset("keys"); Load(); }
        public static string Show(string id) { string s = Of(id).Split('|')[0]; if (s.Length == 0) return ""; return Pretty(s); }
        public static string Pretty(string s) => string.Join("+", s.Split('+').Select(p => p.Length == 2 && p[0] == 'D' && char.IsDigit(p[1]) ? p.Substring(1) : p == "Oemplus" || p == "Add" ? "+" : p == "OemMinus" || p == "Subtract" ? "-" : p == "Oemcomma" ? "," : p == "OemPeriod" ? "." : p == "Left" ? "←" : p == "Right" ? "→" : p == "Up" ? "↑" : p == "Down" ? "↓" : p == "PageDown" || p == "Next" ? "PgDn" : p == "PageUp" || p == "Prior" ? "PgUp" : p == "Delete" ? "Del" : p == "Escape" ? "Esc" : p == "BrowserBack" ? "Back" : p));
    }

    /// <summary>마우스 제스처: 방향 → 하는 일</summary>
    public static class Gestures
    {
        public static readonly Dictionary<string, string> Def = new Dictionary<string, string> { { "L", "back" }, { "R", "forward" }, { "U", "newtab" }, { "D", "" }, { "UD", "reload" }, { "DR", "closetab" }, { "DL", "reopen" }, { "RU", "nexttab" }, { "LU", "prevtab" }, { "RD", "fullscreen" }, { "LD", "home" }, { "UR", "duptab" }, { "UL", "searchtabs" }, { "RL", "reader" }, { "LR", "palette" }, { "DU", "capture" } };
        public static Dictionary<string, string> All() { var d = new Dictionary<string, string>(Def); try { foreach (var kv in MiniJson.Obj(MiniJson.Parse(Opts.Str("gestures"))) ?? new Dictionary<string, object>()) if (kv.Value is string s && kv.Key.All(c => "LRUD".IndexOf(c) >= 0) && kv.Key.Length <= 8) d[kv.Key] = s; } catch { } return d; }
        public static string Arrow(string d) => d.Replace('L', '←').Replace('R', '→').Replace('U', '↑').Replace('D', '↓');
    }

    /// <summary>테마를 따르는 메뉴</summary>
    public sealed class Menu : ContextMenuStrip
    {
        public Menu(Control owner) { Renderer = new R(); float k = Dpi.Of(owner); Font = Fonts.Px(13 * k * Skin.Cur.FontScale); ShowImageMargin = true; ImageScalingSize = new System.Drawing.Size((int)(18 * k), (int)(18 * k)); BackColor = Skin.Cur.Surface; Padding = new Padding(2, 5, 2, 5); _k = k; Closed += (s, e) => { var c = SynchronizationContextPost; if (c != null) c.Post(_ => Dispose(), null); }; }
        static System.Threading.SynchronizationContext SynchronizationContextPost => System.Threading.SynchronizationContext.Current; readonly float _k;
        System.Drawing.Image Glyph(string g, System.Drawing.Color c) { int n = (int)(18 * _k); var b = new System.Drawing.Bitmap(n, n); using (var q = System.Drawing.Graphics.FromImage(b)) { q.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit; using (var br = new System.Drawing.SolidBrush(c)) using (var f = new System.Drawing.StringFormat { Alignment = System.Drawing.StringAlignment.Center, LineAlignment = System.Drawing.StringAlignment.Center }) q.DrawString(g, Fonts.Icon(14 * _k), br, new System.Drawing.RectangleF(0, 0, n, n), f); } return b; }
        public ToolStripMenuItem Add(string text, Action a, string icon = null, string key = null, bool on = true, bool check = false, ToolStripMenuItem to = null, System.Drawing.Image img = null)
        {
            var it = new ToolStripMenuItem(I18n.Exactly(text).Replace("&", "&&")) { Enabled = on, Checked = check, ForeColor = Skin.Cur.Text }; int p = (int)(4 * _k); it.Padding = new Padding(0, p, 0, p); if (key != null) { it.ShortcutKeyDisplayString = key; it.ShowShortcutKeys = true; } if (img != null) it.Image = img; else if (icon != null && !check) it.Image = Glyph(icon, on ? Skin.Cur.Sub : Skin.Cur.Line); if (a != null) it.Click += (s, e) => a(); if (to != null) to.DropDownItems.Add(it); else Items.Add(it); return it;
        }
        public ToolStripMenuItem Act(BrowserForm w, string id, bool on = true, bool check = false, ToolStripMenuItem to = null) { var a = Actions.Get(id); return Add(a.Name, () => Actions.Run(w, id), a.Icon, Keymap.Show(id), on, check, to); }
        public ToolStripMenuItem Sub(string text, string icon = null) { var it = Add(text, null, icon); it.DropDown.BackColor = Skin.Cur.Surface; ((ToolStripDropDownMenu)it.DropDown).Renderer = Renderer; it.DropDown.Font = Font; ((ToolStripDropDownMenu)it.DropDown).ImageScalingSize = ImageScalingSize; return it; }
        public void Sep(ToolStripMenuItem to = null) { var l = to != null ? to.DropDownItems : Items; if (l.Count > 0 && !(l[l.Count - 1] is ToolStripSeparator)) l.Add(new ToolStripSeparator()); }
        public void Head(string text) => Items.Add(new ToolStripLabel(text) { ForeColor = Skin.Cur.Sub, Font = Fonts.Px(12 * _k, true), Padding = new Padding((int)(6 * _k), (int)(4 * _k), 0, (int)(2 * _k)) });
        public void Pop(System.Drawing.Point screen) { while (Items.Count > 0 && Items[Items.Count - 1] is ToolStripSeparator) Items.RemoveAt(Items.Count - 1); if (Items.Count > 0) { Last = this; bool up = Up; Up = false; if (up) Show(screen, ToolStripDropDownDirection.AboveRight); else Show(screen); } }
        public static bool Up;   // 다음에 여는 메뉴는 위로 (아래쪽 막대에서)
        public static Menu Last;   // 시험에서 열린 메뉴 확인
        sealed class C : ProfessionalColorTable { static Skin S => Skin.Cur; public override System.Drawing.Color ToolStripDropDownBackground => S.Surface; public override System.Drawing.Color MenuBorder => S.Claude ? S.Ctl : S.Line; public override System.Drawing.Color MenuItemBorder => S.Claude ? S.Marker : S.Hover; public override System.Drawing.Color MenuItemSelected => S.Claude ? S.Marker : S.Hover; public override System.Drawing.Color MenuItemSelectedGradientBegin => MenuItemSelected; public override System.Drawing.Color MenuItemSelectedGradientEnd => MenuItemSelected; public override System.Drawing.Color ImageMarginGradientBegin => S.Surface; public override System.Drawing.Color ImageMarginGradientMiddle => S.Surface; public override System.Drawing.Color ImageMarginGradientEnd => S.Surface; public override System.Drawing.Color SeparatorDark => S.Line; public override System.Drawing.Color SeparatorLight => S.Surface; public override System.Drawing.Color CheckBackground => S.Surface; public override System.Drawing.Color CheckSelectedBackground => S.Hover; public override System.Drawing.Color CheckPressedBackground => S.Hover; public override System.Drawing.Color ButtonSelectedBorder => S.Accent; }
        sealed class R : ToolStripProfessionalRenderer
        {
            public R() : base(new C()) { RoundedEdges = false; }
            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) { var r = e.ImageRectangle; G.Icon(e.Graphics, Ic.Check, r.Height * 0.75f, r, Skin.Cur.Accent); }
            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) { e.ArrowColor = Skin.Cur.Sub; base.OnRenderArrow(e); }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) { e.TextColor = !e.Item.Enabled ? Skin.Mix(Skin.Cur.Sub, Skin.Cur.Surface, 0.45) : e.Item is ToolStripMenuItem m && e.Text == m.ShortcutKeyDisplayString ? Skin.Cur.Sub : e.Item is ToolStripLabel ? Skin.Cur.Sub : Skin.Cur.Text; base.OnRenderItemText(e); }
        }
    }
}
