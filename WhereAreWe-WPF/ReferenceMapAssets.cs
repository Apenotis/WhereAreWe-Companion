#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

// The base imagery is sampled directly from the 1536x1024 design concept.
// For the sandstone palette, WPF loads those PNG pixels without recoloring.
internal static class ReferenceMapAssets
{
    internal sealed record Palette(ImageBrush[] Floors, BitmapSource[] Walls, BitmapSource[] Columns, Pen Joint, Brush Mortar);
    private static readonly Dictionary<int, Palette> Art = new();
    private static readonly Dictionary<string,BitmapSource> Originals = new();
    private static readonly Dictionary<string,BitmapSource> Detailed = new();
    private static readonly int[] EnabledThemes = [6];

    private static ImageBrush? shellBrush;
    internal static ImageBrush MapperShell => shellBrush ??= CreateMapperShell();

    private static ImageBrush CreateMapperShell()
    {
        var brush = new ImageBrush(Original("brass-shell"))
        {
            Viewport = new Rect(0, 0, 360, 165), ViewportUnits = BrushMappingMode.Absolute,
            TileMode = TileMode.FlipXY, Stretch = Stretch.Fill
        };
        brush.Freeze();
        return brush;
    }

    internal static bool Supports(int theme) => Array.IndexOf(EnabledThemes,theme)>=0;

    internal static BitmapSource Original(string name)
    {
        if(Originals.TryGetValue(name,out var image)) return image;
        using var stream=typeof(ReferenceMapAssets).Assembly.GetManifestResourceStream($"ReliefReference.{name}.png")
            ?? throw new InvalidOperationException($"Missing reference artwork: {name}");
        var source=new BitmapImage();
        source.BeginInit();
        source.CacheOption=BitmapCacheOption.OnLoad;
        source.StreamSource=stream;
        source.EndInit();
        source.Freeze();
        Originals.Add(name,source);
        return source;
    }

    // Recover some fine local contrast lost when small source tiles are
    // enlarged. Preserve the source alpha and outer pixels so grout and
    // masked sprite edges do not acquire a bright halo.
    internal static BitmapSource DetailedTexture(string name)
    {
        if(Detailed.TryGetValue(name,out var existing))return existing;
        var source=new FormatConvertedBitmap(Original(name),PixelFormats.Bgra32,null,0);
        int width=source.PixelWidth,height=source.PixelHeight,stride=width*4;
        var px=new byte[stride*height];
        source.CopyPixels(px,stride,0);
        var result=(byte[])px.Clone();
        int Light(int p)=> (px[p+2]*54+px[p+1]*183+px[p]*19+128)>>8;
        for(int y=1;y<height-1;y++)
        for(int x=1;x<width-1;x++)
        {
            int p=y*stride+x*4;
            if(px[p+3]<248 || px[p-4+3]<248 || px[p+4+3]<248 ||
                px[p-stride+3]<248 || px[p+stride+3]<248)continue;
            int local=Light(p);
            int near=Light(p-4)+Light(p+4)+Light(p-stride)+Light(p+stride);
            int corners=Light(p-stride-4)+Light(p-stride+4)+Light(p+stride-4)+Light(p+stride+4);
            double broad=(local*4+near*2+corners)/16.0;
            int delta=Math.Clamp((int)Math.Round((local-broad)*.98),-16,16);
            for(int c=0;c<3;c++)
                result[p+c]=(byte)Math.Clamp(px[p+c]+delta,0,255);
        }
        var image=BitmapSource.Create(width,height,96,96,PixelFormats.Bgra32,null,result,stride);
        image.Freeze();
        Detailed.Add(name,image);
        return image;
    }
    private static Brush Ink(byte r, byte g, byte b)
    {
        var bsh=new SolidColorBrush(Color.FromRgb(r,g,b));bsh.Freeze();return bsh;
    }
    private static Pen Line(byte r,byte g,byte b)
    {
        var pen=new Pen(Ink(r,g,b),.62); pen.Freeze(); return pen;
    }

