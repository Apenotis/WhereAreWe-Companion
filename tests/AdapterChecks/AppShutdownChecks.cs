#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;
using WhereAreWe.Wpf;

internal static class AppShutdownChecks
{
    internal static void Run()
    {
        Exception? failure = null;
        var ui = new Thread(() =>
        {
            try
            {
                var app = new QuietApp();

                if (app.ShutdownMode != ShutdownMode.OnMainWindowClose)
                    throw new InvalidOperationException("Closing the Companion must end the application even with auxiliary windows.");
                if(app.Run()!=0 || !app.Exercised)
                    throw new InvalidOperationException("Closing the main window did not stop the WPF message loop.");
                if(app.Failure!=null) throw app.Failure;
            }
            catch(Exception ex){ failure=ex; }
        }) { IsBackground=true };
        ui.SetApartmentState(ApartmentState.STA);
        ui.Start();
        if(!ui.Join(TimeSpan.FromSeconds(15)))
            throw new InvalidOperationException("The Companion remained running without its main window.");
        if(failure!=null) throw new InvalidOperationException("Shutdown check failed.",failure);
        Console.WriteLine("PASS inline workshop creates no extra window; main-window close ends the app even with an auxiliary window.");
    }

    // Use real Companion windows and the WPF dispatcher without showing them
    // or using the real profile. A separate dialog is deliberately left open.
    private sealed class QuietApp : App
    {
        internal Exception? Failure { get; private set; }
        internal bool Exercised { get; private set; }
        protected override void OnStartup(StartupEventArgs e)
        {
            try
            {
                var path=Path.Combine(Path.GetTempPath(),"MapperShutdown-"+Guid.NewGuid(),"settings.json");
                var window=new MainWindow(path,isolatedProfile:true);
                MainWindow=window;
                var open=typeof(MainWindow).GetMethod("OpenSpriteGallery",BindingFlags.NonPublic|BindingFlags.Instance)!;
                int before=Windows.Count;
                open.Invoke(window,null);
                if(Windows.Count!=before || ((FrameworkElement)window.FindName("WorkshopHost")).Visibility!=Visibility.Visible)
                    throw new InvalidOperationException("An inline workshop may not leave a separate hidden window.");
                _=new Window { Title="Auxiliary regression probe" };
                Dispatcher.BeginInvoke(DispatcherPriority.Background,new Action(()=>
                {
                    Exercised=true;
                    window.Close();
                }));
            }
            catch(Exception ex) { Failure=ex; Shutdown(1); }
        }
    }
}
