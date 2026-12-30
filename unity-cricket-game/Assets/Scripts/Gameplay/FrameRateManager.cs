using UnityEngine;

namespace Cricket.Gameplay
{
    /// <summary>
    /// Caps the frame rate and disables vSync (which would otherwise override the cap) - mobile
    /// GPUs/batteries do much better capped at a sane target than running uncapped. Drop one of
    /// these into each scene's startup object. Doesn't touch quality level/texture settings -
    /// those are project-wide Player/Quality Settings, not something a MonoBehaviour should set
    /// per scene (see README Phase 6 for what to configure there instead).
    /// </summary>
    public class FrameRateManager : MonoBehaviour
    {
        [SerializeField] private int targetFrameRate = 60;

        private void Awake()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = targetFrameRate;
        }
    }
}
