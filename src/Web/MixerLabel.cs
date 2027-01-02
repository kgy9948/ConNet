using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace ConNet
{
    internal static class MixerLabel
    {
        static bool pending;
        public static async void Refresh()
        {
            if (pending) return;
            pending = true;
            try
            {
                // Keep WebView2 access on its UI thread. Audio endpoints can appear late.
                foreach (int delay in new[] { 150, 900 })
                {
                    await Task.Delay(delay);
                    if (Web.Env == null) return;
                    var stamp = DateTime.UtcNow;
                    var ids = new HashSet<int>(Web.Env.GetProcessInfos().Select(p => p.ProcessId));
                    await Task.Run(() => Apply(ids, stamp));
                }
            }
            catch (Exception) { /* Audio services or the browser may have stopped. */ }
            finally { pending = false; }
        }

        // S_FALSE means a shared session. Never rename one on behalf of a single app.
        internal static bool Owned(int hr, uint pid, HashSet<int> ids) =>
            hr == 0 && pid > 0 && pid <= int.MaxValue && ids.Contains((int)pid);

        static void Release(object o) { if (o != null) Marshal.ReleaseComObject(o); }
        static void Apply(HashSet<int> ids, DateTime stamp)
        {
            var devices = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
            IMMDeviceCollection outputs = null;
            try
            {
                if (devices.EnumAudioEndpoints(0, 1, out outputs) < 0 || outputs.GetCount(out int n) < 0) return;
                for (int i = 0; i < n; i++)
                {
                    IMMDevice device = null;
                    object manager = null;
                    IAudioSessionEnumerator sessions = null;
                    try
                    {
                        var iid = typeof(IAudioSessionManager2).GUID;
                        if (outputs.Item(i, out device) < 0 || device.Activate(ref iid, 23, IntPtr.Zero, out manager) < 0) continue;
                        if (((IAudioSessionManager2)manager).GetSessionEnumerator(out sessions) < 0 || sessions.GetCount(out int count) < 0) continue;
                        for (int j = 0; j < count; j++)
                        {
                            if (sessions.GetSession(j, out var s) < 0) continue;
                            try
                            {
                                int hr = s.GetProcessId(out uint pid);
                                if (!Owned(hr, pid, ids) || s.GetState(out int state) != 0 || state != 1) continue;
                                using (var process = Process.GetProcessById((int)pid))
                                {
                                    if (process.StartTime.ToUniversalTime() > stamp || process.HasExited) continue;
                                    s.SetDisplayName("ConNet", IntPtr.Zero);
                                    s.SetIconPath(typeof(MixerLabel).Assembly.Location, IntPtr.Zero);
                                }
                            }
                            catch (Exception) { /* Session ended during enumeration. */ }
                            finally { Release(s); }
                        }
                    }
                    finally { Release(sessions); Release(manager); Release(device); }
                }
            }
            finally { Release(outputs); Release(devices); }
        }
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCom { }
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IMMDeviceCollection devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
        }
        [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceCollection { [PreserveSig] int GetCount(out int count); [PreserveSig] int Item(int index, out IMMDevice device); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }
        [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionManager2
        {
            [PreserveSig] int GetAudioSessionControl(IntPtr guid, int flags, out IntPtr ctl);
            [PreserveSig] int GetSimpleAudioVolume(IntPtr guid, int flags, out IntPtr vol);
            [PreserveSig] int GetSessionEnumerator(out IAudioSessionEnumerator e);
        }
        [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionEnumerator { [PreserveSig] int GetCount(out int count); [PreserveSig] int GetSession(int index, out IAudioSessionControl2 session); }
        [ComImport, Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioSessionControl2
        {
            [PreserveSig] int GetState(out int state);
            [PreserveSig] int GetDisplayName(out IntPtr name);
            [PreserveSig] int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string name, IntPtr ctx);
            [PreserveSig] int GetIconPath(out IntPtr path);
            [PreserveSig] int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string path, IntPtr ctx);
            [PreserveSig] int GetGroupingParam(out Guid g);
            [PreserveSig] int SetGroupingParam(IntPtr g, IntPtr ctx);
            [PreserveSig] int RegisterAudioSessionNotification(IntPtr n);
            [PreserveSig] int UnregisterAudioSessionNotification(IntPtr n);
            [PreserveSig] int GetSessionIdentifier(out IntPtr id);
            [PreserveSig] int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int GetProcessId(out uint pid);
            [PreserveSig] int IsSystemSoundsSession();
            [PreserveSig] int SetDuckingPreference(bool optOut);
        }
    }
}
