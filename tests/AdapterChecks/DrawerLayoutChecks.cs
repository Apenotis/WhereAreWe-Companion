#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class DrawerLayoutChecks
{
    internal static void Run()
    {
        Exception? error = null;
        var ui = new Thread(() =>
        {
            var profile = Path.Combine(Path.GetTempPath(), "MapperDrawerLayout-" + Guid.NewGuid(), "settings.json");
            var window = new MainWindow(profile, isolatedProfile: true);
            try
            {
                var layout = (FrameworkElement)window.Content;
                T Find<T>(string name) where T : FrameworkElement => (T)window.FindName(name);
                var legend = Find<VerticalDrawer>("LegendDrawer");
                var more = Find<VerticalDrawer>("MoreToolbarDrawer");
                var appearance = Find<VerticalDrawer>("MapAppearanceDrawer");
                var options = Find<VerticalDrawer>("GameOptionsDrawer");
                var status = Find<TextBlock>("Status");
                var version = Find<TextBlock>("MapperVersionLabel");
                var legendBody = Find<WrapPanel>("Legend");
                legendBody.Children.Add(new TextBlock { Text = "Door / Tür" });
                legendBody.Children.Add(new TextBlock { Text = "Stairs / Treppe" });

                static double Bottom(FrameworkElement element, FrameworkElement ancestor) =>
                    element.TranslatePoint(new Point(0, element.ActualHeight), ancestor).Y;

                foreach (var size in new[] { new Size(375, 560), new Size(1080, 720), new Size(1600, 900) })
                {
                    void Arrange()
                    {
                        layout.Measure(size);
                        layout.Arrange(new Rect(size));
                        layout.UpdateLayout();
                    }
                    legend.SetExpanded(true, animate: false);
                    Arrange();
                    double statusBottom = Bottom(status, layout), versionBottom = Bottom(version, layout);
                    Need(Bottom(legend, layout) <= statusBottom - status.ActualHeight + .5,
                        "The legend must be above the fixed status footer.");
                    legend.SetExpanded(false, animate: false);
                    Arrange();
                    Need(!legend.IsHitTestVisible && legend.Visibility == Visibility.Collapsed
                        && Math.Abs(Bottom(status, layout) - statusBottom) <= .5
                        && Math.Abs(Bottom(version, layout) - versionBottom) <= .5,
                        "Hiding the legend must not shift either side of the footer.");

                    foreach (var drawer in new[] { more, appearance, options })
                    {
                        drawer.SetExpanded(true, animate: false);
                        Arrange();
                        Need(drawer.Expanded && drawer.IsHitTestVisible && drawer.ActualHeight > 0,
                            "The top drawer must have visible, usable content.");
                        Need(Math.Abs(Bottom(status, layout) - statusBottom) <= .5
                            && Math.Abs(Bottom(version, layout) - versionBottom) <= .5,
                            "Opening a top drawer must not move the footer.");
                        drawer.SetExpanded(false, animate: false);
                    }
                }
                double duration=DrawerMotion.WorkshopMilliseconds;
                double delayed=DrawerMotion.WorkshopFrame(0,500,duration);
                double first=DrawerMotion.WorkshopPosition(delayed/duration);
                Need(first > 0 && first < .03,
                    "Even a half-second UI stall must reveal less than 3% on the first frame.");
                int frames=1;
                double last=first;
                while (delayed<duration)
                {
                    delayed=DrawerMotion.WorkshopFrame(delayed,250,duration);
                    double next=DrawerMotion.WorkshopPosition(delayed/duration);
                    Need(next>last && next-last<.14, "The slide must pass through intermediate positions without snapping.");
                    last=next;
                    frames++;
                }
                Need(frames>=13 && last==1 && Math.Abs(DrawerMotion.WorkshopPosition(.5)-.5)<.00001,
                    "The workshop must have a visible midpoint and reach its final position.");
                Need(DrawerMotion.Slide(0, 1, 1).Duration.TimeSpan.TotalMilliseconds == 360 &&
                    DrawerMotion.Slide(600, 0, 600).Duration.TimeSpan.TotalMilliseconds == 360 &&
                    DrawerMotion.Slide(.5, 1, 1).Duration.TimeSpan.TotalMilliseconds == 180,
                    "Vertical panels and horizontal drawers must share timing and smooth mid-slide reversal.");
            }
            catch (Exception ex) { error = ex; }
            finally { window.Close(); }
        });
        ui.SetApartmentState(ApartmentState.STA);
        ui.Start();
        ui.Join();
        if (error != null) throw new InvalidOperationException("Companion drawer layout check failed.", error);
        Console.WriteLine("PASS 375/1080/1600 DIP: fixed status/version, legend above footer, three top drawers, shared 360ms timing.");
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
