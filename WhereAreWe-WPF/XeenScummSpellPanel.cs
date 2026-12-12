#nullable enable
using System.Buffers.Binary;
using System.Globalization;

namespace WhereAreWe.Wpf;

// Compare the actual indexed game surface with its own glyphs. No screen
// scaling, desktop capture, injected input or stale heap strings are involved.
internal sealed class XeenScummSpellPanel
{
    internal const int FontBytes = 0x1100;
    internal const int SurfaceBytes = 320 * 200;
    private readonly Dictionary<(string Text,bool Small),GlyphRun> labels = new();
    private sealed record GlyphRun(int Width, int[] Ink);
    private readonly byte[] font;

    internal XeenScummSpellPanel(byte[] font) => this.font = font;

    internal enum Dialog { Ready, List, Purchase }

    internal XeenContextHelp.Selection? Read(byte[] frame,Dialog dialog)
    {
        if (frame.Length != SurfaceBytes || font.Length != FontBytes) return null;
        const byte dark = 25, readyColor = 54, selectedColor = 85;
        if (dialog == Dialog.Purchase) return Purchase(frame);
        if (dialog == Dialog.Ready)
        {
            if (!At(frame,"Cast",243,8,false,dark) ||
                !At(frame,"Ready",265,48,false,dark) ||
                !At(frame,"Cost",234,90,true,dark) ||
                !At(frame,"Cur",234,99,true,dark)) return null;
            var word = ReadySpell(frame,readyColor);
            string? costs = RightNumber(frame,311,90,280,dark,true);
            string? points = RightNumber(frame,311,99,278,dark,false);
            return word == null ? null : Selection(word,costs,points);
        }

        // The native panel uses the same list for casting and guild purchases.
        // Gold vs. Spell Pts supplies a separate, rendered mode check.
        bool guild = At(frame,"Gold",39,124,true,dark);
        if (!guild && (!At(frame,"Spell",39,124,true,dark) ||
            !At(frame,"Pts",66,124,true,dark))) return null;
        string? spell = null, price = null;
        for (int i=0;i<10;i++)
        {
            int y = 29 + i*9;
            if (!HasInk(frame,45,190,y,selectedColor)) continue;
            if (spell != null) return null;
            spell = Spell(frame,45,153,y,selectedColor);
            if (spell == null) return null;
            price = RightNumber(frame,186,y,153,selectedColor,!guild);
        }
        if (spell == null || price == null) return null;
        if (guild)
            return Parse(price) is int gold ? XeenContextHelp.Spell(spell,gold:gold) : null;

        string? available = null;
        for (int end=95;end<=132;end++)
        {
            string? n = RightNumber(frame,end,124,94,dark,false);
            if (n != null && !HasInk(frame,end,139,124,dark))
            { available = n; break; }
        }
        return Selection(spell,price,available);
    }

    private XeenContextHelp.Selection? Purchase(byte[] frame)
    {
        const byte dark = 25, nameColor = 54;
        // The shop opens a native confirmation immediately on mouse selection.
        // Match the highlighted title, the purchase phrase and the printed gold
        // cost inside this modal only, never the list behind it.
        var lines=Enumerable.Range(0,10).Select(i=>31+i*10)
            .Select(y=>(Y:y,Ink:InkCount(frame,73,239,y,nameColor))).Where(row=>row.Ink>0).ToArray();
        if (lines.Length is < 1 or > 2 || (lines.Length==2 && lines[1].Y!=lines[0].Y+10)) return null;
        string? spell=null;
        foreach (string name in SpellNames)
        {
            if (lines.Length==1)
            {
                if (!Find(name,lines[0])) continue;
            }
            else
            {
                bool split=false;
                for (int space=name.IndexOf(' ');space>=0;space=name.IndexOf(' ',space+1))
                    if (Find(name[..space],lines[0]) && Find(name[(space+1)..],lines[1]))
                    { split=true; break; }
                if (!split) continue;
            }
            if (spell!=null) return null;
            spell=name;
        }
        if (spell==null) return null;
        bool buying=false;
        for (int y=lines[0].Y-10;y<=lines[0].Y;y+=10)
            for (int x=73;x<=182 && !buying;x++) buying=At(frame,"purchase",x,y,false,dark);
        if (!buying) return null;
        for (int y=lines[^1].Y;y<=lines[^1].Y+10;y+=10)
            for (int x=73;x<=215;x++)
            {
                if (!At(frame,"for",x,y,false,dark)) continue;
                int start=x+Shape("for",false).Width+4;
                int? price=ReadQuestionPrice(frame,start,y,dark);
                if (price==null && !HasInk(frame,start,239,y,dark))
                    price=ReadQuestionPrice(frame,73,y+10,dark);
                if (price is int gold) return XeenContextHelp.Spell(spell,gold:gold);
            }
        return null;

        bool Find(string text,(int Y,int Ink) row)
        {
            var run=Shape(text,false);
            if (run.Ink.Length!=row.Ink) return false;
            for (int x=73;x<=239-run.Width;x++)
                if (At(frame,text,x,row.Y,false,nameColor)) return true;
            return false;
        }
    }

    private int? ReadQuestionPrice(byte[] frame,int x,int y,byte color)
    {
        string number="";
        while (x<231 && number.Length<=6)
        {
            var question=Shape("?",false);
            if (At(frame,"?",x,y,false,color) && InkCount(frame,x,x+question.Width,y,color)==question.Ink.Length)
                return Parse(number);
            char? found=null;
            foreach (char digit in "0123456789")
            {
                string text=digit.ToString();
                int width=Shape(text,false).Width;
                if (width==0 || !At(frame,text,x,y,false,color) ||
                    InkCount(frame,x,x+width,y,color)!=Shape(text,false).Ink.Length) continue;
                if (found != null) return null;
                found=digit;
            }
            if (found is not char c) return null;
            number+=c;
            x+=Shape(c.ToString(),false).Width;
        }
        return null;
    }

