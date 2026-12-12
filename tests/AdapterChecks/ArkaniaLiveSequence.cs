#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class ArkaniaLiveSequence
{
    internal static void Watch(string logPath,string preferences,int seconds,string[] expected)
    {
        Exception? error=null;
        var thread=new Thread(()=>{
            using var log=new StreamWriter(logPath){AutoFlush=true};
            MainWindow? main=null;
            try
            {
                SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
                main=new MainWindow(preferences);
                var canvas=(MapCanvas)main.FindName("Overview");
                var status=(TextBlock)main.FindName("Status");
                var actions=new[]{"SchickHintsButton","StarHintsButton","RivaHintsButton"}.Select(n=>(Button)main.FindName(n)).ToArray();
                var frame=new DispatcherFrame();
                var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
                var deadline=DateTime.UtcNow.AddSeconds(seconds);
                int matched=0;
                string last="";
                timer.Tick+=(_,_)=>{
                    if(DateTime.UtcNow>=deadline){frame.Continue=false;return;}
                    var map=canvas.Map;
                    string kind=map?.NoteProfile??"-";
                    string id=map==null?"-":$"{kind}:{map.Level}";
                    string view=$"{id} | {status.Text}";
                    if(view!=last){log.WriteLine(view);last=view;}
                    if(matched>=expected.Length || id!=expected[matched])return;
                    string? button=kind switch
                    {
                        SchicksalsklingeDosLive.Profile=>"SchickHintsButton",
                        SternenschweifDosLive.Profile=>"StarHintsButton",
                        RivaDosLive.Profile=>"RivaHintsButton",
                        _=>null
                    };
                    if(button!=null && actions.Single(a=>a.Name==button).IsEnabled==false)return;
                    log.WriteLine("PASS "+id);
                    if(++matched==expected.Length)frame.Continue=false;
                };
                main.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                timer.Start();Dispatcher.PushFrame(frame);timer.Stop();
                if(matched!=expected.Length)throw new InvalidOperationException($"Matched {matched}/{expected.Length} expected states.");
            }
            catch(Exception e){error=e;}
            finally{main?.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Native Arkania game sequence failed", error);
    }
}
