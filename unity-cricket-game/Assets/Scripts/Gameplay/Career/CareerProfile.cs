using System;

namespace Cricket.Gameplay.Career
{
    /// <summary>
    /// Persistent stats for the human player across matches, scoped to "how did the human do
    /// overall" rather than per-individual-batter career stats (see README - a deliberate
    /// simplification, since this engine has one bowler/one lineup per team, not a modeled 11-a-side
    /// squad where only one player is human).
    /// </summary>
    [Serializable]
    public class CareerProfile
    {
        public string playerName = "Player";
        public int matchesPlayed;
        public int matchesWon;
        public int totalRunsScored;
        public int totalWicketsTaken;
        public int highestInningsRuns;
    }
}
