// Fixture scenarios: the real script's actions run in LiveSplit's order against a
// scripted game model. Nothing here reads or writes any game process.
using Microsoft.CodeAnalysis.CSharp;
using LiveSplit.Model;

public class GameModel
{
    public bool Valid = true;
    public int Pid = 1000;
    public long Timer = 0x10000100;
    public int State = 0;
    public double Igt = 0;
    public int Loads = 0;
    public double LoadIgt = 0;
    public int Pickaxe = -1, Trowel = -1;
    public long Boss = 0;
    public int BossPhase = -1;

    public Dictionary<string, object> Snap()
    {
        var s = new Dictionary<string, object>();
        s["valid"] = Valid;
        s["pid"] = Pid;
        s["timer"] = Valid ? Timer : 0L;
        s["state"] = Valid ? State : -1;
        s["igt"] = Valid ? Igt : 0.0;
        s["loads"] = Valid ? Loads : 0;
        s["loadIgt"] = LoadIgt;
        s["pickaxe"] = Valid ? Pickaxe : -1;
        s["trowel"] = Valid ? Trowel : -1;
        s["boss"] = Valid && BossPhase >= 0 ? Boss : 0L;
        s["bossPhase"] = Valid && Boss != 0 ? BossPhase : -1;
        return s;
    }
}

public class Scenario
{
    public readonly string Name;
    public readonly Runner R;
    public readonly GameModel G = new GameModel();
    public readonly List<string> Failures = new();
    const double DT = 1.0 / 60.0;

    public Scenario(string name, Dictionary<string, object> compiled, Dictionary<string, bool> settings = null, int segments = 7)
    {
        Name = name;
        R = new Runner(compiled);
        R.Vars.Helper = new AslHelpStub();
        R.Timer.Run = new RunStub(segments);
        R.Run("startup");
        if (settings != null) foreach (var kv in settings) R.Settings.Values[kv.Key] = kv.Value;
        R.Vars.ReadSnapshot = (Func<dynamic, IDictionary<string, object>>)(cur => G.Snap());
    }

    public void Ticks(int n) { for (int i = 0; i < n; i++) { if (G.Valid && G.State == 1) G.Igt += DT; R.Tick(); } }
    public void Expect(bool cond, string what) { if (!cond) Failures.Add(what); }
    public void ExpectSplits(params (int index, double time, string how)[] want)
    {
        var got = R.Splits;
        bool ok = got.Count == want.Length;
        for (int i = 0; ok && i < want.Length; i++)
            ok = got[i].index == want[i].index && got[i].how == want[i].how && (want[i].time < 0 || Math.Abs(got[i].time - Disp(want[i].time)) < 1e-9);
        if (!ok)
            Failures.Add("splits mismatch\n        want: " + string.Join(" | ", want.Select(w => $"{w.index}:{w.how}@{w.time:F3}"))
                + "\n        got:  " + string.Join(" | ", got.Select(w => $"{w.index}:{w.how}@{w.time:F3}")));
    }
    public double GT => R.GameTime.HasValue ? R.GameTime.Value.TotalSeconds : -1;
    // The game's Timer.FormatTime: whole minutes + (int)((elapsed % 60) * 1000) ms, in float.
    public static long DispMs(double t)
    {
        float f = (float)t;
        int minutes = (int)f / 60;
        float seconds = f % 60f;
        float scaled = seconds * 1000f;
        return minutes * 60000L + (int)scaled;
    }
    public static double Disp(double t) => DispMs(t) / 1000.0;
    public bool GTis(double igt) => R.GameTime.HasValue && R.GameTime.Value.Ticks == DispMs(igt) * TimeSpan.TicksPerMillisecond;

    // ---- game actions
    public void Title(long timer) { G.Timer = timer; G.State = 0; G.Igt = 0; G.Loads = 0; G.LoadIgt = 0; G.Pickaxe = -1; G.Trowel = -1; G.Boss = 0; G.BossPhase = -1; }
    public void Play() { G.State = 1; G.Igt = 0; }
    public void LoadStart() { G.State = 2; G.Loads++; G.LoadIgt = G.Igt; G.Pickaxe = -1; G.Trowel = -1; G.Boss = 0; G.BossPhase = -1; }
    public void ItemsFound() { G.Pickaxe = 0; G.Trowel = 0; }
    public void BossAppears(long addr, int phase = 0) { G.Boss = addr; G.BossPhase = phase; }
    public double Now => G.Igt;
}

public static class Fixtures
{
    static Dictionary<string, object> _c;

