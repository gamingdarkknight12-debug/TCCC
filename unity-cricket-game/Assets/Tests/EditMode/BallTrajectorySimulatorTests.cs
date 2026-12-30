using NUnit.Framework;
using UnityEngine;
using Cricket.Core.BallPhysics;

namespace Cricket.Tests
{
    public class BallTrajectorySimulatorTests
    {
        private const float Dt = 1f / 120f;

        private static BallPhysicsConfig NoDragConfig()
        {
            var config = BallPhysicsConfig.Default;
            config.DragCoefficient = 0f;
            return config;
        }

        [Test]
        public void StraightDelivery_WithNoSwing_StaysOnTheReleaseLine()
        {
            var delivery = new DeliveryParameters
            {
                ReleasePosition = new Vector3(0f, 2f, 0f),
                ReleaseVelocity = new Vector3(0f, 0f, 20f),
                SwingAccel = 0f,
                SeamKick = 0f,
                SpinKick = 0f,
                BounceRestitution = 0.5f,
                PaceRetention = 0.9f,
            };

            var simulator = new BallTrajectorySimulator();
            simulator.Initialize(delivery, NoDragConfig());

            for (int i = 0; i < 60 && !simulator.HasBounced; i++)
            {
                simulator.Step(Dt);
            }

            Assert.AreEqual(0f, simulator.Position.x, 0.0001f);
        }

        [Test]
        public void OutswingDelivery_CurvesAwayFromCenterBeforeBounce()
        {
            var delivery = new DeliveryParameters
            {
                ReleasePosition = new Vector3(0f, 2f, 0f),
                ReleaseVelocity = new Vector3(0f, 0f, 20f),
                SwingAccel = -3f,
                SeamKick = 0f,
                SpinKick = 0f,
                BounceRestitution = 0.5f,
                PaceRetention = 0.9f,
            };

            var simulator = new BallTrajectorySimulator();
            simulator.Initialize(delivery, NoDragConfig());

            for (int i = 0; i < 10; i++)
            {
                simulator.Step(Dt);
            }

            Assert.Less(simulator.Position.x, 0f);
        }

        [Test]
        public void Delivery_Bounces_WhenItCrossesGroundLevel()
        {
            var delivery = new DeliveryParameters
            {
                ReleasePosition = new Vector3(0f, 1f, 0f),
                ReleaseVelocity = new Vector3(0f, 0f, 10f),
                SwingAccel = 0f,
                SeamKick = 0f,
                SpinKick = 0f,
                BounceRestitution = 0.5f,
                PaceRetention = 1f,
            };

            var simulator = new BallTrajectorySimulator();
            simulator.Initialize(delivery, NoDragConfig());

            bool bounced = false;
            for (int i = 0; i < 200; i++)
            {
                simulator.Step(Dt);
                if (simulator.HasBounced)
                {
                    bounced = true;
                    break;
                }
            }

            Assert.IsTrue(bounced, "Ball never bounced within the simulated window.");
            Assert.Greater(simulator.Velocity.y, 0f, "Ball should be moving upward immediately after the bounce.");
        }

        [Test]
        public void SeamKick_DeflectsBallSidewaysAtBounce()
        {
            var delivery = new DeliveryParameters
            {
                ReleasePosition = new Vector3(0f, 1f, 0f),
                ReleaseVelocity = new Vector3(0f, 0f, 10f),
                SwingAccel = 0f,
                SeamKick = 2f,
                SpinKick = 0f,
                BounceRestitution = 0.5f,
                PaceRetention = 1f,
            };

            var simulator = new BallTrajectorySimulator();
            simulator.Initialize(delivery, NoDragConfig());

            for (int i = 0; i < 200 && !simulator.HasBounced; i++)
            {
                simulator.Step(Dt);
            }

            Assert.IsTrue(simulator.HasBounced);
            Assert.Greater(simulator.Velocity.x, 0f);
        }

        [Test]
        public void HasReachedPlane_IsTrueOnceBallPassesZ()
        {
            var delivery = new DeliveryParameters
            {
                ReleasePosition = new Vector3(0f, 2f, 0f),
                ReleaseVelocity = new Vector3(0f, 0f, 20f),
                SwingAccel = 0f,
                SeamKick = 0f,
                SpinKick = 0f,
                BounceRestitution = 0.5f,
                PaceRetention = 0.9f,
            };

            var simulator = new BallTrajectorySimulator();
            simulator.Initialize(delivery, NoDragConfig());

            Assert.IsFalse(simulator.HasReachedPlane(19f));

            for (int i = 0; i < 150; i++)
            {
                simulator.Step(Dt);
            }

            Assert.IsTrue(simulator.HasReachedPlane(19f));
        }

        [Test]
        public void IdenticalInputsAndSteps_ProduceIdenticalResults()
        {
            var delivery = new DeliveryParameters
            {
                ReleasePosition = new Vector3(0.3f, 2.1f, 0f),
                ReleaseVelocity = new Vector3(-1f, 1f, 22f),
                SwingAccel = -2f,
                SeamKick = 1.2f,
                SpinKick = 0f,
                BounceRestitution = 0.45f,
                PaceRetention = 0.88f,
            };

            var simulatorA = new BallTrajectorySimulator();
            var simulatorB = new BallTrajectorySimulator();
            simulatorA.Initialize(delivery, BallPhysicsConfig.Default);
            simulatorB.Initialize(delivery, BallPhysicsConfig.Default);

            for (int i = 0; i < 90; i++)
            {
                simulatorA.Step(Dt);
                simulatorB.Step(Dt);
            }

            Assert.AreEqual(simulatorA.Position, simulatorB.Position);
            Assert.AreEqual(simulatorA.Velocity, simulatorB.Velocity);
        }
    }
}
