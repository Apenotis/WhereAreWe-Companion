#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private readonly Mm3TransitionGuard mm3TransitionGuard = new();
}

internal sealed class Mm3TransitionGuard
{
    private (int Level, int Block)? pending;
    private long firstMs;
    private long stableMs;
    private bool departurePending;

    internal void Reset() => pending = null;

    internal bool Hold(DungeonPosition previous, DungeonPosition next, long now)
    {
        if (previous.Level == next.Level)
        {
            Reset();
            return false;
        }
        // The DOS engine changes the area before the arrival coordinates.
        // Confirm a new pose before publishing it or recording a visited square.
        var key = (next.Level, next.Block);
        // A transition may leave the exact departure coordinates visible
        // during the original game's confirmation and fade animation.
        bool stillDeparture = Local(previous) == Local(next);
        if (pending?.Level != key.Level || (departurePending && !stillDeparture)) firstMs = now;
        if (pending != key)
        {
            pending = key;
            stableMs = now;
        }
        departurePending = stillDeparture;
        if (stillDeparture ? now - stableMs < 3200 :
            now - stableMs < 500 && now - firstMs < 1200)
            return true;
        Reset();
        return false;
    }
    private static (int X, int Y) Local(DungeonPosition position)
    {
        if (position.Level == Mm3DosMap.Overworld)
            return (position.Block % XeenSession.SurfaceWidth % 16, 15 - position.Block / XeenSession.SurfaceWidth % 16);
        int height = position.Level is >= 11 and <= 23 ? 32 : 16;
        return (position.Block % 32, height - 1 - position.Block / 32);
    }
}
