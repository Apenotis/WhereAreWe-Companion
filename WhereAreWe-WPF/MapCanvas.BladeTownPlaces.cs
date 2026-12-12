#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // Bilingual labels use the same symbol identity as the map and its legend.
    private sealed record BladePlaceInk(string De,string En,Geometry Main,Geometry Detail,Brush Color);
    private static Geometry PlaceShape(string path)
    {
        var shape=Geometry.Parse(path); shape.Freeze(); return shape;
    }
    private static readonly Dictionary<string,BladePlaceInk> BladeTownPlaces=new(StringComparer.Ordinal)
    {
        ["Ma"]=new("Markt","Market",
            PlaceShape("M2,9 L5,4 H15 L18,9 Z M4,10 V16 H16 V10 M3,16 H17"),
            PlaceShape("M7,4 L6,9 M13,4 L14,9 M2,9 H18 M5,13 H15"),Ink(237,173,104)),
        ["He"]=new("Heiler","Healer",
            PlaceShape("M3,10 H17 L15,15 Q14,17 10,17 Q6,17 5,15 Z"),
            PlaceShape("M9,10 L14,4 Q15,2 17,3 Q19,4 17,6 L12,10 M7,14 Q10,15 13,14"),Ink(160,218,191)),
        ["In"]=new("Gasthaus","Inn",
            PlaceShape("M4,7 H13 V16 Q13,17 11,17 H6 Q4,17 4,15 Z"),
            PlaceShape("M13,8 H15 Q18,8 18,11 Q18,14 13,14 M7,9 V14 M10,9 V14 M4,6 Q4,3 7,4 Q9,2 11,4 Q14,3 14,6"),Ink(242,211,137)),
        ["St"]=new("Schmied / Laden","Blacksmith / Shop",
            PlaceShape("M2,7 H17 L15,10 H12 L11,13 H14 V15 H6 V13 H9 L8,10 H5 Z"),
            PlaceShape("M4,7 H16 M6,15 H14"),Ink(194,204,217)),
        ["Te"]=new("Tempel","Temple",
            PlaceShape("M2,8 L10,3 L18,8 Z M3,15 H17 V17 H3 Z"),
            PlaceShape("M5,9 V14 M10,9 V14 M15,9 V14"),Ink(216,188,242)),
        ["Zw"]=new("Alte Zwingfeste","Old Fortress",
            PlaceShape("M3,5 H6 V8 H9 V5 H11 V8 H14 V5 H17 V16 H12 V13 Q10,10 8,13 V16 H3 Z"),
            PlaceShape("M3,9 H17 M4,16 H7 M13,16 H16"),Ink(237,162,143)),
        ["Ha"]=new("Hafen","Harbor",
            PlaceShape("M9,5 A1.5,1.5 0 1 1 11,5 A1.5,1.5 0 1 1 9,5 Z"),
            PlaceShape("M10,7 V16 M7,9 H13 M3,11 Q3,16 10,16 Q17,16 17,11 M2,12 L3,10 5,12 M15,12 L17,10 18,12"),Ink(146,204,230))
    };

    internal static string? BladeTownPlaceName(LevelMap? map,int block,bool english) =>
        map?.NoteProfile==SchicksalsklingeDosLive.Profile && map.Tiles.Contains(block) &&
        map.MarkerAt(block) is {} symbol && BladeTownPlaces.TryGetValue(symbol,out var ink)
            ? english?ink.En:ink.De : null;

    internal static double BladeTownPlaceWidth(double tile,double scale) =>
        Math.Min(tile*.82,Math.Clamp(tile*.68*scale,9,29));

    private static bool DrawBladeTownPlace(DrawingContext dc,LevelMap? map,string symbol,Point center,double extent)
    {
        if(map?.NoteProfile!=SchicksalsklingeDosLive.Profile || extent<7 || !BladeTownPlaces.TryGetValue(symbol,out var ink))
            return false;
        var scale=extent/20;
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,center.X-extent/2,center.Y-extent/2));
        dc.DrawRoundedRectangle(Ink(26,35,43),Stroke(Ink(121,103,71),1),new Rect(.4,.4,19.2,19.2),4,4);
        dc.DrawGeometry(ink.Color,Stroke(ink.Color,1.15),ink.Main);
        dc.DrawGeometry(null,Stroke(Ink(255,244,218),1.25),ink.Detail);
        dc.Pop();
        return true;
    }
}
