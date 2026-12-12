using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class MapperUpdateDialog : Window
{
    internal MapperUpdateDialog(MapperUpdates.Offer offer, bool english)
    {
        string L(string de, string en) => english ? en : de;
        Title = L("Mapper-Update", "Mapper update");
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.NoResize;
        Background = Tone(16, 25, 31);
        Foreground = Tone(234, 239, 242);
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
        Width = Math.Min(650, SystemParameters.WorkArea.Width);
        Height = Math.Min(470, SystemParameters.WorkArea.Height);
        MinWidth = 315;
        MinHeight = 250;

        var root = new DockPanel { Margin = new Thickness(18) };
        var title = new TextBlock
        {
            Text = L($"Neu in Version {offer.Version}", $"What's new in {offer.Version}"),
            FontSize = 21, Foreground = Tone(223, 186, 121), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 10)
        };
        DockPanel.SetDock(title, Dock.Top);
        root.Children.Add(title);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
            Margin = new Thickness(0, 12, 0, 0) };
        DockPanel.SetDock(buttons, Dock.Bottom);
        var cancel = new Button { Content = L("Später", "Later"), IsCancel = true, MinWidth = 85, Padding = new Thickness(10, 5, 10, 5) };
        var install = new Button { Content = L("Herunterladen und installieren", "Download and install"),
            Margin = new Thickness(8, 0, 0, 0), Padding = new Thickness(10, 5, 10, 5) };
        PaintButton(cancel, false);
        PaintButton(install, true);
        AutomationProperties.SetAutomationId(cancel, "MapperUpdateLater");
        AutomationProperties.SetAutomationId(install, "MapperUpdateInstall");
        install.Click += (_, _) => DialogResult = true;
        buttons.Children.Add(cancel);
        buttons.Children.Add(install);
        root.Children.Add(buttons);
        var detail = new TextBlock { Text = L("Der Mapper startet danach neu. Deine Karten und Notizen bleiben erhalten.",
            "The Mapper will restart. Your maps and notes will be kept."), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0) };
        DockPanel.SetDock(detail, Dock.Bottom);
        root.Children.Add(detail);
        root.Children.Add(new TextBox
        {
            Text = MapperUpdates.LocalizedNotes(offer.Notes, english), IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
            Background = Tone(25, 40, 49), Foreground = Tone(234, 239, 242), BorderBrush = Tone(71, 94, 103),
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(8), AcceptsReturn = true
        });
        Content = new Border
        {
            Background = Tone(16, 25, 31), BorderBrush = Tone(156, 118, 68), BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5), Child = root
        };
        Loaded += (_, _) => cancel.Focus();
    }
    private static SolidColorBrush Tone(byte r, byte g, byte b) => new(Color.FromRgb(r,g,b));

    private static void PaintButton(Button button, bool primary)
    {
        button.Background = primary ? Tone(203, 165, 104) : Tone(32, 54, 64);
        button.Foreground = primary ? Tone(22, 27, 30) : Tone(234, 239, 242);
        button.BorderBrush = primary ? Tone(230, 198, 139) : Tone(85, 114, 125);
    }
}
