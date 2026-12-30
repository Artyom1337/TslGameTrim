using System;
using System.Collections.Generic;
using System.IO;
using TslGameTrim;

static class EngineTests
{
    const long MB = 1024 * 1024;
    static int failed, passed;

    static ProcInfo P(int pid, int mb, bool window) { return P(pid, mb, window, @"D:\Games\TslGame.exe"); }
    static ProcInfo P(int pid, int mb, bool window, string path)
    {
        ProcInfo p = new ProcInfo();
        p.Pid = pid; p.Start = pid; p.WorkingSet = mb * MB; p.PrivateBytes = mb * MB; p.HasWindow = window; p.Path = path;
        return p;
    }

    static void Check(string name, bool ok)
    {
        if (ok) passed++; else failed++;
        Console.WriteLine((ok ? "ok    " : "FAIL  ") + name);
    }

    // Runs ticks every 2 s; returns the time of the first close, or -1.
    static double Run(Engine e, double from, double to, Func<double, ProcInfo[]> world, List<int> closed)
    {
        for (double t = from; t <= to; t += 2)
        {
            Decision d = e.Tick(world(t), t, false);
            if (d.ToClose.Count > 0)
            {
                foreach (ProcInfo p in d.ToClose) closed.Add(p.Pid);
                return t;
            }
        }
        return -1;
    }

    static bool SetMode(Settings s, int mode) { s.Mode = mode; return s.Mode == mode; }

    // Every language must have the same keys as English, with the same {0} placeholders.
    static void CheckLanguages()
    {
        Dictionary<string, string> en = Read(@"src\lang\en.txt");
        foreach (string file in Directory.GetFiles(@"src\lang", "*.txt"))
        {
            Dictionary<string, string> other = Read(file);
            List<string> bad = new List<string>();
            foreach (string key in en.Keys)
                if (!other.ContainsKey(key) || other[key] == "" || Marks(other[key]) != Marks(en[key])) bad.Add(key);
            foreach (string key in other.Keys) if (!en.ContainsKey(key)) bad.Add(key);
            Check("language " + Path.GetFileName(file) + (bad.Count == 0 ? "" : ": " + string.Join(", ", bad.ToArray())), bad.Count == 0);
        }
    }

    static Decision At(Phase phase)
    {
        Decision d = new Decision();
        d.Phase = phase;
        if (phase != Phase.NoGame && phase != Phase.Loading) d.Main = P(2, 3000, true);
        return d;
    }

    static void CheckBackgroundRun()
    {
        const double none = double.NaN;
        BackgroundRun b = new BackgroundRun();
        Check("nothing to wait for without a game", b.IsDone(At(Phase.NoGame), none, false, 0));
        b.Expect(0);
        Check("waits for the game to appear", !b.IsDone(At(Phase.NoGame), none, false, 179) && b.IsDone(At(Phase.NoGame), none, false, 180));
        Check("a new launch prolongs the wait", !Expecting(b, 200).IsDone(At(Phase.NoGame), none, false, 379));

        b = new BackgroundRun();
        Check("stays while the game loads", !b.IsDone(At(Phase.Loading), none, false, 0) && !b.IsDone(At(Phase.Loading), none, false, 899));
        Check("does not wait for loading forever", b.IsDone(At(Phase.Loading), none, false, 900));
        Check("stays while the pause is running", !b.IsDone(At(Phase.Waiting), none, false, 5000));

        b = new BackgroundRun();
        Check("stays for a minute after closing", !b.IsDone(At(Phase.Watching), 10, false, 10) && !b.IsDone(At(Phase.Watching), 10, false, 70)
            && b.IsDone(At(Phase.Watching), 10, false, 71));
        b = new BackgroundRun();
        Check("gives a late extra process 3 minutes", !b.IsDone(At(Phase.Watching), none, false, 100) && !b.IsDone(At(Phase.Watching), none, false, 279)
            && b.IsDone(At(Phase.Watching), none, false, 280));
        Check("leaves after the attempt limit", b.IsDone(At(Phase.Stopped), none, false, 281) && !b.IsDone(At(Phase.Stopped), 250, false, 281));
        Check("leaves when paused", b.IsDone(At(Phase.Waiting), none, true, 282));
    }

