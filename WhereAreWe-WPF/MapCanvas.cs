#nullable enable
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal enum WallPattern { Line, DoubleLine, Hatched, Masonry, Rock, Stipple, Engraving, Ashlar, SandstoneRelief, SilverRelief, QuillStoneRelief, EmbossedPaper, ChiseledLimestone, Obsidian, ChiseledBronze, KarstLimestone }
internal enum FloorPattern { Grid, Plain, Rounded, Slabs, Cobble, Crosses, Limestone, SandstoneSlabs, SilverEngravedSlabs, QuillStoneSlabs, EmbossedPaperGrid, FossilLimestone, DarkSlate, BasaltSlabs, KarstPaving }

public sealed partial class MapCanvas : FrameworkElement
{
    public MapCanvas()
    {
        RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
        worldClip.Children.Add(worldFloor);
        worldClip.Children.Add(worldZoomPreview);
        worldClip.Children.Add(worldGrid);
        worldClip.Children.Add(worldInk);
        worldClip.Children.Add(atmosphereVisual);
        worldClip.Children.Add(reactionVisual);
        worldClip.Children.Add(rivaPlaceFocusVisual);
        worldClip.Children.Add(loreHintVisual);
        worldClip.Children.Add(worldParty);
        AddVisualChild(fogVisual);
        AddVisualChild(worldClip);
        InitializeNotePane();
        AddVisualChild(noteLinesVisual);
        AddVisualChild(markerOverlay);
        Unloaded += (_,_) => { ResetAtmosphere(); ClearNotePane(); };
        IsVisibleChanged += (_,_) => { if (IsVisible && (walkingFigure || wallTorches)) InvalidateVisual(); };
    }

    private static readonly Brush Ground = Ink(44, 68, 78);
    private static readonly Brush Mint = Ink(113, 227, 207);
    private static readonly Brush Amber = Ink(255, 208, 136);
    private static readonly Brush Lilac = Ink(215, 175, 249);
    private static readonly Brush Ice = Ink(157, 198, 245);
    private static readonly Brush Lime = Ink(193, 230, 144);
    private static readonly Brush DarkWallInk = Ink(195, 213, 221);
    private static readonly Pen Door = Stroke(Amber, 3);
    private static readonly Brush DoorJambShadow = Tint(160, 23, 28, 29);
    private static readonly Pen Grid = Stroke(Ink(69, 95, 105), 0.6);
    private static readonly Pen Selected = Stroke(Mint, 1.5);
    private static readonly Brush ParchmentPaper = CreatePaper(221, 193, 149);
    private static readonly Brush ParchmentFloor = CreatePaper(245, 225, 185);
    private static readonly Pen PaperGrid = Stroke(Tint(68, 107, 75, 43), .65);
    private static readonly Brush PaperWallShadow = Tint(77, 103, 63, 26);
    private bool parchmentRelief;

    internal void SetParchmentRelief(bool enabled)
    {
        if (parchmentRelief == enabled)
            return;
        parchmentRelief = enabled;
        InvalidateVisual();
    }

    private static readonly Brush PaperWallInk = Ink(62, 42, 24);
    private static readonly Pen PaperDoor = Stroke(Ink(132, 73, 27), 3);
    private static readonly Brush PaperParty = Ink(13, 91, 82);
    private static readonly Brush PaperObject = Ink(103, 46, 125);
    private static readonly Brush PaperFixture = Ink(109, 56, 15);
    private static readonly Brush PaperWater = Ink(33, 83, 126);
    private static readonly Brush PaperStairs = Ink(51, 98, 42);
    private bool DarkSymbols => Parchment || ReferenceStyle != null;
    private Brush FixtureInk => DarkSymbols ? PaperFixture : Amber;
    private Brush ObjectInk => DarkSymbols ? PaperObject : Lilac;
    private Brush WaterInk => DarkSymbols ? PaperWater : Ice;
    private static readonly Brush BlueprintFloor = Ink(38, 82, 140);
    private static readonly Pen BlueprintGrid = Stroke(Ink(69, 117, 176), .65);
    private static readonly Brush BlueprintWallInk = Ink(218, 235, 254);
    private Pen wallPen = Stroke(DarkWallInk, 2.5);
    private double wallWidth = 2.5;
    private WallPattern wallPattern;
    private bool manualWallPattern;
    private FloorPattern floorPattern;
    private static readonly Brush LightTile = Tint(48, 255, 248, 219);
    private static readonly Brush DarkTile = Tint(30, 20, 22, 26);
    private static readonly Brush TileHighlight = Tint(87, 255, 248, 219);
    private static readonly double[] RockProfile = [0, .6, -.3, .9, -.5, 0];
    internal int Theme { get; set; }
    internal bool EnglishUi { get; set; } = true;
    private bool Parchment => Theme == 1;
    private Brush? customBackground;
    private int paperSheet;
    private Rect mapInkArea;
    private Color paperSheetColor;
    internal Color DefaultMapBackgroundColor => Theme switch
    {
        1 => Color.FromRgb(221, 193, 149),
        2 => Color.FromRgb(20, 47, 90),
        3 => Color.FromRgb(29, 29, 33),
        7 => Color.FromRgb(32, 32, 32),
        8 => Color.FromRgb(192, 139, 86),
        9 => Color.FromRgb(179, 173, 162),
        4 => Color.FromRgb(103, 90, 67),
        5 => Color.FromRgb(27, 31, 26),
        6 => Color.FromRgb(225, 224, 219),
        DungeonSprites.ChiseledBronze => Color.FromRgb(22, 27, 30),
        _ => Color.FromRgb(24, 37, 45)
    };

    internal Color BackgroundBaseColor(int paper) => paper switch
    {
        1 => Color.FromRgb(186, 152, 100),
        2 => Color.FromRgb(203, 169, 124),
        3 => Color.FromRgb(217, 207, 182),
        4 => Color.FromRgb(226, 199, 148),
        5 => Color.FromRgb(201, 185, 153),
        6 => Color.FromRgb(238, 230, 207),
        _ => DefaultMapBackgroundColor
    };

    internal void SetMapBackground(Color? color, int paper = 0)
    {
        paperSheet = paper is >= 4 and <= 6 ? paper : 0;
        paperSheetColor = color ?? BackgroundBaseColor(paper);
        int grain = paperSheet == 6 ? 4 : paperSheet != 0 ? 2 : paper;
        customBackground = grain is >= 1 and <= 4 ? PaperBackground.Create(grain, paperSheetColor)
            : color is not { } rgb ? null
            : ReferenceStyle is { Kind: 1 } ? Texture(1, rgb.R, rgb.G, rgb.B)
            : Ink(rgb.R, rgb.G, rgb.B);
        InvalidateVisual();
    }

    internal void SetWallStyle(double width, Color? color)
    {
        wallWidth = double.IsFinite(width) ? Math.Clamp(width, 1, 7) : 2.5;
        Brush ink = color is Color custom ? Ink(custom.R, custom.G, custom.B)
            : ReferenceStyle is { } style ? style.Wall : Parchment ? PaperWallInk : Theme == 2 ? BlueprintWallInk : Theme == 5 && wallPattern == WallPattern.KarstLimestone ? KarstDistantStone : DarkWallInk;
        wallPen = Stroke(ink, wallWidth);
        InvalidateVisual();
    }

    internal void SetWallPattern(WallPattern pattern, bool useOverride = false)
    {
        wallPattern = pattern;
        manualWallPattern = useOverride;
        InvalidateVisual();
    }

    internal void SetFloorPattern(FloorPattern pattern)
    {
        floorPattern = pattern;
        InvalidateVisual();
    }
    private Rect view;
    private Point origin;
    private double size;
    private double zoom = 1;
    internal double FitInset { get; set; } = 12;
    internal bool UseOverlayStartScale { get; set; }
    private bool detailView;
    private static readonly Brush ForestAccent = Tint(50, 92, 130, 62);
    private static readonly Brush MineAccent = Tint(55, 94, 130, 153);
    private static readonly Brush TowerAccent = Tint(52, 192, 121, 46);
    private double noteWidth;
    internal bool ShowNotes { get; set; } = true;
    internal double NotePaneWidth => ShowNotes && Map?.HasVisibleNotes == true && ActualWidth >= 215
        ? Math.Clamp(ActualWidth * .25 + (NoteFontSize - 14) * 4, 92, Math.Min(290, ActualWidth * .5)) : 0;
    internal double NoteFontSize { get; set; } = 14;
    private bool followParty;
    internal bool FollowParty
    {
        get => followParty;
        set
        {
            if (value == followParty) return;
            followParty = value;
            if (IsRivaCity)
            {
                double basis = BaseTileSize();
                if (basis > 0)
                    zoom = value ? Math.Max(1, size / basis) : Math.Max(.16, size / basis);
                base.InvalidateVisual();
            }
        }
    }
    private RivaCityLandmarks.Place[] rivaPlaces=[];
    private RivaCityLandmarks.Place? rivaPlaceFocus;
    internal RivaCityLandmarks.Place[] RivaPlaces
    {
        get=>rivaPlaces;
        set
        {
            rivaPlaces=value;
            if(rivaPlaceFocus is { } place && !rivaPlaces.Contains(place))
            {
                rivaPlaceFocus=null;
                Erase(rivaPlaceFocusVisual);
            }
        }
    }

    internal void HighlightRivaPlace(RivaCityLandmarks.Place place)
    {
        if(Map?.NoteProfile!=RivaDosLive.Profile || Map.Level!=RivaDosLive.City || !RivaPlaces.Contains(place))return;
        rivaPlaceFocus=place;
        detailView=true;
        zoom=1;
        focus=place.Center;
        InvalidateVisual();
    }
    private bool IsRivaCity => Map?.NoteProfile == RivaDosLive.Profile;
    internal double DisplayTileSize => size;
    internal System.Windows.Media.Imaging.BitmapSource? RivaArtwork { get; set; }
    internal event Action? CameraMovedByUser;
    private double noteOffset;
    private int? pendingNoteJump;
    private Rect noteScrollTrack = Rect.Empty;
    private Rect noteScrollThumb = Rect.Empty;
    private double? noteScrollGrab;
    internal event Action<int>? NoteMarkerClicked;
    internal event Func<int, bool>? TransitionClicked;
    internal Func<int, bool>? CanJumpTransition { get; set; }
    internal bool EnglishNotes { get; set; }

    internal void ScrollToNote(int block)
    {
        pendingNoteJump = block;
        InvalidateVisual();
    }
    private double maxNoteOffset;
    private int? hoveredNote;
    private LevelMap? notesMap;
    private readonly List<(Rect Bounds, int Block)> noteRows = new();
    private readonly List<(Point Start, int Block)> noteLineStarts = new();
    private Point? focus;
    private Point? dragStart;
    private Point dragCenter;
    private double dragScale;
    private bool moved;
    internal LevelMap? Map { get; set; }
    internal int Party { get; set; } = -1;
    internal DungeonFacing Facing { get; set; }
    internal bool PartyDirectionUnknown { get; set; }
    internal Point? PreciseParty { get; set; }
    internal double? PartyBearing { get; set; }
    internal int Selection { get; set; } = -1;
    internal event Action<int>? NoteSelected;
    internal event Action<int>? NoteEditRequested;
    internal event Action? MapClicked;

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var backdrop = new Rect(RenderSize);
        dc.DrawRectangle(Brushes.Transparent, null, backdrop);
        var reference = ReferenceStyle;
        noteWidth = NotePaneWidth;
        var paperArea = new Rect(noteWidth, 0, Math.Max(0, ActualWidth - noteWidth), ActualHeight);
        bool plainVertigo = UsesPlainVertigoBackdrop(Map);
        mapInkArea = plainVertigo ? paperArea : PaperSheetEdge.ContentArea(paperArea, paperSheet);
        // The note rail reserves room for map ink and hit targets, not a
        // different full-height strip of backdrop under the short note card.
        if (plainVertigo || TownArt(Map) != null)
            dc.DrawRectangle(TownPaper,null,backdrop);
        else if (Map is { } preview && UsesThorwalCityPlan(preview))
            dc.DrawRectangle(ThorwalAtlasPreview ? (ThorwalAtlasPaving ? ThorwalPavedExterior : ThorwalAtlasFog) : ThorwalFog,null,backdrop);
        else if (paperSheet != 0 && customBackground != null)
            PaperSheetEdge.Draw(dc, backdrop, paperSheet, paperSheetColor, customBackground);
        else
            dc.DrawRectangle(customBackground ?? (UsesSandstoneIcons ? Brushes.Black : Theme==7 ? SilverMapBackground.Value : Theme==8 ? QuillMapBackground.Value : Theme==9 ? EmbossMapBackground.Value : Theme==11 ? ChalkMapBackground.Value : Theme==12 ? ObsidianMapBackground.Value : Theme==DungeonSprites.ChiseledBronze ? BronzeMapBackground.Value : Theme==5 ? KarstMapBackground.Value : reference?.Background)
                ?? (Parchment ? ParchmentPaper : Brushes.Transparent), null, backdrop);

        size = 0;
        var map = Map;
        noteRows.Clear();
        noteScrollTrack = noteScrollThumb = Rect.Empty;
        if (notesMap != map)
        {
            notesMap = map;
            noteOffset = 0;
            hoveredNote = null;
        }
        if (map == null || map.Tiles.Count == 0)
        {
            ClearWorld();
            UpdateMarkerOverlay();
            var message = new FormattedText(EnglishUi ? "No tiles mapped yet" : "Noch keine Felder erfasst", CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight, new Typeface("Segoe UI"), 13, WaterInk, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(message, new Point(Math.Max(0, (ActualWidth - message.Width) / 2), Math.Max(0, (ActualHeight - message.Height) / 2)));
            return;
        }
        if (ActualWidth < 14 || ActualHeight < 14)
        {
            ClearWorld();
            UpdateMarkerOverlay();
            return;
        }

        IEnumerable<int> footprint=UsesThorwalCityPlan(map) && ThorwalAtlasPaving
            ? map.Tiles.Concat(map.ThorwalTerrain.Keys).ToArray() : map.Tiles;
        int left = footprint.Min(tile => tile % map.Width);
        int top = footprint.Min(tile => tile / map.Width);
        int right = footprint.Max(tile => tile % map.Width);
        int bottom = footprint.Max(tile => tile / map.Width);
        view = new Rect(left, top, right - left + 1, bottom - top + 1);

        size = DisplayScale(zoom);
        if (!double.IsFinite(size) || size <= 0)
        {
            size = 0;
            ClearWorld();
            UpdateMarkerOverlay();
            return;
        }
        Point? currentCenter = FollowParty && Party >= 0 ? PreciseParty ?? TileCenter(Party) : focus;
        origin = currentCenter is Point cameraCenter ? CameraOrigin(cameraCenter) : CenteredOrigin();

        var noteNumbers = new Dictionary<int, int>();
        var sharedNumbers = new Dictionary<string, int>(StringComparer.Ordinal);
        int count = 0, symbolCount = 0;
        foreach (int block in map.VisibleNoteBlocks().Order())
        {
            if (map.Categories.ContainsKey(block) || map.Notes.ContainsKey(block))
                noteNumbers.Add(block, --symbolCount);
            else if (map.HasReferenceNotes && !map.Notes.ContainsKey(block))
            {
                string hint = map.ReferenceNote(block, english: true) ?? "";
                if (!sharedNumbers.TryGetValue(hint, out int number))
                    sharedNumbers.Add(hint, number = ++count);
                noteNumbers.Add(block, number);
            }
            else
                noteNumbers.Add(block, ++count);
        }
        PaintWorld(map, reference, noteNumbers);
    }

