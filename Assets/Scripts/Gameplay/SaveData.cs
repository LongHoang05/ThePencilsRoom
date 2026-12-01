using System;
using System.IO;
using UnityEngine;

namespace TangleUntangler
{
    public enum PencilRecipe
    {
        HB = 0,       // 50/50 Standard (1x)
        Art6B = 1,    // 80/20 Soft Art (3.5x, snaps faster in red!)
        Tech2H = 2,   // 20/80 Hard Tech (2x, never snaps!)
        Color = 3,    // White clay + wax + dye (5x, rainbow shavings!)
        Diamond = 4   // Rare diamond core (50x, requires Tier 6 Laser!)
    }

    [Serializable]
    public class PencilFactoryProfile
    {
        public long Coins = 0;
        public long TotalPencilsShipped = 0;

        // Inventories
        public int RawPencils = 12;
        public int WoodSlats = 0;
        public int LeadSticks = 0;
        public int SharpenedLoose = 0;
        public int PackedBoxes = 0;

        // Active formula
        public int ActiveRecipe = 0; // cast to PencilRecipe

        // Branch 1: Active Hand Tool & Stability
        public int SharpenerTier = 1;    // 1..6: Utility Knife -> Mini -> Crank -> Drill -> 10-Hole -> Laser
        public int StabilityLevel = 1;   // 1..5: Wider green zone & heat resistance

        // Branch 2: Factory Machinery
        public bool SawmillUnlocked = false;
        public int GrooveCountLevel = 1; // 1..3 => 8 / 16 / 32 grooves per slat
        public bool KilnUnlocked = false;
        public int KilnSpeedLevel = 1;   // 1..4 => faster baking
        public bool PaintBoothUnlocked = false;

        // Branch 3: Full Automation
        public bool ConveyorsUnlocked = false;
        public bool RobotPackerUnlocked = false;
        public bool AutoTruckUnlocked = false;
    }

    /// <summary>
    /// Local JSON save/load manager for Pencil Factory Incremental.
    /// </summary>
    public static class SaveData
    {
        private static string FilePath => Path.Combine(Application.persistentDataPath, "pencil_factory_save.json");

        public static PencilFactoryProfile Load()
        {
            try
            {
                if (File.Exists(FilePath))
                {
                    string json = File.ReadAllText(FilePath);
                    var data = JsonUtility.FromJson<PencilFactoryProfile>(json);
                    if (data != null)
                    {
                        data.SharpenerTier = Mathf.Clamp(data.SharpenerTier, 1, 6);
                        data.StabilityLevel = Mathf.Clamp(data.StabilityLevel, 1, 5);
                        data.GrooveCountLevel = Mathf.Clamp(data.GrooveCountLevel, 1, 3);
                        data.KilnSpeedLevel = Mathf.Clamp(data.KilnSpeedLevel, 1, 4);
                        data.ActiveRecipe = Mathf.Clamp(data.ActiveRecipe, 0, 4);
                        return data;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[SaveData] Failed to read save file, using defaults: {ex.Message}");
            }

            return new PencilFactoryProfile();
        }

        public static void Save(PencilFactoryProfile profile)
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
