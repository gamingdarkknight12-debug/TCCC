using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Core.AI
{
    /// <summary>
    /// Produces a ShotInput exactly like a human player's BattingController would, computed from
    /// the actual line/length once it's known - it feeds the same ShotResolver pipeline, so AI and
    /// human shots are resolved identically. Difficulty controls shot selection and timing noise.
    /// </summary>
    public static class BattingAI
    {
        private const float TimingNoiseScale = 0.12f;

        public static ShotInput Decide(
            PlayerDefinition batter,
            DifficultyDefinition difficulty,
            BallLine actualLine,
            BallLength actualLength,
            ShotDefinition[] availableShots,
            IRandomSource random)
        {
            float errorScale = difficulty != null ? difficulty.aiErrorScale : 1f;

            ShotDefinition chosen = PickShot(availableShots, actualLine, actualLength, random, errorScale);
            Footwork footwork = (chosen != null && chosen.allowedFootwork.Length > 0) ? chosen.allowedFootwork[0] : Footwork.FrontFoot;

            float skillFactor = batter != null ? Mathf.Clamp01(1f - batter.timingConsistency) : 0.5f;
            float timingNoise = (random.NextFloat01() * 2f - 1f) * TimingNoiseScale * errorScale;
            float timingError = timingNoise * (0.5f + skillFactor);

            return new ShotInput
            {
                Footwork = footwork,
                ShotType = chosen != null ? chosen.shotType : ShotType.Defence,
                AimAngleDeg = chosen != null ? chosen.baseAngleDeg : 0f,
                TimingErrorSeconds = timingError,
            };
        }

        private static ShotDefinition PickShot(ShotDefinition[] shots, BallLine line, BallLength length, IRandomSource random, float errorScale)
        {
            if (shots == null || shots.Length == 0) return null;

            ShotDefinition best = null;
            float bestScore = -1f;
            foreach (var shot in shots)
            {
                if (shot == null) continue;
                float score = shot.LineLengthSuitability(line, length);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = shot;
                }
            }

            float randomness = Mathf.Clamp01(errorScale * 0.5f);
            if (random.NextFloat01() < randomness)
            {
                int index = Mathf.Clamp(Mathf.FloorToInt(random.NextFloat01() * shots.Length), 0, shots.Length - 1);
                return shots[index];
            }

            return best ?? shots[0];
        }
    }
}
