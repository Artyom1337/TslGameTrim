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
        Check("close now does nothing while the game is starting",
            new Engine().Tick(new[] { P(1, 31, false), P(2, 150, true) }, 0, true).ToClose.Count == 0);

        string dir = Path.Combine(Path.GetTempPath(), "TslGameTrimTest" + Guid.NewGuid().ToString("N"));
        Settings s = new Settings(dir);
        s.DelaySec = 180; s.Language = "ru"; s.Notify = false; s.Save();
        Settings r = new Settings(dir); r.Load();
        Check("settings survive a restart", r.DelaySec == 180 && r.Language == "ru" && !r.Notify && r.Log);
        Check("pause grows step by step", r.IncreaseDelay() && r.DelaySec == 300 && !r.IncreaseDelay());
        File.WriteAllText(Path.Combine(dir, "settings.ini"), "PauseSec=-5\nGameFromMB=abc\njunk");
        r = new Settings(dir); r.Load();
        Check("broken settings are safe", r.DelaySec == 5 && r.GameMinMB == 300);
        Directory.Delete(dir, true);

        Console.WriteLine(passed + " passed, " + failed + " failed");
        return failed == 0 ? 0 : 1;
    }
}
