using System.IO;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class Check
{
    [STAThread]
    public static void Main(string[] args)
    {
        if (args.Length != 2) throw new ArgumentException("Supply confirmed EOB I GOG DE loose ITEM.DAT and EN EOBDATA6.PAK paths.");
        var spells = EobSpellLibraryData.ForGame(1);
        Need(spells.Count == 44 && spells.All(x => x.GermanEffect.Length > 0 && x.EnglishEffect.Length > 0), "All 44 spell / ability entries have bilingual effects");
        foreach (var spell in spells) _ = EobSpellIcon.For(spell);
        for (int i = 0; i < args.Length; i++)
        {
            string path = args[i];
            var source = BeholderItemCatalog.Read(path) ?? throw new Exception("Original edition not identified");
            Need(source.English == (i == 1), "Source language");
            Need(source.Entries.Count >= 85, "Full original named index");
            Need(source.Entries.Count(x => x.Art is not null) > 60, "Unambiguous original icons");
            Need(source.Entries.Count(x => x.Variants.Count > 0) > 25, "Original item variants");
            Need(source.Entries.All(x => x.Name != "NULL"), "No filler name");
            var scroll = source.Entries.Single(x => x.Name.Equals(i == 1 ? "scroll" : "schriftrolle", StringComparison.OrdinalIgnoreCase));
            Need(scroll.Art is null && scroll.Variants.Count >= 29 &&
                scroll.Variants.Any(x => x.En.Contains("Cure Light Wounds")) &&
                scroll.Variants.Any(x => x.En.Contains("Fireball")), "Wizard/cleric scroll variants and deliberately no forged icon");
            var potion = source.Entries.Single(x => x.Name == (i == 1 ? "Potion" : "Trank"));
            Need(potion.Variants.Any(x => x.En.Contains("2d4+2")) && potion.Variants.Any(x => x.En.Contains("3d8+3")),
                "Original one-based potion payload");
            var curated = BeholderItemIcons.Read(path);
            Need(curated.Count == 14, "All curated references have verified sprites");
            static bool IsGemColor(System.Windows.Media.Imaging.BitmapSource image, int main, int other)
            {
                var pixels = new byte[16 * 16 * 4]; image.CopyPixels(pixels, 64, 0);
                return Enumerable.Range(0, 256).Count(x => pixels[x * 4 + 3] > 0 &&
                    pixels[x * 4 + main] > pixels[x * 4 + other] + 30) > 40;
            }
            Need(IsGemColor(curated["Red gem"], 2, 0) && IsGemColor(curated["Blue gem"], 0, 2),
                "Gem variants bind to their own original colors");
            foreach (bool english in new[] { false, true })
            {
                var win = new BeholderItemCatalogWindow(english);
                try
                {
                    var root = (DockPanel)win.Content;
                    var top = root.Children.OfType<StackPanel>().Single();
                    var search = top.Children.OfType<DockPanel>().Single().Children.OfType<TextBox>().Single();
                    var original = top.Children.OfType<CheckBox>().Single();
                    var rows = (StackPanel)root.Children.OfType<ScrollViewer>().Single().Content;
                    win.LoadLocal(path);
                    Need(rows.Children.Count == 0, "Spoiler opt-in");
                    search.Text = english ? "Silberschlüssel" : "Silver key";
                    Need(rows.Children.Count == 1 && ((StackPanel)rows.Children[0]).Children.OfType<DockPanel>().Single().Children.OfType<Image>().Any(),
                        "Cross-language curated search and original image");
                    search.Clear(); original.IsChecked = true;
                    Need(rows.Children.Count == source.Entries.Count, "Original mode opt-in shows data");
                    search.Text = i == 1 ? "scroll" : "schriftrolle";
                    Need(rows.Children.Count >= 1 && ((Panel)rows.Children[0]).Children.OfType<TextBlock>().Any(x => x.Text.Contains(english ? "Spell variant" : "Zaubervariante")),
                        "Variant effects in selected UI language");
                    win.LoadLocal(Path.Combine(Path.GetDirectoryName(path)!, "not-an-install", "ITEM.DAT"));
                    Need(!original.IsEnabled && original.IsChecked == false, "Unknown data disables raw mode safely");
                    search.Text = english ? "Silberschlüssel" : "Silver key";
                    Need(rows.Children.Count == 1, "Effect text remains available without art");
                }
                finally { win.Close(); }
            }
            Console.WriteLine($"PASS EOB I GOG {(source.English ? "EN PAK" : "DE loose")}: {source.Entries.Count} names, {source.Entries.Count(x => x.Art is not null)} with art, {source.Entries.Count(x => x.Variants.Count > 0)} with variants; DE and EN WPF flows.");
        }
    }

    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
