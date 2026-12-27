// 필터 목록: 공식 주소에서 받기 · 새로 고침 · 엮기. 받은 것은 lists 폴더에, 엮은 것은 filters.bin 에
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using NowKit;

namespace ConNet.Filter
{
    public sealed class ListInfo
    {
        public string Id, Name, Url, License, Home, DescKo; public bool Default, Trusted, Strict, Custom;
        public string File => Path.Combine(Paths.Lists, Id + ".txt");
    }

    public static class ListStore
    {
        public static readonly ListInfo[] Builtin =
        {
            new ListInfo { Id = "easylist", Name = "EasyList", Url = "https://easylist.to/easylist/easylist.txt", License = "GPLv3 / CC BY-SA 3.0", Home = "https://easylist.to/", DescKo = "전 세계 광고", Default = true },
            new ListInfo { Id = "easyprivacy", Name = "EasyPrivacy", Url = "https://easylist.to/easylist/easyprivacy.txt", License = "GPLv3 / CC BY-SA 3.0", Home = "https://easylist.to/", DescKo = "추적기 · 분석 도구", Default = true },
            new ListInfo { Id = "listkr", Name = "List-KR", Url = "https://cdn.jsdelivr.net/npm/@list-kr/filterslists@latest/dist/filterslist-uBlockOrigin.txt", License = "GPLv3", Home = "https://github.com/List-KR/List-KR", DescKo = "한국 사이트 광고 · 추적 · 차단 방해", Default = true },
            new ListInfo { Id = "ubo", Name = "uBlock filters", Url = "https://ublockorigin.github.io/uAssets/filters/filters.txt", License = "GPLv3", Home = "https://github.com/uBlockOrigin/uAssets", DescKo = "까다로운 광고 · 차단 방해 풀기", Default = true, Trusted = true },
            new ListInfo { Id = "ubo-unbreak", Name = "uBlock filters – Unbreak", Url = "https://ublockorigin.github.io/uAssets/filters/unbreak.txt", License = "GPLv3", Home = "https://github.com/uBlockOrigin/uAssets", DescKo = "잘못 막혀 깨지는 사이트 고치기", Default = true, Trusted = true },
            new ListInfo { Id = "ubo-badware", Name = "uBlock filters – Badware risks", Url = "https://ublockorigin.github.io/uAssets/filters/badware.txt", License = "GPLv3", Home = "https://github.com/uBlockOrigin/uAssets", DescKo = "위험한 사이트 경고", Default = true, Trusted = true },
            new ListInfo { Id = "ubo-privacy", Name = "uBlock filters – Privacy", Url = "https://ublockorigin.github.io/uAssets/filters/privacy.txt", License = "GPLv3", Home = "https://github.com/uBlockOrigin/uAssets", DescKo = "추적 매개변수 · 추적기 더 막기", Trusted = true, Default = true },
            new ListInfo { Id = "cookie", Name = "EasyList Cookie List", Url = "https://secure.fanboy.co.nz/fanboy-cookiemonster.txt", License = "GPLv3 / CC BY-SA 3.0", Home = "https://easylist.to/", DescKo = "쿠키 동의 창 숨기기" },
            new ListInfo { Id = "annoy", Name = "Fanboy's Annoyance List", Url = "https://secure.fanboy.co.nz/fanboy-annoyance.txt", License = "GPLv3 / CC BY-SA 3.0", Home = "https://easylist.to/", DescKo = "알림 권유 · 소셜 단추 · 떠다니는 창" },
            new ListInfo { Id = "urlhaus", Name = "Malicious URL Blocklist", Url = "https://malware-filter.gitlab.io/malware-filter/urlhaus-filter-ag-online.txt", License = "CC BY-SA 4.0 / MIT", Home = "https://gitlab.com/malware-filter/urlhaus-filter", DescKo = "악성 코드 주소" },
            new ListInfo { Id = "lowe", Name = "Peter Lowe's list", Url = "https://pgl.yoyo.org/adservers/serverlist.php?hostformat=adblockplus&showintro=1&mimetype=plaintext", License = "McRae GPL", Home = "https://pgl.yoyo.org/adservers/", DescKo = "광고 · 추적 서버 이름" },
        };
        public static volatile Engine Current; public static volatile Engine Mine;
        public static event Action Ready; public static string State = ""; public static bool Busy => _busy != 0;
        static int _busy; static readonly object Lock = new object();
        static string Bin => Path.Combine(Paths.Lists, "filters.bin");
        static string Meta => Path.Combine(Paths.Lists, "lists.json");

