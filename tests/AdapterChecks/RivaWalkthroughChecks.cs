
#nullable enable
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class RivaWalkthroughChecks
{
    internal static void Run(string archive,string? editionStub=null)
    {
        static void Check(bool f,string why){if(!f)throw new InvalidOperationException(why);}
        int sections=0, paragraphs=0, maps=0;
        var toc=RivaCityArtwork.ReadEntry(archive,"HINT01.HTT",10000)!;
        var paths=System.Text.RegularExpressions.Regex.Matches(System.Text.Encoding.Latin1.GetString(toc),@"([A-Za-z0-9]+)\.htm")
            .Select(m=>m.Groups[1].Value.ToUpperInvariant()).ToArray();
        Check(paths.SequenceEqual(RivaWalkthrough.Chapters.Select(c=>c.Id)),"Missing chapters or original order changed");
        foreach(var c in RivaWalkthrough.Chapters)
        {
            var content=RivaWalkthrough.ReadChapter(archive,c);
            Check(content.Length>=2 && content.All(p=>p.Paragraphs.Length>0),c.Id+" missing sections");
            var raw=RivaCityArtwork.ReadEntry(archive,c.Id+".HTT",100000)!;
            int expectedSections=System.Text.Encoding.Latin1.GetString(raw).Split("-\u0001").Length-1;
            Check(content.Count(s=>s.Title!="")==expectedSections,c.Id+" section count differs from source");
            var bitmap=RivaWalkthrough.ReadMap(archive,c);
            Check(bitmap is {PixelWidth:>100,PixelHeight:>100,IsFrozen:true},c.Id+" failed map decoding");
            Console.WriteLine($"{c.Id}: {content.Length} sections; {bitmap!.PixelWidth}×{bitmap.PixelHeight}");
            sections+=content.Length;paragraphs+=content.Sum(p=>p.Paragraphs.Length);maps++;
        }
        var crypt=RivaWalkthrough.ReadChapter(archive,RivaWalkthrough.Chapters.Single(c=>c.Id=="BORON02"));
        Check(crypt.SelectMany(p=>p.Paragraphs).Any(p=>p.Text.Contains("Totengräber") && p.Number!=null),"German character decode or map numbered point");
        var end=RivaWalkthrough.ReadChapter(archive,RivaWalkthrough.Chapters.Single(c=>c.Id=="FINAL02"));
        Check(end.Any(s=>s.Title.Contains("Ende des Bösen") && s.Paragraphs.Length>1),"Missing finale");
        Check(RivaWalkthrough.Parse([12,99,66],true).Length==0 && RivaWalkthrough.DecodeMap(new byte[901])==null,"Invalid files");
        var coverage=Enumerable.Range(0,28).Where(id=>id is not (12 or 26)).Select(RivaWalkthrough.ChapterForArea).ToArray();
        Check(coverage.Length==26 && coverage.Distinct().Count()==26 &&
            RivaWalkthrough.ChapterForArea(27).Id=="FINAL03" && RivaWalkthrough.ChapterForArea(26).Id=="RIVA01H",
            "Live-area routing must find each chapter, with the market handled under the city.");
        var cache=RivaGuideTranslation.Load(archive);
        if(cache.Count>0)
        {
            foreach(var c in RivaWalkthrough.Chapters)
            {
                var de=RivaWalkthrough.ReadChapter(archive,c);
                var en=RivaGuideTranslation.ToEnglish(de,cache,out bool complete);
                Check(complete && en.SelectMany(p=>p.Paragraphs).Select(p=>p.Number)
                    .SequenceEqual(de.SelectMany(p=>p.Paragraphs).Select(p=>p.Number)),
                    c.Id+" incomplete translation or changed map references");
                Check(en.SelectMany(p=>p.Paragraphs).Any(p=>System.Text.RegularExpressions.Regex.IsMatch(p.Text,@"\b(the|you|to|is|of)\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase)),
                    c.Id+" translation does not look English");
            }
            Console.WriteLine($"PASS English text for all chapters ({cache.Count} distinct translated strings).");
        }
        Exception? error=null;
        var thread=new Thread(()=>{
            try
            {
                var window=new RivaWalkthroughWindow(archive,false,14);
                var layout=(DockPanel)window.Content;
                var combos=((StackPanel)layout.Children[0]).Children.OfType<ComboBox>().ToArray();
                var scroll=(ScrollViewer)layout.Children[1];
                var body=(StackPanel)scroll.Content;
                Check(combos.Length==3 && combos[0].Items.Count==9,"Category navigation");
                Check(((ComboBoxItem)combos[1].SelectedItem).Content.ToString()=="Die Gruft","Wrong starting chapter");
                combos[0].SelectedItem="Finale";
                Check(combos[1].Items.Count==3,"Missing final chapters");
                combos[1].SelectedIndex=2;
                combos[2].SelectedIndex=2;
                var map=(Expander)body.Children[0];
                Check(map.Content==null,"Map appeared before opt-in");
                map.IsExpanded=true;
                Check(map.Content is Image { Source:not null },"Map failed to open");
                foreach(bool en in new[]{false,true})
                {
                    var routeGuide=new RivaWalkthroughWindow(archive,en,14);
                    int requests=0;
                    var hint=new ArkaniaHintsWindow(RivaDosLive.Profile,en,27,_=>false,()=>{},
                        ()=>{ requests++; return routeGuide.ShowMazeRoute(); });
                    var hintBody=(StackPanel)((ScrollViewer)hint.Content).Content;
                    var route=hintBody.Children.OfType<Button>().Single(b=>b.Content.ToString()!.Contains("(spoiler",StringComparison.OrdinalIgnoreCase));
                    for(int i=0;i<3;i++)
                    {
                        Check(route.Visibility==Visibility.Collapsed && requests==0,"Maze map shown before the solution");
                        hint.Advance();
                    }
                    Check(route.Visibility==Visibility.Visible,"Maze map button missing");
                    route.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    var routeMap=(Expander)((StackPanel)((ScrollViewer)((DockPanel)routeGuide.Content).Children[1]).Content).Children[0];
                    Check(requests==1 && routeMap.IsExpanded && routeMap.Content is Viewbox { Child: Grid },"Maze shortcut failed");
                    if(!en && Environment.GetEnvironmentVariable("COMPANION_MAZE_QA_PNG") is {} preview)
                    {
                        var routeVisual=(Grid)((Viewbox)routeMap.Content).Child;
                        routeVisual.Measure(new Size(550,500));routeVisual.Arrange(new Rect(0,0,550,500));
                        var raster=new System.Windows.Media.Imaging.RenderTargetBitmap(550,500,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                        raster.Render(routeVisual);
                        var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();
                        encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(raster));
                        using var stream=System.IO.File.Create(preview);
                        encoder.Save(stream);
                    }
                    hint.UpdateContext(en,14);
                    Check(route.Visibility==Visibility.Collapsed,"Maze map shortcut leaked to another area");
                    hint.Close();routeGuide.Close();
                }
                window.Close();
                if(cache.Count>0)
                {
                    var en=new RivaWalkthroughWindow(archive,true,14);
                    var content=(DockPanel)en.Content;
                    var englishTop=(StackPanel)content.Children[0];
                    var englishBody=(StackPanel)((ScrollViewer)content.Children[1]).Content;
                    var choice=englishTop.Children.OfType<CheckBox>().Single();
                    var notice=(TextBlock)englishBody.Children[1];
                    Check(notice.Text.Contains("Offline machine translation"),"English UI did not load translated text");
                    choice.IsChecked=true;
                    Check(notice.Text=="German original.","Original-language toggle did not update");
                    en.Close();
                }
                FallbackWindow(null,true,11);
                FallbackWindow(null,false,3);
                string stub=System.IO.Path.Combine(System.IO.Path.GetTempPath(),Guid.NewGuid()+".alf");
                try
                {
                    System.IO.File.WriteAllBytes(stub,new byte[16]);
                    FallbackWindow(stub,true,14);
                }
                finally{System.IO.File.Delete(stub);}
                if(editionStub!=null)
                {
                    Check(System.IO.File.Exists(editionStub) && !RivaWalkthrough.HasCompleteGuide(editionStub),
                        "Expected the incomplete English DOS hint archive");
                    FallbackWindow(editionStub,true,14);
                    Console.WriteLine("PASS all fallback chapters with the actual English DOS hint stub.");
                }

                void FallbackWindow(string? path,bool english,int area)
                {
                    var missing=new RivaWalkthroughWindow(path,english,area);
                    try
                    {
                        var root=(DockPanel)missing.Content;
                        var pick=((StackPanel)root.Children[0]).Children.OfType<ComboBox>().ToArray();
                        var fallback=(StackPanel)((ScrollViewer)root.Children[1]).Content;
                        var fallbackMap=(Expander)fallback.Children[0];
                        var shortText=(StackPanel)fallback.Children[2];
                        string Text()=>string.Join(" ",shortText.Children.OfType<TextBlock>().Select(t=>t.Text));
                        Check(pick[0].IsEnabled && pick[0].Items.Count==9,"Fallback chapters are not navigable");
                        Check(((ComboBoxItem)pick[1].SelectedItem).Content.ToString()==RivaWalkthrough.ChapterForArea(area).Name(english),
                            "Fallback did not select the live area");
                        var reached=new HashSet<string>();
                        for(int group=0;group<pick[0].Items.Count;group++)
                        {
                            pick[0].SelectedIndex=group;
                            for(int page=0;page<pick[1].Items.Count;page++)
                            {
                                pick[1].SelectedIndex=page;
                                var chapter=(RivaWalkthrough.Chapter)((ComboBoxItem)pick[1].SelectedItem).Tag;
                                Check(reached.Add(chapter.Id) && Text().Length>80 && fallbackMap.Visibility==Visibility.Collapsed,
                                    "Missing fallback steps or wrong map for "+chapter.Id);
                                if(chapter.Id=="FINAL02")
                                    Check(Text().Contains(english?"true queen":"echte Königin"),"Missing endgame instruction");
                            }
                        }
                        Check(reached.Count==26,"All 26 areas must have built-in guidance in both languages");
                    }
                    finally{missing.Close();}
                }
            }catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Walkthrough UI",error);
        Console.WriteLine("PASS built-in DE/EN area guide through the finale, including absent and incomplete archives.");
        Console.WriteLine($"PASS {maps} original maps, {sections} sections, {paragraphs} paragraphs, WPF navigation and spoiler controls.");
    }
}

