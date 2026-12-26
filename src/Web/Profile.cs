// 프로필: 북마크 · 기록 · 사이트 설정 · 쪽지 · 스크립트 · 컨테이너를 사람(용도)마다 따로
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using NowKit;

namespace ConNet
{
    public sealed class Box { public string Id, Name; public Color Color; }   // 컨테이너

    public sealed class Profile
    {
        public string Id, Name; public Color Color; public string Dir;
        Bookmarks _b; History _h; Sites _s; Notes _n; Scripts _sc; Icons _ic;
        public Bookmarks Marks => _b ?? (_b = new Bookmarks(Path.Combine(Dir, "bookmarks.json")));
        public History History { get { if (_h == null) try { _h = new History(Path.Combine(Dir, "history.db")); } catch (Exception ex) { Kit.Log("기록 파일을 열 수 없어 새로 만듦: " + ex.Message); try { File.Move(Path.Combine(Dir, "history.db"), Path.Combine(Dir, "history.broken-" + DateTime.Now.Ticks + ".db")); } catch { } _h = new History(Path.Combine(Dir, "history.db")); } return _h; } }
        public Sites Sites => _s ?? (_s = new Sites(Path.Combine(Dir, "sites.json")));
        public Notes Notes => _n ?? (_n = new Notes(Path.Combine(Dir, "notes.json")));
        public Scripts Scripts => _sc ?? (_sc = new Scripts(Path.Combine(Dir, "scripts")));
        Logins _lg; public Logins Logins => _lg ?? (_lg = new Logins(Path.Combine(Dir, "logins.dat")));
        Risks _rk; /// <summary>보안 위험을 알고 열기로 한 주소</summary>
        public Risks Risks => _rk ?? (_rk = new Risks(Path.Combine(Dir, "risks.dat")));
        Fixes _fx; bool? _hasX; string FxF => Path.Combine(Dir, "fixes.json"); public Fixes Fixes { get { if (_fx == null) { _fx = new Fixes(FxF); _fx.Changed += () => { foreach (var t in App.Tabs.Where(t => t.Profile == this && t.C != null).ToList()) if (t.Inside) { if (t.Url.StartsWith("now://fixes")) Bridge.Push(t, "fixes", true); } else _ = t.FixSend(); }; } return _fx; } }
        public bool HasFixes => _fx != null ? _fx.All.Count > 0 || _fx.UndoCount > 0 : (_hasX ?? (_hasX = File.Exists(FxF))).Value && Fixes.All.Count > 0;
        Follows _fo; bool? _hasF; string FoF => Path.Combine(Dir, "follow.json"); public Follows Follows => _fo ?? (_fo = new Follows(FoF) { Profile0 = this }); /// <summary>따라가는 페이지가 없으면 파일도 읽지 않음</summary>
        public bool HasFollows => _fo != null ? _fo.All.Count > 0 : (_hasF ?? (_hasF = File.Exists(FoF))).Value && Follows.All.Count > 0;
        Pins _pi; bool? _hasP; string PiF => Path.Combine(Dir, "pins.json"); /// <summary>나중에 볼 자리 · 붙인 쪽지</summary>
        public Pins Pins { get { if (_pi == null) { _pi = new Pins(PiF); _pi.Changed += () => { foreach (var t in App.Tabs.Concat(App.Windows.Select(w => w.Side.WebTab)).Where(t => t != null && t.Profile == this && t.C != null).ToList()) if (t.Inside) { if (t.Url.StartsWith("now://later") || t.Url.StartsWith("now://pins")) Bridge.Push(t, "pins", true); } else _ = t.PinSend(); }; } return _pi; } }
        public bool HasPins => _pi != null ? _pi.All.Any(p => p.K == "note") : (_hasP ?? (_hasP = File.Exists(PiF))).Value && Pins.All.Any(p => p.K == "note");
        Boards _bo; public Boards Boards { get { if (_bo == null) { _bo = new Boards(Path.Combine(Dir, "board")); _bo.Changed += () => { foreach (var t in App.Tabs.Concat(App.Windows.Select(w => w.Side.WebTab)).Where(t => t != null && t.Profile == this && t.C != null && t.TakesDrop).ToList()) Bridge.Push(t, "board", true); }; } return _bo; } }
        public Icons Icons => _ic ?? (_ic = new Icons(Path.Combine(Dir, "icons")));
        public List<Box> Boxes = new List<Box>();
        public Box BoxOf(string id) => string.IsNullOrEmpty(id) ? null : Boxes.FirstOrDefault(b => b.Id == id);
        public void Save() { _b?.Save(); _s?.Save(); _n?.Save(); _sc?.Save(); }

