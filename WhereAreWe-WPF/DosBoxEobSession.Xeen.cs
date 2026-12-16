#nullable enable
using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32.SafeHandles;
using WhereAreWe.Wpf;

namespace WhereAreWe.EyeOfTheBeholder;

internal sealed partial class DosBoxEobSession
{
    internal sealed class XeenDosSession(SafeProcessHandle handle, IntPtr window, long signatureAddress, int shift, bool cd, string processKey, XeenSaveObserver? checkpoints) : IEobLiveSession
    {
        private static readonly Regex Caption = new(@"^DOSBox 0\.74-(?:3|2\.1),.*\bProgram:\s+XEEN(?:\.EXE)?\s*$",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        private const string StockDosBoxHash = "DCFD46FA521F5CE89DCE3BF026056F3A1D15533F80321EE887403E30D7949F5E";
        private const string GogDosBoxHash = "8A7A7FEDD222BF985B51191000557F9EE2FFB033BE02C6C59594DBBEC013CD41";
        // DOS layout markers and field offsets adapted from Eric VanHeest's
        // WhereAreWe / the German DOS profile of its MIT-licensed fork.
        internal static ReadOnlySpan<byte> GameMarker => "Spielmodus w&hlen\0maze.nam"u8;
        private static readonly byte[] Signature = Convert.FromHexString("FFCB56969285C07402F7E3E30591F7E6");
        private const int Start = 315479;
        private const int Party = 351412 - Start, Mode = 329712 - Start, Side = 329276 - Start;
        private const int PoseBytes = 20, CdShift = 3152, CdMarker = 814645, CdMenuMarker = 318256,
            CdMode = 332816 - Start - CdShift, CdSide = 332378 - Start - CdShift;
        internal const int SampleLength = Party + PoseBytes;
        private static readonly int[] Rows = [339188 - Start,340972 - Start,340080 - Start,343648 - Start];
        private readonly byte[] sample = new byte[SampleLength], verify = new byte[SampleLength];

        internal string ProcessKey => processKey;
        internal IntPtr OverlayWindow => window;
        internal uint OverlayProcessId => handle.IsClosed || handle.IsInvalid ? 0 : GetProcessId(handle);
        internal bool CurrentProgramIsXeen => HasCaption(window);
        internal bool CanObserveSaves => checkpoints != null;
        internal XeenSaveObserver.Receipt? PollCheckpoint() =>
            checkpoints?.Poll(sample.AsSpan(Party, 14), sample[cd ? CdSide : Side], Environment.TickCount64);

        private readonly byte[] contextMode = new byte[2], contextText = new byte[640], contextPose = new byte[14], contextSide = new byte[1];
        internal bool TryReadContextHelp(out XeenContextHelp.Selection? selection)
        {
            selection = null;
            long modeAddress = signatureAddress + Start + shift + (cd ? CdMode : Mode);
            if (!HasCaption(window) || (!cd && shift != 329) || !Read(handle,modeAddress,contextMode)) return false;
            int mode = U16(contextMode);
            if (mode is not (0x1a32 or 0x196c or 0x1bcc)) return false;
            long start = signatureAddress + Start + shift;
            if (mode == 0x1bcc && (!Read(handle,start + Party,contextPose) ||
                !Read(handle,start + (cd ? CdSide : Side),contextSide))) return false;
            int textAddress = cd ? (mode == 0x1bcc ? 362040 : 337770) : 334990;
            if (!Read(handle,signatureAddress + textAddress,contextText) ||
                !Read(handle,modeAddress,contextMode) || U16(contextMode) != mode) return false;
            selection = mode == 0x1bcc ? XeenContextHelp.ReadOffer(mode,cd,contextSide[0],contextPose,contextText)
                : XeenContextHelp.ReadSpell(mode,contextText);
            return mode != 0x1bcc || selection != null;
        }
        private static bool HasCaption(IntPtr target)
        {
            var title = new StringBuilder(256);
            return target != IntPtr.Zero && GetWindowText(target,title,title.Capacity) > 0 && Caption.IsMatch(title.ToString());
        }

        internal static XeenDosSession? Connect(Process candidate)
        {
            if (!Environment.Is64BitProcess || !candidate.ProcessName.Equals("dosbox",StringComparison.OrdinalIgnoreCase)) return null;
            SafeProcessHandle? access = null;
            try
            {
                IntPtr window = candidate.MainWindowHandle;
                if (!HasCaption(window) || candidate.MainModule?.FileName is not string path) return null;
                using (var executable = File.OpenRead(path))
                {
                    if (executable.Length is not (3745792 or 3802624)) return null;
                    string digest = Convert.ToHexString(SHA256.HashData(executable));
                    if (digest is not (StockDosBoxHash or GogDosBoxHash)) return null;
                }
                access = OpenProcess(QueryAndRead,false,candidate.Id);
                if (access.IsInvalid || Find(access) is not { } found) return null;
                var started = candidate.StartTime.ToUniversalTime();
                string? folder = XeenSaveObserver.Locate(path, found.Cd);
                var session = new XeenDosSession(access,window,found.Address,found.Shift,found.Cd,
                    $"{candidate.Id}:{started.Ticks}:{path}", folder == null ? null : new(folder, found.Cd, started));
                access = null;
                return session;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException or Win32Exception) { return null; }
            finally { access?.Dispose(); }
        }

        private static (long Address, int Shift, bool Cd)? Find(SafeProcessHandle process)
        {
            long cursor = 0;
            int budget = 32 * 1024 * 1024;
            (long, int, bool)? result = null;
            var size = new UIntPtr((uint)Marshal.SizeOf<MemoryRegion>());
            while (budget > 0 && VirtualQueryEx(process,(IntPtr)cursor,out var region,size) != UIntPtr.Zero)
            {
                long address = region.BaseAddress.ToInt64(), length = (long)region.RegionSize.ToUInt64();
                if (address + length <= cursor) break;
                cursor = address + length;
                if (region.State != 0x1000 || region.Type != 0x20000 || region.Protect is not (4 or 8) ||
                    length is < 0x60000 or > MaxGuestRegionSize) continue;
                int count = (int)Math.Min(Math.Min(length,0x200000),budget);
                budget -= count;
                var bytes = new byte[count];
                if (!Read(process,address,bytes)) continue;
                for (int offset=0;offset<count;)
                {
                    int hit = bytes.AsSpan(offset).IndexOf(Signature);
                    if (hit < 0) break;
                    int match = offset+hit;
                    offset = match+1;
                    foreach (int candidate in new[] {329,390})
                    {
                        int start = match+Start+candidate;
                        if (start > count-SampleLength ||
                            !Decode(bytes.AsSpan(start,SampleLength),out _,out _)) continue;
                        if (result != null) return null;
                        result = (address+match,candidate,false);
                    }
                    int cdStart = match+Start+CdShift, marker = match+CdMarker;
                    if (marker <= count-4 && cdStart <= count-SampleLength &&
                        bytes.AsSpan(marker,4).SequenceEqual("CD-R"u8) &&
                        bytes.AsSpan(match+CdMenuMarker).StartsWith("Select Game Preference"u8) &&
                        Decode(bytes.AsSpan(cdStart,SampleLength),out _,out _,true))
                    {
                        if (result != null) return null;
                        result = (address+match,CdShift,true);
                    }
                }
            }
            return result;
        }

        public bool TryRead(out DungeonPosition position) => TryReadMap(out position,out _);
        public bool TryReadMap(out DungeonPosition position,out DungeonGeometry geometry)
        {
            position = null!; geometry = null!;
            long address = signatureAddress+Start+shift;
            return HasCaption(window) && Read(handle,address,sample) && Read(handle,address,verify)
                && Stable(sample,verify,cd) && Decode(sample,out position,out geometry,cd);
        }

        private static bool Stable(ReadOnlySpan<byte> a,ReadOnlySpan<byte> b,bool cd)
        {
            int mode=cd ? CdMode : Mode, side=cd ? CdSide : Side;
            if (!a[..GameMarker.Length].SequenceEqual(b[..GameMarker.Length]) ||
                !a.Slice(Party,PoseBytes).SequenceEqual(b.Slice(Party,PoseBytes)) ||
                !a.Slice(mode,2).SequenceEqual(b.Slice(mode,2)) || a[side]!=b[side]) return false;
            foreach (int row in Rows)
                if (!a.Slice(row,892).SequenceEqual(b.Slice(row,892))) return false;
            return true;
        }

        internal static bool Decode(ReadOnlySpan<byte> data,out DungeonPosition position,out DungeonGeometry geometry,bool cd=false)
        {
            position = null!; geometry = null!;
            int mode=cd ? CdMode : Mode, side=cd ? CdSide : Side;
            if (data.Length != SampleLength || (!cd && !data.StartsWith(GameMarker)) ||
                U16(data[mode..]) != 0x19f6 || data[side]>1 || data[Party] is <1 or >6 ||
                data[Party+1] is <1 or >6 || data[Party+1]>data[Party] || data[Party+10]>3 ||
                data[Party+13]==0 || U16(data[(Rows[0]+768)..]) != data[Party+13]) return false;
            var bridge = new byte[XeenSession.RowSize * 9];
            var ids = new HashSet<int>();
            for(int i=0;i<Rows.Length;i++)
            {
                var chunk = data.Slice(Rows[i],892);
                var header = chunk[768..];
                int id = U16(header);
                if (id is <1 or >255 || !ids.Add(id))
                {
                    if(i==0) return false;
                    continue;
                }
                var row = bridge.AsSpan(i*XeenSession.RowSize,XeenSession.RowSize);
                Put(row[XeenSession.Header..],id);
                Put(row[(XeenSession.Header+4)..],U16(header[2..]));
                Put(row[(XeenSession.Header+8)..],U16(header[4..]));
                Put(row[(XeenSession.Header+24)..],(header[13]&128)!=0?0x8000:0);
                Put(row[XeenSession.RuntimeId..],id);
                for (int cell=0;cell<256;cell++)
                {
                    row[cell*4] = chunk[cell*2];
                    row[cell*4+1] = chunk[cell*2+1];
                    row[XeenSession.VisitFlags+cell] = (byte)((header[92+cell/8] >> (7-cell%8)) & 1);
                }
            }
            return XeenSession.DecodeMap(bridge,data[Party+13],data[side],data[Party+11],data[Party+12],
                data[Party+10],out position,out geometry,nativeVisitsAreCurrent:data[Party+19]!=0, confirmPartyVisit:true);
        }

        private static int U16(ReadOnlySpan<byte> bytes) => BinaryPrimitives.ReadUInt16LittleEndian(bytes);
        private static void Put(Span<byte> bytes,int value) => BinaryPrimitives.WriteInt32LittleEndian(bytes,value);
        public EobCharacter[] ReadParty() => [];
        public EobPartyDetails ReadPartyDetails(EobCharacter character) => new();
        public EobEncounter[] ReadEncounters(DungeonPosition position,DungeonGeometry geometry) => [];
        public void Dispose() => handle.Dispose();
    }
}
