#nullable enable
using System.Buffers.Binary;
using System.IO;
using WhereAreWe.EyeOfTheBeholder;
using WhereAreWe.Wpf;

internal static class BladeCheckpointChecks
{
    internal static void Run()
    {
        static void Check(bool ok,string detail){if(!ok)throw new InvalidOperationException(detail);}
        var frame=new SchicksalsklingeDosLive.Snapshot(1,32,12,8,DungeonFacing.East,false,[],[],[]);
        var first=Enumerable.Repeat((byte)44,1754).ToArray();
        var second=Enumerable.Repeat((byte)37,1754).ToArray();
        first[0x8a]=1;second[0x8a]=2;
        byte[][] heroes=[first,second];
        byte[] save=new byte[8200+2*1754];
        "DSA VERSION\0"u8.CopyTo(save);
        save[14]=3;BinaryPrimitives.WriteInt32LittleEndian(save.AsSpan(16),8200);
        save[29]=(byte)frame.Facing;save[36]=12;save[38]=8;save[20+0x33]=1;
        first.CopyTo(save,8200);second.CopyTo(save,8200+1754);
        Check(SchicksalsklingeSaveObserver.MatchesNative(save,frame,heroes),"Known state not matched.");
        Check(!SchicksalsklingeSaveObserver.MatchesNative(save,frame with {Y=9},heroes),"Mismatched position accepted.");
        Check(!SchicksalsklingeSaveObserver.MatchesNative(save,frame,[first,new byte[1754]]),"Unrelated character accepted.");
        Check(!SchicksalsklingeSaveObserver.MatchesNative(save[..^1],frame,heroes),"Torn save accepted.");

        string dir=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"Blade-checkpoints-"+Guid.NewGuid().ToString("N"))).FullName;
        string temp=Directory.CreateDirectory(Path.Combine(dir,"TEMP")).FullName;
        DateTime anchor=DateTime.UtcNow.AddSeconds(-20);
        byte[] ledger=new byte[45];
        "FIRST"u8.CopyTo(ledger);
        "SECOND"u8.CopyTo(ledger.AsSpan(9));
        Write(dir,"GAMES.NAM",ledger,0);
        Write(dir,"FIRST___.GAM",save,0);
        var detector=new SchicksalsklingeSaveObserver(dir,anchor.AddSeconds(-1));
        Write(temp,"HERO1.CHR",first,1);
        Write(temp,"HERO2.CHR",second,1);
        Check(detector.Poll(frame,500)==null,"Hero edit confused with a native load.");
        Write(temp,"HERO1.CHR",first,2);
        Write(temp,"HERO2.CHR",second,2);
        Write(temp,"NPC1.NPC",first,2);
        Write(temp,"NPC2.NPC",second,2);
        var restored=detector.Poll(frame,800);
        Check(restored is {Kind:RivaSaveObserver.Action.Loaded,Key:not null},"Native load cohort not recognized.");
        Write(temp,"HERO1.CHR",first,4);
        Write(temp,"HERO2.CHR",second,4);
        Write(dir,"FIRST___.GAM",save,4);
        Write(dir,"GAMES.NAM",ledger,4);
        Check(detector.Poll(frame,1100)==(restored! with {Kind=RivaSaveObserver.Action.Saved}),"Native in-place save misclassified.");
        Write(dir,"SECOND__.GAM",save,5);
        Write(temp,"HERO1.CHR",first,5);
        Write(temp,"HERO2.CHR",second,5);
        Write(dir,"GAMES.NAM",ledger,5);
        Check(detector.Poll(frame,1400)is {Kind:RivaSaveObserver.Action.Unverified,Key:null},"Identical registered slots must remain ambiguous.");
        Console.WriteLine("PASS Blade native slot pose, complete hero evidence, native save/load separation and duplicate rejection.");

        void Write(string folder,string file,byte[] content,int seconds)
        {
            string path=Path.Combine(folder,file);
            File.WriteAllBytes(path,content);File.SetLastWriteTimeUtc(path,anchor.AddSeconds(seconds));
        }
    }
}
