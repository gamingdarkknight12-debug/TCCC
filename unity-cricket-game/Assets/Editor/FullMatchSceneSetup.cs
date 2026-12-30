using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Cricket.Core.Data;
using Cricket.Gameplay;

namespace Cricket.Editor
{
    /// <summary>
    /// Builds the Phase 3 full match scene: two teams, a chosen match format, and an AI opponent
    /// for whichever side isn't human (toggle humanControlsTeamA/B on the MatchController after
    /// setup). Run Cricket > Generate Default Data Assets first.
    /// Menu: Cricket > Setup Full Match Scene.
    /// </summary>
    public static class FullMatchSceneSetup
    {
        private const string InputActionsPath = "Assets/Input/CricketControls.inputactions";
        private const string ScenePath = "Assets/Scenes/FullMatch.unity";
        private static readonly string[] TeamALineup = { "Opener1", "Opener2", "Number3", "Number4" };
        private static readonly string[] TeamBLineup = { "Chaser1", "Chaser2", "Chaser3", "Chaser4" };

        [MenuItem("Cricket/Setup Full Match Scene")]
        public static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            BuildLighting();
            BuildOutfield();
            BuildPitchStrip();
            BuildStumps(0f);
            BuildStumps(PitchGeometry.PitchLength);
            GameObject bowlerObject = InstantiateCharacter("Bowler", "Bowler", new Vector3(-0.6f, 0f, PitchGeometry.BowlerReleaseZ - 1f));
            GameObject strikerObject = InstantiateCharacter("Striker", "Striker", new Vector3(0f, 0f, PitchGeometry.PitchLength - 1.2f));
            InstantiateCharacter("NonStriker", "NonStriker", new Vector3(0.3f, 0f, 0.8f));
            BuildFielderCapsules();

            GameObject ballObject = BuildBall();
            var ballController = ballObject.AddComponent<BallController>();

            GameObject pitchMarkerObject = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pitchMarkerObject.name = "PitchMarker";
            pitchMarkerObject.transform.localScale = new Vector3(0.3f, 0.01f, 0.3f);
            Object.DestroyImmediate(pitchMarkerObject.GetComponent<Collider>());
            SetColor(pitchMarkerObject, Color.yellow);
            var pitchMarker = pitchMarkerObject.AddComponent<PitchMarker>();

            new GameObject("FrameRateManager").AddComponent<FrameRateManager>();

            GameObject cameraRigObject = new GameObject("CameraRig");
            cameraRigObject.AddComponent<Camera>();
            cameraRigObject.AddComponent<AudioListener>();
            var cameraRig = cameraRigObject.AddComponent<CameraRig>();

            GameObject bowlerEndView = new GameObject("BowlerEndView");
            bowlerEndView.transform.position = new Vector3(0f, 2.2f, PitchGeometry.BowlerReleaseZ - 2f);
            bowlerEndView.transform.LookAt(new Vector3(0f, 1f, PitchGeometry.PitchLength));

            GameObject canvasObject = new GameObject("ResultCanvas");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            TMP_Text scoreText = BuildText(canvasObject.transform, "ScoreText", new Vector2(0f, -10f));
            scoreText.fontSize = 36f;
            TMP_Text timingText = BuildText(canvasObject.transform, "TimingText", new Vector2(0f, -70f));
            TMP_Text outcomeText = BuildText(canvasObject.transform, "OutcomeText", new Vector2(0f, -120f));
            TMP_Text distanceText = BuildText(canvasObject.transform, "DistanceText", new Vector2(0f, -170f));

            GameObject resultDisplayObject = new GameObject("ResultDisplay");
            var resultDisplay = resultDisplayObject.AddComponent<ResultDisplay>();
            AssignPrivateField(resultDisplay, "timingText", timingText);
            AssignPrivateField(resultDisplay, "outcomeText", outcomeText);
            AssignPrivateField(resultDisplay, "distanceText", distanceText);

            GameObject scoreboardObject = new GameObject("Scoreboard");
            var scoreboard = scoreboardObject.AddComponent<ScoreboardDisplay>();
            AssignPrivateField(scoreboard, "scoreText", scoreText);