        // ── 목록 ──
        static List<Profile> _all; static string Index => Path.Combine(Paths.Data, "profiles.json");
        static readonly string[] Colors = { "#1F5BD8", "#3B82F6", "#E2703A", "#8B5CF6", "#D9468F", "#6B8E23" };
        public static List<Profile> All
        {
            get
            {
                if (_all != null) return _all; _all = new List<Profile>();
                foreach (var o in Paths.ReadJson(Index).Objs("profiles")) { string id = o.S("id"); if (Good(id) && _all.All(p => p.Id != id)) _all.Add(Make(id, o.S("name", id), o.S("color", Colors[0]), o.Objs("boxes"))); }
                if (_all.Count == 0) { _all.Add(Make("main", "", Colors[0], null)); _all[0].Boxes.AddRange(new[] { new Box { Id = "work", Name = I18n.T("업무"), Color = Skin.Hex("#3B82F6") }, new Box { Id = "shop", Name = I18n.T("쇼핑"), Color = Skin.Hex("#E2703A") }, new Box { Id = "alt", Name = I18n.T("다른 계정"), Color = Skin.Hex("#8B5CF6") } }); SaveAll(); }
                return _all;
            }
        }
        static bool Good(string id) => id.Length > 0 && id.Length <= 24 && id.All(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9'));
        static Profile Make(string id, string name, string color, IEnumerable<Dictionary<string, object>> boxes) { var p = new Profile { Id = id, Name = name, Color = Skin.Hex(color), Dir = Paths.Dir(Path.Combine(Paths.Data, "profiles", id)) }; if (boxes != null) foreach (var b in boxes) if (Good(b.S("id"))) p.Boxes.Add(new Box { Id = b.S("id"), Name = b.S("name"), Color = Skin.Hex(b.S("color")) }); return p; }
        public static Profile Get(string id) => All.FirstOrDefault(p => p.Id == id) ?? All[0];
        public string Shown => Name.Length > 0 ? Name : I18n.T("기본 프로필");
        public static Profile Create(string name) { string id; int i = All.Count; do id = "p" + i++; while (All.Any(p => p.Id == id) || Directory.Exists(Path.Combine(Paths.Data, "profiles", id))); var x = Make(id, name.Trim(), Colors[All.Count % Colors.Length], null); All.Add(x); SaveAll(); return x; }
        public Box AddBox(string name, Color c) { string id; int i = Boxes.Count + 1; do id = "c" + i++; while (Boxes.Any(b => b.Id == id)); var x = new Box { Id = id, Name = name.Trim(), Color = c }; Boxes.Add(x); SaveAll(); return x; }
        public static void SaveAll() => Paths.Write(Index, MiniJson.Write(MiniJson.O("profiles", J.List(All.Select(p => (object)MiniJson.O("id", p.Id, "name", p.Name, "color", Skin.Hex(p.Color), "boxes", J.List(p.Boxes.Select(b => (object)MiniJson.O("id", b.Id, "name", b.Name, "color", Skin.Hex(b.Color))))))))));
        /// <summary>목록에서 빼고 폴더는 휴지통으로 보낼 수 있게 이름만 바꿔 둠</summary>
        public static bool Delete(string id) { var p = All.FirstOrDefault(x => x.Id == id); if (p == null || All.Count < 2 || App.Windows.Any(w => w.Profile == p)) return false; p._h?.Dispose(); All.Remove(p); SaveAll(); try { Microsoft.VisualBasic.FileIO.FileSystem.DeleteDirectory(p.Dir, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin); } catch (Exception ex) { Kit.Log("프로필 폴더: " + ex.Message); } return true; }
    }

