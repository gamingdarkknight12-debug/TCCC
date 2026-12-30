using TMPro;
using UnityEngine;

namespace Cricket.Gameplay.Presentation
{
    /// <summary>On-screen text-only commentary line (see CommentaryGenerator). No voice/audio.</summary>
    public class CommentaryDisplay : MonoBehaviour
    {
        [SerializeField] private TMP_Text commentaryText;

        public void ShowLine(string line)
        {
            if (commentaryText != null)
            {
                commentaryText.text = line;
            }
        }
    }
}
