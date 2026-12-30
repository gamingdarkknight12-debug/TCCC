using System;
using Cricket.Core.BallPhysics;
using Cricket.Core.Data;

namespace Cricket.Core.Bowling
{
    [Serializable]
    public struct DeliveryEvaluationResult
    {
        public DeliveryParameters Physics;
        public BallLine ActualLine;
        public BallLength ActualLength;
        public bool IsNoBall;
        public bool IsWide;
        public float ReleaseSpeedMetersPerSecond;
    }
}
