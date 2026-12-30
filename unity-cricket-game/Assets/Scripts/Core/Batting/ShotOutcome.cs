using System;
using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Core.Batting
{
    [Serializable]
    public struct ShotOutcome
    {
        public ContactResult Contact;
        public TimingResult Timing;
        public Vector3 ExitVelocity;
        public bool IsWicket;
        public DismissalType Dismissal;

        public static ShotOutcome Create(ContactResult contact, TimingResult timing, Vector3 exitVelocity, bool isWicket, DismissalType dismissal)
        {
            return new ShotOutcome
            {
                Contact = contact,
                Timing = timing,
                ExitVelocity = exitVelocity,
                IsWicket = isWicket,
                Dismissal = dismissal,
            };
        }
    }
}
