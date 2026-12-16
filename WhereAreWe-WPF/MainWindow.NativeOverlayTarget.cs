#nullable enable
using System.Runtime.InteropServices;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private IntPtr DetectedNativeOverlayWindow()
    {
        if (demo || IsSeparateLibraryPreview)
            return IntPtr.Zero;

        // Once the overlay owns foreground, the window behind it is still the target.
        var window = shownOverGame != IntPtr.Zero ? shownOverGame : GetForegroundWindow();
        if (window == IntPtr.Zero || !IsWindow(window) || GetNativeWindowOwner(window, 4) != IntPtr.Zero)
            return IntPtr.Zero;
        _ = GetWindowThreadProcessId(window, out uint pid);

        if (underkeepAutomatic && underkeepPosition != null && underkeepLiveLevel > 0 &&
            underkeepConnection?.OwnsProcess(pid) == true)
            return window;

        // Only a fresh game sample for the matching verified Grimrock instance can arm it.
        if (grimrockAutomatic && grimrockLive is { } sample && grimrockConnection is { } connection &&
            connection.SecondGame == sample.SecondGame &&
            DateTime.UtcNow - lastGrimrockSample < TimeSpan.FromSeconds(2) &&
            connection.OwnsProcess(pid))
            return window;

        return IntPtr.Zero;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindow")]
    private static extern IntPtr GetNativeWindowOwner(IntPtr window, uint command);
}