    public static int RunAll(string asl, string filter)
    {
        var errors = new List<string>();
        _c = Asl.CompileAll(asl, LanguageVersion.CSharp5, errors);
        foreach (var e in errors) Console.WriteLine("  " + e);
        if (_c.Values.Any(v => v == null)) { Console.WriteLine("COMPILE FAILED"); return 1; }
        LiveSplit.Options.Log.Quiet = true;

        var all = new List<(string, Action<Scenario>, Dictionary<string, bool>, int)>
        {
            ("normal_run_all_seven_splits", NormalRun, null, 7),
            ("duplicates_and_arena_reload", DuplicatesAndArenaReload, null, 7),
            ("invalid_reads_never_fabricate", InvalidReads, null, 7),
            ("partial_item_discovery", PartialDiscovery, null, 7),
            ("pause_menu_freezes_game_time", PauseResume, null, 7),
            ("manual_split_skip_undo", ManualSplitSkipUndo, null, 7),
            ("title_reset_on", TitleResetOn, new Dictionary<string, bool> { { "reset_title", true } }, 7),
            ("title_reset_off_default", TitleResetOff, null, 7),
            ("finished_run_is_never_reset", FinishedRunNotReset, new Dictionary<string, bool> { { "reset_title", true }, { "finish", false } }, 7),
            ("process_exit_and_restart_reset_on", ProcessRestartResetOn, new Dictionary<string, bool> { { "reset_title", true } }, 7),
            ("process_exit_and_restart_reset_off", ProcessRestartResetOff, null, 7),
            ("mid_run_attach_overworld", MidRunAttachOverworld, null, 7),
            ("mid_run_attach_in_arena", MidRunAttachArena, null, 7),
            ("arena_split_disabled_six_segments", ArenaDisabled, new Dictionary<string, bool> { { "arena", false } }, 6),
            ("segment_count_mismatch_warns_once", CountMismatch, null, 5),
            ("new_game_run_while_livesplit_ended", FreshWhileEnded, null, 7),
            ("two_phase_edges_in_one_tick", TwoEdgesOneTick, null, 7),
            ("undo_then_fight_restart_no_duplicate", UndoThenRestart, null, 7),
            ("manual_start_before_play_binds", ManualStartBeforePlay, null, 7),
            ("stale_boss_pointer_reuse", StaleBossReuse, null, 7),
            ("start_option_off_then_manual_start", StartOptionOff, null, 7),
            ("splits_only_while_running", NoEventsWhenNotRunning, null, 7),
            ("defaults_and_settings_ids", Defaults, null, 7),
            ("game_time_matches_game_display", GameTimeMatchesDisplay, null, 7),
            // game version v2: no boss fight (the boss starts at the finale)
            ("v2_seven_segments_boss_segments_skipped", V2SevenSegments, null, 7),
            ("v2_boss_seen_at_intro_then_finale", V2IntroThenFinale, null, 7),
            ("v2_four_segment_file", V2FourSegments, null, 4),
            ("v2_undo_into_boss_segment_reskips", V2UndoReskip, null, 7),
            ("v2_mid_run_attach_in_arena", V2MidRunAttachArena, null, 7),
            ("four_segment_file_on_boss_fight_build", FourSegmentsFightBuild, null, 4),
        };
        int failed = 0, ran = 0;
        foreach (var (name, body, settings, segs) in all)
        {
            if (filter != null && !name.Contains(filter)) continue;
            ran++;
            LiveSplit.Options.Log.Lines.Clear();
            var s = new Scenario(name, _c, settings, segs);
            try { body(s); }
            catch (Exception e) { s.Failures.Add("exception: " + e.Message); }
            if (s.Failures.Count == 0) Console.WriteLine($"PASS  {name}");
            else
            {
                failed++;
                Console.WriteLine($"FAIL  {name}");
                foreach (var f in s.Failures) Console.WriteLine("      - " + f);
                Console.WriteLine("      LiveSplit events: " + string.Join("; ", s.R.Events));
                foreach (var l in LiveSplit.Options.Log.Lines.TakeLast(25)) Console.WriteLine("      log: " + l);
            }
        }
        Console.WriteLine($"{ran - failed}/{ran} scenarios passed");
        return failed == 0 ? 0 : 1;
    }

