using NUnit.Framework;
using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Tests
{
    public class ShotResolverTests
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

        private static PlayerDefinition CreateBatter(float technique = 0.8f, float power = 0.8f)
        {
            var batter = ScriptableObject.CreateInstance<PlayerDefinition>();
            batter.technique = technique;
            batter.power = power;
            batter.battingHand = BatsHand.Right;
            batter.shotProficiencies = new[]
            {
                new ShotProficiency { shotType = ShotType.StraightDrive, proficiency = 0.9f },
                new ShotProficiency { shotType = ShotType.Leave, proficiency = 0.9f },
            };
            return batter;
        }

        private static ShotDefinition CreateStraightDriveShot()
        {
            var shot = ScriptableObject.CreateInstance<ShotDefinition>();
            shot.shotType = ShotType.StraightDrive;
            shot.allowedFootwork = new[] { Footwork.FrontFoot };
            shot.baseAngleDeg = 0f;
            shot.powerMultiplier = 1f;
            shot.elevationBias = 0.1f;
            shot.timingWindowScale = 1f;
            shot.riskFactor = 0.2f;
            shot.idealLines = new[] { BallLine.Stump };
            shot.idealLengths = new[] { BallLength.Full, BallLength.Good };
            return shot;
        }

        private static ShotDefinition CreateLeaveShot()
        {
            var shot = ScriptableObject.CreateInstance<ShotDefinition>();
            shot.shotType = ShotType.Leave;
            shot.allowedFootwork = new[] { Footwork.FrontFoot, Footwork.BackFoot };
            shot.idealLines = new BallLine[0];
            shot.idealLengths = new BallLength[0];
            return shot;
        }

        private static DeliveryDefinition CreateEasyDelivery()
        {
            var delivery = ScriptableObject.CreateInstance<DeliveryDefinition>();
            delivery.executionDifficulty = 0.1f;
            return delivery;
        }

        [Test]
        public void WellTimedStraightDrive_OnGoodLineAndLength_IsMiddled()
        {
            var context = new ShotResolutionContext
            {
                Input = new ShotInput
                {
                    Footwork = Footwork.FrontFoot,
                    ShotType = ShotType.StraightDrive,
                    AimAngleDeg = 0f,
                    TimingErrorSeconds = 0f,
                },
                Shot = CreateStraightDriveShot(),
                Delivery = CreateEasyDelivery(),
                ActualLine = BallLine.Stump,
                ActualLength = BallLength.Full,
                Batter = CreateBatter(),
                Difficulty = null,
                BattingHand = BatsHand.Right,
                BallSpeedAtContact = 25f,
            };

            var outcome = ShotResolver.Resolve(context, new FakeRandomSource(0.99f));

            Assert.AreEqual(ContactResult.Middled, outcome.Contact);
            Assert.IsFalse(outcome.IsWicket);
            Assert.Greater(outcome.ExitVelocity.magnitude, 0f);
        }

        [Test]
        public void MiddledStraightDrive_TravelsBackTowardTheBowler()
        {
            var context = new ShotResolutionContext
            {
                Input = new ShotInput
                {
                    Footwork = Footwork.FrontFoot,
                    ShotType = ShotType.StraightDrive,
                    AimAngleDeg = 0f,
                    TimingErrorSeconds = 0f,
                },
                Shot = CreateStraightDriveShot(),
                Delivery = CreateEasyDelivery(),
                ActualLine = BallLine.Stump,
                ActualLength = BallLength.Full,
                Batter = CreateBatter(),
                Difficulty = null,
                BattingHand = BatsHand.Right,
                BallSpeedAtContact = 25f,
            };

            var outcome = ShotResolver.Resolve(context, new FakeRandomSource(0.99f));

            Assert.Less(outcome.ExitVelocity.z, 0f, "A straight drive should travel back toward the bowler (-Z).");
        }

        [Test]
        public void VeryBadTiming_IsNotMiddled()
        {
            var context = new ShotResolutionContext
            {
                Input = new ShotInput
                {
                    Footwork = Footwork.FrontFoot,
                    ShotType = ShotType.StraightDrive,
                    AimAngleDeg = 0f,
                    TimingErrorSeconds = -5f,
                },
                Shot = CreateStraightDriveShot(),
                Delivery = CreateEasyDelivery(),
                ActualLine = BallLine.Stump,
                ActualLength = BallLength.Full,
                Batter = CreateBatter(),
                Difficulty = null,
                BattingHand = BatsHand.Right,
                BallSpeedAtContact = 25f,
            };

            var outcome = ShotResolver.Resolve(context, new FakeRandomSource(0.1f));

            Assert.AreNotEqual(ContactResult.Middled, outcome.Contact);
        }

        [Test]
        public void Leave_OnStraightDelivery_CanBeBowled()
        {
            var context = new ShotResolutionContext
            {
                Input = new ShotInput
                {
                    Footwork = Footwork.FrontFoot,
                    ShotType = ShotType.Leave,
                    AimAngleDeg = 0f,
                    TimingErrorSeconds = 0f,
                },
                Shot = CreateLeaveShot(),
                Delivery = CreateEasyDelivery(),
                ActualLine = BallLine.Stump,
                ActualLength = BallLength.Good,
                Batter = CreateBatter(),
                Difficulty = null,
                BattingHand = BatsHand.Right,
                BallSpeedAtContact = 25f,
            };

            var outcome = ShotResolver.Resolve(context, new FakeRandomSource(0.1f));

            Assert.AreEqual(ContactResult.Bowled, outcome.Contact);
            Assert.IsTrue(outcome.IsWicket);
            Assert.AreEqual(DismissalType.Bowled, outcome.Dismissal);
        }

        [Test]
        public void Leave_OnStraightDelivery_IsSafeWhenRollIsHigh()
        {
            var context = new ShotResolutionContext
            {
                Input = new ShotInput
                {
                    Footwork = Footwork.FrontFoot,
                    ShotType = ShotType.Leave,
                    AimAngleDeg = 0f,
                    TimingErrorSeconds = 0f,
                },
                Shot = CreateLeaveShot(),
                Delivery = CreateEasyDelivery(),
                ActualLine = BallLine.Stump,
                ActualLength = BallLength.Good,
                Batter = CreateBatter(),
                Difficulty = null,
                BattingHand = BatsHand.Right,
                BallSpeedAtContact = 25f,
            };

            var outcome = ShotResolver.Resolve(context, new FakeRandomSource(0.9f));

            Assert.AreEqual(ContactResult.Leave, outcome.Contact);
            Assert.IsFalse(outcome.IsWicket);
        }

        [Test]
        public void SameInputsAndRandomSequence_ProduceIdenticalOutcome()
        {
            var context = new ShotResolutionContext
            {
                Input = new ShotInput
                {
                    Footwork = Footwork.FrontFoot,
                    ShotType = ShotType.StraightDrive,
                    AimAngleDeg = 0f,
                    TimingErrorSeconds = 0f,
                },
                Shot = CreateStraightDriveShot(),
                Delivery = CreateEasyDelivery(),
                ActualLine = BallLine.Stump,
                ActualLength = BallLength.Full,
                Batter = CreateBatter(),
                Difficulty = null,
                BattingHand = BatsHand.Right,
                BallSpeedAtContact = 25f,
            };

            var outcomeA = ShotResolver.Resolve(context, new FakeRandomSource(0.5f, 0.2f, 0.8f));
            var outcomeB = ShotResolver.Resolve(context, new FakeRandomSource(0.5f, 0.2f, 0.8f));

            Assert.AreEqual(outcomeA.Contact, outcomeB.Contact);
            Assert.AreEqual(outcomeA.ExitVelocity, outcomeB.ExitVelocity);
        }
    }
}
