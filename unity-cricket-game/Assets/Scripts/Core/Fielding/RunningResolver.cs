using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Core.Fielding
{
    /// <summary>
    /// Automatic running-between-wickets resolution for Phase 2: given how long the fielding side
    /// took to return the ball, decides how many runs the batters complete and whether a risked
    /// extra run costs a wicket. Interactive call/cancel/complete controls for the human player are
    /// not implemented yet - this automatic model is the honest Phase 2 baseline (see README).
    /// </summary>
    public static class RunningResolver
    {
        private const float TurnPenaltySeconds = 0.3f;
        private const float ExtraRunAttemptChance = 0.3f;
        private const float RunOutChanceWhenTight = 0.6f;
        private const int MaxRunsPerBall = 3;

        public static RunningOutcome Resolve(FieldingOutcome fielding, PlayerDefinition striker, PlayerDefinition nonStriker, IRandomSource random)
        {
            if (fielding.WasCaught)
            {
                return RunningOutcome.Safe(0);
            }

            if (fielding.IsBoundary)
            {
                return RunningOutcome.Safe(fielding.BoundaryRuns);
            }

            float strikerSpeed = striker != null ? striker.sprintSpeedMetersPerSecond : 7.5f;
            float nonStrikerSpeed = nonStriker != null ? nonStriker.sprintSpeedMetersPerSecond : 7.5f;
            float averageSpeed = (strikerSpeed + nonStrikerSpeed) * 0.5f;

            float timePerRun = PitchGeometry.PitchLength / Mathf.Max(1f, averageSpeed) + TurnPenaltySeconds;

            int safeRuns = Mathf.Clamp(Mathf.FloorToInt(fielding.TotalReturnTimeSeconds / timePerRun), 0, MaxRunsPerBall);

            bool attemptExtra = safeRuns < MaxRunsPerBall && random.NextFloat01() < ExtraRunAttemptChance;
            if (!attemptExtra)
            {
                return RunningOutcome.Safe(safeRuns);
            }

            float extraRunTime = timePerRun * (safeRuns + 1);
            bool isTight = extraRunTime > fielding.TotalReturnTimeSeconds;

            if (isTight && random.NextFloat01() < RunOutChanceWhenTight)
            {
                RunOutBatter batterOut = (safeRuns % 2 == 0) ? RunOutBatter.Striker : RunOutBatter.NonStriker;
                return RunningOutcome.RunOut(safeRuns, batterOut);
            }

            return RunningOutcome.Safe(safeRuns + 1);
        }
    }
}
