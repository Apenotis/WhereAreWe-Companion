#nullable enable
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private const int DemoStairs = 9 * 32 + 19;
    private const int DemoArrival = 8 * 32 + 7;
    private const int DemoTeleporter = 18 * 32 + 11;
    private const int DemoTeleporterArrival = 11 * 32 + 9;
    private readonly LevelMap demoLower = MakeLowerDemo();
    private int demoLevel = 1;
    private string? nativeSession;
    private DateTime lastNativeSample;
    private readonly record struct NativePoint(string Area, int X, int Y);
    private readonly Dictionary<NativePoint, NativePoint> nativeLinks = new();
    private NativePoint? lastNativePoint;
    private bool lastNativeWasTransition;

    private LevelMap? MapForLevel(int level) => demo ? (level == 2 ? demoLower : level == 1 ? example : null)
        : imported != null ? imported.GetValueOrDefault(level)
        : live && classicUnverifiedLevels.Contains(level) ? null : maps.GetValueOrDefault(level);

    private Dictionary<int, LevelMap> ViewMaps() => demo ? new() { [1] = example, [2] = demoLower }
        : imported ?? (live && classicUnverifiedLevels.Count > 0
            ? maps.Where(entry => !classicUnverifiedLevels.Contains(entry.Key)).ToDictionary()
            : maps);

    private static LevelMap MakeLowerDemo()
    {
        var map = new LevelMap { Level = 2 };
        for (int y = 8; y <= 13; y++)
        for (int x = 5; x <= 16; x++)
            if (x is >= 6 and <= 8 || y == 11 || x is >= 13 and <= 16 && y >= 10)
                map.Tiles.Add(y * 32 + x);
        int[] offsets = [-32, 1, 32, -1];
        foreach (int block in map.Tiles)
            for (int side = 0; side < offsets.Length; side++)
                if (!map.Tiles.Contains(block + offsets[side]))
                    map.SavedEdges[block * 4 + side] = DungeonEdge.Wall;
        map.SavedFloors[DemoArrival] = DungeonTileFeature.StairsUp;
        map.SavedFloors[DemoTeleporterArrival] = DungeonTileFeature.Teleporter;
        map.Notes[11 * 32 + 14] = "Archiv • Archive";
        return map;
    }

    private void UpdateExplorationLabels()
    {
        RegionsButton.Content = Ui("Gebiete ▾", "Regions ▾");
    }


    private TransitionTarget? MapTransition(int level, int block)
    {
        TransitionTarget? target = demo ? (level, block) switch
        {
            (1, DemoStairs) => new(2, DemoArrival),
            (2, DemoArrival) => new(1, DemoStairs),
            (1, DemoTeleporter) => new(2, DemoTeleporterArrival),
            (2, DemoTeleporterArrival) => new(1, DemoTeleporter),
            _ => null
        } : imported == null ? CurrentExploration.Transitions.GetValueOrDefault($"{level}:{block}") : NativeTransition(level, block);
        return target != null && MapForLevel(target.Level)?.Tiles.Contains(target.Block) == true ? target : null;
    }

    private static NativePoint PointOn(LevelMap map, int block) => new(map.UnderkeepLevelName ?? map.Level.ToString(),
        map.OriginX + block % map.Width, map.OriginY + block / map.Width);

    private TransitionTarget? NativeTransition(int level, int block)
    {
        if (nativeLinks.Count == 0 || imported?.GetValueOrDefault(level) is not { } map || !map.Tiles.Contains(block)
            || !nativeLinks.TryGetValue(PointOn(map, block), out var target))
            return null;
        foreach (var (targetLevel, candidate) in imported)
        {
            if ((candidate.UnderkeepLevelName ?? candidate.Level.ToString()) != target.Area)
                continue;
            int x = target.X - candidate.OriginX, y = target.Y - candidate.OriginY;
            if (x >= 0 && x < candidate.Width && y >= 0 && y < candidate.Height)
                return new(targetLevel, y * candidate.Width + x);
        }
        return null;
    }

    private void ObserveNativeTransition(LevelMap map, int block)
    {
        var point = PointOn(map, block);
        if (lastNativePoint == point)
            return;
        if (lastNativeWasTransition && lastNativePoint is { } source
            && (source.Area != point.Area || Math.Abs((long)source.X - point.X) + Math.Abs((long)source.Y - point.Y) > 1))
            nativeLinks[source] = point;
        lastNativePoint = point;
        lastNativeWasTransition = map.Floor(block) is DungeonTileFeature.StairsDown or DungeonTileFeature.StairsUp or DungeonTileFeature.Teleporter
            || map.UnderkeepLandmarks.GetValueOrDefault(block) is UnderkeepDetail.Portal or UnderkeepDetail.Teleporter;
    }

    private bool FollowMapTransition(int block)
    {
        if (MapTransition(shownLevel, block) is not { } target)
            return false;
        GoToTile(target.Level, target.Block);
        CloseFieldPanel();
        return true;
    }

    private void UpdateExplorationTools()
    {
        TrackNativeTransitions();
        Overview.CanJumpTransition = block => MapTransition(shownLevel, block) != null;
        RegionsButton.Visibility = demo || imported?.Values.Any(candidate => candidate.Underkeep || candidate.Grimrock2) == true
            ? Visibility.Visible : Visibility.Collapsed;
        Overview.InvalidateVisual();
    }

    private void TrackNativeTransitions()
    {
        if (demo)
            return;
        if (underkeepAutomatic && underkeepPosition is { } underkeep && MapForLevel(underkeepLiveLevel) is { } underkeepMap)
        {
            Record("Underkeep");
            ObserveNativeTransition(underkeepMap, (underkeep.Y - underkeepMap.OriginY) * underkeepMap.Width + underkeep.X - underkeepMap.OriginX);
        }
        else if (grimrockAutomatic && grimrockLive is { } grimrock && MapForLevel(grimrock.Level) is { } map)
        {
            Record(map.Grimrock2 ? "Grimrock2" : "Grimrock");
            ObserveNativeTransition(map, grimrock.Block);
        }
        else
            lastNativePoint = null;

        void Record(string session)
        {
            var now = DateTime.UtcNow;
            if (nativeSession != session)
            {
                nativeLinks.Clear();
                lastNativePoint = null;
            }
            if ((now - lastNativeSample).TotalSeconds > 2)
                lastNativePoint = null;
            nativeSession = session;
            lastNativeSample = now;
        }
    }

    private void OpenRegions(object sender, RoutedEventArgs e)
    {
        var menu = new ContextMenu { PlacementTarget = RegionsButton };
        foreach (var (level, map) in ViewMaps().OrderBy(entry => entry.Key))
        {
            if (!demo && (!map.Underkeep && !map.Grimrock2 || level == Grimrock2Save.WorldMapLevel))
                continue;
            var parts = demo && level == 1
                ? new[] { (Label: Ui("Eingangshalle", "Entrance hall"), Block: DemoPartyBlock),
                          (Label: Ui("Ostflügel", "East wing"), Block: DemoStairs) }
                : RegionAnchors(map).Select((block, index) => (Label: demo ? Ui("Unteres Archiv", "Lower archive")
                    : MapLabel(level) + (index == 0 ? "" : $" · {Ui("Abschnitt", "Section")} {index + 1}"), Block: block)).ToArray();
            foreach (var (label, block) in parts)
            {
                var item = new MenuItem { Header = label };
                item.Click += (_, _) =>
                {
                    GoToTile(level, block);
                    CloseFieldPanel();
                    Overview.ShowDetail();
                    Overview.CenterTile(block);
                };
                menu.Items.Add(item);
            }
        }
        menu.IsOpen = menu.Items.Count > 0;
    }

    private static IEnumerable<int> RegionAnchors(LevelMap map)
    {
        var remaining = map.Tiles.ToHashSet();
        var regions = new List<(int Center, int Count)>();
        while (remaining.Count > 0)
        {
            int first = remaining.First();
            remaining.Remove(first);
            var component = new List<int> { first };
            for (int i = 0; i < component.Count; i++)
            {
                int block = component[i], x = block % map.Width;
                Add(block - map.Width);
                Add(block + map.Width);
                if (x > 0) Add(block - 1);
                if (x + 1 < map.Width) Add(block + 1);
            }
            double cx = component.Average(tile => tile % map.Width);
            double cy = component.Average(tile => tile / map.Width);
            regions.Add((component.MinBy(tile => Math.Abs(tile % map.Width - cx) + Math.Abs(tile / map.Width - cy)), component.Count));
            void Add(int tile)
            {
                if (remaining.Remove(tile))
                    component.Add(tile);
            }
        }
        return regions.OrderByDescending(region => region.Count).Select(region => region.Center);
    }
}