    internal static Palette For(int theme)
    {
        if(Art.TryGetValue(theme,out var art))return art;
        var (floor,wall,joint,mortar)=theme switch {
            0 => ((r:48,g:72,b:83),(r:99,g:125,b:135),Line(35,51,59),Ink(18,34,41)),
            1 => ((r:193,g:168,b:121),(r:174,g:133,b:85),Line(125,94,58),Ink(77,51,30)),
            3 => ((r:211,g:217,b:222),(r:173,g:186,b:198),Line(100,111,125),Ink(61,74,89)),
            5 => ((r:208,g:198,b:174),(r:211,g:200,b:176),Line(133,122,103),Ink(75,68,54)),
            _ => ((r:184,g:157,b:119),(r:199,g:170,b:135),Line(103,77,52),Ink(59,42,27))
        };
        var floors=Enumerable.Range(0,theme==6?54:6).Where(i=>i is not (36 or 44)).Select(i=>
        {
            var b=new ImageBrush(Colorize(theme==6 ? DetailedTexture($"slab{i}") : Original($"floor{i}"),theme,floor,.82)) { Stretch=Stretch.Fill };
            b.Freeze(); return b;
        }).ToArray();
        var walls=Enumerable.Range(0,4)
            .Select(i=>Colorize(theme==6 ? DetailedTexture($"masonry{i}") : Original($"masonry{i}"),theme,wall,.94)).ToArray();
        var columns=Enumerable.Range(0,4).Select(i=>theme==6 ? DetailedTexture($"column{i}") : Original($"column{i}")).ToArray();
        art=new Palette(floors,walls,columns,joint,mortar);
        Art.Add(theme,art);
        return art;
    }

    private static BitmapSource Colorize(BitmapSource image,int theme,(int r,int g,int b) tone,double contrast)
    {
        if(theme==6)return image;
        var src=new FormatConvertedBitmap(image,PixelFormats.Bgra32,null,0);
        int pitch=src.PixelWidth*4;
        var px=new byte[pitch*src.PixelHeight];
        src.CopyPixels(px,pitch,0);
        for(int i=0;i<px.Length;i+=4)
        {
            double y=(px[i+2]*.26+px[i+1]*.62+px[i]*.12-161)*contrast;
            byte Mix(int basis)=>(byte)Math.Clamp(Math.Round(basis+y),0,255);
            px[i]=Mix(tone.b);px[i+1]=Mix(tone.g);px[i+2]=Mix(tone.r);
        }
        var result=BitmapSource.Create(src.PixelWidth,src.PixelHeight,96,96,PixelFormats.Bgra32,null,px,pitch);
        result.Freeze();return result;
    }

    internal static BitmapSource Arrow => DetailedTexture("arrow");

    // Brand-new shape in the sandstone preset; other styles use an individual
    // edge cut/bezel around the exact same textured game object.
    internal static ImageSource? Symbol(string key,int theme)
    {
        if(!Supports(theme) || key is not ("door" or "chest" or "stairs-up" or "stairs-down"))
            return null;

        string file=key=="stairs-down" ? "stairs-up" : key;
        var art=theme==6 ? DetailedTexture(file) : Original(file);
        var group=new DrawingGroup();
        using(var dc=group.Open())
        {
            dc.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,24,24));
            if(theme!=6)
            {
                var outline=Geometry.Parse(theme switch {
                    0=>"M12,1 L22,6 L20,17 L12,23 L4,17 L2,6Z",
                    1=>"M6,2 Q12,0 18,2 L22,8 L21,20 Q12,22 3,20 L2,8Z",
                    3=>"M1,12 L12,1 L23,12 L12,23Z",
                    _=>"M3,5 L7,2 H18 L22,5 V19 L18,22 H7 L3,19Z"
                });
                var (body,edge)=theme switch {
                    0=>(Ink(37,56,66),Line(119,158,174)),
                    1=>(Ink(117,78,41),Line(216,166,99)),
                    3=>(Ink(87,105,125),Line(197,218,237)),
                    _=>(Ink(109,97,77),Line(222,209,176))
                };
                dc.DrawGeometry(body,edge,outline);
            }
            if(key=="stairs-down")dc.PushTransform(new ScaleTransform(-1,1,12,12));
            double width=theme==6?23:18;
            double height=width*art.PixelHeight/art.PixelWidth;
            if(height>23){width*=23/height;height=23;}
            dc.DrawImage(art,new Rect((24-width)*.5,(24-height)*.5,width,height));
            if(key=="stairs-down")dc.Pop();
        }
        group.Freeze();
        var result=new DrawingImage(group);
        result.Freeze();return result;
    }
}
