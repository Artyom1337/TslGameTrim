using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace TslGameTrim
{
    public sealed class Release
    {
        public Version Version;
        public string Page;
        public string FileUrl;      // null if the release has no file we can verify
        public string Sha256;

        public bool IsNewerThan(Version v) { return Version > v; }

        /// <summary>1.2.3 to 1.2.4 is a small fix: show it in the window, but do not disturb with a notification.</summary>
        public bool IsImportantFor(Version v) { return Version.Major != v.Major || Version.Minor != v.Minor; }
    }

    /// <summary>
    /// Asks GitHub for the latest release. Nothing is installed without a click, and
    /// the file is only accepted if its SHA-256 matches the one published by GitHub.
    /// </summary>
    public static class Updater
    {
        private const string FilePrefix = AppInfo.GitHub + "/releases/download/";
        private const int MaxBytes = 30 * 1024 * 1024;

        private static string LatestUrl
        {
            get
            {
#if DEV
                string test = Environment.GetEnvironmentVariable("TRIM_TEST_UPDATE");
                if (test != null) return test;
#endif
                return "https://api.github.com/repos/" + AppInfo.Repository + "/releases/latest";
            }
        }

        /// <summary>Returns null if nothing has been released yet. Throws WebException without a connection.</summary>
        public static Release GetLatest()
        {
            try
            {
                using (WebClient c = Client()) return Parse(c.DownloadString(LatestUrl));
            }
            catch (WebException e)
            {
                HttpWebResponse r = e.Response as HttpWebResponse;
                if (r != null && r.StatusCode == HttpStatusCode.NotFound) return null;
                throw;
            }
        }

        public static Release Parse(string json)
        {
            Dictionary<string, object> m = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
            Release r = new Release();
            Version v = System.Version.Parse(Text(m, "tag_name").TrimStart('v'));
            r.Version = new Version(v.Major, v.Minor, Math.Max(v.Build, 0));
            r.Page = AppInfo.GitHub + "/releases/tag/" + Uri.EscapeDataString(Text(m, "tag_name"));
            object assets;
            if (!m.TryGetValue("assets", out assets) || !(assets is System.Collections.IEnumerable)) return r;
            foreach (object o in (System.Collections.IEnumerable)assets)
            {
                Dictionary<string, object> a = o as Dictionary<string, object>;
                if (a == null || Text(a, "name") != AppInfo.ExeName) continue;
                string url = Text(a, "browser_download_url"), digest = Text(a, "digest");
                if (!IsTrusted(url) || !digest.StartsWith("sha256:") || digest.Length != 7 + 64) continue;
                r.FileUrl = url;
                r.Sha256 = digest.Substring(7);
            }
            return r;
        }

        private static bool IsTrusted(string url)
        {
#if DEV
            if (url.StartsWith("http://127.0.0.1:")) return true;
#endif
            return url.StartsWith(FilePrefix, StringComparison.Ordinal);
        }

        /// <summary>Downloads the new version into memory and checks it.</summary>
        public static byte[] Download(Release r)
        {
            byte[] file;
            using (WebClient c = Client()) file = c.DownloadData(r.FileUrl);
            if (file.Length > MaxBytes || !Matches(file, r.Sha256)) throw new InvalidDataException("SHA-256");
            return file;
        }

        public static bool Matches(byte[] file, string sha256)
        {
            using (SHA256 h = SHA256.Create())
                return BitConverter.ToString(h.ComputeHash(file)).Replace("-", "").Equals(sha256, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Replaces this program and its copy in Program Files, then starts the new version. The caller must exit.</summary>
        public static void InstallAndStart(byte[] file)
        {
            Replace(AppInfo.OwnExe, file);
#if !DEV
            if (!Installer.RunsInstalledCopy && File.Exists(Installer.InstalledExe)) Replace(Installer.InstalledExe, file);
#endif
            Process.Start(AppInfo.OwnExe, "--updated").Dispose();
        }

        // Windows does not let a running exe be overwritten, but it can be renamed.
        private static void Replace(string exe, byte[] file)
        {
            string old = exe + ".old", fresh = exe + ".new";
            File.WriteAllBytes(fresh, file);
            File.Delete(old);
            File.Move(exe, old);
            try { File.Move(fresh, exe); }
            catch { File.Move(old, exe); throw; }
        }

        /// <summary>Removes what the previous update left behind.</summary>
        public static void CleanUp()
        {
            foreach (string exe in new[] { AppInfo.OwnExe, Installer.InstalledExe })
            {
                try { File.Delete(exe + ".old"); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        private static WebClient Client()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            WebClient c = new WebClient();
            c.Headers[HttpRequestHeader.UserAgent] = AppInfo.Name;
            c.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json, application/octet-stream";
            return c;
        }

        private static string Text(Dictionary<string, object> m, string key)
        {
            object v;
            return m.TryGetValue(key, out v) ? Convert.ToString(v) : "";
        }
    }
}
