#nullable enable
namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private TerraSpellHelpWindow? terraSpellHelp;
    private TerraSpellContext.Selection? terraSpellCandidate;
    private TerraSpellContext.Selection? terraSpellDismissed;

    private void UpdateTerraSpellHelp(TerraSpellContext.Selection? selected)
    {
        if (selected == null)
        {
            ResetTerraSpellHelp();
            return;
        }
        // A single potentially mixed snapshot during a native menu transition must not open help.
        if (selected != terraSpellCandidate)
        {
            terraSpellCandidate = selected;
            return;
        }
        if (terraSpellDismissed is { } dismissed && dismissed.Character == selected.Character &&
            dismissed.Spell.Id == selected.Spell.Id) return;
        terraSpellDismissed = null;
        if (terraSpellHelp is { } wrongLanguage && wrongLanguage.English != settings.EnglishUi)
        {
            terraSpellHelp = null;
            wrongLanguage.Close();
        }
        if (terraSpellHelp is { } existing)
        {
            if (existing.Selection != selected) existing.UpdateSpell(selected);
            return;
        }
        if (!IsVisible || WindowState == System.Windows.WindowState.Minimized) return;
        var window = new TerraSpellHelpWindow(settings.EnglishUi) { Owner = this };
        window.Left = Left + 16;
        window.Top = Top + 60;
        terraSpellHelp = window;
        window.Closed += (_, _) => { if (terraSpellHelp == window) terraSpellHelp = null; };
        window.Closing += (_, _) =>
        {
            if (terraSpellHelp == window && terraSpellCandidate != null && window.Selection == terraSpellCandidate)
                terraSpellDismissed = terraSpellCandidate;
        };
        window.UpdateSpell(selected);
        window.Show();
    }

    private void ResetTerraSpellHelp()
    {
        terraSpellCandidate = null;
        terraSpellDismissed = null;
        terraSpellHelp?.Close();
    }
}
