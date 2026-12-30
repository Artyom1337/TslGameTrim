using System;
using System.Drawing;
using System.Windows.Forms;

namespace TslGameTrim
{
    public sealed class SettingsForm : Form
    {
        private readonly Settings settings;
        private readonly Label status = new Label();
        private readonly ComboBox delay, gameMin, smallMax, language;
        private readonly CheckBox autostart, notify, log;
        private readonly bool autostartWas;
        private readonly float scale;

        public event Action Saved;
        public event Action RemoveRequested;

        public SettingsForm(Settings s, Icon icon, bool autostartEnabled, float scaleFactor)
        {
            settings = s;
            autostartWas = autostartEnabled;
            SuspendLayout();
            // Sizes are scaled by hand: automatic scaling enlarges labels twice on high-DPI screens.
            AutoScaleMode = AutoScaleMode.None;
            scale = scaleFactor;
            Font = ScaledFont("Segoe UI", 13);
            BackColor = Color.White;
            ClientSize = new Size(Px(BaseWidth), Px(BaseHeight));
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Text = "TslGameTrim";
            Icon = icon;

            Panel head = new Panel();
            Place(head, 0, 0, 480, 104);
            head.BackColor = Color.FromArgb(27, 31, 38);
            Controls.Add(head);
            PictureBox logo = new PictureBox();
            Place(logo, 24, 24, 48, 48);
            logo.SizeMode = PictureBoxSizeMode.Zoom;
            using (Icon big = new Icon(icon, 256, 256)) logo.Image = big.ToBitmap();
            head.Controls.Add(logo);
            Label title = AddLabel(head, "TslGameTrim", 88, 14, 370, 29, Color.White);
            title.Font = ScaledFont("Segoe UI Semibold", 19);
            AddLabel(head, Strings.T("subtitle"), 90, 44, 370, 22, Color.FromArgb(170, 178, 190));
            status.ForeColor = Color.FromArgb(242, 169, 59);
            status.BackColor = Color.Transparent;
            Place(status, 90, 68, 370, 22);
            head.Controls.Add(status);

            int y = 122;
            delay = AddRow("delay", ref y);
            AddLabel(this, Strings.T("delayhint"), 24, y - 8, 430, 20, Color.FromArgb(95, 102, 112));
            y += 22;
            gameMin = AddRow("gamemin", ref y);
            smallMax = AddRow("smallmax", ref y);
            language = AddRow("language", ref y);
            Fill(delay, "sec", Settings.DelaySteps, s.DelaySec);
            Fill(gameMin, "mb", new[] { 512, 1024, 1536, 2048 }, s.GameMinMB);
            Fill(smallMax, "mb", new[] { 40, 50, 75, 100 }, s.SmallMaxMB);
            language.Items.AddRange(new object[] { Strings.T("auto"), "English", "Русский" });
            language.SelectedIndex = Array.IndexOf(Strings.Languages, s.Language) + 1;

            y += 4;
            autostart = AddCheck("autostart", autostartEnabled, ref y);
            notify = AddCheck("notify", s.Notify, ref y);
            log = AddCheck("log", s.Log, ref y);

            LinkLabel donate = AddLink("donate", 396, Color.FromArgb(176, 108, 0));
            donate.LinkClicked += delegate { Shell.Open(Strings.T("donateurl")); };
            LinkLabel remove = AddLink("remove", 420, Color.FromArgb(95, 102, 112));
            remove.LinkClicked += delegate { if (RemoveRequested != null) RemoveRequested(); };

            Button save = AddButton("save", 246, true);
            Button cancel = AddButton("cancel", 356, false);
            save.Click += delegate { Save(); };
            cancel.Click += delegate { Close(); };
            AcceptButton = save;
            CancelButton = cancel;
            ResumeLayout(false);
            ActiveControl = save;
        }

        public void ShowStatus(string text) { if (status.Text != text) status.Text = text; }

