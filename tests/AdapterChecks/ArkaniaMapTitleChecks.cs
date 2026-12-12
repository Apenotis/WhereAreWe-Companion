#nullable enable
using System.IO;
using System.Windows.Controls;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class ArkaniaMapTitleChecks
{
    // Called on the existing schick-options STA, using synthetic read-only frames.
    internal static void Run()
    {
        var blade = new SchicksalsklingeDosLive.Snapshot(1224,16,4,11,DungeonFacing.East,true,
            new byte[256],new byte[64],[]);
        blade.Visited[11*4]=8;
        Check(window => window.ApplySchicksalsklingeFrame(blade), blade.MapName(true), blade.MapName(false));

        var forge = SternenschweifDosLive.Forge;
        var seen = new byte[forge.Width*forge.Height];
        var tiles = new byte[seen.Length*2];
        int start = forge.Width*2+9;
        seen[start]=1;
        tiles[start*2]=3;
        var star = new SternenschweifDosLive.Snapshot(9,2,DungeonFacing.North,tiles,seen,forge);
        Check(window => window.ApplySternenschweifFrame(star), forge.English, forge.German);

        var sewer = RivaDosLive.MapArea(2)!;
        var fog = new byte[RivaDosLive.PackedLength];
        var terrain = new byte[RivaDosLive.PackedLength];
        fog[RivaDosLive.Stride]=4;
        terrain[RivaDosLive.Stride]=4;
        var riva = new RivaDosLive.Snapshot(1.5,1.5,0,fog,terrain,sewer.Id);
        Check(window => window.ApplyRivaFrame(riva), sewer.English, sewer.German);
        Console.WriteLine("PASS Arkania live map headings and library labels follow UI language, not hint language.");
    }

    private static void Check(Action<MainWindow> load, string english, string german)
    {
        if (english == german) throw new InvalidOperationException("Probe needs distinct bilingual area names.");
        var window = new MainWindow(Path.Combine(Path.GetTempPath(),"Arkania-Titles-"+Guid.NewGuid(),"settings.json"));
        try
        {
            var language = (ComboBox)window.FindName("UiLanguagePicker");
            var notes = (ComboBox)window.FindName("NoteLanguage");
            var heading = (TextBlock)window.FindName("MapHeading");
            var canvas = (MapCanvas)window.FindName("Overview");
            load(window);

            void AssertLabels(string expected, string alternate, bool englishNotes)
            {
                var entries = window.ImportedLibraryEntries();
                if (heading.Text!=expected || entries is not [{ } entry] || entry.Label!=expected ||
                    entry.AlternateLabel!=alternate || canvas.EnglishNotes!=englishNotes)
                    throw new InvalidOperationException($"Wrong map title, alternate label, or hint setting for '{expected}'.");
            }

            // Fresh English UI and German hint text must coexist.
            if (language.SelectedIndex!=1 || notes.SelectedIndex!=0)
                throw new InvalidOperationException("Unexpected first-start defaults.");
            AssertLabels(english,german,false);
            notes.SelectedIndex=1;
            AssertLabels(english,german,true);
            language.SelectedIndex=0;
            AssertLabels(german,english,true);
            notes.SelectedIndex=0;
            AssertLabels(german,english,false);
        }
        finally { window.Close(); }
    }
}
