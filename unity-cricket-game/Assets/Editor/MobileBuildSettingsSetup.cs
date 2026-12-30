using UnityEditor;
using UnityEngine;

namespace Cricket.Editor
{
    /// <summary>
    /// Applies the handful of Player Settings this game actually needs for a mobile build
    /// (landscape orientation, locked rotation) using only the base PlayerSettings API, which is
    /// always present regardless of which platform build-support modules are installed. Deliberately
    /// does NOT touch per-platform settings (Android minSdk/targetSdk, iOS target OS version,
    /// bundle identifiers) - those live under PlayerSettings.Android/PlayerSettings.iOS, which this
    /// project can't verify are safe to call without knowing which build-support modules are
    /// installed here; set those by hand in Edit > Project Settings > Player (see README Phase 6).
    /// Menu: Cricket > Apply Recommended Mobile Player Settings.
    /// </summary>
    public static class MobileBuildSettingsSetup
    {
        [MenuItem("Cricket/Apply Recommended Mobile Player Settings")]
        public static void Apply()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            Debug.Log(
                "Applied landscape-locked orientation. Still to set by hand in Edit > Project Settings > Player " +
                "(platform-specific - see README Phase 6): Android minSdk/targetSdk, iOS target OS version, " +
                "bundle identifier, and texture compression format per platform.");
        }
    }
}
