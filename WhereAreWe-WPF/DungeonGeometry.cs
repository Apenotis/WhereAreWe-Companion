using System;
using System.Drawing;

namespace WhereAreWe.EyeOfTheBeholder
{
    internal enum DungeonEdge { Open, Wall, Door, DoorOpen }
    internal enum DungeonWallFeature { None, DoorButton, LeverOn, LeverOff, Lever, Niche, InteractiveObject, Inscription, DrainGrate, StonePortal, Keyhole, Chest, SecretDoorSpoiler, WallButton }

    internal enum DungeonTileFeature { None, StairsUp, StairsDown, Pit, PressurePlate, Teleporter, WallOfForce, Hint }

    internal sealed class DungeonGeometry
    {
        private const int BlockRecordSize = 12;
        private const int VisitFlagsOffset = 8;
        private const int BlocksPerLevel = DungeonPosition.GridSize * DungeonPosition.GridSize;

        internal const int BlockDataSize = BlocksPerLevel * BlockRecordSize;
        internal const int WallFlagCount = 256;
        private readonly byte[] blocks;
        private readonly byte[] wallFlags;
        private readonly byte[] specialWallTypes;
        private readonly bool distinguishOpenDoors;
        private readonly bool darkMoon;
        private readonly DungeonTileFeature[] floorFeatures;
        private readonly DungeonWallFeature[] explicitWallFaces;

        internal DungeonGeometry(byte[] blocks, byte[] wallFlags, byte[] specialWallTypes = null, bool distinguishOpenDoors = false, bool darkMoon = false,
            DungeonTileFeature[] floorFeatures = null, DungeonWallFeature[] explicitWallFaces = null)
        {
            this.blocks = blocks;
            this.wallFlags = wallFlags;
            this.specialWallTypes = specialWallTypes;
            this.distinguishOpenDoors = distinguishOpenDoors;
            this.darkMoon = darkMoon;
            this.floorFeatures = floorFeatures;
            this.explicitWallFaces = explicitWallFaces;
        }

        internal System.Collections.Generic.HashSet<int> SurfaceVisited { get; init; }
        internal WhereAreWe.Wpf.LandsOfLorePlace[] LorePlaces { get; init; } = [];
        // Some games only refresh native exploration with a cartographer in the party.
        internal bool NativeVisitsAreCurrent { get; init; } = true;

        internal bool WasVisited(int block) => (blocks[block * BlockRecordSize + VisitFlagsOffset] & 2) != 0;

        internal bool HasMonster(int block) => (blocks[block * BlockRecordSize + 10] & 7) != 0;

        internal bool SameMap(DungeonGeometry other)
        {
            if (SurfaceVisited != null || other?.SurfaceVisited != null)
                return SurfaceVisited != null && other?.SurfaceVisited != null && SurfaceVisited.SetEquals(other.SurfaceVisited);
            if (other == null || (floorFeatures == null) != (other.floorFeatures == null))
                return false;
            if (floorFeatures != null && !System.Linq.Enumerable.SequenceEqual(floorFeatures, other.floorFeatures))
                return false;
            if (!System.Linq.Enumerable.SequenceEqual(explicitWallFaces ?? Array.Empty<DungeonWallFeature>(),
                other.explicitWallFaces ?? Array.Empty<DungeonWallFeature>()))
                return false;
            if (other.distinguishOpenDoors != distinguishOpenDoors || other.darkMoon != darkMoon)
                return false;
            if (!System.Linq.Enumerable.SequenceEqual(specialWallTypes ?? Array.Empty<byte>(),
                other.specialWallTypes ?? Array.Empty<byte>()))
                return false;
            for (int i = 0; i < wallFlags.Length; i++)
            {
                if ((wallFlags[i] & 9) != (other.wallFlags[i] & 9))
                    return false;
            }
            for (int block = 0; block < BlocksPerLevel; block++)
            {
                int offset = block * BlockRecordSize;
                for (int direction = 0; direction < 4; direction++)
                {
                    if (blocks[offset + direction] != other.blocks[offset + direction])
                        return false;
                }
                if (WasVisited(block) != other.WasVisited(block))
                    return false;
            }
            return true;
        }

        internal bool HasWallFeatures => specialWallTypes != null || explicitWallFaces != null;

        internal bool HasTileFeatures => floorFeatures != null || !distinguishOpenDoors;