    private void DrawMapFloor(DrawingContext dc, LevelMap map, ReferencePalette? reference,
        int[] visibleTiles, bool surface, Rect worldCoverage)
    {
        if (RivaArtwork is { } art)
        {
            // Crop to the guarded viewport before scaling, never allocate a city-sized screen bitmap.
            double ratio = 3 / size;
            int x = Math.Clamp((int)Math.Floor(worldCoverage.Left * ratio), 0, art.PixelWidth);
            int y = Math.Clamp((int)Math.Floor(worldCoverage.Top * ratio), 0, art.PixelHeight);
            int right = Math.Clamp((int)Math.Ceiling(worldCoverage.Right * ratio), x, art.PixelWidth);
            int bottom = Math.Clamp((int)Math.Ceiling(worldCoverage.Bottom * ratio), y, art.PixelHeight);
            if (right > x && bottom > y)
            {
                var crop = new System.Windows.Media.Imaging.CroppedBitmap(art, new Int32Rect(x, y, right - x, bottom - y));
                crop.Freeze();
                var zero = Bounds(0).TopLeft;
                dc.DrawImage(crop, new Rect(zero.X + x / ratio, zero.Y + y / ratio,
                    (right - x) / ratio, (bottom - y) / ratio));
            }
            return;
        }
        if (TownArt(map) is { } town)
        {
            DrawMmTownFloor(dc,town,visibleTiles);
            return;
        }
        if (UsesThorwalCityPlan(map))
        {
            DrawThorwalCityFloor(dc,map,visibleTiles);
            return;
        }
        if (RivaSchematic)
        {
            DrawRivaSchematicFloor(dc,map,visibleTiles);
            return;
        }
        Brush? areaAccent = map.Underkeep ? UnderkeepAccent(map.UnderkeepLevelName) : null;
        if (!surface && UsesSandstoneFloor && size >= 8)
            DrawReferenceAssetFloor(dc, map, visibleTiles);
        else if (!surface && FloorIllustration is { } floorArt && size >= 8)
            DrawIllustratedFloor(dc,visibleTiles,floorArt);
        else if (!surface && UsesKarstFloor)
            foreach (int block in visibleTiles) dc.DrawRectangle(KarstDistantStone, null, Bounds(block));
        else if (!surface && floorPattern == FloorPattern.Limestone)
        {
            PaintLimestoneFloor(dc, map, visibleTiles);
        }
        else if (reference != null && !surface)
            DrawReferenceFloor(dc, map, visibleTiles, reference);
        else if (Parchment && !surface)
            DrawPaperMap(dc, visibleTiles, map.Underkeep || map.Grimrock2, areaAccent);
        else if (!surface)
            foreach (int block in visibleTiles)
            {
                var bounds = Bounds(block);
                dc.DrawRectangle(PresetRelief && size >= 10 ? PresetGroundTile : Theme == 2 ? BlueprintFloor : Ground,
                    floorPattern != FloorPattern.Grid ? null : Theme == 2 ? BlueprintGrid : Grid, bounds);
                if (areaAccent != null)
                    dc.DrawRectangle(areaAccent, null, bounds);
            }

        if (surface)
            DrawSurface(dc, map, visibleTiles);
    }

    private void DrawMapInk(DrawingContext dc, LevelMap map, ReferencePalette? reference,
        Dictionary<int, int> noteNumbers, Rect mapViewport, int[] visibleTiles, bool surface, bool lightPreview = false)
    {
        var town=TownArt(map);
        bool plainVertigo=UsesPlainVertigoBackdrop(map);
        bool drawFloorShadows=!plainVertigo;
        var townWall=town!=null ? Stroke(TownBoundary,Math.Clamp(size*.044,.75,1.9)) : null;
        bool cityPlan=UsesThorwalCityPlan(map) || town!=null;
        var markets=UsesThorwalCityPlan(map) ? ThorwalMarketAnchors(map) : null;
        if (!surface && !cityPlan)
            foreach (int block in visibleTiles)
                if (map.FillAt(block) is { } fill)
                {
                    // The blue swatch in Eric's Vertigo book denotes solid
                    // space inside wall runs, not a kind of paving. Blend it
                    // with the blank field instead of coloring individual
                    // revealed pieces of the same wall differently.
                    bool wallInterior=plainVertigo && fill is SolidColorBrush { Color: { R:25,G:25,B:112 } };
                    dc.DrawRectangle(wallInterior ? TownPaper : fill,
                        !wallInterior && floorPattern==FloorPattern.Grid ? reference?.Grid ?? Grid : null,Bounds(block));
                }

        if (!cityPlan && !RivaSchematic && size >= 8 && floorPattern is FloorPattern.Rounded or FloorPattern.Slabs or FloorPattern.Cobble or FloorPattern.Crosses)
            DrawFloorPattern(dc, visibleTiles);

        bool sandstoneWalls=!cityPlan && UsesSandstoneWalls && !lightPreview && !surface && RivaArtwork==null && size>=10;
        var wallArt=WallIllustration;
        bool illustratedWalls=!cityPlan && wallArt.HasValue && !lightPreview && !surface && RivaArtwork==null && size>=10;
        var shapedEdges = !cityPlan && !lightPreview && reference != null && !surface && !manualWallPattern && !sandstoneWalls && !illustratedWalls
            ? DrawReferenceWalls(dc, map, visibleTiles, reference) : null;

        double lineWidth = wallWidth;
        var scaledWall = lineWidth != wallWidth || size < lineWidth * 2
            ? Stroke(wallPen.Brush, Math.Min(lineWidth, Math.Max(.5, size / 2))) : wallPen;
        if (drawFloorShadows && !cityPlan && parchmentRelief && Parchment && !lightPreview && !surface && RivaArtwork == null && size >= 10)
            DrawParchmentWallRelief(dc, map, visibleTiles, shapedEdges, scaledWall.Thickness);

        var detailWall = !lightPreview && wallPattern != WallPattern.Line && size >= 10
            ? Stroke(scaledWall.Brush, Math.Clamp(scaledWall.Thickness * .5, .65, 2)) : null;
        // The effects switch drives motion only; both modes use the same resting art.
        bool projectedFixtures = size >= 17 && AtmosphereMap(map);
        bool projectedLevers = projectedFixtures && ObjectStyle("lever").HasValue;
        HashSet<(int X, int Y, bool Vertical)>? drawnDoors = null, drawnJambControls = null;
        HashSet<(int Edge, bool Vertical, MmReferenceEdgeKind Kind)>? drawnReferenceBarriers = null;
        if (sandstoneWalls)
        {
            if(drawFloorShadows) DrawReferenceAssetShadows(dc,map,visibleTiles);
            shapedEdges=DrawReferenceAssetMasonry(dc,map,visibleTiles);
        }
        else if (illustratedWalls && wallArt is {} material)
        {
            if(drawFloorShadows) DrawIllustratedShadows(dc,map,visibleTiles,material);
            shapedEdges=DrawIllustratedWalls(dc,map,visibleTiles,material);
        }
        else if (!cityPlan && PresetRelief && !lightPreview && !surface && RivaArtwork == null && size >= 10)
        {
            if(drawFloorShadows) DrawPresetContactShadows(dc,map,visibleTiles);

            if (!manualWallPattern)
            {
                var masonry = DrawReliefMasonry(dc, map, visibleTiles);
                if (shapedEdges is null) shapedEdges = masonry;
                else shapedEdges.UnionWith(masonry);
            }
        }
        foreach (int block in visibleTiles)
        {
            var b = Bounds(block);
            if (map.UnderkeepTerrain.TryGetValue(block, out var terrain))
                DrawUnderkeepDetail(dc, terrain, Center(b), size);
            if (size >= 8 && map.MmReferenceEdges.Count > 0)
                DrawMmReferenceEdges(dc, map, block, b, ref drawnReferenceBarriers);
            if ((town!=null || !cityPlan) && !surface && RivaArtwork == null)
            {
                var corners = new[] { b.TopLeft, b.TopRight, b.BottomRight, b.BottomLeft };
                for(int axis=0;axis<2;axis++)
                    if(TryCenteredLoreDoor(map,block,axis,out var centered) &&
                        !FixtureInMotion(CenteredDoorKey(block,axis),lightPreview,door:true))
                    {
                        var (start,end)=CenteredDoorSpan(b,axis);
                        DrawDoor(dc,centered,start,end,symbolScale:MapSymbolScale);
                        if (map.CenteredTileDoors.TryGetValue(block*2+axis,out var nativeDoor) && nativeDoor.Locked)
                            DrawCenteredDoorKeyhole(dc,start,end,MapSymbolScale);
                    }
                for (int side = 0; side < 4; side++)
                {
                    var edge = map.Edge(block, side);
                    var start = corners[side];
                    var end = corners[(side + 1) % 4];
                    if (edge == DungeonEdge.Wall && shapedEdges?.Contains(block * 4 + side) != true)
                    {
                        if(townWall!=null)
                            dc.DrawLine(townWall,start,end);
                        else
                        {
                            bool rough = !lightPreview && wallPattern == WallPattern.Rock && size >= 10;
                            if (rough)
                                DrawRockEdge(dc, scaledWall, start, end);
                            else
                                dc.DrawLine(scaledWall, start, end);
                            if (detailWall != null && !rough)
                                DrawWallPattern(dc, detailWall, start, end);
                        }
                    }
                    bool doorway = edge is DungeonEdge.Door or DungeonEdge.DoorOpen;
                    var feature = map.Wall(block, side);
                    if (feature == DungeonWallFeature.OpenedTerraWall)
                    {
                        var key = (block % map.Width + (side == 1 ? 1 : 0),
                            block / map.Width + (side == 2 ? 1 : 0), (side & 1) != 0);
                        if ((drawnDoors ??= new()).Add(key))
                            DrawOpenedTerraWall(dc, start, end, MapSymbolScale);
                        continue;
                    }
                    if (doorway)
                    {
                        if (IsEdgeToNativeDoorTile(map,block,side)) continue;
                        (start,end)=SternenschweifForgeSymbols.DoorSpan(map,block,side,start,end);
                        // Adjacent explored faces can report the same physical doorway.
                        var key = (block % map.Width + (side == 1 ? 1 : 0),
                            block / map.Width + (side == 2 ? 1 : 0), (side & 1) != 0);
                        if ((size < 8 || !HasMmReferenceBarrier(map, block, side)) && !EdgeReportsCenteredLoreDoor(map,block,side) &&
                            (drawnDoors ??= new()).Add(key) &&
                            !FixtureInMotion(EdgeFixtureKey(block,side,map.Width),lightPreview,door:true))
                        {
                            if (IsTerraPortcullis(map, block, side))
                                DrawTerraPortcullis(dc, start, end, edge == DungeonEdge.DoorOpen ? 1 : 0, MapSymbolScale);
                            else
                                DrawDoor(dc, edge, start, end, symbolScale: MapSymbolScale);
                        }

                        if (UsesLoreJambControl(map, edge, feature, LoreJambControls))
                        {
                            if (!lightPreview && size >= 12 && (drawnJambControls ??= new()).Add(key))
                                DrawDoorJambControl(dc, start, end, MapSymbolScale);
                            continue;
                        }
                    }
                    if (feature != DungeonWallFeature.None &&
                        (feature is not (DungeonWallFeature.Lever or DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff) ||
                         !FixtureInMotion(int.MinValue+block*4+side,lightPreview)))
                    {
                        if (projectedLevers &&
                            feature is (DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff))
                            DrawThrowingLeverSprite(dc,start,end,feature==DungeonWallFeature.LeverOn ? 1 : -1,MapSymbolScale);
                        else
                            DrawWallFeature(dc, feature, start, end, size, MapSymbolScale);
                    }
                }
                DrawFloor(dc, map.Floor(block), Center(b), size, MapSymbolScale);
            }
            var townSign=size>=13 && town!=null ? VisibleTownPlace(map,town,block) : null;
            if (townSign is {} townPlace)
                DrawMmTownPlace(dc,townPlace,Center(b));
            else if (size >= 13 && map.MarkerAt(block) is { } marker &&
                (markets==null || marker!="Ma" || markets.Contains(block)))
            {
                if (map.Grimrock2 && marker == "GrimrockChest")
                    DrawGrimrockMarker(dc, Center(b), size * .58, crystal: false, symbolScale: MapSymbolScale);
                else if (marker == "GrimrockCrystal")
                    DrawGrimrockMarker(dc, Center(b), size * .58, crystal: true, symbolScale: MapSymbolScale);
                else if (map.Underkeep && marker is "T" or "UnderkeepDoorOpen" or "UnderkeepDoorClosed")
                    DrawUnderkeepDoor(dc, marker, Center(b), size, map.UnderkeepDoorDirections.GetValueOrDefault(block), MapSymbolScale);
                else if(!DrawBladeTownPlace(dc,map,marker,Center(b),BladeTownPlaceWidth(size,MapSymbolScale)))
                {
                    var caption = NoteText(marker, Math.Min(14, size * .57) * MapSymbolScale, Brushes.Black, size, true);
                    dc.DrawText(caption, new Point(b.X + (size - caption.Width) / 2, b.Y + (size - caption.Height) / 2));
                }
            }
            if (map.UnderkeepLandmarks.TryGetValue(block, out var landmark))
                DrawUnderkeepLandmark(dc, landmark, Center(b), size);
            // The city sign already identifies a reference note on this tile.
            // Keep user-authored markers above it and preserve the same hit area.
            if (noteNumbers.ContainsKey(block) &&
                (townSign==null || map.Notes.ContainsKey(block) || map.Categories.ContainsKey(block)))
                DrawMapNote(dc, map, block, b);
            if (size >= 12 && CanJumpTransition?.Invoke(block) == true)
                dc.DrawEllipse(null, Stroke(WaterInk, 1.4), Center(b), size * .39, size * .39);
            if (block == Selection)
                dc.DrawRectangle(null, Selected, b);
        }
        if (!lightPreview && size >= 12 && map.Geometry is { LorePlaces.Length: >0 } loreGeometry)
            foreach (var place in loreGeometry.LorePlaces)
                if (place.VisibleTile(map.Tiles) is int tile && mapViewport.IntersectsWith(Bounds(tile)))
                    DrawLorePlace(dc,place,LorePlaceCenter(place,Bounds(tile)),place.ApproachFace>=0
                        ? Math.Min(LorePlaceSymbolExtent(size,MapSymbolScale,UsesSandstoneIcons),size*.69)
                        : LorePlaceSymbolExtent(size,MapSymbolScale,UsesSandstoneIcons));
        if (RivaPlaces.Length > 0) DrawRivaLandmarks(dc,mapViewport);
        if (size >= 12)
            foreach (var (x, y, text) in map.Reference?.Labels ?? map.Labels)
            {
                if (map.Reference != null && !map.Tiles.Contains((int)Math.Floor(y) * map.Width + (int)Math.Floor(x)))
                    continue;
                var anchor = Bounds(0).TopLeft + new Vector(x * size, y * size);
                var label = NoteText(text, Math.Min(14, size * .65), Brushes.Black, size * 6, true);
                dc.DrawRoundedRectangle(Brushes.AliceBlue, null, new Rect(anchor, new Size(label.Width + 8, label.Height + 3)), 3, 3);
                dc.DrawText(label, anchor + new Vector(4, 1));
            }

        foreach (var (x, y, title) in map.GrimrockRegionLabels)
        {
            var center = Bounds(0).TopLeft + new Vector(x * size, y * size);
            var label = NoteText(title, Math.Clamp(size * 2, 9, 18), Brushes.FloralWhite,
                Math.Max(50, size * 30), true);
            var anchor = new Point(center.X - label.Width / 2, center.Y);
            dc.DrawRoundedRectangle(PaperWallInk, null,
                new Rect(anchor - new Vector(5, 3), new Size(label.Width + 10, label.Height + 6)), 3, 3);
            dc.DrawText(label, anchor);
        }

        if (size >= 16)
            foreach (var (block, location) in map.UnderkeepLabels)
            {
                if (!map.Tiles.Contains(block) || !mapViewport.IntersectsWith(Bounds(block)))
                    continue;
                string? caption = location.Text(EnglishNotes);
                if (string.IsNullOrWhiteSpace(caption))
                    continue;
                var cell = Bounds(block);
                var label = NoteText(caption, Math.Clamp(size * .53, 10, 16), Brushes.FloralWhite,
                    Math.Min(320, size * 10), true);
                var anchor = location.Alignment switch
                {
                    0 => new Point(cell.X + (size - label.Width) / 2, cell.Y - label.Height - 3),
                    1 => new Point(cell.X - label.Width - 5, cell.Y + (size - label.Height) / 2),
                    _ => new Point(cell.Right + 5, cell.Y + (size - label.Height) / 2)
                };
                dc.DrawRoundedRectangle(PaperWallInk, null,
                    new Rect(anchor - new Vector(3, 1), new Size(label.Width + 6, label.Height + 2)), 3, 3);
                dc.DrawText(label, anchor);
            }

    }

