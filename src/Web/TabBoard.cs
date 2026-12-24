// 모음판에 넣기: 페이지에서 고른 것을 읽어 옴. 끌어다 놓기는 옆 칸의 모음판이 받음. 모은 자리로 돌아가기
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using ConNet.Filter;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        /// <summary>오른쪽 단추로 누른 곳이 표의 줄이었는지 (페이지가 누르는 순간 알림)</summary>
        public DateTime RowAt; public Dictionary<string, object> SpotNow; static Tab _drag; static DateTime _dragAt;
        void DragMsg() { _drag = this; _dragAt = DateTime.UtcNow; }
        /// <summary>끌어다 놓은 것이 우리 탭에서 나온 것이면 그 탭</summary>
        public static Tab Dragged() { var t = _drag; _drag = null; return t != null && !t.Closed && t.C != null && (DateTime.UtcNow - _dragAt).TotalSeconds < 120 ? t : null; }
        static string Num(double v) => v.ToString(System.Globalization.CultureInfo.InvariantCulture);
        /// <summary>kind: text · image · link · row · page(고른 글이 없으면 페이지의 주소) · drag. x, y 는 창 안의 자리</summary>
        public async Task<BoardItem> Collect(string kind, double x = 0, double y = 0, string src = "", string href = "", string board = null)
        {
            if (C == null || Inside || !Urls.IsWeb(Url)) { Win?.Toast(I18n.T("웹 페이지에서 쓸 수 있습니다")); return null; } var bs = Profile.Boards; string u = Url, tt = Title;
            var o = await Mine("(" + Res.Text("js/grab.js").Replace("/*SEL*/null", Res.Text("js/sel.js")).Trim() + ")(" + MiniJson.Write(kind) + "," + Num(x) + "*innerWidth/" + Math.Max(1, Pane.Width) + "," + Num(y) + "*innerHeight/" + Math.Max(1, Pane.Height) + "," + MiniJson.Write(src ?? "") + "," + MiniJson.Write(href ?? "") + ")") as Dictionary<string, object>; if (o == null) { Win?.Toast(I18n.T("이 부분은 모음판에 넣을 수 없습니다")); return null; }
            bool lost = false; if (o.S("k") == "image") { var b = await Picture(o.S("src")); string f = b == null ? null : bs.Put(b); if (f != null) o["file"] = f; else if (Urls.IsWeb(o.S("src"))) { o["k"] = "link"; o["href"] = o.S("src"); lost = true; } }
            if (!Private) { o["url"] = u; o["title"] = tt; } else o.Remove("spot"); var i = bs.Add(o, board); if (i == null) { Win?.Toast(I18n.T("이 부분은 모음판에 넣을 수 없습니다")); return null; }
            string nm = bs.L.First(q => q.Id == i.B).Name; var w = Win; bool seen = w != null && w.Side.Visible && w.Side.Page == "board"; if (lost) w?.Toast(I18n.T("그림을 읽지 못해 주소만 넣었습니다")); else if (!seen) w?.Toast(I18n.F("“{0}” 에 넣었습니다", nm), I18n.T("보기"), () => w.ToggleSide("board", true)); return i;
        }
        /// <summary>페이지가 이미 받은 그림의 내용. 서버에 다시 묻지 않음</summary>
        async Task<byte[]> Picture(string src)
        {
            if (src.Length == 0) return null; byte[] raw = null; string b64 = null; if (src.StartsWith("data:") || src.StartsWith("blob:")) b64 = await Mine("fetch(" + MiniJson.Write(src) + ").then(r=>r.blob()).then(b=>new Promise(k=>{const f=new FileReader();f.onload=()=>k(f.result.split(',')[1]);f.readAsDataURL(b)}))") as string;
            else { var tr = await Cdp("Page.getFrameTree"); var q = new Queue<Dictionary<string, object>>(); if (tr != null) q.Enqueue(tr.O("frameTree")); for (int n = 0; q.Count > 0 && b64 == null && n < 40; n++) { var f = q.Dequeue(); foreach (var k in f.Objs("childFrames")) q.Enqueue(k); if (f.Objs("resources").Any() && f.Objs("resources").All(r => r.S("url") != src)) continue; try { var r = MiniJson.Obj(MiniJson.Parse(await W.CallDevToolsProtocolMethodAsync("Page.getResourceContent", MiniJson.Write(MiniJson.O("frameId", f.O("frame").S("id"), "url", src))))); if (r != null && r.B("base64Encoded")) b64 = r.S("content"); } catch { } } }
            if (string.IsNullOrEmpty(b64) || b64.Length > 55000000) return null; try { raw = Convert.FromBase64String(b64); } catch { return null; } if (Boards.Kind(raw) != null) return raw;
            // avif 같은 종류는 이 브라우저가 풀어 png 로
            b64 = await Mine("fetch('data:;base64," + b64 + "').then(r=>r.blob()).then(createImageBitmap).then(b=>{const c=new OffscreenCanvas(b.width,b.height);c.getContext('2d').drawImage(b,0,0);return c.convertToBlob({type:'image/png'})}).then(b=>new Promise(k=>{const f=new FileReader();f.onload=()=>k(f.result.split(',')[1]);f.readAsDataURL(b)})).catch(()=>null)") as string; try { return b64 == null ? null : Convert.FromBase64String(b64); } catch { return null; }
        }
        public async Task SpotShow(Dictionary<string, object> s) { var r = await Mine("(" + Res.Text("js/spot.js").Trim() + ")(" + MiniJson.Write(s) + "," + MiniJson.Write(Skin.Hex(Skin.Cur.Accent)) + ")") as string; if (r == "near" || r == "y" && s.S("q").Length > 0) Win?.Toast(I18n.T(r == "near" ? "그 글은 페이지에서 바뀌었습니다. 있던 자리를 보여 줍니다" : "그 글을 페이지에서 찾지 못했습니다")); }
        async void SpotSoon() { var s = SpotNow; SpotNow = null; string u = Url; await Task.Delay(300); if (!_closed && C != null && Url == u) await SpotShow(s); }

        // ── 모음판 칸에 놓기 ──
        public bool TakesDrop => Inside && Url.StartsWith("now://board");
        /// <summary>우리 탭에서 온 것이면 페이지에서 읽고, 다른 프로그램에서 온 것이면 놓은 글 · 주소 · 그림 파일을 넣음</summary>
        public async Task DropHere(IDataObject d)
        {
            var from = Dragged(); if (from != null) { if (await from.Collect("drag") != null) return; } var bs = Profile.Boards; int n = 0; try
            {
                if (d.GetDataPresent(DataFormats.FileDrop) && d.GetData(DataFormats.FileDrop) is string[] fs) foreach (var f in fs.Take(50)) { if (!Regex.IsMatch(f, @"\.(png|jpe?g|webp|gif)$", RegexOptions.IgnoreCase) || !File.Exists(f) || new FileInfo(f).Length > 40000000) continue; var x = bs.Put(File.ReadAllBytes(f)); if (x != null && bs.Add(MiniJson.O("k", "image", "file", x, "text", Path.GetFileNameWithoutExtension(f))) != null) n++; }
                else { string s = (d.GetData(DataFormats.UnicodeText) as string ?? "").Trim(); if (Urls.IsWeb(s) && s.IndexOf('\n') < 0) { if (bs.Add(MiniJson.O("k", "link", "href", s)) != null) n++; } else if (s.Length > 0 && bs.Add(MiniJson.O("k", "text", "text", s)) != null) n++; }
            }
            catch (Exception ex) { Kit.Log("모음판에 놓기: " + ex.Message); } if (n == 0) Win?.Toast(I18n.T("이 부분은 모음판에 넣을 수 없습니다"));
        }
        /// <summary>모아 둔 것의 페이지로. 열려 있는 탭이 있으면 그 탭에서</summary>
        public static void SpotOpen(BrowserForm w, Profile p, BoardItem i)
        {
            if (w == null || i.Url.Length == 0) return; if (w.Private || w.Profile != p) w = App.Windows.FirstOrDefault(x => !x.Private && x.Profile == p) ?? App.NewWindow(p, false); var t = w.Tabs.FirstOrDefault(x => x.C != null && !x.Loading && Follows.Same(x.Url, i.Url)); if (t != null) { w.Select(t); if (i.Spot != null) _ = t.SpotShow(i.Spot); } else { t = w.Open(i.Url, null, true); t.SpotNow = i.Spot; }
        }
    }
}
