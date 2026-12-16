#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

// Grid-aligned map art. Cached approved illustration assets and vector fallbacks.
internal static partial class DungeonSprites
{
    internal static readonly string[] Objects = ["button", "door", "switch", "pit", "lever"];
    internal const int ChiseledBronze = 13;
    private static readonly int[] LegacyPresets = [0, 1, 3, 5, 6, 7, 8, 9, 11, 12];
    internal static readonly int[] Presets = [.. LegacyPresets, ChiseledBronze];
    private static readonly Geometry Frame = FrozenGeometry("M0,0 L24,0 24,24 0,24 Z");
    private sealed record Finish(Brush Edge, Brush Shine, Color Tint, double Mix, Geometry? Plate, Brush? Rim, bool Relief = false);
    private static readonly Dictionary<int, Finish> Finishes = new()
    {
        [0] = Material("#081921", "#D5FBF6", "#75C8CB", .26, "M5,2 H19 L22,5 V19 L19,22 H5 L2,19 V5 Z", "#4E8290"),
        [1] = Material("#452B16", "#FFF1C7", "#BF8C52", .68, "M5,2 Q12,3 19,2 Q20,4 22,5 L21,19 19,22 Q12,20 5,22 L2,19 3,5 Z", "#C49B65"),
        [3] = Material("#131823", "#F5FAFF", "#B5C5D8", .44, "M3,7 L7,3 H17 L21,7 V17 L17,21 H7 L3,17 Z", "#C4D0DC"),
        [5] = Material("#171E26", "#FFF2D6", "#D1AB6D", 0),
        [6] = Material("#282724", "#FAF3C6", "#A1A786", .57, "M1,8 L6,3 12,2 20,4 22,11 21,19 17,22 8,21 3,18 Z", "#929278"),
        [7] = Material("#282823", "#FFF9E9", "#D1CDC2", .85),
        [8] = Material("#462710", "#FFDC9D", "#C79B62", .8),
        [9] = Material("#21354F", "#FBF2D9", "#55748D", .8),
        [11] = Material("#262C2B","#F4F2E6","#B6B5A7",.57),
        [12] = Material("#0E191D","#E7EBE8","#668B86",.58)
    };

    private sealed record Sprite(string Outline, string Fill, string Detail, string Color);
    private static readonly Dictionary<string, Sprite> Shapes = new()
    {
        ["0"] = new("M4,19 L7,13 16,4 Q20,2 21,6 L20,9 11,18 Z", "M4,19 L7,13 11,18 Z", "M8,13 L11,16 M12,12 L18,6 M4,21 H12", "#D1AB6D"),
        ["1"] = new("M6,3 H15 L19,7 V21 H6 Z", "M15,3 V8 H19", "M9,11 H16 M9,14 H16 M9,17 H13", "#8BCFDF"),
        ["2"] = new("F0 M12,9 C11,5 14,2 17,2 C20,2 22,4 22,7 C22,10 20,12 16,12 L12,16 H9 V19 H6 V21 H3 V17 Z M15,7 A1.7,1.7 0 1 0 18.4,7 A1.7,1.7 0 1 0 15,7 Z", "", "M5,18 L11,12", "#E1AE4E"),
        ["3"] = new("M8,3 H16 L21,8 V16 L16,21 H8 L3,16 V8 Z", "", "M6,12 H17 M12,7 L17,12 12,17", "#73D4B5"),
        ["4"] = new("M8,3 H16 L21,8 V16 L16,21 H8 L3,16 V8 Z", "", "M7,12 L10.5,16 17,8", "#9DD278"),
        ["5"] = new("M8,3 H16 L21,8 V16 L16,21 H8 L3,16 V8 Z", "", "M8,8 L16,16 M16,8 L8,16", "#DC766D"),
        ["6"] = new("M12,2 L22,12 12,22 2,12 Z", "", "M9,10 Q9,7 12,7 Q15,7 15,10 Q15,11.4 12,13 V14 M12,17 V17.4", "#86AEE8"),
        ["7"] = new("M12,2 L22,20 H2 Z", "", "M12,9 V14 M12,17 V17.4", "#E5AF67"),
        ["button"] = new("M5,4 H19 L21,6 V18 L19,20 H5 L3,18 V6 Z", "M8,8 H16 V16 H8 Z", "M6,6 H18 M10,10 H14", "#CF8666"),
        ["door"] = new("M4,21 V9 Q4,3 12,3 Q20,3 20,9 V21 Z", "M7,21 V9 Q7,6 12,6 Q17,6 17,9 V21 Z", "M10,8 V19 M14,8 V19 M14,13 H16", "#CFA771"),
        ["pit"] = new("M3,7 L8,4 H17 L21,7 V18 L17,21 H7 L3,18 Z", "M6,9 L9,7 H16 L18,9 V16 L15,18 H8 L6,16 Z", "M5,8 L8,6 M16,19 L19,17", "#9AABC5"),
        ["lever"] = new("M4,18 L7,15 H17 L20,18 V21 H4 Z M11,15 L15,8 Q13,6 15,4 Q18,2 20,5 Q22,8 18,9 L14,15 Z", "", "M7,18 H17 M15,6 L17,5", "#D19463"),
        ["lore-merchant"] = new("M2,9L5,3H19L22,9V12H20V21H4V12H2Z", "M6,12V17H18V12 M4,18H20", "M3,9H21 M8,4L7,10 M12,4V10 M16,4L17,10", "#C88C57"),
        ["lore-person"] = new("M12,2 C14.8,2 16.7,4.2 16.7,7 C16.7,9.7 14.8,11.8 12,11.8 C9.2,11.8 7.3,9.7 7.3,7 C7.3,4.2 9.2,2 12,2 Z M4,21 V18 Q4,13 12,13 Q20,13 20,18 V21 Z", "", "M7,18 Q12,15 17,18", "#D5A466"),
        ["lore-fountain"] = new("M3,13 Q12,9 21,13 L19,18 Q12,21 5,18 Z M9,19 H15 L17,22 H7 Z", "", "M6,13 Q12,16 18,13 M12,12 V3 M7,10 Q7,5 12,5 Q17,5 17,10", "#79B8D5"),
        ["lever-neutral"] = new("M4,18 L7,15 H17 L20,18 V21 H4 Z M10.5,15 V8 A3.2,3.2 0 1 1 13.5,8 V15 Z", "", "M7,18 H17 M11,5 H13", "#D19463"),
    };