    // Full route: Pickaxe, Trowel, Arena, Phase 1, 2, 3, Finish.
    static void NormalRun(Scenario s)
    {
        s.Title(0x10000100);
        s.Ticks(30);
        s.Expect(s.R.Starts == 0, "no start at the title");
        s.Play(); s.Ticks(1);
        s.Expect(s.R.Starts == 1 && s.R.Timer.CurrentSplitIndex == 0, "auto start when the in-game timer starts");
        s.Ticks(60);
        s.Expect(s.GTis(s.Now), "game time follows the in-game timer");
        s.ItemsFound(); s.Ticks(20);
        s.G.Pickaxe = 1; s.Ticks(1); double tPick = s.Now;
        s.Ticks(90);
        s.G.Trowel = 1; s.Ticks(1); double tTrow = s.Now;
        s.Ticks(120);
        s.LoadStart(); double tLoad = s.Now; s.Ticks(40);
        s.Expect(s.GTis(tLoad), "game time frozen during the load");
        s.G.State = 1; s.Ticks(45);                         // boss found only after the timer resumed
        s.Expect(s.R.Splits.Count == 2, "no arena split before the boss is confirmed");
        s.BossAppears(0x7000B055, 0); s.Ticks(200);
        s.G.BossPhase = 1; s.Ticks(300);
        s.G.BossPhase = 2; s.Ticks(1); double tP1 = s.Now;
        s.Ticks(400);
        s.G.BossPhase = 3; s.Ticks(1); double tP2 = s.Now;
        s.Ticks(400);
        s.G.BossPhase = 4; s.Ticks(1); double tP3 = s.Now;
        s.Ticks(600);
        s.LoadStart(); s.Ticks(30);
        s.G.State = 3; s.Ticks(1); double tEnd = s.Now;
        s.Ticks(60);
        s.Title(0x10000200); s.Ticks(60);
        s.ExpectSplits((0, tPick, "auto"), (1, tTrow, "auto"), (2, tLoad, "auto"), (3, tP1, "auto"), (4, tP2, "auto"), (5, tP3, "auto"), (6, tEnd, "auto"));
        s.Expect(s.R.Timer.CurrentPhase == TimerPhase.Ended, "run ends on the Finish split");
        s.Expect(s.R.Resets == 0 && s.R.Starts == 1, "one start, no reset");
        s.Expect(s.GTis(tEnd), "final game time equals the in-game final time");
    }

    static void StartRunToItems(Scenario s)
    {
        s.Title(0x10000100); s.Ticks(10);
        s.Play(); s.Ticks(30);
        s.ItemsFound(); s.Ticks(10);
    }

    static void DuplicatesAndArenaReload(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(1); double tPick = s.Now;
        s.Ticks(30); s.G.Pickaxe = 0; s.Ticks(5); s.G.Pickaxe = 1; s.Ticks(30);
        s.G.Trowel = 1; s.Ticks(1); double tTrow = s.Now;
        s.Ticks(30);
        s.LoadStart(); double tLoad = s.Now; s.Ticks(10); s.BossAppears(0x7000B055, 0); s.Ticks(5); s.G.State = 1; s.Ticks(60);
        s.G.BossPhase = 1; s.Ticks(60); s.G.BossPhase = 2; s.Ticks(1); double tP1 = s.Now;
        s.Ticks(60);
        // out of bounds: the arena reloads and the fight restarts
        s.LoadStart(); s.Ticks(20); s.BossAppears(0x7000B999, 0); s.Ticks(5); s.G.State = 1; s.Ticks(60);
        s.G.BossPhase = 1; s.Ticks(60); s.G.BossPhase = 2; s.Ticks(60);
        s.G.BossPhase = 3; s.Ticks(1); double tP2 = s.Now;
        s.Ticks(30);
        s.ExpectSplits((0, tPick, "auto"), (1, tTrow, "auto"), (2, tLoad, "auto"), (3, tP1, "auto"), (4, tP2, "auto"));
    }

    static void InvalidReads(Scenario s)
    {
        s.Title(0x10000100); s.Ticks(5); s.Play(); s.Ticks(60);
        // items were not readable until after the pickaxe was taken: no split (no guessing)
        s.G.Pickaxe = 1; s.G.Trowel = 0; s.Ticks(5);
        s.Expect(s.R.Splits.Count == 0, "no pickaxe split when the first valid reading is already 'owned'");
        double before = s.Now;
        s.G.Valid = false; s.Ticks(30);
        s.Expect(s.GTis(before), "game time kept while the game cannot be read");
        s.Expect(s.R.Splits.Count == 0 && s.R.Resets == 0, "unreadable game causes no split/reset");
        s.G.Valid = true; s.Ticks(5);
        s.R.Split("manual");                                    // runner splits the pickaxe by hand
        s.Ticks(5);
        s.G.Valid = false; s.Ticks(10); s.G.Trowel = 1; s.G.Valid = true; s.Ticks(1); double tTrow = s.Now;
        s.Ticks(10);
        s.ExpectSplits((0, -1, "manual"), (1, tTrow, "auto"));
    }

