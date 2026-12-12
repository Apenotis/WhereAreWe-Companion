#nullable enable
using System.Windows;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private UnderkeepGuideWindow? underkeepGuideWindow;
    private bool underkeepGuideEnglish;
    private bool UnderkeepHelpActive => underkeepAutomatic && underkeepPosition is {} sample &&
        Overview.Map is {Underkeep:true} map && map.Level==underkeepLiveLevel &&
        map.UnderkeepLevelName==sample.LevelName;

    private void OpenUnderkeepGuide(object sender,RoutedEventArgs args)
    {
        if(!UnderkeepHelpActive)return;
        if(underkeepGuideWindow is {} existing){RestoreHelpWindow(existing);return;}
        underkeepGuideEnglish=settings.EnglishUi;
        var window=new UnderkeepGuideWindow(underkeepGuideEnglish,underkeepPosition?.LevelName){Owner=this};
        underkeepGuideWindow=window;
        window.Closed+=(_,_)=>underkeepGuideWindow=null;
        window.Show();
    }
    private void UpdateUnderkeepGuide(string? profile)
    {
        bool active=profile==UnderkeepGuide.Profile && UnderkeepHelpActive;
        UnderkeepGuideOptions.Visibility=active?Visibility.Visible:Visibility.Collapsed;
        UnderkeepHintsButton.Visibility=active && UnderkeepGuide.AreaId(underkeepPosition?.LevelName) is int area &&
            UnderkeepGuide.Hints.Any(t=>t.Areas.Contains(area)) ? Visibility.Visible:Visibility.Collapsed;
        UnderkeepHintsButton.Content=Ui("Gebietshinweise","Area hints");
        UnderkeepWalkthroughButton.Content=Ui("Lösungsweg (Spoiler)","Walkthrough (spoilers)");
        if(!active || settings.EnglishUi!=underkeepGuideEnglish)underkeepGuideWindow?.Close();
    }
    internal static int? UnderkeepHintTile(LevelMap map,string? landmark)
    {
        (string Area,int X,int Y) point=landmark switch
        {
            "MausoleumChest"=>("Mausoleum_3_2",5,-2),
            "UndertowerStair"=>("Tower_Level1",11,-3),
            _=>("",0,0)
        };
        if(!map.Underkeep || point.Area.Length==0 || point.Area!=map.UnderkeepLevelName)return null;
        int x=point.X-map.OriginX,y=point.Y-map.OriginY;
        if(x<0 || y<0 || x>=map.Width || y>=map.Height)return null;
        int tile=y*map.Width+x;
        if(!map.Tiles.Contains(tile))return null;
        return landmark switch
        {
            "MausoleumChest" when map.UnderkeepLandmarks.GetValueOrDefault(tile)==UnderkeepDetail.Chest=>tile,
            "UndertowerStair" when map.Floor(tile)==DungeonTileFeature.StairsDown=>tile,
            _=>null
        };
    }
    private bool MarkUnderkeepHint(ArkaniaHintsWindow.Topic topic)
    {
        Overview.ClearArkaniaHint();
        if(!UnderkeepHelpActive || UnderkeepGuide.AreaId(underkeepPosition?.LevelName)!=topic.LandmarkArea ||
            Overview.Map is not {} map || UnderkeepHintTile(map,topic.Landmark) is not int tile ||
            !Overview.MarkArkaniaHint(map,tile))return false;
        StopFollowing();Overview.CenterTile(tile);
        return true;
    }
}
