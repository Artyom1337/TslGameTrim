using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace TslGameTrim
{
    /// <summary>Settings and log, both in %LOCALAPPDATA%\TslGameTrim.</summary>
    public sealed class Settings
    {
        public static readonly int[] DelaySteps = { 5, 10, 30, 60, 120, 180, 300 };

        private const string TimeFormat = "yyyy-MM-dd HH:mm";

        public int DelaySec = 10;
        public int GameMinMB = 300;
        public int SmallMaxMB = 50;
        public bool Notify = true;
        public bool Log = true;
        public string Language = "auto";    // "auto" or a two-letter code
        public int ClosedTotal;
        public string LastClosed = "";
        public int ScalePercent = 100;
        public const int AtStart = -1;
        public int UpdateDays = AtStart;    // days between checks, 0 - do not check
        public string LastCheck = "";
        public string SkipVersion = "";     // the user does not want this one

        public bool Paused;
        public bool Crashed;                // the last game exited right after the cleanup
        public bool Welcomed;               // the first-start window has been answered

        /// <summary>Ready-made settings: pause, size of the game, size of the extra process.</summary>
        private static readonly int[][] Modes = { new[] { 10, 300, 50 }, new[] { 120, 1024, 50 }, new[] { 10, 300, 100 } };
        public const int Normal = 0, Careful = 1, Wide = 2;

        /// <summary>The ready-made mode in use, or -1 if the numbers were chosen by hand.</summary>
        public int Mode
        {
            get { return Array.FindIndex(Modes, delegate(int[] m) { return m[0] == DelaySec && m[1] == GameMinMB && m[2] == SmallMaxMB; }); }
            set { DelaySec = Modes[value][0]; GameMinMB = Modes[value][1]; SmallMaxMB = Modes[value][2]; }
        }

        public readonly string Dir;
        public string LogPath { get { return Path.Combine(Dir, "TslGameTrim.log"); } }
        private string FilePath { get { return Path.Combine(Dir, "settings.ini"); } }

        public Settings(string dir) { Dir = dir; }

        public void Load()
        {
            if (!File.Exists(FilePath)) return;
            foreach (string line in File.ReadAllLines(FilePath))
            {
                int eq = line.IndexOf('=');
                if (eq < 1) continue;
                string v = line.Substring(eq + 1).Trim();
                switch (line.Substring(0, eq).Trim().ToLowerInvariant())
                {
                    case "pausesec": DelaySec = Number(v, DelaySec, 5, 900); break;
                    case "gamefrommb": GameMinMB = Number(v, GameMinMB, 200, 8192); break;
                    case "smallmaxmb": SmallMaxMB = Number(v, SmallMaxMB, 10, 200); break;
                    case "notify": Notify = v != "0"; break;
                    case "log": Log = v != "0"; break;
                    case "language": if (v.Length == 2) Language = v; break;
                    case "closedtotal": ClosedTotal = Number(v, 0, 0, int.MaxValue); break;
                    case "lastclosed": LastClosed = v; break;
                    case "scalepercent": ScalePercent = Number(v, ScalePercent, 75, 200); break;
                    case "updatedays": UpdateDays = Number(v, UpdateDays, AtStart, 365); break;
                    case "lastcheck": LastCheck = v; break;
                    case "skipversion": SkipVersion = v; break;
                    case "paused": Paused = v == "1"; break;
                    case "crashed": Crashed = v == "1"; break;
                    case "welcomed": Welcomed = v == "1"; break;
                }
            }
        }

        public void Save()
        {
            Directory.CreateDirectory(Dir);
            File.WriteAllLines(FilePath, new string[] {
                "PauseSec=" + DelaySec,
                "GameFromMB=" + GameMinMB,
                "SmallMaxMB=" + SmallMaxMB,
                "Notify=" + (Notify ? 1 : 0),
                "Log=" + (Log ? 1 : 0),
                "Language=" + Language,
                "ClosedTotal=" + ClosedTotal,
                "LastClosed=" + LastClosed,
                "ScalePercent=" + ScalePercent,
                "UpdateDays=" + UpdateDays,
                "LastCheck=" + LastCheck,
                "SkipVersion=" + SkipVersion,
                "Paused=" + (Paused ? 1 : 0),
                "Crashed=" + (Crashed ? 1 : 0),
                "Welcomed=" + (Welcomed ? 1 : 0)
            });
        }

        public void CountClosed(DateTime when)
        {
            ClosedTotal++;
            LastClosed = Stamp(when);
        }

        public static string Stamp(DateTime when) { return when.ToString(TimeFormat, CultureInfo.InvariantCulture); }

        public static bool TryRead(string stamp, out DateTime when)
        {
            return DateTime.TryParseExact(stamp, TimeFormat, CultureInfo.InvariantCulture, DateTimeStyles.None, out when);
        }

        public bool IsUpdateCheckDue(DateTime now, bool checkedSinceStart)
        {
            DateTime last;
            if (UpdateDays == 0) return false;
            if (UpdateDays == AtStart) return !checkedSinceStart;
            return !TryRead(LastCheck, out last) || last > now || now - last >= TimeSpan.FromDays(UpdateDays);
        }

        /// <summary>Moves to the next longer pause. Returns false if it is already the longest.</summary>
        public bool IncreaseDelay()
        {
            foreach (int step in DelaySteps)
                if (step > DelaySec) { DelaySec = step; return true; }
            return false;
        }

        public void WriteLog(string text)
        {
            if (!Log) return;
            try
            {
                Directory.CreateDirectory(Dir);
                FileInfo f = new FileInfo(LogPath);
                if (f.Exists && f.Length > 1024 * 1024)
                {
                    File.Delete(LogPath + ".old");
                    File.Move(LogPath, LogPath + ".old");
                }
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + text + Environment.NewLine, Encoding.UTF8);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static int Number(string v, int fallback, int min, int max)
        {
            int n;
            return int.TryParse(v, out n) ? Math.Max(min, Math.Min(max, n)) : fallback;
        }
    }
}
