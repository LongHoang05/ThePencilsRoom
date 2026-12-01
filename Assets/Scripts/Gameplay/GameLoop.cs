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

    public struct ContractSpec
    {
        public int Chapter;
        public string ClientName;
        public PencilRecipe RequiredRecipe;
        public int RequiredCount;
        public long RewardCoins;
        public long DebtCut;
        public float TimeLimitSeconds;
        public string CompletionStoryTitle;
        public string CompletionStoryBody;
    }

    /// <summary>
    /// Central controller for Pencil Factory Incremental:
    /// - Full Narrative Campaign: Save Grandpa's empty workshop from MegaPen Corp debt across 4 Chapters!
    /// - 3-Tier Underground Graphite Cave + Golden Forest + Grandpa's Lore Scrolls + Timed Client Orders!
    /// - Goal: Beat MegaPen Corp &amp; scale to 1,000,000 automated pencils!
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
        public CustomerCounterSystem Customers;
        public FactoryStation[] Stations;
        public GameObject BenchLogsVisual;
        public GameObject BenchOreVisual;
        public GameObject BenchRawPencilsVisual;
        public GameObject DroppedLogTemplate;
        public GameObject DroppedOreTemplate;
        public GameObject AutoLoggerVisual;
        public GameObject AutoMinerVisual;

        public GameState State { get; private set; } = GameState.Title;
        public PencilFactoryProfile Profile { get; private set; } = new PencilFactoryProfile();

        public bool IsStoryPopupOpen { get; private set; }
        public bool IsOrderBoardOpen { get; private set; }
        public string ActiveStoryTitle { get; private set; }
        public string ActiveStoryBody { get; private set; }
        public float AutoMachineProgress01 => (Profile.SawmillUnlocked || Profile.KilnUnlocked || Profile.PressUnlocked)
            ? Mathf.Clamp01(1f - _autoMachineTimer / 2.2f)
            : 0f;

        private static readonly ContractSpec[] StoryContracts =
        {
            new ContractSpec
            {
                Chapter = 1, ClientName = "Nhóm Học Sinh Xóm Rừng", RequiredRecipe = PencilRecipe.HB,
                RequiredCount = 4, RewardCoins = 40, DebtCut = 400, TimeLimitSeconds = 0f,
                CompletionStoryTitle = "ĐƠN ĐẦU TIÊN THÀNH CÔNG!",
                CompletionStoryBody = "Mấy đứa nhỏ rất thích những cây bút gỗ tuyết tùng thơm phức! Nhưng tay sai của tập đoàn MegaPen vừa ghé nhạo báng:\n\"Kho rỗng tuếch vậy mà đòi trả nợ $5.000 à?\"\n\nMẹo: Bấm [B] mua ngay Máy Xẻ Gỗ ($25) để xưởng bắt đầu tự động!"
            },
            new ContractSpec
            {
                Chapter = 1, ClientName = "Kỳ Thu Nợ #1 (MegaPen)", RequiredRecipe = PencilRecipe.HB,
                RequiredCount = 8, RewardCoins = 95, DebtCut = 800, TimeLimitSeconds = 0f,
                CompletionStoryTitle = "CHƯƠNG 2: LỜI THÁCH THỨC CỦA HỌA SĨ",
                CompletionStoryBody = "Mày đã nộp đủ tiền giữ xưởng kỳ đầu! Tên đại diện MegaPen bắt đầu lo lắng và tung tin phá giá bút HB.\n\nMay thay, Họa Sĩ Đường Phố Minh vừa đặt lô bút 2B/6B Mỹ thuật giá cao gấp 3.5 lần! Hãy mua Lò Nung ($75), Máy Ép ($140) & mở Công Thức ($280) trong [B]!"
            },
            new ContractSpec
            {
                Chapter = 2, ClientName = "Họa Sĩ Đường Phố Minh", RequiredRecipe = PencilRecipe.Art6B,
                RequiredCount = 12, RewardCoins = 240, DebtCut = 1000, TimeLimitSeconds = 0f,
                CompletionStoryTitle = "TIẾNG LÀNH ĐỒN XA!",
                CompletionStoryBody = "Những nét chì 6B siêu mịn đã chinh phục giới họa sĩ! Kiến Trúc Sư Thành Phố vừa gửi đơn đặt hàng bút kỹ thuật 2H.\n\nNhắn nhủ từ bảng tin: Sâu bên trong Hang Than Chì có tiếng vọng lạ — hãy thử mang Xẻng xuống khám phá các vách đá nứt!"
            },
            new ContractSpec
            {
                Chapter = 2, ClientName = "Kiến Trúc Sư Khó Tính", RequiredRecipe = PencilRecipe.Tech2H,
                RequiredCount = 16, RewardCoins = 420, DebtCut = 1100, TimeLimitSeconds = 0f,
                CompletionStoryTitle = "CHƯƠNG 3: BÍ ẨN HANG SÂU & ĐƠN GẤP!",
                CompletionStoryBody = "MegaPen hoảng loạn thật sự! Chúng ép Trường Nghệ Thuật hủy hợp đồng với mày trừ khi mày giao kịp 24 cây Bút Màu Cầu Vồng trong 150 giây!\n\nHãy phá Vách Đá Tầng 2 trong Hang Than Chì ($90 hoặc Xẻng Lv.2) để khai thác Mạch Khoáng Màu Cầu Vồng!"
            },
            new ContractSpec
            {
                Chapter = 3, ClientName = "Trường Nghệ Thuật (ĐƠN GẤP!)", RequiredRecipe = PencilRecipe.Color,
                RequiredCount = 24, RewardCoins = 950, DebtCut = 1200, TimeLimitSeconds = 150f,
                CompletionStoryTitle = "CHƯƠNG 4: BÍ MẬT LÕI KIM CƯƠNG!",
                CompletionStoryBody = "MegaPen thua đau khi đơn hàng Bút Cầu Vồng kịp giờ từng giây! Nay chỉ còn khoản nợ cuối cùng.\n\nNhà Sưu Tầm Bí Ẩn trả $5.000 cho 12 cây Bút Lõi Kim Cương. Hãy phá Vách Đá Tầng 3 ở đáy hang, mở Cổng Laser Cấp 6 để giải mã di sản cuối cùng của Ông Nội!"
            },
            new ContractSpec
            {
                Chapter = 4, ClientName = "Nhà Sưu Tầm Bí Ẩn (CHUNG KẾT)", RequiredRecipe = PencilRecipe.Diamond,
                RequiredCount = 12, RewardCoins = 5000, DebtCut = 2000, TimeLimitSeconds = 0f,
                CompletionStoryTitle = "ĐÁNH BẠI MEGAPEN — CỨU XƯỞNG THÀNH CÔNG!",
                CompletionStoryBody = "12 cây Bút Chì Lõi Kim Cương rực sáng khiến cả thành phố chấn động! Khoản nợ $5.000 được xóa sạch — MegaPen Corp rút lui hoàn toàn khỏi khu rừng!\n\nBây giờ xưởng hoàn toàn thuộc về bạn. Tiếp tục tự động hóa dây chuyền để chinh phục cột mốc 1.000.000 Bút Chì!"
            }
        };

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
        private int _deepMineCounter;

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
            if (BenchLogsVisual != null) BenchLogsVisual.SetActive(Profile.WoodLogs > 0 || Profile.WoodSlats > 0);
            if (BenchOreVisual != null) BenchOreVisual.SetActive(Profile.LeadOre > 0 || Profile.LeadSticks > 0);
            if (BenchRawPencilsVisual != null) BenchRawPencilsVisual.SetActive(Profile.RawPencils > 0);
        }

        private void ResolveReferences()
        {
            if (Player == null) Player = FindAnyObjectByType<FirstPersonController>();
            if (Hud == null) Hud = FindAnyObjectByType<GameHudAndShell>();
            if (Conveyor == null) Conveyor = FindAnyObjectByType<SplineConveyorSystem>();
            if (Customers == null) Customers = FindAnyObjectByType<CustomerCounterSystem>();
            if (Stations == null || Stations.Length == 0)
                Stations = FindObjectsByType<FactoryStation>();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb == null) return;

            if (State == GameState.Playing && IsStoryPopupOpen)
            {
                if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                    DismissStoryPopup();
                return;
            }

            if (State == GameState.Playing && IsOrderBoardOpen)
            {
                if (kb.oKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                    CloseOrderBoard();
                else if (kb.digit1Key.wasPressedThisFrame) SelectOrderSlot(0);
                else if (kb.digit2Key.wasPressedThisFrame) SelectOrderSlot(1);
                else if (kb.digit3Key.wasPressedThisFrame) SelectOrderSlot(2);
                return;
            }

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
                if (kb.oKey.wasPressedThisFrame)
                {
                    OpenOrderBoard();
                    return;
                }

                UpdateContractTimer();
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

        private void UpdateContractTimer()
        {
            var c = GetCurrentContract();
            if (c.TimeLimitSeconds <= 0f) return;

            if (Profile.ContractTimer <= 0f)
                Profile.ContractTimer = c.TimeLimitSeconds;

            Profile.ContractTimer -= Time.deltaTime;
            if (Profile.ContractTimer <= 0f)
            {
                Profile.ContractTimer = c.TimeLimitSeconds;
                Profile.ContractProgress = 0;
                SynthAudio.Instance?.PlayTipSnap();
                Hud?.ShowToast("Hết giờ đơn gấp! MegaPen ép hủy lô hàng — Gia hạn lại 150s, cố lên!", Palette.AccentRed);
                Hud?.RefreshAll();
            }
        }

        public void ShowStoryPopup(string title, string body)
        {
            ActiveStoryTitle = title;
            ActiveStoryBody = body;
            IsStoryPopupOpen = true;
            if (Player != null) Player.SetCursorLocked(false);
            SynthAudio.Instance?.PlayStoryChime();
            Hud?.RefreshAll();
        }

        public void DismissStoryPopup()
        {
            IsStoryPopupOpen = false;
            if (State == GameState.Playing && Player != null)
                Player.SetCursorLocked(true);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public void ContinueFreeplayAfterStory()
        {
            State = GameState.Playing;
            IsStoryPopupOpen = false;
            if (Player != null) Player.SetCursorLocked(true);
            SynthAudio.Instance?.SetPausedDuck(false);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public bool IsLoreNoteCollected(int index) => index switch
        {
            0 => Profile.LoreNote0Found,
            1 => Profile.LoreNote1Found,
            2 => Profile.LoreNote2Found,
            _ => false
        };

        public void OpenOrderBoard()
        {
            if (State != GameState.Playing) return;
            IsOrderBoardOpen = true;
            if (Player != null) Player.SetCursorLocked(false);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public void CloseOrderBoard()
        {
            IsOrderBoardOpen = false;
            if (State == GameState.Playing && Player != null)
                Player.SetCursorLocked(true);
            SynthAudio.Instance?.PlayUiClick();
            Hud?.RefreshAll();
        }

        public void SelectOrderSlot(int slot)
        {
            slot = Mathf.Clamp(slot, 0, 2);
            var opt = GetContractOption(slot);
            if (!CanSelectRecipe(opt.RequiredRecipe))
            {
                Hud?.ShowToast($"Cần mở khóa {GetRecipeName((int)opt.RequiredRecipe)} trước (Mua Công Thức [B] / Phá Hang)!", Palette.AccentAmber);
                return;
            }
            if (Profile.ActiveOrderSlot != slot)
            {
                Profile.ActiveOrderSlot = slot;
                Profile.ContractProgress = 0;
                Profile.ContractTimer = opt.TimeLimitSeconds;
            }
            Profile.ActiveRecipe = (int)opt.RequiredRecipe;
            SaveData.Save(Profile);
            Hud?.ShowToast($"Đã nhận: {opt.ClientName} ({GetRecipeName((int)opt.RequiredRecipe)})!", Palette.AccentCyan);
            CloseOrderBoard();
        }

        public ContractSpec GetContractOption(int slot)
        {
            ContractSpec baseSpec;
            if (Profile.ContractIndex < StoryContracts.Length)
            {
                baseSpec = StoryContracts[Profile.ContractIndex];
            }
            else
            {
                int tier = Profile.ContractIndex - StoryContracts.Length + 1;
                PencilRecipe rec = (PencilRecipe)(tier % 5);
                baseSpec = new ContractSpec
                {
                    Chapter = 5,
                    ClientName = $"Đơn Xuất Khẩu #{tier}",
                    RequiredRecipe = rec,
                    RequiredCount = 12 * (2 + tier),
                    RewardCoins = 800 * tier,
                    DebtCut = 0,
                    TimeLimitSeconds = 0f,
                    CompletionStoryTitle = $"HOÀN THÀNH ĐƠN XUẤT KHẨU #{tier}!",
                    CompletionStoryBody = "Dây chuyền Siêu Nhà Máy đang vươn tầm thế giới! Tiếp tục hướng tới mốc 1.000.000 Bút Chì!"
                };
            }

            if (slot == 1)
            {
                // Rush Challenge Order: time-limited, x2.5 coins & debt cut!
                return new ContractSpec
                {
                    Chapter = baseSpec.Chapter,
                    ClientName = $"[GẤP x2.5] {baseSpec.ClientName}",
                    RequiredRecipe = baseSpec.RequiredRecipe,
                    RequiredCount = Mathf.Max(4, Mathf.RoundToInt(baseSpec.RequiredCount * 1.25f)),
                    RewardCoins = Mathf.RoundToInt(baseSpec.RewardCoins * 2.5f),
                    DebtCut = Mathf.RoundToInt(baseSpec.DebtCut * 2.5f),
                    TimeLimitSeconds = baseSpec.TimeLimitSeconds > 0f ? baseSpec.TimeLimitSeconds : 110f,
                    CompletionStoryTitle = baseSpec.CompletionStoryTitle,
                    CompletionStoryBody = baseSpec.CompletionStoryBody
                };
            }

            if (slot == 2)
            {
                // Rare Specialty Market Order: shifts recipe higher for +60% coins
                PencilRecipe specRec = Profile.CaveTier3Unlocked
                    ? PencilRecipe.Diamond
                    : (Profile.CaveTier2Unlocked ? PencilRecipe.Color : (Profile.FormulasUnlocked ? PencilRecipe.Art6B : PencilRecipe.Tech2H));
                return new ContractSpec
                {
                    Chapter = baseSpec.Chapter,
                    ClientName = $"[THỊ TRƯỜNG HIẾM +60%] {GetRecipeName((int)specRec)}",
                    RequiredRecipe = specRec,
                    RequiredCount = Mathf.Max(4, Mathf.RoundToInt(baseSpec.RequiredCount * 0.85f)),
                    RewardCoins = Mathf.RoundToInt(baseSpec.RewardCoins * 1.6f),
                    DebtCut = Mathf.RoundToInt(baseSpec.DebtCut * 1.35f),
                    TimeLimitSeconds = 0f,
                    CompletionStoryTitle = baseSpec.CompletionStoryTitle,
                    CompletionStoryBody = baseSpec.CompletionStoryBody
                };
            }

            // Slot 0: Standard Safe Order (force no timer so Slot 0 is always safe!)
            var safe = baseSpec;
            safe.TimeLimitSeconds = 0f;
            return safe;
        }

        public ContractSpec GetCurrentContract()
        {
            return GetContractOption(Profile.ActiveOrderSlot);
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
            if (Profile.TotalPencilsShipped == 0 && Profile.ContractIndex == 0 && Profile.Coins == 0)
            {
                ShowStoryPopup(
                    "CHƯƠNG 1: DI SẢN CĂN KHO TRỐNG",
                    "Ông nội để lại cho bạn căn kho cũ này cùng tờ giấy đòi nợ $5.000 từ tập đoàn MegaPen Corp!\n\n• Bước 1: Ra Cửa Sau chặt Cây Tuyết Tùng [1] rồi vác gỗ về.\n• Bước 2: Đi vào Hang Than Chì ở rìa rừng xúc than [2] mang về.\n• Bước 3: Chế tác trên Bàn Thủ Công -> Gọt bút [3] -> Bán lấy tiền mua Máy Tự Động và cứu lấy xưởng!"
                );
            }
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
            IsStoryPopupOpen = false;
            foreach (var d in FindObjectsByType<DroppedResource>())
                if (d != null && d.gameObject.activeInHierarchy && !d.gameObject.name.Contains("Template"))
                    Destroy(d.gameObject);
            if (Stations != null)
            {
                foreach (var st in Stations)
                    st?.ResetVisualState();
            }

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

        public int GetMaxCarry() => Profile.CarryCapacityLevel * 5; // 5 -> 10 -> 15 -> 20 -> 25!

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
            var rec = (PencilRecipe)Profile.ActiveRecipe;
            if (rec == PencilRecipe.Color && !Profile.CaveTier2Unlocked)
            {
                reason = "Công thức Màu Cầu Vồng cần phá Vách Đá Tầng 2 trong Hang Than Chì!";
                return false;
            }
            if (rec == PencilRecipe.Diamond)
            {
                if (!Profile.CaveTier3Unlocked)
                {
                    reason = "Lõi Kim Cương cần phá Vách Đá Tầng 3 ở đáy Hang Than Chì!";
                    return false;
                }
                if (Profile.SharpenerTier < 6)
                {
                    reason = "Lõi Kim Cương cần Cổng Laser Cấp 6 mới gọt được! Bấm [Q] để đổi công thức!";
                    return false;
                }
            }
            reason = null;
            return true;
        }

        public bool CompleteManualSharpenedPencil(float qualityMult = 1.0f)
        {
            return CompleteManualSharpenedBatch(1, qualityMult) > 0;
        }

        public int CompleteManualSharpenedBatch(int requestedBatch, float qualityMult = 1.0f)
        {
            if (Profile.RawPencils <= 0) return 0;
            int actual = Mathf.Min(Mathf.Max(1, requestedBatch), Profile.RawPencils);
            Profile.RawPencils -= actual;
            Profile.SharpenedLoose += actual;
            Profile.QualityTrackCount += actual;
            Profile.QualityTrackSum += actual * Mathf.Clamp(qualityMult, 0.55f, 3.0f);

            // Auto-pack into 12-pencil Carton Boxes cleanly!
            while (Profile.SharpenedLoose >= 12)
            {
                Profile.SharpenedLoose -= 12;
                Profile.PackedBoxes++;
                SynthAudio.Instance?.PlayBoxCash();
            }
            Hud?.RefreshAll();
            return actual;
        }

        public void InteractWithStation(FactoryStation st)
        {
            if (st == null) return;
            switch (st.Type)
            {
                case StationType.CedarTree:
                case StationType.GoldenCedarTree:
                    if (st.IsTreeFelled)
                    {
                        Hud?.ShowToast("Cây vừa đốn hạ đang mọc lại... hãy chặt cây bên cạnh!", Palette.AccentAmber);
                        return;
                    }
                    bool isGoldTree = st.Type == StationType.GoldenCedarTree;
                    bool felled = st.RegisterTreeChopHit();
                    int baseDrop = isGoldTree ? 2 : 1;
                    int dropCount = felled ? (baseDrop + Profile.GatherToolLevel * (isGoldTree ? 2 : 1)) : baseDrop;
                    SpawnDropBurst(ResourceKind.WoodLog, st.transform.position + Vector3.up * 0.4f, dropCount);
                    if (felled) SynthAudio.Instance?.PlayTreeFall();
                    else SynthAudio.Instance?.PlayWoodChop();
                    Hud?.ShowToast(
                        felled ? $"ĐỔ CÂY! Rơi {dropCount} khúc Gỗ — Nhặt vác về Kho!" : $"Chặt rơi {dropCount} khúc Gỗ (Lại nhặt vác về!)",
                        Palette.CedarShaving);
                    break;

                case StationType.LeadOrePile:
                case StationType.ColorOrePile:
                case StationType.DiamondOrePile:
                    if (st.Type == StationType.ColorOrePile && !Profile.CaveTier2Unlocked)
                    {
                        Hud?.ShowToast("Cần phá Vách Đá Tầng 2 trước!", Palette.AccentAmber);
                        return;
                    }
                    if (st.Type == StationType.DiamondOrePile && !Profile.CaveTier3Unlocked)
                    {
                        Hud?.ShowToast("Cần phá Vách Đá Tầng 3 trước!", Palette.AccentAmber);
                        return;
                    }
                    int tierMult = st.Type == StationType.DiamondOrePile ? 4 : (st.Type == StationType.ColorOrePile ? 2 : 1);
                    int room = Mathf.Max(0, GetMaxCarry() - Profile.CarriedOre);
                    int scoopGain = Mathf.Min(Profile.GatherToolLevel * tierMult, room);
                    if (scoopGain > 0)
                    {
                        Profile.CarriedOre += scoopGain;
                        SynthAudio.Instance?.PlayOreScoop();
                        st.TriggerActionPulse(st.Type == StationType.DiamondOrePile ? Palette.PencilDiamond : Palette.LeadGraphite);
                        Hud?.ShowToast($"Xúc {Profile.CarriedOre}/{GetMaxCarry()} Than/Khoáng lên Xẻng — Đem về Kho!", Palette.AccentCyan);
                    }
                    else
                    {
                        SpawnDropBurst(ResourceKind.LeadOre, st.transform.position + Vector3.up * 0.3f, 1);
                        SynthAudio.Instance?.PlayOreScoop();
                        st.TriggerActionPulse(Palette.LeadGraphite);
                        Hud?.ShowToast($"Xẻng đã đầy ({Profile.CarriedOre}/{GetMaxCarry()})! Hãy xúc về Kho trước!", Palette.AccentAmber);
                    }
                    if (tierMult >= 2)
                    {
                        _deepMineCounter++;
                        if (_deepMineCounter % 5 == 0)
                        {
                            Player?.TriggerCameraShake(0.10f, 0.40f);
                            SynthAudio.Instance?.PlayCaveBlast();
                            Hud?.ShowToast("RẦM! Hang sâu đang rung chấn — mang khoáng về nhanh!", Palette.AccentAmber);
                        }
                    }
                    break;

                case StationType.CaveBarrierTier2:
                    if (Profile.CaveTier2Unlocked) return;
                    if (Profile.GatherToolLevel >= 2 || Profile.Coins >= 90)
                    {
                        if (Profile.GatherToolLevel < 2) Profile.Coins -= 90;
                        Profile.CaveTier2Unlocked = true;
                        SynthAudio.Instance?.PlayCaveBlast();
                        Player?.TriggerCameraShake(0.20f, 0.55f);
                        st.gameObject.SetActive(false);
                        Hud?.ShowToast("BÙM! Đã thông vào Hang Tầng 2 — Khai thác Khoáng Màu Cầu Vồng!", Palette.AccentGreen);
                    }
                    else
                    {
                        Hud?.ShowToast("Vách đá cứng Tầng 2! Cần nâng Xẻng Lv.2 hoặc $90 thuốc nổ!", Palette.AccentAmber);
                        return;
                    }
                    break;

                case StationType.CaveBarrierTier3:
                    if (Profile.CaveTier3Unlocked) return;
                    if (!Profile.CaveTier2Unlocked)
                    {
                        Hud?.ShowToast("Phải mở Vách Đá Tầng 2 trước!", Palette.AccentAmber);
                        return;
                    }
                    if (Profile.GatherToolLevel >= 3 || Profile.Coins >= 300)
                    {
                        if (Profile.GatherToolLevel < 3) Profile.Coins -= 300;
                        Profile.CaveTier3Unlocked = true;
                        SynthAudio.Instance?.PlayCaveBlast();
                        Player?.TriggerCameraShake(0.25f, 0.65f);
                        st.gameObject.SetActive(false);
                        Hud?.ShowToast("BÙM! Đã tới Đáy Hang Tầng 3 — Mạch Lõi Kim Cương Cổ!", Palette.PencilDiamond);
                    }
                    else
                    {
                        Hud?.ShowToast("Vách đá Kim Cương Tầng 3! Cần nâng Xẻng Lv.3 hoặc $300 thuốc nổ!", Palette.AccentAmber);
                        return;
                    }
                    break;

                case StationType.LoreNote:
                    CollectLoreNote(st.MetaIndex);
                    st.gameObject.SetActive(false);
                    break;

                case StationType.OrderBoard:
                    OpenOrderBoard();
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
                    if (Customers != null && Customers.HasWaitingCustomer && (Profile.PackedBoxes > 0 || Profile.SharpenedLoose > 0))
                    {
                        int served = Customers.TryServeCustomer(this);
                        if (served > 0)
                        {
                            SynthAudio.Instance?.PlayBoxCash();
                            st.TriggerActionPulse(Palette.AccentGreen);
                            Hud?.ShowToast($"KHÁCH MUA +{served} BÚT TẠI QUẦY (+25% Tip!)", Palette.AccentGreen);
                            AdvanceContractOnDelivery(served, (PencilRecipe)Profile.ActiveRecipe);
                            CheckVictory();
                            break;
                        }
                    }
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
            if (Profile.QualityTrackCount > 0)
            {
                int remaining = Mathf.Max(0, Profile.QualityTrackCount - totalUnits);
                float avgQ = Profile.QualityTrackSum / Profile.QualityTrackCount;
                Profile.QualityTrackCount = remaining;
                Profile.QualityTrackSum = remaining * avgQ;
            }

            SynthAudio.Instance?.PlayTruckHonk();
            SynthAudio.Instance?.PlayBoxCash();
            Conveyor?.TriggerTruckDepartureVisual();
            Hud?.PushFloatingCoin(earned);
            Hud?.ShowToast($"BÁN +{totalUnits} BÚT CHÌ -> +${FormatCoins(earned)}!", Palette.AccentGreen);

            AdvanceContractOnDelivery(totalUnits, (PencilRecipe)Profile.ActiveRecipe);
            CheckVictory();
            SaveData.Save(Profile);
            Hud?.RefreshAll();
            return totalUnits;
        }

        private void CollectLoreNote(int idx)
        {
            if (IsLoreNoteCollected(idx)) return;
            long bonus = idx switch { 0 => 50, 1 => 150, _ => 400 };
            Profile.Coins += bonus;
            if (idx == 0) Profile.LoreNote0Found = true;
            else if (idx == 1) Profile.LoreNote1Found = true;
            else Profile.LoreNote2Found = true;

            string title = idx switch
            {
                0 => $"NHẬT KÝ ÔNG NỘI #1 (NHẶT +${bonus})",
                1 => $"NHẬT KÝ ÔNG NỘI #2 (NHẶT +${bonus})",
                _ => $"NHẬT KÝ CUỐI CỦA ÔNG NỘI (NHẶT +${bonus})"
            };
            string body = idx switch
            {
                0 => "\"Ngày 12: Cánh rừng Tuyết Tùng sau kho ẩn chứa vài cây Cổ Thụ Vàng ở rìa sâu. Gỗ của chúng thơm và đặc gấp bội gỗ thường — bí quyết làm nên cây Bút Chì Vàng!\"",
                1 => "\"Ngày 28: Bên trong Hang Than Chì có 3 tầng đá cổ. MegaPen từng đòi mua đứt mỏ này để chôn vùi bí mật mạch Khoáng Màu, nhưng ta đã gài thuốc nổ chặn sâu lại...\"",
                _ => "\"Ngày 45: Dưới đáy Tầng 3 là mạch Kim Cương Cổ! Chỉ có Cổng Laser Cấp 6 mới gọt được lõi tinh thể này. Ai làm được 12 cây bút Kim Cương sẽ vĩnh viễn đánh bại MegaPen!\""
            };
            ShowStoryPopup(title, body);
        }

        private void AdvanceContractOnDelivery(int shippedCount, PencilRecipe deliveredRecipe)
        {
            var c = GetCurrentContract();
            if (deliveredRecipe != c.RequiredRecipe) return;

            Profile.ContractProgress += shippedCount;
            if (Profile.ContractProgress >= c.RequiredCount)
            {
                Profile.ContractProgress = 0;
                Profile.ContractIndex++;
                Profile.Coins += c.RewardCoins;
                Profile.DebtRemaining = System.Math.Max(0L, Profile.DebtRemaining - c.DebtCut);
                Profile.Reputation += 100;

                var next = GetCurrentContract();
                Profile.StoryChapter = next.Chapter;
                Profile.ContractTimer = next.TimeLimitSeconds;

                if (Profile.ContractIndex == StoryContracts.Length)
                    Profile.StoryWon = true;

                Hud?.PushFloatingCoin(c.RewardCoins);
                ShowStoryPopup(c.CompletionStoryTitle, c.CompletionStoryBody + $"\n\nThưởng Hợp Đồng: +${FormatCoins(c.RewardCoins)} | Nợ MegaPen còn: ${FormatCoins(Profile.DebtRemaining)}");
            }
        }

        public void OnConveyorPencilCompleted()
        {
            if (Profile.RawPencils <= 0) return;
            int batch = Mathf.Min(Profile.RawPencils, GetShellsPerLog());
            Profile.RawPencils -= batch;
            Profile.SharpenedLoose += batch;
            Profile.QualityTrackCount += batch;
            Profile.QualityTrackSum += batch * 1.0f;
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
            float qualityMult = Profile.QualityTrackCount > 0
                ? Mathf.Clamp(Profile.QualityTrackSum / Profile.QualityTrackCount, 0.60f, 2.80f)
                : 1.0f;
            float basePerPencil = 5.0f;
            float baseTotal = pencilCount * basePerPencil * recipeMult * paintMult * qualityMult;
            float boxBonus = packedBoxes * 12 * basePerPencil * recipeMult * paintMult * qualityMult * 0.25f;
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

        public bool CanSelectRecipe(PencilRecipe r) => r switch
        {
            PencilRecipe.HB => true,
            PencilRecipe.Art6B => Profile.FormulasUnlocked,
            PencilRecipe.Tech2H => Profile.FormulasUnlocked,
            PencilRecipe.Color => Profile.FormulasUnlocked && Profile.CaveTier2Unlocked,
            PencilRecipe.Diamond => Profile.FormulasUnlocked && Profile.CaveTier3Unlocked,
            _ => false
        };

        public void CycleRecipe(int delta)
        {
            if (!Profile.FormulasUnlocked)
            {
                Hud?.ShowToast("Mở Công Thức Ruột Chì ($280) trong Cửa Hàng [B] để pha 2B/2H/Màu/Kim Cương!", Palette.AccentAmber);
                return;
            }
            int next = Profile.ActiveRecipe;
            for (int step = 0; step < 5; step++)
            {
                next += delta;
                if (next < 0) next = 4;
                if (next > 4) next = 0;
                if (CanSelectRecipe((PencilRecipe)next)) break;
            }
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
            string compass = "";
            StationType targetType = StationType.CedarTree;

            if (p.CarriedLogs > 0 || p.CarriedOre > 0) targetType = StationType.ManualCraftBench;
            else if (p.PackedBoxes > 0 || p.SharpenedLoose > 0) targetType = StationType.PackingTruckBay;
            else if (p.RawPencils > 0) targetType = StationType.SharpeningBench;
            else if (p.WoodSlats > 0 && p.LeadSticks > 0) targetType = StationType.ManualCraftBench;
            else if (p.WoodSlats == 0 && p.WoodLogs == 0) targetType = StationType.CedarTree;
            else if (p.WoodSlats == 0 && p.WoodLogs > 0) targetType = StationType.ManualCraftBench;
            else if (p.LeadSticks == 0 && p.LeadOre == 0) targetType = StationType.LeadOrePile;
            else if (p.LeadSticks == 0 && p.LeadOre > 0) targetType = StationType.ManualCraftBench;

            if (Player != null && Stations != null)
            {
                FactoryStation nearest = null;
                float bestDist = float.MaxValue;
                Vector3 pPos = Player.transform.position;
                foreach (var st in Stations)
                {
                    if (st == null || !st.gameObject.activeInHierarchy || st.Type != targetType || st.IsTreeFelled) continue;
                    float d = Vector3.Distance(pPos, st.transform.position);
                    if (d < bestDist) { bestDist = d; nearest = st; }
                }
                if (nearest != null)
                {
                    Vector3 dir = nearest.transform.position - pPos; dir.y = 0f;
                    float angle = Vector3.SignedAngle(Player.transform.forward, dir.normalized, Vector3.up);
                    string arrow = Mathf.Abs(angle) < 35f ? "Thẳng" : (angle >= 35f && angle < 135f ? "Phải" : (angle <= -35f && angle > -135f ? "Trái" : "Sau"));
                    compass = $" [{arrow} {Mathf.RoundToInt(bestDist)}m]";
                }
            }

            if (p.CarriedLogs > 0 || p.CarriedOre > 0)
                return $"ĐANG VÁC ({p.CarriedLogs} Gỗ, {p.CarriedOre} Than) — Mang về Bàn Chế Tác{compass}";
            if (p.TotalPencilsShipped == 0)
            {
                if (p.PackedBoxes > 0 || p.SharpenedLoose > 0)
                    return $"BƯỚC CUỐI: Tới Quầy Xuất Hàng [E / Click] bán lấy tiền!{compass}";
                if (p.RawPencils > 0)
                    return "BƯỚC 6: Giữ Chuột Trái [3] để gọt Bút Chì Thô (Canh Vùng Xanh!)";
                if (p.WoodSlats > 0 && p.LeadSticks > 0)
                    return $"BƯỚC 5: Bấm [E] tại Bàn Thủ Công để ghép Vỏ + Ruột -> Bút Chì!{compass}";
                if (p.WoodSlats == 0 && p.WoodLogs == 0)
                    return $"BƯỚC 1: Ra Cửa Sau chặt Cây Tuyết Tùng [1] -> Nhặt gỗ về Kho!{compass}";
                if (p.WoodSlats == 0 && p.WoodLogs > 0)
                    return $"BƯỚC 2: Bấm [E] tại Bàn Thủ Công để bào Gỗ -> Vỏ Gỗ!{compass}";
                if (p.LeadSticks == 0 && p.LeadOre == 0)
                    return $"BƯỚC 3: Vào Hang Than Chì (gần rừng sau kho) xúc Than [2]!{compass}";
                if (p.LeadSticks == 0 && p.LeadOre > 0)
                    return $"BƯỚC 4: Bấm [E] tại Bàn Thủ Công để nắn Than -> Ruột Chì!{compass}";
            }
            return $"KHO: Gỗ({p.WoodLogs})->Vỏ({p.WoodSlats}) + Than({p.LeadOre})->Ruột({p.LeadSticks}) | Thô:{p.RawPencils} | [O] Đơn hàng{compass}";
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
