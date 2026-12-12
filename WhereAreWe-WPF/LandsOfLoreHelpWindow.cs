#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace WhereAreWe.Wpf;

internal sealed class LandsOfLoreHelpWindow : CompanionHelpWindow
{
    private static readonly Brush Paper=Ink(238,232,218), Muted=Ink(181,193,194), Gold=Ink(235,194,115);
    private static readonly Brush Frame=Ink(71,87,94), Panel=Ink(29,43,50), BackgroundInk=Ink(16,25,31);
    private readonly Func<int[]?> readBook;
    private readonly Func<LoreHintFocus,LoreHintMarkResult>? markHint;
    private readonly Action? clearHint;
    private readonly Func<int,IReadOnlyList<int>,int?>? chooseRouteExit;
    private readonly Func<LoreHelpProgress>? readProgress;
    private LoreHelpProgress progress;
    private readonly HashSet<LoreHelpStage> openStages=[];
    private readonly List<Action> refreshStages=[];
    private LandsOfLoreHelpRoutes.Leg? routeLeg;
    private bool trackingRoute, routeContinued;
    private readonly Button clearMark;
    private Button? markedButton;
    private TextBlock? markStatus;
    private readonly WrapPanel nav=new();
    private readonly StackPanel rows=new();
    private readonly TextBlock heading=Label("",25,Paper,true);
    private readonly TextBlock location=Label("",13,Muted);
    private readonly ScrollViewer scroll;
    private readonly DispatcherTimer bookRefresh;
    private bool english, showAllSpells, showWalkthrough;
    private int area, tab;
    private string areaTitle="";
    private int[]? loadedBook;

    internal LandsOfLoreHelpWindow(bool english,Func<int[]?> readBook,
        Func<LoreHintFocus,LoreHintMarkResult>? markHint=null,Action? clearHint=null,
        Func<int,IReadOnlyList<int>,int?>? chooseRouteExit=null,Func<LoreHelpProgress>? readProgress=null)
    {
        this.english=english;
        this.readBook=readBook;
        this.markHint=markHint;
        this.clearHint=clearHint;
        this.chooseRouteExit=chooseRouteExit;
        this.readProgress=readProgress;
        clearMark=Action("",ClearMapMark);
        clearMark.Visibility=Visibility.Collapsed;
        Width=Math.Min(700,SystemParameters.WorkArea.Width);
        Height=Math.Min(650,SystemParameters.WorkArea.Height*.88);
        MinWidth=340; MinHeight=300;
        ShowInTaskbar=false;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        FontSize=14;
        FontFamily=new FontFamily("Segoe UI");
        var dock=new DockPanel { Margin=new(18) };
        var top=new StackPanel();
        DockPanel.SetDock(top,Dock.Top);
        top.Children.Add(heading);
        top.Children.Add(location);
        nav.Margin=new(0,12,0,9);
        top.Children.Add(nav);
        top.Children.Add(clearMark);
        dock.Children.Add(top);
        scroll=new()
        {
            Content=rows, VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled
        };
        dock.Children.Add(scroll);
        Content=dock;
        PreviewKeyDown+=(_,e)=>{ if(e.Key==Key.Escape){ e.Handled=true; Close(); } };
        Loaded+=(_,_)=>{ if(nav.Children.Count!=0) ((Button)nav.Children[0]).Focus(); };
        Activated+=(_,_)=>RefreshHelpData();
        bookRefresh=new DispatcherTimer(DispatcherPriority.Background){Interval=TimeSpan.FromSeconds(1)};
        bookRefresh.Tick+=(_,_)=>{ if(WindowState!=WindowState.Minimized) RefreshHelpData(); };
        if(readProgress!=null) bookRefresh.Start();
        Closed+=(_,_)=>{bookRefresh.Stop();ClearMapMark();};
        UpdateHeading();
        Render();
    }

    private string Ui(string de,string en)=>english?en:de;

