using System;
using System.IO;
using System.Text;

namespace TslGameTrim
{
    /// <summary>Settings and log, both in %LOCALAPPDATA%\TslGameTrim.</summary>
    public sealed class Settings
    {
        public static readonly int[] DelaySteps = { 5, 10, 30, 60, 120, 180, 300 };

        public int DelaySec = 10;
        public int GameMinMB = 300;
        public int SmallMaxMB = 50;
        public bool Notify = true;
        public bool Log = true;
        public string Language = "auto";    // auto, en, ru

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
                    case "language": if (v == "en" || v == "ru") Language = v; break;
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
                "Language=" + Language
            });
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