    private void DrawRivaLandmarks(DrawingContext dc, Rect viewport)
    {
        Point zero=Bounds(0).TopLeft;
        var placed=new List<Rect>();
        var labelInk=Ink(245,231,194);
        var back=Tint(235,24,31,42);
        var outline=Stroke(Ink(105,87,53),1);
        foreach (var place in RivaPlaces)
        {
            if(place==rivaPlaceFocus)continue; // the selected label is in the foreground layer
            Point pin=zero+new Vector(place.Center.X*size,place.Center.Y*size);
            if(!viewport.Contains(pin))continue;
            double markerWidth=IsRivaObstacle(place.Kind) ? RivaObstacleBadgeWidth(size,MapSymbolScale) : 0;
            if(markerWidth>0)DrawRivaObstacleGlyph(dc,pin,place.Kind,markerWidth);
            else dc.DrawEllipse(labelInk,outline,pin,4.5,4.5);
            // Keep the label outside the badge even when the map symbols are enlarged.
            var name=NoteText(place.Name,11.5,labelInk,205,true);
            var position=pin+new Vector(markerWidth>0 ? markerWidth/2+5 : 8,-7);
            var box=new Rect(position-new Vector(4,1),new Size(name.Width+8,name.Height+2));
            if(placed.Any(r=>r.IntersectsWith(box)))continue;
            placed.Add(box);
            dc.DrawRoundedRectangle(back,outline,box,3,3);
            dc.DrawText(name,position);
        }
    }

    private static bool IsRivaObstacle(string kind)=>
        kind is "door-open" or "door-shut" or "stairs" or "gate-open" or "gate-shut" or "rubble" or "passage-open";

    internal (string Kind,string Name)[] RivaObstacleLegend() =>
        Map?.NoteProfile!=RivaDosLive.Profile ? [] : RivaPlaces
            .Where(p=>IsRivaObstacle(p.Kind)).Select(p=>(p.Kind,p.Name)).Distinct()
            .OrderBy(p=>p.Kind,StringComparer.Ordinal).ThenBy(p=>p.Name,StringComparer.Ordinal).ToArray();

    // Keep an overview badge readable, but don't magnify it like world geometry.
    // The WPF legend intentionally uses a constant swatch size.
    internal static double RivaObstacleBadgeWidth(double cellSize,double scale)=>
        Math.Clamp((10+Math.Clamp(cellSize,0,50)*.18)*scale,8,24);

    internal void DrawRivaObstacleGlyph(DrawingContext dc,Point pin,string kind,double width=14)
    {
        double magnification=width/14;
        dc.PushTransform(new ScaleTransform(magnification,magnification,pin.X,pin.Y));
        var back=Tint(235,24,31,42);
        var rim=Stroke(Brushes.Black,1.4);
        var plate=new Rect(pin.X-7,pin.Y-7,14,14);
        var color=kind is "door-open" or "gate-open" or "passage-open" ? Ink(143,223,174)
            : kind is "door-shut" or "gate-shut" or "rubble" ? Ink(255,174,103) : Ink(130,205,252);
        dc.DrawRoundedRectangle(back,rim,plate,3,3);
        var pen=Stroke(color,1.7);
        if(kind=="stairs")
            for(int i=0;i<3;i++)
            {
                var step=pin+new Vector(-4+i*3,4-i*3);
                dc.DrawLine(pen,step,step+new Vector(3,0));
                dc.DrawLine(pen,step+new Vector(3,0),step+new Vector(3,-3));
            }
        else if(kind is "gate-shut" or "gate-open")
        {
            var end=kind=="gate-open" ? -1 : 5;
            dc.DrawLine(pen,pin+new Vector(-4,-5),pin+new Vector(4,-5));
            for(int i=-4;i<=4;i+=4)
                dc.DrawLine(pen,pin+new Vector(i,-5),pin+new Vector(i,end));
            if(kind=="gate-shut")dc.DrawLine(pen,pin+new Vector(-4,1),pin+new Vector(4,1));
        }
        else if(kind=="rubble")
        {
            dc.DrawEllipse(color,null,pin+new Vector(-3,2),2,2);
            dc.DrawEllipse(color,null,pin+new Vector(3,2),2,2);
            dc.DrawEllipse(color,null,pin+new Vector(0,-2),2,2);
        }
        else if(kind=="passage-open")
        {
            dc.DrawLine(pen,pin+new Vector(-4,0),pin+new Vector(4,0));
            dc.DrawLine(pen,pin+new Vector(4,0),pin+new Vector(0,-4));
            dc.DrawLine(pen,pin+new Vector(4,0),pin+new Vector(0,4));
        }
        else
        {
            dc.DrawRectangle(null,pen,new Rect(pin.X-4,pin.Y-5,8,10));
            if(kind=="door-open")dc.DrawLine(pen,pin+new Vector(-4,-5),pin+new Vector(0,3));
            else dc.DrawEllipse(color,null,pin+new Vector(2,0),1,1);
        }
        dc.Pop();
    }

    internal static DungeonTileFeature FacingUnmappedObstacle(LevelMap map, int party, DungeonFacing facing)
    {
        if (map.Geometry is null || !map.Tiles.Contains(party)) return DungeonTileFeature.None;
        int x = party % map.Width, y = party / map.Width;
        switch (facing)
        {
            case DungeonFacing.North: --y; break;
            case DungeonFacing.East: ++x; break;
            case DungeonFacing.South: ++y; break;
            case DungeonFacing.West: --x; break;
            default: return DungeonTileFeature.None;
        }
        if (x < 0 || y < 0 || x >= map.Width || y >= map.Height) return DungeonTileFeature.None;
        int ahead = y * map.Width + x;
        if (map.Tiles.Contains(ahead)) return DungeonTileFeature.None;
        var feature = map.Floor(ahead);
        return map.Geometry.ShowsBreakableFace(new System.Drawing.Point(party % map.Width, party / map.Width), facing, feature)
            ? feature : DungeonTileFeature.None;
    }

    private void DrawParty(DrawingContext dc, LevelMap map, Rect mapViewport)
    {
        bool tour = demoWalk && walkingFigure && tourMap == map && tourParty >= 0;
        int displayTile = tour ? tourParty : Party;
        if (!tour && !PartyDirectionUnknown && size >= 10 &&
            FacingUnmappedObstacle(map, Party, Facing) is var obstacle && obstacle != DungeonTileFeature.None)
        {
            var step = Facing switch
            {
                DungeonFacing.North => new Vector(0, -1), DungeonFacing.East => new Vector(1, 0),
                DungeonFacing.South => new Vector(0, 1), _ => new Vector(-1, 0)
            };
            // Mark the approach edge without painting a floor or adding a visited tile.
            var marker = Center(Bounds(Party)) + step * (size * .50);
            if (mapViewport.Contains(marker))
                DrawFloor(dc, obstacle, marker, size * .72, MapSymbolScale);
        }
        Point? precise = tour ? null : PreciseParty;
        if (displayTile >= 0 && mapViewport.IntersectsWith(Bounds(displayTile)))
        {
            var cell = Bounds(displayTile);
            if (map.Grimrock2 && !CanDrawWalkingFigure(map,displayTile) && DrawGrimrockParty(dc, Center(cell)))
                return;
            var center = precise is Point point
                ? new Point(cell.X+(point.X-Math.Floor(point.X))*size,cell.Y+(point.Y-Math.Floor(point.Y))*size)
                : Center(cell);
            if (PartyDirectionUnknown)
            {
                double radius = size * .23;
                dc.DrawEllipse(DarkSymbols ? PaperParty : Mint, null, center, radius, radius);
                return;
            }

            var facing = !tour && PartyBearing is double radians ? new Vector(Math.Sin(radians),-Math.Cos(radians))
                : (tour ? tourFacing : (int)Facing) switch { 0 => new(0,-1), 1 => new(1,0), 2 => new(0,1), _ => new(-1,0) };
            if (TryDrawWalkingFigure(dc,map,center,facing,displayTile,precise)) return;
            var cross = new Vector(-facing.Y, facing.X);
            if (map.NoteProfile == RivaDosLive.Profile)
            {
                DrawRivaPartyArrow(dc, center, facing, cross, size);
                return;
            }

            if (PresetRelief && size >= 12 && RivaArtwork == null)
            {
                if (UsesSandstoneIcons || Theme is 8 or 11 or 12) DrawReferenceAssetArrow(dc,center,facing,size,Theme);
                else DrawFacetedParty(dc, center, facing, cross, size);
                return;
            }
            Polygon(dc, DarkSymbols ? PaperParty : Mint, center + facing * (size * .35),
                center - facing * (size * .25) + cross * (size * .25),
                center - facing * (size * .25) - cross * (size * .25));
        }
    }

    private static readonly Brush RivaPartyFill = Ink(255, 199, 39);
    private static readonly Pen RivaPartyOuter = RivaPartyPen(Ink(14, 23, 33), 5);
    private static readonly Pen RivaPartyInner = RivaPartyPen(Brushes.White, 1.65);

    private static Pen RivaPartyPen(Brush brush, double width)
    {
        var pen = new Pen(brush, width) { LineJoin = PenLineJoin.Round };
        pen.Freeze();
        return pen;
    }

    private static void DrawRivaPartyArrow(DrawingContext dc, Point center, Vector facing, Vector cross, double tileSize)
    {
        // Use screen-space dimensions: Riva's world grid is much finer than a dungeon tile.
        double length = Math.Clamp(tileSize * .85, 32, 44);
        var arrow = new StreamGeometry();
        using (var path = arrow.Open())
        {
            path.BeginFigure(center + facing * (length * .55), true, true);
            path.LineTo(center - facing * (length * .45) + cross * (length * .37), true, false);
            path.LineTo(center - facing * (length * .20), true, false);
            path.LineTo(center - facing * (length * .45) - cross * (length * .37), true, false);
        }
        dc.DrawGeometry(null, RivaPartyOuter, arrow);
        dc.DrawGeometry(RivaPartyFill, RivaPartyInner, arrow);
    }

    private bool DrawGrimrockParty(DrawingContext dc, Point center)
    {
        dc.PushTransform(new RotateTransform(((int)Facing - (int)DungeonFacing.East) * 90, center.X, center.Y));
        bool drawn = Grimrock2Sprites.Draw(dc, 10, 1, center, size * .72);
        dc.Pop();
        return drawn;
    }

    private void DrawParchmentWallRelief(DrawingContext dc, LevelMap map, int[] tiles,
        HashSet<int>? shapedEdges, double thickness)
    {
        // A single cached, down-right shadow under the ink, not a bitmap effect.
        double offset = Math.Clamp(size * .065, 1, 2.8);
        var shadow = new StreamGeometry();
        var seen = new HashSet<(Point, Point)>();
        using (var path = shadow.Open())
        {
            foreach (int block in tiles)
            {
                Rect b = Bounds(block);
                b.Offset(offset, offset);
                for (int side = 0; side < 4; side++)
                {
                    if (map.Edge(block, side) != DungeonEdge.Wall || shapedEdges?.Contains(block * 4 + side) == true)
                        continue;
                    var (start, end) = side switch
                    {
                        0 => (b.TopLeft, b.TopRight),
                        1 => (b.TopRight, b.BottomRight),
                        2 => (b.BottomLeft, b.BottomRight),
                        _ => (b.TopLeft, b.BottomLeft)
                    };
                    if (!seen.Add((start, end)))
                        continue;
                    path.BeginFigure(start, false, false);
                    path.LineTo(end, true, false);
                }
            }
        }
        shadow.Freeze();
        dc.DrawGeometry(null, Stroke(PaperWallShadow, Math.Min(size * .23, thickness + 1.05)), shadow);
    }

    private void DrawWallPattern(DrawingContext dc, Pen detail, Point start, Point end)
    {
        var along = (end - start) / size;
        var outside = new Vector(along.Y, -along.X);
        double depth = Math.Min(size * .24, Math.Max(3, wallWidth + 2));
        if (wallPattern == WallPattern.Stipple)
        {
            double radius = Math.Clamp(size * .035, .6, 2.2);
            foreach (var (alongEdge, outward) in MapPatternGeometry.BorderDots)
            {
                var dot = start + (end - start) * alongEdge + outside * (size * outward);
                dc.DrawEllipse(detail.Brush, null, dot, radius, radius);
            }
            return;
        }
        if (wallPattern == WallPattern.Engraving)
        {
            int row = 0;
            foreach (var (from, to, reach) in WallOrnaments.Engraving)
            {
                bool inner = row++ % 2 == 0;
                var a = start + (end - start) * (inner ? from : to) + outside * (size * (inner ? .045 : .095));
                var b = start + (end - start) * (inner ? to : from) + outside * (size * reach);
                dc.DrawLine(detail, a, b);
            }
            return;
        }
        if (wallPattern == WallPattern.Ashlar)
        {
            foreach (var (from, to, height) in WallOrnaments.Ashlar)
            {
                var a = start + (end - start) * from + outside * (size * .045);
                var b = start + (end - start) * to + outside * (size * .045);
                var top = outside * (size * height);
                var block = new StreamGeometry();
                using (var path = block.Open())
                {
                    path.BeginFigure(a, true, true);
                    path.PolyLineTo([a + top, b + top, b], true, false);
                }
                dc.DrawGeometry(DarkTile, detail, block);
            }
            return;
        }
        if (wallPattern is WallPattern.DoubleLine or WallPattern.Masonry)
        {
            dc.DrawLine(detail, start + outside * depth - along * depth, end + outside * depth + along * depth);
            if (wallPattern == WallPattern.Masonry)
                for (int joint = 1; joint <= 3; joint++)
                {
                    var point = start + (end - start) * (joint / 4.0);
                    dc.DrawLine(detail, point, point + outside * depth);
                }
            return;
        }
        int marks = Math.Max(1, (int)(size / 6));
        for (int i = 0; i < marks; i++)
        {
            double offset = (i + .5) * size / marks;
            dc.DrawLine(detail, start + along * offset,
                start + along * Math.Min(size, offset + depth * .65) + outside * depth);
        }
    }

