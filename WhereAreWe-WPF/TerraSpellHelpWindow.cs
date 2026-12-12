#nullable enable
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

internal sealed class TerraSpellHelpWindow : CompanionHelpWindow
{
    private readonly TextBlock name = new() { FontSize = 18, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock cost = new() { Margin = new(0, 7, 0, 7), TextWrapping = TextWrapping.Wrap };
    private readonly TextBlock effect = new() { TextWrapping = TextWrapping.Wrap };
    internal bool English { get; }
    internal TerraSpellContext.Selection? Selection { get; private set; }

    internal TerraSpellHelpWindow(bool english)
    {
        English = english;
        Title = english ? "Terra: Selected spell" : "Terra: Gewählter Zauber";
        ShowActivated = false;
        ShowInTaskbar = false;
        Focusable = false;
        Width = 342;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        var panel = new StackPanel { Margin = new(16) };
        panel.Children.Add(name); panel.Children.Add(cost); panel.Children.Add(effect);
        Content = panel;
    }

    internal void UpdateSpell(TerraSpellContext.Selection selected)
    {
        Selection = selected;
        var (character, spell, points, gems, available) = selected;
        name.Text = $"{(English ? spell.En : spell.De)} ({character})";
        cost.Text = English ? $"{points} SP · {gems} gems · {available} SP available" :
            $"{points} ZP · {gems} Edelsteine · {available} ZP verfügbar";
        effect.Text = English ? spell.EffectEn : spell.EffectDe;
    }
}
