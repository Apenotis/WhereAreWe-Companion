#nullable enable
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

if (args is ["eob-spell-ui"]) { EobSpellWindowChecks.Run(); return; }
if (args is ["eob1-fixtures"]) { EobOneFixtureChecks.Run(); return; }
if (args is ["wall-fixture-art"]) { WallFixtureArtChecks.Run(); return; }
if (args is ["workshop-palette"]) { MarkerPaletteChecks.Run(); return; }
if (args is ["theme-artwork"]) { ThemeArtworkChecks.Run(); return; }
if (args is ["overlay-start"]) { OverlayStartChecks.Run(); return; }
if (args is ["dosbox-display"]) { DosBoxDisplayChecks.Run(); return; }
if (args is ["dosbox-config-fixture", var operation, var fixture, var width, var height])
{
    DosBoxDisplayChecks.VerifyConfigFixture(operation, fixture, int.Parse(width), int.Parse(height));
    return;
}
if (args is ["dosbox-display-live"]) { DosBoxDisplayChecks.Observe(); return; }
if (args is ["note-card-bounds"]) { NoteCardBoundsChecks.Run(); return; }
if (args is ["workshop-theme-packs"]) { WorkshopThemePackChecks.Run(); return; }
if (args is ["demo-map"])
{
    Exception? issue = null;
    var check = new Thread(() => { try { DemoMapChecks.Run(); } catch(Exception ex) { issue=ex; } });
    check.SetApartmentState(ApartmentState.STA);
    check.Start();
    check.Join();
    if (issue is not null) throw new InvalidOperationException("Demo map check failed.",issue);
    return;
}
if (args is ["drawer-layout"]) { DrawerLayoutChecks.Run(); return; }
if (args is ["vertigo-texture", var vertigoOutput]) { VertigoTextureChecks.Run(vertigoOutput); return; }
if (args is ["mm-town-plan", var townOutput]) { MmTownChecks.Run(townOutput); return; }
if (args is ["first-start"]) { FirstStartChecks.Run(); return; }
if (args is ["app-shutdown"]) { AppShutdownChecks.Run(); return; }

if (args is ["clouds-guide"]) { CloudsGuideChecks.Run(); return; }
if (args is ["clouds-guide-live"]) { CloudsGuideChecks.Live(); return; }
if (args is ["xeen-library-live"]) { CloudsGuideChecks.LiveLibrary(); return; }
if (args is ["xeen-world-switch-live"]) { CloudsGuideChecks.LiveBothSides(); return; }
if (args is ["xeen-standalone-live", var xeenIv, var xeenV]) { CloudsGuideChecks.LiveStandalone(int.Parse(xeenIv),int.Parse(xeenV)); return; }
if (args is ["xeen-door-live", var xeenDoorPid, var xeenDoorArea, var xeenDoorBlock, var xeenDoorSide]) { CloudsGuideChecks.LiveDoor(int.Parse(xeenDoorPid),int.Parse(xeenDoorArea),int.Parse(xeenDoorBlock),int.Parse(xeenDoorSide)); return; }
if (args is ["xeen-doors", var xeenDoorsPid]) { CloudsGuideChecks.Doors(int.Parse(xeenDoorsPid)); return; }
if (args is ["clouds-route", var cloudsPid, var cloudsX, var cloudsY]) { CloudsGuideChecks.Route(int.Parse(cloudsPid), int.Parse(cloudsX), int.Parse(cloudsY)); return; }
if (args is ["xeen-save-fixtures"]) { XeenCheckpointChecks.Fixtures(); return; }
if (args is ["xeen-save-live", var xeenSavePid]) { XeenCheckpointChecks.Live(int.Parse(xeenSavePid)); return; }
if (args is ["xeen-scumm-save-probe", var xeenScummProbePid, var xeenScummSavePath]) { XeenCheckpointChecks.ScummProbe(int.Parse(xeenScummProbePid),xeenScummSavePath); return; }
if (args is ["xeen-scumm-save-live", var xeenScummLivePid]) { XeenCheckpointChecks.Live(int.Parse(xeenScummLivePid),scumm:true); return; }
if (args is ["xeen-context"]) { XeenContextChecks.Run(); return; }
if (args is ["xeen-scumm-context-watch", var watchScummPid, var watchLanguage, var xeenWatchSeconds])
{ XeenContextChecks.ScummWatch(int.Parse(watchScummPid),watchLanguage=="en",int.Parse(xeenWatchSeconds)); return; }
if (args is ["xeen-scumm-context-probe", var spellScummPid])
{
    using var p = System.Diagnostics.Process.GetProcessById(int.Parse(spellScummPid));
    using var x = XeenSession.TryConnect(p) ?? throw new InvalidOperationException("No stock ScummVM game.");
    if (!x.TryRead(out _)) throw new InvalidOperationException("No live game map.");
    Console.WriteLine(x.TryReadContextHelp(out var selected,foregroundOnly:false) ? selected : "No context.");
    return;
}
if (args is ["xeen-context-live", var xeenContextPid, var contextUi]) { XeenContextChecks.Live(int.Parse(xeenContextPid),contextUi=="en"); return; }
if (args is ["xeen-barrel-live", var xeenBarrelPid, var barrelUi]) { XeenContextChecks.Live(int.Parse(xeenBarrelPid),barrelUi=="en",barrel:true); return; }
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
if (args is ["grimrock1-live-watch", var g1Log]) { GrimrockLiveWindowChecks.Run(g1Log,secondGame:false); return; }
if (args is ["grimrock-zoom"]) { GrimrockZoomChecks.Run(); return; }

