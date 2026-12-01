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
        public GameObject DroppedLogTemplate;
        public GameObject DroppedOreTemplate;
        public GameObject AutoLoggerVisual;
        public GameObject AutoMinerVisual;

        public GameState State { get; private set; } = GameState.Title;
        public PencilFactoryProfile Profile { get; private set; } = new PencilFactoryProfile();

        private static readonly long[] GatherCosts = { 0, 30, 110, 360, 1100 };
        private static readonly string[] SharpenerNames =
        {
            "Dao rọc giấy",
            "Đồ chuốt nhựa mini",
            "Đồ chuốt quay tay",
            "Máy khoan lưỡi gọt",
            "Máy gọt điện 10 lỗ",
            "Cổng Laser gọt tức thì"
        };
        private static readonly long[] SharpenerCosts = { 0, 55, 220, 900, 3600, 16000 };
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

        private readonly Vector3 _spawnPos = new Vector3(-1.5f, 1.08f, -5.2f);
        private float _autoMachineTimer;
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
                Player.InitializeAtSpawn(_spawnPos, 8f, -4f);
                Player.SetHandToolMode(HandToolMode.WoodAxe);
                Player.SetCursorLocked(false);
            }
            SyncMachineAndBotVisuals();
            SynthAudio.Instance?.SetPausedDuck(true);
            Hud?.RefreshAll();
        }

        private void SyncMachineAndBotVisuals()
        {
            if (AutoLoggerVisual != null) AutoLoggerVisual.SetActive(Profile.AutoGatherUnlocked);
            if (AutoMinerVisual != null) AutoMinerVisual.SetActive(Profile.AutoGatherUnlocked);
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

                SyncMachineAndBotVisuals();
                StepFactoryAutomationTick();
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

        private void StepFactoryAutomationTick()
        {
            if (Profile.AutoGatherUnlocked)
            {
                _autoGatherTimer -= Time.deltaTime;
                if (_autoGatherTimer <= 0f)
                {
                    _autoGatherTimer = 2.2f;
                    Profile.WoodLogs += Profile.GatherToolLevel;
                    Profile.LeadOre += Profile.GatherToolLevel;
                    Hud?.RefreshAll();
                }
            }

            if (Profile.SawmillUnlocked || Profile.KilnUnlocked || Profile.PressUnlocked)
            {
                _autoMachineTimer -= Time.deltaTime;
                if (_autoMachineTimer <= 0f)
                {
                    _autoMachineTimer = 2.2f;
                    bool changed = false;

                    if (Profile.SawmillUnlocked && Profile.WoodLogs > 0)
                    {
                        Profile.WoodLogs--;
                        Profile.WoodSlats += GetShellsPerLog();
                        FindStation(StationType.SawmillStation)?.TriggerActionPulse(Palette.CedarShaving);
                        changed = true;
                    }
                    if (Profile.KilnUnlocked && Profile.LeadOre > 0)
                    {
                        Profile.LeadOre--;
                        Profile.LeadSticks += GetLeadsPerOre();
                        FindStation(StationType.LeadKilnStation)?.TriggerActionPulse(Palette.KilnOrange);
                        changed = true;
                    }
                    if (Profile.PressUnlocked && Profile.WoodSlats > 0 && Profile.LeadSticks > 0)
                    {
                        Profile.WoodSlats--;
                        Profile.LeadSticks--;
                        Profile.RawPencils += GetShellsPerLog();
                        FindStation(StationType.SandwichPressStation)?.TriggerActionPulse(Palette.CedarWood);
                        changed = true;
                    }
                    if (changed) Hud?.RefreshAll();
                }
            }
        }

        private FactoryStation FindStation(StationType t)
        {
            if (Stations == null) return null;
            foreach (var s in Stations)
                if (s != null && s.Type == t) return s;
            return null;
        }

        public void StartGame()
        {
            ResolveReferences();
            Player?.SetToolTier(Profile.SharpenerTier);
            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_spawnPos, 8f, -4f);
                Player.SetHandToolMode(HandToolMode.WoodAxe);
                Player.SetCursorLocked(true);
            }
            SyncMachineAndBotVisuals();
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
            // Clear any leftover dropped pickups in the scene
            foreach (var d in FindObjectsByType<DroppedResource>())
                if (d != null && d.gameObject.activeInHierarchy && !d.gameObject.name.Contains("Template"))
                    Destroy(d.gameObject);

            Player?.SetToolTier(Profile.SharpenerTier);
            State = GameState.Playing;
            if (Player != null)
            {
                Player.InitializeAtSpawn(_spawnPos, 8f, -4f);
                Player.SetHandToolMode(HandToolMode.WoodAxe);
                Player.SetCursorLocked(true);
            }
            SyncMachineAndBotVisuals();
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public int GetMaxCarry() => 4 + (Profile.CarryCapacityLevel - 1) * 4;

        public bool CanCarryMore(ResourceKind kind) => kind switch
        {
            ResourceKind.WoodLog => Profile.CarriedLogs < GetMaxCarry(),
            ResourceKind.LeadOre => Profile.CarriedOre < GetMaxCarry(),
            _ => false
        };

        public bool TryCollectDroppedResource(ResourceKind kind, int amount)
        {
            int max = GetMaxCarry();
            if (kind == ResourceKind.WoodLog)
            {
                if (Profile.CarriedLogs >= max) return false;
                Profile.CarriedLogs = Mathf.Min(max, Profile.CarriedLogs + amount);
                SynthAudio.Instance?.PlayUiClick();
                Hud?.ShowToast($"Đã vác {Profile.CarriedLogs}/{max} Gỗ Tuyết Tùng (Mang vào Kho!)", Palette.CedarShaving);
            }
            else
            {
                if (Profile.CarriedOre >= max) return false;
                Profile.CarriedOre = Mathf.Min(max, Profile.CarriedOre + amount);
                SynthAudio.Instance?.PlayUiClick();
                Hud?.ShowToast($"Đang xúc {Profile.CarriedOre}/{max} Than Chì (Mang vào Kho!)", Palette.AccentCyan);
            }
            Hud?.RefreshAll();
            return true;
        }

        public void DepositCarriedResources()
        {
            if (Profile.CarriedLogs <= 0 && Profile.CarriedOre <= 0) return;
            int logs = Profile.CarriedLogs;
            int ore = Profile.CarriedOre;
            Profile.WoodLogs += logs;
            Profile.LeadOre += ore;
            Profile.CarriedLogs = 0;
            Profile.CarriedOre = 0;
            SynthAudio.Instance?.PlayBoxCash();

            string msg = (logs > 0 && ore > 0)
                ? $"Cất vào Kho: +{logs} Gỗ, +{ore} Than Chì!"
                : (logs > 0 ? $"Cất vào Kho: +{logs} Gỗ Tuyết Tùng!" : $"Đổ vào Kho: +{ore} Than Chì!");
            Hud?.ShowToast(msg, Palette.AccentGreen);
            SaveData.Save(Profile);
            Hud?.RefreshAll();
        }

        public void SpawnDropBurst(ResourceKind kind, Vector3 origin, int count)
        {
            GameObject template = kind == ResourceKind.WoodLog ? DroppedLogTemplate : DroppedOreTemplate;
            for (int i = 0; i < count; i++)
            {
                GameObject go;
                if (template != null)
                {
                    go = Instantiate(template);
                    go.SetActive(true);
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    go.transform.localScale = kind == ResourceKind.WoodLog ? new Vector3(0.55f, 0.22f, 0.22f) : Vector3.one * 0.25f;
                }
                go.name = kind == ResourceKind.WoodLog ? "DroppedWoodLog" : "DroppedLeadOre";
                go.transform.position = origin + new Vector3(Random.Range(-0.4f, 0.4f), 0.7f, Random.Range(-0.4f, 0.4f));

                if (go.GetComponent<Collider>() == null)
                {
                    var bc = go.AddComponent<BoxCollider>();
                    bc.size = new Vector3(0.6f, 0.45f, 0.6f);
                }
                var dr = go.GetComponent<DroppedResource>() ?? go.AddComponent<DroppedResource>();
                dr.Kind = kind;
                dr.Amount = 1;

                float ang = Random.Range(0f, Mathf.PI * 2f);
                float spd = Random.Range(1.8f, 3.4f);
                dr.Launch(new Vector3(Mathf.Cos(ang) * spd, Random.Range(3.2f, 4.8f), Mathf.Sin(ang) * spd));
            }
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
                    int dropCount = felled ? (1 + Profile.GatherToolLevel) : 1;
                    SpawnDropBurst(ResourceKind.WoodLog, st.transform.position + Vector3.up * 0.4f, dropCount);
                    if (felled) SynthAudio.Instance?.PlayTreeFall();
                    else SynthAudio.Instance?.PlayWoodChop();
                    Hud?.ShowToast(
                        felled ? $"ĐỔ CÂY! Rơi {dropCount} khúc Gỗ — Nhặt vác về Kho!" : $"Chặt rơi {dropCount} khúc Gỗ (Lại nhặt vác về!)",
                        Palette.CedarShaving);
                    break;

                case StationType.LeadOrePile:
                    int room = Mathf.Max(0, GetMaxCarry() - Profile.CarriedOre);
                    int scoopGain = Mathf.Min(Profile.GatherToolLevel, room);
                    if (scoopGain > 0)
                    {
                        Profile.CarriedOre += scoopGain;
                        SynthAudio.Instance?.PlayOreScoop();
                        st.TriggerActionPulse(Palette.LeadGraphite);
                        Hud?.ShowToast($"Xúc {Profile.CarriedOre}/{GetMaxCarry()} Than Chì lên Xẻng — Đem về Kho!", Palette.AccentCyan);
                    }
                    else
                    {
                        // Shovel full: knock ore chunk onto cave floor & remind to carry back
                        SpawnDropBurst(ResourceKind.LeadOre, st.transform.position + Vector3.up * 0.3f, 1);
                        SynthAudio.Instance?.PlayOreScoop();
                        st.TriggerActionPulse(Palette.LeadGraphite);
                        Hud?.ShowToast($"Xẻng đã đầy ({Profile.CarriedOre}/{GetMaxCarry()})! Hãy xúc về Kho trước!", Palette.AccentAmber);
                    }
                    break;

                case StationType.ManualCraftBench:
                    if (Profile.CarriedLogs > 0 || Profile.CarriedOre > 0)
                        DepositCarriedResources();

                    if (Profile.WoodSlats > 0 && Profile.LeadSticks > 0)
                    {
                        Profile.WoodSlats -= 1;
                        Profile.LeadSticks -= 1;
                        int crafted = GetShellsPerLog();
                        Profile.RawPencils += crafted;
                        SynthAudio.Instance?.PlayLeadClack();
                        SynthAudio.Instance?.PlayPressHiss();
                        st.TriggerActionPulse(Palette.CedarWood);
                        Hud?.ShowToast($"GHÉP THỦ CÔNG -> +{crafted} Bút Chì Thô! Giữ Chuột Trái [3] để gọt!", Palette.AccentCyan);
                    }
                    else if (Profile.WoodLogs > 0)
                    {
                        Profile.WoodLogs -= 1;
                        int shells = GetShellsPerLog();
                        Profile.WoodSlats += shells;
                        SynthAudio.Instance?.PlaySawmillZing();
                        st.TriggerActionPulse(Palette.CedarShaving);
                        Hud?.ShowToast($"BÀO VỎ THỦ CÔNG -> +{shells} Vỏ Gỗ!", Palette.AccentGreen);
                    }
                    else if (Profile.LeadOre > 0)
                    {
                        Profile.LeadOre -= 1;
                        int leads = GetLeadsPerOre();
                        Profile.LeadSticks += leads;
                        SynthAudio.Instance?.PlayPressHiss();
                        st.TriggerActionPulse(Palette.KilnOrange);
                        Hud?.ShowToast($"NẮN RUỘT THỦ CÔNG -> +{leads} Ruột Chì!", Palette.KilnOrange);
                    }
                    else
                    {
                        Hud?.ShowToast("Kho trống! Ra Cửa Sau chặt Gỗ vác về hoặc vào Hang xúc Than Chì!", Palette.AccentAmber);
                        return;
                    }
                    break;

                case StationType.SawmillStation:
                    if (!Profile.SawmillUnlocked)
                    {
                        Hud?.ShowToast("Chưa mua Máy Xẻ Gỗ! Bấm [B] để mua ($25) cho xưởng tự động.", Palette.AccentAmber);
                        return;
                    }
                    if (Profile.CarriedLogs > 0 || Profile.CarriedOre > 0)
                        DepositCarriedResources();
                    if (Profile.WoodLogs <= 0)
                    {
                        Hud?.ShowToast("Chưa có Gỗ trong Kho! Ra Cửa Sau chặt cây vác gỗ về!", Palette.AccentAmber);
                        return;
                    }
                    Profile.WoodLogs -= 1;
                    int madeShells = GetShellsPerLog();
                    Profile.WoodSlats += madeShells;
                    SynthAudio.Instance?.PlaySawmillZing();
                    st.TriggerActionPulse(Palette.CedarShaving);
                    Hud?.ShowToast($"MÁY XẺ GỖ -> +{madeShells} Vỏ Gỗ!", Palette.AccentGreen);
                    break;

                case StationType.LeadKilnStation:
                    if (!Profile.KilnUnlocked)
                    {
                        Hud?.ShowToast("Chưa mua Lò Đúc Chì! Bấm [B] để mua ($75).", Palette.AccentAmber);
                        return;
                    }
                    if (Profile.CarriedLogs > 0 || Profile.CarriedOre > 0)
                        DepositCarriedResources();
                    if (Profile.LeadOre <= 0)
                    {
                        Hud?.ShowToast("Chưa có Than Chì trong Kho! Vào Hang Than xúc về!", Palette.AccentAmber);
                        return;
                    }
                    Profile.LeadOre -= 1;
                    int madeLeads = GetLeadsPerOre();
                    Profile.LeadSticks += madeLeads;
                    SynthAudio.Instance?.PlayPressHiss();
                    st.TriggerActionPulse(Palette.KilnOrange);
                    Hud?.ShowToast($"LÒ ĐÚC -> +{madeLeads} Ruột Chì {GetRecipeName(Profile.ActiveRecipe)}!", Palette.KilnOrange);
                    break;

                case StationType.SandwichPressStation:
                    if (!Profile.PressUnlocked)
                    {
                        Hud?.ShowToast("Chưa mua Máy Ép Bút! Dùng Bàn Thủ Công hoặc bấm [B] mua ($140).", Palette.AccentAmber);
                        return;
                    }
                    if (Profile.WoodSlats <= 0)
                    {
                        Hud?.ShowToast("Thiếu Vỏ Gỗ! Chặt gỗ vác về để xẻ vỏ trước.", Palette.AccentAmber);
                        return;
                    }
                    if (Profile.LeadSticks <= 0)
                    {
                        Hud?.ShowToast("Thiếu Ruột Chì! Xúc than trong hang về đúc ruột trước.", Palette.AccentAmber);
                        return;
                    }
                    Profile.WoodSlats -= 1;
                    Profile.LeadSticks -= 1;
                    int craftedPencils = GetShellsPerLog();
                    Profile.RawPencils += craftedPencils;
                    SynthAudio.Instance?.PlayLeadClack();
                    SynthAudio.Instance?.PlayPressHiss();
                    st.TriggerActionPulse(Palette.CedarWood);
                    Hud?.ShowToast($"MÁY ÉP BÚT -> +{craftedPencils} Bút Chì Thô!", Palette.AccentCyan);
                    break;

                case StationType.PackingTruckBay:
                    int shipped = DispatchTruck(false);
                    if (shipped > 0)
                        st.TriggerActionPulse(Palette.AccentGreen);
                    else
                        Hud?.ShowToast("Chưa có bút đã gọt! Hãy gọt bút chì thô rồi mới bán.", Palette.AccentAmber);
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
            if (Profile.RawPencils <= 0) return;
            int batch = Mathf.Min(Profile.RawPencils, GetShellsPerLog());
            Profile.RawPencils -= batch;
            Profile.SharpenedLoose += batch;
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
            Profile.CarryCapacityLevel = Profile.GatherToolLevel;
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
            if (!Profile.SawmillUnlocked) Profile.SawmillUnlocked = true;
            else if (!Profile.KilnUnlocked) Profile.KilnUnlocked = true;
            else if (!Profile.PressUnlocked) Profile.PressUnlocked = true;
            else if (!Profile.FormulasUnlocked) Profile.FormulasUnlocked = true;
            else if (Profile.GrooveCountLevel < MaxGrooveLevel)
            {
                Profile.GrooveCountLevel++;
                if (Profile.KilnSpeedLevel < MaxKilnSpeedLevel) Profile.KilnSpeedLevel++;
            }
            else if (!Profile.PaintBoothUnlocked) Profile.PaintBoothUnlocked = true;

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
            else if (!Profile.AutoGatherUnlocked) Profile.AutoGatherUnlocked = true;
            else if (!Profile.RobotPackerUnlocked) Profile.RobotPackerUnlocked = true;
            else if (!Profile.AutoTruckUnlocked) Profile.AutoTruckUnlocked = true;

            SyncMachineAndBotVisuals();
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
            if (!Profile.SawmillUnlocked) { label = "Mua Máy Xẻ Vỏ Gỗ Tự Động (Đặt vào xưởng)"; return 25; }
            if (!Profile.KilnUnlocked) { label = "Mua Lò Đúc Ruột Chì 1000°C (Tự nung than chì)"; return 75; }
            if (!Profile.PressUnlocked) { label = "Mua Máy Ép Bút Thủy Lực Tự Động"; return 140; }
            if (!Profile.FormulasUnlocked) { label = "Mở 5 Công Thức Ruột (2B / 2H / Màu / Kim Cương x50!)"; return 280; }
            if (Profile.GrooveCountLevel < MaxGrooveLevel)
            {
                int nextYield = Profile.GrooveCountLevel == 1 ? 8 : 16;
                label = $"Nâng Cấp Máy Xẻ, Lò & Máy Ép ({nextYield} bút/lần)";
                return Profile.GrooveCountLevel == 1 ? 420 : 1400;
            }
            if (!Profile.PaintBoothUnlocked) { label = "Mua Buồng Phun Sơn Tĩnh Điện (x1.75 Giá bán)"; return 2200; }
            label = "Toàn bộ máy móc chế tác đã TỐI ĐA!";
            return 0;
        }

        public long GetNextAutomationCost(out string label)
        {
            if (!Profile.ConveyorsUnlocked) { label = "Mua Băng Chuyền Tự Động Gọt Bút Chì"; return 420; }
            if (!Profile.AutoGatherUnlocked) { label = "Thuê Thợ Máy Tự Chặt Gỗ & Xúc Than Trong Hang"; return 950; }
            if (!Profile.RobotPackerUnlocked) { label = "Mua Cánh Tay Robot Tự Đóng Hộp"; return 2600; }
            if (!Profile.AutoTruckUnlocked) { label = "Mua Xe Tải Tự Hành (Xuất bán mỗi 10s)"; return 6000; }
            label = "Siêu Nhà Máy Tự Động Hóa 100%!";
            return 0;
        }

        public int GetCurrentPhase()
        {
            if (Profile.ConveyorsUnlocked && Profile.AutoGatherUnlocked) return 4;
            if (Profile.PressUnlocked) return 3;
            if (Profile.SawmillUnlocked || Profile.KilnUnlocked) return 2;
            return 1;
        }

        public string GetCurrentObjectiveText()
        {
            var p = Profile;
            if (p.CarriedLogs > 0 || p.CarriedOre > 0)
                return $"ĐANG VÁC ({p.CarriedLogs} Gỗ, {p.CarriedOre} Than) — Mang về Bàn Chế Tác trong Kho!";
            if (p.TotalPencilsShipped == 0)
            {
                if (p.PackedBoxes > 0 || p.SharpenedLoose > 0)
                    return "BƯỚC CUỐI: Tới Quầy Xuất Hàng bên phải [E / Click] bán lấy tiền mua Máy!";
                if (p.RawPencils > 0)
                    return "BƯỚC 6: Giữ Chuột Trái [3] để gọt Bút Chì Thô (Canh Vùng Xanh!)";
                if (p.WoodSlats > 0 && p.LeadSticks > 0)
                    return "BƯỚC 5: Bấm [E] tại Bàn Thủ Công để ghép Vỏ + Ruột -> Bút Chì!";
                if (p.WoodSlats == 0 && p.WoodLogs == 0)
                    return "BƯỚC 1: Ra Cửa Sau chặt Cây Tuyết Tùng [1] -> Nhặt gỗ vác về Kho!";
                if (p.WoodSlats == 0 && p.WoodLogs > 0)
                    return "BƯỚC 2: Bấm [E] tại Bàn Thủ Công để bào Gỗ -> Vỏ Gỗ!";
                if (p.LeadSticks == 0 && p.LeadOre == 0)
                    return "BƯỚC 3: Vào Hang Than Chì (gần rừng sau kho) xúc Than Chì [2] về!";
                if (p.LeadSticks == 0 && p.LeadOre > 0)
                    return "BƯỚC 4: Bấm [E] tại Bàn Thủ Công để nắn Than -> Ruột Chì!";
            }
            return $"KHO: Gỗ({p.WoodLogs})->Vỏ({p.WoodSlats}) + Than({p.LeadOre})->Ruột({p.LeadSticks}) | Thô:{p.RawPencils} | Bấm [B] mua máy tự động";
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
