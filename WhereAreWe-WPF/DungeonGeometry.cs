using System;
using System.Drawing;

namespace WhereAreWe.EyeOfTheBeholder
{
    internal enum DungeonEdge { Open, Wall, Door, DoorOpen }
    internal enum DungeonWallFeature { None, DoorButton, LeverOn, LeverOff, Lever, Niche, InteractiveObject, Inscription, DrainGrate, StonePortal, Keyhole, Chest, SecretDoorSpoiler, WallButton, OpenedTerraWall, StarForgeDoubleLock, PullChain }

    internal enum DungeonTileFeature { None, StairsUp, StairsDown, Pit, PressurePlate, Teleporter, WallOfForce, Hint, CenterSwitch, AreaExit, BreakableObject, BreakableBarrierHorizontal, BreakableBarrierVertical, IllusionWall }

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
        private readonly bool nativeBreakableFlags;
        private readonly DungeonTileFeature[] floorFeatures;
        private readonly DungeonWallFeature[] explicitWallFaces;

        internal DungeonGeometry(byte[] blocks, byte[] wallFlags, byte[] specialWallTypes = null, bool distinguishOpenDoors = false, bool darkMoon = false,
            DungeonTileFeature[] floorFeatures = null, DungeonWallFeature[] explicitWallFaces = null, bool nativeBreakableFlags = false)
        {
            this.blocks = blocks;
            this.wallFlags = wallFlags;
            this.specialWallTypes = specialWallTypes;
            this.distinguishOpenDoors = distinguishOpenDoors;
            this.darkMoon = darkMoon;
            this.nativeBreakableFlags = darkMoon && nativeBreakableFlags;
            this.floorFeatures = floorFeatures;
            this.explicitWallFaces = explicitWallFaces;
        }

        internal System.Collections.Generic.HashSet<int> SurfaceVisited { get; init; }
        internal System.Collections.Generic.HashSet<int> CenteredDoorAxes { get; init; }
        internal WhereAreWe.Wpf.LandsOfLorePlace[] LorePlaces { get; init; } = [];
        internal bool ShowsGatesDoorFaces { get; init; }
        internal bool ShowsTerraPortcullis { get; init; }
        internal const byte TerraClosedPortcullisWallId = 2;
        internal const byte TerraOpenPortcullisWallId = 3;

        internal bool IsTerraPortcullis(Point approach, DungeonFacing direction) =>
            ShowsTerraPortcullis && WallId(approach, direction) is
                (TerraClosedPortcullisWallId or TerraOpenPortcullisWallId);
        // Some games only refresh native exploration with a cartographer in the party.
        internal bool NativeVisitsAreCurrent { get; init; } = true;

        internal DungeonGeometry WithNativeVisits(IEnumerable<int> visited)
        {
            var copy = (byte[])blocks.Clone();
            foreach (int block in visited)
                if (block is >= 0 and < BlocksPerLevel)
                    copy[block * BlockRecordSize + VisitFlagsOffset] |= 2;
            return new DungeonGeometry(copy, wallFlags, specialWallTypes, distinguishOpenDoors, darkMoon,
                floorFeatures, explicitWallFaces, nativeBreakableFlags) { ShowsTerraPortcullis = ShowsTerraPortcullis };
        }

        internal bool WasVisited(int block) => (blocks[block * BlockRecordSize + VisitFlagsOffset] & 2) != 0;

        internal bool HasMonster(int block) => (blocks[block * BlockRecordSize + 10] & 7) != 0;

