#nullable enable
using System.Globalization;
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private sealed class XeenContextWindow : CompanionHelpWindow { }
    private CompanionHelpWindow? xeenContextWindow;
    private XeenContextHelp.Selection? xeenContextCandidate, xeenContextDisplayed;
    private CloudsGuideWindow.FieldReference? xeenContextDismissed;
    private bool xeenContextEnglish;

    private void UpdateXeenContextHelp(XeenContextHelp.Selection? selection)
    {
        if (selection == null || !IsVisible || WindowState == WindowState.Minimized)
        {
            ResetXeenContextHelp();
            return;
        }
        if (xeenContextCandidate != selection)
        {
            xeenContextCandidate = selection;
            return;
        }
        if (selection.Entry == xeenContextDismissed) return;
        xeenContextDismissed = null;
        bool en = settings.EnglishUi;
        if (xeenContextDisplayed == selection && xeenContextEnglish == en && xeenContextWindow != null) return;
        if (xeenContextWindow == null)
        {
            var window = new XeenContextWindow
            {
                Owner = this, ShowActivated = false, Focusable = false, ShowInTaskbar = false,
                Width = 342, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
                Left = Left + 16, Top = Top + 60
            };
            window.Closed += (_, _) =>
            {
                if (xeenContextWindow != window) return;
                xeenContextDismissed = xeenContextDisplayed?.Entry;
                xeenContextWindow = null;
            };
            xeenContextWindow = window;
        }
        var entry = selection.Entry;
        var current = xeenContextWindow;
        current.Title = selection.Drink ? (en ? "Xeen: Before drinking" : "Xeen: Vor dem Trinken") : entry.Offer == null
            ? (en ? "Xeen: Selected spell" : "Xeen: Gewählter Zauber")
            : (en ? "Xeen: Talent offered" : "Xeen: Angebotenes Talent");
        var body = new StackPanel { Margin = new(16) };
        string title = en ? entry.Title.En : entry.Title.De;
        if (selection.Character.Length != 0) title += $" ({selection.Character})";
        body.Children.Add(new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        string info = selection.Gold is int gold
            ? string.Format(CultureInfo.GetCultureInfo(en ? "en-US" : "de-DE"),
                en ? "Guild price: {0:N0} gold" : "Gildenpreis: {0:N0} Gold",gold) :
            entry.Offer is { } offer ? (en ? offer.En : offer.De) :
            en ? $"{selection.Points} SP · {selection.Gems} gems · {selection.Available} SP available" :
                $"{selection.Points} ZP · {selection.Gems} Edelsteine · {selection.Available} ZP verfügbar";
        body.Children.Add(new TextBlock { Text = info, Margin = new(0,7,0,7), TextWrapping = TextWrapping.Wrap });
        body.Children.Add(new TextBlock { Text = en ? entry.Detail.En : entry.Detail.De, TextWrapping = TextWrapping.Wrap });
        xeenContextEnglish = en;
        xeenContextDisplayed = selection;
        current.Content = body;
        if (!current.IsVisible) current.Show();
    }

    private void ResetXeenContextHelp()
    {
        var window = xeenContextWindow;
        xeenContextWindow = null;
        xeenContextCandidate = xeenContextDisplayed = null;
        xeenContextDismissed = null;
        window?.Close();
    }
}
