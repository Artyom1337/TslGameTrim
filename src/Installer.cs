using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace TslGameTrim
{
    /// <summary>
    /// Autostart through Task Scheduler. Nothing waits in the background: when PUBG starts,
    /// its anti-cheat drivers are registered, Windows writes that to the System log, and the
    /// scheduler starts this program about 10 seconds before TslGame.exe appears. The exe is copied to Program Files first:
    /// something that starts with administrator rights must not sit in a folder
    /// where any program can replace it.
    /// </summary>
    public static class Installer
    {
        private const string TaskName = "TslGameTrim App";
        public const string GameArgument = "--game";

        /// <summary>
        /// Event 7045, "a service was installed". The first driver belongs to PUBG. The second one, BattlEye,
        /// is used by other games too; it is here in case PUBG renames its own.
        /// </summary>
        public const string LaunchQuery =
            "<QueryList><Query Id=\"0\" Path=\"System\"><Select Path=\"System\">" +
            "*[System[Provider[@Name='Service Control Manager'] and (EventID=7045)]] and " +
            "*[EventData[Data[@Name='ServiceName']='navagio' or Data[@Name='ServiceName']='BEDaisy']]" +
            "</Select></Query></QueryList>";
        private static readonly string InstallDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "TslGameTrim");
        public static readonly string InstalledExe = Path.Combine(InstallDir, "TslGameTrim.exe");

        public static bool RunsInstalledCopy
        {
            get { return string.Equals(AppInfo.OwnExe, InstalledExe, StringComparison.OrdinalIgnoreCase); }
        }

        public static bool InstalledCopyDiffers()
        {
            if (RunsInstalledCopy || !File.Exists(InstalledExe)) return false;
            byte[] a = File.ReadAllBytes(AppInfo.OwnExe), b = File.ReadAllBytes(InstalledExe);
            if (a.Length != b.Length) return true;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return true;
            return false;
        }

        public static void CopyToProgramFiles()
        {
            if (RunsInstalledCopy) return;
            Directory.CreateDirectory(InstallDir);
            File.Copy(AppInfo.OwnExe, InstalledExe, true);
        }

        public static bool AutostartEnabled
        {
            get { string output, error; return Schtasks("/Query /TN \"" + TaskName + "\"", out output, out error) == 0; }
        }

        /// <summary>False also for the task of version 0.1, which started with Windows.</summary>
        public static bool StartsWithGame
        {
            get
            {
                string output, error;
                return Schtasks("/Query /XML /TN \"" + TaskName + "\"", out output, out error) == 0 && output.Contains("<EventTrigger>");
            }
        }

        /// <summary>Replaces the task of version 0.1, if there is one.</summary>
        public static void UpgradeTask()
        {
            if (AutostartEnabled && !StartsWithGame) EnableAutostart();
        }

        public static string TaskXml(string userName, string exe)
        {
            string user = SecurityElement.Escape(userName);
            return
                "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                "<Triggers><EventTrigger><Enabled>true</Enabled><Subscription>" + SecurityElement.Escape(LaunchQuery) +
                "</Subscription></EventTrigger></Triggers>" +
                "<Principals><Principal id=\"Author\"><UserId>" + user + "</UserId>" +
                "<LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                // Parallel: a second start only tells the first one that a new game is coming.
                "<Settings><MultipleInstancesPolicy>Parallel</MultipleInstancesPolicy>" +
                "<DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
                "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>" +
                "<ExecutionTimeLimit>PT0S</ExecutionTimeLimit></Settings>" +
                "<Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(exe) + "</Command>" +
                "<Arguments>" + GameArgument + "</Arguments></Exec></Actions></Task>";
        }

        public static void EnableAutostart()
        {
            CopyToProgramFiles();
            string xml = TaskXml(WindowsIdentity.GetCurrent().Name, InstalledExe);
            string file = Path.Combine(InstallDir, "task.xml");
            File.WriteAllText(file, xml, Encoding.Unicode);
            try
            {
                string output, error;
                if (Schtasks("/Create /F /TN \"" + TaskName + "\" /XML \"" + file + "\"", out output, out error) != 0)
                    throw new InvalidOperationException(error.Trim());
            }
            finally { File.Delete(file); }
        }

        public static void DisableAutostart()
        {
            string output, error;
            if (AutostartEnabled && Schtasks("/Delete /F /TN \"" + TaskName + "\"", out output, out error) != 0)
                throw new InvalidOperationException(error.Trim());
        }

        private static string ShortcutFile
        {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppInfo.Name + ".lnk"); }
        }

        public static bool HasShortcut { get { return File.Exists(ShortcutFile); } }

        /// <summary>The shortcut points to the copy in Program Files, so the downloaded file can be moved or deleted.</summary>
        public static void CreateShortcut()
        {
            CopyToProgramFiles();
            Type type = Type.GetTypeFromProgID("WScript.Shell", true);
            object shell = Activator.CreateInstance(type);
            object link = type.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { ShortcutFile });
            link.GetType().InvokeMember("TargetPath", BindingFlags.SetProperty, null, link, new object[] { InstalledExe });
            link.GetType().InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, link, new object[] { InstallDir });
            link.GetType().InvokeMember("Save", BindingFlags.InvokeMethod, null, link, null);
        }

        public static void DeleteShortcut() { File.Delete(ShortcutFile); }

        /// <summary>Removes everything this program created. The caller must exit right after.</summary>
        public static void Remove(Settings settings)
        {
            DisableAutostart();
            DeleteShortcut();
            foreach (string f in new[] { "settings.ini", "TslGameTrim.log", "TslGameTrim.log.old" })
                File.Delete(Path.Combine(settings.Dir, f));
            if (Directory.Exists(settings.Dir) && Directory.GetFileSystemEntries(settings.Dir).Length == 0)
                Directory.Delete(settings.Dir);
            File.Delete(InstalledExe + ".old");
            if (!File.Exists(InstalledExe)) return;

            // A running exe cannot delete itself, so cmd does it a few seconds later.
            ProcessStartInfo p = new ProcessStartInfo(SystemFile("cmd.exe"),
                "/c ping -n 4 127.0.0.1 >nul & del \"" + InstalledExe + "\" & rmdir \"" + InstallDir + "\"");
            p.WorkingDirectory = Environment.SystemDirectory;
            p.UseShellExecute = false;
            p.CreateNoWindow = true;
            Process.Start(p).Dispose();
        }

        private static string SystemFile(string name) { return Path.Combine(Environment.SystemDirectory, name); }

        private static int Schtasks(string args, out string output, out string error)
        {
            ProcessStartInfo i = new ProcessStartInfo(SystemFile("schtasks.exe"), args);
            i.UseShellExecute = false;
            i.CreateNoWindow = true;
            i.RedirectStandardOutput = true;
            i.RedirectStandardError = true;
            i.StandardErrorEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
            using (Process p = Process.Start(i))
            {
                output = p.StandardOutput.ReadToEnd();
                error = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode;
            }
        }
    }
}
