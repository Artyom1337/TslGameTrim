using System;
using System.Collections.Generic;

namespace TslGameTrim
{
    /// <summary>What we know about one TslGame.exe process at one moment.</summary>
    public sealed class ProcInfo
    {
        public int Pid;
        public long Start;          // creation time, 0 if unknown; protects against PID reuse
        public long WorkingSet;
        public long PrivateBytes;
        public bool HasWindow;      // owns a visible top-level window
        public string Path;         // null if unknown

        public long Size { get { return Math.Max(WorkingSet, PrivateBytes); } }
        public string Key { get { return Pid + ":" + Start; } }
    }

    public enum Phase
    {
        NoGame,     // TslGame.exe is not running
        Loading,    // running, but no process looks like the loaded game yet
        Waiting,    // helper found, the safety pause is running
        Settling,   // pause is over, but the game is still actively loading data
        Watching,   // game is loaded, no helper process
        Stopped     // too many attempts in this game session
    }

    public sealed class Decision
    {
        public Phase Phase;
        public int SecondsLeft;
        public ProcInfo Main;
        public List<ProcInfo> ToClose = new List<ProcInfo>();
        public bool GameExitedAfterClose;   // the game disappeared right after we closed a helper
    }

    /// <summary>
    /// Decides which process may be closed and when. Has no access to the system:
    /// it only looks at the snapshots it is given, so every rule can be tested.
    ///
    /// The game process is never a candidate. When in doubt, nothing is closed.
    /// </summary>
    public sealed class Engine
    {
        public const int MaxAttempts = 3;         // per game session
        public const int RetrySec = 30;           // pause between attempts
        public const int HelperMinAgeSec = 10;    // a helper must stay small this long
        public const int SettleWindowSec = 20;    // memory must be steady over this window...
        public const int SettleMaxExtraSec = 180; // ...but do not wait for that longer than this
        public const int CrashWindowSec = 30;
        public const int SizeRatio = 10;          // the game must be this much larger than the helper

        private const long MB = 1024 * 1024;

        public int DelaySec = 60;
        public int GameMinMB = 1024;
        public int SmallMaxMB = 50;

        private ProcInfo tracked;     // the game process
        private double readyAt;
        private int attempts;
        private double nextAttemptAt;
        private double lastCloseAt = double.NegativeInfinity;
        private readonly Dictionary<string, double> helperSince = new Dictionary<string, double>();
        private readonly List<KeyValuePair<double, long>> memory = new List<KeyValuePair<double, long>>();

        /// <param name="now">Monotonic time in seconds.</param>
        /// <param name="force">"Close now": skip the pauses, keep all the identity checks.</param>
        public Decision Tick(IList<ProcInfo> procs, double now, bool force)
        {
            Decision d = new Decision();

            if (tracked != null && Find(procs, tracked) == null)
            {
                d.GameExitedAfterClose = now - lastCloseAt <= CrashWindowSec;
                Reset();
            }
            if (procs.Count == 0)
            {
                Reset();
                d.Phase = Phase.NoGame;
                return d;
            }

            if (tracked == null)
            {
                ProcInfo largest = Largest(procs);
                if (!LooksLoaded(largest))
                {
                    d.Phase = Phase.Loading;
                    return d;
                }
                tracked = largest;
                readyAt = now;
            }

            ProcInfo main = Find(procs, tracked);
            if (main.Start != 0) tracked = main;
            d.Main = main;
            memory.Add(new KeyValuePair<double, long>(now, main.Size));
            while (memory.Count > 1 && memory[1].Key <= now - SettleWindowSec) memory.RemoveAt(0);

            List<ProcInfo> helpers = UpdateHelpers(procs, main, now);
            if (helpers.Count == 0)
            {
                d.Phase = Phase.Watching;
                return d;
            }

            if (force)
            {
                // The game must still look loaded at the very moment of closing.
                d.Phase = Phase.Waiting;
                if (LooksLoaded(main)) d.ToClose = helpers;
                return d;
            }

            if (attempts >= MaxAttempts)
            {
                d.Phase = Phase.Stopped;
                return d;
            }

            double left = Math.Max(readyAt + DelaySec, nextAttemptAt) - now;
            foreach (ProcInfo h in helpers)
                left = Math.Max(left, helperSince[h.Key] + HelperMinAgeSec - now);
            if (left > 0)
            {
                d.Phase = Phase.Waiting;
                d.SecondsLeft = (int)Math.Ceiling(left);
                return d;
            }

            bool waitedEnough = now - readyAt >= DelaySec + SettleMaxExtraSec;
            if (!LooksLoaded(main) || (!IsSettled(now) && !waitedEnough))
            {
                d.Phase = Phase.Settling;
                return d;
            }

            d.Phase = Phase.Waiting;
            d.ToClose = helpers;
            return d;
        }

        /// <summary>Call once after trying to close the processes from Decision.ToClose.</summary>
        public void ReportAttempt(bool anyClosed, double now)
        {
            attempts++;
            nextAttemptAt = now + RetrySec;
            if (anyClosed) lastCloseAt = now;
        }

        private void Reset()
        {
            tracked = null;
            readyAt = 0;
            attempts = 0;
            nextAttemptAt = 0;
            lastCloseAt = double.NegativeInfinity;
            helperSince.Clear();
            memory.Clear();
        }

        private bool LooksLoaded(ProcInfo p)
        {
            return p.HasWindow && p.Size >= GameMinMB * MB;
        }

        private bool IsHelper(ProcInfo p, ProcInfo main)
        {
            if (p.Pid == main.Pid) return false;
            if (p.HasWindow) return false;
            if (p.WorkingSet >= SmallMaxMB * MB) return false;
            if (main.Size < p.WorkingSet * SizeRatio) return false;
            if (p.Path != null && main.Path != null &&
                !string.Equals(p.Path, main.Path, StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        private List<ProcInfo> UpdateHelpers(IList<ProcInfo> procs, ProcInfo main, double now)
        {
            List<ProcInfo> helpers = new List<ProcInfo>();
            HashSet<string> alive = new HashSet<string>();
            foreach (ProcInfo p in procs)
            {
                if (!IsHelper(p, main)) continue;
                helpers.Add(p);
                alive.Add(p.Key);
                if (!helperSince.ContainsKey(p.Key)) helperSince[p.Key] = now;
            }
            // A process that grew or opened a window starts from zero if it shrinks again.
            foreach (string key in new List<string>(helperSince.Keys))
                if (!alive.Contains(key)) helperSince.Remove(key);
            return helpers;
        }

        private bool IsSettled(double now)
        {
            if (memory[0].Key > now - SettleWindowSec) return false;
            long min = long.MaxValue, max = 0;
            foreach (KeyValuePair<double, long> m in memory)
            {
                min = Math.Min(min, m.Value);
                max = Math.Max(max, m.Value);
            }
            return max - min <= max / 10;
        }

        private static ProcInfo Largest(IList<ProcInfo> procs)
        {
            ProcInfo best = procs[0];
            foreach (ProcInfo p in procs) if (p.Size > best.Size) best = p;
            return best;
        }

        private static ProcInfo Find(IList<ProcInfo> procs, ProcInfo known)
        {
            // Anti-cheat may hide the start time for a while; that alone does not make it another process.
            foreach (ProcInfo p in procs)
                if (p.Pid == known.Pid && (p.Start == known.Start || p.Start == 0 || known.Start == 0)) return p;
            return null;
        }
    }
}
