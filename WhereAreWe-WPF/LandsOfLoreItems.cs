#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Globalization;

namespace WhereAreWe.Wpf;

internal static class LandsOfLoreItems
{
    internal sealed record Entry(int Id,string German,string English,int Type,int Script,int Might,int Skill,int Protection,int Flags,int SpriteIndex=-1);
    // Westwood's packed character alphabet in the original LANDS string table.
    private const string First=" etainosrlhcdupm";
    private const string Second="tasio wb rnsdalmh ieorasnrtlc synstcloer dtgesionr ufmsw tep.icae oiadur laeiyodeia otruetoakhlr eiu,.oansrctlaileoiratpeaoip bm";

    internal static Entry[] Load(string root)
    {
        string directory=File.Exists(Path.Combine(root,"L01.PAK"))?root:Path.Combine(root,"DATA");
        string path=Path.Combine(directory,"STARTUP.PAK");
        if(new FileInfo(path).Length is < 128 or > 4_000_000)throw Bad();
        byte[] archive=File.ReadAllBytes(path);
        return Parse(LandsOfLoreSave.PakEntry(archive,"ONETIME.INF"),
            LandsOfLoreSave.PakEntry(archive,"LANDS.GER"),LandsOfLoreSave.PakEntry(archive,"LANDS.ENG"));
    }

    private static InvalidDataException Bad()=>new("Die Gegenstandsdaten dieser Lands-of-Lore-Version werden nicht unterstützt.");
    private static ushort U16(ReadOnlySpan<byte> b,int i)=>BinaryPrimitives.ReadUInt16LittleEndian(b[i..]);
    internal static Entry[] Parse(ReadOnlySpan<byte> script,ReadOnlySpan<byte> de,ReadOnlySpan<byte> en)
    {
        if(script.Length<22||!script.StartsWith("FORM"u8)||!script[8..].StartsWith("EMC2"u8))throw Bad();
        ReadOnlySpan<byte> words=default;
        for(int pos=12;pos<=script.Length-8;)
        {
            uint length=BinaryPrimitives.ReadUInt32BigEndian(script[(pos+4)..]);
            if(length>script.Length-pos-8)throw Bad();
            if(script.Slice(pos,4).SequenceEqual("DATA"u8)){words=script.Slice(pos+8,(int)length);break;}
            pos+=8+(int)length+((int)length&1);
        }
        if(words.IsEmpty||words.Length%2!=0||words.Length>65536)throw Bad();
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var encoding=Encoding.GetEncoding(850);
        var items=new Dictionary<int,Entry>();
        // Read constant expressions at item-definition calls only. Do not execute game scripts.
        var args=new List<int>(12);
        for(int i=0;i<words.Length;)
        {
            int word=BinaryPrimitives.ReadUInt16BigEndian(words[i..]);i+=2;
            int op=(word>>8)&31,value=0;
            if((word&0x8000)!=0){op=0;value=word&0x7fff;}
            else if((word&0x4000)!=0)value=(sbyte)word;
            else if((word&0x2000)!=0)
            {
                if(i==words.Length)throw Bad();
                value=BinaryPrimitives.ReadUInt16BigEndian(words[i..]);i+=2;
            }
            if(op is 3 or 4){if(args.Count<20)args.Add(value);else args.Clear();continue;}
            if(op==17 && args.Count>=2 && value is >=12 and <=15)
            {
                int a=(short)args[^2],b=(short)args[^1];args.RemoveAt(args.Count-1);
                args[^1]=(value switch {12=>a>>(b&15),13=>a<<(b&15),14=>a&b,_=>a|b})&0xffff;
                continue;
            }
            if(op==14&&value==14&&args.Count==10)
            {
                int id=args[9],nameId=args[8];
                if(id is >=16 and < 1024 && (nameId&0xc000)==0x4000 &&
                    Name(de,nameId&0x3fff,encoding) is { } german && Name(en,nameId&0x3fff,encoding) is { } english)
                    items[id]=new(id,german,english,args[6],args[5],(sbyte)args[4],(byte)args[3],(byte)args[2],args[1],args[7]);
            }
            args.Clear();
        }
        if(items.Count<100)throw Bad();
        return items.Values.OrderBy(x=>x.Id).ToArray();
    }

