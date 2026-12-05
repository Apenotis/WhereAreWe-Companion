
#nullable enable
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

// The city directory uses the player's installed game data, not the fan map, its numbering, or prose.
internal sealed class RivaCityDirectory : Window
{
    private readonly bool english;
    private readonly RivaCityLandmarks.Place[] places;
    private readonly Action<RivaCityLandmarks.Place> jump;
    private readonly TextBox search = new();
    private readonly ComboBox categories = new();
    private readonly CheckBox all = new();
    private readonly TextBlock status = new();
    private readonly StackPanel rows = new();
    private HashSet<int> explored = [];
    internal int RowCount => rows.Children.Count;

    internal static string Category(string kind,bool en)=>kind switch
    {
        "temple"=>en?"Temple":"Tempel",
        "inn"=>en?"Inn":"Herberge",
        "tavern"=>en?"Tavern":"Taverne",
        "smith"=>en?"Smithy":"Schmiede",
        "healer"=>en?"Healer & herbs":"Heilung & Kräuter",
        "gate"=>en?"City gate":"Stadttor",
        "shop"=>en?"Shop & services":"Handel & Dienste",
        _=>en?"Public building":"Öffentliches Gebäude"
    };

    internal static RivaCityLandmarks.Place[] Filter(IEnumerable<RivaCityLandmarks.Place> source,
        HashSet<int> discovered,bool allPlaces,string? kind,string query,bool en)
    {
        var compare=CultureInfo.GetCultureInfo("de-DE").CompareInfo;
        bool Match(string s)=>compare.IndexOf(s,query.Trim(),CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace)>=0;
        return source.Where(p=>(allPlaces||discovered.Contains(p.Id)) && (kind==null||p.Kind==kind) &&
            (Match(p.Name)||Match(Category(p.Kind,en))))
            .OrderBy(p=>Category(p.Kind,en),StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(p=>p.Name,StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    private string T(string de,string en)=>english?en:de;

    internal static string? Note(RivaCityLandmarks.Place p,bool english)
    {
        string T(string de,string en)=>english?en:de;
        return p.Id switch
        {
            6 => T("Anlaufstelle f\u00fcr den Auftrag am Boronsacker.", "Ask here about the quest at Boron's Field."),
            25 => T("Elaja Karbeck gibt Auskunft \u00fcber Riva.", "Elaja Karbeck tells you about Riva."),
            22 => T("Der Geweihte wei\u00df etwas \u00fcber den Wachturm.", "The priest knows something about the watchtower."),
            30 => T("Bei ihr bekommst du eine Stadtkarte.", "You can get a city map here."),
            18 or 37 => T("Hier findest du Heilkunde und Kr\u00e4uter.", "Look here for healing services and herbs."),
            _ when p.Kind=="gate" => T("Ein Ausgang aus Riva.", "An exit from Riva."),
            _ => null
        };
    }

    internal RivaCityDirectory(bool english,RivaCityLandmarks.Place[] places,Action<RivaCityLandmarks.Place> jump)
    {
        (this.english,this.places,this.jump)=(english,places,jump);
        Title=T("Riva: Ortsverzeichnis","Riva: City directory");
        Width=535;Height=590;MinWidth=325;MinHeight=300;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        Background=new SolidColorBrush(Color.FromRgb(16,25,31));Foreground=Brushes.WhiteSmoke;
        FontFamily=new FontFamily("Segoe UI");FontSize=14;
        var root=new DockPanel{Margin=new Thickness(16),LastChildFill=true};
        var top=new StackPanel();
        DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        top.Children.Add(new TextBlock{Text=Title,FontSize=23,FontWeight=FontWeights.SemiBold});
        top.Children.Add(new TextBlock{Text=T("Suche nach Name oder Kategorie. Ein Klick auf einen entdeckten Ort zeigt ihn auf der Karte.",
            "Search by name or category. Select a discovered place to center it on your map."),
            TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,8)});
        search.ToolTip=T("Ortsname oder Kategorie","Place name or category");
        System.Windows.Automation.AutomationProperties.SetName(search,(string)search.ToolTip);
        top.Children.Add(search);
        categories.Margin=new Thickness(0,6,0,0);
        categories.Items.Add(new ComboBoxItem{Content=T("Alle Kategorien","All categories")});
        foreach(string kind in places.Select(p=>p.Kind).Distinct().OrderBy(k=>Category(k,english)))
            categories.Items.Add(new ComboBoxItem{Content=Category(kind,english),Tag=kind});
        categories.SelectedIndex=0;
        top.Children.Add(categories);
        all.Content=T("Auch unentdeckte Ortsnamen anzeigen","List undiscovered place names too");
        all.Foreground=Brushes.WhiteSmoke;all.Margin=new Thickness(0,8,0,0);
        all.ToolTip=T("Zeigt Namen im Verzeichnis, deckt aber keine Karte auf.","Lists names without revealing any part of the map.");
        top.Children.Add(all);
        status.Margin=new Thickness(0,7,0,5);status.TextWrapping=TextWrapping.Wrap;
        top.Children.Add(status);
        root.Children.Add(new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
        Content=root;
        search.TextChanged+=(_,_)=>Rebuild();
        categories.SelectionChanged+=(_,_)=>Rebuild();
        all.Checked+=(_,_)=>Rebuild();all.Unchecked+=(_,_)=>Rebuild();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
        Loaded+=(_,_)=>search.Focus();
        Rebuild();
    }

    internal void SetExplored(IEnumerable<RivaCityLandmarks.Place> visible)
    {
        var next=visible.Select(p=>p.Id).ToHashSet();
        if(explored.SetEquals(next))return;
        explored=next;Rebuild();
    }

    private void Rebuild()
    {
        var matches=Filter(places,explored,all.IsChecked==true,
            (categories.SelectedItem as ComboBoxItem)?.Tag as string,search.Text,english);
        rows.Children.Clear();
        status.Text=matches.Length==0
            ? T("Keine passenden Orte. Entdeckte Orte erscheinen, während du Riva erkundest.",
                 "No matching places. Discovered locations appear as you explore Riva.")
            : T($"{matches.Length} Orte", $"{matches.Length} places");
        foreach(var p in matches)
        {
            var known=explored.Contains(p.Id);
            var text=new StackPanel();
            text.Children.Add(new TextBlock{Text=p.Name,TextWrapping=TextWrapping.Wrap,FontWeight=FontWeights.SemiBold});
            text.Children.Add(new TextBlock{Text=Category(p.Kind,english)+(known?"":T(" · Nicht auf deiner Stadtkarte"," · Not on your city map")),
                TextWrapping=TextWrapping.Wrap});
            if(known)
            {
                if(Note(p,english) is { } note)
                    text.Children.Add(new TextBlock{Text=note,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,0)});
                var button=new Button{Content=text,HorizontalContentAlignment=HorizontalAlignment.Left,
                    Padding=new Thickness(8,4,8,4),Margin=new Thickness(0,0,0,4),
                    ToolTip=T("Auf der Karte zeigen","Show on map")};
                button.Click+=(_,_)=>jump(p);
                rows.Children.Add(button);
            }
            else rows.Children.Add(new Border{Child=text,Padding=new Thickness(8,4,8,4),Margin=new Thickness(0,0,0,4),
                Background=new SolidColorBrush(Color.FromRgb(35,52,62))});
        }
    }
}

