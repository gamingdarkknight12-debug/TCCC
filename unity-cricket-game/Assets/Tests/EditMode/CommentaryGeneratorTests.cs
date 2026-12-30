using NUnit.Framework;
using Cricket.Core.Batting;
using Cricket.Core.Data;
using Cricket.Core.Presentation;

namespace Cricket.Tests
{
    public class CommentaryGeneratorTests
    {
        private sealed class FakeRandomSource : IRandomSource
        {
            private readonly float _value;

            public FakeRandomSource(float value)
            {
                _value = value;
            }

            public float NextFloat01() => _value;
        }

        [Test]
        public void SixBeatsEverythingElse_EvenWithRunsAndFourFlagsSet()
        {
            string line = CommentaryGenerator.ForScoringShot(runsScored: 1, isBoundaryFour: true, isBoundarySix: true, random: new FakeRandomSource(0f));
            StringAssert.Contains("SIX", line);
        }

        [Test]
        public void FourIsReportedWhenNotASix()
        {
            string line = CommentaryGenerator.ForScoringShot(runsScored: 4, isBoundaryFour: true, isBoundarySix: false, random: new FakeRandomSource(0f));
            StringAssert.Contains("FOUR", line);
        }

        [Test]
        public void ZeroRunsAndNoBoundary_IsADotBallLine()
        {
            string line = CommentaryGenerator.ForScoringShot(runsScored: 0, isBoundaryFour: false, isBoundarySix: false, random: new FakeRandomSource(0f));
            StringAssert.Contains("Dot ball", line);
        }

        [Test]
        public void NonBoundaryRuns_AreInterpolatedIntoTheLine()
        {
            string line = CommentaryGenerator.ForScoringShot(runsScored: 2, isBoundaryFour: false, isBoundarySix: false, random: new FakeRandomSource(0f));
            StringAssert.Contains("2", line);
        }

        [Test]
        public void EveryDismissalTypeProducesANonEmptyLine()
        {
            var random = new FakeRandomSource(0.5f);

            Assert.IsNotEmpty(CommentaryGenerator.ForDismissal(DismissalType.Bowled, random));
            Assert.IsNotEmpty(CommentaryGenerator.ForDismissal(DismissalType.Lbw, random));
            Assert.IsNotEmpty(CommentaryGenerator.ForDismissal(DismissalType.Caught, random));
            Assert.IsNotEmpty(CommentaryGenerator.ForDismissal(DismissalType.RunOut, random));
            Assert.IsNotEmpty(CommentaryGenerator.ForDismissal(DismissalType.Stumped, random));
        }
    }
}
