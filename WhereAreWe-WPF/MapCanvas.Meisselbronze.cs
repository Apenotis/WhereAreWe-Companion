#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // A separate material from Obsidian: matte blue-black basalt, warm cut
    // wall blocks and a few aged bronze inlays, with no purple or bright trim.
    private const double BronzeWallDepth = .35;
    private static readonly Lazy<BitmapSource[][]> BronzeWallFaces = new(() =>
        Enumerable.Range(0,4).Select(side => Enumerable.Range(0,4)
            .Select(variant => MakeBronzeTexture(0, side, variant)).ToArray()).ToArray());
    private static readonly Lazy<BitmapSource[,]> BronzeJointFaces = new(() =>
        CreateMiterFaces(BronzeWallFaces.Value.Select(faces=>faces[0]).ToArray(), BronzeWallDepth));
    private static readonly Lazy<BitmapSource[]> BasaltSlabs = new(() =>
        Enumerable.Range(0,12).Select(i=>MakeBronzeTexture(1,0,i)).ToArray());
    private static readonly Lazy<Brush> BronzeMapBackground = new(() =>
    {
        var brush = new ImageBrush(MakeBronzeTexture(2,0,0))
        {
            ViewportUnits = BrushMappingMode.Absolute, Viewport = new Rect(0,0,192,192), TileMode = TileMode.FlipXY
        };
        brush.Freeze();
        return brush;
    });

    internal static int BronzeWallVariant(int x,int y,bool vertical) =>
        (TileVariation(x+y*131+(vertical?743:19))%19) switch
        { 0 or 1 => 1, 2 => 2, 3 => 3, _ => 0 };

    internal static BitmapSource MakeBronzeTexture(int material,int side,int variant)
    {
        bool wall=material==0, floor=material==1, vertical=wall&&(side&1)!=0;
        int w=wall?(vertical?56:160):floor?128:192, h=wall?(vertical?160:56):w;
        var pixels=new byte[w*h*4];
        int seed=2191+material*211+side*7+(wall?0:variant*163);
        for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                double u=(x+.5)/w, v=(y+.5)/h;
                double sx=wall?(vertical?y:x):x, sy=wall?(vertical?x:y):y;
                double grain=MaterialNoise(sx,sy,19,seed)*.50
                    +MaterialNoise(sx,sy,8,seed+43)*.27
                    +MaterialNoise(sx,sy,3,seed+89)*.15
                    +MaterialNoise(sx,sy,1,seed+191)*.08;
                double shift;
                double r,g,b;
                if(wall)
                {
                    double along=vertical?v:u, across=vertical?u:v;
                    double edge=Math.Min(across,1-across);
                    bool top=across<(side is 0 or 3?.56:.41);
                    // Stone strips meet at the existing diagonal miter, so no
                    // raised corner block or accent spans the end of a wall.
                    double joint=.50+MaterialNoise(0,sy,18,seed+11)*.064;
                    double jointDist=Math.Abs(along-joint);
                    shift=(grain-.5)*53+(top?11:-10);
                    shift+=edge<.046 ? -22 : edge<.128 ? (top?23:-14) : 0;
                    shift+=jointDist<.008 ? -24 : jointDist<.020 ? (along<joint?9:-6) : 0;
                    shift+=(MaterialNoise(sx,sy,37,seed+3)-.5)*12;
                    r=82+shift; g=70+shift; b=62+shift;
                    double left=variant==2?.59:.21, right=variant==1?.40:variant==2?.79:.37;
                    bool accent=variant>0 && along>left && along<right && across>.34 && across<.61;
                    if(accent)
                    {
                        double relief=across<.39?27:across>.56?-26:0;
                        double cap=Math.Min(along-left,right-along);
                        if(cap<.013) relief-=21;
                        double rivet=Math.Min(Math.Abs(along-left-.031),Math.Abs(right-along-.031));
                        if(rivet*rivet*8+Math.Pow(across-.476,2)<.0026) relief-=17;
                        shift=relief+(grain-.5)*35;
                        r=143+shift; g=95+shift*.82; b=54+shift*.64;
                    }
                }
                else if(floor)
                {
                    double bevel=Math.Min(Math.Min(u,1-u),Math.Min(v,1-v));
                    double offset=(variant%5-2)*1.8;
                    shift=(grain-.5)*41+offset;
                    if(bevel<.014) shift-=14;
                    else if(bevel<.033) shift+=Math.Min(u,v)<.035?10:-7;
                    // Sparse mineral seams are darker than the stone, never a
                    // bright streak that can be mistaken for a symbol or path.
                    double seam=.42+.31*u+(MaterialNoise(x,0,23,seed+7)-.5)*.11;
                    if(variant%4==0 && Math.Abs(v-seam)<.007 && u>.17 && u<.74) shift-=7;
                    r=67+shift; g=72+shift; b=75+shift;
                }
                else
                {
                    shift=(grain-.5)*19+(MaterialNoise(sx,sy,53,seed+21)-.5)*12;
                    r=20+shift; g=25+shift; b=28+shift;
                }
                int i=(y*w+x)*4;
                pixels[i]=Byte(b); pixels[i+1]=Byte(g); pixels[i+2]=Byte(r); pixels[i+3]=255;
            }
        var image=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
        image.Freeze();
        return image;

        static byte Byte(double value) => (byte)Math.Clamp(Math.Round(value),0,255);
    }

    private static double MaterialNoise(double x,double y,int scale,int seed)
    {
        x/=scale; y/=scale;
        int ix=(int)x, iy=(int)y;
        double a=x-ix, b=y-iy;
        a=a*a*(3-2*a); b=b*b*(3-2*b);
        double p=Hash(ix,iy,seed), q=Hash(ix,iy+1,seed);
        p+=(Hash(ix+1,iy,seed)-p)*a; q+=(Hash(ix+1,iy+1,seed)-q)*a;
        return p+(q-p)*b;

        static double Hash(int x,int y,int seed)
        {
            uint n=unchecked((uint)(x*374761393+y*668265263+seed*1274126177));
            n=unchecked((n^(n>>13))*1274126177u);
            return ((n^(n>>16))&1023)/1023.0;
        }
    }
}