using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Core.Batting
{
    public static class TimingEvaluator
    {
        public const float BasePerfectWindowSeconds = 0.05f;
        public const float BaseGoodWindowSeconds = 0.15f;

        public static TimingResult Evaluate(float timingErrorSeconds, float shotTimingWindowScale, float difficultyTimingWindowScale)
        {
            float combinedScale = Mathf.Max(0.05f, shotTimingWindowScale * difficultyTimingWindowScale);
            float perfectWindow = BasePerfectWindowSeconds * combinedScale;
            float goodWindow = BaseGoodWindowSeconds * combinedScale;
            float absError = Mathf.Abs(timingErrorSeconds);

            if (absError <= perfectWindow)
            {
                return TimingResult.Perfect;
            }

            if (absError <= goodWindow)
            {
                return timingErrorSeconds < 0f ? TimingResult.Early : TimingResult.Late;
            }

            return timingErrorSeconds < 0f ? TimingResult.TooEarly : TimingResult.TooLate;
        }

        public static float QualityFromResult(TimingResult result)
        {
            switch (result)
            {
                case TimingResult.Perfect:
                    return 1f;
                case TimingResult.Early:
                case TimingResult.Late:
                    return 0.6f;
                default:
                    return 0.15f;
            }
        }
    }
}
