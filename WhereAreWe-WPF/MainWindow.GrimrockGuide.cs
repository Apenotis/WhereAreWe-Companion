#nullable enable
using System.Windows;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private GrimrockOneGuideWindow? grimrockOneGuide;
    private bool grimrockOneGuideEnglish,grimrockGuideSequel;
    private int? grimrockOneGuideFloor;
    private DispatcherTimer? grimrockOnePing;
    private int? GrimrockOneHelpLevel => grimrockAutomatic && grimrockLive is {SecondGame:false} sample &&
        Overview.Map is {Grimrock:true,Grimrock2:false} map && map.Level==sample.Level &&
        GrimrockOneGuide.Matches(sample.Level,sample.Title) ? sample.Level : null;

    private int? GrimrockTwoHelpLevel => grimrockAutomatic && grimrockLive is {SecondGame:true} sample &&
        Overview.Map is {Grimrock:true,Grimrock2:true} map && map.Level==sample.Level &&
        GrimrockTwoGuide.Matches(sample.Level,sample.Title) ? sample.Level : null;

    private void OpenGrimrockOneWalkthrough(object sender,RoutedEventArgs args)
    {
        if((GrimrockOneHelpLevel??GrimrockTwoHelpLevel) is not int level)return;
        if(grimrockOneGuide!=null){RestoreHelpWindow(grimrockOneGuide);return;}
        grimrockOneGuideEnglish=settings.EnglishUi;
        grimrockGuideSequel=GrimrockTwoHelpLevel.HasValue;
        var window=new GrimrockOneGuideWindow(grimrockOneGuideEnglish,level,grimrockGuideSequel){Owner=this};
        grimrockOneGuide=window;
        grimrockOneGuideFloor=level;
        window.Closed+=(_,_)=>{grimrockOneGuide=null;grimrockOneGuideFloor=null;};
        window.Show();
    }
    private void UpdateGrimrockOneGuide(string? profile)
    {
        var sequel=profile==GrimrockTwoGuide.Profile;
        var floor=sequel?GrimrockTwoHelpLevel:GrimrockOneHelpLevel;
        var active=(sequel || profile==GrimrockOneGuide.Profile) && floor.HasValue;
        GrimrockOneGameOptions.Visibility=active?Visibility.Visible:Visibility.Collapsed;
        GrimrockOneHintsButton.Content=Ui("Rätselhinweise","Puzzle hints");
        GrimrockOneWalkthroughButton.Content=Ui("Lösungsweg (Spoiler)","Walkthrough (spoilers)");
        if(!active || grimrockGuideSequel!=sequel || grimrockOneGuideEnglish!=settings.EnglishUi)
            grimrockOneGuide?.Close();
        else if(grimrockOneGuide is {} guide && floor!=grimrockOneGuideFloor)
        {
            grimrockOneGuideFloor=floor;
            guide.SetLevel(floor!.Value);
        }
        GrimrockOneNoteStatus.Visibility=active?Visibility.Visible:Visibility.Collapsed;
        UpdateGrimrockOneNoteControls(active);
        if(!active)grimrockOnePing?.Stop();
    }

    internal static int? GrimrockOneHintTile(LevelMap map,string? anchor)
    {
        if(map is not {Grimrock:true,Grimrock2:false,Width:32,Height:32} ||
            !GrimrockOneGuide.Matches(map.Level,map.Title))return null;
        // Exact approach squares from the stock campaign. The entrance was also
        // played live. Later anchors require the original wall, inscription or plate
        // on a tile the native automap already considers explored.
        var (floor,x,y,side)=anchor switch
        {
            "TorchGate" => (1,2,4,0),
            "EntrancePlate" => (1,11,6,0),
            "StoneFace" => (1,10,13,0),
            "Pillar" => (3,11,24,0), // Southern holder on the central pillar, not the exit inscription.
            "BeastGardens" => (4,8,6,0),
            "ChamberOfPits" => (5,7,10,3),
            "HallsOfFire" => (6,9,17,2),
            "OuterSanctum" => (9,30,20,0),
            "TombOfDesigners" => (11,17,26,0),
            "PrisonApproach" => (12,22,22,3),
            _ => (0,0,0,0)
        };
        int tile=y*32+x;
        if(floor!=map.Level || !map.Tiles.Contains(tile))return null;
        bool verified=anchor switch
        {
            "Pillar" => map.SavedEdges.GetValueOrDefault(tile*4)==DungeonEdge.Wall,
            "TorchGate" => map.SavedEdges.GetValueOrDefault(tile*4) is DungeonEdge.Door or DungeonEdge.DoorOpen,
            "EntrancePlate" => map.SavedFloors.GetValueOrDefault(tile)==DungeonTileFeature.PressurePlate,
            _ => map.SavedWalls.GetValueOrDefault(tile*4+side)==DungeonWallFeature.Inscription
        };
        return verified?tile:null;
    }

    internal static int? GrimrockTwoHintTile(LevelMap map,string? anchor)
    {
        const int tile=17*32+29;
        return anchor=="CaveChain" && map is {Grimrock2:true,Level:32,Width:32,Height:32} &&
            GrimrockTwoGuide.Matches(map.Level,map.Title) && map.Tiles.Contains(tile) &&
            map.SavedWalls.GetValueOrDefault(tile*4+2)==DungeonWallFeature.PullChain ? tile : null;
    }

    private bool MarkGrimrockOneHint(ArkaniaHintsWindow.Topic topic)
    {
        grimrockOnePing?.Stop();
        Overview.ClearArkaniaHint();
        var sequel=GrimrockTwoHelpLevel.HasValue;
        if((GrimrockOneHelpLevel??GrimrockTwoHelpLevel) is not int level || topic.LandmarkArea!=level ||
            Overview.Map is not {} map || (sequel?GrimrockTwoHintTile(map,topic.Landmark):GrimrockOneHintTile(map,topic.Landmark)) is not int tile ||
            !Overview.MarkArkaniaHint(map,tile,topic.Landmark switch {"Pillar"=>0,"CaveChain"=>2,_=>-1}))return false;
        StopFollowing();
        Overview.CenterTile(tile);
        if(grimrockOnePing==null)
        {
            grimrockOnePing=new DispatcherTimer{Interval=TimeSpan.FromSeconds(4)};
            grimrockOnePing.Tick+=(_,_)=>{grimrockOnePing.Stop();Overview.ClearArkaniaHint();};
        }
        grimrockOnePing.Start();
        return true;
    }
}
