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
        TowerCleared
    }

    /// <summary>
    /// Central coordinator for the 3D First-Person Incremental Wire-Untangling game loop:
    /// - Giant Mega Tangle Tower clearing + Prestige escalation (TowerRank++)
    /// - Physical wire spool collection with Coins, Value multipliers, &amp; Magnet attraction
    /// - 4 Incremental Upgrade tracks: Tool Tier (1-5), Magnet (1-6), Value (1-8), Drones (0-8)
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        [Header("Scene References")]
        public FirstPersonController Player;
        public MegaTangleTower MegaTower;
        public GameHudAndShell Hud;
        public StreetLampController[] StreetLamps;

        public GameState State { get; private set; } = GameState.Title;
        public TangleSaveProfile Profile { get; private set; } = new TangleSaveProfile();

        public const int MaxToolTier = 5;
        public const int MaxMagnetLevel = 6;
        public const int MaxValueLevel = 8;
        public const int MaxDroneCount = 8;

        private static readonly string[] ToolNames =
        {
            "Tay không",
            "Kìm cộng lực",
            "Máy hút lốc xoáy",
            "Súng Laser",
            "Đại bác Plasma"
        };

        private static readonly long[] ToolCosts = { 0, 150, 550, 1800, 6000 };
        private static readonly float[] ToolRadii = { 0.95f, 1.65f, 2.65f, 4.00f, 6.20f };

        private static readonly long[] MagnetCosts = { 0, 100, 320, 900, 2400, 6500 };
        private static readonly float[] MagnetRadii = { 3.5f, 6.5f, 11.0f, 17.5f, 26.0f, 40.0f };

        private static readonly long[] ValueCosts = { 0, 120, 380, 1000, 2800, 7500, 18000, 45000 };
        private static readonly int[] ValueMultipliers = { 1, 2, 4, 8, 16, 32, 64, 128 };

        private static readonly long[] DroneCosts = { 450, 950, 1900, 3600, 6800, 12000, 22000, 40000 };

        private readonly List<UntanglerDrone> _spawnedDrones = new List<UntanglerDrone>();
        private Transform _dronesRoot;
        private Material _droneBodyMat;
        private Material _droneEyeMat;
        private Material _droneBeamMat;

        private int _magnetStreak;
        private float _streakResetTimer;
        private readonly Vector3 _titleViewPos = new Vector3(0f, 1.08f, -8.5f);
        private readonly Vector3 _defaultSpawnPos = new Vector3(0f, 1.08f, -0.5f);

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
            if (MegaTower != null && MegaTower.TotalStrands == 0)
                MegaTower.GenerateTower(Profile.TowerRank);

            ApplyAllVisualProgression();
            SetStreetLamps(false);

            State = GameState.Title;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_titleViewPos, 0f, -14f);
                Player.SetCursorLocked(false);
            }
            SynthAudio.Instance?.SetPausedDuck(true);
            Hud?.RefreshAll();
        }

        private void ResolveReferences()
        {
            if (Player == null) Player = FindAnyObjectByType<FirstPersonController>();
            if (MegaTower == null) MegaTower = FindAnyObjectByType<MegaTangleTower>();
            if (Hud == null) Hud = FindAnyObjectByType<GameHudAndShell>();
            if (StreetLamps == null || StreetLamps.Length == 0)
                StreetLamps = FindObjectsByType<StreetLampController>();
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

            if (State == GameState.ShopPaused)
            {
                if (kb.digit1Key.wasPressedThisFrame) TryUpgradeToolTier();
                else if (kb.digit2Key.wasPressedThisFrame) TryUpgradeMagnet();
                else if (kb.digit3Key.wasPressedThisFrame) TryUpgradeValue();
                else if (kb.digit4Key.wasPressedThisFrame) TryBuyDrone();
            }
            else if (State == GameState.TowerCleared)
            {
                if (kb.rKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)
                    SummonNextTower();
            }
        }

        public void StartGame()
        {
            ResolveReferences();
            if (MegaTower != null && (MegaTower.TotalStrands == 0 || MegaTower.IsCleared))
                MegaTower.GenerateTower(Profile.TowerRank);

            ApplyAllVisualProgression();
            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_defaultSpawnPos, 0f, -14f);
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

        public void OnStrandRipped(Vector3 worldPos, Color wireColor)
        {
            Profile.TotalWiresCleared++;
            if (MegaTower != null && MegaTower.IsCleared && State == GameState.Playing)
            {
                HandleTowerCleared();
            }
        }

        public void CollectSpool(long baseCoinValue)
        {
            long gained = Math.Max(1L, (long)Mathf.RoundToInt(baseCoinValue * GetValueMultiplier() * GetTowerMultiplier()));
            Profile.Coins += gained;
            _magnetStreak = Mathf.Min(_magnetStreak + 1, 20);
            _streakResetTimer = 0.75f;

            SynthAudio.Instance?.PlayMagnetTing(_magnetStreak);
            Hud?.PushFloatingCoin(gained);
        }

        private void HandleTowerCleared()
        {
            State = GameState.TowerCleared;
            long clearBonus = Math.Max(100L, (long)Mathf.RoundToInt(300f * Profile.TowerRank * GetValueMultiplier()));
            Profile.Coins += clearBonus;
            SaveData.Save(Profile);

            SetStreetLamps(true);
            if (Player != null) Player.SetCursorLocked(false);
            SynthAudio.Instance?.SetPausedDuck(true);
            SynthAudio.Instance?.PlayVictory();
            Hud?.ShowTowerClearBanner(clearBonus);
            Hud?.RefreshAll();
        }

        public void SummonNextTower()
        {
            Profile.TowerRank++;
            SaveData.Save(Profile);

            SetStreetLamps(false);
            if (MegaTower != null)
                MegaTower.GenerateTower(Profile.TowerRank);

            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_defaultSpawnPos, 0f, -14f);
                Player.SetCursorLocked(true);
            }
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
        }

        public void ResetSaveAndRestart()
        {
            Profile = new TangleSaveProfile();
            SaveData.Save(Profile);
            SetStreetLamps(false);
            if (MegaTower != null)
                MegaTower.GenerateTower(Profile.TowerRank);

            ApplyAllVisualProgression();
            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_defaultSpawnPos, 0f, -14f);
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
            SaveData.Save(Profile);
            Player?.SetToolTier(Profile.ToolTier);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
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
            Player?.SetToolTier(Profile.ToolTier);
            SyncDrones();
        }

        public void SyncDrones()
        {
            if (_dronesRoot == null)
            {
                var existing = GameObject.Find("UntanglerDronesRoot");
                _dronesRoot = existing != null ? existing.transform : new GameObject("UntanglerDronesRoot").transform;
            }

            if (_droneBodyMat == null)
            {
                _droneBodyMat = Palette.CreateLitMaterial("M_DroneBody", Palette.Ceramic, 0.7f, 0.2f);
                _droneEyeMat = Palette.CreateLitMaterial("M_DroneEye", Palette.AccentCyan, 0.8f, 0.2f, Palette.AccentCyan * 1.4f);
                _droneBeamMat = Palette.CreateLitMaterial("M_DroneBeam", Palette.AccentCyan, 0.8f, 0.1f, Palette.AccentCyan * 1.8f);
            }

            while (_spawnedDrones.Count < Profile.DroneCount)
            {
                int idx = _spawnedDrones.Count;
                var go = new GameObject($"UntanglerDrone_{idx + 1}");
                go.transform.SetParent(_dronesRoot, false);
                Vector3 center = MegaTower != null ? MegaTower.transform.position : Vector3.zero;
                go.transform.position = center + new Vector3(Mathf.Cos(idx) * 7f, 4f + idx * 0.6f, Mathf.Sin(idx) * 7f);

                var drone = go.AddComponent<UntanglerDrone>();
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

        private void SetStreetLamps(bool lit)
        {
            if (StreetLamps == null) return;
            foreach (var lamp in StreetLamps)
            {
                if (lamp != null) lamp.SetLit(lit);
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

        public float GetTowerMultiplier()
        {
            return Mathf.Pow(2.5f, Mathf.Max(0, Profile.TowerRank - 1));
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
