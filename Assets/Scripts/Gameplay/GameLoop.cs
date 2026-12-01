using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TangleUntangler
{
    public enum GameState
    {
        Title,
        Playing,
        ShopPaused,
        MountainCleared
    }

    /// <summary>
    /// Central game loop for Flatten Everest (San Phẳng Đỉnh Everest):
    /// - 6 Tool Tiers (Plastic Spoon -> Steel Shovel -> Jackhammer -> TNT -> Mega Dozer -> Orbital Satellite Laser)
    /// - Re-equip any unlocked tool with [Q] or Shop arrows (for Plastic Spoon challenges!)
    /// - Magnet (4.5m -> 70m), Value Multiplier (x1 -> x128), Autonomous Drones (0..8), &amp; Prestige (MountainRank++)
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Scene References")]
        public FirstPersonController Player;
        public EverestMountainTerrain Everest;
        public GameHudAndShell Hud;

        public GameState State { get; private set; } = GameState.Title;
        public EverestSaveProfile Profile { get; private set; } = new EverestSaveProfile();

        public const int MaxToolTier = 6;
        public const int MaxMagnetLevel = 6;
        public const int MaxValueLevel = 8;
        public const int MaxDroneCount = 8;

        private static readonly string[] ToolNames =
        {
            "Thìa Nhựa",
            "Xẻng Thép",
            "Máy Khoan Búa",
            "Thuốc Nổ TNT",
            "Máy Ủi Khổng Lồ",
            "Tia Laser Vệ Tinh"
        };

        private static readonly long[] ToolCosts = { 0, 120, 650, 2800, 12000, 55000 };
        private static readonly float[] ToolRadii = { 0.95f, 1.85f, 2.75f, 5.00f, 8.20f, 13.50f };

        private static readonly long[] MagnetCosts = { 0, 100, 360, 1100, 3500, 11000 };
        private static readonly float[] MagnetRadii = { 4.5f, 9.0f, 16.0f, 26.0f, 42.0f, 70.0f };

        private static readonly long[] ValueCosts = { 0, 130, 420, 1300, 4000, 12000, 32000, 85000 };
        private static readonly int[] ValueMultipliers = { 1, 2, 4, 8, 16, 32, 64, 128 };

        private static readonly long[] DroneCosts = { 480, 1100, 2400, 5000, 10500, 21000, 42000, 80000 };

        private readonly List<ExcavatorDrone> _spawnedDrones = new List<ExcavatorDrone>();
        private Transform _dronesRoot;
        private Material _droneBodyMat;
        private Material _droneEyeMat;
        private Material _droneBeamMat;

        private int _magnetStreak;
        private float _streakResetTimer;

        // Title looks from Base Camp up toward the 8,848m snowy summit; Playing spawns just outside the snow foot so Spoon hits immediately!
        private readonly Vector3 _titleViewPos = new Vector3(0f, 1.15f, -34.5f);
        private readonly Vector3 _defaultSpawnPos = new Vector3(0f, 1.15f, -24.5f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            ResolveReferences();
            Profile = SaveData.Load();
        }

        private void Start()
        {
            ResolveReferences();
            if (Everest != null)
                Everest.GenerateMountain(Profile.MountainRank);

            ApplyAllVisualProgression();

            State = GameState.Title;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_titleViewPos, 0f, -19f);
                Player.SetCursorLocked(false);
            }
            SynthAudio.Instance?.SetPausedDuck(true);
            Hud?.RefreshAll();
        }

        private void ResolveReferences()
        {
            if (Player == null) Player = FindAnyObjectByType<FirstPersonController>();
            if (Everest == null) Everest = FindAnyObjectByType<EverestMountainTerrain>();
            if (Hud == null) Hud = FindAnyObjectByType<GameHudAndShell>();
        }

        private void Update()
        {
            if (_streakResetTimer > 0f)
            {
                _streakResetTimer -= Time.deltaTime;
                if (_streakResetTimer <= 0f)
                    _magnetStreak = 0;
            }

            var kb = Keyboard.current;
            if (kb == null) return;

            if (State == GameState.Playing || State == GameState.ShopPaused)
            {
                if (kb.bKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                {
                    ToggleShopPause();
                    return;
                }
            }

            if (State == GameState.Playing)
            {
                if (kb.qKey.wasPressedThisFrame && Profile.ToolTier > 1)
                    CycleEquippedTool(1);
            }
            else if (State == GameState.ShopPaused)
            {
                if (kb.digit1Key.wasPressedThisFrame) TryUpgradeToolTier();
                else if (kb.digit2Key.wasPressedThisFrame) TryUpgradeMagnet();
                else if (kb.digit3Key.wasPressedThisFrame) TryUpgradeValue();
                else if (kb.digit4Key.wasPressedThisFrame) TryBuyDrone();
            }
            else if (State == GameState.MountainCleared)
            {
                if (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                    SummonNextMountain();
            }
        }

        public void StartGame()
        {
            ResolveReferences();
            if (Everest != null && Everest.IsFlattened)
                Everest.GenerateMountain(Profile.MountainRank);

            ApplyAllVisualProgression();
            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_defaultSpawnPos, 0f, -17f);
                Player.SetCursorLocked(true);
            }
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public void ToggleShopPause()
        {
            if (State == GameState.Playing)
            {
                State = GameState.ShopPaused;
                if (Player != null) Player.SetCursorLocked(false);
                SynthAudio.Instance?.SetPausedDuck(true);
                SynthAudio.Instance?.PlayUiClick();
            }
            else if (State == GameState.ShopPaused)
            {
                ResumePlaying();
            }
            Hud?.RefreshAll();
        }

        public void ResumePlaying()
        {
            State = GameState.Playing;
            if (Player != null) Player.SetCursorLocked(true);
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public void OnMountainCarved(float volumeDug, bool flattened)
        {
            Profile.TotalChunksCleared++;
            if (flattened && State == GameState.Playing)
            {
                HandleMountainCleared();
            }
        }

        public void CollectChunk(long baseCoinValue)
        {
            long gained = Math.Max(1L, (long)Mathf.RoundToInt(baseCoinValue * GetValueMultiplier() * GetMountainMultiplier()));
            Profile.Coins += gained;
            _magnetStreak = Mathf.Min(_magnetStreak + 1, 20);
            _streakResetTimer = 0.75f;

            SynthAudio.Instance?.PlayMagnetTing(_magnetStreak);
            Hud?.PushFloatingCoin(gained);
        }

        private void HandleMountainCleared()
        {
            State = GameState.MountainCleared;
            long clearBonus = Math.Max(250L, (long)Mathf.RoundToInt(800f * Profile.MountainRank * GetValueMultiplier()));
            Profile.Coins += clearBonus;
            SaveData.Save(Profile);

            if (Player != null) Player.SetCursorLocked(false);
            SynthAudio.Instance?.SetPausedDuck(true);
            SynthAudio.Instance?.PlayVictory();
            Hud?.ShowMountainClearBanner(clearBonus);
            Hud?.RefreshAll();
        }

        public void SummonNextMountain()
        {
            Profile.MountainRank++;
            SaveData.Save(Profile);

            if (Everest != null)
                Everest.GenerateMountain(Profile.MountainRank);

            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_defaultSpawnPos, 0f, -17f);
                Player.SetCursorLocked(true);
            }
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
        }

        public void ResetSaveAndRestart()
        {
            Profile = new EverestSaveProfile();
            SaveData.Save(Profile);
            if (Everest != null)
                Everest.GenerateMountain(Profile.MountainRank);

            ApplyAllVisualProgression();
            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_defaultSpawnPos, 0f, -17f);
                Player.SetCursorLocked(true);
            }
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public bool TryUpgradeToolTier()
        {
            if (Profile.ToolTier >= MaxToolTier) return false;
            long cost = GetToolCost(Profile.ToolTier + 1);
            if (Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            Profile.ToolTier++;
            Profile.EquippedToolTier = Profile.ToolTier;
            SaveData.Save(Profile);
            Player?.SetToolTier(Profile.EquippedToolTier);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public void CycleEquippedTool(int delta)
        {
            if (Profile.ToolTier <= 1) return;
            int next = Profile.EquippedToolTier + delta;
            if (next < 1) next = Profile.ToolTier;
            if (next > Profile.ToolTier) next = 1;
            Profile.EquippedToolTier = next;
            SaveData.Save(Profile);
            Player?.SetToolTier(Profile.EquippedToolTier);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public bool TryUpgradeMagnet()
        {
            if (Profile.MagnetLevel >= MaxMagnetLevel) return false;
            long cost = GetMagnetCost(Profile.MagnetLevel + 1);
            if (Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            Profile.MagnetLevel++;
            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public bool TryUpgradeValue()
        {
            if (Profile.ValueLevel >= MaxValueLevel) return false;
            long cost = GetValueCost(Profile.ValueLevel + 1);
            if (Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            Profile.ValueLevel++;
            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public bool TryBuyDrone()
        {
            if (Profile.DroneCount >= MaxDroneCount) return false;
            long cost = GetDroneCost(Profile.DroneCount + 1);
            if (Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            Profile.DroneCount++;
            SaveData.Save(Profile);
            SyncDrones();
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public void ApplyAllVisualProgression()
        {
            Player?.SetToolTier(Profile.EquippedToolTier);
            SyncDrones();
        }

        public void SyncDrones()
        {
            if (_dronesRoot == null)
            {
                var existing = GameObject.Find("ExcavatorDronesRoot");
                _dronesRoot = existing != null ? existing.transform : new GameObject("ExcavatorDronesRoot").transform;
            }

            if (_droneBodyMat == null)
            {
                _droneBodyMat = Palette.CreateLitMaterial("M_DroneBody", Palette.DozerYellow, 0.65f, 0.25f);
                _droneEyeMat = Palette.CreateLitMaterial("M_DroneEye", Palette.AccentCyan, 0.8f, 0.2f, Palette.AccentCyan * 1.4f);
                _droneBeamMat = Palette.CreateLitMaterial("M_DroneBeam", Palette.AccentCyan, 0.8f, 0.1f, Palette.AccentCyan * 1.8f);
            }

            while (_spawnedDrones.Count < Profile.DroneCount)
            {
                int idx = _spawnedDrones.Count;
                var go = new GameObject($"ExcavatorDrone_{idx + 1}");
                go.transform.SetParent(_dronesRoot, false);
                Vector3 center = Everest != null ? Everest.transform.position : Vector3.zero;
                go.transform.position = center + new Vector3(Mathf.Cos(idx) * 18f, 20f + idx * 1.5f, Mathf.Sin(idx) * 18f);

                var drone = go.AddComponent<ExcavatorDrone>();
                drone.Setup(idx, _droneBodyMat, _droneEyeMat, _droneBeamMat);
                _spawnedDrones.Add(drone);
            }

            while (_spawnedDrones.Count > Profile.DroneCount)
            {
                int last = _spawnedDrones.Count - 1;
                var d = _spawnedDrones[last];
                _spawnedDrones.RemoveAt(last);
                if (d != null) Destroy(d.gameObject);
            }
        }

        public float GetMagnetRadius()
        {
            int idx = Mathf.Clamp(Profile.MagnetLevel - 1, 0, MagnetRadii.Length - 1);
            return MagnetRadii[idx];
        }

        public int GetValueMultiplier()
        {
            int idx = Mathf.Clamp(Profile.ValueLevel - 1, 0, ValueMultipliers.Length - 1);
            return ValueMultipliers[idx];
        }

        public float GetMountainMultiplier()
        {
            return Mathf.Pow(3.0f, Mathf.Max(0, Profile.MountainRank - 1));
        }

        public string GetToolName(int tier) => ToolNames[Mathf.Clamp(tier - 1, 0, ToolNames.Length - 1)];
        public float GetToolRadius(int tier) => ToolRadii[Mathf.Clamp(tier - 1, 0, ToolRadii.Length - 1)];
        public long GetToolCost(int targetTier) => ToolCosts[Mathf.Clamp(targetTier - 1, 0, ToolCosts.Length - 1)];
        public long GetMagnetCost(int targetLvl) => MagnetCosts[Mathf.Clamp(targetLvl - 1, 0, MagnetCosts.Length - 1)];
        public float GetMagnetRadiusForLevel(int lvl) => MagnetRadii[Mathf.Clamp(lvl - 1, 0, MagnetRadii.Length - 1)];
        public long GetValueCost(int targetLvl) => ValueCosts[Mathf.Clamp(targetLvl - 1, 0, ValueCosts.Length - 1)];
        public int GetValueMultForLevel(int lvl) => ValueMultipliers[Mathf.Clamp(lvl - 1, 0, ValueMultipliers.Length - 1)];
        public long GetDroneCost(int targetCount) => DroneCosts[Mathf.Clamp(targetCount - 1, 0, DroneCosts.Length - 1)];

        public static string FormatCoins(long amount)
        {
            if (amount >= 1_000_000_000L) return (amount / 1_000_000_000f).ToString("0.00") + "B";
            if (amount >= 1_000_000L) return (amount / 1_000_000f).ToString("0.00") + "M";
            if (amount >= 10_000L) return (amount / 1_000f).ToString("0.0") + "K";
            return amount.ToString("N0");
        }
    }
}
