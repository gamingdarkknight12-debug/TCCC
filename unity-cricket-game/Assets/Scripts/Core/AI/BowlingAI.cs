using UnityEngine;
using Cricket.Core.Batting;
using Cricket.Core.Bowling;
using Cricket.Core.Data;

namespace Cricket.Core.AI
{
    /// <summary>
    /// Produces a DeliveryPlan exactly like a human player's BowlingController would, just
    /// computed instead of read from input - it feeds the same BowlingAccuracyEvaluator pipeline,
    /// so AI and human deliveries are resolved identically. Difficulty controls how often it
    /// reaches for a testing line/length and how close to the ideal meter stop it lands.
    /// </summary>
    public static class BowlingAI
    {
        private static readonly BallLine[] LineChoices = { BallLine.Stump, BallLine.OutsideOff, BallLine.OutsideLeg };
        private static readonly BallLength[] LengthChoices = { BallLength.Good, BallLength.Full, BallLength.Short };

        private const float IdealMeterTiming = 0.6f;
        private const float MeterNoiseScale = 0.08f;

        public static DeliveryPlan Decide(DeliveryDefinition[] availableDeliveries, DifficultyDefinition difficulty, IRandomSource random)
        {
            float errorScale = difficulty != null ? difficulty.aiErrorScale : 1f;

            DeliveryDefinition delivery = PickWithSkill(availableDeliveries, random, errorScale);
            BallLine aimLine = LineChoices[PickIndexWithSkill(random, LineChoices.Length, errorScale)];
            BallLength aimLength = LengthChoices[PickIndexWithSkill(random, LengthChoices.Length, errorScale)];

            float meterNoise = (random.NextFloat01() * 2f - 1f) * MeterNoiseScale * errorScale;
            float meterTiming = Mathf.Clamp01(IdealMeterTiming + meterNoise);

            return new DeliveryPlan
            {
                Delivery = delivery,
                AimLine = aimLine,
                AimLength = aimLength,
                RoundTheWicket = false,
                MeterTiming = meterTiming,
            };
        }

        private static DeliveryDefinition PickWithSkill(DeliveryDefinition[] options, IRandomSource random, float errorScale)
        {
            if (options == null || options.Length == 0) return null;
            int index = PickIndexWithSkill(random, options.Length, errorScale);
            return options[index];
        }

        /// <summary>Index 0 is treated as "the best choice" (a testing line/length, or the first configured delivery).
        /// Low error scale (hard difficulty) strongly favours it; high error scale (easy) is closer to uniform random.</summary>
        private static int PickIndexWithSkill(IRandomSource random, int count, float errorScale)
        {
            float bias = Mathf.Clamp01(1f - errorScale * 0.5f);
            if (random.NextFloat01() < bias)
            {
                return 0;
            }

            return Mathf.Clamp(Mathf.FloorToInt(random.NextFloat01() * count), 0, count - 1);
        }
    }
}
