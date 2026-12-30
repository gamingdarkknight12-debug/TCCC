using System.Collections.Generic;
using UnityEngine;
using Cricket.Core.BallPhysics;
using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Core.Fielding
{
    /// <summary>
    /// Simulates what happens to a ball that's been hit into the field: outfield catches,
    /// fielders stopping it and returning it to the stumps, or a boundary. Fielders are treated
    /// as fixed positions for Phase 2 (no predictive movement, diving or relay throws yet - that's
    /// flagged as later work, not pretended here).
    /// </summary>
    public static class FieldingResolver
    {
        private const float StepSeconds = 1f / 30f;
        private const float MaxSimulatedSeconds = 15f;
        private const float CatchReachRadius = 3f;
        private const float CatchMinHeight = 0.3f;
        private const float CatchMaxHeight = 2.3f;
        private const float GroundFieldReachRadius = 4f;
        private const float ThrowSpeedMetersPerSecond = 28f;
        private const float FielderReactionSeconds = 0.3f;
        private const float OutfieldBounceRestitution = 0.4f;
        private const float OutfieldPaceRetention = 0.75f;

        public static FieldingOutcome Resolve(
            Vector3 contactOrigin,
            Vector3 exitVelocity,
            IReadOnlyList<Vector3> fielderPositions,
            IReadOnlyList<PlayerDefinition> fielders,
            IRandomSource random)
        {
            var physics = new DeliveryParameters
            {
                ReleasePosition = contactOrigin,
                ReleaseVelocity = exitVelocity,
                SwingAccel = 0f,
                SeamKick = 0f,
                SpinKick = 0f,
                BounceRestitution = OutfieldBounceRestitution,
                PaceRetention = OutfieldPaceRetention,
            };

            var simulator = new BallTrajectorySimulator();
            simulator.Initialize(physics, BallPhysicsConfig.Default);

            var alreadyAttemptedCatch = new HashSet<int>();
            int steps = Mathf.CeilToInt(MaxSimulatedSeconds / StepSeconds);

            for (int step = 0; step < steps; step++)
            {
                simulator.Step(StepSeconds);
                Vector2 ballXZ = new Vector2(simulator.Position.x, simulator.Position.z);
                float elapsed = simulator.ElapsedTime;

                if (!simulator.HasBounced && simulator.Position.y >= CatchMinHeight && simulator.Position.y <= CatchMaxHeight)
                {
                    for (int i = 0; i < fielderPositions.Count; i++)
                    {
                        if (alreadyAttemptedCatch.Contains(i)) continue;

                        Vector2 fielderXZ = new Vector2(fielderPositions[i].x, fielderPositions[i].z);
                        if (Vector2.Distance(ballXZ, fielderXZ) > CatchReachRadius) continue;

                        alreadyAttemptedCatch.Add(i);
                        float catchingSkill = fielders[i] != null ? fielders[i].catching : 0.5f;
                        float catchChance = Mathf.Lerp(0.5f, 0.95f, catchingSkill);

                        if (random.NextFloat01() < catchChance)
                        {
                            return new FieldingOutcome
                            {
                                WasCaught = true,
                                InterceptionPoint = simulator.Position,
                                TotalReturnTimeSeconds = elapsed,
                                InterceptingFielder = fielders[i],
                            };
                        }
                    }
                }

                float distanceFromCenter = Vector2.Distance(
                    ballXZ, new Vector2(PitchGeometry.PitchCenter.x, PitchGeometry.PitchCenter.z));

                if (distanceFromCenter >= PitchGeometry.BoundaryRadius)
                {
                    return new FieldingOutcome
                    {
                        IsBoundary = true,
                        BoundaryRuns = simulator.HasBounced ? 4 : 6,
                        InterceptionPoint = simulator.Position,
                        TotalReturnTimeSeconds = elapsed,
                    };
                }

                if (simulator.HasLanded(0.15f))
                {
                    for (int i = 0; i < fielderPositions.Count; i++)
                    {
                        Vector2 fielderXZ = new Vector2(fielderPositions[i].x, fielderPositions[i].z);
                        if (Vector2.Distance(ballXZ, fielderXZ) > GroundFieldReachRadius) continue;

                        return BuildFieldedOutcome(fielders[i], fielderPositions[i], simulator.Position, elapsed);
                    }
                }
            }

            // Nobody reached it within the simulated window - generous fallback so batters aren't
            // unfairly punished for an edge case the simplified model doesn't fully resolve.
            return new FieldingOutcome
            {
                InterceptionPoint = simulator.Position,
                TotalReturnTimeSeconds = MaxSimulatedSeconds + 2f,
            };
        }

        private static FieldingOutcome BuildFieldedOutcome(PlayerDefinition fielder, Vector3 fielderPosition, Vector3 ballPosition, float elapsedSeconds)
        {
            float throwDistance = Vector3.Distance(fielderPosition, new Vector3(0f, 0f, PitchGeometry.PitchLength));
            float throwAccuracy = fielder != null ? fielder.throwingAccuracy : 0.5f;
            float throwTime = throwDistance / ThrowSpeedMetersPerSecond + FielderReactionSeconds * Mathf.Lerp(1.3f, 0.8f, throwAccuracy);

            return new FieldingOutcome
            {
                InterceptionPoint = ballPosition,
                TotalReturnTimeSeconds = elapsedSeconds + throwTime,
                InterceptingFielder = fielder,
            };
        }
    }
}
