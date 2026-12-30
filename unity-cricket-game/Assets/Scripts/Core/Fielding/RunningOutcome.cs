using System;

namespace Cricket.Core.Fielding
{
    public enum RunOutBatter
    {
        None,
        Striker,
        NonStriker,
    }

    [Serializable]
    public struct RunningOutcome
    {
        public int RunsCompleted;
        public bool IsRunOut;
        public RunOutBatter BatterRunOut;

        public static RunningOutcome Safe(int runs)
        {
            return new RunningOutcome { RunsCompleted = runs, IsRunOut = false, BatterRunOut = RunOutBatter.None };
        }

        public static RunningOutcome RunOut(int completedRuns, RunOutBatter batterOut)
        {
            return new RunningOutcome { RunsCompleted = completedRuns, IsRunOut = true, BatterRunOut = batterOut };
        }
    }
}
