namespace WhereAreWe.Wpf;

internal static class ReferenceTexture
{
    internal static int Grain(int x, int y, int style)
    {
        x &= 127;
        y &= 127;
        uint hash = unchecked((uint)x * 1103515245u + (uint)y * 12345u + (uint)style * 1926205535u);
        hash ^= hash >> 16;
        hash = unchecked(hash * 0x7FEB352Du);
        hash ^= hash >> 15;
        int noise = (int)(hash % 23) - 11;
        double u = x * Math.PI / 64;
        double v = y * Math.PI / 64;
        int diamond = Math.Abs((x & 31) - 16) + Math.Abs((y & 31) - 16);
        return style switch
        {
            0 => noise / 4 + (diamond is >= 13 and <= 15 ? 7 : 0),
            1 => noise + (int)(8 * Math.Sin(2 * u + v) + 10 * Math.Cos(u - 3 * v)
                + 6 * Math.Sin(5 * u - 4 * v)),
            2 => noise / 5,
            3 => noise + ((hash & 31) < 3 ? -18 : 0),
            _ => 0
        };
    }
}
