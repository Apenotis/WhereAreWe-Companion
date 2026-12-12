using System.IO;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;

internal static class Check
{
    [STAThread]
    private static void Main(string[] args)
    {
        if(args.Length != 2) throw new ArgumentException("Supply confirmed GOG Darkmoon DE and EN directories.");
        for (int edition = 0; edition < args.Length; edition++)
        {
            var dir = args[edition];
            var atlas = Path.Combine(dir, "ITEMICN.CPS");
            var art = DarkMoonItemIcons.Load(atlas);
            Require(art.Count == DarkMoonItemGuideWindow.Entries.Count, $"Icon coverage ({art.Count})");
            Require(art.Values.All(x => x is { PixelWidth: 16, PixelHeight: 16, IsFrozen: true }), "Tile dimensions or lifetime");
            Require(art.Values.Distinct().Count() == 17, "Expected 17 unique icons among 20 items");
            Require(ReferenceEquals(art["Soul Gem"], art["Body Gem"]), "Original shared icon");
            var catalog = DarkMoonItemIcons.LoadOriginalCatalog(atlas);
            Require(catalog is not null && catalog.English == (edition == 1) && catalog.Names.Count >= 110,
                "Distinct local item names were not read or the game edition was not recognized");
            Console.WriteLine($"PASS local {(edition == 1 ? "EN" : "DE")} catalogue: {catalog!.Names.Count} names, {catalog.Names.Count(x => x.Art is not null)} with unambiguous original icons.");
            Require(catalog.Names.All(x => x.Name != "NULL"), "Placeholder in original names");
            var typed = catalog.Names.Count(x => x.GermanUse is not null && x.EnglishUse is not null);
            Require(typed is >= 65 and < 115, "Known original use categories should not pretend to cover every name");
            Console.WriteLine($"PASS bilingual basic usage for {typed} original names.");
            var book = catalog.Names.Single(x => x.Name == (edition == 1 ? "Spellbook" : "Zauberbuch"));
            Require(book.EnglishUse?.Contains("mage", StringComparison.Ordinal) == true &&
                book.GermanUse?.Contains("Magier", StringComparison.Ordinal) == true, "Spellbook has a supported bilingual use");
            int withVariants = catalog.Names.Count(x => x.Variants.Count > 0);
            Require(withVariants >= 40, "Weapon, armor and potion variants should be represented");
            Console.WriteLine($"PASS verified local variant records for {withVariants} names.");
            if (edition == 1)
            {
                var sword = catalog.Names.Single(x => x.Name == "Long Sword");
                Require(sword.Variants.Count == 4 && sword.Variants.Any(x => x.English.Contains("1d8 / 1d12") && x.English.EndsWith("-3.")),
                    "Sword normal, bonus and cursed variants should not be collapsed");
                var wand = catalog.Names.Single(x => x.Name == "Wand");
                Require(wand.Variants.Count == 4 && wand.Variants.Any(x => x.English.Contains("Lightning Bolt")) &&
                    wand.Variants.Any(x => x.German.Contains("Magie bannen")), "Confirmed wand type ordinals");
                var scrollName = catalog.Names.Single(x => x.Name == "Scroll");
                Require(scrollName.Variants.Count >= 23 && scrollName.Variants.Any(x => x.English.Contains("Create Food")) &&
                    scrollName.Variants.Any(x => x.German.Contains("Feuerball")), "Confirmed wizard and priest scroll ordinals");
                var potion = catalog.Names.Single(x => x.Name == "Potion");
                Require(potion.Variants.Any(x => x.English.Contains("2d4+2")) && potion.Variants.Any(x => x.English.Contains("3d8+3")),
                    "Do not replace healing potion values with a generic statement");
            }
            var key = edition == 1 ? "Grey Key" : "Grauer Schlüssel";
            var keyEntry = catalog.Names.Single(x => x.Name == key);
            Require(keyEntry.Art is BitmapSource && keyEntry.EnglishUse is null, "Do not infer key effects from script-use type");
            foreach (bool english in new[] { false, true })
            {
                var guide = new DarkMoonItemGuideWindow(english);
                try
                {
                    var root = (DockPanel)guide.Content;
                    var top = root.Children.OfType<StackPanel>().Single();
                    var query = top.Children.OfType<DockPanel>().Single().Children.OfType<TextBox>().Single();
                    var opts = (StackPanel)root.Children.OfType<ScrollViewer>().Single().Content;
                    guide.LoadLocalIcons(atlas);
                    Require(opts.Children.Count == 0, "Spoiler opt-in");
                    query.Text = english ? "Grauer Schlüssel" : "Grey Key";
                    Require(opts.Children.Count == 1, "Cross-locale search");
                    var item = (StackPanel)opts.Children[0];
                    Require(item.Children.OfType<DockPanel>().Single().Children.OfType<Image>().Single().Source is BitmapSource,
                        "Original icon was not shown in window");
                    var showNames = top.Children.OfType<CheckBox>().Single();
                    query.Clear();
                    Require(opts.Children.Count == 0, "Original name catalogue remains hidden until chosen");
                    showNames.IsChecked = true;
                    Require(opts.Children.Count == catalog.Names.Count, "Original names not shown after opt-in");
                    query.Text = key;
                    Require(opts.Children.Count == 1, "Original-name search in the local language");
                    Require(((StackPanel)opts.Children[0]).Children.OfType<TextBlock>().Any(x => x.Text.Contains(english ? "grey locks" : "grauen Schlössern")),
                        "Curated key effect must be available from the index in either UI language");
                    showNames.IsChecked = false;
                    query.Text = english ? "Grauer Schlüssel" : "Grey Key";
                    guide.LoadLocalIcons(Path.Combine(dir, "missing", "ITEMICN.CPS"));
                    Require(opts.Children.Count == 1 && ((StackPanel)opts.Children[0]).Children.OfType<TextBlock>().Count() == 2,
                        "Text fallback after unsuccessful asset choice");
                }
                finally { guide.Close(); }
            }
        }
        Console.WriteLine("PASS GOG DE/EN: 20 original item bindings, 17 tiles, bilingual opt-in, WPF image rendering and text fallback.");
    }

    private static void Require(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException(description);
    }
}
