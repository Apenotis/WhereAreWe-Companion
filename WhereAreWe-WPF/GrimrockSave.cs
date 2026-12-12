#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal static class GrimrockSave
{
    private const int Side = 32;
    private const int Explored = 1 << 21;
    private const int MaxSaveSize = 32 * 1024 * 1024;

    internal sealed record Snapshot(Dictionary<int, LevelMap> Maps, int Level);
    internal readonly record struct MapFeature(int Block, int Side, DungeonTileFeature Floor, DungeonWallFeature Wall,
        string? Marker = null, DungeonEdge? Edge = null)
    {
        internal void AddTo(LevelMap map)
        {
            if (Edge is { } edge)
            {
                var neighbor = Side switch
                {
                    0 when Block >= map.Width => Block - map.Width,
                    1 when Block % map.Width < map.Width - 1 => Block + 1,
                    2 when Block / map.Width < map.Height - 1 => Block + map.Width,
                    3 when Block % map.Width != 0 => Block - 1,
                    _ => -1
                };
                if (map.Tiles.Contains(Block))
                {
                    map.SavedEdges[Block * 4 + Side] = edge;
                    if (neighbor >= 0)
                        map.SavedEdges.Remove(neighbor * 4 + (Side + 2) % 4);
                }
                else if (neighbor >= 0 && map.Tiles.Contains(neighbor))
                    map.SavedEdges[neighbor * 4 + (Side + 2) % 4] = edge;
            }
            if (Floor != DungeonTileFeature.None)
                map.SavedFloors[Block] = Floor;
            if (Wall != DungeonWallFeature.None)
                map.SavedWalls[Block * 4 + Side] = Wall;
            if (Marker != null)
                map.Markers[Block] = Marker;
        }
    }

    internal static string SaveFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Almost Human", "Legend of Grimrock");

    internal static Snapshot Load(string path)
    {
        using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return Load(input);
    }

    internal static Snapshot Load(Stream input)
    {
        using var reader = new BinaryReader(input,Encoding.UTF8,leaveOpen:true);
        if (reader.ReadUInt32() != 0x4D495247)
            throw new InvalidDataException("Unbekanntes Legend-of-Grimrock-Spielstandformat.");
        int version = reader.ReadInt32();
        if (version is 15 or 17)
            return Grimrock2Save.Load(input);
        if (version != 6)
            throw new InvalidDataException("Unbekanntes Legend-of-Grimrock-Spielstandformat.");
        int length = reader.ReadInt32();
        if (length is <= 0 or > MaxSaveSize)
            throw new InvalidDataException("Ungültige Spielstandgröße.");
        var data = new byte[length];
        using (var zlib = new ZLibStream(input, CompressionMode.Decompress))
        {
            zlib.ReadExactly(data);
            if (zlib.ReadByte() != -1)
                throw new InvalidDataException("Der Grimrock-Spielstand ist länger als angegeben.");
        }

        var maps = new Dictionary<int, LevelMap>();
        var features = new List<(int Level, MapFeature Feature)>();
        int partyLevel = 0, partyBlock = -1;
        DungeonFacing facing = default;
        ReadOnlySpan<byte> chunks = data;
        while (!chunks.IsEmpty)
        {
            var chunk = ReadChunk(chunks, out var tag);
            chunks = chunks[(8 + chunk.Length)..];
            if (tag == 0x59545250) // PRTY
            {
                partyLevel = Number(chunk, 0, 1, 255);
                int x = Number(chunk, 12, 0, Side - 1), y = Number(chunk, 24, 0, Side - 1);
                partyBlock = y * Side + x;
                facing = (DungeonFacing)Number(chunk, 36, 0, 3);
            }
            else if (tag == 0x4C56454C) // LEVL
            {
                var map = ReadLevel(chunk);
                if (!maps.TryAdd(map.Level, map))
                    throw new InvalidDataException("Doppelte Grimrock-Kartenebene.");
            }
            else if (tag == 0x59544E45 && ReadFeature(chunk) is { } feature) // ENTY
                features.Add(feature);
        }
        if (!maps.TryGetValue(partyLevel, out var active) || !active.Tiles.Contains(partyBlock))
            throw new InvalidDataException("Die gespeicherte Gruppenposition liegt außerhalb der erkundeten Karte.");
        active.PreviewParty = partyBlock;
        active.PreviewFacing = facing;
        foreach (var (level, feature) in features)
            if (maps.TryGetValue(level, out var map))
                feature.AddTo(map);
        return new(maps.Where(entry => entry.Value.Tiles.Count > 0).ToDictionary(), partyLevel);
    }

    private static LevelMap ReadLevel(ReadOnlySpan<byte> data)
    {
        int level = Number(data, 0, 1, 255);
        if (data.Length < 17)
            throw new InvalidDataException("Unvollständiger Grimrock-Kartenkopf.");
        var chunks = data[17..];
        ReadOnlySpan<byte> cells = default;
        string? name = null;
        while (!chunks.IsEmpty)
        {
            var chunk = ReadChunk(chunks, out var tag);
            chunks = chunks[(8 + chunk.Length)..];
            if (tag == 0x4C4C4543) // CELL
                cells = chunk;
            else if (tag == 0x454D414E && chunk.Length >= 8) // NAME
            {
                int length = BinaryPrimitives.ReadInt32LittleEndian(chunk[4..]);
                if (length > 0 && length <= 180 && length <= chunk.Length - 8)
                    name = Encoding.UTF8.GetString(chunk.Slice(8, length));
            }
        }
        return CreateMap(level, name, cells);
    }

    internal static bool IsExplored(ReadOnlySpan<byte> cells, int block, uint mask)
    {
        double value = BinaryPrimitives.ReadDoubleLittleEndian(cells[(block * sizeof(double))..]);
        return value >= 0 && value <= uint.MaxValue && value == Math.Truncate(value) && ((uint)value & mask) != 0;
    }

    // Only fog, walls and doors affect the first game's visible map.
    internal static bool SameVisibleGrid(ReadOnlySpan<byte> oldCells, ReadOnlySpan<byte> newCells)
    {
        if (oldCells.Length != Side * Side * sizeof(double) || newCells.Length != oldCells.Length)
            return false;
        if (oldCells.SequenceEqual(newCells))
            return true;
        const uint geometryMask = Explored | (15u << 7) | (255u << 22);
        for (int i = 0; i < oldCells.Length; i += sizeof(double))
        {
            long before = BinaryPrimitives.ReadInt64LittleEndian(oldCells[i..]);
            long after = BinaryPrimitives.ReadInt64LittleEndian(newCells[i..]);
            if (before == after)
                continue;
            double a = BitConverter.Int64BitsToDouble(before), b = BitConverter.Int64BitsToDouble(after);
            if (!(a >= 0 && a <= uint.MaxValue && a == Math.Truncate(a)) ||
                !(b >= 0 && b <= uint.MaxValue && b == Math.Truncate(b)))
                return false;
            uint x = (uint)a, y = (uint)b;
            if (((x | y) & Explored) != 0 && (x & geometryMask) != (y & geometryMask))
                return false;
        }
        return true;
    }

    internal static LevelMap CreateMap(int level, string? title, ReadOnlySpan<byte> cells)
    {
        if (cells.Length != Side * Side * sizeof(double))
            throw new InvalidDataException("Unbekanntes Grimrock-Kartenraster.");
        var map = new LevelMap { Level = level, Grimrock = true, CustomWidth = Side, CustomHeight = Side, Title = title };
        for (int block = 0; block < Side * Side; block++)
        {
            double value = BinaryPrimitives.ReadDoubleLittleEndian(cells.Slice(block * sizeof(double)));
            if (value < 0 || value > uint.MaxValue || value != Math.Truncate(value))
                throw new InvalidDataException("Ungültige Grimrock-Kartenfeldkennung.");
            uint flags = (uint)value;
            if ((flags & Explored) == 0)
                continue;
            map.Tiles.Add(block);
            for (int side = 0; side < 4; side++)
            {
                int edge = block * 4 + side;
                if ((flags & (1u << (26 + side))) != 0)
                    map.SavedEdges[edge] = (flags & (1u << (7 + side))) != 0 ? DungeonEdge.Door : DungeonEdge.DoorOpen;
                else if ((flags & (1u << (22 + side))) != 0)
                    map.SavedEdges[edge] = DungeonEdge.Wall;
            }
        }
        // Grimrock can keep an open flag on the far face of a closed door.
        // When both observed faces explicitly identify the doorway, let the
        // blocking face win so drawing order cannot change its state.
        foreach (int block in map.Tiles)
        {
            if (block % Side < Side - 1) ReconcileDoor(block * 4 + 1, (block + 1) * 4 + 3);
            if (block / Side < Side - 1) ReconcileDoor(block * 4 + 2, (block + Side) * 4);
        }
        return map;

        void ReconcileDoor(int first, int second)
        {
            var a = map.SavedEdges.GetValueOrDefault(first);
            var b = map.SavedEdges.GetValueOrDefault(second);
            if (a == DungeonEdge.Door && b == DungeonEdge.DoorOpen)
                map.SavedEdges[second] = DungeonEdge.Door;
            else if (a == DungeonEdge.DoorOpen && b == DungeonEdge.Door)
                map.SavedEdges[first] = DungeonEdge.Door;
        }
    }

    internal static (DungeonTileFeature Floor, DungeonWallFeature Wall) FeatureFor(string type) => type switch
    {
        "stairs_up" => (DungeonTileFeature.StairsUp, DungeonWallFeature.None),
        "stairs_down" => (DungeonTileFeature.StairsDown, DungeonWallFeature.None),
        "pressure_plate" => (DungeonTileFeature.PressurePlate, DungeonWallFeature.None),
        "wall_text" or "wall_text_long" => (DungeonTileFeature.None, DungeonWallFeature.Inscription),
        "lock" or "lock_golden" or "lock_ornate" or "lock_round" or "lock_prison" or "lock_gear" =>
            (DungeonTileFeature.None, DungeonWallFeature.Keyhole),
        "wall_button" => (DungeonTileFeature.None, DungeonWallFeature.DoorButton),
        "lever" => (DungeonTileFeature.None, DungeonWallFeature.Lever),
        _ => default
    };

    internal static string? MarkerFor(string type) => type == "healing_crystal" ? "GrimrockCrystal" : null;

    private static (int Level, MapFeature Feature)? ReadFeature(ReadOnlySpan<byte> data)
    {
        if (!SkipString(ref data, out _) || !SkipString(ref data, out var type))
            return null;
        if (type.Length is < 4 or > 15)
            return null;
        string kind = Encoding.ASCII.GetString(type);
        var (floor, wall) = FeatureFor(kind);
        string? marker = MarkerFor(kind);
        if (floor == DungeonTileFeature.None && wall == DungeonWallFeature.None && marker == null)
            return null;
        int level = Number(data, 0, 1, 255);
        int x = Number(data, 12, 0, Side - 1), y = Number(data, 24, 0, Side - 1);
        int side = Number(data, 36, 0, 3);
        return (level, new MapFeature(y * Side + x, side, floor, wall, marker));
    }

    private static bool SkipString(ref ReadOnlySpan<byte> data, out ReadOnlySpan<byte> value)
    {
        value = default;
        if (data.Length < 8 || BinaryPrimitives.ReadInt32LittleEndian(data) != 0)
            return false;
        int length = BinaryPrimitives.ReadInt32LittleEndian(data[4..]);
        if (length < 0 || length > data.Length - 8)
            return false;
        value = data.Slice(8, length);
        data = data[(8 + length)..];
        return true;
    }

    internal static ReadOnlySpan<byte> ReadChunk(ReadOnlySpan<byte> data, out uint tag)
    {
        if (data.Length < 8)
            throw new InvalidDataException("Unvollständiger Grimrock-Datenblock.");
        tag = BinaryPrimitives.ReadUInt32LittleEndian(data);
        int length = BinaryPrimitives.ReadInt32LittleEndian(data[4..]);
        if (length < 0 || length > data.Length - 8)
            throw new InvalidDataException("Ungültiger Grimrock-Datenblock.");
        return data.Slice(8, length);
    }

    private static int Number(ReadOnlySpan<byte> data, int offset, int min, int max)
    {
        if (data.Length - offset < 12 || BinaryPrimitives.ReadInt32LittleEndian(data[offset..]) != 1)
            throw new InvalidDataException("Ungültiger Zahlenwert im Grimrock-Spielstand.");
        double number = BinaryPrimitives.ReadDoubleLittleEndian(data[(offset + 4)..]);
        if (number < min || number > max || number != Math.Truncate(number))
            throw new InvalidDataException("Unerwarteter Zahlenwert im Grimrock-Spielstand.");
        return (int)number;
    }
}
