using System;
using System.Diagnostics;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32.SafeHandles;

namespace WhereAreWe.EyeOfTheBeholder
{
    internal sealed class ScummVmLivePosition : IEobLiveSession
    {
        // Official Windows x64 build of ScummVM 2026.4.0. The executable hash
        // binds the addresses to this layout, and each vtable identifies its game.
        private const string SupportedHash = "9ACC778864AC4964F2366A7B501DF3DED8D8C340A786DAF0FE40116FE3C688B6";
        private const int EngineAddress = 0x76A9DB8;
        private const int EobVtable = 0x6A14F20;
        private const int DarkMoonVtable = 0x6A11750;
        internal const int DarkMoonLevelCount = 16;
        private const int PositionAddress = 0x420;
        // Kyra's shared play counter is restored from the save header.
        private const int PlaySecondsAddress = 0x278;
        // EoBCoreEngine::_loading in the same fingerprinted build. Set while
        // applying a save and cleared after the new map and clock are ready.
        private const int EobLoadingAddress = 0x32FD;
        private const int SpecialWallTypesPointer = 0x2D8;
        private const int WallFlagsPointer = 0x2E0;
        private const int LevelBlocksPointer = 0x2F0;
        private const int ItemCountAddress = 0x3304;
        private const int ItemArrayPointer = 0x3308;
        private const int ItemNamesPointer = 0x3320;
        private const int ItemNameCountAddress = 0x3328;
        private const int MageNamesPointer = 0x3AE8;
        private const int ClericNamesPointer = 0x3AF0;
        private const int ItemSize = 14;
        private const int MonsterArrayPointer = 0x3400;
        private const int VisibleTilesAddress = 0x42E;
        private const int SceneClipPointer = 0x458;
        private const int QueryAndRead = 0x0410;

        private static readonly object fingerprintLock = new object();
        private static readonly Dictionary<string, bool> fingerprints = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);

        private readonly SafeProcessHandle handle;
        private readonly long imageBase;
        private readonly bool darkMoon;
        private uint? lastMapPlaySeconds;
        private long lastMapEngine;
        private long? lastStableMapRead;
        private readonly EobLoadPulse eobLoad = new EobLoadPulse();
        internal bool HoldPreviousMap { get; private set; }
        public bool MapPlayTimeRewound { get; private set; }
        internal bool MapSaveReloaded { get; private set; }

        private ScummVmLivePosition(SafeProcessHandle handle, long imageBase, bool darkMoon, IntPtr window)
        {
            this.handle = handle;
            this.imageBase = imageBase;
            this.darkMoon = darkMoon;
            OverlayWindow = window;
        }

        internal IntPtr OverlayWindow { get; }
        internal uint OverlayProcessId => handle.IsClosed || handle.IsInvalid ? 0 : GetProcessId(handle);

        [DllImport("kernel32.dll")]
        private static extern uint GetProcessId(SafeProcessHandle process);

        internal static ScummVmLivePosition TryConnect(Process process) => TryConnectGame(process, false);

        internal static ScummVmLivePosition TryConnectDarkMoon(Process process) => TryConnectGame(process, true);

