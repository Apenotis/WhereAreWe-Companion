#nullable enable
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class MonitorPaletteChecks
{
    internal static void Run(MainWindow mapper)
    {
        var areas = new List<RectI>();
        EnumDisplayMonitors(0, 0, (nint hMonitor, nint _, ref RectI __, nint ___) =>
        {
            var info = new Info { Size = Marshal.SizeOf<Info>() };
            if (GetMonitorInfoW(hMonitor, ref info)) areas.Add(info.Work);
            return true;
        }, 0);
        Require(areas.Count > 0, "Monitor test needs a Windows desktop.");
        var owner = new Window
        {
            Width = 290, Height = 200, ShowInTaskbar = false, ShowActivated = false,
            WindowStartupLocation = WindowStartupLocation.Manual, Opacity = 0
        };
        try
        {
            owner.Show();
            foreach (var work in areas)
            {
                Move(owner, work);
                using var dialog = new PaletteScope(mapper.CreateSpriteGallery(owner));
                dialog.Window.Show();
                Settle();
                Verify(dialog.Window, work);
                var body = Find<Grid>(dialog.Window, "WorkshopPaletteBody");
                var tile = Find<Button>(dialog.Window, "WorkshopObject_door");
                Require(tile.ActualWidth >= 74 && body.ActualWidth <= dialog.Window.ActualWidth,
                    "Icon tiles must be readable and remain inside the dialog.");
                Require(SetWindowPos(Handle(dialog.Window), 0, work.Left + 70, work.Bottom - 250, 0, 0, 0x0015),
                    "Could not move the dialog near the lower edge.");
                Settle();
                Verify(dialog.Window, work);
                dialog.Window.Height = 430;
                dialog.Window.Width = 570;
                Settle();
                VerifyScroll(dialog.Window);
                Require(body.ColumnDefinitions.Count == 1, "The narrow workshop must stack its three regions.");
                Console.WriteLine($"PASS icon workshop on work area {work.Left},{work.Top} "
                    + $"{work.Right - work.Left}x{work.Bottom - work.Top}, {GetDpiForWindow(Handle(dialog.Window))} DPI.");
            }
            if (areas.Count > 1)
            {
                Move(owner, areas[0]);
                using var dialog = new PaletteScope(mapper.CreateSpriteGallery(owner));
                dialog.Window.Show();
                Settle();
                Move(dialog.Window, areas[1]);
                Verify(dialog.Window, areas[1]);
                Move(dialog.Window, areas[0]);
                Verify(dialog.Window, areas[0]);
                Console.WriteLine("PASS moving the open icon workshop between monitors.");
            }
        }
        finally { owner.Close(); }
    }

    private static void Verify(Window dialog, RectI work)
    {
        var boundsOk = GetWindowRect(Handle(dialog), out var bounds);
        Require(boundsOk && bounds.Left >= work.Left && bounds.Top >= work.Top &&
            bounds.Right <= work.Right && bounds.Bottom <= work.Bottom,
            $"Icon workshop {bounds.Left},{bounds.Top}..{bounds.Right},{bounds.Bottom} "
            + $"must fit work area {work.Left},{work.Top}..{work.Right},{work.Bottom}.");
        var button = Find<Button>(dialog, "PaletteApply");
        var top = button.PointToScreen(new Point(0, 0));
        var end = button.PointToScreen(new Point(button.ActualWidth, button.ActualHeight));
        Require(button.ActualHeight >= 20 && top.X >= work.Left && top.Y >= work.Top &&
            end.X <= work.Right && end.Y <= work.Bottom, "Apply must stay fully on the monitor.");
        double scale = GetDpiForWindow(Handle(dialog)) / 96.0;
        double heightDip = (work.Bottom - work.Top) / scale;
        double widthDip = (work.Right - work.Left) / scale;
        double fitted = Math.Min(widthDip - 12, 1332);
        Require(dialog.MaxHeight <= heightDip && dialog.MaxHeight > heightDip - 32 &&
            Math.Abs(dialog.MaxWidth - fitted) < 1,
            "The size limits must come from the current monitor and its DPI.");
    }

    private static void VerifyScroll(Window dialog)
    {
        var scroll = Find<ScrollViewer>(dialog, "PaletteScroll");
        var button = Find<Button>(dialog, "PaletteApply");
        var initial = button.PointToScreen(new Point());
        Require(scroll.ScrollableHeight > 0, "Short dialogs must have a vertical scrollbar for the symbols.");
        var mapSymbol = Find<Button>(dialog, "WorkshopObject_door");
        mapSymbol.BringIntoView();
        Settle();
        double offset = scroll.VerticalOffset;
        Wheel(mapSymbol, -120);
        Require(scroll.VerticalOffset > offset && scroll.ScrollableWidth <= 1,
            "The mouse wheel scrolls the narrow symbol grid vertically without horizontal overflow.");
        mapSymbol.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Settle();
        var detail = Find<StackPanel>(dialog, "WorkshopDetails");
        Require(detail.TranslatePoint(new Point(), scroll).Y < scroll.ViewportHeight,
            "Selecting a tile in narrow mode scrolls the details into view.");
        scroll.ScrollToBottom();
        Settle();
        Require(scroll.VerticalOffset > 0 && Math.Abs(scroll.VerticalOffset - scroll.ScrollableHeight) < 1 &&
            initial == button.PointToScreen(new Point()), "Scrolling the symbols must not move Apply.");
        var grip = Find<Button>(dialog, "PaletteCancel");
        var bottom = grip.TranslatePoint(new Point(grip.ActualWidth, grip.ActualHeight), (UIElement)dialog.Content);
        Require(bottom.Y <= ((FrameworkElement)dialog.Content).ActualHeight,
            "The action buttons must fit into the client area of a short dialog.");
    }

    private static void Wheel(UIElement source, int delta)
    {
        var input = new MouseWheelEventArgs(Mouse.PrimaryDevice, Environment.TickCount, delta)
        {
            RoutedEvent = Mouse.PreviewMouseWheelEvent
        };
        source.RaiseEvent(input);
        if (!input.Handled)
        {
            input.RoutedEvent = Mouse.MouseWheelEvent;
            source.RaiseEvent(input);
        }
        Settle();
    }

    private static T Find<T>(DependencyObject root, string id) where T : DependencyObject
    {
        foreach (var descendant in Descendants(root))
            if (descendant is T result && AutomationProperties.GetAutomationId(result) == id)
                return result;
        throw new InvalidOperationException($"Missing UI element {id}.");
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject root)
    {
        yield return root;
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            foreach (var child in Descendants(VisualTreeHelper.GetChild(root, i))) yield return child;
    }

    private static void Move(Window window, RectI work)
    {
        Require(SetWindowPos(Handle(window), 0, work.Left + 70, work.Top + 35, 0, 0, 0x0015),
            "Could not move fixture window.");
        Settle();
    }

    private static nint Handle(Window window) => new WindowInteropHelper(window).Handle;
    private static void Settle() => Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.ApplicationIdle);
    private static void Require(bool ok, string error)
    {
        if (!ok) throw new InvalidOperationException(error);
    }

    private sealed class PaletteScope : IDisposable
    {
        internal Window Window { get; }
        internal PaletteScope(Window window)
        {
            Window = window;
            window.ShowActivated = false;
            window.Opacity = 0;
        }
        public void Dispose() => Window.Close();
    }

    [StructLayout(LayoutKind.Sequential)] private struct RectI { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct Info { public int Size; public RectI Monitor, Work; public uint Flags; }
    private delegate bool MonitorCallback(nint monitor, nint dc, ref RectI bounds, nint context);
    [DllImport("user32.dll")] private static extern bool EnumDisplayMonitors(nint hdc, nint clip, MonitorCallback cb, nint ctx);
    [DllImport("user32.dll")] private static extern bool GetMonitorInfoW(nint monitor, ref Info info);
    [DllImport("user32.dll")] private static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out RectI rect);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int cx, int cy, uint flags);
}
