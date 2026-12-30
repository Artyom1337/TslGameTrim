using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace TslGameTrim
{
    /// <summary>What the Home page shows.</summary>
    public sealed class ViewState
    {
        public Phase Phase;
        public int SecondsLeft;
        public bool Paused;
        public bool ClosedInThisGame;
        public bool Crashed;            // the last game exited right after the cleanup
        public ProcInfo Main;
        public List<ProcInfo> Helpers = new List<ProcInfo>();
    }

    /// <summary>
    /// The program window. The layout is in MainWindow.xaml; this class fills it in
    /// and turns clicks into events. It never touches processes itself.
    /// </summary>
    public sealed class MainWindow
    {
        private readonly Settings settings;
        private readonly Window window;
        private readonly DispatcherTimer messageTimer = new DispatcherTimer();
        private bool filling;           // controls are being set from code, not by the user
        private readonly CatAnimation cat;
        private readonly double baseWidth, baseHeight;
        private ViewState state = new ViewState();
        private Release offered;
        private readonly Dictionary<string, ImageSource> flags = new Dictionary<string, ImageSource>();

        public event Action SettingsChanged;
        public event Action<bool> AutostartChanged;
        public event Action CloseNowClicked;
        public event Action LaunchClicked;
        public event Action StopGameConfirmed;
        public event Action CrashAnswered;
        public event Action CheckUpdateClicked;
        public event Action InstallUpdateClicked;
        public event Action SkipUpdateClicked;
        public event Action PauseClicked;
        public event Action RemoveConfirmed;
        public event Action Closed;

        public MainWindow(Settings s, bool autostart)
        {
            settings = s;
            Assembly me = Assembly.GetExecutingAssembly();
            using (Stream xaml = me.GetManifestResourceStream("MainWindow.xaml")) window = (Window)XamlReader.Load(xaml);
            using (Stream icon = me.GetManifestResourceStream("icon.ico"))
                window.Icon = BitmapFrame.Create(icon, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            window.Resources["Logo"] = LoadImage(me, "logo.png");
            window.Resources["Scene"] = LoadImage(me, "scene.jpg");
            cat = new CatAnimation(delegate(string name) { return (BitmapSource)LoadImage(me, name); }, Find<Image>("Cat"), window);
            baseWidth = window.Width;
            baseHeight = window.Height;
            ApplyScale();
            window.Closed += delegate { messageTimer.Stop(); cat.Stop(); if (Closed != null) Closed(); };

            AddPage("Home");
            AddPage("Settings");
            AddPage("How");
            AddPage("About");

            filling = true;
            Toggle("Autostart").IsChecked = autostart;
            Toggle("Shortcut").IsChecked = Installer.HasShortcut;
            Toggle("Notify").IsChecked = s.Notify;
            Toggle("HomeNotify").IsChecked = s.Notify;
            Toggle("KeepLog").IsChecked = s.Log;
            FillNumbers();
            Fill("Scale", new[] { 90, 100, 115, 130, 150 }, s.ScalePercent);
            foreach (string code in Strings.Languages)
                if (me.GetManifestResourceInfo("flag." + code + ".png") != null) flags[code] = LoadImage(me, "flag." + code + ".png");
            FillLanguages();
            filling = false;

            OnToggle("Autostart", delegate(bool on) { SetAutostart(on); });
            OnToggle("Shortcut", delegate(bool on) { SetShortcut(on); });
            OnToggle("Notify", delegate(bool on) { SetNotify(on); });
            OnToggle("HomeNotify", delegate(bool on) { SetNotify(on); });
            OnToggle("KeepLog", delegate(bool on) { settings.Log = on; Save(); });
            OnPick("Delay", delegate(int v) { settings.DelaySec = v; FillModes(); });
            OnPick("GameMin", delegate(int v) { settings.GameMinMB = v; FillModes(); });
            OnPick("SmallMax", delegate(int v) { settings.SmallMaxMB = v; FillModes(); });
            OnPick("Mode", delegate(int v) { settings.Mode = v; FillNumbers(); });
            OnPick("Scale", delegate(int v) { settings.ScalePercent = v; ApplyScale(); });
            OnPick("UpdateDays", delegate(int v) { settings.UpdateDays = v; });
            Find<ComboBox>("Language").SelectionChanged += delegate { LanguagePicked(); };

            OnClick("CloseNow", delegate { if (CloseNowClicked != null) CloseNowClicked(); });
            OnClick("Brand", delegate { GoTo("Home"); });
            OnClick("AddShortcut", delegate
            {
                SetShortcut(true);
                if (Installer.HasShortcut) ShowMessage(Strings.T("shortcut.done"));
            });
            OnClick("StopGame", delegate { ShowDialog("StopDialog", "StopNo"); });
            OnClick("StopNo", delegate { HideDialogs(); });
            OnClick("StopYes", delegate { HideDialogs(); if (StopGameConfirmed != null) StopGameConfirmed(); });
            OnClick("CrashCareful", delegate { UseCarefulMode(); });
            OnClick("WelcomeDone", delegate { FinishWelcome(); });
            OnClick("Launch", delegate { if (LaunchClicked != null) LaunchClicked(); });
            OnClick("UpdateCheck", delegate { if (CheckUpdateClicked != null) CheckUpdateClicked(); });
            OnClick("UpdateInstall", delegate { if (InstallUpdateClicked != null) InstallUpdateClicked(); });
            OnClick("UpdateSkip", delegate { if (SkipUpdateClicked != null) SkipUpdateClicked(); });
            OnClick("PauseButton", delegate { if (PauseClicked != null) PauseClicked(); });
            OnClick("AutostartButton", delegate { SetAutostart(true); });
            OnClick("OpenCode", delegate { Shell.Open(AppInfo.GitHub); });
            OnClick("OpenGitHub", delegate { Shell.Open(AppInfo.GitHub); });
            OnClick("OpenDonate", delegate { Shell.Open(AppInfo.DonateUrl(Strings.CurrentCode)); });
            OnClick("OpenIssue", delegate { Shell.Open(AppInfo.GitHub + "/issues"); });
            OnClick("OpenLog", delegate
            {
                if (File.Exists(settings.LogPath)) Shell.Open(settings.LogPath);
                else ShowMessage(Strings.T("about.nolog"));
            });
            OnClick("MinimizeButton", delegate { window.WindowState = WindowState.Minimized; });
            OnClick("CloseButton", delegate { window.Close(); });

            OnClick("RemoveButton", delegate { ShowDialog("RemoveDialog", "RemoveNo"); });
            OnClick("RemoveNo", delegate { HideDialogs(); });
            OnClick("RemoveYes", delegate { HideDialogs(); if (RemoveConfirmed != null) RemoveConfirmed(); });
            window.PreviewKeyDown += delegate(object o, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == System.Windows.Input.Key.Escape) e.Handled = HideDialogs();
            };

            messageTimer.Interval = TimeSpan.FromSeconds(5);
            messageTimer.Tick += delegate { messageTimer.Stop(); Find<Border>("Message").Visibility = Visibility.Collapsed; };

            ApplyLanguage();
            GoTo("Home");
            Show("AddShortcut", !Installer.HasShortcut);
            if (!s.Welcomed) ShowDialog("WelcomeDialog", "WelcomeDone");
        }

        public Window Window { get { return window; } }

        public void Show()
        {
            // The rest of the program runs on Windows Forms; without this the keyboard would not reach the window.
            System.Windows.Forms.Integration.ElementHost.EnableModelessKeyboardInterop(window);
            window.Show();
            Activate();
        }

        public void Activate()
        {
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
        }

        public void Close() { window.Close(); }

        public void GoTo(string page) { Find<RadioButton>("Nav" + page).IsChecked = true; }

        public void ShowMessage(string text)
        {
            Find<TextBlock>("MessageText").Text = text;
            Find<Border>("Message").Visibility = Visibility.Visible;
            messageTimer.Stop();
            messageTimer.Start();
        }

        /// <summary>The pause may also be changed by the program itself.</summary>
        public void ShowDelay()
        {
            FillNumbers();
            FillModes();
        }

        private void FillNumbers()
        {
            bool before = filling;
            filling = true;
            Fill("Delay", Settings.DelaySteps, settings.DelaySec);
            Fill("GameMin", new[] { 200, 300, 512, 1024 }, settings.GameMinMB);
            Fill("SmallMax", new[] { 40, 50, 75, 100 }, settings.SmallMaxMB);
            filling = before;
        }

        private void FillModes()
        {
            bool before = filling;
            filling = true;
            ListBox box = Find<ListBox>("Mode");
            box.Items.Clear();
            box.Items.Add(new Choice(Settings.Normal, Strings.T("mode.normal")));
            box.Items.Add(new Choice(Settings.Careful, Strings.T("mode.careful")));
            box.Items.Add(new Choice(Settings.Wide, Strings.T("mode.wide")));
            box.SelectedIndex = settings.Mode;
            filling = before;
        }

        private void SetNotify(bool on)
        {
            settings.Notify = on;
            filling = true;
            Toggle("Notify").IsChecked = on;
            Toggle("HomeNotify").IsChecked = on;
            filling = false;
            Save();
        }

        private void UseCarefulMode()
        {
            settings.Mode = Settings.Careful;
            ShowDelay();
            Save();
            if (CrashAnswered != null) CrashAnswered();
            Show("CrashCard", false);
            ShowMessage(Strings.T("crash.done"));
        }

        private void FinishWelcome()
        {
            Find<Grid>("WelcomeDialog").Visibility = Visibility.Collapsed;
            settings.Welcomed = true;
            Save();
            if (Toggle("WelcomeShortcut").IsChecked == true) SetShortcut(true);
            if (Toggle("WelcomeAutostart").IsChecked == true) SetAutostart(true);
        }

        public void Update(ViewState s)
        {
            state = s;
            string key = s.Paused ? "paused" : s.Phase.ToString().ToLowerInvariant();
            if (key == "watching" && s.ClosedInThisGame) key = "done";
            SetText("StateTitle", Strings.T("state." + key));
            SetText("StateSub", Strings.T("state." + key + ".sub", s.SecondsLeft));

            bool helper = s.Helpers.Count > 0;
            SetText("GameValue", s.Main != null ? SizeOf(s.Main) : s.Phase == Phase.NoGame ? Strings.T("home.notrunning") : "...");
            string sizes = "";
            foreach (ProcInfo p in s.Helpers) sizes += (sizes == "" ? "" : ", ") + SizeOf(p);
            SetText("HelperValue", helper ? sizes : Strings.T(s.ClosedInThisGame ? "home.closed" : "home.none"));
            Show("Launch", s.Phase == Phase.NoGame);
            Show("CloseNow", helper);
            Show("StopGame", s.Main != null);
            Show("CrashCard", s.Crashed);
            if (s.Crashed) SetText("CrashText", Strings.T("crash.sub", settings.DelaySec));
            bool counting = s.Phase == Phase.Waiting && !s.Paused && settings.DelaySec > 0;
            Find<ScaleTransform>("CountdownScale").ScaleX = counting ? Math.Min(1.0, (double)s.SecondsLeft / settings.DelaySec) : 0;
            Find<Button>("PauseButton").Content = Strings.T(s.Paused ? "resume" : "pause");
            SetText("Total", TotalText());
        }

        private string TotalText()
        {
            DateTime last;
            if (settings.ClosedTotal == 0 || !Settings.TryRead(settings.LastClosed, out last)) return Strings.T("home.total.none");
            return Strings.T("home.total", settings.ClosedTotal, When(last));
        }

        private static string When(DateTime t)
        {
            string time = t.ToString("HH:mm");
            return t.Date == DateTime.Today ? Strings.T("home.today", time) : t.ToString("dd.MM.yyyy") + ", " + time;
        }

        private string LastCheckText()
        {
            DateTime last;
            return Settings.TryRead(settings.LastCheck, out last) ? Strings.T("update.last", When(last)) : Strings.T("update.never");
        }

        private static string DaysText(int days)
        {
            return days == Settings.AtStart ? Strings.T("update.start") : days == 7 ? Strings.T("update.week") : days == 30 ? Strings.T("update.month") :
                days == 0 ? Strings.T("update.off") : Strings.T("update.days", days);
        }

        /// <summary>Shows the offer to update, or hides it if there is none.</summary>
        public void ShowUpdate(Release r, string status)
        {
            offered = r;
            Find<Border>("UpdateCard").Visibility = r == null ? Visibility.Collapsed : Visibility.Visible;
            if (r != null) SetText("UpdateTitle", Strings.T("update.available", r.Version));
            SetText("UpdateStatus", status == "" ? LastCheckText() : status);
        }

        // Scales everything, but never beyond the screen.
        private void ApplyScale()
        {
            Rect area = SystemParameters.WorkArea;
            double k = Math.Min(settings.ScalePercent / 100.0, Math.Min(area.Width / baseWidth, area.Height / baseHeight));
            k = Math.Max(k, 0.75);
            Find<Grid>("Root").LayoutTransform = new ScaleTransform(k, k);
            System.Windows.Shell.WindowChrome.GetWindowChrome(window).CaptionHeight = 44 * k;
            window.Width = Math.Min(baseWidth * k, area.Width);
            window.Height = Math.Min(baseHeight * k, area.Height);
            if (!window.IsLoaded) return;
            window.Left = Math.Max(area.Left, Math.Min(window.Left, area.Right - window.Width));
            window.Top = Math.Max(area.Top, Math.Min(window.Top, area.Bottom - window.Height));
        }

        private static ImageSource LoadImage(Assembly me, string name)
        {
            using (Stream s = me.GetManifestResourceStream(name))
                return BitmapFrame.Create(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
        }

        private static string SizeOf(ProcInfo p)
        {
            return Strings.T("mb", (p.WorkingSet / (1024 * 1024)).ToString("N0"));
        }

        private void ApplyLanguage()
        {
            window.Language = XmlLanguage.GetLanguage(Strings.CurrentCode);     // the right shapes of Chinese and Japanese characters
            foreach (string key in Strings.Keys) window.Resources[key] = Strings.T(key);
            SetText("Version", Strings.T("about.version", AppInfo.Version));
            ShowUpdate(offered, "");
            filling = true;
            Fill("UpdateDays", new[] { Settings.AtStart, 7, 30, 0 }, settings.UpdateDays);
            FillModes();
            filling = false;
            Update(state);
            ShowAutostartHint();
        }

        private void FillLanguages()
        {
            ComboBox box = Find<ComboBox>("Language");
            box.Items.Clear();
            box.Items.Add(new LanguageChoice(Strings.T("settings.auto") + " (" + Strings.NameOf(Strings.WindowsCode) + ")", FlagOf(Strings.WindowsCode)));
            foreach (string code in Strings.Languages) box.Items.Add(new LanguageChoice(Strings.NameOf(code), FlagOf(code)));
            box.SelectedIndex = Strings.Languages.IndexOf(settings.Language) + 1;
        }

        private ImageSource FlagOf(string code)
        {
            ImageSource flag;
            return flags.TryGetValue(code, out flag) ? flag : null;
        }

        private void LanguagePicked()
        {
            int i = Find<ComboBox>("Language").SelectedIndex;
            if (filling || i < 0) return;
            settings.Language = i == 0 ? "auto" : Strings.Languages[i - 1];
            Strings.Use(settings.Language);
            filling = true;
            FillLanguages();
            filling = false;
            ApplyLanguage();
            Save();
        }

        private void SetAutostart(bool on)
        {
            try
            {
                if (on) Installer.EnableAutostart(); else Installer.DisableAutostart();
            }
            catch (Exception e)
            {
                settings.WriteLog("Autostart: " + e.Message);
                ShowMessage(Strings.T("error", e.Message));
                on = !on;
            }
            filling = true;
            Toggle("Autostart").IsChecked = on;
            filling = false;
            ShowAutostartHint();
            if (AutostartChanged != null) AutostartChanged(on);
        }

        private void SetShortcut(bool on)
        {
            try
            {
                if (on) Installer.CreateShortcut(); else Installer.DeleteShortcut();
            }
            catch (Exception e)
            {
                settings.WriteLog("Shortcut: " + e.Message);
                ShowMessage(Strings.T("error", e.Message));
            }
            filling = true;
            Toggle("Shortcut").IsChecked = Installer.HasShortcut;
            filling = false;
            Show("AddShortcut", !Installer.HasShortcut);
        }

        private void ShowAutostartHint()
        {
            bool on = Toggle("Autostart").IsChecked == true;
            Show("AutostartHint", !on);
            SetText("CloseHint", Strings.T(on ? "home.auto" : "home.tray"));
        }

        private void Save()
        {
            try { settings.Save(); }
            catch (Exception e) { ShowMessage(Strings.T("error", e.Message)); }
            if (SettingsChanged != null) SettingsChanged();
        }

        private void ShowDialog(string dialog, string focus)
        {
            Show(dialog, true);
            Find<Button>(focus).Focus();
        }

        // The first-start window stays until it is answered.
        private bool HideDialogs()
        {
            bool open = Find<Grid>("RemoveDialog").IsVisible || Find<Grid>("StopDialog").IsVisible;
            Show("RemoveDialog", false);
            Show("StopDialog", false);
            return open;
        }

        /// <summary>A line of the language list; the template in MainWindow.xaml reads it.</summary>
        public sealed class LanguageChoice
        {
            public string Text { get; private set; }
            public ImageSource Flag { get; private set; }
            public LanguageChoice(string text, ImageSource flag) { Text = text; Flag = flag; }
            public override string ToString() { return Text; }
        }

        private sealed class Choice
        {
            public readonly int Value;
            private readonly string text;
            public Choice(int value, string t) { Value = value; text = t; }
            public override string ToString() { return text; }
        }

        private void Fill(string list, int[] values, int current)
        {
            List<int> all = new List<int>(values);
            if (!all.Contains(current)) { all.Add(current); all.Sort(); }   // set by hand in settings.ini
            ListBox box = Find<ListBox>(list);
            box.Items.Clear();
            foreach (int v in all) box.Items.Add(new Choice(v, list == "UpdateDays" ? DaysText(v) : v.ToString()));
            box.SelectedIndex = all.IndexOf(current);
        }

        private void OnPick(string list, Action<int> apply)
        {
            ListBox box = Find<ListBox>(list);
            box.SelectionChanged += delegate
            {
                Choice c = box.SelectedItem as Choice;
                if (filling || c == null) return;
                apply(c.Value);
                Save();
            };
        }

        private void AddPage(string name)
        {
            ScrollViewer page = Find<ScrollViewer>("Page" + name);
            RadioButton nav = Find<RadioButton>("Nav" + name);
            nav.Checked += delegate { page.Visibility = Visibility.Visible; page.ScrollToTop(); };
            nav.Unchecked += delegate { page.Visibility = Visibility.Collapsed; };
        }

        private T Find<T>(string name) where T : class { return (T)window.FindName(name); }
        private CheckBox Toggle(string name) { return Find<CheckBox>(name); }
        private void OnToggle(string name, Action<bool> apply)
        {
            // Not Click: screen readers switch a check box without clicking it.
            RoutedEventHandler changed = delegate { if (!filling) apply(Toggle(name).IsChecked == true); };
            Toggle(name).Checked += changed;
            Toggle(name).Unchecked += changed;
        }

        private void OnClick(string name, RoutedEventHandler action) { Find<Button>(name).Click += action; }
        private void Show(string name, bool visible) { Find<UIElement>(name).Visibility = visible ? Visibility.Visible : Visibility.Collapsed; }

        private void SetText(string name, string text)
        {
            TextBlock t = Find<TextBlock>(name);
            if (t.Text != text) t.Text = text;
        }
    }
}
