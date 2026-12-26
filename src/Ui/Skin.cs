// 화면 모양 한곳: 색 · 모서리 · 간격 · 글꼴 (모든 화면 부품과 내부 페이지가 여기 값만 씀) + 그리기 도우미
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using NowKit;
using NowKit.UI;

namespace ConNet
{
    public sealed class Skin
    {
        public static Skin Cur = Simple(false);
        public static event Action Changed;
        public string Id = "light"; public bool Dark, Claude, Gradient; public int Radius = 8; public float FontScale = 1f; public string Density = "normal";
        public Color Window, Surface, Surface2, Line, Ctl, Text, Sub, Accent, OnAccent, Accent2, Good, Warn, Danger, Marker; Color _trust;
        /// <summary>신뢰하는 사이트의 주황. 어느 테마에서든 주소 칸 위에서 읽히도록 (대비 4.6 이상) 밝기를 맞춤</summary>
        public Color Trust { get { if (_trust.A != 0) return _trust; for (double l = Dark ? .62 : .46; l > .1 && l < .95; l += Dark ? .01 : -.01) { var c = Orange(l); if (Ratio(c, Surface) >= 4.6 && Ratio(c, Hover) >= 4.5) return _trust = c; } return _trust = Text; } }
        static Color Orange(double l) { double q = (1 - Math.Abs(2 * l - 1)) * .95, x = q * 26 / 60, m = l - q / 2; return Color.FromArgb(255, (int)Math.Round((q + m) * 255), (int)Math.Round((x + m) * 255), (int)Math.Round(m * 255)); }
        public static double Ratio(Color a, Color b) { double L(Color c) { double F(int v) { double s = v / 255.0; return s <= .03928 ? s / 12.92 : Math.Pow((s + .055) / 1.055, 2.4); } return .2126 * F(c.R) + .7152 * F(c.G) + .0722 * F(c.B); } double x = L(a), y = L(b); return (Math.Max(x, y) + .05) / (Math.Min(x, y) + .05); }
        public Color Hover => Mix(Surface, Text, Dark ? 0.10 : 0.06); public Color HoverW => Mix(Window, Text, Dark ? 0.09 : 0.06); public Color Press => Mix(Surface, Text, 0.14);

        public static readonly Color Brand = Hex("#1F5BD8");
        public static Color Hex(string h) { try { h = h.TrimStart('#'); return Color.FromArgb(255, int.Parse(h.Substring(0, 2), NumberStyles.HexNumber), int.Parse(h.Substring(2, 2), NumberStyles.HexNumber), int.Parse(h.Substring(4, 2), NumberStyles.HexNumber)); } catch { return Color.Gray; } }
        public static string Hex(Color c) => "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        public static Color Mix(Color a, Color b, double k) => Color.FromArgb(255, (int)(a.R + (b.R - a.R) * k), (int)(a.G + (b.G - a.G) * k), (int)(a.B + (b.B - a.B) * k));
        static Skin Of(string id, bool dark, string c) { var p = c.Split(' '); Color H(int i) => Hex(p[i]); return new Skin { Id = id, Dark = dark, Window = H(0), Surface = H(1), Surface2 = H(2), Line = H(3), Text = H(4), Sub = H(5), Accent = H(6), OnAccent = H(7), Accent2 = H(8), Good = H(9), Warn = H(10), Danger = H(11), Marker = Mix(H(1), H(6), 0.18), Ctl = Mix(H(3), H(4), 0.35) }; }
        /// <summary>역할 순서: window surface surface2 line text sub accent onAccent accent2 good warn danger (Now 앱 공통 팔레트와 같음)</summary>
        public static Skin Simple(bool dark) => dark ? Of("dark", true, "101214 1B1D20 26292E 33373D F0F2F4 A5ABB3 6993EA 101114 5FA8F5 4CC38A E0A93B FF6B6B") : Of("light", false, "ECEFF1 FFFFFF F1F3F5 DDE1E5 16191D 5C646E 1F5BD8 FFFFFF 2468C8 1F7A3D 8A5A00 C62F36");
        public static Skin ClaudeEdition(bool dark) { var s = dark ? Of("claude-dark", true, "1D1B20 27242A 332F36 443F46 EEE6D8 B5AAA0 EB9670 2A1409 8AC2BC 93C48C E3B45F F2938F") : Of("claude-light", false, "F3EFE6 FBF8F1 EAE4D7 D5CCBA 26242C 625C58 A8492A FFFAF2 2A6468 3A6B3C 855600 A32B34"); s.Claude = true; s.Radius = 10; s.Ctl = Hex(dark ? "857C80" : "877C69"); s.Marker = Hex(dark ? "5C4A1E" : "F0D68A"); return s; }
        public static Skin FromPalette(string id, bool dark, IList<string> c, int radius, bool gradient) { var s = Of(id, dark, string.Join(" ", c.Select(x => x.TrimStart('#')))); s.Radius = Math.Max(0, Math.Min(20, radius)); s.Gradient = gradient; return s; }

