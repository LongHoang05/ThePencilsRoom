using System;
using System.IO;
using UnityEngine;

namespace TangleUntangler
{
    [Serializable]
    public class TangleSaveProfile
    {
        public int Coins = 0;
        public int Copper = 0;
        public int Plastic = 0;
        public int XP = 0;
        public int PlayerLevel = 1;
        public int ScannerLevel = 1;
        public int PliersLevel = 1;
        public int RecyclerLevel = 1;
        public int BagLevel = 1;
        public int BestStars = 0;
        public int ShiftsCompleted = 0;
    }

    /// <summary>
    /// Local JSON save/load manager for player resources, XP, and 3-tier equipment upgrades.
    /// </summary>
    public static class SaveData
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "tangle_save.json");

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
                        data.PlayerLevel = Mathf.Max(1, data.PlayerLevel);
                        data.ScannerLevel = Mathf.Clamp(data.ScannerLevel, 1, 3);
                        data.PliersLevel = Mathf.Clamp(data.PliersLevel, 1, 3);
                        data.RecyclerLevel = Mathf.Clamp(data.RecyclerLevel, 1, 3);
                        data.BagLevel = Mathf.Clamp(data.BagLevel, 1, 3);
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
