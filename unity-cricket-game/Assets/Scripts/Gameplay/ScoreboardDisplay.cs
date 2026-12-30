using TMPro;
using UnityEngine;

namespace Cricket.Gameplay
{
    public class ScoreboardDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text scoreText;

        public void UpdateScore(int runs, int wickets, int oversBowled, int ballsThisOver)
        {
            if (scoreText == null) return;
            scoreText.text = $"{runs}/{wickets}  ({oversBowled}.{ballsThisOver})";
        }

        public void ShowFinal(int runs, int wickets)
        {
            if (scoreText == null) return;
            scoreText.text = $"Final: {runs}/{wickets}";
        }
    }
}
