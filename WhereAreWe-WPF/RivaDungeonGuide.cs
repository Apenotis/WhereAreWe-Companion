#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed class RivaDungeonGuide : Window
{
    internal static (string Title,string Body)[] Steps(bool english)=>english
        ? [
            ("1. Get the assignment","Visit the priestess at the Temple of Firun in southern Riva and ask about the cemetery. Take a shovel, a light source, and healing supplies. Make a separate save before going down."),
            ("2. Find the entrance","Enter Boron's Field. Of the three graves opposite the entrance, investigate the middle one. Dig until you uncover the boards, then descend. The barred vampire tomb is not the entrance."),
            ("3. Find the real gravedigger","Search the rooms below the cemetery. A golem guards a room with bodies. Examine the bodies after the fight: finding the real gravedigger tells you what you need to finish the quest."),
            ("4. Optional: open the side crypt","Take the pliers and black crypt key from the druid's personal chest. At the locked side crypt, use pliers to remove the wall amulet, then use the key. Pick up the protective amulets by the coffin; the coffin itself does not need to be opened."),
            ("5. Return to the surface","Leave by the way you came in. With the discovery made, confront the impostor at the gravedigger's house. Prepare spells or magical weapons for the Heshthots.")
          ]
        : [
            ("1. Auftrag holen","Sprich im Firun-Tempel im Süden Rivas mit der Geweihten über den Friedhof. Nimm eine Schaufel, Licht und Heilmittel mit. Lege vor dem Abstieg einen separaten Spielstand an."),
            ("2. Eingang finden","Betritt den Boronsacker. Untersuche das mittlere der drei Gräber gegenüber dem Eingang. Grabe bis zu den Holzplanken und steige hinab. Das vergitterte Vampirgrab ist nicht der Eingang."),
            ("3. Den echten Totengräber finden","Durchsuche die Räume unter dem Friedhof. Ein Golem bewacht eine Kammer mit Leichen. Untersuche sie nach dem Kampf: Der Fund des echten Totengräbers liefert den Hinweis, den du für den Abschluss brauchst."),
            ("4. Optional: die Seitengruft öffnen","Nimm aus der persönlichen Truhe des Druiden die Zange und den schwarzen Gruftschlüssel mit. Entferne vor der verriegelten Seitengruft das Wandamulett mit der Zange und öffne dann mit dem Schlüssel. Nimm die Schutzamulette am Sarg mit; den Sarg selbst musst du nicht öffnen."),
            ("5. Zurück an die Oberfläche","Verlasse die Gruft über den Einstieg. Mit dem Fund kannst du den falschen Totengräber in seinem Haus stellen. Halte für die Heshthots Zauber oder magische Waffen bereit.")
          ];

    internal RivaDungeonGuide(bool english)
    {
        Title=english?"Shadows over Riva · Boron's Field":"Schatten über Riva · Boronsacker";
        Width=Math.Min(640,SystemParameters.WorkArea.Width);
        Height=Math.Min(575,SystemParameters.WorkArea.Height*.88);
        MinWidth=300;MinHeight=240;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        ShowInTaskbar=false;
        Background=new SolidColorBrush(Color.FromRgb(16,25,31));
        Foreground=Brushes.WhiteSmoke;
        FontFamily=new FontFamily("Segoe UI");FontSize=14;
        var body=new StackPanel{Margin=new Thickness(16)};
        body.Children.Add(new TextBlock{Text=english?"Boron's Field: the crypt":"Boronsacker: die geheime Gruft",FontSize=23,
            FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
        body.Children.Add(new TextBlock{Text=english?"Spoilers • Guide only, not a live dungeon map.":"Spoiler • Anleitung, keine Live-Karte der Gruft.",
            Foreground=Brushes.Khaki, Margin=new Thickness(0,4,0,10),TextWrapping=TextWrapping.Wrap});
        foreach(var (heading,copy) in Steps(english))
        {
            var block=new StackPanel();
            block.Children.Add(new TextBlock{Text=heading,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap});
            block.Children.Add(new TextBlock{Text=copy,Margin=new Thickness(0,4,0,0),TextWrapping=TextWrapping.Wrap});
            body.Children.Add(new Border{Child=block,Background=new SolidColorBrush(Color.FromRgb(35,52,62)),
                CornerRadius=new CornerRadius(5),Padding=new Thickness(10),Margin=new Thickness(0,0,0,8)});
        }
        Content=new ScrollViewer{Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
    }
}

