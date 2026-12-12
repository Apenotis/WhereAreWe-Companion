#if THORWAL_QA
#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class ThorwalDebugWindow : Window
{
    internal static LevelMap FullMap(SchicksalsklingeDosLive.Snapshot frame)
    {
        if(frame is not { Area:1, Dungeon:false })throw new ArgumentException("Thorwal is required.",nameof(frame));
        // Replace only the visited mask of a short-lived record. Do not copy
        // live notes or write the revealed tiles to exploration / saves.
        var revealed=new byte[frame.Visited.Length];
        Array.Fill(revealed,(byte)255);
        var map=new LevelMap{Level=1,CustomWidth=frame.Width,CustomHeight=16}
            .WithPersonalNotes(SchicksalsklingeDosLive.Profile);
        SchicksalsklingeMap.Apply(map,frame with { Visited=revealed });
        return map;
    }

    internal ThorwalDebugWindow(SchicksalsklingeDosLive.Snapshot frame,bool english)
    {
        Title=english?"Thorwal · Full map (debug)":"Thorwal · Gesamtkarte (Debug)";
        Width=1150; Height=780; MinWidth=460; MinHeight=320;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        Background=new SolidColorBrush(Color.FromRgb(25,34,41));
        var root=new DockPanel{Margin=new Thickness(12)};
        var header=new WrapPanel{Margin=new Thickness(0,0,0,6)};
        DockPanel.SetDock(header,Dock.Top);
        var canvas=new MapCanvas{Map=FullMap(frame),EnglishUi=english,
            ThorwalCityPlan=true,Theme=6,FitInset=24};
        canvas.SetWallPattern(WallPattern.SandstoneRelief,true);
        canvas.SetFloorPattern(FloorPattern.SandstoneSlabs);
        var classic=new RadioButton{Content=english?"Classic map":"Klassische Karte"};
        var sand=new RadioButton{Content=english?"Sand town plan":"Sand-Stadtplan"};
        var atlas=new RadioButton{Content=english?"Thorwal atlas":"Thorwal-Atlas"};
        var paved=new RadioButton{Content=english?"Paved town plan":"Pflaster-Stadtplan"};
        void SetPlan(bool city,bool detailed,bool stones=false)
        {
            canvas.ThorwalCityPlan=city;
            canvas.ThorwalAtlasPreview=detailed;
            canvas.ThorwalAtlasPaving=stones;
            canvas.InvalidateVisual();
        }
        classic.Checked+=(_,_)=>SetPlan(false,false);
        sand.Checked+=(_,_)=>SetPlan(true,false);
        atlas.Checked+=(_,_)=>SetPlan(true,true);
        paved.Checked+=(_,_)=>SetPlan(true,true,true);
        paved.IsChecked=true;
        foreach(var choice in new[]{classic,sand,atlas,paved})
        {
            choice.GroupName="ThorwalMapMode";
            choice.Foreground=Brushes.Gainsboro;
            choice.VerticalAlignment=VerticalAlignment.Center;
            choice.Margin=new Thickness(0,0,12,0);
            header.Children.Add(choice);
        }
        var fit=new Button{Content=english?"Fit map":"Einpassen",Padding=new Thickness(9,4,9,4),
            Margin=new Thickness(6,0,0,0)};
        fit.Click+=(_,_)=>canvas.Fit();
        header.Children.Add(fit);
        header.Children.Add(new TextBlock{Text=english?"Debug preview · Saves and exploration unchanged":
            "Debug-Vorschau · Spielstand und Erkundung bleiben unverändert",
            Foreground=Brushes.Gainsboro,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(10,4,0,4)});
        root.Children.Add(header);
        root.Children.Add(canvas);
        Content=root;
    }
}
#endif
