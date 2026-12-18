using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom
{
    public enum RoomScreenState
    {
        Title,
        Playing,
        ClipboardOpen,
        LorePopup,
        Day4LetterChoice,
        BasementChoice,
        EndingReached,
        NightDream
    }

    /// <summary>
    /// Central coordinator for The Pencil Room (GDD Sections 4, 6, 7, 8, 13):
    /// - 7-Day Underground Workshop Campaign with creepy "Quản đốc" Intercom broadcasts
    /// - Full 0-100 Quality Evaluation &amp; Delivery rejection/payout rules
    /// - Space with Memory (lights flicker, locked corridor Day 6, Basement Hatch Day 7, wall knocks)
    /// - Two Playable Demo Endings: Compliance Shift Reset vs Breaking the System
    /// </summary>
    public partial class PencilRoomGameManager : MonoBehaviour
    {
        public static PencilRoomGameManager Instance { get; private set; }

        [Header("Scene References")]
        public PlayerController Player;
        public PencilRoomHud Hud;
        public Light[] CeilingFluorescents;
        public GameObject CorridorDoorLeaf;
        public GameObject BasementHatchLid;
        public GameObject GrooveMachineVisual;
        public GameObject GraphiteMachineVisual;
        public GameObject[] LorePropObjects;
        public TextMesh BenchCarvingTextMesh;
        public Transform DeliveryReturnSpawn;
        public Volume GlobalPostVolume;
        public Volume FocusModePostVolume;
        public GameObject LinhPaintingProp;
        public Light LinhMemoryLight;
        public GameObject MemoryFlowerProp;
        public Transform ExhaustFanBlades;
        public ProfessorStealthController ProfessorStealth;
        public GameObject ChaseGlueBarrelProp;
        public GameObject ChaseGluePuddleVisual;
        public GameObject ChaseGraphiteSackProp;
        public GameObject ChaseGraphiteCloudVisual;
        public GameObject BasementSonChains;
        public Light BasementBulbLight;
        public Light BasementExitLight;
        public GameObject GraphiteScoopPrefab;
        public GameObject ClayPaddlePrefab;
        public GameObject WaterLadlePrefab;
        public GameObject LeadBakingTrayPrefab;

        public bool IsPlayerHidingInArchive { get; private set; }
        public bool IsDay7ChaseActive { get; private set; }
        public bool IsChaseGlueSpilled { get; private set; }
        public bool IsChaseGraphiteThrown { get; private set; }
        public bool BasementLockedFromInside { get; private set; }
        public bool IsInBasementClimax { get; private set; }
        public bool HasSnappedPencil07 { get; private set; }
        public bool HasUnlockedSonChains { get; private set; }
        public float Pencil07SnapProgress { get; private set; }
        private Vector3 _preHidePlayerPos;
        private string _pendingArchiveNoiseReason;
        private float _pendingArchiveNoiseLoudness;
        private float _graphiteCloudTimer;
        private float _basementBangTimer;

        private ColorAdjustments _colorAdj;
        private DepthOfField _dof;
        private Vignette _vignette;

        private struct FadeSign
        {
            public TextMesh Tm;
            public Color BaseCol;
            public float MaxDist;
            public bool CheckView;
        }
        private FadeSign[] _fadeSigns;

        public RoomScreenState ScreenState { get; private set; } = RoomScreenState.Title;
        public PencilRoomProfile Profile { get; private set; }
        public bool IsGameplayActive => ScreenState == RoomScreenState.Playing
            && (CutsceneTransitionManager.Instance == null || !CutsceneTransitionManager.Instance.IsTransitioning);

        public string ActivePopupTitle { get; private set; }
        public string ActivePopupBody { get; private set; }
        public int CraftPerfectStreak { get; private set; }

        public string LastInspectSummary { get; private set; } = "";
        public string EndingTitle { get; private set; } = "";
        public string EndingBody { get; private set; } = "";
        public string DreamTitle { get; private set; } = "";
        public string DreamBody { get; private set; } = "";
        private int _pendingDreamNight = 0;

        private bool _wallKnockPlayedToday;
        private bool _day5SlipPlayed;
        private float _flickerTimer;
        public float MachinesPausedTimer { get; private set; }

        private static readonly OrderSpec[] DemoOrders =
        {
            new OrderSpec {
                OrderNumber = 1, Day = 1, CodeName = "Đơn #001 — Công nhân #07",
                RequiredCount = 2, RequiredColor = PencilColor.Natural, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.C,
                DueHour = 18f, ForbidMachines = true, NoBranding = false, RewardCredits = 180, ReputationGain = 20,
                ForemanInstruction = "Công nhân #07. Chào buổi sáng. Hôm nay là ngày đầu tiên của cậu. Giao 2 cây bút gỗ tự nhiên HB (không cần sơn hay tẩy). Làm thủ công hoàn toàn.",
                CreepyMemo = "\"Tự tay đục gỗ, nặn chì, nung lò — cảm xúc chỉ thấm khi làm bằng tay.\""
            },
            new OrderSpec {
                OrderNumber = 2, Day = 2, CodeName = "Đơn #002 — Bức vẽ vô hồn",
                RequiredCount = 3, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = true, NoBranding = false, RewardCredits = 320, ReputationGain = 35,
                ForemanInstruction = "Ngày 2: 3 cây Vàng HB, hạng B trở lên. Nếu cửa giao hàng đẩy ra giấy nháp thừa, mang vứt ngay vào Thùng Phế Liệu.",
                CreepyMemo = "\"Bức vẽ nguệch ngoạc một người phụ nữ nằm gục, nét cứng đơ, vô hồn.\""
            },
            new OrderSpec {
                OrderNumber = 3, Day = 3, CodeName = "Đơn #003 — Lời cảnh báo của #06",
                RequiredCount = 3, RequiredColor = PencilColor.Black, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 19f, ForbidMachines = true, NoBranding = true, RewardCredits = 480, ReputationGain = 45,
                ForemanInstruction = "Ngày 3: 3 cây Đen 2B, hạng B. Tuyệt đối KHÔNG chạm vào Hộp #07 đã niêm phong ở tường Đông.",
                CreepyMemo = "\"Đừng giao cây cuối. Coi chừng lão. #06\""
            },
            new OrderSpec {
                OrderNumber = 4, Day = 4, CodeName = "Đơn #004 — Phản xạ họa sĩ",
                RequiredCount = 4, RequiredColor = PencilColor.Teal, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.B,
                DueHour = 17f, ForbidMachines = true, NoBranding = false, RewardCredits = 680, ReputationGain = 60,
                ForemanInstruction = "Ngày 4: 4 cây Xanh Ngọc HB. Tập trung vào đường nét — đừng để tiếng đường ống cũ dưới sàn làm phân tâm.",
                CreepyMemo = "\"Bàn tay tự kéo theo thói quen họa sĩ thành nét cong góc nghiêng khuôn mặt cô ấy.\""
            },
            new OrderSpec {
                OrderNumber = 5, Day = 5, CodeName = "Đơn #005 — Vết tích dưới đáy thùng",
                RequiredCount = 4, RequiredColor = PencilColor.Red, RequiredGrade = GraphiteGrade.B4, MinQualityGrade = QualityGrade.A,
                DueHour = 20f, ForbidMachines = true, NoBranding = true, RewardCredits = 880, ReputationGain = 75,
                ForemanInstruction = "Ngày 5: 4 cây Đỏ 4B Hạng A. Chú ý kiểm tra kỹ đầu chì và bề mặt sơn. Mọi giấy thừa đều phải vứt vào Thùng Phế Liệu.",
                CreepyMemo = "\"Dưới đáy thùng rác có mảnh áo rách dính máu khô và chiếc nút áo bằng đồng của #06.\""
            },
            new OrderSpec {
                OrderNumber = 6, Day = 6, CodeName = "Đơn #006 — Kho Lưu Trữ",
                RequiredCount = 2, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = true, NoBranding = true, RewardCredits = 1050, ReputationGain = 95,
                ForemanInstruction = "Công nhân #07. Ổ khóa cửa Kho Lưu Trữ đang hỏng, kỹ thuật chưa kịp sửa. Tuyệt đối KHÔNG ĐƯỢC bén mảng vào đó. Giao đủ 2 cây Vàng 2B.",
                CreepyMemo = "\"Ổ khóa có vết cạy mới từ #06. 6 hộp cảm xúc + ô trống #07 — ÂN HẬN.\""
            },
            new OrderSpec {
                OrderNumber = 7, Day = 7, CodeName = "Đơn #007 — Mảnh ghép cuối cùng",
                RequiredCount = 1, RequiredColor = PencilColor.Black, RequiredGrade = GraphiteGrade.B4, MinQualityGrade = QualityGrade.A,
                DueHour = 12f, ForbidMachines = true, NoBranding = true, RewardCredits = 1500, ReputationGain = 150,
                ForemanInstruction = "Ngày cuối cùng: mở Hộp #07 lấy bột than chì ẩm đặc biệt, tự tay nung và hoàn thiện 1 cây bút Đen 4B Hạng A. Giao qua Cửa Giao Hàng để kết thúc hợp đồng.",
                CreepyMemo = "\"Giao đi -> quên vĩnh viễn. Gạt cầu dao xuống hầm bẻ gãy bút -> 100% ký ức trở về.\""
            }
        };

        public static readonly string[] LoreClueTitles =
        {
            "Tiếng Xích Sắt Dưới Sàn (#1)",
            "Bức Vẽ Vô Hồn (#2)",
            "Dòng Khắc Của #06 Trong Lò Nung (#3)",
            "Phản Xạ Họa Sĩ (#4)",
            "Mảnh Áo & Nút Đồng Của #06 (#5)",
            "Hồ Sơ Kho Lưu Trữ (#6)"
        };

        public static readonly string[] LoreClueTexts =
        {
            "Khi mũi dao khựng vào mắt gỗ cứng ở Trạm 1, tiếng xích sắt va đập dội ngược rõ mồn một từ bên dưới sàn bê tông.",
            "Tờ giấy nháp dính bụi chì đen đẩy ngược từ Cửa Giao Hàng: bức vẽ nguệch ngoạc một người phụ nữ nằm gục, nét cứng đơ, vô hồn.",
            "Nhiệt độ cao trong Lò Nung làm lộ dòng chữ khắc vội trên khay kim loại: \"Đừng giao cây cuối. Coi chừng lão. #06\".",
            "Bàn tay bạn tự kéo thành nét cong góc nghiêng gương mặt cô gái. Tiếng cào cấu và tiếng xích vang rõ dưới nắp Hầm Tầng Dưới.",
            "Dưới đáy Thùng Phế Liệu ẩn giấu mảnh áo rách dính máu khô cùng chiếc nút áo đồng sáng mờ của Công nhân #06.",
            "Nhật ký Giáo sư và Hồ sơ #06: \"PHÁT HIỆN SỰ THẬT — ĐÃ XỬ LÝ\". Sáu hộp cảm xúc #01–#06 đã niêm phong; ô #07 ghi: ÂN HẬN (ĐANG XỬ LÝ)."
        };

        private readonly Vector3 _spawnPos = new Vector3(-8.2f, 0.9f, -1.2f);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            if (CutsceneTransitionManager.Instance == null)
                gameObject.AddComponent<CutsceneTransitionManager>();
            Profile = PencilRoomSave.Load();
            ResolveRefs();
        }

        private void ResolveRefs()
        {
            if (Player == null) Player = FindAnyObjectByType<PlayerController>();
            if (Hud == null) Hud = FindAnyObjectByType<PencilRoomHud>();
            if (ProfessorStealth == null) ProfessorStealth = FindAnyObjectByType<ProfessorStealthController>();
        }

        private void Start()
        {
            ResolveRefs();
            SyncRoomEnvironment();
            ScreenState = RoomScreenState.Title;
            Player?.InitializeSpawn(_spawnPos, 48f, 4f);
            Player?.SetCursorLocked(false);
            Hud?.RefreshAll();
        }

        public void StartDemo()
        {
            ResolveRefs();
            ScreenState = RoomScreenState.Playing;
            Player?.InitializeSpawn(_spawnPos, 48f, 4f);
            Player?.SetCursorLocked(true);
            SyncRoomEnvironment();
            BroadcastForeman(GetCurrentOrder().ForemanInstruction, 9.0f);
            Hud?.RefreshAll();
        }

        public void ResetAndRestartDemo()
        {
            PencilRoomSave.Delete();
            Profile = new PencilRoomProfile();
            IsPlayerHidingInArchive = false;
            IsDay7ChaseActive = false;
            IsInBasementClimax = false;
            HasSnappedPencil07 = false;
            HasUnlockedSonChains = false;
            BasementLockedFromInside = false;
            Pencil07SnapProgress = 0f;
            _pendingArchiveNoiseLoudness = 0f;
            _pendingArchiveNoiseReason = null;
            _wallKnockPlayedToday = false;
            _day5SlipPlayed = false;
            ResetChaseObstacles();
            ProfessorStealth?.StopDay7Chase();

            foreach (var item in FindObjectsByType<PencilItem>())
                if (item != null) Destroy(item.gameObject);
            ScreenState = RoomScreenState.Playing;
            Player?.ExitFocusMode();
            Player?.InitializeSpawn(_spawnPos, 48f, 4f);
            Player?.SetCursorLocked(true);
            SyncRoomEnvironment();
            BroadcastForeman(GetCurrentOrder().ForemanInstruction, 9.0f);
            Hud?.RefreshAll();
        }

        private void Update()
        {
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (ScreenState == RoomScreenState.Title && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
                {
                    StartDemo();
                    return;
                }
                if (ScreenState == RoomScreenState.ClipboardOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    CloseClipboard();
                    return;
                }
                if (ScreenState == RoomScreenState.LorePopup && (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    CloseLorePopup();
                    return;
                }
                if (ScreenState == RoomScreenState.NightDream && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame))
                {
                    FinishNightDreamAndWakeUp();
                    return;
                }
            }

            if (MachinesPausedTimer > 0f) MachinesPausedTimer -= Time.deltaTime;
            if (_graphiteCloudTimer > 0f)
            {
                _graphiteCloudTimer -= Time.deltaTime;
                if (_graphiteCloudTimer <= 0f && ChaseGraphiteCloudVisual != null)
                    ChaseGraphiteCloudVisual.SetActive(false);
            }

            if (ScreenState != RoomScreenState.Playing) return;

            // Subtle ambient chain rattle beneath the concrete floor on Days 2-5 after first delivery
            if (Profile.Day >= 2 && Profile.Day <= 5 && !_wallKnockPlayedToday && Profile.DeliveredToday >= 1)
            {
                _wallKnockPlayedToday = true;
                PencilRoomAudio.Instance?.PlayCreepyKnock();
                UIManager.GetOrCreate().ShowSubtitle("Có tiếng xích sắt kéo lê rất khẽ từ bên dưới sàn bê tông...", 4.5f, "#07");
            }

            StepLightingAtmosphere();
            StepPostAndMemoryAtmosphere();
            StepMechanicalAndSignPolish();
            StepBasementClimax();
        }


        public OrderSpec GetCurrentOrder()
        {
            int idx = Mathf.Clamp(Profile.ActiveOrderIndex, 0, DemoOrders.Length - 1);
            return DemoOrders[idx];
        }

        public PencilItem SpawnItem(RawPartKind kind, Vector3 pos)
        {
            var go = new GameObject($"Part_{kind}");
            go.transform.position = pos;
            var item = go.AddComponent<PencilItem>();
            item.PartKind = kind;
            item.EnsureVisualHierarchy();
            item.RefreshVisuals();
            return item;
        }

        public void InspectPencilItem(PencilItem item)
        {
            if (item == null) return;
            var ord = GetCurrentOrder();
            if (ord.RequiredColor == PencilColor.Natural && item.Color == PencilColor.Natural && item.Stage >= PencilStage.Sanded)
            {
                item.Quality.PaintCoverage = 15;
                item.Quality.FerruleAndEraser = 10;
            }
            item.Quality.WrongColorOrGrade = (item.Color != ord.RequiredColor || item.Grade != ord.RequiredGrade);

            // Memory-graphite carved traces appear from Day 3+
            if (Profile.Day >= 3 && (item.Color == PencilColor.Black || item.Color == PencilColor.Red || item.Quality.PaintSmudged || Profile.Day == 7))
            {
                item.HasSecretText = true;
                item.SecretCarvedText = Profile.Day >= 7 ? "ĐỪNG QUÊN CÔ ẤY" : (item.Color == PencilColor.Red ? "TIẾNG CỬA ĐÓNG" : "#03 x 37");
                item.MemoryWhisper = BuildMemoryWhisper(item.Color, item.Quality.WoodCracked);
                item.RefreshVisuals();
            }

            if (Profile.Day >= 3 || item.Quality.WoodCracked)
                TriggerMemoryReaction(item.Color, item.Quality.WoodCracked);

            int score = item.Quality.TotalScore;
            QualityGrade grade = item.Quality.Grade;
            bool ok = grade >= ord.MinQualityGrade && !item.Quality.WrongColorOrGrade && !(ord.ForbidMachines && item.Quality.BuiltByMachine);
            PencilRoomAudio.Instance?.PlayInspectBell(ok);

            string detail = $"ĐIỂM: {score}/100 (HẠNG {grade})\n" +
                $"Thẳng:{item.Quality.Straightness}/20 | Lõi:{item.Quality.CoreAlignment}/20 | Mài:{item.Quality.SurfaceSmoothness}/15\n" +
                $"Sơn:{item.Quality.PaintCoverage}/15 | Dài:{item.Quality.LengthAccuracy}/10 | Tẩy:{item.Quality.FerruleAndEraser}/10 | Nguyên vẹn:{item.Quality.Intactness}/10\n" +
                $"Lỗi: {item.Quality.BuildDefectSummary()}";

            if (ord.ForbidMachines && item.Quality.BuiltByMachine)
                detail += "\n[CẢNH BÁO: Dùng máy cho đơn CẤM MÁY -> Sẽ bị từ chối!]";
            if (item.HasSecretText)
                detail += $"\n[VẾT KHẮC TRONG CHÌ: \"{item.SecretCarvedText}\"]";
            if (!string.IsNullOrEmpty(item.MemoryWhisper))
                detail += $"\n[KÝ ỨC VANG VỌNG: {item.MemoryWhisper}]";

            LastInspectSummary = detail;
            NotifyToast($"Kiểm tra: {score}/100 (Hạng {grade}) — {(ok ? "ĐẠT YÊU CẦU" : "CHƯA ĐẠT ĐƠN")}",
                ok ? new Color(0.30f, 0.92f, 0.56f) : new Color(0.95f, 0.40f, 0.28f));
        }


        public void SubmitDeliveryCrate(List<PencilItem> trayItems)
        {
            if (trayItems == null || trayItems.Count == 0)
            {
                NotifyToast("Khay giao hàng đang trống! Hãy đặt bút hoàn thiện lên khay [E].", new Color(0.95f, 0.65f, 0.25f));
                return;
            }

            var ord = GetCurrentOrder();
            int accepted = 0;
            int rejected = 0;
            int earned = 0;

            for (int i = trayItems.Count - 1; i >= 0; i--)
            {
                var item = trayItems[i];
                trayItems.RemoveAt(i);
                if (item == null) continue;

                if (ord.RequiredColor == PencilColor.Natural && item.Color == PencilColor.Natural && item.Stage >= PencilStage.Sanded)
                {
                    item.Quality.PaintCoverage = 15;
                    item.Quality.FerruleAndEraser = 10;
                }
                item.Quality.WrongColorOrGrade = (item.Color != ord.RequiredColor || item.Grade != ord.RequiredGrade);
                QualityGrade g = item.Quality.Grade;
                bool passQuality = g >= ord.MinQualityGrade;
                bool passStage = (item.Stage >= PencilStage.Completed || (ord.RequiredColor == PencilColor.Natural && item.Stage >= PencilStage.Sanded)) && item.IsTipSharpened;
                bool passBox7 = Profile.Day != 7 || item.IsFromBox7;
                bool passRule = !item.Quality.WrongColorOrGrade && !(ord.ForbidMachines && item.Quality.BuiltByMachine) && passBox7;

                if (passQuality && passRule && passStage)
                {
                    accepted++;
                    int unitVal = g == QualityGrade.A ? 45 : (g == QualityGrade.B ? 30 : 18);
                    earned += unitVal;
                    Profile.TotalCraftedEver++;
                    Profile.TotalInspectScoreSum += item.Quality.TotalScore;
                }
                else
                {
                    rejected++;
                }
                Destroy(item.gameObject);
            }

            PencilRoomAudio.Instance?.PlayDeliveryChute();
            Profile.DeliveredToday += accepted;
            Profile.RejectedToday += rejected;
            Profile.Credits += earned;
            if (rejected > 0)
                NotifyToast($"Giao {accepted} đạt (+{earned} Cr) | TỪ CHỐI {rejected} cây lỗi!", new Color(0.95f, 0.45f, 0.28f));
            else
                NotifyToast($"Cửa giao nhận {accepted} cây đạt chuẩn! (+{earned} Credits)", new Color(0.30f, 0.92f, 0.55f));

            if (Profile.DeliveredToday >= ord.RequiredCount && !Profile.OrderCompletedToday)
            {
                Profile.OrderCompletedToday = true;
                Profile.Credits += ord.RewardCredits;
                Profile.Reputation += ord.ReputationGain;

                if (Profile.Day >= 7)
                {
                    Profile.CompletedFinalOrder_Day7 = true;
                    TriggerEnding(
                        "FALSE ENDING: TỜ GIẤY TRẮNG",
                        "Cánh cửa chính bật mở. Bạn bước ra ngoài với tâm trí nhẹ bẫng, quên sạch vụ tai nạn và khuôn mặt người yêu cũ.\n\n" +
                        "Dưới tầng hầm tối, cậu con trai cầm cây bút #07 vẽ một nét lên tường — ánh mắt chỉ khẽ khựng lại đúng một giây rồi lại trống rỗng.\n\n" +
                        "Giáo sư thở dài thất vọng, gạt cây bút #07 sang một bên, mở một tập hồ sơ trắng mới tinh và dán nhãn: \"#08\"."
                    );
                }
                else
                {
                    SyncRoomEnvironment();
                    TriggerPostOrderReturnDrop(Profile.Day);
                    BroadcastForeman($"Hoàn thành {ord.CodeName}! Kiểm tra khay giao hàng nếu có giấy thừa, rồi về Giường [F] ngủ sang Ngày {Profile.Day + 1}.", 9.0f);
                }
            }

            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }


        public void OpenClipboard()
        {
            if (ScreenState != RoomScreenState.Playing) return;
            ScreenState = RoomScreenState.ClipboardOpen;
            Player?.SetCursorLocked(false);
            Hud?.RefreshAll();
        }

        public void CloseClipboard()
        {
            ScreenState = RoomScreenState.Playing;
            Player?.SetCursorLocked(true);
            Hud?.RefreshAll();
        }

        public bool TryBuyUpgrade(string key)
        {
            int cost = key switch
            {
                "SharpKnife" => 150,
                "AutoClamp" => 300,
                "GraphiteRuler" => 250,
                "AdvInspector" => 400,
                "GrooveMachine" => 800,
                "GraphiteMachine" => 650,
                "GluePack" => 40,
                "PaintPack" => 50,
                _ => 999999
            };
            if (Profile.Credits < cost)
            {
                NotifyToast($"Thiếu Credits! Cần {cost} Cr.", new Color(0.95f, 0.42f, 0.28f));
                return false;
            }

            switch (key)
            {
                case "SharpKnife": if (Profile.HasSharpKnife) return false; Profile.HasSharpKnife = true; break;
                case "AutoClamp": if (Profile.HasAutoClamp) return false; Profile.HasAutoClamp = true; break;
                case "GraphiteRuler": if (Profile.HasGraphiteRuler) return false; Profile.HasGraphiteRuler = true; break;
                case "AdvInspector": if (Profile.HasAdvInspector) return false; Profile.HasAdvInspector = true; break;
                case "GrooveMachine": if (Profile.HasGrooveMachine) return false; Profile.HasGrooveMachine = true; break;
                case "GraphiteMachine": if (Profile.HasGraphiteMachine) return false; Profile.HasGraphiteMachine = true; break;
                case "GluePack": Profile.GlueStock += 12; break;
                case "PaintPack": Profile.PaintStock += 16; break;
                default: return false;
            }

            Profile.Credits -= cost;
            SyncRoomEnvironment();
            PencilRoomAudio.Instance?.PlayInspectBell(true);
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
            return true;
        }

        public void ToggleAssistMode()
        {
            Profile.AssistMode = !Profile.AssistMode;
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void BroadcastForeman(string line, float dur = 5.0f)
        {
            UIManager.GetOrCreate().ShowSubtitle(line, Mathf.Clamp(dur, 3.5f, 8.5f), "LOA GIÁO SƯ");
            PencilRoomAudio.Instance?.PlayIntercomStatic();
        }

        public void NotifyToast(string msg, Color col)
        {
            UIManager.GetOrCreate().ShowNotification(msg, col, 2.8f);
        }

        public void TriggerImpactStamp(string text, Color col, bool perfectStep = false, bool resetStreak = false)
        {
            if (resetStreak)
            {
                CraftPerfectStreak = 0;
            }
            else if (perfectStep)
            {
                CraftPerfectStreak++;
                if (CraftPerfectStreak >= 2)
                {
                    int bonus = CraftPerfectStreak >= 4 ? 10 : 5;
                    Profile.Credits += bonus;
                    text = $"{text}  [CHUỖI x{CraftPerfectStreak} +{bonus} Cr]";
                }
            }
            UIManager.GetOrCreate().ShowNotification(text, col, 2.5f, replaceImmediate: true);
        }

    }
}
