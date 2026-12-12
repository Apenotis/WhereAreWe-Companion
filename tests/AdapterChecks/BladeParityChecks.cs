#nullable enable

using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class BladeParityChecks
{
    internal static void Live(int area)
    {
        using var session=SchicksalsklingeDosLive.Connect()??throw new InvalidOperationException("No single test game.");
        if(!session.TryRead(out var s)||s==null||s.Area!=area)throw new InvalidOperationException("No current map for "+area);
        var map=new LevelMap{Level=area,CustomWidth=s.Width,CustomHeight=16};
        SchicksalsklingeMap.Apply(map,s);
        if(!map.Tiles.Contains(s.Block)||map.PreviewFacing!=s.Facing)throw new InvalidOperationException("No party icon.");
        Console.WriteLine($"PASS LIVE {area}: {s.MapName(true)}, {s.X}/{s.Y}, {s.Facing}, {map.Tiles.Count} rendered, {map.Markers.Count} places.");
    }


    internal static void LiveSymbols(int area)
    {
        using var session=SchicksalsklingeDosLive.Connect()??throw new InvalidOperationException("No single test game.");
        if(!session.TryRead(out var s)||s==null||s.Area!=area)throw new InvalidOperationException("No current map for "+area);
        var map=new LevelMap{Level=area,CustomWidth=s.Width,CustomHeight=16};
        SchicksalsklingeMap.Apply(map,s);
        Console.WriteLine($"{s.MapName(true)} ({s.X},{s.Y}) {s.Facing}; flags={s.FeatureFlags:X}");
        if(area==1128)
            Console.WriteLine("Orc cave native doors: "+string.Join(", ",s.Tiles.Select((raw,i)=>(raw,i))
                .Where(e=>(e.raw>>4) is 1 or 2).Select(e=>$"{e.i%16},{e.i/16}={e.raw:X2}")));
        foreach(var (key,door) in map.CenteredTileDoors.OrderBy(p=>p.Key))
            Console.WriteLine($"{key/2%s.Width},{key/2/s.Width} axis={key%2} {door.State} locked={door.Locked}");
        foreach(var (edge,feature) in map.SavedWalls.OrderBy(p=>p.Key))
            Console.WriteLine($"{edge/4%s.Width},{edge/4/s.Width}:{edge%4} {feature}");
    }

    internal static void LiveQueue(string root,string edition,string plan)
    {
        if(edition is not ("DE" or "EN")||Path.GetFileName(Path.GetFullPath(root))!="Schicksalsklinge-Kartenpruefung")
            throw new ArgumentException("Only a dedicated test lab is allowed.");
        var queue=File.ReadAllLines(plan).Where(s=>s.Length>0).ToArray();
        using var session=SchicksalsklingeDosLive.Connect()??throw new InvalidOperationException("No single test game.");
        var target=Path.Combine(root,edition,edition=="DE"?"DSA1/START___.GAM":"START___.GAM");
        foreach(var code in queue)
        {
            if(!System.Text.RegularExpressions.Regex.IsMatch(code,@"^(T[0-9]{2}|D[0-9]{2}L[1-9])$"))throw new InvalidOperationException(code);
            int area=code[0]=='T'?int.Parse(code.AsSpan(1)):1000+int.Parse(code.AsSpan(1,2))*16+(code[4]-'1');
            var fixture=File.ReadAllBytes(Path.Combine(root,edition,"Fixtures",code+".GAM"));
            File.WriteAllBytes(target+".queue",fixture);
            File.Move(target+".queue",target,true);
            Console.WriteLine($"READY {edition} {code}");
            var until=DateTime.UtcNow.AddSeconds(35);
            SchicksalsklingeDosLive.Snapshot? observed=null;
            while(DateTime.UtcNow<until && session.IsOpen)
            {
                if(session.TryRead(out var s)&&s!=null&&s.Area==area &&
                   session.TryRead(out var s2)&&s2!=null&&s2.Area==area && s2.Block==s.Block)
                {
                    var map=new LevelMap{Level=area,CustomWidth=s.Width,CustomHeight=16};
                    SchicksalsklingeMap.Apply(map,s);
                    if(map.Tiles.Contains(s.Block)&&map.PreviewParty==s.Block&&map.PreviewFacing==s.Facing)
                    {
                        observed=s;break;
                    }
                }
                Thread.Sleep(150);
            }
            if(observed==null){Console.WriteLine($"TIMEOUT {edition} {code}");return;}
            var evidence=$"{edition},{code},{area},verified native live same DOSBox process {observed.Width}x16 pos {observed.X}/{observed.Y}";
            File.AppendAllText(Path.Combine(root,"Live-bestaetigt.csv"),evidence+Environment.NewLine);
            Console.WriteLine($"PASS {evidence}");
        }
    }

    internal static void Run(string root)
    {
        static void Check(bool f,string msg){if(!f)throw new InvalidOperationException(msg);}
        int count=0;
        foreach(var line in File.ReadLines(Path.Combine(root,"Kartenmatrix.csv")).Skip(1))
        {
            var c=line.Split(',');
            var b=File.ReadAllBytes(Path.Combine(root,c[0],"Fixtures",c[1]+".bin"));
            int N(int i)=>int.Parse(c[i],CultureInfo.InvariantCulture);
            bool en=c[0]=="EN";
            bool ok=en?SchicksalsklingeDosLive.DecodeEnglish(b,out var s):SchicksalsklingeDosLive.Decode(b,out s);
            Check(ok && s!=null && s.Area==(N(3)>0?1000+N(3)*16+N(4)-1:N(2))&&s.Width==N(5)&&s.X==N(6)&&s.Y==N(7),line);
            var map=new LevelMap{Level=s!.Area,CustomWidth=s.Width,CustomHeight=16};
            SchicksalsklingeMap.Apply(map,s);
            Check(map.Tiles.SetEquals(new[]{s.Block}),"Fog failure: "+line);
            count++;
        }
        Check(count==176,"Unexpected archive area count.");
        Console.WriteLine($"PASS {count} archive-backed model cases (not live loads).");
        Check(BladePasswordDocument.Find()!=null,"Original English PDF is missing.");
        Check(SchicksalsklingeGuide.Chapters.Length==9 &&
            SchicksalsklingeGuide.Chapters.All(c=>c.German.Length==c.English.Length && c.German.Length>=2 &&
                !c.German.SequenceEqual(c.English)),"Missing bilingual guide text.");
        Exception? error=null;
        var thread=new Thread(()=>{
            MainWindow? main=null;
            SternenschweifGuideWindow? guide=null;
            try
            {
                guide=new SternenschweifGuideWindow(false,1224,blade:true);
                Check(guide.SelectedChapter==1&&guide.DisplayedSteps[0].Contains("Dramosch"),"German chapter failed.");
                guide.SetLanguage(true);
                Check(guide.SelectedChapter==1&&guide.Title.StartsWith("Blade of Destiny")&&
                    guide.DisplayedSteps[0].StartsWith("Optional, but"),"English chapter failed.");
                main=new MainWindow(Path.Combine(Path.GetTempPath(),"Blade-Parity-"+Guid.NewGuid(),"settings.json"));
                T Find<T>(string name) where T:FrameworkElement=>(T)main.FindName(name);
                Check(main.FindName("SchickEnglishManualButton")==null && Find<Button>("GameOptionsButton").Visibility==Visibility.Collapsed,"Password help leaked without a matching game.");
                var data=File.ReadAllBytes(Path.Combine(root,"EN","Fixtures","D14L1.bin"));
                Check(SchicksalsklingeDosLive.DecodeEnglish(data,out var s)&&s!=null,"Missing fortress snapshot.");
                main.ApplySchicksalsklingeFrame(s!);
                Check(Find<Button>("SchickWalkthroughButton").Visibility==Visibility.Visible &&
                    Find<Button>("SchickEnglishPasswordButton").Visibility==Visibility.Visible &&
                    main.FindName("SchickEnglishManualButton")==null,"Guide menu parity.");
            }
            catch(Exception e){error=e;}
            finally{guide?.Close();main?.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Guide acceptance failed.",error);
        Console.WriteLine("PASS 9 bilingual chapters, language swap, contextual menu and original English password PDF.");
    }
}

