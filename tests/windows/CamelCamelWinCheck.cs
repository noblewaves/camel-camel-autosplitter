// Windows check tool for CamelCamel.asl, using the installed LiveSplit's own assemblies.
// C# 5 (builds with the .NET Framework csc.exe that ships with Windows).
//
//   CamelCamelWinCheck compile <LiveSplitDir> <asl>
//       Parses + compiles every action with LiveSplit's ASL compiler (ASLParser.Parse).
//   CamelCamelWinCheck makefiles <LiveSplitDir> <asl> <outLss> <outLayout> <debugLog:true|false>
//       Writes a 7-segment splits file (XMLRunSaver) and a layout = LiveSplit's standard
//       layout + the Scriptable Auto Splitter pointing at <asl> (XMLLayoutSaver).
//   CamelCamelWinCheck run <LiveSplitDir> <layout> <lss> <seconds> [startAfterSeconds]
//       Loads the layout exactly like LiveSplit (XMLLayoutFactory), runs the Scriptable
//       Auto Splitter (and asl-help) in a hidden window for <seconds>, and prints every
//       start/split/reset plus periodic autosplitter state. With startAfterSeconds the
//       LiveSplit timer is started by hand at that point (like pressing the split key).
// Nothing here touches the game's files or memory beyond what the autosplitter itself reads.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows.Forms;
using System.Xml;
using LiveSplit.Model;

static class Program
{
    static string LsDir;

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length < 3) { Console.WriteLine("usage: compile|makefiles|run <LiveSplitDir> ..."); return 2; }
        LsDir = Path.GetFullPath(args[1]);
        AppDomain.CurrentDomain.AssemblyResolve += Resolve;
        Directory.SetCurrentDirectory(LsDir);         // LiveSplit runs with its folder as the working directory
        try { return Real(args); }
        catch (Exception ex) { Console.WriteLine("FATAL: " + ex); return 3; }
    }

    static Assembly Resolve(object sender, ResolveEventArgs e)
    {
        string name = new AssemblyName(e.Name).Name;
        foreach (string dir in new[] { LsDir, Path.Combine(LsDir, "Components") })
        {
            string p = Path.Combine(dir, name + ".dll");
            if (File.Exists(p)) return Assembly.LoadFrom(p);
        }
        return null;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    static int Real(string[] args)
    {
        if (args[0] == "compile") return Checks.Compile(args[2]);
        if (args[0] == "makefiles") return Checks.MakeFiles(LsDir, args[2], args[3], args[4], args[5] == "true");
        if (args[0] == "run") return Checks.Run(LsDir, args[2], args[3], double.Parse(args[4], System.Globalization.CultureInfo.InvariantCulture),
            args.Length > 5 ? double.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture) : -1);
        Console.WriteLine("unknown mode");
        return 2;
    }
}

// asl-help finds LiveSplit through Application.OpenForms["TimerForm"].CurrentState, like in LiveSplit.
public class TimerForm : Form
{
    public LiveSplit.Model.LiveSplitState CurrentState { get; set; }
    public TimerForm() { Name = "TimerForm"; Text = "Camel Camel autosplitter check"; }
}

static class Checks
{
    public static int Compile(string asl)
    {
        try
        {
            var script = LiveSplit.ASL.ASLParser.Parse(File.ReadAllText(asl));
            Console.WriteLine("COMPILE OK: LiveSplit's ASL compiler accepted every action of " + Path.GetFileName(asl));
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine("COMPILE FAILED: " + ex.GetType().Name);
            Console.WriteLine(ex.Message);
            return 1;
        }
    }

    static LiveSplit.Model.LiveSplitState NewState(LiveSplit.Model.IRun run, Form form)
    {
        // LiveSplit fills this at program start; the settings factory reads it
        if (LiveSplit.UI.Components.ComponentManager.RaceProviderFactories == null)
            LiveSplit.UI.Components.ComponentManager.RaceProviderFactories = new Dictionary<string, LiveSplit.UI.Components.IRaceProviderFactory>();
        var settings = new LiveSplit.Options.SettingsFactories.StandardSettingsFactory().Create();
        var layoutSettings = new LiveSplit.Options.SettingsFactories.StandardLayoutSettingsFactory().Create();
        var state = new LiveSplit.Model.LiveSplitState(run, form, null, layoutSettings, settings);
        state.CurrentTimingMethod = LiveSplit.Model.TimingMethod.GameTime;
        return state;
    }

