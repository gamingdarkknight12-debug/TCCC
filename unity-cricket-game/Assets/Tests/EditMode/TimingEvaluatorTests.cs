using NUnit.Framework;
using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Tests
{
    public class TimingEvaluatorTests
    {
        [Test]
        public void ZeroError_IsPerfect()
        {
            Assert.AreEqual(TimingResult.Perfect, TimingEvaluator.Evaluate(0f, 1f, 1f));
        }

        [Test]
        public void SmallNegativeError_WithinPerfectWindow_IsPerfect()
        {
            float withinWindow = TimingEvaluator.BasePerfectWindowSeconds * 0.5f;
            Assert.AreEqual(TimingResult.Perfect, TimingEvaluator.Evaluate(-withinWindow, 1f, 1f));
        }

        [Test]
        public void ModerateNegativeError_IsEarly()
        {
            float error = -(TimingEvaluator.BasePerfectWindowSeconds + TimingEvaluator.BaseGoodWindowSeconds) * 0.5f;
            Assert.AreEqual(TimingResult.Early, TimingEvaluator.Evaluate(error, 1f, 1f));
        }

        [Test]
        public void ModeratePositiveError_IsLate()
        {
            float error = (TimingEvaluator.BasePerfectWindowSeconds + TimingEvaluator.BaseGoodWindowSeconds) * 0.5f;
            Assert.AreEqual(TimingResult.Late, TimingEvaluator.Evaluate(error, 1f, 1f));
        }

        [Test]
        public void LargeNegativeError_IsTooEarly()
        {
            float error = -(TimingEvaluator.BaseGoodWindowSeconds + 1f);
            Assert.AreEqual(TimingResult.TooEarly, TimingEvaluator.Evaluate(error, 1f, 1f));
        }

        [Test]
        public void LargePositiveError_IsTooLate()
        {
            float error = TimingEvaluator.BaseGoodWindowSeconds + 1f;
            Assert.AreEqual(TimingResult.TooLate, TimingEvaluator.Evaluate(error, 1f, 1f));
        }

        [Test]
        public void LargerWindowScale_MakesSameErrorMoreForgiving()
        {
            float error = TimingEvaluator.BaseGoodWindowSeconds * 1.2f;

            Assert.AreEqual(TimingResult.TooLate, TimingEvaluator.Evaluate(error, 1f, 1f));
            Assert.AreEqual(TimingResult.Late, TimingEvaluator.Evaluate(error, 1f, 2f));
        }

        [Test]
        public void PerfectQuality_IsHighestQuality()
        {
            float perfectQuality = TimingEvaluator.QualityFromResult(TimingResult.Perfect);
            float lateQuality = TimingEvaluator.QualityFromResult(TimingResult.Late);
            float tooLateQuality = TimingEvaluator.QualityFromResult(TimingResult.TooLate);

            Assert.Greater(perfectQuality, lateQuality);
            Assert.Greater(lateQuality, tooLateQuality);
        }
    }
}
