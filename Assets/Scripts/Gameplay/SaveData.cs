using System;
using System.IO;
using UnityEngine;

namespace TangleUntangler
{
    [Serializable]
    public class TangleSaveProfile
    {
        public long Coins = 0;
        public long TotalWiresCleared = 0;
        public int ToolTier = 1;      // 1..5: Gloves -> Heavy Pliers -> Vacuum -> Laser -> Plasma
        public int MagnetLevel = 1;   // 1..6: 3.5m -> 40m
        public int ValueLevel = 1;    // 1..8: x1 -> x128
        public int DroneCount = 0;    // 0..8
        public int TowerRank = 1;     // Prestige tower counter
    }

    /// <summary>
    /// Local JSON save/load manager for incremental Coins, tool tiers, magnet, value multiplier, and drones.
    /// </summary>
    public static class SaveData
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "tangle_incremental_save.json");

        public static TangleSaveProfile Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    var data = JsonUtility.FromJson<TangleSaveProfile>(json);
                    if (data != null)
                    {
                        data.ToolTier = Mathf.Clamp(data.ToolTier, 1, 5);
                        data.MagnetLevel = Mathf.Clamp(data.MagnetLevel, 1, 6);
                        data.ValueLevel = Mathf.Clamp(data.ValueLevel, 1, 8);
                        data.DroneCount = Mathf.Clamp(data.DroneCount, 0, 8);
                        data.TowerRank = Mathf.Max(1, data.TowerRank);
                        return data;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveData] Failed to read save file, using defaults: {ex.Message}");
            }

            return new TangleSaveProfile();
        }

        public static void Save(TangleSaveProfile profile)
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
