using System.IO;
using UnityEditor;
using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Editor
{
    /// <summary>
    /// Generates every default data ScriptableObject asset the Phase 1 nets prototype needs.
    /// Run this instead of hand-creating assets in the Project window - it keeps every tuning
    /// value in version-controlled C# instead of fragile hand-authored .asset YAML.
    /// Menu: Cricket > Generate Default Data Assets.
    /// </summary>
    public static class CricketDataFactory
    {
        private const string DataRoot = "Assets/Data";

        [MenuItem("Cricket/Generate Default Data Assets")]
        public static void GenerateAll()
        {
            EnsureFolder(DataRoot);
            EnsureFolder($"{DataRoot}/Deliveries");
            EnsureFolder($"{DataRoot}/Shots");
            EnsureFolder($"{DataRoot}/Pitches");
            EnsureFolder($"{DataRoot}/Difficulties");
            EnsureFolder($"{DataRoot}/Players");
            EnsureFolder($"{DataRoot}/Players/Lineup");
            EnsureFolder($"{DataRoot}/Players/ChasingLineup");
            EnsureFolder($"{DataRoot}/Formats");

            CreateDeliveries();
            CreateShots();
            CreatePitches();
            CreateDifficulties();
            CreatePlayers();
            CreateMatchFormats();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Cricket default data assets generated under Assets/Data.");
        }

        private static void CreateDeliveries()
        {
            CreateDelivery(DeliveryType.Outswing, BowlingStyle.Pace, 1.0f, -0.6f, -0.2f, 0f, 0f, BallLength.Good, 0.35f,
                "Pace delivery that curves away from a right-handed batter through the air.");
            CreateDelivery(DeliveryType.Inswing, BowlingStyle.Pace, 1.0f, 0.6f, 0.2f, 0f, 0f, BallLength.Full, 0.35f,
                "Pace delivery that curves into a right-handed batter through the air.");
            CreateDelivery(DeliveryType.Bouncer, BowlingStyle.Pace, 1.05f, 0f, 0.1f, 0f, 0f, BallLength.Bouncer, 0.3f,
                "Short-pitched delivery that rears up toward the batter's chest/head.");
            CreateDelivery(DeliveryType.Yorker, BowlingStyle.Pace, 1.0f, 0.1f, 0f, 0f, 0f, BallLength.Yorker, 0.5f,
                "Full-length delivery aimed at the batter's feet/base of the stumps.");
            CreateDelivery(DeliveryType.SlowerBall, BowlingStyle.Pace, 0.75f, 0f, 0f, 0f, 0.6f, BallLength.Good, 0.4f,
                "Disguised change of pace, bowled with the same action as a normal delivery.");
            CreateDelivery(DeliveryType.OffCutter, BowlingStyle.Pace, 0.85f, 0f, 0.25f, 0f, 0.3f, BallLength.Good, 0.4f,
                "Cut delivery that grips and deviates off the surface.");
            CreateDelivery(DeliveryType.OffBreak, BowlingStyle.OffSpin, 0.55f, 0f, 0f, 0.5f, 0f, BallLength.Good, 0.3f,
                "Finger-spin delivery turning from off to leg for a right-handed batter.");
            CreateDelivery(DeliveryType.LegBreak, BowlingStyle.LegSpin, 0.55f, 0f, 0f, -0.5f, 0f, BallLength.Good, 0.35f,
                "Wrist-spin delivery turning from leg to off for a right-handed batter.");
            CreateDelivery(DeliveryType.Googly, BowlingStyle.LegSpin, 0.55f, 0f, 0f, 0.45f, 0f, BallLength.Good, 0.6f,
                "Leg-spinner's disguised delivery that turns the opposite way to a leg break.");
            CreateDelivery(DeliveryType.Doosra, BowlingStyle.OffSpin, 0.55f, 0f, 0f, -0.45f, 0f, BallLength.Good, 0.6f,
                "Off-spinner's disguised delivery that turns the opposite way to an off break.");
        }

        private static void CreateDelivery(
            DeliveryType type, BowlingStyle style, float paceFraction, float swingAmount, float seamDeviation,
            float spinDeviation, float paceChangeDeceit, BallLength defaultLength, float executionDifficulty, string description)
        {
            var asset = ScriptableObject.CreateInstance<DeliveryDefinition>();
            asset.deliveryType = type;
            asset.style = style;
            asset.paceFraction = paceFraction;
            asset.swingAmount = swingAmount;
            asset.seamDeviation = seamDeviation;
            asset.spinDeviation = spinDeviation;
            asset.paceChangeDeceit = paceChangeDeceit;
            asset.defaultLength = defaultLength;
            asset.executionDifficulty = executionDifficulty;
            asset.description = description;

            CreateOrReplaceAsset(asset, $"{DataRoot}/Deliveries/{type}.asset");
        }

        private static void CreateShots()
        {
            CreateShot(ShotType.Defence, new[] { Footwork.FrontFoot, Footwork.BackFoot }, 0f, 0.3f, 0f, 1.3f, 0.05f,
                new[] { BallLine.Stump }, new[] { BallLength.Good, BallLength.Full });
            CreateShot(ShotType.StraightDrive, new[] { Footwork.FrontFoot }, 0f, 1.0f, 0.1f, 1.0f, 0.2f,
                new[] { BallLine.Stump }, new[] { BallLength.Full, BallLength.Good });
            CreateShot(ShotType.CoverDrive, new[] { Footwork.FrontFoot }, 45f, 1.1f, 0.15f, 0.9f, 0.25f,
                new[] { BallLine.OutsideOff }, new[] { BallLength.Full, BallLength.Good });
            CreateShot(ShotType.OnDrive, new[] { Footwork.FrontFoot }, -30f, 1.0f, 0.1f, 0.95f, 0.2f,
                new[] { BallLine.OutsideLeg, BallLine.Stump }, new[] { BallLength.Full });
            CreateShot(ShotType.Pull, new[] { Footwork.BackFoot }, -100f, 1.3f, 0.2f, 0.85f, 0.35f,
                new[] { BallLine.Stump, BallLine.OutsideLeg }, new[] { BallLength.Short });
            CreateShot(ShotType.Hook, new[] { Footwork.BackFoot }, -130f, 1.2f, 0.3f, 0.7f, 0.5f,
                new[] { BallLine.Stump, BallLine.OutsideLeg, BallLine.OutsideOff }, new[] { BallLength.Bouncer });
            CreateShot(ShotType.Cut, new[] { Footwork.BackFoot }, 110f, 1.2f, 0.1f, 0.85f, 0.3f,
                new[] { BallLine.OutsideOff, BallLine.WideOutsideOff }, new[] { BallLength.Short });
            CreateShot(ShotType.Sweep, new[] { Footwork.FrontFoot }, -80f, 0.9f, 0.15f, 0.8f, 0.3f,
                new[] { BallLine.Stump, BallLine.OutsideLeg }, new[] { BallLength.Good, BallLength.Full });
            CreateShot(ShotType.ReverseSweep, new[] { Footwork.FrontFoot }, 80f, 0.8f, 0.15f, 0.6f, 0.45f,
                new[] { BallLine.Stump, BallLine.OutsideOff }, new[] { BallLength.Good, BallLength.Full });
            CreateShot(ShotType.Flick, new[] { Footwork.FrontFoot }, -60f, 0.9f, 0.1f, 0.9f, 0.2f,
                new[] { BallLine.Stump, BallLine.OutsideLeg }, new[] { BallLength.Full, BallLength.Good });
            CreateShot(ShotType.Glance, new[] { Footwork.BackFoot }, -160f, 0.5f, 0.05f, 1.0f, 0.15f,
                new[] { BallLine.OutsideLeg, BallLine.Stump }, new[] { BallLength.Good, BallLength.Short });
            CreateShot(ShotType.LateCut, new[] { Footwork.BackFoot }, 150f, 0.5f, 0.05f, 0.8f, 0.3f,
                new[] { BallLine.OutsideOff, BallLine.WideOutsideOff }, new[] { BallLength.Good, BallLength.Short });
            CreateShot(ShotType.Leave, new[] { Footwork.FrontFoot, Footwork.BackFoot }, 0f, 0f, 0f, 1.5f, 0f,
                new BallLine[0], new BallLength[0]);
            CreateShot(ShotType.Slog, new[] { Footwork.BackFoot, Footwork.AdvanceDownPitch }, -110f, 1.6f, 0.8f, 0.5f, 0.7f,
                new[] { BallLine.Stump, BallLine.OutsideOff, BallLine.OutsideLeg }, new[] { BallLength.Good, BallLength.Short, BallLength.Full });
            CreateShot(ShotType.Scoop, new[] { Footwork.FrontFoot }, 170f, 0.9f, 0.9f, 0.45f, 0.65f,
                new[] { BallLine.Stump }, new[] { BallLength.Yorker, BallLength.Full });
        }

        private static void CreateShot(
            ShotType type, Footwork[] footwork, float baseAngleDeg, float powerMultiplier, float elevationBias,
            float timingWindowScale, float riskFactor, BallLine[] idealLines, BallLength[] idealLengths)
        {
            var asset = ScriptableObject.CreateInstance<ShotDefinition>();
            asset.shotType = type;
            asset.allowedFootwork = footwork;
            asset.baseAngleDeg = baseAngleDeg;
            asset.powerMultiplier = powerMultiplier;
            asset.elevationBias = elevationBias;
            asset.timingWindowScale = timingWindowScale;
            asset.riskFactor = riskFactor;
            asset.idealLines = idealLines;
            asset.idealLengths = idealLengths;

            CreateOrReplaceAsset(asset, $"{DataRoot}/Shots/{type}.asset");
        }

        private static void CreatePitches()
        {
            CreatePitch(PitchType.Flat, 1.0f, 0.92f, 0.9f, 0.85f, 0.008f);
            CreatePitch(PitchType.Green, 1.15f, 0.85f, 0.7f, 1.4f, 0.006f);
            CreatePitch(PitchType.Dry, 0.9f, 0.8f, 1.3f, 0.9f, 0.015f);
            CreatePitch(PitchType.Dusty, 0.8f, 0.75f, 1.6f, 0.8f, 0.025f);
            CreatePitch(PitchType.Damp, 1.05f, 0.78f, 0.8f, 1.3f, 0.01f);
        }

        private static void CreatePitch(PitchType type, float bounce, float paceRetention, float spinAssist, float seamAssist, float wear)
        {
            var asset = ScriptableObject.CreateInstance<PitchDefinition>();
            asset.pitchType = type;
            asset.bounceMultiplier = bounce;
            asset.paceRetention = paceRetention;
            asset.spinAssistance = spinAssist;
            asset.seamAssistance = seamAssist;
            asset.wearRatePerOver = wear;

            CreateOrReplaceAsset(asset, $"{DataRoot}/Pitches/{type}.asset");
        }

        private static void CreateDifficulties()
        {
            CreateDifficulty("Easy", 1.5f, 0.3f, 1.6f, 0.08f, 0.8f);
            CreateDifficulty("Medium", 1.0f, 0.1f, 1.0f, 0.05f, 1.0f);
            CreateDifficulty("Hard", 0.75f, 0f, 0.6f, 0.04f, 1.2f);
            CreateDifficulty("Legend", 0.55f, 0f, 0.35f, 0.03f, 1.4f);
        }

        private static void CreateDifficulty(string name, float timingScale, float inputAssist, float aiError, float noBallChance, float meterSpeed)
        {
            var asset = ScriptableObject.CreateInstance<DifficultyDefinition>();
            asset.difficultyName = name;
            asset.timingWindowScale = timingScale;
            asset.inputAssistScale = inputAssist;
            asset.aiErrorScale = aiError;
            asset.noBallChance = noBallChance;
            asset.meterSpeedScale = meterSpeed;

            CreateOrReplaceAsset(asset, $"{DataRoot}/Difficulties/{name}.asset");
        }

        private static void CreatePlayers()
        {
            var batter = ScriptableObject.CreateInstance<PlayerDefinition>();
            batter.playerName = "Default Batter";
            batter.battingHand = BatsHand.Right;
            batter.bowlingStyle = BowlingStyle.Pace;
            batter.technique = 0.6f;
            batter.power = 0.55f;
            batter.timingConsistency = 0.6f;
            batter.bowlingAccuracy = 0.4f;
            batter.bowlingVariation = 0.3f;
            batter.basePaceKmh = 110f;
            batter.shotProficiencies = BuildDefaultProficiencies();
            CreateOrReplaceAsset(batter, $"{DataRoot}/Players/DefaultBatter.asset");

            var bowler = ScriptableObject.CreateInstance<PlayerDefinition>();
            bowler.playerName = "Default Bowler";
            bowler.battingHand = BatsHand.Right;
            bowler.bowlingStyle = BowlingStyle.Pace;
            bowler.technique = 0.3f;
            bowler.power = 0.3f;
            bowler.timingConsistency = 0.3f;
            bowler.bowlingAccuracy = 0.6f;
            bowler.bowlingVariation = 0.55f;
            bowler.basePaceKmh = 138f;
            bowler.shotProficiencies = BuildDefaultProficiencies();
            bowler.catching = 0.55f;
            bowler.throwingAccuracy = 0.65f;
            bowler.sprintSpeedMetersPerSecond = 7.8f;
            CreateOrReplaceAsset(bowler, $"{DataRoot}/Players/DefaultBowler.asset");

            var fielder = ScriptableObject.CreateInstance<PlayerDefinition>();
            fielder.playerName = "Default Fielder";
            fielder.catching = 0.6f;
            fielder.throwingAccuracy = 0.6f;
            fielder.sprintSpeedMetersPerSecond = 7.8f;
            fielder.shotProficiencies = BuildDefaultProficiencies();
            CreateOrReplaceAsset(fielder, $"{DataRoot}/Players/DefaultFielder.asset");

            var chasingBowler = ScriptableObject.CreateInstance<PlayerDefinition>();
            chasingBowler.playerName = "Chasing Side Bowler";
            chasingBowler.battingHand = BatsHand.Right;
            chasingBowler.bowlingStyle = BowlingStyle.OffSpin;
            chasingBowler.technique = 0.35f;
            chasingBowler.power = 0.35f;
            chasingBowler.timingConsistency = 0.35f;
            chasingBowler.bowlingAccuracy = 0.55f;
            chasingBowler.bowlingVariation = 0.6f;
            chasingBowler.basePaceKmh = 88f;
            chasingBowler.shotProficiencies = BuildDefaultProficiencies();
            chasingBowler.catching = 0.5f;
            chasingBowler.throwingAccuracy = 0.55f;
            chasingBowler.sprintSpeedMetersPerSecond = 7.4f;
            CreateOrReplaceAsset(chasingBowler, $"{DataRoot}/Players/ChasingSideBowler.asset");

            CreateBattingLineup($"{DataRoot}/Players/Lineup", "Opener 1", "Opener 2", "Number 3", "Number 4");
            CreateBattingLineup($"{DataRoot}/Players/ChasingLineup", "Chaser 1", "Chaser 2", "Chaser 3", "Chaser 4");
        }

        private static void CreateBattingLineup(string folder, params string[] names)
        {
            var sprintSpeeds = new[] { 7.6f, 7.3f, 7.0f, 6.8f };
            var techniques = new[] { 0.65f, 0.6f, 0.58f, 0.55f };
            var powers = new[] { 0.6f, 0.55f, 0.6f, 0.65f };

            for (int i = 0; i < names.Length; i++)
            {
                var batterAsset = ScriptableObject.CreateInstance<PlayerDefinition>();
                batterAsset.playerName = names[i];
                batterAsset.battingHand = BatsHand.Right;
                batterAsset.technique = techniques[i % techniques.Length];
                batterAsset.power = powers[i % powers.Length];
                batterAsset.timingConsistency = 0.6f;
                batterAsset.sprintSpeedMetersPerSecond = sprintSpeeds[i % sprintSpeeds.Length];
                batterAsset.catching = 0.5f;
                batterAsset.throwingAccuracy = 0.5f;
                batterAsset.shotProficiencies = BuildDefaultProficiencies();

                CreateOrReplaceAsset(batterAsset, $"{folder}/{names[i].Replace(" ", string.Empty)}.asset");
            }
        }

        private static void CreateMatchFormats()
        {
            CreateMatchFormat("T20", 20, 1);
            CreateMatchFormat("ODI", 50, 1);
            CreateMatchFormat("Test", 90, 2);
        }

        private static void CreateMatchFormat(string name, int oversPerInnings, int inningsPerSide)
        {
            var asset = ScriptableObject.CreateInstance<MatchFormatDefinition>();
            asset.formatName = name;
            asset.oversPerInnings = oversPerInnings;
            asset.inningsPerSide = inningsPerSide;

            CreateOrReplaceAsset(asset, $"{DataRoot}/Formats/{name}.asset");
        }

        private static ShotProficiency[] BuildDefaultProficiencies()
        {
            var values = (ShotType[])System.Enum.GetValues(typeof(ShotType));
            var result = new ShotProficiency[values.Length];
            for (int i = 0; i < values.Length; i++)
            {
                result[i] = new ShotProficiency { shotType = values[i], proficiency = 0.55f };
            }

            return result;
        }

        private static void CreateOrReplaceAsset(Object asset, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Object>(path);
            if (existing != null)
            {
                AssetDatabase.DeleteAsset(path);
            }

            AssetDatabase.CreateAsset(asset, path);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;

            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            string folderName = Path.GetFileName(path);

            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, folderName);
        }
    }
}