    static void PartialDiscovery(Scenario s)
    {
        s.Title(0x10000100); s.Ticks(5); s.Play(); s.Ticks(30);
        s.G.Pickaxe = 0; s.Ticks(30);                       // trowels not found yet
        s.G.Pickaxe = 1; s.Ticks(1); double tPick = s.Now;
        s.Ticks(60); s.G.Trowel = 0; s.Ticks(30);           // trowels found later
        s.G.Trowel = 1; s.Ticks(1); double tTrow = s.Now;
        s.Ticks(10);
        s.ExpectSplits((0, tPick, "auto"), (1, tTrow, "auto"));
    }

    static void PauseResume(Scenario s)
    {
        StartRunToItems(s);
        double t0 = s.Now;
        s.G.State = 2; s.Ticks(120);                       // pause menu: no load, timer frozen
        s.Expect(s.GTis(t0), "game time frozen in the pause menu");
        s.Expect(s.R.Splits.Count == 0 && s.R.Resets == 0, "pausing does not split or reset");
        s.G.State = 1; s.Ticks(60);
        s.Expect(s.GTis(s.Now) && Math.Abs(s.Now - t0 - 1.0) < 1e-9, "game time resumes from the frozen value");
        s.G.Pickaxe = 1; s.Ticks(1); double tPick = s.Now; s.Ticks(5);
        s.ExpectSplits((0, tPick, "auto"));
    }

    static void ManualSplitSkipUndo(Scenario s)
    {
        StartRunToItems(s);
        s.R.Split("manual");                                   // pickaxe split by hand first
        s.Ticks(10); s.G.Pickaxe = 1; s.Ticks(10);             // late detection must not split the trowel segment
        s.G.Trowel = 1; s.Ticks(1); double tTrow = s.Now; s.Ticks(10);
        s.R.Skip();                                            // runner skips the arena segment
        s.LoadStart(); s.Ticks(10); s.BossAppears(0x7000B055, 0); s.Ticks(5); s.G.State = 1; s.Ticks(30);
        s.G.BossPhase = 1; s.Ticks(30); s.G.BossPhase = 2; s.Ticks(1); double tP1 = s.Now; s.Ticks(10);
        s.R.Undo();                                            // undo the phase-1 split
        s.Ticks(120);
        s.Expect(s.R.Splits.Count(x => x.index == 3) == 0, "undo does not trigger an immediate duplicate");
        s.G.BossPhase = 3; s.Ticks(10);                        // phase 2 arrives while segment 4 is open again: no split
        s.R.Split("manual");                                   // runner re-splits phase 1 by hand
        s.R.Split("manual");                                   // and phase 2
        s.Ticks(10);
        s.G.BossPhase = 4; s.Ticks(1); double tP3 = s.Now; s.Ticks(30);
        s.LoadStart(); s.Ticks(10); s.G.State = 3; s.Ticks(1); double tEnd = s.Now; s.Ticks(5);
        s.ExpectSplits((0, -1, "manual"), (1, tTrow, "auto"), (2, -1, "skip"), (3, -1, "manual"), (4, -1, "manual"), (5, tP3, "auto"), (6, tEnd, "auto"));
    }

    static void TitleResetOn(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(30);
        s.LoadStart(); s.Ticks(20);                            // pause menu > Quit loads the Reset scene
        s.Title(0x10000300); s.Ticks(2);
        s.Expect(s.R.Resets == 1 && s.R.Timer.CurrentPhase == TimerPhase.NotRunning, "reset on returning to the title");
        s.Ticks(30); s.Play(); s.Ticks(2);
        s.Expect(s.R.Starts == 2, "the next game run starts a new attempt");
        s.ItemsFound(); s.Ticks(5); s.G.Pickaxe = 1; s.Ticks(1); double tPick = s.Now; s.Ticks(5);
        s.Expect(s.R.Splits.Count == 2 && s.R.Splits[1].index == 0 && Math.Abs(s.R.Splits[1].time - Scenario.Disp(tPick)) < 1e-9, "the new attempt splits normally");
    }

    static void TitleResetOff(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(30);
        double last = s.Now;
        s.LoadStart(); s.Ticks(20);
        s.Title(0x10000300); s.Ticks(60);
        s.Expect(s.R.Resets == 0 && s.R.Timer.CurrentPhase == TimerPhase.Running, "no reset when the option is off");
        s.Expect(s.GTis(last), "game time stays at the last value of the timed run");
        s.Play(); s.Ticks(60); s.ItemsFound(); s.Ticks(5); s.G.Trowel = 1; s.Ticks(10);
        s.Expect(s.R.Splits.Count == 1 && s.R.Starts == 1, "a new game run is not mixed into the old attempt");
        s.Expect(s.GTis(last), "game time does not jump to the new game run");
        s.R.Reset(); s.Ticks(10);
        s.Expect(s.R.Starts == 1, "no auto start for a game run that is already under way");
        s.R.Start(); s.Ticks(2);
        s.Expect(s.GTis(s.Now), "manual start adopts the running game's time");
    }