    internal void SetContext(bool en,int level,string title,int party=-1)
    {
        bool moved=area!=level, language=english!=en, renamed=areaTitle!=title;
        var leg=LandsOfLoreHelpRoutes.Resolve(level,party);
        bool newLeg=leg!=routeLeg;
        var now=(moved || newLeg) ? readProgress?.Invoke() ?? progress : progress;
        bool progressChanged=now!=progress;
        if(!moved && !language && !renamed && !newLeg && !progressChanged) return;
        progress=now;
        if(leg is null) trackingRoute=routeContinued=false;
        else if(newLeg || moved) routeContinued=trackingRoute;
        routeLeg=leg;
        english=en; area=level; areaTitle=title;
        if(moved) { showWalkthrough=false; openStages.Clear(); }
        if(moved || language || newLeg || progressChanged) ClearMapMark();
        UpdateHeading();
        if(language || ((moved || newLeg || progressChanged) && tab==0) || (moved && tab==3)) Render();
    }

    internal void RefreshHelpData()
    {
        if(tab==2) { RefreshSpellbook(); return; }
        if(tab!=0 || readProgress==null) return;
        var now=readProgress();
        if(now==progress) return;
        var changed=now^progress;
        progress=now;
        if((changed & ~LandsOfLoreHelpStages.Mask)==0)
        {
            foreach(var update in refreshStages) update();
            return;
        }
        ClearMapMark();
        Render(resetScroll:false);
    }

    internal void RefreshSpellbook()
    {
        if(tab!=2) return;
        var current=readBook();
        if(current is null ? loadedBook is null : loadedBook is not null && current.AsSpan().SequenceEqual(loadedBook)) return;
        loadedBook=current;
        Render(resetScroll:false);
    }

    private void UpdateHeading()
    {
        Title="Lands of Lore · "+Ui("Spielhilfe","Game help");
        heading.Text="Lands of Lore";
        clearMark.Content=Ui("Kartenmarkierung ausblenden","Clear map highlight");
        location.Text=area>0 ? Ui("Aktuelles Gebiet: ","Current area: ")+areaTitle : Ui("Spielhilfe","Game help");
    }

    private void Navigate(int index)
    {
        if(tab==index) return;
        if(tab==0) ClearMapMark();
        tab=index;
        if(tab==2)
        {
            loadedBook=readBook();
            bookRefresh.Start();
        }
        else if(tab==0 && readProgress!=null) { progress=readProgress(); bookRefresh.Start(); }
        else bookRefresh.Stop();
        if(tab!=3) showWalkthrough=false;
        Render();
        ((Button)nav.Children[index]).Focus();
    }

    private void Render(bool resetScroll=true)
    {
        nav.Children.Clear();
        string[] labels=[Ui("Hinweise","Hints"),Ui("Fähigkeiten","Skills"),Ui("Zauberbuch","Spellbook"),Ui("Lösungsweg","Walkthrough")];
        for(int i=0;i<labels.Length;i++)
        {
            int index=i;
            var button=Action(labels[i],()=>Navigate(index));
            if(i==tab) { button.Background=Gold; button.Foreground=BackgroundInk; button.FontWeight=FontWeights.SemiBold; }
            AutomationProperties.SetHelpText(button,i==tab?Ui("Aktive Ansicht","Selected view"):"");
            nav.Children.Add(button);
        }
        rows.Children.Clear();
        refreshStages.Clear();
        if(resetScroll) scroll.ScrollToTop();
        switch(tab)
        {
            case 0: DrawHints(); break;
            case 1:
                Intro(Ui("So steigert jede Figur ihre drei Fähigkeiten.","How each character improves their three skills."));
                foreach(var entry in LandsOfLoreHelpReference.Skills(english)) Card(entry.Name,entry.Description);
                break;
            case 2: DrawSpells(); break;
            case 3: DrawWalkthrough(); break;
        }
    }