    private void DrawRockEdge(DrawingContext dc, Pen pen, Point start, Point end)
    {
        if (start.X > end.X || start.Y > end.Y)
            (start, end) = (end, start);
        var axis = end - start;
        var normal = new Vector(axis.Y, -axis.X) / size;
        // Keep both corners on the grid so adjacent rock edges meet.
        var previous = start;
        for (int i = 1; i < RockProfile.Length; i++)
        {
            var next = start + axis * (i / (double)(RockProfile.Length - 1))
                + normal * (RockProfile[i] * Math.Min(4, size * .12));
            dc.DrawLine(pen, previous, next);
            previous = next;
        }
    }

    private void DrawFloorPattern(DrawingContext dc, int[] tiles)
    {
        var rim = Stroke(TileHighlight, Math.Clamp(size * .03, .6, 1.5));
        foreach (int tile in tiles)
        {
            var bounds = Bounds(tile);
            if (floorPattern == FloorPattern.Cobble)
            {
                var points = MapPatternGeometry.CobbleOutline;
                var geometry = new StreamGeometry();
                using (var path = geometry.Open())
                {
                    Point At((double X, double Y) p) => bounds.TopLeft + new Vector(size * p.X, size * p.Y);
                    path.BeginFigure(At(points[0]), true, true);
                    foreach (var point in points[1..])
                        path.LineTo(At(point), true, false);
                }
                dc.DrawGeometry(tile % 3 == 0 ? DarkTile : LightTile, rim, geometry);
                continue;
            }
            if (floorPattern == FloorPattern.Crosses)
            {
                double arm = Math.Clamp(size * .045, .7, 3.2);
                foreach (var (x, y) in MapPatternGeometry.WayCrosses)
                {
                    var center = bounds.TopLeft + new Vector(size * x, size * y);
                    dc.DrawLine(rim, center - new Vector(arm, 0), center + new Vector(arm, 0));
                    dc.DrawLine(rim, center - new Vector(0, arm), center + new Vector(0, arm));
                }
                continue;
            }
            bounds.Inflate(-size * .09, -size * .09);
            if (floorPattern == FloorPattern.Rounded)
            {
                dc.DrawRoundedRectangle(LightTile, rim, bounds, size * .18, size * .18);
                continue;
            }
            var stone = tile % 3 == 0 ? LightTile : DarkTile;
            dc.DrawRoundedRectangle(stone, null, bounds, size * .045, size * .045);
            dc.DrawLine(rim, bounds.TopLeft, bounds.TopRight);
            dc.DrawLine(rim, bounds.TopLeft, bounds.BottomLeft);
        }
    }

    private readonly Dictionary<string, FormattedText> noteLayoutCache = new(StringComparer.Ordinal);
    private (LevelMap Map, double Width, double FontSize, Brush Ink, double Dpi, bool English)? noteLayoutKey;

    private void DrawNotes(DrawingContext dc, LevelMap map, Dictionary<int, int> noteNumbers)
    {
        const double top = 28;
        const double headingHeight = 29;
        var ink = Parchment ? Amber : Ice;
        var accent = Parchment ? Amber : Mint;
        const double badgeSize = 22;
        var layoutKey = (map, noteWidth, NoteFontSize, ink, VisualTreeHelper.GetDpi(this).PixelsPerDip, EnglishNotes);
        if (noteLayoutKey != layoutKey)
        {
            noteLayoutCache.Clear();
            noteLayoutKey = layoutKey;
        }
        var entries = noteNumbers.GroupBy(entry => entry.Value).Select(group =>
        {
            var entry = group.FirstOrDefault(entry => entry.Key == Selection, group.First());
            string? category = map.Categories.GetValueOrDefault(entry.Key);
            string content = map.DisplayNote(entry.Key, EnglishNotes);
            if (category != null && string.IsNullOrWhiteSpace(content))
                content = $"{(EnglishUi ? "Tile" : "Feld")} {entry.Key % map.Width}, {entry.Key / map.Width}";
            if (!noteLayoutCache.TryGetValue(content, out var formatted))
            {
                if (noteLayoutCache.Count > 2048)
                    noteLayoutCache.Clear();
                noteLayoutCache.Add(content, formatted = NoteText(content, NoteFontSize, ink, noteWidth - 34 - badgeSize, false));
            }
            return (Block: entry.Key, Number: entry.Value, Text: formatted, Category: category);
        }).ToArray();
        bool grouped = entries.Any(entry => !string.IsNullOrEmpty(entry.Category));
        var rows = entries.GroupBy(entry => entry.Category ?? "")
            .OrderBy(group => group.Key.Length == 0)
            .ThenBy(group => group.Key, StringComparer.CurrentCultureIgnoreCase)
            .SelectMany(group => group.Select((entry, index) =>
            {
                string? heading = grouped && index == 0
                    ? (group.Key.Length == 0 ? MainWindow.UncategorizedNoteLabel(EnglishUi)
                        : MainWindow.NoteCategoryLabel(group.Key, EnglishUi)) : null;
                double height = Math.Max(27, entry.Text.Height + 12) + (heading == null ? 0 : headingHeight);
                return (entry.Block, entry.Number, entry.Text, Heading: heading, Height: height);
            })).ToArray();
        double rowsHeight=rows.Sum(row=>row.Height);
        double panelHeight=Math.Min(Math.Max(0,ActualHeight-2),top+rowsHeight+8);
        ShowNotePane(panelHeight);
        // Paint the animated card itself, not a canvas-height rectangle that
        // only looks short when the contents' animation clip is applied.
        dc.DrawGeometry(Parchment ? NoteCardPaper : NoteCardDark, null, notePaneShape);
        DrawNotePaneOrnaments(dc);
        double headingLeft=noteWidth>=140 ? 29 : 16;
        dc.DrawText(NoteText(EnglishUi ? $"Notes ({rows.Length})" : $"Notizen ({rows.Length})",
            12, ink, noteWidth-NoteSearchInset-headingLeft-3, true), new Point(headingLeft, 7));
        double viewportHeight = Math.Max(0,panelHeight-top-8);
        if (viewportHeight == 0)
            return;
        maxNoteOffset = Math.Max(0, rowsHeight - viewportHeight);
        if (pendingNoteJump is int target)
        {
            noteOffset = rows.TakeWhile(row => row.Number != noteNumbers.GetValueOrDefault(target)).Sum(row => row.Height);
            pendingNoteJump = null;
        }
        noteOffset = Math.Clamp(noteOffset, 0, maxNoteOffset);
        var listBounds = new Rect(0, top, noteWidth - 4, viewportHeight);
        double y = top - noteOffset;
        foreach (var (block, _, text, heading, height) in rows)
        {
            double rowTop = y;
            if (heading != null)
            {
                if (y + headingHeight > listBounds.Top && y < listBounds.Bottom)
                {
                    dc.PushClip(new RectangleGeometry(listBounds));
                    var band = new Rect(5, y + 3, noteWidth - 20, headingHeight - 7);
                    var label = NoteText(heading, 13, ink, band.Width - 10, true);
                    DrawNoteCategoryAccent(dc, band, label.Width);
                    dc.DrawText(label, Center(band) - new Vector(label.Width / 2, label.Height / 2));
                    dc.Pop();
                }
                rowTop += headingHeight;
            }
            var row = new Rect(5, rowTop, noteWidth - 20, y + height - rowTop - 3);
            y += height;
            var visible = Rect.Intersect(row, listBounds);
            if (visible.IsEmpty || visible.Height <= 0)
                continue;
            noteRows.Add((visible, block));
            noteLineStarts.Add((new Point(row.Right, visible.Top + visible.Height / 2), block));
            dc.PushClip(new RectangleGeometry(listBounds));
            if (block == hoveredNote)
                dc.DrawRoundedRectangle(Parchment ? Tint(45, 33, 83, 126) : Tint(45, 113, 227, 207), null, row, 3, 3);
            if (block == Selection)
                dc.DrawRectangle(null, Stroke(ink, 1), row);
            var badgeCenter = new Point(row.X + 3 + badgeSize / 2, row.Y + 13);
            DrawNoteSymbol(dc, map, block, NoteSymbol(map, block), badgeCenter, 20);
            dc.DrawText(text, new Point(row.X + badgeSize + 5, row.Y + 4));
            dc.Pop();
        }
        if (maxNoteOffset > 0)
        {
            noteScrollTrack = new Rect(noteWidth - 13, top, 8, viewportHeight);
            double thumbHeight = Math.Min(viewportHeight, Math.Max(21, viewportHeight * viewportHeight / (maxNoteOffset + viewportHeight)));
            double thumbY = top + (viewportHeight - thumbHeight) * noteOffset / maxNoteOffset;
            noteScrollThumb = new Rect(noteScrollTrack.X, thumbY, noteScrollTrack.Width, thumbHeight);
            dc.DrawRoundedRectangle(null, Parchment ? NotePanePaperRim : NotePaneDarkRim,noteScrollTrack,4,4);
            dc.DrawRoundedRectangle(accent, null, noteScrollThumb, 4, 4);
        }
    }

    private void DragNoteScroll(double y)
    {
        double travel = noteScrollTrack.Height - noteScrollThumb.Height;
        if (travel <= 0)
            return;
        noteOffset = Math.Clamp((y - noteScrollTrack.Top - noteScrollGrab!.Value) / travel, 0, 1) * maxNoteOffset;
        RedrawScreenNotes();
    }

    private double NoteSymbolSize => IsRivaCity ? Math.Max(17, size * .72) : size * .72;
    private static double NoteSymbolBox(double size) => Math.Min(size, 32);
    private readonly Dictionary<(string Symbol, bool Dark, bool Paper, double Dpi), DrawingGroup> classicNoteShapes = new();

    private void DrawMapNote(DrawingContext dc, LevelMap map, int block, Rect field) =>
        DrawNoteSymbol(dc, map, block, NoteSymbol(map, block), Center(field), NoteSymbolSize, onMap: true);

    private void DrawNoteSymbol(DrawingContext dc, LevelMap map, int block, string symbol, Point center, double symbolSize, bool onMap = false)
    {
        double box = NoteSymbolBox(symbolSize) * (onMap ? MapSymbolScale : 1);
        if (onMap && IsRivaCity)
            dc.DrawEllipse(Tint(192, 22, 32, 39), Stroke(Tint(220, 237, 232, 214), 1),
                center, box * .5, box * .5);
        int category = MainWindow.MarkerCategoryId(map.Categories.GetValueOrDefault(block));
        if (category < 0 && symbol == "✎") category = 0;
        if (symbolSize >= 12 && category >= 0 && MarkerPreviewSprite?.Invoke(category) is { } sprite)
        {
            dc.DrawImage(sprite, onMap ? MarkerInkFootprint.Fit(sprite,center,box*.90) : CenteredSpriteRect(center,box));
            return;
        }
        double inkSize = onMap ? box * .90 : symbolSize * .75;
        if (map.Grimrock2 && symbol == "×" && Grimrock2Sprites.Draw(dc, 14, 4, center, inkSize))
            return;
        if (!onMap)
        {
            DrawClassicNoteSymbol(dc, map, block, symbol, center, symbolSize);
            return;
        }
        // Fit the ink of each classic glyph inside the same box as themed sprites.
        var key = (symbol, DarkSymbols, Parchment, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        if (!classicNoteShapes.TryGetValue(key, out var glyph))
        {
            glyph = new DrawingGroup();
            using (var shape = glyph.Open())
                DrawClassicNoteSymbol(shape, map, block, symbol, new Point(), 24);
            glyph.Freeze();
            classicNoteShapes.Add(key, glyph);
        }
        var bounds = glyph.Bounds;
        double extent = Math.Max(bounds.Width, bounds.Height);
        if (bounds.IsEmpty || extent <= 0)
            return;
        double fit = inkSize / extent;
        dc.PushTransform(new MatrixTransform(fit, 0, 0, fit,
            center.X - (bounds.X + bounds.Width / 2) * fit,
            center.Y - (bounds.Y + bounds.Height / 2) * fit));
        dc.DrawDrawing(glyph);
        dc.Pop();
    }

    private void DrawClassicNoteSymbol(DrawingContext dc, LevelMap map, int block, string symbol, Point center, double symbolSize)
    {
        Brush symbolInk = symbol switch
        {
            "?" => Ink(56, 155, 245),
            "!" => Ink(255, 211, 48),
            "ℹ" => Ink(80, 180, 224),
            "✓" => Ink(96, 182, 84),
            "↗" => Ink(82, 194, 170),
            _ => NoteInk(map, block)
        };
        if (symbol == "🔑")
        {
            double unit = symbolSize / 20;
            var stem = new Point(center.X - unit, center.Y + 3 * unit);
            var tip = new Point(center.X + 7 * unit, center.Y + 3 * unit);
            dc.DrawEllipse(null, Stroke(Brushes.Black, 3.6 * unit), center - new Vector(5 * unit, 0), 3.5 * unit, 3.5 * unit);
            dc.DrawEllipse(null, Stroke(Brushes.Gold, 2 * unit), center - new Vector(5 * unit, 0), 3.5 * unit, 3.5 * unit);
            foreach (var pen in new[] { Stroke(Brushes.Black, 3.6 * unit), Stroke(Brushes.Gold, 2 * unit) })
            {
                dc.DrawLine(pen, stem, tip);
                dc.DrawLine(pen, tip, tip - new Vector(0, 3 * unit));
                dc.DrawLine(pen, tip - new Vector(3 * unit, 0), tip - new Vector(3 * unit, 2 * unit));
            }
            return;
        }
        var text = NoteText(symbol, symbolSize, symbolInk, symbolSize * 2, true);
        var glyph = text.BuildGeometry(new Point());
        Rect bounds = glyph.Bounds;
        double scale = symbol == "×" ? symbolSize * .75 / Math.Max(bounds.Width, bounds.Height) : 1;
        dc.PushTransform(new MatrixTransform(scale, 0, 0, scale,
            center.X - (bounds.X + bounds.Width / 2) * scale,
            center.Y - (bounds.Y + bounds.Height / 2) * scale));
        dc.DrawGeometry(symbolInk, Stroke(Brushes.Black, Math.Clamp(symbolSize * .045, .5, 2) / scale), glyph);
        dc.Pop();
    }

    private bool HitsNoteMarker(Point point, int block) =>
        (point - Center(Bounds(block))).Length <= Math.Max(4, NoteSymbolBox(NoteSymbolSize) * MapSymbolScale / 2);

    private static string NoteSymbol(LevelMap map, int block) => map.Categories.GetValueOrDefault(block) switch
    {
        "Hinweis" => "ℹ",
        "Schlüssel" => "🔑",
        "Offen" => "↗",
        "Erledigt" => "✓",
        "× Gesperrt" => "×",
        "? Unklar" => "?",
        "! Wichtig" => "!",
        _ => map.Categories.ContainsKey(block) || map.Notes.ContainsKey(block) ? "✎" : "ℹ"
    };

    internal static string NoteLabel(LevelMap map, int block, string note, bool english)
    {
        var category = map.Categories.GetValueOrDefault(block);
        return string.IsNullOrEmpty(category) ? note : $"[{MainWindow.NoteCategoryLabel(category, english)}] {note}";
    }

    private Brush NoteInk(LevelMap map, int block) => map.Categories.GetValueOrDefault(block) switch
    {
        "Schlüssel" => FixtureInk,
        "Offen" => ObjectInk,
        "Erledigt" => Parchment ? PaperStairs : Lime,
        "× Gesperrt" => Ink(151, 42, 47),
        "? Unklar" => Ink(36, 91, 146),
        "! Wichtig" => Ink(150, 80, 15),
        _ => WaterInk
    };

    private void DrawNoteLine(DrawingContext dc, Pen pen, Point start, Point anchor)
    {
        var bend = new Point(noteWidth + 8, start.Y);
        dc.DrawLine(pen, start, bend);
        dc.DrawLine(pen, bend, anchor);
    }

    private FormattedText NoteText(string text, double fontSize, Brush ink, double width, bool heading) =>
        new(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, heading ? FontWeights.SemiBold : FontWeights.Normal, FontStretches.Normal),
            fontSize, ink, VisualTreeHelper.GetDpi(this).PixelsPerDip)
        { MaxTextWidth = Math.Max(1, width), Trimming = TextTrimming.None };

