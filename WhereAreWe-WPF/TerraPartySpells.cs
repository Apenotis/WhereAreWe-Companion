#nullable enable
using System.Buffers.Binary;
using System.Text;
using School = WhereAreWe.Wpf.TerraReference.School;

namespace WhereAreWe.Wpf;

// MM III DOS party layout; confirmed separately from the map/visit records.
internal static class TerraPartySpells
{
    internal const int PartyOffset = 24253;
    private const int CharacterSize = 303;
    private const int SpellOffset = 83;
    private static readonly Encoding DosText = CodePagesEncodingProvider.Instance.GetEncoding(437)!;
    internal record KnownSpell(TerraReference.Spell Spell, TerraReference.Lesson Lesson);
    internal record Character(int Slot, string Name, int SpellPoints, int Level, School? School, KnownSpell[] Spells);
    private static readonly Dictionary<string,TerraReference.Spell> ById = TerraReference.Spells.ToDictionary(s => s.Id);
    // Native spell byte order differs by school, especially the first eight Druid slots.
    private static readonly string[][] Indices =
    [
        "Light Awaken FirstAid FlyingFist Revitalize CureWounds Sparks ProtFromElements Pain SuppressPoison SuppressDisease TurnUndead Silence Blessed HolyBonus PowerCure Heroism Immobilize ColdRay CurePoison AcidSpray CureDisease CureParalysis Paralyze CreateFood FieryFlail TownPortal StoneToFlesh HalfForMe RaiseDead MoonRay MassDistortion HolyWord Resurrect SunRay DivineIntervention".Split(' '),
        "Light Awaken DetectMagic ElementalArrow EnergyBlast Sleep CreateRope ToxicCloud Jump AcidStream Levitate WizardEye IdentifyMonster LightningBolt LloydsBeacon PowerShield DetectMonster Fireball TimeDistortion FeebleMind Teleport FingerOfDeath SuperShelter DragonBreath RechargeItem FantasticFreeze Duplication Disintegrate Etherealize DancingSword EnchantItem Incinerate MegaVolts Inferno Implosion StarBurst".Split(' '),
        "Light Awaken FirstAid DetectMagic ElementalArrow Revitalize Sleep CreateRope SuppressPoison ProtFromElements SuppressDisease IdentifyMonster NaturesCure Immobilize WalkOnWater FrostBite LightningBolt AcidSpray ColdRay NaturesGate Fireball DeadlySwarm CureParalysis Paralyze CreateFood StoneToFlesh RaiseDead PrismaticLight ElementalStorm".Split(' '),
    ];

    internal static Character[]? Read(ReadOnlySpan<byte> snapshot, bool german)
    {
        int shift = german ? Mm3DosMap.GermanShift : 0;
        int offset = PartyOffset - shift;
        int countOffset = 36305 - shift;
        if (snapshot.Length <= countOffset || !snapshot.StartsWith(german ? Mm3DosMap.GermanSignature : Mm3DosMap.Signature))
            return null;
        int count = snapshot[countOffset];
        if (count is < 1 or > 8 || offset + count * CharacterSize > snapshot.Length) return null;
        var list = new Character[count];
        for (int i = 0; i < count; i++)
        {
            var raw = snapshot.Slice(offset + i * CharacterSize, CharacterSize);
            var name = raw[..11];
            int end = name.IndexOf((byte)0);
            if (end < 1 || raw[19] > 9 || raw[35] == 0) return null;
            name = name[..end];
            foreach (byte value in name)
                if (value is < 32 or 127 or 255) return null;
            string label = DosText.GetString(name).Trim();
            if (label.Length == 0) return null;
            School? school = raw[19] switch
            {
                1 or 3 => School.Cleric, 2 or 4 => School.Sorcerer, 8 or 9 => School.Druid, _ => null
            };
            var spells = new List<KnownSpell>();
            if (school is { } family)
            {
                var ids = Indices[(int)family];
                for (int index = 0; index < ids.Length; index++)
                {
                    if (raw[SpellOffset + index] > 1) return null;
                    if (raw[SpellOffset + index] == 0) continue;
                    var spell = ById[ids[index]];
                    spells.Add(new(spell, spell.Lessons.Single(l => l.School == family)));
                }
            }
            list[i] = new(i, label, BinaryPrimitives.ReadUInt16LittleEndian(raw[295..297]), raw[35], school, spells.ToArray());
        }
        return list;
    }
}
