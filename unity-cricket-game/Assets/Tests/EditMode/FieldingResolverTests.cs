using NUnit.Framework;
using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Data;
using Cricket.Core.Fielding;

namespace Cricket.Tests
{
    public class FieldingResolverTests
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

        private static PlayerDefinition CreateFielder(float catching = 0.6f)
        {
            var fielder = ScriptableObject.CreateInstance<PlayerDefinition>();
            fielder.catching = catching;
            fielder.throwingAccuracy = 0.6f;
            return fielder;
        }

        [Test]
        public void FielderRightAtContactPoint_CatchesAGentleShot()
        {
            var origin = new Vector3(0f, 0.8f, 0f);
            var exitVelocity = new Vector3(0f, 0.5f, 8f);
            var fielder = CreateFielder();

            var outcome = FieldingResolver.Resolve(
                origin, exitVelocity,
                new[] { origin },
                new[] { fielder },
                new FakeRandomSource(0f));

            Assert.IsTrue(outcome.WasCaught);
            Assert.AreSame(fielder, outcome.InterceptingFielder);
        }

        [Test]
        public void PowerfulShot_WithNoFieldersNearby_ReachesTheBoundary()
        {
            var origin = new Vector3(0f, 0.8f, PitchGeometry.PitchCenter.z);
            var exitVelocity = new Vector3(0f, 6f, 42f);

            var outcome = FieldingResolver.Resolve(
                origin, exitVelocity,
                new Vector3[0],
                new PlayerDefinition[0],
                new FakeRandomSource(0.99f));

            Assert.IsTrue(outcome.IsBoundary);
            Assert.That(outcome.BoundaryRuns, Is.EqualTo(4).Or.EqualTo(6));
        }

        [Test]
        public void GroundedShot_TowardADistantFielder_IsEventuallyFielded()
        {
            var origin = new Vector3(0f, 0.3f, 0f);
            var exitVelocity = new Vector3(0f, 0.2f, 12f);
            var fielder = CreateFielder();
            var fielderPosition = new Vector3(0f, 0f, 20f);

            var outcome = FieldingResolver.Resolve(
                origin, exitVelocity,
                new[] { fielderPosition },
                new[] { fielder },
                new FakeRandomSource(0.99f));

            Assert.IsFalse(outcome.WasCaught);
            Assert.Greater(outcome.TotalReturnTimeSeconds, 0f);
        }

        [Test]
        public void CaughtShot_NeverReachesTheBoundary()
        {
            var origin = new Vector3(0f, 0.8f, 0f);
            var exitVelocity = new Vector3(0f, 0.5f, 8f);
            var fielder = CreateFielder();

            var outcome = FieldingResolver.Resolve(
                origin, exitVelocity,
                new[] { origin },
                new[] { fielder },
                new FakeRandomSource(0f));

            Assert.IsTrue(outcome.WasCaught);
            Assert.IsFalse(outcome.IsBoundary);
        }
    }
}