    private void DrawSurface(DrawingContext dc, LevelMap map, int[] tiles)
    {
        foreach (var run in tiles.Order().GroupBy(block => block / map.Width))
        {
            int start = -1, end = -1;
            Brush? brush = null;
            foreach (int block in run)
            {
                var next = map.FillAt(block) ?? Ground;
                if (block != end + 1 || next != brush)
                {
                    if (start >= 0)
                        dc.DrawRectangle(brush, null, new Rect(Bounds(start).TopLeft, Bounds(end).BottomRight));
                    start = block;
                    brush = next;
                }
                end = block;
            }
            if (start >= 0)
                dc.DrawRectangle(brush, null, new Rect(Bounds(start).TopLeft, Bounds(end).BottomRight));
        }
    }

    private void DrawMapGrid(DrawingContext dc, bool surface)
    {
        if (floorPattern != FloorPattern.Grid || !surface || size < 7)
            return;
        double gridStart = noteWidth + ((origin.X - noteWidth) % size + size) % size;
        for (double x = gridStart; x < ActualWidth; x += size)
            dc.DrawLine(Grid, new Point(x, 0), new Point(x, ActualHeight));
        for (double y = (origin.Y % size + size) % size; y < ActualHeight; y += size)
            dc.DrawLine(Grid, new Point(noteWidth, y), new Point(ActualWidth, y));
    }

    private void DrawPaperMap(DrawingContext dc, int[] tiles, bool underkeep, Brush? accent)
    {
        if (tiles.Length == 0)
            return;

        // A flat ink-and-paper drawing. Build the explored footprint from row
        // runs, without stacked shadows, relief or a grid over unexplored space.
        var paper = new StreamGeometry { FillRule = FillRule.Nonzero };
        int width = Map!.Width;
        int[] ordered = (int[])tiles.Clone();
        Array.Sort(ordered);
        using (var ctx = paper.Open())
        {
            for (int i = 0; i < ordered.Length;)
            {
                int first = ordered[i++], last = first;
                while (i < ordered.Length && ordered[i] == last + 1 && ordered[i] / width == first / width)
                    last = ordered[i++];
                var run = Bounds(first);
                run.Union(Bounds(last));
                AddFogRectangle(ctx, run);
            }
        }
        paper.Freeze();
        dc.DrawGeometry(ParchmentFloor, null, paper);
        if (PresetRelief && size >= 10)
            dc.DrawGeometry(PaperGrainAt(Bounds(0).TopLeft, size), null, paper);
        if (accent != null)
            dc.DrawGeometry(accent, null, paper);

        if (floorPattern == FloorPattern.Grid && size >= 8)
        {
            Rect extent = paper.Bounds;
            var corner = Bounds(0).TopLeft;
            dc.PushClip(paper);
            for (double x = corner.X + Math.Ceiling((extent.Left - corner.X) / size) * size; x <= extent.Right; x += size)
                dc.DrawLine(PaperGrid, new Point(x, extent.Top), new Point(x, extent.Bottom));
            for (double y = corner.Y + Math.Ceiling((extent.Top - corner.Y) / size) * size; y <= extent.Bottom; y += size)
                dc.DrawLine(PaperGrid, new Point(extent.Left, y), new Point(extent.Right, y));
            dc.Pop();
        }

        // Native tiles may not report an exterior wall, so add one fine
        // outline here. Never outline individual tiles or clipped run seams.
        if (underkeep)
            dc.DrawGeometry(null, Stroke(PaperWallInk, Math.Clamp(size * .044, .55, 1.2)),
                paper.GetOutlinedPathGeometry());
    }

