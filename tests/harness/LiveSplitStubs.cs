// Minimal stand-ins for the LiveSplit types an ASL script touches.
// LiveSplit.ComponentUtil memory access is backed by Linux /proc/<pid>/mem (opened
// read-only) so the real script can also run against the game's Linux build ("live" mode).
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LiveSplit.Model
{
    public enum TimerPhase { NotRunning, Running, Ended, Paused }
    public enum TimingMethod { RealTime, GameTime }

    public class RunStub
    {
        public int Count { get; set; }
        public RunStub(int count) { Count = count; }
    }

    public class LiveSplitState
    {
        public TimerPhase CurrentPhase { get; set; } = TimerPhase.NotRunning;
        public TimingMethod CurrentTimingMethod { get; set; } = TimingMethod.GameTime;
        public int CurrentSplitIndex { get; set; } = -1;
        public RunStub Run { get; set; } = new RunStub(7);
        // harness only: called with the skipped segment index when a TimerModel skips
        public System.Action<int> SkipHook;
    }

    // Same rules as LiveSplit.Model.TimerModel.SkipSplit (LiveSplit 1.8.x): only while
    // running or paused, and never the last segment.
    public class TimerModel
    {
        public LiveSplitState CurrentState { get; set; }
        public void SkipSplit()
        {
            var s = CurrentState;
            if ((s.CurrentPhase == TimerPhase.Running || s.CurrentPhase == TimerPhase.Paused) && s.CurrentSplitIndex < s.Run.Count - 1)
            {
                s.CurrentSplitIndex++;
                if (s.SkipHook != null) s.SkipHook(s.CurrentSplitIndex - 1);
            }
        }
    }
}

namespace LiveSplit.Options
{
    public static class Log
    {
        public static bool Quiet;
        public static readonly List<string> Lines = new();
        public static void Info(string s) { Lines.Add(s); if (!Quiet) Console.WriteLine("      [print] " + s); }
        public static void Error(object o) { Console.WriteLine("      [error] " + o); }
    }
}

namespace LiveSplit.ComponentUtil
{
    [Flags]
    public enum MemPageProtect : uint
    {
        PAGE_NOACCESS = 0x01, PAGE_READONLY = 0x02, PAGE_READWRITE = 0x04, PAGE_WRITECOPY = 0x08,
        PAGE_EXECUTE = 0x10, PAGE_EXECUTE_READ = 0x20, PAGE_EXECUTE_READWRITE = 0x40, PAGE_EXECUTE_WRITECOPY = 0x80,
        PAGE_GUARD = 0x100, PAGE_NOCACHE = 0x200, PAGE_WRITECOMBINE = 0x400,
    }
    public enum MemPageState : uint { MEM_COMMIT = 0x1000, MEM_RESERVE = 0x2000, MEM_FREE = 0x10000 }
    public enum MemPageType : uint { MEM_PRIVATE = 0x20000, MEM_MAPPED = 0x40000, MEM_IMAGE = 0x1000000 }

    [StructLayout(LayoutKind.Sequential)]
    public struct MemoryBasicInformation
    {
        public IntPtr BaseAddress;
        public IntPtr AllocationBase;
        public MemPageProtect AllocationProtect;
        public UIntPtr RegionSize;
        public MemPageState State;
        public MemPageProtect Protect;
        public MemPageType Type;
    }

    public static class ExtensionMethods
    {
        static readonly Dictionary<int, FileStream> _mem = new();
        static readonly object _lock = new();
        public static long Reads;

        static FileStream Mem(Process p)
        {
            if (!_mem.TryGetValue(p.Id, out var fs))
            {
                fs = new FileStream($"/proc/{p.Id}/mem", FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1, false);
                _mem[p.Id] = fs;
            }
            return fs;
        }

        static bool Read(Process p, long addr, byte[] buf, int count)
        {
            if (addr <= 0) return false;
            try
            {
                lock (_lock)
                {
                    var fs = Mem(p);
                    fs.Seek(addr, SeekOrigin.Begin);
                    int got = 0;
                    while (got < count)
                    {
                        int r = fs.Read(buf, got, count - got);
                        if (r <= 0) return false;
                        got += r;
                    }
                    Reads++;
                    return true;
                }
            }
            catch { return false; }
        }

        public static bool Is64Bit(this Process process) => true;
        public static object ModulesWow64Safe(this Process p) => null;

        public static T ReadValue<T>(this Process process, IntPtr addr, T default_ = default) where T : struct
        {
            int size = Marshal.SizeOf<T>();
            var buf = new byte[size];
            if (!Read(process, (long)addr, buf, size)) return default_;
            var h = GCHandle.Alloc(buf, GCHandleType.Pinned);
            try { return Marshal.PtrToStructure<T>(h.AddrOfPinnedObject()); } finally { h.Free(); }
        }

        public static byte[] ReadBytes(this Process process, IntPtr addr, int count)
        {
            var buf = new byte[count];
            return Read(process, (long)addr, buf, count) ? buf : null;
        }

        public static IntPtr ReadPointer(this Process process, IntPtr addr, IntPtr default_ = default)
        {
            var buf = new byte[8];
            return Read(process, (long)addr, buf, 8) ? (IntPtr)BitConverter.ToInt64(buf, 0) : default_;
        }

        // /proc/pid/maps -> Windows-like pages. Anonymous/[heap] mappings ~ MEM_PRIVATE.
        public static IEnumerable<MemoryBasicInformation> MemoryPages(this Process process, bool all = false)
        {
            var list = new List<MemoryBasicInformation>();
            foreach (var line in File.ReadAllLines($"/proc/{process.Id}/maps"))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                var range = parts[0].Split('-');
                long lo = Convert.ToInt64(range[0], 16), hi = Convert.ToInt64(range[1], 16);
                string perms = parts[1];
                string path = parts.Length > 5 ? parts[5] : "";
                bool priv = path == "" || path == "[heap]" || path.StartsWith("[anon");
                if (!all && !priv) continue;
                if (path.StartsWith("[v")) continue;
                uint prot;
                bool r = perms[0] == 'r', w = perms[1] == 'w', x = perms[2] == 'x';
                if (!r) prot = 0x01;
                else if (x) prot = w ? 0x40u : 0x20u;
                else prot = w ? 0x04u : 0x02u;
                list.Add(new MemoryBasicInformation
                {
                    BaseAddress = (IntPtr)lo, AllocationBase = (IntPtr)lo, RegionSize = (UIntPtr)(ulong)(hi - lo),
                    State = MemPageState.MEM_COMMIT, Protect = (MemPageProtect)prot, AllocationProtect = (MemPageProtect)prot,
                    Type = priv ? MemPageType.MEM_PRIVATE : MemPageType.MEM_MAPPED,
                });
            }
            return list;
        }
    }
}

// settings object: acts as ASLSettingsBuilder in startup and ASLSettingsReader elsewhere
public class SettingsStub
{
    public readonly Dictionary<string, bool> Values = new();
    public readonly List<string> Ids = new();
    public void Add(string id, bool def = true, string desc = null, string parent = null)
    {
        if (Values.ContainsKey(id)) throw new InvalidOperationException("duplicate setting " + id);
        Values[id] = def; Ids.Add(id);
    }
    public void SetToolTip(string id, string text)
    {
        if (!Values.ContainsKey(id)) throw new KeyNotFoundException("tooltip for unknown setting " + id);
    }
    public bool this[string id] => Values.TryGetValue(id, out var v) ? v : throw new KeyNotFoundException("setting " + id);
}
