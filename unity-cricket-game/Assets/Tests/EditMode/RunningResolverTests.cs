using NUnit.Framework;
using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Data;
using Cricket.Core.Fielding;

namespace Cricket.Tests
{
    public class RunningResolverTests
    {
        private sealed class FakeRandomSource : IRandomSource
        {
            private readonly float[] _values;
            private int _index;

            public FakeRandomSource(params float[] values)
            {
                _values = values;
            }

            public float NextFloat01()
            {
                float value = _values[_index % _values.Length];
                _index++;
                return value;
            }
        }

        private static PlayerDefinition CreateBatter(float sprintSpeed)
        {
            var batter = ScriptableObject.CreateInstance<PlayerDefinition>();
            batter.sprintSpeedMetersPerSecond = sprintSpeed;
            return batter;
        }

        [Test]
        public void CaughtBall_AlwaysZeroRuns()
        {
            var fielding = new FieldingOutcome { WasCaught = true };
            var outcome = RunningResolver.Resolve(fielding, CreateBatter(7.5f), CreateBatter(7.5f), new FakeRandomSource(0.5f));

            Assert.AreEqual(0, outcome.RunsCompleted);
            Assert.IsFalse(outcome.IsRunOut);
        }

        [Test]
        public void BoundaryFour_GivesFourRunsWithNoRunningRisk()
        {
            var fielding = new FieldingOutcome { IsBoundary = true, BoundaryRuns = 4 };
            var outcome = RunningResolver.Resolve(fielding, CreateBatter(7.5f), CreateBatter(7.5f), new FakeRandomSource(0.5f));

            Assert.AreEqual(4, outcome.RunsCompleted);
            Assert.IsFalse(outcome.IsRunOut);
        }

        [Test]
        public void LongReturnTime_CapsAtThreeSafeRuns()
        {
            var fielding = new FieldingOutcome { TotalReturnTimeSeconds = 20f };
            var outcome = RunningResolver.Resolve(fielding, CreateBatter(7.5f), CreateBatter(7.5f), new FakeRandomSource(0.9f));

            Assert.AreEqual(3, outcome.RunsCompleted);
            Assert.IsFalse(outcome.IsRunOut);
        }

        [Test]
        public void ShortReturnTime_WithRiskyExtraRun_CanEndInARunOut()
        {
            var fielding = new FieldingOutcome { TotalReturnTimeSeconds = 1.0f };
            var outcome = RunningResolver.Resolve(fielding, CreateBatter(7.5f), CreateBatter(7.5f), new FakeRandomSource(0.1f, 0.1f));

            Assert.IsTrue(outcome.IsRunOut);
            Assert.AreEqual(RunOutBatter.Striker, outcome.BatterRunOut);
        }

        [Test]
        public void ShortReturnTime_WithRiskyExtraRunThatMakesIt_CompletesTheExtraRun()
        {
            var fielding = new FieldingOutcome { TotalReturnTimeSeconds = 1.0f };
            var outcome = RunningResolver.Resolve(fielding, CreateBatter(7.5f), CreateBatter(7.5f), new FakeRandomSource(0.1f, 0.9f));

            Assert.IsFalse(outcome.IsRunOut);
            Assert.AreEqual(1, outcome.RunsCompleted);
        }
    }
}
