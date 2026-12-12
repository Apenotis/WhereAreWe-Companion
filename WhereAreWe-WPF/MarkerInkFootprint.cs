#nullable enable
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

// Artwork can have identical canvas dimensions but very different amounts
// of transparent padding. Measure each sprite once, not every map redraw.
internal static class MarkerInkFootprint
{
    private sealed record Footprint(Rect Bounds);
    private static readonly ConditionalWeakTable<ImageSource,Footprint> Cache=new();
    private const int Sample=96;

    internal static Rect Fit(ImageSource source,Point center,double extent)
    {
        Rect bounds=Cache.GetValue(source,Measure).Bounds;
        double scale=extent/Math.Max(bounds.Width,bounds.Height);
        return new Rect(center.X-(bounds.X+bounds.Width/2)*scale,
            center.Y-(bounds.Y+bounds.Height/2)*scale,scale,scale);
    }

    private static Footprint Measure(ImageSource source)
    {
        var visual=new DrawingVisual();
        using(var dc=visual.RenderOpen()) dc.DrawImage(source,new Rect(0,0,Sample,Sample));
        var bitmap=new RenderTargetBitmap(Sample,Sample,96,96,PixelFormats.Pbgra32);
        bitmap.Render(visual);
        byte[] pixels=new byte[Sample*Sample*4];
        bitmap.CopyPixels(pixels,Sample*4,0);
        int x0=Sample,y0=Sample,x1=-1,y1=-1;
        for(int y=0;y<Sample;y++)
            for(int x=0;x<Sample;x++)
            {
                if(pixels[(y*Sample+x)*4+3]<64) continue;
                x0=Math.Min(x0,x);y0=Math.Min(y0,y);
                x1=Math.Max(x1,x);y1=Math.Max(y1,y);
            }
        if(x1<x0 || y1<y0) return new(new Rect(0,0,1,1));
        return new(new Rect(x0/(double)Sample,y0/(double)Sample,
            (x1-x0+1)/(double)Sample,(y1-y0+1)/(double)Sample));
    }
}