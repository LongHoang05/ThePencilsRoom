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
        EndingReached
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
        public GameObject LinhPaintingProp;
        public Light LinhMemoryLight;
        public GameObject MemoryFlowerProp;
        public Transform ExhaustFanBlades;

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
        public bool IsGameplayActive => ScreenState == RoomScreenState.Playing;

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

        private bool _wallKnockPlayedToday;
        private bool _day5SlipPlayed;
        private float _flickerTimer;
        public float MachinesPausedTimer { get; private set; }

        private static readonly OrderSpec[] DemoOrders =
        {
            new OrderSpec {
                OrderNumber = 1, Day = 1, CodeName = "Đơn #001 — Công nhân #04",
                RequiredCount = 3, RequiredColor = PencilColor.Natural, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.C,
                DueHour = 18f, ForbidMachines = false, NoBranding = false, RewardCredits = 180, ReputationGain = 20,
                ForemanInstruction = "Công nhân #04. Chào buổi sáng. Hôm nay là ngày đầu tiên của ông. Giao 3 cây bút gỗ tự nhiên HB (không cần sơn hay tẩy). Xưởng không thích lãng phí.",
                CreepyMemo = "\"Không cần sơn. Không cần tẩy. Chỉ cần chúng viết được.\""
            },
            new OrderSpec {
                OrderNumber = 2, Day = 2, CodeName = "Đơn #002 — Ai đã ở đây?",
                RequiredCount = 6, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = false, NoBranding = false, RewardCredits = 320, ReputationGain = 35,
                ForemanInstruction = "Hôm nay cần 6 cây Vàng HB, hạng B trở lên. Sơn phải phủ đều. Nếu thấy màu bất thường, bỏ ngay vào thùng loại bỏ.",
                CreepyMemo = "\"Sơn phải phủ đều. Không để lại vệt tay.\""
            },
            new OrderSpec {
                OrderNumber = 3, Day = 3, CodeName = "Đơn #003 — Graphite nhớ",
                RequiredCount = 8, RequiredColor = PencilColor.Black, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 19f, ForbidMachines = false, NoBranding = true, RewardCredits = 480, ReputationGain = 45,
                ForemanInstruction = "8 cây Đen 2B, hạng B. Graphite phải khô — tuyệt đối KHÔNG mở hộp số 7 đã niêm phong.",
                CreepyMemo = "\"Graphite phải khô. Đừng dùng graphite từ hộp số 7.\""
            },
            new OrderSpec {
                OrderNumber = 4, Day = 4, CodeName = "Đơn #004 — Đơn hàng từ đâu?",
                RequiredCount = 10, RequiredColor = PencilColor.Teal, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.B,
                DueHour = 17f, ForbidMachines = false, NoBranding = false, RewardCredits = 680, ReputationGain = 60,
                ForemanInstruction = "10 cây Xanh HB trước 17:00. Quy định yêu cầu mỗi cây mang ký ức về mưa. Máy cắt rãnh đã mở trong [Tab].",
                CreepyMemo = "\"Mỗi cây phải chứa một ký ức về mưa.\""
            },
            new OrderSpec {
                OrderNumber = 5, Day = 5, CodeName = "Đơn #005 — Quản đốc không phải người",
                RequiredCount = 12, RequiredColor = PencilColor.Red, RequiredGrade = GraphiteGrade.B4, MinQualityGrade = QualityGrade.A,
                DueHour = 20f, ForbidMachines = false, NoBranding = true, RewardCredits = 880, ReputationGain = 75,
                ForemanInstruction = "12 cây Đỏ 4B, hạng A. KHÔNG đọc nội dung ký ức và không để lại dấu vết. Đừng ngắt quy trình máy.",
                CreepyMemo = "\"Không được đọc nội dung ký ức. Không để lại bất kỳ dấu vết nào.\""
            },
            new OrderSpec {
                OrderNumber = 6, Day = 6, CodeName = "Đơn #006 — Bạn đã chọn quên",
                RequiredCount = 4, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = true, NoBranding = true, RewardCredits = 1050, ReputationGain = 95,
                ForemanInstruction = "Công nhân #04. Cửa Kho Lưu Trữ đã mở khóa — lấy nguyên liệu chuẩn bị cho ngày mai. Cấm dùng máy. Đừng mở ngăn kéo có tem đỏ.",
                CreepyMemo = "\"Cấm dùng máy. Đừng mở ngăn kéo có tem đỏ.\""
            },
            new OrderSpec {
                OrderNumber = 7, Day = 7, CodeName = "Đơn #007 — Lựa chọn cuối cùng",
                RequiredCount = 1, RequiredColor = PencilColor.Black, RequiredGrade = GraphiteGrade.B4, MinQualityGrade = QualityGrade.A,
                DueHour = 12f, ForbidMachines = true, NoBranding = true, RewardCredits = 1500, ReputationGain = 150,
                ForemanInstruction = "Đây là cây cuối cùng: 1 bút Đen 4B Hạng A. Graphite phải lấy từ Hộp số 7.",
                CreepyMemo = "\"Đây là cây cuối cùng. Graphite phải lấy từ hộp số 7.\""
            }
        };

        public static readonly string[] LoreClueTitles =
        {
            "Mảnh Giấy Trên Bàn & Ảnh Cháy (#1)",
            "Hộp #02 & Ghi Chú Tiếng Gõ (#2)",
            "Sổ Kiểm Tra Cũ (#3)",
            "Bản Vẽ Tầng Dưới (#4)",
            "Hồ Sơ Nhân Viên #04 (#5)",
            "Thư Ướt Nước Mưa (#6)"
        };

        public static readonly string[] LoreClueTexts =
        {
            "Trên bàn chỉ có mảnh giấy \"Đừng tin những gì bạn nhớ\" và tấm ảnh cháy có bốn chiếc ghế: \"Chúng ta từng bốn người.\"",
            "\"Nếu ông nghe thấy tiếng gõ, đừng trả lời. Nó không gõ để được mở cửa. Nó gõ để kiểm tra ông còn nghe không.\"",
            "\"Sản phẩm lỗi không phải là lỗi. Sản phẩm lỗi là ký ức chưa đủ ổn định. Nếu nó viết ra điều gì, hãy ghi lại — nếu nói tên ai, đừng ghi lại.\"",
            "Sơ đồ đường ống chạy thẳng xuống dưới sàn, ghi một khu vực không đánh số: \"TẦNG DƯỚI — KHÔNG CÓ TRÊN SƠ ĐỒ.\"",
            "Ảnh thẻ #04 là khuôn mặt của bạn. Ngày vào làm ghi \"Hôm nay\". Dòng cuối: \"Yêu cầu tự nguyện: xóa toàn bộ ký ức liên quan đến [bị che].\"",
            "\"Nếu ông nhận được thư này, nghĩa là tôi vẫn còn nhớ ông. Đừng giao lô hàng ngày mai. Đừng để nó lấy tên con.\""
        };

        private readonly Vector3 _spawnPos = new Vector3(-5.2f, 0.9f, -3.4f);

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Profile = PencilRoomSave.Load();
            ResolveRefs();
        }

        private void ResolveRefs()
        {
            if (Player == null) Player = FindAnyObjectByType<PlayerController>();
            if (Hud == null) Hud = FindAnyObjectByType<PencilRoomHud>();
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
            foreach (var item in FindObjectsByType<PencilItem>())
                if (item != null) Destroy(item.gameObject);
            ScreenState = RoomScreenState.Playing;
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
                if (ScreenState == RoomScreenState.Playing && kb.tabKey.wasPressedThisFrame)
                {
                    OpenClipboard();
                    return;
                }
                if (ScreenState == RoomScreenState.ClipboardOpen && (kb.tabKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
                {
                    CloseClipboard();
                    return;
                }
                if (ScreenState == RoomScreenState.LorePopup && (kb.escapeKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
                {
                    CloseLorePopup();
                    return;
                }
            }

            if (ToastTimer > 0f) ToastTimer -= Time.deltaTime;
            if (ImpactStampTimer > 0f) ImpactStampTimer -= Time.deltaTime;
            if (ForemanSpeechTimer > 0f) ForemanSpeechTimer -= Time.deltaTime;
            if (MachinesPausedTimer > 0f) MachinesPausedTimer -= Time.deltaTime;

            if (ScreenState != RoomScreenState.Playing) return;

            // Advance shift clock subtly (~1 in-game hour = 40s)
            Profile.HourOfDay += Time.deltaTime / 40f;
            if (Profile.HourOfDay >= 23.9f) Profile.HourOfDay = 23.9f;

            // Day 1-5 Environmental Beats: Wall knocks (Day 1 late / Day 2 / Day 5 rhythm 3-pause-4) & Day 5 slip-up
            if (Profile.Day >= 1 && !_wallKnockPlayedToday && ((Profile.Day == 1 && Profile.OrderCompletedToday) || Profile.HourOfDay >= 10.5f))
            {
                _wallKnockPlayedToday = true;
                PencilRoomAudio.Instance?.PlayCreepyKnock();
                string kMsg = Profile.Day == 5
                    ? "Tiếng gõ từ tường theo nhịp: 3 nhịp — dừng — 4 nhịp... '#03 CÒN ĐÂY.'"
                    : "Có tiếng gõ rất chậm từ phía sau bức tường...";
                NotifyToast(kMsg, new Color(0.95f, 0.55f, 0.45f));
            }
            if (Profile.Day == 5 && !_day5SlipPlayed && Profile.HourOfDay >= 11.2f)
            {
                _day5SlipPlayed = true;
                BroadcastForeman("Công nhân #03, tiến độ— ... xin lỗi. Công nhân #04. #03 không còn trong danh sách nhân sự.", 9.0f);
            }

            StepLightingAtmosphere();
            StepPostAndMemoryAtmosphere();
            StepMechanicalAndSignPolish();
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

            // Fog subtly shifts from cool industrial #2E3842 to warmer rain-slate #526373 as memories surface
            Color coldFog = new Color(0.18f, 0.22f, 0.26f);
            Color warmFog = new Color(0.32f, 0.39f, 0.45f);
            RenderSettings.fogColor = Color.Lerp(coldFog, warmFog, mem01);

            bool inFocus = Player != null && Player.IsFocusMode;
            if (_colorAdj != null)
            {
                Color coldTint = new Color(0.99f, 1.00f, 1.01f);
                Color warmTint = new Color(1.05f, 0.99f, 0.92f);
                _colorAdj.colorFilter.value = Color.Lerp(coldTint, warmTint, mem01);
                _colorAdj.postExposure.value = Mathf.Lerp(_colorAdj.postExposure.value, inFocus ? 1.34f : 1.18f, Time.deltaTime * 6f);
                _colorAdj.contrast.value = inFocus ? 15f : 14f;
                _colorAdj.saturation.value = Mathf.Lerp(10f, 18f, mem01) + (inFocus ? 4f : 0f);
            }
            if (_vignette != null)
            {
                _vignette.intensity.value = Profile.PowerBreakerOn ? Mathf.Lerp(0.16f, 0.12f, mem01) : 0.30f;
            }
            if (_dof != null)
            {
                bool closeFocus = inFocus || (Player != null && Player.IsInspecting) || ScreenState == RoomScreenState.LorePopup;
                _dof.active = closeFocus;
                if (closeFocus)
                {
                    _dof.gaussianStart.value = inFocus ? 0.90f : 0.65f;
                    _dof.gaussianEnd.value = inFocus ? 3.10f : 2.30f;
                    _dof.gaussianMaxRadius.value = 0.55f;
                }
            }
        }

        private void StepLightingAtmosphere()
        {
            if (CeilingFluorescents == null) return;
            _flickerTimer -= Time.deltaTime;
            if (_flickerTimer > 0f) return;
            _flickerTimer = Random.Range(0.20f, 0.75f);

            bool anyJam = Profile.GrooveMachineJammed || Profile.GraphiteMachineJammed;
            for (int i = 0; i < CeilingFluorescents.Length; i++)
            {
                var lt = CeilingFluorescents[i];
                if (lt == null) continue;
                if (!Profile.PowerBreakerOn)
                {
                    lt.color = new Color(0.698f, 0.227f, 0.180f); // Art Bible #B23A2E emergency red
                    lt.intensity = i == 0 ? 0.65f : 0f;
                    continue;
                }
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
            if (Profile.Day >= 6) Profile.LockedCorridorOpen = true;
            if (Profile.Day >= 7) Profile.BasementHatchOpen = true;

            if (CorridorDoorLeaf != null) CorridorDoorLeaf.SetActive(!Profile.LockedCorridorOpen);
            if (BasementHatchLid != null) BasementHatchLid.transform.localRotation = Profile.BasementHatchOpen ? Quaternion.Euler(-78f, 0f, 0f) : Quaternion.identity;
            if (GrooveMachineVisual != null) GrooveMachineVisual.SetActive(Profile.HasGrooveMachine);
            if (GraphiteMachineVisual != null) GraphiteMachineVisual.SetActive(Profile.HasGraphiteMachine);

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
                    Profile.LoopResetCount = Mathf.Max(5, Profile.LoopResetCount + 1);
                    TriggerEnding(
                        "KẾT THÚC A: TIẾP TỤC QUÊN",
                        "Cửa giao hàng đóng lại sau cây bút Đen 4B cuối cùng từ Hộp #07.\n\nLoa phát thanh nói chậm rãi:\n\"Công nhân #04. Hiệu suất vượt mong đợi. Chu kỳ làm việc đã hoàn tất. Ông có quyền được nghỉ.\"\n\nKhí lạnh bắt đầu phả từ ống thông gió. Bạn nhìn lại mặt bàn một lần cuối — rồi quay về Ngày 01 với dòng chữ mới khắc sâu: \"LẦN THỨ 0" + Profile.LoopResetCount + ". ĐỪNG QUÊN CÔ ẤY.\""
                    );
                }
                else
                {
                    SyncRoomEnvironment();
                    TriggerPostOrderReturnDrop(Profile.Day);
                    if (Profile.Day == 4 && !Profile.Day4LetterTriggered)
                    {
                        Profile.Day4LetterTriggered = true;
                        ScreenState = RoomScreenState.Day4LetterChoice;
                        Player?.SetCursorLocked(false);
                    }
                    else
                    {
                        BroadcastForeman(Profile.Day == 3
                            ? "Ông đã xử lý 8 đơn vị. Tốt. Ngày mai sẽ mở máy cắt rãnh — dễ hơn không có nghĩa là ít quan trọng hơn."
                            : $"Hoàn thành {ord.CodeName}! Thưởng +{ord.RewardCredits} Credits. Kiểm tra khay giao hàng xem có gì trả ngược, rồi về Giường [F] ngủ sang Ngày {Profile.Day + 1}.", 9.0f);
                    }
                }
            }

            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void TriggerPostOrderReturnDrop(int day)
        {
            int bit = 1 << day;
            if ((Profile.ReturnDropsMask & bit) != 0) return;
            if (day != 1 && day != 3 && day != 5) return;

            Profile.ReturnDropsMask |= bit;
            PencilRoomAudio.Instance?.PlayReturnDropChute();

            Vector3 dropPos = DeliveryReturnSpawn != null ? DeliveryReturnSpawn.position : new Vector3(7.15f, 1.12f, -1.6f);
            var ev = SpawnItem(RawPartKind.PencilWorkpiece, dropPos);
            ev.Stage = PencilStage.Completed;
            ev.IsReturnedEvidence = true;
            ev.HasSecretText = true;

            if (day == 1)
            {
                ev.Color = PencilColor.Natural;
                ev.Grade = GraphiteGrade.HB;
                ev.SecretCarvedText = "4 GHẾ — CHÚNG TA";
                ev.MemoryWhisper = "Cửa đẩy ngược ra một phong bì chứa mảnh ảnh cháy: 4 chiếc ghế quanh bàn làm việc — 'Chúng ta từng bốn người.'";
            }
            else if (day == 3)
            {
                ev.Color = PencilColor.Black;
                ev.Grade = GraphiteGrade.B2;
                ev.SecretCarvedText = "#03 x 37";
                ev.MemoryWhisper = "Cây bút lỗi từ Ngày 3 ghi: '#03 đã viết tên mình 37 lần. Bây giờ không còn ai nhớ tên ấy.'";
            }
            else
            {
                ev.Color = PencilColor.Red;
                ev.Grade = GraphiteGrade.B4;
                ev.SecretCarvedText = "#03 CÒN ĐÂY";
                ev.MemoryWhisper = "Vết chì 4B Đỏ khắc mảnh giấy chỉ lối xuống Tầng Hầm Điều Khiển dưới sàn.";
            }
            ev.RefreshVisuals();
            NotifyToast($"CẠCH! Cửa Giao Hàng vừa đẩy ngược ra một vật chứng! ({ev.SecretCarvedText})", new Color(0.95f, 0.62f, 0.35f));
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
                Profile.Day++;
                Profile.ActiveOrderIndex = Profile.Day - 1;
                Profile.DeliveredToday = 0;
                Profile.RejectedToday = 0;
                Profile.OrderCompletedToday = false;
                Profile.HourOfDay = 8.0f;
                _wallKnockPlayedToday = false;

                SyncRoomEnvironment();
                PencilRoomSave.Save(Profile);
                BroadcastForeman(GetCurrentOrder().ForemanInstruction, 9.5f);
                NotifyToast($"NGÀY {Profile.Day}/7 BẮT ĐẦU", new Color(0.40f, 0.88f, 0.98f));
                Hud?.RefreshAll();
            }
        }

        public void ToggleMasterPowerBreaker()
        {
            Profile.PowerBreakerOn = !Profile.PowerBreakerOn;
            _flickerTimer = 0f;
            StepLightingAtmosphere();
            PencilRoomAudio.Instance?.PlayPressClank();
            NotifyToast(Profile.PowerBreakerOn ? "Đã BẬT cầu dao điện phòng máy." : "Đã NGẮT cầu dao tổng! Đèn khẩn cấp bật sáng đỏ.", new Color(0.95f, 0.78f, 0.25f));

            if (Profile.Day >= 7 && !Profile.PowerBreakerOn)
            {
                BroadcastForeman("Ông thật sự muốn nhớ lại sao, #04? Khi dừng lọc, tất cả ký ức cũ sẽ tràn ra...", 8.5f);
            }
            PencilRoomSave.Save(Profile);
        }

        public void TryOpenLockedCorridor()
        {
            if (Profile.Day < 6)
            {
                NotifyToast("Cửa bị khóa chốt từ phía bên kia... Có tiếng bước chân rất khẽ.", new Color(0.95f, 0.45f, 0.35f));
                return;
            }
            Profile.LockedCorridorOpen = true;
            SyncRoomEnvironment();
            PencilRoomAudio.Instance?.PlayPressClank();
            NotifyToast("Cánh cửa hành lang lưu trữ bật mở!", new Color(0.45f, 0.90f, 0.98f));
            PencilRoomSave.Save(Profile);
        }

        public void TryEnterBasementEnding()
        {
            if (!Profile.BasementHatchOpen)
            {
                NotifyToast("Nắp hầm Tầng Dưới đang hàn kín.", new Color(0.85f, 0.68f, 0.30f));
                return;
            }
            if (Profile.PowerBreakerOn)
            {
                NotifyToast("Cần NGẮT Cầu Dao Tổng ở tường trước khi mở nắp Tầng Dưới!", new Color(0.95f, 0.42f, 0.30f));
                return;
            }

            Profile.EnteredControlRoom_Day7 = true;
            ScreenState = RoomScreenState.BasementChoice;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayIntercomStatic();
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }

        public void TriggerEndingB_CarveOwnName()
        {
            ChooseEndingB_Remember();
        }

        public void ChooseEndingB_Remember()
        {
            TriggerEnding(
                "KẾT THÚC B: NHỚ LẠI — CÓ NHỮNG ĐIỀU KHÔNG NÊN BỊ XÓA",
                "Bạn khắc chính tên mình lên cây bút Đen từ Hộp #07. Khi gọt qua lớp chì, ký ức bị nén vỡ òa:\n" +
                "Tiếng mưa, tiếng cửa đóng, lời xin lỗi chưa kịp nói và khuôn mặt người thân bạn từng cầu xin được quên.\n\n" +
                "Quản đốc cảnh báo: \"Ông đang mở khóa dữ liệu chưa được xử lý.\"\n" +
                "Bạn trả lời: \"Tôi muốn nhớ.\" Cửa giao hàng mở toang ra hành lang đầy tiếng mưa. Bạn bước ra, mang theo trọn vẹn cả ký ức lẫn nỗi đau."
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
            if (Profile.Day == 6 && Profile.ListenedToOwnRecording_Day6 && !Profile.BasementHatchOpen)
            {
                Profile.BasementHatchOpen = true;
                SyncRoomEnvironment();
                NotifyToast("[Giọng nói của chính bạn trong bóng tối]: \"Đừng mở tầng dưới.\"", new Color(0.88f, 0.72f, 0.96f));
                BroadcastForeman("Công nhân #04. Ngày mai là ngày cuối cùng của chu kỳ. Sau đó, ông sẽ được nghỉ... nghỉ... nghỉ...", 9.0f);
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
            ForemanSpeech = $"[LOA QUẢN ĐỐC]: {line}";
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
            EndingTitle = title;
            EndingBody = body;
            Profile.EndingReached = title;
            ScreenState = RoomScreenState.EndingReached;
            Player?.SetCursorLocked(false);
            PencilRoomSave.Save(Profile);
            Hud?.RefreshAll();
        }
    }
}
