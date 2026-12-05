#nullable enable
using System.Drawing;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class LandsOfLoreQuestObjectChecks
{
    internal static void Run(string root)
    {
        foreach(var (area, from, drawing, wallBlock, activeFace, oppositeFace) in
            new[]{(17,240,272,240,2,0),(24,778,778,746,2,2)})
        {
            var features=LandsOfLoreSave.LoadFeatures(root,area);
            if(!features.HasWarnings)
                throw new InvalidOperationException($"Quest marker is not using the native CD legend ({area}).");
            var wall=new byte[LandsOfLoreFeatures.WallBytes];
            var visited=new HashSet<int>();
            var on=new Point(drawing%32,drawing/32);
            var discover=new Point(from%32,from/32);
            wall[wallBlock*4+activeFace]=47;
            if(features.Decode(wall,visited).TileFeatureAt(discover)!=DungeonTileFeature.None)
                throw new InvalidOperationException($"Undiscovered barrier recovered in area {area}.");
            visited.Add(from);
            if(features.Decode(wall,visited).TileFeatureAt(discover)!=DungeonTileFeature.WallOfForce)
                throw new InvalidOperationException($"Current barrier not shown in area {area}.");
            visited.Add(drawing);
            if(features.Decode(wall,visited).TileFeatureAt(on)!=DungeonTileFeature.WallOfForce)
                throw new InvalidOperationException($"Barrier not shown on its original legend tile in area {area}.");
            wall[wallBlock*4+activeFace]=0;
            if(area==17)wall[wallBlock*4+oppositeFace]=47; // Unrelated same wall ID.
            wall[0]=47; // No other tile should keep the removed barrier active.
            if(features.Decode(wall,visited).TileFeatureAt(on)!=DungeonTileFeature.None)
                throw new InvalidOperationException($"A removed barrier remains visible in area {area}.");
            if(visited.Count!=(from==drawing?1:2))
                throw new InvalidOperationException($"Barrier marker modified the discovered tiles in area {area}.");
        }
        Console.WriteLine("PASS CD quest barriers: native legend, present/removed state, spoiler gating and no map reveal.");
    }
}
