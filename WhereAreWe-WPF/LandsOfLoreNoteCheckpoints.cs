#nullable enable
using System.IO;
using System.Text.Json;

namespace WhereAreWe.Wpf;

// Mapper-only snapshots of annotation text and markers. The key denotes the
// complete native save payload, not the slot name, coordinates or an mtime.
internal sealed class LandsOfLoreNoteCheckpoints(string preferencesPath,string directory="LandsOfLoreNotes")
{
    private readonly string folder = Path.Combine(
        Path.GetDirectoryName(Path.GetFullPath(preferencesPath))!, directory);

    internal static MainWindow.Exploration Copy(MainWindow.Exploration notes) => new()
    {
        Notes = new(notes.Notes),
        Categories = new(notes.Categories)
    };

    internal MainWindow.Exploration Load(string? digest)
    {
        if (!ValidDigest(digest)) return new();
        try
        {
            var file = new FileInfo(Path.Combine(folder,digest+".json"));
            if (file.Exists && file.Length <= 4_000_000 &&
                JsonSerializer.Deserialize<MainWindow.Exploration>(File.ReadAllText(file.FullName)) is { } saved &&
                saved.Notes != null && saved.Categories != null)
                return Copy(saved);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return new();
    }

    internal bool Save(string digest,MainWindow.Exploration notes)
    {
        if (!ValidDigest(digest)) return false;
        string path = Path.Combine(folder,digest+".json");
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(temp,JsonSerializer.Serialize(Copy(notes)));
            File.Move(temp,path,overwrite:true);
            return true;
        }
        catch (IOException) { return false; }
        catch (UnauthorizedAccessException) { return false; }
        finally
        {
            try { File.Delete(temp); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
    }

    private static bool ValidDigest(string? digest) => digest is { Length:64 } &&
        digest.All(c=> c is >= '0' and <= '9' or >= 'A' and <= 'F');
}
