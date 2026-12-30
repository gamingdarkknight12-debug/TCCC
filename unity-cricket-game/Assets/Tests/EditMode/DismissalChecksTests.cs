using NUnit.Framework;
using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Data;
using Cricket.Core.Fielding;

namespace Cricket.Tests
{
    public class DismissalChecksTests
    {
        private sealed class FakeRandomSource : IRandomSource
        {
            private readonly float _value;

            public FakeRandomSource(float value)
            {
                _value = value;
            }

            public float NextFloat01() => _value;
        }

        [Test]
        public void StumpingIsImpossible_WithoutAdvancingDownThePitch()
        {
            var keeper = ScriptableObject.CreateInstance<PlayerDefinition>();
            keeper.catching = 0.9f;

            bool frontFoot = DismissalChecks.TryStumping(Footwork.FrontFoot, BowlingStyle.OffSpin, keeper, new FakeRandomSource(0f));
            bool backFoot = DismissalChecks.TryStumping(Footwork.BackFoot, BowlingStyle.OffSpin, keeper, new FakeRandomSource(0f));

            Assert.IsFalse(frontFoot);
            Assert.IsFalse(backFoot);
        }

        [Test]
        public void AdvancingDownThePitch_AgainstSpin_CanBeStumped()
        {
            var keeper = ScriptableObject.CreateInstance<PlayerDefinition>();
            keeper.catching = 0.9f;

            bool stumped = DismissalChecks.TryStumping(Footwork.AdvanceDownPitch, BowlingStyle.OffSpin, keeper, new FakeRandomSource(0f));

            Assert.IsTrue(stumped);
        }

        [Test]
        public void SpinIsEasierToStumpAgainstThanPace()
        {
            var keeper = ScriptableObject.CreateInstance<PlayerDefinition>();
            keeper.catching = 0.5f;

            // A roll between the pace base chance and the spin base chance should stump off spin but not pace.
            var random = new FakeRandomSource(0.2f);

            bool offSpin = DismissalChecks.TryStumping(Footwork.AdvanceDownPitch, BowlingStyle.OffSpin, keeper, random);
            bool pace = DismissalChecks.TryStumping(Footwork.AdvanceDownPitch, BowlingStyle.Pace, keeper, random);

            Assert.IsTrue(offSpin);
            Assert.IsFalse(pace);
        }
    }
}
