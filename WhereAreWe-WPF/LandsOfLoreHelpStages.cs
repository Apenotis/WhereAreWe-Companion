#nullable enable
namespace WhereAreWe.Wpf;

internal enum LoreHelpStage { None, MineGate, MineLevers, MineDestination }

internal readonly record struct LoreHelpStageStep(string Name,bool Confirmed,bool CurrentState);

internal static class LandsOfLoreHelpStages
{
    internal const LoreHelpProgress Mask= LoreHelpProgress.MineKeyHeld|LoreHelpProgress.MineGatePassable|
        LoreHelpProgress.MinePitActive|LoreHelpProgress.MinePortalReady|LoreHelpProgress.MinePortalDestinationReached;

    internal static IReadOnlyList<LoreHelpStageStep> Describe(LoreHelpStage kind,bool en,LoreHelpProgress progress)
    {
        LoreHelpStageStep Step(string de,string english,LoreHelpProgress mask,bool current) =>
            new(en?english:de,(progress & mask)!=0,current);
        return kind switch
        {
            LoreHelpStage.MineGate =>
            [
                Step("Passender Schlüssel im Inventar","Matching key in inventory",LoreHelpProgress.MineKeyHeld,true),
                Step("Tor passierbar","Gate passable",LoreHelpProgress.MineGatePassable,true)
            ],
            LoreHelpStage.MineLevers =>
            [
                Step("Übergang zum Ziel aktiv","Passage to the destination active",LoreHelpProgress.MinePortalReady,true),
                Step("Nebenweg: Fallgrube aktiv","Alternate route: pit active",LoreHelpProgress.MinePitActive,true)
            ],
            LoreHelpStage.MineDestination =>
            [
                Step("Zielfeld erreicht","Destination reached",LoreHelpProgress.MinePortalDestinationReached,false)
            ],
            _=>[]
        };
    }
}