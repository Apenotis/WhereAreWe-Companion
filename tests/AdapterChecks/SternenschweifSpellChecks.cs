#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class SternenschweifSpellChecks
{
    internal static void NativeMenus(string germanRoot,string englishRoot)
    {
        foreach(var (root,english) in new[]{(germanRoot,false),(englishRoot,true)})
        {
            var names=StarTrailNativeSpellNames.Load(root,english);
            var expected=new[]{(english?"Guardian":"Gardianum","Gardianum Paradei"),
                (english?"Astral Theft":"Magischer Raub","Magischer Raub"),(english?"Fiat Lux":"Flim Flam","Flim Flam Funkel"),
                (english?"Calm Storm":"Sturmgebrüll","Sturmgebrüll")};
            if(names.Length!=85 || names.Any(n=>SchicksalsklingeSpellHelp.Search(n,starTrail:true,nativeAliases:names)
                .FirstOrDefault()?.NativeName!=n))
                throw new InvalidOperationException("Original Star Trail name list or exact search ordering failed.");
            foreach(var (native,full) in expected)
            {
                var spell=SchicksalsklingeSpellHelp.Search(native,starTrail:true,nativeAliases:names).First();
                if(spell.De!=full)throw new InvalidOperationException($"Wrong spell alignment for {native}: {spell.De}.");
            }
        }
        Console.WriteLine("PASS 85 original spell-menu names and aligned meanings in both Star Trail CD editions.");
    }

    internal static void Run()
    {
        if(SchicksalsklingeSpellHelp.Search("",true).Count!=85 ||
           SchicksalsklingeSpellHelp.Search("",true).Select(s=>s.De).Distinct().Count()!=85 ||
           SchicksalsklingeSpellHelp.Search("fiat lux",true).Single().De!="Flim Flam Funkel" ||
           SchicksalsklingeSpellHelp.Search("claudibus",true).Single().Status!=SchicksalsklingeSpellHelp.Availability.Situational ||
           SchicksalsklingeSpellHelp.Search("claudibus").Single().Status!=SchicksalsklingeSpellHelp.Availability.NoStandardEffect ||
           !SchicksalsklingeSpellHelp.Search("astral theft",true).Single().EffectDe.Contains("Entzieht"))
            throw new InvalidOperationException("Star Trail roster, aliases or distinct game effects are wrong.");
        Exception? error=null;
        var thread=new Thread(() =>
        {
            var window=new MainWindow(Path.Combine(Path.GetTempPath(),"Star-Spell-Mapper-"+Guid.NewGuid(),"settings.json"));
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                var options=(Button)window.FindName("GameOptionsButton");
                var star=(Button)window.FindName("StarHelpButton");
                var schick=(FrameworkElement)window.FindName("SchickGameOptions");
                if(options.Visibility!=Visibility.Collapsed)
                    throw new InvalidOperationException("Options visible before detection.");
                window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                var loop=new DispatcherFrame();
                var until=DateTime.UtcNow.AddSeconds(12);
                var timer=new DispatcherTimer {Interval=TimeSpan.FromMilliseconds(50)};
                timer.Tick+=(_,_)=>{if(options.Visibility==Visibility.Visible || DateTime.UtcNow>=until)loop.Continue=false;};
                timer.Start(); Dispatcher.PushFrame(loop); timer.Stop();
                options.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                if(options.Visibility!=Visibility.Visible || star.Visibility!=Visibility.Visible ||
                   schick.Visibility!=Visibility.Collapsed ||
                   ((FrameworkElement)window.FindName("GameOptionsPanel")).Visibility!=Visibility.Visible)
                    throw new InvalidOperationException("Sternenschweif options not available in the active game.");
                Console.WriteLine("PASS Sternenschweif options and spell button auto-detected; status: "+
                   ((TextBlock)window.FindName("Status")).Text);
                using var original=SternenschweifDosLive.Connect();
                var aliases=original?.SpellMenuNames;
                if(aliases is not {Length:85})throw new InvalidOperationException("Missing spell menu names in the live DOS installation.");
                var help=new SchicksalsklingeSpellHelp(false,starTrail:true,nativeAliases:aliases);
                try
                {
                    var body=(DockPanel)help.Content;
                    var header=(StackPanel)body.Children[0];
                    var filter=(DockPanel)header.Children[1];
                    var language=(ComboBox)filter.Children[0];
                    var query=(TextBox)filter.Children[1];
                    var rows=(StackPanel)((ScrollViewer)body.Children[2]).Content;
                    string Label()=>((TextBlock)((StackPanel)((Border)rows.Children[0]).Child).Children[0]).Text;
                    query.Text="Fiat Lux";
                    if(rows.Children.Count!=1 || !help.Title.Contains("Sternenschweif") || Label()!="Flim Flam Funkel")
                        throw new InvalidOperationException("German Star Trail search failed.");
                    language.SelectedIndex=1;
                    if(!help.Title.Contains("Star Trail") || rows.Children.Count!=1 || Label()!="Fiat Lux" || query.Text!="Fiat Lux")
                        throw new InvalidOperationException("English Star Trail search or query retention failed.");
                    // Unknown names fall back when a native session disconnects.
                    var editionTerm=aliases[7];
                    query.Text=editionTerm;
                    if(rows.Children.Count==0 || rows.Children[0] is not Border)
                        throw new InvalidOperationException("Missing native menu alias.");
                    help.UpdateNativeAliases(null);
                    if(query.Text!=editionTerm)throw new InvalidOperationException("Session switch erased spell search.");
                }
                finally{help.Close();}
            }
            catch(Exception e){error=e;}
            finally{window.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Sternenschweif spell help test failed.",error);
        Console.WriteLine("PASS 85 distinct Star Trail spells, bilingual search and game-specific effects.");
    }
}
