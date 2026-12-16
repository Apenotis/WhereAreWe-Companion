#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal enum LoreHintMarkResult { None, Explored, ThroughFog, Unexplored }

internal sealed record LoreHintFocus(int Area,IReadOnlyList<int> Anchors,int Stage)
{
    private int Span => Stage==1?8:Stage==2?4:1;

    // Hint markers are coordinates only; never use unrevealed geometry, objects,
    // doors or floor shapes. Stages 1/2 use fixed grid sectors, not the exact spot.
    internal int[] FogTiles(IReadOnlySet<int> explored)
    {
        if(Stage is <1 or >3) return [];
        int span=Span;
        return Anchors.Where(t=>(uint)t<1024 && !explored.Contains(t))
            .Select(t=>(x:t%32/span*span,y:t/32/span*span)).Distinct()
            .Select(sector=>{
                var tiles=Enumerable.Range(0,span*span)
                    .Select(n=>(sector.y+n/span)*32+sector.x+n%span).ToArray();
                if(Stage==1 && tiles.Any(explored.Contains)) return -1;
                return tiles.Where(t=>!explored.Contains(t))
                    .OrderBy(t=>Math.Abs(t%32-sector.x-(span-1)*.5)+Math.Abs(t/32-sector.y-(span-1)*.5))
                    .FirstOrDefault(-1);
            }).Where(t=>t>=0).Order().ToArray();
    }

    internal int[] DiscoveredTiles(IEnumerable<int> tiles)
    {
        if(Stage is <1 or >3) return [];
        // Aligned regions intentionally do not put the answer at the centre.
        int span=Span;
        var sectors=Anchors.Where(t=>(uint)t<1024).Select(t=>(t%32/span,t/32/span)).ToHashSet();
        return tiles.Where(t=>(uint)t<1024 && sectors.Contains((t%32/span,t/32/span))).Order().ToArray();
    }
}

public sealed partial class MapCanvas
{
    private readonly DrawingVisual loreHintVisual=new MarkerOverlayVisual();
    private LoreHintFocus? loreHintFocus;
    private LoreHintFocus? darkMoonHintFocus;
    internal LoreHintFocus? BookOneHintSelection { get; private set; }

    internal void SetBookOneHintFocus(LoreHintFocus? focus)
    {
        if (BookOneHintSelection == focus) return;
        BookOneHintSelection = focus;
        if (Map is { } map) RedrawLoreHintFocus(map);
        else Erase(loreHintVisual);
    }
    internal bool LiveDarkMoonHintContext { get; set; }
    internal int? DarkMoonMarkedTile => darkMoonHintFocus is { } mark && CanMarkDarkMoonTile(mark.Area, mark.Anchors[0])
        ? mark.Anchors[0] : null;

    internal bool CanMarkDarkMoonTile(int area, int tile) => LiveDarkMoonHintContext &&
        (uint)tile < 1024 && Map is { Width: 32, Height: 32 } map && map.Level == area && map.Tiles.Contains(tile);

    internal bool MarkDarkMoonTile(int area, int tile)
    {
        if (!CanMarkDarkMoonTile(area, tile)) return false;
        darkMoonHintFocus = new LoreHintFocus(area, [tile], 3);
        RedrawLoreHintFocus(Map!);
        return true;
    }

    internal void ClearDarkMoonHint()
    {
        if (darkMoonHintFocus == null) return;
        darkMoonHintFocus = null;
        if (Map is { } map) RedrawLoreHintFocus(map);
        else Erase(loreHintVisual);
    }
    private LoreHintFocus? beholderHintFocus;
    internal bool LiveBeholderHintContext { get; set; }
    internal bool LiveMythDrannorHintContext { get; set; }
    internal int? BeholderMarkedTile => beholderHintFocus is { } mark &&
        CanMarkBeholderHintTile(mark.Area, mark.Anchors[0]) ? mark.Anchors[0] : null;

    internal bool CanMarkBeholderHintTile(int area, int tile) =>
        Map is { Width: 32, Height: 32, Geometry: not null } map &&
        map.Level == area && map.Tiles.Contains(tile) &&
        (LiveBeholderHintContext && BeholderReferenceWindow.HintAnchor(area) == tile &&
            map.Floor(tile) == WhereAreWe.EyeOfTheBeholder.DungeonTileFeature.PressurePlate ||
         LiveMythDrannorHintContext && BeholderReferenceWindow.MythDrannorHintAnchor(area) == tile);

    internal bool MarkBeholderHintTile(int area, int tile)
    {
        if (!CanMarkBeholderHintTile(area, tile)) return false;
        beholderHintFocus = new LoreHintFocus(area, [tile], 3);
        RedrawLoreHintFocus(Map!);
        return true;
    }

    internal void ClearBeholderHint()
    {
        if (beholderHintFocus == null) return;
        beholderHintFocus = null;
        if (Map is { } map) RedrawLoreHintFocus(map);
        else Erase(loreHintVisual);
    }

    private static readonly Brush LoreHintWash=Tint(53,255,195,73);
    private static readonly Pen LoreHintOutline=Stroke(Ink(255,212,105),2.6);
    private static readonly Pen LoreHintShadow=Stroke(Ink(37,25,11),5);
    private static readonly Brush LoreFogGlow=Tint(40,255,194,81);
    private static readonly Brush LoreFogDot=Tint(184,255,219,135);
    private static readonly Pen LoreFogRing=Stroke(Tint(136,255,210,113),1.2);
    internal LoreHintFocus? LoreHintSelection => loreHintFocus;

