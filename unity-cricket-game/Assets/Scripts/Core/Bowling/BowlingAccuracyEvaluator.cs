using UnityEngine;
using Cricket.Core.BallPhysics;
using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Core.Bowling
{
    /// <summary>
    /// Turns a bowler's plan (delivery type, aim, meter timing) plus the pitch and bowler skill
    /// into fully resolved physics parameters the trajectory simulator can run, plus the actual
    /// line/length the ball ends up on (which can drift from the aim based on execution quality).
    /// </summary>
    public static class BowlingAccuracyEvaluator
    {
        private const float IdealMeterTiming = 0.6f;
        private const float OverstepThreshold = 0.85f;
        private const float SwingAccelScale = 3f;
        private const float SeamKickScale = 2f;
        private const float SpinKickScale = 2.5f;

        public static DeliveryEvaluationResult Evaluate(
            DeliveryPlan plan,
            PlayerDefinition bowler,
            PitchDefinition pitch,
            DifficultyDefinition difficulty,
            BatsHand strikerHand,
            IRandomSource random)
        {
            var delivery = plan.Delivery;

            float meterError = Mathf.Abs(plan.MeterTiming - IdealMeterTiming) / IdealMeterTiming;
            float accuracySkill = bowler != null ? bowler.bowlingAccuracy : 0.5f;
            float executionError = Mathf.Clamp01(meterError * (1f - accuracySkill * 0.6f) + delivery.executionDifficulty * 0.3f);

            bool isNoBall = false;
            if (plan.MeterTiming > OverstepThreshold)
            {
                float oversteFraction = (plan.MeterTiming - OverstepThreshold) / (1f - OverstepThreshold);
                float noBallChance = (difficulty != null ? difficulty.noBallChance : 0.05f) * (0.5f + oversteFraction);
                isNoBall = random.NextFloat01() < noBallChance;
            }

            float handSign = strikerHand == BatsHand.Left ? -1f : 1f;
            float aimX = PitchGeometry.LineOffsetX(plan.AimLine) * handSign;
            float aimDistanceFromBatterStumps = PitchGeometry.LengthOffsetFromBatterStumps(plan.AimLength);
            float aimZ = PitchGeometry.PitchLength - aimDistanceFromBatterStumps;

            float lineDeviation = (random.NextFloat01() * 2f - 1f) * executionError * 0.6f;
            float lengthDeviation = (random.NextFloat01() * 2f - 1f) * executionError * 1.8f;

            float actualX = aimX + lineDeviation;
            float actualZ = Mathf.Clamp(aimZ + lengthDeviation, PitchGeometry.BowlerReleaseZ + 1f, PitchGeometry.PitchLength - 0.1f);
            float actualDistanceFromBatterStumps = PitchGeometry.PitchLength - actualZ;

            BallLine actualLine = PitchGeometry.ClassifyLine(actualX * handSign);
            BallLength actualLength = PitchGeometry.ClassifyLength(actualDistanceFromBatterStumps);
            bool isWide = actualLine == BallLine.WideOutsideOff || actualLine == BallLine.WideOutsideLeg;

            float baseSpeedMs = (bowler != null ? bowler.basePaceKmh : 130f) / 3.6f;
            float releaseSpeed = baseSpeedMs * delivery.paceFraction;

            Vector3 releasePosition = new Vector3(plan.RoundTheWicket ? 0.6f : -0.6f, PitchGeometry.BowlerReleaseHeight, PitchGeometry.BowlerReleaseZ);
            Vector3 bouncePoint = new Vector3(actualX, PitchGeometry.GroundY, actualZ);

            Vector3 horizontalDelta = new Vector3(bouncePoint.x - releasePosition.x, 0f, bouncePoint.z - releasePosition.z);
            float horizontalDistance = Mathf.Max(0.1f, horizontalDelta.magnitude);
            float timeToBounce = horizontalDistance / Mathf.Max(1f, releaseSpeed);

            float gravity = BallPhysicsConfig.Default.Gravity;
            float verticalDrop = releasePosition.y - PitchGeometry.GroundY;
            float releaseVy = (0.5f * gravity * timeToBounce * timeToBounce - verticalDrop) / timeToBounce;

            Vector3 releaseVelocity = new Vector3(
                horizontalDelta.x / timeToBounce,
                releaseVy,
                horizontalDelta.z / timeToBounce);

            bool isPace = delivery.style == BowlingStyle.Pace;
            float seamAssist = pitch != null ? pitch.seamAssistance : 1f;
            float spinAssist = pitch != null ? pitch.spinAssistance : 1f;
            float bounceMultiplier = pitch != null ? pitch.bounceMultiplier : 1f;
            float paceRetention = pitch != null ? pitch.paceRetention : 0.85f;

            var physics = new DeliveryParameters
            {
                ReleasePosition = releasePosition,
                ReleaseVelocity = releaseVelocity,
                SwingAccel = isPace ? delivery.swingAmount * seamAssist * SwingAccelScale : 0f,
                SeamKick = isPace ? delivery.seamDeviation * seamAssist * SeamKickScale : 0f,
                SpinKick = !isPace ? delivery.spinDeviation * spinAssist * SpinKickScale : 0f,
                BounceRestitution = Mathf.Clamp(bounceMultiplier * 0.45f, 0.3f, 0.7f),
                PaceRetention = paceRetention,
            };

            return new DeliveryEvaluationResult
            {
                Physics = physics,
                ActualLine = actualLine,
                ActualLength = actualLength,
                IsNoBall = isNoBall,
                IsWide = isWide,
                ReleaseSpeedMetersPerSecond = releaseSpeed,
            };
        }
    }
}
