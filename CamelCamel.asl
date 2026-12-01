// =============================================================================
//  Camel Camel - LiveSplit Auto Splitter (Windows)                      v1.1.0
// -----------------------------------------------------------------------------
//  Game:      Camel Camel by Zaphe (itch.io)
//  Supported: Windows builds v1, v2, v2a and v2b (Unity 6000.3.19f1, Mono),
//             told apart by the SHA-256 of Assembly-CSharp.dll
//  Needs:     asl-help in LiveSplit\Components (installed automatically when the
//             splitter is activated from the Splits Editor; see README).
//
//  Splits (in this order, each one can be turned off in the settings):
//    1 Pickaxe        first time the pickaxe is picked up
//    2 Trowel         first time a trowel is picked up
//    3 Boss Arena     arrival in the boss arena (pyramid skip)
//    4 Boss Phase 1   dash phase ends   (boss phase dashing  -> jumping)
//    5 Boss Phase 2   jump phase ends   (boss phase jumping  -> spinning)
//    6 Boss Phase 3   last pillar breaks (boss phase spinning -> finale)
//    7 Finish         the in-game timer stops (credits)
//
//  Versions:  v2 has no boss fight: it shipped with the fight's debug skip on
//             (fixed in v2a), so the finale starts as soon as the arena loads.
//             On v2 the boss phase splits never fire; use a splits file without
//             them (4 segments), or keep the 7-segment file and the boss phase
//             segments are skipped automatically after the arena split.
//             A splits file without boss phase segments works on every version.
//
//  Timing:    Game Time = the game's own timer, truncated to whole milliseconds
//             exactly like the game displays it (in-game timer and final-time
//             screen). Compare against Game Time in LiveSplit.
//  Start:     when the in-game timer starts (Main scene loaded after Play).
//  Reset:     optional (off by default): when you quit to the title screen.
//
//  The splitter only READS the game's memory. It never writes to it.
//  A split only fires while LiveSplit is on that exact segment, once per attempt.
//  Manual splits, skips and undos are respected and never cause double splits.
// =============================================================================

state("Camel Camel") {}

