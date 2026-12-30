using System;
using UnityEngine;

namespace Cricket.Core.BallPhysics
{
    /// <summary>
    /// Fully resolved physical inputs for one delivery, already combining the bowler's chosen
    /// delivery type, their execution quality and the pitch. Produced by
    /// Cricket.Core.Bowling.BowlingAccuracyEvaluator; consumed by BallTrajectorySimulator.
    /// </summary>
    [Serializable]
    public struct DeliveryParameters
    {
        public Vector3 ReleasePosition;
        public Vector3 ReleaseVelocity;

        [Tooltip("Lateral acceleration (m/s^2) applied only before the bounce. Positive = toward +X.")]
        public float SwingAccel;

        [Tooltip("Lateral velocity kick (m/s) applied once at the moment of bounce, from seam movement.")]
        public float SeamKick;

        [Tooltip("Lateral velocity kick (m/s) applied once at the moment of bounce, from spin.")]
        public float SpinKick;

        [Tooltip("Fraction of vertical speed retained after the bounce (restitution). 1 = perfectly elastic.")]
        public float BounceRestitution;

        [Tooltip("Fraction of horizontal speed (X and Z) retained after the bounce.")]
        public float PaceRetention;
    }
}