    private static readonly Dictionary<int, Dictionary<string, ImageSource>> Images = Finishes.ToDictionary(
        material => material.Key, material =>
        {
            int baseShape = material.Key==7 ? 3 : material.Key==8 ? 1 : material.Key==9 ? 0 : material.Key==11 ? 5 : material.Key==12 ? 0 : material.Key;
            var silhouettes = ToolSilhouettes(baseShape);
            var unframed = material.Value with { Plate = null, Rim = null, Relief = material.Key != 5 };
            var toolFinish = unframed with { Mix = material.Key == 3 ? .32 : .15 };
            var relief = unframed.Relief ? ReliefGlyphs() : null;
            ImageSource RenderMapArt(string key,Sprite variant) =>

                material.Key == 7 ? BuildSilverVaultIcon(key,variant) :
                material.Key == 8 ? BuildQuillIcon(key,variant) :
                material.Key == 9 ? BuildEmbossedInkIcon(key,variant) :
                material.Key == 11 ? BuildChalkIcon(key,variant,unframed) :
                material.Key == 12 ? BuildChalkIcon(key,variant,unframed,"obsidian") :
                key == "keyhole" && unframed.Relief ? BuildKeyholeArt(material.Key,unframed) :
                ReferenceMapAssets.Symbol(key,material.Key) is { } original ? original :
                material.Key == 6 && BuildSandstoneIcon(key) is { } sandstone ? sandstone :
                relief?.GetValueOrDefault(key) is { } engraving
                    ? BuildReliefArt(engraving,variant,unframed) : Build(variant,unframed);
            var images = Shapes.ToDictionary(shape => shape.Key, shape =>
            {
                if (shape.Key is [>= '0' and <= '7'])
                    {
                    var tool=silhouettes?[shape.Key[0] - '0'] ?? shape.Value;
                    return material.Key switch
                    {
                        7 => BuildSilverVaultIcon(shape.Key,tool),
                        8 => BuildQuillIcon(shape.Key,tool),
                        9 => BuildEmbossedInkIcon(shape.Key,tool),
                        11 => BuildChalkIcon(shape.Key,tool,toolFinish),
                        12 => BuildChalkIcon(shape.Key,tool,toolFinish,"obsidian"),
                        _ => Build(tool,toolFinish)
                    };
                }
                var art = MapSilhouette(baseShape, shape.Key) ?? shape.Value;
                return RenderMapArt(shape.Key,PlaceSilhouette(material.Key,shape.Key,art));
            });
            images.Add("switch", BuildWallPlaque(material.Key, unframed));
            foreach (var (key, icon) in BuildExtraMapIcons(Array.IndexOf(LegacyPresets, baseShape), RenderMapArt))
                images.Add(key, icon);
            return images;
        });

    internal const int BrassNotes = 10;
    internal static readonly int[] ToolPresets = [.. LegacyPresets, BrassNotes];

    internal static ImageSource Tool(int id, int preset = 5) =>
        preset == BrassNotes && id is >= 0 and < 8 ? ReferenceMapAssets.Original($"brass-note-{id}") :
            ThemeArtwork.Tool(preset, id) ?? LegacyObject(id.ToString(System.Globalization.CultureInfo.InvariantCulture), preset);

    internal static ImageSource Object(string key, int preset = 5) =>
        (key switch
        {
            "stairs-down" => ThemeArtwork.StairsDown(preset),
            "lever-neutral" => ThemeArtwork.LeverNeutral(preset),
            _ => ThemeArtwork.Map(preset, key)
        }) ?? LegacyObject(key, preset);

