#nullable enable
using System.Diagnostics;
using System.IO;
using WhereAreWe.Wpf;
using WhereAreWe.EyeOfTheBeholder;

internal static class LandsOfLoreAreaMatrix
{
    internal static void Observe(string engine,string root,int pid,int area,int tile,int face)
    {
        var frame=Wait(engine,root,pid,area,tile,face);
        Console.WriteLine($"PASS {engine} area {frame.Area:00}, tile {frame.Party}, facing {(int)frame.Facing}");
    }

    internal static void ObserveBarrier(string root,int pid,int area,int tile,bool raised)
    {
        var frame=Wait("scumm",root,pid,area,tile,0);
        var visible=Enumerable.Range(0,1024).Where(i=>(frame.Flags[i]&7)==7).Append(tile).ToHashSet();
        var geom=LandsOfLoreSave.LoadFeatures(root,area).Decode(frame.Walls,visible);
        var map=new LevelMap{Level=area,Geometry=geom,CustomWidth=32,CustomHeight=32};
        map.Tiles.UnionWith(visible);
        if((map.Floor(tile)==DungeonTileFeature.WallOfForce)!=raised)
            throw new InvalidOperationException($"Unexpected real CD barrier state at {area}/{tile}.");
        Console.WriteLine($"PASS real ScummVM barrier expected={raised} at {area}/{tile}.");
    }

    private static LandsOfLoreLiveFrame Wait(string engine,string root,int pid,int area,int tile,int face)
    {
        using var process=Process.GetProcessById(pid);
        LandsOfLoreLiveFrame? last=null;
        using var timed=new CancellationTokenSource(TimeSpan.FromSeconds(7));
        while(!timed.IsCancellationRequested&&!process.HasExited)
        {
            using var dos=engine=="dos" ? LandsOfLoreDosBoxLive.Connect(root,pid) : null;
            using var scumm=engine=="scumm" ? LandsOfLoreScummVmLive.Connect(pid) : null;
            LandsOfLoreLiveFrame? frame=null;
            bool ok=dos?.TryRead(out frame)??scumm?.TryRead(out frame)??false;
            if(ok&&frame!=null)
            {
                last=frame;
                if((frame.Area,frame.Party,(int)frame.Facing)==(area,tile,face))
                {
                    Thread.Sleep(35);
                    LandsOfLoreLiveFrame? next=null;
                    if((dos?.TryRead(out next)??scumm?.TryRead(out next)??false)&&next!=null&&
                        (next.Area,next.Party,(int)next.Facing)==(area,tile,face))
                    {
                        _=LandsOfLoreSave.LoadFeatures(root,area).Decode(next.Walls,new HashSet<int>{next.Party});
                        return next;
                    }
                }
            }
            Thread.Sleep(90);
        }
        throw new InvalidOperationException($"Expected {area}/{tile}/{face}; observed {last?.Area}/{last?.Party}/{last?.Facing}; exited {process.HasExited}.");
    }

    internal static void WatchDos(string root, int pid, string planFile, string report,
        string language, int durationSeconds)
    {
        if (language is not ("de" or "en") || durationSeconds is < 1 or > 1800)
            throw new ArgumentOutOfRangeException(nameof(durationSeconds));
        var plan = File.ReadLines(planFile).Skip(1).Select(line => line.Split(',').Select(int.Parse).ToArray())
            .ToDictionary(row => row[0], row => (Tile: row[1], Facing: row[2]));
        using var process = Process.GetProcessById(pid);
        using var writer = new StreamWriter(report,append: true) { AutoFlush = true };
        if (writer.BaseStream.Length==0) writer.WriteLine("Language,Area,ExpectedTile,Facing,Outcome");
        var passed = new HashSet<int>();
        (int Area,int Party,int Facing)? previous = null;
        var until=DateTime.UtcNow.AddSeconds(durationSeconds);
        LandsOfLoreDosBoxLive? session=null;
        try
        {
            while (DateTime.UtcNow<until && !process.HasExited)
            {
                session ??= LandsOfLoreDosBoxLive.Connect(root,pid);
                if (session?.TryRead(out var frame)==true && frame!=null)
                {
                    var current=(frame.Area,frame.Party,(int)frame.Facing);
                    if (current==previous && !passed.Contains(frame.Area) &&
                        plan.TryGetValue(frame.Area,out var expected) && expected==(frame.Party,(int)frame.Facing))
                    {
                        _=LandsOfLoreSave.LoadFeatures(root,frame.Area).Decode(frame.Walls,new HashSet<int>{frame.Party});
                        passed.Add(frame.Area);
                        writer.WriteLine($"{language},{frame.Area},{frame.Party},{(int)frame.Facing},PASS");
                        Console.WriteLine($"PASS {language} native DOSBox area {frame.Area:00}.");
                    }
                    previous=current;
                }
                else
                {
                    previous=null;
                    session?.Dispose();
                    session=null;
                }
                Thread.Sleep(125);
            }
        }
        finally { session?.Dispose(); }
    }

    internal static void RunScumm(string root,string exe,string lab,string lang)
    {
        if(lang is not ("de" or "en"))throw new ArgumentException("Expected de or en.",nameof(lang));
        string cfg=Path.Combine(lab,$"matrix-{lang}.ini");
        string report=Path.Combine(lab,$"live-scumm-{lang}.csv");
        var plan=File.ReadLines(Path.Combine(lab,"areas.csv")).Skip(1).Select(line=>line.Split(',').Select(int.Parse).ToArray()).ToArray();
        using var csv=new StreamWriter(report);
        csv.AutoFlush=true;
        csv.WriteLine("Language,Area,ExpectedTile,Facing,Outcome");
        int pass=0;
        foreach(var row in plan)
        {
            var info=new ProcessStartInfo(exe) {UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=lab};
            info.ArgumentList.Add("-c");info.ArgumentList.Add(cfg);
            info.ArgumentList.Add($"--save-slot={row[0]}");info.ArgumentList.Add("lore-matrix");
            using var process=Process.Start(info)??throw new InvalidOperationException("Failed to start isolated ScummVM.");
            try
            {
                Observe("scumm",root,process.Id,row[0],row[1],row[2]);
                process.Refresh();
                string title=lang=="de"?"/German)":"/English)";
                if(!process.MainWindowTitle.EndsWith(title,StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException("Unexpected ScummVM game locale.");
                pass++;
                csv.WriteLine($"{lang},{row[0]},{row[1]},{row[2]},PASS");
            }
            catch(Exception e)
            {
                Console.WriteLine($"FAIL {lang} {row[0]}: {e.Message}");
                csv.WriteLine($"{lang},{row[0]},{row[1]},{row[2]},FAIL");
            }
            finally
            {
                if(!process.HasExited) {process.Kill();process.WaitForExit(3000);}
            }
        }
        Console.WriteLine($"{lang}: {pass}/{plan.Length} real ScummVM starts passed");
        if(pass!=plan.Length)Environment.ExitCode=1;
    }
}



