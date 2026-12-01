using UnityEngine;
using UnityEngine.InputSystem;

namespace TangleUntangler
{
    public enum GameState
    {
        Title,
        Playing,
        ShopPaused,
        FactoryVictory
    }

    /// <summary>
    /// Central controller for Pencil Factory Incremental:
    /// - Goal: Craft &amp; sharpen 1,000,000 pencils across 4 progression phases
    /// - 5 Crafting Stages: Lead Kiln -> Sawmill Slats -> Sandwich Press -> Paint &amp; Sharpen -> Box &amp; Truck Dispatch
    /// - 3 Upgrade Branches + 5 Lead Formulas (HB / 2B-6B / 2H / Color / 50x Diamond!)
    /// </summary>
    public class GameLoop : MonoBehaviour
    {
        public static GameLoop Instance { get; private set; }

        public const long GoalPencils = 1_000_000L;
        public const int MaxSharpenerTier = 6;
        public const int MaxStabilityLevel = 5;
        public const int MaxGrooveLevel = 3;
        public const int MaxKilnSpeedLevel = 4;

        [Header("Scene References")]
        public FirstPersonController Player;
        public GameHudAndShell Hud;
        public SplineConveyorSystem Conveyor;
        public FactoryStation[] Stations;

        public GameState State { get; private set; } = GameState.Title;
        public PencilFactoryProfile Profile { get; private set; } = new PencilFactoryProfile();

        private static readonly string[] SharpenerNames =
        {
            "Dao rọc giấy",
            "Đồ chuốt nhựa mini",
            "Đồ chuốt quay tay",
            "Máy khoan lưỡi gọt",
            "Máy gọt điện 10 lỗ",
            "Cổng Laser gọt tức thì"
        };
        private static readonly long[] SharpenerCosts = { 0, 90, 450, 1800, 7500, 35000 };
        private static readonly long[] StabilityCosts = { 0, 75, 280, 950, 3200 };

        private static readonly string[] RecipeNames =
        {
            "HB Tiêu chuẩn (50/50)",
            "2B/6B Mỹ thuật (80/20)",
            "2H Kỹ thuật (20/80)",
            "Bút chì màu (Cầu vồng)",
            "Lõi Kim Cương (Cần Laser!)"
        };
        private static readonly float[] RecipeValueMult = { 1.0f, 3.5f, 2.0f, 5.0f, 50.0f };

        private readonly Vector3 _spawnPos = new Vector3(0f, 1.08f, -3.4f);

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
            Player?.SetToolTier(Profile.SharpenerTier);

