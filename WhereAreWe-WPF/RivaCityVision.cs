#nullable enable
using static WhereAreWe.Wpf.RivaDosLive;

namespace WhereAreWe.Wpf;

internal sealed class RivaCityVision
{
    internal const int Radius = 22;
    private readonly byte[] discoveries = new byte[PackedLength];
    private byte[]? lastNative, lastTerrain, rendered;
    private int lastBlock = -1;

    internal void Reset()
    {
        Array.Clear(discoveries);
        lastNative = lastTerrain = rendered = null;
        lastBlock = -1;
    }

    // Bonus visibility lives only in this Mapper session. A retreat of the
    // game's own exploration, e.g. loading an earlier save, discards it.
    internal byte[] Update(Snapshot frame)
    {
        if (lastNative != null && !ReferenceEquals(lastNative,frame.Fog) && LostCells(lastNative,frame.Fog))
            Reset();
        bool nativeChanged = !ReferenceEquals(lastNative,frame.Fog);
        bool terrainChanged = !ReferenceEquals(lastTerrain,frame.Terrain);
        bool added = (lastBlock != frame.Block || terrainChanged)
            && Reveal(frame.Fog,frame.Terrain,discoveries,frame.Block%GridSize,frame.Block/GridSize,Radius);
        lastNative=frame.Fog;lastTerrain=frame.Terrain;lastBlock=frame.Block;
        if (rendered == null || nativeChanged || added)
        {
            rendered=(byte[])frame.Fog.Clone();
            for(int i=0;i<rendered.Length;i++)rendered[i]|=discoveries[i];
        }
        return rendered;
    }

    private static bool LostCells(byte[] old,byte[] now)
    {
        for(int i=0;i<old.Length;i++)
            if(((old[i]|old[i]>>1)&~(now[i]|now[i]>>1)&0x55)!=0)return true;
        return false;
    }

    internal static bool Reveal(byte[] native,byte[] terrain,byte[] bonus,int cx,int cy,int radius)
    {
        bool changed=false;
        for(int y=Math.Max(0,cy-radius);y<=Math.Min(GridSize-1,cy+radius);y++)
            for(int x=Math.Max(0,cx-radius);x<=Math.Min(GridSize-1,cx+radius);x++)
            {
                int dx=x-cx,dy=y-cy;
                if(dx*dx+dy*dy>radius*radius || Cell(native,x,y)!=0 || Cell(bonus,x,y)!=0 ||
                   !CanSee(terrain,cx,cy,x,y)) continue;
                bonus[y*Stride+x/4]|=(byte)(1<<((x&3)*2));
                changed=true;
            }
        return changed;
    }

    private static bool CanSee(byte[] terrain,int x,int y,int tx,int ty)
    {
        bool Blocks(int px,int py)=>Cell(terrain,px,py) is 0 or 3;
        int dx=Math.Abs(tx-x),dy=-Math.Abs(ty-y);
        int sx=x<tx?1:-1,sy=y<ty?1:-1,err=dx+dy;
        while(x!=tx||y!=ty)
        {
            int nx=x,ny=y,e=2*err;
            if(e>=dy){err+=dy;nx+=sx;}
            if(e<=dx){err+=dx;ny+=sy;}
            if(nx!=x&&ny!=y&&Blocks(nx,y)&&Blocks(x,ny))return false;
            x=nx;y=ny;
            // Keep the near wall face visible, but do not reveal behind it.
            if((x!=tx||y!=ty)&&Blocks(x,y))return false;
        }
        return true;
    }
}

