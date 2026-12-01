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
        public int SaveVersion = 4;
        public long Coins = 0;
        public long TotalPencilsShipped = 0;

        // Story, Debt & Contracts (Chapters 1..4 vs MegaPen Corp)
        public int StoryChapter = 1;      // 1..4, 5 = Story Won / Freeplay
        public int ContractIndex = 0;     // 0..5 story contracts, >=6 endless
        public int ActiveOrderSlot = 0;   // 0 = Standard Safe, 1 = Rush Challenge (x2.5), 2 = Rare Market (+60%)
        public int ContractProgress = 0;
        public float ContractTimer = 0f;
        public long DebtRemaining = 5000;
        public int Reputation = 0;
        public bool StoryWon = false;

        // Sharpening Combo & Quality Economy
        public int SharpenComboStreak = 0;
        public int QualityTrackCount = 0;
        public float QualityTrackSum = 0f;
        public bool HeadlampOn = true;

        // 3-Tier Cave & Grandpa's Lore Secrets
        public bool CaveTier2Unlocked = false;
        public bool CaveTier3Unlocked = false;
        public bool LoreNote0Found = false;
        public bool LoreNote1Found = false;
        public bool LoreNote2Found = false;

        // Carried in player's arms / shovel (must carry back from Forest & Cave to Warehouse!)
        public int CarriedLogs = 0;
        public int CarriedOre = 0;
        public int CarryCapacityLevel = 1; // 1..5 => 4 / 8 / 12 / 16 / 20 max per resource type

        // Warehouse Storage & Crafting Inventories
        public int WoodLogs = 0;
        public int LeadOre = 0;
        public int WoodSlats = 0;
        public int LeadSticks = 0;
        public int RawPencils = 0;
        public int SharpenedLoose = 0;
        public int PackedBoxes = 0;

        // Active formula
        public int ActiveRecipe = 0; // cast to PencilRecipe

        // Branch 1: Hand Tools (Axe, Shovel & Carry Capacity)
        public int GatherToolLevel = 1;  // 1..5: faster chops/scoops + more drops

        // Branch 2: Active Hand Sharpener & Stability
        public int SharpenerTier = 1;    // 1..6: Utility Knife -> Mini -> Crank -> Drill -> 10-Hole -> Laser
        public int StabilityLevel = 1;   // 1..5: Wider green zone & heat resistance

        // Branch 3: Factory Machinery (ALL start false -> workshop starts empty and builds up!)
        public bool SawmillUnlocked = false;
        public int GrooveCountLevel = 1; // 1..3 => 4 / 8 / 16 shells per log
        public bool KilnUnlocked = false;
        public int KilnSpeedLevel = 1;   // 1..4 => 4 / 8 / 12 / 16 leads per ore
        public bool PressUnlocked = false;
        public bool FormulasUnlocked = false;
        public bool PaintBoothUnlocked = false;

        // Branch 4: Full Automation
        public bool ConveyorsUnlocked = false;
        public bool AutoGatherUnlocked = false;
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
                    if (data != null && data.SaveVersion >= 4)
                    {
                        data.StoryChapter = Mathf.Clamp(data.StoryChapter, 1, 5);
                        data.CarryCapacityLevel = Mathf.Clamp(data.CarryCapacityLevel, 1, 5);
                        data.GatherToolLevel = Mathf.Clamp(data.GatherToolLevel, 1, 5);
                        data.SharpenerTier = Mathf.Clamp(data.SharpenerTier, 1, 6);
                        data.StabilityLevel = Mathf.Clamp(data.StabilityLevel, 1, 5);
                        data.GrooveCountLevel = Mathf.Clamp(data.GrooveCountLevel, 1, 3);
                        data.KilnSpeedLevel = Mathf.Clamp(data.KilnSpeedLevel, 1, 4);
                        data.ActiveRecipe = Mathf.Clamp(data.ActiveRecipe, 0, 4);
                        data.ActiveOrderSlot = Mathf.Clamp(data.ActiveOrderSlot, 0, 2);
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