    static BackgroundRun Expecting(BackgroundRun b, double now) { b.Expect(now); return b; }

    static void CheckTask()
    {
        System.Xml.XmlDocument x = new System.Xml.XmlDocument(), q = new System.Xml.XmlDocument();
        x.LoadXml(Installer.TaskXml("PC\\A & B", @"C:\Program Files\R&D\a.exe"));
        q.LoadXml(x.GetElementsByTagName("Subscription")[0].InnerText);
        Check("task starts with the game", q.DocumentElement.Name == "QueryList" && x.GetElementsByTagName("LogonTrigger").Count == 0
            && x.GetElementsByTagName("Command")[0].InnerText == @"C:\Program Files\R&D\a.exe"
            && x.GetElementsByTagName("Arguments")[0].InnerText == Installer.GameArgument);
    }

    static void CheckUpdates()
    {
        string hash = new string('a', 64);
        string good = "https://github.com/" + AppInfo.Repository + "/releases/download/v1.3.0/" + AppInfo.ExeName;
        Release r = Updater.Parse(ReleaseJson("v1.3.0", good, "sha256:" + hash));
        Check("release is read", r.Version == new Version(1, 3, 0) && r.FileUrl == good && r.Sha256 == hash);
        Check("release file from another address is refused",
            Updater.Parse(ReleaseJson("v1.3.0", "https://example.com/" + AppInfo.ExeName, "sha256:" + hash)).FileUrl == null);
        Check("release file without a checksum is refused", Updater.Parse(ReleaseJson("v1.3.0", good, "")).FileUrl == null);
        Check("only newer versions count", r.IsNewerThan(new Version(1, 2, 9)) && !r.IsNewerThan(new Version(1, 3, 0)) && !r.IsNewerThan(new Version(1, 10, 0)));
        Check("small fixes are not important", !r.IsImportantFor(new Version(1, 3, 9)) && r.IsImportantFor(new Version(1, 2, 0)));
        Check("checksum is compared", Updater.Matches(new byte[0], "E3B0C44298FC1C149AFBF4C8996FB92427AE41E4649B934CA495991B7852B855") && !Updater.Matches(new byte[1], hash));

        Settings s = new Settings("none");
        DateTime now = new DateTime(2026, 5, 20, 12, 0, 0);
        bool atStart = s.IsUpdateCheckDue(now, false) && !s.IsUpdateCheckDue(now, true);
        s.UpdateDays = 7;
        bool first = s.IsUpdateCheckDue(now, true);
        s.LastCheck = Settings.Stamp(now.AddDays(-6)); bool early = s.IsUpdateCheckDue(now, false);
        s.LastCheck = Settings.Stamp(now.AddDays(-7)); bool due = s.IsUpdateCheckDue(now, true);
        s.UpdateDays = 0;
        Check("update checks follow the schedule", atStart && first && !early && due && !s.IsUpdateCheckDue(now, false));

        string epic = "{\"DisplayName\":\"PUBG: BATTLEGROUNDS\",\"CatalogNamespace\":\"ab1\",\"CatalogItemId\":\"cd2\",\"AppName\":\"ef3\"}";
        Check("Epic Games manifest", GameLauncher.EpicAddress(epic) == "com.epicgames.launcher://apps/ab1%3Acd2%3Aef3?action=launch&silent=true");
        Check("other or odd manifests are ignored", GameLauncher.EpicAddress(epic.Replace("PUBG", "Other")) == null &&
            GameLauncher.EpicAddress(epic.Replace("ef3", "ef3\\\" /x")) == null);
    }

    static string ReleaseJson(string tag, string url, string digest)
    {
        return "{\"tag_name\":\"" + tag + "\",\"assets\":[{\"name\":\"SHA256SUMS.txt\"},{\"name\":\"" + AppInfo.ExeName +
            "\",\"browser_download_url\":\"" + url + "\",\"digest\":\"" + digest + "\"}]}";
    }

