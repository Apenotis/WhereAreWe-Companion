#nullable enable
using System.Buffers.Binary;
using System.Diagnostics;
using System.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal sealed class UnderkeepLive(SafeProcessHandle handle, long address, UnderkeepBuildProfile profile) : IDisposable
{
    private const int MapStateSize = 28;
    private const int LevelNameSize = 12;
    private const int FogStateSize = 16;

    internal sealed record Sample(int X, int Y, DungeonFacing Facing, (int X, int Y, int Width, int Height) Bounds,
        string? LevelName = null);

    private readonly byte[] state = new byte[MapStateSize];
    private readonly byte[] level = new byte[LevelNameSize];
    private readonly byte[] levelCheck = new byte[LevelNameSize];
    private readonly byte[] fogHeader = new byte[FogStateSize];
    private readonly byte[] fogMapCheck = new byte[MapStateSize];
    private readonly byte[] fogCheck = new byte[FogStateSize];
    private readonly byte[] name = new byte[128];
    private string? fogLevel;
    private int fogCount = -1;
    private long fogAddress;
    private long nextFogCheck;
    private byte[] fogCells = [];
    private HashSet<(int X, int Y)>? fogSnapshot;

    internal static UnderkeepLive? Connect(Process process, out string? reason)
    {
        reason = "Live-Zugriff fehlgeschlagen";
        try
        {
            using var module = process.MainModule;
            if (module == null)
                return null;
            using var executable = File.OpenRead(module.FileName);
            var selectedProfile = UnderkeepBuildProfile.Find(Convert.ToHexString(SHA256.HashData(executable)));
            if (selectedProfile == null)
            {
                reason = "Diese Spielversion wird live noch nicht unterstützt";
                return null;
            }
            if (!selectedProfile.FitsModule(module.ModuleMemorySize, MapStateSize, LevelNameSize, FogStateSize))
            {
                reason = $"Live-Profil für Steam-Build {selectedProfile.SteamBuild} passt nicht zum geladenen Modul";
                return null;
            }
            var handle = OpenProcess(0x410, false, process.Id);
            if (!handle.IsInvalid)
            {
                reason = null;
                return new UnderkeepLive(handle, module.BaseAddress.ToInt64(), selectedProfile);
            }
            handle.Dispose();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        return null;
    }

    // The verified process handle binds the live map to this exact instance.
    internal bool OwnsProcess(uint pid) => pid != 0 && !handle.IsClosed && !handle.IsInvalid && GetProcessId(handle) == pid;

    [DllImport("kernel32.dll")] private static extern uint GetProcessId(SafeProcessHandle process);

    internal Sample? Read()
    {
        if (!ReadBytes(address + profile.LevelNameRva, level, level.Length)
            || !ReadBytes(address + profile.MapStateRva, state, state.Length))
            return null;
        long pointer = BinaryPrimitives.ReadInt64LittleEndian(level);
        int length = Int(level, 8);
        int left = Int(state, 0), top = Int(state, 4), width = Int(state, 8), height = Int(state, 12);
        int x = Int(state, 16), y = Int(state, 20), facing = Int(state, 24);
        if (width is < 1 or > 512 || height is < 1 or > 512 || facing is < 0 or > 3
            || (long)x - left < 0 || (long)x - left >= width || (long)y - top < 0 || (long)y - top >= height
            || length is < 1 or > 128 || !ReadBytes(pointer, name, length)
            || !ReadBytes(address + profile.LevelNameRva, levelCheck, levelCheck.Length) || !level.AsSpan().SequenceEqual(levelCheck))
            return null;
        return new(x, y, (DungeonFacing)facing, (left, top, width, height), Encoding.UTF8.GetString(name, 0, length));
    }

    // Null means that no consistent snapshot was read; an empty set is a valid snapshot.
    internal IReadOnlySet<(int X, int Y)>? ReadFog(Sample sample)
    {
        if (!ReadBytes(address + profile.FogStateRva, fogHeader, fogHeader.Length))
            return null;
        int count = Int(fogHeader, 0);
        long pointer = BinaryPrimitives.ReadInt64LittleEndian(fogHeader.AsSpan(8));
        if (count < 0 || count > sample.Bounds.Width * sample.Bounds.Height)
            return null;
        long now = Environment.TickCount64;
        bool sameHeader = fogLevel == sample.LevelName && fogCount == count && fogAddress == pointer;
        if (sameHeader && now < nextFogCheck)
            return fogSnapshot;

        int size = count * profile.FogEntrySize;
        if (fogCells.Length < size)
            Array.Resize(ref fogCells, size);
        if ((size > 0 && !ReadBytes(pointer, fogCells, size))
            || !ReadBytes(address + profile.FogStateRva, fogCheck, fogCheck.Length)
            || !fogCheck.AsSpan().SequenceEqual(fogHeader)
            || !ReadBytes(address + profile.LevelNameRva, levelCheck, levelCheck.Length)
            || !level.AsSpan().SequenceEqual(levelCheck)
            || !ReadBytes(address + profile.MapStateRva, fogMapCheck, state.Length)
            || !fogMapCheck.AsSpan().SequenceEqual(state))
            return null;

        var result = new HashSet<(int X, int Y)>(count);
        for (int offset = 0; offset < size; offset += profile.FogEntrySize)
        {
            int x = Int(fogCells, offset), y = Int(fogCells, offset + 4);
            if ((long)x - sample.Bounds.X < 0 || (long)x - sample.Bounds.X >= sample.Bounds.Width
                || (long)y - sample.Bounds.Y < 0 || (long)y - sample.Bounds.Y >= sample.Bounds.Height)
                return null;
            result.Add((x, y));
        }
        fogLevel = sample.LevelName;
        fogCount = count;
        fogAddress = pointer;
        nextFogCheck = now + 500;
        if (fogSnapshot == null || !fogSnapshot.SetEquals(result))
            fogSnapshot = result;
        return fogSnapshot;
    }

    internal void ResetFog()
    {
        fogCount = -1;
        fogSnapshot = null;
    }

    private static int Int(byte[] bytes, int offset) => BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(offset));

    private bool ReadBytes(long pointer, byte[] data, int size) =>
        pointer > 0 && ReadProcessMemory(handle, (nint)pointer, data, (nuint)size, out nuint read) && read == (nuint)size;

    public void Dispose() => handle.Dispose();

    [DllImport("kernel32.dll")]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool ReadProcessMemory(SafeProcessHandle process, nint address, [Out] byte[] data,
        nuint size, out nuint read);
}
