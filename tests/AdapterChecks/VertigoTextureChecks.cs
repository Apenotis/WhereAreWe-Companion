#nullable enable
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class VertigoTextureChecks
{
    internal static void Run(string output)
    {
        Exception? error=null;
        var ui=new Thread(() => {
            try { Check(output); }
            catch(Exception ex){error=ex;}
        });
        ui.SetApartmentState(ApartmentState.STA);
        ui.Start(); ui.Join();
        if(error!=null) throw new InvalidOperationException("Vertigo backdrop check failed.",error);
        Console.WriteLine("PASS Vertigo: no texture outside the map, flat reference paving, other towns/dungeons unchanged.");
    }

    private static void Check(string output)
    {
        Directory.CreateDirectory(output);
        var book=MapBookImport.LoadXeenMaps();
        var vertigo=book[28].WithPersonalNotes();
        var ownLevel28=new LevelMap { Level=28 };
        var canvas=new MapCanvas { Theme=9, Map=vertigo };
        canvas.SetWallPattern(WallPattern.EmbossedPaper,useOverride:true);
        canvas.SetFloorPattern(FloorPattern.EmbossedPaperGrid);
        canvas.SetDungeonSpriteStyle(9);
        canvas.SetDungeonFog(false);
        canvas.ShowNotes=false;
        Need(canvas.UsesPlainVertigoBackdrop(vertigo) && !canvas.UsesPlainVertigoBackdrop(ownLevel28) &&
            !canvas.UsesPlainVertigoBackdrop(book[285]) && !canvas.UsesPlainVertigoBackdrop(book[33]),"The fix must not touch other maps.");
        foreach (var (w,h) in new[]{(1440,820),(2050,950)})
        {
            canvas.Measure(new Size(w,h));
            canvas.Arrange(new Rect(0,0,w,h));
            canvas.Fit();
            canvas.UpdateLayout();
            byte[] pixels=Render(canvas,w,h,w==2050?Path.Combine(output,"Vertigo-Praegung.png"):null);
            Color At(int x,int y)
            {
                int i=(y*w+x)*4;
                return Color.FromRgb(pixels[i+2],pixels[i+1],pixels[i]);
            }
            var plain=At(4,4);
            var expected=Color.FromRgb(46,57,61);
            Need(plain==expected &&
                Enumerable.Range(5,160).All(x=>At(x,10)==plain && At(w-x-1,h-8)==plain),
                "The blank margins must use solid ink instead of the embossed bitmap.");
            var bounds=typeof(MapCanvas).GetMethod("Bounds",BindingFlags.NonPublic|BindingFlags.Instance,null,[typeof(int)],null)!;
            int samples=0, flat=0, wallCells=0, neutralWallCells=0;
            foreach (int block in vertigo.Tiles)
            {
                if(MmTownPlan.Ground(vertigo,block)==MmTownGround.Blocked &&
                    !vertigo.VisibleNoteBlocks().Contains(block) && !vertigo.Markers.ContainsKey(block))
                {
                    var r=(Rect)bounds.Invoke(canvas,[block])!;
                    var x=(int)(r.Left+r.Width*.50); var y=(int)(r.Top+r.Height*.50);
                    if(x>=0 && y>=0 && x<w && y<h)
                    {
                        wallCells++;
                        if(At(x,y)==plain) neutralWallCells++;
                    }
                }
                if(vertigo.Edge(block,0)!=DungeonEdge.Wall || !vertigo.Fills.TryGetValue(block,out var paint) ||
                    paint is not SolidColorBrush fill || fill.Color.R<160 || vertigo.Markers.ContainsKey(block) ||
                    vertigo.VisibleNoteBlocks().Contains(block) || vertigo.MmReferenceEdges.ContainsKey(block*4))continue;
                var tile=(Rect)bounds.Invoke(canvas,[block])!;
                if(tile.Width<15 || tile.Left<4 || tile.Top<4 || tile.Right>=w-4 || tile.Bottom>=h-4)continue;
                var p=At((int)(tile.Left+tile.Width*.48),(int)(tile.Top+tile.Height*.31));
                samples++;
                if(p==fill.Color) flat++;
            }
            Need(wallCells>100 && neutralWallCells>=wallCells*.97,
                $"Solid cells should match the plain wall interior ({neutralWallCells}/{wallCells} neutral tiles).");
            Need(samples>4 && flat>=samples*.95,$"Town wall shadows must not darken paving ({flat}/{samples} clear samples).");
        }
    }

    private static byte[] Render(MapCanvas canvas,int width,int height,string? file)
    {
        var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bitmap.Render(canvas);
        if(file!=null)
        {
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bitmap));
            using var stream=File.Create(file);
            png.Save(stream);
        }
        var pixels=new byte[width*height*4];
        bitmap.CopyPixels(pixels,width*4,0);
        return pixels;
    }

    private static void Need(bool condition,string message)
    {
        if(!condition) throw new InvalidOperationException(message);
    }
}
