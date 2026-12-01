// ASL test harness for CamelCamel.asl.
//   asl-harness compile  <asl>                       compile every action (C# 5 and latest)
//   asl-harness fixtures <asl> [name-filter]          run the fixture scenarios (no game needed)
//   asl-harness live     <asl> <classinfo.json> <pid> <seconds> [cmd-file]
//                                                     drive the script against a running
//                                                     DISPOSABLE Linux test build of the game
using System.Diagnostics;
using System.Dynamic;
using System.Reflection;
using System.Text.RegularExpressions;
using LiveSplit.ComponentUtil;
using LiveSplit.Model;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

public static class Asl
{
    public static Dictionary<string, (string code, int line)> Parse(string text)
    {
        var res = new Dictionary<string, (string, int)>();
        int i = 0;
        while (i < text.Length)
        {
            if (char.IsWhiteSpace(text[i])) { i++; continue; }
            if (string.CompareOrdinal(text, i, "//", 0, 2) == 0) { i = text.IndexOf('\n', i); if (i < 0) break; continue; }
            if (string.CompareOrdinal(text, i, "/*", 0, 2) == 0) { i = text.IndexOf("*/", i, StringComparison.Ordinal) + 2; continue; }
            var m = Regex.Match(text.Substring(i), @"^(state\s*\([^)]*\)|[A-Za-z_]+)\s*\{");
            if (!m.Success) throw new Exception("ASL parse error at " + i + ": " + text.Substring(i, Math.Min(60, text.Length - i)));
            string name = m.Groups[1].Value.StartsWith("state") ? "state" : m.Groups[1].Value;
            int bodyStart = i + m.Length, depth = 1, j = bodyStart;
            bool inStr = false, inChar = false, inLine = false, inBlock = false, verbatim = false;
            while (j < text.Length && depth > 0)
            {
                char c = text[j], n = j + 1 < text.Length ? text[j + 1] : '\0';
                if (inLine) { if (c == '\n') inLine = false; }
                else if (inBlock) { if (c == '*' && n == '/') { inBlock = false; j++; } }
                else if (inStr) { if (!verbatim && c == '\\') j++; else if (c == '"') { if (verbatim && n == '"') j++; else inStr = false; } }
                else if (inChar) { if (c == '\\') j++; else if (c == '\'') inChar = false; }
                else if (c == '/' && n == '/') inLine = true;
                else if (c == '/' && n == '*') inBlock = true;
                else if (c == '"') { inStr = true; verbatim = j > 0 && text[j - 1] == '@'; }
                else if (c == '\'') inChar = true;
                else if (c == '{') depth++;
                else if (c == '}') depth--;
                j++;
            }
            string body = text.Substring(bodyStart, j - 1 - bodyStart);
            int line = text.Take(bodyStart).Count(ch => ch == '\n') + 1;
            if (res.ContainsKey(name)) throw new Exception("duplicate action " + name);
            res[name] = (body, line);
            i = j;
        }
        return res;
    }