    static void FinishedRunNotReset(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(5); s.G.Trowel = 1; s.Ticks(5);
        s.LoadStart(); s.Ticks(5); s.BossAppears(0x7000B055, 0); s.Ticks(2); s.G.State = 1; s.Ticks(5);
        s.G.BossPhase = 1; s.Ticks(5); s.G.BossPhase = 2; s.Ticks(5); s.G.BossPhase = 3; s.Ticks(5); s.G.BossPhase = 4; s.Ticks(5);
        s.LoadStart(); s.Ticks(5); s.G.State = 3; s.Ticks(30);   // finished in game, Finish split turned off
        s.Expect(s.R.Timer.CurrentPhase == TimerPhase.Running && s.R.Timer.CurrentSplitIndex == 6, "6 splits done, Finish segment still open");
        s.Title(0x10000400); s.Ticks(30);
        s.Expect(s.R.Resets == 0, "a run that finished in game is never auto-reset");
    }

    static void ProcessRestartResetOn(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(30); double last = s.Now;
        s.G.Valid = false; s.Ticks(120);                        // game closed
        s.Expect(s.GTis(last) && s.R.Resets == 0, "closing the game keeps the attempt and its time");
        s.G.Valid = true; s.G.Pid = 2000; s.Title(0x20000100); s.Ticks(2);
        s.Expect(s.R.Resets == 1, "restarted game at the title resets (option on)");
        s.Play(); s.Ticks(2);
        s.Expect(s.R.Starts == 2, "new attempt starts with the new game run");
    }

    static void ProcessRestartResetOff(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(30); double last = s.Now;
        s.G.Valid = false; s.Ticks(60);
        s.G.Valid = true; s.G.Pid = 2000; s.Title(0x20000100); s.Ticks(30); s.Play(); s.Ticks(30);
        s.Expect(s.R.Resets == 0 && s.R.Starts == 1, "no reset/start with the option off");
        s.Expect(s.GTis(last), "game time stays with the original run");
    }

    static void MidRunAttachOverworld(Scenario s)
    {
        s.G.State = 1; s.G.Igt = 50; s.G.Pickaxe = 1; s.G.Trowel = 0; s.Ticks(30);
        s.Expect(s.R.Starts == 0, "attaching mid-run does not auto start");
        s.R.Start(); s.Ticks(2);
        s.Expect(s.GTis(s.Now), "manual start follows the running game's time");
        s.Expect(s.R.Splits.Count == 0, "no historical splits are replayed");
        s.G.Trowel = 1; s.Ticks(5);
        s.Expect(s.R.Splits.Count == 0, "trowel does not split the open pickaxe segment");
        s.R.Split("manual"); s.R.Split("manual"); s.Ticks(5);
        s.LoadStart(); double tLoad = s.Now; s.Ticks(5); s.BossAppears(0x7000B055, 0); s.Ticks(5);
        s.ExpectSplits((0, -1, "manual"), (1, -1, "manual"), (2, tLoad, "auto"));
    }

    static void MidRunAttachArena(Scenario s)
    {
        s.G.State = 1; s.G.Igt = 100; s.G.Loads = 0; s.BossAppears(0x7000B055, 2); s.Ticks(10);
        s.R.Start(); s.Ticks(2);
        s.R.Skip(); s.R.Skip(); s.R.Skip(); s.R.Skip(); s.Ticks(2);   // runner moves to the Phase 2 segment
        s.Expect(s.R.Splits.All(x => x.how == "skip"), "no arena split when attaching inside the arena");
        s.G.BossPhase = 3; s.Ticks(1); double tP2 = s.Now; s.Ticks(5);
        s.ExpectSplits((0, -1, "skip"), (1, -1, "skip"), (2, -1, "skip"), (3, -1, "skip"), (4, tP2, "auto"));
    }

    static void ArenaDisabled(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(1); double a = s.Now; s.Ticks(5);
        s.G.Trowel = 1; s.Ticks(1); double b = s.Now; s.Ticks(5);
        s.LoadStart(); s.Ticks(5); s.BossAppears(0x7000B055, 0); s.Ticks(2); s.G.State = 1; s.Ticks(5);
        s.G.BossPhase = 1; s.Ticks(5);
        s.G.BossPhase = 2; s.Ticks(1); double c = s.Now; s.Ticks(5);
        s.G.BossPhase = 3; s.Ticks(1); double d = s.Now; s.Ticks(5);
        s.G.BossPhase = 4; s.Ticks(1); double e = s.Now; s.Ticks(5);
        s.LoadStart(); s.Ticks(5); s.G.State = 3; s.Ticks(1); double f = s.Now; s.Ticks(5);
        s.ExpectSplits((0, a, "auto"), (1, b, "auto"), (2, c, "auto"), (3, d, "auto"), (4, e, "auto"), (5, f, "auto"));
        s.Expect(!LiveSplit.Options.Log.Lines.Any(l => l.Contains("WARNING")), "no segment-count warning when the file matches");
    }

