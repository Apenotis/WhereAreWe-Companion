#nullable enable
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    // Five authored silhouettes per object. Selector order matches Presets.
    private static Dictionary<string, Sprite[]> ExtraMapIcons() => new()
    {
        ["door-open"] =
        [
            new("M3,22 V10 L12,2 L21,10 V22 H17 V11 L12,6 L7,11 V22 Z", "", "M8,20 L13,15 L8,10", "#8BD4AB"),
            new("M3,22 V7 L12,3 L21,7 V22 H17 V9 L12,7 L7,9 V22 Z", "", "M8,19 H16 M13,16 L16,19 L13,22", "#8BD4AB"),
            new("M2,22 L4,5 L12,2 L20,5 L22,22 H17 L16,8 L12,6 L8,8 L7,22 Z", "", "M10,16 H15", "#8BD4AB"),
            new("M4,22 V8 Q4,3 12,3 Q20,3 20,8 V22 H16 V8 Q16,7 12,7 Q8,7 8,8 V22 Z", "", "M9,15 H15", "#8BD4AB"),
            new("M2,22 L3,11 L8,4 L15,2 L20,7 L22,22 H17 L17,13 L14,7 L9,10 L7,22 Z", "", "M9,18 L15,14", "#8BD4AB"),
        ],
        ["keyhole"] =
        [
            new("M12,2 L21,7 V17 L12,22 L3,17 V7 Z", "", "M12,7 V10 M12,10 L10,16 H14 Z", "#DEB26A"),
            new("M5,5 Q12,1 19,5 L20,18 Q12,23 4,18 Z", "", "M12,8 V11 M12,11 L10,16 H14 Z", "#DEB26A"),
            new("M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 Z", "", "M12,7 V10 M12,10 L10,16 H14 Z", "#DEB26A"),
            new("M6,3 H18 L21,6 V18 L18,21 H6 L3,18 V6 Z", "", "M12,7 V10 M12,10 L10,16 H14 Z", "#DEB26A"),
            new("M3,10 L8,3 L18,3 L22,11 L18,21 L7,21 Z", "", "M12,7 V10 M12,10 L10,16 H14 Z", "#DEB26A"),
        ],
        ["niche"] =
        [
            new("M3,21 V9 L12,3 L21,9 V21 Z", "", "M7,17 V11 L12,8 L17,11 V17", "#D6BA95"),
            new("M3,19 V7 Q12,2 21,7 V19 Q12,22 3,19 Z", "", "M7,16 V9 Q12,7 17,9 V16 M6,17 H18", "#D6BA95"),
            new("M4,21 V8 L8,3 H16 L20,8 V21 Z", "", "M8,17 V9 L11,7 H13 L16,9 V17", "#D6BA95"),
            new("M3,5 H21 V21 H3 Z", "", "M7,17 V9 H17 V17 M6,18 H18", "#D6BA95"),
            new("M2,20 L3,11 L8,4 L16,3 L22,10 V20 Z", "", "M7,17 L8,11 L14,7 L17,11 V17", "#D6BA95"),
        ],
        ["inscription"] =
        [
            new("M4,3 H20 V20 H4 Z", "", "M8,7 L15,7 M8,11 H17 M8,15 H14", "#A8CED7"),
            new("M3,4 Q9,1 13,4 H21 L19,19 H3 L5,13 Z", "", "M8,7 H16 M8,11 H15 M7,15 H13", "#A8CED7"),
            new("M2,12 L12,2 L22,12 L12,22 Z", "", "M8,12 H16 M10,9 H14 M10,15 H14", "#A8CED7"),
            new("M4,5 L8,3 H19 L21,7 V20 H3 Z", "", "M7,8 H17 M7,12 H15 M7,16 H13", "#A8CED7"),
            new("M2,9 L8,3 L18,2 L22,8 L19,21 H6 Z", "", "M7,9 L16,7 M7,13 L15,11 M8,17 L14,15", "#A8CED7"),
        ],
        ["grate"] =
        [
            new("M6,2 H18 L22,6 V18 L18,22 H6 L2,18 V6 Z", "", "M7,7 V17 M12,6 V18 M17,7 V17", "#A9BED4"),
            new("M4,5 H20 V19 H4 Z", "", "M6,9 H18 M6,13 H18 M6,17 H18", "#A9BED4"),
            new("M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 Z", "", "M8,7 V17 M12,6 V18 M16,7 V17", "#A9BED4"),
            new("M3,8 L12,3 L21,8 V18 L12,22 L3,18 Z", "", "M7,9 V16 M12,7 V19 M17,9 V16", "#A9BED4"),
            new("M3,10 L6,5 L16,3 L22,8 V17 L17,21 L6,20 L2,15 Z", "", "M7,10 L8,17 M11,8 L12,17 M16,7 L17,16", "#A9BED4"),
        ],
        ["stoneportal"] =
        [
            new("M2,21 V10 L12,2 L22,10 V21 H17 V12 L12,8 L7,12 V21 Z", "", "M9,16 L12,13 L15,16", "#9FC6E5"),
            new("M3,21 V10 Q3,2 12,2 Q21,2 21,10 V21 H17 V10 Q17,7 12,7 Q7,7 7,10 V21 Z", "", "M11,11 L14,14 L10,17", "#9FC6E5"),
            new("M3,21 L4,8 L9,3 H15 L20,8 L21,21 H17 L16,10 L13,7 H11 L8,10 L7,21 Z", "", "M12,11 V18", "#9FC6E5"),
            new("M2,21 V7 L7,3 H17 L22,7 V21 H18 V8 L15,6 H9 L6,8 V21 Z", "", "M8,15 H16 M12,11 V19", "#9FC6E5"),
            new("M2,21 L4,11 L8,4 L16,2 L21,8 L22,21 H18 L17,11 L14,7 L10,8 L7,14 V21 Z", "", "M9,17 L13,12 L15,17", "#9FC6E5"),
        ],
        ["plate"] =
        [
            new("M2,12 L12,4 L22,12 L12,20 Z", "", "M7,12 L12,8 L17,12 L12,16 Z", "#B5BA97"),
            new("M5,6 H19 L22,17 H2 Z", "", "M6,13 H18 M8,10 H16", "#B5BA97"),
            new("M5,4 H19 L22,7 V17 L19,20 H5 L2,17 V7 Z", "", "M8,8 H16 V16 H8 Z M12,10 V14", "#B5BA97"),
            new("M3,7 H21 V18 H3 Z", "", "M6,10 H18 V15 H6 Z", "#B5BA97"),
            new("M2,12 L7,6 L15,5 L22,11 L20,17 L11,20 L4,17 Z", "", "M7,12 L12,9 L17,12 L12,16 Z", "#B5BA97"),
        ],
        ["teleporter"] =
        [
            new("M12,1 L23,12 L12,23 L1,12 Z", "", "M7,12 H17 M12,7 V17", "#9ED5E9"),
            new("M3,9 Q10,1 19,5 L22,10 L18,18 Q9,23 3,16 Z", "", "M8,12 Q12,8 16,11 Q14,15 11,15", "#9ED5E9"),
            new("M12,2 A10,10 0 1 1 12,22 A10,10 0 1 1 12,2 Z", "", "M6,12 H18 M12,6 V18 M8,8 L16,16", "#9ED5E9"),
            new("M5,3 H19 L22,6 V18 L19,21 H5 L2,18 V6 Z", "", "M5,12 H19 M12,6 V18", "#9ED5E9"),
            new("M2,9 L8,3 L17,2 L22,9 L21,16 L15,22 L5,20 Z", "", "M7,15 L10,7 L13,14 L17,8", "#9ED5E9"),
        ],
        ["chest"] =
        [
            new("M3,8 L8,4 H17 L21,8 V20 H3 Z", "", "M4,13 H20 M12,13 V17", "#E9B978"),
            new("M3,13 Q3,4 12,4 Q21,4 21,13 V20 H3 Z", "", "M4,13 H20 M12,13 V17", "#E9B978"),
            new("M2,10 L6,5 H18 L22,10 V19 H2 Z", "", "M4,12 H20 M8,12 V18 M16,12 V18 M11,12 H13", "#E9B978"),
            new("M2,8 H22 V20 H2 Z", "", "M4,12 H20 M10,12 V16 H14 V12", "#E9B978"),
            new("M3,10 L8,5 L16,4 L21,8 L22,19 L17,21 H4 Z", "", "M4,13 L19,11 M11,12 V17", "#E9B978"),
        ],
        ["crystal"] =
        [
            new("M12,2 L21,11 L12,22 L3,11 Z", "", "M12,6 V18 M7,11 H17", "#A3DCEB"),
            new("M6,13 L10,3 L17,6 L20,14 L14,22 L7,19 Z", "", "M10,6 L13,16 L18,13", "#A3DCEB"),
            new("M12,1 L20,6 L22,13 L12,23 L2,13 L4,6 Z", "", "M12,4 L8,12 L12,19 L16,12 Z", "#A3DCEB"),
            new("M6,20 L3,11 L7,4 L16,3 L21,9 L18,20 Z", "", "M7,7 L10,17 M13,5 L17,12", "#A3DCEB"),
            new("M2,20 L5,8 L9,14 L13,2 L18,12 L21,7 L22,20 Z", "", "M9,19 L13,8 L16,17", "#A3DCEB"),
        ],
        ["forcewall"] =
        [
            new("M2,8 L7,4 H17 L22,8 V17 L17,21 H7 L2,17 Z", "", "M6,9 L9,15 L12,8 L15,15 L18,9", "#A9CFEC"),
            new("M3,7 Q12,3 21,7 V17 Q12,22 3,17 Z", "", "M6,10 Q9,5 12,12 Q15,19 18,14", "#D7BADF"),
            new("M12,2 L22,12 L12,22 L2,12 Z", "", "M7,12 H17 M9,8 L15,16", "#C2D8ED"),
            new("M2,6 H22 V18 H2 Z", "", "M6,9 L9,15 L12,9 L15,15 L18,9", "#9FCED9"),
            new("M2,14 L6,5 L12,7 L17,3 L22,9 L20,18 L12,21 L5,18 Z", "", "M6,13 L9,8 L12,16 L17,10", "#B6AFD6"),
        ],
        ["stairs"] =
        [
            new("M3,20 V16 H8 V12 H13 V8 H18 V4 H22 V20 Z", "", "M7,17 H17 M12,13 H17 M17,9 H19", "#B8DC92"),
            new("M2,20 L5,15 H9 L11,11 H15 L17,6 L22,3 V20 Z", "", "M6,17 H18 M11,13 H18 M16,9 H18", "#B8DC92"),
            new("M2,12 L12,2 L22,12 L12,22 Z", "", "M6,15 H10 V12 H14 V9 H18", "#B8DC92"),
            new("M3,4 H21 V20 H3 Z", "", "M6,16 H10 V12 H14 V8 H18", "#B8DC92"),
            new("M2,21 L4,15 L9,15 L11,11 L16,10 L18,4 L22,3 V21 Z", "", "M7,18 H17 M12,13 H18 M17,8 H20", "#B8DC92"),
        ],
    };

    private static IEnumerable<KeyValuePair<string, ImageSource>> BuildExtraMapIcons(int index, Func<string,Sprite,ImageSource> render)
    {
        foreach (var (key, sprites) in ExtraMapIcons())
        {
            var sprite = sprites[index];
            if (key == "stairs")
            {
                yield return new("stairs-up", render("stairs-up",sprite with { Detail = sprite.Detail + " M15,7 L18,4 L21,7" }));
                yield return new("stairs-down", render("stairs-down",sprite with { Detail = sprite.Detail + " M15,5 L18,8 L21,5" }));
            }
            else
                yield return new(key, render(key,sprite));
        }
    }
}