    static List<MetadataReference> _refs;
    static List<MetadataReference> Refs()
    {
        if (_refs != null) return _refs;
        _refs = new List<MetadataReference>();
        foreach (var p in ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator))
            _refs.Add(MetadataReference.CreateFromFile(p));
        _refs.Add(MetadataReference.CreateFromFile(typeof(Asl).Assembly.Location));
        return _refs;
    }

    // Mirrors LiveSplit's ASLMethod template (strict mode avoids C# 6+ in the template itself).
    public static object Compile(string name, string code, int line, LanguageVersion lv, List<string> errors)
    {
        code = code.Replace("return;", "return null;");
        string printDecl = lv == LanguageVersion.CSharp5 ? "private void print(string s) { Log.Info(s); }" : "private void print(string s) => Log.Info(s);";
        string source = "using System;\nusing System.Buffers;\nusing System.Collections.Generic;\nusing System.Diagnostics;\nusing System.Dynamic;\nusing System.IO;\nusing System.Linq;\nusing System.Reflection;\nusing System.Text;\nusing System.Text.Json;\nusing System.Text.Json.Nodes;\nusing System.Text.RegularExpressions;\nusing System.Threading;\nusing System.Windows.Forms;\nusing LiveSplit.ComponentUtil;\nusing LiveSplit.Model;\nusing LiveSplit.Options;\n"
            + "public class CompiledScript\n{\n    public string version;\n    public double refreshRate;\n    " + printDecl + "\n"
            + "    public dynamic Execute(LiveSplitState timer, dynamic old, dynamic current, dynamic vars, Process game, dynamic settings)\n    {\n"
            + "        var memory = game;\n        var modules = game != null ? game.ModulesWow64Safe() : null;\n"
            + "#line " + line + "\n" + code + ";\n#line default\n        return null;\n    }\n}\n"
            + "namespace System.Windows.Forms { internal class __Shim {} }\n";
        var tree = CSharpSyntaxTree.ParseText(source, new CSharpParseOptions(lv));
        var comp = CSharpCompilation.Create("ASL_" + name + "_" + Guid.NewGuid().ToString("N"), new[] { tree }, Refs(),
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, optimizationLevel: OptimizationLevel.Debug, allowUnsafe: true));
        using var ms = new MemoryStream();
        var res = comp.Emit(ms);
        foreach (var d in res.Diagnostics)
        {
            if (d.Severity == DiagnosticSeverity.Error)
                errors.Add($"[{name}] {d.Id} line {d.Location.GetMappedLineSpan().StartLinePosition.Line + 1}: {d.GetMessage()}");
            else if (d.Severity == DiagnosticSeverity.Warning && d.Id != "CS0649" && d.Id != "CS8019" && d.Id != "CS0168" && d.Id != "CS0162")
                errors.Add($"[{name}] warning {d.Id} line {d.Location.GetMappedLineSpan().StartLinePosition.Line + 1}: {d.GetMessage()}");
        }
        if (!res.Success) return null;
        return Activator.CreateInstance(Assembly.Load(ms.ToArray()).GetType("CompiledScript"));
    }

    public static Dictionary<string, object> CompileAll(string path, LanguageVersion lv, List<string> errors)
    {
        var blocks = Parse(File.ReadAllText(path));
        if (!blocks.ContainsKey("startup")) throw new Exception("no startup");
        var load = new Regex(@"Assembly\.Load\(File\.ReadAllBytes\(""Components/asl-help""\)\)\.CreateInstance\(""Unity""\);");
        if (!load.IsMatch(blocks["startup"].code)) throw new Exception("asl-help load line not found");
        blocks["startup"] = (load.Replace(blocks["startup"].code, "/* asl-help provided by the harness */"), blocks["startup"].line);
        var compiled = new Dictionary<string, object>();
        foreach (var kv in blocks)
        {
            if (kv.Key == "state") continue;
            compiled[kv.Key] = Compile(kv.Key, kv.Value.code, kv.Value.line, lv, errors);
        }
        return compiled;
    }
}

// Emulates LiveSplit's ASLScript.DoUpdate ordering and the TimerModel actions.
public class Runner
{
    public Dictionary<string, object> M;
    public dynamic Vars = new ExpandoObject();
    public SettingsStub Settings = new SettingsStub();
    public LiveSplitState Timer = new LiveSplitState();
    public ExpandoObject Current = new ExpandoObject();
    public Process Game;
    public TimeSpan? GameTime;
    public bool BasicStart = true, BasicSplit = true, BasicReset = true;
    public int Starts, Resets, TickNo;
    public readonly List<(int index, double time, string how)> Splits = new();
    public readonly List<string> Events = new();
    public bool Verbose;

    public Runner(Dictionary<string, object> compiled)
    {
        M = compiled;
        Timer.SkipHook = i => { Splits.Add((i, -1, "autoskip")); Note($"AUTOSKIP segment {i + 1}"); };
    }

    public dynamic Run(string name)
    {
        if (!M.TryGetValue(name, out var o) || o == null) return null;
        try { return ((dynamic)o).Execute(Timer, Current, Current, Vars, Game, Settings); }
        catch (Exception e)
        {
            var b = e.GetBaseException();
            throw new Exception($"runtime exception in '{name}': {b.GetType().Name}: {b.Message}\n{b.StackTrace}");
        }
    }

