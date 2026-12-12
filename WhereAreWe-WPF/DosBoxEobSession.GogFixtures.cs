using System.Runtime.InteropServices;

namespace WhereAreWe.EyeOfTheBeholder;

internal sealed partial class DosBoxEobSession
{
    private byte[] aesopFixtureMemory;
    private long nextAesopFixtureRead;

    private void ReadAesopFixtureGeometry(DungeonPosition position)
    {
        bool switchedLevel = aesopGogGeometry == null || aesopGogLevel != position.Level;
        if (switchedLevel)
        {
            aesopGogGeometry = AesopSaveMap.DecodeWalls(aesopGogSnapshot, aesopGogMapOffset);
            aesopGogLevel = position.Level;
        }

        long now = Environment.TickCount64;
        if (!switchedLevel && now < nextAesopFixtureRead) return;
        nextAesopFixtureRead = now + 250;

        var size = new UIntPtr((uint)Marshal.SizeOf<MemoryRegion>());
        if (VirtualQueryEx(process, new IntPtr(aesopGogAddress), out var query, size) == UIntPtr.Zero)
            return;

        // A query in the middle of DOSBox RAM reports the queried page as
        // BaseAddress. Recover the actual first page by walking from the allocation.
        long page = query.AllocationBase.ToInt64();
        for (int i = 0; i < 16 && page > 0 && page <= aesopGogAddress; i++)
        {
            if (VirtualQueryEx(process, new IntPtr(page), out var region, size) == UIntPtr.Zero ||
                region.AllocationBase != query.AllocationBase || region.RegionSize.ToUInt64() > long.MaxValue)
                return;
            long regionEnd = page + (long)region.RegionSize.ToUInt64();
            if (regionEnd <= page) return;
            if (aesopGogAddress < regionEnd)
            {
                long start = page + AesopGogFixtures.WindowStart;
                long relative = aesopGogAddress - start;
                if (region.State != 0x1000 || region.Type != 0x20000 ||
                    regionEnd - start < AesopGogFixtures.WindowLength ||
                    relative < 0 || relative > AesopGogFixtures.WindowLength - AesopGogLiveMap.SnapshotSize)
                    return;
                aesopFixtureMemory ??= new byte[AesopGogFixtures.WindowLength];
                if (Read(process, start, aesopFixtureMemory) &&
                    AesopGogFixtures.TryRead(aesopFixtureMemory, (int)relative, position, out var decoded))
                    aesopGogGeometry = decoded;
                return;
            }
            page = regionEnd;
        }
    }
}