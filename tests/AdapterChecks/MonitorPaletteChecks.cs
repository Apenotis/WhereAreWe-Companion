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
                var tool = Find<Button>(dialog.Window, "PaletteStyle_0_-2");
                Require(tool.Parent is Grid toolGrid && toolGrid.ActualWidth < 630 &&
                    toolGrid.ColumnDefinitions.Skip(1).All(column => column.ActualWidth >= 37 && column.ActualWidth < 80) &&
                    tool.ActualWidth >= 33, "Workshop tool columns must fit their headings, not stretch across the window.");
                var tools = Find<StackPanel>(dialog.Window, "PaletteToolPane");
                var icons = Find<StackPanel>(dialog.Window, "PaletteObjectPane");
                var relative = icons.TranslatePoint(new Point(), tools);
                Require(dialog.Window.ActualWidth <= 1350 && relative.X >= tools.ActualWidth && Math.Abs(relative.Y) < 1,
                    "The compact workshop must place map icons next to the note tools.");
                var slider = Find<Slider>(dialog.Window, "PaletteMapSymbolSize");
                Require(slider.ActualWidth >= 100 && slider.ActualWidth < icons.ActualWidth,
                    "The slider and preview must fit within the map icon panel.");
                var table = Find<ScrollViewer>(dialog.Window, "PaletteMapSymbolScroll");
                Require(table.Content is Grid comparison && comparison.ColumnDefinitions.Count > 10 &&
                    comparison.ColumnDefinitions.Skip(1).All(column => column.ActualWidth == 50) &&
                    Find<Button>(dialog.Window, "MapObjectColumn_12").Visibility == Visibility.Visible,
                    "The comparison must show all presets in compact columns.");
                Require(table.ScrollableWidth < 1, "The default layout should show all styles on these wide monitors.");
                var lastHeading = Find<Button>(dialog.Window, "MapObjectColumn_12");
                double marginRight = dialog.Window.ActualWidth -
                    lastHeading.TranslatePoint(new Point(lastHeading.ActualWidth, 0), dialog.Window).X;
                Require(marginRight is >= 12 and <= 65, "Only a small gutter should follow the last preset.");
                double initialWidth = dialog.Window.Width;
                dialog.Window.Width = initialWidth + 500;
                Settle();
                Require(dialog.Window.ActualWidth <= initialWidth + 1,
                    "The window cannot grow beyond the width that fits its content.");
                dialog.Window.Width = initialWidth;
                Settle();
                dialog.Window.WindowState = WindowState.Maximized;
                Settle();
                Require(dialog.Window.ActualWidth <= initialWidth + 1,
                    "Maximizing must not add blank space beside the icon table.");
                dialog.Window.WindowState = WindowState.Normal;
                Settle();
                var door = Find<Button>(dialog.Window, "MapObject_door_-2");
                Require(Math.Abs(tool.TranslatePoint(new Point(), dialog.Window).Y -
                    door.TranslatePoint(new Point(), dialog.Window).Y) < 1,
                    $"The first icon rows must start at the same height: tools {tool.TranslatePoint(new Point(), dialog.Window).Y}, map {door.TranslatePoint(new Point(), dialog.Window).Y}; intros {((Grid)tools.Children[0]).ActualHeight}/{((Grid)icons.Children[0]).ActualHeight}, headers {((Grid)tool.Parent).RowDefinitions[0].ActualHeight}/{((Grid)door.Parent).RowDefinitions[0].ActualHeight}.");
                Require(slider.ActualWidth <= 215 &&
                    slider.TranslatePoint(new Point(), icons).Y >= table.TranslatePoint(new Point(0, table.ActualHeight), icons).Y,
                    "The compact size control belongs below the icon table.");
                // A dialog moved low on the screen must be brought back above the taskbar.
                Require(SetWindowPos(Handle(dialog.Window), 0, work.Left + 70, work.Bottom - 250, 0, 0, 0x0015),
                    "Could not move the dialog near the lower edge.");
                Settle();
                Verify(dialog.Window, work);
                // Artificially shorten the actual dialog to exercise its viewport on any monitor.
                dialog.Window.SizeToContent = SizeToContent.Manual;
                dialog.Window.Height = 430;
                dialog.Window.Width = 570;
                Settle();
                VerifyScroll(dialog.Window);
                relative = icons.TranslatePoint(new Point(), tools);
                Require(Math.Abs(relative.X) < 1 && relative.Y >= tools.ActualHeight && table.ScrollableWidth > 0,
                    "A narrow workshop stacks both panels and scrolls the comparison table.");
                table.ScrollToRightEnd();
                Settle();
                var lastStyle = Find<Button>(dialog.Window, "MapObjectColumn_12");
                double right = lastStyle.TranslatePoint(new Point(lastStyle.ActualWidth, 0), table).X;
                Require(right > 0 && right <= table.ViewportWidth + 1 &&
                    Math.Abs(table.HorizontalOffset - table.ScrollableWidth) < 1,
                    "The final style remains reachable in a narrow window.");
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
        // Both tables can scroll horizontally in narrow layouts.
        var tool = Find<Button>(dialog, "PaletteStyle_0_-1");
        Wheel(tool, -120);
        Require(scroll.VerticalOffset > 0, "Mouse wheel over a tool symbol must scroll the outer list down.");
        double offset = scroll.VerticalOffset;
        Wheel(tool, 120);
        Require(scroll.VerticalOffset < offset, "Mouse wheel over a tool symbol must scroll the outer list up.");

        var mapSymbol = Find<Button>(dialog, "MapObject_door_-2");
        mapSymbol.BringIntoView();
        Settle();
        offset = scroll.VerticalOffset;
        Wheel(mapSymbol, -120);
        Require(scroll.VerticalOffset > offset, "Mouse wheel over a map symbol must scroll the outer list.");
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