    static void CountMismatch(Scenario s)
    {
        StartRunToItems(s);
        s.Ticks(30);
        s.Expect(LiveSplit.Options.Log.Lines.Count(l => l.Contains("WARNING: the splits file has 5 segments but 7")) == 1, "segment-count warning logged once");
    }

    static void FreshWhileEnded(Scenario s)
    {
        NormalRun(s);
        int starts = s.R.Starts;
        s.Ticks(10); s.Play(); s.Ticks(30);
        s.Expect(s.R.Starts == starts && s.R.Timer.CurrentPhase == TimerPhase.Ended, "a finished attempt stays on screen when a new game run starts");
    }

    static void TwoEdgesOneTick(Scenario s)
    {
        StartRunToItems(s);
        s.R.Split("manual"); s.R.Split("manual"); s.R.Split("manual");
        s.LoadStart(); s.Ticks(5); s.BossAppears(0x7000B055, 1); s.G.State = 1; s.Ticks(5);
        s.G.BossPhase = 3; s.Ticks(1); double t = s.Now; s.Ticks(3);
        s.ExpectSplits((0, -1, "manual"), (1, -1, "manual"), (2, -1, "manual"), (3, t, "auto"), (4, t, "auto"));
    }

    static void UndoThenRestart(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(2); s.G.Trowel = 1; s.Ticks(2);
        s.LoadStart(); s.Ticks(5); s.BossAppears(0x7000B055, 0); s.Ticks(2); s.G.State = 1; s.Ticks(5);
        s.G.BossPhase = 1; s.Ticks(5); s.G.BossPhase = 2; s.Ticks(5);
        s.R.Undo();                                            // back on the Phase 1 segment
        s.LoadStart(); s.Ticks(5); s.BossAppears(0x7000B999, 0); s.Ticks(2); s.G.State = 1; s.Ticks(5);
        s.G.BossPhase = 1; s.Ticks(5); s.G.BossPhase = 2; s.Ticks(30);   // phase 1 ends again after the restart
        s.Expect(s.R.Splits.Count == 3 && s.R.Timer.CurrentSplitIndex == 3, "a repeated phase-1 edge never splits twice in one attempt");
    }

    static void ManualStartBeforePlay(Scenario s)
    {
        s.Title(0x10000100); s.Ticks(5);
        s.R.Start(); s.Ticks(30);
        s.Expect(s.GT == 0, "game time waits at 0 until a game run starts");
        s.Play(); s.Ticks(30);
        s.Expect(s.R.Starts == 1 && s.GTis(s.Now), "the game run is bound without a second start");
        s.ItemsFound(); s.Ticks(5); s.G.Pickaxe = 1; s.Ticks(1); double t = s.Now; s.Ticks(5);
        s.ExpectSplits((0, t, "auto"));
    }

    static void StaleBossReuse(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(2); s.G.Trowel = 1; s.Ticks(2);
        s.LoadStart(); s.Ticks(5); s.BossAppears(0x7000B055, 0); s.Ticks(2); s.G.State = 1;
        s.G.BossPhase = 1; s.Ticks(5); s.G.BossPhase = 2; s.Ticks(5);
        s.G.BossPhase = 0; s.Ticks(5);                  // same address, fight restarted
        s.G.BossPhase = 1; s.Ticks(5); s.G.BossPhase = 2; s.Ticks(5);
        s.Expect(s.R.Splits.Count == 4, "no duplicate phase-1 split after the fight restarts at the same address");
    }

    static void StartOptionOff(Scenario s)
    {
        s.R.BasicStart = false;
        s.Title(0x10000100); s.Ticks(5); s.Play(); s.Ticks(30);
        s.Expect(s.R.Starts == 0, "LiveSplit's Start option off: no start");
        s.R.Start(); s.Ticks(2);
        s.Expect(s.GTis(s.Now), "manual start binds to the run in progress");
        s.ItemsFound(); s.Ticks(5); s.G.Pickaxe = 1; s.Ticks(1); double t = s.Now; s.Ticks(5);
        s.ExpectSplits((0, t, "auto"));
    }

    static void NoEventsWhenNotRunning(Scenario s)
    {
        s.R.BasicStart = false;
        s.Title(0x10000100); s.Ticks(5); s.Play(); s.Ticks(5); s.ItemsFound(); s.Ticks(5);
        s.G.Pickaxe = 1; s.Ticks(5); s.G.Trowel = 1; s.Ticks(5);
        s.Expect(s.R.Splits.Count == 0 && s.R.Timer.CurrentPhase == TimerPhase.NotRunning, "nothing happens while LiveSplit is not running");
    }

