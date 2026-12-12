#nullable enable
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using WhereAreWe.Wpf;

internal static class MapperInstallChecks
{
    internal static void Run(string publish, string scratch, Version version, string? clonedProfile=null, string noteStoreName="RivaNotes")
    {
        if (Directory.Exists(scratch)) throw new InvalidOperationException("Use a new test install folder.");
        Directory.CreateDirectory(scratch);
        // Only use a cloned test profile, never the active user profile.
        string? noteDirectory=clonedProfile==null?null:Path.Combine(clonedProfile,noteStoreName);
        var oldNotes=noteDirectory==null?new Dictionary<string,byte[]>():
            Directory.EnumerateFiles(noteDirectory,"*.json",SearchOption.TopDirectoryOnly).ToDictionary(
                p=>p,p=>File.ReadAllBytes(p));
        if(clonedProfile!=null && oldNotes.Count==0)
            throw new InvalidOperationException("The cloned profile needs a prior game note fixture.");
        var zip=Path.Combine(scratch,"test-update.zip");
        ZipFile.CreateFromDirectory(publish,zip,CompressionLevel.Optimal,includeBaseDirectory:false);
        var size=new FileInfo(zip).Length;
        if(size is 0 or >150_000_000) throw new InvalidOperationException("Test package exceeds the updater download limit.");
        using var data=File.OpenRead(zip);
        var digest="sha256:"+Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
        using(var verify=ZipFile.OpenRead(zip))
            if(verify.Entries.Any(e=>new[]{".GAM",".ALF",".MAD",".DAT",".PDF"}
                .Contains(Path.GetExtension(e.Name),StringComparer.OrdinalIgnoreCase)))
                throw new InvalidOperationException("The update contains game data.");
        var root=Path.Combine(scratch,"Versions");
        Directory.CreateDirectory(root);
        var package=new MapperUpdates.Offer(version,new Uri("https://github.com/"),
            new Uri("https://github.com/"),digest,size,"Local test package");
        try
        {
            MapperUpdates.VerifyAndInstall(zip,Path.Combine(scratch,"invalid-digest"),root,
                package with {Digest="sha256:"+new string('0',64)},CancellationToken.None);
            throw new InvalidOperationException("Incorrect digest accepted.");
        }
        catch(InvalidDataException)
        {
            if(Directory.GetFileSystemEntries(root).Length>0)throw new InvalidOperationException("Rejected update created an install.");
        }

        string installed=MapperUpdates.VerifyAndInstall(zip,Path.Combine(scratch,"staging"),root,package,CancellationToken.None);
        if(!File.Exists(installed) || !File.Exists(Path.Combine(Path.GetDirectoryName(installed)!,"coreclr.dll")))
            throw new InvalidOperationException("Verified update not installed with its runtime.");
        if(clonedProfile!=null)
        {
            var store=new LandsOfLoreNoteCheckpoints(Path.Combine(clonedProfile,"settings.json"),noteStoreName);
            foreach(var (path,bytes) in oldNotes)
            {
                var old=System.Text.Json.JsonSerializer.Deserialize<MainWindow.Exploration>(bytes);
                var actual=store.Load(Path.GetFileNameWithoutExtension(path));
                if(old==null || old.Notes.Count==0 || !bytes.AsSpan().SequenceEqual(File.ReadAllBytes(path)) ||
                   !old.Notes.OrderBy(p=>p.Key).SequenceEqual(actual.Notes.OrderBy(p=>p.Key)) ||
                   !old.Categories.OrderBy(p=>p.Key).SequenceEqual(actual.Categories.OrderBy(p=>p.Key)))
                    throw new InvalidOperationException("Game note or marker regression after local update.");
            }
            Console.WriteLine($"PASS {noteStoreName}: prior notes and markers unchanged and readable after the local update.");
        }
        Console.WriteLine($"PASS local updater package integrity, installation and runtime; ZIP {size:N0} bytes.");
        Console.WriteLine(installed);
    }
}
