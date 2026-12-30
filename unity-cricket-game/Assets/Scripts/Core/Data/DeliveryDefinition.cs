using UnityEngine;

namespace Cricket.Core.Data
{
    [CreateAssetMenu(fileName = "NewDelivery", menuName = "Cricket/Delivery Definition")]
    public class DeliveryDefinition : ScriptableObject
    {
        public DeliveryType deliveryType;
        public BowlingStyle style = BowlingStyle.Pace;
        [TextArea] public string description;

        [Header("Pace / release")]
        [Tooltip("Release speed as a fraction of the bowler's base pace (1 = full pace).")]
        [Range(0.4f, 1.1f)] public float paceFraction = 1f;

        [Header("Pre-bounce movement (through the air)")]
        [Tooltip("Lateral curve while the ball is in the air. Positive = moves into a right-handed batter (in-swing); negative = away (out-swing).")]
        [Range(-1f, 1f)] public float swingAmount;

        [Header("Post-bounce deviation")]
        [Tooltip("Seam deviation off the pitch for pace deliveries. Positive/negative = direction, magnitude = how much.")]
        [Range(-1f, 1f)] public float seamDeviation;

        [Tooltip("Spin-induced deviation off the pitch for spin deliveries.")]
        [Range(-1f, 1f)] public float spinDeviation;

        [Tooltip("Extra dip/skid applied to slower balls and cutters.")]
        [Range(-1f, 1f)] public float paceChangeDeceit;

        [Header("Targeting bias")]
        [Tooltip("Default length this delivery is normally bowled to, before bowler aim is applied.")]
        public BallLength defaultLength = BallLength.Good;

        [Tooltip("How much harder this delivery is to execute accurately (0 = easy, 1 = very hard).")]
        [Range(0f, 1f)] public float executionDifficulty = 0.3f;
    }
}