    private void DrawHints()
    {
        Intro(Ui("Wähle, wobei du feststeckst. Weitere Details erscheinen erst auf Klick.",
                 "Pick what you are stuck on. More detail only appears when you ask for it."));
        bool routeDone=routeLeg!=null && progress.HasFlag(LoreHelpProgress.DraracleOfferingAccepted);
        if(routeLeg is { } leg && !routeDone) DrawRoute(LandsOfLoreHelpRoutes.Describe(leg,english));
        var hints=LandsOfLoreHelpJourney.Hints(english).Where(h=>h.Area==area).ToArray();
        if(hints.Length==0)
        {
            Card(Ui("Noch keine Gebietshinweise","No area hints yet"),
                Ui("Sobald eine Partie läuft, findest du hier Hinweise für das aktuelle Gebiet.",
                   "When a party is active, hints for its current area appear here."));
            return;
        }
        var done=hints.Where(IsDone).ToArray();
        foreach(var hint in hints.Where(h=>!IsDone(h))) DrawHintCard(hint);
        if(done.Length==0 && !routeDone) return;
        var completed=new StackPanel();
        if(routeDone)
            Card(Ui("✓ Weg zum Drarakel","✓ Path to the Draracle"),
                 Ui("Die Gabe wurde angenommen. Falls dir die Rätselformel noch fehlt, nimm sie bei der Audienz mit.",
                    "The offering was accepted. If you haven't picked up the riddle scroll yet, look for it at the audience."),completed);
        foreach(var hint in done) DrawHintCard(hint,completed);
        rows.Children.Add(new Expander
        {
            Header=Ui($"✓ Erledigt ({done.Length+(routeDone?1:0)})",$"✓ Completed ({done.Length+(routeDone?1:0)})"),
            Foreground=Gold, Margin=new(0,12,8,2), Content=completed
        });
    }

    private bool IsDone(LandsOfLoreHelpJourney.Hint hint) =>
        hint.Completion!=LoreHelpProgress.None && progress.HasFlag(hint.Completion);

    private void DrawHintCard(LandsOfLoreHelpJourney.Hint hint,StackPanel? parent=null)
    {
        var card=Card((parent!=null?"✓ ":"")+hint.Topic,parent:parent);
        if(hint.Stage!=LoreHelpStage.None) DrawStages(card,hint.Stage);
        var footer=new WrapPanel { Margin=new(0,5,0,0) };
        var status=Label("",13,Muted);
        status.Visibility=Visibility.Collapsed;
        var reveal=Action(Ui("Kleinen Hinweis zeigen","Show a gentle hint"),()=>{});
        Button? mark=null;
        int step=0;
        string MarkLabel() => step switch
        {
            >=3=>Ui("Genaue Stelle zeigen","Show exact spot"),
            2=>Ui("Bereich eingrenzen","Show smaller area"),
            _=>Ui("Grob auf Karte zeigen","Show broad area on map")
        };

        reveal.Click+=(_,_)=>{
            string answer=step switch{0=>hint.Nudge,1=>hint.Detail,_=>hint.Solution};
            string label=step switch
            {
                0=>Ui("Hinweis","Hint"),1=>Ui("Genauer Tipp","More detail"),_=>Ui("Lösung","Solution")
            };
            card.Children.Insert(card.Children.IndexOf(footer),Label(label+" · "+answer,14,Paper));
            step++;
            status.Visibility=Visibility.Collapsed;
            if(mark!=null) mark.Content=MarkLabel();
            if(step>=3) { footer.Children.Remove(reveal); mark?.Focus(); return; }
            reveal.Content=step==1 ? Ui("Genaueren Tipp zeigen","Show a more specific hint") : Ui("Lösung zeigen","Reveal solution");
        };
        footer.Children.Add(reveal);
        if(markHint!=null && hint.Anchors.Count>0)
        {
            mark=Action(MarkLabel(),()=>{
                ClearMapMark();
                var result=markHint(new(hint.Area,hint.Anchors,Math.Clamp(step,1,3)));
                status.Text=result switch
                {
                    LoreHintMarkResult.ThroughFog=>Ui("Der Punkt gibt dir Orientierung. Der Nebel bleibt unverändert.",
                        "The dot gives you a direction without clearing the fog."),
                    LoreHintMarkResult.Explored=>Ui("Nur erkundete Felder sind markiert.","Only explored tiles are highlighted."),
                    _=>Ui("Die Stelle ist auf dieser Karte gerade nicht verfügbar.",
                        "This spot is not available on the current map.")
                };
                status.Visibility=Visibility.Visible;
                markStatus=status;
                if(result!=LoreHintMarkResult.None) { markedButton=mark; clearMark.Visibility=Visibility.Visible; }
            });
            footer.Children.Add(mark);
        }
        card.Children.Add(footer);
        card.Children.Add(status);
    }

