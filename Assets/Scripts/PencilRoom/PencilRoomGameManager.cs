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
    public class PencilRoomGameManager : MonoBehaviour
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
        public string ForemanSpeech { get; private set; }
        public float ForemanSpeechTimer { get; private set; }
        public string ToastMessage { get; private set; }
        public Color ToastColor { get; private set; }
        public float ToastTimer { get; private set; }
        public string ImpactStampText { get; private set; }
        public Color ImpactStampColor { get; private set; }
        public float ImpactStampTimer { get; private set; }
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

        private readonly Vector3 _spawnPos = new Vector3(-5.2f, 0.9f, -3.4f);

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

            if (ToastTimer > 0f) ToastTimer -= Time.deltaTime;
            if (ImpactStampTimer > 0f) ImpactStampTimer -= Time.deltaTime;
            if (ForemanSpeechTimer > 0f) ForemanSpeechTimer -= Time.deltaTime;
            if (MachinesPausedTimer > 0f) MachinesPausedTimer -= Time.deltaTime;
            if (_graphiteCloudTimer > 0f)
            {
                _graphiteCloudTimer -= Time.deltaTime;
                if (_graphiteCloudTimer <= 0f && ChaseGraphiteCloudVisual != null)
                    ChaseGraphiteCloudVisual.SetActive(false);
            }

            if (ScreenState != RoomScreenState.Playing) return;

            // Advance shift clock subtly (~1 in-game hour = 40s)
            Profile.HourOfDay += Time.deltaTime / 40f;
            if (Profile.HourOfDay >= 23.9f) Profile.HourOfDay = 23.9f;

            // Subtle ambient chain rattle beneath the concrete floor on Days 2-5
            if (Profile.Day >= 2 && Profile.Day <= 5 && !_wallKnockPlayedToday && Profile.HourOfDay >= 10.5f)
            {
                _wallKnockPlayedToday = true;
                PencilRoomAudio.Instance?.PlayCreepyKnock();
                NotifyToast("Có tiếng xích sắt kéo lê rất khẽ từ bên dưới sàn bê tông...", new Color(0.95f, 0.55f, 0.45f));
            }

            StepLightingAtmosphere();
            StepPostAndMemoryAtmosphere();
            StepMechanicalAndSignPolish();
            StepBasementClimax();
        }

        private void StepBasementClimax()
        {
            if (!IsInBasementClimax) return;

            // Overhead Professor banging on locked hatch stops dead silent once #07 pencil snaps!
            if (!HasSnappedPencil07)
            {
                _basementBangTimer -= Time.deltaTime;
                if (_basementBangTimer <= 0f)
                {
                    _basementBangTimer = Random.Range(2.8f, 4.4f);
                    PencilRoomAudio.Instance?.PlayCreepyKnock();
                    Player?.AddCameraImpulse(0.008f);
                }

                // Hold LMB for 2.0s anywhere in the Basement to snap #07 pencil in half!
                var mouse = Mouse.current;
                bool holdSnap = mouse != null && mouse.leftButton.isPressed && Cursor.lockState == CursorLockMode.Locked;
                if (holdSnap)
                {
                    Pencil07SnapProgress = Mathf.Clamp01(Pencil07SnapProgress + Time.deltaTime * 0.52f);
                    Player?.AddCameraImpulse(0.004f + Pencil07SnapProgress * 0.009f);
                    if (Pencil07SnapProgress >= 1f)
                        CompleteSnapPencil07();
                }
                else if (Pencil07SnapProgress > 0f)
                {
                    Pencil07SnapProgress = Mathf.MoveTowards(Pencil07SnapProgress, 0f, Time.deltaTime * 0.75f);
                }
            }
        }

        private void CompleteSnapPencil07()
        {
            HasSnappedPencil07 = true;
            Pencil07SnapProgress = 1f;
            Profile.MemoryLevel = 100;

            // Destroy held #07 pencil if player is holding it
            if (Player != null && Player.HeldItem != null)
            {
                var held = Player.HeldItem;
                Player.ReleaseHeldReference();
                Destroy(held.gameObject);
            }

            if (BasementBulbLight != null)
            {
                BasementBulbLight.color = new Color(1.0f, 0.88f, 0.64f); // Warm afternoon sunlight recall
                BasementBulbLight.intensity = 6.2f;
            }

            PencilRoomAudio.Instance?.PlayPressClank();
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Teal, false);
            Player?.AddCameraImpulse(0.015f);
            TriggerImpactStamp("RẮC!! CÂY BÚT #07 ĐÃ GÃY ĐÔI!", new Color(0.98f, 0.84f, 0.36f), true);

            void ShowSnapPopup()
            {
                ActivePopupTitle = "100% KÝ ỨC TRỞ VỀ";
                ActivePopupBody =
                    "Cây bút #07 gãy đôi trong lòng bàn tay bạn. Tiếng đập cửa điên cuồng của Giáo sư phía trên nắp hầm lập tức IM BẶT.\n\n" +
                    "Khuôn mặt, nụ cười dưới nắng chiều, giọng nói của cô ấy — cùng toàn bộ nỗi ân hận đau đớn của vụ tai nạn — ùa về nguyên vẹn trong tâm trí bạn.\n\n" +
                    "Bạn không còn muốn quên nữa.\n" +
                    "► Hãy tiến lại MỞ KHÓA XÍCH [E/F] cho cậu thiếu niên đang run rẩy, rồi mở Cửa Thoát Hiểm bên phải!";

                ScreenState = RoomScreenState.LorePopup;
                Player?.SetCursorLocked(false);
                PencilRoomSave.Save(Profile);
                Hud?.RefreshAll();
            }

            var cm = CutsceneTransitionManager.Instance;
            if (cm != null && cm.HasCutsceneFile("Flashback_Snap07"))
                cm.PlayCutscene("Flashback_Snap07", null, ShowSnapPopup, 0.55f);
            else
                ShowSnapPopup();
        }

        public void InspectBasementBadge06()
        {
            ActivePopupTitle = "THẺ CÔNG NHÂN #06 (NỨT VỠ)";
            ActivePopupBody =
                "Chiếc thẻ nhựa bị giẫm nứt đôi nằm lẫn trong lớp bụi than chì dưới sàn tầng hầm:\n\n" +
                "• MÃ SỐ: CÔNG NHÂN #06 — NGẠC NHIÊN\n" +
                "• Mặt sau có vài chữ cào vội bằng móng tay: \"Nó chỉ là một đứa trẻ bị nhốt. Đừng giao cây cuối.\"\n\n" +
                "Người công nhân trước bạn đã từng xuống tới đây — hoặc bị kéo xuống đây — ngay trước khi bị thủ tiêu.";
            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Red, false);
            Hud?.RefreshAll();
        }

        public void InteractBasementSon()
        {
            if (!HasSnappedPencil07)
            {
                BroadcastForeman("(Cậu thiếu niên co rúm lại, ôm chặt lấy đầu): \"Đừng đưa thêm bút chì nữa... ồn quá... tôi không muốn nghe cảm xúc của người lạ nữa!\"", 7.0f);
                NotifyToast("Giữ [CHUỘT TRÁI 2 GIÂY] để tự tay BẺ GÃY ĐÔI cây bút #07 trước khi mở xích cho cậu bé!", new Color(0.98f, 0.80f, 0.30f));
                return;
            }
            if (HasUnlockedSonChains)
            {
                NotifyToast("Bạn đã mở khóa xích cho cậu thiếu niên! Hãy mở Cửa Thoát Hiểm bên phải [E/F].", new Color(0.42f, 0.94f, 0.65f));
                return;
            }

            HasUnlockedSonChains = true;
            if (BasementSonChains != null) BasementSonChains.SetActive(false);
            if (BasementExitLight != null)
            {
                BasementExitLight.color = new Color(0.28f, 0.96f, 0.52f);
                BasementExitLight.intensity = 4.2f;
            }
            PencilRoomAudio.Instance?.PlayPressClank();
            PencilRoomAudio.Instance?.PlayInspectBell(true);
            TriggerImpactStamp("ĐÃ MỞ KHÓA XÍCH!", new Color(0.32f, 0.94f, 0.58f), true);
            NotifyToast("Dây xích sắt rơi xuống sàn. Cậu thiếu niên run rẩy đứng dậy — Cửa Thoát Hiểm bên phải đã bật đèn XANH!", new Color(0.38f, 0.95f, 0.62f));
        }

        public void TryUseBasementExitDoor()
        {
            if (!HasSnappedPencil07)
            {
                NotifyToast("Giữ [CHUỘT TRÁI 2 GIÂY] bẻ gãy đôi cây bút #07 trước khi rời khỏi tầng hầm!", new Color(0.98f, 0.68f, 0.28f));
                return;
            }
            if (!HasUnlockedSonChains)
            {
                NotifyToast("Hãy tiến lại mở khóa xích sắt cho cậu thiếu niên trước khi mở Cửa Thoát Hiểm!", new Color(0.98f, 0.68f, 0.28f));
                return;
            }

            IsInBasementClimax = false;
            ChooseEndingB_Remember();
        }

        private void StepMechanicalAndSignPolish()
        {
            if (ExhaustFanBlades != null && Profile.PowerBreakerOn)
                ExhaustFanBlades.Rotate(0f, 0f, 220f * Time.deltaTime, Space.Self);

            if (Player == null || Player.CameraTransform == null) return;
            if (_fadeSigns == null)
            {
                var allTm = FindObjectsByType<TextMesh>();
                var list = new System.Collections.Generic.List<FadeSign>(allTm.Length);
                foreach (var tm in allTm)
                {
                    if (tm == null || tm == BenchCarvingTextMesh || !tm.gameObject.name.StartsWith("Sign_")) continue;
                    bool wallPlaque = tm.text.Contains("NGÀY LÀM") || tm.text.Contains("KHU VỰC") || tm.text.Contains("KHO LƯU");
                    list.Add(new FadeSign
                    {
                        Tm = tm,
                        BaseCol = tm.color,
                        MaxDist = wallPlaque ? 8.5f : 3.5f,
                        CheckView = !wallPlaque
                    });
                }
                _fadeSigns = list.ToArray();
            }

            Vector3 camPos = Player.CameraTransform.position;
            Vector3 camFwd = Player.CameraTransform.forward;
            for (int i = 0; i < _fadeSigns.Length; i++)
            {
                var fs = _fadeSigns[i];
                if (fs.Tm == null) continue;
                bool hideUnbought = (fs.Tm.text.Contains("MÁY CẮT RÃNH") && !Profile.HasGrooveMachine)
                    || ((fs.Tm.text.Contains("MÁY ÉP & NUNG CHÌ") || fs.Tm.text.Contains("MÁY CẮT GRAPHITE")) && !Profile.HasGraphiteMachine);
                if (hideUnbought)
                {
                    var hc = fs.BaseCol; hc.a = 0f; fs.Tm.color = hc;
                    continue;
                }
                Vector3 to = fs.Tm.transform.position - camPos;
                float dist = to.magnitude;
                float a = Mathf.InverseLerp(fs.MaxDist, fs.MaxDist * 0.55f, dist);
                if (fs.CheckView && dist > 0.01f)
                {
                    float dot = Vector3.Dot(camFwd, to / dist);
                    a *= Mathf.InverseLerp(0.32f, 0.78f, dot);
                }
                var c = fs.BaseCol;
                c.a = a;
                fs.Tm.color = c;
            }
        }

        private void EnsurePostRefs()
        {
            if (GlobalPostVolume == null) GlobalPostVolume = FindAnyObjectByType<Volume>();
            if (GlobalPostVolume == null || GlobalPostVolume.profile == null) return;
            GlobalPostVolume.profile.TryGet(out _colorAdj);
            GlobalPostVolume.profile.TryGet(out _dof);
            GlobalPostVolume.profile.TryGet(out _vignette);
        }

        private void StepPostAndMemoryAtmosphere()
        {
            EnsurePostRefs();
            float mem01 = Mathf.Clamp01(Profile.MemoryLevel / 100f);

            // Stylized dark industrial teal haze, subtly warming as memories surface
            Color coldFog = new Color(0.07f, 0.11f, 0.13f);
            Color warmFog = new Color(0.11f, 0.15f, 0.17f);
            RenderSettings.fogColor = Color.Lerp(coldFog, warmFog, mem01);

            bool inFocus = Player != null && Player.IsFocusMode;
            bool closeFocus = inFocus || (Player != null && Player.IsInspecting) || ScreenState == RoomScreenState.LorePopup;

            // Smoothly blend between Gameplay Volume (Priority 0) and FocusMode Volume (Priority 1, includes DoF)
            if (FocusModePostVolume != null)
                FocusModePostVolume.weight = Mathf.Lerp(FocusModePostVolume.weight, closeFocus ? 1f : 0f, Time.deltaTime * 8f);

            if (_colorAdj != null)
            {
                Color coldTint = new Color(0.97f, 1.00f, 1.01f);
                Color warmTint = new Color(1.03f, 0.99f, 0.94f);
                _colorAdj.colorFilter.value = Color.Lerp(coldTint, warmTint, mem01);
                _colorAdj.postExposure.value = Mathf.Lerp(_colorAdj.postExposure.value, 0.28f, Time.deltaTime * 6f);
                _colorAdj.contrast.value = 20f;
                _colorAdj.saturation.value = Mathf.Lerp(-14f, -6f, mem01);
            }
            if (_vignette != null)
            {
                float targetVig = IsPlayerHidingInArchive ? 0.44f : (Profile.PowerBreakerOn ? 0.28f : 0.38f);
                _vignette.intensity.value = Mathf.Lerp(_vignette.intensity.value, targetVig, Time.deltaTime * 8f);
            }
            if (_dof != null && FocusModePostVolume == null)
            {
                _dof.active = closeFocus;
            }
        }

        private void StepLightingAtmosphere()
        {
            if (CeilingFluorescents == null) return;
            if (!Profile.PowerBreakerOn)
            {
                float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 5.2f);
                for (int i = 0; i < CeilingFluorescents.Length; i++)
                {
                    var lt = CeilingFluorescents[i];
                    if (lt == null) continue;
                    lt.color = new Color(0.85f, 0.14f, 0.12f); // Emergency blackout red
                    lt.intensity = (i % 2 == 0) ? (0.45f + pulse * 1.95f) : (0.18f + (1f - pulse) * 0.75f);
                }
                return;
            }

            _flickerTimer -= Time.deltaTime;
            if (_flickerTimer > 0f) return;
            _flickerTimer = Random.Range(0.20f, 0.75f);

            bool anyJam = Profile.GrooveMachineJammed || Profile.GraphiteMachineJammed;
            for (int i = 0; i < CeilingFluorescents.Length; i++)
            {
                var lt = CeilingFluorescents[i];
                if (lt == null) continue;
                // Cool-neutral fluorescent vs warm #F2D98D shift as Memory grows
                Color coldFl = new Color(0.86f, 0.90f, 0.84f);
                Color warmShift = new Color(0.96f, 0.85f, 0.58f);
                lt.color = Color.Lerp(coldFl, warmShift, Mathf.Clamp01(Profile.MemoryLevel / 100f) * 0.55f);

                // Art Bible Section 7: Rare purposeful flicker (corridor Day 5+, or machine jam)
                bool eerieCorridor = Profile.Day >= 5 && i == CeilingFluorescents.Length - 1;
                bool jamFlicker = anyJam && i == CeilingFluorescents.Length - 2;
                float steadyI = (i == 0 || i == 1 || i == 3) ? 8.2f : 7.0f;
                lt.intensity = (eerieCorridor || jamFlicker) && Random.value < 0.25f ? Random.Range(1.8f, 3.8f) : steadyI;
            }
        }

        private void RecalculateMemoryLevel()
        {
            int clues = 0;
            for (int i = 0; i < 6; i++) if ((Profile.CollectedCluesMask & (1 << i)) != 0) clues++;
            int echoes = 0;
            for (int i = 0; i < 5; i++) if ((Profile.MemoryEchoesMask & (1 << i)) != 0) echoes++;

            int mem = (Profile.Day - 1) * 10
                + clues * 6
                + echoes * 5
                + (Profile.KeptRedPencil_Day2 ? 5 : 0)
                + (Profile.ReadForbiddenLetter_Day4 ? 8 : 0)
                + (Profile.InterruptedMachine_Day5 ? 6 : 0)
                + (Profile.ListenedToOwnRecording_Day6 ? 14 : 0);

            if (EndingTitle != null && EndingTitle.Contains("NHỚ LẠI")) mem = 100;
            Profile.MemoryLevel = Mathf.Clamp(mem, 0, 100);
        }

        private void SyncRoomEnvironment()
        {
            RecalculateMemoryLevel();
            if (Profile.Day >= 4) Profile.MachineRoomOpen = true;
            // Day 7 rule: Basement hatch ONLY unlocks when Main circuit breaker is flipped with Breaker Key!
            if (Profile.Day < 7) Profile.BasementHatchOpen = false;

            if (CorridorDoorLeaf != null)
            {
                CorridorDoorLeaf.SetActive(true);
                float doorAngle = Profile.Day < 6
                    ? 0f
                    : (Profile.LockedCorridorOpen ? -92f : -14f); // Cracked ajar on Day 6 from #06's pry marks
                CorridorDoorLeaf.transform.localRotation = Quaternion.Euler(0f, doorAngle, 0f);
            }
            if (BasementHatchLid != null) BasementHatchLid.transform.localRotation = Profile.BasementHatchOpen ? Quaternion.Euler(-78f, 0f, 0f) : Quaternion.identity;
            if (GrooveMachineVisual != null) GrooveMachineVisual.SetActive(Profile.HasGrooveMachine);
            if (GraphiteMachineVisual != null) GraphiteMachineVisual.SetActive(Profile.HasGraphiteMachine);
            ProfessorStealth?.SyncActiveForDay();

            // Art Bible v2.0: Memory leaks into the factory (Linh's painting & flower sprout)
            if (LinhPaintingProp != null) LinhPaintingProp.SetActive(Profile.MemoryLevel >= 20 || Profile.Day >= 3);
            if (LinhMemoryLight != null)
            {
                LinhMemoryLight.gameObject.SetActive(Profile.MemoryLevel >= 35 || Profile.Day >= 4);
                LinhMemoryLight.intensity = Mathf.Lerp(0.6f, 2.8f, Mathf.Clamp01(Profile.MemoryLevel / 100f));
            }
            if (MemoryFlowerProp != null) MemoryFlowerProp.SetActive(Profile.MemoryLevel >= 55 || Profile.Day >= 5);

            if (LorePropObjects != null)
            {
                bool[] visible =
                {
                    Profile.Day >= 2 || Profile.OrderCompletedToday || (Profile.CollectedCluesMask & 1) != 0,
                    Profile.Day >= 3 || (Profile.CollectedCluesMask & 2) != 0,
                    Profile.Day >= 3 || (Profile.CollectedCluesMask & 4) != 0,
                    Profile.Day >= 5 || (Profile.CollectedCluesMask & 8) != 0,
                    Profile.LockedCorridorOpen || (Profile.CollectedCluesMask & 16) != 0,
                    Profile.LockedCorridorOpen || (Profile.CollectedCluesMask & 32) != 0
                };
                for (int i = 0; i < LorePropObjects.Length && i < visible.Length; i++)
                    if (LorePropObjects[i] != null) LorePropObjects[i].SetActive(visible[i]);
            }

            if (BenchCarvingTextMesh != null)
            {
                bool showCarve = Profile.LoopResetCount > 0;
                BenchCarvingTextMesh.gameObject.SetActive(showCarve);
                if (showCarve) BenchCarvingTextMesh.text = $"LẦN THỨ {Profile.LoopResetCount:00}. ĐỪNG QUÊN CÔ ẤY.";
            }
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

        public static string BuildMemoryWhisper(PencilColor col, bool cracked)
        {
            if (cracked) return "Vết nứt graphite rò rỉ tiếng khóc nghẹn bị cắt ngang...";
            return col switch
            {
                PencilColor.Red => "Tiếng cửa sập vang lên trong đầu — ai đó gọi tên bạn rồi im bặt.",
                PencilColor.Teal => "Mùi nắng chiều và gỗ tuyết tùng... một bàn tay nắm lấy tay bạn.",
                PencilColor.Black => "Khoảng lặng tuyệt đối. Như thể căn phòng đang nuốt chửng âm thanh.",
                _ => "Một mảnh giọng nói cũ mờ nhạt trôi qua lõi chì..."
            };
        }

        public void TriggerMemoryReaction(PencilColor col, bool cracked)
        {
            int bit = cracked ? 1 : col switch { PencilColor.Red => 2, PencilColor.Teal => 4, PencilColor.Black => 8, _ => 16 };
            Profile.MemoryEchoesMask |= bit;
            PencilRoomAudio.Instance?.PlayMemoryEcho(col, cracked);
            if (cracked || Profile.Day >= 3 || col == PencilColor.Red)
            {
                string whisper = BuildMemoryWhisper(col, cracked);
                NotifyToast($"[Ký ức Graphite] {whisper}", new Color(0.88f, 0.72f, 0.96f));
            }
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

        public void TriggerPostOrderReturnDrop(int day)
        {
            int bit = 1 << day;
            if ((Profile.ReturnDropsMask & bit) != 0) return;
            if (day != 2 && day != 5) return;

            Profile.ReturnDropsMask |= bit;
            PencilRoomAudio.Instance?.PlayReturnDropChute();

            Vector3 dropPos = DeliveryReturnSpawn != null ? DeliveryReturnSpawn.position : new Vector3(7.15f, 1.12f, -2.4f);
            var ev = SpawnItem(RawPartKind.PencilWorkpiece, dropPos);
            ev.Stage = PencilStage.Completed;
            ev.IsReturnedEvidence = true;
            ev.HasSecretText = true;

            if (day == 2)
            {
                Profile.SawDrawingDay2 = true;
                Profile.CollectedCluesMask |= (1 << 1);
                ev.Color = PencilColor.Yellow;
                ev.Grade = GraphiteGrade.HB;
                ev.SecretCarvedText = "BỨC VẼ VÔ HỒN";
                ev.MemoryWhisper = "Tờ giấy nháp dính bụi chì đen: bức vẽ nguệch ngoạc một người phụ nữ nằm gục, nét cứng đơ, vô hồn.";
                BroadcastForeman("Công nhân #07. Giấy nháp hỏng bị đẩy nhầm lên khay — mang vứt ngay vào Thùng Phế Liệu.", 8.0f);
            }
            else
            {
                ev.Color = PencilColor.Red;
                ev.Grade = GraphiteGrade.B4;
                ev.SecretCarvedText = "BỨC VẼ RUN RẨY";
                ev.MemoryWhisper = "Vẫn là người phụ nữ nằm gục, nhưng nét chì lần này run rẩy, giận dữ và sợ hãi — 6 cảm xúc trước đã ngấm vào người vẽ.";
                BroadcastForeman("Lại giấy nháp hỏng. Đem vứt vào Thùng Phế Liệu rồi về ngủ đi, #07.", 8.0f);
            }
            ev.RefreshVisuals();
            NotifyToast($"CẠCH! Cửa Giao Hàng đẩy ngược ra một bức vẽ dính bụi chì! Mang vứt Thùng Phế Liệu [E].", new Color(0.95f, 0.62f, 0.35f));
        }

        public void TriggerDay1KnotChains()
        {
            if (Profile.Day != 1 || Profile.HeardChainsDay1) return;
            Profile.HeardChainsDay1 = true;
            Profile.CollectedCluesMask |= (1 << 0);
            PencilRoomAudio.Instance?.PlayCreepyKnock();
            Player?.AddCameraImpulse(0.012f);
            NotifyToast("[Dưới sàn bê tông]: Tiếng xích sắt va đập dội ngược rõ mồn một ngay khi mũi dao khựng vào mắt gỗ!", new Color(0.95f, 0.65f, 0.38f));
            PencilRoomSave.Save(Profile);
        }

        public void TriggerDay3KilnWarning()
        {
            if (Profile.Day != 3 || Profile.SawKilnWarningDay3) return;
            Profile.SawKilnWarningDay3 = true;
            Profile.CollectedCluesMask |= (1 << 2);
            ProfessorStealth?.TriggerDay3ObservationCameo();
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
            NotifyToast("[Khắc trong khay Lò Nung]: \"Đừng giao cây cuối. Coi chừng lão. #06\" — Thoáng bóng Giáo sư ngoài ô kính!", new Color(0.98f, 0.52f, 0.32f));
            PencilRoomSave.Save(Profile);
        }

        public void TriggerDay4ArtistReflex()
        {
            if (Profile.Day != 4 || Profile.TriggeredArtistReflexDay4) return;
            Profile.TriggeredArtistReflexDay4 = true;
            Profile.CollectedCluesMask |= (1 << 3);
            Profile.MemoryLevel = Mathf.Min(100, Profile.MemoryLevel + 18);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Teal, false);
            PencilRoomAudio.Instance?.PlayCreepyKnock();
            Player?.AddCameraImpulse(0.010f);
            NotifyToast("[Phản xạ họa sĩ]: Tay bạn tự vẽ nét nghiêng gương mặt cô ấy! Dưới nắp hầm vang tiếng cào cấu & xích sắt...", new Color(0.45f, 0.90f, 0.96f));
            BroadcastForeman("Chỉ là đường ống áp suất cũ dưới hầm thôi, #07. Đừng để ý — tiếp tục làm việc đi.", 8.5f);
            PencilRoomSave.Save(Profile);
        }

        public void TriggerDay5ScrapDiscovery()
        {
            if (Profile.Day < 5 || Profile.FoundCloth06Day5) return;
            Profile.FoundCloth06Day5 = true;
            Profile.CollectedCluesMask |= (1 << 4);
            Profile.MemoryLevel = Mathf.Min(100, Profile.MemoryLevel + 20);
            ActivePopupTitle = "VẾT TÍCH DƯỚI ĐÁY THÙNG PHẾ LIỆU";
            ActivePopupBody =
                "Khi thả bức vẽ run rẩy xuống đáy Thùng Phế Liệu, tay bạn chạm phải một vật cứng lạnh:\n\n" +
                "• Một mảnh áo đồng phục rách dính vết máu đã khô sẫm.\n" +
                "• Một chiếc nút áo bằng đồng khắc số nhỏ: #06.\n\n" +
                "Người công nhân trước bạn chưa bao giờ được rời khỏi căn xưởng này.";
            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Red, false);
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void ResolveDay4Letter(int choice)
        {
            // 0 = Vứt thư, 1 = Giữ thư, 2 = Đọc to thư
            if (choice == 0)
            {
                Profile.DestroyedLetter_Day4 = true;
                Profile.Credits += 150;
                BroadcastForeman("Tuân thủ tốt lắm, Công nhân #04. Xưởng thưởng thêm 150 Credits để nâng cấp dụng cụ.", 8.0f);
            }
            else if (choice == 1)
            {
                Profile.ReadForbiddenLetter_Day4 = true;
                Profile.CollectedCluesMask |= (1 << 5);
                Profile.BasementHatchOpen = true;
                BroadcastForeman("...", 3.0f);
                NotifyToast("Bạn giấu lá thư vào túi. Đèn hành lang nhấp nháy dữ dội...", new Color(0.88f, 0.72f, 0.96f));
            }
            else
            {
                Profile.ReadForbiddenLetter_Day4 = true;
                Profile.CollectedCluesMask |= (1 << 5);
                Profile.BasementHatchOpen = true;
                MachinesPausedTimer = 10f;
                PencilRoomAudio.Instance?.PlayJamBuzzer();
                BroadcastForeman("Ông không nên làm điều đó.", 8.5f);
                NotifyToast("Tất cả máy trong xưởng đứng khựng 10 giây!", new Color(0.95f, 0.32f, 0.28f));
            }
            ScreenState = RoomScreenState.Playing;
            Player?.SetCursorLocked(true);
            SyncRoomEnvironment();
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void PlayOwnRecordingTapeDay6()
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Ngăn kéo tem đỏ đang khóa.", new Color(0.85f, 0.55f, 0.35f));
                return;
            }
            Profile.ListenedToOwnRecording_Day6 = true;
            ActivePopupTitle = "BĂNG GHI ÂM #04 (NGĂN KÉO TEM ĐỎ)";
            ActivePopupBody =
                "Giọng nói trong băng chính là BẠN:\n" +
                "\"Tôi không muốn nhớ nữa. Nếu tôi quên, tôi sẽ không phải chịu nữa. Hãy lấy đi tất cả. Cả tên tôi cũng được — nhưng đừng lấy đi khả năng làm việc.\"\n\n" +
                "Giọng Quản đốc đáp lại bằng chính tông giọng của bạn:\n" +
                "\"Đã ghi nhận. Ký ức được bảo tồn. Nỗi đau được chuyển sang graphite.\"";
            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void SleepAndAdvanceDay()
        {
            if (!Profile.OrderCompletedToday)
            {
                NotifyToast($"Chưa giao đủ đơn hôm nay ({Profile.DeliveredToday}/{GetCurrentOrder().RequiredCount} cây)!", new Color(0.95f, 0.65f, 0.25f));
                return;
            }

            if (Profile.Day < 7)
            {
                _pendingDreamNight = Profile.Day;
                BuildNightDream(_pendingDreamNight);
                Player?.ExitFocusMode();
                string clipName = _pendingDreamNight == 6
                    ? (Profile.EnteredArchiveDay6 ? "NightDream_6_Archive" : "NightDream_6_Missed")
                    : $"NightDream_{_pendingDreamNight}";

                var cm = CutsceneTransitionManager.Instance;
                if (cm != null)
                {
                    bool hasVid = cm.HasCutsceneFile(clipName);
                    cm.PlayCutscene(
                        clipName,
                        onMidBlackSwitch: () =>
                        {
                            PencilRoomAudio.Instance?.PlayMemoryEcho(Profile.Day >= 5 ? PencilColor.Red : PencilColor.Black, false);
                        },
                        onComplete: () =>
                        {
                            if (hasVid)
                            {
                                // Seamless RE-style wake-up straight into the next morning after video ends!
                                ScreenState = RoomScreenState.NightDream;
                                FinishNightDreamAndWakeUp();
                            }
                            else
                            {
                                ScreenState = RoomScreenState.NightDream;
                                Player?.SetCursorLocked(false);
                                Hud?.RefreshAll();
                            }
                        },
                        fadeDuration: 0.60f);
                }
                else
                {
                    ScreenState = RoomScreenState.NightDream;
                    Player?.SetCursorLocked(false);
                    PencilRoomAudio.Instance?.PlayMemoryEcho(Profile.Day >= 5 ? PencilColor.Red : PencilColor.Black, false);
                    Hud?.RefreshAll();
                }
            }
        }

        private void BuildNightDream(int night)
        {
            DreamTitle = $"ĐÊM {night} — MẢNH KÝ ỨC";
            DreamBody = night switch
            {
                1 => "Tiếng mưa đập rào rào lên kính xe, tiếng radio rè rè giữa đêm.\n\n" +
                     "Trong bóng tối, bàn tay bạn vô thức phác thảo góc nghiêng một cô gái đang cười rất tươi — nhưng khuôn mặt cô ấy nhòe đi như bị nước mưa xóa mất.",
                2 => "Tiếng còi xe chói tai xé toạc màn mưa.\n\n" +
                     "Ánh đèn pha trắng xóa ập thẳng vào mắt. Chiếc vô lăng trượt khỏi đôi tay ướt đẫm mồ hôi.\n\n" +
                     "Bạn giật mình bật dậy trên giường sắt, hai bàn tay vẫn còn run bần bật.",
                3 => "Đôi bàn tay bạn phủ đầy bụi chì đỏ sẫm như máu.\n\n" +
                     "Giữa tiếng mưa tầm tã, một giọng nữ yếu ớt gọi tên bạn — nhưng ngay trước khi nghe rõ tên mình, tiếng cửa sắt đóng sầm cắt ngang giấc mơ.",
                4 => "Một căn phòng trắng toát lạnh lẽo. Tay bạn run rẩy đặt bút ký vào tờ đơn xin xóa bỏ ký ức.\n\n" +
                     "Đối diện bàn, vị Giáo sư nhìn bạn đầy toan tính rồi khẽ mỉm cười:\n" +
                     "\"Nỗi ân hận của một họa sĩ… đây chính là mảnh ghép cuối cùng.\"",
                5 => "Những mảnh vỡ của vụ tai nạn ghép lại ngày càng sắc nét: tiếng kính vỡ, mùi khói, bàn tay nắm chặt không buông.\n\n" +
                     "Chỉ duy nhất khuôn mặt và cái tên của cô ấy vẫn bị xóa trắng như vừa có ai dùng cục tẩy chà mạnh lên trang giấy.",
                6 => Profile.EnteredArchiveDay6
                    ? "Mọi mảnh ghép trong Kho Lưu Trữ đã khớp lại trọn vẹn: 6 chiếc hộp cảm xúc, số phận bi thảm của #06, cậu con trai vô cảm bị xích dưới hầm và giao kèo của chính bạn.\n\n" +
                      "Chỉ còn khuôn mặt và tên người yêu đang bị khóa chặt trong Hộp #07. Sáng mai là ngày cuối cùng."
                    : "Tiếng mưa, ánh đèn pha trắng xóa và tiếng xích sắt dưới sàn hòa thành một nhịp dồn dập không dứt.\n\n" +
                      "Bạn tỉnh dậy trong cơn bất an mơ hồ — cảm giác như mình vừa bỏ lỡ điều gì đó rất quan trọng phía sau cánh cửa Kho Lưu Trữ.",
                _ => "Bóng tối yên ắng chờ đợi lựa chọn cuối cùng."
            };
        }

        public void FinishNightDreamAndWakeUp()
        {
            if (ScreenState != RoomScreenState.NightDream) return;
            Profile.Day = Mathf.Clamp(_pendingDreamNight + 1, 1, 7);
            Profile.ActiveOrderIndex = Profile.Day - 1;
            Profile.DeliveredToday = 0;
            Profile.RejectedToday = 0;
            Profile.OrderCompletedToday = false;
            Profile.HourOfDay = 8.0f;
            _wallKnockPlayedToday = false;

            ScreenState = RoomScreenState.Playing;
            Player?.SetCursorLocked(true);
            SyncRoomEnvironment();
            PencilRoomSave.Save(Profile);
            BroadcastForeman(GetCurrentOrder().ForemanInstruction, 9.5f);
            NotifyToast($"NGÀY {Profile.Day}/7 BẮT ĐẦU", new Color(0.40f, 0.88f, 0.98f));
            Hud?.RefreshAll();
        }

        public void ToggleMasterPowerBreaker()
        {
            if (Profile.Day >= 7)
            {
                if (!Profile.HasBreakerKey)
                {
                    PencilRoomAudio.Instance?.PlayJamBuzzer();
                    NotifyToast("Hộp Cầu Dao Tổng đang khóa chặt! Bạn cần lấy Chìa Khóa Cầu Dao trong Kho Lưu Trữ (tường Bắc).", new Color(0.98f, 0.36f, 0.28f));
                    return;
                }
                if (!Profile.PowerBreakerOn && IsDay7ChaseActive)
                {
                    NotifyToast("Cầu Dao Tổng đã ngắt! Chạy tới Hầm Tầng Dưới [Hatch] ngay!", new Color(0.98f, 0.42f, 0.28f));
                    return;
                }

                Profile.PowerBreakerOn = false;
                Profile.BasementHatchOpen = true;
                IsDay7ChaseActive = true;
                ResetChaseObstacles();
                _flickerTimer = 0f;
                SyncRoomEnvironment();
                StepLightingAtmosphere();
                PencilRoomAudio.Instance?.PlayPressClank();
                PencilRoomAudio.Instance?.PlayJamBuzzer();
                Player?.AddCameraImpulse(0.015f);
                ProfessorStealth?.StartDay7Chase();
                BroadcastForeman("CÔNG NHÂN #07! DỪNG LẠI NGAY! Đừng hòng chạm vào nắp hầm!", 8.0f);
                NotifyToast("MẤT ĐIỆN TOÀN XƯỞNG! Đèn khẩn cấp bật đỏ — Nắp Hầm Tầng Dưới đã mở khóa! CHẠY NGAY!", new Color(0.98f, 0.28f, 0.24f));
                PencilRoomSave.Save(Profile);
                return;
            }

            Profile.PowerBreakerOn = !Profile.PowerBreakerOn;
            _flickerTimer = 0f;
            StepLightingAtmosphere();
            PencilRoomAudio.Instance?.PlayPressClank();
            NotifyToast(Profile.PowerBreakerOn ? "Đã BẬT cầu dao điện phòng máy." : "Đã NGẮT cầu dao tổng! Đèn khẩn cấp bật sáng đỏ.", new Color(0.95f, 0.78f, 0.25f));
            PencilRoomSave.Save(Profile);
        }

        private void ResetChaseObstacles()
        {
            IsChaseGlueSpilled = false;
            IsChaseGraphiteThrown = false;
            _graphiteCloudTimer = 0f;
            if (ChaseGlueBarrelProp != null) ChaseGlueBarrelProp.transform.localRotation = Quaternion.identity;
            if (ChaseGluePuddleVisual != null) ChaseGluePuddleVisual.SetActive(false);
            if (ChaseGraphiteSackProp != null) ChaseGraphiteSackProp.SetActive(true);
            if (ChaseGraphiteCloudVisual != null) ChaseGraphiteCloudVisual.SetActive(false);
        }

        public void TriggerChaseGlueSpill(GameObject stationGo)
        {
            if (!IsDay7ChaseActive)
            {
                NotifyToast("Thùng keo công nghiệp đặt dọc lối đi — có thể đá đổ để cản bước truy đuổi!", new Color(0.88f, 0.84f, 0.72f));
                return;
            }
            if (IsChaseGlueSpilled) return;
            IsChaseGlueSpilled = true;
            if (ChaseGlueBarrelProp != null) ChaseGlueBarrelProp.transform.localRotation = Quaternion.Euler(0f, 0f, 82f);
            if (ChaseGluePuddleVisual != null) ChaseGluePuddleVisual.SetActive(true);
            PencilRoomAudio.Instance?.PlayWoodBump(0.85f);
            Player?.AddCameraImpulse(0.010f);
            NotifyToast("ĐÃ ĐÁ ĐỔ THÙNG KEO! Dẫn Giáo sư bước qua vũng keo để làm chậm lão!", new Color(0.98f, 0.82f, 0.28f));
        }

        public void TriggerChaseGraphiteThrow(GameObject stationGo)
        {
            if (!IsDay7ChaseActive)
            {
                NotifyToast("Bao bột than chì mịn — có thể hất tung làm mù tầm nhìn khi bị rượt đuổi!", new Color(0.82f, 0.86f, 0.90f));
                return;
            }
            if (IsChaseGraphiteThrown) return;
            IsChaseGraphiteThrown = true;
            if (ChaseGraphiteSackProp != null) ChaseGraphiteSackProp.SetActive(false);
            if (ChaseGraphiteCloudVisual != null) ChaseGraphiteCloudVisual.SetActive(true);
            _graphiteCloudTimer = 4.8f;
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
            Player?.AddCameraImpulse(0.012f);

            Vector3 cloudPos = stationGo != null ? stationGo.transform.position : new Vector3(1.45f, 0f, 1.35f);
            bool hit = ProfessorStealth != null && ProfessorStealth.TryApplyGraphiteBlind(cloudPos, 5.5f, 4.5f);
            if (!hit)
                NotifyToast("Đã hất tung đám mây bụi than chì! (Giáo sư đang đứng hơi xa đám bụi)", new Color(0.78f, 0.82f, 0.88f));
        }

        public void OnCaughtByProfessorInDay7Chase()
        {
            ResetChaseObstacles();
            Player?.ExitFocusMode();
            Player?.InitializeSpawn(new Vector3(-6.2f, 0.9f, 0.05f), 90f, 4f);
            Player?.AddCameraImpulse(0.015f);
            PencilRoomAudio.Instance?.PlayJamBuzzer();
            BroadcastForeman("Đừng hòng chạy thoát, #07! Đưa cây bút đó cho tôi!", 6.0f);
            NotifyToast("BỊ GIÁO SƯ CHẶN LẠI! Thử chạy lại từ Cầu Dao Tổng — dùng Thùng Keo & Bao Bột Chì cản lão!", new Color(0.98f, 0.34f, 0.26f));
        }

        public void TryOpenLockedCorridor()
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Cửa Kho Lưu Trữ bị khóa chặt từ phía bên trong... Có tiếng bước chân rất khẽ.", new Color(0.95f, 0.45f, 0.35f));
                return;
            }
            Profile.LockedCorridorOpen = !Profile.LockedCorridorOpen;
            SyncRoomEnvironment();
            PencilRoomAudio.Instance?.PlayPressClank();
            NotifyToast(Profile.LockedCorridorOpen
                ? "Cánh cửa Kho Lưu Trữ bật mở — trên ổ khóa có vết cạy mới từ #06! Giữ [Ctrl] đi khẽ."
                : "Bạn khép nhẹ cửa Kho Lưu Trữ.", new Color(0.45f, 0.90f, 0.98f));
            if (Profile.LockedCorridorOpen && Profile.Day == 6)
                ProfessorStealth?.RegisterNoise(new Vector3(3.8f, 0f, 5.2f), 0.35f, "Bản lề cửa rít nhẹ");
            PencilRoomSave.Save(Profile);
        }

        public void ForceArchiveDoorAjarForProfessor()
        {
            Profile.LockedCorridorOpen = true;
            if (CorridorDoorLeaf != null)
                CorridorDoorLeaf.transform.localRotation = Quaternion.Euler(0f, -92f, 0f);
            PencilRoomAudio.Instance?.PlayPressClank();
        }

        public void MarkEnteredArchiveDay6()
        {
            if (Profile.EnteredArchiveDay6) return;
            Profile.EnteredArchiveDay6 = true;
            Profile.MemoryLevel = Mathf.Min(100, Profile.MemoryLevel + 10);
            NotifyToast("Bạn đã lẻn vào Kho Lưu Trữ! Tìm Chìa Cầu Dao, Nhật ký & Hồ sơ #06 — nhớ nấp [F/Ctrl] nếu gây tiếng động!", new Color(0.45f, 0.90f, 0.98f));
            PencilRoomSave.Save(Profile);
        }

        public void CollectArchiveBreakerKey(GameObject propGo)
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Kho Lưu Trữ đang khóa.", new Color(0.85f, 0.55f, 0.35f));
                return;
            }
            if (Profile.HasBreakerKey)
            {
                NotifyToast("Bạn đã giữ Chìa Khóa Hộp Cầu Dao trong túi (dùng cho Ngày 7).", new Color(0.45f, 0.90f, 0.65f));
                return;
            }
            Profile.HasBreakerKey = true;
            Profile.EnteredArchiveDay6 = true;
            if (propGo != null) propGo.SetActive(false);
            PencilRoomAudio.Instance?.PlayInspectBell(true);
            NotifyToast("ĐÃ NHẶT: Chìa Khóa Hộp Cầu Dao (Mở Cầu Dao Tổng vào Ngày 7)! Cẩn thận tiếng động!", new Color(0.98f, 0.84f, 0.32f));
            ProfessorStealth?.RegisterNoise(Player != null ? Player.transform.position : new Vector3(5.68f, 0f, 8.80f), 0.80f, "Chìa khóa va chạm bàn sắt");
            PencilRoomSave.Save(Profile);
        }

        public void InteractArchiveDiary(Vector3 drawerPos)
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Ngăn kéo tem đỏ đang khóa.", new Color(0.85f, 0.55f, 0.35f));
                return;
            }
            bool firstTime = !Profile.HasDiary;
            Profile.HasDiary = true;
            Profile.EnteredArchiveDay6 = true;
            Profile.ListenedToOwnRecording_Day6 = true;
            Profile.CollectedCluesMask |= (1 << 5);

            ActivePopupTitle = "NHẬT KÝ CỦA GIÁO SƯ (BẰNG CHỨNG)";
            ActivePopupBody =
                "\"Con trai tôi sinh ra là một cái vỏ rỗng nguy hiểm — nó tự tay sát hại mẹ mình mà không hề biến sắc. Tôi không thể giao nó cho cảnh sát. Tôi buộc phải xích nó dưới tầng hầm để bảo vệ cả hai.\n\n" +
                "Nó chỉ suốt ngày vẽ nguệch ngoạc lên tường. Khi tôi đưa những cây bút chiết xuất cảm xúc xuống (#01 Vui đến #06 Ngạc nhiên), nét vẽ của nó bắt đầu run rẩy — nhưng nó vẫn chưa hiểu việc giết mẹ là sai.\n\n" +
                "Công nhân #07 là một họa sĩ ngập tràn ân hận sau vụ tai nạn. Sự Ân Hận nguyên chất từ cây bút #07 sẽ là mảnh ghép cuối cùng.\"";

            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
            if (firstTime && Profile.Day == 6)
            {
                _pendingArchiveNoiseLoudness = 0.86f;
                _pendingArchiveNoiseReason = "Ngăn kéo sắt rít mạnh";
            }
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void CollectArchiveFile06(GameObject propGo)
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Kho Lưu Trữ đang khóa.", new Color(0.85f, 0.55f, 0.35f));
                return;
            }
            bool firstTime = !Profile.HasFile06;
            Profile.HasFile06 = true;
            Profile.EnteredArchiveDay6 = true;
            Profile.CollectedCluesMask |= (1 << 5);
            if (propGo != null) propGo.SetActive(false);

            ActivePopupTitle = "HỒ SƠ #06 — NGẠC NHIÊN (BẰNG CHỨNG)";
            ActivePopupBody =
                "MÃ CÔNG NHÂN: #06  |  CẢM XÚC CHIẾT XUẤT: NGẠC NHIÊN\n" +
                "TRẠNG THÁI (ĐÓNG DẤU MỰC ĐỎ GẠCH CHÉO):\n" +
                "\"PHÁT HIỆN SỰ THẬT — ĐÃ XỬ LÝ.\"\n\n" +
                "Ghi chú tay của Giáo sư:\n" +
                "\"#06 chưa giao cây bút cuối nên giữ nguyên tỉnh táo, nghe thấy tiếng xích dưới sàn và cạy dở khóa Kho Lưu Trữ. Đã xử lý tại xưởng và tự niêm phong hộp #06. Cần dọn gấp thùng phế liệu trước khi đón #07.\"";

            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Red, false);
            if (firstTime && Profile.Day == 6)
            {
                _pendingArchiveNoiseLoudness = 0.82f;
                _pendingArchiveNoiseReason = "Tập hồ sơ va mạnh xuống bàn";
            }
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void InspectArchiveEmotionShelf()
        {
            Profile.EnteredArchiveDay6 = true;
            ActivePopupTitle = "KỆ LƯU TRỮ CẢM XÚC (#01 — #07)";
            ActivePopupBody =
                "Sáu chiếc hộp kim loại đã niêm phong kín, xếp thẳng hàng trên kệ:\n" +
                "• #01 — VUI (Đã niêm phong)\n" +
                "• #02 — BUỒN (Đã niêm phong)\n" +
                "• #03 — GIẬN DỮ (Đã niêm phong)\n" +
                "• #04 — SỢ HÃI (Đã niêm phong)\n" +
                "• #05 — GHÊ TỞM (Đã niêm phong)\n" +
                "• #06 — NGẠC NHIÊN (Băng niêm phong dán lệch, vội vàng)\n\n" +
                "Ở ô cuối cùng bên phải là một khoảng trống có đèn đỏ nhấp nháy:\n" +
                "► #07 — ÂN HẬN (ĐANG XỬ LÝ)";

            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayIntercomStatic();
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void ToggleArchiveHideSpot(Vector3 spotPos)
        {
            if (Player == null) return;
            if (!IsPlayerHidingInArchive)
            {
                _preHidePlayerPos = Player.transform.position;
                IsPlayerHidingInArchive = true;
                Vector3 hidePos = new Vector3(spotPos.x, 0.9f, spotPos.z);
                float lookYaw = spotPos.x < 3.8f ? 65f : -135f;
                Player.InitializeSpawn(hidePos, lookYaw, 6f);
                NotifyToast("Đã nấp sau tủ! Giữ im lặng chờ Giáo sư rời khỏi Kho Lưu Trữ ([F / Ctrl] để đứng dậy).", new Color(0.55f, 0.86f, 0.72f));
            }
            else
            {
                ExitArchiveHideSpot();
            }
        }

        public void ExitArchiveHideSpot()
        {
            if (!IsPlayerHidingInArchive) return;
            IsPlayerHidingInArchive = false;
            if (Player != null && _preHidePlayerPos.sqrMagnitude > 0.1f)
                Player.InitializeSpawn(_preHidePlayerPos, Player.transform.eulerAngles.y, 4f);
            NotifyToast("Đã bước ra khỏi chỗ nấp.", new Color(0.84f, 0.86f, 0.82f));
        }

        public void OnCaughtByProfessorInArchive()
        {
            IsPlayerHidingInArchive = false;
            Player?.ExitFocusMode();
            Player?.InitializeSpawn(new Vector3(0.8f, 0.9f, -0.2f), 180f, 4f);
            Player?.AddCameraImpulse(0.015f);
            PencilRoomAudio.Instance?.PlayJamBuzzer();
            BroadcastForeman("Công nhân #07! Tôi đã cảnh báo tuyệt đối KHÔNG ĐƯỢC bén mảng vào Kho Lưu Trữ! Quay lại bàn làm việc hoàn thành đơn hàng ngay!", 9.5f);
            NotifyToast("BỊ GIÁO SƯ PHÁT HIỆN! Bạn bị đẩy về xưởng chính (vật phẩm đã nhặt vẫn được giữ nguyên).", new Color(0.98f, 0.34f, 0.28f));
        }

        public void TryEnterBasementEnding()
        {
            if (!Profile.BasementHatchOpen)
            {
                NotifyToast("Nắp hầm Tầng Dưới đang khóa chốt điện. Cần dùng Chìa Khóa gạt Cầu Dao Tổng (tường Tây) vào Ngày 7!", new Color(0.85f, 0.68f, 0.30f));
                return;
            }
            if (Profile.PowerBreakerOn)
            {
                NotifyToast("Cần NGẮT Cầu Dao Tổng ở tường Tây trước khi mở nắp Hầm Tầng Dưới!", new Color(0.95f, 0.42f, 0.30f));
                return;
            }

            // Require the player to have actually crafted the #07 pencil (holding it or present in workshop)
            bool hasCraftedPencil07 = Player != null && Player.HeldItem != null && Player.HeldItem.IsFromBox7 && Player.HeldItem.Stage >= PencilStage.Assembled;
            if (!hasCraftedPencil07)
            {
                foreach (var it in FindObjectsByType<PencilItem>())
                {
                    if (it != null && it.IsFromBox7 && it.Stage >= PencilStage.Assembled)
                    {
                        hasCraftedPencil07 = true;
                        break;
                    }
                }
            }
            if (!hasCraftedPencil07)
            {
                NotifyToast("Bạn chưa chế tác xong cây bút #07 từ Hộp Niêm Phong! Hãy hoàn thiện cây bút #07 trước khi xuống hầm.", new Color(0.98f, 0.55f, 0.28f));
                return;
            }

            // Jump into Basement & lock hatch from inside (Point of No Return!) -> enter playable 3D Basement Climax!
            IsDay7ChaseActive = false;
            BasementLockedFromInside = true;
            IsInBasementClimax = true;
            HasSnappedPencil07 = false;
            HasUnlockedSonChains = false;
            Pencil07SnapProgress = 0f;
            _basementBangTimer = 1.6f;
            ProfessorStealth?.StopDay7Chase();
            if (BasementHatchLid != null) BasementHatchLid.transform.localRotation = Quaternion.identity;
            if (BasementSonChains != null) BasementSonChains.SetActive(true);
            if (BasementExitLight != null) BasementExitLight.color = new Color(0.95f, 0.24f, 0.20f);

            Profile.EnteredControlRoom_Day7 = true;
            Player?.ExitFocusMode();
            Player?.InitializeSpawn(new Vector3(3.8f, -4.60f, 1.35f), 0f, 4f);
            Player?.SetCursorLocked(true);
            PencilRoomAudio.Instance?.PlayPressClank();
            PencilRoomAudio.Instance?.PlayCreepyKnock();
            BroadcastForeman("(Tiếng Giáo sư đập rầm rầm trên nắp hầm): \"#07! MỞ RA! ĐỪNG BẺ CÂY BÚT ĐÓ!\"", 8.0f);
            NotifyToast("ĐÃ KHÓA CỨNG NẮP HẦM! Kiểm tra Tầng Hầm & GIỮ [CHUỘT TRÁI 2 GIÂY] để BẺ GÃY cây bút #07!", new Color(0.98f, 0.84f, 0.34f));
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void TriggerEndingB_CarveOwnName()
        {
            ChooseEndingB_Remember();
        }

        public void ChooseEndingB_Remember()
        {
            bool fullEvidence = Profile.HasDiary && Profile.HasFile06;
            string variantTag = fullEvidence
                ? "TRUE ENDING: ĐỐI DIỆN (BIẾN THỂ A — ĐỦ BẰNG CHỨNG)"
                : "TRUE ENDING: ĐỐI DIỆN (BIẾN THỂ B — THIẾU BẰNG CHỨNG)";
            string epilogue = fullEvidence
                ? "Khi bạn dẫn cảnh sát quay lại, tầng hầm đã trống không — cả Giáo sư lẫn cậu con trai đều đã biến mất, chỉ còn vài nét vẽ nguệch ngoạc và mùi bụi than chì.\n\n" +
                  "[BẰNG CHỨNG: NHẬT KÝ GIÁO SƯ ✓  |  HỒ SƠ #06 ✓]\n" +
                  "Cảnh sát chính thức phát lệnh truy nã hai cha con và xác nhận danh tính của Công nhân #06, trả tên anh ta về với gia đình."
                : "Khi bạn dẫn cảnh sát quay lại, tầng hầm đã trống không — cả Giáo sư lẫn cậu con trai đều đã biến mất, chỉ còn vài nét vẽ nguệch ngoạc và mùi bụi than chì.\n\n" +
                  $"[BẰNG CHỨNG: NHẬT KÝ GIÁO SƯ {(Profile.HasDiary ? "✓" : "✗")}  |  HỒ SƠ #06 {(Profile.HasFile06 ? "✓" : "✗")}]\n" +
                  "Vì thiếu bằng chứng xác thực, cảnh sát nghi ngờ lời khai của bạn và khép hồ sơ. #06 vẫn mãi là một cái tên mất tích.";

            TriggerEnding(
                variantTag,
                "Bạn tự tay bẻ gãy đôi cây bút #07 dưới tầng hầm. Giọng Giáo sư phía trên lập tức im bặt.\n" +
                "100% ký ức về khuôn mặt, giọng nói của cô ấy và nỗi ân hận trào ngược lại trọn vẹn. Bạn mở khóa xích cho cậu thiếu niên hoảng loạn, rồi mở cửa thoát hiểm chạy đi báo cảnh sát.\n\n" +
                epilogue + "\n\n" +
                "Vài tuần sau, đi ngang qua góc phố, bạn thấy tờ rơi dán trên cột điện: \"Xóa bỏ một đoạn ký ức — Miễn phí.\" Bạn lặng lẽ bước qua.\n" +
                "Dưới ánh nắng ấm áp, bàn tay bạn cầm một cây bút chì bình thường, đặt nét vẽ đầu tiên phác thảo chân dung người yêu."
            );
        }

        public void ChooseEndingC_TakeOver()
        {
            TriggerEnding(
                "KẾT THÚC C: TIẾP QUẢN HỆ THỐNG (QUẢN ĐỐC MỚI)",
                "Trên màn hình tầng hầm hiện: 'QUẢN ĐỐC: HỆ THỐNG ĐIỀU PHỐI KÝ ỨC — TRẠNG THÁI: CẦN NGƯỜI VẬN HÀNH.'\n\n" +
                "\"Tôi không phải kẻ giữ ông lại. Tôi là phần còn lại của người đầu tiên chọn quên.\"\n\n" +
                "Bạn ngồi xuống chiếc ghế thép và bật micro liên lạc lên xưởng trên:\n" +
                "\"Công nhân #05. Chào buổi sáng. Hôm nay là ngày làm việc đầu tiên của ông.\""
            );
        }

        public void ChooseEndingC_Unplug()
        {
            TriggerEnding(
                "KẾT THÚC C2: RÚT PHÍCH CẮM — GIẢI PHÓNG KÝ ỨC",
                "Bạn rút phích cắm lõi điều khiển. Hệ thống Quản đốc tắt ngấm.\n\n" +
                "Tiếng gõ, tiếng khóc và hàng trăm giọng nói dội khắp xưởng khi dữ liệu graphite tràn ra. Cánh cửa thép bật mở — bạn thoát ra ngoài, không biết mình vừa giải phóng điều gì."
            );
        }

        public void ChooseEndingC_DestroySystem()
        {
            Profile.DestroyedSystem_Day7 = true;
            TriggerEnding(
                "KẾT THÚC C3: PHÁ HỦY TOÀN BỘ HỆ THỐNG",
                "Bạn đốt sạch hồ sơ, đập vỡ hộp graphite #07 và ngắt sập toàn bộ bảng điều phối.\n\n" +
                "Trong màn khói bụi chì mịt mù, không còn ai có thể xóa hay kiểm soát ký ức của người khác nữa — bạn từ chối cả việc quên lẫn việc điều khiển."
            );
        }

        public void ContinueNextCyclePreservingCarving()
        {
            int loops = Profile.LoopResetCount;
            int clues = Profile.CollectedCluesMask;
            int echoes = Profile.MemoryEchoesMask;
            PencilRoomSave.Delete();
            Profile = new PencilRoomProfile
            {
                LoopResetCount = loops,
                CollectedCluesMask = clues,
                MemoryEchoesMask = echoes
            };
            foreach (var item in FindObjectsByType<PencilItem>())
                if (item != null) Destroy(item.gameObject);
            ScreenState = RoomScreenState.Playing;
            Player?.InitializeSpawn(_spawnPos, 48f, 4f);
            Player?.SetCursorLocked(true);
            SyncRoomEnvironment();
            PencilRoomSave.Save(Profile);
            BroadcastForeman(GetCurrentOrder().ForemanInstruction, 9.0f);
            Hud?.RefreshAll();
        }

        public void InteractLoreClue(int idx)
        {
            if (idx < 0 || idx >= LoreClueTitles.Length) return;
            Profile.CollectedCluesMask |= (1 << idx);
            ActivePopupTitle = LoreClueTitles[idx];
            ActivePopupBody = LoreClueTexts[idx];
            ScreenState = RoomScreenState.LorePopup;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayIntercomStatic();
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void CloseLorePopup()
        {
            ScreenState = RoomScreenState.Playing;
            Player?.SetCursorLocked(true);
            if (_pendingArchiveNoiseLoudness > 0f)
            {
                float loud = _pendingArchiveNoiseLoudness;
                string reason = _pendingArchiveNoiseReason;
                _pendingArchiveNoiseLoudness = 0f;
                _pendingArchiveNoiseReason = null;
                ProfessorStealth?.RegisterNoise(Player != null ? Player.transform.position : new Vector3(3.8f, 0f, 8.6f), loud, reason);
            }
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

        public void BroadcastForeman(string line, float dur = 7.5f)
        {
            ForemanSpeech = $"[LOA GIÁO SƯ]: {line}";
            ForemanSpeechTimer = dur;
            PencilRoomAudio.Instance?.PlayIntercomStatic();
        }

        public void NotifyToast(string msg, Color col)
        {
            ToastMessage = msg;
            ToastColor = col;
            ToastTimer = 2.6f;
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
            ImpactStampText = text;
            ImpactStampColor = col;
            ImpactStampTimer = 1.85f;
        }

        private void TriggerEnding(string title, string body)
        {
            string clipName = title.Contains("TỜ GIẤY TRẮNG")
                ? "Ending_False"
                : (title.Contains("BIẾN THỂ A") ? "Ending_True_A" : "Ending_True_B");

            void ShowEndingCard()
            {
                EndingTitle = title;
                EndingBody = body;
                Profile.EndingReached = title;
                ScreenState = RoomScreenState.EndingReached;
                Player?.ExitFocusMode();
                Player?.SetCursorLocked(false);
                PencilRoomSave.Save(Profile);
                Hud?.RefreshAll();
            }

            var cm = CutsceneTransitionManager.Instance;
            if (cm != null)
                cm.PlayCutscene(clipName, null, ShowEndingCard, 0.70f);
            else
                ShowEndingCard();
        }
    }
}
