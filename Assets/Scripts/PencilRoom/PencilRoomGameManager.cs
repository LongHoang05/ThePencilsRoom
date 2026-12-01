using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom
{
    public enum RoomScreenState
    {
        Title,
        Playing,
        ClipboardOpen,
        LorePopup,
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

        public string LastInspectSummary { get; private set; } = "";
        public string EndingTitle { get; private set; } = "";
        public string EndingBody { get; private set; } = "";

        private bool _wallKnockPlayedToday;
        private float _flickerTimer;

        private static readonly OrderSpec[] DemoOrders =
        {
            new OrderSpec {
                OrderNumber = 1, Day = 1, CodeName = "Đơn #001 — Ca Đầu (Vàng HB)",
                RequiredCount = 2, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.C,
                DueHour = 19f, ForbidMachines = false, NoBranding = false, RewardCredits = 160, ReputationGain = 20,
                ForemanInstruction = "Công nhân #04. Đơn hàng đã đến. Vết graphite trên tay sẽ không rửa sạch đâu — hãy gọt, lắp chì HB, sơn vàng và giao 2 cây cho đúng.",
                CreepyMemo = "\"Ngày vào làm bị bôi mờ. Trên cổ tay bạn dính đầy bụi chì.\""
            },
            new OrderSpec {
                OrderNumber = 8, Day = 2, CodeName = "Đơn #008 — Sắc Đỏ Cửa Đóng",
                RequiredCount = 3, RequiredColor = PencilColor.Red, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.B,
                DueHour = 19f, ForbidMachines = false, NoBranding = false, RewardCredits = 280, ReputationGain = 35,
                ForemanInstruction = "Hôm nay cần 3 cây Đỏ HB, hạng B trở lên. Màu đỏ dễ kích động trí nhớ tồn dư — nếu nghe tiếng cửa đóng trong đầu, cứ tiếp tục mài.",
                CreepyMemo = "\"Màu đỏ khiến tôi nhớ tiếng cửa đóng. Đừng dùng nó vào ban đêm.\""
            },
            new OrderSpec {
                OrderNumber = 14, Day = 3, CodeName = "Đơn #014 — Lô Hàng Không Nhãn",
                RequiredCount = 4, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = false, NoBranding = true, RewardCredits = 420, ReputationGain = 45,
                ForemanInstruction = "4 cây Vàng HB, KHÔNG đóng nhãn xưởng. Graphite mới nhập bắt đầu vang vọng cảm xúc cũ — đừng chú ý khi gọt ra âm thanh lạ.",
                CreepyMemo = "\"Nhãn hàng bị xé vội, chỉ còn một chữ: 'Không để lại—'\""
            },
            new OrderSpec {
                OrderNumber = 21, Day = 4, CodeName = "Đơn #021 — Hoài Niệm Xanh 2B",
                RequiredCount = 5, RequiredColor = PencilColor.Teal, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 18.5f, ForbidMachines = false, NoBranding = false, RewardCredits = 650, ReputationGain = 60,
                ForemanInstruction = "Mở khu máy tự động ($800 / $650 trong [Tab]). Máy xử lý hàng loạt giúp san phẳng cảm xúc còn sót trong graphite. Cần 5 cây Xanh 2B.",
                CreepyMemo = "\"Cửa không khóa. Cửa chỉ không dẫn đến nơi bạn muốn về.\""
            },
            new OrderSpec {
                OrderNumber = 29, Day = 5, CodeName = "Đơn #029 — Xử Lý Ký Ức Tồn Dư",
                RequiredCount = 5, RequiredColor = PencilColor.Red, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = false, NoBranding = false, RewardCredits = 780, ReputationGain = 70,
                ForemanInstruction = "Đơn 5 cây Đỏ 2B. Đừng ngắt Cầu Dao Tổng — nếu ngừng lọc, toàn bộ ký ức chưa xử lý của #01, #02, #03 sẽ tràn ra khỏi chì.",
                CreepyMemo = "\"Đơn hàng không đến từ trên. Chúng đến từ những người vẫn còn nhớ.\""
            },
            new OrderSpec {
                OrderNumber = 33, Day = 6, CodeName = "Đơn #033 — CẤM DÙNG MÁY (2B)",
                RequiredCount = 4, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = true, NoBranding = true, RewardCredits = 950, ReputationGain = 90,
                ForemanInstruction = "Đơn này CẤM DÙNG MÁY — máy sẽ làm hỏng lớp ký ức cần giữ nguyên vẹn. Hành lang Kho Lưu Trữ đã mở chốt, đừng xem hồ sơ cũ của chính mình.",
                CreepyMemo = "\"CẤM DÙNG MÁY. Hệ thống muốn kiểm tra bàn tay của người còn sống.\""
            },
            new OrderSpec {
                OrderNumber = 37, Day = 7, CodeName = "Đơn #037 — ĐƠN CUỐI (4B ĐEN)",
                RequiredCount = 4, RequiredColor = PencilColor.Black, RequiredGrade = GraphiteGrade.B4, MinQualityGrade = QualityGrade.A,
                DueHour = 20f, ForbidMachines = true, NoBranding = true, RewardCredits = 1500, ReputationGain = 150,
                ForemanInstruction = "Tôi không giữ ông lại, #04. Tôi chỉ đang giữ ông khỏi những điều ông đã chọn quên. Làm 4 cây Đen 4B Hạng A (cấm máy) — hoặc tự xuống Tầng Hầm.",
                CreepyMemo = "\"Bạn có thể làm cho mọi thứ sạch sẽ — nhưng có những điều không nên bị xóa.\""
            }
        };

        public static readonly string[] LoreClueTitles =
        {
            "Mảnh Giấy Rớt Từ Cửa Giao Hàng (#1)",
            "Nhãn Hàng Bị Xé Dở (#2)",
            "Cây Bút Cũ Của #03 (#3)",
            "Vết Khắc Sau Tủ Sắt (#4)",
            "Băng Radio Trong Kho (#5)",
            "Hồ Sơ Nhân Viên #04 (#6)"
        };

        public static readonly string[] LoreClueTexts =
        {
            "\"Màu đỏ khiến tôi nhớ tiếng cửa đóng. Đừng dùng nó vào ban đêm.\"",
            "Nhãn lô #014 bị bóc gấp đến rách nửa trang, chỉ còn hàng chữ run rẩy: \"Không để lại—\"",
            "Trên thân một cây bút chì sứt mẻ, ai đó đã khắc chi chít: \"#03 đã viết tên mình 37 lần. Bây giờ không còn ai nhớ tên ấy.\"",
            "Dòng chữ cào sâu bằng đầu chì 4B sau mép tủ: \"Cửa không khóa. Cửa chỉ không dẫn đến nơi bạn muốn về.\"",
            "Băng radio rè điên dại: \"...Đơn hàng không đến từ trên. Chúng đến từ những người vẫn còn nhớ — và trả tiền để quên.\"",
            "Ảnh thẻ trên hồ sơ #04 là KHUÔN MẶT BẠN. Mục 'Ngày vào làm' ghi HÔM NAY; toàn bộ các ngày trước đó bị tô kín bằng graphite dày — dưới cùng là chữ ký của chính bạn xin xóa ký ức."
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
            if (ForemanSpeechTimer > 0f) ForemanSpeechTimer -= Time.deltaTime;

            if (ScreenState != RoomScreenState.Playing) return;

            // Advance shift clock subtly (~1 in-game hour = 40s)
            Profile.HourOfDay += Time.deltaTime / 40f;
            if (Profile.HourOfDay >= 23.9f) Profile.HourOfDay = 23.9f;

            // Space with Memory: Day 2 wall knock event + Day 5+ flickering lights
            if (Profile.Day >= 2 && !_wallKnockPlayedToday && Profile.HourOfDay >= 10.5f)
            {
                _wallKnockPlayedToday = true;
                PencilRoomAudio.Instance?.PlayCreepyKnock();
                NotifyToast("Có 3 tiếng gõ chậm vang lên từ phía sau bức tường...", new Color(0.95f, 0.55f, 0.45f));
            }

            StepLightingAtmosphere();
        }

        private void StepLightingAtmosphere()
        {
            if (CeilingFluorescents == null) return;
            _flickerTimer -= Time.deltaTime;
            if (_flickerTimer > 0f) return;
            _flickerTimer = Random.Range(0.08f, 0.45f);

            for (int i = 0; i < CeilingFluorescents.Length; i++)
            {
                var lt = CeilingFluorescents[i];
                if (lt == null) continue;
                if (!Profile.PowerBreakerOn)
                {
                    lt.color = new Color(0.88f, 0.22f, 0.18f);
                    lt.intensity = i == 0 ? 0.55f : 0f;
                    continue;
                }
                lt.color = i == CeilingFluorescents.Length - 1 ? new Color(0.85f, 0.65f, 0.60f) : new Color(0.90f, 0.95f, 0.90f);
                bool eerieDay = Profile.Day >= 5 && i == CeilingFluorescents.Length - 1;
                lt.intensity = eerieDay && Random.value < 0.35f ? Random.Range(0.3f, 1.1f) : 2.35f;
            }
        }

        private void SyncRoomEnvironment()
        {
            if (Profile.Day >= 4) Profile.MachineRoomOpen = true;
            if (Profile.Day >= 6) Profile.LockedCorridorOpen = true;
            if (Profile.Day >= 7) Profile.BasementHatchOpen = true;

            if (CorridorDoorLeaf != null) CorridorDoorLeaf.SetActive(!Profile.LockedCorridorOpen);
            if (BasementHatchLid != null) BasementHatchLid.transform.localRotation = Profile.BasementHatchOpen ? Quaternion.Euler(-78f, 0f, 0f) : Quaternion.identity;
            if (GrooveMachineVisual != null) GrooveMachineVisual.SetActive(Profile.HasGrooveMachine);
            if (GraphiteMachineVisual != null) GraphiteMachineVisual.SetActive(Profile.HasGraphiteMachine);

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
                if (showCarve) BenchCarvingTextMesh.text = $"Lần thứ {Profile.LoopResetCount}. Đừng quên cô ấy.";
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

                item.Quality.WrongColorOrGrade = (item.Color != ord.RequiredColor || item.Grade != ord.RequiredGrade);
                QualityGrade g = item.Quality.Grade;
                bool passQuality = g >= ord.MinQualityGrade;
                bool passRule = !item.Quality.WrongColorOrGrade && !(ord.ForbidMachines && item.Quality.BuiltByMachine);

                if (passQuality && passRule && item.Stage >= PencilStage.Completed)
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
                    Profile.LoopResetCount = Mathf.Max(5, Profile.LoopResetCount + 1);
                    TriggerEnding(
                        "KẾT THÚC A: TIẾP TỤC QUÊN",
                        "Cửa giao hàng khép lại sau 4 cây bút 4B Đen cuối cùng.\n\nLoa phát thanh dịu xuống thành giọng nói trầm ấm lạ kỳ:\n\"Xong rồi, #04. Cơn đau của ngày hôm đó đã được cất vào chì. Hãy ngủ một giấc thật sâu.\"\n\nKhi bạn mở mắt lại ở Ngày 01, không có gì thay đổi — ngoại trừ một dòng chữ mới hằn sâu trên mặt bàn gỗ: \"Lần thứ " + Profile.LoopResetCount + ". Đừng quên cô ấy.\""
                    );
                }
                else
                {
                    SyncRoomEnvironment();
                    TriggerPostOrderReturnDrop(Profile.Day);
                    BroadcastForeman($"Hoàn thành {ord.CodeName}! Thưởng +{ord.RewardCredits} Credits. Kiểm tra khay giao hàng xem có gì trả ngược, rồi về Giường [F] ngủ sang Ngày {Profile.Day + 1}.", 9.0f);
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
                ev.Color = PencilColor.Red;
                ev.Grade = GraphiteGrade.HB;
                ev.SecretCarvedText = "ĐỪNG DÙNG ĐỎ ĐÊM";
                ev.MemoryWhisper = "Cửa giao hàng vừa đẩy ngược lại 1 cây bút đỏ sứt mẻ cùng tờ giấy: 'Màu đỏ khiến tôi nhớ tiếng cửa đóng.'";
            }
            else if (day == 3)
            {
                ev.Color = PencilColor.Yellow;
                ev.Grade = GraphiteGrade.B2;
                ev.SecretCarvedText = "#03 x 37";
                ev.MemoryWhisper = "#03 đã viết tên mình 37 lần lên cây bút này trước khi tan biến vào chì.";
            }
            else
            {
                ev.Color = PencilColor.Black;
                ev.Grade = GraphiteGrade.B4;
                ev.SecretCarvedText = "TẦNG HẦM DƯỚI";
                ev.MemoryWhisper = "Cây bút 4B Đen đẩy ngược ra kèm chiếc chìa khóa nhỏ đánh dấu 'Cầu Dao Tổng -> Hầm'.";
            }
            ev.RefreshVisuals();
            NotifyToast($"CẠCH! Cửa Giao Hàng vừa đẩy ngược ra một vật chứng! ({ev.SecretCarvedText})", new Color(0.95f, 0.62f, 0.35f));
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

            ScreenState = RoomScreenState.BasementChoice;
            Player?.SetCursorLocked(false);
            PencilRoomAudio.Instance?.PlayIntercomStatic();
            Hud?.RefreshAll();
        }

        public void ChooseEndingB_Remember()
        {
            TriggerEnding(
                "KẾT THÚC B: NHỚ LẠI — BƯỚC RA CÙNG NỖI ĐAU",
                "Bạn tìm thấy hộp băng cuối cùng mang số hiệu #04 trong phòng máy chủ dưới tầng hầm.\n\nGiọng nói trong băng chính là bạn:\n\"Tôi không chịu nổi khi nhìn căn nhà trống không nữa. Làm ơn lấy đi ký ức về cô ấy... dù phải làm ở đây bao lâu cũng được.\"\n\nBạn mở khóa ổ cứng lõi. Toàn bộ ký ức và nỗi đau mất mát ùa về nguyên vẹn — nặng nề nhưng thật sự là của bạn. Cánh cửa thép lên mặt đất bật mở."
            );
        }

        public void ChooseEndingC_TakeOver()
        {
            TriggerEnding(
                "KẾT THÚC C: TIẾP QUẢN HỆ THỐNG QUẢN ĐỐC",
                "Bạn nhìn vào bảng điều phối: hàng trăm ống graphite đang giữ những ký ức đau thương của người ngoài kia. Quản đốc cũ chỉ là bản ghi âm mệt mỏi của người sáng lập.\n\nBạn ngồi xuống chiếc ghế thép và bật micro liên lạc lên xưởng trên:\n\"Từ hôm nay, không ai phải bị xóa sạch như một cỗ máy nữa.\"\n\nBạn chọn ở lại dưới lòng đất mãi mãi — gánh lấy công việc xử lý ký ức để những người khác được nhẹ lòng."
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
