using TMPro;
using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Bowling;
using Cricket.Core.Data;

namespace Cricket.Gameplay
{
    public class ResultDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text timingText;
        [SerializeField] private TMP_Text outcomeText;
        [SerializeField] private TMP_Text distanceText;

        public void ShowDelivery(DeliveryEvaluationResult evaluation)
        {
            if (outcomeText != null)
            {
                outcomeText.text = evaluation.IsNoBall ? "NO BALL" : string.Empty;
            }

            if (distanceText != null)
            {
                distanceText.text = string.Empty;
            }
        }

        public void ShowShotOutcome(ShotOutcome outcome)
        {
            if (timingText != null)
            {
                timingText.text = outcome.Timing.ToString();
            }

            if (outcomeText != null)
            {
                outcomeText.text = outcome.IsWicket ? $"{outcome.Dismissal}!" : outcome.Contact.ToString();
            }
        }

        public void ShowShotDistance(float distanceMeters)
        {
            if (distanceText != null)
            {
                distanceText.text = $"{distanceMeters:0.0} m";
            }
        }

        public void ShowRuns(int runs)
        {
            if (outcomeText != null)
            {
                outcomeText.text = runs == 0 ? "Dot ball" : $"{runs} run{(runs == 1 ? string.Empty : "s")}";
            }
        }

        public void ShowDismissal(DismissalType dismissal)
        {
            if (outcomeText != null)
            {
                outcomeText.text = $"{dismissal}!";
            }
        }
    }
}