    /// <summary>쪽지: 페이지마다 하나 + 자유 쪽지</summary>
    public sealed class Note { public string Id, Url, Text = ""; public double Mod; public string Title => (Text ?? "").Split('\n')[0].Trim(); }
    public sealed class Notes
    {
        readonly string _p; public readonly List<Note> All = new List<Note>(); bool _dirty;
        public Notes(string p) { _p = p; if (p != null) foreach (var o in Paths.ReadJson(p).Objs("notes")) All.Add(new Note { Id = o.S("id"), Url = o.ContainsKey("u") ? o.S("u") : null, Text = o.S("t"), Mod = o.N("m") }); }
        public Note For(string url) => All.FirstOrDefault(n => n.Url == url);
        public Note Put(string id, string url, string text) { var n = All.FirstOrDefault(x => x.Id == id); if (n == null) All.Insert(0, n = new Note { Id = Guid.NewGuid().ToString("N").Substring(0, 12), Url = url }); n.Text = text.Length > 200000 ? text.Substring(0, 200000) : text; n.Mod = J.Now; _dirty = true; return n; }
        public void Remove(string id) { All.RemoveAll(n => n.Id == id); _dirty = true; }
        public void Save() { if (_p != null && _dirty && Paths.Write(_p, MiniJson.Write(MiniJson.O("notes", J.List(All.Where(n => n.Text.Trim().Length > 0).Select(n => { var d = MiniJson.O("id", n.Id, "t", n.Text, "m", n.Mod); if (n.Url != null) d["u"] = n.Url; return (object)d; })))))) _dirty = false; }
    }

    /// <summary>사이트 아이콘: 호스트마다 32px PNG 하나</summary>
    public sealed class Icons
    {
        readonly string _dir; readonly Dictionary<string, Bitmap> _c = new Dictionary<string, Bitmap>();
        public Icons(string dir) { _dir = Paths.Dir(dir); }
        string F(string host) => Path.Combine(_dir, Filter.Hash.Str(host).ToString("x16") + ".png");
        public Bitmap Get(string host)
        {
            if (string.IsNullOrEmpty(host)) return null; if (_c.TryGetValue(host, out var b)) return b; if (_c.Count > 400) _c.Clear();
            try { string f = F(host); if (File.Exists(f)) using (var ms = new MemoryStream(File.ReadAllBytes(f))) using (var i = Image.FromStream(ms)) b = new Bitmap(i); } catch { b = null; }
            _c[host] = b; return b;
        }
        public void Put(string host, Bitmap b, bool save) { _c[host] = b; if (!save) return; try { string f = F(host); if (!File.Exists(f) || (DateTime.UtcNow - File.GetLastWriteTimeUtc(f)).TotalDays > 3) b.Save(f, System.Drawing.Imaging.ImageFormat.Png); } catch { } }
        public byte[] Png(string host) { try { string f = F(host); return File.Exists(f) ? File.ReadAllBytes(f) : null; } catch { return null; } }
        public static Bitmap Shrink(Image i, int n = 32) { var b = new Bitmap(n, n, System.Drawing.Imaging.PixelFormat.Format32bppPArgb); using (var g = Graphics.FromImage(b)) { G.Hq(g); double k = Math.Min((double)n / i.Width, (double)n / i.Height); float w = (float)(i.Width * k), h = (float)(i.Height * k); g.DrawImage(i, (n - w) / 2, (n - h) / 2, w, h); } return b; }
    }
}
