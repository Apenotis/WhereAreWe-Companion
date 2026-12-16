#nullable enable
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private ArkaniaHintsWindow? arkaniaHints;
    private string? arkaniaHintProfile;
    private int? ArkaniaArea(string? profile)=>profile switch
    {
        SchicksalsklingeDosLive.Profile=>schickLast?.Area,
        SternenschweifDosLive.Profile=>starLast?.Area.Id,
        RivaDosLive.Profile=>rivaLast?.AreaId,
        GrimrockOneGuide.Profile=>GrimrockOneHelpLevel,
        GrimrockTwoGuide.Profile=>GrimrockTwoHelpLevel,
        UnderkeepGuide.Profile=>UnderkeepHelpActive ? UnderkeepGuide.AreaId(underkeepPosition?.LevelName) : null,
        _=>null
    };

    private void OpenArkaniaHints(object sender,RoutedEventArgs args)
    {
        var profile=ActiveGameOptionsProfile;
        if(profile==null || !ArkaniaHintsWindow.Catalog.ContainsKey(profile) || ArkaniaArea(profile) is not int area)return;
        if(arkaniaHints!=null && arkaniaHintProfile==profile){RestoreHelpWindow(arkaniaHints);return;}
        arkaniaHints?.Close();
        var window=new ArkaniaHintsWindow(profile,settings.EnglishUi,area,
            topic=>MarkArkaniaHint(profile,topic),Overview.ClearArkaniaHint,
            profile==RivaDosLive.Profile ? ShowRivaMazeRoute : null){Owner=this};
        arkaniaHintProfile=profile;
        arkaniaHints=window;
        window.Closed+=(_,_)=>{arkaniaHints=null;arkaniaHintProfile=null;Overview.ClearArkaniaHint();};
        window.Show();
    }
    private void UpdateArkaniaHintContext(string? profile)
    {
        var area=ArkaniaArea(profile);
        if(arkaniaHints!=null)
        {
            if(arkaniaHintProfile!=profile || area is null)arkaniaHints.Close();
            else arkaniaHints.UpdateContext(settings.EnglishUi,area);
        }
        StarHintsButton.Visibility=profile==SternenschweifDosLive.Profile && area.HasValue?Visibility.Visible:Visibility.Collapsed;
        SchickHintsButton.IsEnabled=profile==SchicksalsklingeDosLive.Profile && area.HasValue;
        RivaHintsButton.IsEnabled=profile==RivaDosLive.Profile && area.HasValue;
        StarHintsButton.Content=SchickHintsButton.Content=RivaHintsButton.Content=Ui("Gebietshinweise","Area hints");
    }
    private static int[] MatchMarker(LevelMap map,string marker)=>map.Markers
        .Where(p=>p.Value==marker && map.Tiles.Contains(p.Key)).Select(p=>p.Key).ToArray();

    private bool ShowRivaMazeRoute()
    {
        if(ActiveGameOptionsProfile!=RivaDosLive.Profile || rivaLast?.AreaId!=27)return false;
        OpenRivaWalkthrough(this,new RoutedEventArgs());
        return rivaWalkthrough?.ShowMazeRoute()==true;
    }

    private bool MarkArkaniaHint(string profile,ArkaniaHintsWindow.Topic topic)
    {
        if(profile==UnderkeepGuide.Profile)return MarkUnderkeepHint(topic);
        if(profile is GrimrockOneGuide.Profile or GrimrockTwoGuide.Profile)return MarkGrimrockOneHint(topic);
        Overview.ClearArkaniaHint();
        if(ActiveGameOptionsProfile!=profile || ArkaniaArea(profile) is not int area || !topic.Areas.Contains(area) ||
            imported==null || !imported.TryGetValue(profile==RivaDosLive.Profile?area+1:area,out var map) ||
            Overview.Map!=map || map.NoteProfile!=profile)return false;

        if(profile==SchicksalsklingeDosLive.Profile && topic.Landmark=="BladeInformer")
        {
            if(map.BladeInformerTile is not int house || !Overview.MarkArkaniaHint(map,house,allowBladeInformer:true))
                return false;
            StopFollowing();
            Overview.CenterTile(house);
            return true;
        }
        int[] candidates=profile switch
        {
            SchicksalsklingeDosLive.Profile when area==1 && topic.Landmark=="Zw" => MatchMarker(map,"Zw"),
            SchicksalsklingeDosLive.Profile when area==1048 && topic.Landmark=="SpiderChest" =>
                map.SavedWalls.GetValueOrDefault((11*16+9)*4+2)==WhereAreWe.EyeOfTheBeholder.DungeonWallFeature.Chest
                    ? [11*16+9] : [],
            SternenschweifDosLive.Profile when area==1 && topic.Landmark=="Te" => MatchMarker(map,"Te"),
            SternenschweifDosLive.Profile when area==SternenschweifDosLive.BingeForge && topic.Landmark=="BingeForgeStair" =>
                map.SavedFloors.GetValueOrDefault(SternenschweifForgeSymbols.ForgeStair)==WhereAreWe.EyeOfTheBeholder.DungeonTileFeature.StairsUp
                    ? [SternenschweifForgeSymbols.ForgeStair] : [],
            SternenschweifDosLive.Profile when area==1003 && topic.Landmark=="StarFinalPillarApproach" =>
                // F8 is the statue, not a walkable target. Mark its natively
                // tested approach square only after the actual group has seen it.
                map.Width==32 && map.Height==32 && map.Tiles.Contains(23*32+5) ? [23*32+5] : [],
            RivaDosLive.Profile when area==14 && topic.Landmark=="CryptExit" =>
                Overview.RivaPlaces.Where(p=>p is {Id:101,Kind:"stairs"})
                    .Select(p=>(int)p.Center.Y*RivaDosLive.GridSize+(int)p.Center.X)
                    .Where(map.Tiles.Contains).Distinct().ToArray(),
            RivaDosLive.Profile when area==0 && topic.Landmark=="Firun" =>
                rivaPlaces.Where(p=>p.Name.Contains("Firun",StringComparison.OrdinalIgnoreCase))
                    .Select(p=>(int)p.Center.Y*RivaDosLive.GridSize+(int)p.Center.X)
                    .Where(map.Tiles.Contains).Distinct().ToArray(),
            _=>[]
        };
        if(candidates.Length!=1 || !Overview.MarkArkaniaHint(map,candidates[0]))return false;
        StopFollowing();
        Overview.CenterTile(candidates[0]);
        return true;
    }
}