    internal void SetLoreHintFocus(LoreHintFocus? focus)
    {
        loreHintFocus=focus;
        if(Map is { } map) RedrawLoreHintFocus(map);
        else Erase(loreHintVisual);
    }

    private (LevelMap Map,int Tile,int Side,bool BladeInformer)? arkaniaHint;

    internal bool MarkArkaniaHint(LevelMap map,int tile,int side=-1,bool allowBladeInformer=false)
    {
        if(Map!=map || (allowBladeInformer ? map.BladeInformerTile!=tile : !map.Tiles.Contains(tile)) || side is < -1 or > 3)return false;
        arkaniaHint=(map,tile,side,allowBladeInformer);
        RedrawLoreHintFocus(map);
        return true;
    }

    internal void ClearArkaniaHint()
    {
        if(arkaniaHint==null)return;
        arkaniaHint=null;
        if(Map is {} map)RedrawLoreHintFocus(map);
        else Erase(loreHintVisual);
    }

    private void RedrawLoreHintFocus(LevelMap map)
    {
        if(arkaniaHint is {} hint)
        {
            if(hint.Map!=map || (hint.BladeInformer ? map.BladeInformerTile!=hint.Tile : !map.Tiles.Contains(hint.Tile)))arkaniaHint=null;
            else if(size>0 && !mapInkArea.IsEmpty)
            {
                using var marker=loreHintVisual.RenderOpen();
                var bounds=Bounds(hint.Tile);
                if(bounds.IntersectsWith(mapInkArea))
                {
                    if(hint.Side<0)marker.DrawRectangle(LoreHintWash,null,bounds);
                    var center=Center(bounds);
                    center=hint.Side switch
                    {
                        0 => new Point(center.X,bounds.Top),
                        1 => new Point(bounds.Right,center.Y),
                        2 => new Point(center.X,bounds.Bottom),
                        3 => new Point(bounds.Left,center.Y),
                        _ => center
                    };
                    double radius=Math.Clamp(size*.38,5,14);
                    marker.DrawEllipse(LoreFogGlow,LoreHintShadow,center,radius,radius);
                    marker.DrawEllipse(null,LoreHintOutline,center,radius,radius);
                }
                return;
            }
        }
        if (DarkMoonMarkedTile == null) darkMoonHintFocus = null;
        if (BeholderMarkedTile == null) beholderHintFocus = null;
        var eobFocus = darkMoonHintFocus ?? beholderHintFocus;
        if (BookOneHintSelection is { } selected &&
            (selected.Area != map.Level || !selected.Anchors.Any(map.Tiles.Contains)))
            BookOneHintSelection = null;
        var focus = eobFocus ?? BookOneHintSelection ?? (map.NoteProfile == LandsOfLoreSave.Profile ? loreHintFocus : null);
        if(focus == null || focus.Area!=map.Level || map.Width!=32 || size<=0 || mapInkArea.IsEmpty)
        {
            Erase(loreHintVisual);
            return;
        }
        var shown=focus.DiscoveredTiles(map.Tiles).ToHashSet();
        var fog=ReferenceEquals(focus, loreHintFocus) ? focus.FogTiles(map.Tiles) : [];
        if(shown.Count==0 && fog.Length==0) { Erase(loreHintVisual); return; }
        using var dc=loreHintVisual.RenderOpen();
        foreach(int tile in shown)
        {
            var b=Bounds(tile);
            if(!b.IntersectsWith(mapInkArea)) continue;
            dc.DrawRectangle(LoreHintWash,null,b);
        }
        foreach(int tile in shown)
        {
            var b=Bounds(tile);
            if(!b.IntersectsWith(mapInkArea)) continue;
            if(focus.Stage==3)
            {
                b.Inflate(-Math.Min(3,size/5),-Math.Min(3,size/5));
                dc.DrawRoundedRectangle(null,LoreHintShadow,b,3,3);
                dc.DrawRoundedRectangle(null,LoreHintOutline,b,3,3);
                continue;
            }
            if(!shown.Contains(tile-32)) Edge(b.TopLeft,b.TopRight);
            if(tile%32==31||!shown.Contains(tile+1)) Edge(b.TopRight,b.BottomRight);
            if(!shown.Contains(tile+32)) Edge(b.BottomRight,b.BottomLeft);
            if(tile%32==0||!shown.Contains(tile-1)) Edge(b.BottomLeft,b.TopLeft);
        }
        foreach(int tile in fog)
        {
            var b=Bounds(tile);
            if(!b.IntersectsWith(mapInkArea)) continue;
            Point center=Center(b);
            double radius=Math.Clamp(size*(focus.Stage==3?.27:.20),3,9);
            dc.DrawEllipse(LoreFogGlow,LoreFogRing,center,radius,radius);
            dc.DrawEllipse(LoreFogDot,null,center,radius*.32,radius*.32);
        }

        void Edge(Point a,Point b)
        {
            dc.DrawLine(LoreHintShadow,a,b);
            dc.DrawLine(LoreHintOutline,a,b);
        }
    }
}