            State = GameState.Title;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_spawnPos, 0f, -6f);
                Player.SetCursorLocked(false);
            }
            SynthAudio.Instance?.SetPausedDuck(true);
            Hud?.RefreshAll();
        }

        private void ResolveReferences()
        {
            if (Player == null) Player = FindAnyObjectByType<FirstPersonController>();
            if (Hud == null) Hud = FindAnyObjectByType<GameHudAndShell>();
            if (Conveyor == null) Conveyor = FindAnyObjectByType<SplineConveyorSystem>();
            if (Stations == null || Stations.Length == 0)
                Stations = FindObjectsByType<FactoryStation>();
        }

        private void Update()
        {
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
                if (kb.qKey.wasPressedThisFrame)
                    CycleRecipe(1);
            }
            else if (State == GameState.ShopPaused)
            {
                if (kb.digit1Key.wasPressedThisFrame) TryUpgradeSharpener();
                else if (kb.digit2Key.wasPressedThisFrame) TryUpgradeStability();
                else if (kb.digit3Key.wasPressedThisFrame) TryUpgradeMachineryStep();
                else if (kb.digit4Key.wasPressedThisFrame) TryUpgradeAutomationStep();
            }
            else if (State == GameState.FactoryVictory)
            {
                if (kb.rKey.wasPressedThisFrame)
                    ResetSaveAndRestart();
            }
        }

        public void StartGame()
        {
            ResolveReferences();
            Player?.SetToolTier(Profile.SharpenerTier);
            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_spawnPos, 0f, -6f);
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

        public void ResetSaveAndRestart()
        {
            Profile = new PencilFactoryProfile();
            SaveData.Save(Profile);
            Player?.SetToolTier(Profile.SharpenerTier);
            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_spawnPos, 0f, -6f);
                Player.SetCursorLocked(true);
            }
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public bool CanSharpenCurrentRecipe(out string reason)
        {
            if (Profile.RawPencils <= 0)
            {
                reason = "Hết bút chì thô! Lại Thùng Hàng hoặc Bàn Ghép [E] để lấy thêm!";
                return false;
            }
            if ((PencilRecipe)Profile.ActiveRecipe == PencilRecipe.Diamond && Profile.SharpenerTier < 6)
            {
                reason = "Lõi Kim Cương cần Cổng Laser Cấp 6 mới gọt được! Bấm [Q] để đổi công thức!";
                return false;
            }
            reason = null;
            return true;
        }

        public bool CompleteManualSharpenedPencil()
        {
            if (Profile.RawPencils <= 0) return false;
            Profile.RawPencils--;
            Profile.SharpenedLoose++;
            // Auto-pack into 12-pencil Carton Boxes cleanly!
            while (Profile.SharpenedLoose >= 12)
            {
                Profile.SharpenedLoose -= 12;
                Profile.PackedBoxes++;
                SynthAudio.Instance?.PlayBoxCash();
            }
            Hud?.RefreshAll();
            return true;
        }

        public void InteractWithStation(FactoryStation st)
        {
            if (st == null) return;
            switch (st.Type)
            {
                case StationType.RawImportCrate:
                    ImportRawPencils();
                    st.TriggerActionPulse();
                    break;

                case StationType.PackingTruckBay:
                    int shipped = DispatchTruck(false);
                    if (shipped > 0)
                        st.TriggerActionPulse(Palette.AccentGreen);
                    else
                        Hud?.ShowToast("Cần ít nhất 12 cây đã gọt (1 hộp) hoặc gọt thêm để xuất xe tải!", Palette.AccentAmber);
                    break;

                case StationType.SawmillStation:
                    if (!Profile.SawmillUnlocked)
                    {
                        Hud?.ShowToast("Xưởng Xẻ Gỗ chưa mở! Bấm [B] để mở khóa ($180).", Palette.AccentAmber);
                        return;
                    }
                    int slats = GetGroovesPerSlat() / 4; // 2 -> 4 -> 8 slats batch
                    Profile.WoodSlats += slats;
                    SynthAudio.Instance?.PlaySawmillZing();
                    st.TriggerActionPulse(Palette.CedarShaving);
                    Hud?.ShowToast($"+{slats} Tấm Ván Xẻ Rãnh ({GetGroovesPerSlat()} rãnh/ván)!", Palette.AccentGreen);
                    break;

                case StationType.SandwichPressStation:
                    if (!Profile.SawmillUnlocked)
                    {
                        Hud?.ShowToast("Cần mở Xưởng Mộc [B] trước khi ghép bánh mì kẹp!", Palette.AccentAmber);
                        return;
                    }
                    if (Profile.WoodSlats < 2)
                    {
                        Hud?.ShowToast("Cần 2 Tấm Ván rãnh! Tới Máy Xẻ Gỗ [E] trước.", Palette.AccentAmber);
                        return;
                    }
                    int neededLeads = GetGroovesPerSlat();
                    if (Profile.KilnUnlocked && Profile.LeadSticks < neededLeads)
                    {
                        Hud?.ShowToast($"Thiếu ruột chì ({Profile.LeadSticks}/{neededLeads})! Tới Lò Nung [E] để ép thêm.", Palette.AccentAmber);
                        return;
                    }
                    Profile.WoodSlats -= 2;
                    if (Profile.KilnUnlocked) Profile.LeadSticks -= neededLeads;
                    Profile.RawPencils += neededLeads;
                    SynthAudio.Instance?.PlayLeadClack();
                    SynthAudio.Instance?.PlayPressHiss();
                    st.TriggerActionPulse(Palette.CedarWood);
                    Hud?.ShowToast($"ÉP BÁNH MÌ KẸP -> +{neededLeads} Bút Chì Thô!", Palette.AccentCyan);
                    break;

                case StationType.LeadKilnStation:
                    if (!Profile.KilnUnlocked)
                    {
                        Hud?.ShowToast("Mỏ Than & Lò Nung chưa mở! Bấm [B] để mở khóa ($950).", Palette.AccentAmber);
                        return;
                    }
                    int batchLeads = 16 * Profile.KilnSpeedLevel;
                    Profile.LeadSticks += batchLeads;
                    SynthAudio.Instance?.PlayPressHiss();
                    st.TriggerActionPulse(Palette.KilnOrange);
                    Hud?.ShowToast($"+{batchLeads} Ruột Chì {GetRecipeName(Profile.ActiveRecipe)} từ Lò 1000°C!", Palette.KilnOrange);
                    break;
            }
            SaveData.Save(Profile);
            Hud?.RefreshAll();
        }

        public void ImportRawPencils()
        {
            const long crateCost = 15;
            if (Profile.Coins >= crateCost)
            {
                Profile.Coins -= crateCost;
                Profile.RawPencils += 12;
                SynthAudio.Instance?.PlayBoxCash();
                Hud?.ShowToast("Nhập +12 Bút Chì Thô (-$15)!", Palette.AccentCyan);
            }
            else
            {
                // Starter grace bundle so a broke player never gets softlocked
                Profile.RawPencils += 12;
                SynthAudio.Instance?.PlayUiClick();
                Hud?.ShowToast("Nhận hỗ trợ +12 Bút Chì Thô miễn phí!", Palette.AccentGreen);
            }
        }

        public int DispatchTruck(bool isAuto)
        {
            // Allow shipping full cartons (12) + convert any remaining loose pencils into partial value if player clicks bay manually
            int boxes = Profile.PackedBoxes;
            int looseCount = (!isAuto && boxes == 0) ? Profile.SharpenedLoose : 0;
            int totalUnits = boxes * 12 + looseCount;
            if (totalUnits <= 0) return 0;

            Profile.PackedBoxes = 0;
            if (looseCount > 0) Profile.SharpenedLoose = 0;

            long earned = CalculateSaleValue(totalUnits);
            Profile.Coins += earned;
            Profile.TotalPencilsShipped += totalUnits;

            SynthAudio.Instance?.PlayTruckHonk();
            SynthAudio.Instance?.PlayBoxCash();
            Conveyor?.TriggerTruckDepartureVisual();
            Hud?.PushFloatingCoin(earned);
            Hud?.ShowToast($"XUẤT XE TẢI +{totalUnits} BÚT CHÌ -> +${FormatCoins(earned)}!", Palette.AccentGreen);

            CheckVictory();
            SaveData.Save(Profile);
            Hud?.RefreshAll();
            return totalUnits;
        }

        public void OnConveyorPencilCompleted()
        {
            // High-throughput spline line produces finished pencils directly toward packing!
            int yield = GetGroovesPerSlat() / 2; // 4 -> 8 -> 16 per spline pass
            Profile.SharpenedLoose += yield;
            if (Profile.RobotPackerUnlocked)
                AutoPackFromPipeline();
            else
                Hud?.RefreshAll();
        }

        public void AutoPackFromPipeline()
        {
            while (Profile.SharpenedLoose >= 12)
            {
                Profile.SharpenedLoose -= 12;
                Profile.PackedBoxes++;
            }
        }

        public long CalculateSaleValue(int pencilCount)
        {
            float recipeMult = RecipeValueMult[Mathf.Clamp(Profile.ActiveRecipe, 0, RecipeValueMult.Length - 1)];
            float paintMult = Profile.PaintBoothUnlocked ? 1.75f : 1.0f;
            float basePerPencil = 4.0f; // 12-pack HB = $48 -> fast rewarding early loop!
            return System.Math.Max(1L, (long)Mathf.RoundToInt(pencilCount * basePerPencil * recipeMult * paintMult));
        }

        private void CheckVictory()
        {
            if (Profile.TotalPencilsShipped >= GoalPencils && State == GameState.Playing)
            {
                State = GameState.FactoryVictory;
                Player?.SetCursorLocked(false);
                SynthAudio.Instance?.SetPausedDuck(true);
                SynthAudio.Instance?.PlayVictory();
            }
        }

        public void CycleRecipe(int delta)
        {
            int maxAllowed = Profile.KilnUnlocked ? 4 : 0;
            if (maxAllowed == 0)
            {
                Hud?.ShowToast("Mở Mỏ Than & Lò Nung ($950) để pha các công thức 2B/6B/2H/Màu/Kim Cương!", Palette.AccentAmber);
                return;
            }
            int next = Profile.ActiveRecipe + delta;
            if (next < 0) next = maxAllowed;
            if (next > maxAllowed) next = 0;
            Profile.ActiveRecipe = next;
            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.ShowToast($"Công thức: {GetRecipeName(Profile.ActiveRecipe)} (x{RecipeValueMult[Profile.ActiveRecipe]:0.#})", Palette.AccentCyan);
            Hud?.RefreshAll();
        }

        // --- Upgrade Actions ---
        public bool TryUpgradeSharpener()
        {
            if (Profile.SharpenerTier >= MaxSharpenerTier) return false;
            long cost = SharpenerCosts[Profile.SharpenerTier];
            if (Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            Profile.SharpenerTier++;
            SaveData.Save(Profile);
            Player?.SetToolTier(Profile.SharpenerTier);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public bool TryUpgradeStability()
        {
            if (Profile.StabilityLevel >= MaxStabilityLevel) return false;
            long cost = StabilityCosts[Profile.StabilityLevel];
            if (Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            Profile.StabilityLevel++;
            SaveData.Save(Profile);
            Player?.RefreshSweetSpotZones();
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public bool TryUpgradeMachineryStep()
        {
            long cost = GetNextMachineryCost(out string _);
            if (cost <= 0 || Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            if (!Profile.SawmillUnlocked) Profile.SawmillUnlocked = true;
            else if (Profile.GrooveCountLevel < MaxGrooveLevel) Profile.GrooveCountLevel++;
            else if (!Profile.KilnUnlocked) Profile.KilnUnlocked = true;
            else if (!Profile.PaintBoothUnlocked) Profile.PaintBoothUnlocked = true;
            else if (Profile.KilnSpeedLevel < MaxKilnSpeedLevel) Profile.KilnSpeedLevel++;

            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public bool TryUpgradeAutomationStep()
        {
            long cost = GetNextAutomationCost(out string _);
            if (cost <= 0 || Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            if (!Profile.ConveyorsUnlocked) Profile.ConveyorsUnlocked = true;
            else if (!Profile.RobotPackerUnlocked) Profile.RobotPackerUnlocked = true;
            else if (!Profile.AutoTruckUnlocked) Profile.AutoTruckUnlocked = true;

            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public long GetNextSharpenerCost() => Profile.SharpenerTier >= MaxSharpenerTier ? 0 : SharpenerCosts[Profile.SharpenerTier];
        public long GetNextStabilityCost() => Profile.StabilityLevel >= MaxStabilityLevel ? 0 : StabilityCosts[Profile.StabilityLevel];

        public long GetNextMachineryCost(out string label)
        {
            if (!Profile.SawmillUnlocked) { label = "Mở Xưởng Xẻ Gỗ & Bàn Ghép Sandwich"; return 180; }
            if (Profile.GrooveCountLevel < MaxGrooveLevel)
            {
                int nextG = Profile.GrooveCountLevel == 1 ? 16 : 32;
                label = $"Nâng Máy Phay lên {nextG} Rãnh/Ván";
                return Profile.GrooveCountLevel == 1 ? 520 : 2400;
            }
            if (!Profile.KilnUnlocked) { label = "Mở Mỏ Than & Lò Nung 1000°C (5 Công thức!)"; return 950; }
            if (!Profile.PaintBoothUnlocked) { label = "Mở Buồng Phun Sơn Tĩnh Điện (x1.75 Giá)"; return 3600; }
            if (Profile.KilnSpeedLevel < MaxKilnSpeedLevel) { label = $"Tăng tốc Lò Nung Cấp {Profile.KilnSpeedLevel + 1}/4"; return 1800 * Profile.KilnSpeedLevel; }
            label = "Toàn bộ dây chuyền đã ĐẠT TỐI ĐA!";
            return 0;
        }

        public long GetNextAutomationCost(out string label)
        {
            if (!Profile.ConveyorsUnlocked) { label = "Lắp Băng Chuyền Spline Tự Động"; return 4800; }
            if (!Profile.RobotPackerUnlocked) { label = "Cánh Tay Robot Tự Đóng Hộp"; return 14000; }
            if (!Profile.AutoTruckUnlocked) { label = "Xe Tải Tự Hành (Xuất hàng mỗi 10s)"; return 32000; }
            label = "Siêu Nhà Máy Tự Động Hóa 100%!";
            return 0;
        }

        public int GetCurrentPhase()
        {
            if (Profile.ConveyorsUnlocked) return 4;
            if (Profile.KilnUnlocked) return 3;
            if (Profile.SawmillUnlocked) return 2;
            return 1;
        }

        public int GetGroovesPerSlat() => Profile.GrooveCountLevel switch { 1 => 8, 2 => 16, _ => 32 };
        public string GetSharpenerName(int tier) => SharpenerNames[Mathf.Clamp(tier - 1, 0, SharpenerNames.Length - 1)];
        public string GetRecipeName(int idx) => RecipeNames[Mathf.Clamp(idx, 0, RecipeNames.Length - 1)];

        public static string FormatCoins(long amount)
        {
            if (amount >= 1_000_000_000L) return (amount / 1_000_000_000f).ToString("0.00") + "B";
            if (amount >= 1_000_000L) return (amount / 1_000_000f).ToString("0.00") + "M";
            if (amount >= 10_000L) return (amount / 1_000f).ToString("0.0") + "K";
            return amount.ToString("N0");
        }
    }
}
