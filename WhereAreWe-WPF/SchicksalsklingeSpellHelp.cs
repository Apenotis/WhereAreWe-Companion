#nullable enable
using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal sealed partial class SchicksalsklingeSpellHelp : CompanionHelpWindow
{
    internal enum Availability { Available, Situational, NoStandardEffect, Documented }
    internal sealed record Spell(string De,string En,string GroupDe,string GroupEn,string EffectDe,string EffectEn,string Terms,Availability Status,string? NativeName=null);

    private readonly TextBox query=new(){Name="SpellQuery",Margin=new Thickness(0,0,10,0),Padding=new Thickness(6,4,6,4)};
    private readonly ComboBox language=new(){Name="SpellLanguage",Width=102};
    private readonly TextBlock prompt=new(){Margin=new Thickness(0,0,0,5),TextWrapping=TextWrapping.Wrap};
    private readonly TextBlock status=new(){Margin=new Thickness(0,0,0,8)};
    private readonly StackPanel rows=new(){Name="SpellResults"};
    private readonly ScrollViewer scroller;
    private readonly bool starTrail;
    private readonly bool riva;
    private string[]? nativeAliases;
    private static readonly Brush PanelBackground=BrushFor(35,52,62);
    private static readonly Brush Secondary=BrushFor(180,204,215);
    private static Brush BrushFor(byte r,byte g,byte b)
    {
        var brush=new SolidColorBrush(Color.FromRgb(r,g,b)); brush.Freeze(); return brush;
    }

    internal SchicksalsklingeSpellHelp(bool english,bool starTrail=false,bool riva=false,string[]? nativeAliases=null)
    {
        this.starTrail=starTrail;
        this.riva=riva;
        this.nativeAliases=nativeAliases;
        Width=Math.Min(640,SystemParameters.WorkArea.Width);
        Height=Math.Min(555,SystemParameters.WorkArea.Height*.88);
        MinWidth=295; MinHeight=260;
        WindowStartupLocation=WindowStartupLocation.CenterOwner;
        ShowInTaskbar=false;
        FontFamily=new FontFamily("Segoe UI"); FontSize=14;
        var body=new DockPanel{Margin=new Thickness(16),LastChildFill=true};
        var header=new StackPanel{Margin=new Thickness(0,0,0,8)};
        DockPanel.SetDock(header,Dock.Top); body.Children.Add(header);
        header.Children.Add(prompt);
        var filter=new DockPanel{LastChildFill=true};
        DockPanel.SetDock(language,Dock.Right);
        language.Items.Add("Deutsch"); language.Items.Add("English");
        language.SelectedIndex=english?1:0;
        filter.Children.Add(language); filter.Children.Add(query); header.Children.Add(filter);
        DockPanel.SetDock(status,Dock.Bottom); body.Children.Add(status);
        scroller=new ScrollViewer{Content=rows,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled};
        body.Children.Add(scroller); Content=body;
        query.TextChanged+=(_,_)=>RefreshRows();
        language.SelectionChanged+=(_,_)=>RefreshRows();
        Loaded+=(_,_)=>query.Focus();
        PreviewKeyDown+=(_,e)=>{if(e.Key==Key.Escape){e.Handled=true;Close();}};
        RefreshRows();
    }

    internal void UpdateNativeAliases(string[]? names)
    {
        if(ReferenceEquals(nativeAliases,names))return;
        nativeAliases=names;
        RefreshRows();
    }

    internal static IReadOnlyList<Spell> Search(string value,bool starTrail=false,bool riva=false,string[]? nativeAliases=null)
    {
        var words=value.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
        const CompareOptions comparison=CompareOptions.IgnoreCase|CompareOptions.IgnoreNonSpace;
        return (riva ? RivaSpells.Value : starTrail ? StarSpells.Value : Spells)
            .Select((spell,i)=>nativeAliases is {Length:85}? spell with {NativeName=nativeAliases[i]} : spell)
            .Where(spell =>
        {
            string haystack=string.Join(' ',spell.De,spell.En,spell.GroupDe,spell.GroupEn,spell.EffectDe,spell.EffectEn,spell.Terms,spell.NativeName);
            return words.All(word=>CultureInfo.InvariantCulture.CompareInfo.IndexOf(haystack,word,comparison)>=0);
        }).OrderByDescending(spell=>string.Equals(spell.NativeName,value.Trim(),StringComparison.OrdinalIgnoreCase))
          .ThenByDescending(spell=>value.Trim().Length!=0 &&
            (CultureInfo.InvariantCulture.CompareInfo.IndexOf(spell.De,value.Trim(),comparison)>=0 ||
             CultureInfo.InvariantCulture.CompareInfo.IndexOf(spell.En,value.Trim(),comparison)>=0 ||
             string.Equals(spell.NativeName,value.Trim(),StringComparison.OrdinalIgnoreCase))).ToArray();
    }

    private void RefreshRows()
    {
        bool english=language.SelectedIndex==1;
        Title=riva ? (english?"Shadows over Riva · Spell guide":"Schatten über Riva · Zauberhilfe")
            : starTrail ? (english?"Star Trail · Spell guide":"Sternenschweif · Zauberhilfe")
            : (english?"Blade of Destiny · Spell guide":"Schicksalsklinge · Zauberhilfe");
        prompt.Text=riva || starTrail ? (english ? "Manual spell guide: search by name or effect. Not a list of the current hero's spells."
            : "Manuelles Nachschlagewerk: Suche nach Name oder Wirkung. Zeigt nicht die Zauber der gewählten Figur.")
            : english?"Search by name or effect, e.g. light, healing or door.":"Suche nach Name oder Wirkung, z. B. Licht, Heilung oder Tür.";
        AutomationProperties.SetName(query,english?"Search spells":"Zauber suchen");
        AutomationProperties.SetName(language,english?"Guide language":"Sprache der Hilfe");
        var matches=Search(query.Text,starTrail,riva,nativeAliases);
        status.Text=english?$"{matches.Count} spells · Classic edition":$"{matches.Count} Zauber · Classic-Version";
        rows.Children.Clear();
        foreach(var spell in matches)
        {
            var card=new StackPanel();
            var main=new TextBlock{Text=english?spell.En:spell.De,FontWeight=FontWeights.SemiBold,TextWrapping=TextWrapping.Wrap};
            var label=new TextBlock{Foreground=Secondary,FontSize=12,TextWrapping=TextWrapping.Wrap,
                Text=(english?spell.GroupEn:spell.GroupDe)+(spell.En==spell.De?"":english?$" · DE: {spell.De}":$" · EN: {spell.En}")};
            if(spell.NativeName is {} native && !native.Equals(spell.En,StringComparison.OrdinalIgnoreCase) && !native.Equals(spell.De,StringComparison.OrdinalIgnoreCase))
                label.Text += english?$" · In game: {native}":$" · Im Spiel: {native}";
            var availability=spell.Status switch
            {
                Availability.Situational=>english?"Situational":"Situationsabhängig",
                Availability.NoStandardEffect=>english?"No standard effect in Classic":"Kein regulärer Effekt in Classic",
                Availability.Documented=>english?"Documented; in-game use not verified here":"Dokumentiert; Anwendung im Spiel hier nicht geprüft",
                _=>null
            };
            if(availability!=null)
                label.Text += " · " + availability;
            var effect=new TextBlock{Text=english?spell.EffectEn:spell.EffectDe,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,3,0,0)};
            card.Children.Add(main); card.Children.Add(label); card.Children.Add(effect);
            rows.Children.Add(new Border{Background=PanelBackground,CornerRadius=new CornerRadius(5),Padding=new Thickness(10,7,10,8),
                Margin=new Thickness(0,0,5,7),Child=card});
        }
        if(matches.Count==0)
            rows.Children.Add(new TextBlock{Text=english?"No spells match. Try a shorter word.":"Keine Treffer. Versuch es mit einem kürzeren Stichwort.",TextWrapping=TextWrapping.Wrap});
        scroller.ScrollToTop();
    }
}

