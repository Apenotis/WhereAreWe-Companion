#nullable enable
using System.IO;
using WhereAreWe.Wpf;

internal static class RivaEditionChecks
{
    internal static void Run(string englishArchive,string germanArchive)
    {
        static void Check(bool ok,string detail){if(!ok)throw new InvalidOperationException(detail);}
        static string Sibling(string path,string file)=>Path.Combine(Path.GetDirectoryName(path)!,file);
        for(int id=0;id<28;id++)
        {
            if(RivaDosLive.MapArea(id) is not {} area)continue;
            Compare(area.Asset);
        }
        foreach(string area in new[]{"KA2","KA3","BO2"})
        {
            Compare(area+"_MASK.APA");
            Compare(area+"_PPOS.LST");
        }
        void Compare(string name)
        {
            var en=RivaCityArtwork.ReadEntry(englishArchive,name,2_500_000);
            var de=RivaCityArtwork.ReadEntry(germanArchive,name,2_500_000);
            Check(en is {Length:>0}&&de!=null&&en.SequenceEqual(de),"Different edition asset: "+name);
        }
        var stub=Sibling(englishArchive,"RIVAHINT.ALF");
        var book=Sibling(germanArchive,"RIVAHINT.ALF");
        Check(!RivaWalkthrough.HasCompleteGuide(stub),"The English stub was taken for a full book");
        Check(RivaWalkthrough.HasCompleteGuide(book),"German book missing");
        var located=RivaWalkthrough.FindCompleteArchive(englishArchive);
        Check(located!=null && RivaWalkthrough.HasCompleteGuide(located)
            && !string.Equals(located,stub,StringComparison.OrdinalIgnoreCase),
            "English session did not find a complete local book instead of its stub");
        // Verify lookup via installed Steam libraries independently of a second
        // full book optionally present next to the English test installation.
        var isolated=Path.Combine(Path.GetTempPath(),"Riva-NoSibling-"+Guid.NewGuid(),"DATA","RIVA.ALF");
        var installed=RivaWalkthrough.FindCompleteArchive(isolated);
        Check(installed!=null && RivaWalkthrough.HasCompleteGuide(installed),
            "Could not locate any complete installed Steam copy without siblings");
        var enTitles=RivaCityArtwork.ReadEntry(englishArchive,"LOCATIO2.LXT",150_000);
        var deTitles=RivaCityArtwork.ReadEntry(germanArchive,"LOCATIO2.LXT",150_000);
        Check(enTitles!=null && deTitles!=null && !enTitles.SequenceEqual(deTitles),"Missing edition-specific labels");
        var temple=new RivaCityLandmarks.Place(22,"Temple of Effert in Riva","temple",default,default);
        Check(RivaCityDirectory.Note(temple,true)?.Contains("watchtower")==true,"Translated name dropped the city hint");
        Console.WriteLine("PASS 27 identical map images, six shared obstacle assets, localized labels and local guide discovery.");
    }
}

