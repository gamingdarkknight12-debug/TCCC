using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Cricket.Core.Data;

namespace Cricket.Gameplay
{
    /// <summary>Quick Match setup screen: pick a format and who's human, then load the match scene.</summary>
    public class QuickMatchMenuController : MonoBehaviour
    {
        [SerializeField] private TMP_Dropdown formatDropdown;
        [SerializeField] private MatchFormatDefinition[] availableFormats = System.Array.Empty<MatchFormatDefinition>();
        [SerializeField] private TMP_Dropdown controlDropdown;
        [SerializeField] private string matchSceneName = "FullMatch";

        private void Start()
        {
            if (formatDropdown != null)
            {
                formatDropdown.ClearOptions();
                var options = new System.Collections.Generic.List<string>();
                foreach (var format in availableFormats)
                {
                    options.Add(format != null ? format.formatName : "Unknown");
                }
                formatDropdown.AddOptions(options);
            }

            if (controlDropdown != null)
            {
                controlDropdown.ClearOptions();
                controlDropdown.AddOptions(new System.Collections.Generic.List<string>
                {
                    "Play as Team A (bat first)",
                    "Play as Team B (chase)",
                    "Two players, one device (hotseat)",
                    "Watch AI vs AI",
                });
            }
        }

        public void StartMatch()
        {
            MatchFormatDefinition format = null;
            if (formatDropdown != null && availableFormats.Length > 0)
            {
                int index = Mathf.Clamp(formatDropdown.value, 0, availableFormats.Length - 1);
                format = availableFormats[index];
            }

            bool humanA = true;
            bool humanB = false;
            if (controlDropdown != null)
            {
                switch (controlDropdown.value)
                {
                    case 1: humanA = false; humanB = true; break;
                    case 2: humanA = true; humanB = true; break;
                    case 3: humanA = false; humanB = false; break;
                    default: humanA = true; humanB = false; break;
                }
            }

            MatchSetupOptions.Set(format, humanA, humanB);
            SceneManager.LoadScene(matchSceneName);
        }
    }
}