if (args is ["grimrock-saved-window", var grimFixtureRoot, var grimWindowReport]) { GrimrockSavedWindowChecks.Run(grimFixtureRoot, grimWindowReport); return; }
if (args is ["grimrock-timing"]) { GrimrockTimingChecks.Run(); return; }

if (args is ["book-one-ui-watch", var bookOneLog, var bookOneSeconds]) { AesopGogChecks.WatchWindow(bookOneLog, int.Parse(bookOneSeconds),mapGame:"BookOne"); return; }
if (args is ["book-one-hint-data", var bookOneData]) { BookOneGuideChecks.VerifyHintData(bookOneData); return; }
if (args is ["book-one-render-4k", var bookOneRenderData]) { BookOneRenderChecks.Run(bookOneRenderData); return; }
if (args is ["book-one-desktop-4k", var bookOneDesktopData]) { BookOneRenderChecks.RunDesktop(bookOneDesktopData); return; }
if (args is ["book-one-guide-live"]) { BookOneGuideChecks.Live(); return; }
if (args is ["book-one-reopen-live"]) { BookOneRunChecks.LiveReopen(); return; }
if (args is ["book-one-scumm-save-probe", var mm1SeedA, var mm1SeedB]) { BookOneScummSaveChecks.Verify(mm1SeedA, mm1SeedB); return; }
if (args is ["book-one-scumm-native-pair", var mm1NativeA, var mm1NativeB]) { BookOneScummSaveChecks.VerifyNativePair(mm1NativeA, mm1NativeB); return; }
if (args is ["book-one-scumm-portal-live", var portalPid]) { BookOneScummLiveChecks.Live(int.Parse(portalPid), 6, 495, 1, true); return; }
if (args is ["book-one-scumm-live", var mm1Pid, var mm1Level, var mm1Block, var mm1Tiles]) { BookOneScummLiveChecks.Live(int.Parse(mm1Pid), int.Parse(mm1Level), int.Parse(mm1Block), int.Parse(mm1Tiles)); return; }
if (args is ["book-one-scumm-restart-cycle", var mm1ScummExe, var mm1ScummGame, var mm1CycleA, var mm1CycleB]) { BookOneScummLiveChecks.RestartCycle(mm1ScummExe, mm1ScummGame, mm1CycleA, mm1CycleB); return; }
if (args is ["book-one-emulator-switch"]) { BookOneScummLiveChecks.LiveEmulatorSwitch(); return; }
if (args is ["book-one-scumm-manual-live", var manualDir, var manualPid]) { BookOneScummMenuChecks.Live(manualDir, int.Parse(manualPid), true); return; }
if (args is ["book-one-scumm-menu-live", var mm1MenuDir, var mm1MenuPid]) { BookOneScummMenuChecks.Live(mm1MenuDir, int.Parse(mm1MenuPid)); return; }
if (args is ["book-one-door-live"]) { BookOneLiveDoorChecks.Live(); return; }
if (args is ["book-one-scumm-make-fixtures", var mm1Roster]) { BookOneScummSaveChecks.CreateFixtures(mm1Roster); return; }
if (args is ["book-one-accept"]) { BookOneChecks.Run(); BookOneGuideChecks.Run(); BookOneRunChecks.Run(); return; }
if (args is ["book-one-run"]) { BookOneRunChecks.Run(); return; }
if (args is ["book-one-guide"]) { BookOneGuideChecks.Run(); return; }
if (args is ["book-one"]) { BookOneChecks.Run(); return; }
if (args is ["book-one-live"]) { BookOneChecks.Live(); return; }

