#nullable enable
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal sealed class GrimrockLive(SafeProcessHandle handle, uint partySlot, bool secondGame) : IDisposable
{
    private const string SupportedHash = "34406E148099838340F3313FBFFBA7D14C5DE89881089325C2C10EB01B5ACABC";
    private const string SupportedSequelHash = "8633C1BF28DE90E08686C3AB193D3EB67A1F7B5329C5CBEEC3D6839FF77A9A0E";
    private const uint StringTag = 0xfffffffb, TableTag = 0xfffffff4;
    private const int Size = 32;
    private readonly Dictionary<uint, string> keys = new();
    private uint featureMap;
    private GrimrockSave.MapFeature[] mapFeatures = [];
    private readonly List<(uint Entity, uint Component, int Block, int Side, bool BreakableCage)> doors = [];
    internal bool SecondGame => secondGame;

    internal sealed record Sample(int Level, int Block, DungeonFacing Facing, string? Title, byte[] Cells,
        GrimrockSave.MapFeature[] Features, bool SecondGame, (int X, int Y, int Depth)? Region, uint MapIdentity, uint PartyIdentity = 0);

    internal static GrimrockLive? Connect(Process process)
    {
        try
        {
            using var module = process.MainModule;
            if (module == null)
                return null;
            using var executable = File.OpenRead(module.FileName);
            bool sequel = process.ProcessName.Equals("grimrock2", StringComparison.OrdinalIgnoreCase);
            if (Convert.ToHexString(SHA256.HashData(executable)) != (sequel ? SupportedSequelHash : SupportedHash))
                return null;
            using var scanHandle = OpenProcess(0x410, false, process.Id);
            if (scanHandle.IsInvalid)
                return null;

            var names = new HashSet<uint>();
            var buffer = new byte[1024 * 1024];
            foreach (var (address, count) in Scan(scanHandle, buffer))
            {
                var span = buffer.AsSpan(0, count);
                int offset = 16;
                while (offset < count && span[offset..].IndexOf("party\0"u8) is var index && index >= 0)
                {
                    int at = offset + index;
                    if (span[at - 11] == 4 && U32(span, at - 4) == 5)
                        names.Add(address + (uint)(at - 16));
                    offset = at + 6;
                }
            }
            if (names.Count == 0)
                return null;

            foreach (var (address, count) in Scan(scanHandle, buffer))
            {
                var span = buffer.AsSpan(0, count);
                for (int offset = 8; offset + 8 <= count; offset += 4)
                {
                    if (U32(span, offset + 4) != StringTag || U32(span, offset - 4) != TableTag
                        || !names.Contains(U32(span, offset)))
                        continue;
                    var candidateHandle = OpenProcess(0x410, false, process.Id);
                    var candidate = new GrimrockLive(candidateHandle, address + (uint)(offset - 8), sequel);
                    if (!candidateHandle.IsInvalid && candidate.Read() != null)
                        return candidate;
                    candidate.Dispose();
                }
            }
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
        var slot = ReadBytes(partySlot, 16);
        if (slot.Length != 16 || U32(slot, 4) != TableTag || U32(slot, 12) != StringTag
            || ReadKey(U32(slot, 8)) != "party")
            return null;
        var party = ReadTable(U32(slot, 0), "level", "x", "y", "facing", "map");
        if (party == null || !Number(party, "x", 0, Size - 1, out int x) || !Number(party, "y", 0, Size - 1, out int y)
            || !Number(party, "facing", 0, 3, out int facing)
            || !Pointer(party, "map", TableTag, out uint mapAddress))
            return null;
        var map = ReadTable(mapAddress, "level", "width", "height", "name", "cells", "entities", "levelCoord");
        if (!Number(map, "level", 1, 255, out int level)
            || (!secondGame && !Number(party, "level", level, level, out _)) || !Number(map, "width", Size, Size, out _)
            || !Number(map, "height", Size, Size, out _) || !Pointer(map, "cells", TableTag, out uint cellTable))
            return null;
        var header = ReadBytes(cellTable, 32);
        if (header.Length != 32 || header[5] != 11 || U32(header, 24) != Size * Size + 1
            || U32(header, 8) > uint.MaxValue - 8)
            return null;
        var cells = ReadBytes(U32(header, 8) + 8, Size * Size * sizeof(double));
        int block = y * Size + x;
        if (cells.Length != Size * Size * sizeof(double)
            || !GrimrockSave.IsExplored(cells, block, secondGame ? Grimrock2Save.ExploredFlag : 1u << 21)
            || !ReadBytes(partySlot, 16).AsSpan().SequenceEqual(slot))
            return null;
        string? title = Pointer(map, "name", StringTag, out uint nameAddress) ? ReadKey(nameAddress) : null;
        if (string.IsNullOrWhiteSpace(title) || title.Equals("Menu", StringComparison.OrdinalIgnoreCase))
            return null;
        bool hasEntities = Pointer(map, "entities", TableTag, out uint entities);
        if (mapAddress != featureMap && hasEntities && ReadFeatures(entities, level, mapAddress) is { } found)
        {
            featureMap = mapAddress;
            mapFeatures = found;
        }
        (int, int, int)? region = secondGame && Pointer(map, "levelCoord", TableTag, out uint coords)
            ? ReadRegion(coords) : null;
        var features = featureMap == mapAddress ? mapFeatures : [];
        if (secondGame && featureMap == mapAddress && doors.Count > 0)
            features = [.. features, .. ReadDoors(hasEntities ? entities : 0)];
        return new Sample(level, block, (DungeonFacing)facing, title, cells, features, secondGame, region, mapAddress, U32(slot, 0));
    }

    private (int, int, int)? ReadRegion(uint address)
    {
        var header = ReadBytes(address, 32);
        if (header.Length != 32 || header[5] != 11 || U32(header, 24) != 4 || U32(header, 8) > uint.MaxValue - 8)
            return null;
        var values = ReadBytes(U32(header, 8) + 8, 24);
        if (values.Length != 24)
            return null;
        var coordinates = new int[3];
        for (int i = 0; i < coordinates.Length; i++)
        {
            double value = BinaryPrimitives.ReadDoubleLittleEndian(values.AsSpan(i * 8));
            if (value < -64 || value > 64 || value != Math.Truncate(value))
                return null;
            coordinates[i] = (int)value;
        }
        return (coordinates[0], coordinates[1], coordinates[2]);
    }

    private byte[]? ReadEntityEntries(uint address)
    {
        var header = ReadBytes(address, 32);
        if (header.Length != 32 || header[5] != 11 || U32(header, 24) is 0 or > 4097)
            return null;
        int length = (int)U32(header, 24) * 8;
        var entries = ReadBytes(U32(header, 8), length);
        return entries.Length == length ? entries : null;
    }

    private GrimrockSave.MapFeature[]? ReadFeatures(uint address, int level, uint mapAddress)
    {
        if (ReadEntityEntries(address) is not { } entries)
            return null;
        var types = new Dictionary<uint, (DungeonTileFeature Floor, DungeonWallFeature Wall, string? Marker, bool BreakableCage)>();
        var features = new List<GrimrockSave.MapFeature>();
        doors.Clear();
        for (int offset = 0; offset < entries.Length; offset += 8)
        {
            if (U32(entries, offset + 4) != TableTag)
                continue;
            uint entityAddress = U32(entries, offset);
            var entity = ReadTable(entityAddress, "arch", "level", "x", "y", "facing", "map", "components");
            if (!Pointer(entity, "arch", TableTag, out uint arch))
                continue;
            if (!types.TryGetValue(arch, out var type))
            {
                var definition = ReadTable(arch, "name");
                if (Pointer(definition, "name", StringTag, out uint name) && ReadKey(name) is { } text)
                {
                    var (floor, wall) = secondGame ? Grimrock2Save.FeatureFor(text) : GrimrockSave.FeatureFor(text);
                    type = (floor, wall, secondGame ? Grimrock2Save.MarkerFor(text) : GrimrockSave.MarkerFor(text),
                        secondGame && text == "prison_cage_door_breakable");
                }
                types.Add(arch, type);
            }
            bool sameLevel = secondGame ? Pointer(entity, "map", TableTag, out uint entityMap) && entityMap == mapAddress
                : Number(entity, "level", level, level, out _);
            if (!sameLevel || !Number(entity, "x", 0, Size - 1, out int x)
                || !Number(entity, "y", 0, Size - 1, out int y) || !Number(entity, "facing", 0, 3, out int facing))
                continue;
            int block = y * Size + x;
            if (type is not (DungeonTileFeature.None, DungeonWallFeature.None, null, _))
                features.Add(new GrimrockSave.MapFeature(block, facing, type.Floor, type.Wall, type.Marker));
            if (secondGame && Pointer(entity, "components", TableTag, out uint components)
                && FindDoor(components) is uint door)
                doors.Add((entityAddress, door, block, facing, type.BreakableCage));
        }
        return features.ToArray();
    }

    private uint? FindDoor(uint components)
    {
        var header = ReadBytes(components, 32);
        if (header.Length != 32 || header[5] != 11 || U32(header, 24) is 0 or > 129)
            return null;
        var entries = ReadBytes(U32(header, 8), (int)U32(header, 24) * 8);
        for (int offset = 0; offset + 8 <= entries.Length; offset += 8)
        {
            if (U32(entries, offset + 4) != TableTag)
                continue;
            uint component = U32(entries, offset);
            var fields = ReadTable(component, "name");
            if (Pointer(fields, "name", StringTag, out uint name) && ReadKey(name) == "door")
                return component;
        }
        return null;
    }

    private IEnumerable<GrimrockSave.MapFeature> ReadDoors(uint entities)
    {
        // A broken cage panel can leave behind a readable Lua object with state "closed".
        // Only the map entity list tells us whether that panel is still present.
        HashSet<uint>? activeEntities = null;
        if (doors.Any(door => door.BreakableCage) && ReadEntityEntries(entities) is { } entries)
        {
            activeEntities = [];
            for (int offset = 0; offset < entries.Length; offset += 8)
                if (U32(entries, offset + 4) == TableTag)
                    activeEntities.Add(U32(entries, offset));
        }
        foreach (var door in doors)
        {
            if (door.BreakableCage && activeEntities?.Contains(door.Entity) == false)
                continue;
            var fields = ReadTable(door.Component, "go", "state");
            if (!Pointer(fields, "go", TableTag, out uint owner) || owner != door.Entity
                || !Pointer(fields, "state", StringTag, out uint state))
                continue;
            var edge = Grimrock2Save.DoorEdge(ReadKey(state));
            if (edge != null)
                yield return new(door.Block, door.Side, DungeonTileFeature.None, DungeonWallFeature.None, Edge: edge);
        }
    }

    private Dictionary<string, ulong>? ReadTable(uint address, params string[] wanted)
    {
        var header = ReadBytes(address, 32);
        if (header.Length != 32 || header[5] != 11)
            return null;
        uint mask = U32(header, 28);
        if (mask > 2047 || (mask & (mask + 1)) != 0)
            return null;
        int length = ((int)mask + 1) * 24;
        var nodes = ReadBytes(U32(header, 20), length);
        if (nodes.Length != length)
            return null;
        var values = new Dictionary<string, ulong>(StringComparer.Ordinal);
        for (int offset = 0; offset < nodes.Length; offset += 24)
        {
            if (U32(nodes, offset + 12) != StringTag || ReadKey(U32(nodes, offset + 8)) is not { } key
                || !wanted.Contains(key, StringComparer.Ordinal))
                continue;
            values[key] = BinaryPrimitives.ReadUInt64LittleEndian(nodes.AsSpan(offset));
        }
        return values;
    }

    private string? ReadKey(uint address)
    {
        if (keys.TryGetValue(address, out string? existing))
            return existing;
        var header = ReadBytes(address, 16);
        if (header.Length != 16 || header[5] != 4)
            return null;
        uint length = U32(header, 12);
        if (length is 0 or > 180 || address > uint.MaxValue - 16)
            return null;
        var bytes = ReadBytes(address + 16, (int)length);
        if (bytes.Length != length)
            return null;
        string key = System.Text.Encoding.UTF8.GetString(bytes);
        if (keys.Count < 2048)
            keys[address] = key;
        return key;
    }

    private static bool Number(Dictionary<string, ulong>? values, string key, int min, int max, out int number)
    {
        number = 0;
        if (values?.TryGetValue(key, out ulong bits) != true)
            return false;
        double value = BitConverter.Int64BitsToDouble((long)bits);
        if (value < min || value > max || value != Math.Truncate(value))
            return false;
        number = (int)value;
        return true;
    }

    private static bool Pointer(Dictionary<string, ulong>? values, string key, uint tag, out uint address)
    {
        address = 0;
        if (values?.TryGetValue(key, out ulong bits) != true || (uint)(bits >> 32) != tag)
            return false;
        address = (uint)bits;
        return address >= 0x10000;
    }

    private byte[] ReadBytes(uint address, int count)
    {
        if (address < 0x10000)
            return [];
        var bytes = new byte[count];
        return ReadProcessMemory(handle, (nint)address, bytes, (nuint)count, out nuint read) && read == (nuint)count
            ? bytes : [];
    }

    private static IEnumerable<(uint Address, int Count)> Scan(SafeProcessHandle handle, byte[] buffer)
    {
        const ulong limit = 1UL << 32;
        for (ulong address = 0x10000; address < limit;)
        {
            if (VirtualQueryEx(handle, (nint)address, out var region, (nuint)Marshal.SizeOf<MemoryRegion>()) == 0)
                yield break;
            ulong start = (ulong)region.Base;
            ulong end = Math.Min(limit, start + region.Size);
            if (end <= address)
                yield break;
            address = end;
            if (region.State != 0x1000 || region.Type != 0x20000 || (region.Protect & 0x101) != 0)
                continue;
            for (ulong part = start; part < end; part += (uint)buffer.Length - 32)
            {
                int count = (int)Math.Min((ulong)buffer.Length, end - part);
                ReadProcessMemory(handle, (nint)part, buffer, (nuint)count, out nuint read);
                if (read != 0)
                    yield return ((uint)part, (int)read);
            }
        }
    }

    private static uint U32(ReadOnlySpan<byte> data, int offset) => BinaryPrimitives.ReadUInt32LittleEndian(data[offset..]);

    public void Dispose() => handle.Dispose();

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryRegion
    {
        internal nint Base, AllocationBase;
        internal uint AllocationProtect, Alignment;
        internal ulong Size;
        internal uint State, Protect, Type, Tail;
    }

    [DllImport("kernel32.dll")]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, int processId);

    [DllImport("kernel32.dll")]
    private static extern bool ReadProcessMemory(SafeProcessHandle process, nint address,
        [Out] byte[] buffer, nuint size, out nuint read);

    [DllImport("kernel32.dll")]
    private static extern nuint VirtualQueryEx(SafeProcessHandle process, nint address, out MemoryRegion region, nuint size);
}
