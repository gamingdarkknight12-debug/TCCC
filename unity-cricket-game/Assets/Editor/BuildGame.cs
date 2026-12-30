using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Cricket.Editor
{
    /// <summary>
    /// One-click Windows Standalone build, starting from the Quick Match menu so players get a
    /// format/side picker rather than landing straight in a live match.
    /// </summary>
    public static class BuildGame
    {
        private const string OutputPath = "Builds/Windows/TCCC-Cricket.exe";

        [MenuItem("Cricket/Build Windows (Standalone)")]
        public static void BuildWindows()
        {
            string[] scenes =
            {
                "Assets/Scenes/QuickMatchMenu.unity",
                "Assets/Scenes/FullMatch.unity",
                "Assets/Scenes/TwoOverMatch.unity",
                "Assets/Scenes/NetsPrototype.unity",
            };

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            UnityEngine.Debug.Log($"Build {report.summary.result}: {report.summary.totalSize} bytes, " +
                $"{report.summary.totalErrors} errors, output at {OutputPath}");
        }
    }
}