    private void DrawStages(StackPanel card,LoreHelpStage kind)
    {
        var list=new StackPanel { Margin=new(10,4,0,4) };
        void Update()
        {
            list.Children.Clear();
            foreach(var step in LandsOfLoreHelpStages.Describe(kind,english,progress))
            {
                string state=step.Confirmed ? Ui("✓ Bestätigt","✓ Confirmed") :
                    step.CurrentState ? Ui("○ Gerade nicht bestätigt","○ Not currently confirmed") :
                        Ui("○ Noch nicht bestätigt","○ Not confirmed yet");
                list.Children.Add(Label(step.Name+" · "+state,13,step.Confirmed?Gold:Muted));
            }
        }
        var stages=new Expander
        {
            Header=Ui("Etappen anzeigen","Show stages"), Foreground=Gold, Content=list,
            Margin=new(0,5,0,4), IsExpanded=openStages.Contains(kind)
        };
        stages.Expanded+=(_,_)=>openStages.Add(kind);
        stages.Collapsed+=(_,_)=>openStages.Remove(kind);
        Update(); refreshStages.Add(Update); card.Children.Add(stages);
    }
    private void DrawRoute(LandsOfLoreHelpRoutes.Step route)
    {
        bool transition=route.NextArea!=0;
        var card=Card(Ui("Weg zum Drarakel","Path to the Draracle"),
            routeContinued ? Ui("Nächster Abschnitt auf deiner aktuellen Karte.", "Next leg on your current map.")
                           : Ui("Dieser Hinweis führt über mehrere Höhlenebenen.", "This hint spans several cave levels."));
        var footer=new WrapPanel { Margin=new(0,5,0,0) };
        var status=Label("",13,Muted);
        status.Visibility=Visibility.Collapsed;
        int step=0;
        Button? marker=null;
        string MarkLabel() => transition
            ? step>=3?Ui("Genauen Übergang zeigen","Show exact crossing"):Ui("Übergang auf Karte zeigen","Show crossing on map")
            : step>=3?Ui("Audienzstelle genau zeigen","Show exact audience spot"):Ui("Bereich der Audienz zeigen","Show audience area");
        var reveal=Action(Ui("Weghinweis zeigen","Show route hint"),()=>{});
        reveal.Click+=(_,_)=>{
            trackingRoute=true;
            card.Children.Insert(card.Children.IndexOf(footer),Label(step switch
            {
                0=>route.Nudge,
                1=>route.Detail,
                _=>route.Solution
            },14,Paper));
            step++;
            if(marker!=null && step>=2) { marker.Visibility=Visibility.Visible; marker.Content=MarkLabel(); }
            if(step>=3) { footer.Children.Remove(reveal); marker?.Focus(); }
            else reveal.Content=step==1?Ui("Weg genauer erklären","Explain next leg")
                : transition?Ui("Letzten Weghinweis zeigen","Show final route hint"):Ui("Lösung zur Audienz zeigen","Reveal audience solution");
        };
        footer.Children.Add(reveal);
        if(markHint!=null)
        {
            marker=Action(MarkLabel(),()=>{
                ClearMapMark();
                IReadOnlyList<int> anchors=route.Anchors;
                if(route.ChooseDiscoveredBranch)
                {
                    if(chooseRouteExit?.Invoke(route.Area,anchors) is not int exit)
                    {
                        status.Text=Ui("Erkunde zuerst den gewählten Gang. Solange keine passende Treppe bekannt ist, zeige ich keinen der anderen Wege.",
                            "Explore your chosen branch first. Until a matching stairway has been found, the other routes stay hidden.");
                        status.Visibility=Visibility.Visible;
                        markStatus=status;
                        return;
                    }
                    anchors=[exit];
                }
                var result=markHint(new(route.Area,anchors,step>=3?3:2));
                status.Text=result switch
                {
                    LoreHintMarkResult.ThroughFog=>Ui("Der Punkt gibt dir Orientierung. Der Nebel bleibt unverändert.",
                        "The dot gives you a direction without clearing the fog."),
                    LoreHintMarkResult.Explored=>Ui("Markierung auf der aktuellen Karte gesetzt.","Highlight set on the current map."),
                    _=>Ui("Dieser Abschnitt ist auf deiner Karte gerade nicht verfügbar.","This leg is not currently available on your map.")
                };
                status.Visibility=Visibility.Visible;
                markStatus=status;
                if(result!=LoreHintMarkResult.None) { markedButton=marker; clearMark.Visibility=Visibility.Visible; }
            });
            marker.Visibility=Visibility.Collapsed;
            footer.Children.Add(marker);
        }
        card.Children.Add(footer);
        card.Children.Add(status);
    }

