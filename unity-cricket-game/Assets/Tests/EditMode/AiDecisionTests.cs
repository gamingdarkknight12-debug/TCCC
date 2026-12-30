using NUnit.Framework;
using UnityEngine;
using Cricket.Core.AI;
using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Tests
{
    public class AiDecisionTests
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

        private static DeliveryDefinition CreateDelivery(string name)
        {
            var delivery = ScriptableObject.CreateInstance<DeliveryDefinition>();
            delivery.name = name;
            return delivery;
        }

        private static ShotDefinition CreateShot(ShotType type, BallLine idealLine, BallLength idealLength)
        {
            var shot = ScriptableObject.CreateInstance<ShotDefinition>();
            shot.shotType = type;
            shot.idealLines = new[] { idealLine };
            shot.idealLengths = new[] { idealLength };
            shot.allowedFootwork = new[] { Footwork.FrontFoot };
            return shot;
        }

        private static DifficultyDefinition CreateDifficulty(float aiErrorScale)
        {
            var difficulty = ScriptableObject.CreateInstance<DifficultyDefinition>();
            difficulty.aiErrorScale = aiErrorScale;
            return difficulty;
        }

        [Test]
        public void BowlingAI_IsDeterministic_GivenTheSameRandomSequence()
        {
            var deliveries = new[] { CreateDelivery("A"), CreateDelivery("B"), CreateDelivery("C") };
            var difficulty = CreateDifficulty(1f);

            var planA = BowlingAI.Decide(deliveries, difficulty, new FakeRandomSource(0.1f, 0.2f, 0.3f, 0.4f));
            var planB = BowlingAI.Decide(deliveries, difficulty, new FakeRandomSource(0.1f, 0.2f, 0.3f, 0.4f));

            Assert.AreEqual(planA.Delivery, planB.Delivery);
            Assert.AreEqual(planA.AimLine, planB.AimLine);
            Assert.AreEqual(planA.AimLength, planB.AimLength);
            Assert.AreEqual(planA.MeterTiming, planB.MeterTiming);
        }

        [Test]
        public void BowlingAI_OnLegendDifficulty_StronglyPrefersTheFirstDelivery()
        {
            var deliveries = new[] { CreateDelivery("Best"), CreateDelivery("Other") };
            var legend = CreateDifficulty(0.35f);

            // First random roll (0.1) is well under the Legend bias threshold, so index 0 is picked.
            var plan = BowlingAI.Decide(deliveries, legend, new FakeRandomSource(0.1f));

            Assert.AreEqual(deliveries[0], plan.Delivery);
        }

        [Test]
        public void BattingAI_PicksTheShotWithBestLineLengthSuitability()
        {
            var shots = new[]
            {
                CreateShot(ShotType.Pull, BallLine.Stump, BallLength.Short),
                CreateShot(ShotType.StraightDrive, BallLine.Stump, BallLength.Good),
            };
            var batter = ScriptableObject.CreateInstance<PlayerDefinition>();
            batter.timingConsistency = 0.9f;
            var difficulty = CreateDifficulty(0.35f);

            // Low errorScale -> randomness chance is low; a roll of 0.9 stays above it, so the best-scoring shot wins.
            var input = BattingAI.Decide(batter, difficulty, BallLine.Stump, BallLength.Good, shots, new FakeRandomSource(0.9f));

            Assert.AreEqual(ShotType.StraightDrive, input.ShotType);
        }

        [Test]
        public void BattingAI_IsDeterministic_GivenTheSameRandomSequence()
        {
            var shots = new[] { CreateShot(ShotType.Defence, BallLine.Stump, BallLength.Good) };
            var batter = ScriptableObject.CreateInstance<PlayerDefinition>();
            var difficulty = CreateDifficulty(1f);

            var inputA = BattingAI.Decide(batter, difficulty, BallLine.Stump, BallLength.Good, shots, new FakeRandomSource(0.4f, 0.6f));
            var inputB = BattingAI.Decide(batter, difficulty, BallLine.Stump, BallLength.Good, shots, new FakeRandomSource(0.4f, 0.6f));

            Assert.AreEqual(inputA.ShotType, inputB.ShotType);
            Assert.AreEqual(inputA.TimingErrorSeconds, inputB.TimingErrorSeconds);
        }
    }
}
