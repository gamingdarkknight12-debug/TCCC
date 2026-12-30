using Cricket.Core.Data;

namespace Cricket.Gameplay
{
    /// <summary>
    /// A plain static handoff between the QuickMatchMenu scene and the match scene it loads -
    /// simpler than Unity's scene-additive/DontDestroyOnLoad patterns for a one-shot choice of
    /// format and who's human, and good enough since this game only ever has one match in
    /// flight at a time.
    /// </summary>
    public static class MatchSetupOptions
    {
        public static bool HasPendingSelection { get; private set; }
        public static MatchFormatDefinition SelectedFormat { get; private set; }
        public static bool HumanControlsTeamA { get; private set; }
        public static bool HumanControlsTeamB { get; private set; }

        public static void Set(MatchFormatDefinition format, bool humanControlsTeamA, bool humanControlsTeamB)
        {
            SelectedFormat = format;
            HumanControlsTeamA = humanControlsTeamA;
            HumanControlsTeamB = humanControlsTeamB;
            HasPendingSelection = true;
        }

        public static void Clear()
        {
            HasPendingSelection = false;
            SelectedFormat = null;
        }
    }
}
