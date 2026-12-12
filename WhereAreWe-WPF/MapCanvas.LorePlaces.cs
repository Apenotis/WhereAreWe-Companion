#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    internal static double LorePlaceSymbolExtent(double tile,double scale,bool sandstone) =>
        sandstone ? Math.Min(Math.Clamp(tile*.62,10,49)*scale,tile*.93) : Math.Clamp(tile*.62,10,25)*scale;

    private void DrawLorePlace(DrawingContext dc,LandsOfLorePlace place,Point center,double width)
    {
        if(place.Kind==LandsOfLorePlaceKind.SecretPassage)
        {
            double extent=width*.6;
            var bounds=CenteredSpriteRect(center,extent);
            var trim=Stroke(SecretPassageAccent,Math.Clamp(width*.07,1,1.8));
            var glyph=NoteText("S",Math.Max(7,width*.52),Brushes.WhiteSmoke,extent*1.3,true);
            dc.DrawRoundedRectangle(RegionExitField,trim,bounds,extent*.2,extent*.2);
            dc.DrawText(glyph,center-new Vector(glyph.Width/2,glyph.Height/2));
            return;
        }
        if(place.Kind is LandsOfLorePlaceKind.Landmark or LandsOfLorePlaceKind.SpinSquare)
        {
            double q=width*.18;
            var bounds=CenteredSpriteRect(center,width*.76);
            var trim=Stroke(place.Kind==LandsOfLorePlaceKind.SpinSquare?SpinSquareAccent:LandmarkAccent,
                Math.Clamp(width*.085,1,2.1));
            var ink=Stroke(Brushes.WhiteSmoke,Math.Clamp(width*.075,1,2));
            dc.DrawRoundedRectangle(RegionExitField,trim,bounds,q*.7,q*.7);
            if(place.Kind==LandsOfLorePlaceKind.Landmark)
            {
                dc.DrawEllipse(null,ink,center,q,q);
                dc.DrawEllipse(Brushes.WhiteSmoke,null,center,q*.35,q*.35);
            }
            else
            {
                var arc=new StreamGeometry();
                using(var ctx=arc.Open())
                {
                    ctx.BeginFigure(center+new Vector(q,0),false,false);
                    ctx.ArcTo(center+new Vector(0,-q),new Size(q,q),0,true,SweepDirection.Clockwise,true,false);
                    ctx.LineTo(center+new Vector(-q*.35,-q*1.35),true,false);
                    ctx.BeginFigure(center+new Vector(0,-q),false,false);
                    ctx.LineTo(center+new Vector(-q*.35,-q*.65),true,false);
                }
                arc.Freeze();
                dc.DrawGeometry(null,ink,arc);
            }
            return;
        }
        if(place.Kind==LandsOfLorePlaceKind.RegionExit)
        {
            // Distinct from doors and portals. The edge keeps the native map's
            // color cue, but the outward arrow identifies a route by shape too.
            var bounds=CenteredSpriteRect(center,width*.76);
            double radius=width*.14;
            var trim=Stroke(RegionExitColor(place.NativeIcon),Math.Clamp(width*.085,1,2.1));
            var ink=Stroke(Brushes.WhiteSmoke,Math.Clamp(width*.09,1,2));
            dc.DrawRoundedRectangle(RegionExitField,trim,bounds,radius,radius);
            double step=width*.14;
            dc.DrawLine(ink,center-new Vector(step*1.35,0),center+new Vector(step,0));
            dc.DrawLine(ink,center+new Vector(0,-step),center+new Vector(step,0));
            dc.DrawLine(ink,center+new Vector(step,0),center+new Vector(0,step));
            return;
        }
        var image=DungeonSprites.Object(place.Kind switch
        {
            LandsOfLorePlaceKind.Fountain => "lore-fountain",
            LandsOfLorePlaceKind.Merchant => "lore-merchant",
            _ => "lore-person"
        },Theme);
        dc.DrawImage(image,CenteredSpriteRect(center,width));
    }

    private Point LorePlaceCenter(LandsOfLorePlace place,Rect tile)
    {
        Point center=Center(tile);
        double offset=tile.Width*.28;
        return place.ApproachFace switch
        {
            0 => center-new Vector(0,offset), 1 => center+new Vector(offset,0),
            2 => center+new Vector(0,offset), 3 => center-new Vector(offset,0),
            _ => center
        };
    }

    private static ulong LorePlaceLegend(LandsOfLorePlaceKind kind) => kind switch
    {
        LandsOfLorePlaceKind.Fountain => LoreFountainLegend,
        LandsOfLorePlaceKind.RegionExit => LoreRegionExitLegend,
        LandsOfLorePlaceKind.Landmark => LoreLandmarkLegend,
        LandsOfLorePlaceKind.SpinSquare => LoreSpinSquareLegend,
        LandsOfLorePlaceKind.SecretPassage => LoreSecretPassageLegend,
        LandsOfLorePlaceKind.Merchant => LoreMerchantLegend,
        _ => LoreNpcLegend
    };

    private static readonly Brush SecretPassageAccent=Ink(233,202,125);
    private static readonly Brush RegionExitField=Ink(24,38,47);
    private static readonly Brush LandmarkAccent=Ink(227,185,118), SpinSquareAccent=Ink(176,151,226);
    private static readonly Brush[] RegionExitColors=
    [
        Ink(245,193,90), Ink(132,147,255), Ink(244,152,87), Ink(245,117,220),
        Ink(255,108,99), Ink(92,234,228), Ink(172,159,255), Ink(134,213,147),
        Ink(177,181,198), Ink(239,219,111)
    ];
    private static Brush RegionExitColor(int icon) =>
        (uint)icon<RegionExitColors.Length?RegionExitColors[icon]:Brushes.LightSteelBlue;

    internal LandsOfLorePlace[] VisibleLorePlaces() =>
        Map is { Geometry.LorePlaces.Length: >0 } map
            ? map.Geometry!.LorePlaces.Where(place=>place.VisibleTile(map.Tiles)!=null).ToArray()
            : [];

    private void UpdateLorePlaceTip(Point point)
    {
        string? text=point.X>=noteWidth && size>=12 && EditableTileAt(point) is int markerTile ? (BladeTownPlaceName(Map,markerTile,EnglishUi) ?? TownPlaceName(Map,markerTile)) : null;
        if (Map is { Geometry.LorePlaces.Length: >0 } map && point.X>=noteWidth &&
            size>=12 && EditableTileAt(point) is int tile)
        {
            foreach(var place in map.Geometry!.LorePlaces)
            {
                if (place.VisibleTile(map.Tiles)!=tile || place.Name(EnglishUi) is not { } name) continue;
                if(place.ApproachFace>=0 && (point-LorePlaceCenter(place,Bounds(tile))).Length>size*.24) continue;
                text=text==null?name:text+System.Environment.NewLine+name;
            }
        }
        if (!Equals(text,ToolTip)) ToolTip=text;
    }
}
