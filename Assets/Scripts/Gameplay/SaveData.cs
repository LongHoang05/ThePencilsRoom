using System;
using System.IO;
using UnityEngine;

namespace TangleUntangler
{
    [Serializable]
    public class EverestSaveProfile
    {
        public long Coins = 0;
        public long TotalChunksCleared = 0;
        public int ToolTier = 1;          // 1..6 unlocked max tier
        public int EquippedToolTier = 1;  // 1..6 currently equipped (allows re-equipping Plastic Spoon!)
        public int MagnetLevel = 1;       // 1..6: 4.5m -> 70m
        public int ValueLevel = 1;        // 1..8: x1 -> x128
        public int DroneCount = 0;        // 0..8
        public int MountainRank = 1;      // Prestige counter (Everest -> K2 -> Titan...)
    }

    /// <summary>
    /// Local JSON save/load manager for Flatten Everest incremental progression.
    /// </summary>
    public static class SaveData
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "flatten_everest_save.json");

        public static EverestSaveProfile Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    var data = JsonUtility.FromJson<EverestSaveProfile>(json);
                    if (data != null)
                    {
                        data.ToolTier = Mathf.Clamp(data.ToolTier, 1, 6);
                        data.EquippedToolTier = Mathf.Clamp(data.EquippedToolTier, 1, data.ToolTier);
                        data.MagnetLevel = Mathf.Clamp(data.MagnetLevel, 1, 6);
                        data.ValueLevel = Mathf.Clamp(data.ValueLevel, 1, 8);
                        data.DroneCount = Mathf.Clamp(data.DroneCount, 0, 8);
                        data.MountainRank = Mathf.Max(1, data.MountainRank);
                        return data;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveData] Failed to read save file, using defaults: {ex.Message}");
            }

            return new EverestSaveProfile();
        }

        public static void Save(EverestSaveProfile profile)
        {
            if (profile == null) return;
            try
            {
                string json = JsonUtility.ToJson(profile, true);
                File.WriteAllText(FilePath, json);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveData] Failed to write save file: {ex.Message}");
            }
        }
    }
}
