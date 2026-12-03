#nullable enable
namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    // Floor and wall glyphs share the same source with the legend. Lever heads
    // stay on the same side of the base; the wall renderer handles mirroring.
    private static Sprite? MapSilhouette(int preset, string key) => (preset, key) switch
    {
        (0, "button") => new("M12,2 L22,12 L12,22 L2,12 Z", "M8,12 L12,8 L16,12 L12,16 Z", "M5,12 L12,5 L19,12", "#D69A80"),
        (0, "door") => new("M3,22 V10 L12,2 L21,10 V22 Z", "M7,21 V11 L12,7 L17,11 V21 Z", "M10,13 V19 M14,13 V19", "#AFB395"),
        (0, "switch") => new("M3,4 H21 V20 H3 Z", "M6,8 H18 V16 H6 Z", "M9,12 H16 M14,10 V14", "#82C3AA"),
        (0, "pit") => new("F0 M12,2 L22,12 L12,22 L2,12 Z M7,12 L12,7 L17,12 L12,17 Z", "", "M5,12 L12,19 L19,12", "#9CABCA"),
        (0, "lever") => new("M3,21 L6,17 H11 L16,7 L14,4 L18,2 L22,5 L21,9 L18,9 L14,17 H18 L21,21 Z", "", "M7,20 H17 M18,4 L20,5", "#DDA16C"),
        (0, "lever-neutral") => new("M3,21 L6,16 H10 V9 L8,6 L12,2 L16,6 L14,9 V16 H18 L21,21 Z", "", "M7,19 H17 M11,6 H13", "#DDA16C"),
        (1, "button") => new("M4,10 Q4,4 9,5 Q12,1 16,5 Q21,4 20,10 Q24,14 19,17 Q19,22 14,21 Q10,24 7,20 Q2,20 3,15 Q0,12 4,10 Z", "M8,12 A4,4 0 1 0 16,12 A4,4 0 1 0 8,12 Z", "M11,11 H13", "#D58B67"),
        (1, "door") => new("M3,22 V6 L12,3 L21,6 V22 Z", "M6,21 V7 L12,6 L18,8 V21 Z", "M9,8 V19 M15,8 V19 M11,13 H15", "#D5AB76"),
        (1, "switch") => new("M3,6 L8,4 H20 L21,7 V19 H5 L3,17 Z", "M7,9 H17 V15 H7 Z", "M9,12 H14 M13,10 V14", "#9AB683"),
        (1, "pit") => new("M2,12 Q2,5 12,5 Q22,5 22,12 V15 Q22,21 12,21 Q2,21 2,15 Z", "M6,12 Q6,8 12,8 Q18,8 18,12 Q18,16 12,16 Q6,16 6,12 Z", "M4,16 Q12,21 20,16", "#B6A286"),
        (1, "lever") => new("M2,20 Q4,15 11,16 L16,8 Q13,6 15,3 Q18,0 21,3 Q24,6 21,9 L18,9 L15,16 Q20,16 22,20 V22 H2 Z", "", "M6,20 H18 M17,4 H19", "#D0A375"),
        (1, "lever-neutral") => new("M2,20 Q4,15 10,16 V9 Q7,8 7,5 Q7,2 12,2 Q17,2 17,5 Q17,8 14,9 V16 Q20,16 22,20 V22 H2 Z", "", "M6,20 H18 M10,5 H14", "#D0A375"),
        (3, "button") => new("M2,12 A10,10 0 1 0 22,12 A10,10 0 1 0 2,12 Z", "M6,12 A6,6 0 1 0 18,12 A6,6 0 1 0 6,12 Z", "M9,12 H15 M12,9 V15", "#D6C1C1"),
        (3, "door") => new("M2,22 L4,5 L12,2 L20,5 L22,22 Z", "M7,21 V10 L12,7 L17,10 V21 Z", "M12,9 V19 M9,13 H15", "#CFDBE5"),
        (3, "switch") => new("M12,2 L22,8 V16 L12,22 L2,16 V8 Z", "M6,9 H18 V15 H6 Z", "M9,12 H16 M15,10 V14", "#B9D2D1"),
        (3, "pit") => new("M2,7 L12,3 L22,7 V17 L12,22 L2,17 Z", "M6,8 L12,6 L18,8 L18,13 L12,16 L6,13 Z", "M3,16 L12,20 L21,16 M12,16 V20", "#BCC8DA"),
        (3, "lever") => new("M2,21 L4,18 L9,17 L15,8 L15,4 L18,2 L22,4 V8 L18,10 L14,17 L20,18 L22,21 Z", "", "M6,20 H18 M17,5 L19,7", "#D9D5BC"),
        (3, "lever-neutral") => new("M2,21 L4,18 L10,16 V9 L8,7 V4 L12,2 L16,4 V7 L14,9 V16 L20,18 L22,21 Z", "", "M6,20 H18 M11,5 L13,7", "#D9D5BC"),
        (6, "button") => new("M2,10 L7,3 L15,2 L22,8 L21,16 L16,22 L7,20 L3,16 Z", "M8,9 L14,7 L17,11 L14,17 L9,16 L7,13 Z", "M10,11 L13,10 L15,12", "#D6A579"),
        (6, "door") => new("M2,22 L3,11 L8,4 L15,2 L20,7 L22,15 V22 H17 L17,13 L14,7 L9,10 L7,16 V22 Z", "", "M5,14 L7,10 M17,7 L19,11", "#ADB296"),
        (6, "switch") => new("M2,10 L6,4 L15,2 L21,6 L22,17 L17,22 L6,20 L2,16 Z", "M6,9 L14,7 L18,10 L17,15 L8,16 Z", "M8,13 L15,10", "#A8BA8C"),
        (6, "pit") => new("M2,9 L8,4 L16,2 L22,8 L22,14 L18,21 L10,22 L3,17 Z", "M6,11 L11,7 L16,6 L18,10 L17,16 L12,18 L8,16 Z", "M3,10 L7,8 M17,19 L19,15", "#ADABB4"),
        (6, "lever") => new("M2,22 L5,17 L10,16 L15,8 L14,4 L17,2 L22,4 L21,8 L18,10 L14,17 L19,17 L22,22 Z", "", "M5,20 L10,18 L18,20 M17,5 H20", "#D2B184"),
        (6, "lever-neutral") => new("M2,22 L5,17 L10,16 V9 L8,6 L10,2 L15,3 L17,7 L14,9 V16 L19,17 L22,22 Z", "", "M5,20 L10,18 L18,20 M11,5 L14,6", "#D2B184"),
        _ => null
    };
}
