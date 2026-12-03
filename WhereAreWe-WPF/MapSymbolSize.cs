namespace WhereAreWe.Wpf;

internal static class MapSymbolSize
{
    internal const int Minimum = 50;
    internal const int Maximum = 400;
    internal const int Default = 100;
    internal const int Step = 5;

    internal static int Normalize(int percent)
    {
        int clamped = Math.Clamp(percent, Minimum, Maximum);
        return Minimum + (clamped - Minimum + Step / 2) / Step * Step;
    }

    internal static double Factor(int percent) => Normalize(percent) / 100.0;
}
