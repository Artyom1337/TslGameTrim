using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: AssemblyTitle("TslGameTrim")]
[assembly: AssemblyProduct("TslGameTrim")]
[assembly: TargetFramework(".NETFramework,Version=v4.6.2")]
[assembly: AssemblyVersion("0.2.0.0")]
[assembly: AssemblyFileVersion("0.2.0.0")]

namespace TslGameTrim
{
    static class Program
    {
#if DEV
        private const string Prefix = @"Local\TslGameTrim.Dev.";
#else
        private const string Prefix = @"Local\TslGameTrim.";
#endif

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string game = "TslGame";
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TslGameTrim");
#if DEV
            // Test build: runs without administrator rights against a stand-in for the game.
            game = "FakeTslGame";
            dir = Path.Combine(Application.StartupPath, "dev-data");
#endif
            Settings settings = new Settings(dir);
            try { settings.Load(); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            Strings.Use(settings.Language);

            using (Mutex mutex = new Mutex(false, Prefix + "Running"))
            using (EventWaitHandle show = new EventWaitHandle(false, EventResetMode.AutoReset, Prefix + "Show"))
            using (EventWaitHandle quit = new EventWaitHandle(false, EventResetMode.AutoReset, Prefix + "Quit"))
            using (EventWaitHandle expect = new EventWaitHandle(false, EventResetMode.AutoReset, Prefix + "Expect"))
            {
                bool updated = Array.IndexOf(args, "--updated") >= 0;
                bool byGame = Array.IndexOf(args, Installer.GameArgument) >= 0;     // Windows saw the game starting
                // If the program is already running, it only needs to know. Wait a little: it may be closing right now.
                if (byGame) expect.Set();
                bool owned = Acquire(mutex, updated ? 15000 : byGame ? 5000 : 0);    // the old version is still closing
                try
                {
#if !DEV
                    if (!byGame && Installer.InstalledCopyDiffers() && MessageBox.Show(Strings.T("updateask"), "TslGameTrim",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        if (!owned) { quit.Set(); owned = Acquire(mutex, 10000); }
                        if (owned) Installer.CopyToProgramFiles();
                    }
#endif
                    if (!owned)
                    {
                        if (byGame) return;
                        show.Set();
                        owned = Acquire(mutex, 2000);
                        if (!owned) return;
                    }
                    show.Reset();
                    quit.Reset();
                    expect.Reset();

                    bool automatic = byGame;
#if !DEV
                    if (!Installer.InstalledCopyDiffers()) UpgradeTask(settings);
                    automatic |= Installer.StartsWithGame;
#endif
                    bool openWindow = !byGame && Array.IndexOf(args, "--tray") < 0;     // --tray: autostart of version 0.1
                    TrayApp app = new TrayApp(settings, new Processes(game), automatic, openWindow, updated);
                    app.Listen(show, quit, expect);
                    if (byGame) app.ExpectGame();
                    Application.Run(app);
                }
                catch (Exception e)
                {
                    settings.WriteLog("Fatal: " + e);
                    MessageBox.Show(Strings.T("error", e.Message), "TslGameTrim", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally { if (owned) mutex.ReleaseMutex(); }
            }
        }

#if !DEV
        private static void UpgradeTask(Settings settings)
        {
            try { Installer.UpgradeTask(); }
            catch (Exception e) { settings.WriteLog("Autostart: " + e.Message); }
        }
#endif

        private static bool Acquire(Mutex m, int ms)
        {
            try { return m.WaitOne(ms); }
            catch (AbandonedMutexException) { return true; }
        }
    }

    sealed class TrayApp : ApplicationContext
    {
        private const int IdleMs = 3000, ActiveMs = 1000, CalmMs = 10000;
        private const int StopWaitSec = 10;     // the game gets this long to close by itself

        private readonly Settings settings;
        private readonly Processes processes;
        private readonly Engine engine = new Engine();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly NotifyIcon tray = new NotifyIcon();
        private MenuItem statusItem, pauseItem;
        private MainWindow window;
        private Phase lastPhase = Phase.NoGame;
        private int lastCount;
        private readonly BackgroundRun run = new BackgroundRun();
        private bool automatic;             // Windows starts the program together with the game: no need to stay
        private bool finished;
        private bool closedInThisGame, dispatcherHooked;
        private ViewState view = new ViewState();
        private ProcInfo stopping;          // the user asked to close this game
        private double stopAt;
        private int stoppedPid;
        private double closedAt;
        private Release update;             // a newer version, if there is one
        private bool checking, checkedSinceStart;
        private double nextCheckAt = 20;    // seconds since start: let the network connect after the logon

        public TrayApp(Settings s, Processes p, bool automatic, bool openWindow, bool updated)
        {
            this.automatic = automatic;
            settings = s;
            processes = p;
            Shell.AllowTaskbarCreated();
            using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.ico"))
                tray.Icon = new Icon(st, SystemInformation.SmallIconSize);
            tray.MouseClick += delegate(object o, MouseEventArgs e) { if (e.Button == MouseButtons.Left) OpenWindow(); };
            tray.BalloonTipClicked += delegate { OpenWindow(); };
            BuildMenu();
            tray.Visible = !automatic;
            ApplySettings();
            settings.WriteLog("Started, version " + AppInfo.Version);

            // A failed click must not stop the program from watching the game.
            Application.ThreadException += delegate(object o, ThreadExceptionEventArgs e) { Failed(e.Exception); };

            timer.Tick += delegate
            {
                Tick(false);
                if (automatic && finished && window == null && stopping == null) Leave();
            };
            timer.Interval = ActiveMs;
            timer.Start();
            Tick(false);
            if (openWindow) OpenWindow();
            if (updated) Tell(Strings.T("update.done", AppInfo.Version));
        }

        /// <summary>Signals from a second launch of the program.</summary>
        public void Listen(WaitHandle show, WaitHandle quit, WaitHandle expect)
        {
            SynchronizationContext ui = new WindowsFormsSynchronizationContext();
            OnSignal(show, ui, OpenWindow);
            OnSignal(quit, ui, ExitThread);
            OnSignal(expect, ui, ExpectGame);
        }

        /// <summary>The game is starting: stay until its extra process has been dealt with.</summary>
        public void ExpectGame() { run.Expect(clock.Elapsed.TotalSeconds); }

        private void Leave()
        {
            settings.WriteLog("Nothing left to do, exiting");
            ExitThread();
        }

        private static void OnSignal(WaitHandle signal, SynchronizationContext ui, Action action)
        {
            ThreadPool.RegisterWaitForSingleObject(signal, delegate { ui.Post(delegate { action(); }, null); }, null, Timeout.Infinite, false);
        }

        private void BuildMenu()
        {
            ContextMenu old = tray.ContextMenu;
            statusItem = new MenuItem();
            statusItem.Enabled = false;
            pauseItem = new MenuItem(Strings.T("pause"), delegate { TogglePause(); });
            MenuItem open = new MenuItem(Strings.T("tray.open"), delegate { OpenWindow(); });
            open.DefaultItem = true;
            tray.ContextMenu = new ContextMenu(new[] {
                statusItem,
                new MenuItem("-"),
                open,
                new MenuItem(Strings.T("launch"), delegate { LaunchGame(); }),
                new MenuItem(Strings.T("closenow"), delegate { Tick(true); }),
                pauseItem,
                new MenuItem("-"),
                new MenuItem(Strings.T("tray.exit"), delegate { ExitThread(); })
            });
            if (old != null) old.Dispose();
        }

        private void ApplySettings()
        {
            engine.DelaySec = settings.DelaySec;
            engine.GameMinMB = settings.GameMinMB;
            engine.SmallMaxMB = settings.SmallMaxMB;
        }

        private void TogglePause()
        {
            settings.Paused = !settings.Paused;
            SaveSettings();
            Tick(false);
        }

        private void Tick(bool force)
        {
            // While paused the engine still follows the game, it just does not act.
            double now = clock.Elapsed.TotalSeconds;
            List<ProcInfo> procs = processes.Scan();
            Decision d = engine.Tick(procs, now, force);
            if (d.GameExitedAfterClose && stoppedPid == 0) GameExited();
            if (d.Main != null && d.Main.Pid != stoppedPid) stoppedPid = 0;
            if (settings.Crashed && closedInThisGame && now - closedAt > Engine.CrashWindowSec) SetCrashed(false);
            ContinueStopping(d, now);
            if (d.Main == null) closedInThisGame = false;
            if (d.Phase != lastPhase || procs.Count != lastCount)
            {
                settings.WriteLog("State: " + d.Phase);
                foreach (ProcInfo p in procs)
                    settings.WriteLog("    " + Describe(p) + (d.Main == p ? ", the game" : ""));
                lastCount = procs.Count;
                lastPhase = d.Phase;
            }
            if (d.ToClose.Count > 0 && (force || !settings.Paused)) CloseHelpers(d, now);
            else if (force) Tell(Strings.T("nothing"));

            view = new ViewState();
            view.Phase = d.Phase;
            view.SecondsLeft = d.SecondsLeft;
            view.Paused = settings.Paused;
            view.ClosedInThisGame = closedInThisGame;
            view.Crashed = settings.Crashed;
            view.Main = d.Main;
            view.Helpers = d.Helpers;
            ShowState();
            finished = run.IsDone(d, closedInThisGame ? closedAt : double.NaN, settings.Paused, now);
            bool active = d.Phase == Phase.Loading || d.Phase == Phase.Waiting || window != null;
            // The game is running and the work is done: look rarely, leave the processor to the game.
            bool calm = (d.Phase == Phase.Watching || d.Phase == Phase.Stopped) && now - closedAt > Engine.CrashWindowSec;
            timer.Interval = active ? ActiveMs : calm ? CalmMs : IdleMs;

            // Never in the middle of a game.
            if (d.Phase == Phase.NoGame && now >= nextCheckAt && (window != null || !automatic))
            {
                nextCheckAt = now + 1800;
                Updater.CleanUp();
                if (settings.IsUpdateCheckDue(DateTime.Now, checkedSinceStart)) CheckForUpdate(false);
            }
        }

        private async void CheckForUpdate(bool asked)
        {
            if (checking) return;
            checking = true;
            if (window != null) window.ShowUpdate(null, Strings.T("update.checking"));
            string status;
            try
            {
                Release r = await Task.Run(new Func<Release>(Updater.GetLatest));
                checkedSinceStart = true;
                settings.LastCheck = Settings.Stamp(DateTime.Now);
                SaveSettings();
                bool newer = r != null && r.IsNewerThan(AppInfo.Version);
                update = newer && (asked || r.Version.ToString() != settings.SkipVersion) ? r : null;
                status = newer ? Strings.T("update.available", r.Version) : Strings.T("update.latest");
                if (update != null && !asked && window == null && r.IsImportantFor(AppInfo.Version)) Balloon(status);
            }
            catch (Exception e)
            {
                settings.WriteLog("Update check: " + e.Message);
                status = Strings.T("update.failed");
            }
            checking = false;
            if (window != null) window.ShowUpdate(update, status);
        }

        private async void InstallUpdate()
        {
            if (checking || update == null) return;
            if (update.FileUrl == null) { Shell.Open(update.Page); return; }
            checking = true;
            if (window != null) window.ShowUpdate(null, Strings.T("update.loading"));
            Release r = update;
            try
            {
                byte[] file = await Task.Run(delegate { return Updater.Download(r); });
                Updater.InstallAndStart(file);
                settings.WriteLog("Updating to " + r.Version);
                ExitThread();
            }
            catch (Exception e)
            {
                settings.WriteLog("Update: " + e);
                checking = false;
                if (window != null) window.ShowUpdate(update, Strings.T("update.broken"));
                Tell(Strings.T("update.broken"));
            }
        }

        private void SkipUpdate()
        {
            if (update == null) return;
            settings.SkipVersion = update.Version.ToString();
            update = null;
            SaveSettings();
            if (window != null) window.ShowUpdate(null, "");
        }

        private void LaunchGame()
        {
            string address = GameLauncher.FindGame();
            if (address == null) { Tell(Strings.T("launch.notfound")); return; }
            settings.WriteLog("Launching the game");
            ExpectGame();
            Shell.Open(address);
            Tell(Strings.T("launch.started"));
        }

        private void CloseHelpers(Decision d, double now)
        {
            bool any = false;
            foreach (ProcInfo p in d.ToClose)
            {
                string error = processes.Close(p);
                settings.WriteLog(error == null ? "Closed " + Describe(p) : "Failed to close " + Describe(p) + ": " + error);
                Balloon(error == null ? Strings.T("closed", Mb(p.WorkingSet)) : Strings.T("failed", error));
                if (error != null) continue;
                any = true;
                closedInThisGame = true;
                closedAt = now;
                d.Helpers.Remove(p);
                settings.CountClosed(DateTime.Now);
            }
            if (d.Helpers.Count == 0) d.Phase = Phase.Watching;
            engine.ReportAttempt(any, now);
            if (any) SaveSettings();
        }

        // Only after the user has confirmed it in the window.
        private void StopGame()
        {
            if (view.Main == null) return;
            stopping = view.Main;
            stoppedPid = stopping.Pid;
            bool asked = processes.AskToClose(stopping);
            stopAt = clock.Elapsed.TotalSeconds + (asked ? StopWaitSec : 0);
            settings.WriteLog("Closing the game at the user's request: " + Describe(stopping));
            Tell(Strings.T("game.closing"));
        }

        private void ContinueStopping(Decision d, double now)
        {
            if (stopping == null) return;
            if (d.Main == null || d.Main.Pid != stopping.Pid) { stopping = null; return; }
            if (now < stopAt) return;
            string error = processes.Close(stopping);
            settings.WriteLog(error == null ? "The game was ended" : "Failed to end the game: " + error);
            if (error != null) Tell(Strings.T("failed", error));
            stopping = null;
        }

        private void GameExited()
        {
            settings.WriteLog("The game exited within " + Engine.CrashWindowSec + " s after the cleanup");
            SetCrashed(true);
            if (!settings.IncreaseDelay()) return;
            engine.DelaySec = settings.DelaySec;
            settings.WriteLog("Pause increased to " + settings.DelaySec + " s");
            SaveSettings();
            if (window != null) window.ShowDelay();
            Balloon(Strings.T("longer", settings.DelaySec));
        }

        // Saved, because the program may be gone by the time the user opens its window.
        private void SetCrashed(bool value)
        {
            settings.Crashed = value;
            SaveSettings();
        }

        private void Failed(Exception e)
        {
            settings.WriteLog("Error: " + e);
            Tell(Strings.T("error", e.Message));
        }

        private void SaveSettings()
        {
            try { settings.Save(); }
            catch (Exception e) { settings.WriteLog("Could not save settings: " + e.Message); }
        }

        private void ShowState()
        {
            string text = Strings.T("tray." + (settings.Paused ? "paused" : view.Phase.ToString().ToLowerInvariant()), view.SecondsLeft);
            if (statusItem.Text != text) statusItem.Text = text;
            pauseItem.Checked = settings.Paused;
            string tip = "TslGameTrim: " + text;
            if (tip.Length > 63) tip = tip.Substring(0, 63);    // Windows Forms limit
            if (tray.Text != tip) tray.Text = tip;
            if (window != null) window.Update(view);
        }

        private void Balloon(string text)
        {
            if (settings.Notify) ShowBalloon(text);
        }

        // The answer to a click: in the window if it is open, otherwise next to the clock.
        private void Tell(string text)
        {
            if (window != null) window.ShowMessage(text); else ShowBalloon(text);
        }

        private void ShowBalloon(string text)
        {
            tray.Visible = true;    // Windows shows no message without an icon
            tray.ShowBalloonTip(4000, "TslGameTrim", text, ToolTipIcon.None);
        }

        private void OpenWindow()
        {
            if (window != null) { window.Activate(); return; }
            if (!dispatcherHooked)
            {
                dispatcherHooked = true;
                // Drawing without the graphics card takes a third of the memory and leaves the card to the game.
                System.Windows.Media.RenderOptions.ProcessRenderMode = System.Windows.Interop.RenderMode.SoftwareOnly;
                System.Windows.Threading.Dispatcher.CurrentDispatcher.UnhandledException +=
                    delegate(object o, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e) { e.Handled = true; Failed(e.Exception); };
            }
            nextCheckAt = Math.Min(nextCheckAt, clock.Elapsed.TotalSeconds + 2);
            window = new MainWindow(settings, Installer.AutostartEnabled);
            window.AutostartChanged += delegate(bool on) { automatic = on; tray.Visible = !on; };
            window.SettingsChanged += delegate { ApplySettings(); BuildMenu(); ShowState(); };
            window.CloseNowClicked += delegate { Tick(true); };
            window.StopGameConfirmed += delegate { StopGame(); };
            window.CrashAnswered += delegate { SetCrashed(false); };
            window.LaunchClicked += delegate { LaunchGame(); };
            window.CheckUpdateClicked += delegate { CheckForUpdate(true); };
            window.InstallUpdateClicked += delegate { InstallUpdate(); };
            window.SkipUpdateClicked += delegate { SkipUpdate(); };
            window.PauseClicked += delegate { TogglePause(); };
            window.RemoveConfirmed += delegate { Remove(); };
            window.Closed += delegate { window = null; Shell.ReleaseMemorySoon(); };
            window.Update(view);
            window.ShowUpdate(update, "");
            window.Show();
        }

        private void Remove()
        {
            try { Installer.Remove(settings); }
            catch (Exception e)
            {
                settings.WriteLog("Remove: " + e.Message);
                window.ShowMessage(Strings.T("error", e.Message));
                return;
            }
            ExitThread();
        }

        // No path in the log: people attach it to bug reports, and a path may contain a user name.
        private static string Describe(ProcInfo p)
        {
            return "PID " + p.Pid + ": working set " + Mb(p.WorkingSet) + " MB, private " + Mb(p.PrivateBytes) + " MB" +
                (p.HasWindow ? ", window" : ", no window") + (p.Start == 0 || p.Path == null ? ", details hidden" : "");
        }

        private static long Mb(long bytes) { return bytes / (1024 * 1024); }

        protected override void ExitThreadCore()
        {
            timer.Stop();
            if (window != null) window.Close();
            tray.Visible = false;
            tray.Dispose();
            base.ExitThreadCore();
        }
    }
}