startup
{
    Assembly.Load(File.ReadAllBytes("Components/asl-help")).CreateInstance("Unity");
    vars.Helper.GameName = "Camel Camel";
    // asl-help's scene-manager signature does not match Unity 6000.3; the arena is
    // detected from the boss object instead, so the scene manager is not needed.
    vars.Helper.LoadSceneManager = false;
    vars.Helper.AlertGameTime();

    vars.ScriptVersion = "1.1.0";
    // SHA-256 of Camel Camel_Data\Managed\Assembly-CSharp.dll per supported build.
    // All four builds share the Unity player, the Mono runtime, the classes the
    // splitter reads (Timer, FadeScreen, Item, EvilCamelFight fields) and the item
    // settings of the Main scene.
    vars.SupportedBuilds = new Dictionary<string, string>
    {
        { "B2717917AA267B1071F468756D0432C4DBB0A601C0B583D0938CFA30BBAC9384", "v1" },
        { "5341BF06B50DC959D5EFAB48A843CEDD689A52F7D9DD94A22610249FE7B541FF", "v2" },
        { "DBE0BE18E2DBE101650F9AB3B5714EAA5B42BC8C3AB011004BFA6DEB4E6B509C", "v2a" },
        { "C10AAA19A5E1054E45C1804C907AD1DE64633390302200382C81076879C25B47", "v2b" }
    };
    // v2's arena has EvilCamelFight.debugMode on with debugPhase = finale: the boss
    // starts at the finale, so there are no boss phases to split (fixed in v2a).
    vars.NoBossFight = new HashSet<string> { "v2" };
    vars.Build = "Unknown";
    vars.BossFight = true;
    vars.TimerModel = null;

    vars.Order = new List<string> { "pickaxe", "trowel", "arena", "boss1", "boss2", "boss3", "finish" };

    settings.Add("splits", true, "Splits (one segment per enabled split, in this order)");
    settings.Add("pickaxe", true, "Pickaxe: first pickup of the pickaxe", "splits");
    settings.Add("trowel",  true, "Trowel: first pickup of a trowel", "splits");
    settings.Add("arena",   true, "Boss Arena: arrival in the boss arena (pyramid skip)", "splits");
    settings.Add("boss1",   true, "Boss Phase 1: dash phase ends (jumping begins)", "splits");
    settings.Add("boss2",   true, "Boss Phase 2: jump phase ends (spinning begins)", "splits");
    settings.Add("boss3",   true, "Boss Phase 3: last pillar breaks (finale begins)", "splits");
    settings.Add("finish",  true, "Finish: the in-game timer stops (credits)", "splits");
    settings.Add("options", true, "Options");
    settings.Add("reset_title", false, "Reset when you quit to the title screen (a finished run is never reset)", "options");
    settings.Add("debug_log",   false, "Write a debug log to CamelCamel.log in the LiveSplit folder", "options");

    settings.SetToolTip("splits", "Your splits file must contain one segment for every enabled split, in the order shown. If you turn a split off, remove its segment. Boss phase segments are optional: a splits file without them works on every game version (v2 has no boss fight).");
    settings.SetToolTip("arena", "Split time is the in-game time of the load into the arena (the in-game timer is frozen while the arena loads).");
    settings.SetToolTip("boss1", "The game starts the jump phase 5 seconds after the camel falls into the pit; this split fires when the jump phase begins.");
    settings.SetToolTip("boss2", "The game starts the spin phase 7 seconds after the camel is pushed over the void; this split fires when the spin phase begins.");
    settings.SetToolTip("boss3", "Fires when the last pillar breaks and the finale starts. The finale cinematic is part of the Finish segment.");
    settings.SetToolTip("finish", "Fires when the credits stop the in-game timer. Game Time then equals the final time the game shows.");
    settings.SetToolTip("reset_title", "Only used if LiveSplit's own 'Reset' option is also ticked. Pausing, arena reloads and finished runs never reset.");
    settings.SetToolTip("debug_log", "For troubleshooting. The log is capped at about 2 MB (one older copy is kept as CamelCamel.log.old).");

    // ---------------------------------------------------------------- logging
    vars.LogPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "CamelCamel.log");
    vars.LogToFile = false;
    vars.LogLines = 0;
    vars.Msg = (Action<string>)(msg =>
    {
        print("[Camel Camel] " + msg);
        if (vars.LogToFile)
        {
            try
            {
                string path = vars.LogPath;
                if (vars.LogLines % 200 == 0)
                {
                    var fi = new FileInfo(path);
                    if (fi.Exists && fi.Length > 2L * 1024 * 1024)
                    {
                        File.Copy(path, path + ".old", true);
                        File.Delete(path);
                    }
                }
                vars.LogLines++;
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "  " + msg + Environment.NewLine);
            }
            catch (Exception) { }
        }
    });
    // The game shows its timer with Timer.FormatTime: whole minutes plus
    // (int)((elapsed % 60) * 1000) milliseconds, computed in float, so it truncates.
    // Game Time and every logged time use the same arithmetic, so LiveSplit shows
    // exactly the milliseconds the game shows (TimeSpan.FromSeconds would round).
    Func<double, long> displayMs = t =>
    {
        float f = (float)t;
        int minutes = (int)f / 60;
        float seconds = f % 60f;
        float scaled = seconds * 1000f;
        return minutes * 60000L + (int)scaled;
    };
    vars.ToGameTime = (Func<double, TimeSpan>)(t => TimeSpan.FromTicks(displayMs(t) * TimeSpan.TicksPerMillisecond));
    vars.F = (Func<double, string>)(t => (displayMs(t) / 1000.0).ToString("F3", System.Globalization.CultureInfo.InvariantCulture));

    // =========================================================================
    //  Attempt state machine
    //  Consumes one validated snapshot of the game per tick (built in init /
    //  ReadSnapshot) plus LiveSplit's state. It never reads memory itself.
    //  Snapshot keys:
    //    valid      bool   the game's Timer object was read and type-checked
    //    pid        int    game process id
    //    timer      long   address of the game's Timer object (changes per run)
    //    state      int    0 unstarted, 1 running, 2 paused, 3 stopped (-1 unknown)
    //    igt        double in-game time in seconds
    //    loads      int    scene loads seen for this Timer object
    //    loadIgt    double in-game time frozen during the latest scene load
    //    pickaxe    int    -1 unknown, 0 not picked up, 1 picked up
    //    trowel     int    -1 unknown, 0 not picked up, 1 picked up
    //    boss       long   address of the boss object, 0 if not present/unknown
    //    bossPhase  int    0 intro, 1 dashing, 2 jumping, 3 spinning, 4 finale, -1 unknown
    // =========================================================================
    vars.CoreReset = (Action)(() =>
    {
        vars.Bound = false;          // current LiveSplit attempt is tied to a game run
        vars.RunPid = 0;
        vars.RunTimer = 0L;
        vars.RunLoads0 = 0;
        vars.RunState = -1;
        vars.RunFinished = false;
        vars.InArena = false;
        vars.BasePick = -1;
        vars.BaseTrow = -1;
        vars.BaseBoss = 0L;
        vars.BasePhase = -1;
        vars.HaveIgt = false;
        vars.LastIgt = 0.0;
        vars.TitleSeen = false;
        vars.CountWarned = false;
        vars.BossSegWarned = false;
        vars.Done = new HashSet<string>();
        vars.Queue = new List<KeyValuePair<string, double>>();
        vars.SplitNow = false;
        vars.SplitIgt = 0.0;
    });
    vars.CoreReset();
    vars.Tick = 0;
    vars.StartNow = false;
    vars.ResetNow = false;
    vars.PendingFresh = false;
    vars.PendingTick = -1;
    vars.LastSnap = null;
    vars.GameTimeValue = -1.0;
    // last valid observation of the game's timer (any run)
    vars.PValid = false;
    vars.PPid = 0;
    vars.PTimer = 0L;
    vars.PState = -1;

    vars.Bind = (Action<IDictionary<string, object>, bool>)((s, fresh) =>
    {
        vars.Bound = true;
        vars.RunPid = (int)s["pid"];
        vars.RunTimer = (long)s["timer"];
        vars.RunLoads0 = (int)s["loads"];
        vars.RunState = (int)s["state"];
        vars.RunFinished = (int)s["state"] == 3;
        vars.BasePick = (int)s["pickaxe"];
        vars.BaseTrow = (int)s["trowel"];
        long boss = (long)s["boss"];
        int ph = (int)s["bossPhase"];
        vars.InArena = boss != 0 && ph >= 0;
        vars.BaseBoss = boss != 0 && ph >= 0 ? boss : 0L;
        vars.BasePhase = boss != 0 && ph >= 0 ? ph : -1;
        vars.HaveIgt = true;
        vars.LastIgt = (double)s["igt"];
        vars.TitleSeen = false;
        vars.Msg((fresh ? "Attempt bound to the new game run" : "Attempt bound to a game run already in progress (earlier events are not replayed)")
            + ": pid " + vars.RunPid + ", timer 0x" + ((long)vars.RunTimer).ToString("X") + ", IGT " + vars.F((double)vars.LastIgt)
            + (vars.InArena ? ", already in the arena (boss phase " + ph + ")" : ""));
    });

    vars.Event = (Action<string, double, string>)((key, t, why) =>
    {
        if (vars.Done.Contains(key))
        {
            vars.Msg("Event " + key + " ignored, already happened this attempt (" + why + ")");
        }
        else
        {
            vars.Done.Add(key);
            vars.Queue.Add(new KeyValuePair<string, double>(key, t));
            vars.Msg("EVENT " + key + " at IGT " + vars.F(t) + " (" + why + ")");
        }
    });

    vars.CoreStep = (Action<IDictionary<string, object>, dynamic, dynamic>)((s, ls, cfg) =>
    {
        vars.StartNow = false;
        vars.ResetNow = false;
        vars.SplitNow = false;

        bool valid = (bool)s["valid"];
        int pid = (int)s["pid"];
        long tp = (long)s["timer"];
        int st = (int)s["state"];
        double igt = (double)s["igt"];
        int loads = (int)s["loads"];
        double loadIgt = (double)s["loadIgt"];
        int pick = (int)s["pickaxe"];
        int trow = (int)s["trowel"];
        long boss = (long)s["boss"];
        int bph = (int)s["bossPhase"];
        string phase = ls.CurrentPhase.ToString();
        bool active = phase == "Running" || phase == "Paused";
        vars.LastSnap = s;

        // ---- a fresh game run: in-game timer went from unstarted to running
        bool fresh = false;
        if (valid && st == 1)
        {
            bool seen = vars.PValid && vars.PPid == pid && vars.PTimer == tp;
            if (seen && vars.PState == 0) fresh = true;
            else if (!seen && igt < 1.0) fresh = true;
        }

        if (fresh)
        {
            vars.Msg("Game run started (in-game timer started), pid " + pid + ", timer 0x" + tp.ToString("X"));
            if (phase == "NotRunning")
            {
                vars.StartNow = true;
                vars.PendingFresh = true;
                vars.PendingTick = vars.Tick;
            }
            else if (active && !vars.Bound) vars.Bind(s, true);
            else if (active) vars.Msg("A new game run started while LiveSplit is still timing the previous one; reset LiveSplit to time the new run.");
            else vars.Msg("LiveSplit is showing a finished attempt; reset LiveSplit to time the new run.");
        }
        else if (active && !vars.Bound && valid && (st == 1 || st == 2))
        {
            vars.Bind(s, false);
        }

        // ---- events of the bound run
        bool mine = vars.Bound && valid && pid == vars.RunPid && tp == vars.RunTimer;
        if (mine)
        {
            vars.HaveIgt = true;
            vars.LastIgt = igt;

            if (pick >= 0)
            {
                if (vars.BasePick == 0 && pick == 1) vars.Event("pickaxe", igt, "pickaxe now has an owner");
                vars.BasePick = pick;
            }
            if (trow >= 0)
            {
                if (vars.BaseTrow == 0 && trow == 1) vars.Event("trowel", igt, "trowel now has an owner");
                vars.BaseTrow = trow;
            }

            if (boss != 0 && bph >= 0)
            {
                if (!vars.InArena)
                {
                    vars.InArena = true;
                    vars.BaseBoss = boss;
                    vars.BasePhase = bph;
                    if (loads > vars.RunLoads0) vars.Event("arena", loadIgt, "boss present after scene load #" + loads + ", boss phase " + bph);
                    else vars.Msg("Boss found without a scene load in this attempt; no arena split.");
                }
                else if (boss != vars.BaseBoss)
                {
                    vars.Msg("New boss object (arena reloaded), boss phase " + bph);
                    vars.BaseBoss = boss;
                    vars.BasePhase = bph;
                }
                else if (bph > vars.BasePhase)
                {
                    if (vars.BossFight)
                    {
                        for (int p = (int)vars.BasePhase + 1; p <= bph; p++)
                        {
                            if (p == 2) vars.Event("boss1", igt, "boss phase dashing -> jumping");
                            else if (p == 3) vars.Event("boss2", igt, "boss phase jumping -> spinning");
                            else if (p == 4) vars.Event("boss3", igt, "boss phase spinning -> finale");
                        }
                    }
                    else vars.Msg("Boss phase " + vars.BasePhase + " -> " + bph + ": game version " + vars.Build + " has no boss fight, no boss phase splits.");
                    vars.BasePhase = bph;
                }
                else if (bph < vars.BasePhase)
                {
                    vars.Msg("Boss phase went back " + vars.BasePhase + " -> " + bph + " (arena reloaded)");
                    vars.BasePhase = bph;
                }
            }

            if (st == 3 && (vars.RunState == 1 || vars.RunState == 2))
            {
                vars.RunFinished = true;
                vars.Event("finish", igt, "in-game timer stopped");
            }
            vars.RunState = st;
        }

        // ---- the bound run ended at the title screen (quit, or game restarted)
        if (vars.Bound && !vars.RunFinished && valid && st == 0 && !(pid == vars.RunPid && tp == vars.RunTimer))
        {
            if (!vars.TitleSeen)
            {
                vars.TitleSeen = true;
                vars.Msg("Back at the title screen; the timed run did not finish.");
            }
            if (active && cfg["reset_title"]) vars.ResetNow = true;
        }

        vars.GameTimeValue = vars.Bound && vars.HaveIgt ? (double)vars.LastIgt : -1.0;

        // ---- hand queued events to LiveSplit: one split per tick, only on the matching segment
        if (!active)
        {
            if (vars.Queue.Count > 0) vars.Queue.Clear();
        }
        else
        {
            var enabled = new List<string>();
            foreach (string k in vars.Order) if (cfg[k]) enabled.Add(k);
            int cur = ls.CurrentSplitIndex;
            int count = ls.Run.Count;

            // Boss phase segments are optional. A splits file without them fits every
            // game version. On a version without a boss fight (v2), a splits file that
            // has them gets those segments skipped once the arena is reached.
            var noBoss = new List<string>();
            foreach (string k in enabled) if (!k.StartsWith("boss")) noBoss.Add(k);
            bool skipBoss = false;
            if (noBoss.Count < enabled.Count && count != enabled.Count && count == noBoss.Count)
            {
                enabled = noBoss;
                if (!vars.BossSegWarned)
                {
                    vars.BossSegWarned = true;
                    vars.Msg("The splits file has no boss phase segments (" + count + " segments): boss phase splits are not used.");
                }
            }
            else if (noBoss.Count < enabled.Count && count == enabled.Count && !vars.BossFight)
            {
                skipBoss = true;
            }

            if (count != enabled.Count && !vars.CountWarned)
            {
                vars.CountWarned = true;
                vars.Msg("WARNING: the splits file has " + count + " segments but " + enabled.Count + " splits are enabled. Splits only fire on their own segment.");
            }

            if (skipBoss && vars.Bound && vars.InArena)
            {
                int guard = 0;
                while (cur >= 0 && cur < count - 1 && enabled[cur].StartsWith("boss") && guard < 8)
                {
                    guard++;
                    try
                    {
                        if (vars.TimerModel == null) vars.TimerModel = new TimerModel { CurrentState = ls };
                        vars.TimerModel.SkipSplit();
                    }
                    catch (Exception ex)
                    {
                        vars.Msg("Could not skip the " + enabled[cur] + " segment: " + ex.Message);
                        break;
                    }
                    int now = ls.CurrentSplitIndex;
                    if (now == cur) break;
                    vars.Msg("Skipped segment " + (cur + 1) + " (" + enabled[cur] + "): game version " + vars.Build + " has no boss fight.");
                    cur = now;
                }
            }

            while (vars.Queue.Count > 0 && !vars.SplitNow)
            {
                var e = vars.Queue[0];
                vars.Queue.RemoveAt(0);
                string key = e.Key;
                int idx = enabled.IndexOf(key);
                if (idx < 0) vars.Msg("No split for " + key + ": " + (cfg[key] ? "the splits file has no segment for it." : "turned off in the settings."));
                else if (idx < cur) vars.Msg("No split for " + key + ": its segment was already passed (manual split or skip).");
                else if (idx > cur) vars.Msg("No split for " + key + ": LiveSplit is on segment " + (cur + 1) + ", this split belongs to segment " + (idx + 1) + ".");
                else
                {
                    vars.SplitNow = true;
                    vars.SplitIgt = (double)e.Value;
                    vars.Msg("SPLIT " + key + " (segment " + (idx + 1) + ") at IGT " + vars.F((double)e.Value));
                }
            }
        }

        if (valid)
        {
            vars.PValid = true;
            vars.PPid = pid;
            vars.PTimer = tp;
            vars.PState = st;
        }
    });

    vars.Msg("Camel Camel autosplitter " + vars.ScriptVersion + " loaded.");
}

