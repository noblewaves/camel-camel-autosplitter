// Live mode: runs the real script against a running DISPOSABLE Linux test copy of the
// game, with asl-help emulated from a class-info JSON. Optional commands in <cmd-file>
// simulate game events by writing to that test copy's memory (never the user's game):
//   owner pickaxe|trowel   set Item.Owner on the first tracked item of that kind
//   bossphase <n>          set EvilCamelFight.currentPhase
//   timerstate <n>         set Timer.state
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
            dynamic v = r.Vars;
            int[] off = v.Off;
            switch (p[0])
            {
                case "owner":
                    {
                        int kind = p[1] == "pickaxe" ? 1 : 2;
                        var items = (List<KeyValuePair<long, int>>)v.Items;
                        var target = items.FirstOrDefault(kv => kv.Value == kind);
                        if (target.Key == 0) { Console.WriteLine("    no tracked item of that kind"); break; }
                        long timerObj = (long)(IntPtr)((IDictionary<string, object>)r.Current)["timerPtr"];   // any non-null object pointer
                        ExtensionMethods.Write(game, target.Key + off[0], BitConverter.GetBytes(timerObj));
                        Console.WriteLine($"    wrote Owner at 0x{target.Key + off[0]:X}");
                        break;
                    }
                case "bossphase":
                    ExtensionMethods.Write(game, (long)v.Boss + off[5], BitConverter.GetBytes(int.Parse(p[1])));
                    break;
                case "timerstate":
                    {
                        long tp = (long)(IntPtr)((IDictionary<string, object>)r.Current)["timerPtr"];
                        ExtensionMethods.Write(game, tp + helper.Mono["Timer"]["state"], BitConverter.GetBytes(int.Parse(p[1])));
                        break;
                    }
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
