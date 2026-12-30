using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Cricket.Core.Data;
using Cricket.Gameplay;

namespace Cricket.Editor
{
    /// <summary>
    /// Builds a small "Quick Match" setup screen: pick a format and who's human, then load the
    /// full match scene with those choices applied. Run Cricket > Generate Default Data Assets
    /// and Cricket > Setup Full Match Scene first. Menu: Cricket > Setup Quick Match Menu Scene.
    /// </summary>
    public static class QuickMatchMenuSceneSetup
    {
        private const string ScenePath = "Assets/Scenes/QuickMatchMenu.unity";

        [MenuItem("Cricket/Setup Quick Match Menu Scene")]
        public static void BuildScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            new GameObject("FrameRateManager").AddComponent<FrameRateManager>();

            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<InputSystemUIInputModule>();

            GameObject canvasObject = new GameObject("MenuCanvas");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>();
            canvasObject.AddComponent<GraphicRaycaster>();

            BuildLabel(canvasObject.transform, "TitleLabel", "Quick Match", new Vector2(0f, -40f), 40f);
            BuildLabel(canvasObject.transform, "FormatLabel", "Format", new Vector2(-150f, -120f), 20f);
            TMP_Dropdown formatDropdown = BuildDropdown(canvasObject.transform, "FormatDropdown", new Vector2(0f, -160f));
            BuildLabel(canvasObject.transform, "ControlLabel", "Who's human?", new Vector2(-150f, -220f), 20f);
            TMP_Dropdown controlDropdown = BuildDropdown(canvasObject.transform, "ControlDropdown", new Vector2(0f, -260f));
            Button startButton = BuildButton(canvasObject.transform, "StartButton", "Start Match", new Vector2(0f, -340f));

            var menuControllerObject = new GameObject("QuickMatchMenuController");
            var menuController = menuControllerObject.AddComponent<QuickMatchMenuController>();

            var formats = new[]
            {
                AssetDatabase.LoadAssetAtPath<MatchFormatDefinition>("Assets/Data/Formats/T20.asset"),
                AssetDatabase.LoadAssetAtPath<MatchFormatDefinition>("Assets/Data/Formats/ODI.asset"),
                AssetDatabase.LoadAssetAtPath<MatchFormatDefinition>("Assets/Data/Formats/Test.asset"),
            }.Where(f => f != null).ToArray();

            if (formats.Length == 0)
            {
                Debug.LogWarning("No MatchFormatDefinition assets found under Assets/Data/Formats - run Cricket > Generate Default Data Assets first, then re-run this setup.");
            }

            AssignPrivateField(menuController, "formatDropdown", formatDropdown);
            AssignPrivateField(menuController, "availableFormats", formats);
            AssignPrivateField(menuController, "controlDropdown", controlDropdown);
            AssignPrivateField(menuController, "matchSceneName", "FullMatch");

            UnityEventTools.AddVoidPersistentListener(startButton.onClick, menuController.StartMatch);

            EnsureFolder("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            RegisterScenesInBuildSettings();
            Debug.Log($"Quick Match menu scene created at {ScenePath}. Press Play here to pick a format/side and load FullMatch.");
        }

        private static void RegisterScenesInBuildSettings()
        {
            string[] scenePaths =
            {
                ScenePath,
                "Assets/Scenes/FullMatch.unity",
                "Assets/Scenes/TwoOverMatch.unity",
                "Assets/Scenes/NetsPrototype.unity",
            };

            var existing = EditorBuildSettings.scenes.ToList();
            foreach (string path in scenePaths)
            {
                if (!File.Exists(path)) continue;
                if (existing.Any(s => s.path == path)) continue;

                existing.Add(new EditorBuildSettingsScene(path, true));
            }

            EditorBuildSettings.scenes = existing.ToArray();
        }

        private static TMP_Text BuildLabel(Transform parent, string name, string text, Vector2 anchoredPosition, float fontSize)
        {
            var textObject = new GameObject(name);
            textObject.transform.SetParent(parent, false);

            var rect = textObject.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(400f, 40f);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = anchoredPosition;

            var tmp = textObject.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = fontSize;
            tmp.color = Color.white;
            tmp.text = text;
            return tmp;
        }

        private static TMP_Dropdown BuildDropdown(Transform parent, string name, Vector2 anchoredPosition)
        {
            var dropdownObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(TMP_Dropdown));
            var rect = (RectTransform)dropdownObject.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(300f, 36f);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = anchoredPosition;

            var background = dropdownObject.GetComponent<Image>();
            background.color = new Color(0.15f, 0.15f, 0.15f, 0.9f);

