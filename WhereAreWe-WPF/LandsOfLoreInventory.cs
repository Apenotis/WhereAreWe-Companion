
#nullable enable
using System.Buffers.Binary;

namespace WhereAreWe.Wpf;

internal static class LandsOfLoreInventory
{
    internal static bool Decode(ReadOnlySpan<byte> carried,ReadOnlySpan<byte> characters,ReadOnlySpan<byte> objects,
        bool scumm,out int[] ids)
    {
        ids=[];
        int actorStride=scumm?144:130, equip=scumm?90:80, objectStride=scumm?18:16;
        int hand=scumm?0:98, slot0=scumm?2:0, type=scumm?14:12;
        if(carried.Length!=(scumm?98:100)||characters.Length!=4*actorStride||objects.Length!=400*objectStride)return false;
        var handles=new HashSet<int>();
        handles.Add(Read(carried,hand));
        for(int i=0;i<48;i++)handles.Add(Read(carried,slot0+i*2));
        int active=0;
        for(int actor=0;actor<4;actor++)
        {
            int p=actor*actorStride;
            if((Read(characters,p)&1)==0)continue;
            active++;
            // Active characters always have a nonempty terminated name.
            var name=characters.Slice(p+2,11);
            if(name[0]<32||name.IndexOf((byte)0)<0)return false;
            for(int i=0;i<11;i++)handles.Add(Read(characters,p+equip+i*2));
        }
        if(active==0||handles.Any(i=>i>=400))return false;
        var result=new HashSet<int>();
        foreach(int i in handles)
        {
            if(i==0)continue;
            int id=Read(objects,i*objectStride+type), flags=Read(objects,i*objectStride+type+2);
            if((flags&0x8000)!=0)continue;
            if(id>=1024)return false;
            if(id>=16)result.Add(id);
        }
        ids=result.OrderBy(i=>i).ToArray();
        return true;
    }

    private static int Read(ReadOnlySpan<byte> bytes,int index)=>BinaryPrimitives.ReadUInt16LittleEndian(bytes[index..]);
}

