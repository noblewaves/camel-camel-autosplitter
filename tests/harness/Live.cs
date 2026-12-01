// Live mode (Linux, read-only): runs the real script against a running copy of the
// game's Linux build, with asl-help emulated from a class-info JSON. It only READS the
// game's memory, like the autosplitter itself. Optional commands in <cmd-file> drive
// LiveSplit by hand:
//   split|skip|undo|reset|start   manual LiveSplit actions
using System.Diagnostics;
using System.Dynamic;
using LiveSplit.ComponentUtil;
using LiveSplit.Model;
using Microsoft.CodeAnalysis.CSharp;

public static class Live
{
    public static int Run(string asl, string classJson, int pid, double seconds, string cmdFile)
    {
        var errors = new List<string>();
        var compiled = Asl.CompileAll(asl, LanguageVersion.CSharp5, errors);
        foreach (var e in errors) Console.WriteLine("  " + e);
        if (compiled.Values.Any(v => v == null)) { Console.WriteLine("COMPILE FAILED"); return 1; }

        var game = Process.GetProcessById(pid);
        var r = new Runner(compiled) { Game = game, Verbose = true };
        var helper = new AslHelpStub { Game = game, Mono = new MonoEmu(classJson), Current = (IDictionary<string, object>)r.Current };
        r.Vars.Helper = helper;
        r.Run("startup");
        r.Settings.Values["debug_log"] = true;
        // optional overrides, e.g. CC_SETTINGS="pickaxe=0,trowel=0" CC_SEGMENTS=5
        foreach (var kv in (Environment.GetEnvironmentVariable("CC_SETTINGS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = kv.Split('=');
            r.Settings.Values[parts[0]] = parts[1] == "1";
        }
        if (int.TryParse(Environment.GetEnvironmentVariable("CC_SEGMENTS"), out var segs)) r.Timer.Run = new RunStub(segs);
        r.Run("init");
        Console.WriteLine("init done; version=" + ((dynamic)compiled["init"]).version);
        // The Linux builds' Assembly-CSharp.dll hashes differ from the Windows ones the
        // script knows; CC_BUILD=v2 (etc.) applies that build's profile for a live test.
        var forced = Environment.GetEnvironmentVariable("CC_BUILD");
        if (!string.IsNullOrEmpty(forced))
        {
            r.Vars.Build = forced;
            r.Vars.BossFight = !((HashSet<string>)r.Vars.NoBossFight).Contains(forced);
            Console.WriteLine("build profile forced to " + forced + " (boss fight: " + r.Vars.BossFight + ")");
        }

        var sw = Stopwatch.StartNew();
        double lastStatus = -10;
        while (sw.Elapsed.TotalSeconds < seconds)
        {
            if (game.HasExited) { Console.WriteLine("game exited"); r.Run("exit"); break; }
            if (cmdFile != null && File.Exists(cmdFile))
            {
                var lines = File.ReadAllLines(cmdFile);
                File.Delete(cmdFile);
                foreach (var l in lines) Command(l.Trim(), r, game, helper);
            }
            if (helper.LoadedAndMapped()) r.Tick();
            if (sw.Elapsed.TotalSeconds - lastStatus >= 5)
            {
                lastStatus = sw.Elapsed.TotalSeconds;
                var c = (IDictionary<string, object>)r.Current;
                string Get(string k) => c.TryGetValue(k, out var v) ? (v is IntPtr ip ? "0x" + ip.ToString("X") : v?.ToString() ?? "null") : "-";
                Console.WriteLine($"  [status {sw.Elapsed.TotalSeconds,6:F1}s] LS={r.Timer.CurrentPhase}/{r.Timer.CurrentSplitIndex} GT={r.GameTime} timer={Get("timerPtr")} state={Get("timerState")} igt={Get("igt")} lta={Get("fadeLta")} reads={ExtensionMethods.Reads}");
            }
            Thread.Sleep(15);
        }
        Console.WriteLine("SPLITS: " + string.Join(" | ", r.Splits.Select(s => $"{s.index}:{s.how}@{s.time:F3}")));
        return 0;
    }

    static void Command(string cmd, Runner r, Process game, AslHelpStub helper)
    {
        if (cmd.Length == 0) return;
        var p = cmd.Split(' ');
        Console.WriteLine("=== COMMAND: " + cmd);
        try
        {
            switch (p[0])
            {
                case "split": r.Split("manual"); break;
                case "skip": r.Skip(); break;
                case "undo": r.Undo(); break;
                case "reset": r.Reset(); break;
                case "start": r.Start(); break;
            }
        }
        catch (Exception e) { Console.WriteLine("    command failed: " + e.Message); }
    }
}