init
{
    vars.Msg("Game process found (pid " + game.Id + ").");

    // ------------------------------------------------------------ build check
    string build = "Unknown";
    try
    {
        string exe = game.MainModule.FileName;
        string dll = Path.Combine(Path.GetDirectoryName(exe), "Camel Camel_Data", "Managed", "Assembly-CSharp.dll");
        string hash;
        using (var sha = System.Security.Cryptography.SHA256.Create())
        using (var fs = new FileStream(dll, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            hash = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
        if (vars.SupportedBuilds.ContainsKey(hash))
        {
            build = (string)vars.SupportedBuilds[hash];
            vars.Msg("Game build " + build + " (supported).");
        }
        else
        {
            build = "Unsupported";
            vars.Msg("UNSUPPORTED GAME BUILD: Assembly-CSharp.dll SHA-256 " + hash + ". The splitter will still try, but splits may be missing or wrong.");
        }
    }
    catch (Exception ex)
    {
        vars.Msg("Could not check the game build: " + ex.Message);
    }
    version = build;
    vars.Build = build;
    vars.BossFight = !vars.NoBossFight.Contains(build);
    if (!vars.BossFight)
        vars.Msg("Game version " + build + " has no boss fight: boss phase splits are not used (their segments are skipped if the splits file has them).");

    // ---------------------------------------------------------------- reading
    var g = game;
    int gamePid = g.Id;
    Func<long, long> rp = a => a <= 0x10000 ? 0L : (long)g.ReadPointer((IntPtr)a);
    Func<long, int> ri = a => a <= 0x10000 ? 0 : g.ReadValue<int>((IntPtr)a);
    Func<long, float> rf = a => a <= 0x10000 ? 0f : g.ReadValue<float>((IntPtr)a);

    // MonoClass -> MonoVTable, self-validating (vtable.klass must point back to
    // the class and vtable.domain must be set), so no struct layout is assumed.
    Func<long, long> findVT = klass =>
    {
        if (klass == 0) return 0L;
        for (int ro = 0x80; ro < 0x140; ro += 8)
        {
            long rinfo = rp(klass + ro);
            if (rinfo == 0 || rinfo == klass) continue;
            int maxDomain = (int)(g.ReadValue<long>((IntPtr)rinfo) & 0xFFFF);
            if (maxDomain > 64) continue;
            for (int i = 0; i <= maxDomain; i++)
            {
                long vt = rp(rinfo + 8 + 8 * i);
                if (vt == 0 || vt == klass) continue;
                if (rp(vt) != klass) continue;
                if (rp(vt + 0x10) == 0) continue;
                return vt;
            }
        }
        return 0L;
    };

    // Finds managed objects by their vtable pointer in the game's private,
    // writable memory (the Mono heap). Runs on a worker thread. Returns
    // (address, kind) pairs; kind comes from the validate callback (0 = reject).
    Func<long[], long, Func<long, int, int>, Func<int[], bool>, List<KeyValuePair<long, int>>> scanFor = (vts, hint, validate, enough) =>
    {
        var hits = new List<KeyValuePair<long, int>>();
        var counts = new int[8];
        var pages = new List<KeyValuePair<long, long>>();
        foreach (var p in g.MemoryPages(false))
        {
            uint prot = (uint)p.Protect;
            if ((prot & 0x701) != 0) continue;                  // NOACCESS / GUARD / NOCACHE / WRITECOMBINE
            uint basic = prot & 0xFF;
            if (basic != 0x04 && basic != 0x40) continue;        // READWRITE / EXECUTE_READWRITE
            if ((uint)p.Type != 0x20000) continue;                // MEM_PRIVATE
            long b = (long)p.BaseAddress;
            long sz = (long)p.RegionSize.ToUInt64();
            if (sz <= 0 || sz > 0x40000000L) continue;
            pages.Add(new KeyValuePair<long, long>(b, sz));
        }
        if (hint != 0) pages.Sort((x, y) => Math.Abs(x.Key - hint).CompareTo(Math.Abs(y.Key - hint)));
        const int CHUNK = 0x400000;
        foreach (var pg in pages)
        {
            for (long co = 0; co < pg.Value; co += CHUNK)
            {
                int len = (int)Math.Min((long)CHUNK, pg.Value - co);
                byte[] data = g.ReadBytes((IntPtr)(pg.Key + co), len);
                if (data == null) continue;
                for (int i = 0; i + 8 <= data.Length; i += 8)
                {
                    long w = BitConverter.ToInt64(data, i);
                    if (w == 0) continue;
                    for (int t = 0; t < vts.Length; t++)
                    {
                        if (vts[t] == 0 || w != vts[t]) continue;
                        long addr = pg.Key + co + i;
                        int kind = validate(addr, t);
                        if (kind <= 0) continue;
                        hits.Add(new KeyValuePair<long, int>(addr, kind));
                        counts[kind]++;
                        if (enough(counts)) return hits;
                    }
                }
            }
        }
        return hits;
    };

    // ------------------------------------------------ per-process memory state
    // Field offsets live in a plain array so the worker-thread scan never touches vars.
    // 0 Item.Owner, 1 dropSpeed, 2 DropRot, 3 HoldPosOffset, 4 HoldRotOffset,
    // 5 EvilCamelFight.currentPhase, 6 currentSubPhase, 7 jumpsUntilDizzy, 8 dashSpeed
    var off = new int[9];
    vars.Off = off;
    vars.KTimer = 0L; vars.KItem = 0L; vars.KBoss = 0L;
    vars.ItemVT = 0L; vars.BossVT = 0L;
    vars.MTimer = 0L; vars.MState = -1; vars.MLtaRun = 0L; vars.MLoads = 0; vars.MLoadIgt = 0.0;
    vars.Items = new List<KeyValuePair<long, int>>();
    vars.ItemsDone = false; vars.ItemScans = 0;
    vars.Boss = 0L;
    vars.ScanTask = null; vars.ScanGen = 0; vars.ScanTaskGen = -1; vars.ScanNo = 0;
    vars.ScanNext = DateTime.MinValue; vars.ScanStarted = DateTime.MinValue;
    vars.Unreadable = 0;

    vars.Helper.TryLoad = (Func<dynamic, bool>)(mono =>
    {
        var timerC = mono["Timer"];
        var fadeC = mono["FadeScreen"];
        var itemC = mono["Item"];
        var bossC = mono["EvilCamelFight"];

        vars.Helper["timerPtr"] = timerC.Make<IntPtr>("Instance");
        vars.Helper["timerState"] = timerC.Make<int>("Instance", timerC["state"]);
        vars.Helper["igt"] = timerC.Make<float>("Instance", timerC["IGTElapsed"]);
        vars.Helper["fadeLta"] = fadeC.Make<IntPtr>("Instance", fadeC["lta"]);

        vars.KTimer = (long)timerC.Address;
        vars.KItem = (long)itemC.Address;
        vars.KBoss = (long)bossC.Address;

        int[] o = vars.Off;
        o[0] = itemC["Owner"];
        o[1] = itemC["dropSpeed"];
        o[2] = itemC["DropRot"];
        o[3] = itemC["HoldPosOffset"];
        o[4] = itemC["HoldRotOffset"];
        o[5] = bossC["currentPhase"];
        o[6] = bossC["currentSubPhase"];
        o[7] = bossC["jumpsUntilDizzy"];
        o[8] = bossC["dashSpeed"];

        vars.Msg("Game data found. Item.Owner 0x" + o[0].ToString("X") + ", EvilCamelFight.currentPhase 0x" + o[5].ToString("X"));
        return true;
    });

    Func<float, float, bool> near = (a, b) => Math.Abs(a - b) < 0.01f;
    Func<float, bool> sane = v => !float.IsNaN(v) && v > -10000f && v < 10000f;

    // Item kinds by their serialized settings in the v2b Main scene (checked
    // against the game data: exactly 1 pickaxe and 2 trowels match):
    //   1 = Pickaxe  DropRot (0, -90, -90)
    //   2 = Trowel   HoldPosOffset (0.25, 0.25, 0) and HoldRotOffset (-90, 0, 0)
    Func<long, int> itemKind = a =>
    {
        if (rp(a + 0x10) == 0) return 0;                          // destroyed (m_CachedPtr)
        float ds = rf(a + off[1]);
        if (!(ds > 0.01f && ds < 1000f)) return 0;
        int oDrop = off[2], oPos = off[3], oRot = off[4];
        for (int k = 0; k < 3; k++)
            if (!sane(rf(a + oDrop + 4 * k)) || !sane(rf(a + oPos + 4 * k)) || !sane(rf(a + oRot + 4 * k))) return 0;
        if (near(rf(a + oDrop), 0f) && near(rf(a + oDrop + 4), -90f) && near(rf(a + oDrop + 8), -90f)) return 1;
        if (near(rf(a + oPos), 0.25f) && near(rf(a + oPos + 4), 0.25f) && near(rf(a + oPos + 8), 0f)
            && near(rf(a + oRot), -90f) && near(rf(a + oRot + 4), 0f) && near(rf(a + oRot + 8), 0f)) return 2;
        return 0;
    };
    Func<long, bool> bossOk = a =>
    {
        if (rp(a + 0x10) == 0) return false;
        int ph = ri(a + off[5]), sub = ri(a + off[6]), jumps = ri(a + off[7]);
        float dsp = rf(a + off[8]);
        return ph >= 0 && ph <= 4 && sub >= 0 && sub <= 8 && jumps >= 1 && jumps <= 100 && dsp > 0f && dsp < 1000f;
    };

    // =========================================================================
    //  One validated snapshot per tick for the state machine (see startup).
    // =========================================================================
    vars.ReadSnapshot = (Func<dynamic, IDictionary<string, object>>)(cur =>
    {
        long tp = 0, lta = 0;
        int st = -1;
        double igt = 0.0;
        try
        {
            tp = (long)(IntPtr)cur.timerPtr;
            st = (int)cur.timerState;
            igt = (double)(float)cur.igt;
            lta = (long)(IntPtr)cur.fadeLta;
        }
        catch (Exception) { tp = 0; }

        long kTimer = vars.KTimer;
        bool valid = tp > 0x10000 && st >= 0 && st <= 3 && kTimer != 0 && rp(rp(tp)) == kTimer
            && !double.IsNaN(igt) && igt >= 0.0 && igt < 360000.0;
        if (!valid)
        {
            vars.Unreadable++;
            if (vars.Unreadable == 120) vars.Msg("The game's timer could not be read for 2 seconds (title screen loading, or unsupported build).");
        }
        else vars.Unreadable = 0;

        DateTime now = DateTime.Now;
        if (valid && tp != (long)vars.MTimer)
        {
            vars.Msg("Game timer object 0x" + tp.ToString("X") + " (state " + st + ", IGT " + vars.F(igt) + ")");
            vars.MTimer = tp; vars.MState = st; vars.MLtaRun = lta; vars.MLoads = 0; vars.MLoadIgt = 0.0;
            vars.Items = new List<KeyValuePair<long, int>>();
            vars.ItemsDone = false; vars.ItemScans = 0;
            vars.Boss = 0L;
            vars.ScanGen++;
            vars.ScanNext = now;
        }
        else if (valid)
        {
            int pst = vars.MState;
            if (pst != 2 && st == 2)
            {
                if (lta != 0 && lta != (long)vars.MLtaRun)
                {
                    vars.MLoads++;
                    vars.MLoadIgt = igt;
                    vars.Items = new List<KeyValuePair<long, int>>();
                    vars.ItemsDone = true;
                    vars.Boss = 0L;
                    vars.ScanGen++;
                    vars.ScanNext = now.AddMilliseconds(250);
                    vars.Msg("Scene load #" + vars.MLoads + " started; in-game timer frozen at " + vars.F(igt));
                }
                else vars.Msg("In-game timer paused (pause menu) at " + vars.F(igt));
            }
            else if (pst != st) vars.Msg("In-game timer state " + pst + " -> " + st + " at " + vars.F(igt));
            if (st == 1 && pst != 1) vars.MLtaRun = lta;
            vars.MState = st;
        }

        // -------------------------------------------------- collect scan results
        if (vars.ScanTask != null && vars.ScanTask.IsCompleted)
        {
            var task = vars.ScanTask;
            vars.ScanTask = null;
            var found = new List<KeyValuePair<long, int>>();
            if (task.IsFaulted) vars.Msg("Memory scan failed: " + task.Exception.GetBaseException().Message);
            else found = (List<KeyValuePair<long, int>>)task.Result;
            double ms = (now - (DateTime)vars.ScanStarted).TotalMilliseconds;
            if ((int)vars.ScanTaskGen != (int)vars.ScanGen)
            {
                vars.Msg("Scan #" + vars.ScanNo + " result dropped (scene or run changed while scanning).");
            }
            else
            {
                var items = (List<KeyValuePair<long, int>>)vars.Items;
                int np = 0, nt = 0, nb = 0;
                foreach (var kv in found)
                {
                    if (kv.Value == 1 || kv.Value == 2)
                    {
                        if (kv.Value == 1) np++; else nt++;
                        if (!(bool)vars.ItemsDone && !items.Contains(kv)) items.Add(kv);
                    }
                    else if (kv.Value == 3)
                    {
                        nb++;
                        if ((long)vars.Boss == 0) vars.Boss = kv.Key;
                    }
                }
                vars.Msg("Scan #" + vars.ScanNo + ": pickaxe x" + np + ", trowel x" + nt + ", boss x" + nb + " (" + ms.ToString("F0") + " ms)");
                if (nb > 0 && !(bool)vars.ItemsDone)
                {
                    // the boss only exists in the arena, so the overworld items are gone
                    vars.ItemsDone = true;
                    vars.Items = new List<KeyValuePair<long, int>>();
                }
                if (nb == 0 && (np == 0 || nt < 2)) vars.ScanNext = now.AddMilliseconds((int)vars.MLoads > 0 ? 1000 : 2000);
            }
        }

        // ---------------------------------------------------- items (overworld)
        int pick = -1, trow = -1, nP = 0, nT = 0;
        long itemVT = vars.ItemVT;
        if (valid && tp == (long)vars.MTimer && !(bool)vars.ItemsDone && itemVT != 0)
        {
            bool ownP = false, ownT = false;
            int oOwner = off[0];
            foreach (var kv in (List<KeyValuePair<long, int>>)vars.Items)
            {
                long a = kv.Key;
                if (rp(a) != itemVT || rp(a + 0x10) == 0) continue;
                bool owned = rp(a + oOwner) != 0;
                if (kv.Value == 1) { nP++; ownP = ownP || owned; }
                else { nT++; ownT = ownT || owned; }
            }
            if (nP > 0) pick = ownP ? 1 : 0;
            if (nT > 0) trow = ownT ? 1 : 0;
        }

        // ------------------------------------------------------- boss (arena)
        long boss = 0;
        int bph = -1;
        if (valid && (long)vars.Boss != 0)
        {
            long b = vars.Boss;
            if (rp(b) == (long)vars.BossVT && rp(b + 0x10) != 0)
            {
                int ph = ri(b + off[5]);
                if (ph >= 0 && ph <= 4) { boss = b; bph = ph; }
            }
            else
            {
                vars.Msg("Boss object is gone.");
                vars.Boss = 0L;
                vars.ScanNext = now.AddMilliseconds(250);
            }
        }

        // ------------------------------------------------------ start a scan
        bool runningRun = valid && tp == (long)vars.MTimer && (st == 1 || st == 2);
        bool needItems = runningRun && !(bool)vars.ItemsDone && (nP < 1 || nT < 2) && (int)vars.ItemScans < 12;
        bool needBoss = runningRun && (long)vars.Boss == 0 && ((int)vars.MLoads > 0 || ((int)vars.ItemScans >= 2 && nP + nT == 0));
        if ((needItems || needBoss) && vars.ScanTask == null && now >= (DateTime)vars.ScanNext)
        {
            if ((long)vars.ItemVT == 0) vars.ItemVT = findVT((long)vars.KItem);
            if ((long)vars.BossVT == 0) vars.BossVT = findVT((long)vars.KBoss);
            // the boss class only gets a vtable once the arena has been loaded
            long[] vts = new long[] { needItems ? (long)vars.ItemVT : 0L, (long)vars.BossVT };
            if ((vts[0] == 0 && vts[1] == 0) || (!needItems && vts[1] == 0))
            {
                vars.ScanNext = now.AddMilliseconds(500);
            }
            else
            {
                bool wantItems = needItems;
                Func<long, int, int> validate = (a, t) =>
                {
                    if (t == 0) return wantItems ? itemKind(a) : 0;
                    return bossOk(a) ? 3 : 0;
                };
                Func<int[], bool> enough = c => c[3] >= 1 || (c[1] >= 1 && c[2] >= 2);
                long hint = tp;
                vars.ScanNo++;
                if (needItems) vars.ItemScans++;
                vars.ScanTaskGen = vars.ScanGen;
                vars.ScanStarted = now;
                vars.ScanTask = System.Threading.Tasks.Task.Run(new Func<List<KeyValuePair<long, int>>>(() => scanFor(vts, hint, validate, enough)));
            }
        }

        var s = new Dictionary<string, object>();
        s["valid"] = valid;
        s["pid"] = gamePid;
        s["timer"] = valid ? tp : 0L;
        s["state"] = valid ? st : -1;
        s["igt"] = valid ? igt : 0.0;
        s["loads"] = valid && tp == (long)vars.MTimer ? (int)vars.MLoads : 0;
        s["loadIgt"] = (double)vars.MLoadIgt;
        s["pickaxe"] = pick;
        s["trowel"] = trow;
        s["boss"] = boss;
        s["bossPhase"] = bph;
        return s;
    });
}

update
{
    vars.Tick++;
    vars.LogToFile = settings["debug_log"];
    IDictionary<string, object> snap = vars.ReadSnapshot(current);
    vars.CoreStep(snap, timer, settings);
}

start
{
    return vars.StartNow;
}

onStart
{
    bool fresh = vars.PendingFresh && vars.PendingTick == vars.Tick && vars.LastSnap != null;
    vars.CoreReset();
    vars.PendingFresh = false;
    if (fresh) vars.Bind(vars.LastSnap, true);
    else vars.Msg("LiveSplit started by hand; the next game run in progress will be used.");
}

onReset
{
    vars.CoreReset();
    vars.PendingFresh = false;
    vars.Msg("LiveSplit reset.");
}

reset
{
    return vars.ResetNow;
}

split
{
    return vars.SplitNow;
}

isLoading
{
    // Game Time is set from the game's own timer every tick (gameTime below).
    return true;
}

gameTime
{
    if (vars.SplitNow) return vars.ToGameTime((double)vars.SplitIgt);
    if ((double)vars.GameTimeValue >= 0.0) return vars.ToGameTime((double)vars.GameTimeValue);
}

exit
{
    vars.PValid = false;
    vars.Msg("Game closed.");
}
