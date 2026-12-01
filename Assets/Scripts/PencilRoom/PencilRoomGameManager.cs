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
                OrderNumber = 1, Day = 1, CodeName = "Đơn #001 — Thử Việc Ca Đầu",
                RequiredCount = 2, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.C,
                DueHour = 19f, ForbidMachines = false, NoBranding = false, RewardCredits = 160, ReputationGain = 20,
                ForemanInstruction = "Chào buổi sáng, Công nhân #04. Cứ lấy gỗ, cắt rãnh, lắp chì HB, sơn vàng và giao 2 cây trước 19:00.",
                CreepyMemo = "\"Chữ ký đầu tiên luôn quyết định mọi thứ.\""
            },
            new OrderSpec {
                OrderNumber = 8, Day = 2, CodeName = "Đơn #008 — Sắc Đỏ Hành Chính",
                RequiredCount = 3, RequiredColor = PencilColor.Red, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.B,
                DueHour = 19f, ForbidMachines = false, NoBranding = false, RewardCredits = 280, ReputationGain = 35,
                ForemanInstruction = "Hôm nay cần 3 bút chì Đỏ HB, tối thiểu Hạng B. Đừng để ý nếu nghe tiếng gõ trong tường phía đông.",
                CreepyMemo = "\"Ghi chú: Đừng làm bút chì màu đỏ sau 2 giờ sáng.\""
            },
            new OrderSpec {
                OrderNumber = 14, Day = 3, CodeName = "Đơn #014 — Lô Hàng Không Tên",
                RequiredCount = 4, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.HB, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = false, NoBranding = true, RewardCredits = 420, ReputationGain = 45,
                ForemanInstruction = "12 hoặc ít nhất 4 cây Vàng HB. Không ghi tên xưởng lên thân bút. Nếu thấy chữ khắc trong gỗ, hãy bỏ qua.",
                CreepyMemo = "\"Không ghi tên xưởng lên thân bút.\""
            },
            new OrderSpec {
                OrderNumber = 21, Day = 4, CodeName = "Đơn #021 — Mở Phòng Máy",
                RequiredCount = 5, RequiredColor = PencilColor.Teal, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 18.5f, ForbidMachines = false, NoBranding = false, RewardCredits = 650, ReputationGain = 60,
                ForemanInstruction = "Khu máy phụ đã mở điện. Bạn có thể mua Máy Cắt Rãnh ($800) hoặc Máy Cắt Graphite ($650) trong [Tab]. Cần 5 bút Xanh 2B.",
                CreepyMemo = "\"Cửa kho lưu trữ được khóa từ BÊN TRONG.\""
            },
            new OrderSpec {
                OrderNumber = 29, Day = 5, CodeName = "Đơn #029 — Đúng Quy Trình",
                RequiredCount = 5, RequiredColor = PencilColor.Red, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = false, NoBranding = false, RewardCredits = 780, ReputationGain = 70,
                ForemanInstruction = "Tốt lắm, Công nhân #03—... xin lỗi, #04. Giao 5 cây Đỏ 2B. Đừng tắt cầu dao tổng khi máy đang chạy.",
                CreepyMemo = "\"Băng ghi âm: Đợt giao hàng cuối sắp bắt đầu.\""
            },
            new OrderSpec {
                OrderNumber = 33, Day = 6, CodeName = "Đơn #033 — CẤM DÙNG MÁY",
                RequiredCount = 4, RequiredColor = PencilColor.Yellow, RequiredGrade = GraphiteGrade.B2, MinQualityGrade = QualityGrade.B,
                DueHour = 18f, ForbidMachines = true, NoBranding = true, RewardCredits = 950, ReputationGain = 90,
                ForemanInstruction = "Đơn này CẤM DÙNG MÁY — phải làm thủ công 100%. Hành lang kho lưu trữ vừa tự mở, nhưng không liên quan tới bạn.",
                CreepyMemo = "\"CẤM DÙNG MÁY. Hệ thống muốn kiểm tra bàn tay thật.\""
            },
            new OrderSpec {
                OrderNumber = 37, Day = 7, CodeName = "Đơn #037 — ĐƠN CUỐI (4B ĐEN)",
                RequiredCount = 4, RequiredColor = PencilColor.Black, RequiredGrade = GraphiteGrade.B4, MinQualityGrade = QualityGrade.A,
                DueHour = 20f, ForbidMachines = true, NoBranding = true, RewardCredits = 1500, ReputationGain = 150,
                ForemanInstruction = "Ca cuối của tuần. 4 bút Đen 4B, Hạng A trở lên. Cấm dùng máy. Và... đừng đọc những gì chúng viết khi kiểm tra.",
                CreepyMemo = "\"Đừng đọc những gì chúng viết khi gọt.\""
            }
        };

        public static readonly string[] LoreClueTitles =
        {
            "Mảnh Giấy Trên Tủ Khóa (#1)",
            "Ghi Chú Vết Bút Chì (#2)",
            "Sơ Đồ Ống Ngầm (#3)",
            "Hồ Sơ Nhân Viên Bị Bôi Đen (#4)",
            "Băng Radio Nhiễu Sóng (#5)",
            "Thùng Hàng Trả Lại Lạ (#6)"
        };

        public static readonly string[] LoreClueTexts =
        {
            "\"Ngày 12: Nếu Quản đốc gọi nhầm số hiệu của bạn là #03, đừng trả lời. Hắn không nhớ ai đang ngồi trong phòng này — hắn chỉ đếm số lượng bút.\"",
            "\"Đừng làm bút chì màu đỏ sau 2 giờ sáng. Lúc gọt qua lớp sơn, bạn sẽ thấy thớ gỗ tự khắc dòng chữ 'TÔI ĐÃ Ở ĐÂY TRƯỚC ĐÓ'.\"",
            "\"Bản vẽ kỹ thuật cho thấy bên dưới sàn xưởng có Tầng Hầm Điều Khiển không có trên sơ đồ công ty. Đường dây loa của Quản đốc nối thẳng từ dưới đó lên.\"",
            "\"Hồ sơ nhân viên #04: Ảnh thẻ là KHUÔN MẶT BẠN. Phần họ tên và ngày vào làm bị bôi đen hoàn toàn bằng mực 4B.\"",
            "\"Radio nhiễu: '...Đợt giao hàng cuối sắp xong rồi. Xóa ký ức ca #04 và đặt lại Ngày 01 nhé? — Ừ, cửa giao hàng không cần người ngoài đâu.'\"",
            "\"Thùng hàng vừa trượt ngược từ Cửa Giao Hàng ra. Bên trong là 1 cây bút Đen 4B khắc câu: 'KHÔNG CÓ KHÁCH HÀNG NÀO Ở BÊN TRÊN'.\""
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
                if (!Profile.PowerBreakerOn) { lt.intensity = i == 0 ? 0.25f : 0f; continue; }
                bool eerieDay = Profile.Day >= 5 && i == CeilingFluorescents.Length - 1;
                lt.intensity = eerieDay && Random.value < 0.35f ? Random.Range(0.2f, 0.9f) : 1.9f;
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

            // Creepy secret text reveals inside 4B/Black or Day 3+ pencils!
            if (Profile.Day >= 3 && (item.Color == PencilColor.Black || item.Quality.PaintSmudged || Profile.Day == 7))
            {
                item.HasSecretText = true;
                item.SecretCarvedText = Profile.Day >= 7 ? "KHÔNG CÓ LỐI RA" : "TÔI KHÔNG PHẢI #04";
                item.RefreshVisuals();
            }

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
                detail += $"\n[PHÁT HIỆN DÒNG KHẮC BÊN TRONG: \"{item.SecretCarvedText}\"]";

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
                    TriggerEnding(
                        "KẾT THÚC A: CÔNG NHÂN MẪU MỰC",
                        "Cửa giao hàng khép lại sau cây bút đen 4B cuối cùng.\n\nLoa phát thanh rè lên giọng nói quen thuộc của Quản đốc:\n\"Hiệu suất tuyệt vời, #04. Ký ức ca làm việc này sẽ được lưu trữ. Hãy nghỉ ngơi cho Ngày 01.\"\n\nTiếng khí lạnh xì ra từ ống thông gió. Bạn nhìn bàn tay đầy mực chì của mình — mọi thứ bắt đầu mờ đi..."
                    );
                }
                else
                {
                    BroadcastForeman($"Hoàn thành {ord.CodeName}! Thưởng +{ord.RewardCredits} Credits. Hãy về Giường ngủ [F] để sang Ngày {Profile.Day + 1}.", 8.0f);
                }
            }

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
            PencilRoomAudio.Instance?.PlayPressClank();
            NotifyToast(Profile.PowerBreakerOn ? "Đã BẬT cầu dao điện phòng máy." : "Đã NGẮT cầu dao tổng! Đèn khẩn cấp bật sáng.", new Color(0.95f, 0.78f, 0.25f));

            if (Profile.Day >= 7 && !Profile.PowerBreakerOn)
            {
                BroadcastForeman("CẢNH BÁO: Nguồn điện hệ thống bị ngắt. Công nhân #04, bật lại cầu dao ngay lập tức!", 7.0f);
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

            TriggerEnding(
                "KẾT THÚC B: PHÁ HỆ THỐNG — SỰ THẬT TẦNG DƯỚI",
                "Trong bóng tối sau khi ngắt cầu dao, bạn cạy tung nắp hầm tầng dưới và leo xuống phòng máy chủ lạnh lẽo.\n\nỞ đó không có Quản đốc nào bằng xương bằng thịt — chỉ có một tủ máy phát thanh tự động và hàng chục ngăn kéo chứa đầy thẻ nhân viên #01, #02, #03... và #04 mang chính khuôn mặt bạn.\n\nBạn rút phích cắm lõi điều khiển. Cánh cửa thép lên mặt đất bật mở lần đầu tiên sau nhiều năm."
            );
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
