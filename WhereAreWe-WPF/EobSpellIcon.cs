#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace WhereAreWe.Wpf;

// Original Mapper illustrations, not extracted game artwork. A motif describes
// the spell's main purpose and is shared across languages and game editions.
internal static class EobSpellIcon
{
    internal enum Motif { Fire, Frost, Shock, Venom, Heal, Ward, Control, Sight, Veil, Time, Cleanse, Support, Strike, Death }

    internal static Motif For(EobSpellLibraryData.Spell spell) => spell.EnglishName switch
    {
        "Burning Hands" or "Fireball" or "Flame Arrow" or "Meteor Swarm" or "Flame Blade" or "Flame Strike" or "Sol's Searing Orb" or "Fire Storm" => Motif.Fire,
        "Ice Storm" or "Cone of Cold" => Motif.Frost,
        "Shocking Grasp" or "Lightning Bolt" => Motif.Shock,
        "Melf's Acid Arrow" or "Acid Storm" or "Poison" => Motif.Venom,
        "Lay on Hands" or "Cure Light Wounds" or "Cure Serious Wounds" or "Cure Critical Wounds" or "Raise Dead" or "Heal" or "Resurrection" or "Stone to Flesh" => Motif.Heal,
        "Armor" or "Shield" or "Protection from Paralysis" or "Stoneskin" or "Wall of Force" or "Protection from Evil" or "Resist Cold" or "Resist Fire" or "Magical Vestment" or "Negative Plane Protection" or "Protection from Fire" or "Protection from Evil, 10' Radius" => Motif.Ward,
        "Hold Person" or "Hold Undead" or "Turn Undead" or "Fear" or "Hold Monster" or "Flesh to Stone" or "Power Word, Stun" or "Slow" => Motif.Control,
        "Detect Magic" or "Detect Invisibility" or "Improved Identify" or "True Seeing" => Motif.Sight,
        "Blur" or "Invisibility" or "Invisibility, 10' Radius" or "Improved Invisibility" => Motif.Veil,
        "Haste" or "Time Stop" => Motif.Time,
        "Dispel Magic" or "Remove Curse" or "Slow Poison" or "Remove Paralysis" or "Free Action" or "Neutralize Poison" => Motif.Cleanse,
        "Bless" or "Aid" or "Create Food & Water" or "Prayer" or "Blessed Warmth" or "Heroes' Feast" or "Water Breathing" => Motif.Support,
        "Magic Missile" or "Mordenkainen's Sword" or "Bigby's Clenched Fist" or "Spiritual Hammer" or "Cause Light Wounds" or "Cause Serious Wounds" or "Cause Critical Wounds" or "Harm" => Motif.Strike,
        "Vampiric Touch" or "Death Spell" or "Disintegrate" or "Finger of Death" or "Abi-Dalzim's Horrid Wilting" or "Energy Drain" or "Power Word, Kill" or "Slay Living" => Motif.Death,
        _ => throw new ArgumentOutOfRangeException(nameof(spell), spell.EnglishName, "Spell has no icon motif.")
    };

    private sealed record Design(string German, string English, Brush Ink, Geometry Shape);
    private static Design Make(string german, string english, int rgb, string path)
    {
        var ink = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
        ink.Freeze();
        var shape = Geometry.Parse(path);
        shape.Freeze();
        return new(german, english, ink, shape);
    }

