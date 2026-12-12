#nullable enable
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

internal sealed partial class CloudsGuideWindow
{
    // A compact field reference, not a second casting or inventory menu. Names in
    // parentheses give the English game label when a German edition uses another form.
    internal sealed record FieldReference(Localized Title, Localized Detail, bool Quest = false, Localized? Offer = null);
    internal static readonly FieldReference[] CoreFieldReferences =
    [
        new(new("Licht (Light)","Light"),new("1 Zauberpunkt. Erhellt dunkle Innenräume bis zur nächsten Rast.", "1 spell point. Keeps a dark area lit until the party rests.")),
        new(new("Erwachen (Awaken)","Awaken"),new("1 Zauberpunkt. Weckt schlafende Gruppenmitglieder.", "1 spell point. Wakes sleeping party members.")),
        new(new("Erste Hilfe (First Aid)","First Aid"),new("1 Zauberpunkt. Einem Gruppenmitglied 6 Trefferpunkte zurückgeben.", "1 spell point. Restore 6 hit points to one party member.")),
        new(new("Schweben (Levitate)","Levitate"),new("5 Zauberpunkte. Hilft gegen Stürze in Gruben und durch Wolken. Vor dem Betreten einer gefährlichen Stelle wirken.", "5 spell points. Prevents falls into pits and through clouds; cast before stepping onto a dangerous tile.")),
        new(new("Sprung (Jump)","Jump"),new("4 Zauberpunkte. Überspringt ein Feld, aber keine Wände. Nicht im Kampf.", "4 spell points. Jump over one square, not through walls. Unavailable in combat.")),
        new(new("Lloyds Leuchtfeuer (Lloyd's Beacon)","Lloyd's Beacon"),new("6 Zauberpunkte und 2 Edelsteine. Erst einen Rückkehrpunkt setzen, dann erneut wirken, um ihn anzusteuern.", "6 spell points and 2 gems. Set an anchor first, then cast again to return to it.")),
        new(new("Zauberauge (Wizard Eye)","Wizard Eye"),new("5 Zauberpunkte und 2 Edelsteine. Gibt Überblick im Originalspiel; der Companion zeichnet auch ohne diesen Zauber.", "5 spell points and 2 gems. Provides an overview in the game; the Companion can map without this spell.")),
        new(new("Zeitverzerrung (Time Distortion)","Time Distortion"),new("8 Zauberpunkte. Ermöglicht einen Rückzug aus dem Kampf.", "8 spell points. A way to retreat from combat.")),
        XeenContextHelp.Bodybuilding,
        new(new("Tag des Schutzes (Day of Protection)","Day of Protection"),new("75 Zauberpunkte und 10 Edelsteine. Kombiniert Licht und mehrere Schutz- und Stärkungszauber für die Gruppe.", "75 spell points and 10 gems. Combines light with several party protections and enhancements.")),
        new(new("Xeens Schwert (Xeen Slayer Sword)","Xeen Slayer Sword"),new("Cloudside: Die besondere Waffe für die Konfrontation mit Lord Xeen. Gib sie einem Gruppenmitglied, das sie führen kann.", "Cloudside: the special weapon for the Lord Xeen encounter. Give it to a party member who can wield it."),true),
        new(new("Energiescheibe (Energy Disk)","Energy Disk"),new("Darkside: Ellinger stellt je fünf Scheiben eine weitere Etappe von Schloss Kalindra wieder her.", "Darkside: every five disks let Ellinger restore another stage of Castle Kalindra."),true),
        new(new("Seelenbox (Soul Box)","Soul Box"),new("Darkside: Bringe die leere Box zu Corak. Erst mit Corak darin dient sie beim Besuch bei Alamar ihrem Zweck.", "Darkside: take the empty box to Corak. Only once he is inside is it ready for the visit to Alamar."),true),
        new(new("Öffnungsklang (Chime of Opening)","Chime of Opening"),new("World of Xeen: Picards Gegenstand hebt die Sperre im Dunklen Turm auf.", "World of Xeen: Picard's reward removes the Darkstone Tower barrier."),true)
    ];

    internal static IEnumerable<FieldReference> FieldReferences => CoreFieldReferences.Concat(ExtraXeenSpells);

    private void AddFieldReference(TabControl tabs, bool combined)
    {
        var page = Page(tabs,T("Nachschlagen","Field reference"));
        page.Children.Add(Text(T("Ausgewählte Zauber, Talente und Schlüsselgegenstände. Wirken, Lernen und Ausrüsten bleiben im Spiel.",
            "Selected spells, talents and key items. Cast, learn and equip in the original game.")));
        var search = new TextBox { Name="XeenReferenceSearch", Margin = new(0,0,0,8) };
        page.Children.Add(new Label { Content = T("Zauber, Talent oder Gegenstand suchen","Find a spell, talent or item"), Target=search });
        page.Children.Add(search);
        var spoilers = new CheckBox { Content=T("Questgegenstände anzeigen (Spoiler)","Show quest items (spoilers)"), Margin = new(0,0,0,8) };
        page.Children.Add(spoilers);
        var results = new StackPanel();
        page.Children.Add(results);
        void Filter()
        {
            string query = search.Text.Trim();
            results.Children.Clear();
            foreach(var entry in FieldReferences)
            {
                if(entry.Quest && spoilers.IsChecked!=true) continue;
                if(entry.Quest && (entry.Title.En=="Xeen Slayer Sword" ? IsDark :
                    entry.Title.En=="Chime of Opening" ? !combined : !IsDark)) continue;
                if(!entry.Title.De.Contains(query,StringComparison.CurrentCultureIgnoreCase) &&
                   !entry.Title.En.Contains(query,StringComparison.CurrentCultureIgnoreCase)) continue;
                results.Children.Add(new Expander { Header=Tr(entry.Title), Content=Text(entry.Offer is { } offer
                    ? $"{Tr(entry.Detail)}\n\n{Tr(offer)}" : Tr(entry.Detail)), Margin=new(0,3,0,3) });
            }
            if(results.Children.Count==0)
                results.Children.Add(Text(T("Kein passender Eintrag.","No matching entry.")));
        }
        search.TextChanged+=(_,_)=>Filter();
        spoilers.Checked+=(_,_)=>Filter();
        spoilers.Unchecked+=(_,_)=>Filter();
        Filter();
    }
}
