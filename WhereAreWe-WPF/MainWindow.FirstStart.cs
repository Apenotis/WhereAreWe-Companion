#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private void RunFirstStart()
    {
        if (closed || settings.WelcomeCompleted != false) return;
        bool? english = null;
        var language = WelcomeDialog("WhereAreWe Companion", "FirstStartLanguage", out var intro);
        intro.Children.Add(WelcomeText("1 / 3  ·  SPRACHE / LANGUAGE", 12, accent: true));
        intro.Children.Add(WelcomeText("Willkommen!\nWelcome!", 30, bold: true));
        intro.Children.Add(WelcomeText("Wähle deine Sprache. Danach gestaltest du deine Karte.\nChoose your language, then give your map its own look.", 15));
        var languages = WelcomeActions(intro);
        WelcomeButton(languages, "FirstStartGerman", "Deutsch", () => { english = false; language.Close(); }, accent: true);
        WelcomeButton(languages, "FirstStartEnglish", "English", () => { english = true; language.Close(); });
        WelcomeButton(languages, "FirstStartSkip", "Überspringen / Skip", language.Close);
        language.ShowDialog();
        if (closed) return;
        if (english is not bool choice)
        {
            FinishFirstStart();
            return;
        }

        // Use the real language control so every part of the window updates.
        UiLanguagePicker.SelectedIndex = choice ? 1 : 0;
        var gallery = BuildSpriteGallery(this, showDrawer: null, startOnMap: true, firstRun: true)!;
        AutomationProperties.SetAutomationId(gallery, "FirstStartThemes");
        gallery.ShowDialog();
        if (closed) return;

        var tour = WelcomeDialog(Ui("Deine ersten Schritte", "Your first steps"), "FirstStartTour", out var body);
        body.Children.Add(WelcomeText(Ui("3 / 3  ·  KURZER RUNDGANG", "3 / 3  ·  QUICK TOUR"), 12, accent: true));
        body.Children.Add(WelcomeText(Ui("Wo finde ich was?", "Where do I find things?"), 27, bold: true));
        AddStop(Ui("Werkzeugkasten", "Toolbox"),
            Ui("Das Zahnrad rechts an der Karte öffnet die Themen und die einzelnen Symbole.",
                "The gear to the right of the map opens themes and individual icons."));
        AddStop(Ui("Kartenbibliothek & Notizen", "Map library & notes"),
            Ui("Oben öffnest du die Kartenbibliothek. Per Rechtsklick auf ein erkundetes Feld schreibst du eine Notiz.",
                "Open the map library from the top bar. Right-click an explored tile to write a note."));
        AddStop(Ui("Einstellungen & Hilfe", "Settings & help"),
            Ui("Sprache und Fenster änderst du in den Einstellungen. Hilfe zur Bedienung findest du oben unter Hilfe.",
                "Change your language and window options in Settings. Find the user guide under Help."));
        bool openDemo = false;
        var actions = WelcomeActions(body);
        WelcomeButton(actions, "FirstStartDemo", Ui("Beispielkarte öffnen", "Open example map"),
            () => { openDemo = true; tour.Close(); }, accent: true);
        WelcomeButton(actions, "FirstStartFinish", Ui("Fertig", "Done"), tour.Close);
        tour.ShowDialog();
        if (closed) return;
        FinishFirstStart();
        if (openDemo && !demo) ToggleDemo(this, new RoutedEventArgs());

        void AddStop(string heading, string copy)
        {
            body.Children.Add(WelcomeText(heading, 16, bold: true));
            body.Children.Add(WelcomeText(copy, 14));
        }
    }

    private void FinishFirstStart()
    {
        settings.WelcomeCompleted = true;
        Persist();
    }

    private Window WelcomeDialog(string title, string id, out StackPanel body)
    {
        var dialog = new Window
        {
            Title = title, Owner = this, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 590, Height = 470, MinHeight = 235, MinWidth = 250, ResizeMode = ResizeMode.CanResizeWithGrip,
            Background = Ink("#182630"), Foreground = Ink("#F0E9D8"), Icon = Icon
        };
        AutomationProperties.SetAutomationId(dialog, id);
        body = new StackPanel { Margin = new Thickness(23, 16, 23, 15) };
        dialog.Content = new ScrollViewer
        {
            Content = body, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility = ScrollBarVisibility.Auto
        };
        FitGalleryToMonitor(dialog, this, 590);
        return dialog;
    }

    private static TextBlock WelcomeText(string text, int size, bool bold = false, bool accent = false) => new()
    {
        Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 9),
        Foreground = Ink(accent ? "#E8BD78" : "#F0E9D8"),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
    };

    private static WrapPanel WelcomeActions(Panel parent)
    {
        var actions = new WrapPanel { Margin = new Thickness(0, 7, 0, 0) };
        parent.Children.Add(actions);
        return actions;
    }

    private static void WelcomeButton(Panel panel, string id, string label, Action click, bool accent = false)
    {
        var button = new Button
        {
            Content = label, Margin = new Thickness(0, 0, 8, 6), Padding = new Thickness(11, 6, 11, 6),
            MinHeight = 36, FontSize = 14
        };
        if (accent)
        {
            button.Background = Ink("#E8BD78");
            button.Foreground = Ink("#17242D");
        }
        AutomationProperties.SetAutomationId(button, id);
        button.Click += (_, _) => click();
        panel.Children.Add(button);
    }
}