    static void GameTimeMatchesDisplay(Scenario s)
    {
        s.Title(0x10000100); s.Ticks(5); s.Play(); s.Ticks(5);
        // (float value the game holds, milliseconds the game displays)
        var cases = new (float igt, long ms)[]
        {
            (130.19575f, 130195),   // rounding would show 2:10.196, the game shows 2:10.195
            (59.99962f, 59999),     // rounding would show 1:00.000
            (61.25f, 61250),
            (0.0004f, 0),
            (186.8195f, 186819),
            (3599.25f, 3599250),
        };
        foreach (var c in cases)
        {
            s.G.State = 2; s.G.Igt = c.igt; s.Ticks(1);
            long got = s.R.GameTime.HasValue ? s.R.GameTime.Value.Ticks / TimeSpan.TicksPerMillisecond : -1;
            s.Expect(got == c.ms && s.R.GameTime.Value.Ticks % TimeSpan.TicksPerMillisecond == 0, $"igt {c.igt:R}: game time {got} ms, the game displays {c.ms} ms");
        }
        // splits carry the displayed value too
        s.G.State = 1; s.G.Igt = 140.0; s.ItemsFound(); s.Ticks(2);
        s.G.State = 2; s.G.Igt = 141.12399f; s.G.Pickaxe = 1; s.Ticks(1);
        s.Expect(s.R.Splits.Count == 1 && Math.Abs(s.R.Splits[0].time - 141.123) < 1e-9, "split time uses the displayed milliseconds");
    }

    // v2: Pickaxe, Trowel, arena load; the boss starts at the finale (phase 4)
    static (double pick, double trow, double load) V2ToArena(Scenario s, int firstPhase)
    {
        s.R.Vars.BossFight = false;
        s.R.Vars.Build = "v2";
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(1); double a = s.Now; s.Ticks(30);
        s.G.Trowel = 1; s.Ticks(1); double b = s.Now; s.Ticks(30);
        s.LoadStart(); double c = s.Now; s.Ticks(40);
        s.G.State = 1; s.Ticks(5);
        s.BossAppears(0x7000B055, firstPhase); s.Ticks(1);
        return (a, b, c);
    }

    static double V2Finish(Scenario s)
    {
        s.Ticks(900);                                        // finale cinematic
        s.LoadStart(); s.Ticks(30);
        s.G.State = 3; s.Ticks(1); double t = s.Now;
        s.Ticks(30);
        return t;
    }

    static void V2SevenSegments(Scenario s)
    {
        var (a, b, c) = V2ToArena(s, 4);
        s.Ticks(3);
        s.Expect(s.R.Timer.CurrentSplitIndex == 6, "boss phase segments skipped right after the arena split (on segment " + (s.R.Timer.CurrentSplitIndex + 1) + ")");
        double t = V2Finish(s);
        s.ExpectSplits((0, a, "auto"), (1, b, "auto"), (2, c, "auto"), (3, -1, "autoskip"), (4, -1, "autoskip"), (5, -1, "autoskip"), (6, t, "auto"));
        s.Expect(s.R.Timer.CurrentPhase == TimerPhase.Ended, "run ends on the Finish split");
        s.Expect(s.GTis(t), "final game time equals the in-game final time");
        s.Expect(!LiveSplit.Options.Log.Lines.Any(l => l.Contains("WARNING")), "no segment-count warning");
    }

    static void V2IntroThenFinale(Scenario s)
    {
        var (a, b, c) = V2ToArena(s, 0);                     // found before the boss's Start ran
        s.Ticks(2);
        s.G.BossPhase = 4; s.Ticks(5);                       // debug start: straight to the finale
        double t = V2Finish(s);
        s.ExpectSplits((0, a, "auto"), (1, b, "auto"), (2, c, "auto"), (3, -1, "autoskip"), (4, -1, "autoskip"), (5, -1, "autoskip"), (6, t, "auto"));
        s.Expect(LiveSplit.Options.Log.Lines.Any(l => l.Contains("has no boss fight, no boss phase splits")), "phase jump logged, no boss events");
        s.Expect(!LiveSplit.Options.Log.Lines.Any(l => l.Contains("EVENT boss")), "no boss phase events on v2");
    }

    static void V2FourSegments(Scenario s)
    {
        var (a, b, c) = V2ToArena(s, 4);
        double t = V2Finish(s);
        s.ExpectSplits((0, a, "auto"), (1, b, "auto"), (2, c, "auto"), (3, t, "auto"));
        s.Expect(s.R.Timer.CurrentPhase == TimerPhase.Ended, "run ends on the Finish split");
        s.Expect(!LiveSplit.Options.Log.Lines.Any(l => l.Contains("WARNING")), "no segment-count warning");
    }

