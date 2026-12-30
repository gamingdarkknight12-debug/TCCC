using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Editor
{
    /// <summary>
    /// A lightweight player/team editor: lists every PlayerDefinition under Assets/Data/Players,
    /// lets you tweak one with Unity's own Inspector GUI (full Undo/dirty-marking support since it
    /// uses Editor.CreateEditor), and create brand new custom players alongside the default roster.
    /// Menu: Cricket > Team Editor.
    /// </summary>
    public class TeamEditorWindow : EditorWindow
    {
        private const string CustomPlayersFolder = "Assets/Data/Players/Custom";

        private PlayerDefinition[] _players = Array.Empty<PlayerDefinition>();
        private int _selectedIndex;
        private UnityEditor.Editor _cachedEditor;
        private string _newPlayerName = "NewPlayer";
        private Vector2 _listScroll;
        private Vector2 _detailScroll;

        [MenuItem("Cricket/Team Editor")]
        public static void Open()
        {
            GetWindow<TeamEditorWindow>("Team Editor");
        }

        private void OnEnable()
        {
            RefreshPlayerList();
        }

        private void RefreshPlayerList()
        {
            var guids = AssetDatabase.FindAssets("t:PlayerDefinition", new[] { "Assets/Data/Players" });
            _players = guids
                .Select(guid => AssetDatabase.LoadAssetAtPath<PlayerDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(player => player != null)
                .OrderBy(player => player.name)
                .ToArray();

            _selectedIndex = Mathf.Clamp(_selectedIndex, 0, Mathf.Max(0, _players.Length - 1));
        }

        private void OnGUI()
        {
            EditorGUILayout.BeginHorizontal();
            DrawPlayerList();
            DrawSelectedPlayer();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawPlayerList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(220f));

            if (GUILayout.Button("Refresh")) RefreshPlayerList();

            _listScroll = EditorGUILayout.BeginScrollView(_listScroll);
            for (int i = 0; i < _players.Length; i++)
            {
                bool isSelected = GUILayout.Toggle(_selectedIndex == i, _players[i].playerName, "Button");
                if (isSelected) _selectedIndex = i;
            }
            EditorGUILayout.EndScrollView();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Create new player", EditorStyles.boldLabel);
            _newPlayerName = EditorGUILayout.TextField("Name", _newPlayerName);
            if (GUILayout.Button("Create")) CreateNewPlayer();

            EditorGUILayout.EndVertical();
        }

        private void DrawSelectedPlayer()
        {
            EditorGUILayout.BeginVertical();

            if (_players.Length == 0 || _selectedIndex >= _players.Length)
            {
                EditorGUILayout.HelpBox(
                    "No PlayerDefinition assets found under Assets/Data/Players. Run Cricket > " +
                    "Generate Default Data Assets, or create a new one on the left.",
                    MessageType.Info);
            }
            else
            {
                PlayerDefinition selected = _players[_selectedIndex];
                if (_cachedEditor == null || _cachedEditor.target != selected)
                {
                    DestroyImmediate(_cachedEditor);
                    _cachedEditor = UnityEditor.Editor.CreateEditor(selected);
                }

                _detailScroll = EditorGUILayout.BeginScrollView(_detailScroll);
                _cachedEditor.OnInspectorGUI();
                EditorGUILayout.EndScrollView();
            }

            EditorGUILayout.EndVertical();
        }

        private void CreateNewPlayer()
        {
            EnsureFolder(CustomPlayersFolder);
            string safeName = string.IsNullOrWhiteSpace(_newPlayerName) ? "NewPlayer" : _newPlayerName;
            string assetPath = AssetDatabase.GenerateUniqueAssetPath($"{CustomPlayersFolder}/{safeName}.asset");

            var player = ScriptableObject.CreateInstance<PlayerDefinition>();
            player.playerName = safeName;
            AssetDatabase.CreateAsset(player, assetPath);
            AssetDatabase.SaveAssets();

            RefreshPlayerList();
            _selectedIndex = Array.IndexOf(_players, player);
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
