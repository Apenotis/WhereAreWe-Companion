#nullable enable
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

if (args is ["xeen-dos"]) { XeenDosChecks.Decode(); return; }
if (args is ["xeen-dos-watch", var xeenDosLog, var xeenDosSeconds, var xeenDosPrefs])
{ XeenDosChecks.Watch(xeenDosLog,int.Parse(xeenDosSeconds),xeenDosPrefs); return; }

if (args is ["lore-rewind-live-watch", var loreRewindLog, var loreRewindSeconds, var loreRewindPrefs])
{
    DsaSwitchLiveChecks.WatchLore(loreRewindLog, int.Parse(loreRewindSeconds), loreRewindPrefs);
    return;
}

if (args is ["dsa-switch-live", var switchLog, var switchSeconds, var switchPrefs])
{
    DsaSwitchLiveChecks.Watch(switchLog, int.Parse(switchSeconds), switchPrefs);
    return;
}

if (args is ["grimrock-response"])
{
    GrimrockResponseChecks.Run();
    return;
}

if (args is ["grimrock2-live-watch", var g2Log]) { GrimrockLiveWindowChecks.Run(g2Log); return; }
if (args is ["grimrock-zoom"]) { GrimrockZoomChecks.Run(); return; }

if (args is ["grimrock-saved-window", var grimFixtureRoot, var grimWindowReport]) { GrimrockSavedWindowChecks.Run(grimFixtureRoot, grimWindowReport); return; }
if (args is ["grimrock-timing"]) { GrimrockTimingChecks.Run(); return; }

if (args is ["book-one-ui-watch", var bookOneLog, var bookOneSeconds]) { AesopGogChecks.WatchWindow(bookOneLog, int.Parse(bookOneSeconds),mapGame:"BookOne"); return; }
if (args is ["book-one"]) { BookOneChecks.Run(); return; }
if (args is ["book-one-live"]) { BookOneChecks.Live(); return; }