        public static List<ListInfo> All()
        {
            var l = Builtin.ToList();
            foreach (var o in Opts.Obj("lists.custom").OfType<Dictionary<string, object>>()) { string u = o.S("url"); if (!u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) continue; l.Add(new ListInfo { Id = "c" + Hash.Str(u).ToString("x"), Name = o.S("name", Urls.Host(u)), Url = u, License = "—", Home = u, DescKo = "직접 넣은 목록", Custom = true, Default = true }); }
            return l;
        }
        /// <summary>lists.on: "+id -id" 처럼 기본과 다른 것만 저장</summary>
        public static bool IsOn(ListInfo x) { var w = Opts.Words("lists.on"); if (w.Contains("-" + x.Id)) return false; return x.Default || w.Contains("+" + x.Id) || (x.Id == "cookie" && Opts.On("cookiebanner")); }
        public static void Turn(string id, bool on) { var x = All().FirstOrDefault(l => l.Id == id); if (x == null) return; var w = Opts.Words("lists.on"); w.Remove("+" + id); w.Remove("-" + id); if (on != x.Default) w.Add((on ? "+" : "-") + id); Opts.Set("lists.on", string.Join(" ", w)); }
        public static bool TrustedOn(ListInfo x) => x.Trusted || Opts.Words("lists.on").Contains("!" + x.Id);

