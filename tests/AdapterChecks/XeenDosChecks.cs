#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class XeenDosChecks
{
    internal static void Decode()
    {
        if (XeenSession.EditionFromTitle("Might and Magic IV: Clouds of Xeen (DOS/English)") != XeenSession.Edition.Clouds ||
            XeenSession.EditionFromTitle("Might and Magic V: Darkside of Xeen (DOS/English)") != XeenSession.Edition.Darkside ||
            XeenSession.EditionFromTitle("Might and Magic: World of Xeen (CD/DOS/English)") != XeenSession.Edition.World ||
            XeenSession.EditionFromTitle("Might and Magic IV: Clouds of Xeen (DOS/German)") != null ||
            XeenSession.MatchesSide(XeenSession.Edition.Clouds, 1) ||
            XeenSession.MatchesSide(XeenSession.Edition.Darkside, 0) ||
            !XeenSession.MatchesSide(XeenSession.Edition.Darkside, 1) ||
            !XeenSession.MatchesSide(XeenSession.Edition.World, 0))
            throw new InvalidOperationException("Standalone Xeen edition and side isolation.");
        const int party=351412-315479, side=329276-315479, mode=329712-315479;
        int[] row=[339188-315479,340972-315479,340080-315479,343648-315479];
        byte[] raw=new byte[DosBoxEobSession.XeenDosSession.SampleLength];
        DosBoxEobSession.XeenDosSession.GameMarker.CopyTo(raw);
        raw[party]=6;raw[party+1]=6;raw[party+10]=3;
        raw[party+11]=20;raw[party+12]=4;raw[party+13]=28;raw[party+19]=1;
        W(mode,0x19f6);
        W(row[0]+768,28);W(row[0]+772,109);W(row[1]+768,109);
        raw[row[1]+860+(4*16+4)/8]=0x08;
        if(!DosBoxEobSession.XeenDosSession.Decode(raw,out var p,out var map) ||
            p.Level!=28 || p.Block!=11*32+20 || p.Facing!=DungeonFacing.West || !map.WasVisited(p.Block))
            throw new InvalidOperationException("Failed Xeen DOS multi-quadrant map.");
        raw[side]=1;
        if(!DosBoxEobSession.XeenDosSession.Decode(raw,out p,out _) || p.Level!=284)
            throw new InvalidOperationException("Cloudside and Darkside must not share map IDs.");
        raw[party+19]=0;
        int exploredByte = row[1]+860+(4*16+4)/8;
        var level = new LevelMap { Level = 284 };
        if(!DosBoxEobSession.XeenDosSession.Decode(raw,out var start,out map) || !map.NativeVisitsAreCurrent)
            throw new InvalidOperationException("The live party tile validates the native mask without automap.");
        MainWindow.ApplyClassicVisitSnapshot(level,start,map,true,out _);
        raw[exploredByte]=0x0c; raw[party+11]=21;
        if(!DosBoxEobSession.XeenDosSession.Decode(raw,out var step,out map) || !map.NativeVisitsAreCurrent)
            throw new InvalidOperationException("Xeen DOS records exploration without automap.");
        MainWindow.ApplyClassicVisitSnapshot(level,step,map,true,out _);
        if(level.Tiles.Count!=2) throw new InvalidOperationException("The newly discovered tile is missing.");
        raw[exploredByte]=0x08; raw[party+11]=20;
        if(!DosBoxEobSession.XeenDosSession.Decode(raw,out var reload,out map) || !map.NativeVisitsAreCurrent)
            throw new InvalidOperationException("The loaded mask should be authoritative.");
        MainWindow.ApplyClassicVisitSnapshot(level,reload,map,true,out bool rewound);
        if(!rewound || !level.Tiles.SetEquals([start.Block]))
            throw new InvalidOperationException("Reload must discard later exploration without automap.");
        raw[exploredByte]=0;
        if(!DosBoxEobSession.XeenDosSession.Decode(raw,out _,out map) || map.NativeVisitsAreCurrent)
            throw new InvalidOperationException("Preserve tracked exploration when the native mask cannot be validated.");
        W(row[1]+768,0);
        if(DosBoxEobSession.XeenDosSession.Decode(raw,out _,out _))
            throw new InvalidOperationException("Reject a missing quadrant.");
        raw[party+13]=1;raw[party+11]=4;W(row[0]+768,1);raw[row[0]+781]=128;
        raw[row[0]+860+(4*16+4)/8]=0x08;
        if(!DosBoxEobSession.XeenDosSession.Decode(raw,out p,out map) || p.Level!=XeenSession.DarksideSurface ||
            map.SurfaceVisited?.Contains(p.Block)!=true)
            throw new InvalidOperationException("Wrong Darkside outdoor tile.");
        const int cdMode=332816-315479-3152,cdSide=332378-315479-3152;
        W(cdMode,0x19f6);raw[cdSide]=1;
        raw[0]=0;
        if(!DosBoxEobSession.XeenDosSession.Decode(raw,out p,out _,true) || p.Level!=XeenSession.DarksideSurface)
            throw new InvalidOperationException("The GOG CD runtime has distinct mode and side offsets.");
        W(cdMode,0);
        if(DosBoxEobSession.XeenDosSession.Decode(raw,out _,out _,true))
            throw new InvalidOperationException("The GOG CD menu must not produce a live map.");
        if(DosBoxEobSession.XeenDosSession.Decode(raw,out _,out _))
            throw new InvalidOperationException("Unrecognized runtime must be rejected.");
        CheckReferenceMapImport();
        Console.WriteLine("PASS Xeen DOS marker, two world sides, quadrant geometry, visit flags, outdoors and missing automap.");
        void W(int at,ushort value)=>BinaryPrimitives.WriteUInt16LittleEndian(raw.AsSpan(at),value);
    }

    private static void CheckReferenceMapImport()
    {
        static int Block(int x, int y) => (y - 1) * 32 + x - 1;
        static void Expect(LevelMap map, int block, int side, MmReferenceEdgeKind kind)
        {
            if (!map.MmReferenceEdges.TryGetValue(block * 4 + side, out var actual) || actual != kind)
                throw new InvalidOperationException($"Missing reference {kind} in map {map.Level} at {block}/{side}.");
        }

        var mm3 = MapBookImport.LoadMm3Maps();
        Expect(mm3[24], Block(11, 6), 2, MmReferenceEdgeKind.Portcullis);
        Expect(mm3[24], Block(11, 7), 0, MmReferenceEdgeKind.Portcullis);
        Expect(mm3[29], Block(16, 3), 2, MmReferenceEdgeKind.BashableWall);
        Expect(mm3[11], Block(15, 12), 0, MmReferenceEdgeKind.OneWay);
        Expect(mm3[Mm3DosMap.Overworld], Mm3DosMap.ToWorldBlock(41, Block(12, 1)), 2, MmReferenceEdgeKind.OneWay);

        var xeen = MapBookImport.LoadXeenMaps();
        Expect(xeen[67], Block(5, 4), 1, MmReferenceEdgeKind.Portcullis);
        Expect(xeen[378], Block(17, 17), 0, MmReferenceEdgeKind.OneWay);
        if (xeen[67].Edge(Block(3, 15), 1) != DungeonEdge.Door ||
            xeen[67].MmReferenceEdges.ContainsKey(Block(3, 15) * 4 + 1))
            throw new InvalidOperationException("Ordinary Xeen doors must not acquire a reference symbol.");

        var live = new LevelMap { Level = 67, Reference = xeen[67] };
        live.Tiles.Add(Block(5, 4));
        if (live.MmReferenceEdges.Count != 0)
            throw new InvalidOperationException("Static reference icons must not masquerade as live state.");
        Console.WriteLine("PASS MM III / Xeen reference import, joined surface directions, and separated live map.");
    }

    internal static void Watch(string logPath,int seconds,string preferences)
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                using var log=new StreamWriter(logPath) { AutoFlush=true };
                var window=new MainWindow(preferences);
                const BindingFlags Hidden=BindingFlags.Instance|BindingFlags.NonPublic;
                var position=typeof(MainWindow).GetField("position",Hidden)!;
                var session=typeof(MainWindow).GetField("session",Hidden)!;
                var overview=(MapCanvas)window.FindName("Overview");
                var status=(TextBlock)window.FindName("Status");
                var frame=new DispatcherFrame();
                var until=DateTime.UtcNow.AddSeconds(seconds);
                var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(160) };
                string previous="";
                timer.Tick+=(_,_) =>
                {
                    if(DateTime.UtcNow>=until){frame.Continue=false;return;}
                    string current=session.GetValue(window) is DosBoxEobSession.XeenDosSession &&
                        position.GetValue(window) is DungeonPosition p
                        ? $"{p.Level},{p.Block},{p.Facing},{overview.Map?.Tiles.Count},{status.Text}" : "waiting";
                    if(current!=previous){log.WriteLine(current);previous=current;}
                };
                window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                timer.Start(); Dispatcher.PushFrame(frame); timer.Stop(); window.Close();
            }
            catch(Exception ex){error=ex;}
        });
        thread.SetApartmentState(ApartmentState.STA); thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Xeen DOS automatic live test failed.",error);
    }
}
