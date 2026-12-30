using UnityEngine;

namespace Cricket.Core.Data
{
    [CreateAssetMenu(fileName = "NewPitch", menuName = "Cricket/Pitch Definition")]
    public class PitchDefinition : ScriptableObject
    {
        public PitchType pitchType;

        [Tooltip("1 = normal bounce. Higher on hard/flat pitches, lower on dry/dusty ones late on.")]
        [Range(0.5f, 1.5f)] public float bounceMultiplier = 1f;

        [Tooltip("How much of the ball's pace survives the bounce. 1 = no loss (flat/true), lower = pace comes on slower (dry/dusty/damp).")]
        [Range(0.5f, 1f)] public float paceRetention = 0.85f;

        [Tooltip("Multiplies spin-induced deviation off the surface.")]
        [Range(0.5f, 2f)] public float spinAssistance = 1f;

        [Tooltip("Multiplies seam/swing-induced deviation (green/damp pitches assist seamers more).")]
        [Range(0.5f, 2f)] public float seamAssistance = 1f;

        [Tooltip("Wear accumulated per over bowled from one end, 0-1 over a full innings; increases spinAssistance and decreases paceRetention as it rises.")]
        [Range(0f, 0.05f)] public float wearRatePerOver = 0.01f;
    }
}
