#nullable enable
using System.Buffers.Binary;

namespace WhereAreWe.Wpf;

// The two stock GOG MM III layouts have independently observed overlay states.
// The guest's list formatter supplies the selected label and the exact displayed cost.
internal static class TerraSpellContext
{
    internal static int OverlayOffset(bool german) => german ? -36544 : -25833;
    internal const int OverlaySize = 2865;
    internal static int NamesOffset(bool german) => german ? -5717 : 4957;
    internal const int NamesSize = 1100;
    internal record Selection(string Character, TerraReference.Spell Spell, int Cost, int Gems, int Available);
    private static readonly string[] Ids = (
        "Light Awaken FirstAid FlyingFist DetectMagic ElementalArrow Revitalize CureWounds Sparks EnergyBlast Sleep Pain CreateRope ToxicCloud SuppressPoison ProtFromElements TurnUndead Jump AcidStream SuppressDisease Silence Blessed Levitate WizardEye IdentifyMonster HolyBonus PowerCure NaturesCure LightningBolt Immobilize Heroism WalkOnWater FrostBite LloydsBeacon PowerShield CurePoison Fireball DetectMonster AcidSpray ColdRay CureDisease NaturesGate TimeDistortion FeebleMind DeadlySwarm Teleport FingerOfDeath CureParalysis Paralyze DragonBreath SuperShelter FieryFlail CreateFood TownPortal StoneToFlesh RechargeItem FantasticFreeze Duplication Disintegrate RaiseDead HalfForMe Etherealize DancingSword PrismaticLight MoonRay MassDistortion EnchantItem Incinerate ElementalStorm HolyWord Resurrect MegaVolts Inferno SunRay Implosion StarBurst DivineIntervention").Split(' ');

    internal static bool IsList(ReadOnlySpan<byte> overlay, bool german) =>
        overlay.Length >= OverlaySize && Word(overlay) == (german ? 0x2bf3 : 0x2c77) &&
        Word(overlay[12..]) == (german ? 0x198d : 0x1a18) &&
        overlay[2863] == 1 && overlay[2864] == 1;

    internal static Selection? Read(ReadOnlySpan<byte> snapshot, ReadOnlySpan<byte> overlay, ReadOnlySpan<byte> names, bool german)
    {
        int shift = german ? Mm3DosMap.GermanShift : 0;
        if (overlay.Length < OverlaySize || snapshot.Length < 31045 - shift ||
            !snapshot.StartsWith(german ? Mm3DosMap.GermanSignature : Mm3DosMap.Signature)) return null;
        ushort controls = Word(snapshot[(27143 - shift)..]);
        // Both stock combat lists install two controls rather than one.
        bool list = (controls is 1 or 2) && IsList(overlay, german);
        bool ready = controls == 3 && Word(overlay) == (german ? 0x2bea : 0x2c72) &&
            Word(overlay[12..]) == (german ? 0x19c4 : 0x1a4f) &&
            overlay[2863] == 0 && overlay[2864] == 0;
        if (!list && !ready) return null;
        int slot = overlay[2862];
        var party = TerraPartySpells.Read(snapshot, german);
        if (party == null || slot >= party.Length || party[slot].School == null) return null;
        var member = party[slot];
        int id = ready ? snapshot[TerraPartySpells.PartyOffset - shift + slot * 303 + 123] : -1;
        int nativePoints = -1, nativeGems = -1;
        if (list)
        {
            var text = snapshot.Slice(30525 - shift, 520);
            if (!text.StartsWith("\r\x02\x03l\v015"u8)) return null;
            int end = text.IndexOf((byte)1);
            if (end < 0) return null;
            text = text[..end];
            ReadOnlySpan<byte> marker = "\f18\x03l"u8;
            int chosen = text.IndexOf(marker);
            if (chosen < 0) return null;
            text = text[(chosen + marker.Length)..];
            if (text.IndexOf(marker) >= 0) return null;
            ReadOnlySpan<byte> costMark = "\x03r\t148"u8;
            int costAt = text.IndexOf(costMark);
            if (costAt is < 1 or > 32) return null;
            id = FindNativeName(names, text[..costAt], german);
            text = text[(costAt + costMark.Length)..];
            int costEnd = text.IndexOf((byte)12);
            if (costEnd is < 3 or > 8) return null;
            text = text[..costEnd];
            int slash = text.IndexOf((byte)'/');
            if (slash < 1 || !Digits(text[..slash], out nativePoints) || !Digits(text[(slash + 1)..], out nativeGems))
                return null;
        }
        if (id < 0 || id >= Ids.Length) return null;
        var known = member.Spells.SingleOrDefault(x => x.Spell.Id == Ids[id]);
        if (known == null) return null;
        int points = known.Lesson.Points * (known.Lesson.PerLevel ? member.Level : 1);
        return new(member.Name, known.Spell, list ? nativePoints : points,
            list ? nativeGems : known.Lesson.Gems, member.SpellPoints);
    }

    private static int FindNativeName(ReadOnlySpan<byte> table, ReadOnlySpan<byte> selected, bool german)
    {
        if (!table.StartsWith(german ? "Licht\0Wecken\0Erste Hilfe\0"u8 : "Light\0Awaken\0First Aid\0"u8))
            return -1;
        int result = -1;
        for (int i = 0; i < Ids.Length; i++)
        {
            if (german && i == 57) continue; // The German name table omits Duplication; ready IDs do not shift.
            int end = table.IndexOf((byte)0);
            if (end is < 1 or > 32) return -1;
            if (table[..end].SequenceEqual(selected))
            {
                if (result >= 0) return -1;
                result = i;
            }
            table = table[(end + 1)..];
        }
        return table.StartsWith(german ? "Nicht Bereit\0"u8 : "None Ready\0"u8) ? result : -1;
    }

    private static bool Digits(ReadOnlySpan<byte> text, out int value)
    {
        value = 0;
        if (text.Length is < 1 or > 4) return false;
        foreach (byte ch in text)
        {
            if (ch is < (byte)'0' or > (byte)'9') return false;
            value = value * 10 + ch - '0';
        }
        return true;
    }

    private static ushort Word(ReadOnlySpan<byte> data) => BinaryPrimitives.ReadUInt16LittleEndian(data);
}