    private static Brush CreatePaper(int red, int green, int blue)
    {
        const int side = 256;
        var pixels = new byte[side * side * 4];
        var random = new Random(4207);
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            double u = x * 2 * Math.PI / side;
            double v = y * 2 * Math.PI / side;
            double clouds = 1.6 * Math.Sin(2 * u + v) + 1.4 * Math.Cos(u - 2 * v)
                + .9 * Math.Sin(5 * u + 7 * v) * Math.Cos(3 * u - 4 * v);
            int grain = (int)Math.Round(clouds) + random.Next(-3, 4) - (random.Next(105) == 0 ? 6 : 0);
            int offset = (y * side + x) * 4;
            pixels[offset] = (byte)Math.Clamp(blue + grain, 0, 255);
            pixels[offset + 1] = (byte)Math.Clamp(green + grain, 0, 255);
            pixels[offset + 2] = (byte)Math.Clamp(red + grain, 0, 255);
            pixels[offset + 3] = 255;
        }
        var bitmap = BitmapSource.Create(side, side, 96, 96, PixelFormats.Bgra32, null, pixels, side * 4);
        bitmap.Freeze();
        var paper = new ImageBrush(bitmap)
        {
            TileMode = TileMode.Tile, ViewportUnits = BrushMappingMode.Absolute,
            Viewport = new Rect(0, 0, side, side), Stretch = Stretch.Fill
        };
        paper.Freeze();
        return paper;
    }

    private void DrawDoor(DrawingContext dc, DungeonEdge edge, Point start, Point end, bool knownState = true, double symbolScale = 1)
    {
        var axis = end - start;
        double length = axis.Length;
        if (length <= 0) return;

        var center = Between(start, end, .5);
        var sprite = knownState ? ConfiguredObjectSprite("door","door") : null;
        double iconSize=Math.Min(DoorSpriteSize(length,symbolScale),length*.92);
        DrawLayeredDoor(dc,center,iconSize,sprite,edge==DungeonEdge.DoorOpen ? 1 : 0);
    }

    internal static Rect CenteredDoorKeyhole(Point center,double doorSize,int? doorStyle=null)
    {
        // The Sandstone illustration has a gold knob at this spot inside its
        // padded sprite. Don't guess its location for player-selected styles.
        bool atKnob=doorStyle==6;
        var badge=center+(atKnob?new Vector(doorSize*.245,doorSize*.012):new Vector(doorSize*.30,doorSize*.30));
        return CenteredSpriteRect(badge,doorSize*(atKnob?.30:.34));
    }

    private void DrawCenteredDoorKeyhole(DrawingContext dc,Point start,Point end,double scale)
    {
        double length=(end-start).Length;
        if(length<=0)return;
        // A keyhole is part of the one door icon, not a separate wall marker.
        // Scale the badge with the capped door sprite rather than the zoomed tile.
        var badge=CenteredDoorKeyhole(Between(start,end,.5),Math.Min(DoorSpriteSize(length,scale),length*.92),ObjectStyle("door"));
        if(ConfiguredObjectSprite("keyhole","keyhole") is {} sprite)
            dc.DrawImage(sprite,badge);
        else
        {
            var p=Center(badge);
            dc.DrawEllipse(FixtureInk,null,p,badge.Width*.23,badge.Height*.23);
            Polygon(dc,FixtureInk,p,p+new Vector(-badge.Width*.15,badge.Height*.36),
                p+new Vector(badge.Width*.15,badge.Height*.36));
        }
    }

    // Lever, niche, plate and pit shapes inspired by John Novak’s Gridmonger (WTFPL v2).
    private void DrawWallFeature(DrawingContext dc, DungeonWallFeature feature, Point start, Point end, double tileSize, double symbolScale = 1)
    {
        double baseRadius = Math.Max(tileSize * .15, 1.8);
        double r = baseRadius * symbolScale;
        if(feature==DungeonWallFeature.StarForgeDoubleLock)r=Math.Clamp(r,3.8,10);
        var axis = end - start;
        axis.Normalize();
        var inward = new Vector(-axis.Y, axis.X);
        var wall = Between(start, end, .5);
        if (feature == DungeonWallFeature.SecretDoorSpoiler)
        {
            var badge = wall + inward * (baseRadius + 2);
            var radius = Math.Clamp(r * 1.0, 4, 10);
            dc.DrawEllipse(Brushes.DarkGoldenrod, Stroke(Brushes.Black, .8), badge, radius, radius);
            var glyph = NoteText("?", radius * 1.65, Brushes.White, radius * 3, true);
            dc.DrawText(glyph, new Point(badge.X-glyph.Width/2, badge.Y-glyph.Height/2));
            return;
        }
        if (DrawThemedWallSprite(dc, feature, wall, axis, inward, tileSize, symbolScale))
            return;
        var p = wall + inward * (baseRadius + 1);
        var ink = feature is DungeonWallFeature.InteractiveObject or DungeonWallFeature.Inscription ? ObjectInk : FixtureInk;
        var pen = Stroke(ink, Math.Clamp(r * .27, 1, 2));
        switch (feature)
        {
            case DungeonWallFeature.Chest:
                dc.DrawRoundedRectangle(null,pen,new Rect(p.X-r*.85,p.Y-r*.60,r*1.7,r*1.2),r*.25,r*.25);
                dc.DrawLine(pen,new Point(p.X-r*.80,p.Y),new Point(p.X+r*.80,p.Y));
                dc.DrawEllipse(ink,null,p,r*.18,r*.18);
                break;
            case DungeonWallFeature.PullChain:
                dc.DrawEllipse(null,pen,p-inward*(r*.40),r*.29,r*.40);
                dc.DrawEllipse(null,pen,p+inward*(r*.34),r*.43,r*.46);
                break;
            case DungeonWallFeature.WallButton:
            case DungeonWallFeature.DoorButton:
                dc.DrawEllipse(ink, null, p, r * .60, r * .60);
                break;
            case DungeonWallFeature.Lever:
            case DungeonWallFeature.LeverOn:
            case DungeonWallFeature.LeverOff:
                double offset = feature == DungeonWallFeature.LeverOn ? r
                    : feature == DungeonWallFeature.LeverOff ? -r : 0;
                var tip = p + axis * offset + inward * r;
                dc.DrawLine(pen, p, tip);
                dc.DrawEllipse(ink, null, p, r * .38, r * .38);
                dc.DrawEllipse(ink, null, tip, r * .30, r * .30);
                break;
            case DungeonWallFeature.InteractiveObject:
                var extent = Math.Max(5, r * 2.75);
                dc.PushTransform(new MatrixTransform(axis.X, axis.Y, -inward.X, -inward.Y, p.X, p.Y));
                dc.DrawImage(DungeonSprites.Object("switch", Theme), CenteredSpriteRect(new Point(), extent));
                dc.Pop();
                break;
            case DungeonWallFeature.Inscription:
                dc.DrawLine(pen, p - inward * r, p + inward * r);
                dc.DrawLine(pen, p - inward * r, p + axis * r);
                dc.DrawLine(pen, p, p + axis * r * .7);
                break;
            case DungeonWallFeature.StonePortal:
                var portalInk = Stroke(WaterInk, pen.Thickness);
                var portal = new StreamGeometry();
                using (var path = portal.Open())
                {
                    path.BeginFigure(p - axis * r + inward * r * .8, false, false);
                    path.LineTo(p - axis * r, true, false);
                    path.QuadraticBezierTo(p - inward * r * 1.55, p + axis * r, true, false);
                    path.LineTo(p + axis * r + inward * r * .8, true, false);
                }
                dc.DrawGeometry(null, portalInk, portal);
                break;
            case DungeonWallFeature.StarForgeDoubleLock:
                // This is one double-bearded key, not two separate keyholes.
                dc.DrawRoundedRectangle(null,pen,new Rect(p.X-r*1.12,p.Y-r*.69,r*2.24,r*1.38),r*.25,r*.25);
                dc.DrawEllipse(null,pen,p-new Vector(r*.57,0),r*.24,r*.24);
                dc.DrawLine(pen,p-new Vector(r*.30,0),p+new Vector(r*.65,0));
                dc.DrawLine(pen,p+new Vector(r*.28,0),p+new Vector(r*.28,-r*.36));
                dc.DrawLine(pen,p+new Vector(r*.57,0),p+new Vector(r*.57,r*.36));
                break;
            case DungeonWallFeature.Keyhole:
                dc.DrawEllipse(ink, null, p - inward * r * .24, r * .46, r * .46);
                Polygon(dc, ink, p - inward * r * .10, p - axis * r * .31 + inward * r * .75,
                    p + axis * r * .31 + inward * r * .75);
                break;
            case DungeonWallFeature.DrainGrate:
                var rim = p - inward * r * .65;
                dc.DrawLine(pen, rim - axis * r, rim + axis * r);
                for (int bar = -1; bar <= 1; bar++)
                {
                    var barTop = rim + axis * (bar * r * .65);
                    dc.DrawLine(pen, barTop, barTop + inward * r * 1.4);
                }
                break;
            case DungeonWallFeature.Niche:
                var left = p - axis * r;
                var right = p + axis * r;
                dc.DrawLine(pen, left - inward * r, left);
                dc.DrawLine(pen, left, right);
                dc.DrawLine(pen, right, right - inward * r);
                break;
            default:
                var corner = p - axis * (r * .65) - inward * (r * .60);
                Polygon(dc, ink, corner, corner + axis * (r * 1.3),
                    corner + axis * (r * 1.3) + inward * (r * 1.2), corner + inward * (r * 1.2));
                break;
        }
    }

    private void DrawFloor(DrawingContext dc, DungeonTileFeature feature, Point p, double tileSize, double symbolScale = 1, bool nativeGrimrockStairs = true)
    {
        if (DrawThemedFloorSprite(dc, feature, p, tileSize, symbolScale))
            return;
        double r = Math.Max(tileSize * .22, 2) * symbolScale;
        double x = p.X, y = p.Y;
        var outer = new Rect(x - r, y - r, r * 2, r * 2);
        var fixture = Stroke(FixtureInk, Math.Clamp(r * .16, .8, 1.8));
        switch (feature)
        {
            case DungeonTileFeature.StairsUp:
            case DungeonTileFeature.StairsDown:
                if (nativeGrimrockStairs && Map?.Grimrock2 == true && Grimrock2Sprites.Draw(dc, 12,
                    feature == DungeonTileFeature.StairsUp ? 0 : 4, p, tileSize * .68 * symbolScale))
                    break;
                var stairInk = DarkSymbols ? PaperStairs : Lime;
                var stairPen = Stroke(stairInk, Math.Clamp(r * .19, 1, 2.1));
                double sign = feature == DungeonTileFeature.StairsUp ? -1 : 1;
                var start = new Point(x - r * 1.10, y + r * .72);
                for (int step = 0; step < 3; step++)
                {
                    var corner = start + new Vector(r * .43, 0);
                    var next = corner - new Vector(0, r * .48);
                    dc.DrawLine(stairPen, start, corner);
                    dc.DrawLine(stairPen, corner, next);
                    start = next;
                }
                double arrowX = x + r * .78;
                dc.DrawLine(stairPen, new Point(arrowX, y - sign * r * .62),
                    new Point(arrowX, y + sign * r * .60));
                Polygon(dc, stairInk, new Point(arrowX, y + sign * r),
                    new Point(arrowX - r * .32, y + sign * r * .45), new Point(arrowX + r * .32, y + sign * r * .45));
                break;
            case DungeonTileFeature.BreakableBarrierHorizontal:
            case DungeonTileFeature.BreakableBarrierVertical:
                bool horizontal = feature == DungeonTileFeature.BreakableBarrierHorizontal;
                Point BarrierPoint(double along, double across) => p + (horizontal
                    ? new Vector(r * along, r * across) : new Vector(r * across, r * along));
                var barrierPen = Stroke(DarkSymbols ? PaperStairs : Lime, Math.Clamp(r * .17, .9, 2));
                dc.DrawLine(barrierPen, BarrierPoint(-1.3, .15), BarrierPoint(-.35, -.27));
                dc.DrawLine(barrierPen, BarrierPoint(-.35, -.27), BarrierPoint(.2, .27));
                dc.DrawLine(barrierPen, BarrierPoint(.2, .27), BarrierPoint(1.3, -.15));
                break;
            case DungeonTileFeature.BreakableObject:
                dc.DrawRoundedRectangle(null, fixture, outer, r * .24, r * .24);
                dc.DrawLine(fixture, p + new Vector(r * .18, -r), p + new Vector(-r * .33, -r * .04));
                dc.DrawLine(fixture, p + new Vector(-r * .33, -r * .04), p + new Vector(r * .31, r * .17));
                dc.DrawLine(fixture, p + new Vector(r * .31, r * .17), p + new Vector(-r * .11, r));
                break;
            case DungeonTileFeature.AreaExit:
                var upper = p - new Vector(r * .18, r);
                var lower = p + new Vector(r * .66, r);
                dc.DrawLine(fixture, upper, new Point(lower.X, upper.Y));
                dc.DrawLine(fixture, new Point(lower.X, upper.Y), lower);
                dc.DrawLine(fixture, lower, new Point(upper.X, lower.Y));
                var exitInk = DarkSymbols ? PaperStairs : Lime;
                dc.DrawLine(Stroke(exitInk, Math.Clamp(r * .17, .9, 2)), p - new Vector(r, 0), p + new Vector(r * .72, 0));
                Polygon(dc, exitInk, p + new Vector(r * 1.18, 0),
                    p + new Vector(r * .48, -r * .48), p + new Vector(r * .48, r * .48));
                break;
            case DungeonTileFeature.CenterSwitch:
                dc.DrawEllipse(null, fixture, p, r * .78, r * .78);
                dc.DrawLine(fixture, p + new Vector(-r * .34, r * .42), p + new Vector(r * .33, -r * .44));
                dc.DrawEllipse(FixtureInk, null, p + new Vector(r * .33, -r * .44), r * .18, r * .18);
                break;
            case DungeonTileFeature.Hint:
                dc.DrawEllipse(null,fixture,p,r*.87,r*.87);
                dc.DrawLine(fixture,p-new Vector(0,r*.50),p+new Vector(0,r*.18));
                dc.DrawEllipse(FixtureInk,null,p+new Vector(0,r*.50),Math.Max(.9,r*.10),Math.Max(.9,r*.10));
                break;
            case DungeonTileFeature.PressurePlate:
                dc.DrawRectangle(null, fixture, outer);
                if (r >= 4)
                    dc.DrawRectangle(null, fixture, new Rect(x - r * .60, y - r * .60, r * 1.2, r * 1.2));
                break;
            case DungeonTileFeature.Pit:
                dc.DrawRectangle(Parchment ? Ink(90, 58, 33) : Ink(15, 29, 42), Stroke(WaterInk, 1), outer);
                if (r >= 4)
                    dc.DrawLine(Stroke(WaterInk, 1), new Point(outer.Left, outer.Bottom), new Point(outer.Right, outer.Top));
                break;
            case DungeonTileFeature.IllusionWall:
                // A light dashed masonry outline, distinct from a breakable barrier or pit.
                var illusion = Stroke(DarkSymbols ? PaperStairs : Lime, Math.Clamp(r * .17, .85, 1.8));
                foreach (double row in new[] { -.56, 0, .56 })
                {
                    bool middle = row == 0;
                    dc.DrawLine(illusion, p + new Vector(-r, r * row), p + new Vector(r * (middle ? -.3 : .14), r * row));
                    dc.DrawLine(illusion, p + new Vector(r * (middle ? -.02 : .42), r * row), p + new Vector(r, r * row));
                }
                break;
            case DungeonTileFeature.WallOfForce:
                dc.DrawRectangle(null, Stroke(WaterInk, 1), outer);
                dc.DrawLine(Stroke(WaterInk, 1.5), new Point(x - r, y), new Point(x + r, y));
                break;
            case DungeonTileFeature.Teleporter:
                var ring = Stroke(WaterInk, Math.Clamp(r * .19, .9, 2));
                dc.DrawEllipse(null, ring, p, r, r);
                dc.DrawEllipse(WaterInk, null, p, r * .29, r * .29);
                break;
        }
    }

    internal const uint PartyLegend = 1;
    private const uint UnderkeepDoorLegend = 1u << (int)DungeonEdge.Wall;
    private static readonly (string De, string En, string Glyph, Brush Color)[] UnderkeepDetails =
    [
        ("Bäume und Büsche", "Trees and bushes", "", Ink(78, 106, 54)), ("Felsen", "Rocks", "", Ink(105, 97, 83)),
        ("Wasser", "Water", "", Ink(52, 112, 133)), ("Weg", "Path", "", Ink(171, 128, 68)),
        ("Schrein", "Shrine", "✦", Ink(153, 83, 24)), ("Portal", "Portal", "◇", Ink(20, 105, 93)),
        ("Teleporter", "Teleporter", "↟", Ink(36, 88, 147)), ("Truhe", "Chest", "▣", Ink(135, 74, 30)),
        ("Statue", "Statue", "♜", Ink(103, 74, 109)), ("Durchgang", "Passage", "↪", Ink(114, 70, 40))
    ];

    private static ulong UnderkeepLegend(UnderkeepDetail detail) => 1UL << (32 + (int)detail);
    private const ulong GrimrockPullChainLegend = 1UL << 22; // Chest uses 46; Xeen starts at bit 23.
    private const ulong GrimrockChestLegend = 1UL << 42;
    private const ulong GrimrockCrystalLegend = 1UL << 43;
    private const ulong UnderkeepDoorOpenLegend = 1UL << 44;
    private const ulong UnderkeepDoorClosedLegend = 1UL << 45;

    private void DrawUnderkeepDoor(DrawingContext dc, string marker, Point center, double cellSize,
        DungeonFacing direction = DungeonFacing.North, double symbolScale = 1)
    {
        double halfWidth = cellSize / 2;
        var halfSpan = direction is DungeonFacing.East or DungeonFacing.West
            ? new Vector(0, halfWidth) : new Vector(halfWidth, 0);
        DrawDoor(dc, marker == "UnderkeepDoorOpen" ? DungeonEdge.DoorOpen : DungeonEdge.Door,
            center - halfSpan, center + halfSpan, knownState: marker != "T", symbolScale: symbolScale);
    }

    private void DrawGrimrockMarker(DrawingContext dc, Point center, double size, bool crystal, double symbolScale = 1)
    {
        if (DrawConfiguredImage(dc, crystal ? "crystal" : "chest", crystal ? "crystal" : "chest", center, size, symbolScale))
            return;
        if (Grimrock2Sprites.Draw(dc, crystal ? 13 : 15, crystal ? 0 : 4, center, size * symbolScale))
            return;
        double width = Math.Max(size, 6) * symbolScale;
        if (crystal)
        {
            var top = new Vector(0, width * .55);
            var side = new Vector(width * .32, 0);
            Polygon(dc, Ice, center - top, center + side, center + top, center - side);
            return;
        }
        double height = width * .72;
        var box = new Rect(center - new Vector(width / 2, height / 2), new Size(width, height));
        dc.DrawRoundedRectangle(Brushes.Goldenrod, Stroke(PaperWallInk, 1), box, 1, 1);
        dc.DrawLine(Stroke(PaperWallInk, 1), new Point(box.Left, center.Y - 1), new Point(box.Right, center.Y - 1));
        dc.DrawEllipse(PaperWallInk, null, center, 1, 1);
    }

    internal void DrawUnderkeepLandmark(DrawingContext dc, UnderkeepDetail detail, Point center, double tileSize)
    {
        // Native landmark artwork should not cover adjacent floors, walls or
        // signs. Terrain and doors are drawn separately and retain their span.
        double size = Math.Min(tileSize * MapSymbolScale, tileSize * .94);
        double clipSize = tileSize * .84;
        dc.PushClip(new RectangleGeometry(CenteredSpriteRect(center, clipSize)));
        DrawUnderkeepDetail(dc, detail, center, size);
        dc.Pop();
    }

    private void DrawUnderkeepDetail(DrawingContext dc, UnderkeepDetail detail, Point center, double cellSize)
    {
        string? sprite = detail switch
        {
            UnderkeepDetail.Trees => "etile_forest",
            UnderkeepDetail.Rock => "etile_boulder",
            UnderkeepDetail.Water => "etile_blue_pond",
            UnderkeepDetail.Shrine => "etile_resurrect_statue",
            UnderkeepDetail.Portal => "etile_portal",
            UnderkeepDetail.Teleporter => "etile_teleport",
            UnderkeepDetail.Chest => "etile_chest",
            UnderkeepDetail.Statue => "etile_gargoyle_statue",
            UnderkeepDetail.Passage => "etile_passage",
            _ => null
        };
        if (cellSize >= 9 && sprite != null && DrawUnderkeepSprite(dc, sprite, center, cellSize))
            return;

        var (_, _, glyph, color) = UnderkeepDetails[(int)detail];
        double radius = cellSize * .33;
        if (glyph.Length == 0)
        {
            if (detail is UnderkeepDetail.Water or UnderkeepDetail.Road)
                dc.DrawRectangle(color, null, new Rect(center - new Vector(cellSize * .44, cellSize * .44),
                    new Size(cellSize * .88, cellSize * .88)));
            else
                dc.DrawEllipse(color, null, center, radius, detail == UnderkeepDetail.Rock ? radius * .65 : radius);
            return;
        }
        radius = Math.Max(radius, 2);
        dc.DrawEllipse(color, null, center, radius, radius);
        if (cellSize < 10)
            return;
        var text = NoteText(glyph, Math.Max(cellSize * .57, 8), Brushes.FloralWhite, cellSize, true);
        dc.DrawText(text, center - new Vector(text.Width / 2, text.Height / 2));
    }

    private static bool DrawUnderkeepSprite(DrawingContext dc, string name, Point center, double cellSize)
    {
        if (UnderkeepMapSprites.Get(name) is not { } sprite)
            return false;
        double scale = cellSize * .85 / Math.Max(sprite.PixelWidth, sprite.PixelHeight);
        double width = sprite.PixelWidth * scale, height = sprite.PixelHeight * scale;
        dc.DrawImage(sprite, new Rect(center.X - width / 2, center.Y - height / 2, width, height));
        return true;
    }
    private static readonly (string Symbol, string De, string En)[] XeenLegend =
    [
        ("Me", "Gildenmeister", "Guildmaster"), ("Po", "Reisespiegel / Portal", "Travel mirror / Portal"), ("St", "Schmied / Laden", "Blacksmith / Shop"),
        ("Ba", "Bank", "Bank"), ("Gu", "Magiergilde", "Magic guild"), ("Te", "Tempel", "Temple"), ("Tr", "Training", "Training"),
        ("In", "Gasthaus", "Inn"), ("s", "Wegweiser", "Signpost")
    ];

    private static readonly (string Symbol,string De,string En)[] SchickPlaces=
        [("He","Heiler","Healer"),("Ha","Hafen","Harbor"),("Ma","Markt","Market"),("De","Dungeon-Eingang","Dungeon entrance"),("Zw","Alte Zwingfeste","Old Fortress")];

    internal static ulong ObservedSymbols(LevelMap map)
    {
        ulong symbols = 0;
        if (map.Geometry is { LorePlaces.Length: >0 } loreGeometry)
            foreach (var place in loreGeometry.LorePlaces)
                if (place.VisibleTile(map.Tiles) != null)
                    symbols |= LorePlaceLegend(place.Kind);
        foreach (int block in map.Tiles)
        {
            for(int axis=0;axis<2;axis++)
                if(TryCenteredLoreDoor(map,block,axis,out var centered))
                    symbols |= EdgeLegend(centered);
            if (map.UnderkeepTerrain.TryGetValue(block, out var terrain))
                symbols |= UnderkeepLegend(terrain);
            if (map.UnderkeepLandmarks.TryGetValue(block, out var landmark))
                symbols |= UnderkeepLegend(landmark);
            string? marker = map.MarkerAt(block);
            if (map.Grimrock2 && marker == "GrimrockChest")
                symbols |= GrimrockChestLegend;
            if ((map.Grimrock || map.Grimrock2) && marker == "GrimrockCrystal")
                symbols |= GrimrockCrystalLegend;
            if (map.Underkeep)
                symbols |= marker switch
                {
                    "T" => UnderkeepDoorLegend,
                    "UnderkeepDoorOpen" => UnderkeepDoorOpenLegend,
                    "UnderkeepDoorClosed" => UnderkeepDoorClosedLegend,
                    _ => 0
                };
            int markerIndex = marker == null || map.Grimrock ? -1 : Array.FindIndex(XeenLegend, entry => entry.Symbol == marker);
            if (markerIndex >= 0)
                symbols |= 1u << (23 + markerIndex);
            if ((map.NoteProfile is SchicksalsklingeDosLive.Profile or SternenschweifDosLive.Profile) && marker!=null)
            {
                int place=Array.FindIndex(SchickPlaces,p=>p.Symbol==marker);
                if(place>=0) symbols|=1UL<<(47+place);
            }
            var floor = map.Floor(block);
            if (floor != DungeonTileFeature.None)
                symbols |= FloorLegend(floor);
            for (int side = 0; side < 4; side++)
            {
                var edge = map.Edge(block, side);
                if ((edge is DungeonEdge.Door or DungeonEdge.DoorOpen) && !HasMmReferenceBarrier(map, block, side) &&
                    !IsTerraPortcullis(map, block, side))
                    symbols |= EdgeLegend(edge);
                var wall = map.Wall(block, side);
                if (wall is not (DungeonWallFeature.None or DungeonWallFeature.OpenedTerraWall or DungeonWallFeature.StarForgeDoubleLock))
                    symbols |= map.NoteProfile == LandsOfLoreSave.Profile && wall == DungeonWallFeature.DoorButton
                        ? edge is DungeonEdge.Door or DungeonEdge.DoorOpen ? LoreDoorControlLegend : LoreWallControlLegend
                        : WallLegend(wall);
            }
        }
        return symbols;
    }

    private const ulong LoreDoorControlLegend = 1UL << 53;
    private const ulong LoreWallControlLegend = 1UL << 54;
    private const ulong LoreNpcLegend = 1UL << 55;
    private const ulong LoreFountainLegend = 1UL << 56;
    private const ulong LoreMerchantLegend = 1UL << 57;
    private const ulong LoreRegionExitLegend = 1UL << 58;
    private const ulong LoreLandmarkLegend = 1UL << 59;
    private const ulong LoreSpinSquareLegend = 1UL << 60;
    private const ulong LoreSecretPassageLegend = 1UL << 61;

    private static uint EdgeLegend(DungeonEdge edge) => 1u << (int)edge;
    private static ulong FloorLegend(DungeonTileFeature feature) => feature switch
    {
        DungeonTileFeature.IllusionWall => 1UL << 15, // Neutral lever shares LeverOn; its nominal bit is unused.
        DungeonTileFeature.CenterSwitch => 1UL << 62,
        DungeonTileFeature.AreaExit => 1UL << 63,
        DungeonTileFeature.BreakableObject or DungeonTileFeature.BreakableBarrierHorizontal or
            DungeonTileFeature.BreakableBarrierVertical => 1UL << 4, // The None slot has no legend entry.
        _ => 1UL << (4 + (int)feature)
    };
    private static ulong WallLegend(DungeonWallFeature feature)
    {
        if (feature is DungeonWallFeature.Lever or DungeonWallFeature.LeverOff)
            feature = DungeonWallFeature.LeverOn;
        return feature switch
        {
            DungeonWallFeature.PullChain => GrimrockPullChainLegend,
            DungeonWallFeature.Chest => 1UL << 46,
            DungeonWallFeature.SecretDoorSpoiler => 1UL << 52,
            DungeonWallFeature.WallButton => LoreWallControlLegend,
            _ => 1UL << (11 + (int)feature)
        };
    }

    internal void PopulateLegend(System.Windows.Controls.WrapPanel legend, ulong symbols)
    {
        string Label(string de, string en) => EnglishUi ? en : de;

        void Add(ulong flag, string label, Action<DrawingContext, Point> draw)
        {
            if ((symbols & flag) != 0) AddEntry(label, draw);
        }

        void AddEntry(string label, Action<DrawingContext, Point> draw)
        {
            var entry = new System.Windows.Controls.StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                Margin = new Thickness(0, 2, 12, 1)
            };
            entry.Children.Add(new LegendGlyph(this, draw));
            entry.Children.Add(new System.Windows.Controls.TextBlock
            {
                Text = label, FontSize = 17, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0)
            });
            legend.Children.Add(entry);
        }

        void WallGlyph(DungeonWallFeature feature) => Add(WallLegend(feature), MapSymbolLabels.Wall(feature, EnglishUi), (dc, p) =>
            DrawWallFeature(dc, feature, new Point(p.X - 8, p.Y - 6), new Point(p.X + 8, p.Y - 6), 20));

        void FloorGlyph(DungeonTileFeature feature) => Add(FloorLegend(feature), MapSymbolLabels.Floor(feature, EnglishUi), (dc, p) =>
            DrawFloor(dc, feature, p, 24, nativeGrimrockStairs: false));

        Add(GrimrockChestLegend, Label("Truhe", "Chest"), (dc, p) => DrawGrimrockMarker(dc, p, 22, crystal: false));
        Add(GrimrockCrystalLegend, Label("Speicherkristall", "Save crystal"), (dc, p) => DrawGrimrockMarker(dc, p, 22, crystal: true));
        foreach (var detail in Enum.GetValues<UnderkeepDetail>())
        {
            var (de, en, _, _) = UnderkeepDetails[(int)detail];
            Add(UnderkeepLegend(detail), Label(de, en), (dc, p) => DrawUnderkeepDetail(dc, detail, p, 22));
        }
        Add(UnderkeepDoorLegend, Label("Tür · Zustand unbekannt", "Door · Unknown state"), (dc, p) => DrawUnderkeepDoor(dc, "T", p, 22));
        Add(UnderkeepDoorOpenLegend, Label("Tür offen", "Open door"), (dc, p) => DrawUnderkeepDoor(dc, "UnderkeepDoorOpen", p, 22));
        Add(UnderkeepDoorClosedLegend, Label("Tür geschlossen", "Closed door"), (dc, p) => DrawUnderkeepDoor(dc, "UnderkeepDoorClosed", p, 22));
        for (int index = 0; index < XeenLegend.Length; index++)
        {
            var (symbol, de, en) = XeenLegend[index];
            Add(1u << (23 + index), Label(de, en), (dc, p) =>
            {
                if(DrawBladeTownPlace(dc,Map,symbol,p,22))return;
                var glyph = NoteText(symbol, 14, Parchment ? PaperWallInk : Ice, 25, true);
                dc.DrawText(glyph, p - new Vector(glyph.Width / 2, glyph.Height / 2));
            });
        }

        for(int i=0;i<SchickPlaces.Length;i++)
        {
            var (mark,de,en)=SchickPlaces[i];
            Add(1UL<<(47+i),Label(de,en),(dc,p)=>
            {
                if(DrawBladeTownPlace(dc,Map,mark,p,22))return;
                var glyph=NoteText(mark,14,Parchment?PaperWallInk:Ice,25,true);
                dc.DrawText(glyph,p-new Vector(glyph.Width/2,glyph.Height/2));
            });
        }

        int mmReference = VisibleMmReferenceEdgeMask(Map);
        foreach (var kind in Enum.GetValues<MmReferenceEdgeKind>())
            if ((mmReference & (1 << (int)kind)) != 0)
                AddEntry(MmReferenceEdge.Label(kind, EnglishUi),
                    (dc, p) => DrawMmReferenceEdge(dc, kind, p, new Vector(1, 0), new Vector(0, -1), 6));

        Add(PartyLegend, Label("Gruppe", "Party"), (dc, p) => Polygon(dc, DarkSymbols ? PaperParty : Mint,
            new Point(p.X, p.Y - 6), new Point(p.X - 5, p.Y + 5), new Point(p.X + 5, p.Y + 5)));
        Add(EdgeLegend(DungeonEdge.Door), Label("Tür geschlossen", "Closed door"), (dc, p) => DrawDoor(dc, DungeonEdge.Door,
            new Point(p.X - 8, p.Y), new Point(p.X + 8, p.Y)));
        Add(EdgeLegend(DungeonEdge.DoorOpen), Label("Tür offen", "Open door"), (dc,p) => DrawDoor(dc,DungeonEdge.DoorOpen,
            p-new Vector(8,0),p+new Vector(8,0)));
        foreach (var gate in TerraGateLegendStates(Map))
        {
            bool open = gate == DungeonEdge.DoorOpen;
            AddEntry(open ? Label("Fallgitter offen", "Open portcullis") :
                Label("Fallgitter geschlossen", "Closed portcullis"), (dc,p) =>
                DrawTerraPortcullis(dc,p-new Vector(10,0),p+new Vector(10,0),open ? 1 : 0,1));
        }
        if (ShowsOpenedTerraWall(Map))
            AddEntry(Label("Aufgebrochene Wand", "Breached wall"),
                (dc,p) => DrawOpenedTerraWall(dc, p - new Vector(10,0), p + new Vector(10,0), 1));
        if (Map?.NoteProfile != LandsOfLoreSave.Profile)
            WallGlyph(DungeonWallFeature.DoorButton);
        Add(LoreDoorControlLegend, Label("Tür mit Knopf", "Door with button"), (dc, p) =>
        {
            var a=p-new Vector(10,0);
            var b=p+new Vector(10,0);
            DrawDoor(dc,DungeonEdge.Door,a,b);
            if (LoreJambControls) DrawDoorJambControl(dc,a,b,1);
            else DrawWallFeature(dc,DungeonWallFeature.DoorButton,a,b,20);
        });
        Add(LoreWallControlLegend, MapSymbolLabels.Wall(DungeonWallFeature.WallButton, EnglishUi), (dc, p) =>
            DrawWallFeature(dc,DungeonWallFeature.WallButton,p-new Vector(9,5),p+new Vector(9,-5),20));
        foreach (var place in VisibleLorePlaces().DistinctBy(place=>place.Kind==LandsOfLorePlaceKind.SecretPassage ? (place.Kind,place.Name(EnglishUi),0) : (place.Kind,place.Name(EnglishUi),place.LabelTile)))
            if (place.Name(EnglishUi) is { } name)
                Add(LorePlaceLegend(place.Kind),name,(dc,p)=>DrawLorePlace(dc,place,p,19));
        if (Map?.Grimrock2==true) WallGlyph(DungeonWallFeature.PullChain);
        WallGlyph(DungeonWallFeature.LeverOn);
        WallGlyph(DungeonWallFeature.InteractiveObject);
        WallGlyph(DungeonWallFeature.Inscription);
        WallGlyph(DungeonWallFeature.DrainGrate);
        WallGlyph(DungeonWallFeature.Keyhole);
        if(SternenschweifForgeSymbols.ShowsDoubleLock(Map))
            AddEntry(MapSymbolLabels.Wall(DungeonWallFeature.StarForgeDoubleLock,EnglishUi), (dc,p)=>
                DrawWallFeature(dc,DungeonWallFeature.StarForgeDoubleLock,p-new Vector(9,4),p+new Vector(9,-4),20));
        WallGlyph(DungeonWallFeature.StonePortal);
        WallGlyph(DungeonWallFeature.Niche);
        WallGlyph(DungeonWallFeature.Chest);
        WallGlyph(DungeonWallFeature.SecretDoorSpoiler);
        foreach(var (kind,name) in RivaObstacleLegend())
            AddEntry(name,(dc,p)=>DrawRivaObstacleGlyph(dc,p,kind));
        FloorGlyph(DungeonTileFeature.Hint);
        FloorGlyph(DungeonTileFeature.PressurePlate);
        FloorGlyph(DungeonTileFeature.CenterSwitch);
        FloorGlyph(DungeonTileFeature.StairsUp);
        FloorGlyph(DungeonTileFeature.StairsDown);
        FloorGlyph(DungeonTileFeature.Pit);
        FloorGlyph(DungeonTileFeature.Teleporter);
        FloorGlyph(DungeonTileFeature.AreaExit);
        FloorGlyph(DungeonTileFeature.BreakableObject);
        FloorGlyph(DungeonTileFeature.WallOfForce);
        FloorGlyph(DungeonTileFeature.IllusionWall);
    }

    private sealed class LegendGlyph : FrameworkElement
    {
        private readonly MapCanvas map;
        private readonly Action<DrawingContext, Point> draw;

        internal LegendGlyph(MapCanvas map, Action<DrawingContext, Point> draw)
        {
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
            this.map = map;
            this.draw = draw;
            Width = Height = 36;
        }

        protected override void OnRender(DrawingContext dc)
        {
            if (map.Parchment)
                dc.DrawRoundedRectangle(Ink(237, 218, 171), null, new Rect(RenderSize), 3, 3);
            var center = new Point(ActualWidth / 2, ActualHeight / 2);
            if (map.Map?.Grimrock2==true)
            {
                // Fit the painted bounds, not the sprite's nominal dimensions.
                // Keep map symbols and other games unchanged.
                var ink=new DrawingGroup();
                using(var glyph=ink.Open()) draw(glyph,center);
                Rect bounds=ink.Bounds;
                double span=Math.Max(bounds.Width,bounds.Height);
                if(bounds.IsEmpty || !double.IsFinite(span) || span<=0) return;
                double scale=18/span;
                var origin=Center(bounds);
                dc.PushTransform(new MatrixTransform(scale,0,0,scale,center.X-origin.X*scale,center.Y-origin.Y*scale));
                dc.DrawDrawing(ink);
                dc.Pop();
                return;
            }
            dc.PushTransform(new ScaleTransform(1.65, 1.65, center.X, center.Y));
            draw(dc, center);
            dc.Pop();
        }
    }

    private double MapCenterX => (ActualWidth + noteWidth) / 2;

    internal static double FitTileSize(double width, double height, double columns, double rows, bool detail)
    {
        double fit = Math.Min(width / columns, height / rows);
        return detail ? Math.Max(fit, Math.Min(width / 20, height / 14)) : fit;
    }

    // Keep a useful amount of context around the party, even on a single explored tile.
    // Only the fit scale is bounded. The wheel still adjusts the scale from this baseline.
    internal static double OverlayFitTileSize(double width, double height, double columns, double rows) =>
        Math.Min(64, FitTileSize(width, height, Math.Max(8, columns), Math.Max(6, rows), false));

    private double BaseTileSize()
    {
        double width = mapInkArea.Width - FitInset, height = mapInkArea.Height - FitInset;
        // Room for the town banner and quick actions at fit-to-map zoom.
        if(Map is { } city && UsesThorwalCityPlan(city))
            height-=Math.Clamp(height*.23,0,84);
        double fit = UseOverlayStartScale
            ? OverlayFitTileSize(width, height, view.Width, view.Height)
            : FitTileSize(width, height, view.Width, view.Height, detailView && Map?.Underkeep == true);
        if (!IsRivaCity || !FollowParty) return fit;
        // A city cell is a small fraction of a street. Follow at a local scale,
        // not at a scale that shrinks every time the party discovers a district.
        return Math.Min(32, Math.Max(fit, Math.Min(width / 52, height / 40)));
    }

    private double DisplayScale(double multiplier) =>
        IsRivaCity ? Math.Min(48, BaseTileSize() * multiplier) : BaseTileSize() * multiplier;

    private static Brush? UnderkeepAccent(string? name)
    {
        if (name == null)
            return null;
        if (name.Contains("mine", StringComparison.OrdinalIgnoreCase))
            return MineAccent;
        if (name.Contains("tower", StringComparison.OrdinalIgnoreCase))
            return TowerAccent;
        return name.Contains("forest", StringComparison.OrdinalIgnoreCase) || name.Contains("woods", StringComparison.OrdinalIgnoreCase)
            ? ForestAccent : null;
    }

    private Point CenteredOrigin() =>
        new(MapCenterX - size * view.Width / 2, (ActualHeight - size * view.Height) / 2);

    protected override void OnMouseWheel(MouseWheelEventArgs e)
    {
        base.OnMouseWheel(e);
        if (size <= 0 || e.Delta == 0)
            return;
        int direction = Math.Sign(e.Delta);
        if (e.GetPosition(this).X < noteWidth)
        {
            noteOffset = Math.Clamp(noteOffset - e.Delta / 120.0 * 45, 0, maxNoteOffset);
            hoveredNote = null;
            RedrawScreenNotes();
        }
        else
        {
            var mouse = e.GetPosition(this);
            ZoomAt(mouse, direction);
        }
        e.Handled = true;
    }

    internal void ZoomAt(Point mouse, int direction)
    {
        if (size <= 0 || direction == 0)
            return;
        double limit = IsRivaCity ? Math.Max(1, 48 / BaseTileSize()) : 2.25;
        double next = Math.Clamp(zoom * Math.Pow(1.25, direction), .16, limit);
        if (next == zoom)
            return;
        double factor = IsRivaCity ? DisplayScale(next) / size : next / zoom;
        focus = next <= 1 && focus == null ? null : new Point(
            view.X + (mouse.X - origin.X + (MapCenterX - mouse.X) / factor) / size,
            view.Y + (mouse.Y - origin.Y + (ActualHeight / 2 - mouse.Y) / factor) / size);
        zoom = next;
        if (!TryPreviewMapZoom(factor))
            base.InvalidateVisual();
    }

    internal void Fit()
    {
        detailView = false;
        zoom = 1;
        focus = null;
        base.InvalidateVisual();
    }

    internal void ShowDetail()
    {
        detailView = true;
        zoom = 1;
        if (Party >= 0)
            focus = PreciseParty ?? TileCenter(Party);
        base.InvalidateVisual();
    }

    internal void CenterParty()
    {
        if (Party < 0)
            return;
        if (PreciseParty is Point point)
        {
            focus = point;
            base.InvalidateVisual();
        }
        else CenterTile(Party);
    }

    internal void CenterTile(int block)
    {
        focus = TileCenter(block);
        base.InvalidateVisual();
    }

    private int GridWidth => Map?.Width ?? 32;
    private Point TileCenter(int block) => new(block % GridWidth + .5, block / GridWidth + .5);

    protected override void OnMouseDown(MouseButtonEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.ChangedButton == MouseButton.Middle && e.GetPosition(this).X >= noteWidth)
        {
            CameraMovedByUser?.Invoke();
            Fit();
            e.Handled = true;
        }
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        if (noteScrollGrab != null)
        {
            ReleaseMouseCapture();
            e.Handled = true;
            return;
        }
        if (dragStart == null)
            return;
        if (!moved)
        {
            var point = e.GetPosition(this);
            if (EditableTileAt(point) is not int block || TransitionClicked?.Invoke(block) != true)
                MapClicked?.Invoke();
        }
        ReleaseMouseCapture();
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        bool finishedPan = dragStart.HasValue && moved;
        dragStart = null;
        noteScrollGrab = null;
        Cursor = markerPlacement != null ? Cursors.Cross : null;
        if (finishedPan && worldDirty)
            base.InvalidateVisual();
    }

    internal void PanFrom(Point center, Vector distance, double scale)
    {
        var next = center - distance / scale;
        if (focus == next)
            return;
        focus = next;
        if (!TryMoveWorld(next))
            base.InvalidateVisual();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (noteScrollGrab != null && IsMouseCaptured)
        {
            if (!noteScrollTrack.IsEmpty)
                DragNoteScroll(e.GetPosition(this).Y);
            return;
        }
        if (dragStart is Point start && IsMouseCaptured)
        {
            var delta = e.GetPosition(this) - start;
            if (moved || delta.Length >= 3)
            {
                if (!moved)
                {
                    CameraMovedByUser?.Invoke();
                    moved = true;
                    Cursor = Cursors.SizeAll;
                }
                PanFrom(dragCenter, delta, dragScale);
            }
            return;
        }
        if (markerPlacement != null)
        {
            UpdateMarkerPointer(e.GetPosition(this));
            return;
        }
        UpdateLorePlaceTip(e.GetPosition(this));
        int? next = NoteAt(e.GetPosition(this));
        if (next != hoveredNote)
        {
            hoveredNote = next;
            RedrawScreenNotes();
        }
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        if (ToolTip is string) ToolTip = null;
        if (markerPointer.HasValue)
        {
            markerPointer = null;
            UpdateMarkerOverlay();
        }
        if (hoveredNote.HasValue)
        {
            hoveredNote = null;
            RedrawScreenNotes();
        }
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        var point = e.GetPosition(this);
        if (markerPlacement is int tool)
        {
            TryPlaceMarkerAt(tool, point);
            e.Handled = true;
            return;
        }
        if (NotesOnScreen && point.Y<VisibleNotePaneHeight && noteScrollTrack.Contains(point) && CaptureMouse())
        {
            noteScrollGrab = noteScrollThumb.Contains(point) ? point.Y - noteScrollThumb.Top : noteScrollThumb.Height / 2;
            DragNoteScroll(point.Y);
            e.Handled = true;
            return;
        }
        int? note = NoteAt(point);
        if (note.HasValue)
            NoteSelected?.Invoke(note.Value);
        else if (point.X >= noteWidth && EditableTileAt(point) is int block && Map!.VisibleNoteBlocks().Contains(block)
            && HitsNoteMarker(point, block))
        {
            NoteMarkerClicked?.Invoke(block);
            e.Handled = true;
        }
        else if (point.X >= noteWidth && size > 0 && CaptureMouse())
        {
            dragStart = point;
            dragScale = size;
            dragCenter = new Point(view.X + (MapCenterX - origin.X) / size,
                view.Y + (ActualHeight / 2 - origin.Y) / size);
            moved = false;
            e.Handled = true;
        }
        else
            MapClicked?.Invoke();
    }

    protected override void OnMouseRightButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseRightButtonUp(e);
        int? block = EditableTileAt(e.GetPosition(this));
        if (block.HasValue)
        {
            NoteEditRequested?.Invoke(block.Value);
            e.Handled = true;
        }
    }

    private int? NoteAt(Point point)
    {
        if (!NotesOnScreen || point.Y>=VisibleNotePaneHeight) return null;
        foreach (var row in noteRows)
            if (row.Bounds.Contains(point))
                return row.Block;
        return null;
    }

    private int? EditableTileAt(Point point)
    {
        if (point.X < noteWidth)
            return NoteAt(point);
        if (size <= 0 || Map == null || !mapInkArea.Contains(point))
            return null;
        int x = (int)Math.Floor((point.X - origin.X) / size + view.X);
        int y = (int)Math.Floor((point.Y - origin.Y) / size + view.Y);
        int block = y * Map.Width + x;
        return x >= 0 && x < Map.Width && y >= 0 && y < Map.Height
            && ContainsTile(x, y) && Map.Tiles.Contains(block) ? block : null;
    }

    private bool InView(int block) => ContainsTile(block % GridWidth, block / GridWidth);
    private bool ContainsTile(int x, int y) => x >= view.Left && x < view.Right && y >= view.Top && y < view.Bottom;
    private Rect Bounds(int block) => new(origin.X + (block % GridWidth - view.X) * size, origin.Y + (block / GridWidth - view.Y) * size, size, size);
    private static Point Center(Rect b) => Between(b.TopLeft, b.BottomRight, .5);
    private static Point Between(Point a, Point b, double t) => a + (b - a) * t;
    private static Brush Ink(byte r, byte g, byte b) => Tint(255, r, g, b);
    private static Brush Tint(byte a, byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromArgb(a, r, g, b));
        brush.Freeze();
        return brush;
    }
    private static Pen Stroke(Brush brush, double width) => new(brush, width);
    private static void Polygon(DrawingContext dc, Brush brush, params Point[] points)
    {
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(points[0], true, true);
            path.PolyLineTo(points[1..], true, false);
        }
        dc.DrawGeometry(brush, null, shape);
    }
}

