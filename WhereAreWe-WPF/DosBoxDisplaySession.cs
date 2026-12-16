#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace WhereAreWe.Wpf;

internal enum DosBoxDisplayMode { Unavailable, Ambiguous, Minimized, Windowed, Fullscreen, Unknown }

// Observation only. A window that covers a monitor can be exclusive or borderless;
// Win32 geometry alone does not establish that WPF can appear over it.
internal readonly record struct DosBoxDisplaySession(DosBoxDisplayMode Mode, int ProcessId = 0, IntPtr Window = default)
{
    internal static DosBoxDisplaySession FindLandsOfLore()
    {
        DosBoxDisplaySession match = default;
        var processes = Process.GetProcessesByName("dosbox");
        using var self = Process.GetCurrentProcess();
        int session = self.SessionId;
        try
        {
            foreach (var process in processes)
            {
                try
                {
                    if (process.SessionId != session) continue;
                    IntPtr window = process.MainWindowHandle;
                    if (window == IntPtr.Zero || !LandsOfLoreDosBoxLive.HasCaption(window) ||
                        GetWindowThreadProcessId(window, out uint pid) == 0 || pid != (uint)process.Id)
                        continue;

                    if (match.Window != IntPtr.Zero) return new(DosBoxDisplayMode.Ambiguous);
                    match = new(ObserveMode(window), process.Id, window);
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException) { }
            }
        }
        finally { foreach (var process in processes) process.Dispose(); }
        return match;
    }

    internal static DosBoxDisplayMode ObserveMode(IntPtr window)
    {
        if (IsIconic(window)) return DosBoxDisplayMode.Minimized;
        var info = new WindowInfo { Size = (uint)Marshal.SizeOf<WindowInfo>() };
        if (!GetWindowInfo(window, ref info)) return DosBoxDisplayMode.Unknown;
        var monitor = new MonitorInfo { Size = (uint)Marshal.SizeOf<MonitorInfo>() };
        IntPtr display = MonitorFromWindow(window, 0);
        return display != IntPtr.Zero && GetMonitorInfo(display, ref monitor)
            ? Classify(info.Style, info.Client, monitor.Bounds) : DosBoxDisplayMode.Unknown;
    }

    internal static DosBoxDisplayMode Classify(uint style, NativeRect client, NativeRect monitor)
    {
        const uint caption = 0x00C00000;
        const int rounding = 2;
        if (client.Right <= client.Left || client.Bottom <= client.Top ||
            monitor.Right <= monitor.Left || monitor.Bottom <= monitor.Top ||
            client.Right <= monitor.Left || client.Left >= monitor.Right ||
            client.Bottom <= monitor.Top || client.Top >= monitor.Bottom)
            return DosBoxDisplayMode.Unknown;
        if ((style & caption) == caption) return DosBoxDisplayMode.Windowed;

        bool fillsMonitor = client.Left <= monitor.Left + rounding && client.Top <= monitor.Top + rounding &&
            client.Right >= monitor.Right - rounding && client.Bottom >= monitor.Bottom - rounding;
        return fillsMonitor ? DosBoxDisplayMode.Fullscreen : DosBoxDisplayMode.Windowed;
    }

    [StructLayout(LayoutKind.Sequential)] internal readonly record struct NativeRect(int Left, int Top, int Right, int Bottom);
    [StructLayout(LayoutKind.Sequential)] private struct WindowInfo
    {
        public uint Size;
        public NativeRect Window, Client;
        public uint Style, ExtendedStyle, Status, XBorder, YBorder;
        public ushort WindowType, CreatorVersion;
    }
    [StructLayout(LayoutKind.Sequential)] private struct MonitorInfo
    {
        public uint Size;
        public NativeRect Bounds, Work;
        public uint Flags;
    }
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr window);
    [DllImport("user32.dll")] private static extern bool GetWindowInfo(IntPtr window, ref WindowInfo info);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr window, uint flags);
    [DllImport("user32.dll", EntryPoint = "GetMonitorInfoW")] private static extern bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);
}
