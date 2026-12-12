#nullable enable
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class WallFixtureArtChecks
{
    internal static void Run()
    {
        foreach (int block in new[] { 81, 275, 563, 601, 849, 887, 921 })
            Assert(At(2,block,63,2) == DungeonWallFeature.None, $"Empty EOB I level 2 pipe at {block}.");
        Assert(At(3,374,63,2) == DungeonWallFeature.None, "Empty EOB I level 3 pipe.");
        Assert(At(2,563,63,2,true) == DungeonWallFeature.InteractiveObject, "Do not affect EOB II at the same coordinate.");
        Assert(At(2,563,66,2) == DungeonWallFeature.InteractiveObject, "Do not hide a different wall face.");
        Assert(At(2,502,66,2) == DungeonWallFeature.InteractiveObject, "Keep usable rune fixture.");
        Assert(At(2,628,61,4) == DungeonWallFeature.LeverOff, "Keep real levers.");
        Assert(At(1,403,65,2) == DungeonWallFeature.Inscription, "Keep actual inscriptions.");
        Assert(At(1,463,44,2) == DungeonWallFeature.DrainGrate, "Keep functional drain.");
        Assert(At(2,563,63,4) == DungeonWallFeature.LeverOff, "Never filter wall state by coordinate alone.");

        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { VerifyDrawing(); }
            catch (Exception ex) { error = ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw new InvalidOperationException("Wall fixture art", error);
        Console.WriteLine("PASS empty EOB I pipes, significant fixtures, 10 wall plaques and unchanged themed door frames without white flanks.");
    }

    private static DungeonWallFeature At(int level, int block, byte wallId, byte wallType, bool darkMoon = false)
    {
        var data = new byte[DungeonGeometry.BlockDataSize];
        data[block*12 + 2] = wallId;
        var types = new byte[256];
        types[wallId] = wallType;
        var geo = new DungeonGeometry(data, new byte[256], types, darkMoon:darkMoon);
        int player=(block+32)%1024;
        return geo.FeatureAt(new System.Drawing.Point(player%32, player/32), DungeonFacing.North, level);
    }

    private static void VerifyDrawing()
    {
        var decals = new HashSet<string>();
        var method = typeof(MapCanvas).GetMethod("DrawDoor", BindingFlags.Instance | BindingFlags.NonPublic)!;
        var map = new MapCanvas();
        foreach (int preset in DungeonSprites.Presets)
        {
            var plaque = (DrawingImage)DungeonSprites.Object("switch", preset);
            Assert(plaque.IsFrozen && plaque.Width == 24 && plaque.Height == 24, "Plaque keeps the fixed sprite bounds.");
            var art = (DrawingGroup)plaque.Drawing;
            var silhouette = (GeometryDrawing)art.Children[2];
            Assert(decals.Add(silhouette.Geometry.ToString()), $"Preset {preset} should use a different plaque outline.");
            Assert(!ReferenceEquals(plaque, DungeonSprites.Object("inscription", preset)) &&
                   !ReferenceEquals(plaque, DungeonSprites.Object("button", preset)), "Semantic icons stay separate.");
            map.SetDungeonSpriteStyle(preset);
            foreach (var side in new[] { new Point(50,0), new Point(0,50) })
            foreach (var state in new[] { DungeonEdge.Door, DungeonEdge.DoorOpen })
            {
                var door = new DrawingGroup();
                using (var dc = door.Open())
                    method.Invoke(map, [dc, state, new Point(), side, true, 1d]);
                var ink = Flatten(door).ToArray();
                var images = ink.OfType<ImageDrawing>().ToArray();
                Assert(images.Length == 1 && ReferenceEquals(images[0].ImageSource,DungeonSprites.Object("door",preset)),
                    "Exactly one selected sprite in either door state; no generic replacement image.");
                Assert(!ink.OfType<GeometryDrawing>().Any(item => item.Geometry is LineGeometry),
                    "No separate white flank strokes on either orientation.");
                if (state == DungeonEdge.DoorOpen)
                    Assert(ink.OfType<DrawingGroup>().Any(layer => layer.ClipGeometry is CombinedGeometry),
                        "An open door removes only the aperture; the themed frame remains.");
            }
        }
        Assert(decals.Count == 10, "All presets have wall-object art.");
    }

    private static IEnumerable<Drawing> Flatten(Drawing drawing)
    {
        yield return drawing;
        if (drawing is DrawingGroup group)
            foreach (var child in group.Children)
                foreach (var descendant in Flatten(child))
                    yield return descendant;
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
