using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Gameplay
{
    /// <summary>Purely visual: moves a marker object to show the bowler's current aim point on the pitch.</summary>
    public class PitchMarker : MonoBehaviour
    {
        [SerializeField] private BowlingController bowling;
        [SerializeField] private float heightAboveGround = 0.02f;

        private void Update()
        {
            if (bowling == null) return;

            float x = PitchGeometry.LineOffsetX(bowling.CurrentAimLine);
            float distanceFromBatterStumps = PitchGeometry.LengthOffsetFromBatterStumps(bowling.CurrentAimLength);
            float z = PitchGeometry.PitchLength - distanceFromBatterStumps;

            transform.position = new Vector3(x, PitchGeometry.GroundY + heightAboveGround, z);
        }
    }
}
