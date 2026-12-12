#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class NoteLanguageChecks
{
    internal static void Run()
    {
        TestLegendUnicode();
        TestCategorySymbols();
        TestLanguageSwitch();
        Console.WriteLine("PASS note groups, editor, search and legend follow UI language without altering note content or category keys.");
    }

    private static void TestLegendUnicode()
    {
        var canvas = new MapCanvas();
        var panel = new WrapPanel();
        string[] Legend(bool english)
        {
            panel.Children.Clear();
            canvas.EnglishUi = english;
            canvas.PopulateLegend(panel, ulong.MaxValue);
            return Captions(panel);
        }

        string[] german = Legend(false);
        foreach (string expected in new[]
        {
            "T\u00fcr offen", "T\u00fcr geschlossen", "T\u00fcrknopf", "Schl\u00fcsselloch",
            "B\u00e4ume und B\u00fcsche", "T\u00fcr \u00b7 Zustand unbekannt"
        })
            Require(german.Contains(expected), $"German legend must display '{expected}' exactly.");
        Require(german.Count(s => s == "T\u00fcr offen") == 2 &&
            german.Count(s => s == "T\u00fcr geschlossen") == 2,
            "The classic and Underkeep door states both need the correctly spelled captions.");

        string[] english = Legend(true);
        foreach (string expected in new[] { "Open door", "Closed door", "Door button", "Keyhole",
            "Trees and bushes", "Door \u00b7 Unknown state" })
            Require(english.Contains(expected), $"English legend must display '{expected}' exactly.");
        Require(Legend(false).SequenceEqual(german), "Switching back must restore all German captions.");
        Require(german.Concat(english).All(s => s.IndexOfAny(['\u00c3', '\u00c2', '\ufffd']) < 0),
            "No visible legend caption may contain an encoding artifact.");
    }

    private static void TestCategorySymbols()
    {
        var symbol = typeof(MapCanvas).GetMethod("NoteSymbol",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var level = new LevelMap { Level = 1 };
        foreach (var (category, expected) in new (string, string)[]
        {
            ("Hinweis", "\u2139"), ("Schl\u00fcssel", "\U0001f511"),
            ("Offen", "\u2197"), ("Erledigt", "\u2713"), ("\u00d7 Gesperrt", "\u00d7")
        })
        {
            level.Categories[33] = category;
            Require((string?)symbol.Invoke(null, [level, 33]) == expected,
                $"The saved category '{category}' must select its original one-character symbol.");
        }
    }

    private static void TestLanguageSwitch()
    {
        string path = Path.Combine(Path.GetTempPath(), "WhereAreWe-Language-" + Guid.NewGuid(), "settings.json");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, """{"EnglishUi":false,"EnglishNotes":false}""");
        var window = new MainWindow(path);
        try
        {
            T Control<T>(string name) where T : class => (T)window.FindName(name);
            Control<Button>("DemoButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var mapCanvas = Control<MapCanvas>("Overview");
            var map = mapCanvas.Map!;
            int marked = 11 * 32 + 11;
            string savedKey = map.Categories[marked];
            string text = "Meine Notiz bleibt exakt gleich.";
            map.Notes[marked] = text;
            int uncategorized = map.Tiles.First(block => !map.Categories.ContainsKey(block));
            map.Notes[uncategorized] = "Ohne eigene Kategorie";

            var note = Control<TextBox>("Note");
            var picker = Control<ComboBox>("NoteCategory");
            var legend = Control<WrapPanel>("Legend");
            var uiLanguage = Control<ComboBox>("UiLanguagePicker");
            var noteLanguage = Control<ComboBox>("NoteLanguage");

            void SelectMarkedTile()
            {
                var select = typeof(MainWindow).GetMethod("SelectTile", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!;
                select.Invoke(window, [1, marked]);
            }
            SelectMarkedTile();
            Require(note.Text == text && picker.SelectedIndex == 3 && Category() == "Offen", "German editor shows the original key's label.");
            Require(Captions(legend).Contains("Gruppe") && Captions(legend).Contains("Fallgrube"), "German demo legend.");
            var german = TextRuns(mapCanvas);
            Require(german.Contains("Offen") && german.Contains("Ohne Kategorie"), "German rendered note headings.");

            uiLanguage.SelectedIndex = 1;
            Require(note.Text == text && map.Categories[marked] == savedKey && picker.SelectedIndex == 3 && Category() == "Open",
                "Switching language updates the selected label without changing text, key or index.");
            Require(Control<TextBlock>("Selection").Text.Contains("Tile"), "Selected tile header follows UI language.");
            var english = TextRuns(mapCanvas);
            Require(english.Contains("Open") && english.Contains("Uncategorized"), "English rendered note headings.");
            var enLegend = Captions(legend);
            Require(enLegend.Contains("Party") && enLegend.Contains("Pit") && !enLegend.Contains("Gruppe"), "Visible legend rebuilds on UI language switch.");
            noteLanguage.SelectedIndex = 1;
            Require(note.Text == text && Captions(legend).SequenceEqual(enLegend), "Map-hint language is independent from user notes and legend.");

            Control<FrameworkElement>("SearchPanel").Visibility = Visibility.Visible;
            Control<TextBox>("NoteQuery").Text = text;
            var hit = Control<ListBox>("SearchResults").Items.Cast<object>().Single();
            Require(hit.ToString()!.Contains("[Open] " + text), "Search results use the localized category but preserve note text.");
            uiLanguage.SelectedIndex = 0;
            Require(Category() == "Offen" && Captions(legend).Contains("Gruppe") && map.Categories[marked] == savedKey,
                "Switching back restores the original labels.");
            Require(MainWindow.NoteCategoryLabel("Unbekannter eigener Schlüssel", true) == "Unbekannter eigener Schlüssel",
                "Unknown category strings must be left alone.");
            var oldNoteMenu = window.BuildMarkerMenu(map.Level,uncategorized)!;
            var clearText = oldNoteMenu.Items.OfType<MenuItem>().Single(item => (string)item.Header=="Notiztext löschen");
            clearText.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));
            Require(!map.Notes.ContainsKey(uncategorized) && MainWindow.MarkerCategoryId(map.Categories[uncategorized])==0,
                "Deleting old unclassified text keeps its replacement note icon.");

            string Category() => (string)((ComboBoxItem)picker.SelectedItem).Content;
        }
        finally
        {
            window.Close();
            File.Delete(path);
            Directory.Delete(Path.GetDirectoryName(path)!);
        }
    }

    private static string[] Captions(WrapPanel panel) => panel.Children.OfType<StackPanel>()
        .SelectMany(row => row.Children.OfType<TextBlock>()).Select(label => label.Text).ToArray();

    private static string TextRuns(MapCanvas map)
    {
        map.Measure(new Size(1000, 620));
        map.Arrange(new Rect(0, 0, 1000, 620));
        map.UpdateLayout();
        var bitmap = new RenderTargetBitmap(1000, 620, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(map);
        return string.Join(" ", MapVisualDrawings.Read(map).SelectMany(Visit));
        static IEnumerable<string> Visit(Drawing drawing)
        {
            if (drawing is GlyphRunDrawing text && text.GlyphRun.Characters is { } chars)
                yield return new string(chars.ToArray());
            else if (drawing is DrawingGroup group)
                foreach (var child in group.Children)
                    foreach (string span in Visit(child))
                        yield return span;
        }
    }

    private static void Require(bool expected, string message)
    {
        if (!expected) throw new InvalidOperationException(message);
    }
}