    internal static ImageSource LegacyObject(string key, int preset) =>
        (Images.GetValueOrDefault(preset == ChiseledBronze ? 11 : preset) ?? Images[5])[key];

    private static ImageSource BuildChalkIcon(string key,Sprite variant,Finish finish,string material="chalk")
    {
        string? source=key switch { "door"=>"door","chest"=>"chest","plate"=>"plate","stairs-down"=>"stairs",_=>null };
        if(source!=null)
        {
            var sprite=ReferenceMapAssets.Original(material+"-"+source);
            if(material!="obsidian" || source!="stairs") return sprite;
            var stairs=new DrawingGroup();
            using(var dc=stairs.Open())
            {
                dc.DrawGeometry(Brushes.Transparent,null,Frame);
                // The deep source stairwell occupies two squares in the artwork.
                // Reframe its width for the single-tile mapper symbol.
                dc.DrawImage(sprite,new Rect(-3,0,30,19));
                dc.DrawGeometry(Paint(Color.FromRgb(117,174,157)),Pen(finish.Edge,.7),
                    FrozenGeometry("M9,18 H15 V20 H17 L12,24 7,20 H9 Z"));
            }
            stairs.Freeze();
            var normalized=new DrawingImage(stairs);
            normalized.Freeze();
            return normalized;
        }
        var original=Build(variant,finish);
        var drawing=new DrawingGroup();
        using(var dc=drawing.Open())
        {
            dc.DrawGeometry(Brushes.Transparent,null,Frame);
            dc.DrawImage(original,material=="obsidian" ? new Rect(.7,1.9,22.6,20.2) : new Rect(1.7,.8,20.6,22.4));
        }
        drawing.Freeze();
        var image=new DrawingImage(drawing);
        image.Freeze();
        return image;
    }

    private static ImageSource Build(Sprite sprite, Finish finish)
    {
        var group = new DrawingGroup();
        using (var d = group.Open())
        {
            d.DrawGeometry(Brushes.Transparent, null, Frame);
            bool framed = false;
            if (finish.Plate is { } plate && finish.Rim is { } rim)
            {
                d.DrawGeometry(finish.Edge, Pen(rim, 1.15), plate);
                d.PushTransform(new ScaleTransform(.80, .80, 12, 12));
                framed = true;
            }
            var original = (Color)ColorConverter.ConvertFromString(sprite.Color);
            byte Mix(byte a, byte b) => (byte)Math.Round(a + (b - a) * finish.Mix);
            Brush face = Paint(Color.FromRgb(Mix(original.R, finish.Tint.R), Mix(original.G, finish.Tint.G), Mix(original.B, finish.Tint.B)));
            var outline = Geometry.Parse(sprite.Outline);
            if (finish.Relief && face is SolidColorBrush material)
            {
                Color tone = material.Color;
                Color Shift(int delta) => Color.FromRgb((byte)Math.Clamp(tone.R+delta,0,255),
                    (byte)Math.Clamp(tone.G+delta,0,255),(byte)Math.Clamp(tone.B+delta,0,255));
                var bevel = new LinearGradientBrush
                {
                    StartPoint = new Point(.12,0), EndPoint = new Point(.85,1),
                    GradientStops = [new(Shift(43),0),new(Shift(13),.32),new(Shift(-9),.61),new(Shift(-63),1)]
                };
                face = bevel;
                d.PushTransform(new TranslateTransform(.68,1.15));
                d.DrawGeometry(finish.Edge,null,outline);
                d.Pop();
            }
            d.DrawGeometry(face, Pen(finish.Edge, finish.Relief ? 1.65 : 2.45), outline);
            if (sprite.Fill.Length > 0)
                d.DrawGeometry(finish.Edge, null, Geometry.Parse(sprite.Fill));
            if (sprite.Detail.Length > 0)
            {
                var details = Geometry.Parse(sprite.Detail);
                d.DrawGeometry(null, Pen(finish.Edge, 2.7), details);
                d.DrawGeometry(null, Pen(finish.Shine, 1.4), details);
            }
            if (framed) d.Pop();
        }
        group.Freeze();
        var image = new DrawingImage(group);
        image.Freeze();
        return image;
    }

    private static Pen Pen(Brush brush, double width)
    {
        var pen = new Pen(brush, width) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        pen.Freeze();
        return pen;
    }

    private static Finish Material(string edge, string shine, string tint, double mix, string? plate = null, string? rim = null) =>
        new(Paint(edge), Paint(shine), (Color)ColorConverter.ConvertFromString(tint), mix,
            plate == null ? null : FrozenGeometry(plate), rim == null ? null : Paint(rim));

    private static Geometry FrozenGeometry(string data)
    {
        var geometry = Geometry.Parse(data);
        geometry.Freeze();
        return geometry;
    }

    private static Brush Paint(string hex) => Paint((Color)ColorConverter.ConvertFromString(hex));

    private static Brush Paint(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }
}