        static string Key()
        {
            var sb = new StringBuilder("3"); foreach (var x in All().Where(IsOn)) { var f = new FileInfo(x.File); sb.Append('|').Append(x.Id).Append(TrustedOn(x) ? "!" : "").Append(f.Exists ? f.Length + "." + f.LastWriteTimeUtc.Ticks : "-"); }
            return sb.ToString();
        }
        /// <summary>시작할 때: 저장본이 맞으면 바로(몇 ms), 아니면 엮음. 받은 목록이 없으면 받기</summary>
        public static void Start()
        {
            CompileMine(); var e = Engine.Load(Bin, Key()); if (e != null) { Current = e; Ready?.Invoke(); }
            Task.Run(async () => { try { if (e == null) Rebuild(); if (Opts.On("lists.auto")) await Update(false); } catch (Exception ex) { Kit.Log("필터 준비 실패: " + ex.Message); } });
        }
        public static void Rebuild()
        {
            lock (Lock)
            {
                var w = System.Diagnostics.Stopwatch.StartNew(); var on = All().Where(IsOn).Select(x => (x, t: Read(x))).Where(x => x.t != null).ToList(); string k = Key();
                var e = Engine.Compile(on.Select(x => new ListText { Id = x.x.Id, Text = x.t, Trusted = TrustedOn(x.x) })); e.Key = k;
                if (on.Count > 0) try { e.Save(Bin, k); } catch (Exception ex) { Kit.Log("필터 저장 실패: " + ex.Message); }
                Current = e; Kit.Log($"필터 엮기: 목록 {on.Count} · 규칙 {e.NetRules}+{e.CosRules} · {w.ElapsedMilliseconds}ms"); GC.Collect(2, GCCollectionMode.Optimized);
            }
            Ready?.Invoke();
        }
        // ── 마지막으로 좋았던 목록: 새것을 넣을 때 앞의 것을 .bak 으로 남기고, 파일이 잘렸거나 깨졌으면 그것으로 되돌림 ──
        internal static bool Whole(string t) => t != null && LooksList(t) && t.IndexOf('\0') < 0;
        static string Text(string path) { try { return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null; } catch { return null; } }
        internal static string Read(ListInfo x)
        {
            string t = Text(x.File); if (Whole(t)) return t; string b = Text(x.File + ".bak"); if (!Whole(b)) return null; Kit.Log("목록이 깨져 앞의 것으로 되돌림: " + x.Id); try { File.Copy(x.File + ".bak", x.File, true); } catch { } var m = Paths.ReadJson(Meta); m[x.Id] = MiniJson.O("t", 0.0, "etag", "", "days", 1.0); Paths.Write(Meta, MiniJson.Write(m)); return b;
        }
        internal static int Lines(string t) { int n = 0; foreach (char c in t) if (c == '\n') n++; return n; }
        /// <summary>갑자기 크게 줄어든 목록은 배포가 잘못된 것일 수 있어 사흘 동안 받지 않고 앞의 것을 씀</summary>
        internal static bool Shrunk(string old, string now) { int a = Lines(old), b = Lines(now); return a > 200 && b < a * 0.4; }
        public static bool HasPrev(string id) { var x = All().FirstOrDefault(l => l.Id == id); return x != null && File.Exists(x.File + ".bak"); }
        /// <summary>앞의 목록으로 되돌리기: 두 파일을 맞바꾸고 이틀 동안 새로 받지 않음</summary>
        public static bool Back(string id)
        {
            var x = All().FirstOrDefault(l => l.Id == id); if (x == null || _busy != 0) return false; string a = Text(x.File), b = Text(x.File + ".bak"); if (!Whole(b)) return false; lock (Lock) { if (!Paths.Write(x.File, b)) return false; }
            var m = Paths.ReadJson(Meta); m[id] = MiniJson.O("t", J.Now, "etag", "", "days", 2.0); Paths.Write(Meta, MiniJson.Write(m)); Rebuild(); return true;
        }
        public static void CompileMine() { try { string t = Opts.Str("filters.mine"); Mine = t.Trim().Length == 0 ? null : Engine.Compile(new[] { new ListText { Id = "mine", Text = t, Trusted = true } }); } catch (Exception ex) { Kit.Log("내 필터 오류: " + ex.Message); Mine = null; } }

