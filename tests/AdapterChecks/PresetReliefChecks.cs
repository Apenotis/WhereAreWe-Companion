#nullable enable
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class PresetReliefChecks
{
    internal static void Run(string directory)
    {
        Exception? error=null;
        var thread = new Thread(() =>
        {
            try
            {
                Directory.CreateDirectory(directory);
                VerifyEmbossJunctions();
                var window = new MainWindow(Path.Combine(Path.GetTempPath(),"SandstonePreset-"+Guid.NewGuid(),"preferences.json"));
                try
                {
                    var palette=(System.Windows.Controls.ComboBox)window.FindName("PalettePicker");
                    var walls=(System.Windows.Controls.ComboBox)window.FindName("WallPatternPicker");
                    var floors=(System.Windows.Controls.ComboBox)window.FindName("FloorPatternPicker");
                    var overview=(MapCanvas)window.FindName("Overview");
                    void Click(string name) =>
                        ((System.Windows.Controls.Button)window.FindName(name)).RaiseEvent(
                            new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                    void AssertPair()
                    {
                        if(walls.SelectedIndex!=(int)WallPattern.SandstoneRelief ||
                            floors.SelectedIndex!=(int)FloorPattern.SandstoneSlabs ||
                            !overview.UsesSandstoneWalls || !overview.UsesSandstoneFloor)
                            throw new InvalidOperationException("Sandstone must select both named surfaces.");
                    }
                    palette.SelectedIndex=4;
                    AssertPair();
                    walls.SelectedIndex=(int)WallPattern.Line;
                    floors.SelectedIndex=(int)FloorPattern.Grid;
                    Click("SavePresetButton");
                    palette.SelectedIndex=3;
                    palette.SelectedIndex=4;
                    AssertPair();
                    Click("LoadPersonalPresetButton");
                    if(walls.SelectedIndex!=(int)WallPattern.Line || floors.SelectedIndex!=(int)FloorPattern.Grid ||
                        overview.UsesSandstoneWalls || overview.UsesSandstoneFloor)
                        throw new InvalidOperationException("Selecting stock sandstone must not erase the personal variant.");
                    walls.SelectedIndex=walls.Items.Count-1;
                    if(walls.SelectedIndex!=(int)WallPattern.SandstoneRelief || floors.SelectedIndex!=(int)FloorPattern.Grid)
                        throw new InvalidOperationException("The preset wall selector must restore only the sandstone wall.");
                    Click("ApplyDefaultPresetButton");
                    AssertPair();
                    palette.SelectedIndex=5;
                    if(!overview.UsesSilverWalls || !overview.UsesSilverFloor ||
                       walls.SelectedIndex!=(int)WallPattern.SilverRelief ||
                       floors.SelectedIndex!=(int)FloorPattern.SilverEngravedSlabs)
                        throw new InvalidOperationException("The new Silver relief preset must load both matching parts.");
                    floors.SelectedIndex=(int)FloorPattern.Grid;
                    if(!overview.UsesSilverWalls || overview.UsesSilverFloor)
                        throw new InvalidOperationException("Changing the silver floor must not change its walls.");
                    floors.SelectedIndex=(int)FloorPattern.SilverEngravedSlabs;
                    walls.SelectedIndex=(int)WallPattern.Line;
                    if(overview.UsesSilverWalls || !overview.UsesSilverFloor)
                        throw new InvalidOperationException("Changing the silver walls must not change its floor.");
                    palette.SelectedIndex=2;
                    if(overview.UsesSilverWalls || overview.UsesSilverFloor)
                        throw new InvalidOperationException("The existing Silver engraving preset must retain its classic surfaces.");
                    floors.SelectedIndex=(int)FloorPattern.SilverEngravedSlabs;
                    Click("SavePresetButton");
                    palette.IsDropDownOpen=true;
                    ((System.Windows.Controls.ComboBoxItem)palette.SelectedItem).RaiseEvent(
                        new System.Windows.Input.MouseButtonEventArgs(System.Windows.Input.Mouse.PrimaryDevice,0,System.Windows.Input.MouseButton.Left)
                        { RoutedEvent=UIElement.PreviewMouseLeftButtonUpEvent });
                    palette.IsDropDownOpen=false;
                    if(overview.UsesSilverFloor || floors.SelectedIndex!=(int)FloorPattern.Grid)
                        throw new InvalidOperationException("Confirming the same preset must restore its stock floor.");
                    Click("LoadPersonalPresetButton");
                    if(!overview.UsesSilverFloor)
                        throw new InvalidOperationException("Reapplying a preset must preserve its personal variant.");
                    palette.SelectedIndex=5;
                    floors.SelectedIndex=(int)FloorPattern.Grid;
                    Click("SavePresetButton");
                    palette.SelectedIndex=2;
                    palette.SelectedIndex=5;
                    if(!overview.UsesSilverWalls || !overview.UsesSilverFloor)
                        throw new InvalidOperationException("A saved personal variant must not override the built-in Silver relief on selection.");
                    palette.SelectedIndex=6;
                    if(!overview.UsesQuillWalls || !overview.UsesQuillFloor)
                        throw new InvalidOperationException("Federstein must load its own walls and floor together.");
                    floors.SelectedIndex=(int)FloorPattern.EmbossedPaperGrid;
                    if(!overview.UsesQuillWalls || !overview.UsesEmbossFloor || overview.UsesQuillFloor)
                        throw new InvalidOperationException("The new walls and floor must be individually selectable.");
                    palette.SelectedIndex=7;
                    if(!overview.UsesEmbossWalls || !overview.UsesEmbossFloor || overview.UsesQuillWalls)
                        throw new InvalidOperationException("Embossed parchment must load as its own style.");
                    palette.SelectedIndex=8;
                    if(!overview.UsesChalkWalls || !overview.UsesChalkFloor || overview.DungeonSpritePreset!=11 ||
                        walls.SelectedIndex!=(int)WallPattern.ChiseledLimestone || floors.SelectedIndex!=(int)FloorPattern.FossilLimestone)
                        throw new InvalidOperationException("Chiseled limestone must be a separate preset with matching icons, walls and floor.");
                    palette.SelectedIndex=3;
                    if(overview.UsesChalkWalls || overview.UsesChalkFloor || overview.DungeonSpritePreset!=5 ||
                        floors.SelectedIndex!=(int)FloorPattern.Limestone)
                        throw new InvalidOperationException("Classic limestone must not acquire the new art.");
                    palette.SelectedIndex=9;
                    if(!overview.UsesObsidianWalls || !overview.UsesSlateFloor || overview.DungeonSpritePreset!=12 ||
                        walls.SelectedIndex!=(int)WallPattern.Obsidian || floors.SelectedIndex!=(int)FloorPattern.DarkSlate)
                        throw new InvalidOperationException("Obsidian must load its own walls, slate and matching icons together.");
                    palette.SelectedIndex=0;
                    if(overview.UsesObsidianWalls || overview.UsesSlateFloor || overview.DungeonSpritePreset!=0)
                        throw new InvalidOperationException("Classic Dark must remain separate from Obsidian.");


                }
                finally { window.Close(); }

                // Upper and left wall at the same corridor bend must not
                // compose into a darker square. A corridor end also matches
                // the body of the shadow exactly where the two meet.
                double north=MapCanvas.ReferenceShadowOpacity(1,.30,.30);
                double west=MapCanvas.ReferenceShadowOpacity(8,.30,.30);
                double corner=MapCanvas.ReferenceShadowOpacity(9,.30,.30);
                double tailJoin=MapCanvas.ReferenceShadowOpacity(1<<4,0,.30);
                if(north<=0 || west<=0 || corner!=Math.Max(north,west) || tailJoin!=north ||
                    MapCanvas.ReferenceShadowOpacity(1<<4,.7,.30)!=0)
                    throw new InvalidOperationException("The sandstone turn must not stack shadows or cut off the passage fade.");
                var seam = new LevelMap { Level=5 };
                const int center=12*32+12;
                seam.Tiles.UnionWith([center,center-1,center-32,center+1]);
                seam.SavedEdges[center*4+2]=DungeonEdge.Wall;
                seam.SavedEdges[center*4+1]=DungeonEdge.DoorOpen;
                if((MapCanvas.ReferenceFloorBoundary(seam,center)&(4|16))!=(4|16) ||
                    (MapCanvas.ReferenceFloorBoundary(seam,center)&2)!=0)
                    throw new InvalidOperationException("The sandstone floor must tuck under stone, not across the open door.");
                var independent = new MapCanvas { Theme=6 };
                independent.SetFloorPattern(FloorPattern.Slabs);
                if(!independent.UsesSandstoneWalls || independent.UsesSandstoneFloor)
                    throw new InvalidOperationException("The selected non-sandstone floor must not change the preset relief.");
                independent.SetFloorPattern(FloorPattern.SandstoneSlabs);
                independent.SetWallPattern(WallPattern.Line,useOverride:true);
                if(independent.UsesSandstoneWalls || !independent.UsesSandstoneFloor)
                    throw new InvalidOperationException("The custom wall line must not change the sandstone slabs.");
                independent.Theme=1;
                independent.SetWallPattern(WallPattern.SandstoneRelief,useOverride:true);
                independent.SetFloorPattern(FloorPattern.Grid);
                if(!independent.UsesSandstoneWalls || independent.UsesSandstoneFloor)
                    throw new InvalidOperationException("The optional sandstone wall style must work on its own.");
                var named = new LevelMap { Level=1 }.WithPersonalNotes(LandsOfLoreSave.Profile);
                named.Geometry=new DungeonGeometry(new byte[DungeonGeometry.BlockDataSize],new byte[DungeonGeometry.WallFlagCount])
                { LorePlaces=[new(10,11,LandsOfLorePlaceKind.Person,"Gerons Amtsstube","Geron's Office"),new(13,14,LandsOfLorePlaceKind.Merchant,"Victors Waffen","Victor's Arms")] };
                var legendCanvas=new MapCanvas { Map=named, EnglishUi=false };
                var namedLegend=new System.Windows.Controls.WrapPanel();
                if (MapCanvas.ObservedSymbols(named)!=0 || legendCanvas.VisibleLorePlaces().Length!=0)
                    throw new InvalidOperationException("Unexplored NPC room leaked to legend.");
                named.Tiles.Add(10);
                legendCanvas.PopulateLegend(namedLegend,MapCanvas.ObservedSymbols(named));
                string Label() => ((System.Windows.Controls.TextBlock)((System.Windows.Controls.StackPanel)namedLegend.Children[0]).Children[1]).Text;
                if(namedLegend.Children.Count!=1 || Label()!="Gerons Amtsstube")
                    throw new InvalidOperationException("Discovered NPC name missing from German legend.");
                namedLegend.Children.Clear();legendCanvas.EnglishUi=true;
                legendCanvas.PopulateLegend(namedLegend,MapCanvas.ObservedSymbols(named));
                if(namedLegend.Children.Count!=1 || Label()!="Geron's Office")
                    throw new InvalidOperationException("Discovered NPC name missing from English legend.");
                ulong npcOnly=MapCanvas.ObservedSymbols(named);
                named.Tiles.Add(13);
                namedLegend.Children.Clear();
                ulong withMerchant=MapCanvas.ObservedSymbols(named);
                legendCanvas.PopulateLegend(namedLegend,withMerchant & ~npcOnly);
                if(namedLegend.Children.Count!=1 || Label()!="Victor's Arms")
                    throw new InvalidOperationException("The discovered merchant requires its own legend icon and name.");
                var map = Layout();
                Capture(map,7,true,Path.Combine(directory,"Silbergravur-Relief.png"),new Size(1440,1010),false,fog:false);
                Capture(ReferenceGalleryMap(),7,true,Path.Combine(directory,"Silbergravur-Relief-Korridore.png"),new Size(1440,900),false,fog:false);
                Capture(ReferenceGalleryMap(),8,true,Path.Combine(directory,"Federstein.png"),new Size(1440,900),false,fog:false);
                Capture(ReferenceGalleryMap(),9,true,Path.Combine(directory,"Pergament-Praegung.png"),new Size(1440,900),false,fog:false);
                Capture(EmbossCheckerboard(),9,true,Path.Combine(directory,"Pergament-Eckkontakte.png"),new Size(1120,760),false,fog:false);
                Capture(EmbossTwinTees(),9,true,Path.Combine(directory,"Pergament-Wandnische.png"),new Size(880,620),false,fog:false);
                var sameMap=ReferenceGalleryMap().WithPersonalNotes(LandsOfLoreSave.Profile);
                sameMap.SavedWalls[(8*32+16)*4+2]=DungeonWallFeature.DoorButton;
                Capture(sameMap,5,true,Path.Combine(directory,"Kalkstein-Klassisch.png"),new Size(1440,900),false,fog:true);
                Capture(sameMap,11,true,Path.Combine(directory,"Kalkstein-Meisselrelief.png"),new Size(1440,900),false,fog:true);
                Capture(sameMap,12,true,Path.Combine(directory,"Obsidian.png"),new Size(1440,900),false,fog:false);
                const int doorBlock=14*32+16;
                var controls=new MapCanvas { Map=map };
                var controlLegend=new System.Windows.Controls.WrapPanel();
                foreach(bool en in new[]{false,true})
                {
                    controls.EnglishUi=en;
                    controlLegend.Children.Clear();
                    controls.PopulateLegend(controlLegend,MapCanvas.ObservedSymbols(map));
                    var labels=controlLegend.Children.OfType<System.Windows.Controls.StackPanel>()
                        .Select(p=>((System.Windows.Controls.TextBlock)p.Children[1]).Text).ToArray();
                    if(!labels.Contains(en?"Wall button":"Wandknopf") || !labels.Contains(en?"Door with button":"Tür mit Knopf"))
                        throw new InvalidOperationException("The Lore wall button and door-mounted control must have independent labels.");
                }
                if (!MapCanvas.UsesLoreJambControl(map,DungeonEdge.Door,DungeonWallFeature.DoorButton,true) ||
                    !MapCanvas.UsesLoreJambControl(map,DungeonEdge.DoorOpen,DungeonWallFeature.DoorButton,true) ||
                    MapCanvas.UsesLoreJambControl(map,DungeonEdge.Wall,DungeonWallFeature.DoorButton,true) ||
                    MapCanvas.UsesLoreJambControl(map,DungeonEdge.Door,DungeonWallFeature.DoorButton,false) ||
                    MapCanvas.UsesLoreJambControl(new LevelMap(),DungeonEdge.Door,DungeonWallFeature.DoorButton,true))
                    throw new InvalidOperationException("The Lore jamb must only consume its own door control.");
                if(MapCanvas.LorePlaceSymbolExtent(80,1,true)<=MapCanvas.LorePlaceSymbolExtent(80,1,false) ||
                    MapCanvas.LorePlaceSymbolExtent(80,4,true)>=80)
                    throw new InvalidOperationException("Sandstone places must grow with a zoomed tile without leaking onto adjacent tiles.");
                var jamb=MapCanvas.DoorJambControlCenter(new Point(0,0),new Point(30,0),8,2);
                var opposite=MapCanvas.DoorJambControlCenter(new Point(30,0),new Point(0,0),8,2);
                if(jamb!=opposite || jamb.X<=25 || jamb.X>=30)
                    throw new InvalidOperationException("Duplicate/mirrored faces must keep the same frame-relative placement.");
                foreach (int theme in new int[]{0,1,3,6,5})
                {
                    var baseline=Capture(map,theme,false,null,new Size(1440,900),false);
                    var after=Capture(map,theme,true,Path.Combine(directory,$"preset-{theme}.png"),new Size(1440,900),false);
                    if (baseline.Hash==after.Hash != (theme==5))
                        throw new InvalidOperationException($"Unexpected preset change for theme {theme}.");
                    if (theme==0)
                    {
                        var oldDoor=Capture(map,theme,true,Path.Combine(directory,"lore-classic-button.png"),new Size(1440,900),false,jamb:false);
                        if(oldDoor.Hash==after.Hash || map.Wall(doorBlock,1)!=DungeonWallFeature.DoorButton)
                            throw new InvalidOperationException("The original Lore button style must still be usable.");
                    }
                    if(theme!=5)
                    {
                        var old4k=Capture(map,theme,false,null,new Size(3840,2160),true);
                        var new4k=Capture(map,theme,true,null,new Size(3840,2160),true);
                        Console.WriteLine($"Theme {theme}: {map.Tiles.Count} tiles at 4K. Median wheel redraw {old4k.Median:F1} → {new4k.Median:F1} ms.");
                    }
                }
                foreach(int h in new[]{-1,1})
                    foreach(int v in new[]{-1,1})
                    {
                        var jointCenter=new Point(20,30);
                        var cut=MapCanvas.SandstoneOverlap(jointCenter,h,v,8);
                        if(cut.Length!=3 || cut[0]!=jointCenter || cut[1]!=jointCenter+new Vector(h*8,0) ||
                           cut[2]!=jointCenter+new Vector(h*8,v*8))
                            throw new InvalidOperationException("Sandstone join must only trim the actual overlapping quadrant.");
                    }
                Capture(ReferenceGalleryMap(),6,true,Path.Combine(directory,"Sandsteingewoelbe.png"),new Size(1280,900),false,fog:false);
                CaptureSymbolAtlas(Path.Combine(directory,"Symbolwerkstatt.png"));
                Console.WriteLine("PASS sandstone source artwork, unchanged limestone surfaces, Lore jamb and standalone controls.");
            }
            catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Preset relief check failed.",error);
    }

    private static void CaptureSymbolAtlas(string output)
    {
        (string Key,string Name)[] glyphs =
        [
            ("door","Tür"),("door-open","Tür offen"),("button","Wandknopf"),
            ("lever","Hebel"),("switch","Wandschalter"),("keyhole","Schlüsselloch"),
            ("niche","Nische"),("inscription","Inschrift"),("grate","Rost"),
            ("stoneportal","Portal"),("stairs-up","Treppe auf"),("stairs-down","Treppe ab"),
            ("plate","Druckplatte"),("pit","Fallgrube"),("teleporter","Teleporter"),
            ("forcewall","Kraftwand"),("chest","Truhe"),("crystal","Kristall"),
            ("lore-person","NPC-Raum"),("lore-fountain","Brunnen"),("lore-merchant","Händler")
        ];
        const int W=1200,H=710;
        var drawing=new DrawingVisual();
        var culture=System.Globalization.CultureInfo.GetCultureInfo("de-DE");
        Brush B(byte r, byte g, byte b)=>new SolidColorBrush(Color.FromRgb(r,g,b));
        using(var dc=drawing.RenderOpen())
        {
            var title = B(225,234,231); var secondary = B(167,192,201);
            void Label(string value,double x,double y,double size,Brush ink)
            {
                var layout=new FormattedText(value,culture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),size,ink,1);
                dc.DrawText(layout,new Point(x,y));
            }
            dc.DrawRectangle(B(16,25,31),null,new Rect(0,0,W,H));
            Label("Symbolwerkstatt · neue Kartenzeichen",36,25,30,title);
            Label("Pro Zeichen von links: Dunkel · Pergament · Silbergravur · Sandsteingewölbe.",36,66,16,secondary);
            int i=0;
            foreach(var (key,name) in glyphs)
            {
                double x=36+i%5*226,y=111+i/5*116;
                dc.DrawRoundedRectangle(B(29,43,51),new Pen(B(70,91,97),1),new Rect(x,y,214,105),6,6);
                Label(name,x+11,y+72,15,title);
                int col=0;
                foreach(int theme in new int[]{0,1,3,6})
                {
                    var icon=DungeonSprites.Object(key,theme);
                    dc.DrawImage(icon,new Rect(x+9+col*50,y+16,42,42));
                    col++;
                }
                i++;
            }
            double baseline=600;
            Label("Werkzeugleiste",36,baseline,18,secondary);
            string[] tools=["Notiz","Hinweis","Schlüssel","Offen","Erledigt","Blockiert","Unklar","Wichtig"];
            for(int j=0;j<tools.Length;j++)
            {
                double x=36+141*j;
                dc.DrawImage(DungeonSprites.Tool(j,0),new Rect(x+5,baseline+30,30,30));
                Label(tools[j],x+40,baseline+34,14,title);
            }
        }
        var image=new RenderTargetBitmap(W,H,96,96,PixelFormats.Pbgra32);
        image.Render(drawing);
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
        using var stream=File.Create(output);encoder.Save(stream);
    }
    private static LevelMap Layout()
    {
        var m = new LevelMap { Level=5 }.WithPersonalNotes(LandsOfLoreSave.Profile);
        for(int y=1;y<31;y++)
        for(int x=1;x<31;x++)
            if((x%10 is >0 and <8 && y%10 is >0 and <8) || x%10==4 || y%10==3)
                m.Tiles.Add(y*32+x);
        int[] step=[-32,1,32,-1];
        foreach(int tile in m.Tiles)
        for(int side=0;side<4;side++)
            if(!m.Tiles.Contains(tile+step[side]))m.SavedEdges[tile*4+side]=DungeonEdge.Wall;
        var a=14*32+16;
        var b=a+1;
        m.SavedEdges[a*4+1]=m.SavedEdges[b*4+3]=DungeonEdge.Door;
        m.SavedWalls[a*4+1]=m.SavedWalls[b*4+3]=DungeonWallFeature.DoorButton;
        m.SavedWalls[(11*32+16)*4]=DungeonWallFeature.WallButton;
        m.SavedWalls[(16*32+15)*4]=DungeonWallFeature.Chest;
        m.SavedWalls[(13*32+7)*4+1]=DungeonWallFeature.LeverOn;
        m.SavedFloors[12*32+13]=DungeonTileFeature.StairsDown;
        m.SavedFloors[16*32+24]=DungeonTileFeature.StairsUp;
        m.SavedFloors[16*32+14]=DungeonTileFeature.Pit;
        m.SavedFloors[12*32+14]=DungeonTileFeature.PressurePlate;
        m.SavedFloors[13*32+24]=DungeonTileFeature.Teleporter;
        return m;
    }

    // Irregular rooms and single-cell hallways, without fog, so that the
    // extracted artwork can be judged against the design concept.
    private static LevelMap ReferenceGalleryMap()
    {
        var map=new LevelMap { Level=5 };
        void Room(int x,int y,int w,int h)
        {
            for(int j=y;j<y+h;j++)
            for(int i=x;i<x+w;i++)
                map.Tiles.Add(j*32+i);
        }
        Room(3,3,7,5); Room(4,2,2,1); Room(9,5,8,1); Room(16,3,6,6); Room(15,4,1,3);
        Room(6,7,1,7); Room(3,11,4,3); Room(3,14,1,4); Room(3,17,7,1); Room(9,12,1,6);
        Room(9,12,6,1); Room(13,10,3,5); Room(16,7,1,6); Room(15,12,10,1); Room(16,13,1,1);
        Room(22,10,3,4); Room(24,7,1,5); Room(25,7,4,3); Room(14,14,1,5);
        Room(11,18,8,4); Room(18,20,7,1); Room(24,17,4,5); Room(26,12,1,6);
        int[] step=[-32,1,32,-1];
        foreach(int tile in map.Tiles)
        for(int side=0;side<4;side++)
            if(!map.Tiles.Contains(tile+step[side]))map.SavedEdges[tile*4+side]=DungeonEdge.Wall;
        var a=8*32+16;
        var b=a+32;
        map.SavedEdges[a*4+2]=map.SavedEdges[b*4]=DungeonEdge.Door;
        a=17*32+14;b=a+32;
        map.SavedEdges[a*4+2]=map.SavedEdges[b*4]=DungeonEdge.Door;
        map.SavedWalls[(20*32+15)*4]=DungeonWallFeature.Chest;
        map.SavedFloors[16*32+3]=DungeonTileFeature.StairsDown;
        map.SavedFloors[18*32+26]=DungeonTileFeature.StairsUp;
        return map;
    }
    // The reported map has uncharted corners touching diagonally, with
    // adjacent strips switching which side faces the playable corridor.
    private static LevelMap EmbossCheckerboard()
    {
        string[] layout =
        [
            "..........",
            ".##..####.",
            "...#.#.#..",
            "......#...",
            ".#...##.#.",
            "#.#...#..#",
            ".........."
        ];
        var map=new LevelMap { Level=1 };
        for(int y=0;y<layout.Length;y++)
        for(int x=0;x<layout[y].Length;x++)
            if(layout[y][x]=='.')map.Tiles.Add((y+1)*32+x+1);
        int[] step=[-32,1,32,-1];
        foreach(int tile in map.Tiles)
        for(int side=0;side<4;side++)
            if(!map.Tiles.Contains(tile+step[side]))map.SavedEdges[tile*4+side]=DungeonEdge.Wall;
        return map;
    }

    private static LevelMap EmbossTwinTees()
    {
        var map=new LevelMap { Level=1 };
        string[] layout=[".....","..#..","##.##","....."];
        for(int y=0;y<layout.Length;y++)
        for(int x=0;x<layout[y].Length;x++)
            if(layout[y][x]=='.')map.Tiles.Add((y+1)*32+x+1);
        int[] step=[-32,1,32,-1];
        foreach(int tile in map.Tiles)
        for(int side=0;side<4;side++)
            if(!map.Tiles.Contains(tile+step[side]))map.SavedEdges[tile*4+side]=DungeonEdge.Wall;
        // The narrow opening on the report has perpendicular branches on
        // either side but no edge across the mouth. Keep it open.
        map.SavedEdges.Remove((3*32+3)*4);
        return map;
    }

    private static void VerifyEmbossJunctions()
    {
        const int width=460,height=360;
        const BindingFlags hidden=BindingFlags.Instance|BindingFlags.NonPublic;
        var level=new LevelMap { Level=3 };
        for(int y=1;y<5;y++) for(int x=1;x<5;x++) level.Tiles.Add(y*32+x);
        var canvas=new MapCanvas { Map=level,Theme=9,ShowNotes=false };
        canvas.Measure(new Size(width,height));
        canvas.Arrange(new Rect(0,0,width,height));
        canvas.Fit();
        var raster=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        raster.Render(canvas);
        var method=typeof(MapCanvas).GetMethod("DrawEmbossWallNetwork",hidden)!;
        var origin=((Rect)typeof(MapCanvas).GetMethod("Bounds",hidden)!.Invoke(canvas,[66])!).TopLeft;
        double depth=canvas.DisplayTileSize*.39;
        // Distinct opaque faces isolate geometric joins from any transparent padding in an asset.
        var faces=new[]{ Face(64,20,false),Face(20,64,false),Face(64,20,true),Face(20,64,true) };
        byte[] CaptureJunction(int mask,bool reverse=false)
        {
            var walls=new Dictionary<(int x,int y,bool vertical),(int block,int side)>();
            if((mask&1)!=0) walls[(2,2,false)]=(66,reverse?2:0);
            if((mask&2)!=0) walls[(1,2,false)]=(65,0);
            if((mask&4)!=0) walls[(2,2,true)]=(66,reverse?1:3);
            if((mask&8)!=0) walls[(2,1,true)]=(34,3);
            var nodes=new Dictionary<(int x,int y),int>{{(2,2),mask}};
            var art=new DrawingVisual();
            using(var dc=art.RenderOpen()) method.Invoke(canvas,[dc,walls,nodes,depth,faces]);
            var image=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            image.Render(art);
            var pixels=new byte[width*height*4];
            image.CopyPixels(pixels,width*4,0);
            return pixels;
        }
        int Pixel(Point spot) => ((int)spot.Y*width+(int)spot.X)*4;
        foreach (var (through,branch,vert,sign) in new[]{(3,4,false,1),(3,8,false,-1),(12,1,true,1),(12,2,true,-1)})
        {
            var straight=CaptureJunction(through);
            var stem=CaptureJunction(branch);
            var tee=CaptureJunction(through|branch);
            foreach(double along in new[]{-.33,-.18,.18,.33})
            foreach(double across in new[]{-.31,-.07,.07,.31})
            {
                var sample=origin+new Vector((vert?across:along)*depth,(vert?along:across)*depth);
                int i=Pixel(sample);
                var expected=across*sign>Math.Abs(along) ? stem : straight;
                if (!expected.AsSpan(i,4).SequenceEqual(tee.AsSpan(i,4)))
                    throw new InvalidOperationException("An embossed tee must miter the branch without changing the through wall on the unbranched side.");
            }
        }
        foreach (var (mask,flat,verticalAxis,exposedSign) in new[]{(7,3,false,-1),(11,3,false,1),(13,12,true,-1),(14,12,true,1)})
        {
            var raw=CaptureJunction(flat,true);
            var joined=CaptureJunction(mask,true);
            int Sample(double t) => Pixel(origin+(verticalAxis
                ? new Vector(exposedSign*.34,t)*depth : new Vector(t,exposedSign*.34)*depth));
            int sumJoined=0,sumRaw=0;
            for(int n=-4;n<5;n++)
            {
                int i=Sample(n*.05), k=Sample((n+1)*.05);
                sumJoined=Math.Max(sumJoined,Math.Abs(joined[i]-joined[k]));
                sumRaw=Math.Max(sumRaw,Math.Abs(raw[i]-raw[k]));
                if(joined[i+3]!=255)
                    throw new InvalidOperationException("Reversing the wall face at a tee must leave no transparent gap.");
            }
            if (sumRaw<12 || sumJoined>=sumRaw*.65)
                throw new InvalidOperationException($"An exposed tee must blend opposing faces ({mask}: {sumRaw} -> {sumJoined}).");
        }
        var horizontal=CaptureJunction(3);
        var vertical=CaptureJunction(12);
        var cross=CaptureJunction(15);
        foreach (int dx in new[]{1,-1})
        foreach (int dy in new[]{1,-1})
        {
            int side=Pixel(origin+new Vector(dx*.34,dy*.12)*depth);
            int tip=Pixel(origin+new Vector(dx*.12,dy*.34)*depth);
            if(!horizontal.AsSpan(side,4).SequenceEqual(cross.AsSpan(side,4)) ||
               !vertical.AsSpan(tip,4).SequenceEqual(cross.AsSpan(tip,4)))
                throw new InvalidOperationException("A checkerboard corner must have a miter in each quadrant, without a rectangular overpass.");
        }

        foreach (int x in new[]{1,-1})
        foreach (int y in new[]{1,-1})
        {
            var bend=CaptureJunction((x>0?1:2)|(y>0?4:8));
            int i=Pixel(origin-new Vector(x*depth*.30,y*depth*.30));
            if (bend[i+3] != 255)
                throw new InvalidOperationException("An embossed corner must cover the outer joint without an exposed pixel.");
        }
        Console.WriteLine("PASS WPF: embossed miters at four tees, a checkerboard crossing, four bends, and four reversed faces.");

        static BitmapSource Face(int w,int h,bool cool)
        {
            var pixels=new byte[w*h*4];
            for(int y=0;y<h;y++) for(int x=0;x<w;x++)
            {
                int i=(y*w+x)*4;
                byte value=(byte)(47+2*(w>h?x:y));
                pixels[i]=cool ? value : (byte)31;
                pixels[i+1]=value;
                pixels[i+2]=cool ? (byte)31 : value;
                pixels[i+3]=255;
            }
            return BitmapSource.Create(w,h,96,96,PixelFormats.Bgra32,null,pixels,w*4);
        }
    }

    private static (string Hash,double Median) Capture(LevelMap map,int theme,bool relief,string? file,Size size,bool zoom,bool jamb=true,bool fog=true)
    {
        var times=new List<double>();
        var canvas=new MapCanvas
        {
            Theme=theme,Map=map,Party=13*32+16,Facing=DungeonFacing.North,DisablePresetRelief=!relief,
            RenderTiming=(phase,ms)=>
            {
                if(phase=="draw")times.Add(ms);
                if(phase=="prepare")
                    throw new InvalidOperationException("Dungeon presets must retain their icon contours instead of swapping in a software raster.");
            }
        };
        canvas.SetDungeonFog(fog);
        canvas.SetFloorPattern(theme==5 ? FloorPattern.Limestone : theme==6 && relief ? FloorPattern.SandstoneSlabs : FloorPattern.Grid);
        if(theme==7)
        {
            canvas.SetFloorPattern(FloorPattern.SilverEngravedSlabs);
            canvas.SetWallPattern(WallPattern.SilverRelief,useOverride:true);
        }
        if(theme==8)
        {
            canvas.SetFloorPattern(FloorPattern.QuillStoneSlabs);
            canvas.SetWallPattern(WallPattern.QuillStoneRelief,useOverride:true);
        }
        if(theme==9)
        {
            canvas.SetFloorPattern(FloorPattern.EmbossedPaperGrid);
            canvas.SetWallPattern(WallPattern.EmbossedPaper,useOverride:true);
        }
        if(theme==11)
        {
            canvas.SetFloorPattern(FloorPattern.FossilLimestone);
            canvas.SetWallPattern(WallPattern.ChiseledLimestone,useOverride:true);
        }
        if(theme==12)
        {
            canvas.SetFloorPattern(FloorPattern.DarkSlate);
            canvas.SetWallPattern(WallPattern.Obsidian,useOverride:true);
        }
        canvas.SetDungeonSpriteStyle(theme);
        canvas.SetLoreJambControls(jamb);
        canvas.Measure(size);canvas.Arrange(new Rect(size));
        canvas.Fit();
        RenderTargetBitmap Render()
        {
            canvas.UpdateLayout();
            var b=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
            b.Render(canvas);
            return b;
        }
        var image=Render();
        if(zoom)
        {
            times.Clear();
            for(int i=0;i<9;i++)
            {
                canvas.ZoomAt(new Point(size.Width*.51,size.Height*.47),i%2==0?1:-1);
                Render();
            }
            if (relief && theme is (3 or 6))
            {
                if (!canvas.IsGrimrockZooming || times.Count!=0)
                    throw new InvalidOperationException("Large relief preset must transform existing layers while scrolling.");
                var frame = new DispatcherFrame();
                var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(280) };
                timer.Tick += (_,_)=>{timer.Stop();frame.Continue=false;};
                timer.Start(); Dispatcher.PushFrame(frame);
                Render();
                if (canvas.IsGrimrockZooming || times.Count!=1)
                    throw new InvalidOperationException($"Large relief preset must redraw exactly once when zoom settles; count={times.Count}, zoom={canvas.IsGrimrockZooming}.");
                Console.WriteLine($"Theme {theme}: one detail redraw after scrolling ({times[0]:F1} ms).");
                return ("",0);
            }
            if(times.Count==0) throw new InvalidOperationException("Missing zoom redraw measurements.");
            times.Sort();
            return ("",times[times.Count/2]);
        }
        if(file!=null)
        {
            var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
            using var stream=File.Create(file);encoder.Save(stream);
        }
        int stride=(int)size.Width*4;
        byte[] pixels=new byte[stride*(int)size.Height];
        image.CopyPixels(pixels,stride,0);
        return (Convert.ToHexString(SHA256.HashData(pixels)),0);
    }
}
