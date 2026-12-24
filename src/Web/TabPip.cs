// 탭의 영상을 작은 창으로: 영상이 있는 틀(안쪽 틀 · 다른 사이트의 재생기까지) 찾기, 그 틀만 창 가득 보이게 하기, 재생 조작을 주고받기.
// 도우미(js/pip.js)는 쓸 때만 넣으므로 쓰지 않는 탭에는 아무 일도 없음
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using ConNet.Filter;
using Microsoft.Web.WebView2.Core;
using NowKit;

namespace ConNet
{
    public sealed partial class Tab
    {
        /// <summary>떠 있는 작은 창 (없으면 null)</summary>
        public FloatWin Float; public bool Floating => Float != null; public Notice Card => Notice ?? Float?.Note;
        sealed class Kid { public string Sid, Frame, Url, From; }   // 다른 사이트의 틀: 엔진이 따로 떼어 놓아 세션으로만 말을 걸 수 있음
        readonly List<Kid> _kids = new List<Kid>(); bool _kidsOn;
        sealed class Frm { public string Sid, Id; public int Ctx; public Frm Up; }
        Frm _vf;   // 지금 작은 창에 있는 영상의 틀
        string AttachArgs => _wall ? AutoArgs : "{\"autoAttach\":true,\"waitForDebuggerOnStart\":false,\"flatten\":true,\"filter\":[{\"type\":\"iframe\",\"exclude\":false}]}";
        void KidIn(CoreWebView2DevToolsProtocolEventReceivedEventArgs e, Dictionary<string, object> m) { var i = m.O("targetInfo"); if (i.S("type") != "iframe") return; string sid = m.S("sessionId"); _kids.RemoveAll(k => k.Sid == sid || k.Frame == i.S("targetId")); _kids.Add(new Kid { Sid = sid, Frame = i.S("targetId"), Url = i.S("url"), From = string.IsNullOrEmpty(e.SessionId) ? null : e.SessionId }); SndKid(); }
        void KidOut(object o, CoreWebView2DevToolsProtocolEventReceivedEventArgs e) { try { string sid = MiniJson.Obj(MiniJson.Parse(e.ParameterObjectAsJson)).S("sessionId"); _kids.RemoveAll(k => k.Sid == sid); } catch { } }

        /// <summary>떠난 문서는 잠들어 대답하지 않을 수 있으므로 오래 기다리지 않음 (wait: 영상에 일이 생길 때까지)</summary>
        async Task<Dictionary<string, object>> CdpIn(string sid, string m, Dictionary<string, object> a, bool wait = false)
        {
            var w = W; if (w == null) return null; try { string s = a == null ? "{}" : MiniJson.Write(a); var q = sid == null ? w.CallDevToolsProtocolMethodAsync(m, s) : w.CallDevToolsProtocolMethodForSessionAsync(sid, m, s); if (!wait && await Task.WhenAny(q, Task.Delay(5000)) != q) { Kit.Log("작은 창: 대답 없음 " + m); _ = q.ContinueWith(t => { var _e = t.Exception; }); return null; } return MiniJson.Obj(MiniJson.Parse(await q)); } catch { return null; }
        }
        async Task<object> In(Frm f, string js, bool gesture = false, bool wait = false) { if (f == null) return null; var r = await CdpIn(f.Sid, "Runtime.evaluate", MiniJson.O("expression", js, "contextId", (double)f.Ctx, "returnByValue", true, "awaitPromise", true, "userGesture", gesture), wait); if (r == null) return null; if (r.ContainsKey("exceptionDetails")) { Kit.Log("작은 창: " + r.O("exceptionDetails").O("exception").S("description").Split('\n')[0]); return null; } return r.O("result").TryGetValue("value", out var v) ? v : null; }

