using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Core.Batting
{
    /// <summary>
    /// Turns a batter's shot choice plus the ball that was actually bowled into a believable
    /// outcome: defended, missed, bowled, lbw, edged, mishit or middled, with an exit velocity
    /// for anything that makes contact. Pure logic, deterministic given the injected IRandomSource.
    /// </summary>
    public static class ShotResolver
    {
        private const float MinExitSpeed = 2f;
        private const float BaseExitSpeed = 8f;
        private const float BatterPowerExitSpeed = 20f;

        public static ShotOutcome Resolve(ShotResolutionContext context, IRandomSource random)
        {
            var shot = context.Shot;
            var difficulty = context.Difficulty;

            TimingResult timing = TimingEvaluator.Evaluate(
                context.Input.TimingErrorSeconds,
                shot != null ? shot.timingWindowScale : 1f,
                difficulty != null ? difficulty.timingWindowScale : 1f);

            if (context.Input.ShotType == ShotType.Leave)
            {
                return ResolveLeave(context, timing, random);
            }

            float contactQuality = ComputeContactQuality(context, timing);
            float roll = random.NextFloat01();

            if (contactQuality < 0.25f)
            {
                return ResolveBeaten(context, timing, roll, random);
            }

            if (contactQuality < 0.55f)
            {
                return ResolveMisHit(context, timing, contactQuality, roll, random);
            }

            return ResolveMiddled(context, timing, contactQuality);
        }

        private static float ComputeContactQuality(ShotResolutionContext context, TimingResult timing)
        {
            var shot = context.Shot;
            var batter = context.Batter;

            float timingQuality = TimingEvaluator.QualityFromResult(timing);
            float footworkQuality = shot.SupportsFootwork(context.Input.Footwork) ? 1f : 0.5f;
            float suitability = shot.LineLengthSuitability(context.ActualLine, context.ActualLength);
            float skill = batter != null
                ? batter.technique * 0.5f + batter.GetShotProficiency(shot.shotType) * 0.5f
                : 0.5f;
            float deliveryDifficulty = context.Delivery != null ? context.Delivery.executionDifficulty : 0.3f;

            float quality = timingQuality * 0.4f
                + suitability * 0.25f
                + skill * 0.2f
                + footworkQuality * 0.15f
                - deliveryDifficulty * 0.15f
                - shot.riskFactor * 0.1f;

            // Bad timing caps how well you can possibly connect, no matter how suitable the shot
            // choice or how skilled the batter - you simply cannot middle a badly mistimed shot.
            if (timing == TimingResult.TooEarly || timing == TimingResult.TooLate)
            {
                quality = Mathf.Min(quality, 0.4f);
            }
            else if (timing == TimingResult.Early || timing == TimingResult.Late)
            {
                quality = Mathf.Min(quality, 0.75f);
            }

            return Mathf.Clamp01(quality);
        }

        private static ShotOutcome ResolveLeave(ShotResolutionContext context, TimingResult timing, IRandomSource random)
        {
            bool straightEnoughToHitStumps = context.ActualLine == BallLine.Stump
                && context.ActualLength != BallLength.Bouncer;

            if (straightEnoughToHitStumps && random.NextFloat01() < 0.4f)
            {
                return ShotOutcome.Create(ContactResult.Bowled, timing, Vector3.zero, true, DismissalType.Bowled);
            }

            return ShotOutcome.Create(ContactResult.Leave, timing, Vector3.zero, false, DismissalType.None);
        }

        private static ShotOutcome ResolveBeaten(ShotResolutionContext context, TimingResult timing, float roll, IRandomSource random)
        {
            bool wideOfStumps = context.ActualLine == BallLine.WideOutsideOff || context.ActualLine == BallLine.WideOutsideLeg;

            if (!wideOfStumps && roll < 0.5f)
            {
                bool lbwShape = context.ActualLength == BallLength.Full || context.ActualLength == BallLength.Yorker;
                bool isLbw = lbwShape && context.Input.Footwork == Footwork.FrontFoot && random.NextFloat01() < 0.4f;

                return isLbw
                    ? ShotOutcome.Create(ContactResult.Lbw, timing, Vector3.zero, true, DismissalType.Lbw)
                    : ShotOutcome.Create(ContactResult.Bowled, timing, Vector3.zero, true, DismissalType.Bowled);
            }

            if (roll < 0.8f)
            {
                float edgeSign = random.NextFloat01() < 0.5f ? -1f : 1f;
                Vector3 edgeVelocity = BuildExitVelocity(context, 90f * edgeSign, 0.2f, 0.15f);
                return ShotOutcome.Create(ContactResult.EdgeCaught, timing, edgeVelocity, true, DismissalType.Caught);
            }

            return ShotOutcome.Create(ContactResult.Missed, timing, Vector3.zero, false, DismissalType.None);
        }

        private static ShotOutcome ResolveMisHit(ShotResolutionContext context, TimingResult timing, float contactQuality, float roll, IRandomSource random)
        {
            if (roll < 0.25f)
            {
                Vector3 edgeVelocity = BuildExitVelocity(context, context.Shot.baseAngleDeg + 90f, 0.2f, 0.2f);
                return ShotOutcome.Create(ContactResult.EdgeCaught, timing, edgeVelocity, true, DismissalType.Caught);
            }

            Vector3 exitVelocity = BuildExitVelocity(context, context.Input.AimAngleDeg, contactQuality, 1f);
            return ShotOutcome.Create(ContactResult.MisHit, timing, exitVelocity, false, DismissalType.None);
        }

        private static ShotOutcome ResolveMiddled(ShotResolutionContext context, TimingResult timing, float contactQuality)
        {
            Vector3 exitVelocity = BuildExitVelocity(context, context.Input.AimAngleDeg, contactQuality, 1f);
            return ShotOutcome.Create(ContactResult.Middled, timing, exitVelocity, false, DismissalType.None);
        }

        private static Vector3 BuildExitVelocity(ShotResolutionContext context, float aimAngleDeg, float contactQuality, float powerScale)
        {
            var shot = context.Shot;

            float blendedAngle = Mathf.LerpAngle(shot.baseAngleDeg, aimAngleDeg, 0.6f);
            float handedAngle = context.BattingHand == BatsHand.Left ? -blendedAngle : blendedAngle;
            Vector3 groundDirection = PitchGeometry.DirectionFromAngleDeg(handedAngle);

            float elevationDeg = Mathf.Lerp(3f, 40f, shot.elevationBias);
            float elevationRad = elevationDeg * Mathf.Deg2Rad;
            Vector3 direction = (groundDirection * Mathf.Cos(elevationRad) + Vector3.up * Mathf.Sin(elevationRad)).normalized;

            float batterPower = context.Batter != null ? context.Batter.power : 0.5f;
            float speed = (BaseExitSpeed + batterPower * BatterPowerExitSpeed) * shot.powerMultiplier * powerScale;
            speed += context.BallSpeedAtContact * 0.15f;
            speed = Mathf.Max(MinExitSpeed, speed * Mathf.Lerp(0.4f, 1f, contactQuality));

            return direction * speed;
        }
    }
}
