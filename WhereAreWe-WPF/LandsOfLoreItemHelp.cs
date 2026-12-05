#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace WhereAreWe.Wpf;

internal sealed class LandsOfLoreItemHelp : Window
{
    private readonly LandsOfLoreItems.Entry[] entries;
    private readonly IReadOnlyDictionary<int,BitmapSource> icons;
    private readonly TextBox query=new(){Name="LoreItemQuery",Margin=new Thickness(0,0,8,7),Padding=new Thickness(6,5,6,5)};
    private readonly TextBlock status=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};
    private readonly StackPanel rows=new();
    private readonly ComboBox language=new(){Width=105};
    private readonly DispatcherTimer? liveTimer;
    private readonly Func<int[]?>? liveRead;
    private readonly CheckBox catalog=new(){Foreground=Brushes.WhiteSmoke,Margin=new Thickness(10,4,0,4)};
    private readonly ScrollViewer scroll;
    private HashSet<int>? inventory;
    private bool English=>language.SelectedIndex==1;
    private string Ui(string german,string english)=>English?english:german;

    internal LandsOfLoreItemHelp(LandsOfLoreItems.Entry[] entries,int[]? items,bool english,IReadOnlyDictionary<int,BitmapSource>? icons=null,Func<int[]?>? liveRead=null)
    {
        this.entries=entries;
        this.icons=icons??new Dictionary<int,BitmapSource>();
        this.liveRead=liveRead;
        inventory=items?.ToHashSet();
        Width=Math.Min(668,SystemParameters.WorkArea.Width);Height=Math.Min(575,SystemParameters.WorkArea.Height*.88);
        MinWidth=325;MinHeight=265;WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        Background=new SolidColorBrush(Color.FromRgb(16,25,31));Foreground=Brushes.WhiteSmoke;
        FontFamily=new FontFamily("Segoe UI");FontSize=14;
        var body=new DockPanel{Margin=new Thickness(16),LastChildFill=true};
        var top=new StackPanel();DockPanel.SetDock(top,Dock.Top);body.Children.Add(top);
        var filter=new DockPanel();DockPanel.SetDock(language,Dock.Right);
        language.Items.Add("Deutsch");language.Items.Add("English");language.SelectedIndex=english?1:0;
        filter.Children.Add(language);filter.Children.Add(query);top.Children.Add(filter);
        var buttons=new WrapPanel{Margin=new Thickness(0,0,0,8)};
        buttons.Children.Add(catalog);top.Children.Add(buttons);top.Children.Add(status);
        scroll=new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        body.Children.Add(scroll);Content=body;
        query.TextChanged+=(_,_)=>Refresh();
        language.SelectionChanged+=(_,_)=>Refresh();
        catalog.Click+=(_,_)=>Refresh();
        if(liveRead!=null)
        {
            liveTimer=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromMilliseconds(550)};
            liveTimer.Tick+=(_,_)=>ReadLive();
            Loaded+=(_,_)=>{ReadLive();liveTimer.Start();};
            Closed+=(_,_)=>liveTimer.Stop();
        }
        Loaded+=(_,_)=>query.Focus();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
        Refresh();
    }

    internal void SetLanguage(bool english)
    {
        language.SelectedIndex=english?1:0;
    }

    internal void ReadLive()
    {
        if(liveRead==null)return;
        var next=liveRead();
        if(next==null ? inventory==null : inventory?.SetEquals(next)==true)return;
        inventory=next?.ToHashSet();
        Refresh(resetScroll:false);
    }

    internal LandsOfLoreItems.Entry[] Results(string text,bool all)
    {
        string q=text.Trim();
        if(!all&&inventory==null&&q.Length<2)return [];
        return entries.Where(i=>(all||inventory==null||inventory.Contains(i.Id))&&LandsOfLoreItems.Matches(i,q))
            .GroupBy(i=>(i.German,i.English,i.Type,i.Script,i.Might,i.Skill,i.Protection,i.Flags,i.SpriteIndex,Effect:LandsOfLoreVerifiedEffects.Describe(i,false)))
            .Select(g=>g.First()).OrderBy(i=>English?i.English:i.German,StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    private void Refresh(bool resetScroll=true)
    {
        Title=Ui("Lands of Lore · Gegenstandslexikon","Lands of Lore · Item guide");
        query.ToolTip=Ui("Nach deutschem oder englischem Namen suchen","Search by German or English name");
        System.Windows.Automation.AutomationProperties.SetName(query,Ui("Gegenstand suchen","Search items"));
        catalog.Content=Ui("Kompletten Katalog anzeigen (Spoiler)","Show full catalog (spoilers)");
        bool all=catalog.IsChecked==true;
        var results=Results(query.Text,all);
        status.Text=!all&&liveRead!=null
            ? inventory!=null ? Ui($"Live-Inventar der geladenen Partie: {results.Length} Treffer.",$"Live inventory of the loaded game: {results.Length} matches.")
                : Ui("Live-Inventar derzeit nicht verf\u00fcgbar. Du kannst weiterhin nach Gegenst\u00e4nden suchen.","Live inventory is currently unavailable. You can still search for items.")
            : inventory!=null&&!all
            ? Ui($"Inventar und Ausrüstung: {results.Length} Treffer aus dem geladenen Spielstand.",
                 $"Inventory and equipment: {results.Length} matches from the loaded save.")
            : all?Ui($"{results.Length} Treffer im vollständigen Katalog.",$"{results.Length} matches in the complete catalog.")
                 : Ui("Suche den Namen eines Fundstücks.",
                      "Look up a found item's name.");
        rows.Children.Clear();
        foreach(var i in results)
        {
            string primary=English?i.English:i.German, other=English?i.German:i.English;
            var card=new StackPanel();
            void Add(string text,bool title=false)=>card.Children.Add(new TextBlock{Text=text,TextWrapping=TextWrapping.Wrap,
                Foreground=title?Brushes.WhiteSmoke:new SolidColorBrush(Color.FromRgb(200,218,224)),
                FontWeight=title?FontWeights.SemiBold:FontWeights.Normal,Margin=new Thickness(0,title?0:3,0,0)});
            Add(primary,true);
            string stats=LandsOfLoreItems.Stats(i,English);
            Add(LandsOfLoreItems.Category(i,English)+(primary==other?"":" · "+other)+(stats.Length==0?"":" · "+stats));
            Add(LandsOfLoreItems.Effect(i,English));
            var line=new DockPanel{LastChildFill=true};
            if(icons.TryGetValue(i.SpriteIndex,out var original))
            {
                var image=new Image{Source=original,Width=60,Height=60,Stretch=Stretch.Uniform,
                    VerticalAlignment=VerticalAlignment.Center,ToolTip=primary,SnapsToDevicePixels=true};
                RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
                var tile=new Border{Child=image,Width=68,MinHeight=68,CornerRadius=new CornerRadius(5),
                    Background=new SolidColorBrush(Color.FromRgb(19,31,37)),Margin=new Thickness(0,0,10,0)};
                DockPanel.SetDock(tile,Dock.Left);line.Children.Add(tile);
                card.VerticalAlignment=VerticalAlignment.Center;
            }
            line.Children.Add(card);
            rows.Children.Add(new Border{Child=line,CornerRadius=new CornerRadius(5),Padding=new Thickness(9),
                Background=new SolidColorBrush(Color.FromRgb(35,52,62)),Margin=new Thickness(0,0,4,7)});
        }
        if(results.Length==0 && (all||inventory!=null||query.Text.Trim().Length>=2))
            rows.Children.Add(new TextBlock{Text=Ui("Keine passenden Gegenstände.","No matching items.")});
        if(resetScroll)scroll.ScrollToTop();
    }
}

