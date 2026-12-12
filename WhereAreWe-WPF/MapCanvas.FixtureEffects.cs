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
    private readonly record struct FixtureSample(int Tile, int Side, FixtureState State,bool Centered=false);
    private readonly record struct FixturePulse(FixtureSample Sample, long Start, bool Preview = false, double? StartPose = null);
    private Dictionary<int,FixtureSample> fixtureSnapshot = new();
    private readonly Dictionary<int,FixturePulse> fixturePulses = new();
    private LevelMap? fixtureMap;

    private bool fixtureEffects, fixtureLive;
    private const double DoorSeconds = .76, SwitchSeconds = .46;


    private const double DoorAnimationMinTile = 10;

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

    // Keep the previous fixture sample across a rebuild of the same visible live
    // map, while allowing normal map changes to reset it on the next render.
    internal void ContinueLiveFixtureHistory(LevelMap previous, LevelMap replacement)
    {
        if (Map == previous && fixtureMap == previous)
            fixtureMap = replacement;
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
            for(int axis=0;axis<2;axis++)
                if(size>=DoorAnimationMinTile && TryCenteredLoreDoor(map,tile,axis,out var centered))
                    current.TryAdd(CenteredDoorKey(tile,axis),new(tile,axis,new(true,centered==DungeonEdge.DoorOpen),Centered:true));
            for(int side=0;side<4;side++)
            {
                var edge=map.Edge(tile,side);
                var wall=map.Wall(tile,side);
                if (size >= DoorAnimationMinTile && edge is (DungeonEdge.Door or DungeonEdge.DoorOpen) && !EdgeReportsCenteredLoreDoor(map,tile,side))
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

    internal static bool TryCenteredLoreDoor(LevelMap map,int tile,int axis,out DungeonEdge state)
    {
        state=default;
        if(map.Tiles.Contains(tile) && map.CenteredTileDoors.TryGetValue(tile*2+axis,out var nativeDoor))
        {
            state=nativeDoor.State;
            return true;
        }
        return tile>=0 && tile<1024 && map.Tiles.Contains(tile) &&
            map.Geometry is { } geometry &&
            (map.NoteProfile==LandsOfLoreSave.Profile || geometry.CenteredDoorAxes?.Contains(tile*2+axis)==true) &&
            geometry.TryPairedDoor(tile,axis,out state) &&
            !geometry.TryPairedDoor(tile,axis^1,out _);
    }

    internal static bool IsEdgeToNativeDoorTile(LevelMap map,int tile,int side)
    {
        if (map.CenteredTileDoors.Count==0) return false;
        int next=side switch
        {
            0 when tile>=map.Width => tile-map.Width,
            1 when tile%map.Width<map.Width-1 => tile+1,
            2 when tile<map.Width*(map.Height-1) => tile+map.Width,
            3 when tile%map.Width>0 => tile-1,
            _ => -1
        };
        return next>=0 && (map.CenteredTileDoors.ContainsKey(next*2) || map.CenteredTileDoors.ContainsKey(next*2+1));
    }

    internal static bool EdgeReportsCenteredLoreDoor(LevelMap map,int tile,int side)
    {
        if(IsEdgeToNativeDoorTile(map,tile,side)) return true;
        if(map.NoteProfile!=LandsOfLoreSave.Profile && map.Geometry?.CenteredDoorAxes is null) return false;
        if(map.Geometry?.CenteredDoorAxes?.Contains(tile*2+(side&1))==true &&
            TryCenteredLoreDoor(map,tile,side&1,out _)) return true;
        int next=side switch
        {
            0 when tile>=32 => tile-32,
            1 when tile%32!=31 => tile+1,
            2 when tile<992 => tile+32,
            3 when tile%32!=0 => tile-1,
            _ => -1
        };
        return TryCenteredLoreDoor(map,next,side&1,out _);
    }

    private static int CenteredDoorKey(int tile,int axis) => (1<<20)+tile*2+axis;

    private static (Point Start,Point End) CenteredDoorSpan(Rect bounds,int axis) =>
        axis==0 ? (new(bounds.Left,bounds.Top+bounds.Height/2),new(bounds.Right,bounds.Top+bounds.Height/2))
                : (new(bounds.Left+bounds.Width/2,bounds.Top),new(bounds.Left+bounds.Width/2,bounds.Bottom));

    private static int EdgeFixtureKey(int tile,int side,int width)
    {
        int own=tile*4+side;
        if ((side==1 && tile%width==width-1) || (side==3 && tile%width==0)) return own;
        int other = tile + (side switch {0 => -width,1 => 1,2 => width,_ => -1});
        return other < 0 ? own : Math.Min(own,other*4+((side+2)&3));
    }

    internal void AnimateVerifiedDoorPassage(LevelMap map, int from, int side)
    {
        if (!fixtureEffects || !fixtureLive || fixtureMap != map || Map != map ||
            size < DoorAnimationMinTile || !map.Tiles.Contains(from) || !mapInkArea.IntersectsWith(Bounds(from)) ||
            map.Edge(from,side) != DungeonEdge.Door) return;
        int key=EdgeFixtureKey(from,side,map.Width);
        // This native door opens for the traversal and immediately returns to
        // closed; a one-shot motion must not replace the persistent wall state.
        fixturePulses[key]=new(new(from,side,new(true,true)),Stopwatch.GetTimestamp(),Preview:true);
        InvalidateVisual();
        StartAtmosphereTimer();
    }

    internal bool PreviewFixtureEffects()
    {
        if (!fixtureEffects || !demoWalk || size < DoorAnimationMinTile || worldScene is not { } scene || scene.Map!=Map ||
            !AtmosphereMap(scene.Map)) return false;
        LevelMap map=scene.Map;
        long now=Stopwatch.GetTimestamp();
        bool foundDoor=false,foundLever=false;
        fixturePulses.Clear();
        foreach(int tile in scene.Tiles)
        {
            if (!map.Tiles.Contains(tile) || !mapInkArea.IntersectsWith(Bounds(tile))) continue;
            for(int axis=0;axis<2 && !foundDoor;axis++)
                if(TryCenteredLoreDoor(map,tile,axis,out var centered))
                {
                    fixturePulses[CenteredDoorKey(tile,axis)]=new(new(tile,axis,new(true,centered!=DungeonEdge.DoorOpen),Centered:true),now,Preview:true);
                    foundDoor=true;
                }
            for(int side=0;side<4;side++)
            {
                var edge=map.Edge(tile,side);
                if(!foundDoor && edge is (DungeonEdge.Door or DungeonEdge.DoorOpen) && !EdgeReportsCenteredLoreDoor(map,tile,side))
                {
                    fixturePulses[EdgeFixtureKey(tile,side,map.Width)]=new(new(tile,side,new(true,edge!=DungeonEdge.DoorOpen)),now,Preview:true);
                    foundDoor=true;
                }
                if(size>=17 && !foundLever && map.Wall(tile,side) is DungeonWallFeature.Lever or DungeonWallFeature.LeverOn or DungeonWallFeature.LeverOff)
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

    private bool FixtureInMotion(int key, bool lightPreview,bool door=false) =>
        !lightPreview && size >= (door ? DoorAnimationMinTile : 17) && fixtureEffects && fixturePulses.ContainsKey(key);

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
            var (tile,side,state,centered) = pulse.Sample;
            if (FixtureProgress(pulse,now) >= 1 || !map.Tiles.Contains(tile))
            {
                fixturePulses.Remove(key);
                restore = true;
                continue;
            }

            var bounds = Bounds(tile);
            if (!mapInkArea.IntersectsWith(bounds) || size < (state.Door ? DoorAnimationMinTile : 17)) continue;
            var (start,end) = side switch
            {
                0 => (bounds.TopLeft,bounds.TopRight), 1 => (bounds.TopRight,bounds.BottomRight),
                2 => (bounds.BottomRight,bounds.BottomLeft), _ => (bounds.BottomLeft,bounds.TopLeft)
            };
            double pose=FixturePose(pulse,now);
            if (state.Door)
            {
                (start,end)=centered ? CenteredDoorSpan(bounds,side) :
                    SternenschweifForgeSymbols.DoorSpan(map,tile,side,start,end);
                if (!centered && IsTerraPortcullis(map,tile,side))
                    DrawTerraPortcullis(dc,start,end,pose,MapSymbolScale);
                else
                    DrawDoorTransition(dc,start,end,pose,MapSymbolScale);
            }
            else DrawThrowingLeverSprite(dc,start,end,2*pose-1,MapSymbolScale);
        }
        // Static ink is restored once, not rebuilt on every frame.
        if (restore) InvalidateVisual();
    }

    private void DrawDoorTransition(DrawingContext dc, Point start, Point end, double opening, double scale)
    {
        double length=(end-start).Length;
        if(length<=0) return;
        var center=Between(start,end,.5);
        var sprite=ConfiguredObjectSprite("door","door");
        double extent=Math.Min(DoorSpriteSize(length,scale),length*.92);
        DrawLayeredDoor(dc,center,extent,sprite,opening);
    }

    private static readonly Geometry ArchedDoorAperture=MakeDoorShape("M7.2,21.8 V10.5 Q7.2,6.6 12,6.6 Q16.8,6.6 16.8,10.5 V21.8 Z");
    private static readonly Geometry WideDoorAperture=MakeDoorShape("M6.4,21.8 V9.8 Q6.4,5.8 12,5.8 Q17.6,5.8 17.6,9.8 V21.8 Z");
    private static readonly Geometry SandstoneDoorAperture=MakeDoorShape("M5.2,21.8 V10 Q5.2,5.3 12,5.3 Q19.4,5.3 19.4,10 V21.8 Z");
    private static readonly Geometry InkDoorAperture=MakeDoorShape("M8.2,21.8 V7.5 H15.8 V21.8 Z");
    private static readonly Geometry QuillDoorAperture=MakeDoorShape("M6.4,24 V10 Q6.4,5.8 12,5.8 Q17.6,5.8 17.6,10 V24 Z");
    private static readonly Geometry ChiseledDoorAperture=MakeDoorShape("M8.2,24 V10 L10,7.2 H14 L15.8,10 V24 Z");
    private static readonly Geometry StoneDoorAperture=MakeDoorShape("M7,21.8 V10 L10,7.2 H14 L17,10 V21.8 Z");
    private static readonly Geometry ClassicDoorFrame=MakeDoorShape("M3.3,21.8 V10 Q3.3,3.8 12,3.8 Q20.7,3.8 20.7,10 V21.8 Z");

    private static Geometry MakeDoorShape(string data)
    {
        Geometry geometry=Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    private void DrawLayeredDoor(DrawingContext dc,Point center,double extent,ImageSource? sprite,double opening)
    {
        var box=new Rect(0,0,24,24);
        Geometry aperture=sprite is null ? ArchedDoorAperture : ObjectStyle("door") switch
        {
            6 => SandstoneDoorAperture,
            7 => WideDoorAperture,
            8 => QuillDoorAperture,
            9 => InkDoorAperture,
            11 => ChiseledDoorAperture,
            12 => StoneDoorAperture,
            _ => ArchedDoorAperture
        };
        // Split the selected artwork into a fixed surround and a movable inset.
        // Clipping the inset before lifting it, then clipping the result again,
        // hides every pixel that would go in front of the lintel or the frame.
        var scale=extent/24;
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,center.X-extent/2,center.Y-extent/2));
        if (opening<=0 && sprite is not null)
            dc.DrawImage(sprite,box);
        else
        {
            if(opening<1)
            {
                dc.PushClip(aperture);
                dc.PushTransform(new TranslateTransform(0,-aperture.Bounds.Height*Math.Clamp(opening,0,1)));
                dc.PushClip(aperture);
                if(sprite is not null) dc.DrawImage(sprite,box);
                else dc.DrawGeometry(Parchment ? PaperDoor.Brush : Amber,Stroke(DoorJambShadow,1.25),aperture);
                dc.Pop();
                dc.Pop();
                dc.Pop();
            }
            dc.PushClip(new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(box),aperture));
            if(sprite is not null) dc.DrawImage(sprite,box);
            else dc.DrawGeometry(Parchment ? PaperWallInk : DarkWallInk,Stroke(DoorJambShadow,1.2),ClassicDoorFrame);
            dc.Pop();
        }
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
        double extent = WallControlExtent("lever",ObjectStyle("lever"),length)*scale;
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