    static LiveSplit.Model.Run NewRun()
    {
        var run = new LiveSplit.Model.Run(new LiveSplit.Model.Comparisons.StandardComparisonGeneratorsFactory());
        run.GameName = "Camel Camel";
        run.CategoryName = "Any%";
        foreach (string n in new[] { "Pickaxe", "Trowel", "Boss Arena", "Boss Phase 1", "Boss Phase 2", "Boss Phase 3", "Finish" })
            run.AddSegment(n);
        return run;
    }

    public static int MakeFiles(string lsDir, string asl, string outLss, string outLayout, bool debugLog)
    {
        LiveSplit.UI.Components.ComponentManager.BasePath = lsDir;
        var run = NewRun();
        using (var fs = File.Create(outLss)) new LiveSplit.Model.RunSavers.XMLRunSaver().Save(run, fs);
        Console.WriteLine("wrote " + outLss);

        var form = new Form();
        var state = NewState(run, form);
        var layout = new LiveSplit.UI.LayoutFactories.StandardLayoutFactory().Create(state);
        layout.Mode = LiveSplit.UI.LayoutMode.Vertical;
        var ms = new MemoryStream();
        new LiveSplit.UI.LayoutSavers.XMLLayoutSaver().Save(layout, ms);

        var doc = new XmlDocument();
        doc.LoadXml(System.Text.Encoding.UTF8.GetString(ms.ToArray()).TrimStart('\uFEFF'));
        XmlNode components = doc.SelectSingleNode("/Layout/Components");
        XmlElement comp = doc.CreateElement("Component");
        XmlElement path = doc.CreateElement("Path"); path.InnerText = "LiveSplit.ScriptableAutoSplit.dll"; comp.AppendChild(path);
        XmlElement st = doc.CreateElement("Settings");
        Action<string, string> add = (k, v) => { XmlElement e = doc.CreateElement(k); e.InnerText = v; st.AppendChild(e); };
        add("Version", "1.5");
        add("ScriptPath", Path.GetFullPath(asl));
        add("Start", "True"); add("Split", "True"); add("Reset", "True");
        XmlElement custom = doc.CreateElement("CustomSettings");
        var values = new List<KeyValuePair<string, bool>>
        {
            new KeyValuePair<string, bool>("splits", true), new KeyValuePair<string, bool>("pickaxe", true),
            new KeyValuePair<string, bool>("trowel", true), new KeyValuePair<string, bool>("arena", true),
            new KeyValuePair<string, bool>("boss1", true), new KeyValuePair<string, bool>("boss2", true),
            new KeyValuePair<string, bool>("boss3", true), new KeyValuePair<string, bool>("finish", true),
            new KeyValuePair<string, bool>("options", true), new KeyValuePair<string, bool>("reset_title", false),
            new KeyValuePair<string, bool>("debug_log", debugLog),
        };
        foreach (var kv in values)
        {
            XmlElement s = doc.CreateElement("Setting");
            s.SetAttribute("id", kv.Key); s.SetAttribute("type", "bool"); s.InnerText = kv.Value ? "True" : "False";
            custom.AppendChild(s);
        }
        st.AppendChild(custom);
        comp.AppendChild(st);
        components.AppendChild(comp);
        var xs = new XmlWriterSettings { Indent = true, Encoding = new System.Text.UTF8Encoding(false) };
        using (var w = XmlWriter.Create(outLayout, xs)) doc.Save(w);
        Console.WriteLine("wrote " + outLayout + " (" + doc.SelectNodes("/Layout/Components/Component").Count + " components)");
        return 0;
    }

