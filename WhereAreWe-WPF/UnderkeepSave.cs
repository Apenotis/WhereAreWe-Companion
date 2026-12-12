#nullable enable
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal static class UnderkeepSave
{
    internal static LevelMap CreateLiveMap(int id, UnderkeepLive.Sample sample)
    {
        var bounds = sample.Bounds;
        string title = sample.LevelName!;
        var map = new LevelMap
        {
            Level = id,
            Underkeep = true,
            UnderkeepLevelName = title,
            UnderkeepBounds = bounds,
            Title = title.Replace('_', ' '),
            GermanTitle = title == "Underkeep_Surroundings" ? "Umland von Underkeep" : null,
            CustomWidth = bounds.Width,
            CustomHeight = bounds.Height,
            OriginX = bounds.X,
            OriginY = bounds.Y
        };
        string? assets = FindLevelAssets();
        if (assets != null && title.All(character => char.IsAsciiLetterOrDigit(character) || character == '_'))
        {
            var layout = ReadOptionalDocument(Path.Combine(assets, $"level_{title}.level.rfile"));
            if (layout != null && LayoutBounds(layout) == bounds)
                ApplyLayout(layout, ReadWallTypes(assets), new(),
                    map, cell => (cell.Y - bounds.Y) * bounds.Width + cell.X - bounds.X, ReadMapTexts(assets));
        }
        return map;
    }

    internal sealed record Identity(string? LevelName, (int X,int Y)? Position, DungeonFacing Facing,
        IReadOnlySet<(int X,int Y)> Fog);
    internal static Identity Probe(string path)
    {
        var root=ReadDocument(path);
        string? level=root.GetValueOrDefault("current_level") as string;
        var party=root.GetValueOrDefault("party") as Dictionary<object,object>;
        var scene=level!=null && root.GetValueOrDefault("levels") is Dictionary<object,object> levels
            ? levels.GetValueOrDefault(level) as Dictionary<object,object> : null;
        var fog=new HashSet<(int,int)>();
        if (scene?.GetValueOrDefault("fog_of_war") is Dictionary<object,object> values)
            for(int i=0;i+1<values.Count;i+=2)
                if(values.GetValueOrDefault(i) is int x && values.GetValueOrDefault(i+1) is int y)
                    fog.Add((x,y));
        return new(level,Point(party?.GetValueOrDefault("position")),ParseFacing(party),fog);
    }
    internal static bool Matches(Identity saved,UnderkeepLive.Sample live,IReadOnlySet<(int,int)> fog) =>
        saved.LevelName!=null && saved.LevelName==live.LevelName &&
        saved.Position==(live.X,live.Y) && saved.Facing==live.Facing && saved.Fog.SetEquals(fog);
    private static DungeonFacing ParseFacing(Dictionary<object,object>? party) =>
        (party?.GetValueOrDefault("dir") as string)?.ToLowerInvariant() switch
        { "east" or "e"=>DungeonFacing.East, "south" or "s"=>DungeonFacing.South,
          "west" or "w"=>DungeonFacing.West, _=>DungeonFacing.North };

    internal static (Dictionary<int, LevelMap> Maps, int Current) Load(string path) => Load(path,bindNotes:false);
    internal static (Dictionary<int, LevelMap> Maps, int Current) Load(string path,bool bindNotes)
    {
        var root = ReadDocument(path);
        string? noteProfile=null;
        if(bindNotes)
        {
            using var stream=File.OpenRead(path);
            noteProfile="Underkeep@"+Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(stream));
        }
        if (root.GetValueOrDefault("levels") is not Dictionary<object, object> levels)
            throw new InvalidDataException("Die Karten im Underkeep-Spielstand konnten nicht gelesen werden.");
        string? assets = FindLevelAssets();
        var wallTypes = assets == null ? new HashSet<string>() : ReadWallTypes(assets);
        var mapTexts = assets == null ? default : ReadMapTexts(assets);

        string? active = root.GetValueOrDefault("current_level") as string;
        var party = root.GetValueOrDefault("party") as Dictionary<object, object>;
        var partyPosition = Point(party?.GetValueOrDefault("position"));
        var maps = new Dictionary<int, LevelMap>();
        int current = 0;
        foreach (var (key, levelValue) in levels)
        {
            if (key is not string title || levelValue is not Dictionary<object, object> level)
                continue;

            var tiles = new HashSet<(int X, int Y)>();
            if (level.GetValueOrDefault("fog_of_war") is Dictionary<object, object> fog)
                for (int i = 0; i + 1 < fog.Count; i += 2)
                    if (fog.GetValueOrDefault(i) is int x && fog.GetValueOrDefault(i + 1) is int y)
                        tiles.Add((x, y));

            var notes = new Dictionary<(int X, int Y), string>();
            if (level.GetValueOrDefault("map_notes") is Dictionary<object, object> records)
                foreach (var record in records.Values.OfType<Dictionary<object, object>>())
                    if (Point(record.GetValueOrDefault("tile_pos")) is { } point &&
                        record.GetValueOrDefault("text") is string text && !string.IsNullOrWhiteSpace(text))
                    {
                        notes[point] = notes.TryGetValue(point, out var previous) ? previous + "\n" + text : text;
                    }

            var savedPosition = title == active ? partyPosition : null;
            if (savedPosition is { } pos)
                tiles.Add(pos);
            var layout = assets != null && title.All(character => char.IsAsciiLetterOrDigit(character) || character == '_')
                ? ReadOptionalDocument(Path.Combine(assets, $"level_{title}.level.rfile")) : null;
            var bounds = LayoutBounds(layout);
            if (tiles.Count == 0)
                continue;

            int left = tiles.Min(tile => tile.X), top = tiles.Min(tile => tile.Y);
            long width = (long)tiles.Max(tile => tile.X) - left + 1;
            long height = (long)tiles.Max(tile => tile.Y) - top + 1;
            if (bounds is { } frame)
            {
                long right = Math.Max(left + width, (long)frame.X + frame.Width);
                long bottom = Math.Max(top + height, (long)frame.Y + frame.Height);
                left = Math.Min(left, frame.X);
                top = Math.Min(top, frame.Y);
                width = right - left;
                height = bottom - top;
            }
            if (width > 512 || height > 512)
                throw new InvalidDataException("Eine Underkeep-Karte überschreitet die unterstützte Größe.");
            int Block((int X, int Y) p) => (p.Y - top) * (int)width + p.X - left;
            var map = new LevelMap
            {
                Level = maps.Count + 1,
                Underkeep = true,
                UnderkeepBounds = bounds,
                UnderkeepLevelName = title,
                Title = title.Replace('_', ' '),
                GermanTitle = title == "Underkeep_Surroundings" ? "Umland von Underkeep" : null,
                CustomWidth = (int)width,
                CustomHeight = (int)height,
                OriginX = left,
                OriginY = top,
                PreviewParty = savedPosition.HasValue ? Block(savedPosition.Value) : -1,
                PreviewFacing = (party?.GetValueOrDefault("dir") as string)?.ToLowerInvariant() switch
                {
                    "east" or "e" => DungeonFacing.East,
                    "south" or "s" => DungeonFacing.South,
                    "west" or "w" => DungeonFacing.West,
                    _ => DungeonFacing.North
                }
            };
            map.Tiles.UnionWith(tiles.Select(Block));
            foreach (var (tile, text) in notes)
                map.Notes.Add(Block(tile), text);
            if (layout != null)
                ApplyLayout(layout, wallTypes, level, map, Block, mapTexts);
            maps.Add(map.Level, notes.Count > 0 || noteProfile != null ? map.WithPersonalNotes(noteProfile, "Underkeep-Spielstand") : map);
            if (title == active)
                current = map.Level;
        }
        if (maps.Count == 0)
            throw new InvalidDataException("Der Spielstand enthält keine Karteneinträge.");
        return (maps, current == 0 ? maps.Keys.Min() : current);
    }

    internal static string SteamRoot()
    {
        try
        {
            using var steam = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
            if (steam?.GetValue("SteamPath") is string path && Directory.Exists(path))
                return path;
        }
        catch (Exception error) when (error is System.Security.SecurityException or UnauthorizedAccessException) { }
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam");
    }

    internal static string? FindLevelAssets()
    {
        string root = SteamRoot();
        var libraries = new List<string> { root };
        string manifest = Path.Combine(root, "steamapps", "libraryfolders.vdf");
        if (File.Exists(manifest))
            foreach (Match match in Regex.Matches(File.ReadAllText(manifest), """ "path"\s+"([^"]+)" """.Trim()))
                libraries.Add(match.Groups[1].Value.Replace(@"\\", @"\"));
        return libraries.Select(library => Path.Combine(library, "steamapps", "common", "Underkeep", "base"))
            .FirstOrDefault(Directory.Exists);
    }

    private static HashSet<string> ReadWallTypes(string folder)
    {
        var tiles = new Dictionary<string, Dictionary<object, object>>(StringComparer.Ordinal);
        foreach (string path in Directory.EnumerateFiles(folder, "def_def*.txt.rfile"))
        {
            var definitions = ReadOptionalDocument(path);
            if (definitions == null)
                continue;
            foreach (var (key, value) in definitions)
                if (key is string name && value is Dictionary<object, object> definition
                    && definition.GetValueOrDefault("def_type") is "tile")
                    tiles[name] = definition;
        }
        return tiles.Keys.Where(IsSolidWall).ToHashSet(StringComparer.Ordinal);

        bool IsSolidWall(string name)
        {
            var visited = new HashSet<string>(StringComparer.Ordinal);
            object? type = null, solid = null;
            while (visited.Add(name) && tiles.TryGetValue(name, out var definition))
            {
                type ??= definition.GetValueOrDefault("tile_type");
                solid ??= definition.GetValueOrDefault("is_solid");
                if (type != null && solid != null || definition.GetValueOrDefault("parent") is not string parent)
                    break;
                name = parent;
            }
            return type is "wall" && solid is 1;
        }
    }

    private static Dictionary<object, object>? ReadOptionalDocument(string path)
    {
        try { return File.Exists(path) ? ReadDocument(path) : null; }
        catch (Exception error) when (error is IOException or InvalidDataException or FormatException or UnauthorizedAccessException)
        { return null; }
    }

    private static (int X, int Y, int Width, int Height)? LayoutBounds(Dictionary<object, object>? layout)
    {
        if (layout?.GetValueOrDefault("tiles") is not Dictionary<object, object> tiles)
            return null;
        var locations = tiles.Values.OfType<Dictionary<object, object>>()
            .Where(tile => tile.GetValueOrDefault("x") is int && tile.GetValueOrDefault("y") is int)
            .Select(tile => ((int)tile["x"], (int)tile["y"])).ToArray();
        if (locations.Length == 0)
            return null;
        int left = locations.Min(point => point.Item1), top = locations.Min(point => point.Item2);
        long width = (long)locations.Max(point => point.Item1) - left + 1;
        long height = (long)locations.Max(point => point.Item2) - top + 1;
        return width <= 512 && height <= 512 ? (left, top, (int)width, (int)height) : null;
    }

    private static (Dictionary<object, object>? German, Dictionary<object, object>? English) ReadMapTexts(string folder)
    {
        Dictionary<object, object>? Read(string language)
        {
            string name = "text_game_" + language;
            return ReadOptionalDocument(Path.Combine(folder, $"text_{name}.txt.rfile"))
                ?.GetValueOrDefault(name) as Dictionary<object, object>;
        }

        return (Read("de"), Read("en"));
    }

    internal static void ApplyLayout(Dictionary<object, object> layout, HashSet<string> wallTypes,
        Dictionary<object, object> savedLevel, LevelMap map, Func<(int X, int Y), int> block,
        (Dictionary<object, object>? German, Dictionary<object, object>? English) texts)
    {
        if (layout?.GetValueOrDefault("tiles") is not Dictionary<object, object> tiles)
            return;
        var walls = new HashSet<(int X, int Y)>();
        foreach (var tile in tiles.Values.OfType<Dictionary<object, object>>())
        {
            if (tile.GetValueOrDefault("def") is not string type ||
                tile.GetValueOrDefault("x") is not int x || tile.GetValueOrDefault("y") is not int y)
                continue;
            if (wallTypes.Contains(type))
                walls.Add((x, y));
            if (!InBounds(x, y))
                continue;
            UnderkeepDetail? terrain = type switch
            {
                _ when type.Contains("_water", StringComparison.Ordinal) => UnderkeepDetail.Water,
                _ when type.StartsWith("road1_", StringComparison.Ordinal) => UnderkeepDetail.Road,
                _ when type.Contains("rocks", StringComparison.Ordinal) || type.Contains("rock_wall", StringComparison.Ordinal) => UnderkeepDetail.Rock,
                _ when type.Contains("tree", StringComparison.Ordinal) || type.Contains("birch", StringComparison.Ordinal)
                    || type.Contains("bush", StringComparison.Ordinal) => UnderkeepDetail.Trees,
                _ => null
            };
            if (terrain is { } detail)
                map.UnderkeepTerrain[block((x, y))] = detail;
            else if (walls.Contains((x, y)))
                map.UnderkeepSolidTiles.Add(block((x, y)));
        }
        map.Tiles.ExceptWith(map.UnderkeepSolidTiles);

        bool InBounds(int x, int y) => (long)x - map.OriginX >= 0 && (long)x - map.OriginX < map.Width
            && (long)y - map.OriginY >= 0 && (long)y - map.OriginY < map.Height;

        (int X, int Y)[] offsets = [(0, -1), (1, 0), (0, 1), (-1, 0)];
        foreach (var wall in walls)
            for (int direction = 0; direction < offsets.Length; direction++)
            {
                var point = (X: wall.X - offsets[direction].X, Y: wall.Y - offsets[direction].Y);
                if (walls.Contains(point) || (long)point.X - map.OriginX < 0 || (long)point.X - map.OriginX >= map.Width
                    || (long)point.Y - map.OriginY < 0 || (long)point.Y - map.OriginY >= map.Height)
                    continue;
                map.SavedEdges[block(point) * 4 + direction] = DungeonEdge.Wall;
            }

        var staticEntities = (layout.GetValueOrDefault("entities") as Dictionary<object, object>)?.Values
            ?? Enumerable.Empty<object>();
        var savedEntities = (savedLevel.GetValueOrDefault("entities") as Dictionary<object, object>)?.Values
            ?? Enumerable.Empty<object>();
        foreach (var entity in staticEntities.Concat(savedEntities).OfType<Dictionary<object, object>>())
        {
            if (entity.GetValueOrDefault("def") is not string name ||
                entity.GetValueOrDefault("x") is not int x || entity.GetValueOrDefault("y") is not int y ||
                !InBounds(x, y))
                continue;
            int cell = block((x, y));
            if (name == "map_location" && entity.GetValueOrDefault("props") is Dictionary<object, object> label
                && label.GetValueOrDefault("location_name") is string key)
            {
                string? german = (texts.German?.GetValueOrDefault(key) as string)?.Trim();
                string? english = (texts.English?.GetValueOrDefault(key) as string)?.Trim();
                if (!string.IsNullOrWhiteSpace(german) || !string.IsNullOrWhiteSpace(english))
                    map.UnderkeepLabels[cell] = new(german, english, label.GetValueOrDefault("halign") as int?);
            }
            else if (name.Contains("_stairs_up", StringComparison.Ordinal))
                map.SavedFloors[cell] = DungeonTileFeature.StairsUp;
            else if (name.Contains("_stairs_down", StringComparison.Ordinal))
                map.SavedFloors[cell] = DungeonTileFeature.StairsDown;
            else if (name.Contains("_door", StringComparison.Ordinal) &&
                !name.Contains("secret", StringComparison.OrdinalIgnoreCase) &&
                !name.Contains("_button", StringComparison.Ordinal))
            {
                if (entity.GetValueOrDefault("dir") is int direction && direction is >= 0 and <= 3)
                    map.UnderkeepDoorDirections[cell] = (DungeonFacing)direction;
                var state = entity.GetValueOrDefault("state") as Dictionary<object, object>;
                var doorState = state?.GetValueOrDefault("mtile_state") ?? state?.GetValueOrDefault("sprite_state");
                if (doorState is int value && value is 0 or 1)
                    map.Markers[cell] = value == 1 ? "UnderkeepDoorOpen" : "UnderkeepDoorClosed";
                else
                    map.Markers.TryAdd(cell, "T");
            }
            else
            {
                var props = entity.GetValueOrDefault("props") as Dictionary<object, object>;
                UnderkeepDetail? landmark = name switch
                {
                    "resurrect_shrine" => UnderkeepDetail.Shrine,
                    "fast_travel_portal" => UnderkeepDetail.Teleporter,
                    _ when name.StartsWith("level_portal", StringComparison.Ordinal) => UnderkeepDetail.Portal,
                    _ when name.StartsWith("chest", StringComparison.Ordinal) => UnderkeepDetail.Chest,
                    _ when name.StartsWith("statue_", StringComparison.Ordinal) => UnderkeepDetail.Statue,
                    _ when props?.GetValueOrDefault("level_name") is string
                        && !name.Contains("secret", StringComparison.OrdinalIgnoreCase) => UnderkeepDetail.Passage,
                    _ => null
                };
                if (landmark is { } detail)
                    map.UnderkeepLandmarks[cell] = detail;
            }
        }
    }

    private static Dictionary<object, object> ReadDocument(string path)
    {
        using var file = File.OpenRead(path);
        using var reader = new BinaryReader(file, new UTF8Encoding(false, true));
        if (file.Length is < 12 or > 32 * 1024 * 1024 || reader.ReadUInt32() != 0x546644FF || reader.ReadUInt32() != 1)
            throw new InvalidDataException("Unbekanntes Underkeep-Spielstandformat.");

        int stringCount = ReadCount(reader, 100_000);
        var strings = new string[stringCount];
        for (int i = 0; i < strings.Length; i++)
        {
            int length = reader.Read7BitEncodedInt();
            if (length is < 0 or > 65536 || length > file.Length - file.Position)
                throw new InvalidDataException("Ungültige Textlänge im Underkeep-Spielstand.");
            strings[i] = Encoding.UTF8.GetString(reader.ReadBytes(length));
        }

        var root = ReadTable(reader, strings, 0);
        if (file.Position != file.Length)
            throw new InvalidDataException("Unvollständige Underkeep-Daten.");
        return root;
    }

    private static (int X, int Y)? Point(object? value) =>
        value is Dictionary<object, object> table && table.GetValueOrDefault(0) is int x &&
        table.GetValueOrDefault(1) is int y ? (x, y) : null;

    private static int ReadCount(BinaryReader reader, int limit)
    {
        int count = reader.ReadInt32();
        return count >= 0 && count <= limit ? count : throw new InvalidDataException("Ungültige Tabellengröße.");
    }

    private static Dictionary<object, object> ReadTable(BinaryReader reader, string[] strings, int depth)
    {
        if (depth > 48)
            throw new InvalidDataException("Die Spielstandtabellen sind zu tief verschachtelt.");
        int count = ReadCount(reader, 200_000);
        var table = new Dictionary<object, object>();
        for (int i = 0; i < count; i++)
        {
            byte keyType = reader.ReadByte();
            int keyId = reader.Read7BitEncodedInt();
            object key = keyType switch
            {
                0 => ReadText(strings, keyId),
                1 when keyId >= 0 => keyId,
                _ => throw new InvalidDataException("Unbekannter Spielstandschlüssel.")
            };
            object value = reader.ReadByte() switch
            {
                1 => reader.ReadInt32(),
                2 => reader.ReadSingle(),
                3 => ReadText(strings, reader.Read7BitEncodedInt()),
                4 => ReadTable(reader, strings, depth + 1),
                _ => throw new InvalidDataException("Unbekannter Spielstandwert.")
            };
            table[key] = value;
        }
        return table;
    }

    private static string ReadText(string[] strings, int id) => (uint)id < (uint)strings.Length
        ? strings[id] : throw new InvalidDataException("Ungültiger Spielstandtext.");
}
