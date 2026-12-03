#nullable enable
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private static LevelMap MakeDemo()
    {
        var plan = new DemoPlan(1, 3, 6);
        plan.Chamber(1, 4, 4, 6);                         // Entrance
        plan.Chamber(2, 0, 5, 2);                         // North crypt
        plan.Chamber(10, 4, 13, 7, cutCorners: true);     // Central chamber
        plan.Chamber(17, 1, 20, 3);                       // Stair landing
        plan.Chamber(19, 6, 22, 9);                       // East guard room
        plan.Chamber(1, 13, 4, 16, cutCorners: true);      // West alcoves
        plan.Chamber(9, 13, 12, 16);                      // Cistern
        plan.Chamber(17, 13, 21, 16, cutCorners: true);    // South sanctuary

        plan.Passage((4,5), (10,5));
        plan.Passage((3,4), (3,2));
        plan.Passage((2,6), (2,8), (5,8), (5,10), (6,10), (6,14), (4,14));
        plan.Passage((2,8), (0,8), (0,11));              // Abandoned service spur
        plan.Passage((11,4), (11,1), (15,1), (15,3), (17,3));
        plan.Passage((11,1), (8,1), (8,2));              // Sealed-off north spur
        plan.Passage((20,3), (23,3), (23,6), (22,6));     // Long route around the guard room
        plan.Passage((23,3), (23,0), (25,0));            // Lookout dead end
        plan.Passage((13,6), (16,6), (16,8), (19,8));
        plan.Passage((16,6), (16,5), (18,5));             // Short storage spur
        plan.Passage((21,9), (21,11), (24,11), (24,14), (21,14));
        plan.Passage((24,11), (25,11), (25,8));
        plan.Passage((12,7), (12,13));
        plan.Passage((12,10), (8,10), (8,12), (6,12));    // Shortcut back toward the entrance
        plan.Passage((12,9), (14,9), (14,11));            // Blind tunnel by the cistern
        plan.Passage((12,16), (15,16), (15,14), (17,14));
        plan.Passage((20,16), (20,17), (23,17));           // Sanctuary service spur

        plan.Door(3, 3, 0, open: false);
        plan.Door(8, 5, 1, open: false);
        plan.Door(16, 3, 1, open: true);
        plan.Door(18, 8, 1, open: true);
        plan.Door(13, 16, 1, open: false);

        plan.Floor(16, 3, DungeonTileFeature.StairsDown);
        plan.Floor(8, 12, DungeonTileFeature.Teleporter);
        plan.Floor(20, 7, DungeonTileFeature.Pit);
        plan.Floor(17, 8, DungeonTileFeature.PressurePlate);
        plan.Floor(23, 11, DungeonTileFeature.WallOfForce);
        plan.Wall(2, 1, 3, DungeonWallFeature.Niche);
        plan.Wall(4, 0, 0, DungeonWallFeature.Inscription);
        plan.Wall(8, 5, 0, DungeonWallFeature.Keyhole);
        plan.Wall(9, 5, 0, DungeonWallFeature.DoorButton);
        plan.Wall(0, 11, 2, DungeonWallFeature.LeverOn);
        plan.Wall(18, 5, 1, DungeonWallFeature.InteractiveObject);
        plan.Wall(10, 16, 2, DungeonWallFeature.DrainGrate);
        plan.Wall(23, 17, 1, DungeonWallFeature.StonePortal);

        var map = plan.Map;
        int entrance = plan.Block(1, 5);
        map.Notes[entrance] = "Hier beginnt die Erkundung. • The expedition starts here.";
        map.Categories[entrance] = NoteCategories[7];
        int lever = plan.Block(0, 10), gate = plan.Block(8, 5);
        map.Categories[lever] = NoteCategories[6];
        map.Categories[gate] = NoteCategories[3];
        map.Notes[lever] = "Hebel am Ende des Wartungsgangs • Lever at the end of the service passage";
        map.Notes[gate] = "Schlüssel fürs Mitteltor fehlt • Key needed for the central gate";
        return map;
    }

    private static LevelMap MakeLowerDemo()
    {
        var plan = new DemoPlan(2, 4, 6);
        plan.Chamber(2, 1, 4, 3);                     // Stairwell
        plan.Chamber(8, 3, 11, 6, cutCorners: true);  // Reading vault
        plan.Chamber(5, 8, 8, 10);                    // Store
        plan.Chamber(15, 7, 18, 9);                   // Archive
        plan.Passage((3,3), (3,5), (8,5));
        plan.Passage((3,5), (3,8), (1,8), (1,9));
        plan.Passage((11,5), (13,5), (13,8), (15,8));
        plan.Passage((13,5), (13,2), (18,2), (18,4));
        plan.Passage((8,5), (8,8));
        plan.Passage((15,9), (15,11), (11,11), (11,10));
        plan.Door(8, 7, 2, open: true);
        plan.Door(14, 8, 1, open: false);

        plan.Floor(3, 2, DungeonTileFeature.StairsUp);
        plan.Floor(5, 5, DungeonTileFeature.Teleporter);
        plan.Floor(13, 6, DungeonTileFeature.PressurePlate);
        plan.Wall(1, 9, 2, DungeonWallFeature.DrainGrate);
        plan.Wall(18, 4, 2, DungeonWallFeature.Inscription);
        plan.Wall(18, 8, 1, DungeonWallFeature.Niche);
        plan.Map.Notes[plan.Block(17, 8)] = "Unteres Archiv • Lower archive";
        return plan.Map;
    }

    // Only the sample uses these authored rooms and segments. Putting walls
    // around new tiles first keeps neighbouring wings separate unless a passage connects them.
    private sealed class DemoPlan(int level, int offsetX, int offsetY)
    {
        private const int Width = DungeonPosition.GridSize;
        private static readonly (int X, int Y)[] Offset = [(0,-1), (1,0), (0,1), (-1,0)];
        internal LevelMap Map { get; } = new() { Level = level };

        internal int Block(int x, int y)
        {
            x += offsetX;
            y += offsetY;
            if ((uint)x >= Width || (uint)y >= Width)
                throw new ArgumentOutOfRangeException(nameof(x), "Demo tile is outside the map.");
            return y * Width + x;
        }

        private void Tile(int x, int y)
        {
            int block = Block(x, y);
            if (!Map.Tiles.Add(block))
                return;
            for (int side = 0; side < 4; side++)
                Map.SavedEdges[block * 4 + side] = DungeonEdge.Wall;
        }

        private void Join(int x, int y, int side, DungeonEdge edge)
        {
            var (dx, dy) = Offset[side];
            int a = Block(x, y), b = Block(x + dx, y + dy);
            if (!Map.Tiles.Contains(a) || !Map.Tiles.Contains(b))
                throw new InvalidOperationException("The sample passage must connect two known tiles.");
            Map.SavedEdges[a * 4 + side] = edge;
            Map.SavedEdges[b * 4 + (side ^ 2)] = edge;
        }

        internal void Chamber(int left, int top, int right, int bottom, bool cutCorners = false)
        {
            bool Included(int x, int y) => x >= left && x <= right && y >= top && y <= bottom &&
                (!cutCorners || (x != left && x != right) || (y != top && y != bottom));
            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
                if (Included(x, y))
                    Tile(x, y);
            for (int y = top; y <= bottom; y++)
            for (int x = left; x <= right; x++)
            {
                if (!Included(x, y))
                    continue;
                if (Included(x + 1, y))
                    Join(x, y, 1, DungeonEdge.Open);
                if (Included(x, y + 1))
                    Join(x, y, 2, DungeonEdge.Open);
            }
        }

        internal void Passage(params (int X, int Y)[] points)
        {
            if (points.Length == 0)
                return;
            var (x, y) = points[0];
            Tile(x, y);
            foreach (var (endX, endY) in points.Skip(1))
            {
                if (endX != x && endY != y)
                    throw new ArgumentException("A demo passage segment must run along a grid axis.");
                while (x != endX || y != endY)
                {
                    int dx = Math.Sign(endX - x), dy = Math.Sign(endY - y);
                    Tile(x + dx, y + dy);
                    Join(x, y, dx > 0 ? 1 : dx < 0 ? 3 : dy > 0 ? 2 : 0, DungeonEdge.Open);
                    x += dx;
                    y += dy;
                }
            }
        }

        internal void Door(int x, int y, int side, bool open)
        {
            if (Map.Edge(Block(x, y), side) != DungeonEdge.Open)
                throw new InvalidOperationException("A demo door belongs in a passage.");
            Join(x, y, side, open ? DungeonEdge.DoorOpen : DungeonEdge.Door);
        }

        internal void Floor(int x, int y, DungeonTileFeature feature)
        {
            int block = Block(x, y);
            if (!Map.Tiles.Contains(block))
                throw new InvalidOperationException("A demo floor symbol must be on an explored tile.");
            Map.SavedFloors[block] = feature;
        }

        internal void Wall(int x, int y, int side, DungeonWallFeature feature)
        {
            int block = Block(x, y);
            if (!Map.Tiles.Contains(block) || Map.Edge(block, side) != DungeonEdge.Wall)
                throw new InvalidOperationException("A demo wall symbol must be mounted on a wall.");
            Map.SavedWalls[block * 4 + side] = feature;
        }
    }
}
