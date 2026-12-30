using System;
using Cricket.Core.Data;

namespace Cricket.Core.Bowling
{
    /// <summary>What the bowler (player or AI) committed to before release.</summary>
    [Serializable]
    public struct DeliveryPlan
    {
        public DeliveryDefinition Delivery;
        public BallLine AimLine;
        public BallLength AimLength;
        public bool RoundTheWicket;

        /// <summary>Where the power/accuracy meter was stopped, 0..1. ~0.6 is the sweet spot; near 1 risks a no-ball.</summary>
        public float MeterTiming;
    }
}
