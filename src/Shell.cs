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

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern uint RegisterWindowMessage(string name);
        [DllImport("user32.dll")]
        private static extern bool ChangeWindowMessageFilter(uint message, uint action);
    }
}
