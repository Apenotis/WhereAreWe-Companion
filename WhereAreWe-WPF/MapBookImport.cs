#nullable enable
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Xml;
using System.Xml.Linq;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal static class MapBookImport
{
    private const int Cells = 32 * 32;
    private const int RecordSize = 30;

    internal static Dictionary<int, LevelMap> Load(string path)
    {
        using var input = XmlReader.Create(path, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 4 * 1024 * 1024
        });
        var root = XDocument.Load(input).Root;
        if (root?.Name != "MapBook" || (string?)root.Attribute("title") != "Eye of the Beholder I")
            throw new InvalidDataException("Dieses Kartenbuch gehört nicht zu Eye of the Beholder I.");

        var maps = new Dictionary<int, LevelMap>();
        foreach (var sheet in root.Elements("Sheet"))
        {
            int level = (int?)sheet.Attribute("gameIndex") ?? 0;
            if (level is < 1 or > 12 || (int?)sheet.Attribute("width") != 32 ||
                (int?)sheet.Attribute("height") != 32 || maps.ContainsKey(level))
                throw new InvalidDataException("Das Kartenbuch enthält eine ungültige Ebene.");
            using var compressed = new MemoryStream(Convert.FromBase64String(sheet.Element("Grid")?.Value ?? ""));
            using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
            var levelMap = new LevelMap { Level = level };
            var record = new byte[RecordSize];
            for (int block = 0; block < Cells; block++)
            {
                gzip.ReadExactly(record);
                if ((record[29] & 1) == 0)
                    continue;
                levelMap.Tiles.Add(block);
                int[] directions = { 0, 3, 2, 1 };
                for (int side = 0; side < 4; side++)
                {
                    int savedSide = directions[side];
                    if (record[21 + savedSide] == 0)
                        continue;
                    uint color = BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(5 + savedSide * 4, 4));
                    levelMap.SavedEdges[block * 4 + side] = color switch
                    {
                        0xff696969 => DungeonEdge.Wall,
                        0xff8b4513 => DungeonEdge.Door,
                        0xffcd853f => DungeonEdge.DoorOpen,
                        _ => DungeonEdge.Open
                    };
                }
            }
            if (gzip.ReadByte() != -1)
                throw new InvalidDataException("Das Kartenraster hat ein unbekanntes Format.");
            ReadMarkers(sheet, levelMap);
            foreach (var note in sheet.Element("Notes")?.Elements("Note") ?? Enumerable.Empty<XElement>())
            {
                int x = (int?)note.Attribute("x") ?? -1, y = (int?)note.Attribute("y") ?? -1;
                if (x is >= 0 and < 32 && y is >= 0 and < 32)
                    levelMap.Notes[y * 32 + x] = note.Value;
            }
            maps.Add(level, levelMap);
        }
        if (maps.Count == 0)
            throw new InvalidDataException("Das Kartenbuch enthält keine Ebenen.");
        return maps;
    }

    private static readonly Lazy<Dictionary<int, LevelMap>> XeenMaps = new(ReadXeenMaps);

    internal static Dictionary<int, LevelMap> LoadXeenMaps() => XeenMaps.Value;

    private static Dictionary<int, LevelMap> ReadXeenMaps()
    {
        using var resource = typeof(MapBookImport).Assembly.GetManifestResourceStream("XeenMaps.xml")
            ?? throw new InvalidDataException("Das Xeen-Kartenbuch fehlt.");
        var sheets = XElement.Load(resource).Elements("Sheet").ToArray();
        var translations = sheets.SelectMany(sheet => sheet.Elements("Notes").Elements("Note"))
            .Where(note => note.Attribute("de") != null)
            .GroupBy(note => note.Value, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => (string)group.First().Attribute("de")!, StringComparer.Ordinal);
        var maps = sheets.Select(sheet => ReadXeenSheet(sheet, translations, MmTownPlan.IsXeenTown((int)sheet.Attribute("gameIndex")!))).ToDictionary(map => map.Level);
        JoinSurface(maps, XeenSession.CloudsideSurface, 1);
        JoinSurface(maps, XeenSession.DarksideSurface, 257);
        return maps;
    }

    private static readonly Lazy<Dictionary<int, LevelMap>> Mm3Maps = new(() =>
    {
        using var resource = typeof(MapBookImport).Assembly.GetManifestResourceStream("Mm3Maps.xml")
            ?? throw new InvalidDataException("Das MM3-Kartenbuch fehlt.");
        using var german = typeof(MapBookImport).Assembly.GetManifestResourceStream("Mm3German.xml")
            ?? throw new InvalidDataException("Die deutsche MM3-Kartenliste fehlt.");
        var localization = XElement.Load(german).Elements("Sheet").ToDictionary(entry => (int)entry.Attribute("id")!);
        var maps = new Dictionary<int, LevelMap>();
        foreach (var sheet in XElement.Load(resource).Elements("Sheet").Where(sheet => (int?)sheet.Attribute("gameIndex") > 0))
        {
            int id = (int)sheet.Attribute("gameIndex")!;
            var localized = localization[id];
            sheet.SetAttributeValue("titleDe", (string)localized.Attribute("title")!);
            var notes = sheet.Elements("Notes").Elements("Note").ToArray();
            foreach (var note in localized.Elements("Note"))
                notes[(int)note.Attribute("index")!].SetAttributeValue("deSurface", note.Value);
            maps.Add(id, ReadXeenSheet(sheet, new(), MmTownPlan.IsTerraTown(id)));
        }
        JoinSurface(maps, Mm3DosMap.Overworld, Mm3DosMap.FirstSurfaceSector);
        return maps;
    });

    internal static Dictionary<int, LevelMap> LoadMm3Maps() => Mm3Maps.Value;

    private static void JoinSurface(Dictionary<int, LevelMap> maps, int world, int firstSector)
    {
        var surface = new LevelMap { Level = world, Title = "Overworld", GermanTitle = "Oberwelt" };
        for (int sector = 0; sector < 24; sector++)
        {
            int id = firstSector + sector;
            var map = maps[id];
            foreach (int block in map.Tiles)
            {
                int destination = XeenSession.SurfaceBlock(sector + 1, block);
                surface.Tiles.Add(destination);
                surface.Fills.Add(destination, map.Fills[block]);
                if (map.Notes.TryGetValue(block, out var note)) surface.Notes.Add(destination, note);
                if (map.GermanNotes.TryGetValue(block, out var german)) surface.GermanNotes.Add(destination, german);
                if (map.Markers.TryGetValue(block, out var marker)) surface.Markers.Add(destination, marker);
                for (int side = 0; side < 4; side++)
                    if (map.MmReferenceEdges.TryGetValue(block * 4 + side, out var kind))
                        surface.MmReferenceEdges.Add(destination * 4 + side, kind);
            }
            maps.Remove(id);
        }
        maps.Add(world, surface);
    }

    private static LevelMap ReadXeenSheet(XElement sheet, Dictionary<string, string> translations, bool town)
    {
        int width = (int)sheet.Attribute("width")!;
        int height = (int)sheet.Attribute("height")!;
        int Block(int x, int y) => x > 0 && x < width - 1 && y > 0 && y < height - 1
            ? (y - 1) * 32 + x - 1 : -1;

        using var compressed = new MemoryStream(Convert.FromBase64String(sheet.Element("Grid")!.Value));
        using var gzip = new GZipStream(compressed, CompressionMode.Decompress);
        var map = new LevelMap { Level = (int)sheet.Attribute("gameIndex")!, Title = (string)sheet.Attribute("title")!, GermanTitle = (string?)sheet.Attribute("titleDe"), MmTownBook = town };
        var record = new byte[RecordSize];
        var palette = new Dictionary<uint, System.Windows.Media.Brush>();
        int[] directions = [0, 3, 2, 1];
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            gzip.ReadExactly(record);
            int block = Block(x, y);
            if (block < 0)
                continue;
            map.Tiles.Add(block);
            uint color = BinaryPrimitives.ReadUInt32LittleEndian(record);
            if (!palette.TryGetValue(color, out var fill))
            {
                fill = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(record[2], record[1], record[0]));
                fill.Freeze();
                palette.Add(color, fill);
            }
            map.Fills.Add(block, fill);
            for (int side = 0; side < 4; side++)
                if (record[21 + directions[side]] != 0 &&
                    BinaryPrimitives.ReadUInt32LittleEndian(record.AsSpan(5 + directions[side] * 4, 4)) == 0xff000000)
                    map.SavedEdges[block * 4 + side] = DungeonEdge.Wall;
        }

        foreach (var note in sheet.Elements("Notes").Elements("Note"))
        {
            int block = Block((int)note.Attribute("x")!, (int)note.Attribute("y")!);
            if (block < 0)
                continue;
            string hint = UsefulXeenHint(note.Value);
            if (hint.Length == 0)
                continue;
            map.Notes[block] = map.Notes.TryGetValue(block, out string? previous)
                ? previous + "\n\n" + hint : hint;
            string? german = translations.GetValueOrDefault(note.Value) ?? TranslateXeenHint(hint) ?? (string?)note.Attribute("deSurface");
            string localized = german ?? "[Englisches Original] " + hint;
            const string searched = "Schon durchsucht: Hier ist nichts. Sonst: ";
            const string opened = "Schon geöffnet: Hier ist nichts. Sonst: ";
            if (localized.StartsWith(searched, StringComparison.Ordinal))
                localized = localized[searched.Length..];
            else if (localized.StartsWith(opened, StringComparison.Ordinal))
                localized = localized[opened.Length..];
            map.GermanNotes[block] = map.GermanNotes.TryGetValue(block, out var existing)
                    ? existing + "\n\n" + localized : localized;
            if ((string?)note.Attribute("symbol") is { Length: > 0 } symbol)
            {
                map.Markers[block] = symbol;
                if(town && MmTownPlan.Place(map,block,symbol,hint) is { } place)
                    map.MmTownPlaces[block]=place;
            }
        }
        foreach (var icon in sheet.Elements("Icons").Elements("Icon"))
        {
            int block = Block((int)icon.Attribute("x")!, (int)icon.Attribute("y")!);
            int id = (int)icon.Attribute("id")!;
            int direction = (int)icon.Attribute("dir")! - 1;
            if (block < 0)
                continue;
            if (direction is >= 0 and < 4)
            {
                int edge = block * 4 + direction;
                if (id is 4 or 6 or 7)
                    map.SavedEdges[edge] = DungeonEdge.Door;
                if (MmReferenceEdge.FromIcon(id) is { } kind)
                    map.MmReferenceEdges[edge] = kind;
            }
            if (id is 9 or 10)
                map.SavedFloors[block] = id == 9 ? DungeonTileFeature.StairsUp : DungeonTileFeature.StairsDown;
            else if (id is 11 or 12)
                map.Markers.TryAdd(block, id == 12 ? "◇" : "↗");
        }
        foreach (var label in sheet.Elements("Labels").Elements("Label"))
            map.Labels.Add(((double)label.Attribute("x")! - 1, (double)label.Attribute("y")! - 1,
                (string)label.Attribute("text")!));
        return map;
    }

    private static string? TranslateXeenHint(string hint)
    {
        switch (hint)
        {
            case "Safest Square - Running away or casting Time Distortion teleports to this square":
                return "Sicheres Feld. Bei Flucht oder durch den Zauber Zeitverzerrung landet die Gruppe hier.";
            case "(spiderweb)": return "(Spinnennetz)";
            case "(chandelier)": return "(Kronleuchter)";
            case "What did you expect, money?": return "Was hast du erwartet, Geld?";
            case "Coin, who will take?\n(+Item \"King's Mega Credit\")":
                return "Wer nimmt die Münze? (Megakredit des Königs)";
            case "Enter Vertigo?\nY: {map:F-3, Vertigo} (15,0)":
                return "Vertigo betreten? Bei Bestätigung geht es nach Vertigo (15,0).";
        }

        var damage = System.Text.RegularExpressions.Regex.Match(hint,
            @"^(Random character: )?\((Fire|Physical|Poison|Cold|Electricity|Energy|Magic) damage: (\d+)\)$");
        if (damage.Success)
        {
            string effect = damage.Groups[2].Value switch
            {
                "Fire" => "Feuerschaden", "Physical" => "körperlicher Schaden", "Poison" => "Giftschaden",
                "Cold" => "Kälteschaden", "Electricity" => "Elektrizitätsschaden", "Energy" => "Energieschaden",
                _ => "Magieschaden"
            };
            return (damage.Groups[1].Success ? "Zufälliges Gruppenmitglied: " : "") + $"{damage.Groups[3].Value} {effect}";
        }
        var teleport = System.Text.RegularExpressions.Regex.Match(hint, @"^\(Teleport to (\d+,\s*\d+)\)$");
        if (teleport.Success)
            return $"Teleport nach ({teleport.Groups[1].Value}).";
        var fall = System.Text.RegularExpressions.Regex.Match(hint, @"^Fall to \{map:(.+)\} \((\d+,\s*\d+)\), -(\d+) Damage$");
        return fall.Success ? $"Sturz nach {fall.Groups[1].Value} ({fall.Groups[2].Value}), {fall.Groups[3].Value} Schaden." : null;
    }

    internal static string UsefulXeenHint(string text)
    {
        var lines = text.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(line => !line.Equals("Nothing here.", StringComparison.OrdinalIgnoreCase)
                && !line.Equals("(bench)", StringComparison.OrdinalIgnoreCase)
                && !(line.StartsWith("If you have already ", StringComparison.OrdinalIgnoreCase)
                    && line.EndsWith(": Nothing here.", StringComparison.OrdinalIgnoreCase)))
            .ToArray();
        if (lines.Length == 2 && lines[0].Equals("Otherwise: Tree, who will search?", StringComparison.OrdinalIgnoreCase)
            && lines[1].Equals("(+1-10 Gold)", StringComparison.OrdinalIgnoreCase))
            return "";
        return lines.All(IsActionPrompt) ? "" : string.Join("\n", lines);
    }

    private static bool IsActionPrompt(string line) =>
        line.EndsWith(", who will search?", StringComparison.OrdinalIgnoreCase)
        || line.EndsWith(", who will open?", StringComparison.OrdinalIgnoreCase);

    private static void ReadMarkers(XElement sheet, LevelMap map)
    {
        foreach (string value in ((string?)sheet.Attribute("eobWallMarkers") ?? "").Split(','))
        {
            if (!int.TryParse(value, out int packed))
                continue;
            if (packed is > 0 and < 16384 && packed % 4 != 0)
                map.SavedWalls[packed / 4] = (DungeonWallFeature)(packed % 4);
            else if (packed is >= 65536 and < 77824)
                map.SavedWalls[(packed - 65536) % 4096] = (DungeonWallFeature)(4 + (packed - 65536) / 4096);
        }
        foreach (string value in ((string?)sheet.Attribute("eobTileMarkers") ?? "").Split(','))
        {
            if (int.TryParse(value, out int packed) && packed is > 0 and < Cells * 8 &&
                packed % 8 is >= 1 and <= (int)DungeonTileFeature.Teleporter)
                map.SavedFloors[packed / 8] = (DungeonTileFeature)(packed % 8);
        }
    }
}