            GameObject controllersObject = new GameObject("MatchController");
            var battingController = controllersObject.AddComponent<BattingController>();
            var bowlingController = controllersObject.AddComponent<BowlingController>();
            var matchController = controllersObject.AddComponent<MatchController>();

            AssignPrivateField(pitchMarker, "bowling", bowlingController);
            AssignPrivateField(battingController, "ball", ballController);
            AssignPrivateField(cameraRig, "bowlerEndView", bowlerEndView.transform);
            AssignPrivateField(cameraRig, "ball", ballController);

            WireInputActions(battingController, bowlingController);

            var teamABowler = AssetDatabase.LoadAssetAtPath<PlayerDefinition>("Assets/Data/Players/DefaultBowler.asset");
            var teamBBowler = AssetDatabase.LoadAssetAtPath<PlayerDefinition>("Assets/Data/Players/ChasingSideBowler.asset");
            var fielder = AssetDatabase.LoadAssetAtPath<PlayerDefinition>("Assets/Data/Players/DefaultFielder.asset");
            var pitch = AssetDatabase.LoadAssetAtPath<PitchDefinition>("Assets/Data/Pitches/Flat.asset");
            var difficulty = AssetDatabase.LoadAssetAtPath<DifficultyDefinition>("Assets/Data/Difficulties/Medium.asset");
            var matchFormat = AssetDatabase.LoadAssetAtPath<MatchFormatDefinition>("Assets/Data/Formats/T20.asset");

            var teamABattingOrder = LoadLineup("Assets/Data/Players/Lineup", TeamALineup);
            var teamBBattingOrder = LoadLineup("Assets/Data/Players/ChasingLineup", TeamBLineup);

            if (teamABowler == null || teamBBowler == null || fielder == null || pitch == null || difficulty == null || matchFormat == null || teamABattingOrder[0] == null)
            {
                Debug.LogWarning("Default data assets not found under Assets/Data - run Cricket > Generate Default Data Assets first, then re-run this setup.");
            }

            AssignPrivateField(matchController, "ball", ballController);
            AssignPrivateField(matchController, "batting", battingController);
            AssignPrivateField(matchController, "bowling", bowlingController);
            AssignPrivateField(matchController, "resultDisplay", resultDisplay);
            AssignPrivateField(matchController, "scoreboard", scoreboard);
            AssignPrivateField(matchController, "cameraRig", cameraRig);
            AssignPrivateField(matchController, "bowlerVisual", bowlerObject.GetComponent<PlayerVisual>());
            AssignPrivateField(matchController, "strikerVisual", strikerObject.GetComponent<PlayerVisual>());

            AssignPrivateField(matchController, "teamAName", "Team A");
            AssignPrivateField(matchController, "teamABattingOrder", teamABattingOrder);
            AssignPrivateField(matchController, "teamABowler", teamABowler);
            AssignPrivateField(matchController, "humanControlsTeamA", true);

            AssignPrivateField(matchController, "teamBName", "Team B");
            AssignPrivateField(matchController, "teamBBattingOrder", teamBBattingOrder);
            AssignPrivateField(matchController, "teamBBowler", teamBBowler);
            AssignPrivateField(matchController, "humanControlsTeamB", false);

            AssignPrivateField(matchController, "defaultFielder", fielder);
            AssignPrivateField(matchController, "pitch", pitch);
            AssignPrivateField(matchController, "difficulty", difficulty);
            AssignPrivateField(matchController, "matchFormat", matchFormat);

            var shotGuids = AssetDatabase.FindAssets("t:ShotDefinition", new[] { "Assets/Data/Shots" });
            var shots = new ShotDefinition[shotGuids.Length];
            for (int i = 0; i < shotGuids.Length; i++)
            {
                shots[i] = AssetDatabase.LoadAssetAtPath<ShotDefinition>(AssetDatabase.GUIDToAssetPath(shotGuids[i]));
            }
            AssignPrivateField(matchController, "shotDefinitions", shots);