if (args is ["eob-dos-exploration"]) { EobDosLoadMatchChecks.Run(); EobDosLoadMatchChecks.VerifyReloadPipeline(); EobDosExplorationChecks.Run(); return; }
if (args is ["eob2-load-duplicate", var nativeTemp, var nativeFirst, var nativeSecond]) { EobDosLoadMatchChecks.VerifyEob2Duplicate(nativeTemp, nativeFirst, nativeSecond); return; }
if (args is ["eob-dos-native-save", var eobPart, var eobSave]) { EobDosExplorationChecks.VerifyNativeSave(eobSave, eobPart == "2"); return; }
if (args is ["aesop-gog-slot-signal"]) { AesopGogSlotSignalChecks.Run(); return; }
if (args is ["aesop-gog-practical", var practicalArchive]) { MythDrannorPracticalChecks.Run(practicalArchive); return; }
if (args is ["aesop-gog-live-symbol", var symPid, var symLevel, var symX, var symY, var symFace, var symExpected]) { AesopGogFixtureChecks.LiveSymbol(int.Parse(symPid), int.Parse(symLevel), int.Parse(symX), int.Parse(symY), symFace, symExpected); return; }
if (args is ["aesop-gog-live-fixtures", var aesopFixturesDoorPid, var aesopFixtureExpectedDoor]) { AesopGogFixtureChecks.Live(int.Parse(aesopFixturesDoorPid), aesopFixtureExpectedDoor); return; }
if (args is ["aesop-gog-live-fixtures", var aesopFixturesPid]) { AesopGogFixtureChecks.Live(int.Parse(aesopFixturesPid)); return; }
if (args is ["aesop-gog-fixture-profile", var aesopFixturesArchive]) { AesopGogFixtureChecks.Profile(aesopFixturesArchive); return; }
if (args is ["aesop-gog-profile", var gogArchive]) { AesopGogChecks.Profile(gogArchive); return; }
if (args is ["beholder-ui-watch", var beholderLog, var beholderSeconds]) { AesopGogChecks.WatchWindow(beholderLog, int.Parse(beholderSeconds),mapGame:"Beholder"); return; }
if (args is ["beholder-ui-save-watch", var beholderSaveLog, var beholderSaveSeconds, var beholderSavePrefs])
{
    AesopGogChecks.WatchWindow(beholderSaveLog, int.Parse(beholderSaveSeconds), "Beholder", beholderSavePrefs);
    return;
}
if (args is ["mm3-probe", var mm3Process]) { Mm3Checks.Probe(int.Parse(mm3Process)); return; }
if (args is ["mm3-edge-probe", var mm3Edges]) { Mm3Checks.Probe(int.Parse(mm3Edges), -2); return; }
if (args is ["mm3-context-live", var contextPid]) { TerraSpellContextChecks.Live(int.Parse(contextPid)); return; }
if (args is ["mm3-context-en-live", var contextEnPid]) { TerraSpellContextChecks.Live(int.Parse(contextEnPid), englishGame: true); return; }
if (args is ["mm3-context-de-combat", var contextDeCombatPid]) { TerraSpellContextChecks.Live(int.Parse(contextDeCombatPid), germanCombat: true); return; }
if (args is ["mm3-context-en-combat", var contextCombatPid]) { TerraSpellContextChecks.Live(int.Parse(contextCombatPid), englishCombat: true); return; }
if (args is ["mm3-party-probe", var mm3Party]) { Mm3Checks.Probe(int.Parse(mm3Party), -3); return; }
if (args is ["mm3-party-live", var mm3LiveParty]) { TerraPartyChecks.Live(int.Parse(mm3LiveParty)); return; }
if (args is ["mm3-guide"]) { TerraGuideChecks.Run(); return; }
if (args is ["mm3-gate"]) { TerraGateChecks.Run(); return; }
if (args is ["mm3-storehouse-live", var storehousePid]) { TerraGateChecks.LiveStorehouse(int.Parse(storehousePid)); return; }
if (args is ["mm3-breachable-wall-live", var wallPid]) { TerraGateChecks.LiveBrokenWall(int.Parse(wallPid)); return; }
if (args is ["mm3-cavern-door-live", var doorPid]) { TerraGateChecks.LiveCavernDoor(int.Parse(doorPid)); return; }
if (args is ["mm3-bundle-live", var terraBundlePid]) { TerraBundleChecks.Live(int.Parse(terraBundlePid)); return; }
if (args is ["mm3-reference-switch-live", var terraSwitchPid]) { TerraBundleChecks.LiveReferenceAndSwitch(int.Parse(terraSwitchPid)); return; }
if (args is ["mm3-gate-live", var gatePid, var gateState]) { TerraGateChecks.Live(int.Parse(gatePid), gateState == "open"); return; }
if (args is ["map-appearance-layout"]) { MapAppearanceLayoutChecks.Run(); return; }
if (args is ["companion-help-theme"]) { CompanionHelpThemeChecks.Run(); return; }
if (args is ["mm3-late-guide-live", var latePid]) { TerraBundleChecks.LiveLateGuide(int.Parse(latePid)); return; }
if (args is ["mm3-late-guide-en-live", var lateEnPid]) { TerraBundleChecks.LiveLateGuide(int.Parse(lateEnPid), true); return; }
if (args is ["mm3-large-map-live", var largeMapPid]) { TerraBundleChecks.LiveLargeMap(int.Parse(largeMapPid)); return; }
if (args is ["mm3-guide-live", var terraSettings]) { TerraGuideChecks.ShowLive(terraSettings); return; }
if (args is ["mm3-route", var mm3RouteProcess, var mm3X, var mm3Y]) { Mm3Checks.Probe(int.Parse(mm3RouteProcess), int.Parse(mm3X), int.Parse(mm3Y)); return; }
if (args is ["mm3-library-live", var terraPid, var terraArea]) { Mm3Checks.Library(int.Parse(terraPid), int.Parse(terraArea)); return; }
if (args is ["mm3-live-rewind", var terraRewindPid]) { Mm3Checks.LiveRewind(int.Parse(terraRewindPid)); return; }
if (args is ["mm3-save-cycle", var terraSavePid]) { Mm3Checks.SaveCycle(int.Parse(terraSavePid)); return; }
if (args is ["mm3-save-cycle-en", var terraSaveEnPid]) { Mm3Checks.SaveCycle(int.Parse(terraSaveEnPid), 6); return; }
if (args is ["mm3-save-observer"]) { Mm3Checks.SaveObserverChecks(); return; }
if (args is ["mm3-cold-reload", var terraColdPid, var terraPrefs, var terraColdArea, var terraColdNote]) { Mm3Checks.ColdReload(int.Parse(terraColdPid), terraPrefs, int.Parse(terraColdArea), terraColdNote); return; }
if (args is ["mm3-library"]) { Mm3Checks.Library(); return; }
if (args is ["mm3-labels"]) { Mm3Checks.Transition(); Mm3Checks.Labels(); return; }
if (args is ["mm3-ui-watch", var mm3Log, var mm3Seconds]) { AesopGogChecks.WatchWindow(mm3Log, int.Parse(mm3Seconds),mapGame:"Mm3"); return; }
if (args is ["xeen-ui-watch", var xeenLog, var xeenSeconds]) { AesopGogChecks.WatchWindow(xeenLog, int.Parse(xeenSeconds),mapGame:"Xeen"); return; }
if (args is ["gates-ui-watch", var gatesUiLog, var gatesUiSeconds]) { AesopGogChecks.WatchWindow(gatesUiLog, int.Parse(gatesUiSeconds),mapGame:"Gates"); return; }
if (args is ["aesop-gog-accept", var aesopAcceptLog, var aesopAcceptSeconds, var aesopAcceptPrefs]) { AesopGogChecks.WatchWindow(aesopAcceptLog, int.Parse(aesopAcceptSeconds), "MythDrannor", aesopAcceptPrefs); return; }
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
if (args is ["eob1-live-map", var runtime, var processId, var output])
{
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
    using var p = System.Diagnostics.Process.GetProcessById(int.Parse(processId));
    using IEobLiveSession s = (runtime == "dos" ? (IEobLiveSession?)DosBoxEobSession.TryConnect(p) :
        ScummVmLivePosition.TryConnect(p)) ?? throw new InvalidOperationException("No EOB I session for the selected test process.");
    if (!s.TryReadMap(out var pos, out var geo)) throw new InvalidOperationException("No in-game EOB I map.");
    var dungeon = Enumerable.Range(0, 1024).Select(tile =>
    {
        var pt = new System.Drawing.Point(tile % 32, tile / 32);
        return new
        {
            tile, seen = geo.WasVisited(tile), monster = geo.HasMonster(tile),
            floor = geo.TileFeatureAt(pt, pos.Level).ToString(),
            edge = Enumerable.Range(0, 4).Select(i => geo.EdgeAt(pt, (DungeonFacing)i).ToString()).ToArray()
        };
    });
    System.IO.File.WriteAllText(output, System.Text.Json.JsonSerializer.Serialize(new { level = pos.Level, block = pos.Block, facing = (int)pos.Facing,
        authoritative = geo.NativeVisitsAreCurrent, tiles = dungeon
    }));
    return;
}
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
if (args is ["underkeep-tower-door", var closedDoor, var openDoor]) { ReleaseSaveChecks.UnderkeepTowerDoor(closedDoor,openDoor); return; }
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

