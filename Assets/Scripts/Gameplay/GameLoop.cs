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
        public const int MaxGatherToolLevel = 5;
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

        private static readonly long[] GatherCosts = { 0, 45, 160, 520, 1600 };
        private static readonly string[] SharpenerNames =
        {
            "Dao rọc giấy",
            "Đồ chuốt nhựa mini",
            "Đồ chuốt quay tay",
            "Máy khoan lưỡi gọt",
            "Máy gọt điện 10 lỗ",
            "Cổng Laser gọt tức thì"
        };
        private static readonly long[] SharpenerCosts = { 0, 65, 280, 1100, 4500, 22000 };
        private static readonly long[] StabilityCosts = { 0, 60, 220, 750, 2400 };

        private static readonly string[] RecipeNames =
        {
            "HB Tiêu chuẩn (50/50)",
            "2B/6B Mỹ thuật (80/20)",
            "2H Kỹ thuật (20/80)",
            "Bút chì màu (Cầu vồng)",
            "Lõi Kim Cương (Cần Laser!)"
        };
        private static readonly float[] RecipeValueMult = { 1.0f, 3.5f, 2.0f, 5.0f, 50.0f };

        private readonly Vector3 _spawnPos = new Vector3(-2.6f, 1.08f, -4.6f);
        private float _autoGatherTimer;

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
                Player.InitializeAtSpawn(_spawnPos, -48f, -4f);
                Player.SetHandToolMode(HandToolMode.WoodAxe);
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

                if (Profile.AutoGatherUnlocked)
                {
                    _autoGatherTimer -= Time.deltaTime;
                    if (_autoGatherTimer <= 0f)
                    {
                        _autoGatherTimer = 2.0f;
                        Profile.WoodLogs += Profile.GatherToolLevel;
                        Profile.LeadOre += Profile.GatherToolLevel;
                        if (Profile.ConveyorsUnlocked)
                        {
                            // Keep automated line humming
                            Profile.WoodSlats += GetShellsPerLog();
                            Profile.LeadSticks += GetLeadsPerOre();
                        }
                        Hud?.RefreshAll();
                    }
                }
            }
            else if (State == GameState.ShopPaused)
            {
                if (kb.digit1Key.wasPressedThisFrame) TryUpgradeGatherTools();
                else if (kb.digit2Key.wasPressedThisFrame) TryUpgradeSharpener();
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
                Player.InitializeAtSpawn(_spawnPos, -48f, -4f);
                Player.SetHandToolMode(HandToolMode.WoodAxe);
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
                Player.InitializeAtSpawn(_spawnPos, -48f, -4f);
                Player.SetHandToolMode(HandToolMode.WoodAxe);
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
                reason = "Hết Bút Chì Thô! Hãy chặt gỗ -> làm vỏ, xúc chì -> làm ruột rồi ghép bút!";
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
                case StationType.CedarTree:
                    if (st.IsTreeFelled)
                    {
                        Hud?.ShowToast("Cây vừa đốn hạ đang mọc lại... hãy chặt cây bên cạnh!", Palette.AccentAmber);
                        return;
                    }
                    bool felled = st.RegisterTreeChopHit();
                    int woodGain = Profile.GatherToolLevel + (felled ? 2 : 0);
                    Profile.WoodLogs += woodGain;
                    if (felled) SynthAudio.Instance?.PlayTreeFall();
                    else SynthAudio.Instance?.PlayWoodChop();
                    Hud?.ShowToast(
                        felled ? $"ĐỔ CÂY! +{woodGain} Gỗ Tuyết Tùng (Đem tới Máy Xẻ Gỗ!)" : $"+{woodGain} Gỗ Tuyết Tùng",
                        Palette.CedarShaving);
                    break;

                case StationType.SawmillStation:
                    if (Profile.WoodLogs <= 0)
                    {
                        Hud?.ShowToast("Chưa có Gỗ! Dùng Rìu [1] chặt Cây Tuyết Tùng ở Sân Gỗ trước!", Palette.AccentAmber);
                        return;
                    }
                    Profile.WoodLogs -= 1;
                    int madeShells = GetShellsPerLog();
                    Profile.WoodSlats += madeShells;
                    SynthAudio.Instance?.PlaySawmillZing();
                    st.TriggerActionPulse(Palette.CedarShaving);
                    Hud?.ShowToast($"XẺ GỖ -> +{madeShells} Vỏ Gỗ Bút Chì!", Palette.AccentGreen);
                    break;

                case StationType.LeadOrePile:
                    int oreGain = Profile.GatherToolLevel;
                    Profile.LeadOre += oreGain;
                    SynthAudio.Instance?.PlayOreScoop();
                    st.TriggerActionPulse(Palette.LeadGraphite);
                    Hud?.ShowToast($"+{oreGain} Xẻng Bột Than Chì! (Đem tới Lò Đúc Ruột)", Palette.AccentCyan);
                    break;

                case StationType.LeadKilnStation:
                    if (Profile.LeadOre <= 0)
                    {
                        Hud?.ShowToast("Chưa có Bột Chì! Dùng Xẻng [2] xúc ở Bãi Than Chì trước!", Palette.AccentAmber);
                        return;
                    }
                    Profile.LeadOre -= 1;
                    int madeLeads = GetLeadsPerOre();
                    Profile.LeadSticks += madeLeads;
                    SynthAudio.Instance?.PlayPressHiss();
                    st.TriggerActionPulse(Palette.KilnOrange);
                    Hud?.ShowToast($"ĐÚC LÒ -> +{madeLeads} Ruột Chì {GetRecipeName(Profile.ActiveRecipe)}!", Palette.KilnOrange);
                    break;

                case StationType.SandwichPressStation:
                    if (Profile.WoodSlats <= 0)
                    {
                        Hud?.ShowToast("Thiếu Vỏ Gỗ! Chặt gỗ rồi xẻ ở Máy Xẻ Gỗ trước.", Palette.AccentAmber);
                        return;
                    }
                    if (Profile.LeadSticks <= 0)
                    {
                        Hud?.ShowToast("Thiếu Ruột Chì! Xúc chì rồi đúc ở Lò Nung trước.", Palette.AccentAmber);
                        return;
                    }
                    Profile.WoodSlats -= 1;
                    Profile.LeadSticks -= 1;
                    int craftedPencils = GetShellsPerLog();
                    Profile.RawPencils += craftedPencils;
                    SynthAudio.Instance?.PlayLeadClack();
                    SynthAudio.Instance?.PlayPressHiss();
                    st.TriggerActionPulse(Palette.CedarWood);
                    Hud?.ShowToast($"GHÉP VỎ + RUỘT -> +{craftedPencils} Bút Chì Thô! Hãy gọt ngay [3]!", Palette.AccentCyan);
                    break;

                case StationType.PackingTruckBay:
                    int shipped = DispatchTruck(false);
                    if (shipped > 0)
                        st.TriggerActionPulse(Palette.AccentGreen);
                    else
                        Hud?.ShowToast("Chưa có bút gọt xong! Hãy gọt bút chì thô rồi mới bán.", Palette.AccentAmber);
                    break;
            }
            SaveData.Save(Profile);
            Hud?.RefreshAll();
        }

        public int DispatchTruck(bool isAuto)
        {
            int boxes = Profile.PackedBoxes;
            int looseCount = isAuto ? 0 : Profile.SharpenedLoose;
            int totalUnits = boxes * 12 + looseCount;
            if (totalUnits <= 0) return 0;

            Profile.PackedBoxes = 0;
            if (looseCount > 0) Profile.SharpenedLoose = 0;

            long earned = CalculateSaleValue(totalUnits, boxes);
            Profile.Coins += earned;
            Profile.TotalPencilsShipped += totalUnits;

            SynthAudio.Instance?.PlayTruckHonk();
            SynthAudio.Instance?.PlayBoxCash();
            Conveyor?.TriggerTruckDepartureVisual();
            Hud?.PushFloatingCoin(earned);
            Hud?.ShowToast($"BÁN +{totalUnits} BÚT CHÌ -> +${FormatCoins(earned)}!", Palette.AccentGreen);

            CheckVictory();
            SaveData.Save(Profile);
            Hud?.RefreshAll();
            return totalUnits;
        }

        public void OnConveyorPencilCompleted()
        {
            int yield = GetShellsPerLog();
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

        public long CalculateSaleValue(int pencilCount, int packedBoxes = 0)
        {
            float recipeMult = RecipeValueMult[Mathf.Clamp(Profile.ActiveRecipe, 0, RecipeValueMult.Length - 1)];
            float paintMult = Profile.PaintBoothUnlocked ? 1.75f : 1.0f;
            float basePerPencil = 5.0f;
            float baseTotal = pencilCount * basePerPencil * recipeMult * paintMult;
            float boxBonus = packedBoxes * 12 * basePerPencil * recipeMult * paintMult * 0.25f;
            return System.Math.Max(1L, (long)Mathf.RoundToInt(baseTotal + boxBonus));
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
            if (!Profile.FormulasUnlocked)
            {
                Hud?.ShowToast("Mở Công Thức Ruột Chì ($320) trong Cửa Hàng [B] để pha 2B/2H/Màu/Kim Cương!", Palette.AccentAmber);
                return;
            }
            int next = Profile.ActiveRecipe + delta;
            if (next < 0) next = 4;
            if (next > 4) next = 0;
            Profile.ActiveRecipe = next;
            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.ShowToast($"Công thức: {GetRecipeName(Profile.ActiveRecipe)} (x{RecipeValueMult[Profile.ActiveRecipe]:0.#})", Palette.AccentCyan);
            Hud?.RefreshAll();
        }

        // --- Upgrade Actions ---
        public bool TryUpgradeGatherTools()
        {
            if (Profile.GatherToolLevel >= MaxGatherToolLevel) return false;
            long cost = GatherCosts[Profile.GatherToolLevel];
            if (Profile.Coins < cost) return false;

            Profile.Coins -= cost;
            Profile.GatherToolLevel++;
            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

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
            if (Profile.GrooveCountLevel == 1) Profile.GrooveCountLevel = 2;
            else if (!Profile.FormulasUnlocked) Profile.FormulasUnlocked = true;
            else if (Profile.KilnSpeedLevel < MaxKilnSpeedLevel) Profile.KilnSpeedLevel++;
            else if (Profile.GrooveCountLevel < MaxGrooveLevel) Profile.GrooveCountLevel = 3;
            else if (!Profile.PaintBoothUnlocked) Profile.PaintBoothUnlocked = true;
            else TryUpgradeStability();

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
            if (!Profile.AutoGatherUnlocked) Profile.AutoGatherUnlocked = true;
            else if (!Profile.ConveyorsUnlocked) Profile.ConveyorsUnlocked = true;
            else if (!Profile.RobotPackerUnlocked) Profile.RobotPackerUnlocked = true;
            else if (!Profile.AutoTruckUnlocked) Profile.AutoTruckUnlocked = true;

            SaveData.Save(Profile);
            SynthAudio.Instance?.PlayUpgradeFanfare();
            Hud?.RefreshAll();
            return true;
        }

        public long GetNextGatherCost() => Profile.GatherToolLevel >= MaxGatherToolLevel ? 0 : GatherCosts[Profile.GatherToolLevel];
        public long GetNextSharpenerCost() => Profile.SharpenerTier >= MaxSharpenerTier ? 0 : SharpenerCosts[Profile.SharpenerTier];
        public long GetNextStabilityCost() => Profile.StabilityLevel >= MaxStabilityLevel ? 0 : StabilityCosts[Profile.StabilityLevel];

        public long GetNextMachineryCost(out string label)
        {
            if (Profile.GrooveCountLevel == 1) { label = "Nâng Máy Xẻ & Bàn Ép (x2 sản lượng: 8 bút/lần)"; return 120; }
            if (!Profile.FormulasUnlocked) { label = "Mở 5 Công Thức Ruột Chì (2B / 2H / Màu / Kim Cương x50!)"; return 320; }
            if (Profile.KilnSpeedLevel < MaxKilnSpeedLevel) { label = $"Nâng Lò Đúc Ruột Cấp {Profile.KilnSpeedLevel + 1}/4 (+4 ruột/lần)"; return 450 * Profile.KilnSpeedLevel; }
            if (Profile.GrooveCountLevel < MaxGrooveLevel) { label = "Nâng Máy Xẻ & Bàn Ép Lớn (16 bút/lần)"; return 1400; }
            if (!Profile.PaintBoothUnlocked) { label = "Mở Buồng Phun Sơn Tĩnh Điện (x1.75 Giá bán)"; return 2800; }
            label = "Máy chế tác & công thức đã TỐI ĐA!";
            return 0;
        }

        public long GetNextAutomationCost(out string label)
        {
            if (!Profile.AutoGatherUnlocked) { label = "Thuê Thợ Tự Động Chặt Gỗ & Xúc Chì"; return 1800; }
            if (!Profile.ConveyorsUnlocked) { label = "Lắp Băng Chuyền Spline Tự Ép & Gọt Bút"; return 4200; }
            if (!Profile.RobotPackerUnlocked) { label = "Cánh Tay Robot Tự Đóng Hộp"; return 11000; }
            if (!Profile.AutoTruckUnlocked) { label = "Xe Tải Tự Hành (Xuất bán mỗi 10s)"; return 26000; }
            label = "Siêu Nhà Máy Tự Động Hóa 100%!";
            return 0;
        }

        public int GetCurrentPhase()
        {
            if (Profile.ConveyorsUnlocked) return 4;
            if (Profile.FormulasUnlocked) return 3;
            if (Profile.GatherToolLevel > 1 || Profile.GrooveCountLevel > 1) return 2;
            return 1;
        }

        public string GetCurrentObjectiveText()
        {
            var p = Profile;
            if (p.TotalPencilsShipped == 0)
            {
                if (p.PackedBoxes > 0 || p.SharpenedLoose > 0)
                    return "BƯỚC CUỐI: Tới Bãi Xe Tải bên phải [E / Click] để BÁN lấy tiền!";
                if (p.RawPencils > 0)
                    return "BƯỚC 6: Đem bút ra Bàn Gọt [3] (Giữ Chuột Trái gọt, canh Vùng Xanh!)";
                if (p.WoodSlats > 0 && p.LeadSticks > 0)
                    return "BƯỚC 5: Tới Bàn Ép Ghép Vỏ + Ruột [E] thành Bút Chì Thô!";
                if (p.WoodSlats == 0 && p.WoodLogs == 0)
                    return "BƯỚC 1: Dùng Rìu [1] chặt Cây Tuyết Tùng lấy Gỗ (Sân Gỗ bên trái)";
                if (p.WoodSlats == 0 && p.WoodLogs > 0)
                    return "BƯỚC 2: Đem Gỗ tới Máy Xẻ Gỗ [E] để bào thành Vỏ Gỗ";
                if (p.LeadSticks == 0 && p.LeadOre == 0)
                    return "BƯỚC 3: Dùng Xẻng [2] xúc Bột Chì ở Bãi Than Chì";
                if (p.LeadSticks == 0 && p.LeadOre > 0)
                    return "BƯỚC 4: Đem Bột Chì vào Lò Đúc [E] tạo Ruột Chì";
            }
            if (p.WoodLogs == 0 && p.WoodSlats == 0 && !p.ConveyorsUnlocked)
                return "CHU TRÌNH: Chặt Gỗ -> Xẻ Vỏ | Xúc Chì -> Đúc Ruột -> Ép Bút -> Gọt -> Bán! [B] Nâng cấp";
            return $"QUY TRÌNH: Gỗ({p.WoodLogs})->Vỏ({p.WoodSlats}) + Chì({p.LeadOre})->Ruột({p.LeadSticks}) -> Ép({p.RawPencils}) -> Gọt -> Bán";
        }

        public int GetShellsPerLog() => Profile.GrooveCountLevel switch { 1 => 4, 2 => 8, _ => 16 };
        public int GetLeadsPerOre() => 4 * Profile.KilnSpeedLevel;
        public int GetGroovesPerSlat() => GetShellsPerLog() * 2;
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
