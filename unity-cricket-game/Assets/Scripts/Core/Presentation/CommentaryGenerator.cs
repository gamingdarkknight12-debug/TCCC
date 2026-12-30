using Cricket.Core.Batting;
using Cricket.Core.Data;

namespace Cricket.Core.Presentation
{
    /// <summary>
    /// Procedural text commentary - template phrases picked per outcome, no audio/voice. Real
    /// spoken commentary needs either a licensed commentary engine or text-to-speech integration,
    /// neither of which is implemented; this is on-screen flavor text only.
    /// </summary>
    public static class CommentaryGenerator
    {
        private static readonly string[] DotBallLines =
        {
            "Dot ball. Good, tight bowling.",
            "No run there, well defended.",
            "Solid defence, nothing doing for the batter.",
        };

        private static readonly string[] RunsLines =
        {
            "Worked away for {0}.",
            "They'll take the {0}.",
            "Good running, {0} added to the total.",
        };

        private static readonly string[] FourLines =
        {
            "FOUR! Timed beautifully and raced to the fence.",
            "FOUR! That's through the gap and away.",
            "FOUR! Cracking shot, no chance for the fielder.",
        };

        private static readonly string[] SixLines =
        {
            "SIX! That's gone miles into the stands!",
            "SIX! Launched, and it's not coming back.",
            "SIX! Huge hit, the crowd loves that one.",
        };

        private static readonly string[] BowledLines =
        {
            "BOWLED him! The stumps are shattered.",
            "That's all stumps - clean bowled.",
        };

        private static readonly string[] LbwLines =
        {
            "LBW! That looked plumb in front.",
            "Given out LBW - that was hitting the stumps.",
        };

        private static readonly string[] CaughtLines =
        {
            "CAUGHT! Well taken by the fielder.",
            "That's out - safely pouched in the deep.",
        };

        private static readonly string[] RunOutLines =
        {
            "RUN OUT! A direct hit, and the batter's short of his ground.",
            "RUN OUT! That's a costly mix-up between the wickets.",
        };

        private static readonly string[] StumpedLines =
        {
            "STUMPED! Quick work by the keeper.",
            "STUMPED! Beaten in the flight and gone.",
        };

        public static string ForScoringShot(int runsScored, bool isBoundaryFour, bool isBoundarySix, IRandomSource random)
        {
            if (isBoundarySix) return Pick(SixLines, random);
            if (isBoundaryFour) return Pick(FourLines, random);
            if (runsScored <= 0) return Pick(DotBallLines, random);

            return string.Format(Pick(RunsLines, random), runsScored);
        }

        public static string ForDismissal(DismissalType dismissal, IRandomSource random)
        {
            switch (dismissal)
            {
                case DismissalType.Bowled: return Pick(BowledLines, random);
                case DismissalType.Lbw: return Pick(LbwLines, random);
                case DismissalType.Caught: return Pick(CaughtLines, random);
                case DismissalType.RunOut: return Pick(RunOutLines, random);
                case DismissalType.Stumped: return Pick(StumpedLines, random);
                default: return "OUT!";
            }
        }

        private static string Pick(string[] lines, IRandomSource random)
        {
            int index = UnityEngine.Mathf.Clamp(UnityEngine.Mathf.FloorToInt(random.NextFloat01() * lines.Length), 0, lines.Length - 1);
            return lines[index];
        }
    }
}
