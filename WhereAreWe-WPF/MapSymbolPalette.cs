#nullable enable
namespace WhereAreWe.Wpf;
internal static class MapSymbolPalette
{
    internal const int FollowDefault = -2;
    internal const int Classic = -1;
    internal static int Choice(string key, IReadOnlyDictionary<string,int>? choices, IReadOnlyCollection<int> styles)
    {
        if (choices == null || !choices.TryGetValue(key, out int value))
            return FollowDefault;

        if (value == Classic)
            return Classic;

        foreach (int style in styles)
        {
            if (style == value)
                return value;
        }

        return FollowDefault;
    }

    internal static int? Resolve(string key, IReadOnlyDictionary<string,int>? choices, IReadOnlyCollection<int> styles, int? defaultStyle)
    {
        int choice = Choice(key, choices, styles);

        if (choice == FollowDefault)
            return defaultStyle;

        if (choice == Classic)
            return null;

        return choice;
    }

    internal static void Select(Dictionary<string,int> choices, string key, int style, IReadOnlyCollection<int> styles)
    {
        if (style == FollowDefault)
        {
            choices.Remove(key);
            return;
        }

        if (style == Classic)
        {
            choices[key] = Classic;
            return;
        }

        foreach (int validStyle in styles)
        {
            if (validStyle == style)
            {
                choices[key] = style;
                return;
            }
        }

        // Ignore invalid commands
    }
}
