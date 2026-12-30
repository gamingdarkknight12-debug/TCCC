using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Core.Fielding
{
    /// <summary>Dismissal chances that depend on more than just bat-ball contact (ShotResolver already
    /// covers Bowled/Lbw/EdgeCaught) or outfield fielding (FieldingResolver already covers Caught/RunOut).</summary>
    public static class DismissalChecks
    {
        private const float PaceStumpingBaseChance = 0.15f;
        private const float SpinStumpingBaseChance = 0.45f;

        /// <summary>A batter who advances down the pitch and misses can be stumped by an alert keeper.</summary>
        public static bool TryStumping(Footwork footwork, BowlingStyle style, PlayerDefinition keeper, IRandomSource random)
        {
            if (footwork != Footwork.AdvanceDownPitch) return false;

            float baseChance = style == BowlingStyle.Pace ? PaceStumpingBaseChance : SpinStumpingBaseChance;
            float keeperSkill = keeper != null ? keeper.catching : 0.5f;
            float chance = Mathf.Clamp01(baseChance * Mathf.Lerp(0.6f, 1.3f, keeperSkill));

            return random.NextFloat01() < chance;
        }
    }
}
