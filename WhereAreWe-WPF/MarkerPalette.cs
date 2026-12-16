#nullable enable
namespace WhereAreWe.Wpf;

internal static class MarkerPalette
{
    internal const int FollowMap = -2;
    internal const int Classic = -1;

    private static bool IsFixedStyle(int style) => style == Classic || DungeonSprites.ToolPresets.Contains(style);

    internal static int? ChoiceFor(int id, IReadOnlyDictionary<int, int?>? selections)
    {
        if (selections == null || !selections.TryGetValue(id, out var stored))
            return FollowMap;
        if (stored is null)
            return null;
        return IsFixedStyle(stored.Value) ? stored : FollowMap;
    }

    internal static int? ResolvedStyle(int id, IReadOnlyDictionary<int, int?>? selections, bool themed, int mapStyle)
    {
        var choice = ChoiceFor(id, selections);
        return choice != FollowMap ? choice : !themed ? Classic : AutomaticStyleForTheme(mapStyle);
    }

    internal static int AutomaticStyleForTheme(int mapStyle) =>
        mapStyle == DungeonSprites.ChiseledBronze ? DungeonSprites.BrassNotes : mapStyle;

    internal static void Toggle(Dictionary<int, int?> selections, int id, int choice)
    {
        if (choice != FollowMap && !IsFixedStyle(choice))
            return;
        if (ChoiceFor(id, selections) == choice)
            selections[id] = null;
        else if (choice == FollowMap)
            selections.Remove(id);
        else
            selections[id] = choice;
    }
}
