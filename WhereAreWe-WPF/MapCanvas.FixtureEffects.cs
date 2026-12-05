#nullable enable
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    private readonly DrawingVisual reactionVisual = new MarkerOverlayVisual();
    private readonly record struct FixtureState(bool Door, bool Active);
    private readonly record struct FixtureSample(int Tile, int Side, FixtureState State);
    private readonly record struct FixturePulse(FixtureSample Sample, long Start, bool Preview = false, double? StartPose = null);
    private Dictionary<int,FixtureSample> fixtureSnapshot = new();
    private readonly Dictionary<int,FixturePulse> fixturePulses = new();
    private LevelMap? fixtureMap;

    private bool fixtureEffects, fixtureLive;
    private const double DoorSeconds = .62, SwitchSeconds = .46;


    internal void SetFixtureEffects(bool enabled,bool liveSession)
    {
        if (fixtureEffects == enabled && fixtureLive == liveSession) return;
        fixtureEffects = enabled;
        fixtureLive = liveSession;
        ResetFixtures();
        InvalidateVisual();
    }

    internal void ResetFixtures()
    {
        fixtureSnapshot.Clear();
        fixturePulses.Clear();
        fixtureMap = null;

        Erase(reactionVisual);
    }

    // Only observed tiles are sampled. Doors are keyed by their shared edge,
    // and a fixture is animated only if two samples give an explicit state.
    private void SampleFixtures(LevelMap map, int[] tiles)
    {
        if (!fixtureEffects || !fixtureLive || !AtmosphereMap(map)) return;
        if (fixtureMap != map)
        {
            ResetFixtures();
            fixtureMap = map;
        }
        var current = new Dictionary<int,FixtureSample>();
        foreach(int tile in tiles)
        {
            if (!map.Tiles.Contains(tile) || map.UnderkeepSolidTiles.Contains(tile)) continue;
            for(int side=0;side<4;side++)
            {
                var edge=map.Edge(tile,side);
                var wall=map.Wall(tile,side);
                if (size >= 17 && edge is (DungeonEdge.Door or DungeonEdge.DoorOpen))
                {
                    int key=EdgeFixtureKey(tile,side,map.Width);
                    current.TryAdd(key,new(tile,side,new(true,edge==DungeonEdge.DoorOpen)));
                }
                if (size >= 17 && wall is (DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff))
                    current.TryAdd(int.MinValue+tile*4+side,new(tile,side,new(false,wall==DungeonWallFeature.LeverOn)));
            }
        }
        long now=Stopwatch.GetTimestamp();
        foreach(var (key,sample) in current)
            if (fixtureSnapshot.TryGetValue(key,out var previous) && previous.State.Active != sample.State.Active &&
                mapInkArea.IntersectsWith(Bounds(sample.Tile)) && fixturePulses.Count < 20)
                fixturePulses[key]=new(sample,now,StartPose:
                    fixturePulses.TryGetValue(key,out var underway) ? FixturePose(underway,now) : null);
        fixtureSnapshot=current;
    }

    private static int EdgeFixtureKey(int tile,int side,int width)
    {
        int own=tile*4+side;
        if ((side==1 && tile%width==width-1) || (side==3 && tile%width==0)) return own;
        int other = tile + (side switch {0 => -width,1 => 1,2 => width,_ => -1});
        return other < 0 ? own : Math.Min(own,other*4+((side+2)&3));
    }

    internal bool PreviewFixtureEffects()
    {
        if (!fixtureEffects || !demoWalk || size < 17 || worldScene is not { } scene || scene.Map!=Map ||
            !AtmosphereMap(scene.Map)) return false;
        LevelMap map=scene.Map;
        long now=Stopwatch.GetTimestamp();
        bool foundDoor=false,foundLever=false;
        fixturePulses.Clear();
        foreach(int tile in scene.Tiles)
        {
            if (!map.Tiles.Contains(tile) || !mapInkArea.IntersectsWith(Bounds(tile))) continue;
            for(int side=0;side<4;side++)
            {
                var edge=map.Edge(tile,side);
                if(!foundDoor && edge is DungeonEdge.Door or DungeonEdge.DoorOpen)
                {
                    fixturePulses[EdgeFixtureKey(tile,side,map.Width)]=new(new(tile,side,new(true,edge!=DungeonEdge.DoorOpen)),now,Preview:true);
                    foundDoor=true;
                }
                if(!foundLever && map.Wall(tile,side) is DungeonWallFeature.Lever or DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff)
                {
                    var wall=map.Wall(tile,side);
                    fixturePulses[int.MinValue+tile*4+side]=new(new(tile,side,new(false,wall!=DungeonWallFeature.LeverOn)),
                        now,Preview:true,StartPose:wall==DungeonWallFeature.Lever ? .5 : null);
                    foundLever=true;
                }
            }
            if(foundDoor && foundLever) break;
        }
        if(fixturePulses.Count==0) return false;
        InvalidateVisual();
        StartAtmosphereTimer();
        return true;
    }

    private bool FixtureInMotion(int key, bool lightPreview) =>
        !lightPreview && size >= 17 && fixtureEffects && fixturePulses.ContainsKey(key);

    private static double FixtureProgress(FixturePulse pulse,long now) =>
        Stopwatch.GetElapsedTime(pulse.Start,now).TotalSeconds /
        ((pulse.Sample.State.Door ? DoorSeconds : SwitchSeconds) * (pulse.Preview ? 2.2 : 1));

    private static double FixturePose(FixturePulse pulse,long now)
    {
        double t=Math.Clamp(FixtureProgress(pulse,now),0,1);
        if (pulse.Preview) t=Math.Min(1,(1-Math.Abs(2*t-1))*1.1);
        double to=pulse.Sample.State.Active ? 1 : 0;
        double from=pulse.StartPose ?? 1-to;
        return from+(to-from)*t*t*(3-2*t);
    }

    private void DrawFixtureEffects(LevelMap map,long now)
    {
        bool restore = false;
        using (var dc = reactionVisual.RenderOpen())
        foreach (var (key,pulse) in fixturePulses.ToArray())
        {
            var (tile,side,state) = pulse.Sample;
            if (FixtureProgress(pulse,now) >= 1 || !map.Tiles.Contains(tile))
            {
                fixturePulses.Remove(key);
                restore = true;
                continue;
            }

            var bounds = Bounds(tile);
            if (!mapInkArea.IntersectsWith(bounds) || size < 17) continue;
            var (start,end) = side switch
            {
                0 => (bounds.TopLeft,bounds.TopRight), 1 => (bounds.TopRight,bounds.BottomRight),
                2 => (bounds.BottomRight,bounds.BottomLeft), _ => (bounds.BottomLeft,bounds.TopLeft)
            };
            double pose=FixturePose(pulse,now);
            if (state.Door) DrawSwingingDoorSprite(dc,start,end,pose,MapSymbolScale);
            else DrawThrowingLeverSprite(dc,start,end,2*pose-1,MapSymbolScale);
        }
        // Static ink is restored once, not rebuilt on every frame.
        if (restore) InvalidateVisual();
    }

    private void DrawSwingingDoorSprite(DrawingContext dc, Point start, Point end, double opening, double scale)
    {
        var axis = end-start;
        double length=axis.Length;
        if(length<=0) return;
        axis/=length;
        var center = Between(start,end,.5);
        var inward = new Vector(-axis.Y,axis.X);
        var leaf = ConfiguredObjectSprite("door","door") ?? DungeonSprites.Object("door",Theme);
        double extent = DoorSpriteSize(length,scale);
        // Keep the same leaf visible all the way to its resting open pose.
        DrawDoor(dc,DungeonEdge.Door,start,end,symbolScale: scale, frameOnly: true);

        double radians = opening * Math.PI * .35;
        // Project the existing door artwork around a fixed jamb, keeping the hinge
        // in place as the leaf narrows and swings into the tile.
        var hinge = center - axis * (extent * .38);
        double stretch = Math.Cos(radians);
        Vector foot = axis * stretch + inward * (Math.Sin(radians) * .68);
        // Door emblems are normally upright, including on vertical edges.
        // Transform points along the actual edge and preserve the other axis.
        var x = new Vector(1,0) + (foot-axis)*axis.X;
        var y = new Vector(0,1) + (foot-axis)*axis.Y;
        var point = hinge + foot * (extent * .38);
        dc.PushTransform(new MatrixTransform(x.X,x.Y,y.X,y.Y,point.X,point.Y));
        dc.DrawImage(leaf,CenteredSpriteRect(new Point(),extent));
        dc.Pop();
    }

    private void DrawThrowingLeverSprite(DrawingContext dc, Point start, Point end, double throwPosition, double scale)
    {
        var axis = end-start;
        double length=axis.Length;
        if(length<=0) return;
        axis/=length;
        var inward = new Vector(-axis.Y,axis.X);
        var wall = Between(start,end,.5);
        if (ConfiguredObjectSprite("lever","lever") is not { } lever)
        {
            var center = wall + inward * (Math.Max(length*.15,1.8) + 1);
            double radius = Math.Max(length*.15,1.8) * scale;
            var handle = center + (axis * throwPosition + inward) * radius;
            dc.DrawLine(Stroke(FixtureInk,Math.Clamp(radius*.27,1,2)),center,handle);
            dc.DrawEllipse(FixtureInk,null,center,radius*.38,radius*.38);
            dc.DrawEllipse(FixtureInk,null,handle,radius*.30,radius*.30);
            return;
        }
        var anchor = wall + inward*(length*.27 + 1);
        double extent = (UsesLargerMapSymbols(ObjectStyle("lever")) ? Math.Min(length*.56,47) : Math.Min(length*.54,25))*scale;
        var box = CenteredSpriteRect(new Point(),extent);
        var pivotY = extent*.15;
        dc.PushTransform(new MatrixTransform(axis.X,axis.Y,-inward.X,-inward.Y,anchor.X,anchor.Y));
        dc.PushClip(new RectangleGeometry(new Rect(box.X,pivotY,extent,box.Bottom-pivotY)));
        dc.DrawImage(lever, box);
        dc.Pop();
        dc.PushClip(new RectangleGeometry(new Rect(box.X,box.Y,extent,pivotY-box.Y)));
        double side = throwPosition < 0 ? -1 : 1;
        double bend = Math.Abs(throwPosition);
        // Keep the base fixed: only the sprite above its pin moves. Blend in
        // the upright artwork through the midpoint instead of flipping abruptly.
        if (bend < .58 && ConfiguredObjectSprite("lever","lever-neutral") is { } neutral)
        {
            dc.PushOpacity(1-bend/.58);
            dc.DrawImage(neutral,box);
            dc.Pop();
        }
        if (bend > .01)
        {
            dc.PushOpacity(Math.Min(1,bend/.58));
            dc.PushTransform(new ScaleTransform(side*(.33 + .67*bend),1));
            dc.DrawImage(lever,box);
            dc.Pop();
            dc.Pop();
        }
        dc.Pop();
        dc.Pop();
    }
}
