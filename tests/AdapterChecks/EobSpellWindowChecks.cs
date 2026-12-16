#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class EobSpellWindowChecks
{
    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    internal static void Run()
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { Verify(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Mapper controls or spell library check failed.", error);
        Console.WriteLine("PASS quick actions, illustrated bilingual EOB I-III spell libraries and collapsed save-note tools.");
    }

    private static void Verify()
    {
        var path = Path.Combine(Path.GetTempPath(), "wa-quick-actions-" + Guid.NewGuid(), "prefs.json");
        var window = new MainWindow(path);
        try
        {
            var type = typeof(MainWindow);
            void Flag(string field, object? value) => type.GetField(field, Hidden)!.SetValue(window, value);
            void Call(string method) => type.GetMethod(method, Hidden)!.Invoke(window, null);
            var quick = (FrameworkElement)window.FindName("MapQuickActions");
            var button = (Button)window.FindName("EobSpellLibraryButton");
            var notes = (FrameworkElement)window.FindName("EobNoteOptions");
            var advanced = (Expander)window.FindName("EobNotesAdvanced");
            var settings = type.GetField("settings", Hidden)!.GetValue(window)!;
            var language = settings.GetType().GetProperty("EnglishUi")!;
            language.SetValue(settings, false);
            var save = (Button)window.FindName("SaveEobNotesButton");
            var load = (Button)window.FindName("LoadEobNotesButton");
            var options = (FrameworkElement)window.FindName("GameOptionsButton");
            var canvas = (MapCanvas)window.FindName("Overview");
            Call("Refresh");
            Need(quick.Visibility == Visibility.Collapsed, "The empty startup must hide the map controls.");
            Need(options.Visibility == Visibility.Collapsed, "No EOB options at startup.");
            var more = (Button)window.FindName("MoreToolbarButton");
            var morePanel = (Border)window.FindName("MoreToolbarPanel");
            var moreDrawer = (VerticalDrawer)window.FindName("MoreToolbarDrawer");
            var moreActions = (WrapPanel)morePanel.Child;
            var info = (Button)window.FindName("MapperInfoButton");
            var updates = (Button)window.FindName("MapperUpdateButton");
            var hint = (Button)window.FindName("MapperUpdateHint");
            var version = (TextBlock)window.FindName("MapperVersionLabel");
            Need(more.Visibility == Visibility.Visible && !moreDrawer.Expanded &&
                moreActions.Children.Contains(info) && moreActions.Children.Contains(updates) &&
                hint.Parent == version.Parent && hint.Visibility == Visibility.Collapsed,
                "Startup must expose only More, with info and updates inside, and a quiet footer.");
            foreach (bool english in new[] { false, true })
            {
                language.SetValue(settings, english);
                Call("UpdateMoreToolbarButton");
                Call("UpdateMapperUpdateButton");
                Need(((string)more.Content).StartsWith(english ? "Help & extras" : "Hilfe & Extras"), "Wrong More label.");
                more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(moreDrawer.Expanded && info.Visibility == Visibility.Visible &&
                    updates.Visibility == Visibility.Visible && updates.IsEnabled,
                    "Both actions must be available even without a running game.");
                more.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(!moreDrawer.Expanded, "Closing More must hide its actions again.");
            }
            Flag("mapperOffer", new MapperUpdates.Offer(new Version(9, 0, 0),
                new Uri("https://example.invalid/release"), new Uri("https://example.invalid/package"), "", 0));
            Call("UpdateMapperUpdateButton");
            Need(hint.Visibility == Visibility.Visible && (string)hint.Content == "Update 9.0.0" &&
                !moreDrawer.Expanded, "The update cue beside the version must survive closing More.");
            Flag("mapperOffer", null);
            language.SetValue(settings, false);
            Call("UpdateMapperUpdateButton");
            Flag("demo", true); Flag("demoLevel", 1); Call("Refresh");
            Need(quick.Visibility == Visibility.Visible, "A loaded demo map must show the map controls.");
            Flag("demo", false); Call("Refresh");
            Need(quick.Visibility == Visibility.Collapsed, "Clearing the map must hide the map controls again.");

            var frame = new LevelMap { Level = 1 };
            frame.Tiles.Add(1);
            canvas.Map = frame;
            Flag("live", true);
            var game = type.GetField("game", Hidden)!;
            var beholderItems = (Button)window.FindName("BeholderItemsButton");
            var beholderWalkthrough = (Button)window.FindName("BeholderWalkthroughButton");
            var beholderHints = (Button)window.FindName("BeholderHintsButton");
            foreach (var (part, name) in new[] { (1, "Beholder"), (2, "DarkMoon"), (3, "MythDrannor") })
            {
                game.SetValue(window, Enum.Parse(game.FieldType, name));
                Call("UpdateGameOptions");
                Need(notes.Visibility == Visibility.Visible && button.Visibility == Visibility.Visible
                    && options.Visibility == Visibility.Visible, $"Spell library entry missing for part {part}.");
                Need(!advanced.IsExpanded && advanced.Header as string == "Kartennotizen verwalten",
                    "Manual note controls should be tucked away behind a German header.");
                var notePanel = (StackPanel)advanced.Content;
                var noteButtons = (WrapPanel)notePanel.Children[0];
                Need(noteButtons.Children.Count == 4 && noteButtons.Children.Contains(save) && noteButtons.Children.Contains(load)
                    && save.Visibility == Visibility.Visible && load.Visibility == Visibility.Visible,
                    "Unverified save backends still need the four manual actions.");
                advanced.IsExpanded = true;
                Call("UpdateGameOptions");
                Need(advanced.IsExpanded, "A normal refresh must not close note management.");
                type.GetMethod("CloseGameOptions", Hidden)!.Invoke(window, new object[] { false });
                Need(!advanced.IsExpanded, "Closing game options must reset note management.");
                language.SetValue(settings, true);
                Call("UpdateGameOptions");
                Need(advanced.Header as string == "Manage map notes", "English note management header is missing.");
                language.SetValue(settings, false);
                Call("UpdateGameOptions");
                Need(beholderItems.Visibility == (part is 1 or 3 ? Visibility.Visible : Visibility.Collapsed) &&
                    beholderWalkthrough.Visibility == (part is 1 or 3 ? Visibility.Visible : Visibility.Collapsed) &&
                    beholderHints.Visibility == Visibility.Collapsed, "EOB I reference leaked across games or showed a hint without a position.");
                if (part == 1) VerifyBeholderReference();
                if (part == 3) VerifyMythDrannorReference();
                var entries = EobSpellLibraryData.ForGame(part);
                Need(entries.Count == (part == 1 ? 44 : part == 2 ? 57 : 83) && entries.Any(s => s.Arcana == "Mage") && entries.Any(s => s.Arcana == "Cleric"),
                    $"Part {part} needs meaningful coverage of both classes.");
                Need(entries.All(s => (s.Arcana == "Ability" ? s.Level == 0 : s.Level > 0) && !new[] {s.EnglishName, s.GermanName, s.EnglishEffect, s.GermanEffect}
                    .Any(string.IsNullOrWhiteSpace)), $"Missing bilingual content in part {part}.");
                if (part == 2)
                    Need(entries.Count(s => s.Arcana == "Mage" && s.Level <= 6) == 29 &&
                        entries.Count(s => s.Arcana == "Cleric" && s.Level <= 6) == 26 &&
                        entries.Count(s => s.Arcana == "Ability") == 2,
                        "Darkmoon catalogue must separate abilities and exclude unused higher-level entries.");
                Need(entries.All(s => (s.EnglishName != "Resurrection") || part == 3),
                    "EOB III-only entries must not appear in I or II.");
                Need((part == 3) == entries.Any(s => s.EnglishName == "Resurrection"),
                    "Part III-only spell must be visible in the correct catalog.");
                var sample = entries.First();
                foreach (string alias in new[] { sample.EnglishName, sample.GermanName })
                    Need(EobSpellLibraryWindow.Filter(entries, alias, sample.Arcana).Contains(sample), $"Search missed {alias}.");
                Need(EobSpellLibraryWindow.Filter(entries, "NO_SUCH_SPELL_X8P5", null).Count == 0, "Empty results should be possible.");
                var library = new EobSpellLibraryWindow(part, name, false);
                Need(library.Title.Contains("Zauberbibliothek"), "Initial German UI incorrect.");
                var rows = (StackPanel)typeof(EobSpellLibraryWindow).GetField("rows", Hidden)!.GetValue(library)!;
                Border[] Icons() => rows.Children.OfType<Border>().Select(row => (Border)((DockPanel)row.Child).Children[0]).ToArray();
                var icons = Icons();
                Need(icons.Length == entries.Count && icons.All(icon => icon.Width == 34 && icon.ToolTip is string),
                    "Every spell should render a real icon.");
                Need(entries.Select(EobSpellIcon.For).Distinct().Count() >= 12, "Spell motifs should distinguish the different effects.");
                var fireball = entries.Single(s => s.EnglishName == "Fireball");
                var cure = entries.Single(s => s.EnglishName == "Cure Light Wounds");
                Need(EobSpellIcon.For(fireball) == EobSpellIcon.Motif.Fire
                    && EobSpellIcon.For(cure) == EobSpellIcon.Motif.Heal
                    && (string)EobSpellIcon.Create(fireball, false).ToolTip == "Feuer",
                    "Fire and healing must have different illustrations, with German hints.");
                library.SetLanguage(true);
                Need(Icons().Length == entries.Count && (string)EobSpellIcon.Create(fireball, true).ToolTip == "Fire",
                    "English entries must retain their icons and translated hints.");
                Need(library.Title.Contains("Spell library"), "Switching to English must update the window.");
                var filter = (ComboBox)typeof(EobSpellLibraryWindow).GetField("school", Hidden)!.GetValue(library)!;
                filter.SelectedIndex = 3;
                Need(Equals(filter.SelectedItem, "Class abilities") &&
                    rows.Children.OfType<TextBlock>().Single().Text == "Class abilities" &&
                    Icons().Length == (part == 2 ? 2 : 1), "Class abilities must not appear under spell ranks.");
                library.SetLanguage(false);
                Need(Equals(filter.SelectedItem, "Klassenfähigkeiten") && filter.SelectedIndex == 3,
                    "Language switch must preserve the abilities filter.");
                Need(EobSpellLibraryWindow.Filter(entries, "Untote abwenden", "Ability").Count == (part == 2 ? 1 : 0) &&
                    EobSpellLibraryWindow.Filter(entries, "Turn Undead", "Cleric").Count == 0,
                    "Turn Undead is a class ability verified for Darkmoon, not a prepared spell.");
                Need(EobSpellLibraryWindow.Filter(entries, "Handauflegen", "Ability").Single().EnglishName == "Lay on Hands",
                    "Lay on Hands must remain searchable as a Paladin ability.");
                library.Close();
            }

            game.SetValue(window, Enum.Parse(game.FieldType, "Xeen"));
            Call("UpdateGameOptions");
            Need(notes.Visibility == Visibility.Collapsed && options.Visibility == Visibility.Collapsed,
                "The EOB help must not leak into other games.");
        }
        finally { window.Close(); }
    }

    private static void VerifyBeholderReference()
    {
        foreach (string variable in new[] { "WA_EOB1_GERMAN_ICONS", "WA_EOB1_ENGLISH_ICONS" })
            if (Environment.GetEnvironmentVariable(variable) is { } art)
                Need(BeholderItemIcons.Read(art).Count == 14, "Verified GOG EOB I art must yield fourteen original icon bindings.");
        Need(BeholderItemIcons.Read("not-an-atlas").Count == 0, "Invalid icon input must retain the text-only catalogue.");
        foreach (bool english in new[] { false, true })
        {
            var a = new BeholderReferenceWindow(BeholderReferenceWindow.Page.Hints, english, 1);
            var contents = (DockPanel)a.Content;
            var actions = (WrapPanel)contents.Children[1];
            var reveal = (Button)actions.Children[0];
            var output = (TextBlock)((ScrollViewer)contents.Children[2]).Content;
            static void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            foreach (var level in Enumerable.Range(1, 12))
            {
                a.SetLevel(level);
                var chapter = BeholderReferenceWindow.Chapters[level - 1];
                Need(reveal.IsEnabled && !output.Text.Contains(chapter.Route.Text(english)), "Area changes must reset spoilers.");
                Click(reveal);
                Need(output.Text.EndsWith(chapter.Nudge.Text(english)), "Wrong first hint.");
                Click(reveal);
                Need(output.Text.EndsWith(chapter.Clue.Text(english)), "Wrong second hint.");
                Click(reveal);
                Need(!reveal.IsEnabled && output.Text.EndsWith(chapter.Route.Text(english)), "Wrong third hint.");
            }
            a.Close();

            var w = new BeholderReferenceWindow(BeholderReferenceWindow.Page.Walkthrough, english, 4);
            var panels = (DockPanel)w.Content;
            var chapters = (ListBox)panels.Children[2];
            var chapterText = (TextBlock)((ScrollViewer)panels.Children[3]).Content;
            var show = (Button)((WrapPanel)panels.Children[1]).Children[0];
            Need(chapters.Items.Count == 12 && chapters.SelectedIndex == 3, "Wrong chapter list or current level.");
            Click(show);
            Need(chapterText.Text.EndsWith(BeholderReferenceWindow.Chapters[3].Route.Text(english)), "Chapter did not reveal.");
            chapters.SelectedIndex = 0;
            Need(show.IsEnabled && !chapterText.Text.Contains(BeholderReferenceWindow.Chapters[0].Route.Text(english)), "A different chapter must stay hidden.");
            w.Close();

            var i = new BeholderReferenceWindow(BeholderReferenceWindow.Page.Items, english, 0);
            panels = (DockPanel)i.Content;
            var items = (ListBox)panels.Children[2];
            var itemText = (TextBlock)((StackPanel)((ScrollViewer)panels.Children[3]).Content).Children[1];
            Need(items.Items.Count == 14, "Missing Beholder item entries.");
            foreach (var item in BeholderReferenceWindow.Items)
            {
                items.SelectedItem = item.Name.Text(english);
                Need(itemText.Text == item.Description.Text(english), "Wrong game item description.");
            }
            i.Close();
        }
    }

    private static void VerifyMythDrannorReference()
    {
        foreach (bool english in new[] { false, true })
        {
            var book = new BeholderReferenceWindow(BeholderReferenceWindow.Page.Walkthrough, english, 14, mythDrannor: true);
            var view = (DockPanel)book.Content;
            var options = (WrapPanel)view.Children[1];
            var chapters = (ListBox)view.Children[2];
            var response = (TextBlock)((ScrollViewer)view.Children[3]).Content;
            var reveal = (Button)options.Children[0];
            Need(book.Title.StartsWith("Eye of the Beholder III:", StringComparison.Ordinal) &&
                chapters.SelectedIndex == -1 && chapters.Items.Count == 14 && options.Children.Count == 5,
                "The EOB III book needs 14 chapters and separate original PDF actions.");
            for (int i = 0; i < 14; i++)
            {
                chapters.SelectedIndex = i;
                string solution = MythDrannorReference.Chapters[i].Route.Text(english);
                Need(!response.Text.Contains(solution), "A chapter spoiler leaked.");
                reveal.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Need(response.Text.EndsWith(solution), "The selected chapter did not render.");
            }
            book.Close();
            var hints = new BeholderReferenceWindow(BeholderReferenceWindow.Page.Hints, english, 2, mythDrannor: true);
            view = (DockPanel)hints.Content;
            options = (WrapPanel)view.Children[1];
            response = (TextBlock)((ScrollViewer)view.Children[3]).Content;
            var areas = (ListBox)view.Children[2];
            areas.SelectedIndex = 1;
            reveal = (Button)options.Children[0];
            for (int i = 0; i < 3; i++) reveal.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Need(response.Text.EndsWith(MythDrannorReference.Chapters[1].Route.Text(english)) &&
                ((Button)options.Children[1]).Visibility == Visibility.Collapsed, "Wrong EOB III hint or inherited EOB I map anchor.");
            areas.SelectedIndex = 3;
            Need(reveal.IsEnabled && !response.Text.Contains(MythDrannorReference.Chapters[3].Route.Text(english)),
                "Changing areas should hide earlier spoilers.");
            hints.Close();

            var item = new BeholderReferenceWindow(BeholderReferenceWindow.Page.Items, english, 1, mythDrannor: true);
            view = (DockPanel)item.Content;
            var entries = (ListBox)view.Children[2];
            var itemText = (TextBlock)((StackPanel)((ScrollViewer)view.Children[3]).Content).Children[1];
            Need(entries.Items.Count == MythDrannorReference.Items.Length && entries.Items.Count >= 70,
                "The EOB III item reference lost catalogue coverage.");
            Need(entries.Items.Cast<string>().Distinct(StringComparer.OrdinalIgnoreCase).Count() == entries.Items.Count,
                "Duplicate EOB III item title in this language.");
            foreach (string representative in english
                ? new[] { "Axe +2", "Rod of Restoration", "Ring of Trobriand", "Holy symbol (good)", "Sun Mask" }
                : new[] { "Axt +2", "Stab der Wiederherstellung", "Ring des Trobriand", "Heiliges Symbol (gut)", "Sonnenmaske" })
                Need(entries.Items.Contains(representative), "Missing representative EOB III item: " + representative);
            foreach (var row in MythDrannorReference.Items)
            {
                entries.SelectedItem = row.Name.Text(english);
                Need(itemText.Text == row.Description.Text(english), "Wrong EOB III item description.");
            }
            item.Close();
        }
    }

    private static void Need(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
