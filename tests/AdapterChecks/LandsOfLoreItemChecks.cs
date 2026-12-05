#nullable enable
using System.IO;
using System.Security.Cryptography;
using System.Windows;
using System.Windows.Controls;
using WhereAreWe.Wpf;

internal static class LandsOfLoreItemChecks
{
    private static T? Find<T>(DependencyObject? obj,string name) where T:FrameworkElement
    {
        if(obj==null)return null;
        if(obj is T own && (name.Length==0||own.Name==name))return own;
        foreach(var child in LogicalTreeHelper.GetChildren(obj))
            if(child is DependencyObject node && Find<T>(node,name) is {} match)return match;
        return null;
    }

    internal static void LiveInventory(string engine,string root,int pid,string? saved)
    {
        int[] actual=[];
        bool ok;
        if(engine=="DOS")
        {
            using var session=LandsOfLoreDosBoxLive.Connect(root,pid);
            ok=session?.TryReadInventory(out actual)==true;
        }
        else
        {
            using var session=LandsOfLoreScummVmLive.Connect(pid);
            ok=session?.TryReadInventory(out actual)==true;
        }
        if(!ok||actual.Length==0) throw new InvalidOperationException("No verified inventory read from "+engine);
        if(saved!=null)
        {
            var expected=LandsOfLoreSave.Load(saved,root).Inventory;
            if(!actual.SequenceEqual(expected))
                throw new InvalidOperationException("Inventory different: live-only "+string.Join(",",actual.Except(expected))+
                    "; save-only "+string.Join(",",expected.Except(actual))+"; live "+actual.Length+" vs save "+expected.Length);
        }
        Console.WriteLine($"PASS {engine} real live inventory: {actual.Length} item types"+(saved!=null?", agrees exactly with loaded fixture.":"."));
    }

