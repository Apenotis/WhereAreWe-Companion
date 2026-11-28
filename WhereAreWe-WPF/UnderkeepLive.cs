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

internal sealed class UnderkeepLive(SafeProcessHandle handle, long address) : IDisposable
{
    private const string SupportedHash = "556F696519DB3A948F1EF1F37E4FDC23293C330D00D93399380DD2C3606055BA";
    private const int MapStateRva = 0x43F630;
    // The save writer serializes this string as current_level.
    private const int LevelNameRva = 0x43F558;
    private const int FogStateRva = 0x43F610;
    private const int FogEntrySize = 20;

    internal sealed record Sample(int X, int Y, DungeonFacing Facing, (int X, int Y, int Width, int Height) Bounds,
        string? LevelName = null);

    private readonly byte[] state = new byte[28];
    private readonly byte[] level = new byte[12];
    private readonly byte[] levelCheck = new byte[12];
    private readonly byte[] fogHeader = new byte[16];
    private readonly byte[] fogCheck = new byte[16];
    private readonly byte[] name = new byte[128];
    private string? fogLevel;
    private int fogCount = -1;
    private long fogAddress;

    internal static UnderkeepLive? Connect(Process process)
    {
        try
        {
            using var module = process.MainModule;
            if (module == null || module.ModuleMemorySize <= MapStateRva + 28)
                return null;
            using var executable = File.OpenRead(module.FileName);
            if (Convert.ToHexString(SHA256.HashData(executable)) != SupportedHash)
                return null;
            var handle = OpenProcess(0x410, false, process.Id);
            if (!handle.IsInvalid)
                return new UnderkeepLive(handle, module.BaseAddress.ToInt64());
            handle.Dispose();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException
            or InvalidOperationException or System.ComponentModel.Win32Exception) { }
        return null;
    }

    internal Sample? Read()
    {
        if (!ReadBytes(address + LevelNameRva, level, level.Length)
            || !ReadBytes(address + MapStateRva, state, state.Length))
            return null;
        long pointer = BinaryPrimitives.ReadInt64LittleEndian(level);
        int length = Int(level, 8);
        int left = Int(state, 0), top = Int(state, 4), width = Int(state, 8), height = Int(state, 12);
        int x = Int(state, 16), y = Int(state, 20), facing = Int(state, 24);
        if (width is < 1 or > 512 || height is < 1 or > 512 || facing is < 0 or > 3
            || (long)x - left < 0 || (long)x - left >= width || (long)y - top < 0 || (long)y - top >= height
            || length is < 1 or > 128 || !ReadBytes(pointer, name, length)
            || !ReadBytes(address + LevelNameRva, levelCheck, levelCheck.Length) || !level.AsSpan().SequenceEqual(levelCheck))
            return null;
        return new(x, y, (DungeonFacing)facing, (left, top, width, height), Encoding.UTF8.GetString(name, 0, length));
    }

    internal IReadOnlyList<(int X, int Y)> ReadNewFog(Sample sample)
    {
        if (!ReadBytes(address + FogStateRva, fogHeader, fogHeader.Length))
            return [];
        int count = Int(fogHeader, 0);
        long pointer = BinaryPrimitives.ReadInt64LittleEndian(fogHeader.AsSpan(8));
        if (count < 0 || count > sample.Bounds.Width * sample.Bounds.Height || count == 0
            || (fogLevel == sample.LevelName && fogCount == count && fogAddress == pointer))
            return [];

        var cells = new byte[count * FogEntrySize];
        if (!ReadBytes(pointer, cells, cells.Length) || !ReadBytes(address + FogStateRva, fogCheck, fogCheck.Length)
            || !fogCheck.AsSpan().SequenceEqual(fogHeader)
            || !ReadBytes(address + LevelNameRva, levelCheck, levelCheck.Length) || !level.AsSpan().SequenceEqual(levelCheck))
            return [];

        var result = new List<(int X, int Y)>(count);
        for (int offset = 0; offset < cells.Length; offset += FogEntrySize)
        {
            int x = Int(cells, offset), y = Int(cells, offset + 4);
            if ((long)x - sample.Bounds.X < 0 || (long)x - sample.Bounds.X >= sample.Bounds.Width
                || (long)y - sample.Bounds.Y < 0 || (long)y - sample.Bounds.Y >= sample.Bounds.Height)
                return [];
            result.Add((x, y));
        }
        fogLevel = sample.LevelName;
        fogCount = count;
        fogAddress = pointer;
        return result;
    }

    internal void ResetFog() => fogCount = -1;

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