if (args is ["eob-dos-exploration"]) { EobDosLoadMatchChecks.Run(); EobDosLoadMatchChecks.VerifyReloadPipeline(); EobDosExplorationChecks.Run(); return; }
if (args is ["eob2-load-duplicate", var nativeTemp, var nativeFirst, var nativeSecond]) { EobDosLoadMatchChecks.VerifyEob2Duplicate(nativeTemp, nativeFirst, nativeSecond); return; }
if (args is ["eob-dos-native-save", var eobPart, var eobSave]) { EobDosExplorationChecks.VerifyNativeSave(eobSave, eobPart == "2"); return; }
if (args is ["aesop-gog-slot-signal"]) { AesopGogSlotSignalChecks.Run(); return; }
if (args is ["aesop-gog-profile", var gogArchive]) { AesopGogChecks.Profile(gogArchive); return; }
if (args is ["beholder-ui-watch", var beholderLog, var beholderSeconds]) { AesopGogChecks.WatchWindow(beholderLog, int.Parse(beholderSeconds),mapGame:"Beholder"); return; }
if (args is ["mm3-ui-watch", var mm3Log, var mm3Seconds]) { AesopGogChecks.WatchWindow(mm3Log, int.Parse(mm3Seconds),mapGame:"Mm3"); return; }
if (args is ["xeen-ui-watch", var xeenLog, var xeenSeconds]) { AesopGogChecks.WatchWindow(xeenLog, int.Parse(xeenSeconds),mapGame:"Xeen"); return; }
if (args is ["gates-ui-watch", var gatesUiLog, var gatesUiSeconds]) { AesopGogChecks.WatchWindow(gatesUiLog, int.Parse(gatesUiSeconds),mapGame:"Gates"); return; }
if (args is ["aesop-gog-tiles-watch", var aesopTileLog, var aesopTileSeconds]) { AesopGogChecks.WatchWindow(aesopTileLog, int.Parse(aesopTileSeconds),mapGame:"MythDrannor"); return; }
if (args is ["eob2-ui-save-replay", var eob2ReplayLog, var eob2ReplayPrefs, var replaySave]) { AesopGogChecks.WatchWindow(eob2ReplayLog, 10, "DarkMoon", eob2ReplayPrefs, replaySave); return; }
if (args is ["eob2-live-slot-probe", var slotPid])
{
    System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
    using var p = System.Diagnostics.Process.GetProcessById(int.Parse(slotPid));
    using var dos = DosBoxEobSession.TryConnectDarkMoon(p) ?? throw new InvalidOperationException("No live EOB 2.");
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var type = typeof(DosBoxEobSession);
    var process = type.GetField("process", Hidden)!.GetValue(dos);
    var origin = (long)type.GetField("dataSegment", Hidden)!.GetValue(dos)!;
    var eobProbeLayout = (DosEobLayout)type.GetField("layout", Hidden)!.GetValue(dos)!;
    var read = type.GetMethod("Read", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic, null,
        [typeof(Microsoft.Win32.SafeHandles.SafeProcessHandle), typeof(long), typeof(byte[])], null)!;
    var data = new byte[DosEobSnapshot.DataSegmentSize];
    if (read.Invoke(null, [process, origin, data]) is not true) throw new InvalidOperationException("Cannot read guest data segment.");
    Console.WriteLine($"German layout: {ReferenceEquals(eobProbeLayout, DosEobLayout.DarkMoonGerman)}");
    if (ReferenceEquals(eobProbeLayout, DosEobLayout.DarkMoonGerman))
        Console.WriteLine($"Formatted-name shape: {Convert.ToHexString(data.AsSpan(0xe6fa, 13))}");
    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(
                 System.Text.Encoding.ASCII.GetString(data), @"EOBDATA[0-5]\.SAV\x00", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
        Console.WriteLine($"DOS name at {m.Index:x}: {m.Value.TrimEnd('\0')}");
    return;
}
if (args is ["eob2-gog-en-live-probe", var enPid])
{
    System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
    using var p = System.Diagnostics.Process.GetProcessById(int.Parse(enPid));
    using var dos = DosBoxEobSession.TryConnectDarkMoon(p) ?? throw new InvalidOperationException("No live EOB 2.");
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    var type = typeof(DosBoxEobSession);
    if (!ReferenceEquals(type.GetField("layout", Hidden)!.GetValue(dos), DosEobLayout.DarkMoonGogEnglish) ||
        dos.ClassicReloadObserver == null || !dos.TryReadMap(out var pos, out var geometry))
        throw new InvalidOperationException("English GOG live profile, reload observer or map not available.");
    var party = dos.ReadParty();
    var items = party.Select(dos.ReadPartyDetails).SelectMany(x => x?.Inventory ?? []).Select(x => x.Name).ToHashSet();
    if (pos.Level != 4 || pos.Block != 171 || party.Length != 4 ||
        party[0].Name != "PERICLES" || !items.Contains("Short sword") || !items.Contains("Iron Rations"))
        throw new InvalidOperationException("Expected English Quick Start position, party or inventory did not match.");
    Console.WriteLine("PASS English GOG 1.1: live mapper profile, geometry, Quick Start position, party and inventory.");
    return;
}
if (args is ["eob2-ui-save-watch", var eob2Log, var eob2Seconds, var eob2Prefs]) { AesopGogChecks.WatchWindow(eob2Log, int.Parse(eob2Seconds), "DarkMoon", eob2Prefs); return; }
if (args is ["aesop-gog-ui-watch", var uiLog, var uiSeconds]) { AesopGogChecks.WatchWindow(uiLog, int.Parse(uiSeconds)); return; }
if (args is ["darkmoon-ui-watch", var darkMoonLog, var darkMoonSeconds]) { AesopGogChecks.WatchWindow(darkMoonLog, int.Parse(darkMoonSeconds),mapGame:"DarkMoon"); return; }
if (args is ["eob-scumm-live", var eobPid, var eobTitle])
{
    using var eobProcess=System.Diagnostics.Process.GetProcessById(int.Parse(eobPid));
    using var eobSession=eobTitle=="2"?ScummVmLivePosition.TryConnectDarkMoon(eobProcess):ScummVmLivePosition.TryConnect(eobProcess);
    if(eobSession==null || !eobSession.TryReadMap(out var eobPosition,out var eobGeometry))
        throw new InvalidOperationException("No valid map in the selected ScummVM game.");
    int eobVisited=Enumerable.Range(0,1024).Count(eobGeometry.WasVisited);
    if(!eobGeometry.NativeVisitsAreCurrent)
        throw new InvalidOperationException("The selected live map does not provide authoritative exploration data.");
    Console.WriteLine($"PASS EOB {eobTitle}: level {eobPosition.Level}, tile {eobPosition.Block}, {eobPosition.Facing}, {eobVisited} explored tiles.");
    return;
}
if (args is ["aesop-live", var aesopPid]) { ReleaseSaveChecks.AesopLive(int.Parse(aesopPid)); return; }
if (args is ["underkeep-all-saves", var replaySaves, var replayCsv]) { UnderkeepReplayChecks.Run(replaySaves,replayCsv); return; }
if (args is ["underkeep-saved-doors", var doorFolder]) { ReleaseSaveChecks.UnderkeepSavedDoors(doorFolder); return; }
if (args is ["underkeep-save-pairs", var pairs]) { ReleaseSaveChecks.UnderkeepSavePairs(pairs); return; }
if (args is ["underkeep-live-menu", var uwMenu]) { GrimrockLiveWindowChecks.Run(uwMenu,true,true); return; }
if (args is ["underkeep-window-watch", var uwLog]) { GrimrockLiveWindowChecks.Run(uwLog,true); return; }
if (args is ["atmosphere-preview", var atmosphereOutput]) { AtmospherePreviewChecks.Run(atmosphereOutput); return; }
if (args is ["preset-relief", var reliefOutput]) { PresetReliefChecks.Run(reliefOutput); return; }
if (args is ["parchment-design", var paperImage, var paperCheck]) { ParchmentDesignChecks.Run(paperImage, paperCheck=="check"); return; }
if (args is ["limestone-zoom", var underkeepZoomSaves, var zoomMode]) { LimestoneZoomChecks.Run(underkeepZoomSaves, zoomMode=="check"); return; }
if (args is ["underkeep-passage-size", var passageOutput]) { UnderkeepPassageLayoutChecks.Run(passageOutput); return; }
if (args is ["underkeep-snapshot"]) { ReleaseSaveChecks.UnderkeepSnapshot(); return; }
if (args is ["underkeep-watch", var underPid, var underSaves, var watchSeconds])
{ ReleaseSaveChecks.UnderkeepWatch(int.Parse(underPid), underSaves, int.Parse(watchSeconds)); return; }
if (args is ["gates-record", var recordPid, var recordPath])
{ ReleaseSaveChecks.GatesRecord(int.Parse(recordPid),recordPath); return; }
if (args is ["gates-rewind", var olderGates, var laterGates, var restoredGates])
{ ReleaseSaveChecks.GatesRewind(olderGates,laterGates,restoredGates); return; }
if (args is ["gates-route", var gatesPid, var targetX, var targetY])
{ ReleaseSaveChecks.GatesRoute(int.Parse(gatesPid), int.Parse(targetX), int.Parse(targetY)); return; }

if (args is ["gates"]) { GatesChecks.Run(); return; }
if (args is ["gates-live"]) { GatesChecks.Live(); return; }

if (args is ["lands-of-lore", var dataFolder, .. var saves]) { LandsOfLoreChecks.Run(dataFolder,saves); return; }

if (args is ["lands-of-lore-live", var mode, var root]) { LandsOfLoreLiveChecks.Live(mode,root); return; }

if (args is ["lands-of-lore-live-ui", var kind]) { LandsOfLoreLiveChecks.VerifyWindow(kind); return; }

LandsOfLoreLiveChecks.DecodeDos();
if (args is ["lore-scumm-library", .. var expectedLoreAreas])
{ LandsOfLoreLiveChecks.VerifyWindow("scummvm",true,requiredAreas:expectedLoreAreas.Select(int.Parse).ToArray()); return; }
if (args is ["lands-of-lore-auto-ui", var detection]) { LandsOfLoreLiveChecks.VerifyWindow(detection,true); return; }

if (args is ["lands-of-lore-auto-fresh", var freshMode]) { LandsOfLoreLiveChecks.VerifyWindow(freshMode,true,true); return; }

if (args is ["lore-ui-transition",var ua,var ub,var uc,var ud,var uf])
{ LandsOfLoreLiveChecks.ObserveUiTransition(int.Parse(ua),int.Parse(ub),int.Parse(uc),int.Parse(ud),int.Parse(uf)); return; }
if (args is ["lore-observe-barrier",var br,var bp,var ba,var bt,var bs])
{ LandsOfLoreAreaMatrix.ObserveBarrier(br,int.Parse(bp),int.Parse(ba),int.Parse(bt),bool.Parse(bs)); return; }
if (args is ["lore-dos-watch",var watchedRoot,var watchedPid,var watchedPlan,var watchedReport,var watchedLang,var watchedSeconds])
{ LandsOfLoreAreaMatrix.WatchDos(watchedRoot,int.Parse(watchedPid),watchedPlan,watchedReport,watchedLang,int.Parse(watchedSeconds)); return; }
if (args is ["lore-area-observe",var am,var ar,var apid,var al,var at,var af])
{ LandsOfLoreAreaMatrix.Observe(am,ar,int.Parse(apid),int.Parse(al),int.Parse(at),int.Parse(af)); return; }
if (args is ["lore-scumm-matrix",var matrixRoot,var scummExe,var lab,var lang])
{ LandsOfLoreAreaMatrix.RunScumm(matrixRoot,scummExe,lab,lang); return; }
if (args is ["lands-of-lore-quest-objects", var questRoot]) { LandsOfLoreQuestObjectChecks.Run(questRoot); return; }
if (args is ["lore-dos-reload", var loreDosRoot]) { LandsOfLoreDosReloadChecks.Run(loreDosRoot); return; }
if (args is ["lands-of-lore-cd-areas", var cdRoot]) { LandsOfLoreSymbolChecks.AllCdAreas(cdRoot); return; }
if (args is ["lands-of-lore-localized-ui", var localeEngine, var locale])
{ LandsOfLoreLiveChecks.VerifyWindow(localeEngine,true,englishUi:locale=="en"); return; }
if (args is ["lands-of-lore-symbols", var gameData, .. var samples])
{
    LandsOfLoreSymbolChecks.Synthetic();
    LandsOfLoreSymbolChecks.Real(gameData,samples);
    return;
}

if (args is ["classic-help-and-tools", var loreRoot]) { ClassicHelpAndToolsChecks.Run(loreRoot); return; }
if (args is ["schick-help"]) { SchicksalsklingeChecks.SpellHelp(); return; }
if (args is ["schick-options"]) { SchicksalsklingeChecks.GameOptions(); return; }
if (args is ["riva-sewer-assets",var originalArchive]) { RivaSewerChecks.Run(originalArchive); return; }
if (args is ["riva-sewer-live-samples",var liveArchive,var closedTerrain,var openTerrain]) { RivaSewerChecks.LiveSamples(liveArchive,closedTerrain,openTerrain); return; }
if (args is ["riva-live"]) { RivaChecks.Live(); return; }
if (args is ["riva-area-live",var area] && int.TryParse(area,out int id)) { RivaChecks.Live(id); return; }
if (args is ["riva-translation-export",var archiveForTranslation,var exportPath])
{
    var keys=RivaWalkthrough.Chapters.SelectMany(c=>RivaWalkthrough.ReadChapter(archiveForTranslation,c))
        .SelectMany(s=>s.Paragraphs.Select(p=>p.Text).Prepend(s.Title))
        .Where(s=>s.Length>0).Distinct().ToDictionary(RivaGuideTranslation.Key);
    System.IO.File.WriteAllText(exportPath,System.Text.Json.JsonSerializer.Serialize(keys));
    Console.WriteLine(RivaGuideTranslation.CacheFile(archiveForTranslation));
    return;
}
if (args is ["riva-walkthrough",var hints]) { RivaWalkthroughChecks.Run(hints); return; }
if (args is ["riva-directory",var archive]) { RivaDirectoryChecks.Run(archive); return; }
if (args is ["riva-edition-assets",var englishArchive,var germanArchive])
{
    RivaEditionChecks.Run(englishArchive,germanArchive); return;
}
if (args is ["riva-help"]) { RivaHelpChecks.Run(); return; }
if(args is ["lore-live-inventory", var engineName,var gameRoot,var gameProcess,..var inventorySaves]) { LandsOfLoreItemChecks.LiveInventory(engineName,gameRoot,int.Parse(gameProcess),inventorySaves.FirstOrDefault()); return; }
if (args is ["lore-items", var itemRoot, var dosItemSave, var scummItemSave])
{ LandsOfLoreItemChecks.Run(itemRoot,dosItemSave,scummItemSave); return; }
if (args is ["star-check"]) { SternenschweifChecks.Synthetic(); return; }
if (args is ["star-help"]) { SternenschweifSpellChecks.Run(); return; }
if (args is ["star-guide", .. var docs]) { SternenschweifGuideChecks.Run(docs.FirstOrDefault()); return; }
if (args is ["star-live"]) { SternenschweifChecks.Live(); return; }
if (args is ["star-forge-live"]) { SternenschweifChecks.Live(expectForge:true); return; }
if (args is ["star-area-live",var areaText] && int.TryParse(areaText,out int areaId) &&
    SternenschweifDosLive.AreaFor(areaId<1000?areaId:0,areaId>=1000?areaId-1000:0) is {} starArea)
{
    SternenschweifChecks.Live(expected:starArea); return;
}
if (args is ["star-matrix-watch",var logfile])
{
    SternenschweifChecks.Watch(logfile); return;
}
if (args is ["blade-queue", var bladeRoot, var bladeEdition, var bladePlan]) { BladeParityChecks.LiveQueue(bladeRoot,bladeEdition,bladePlan); return; }
if (args is ["blade-live", var bladeId]) { BladeParityChecks.Live(int.Parse(bladeId)); return; }
if (args is ["blade-parity", var matrix]) { BladeParityChecks.Run(matrix); return; }
if (args is ["schick-check"]) { SchicksalsklingeChecks.Synthetic(); return; }
if (args is ["schick-live"]) { SchicksalsklingeChecks.Live(); return; }

if (args is ["schick-auto"]) { SchicksalsklingeChecks.VerifyAutomatic(); return; }

const string underkeepHash = "556F696519DB3A948F1EF1F37E4FDC23293C330D00D93399380DD2C3606055BA";
var profile = UnderkeepBuildProfile.Find(underkeepHash.ToLowerInvariant());
Require(profile is { SteamBuild: 26770834, MapStateRva: 0x43F630, LevelNameRva: 0x43F558,
    FogStateRva: 0x43F610, FogEntrySize: 20 }, "The validated Underkeep build must retain its layout.");
Require(UnderkeepBuildProfile.Find(new string('0', 64)) == null, "Unknown builds must not select a live profile.");
Require(profile!.FitsModule(0x43F630 + 28, 28, 12, 16), "The verified profile must fit its module.");
Require(!profile.FitsModule(0x43F630 + 27, 28, 12, 16), "All profiled reads must fit inside the module.");
Require(!(profile with { FogEntrySize = 4 }).FitsModule(0x43F630 + 28, 28, 12, 16),
    "A fog entry must contain two coordinates.");
Console.WriteLine("PASS Underkeep build selection and profile bounds.");

double nearScale = MapCanvas.FitTileSize(800, 560, 40, 40, detail: true);
Require(nearScale == 40 && nearScale == MapCanvas.FitTileSize(800, 560, 80, 100, detail: true),
    "Discovering remote areas must not shrink the close view.");
Require(MapCanvas.FitTileSize(800, 560, 80, 100, detail: false) == 5.6,
    "Fit must still display the entire discovered map.");
Console.WriteLine("PASS stable Underkeep close view and full map fit.");

var map = new LevelMap { Underkeep = true, CustomWidth = 3, CustomHeight = 3 };
map.Tiles.UnionWith([1, 4, 7]);

var layout = new Dictionary<object, object>
{
    ["tiles"] = new Dictionary<object, object>
    {
        [0] = Tile(1, 0, "mine_wall"),
        [1] = Tile(1, 2, "mine_wall_brace")
    },
    ["entities"] = new Dictionary<object, object>
    {
        [0] = Door(0)
    }
};

UnderkeepSave.ApplyLayout(layout, ["mine_wall", "mine_wall_brace"], new(), map, Block, default);
Require(map.Tiles.SetEquals([4]), "Solid wall fields must not be displayed as explored floor.");
Require(map.Edge(4, 0) == DungeonEdge.Wall && map.Edge(4, 2) == DungeonEdge.Wall,
    "The doorway must have both wall flanks.");
Require(map.Markers[4] == "UnderkeepDoorClosed", "Closed doors must have a closed marker.");
Require(map.UnderkeepDoorDirections[4] == DungeonFacing.East, "Door orientation must come from the layout.");

var savedLevel = new Dictionary<object, object>
{
    ["entities"] = new Dictionary<object, object> { [0] = Door(1) }
};
UnderkeepSave.ApplyLayout(layout, ["mine_wall", "mine_wall_brace"], savedLevel, map, Block, default);
Require(map.Markers[4] == "UnderkeepDoorOpen", "The saved state must override the layout state.");

Console.WriteLine("PASS Underkeep wall geometry, door orientation and saved door states.");

MarkerPaletteChecks.Run();

VerifyClassicReload();
Console.WriteLine("PASS classic same-save and different-save rollback, notes and archive, sector scope and AESOP fallback.");

static void VerifyClassicReload()
{
    static DungeonPosition Party(int level, int tile, int limit = DungeonPosition.LevelCount, int grid = 1024)
    {
        Require(DungeonPosition.TryDecode(level, tile, 0, out var result, limit, grid), "valid test position");
        return result;
    }

    static DungeonGeometry Snapshot(params int[] visited)
    {
        var data = new byte[DungeonGeometry.BlockDataSize];
        foreach (int block in visited)
            data[block * 12 + 8] = 2;
        return new DungeonGeometry(data, new byte[DungeonGeometry.WallFlagCount]);
    }

    var tracked = new LevelMap { Level = 1 };
    MainWindow.ApplyClassicVisitSnapshot(tracked, Party(1, 11), Snapshot(10), true, out _);
    Require(MainWindow.ApplyClassicVisitSnapshot(tracked, Party(1, 12), Snapshot(10), true, out bool rewound, 11)
        && !rewound && tracked.Tiles.SetEquals([10, 12]), "Unflagged party movement must not fake a save reload.");
    Require(!MainWindow.ApplyClassicVisitSnapshot(tracked, Party(1, 12), Snapshot(10), true, out _),
        "Identical snapshots must not request redraw.");

    const int world = XeenSession.CloudsideSurface;
    const int area = XeenSession.SurfaceWidth * XeenSession.SurfaceHeight;
    int first(int cell) => XeenSession.SurfaceBlock(1, cell);
    int second(int cell) => XeenSession.SurfaceBlock(2, cell);
    var exterior = new LevelMap { Level = world };
    DungeonGeometry Surface(params int[] tiles) => new(new byte[DungeonGeometry.BlockDataSize],
        new byte[DungeonGeometry.WallFlagCount]) { SurfaceVisited = new(tiles) };
    MainWindow.ApplyClassicVisitSnapshot(exterior, Party(world, first(0), world, area), Surface(first(0), first(1)), true, out _);
    MainWindow.ApplyClassicVisitSnapshot(exterior, Party(world, second(0), world, area), Surface(second(0), second(1)), true, out _);
    Require(MainWindow.ApplyClassicVisitSnapshot(exterior, Party(world, first(0), world, area), Surface(first(0)), true, out rewound)
        && rewound && exterior.Tiles.SetEquals([first(0), second(0), second(1)]),
        "An older snapshot replaces only its visible overworld sector and keeps separately observed sectors.");

    var aesop = new LevelMap { Level = 1 };
    aesop.Tiles.Add(100);
    MainWindow.ApplyClassicVisitSnapshot(aesop, Party(1, 101), Snapshot(), false, out rewound);
    Require(!rewound && aesop.Tiles.SetEquals([100, 101]), "Position-only adapters must not erase exploration.");

    Exception? failure = null;
    var ui = new Thread(() =>
    {
        string profile = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"mapper-reload-{Guid.NewGuid():N}.json");
        try
        {
            System.IO.File.WriteAllText(profile, """
                {"Maps":{"1":{"Width":32,"Tiles":[8,18],"Edges":{"72":1}},"3":{"Width":32,"Tiles":[30]}},"Notes":{"1:18":"remain after reload"}}
                """);
            var window = new MainWindow(profile);
            var view = (MapCanvas)window.FindName("Overview");
            window.ApplyClassicLiveSample(Party(1, 7), Snapshot());
            Require(view.Map?.Tiles.SetEquals([7]) == true, "A fresh run starts with just its observed entry tile.");
            window.ApplyClassicLiveSample(Party(1, 8), Snapshot(8));
            Require(view.Map?.Tiles.SetEquals([7, 8]) == true, "The first step must not erase the starting tile.");
            window.ApplyClassicLiveSample(Party(1, 9), Snapshot(8, 9));
            Require(view.Map?.Tiles.SetEquals([7, 8, 9]) == true, "The starting tile remains after further steps.");
            window.ApplyClassicLiveSample(Party(1, 8), Snapshot(8, 9));
            Require(view.Map?.Tiles.SetEquals([7, 8, 9]) == true, "Historical tiles must not leak into current live view.");
            const System.Reflection.BindingFlags lookup = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
            var select = typeof(MainWindow).GetMethod("SelectTile", lookup)!;
            var note = (System.Windows.Controls.TextBox)window.FindName("Note");
            var category = (System.Windows.Controls.ComboBox)window.FindName("NoteCategory");
            select.Invoke(window, [1, 8]);
            note.Text = "Save A";
            category.SelectedIndex = 1;
            string saves = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "wa-eob-save-id-" + Guid.NewGuid());
            System.IO.Directory.CreateDirectory(saves);
            var file = System.IO.Path.Combine(saves, "EOBDATA.SAV");
            var other = System.IO.Path.Combine(saves, "other.000");
            System.IO.File.WriteAllBytes(file, [1, 2, 3]);
            System.IO.File.WriteAllBytes(other, [1, 2, 3]);
            string key = MainWindow.EobSaveFileIdentity(file) ?? throw new InvalidOperationException("Readable save not identified.");
            Require(key == MainWindow.EobSaveFileIdentity(file) && key != MainWindow.EobSaveFileIdentity(other),
                "A save key is stable and separates distinct files.");
            window.ArchiveEobNotes(key);
            System.IO.File.WriteAllBytes(file, [1, 2, 4]);
            Require(key != MainWindow.EobSaveFileIdentity(file), "Replacing a save must not attach old notes to its new contents.");
            note.Text = "Save B";
            window.ArchiveEobNotes("slot-b");
            window.RestoreEobNotes(key);
            Require(view.Map?.Notes.GetValueOrDefault(8) == "Save A" && view.Map.Categories.ContainsKey(8),
                "Loading one slot must restore only its text and category.");
            window.RestoreEobNotes("slot-b");
            Require(view.Map?.Notes.GetValueOrDefault(8) == "Save B", "Other slot retains independent text.");
            window.RestoreEobNotes("unsaved-slot");
            Require(view.Map?.Notes.Count == 0 && view.Map.Categories.Count == 0,
                "A save without Mapper notes must start with an empty set.");
            var initialLevels = (System.Windows.Controls.ComboBox)window.FindName("Levels");
            Require(initialLevels.Items.Count == 2 && initialLevels.Visibility == System.Windows.Visibility.Collapsed,
                "A new run hides archived levels even before the first reload.");
            window.ApplyClassicLiveSample(Party(1, 18), Snapshot(8, 9, 18));
            Require(view.Map?.VisibleNoteBlocks().Contains(18) == false, "Even on revisiting its tile, a different party must not inherit a legacy note.");
            window.ApplyClassicLiveSample(Party(2, 20), Snapshot(20, 21));
            window.ApplyClassicLiveSample(Party(1, 18), Snapshot(8, 9, 18));
            window.ApplyClassicLiveSample(Party(1, 8), Snapshot(8, 9));
            Require(view.Map?.Tiles.SetEquals([8, 9]) == true, "Reloading the same save must hide unsaved tiles.");
            Require(view.Map?.Notes.ContainsKey(18) == false && !view.Map.VisibleNoteBlocks().Contains(18),
                "A historical note must not leak into a live party.");
            var levels = (System.Windows.Controls.ComboBox)window.FindName("Levels");
            Require(levels.Items.Count == 2 && levels.Visibility == System.Windows.Visibility.Collapsed,
                "After a verified rollback, an unsampled level is absent from the openable maps.");
            window.ApplyClassicLiveSample(Party(2, 20), Snapshot(20));
            Require(view.Map?.Tiles.SetEquals([20]) == true && levels.Items.Count == 3 &&
                levels.Visibility == System.Windows.Visibility.Visible, "Resampling restores the level in the selector.");
            levels.SelectedIndex = 1;
            Require(view.Map?.Level == 1, "The selector can open a previously visited level.");
            levels.SelectedIndex = 0;
            window.ApplyClassicLiveSample(Party(1, 12), Snapshot(12, 13));
            Require(view.Map?.Tiles.SetEquals([12, 13]) == true, "Another save must replace discoveries, not merge them.");
            window.Close();
            using var state = System.Text.Json.JsonDocument.Parse(System.IO.File.ReadAllText(profile));
            Require(state.RootElement.GetProperty("Notes").GetProperty("1:18").GetString() == "remain after reload",
                "Legacy notes remain in the archive.");
            var archives = state.RootElement.GetProperty("Maps");
            Require(archives.GetProperty("3").GetProperty("Tiles")[0].GetInt32() == 30,
                "A new run must keep historical maps in the library.");
            var archive = archives.GetProperty("1");
            Require(archive.GetProperty("Tiles").EnumerateArray().Select(e => e.GetInt32()).ToHashSet().SetEquals([8, 9, 12, 13, 18])
                && archive.GetProperty("Edges").GetProperty("72").GetInt32() == 1, "Previously archived tiles and geometry must survive.");
        }
        catch (Exception error) { failure = error; }
        finally { if (System.IO.File.Exists(profile)) System.IO.File.Delete(profile); }
    });
    ui.SetApartmentState(ApartmentState.STA);
    ui.Start();
    ui.Join();
    if (failure != null)
        System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
}

static int Block((int X, int Y) point) => point.Y * 3 + point.X;

static Dictionary<object, object> Tile(int x, int y, string name) =>
    new() { ["x"] = x, ["y"] = y, ["def"] = name };

static Dictionary<object, object> Door(int state)
{
    var door = Tile(1, 1, "mine_door");
    door["dir"] = 1;
    door["state"] = new Dictionary<object, object> { ["mtile_state"] = state };
    return door;
}

static void Require(bool condition, string message)
{
    if (!condition)
        throw new InvalidOperationException(message);
}
