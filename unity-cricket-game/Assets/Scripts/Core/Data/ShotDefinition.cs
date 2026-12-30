using UnityEngine;

namespace Cricket.Core.Data
{
    /// <summary>
    /// Angle convention: 0 = straight back past the bowler, +90 = square on the off side
    /// (for a right-handed batter), -90 = square on the leg side, +/-180 = straight behind
    /// the batter (fine). A left-handed batter's effective angle is mirrored at resolve time.
    /// </summary>
    [CreateAssetMenu(fileName = "NewShot", menuName = "Cricket/Shot Definition")]
    public class ShotDefinition : ScriptableObject
    {
        public ShotType shotType;
        public Footwork[] allowedFootwork = { Footwork.FrontFoot, Footwork.BackFoot };

        [Range(-180f, 180f)] public float baseAngleDeg;
        [Range(0f, 2f)] public float powerMultiplier = 1f;
        [Range(0f, 1f)] public float elevationBias;

        [Tooltip("Multiplies the width of the timing window. 1 = normal, <1 = tighter/harder.")]
        [Range(0.2f, 1.5f)] public float timingWindowScale = 1f;

        [Tooltip("Baseline risk of an edge/mishit even when timing is good. 0 = safe shot (defence), 1 = very risky (slog).")]
        [Range(0f, 1f)] public float riskFactor = 0.2f;

        public BallLine[] idealLines = { BallLine.Stump };
        public BallLength[] idealLengths = { BallLength.Good };

        public bool SupportsFootwork(Footwork footwork)
        {
            foreach (var allowed in allowedFootwork)
            {
                if (allowed == footwork)
                {
                    return true;
                }
            }

            return false;
        }

        public float LineLengthSuitability(BallLine line, BallLength length)
        {
            bool lineMatch = false;
            foreach (var idealLine in idealLines)
            {
                if (idealLine == line)
                {
                    lineMatch = true;
                    break;
                }
            }

            bool lengthMatch = false;
            foreach (var idealLength in idealLengths)
            {
                if (idealLength == length)
                {
                    lengthMatch = true;
                    break;
                }
            }

            if (lineMatch && lengthMatch) return 1f;
            if (lineMatch || lengthMatch) return 0.55f;
            return 0.2f;
        }
    }
}
