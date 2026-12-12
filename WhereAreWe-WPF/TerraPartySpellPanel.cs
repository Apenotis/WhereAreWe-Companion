#nullable enable
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

internal sealed class TerraPartySpellPanel : StackPanel
{
    private readonly bool english;
    private readonly ComboBox member = new() { Margin = new(0, 0, 0, 9) };
    private readonly StackPanel spells = new();
    private TerraPartySpells.Character[] party = [];
    private bool updating;
    internal TerraPartySpellPanel(bool english)
    {
        this.english = english;
        Children.Add(Line(T("Figur aus der laufenden Partie wählen. Das Fenster erklärt bekannte Zauber; es wirkt sie nicht.",
            "Choose a character from the running game. This panel explains learned spells; it cannot cast them.")));
        System.Windows.Automation.AutomationProperties.SetName(member, T("Figur wählen", "Choose character"));
        Children.Add(member);
        Children.Add(spells);
        member.SelectionChanged += (_, _) => { if (!updating) Draw(); };
        Draw();
    }

    internal void UpdateParty(TerraPartySpells.Character[] next)
    {
        if (next.Length == party.Length && next.Zip(party).All(pair =>
            pair.First.Name == pair.Second.Name && pair.First.Slot == pair.Second.Slot &&
            pair.First.SpellPoints == pair.Second.SpellPoints && pair.First.Level == pair.Second.Level &&
            pair.First.School == pair.Second.School && pair.First.Spells.SequenceEqual(pair.Second.Spells)))
            return;
        var old = member.SelectedIndex is var index && index >= 0 && index < party.Length ? party[index] : null;
        updating = true;
        try
        {
            party = next;
            member.ItemsSource = next.Select(c => $"{c.Slot + 1}. {c.Name}").ToArray();
            member.SelectedIndex = old == null ? -1 : Array.FindIndex(next, c =>
                c.Slot == old.Slot && c.Name == old.Name && c.School == old.School);
            member.IsEnabled = next.Length > 0;
        }
        finally { updating = false; }
        Draw();
    }

    private void Draw()
    {
        spells.Children.Clear();
        if (party.Length == 0)
        {
            member.IsEnabled = false;
            spells.Children.Add(Line(T("Keine verlässlichen Gruppendaten. Das Zauberlexikon bleibt verfügbar.",
                "No reliable party data. The spell reference is still available.")));
            return;
        }
        if (member.SelectedIndex < 0 || member.SelectedIndex >= party.Length)
        {
            spells.Children.Add(Line(T("Bitte eine Figur wählen.", "Choose a character.")));
            return;
        }
        var active = party[member.SelectedIndex];
        if (active.School == null)
        {
            spells.Children.Add(Line(T("Diese Klasse wirkt keine Zauber.", "This class does not cast spells.")));
            return;
        }
        spells.Children.Add(Line(T($"Aktuelle Zauberpunkte: {active.SpellPoints}", $"Current spell points: {active.SpellPoints}")));
        if (active.Spells.Length == 0)
            spells.Children.Add(Line(T("Keine erlernten Zauber erkannt.", "No learned spells detected.")));
        foreach (var (spell, lesson) in active.Spells)
        {
            int sp = lesson.Points * (lesson.PerLevel ? active.Level : 1);
            string cost = sp + T(" ZP", " SP") +
                (lesson.Gems > 0 ? $" + {lesson.Gems} " + T("Edelstein(e)", "gem(s)") : "");
            if (sp > active.SpellPoints) cost += T(" · nicht genug ZP", " · not enough SP");
            spells.Children.Add(Line($"{T(spell.De, spell.En)} · {cost}", bold: true));
            spells.Children.Add(Line(T(spell.EffectDe, spell.EffectEn)));
        }
    }

    private string T(string de, string en) => english ? en : de;
    private static TextBlock Line(string text, bool bold = false) => new()
    {
        Text = text, TextWrapping = TextWrapping.Wrap, Margin = new(0, 0, 0, bold ? 2 : 8),
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal
    };
}
