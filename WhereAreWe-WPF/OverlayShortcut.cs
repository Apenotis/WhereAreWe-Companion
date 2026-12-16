#nullable enable
using System.Windows.Input;

namespace WhereAreWe.Wpf;

internal readonly record struct OverlayShortcut(Key Key, ModifierKeys Modifiers)
{
    internal static readonly OverlayShortcut Default = new(Key.O, ModifierKeys.Control | ModifierKeys.Alt);

    internal static bool TryCreate(Key key, ModifierKeys modifiers, out OverlayShortcut shortcut)
    {
        shortcut = default;
        const ModifierKeys allowed = ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Shift;
        if ((modifiers & ~allowed) != 0 || !Enum.IsDefined(key)) return false;
        // Don't consume ordinary typing, movement, or Enter/Escape in the game.
        bool single = key is >= Key.F1 and <= Key.F24 and not Key.F12 or Key.Insert or Key.Pause ||
            key == Key.Tab && modifiers == ModifierKeys.None;
        bool chord = (modifiers & (ModifierKeys.Alt | ModifierKeys.Control)) != 0 &&
            key is (>= Key.A and <= Key.Z) or (>= Key.D0 and <= Key.D9) or (>= Key.NumPad0 and <= Key.Divide);
        if (!single && !chord) return false;
        if ((modifiers == ModifierKeys.Alt && key == Key.F4) ||
            (key == Key.M && modifiers == (ModifierKeys.Control | ModifierKeys.Alt)))
            return false; // Windows / existing Companion window shortcut
        shortcut = new(key, modifiers);
        return true;
    }

    internal uint VirtualKey => (uint)KeyInterop.VirtualKeyFromKey(Key);
    internal uint NativeModifiers => 0x4000u |
        (Modifiers.HasFlag(ModifierKeys.Alt) ? 1u : 0u) |
        (Modifiers.HasFlag(ModifierKeys.Control) ? 2u : 0u) |
        (Modifiers.HasFlag(ModifierKeys.Shift) ? 4u : 0u);

    internal string Label(bool english)
    {
        string key = Key is >= Key.D0 and <= Key.D9 ? (Key - Key.D0).ToString() :
            Key == Key.Insert ? (english ? "Insert" : "Einfg") :
            Key is >= Key.NumPad0 and <= Key.NumPad9 ? $"Num{Key - Key.NumPad0}" :
            Key.ToString();
        return (Modifiers.HasFlag(ModifierKeys.Control) ? english ? "Ctrl+" : "Strg+" : "") +
            (Modifiers.HasFlag(ModifierKeys.Alt) ? "Alt+" : "") +
            (Modifiers.HasFlag(ModifierKeys.Shift) ? english ? "Shift+" : "Umschalt+" : "") + key;
    }
}
