
#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal sealed class RivaWalkthroughWindow : CompanionHelpWindow
{
    private readonly string? archive;
    private readonly bool english;
    private readonly ComboBox category=new(),chapter=new(),section=new();
    private readonly StackPanel pages=new();
    private readonly TextBlock languageNotice=new(){TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,0,0,8)};
    private readonly CheckBox originalText=new(){Content="Show German original",Foreground=Brushes.WhiteSmoke,Margin=new Thickness(0,0,0,6)};
    private bool ready;
    private readonly Dictionary<string,string> translation;
    internal (int Group,int Chapter,int Section) GuideSelection => (category.SelectedIndex,chapter.SelectedIndex,section.SelectedIndex);
    internal void RestoreSelection((int Group,int Chapter,int Section) state)
    {
        if(state.Group>=0 && state.Group<category.Items.Count)category.SelectedIndex=state.Group;
        if(state.Chapter>=0 && state.Chapter<chapter.Items.Count)chapter.SelectedIndex=state.Chapter;
        if(state.Section>=0 && state.Section<section.Items.Count)section.SelectedIndex=state.Section;
    }
    private readonly ScrollViewer scroll=new(){VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
    private readonly Expander map;
    private bool updating;
    private RivaWalkthrough.Section[] sections=[];
    private string T(string de,string en)=>english?en:de;

    internal RivaWalkthroughWindow(string? archive,bool english,int areaId,Action? chooseArchive=null)
    {
        this.archive=archive!=null && RivaWalkthrough.HasCompleteGuide(archive)?archive:null;
        this.english=english;
        translation=english && this.archive!=null ? RivaGuideTranslation.Load(this.archive) : [];
        Title=T("Schatten über Riva: Komplettlösung","Shadows over Riva: Walkthrough");
        Width=Math.Min(840,SystemParameters.WorkArea.Width);
        Height=Math.Min(790,SystemParameters.WorkArea.Height*.88);
        MinWidth=325;MinHeight=300;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;ShowInTaskbar=false;
        FontFamily=new FontFamily("Segoe UI");FontSize=14;
        var root=new DockPanel{Margin=new Thickness(16)};
        var top=new StackPanel();
        DockPanel.SetDock(top,Dock.Top);root.Children.Add(top);
        top.Children.Add(new TextBlock{Text=this.archive==null ? T("Companion-Kurzlösung","Companion short guide") :
            T("Komplettlösung","Walkthrough"),FontSize=23,FontWeight=FontWeights.SemiBold});
        top.Children.Add(new TextBlock{Text=T("Spoiler. Die Companion-Kurzlösung ist ohne Originalhilfe verfügbar.",
            "Spoilers. The Companion's short guide is available without the original hint book."),
            Foreground=Brushes.Khaki,Margin=new Thickness(0,4,0,9),TextWrapping=TextWrapping.Wrap});
        void AddCombo(ComboBox combo,string label)
        {
            System.Windows.Automation.AutomationProperties.SetName(combo,label);
            top.Children.Add(new TextBlock{Text=label});
            combo.Margin=new Thickness(0,2,0,6);top.Children.Add(combo);
        }
        AddCombo(category,T("Gebiet","Area"));AddCombo(chapter,T("Kapitel","Chapter"));AddCombo(section,T("Abschnitt","Section"));
        originalText.Visibility=english && this.archive!=null ? Visibility.Visible : Visibility.Collapsed;
        top.Children.Add(originalText);
        originalText.Checked+=(_,_)=>ReloadOriginalChoice();
        originalText.Unchecked+=(_,_)=>ReloadOriginalChoice();
        var body=new StackPanel();
        map=new Expander{Header=T("Nummerierte Originalkarte anzeigen (Spoiler)","Show original numbered map (spoilers)"),
            Foreground=Brushes.WhiteSmoke,Margin=new Thickness(0,0,0,10)};
        body.Children.Add(map);body.Children.Add(languageNotice);body.Children.Add(pages);
        scroll.Content=body;root.Children.Add(scroll);
        Content=root;
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
        if(this.archive==null)
        {
            map.Visibility=Visibility.Collapsed;
            if(chooseArchive!=null)
            {
                var choose=new Button { Content=T("Ausführliche Originalhilfe auswählen…","Choose the full original hint book…"),
                    HorizontalAlignment=HorizontalAlignment.Left, Margin=new Thickness(0,8,0,4), Padding=new Thickness(8,3,8,3) };
                choose.Click+=(_,_)=>chooseArchive();
                top.Children.Add(choose);
            }
        }
        var groups=RivaWalkthrough.Chapters.Select(c=>c.Group(english)).Distinct().ToArray();
        category.ItemsSource=groups;
        category.SelectionChanged+=(_,_)=>SelectCategory();
        chapter.SelectionChanged+=(_,_)=>SelectChapter();
        section.SelectionChanged+=(_,_)=>{if(!updating)RenderSection();};
        map.Expanded+=(_,_)=>LoadMap();
        var starting=RivaWalkthrough.ChapterForArea(areaId);
        category.SelectedItem=starting.Group(english);
        chapter.SelectedIndex=Array.FindIndex(chapter.Items.Cast<ComboBoxItem>().ToArray(),i=>ReferenceEquals(i.Tag,starting));
        ready=true;
    }

    private static TextBlock Text(string text)=>new(){Text=text,TextWrapping=TextWrapping.Wrap,LineHeight=21};
    private void SelectCategory()
    {
        if(category.SelectedItem is not string group)return;
        updating=true;
        chapter.ItemsSource=RivaWalkthrough.Chapters.Where(c=>c.Group(english)==group)
            .Select(c=>new ComboBoxItem{Tag=c,Content=c.Name(english)}).ToArray();
        chapter.SelectedIndex=0;
        updating=false;SelectChapter();
    }

    private void ReloadOriginalChoice()
    {
        if(!ready)return;
        int previous=section.SelectedIndex;
        SelectChapter();
        if(previous>=0 && previous<section.Items.Count)section.SelectedIndex=previous;
    }

    private void SelectChapter()
    {
        if(updating || (chapter.SelectedItem as ComboBoxItem)?.Tag is not RivaWalkthrough.Chapter item)return;
        map.IsExpanded=false;map.Content=null;
        sections=archive==null ? [] : RivaWalkthrough.ReadChapter(archive,item);
        if(english && sections.Length>0)
        {
            if(originalText.IsChecked==true)languageNotice.Text="German original.";
            else
            {
                sections=RivaGuideTranslation.ToEnglish(sections,translation,out bool translated);
                languageNotice.Text=translated
                    ? "Offline machine translation. Map labels remain in the original language."
                    : "";
                if(!translated)sections=[];
            }
        }
        else languageNotice.Text="";
        if(sections.Length==0)
        {
            sections=RivaCampaignGuide.Read(item,english);
            languageNotice.Text=T("Companion-Kurzlösung: die wichtigsten Schritte, ohne nummerierte Originalkarte.",
                "Companion short guide: key steps, without the numbered original map.");
            map.Visibility=Visibility.Collapsed;
        }
        else map.Visibility=Visibility.Visible;
        updating=true;
        section.ItemsSource=new[]{T("Ganzes Kapitel","Entire chapter")}
            .Concat(sections.Select(s=>s.Title.Length>0?s.Title:T("Überblick","Overview"))).ToArray();
        section.IsEnabled=sections.Length>0;section.SelectedIndex=0;
        updating=false;RenderSection();
    }

    internal bool ShowMazeRoute()
    {
        if(archive==null)return false;
        var maze=RivaWalkthrough.ChapterForArea(27);
        category.SelectedItem=maze.Group(english);
        chapter.SelectedIndex=Array.FindIndex(chapter.Items.Cast<ComboBoxItem>().ToArray(),
            item=>ReferenceEquals(item.Tag,maze));
        if(chapter.SelectedIndex<0)return false;
        map.Visibility=Visibility.Visible;
        map.IsExpanded=true;
        scroll.ScrollToTop();
        if(map.Content is not Image { Source: BitmapSource bitmap })return map.Content is Viewbox;
        if(bitmap.PixelWidth!=600 || bitmap.PixelHeight!=545)return false;
        // Checkpoints on the verified original map, normalized to the comparison width.
        // Show only in the explicitly opened solution, never on the explored live map.
        var overlay=new Grid{Width=550,Height=500};
        var art=new Image { Source=bitmap,Stretch=Stretch.Fill };
        overlay.Children.Add(art);
        PointCollection route=
        [
            new(337,268),new(349,257),new(365,257),new(367,250),new(385,249),
            new(393,242),new(395,233),new(425,219),new(426,171),new(421,162),
            new(427,149),new(426,130),new(410,129),new(398,122),new(394,110),
            new(395,102),new(410,95),new(417,85),new(411,73),new(402,70),
            new(395,73),new(382,87),new(344,87),new(336,84),new(363,63),
            new(365,56),new(359,51),new(352,51),new(338,63),new(329,72),
            new(312,63),new(300,59),new(275,59),new(255,66),new(254,78),
            new(259,90),new(272,101),new(283,108),new(283,114),new(273,123),
            new(271,145),new(260,169),new(233,169),new(219,153),new(206,143),
            new(194,130),new(182,121),new(173,122),new(171,133),new(181,145),
            new(180,153),new(172,157),new(162,151),new(150,142),new(140,142),
            new(126,149),new(112,140),new(100,123),new(92,121),new(87,141),
            new(65,145),new(51,152),new(43,141),new(37,142),new(38,155),
            new(45,161),new(65,168),new(66,178),new(64,196),new(69,201),
            new(91,202),new(107,213),new(120,207),new(128,206),new(125,217),
            new(115,228),new(112,237),new(98,236),new(92,228),new(83,229),
            new(72,238),new(67,246),new(68,254),new(83,265),new(93,265),
            new(106,256),new(123,245),new(134,240),new(141,242),new(148,253),
            new(143,265),new(128,271),new(110,283),new(92,288),new(82,297),
            new(82,318),new(84,327),new(116,333),new(126,339),new(129,352),
            new(124,358),new(109,357)
        ];
        foreach(var (ink,width) in new (Brush,double)[]{(Brushes.Black,5),(Brushes.Chartreuse,2.4)})
            overlay.Children.Add(new System.Windows.Shapes.Polyline {Points=route,Stroke=ink,StrokeThickness=width,
                StrokeLineJoin=PenLineJoin.Round,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round});
        var routeView=new Viewbox { Child=overlay,MaxWidth=600,Stretch=Stretch.Uniform,
            HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,3) };
        System.Windows.Automation.AutomationProperties.SetName(routeView,
            T("Weg vom Eingang 1 zum Ausgang 2","Route from entrance 1 to exit 2"));
        map.Content=routeView;
        return true;
    }

    private void LoadMap()
    {
        if(map.Content!=null || archive==null || (chapter.SelectedItem as ComboBoxItem)?.Tag is not RivaWalkthrough.Chapter item)return;
        if(RivaWalkthrough.ReadMap(archive,item) is {} source)
        {
            var image=new Image{Source=source,MaxWidth=source.PixelWidth,Stretch=Stretch.Uniform,
                HorizontalAlignment=HorizontalAlignment.Left,Margin=new Thickness(0,8,0,3)};
            System.Windows.Automation.AutomationProperties.SetName(image,T("Nummerierte Karte","Numbered map"));
            map.Content=image;
        }
        else map.Content=Text(T("Die Karte fehlt in der lokalen Originalhilfe.","This map is missing from the installed hint book."));
    }

    private void RenderSection()
    {
        pages.Children.Clear();scroll.ScrollToTop();
        if(sections.Length==0)
        {
            pages.Children.Add(Text(T("Dieses Kapitel konnte nicht aus der installierten Originalhilfe gelesen werden.",
                "This chapter could not be read from the installed hint book.")));
            return;
        }
        var subset=section.SelectedIndex>0?sections.Skip(section.SelectedIndex-1).Take(1):sections.AsEnumerable();
        foreach(var part in subset)
        {
            if(part.Title.Length>0)
                pages.Children.Add(new TextBlock{Text=part.Title,FontSize=18,FontWeight=FontWeights.SemiBold,
                    TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,4)});
            foreach(var (number,body) in part.Paragraphs)
            {
                var paragraph=Text(number is int n?$"{n}. {body}":body);
                paragraph.Margin=new Thickness(0,0,0,8);pages.Children.Add(paragraph);
            }
        }
    }
}