    private static XeenContextHelp.Selection? Selection(string name,string? cost,string? available)
    {
        var parts = cost?.Split('/');
        return parts is { Length:2 } && Parse(parts[0]) is int points && Parse(parts[1]) is int gems &&
            Parse(available) is int current ? XeenContextHelp.Spell(name,points:points,gems:gems,available:current) : null;
    }

    private static int? Parse(string? n) =>
        int.TryParse(n,NumberStyles.None,CultureInfo.InvariantCulture,out int number) ? number : null;

    private static readonly string[] SpellNames = CloudsGuideWindow.FieldReferences
        .Where(e=>!e.Quest && e.Offer==null).Select(e=>e.Title.En).ToArray();

    private string? ReadySpell(byte[] frame,byte color)
    {
        const int left=234,right=312,y=68;
        int firstInk=InkCount(frame,left,right,y,color);
        int secondInk=InkCount(frame,left,right,y+10,color);
        if(firstInk==0) return null;
        string? match=null;
        foreach (string name in SpellNames)
        {
            if (secondInk==0)
            {
                if (!Centered(name,y,firstInk)) continue;
            }
            else
            {
                // A long spell name can wrap onto two lines in the 94px panel.
                bool divided=false;
                for (int space=name.IndexOf(' ');space>=0;space=name.IndexOf(' ',space+1))
                    if (Centered(name[..space],y,firstInk) && Centered(name[(space+1)..],y+10,secondInk))
                    { divided=true; break; }
                if (!divided) continue;
            }
            if(match!=null && match!=name) return null;
            match=name;
        }
        return match;

        bool Centered(string text,int row,int ink)
        {
            var run=Shape(text,false);
            if(run.Ink.Length!=ink || run.Width>=right-left) return false;
            int center=(left+right-run.Width)/2;
            for (int x=center-2;x<=center+2;x++)
                if(At(frame,text,x,row,false,color)) return true;
            return false;
        }
    }

    private string? Spell(byte[] frame,int left,int right,int y,byte color)
    {
        int ink=InkCount(frame,left,right,y,color);
        string? match=null;
        foreach (string name in SpellNames)
        {
            var run=Shape(name,true);
            if (run.Ink.Length!=ink || !At(frame,name,left,y,true,color)) continue;
            if (match!=null) return null;
            match=name;
        }
        return match;
    }

    private string? RightNumber(byte[] frame,int end,int y,int min,byte color,bool slash)
    {
        int initial = end;
        string result = "";
        while (end > min && result.Length < 12)
        {
            char? found = null;
            int width = 0;
            foreach (char c in slash && !result.Contains('/') ? "0123456789/" : "0123456789")
            {
                string text=c.ToString();
                var shape=Shape(text,true);
                int start=end-shape.Width;
                if (shape.Width==0 || start<min || !At(frame,text,start,y,true,color) ||
                    InkCount(frame,start,end,y,color)!=shape.Ink.Length) continue;
                if (found != null) return null;
                found=c; width=shape.Width;
            }
            if (found is not char digit) break;
            result=digit+result;
            end-=width;
        }
        if (result.Length==0 || slash != result.Contains('/') ||
            result.StartsWith('/') || result.EndsWith('/') ||
            HasInk(frame,min,end,y,color) ||
            !At(frame,result,end,y,true,color) ||
            InkCount(frame,end,initial,y,color)!=Shape(result,true).Ink.Length) return null;
        return result;
    }

    private bool At(byte[] frame,string text,int x,int y,bool small,byte color)
    {
        var glyph=Shape(text,small);
        if (x<0 || x+glyph.Width>320 || y<0 || y+9>200 || glyph.Ink.Length==0) return false;
        int offset=y*320+x;
        foreach (int pixel in glyph.Ink)
            if (frame[offset+pixel]!=color) return false;
        return true;
    }

    private static bool HasInk(byte[] frame,int left,int right,int y,byte color) =>
        InkCount(frame,left,right,y,color)>0;

    private static int InkCount(byte[] frame,int left,int right,int y,byte color)
    {
        int count=0;
        for (int row=y;row<y+9;row++)
            for (int x=left;x<right;x++)
                if (frame[row*320+x]==color) count++;
        return count;
    }

    private GlyphRun Shape(string text,bool small)
    {
        if (labels.TryGetValue((text,small),out var cached)) return cached;
        int x=0;
        var pixels = new HashSet<int>();
        foreach (char c in text)
        {
            if(c==' ') { x += small ? 3 : 4; continue; }
            if(c is < '!' or > '~') return new(0,[]);
            int width = font[(small ? 0x1080 : 0x1000)+c];
            if (width is < 1 or > 9) return new(0,[]);
            int baseline = "gpqy".Contains(c) ? 1 : 0;
            for (int y=0;y<8;y++)
            {
                int bits=BinaryPrimitives.ReadUInt16LittleEndian(font.AsSpan((small?0x800:0)+16*c+2*y));
                for (int b=0;b<8;b++)
                    if ((bits & (3 << (2*b)))!=0) pixels.Add((y+baseline)*320+x+b);
            }
            x+=width;
        }
        var result=new GlyphRun(x,pixels.ToArray());
        if (labels.Count<128) labels[(text,small)] = result;
        return result;
    }
}