internal enum UnderkeepDetail { Trees, Rock, Water, Road, Shrine, Portal, Teleporter, Chest, Statue, Passage }

internal sealed record UnderkeepLabel(string? German, string? English, int? Alignment)
{
    internal string? Text(bool english) => english
        ? string.IsNullOrWhiteSpace(English) ? German : English
        : string.IsNullOrWhiteSpace(German) ? English : German;
}

internal sealed class LevelMap
{
    internal int Level { get; init; }
    internal bool VerifiedXeenDoorLayout { get; set; }
    internal bool MmTownBook { get; init; }
    internal Dictionary<int,MmTownPlace> MmTownPlaces { get; } = new();
    internal static bool IsOverworld(int level) => XeenSession.IsSurface(level) || level == Mm3DosMap.Overworld;
    internal bool Underkeep { get; init; }
    internal bool Grimrock { get; init; }
    internal bool Grimrock2 { get; init; }
    internal (int X, int Y, int Depth)? GrimrockRegion { get; init; }
    internal List<(double X, double Y, string Title)> GrimrockRegionLabels { get; } = new();
    internal string? UnderkeepLevelName { get; init; }
    internal int? CustomWidth { get; init; }
    internal int? CustomHeight { get; init; }
    internal int OriginX { get; init; }
    internal int OriginY { get; init; }
    internal (int X, int Y, int Width, int Height)? UnderkeepBounds { get; set; }
    internal int PreviewParty { get; set; } = -1;
    internal DungeonFacing PreviewFacing { get; set; }
    internal int Width => CustomWidth ?? (IsOverworld(Level) ? XeenSession.SurfaceWidth : 32);
    internal int Height => CustomHeight ?? (IsOverworld(Level) ? XeenSession.SurfaceHeight : 32);
    internal string? Title { get; init; }
    internal string? GermanTitle { get; init; }
    internal string? LocalTitle(bool english) => english ? Title : GermanTitle ?? Title;
    internal LevelMap? Reference { get; set; }
    internal Brush? FillAt(int block) => Fills.GetValueOrDefault(block) ?? Reference?.Fills.GetValueOrDefault(block);
    internal string? MarkerAt(int block) => Markers.GetValueOrDefault(block) ?? Reference?.Markers.GetValueOrDefault(block);
    internal Dictionary<int, Brush> Fills { get; } = new();
    internal Dictionary<int, string> Markers { get; } = new();
    internal int? BladeInformerTile { get; set; }
    internal Dictionary<int,byte>? ThorwalBuildings { get; set; }
    internal Dictionary<int,byte> ThorwalMarketSites { get; } = new();
    internal Dictionary<int,ThorwalGround> ThorwalTerrain { get; } = new();
    internal Dictionary<int, UnderkeepDetail> UnderkeepTerrain { get; } = new();
    internal Dictionary<int, UnderkeepDetail> UnderkeepLandmarks { get; } = new();
    internal Dictionary<int, DungeonFacing> UnderkeepDoorDirections { get; } = new();
    internal HashSet<int> UnderkeepSolidTiles { get; } = new();
    internal Dictionary<int, UnderkeepLabel> UnderkeepLabels { get; } = new();
    internal List<(double X, double Y, string Text)> Labels { get; } = new();
    internal HashSet<int> Tiles { get; } = new();
    internal Dictionary<int, string> Notes { get; private set; } = new();
    internal Dictionary<int, string> Categories { get; private set; } = new();
    private LevelMap? NoteReference { get; set; }
    internal string? NoteProfile { get; private set; }
    internal bool HasReferenceNotes => Reference != null || NoteReference != null;
    internal bool HasGermanNotes => (Reference ?? NoteReference ?? this).GermanNotes.Count > 0;
    internal string ReferenceLabel { get; private set; } = "Erics Kartenbuch";
    internal LevelMap WithPersonalNotes(string? profile = null, string? referenceLabel = null)
    {
        var map = (LevelMap)MemberwiseClone();
        map.NoteReference = this;
        map.NoteProfile = profile;
        map.ReferenceLabel = referenceLabel ?? ReferenceLabel;
        map.Notes = new();
        map.Categories = new();
        return map;
    }
    internal IEnumerable<int> VisibleNoteBlocks() => Notes.Keys.Union(Categories.Keys)
        .Union((Reference ?? NoteReference)?.Notes.Keys.AsEnumerable() ?? Enumerable.Empty<int>()).Where(Tiles.Contains);
    internal bool HasVisibleNotes => VisibleNoteBlocks().Any();