    void Note(string s) { Events.Add($"t{TickNo}: {s}"); if (Verbose) Console.WriteLine("    >> " + s); }

    public void Start()
    {
        Timer.CurrentPhase = TimerPhase.Running; Timer.CurrentSplitIndex = 0; GameTime = TimeSpan.Zero; Starts++;
        Note("START"); Run("onStart");
    }
    public void Split(string how)
    {
        Splits.Add((Timer.CurrentSplitIndex, GameTime.HasValue ? GameTime.Value.TotalSeconds : -1, how));
        Note($"SPLIT {how} segment {Timer.CurrentSplitIndex + 1} at {GameTime}");
        Timer.CurrentSplitIndex++;
        if (Timer.CurrentSplitIndex >= Timer.Run.Count) { Timer.CurrentPhase = TimerPhase.Ended; Note("RUN ENDED"); }
        Run("onSplit");
    }
    public void Reset()
    {
        Timer.CurrentPhase = TimerPhase.NotRunning; Timer.CurrentSplitIndex = -1; GameTime = null; Resets++;
        Note("RESET"); Run("onReset");
    }
    public void Skip()
    {
        if (Timer.CurrentPhase != TimerPhase.Running || Timer.CurrentSplitIndex >= Timer.Run.Count - 1) throw new Exception("cannot skip");
        Splits.Add((Timer.CurrentSplitIndex, -1, "skip")); Note($"SKIP segment {Timer.CurrentSplitIndex + 1}"); Timer.CurrentSplitIndex++;
    }
    public void Undo()
    {
        if (Timer.CurrentSplitIndex <= 0) throw new Exception("cannot undo");
        if (Timer.CurrentPhase == TimerPhase.Ended) Timer.CurrentPhase = TimerPhase.Running;
        Timer.CurrentSplitIndex--;
        int at = Splits.FindLastIndex(s => s.index == Timer.CurrentSplitIndex);
        if (at >= 0) Splits.RemoveAt(at);
        Note($"UNDO back to segment {Timer.CurrentSplitIndex + 1}");
    }

    // one LiveSplit update tick (ASLScript.DoUpdate)
    public void Tick()
    {
        TickNo++;
        var upd = Run("update");
        if (upd is bool ub && !ub) return;
        if (Timer.CurrentPhase == TimerPhase.Running || Timer.CurrentPhase == TimerPhase.Paused)
        {
            Run("isLoading");
            var gt = Run("gameTime");
            if (gt != null) GameTime = (TimeSpan)gt;
            var rs = Run("reset");
            if (rs is bool rb && rb) { if (BasicReset) Reset(); }
            else
            {
                var sp = Run("split");
                if (sp is bool sb && sb && BasicSplit) Split("auto");
            }
        }
        if (Timer.CurrentPhase == TimerPhase.NotRunning)
        {
            var st = Run("start");
            if (st is bool b2 && b2 && BasicStart) Start();
        }
    }
}

public static class Program
{
    public static int Main(string[] args)
    {
        if (args.Length < 2) { Console.WriteLine("usage: asl-harness compile|fixtures|live <asl> ..."); return 2; }
        string mode = args[0], asl = args[1];
        if (mode == "compile")
        {
            int bad = 0;
            foreach (var lv in new[] { LanguageVersion.CSharp5, LanguageVersion.Latest })
            {
                var errors = new List<string>();
                var c = Asl.CompileAll(asl, lv, errors);
                bool ok = c.Values.All(v => v != null);
                Console.WriteLine($"compile {lv}: {(ok ? "OK" : "FAILED")} ({c.Count} actions: {string.Join(", ", c.Keys)})");
                foreach (var e in errors) Console.WriteLine("  " + e);
                if (!ok || errors.Any(e => !e.Contains("warning"))) bad++;
            }
            return bad == 0 ? 0 : 1;
        }
        if (mode == "fixtures") return Fixtures.RunAll(asl, args.Length > 2 ? args[2] : null);
        if (mode == "live") return Live.Run(asl, args[2], int.Parse(args[3]), double.Parse(args[4]), args.Length > 5 ? args[5] : null);
        Console.WriteLine("unknown mode " + mode);
        return 2;
    }
}
