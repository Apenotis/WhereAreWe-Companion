#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    private static ImageSource BuildQuillIcon(string key,Sprite variant)
    {
        if (key is "button" or "lever" or "lever-neutral")
            return BuildQuillControl(key);
        string? texture=key switch
        {
            "chest" or "door" or "plate" => key,
            "stairs-up" or "stairs-down" => "stairs",
            _ => null
        };
        if(texture==null)return BuildSilverVaultIcon(key,variant,quill:true);
        var source=ReferenceMapAssets.Original("quill-"+texture);
        var group=new DrawingGroup();
        using(var dc=group.Open())
        {
            dc.DrawGeometry(Brushes.Transparent,null,Frame);
            double largest=texture=="plate"?17.5:22;
            double scale=largest/Math.Max(source.PixelWidth,source.PixelHeight);
            double width=source.PixelWidth*scale,height=source.PixelHeight*scale;
            if(key=="stairs-down")dc.PushTransform(new ScaleTransform(1,-1,12,12));
            var bounds = new Rect(12-width/2,12-height/2,width,height);
            // Follow the alpha silhouette, not the rectangular PNG bounds.
            // Cache this small vector drawing with the other icon variants.
            var mask = new ImageBrush(source) { Stretch = Stretch.Fill };
            mask.Freeze();
            DrawOutline(.92, Paint("#2C1B12"));
            DrawOutline(.40, Paint("#FFF0CC"));
            var (shadow, highlight) = texture switch
            {
                "stairs" => (Color.FromRgb(32,54,63), Color.FromRgb(166,214,220)),
                "plate" => (Color.FromRgb(36,60,54), Color.FromRgb(170,210,182)),
                "chest" => (Color.FromRgb(60,38,26), Color.FromRgb(242,200,127)),
                _ => (Color.FromRgb(49,31,26), Color.FromRgb(217,178,132))
            };
            dc.DrawImage(TintRelief(source,shadow,highlight),bounds);
            void DrawOutline(double offset, Brush ink)
            {
                foreach (Vector axis in new Vector[] { new(1,0), new(-1,0), new(0,1), new(0,-1),
                    new(.707,.707), new(-.707,.707), new(.707,-.707), new(-.707,-.707) })
                {
                    var edge = bounds;
                    edge.Offset(axis * offset);
                    dc.PushOpacityMask(mask);
                    dc.DrawRectangle(ink,null,edge);
                    dc.Pop();
                }
            }
            if(key=="stairs-down")dc.Pop();
        }
        group.Freeze();
        var result=new DrawingImage(group);
        result.Freeze();
        return result;
    }

    // Dark blue-green enamel separates controls from the ochre masonry.
    // The base straddles the same Y=15.6 pivot in both lever poses.
    private static DrawingImage BuildQuillControl(string key)
    {
        var ink = Paint("#18272C");
        var enamel = Paint("#1E5962");
        var highlight = Paint("#CAEEE7");
        var metal = Paint("#F9D89A");
        var drawing = new DrawingGroup();
        using (var dc = drawing.Open())
        {
            dc.DrawGeometry(Brushes.Transparent,null,Frame);
            if (key == "button")
            {
                var socket = FrozenGeometry("M4,4 H20 L22,8 V17 L18,21 H6 L2,17 V8 Z");
                dc.DrawGeometry(enamel,Pen(ink,2.1),socket);
                dc.DrawEllipse(ink,Pen(highlight,.95),new Point(12,12),6.1,6.1);
                dc.DrawEllipse(metal,null,new Point(12,12),4.15,4.15);
                dc.DrawEllipse(Brushes.OldLace,null,new Point(11,10.8),1.2,1.2);
            }
            else
            {
                var head = key == "lever-neutral" ? new Point(12,6) : new Point(18,6);
                var pivot = new Point(12,16.3);
                dc.DrawLine(Pen(ink,6.2),pivot,head);
                dc.DrawLine(Pen(highlight,3.0),pivot,head);
                dc.DrawEllipse(enamel,Pen(ink,1.8),head,3.95,3.95);
                dc.DrawEllipse(metal,null,head,2.25,2.25);
                dc.DrawGeometry(enamel,Pen(ink,1.75),FrozenGeometry("M3,20 L6,16 H18 L21,20 V22 H3 Z"));
                dc.DrawLine(Pen(highlight,1.10),new Point(6,19.5),new Point(18,19.5));
            }
        }
        drawing.Freeze();
        var result = new DrawingImage(drawing);
        result.Freeze();
        return result;
    }

    private static BitmapSource TintRelief(BitmapSource source, Color shadow, Color highlight)
    {
        var bitmap = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
        int stride = bitmap.PixelWidth * 4;
        var pixels = new byte[stride * bitmap.PixelHeight];
        bitmap.CopyPixels(pixels,stride,0);
        for (int i=0; i<pixels.Length; i+=4)
        {
            if (pixels[i+3]==0) continue;
            double tone = Math.Clamp((.2126*pixels[i+2]+.7152*pixels[i+1]+.0722*pixels[i]-20)/230,0,1);
            byte Mix(byte lo, byte hi) => (byte)Math.Round(lo+(hi-lo)*tone);
            pixels[i]=Mix(shadow.B,highlight.B);
            pixels[i+1]=Mix(shadow.G,highlight.G);
            pixels[i+2]=Mix(shadow.R,highlight.R);
        }
        var result=BitmapSource.Create(bitmap.PixelWidth,bitmap.PixelHeight,bitmap.DpiX,bitmap.DpiY,
            PixelFormats.Bgra32,null,pixels,stride);
        result.Freeze();
        return result;
    }
}
