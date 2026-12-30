using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Cricket.Core.Data;
using Cricket.Gameplay;
using Cricket.Gameplay.Presentation;
using Cricket.Gameplay.Career;

namespace Cricket.Editor
{
    /// <summary>
    /// Adds Phase 4 presentation (audio cues, replays, a wagon wheel, text commentary) plus Phase 5
    /// career-stats tracking to whichever match scene is currently open (built by Cricket > Setup
    /// Full Match Scene or Setup Two-Over Match Scene) and wires it into the scene's
    /// MatchController if one exists. Run this with that scene open.
    /// Menu: Cricket > Add Phase 4 Presentation To Open Scene.
    /// </summary>
    public static class Phase4PresentationSetup
    {
        [MenuItem("Cricket/Add Phase 4 Presentation To Open Scene")]
        public static void AddPresentation()
        {
            GameObject canvasObject = GameObject.Find("ResultCanvas");
            if (canvasObject == null)
            {
                Debug.LogError("No 'ResultCanvas' found in the open scene - run Cricket > Setup Full Match Scene first, with that scene open.");
                return;
            }

            var audioManagerObject = new GameObject("AudioManager");
            var audioManager = audioManagerObject.AddComponent<AudioManager>();

            var replayControllerObject = new GameObject("ReplayController");
            var replayController = replayControllerObject.AddComponent<ReplayController>();

            var ghostBallObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ghostBallObject.name = "ReplayGhostBall";
            ghostBallObject.transform.localScale = Vector3.one * 0.0714f;
            Object.DestroyImmediate(ghostBallObject.GetComponent<Collider>());
            SetColor(ghostBallObject, new Color(0.8f, 0.1f, 0.1f, 0.85f));
            ghostBallObject.SetActive(false);

            var replayCameraAnchorObject = new GameObject("ReplayCameraAnchor");
            replayCameraAnchorObject.transform.position = new Vector3(10f, 3f, PitchGeometry.PitchLength * 0.5f);

            AssignPrivateField(replayController, "ghostBall", ghostBallObject.transform);
            AssignPrivateField(replayController, "replayCameraAnchor", replayCameraAnchorObject.transform);

            RectTransform wagonWheelPanel = BuildWagonWheelPanel(canvasObject.transform);
            var wagonWheelObject = new GameObject("WagonWheel");
            var wagonWheel = wagonWheelObject.AddComponent<WagonWheelDisplay>();
            AssignPrivateField(wagonWheel, "centerAnchor", wagonWheelPanel);

            TMP_Text commentaryText = BuildCommentaryText(canvasObject.transform);
            var commentaryDisplayObject = new GameObject("CommentaryDisplay");
            var commentaryDisplay = commentaryDisplayObject.AddComponent<CommentaryDisplay>();
            AssignPrivateField(commentaryDisplay, "commentaryText", commentaryText);

            var careerControllerObject = new GameObject("CareerController");
            var careerController = careerControllerObject.AddComponent<CareerController>();

            var matchController = Object.FindFirstObjectByType<MatchController>();
            if (matchController != null)
            {
                AssignPrivateField(matchController, "audioManager", audioManager);
                AssignPrivateField(matchController, "replayController", replayController);
                AssignPrivateField(matchController, "wagonWheel", wagonWheel);
                AssignPrivateField(matchController, "commentaryDisplay", commentaryDisplay);
                AssignPrivateField(matchController, "careerController", careerController);
                Debug.Log("Phase 4 presentation and career tracking wired into the scene's MatchController.");
            }
            else
            {
                Debug.LogWarning("No MatchController found in the open scene - presentation objects were created but not wired to anything. Open the FullMatch scene and re-run this.");
            }
        }

        private static RectTransform BuildWagonWheelPanel(Transform canvasTransform)
        {
            var panelObject = new GameObject("WagonWheelPanel", typeof(RectTransform), typeof(Image));
            var panelRect = (RectTransform)panelObject.transform;
            panelRect.SetParent(canvasTransform, false);
            panelRect.anchorMin = new Vector2(0f, 0f);
            panelRect.anchorMax = new Vector2(0f, 0f);
            panelRect.pivot = new Vector2(0f, 0f);
            panelRect.sizeDelta = new Vector2(320f, 320f);
            panelRect.anchoredPosition = new Vector2(10f, 10f);

            var panelImage = panelObject.GetComponent<Image>();
            panelImage.color = new Color(0.1f, 0.3f, 0.1f, 0.6f);

            var centerObject = new GameObject("Center", typeof(RectTransform));
            var centerRect = (RectTransform)centerObject.transform;
            centerRect.SetParent(panelRect, false);
            centerRect.anchorMin = new Vector2(0.5f, 0.5f);
            centerRect.anchorMax = new Vector2(0.5f, 0.5f);
            centerRect.anchoredPosition = Vector2.zero;
            centerRect.sizeDelta = Vector2.zero;

            return centerRect;
        }

        private static TMP_Text BuildCommentaryText(Transform canvasTransform)
        {
            var textObject = new GameObject("CommentaryText");
            textObject.transform.SetParent(canvasTransform, false);

            var rect = textObject.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(700f, 60f);
            rect.anchorMin = new Vector2(0.5f, 0f);
            rect.anchorMax = new Vector2(0.5f, 0f);
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 20f);

            var text = textObject.AddComponent<TextMeshProUGUI>();
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 24f;
            text.color = Color.yellow;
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
    }
}