        internal bool SameMap(DungeonGeometry other)
        {
            if (SurfaceVisited != null || other?.SurfaceVisited != null)
                return SurfaceVisited != null && other?.SurfaceVisited != null && SurfaceVisited.SetEquals(other.SurfaceVisited);
            if (other == null || (floorFeatures == null) != (other.floorFeatures == null) ||
                ShowsTerraPortcullis != other.ShowsTerraPortcullis)
                return false;
            if (CenteredDoorAxes != null || other.CenteredDoorAxes != null)
                if (CenteredDoorAxes == null || other.CenteredDoorAxes == null || !CenteredDoorAxes.SetEquals(other.CenteredDoorAxes))
                    return false;
            if (floorFeatures != null && !System.Linq.Enumerable.SequenceEqual(floorFeatures, other.floorFeatures))
                return false;
            if (!System.Linq.Enumerable.SequenceEqual(explicitWallFaces ?? Array.Empty<DungeonWallFeature>(),
                other.explicitWallFaces ?? Array.Empty<DungeonWallFeature>()))
                return false;
            if (other.distinguishOpenDoors != distinguishOpenDoors || other.darkMoon != darkMoon ||
                other.nativeBreakableFlags != nativeBreakableFlags)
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
                if (WasVisited(block) != other.WasVisited(block) ||
                    (nativeBreakableFlags && HasBreakableFlag(block) != other.HasBreakableFlag(block)))
                    return false;
            }
            return true;
        }

        internal bool HasWallFeatures => specialWallTypes != null || explicitWallFaces != null;

        internal bool HasTileFeatures => floorFeatures != null || !distinguishOpenDoors;

        internal DungeonTileFeature TileFeatureAt(Point tile, int level = 0)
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
                else if (!darkMoon && !distinguishOpenDoors && wall is 57 or 64 or 66 or 67)
                    feature = DungeonTileFeature.IllusionWall;
                if (feature != DungeonTileFeature.None && (wallFlags[WallId(tile, (DungeonFacing)direction)] & 1) != 0)
                    return feature;
            }
            if (!darkMoon) return DungeonTileFeature.None;
            int barrier = BreakableBarrierAxis(tile, block);
            if (barrier == 0) return DungeonTileFeature.BreakableBarrierHorizontal;
            if (barrier == 1) return DungeonTileFeature.BreakableBarrierVertical;
            if (IsBreakableObject(block)) return DungeonTileFeature.BreakableObject;
            if (IsCenteredSwitch(block)) return DungeonTileFeature.CenterSwitch;
            // Both GOG script sets and ScummVM identify the public forest/temple exits.
            // Discovery is enforced by the mapper; the hidden staircase is deliberately not auto-marked.
            return (level, block) is (DarkMoonPublicExits.Forest, DarkMoonPublicExits.TempleEntrance) or (DarkMoonPublicExits.Temple, DarkMoonPublicExits.ForestExit)
                ? DungeonTileFeature.AreaExit : DungeonTileFeature.None;
        }

        // ScummVM's LevelBlockProperty.flags follows a byte of alignment after direction.
        private bool HasBreakableFlag(int block) => (blocks[block * BlockRecordSize + 11] & 8) != 0;

        private bool IsOpen(byte wall) => (wallFlags[wall] & 1) != 0;

        private int BreakableBarrierAxis(Point tile, int block)
        {
            if (!nativeBreakableFlags || specialWallTypes == null) return -1;
            int offset = block * BlockRecordSize;
            bool special = HasBreakableFlag(block);
            for (int face = 0; face < 4 && !special; face++)
                special = specialWallTypes[blocks[offset + face]] == byte.MaxValue; // Spider webs need no script flag.
            if (!special) return -1;
            bool NeighborOpen(int face) => IsOpen(WallId(tile, (DungeonFacing)face));
            for (int axis = 0; axis < 2; axis++)
                if (!IsOpen(blocks[offset + axis]) && !IsOpen(blocks[offset + (axis ^ 2)]) &&
                    NeighborOpen(axis) && NeighborOpen(axis ^ 2) &&
                    !NeighborOpen(axis ^ 1) && !NeighborOpen(axis ^ 3))
                    return axis;
            return -1;
        }

        private bool IsBreakableObject(int block)
        {
            if (!nativeBreakableFlags || specialWallTypes == null || !HasBreakableFlag(block)) return false;
            int offset = block * BlockRecordSize, faces = 0;
            for (int face = 0; face < 4; face++)
                if (!IsOpen(blocks[offset + face]) && specialWallTypes[blocks[offset + face]] == 8 && ++faces == 2)
                    return true;
            return false;
        }

        private bool IsCenteredSwitch(int block)
        {
            if (specialWallTypes == null) return false;
            int matchingFaces = 0;
            for (int face = 0; face < 4; face++)
            {
                byte wall = blocks[block * BlockRecordSize + face];
                if ((wallFlags[wall] & 1) != 0 && specialWallTypes[wall] == 3 && ++matchingFaces == 2)
                    return true;
            }
            return false;
        }

        internal DungeonWallFeature FeatureAt(Point tile, DungeonFacing direction, int level = 0)
        {
            if (explicitWallFaces != null)
                return explicitWallFaces[NeighborBlock(tile,direction)*4+((int)direction^2)];
            if (specialWallTypes == null)
                return DungeonWallFeature.None;
            byte wall = WallId(tile, direction);
            int type = specialWallTypes[wall];
            int neighbor = NeighborBlock(tile, direction);
            if (type is 8 or 9 && (IsBreakableObject(neighbor) ||
                BreakableBarrierAxis(new Point(neighbor % 32, neighbor / 32), neighbor) >= 0))
                return DungeonWallFeature.None;
            if (darkMoon && type == 3 && IsCenteredSwitch(neighbor))
                return DungeonWallFeature.None;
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
            // These original EOB I sewers use the same wall type for real
            // interactions and empty pipes. These exact pipe scripts only
            // print a flavor line and return; do not hide other wall objects.
            if (!darkMoon && !distinguishOpenDoors && type == 2 && wall == 63)
            {
                int block = NeighborBlock(tile, direction);
                if ((level == 2 && block is 81 or 275 or 563 or 601 or 849 or 887 or 921) ||
                    (level == 3 && block == 374))
                    return DungeonWallFeature.None;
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

        // A Kyra gate occupies a whole logical block. Its two approach edges
        // read the matching native door ID on opposite faces of that one block.
        internal bool TryPairedDoor(int tile, int axis, out DungeonEdge state)
        {
            int offset=tile*BlockRecordSize;
            byte wall=blocks[offset+axis];
            state=DecodeEdge(wall);
            return blocks[offset+axis+2]==wall && state is DungeonEdge.Door or DungeonEdge.DoorOpen;
        }

        internal bool ShowsBreakableFace(Point approach, DungeonFacing direction, DungeonTileFeature feature)
        {
            if (!nativeBreakableFlags || specialWallTypes is null) return false;
            byte wall = WallId(approach, direction);
            return !IsOpen(wall) && feature switch
            {
                DungeonTileFeature.BreakableObject => specialWallTypes[wall] == 8,
                DungeonTileFeature.BreakableBarrierHorizontal => ((int)direction & 1) == 0,
                DungeonTileFeature.BreakableBarrierVertical => ((int)direction & 1) == 1,
                _ => false
            };
        }

        internal DungeonEdge EdgeAt(Point tile, DungeonFacing direction) => DecodeEdge(WallId(tile,direction));

        private DungeonEdge DecodeEdge(byte id)
        {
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
