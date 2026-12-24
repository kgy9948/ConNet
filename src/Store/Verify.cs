// 저장한 비밀번호를 보거나 복사하거나 내보내기 전에 Windows 로 본인 확인. PIN · 지문 · 얼굴(Windows Hello)이 있으면 그것으로, 없으면 Windows 비밀번호로.
// 로그인 칸에 채울 때는 묻지 않음. 확인한 비밀번호는 저장하지도 기록하지도 않고 바로 지움
using System;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Threading.Tasks;
using NowKit;

namespace ConNet
{
    public static class Verify
    {
        public enum R { Yes, No, Nothing }   // Nothing: PIN 도 비밀번호도 없는 PC
        /// <summary>시험: 진짜 창 대신 답하는 것. 조용히 켠 때(시험)에는 진짜 창을 절대 띄우지 않음</summary>
        public static Func<R> Fake; public static int Asked; static DateTime _until;
        public static int Rank(string v) => v == "always" ? 2 : v == "off" ? 0 : 1;
        public static void Forget() => _until = DateTime.MinValue;

        /// <summary>지나가도 되는지. 막히면 까닭을 담은 예외</summary>
        public static async Task Need(BrowserForm w, bool changing = false)
        {
            string how = Opts.Str("pw.check"); if (!changing && (how == "off" || how == "5min" && DateTime.UtcNow < _until)) return; Asked++; R r;
            if (App.Quiet) r = Fake == null ? R.No : Fake(); else { if (_busy) throw new Exception(I18n.T("확인 창이 이미 열려 있습니다")); _busy = true; try { r = await Ask(w); } finally { _busy = false; } }
            if (r == R.No) { Forget(); throw new Exception(I18n.T("확인되지 않아 멈췄습니다")); } _until = DateTime.UtcNow.AddMinutes(5); if (r == R.Nothing) w?.Toast(I18n.T("이 PC 에는 PIN 도 비밀번호도 없어 확인하지 못하고 그대로 진행합니다"));
        }
        static bool _busy;
        /// <summary>이 PC 에서 무엇으로 확인하는지 (창을 띄우지 않음)</summary>
        public static async Task<string> How() { if (App.Quiet) return Fake == null ? "hello" : Fake() == R.Nothing ? "password" : "hello"; return await Hello.Ready() ? "hello" : "password"; }

        static async Task<R> Ask(BrowserForm w)
        {
            string s = I18n.T("저장한 비밀번호를 보려면 본인인지 확인해야 합니다"); IntPtr h = w?.Handle ?? IntPtr.Zero;
            if (h != IntPtr.Zero && await Hello.Ready()) { int r = await Hello.Ask(h, s); if (r == 0) return R.Yes; if (r == 5 || r == 6) return R.No; }   // 5 여러 번 틀림 · 6 취소. 나머지는 쓸 수 없는 것이므로 비밀번호로
            return Password.Ask(h, s);
        }

