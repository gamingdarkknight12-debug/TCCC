using UnityEngine;

namespace Cricket.Gameplay.Career
{
    /// <summary>Loads the human player's CareerProfile on start and records each match's result into it.</summary>
    public class CareerController : MonoBehaviour
    {
        [SerializeField] private string profileName = "Player";

        public CareerProfile Profile { get; private set; }

        private void Awake()
        {
            Profile = CareerSaveSystem.Load(profileName);
        }

        public void RecordMatchResult(int runsScored, int wicketsTaken, bool won)
        {
            Profile.matchesPlayed++;
            if (won) Profile.matchesWon++;
            Profile.totalRunsScored += runsScored;
            Profile.totalWicketsTaken += wicketsTaken;
            Profile.highestInningsRuns = Mathf.Max(Profile.highestInningsRuns, runsScored);

            CareerSaveSystem.Save(Profile);
        }
    }
}