    internal static string? ReadGameString(ReadOnlySpan<byte> table, int id)
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        return Name(table, id, Encoding.GetEncoding(850));
    }

    private static string? Name(ReadOnlySpan<byte> table,int id,Encoding encoding)
    {
        if(table.Length<4||id*2>=U16(table,0)||id*2+2>table.Length)return null;
        int offset=U16(table,id*2);
        if(offset<U16(table,0)||offset>=table.Length)return null;
        var raw=table[offset..Math.Min(table.Length,offset+120)];
        int end=raw.IndexOf((byte)0);
        if(end<=0)return null;
        var expanded=new List<byte>();
        foreach(byte token in raw[..end])
        {
            if(token<128){expanded.Add(token);continue;}
            expanded.Add((byte)First[(token&127)/8]);
            expanded.Add((byte)Second[token&127]);
        }
        var result=new List<byte>();
        for(int i=0;i<expanded.Count;i++)
        {
            byte c=expanded[i];
            if(c==27&&i+1<expanded.Count)c=(byte)(expanded[++i]+127);
            if(c>=32)result.Add(c);
        }
        return encoding.GetString(result.ToArray()).Trim() is { Length: >0 } s ? s : null;
    }

    internal static string Category(Entry i,bool en)=>i switch
    {
        {Script:4}=>en?"Remedy":"Heilmittel",
        {Script:14}=>en?"Scroll":"Schriftrolle",
        {Script:20}=>en?"Magic staff or wand":"Zauberstab",
        {Flags:var f} when (f&0x100)!=0=>en?"Key or lock item":"Schlüssel oder Schlossgegenstand",
        {Script:11}=>en?"Ranged weapon":"Fernkampfwaffe",
        {Script:0,Type:5}=>en?"Melee weapon":"Nahkampfwaffe",
        {Script:1,Type:>0}=>en?"Protective equipment":"Schutzausrüstung",
        {Type:1536 or 64}=>en?"Jewelry":"Schmuck",
        _=>en?"Other item":"Sonstiger Gegenstand"
    };
    internal static string Stats(Entry i,bool en)
    {
        var parts=new List<string>();
        if(i.Type!=0&&i.Script is 0 or 11 && i.Might!=-1)
            parts.Add((en?"Base might: ":"Macht (Basis): ")+i.Might);
        if(i.Type!=0&&i.Script is 0 or 1 or 11 or 28 && (i.Protection&63)>0)
            parts.Add((en?"Base protection: ":"Schutz (Basis): ")+(i.Protection&63));
        return string.Join(" · ",parts);
    }
    internal static string Effect(Entry i,bool en)=>LandsOfLoreVerifiedEffects.Describe(i,en)??DefaultEffect(i,en);

    private static string DefaultEffect(Entry i,bool en)=>i switch
    {
        {Id:248}=>en?"Refills the party lantern.":"Füllt die Gruppenlaterne mit Öl nach.",
        {Id:249}=>en?"Provides light when filled with oil.":"Spendet Licht, solange sie mit Öl gefüllt ist.",
        {Id:245}=>en?"Use on an eligible lock. Success depends on the lock and character.":"Für geeignete Schlösser. Der Erfolg hängt von Schloss und Figur ab.",
        {Id:216 or 217 or 218}=>en?"Use on a party member to restore health.":"Auf ein Gruppenmitglied anwenden, um Lebenspunkte wiederherzustellen.",
        {Script:4}=>en?"Use on a party member. No verified numeric effect is shown here.":"Auf ein Gruppenmitglied anwenden. Ein genauer Wirkungswert ist hier nicht bestätigt.",
        {Script:14}=>en?"Teaches the named spell, rather than adding an equipment bonus.":"Lehrt den genannten Zauber statt einen Ausrüstungsbonus zu geben.",
        {Script:20}=>en?"Casts its associated spell when used. Charges and strength are not listed here.":"Wirkt beim Benutzen den zugehörigen Zauber. Ladungen und Stärke sind hier nicht angegeben.",
        {Flags:var f} when (f&0x100)!=0=>en?"Use at the matching lock or receptacle. No equipment bonus.":"Am passenden Schloss oder an der passenden Vorrichtung benutzen. Kein Ausrüstungsbonus.",
        {Script:11}=>en?"Ranged attack. Actual damage depends on the character and attack.":"Fernkampfangriff. Der tatsächliche Schaden hängt von Figur und Angriff ab.",
        {Script:0,Type:5}=>en?"Equip in the weapon slot. Base might is not the final damage.":"Im Waffenslot ausrüsten. Die Grundmacht ist nicht der tatsächliche Schaden.",
        {Script:1,Type:>0}=>en?"Equip in the matching slot for protection.":"Im passenden Ausrüstungsplatz anlegen, um den Schutz zu erhalten.",
        _=>en?"No specific effect verified in this guide.":"In diesem Lexikon ist keine besondere Wirkung bestätigt."
    };
    internal static bool Matches(Entry i,string query)
    {
        string corpus=i.German+" "+i.English+" "+Category(i,false)+" "+Category(i,true)+" "+Effect(i,false)+" "+Effect(i,true);
        return query.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries)
            .All(word=>CultureInfo.InvariantCulture.CompareInfo.IndexOf(corpus,word,CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0);
    }
}

