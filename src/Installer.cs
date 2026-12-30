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
    /// Autostart through Task Scheduler. The exe is copied to Program Files first:
    /// something that starts with administrator rights must not sit in a folder
    /// where any program can replace it.
    /// </summary>
    public static class Installer
    {
        private const string TaskName = "TslGameTrim App";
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
            get { string ignored; return Schtasks("/Query /TN \"" + TaskName + "\"", out ignored) == 0; }
        }

        public static void EnableAutostart()
        {
            CopyToProgramFiles();
            string user = SecurityElement.Escape(WindowsIdentity.GetCurrent().Name);
            string xml =
                "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">" +
                "<Triggers><LogonTrigger><UserId>" + user + "</UserId></LogonTrigger></Triggers>" +
                "<Principals><Principal id=\"Author\"><UserId>" + user + "</UserId>" +
                "<LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>" +
                "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy>" +
                "<DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>" +
                "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries>" +
                "<ExecutionTimeLimit>PT0S</ExecutionTimeLimit></Settings>" +
                "<Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(InstalledExe) + "</Command>" +
                "<Arguments>--tray</Arguments></Exec></Actions></Task>";
            string file = Path.Combine(InstallDir, "task.xml");
            File.WriteAllText(file, xml, Encoding.Unicode);
            try
            {
                string error;
                if (Schtasks("/Create /F /TN \"" + TaskName + "\" /XML \"" + file + "\"", out error) != 0)
                    throw new InvalidOperationException(error.Trim());
            }
            finally { File.Delete(file); }
        }

        public static void DisableAutostart()
        {
            string error;
            if (AutostartEnabled && Schtasks("/Delete /F /TN \"" + TaskName + "\"", out error) != 0)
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

        private static int Schtasks(string args, out string error)
        {
            ProcessStartInfo i = new ProcessStartInfo(SystemFile("schtasks.exe"), args);
            i.UseShellExecute = false;
            i.CreateNoWindow = true;
            i.RedirectStandardError = true;
            i.StandardErrorEncoding = Encoding.GetEncoding(CultureInfo.CurrentCulture.TextInfo.OEMCodePage);
            using (Process p = Process.Start(i))
            {
                error = p.StandardError.ReadToEnd();
                p.WaitForExit();
                return p.ExitCode;
            }
        }
    }
}
