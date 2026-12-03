#nullable enable
using System.Runtime.InteropServices;

namespace WhereAreWe.Wpf;

internal readonly record struct MonitorWorkArea(int Left, int Top, int Right, int Bottom, uint Dpi)
{
    internal double WidthDip => ((double)Right - Left) * 96 / Dpi;
    internal double HeightDip => ((double)Bottom - Top) * 96 / Dpi;

    internal static MonitorWorkArea? ForWindow(nint hwnd)
    {
        if (hwnd == 0) return null;
        uint dpi = GetDpiForWindow(hwnd);
        if (dpi == 0) return null;
        const uint defaultToNearest = 2;
        nint monitor = MonitorFromWindow(hwnd, defaultToNearest);
        var info = new MonitorInfo { Size = Marshal.SizeOf<MonitorInfo>() };
        if (monitor == 0 || !GetMonitorInfoW(monitor, ref info)) return null;
        var work = info.Work;
        return work.Right > work.Left && work.Bottom > work.Top
            ? new MonitorWorkArea(work.Left, work.Top, work.Right, work.Bottom, dpi)
            : null;
    }

    internal void KeepVisible(nint hwnd)
    {
        if (!GetWindowRect(hwnd, out var window)) return;
        int left = FitStart(window.Left, window.Right, Left, Right);
        int top = FitStart(window.Top, window.Bottom, Top, Bottom);
        if (left != window.Left || top != window.Top)
        {
            const uint noSize = 0x0001, noZOrder = 0x0004, noActivate = 0x0010;
            SetWindowPos(hwnd, 0, left, top, 0, 0, noSize | noZOrder | noActivate);
        }
    }

    private static int FitStart(int start, int end, int min, int max)
    {
        long extent = (long)end - start;
        return extent >= (long)max - min ? min : (int)Math.Clamp(start, min, max - extent);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RectI { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)]
    private struct MonitorInfo { public int Size; public RectI Monitor, Work; public uint Flags; }

    [DllImport("user32.dll")] private static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32.dll", ExactSpelling = true)] private static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out RectI rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);
}
