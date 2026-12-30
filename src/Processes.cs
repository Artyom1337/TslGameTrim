using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace TslGameTrim
{
    /// <summary>Reads the process list and closes a process. No injection, no memory access.</summary>
    public sealed class Processes
    {
        private readonly string name;
        private readonly int session = Process.GetCurrentProcess().SessionId;

        public Processes(string processName) { name = processName; }

        public List<ProcInfo> Scan()
        {
            List<ProcInfo> list = new List<ProcInfo>();
            HashSet<int> windows = null;
            foreach (Process p in Process.GetProcessesByName(name))
            {
                using (p)
                {
                    try
                    {
                        if (p.SessionId != session) continue;
                        if (windows == null) windows = PidsWithVisibleWindow();
                        ProcInfo i = new ProcInfo();
                        i.Pid = p.Id;
                        i.WorkingSet = p.WorkingSet64;
                        i.PrivateBytes = p.PrivateMemorySize64;
                        i.HasWindow = windows.Contains(p.Id);
                        IntPtr h = OpenProcess(QueryLimited, false, p.Id);
                        if (h != IntPtr.Zero)
                        {
                            try { i.Start = StartTime(h); i.Path = ImagePath(h); }
                            finally { CloseHandle(h); }
                        }
                        list.Add(i);
                    }
                    // exited while we were looking, or Windows refused to tell
                    catch (InvalidOperationException) { }
                    catch (System.ComponentModel.Win32Exception) { }
                }
            }
            return list;
        }

        /// <summary>Asks the windows of a process to close, like the cross in the corner. False if there are none.</summary>
        public bool AskToClose(ProcInfo target)
        {
            bool asked = false;
            EnumWindows(delegate(IntPtr w, IntPtr l)
            {
                int pid;
                GetWindowThreadProcessId(w, out pid);
                if (pid == target.Pid && IsWindowVisible(w)) asked |= PostMessage(w, CloseMessage, IntPtr.Zero, IntPtr.Zero);
                return true;
            }, IntPtr.Zero);
            return asked;
        }

        /// <summary>Returns null on success, otherwise the error text.</summary>
        public string Close(ProcInfo target)
        {
            IntPtr h = OpenProcess(Terminate | QueryLimited | Synchronize, false, target.Pid);
            if (h == IntPtr.Zero) return LastError();
            try
            {
                // The handle pins the process, so this check cannot be fooled by PID reuse.
                if (target.Start == 0 || StartTime(h) != target.Start) return "process has changed";
                if (!TerminateProcess(h, 1)) return LastError();
                return WaitForSingleObject(h, 2000) == 0 ? null : "process did not exit";
            }
            finally { CloseHandle(h); }
        }

        private static string LastError()
        {
            return new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error()).Message;
        }

        private static long StartTime(IntPtr h)
        {
            long c, e, k, u;
            return GetProcessTimes(h, out c, out e, out k, out u) ? c : 0;
        }

        private static string ImagePath(IntPtr h)
        {
            StringBuilder sb = new StringBuilder(1024);
            int n = sb.Capacity;
            return QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : null;
        }

        private static HashSet<int> PidsWithVisibleWindow()
        {
            HashSet<int> pids = new HashSet<int>();
            EnumWindows(delegate(IntPtr w, IntPtr l)
            {
                if (IsWindowVisible(w))
                {
                    int pid;
                    GetWindowThreadProcessId(w, out pid);
                    pids.Add(pid);
                }
                return true;
            }, IntPtr.Zero);
            return pids;
        }

        private const uint Terminate = 0x0001, QueryLimited = 0x1000, Synchronize = 0x00100000;
        private const uint CloseMessage = 0x0010;
        private delegate bool EnumProc(IntPtr w, IntPtr l);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool TerminateProcess(IntPtr h, uint code);
        [DllImport("kernel32.dll")]
        private static extern uint WaitForSingleObject(IntPtr h, uint ms);
        [DllImport("kernel32.dll")]
        private static extern bool GetProcessTimes(IntPtr h, out long c, out long e, out long k, out long u);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr h, uint flags, StringBuilder sb, ref int n);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumProc cb, IntPtr l);
        [DllImport("user32.dll")]
        private static extern bool PostMessage(IntPtr w, uint msg, IntPtr wp, IntPtr lp);
        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr w);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr w, out int pid);
    }
}
