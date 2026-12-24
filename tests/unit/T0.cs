using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace ConNet.Unit
{
    /// <summary>아주 작은 시험 틀: public static void 이름() 을 모두 돌림</summary>
    static class T0
    {
        public static int Ok, Bad; public static string Lists;
        public static void Is(bool c, string what) { if (c) Ok++; else { Bad++; Console.WriteLine("  FAIL " + what); } }
        public static void Eq<T>(T a, T b, string what) => Is(EqualityComparer<T>.Default.Equals(a, b), what + "  (got " + a + ", want " + b + ")");
        [STAThread]
        static int Main(string[] a)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            NowKit.Kit.Meta = new NowKit.AppMeta { Name = "ConNet", Brand = System.Drawing.Color.Teal };
            string tmp = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "cn-unit-" + System.Diagnostics.Process.GetCurrentProcess().Id); Paths.Override(tmp); AppDomain.CurrentDomain.ProcessExit += (s, e) => { try { System.IO.Directory.Delete(tmp, true); } catch { } };   // 쓰는 사람의 설정은 읽지도 쓰지도 않음
            int i = Array.IndexOf(a, "--lists"); if (i >= 0) Lists = a[i + 1]; string only = a.Length > 0 && !a[0].StartsWith("--") ? a[0] : "";
            foreach (var t in typeof(T0).Assembly.GetTypes().Where(x => x.Namespace == "ConNet.Unit" && x != typeof(T0) && x.IsAbstract && x.IsSealed))
                foreach (var m in t.GetMethods(BindingFlags.Public | BindingFlags.Static).Where(m => m.GetParameters().Length == 0 && m.ReturnType == typeof(void)))
                {
                    string n = t.Name + "." + m.Name; if (!n.StartsWith(only, StringComparison.OrdinalIgnoreCase)) continue;
                    var w = System.Diagnostics.Stopwatch.StartNew(); int b = Bad;
                    try { m.Invoke(null, null); } catch (TargetInvocationException e) { Bad++; Console.WriteLine("  EXC " + n + ": " + e.InnerException); }
                    Console.WriteLine((Bad == b ? "ok   " : "FAIL ") + n + "  " + w.ElapsedMilliseconds + " ms");
                }
            Console.WriteLine(Ok + " passed, " + Bad + " failed"); return Bad == 0 ? 0 : 1;
        }
    }
}
