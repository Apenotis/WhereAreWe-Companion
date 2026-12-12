#nullable enable
using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class DarkMoonClueBookWindow : CompanionHelpWindow
{
    internal sealed record Chapter(int Level, int Page, string German, string English)
    {
        internal Uri Link => new($"https://www.mocagh.org/ssi/eob2-cluebook.pdf#page={Page / 2 + 3}");
        internal string Label(bool english) => english ? English : German;
    }

    // Printed chapter starts from the original SSI clue book. The archive scan
    // uses two printed pages per PDF page; printed page 20 is PDF page 13.
    internal static readonly IReadOnlyList<Chapter> Chapters =
    [
        new(4, 14, "Wald", "Forest"),
        new(5, 15, "Tempel Darkmoon", "Darkmoon Temple"),
        new(1, 17, "Katakomben I", "Catacombs I"), new(2, 20, "Katakomben II", "Catacombs II"),
        new(3, 22, "Katakomben III", "Catacombs III"), new(3, 26, "Katakomben IV (Unterbereich)", "Catacombs IV (sub-area)"),
        new(6, 26, "Tempelquartiere", "Temple Mezzanine"),
        new(7, 30, "Silberturm I", "Silver Tower I"), new(8, 34, "Silberturm II", "Silver Tower II"),
        new(9, 38, "Silberturm III", "Silver Tower III"),
        new(10, 42, "Azurturm I", "Azure Tower I"), new(11, 44, "Azurturm II", "Azure Tower II"),
        new(12, 50, "Azurturm III", "Azure Tower III"), new(13, 54, "Azurturm IV", "Azure Tower IV"),
        new(14, 58, "Azurturm V / Frostriesen-Gefängnis", "Azure Tower V / Frost Giant Prison"),
        new(15, 60, "Purpurturm I", "Crimson Tower I"), new(16, 64, "Purpurturm II", "Crimson Tower II")
    ];

    internal DarkMoonClueBookWindow(bool english, int activeLevel)
    {
        string L(string de, string en) => english ? en : de;
        Title = L("Darkmoon: Lösungsbuch", "Darkmoon: Walkthrough");
        Width = Math.Min(650, SystemParameters.WorkArea.Width);
        Height = Math.Min(590, SystemParameters.WorkArea.Height * .9);
        MinWidth = 315;
        MinHeight = 250;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        FontSize = 14;

        var root = new DockPanel { Margin = new Thickness(14) };
        var intro = new TextBlock
        {
            Text = L("Der Hauptweg vom Wald bis zum Finale ist offline auf Deutsch und Englisch verfügbar. Wähle ein Kapitel und blende die Lösung erst bei Bedarf ein.",
                "The main route from the forest to the finale is available offline in German and English. Choose a chapter, then reveal its walkthrough when you need it."),
            TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 12)
        };
        DockPanel.SetDock(intro, Dock.Top);
        root.Children.Add(intro);
        var bar = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 10, 0, 0) };
        var reveal = new Button { Name = "DarkMoonRevealOffline", Content = L("Lösung zeigen (Spoiler)", "Show walkthrough (spoilers)"), Padding = new Thickness(10, 5, 10, 5) };
        var open = new Button { Content = L("SSI-Original (EN, online)", "SSI original (EN, online)"), Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(8, 0, 0, 0) };
        open.ToolTip = L("Öffnet das externe englische Original mit Karten und Spoilern.", "Opens the external English original with maps and spoilers.");
        var close = new Button { Content = L("Schließen", "Close"), IsCancel = true, Padding = new Thickness(10, 5, 10, 5),
            Margin = new Thickness(8, 0, 0, 0) };
        bar.Children.Add(reveal);
        bar.Children.Add(open);
        var local = new Button { Content = L("Eigene PDF öffnen …", "Open your local PDF …"),
            ToolTip = L("Eine bereits vorhandene PDF öffnen. Der Mapper kopiert und speichert sie nicht.",
                "Open a PDF you already have. The Mapper does not copy or store it."),
            Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(8, 0, 0, 0) };
        bar.Children.Add(local);
        bar.Children.Add(close);
        DockPanel.SetDock(bar, Dock.Bottom);
        root.Children.Add(bar);

        var list = new ListBox { ItemsSource = Chapters.Select(c => c.Label(english)).ToArray(), Name = "DarkMoonClueChapters", MaxHeight = 178 };
        DockPanel.SetDock(list, Dock.Top);
        list.SelectedIndex = Chapters.ToList().FindIndex(c => c.Level == activeLevel);
        if (list.SelectedIndex >= 0) list.ScrollIntoView(list.SelectedItem);
        var message = L("Das Kapitel bleibt bis zum Klick verborgen.", "The chapter stays hidden until you reveal it.");
        var answer = new TextBlock { Name = "DarkMoonOfflineText", Text = message, TextWrapping = TextWrapping.Wrap, LineHeight = 23 };
        var reading = new ScrollViewer { Content = answer, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 12, 0, 0) };
        void ResetChapter()
        {
            answer.Text = message;
            reading.ScrollToTop();
            reveal.IsEnabled = open.IsEnabled = list.SelectedIndex >= 0;
        }
        ResetChapter();
        list.SelectionChanged += (_, _) => ResetChapter();
        reveal.Click += (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            var chapter = Chapters[list.SelectedIndex];
            answer.Text = chapter.Label(english) + "\n\n" + DarkMoonOfflineWalkthrough.For(chapter).Text(english);
            reading.ScrollToTop();
            reveal.IsEnabled = false;
        };
        open.Click += (_, _) =>
        {
            if (list.SelectedIndex < 0) return;
            try { Process.Start(new ProcessStartInfo(Chapters[list.SelectedIndex].Link.AbsoluteUri) { UseShellExecute = true })?.Dispose(); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            { MessageBox.Show(this, L("Das Kapitel konnte nicht geöffnet werden.", "Could not open the chapter."), Title); }
        };
        local.Click += (_, _) =>
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = L("Lokales Darkmoon-Lösungsbuch auswählen", "Select local Darkmoon clue book"),
                Filter = "PDF (*.pdf)|*.pdf",
                FileName = "Cluebook.pdf",
                CheckFileExists = true,
                Multiselect = false
            };
            if (dialog.ShowDialog(this) != true ||
                !string.Equals(System.IO.Path.GetExtension(dialog.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
                return;
            try { Process.Start(new ProcessStartInfo(dialog.FileName) { UseShellExecute = true })?.Dispose(); }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            { MessageBox.Show(this, L("Die lokale PDF konnte nicht geöffnet werden.", "Could not open the local PDF."), Title); }
        };
        close.Click += (_, _) => Close();
        root.Children.Add(list);
        root.Children.Add(reading);
        Content = root;
    }
}