    private static readonly Design[] Designs =
    {
        Make("Feuer", "Fire", 0xFFA85D, "M12,1 C13,7 18,7 19,13 C21,20 16,23 12,23 C6,23 3,18 5,13 C6,10 8,9 8,5 C11,7 11,10 11,11 C14,8 13,5 12,1 Z M12,14 C9,17 8,20 12,22 C16,21 16,17 12,14 Z"),
        Make("Frost", "Frost", 0x9EE5F3, "M12,2 L12,22 M3,7 L21,17 M3,17 L21,7 M9,4 L12,7 15,4 M9,20 L12,17 15,20 M4,11 L8,10 7,6 M20,13 L16,14 17,18 M4,13 L8,14 7,18 M20,11 L16,10 17,6"),
        Make("Blitz", "Lightning", 0xFFE189, "M14,2 L5,13 11,13 9,22 20,10 14,10 Z"),
        Make("Säure und Gift", "Acid and poison", 0xB8DC78, "M12,2 C10,7 5,12 5,16 C5,20 8,22 12,22 C16,22 19,20 19,16 C19,12 14,7 12,2 Z M8,16 Q8,19 11,19"),
        Make("Heilung und Wiederbelebung", "Healing and revival", 0xFF9EAD, "M12,21 C8,17 2,14 2,8 C2,3 8,2 12,7 C16,2 22,3 22,8 C22,14 16,17 12,21 Z M12,8 L12,16 M8,12 L16,12"),
        Make("Schutz", "Protection", 0xAFC7FF, "M12,2 L21,5 20,13 Q18,19 12,22 Q6,19 4,13 L3,5 Z M8,12 L11,15 16,9"),
        Make("Gegner behindern", "Enemy control", 0xD4ACFA, "M8,10 L8,6 C8,1 16,1 16,6 L16,10 M5,10 L19,10 19,21 5,21 Z M12,14 L12,17"),
        Make("Erkennen und Enthüllen", "Detection and revelation", 0x8BE2CC, "M2,12 Q12,0 22,12 Q12,24 2,12 Z M15,12 A3,3 0 1 1 9,12 A3,3 0 1 1 15,12 Z"),
        Make("Tarnung und Täuschung", "Concealment and illusion", 0xA3B4D3, "M2,12 Q12,0 22,12 Q12,24 2,12 Z M4,21 L20,3 M12,8 Q16,8 16,12"),
        Make("Tempo und Zeit", "Speed and time", 0xF7D697, "M6,3 L18,3 M6,21 L18,21 M7,3 C7,8 8,9 12,12 C16,15 17,16 17,21 M17,3 C17,8 16,9 12,12 C8,15 7,16 7,21 M9,18 L15,18"),
        Make("Bannen und Entgiften", "Dispelling and cleansing", 0xA5E9A3, "M12,2 L14,9 21,12 14,15 12,22 10,15 3,12 10,9 Z M5,3 L5,7 M3,5 L7,5 M19,17 L19,21 M17,19 L21,19"),
        Make("Segen und Versorgung", "Blessings and provisions", 0xF6DA98, "M12,2 L12,6 M4,5 L7,8 M20,5 L17,8 M2,12 L22,12 Q20,18 15,19 L15,22 9,22 9,19 Q4,18 2,12 Z"),
        Make("Magischer Angriff", "Magic attack", 0xF5BD8D, "M3,21 L15,9 M8,22 L18,12 M11,8 L21,3 16,13 Z M3,14 L6,11"),
        Make("Lebensentzug und Tod", "Life drain and death", 0xE3A8C9, "M5,11 C5,1 19,1 19,11 Q19,16 16,16 L16,21 8,21 8,16 Q5,16 5,11 Z M8,11 L10,11 M14,11 L16,11 M11,17 L11,20 M13,17 L13,20"),
    };

    internal static Border Create(EobSpellLibraryData.Spell spell, bool english)
    {
        var design = Designs[(int)For(spell)];
        var art = new Canvas { Width = 24, Height = 24 };
        art.Children.Add(new Path { Data = design.Shape, Stroke = design.Ink, StrokeThickness = 1.65,
            StrokeStartLineCap = PenLineCap.Round, StrokeEndLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round });
        return new Border
        {
            Width = 34, Height = 34, Margin = new(0, 0, 10, 0), CornerRadius = new(6),
            Background = Brushes.Black, BorderBrush = design.Ink, BorderThickness = new(1),
            VerticalAlignment = VerticalAlignment.Top,
            Child = art, ToolTip = english ? design.English : design.German
        };
    }
}