        /// <summary>설정(theme …)에서 지금 쓸 모양을 고름</summary>
        public static Skin Pick(string id, bool sysDark)
        {
            if (id == "auto") id = sysDark ? Opts.Str("theme.dark") : Opts.Str("theme.light");
            switch (id)
            {
                case "dark": return Simple(true); case "claude-light": return ClaudeEdition(false); case "claude-dark": return ClaudeEdition(true);
                case "lightplus": case "darkplus": return Palettes.Current(id == "darkplus") ?? Simple(id == "darkplus");
                default: return Simple(false);
            }
        }
        static bool _sysDark;
        public static void Load()
        {
            _sysDark = Kit.SystemDark; Cur = Pick(Opts.Str("theme"), _sysDark); if (Opts.Str("density") != "auto") Cur.Density = Opts.Str("density");
            // NowKit 대화 상자도 같은 색으로
            var t = Theme.All[Cur.Dark ? 1 : 0].Clone(); t.Window = Cur.Window; t.Surface = Cur.Surface; t.Surface2 = Cur.Surface2; t.Border = Cur.Line; t.Text = Cur.Text; t.SubText = Cur.Sub; t.Accent = Cur.Accent; t.AccentText = Cur.OnAccent; t.AccentHover = Mix(Cur.Accent, Cur.Text, 0.12);
            t.TitleBar = t.TitleBar2 = Cur.Window; t.TitleText = Cur.Text; t.Input = Cur.Surface; t.InputBorder = Cur.Ctl; t.InputText = Cur.Text; t.Hover = Cur.Hover; t.Pressed = Cur.Press; t.Radius = Math.Min(12, Cur.Radius); t.CardRadius = Math.Min(14, Cur.Radius + 4); t.Danger = Cur.Danger; t.Good = Cur.Good; t.Warn = Cur.Warn; t.Sidebar = t.Sidebar2 = Cur.Surface; t.SidebarText = Cur.Sub;
            T.Cur = t; T.UiScale = (float)Opts.Num("ui.scale") / 100f; Fonts.Reset(); Changed?.Invoke();
        }
        public static void SystemChanged() { if (Opts.Str("theme") == "auto" && Kit.SystemDark != _sysDark) Load(); }
        public int RowH => Density == "compact" ? 26 : Density == "roomy" ? 40 : 32;
        /// <summary>내부 페이지에 넘기는 CSS 변수</summary>
        public Dictionary<string, object> Css() => MiniJson.O("id", Id, "dark", Dark, "claude", Claude, "gradient", Gradient, "radius", Radius, "density", Density, "c", MiniJson.O("window", Hex(Window), "surface", Hex(Surface), "surface2", Hex(Surface2), "line", Hex(Line), "ctl", Hex(Ctl), "text", Hex(Text), "sub", Hex(Sub), "accent", Hex(Accent), "onAccent", Hex(OnAccent), "accent2", Hex(Accent2), "trust", Hex(Trust), "good", Hex(Good), "warn", Hex(Warn), "danger", Hex(Danger), "marker", Hex(Marker)));
    }

    public static class Fonts
    {
        static readonly Dictionary<string, Font> C = new Dictionary<string, Font>();
        static readonly HashSet<string> Have = new HashSet<string>(new InstalledFontCollection().Families.Select(f => f.Name));
        public static readonly string IconName = Have.Contains("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
        static readonly string Serif = new[] { "Noto Serif KR", "Nanum Myeongjo", "Batang" }.FirstOrDefault(Have.Contains) ?? "Segoe UI";
        public static void Reset() { lock (C) C.Clear(); }
        /// <summary>글꼴 (px, 이미 배율이 곱해진 크기)</summary>
        public static Font Px(float px, bool bold = false, string family = null)
        {
            string n = family ?? "Segoe UI"; px = (float)Math.Round(px * 2) / 2; string k = n + "|" + px + (bold ? "b" : "");
            lock (C) { if (C.TryGetValue(k, out var f)) return f; try { f = new Font(n, px, bold ? FontStyle.Bold : FontStyle.Regular, GraphicsUnit.Pixel); } catch { f = new Font(FontFamily.GenericSansSerif, px, GraphicsUnit.Pixel); } return C[k] = f; }
        }
        public static Font Icon(float px) => Px(px, false, IconName);
        public static Font Head(float px) => Skin.Cur.Claude && px >= 16 ? Px(px, true, Serif) : Px(px, true);
    }