        private static ScummVmLivePosition TryConnectGame(Process process, bool darkMoon)
        {
            if (!Environment.Is64BitProcess)
                return null;

            try
            {
                using (var module = process.MainModule)
                {
                    string fileName;
                    try { fileName = module?.FileName; }
                    // .NET Framework can expose a partially initialized ProcessModule during launch.
                    catch (NullReferenceException) { return null; }
                    if (string.IsNullOrEmpty(fileName) || !IsSupportedExecutable(fileName))
                        return null;

                    var handle = OpenProcess(QueryAndRead, false, process.Id);
                    if (handle.IsInvalid)
                    {
                        handle.Dispose();
                        return null;
                    }

                    return new ScummVmLivePosition(handle, module.BaseAddress.ToInt64(), darkMoon, process.MainWindowHandle);
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (InvalidOperationException) { return null; }
            catch (System.ComponentModel.Win32Exception) { return null; }
        }

        private static bool IsSupportedExecutable(string path)
        {
            var info = new FileInfo(path);
            string key = path + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;
            lock (fingerprintLock)
            {
                if (fingerprints.TryGetValue(key, out bool supported))
                    return supported;

                using (var file = info.OpenRead())
                using (var sha = SHA256.Create())
                {
                    string hash = BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "");
                    supported = String.Equals(hash, SupportedHash, StringComparison.Ordinal);
                    fingerprints[key] = supported;
                    return supported;
                }
            }
        }

        public bool TryRead(out DungeonPosition position) => TryReadPosition(out _, out position);

        public bool TryReadMap(out DungeonPosition position, out DungeonGeometry geometry)
        {
            geometry = null;
            position = null;
            MapPlayTimeRewound = false;
            MapSaveReloaded = false;
            HoldPreviousMap = false;
            if (!TryReadEngine(out long engine))
            {
                eobLoad.Reset();
                return false;
            }
            if (!MayReadEobMap(engine))
                return false;
            if (!TryReadPosition(engine, out position))
                return false;

            uint? playSecondsBefore = ReadMapPlaySeconds(engine);
            var pointers = new byte[8];
            var flags = new byte[DungeonGeometry.WallFlagCount];
            var blocks = new byte[DungeonGeometry.BlockDataSize];

            if (!ReadPointer(engine + WallFlagsPointer, pointers, out long flagAddress)
                || !ReadPointer(engine + LevelBlocksPointer, pointers, out long blockAddress)
                || !TryRead(flagAddress, flags) || !TryRead(blockAddress, blocks))
                return false;

            var features = new byte[DungeonGeometry.WallFlagCount];
            bool hasFeatures = ReadPointer(engine + SpecialWallTypesPointer, pointers, out long featureAddress)
                && TryRead(featureAddress, features);
            if (!TryReadPosition(out long confirmedEngine, out var confirmedPosition) || confirmedEngine != engine)
                return false;
            if (!MayReadEobMap(engine))
                return false;
            // Even EoB I can move or turn within one level while the map is read.
            // Do not publish geometry captured for the old position with the new arrow.
            if (!SameMapSample(position, confirmedPosition, playSecondsBefore, ReadMapPlaySeconds(engine)))
            {
                HoldPreviousMap = CanHoldPreviousMap(lastMapEngine == engine, lastStableMapRead, Environment.TickCount64);
                return false;
            }

            position = confirmedPosition;
            geometry = new DungeonGeometry(blocks, flags, hasFeatures ? features : null, darkMoon: darkMoon,
                nativeBreakableFlags: darkMoon);
            // Do not compare clocks from different engine instances in the emulator.
            if (lastMapEngine != engine)
                lastMapPlaySeconds = null;
            MapSaveReloaded = eobLoad.Complete(engine, Environment.TickCount64);
            lastMapEngine = engine;
            lastStableMapRead = Environment.TickCount64;
            if (playSecondsBefore is uint current)
            {
                MapPlayTimeRewound = lastMapPlaySeconds is uint old && current < old;
                lastMapPlaySeconds = current;
            }
            return true;
        }

        private bool MayReadEobMap(long engine)
        {
            var flag = new byte[1];
            if (TryRead(engine + EobLoadingAddress, flag))
            {
                if (flag[0] == 0) return true;
                if (flag[0] == 1 && lastMapEngine == engine && lastStableMapRead.HasValue)
                    HoldPreviousMap = eobLoad.Observe(engine, Environment.TickCount64);
            }
            return false; // During an in-progress or unconfirmed load, do not mix frames.
        }

        internal sealed class EobLoadPulse
        {
            private long engine;
            private long? begin;
            private const long MaxAge = 5000;

            internal void Reset() { begin = null; engine = 0; }

            internal bool Observe(long current, long now)
            {
                if (engine != current || !begin.HasValue)
                {
                    engine = current;
                    begin = now;
                }
                return now - begin.Value is >= 0 and <= MaxAge;
            }

            internal bool Complete(long current, long now)
            {
                bool reloaded = engine == current && begin.HasValue && now - begin.Value is >= 0 and <= MaxAge;
                Reset();
                return reloaded;
            }
        }

        // A torn sample isn't a lost game. Briefly retain the previous known map
        // without updating it or probing unrelated local games. Never retain it
        // if the engine identity is unknown or the stable sample is already stale.
        internal static bool CanHoldPreviousMap(bool sameEngine, long? stableAt, long now) =>
            sameEngine && stableAt is long previous && now - previous is >= 0 and <= 500;

        internal static bool SameMapSample(DungeonPosition before, DungeonPosition after, uint? beforeSeconds, uint? afterSeconds) =>
            before.Level == after.Level && before.Block == after.Block && before.Facing == after.Facing &&
            beforeSeconds == afterSeconds;

        private uint? ReadMapPlaySeconds(long engine)
        {
            var seconds = new byte[4];
            return TryRead(engine + PlaySecondsAddress, seconds) ? (uint?)BitConverter.ToUInt32(seconds, 0) : null;
        }

        public EobCharacter[] ReadParty()
        {
            if (!TryReadPosition(out long engine, out _))
                return null;

            var pointer = new byte[8];
            var records = new byte[EobCharacter.Count * EobCharacter.NativeSize];
            // EoBCoreEngine initializes this pointer with six native EoBCharacter records.
            if (!ReadPointer(engine + 0x3230, pointer, out long characters) || !TryRead(characters, records)
                || !TryReadPosition(out long confirmedEngine, out _) || confirmedEngine != engine)
                return null;

            return EobCharacter.ReadNative(records);
        }

        public EobPartyDetails ReadPartyDetails(EobCharacter character)
        {
            if (character == null || !TryReadPosition(out long engine, out _))
                return null;

            var details = new EobPartyDetails();
            var count = new byte[4];
            var pointer = new byte[8];
            if (TryRead(engine + ItemCountAddress, count)
                && ReadPointer(engine + ItemArrayPointer, pointer, out long items)
                && ReadPointer(engine + ItemNamesPointer, pointer, out long names))
            {
                int itemCount = BitConverter.ToInt32(count, 0);
                if (itemCount > 0 && itemCount <= short.MaxValue && TryRead(engine + ItemNameCountAddress, count))
                {
                    int nameCount = Math.Min((int)BitConverter.ToUInt16(count, 0), 130);
                    var records = new byte[itemCount * ItemSize];
                    if (TryRead(items, records))
                        ReadInventory(character, records, names, nameCount, details.Inventory);
                }
            }

            if (ReadPointer(engine + MageNamesPointer, pointer, out long mage))
                ReadSpells(character.MageSpells, mage, darkMoon ? 33 : 26, false, details.Spells);
            if (ReadPointer(engine + ClericNamesPointer, pointer, out long cleric))
                ReadSpells(character.ClericSpells, cleric, darkMoon ? 30 : 25, true, details.Spells);

            return TryReadPosition(out long confirmedEngine, out _) && confirmedEngine == engine ? details : null;
        }

        private void ReadInventory(EobCharacter character, byte[] records, long names, int nameCount, List<EobInventoryEntry> inventory)
        {
            var pointer = new byte[8];
            int count = records.Length / ItemSize;
            for (int slot = 0; slot < character.Inventory.Length; slot++)
            {
                int index = character.Inventory[slot];
                var queued = slot == 16 ? new HashSet<int>() : null;
                while (index > 0 && index < count)
                {
                    if (queued != null && !queued.Add(index))
                        break;

                    int record = index * ItemSize;
                    string name = (records[record + 2] & 0x40) != 0
                        ? ReadName(names, records[record + 1], nameCount, 35, pointer) : "";
                    if (name.Length == 0)
                        name = ReadName(names, records[record], nameCount, 35, pointer);
                    if (name.Length > 0)
                        inventory.Add(new EobInventoryEntry(slot, name));
                    if (queued == null)
                        break;
                    index = BitConverter.ToInt16(records, record + 8);
                }
            }
        }

        private void ReadSpells(byte[] prepared, long names, int nameCount, bool cleric, List<EobPreparedSpell> spells)
        {
            var pointer = new byte[8];
            for (int i = 0; i < prepared.Length; i++)
            {
                int id = unchecked((sbyte)prepared[i]);
                if (id == 0 || i % 10 == 9)
                    continue;

                string name = ReadName(names, Math.Abs(id), nameCount, 64, pointer);
                if (name.Length > 0)
                    spells.Add(new EobPreparedSpell(i / 10 + 1, cleric, id > 0, name));
            }
        }

        private string ReadName(long table, int index, int count, int size, byte[] pointer)
        {
            if (index < 0 || index >= count || !ReadPointer(table + index * 8, pointer, out long address))
                return "";

            var buffer = new byte[size];
            return TryRead(address, buffer) ? EobCharacter.DecodeText(buffer, 0, size) : "";
        }

        public EobEncounter[] ReadEncounters(DungeonPosition position, DungeonGeometry geometry)
        {
            if (!TryReadPosition(out long engine, out var before) || !SamePosition(position, before))
                return Array.Empty<EobEncounter>();

            var pointer = new byte[8];
            var tiles = new byte[EobEncounter.SceneTileCount * 2];
            var bounds = new byte[EobEncounter.SceneTileCount * 4];
            var monsters = new byte[EobEncounter.MonsterCount * EobEncounter.MonsterSize];
            if (!ReadPointer(engine + SceneClipPointer, pointer, out long clip)
                || !ReadPointer(engine + MonsterArrayPointer, pointer, out long records)
                || !TryRead(engine + VisibleTilesAddress, tiles) || !TryRead(clip, bounds) || !TryRead(records, monsters)
                || !TryReadPosition(out long confirmedEngine, out var after)
                || confirmedEngine != engine || !SamePosition(before, after))
                return Array.Empty<EobEncounter>();

            return EobEncounter.ReadScene(position, geometry, tiles, bounds, monsters);
        }

        private static bool SamePosition(DungeonPosition first, DungeonPosition second) =>
            first.Level == second.Level && first.Block == second.Block && first.Facing == second.Facing;

        private bool TryReadEngine(out long engine)
        {
            var address = new byte[8];
            return ReadPointer(imageBase + EngineAddress, address, out engine)
                && ReadPointer(engine, address, out long table)
                && table == imageBase + (darkMoon ? DarkMoonVtable : EobVtable);
        }

        private bool TryReadPosition(out long engine, out DungeonPosition position)
        {
            position = null;
            return TryReadEngine(out engine) && TryReadPosition(engine, out position);
        }

        private bool TryReadPosition(long engine, out DungeonPosition position)
        {
            position = null;
            var fields = new byte[6];
            return TryRead(engine + PositionAddress, fields) &&
                DungeonPosition.TryDecode(fields[0], BitConverter.ToUInt16(fields, 2),
                    BitConverter.ToUInt16(fields, 4), out position, darkMoon ? DarkMoonLevelCount : DungeonPosition.LevelCount);
        }

        private bool ReadPointer(long address, byte[] buffer, out long value)
        {
            value = 0;
            if (!TryRead(address, buffer))
                return false;

            value = BitConverter.ToInt64(buffer, 0);
            return value > 0;
        }

        private bool TryRead(long address, byte[] data)
        {
            return ReadProcessMemory(handle, new IntPtr(address), data, (UIntPtr)data.Length, out var count)
                && count.ToUInt64() == (ulong)data.Length;
        }

        public void Dispose() => handle.Dispose();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern SafeProcessHandle OpenProcess(int access, bool inheritHandle, int processId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool ReadProcessMemory(SafeProcessHandle process, IntPtr address, [Out] byte[] buffer,
            UIntPtr size, out UIntPtr bytesRead);
    }
}
