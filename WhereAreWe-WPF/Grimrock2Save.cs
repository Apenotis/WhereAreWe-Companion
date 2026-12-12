#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal static class Grimrock2Save
{
    internal const int WorldMapLevel = 65536;
    internal static string SaveFolder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
        "Almost Human", "Legend of Grimrock 2");

    internal static GrimrockSave.Snapshot Load(Stream input)
    {
        const int maxBytes = 32 * 1024 * 1024;
        using var zlib = new ZLibStream(input, CompressionMode.Decompress, leaveOpen: true);
        using var output = new MemoryStream();
        var buffer = new byte[64 * 1024];
        int count;
        while ((count = zlib.Read(buffer)) != 0)
        {
            if (output.Length + count > maxBytes)
                throw Invalid();
            output.Write(buffer, 0, count);
        }

        ReadOnlySpan<byte> chunks = output.GetBuffer().AsSpan(0, (int)output.Length);
        var strings = new List<string>();
        var maps = new Dictionary<int, LevelMap>();
        int active = 0;
        while (!chunks.IsEmpty)
        {
            var data = GrimrockSave.ReadChunk(chunks, out uint tag);
            chunks = chunks[(8 + data.Length)..];
            switch (tag)
            {
                case 0x42415453: // STAB
                    while (!data.IsEmpty)
                    {
                        if (data.Length < 4)
                            throw Invalid();
                        int length = BinaryPrimitives.ReadInt32LittleEndian(data);
                        if (length < 0 || length > data.Length - 4)
                            throw Invalid();
                        strings.Add(Encoding.UTF8.GetString(data.Slice(4, length)));
                        data = data[(4 + length)..];
                    }
                    break;
                case 0x43534544: // DESC
                    ReadString(ref data, strings);
                    active = ReadInt(ref data);
                    break;
                case 0x4C56454C: // LEVL
                    if (ReadLevel(data, strings) is { } map && !maps.TryAdd(map.Level, map))
                        throw Invalid();
                    break;
            }
        }
        if (!maps.TryGetValue(active, out var current) || current.PreviewParty < 0)
            throw Invalid();
        // Other regions can serialize an old copy of the party. Only DESC identifies the active one.
        foreach (var historic in maps.Values.Where(map=>map.Level!=active)) historic.PreviewParty=-1;
        if (CreateWorldMap(maps.Values) is { } world)
            maps.Add(WorldMapLevel, world);
        return new(maps, active);
    }

    private static LevelMap? ReadLevel(ReadOnlySpan<byte> data, List<string> strings)
    {
        int level = ReadInt(ref data);
        if (level is < 1 or > 255 || data.IsEmpty || data[0] is not (6 or 7))
            throw Invalid();
        data = data[1..];
        int width = 0, height = 0;
        string? title = null;
        (int X, int Y, int Depth)? region = null;
        ReadOnlySpan<byte> cellData = default, entities = default;
        while (!data.IsEmpty)
        {
            var chunk = GrimrockSave.ReadChunk(data, out uint tag);
            data = data[(8 + chunk.Length)..];
            switch (tag)
            {
                case 0x455A4953: // SIZE
                    width = ReadInt(ref chunk);
                    height = ReadInt(ref chunk);
                    break;
                case 0x4C4C4543: cellData = chunk; break; // CELL
                case 0x454D414E: title = ReadString(ref chunk, strings); break; // NAME
                case 0x53544E45: entities = chunk; break; // ENTS
                case 0x44524F43: region = (ReadInt(ref chunk), ReadInt(ref chunk), ReadInt(ref chunk)); break; // CORD
            }
        }

        if (width is < 1 or > 128 || height is < 1 or > 128 || cellData.Length != width * height * 5)
            throw Invalid();
        var flags = new uint[width * height];
        for (int block = 0; block < flags.Length; block++)
            flags[block] = unchecked((uint)ReadInt(ref cellData));
        var map = CreateMap(level, title, width, height, region, flags);
        if (map.Tiles.Count == 0)
            return null;

        int entityCount = ReadInt(ref entities);
        if (entityCount is < 0 or > 20000)
            throw Invalid();
        for (int index = 0; index < entityCount && !entities.IsEmpty; index++)
        {
            var entity = GrimrockSave.ReadChunk(entities, out uint tag);
            entities = entities[(8 + entity.Length)..];
            if (tag != 0x4A424F47) // GOBJ
                continue;
            ReadInt(ref entity);
            string? type = ReadString(ref entity, strings);
            ReadString(ref entity, strings);
            if (type == null)
                continue;
            int x = ReadInt(ref entity), y = ReadInt(ref entity), facing = ReadInt(ref entity);
            if ((uint)x >= width || (uint)y >= height || (uint)facing >= 4)
                continue;
            int block = y * width + x;
            if (type == "party" && map.Tiles.Contains(block))
            {
                map.PreviewParty = block;
                map.PreviewFacing = (DungeonFacing)facing;
            }
            var (floor, wall) = FeatureFor(type);
            new GrimrockSave.MapFeature(block, facing, floor, wall, MarkerFor(type),
                ReadDoorEdge(entity, strings)).AddTo(map);
        }
        return map;
    }

    private static DungeonEdge? ReadDoorEdge(ReadOnlySpan<byte> entity, List<string> strings)
    {
        ReadInt(ref entity); // Elevation
        if (entity.Length < 13 || entity[0] is not (14 or 15 or 16 or 17))
            return null;
        entity = entity[13..]; // Tagged 3D position
        while (entity.StartsWith("COMP"u8))
        {
            var component = GrimrockSave.ReadChunk(entity, out _);
            entity = entity[(8 + component.Length)..];
            if (ReadString(ref component, strings) != "Door")
                continue;
            while (!component.IsEmpty)
            {
                var property = GrimrockSave.ReadChunk(component, out uint tag);
                component = component[(8 + property.Length)..];
                if (tag == 0x504F5250 && ReadString(ref property, strings) == "state") // PROP
                    return DoorEdge(ReadString(ref property, strings));
            }
        }
        return null;
    }

    internal static DungeonEdge? DoorEdge(string? state) => state switch
    {
        "open" => DungeonEdge.DoorOpen,
        "close" or "closed" or "opening" or "closing" => DungeonEdge.Door,
        _ => null
    };

    internal static LevelMap CreateLiveMap(int level, string? title, int width, int height,
        (int X, int Y, int Depth)? region, ReadOnlySpan<byte> cells)
    {
        var flags = new uint[width * height];
        if (cells.Length != flags.Length * sizeof(double))
            throw Invalid();
        for (int block = 0; block < flags.Length; block++)
        {
            double value = BinaryPrimitives.ReadDoubleLittleEndian(cells[(block * sizeof(double))..]);
            if (value < 0 || value > uint.MaxValue || value != Math.Truncate(value))
                throw Invalid();
            flags[block] = (uint)value;
        }
        return CreateMap(level, title, width, height, region, flags);
    }

    internal const uint ExploredFlag = 1 << 22;

    private static LevelMap CreateMap(int level, string? title, int width, int height,
        (int X, int Y, int Depth)? region, ReadOnlySpan<uint> flags)
    {
        var map = new LevelMap
        {
            Level = level, Grimrock = true, Grimrock2 = true, CustomWidth = width, CustomHeight = height, Title = title,
            GrimrockRegion = region
        };
        for (int block = 0; block < width * height; block++)
        {
            uint cell = flags[block];
            if ((cell & ExploredFlag) == 0)
                continue;
            map.Tiles.Add(block);
            for (int side = 0; side < 4; side++)
                if ((cell & (1 << (23 + side))) != 0)
                    map.SavedEdges[block * 4 + side] = DungeonEdge.Wall;
        }
        return map;
    }

    internal static LevelMap? CreateWorldMap(IEnumerable<LevelMap> source)
    {
        const int sectionSize = 32;
        var sections = source.Where(map => map.GrimrockRegion is { Depth: 0 } && map.Tiles.Count > 0
            && map.Width == sectionSize && map.Height == sectionSize).ToArray();
        if (sections.Length == 0)
            return null;
        int left = sections.Min(map => map.GrimrockRegion!.Value.X);
        int top = sections.Min(map => map.GrimrockRegion!.Value.Y);
        int columns = sections.Max(map => map.GrimrockRegion!.Value.X) - left + 1;
        int rows = sections.Max(map => map.GrimrockRegion!.Value.Y) - top + 1;
        if (columns is < 1 or > 16 || rows is < 1 or > 16)
            return null;
        var world = new LevelMap
        {
            Level = WorldMapLevel, Grimrock = true, Grimrock2 = true, CustomWidth = columns * sectionSize,
            CustomHeight = rows * sectionSize, Title = "Island overview", GermanTitle = "Inselübersicht"
        };
        foreach (var section in sections)
        {
            var (x, y, _) = section.GrimrockRegion!.Value;
            int startX = (x - left) * sectionSize, startY = (y - top) * sectionSize;
            int Translate(int block) => (startY + block / sectionSize) * world.Width + startX + block % sectionSize;
            foreach (int block in section.Tiles)
                world.Tiles.Add(Translate(block));
            foreach (var (edge, kind) in section.SavedEdges)
                world.SavedEdges[Translate(edge / 4) * 4 + edge % 4] = kind;
            foreach (var (edge, kind) in section.SavedWalls.Where(pair => section.Tiles.Contains(pair.Key / 4)))
                world.SavedWalls[Translate(edge / 4) * 4 + edge % 4] = kind;
            foreach (var (block, kind) in section.SavedFloors.Where(pair => section.Tiles.Contains(pair.Key)))
                world.SavedFloors[Translate(block)] = kind;
            foreach (var (block, marker) in section.Markers.Where(pair => section.Tiles.Contains(pair.Key)))
                world.Markers[Translate(block)] = marker;
            if (section.PreviewParty >= 0)
            {
                world.PreviewParty = Translate(section.PreviewParty);
                world.PreviewFacing = section.PreviewFacing;
            }
            if (!string.IsNullOrWhiteSpace(section.Title))
                world.GrimrockRegionLabels.Add((startX + sectionSize / 2.0, startY + 2, section.Title));
        }
        return world;
    }

    internal static string? MarkerFor(string type) => type == "healing_crystal" ? "GrimrockCrystal"
        : type == "chest" || type.StartsWith("chest_", StringComparison.Ordinal) ? "GrimrockChest" : null;

    internal static (DungeonTileFeature Floor, DungeonWallFeature Wall) FeatureFor(string type)
    {
        if (type == "door_pullchain") return (DungeonTileFeature.None, DungeonWallFeature.PullChain);
        if (type.EndsWith("stairs_up", StringComparison.Ordinal))
            return (DungeonTileFeature.StairsUp, DungeonWallFeature.None);
        if (type.EndsWith("stairs_down", StringComparison.Ordinal))
            return (DungeonTileFeature.StairsDown, DungeonWallFeature.None);
        if (type.Contains("wall_text", StringComparison.Ordinal))
            return (DungeonTileFeature.None, DungeonWallFeature.Inscription);
        if (type.StartsWith("lock_", StringComparison.Ordinal) && type != "lock_pick"
            || type.Contains("_lock_", StringComparison.Ordinal))
            return (DungeonTileFeature.None, DungeonWallFeature.Keyhole);
        return GrimrockSave.FeatureFor(type);
    }

    private static string? ReadString(ref ReadOnlySpan<byte> bytes, List<string> strings)
    {
        if (bytes.IsEmpty || bytes[0] > 1)
            throw Invalid();
        int size = bytes[0] == 0 ? 2 : 4;
        if (bytes.Length <= size)
            throw Invalid();
        int index = size == 2 ? BinaryPrimitives.ReadUInt16LittleEndian(bytes[1..])
            : BinaryPrimitives.ReadInt32LittleEndian(bytes[1..]);
        bytes = bytes[(size + 1)..];
        return index == 0 ? null : (uint)(index - 1) < strings.Count ? strings[index - 1] : throw Invalid();
    }

    private static int ReadInt(ref ReadOnlySpan<byte> bytes)
    {
        if (bytes.IsEmpty)
            throw Invalid();
        int size = bytes[0] switch { 2 => 1, 3 => 2, 4 => 4, 5 => 8, _ => throw Invalid() };
        if (bytes.Length <= size)
            throw Invalid();
        int number = size switch
        {
            1 => bytes[1],
            2 => BinaryPrimitives.ReadInt16LittleEndian(bytes[1..]),
            4 => BinaryPrimitives.ReadInt32LittleEndian(bytes[1..]),
            _ => ReadIntegerDouble(bytes[1..])
        };
        bytes = bytes[(size + 1)..];
        return number;
    }

    private static int ReadIntegerDouble(ReadOnlySpan<byte> value)
    {
        double number = BinaryPrimitives.ReadDoubleLittleEndian(value);
        return number >= int.MinValue && number <= int.MaxValue && number == Math.Truncate(number)
            ? (int)number : throw Invalid();
    }

    private static InvalidDataException Invalid() => new("Unvollständige oder unbekannte Grimrock-2-Kartendaten.");
}
