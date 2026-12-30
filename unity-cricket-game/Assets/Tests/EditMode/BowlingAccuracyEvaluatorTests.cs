using NUnit.Framework;
using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Bowling;
using Cricket.Core.Data;

namespace Cricket.Tests
{
    public class BowlingAccuracyEvaluatorTests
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

        private static DeliveryDefinition CreateDelivery(BowlingStyle style = BowlingStyle.Pace)
        {
            var delivery = ScriptableObject.CreateInstance<DeliveryDefinition>();
            delivery.style = style;
            delivery.paceFraction = 1f;
            delivery.executionDifficulty = 0.2f;
            return delivery;
        }

        private static PlayerDefinition CreateBowler()
        {
            var bowler = ScriptableObject.CreateInstance<PlayerDefinition>();
            bowler.bowlingAccuracy = 0.7f;
            bowler.basePaceKmh = 130f;
            return bowler;
        }

        [Test]
        public void AimingWideOutsideOff_WithNoExecutionDeviation_StaysWide()
        {
            var plan = new DeliveryPlan
            {
                Delivery = CreateDelivery(),
                AimLine = BallLine.WideOutsideOff,
                AimLength = BallLength.Good,
                RoundTheWicket = false,
                MeterTiming = 0.6f,
            };

            // random always 0.5 -> (0.5*2-1) == 0 -> zero line/length deviation from the aim point.
            var result = BowlingAccuracyEvaluator.Evaluate(plan, CreateBowler(), null, null, BatsHand.Right, new FakeRandomSource(0.5f));

            Assert.AreEqual(BallLine.WideOutsideOff, result.ActualLine);
            Assert.IsTrue(result.IsWide);
        }

        [Test]
        public void AimingOnStumps_WithNoExecutionDeviation_IsNotWide()
        {
            var plan = new DeliveryPlan
            {
                Delivery = CreateDelivery(),
                AimLine = BallLine.Stump,
                AimLength = BallLength.Good,
                RoundTheWicket = false,
                MeterTiming = 0.6f,
            };

            var result = BowlingAccuracyEvaluator.Evaluate(plan, CreateBowler(), null, null, BatsHand.Right, new FakeRandomSource(0.5f));

            Assert.AreEqual(BallLine.Stump, result.ActualLine);
            Assert.IsFalse(result.IsWide);
        }

        [Test]
        public void MeterStoppedFarPastOverstep_CanProduceANoBall()
        {
            var plan = new DeliveryPlan
            {
                Delivery = CreateDelivery(),
                AimLine = BallLine.Stump,
                AimLength = BallLength.Good,
                RoundTheWicket = false,
                MeterTiming = 0.99f,
            };

            // random always 0 -> always below the no-ball chance threshold -> guaranteed no-ball.
            var result = BowlingAccuracyEvaluator.Evaluate(plan, CreateBowler(), null, null, BatsHand.Right, new FakeRandomSource(0f));

            Assert.IsTrue(result.IsNoBall);
        }
    }
}
