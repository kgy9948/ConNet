// 맞추기(동기화)에 쓰는 암호: AES-256-GCM (Windows CNG) · HKDF · PBKDF2 · ECDH P-256. Android 판과 같은 바이트 형식
using System;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace ConNet
{
    public static class Gcm
    {
        [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)] static extern int BCryptOpenAlgorithmProvider(out IntPtr h, string id, string impl, uint f);
        [DllImport("bcrypt.dll", CharSet = CharSet.Unicode)] static extern int BCryptSetProperty(IntPtr h, string p, byte[] v, int n, uint f);
        [DllImport("bcrypt.dll")] static extern int BCryptGenerateSymmetricKey(IntPtr a, out IntPtr k, IntPtr o, int on, byte[] s, int n, uint f);
        [DllImport("bcrypt.dll")] static extern int BCryptDestroyKey(IntPtr k);
        [DllImport("bcrypt.dll")] static extern int BCryptEncrypt(IntPtr k, byte[] i, int n, ref Info a, byte[] iv, int ivn, byte[] o, int on, out int r, uint f);
        [DllImport("bcrypt.dll")] static extern int BCryptDecrypt(IntPtr k, byte[] i, int n, ref Info a, byte[] iv, int ivn, byte[] o, int on, out int r, uint f);
        [StructLayout(LayoutKind.Sequential)] struct Info { public int cb, ver; public IntPtr nonce; public int nonceN; public IntPtr aad; public int aadN; public IntPtr tag; public int tagN; public IntPtr mac; public int macN; public int aadT; public long dataT; public int flags; }
        static readonly IntPtr Alg = Open0(); static IntPtr Open0() { BCryptOpenAlgorithmProvider(out var h, "AES", null, 0); var m = Encoding.Unicode.GetBytes("ChainingModeGCM\0"); BCryptSetProperty(h, "ChainingMode", m, m.Length, 0); return h; }
        static bool Do(bool enc, byte[] key, byte[] nonce, byte[] aad, byte[] input, int n, byte[] output, byte[] tag)
        {
            if (key.Length != 32 || nonce.Length != 12 || BCryptGenerateSymmetricKey(Alg, out var k, IntPtr.Zero, 0, key, 32, 0) != 0) throw new CryptographicException("aes"); var hn = GCHandle.Alloc(nonce, GCHandleType.Pinned); var ha = GCHandle.Alloc(aad, GCHandleType.Pinned); var ht = GCHandle.Alloc(tag, GCHandleType.Pinned);
            try { var i = new Info { ver = 1, nonce = hn.AddrOfPinnedObject(), nonceN = 12, aad = aad.Length == 0 ? IntPtr.Zero : ha.AddrOfPinnedObject(), aadN = aad.Length, tag = ht.AddrOfPinnedObject(), tagN = 16 }; i.cb = Marshal.SizeOf(typeof(Info)); int st = enc ? BCryptEncrypt(k, input, n, ref i, null, 0, output, n, out _, 0) : BCryptDecrypt(k, input, n, ref i, null, 0, output, n, out _, 0); return st == 0; }
            finally { hn.Free(); ha.Free(); ht.Free(); BCryptDestroyKey(k); }
        }
        /// <summary>암호문 + 16바이트 확인표</summary>
        public static byte[] Seal(byte[] key, byte[] nonce, byte[] plain, byte[] aad = null) { var c = new byte[plain.Length + 16]; var o = new byte[plain.Length]; var t = new byte[16]; if (!Do(true, key, nonce, aad ?? new byte[0], plain, plain.Length, o, t)) throw new CryptographicException("seal"); Buffer.BlockCopy(o, 0, c, 0, o.Length); Buffer.BlockCopy(t, 0, c, o.Length, 16); return c; }
        /// <summary>풀기. 한 비트라도 바뀌었으면 null</summary>
        public static byte[] Open(byte[] key, byte[] nonce, byte[] c, byte[] aad = null) { if (c.Length < 16) return null; var o = new byte[c.Length - 16]; var t = new byte[16]; Buffer.BlockCopy(c, o.Length, t, 0, 16); return Do(false, key, nonce, aad ?? new byte[0], c, o.Length, o, t) ? o : null; }
    }

    public static class Kdf
    {
        public static byte[] Hmac(byte[] k, params byte[][] d) { using (var h = new HMACSHA256(k)) return h.ComputeHash(Cat(d)); }
        public static byte[] Sha(params byte[][] d) { using (var h = SHA256.Create()) return h.ComputeHash(Cat(d)); }
        public static byte[] Cat(params byte[][] d) { var r = new byte[d.Sum(x => x.Length)]; int o = 0; foreach (var x in d) { Buffer.BlockCopy(x, 0, r, o, x.Length); o += x.Length; } return r; }
        public static byte[] Hkdf(byte[] salt, byte[] ikm, byte[] info, int n) { var prk = Hmac(salt, ikm); var o = new MemoryStream(); var t = new byte[0]; for (byte i = 1; o.Length < n; i++) { t = Hmac(prk, t, info, new[] { i }); o.Write(t, 0, t.Length); } return o.ToArray().Take(n).ToArray(); }
        public static byte[] Pbkdf2(byte[] pw, byte[] salt, int iter, int n) { using (var k = new Rfc2898DeriveBytes(pw, salt, iter, HashAlgorithmName.SHA256)) return k.GetBytes(n); }
        public static byte[] Rand(int n) { var b = new byte[n]; using (var r = RandomNumberGenerator.Create()) r.GetBytes(b); return b; }
        /// <summary>길이 · 내용 비교 시간이 같게</summary>
        public static bool Same(byte[] a, byte[] b) { if (a == null || b == null || a.Length != b.Length) return false; int d = 0; for (int i = 0; i < a.Length; i++) d |= a[i] ^ b[i]; return d == 0; }
        public static byte[] U(string s) => Encoding.UTF8.GetBytes(s);
        public static byte[] B(int v) => new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v };
    }

    /// <summary>한 번 쓰는 ECDH P-256 열쇠. 공개 값은 X‖Y 64바이트, 나눈 비밀은 SHA-256(X)</summary>
    public sealed class Ecdh : IDisposable
    {
        readonly ECDiffieHellmanCng _k = new ECDiffieHellmanCng(256) { KeyDerivationFunction = ECDiffieHellmanKeyDerivationFunction.Hash, HashAlgorithm = CngAlgorithm.Sha256 };
        public byte[] Public => _k.PublicKey.ToByteArray().Skip(8).ToArray();
        public byte[] Shared(byte[] pub) { if (pub.Length != 64) throw new CryptographicException("pub"); var blob = Kdf.Cat(new byte[] { 0x45, 0x43, 0x4B, 0x31, 32, 0, 0, 0 }, pub); using (var p = CngKey.Import(blob, CngKeyBlobFormat.EccPublicBlob)) return _k.DeriveKeyMaterial(p); }   // Import 가 곡선 위의 점인지 확인
        public void Dispose() => _k.Dispose();
    }

    /// <summary>짝짓기 코드: 헷갈리는 글자(I L O U)가 없는 32진수 20자 = 100비트</summary>
    public static class PairCode
    {
        const string A = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        public static string New() { var b = Kdf.Rand(20); return new string(b.Select(x => A[x & 31]).ToArray()); }
        public static string Show(string c) => string.Join("-", Enumerable.Range(0, c.Length / 5).Select(i => c.Substring(i * 5, 5)));
        /// <summary>띄어쓰기 · 줄표 · 소문자 · O/I/L 을 고쳐 읽음. 잘못된 글자면 null</summary>
        public static string Read(string s) { var r = new string((s ?? "").ToUpperInvariant().Where(c => c != '-' && c != ' ').Select(c => c == 'O' ? '0' : c == 'I' || c == 'L' ? '1' : c).ToArray()); return r.Length == 20 && r.All(c => A.IndexOf(c) >= 0) ? r : null; }
        public static byte[] Key(string code) => Kdf.Pbkdf2(Kdf.U(code), Kdf.U("hn-sync pair v1"), 60000, 32);
        public static byte[] Id(byte[] key) => Kdf.Sha(Kdf.U("hn-sync id"), key).Take(8).ToArray();
    }

    /// <summary>암호로 잠근 내보내기 파일 (.cnsync)</summary>
    public static class SealedFile
    {
        static readonly byte[] Magic = Kdf.U("HNF1"); const int Iter = 310000;
        public static byte[] Make(string json, string password) { var salt = Kdf.Rand(16); var nonce = Kdf.Rand(12); var head = Kdf.Cat(Magic, salt, Kdf.B(Iter), nonce); return Kdf.Cat(head, Gcm.Seal(Kdf.Pbkdf2(Kdf.U(password), salt, Iter, 32), nonce, Kdf.U(json), head)); }
        /// <summary>비밀번호가 틀리거나 파일이 바뀌었으면 null</summary>
        public static string Read(byte[] b, string password) { if (b.Length < 52 || !b.Take(4).SequenceEqual(Magic)) return null; int it = (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23]; if (it < 10000 || it > 5000000) return null; var head = b.Take(36).ToArray(); var p = Gcm.Open(Kdf.Pbkdf2(Kdf.U(password), b.Skip(4).Take(16).ToArray(), it, 32), b.Skip(24).Take(12).ToArray(), b.Skip(36).ToArray(), head); return p == null ? null : Encoding.UTF8.GetString(p); }
    }
}
