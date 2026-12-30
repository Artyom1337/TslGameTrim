using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("TslGameTrim")]
[assembly: AssemblyProduct("TslGameTrim")]
[assembly: AssemblyVersion("0.1.0.0")]
[assembly: AssemblyFileVersion("0.1.0.0")]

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
            {
                bool owned = Acquire(mutex, 0);
                try
                {
#if !DEV
                    if (Installer.InstalledCopyDiffers() && MessageBox.Show(Strings.T("updateask"), "TslGameTrim",
                            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                    {
                        if (!owned) { quit.Set(); owned = Acquire(mutex, 10000); }
                        if (owned) Installer.CopyToProgramFiles();
                    }
#endif
                    if (!owned) { show.Set(); return; }
                    quit.Reset();

                    bool trayOnly = Array.IndexOf(args, "--tray") >= 0;
                    Application.Run(new TrayApp(settings, new Processes(game), show, quit, !trayOnly));
                }
                catch (Exception e)
                {
                    settings.WriteLog("Fatal: " + e);
                    MessageBox.Show(Strings.T("error", e.Message), "TslGameTrim", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally { if (owned) mutex.ReleaseMutex(); }
            }
        }

        private static bool Acquire(Mutex m, int ms)
        {
            try { return m.WaitOne(ms); }
            catch (AbandonedMutexException) { return true; }
        }
    }

    sealed class TrayApp : ApplicationContext
    {
        private const int IdleMs = 3000, ActiveMs = 1000;

        private readonly Settings settings;
        private readonly Processes processes;
        private readonly EventWaitHandle show, quit;
        private readonly Engine engine = new Engine();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly NotifyIcon tray = new NotifyIcon();
        private readonly Icon icon;
        private MenuItem statusItem, pauseItem;
        private SettingsForm form;
        private Phase lastPhase = Phase.NoGame;
        private string statusText = "";
        private int lastCount;
        private bool paused;

        public TrayApp(Settings s, Processes p, EventWaitHandle showEvent, EventWaitHandle quitEvent, bool openSettings)
        {
            settings = s;
            processes = p;
            show = showEvent;
            quit = quitEvent;
            using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("icon.ico"))
                icon = new Icon(st);
            Shell.AllowTaskbarCreated();
            tray.Icon = new Icon(icon, SystemInformation.SmallIconSize);
            tray.DoubleClick += delegate { OpenSettings(); };
            BuildMenu();
            tray.Visible = true;
            ApplySettings();
            settings.WriteLog("Started, version " + Assembly.GetExecutingAssembly().GetName().Version.ToString(3));

            timer.Tick += delegate { Tick(false); };
            timer.Interval = ActiveMs;
            timer.Start();
            Tick(false);
            if (openSettings) OpenSettings();
        }

        private void BuildMenu()
        {
            statusItem = new MenuItem(statusText);
            statusItem.Enabled = false;
            pauseItem = new MenuItem(Strings.T("pause"), delegate { paused = !paused; Tick(false); });
            ContextMenu old = tray.ContextMenu;
            tray.ContextMenu = new ContextMenu(new[] {
                statusItem,
                new MenuItem("-"),
                new MenuItem(Strings.T("closenow"), delegate { Tick(true); }),
                pauseItem,
                new MenuItem("-"),
                new MenuItem(Strings.T("settings"), delegate { OpenSettings(); }),
                new MenuItem(Strings.T("openlog"), delegate { OpenLog(); }),
                new MenuItem(Strings.T("donate"), delegate { Shell.Open(Strings.T("donateurl")); }),
                new MenuItem("-"),
                new MenuItem(Strings.T("exit"), delegate { ExitThread(); })
            });
            if (old != null) old.Dispose();
        }

        private void ApplySettings()
        {
            Strings.Use(settings.Language);
            engine.DelaySec = settings.DelaySec;
            engine.GameMinMB = settings.GameMinMB;
            engine.SmallMaxMB = settings.SmallMaxMB;
        }

        private void Tick(bool force)
        {
            if (quit.WaitOne(0)) { ExitThread(); return; }
            if (show.WaitOne(0)) OpenSettings();

            // While paused the engine still follows the game, it just does not act.
            double now = clock.Elapsed.TotalSeconds;
            List<ProcInfo> procs = processes.Scan();
            Decision d = engine.Tick(procs, now, force);
            if (d.GameExitedAfterClose) GameExited();
            if (d.Phase != lastPhase || procs.Count != lastCount)
            {
                settings.WriteLog("State: " + d.Phase);
                foreach (ProcInfo p in procs)
                    settings.WriteLog("    " + Describe(p) + (d.Main == p ? ", the game" : ""));
                lastCount = procs.Count;
                lastPhase = d.Phase;
            }
            if (d.ToClose.Count > 0 && (force || !paused)) CloseHelpers(d, now);
            else if (force) Balloon(Strings.T("nothing"));

            SetStatus(paused ? Strings.T("paused") : Strings.T(PhaseKey(d.Phase), d.SecondsLeft));
            timer.Interval = d.Phase == Phase.Loading || d.Phase == Phase.Waiting || form != null ? ActiveMs : IdleMs;
        }

        private void CloseHelpers(Decision d, double now)
        {
            bool any = false;
            foreach (ProcInfo p in d.ToClose)
            {
                string error = processes.Close(p);
                string info = Describe(p);
                settings.WriteLog(error == null ? "Closed " + info : "Failed to close " + info + ": " + error);
                Balloon(error == null ? Strings.T("closed", Mb(p.WorkingSet)) : Strings.T("failed", error));
                any |= error == null;
            }
            engine.ReportAttempt(any, now);
        }

        private void GameExited()
        {
            settings.WriteLog("The game exited within " + Engine.CrashWindowSec + " s after the cleanup");
            if (!settings.IncreaseDelay()) return;
            engine.DelaySec = settings.DelaySec;
            settings.WriteLog("Pause increased to " + settings.DelaySec + " s");
            try { settings.Save(); }
            catch (Exception e) { settings.WriteLog("Could not save settings: " + e.Message); }
            Balloon(Strings.T("longer", settings.DelaySec));
        }

        private void SetStatus(string text)
        {
            statusText = text;
            if (statusItem.Text != text) statusItem.Text = text;
            pauseItem.Checked = paused;
            string tip = "TslGameTrim: " + text;
            if (tip.Length > 63) tip = tip.Substring(0, 63);    // Windows Forms limit
            if (tray.Text != tip) tray.Text = tip;
            if (form != null) form.ShowStatus(text);
        }

        private void Balloon(string text)
        {
            if (settings.Notify) tray.ShowBalloonTip(4000, "TslGameTrim", text, ToolTipIcon.None);
        }

        private void OpenSettings()
        {
            if (form != null) { form.Activate(); return; }
            form = new SettingsForm(settings, icon, Installer.AutostartEnabled, SettingsForm.ScreenScale());
            form.ShowStatus(statusText);
            form.Saved += delegate { ApplySettings(); BuildMenu(); Tick(false); };
            form.RemoveRequested += delegate { Remove(); };
            form.FormClosed += delegate { form = null; };
            form.Show();
            form.Activate();
        }

        private void Remove()
        {
            if (MessageBox.Show(form, Strings.T("removeask"), "TslGameTrim", MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            try { Installer.Remove(settings); }
            catch (Exception e)
            {
                MessageBox.Show(form, Strings.T("error", e.Message), "TslGameTrim", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            ExitThread();
        }

        private void OpenLog()
        {
            if (File.Exists(settings.LogPath)) Shell.Open(settings.LogPath);
        }

        // No path in the log: people attach it to bug reports, and a path may contain a user name.
        private static string Describe(ProcInfo p)
        {
            return "PID " + p.Pid + ": working set " + Mb(p.WorkingSet) + " MB, private " + Mb(p.PrivateBytes) + " MB" +
                (p.HasWindow ? ", window" : ", no window") + (p.Start == 0 || p.Path == null ? ", details hidden" : "");
        }

        private static string PhaseKey(Phase p) { return p.ToString().ToLowerInvariant(); }
        private static long Mb(long bytes) { return bytes / (1024 * 1024); }

        protected override void ExitThreadCore()
        {
            timer.Stop();
            tray.Visible = false;
            tray.Dispose();
            base.ExitThreadCore();
        }
    }
}
