using System;
using System.IO;
using System.Net.Http;
using System.Text;
using UnityEditor;
using UnityEngine;
using Cricket.Core.Data;

namespace Cricket.Editor
{
    /// <summary>
    /// Fetches the TCCC club's real roster + photos from the live production site and applies
    /// them to the existing placeholder PlayerDefinition assets (real name + photoUrl), downloading
    /// each matched photo into Assets/Resources/PlayerPhotos so PlayerVisual can load it at
    /// runtime. Safe to re-run; unmatched slots keep their placeholder names untouched.
    /// Menu: Cricket > Import TCCC Roster And Photos.
    /// </summary>
    public static class RosterImporter
    {
        private const string ApiUrl = "https://tccc-nine.vercel.app/api/players";
        private const string SiteOrigin = "https://tccc-nine.vercel.app";
        private const string PhotoFolder = "Assets/Resources/PlayerPhotos";

        // Which existing PlayerDefinition asset each successive real roster entry is applied to.
        // "Default Fielder" is deliberately excluded - it's shared by every fielding position at
        // once, so one specific player's name/face wouldn't make sense there.
        private static readonly string[] TargetAssetPaths =
        {
            "Assets/Data/Players/DefaultBowler.asset",
            "Assets/Data/Players/ChasingSideBowler.asset",
            "Assets/Data/Players/Lineup/Opener1.asset",
            "Assets/Data/Players/Lineup/Opener2.asset",
            "Assets/Data/Players/Lineup/Number3.asset",
            "Assets/Data/Players/Lineup/Number4.asset",
            "Assets/Data/Players/ChasingLineup/Chaser1.asset",
            "Assets/Data/Players/ChasingLineup/Chaser2.asset",
            "Assets/Data/Players/ChasingLineup/Chaser3.asset",
            "Assets/Data/Players/ChasingLineup/Chaser4.asset",
        };

        [Serializable]
        private class PlayerApiEntry
        {
            public string name;
            public string role;
            public string skill;
            public string image;
            public string recent;
        }

        [Serializable]
        private class PlayerApiResponse
        {
            public PlayerApiEntry[] players;
        }

        [MenuItem("Cricket/Import TCCC Roster And Photos")]
        public static void Import()
        {
            string json;
            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(20);
                json = client.GetStringAsync(ApiUrl).GetAwaiter().GetResult();
            }
            catch (Exception e)
            {
                Debug.LogError($"RosterImporter: could not fetch {ApiUrl} - {e.Message}");
                return;
            }

            PlayerApiResponse response;
            try
            {
                response = JsonUtility.FromJson<PlayerApiResponse>(json);
            }
            catch (Exception e)
            {
                Debug.LogError($"RosterImporter: could not parse roster JSON - {e.Message}");
                return;
            }

            if (response?.players == null || response.players.Length == 0)
            {
                Debug.LogWarning("RosterImporter: roster API returned no players - nothing imported.");
                return;
            }

            EnsureFolder(PhotoFolder);

            int applied = 0;
            int slotCount = Math.Min(TargetAssetPaths.Length, response.players.Length);

            for (int i = 0; i < slotCount; i++)
            {
                var entry = response.players[i];
                if (string.IsNullOrWhiteSpace(entry?.name)) continue;

                var asset = AssetDatabase.LoadAssetAtPath<PlayerDefinition>(TargetAssetPaths[i]);
                if (asset == null)
                {
                    Debug.LogWarning($"RosterImporter: could not load {TargetAssetPaths[i]} - run Cricket > Generate Default Data Assets first.");
                    continue;
                }

                asset.playerName = entry.name;

                if (!string.IsNullOrWhiteSpace(entry.image))
                {
                    string photoUrl = entry.image.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                        ? entry.image
                        : SiteOrigin + (entry.image.StartsWith("/") ? entry.image : "/" + entry.image);

                    asset.photoUrl = photoUrl;
                    DownloadPhoto(photoUrl, Slugify(entry.name));
                }

                EditorUtility.SetDirty(asset);
                applied++;
            }

            if (response.players.Length < TargetAssetPaths.Length)
            {
                Debug.LogWarning($"RosterImporter: roster API returned only {response.players.Length} players - {TargetAssetPaths.Length - response.players.Length} placeholder slot(s) left unchanged.");
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"RosterImporter: applied real name/photo to {applied}/{TargetAssetPaths.Length} players from {ApiUrl}.");
        }

        private static void DownloadPhoto(string photoUrl, string slug)
        {
            string destPath = $"{PhotoFolder}/{slug}.png";

            try
            {
                using var client = new HttpClient();
                client.Timeout = TimeSpan.FromSeconds(20);
                byte[] rawBytes = client.GetByteArrayAsync(photoUrl).GetAwaiter().GetResult();

                var texture = new Texture2D(2, 2);
                if (!ImageConversion.LoadImage(texture, rawBytes))
                {
                    Debug.LogWarning($"RosterImporter: '{photoUrl}' did not decode as an image - skipping photo for '{slug}'.");
                    return;
                }

                byte[] pngBytes = texture.EncodeToPNG();
                File.WriteAllBytes(destPath, pngBytes);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"RosterImporter: could not download photo '{photoUrl}' for '{slug}' - {e.Message}");
            }
        }

        private static string Slugify(string playerName)
        {
            var builder = new StringBuilder(playerName.Length);
            foreach (char c in playerName.ToLowerInvariant())
            {
                if (char.IsLetterOrDigit(c)) builder.Append(c);
                else if (builder.Length > 0 && builder[builder.Length - 1] != '-') builder.Append('-');
            }

            return builder.ToString().Trim('-');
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