    internal Dictionary<int, string> GermanNotes { get; } = new();

    internal string? ReferenceNote(int block, bool english)
    {
        var source = Reference ?? NoteReference ?? this;
        return !english && source.GermanNotes.TryGetValue(block, out var german)
            ? german : source.Notes.GetValueOrDefault(block);
    }

    internal string DisplayNote(int block, bool english)
    {
        string? personal = Notes.GetValueOrDefault(block);
        if (!HasReferenceNotes)
            return ReferenceNote(block, english) ?? "";
        string? reference = ReferenceNote(block, english);
        if (reference == null)
            return personal ?? "";
        return personal == null ? reference : personal + "\n\n" + reference;
    }
    internal DungeonGeometry? Geometry { get; set; }
    internal bool CheckpointFixturesUnavailable { get; set; }
    internal Dictionary<int, DungeonEdge> SavedEdges { get; } = new();
    internal Dictionary<int, MmReferenceEdgeKind> MmReferenceEdges { get; } = new();
    // Tile and traversal axis from engines which store a physical door in one tile.
    internal Dictionary<int, (DungeonEdge State, bool Locked)> CenteredTileDoors { get; } = new();
    internal Dictionary<int, DungeonWallFeature> SavedWalls { get; } = new();
    internal Dictionary<int, DungeonTileFeature> SavedFloors { get; } = new();
    internal DungeonEdge Edge(int block, int side)
    {
        int key = block * 4 + side;
        var edge = Geometry?.EdgeAt(Tile(block), (DungeonFacing)side) ?? SavedEdges.GetValueOrDefault(key);
        // MM2 can clear only the approached face when bashing a door, while
        // the reverse face remains locked. Draw one icon for the shared edge
        // once both faces are explored. Native path checks stay directional.
        if (edge == DungeonEdge.Door && Geometry is { ShowsGatesDoorFaces: true } gates)
        {
            int other = side switch
            {
                0 when block >= Width => block - Width,
                1 when block % Width < Width - 1 => block + 1,
                2 when block < 1024 - Width => block + Width,
                3 when block % Width != 0 => block - 1,
                _ => -1
            };
            if (other >= 0 && Tiles.Contains(other) &&
                gates.EdgeAt(Tile(other), (DungeonFacing)(side ^ 2)) == DungeonEdge.DoorOpen)
                return DungeonEdge.DoorOpen;
        }
        if (Reference?.SavedEdges.GetValueOrDefault(key) == DungeonEdge.Door ||
            (VerifiedXeenDoorLayout && key is (347 * 4 + 1) or (348 * 4 + 3)))
            return edge is DungeonEdge.Open or DungeonEdge.DoorOpen ? DungeonEdge.DoorOpen : DungeonEdge.Door;
        return edge;
    }
    internal DungeonWallFeature Wall(int block, int side) => Geometry?.FeatureAt(Tile(block), (DungeonFacing)side, Level) ?? SavedWalls.GetValueOrDefault(block * 4 + side);
    internal DungeonTileFeature Floor(int block) => Geometry?.TileFeatureAt(Tile(block), Level) ?? SavedFloors.GetValueOrDefault(block);
    private static System.Drawing.Point Tile(int block) => new(block % 32, block / 32);
}