    static void V2UndoReskip(Scenario s)
    {
        var (a, b, c) = V2ToArena(s, 4);
        s.Ticks(3);
        s.R.Undo(); s.Ticks(2);                              // undo lands on a boss phase segment
        s.Expect(s.R.Timer.CurrentSplitIndex == 6, "boss phase segment skipped again after an undo");
        double t = V2Finish(s);
        s.ExpectSplits((0, a, "auto"), (1, b, "auto"), (2, c, "auto"), (3, -1, "autoskip"), (4, -1, "autoskip"), (5, -1, "autoskip"), (6, t, "auto"));
    }

    static void V2MidRunAttachArena(Scenario s)
    {
        s.R.Vars.BossFight = false;
        s.R.Vars.Build = "v2";
        s.G.State = 1; s.G.Igt = 40; s.G.Loads = 0; s.BossAppears(0x7000B055, 4); s.Ticks(10);
        s.R.Start(); s.Ticks(2);
        s.Expect(s.R.Timer.CurrentSplitIndex == 0, "nothing skipped before the runner reaches the boss segments");
        s.R.Skip(); s.R.Skip(); s.R.Skip(); s.Ticks(2);      // runner skips Pickaxe, Trowel, Boss Arena
        double t = V2Finish(s);
        s.ExpectSplits((0, -1, "skip"), (1, -1, "skip"), (2, -1, "skip"), (3, -1, "autoskip"), (4, -1, "autoskip"), (5, -1, "autoskip"), (6, t, "auto"));
    }

    static void FourSegmentsFightBuild(Scenario s)
    {
        StartRunToItems(s);
        s.G.Pickaxe = 1; s.Ticks(1); double a = s.Now; s.Ticks(5);
        s.G.Trowel = 1; s.Ticks(1); double b = s.Now; s.Ticks(5);
        s.LoadStart(); double c = s.Now; s.Ticks(5); s.G.State = 1; s.Ticks(2); s.BossAppears(0x7000B055, 0); s.Ticks(5);
        s.G.BossPhase = 1; s.Ticks(5);
        s.G.BossPhase = 2; s.Ticks(5);
        s.G.BossPhase = 3; s.Ticks(5);
        s.G.BossPhase = 4; s.Ticks(5);
        s.LoadStart(); s.Ticks(5); s.G.State = 3; s.Ticks(1); double t = s.Now; s.Ticks(5);
        s.ExpectSplits((0, a, "auto"), (1, b, "auto"), (2, c, "auto"), (3, t, "auto"));
        s.Expect(s.R.Timer.CurrentPhase == TimerPhase.Ended, "run ends on the Finish split");
        s.Expect(LiveSplit.Options.Log.Lines.Count(l => l.Contains("no boss phase segments")) == 1, "no-boss-segments note logged once");
        s.Expect(!LiveSplit.Options.Log.Lines.Any(l => l.Contains("WARNING")), "no segment-count warning");
    }

    static void Defaults(Scenario s)
    {
        var ids = s.R.Settings.Ids;
        string[] want = { "splits", "pickaxe", "trowel", "arena", "boss1", "boss2", "boss3", "finish", "options", "reset_title", "debug_log" };
        s.Expect(ids.SequenceEqual(want), "setting ids/order: " + string.Join(",", ids));
        foreach (var k in new[] { "pickaxe", "trowel", "arena", "boss1", "boss2", "boss3", "finish" }) s.Expect(s.R.Settings.Values[k], k + " on by default");
        s.Expect(!s.R.Settings.Values["reset_title"], "title reset off by default");
        s.Expect(!s.R.Settings.Values["debug_log"], "debug log off by default");
        var h = (AslHelpStub)s.R.Vars.Helper;
        s.Expect(h.GameName == "Camel Camel" && !h.LoadSceneManager && h.AlertCalls == 1, "asl-help configured (name, no scene manager, game time alert)");
        var builds = (Dictionary<string, string>)s.R.Vars.SupportedBuilds;
        s.Expect(string.Join(",", builds.Values) == "v1,v2,v2a,v2b", "supported builds: " + string.Join(",", builds.Values));
        s.Expect(builds.Keys.All(k => k.Length == 64 && k == k.ToUpperInvariant()), "build hashes are upper-case SHA-256");
        s.Expect(((HashSet<string>)s.R.Vars.NoBossFight).SetEquals(new[] { "v2" }), "only v2 has no boss fight");
        s.Expect((bool)s.R.Vars.BossFight, "boss fight assumed until the build is known");
    }
}