    internal static void Run(string root,string dos,string scumm)
    {
        static void Require(bool good,string issue){if(!good)throw new InvalidOperationException(issue);}
        var entries=LandsOfLoreItems.Load(root);
        var icons=Task.Run(()=>LandsOfLoreItemIcons.Load(root)).GetAwaiter().GetResult();
        var missing=entries.Where(i=>!icons.ContainsKey(i.SpriteIndex)).ToArray();
        Console.WriteLine($"{icons.Count} sprites, {entries.Length-missing.Length}/{entries.Length} entries linked; missing: {string.Join(", ",missing.Select(m=>$"{m.Id}/{m.SpriteIndex}"))}");
        Require(missing.Length==0,"A named entry has no original artwork");
        Require(icons.Values.All(i=>i.PixelWidth==20&&i.PixelHeight==20&&i.IsFrozen),"Invalid VGA thumbnail size or thread ownership.");
        Require(LandsOfLoreItemIcons.Load(Path.Combine(root,"nonexistent")).Count==0,"Missing data must allow a text fallback.");

        Require(entries.Length>=260&&entries.Select(s=>s.Id).Distinct().Count()==entries.Length,"Incomplete CD item table");
        var described=entries.Where(i=>LandsOfLoreVerifiedEffects.Describe(i,false)!=null).ToArray();
        Require(described.Length==66 && described.All(i=>LandsOfLoreVerifiedEffects.Describe(i,true)!=null),
            "Special effects must match the installed editions and appear in both languages");
        Require(LandsOfLoreItems.Effect(entries.Single(i=>i.Id==83),true).Contains("5 Protection")
                && LandsOfLoreItems.Effect(entries.Single(i=>i.Id==82),true).Contains("wielder"),
            "Named sword variants were confused.");
        var chain=entries.Single(i=>i.Id==134);
        Require(chain.German=="Kettenhemd"&&chain.English=="Chain mail"&&chain.Protection==30&&
            LandsOfLoreItems.Stats(chain,false).Contains("30"),"Rüstung nicht korrekt dekodiert");
        var oil=entries.Single(i=>i.Id==248);
        Require(oil.German=="Ölflasche"&&LandsOfLoreItems.Matches(oil,"oil flask")&&LandsOfLoreItems.Matches(oil,"olflasche"),
            "Bilingual or accent-insensitive search failed");
        var axe=entries.Single(i=>i.Id==29);
        Require(new[]{chain.SpriteIndex,oil.SpriteIndex,axe.SpriteIndex}.Distinct().Count()==3,"Distinct entries linked to the same icon.");
        Require(axe.Might==10&&axe.German=="Beil","Wrong weapon base value");
        LandsOfLoreSave.Snapshot? test=null;
        foreach(var path in new[]{dos,scumm})
        {
            var before=SHA256.HashData(File.ReadAllBytes(path));
            var map=LandsOfLoreSave.Load(path,root);
            Require(map.Inventory.Length>0&&map.Inventory.All(id=>entries.Any(e=>e.Id==id)),"Invalid inventory handle resolution");
            Require(SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(before),"Save was changed");
            Console.WriteLine($"PASS {(map.ScummVm?"ScummVM":"DOSBox")} inventory: {map.Inventory.Length} matched types, save unchanged.");
            test=map;
        }
        Exception? error=null;
        var thread=new Thread(()=>
        {
            var w=new MainWindow(Path.Combine(Path.GetTempPath(),"LoL-items-"+Guid.NewGuid(),"prefs.json"));
            try
            {
                w.ShowLandsOfLore(test!);
                var menu=(Button)w.FindName("GameOptionsButton");
                menu.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Require(menu.Visibility==Visibility.Visible&&((Button)w.FindName("LoreItemHelpButton")).Visibility==Visibility.Visible,
                    "Item guide menu not shown for Lands of Lore");
                var help=new LandsOfLoreItemHelp(entries,test!.Inventory,false,icons);
                Require(Find<Button>(help.Content as DependencyObject,"")==null,"Item guide exposes a manual save button.");
                var found=help.Results("",false);
                Require(found.Length>0&&found.All(i=>test.Inventory.Contains(i.Id))&&help.Results("",true).Length>found.Length,
                    "Inventory or catalog filter incorrect");
                Require(Find<Image>(help.Content as DependencyObject,"")!=null,"Imported inventory has no item image.");
                help.Close();
                var lookup=new LandsOfLoreItemHelp(entries,null,false,icons);
                Require(lookup.Results("",false).Length==0&&lookup.Results("oil flask",false).Any(e=>e.Id==248),
                    "Search-only mode did not avoid showing undiscovered items");
                var query=Find<TextBox>(lookup.Content as DependencyObject,"LoreItemQuery");
                Require(query!=null,"Missing item search control");
                query!.Text="oil flask";
                var original=Find<Image>(lookup.Content as DependencyObject,"");
                Require(original!=null && ReferenceEquals(original.Source,icons[oil.SpriteIndex]),"Actual WPF result did not render the original icon.");
                Require(System.Windows.Media.RenderOptions.GetBitmapScalingMode(original)==System.Windows.Media.BitmapScalingMode.NearestNeighbor,
                    "Pixel art is being blurred.");
                lookup.Close();
                int[]? current=[83,248];
                var live=new LandsOfLoreItemHelp(entries,null,false,icons,()=>current);
                live.ReadLive();
                Require(live.Results("",false).Select(x=>x.Id).Order().SequenceEqual(new[]{83,248}),
                    "No automatic first inventory.");
                var liveQuery=Find<TextBox>(live.Content as DependencyObject,"LoreItemQuery")!;
                liveQuery.Text="Kettenhemd";
                current=[134];
                live.ReadLive();
                Require(liveQuery.Text=="Kettenhemd"&&live.Results("",false).Single().Id==134,
                    "Reloaded inventory did not replace former contents or lost search.");
                current=null;live.ReadLive();
                Require(live.Results("",false).Length==0,"Stale former save leaked into disconnected view.");
                Require(Find<Button>(live.Content as DependencyObject,"")==null,"Unavailable live data exposes a manual save button.");
                var language=Find<ComboBox>(live.Content as DependencyObject,"")!;
                language.SelectedIndex=1;
                liveQuery.Text="oil flask";
                Require(live.Results(liveQuery.Text,false).Any(x=>x.Id==248) &&
                    Find<Button>(live.Content as DependencyObject,"")==null,
                    "English search without live data is broken or exposes a manual save button.");
                live.Close();
            }
            catch(Exception e){error=e;}
            finally{w.Close();}
        });
        thread.SetApartmentState(ApartmentState.STA);thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Lands of Lore item UI check failed",error);
        Console.WriteLine($"PASS {entries.Length} item records, native localized names, base values, menu and spoiler-safe filter.");
    }
}

