using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Core.Fielding
{
    /// <summary>
    /// Fixed, non-editable default field placement for Phase 2. Nine roving fielders at classic
    /// positions plus a wicketkeeper. Editable per-match field placement (the full spec's
    /// "editable fields") is later work; this gives the 2-over match something real to field with.
    /// </summary>
    public static class StandardFieldLayout
    {
        private readonly struct Slot
        {
            public readonly float AngleDeg;
            public readonly float RadiusFraction;

            public Slot(float angleDeg, float radiusFraction)
            {
                AngleDeg = angleDeg;
                RadiusFraction = radiusFraction;
            }
        }

        private static readonly Slot[] NineFielderSlots =
        {
            new Slot(140f, 0.04f),  // Slip
            new Slot(95f, 0.35f),   // Point
            new Slot(60f, 0.55f),   // Cover
            new Slot(20f, 0.6f),    // Mid-off
            new Slot(-20f, 0.6f),   // Mid-on
            new Slot(-60f, 0.55f),  // Mid-wicket
            new Slot(-95f, 0.35f),  // Square leg
            new Slot(-150f, 0.9f),  // Fine leg
            new Slot(150f, 0.9f),   // Third man
        };

        public static Vector3 WicketkeeperPosition()
        {
            return new Vector3(0f, 0f, PitchGeometry.PitchLength + 1.5f);
        }

        public static Vector3[] GetOutfieldPositions()
        {
            var positions = new Vector3[NineFielderSlots.Length];
            for (int i = 0; i < NineFielderSlots.Length; i++)
            {
                Slot slot = NineFielderSlots[i];
                Vector3 direction = PitchGeometry.DirectionFromAngleDeg(slot.AngleDeg);
                positions[i] = PitchGeometry.PitchCenter + direction * (PitchGeometry.BoundaryRadius * slot.RadiusFraction);
            }

            return positions;
        }
    }
}