        private void Save()
        {
            try
            {
                if (autostart.Checked && !autostartWas) Installer.EnableAutostart();
                if (!autostart.Checked && autostartWas) Installer.DisableAutostart();
                settings.DelaySec = ((Choice)delay.SelectedItem).Value;
                settings.GameMinMB = ((Choice)gameMin.SelectedItem).Value;
                settings.SmallMaxMB = ((Choice)smallMax.SelectedItem).Value;
                settings.Language = language.SelectedIndex == 0 ? "auto" : Strings.Languages[language.SelectedIndex - 1];
                settings.Notify = notify.Checked;
                settings.Log = log.Checked;
                settings.Save();
            }
            catch (Exception e)
            {
                MessageBox.Show(this, Strings.T("error", e.Message), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (Saved != null) Saved();
            Close();
        }

        private sealed class Choice
        {
            public int Value;
            public string Text;
            public override string ToString() { return Text; }
        }

        private static void Fill(ComboBox box, string unit, int[] values, int current)
        {
            if (Array.IndexOf(values, current) < 0)     // set by hand in settings.ini
            {
                Array.Resize(ref values, values.Length + 1);
                values[values.Length - 1] = current;
                Array.Sort(values);
            }
            foreach (int v in values)
            {
                Choice c = new Choice();
                c.Value = v;
                c.Text = Strings.T(unit, v);
                box.Items.Add(c);
            }
            box.SelectedIndex = Array.IndexOf(values, current);
        }

        private const int BaseWidth = 480, BaseHeight = 452, TitleBarHeight = 48;

        /// <summary>Windows scale (1.25 for 125% and so on), reduced if the window would not fit the screen.</summary>
        public static float ScreenScale()
        {
            float dpi;
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX / 96f;
            Rectangle area = Screen.PrimaryScreen.WorkingArea;
            return FitScale(dpi, area.Width, area.Height);
        }

        public static float FitScale(float wanted, int width, int height)
        {
            float titleBar = TitleBarHeight * wanted;
            return Math.Min(wanted, Math.Min(width / (BaseWidth + 16f), (height - titleBar) / BaseHeight));
        }

        private Font ScaledFont(string family, float px) { return new Font(family, px * scale, GraphicsUnit.Pixel); }

        private int Px(int v) { return (int)Math.Round(v * scale); }

        private void Place(Control c, int x, int y, int w, int h) { c.SetBounds(Px(x), Px(y), Px(w), Px(h)); }

        private Label AddLabel(Control parent, string text, int x, int y, int w, int h, Color color)
        {
            Label l = new Label();
            l.Text = text;
            l.ForeColor = color;
            Place(l, x, y, w, h);
            parent.Controls.Add(l);
            return l;
        }

        private ComboBox AddRow(string key, ref int y)
        {
            AddLabel(this, Strings.T(key), 24, y + 4, 270, 24, Color.FromArgb(27, 31, 38));
            ComboBox b = new ComboBox();
            b.DropDownStyle = ComboBoxStyle.DropDownList;
            b.AccessibleName = Strings.T(key);
            Place(b, 306, y, 150, 26);
            Controls.Add(b);
            y += 38;
            return b;
        }

        private CheckBox AddCheck(string key, bool value, ref int y)
        {
            CheckBox c = new CheckBox();
            c.Text = Strings.T(key);
            c.Checked = value;
            Place(c, 26, y, 430, 24);
            Controls.Add(c);
            y += 28;
            return c;
        }

        private LinkLabel AddLink(string key, int y, Color color)
        {
            LinkLabel l = new LinkLabel();
            l.Text = Strings.T(key);
            l.LinkColor = color;
            Place(l, 22, y, 200, 22);
            Controls.Add(l);
            return l;
        }

        private Button AddButton(string key, int x, bool primary)
        {
            Button b = new Button();
            b.Text = Strings.T(key);
            Place(b, x, 404, 100, 32);
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = primary ? Color.FromArgb(242, 169, 59) : Color.White;
            b.ForeColor = Color.FromArgb(27, 31, 38);
            b.FlatAppearance.BorderColor = primary ? b.BackColor : Color.FromArgb(190, 196, 204);
            Controls.Add(b);
            return b;
        }
    }
}
