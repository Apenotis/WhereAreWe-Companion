#nullable enable
using System.IO;
using System.Security.Cryptography;
using WhereAreWe.Wpf;

internal static class LandsOfLoreChecks
{
    private static void VerifyWindow(LandsOfLoreSave.Snapshot map)
    {
        Exception? error=null;
        var thread=new Thread(() => {
            var folder=Path.Combine(Path.GetTempPath(),"LoL-Mapper-Checks-"+Guid.NewGuid());
            Directory.CreateDirectory(folder);
            var app=new MainWindow(Path.Combine(folder,"preferences.json"));
            try {
                app.ShowLandsOfLore(map);
                var overview=(MapCanvas)app.FindName("Overview");
                var status=(System.Windows.Controls.TextBlock)app.FindName("Status");
                overview.Measure(new System.Windows.Size(640,480));
                overview.Arrange(new System.Windows.Rect(0,0,640,480));
                overview.UpdateLayout();
                var raster=new System.Windows.Media.Imaging.RenderTargetBitmap(640,480,96,96,System.Windows.Media.PixelFormats.Pbgra32);
                raster.Render(overview);
                string source=map.ScummVm ? "ScummVM" : "DOSBox";
                if (overview.Map?.Level!=map.Area || overview.Facing!=map.Facing || overview.Party!=map.Party || !status.Text.Contains(source))
                    throw new InvalidOperationException("Wrong imported preview, party marker, or source status.");
            } catch(Exception e) { error=e; }
            finally { app.Close(); }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null) throw new InvalidOperationException("Lands of Lore window failed.",error);
        Console.WriteLine("PASS WPF opens and renders the selected saved area and party.");
    }

    internal static void Run(string root, params string[] paths)
    {
        var test=LandsOfLoreSave.Expand(new byte[]{130, 1, 2, 0, 2, 128},5);
        if (!test.SequenceEqual(new byte[]{1,2,1,2,1})) throw new InvalidOperationException("Bad bounded copy.");
        foreach (var bad in new byte[][]{[0,0],[254,1],[190,1],[128]})
        {
            try { LandsOfLoreSave.Expand(bad,5); }
            catch(InvalidDataException) { continue; }
            throw new InvalidOperationException("Bad compressed input was accepted.");
        }
        foreach(string path in paths)
        {
            byte[] before=SHA256.HashData(File.ReadAllBytes(path));
            var map=LandsOfLoreSave.Load(path,root);
            if(!SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(before)) throw new IOException("Input changed.");
            var area=map.Maps[map.Area];
            if(area.Geometry==null || !area.Tiles.Contains(map.Party) || area.PreviewParty != map.Party ||
               area.PreviewFacing != map.Facing || area.Width!=32 || area.Height!=32 || map.Maps.Count<2)
                throw new InvalidOperationException("Incomplete map.");
            if (path == paths[0]) VerifyWindow(map);
            Console.WriteLine($"PASS {(map.ScummVm ? "ScummVM" : "DOSBox")}: {map.Maps.Count} explored areas, active area {map.Area}, {area.Tiles.Count} visible tiles, no file changes.");
        }
    }
}

