
#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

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