    private void ClearMapMark()
    {
        if(markedButton!=null) clearHint?.Invoke();
        if(markStatus!=null) markStatus.Visibility=Visibility.Collapsed;
        markStatus=null;
        markedButton=null;
        clearMark.Visibility=Visibility.Collapsed;
    }

    private void DrawSpells()
    {
        var spells=LandsOfLoreHelpReference.Spells(english);
        if(loadedBook is not null)
        {
            Intro(showAllSpells
                ? Ui("Alle Zauber. Später erlernbare Zauber sind enthalten.","All spells, including spells you may not have learned yet.")
                : Ui("Nur die Zauber im geladenen Zauberbuch. I bis IV sind die Zauberstufen, nicht die Magier-Fähigkeitsstufe.",
                    "Only spells in the loaded spellbook. I through IV are spell ranks, not your Mage skill level."));
            rows.Children.Add(Action(showAllSpells?Ui("Meine Zauber","My spells"):Ui("Alle Zauber anzeigen","Show all spells"),
                ()=>{showAllSpells=!showAllSpells; Render();}));
            if(!showAllSpells) spells=spells.Where(s=>loadedBook.Contains(s.Id)).ToArray();
        }
        else
        {
            Intro(Ui("Der Inhalt des aktuell geladenen Zauberbuchs ist hier nicht verfügbar.",
                "The contents of the currently loaded spellbook are not available here."));
            if(!showAllSpells)
            {
                rows.Children.Add(Action(Ui("Alle Zauber anzeigen","Show all spells"),()=>{showAllSpells=true;Render();}));
                return;
            }
            rows.Children.Add(Action(Ui("Liste verbergen","Hide spell list"),()=>{showAllSpells=false;Render();}));
        }
        foreach(var spell in spells) Card(spell.Name,spell.Description);
    }

    private void DrawWalkthrough()
    {
        Intro(Ui("Kurzer Lösungsweg durch die Hauptgeschichte. Enthält Spoiler.",
                 "A short walkthrough for the main story. Contains spoilers."));
        if(!showWalkthrough)
        {
            rows.Children.Add(Action(Ui("Kapitel anzeigen (Spoiler)","Show chapters (spoilers)"),
                ()=>{showWalkthrough=true;Render();}));
            return;
        }
        foreach(var chapter in LandsOfLoreHelpJourney.Chapters(english))
        {
            var card=Card(chapter.Title);
            card.Children.Add(new Expander
            {
                Foreground=Gold,
                Header=Ui("Abschnitt lesen","Read section"),
                Content=Label(chapter.Summary,14,Paper),
                Margin=new(0,8,0,2)
            });
        }
    }

    private void Intro(string text)=>rows.Children.Add(Label(text,14,Muted));
    private StackPanel Card(string title,string? text=null,StackPanel? parent=null)
    {
        var content=new StackPanel();
        content.Children.Add(Label(title,17,Gold,true));
        if(!string.IsNullOrWhiteSpace(text)) content.Children.Add(Label(text,14,Paper));
        (parent??rows).Children.Add(new Border
        {
            Background=Panel, BorderBrush=Frame, BorderThickness=new(1),
            CornerRadius=new(5), Padding=new(12,9,12,9), Margin=new(0,7,8,3), Child=content
        });
        return content;
    }

    private static TextBlock Label(string text,double size,Brush ink,bool bold=false)=>new()
    {
        Text=text, Foreground=ink, FontSize=size, TextWrapping=TextWrapping.Wrap,
        FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal, Margin=new(0,2,0,3)
    };

    private static Button Action(string label,Action activate)
    {
        var b=new Button
        {
            Content=label, Background=Ink(53,70,78), Foreground=Paper,
            BorderBrush=Frame, BorderThickness=new(1), Padding=new(10,6,10,6),
            Margin=new(0,0,6,4), MinHeight=33, HorizontalAlignment=HorizontalAlignment.Left
        };
        b.Click+=(_,_)=>activate();
        return b;
    }

    private static Brush Ink(byte r,byte g,byte b)
    {
        var brush=new SolidColorBrush(Color.FromRgb(r,g,b)); brush.Freeze(); return brush;
    }
}
