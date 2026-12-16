#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    internal bool UsesSilverWalls => !DisablePresetRelief && wallPattern == WallPattern.SilverRelief;
    internal bool UsesSilverFloor => !DisablePresetRelief && floorPattern == FloorPattern.SilverEngravedSlabs;

    internal bool UsesQuillWalls => !DisablePresetRelief && wallPattern == WallPattern.QuillStoneRelief;
    internal bool UsesQuillFloor => !DisablePresetRelief && floorPattern == FloorPattern.QuillStoneSlabs;

    internal bool UsesEmbossWalls => !DisablePresetRelief && wallPattern == WallPattern.EmbossedPaper;
    internal bool UsesEmbossFloor => !DisablePresetRelief && floorPattern == FloorPattern.EmbossedPaperGrid;
    internal bool UsesChalkWalls => !DisablePresetRelief && wallPattern == WallPattern.ChiseledLimestone;
    internal bool UsesChalkFloor => !DisablePresetRelief && floorPattern == FloorPattern.FossilLimestone;
    internal bool UsesObsidianWalls => !DisablePresetRelief && wallPattern == WallPattern.Obsidian;
    internal bool UsesSlateFloor => !DisablePresetRelief && floorPattern == FloorPattern.DarkSlate;
    private bool UsesKarstFloor => !DisablePresetRelief && floorPattern == FloorPattern.KarstPaving;
    private enum Illustration { Silver, Quill, Emboss, Chalk, Obsidian, Bronze, Karst }
    private Illustration? WallIllustration => UsesSilverWalls ? Illustration.Silver :
        UsesQuillWalls ? Illustration.Quill : UsesEmbossWalls ? Illustration.Emboss : UsesChalkWalls ? Illustration.Chalk : UsesObsidianWalls ? Illustration.Obsidian : !DisablePresetRelief && wallPattern == WallPattern.ChiseledBronze ? Illustration.Bronze : !DisablePresetRelief && wallPattern == WallPattern.KarstLimestone ? Illustration.Karst : null;
    private Illustration? FloorIllustration => UsesSilverFloor ? Illustration.Silver :
        UsesQuillFloor ? Illustration.Quill : UsesEmbossFloor ? Illustration.Emboss : UsesChalkFloor ? Illustration.Chalk : UsesSlateFloor ? Illustration.Obsidian : !DisablePresetRelief && floorPattern == FloorPattern.BasaltSlabs ? Illustration.Bronze : UsesKarstFloor ? Illustration.Karst : null;

    private static readonly Lazy<Brush> SilverMapBackground = new(() => IllustratedBackground("silver",192,192));
    private static readonly Lazy<Brush> QuillMapBackground = new(() => IllustratedBackground("quill",208,168));
    private static readonly Lazy<Brush> EmbossMapBackground = new(() => IllustratedBackground("emboss",432,146));
    private static readonly Lazy<Brush> ChalkMapBackground = new(() => IllustratedBackground("chalk",248,93));
    private static readonly Lazy<Brush> ObsidianMapBackground = new(() => IllustratedBackground("obsidian",232,101));
    private static Brush IllustratedBackground(string material,int width,int height)
    {
        var brush = new ImageBrush(ReferenceMapAssets.Original(material+"-background"))
        {
            ViewportUnits=BrushMappingMode.Absolute, Viewport=new Rect(0,0,width,height), TileMode=TileMode.FlipXY
        };
        brush.Freeze();
        return brush;
    }

    private static readonly Lazy<BitmapSource[]> SilverSlabs = new(() =>
        Enumerable.Range(0,9).Select(i=>ReferenceMapAssets.Original($"silver-floor{i}")).ToArray());
    private static readonly Lazy<BitmapSource[]> SilverFaces = new(() =>
        new[]{"north","east","south","west"}.Select(n=>ReferenceMapAssets.Original($"silver-{n}")).ToArray());
    private static readonly Lazy<BitmapSource> SilverCorner = new(() => ReferenceMapAssets.Original("silver-cap"));

    private static readonly Lazy<BitmapSource[]> QuillSlabs = new(() =>
        Enumerable.Range(0,9).Select(i=>ReferenceMapAssets.Original($"quill-floor{i}")).ToArray());
    private static readonly Lazy<BitmapSource[]> QuillFaces = new(() =>
        new[]{"north","east","south","west"}.Select(n=>ReferenceMapAssets.Original($"quill-{n}")).ToArray());
    private static readonly Lazy<BitmapSource[,]> QuillJointFaces = new(() => CreateMiterFaces(QuillFaces.Value,.55));

    private static readonly Lazy<BitmapSource[]> EmbossSlabs = new(() =>
        Enumerable.Range(0,9).Select(i=>ReferenceMapAssets.Original($"emboss-floor{i}")).ToArray());
    private static readonly Lazy<BitmapSource[]> EmbossFaces = new(() =>
        new[]{"north","east","south","west"}.Select(n=>ReferenceMapAssets.Original($"emboss-{n}")).ToArray());
    private static readonly Lazy<BitmapSource[]> ChalkFaces = new(() =>
        new[]{"north","east","south","west"}.Select(n=>ReferenceMapAssets.Original($"chalk-{n}")).ToArray());
    private static readonly Lazy<BitmapSource[]> ChalkSlabs = new(() =>
        Enumerable.Range(0,16).Select(i=>ReferenceMapAssets.Original($"chalk-floor{i}")).ToArray());
    private static readonly Lazy<BitmapSource[,]> ChalkJointFaces = new(() => CreateMiterFaces(ChalkFaces.Value,.34));
    private static readonly Lazy<ImageSource[,]> ChalkWallAccents = new(CreateChalkWallAccents);
    private static readonly Lazy<BitmapSource[]> ObsidianFaces = new(() =>
        new[]{"north","east","south","west"}.Select(n=>ReferenceMapAssets.Original($"obsidian-{n}")).ToArray());
    private static readonly Lazy<BitmapSource[]> SlateSlabs = new(() =>
        Enumerable.Range(0,12).Select(i=>ReferenceMapAssets.Original($"obsidian-floor{i}")).ToArray());
    private static readonly Lazy<BitmapSource[,]> ObsidianJointFaces = new(() => CreateMiterFaces(ObsidianFaces.Value,.36));
    private static readonly Lazy<ImageSource[,]> ObsidianWallAccents = new(CreateObsidianWallAccents);

    private void DrawIllustratedFloor(DrawingContext dc,int[] tiles,Illustration material)
    {
        var slabs=material switch { Illustration.Quill=>QuillSlabs.Value, Illustration.Emboss=>EmbossSlabs.Value, Illustration.Chalk=>ChalkSlabs.Value, Illustration.Obsidian=>SlateSlabs.Value, Illustration.Bronze=>BasaltSlabs.Value, Illustration.Karst=>KarstSlabs.Value, _=>SilverSlabs.Value };
        foreach(int block in tiles)
        {
            uint variation=TileVariation(block);
            int i=material==Illustration.Chalk ? (variation%19==0 ? 12+(int)(variation/19%4) : (int)(variation%12))
                : (int)(variation%(uint)slabs.Length);
            dc.DrawImage(slabs[i],Bounds(block));
        }
    }

    private void DrawIllustratedShadows(DrawingContext dc,LevelMap map,int[] tiles,Illustration material)
    {
        dc.PushOpacity(material switch { Illustration.Emboss=>.32, Illustration.Bronze=>.51, Illustration.Karst=>.45, _=>.70 });
        foreach (int block in tiles)
        {
            int mask=ReferenceFloorBoundary(map,block)&15;
            if(mask!=0)
                dc.DrawImage(ReferenceShadowMasks.GetOrAdd(mask,BuildReferenceShadowMask),Bounds(block));
        }
        dc.Pop();
    }

    private HashSet<int> DrawIllustratedWalls(DrawingContext dc,LevelMap map,int[] tiles,Illustration material)
    {
        var covered=new HashSet<int>();
        var physical=new Dictionary<(int x,int y,bool vertical),(int block,int side)>();
        var joints=new Dictionary<(int x,int y),int>();
        foreach(int block in tiles)
            for(int side=0;side<4;side++)
            {
                if(map.Edge(block,side)!=DungeonEdge.Wall)continue;
                covered.Add(block*4+side);
                int x=block%map.Width+(side==1?1:0), y=block/map.Width+(side==2?1:0);
                bool vertical=(side&1)!=0;
                if(!physical.TryAdd((x,y,vertical),(block,side)))continue;
                Joint((x,y),vertical?4:1); // south or east from the near joint
                Joint((x+(vertical?0:1),y+(vertical?1:0)),vertical?8:2);
            }

        double depth=size*(material switch { Illustration.Quill=>.55, Illustration.Emboss=>.39, Illustration.Chalk=>.34, Illustration.Obsidian=>.36, Illustration.Bronze=>BronzeWallDepth, Illustration.Karst=>KarstWallDepth, _=>.46 });
        var art=material switch { Illustration.Quill=>QuillFaces.Value, Illustration.Emboss=>EmbossFaces.Value, Illustration.Chalk=>ChalkFaces.Value, Illustration.Obsidian=>ObsidianFaces.Value, _=>SilverFaces.Value };
        if (material == Illustration.Emboss)
        {
            DrawEmbossWallNetwork(dc, physical, joints, depth, art);
            return covered;
        }

        foreach(var (key,edge) in physical)
        {
            var tile=Bounds(edge.block);
            var (point,vertical)= (edge.side switch { 1=>tile.TopRight,2=>tile.BottomLeft,_=>tile.TopLeft },key.vertical);
            var face=material==Illustration.Chalk
                ? ChalkWallAccents.Value[edge.side,ChalkWallVariant(key.x,key.y,vertical)]
                : material==Illustration.Obsidian
                    ? ObsidianWallAccents.Value[edge.side,ObsidianWallVariant(key.x,key.y,vertical)]
                    : material==Illustration.Bronze ? BronzeWallFaces.Value[edge.side][BronzeWallVariant(key.x,key.y,vertical)]
                    : material==Illustration.Karst ? KarstWallFaces.Value[edge.side][KarstWallVariant(key.x,key.y,vertical)] : (ImageSource)art[edge.side];
            dc.DrawImage(face,vertical
                ? new Rect(point.X-depth/2,point.Y,depth,size)
                : new Rect(point.X,point.Y-depth/2,size,depth));
        }
        if(material is Illustration.Chalk or Illustration.Quill or Illustration.Obsidian or Illustration.Bronze or Illustration.Karst)
        {
            DrawMiteredJoints(dc,physical,joints,depth,
                material switch
                {
                    Illustration.Chalk=>ChalkJointFaces.Value,
                    Illustration.Quill=>QuillJointFaces.Value,
                    Illustration.Bronze=>BronzeJointFaces.Value,
                    Illustration.Karst=>KarstJointFaces.Value,
                    _=>ObsidianJointFaces.Value
                });
            return covered;
        }
        var zero=Bounds(0).TopLeft;
        foreach(var (point,axes) in joints)
        {
            if((axes&3)==0 || (axes&12)==0)continue;
            double x=zero.X+point.x*size, y=zero.Y+point.y*size;
            double cap=depth*1.17;
            dc.DrawImage(SilverCorner.Value,new Rect(x-cap/2,y-cap/2,cap,cap));
        }
        return covered;

        void Joint((int x,int y) point,int axis) => joints[point]=joints.GetValueOrDefault(point)|axis;
    }

    private void DrawEmbossWallNetwork(DrawingContext dc,
        Dictionary<(int x,int y,bool vertical),(int block,int side)> walls,
        Dictionary<(int x,int y),int> joints,double depth,BitmapSource[] art)
    {
        var zero = Bounds(0).TopLeft;
        foreach (var (key, edge) in walls)
            DrawStrip(key,edge.side);

        foreach (var ((x,y),mask) in joints)
        {
            bool east=(mask&1)!=0, west=(mask&2)!=0, south=(mask&4)!=0, north=(mask&8)!=0;
            if (!(east||west) || !(south||north)) continue;
            var center = new Point(zero.X+x*size,zero.Y+y*size);
            var box = new Rect(center.X-depth/2,center.Y-depth/2,depth,depth);
            dc.PushClip(new RectangleGeometry(box));
            // Through-walls form the foundation, but a branch must meet them
            // on a diagonal, not disappear under a rectangular overpass.
            // At a four-way node the four bevels are drawn as separate miters:
            // a common case is two unvisited rooms touching at their corners.
            if (east && west)
            {
                DrawOriginal((x-1,y,false));
                DrawOriginal((x,y,false));
                if (north != south)
                    BlendOppositeFaces((x-1,y,false),(x,y,false),
                        new Rect(box.Left,north?center.Y:box.Top,depth,depth/2));
                if (north) DrawArmTip((x,y-1,true),box.TopLeft,box.TopRight,center);
                if (south) DrawArmTip((x,y,true),box.BottomLeft,box.BottomRight,center);
            }
            else if (south && north)
            {
                DrawOriginal((x,y-1,true));
                DrawOriginal((x,y,true));
                if (west != east)
                    BlendOppositeFaces((x,y-1,true),(x,y,true),
                        new Rect(west?center.X:box.Left,box.Top,depth/2,depth));
                if (west) DrawArmTip((x-1,y,false),box.TopLeft,box.BottomLeft,center);
                if (east) DrawArmTip((x,y,false),box.TopRight,box.BottomRight,center);
            }
            else
            {
                var horizontal=(east?x:x-1,y,false);
                var vertical=(x,south?y:y-1,true);
                // Continue each face with a mirror at the seam. The vertical face
                // is a foundation, so only one diagonal clip needs antialiasing.
                DrawExtended(vertical,south);
                var miter = new StreamGeometry();
                using (var path = miter.Open())
                {
                    path.BeginFigure(east?(south?box.TopLeft:box.BottomLeft):(south?box.TopRight:box.BottomRight),true,true);
                    path.LineTo(east?(south?box.TopRight:box.BottomRight):(south?box.TopLeft:box.BottomLeft),true,false);
                    path.LineTo(east?(south?box.BottomRight:box.TopRight):(south?box.BottomLeft:box.TopLeft),true,false);
                }
                miter.Freeze();
                dc.PushClip(miter);
                DrawExtended(horizontal,east);
                dc.Pop();
            }
            dc.Pop();
        }

        void DrawOriginal((int x,int y,bool vertical) key) => DrawStrip(key,walls[key].side);

        void BlendOppositeFaces((int x,int y,bool vertical) before,
            (int x,int y,bool vertical) after,Rect exposed)
        {
            // At a tee the side facing the corridor can flip across the node.
            // Keep the branch-side miters. On the side without a branch, blend
            // the two faces so the emboss and hatching do not end at a hard line.
            if (walls[before].side == walls[after].side) return;
            var fade = new LinearGradientBrush
            {
                MappingMode = BrushMappingMode.Absolute,
                StartPoint = exposed.TopLeft,
                EndPoint = after.vertical ? exposed.BottomLeft : exposed.TopRight,
                GradientStops = [new(Colors.Transparent,0), new(Colors.Transparent,.10),
                    new(Color.FromArgb(128,0,0,0),.5), new(Colors.Black,.90), new(Colors.Black,1)]
            };
            fade.Freeze();
            dc.PushClip(new RectangleGeometry(exposed));
            DrawExtended(before,false);
            dc.PushOpacityMask(fade);
            DrawExtended(after,true);
            dc.Pop();
            dc.Pop();
        }

        void DrawArmTip((int x,int y,bool vertical) key,Point a,Point b,Point tip)
        {
            var wedge = new StreamGeometry();
            using (var path = wedge.Open())
            {
                path.BeginFigure(a,true,true);
                path.LineTo(b,true,false);
                path.LineTo(tip,true,false);
            }
            wedge.Freeze();
            dc.PushClip(wedge);
            DrawOriginal(key);
            dc.Pop();
        }

        void DrawExtended((int x,int y,bool vertical) key,bool nearEnd)
        {
            int face = walls[key].side, step = nearEnd ? -1 : 1;
            DrawStrip(key,face);
            DrawStrip((key.x+(key.vertical?0:step),key.y+(key.vertical?step:0),key.vertical),face);
        }

        void DrawStrip((int x,int y,bool vertical) key,int face)
        {
            double x=zero.X+key.x*size, y=zero.Y+key.y*size;
            var rect=key.vertical ? new Rect(x-depth/2,y,depth,size) : new Rect(x,y-depth/2,size,depth);
            // Alternating the longitudinal direction matches like strip ends on
            // straight walls, with the same phase at any zoom or viewport.
            bool flip=((key.vertical ? key.y : key.x)&1)!=0;
            if (flip)
                dc.PushTransform(key.vertical
                    ? new ScaleTransform(1,-1,x,y+size/2)
                    : new ScaleTransform(-1,1,x+size/2,y));
            dc.DrawImage(art[face],rect);
            if (flip) dc.Pop();
        }
    }

    // Each accent belongs to an edge, not to the render pass or the room.
    // Leave the first and last 20% clean so every miter uses its own original face.
    internal static int ChalkWallVariant(int x,int y,bool vertical) =>
        (TileVariation(x+y*131+(vertical?1007:23))%19) switch
        {
            0 or 1 or 2=>1, 3 or 4=>2, 5=>3, 6=>4, _=>0
        };

    private static ImageSource[,] CreateChalkWallAccents()
    {
        var images=new ImageSource[4,5];
        var dark=Ink(90,83,73);
        var pale=Ink(237,230,215);
        var accent=Ink(141,119,84);
        var shades=new Brush[] {Ink(120,116,111),Ink(209,197,173)};
        for(int side=0;side<4;side++)
        {
            var strip=ChalkFaces.Value[side];
            images[side,0]=strip;
            bool vertical=(side&1)!=0;
            for(int kind=1;kind<=4;kind++)
            {
                var image=new DrawingGroup();
                using(var dc=image.Open())
                {
                    dc.DrawImage(strip,new Rect(0,0,100,100));
                    if(vertical)dc.PushTransform(new MatrixTransform(0,1,1,0,0,0));
                    if(kind<=2)
                    {
                        var wash=new LinearGradientBrush
                        {
                            StartPoint=new Point(0,.5),EndPoint=new Point(1,.5),
                            GradientStops=[new(Colors.Transparent,0),
                                new(((SolidColorBrush)shades[kind-1]).Color,.5),new(Colors.Transparent,1)]
                        };
                        dc.PushOpacity(.20);
                        dc.DrawRoundedRectangle(wash,null,new Rect(20,18,60,62),5,7);
                        dc.Pop();
                    }
                    else if(kind==3)
                    {
                        // Shallow parallel tool marks cut into the lit face.
                        dc.PushOpacity(.46);
                        for(int mark=0;mark<3;mark++)
                        {
                            double x=39+mark*8,y=62-mark*5;
                            dc.DrawLine(Stroke(dark,2.4),new Point(x,y),new Point(x+10,y-19));
                            dc.DrawLine(Stroke(pale,1.3),new Point(x+1.6,y+1),new Point(x+11.6,y-18));
                        }
                        dc.Pop();
                    }
                    else
                    {
                        // Rare warm mineral inclusions; no added fixtures or glyphs.
                        dc.PushOpacity(.59);
                        dc.DrawEllipse(accent,null,new Point(54,47),6,9);
                        dc.DrawEllipse(accent,null,new Point(64,57),3.7,5);
                        dc.DrawEllipse(pale,null,new Point(50,43),2,3);
                        dc.Pop();
                    }
                    if(vertical)dc.Pop();
                }
                image.Freeze();
                var result=new DrawingImage(image);
                result.Freeze();
                images[side,kind]=result;
            }
        }
        return images;
    }
    private static int ObsidianWallVariant(int x,int y,bool vertical) =>
        (TileVariation(x+y*131+(vertical?731:293))%37) switch { 0 or 1=>1, 2=>2, _=>0 };

    private static ImageSource[,] CreateObsidianWallAccents()
    {
        var images=new ImageSource[4,3];
        var vein=ReferenceMapAssets.Original("obsidian-vein");
        var copper=ReferenceMapAssets.Original("obsidian-copper");
        var rotVein=new TransformedBitmap(vein,new RotateTransform(90));
        var rotCopper=new TransformedBitmap(copper,new RotateTransform(90));
        rotVein.Freeze();rotCopper.Freeze();
        for(int side=0;side<4;side++)
        {
            var strip=ObsidianFaces.Value[side];
            images[side,0]=strip;
            bool vertical=(side&1)!=0;
            for(int kind=1;kind<=2;kind++)
            {
                var image=new DrawingGroup();
                using(var dc=image.Open())
                {
                    dc.DrawImage(strip,new Rect(0,0,100,100));
                    var mask=new LinearGradientBrush
                    {
                        StartPoint=new Point(0,0),EndPoint=vertical?new Point(0,1):new Point(1,0),
                        GradientStops=[new(Colors.Transparent,0),new(Colors.White,.30),
                            new(Colors.White,.70),new(Colors.Transparent,1)]
                    };
                    dc.PushOpacityMask(mask);
                    dc.DrawImage(kind==1?(vertical?rotVein:vein):(vertical?copper:rotCopper),
                        vertical?new Rect(0,17,100,66):new Rect(17,0,66,100));
                    dc.Pop();
                }
                image.Freeze();
                var result=new DrawingImage(image);
                result.Freeze();
                images[side,kind]=result;
            }
        }
        return images;
    }
    // Sample the ends of the actual wall strips. The cap from the reference
    // picture contains a fixed black corner and a fixed direction of hatching;
    // rotating it cannot match both facing strips at every bend.
    private static BitmapSource[,] CreateMiterFaces(BitmapSource[] strips,double depthRatio)
    {
        var result=new BitmapSource[4,2];
        for(int side=0;side<4;side++)
        {
            var strip=strips[side];
            bool vertical=(side&1)!=0;
            int length=vertical?strip.PixelHeight:strip.PixelWidth;
            int span=Math.Clamp((int)(length*depthRatio),1,length);
            for(int end=0;end<2;end++)
            {
                int start=end==0?0:length-span;
                var area=vertical?new Int32Rect(0,start,strip.PixelWidth,span)
                    :new Int32Rect(start,0,span,strip.PixelHeight);
                var crop=new CroppedBitmap(strip,area);
                var flipped=new TransformedBitmap(crop,new ScaleTransform(vertical?1:-1,vertical?-1:1));
                flipped.Freeze();
                result[side,end]=flipped;
            }
        }
        return result;
    }

    private void DrawMiteredJoints(DrawingContext dc,
        Dictionary<(int x,int y,bool vertical),(int block,int side)> walls,
        Dictionary<(int x,int y),int> joints,double depth,BitmapSource[,] art)
    {
        var zero=Bounds(0).TopLeft;
        foreach(var ((x,y),axes) in joints)
        {
            bool east=(axes&1)!=0, west=(axes&2)!=0, south=(axes&4)!=0, north=(axes&8)!=0;
            if(!(east||west) || !(south||north)) continue;
            Point center=new(zero.X+x*size,zero.Y+y*size);
            var box=new Rect(center.X-depth/2,center.Y-depth/2,depth,depth);

            if(east && west)
            {
                DrawHalf(walls[(x-1,y,false)].side,1,new Rect(box.X,box.Y,depth/2,depth));
                DrawHalf(walls[(x,y,false)].side,0,new Rect(center.X,box.Y,depth/2,depth));
            }
            else if(south && north)
            {
                DrawHalf(walls[(x,y-1,true)].side,1,new Rect(box.X,box.Y,depth,depth/2));
                DrawHalf(walls[(x,y,true)].side,0,new Rect(box.X,center.Y,depth,depth/2));
            }
            else
            {
                int hSide=walls[(east?x:x-1,y,false)].side;
                int vSide=walls[(x,south?y:y-1,true)].side;
                // Draw a full foundation, then clip just the upper face to the
                // miter. Separate triangle clips leave a dark AA crack.
                dc.DrawImage(art[vSide,south?0:1],box);
                var p0=east?(south?box.TopLeft:box.BottomLeft):(south?box.TopRight:box.BottomRight);
                var p1=east?(south?box.TopRight:box.BottomRight):(south?box.TopLeft:box.BottomLeft);
                var p2=east?(south?box.BottomRight:box.TopRight):(south?box.BottomLeft:box.TopLeft);
                var miter=new StreamGeometry();
                using(var ctx=miter.Open())
                {
                    ctx.BeginFigure(p0,true,true);
                    ctx.LineTo(p1,true,false);
                    ctx.LineTo(p2,true,false);
                }
                miter.Freeze();
                dc.PushClip(miter);
                dc.DrawImage(art[hSide,east?0:1],box);
                dc.Pop();
            }

            void DrawHalf(int side,int end,Rect clip)
            {
                dc.PushClip(new RectangleGeometry(clip));
                dc.DrawImage(art[side,end],box);
                dc.Pop();
            }
        }
    }
}
