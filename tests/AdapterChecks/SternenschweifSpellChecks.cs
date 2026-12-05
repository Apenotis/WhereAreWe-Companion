#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class SternenschweifSpellChecks
{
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
                var help=new SchicksalsklingeSpellHelp(false,starTrail:true);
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