        internal DungeonTileFeature TileFeatureAt(Point tile)
        {
            if (!HasTileFeatures)
                return DungeonTileFeature.None;
            int block = tile.Y * DungeonPosition.GridSize + tile.X;
            if (floorFeatures != null)
                return floorFeatures[block];
            int offset = block * BlockRecordSize;
            for (int direction = 0; direction < 4; direction++)
            {
                byte wall = blocks[offset + direction];
                if (darkMoon && wall == 74)
                    return DungeonTileFeature.WallOfForce;
                // These floor objects use wall IDs in the original EOB and Darkmoon level data.
                DungeonTileFeature feature = DungeonTileFeature.None;
                if (wall == 23) feature = DungeonTileFeature.StairsUp;
                else if (wall == 24) feature = DungeonTileFeature.StairsDown;
                else if (wall == (darkMoon ? 38 : 27)) feature = DungeonTileFeature.Pit;
                else if (darkMoon ? wall == 35 || wall == 36 : wall == 28)
                    feature = DungeonTileFeature.PressurePlate;
                else if (wall == (darkMoon ? 44 : 52)) feature = DungeonTileFeature.Teleporter;
                if (feature != DungeonTileFeature.None && (wallFlags[WallId(tile, (DungeonFacing)direction)] & 1) != 0)
                    return feature;
            }
            return DungeonTileFeature.None;
        }

        internal DungeonWallFeature FeatureAt(Point tile, DungeonFacing direction, int level = 0)
        {
            if (explicitWallFaces != null)
                return explicitWallFaces[NeighborBlock(tile,direction)*4+((int)direction^2)];
            if (specialWallTypes == null)
                return DungeonWallFeature.None;
            byte wall = WallId(tile, direction);
            int type = specialWallTypes[wall];
            if (!darkMoon && !distinguishOpenDoors && type == 2 && IsStonePortal(level, wall))
                return DungeonWallFeature.StonePortal;
            if (level == 3 && !darkMoon && !distinguishOpenDoors && wall == 41 && type != 0)
            {
                int block = NeighborBlock(tile, direction);
                if (block is 462 or 463 or 464)
                    return DungeonWallFeature.Keyhole;
            }
            if (level == 1 && !darkMoon && !distinguishOpenDoors && type == 2)
            {
                // The Upper Sewers level scripts distinguish these objects despite their common wall type.
                int block = NeighborBlock(tile, direction);
                if (wall == 65 && block is 403 or 719) return DungeonWallFeature.Inscription;
                if (wall == 44 && block == 463) return DungeonWallFeature.DrainGrate;
                if ((wall == 43 && block is 562 or 696 or 717) ||
                    (wall == 63 && block is 404 or 775 or 788)) return DungeonWallFeature.None;
            }
            switch (type)
            {
                case 1: return DungeonWallFeature.DoorButton;
                case 3: return DungeonWallFeature.LeverOn;
                case 4: return DungeonWallFeature.LeverOff;
                case 5: return distinguishOpenDoors ? DungeonWallFeature.Lever : DungeonWallFeature.None;
                case 2:
                case 7:
                case 8:
                case 9: return distinguishOpenDoors ? DungeonWallFeature.None : DungeonWallFeature.InteractiveObject;
                case 10: return DungeonWallFeature.Niche;
                default: return DungeonWallFeature.None;
            }
        }

        internal DungeonEdge EdgeAt(Point tile, DungeonFacing direction)
        {
            byte id = WallId(tile, direction);
            var flags = wallFlags[id];
            if ((flags & 8) != 0)
                return (flags & 1) != 0 ? DungeonEdge.DoorOpen : DungeonEdge.Door;
            return (flags & 1) != 0 ? DungeonEdge.Open : DungeonEdge.Wall;
        }

        private byte WallId(Point tile, DungeonFacing direction)
        {
            // Kyra uses the opposite face of the destination block for movement and rendering.
            int neighbor = NeighborBlock(tile, direction);
            int opposite = (int)direction ^ 2;
            return blocks[neighbor * BlockRecordSize + opposite];
        }

        private static int NeighborBlock(Point tile, DungeonFacing direction) =>
            (tile.Y * DungeonPosition.GridSize + tile.X + DirectionOffset(direction) + BlocksPerLevel) % BlocksPerLevel;

        // EOB I portal wall IDs are level-specific, as documented by ScummVM’s automap.
        private static bool IsStonePortal(int level, byte wall) => level switch
        {
            4 => wall == 46,
            5 or 9 => wall == 43,
            6 or 8 => wall == 45,
            7 => wall is 40 or 41 or 43 or 44 or 46,
            10 => wall is 38 or 39,
            11 => wall is 36 or 37,
            12 => wall == 37,
            _ => false
        };

        private static int DirectionOffset(DungeonFacing direction) => direction switch
        {
            DungeonFacing.North => -DungeonPosition.GridSize,
            DungeonFacing.East => 1,
            DungeonFacing.South => DungeonPosition.GridSize,
            _ => -1
        };
    }
}
