using System.IO;
using UnityEngine;

namespace Cricket.Gameplay.Career
{
    /// <summary>Loads/saves a CareerProfile as JSON under Application.persistentDataPath.</summary>
    public static class CareerSaveSystem
    {
        private static string PathFor(string profileName)
        {
            string safeName = string.IsNullOrEmpty(profileName) ? "default" : profileName;
            return Path.Combine(Application.persistentDataPath, $"career_{safeName}.json");
        }

        public static CareerProfile Load(string profileName)
        {
            string path = PathFor(profileName);
            if (!File.Exists(path))
            {
                return new CareerProfile { playerName = profileName };
            }

            try
            {
                string json = File.ReadAllText(path);
                var profile = JsonUtility.FromJson<CareerProfile>(json);
                return profile ?? new CareerProfile { playerName = profileName };
            }
            catch (IOException exception)
            {
                Debug.LogWarning($"Could not read career save at {path}: {exception.Message}. Starting a fresh profile.");
                return new CareerProfile { playerName = profileName };
            }
        }

        public static void Save(CareerProfile profile)
        {
            string path = PathFor(profile.playerName);

            try
            {
                string json = JsonUtility.ToJson(profile, prettyPrint: true);
                File.WriteAllText(path, json);
            }
            catch (IOException exception)
            {
                Debug.LogWarning($"Could not write career save to {path}: {exception.Message}. Progress for this match was not saved.");
            }
        }
    }
}
