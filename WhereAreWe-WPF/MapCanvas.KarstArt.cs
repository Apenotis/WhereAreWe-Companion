#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    // One small frozen set shared across all maps: no weathering vector pass
    // per tile, no per-zoom rebuilding of the texture itself.
    private const double KarstWallDepth = .31;
    private static readonly Brush KarstDistantStone = Ink(134,126,101);
    private static readonly Lazy<BitmapSource[][]> KarstWallFaces = new(() =>
        Enumerable.Range(0,4).Select(side => Enumerable.Range(0,3)
            .Select(variant => MakeKarstTexture(0,side,variant)).ToArray()).ToArray());
    private static readonly Lazy<BitmapSource[,]> KarstJointFaces = new(() =>
        CreateMiterFaces(KarstWallFaces.Value.Select(f=>f[0]).ToArray(),KarstWallDepth));
    private static readonly Lazy<BitmapSource[]> KarstSlabs = new(() =>
        Enumerable.Range(0,18).Select(i=>MakeKarstTexture(1,0,i)).ToArray());
    private static readonly Lazy<Brush> KarstMapBackground = new(() =>
    {
        var brush = new ImageBrush(MakeKarstTexture(2,0,0))
        {
            ViewportUnits=BrushMappingMode.Absolute, Viewport=new Rect(0,0,235,184), TileMode=TileMode.FlipXY
        };
        brush.Freeze();
        return brush;
    });

    internal static int KarstWallVariant(int x,int y,bool vertical) =>
        (TileVariation(x+y*131+(vertical?651:13))%13) switch { 0 or 1=>1, 2=>2, _=>0 };

    internal static BitmapSource MakeKarstTexture(int material,int side,int variant)
    {
        bool wall=material==0, floor=material==1, vertical=wall&&(side&1)!=0;
        int w=wall?(vertical?52:168):material==1?112:176, h=wall?(vertical?168:52):w;
        var pixels=new byte[w*h*4];
        int seed=643+material*643+side*7+(wall?0:variant*163);
        for(int y=0;y<h;y++)
            for(int x=0;x<w;x++)
            {
                double u=(x+.5)/w, v=(y+.5)/h;
                double sx=wall?(vertical?y:x):x, sy=wall?(vertical?x:y):y;
                double clouds=MaterialNoise(sx,sy,33,seed)*.50
                    +MaterialNoise(sx,sy,12,seed+43)*.27
                    +MaterialNoise(sx,sy,4,seed+89)*.16
                    +MaterialNoise(sx,sy,1,seed+191)*.07;
                double pore=MaterialNoise(sx,sy,2,seed+107);
                double pit=pore<.18?(pore-.18)*57:0;
                double shift;
                double r,g,b;
                if(wall)
                {
                    double along=vertical?v:u, across=vertical?u:v;
                    double edge=Math.Min(across,1-across);
                    bool lit=across<(side is 0 or 3?.57:.42);
                    double seam=.50+(MaterialNoise(0,sy,16,seed+11)-.5)*.045;
                    double joint=Math.Abs(along-seam);
                    double bedding=MaterialNoise(sx*.64,sy*6,11,seed+621);
                    shift=(clouds-.5)*53+pit+(bedding-.5)*21+(lit?12:-12);
                    shift+=edge<.035 ? -29 : edge<.118 ? (lit?30:-23) : 0;
                    shift+=joint<.007 ? -23 : joint<.019 ? (along<seam?9:-6) : 0;
                    r=175+shift; g=158+shift; b=121+shift;
                    // Damp olive moss on occasional stretches, never at the
                    // ends or along door openings and mitered intersections.
                    double center=variant==1?.34:.67;
                    if(variant>0 && Math.Abs(along-center)<.14)
                    {
                        double reach=.068+MaterialNoise(sx,sy,8,seed+77)*.115;
                        double patch=1-Math.Abs(along-center)/.14;
                        double a=Math.Clamp((reach-edge)*17,0,.68)*patch;
                        r-=55*a; g-=27*a; b-=47*a;
                    }
                }
                else if(floor)
                {
                    // A hairline joint, with the top and left catching light.
                    double bevel=Math.Min(Math.Min(u,1-u),Math.Min(v,1-v));
                    double region=(variant%5-2)*3.1, chalk=(clouds-.48)*43;
                    shift=chalk+region+pit;
                    shift+=bevel<.009 ? -24 : bevel<.021 ? (Math.Min(u,v)<.024?17:-10) : 0;
                    double seam=.29+.35*u+(MaterialNoise(x,0,19,seed+7)-.5)*.083;
                    if(variant%5==1 && Math.Abs(v-seam)<.007 && u>.17 && u<.76) shift-=7;
                    // Mineral shadows spread unevenly in from a damp joint.
                    // Keep the centre of each slab clear; painted square
                    // patches would look like special gameplay tiles.
                    double inward=variant%3==0?u:variant%3==1?1-u:1-v;
                    double run=variant%3==2?u:v;
                    double dampEdge=.127+MaterialNoise(x,y,17,seed+63)*.26;
                    double dampMask=(variant%5 is 1 or 3)
                        ? Math.Clamp((dampEdge-inward)*4.7,0,1)*
                            Math.Clamp((.43-Math.Abs(run-.49))*5,0,1)
                        : 0;
                    double tint=dampMask*(17+clouds*20);
                    r=141+shift-tint; g=132+shift-tint*.10; b=105+shift-tint*.53;
                }
                else
                {
                    double bedding=MaterialNoise(sx*.76,sy*4,24,seed+11);
                    shift=(clouds-.5)*26+(bedding-.5)*7;
                    r=27+shift; g=31+shift; b=26+shift;
                }
                int i=(y*w+x)*4;
                pixels[i]=Byte(b); pixels[i+1]=Byte(g); pixels[i+2]=Byte(r); pixels[i+3]=255;
            }
        var image=BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
        image.Freeze();
        return image;

        static byte Byte(double value) => (byte)Math.Clamp(Math.Round(value),0,255);
    }
}