if (args is ["gates-batch", var gatesBatchFolder]) { GatesBatchChecks.Run(gatesBatchFolder, false); return; }
if (args is ["gates-guide-live", var gatesGuideFolder]) { GatesBatchChecks.Run(gatesGuideFolder, true); return; }
if (args is ["gates-guide-finale", var gatesFinalFolder]) { GatesBatchChecks.Run(gatesFinalFolder, true, GatesJourney.SquareLakeCaveArea); return; }
if (args is ["gates-archive-live", var gateArchivePid]) { GatesBatchChecks.LiveArchive(int.Parse(gateArchivePid)); return; }
if (args is ["gates-inn-live", var gateInnPid]) { GatesBatchChecks.LiveInn(int.Parse(gateInnPid)); return; }
if (args is ["gates-bind-record", var bindPrefs, var bindSlot]) { GatesBatchChecks.LiveCheckpoint(bindPrefs, bindSlot, true); return; }
if (args is ["gates-bind-verify", var verifyBindPrefs, var verifyBindSlot]) { GatesBatchChecks.LiveCheckpoint(verifyBindPrefs, verifyBindSlot, false); return; }
if (args is ["gates-inn-town", var innPrefs, var townNumber, var innMode]) { GatesBatchChecks.LiveTown(innPrefs, int.Parse(townNumber), innMode == "record"); return; }
if (args is ["gates"]) { GatesChecks.Run(); return; }
if (args is ["gates-capture-geometry", var gatesSnapshotPid, var gatesSnapshotOut]) { GatesChecks.CaptureGeometry(int.Parse(gatesSnapshotPid), gatesSnapshotOut); return; }
if (args is ["gates-render-4k", var renderGatesPid]) { GatesRenderChecks.LiveGeometry(int.Parse(renderGatesPid)); return; }
if (args is ["gates-desktop-4k", var closedGatesDoor, var openGatesDoor]) { BookOneRenderChecks.RunDesktop(closedGatesDoor, openGatesDoor); return; }
if (args is ["gates-shell-desktop", var gatesShellLog, var gatesShellSeconds]) { GatesDesktopShellChecks.Watch(gatesShellLog, int.Parse(gatesShellSeconds)); return; }
if (args is ["gates-menu-read", var gatesMenuPid])
{
    using var pid = System.Diagnostics.Process.GetProcessById(int.Parse(gatesMenuPid));
    using var link = DosBoxEobSession.TryConnectGates(pid);
    if (link == null) throw new InvalidOperationException("No MM2 map anchor.");
    var menu = link.ReadGatesNativeMenu();
    Console.WriteLine($"native={menu?.Main:X4}/{menu?.Sub:X4}; matched={link.ReadMatchingGatesSave()}; map={link.TryReadMap(out var pose, out _)}; {pose?.Level}/{pose?.Block}/{pose?.Facing}");
    return;
}
if (args is ["gates-live-at", var gateExactProcess, var gatesArea, var gatesX, var gatesY, var gatesFacing]) { GatesChecks.LiveAt(int.Parse(gateExactProcess), int.Parse(gatesArea), int.Parse(gatesX), int.Parse(gatesY), Enum.Parse<WhereAreWe.EyeOfTheBeholder.DungeonFacing>(gatesFacing, ignoreCase: true)); return; }
if (args is ["gates-live"]) { GatesChecks.Live(); return; }