            var labelObject = new GameObject("Label", typeof(RectTransform));
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = new Vector2(10f, 2f);
            labelRect.offsetMax = new Vector2(-25f, -2f);
            var label = labelObject.AddComponent<TextMeshProUGUI>();
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.fontSize = 18f;
            label.color = Color.white;

            var templateObject = new GameObject("Template", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
            var templateRect = (RectTransform)templateObject.transform;
            templateRect.SetParent(rect, false);
            templateRect.anchorMin = new Vector2(0f, 0f);
            templateRect.anchorMax = new Vector2(1f, 0f);
            templateRect.pivot = new Vector2(0.5f, 1f);
            templateRect.anchoredPosition = new Vector2(0f, 2f);
            templateRect.sizeDelta = new Vector2(0f, 150f);
            templateObject.GetComponent<Image>().color = new Color(0.1f, 0.1f, 0.1f, 0.95f);

            var viewportObject = new GameObject("Viewport", typeof(RectTransform), typeof(Mask), typeof(Image));
            var viewportRect = (RectTransform)viewportObject.transform;
            viewportRect.SetParent(templateRect, false);
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.sizeDelta = Vector2.zero;
            viewportRect.pivot = new Vector2(0f, 1f);
            viewportObject.GetComponent<Image>().color = Color.white;
            viewportObject.GetComponent<Mask>().showMaskGraphic = false;

            var contentObject = new GameObject("Content", typeof(RectTransform));
            var contentRect = (RectTransform)contentObject.transform;
            contentRect.SetParent(viewportRect, false);
            contentRect.anchorMin = new Vector2(0f, 1f);
            contentRect.anchorMax = new Vector2(1f, 1f);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.sizeDelta = new Vector2(0f, 28f);

            var itemObject = new GameObject("Item", typeof(RectTransform), typeof(Toggle));
            var itemRect = (RectTransform)itemObject.transform;
            itemRect.SetParent(contentRect, false);
            itemRect.anchorMin = new Vector2(0f, 0.5f);
            itemRect.anchorMax = new Vector2(1f, 0.5f);
            itemRect.sizeDelta = new Vector2(0f, 28f);

            var itemBackgroundObject = new GameObject("Item Background", typeof(RectTransform), typeof(Image));
            var itemBackgroundRect = (RectTransform)itemBackgroundObject.transform;
            itemBackgroundRect.SetParent(itemRect, false);
            itemBackgroundRect.anchorMin = Vector2.zero;
            itemBackgroundRect.anchorMax = Vector2.one;
            itemBackgroundRect.sizeDelta = Vector2.zero;
            itemBackgroundObject.GetComponent<Image>().color = new Color(0.2f, 0.2f, 0.2f, 1f);

            var itemLabelObject = new GameObject("Item Label", typeof(RectTransform));
            var itemLabelRect = (RectTransform)itemLabelObject.transform;
            itemLabelRect.SetParent(itemRect, false);
            itemLabelRect.anchorMin = Vector2.zero;
            itemLabelRect.anchorMax = Vector2.one;
            itemLabelRect.offsetMin = new Vector2(10f, 1f);
            itemLabelRect.offsetMax = new Vector2(-10f, -1f);
            var itemLabel = itemLabelObject.AddComponent<TextMeshProUGUI>();
            itemLabel.alignment = TextAlignmentOptions.MidlineLeft;
            itemLabel.fontSize = 16f;
            itemLabel.color = Color.white;

            var toggle = itemObject.GetComponent<Toggle>();
            toggle.targetGraphic = itemBackgroundObject.GetComponent<Image>();

            var scrollRect = templateObject.GetComponent<ScrollRect>();
            scrollRect.content = contentRect;
            scrollRect.viewport = viewportRect;
            scrollRect.horizontal = false;

            templateObject.SetActive(false);

            var dropdown = dropdownObject.GetComponent<TMP_Dropdown>();
            dropdown.captionText = label;
            dropdown.itemText = itemLabel;
            dropdown.template = templateRect;
            dropdown.targetGraphic = background;

            return dropdown;
        }

        private static Button BuildButton(Transform parent, string name, string label, Vector2 anchoredPosition)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)buttonObject.transform;
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(220f, 44f);
            rect.anchorMin = new Vector2(0.5f, 1f);
            rect.anchorMax = new Vector2(0.5f, 1f);
            rect.pivot = new Vector2(0.5f, 1f);
            rect.anchoredPosition = anchoredPosition;

            buttonObject.GetComponent<Image>().color = new Color(0.2f, 0.55f, 0.25f);

            var labelObject = new GameObject("Label", typeof(RectTransform));
            var labelRect = (RectTransform)labelObject.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.sizeDelta = Vector2.zero;
            var tmp = labelObject.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 22f;
            tmp.color = Color.white;
            tmp.text = label;

            return buttonObject.GetComponent<Button>();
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
