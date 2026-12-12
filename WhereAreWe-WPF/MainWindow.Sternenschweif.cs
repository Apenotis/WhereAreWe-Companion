#nullable enable
using WhereAreWe.EyeOfTheBeholder;
using static WhereAreWe.Wpf.SternenschweifDosLive;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private SternenschweifDosLive? star;
    private Snapshot? starLast;
    private DateTime starSeen;
    private bool StarLiveMode=>starLast!=null;

    private bool PollSternenschweif()
    {
        if(star==null || demo || (imported!=null && !StarLiveMode))return false;
        if(star.TryRead(out var frame) && frame!=null)
        {
            bool noteChange=star.ObserveCheckpoint(frame) is {} receipt && ApplyStarNoteReceipt(receipt);
            ApplySternenschweifFrame(frame,noteChange);
            return true;
        }
        if(star.IsOpen && (!StarLiveMode || DateTime.UtcNow-starSeen<=TimeSpan.FromSeconds(2)))
            return StarLiveMode;
        bool hadMap=StarLiveMode;
        bool disconnected=!star.IsOpen;
        if(disconnected)StopSternenschweif();
        else starLast=null;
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

    internal void ApplySternenschweifFrame(Snapshot frame,bool notesChanged=false)
    {
        starSeen=DateTime.UtcNow;
        bool fresh=starLast?.Area!=frame.Area;
        var area=frame.Area;
        if(fresh)
        {
            starHelp?.UpdateNativeAliases(star?.SpellMenuNames);
            session?.Dispose();session=null;
            live=false;position=null;
            StopFollowing();
            selected=-1;
            CloseFieldPanel();
            if(starLast is {} previous && imported?.GetValueOrDefault(previous.Area.Id) is {} priorMap)
                priorMap.PreviewParty=-1;
            imported??=new();
            Levels.IsEnabled=true;
            if(!imported.ContainsKey(area.Id))
            {
                var start=new LevelMap{Level=area.Id,CustomWidth=area.Width,
                    CustomHeight=area.Height,Title=area.English,GermanTitle=area.German}
                    .WithPersonalNotes(Profile,SternenschweifDosLive.Title);
                RestoreNotes(NoteStore(start),area.Id,start);
                imported[area.Id]=start;
            }
        }
        var map=imported![area.Id];
        var prior=starLast;
        starLast=frame;
        map.PreviewParty=frame.Block;
        map.PreviewFacing=frame.Facing??DungeonFacing.North;
        if(!fresh && !notesChanged && prior!=null && frame.SameMap(prior))
        {
            if(frame.Block==prior.Block && frame.Facing==prior.Facing)return;
            if(shownLevel==area.Id && Overview.TryRefreshPartyMarker(frame.Block,map.PreviewFacing,frame.Facing==null))
                Status.Text=StarStatus();
            else Refresh();
            return;
        }

        BuildSternenschweifMap(map,frame);
        if(fresh)UpdateLevels(SelectedMap());
        Refresh();
    }

    internal static void BuildSternenschweifMap(LevelMap map,Snapshot frame)
    {
        int W=frame.Area.Width,H=frame.Area.Height;
        bool forge=frame.Area==Forge;
        bool town=frame.Area.Id<1000;
        map.Tiles.Clear();
        map.SavedEdges.Clear();
        map.SavedWalls.Clear();
        map.SavedFloors.Clear();
        map.Markers.Clear();

        bool Passable(int x,int y)
        {
            if(x<0||x>=W||y<0||y>=H)return false;
            int kind=frame.Map[(y*W+x)*2];
            if (forge) return kind is not (0 or 0x0b or 0x0d);
            return kind!=0 && (!town || kind is not (>=222 and <=227));
        }

        for(int y=0;y<H;y++)
        for(int x=0;x<W;x++)
        {
            int tile=y*W+x;
            if(frame.Seen[tile]==0 || (!Passable(x,y)&&tile!=frame.Block))continue;
            map.Tiles.Add(tile);
            // Kvirasim's verified subset of names in the original SUBLOCS table.
            if(frame.Area==Town && frame.Map[tile*2+1] is 1 or 2 or 3 or 4 or 5 or 6 or 7)
                map.Markers[tile]=frame.Map[tile*2+1] switch {1=>"Te",2 or 3 or 4=>"In",5=>"He",_=>"St"};
            if(!Passable(x,y-1))map.SavedEdges[tile*4]=DungeonEdge.Wall;
            if(!Passable(x+1,y))map.SavedEdges[tile*4+1]=DungeonEdge.Wall;
            if(!Passable(x,y+1))map.SavedEdges[tile*4+2]=DungeonEdge.Wall;
            if(!Passable(x-1,y))map.SavedEdges[tile*4+3]=DungeonEdge.Wall;
        }
        if(forge)SternenschweifForgeSymbols.Apply(map,frame);
        SternenschweifForgeSymbols.ApplyVerifiedStair(map,frame);
    }

    private string StarStatus()=>starLast is { } frame
        ? $"Live · DOSBox · {Ui(frame.Area.German,frame.Area.English)} · {Ui("Feld","Tile")} {frame.X}, {frame.Y}" + (frame.Facing==null ? Ui(" · ohne Blickrichtung"," · no facing") : "") : "";

    private void StopSternenschweif()
    {
        ResetStarNotes();
        if(!closed)starHelp?.UpdateNativeAliases(null);
        star?.Dispose();star=null;starLast=null;starSeen=default;
    }
}