        static HttpClient _http; public static HttpClient Http { get { if (_http == null) { var h = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate, UseCookies = false }; _http = new HttpClient(h) { Timeout = TimeSpan.FromSeconds(60) }; _http.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Mozilla/5.0"); } return _http; } }
        /// <summary>오래된(또는 없는) 목록만 다시 받기. force 면 모두. 바뀐 것이 있으면 다시 엮음. 실패한 이름들을 돌려줌</summary>
        public static async Task<List<string>> Update(bool force)
        {
            var bad = new List<string>(); if (Interlocked.Exchange(ref _busy, 1) != 0) return bad;
            try
            {
                var meta = Paths.ReadJson(Meta); bool changed = false;
                foreach (var x in All().Where(IsOn))
                {
                    var m = meta.O(x.Id); double age = J.Now - m.N("t"); bool has = File.Exists(x.File); if (has && !force && age < m.N("days", 1) * 86400000) continue; if (!force && J.Now - m.N("try") < (has ? 21600000 : 600000)) continue;
                    State = x.Name; Ready0();
                    try
                    {
                        using (var rq = new HttpRequestMessage(HttpMethod.Get, x.Url))
                        {
                            if (has && m.S("etag").Length > 0) rq.Headers.TryAddWithoutValidation("If-None-Match", m.S("etag"));
                            using (var r = await Http.SendAsync(rq, HttpCompletionOption.ResponseHeadersRead).ConfigureAwait(false))
                            {
                                if (r.StatusCode == HttpStatusCode.NotModified) { m["t"] = J.Now; meta[x.Id] = m; continue; }
                                r.EnsureSuccessStatusCode(); if (r.RequestMessage.RequestUri.Scheme != "https") throw new IOException("http 로 넘어감"); if ((r.Content.Headers.ContentLength ?? 0) > 60000000) throw new IOException("too big");
                                var b = await r.Content.ReadAsByteArrayAsync().ConfigureAwait(false); string t = Encoding.UTF8.GetString(b);
                                string old = has ? Text(x.File) : null; if (!Whole(t)) throw new IOException(I18n.T("필터 목록이 아닌 것이 왔습니다.")); if (Whole(old) && Shrunk(old, t) && (m.N("odd") == 0 || J.Now - m.N("odd") < 3 * 86400000.0)) { if (m.N("odd") == 0) m["odd"] = J.Now; throw new IOException("갑자기 크게 줄어 앞의 것을 씀"); }
                                if (old != t) { if (!Whole(old)) try { File.Delete(x.File); } catch { } if (!Paths.Write(x.File, t)) throw new IOException("write"); changed = true; }
                                meta[x.Id] = MiniJson.O("t", J.Now, "etag", r.Headers.ETag?.ToString() ?? "", "days", Expires(t));
                            }
                        }
                    }
                    catch (Exception ex) { bad.Add(x.Name); m["try"] = J.Now; meta[x.Id] = m; Kit.Log("목록 받기 실패 " + x.Id + ": " + ex.GetBaseException().Message); }
                }
                { var m = meta.O("calm"); if ((force || J.Now - m.N("t") > 7 * 86400000.0) && J.Now - m.N("try") > 3600000) { m["try"] = J.Now; try { if (Calm.Take(await Http.GetStringAsync(Calm.Url).ConfigureAwait(false))) changed = true; m["t"] = J.Now; } catch (Exception ex) { Kit.Log("까다로운 사이트 목록: " + ex.GetBaseException().Message); } meta["calm"] = m; } }
                Paths.Write(Meta, MiniJson.Write(meta)); if (changed || Current == null || Current.Key != Key()) Rebuild();
            }
            finally { State = ""; _busy = 0; Ready0(); }
            return bad;
        }
        static void Ready0() { try { Ready?.Invoke(); } catch { } }
        public static double Updated(string id) => Paths.ReadJson(Meta).O(id).N("t");
        internal static bool LooksList(string t) { string h = t.Substring(0, Math.Min(t.Length, 2000)).TrimStart('\uFEFF', ' ', '\r', '\n'); if (h.Length < 10 || h.StartsWith("<")) return false; return h[0] == '!' || h[0] == '[' || h[0] == '#' || h.StartsWith("||") || h.StartsWith("0.0.0.0") || h.StartsWith("127.0.0.1"); }
        internal static double Expires(string t) { var m = System.Text.RegularExpressions.Regex.Match(t.Substring(0, Math.Min(t.Length, 3000)), @"Expires:\s*(\d+)\s*(hour|day)?", System.Text.RegularExpressions.RegexOptions.IgnoreCase); if (!m.Success) return 2; double n = double.Parse(m.Groups[1].Value); if (m.Groups[2].Value.ToLowerInvariant() == "hour") n /= 24; return Math.Max(0.5, Math.Min(7, n)); }
        /// <summary>규칙 번호 → 원래 줄 (기록 창에서 보여 줌)</summary>
        public static string RuleText(Engine e, int rule) { if (e == null || rule < 0) return ""; string id = e.RuleSource(rule, out int line); try { if (id == "mine") return Opts.Str("filters.mine").Split('\n').ElementAtOrDefault(line - 1)?.Trim() + "  · " + I18n.T("내 필터"); var x = All().FirstOrDefault(l => l.Id == id); return x == null ? "" : File.ReadLines(x.File).Skip(line - 1).FirstOrDefault()?.Trim() + "  · " + x.Name; } catch { return ""; } }
    }
}
