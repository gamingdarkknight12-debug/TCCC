using UnityEngine;

namespace Cricket.Core.Data
{
    [CreateAssetMenu(fileName = "NewDifficulty", menuName = "Cricket/Difficulty Definition")]
    public class DifficultyDefinition : ScriptableObject
    {
        public string difficultyName = "Medium";

        [Tooltip("Multiplies the width of every timing window. >1 = more forgiving, <1 = stricter.")]
        [Range(0.4f, 2f)] public float timingWindowScale = 1f;

        [Tooltip("How much random execution error is added to the human player's bowling aim/power (does not affect AI honesty, only feel on manual input assists if used later).")]
        [Range(0f, 1f)] public float inputAssistScale = 0f;

        [Tooltip("Scales the AI's decision/execution error. 1 = plays like its raw skill stat, lower = plays better than its skill stat, higher = plays worse.")]
        [Range(0.3f, 2f)] public float aiErrorScale = 1f;

        [Tooltip("Base chance per delivery of a no-ball when the bowling power meter is stopped in the overstepping zone.")]
        [Range(0f, 0.3f)] public float noBallChance = 0.05f;

        [Tooltip("Speed multiplier for the bowling power/accuracy meter sweep.")]
        [Range(0.5f, 2f)] public float meterSpeedScale = 1f;
    }
}
