using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace TslGameTrim
{
    public static class Shell
    {
        /// <summary>
        /// Opens a file or a link through Explorer, so that the browser or editor
        /// does not inherit our administrator rights.
        /// </summary>
        public static void Open(string target)
        {
            string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            Process.Start(explorer, "\"" + target + "\"").Dispose();
        }

        /// <summary>
        /// Explorer announces a new taskbar with this message, and the tray icon is added again.
        /// Windows hides it from programs with administrator rights unless they ask for it.
        /// </summary>
        public static void AllowTaskbarCreated()
        {
            ChangeWindowMessageFilter(RegisterWindowMessage("TaskbarCreated"), 1);
        }

        /// <summary>The window needs far more memory than the rest of the program. Give it back once it is closed.</summary>
        public static void ReleaseMemorySoon()
        {
            System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
            t.Interval = 1500;
            t.Tick += delegate
            {
                t.Dispose();
                GC.Collect();
                GC.WaitForPendingFinalizers();
                GC.Collect();
                using (Process me = Process.GetCurrentProcess()) SetProcessWorkingSetSize(me.Handle, new IntPtr(-1), new IntPtr(-1));
            };
            t.Start();
        }

        [DllImport("kernel32.dll")]
        private static extern bool SetProcessWorkingSetSize(IntPtr process, IntPtr min, IntPtr max);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll")]
        private static extern bool ChangeWindowMessageFilter(uint message, uint action);
    }
}
