#nullable enable
using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    private readonly DrawingVisual atmosphereVisual = new MarkerOverlayVisual();
    private DispatcherTimer? atmosphereTimer;
    private bool walkingFigure, wallTorches, demoWalk;
    private int atmosphereDim;
    private LevelMap? motionMap, tourMap;
    private Point? previousFigurePoint;
    private long walkingSince, lastStep, lastDemoStep;
    private int tourParty = -1, tourPrevious = -1, tourFacing;
    private int[] torchCandidates = [];
    private readonly List<(int Tile, int Side)> activeTorches = [];
    private static readonly int[] TorchOffsets = [0,1,2,3];
    private static readonly Brush FigureCloak = Shade(Color.FromRgb(106,195,169), Color.FromRgb(18,53,56));
    private static readonly Brush FigureArmor = Shade(Color.FromRgb(244,215,164), Color.FromRgb(74,54,49));
    private static readonly Brush FigureBoot = Shade(Color.FromRgb(138,113,90), Color.FromRgb(30,27,30));
    private static readonly Brush FigureShadow = Tint(160,0,0,0);
    private static readonly Brush FigureHeading = Ink(106,222,184);
    private static readonly Pen FigureOutline = Stroke(Ink(12,21,24), .85);
    private static readonly Brush FlameGold = Ink(255,154,54);
    private static readonly Brush FlameWhite = Ink(255,236,154);
    private static readonly Brush TorchBracket = Ink(109,79,60);
    private static readonly Pen CarriedTorchHandle = Stroke(Ink(175,106,65),1.6);
    private static readonly Brush CarriedTorchFloorLight = MakeCarriedTorchFloorLight();
    private static readonly Brush CarriedTorchGlow = MakeCarriedTorchGlow();
    private static readonly Brush[] TorchGlows = Enumerable.Range(0,8).Select(i =>
    {
        var glow = new RadialGradientBrush { Center = new Point(.5,.5), GradientOrigin = new Point(.5,.5) };
        glow.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(80 + i * 6),255,153,67),0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(48,244,107,39),.45));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,244,107,39),1));
        glow.Freeze();
        return (Brush)glow;
    }).ToArray();

    private static Brush MakeCarriedTorchGlow()
    {
        var glow = new RadialGradientBrush();
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(101,255,177,82),0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(49,255,143,57),.47));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,255,143,57),1));
        glow.Freeze();
        return glow;
    }

    private static Brush MakeCarriedTorchFloorLight()
    {
        var glow = new RadialGradientBrush { RadiusX=.74, RadiusY=.74 };
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(53,255,191,110),0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(40,255,184,100),.64));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(26,255,173,85),1));
        glow.Freeze();
        return glow;
    }

    private static Brush Shade(Color light, Color dark)
    {
        var brush = new LinearGradientBrush(light,dark,55);
        brush.Freeze();
        return brush;
    }

    private bool AtmosphereMap(LevelMap map) => !LevelMap.IsOverworld(map.Level) && RivaArtwork == null && !UsesThorwalCityPlan(map);

    internal void SetAtmosphere(bool figure, bool torches, int dim, bool previewTour)
    {
        dim = Math.Clamp(dim,0,55);
        if (walkingFigure == figure && wallTorches == torches && atmosphereDim == dim && demoWalk == previewTour)
            return;
        walkingFigure = figure;
        wallTorches = torches;
        atmosphereDim = dim;
        demoWalk = previewTour;
        ResetAtmosphere();
        InvalidateVisual();
    }

    private void ResetAtmosphere()
    {
        atmosphereTimer?.Stop();
        motionMap = tourMap = null;
        previousFigurePoint = null;
        tourParty = tourPrevious = -1;
        walkingSince = lastStep = lastDemoStep = 0;
        activeTorches.Clear();
        torchCandidates = [];
        worldFloor.Opacity = worldZoomPreview.Opacity = 1;
        Erase(atmosphereVisual);
        ResetFixtures();
    }

    private void UpdateAtmosphereLayers(LevelMap map, int[] tiles)
    {
        if (!AtmosphereMap(map))
        {
            if (atmosphereTimer?.IsEnabled == true || worldFloor.Opacity != 1 || !atmosphereVisual.ContentBounds.IsEmpty || fixtureMap != null || fixturePulses.Count != 0)
                ResetAtmosphere();
            return;
        }
        worldFloor.Opacity = worldZoomPreview.Opacity = 1 - atmosphereDim / 100.0;
        // The candidates are rebuilt only when the retained map coverage changes.
        if (wallTorches && !ReferenceEquals(tiles,torchCandidates))
        {
            torchCandidates = tiles;
            activeTorches.Clear();
            foreach (int block in tiles)
                if (TryTorchWall(map,block,out int side))
                    activeTorches.Add((block,side));
        }
        if (wallTorches) DrawTorchLayer(map, Stopwatch.GetTimestamp());
        if (wallTorches || walkingFigure || fixturePulses.Count != 0) StartAtmosphereTimer();
    }

    private void StartAtmosphereTimer()
    {
        if (!IsLoaded || !IsVisible) return;
        if (atmosphereTimer == null)
        {
            atmosphereTimer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(48) };
            atmosphereTimer.Tick += (_,_) => TickAtmosphere();
        }
        if (!atmosphereTimer.IsEnabled) atmosphereTimer.Start();
    }

    private bool TryTorchWall(LevelMap map,int tile,out int side)
    {
        side = -1;
        if (!map.Tiles.Contains(tile) || map.UnderkeepSolidTiles.Contains(tile)) return false;
        uint seed = unchecked(((uint)tile + (uint)map.Level * 379U + 17U) * 2654435761U);
        if ((seed >> 24) % 17 != 0) return false;
        foreach (int offset in TorchOffsets)
        {
            int candidate = (int)((seed >> 19) + (uint)offset) & 3;
            if (map.Edge(tile,candidate) == DungeonEdge.Wall && (int)map.Wall(tile,candidate) == 0)
            { side = candidate; return true; }
        }
        return false;
    }

    private void TickAtmosphere()
    {
        if (!IsLoaded || !IsVisible || worldScene is not { } scene || scene.Map != Map || !AtmosphereMap(scene.Map))
        {
            atmosphereTimer?.Stop();
            return;
        }
        // Never redraw the static floor, walls, notes, or fog from this clock.
        if (dragStart.HasValue || IsGrimrockZooming) return;
        long now = Stopwatch.GetTimestamp();
        if (wallTorches) DrawTorchLayer(scene.Map,now);
        if (fixturePulses.Count != 0) DrawFixtureEffects(scene.Map,now);
        bool showTour = walkingFigure && demoWalk && Party >= 0;
        if (showTour) AdvanceTour(scene.Map,now);
        if (walkingFigure && (showTour || lastStep != 0))
        {
            using var party = worldParty.RenderOpen();
            DrawParty(party,scene.Map,WorldViewport());
            if (lastStep != 0 && Stopwatch.GetElapsedTime(lastStep,now).TotalMilliseconds > 440)
                lastStep = 0;
        }
        if (!wallTorches && !showTour && lastStep == 0 && fixturePulses.Count == 0)
            atmosphereTimer?.Stop();
    }

    private void AdvanceTour(LevelMap map,long now)
    {
        if (tourMap != map)
        {
            tourMap = map;
            tourParty = Party;
            tourPrevious = -1;
            tourFacing = (int)Facing;
            lastDemoStep = now;
            return;
        }
        if (Stopwatch.GetElapsedTime(lastDemoStep,now).TotalMilliseconds < 620) return;
        lastDemoStep = now;
        int tile = tourParty;
        if (tile < 0) return;
        int width = map.Width;
        for(int i=0;i<5;i++)
        {
            int direction = (tourFacing + (i == 0 ? 0 : i == 1 ? 1 : i == 2 ? 3 : 2)) & 3;
            if ((direction == 1 && tile % width == width - 1) || (direction == 3 && tile % width == 0)) continue;
            int next = tile + (direction == 0 ? -width : direction == 1 ? 1 : direction == 2 ? width : -1);
            if ((i < 4 && next == tourPrevious) || !map.Tiles.Contains(next) ||
                map.Edge(tile,direction) is not (DungeonEdge.Open or DungeonEdge.DoorOpen)) continue;
            tourPrevious = tile;
            tourParty = next;
            tourFacing = direction;
            return;
        }
    }

    private void DrawTorchLayer(LevelMap map,long now)
    {
        using var dc = atmosphereVisual.RenderOpen();
        if (!wallTorches || size < 19) return;
        double seconds = now / (double)Stopwatch.Frequency;
        int drawn = 0;
        foreach (var (tile,side) in activeTorches)
        {
            if (!map.Tiles.Contains(tile)) continue;
            Rect b = Bounds(tile);
            if (!mapInkArea.IntersectsWith(b)) continue;
            if (drawn++ >= 18) break;
            Point center = Center(b);
            double beat = seconds * (11.7 + tile % 3) + tile * 1.37;
            double flameHeight = .85 + .15 * Math.Sin(beat) + .09 * Math.Cos(beat*1.73);
            double f = Math.Clamp(size * .12,2.4,8);
            int glow = Math.Clamp((int)(4 + 3 * Math.Sin(beat)),0,7);
            dc.PushClip(new RectangleGeometry(b));
            dc.PushTransform(new MatrixTransform(TorchFixtureTransform(center,side,size)));
            // Local -Y goes from the wall into the room, for both pairs of walls.
            // The glow and sparks follow the same mount and remain clipped to the tile.
            Point p=new();
            dc.DrawEllipse(TorchGlows[glow],null,new Point(0,-size*.14),size*.54,size*.54);
            dc.DrawRoundedRectangle(TorchBracket,null,new Rect(-f*.38,0,f*.76,size*.18),f*.23,f*.23);
            dc.DrawRoundedRectangle(TorchBracket,null,new Rect(-f*.63,size*.15,f*1.26,size*.039),f*.18,f*.18);
            var tip = p + new Vector(f*.33*Math.Sin(beat),-f*1.65*flameHeight);
            var shape = new StreamGeometry();
            using (var path = shape.Open())
            {
                path.BeginFigure(p + new Vector(-f*.66,0),true,true);
                path.QuadraticBezierTo(p+new Vector(-f*.9,-f*.71),tip,true,false);
                path.QuadraticBezierTo(p+new Vector(f*.88,-f*.65),p+new Vector(f*.55,0),true,false);
            }
            dc.DrawGeometry(FlameGold,null,shape);
            dc.DrawEllipse(FlameWhite,null,p+new Vector(0,-f*.26),f*.31,f*.49);
            double spark = (seconds * .73 + tile * .421) % 1;
            if (spark < .66)
                dc.DrawEllipse(FlameWhite,null,p+new Vector(Math.Sin(beat*.27)*f*.66,-f*(1.7 + spark*1.8)), f*.12,f*.12);
            dc.Pop();
            dc.Pop();
        }
    }

    internal static Matrix TorchFixtureTransform(Point center,int side,double tileSize)
    {
        Vector inward=side switch { 0=>new(0,1),1=>new(-1,0),2=>new(0,-1),_=>new(1,0) };
        Point head=center-inward*(tileSize*.30);
        return new Matrix(-inward.Y,inward.X,-inward.X,-inward.Y,head.X,head.Y);
    }

    private bool CanDrawWalkingFigure(LevelMap map,int tile) =>
        walkingFigure && AtmosphereMap(map) && size >= 25 && map.Tiles.Contains(tile);

    private bool TryDrawWalkingFigure(DrawingContext dc,LevelMap map,Point center,Vector facing,int displayTile,Point? precise)
    {
        if (!CanDrawWalkingFigure(map,displayTile)) return false;
        Point current = precise ?? TileCenter(displayTile);
        long now = Stopwatch.GetTimestamp();
        if (motionMap != map)
        {
            motionMap = map;
            previousFigurePoint = null;
            walkingSince = lastStep = 0;
        }
        if (previousFigurePoint is Point previous && (previous-current).LengthSquared > .0004)
        {
            if ((previous-current).LengthSquared <= 6.25)
            {
                if (lastStep == 0 || Stopwatch.GetElapsedTime(lastStep,now).TotalMilliseconds > 440) walkingSince = now;
                lastStep = now;
                if (IsLoaded && IsVisible) atmosphereTimer?.Start();
            }
            else walkingSince = lastStep = 0; // A jump is not a walk.
        }
        previousFigurePoint = current;
        double stride = 0;
        if (lastStep != 0)
        {
            double elapsed = Stopwatch.GetElapsedTime(lastStep,now).TotalSeconds;
            if (elapsed < .44)
                stride = Math.Sin(Stopwatch.GetElapsedTime(walkingSince,now).TotalSeconds * 18) * Math.Clamp((.44-elapsed)/.15,0,1);
        }
        double extent = Math.Clamp(size * .69,18,53);
        bool carriesTorch = Theme == 12;
        if (carriesTorch)
        {
            Point tip = CarriedTorchGrip(stride) + CarriedTorchOffset;
            var side = new Vector(-facing.Y,facing.X);
            var lightCenter = center + (side*tip.X - facing*tip.Y) * (extent/30);
            // The moving party layer lights only this already explored tile, never the fog.
            var tile = Bounds(displayTile);
            dc.PushClip(new RectangleGeometry(tile));
            dc.DrawRectangle(CarriedTorchFloorLight,null,tile);
            dc.DrawEllipse(CarriedTorchGlow,null,lightCenter,size*.52,size*.52);
            dc.Pop();
        }
        DrawAdventurer(dc,center,facing,extent,stride,carriesTorch);
        return true;
    }

    // Top-down 2.5D silhouette. Model joint offsets are projected at draw time;
    // the anchor is the live position, never a delayed tween between tiles.
    private static void DrawAdventurer(DrawingContext dc,Point center,Vector direction,double extent,double stride,bool carriesTorch)
    {
        double heading = Math.Atan2(direction.X,-direction.Y)*180/Math.PI;
        dc.PushTransform(new TranslateTransform(center.X,center.Y));
        dc.PushTransform(new RotateTransform(heading));
        dc.PushTransform(new ScaleTransform(extent/30,extent/30));
        dc.DrawEllipse(FigureShadow,null,new Point(.7,3),10,10);
        dc.DrawGeometry(FigureHeading,null,FigureDirection);
        for (int side=-1;side<=1;side+=2)
        {
            double step = side*stride;
            double lift = Math.Max(0,step)*1.8;
            dc.DrawRoundedRectangle(FigureBoot,FigureOutline,new Rect(side*3.4-2.45,3.8-step*4-lift,4.9,7),2,2);
        }
        dc.DrawEllipse(FigureCloak,FigureOutline,new Point(0,1.3),7.4,8.5);
        for (int side=-1;side<=1;side+=2)
        {
            double armSwing = side*stride*3;
            dc.DrawEllipse(FigureArmor,FigureOutline,new Point(side*7.3,-1+armSwing*.46),3.1,3.3);
            dc.DrawEllipse(FigureBoot,FigureOutline,new Point(side*8.15,2+armSwing),1.8,2.7);
        }
        if (carriesTorch)
        {
            var grip = CarriedTorchGrip(stride);
            var tip = grip + CarriedTorchOffset;
            dc.DrawLine(CarriedTorchHandle,grip,tip);
            dc.PushTransform(new TranslateTransform(tip.X,tip.Y));
            dc.DrawGeometry(FlameGold,null,CarriedTorchFlame);
            dc.DrawEllipse(FlameWhite,null,new Point(0,-1),.95,1.35);
            dc.Pop();
        }
        dc.DrawEllipse(FigureArmor,FigureOutline,new Point(0,-4),4.4,5.1);
        dc.DrawRoundedRectangle(FigureBoot,null,new Rect(-3.2,-7.8,6.4,2.1),1,1);
        dc.Pop(); dc.Pop(); dc.Pop();
    }

    private static readonly Geometry FigureDirection = Geometry.Parse("M 0,-15 L -3.4,-12 L 3.4,-12 Z");
    private static readonly Geometry CarriedTorchFlame = Geometry.Parse("M -1.6,0 Q -3,-1.7 1,-4.8 Q .5,-2.8 2.2,-1 Q 2.1,.9 -1.6,0 Z");
    private static readonly Vector CarriedTorchOffset = new(3.2,-8.6);
    private static Point CarriedTorchGrip(double stride) => new(8.15,2+stride*3);
}
