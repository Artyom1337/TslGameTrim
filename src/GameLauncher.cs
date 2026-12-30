using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace TslGameTrim
{
    /// <summary>
    /// Starts the game through the launcher it was installed with. The folder of the
    /// game does not matter, and the game never gets our administrator rights.
    /// </summary>
    public static class GameLauncher
    {
        private const string SteamId = "578080";

        /// <summary>Returns the address that starts the game, or null if the game was not found.</summary>
        public static string FindGame() { return FindSteam() ?? FindEpic(); }

        private static string FindSteam()
        {
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam\Apps\" + SteamId))
                return k != null && Convert.ToString(k.GetValue("Installed")) == "1" ? "steam://rungameid/" + SteamId : null;
        }

        private static string FindEpic()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                @"Epic\EpicGamesLauncher\Data\Manifests");
            if (!Directory.Exists(dir)) return null;
            foreach (string file in Directory.GetFiles(dir, "*.item"))
            {
                try
                {
                    string address = EpicAddress(File.ReadAllText(file));
                    if (address != null) return address;
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
                catch (ArgumentException) { }           // not JSON
                catch (InvalidOperationException) { }
            }
            return null;
        }

        /// <summary>The address from one Epic Games manifest, or null if it is another game.</summary>
        public static string EpicAddress(string manifest)
        {
            Dictionary<string, object> m = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(manifest);
            if (m == null || Text(m, "DisplayName").IndexOf("PUBG", StringComparison.OrdinalIgnoreCase) < 0) return null;
            string space = Text(m, "CatalogNamespace"), item = Text(m, "CatalogItemId"), app = Text(m, "AppName");
            Regex plain = new Regex(@"\A[\w-]+\z");
            if (!plain.IsMatch(space) || !plain.IsMatch(item) || !plain.IsMatch(app)) return null;
            return "com.epicgames.launcher://apps/" + space + "%3A" + item + "%3A" + app + "?action=launch&silent=true";
        }

        private static string Text(Dictionary<string, object> m, string key)
        {
            object v;
            return m.TryGetValue(key, out v) ? Convert.ToString(v) : "";
        }
    }
}
