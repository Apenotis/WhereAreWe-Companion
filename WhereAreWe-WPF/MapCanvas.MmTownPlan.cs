#nullable enable
using System.Windows;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal enum MmTownGround { Street, Paving, Park, Water, Building, Blocked, Sand, Snow }
internal enum MmTownPlace { Inn, Tavern, Temple, Training, Guild, Smith, Bank, Fountain }

internal static class MmTownPlan
{
    internal static bool IsTerraTown(int level) => level is >= 1 and <= 5;
    internal static bool IsXeenTown(int level) =>
        level is (>= 28 and <= 32) or 49 or 285 or 287 or 289 or 291 or 293;

    // Semantic colors from Eric Van Heest's existing map book, not a rule
    // inferred from a dungeon tileset. Terra's blue service tiles are not water.
    internal static MmTownGround Ground(LevelMap reference,int block)
    {
        if (reference.Fills.GetValueOrDefault(block) is not SolidColorBrush paint) return MmTownGround.Street;
        var c=paint.Color;
        return (c.R,c.G,c.B) switch
        {
            (25,25,112) => MmTownGround.Blocked,
            (245,218,215) or (194,226,252) => MmTownGround.Building,
            (220,220,220) or (169,169,169) => MmTownGround.Paving,
            (192,255,192) => MmTownGround.Park,
            (135,206,235) or (135,206,250) => MmTownGround.Water,
            (255,230,190) => MmTownGround.Sand,
            (216,236,255) or (240,248,255) => MmTownGround.Snow,
            _ => MmTownGround.Street
        };
    }

    internal static MmTownPlace? Place(LevelMap reference,int block,string symbol,string note)
    {
        var line=note.Split('\n',2)[0].Trim();
        if (IsTerraTown(reference.Level) && Ground(reference,block)==MmTownGround.Building)
            return symbol switch
            {
                "In" => MmTownPlace.Inn, "Ta" => MmTownPlace.Tavern, "Te" => MmTownPlace.Temple,
                "Tr" => MmTownPlace.Training, "Gu" => MmTownPlace.Guild, _ => null
            };
        return (symbol,line) switch
        {
            ("In","Inn") => MmTownPlace.Inn,
            (_,"Tavern") => MmTownPlace.Tavern,
            ("Te","Temple") => MmTownPlace.Temple,
            ("Tr","Training") => MmTownPlace.Training,
            ("Ba","Bank") => MmTownPlace.Bank,
            (_,"Blacksmith" or "Smithy") => MmTownPlace.Smith,
            ("Fo","Fountain") => MmTownPlace.Fountain,
            ("Gu",_) when line.StartsWith("Guild (membership available",StringComparison.Ordinal) => MmTownPlace.Guild,
            _ => null
        };
    }
}

public sealed partial class MapCanvas
{
    internal LevelMap? MmTownReference { get; set; }
    internal bool MmTownPlanEnabled { get; set; }
    internal LevelMap? TownArt(LevelMap? map) => MmTownPlanEnabled ? TownReferenceFor(map) : null;
    // The verified Xeen town, not level 28 from another game. The map book
    // names its full town sheet; a live map uses the same scoped art reference.
    internal bool UsesPlainVertigoBackdrop(LevelMap? map) =>
        map?.Level==28 && TownReferenceFor(map)!=null;
    internal LevelMap? TownReferenceFor(LevelMap? map) => map?.MmTownBook == true ? map :
        map != null && MmTownReference is { MmTownBook:true } art && art.Level==map.Level ? art : null;

    private static readonly Brush TownPaper=Ink(46,57,61), TownStreet=Ink(224,209,176),
        TownPaving=Ink(194,192,178), TownPark=Ink(151,177,142), TownWater=Ink(104,161,178),
        TownBuilding=Ink(202,160,137), TownRoof=Ink(219,179,156), TownBlock=Ink(126,127,116),
        TownSand=Ink(235,202,154), TownSnow=Ink(222,232,231), TownBoundary=Ink(103,83,70),
        TownBrick=Ink(168,155,132), TownWaterLine=Ink(158,198,203);

    internal static MmTownPlace? VisibleTownPlace(LevelMap map,LevelMap art,int tile) =>
        map.Tiles.Contains(tile) && art.MmTownPlaces.TryGetValue(tile,out var place) ? place : null;

