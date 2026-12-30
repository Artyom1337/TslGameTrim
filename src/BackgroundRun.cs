namespace TslGameTrim
{
    /// <summary>
    /// Decides when a program that Windows started together with the game has nothing left to do.
    /// Like Engine, it has no access to the system.
    /// </summary>
    public sealed class BackgroundRun
    {
        public const int StartWaitSec = 180;    // from the launch event to the first game process
        public const int LoadLimitSec = 900;    // the processes are there, but none of them becomes the game
        public const int WatchSec = 180;        // the game is running and there is no extra process

        private double expectUntil = double.NegativeInfinity;
        private double loadingSince = double.NaN, gameSince = double.NaN;

        /// <summary>The game is about to start: do not leave before it does.</summary>
        public void Expect(double now) { expectUntil = now + StartWaitSec; }

        /// <summary>Call after every Engine.Tick, also while the window is open.</summary>
        /// <param name="closedAt">When a process was closed in this game, NaN if none was.</param>
        public bool IsDone(Decision d, double closedAt, bool paused, double now)
        {
            if (d.Phase != Phase.Loading) loadingSince = double.NaN;
            else if (double.IsNaN(loadingSince)) loadingSince = now;
            if (d.Main == null) gameSince = double.NaN;
            else if (double.IsNaN(gameSince)) gameSince = now;

            if (paused) return true;
            switch (d.Phase)
            {
                case Phase.NoGame: return now >= expectUntil;
                case Phase.Loading: return now - loadingSince >= LoadLimitSec;
                case Phase.Waiting: return false;
            }
            // A crash right after the cleanup must still be noticed.
            if (!double.IsNaN(closedAt)) return now - closedAt > Engine.CrashWindowSec;
            return d.Phase == Phase.Stopped || now - gameSince >= WatchSec;
        }
    }
}
