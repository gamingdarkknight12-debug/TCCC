namespace Cricket.Core.Batting
{
    /// <summary>Injectable randomness so gameplay logic stays deterministic and unit-testable.</summary>
    public interface IRandomSource
    {
        /// <summary>Returns a value in [0, 1).</summary>
        float NextFloat01();
    }

    public sealed class SystemRandomSource : IRandomSource
    {
        private readonly System.Random _random;

        public SystemRandomSource(int? seed = null)
        {
            _random = seed.HasValue ? new System.Random(seed.Value) : new System.Random();
        }

        public float NextFloat01()
        {
            return (float)_random.NextDouble();
        }
    }
}
