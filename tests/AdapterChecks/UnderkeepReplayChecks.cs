#nullable enable
using System.IO;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class UnderkeepReplayChecks
{
    internal static void Run(string saves, string report)
    {
        var entries=Directory.EnumerateFiles(saves,"save_*").Order().SelectMany(path =>
            UnderkeepSave.Load(path).Maps.Values.Select(m => (Slot:Path.GetFileName(path),Map:m))).ToArray();
        using var output=new StreamWriter(report);
        output.WriteLine("From,To,Area,Before,After,Removed,Added,Scenario");
        int grows=0,shrinks=0,lateral=0,unchanged=0;
        var areas=new HashSet<string>();
        foreach(var a in entries)
        foreach(var b in entries)
        {
            if (a.Slot==b.Slot || a.Map.UnderkeepLevelName is not {} level ||
                b.Map.UnderkeepLevelName!=level || a.Map.UnderkeepBounds is not {} bounds ||
                b.Map.UnderkeepBounds!=bounds || a.Map.Tiles.Count==0 || b.Map.Tiles.Count==0)
                continue;
            var from=Cells(a.Map);
            var to=Cells(b.Map);
            var view=UnderkeepSave.CreateLiveMap(1,Sample(a.Map,level,bounds));
            MainWindow.ApplyUnderkeepFog(view, Sample(a.Map,level,bounds),from);
            if(!Cells(view).SetEquals(from))
                throw new InvalidOperationException($"Replay could not reproduce initial mask: {a.Slot}, {level}");
            const string note="test annotation must survive";
            int noteAt=view.Tiles.Min();
            view.Notes[noteAt]=note;
            bool changed=MainWindow.ApplyUnderkeepFog(view,Sample(b.Map,level,bounds),to);
            if (!Cells(view).SetEquals(to) || changed==from.SetEquals(to) || view.Notes.GetValueOrDefault(noteAt)!=note)
                throw new InvalidOperationException($"Replay mismatch: {a.Slot} to {b.Slot}, {level}");
            int removed=from.Count(p=>!to.Contains(p)), added=to.Count(p=>!from.Contains(p));
            string scenario;
            if(removed==0 && added==0){unchanged++;scenario="unchanged";}
            else if(to.Count>from.Count){grows++;scenario="grow";}
            else if(to.Count<from.Count){shrinks++;scenario="rewind";}
            else{lateral++;scenario="same-count-change";}
            output.WriteLine($"{a.Slot},{b.Slot},{level},{from.Count},{to.Count},{removed},{added},{scenario}");
            areas.Add(level);
        }
        if(grows==0 || shrinks==0) throw new InvalidOperationException("No real growth and rollback pair.");
        Console.WriteLine($"PASS Underkeep mapper replay: {grows+shrinks+lateral+unchanged} ordered pairs in {areas.Count} areas; {grows} grow, {shrinks} rewind, {lateral} same-count changes, {unchanged} unchanged; notes preserved.");
    }

    private static HashSet<(int,int)> Cells(LevelMap map) => map.Tiles.Select(tile =>
        (map.OriginX+tile%map.Width,map.OriginY+tile/map.Width)).ToHashSet();

    private static UnderkeepLive.Sample Sample(LevelMap map,string level,(int X,int Y,int Width,int Height) bounds)
    {
        int party=map.PreviewParty>=0&&map.Tiles.Contains(map.PreviewParty)?map.PreviewParty:map.Tiles.Min();
        return new(map.OriginX+party%map.Width,map.OriginY+party/map.Width,map.PreviewFacing,bounds,level);
    }
}

