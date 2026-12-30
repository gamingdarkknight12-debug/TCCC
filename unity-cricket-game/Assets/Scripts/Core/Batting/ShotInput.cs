using System;
using Cricket.Core.Data;

namespace Cricket.Core.Batting
{
    [Serializable]
    public struct ShotInput
    {
        public Footwork Footwork;
        public ShotType ShotType;

        /// <summary>Player's live 360-degree aim, same angle convention as ShotDefinition.baseAngleDeg.</summary>
        public float AimAngleDeg;

        /// <summary>Seconds between the ball's ideal contact moment and when the player committed to the shot. Negative = early, positive = late.</summary>
        public float TimingErrorSeconds;
    }
}
