using System;
using Cricket.Core.Data;

namespace Cricket.Core.Batting
{
    [Serializable]
    public struct ShotResolutionContext
    {
        public ShotInput Input;
        public ShotDefinition Shot;
        public DeliveryDefinition Delivery;
        public BallLine ActualLine;
        public BallLength ActualLength;
        public PlayerDefinition Batter;
        public DifficultyDefinition Difficulty;
        public BatsHand BattingHand;

        /// <summary>Ball speed in m/s at the moment it reaches the bat.</summary>
        public float BallSpeedAtContact;
    }
}
