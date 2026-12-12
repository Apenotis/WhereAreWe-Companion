#nullable enable
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace WhereAreWe.Wpf;

internal static class XeenContextHelp
{
    internal sealed record Selection(CloudsGuideWindow.FieldReference Entry, string Character = "",
        int? Points = null, int? Gems = null, int? Available = null, bool Drink = false, int? Gold = null);

    internal static readonly CloudsGuideWindow.FieldReference Bodybuilding = new(
        new("Bodybuilding", "Bodybuilding"),
        new("Erhöht die maximalen Trefferpunkte um 1 pro Charakterstufe. Auf Stufe 20 sind das normalerweise 20 zusätzliche TP.",
            "Adds 1 maximum hit point per character level, normally 20 extra HP at level 20."),
        Offer: new("Arnold · 1.000 Gold pro Charakter", "Arnold · 1,000 gold per character"));

    // Effects transcribed as facts from the Xeen map reference, keyed by native
    // side and script square. Identical colors are not an effect identifier.
    private static readonly CloudsGuideWindow.FieldReference MineRed = new(
        new("Rote Flüssigkeit", "Red liquid"),
        new("Dauerhaft +2 Stärke für die Figur, die trinkt.", "Permanently adds 2 Might to the character who drinks."),
        Offer: new("Zwergenmine 1", "Dwarf Mine 1"));
    private static readonly CloudsGuideWindow.FieldReference SewerRed = new(
        new("Rote Flüssigkeit", "Red liquid"),
        new("Dauerhaft +5 Stärke. Die Figur, die trinkt, wird dabei krank.", "Permanently adds 5 Might. The character who drinks becomes Diseased."),
        Offer: new("Schlossblick-Kanal", "Castleview Sewer"));

    // Both editions use separate ready/list modes. The previous window's text can
    // survive in DOS memory, so a matching label alone is insufficient.
    private static readonly Regex Ready = new(
        @"\x01\t000\x0b000\x03c(?:Zaubern|Cast Spell)\n\n([^\x00-\x1f]{1,14})\x03l\n\n(?:Bereit|Spell Ready):\x03c\n\n\x0c09([^\x00-\x1f]{1,35})\x0cd\x02\x03l\n\x0b082(?:Preis|Cost)\x03r\t000([0-9]{1,5})/([0-9]{1,3})\x03l\n(?:Akt SP|Cur SP)\x03r\t000([0-9]{1,5})\x01",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly Regex Highlight = new(
        @"\x0c15\x03l([^\x00-\x1f]{1,35})\x03r\t000([0-9]{1,5})/([0-9]{1,3})\x0cd",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    private static readonly Regex ListPoints = new(
        @"\t004\x0b110(?:S\.P\.|Spell Pts) - ([0-9]{1,5})$",
        RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);

    internal static Selection? ReadSpell(int mode, ReadOnlySpan<byte> rendered)
    {
        string text = Encoding.Latin1.GetString(rendered);
        if (mode == 0x1a32)
        {
            var m = Ready.Match(text);
            return m.Success ? Spell(m.Groups[2].Value,m.Groups[1].Value,m.Groups[3].Value,m.Groups[4].Value,m.Groups[5].Value) : null;
        }
        if (mode != 0x196c) return null;
        int start = text.IndexOf("\v015\t011", StringComparison.Ordinal);
        int end = start < 0 ? -1 : text.IndexOf('\u0001', start);
        if (end < 0) return null;
        string list = text[start..end];
        var matches = Highlight.Matches(list);
        var points = ListPoints.Match(list);
        return matches.Count == 1 && points.Success
            ? Spell(matches[0].Groups[1].Value,"",matches[0].Groups[2].Value,matches[0].Groups[3].Value,points.Groups[1].Value) : null;
    }

    private static Selection? Spell(string label, string caster, string points, string gems, string available)
    {
        return Spell(label,caster.Trim(),Number(points),Number(gems),Number(available));
    }

    internal static Selection? Spell(string label,string caster = "",int? points = null,int? gems = null,
        int? available = null,int? gold = null)
    {
        string exact = label.Trim();
        if (exact == "Lloyds Signal") exact = "Lloyd's Beacon";
        var entry = CloudsGuideWindow.FieldReferences.FirstOrDefault(e => !e.Quest && e.Offer == null
            && (e.Title.En.Equals(exact,StringComparison.OrdinalIgnoreCase)
                || e.Title.De.Split(" (",2)[0].Equals(exact,StringComparison.OrdinalIgnoreCase)));
        return entry == null ? null : new(entry,caster,points,gems,available,Gold:gold);
    }

    private static int Number(string value) => int.Parse(value,NumberStyles.None,CultureInfo.InvariantCulture);

    internal static Selection? ReadOffer(int mode, bool cd, byte side, ReadOnlySpan<byte> pose, ReadOnlySpan<byte> prompt)
    {
        // The F1–F6 offer must be active at the actual script tile.
        // The native text buffer is not cleared when a player leaves a dialogue.
        if (mode != 0x1bcc || pose.Length < 14) return null;
        var (direction,x,y,area) = (pose[10],pose[11],pose[12],pose[13]);
        ReadOnlySpan<byte> learn = cd ? "Bodybuilder\n\nWho will\nlearn?\n\v055F1 - F6"u8 :
            "Bodybuilder\n\nWer will\nlernen?\n\v055F1 - F6"u8;
        if ((side,area,x,y,direction) == (0,30,30,1,1) && prompt.IndexOf(learn) >= 0)
            return new(Bodybuilding);
        ReadOnlySpan<byte> drink = cd ? "Red Liquid\n\nWho will\ndrink?\n\v055F1 - F6"u8 :
            "Rote Fl}ssigkeit\n\nWer will\ntrinken?\n\v055F1 - F6"u8;
        if (prompt.IndexOf(drink) < 0) return null;
        return (side,area,x,y,direction) switch
        {
            (0,33,5,7,0) => new(MineRed,Drink:true),
            (1,30,2,26,0) => new(SewerRed,Drink:true),
            _ => null
        };
    }
}
