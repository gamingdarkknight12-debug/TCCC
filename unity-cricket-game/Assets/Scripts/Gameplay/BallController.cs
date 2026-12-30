using System.Collections.Generic;
using UnityEngine;
using Cricket.Core.BallPhysics;

namespace Cricket.Gameplay
{
    /// <summary>Drives a BallTrajectorySimulator and mirrors its state onto this GameObject's transform.</summary>
    public class BallController : MonoBehaviour
    {
        private const int MaxRecordedSamples = 600;

        public BallTrajectorySimulator Simulator { get; private set; } = new BallTrajectorySimulator();
        public bool IsActive { get; private set; }
        public bool HasBounced => Simulator.HasBounced;

        /// <summary>Positions recorded since the last BeginDelivery/BeginPostShotFlight, for Phase 4's replay system.</summary>
        public IReadOnlyList<Vector3> RecordedPath => _recordedPath;

        private readonly List<Vector3> _recordedPath = new List<Vector3>(MaxRecordedSamples);
        private BallPhysicsConfig _config = BallPhysicsConfig.Default;

        public void BeginDelivery(DeliveryParameters physics)
        {
            Simulator.Initialize(physics, _config, PitchGroundY());
            transform.position = Simulator.Position;
            IsActive = true;
            BeginRecording();
        }

        public void BeginPostShotFlight(Vector3 origin, Vector3 exitVelocity)
        {
            var physics = new DeliveryParameters
            {
                ReleasePosition = origin,
                ReleaseVelocity = exitVelocity,
                SwingAccel = 0f,
                SeamKick = 0f,
                SpinKick = 0f,
                BounceRestitution = 0.35f,
                PaceRetention = 0.6f,
            };

            Simulator.Initialize(physics, _config, PitchGroundY());
            transform.position = Simulator.Position;
            IsActive = true;
            // Deliberately not clearing the recording here - a shot's post-contact flight is
            // appended to the same delivery's path so a replay shows ball-to-bat-to-outfield.
        }

        public void Tick(float deltaTime)
        {
            if (!IsActive) return;

            Simulator.Step(deltaTime);
            transform.position = Simulator.Position;
            RecordSample();
        }

        public void Stop()
        {
            IsActive = false;
        }

        private void BeginRecording()
        {
            _recordedPath.Clear();
            RecordSample();
        }

        private void RecordSample()
        {
            if (_recordedPath.Count >= MaxRecordedSamples) return;
            _recordedPath.Add(Simulator.Position);
        }

        private static float PitchGroundY()
        {
            return Cricket.Core.Data.PitchGeometry.GroundY;
        }
    }
}
