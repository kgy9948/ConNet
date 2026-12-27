// 접속의 첫 조각에서 사이트 이름을 찾고, 이름만 보고 끊는 장비가 읽지 못하게 나누어 보내는 방법들.
// 내용은 건드리지 않음: 암호화는 브라우저와 사이트 사이에서 그대로. 보통 소켓만 쓰고 드라이버나 관리자 권한이 필요 없음
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace ConNet.Net
{
    public static class Hello
    {
        static int U16(byte[] b, int p) => b[p] << 8 | b[p + 1];
        /// <summary>TLS 첫 인사에서 이름. at/n 은 이름이 있는 자리 (n=0 없음), need 는 더 받아야 아는 바이트 수</summary>
        public static string Name(byte[] b, int len, out int at, out int n, out int need)
        {
            at = n = need = 0; if (len < 5) { need = 5 - len; return ""; } if (b[0] != 22 || b[1] != 3) return ""; int rl = U16(b, 3); if (len >= 9 && b[5] == 1 && (b[6] << 16 | b[7] << 8 | b[8]) > 65536) return ""; if (len < 5 + rl) { need = 5 + rl - len; return ""; }
            int p = 5 + 4 + 2 + 32, end = 5 + rl; if (rl < 1 || b[5] != 1 || p + 1 > end) return ""; p += 1 + b[p]; if (p + 2 > end) return ""; p += 2 + U16(b, p); if (p + 1 > end) return ""; p += 1 + b[p]; p += 2;
            while (p + 4 <= end) { int t = U16(b, p), l = U16(b, p + 2); p += 4; if (p + l > end) break; if (t == 0 && l > 5 && b[p + 2] == 0) { int k = U16(b, p + 3); if (k > 0 && 5 + k <= l) { at = p + 5; n = k; return Encoding.ASCII.GetString(b, at, n); } } p += l; } return "";
        }
        /// <summary>이름 안에서 끊을 자리: www 나 끝(.com, .co.kr)이 아니라 사이트를 가리키는 말의 가운데</summary>
        public static int Middle(string name)
        {
            int e = name.LastIndexOf('.'); if (e <= 0) return Math.Max(1, name.Length / 2); int s = name.LastIndexOf('.', e - 1) + 1; if (e - s < 4 && s > 1) { e = s - 1; s = e > 0 ? name.LastIndexOf('.', e - 1) + 1 : 0; } return Math.Max(1, s + (e - s + 1) / 2);
        }
        /// <summary>TLS 기록 하나를 at 에서 둘로</summary>
        public static byte[] Records(byte[] b, int at) { if (b.Length < 6 || b[0] != 22 || at <= 5) return b; int l = U16(b, 3); if (at >= 5 + l || 5 + l > b.Length) return b; var o = new byte[b.Length + 5]; int a = at - 5, z = 5 + l - at; o[0] = b[0]; o[1] = b[1]; o[2] = b[2]; o[3] = (byte)(a >> 8); o[4] = (byte)a; Buffer.BlockCopy(b, 5, o, 5, a); int q = 5 + a; o[q] = b[0]; o[q + 1] = b[1]; o[q + 2] = b[2]; o[q + 3] = (byte)(z >> 8); o[q + 4] = (byte)z; Buffer.BlockCopy(b, at, o, q + 5, b.Length - at); return o; }
    }

    public sealed class Way
    {
        public string Id, Name, NameEn; public bool Rec, Ttl, Oob, Many; public int Gap;
        /// <summary>순한 것부터 센 것 차례. 저절로 찾을 때 이 차례로</summary>
        public static readonly Way[] All = { new Way { Id = "split", Name = "이름 나누기", NameEn = "Split the name" }, new Way { Id = "record", Name = "기록 나누기", NameEn = "Split the record", Rec = true }, new Way { Id = "record-split", Name = "기록과 조각", NameEn = "Record and pieces", Rec = true, Many = false, Gap = 1 }, new Way { Id = "many", Name = "잘게 나누기", NameEn = "Many small pieces", Many = true, Gap = 2 }, new Way { Id = "disorder", Name = "순서 바꾸기", NameEn = "Wrong order", Ttl = true }, new Way { Id = "record-disorder", Name = "기록과 순서", NameEn = "Record and wrong order", Rec = true, Ttl = true }, new Way { Id = "oob", Name = "긴급 바이트", NameEn = "Urgent byte", Oob = true } };
        public static Way Of(string id) => All.FirstOrDefault(w => w.Id == id);
        /// <summary>조각들 (보낼 차례대로). 시험할 수 있게 소켓과 나눔</summary>
        public List<byte[]> Pieces(byte[] b)
        {
            string name = Hello.Name(b, b.Length, out int at, out int n, out _); if (n == 0) return new List<byte[]> { b }; int cut = at + Hello.Middle(name); var cuts = new List<int>();
            if (Rec) { b = Hello.Records(b, cut); if (Gap == 0 && !Ttl) return new List<byte[]> { b }; cuts.Add(cut + 2); } else if (Many) { cuts.Add(1); for (int i = at; i < at + n; i += 3) cuts.Add(i); cuts.Add(at + n); } else cuts.Add(cut);
            var l = new List<byte[]>(); int p = 0; foreach (int x in cuts.Concat(new[] { b.Length })) { if (x <= p || x > b.Length) continue; var q = new byte[x - p]; Buffer.BlockCopy(b, p, q, 0, q.Length); l.Add(q); p = x; } return l;
        }
        public async Task Send(Socket s, byte[] b)
        {
            s.NoDelay = true; var l = Pieces(b); for (int i = 0; i < l.Count; i++)
            {
                if (i == 0 && Ttl && l.Count > 1) { bool six = s.RemoteEndPoint is IPEndPoint ep && ep.Address.AddressFamily == AddressFamily.InterNetworkV6 && !ep.Address.IsIPv4MappedToIPv6; var lv = six ? SocketOptionLevel.IPv6 : SocketOptionLevel.IP; var op = six ? SocketOptionName.HopLimit : SocketOptionName.IpTimeToLive; int old = 64; try { old = (int)s.GetSocketOption(lv, op); } catch { } s.SetSocketOption(lv, op, 1); try { await Wire.Send(s, l[0], l[0].Length).ConfigureAwait(false); Thread.Sleep(1); } finally { s.SetSocketOption(lv, op, old <= 1 ? 64 : old); } }
                else if (i == 0 && Oob && l.Count > 1) { var x = new byte[l[0].Length + 1]; Buffer.BlockCopy(l[0], 0, x, 0, l[0].Length); x[x.Length - 1] = (byte)'a'; s.Send(x, SocketFlags.OutOfBand); }
                else await Wire.Send(s, l[i], l[i].Length).ConfigureAwait(false); if (Gap > 0 && i < l.Count - 1) await Task.Delay(Gap).ConfigureAwait(false);
            }
        }
    }
}