    public static int Run(string lsDir, string layoutPath, string lssPath, double seconds, double startAfter)
    {
        LiveSplit.UI.Components.ComponentManager.BasePath = lsDir;
        Trace.Listeners.Add(new TextWriterTraceListener(Console.Out));
        Trace.AutoFlush = true;

        var form = new TimerForm { ShowInTaskbar = false, WindowState = FormWindowState.Minimized, Opacity = 0 };
        AppDomain.CurrentDomain.FirstChanceException += (s2, e2) =>
        {
            var x = e2.Exception;
            if (x is System.IO.FileNotFoundException || x is System.Threading.ThreadAbortException) return;
            Console.WriteLine("  first-chance " + x.GetType().Name + ": " + x.Message.Split('\n')[0]);
        };
        // same 7 segments as the splits file (parsing .lss needs LiveSplit's native core; LiveSplit itself loads it)
        var lss = new XmlDocument(); lss.Load(lssPath);
        Console.WriteLine("splits file: " + lss.SelectSingleNode("/Run/GameName").InnerText + " / " + lss.SelectSingleNode("/Run/CategoryName").InnerText + ", " + lss.SelectNodes("/Run/Segments/Segment").Count + " segments");
        LiveSplit.Model.IRun run = NewRun();
        var state = NewState(run, form);
        form.CurrentState = state;
        LiveSplit.UI.ILayout layout;
        using (var fs = File.OpenRead(layoutPath)) layout = new LiveSplit.UI.LayoutFactories.XMLLayoutFactory(fs).Create(state);
        state.Layout = layout;
        Console.WriteLine("layout loaded: " + string.Join(", ", layout.LayoutComponents.Select(c => c.Path).ToArray()));
        var asl = layout.Components.OfType<LiveSplit.UI.Components.ASLComponent>().FirstOrDefault();
        if (asl == null) { Console.WriteLine("NO Scriptable Auto Splitter component in the layout"); return 1; }

        var sw = Stopwatch.StartNew();
        Func<string> gt = () => state.CurrentTime.GameTime.HasValue ? state.CurrentTime.GameTime.Value.TotalSeconds.ToString("F7", System.Globalization.CultureInfo.InvariantCulture) : "-";
        state.OnStart += (s, e) => Console.WriteLine(string.Format("[{0,7:F2}s] >>> START (game time {1})", sw.Elapsed.TotalSeconds, gt()));
        state.OnSplit += (s, e) => Console.WriteLine(string.Format("[{0,7:F2}s] >>> SPLIT -> now on segment {1}/{2}, game time {3}", sw.Elapsed.TotalSeconds, state.CurrentSplitIndex + 1, state.Run.Count, gt()));
        state.OnReset += (s, e) => Console.WriteLine(string.Format("[{0,7:F2}s] >>> RESET", sw.Elapsed.TotalSeconds));

        var status = new Timer { Interval = 5000 };
        status.Tick += (s, e) =>
        {
            string v = "";
            try
            {
                var script = asl.Script;
                if (script != null)
                {
                    var d = (IDictionary<string, object>)script.Vars;
                    Func<string, string> g = k => d.ContainsKey(k) && d[k] != null ? d[k].ToString() : "-";
                    v = " | bound=" + g("Bound") + " timerState=" + g("MState") + " rawIgt=" + (d.ContainsKey("LastIgt") ? ((double)d["LastIgt"]).ToString("R", System.Globalization.CultureInfo.InvariantCulture) : "-")
                        + " loads=" + g("MLoads") + " scans=" + g("ScanNo")
                        + " items=" + (d.ContainsKey("Items") ? ((System.Collections.ICollection)d["Items"]).Count.ToString() : "-") + " boss=" + g("Boss")
                        + " ver=" + (script.GameVersion ?? "");
                }
                else v = " | script not loaded";
            }
            catch (Exception ex) { v = " | vars unavailable: " + ex.Message; }
            Console.WriteLine(string.Format("[{0,7:F2}s] status: LiveSplit {1} segment {2}/{3} game time {4}{5}", sw.Elapsed.TotalSeconds, state.CurrentPhase, state.CurrentSplitIndex + 1, state.Run.Count, gt(), v));
        };
        status.Start();
        if (startAfter >= 0)
        {
            var starter = new Timer { Interval = Math.Max(1, (int)(startAfter * 1000)) };
            starter.Tick += (s, e) => { starter.Stop(); Console.WriteLine("starting the LiveSplit timer by hand"); new LiveSplit.Model.TimerModel { CurrentState = state }.Start(); };
            starter.Start();
        }
        var stop = new Timer { Interval = (int)(seconds * 1000) };
        stop.Tick += (s, e) => { stop.Stop(); form.Close(); };
        stop.Start();
        Application.Run(form);
        status.Stop();
        try { asl.Dispose(); } catch (Exception ex) { Console.WriteLine("dispose: " + ex.Message); }
        Console.WriteLine("done; LiveSplit phase " + state.CurrentPhase + ", segment " + (state.CurrentSplitIndex + 1));
        return 0;
    }
}