if (args is ["lands-of-lore-compare-dos-live-progress", var loreDosProgressRoot, var loreDosProgressSave, var dosPidText])
{
    using var live=LandsOfLoreDosBoxLive.Connect(loreDosProgressRoot,int.Parse(dosPidText))
        ??throw new InvalidOperationException("No verified original DOSBox game.");
    if (!live.TryRead(out var current)||current==null) throw new InvalidOperationException("No live party.");
    var recorded=LandsOfLoreSave.Load(loreDosProgressSave,loreDosProgressRoot);
    var progress=live.ReadHelpProgress(current);
    if (recorded.Area!=current.Area || recorded.Party!=current.Party || recorded.HelpProgress!=progress)
        throw new InvalidOperationException($"Live {current.Area}/{current.Party} {progress} differs from save {recorded.Area}/{recorded.Party} {recorded.HelpProgress}.");
    Console.WriteLine($"PASS stock DOSBox live vs save: area {current.Area}, tile {current.Party}; progress={progress}");
    return;
}
if (args is ["lands-of-lore-compare-live-progress", var loreProgressRoot, var loreProgressSave])
{
    using var live=LandsOfLoreScummVmLive.Connect()??throw new InvalidOperationException("No verified live ScummVM game.");
    if (!live.TryRead(out var current)||current==null) throw new InvalidOperationException("No live party.");
    var recorded=LandsOfLoreSave.Load(loreProgressSave,loreProgressRoot);
    if (recorded.Area!=current.Area || recorded.Party!=current.Party ||
        recorded.HelpProgress!=live.ReadHelpProgress(current))
        throw new InvalidOperationException("Live comparison requires the selected fixture state.");
    Console.WriteLine($"PASS ScummVM live vs save: area {current.Area}; progress={recorded.HelpProgress}");
    return;
}

