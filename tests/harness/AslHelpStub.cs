// Stand-in for just-ero's asl-help "Unity" helper.
//  - Fixture mode: only the members startup touches; TryLoad is stored, never run.
//  - Live mode: emulates the Mono lookups from a class-info JSON captured from the
//    running Linux test build (class addresses, static-field addresses, field offsets),
//    with asl-help's Pointer<T> dereference semantics.
using System.Diagnostics;
using System.Text.Json;
using LiveSplit.ComponentUtil;

public interface IWatch { object Value { get; } void Update(Process p); }

public class PtrEmu<T> : IWatch where T : unmanaged
{
    readonly long _base; readonly int[] _off;
    public object Value { get; private set; } = default(T);
    public PtrEmu(long b, int[] off) { _base = b; _off = off; }
    public void Update(Process p)
    {
        long d = _base;
        foreach (var o in _off)
        {
            d = (long)p.ReadPointer((IntPtr)d);
            if (d == 0) { Value = default(T); return; }
            d += o;
        }
        Value = p.ReadValue<T>((IntPtr)d);
    }
}

public class MonoClassEmu
{
    public string Name = "";
    public IntPtr Address;
    public IntPtr Static;
    public Dictionary<string, int> Fields = new();
    public int this[string f] => Fields.TryGetValue(f, out var o) ? o
        : throw new KeyNotFoundException($"Field '{f}' was not present in '{Name}'.");
    public PtrEmu<T> Make<T>(string staticField, params int[] offsets) where T : unmanaged
    {
        if (Static == IntPtr.Zero) throw new InvalidOperationException($"Address to static fields for class {Name} was 0.");
        return new PtrEmu<T>((long)Static + this[staticField], offsets);
    }
}

public class MonoEmu
{
    readonly Dictionary<string, MonoClassEmu> _classes = new();
    public MonoEmu(string jsonPath)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(jsonPath));
        foreach (var c in doc.RootElement.EnumerateObject())
        {
            var mc = new MonoClassEmu
            {
                Name = c.Name,
                Address = (IntPtr)c.Value.GetProperty("address").GetInt64(),
                Static = (IntPtr)c.Value.GetProperty("static").GetInt64(),
            };
            foreach (var f in c.Value.GetProperty("fields").EnumerateObject())
                mc.Fields[f.Name] = f.Value.ValueKind == JsonValueKind.Number ? f.Value.GetInt32() : 0;
            _classes[c.Name] = mc;
        }
    }
    public MonoClassEmu this[string name] => _classes.TryGetValue(name, out var c) ? c : throw new KeyNotFoundException("class not found: " + name);
}

public class AslHelpStub
{
    public string GameName { get; set; } = "";
    public bool LoadSceneManager { get; set; } = true;
    public int AlertCalls;
    public void AlertGameTime() { AlertCalls++; }
    public Func<dynamic, bool> TryLoad { get; set; }

    // live mode
    public Process Game;
    public MonoEmu Mono;
    public IDictionary<string, object> Current;
    readonly Dictionary<string, IWatch> _watchers = new();
    bool _loaded; DateTime _next = DateTime.MinValue;
    public object this[string name] { get => _watchers[name]; set => _watchers[name] = (IWatch)value; }

    // same contract as asl-help's injected update prologue
    public bool LoadedAndMapped()
    {
        if (!_loaded && DateTime.Now >= _next && TryLoad != null)
        {
            try { _loaded = TryLoad(Mono); Console.WriteLine("      [asl-help] TryLoad -> " + _loaded); }
            catch (Exception e) { Console.WriteLine("      [asl-help] TryLoad threw: " + e.GetBaseException().Message); _next = DateTime.Now.AddSeconds(1); }
        }
        if (!_loaded) return false;
        foreach (var kv in _watchers) { kv.Value.Update(Game); Current[kv.Key] = kv.Value.Value; }
        return true;
    }
}