            var deliveryGuids = AssetDatabase.FindAssets("t:DeliveryDefinition", new[] { "Assets/Data/Deliveries" });
            var deliveries = new DeliveryDefinition[deliveryGuids.Length];
            for (int i = 0; i < deliveryGuids.Length; i++)
            {
                deliveries[i] = AssetDatabase.LoadAssetAtPath<DeliveryDefinition>(AssetDatabase.GUIDToAssetPath(deliveryGuids[i]));
            }
            AssignPrivateField(matchController, "deliveryDefinitions", deliveries);

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"Full match scene created at {ScenePath}. Press Play to test. Team A is human by default; flip humanControlsTeamA/humanControlsTeamB on the MatchController to change who you play as.");
        }

        private static PlayerDefinition[] LoadLineup(string folder, string[] names)
        {
            var result = new PlayerDefinition[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                result[i] = AssetDatabase.LoadAssetAtPath<PlayerDefinition>($"{folder}/{names[i]}.asset");
            }

            return result;
        }

        private static void BuildFielderCapsules()
        {
            Vector3[] outfield = Cricket.Core.Fielding.StandardFieldLayout.GetOutfieldPositions();
            for (int i = 0; i < outfield.Length; i++)
            {
                InstantiateCharacter("Fielder", $"Fielder_{i}", outfield[i]);
            }

            InstantiateCharacter("Wicketkeeper", "Wicketkeeper", Cricket.Core.Fielding.StandardFieldLayout.WicketkeeperPosition());
        }

        private static GameObject InstantiateCharacter(string role, string objectName, Vector3 position)
        {
            string prefabPath = $"Assets/Prefabs/CricketCharacter_{role}.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (prefab == null)
            {
                Debug.LogWarning($"Could not load {prefabPath} - run Cricket > Build Cricket Character Prefabs first. Falling back to a placeholder capsule for '{objectName}'.");
                BuildCapsule(objectName, position + Vector3.up, Color.gray);
                return GameObject.Find(objectName);
            }

            GameObject instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.name = objectName;
            instance.transform.position = position;
            return instance;
        }

        private static void WireInputActions(BattingController batting, BowlingController bowling)
        {
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputAsset == null)
            {
                Debug.LogError($"Could not load input actions asset at {InputActionsPath}.");
                return;
            }

            var allSubAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);

            InputActionReference FindRef(string mapName, string actionName)
            {
                foreach (var obj in allSubAssets)
                {
                    if (obj is InputActionReference actionRef
                        && actionRef.action != null
                        && actionRef.action.actionMap != null
                        && actionRef.action.actionMap.name == mapName
                        && actionRef.action.name == actionName)
                    {
                        return actionRef;
                    }
                }

                Debug.LogWarning($"Could not find input action '{mapName}/{actionName}' as a sub-asset of {InputActionsPath}.");
                return null;
            }

            AssignPrivateField(batting, "toggleFootworkAction", FindRef("Batting", "ToggleFootwork"));
            AssignPrivateField(batting, "aimAction", FindRef("Batting", "Aim"));
            AssignPrivateField(batting, "playShotAction", FindRef("Batting", "PlayShot"));

            var shotBindings = new[]
            {
                new BattingController.ShotTypeBinding { action = FindRef("Batting", "ShotDefence"), shotType = ShotType.Defence },
                new BattingController.ShotTypeBinding { action = FindRef("Batting", "ShotStraightDrive"), shotType = ShotType.StraightDrive },
                new BattingController.ShotTypeBinding { action = FindRef("Batting", "ShotCoverDrive"), shotType = ShotType.CoverDrive },
                new BattingController.ShotTypeBinding { action = FindRef("Batting", "ShotPull"), shotType = ShotType.Pull },
                new BattingController.ShotTypeBinding { action = FindRef("Batting", "ShotCut"), shotType = ShotType.Cut },
                new BattingController.ShotTypeBinding { action = FindRef("Batting", "ShotSweep"), shotType = ShotType.Sweep },
                new BattingController.ShotTypeBinding { action = FindRef("Batting", "ShotFlick"), shotType = ShotType.Flick },
                new BattingController.ShotTypeBinding { action = FindRef("Batting", "ShotSlog"), shotType = ShotType.Slog },
            };
            AssignPrivateField(batting, "shotTypeBindings", shotBindings);

            AssignPrivateField(bowling, "aimAction", FindRef("Bowling", "Aim"));
            AssignPrivateField(bowling, "toggleRoundTheWicketAction", FindRef("Bowling", "ToggleRoundTheWicket"));
            AssignPrivateField(bowling, "confirmDeliveryAction", FindRef("Bowling", "ConfirmDelivery"));

            DeliveryDefinition LoadDelivery(DeliveryType type) =>
                AssetDatabase.LoadAssetAtPath<DeliveryDefinition>($"Assets/Data/Deliveries/{type}.asset");

            var deliveryBindings = new[]
            {
                new BowlingController.DeliveryBinding { action = FindRef("Bowling", "DeliveryOutswing"), delivery = LoadDelivery(DeliveryType.Outswing) },
                new BowlingController.DeliveryBinding { action = FindRef("Bowling", "DeliveryInswing"), delivery = LoadDelivery(DeliveryType.Inswing) },
                new BowlingController.DeliveryBinding { action = FindRef("Bowling", "DeliveryBouncer"), delivery = LoadDelivery(DeliveryType.Bouncer) },
                new BowlingController.DeliveryBinding { action = FindRef("Bowling", "DeliveryYorker"), delivery = LoadDelivery(DeliveryType.Yorker) },
                new BowlingController.DeliveryBinding { action = FindRef("Bowling", "DeliverySlowerBall"), delivery = LoadDelivery(DeliveryType.SlowerBall) },
                new BowlingController.DeliveryBinding { action = FindRef("Bowling", "DeliveryOffCutter"), delivery = LoadDelivery(DeliveryType.OffCutter) },
            };
            AssignPrivateField(bowling, "deliveryBindings", deliveryBindings);
        }

        private static void BuildLighting()
        {
            var lightObject = new GameObject("Sun");
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.2f;
            lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
        }

        private static void BuildOutfield()
        {
            var outfield = GameObject.CreatePrimitive(PrimitiveType.Plane);
            outfield.name = "Outfield";
            outfield.transform.position = new Vector3(0f, 0f, PitchGeometry.PitchLength * 0.5f);
            outfield.transform.localScale = new Vector3(15f, 1f, 15f);
            SetColor(outfield, new Color(0.25f, 0.55f, 0.25f));
        }

        private static void BuildPitchStrip()
        {
            var pitchStrip = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pitchStrip.name = "PitchStrip";
            pitchStrip.transform.position = new Vector3(0f, 0.01f, PitchGeometry.PitchLength * 0.5f);
            pitchStrip.transform.localScale = new Vector3(3f, 0.02f, PitchGeometry.PitchLength + 2f);
            SetColor(pitchStrip, new Color(0.76f, 0.69f, 0.56f));
        }

        private static void BuildStumps(float z)
        {
            for (int i = -1; i <= 1; i++)
            {
                var stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stump.name = $"Stump_{z:0}_{i}";
                stump.transform.position = new Vector3(i * 0.1f, 0.35f, z);
                stump.transform.localScale = new Vector3(0.03f, 0.35f, 0.03f);
                SetColor(stump, new Color(0.9f, 0.85f, 0.7f));
            }
        }

        private static void BuildCapsule(string name, Vector3 position, Color color)
        {
            var capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = name;
            capsule.transform.position = position;
            SetColor(capsule, color);
        }

        private static GameObject BuildBall()
        {
            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            ball.transform.localScale = Vector3.one * 0.0714f;
            Object.DestroyImmediate(ball.GetComponent<Collider>());
            SetColor(ball, new Color(0.8f, 0.1f, 0.1f));
            return ball;
        }

        private static TMP_Text BuildText(Transform parent, string name, Vector2 anchoredPosition)
        {
            var textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);

            var rect = textObject.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(500f, 50f);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = anchoredPosition;

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 28f;
            text.color = Color.white;
            text.text = string.Empty;
            return text;
        }

        private static void SetColor(GameObject go, Color color)
        {
            var renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader == null) return;

            var material = new Material(shader) { color = color };
            renderer.sharedMaterial = material;
        }

        private static void AssignPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field == null)
            {
                Debug.LogError($"Field '{fieldName}' not found on {target.GetType().Name}.");
                return;
            }

            field.SetValue(target, value);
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