if (args is ["lands-of-lore-book-files", var loreBookRoot, .. var loreBookSaves])
{
    foreach (var file in loreBookSaves)
    {
        var snapshot=LandsOfLoreSave.Load(file,loreBookRoot);
        if(snapshot.KnownSpells is not { Length: >0 } spells)
            throw new InvalidOperationException("Book unavailable in selected test fixture.");
        Console.WriteLine($"PASS {(snapshot.ScummVm?"ScummVM":"DOS")} area {snapshot.Area}: {string.Join(",",spells)}; progress={snapshot.HelpProgress}");
    }
    return;
}

if (args is ["lands-of-lore-help", var loreHelpOutput]) { LandsOfLoreHelpChecks.Run(loreHelpOutput); return; }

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
if (args is ["arkania-live-window",var nltLivePrefs])
{
    var t=new Thread(()=>
    {
        var app=new System.Windows.Application();
        app.Run(new MainWindow(nltLivePrefs){Title="Nordland Companion QA"});
    });
    t.SetApartmentState(ApartmentState.STA);t.Start();t.Join();return;
}
if (args is ["arkania-library"]) { ArkaniaLibraryChecks.Run(); return; }
if (args is ["arkania-live-sequence", var nltLog, var nltSettings, var nltSeconds, .. var nltExpected]) { ArkaniaLiveSequence.Watch(nltLog,nltSettings,int.Parse(nltSeconds),nltExpected); return; }
if (args is ["arkania-hints"]) { ArkaniaHintsChecks.Run(); return; }
if (args is ["schick-native-spells",var bladeGerman,var bladeEnglish]) { SchicksalsklingeChecks.NativeSpells(bladeGerman,bladeEnglish); return; }
if (args is ["schick-help"]) { SchicksalsklingeChecks.SpellHelp(); return; }
if (args is ["schick-options"]) { SchicksalsklingeChecks.GameOptions(); return; }
if (args is ["riva-sewer-assets",var originalArchive]) { RivaSewerChecks.Run(originalArchive); return; }
if (args is ["riva-gate-native",var expectedGate])
{
    using var game=RivaDosLive.Connect()??throw new InvalidOperationException("No stock Riva session.");
    if(!game.TryRead(out var f)||f?.AreaId!=3)throw new InvalidOperationException("Native third sewers not active.");
    int a=RivaDosLive.Cell(f.Terrain,94,48),b=RivaDosLive.Cell(f.Terrain,95,48);
    var visible=game.SecondSewerGates.Visible(f,true);
    int target=expectedGate switch {"closed"=>3,"open"=>1,_=>0};
    if(target==0||a!=target||b!=target)throw new InvalidOperationException($"Expected {expectedGate}, observed tiles {a},{b}.");
    bool seen=RivaDosLive.Cell(f.Fog,94,48)!=0 || RivaDosLive.Cell(f.Fog,95,48)!=0;
    string expectedGateKind=expectedGate=="closed"?"gate-shut":"gate-open";
    if(visible.Any(g=>g.Id==8011&&g.Kind==expectedGateKind)!=seen)
        throw new InvalidOperationException("The gate symbol did not follow native discovery.");
    Console.WriteLine($"PASS native gate {expectedGate}: terrain {a},{b}; native discovered={seen}; marker matches discovery.");
    return;
}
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
if (args is ["mapper-install-star-local",var starPublish,var starScratch,var starVersion,var starProfile]) { MapperInstallChecks.Run(starPublish,starScratch,Version.Parse(starVersion),starProfile,"StarTrailNotes"); return; }
if (args is ["mapper-install-blade-local",var bladePublish,var bladeScratch,var bladeVersion,var bladeProfile]) { MapperInstallChecks.Run(bladePublish,bladeScratch,Version.Parse(bladeVersion),bladeProfile,"BladeOfDestinyNotes"); return; }
if (args is ["mapper-install-local",var publishWithNotes,var scratchWithNotes,var versionWithNotes,var clonedNoteProfile]) { MapperInstallChecks.Run(publishWithNotes,scratchWithNotes,Version.Parse(versionWithNotes),clonedNoteProfile); return; }
if (args is ["mapper-install-local",var publishDir,var installScratch,var installVersion]) { MapperInstallChecks.Run(publishDir,installScratch,Version.Parse(installVersion)); return; }
if (args is ["riva-walkthrough",var fullHintBook,var englishHintStub]) { RivaWalkthroughChecks.Run(fullHintBook,englishHintStub); return; }
if (args is ["riva-walkthrough",var hints]) { RivaWalkthroughChecks.Run(hints); return; }
if (args is ["riva-directory",var archive]) { RivaDirectoryChecks.Run(archive); return; }
if (args is ["riva-edition-assets",var englishArchive,var germanArchive])
{
    RivaEditionChecks.Run(englishArchive,germanArchive); return;
}
if (args is ["riva-checkpoints"]) { RivaCheckpointChecks.Fixtures(); return; }
if (args is ["star-notes-matrix",var starSaves,var starPrefs,var starNoteTime]) { RivaCheckpointChecks.LiveMatrix(starSaves,starPrefs,int.Parse(starNoteTime),starTrail:true); return; }
if (args is ["riva-notes-matrix",var rivaSaves,var rivaPrefs,var rivaNoteTime]) { RivaCheckpointChecks.LiveMatrix(rivaSaves,rivaPrefs,int.Parse(rivaNoteTime)); return; }
if (args is ["star-notes-probe",var starSlot,var starProbeLog,var starSeconds])
{
    using var starProbe=SternenschweifDosLive.Connect()??throw new InvalidOperationException("No stock Star Trail session.");
    using var log=new System.IO.StreamWriter(starProbeLog){AutoFlush=true};
    var until=DateTime.UtcNow.AddSeconds(int.Parse(starSeconds));
    string lastStar="";
    while(DateTime.UtcNow<until)
    {
        if(starProbe.TryRead(out var result) && result is {} frame)
        {
            string s=$"{frame.Area.Id}:{frame.X},{frame.Y},{frame.Facing}; matches={SternenschweifSaveObserver.MatchesNative(System.IO.File.ReadAllBytes(starSlot),frame)}";
            if(s!=lastStar){log.WriteLine(s);lastStar=s;}
            if(starProbe.ObserveCheckpoint(frame) is {} receipt)log.WriteLine(receipt.Kind.ToString());
        }
        Thread.Sleep(45);
    }
    return;
}
if (args is ["blade-checkpoints"]) { BladeCheckpointChecks.Run(); return; }
if (args is ["blade-notes-live",var bladeNotePath,var bladeNoteSeconds]) { RivaCheckpointChecks.LiveUi(bladeNotePath,int.Parse(bladeNoteSeconds),blade:true); return; }
if (args is ["star-notes-live",var starNotePath,var starNoteSeconds]) { RivaCheckpointChecks.LiveUi(starNotePath,int.Parse(starNoteSeconds),starTrail:true); return; }
if (args is ["riva-notes-live",var rivaNotePath,var rivaNoteSeconds]) { RivaCheckpointChecks.LiveUi(rivaNotePath,int.Parse(rivaNoteSeconds)); return; }
if (args is ["riva-checkpoint-watch",var rivaLog,var rivaTime]) { RivaCheckpointChecks.Live(rivaLog,int.Parse(rivaTime)); return; }
if (args is ["riva-help",var germanRivaArchive,var englishRivaArchive]) { RivaHelpChecks.Run(germanRivaArchive,englishRivaArchive); return; }
if (args is ["riva-help"]) { RivaHelpChecks.Run(); return; }
if(args is ["lore-live-inventory", var engineName,var gameRoot,var gameProcess,..var inventorySaves]) { LandsOfLoreItemChecks.LiveInventory(engineName,gameRoot,int.Parse(gameProcess),inventorySaves.FirstOrDefault()); return; }
if (args is ["lore-items", var itemRoot, var dosItemSave, var scummItemSave])
{ LandsOfLoreItemChecks.Run(itemRoot,dosItemSave,scummItemSave); return; }
if (args is ["star-check"]) { SternenschweifChecks.Synthetic(); return; }
if (args is ["star-native-spells",var starDeSpells,var starEnSpells]) { SternenschweifSpellChecks.NativeMenus(starDeSpells,starEnSpells); return; }
if (args is ["star-help"]) { SternenschweifSpellChecks.Run(); return; }
if (args is ["star-guide", .. var docs]) { SternenschweifGuideChecks.Run(docs.FirstOrDefault()); return; }
if (args is ["star-live"]) { SternenschweifChecks.Live(); return; }
if (args is ["star-forge-live"]) { SternenschweifChecks.Live(expectForge:true); return; }
if (args is ["star-area-live",var areaText] && int.TryParse(areaText,out int areaId) &&
    SternenschweifDosLive.AreaFor(areaId<1000?areaId:0,areaId>=1000?areaId-1000:0) is {} starArea)
{
    SternenschweifChecks.Live(expected:starArea); return;
}
if (args is ["star-walk-watch",var starWalkPath,var starWalkSeconds])
{
    using var game=SternenschweifDosLive.Connect()??throw new InvalidOperationException("No stock Star Trail session.");
    using var log=new System.IO.StreamWriter(starWalkPath){AutoFlush=true};
    string last="";
    var stop=DateTime.UtcNow.AddSeconds(int.Parse(starWalkSeconds));
    while(game.IsOpen && DateTime.UtcNow<stop)
    {
        string sample=game.TryRead(out var frame)&&frame!=null
            ? $"{frame.Area.Id}:{frame.X},{frame.Y} {frame.Facing}"
            : "No native area";
        if(sample!=last){log.WriteLine(sample);last=sample;}
        Thread.Sleep(65);
    }
    return;
}
if (args is ["star-matrix-watch",var logfile])
{
    SternenschweifChecks.Watch(logfile); return;
}
if (args is ["blade-queue", var bladeRoot, var bladeEdition, var bladePlan]) { BladeParityChecks.LiveQueue(bladeRoot,bladeEdition,bladePlan); return; }
if (args is ["thorwal-city-plan", var thorwalPreview]) { ThorwalCityPlanChecks.Run(thorwalPreview); return; }
if (args is ["blade-symbols-live", var bladeSymbolsId]) { BladeParityChecks.LiveSymbols(int.Parse(bladeSymbolsId)); return; }
if (args is ["blade-live", var bladeId]) { BladeParityChecks.Live(int.Parse(bladeId)); return; }
if (args is ["blade-parity", var matrix]) { BladeParityChecks.Run(matrix); return; }
if (args is ["schick-check"]) { SchicksalsklingeChecks.Synthetic(); return; }
if (args is ["schick-live"]) { SchicksalsklingeChecks.Live(); return; }

if (args is ["schick-auto"]) { SchicksalsklingeChecks.VerifyAutomatic(); return; }

const string underkeepHash = "556F696519DB3A948F1EF1F37E4FDC23293C330D00D93399380DD2C3606055BA";
var profile = UnderkeepBuildProfile.Find(underkeepHash.ToLowerInvariant());
Require(profile is { SteamBuild: 26770834, MapStateRva: 0x43F630, LevelNameRva: 0x43F558,
    FogStateRva: 0x43F610, FogEntrySize: 20 }, "The validated Underkeep build must retain its layout.");
Require(UnderkeepBuildProfile.Find("97D0124CDC079FC206D439935941A959C75AE29FCAD4482ABE759CA7F1DDBC15") is
    { SteamBuild: 27294428, MapStateRva: 0x441718, LevelNameRva: 0x441640, FogStateRva: 0x4416F8, FogEntrySize: 20 },
    "The validated Underkeep 1.0.7 Steam build must retain its layout.");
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
            // The note editor appears only after creating a marker.
            category.SelectedIndex = 1;
            Require(note.IsEnabled, "Creating a marker enables its note editor.");
            note.Text = "Save A";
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
