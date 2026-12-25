// 입력 칸은 반각으로 시작: 한글 입력기의 전자(전각) 상태는 이 앱의 모든 칸이 함께 쓰므로, 한 번 켜지면 어디서 쳐도 "ｅｓｐ" 가 됨
using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ConNet
{
    public static class Half
    {
        [DllImport("imm32.dll")] static extern IntPtr ImmGetContext(IntPtr h); [DllImport("imm32.dll")] static extern bool ImmReleaseContext(IntPtr h, IntPtr c); [DllImport("imm32.dll")] static extern bool ImmGetConversionStatus(IntPtr c, out int a, out int b); [DllImport("imm32.dll")] static extern bool ImmSetConversionStatus(IntPtr c, int a, int b); [DllImport("imm32.dll", CharSet = CharSet.Unicode)] static extern int ImmGetCompositionStringW(IntPtr c, int i, IntPtr b, int n);
        /// <summary>전각 하나만 끄면 될 값 (끌 것이 없으면 그대로). 한글 · 영어와 다른 상태는 건드리지 않음</summary>
        public static int Clear(int conv) => conv & ~8;
        /// <summary>이 칸에 들어올 때마다 반각으로. 들어온 뒤에 사용자가 전자로 바꾸면 나갈 때까지 그대로 둠</summary>
        public static T Start<T>(T b) where T : TextBox { b.GotFocus += (s, e) => Now(b.Handle); return b; }
        static void Now(IntPtr h)
        {
            var c = ImmGetContext(h); if (c == IntPtr.Zero) return; try { if (ImmGetCompositionStringW(c, 8, IntPtr.Zero, 0) > 0 || !ImmGetConversionStatus(c, out int a, out int b) || Clear(a) == a) return; ImmSetConversionStatus(c, Clear(a), b); } catch { } finally { ImmReleaseContext(h, c); }
        }
        /// <summary>시험: 지금 칸의 (켜짐, 변환 상태). set 이 있으면 먼저 그렇게 바꿈</summary>
        public static int Test(IntPtr h, int set) { var c = ImmGetContext(h); if (c == IntPtr.Zero) return -1; try { ImmGetConversionStatus(c, out int a, out int b); if (set >= 0) ImmSetConversionStatus(c, set, b); ImmGetConversionStatus(c, out a, out b); return a; } finally { ImmReleaseContext(h, c); } }
    }
}
