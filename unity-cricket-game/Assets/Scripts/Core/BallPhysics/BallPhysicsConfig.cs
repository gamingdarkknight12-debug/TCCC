using System;
using UnityEngine;

namespace Cricket.Core.BallPhysics
{
    [Serializable]
    public struct BallPhysicsConfig
    {
        public float Gravity;
        public float DragCoefficient;
        public float BallRadius;

        public static BallPhysicsConfig Default => new BallPhysicsConfig
        {
            Gravity = 9.81f,
            DragCoefficient = 0.08f,
            BallRadius = 0.0357f,
        };
    }
}
