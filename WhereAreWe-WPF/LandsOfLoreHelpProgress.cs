#nullable enable
namespace WhereAreWe.Wpf;

[Flags]
internal enum LoreHelpProgress
{
    None=0, LoraRescued=1, DraracleOfferingAccepted=2,
    SailedToSouthland=4, RolandMet=8, PaulsonRecruited=16,
    CrucibleTaken=32, DawnFreed=64, NichePassageOpened=128,
    DragonRouteOpened=1<<8, BarrierRemoved=1<<9, ElixirCollected=1<<10,
    DawnTrailFound=1<<11, RichardCured=1<<12, WritObtained=1<<13,
    PickObtained=1<<14, RubyObtained=1<<15, SwampWaterReady=1<<16,
    PaulsonKeyObtained=1<<17, HoneyReady=1<<18, EarthPowderReady=1<<19,
    DiamondObtained=1<<20, CobraAndDragonObtained=1<<21,
    UnicornObtained=1<<22, HumanoidObtained=1<<23, PumpRunning=1<<24,
    SilverGobletObtained=1<<25, RecipeDeciphered=1<<26,
    MineKeyHeld=1<<27, MineGatePassable=1<<28, MinePitActive=1<<29,
    MinePortalReady=1<<30, MinePortalDestinationReached=unchecked((int)0x80000000)
}

internal static class LandsOfLoreHelpProgress
{
    internal const int BytesNeeded=452/8+1;

    // Original CD script checkpoints, not visits, dialogue starts or hints viewed.
    // 25: LEVEL2.INF ORDR[392], successful ferry trip with the writ.
    // 29: LEVEL4.INF ORDR[73], meeting Roland.
    // 56: LEVEL7.INF ORDR[66], rescue branch only.
    // 60: LEVEL8.INF ORDR[223], accepted gift; does not prove scroll pickup.
    // 230: LEVEL16.INF ORDR[517], Paulson joins; does not prove key pickup.
    // 359: LEVEL19.INF ORDR[137/140/202/205], crucible awarded.
    // 451: LEVEL27.INF ORDR[377], diamond/freeing Dawn branch.
    internal static LoreHelpProgress Decode(ReadOnlySpan<byte> packed,LoreHelpProgress geometry=0)
    {
        if(packed.Length<8) return LoreHelpProgress.None;
        LoreHelpProgress result=geometry & (LoreHelpProgress.DragonRouteOpened|LoreHelpProgress.MineGatePassable|
            LoreHelpProgress.MinePitActive|LoreHelpProgress.MinePortalReady|LoreHelpProgress.MinePortalDestinationReached);
        if(IsSet(packed,25)) result|=LoreHelpProgress.SailedToSouthland;
        if(IsSet(packed,29)) result|=LoreHelpProgress.RolandMet;
        if(IsSet(packed,56)) result|=LoreHelpProgress.LoraRescued;
        if(IsSet(packed,60)) result|=LoreHelpProgress.DraracleOfferingAccepted;
        if(IsSet(packed,230)) result|=LoreHelpProgress.PaulsonRecruited;
        if(IsSet(packed,359)) result|=LoreHelpProgress.CrucibleTaken;
        if(IsSet(packed,451)) result|=LoreHelpProgress.DawnFreed;
        if(geometry.HasFlag(LoreHelpProgress.NichePassageOpened) && IsSet(packed,142) && IsSet(packed,143) &&
           IsSet(packed,144) && IsSet(packed,145)) result|=LoreHelpProgress.NichePassageOpened;
        // AREA12 action branch needs fuel and working components, not just a click.
        if(IsSet(packed,208) && IsSet(packed,209) && IsSet(packed,210) && IsSet(packed,211))
            result|=LoreHelpProgress.PumpRunning;
        // LEVEL17's cutscene bit itself means the barrier appeared, not that it fell.
        if(IsSet(packed,325) && geometry.HasFlag(LoreHelpProgress.BarrierRemoved))
            result|=LoreHelpProgress.BarrierRemoved;
        // LEVEL18.INF DATA[0x0B0B]: take the charged crucible (all four ingredients applied).
        if(IsSet(packed,310)) result|=LoreHelpProgress.ElixirCollected;
        // Dawn and the alternate dialogue routes set 316 only once the recipe is explained.
        if(IsSet(packed,316)) result|=LoreHelpProgress.RecipeDeciphered;
        // LEVEL24.INF ORDR[846]: the search event on Dawn's trail.
        if(IsSet(packed,312)) result|=LoreHelpProgress.DawnTrailFound;
        // LEVEL28.INF DATA[0x1B88]: Richard drinks the prepared elixir.
        if(IsSet(packed,452)) result|=LoreHelpProgress.RichardCured;
        return result;
    }

