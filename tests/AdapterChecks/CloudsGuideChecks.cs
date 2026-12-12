#nullable enable
using System.Collections;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class CloudsGuideChecks
{
    internal static void Run()
    {
        Sta(() =>
        {
            foreach (bool english in new[] { false, true })
            {
                var guide = new CloudsGuideWindow(english, 28);
                Inspect(guide, english);
                guide.SetArea(45);
                var cave = Panel(guide, 1).Children.OfType<Expander>().Single();
                Need(!cave.IsExpanded, "new area resets spoilers");
                var hint = (StackPanel)cave.Content;
                Press(hint.Children.OfType<Button>().Single());
                Press(hint.Children.OfType<Button>().Last());
                Need(hint.Children.OfType<TextBlock>().Last().Text.Contains("300"), "tower key price is only in the final hint");
                guide.SetArea(284);
                Need(!Panel(guide, 1).Children.OfType<Expander>().Any(), "Darkside does not inherit Cloudside hints");
                guide.Close();

                var dark = new CloudsGuideWindow(english, 285, darkside: true, combined: true);
                var standalone = new CloudsGuideWindow(english, 285, darkside: true);
                try
                {
                    Need(((TabControl)standalone.Content).Items.Count == 4, "standalone must not suggest combined travel");
                    Need(Panel(dark, 2).Children.OfType<Expander>().Count() == 6 &&
                        Panel(dark, 2).Children.OfType<Expander>().All(c => !c.IsExpanded),
                        "Darkside has six spoiler-closed chapters");
                    var reference = Panel(dark,4);
                    var find = reference.Children.OfType<TextBox>().Single();
                    var items = reference.Children.OfType<CheckBox>().Single();
                    var results = reference.Children.OfType<StackPanel>().Single();
                    find.Text = english ? "Schweben" : "Levitate";
                    var spell = results.Children.OfType<Expander>().Single();
                    Need(!spell.IsExpanded && ((TextBlock)spell.Content).Text.Contains("5"), "bilingual spell search shows a verified cost");
                    find.Text = "Soul Box";
                    Need(!results.Children.OfType<Expander>().Any(), "search never overrides quest spoilers");
                    items.IsChecked = true;
                    Need(results.Children.OfType<Expander>().Count()==1,"explicit opt-in reveals the side-specific item");
                    find.Text = "Xeen Slayer Sword";
                    Need(!results.Children.OfType<Expander>().Any(),"Cloudside quest items do not leak into Darkside");
                    var travel = Panel(dark, 3);
                    Need(travel.Children.OfType<TextBlock>().Single().Text.Contains(english ? "Ctrl+F4" : "Strg+F4"), "the CD prompt has a localized instruction");
                    var ending = travel.Children.OfType<Expander>().Single();
                    var text = ((TextBlock)ending.Content).Text;
                    Need(!ending.IsExpanded && text.Contains(english ? "corners" : "Ecken") &&
                        text.Contains(english ? "5 a.m." : "5 Uhr") && text.Contains(english ? "Sleepers" : "Elementarschläfer") &&
                        text.Contains(english ? "click the pyramid" : "Klicke die Pyramide") &&
                        text.Contains(english ? "Dragon Pharaoh" : "Drachenpharao"),
                        "the combined ending is opt-in and explains the devices, sleepers and dawn hazard");
                }
                finally { dark.Close(); standalone.Close(); }
            }
            Need(CloudsGuideWindow.IsCloudside(28) && CloudsGuideWindow.IsCloudside(512) &&
                !CloudsGuideWindow.IsCloudside(284) && !CloudsGuideWindow.IsCloudside(513), "edition-safe side separation");
        });
        Console.WriteLine("PASS DE/EN Clouds, Darkside and combined guide, opt-in spoilers, three-stage hints, edition isolation.");
    }

    internal static void Live()
    {
        Sta(() =>
        {
            var window = new MainWindow(Path.Combine(Path.GetTempPath(), "clouds-qa-" + Guid.NewGuid(), "preferences.json"));
            try
            {
                var map = (MapCanvas)window.FindName("Overview");
                var menu = (Button)window.FindName("GameOptionsButton");
                var guideEntry = (Button)window.FindName("BookOneGuideButton");
                var language = (ComboBox)window.FindName("UiLanguagePicker");
                window.Show();
                Wait(() => map.Map is { Level: 28 } && map.Party >= 0, "native Vertigo is the live map");
                CloudsGuideWindow OpenGuide()
                {
                    if (!guideEntry.IsVisible) Press(menu);
                    Need(guideEntry.IsVisible, "the native Cloudside exposes the Companion guide");
                    Press(guideEntry);
                    return window.OwnedWindows.OfType<CloudsGuideWindow>().Single();
                }
                var guide = OpenGuide();
                Inspect(guide, true);
                language.SelectedIndex = 0;
                Wait(() => !window.OwnedWindows.OfType<CloudsGuideWindow>().Any(), "language change discards old guide");
                Inspect(OpenGuide(), false);
            }
            finally { window.Close(); }
        });
        Console.WriteLine("PASS native Vertigo with real Companion guide in both UI languages.");
    }

    internal static void LiveBothSides()
    {
        Sta(() =>
        {
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            var window = new MainWindow(Path.Combine(Path.GetTempPath(), "xeen-both-qa-" + Guid.NewGuid(), "preferences.json"));
            try
            {
                var map = (MapCanvas)window.FindName("Overview");
                var menu = (Button)window.FindName("GameOptionsButton");
                var entry = (Button)window.FindName("BookOneGuideButton");
                CloudsGuideWindow OpenGuide()
                {
                    if (!entry.IsVisible) Press(menu);
                    Need(entry.IsVisible, "native side exposes its game guide");
                    Press(entry);
                    return window.OwnedWindows.OfType<CloudsGuideWindow>().Single();
                }
                window.Show();
                WaitForTransition(() => map.Map is { Level: XeenSession.CloudsideSurface } && map.Party == 3640,
                    "live Cloudside at the Vertigo pyramid");
                var cloud = OpenGuide();
                Need(!cloud.IsDark && ((TabControl)cloud.Content).Items.Count == 5, "Cloudside and separate World travel tab");
                Console.WriteLine("READY: use the native Cloudside pyramid to travel to Castleview.");
                WaitForTransition(() => map.Map is { Level: 285 } && map.Party == 345 && !cloud.IsVisible,
                    "native Darkside arrival switches the live map and closes the old Clouds guide");
                var dark = OpenGuide();
                Need(dark.IsDark && dark.Title.Contains("Darkside") && Panel(dark, 2).Children.OfType<Expander>().Count() == 6,
                    "Darkside exposes its own campaign only");
                var hint = (StackPanel)Panel(dark, 1).Children.OfType<Expander>().Single().Content;
                Need(hint.Children.Count == 1, "Castleview hint starts without solution");
                Press(hint.Children.OfType<Button>().Single());
                Press(hint.Children.OfType<Button>().Last());
                Need(hint.Children.OfType<TextBlock>().Last().Text.Contains("Onyx Necklace"), "Castleview hint is not a Clouds hint");
                Console.WriteLine("READY: use the return pyramid in Castleview.");
                WaitForTransition(() => map.Map is { Level: XeenSession.CloudsideSurface } && map.Party == 3640 && !dark.IsVisible,
                    "native return restores Cloudside and removes the Darkside guide");
                Need(!OpenGuide().IsDark, "route switches back without reopening the app");
            }
            finally { window.Close(); }
        });
        Console.WriteLine("PASS World of Xeen: Cloudside -> Darkside -> Cloudside, two guide contexts, same Companion.");
        static void WaitForTransition(Func<bool> done, string reason)
        {
            var frame = new DispatcherFrame();
            var clock = Stopwatch.StartNew();
            var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
            timer.Tick += (_, _) => { if (done() || clock.Elapsed.TotalSeconds > 120) frame.Continue = false; };
            timer.Start(); Dispatcher.PushFrame(frame); timer.Stop();
            Need(done(), reason);
        }
    }

    internal static void LiveStandalone(int cloudPid, int darkPid)
    {
        Sta(() =>
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            using var cloud = Process.GetProcessById(cloudPid);
            using var dark = Process.GetProcessById(darkPid);
            var window = new MainWindow(Path.Combine(Path.GetTempPath(),"xeen-solo-qa-"+Guid.NewGuid(),"preferences.json"))
                { ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual,
                  Left = Math.Max(520, SystemParameters.WorkArea.Right - 700), Top = 30, Width = 650, Height = 680 };
            window.Show();
            try
            {
                var type = typeof(MainWindow);
                var field = type.GetField("session",Hidden)!;
                var change = type.GetMethod("SwitchGameScope",Hidden)!;
                object kind = Enum.Parse(type.GetField("game",Hidden)!.FieldType,"Xeen");
                var map = (MapCanvas)window.FindName("Overview");
                var menu = (Button)window.FindName("GameOptionsButton");
                var guideButton = (Button)window.FindName("BookOneGuideButton");
                var library = (Button)window.FindName("LibraryButton");
                var language = (ComboBox)window.FindName("UiLanguagePicker");
                foreach (var (process,edition,level) in new[] {
                    (cloud,XeenSession.Edition.Clouds,28), (dark,XeenSession.Edition.Darkside,285)
                })
                {
                    var source = XeenSession.TryConnect(process) ?? throw new InvalidOperationException("Not a recognized " + edition);
                    Need(source.GameEdition == edition && !source.IsCombined,"exact standalone title");
                    (field.GetValue(window) as IDisposable)?.Dispose();
                    field.SetValue(window,source);
                    change.Invoke(window,[kind,edition]);
                    Wait(() => map.Map?.Level == level && map.Party >= 0,"standalone starting city");
                    var prefs = type.GetProperty("CurrentExploration",Hidden)!.GetValue(window);
                    Need(prefs != null && type.GetProperty("ClassicExplorationKey",Hidden)!.GetValue(window)!.Equals("XeenStandalone"+edition),
                        "independent archive scope");
                    foreach (bool english in new[] { false, true })
                    {
                        language.SelectedIndex = english ? 1 : 0;
                        if (!guideButton.IsVisible) Press(menu);
                        Press(guideButton);
                        var guide = window.OwnedWindows.OfType<CloudsGuideWindow>().Single();
                        Need(guide.English == english && guide.IsDark == (edition == XeenSession.Edition.Darkside) &&
                            ((TabControl)guide.Content).Items.Count == 4, "localized guide with no combined travel tab");
                        Need(Panel(guide,1).Children.OfType<Expander>().Any(), "starting area has spoiler hints");
                        var reference = Panel(guide,3);
                        var search = reference.Children.OfType<TextBox>().Single();
                        var results = reference.Children.OfType<StackPanel>().Single();
                        var spoilers = reference.Children.OfType<CheckBox>().Single();
                        search.Text = english ? "Schweben" : "Levitate";
                        var spell = results.Children.OfType<Expander>().Single();
                        Need(((TextBlock)spell.Content).Text.Contains(english ? "5 spell points" : "5 Zauberpunkte"),
                            "effect and localized cost via bilingual search");
                        search.Text = edition == XeenSession.Edition.Clouds ? "Xeen Slayer Sword" : "Soul Box";
                        Need(!results.Children.OfType<Expander>().Any(),"standalone reference does not reveal quest inventory");
                        spoilers.IsChecked = true;
                        Need(results.Children.OfType<Expander>().Count() == 1, "correct standalone quest item after opt-in");
                        search.Text = edition == XeenSession.Edition.Clouds ? "Soul Box" : "Xeen Slayer Sword";
                        Need(!results.Children.OfType<Expander>().Any(),"opposite campaign quest item is excluded");
                        guide.Close();
                    }
                    Exception? error = null;
                    window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
                    {
                        var picker = window.OwnedWindows.OfType<MapLibraryWindow>().Single();
                        try
                        {
                            var panel = (DockPanel)picker.Content;
                            var list = panel.Children.OfType<ListBox>().Single();
                            var toggle = panel.Children.OfType<StackPanel>().SelectMany(p => p.Children.OfType<CheckBox>())
                                .Single(c => c.Name == "ShowReferenceMaps");
                            toggle.IsChecked = true;
                            var rows = list.Items.Cast<MapLibraryWindow.Entry>().ToArray();
                            Need(rows.Length > 10 && rows.All(e => XeenSession.IncludesLevel(edition,e.Level))
                                && rows.Any(e => e.Explored && e.Level == level), "library only includes the correct side");
                        }
                        catch(Exception ex) {error=ex;}
                        finally {picker.Close();}
                    });
                    Press(library);
                    if (error != null) throw error;
                    Console.WriteLine($"PASS {edition}: native city {level}, edition archive, bilingual standalone hints and catalogs, side-only library.");
                }
            }
            finally {window.Close();}
        });
    }

    internal static void LiveLibrary()
    {
        Sta(() =>
        {
            var window = new MainWindow(Path.Combine(Path.GetTempPath(), "xeen-library-qa-" + Guid.NewGuid(), "preferences.json"));
            try
            {
                var map = (MapCanvas)window.FindName("Overview");
                var library = (Button)window.FindName("LibraryButton");
                var back = (Button)window.FindName("DemoButton");
                var language = (ComboBox)window.FindName("UiLanguagePicker");
                window.Show();
                Wait(() => map.Map is { Level: 28 or 285, Tiles.Count: > 0 } && map.Party >= 0, "native Vertigo or Castleview is the live map");
                var active = map.Map!;
                int currentLevel = active.Level;
                int previewLevel = currentLevel == 28 ? XeenSession.DarksideSurface : XeenSession.CloudsideSurface;
                var original = active.Tiles.ToHashSet();
                int originalParty = map.Party;
                foreach (bool english in new[] { false, true })
                {
                    language.SelectedIndex = english ? 1 : 0;
                    Exception? error = null;
                    window.Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, () =>
                    {
                        var picker = window.OwnedWindows.OfType<MapLibraryWindow>().Single();
                        try
                        {
                            var panel = (DockPanel)picker.Content;
                            var list = panel.Children.OfType<ListBox>().Single();
                            var filters = panel.Children.OfType<StackPanel>().Single();
                            var search = filters.Children.OfType<TextBox>().Single();
                            var toggle = filters.Children.OfType<CheckBox>().Single(c => c.Name == "ShowReferenceMaps");
                            Need(list.Items.Cast<MapLibraryWindow.Entry>().All(e => e.Explored) &&
                                list.Items.Cast<MapLibraryWindow.Entry>().Any(e => e.Level == currentLevel), "only explored entries are shown initially");
                            search.Text = english ? "Oberwelt" : "Overworld";
                            toggle.IsChecked = true;
                            var choices = list.Items.Cast<MapLibraryWindow.Entry>().Where(e => !e.Explored).ToArray();
                            var cloud = choices.Single(e => e.Level == XeenSession.CloudsideSurface);
                            var dark = choices.Single(e => e.Level == XeenSession.DarksideSurface);
                            Need(cloud.Label.Contains(english ? "Cloudside · Overworld" : "Cloudside · Oberwelt") &&
                                dark.Label.Contains(english ? "Darkside · Overworld" : "Darkside · Oberwelt"),
                                "surface labels follow UI locale; searching by the other language works");
                            list.SelectedItem = previewLevel == dark.Level ? dark : cloud;
                            Press(panel.Children.OfType<DockPanel>().Single().Children.OfType<Button>().Single());
                        }
                        catch (Exception ex) { error = ex; picker.Close(); }
                    });
                    Press(library);
                    if (error != null) throw error;
                    Need(map.Map?.Level == previewLevel && map.Party < 0 && active.Tiles.SetEquals(original),
                        "a reference preview must not carry the party or reveal native exploration");
                    Press(back);
                    Wait(() => map.Map?.Level == currentLevel && map.Party == originalParty, "back to live restores the same party");
                    Need(map.Map!.Tiles.SetEquals(original), "reference preview changed the live explored tiles");
                }
            }
            finally { window.Close(); }
        });
        Console.WriteLine("PASS native Xeen city, explored-only default, bilingual reference search and return from the opposite-side preview.");
    }

    internal static void LiveDoor(int pid, int level, int block, int side)
    {
        Sta(() =>
        {
            var window = new MainWindow(Path.Combine(Path.GetTempPath(), "xeen-door-qa-" + Guid.NewGuid(), "preferences.json"))
                { ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual,
                  Left = Math.Max(520, SystemParameters.WorkArea.Right - 700), Top = 30,
                  Width = 650, Height = 680 };
            try
            {
                var canvas = (MapCanvas)window.FindName("Overview");
                const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var session = typeof(MainWindow).GetField("session", Hidden)!;
                var pulses = (IDictionary)typeof(MapCanvas).GetField("fixturePulses", Hidden)!.GetValue(canvas)!;
                using var process = Process.GetProcessById(pid);
                var scumm = XeenSession.TryConnect(process);
                if (scumm != null)
                {
                    session.SetValue(window,scumm);
                    var type = typeof(MainWindow);
                    object xeen = Enum.Parse(type.GetField("game",Hidden)!.FieldType,"Xeen");
                    type.GetMethod("SwitchGameScope",Hidden)!.Invoke(window,[xeen,scumm.GameEdition]);
                }
                window.Show();
                Wait(() => (session.GetValue(window) is DosBoxEobSession.XeenDosSession dos &&
                    dos.ProcessKey.StartsWith(pid+":",StringComparison.Ordinal) ||
                    scumm != null && ReferenceEquals(session.GetValue(window),scumm)) &&
                    canvas.Map is { } m && m.Level == level && m.Tiles.Contains(block) && m.Edge(block,side)==DungeonEdge.Door,
                    "the explored native edge must be a closed door");
                var toggle = (CheckBox)window.FindName("FixtureEffectsToggle");
                toggle.IsChecked = true;
                toggle.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
                canvas.Fit();
                var legend = new WrapPanel();
                canvas.PopulateLegend(legend, MapCanvas.ObservedSymbols(canvas.Map!));
                Need(legend.Children.Count>0 && pulses.Count==0, "observed door is in the legend and has no startup pulse");
                Console.WriteLine($"READY: open the native door at {level}/{block}/{side}.");
                Wait(() => pulses.Count==1, "one animation on the physical door, not one per face", 80);
                Wait(() => pulses.Count==0, "animation settles and is not replayed");
                Need(canvas.Map!.Edge(block,side)==(level==285 || scumm != null ? DungeonEdge.Door : DungeonEdge.DoorOpen),
                    "the native persistent state remains correct after animation");
                Need(level!=285 || canvas.Party==(side==1 ? block+1 : block-1), "party passed the actual Castleview threshold");
            }
            finally {window.Close();}
        });
        Console.WriteLine("PASS native Xeen door, explored legend and exactly one animation.");
    }

    internal static void Doors(int pid)
    {
        using var process = Process.GetProcessById(pid);
        using IEobLiveSession session = (IEobLiveSession?)DosBoxEobSession.XeenDosSession.Connect(process) ?? XeenSession.TryConnect(process) ?? throw new InvalidOperationException("No supported Xeen process.");
        Need(session.TryReadMap(out var pos, out var geo) && !XeenSession.IsSurface(pos.Level), "requires native interior");
        var reference = MapBookImport.LoadXeenMaps()[pos.Level];
        int[] dx = [0,1,0,-1], dy = [-1,0,1,0];
        var q = new Queue<(int X, int Y, int D, string Keys)>();
        var seen = new HashSet<(int,int,int)>();
        q.Enqueue((pos.Block%32,pos.Block/32,(int)pos.Facing,""));
        int n=0;
        while(q.TryDequeue(out var a) && n<8)
        {
            if(!seen.Add((a.X,a.Y,a.D))) continue;
            int block=a.Y*32+a.X;
            var edge=geo.EdgeAt(new(a.X,a.Y),(DungeonFacing)a.D);
            if(reference.SavedEdges.GetValueOrDefault(block*4+a.D)==DungeonEdge.Door)
            {
                Console.WriteLine($"{pos.Level}/{block}/{a.D} {edge}: {a.Keys.Trim()}");n++;
            }
            q.Enqueue((a.X,a.Y,(a.D+1)%4,a.Keys+" Right"));
            q.Enqueue((a.X,a.Y,(a.D+3)%4,a.Keys+" Left"));
            int x=a.X+dx[a.D],y=a.Y+dy[a.D];
            if(x is >=0 and <32 && y is >=0 and <32 && edge is DungeonEdge.Open or DungeonEdge.DoorOpen)
                q.Enqueue((x,y,a.D,a.Keys+" Up"));
        }
    }

    internal static void Route(int pid, int tx, int ty)
    {
        using var process = Process.GetProcessById(pid);
        using IEobLiveSession session = (IEobLiveSession?)DosBoxEobSession.XeenDosSession.Connect(process) ?? XeenSession.TryConnect(process) ?? throw new InvalidOperationException("No supported Xeen process.");
        Need(session.TryReadMap(out var pos, out var geo) && !XeenSession.IsSurface(pos.Level), "requires a native interior map");
        Console.WriteLine($"{pos.Level}: {pos.Block % 32},{pos.Block / 32} {pos.Facing}");
        var q = new Queue<(int X, int Y, int D, string Keys)>();
        var closest = (Dist: int.MaxValue, X: -1, Y: -1, D: -1, Keys: "");
        var seen = new HashSet<(int, int, int)>();
        int[] dx = [0,1,0,-1], dy = [-1,0,1,0];
        q.Enqueue((pos.Block % 32, pos.Block / 32, (int)pos.Facing, ""));
        while (q.TryDequeue(out var a))
        {
            if (!seen.Add((a.X,a.Y,a.D))) continue;
            if (Math.Abs(a.X-tx)+Math.Abs(a.Y-ty) < closest.Dist) closest = (Math.Abs(a.X-tx)+Math.Abs(a.Y-ty),a.X,a.Y,a.D,a.Keys);
            if (a.X == tx && a.Y == ty) { Console.WriteLine(a.Keys.Trim()); return; }
            q.Enqueue((a.X,a.Y,(a.D+1)%4,a.Keys+" Right"));
            q.Enqueue((a.X,a.Y,(a.D+3)%4,a.Keys+" Left"));
            int x = a.X+dx[a.D], y = a.Y+dy[a.D];
            if (x is >= 0 and < 32 && y is >= 0 and < 32 &&
                geo.EdgeAt(new(a.X,a.Y),(DungeonFacing)a.D) is DungeonEdge.Open or DungeonEdge.DoorOpen or DungeonEdge.Door)
                q.Enqueue((x,y,a.D,a.Keys+" Up"));
        }
        Console.WriteLine($"Closest reachable: {closest.X},{closest.Y} {(DungeonFacing)closest.D}: {closest.Keys.Trim()}");
    }

    private static void Inspect(CloudsGuideWindow guide, bool english)
    {
        Need(guide.English == english, "requested UI language");
        var topic = Panel(guide, 1).Children.OfType<Expander>().Single();
        var chapters = Panel(guide, 2).Children.OfType<Expander>().ToArray();
        Need(chapters.Length == 7 && chapters.All(c => !c.IsExpanded), "walkthrough is separate and spoiler-closed");
        Need(!topic.IsExpanded, "hint is not revealed automatically");
        topic.IsExpanded = true;
        var hint = (StackPanel)topic.Content;
        Need(hint.Children.Count == 1, "no answer before asking");
        Press(hint.Children.OfType<Button>().Single());
        Need(hint.Children.Count == 3 && hint.Children.OfType<TextBlock>().Single().Text.Contains("Gunther"), "second stage gives only direction");
        Press(hint.Children.OfType<Button>().Last());
        Need(hint.Children.OfType<TextBlock>().Last().Text.Contains(english ? "invoice" : "Rechnung"), "final stage explains the evidence");
    }
    private static StackPanel Panel(CloudsGuideWindow guide, int index) =>
        (StackPanel)((ScrollViewer)((TabItem)((TabControl)guide.Content).Items[index]).Content).Content;
    private static void Press(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
    private static void Need(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    private static void Sta(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() => { try { action(); } catch (Exception e) { error = e; } });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw new InvalidOperationException("Cloudside guide check failed.", error);
    }
    private static void Wait(Func<bool> done, string message, int seconds = 15)
    {
        var frame = new DispatcherFrame();
        var clock = Stopwatch.StartNew();
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(70) };
        t.Tick += (_, _) => { if (done() || clock.Elapsed.TotalSeconds > seconds) frame.Continue = false; };
        t.Start(); Dispatcher.PushFrame(frame); t.Stop();
        Need(done(), message);
    }
}