    static Dictionary<string, string> Read(string file)
    {
        using (StreamReader r = new StreamReader(file)) return Strings.Parse(r);
    }

    static string Marks(string s) { return (s.Contains("{0}") ? "0" : "") + (s.Contains("{1}") ? "1" : ""); }

    static int Main()
    {
        List<int> c = new List<int>();

        Check("single process is never closed",
            Run(new Engine(), 0, 3600, t => new[] { P(1, 31, false) }, c) < 0 &&
            Run(new Engine(), 0, 3600, t => new[] { P(1, 4000, true) }, c) < 0);

        Check("two small processes at launch are left alone",
            Run(new Engine(), 0, 3600, t => new[] { P(1, 31, false), P(2, 45, true) }, c) < 0);

        c.Clear();
        double at = Run(new Engine(), 0, 600, t => new[] { P(1, 31, false), P(2, 3000, true) }, c);
        Check("helper is closed after the pause, game is not", at == 10 && c.Count == 1 && c[0] == 1);

        // Numbers from a real launch: the game has no window yet and only part of its memory is loaded.
        c.Clear();
        at = Run(new Engine(), 0, 600, t => {
            ProcInfo g = P(2, 53, false); g.PrivateBytes = 343 * MB;
            ProcInfo h = P(1, 31, false); h.PrivateBytes = 23 * MB;
            return new[] { h, g };
        }, c);
        Check("game is recognized while it is still starting", at == 10 && c.Count == 1 && c[0] == 1);

        // Slow PC: the game becomes large enough only at t = 200.
        c.Clear();
        at = Run(new Engine(), 0, 900, t => new[] { P(1, 31, false), P(2, t < 200 ? 150 : 400, false) }, c);
        Check("slow PC: pause counts from the recognized game", at == 210 && c.Count == 1 && c[0] == 1);

        Check("growing process is not a helper",
            Run(new Engine(), 0, 18, t => new[] { P(1, 10 + (int)t * 2, false), P(2, 3000, true) }, c) < 0);
        at = Run(new Engine(), 0, 600, t => new[] { P(1, t < 20 ? 10 + (int)t : 31, false), P(2, 3000, true) }, c);
        Check("process is closed once it stops growing", at >= 24 && at <= 28);

        Check("swapped-out large process is not a helper",
            Run(new Engine(), 0, 600, t => { ProcInfo g = P(1, 20, false); g.PrivateBytes = 500 * MB; return new[] { g, P(2, 6000, true) }; }, c) < 0);

        c.Clear();
        Run(new Engine(), 0, 600, t => new[] { P(1, 31, false), P(2, 3000, true), P(3, 32, false) }, c);
        Check("three processes: both helpers are closed", c.Count == 2 && !c.Contains(2));

        Check("small process with a window is left alone",
            Run(new Engine(), 0, 600, t => new[] { P(1, 31, true), P(2, 3000, true) }, c) < 0);
        Check("process from another folder is left alone",
            Run(new Engine(), 0, 600, t => new[] { P(1, 31, false, @"C:\x\TslGame.exe"), P(2, 3000, true) }, c) < 0);
        Check("process above the size limit is left alone",
            Run(new Engine(), 0, 600, t => new[] { P(1, 80, false), P(2, 3000, true) }, c) < 0);

        c.Clear();
        at = Run(new Engine(), 0, 900, t => t < 300 ? new[] { P(2, 3000, true) } : new[] { P(2, 3000, true), P(5, 31, false) }, c);
        Check("late helper is closed once it has aged", at == 306 && c[0] == 5);

        Engine e = new Engine();
        ProcInfo[] both = { P(1, 31, false), P(2, 3000, true) };
        int closes = 0;
        for (double t = 0; t < 3600; t += 2)
            if (e.Tick(both, t, false).ToClose.Count > 0) { closes++; e.ReportAttempt(true, t); }
        Check("stops after the attempt limit", closes == Engine.MaxAttempts);

        e = new Engine();
        at = Run(e, 0, 600, t => both, c);
        e.ReportAttempt(true, at);
        Check("game exit right after closing is reported", e.Tick(new ProcInfo[0], at + 5, false).GameExitedAfterClose);
        e = new Engine();
        at = Run(e, 0, 600, t => both, c);
        e.ReportAttempt(true, at);
        for (double t = at + 2; t < at + 100; t += 2) e.Tick(new[] { P(2, 3000, true) }, t, false);
        Check("normal exit later is not reported", !e.Tick(new ProcInfo[0], at + 100, false).GameExitedAfterClose);

        // Anti-cheat hides the start time of the game from t = 4 on.
        c.Clear();
        at = Run(new Engine(), 0, 600, t => {
            ProcInfo g = P(2, 3000, true);
            if (t >= 4) { g.Start = 0; g.Path = null; }
            return new[] { P(1, 31, false), g };
        }, c);
        Check("hidden start time does not look like a restart", at == 10 && c.Count == 1 && c[0] == 1);

        at = Run(new Engine(), 0, 600, t => {
            ProcInfo g = P(2, 3000, true);
            g.Start = t < 6 ? 2 : 99;
            return new[] { P(1, 31, false), g };
        }, c);
        Check("restarted game with the same PID starts a new pause", at == 16);

        Check("close now skips the pause", new Engine().Tick(both, 0, true).ToClose.Count == 1);
        Decision both2 = new Engine().Tick(both, 0, true);
        both2.Helpers.Clear();
        Check("list to show and list to close are separate", both2.ToClose.Count == 1);
        Check("close now does nothing while the game is starting",
            new Engine().Tick(new[] { P(1, 31, false), P(2, 150, true) }, 0, true).ToClose.Count == 0);

        string dir = Path.Combine(Path.GetTempPath(), "TslGameTrimTest" + Guid.NewGuid().ToString("N"));
        Settings s = new Settings(dir);
        s.DelaySec = 180; s.Language = "ru"; s.Notify = false; s.Save();
        Settings r = new Settings(dir); r.Load();
        Check("settings survive a restart", r.DelaySec == 180 && r.Language == "ru" && !r.Notify && r.Log);
        Check("pause grows step by step", r.IncreaseDelay() && r.DelaySec == 300 && !r.IncreaseDelay());
        Settings m = new Settings(dir);
        Check("ready-made modes", m.Mode == Settings.Normal && SetMode(m, Settings.Careful) && m.DelaySec == 120 && SetMode(m, Settings.Wide)
            && m.SmallMaxMB == 100 && SetMode(m, Settings.Normal) && m.DelaySec == 10 && m.IncreaseDelay() && m.Mode == -1);
        File.WriteAllText(Path.Combine(dir, "settings.ini"), "PauseSec=-5\nGameFromMB=abc\njunk");
        r = new Settings(dir); r.Load();
        Check("broken settings are safe", r.DelaySec == 5 && r.GameMinMB == 300);

        Settings p = new Settings(dir);
        p.Paused = true; p.Crashed = true; p.Save();
        r = new Settings(dir); r.Load();
        Check("pause and crash are remembered", r.Paused && r.Crashed && !new Settings(dir).Paused);

        Settings n = new Settings(dir);
        n.CountClosed(new DateTime(2026, 1, 2, 3, 4, 0)); n.CountClosed(new DateTime(2026, 1, 2, 5, 6, 0)); n.Save();
        r = new Settings(dir); r.Load();
        DateTime last;
        Check("counter survives a restart", r.ClosedTotal == 2 && Settings.TryRead(r.LastClosed, out last) && last.Hour == 5);
        Directory.Delete(dir, true);

        CheckBackgroundRun();
        CheckTask();
        CheckLanguages();
        Check("donation currency follows the language", AppInfo.DonateUrl("ru").EndsWith("?currency=RUB") && AppInfo.DonateUrl("de").EndsWith("=EUR")
            && AppInfo.DonateUrl("fr").EndsWith("=EUR") && AppInfo.DonateUrl("en").EndsWith("=USD") && AppInfo.DonateUrl("ko").EndsWith("=USD"));
        foreach (string code in Strings.Languages) Check("flag for " + code, File.Exists(@"assets\flags\" + code + ".png"));
        CheckUpdates();

        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
