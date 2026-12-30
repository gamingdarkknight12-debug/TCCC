using System;
using UnityEngine;

namespace Cricket.Core.Data
{
    [Serializable]
    public struct ShotProficiency
    {
        public ShotType shotType;
        [Range(0f, 1f)] public float proficiency;
    }

    [CreateAssetMenu(fileName = "NewPlayer", menuName = "Cricket/Player Definition")]
    public class PlayerDefinition : ScriptableObject
    {
        public string playerName = "Player";
        public string photoUrl = string.Empty;
        public BatsHand battingHand = BatsHand.Right;
        public BowlingStyle bowlingStyle = BowlingStyle.Pace;

        [Header("Batting")]
        [Range(0f, 1f)] public float technique = 0.5f;
        [Range(0f, 1f)] public float power = 0.5f;
        [Range(0f, 1f)] public float timingConsistency = 0.5f;
        public ShotProficiency[] shotProficiencies = Array.Empty<ShotProficiency>();

        [Header("Bowling")]
        [Range(0f, 1f)] public float bowlingAccuracy = 0.5f;
        [Range(0f, 1f)] public float bowlingVariation = 0.5f;
        [Range(70f, 160f)] public float basePaceKmh = 130f;

        [Header("Fielding & running")]
        [Range(0f, 1f)] public float catching = 0.5f;
        [Range(0f, 1f)] public float throwingAccuracy = 0.5f;
        [Range(5f, 9.5f)] public float sprintSpeedMetersPerSecond = 7.5f;

        public float GetShotProficiency(ShotType shotType)
        {
            foreach (var entry in shotProficiencies)
            {
                if (entry.shotType == shotType)
                {
                    return entry.proficiency;
                }
            }

            return 0.5f;
        }
    }
}