        // ═══ Windows Hello (WinRT 를 직접 부름) ═══
        public static class Hello
        {
            [DllImport("combase.dll")] static extern int RoGetActivationFactory(IntPtr cls, ref Guid iid, out IntPtr f);
            [DllImport("combase.dll", CharSet = CharSet.Unicode)] static extern int WindowsCreateString(string s, int n, out IntPtr h); [DllImport("combase.dll")] static extern int WindowsDeleteString(IntPtr h);
            [ComImport, Guid("AF4F3F91-564C-4DDC-B8B5-973447627C65"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)] interface IStatics { IntPtr CheckAvailabilityAsync(); IntPtr RequestVerificationAsync(IntPtr msg); }
            // IUserConsentVerifierInterop: 다른 스레드에서 얻은 것과 섞이면 .NET 이 바꿔 주지 못하므로 표의 7번째 칸을 바로 부름
            [UnmanagedFunctionPointer(CallingConvention.StdCall)] delegate int ForWindow(IntPtr self, IntPtr hwnd, IntPtr msg, ref Guid iid, out IntPtr op); static readonly Guid InteropId = new Guid("39E050C3-4E74-441A-8DC0-B81104DF949C");
            [ComImport, Guid("00000036-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)] interface IInfo { uint Id(); int Status(); int Error(); void Cancel(); void Close(); }
            [ComImport, Guid("DDD384F3-D818-5D83-AB4B-32119C28587C"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)] interface IOpA { void PutDone(IntPtr h); IntPtr GetDone(); int Results(); }
            [ComImport, Guid("FD596FFD-2318-558F-9DBE-D21DF43764A5"), InterfaceType(ComInterfaceType.InterfaceIsIInspectable)] interface IOpR { void PutDone(IntPtr h); IntPtr GetDone(); int Results(); }
            static T Factory<T>() where T : class { var p = Raw(typeof(T).GUID); try { return (T)Marshal.GetObjectForIUnknown(p); } finally { Marshal.Release(p); } }
            static IntPtr Raw(Guid g) { const string c = "Windows.Security.Credentials.UI.UserConsentVerifier"; WindowsCreateString(c, c.Length, out var n); try { Marshal.ThrowExceptionForHR(RoGetActivationFactory(n, ref g, out var p)); return p; } finally { WindowsDeleteString(n); } }
            static ForWindow Slot(IntPtr p) => (ForWindow)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(p), 6 * IntPtr.Size), typeof(ForWindow));
            static async Task<object> Wait(IntPtr p, int ms) { object o; try { o = Marshal.GetObjectForIUnknown(p); } finally { Marshal.Release(p); } var i = (IInfo)o; for (int t = 0; i.Status() == 0; t += 50) { if (t > ms) { i.Cancel(); return null; } await Task.Delay(50); } return i.Status() == 1 ? o : null; }
            public static bool Broken, CanAsk; public static void Probe() => CanAsk = Slot(Raw(InteropId)) != null; public static async Task<bool> Ready() { try { var o = await Wait(Factory<IStatics>().CheckAvailabilityAsync(), 4000); return o != null && ((IOpA)o).Results() == 0; } catch (Exception ex) { Kit.Log("Windows Hello 확인: " + ex.GetType().Name); Broken = true; return false; } }
            /// <summary>0 맞음 · 1~4 쓸 수 없음 · 5 여러 번 틀림 · 6 취소</summary>
            public static async Task<int> Ask(IntPtr hwnd, string msg)
            {
                WindowsCreateString(msg, msg.Length, out var m); var f = IntPtr.Zero; try { var g = typeof(IOpR).GUID; f = Raw(InteropId); Marshal.ThrowExceptionForHR(Slot(f)(f, hwnd, m, ref g, out var op)); var o = await Wait(op, 180000); return o == null ? 6 : ((IOpR)o).Results(); }
                catch (Exception ex) { Kit.Log("Windows Hello: " + ex.GetType().Name); return 1; } finally { if (f != IntPtr.Zero) Marshal.Release(f); WindowsDeleteString(m); }
            }
        }