        /// <summary>이 탭의 모든 틀에 도우미를 넣고 목록으로</summary>
        async Task<List<Frm>> Frms(bool kids)
        {
            var l = new List<Frm>(); if (Inside || C == null) return l; int gen = _gen;
            async Task One(string sid, Frm up)
            {
                var tree = await CdpIn(sid, "Page.getFrameTree", null); if (tree == null || gen != _gen) return; var fs = new List<(string id, string url, string par)>(); void Go(Dictionary<string, object> t, string p) { var f = t.O("frame"); fs.Add((f.S("id"), f.S("url"), p)); foreach (var c in t.Objs("childFrames")) Go(c, f.S("id")); } Go(tree.O("frameTree"), null);
                foreach (var f in fs.Take(30))
                {
                    if (f.id.Length == 0 || f.par != null && _kids.Any(k => k.Frame == f.id)) continue; var r = await CdpIn(sid, "Page.createIsolatedWorld", MiniJson.O("frameId", f.id, "worldName", "hn")); int ctx = r == null ? 0 : (int)r.N("executionContextId"); if (ctx == 0 || gen != _gen) continue;
                    var x = new Frm { Sid = sid, Id = f.id, Ctx = ctx, Up = f.par == null ? up : l.LastOrDefault(q => q.Id == f.par) ?? up }; if (await In(x, "typeof __pip") as string == "undefined") await In(x, Res.Text("js/pip.js") + "\n;0"); l.Add(x);
                }
            }
            await One(null, null); if (!kids) return l;
            if (!_wall && !_kidsOn) { _kidsOn = true; await Cdp("Target.setAutoAttach", AttachArgs); for (int i = 0; i < 8 && _kids.Count == 0; i++) await Task.Delay(40); await Task.Delay(120); }
            var top = l.FirstOrDefault(); var seen = new HashSet<string>(); for (int n = 0; n < 4; n++) { var k = _kids.Where(x => seen.Add(x.Sid)).Take(12).ToList(); if (k.Count == 0) break; foreach (var x in k) await One(x.Sid, l.LastOrDefault(q => q.Sid == x.From) ?? top); }
            return gen == _gen ? l : new List<Frm>();
        }
        async Task<(Frm f, Dictionary<string, object> s)> FindVideo(bool wide = true)
        {
            var l = await Frms(false); Frm best = null; Dictionary<string, object> bs = null; bool pick = l.Count > 0 && await In(l[0], "!!(globalThis.__hn&&__hn.pv&&__hn.pv.isConnected&&__hn.pv.localName==='iframe')") is bool b && b;
            async Task Look(IEnumerable<Frm> q) { foreach (var f in q) { var s = MiniJson.Obj(MiniJson.Parse(await In(f, "JSON.stringify(__pip.probe())") as string ?? "null")); if (s == null) continue; if (pick && f.Up != null && await Aimed(f)) s["s"] = s.N("s") + 1e12; if (best == null || s.N("s") > bs.N("s")) { best = f; bs = s; } } }
            await Look(l); if (wide && (best == null || pick && bs.N("s") < 1e12 || !bs.B("p"))) { var all = await Frms(true); await Look(all.Where(x => x.Sid != null)); } return (best, bs);
        }
        /// <summary>사용자가 단추를 누른 틀(iframe) 안에 있는가</summary>
        async Task<bool> Aimed(Frm f) { for (var x = f; x.Up != null; x = x.Up) if (await Owner(x, "function(){return __pip.aim(this)}") is bool b && b) return true; return false; }
        /// <summary>틀을 담은 iframe 요소에 일을 시킴 (바깥 문서의 격리된 공간에서)</summary>
        async Task<object> Owner(Frm f, string fn)
        {
            if (f.Up == null) return null; var o = await CdpIn(f.Up.Sid, "DOM.getFrameOwner", MiniJson.O("frameId", f.Id)); int bn = o == null ? 0 : (int)o.N("backendNodeId"); if (bn == 0) return null;
            var r = await CdpIn(f.Up.Sid, "DOM.resolveNode", MiniJson.O("backendNodeId", (double)bn, "executionContextId", (double)f.Up.Ctx)); string id = r?.O("object").S("objectId"); if (string.IsNullOrEmpty(id)) return null;
            var c = await CdpIn(f.Up.Sid, "Runtime.callFunctionOn", MiniJson.O("objectId", id, "functionDeclaration", fn, "returnByValue", true)); return c != null && c.O("result").TryGetValue("value", out var v) ? v : null;
        }
        /// <summary>커서가 올라간 틀에 영상이 있으면 단추를 보이게</summary>
        async void PipAsk() { try { var (f, s) = await FindVideo(); if (f != null && s != null && s.N("s") >= 1e12 && !Floating) await Mine("__hn.pipYes()"); await Mine("__hn.pv=null;0"); } catch (Exception ex) { Kit.Log("작은 창 찾기: " + ex.Message); } }
        public async Task<bool> HasVideo() { var (f, s) = await FindVideo(); return f != null && s.B("p"); }

        /// <summary>영상만 창 가득 보이게. null = 영상 없음, no = 사이트가 막음</summary>
        internal async Task<Dictionary<string, object>> PipOpen()
        {
            var (f, s) = await FindVideo(); if (f == null) { await Task.Delay(350); (f, s) = await FindVideo(); } if (f == null) return null; if (s.B("no")) return MiniJson.O("no", true); for (var x = f; x.Up != null; x = x.Up) if (!(await Owner(x, "function(){return __pip.frame(this)}") is bool b && b)) { Kit.Log("작은 창: 바깥 틀을 찾지 못함"); return null; }
            var r = MiniJson.Obj(MiniJson.Parse(await In(f, "JSON.stringify(__pip.open())") as string ?? "null")); if (r == null || r.B("no")) { await PipClose(f); return r; } _vf = f; foreach (var x in new[] { f, new Frm { Ctx = _content } }) if (x.Ctx != 0) await In(x, "globalThis.__hn&&(__hn.pv=null);0"); return r;
        }
        async Task PipClose(Frm f) { for (var x = f; x != null; x = x.Up) await In(x, "__pip.close();0"); }
        internal async Task PipClose() { var f = _vf; _vf = null; if (f != null && C != null) await PipClose(f); }
        internal async Task<Dictionary<string, object>> PipDo(string k, object v = null) => MiniJson.Obj(MiniJson.Parse(await In(_vf, "JSON.stringify(__pip.act(" + MiniJson.Write(k) + (v == null ? "" : "," + MiniJson.Write(v)) + "))", true) as string ?? "null"));
        internal async Task<Dictionary<string, object>> PipState() => MiniJson.Obj(MiniJson.Parse(await In(_vf, "JSON.stringify(__pip.state())") as string ?? "null"));
        internal async Task<List<object>> PipTracks() => MiniJson.Parse(await In(_vf, "JSON.stringify(__pip.act('tracks'))") as string ?? "null") as List<object> ?? new List<object>();
        /// <summary>영상에 무슨 일이 있을 때까지 기다림 (재생 · 멈춤 · 비율이 바뀜 · 사라짐). 문서가 바뀌면 null</summary>
        internal async Task<Dictionary<string, object>> PipWait() => MiniJson.Obj(MiniJson.Parse(await In(_vf, "__pip.wait()", false, true) as string ?? "null"));
        /// <summary>크기와 배율을 한 번에: 페이지가 아는 너비가 그대로라 좁은 화면용으로 다시 짜이지 않음</summary>
        internal void SizeTo(System.Drawing.Size s, double z) { try { if (C != null && s.Width > 0 && s.Height > 0) C.SetBoundsAndZoomFactor(new System.Drawing.Rectangle(System.Drawing.Point.Empty, s), z); } catch { } }
    }
}