    /// <summary>그리기 도우미</summary>
    public static class G
    {
        public static void Hq(Graphics g) { g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality; g.InterpolationMode = InterpolationMode.HighQualityBicubic; }
        public static GraphicsPath Round(RectangleF r, float rad, bool tl = true, bool tr = true, bool br = true, bool bl = true)
        {
            var p = new GraphicsPath(); rad = Math.Min(rad, Math.Min(r.Width, r.Height) / 2); float d = rad * 2; if (d < 1) { p.AddRectangle(r); return p; }
            if (tl) p.AddArc(r.X, r.Y, d, d, 180, 90); else p.AddLine(r.X, r.Y, r.X, r.Y); if (tr) p.AddArc(r.Right - d, r.Y, d, d, 270, 90); else p.AddLine(r.Right, r.Y, r.Right, r.Y);
            if (br) p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); else p.AddLine(r.Right, r.Bottom, r.Right, r.Bottom); if (bl) p.AddArc(r.X, r.Bottom - d, d, d, 90, 90); else p.AddLine(r.X, r.Bottom, r.X, r.Bottom);
            p.CloseFigure(); return p;
        }
        public static void Fill(Graphics g, Color c, RectangleF r, float rad) { if (r.Width <= 0 || r.Height <= 0) return; using (var b = new SolidBrush(c)) if (rad < 0.5f) g.FillRectangle(b, r); else using (var p = Round(r, rad)) g.FillPath(b, p); }
        public static void Box(Graphics g, Color c, RectangleF r, float rad, float w = 1) { r.Inflate(-w / 2, -w / 2); using (var pen = new Pen(c, w)) using (var p = Round(r, rad)) g.DrawPath(pen, p); }
        public const TextFormatFlags L = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding, Mid = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
        /// <summary>글자도 그림의 자르기를 따르게 (탭 줄처럼 옆 것 위로 넘치면 안 되는 곳에서만 켬)</summary>
        public static bool Clipped;
        public static void Text(Graphics g, string s, Font f, Rectangle r, Color c, TextFormatFlags fl = L) => TextRenderer.DrawText(g, s, f, r, c, fl | (Clipped ? TextFormatFlags.PreserveGraphicsClipping : 0));
        public static int W(string s, Font f) => string.IsNullOrEmpty(s) ? 0 : TextRenderer.MeasureText(s, f, new Size(99999, 999), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
        static readonly Graphics _mg = Graphics.FromImage(new Bitmap(1, 1));
        /// <summary>이어 그릴 글의 진짜 너비 (W 는 앞뒤 여백이 조금 들어 있어, 조각을 이으면 사이가 벌어짐)</summary>
        public static int W0(string s, Font f) => string.IsNullOrEmpty(s) ? 0 : TextRenderer.MeasureText(_mg, s, f, new Size(99999, 999), TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
        [System.Runtime.InteropServices.DllImport("uxtheme.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)] static extern int SetWindowTheme(IntPtr h, string app, string id);
        /// <summary>Windows 가 그리는 부분(스크롤 막대 · 고르는 칸의 화살표)도 어두운 모양으로</summary>
        public static T Native<T>(T c) where T : Control { void Do() { try { SetWindowTheme(c.Handle, Skin.Cur.Dark ? c is ComboBox ? "DarkMode_CFD" : "DarkMode_Explorer" : null, null); } catch { } } c.HandleCreated += (s, e) => Do(); Skin.Changed += () => { if (c.IsHandleCreated && !c.IsDisposed) Do(); }; if (c.IsHandleCreated) Do(); return c; }
        public static void Icon(Graphics g, string glyph, float px, Rectangle r, Color c) => TextRenderer.DrawText(g, glyph, Fonts.Icon(px), r, c, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | (Clipped ? TextFormatFlags.PreserveGraphicsClipping : 0));
    }

    /// <summary>직접 그리는 화면 부품의 바탕: 깜빡임 없음 · 모니터 배율 · 모양이 바뀌면 다시 그림</summary>
    public class Ctl : Control
    {
        public Ctl() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); SetStyle(ControlStyles.Selectable, false); }
        public float K => Dpi.Of(this);
        public int D(double v) => (int)Math.Round(v * K);
        protected Skin S => Skin.Cur;
        protected Font F(double px = 13, bool bold = false) => Fonts.Px((float)px * K * Skin.Cur.FontScale, bold);
        protected Font Hd(double px) => Fonts.Head((float)px * K * Skin.Cur.FontScale);
        protected static string Tr(string ko) => I18n.T(ko);
        public virtual void SkinChanged() { Invalidate(); foreach (Control c in Controls) (c as Ctl)?.SkinChanged(); }
    }
    public static class Dpi
    {
        /// <summary>창이 있는 모니터 배율 × 사용자 배율</summary>
        public static float Of(Control c) { var f = c.FindForm(); int d = f != null && f.IsHandleCreated ? ThemedForm.WindowDpi(f.Handle) : T.SystemDpi; return d / 96f * T.UiScale; }
    }

    /// <summary>아이콘 글자 (Segoe Fluent Icons · MDL2 에 모두 있는 것)</summary>
    public static class Ic
    {
        public const string Timer = "\uE916", Board = "\uF0E2", Compare = "\uE8AB", Back = "\uE72B", Fwd = "\uE72A", Reload = "\uE72C", Stop = "\uE711", Home = "\uE80F", Add = "\uE710", More = "\uE712", Down = "\uE896", Star = "\uE734", StarOn = "\uE735", Lock = "\uE72E", Unlock = "\uE785", Shield = "\uEA18", Gear = "\uE713", Find = "\uE721", Clock = "\uE81C", Pin = "\uE718", Mute = "\uE74F", Sound = "\uE767", Globe = "\uE774", Camera = "\uE722", Read = "\uE736", Marks = "\uE8F1", Folder = "\uE8B7", Page = "\uE7C3", Copy = "\uE8C8", Share = "\uE72D", Qr = "\uED14", Print = "\uE749", Zoom = "\uE71E", Full = "\uE740", Game = "\uE7FC", Gauge = "\uEC4A", Battery = "\uE83F", Dev = "\uEC7A", Code = "\uE943", Tabs = "\uE7C4", Side = "\uE90D", SideL = "\uE90C", Split = "\uE89A", Sync = "\uE895", Phone = "\uE8EA", Color = "\uE790", Note = "\uE70B", Pip = "\uE8A7", ChDown = "\uE70D", ChUp = "\uE70E", ChLeft = "\uE76B", ChRight = "\uE76C", Trash = "\uE74D", Edit = "\uE70F", Check = "\uE73E", Warn = "\uE7BA", Info = "\uE946", Private = "\uE727", Drop = "\uEF3C", Lang = "\uF2B7", Sleep = "\uE708", Window = "\uE78B", Ext = "\uEA86", Keyb = "\uE765", Task = "\uE9D9", List = "\uE8FD", Pause = "\uE769", Play = "\uE768", Person = "\uE77B", Bell = "\uEA8F", Mic = "\uE720", Loc = "\uE81D", Link = "\uE71B", Save = "\uE74E", Undo = "\uE7A7", Crop = "\uE7A8", Pen = "\uED5F", Flag = "\uE7C1", Bulb = "\uEA80", Box = "\uE7B8", Doc = "\uE8A5", Img = "\uE8B9", Video = "\uE714", Music = "\uE8D6", Zip = "\uF012", Exe = "\uECAA";
        public static string File(string name) { switch (System.IO.Path.GetExtension(name ?? "").ToLowerInvariant()) { case ".zip": case ".7z": case ".rar": case ".tar": case ".gz": case ".xz": case ".zst": case ".iso": return Zip; case ".png": case ".jpg": case ".jpeg": case ".gif": case ".webp": case ".svg": case ".bmp": case ".avif": return Img; case ".mp4": case ".mkv": case ".webm": case ".mov": case ".avi": return Video; case ".mp3": case ".flac": case ".wav": case ".m4a": case ".ogg": case ".opus": return Music; case ".exe": case ".msi": case ".bat": case ".cmd": case ".ps1": case ".apk": case ".msix": return Exe; case ".pdf": case ".doc": case ".docx": case ".hwp": case ".hwpx": case ".txt": case ".xlsx": case ".pptx": return Doc; default: return Page; } }
    }

    /// <summary>플러스 테마 팔레트. NowKit 공용 팔레트가 들어오면 그쪽 저장소를 읽음</summary>
    public static class Palettes
    {
        public static Func<bool, Skin> Source;
        public static Skin Current(bool dark) { try { return Source?.Invoke(dark); } catch { return null; } }
    }
}