        // ═══ Windows 비밀번호: Windows 의 창으로 받아 이 PC 안에서 맞는지만 봄 (SSPI 로 스스로에게 로그인해 보고 같은 사람인지 견줌) ═══
        public static class Password
        {
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct UI { public int size; public IntPtr hwnd; public string msg, cap; public IntPtr bmp; }
            [DllImport("credui.dll", CharSet = CharSet.Unicode)] static extern int CredUIPromptForWindowsCredentialsW(ref UI ui, int err, ref uint pkg, IntPtr inb, uint inn, out IntPtr outb, out uint outn, ref bool save, uint flags);
            [DllImport("credui.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool CredUnPackAuthenticationBufferW(uint fl, IntPtr b, uint n, char[] user, ref int un, char[] dom, ref int dn, char[] pw, ref int pn);
            [DllImport("ole32.dll")] static extern void CoTaskMemFree(IntPtr p);
            public static R Ask(IntPtr hwnd, string msg)
            {
                int err = 0; for (int i = 0; i < 3; i++)
                {
                    var ui = new UI { size = Marshal.SizeOf(typeof(UI)), hwnd = hwnd, cap = "ConNet", msg = msg + "\n" + I18n.T("Windows 비밀번호를 적으세요. 비밀번호 없이 쓰는 PC 라면 빈칸으로 두세요.") }; uint pkg = 0; bool sv = false;
                    if (CredUIPromptForWindowsCredentialsW(ref ui, err, ref pkg, IntPtr.Zero, 0, out var b, out uint n, ref sv, 0x200) != 0) return R.No;   // 0x200 지금 사용자만
                    char[] u = new char[514], d = new char[514], p = new char[514]; int un = 514, dn = 514, pn = 514;
                    try { if (!CredUnPackAuthenticationBufferW(1, b, n, u, ref un, d, ref dn, p, ref pn)) return R.No; string user = Str(u), dom = Str(d); int k = user.IndexOf('\\'); if (dom.Length == 0 && k > 0) { dom = user.Substring(0, k); user = user.Substring(k + 1); } int len = Array.IndexOf(p, '\0'); if (len == 0) { if (Blank(user, dom)) return R.Nothing; } else if (Good(user, dom, p, len)) return R.Yes; err = 1326; }
                    finally { Array.Clear(p, 0, p.Length); for (int j = 0; j < n; j++) Marshal.WriteByte(b, j, 0); CoTaskMemFree(b); }
                }
                return R.No;
            }
            static string Str(char[] c) { int n = Array.IndexOf(c, '\0'); return new string(c, 0, n < 0 ? c.Length : n); }

            [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool LogonUserW(string u, string d, string p, int type, int prov, out IntPtr tok); [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
            /// <summary>빈칸을 낸 사람만: 이 계정에 정말 비밀번호가 없는지 (없으면 Windows 는 '빈 비밀번호라 안 됨' 이라고 답함)</summary>
            static bool Blank(string u, string d) { if (LogonUserW(u, d.Length > 0 ? d : ".", "", 2, 0, out var t)) { try { return Me(t); } finally { CloseHandle(t); } } return Marshal.GetLastWin32Error() == 1327; }
            static bool Me(IntPtr tok) { using (var a = new WindowsIdentity(tok)) using (var b = WindowsIdentity.GetCurrent()) return !a.IsGuest && !a.IsAnonymous && a.User != null && a.User == b.User; }

            [StructLayout(LayoutKind.Sequential)] struct H { public IntPtr a, b; } [StructLayout(LayoutKind.Sequential)] struct Buf { public int n, type; public IntPtr p; } [StructLayout(LayoutKind.Sequential)] struct Desc { public int ver, n; public IntPtr p; }
            [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Id { public string u; public int un; public string d; public int dn; public IntPtr p; public int pn, flags; }
            [DllImport("secur32.dll", CharSet = CharSet.Unicode)] static extern int AcquireCredentialsHandleW(string who, string pkg, int use, IntPtr luid, IntPtr auth, IntPtr fn, IntPtr arg, out H cred, out long exp);
            [DllImport("secur32.dll", CharSet = CharSet.Unicode)] static extern int InitializeSecurityContextW(ref H cred, IntPtr ctx, string target, int req, int r1, int rep, IntPtr inp, int r2, ref H nctx, ref Desc outp, out int attr, out long exp);
            [DllImport("secur32.dll")] static extern int AcceptSecurityContext(ref H cred, IntPtr ctx, ref Desc inp, int req, int rep, ref H nctx, ref Desc outp, out int attr, out long exp);
            [DllImport("secur32.dll")] static extern int CompleteAuthToken(ref H ctx, ref Desc d); [DllImport("secur32.dll")] static extern int QuerySecurityContextToken(ref H ctx, out IntPtr tok); [DllImport("secur32.dll")] static extern int FreeCredentialsHandle(ref H h); [DllImport("secur32.dll")] static extern int DeleteSecurityContext(ref H h);
            const int Max = 48000;
            /// <summary>user 가 null 이면 지금 로그인한 채로 (비밀번호 없이 과정만 확인하는 시험용)</summary>
            public static unsafe bool Good(string user, string dom, char[] pw, int len)
            {
                H cc = default, sc = default, ci = default, si = default; bool a = false, b = false, c = false, s = false; IntPtr auth = IntPtr.Zero, p = IntPtr.Zero, o1 = Marshal.AllocHGlobal(Max), o2 = Marshal.AllocHGlobal(Max); var id = new Id();
                try
                {
                    if (user != null) { p = Marshal.AllocHGlobal(len * 2 + 2); Marshal.Copy(pw, 0, p, len); id = new Id { u = user, un = user.Length, d = dom, dn = dom?.Length ?? 0, p = p, pn = len, flags = 2 }; auth = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(Id))); Marshal.StructureToPtr(id, auth, false); }
                    a = AcquireCredentialsHandleW(null, "Negotiate", 2, IntPtr.Zero, auth, IntPtr.Zero, IntPtr.Zero, out cc, out _) == 0; b = AcquireCredentialsHandleW(null, "Negotiate", 1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, out sc, out _) == 0; if (!a || !b) return false; int nIn = 0; bool cDone = false; string me = "host/" + Environment.MachineName;
                    for (int i = 0; i < 12; i++)
                    {
                        var ob = new Buf { n = Max, type = 2, p = o1 }; var ib = new Buf { n = nIn, type = 2, p = o2 }; int at, r;
                        if (!cDone)
                        {
                            var od = new Desc { n = 1, p = (IntPtr)(&ob) }; var id2 = new Desc { n = 1, p = (IntPtr)(&ib) }; H old = ci; r = InitializeSecurityContextW(ref cc, c ? (IntPtr)(&old) : IntPtr.Zero, me, 0, 0, 0x10, nIn > 0 ? (IntPtr)(&id2) : IntPtr.Zero, 0, ref ci, ref od, out at, out _); if (r < 0) return false; c = true; if (r == 0x90313 || r == 0x90314) CompleteAuthToken(ref ci, ref od); cDone = r == 0 || r == 0x90313;
                        }
                        else ob.n = 0;
                        var sb = new Buf { n = ob.n, type = 2, p = o1 }; var so = new Buf { n = Max, type = 2, p = o2 }; var sd = new Desc { n = 1, p = (IntPtr)(&sb) }; var sq = new Desc { n = 1, p = (IntPtr)(&so) }; H olds = si;
                        r = AcceptSecurityContext(ref sc, s ? (IntPtr)(&olds) : IntPtr.Zero, ref sd, 0, 0x10, ref si, ref sq, out at, out _); if (r < 0) return false; s = true; if (r == 0x90313 || r == 0x90314) CompleteAuthToken(ref si, ref sq); nIn = so.n;
                        if (r == 0 || r == 0x90313) { if (QuerySecurityContextToken(ref si, out var tok) != 0) return false; try { return Me(tok); } finally { CloseHandle(tok); } } if (cDone && nIn == 0) return false; if (cDone) cDone = false;
                    }
                    return false;
                }
                finally { if (c) DeleteSecurityContext(ref ci); if (s) DeleteSecurityContext(ref si); if (a) FreeCredentialsHandle(ref cc); if (b) FreeCredentialsHandle(ref sc); if (p != IntPtr.Zero) { for (int j = 0; j < len * 2; j++) Marshal.WriteByte(p, j, 0); Marshal.FreeHGlobal(p); } if (auth != IntPtr.Zero) { Marshal.DestroyStructure(auth, typeof(Id)); Marshal.FreeHGlobal(auth); } Marshal.FreeHGlobal(o1); Marshal.FreeHGlobal(o2); }
            }
        }
    }
}
