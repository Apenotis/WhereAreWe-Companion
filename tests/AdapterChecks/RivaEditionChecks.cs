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
        Check(Path.GetFullPath(RivaWalkthrough.FindCompleteArchive(englishArchive)??"missing")==Path.GetFullPath(book),
            "Failed to discover the full hint book from the English installation");
        var enTitles=RivaCityArtwork.ReadEntry(englishArchive,"LOCATIO2.LXT",150_000);
        var deTitles=RivaCityArtwork.ReadEntry(germanArchive,"LOCATIO2.LXT",150_000);
        Check(enTitles!=null && deTitles!=null && !enTitles.SequenceEqual(deTitles),"Missing edition-specific labels");
        var temple=new RivaCityLandmarks.Place(22,"Temple of Effert in Riva","temple",default,default);
        Check(RivaCityDirectory.Note(temple,true)?.Contains("watchtower")==true,"Translated name dropped the city hint");
        Console.WriteLine("PASS 27 identical map images, six shared obstacle assets, localized labels and local guide discovery.");
    }
}