    // Work on exact native blocks, never a same-looking wall in some other room.
    internal static LoreHelpProgress Geometry(int area,ReadOnlySpan<byte> walls,ReadOnlySpan<byte> visited=default,int party=-1)
    {
        if(walls.Length!=4096) return LoreHelpProgress.None;
        LoreHelpProgress result=LoreHelpProgress.None;
        if(area==7)
        {
            // ORDR[237] clears all four walls of block 268 after the final press.
            if(Open(walls,268)) result|=LoreHelpProgress.NichePassageOpened;
            // ORDR[262/295]: accepted sapphire / emerald eye clears only its own block.
            // Neither dialogue-only nor an empty level buffer can satisfy this guard.
            if((Open(walls,262) && walls[295*4+3]==66) ||
               (Open(walls,295) && walls[262*4+2]==66))
                result|=LoreHelpProgress.DragonRouteOpened;
        }
        if(area==13)
        {
            // ORDR[83] toggles the separate pit on 52. This is reversible.
            if(Faces(walls,52,38)) result|=LoreHelpProgress.MinePitActive;
            // ORDR[116] sends the party to 14/332 only with these two lever values
            // and after ORDR[83] has armed block 116 with wall type 44.
            if(Faces(walls,116,44) && walls[21*4+2]==31 && walls[85*4]==32)
                result|=LoreHelpProgress.MinePortalReady;
        }
        if(area==14)
        {
            // ORDR[292] uses item 177 on gate block 291. MINE1.WLL marks 12/22
            // as fully open for the two lock-variant series (8..12 / 18..22).
            int door=walls[291*4];
            if(door is 12 or 22 && walls[291*4+2]==door)
                result|=LoreHelpProgress.MineGatePassable;
            // Native discovery proves arrival at the objective, not the route taken.
            if(party==332 || (visited.Length==1024 && (visited[332]&7)==7))
                result|=LoreHelpProgress.MinePortalDestinationReached;
        }
        // LEVEL17.INF DATA[0x06FF]: stable four-side clear after the successful cube animation.
        if(area==17 && Open(walls,240) && walls.IndexOfAnyExcept((byte)0)>=0)
            result|=LoreHelpProgress.BarrierRemoved;
        return result;
    }

    internal static bool UsesInventory(int area) => area is 1 or 7 or 11 or 12 or 14 or 16 or 17 or 22 or 26 or 27 or 28 or 29;

    // Current possession, not a forever-unlocked badge. A later unambiguous story
    // milestone covers consumables already handed in. No local sticky state.
    internal static LoreHelpProgress WithPossession(int area,LoreHelpProgress result,ReadOnlySpan<int> items)
    {
        bool elixir=(result & (LoreHelpProgress.ElixirCollected|LoreHelpProgress.RichardCured))!=0;
        bool cured=result.HasFlag(LoreHelpProgress.RichardCured);
        switch(area)
        {
            case 1 when items.Contains(244)||result.HasFlag(LoreHelpProgress.SailedToSouthland): result|=LoreHelpProgress.WritObtained; break;
            case 7 when items.Contains(246): result|=LoreHelpProgress.SilverGobletObtained; break;
            case 11:
                if(items.Contains(220)||items.Contains(280)) result|=LoreHelpProgress.RubyObtained;
                if(items.Contains(212)||elixir) result|=LoreHelpProgress.SwampWaterReady;
                break;
            case 12 when items.Contains(28): result|=LoreHelpProgress.PickObtained; break;
            case 14 when items.Contains(177): result|=LoreHelpProgress.MineKeyHeld; break;
            case 16 when items.Contains(200)||cured: result|=LoreHelpProgress.PaulsonKeyObtained; break;
            case 17 when items.Contains(213)||elixir: result|=LoreHelpProgress.HoneyReady; break;
            case 22 when items.Contains(214)||elixir: result|=LoreHelpProgress.EarthPowderReady; break;
            case 26 when items.Contains(221)||result.HasFlag(LoreHelpProgress.DawnFreed): result|=LoreHelpProgress.DiamondObtained; break;
            case 27 when (items.Contains(20)&&items.Contains(21))||cured: result|=LoreHelpProgress.CobraAndDragonObtained; break;
            case 28 when items.Contains(23)||cured: result|=LoreHelpProgress.UnicornObtained; break;
            case 29 when items.Contains(22)||cured: result|=LoreHelpProgress.HumanoidObtained; break;
        }
        return result;
    }

    private static bool Open(ReadOnlySpan<byte> walls,int block) => Faces(walls,block,0);
    private static bool Faces(ReadOnlySpan<byte> walls,int block,byte value) =>
        walls[block*4]==value && walls[block*4+1]==value && walls[block*4+2]==value && walls[block*4+3]==value;
    private static bool IsSet(ReadOnlySpan<byte> packed,int flag) =>
        flag/8<packed.Length && (packed[flag/8] & (1<<(flag%8)))!=0;
}