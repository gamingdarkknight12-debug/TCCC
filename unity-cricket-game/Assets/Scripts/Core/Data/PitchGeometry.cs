using UnityEngine;

namespace Cricket.Core.Data
{
    /// <summary>
    /// Shared placeholder pitch dimensions (meters), real cricket-pitch scale, used by both the
    /// bowling targeting code and the batting/gameplay code so everything agrees on where the
    /// creases and stumps are. Tune freely; nothing elsewhere hard-codes these numbers.
    /// </summary>
    public static class PitchGeometry
    {
        public const float PitchLength = 20.12f;
        public const float BowlerReleaseZ = 1.2f;
        public const float BowlerReleaseHeight = 2.2f;
        public const float GroundY = 0f;
        public const float BoundaryRadius = 65f;

        public static Vector3 PitchCenter => new Vector3(0f, 0f, PitchLength * 0.5f);

        /// <summary>
        /// Same angle convention as ShotDefinition.baseAngleDeg: 0 = straight back past the
        /// bowler (-Z), +90 = square on the off side (+X) for a right-handed batter, -90 = square
        /// leg side (-X), +/-180 = fine/behind the batter (+Z).
        /// </summary>
        public static Vector3 DirectionFromAngleDeg(float angleDeg)
        {
            float rad = angleDeg * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(rad), 0f, -Mathf.Cos(rad));
        }

        /// <summary>Inverse of DirectionFromAngleDeg - the horizontal direction's angle in the same convention.</summary>
        public static float AngleDegFromDirection(Vector3 direction)
        {
            return Mathf.Atan2(direction.x, -direction.z) * Mathf.Rad2Deg;
        }

        public static float LineOffsetX(BallLine line)
        {
            switch (line)
            {
                case BallLine.WideOutsideLeg: return -1.2f;
                case BallLine.OutsideLeg: return -0.45f;
                case BallLine.Stump: return 0f;
                case BallLine.OutsideOff: return 0.45f;
                case BallLine.WideOutsideOff: return 1.2f;
                default: return 0f;
            }
        }

        public static float LengthOffsetFromBatterStumps(BallLength length)
        {
            switch (length)
            {
                case BallLength.Yorker: return 0.3f;
                case BallLength.Full: return 3.0f;
                case BallLength.Good: return 6.5f;
                case BallLength.Short: return 9.5f;
                case BallLength.Bouncer: return 12.0f;
                default: return 6.5f;
            }
        }

        public static BallLine ClassifyLine(float x)
        {
            if (x <= -0.85f) return BallLine.WideOutsideLeg;
            if (x <= -0.225f) return BallLine.OutsideLeg;
            if (x < 0.225f) return BallLine.Stump;
            if (x < 0.85f) return BallLine.OutsideOff;
            return BallLine.WideOutsideOff;
        }

        public static BallLength ClassifyLength(float distanceFromBatterStumps)
        {
            if (distanceFromBatterStumps <= 1.5f) return BallLength.Yorker;
            if (distanceFromBatterStumps <= 4.75f) return BallLength.Full;
            if (distanceFromBatterStumps <= 8f) return BallLength.Good;
            if (distanceFromBatterStumps <= 10.75f) return BallLength.Short;
            return BallLength.Bouncer;
        }
    }
}
