#nullable enable
using System.Windows;
using WhereAreWe.EyeOfTheBeholder;
using static WhereAreWe.Wpf.RivaDosLive;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private RivaDosLive? riva;
    private Snapshot? rivaLast;
    private byte[]? rivaShownFog;
    private readonly RivaCityVision rivaVision=new();
    private readonly Dictionary<int,System.Windows.Media.Imaging.BitmapSource> rivaArtwork=new();
    private readonly Dictionary<int,Snapshot> rivaVisited=new();
    private DateTime rivaSeen;
    private long rivaRetryAfter;
    private RivaCityLandmarks.Place[] rivaPlaces=[];
    private bool RivaLiveMode=>rivaLast!=null;

    private void AcceptRiva(RivaDosLive connection)
    {
        riva=connection;
        rivaRetryAfter=Environment.TickCount64+8000;
        Refresh();
    }

    private bool PollRiva()
    {
        if(riva==null||demo||(imported!=null&&!RivaLiveMode))return false;
        if(riva.TryRead(out var frame)&&frame!=null)
        {
            rivaRetryAfter=Environment.TickCount64+8000;
            bool noteChange=riva.ObserveCheckpoint(frame) is {} receipt && ApplyRivaNoteReceipt(receipt);
            ApplyRivaFrame(frame,notesChanged:noteChange);
            return true;
        }
        // A pregame scan can find the DOS program before the live map is ready.
        // Retry an unproductive attachment; do not keep polling a stale startup address indefinitely.
        bool canReadWindow=riva.IsOpen;
        bool retry=canReadWindow && Environment.TickCount64>=rivaRetryAfter;
        if(canReadWindow && !retry && (!RivaLiveMode || DateTime.UtcNow-rivaSeen<=TimeSpan.FromSeconds(2)))
            return RivaLiveMode;
        bool hadMap=RivaLiveMode, disconnected=!canReadWindow || retry;
        if(disconnected)StopRiva();
        else
        {
            rivaLast=null;rivaArtwork.Clear();rivaVisited.Clear();
            rivaDirectory?.SetExplored([]);
        }
        if(hadMap)
        {
            CloseImportedLibrary();
            imported=null;
            selected=-1;
            StopFollowing();
            CloseFieldPanel();
            nextScan=default;
            UpdateLevels();
            Refresh();
        }
        else if(disconnected)Refresh();
        return false;
    }

    internal void ApplyRivaFrame(Snapshot frame,bool visibilityChanged=false,bool notesChanged=false)
    {
        rivaSeen=DateTime.UtcNow;
        var prior=rivaLast;
        var area=MapArea(frame.AreaId);
        if(area==null)return;
        // Do not retain pictures made under a different fog option.
        if(visibilityChanged)
        {
            CloseImportedLibrary();
            imported=null;rivaArtwork.Clear();rivaVisited.Clear();
            prior=null;
        }
        bool fresh=prior?.AreaId!=frame.AreaId;
        if(fresh)
        {
            rivaVision.Reset();
            rivaShownFog=null;
            session?.Dispose();session=null;
            live=false;position=null;
            StopFollowing();
            selected=-1;
            CloseFieldPanel();
            if(prior is {} previous && imported?.GetValueOrDefault(previous.Level) is {} oldMap)
            {
                oldMap.PreviewParty=-1;
                rivaVisited[previous.Level]=previous;
            }
            imported??=new();
            if(!imported.ContainsKey(area.Level))
            {
                var city=new LevelMap{Level=area.Level,CustomWidth=GridSize,CustomHeight=GridSize,Title=area.English,GermanTitle=area.German}
                    .WithPersonalNotes(Profile,Title);
                RestoreNotes(NoteStore(city),area.Level,city);
                imported[area.Level]=city;
            }
            Levels.IsEnabled=true;
        }
        var map=imported![area.Level];
        rivaLast=frame;
        map.PreviewParty=frame.Block;
        var precise=new Point(frame.X,frame.Y);
        if(visibilityChanged)rivaVision.Reset();
        var shown=rivaExpandedVision ? rivaVision.Update(frame) : frame.Fog;
        bool redrawFog=!ReferenceEquals(rivaShownFog,shown);
        rivaShownFog=shown;
        if(!fresh && !visibilityChanged && !notesChanged && !redrawFog && prior!=null && frame.SameTerrain(prior) && map.Tiles.Contains(frame.Block))
        {
            if(frame.X==prior.X&&frame.Y==prior.Y&&frame.Angle==prior.Angle)return;
            if(shownLevel==area.Level && Overview.TryRefreshPartyMarker(frame.Block,DungeonFacing.North,false,precise,RivaBearing(frame.Angle)))
                Status.Text=RivaStatus();
            else Refresh();
            return;
        }

        if(redrawFog)
        {
            if(riva?.ArtworkFor(frame.AreaId)?.MaskedImage(shown) is {} art)rivaArtwork[area.Level]=art;
            else rivaArtwork.Remove(area.Level);
        }
        if (fresh || !ReferenceEquals(prior?.Fog,frame.Fog))
        {
            rivaPlaces = frame.AreaId==0 ? riva?.Landmarks.Where(p=>RivaCityLandmarks.IsExplored(p,frame.Fog)).ToArray() ?? [] : [];
            rivaDirectory?.SetExplored(frame.AreaId==0 ? rivaPlaces : []);
        }
        BuildRivaMap(map,frame with {Fog=shown});
        if(fresh)UpdateLevels(visibilityChanged?0:SelectedMap());
        Refresh();
    }

    internal static void BuildRivaMap(LevelMap map,Snapshot frame)
    {
        map.Tiles.Clear();
        map.SavedEdges.Clear();
        bool Walkable(int x,int y)=>x>=0&&x<GridSize&&y>=0&&y<GridSize&&Cell(frame.Terrain,x,y)!=0;
        for(int p=0;p<frame.Fog.Length;p++)
        {
            byte mask=frame.Fog[p];
            if(mask==0)continue;
            int y=p/Stride, startX=p%Stride*4;
            for(int i=0;i<4;i++)
            {
                int x=startX+i;
                if((mask&(3<<(2*i)))==0||!Walkable(x,y))continue;
                int tile=y*GridSize+x;
                map.Tiles.Add(tile);
                if(!Walkable(x,y-1))map.SavedEdges[tile*4]=DungeonEdge.Wall;
                if(!Walkable(x+1,y))map.SavedEdges[tile*4+1]=DungeonEdge.Wall;
                if(!Walkable(x,y+1))map.SavedEdges[tile*4+2]=DungeonEdge.Wall;
                if(!Walkable(x-1,y))map.SavedEdges[tile*4+3]=DungeonEdge.Wall;
            }
        }
        map.Tiles.Add(frame.Block);
    }

    // Riva angles increase counterclockwise from north. Matched walking vectors
    // in the actual game at native angles 304, 282, 257 and 226 degrees.
    internal static double RivaBearing(ushort angle)=>-angle*(2*Math.PI/65536);

    private string RivaStatus()=>rivaLast is { } p && MapArea(p.AreaId) is { } area
        ? $"Live · DOSBox · {Ui(area.German,area.English)} · {p.X:0.0}, {p.Y:0.0}" : "";

    private void StopRiva()
    {
        ResetRivaNotes();
        riva?.Dispose();riva=null;rivaLast=null;rivaSeen=default;
        rivaArtwork.Clear();rivaVisited.Clear();rivaPlaces=[];
        rivaVision.Reset();rivaShownFog=null;
        rivaDirectory?.Close();
        rivaHelp?.Close();
        rivaWalkthrough?.Close();
    }
}
