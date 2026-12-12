#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class XeenContextChecks
{
    private static void Need(bool condition, string message)
    { if (!condition) throw new InvalidOperationException(message); }

    internal static void Run()
    {
        var ready = "\u0001\t000\v000\u0003cCast Spell\n\nSeymour\u0003l\n\nSpell Ready:\u0003c\n\n\f09Light\fd\u0002\u0003l\n\v082Cost\u0003r\t0001/0\u0003l\nCur SP\u0003r\t0009\u0001"u8;
        var row = "\v015\t011\f15\u0003lSchweben \u0003r\t0005/0\fd\u0003l\t004\v110S.P. - 4950\u0001"u8;
        var unselected = "\v015\t011\f 9\u0003lSchweben \u0003r\t0005/0\fd\u0003l\t004\v110S.P. - 4950\u0001"u8;
        Need(XeenContextHelp.ReadSpell(0x1a32,ready) is { Character:"Seymour",Points:1,Gems:0,Available:9 } s && s.Entry.Title.En == "Light","native ready spell");
        Need(XeenContextHelp.ReadSpell(0x196c,row) is { Points:5,Gems:0,Available:4950 } r && r.Entry.Title.En == "Levitate","marked DE row");
        Need(XeenContextHelp.ReadSpell(0x196c,unselected) == null && XeenContextHelp.ReadSpell(0x19f6,ready) == null,"unmarked or stale spell does not open");
        byte[] pose = [6,6,0,18,14,11,1,6,0,0,1,30,1,30];
        var en = "Bodybuilder\n\nWho will\nlearn?\n\v055F1 - F6"u8;
        var de = "\u0003c\v000\t000Bodybuilder\n\nWer will\nlernen?\n\v055F1 - F6"u8;
        Need(XeenContextHelp.ReadOffer(0x1bcc,true,0,pose,en)?.Entry == XeenContextHelp.Bodybuilding &&
            XeenContextHelp.ReadOffer(0x1bcc,false,0,pose,de)?.Entry == XeenContextHelp.Bodybuilding,"Arnold DE and EN");
        Need(XeenContextHelp.ReadOffer(0x19f6,true,0,pose,en) == null &&
            XeenContextHelp.ReadOffer(0x1bcc,true,1,pose,en) == null &&
            XeenContextHelp.ReadOffer(0x1bcc,true,0,pose,"Other dialogue"u8) == null,"closed, opposite side, and unrelated prompts");
        pose[12] = 3;
        Need(XeenContextHelp.ReadOffer(0x1bcc,true,0,pose,en) == null,"stale dialogue at another trainer");
        var redEn = "Red Liquid\n\nWho will\ndrink?\n\v055F1 - F6"u8;
        var redDe = "Rote Fl}ssigkeit\n\nWer will\ntrinken?\n\v055F1 - F6"u8;
        pose[10]=0; pose[11]=5; pose[12]=7; pose[13]=33;
        Need(XeenContextHelp.ReadOffer(0x1bcc,false,0,pose,redDe)?.Entry.Detail.De.Contains("+2") == true &&
            XeenContextHelp.ReadOffer(0x1bcc,true,0,pose,redEn)?.Entry.Detail.En.Contains("Diseased") == false &&
            XeenContextHelp.ReadOffer(0x19f6,true,0,pose,redEn) == null,"mine, both languages, and no popup without dialogue");
        pose[11]=2; pose[12]=26; pose[13]=30;
        Need(XeenContextHelp.ReadOffer(0x1bcc,true,1,pose,redEn)?.Entry.Detail.En.Contains("Diseased") == true &&
            XeenContextHelp.ReadOffer(0x1bcc,false,1,pose,redDe)?.Entry.Detail.De.Contains("+5") == true &&
            XeenContextHelp.ReadOffer(0x1bcc,true,0,pose,redEn) == null,"same color gives a different effect only at the verified barrel");
        var catalog=CloudsGuideWindow.FieldReferences.Where(r=>!r.Quest && r.Offer==null).ToArray();
        Need(catalog.Length==76 && catalog.Select(r=>r.Title.En).Distinct(StringComparer.Ordinal).Count()==76 &&
            catalog.All(r=>!string.IsNullOrWhiteSpace(r.Detail.De) && !string.IsNullOrWhiteSpace(r.Detail.En)),
            "All 76 castable native Xeen labels have bilingual descriptions.");
        Console.WriteLine("PASS Xeen context parser: DE/EN, native prices, stale and unrelated dialogue rejected.");
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    internal static void ScummWatch(int pid,bool english,int seconds)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var process = Process.GetProcessById(pid);
                var session = XeenSession.TryConnect(process) ?? throw new InvalidOperationException("No stock ScummVM game.");
                var window = new MainWindow(Path.Combine(Path.GetTempPath(),"xeen-native-context-"+Guid.NewGuid(),"preferences.json"))
                {
                    ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual,
                    Left = 25, Top = 30, Width = 580, Height = 680
                };
                const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                type.GetField("session",Hidden)!.SetValue(window,session);
                var game = type.GetField("game",Hidden)!;
                type.GetMethod("SwitchGameScope",Hidden)!.Invoke(window,[Enum.Parse(game.FieldType,"Xeen"),session.GameEdition]);
                type.GetMethod("BeginXeenRun",Hidden)!.Invoke(window,[session.ProcessKey]);
                window.Show();
                try
                {
                    ((ComboBox)window.FindName("UiLanguagePicker")).SelectedIndex = english ? 1 : 0;
                    var map=(MapCanvas)window.FindName("Overview");
                    string? last = null;
                    var until=DateTime.UtcNow.AddSeconds(seconds);
                    var frame=new DispatcherFrame();
                    var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(75) };
                    timer.Tick+=(_,_) =>
                    {
                        var hint=window.OwnedWindows.OfType<CompanionHelpWindow>().SingleOrDefault(w=>w.IsVisible);
                        var controls=(hint?.Content as StackPanel)?.Children.OfType<TextBlock>().Select(t=>t.Text).ToArray();
                        string state = controls is null ? "closed" : string.Join(" | ",controls) +
                            $" | nativeFocus={GetForegroundWindow()==process.MainWindowHandle} popupActive={hint!.IsActive}";
                        if (state!=last) Console.WriteLine($"{map.Map?.Level}: {state}");
                        last=state;
                        if(DateTime.UtcNow>=until) frame.Continue=false;
                    };
                    timer.Start();
                    Dispatcher.PushFrame(frame);
                    timer.Stop();
                }
                finally { window.Close(); }
            }
            catch(Exception e) { error=e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error != null) throw error;
    }

    internal static void Live(int pid, bool english, bool barrel = false)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var process = Process.GetProcessById(pid);
                var session = DosBoxEobSession.XeenDosSession.Connect(process) ?? throw new InvalidOperationException("No stock Xeen map.");
                var window = new MainWindow(Path.Combine(Path.GetTempPath(),"xeen-context-"+Guid.NewGuid(),"preferences.json"))
                    { ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual,
                        Left = Math.Max(520, SystemParameters.WorkArea.Right - 700), Top = 30,
                        Width = 650, Height = 680 };
                const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(MainWindow);
                type.GetField("session",Hidden)!.SetValue(window,session);
                var game = type.GetField("game",Hidden)!;
                type.GetMethod("SwitchGame",Hidden)!.Invoke(window,[Enum.Parse(game.FieldType,"Xeen")]);
                type.GetMethod("BeginXeenRun",Hidden)!.Invoke(window,[session.ProcessKey]);
                window.Show();
                try
                {
                    var language = (ComboBox)window.FindName("UiLanguagePicker");
                    language.SelectedIndex = english ? 1 : 0;
                    var map=(MapCanvas)window.FindName("Overview");
                    int level = barrel ? (english ? 286 : 33) : 30;
                    Wait(() => map.Map?.Level == level && map.Party >= 0,"live map at the interaction spot");
                    if (barrel)
                    {
                        Need(!window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"no barrel hint from proximity");
                        Console.WriteLine("READY at the barrel. Open the offer, do not drink.");
                        Wait(() => window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"context window appears");
                        var hint = window.OwnedWindows.OfType<CompanionHelpWindow>().Single();
                        var hintText = ((StackPanel)hint.Content).Children.OfType<TextBlock>().Select(t => t.Text).ToArray();
                        Need(hintText[0] == (english ? "Red liquid" : "Rote Flüssigkeit") &&
                            hintText[2].Contains(english ? "5 Might" : "+2 Stärke") &&
                            hintText[2].Contains(english ? "Diseased" : "Dauerhaft"),"correct separate effect, not just color");
                        Need(GetForegroundWindow()==process.MainWindowHandle && !hint.IsActive,"native game keeps focus");
                        Console.WriteLine("OFFER: exact barrel effect verified. Cancel in game.");
                        Wait(() => !window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"native Escape closes drink help");
                        Console.WriteLine("PASS before drinking, exact effect, no proximity popup, no stolen focus.");
                        return;
                    }
                    Need(!window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"no window from proximity");
                    Console.WriteLine("READY at Arnold: speak without choosing a character.");
                    Wait(() => window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"context window appears");
                    var popup = window.OwnedWindows.OfType<CompanionHelpWindow>().Single();
                    var text = ((StackPanel)popup.Content).Children.OfType<TextBlock>().Select(t => t.Text).ToArray();
                    Need(text[0]=="Bodybuilding" && text[1].Contains(english ? "1,000 gold" : "1.000 Gold") &&
                        text[2].Contains(english ? "per character level" : "pro Charakterstufe"),"localized effect and price");
                    Need(GetForegroundWindow()==process.MainWindowHandle && !popup.IsActive,"the game keeps keyboard focus");
                    Need(map.Map?.Level == 30 && map.Party >= 0,"context retains live map");
                    Console.WriteLine("OFFER: effect, price and focus verified. Cancel in the native game.");
                    Wait(() => !window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"native Escape closes help");
                    Need(GetForegroundWindow()==process.MainWindowHandle,"game still has focus");
                    Console.WriteLine("PASS Arnold live: no proximity popup, localized offer, no focus change, and Escape closes.");
                    Console.WriteLine("READY for native spell menu.");
                    Wait(() => window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"ready spell window appears");
                    var spell = window.OwnedWindows.OfType<CompanionHelpWindow>().Single();
                    var spellBody = ((StackPanel)spell.Content).Children.OfType<TextBlock>().Select(t => t.Text).ToArray();
                    Need(spellBody[0].StartsWith(english ? "Light" : "Licht",StringComparison.Ordinal) &&
                        spellBody[1].StartsWith(english ? "1 SP" : "1 ZP",StringComparison.Ordinal) &&
                        GetForegroundWindow()==process.MainWindowHandle,"ready spell, cost and focus");
                    Console.WriteLine("SPELL: ready text verified. Open the list without selecting.");
                    Wait(() => !window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"unmarked list hides context");
                    Console.WriteLine("LIST: mark Light without casting.");
                    Wait(() => window.OwnedWindows.OfType<CompanionHelpWindow>().Any(),"highlighted spell appears");
                    var highlighted = ((StackPanel)window.OwnedWindows.OfType<CompanionHelpWindow>().Single().Content)
                        .Children.OfType<TextBlock>().First().Text;
                    Need(highlighted == (english ? "Light" : "Licht (Light)"), "highlighted spell uses exact matched reference");
                    Need(map.Map?.Level == 30 && GetForegroundWindow()==process.MainWindowHandle,"native focus and live map retained");
                    Console.WriteLine("LIGHT: now mark Awaken in the same list.");
                    Wait(() => window.OwnedWindows.OfType<CompanionHelpWindow>().Any(w =>
                        ((StackPanel)w.Content).Children.OfType<TextBlock>().First().Text ==
                        (english ? "Awaken" : "Erwachen (Awaken)")),"second spell replaces the first");
                    Console.WriteLine("PASS contextual spell: ready, unmarked and highlighted rows.");
                }
                finally { window.Close(); }
            }
            catch(Exception ex) { error=ex; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start(); thread.Join();
        if (error != null) throw error;
    }

    private static void Wait(Func<bool> done,string reason)
    {
        var frame = new DispatcherFrame();
        var clock=Stopwatch.StartNew();
        var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(50) };
        timer.Tick+=(_,_)=>{ if(done() || clock.Elapsed.TotalSeconds>55) frame.Continue=false; };
        timer.Start(); Dispatcher.PushFrame(frame); timer.Stop();
        Need(done(),reason);
    }
}