    private string? TownPlaceName(LevelMap? map,int block) =>
        map!=null && TownArt(map) is {} art && VisibleTownPlace(map,art,block) is {} place
            ? (EnglishUi ? TownPlaceNames[(int)place].En : TownPlaceNames[(int)place].De) : null;

    private static readonly (string De,string En)[] TownPlaceNames =
    [
        ("Gasthaus","Inn"), ("Taverne","Tavern"), ("Tempel","Temple"),
        ("Trainingsplatz","Training"), ("Gilde","Guild"), ("Schmiede","Smithy"),
        ("Bank","Bank"), ("Brunnen","Fountain")
    ];

    private void DrawMmTownFloor(DrawingContext dc,LevelMap art,int[] visibleTiles)
    {
        foreach (int block in visibleTiles)
        {
            var rect=Bounds(block);
            var ground=MmTownPlan.Ground(art,block);
            var fill=ground switch
            {
                MmTownGround.Paving=>TownPaving, MmTownGround.Park=>TownPark, MmTownGround.Water=>TownWater,
                MmTownGround.Building=>TownBuilding, MmTownGround.Blocked=>TownBlock,
                MmTownGround.Sand=>TownSand, MmTownGround.Snow=>TownSnow, _=>TownStreet
            };
            dc.DrawRectangle(fill,null,rect);
            if(size<12) continue;
            Point P(double x,double y)=>new(rect.Left+rect.Width*x,rect.Top+rect.Height*y);
            if(ground==MmTownGround.Paving)
            {
                var joint=Stroke(TownBrick, Math.Min(size*.027,.75));
                dc.DrawLine(joint,P(0,.51),P(1,.51));
                dc.DrawLine(joint,P(.31,0),P(.31,.51));
                dc.DrawLine(joint,P(.72,.51),P(.72,1));
            }
            else if(ground==MmTownGround.Water && (block&1)==0)
                dc.DrawLine(Stroke(TownWaterLine,Math.Min(size*.04,1.15)),P(.21,.56),P(.77,.56));
            else if(ground==MmTownGround.Building)
            {
                // A gentle upper facet indicates known building footprint
                // without obscuring a party or doors inside the building.
                dc.DrawRectangle(TownRoof,null,new Rect(P(.06,.05),P(.94,.40)));
            }
        }
    }

    private void DrawMmTownPlace(DrawingContext dc,MmTownPlace place,Point center)
    {
        // Original vector signage, compact enough not to cover a passage.
        double extent=BladeTownPlaceWidth(size,MapSymbolScale);
        if(extent<7)return;
        double scale=extent/20;
        var shape=TownPlaceShapes[(int)place];
        dc.PushTransform(new MatrixTransform(scale,0,0,scale,center.X-extent/2,center.Y-extent/2));
        dc.DrawRoundedRectangle(TownSignBackground,TownSignBorder,new Rect(1,1,18,18),4,4);
        dc.DrawGeometry(null,TownSignInk,shape);
        dc.Pop();
    }

    private static readonly Brush TownSignBackground=Ink(48,57,61);
    private static readonly Pen TownSignBorder=Stroke(Ink(105,79,59),.9);
    private static readonly Pen TownSignInk=Stroke(Ink(255,230,171),1.25);
    private static readonly Geometry[] TownPlaceShapes =
    [
        PlaceShape("M4,14V6 M4,12H16V15 M5,9H8V12 M8,9H14Q16,9 16,12"),
        PlaceShape("M5,6H13V15H5Z M13,8H16V12H13 M8,8V13"),
        PlaceShape("M3,8L10,4 17,8Z M6,9V14 M10,9V14 M14,9V14 M4,16H16"),
        PlaceShape("M5,5L15,15 M15,5L5,15 M4,12L8,16 M12,16L16,12"),
        PlaceShape("M4,6Q7,5 10,7Q13,5 16,6V14Q13,13 10,15Q7,13 4,14Z M10,7V15"),
        PlaceShape("M4,7H16L13,10H11L10,13H14V15H6V13H9V10H6Z"),
        PlaceShape("M10,4V16 M14,6H8Q5,6 5,8Q5,10 8,10H12Q15,10 15,12Q15,14 12,14H6"),
        PlaceShape("M4,12Q10,16 16,12 M10,12V5 M6,10Q7,6 10,6Q13,6 14,10")
    ];
}
