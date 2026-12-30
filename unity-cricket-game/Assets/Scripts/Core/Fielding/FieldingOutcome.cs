using System;
using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Core.Fielding
{
    [Serializable]
    public struct FieldingOutcome
    {
        public bool WasCaught;
        public bool IsBoundary;
        public int BoundaryRuns;
        public Vector3 InterceptionPoint;

        /// <summary>Total seconds from the moment of contact until the ball is back in a fielder's hands at the stumps (or caught).</summary>
        public float TotalReturnTimeSeconds;

        public PlayerDefinition InterceptingFielder;
    }
}
