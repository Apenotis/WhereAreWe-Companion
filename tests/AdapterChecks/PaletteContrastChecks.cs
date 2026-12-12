#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;

internal static class PaletteContrastChecks
{
    internal static void Run()
    {
        var items = MapCanvas.MapSymbolKinds.Select(item => item.Key == "stairs" ? "stairs-up" : item.Key)
            .Concat(["door-open","lever-neutral","stairs-down"])
            .Concat(Enumerable.Range(0,8).Select(i => i.ToString(System.Globalization.CultureInfo.InvariantCulture)))
            .ToArray();

        var failures = new List<string>();
        foreach (int preset in new[] { 3, 7, 8 })
        {
            var backing = preset switch
            {
                8 => new[] { Color.FromRgb(230,189,131), Color.FromRgb(150,103,54) },
                _ => new[] { Color.FromRgb(179,177,170), Color.FromRgb(104,102,98) }
            };
            foreach (int size in new[] { 18, 30 })
            {
                double weakest = 1;
                string weakestKey = "";
                foreach (var color in backing)
                foreach (string key in items)
                {
                    var icon = DungeonSprites.Object(key,preset);
                    byte[] alpha = Draw(icon,Colors.Transparent,size);
                    byte[] pixels = Draw(icon,color,size);
                    double floor = Luma(color.R,color.G,color.B);
                    int visible = 0, contrast = 0;
                    for (int i=0; i<pixels.Length; i+=4)
                    {
                        if (alpha[i+3] < 128) continue;
                        visible++;
                        double ink = Luma(pixels[i+2],pixels[i+1],pixels[i]);
                        double ratio = (Math.Max(ink,floor)+.05)/(Math.Min(ink,floor)+.05);
                        if (ratio>=2.0) contrast++;
                    }
                    double fraction=(double)contrast/Math.Max(visible,1);
                    double minimum = preset==8 && key is ("lever" or "lever-neutral" or "button") ? .38 : .14;
                    if (visible < size || fraction < minimum)
                        failures.Add($"Preset {preset}/{key} at {size}px, {color}: {fraction:P0} distinguishable foreground.");
                    if (fraction < weakest) (weakest,weakestKey)=(fraction,key);
                }
                Console.WriteLine($"Contrast preset {preset}: {items.Length} icons at {size}px, light and shaded surfaces; lowest contrast share {weakest:P0} ({weakestKey}).");
            }
        }

        if(failures.Count>0) throw new InvalidOperationException(string.Join(Environment.NewLine,failures));

        if (MapCanvas.WallControlExtent("lever",8,64) != MapCanvas.WallControlExtent("button",8,64) ||
            MapCanvas.WallControlExtent("lever",8,64) <= MapCanvas.WallControlExtent("lever",0,64))
            throw new InvalidOperationException("Quillstone wall controls must share their larger static/animation extent.");

        if (Environment.GetEnvironmentVariable("MAPPER_CONTRAST_PREVIEW") is { Length: > 0 } directory)
        {
            Directory.CreateDirectory(directory);
            RenderSheet(directory,items);
        }
    }

    private static double Luma(byte r, byte g, byte b)
    {
        static double Linear(double v) => v <= .04045 ? v/12.92 : Math.Pow((v+.055)/1.055,2.4);
        return .2126*Linear(r/255.0)+.7152*Linear(g/255.0)+.0722*Linear(b/255.0);
    }

    private static byte[] Draw(ImageSource image, Color backing, int side)
    {
        var visual=new DrawingVisual();
        using (var dc=visual.RenderOpen())
        {
            var box=new Rect(0,0,side,side);
            dc.DrawRectangle(new SolidColorBrush(backing),null,box);
            dc.DrawImage(image,box);
        }
        var bitmap=new RenderTargetBitmap(side,side,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var pixels=new byte[side*side*4];
        bitmap.CopyPixels(pixels,side*4,0);
        return pixels;
    }

    private static void RenderSheet(string directory, string[] items)
    {
        const int pitch=112, row=105, columns=9;
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.WhiteSmoke,null,new Rect(0,0,pitch*columns,row*3));
            for(int i=0;i<items.Length;i++)
            {
                var cell=new Rect(i%columns*pitch,i/columns*row,pitch,row-19);
                dc.DrawImage(ReferenceMapAssets.Original($"quill-floor{i%9}"),cell);
                dc.DrawRectangle(new SolidColorBrush(Color.FromArgb(78,36,21,12)),null,
                    new Rect(cell.X+cell.Width/2,cell.Y,cell.Width/2,cell.Height));
                var icon=DungeonSprites.Object(items[i],8);
                dc.DrawImage(icon,new Rect(cell.X+9,cell.Y+33,18,18));
                dc.DrawImage(icon,new Rect(cell.X+62,cell.Y+23,37,37));
                dc.DrawText(new FormattedText(items[i],System.Globalization.CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,new Typeface("Segoe UI"),12,Brushes.Black,1),new Point(cell.X+6,cell.Bottom+2));
            }
        }
        var bitmap=new RenderTargetBitmap(pitch*columns,row*3,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        var png=new PngBitmapEncoder(); png.Frames.Add(BitmapFrame.Create(bitmap));
        using var output=File.Create(Path.Combine(directory,"Federstein-Symbolpalette.png"));
        png.Save(output);
    }
}
