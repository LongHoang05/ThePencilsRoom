using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public enum StationKind
    {
        SupplyWood,
        SupplyGraphite,
        WoodPlaner,
        SupplyFerrule,
        ViseAndGroove,
        GraphiteCutter,
        GlueAndPress,
        TrimAndSand,
        PaintAndFerrule,
        InspectionTray,
        DeliveryHatch,
        ScrapBin,
        GrooveMachine,
        GraphiteMachine,
        SleepBunk,
        WallBreaker,
        LockedCorridorDoor,
        BasementHatch,
        LoreClueProp,
        SealedBox7,
        RedTapeDrawer
    }

    /// <summary>
    /// Interactive physical station inside The Pencil Room.
    /// Every crafting station features distinct kinetic hand skills, physical tool motion, debris/particles,
    /// camera micro-impulse, and skill-reward stamps:
    /// 1) Vise &amp; Groove: Drag knife along cedar + Scroll pressure + navigate wood knots + Steady Hand (3 passes)
    /// 2) Graphite Cutter: Aim ruler + Alignment Snap + Click Chop slamming blade &amp; flying offcut waste tip
    /// 3) Glue &amp; Press: Drag-fill glue (55-85%) -> Cap with Cedar -> Crank Screw Press down to clamp halves!
    /// 4) Trim &amp; Sand: High-RPM abrasive drum + Rotate 360° smoothly + Pressure control
    /// 5) Paint &amp; Ferrule: [F] Color pot -> Dip Brush animation -> Roll 360° + Release Timing (60-85%)
    /// </summary>
    public class WorkStation : MonoBehaviour
    {
        public StationKind Kind;
        public int LoreIndex = -1;
        public Transform SlotAnchor;
        public Transform AnimatedLeverOrHead;
        public Renderer StatusLampRenderer;
        public ParticleSystem DustParticles;

        public PencilItem SlottedItem { get; private set; }
        public readonly List<PencilItem> TrayItems = new List<PencilItem>();

        public bool LocksCameraWhileWorking =>
            SlottedItem != null && (
                Kind == StationKind.ViseAndGroove
                || Kind == StationKind.GraphiteCutter
                || Kind == StationKind.GlueAndPress
                || Kind == StationKind.TrimAndSand
                || (Kind == StationKind.PaintAndFerrule && SlottedItem.Stage == PencilStage.Sanded)
            );

        // Shared & per-station tactile state
        private float _workProgress;
        private float _pressure = 0.55f;
        private float _trackDrift;
        private float _knifePosX = -0.13f;
        private float _knifeDir = 1f;
        private int _groovePassesDone;
        private float _currentPassDist;
        private int _deviationCount;
        private float _knotPosX = 0.02f;

        private float _cutPos = 0.58f;
        private float _cutterSpeed = 0.75f;
        private bool _wasInSnapZone;
        private float _chopAnimTimer;

        private float _glueLevel;
        private float _glueCoverage;
        private bool _pressClampPending;
        private float _pressClampProgress;

        private float _rollAngleDeg;
        private int _sectorMask;
        private float _idleSpotTime;
        private float _sandTotalLoad;

        private float _paintLoad;
        private float _paintFlow = 0.80f;
        private float _dipAnimTimer;

        private int _planeStrokesDone;
        private float _planeStrokeDist;
        private float _planePosX = -0.14f;
        private float _planeDir = 1f;

        private PencilColor _selectedPaint = PencilColor.Yellow;
        private GraphiteGrade _selectedGrade = GraphiteGrade.HB;
        private float _machineTimer;
        private string _liveWarning = "";
        private float _warningTimer;
        private Vector3 _baseToolLocalPos;
        private Quaternion _baseToolLocalRot;
        private bool _capturedToolOrigin;

        private void Awake()
        {
            if (SlotAnchor == null)
            {
                var slot = transform.Find("SlotAnchor");
                if (slot != null) SlotAnchor = slot;
                else
                {
                    var go = new GameObject("SlotAnchor");
                    go.transform.SetParent(transform, false);
                    go.transform.localPosition = new Vector3(0f, 0.96f, 0f);
                    SlotAnchor = go.transform;
                }
            }
            CaptureToolOrigin();
            if (Kind == StationKind.PaintAndFerrule)
                _selectedPaint = PencilColor.Yellow;
        }

        private void CaptureToolOrigin()
        {
            if (AnimatedLeverOrHead != null && !_capturedToolOrigin)
            {
                _baseToolLocalPos = AnimatedLeverOrHead.localPosition;
                _baseToolLocalRot = AnimatedLeverOrHead.localRotation;
                _capturedToolOrigin = true;
            }
        }

        private void Update()
        {
            var gm = PencilRoomGameManager.Instance;
            if (gm == null || !gm.IsGameplayActive) return;

            if (_warningTimer > 0f)
            {
                _warningTimer -= Time.deltaTime;
                if (_warningTimer <= 0f) _liveWarning = "";
            }

            StepToolAnimations();
            StepAutomationMachine(gm);
            UpdateStatusLamp(gm);
        }

        private void StepToolAnimations()
        {
            if (AnimatedLeverOrHead == null || !_capturedToolOrigin) return;

            if (Kind == StationKind.GraphiteCutter && _chopAnimTimer > 0f)
            {
                _chopAnimTimer -= Time.deltaTime;
                float t = Mathf.Clamp01(_chopAnimTimer / 0.24f);
                float drop = Mathf.Sin(t * Mathf.PI) * 0.068f;
                float xOff = Mathf.Lerp(-0.16f, 0.16f, Mathf.InverseLerp(0.45f, 1.02f, _cutPos));
                AnimatedLeverOrHead.localPosition = _baseToolLocalPos + new Vector3(xOff, -drop, 0f);
            }
            else if (Kind == StationKind.PaintAndFerrule && _dipAnimTimer > 0f)
            {
                _dipAnimTimer -= Time.deltaTime;
                float potX = GetPotOffsetX(_selectedPaint);
                float dipY = Mathf.Sin(Mathf.Clamp01(_dipAnimTimer / 0.28f) * Mathf.PI) * 0.055f;
                AnimatedLeverOrHead.localPosition = new Vector3(potX, _baseToolLocalPos.y - dipY, 0.22f);
            }
        }

        private void StepAutomationMachine(PencilRoomGameManager gm)
        {
            if (Kind != StationKind.GrooveMachine && Kind != StationKind.GraphiteMachine) return;
            bool unlocked = Kind == StationKind.GrooveMachine ? gm.Profile.HasGrooveMachine : gm.Profile.HasGraphiteMachine;
            if (!unlocked) return;

            bool jammed = Kind == StationKind.GrooveMachine ? gm.Profile.GrooveMachineJammed : gm.Profile.GraphiteMachineJammed;
            if (!gm.Profile.PowerBreakerOn || jammed || SlottedItem == null || gm.MachinesPausedTimer > 0f) return;

            if (Kind == StationKind.GrooveMachine && gm.Profile.Day == 5 && !gm.Profile.InterruptedMachine_Day5)
            {
                if (!gm.Profile.Day5Processing3Paused)
                {
                    gm.Profile.Day5Processing3Paused = true;
                    PencilRoomAudio.Instance?.PlayJamBuzzer();
                    gm.NotifyToast("MÁY DỪNG: ĐANG XỬ LÝ #03 — TIẾN ĐỘ: 62% — KHÔNG CAN THIỆP.", new Color(0.96f, 0.25f, 0.22f));
                }
                return;
            }

            if (AnimatedLeverOrHead != null)
                AnimatedLeverOrHead.Rotate(0f, 380f * Time.deltaTime, 0f, Space.Self);

            _machineTimer += Time.deltaTime;
            if (_machineTimer >= 3.2f)
            {
                _machineTimer = 0f;
                if (Kind == StationKind.GrooveMachine && gm.Profile.Day >= 4)
                    gm.NotifyToast("[Máy cắt rãnh thở khẽ]: \"Tôi đã làm việc này trước ông.\"", new Color(0.86f, 0.72f, 0.94f));
                var item = SlottedItem;
                SlottedItem = null;
                item.IsClamped = false;
                item.Quality.BuiltByMachine = true;

                if (Kind == StationKind.GrooveMachine && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock)
                {
                    item.Stage = PencilStage.Grooved;
                    item.Quality.Straightness = Random.Range(15, 19);
                    item.Quality.CoreAlignment = 17;
                }
                else if (Kind == StationKind.GraphiteMachine && item.PartKind == RawPartKind.GraphiteRod)
                {
                    item.CutLengthRatio = 0.80f;
                }

                item.RefreshVisuals();
                item.transform.SetParent(null, true);
                item.transform.position = SlotAnchor.position + transform.right * 0.45f + Vector3.up * 0.12f;
                item.Rb.isKinematic = false;
                item.Rb.useGravity = true;
                item.Rb.AddForce(transform.right * 1.1f + Vector3.up * 0.8f, ForceMode.Impulse);

                gm.Profile.MachineDustLevel = Mathf.Min(100, gm.Profile.MachineDustLevel + 18);
                if (gm.Profile.MachineDustLevel >= 72 && Random.value < 0.45f)
                {
                    if (Kind == StationKind.GrooveMachine) gm.Profile.GrooveMachineJammed = true;
                    else gm.Profile.GraphiteMachineJammed = true;
                    PencilRoomAudio.Instance?.PlayJamBuzzer();
                    gm.NotifyToast("MÁY KẸT MẠT GỖ! Bấm [F] vào máy để dọn bụi & sửa kẹt!", new Color(0.95f, 0.30f, 0.25f));
                }
                else
                {
                    PencilRoomAudio.Instance?.PlayPressClank();
                }
            }
        }

        private void UpdateStatusLamp(PencilRoomGameManager gm)
        {
            if (StatusLampRenderer == null) return;
            var mat = StatusLampRenderer.sharedMaterial;
            if (mat == null) return;

            Color c = new Color(0.20f, 0.85f, 0.45f);
            if (Kind == StationKind.GrooveMachine || Kind == StationKind.GraphiteMachine)
            {
                bool unlocked = Kind == StationKind.GrooveMachine ? gm.Profile.HasGrooveMachine : gm.Profile.HasGraphiteMachine;
                bool jammed = Kind == StationKind.GrooveMachine ? gm.Profile.GrooveMachineJammed : gm.Profile.GraphiteMachineJammed;
                if (!unlocked || !gm.Profile.PowerBreakerOn) c = new Color(0.3f, 0.3f, 0.32f);
                else if (jammed) c = Mathf.Sin(Time.time * 10f) > 0 ? new Color(0.95f, 0.22f, 0.20f) : new Color(0.25f, 0.05f, 0.05f);
                else if (gm.Profile.MachineDustLevel >= 65) c = new Color(0.95f, 0.72f, 0.18f);
            }
            else if (Kind == StationKind.WallBreaker)
            {
                c = gm.Profile.PowerBreakerOn ? new Color(0.22f, 0.90f, 0.48f) : new Color(0.95f, 0.24f, 0.20f);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", c * 1.4f);
        }

        public PencilItem TryTakeItem(PencilRoomGameManager gm)
        {
            if (SlottedItem != null)
            {
                if (Kind == StationKind.GlueAndPress && _pressClampPending)
                {
                    gm.NotifyToast("Chưa vặn ép nắp! Giữ [LMB] hoặc [Space] ép chặt 2 nửa gỗ trước!", new Color(0.96f, 0.72f, 0.25f));
                    return null;
                }
                var outItem = SlottedItem;
                SlottedItem = null;
                ResetMiniState();
                return outItem;
            }

            if (Kind == StationKind.DeliveryHatch && TrayItems.Count > 0)
            {
                int last = TrayItems.Count - 1;
                var item = TrayItems[last];
                TrayItems.RemoveAt(last);
                return item;
            }

            if (Kind == StationKind.SupplyWood) return gm.SpawnItem(RawPartKind.PencilWorkpiece, SlotAnchor.position + Vector3.up * 0.2f);
            if (Kind == StationKind.SupplyGraphite)
            {
                var rod = gm.SpawnItem(RawPartKind.GraphiteRod, SlotAnchor.position + Vector3.up * 0.2f);
                rod.Grade = _selectedGrade;
                rod.RefreshVisuals();
                return rod;
            }
            if (Kind == StationKind.SupplyFerrule) return gm.SpawnItem(RawPartKind.FerruleKit, SlotAnchor.position + Vector3.up * 0.2f);
            if (Kind == StationKind.SealedBox7)
            {
                if (gm.Profile.Day < 7)
                {
                    gm.NotifyToast("Hộp Graphite #07 đang niêm phong băng đen: 'Đã xử lý. Đừng mở.'", new Color(0.95f, 0.45f, 0.30f));
                    return null;
                }
                var rod7 = gm.SpawnItem(RawPartKind.GraphiteRod, SlotAnchor.position + Vector3.up * 0.2f);
                rod7.Grade = GraphiteGrade.B4;
                rod7.IsFromBox7 = true;
                rod7.HasResidualMemory = true;
                rod7.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
                gm.NotifyToast("[Giọng nữ từ lõi chì #07]: \"Nếu ông còn nghe được… đừng để nó lấy đi tên con.\"", new Color(0.88f, 0.72f, 0.98f));
                return rod7;
            }
            if (Kind == StationKind.RedTapeDrawer)
            {
                gm.PlayOwnRecordingTapeDay6();
                return null;
            }

            return null;
        }

        public bool TryAcceptHeldItem(PencilItem item, PencilRoomGameManager gm)
        {
            if (item == null) return false;

            if (Kind == StationKind.ScrapBin)
            {
                if (item.IsAnomalyRed)
                {
                    gm.Profile.KeptRedPencil_Day2 = false;
                    gm.BroadcastForeman("Tốt lắm, #04. Sản phẩm lỗi đã được tiêu hủy. Tiếp tục ca làm việc.", 5.5f);
                }
                else
                {
                    gm.NotifyToast("Đã vứt phôi hỏng vào thùng phế liệu.", new Color(0.85f, 0.68f, 0.30f));
                }
                Destroy(item.gameObject);
                PencilRoomAudio.Instance?.PlayWoodBump(0.8f);
                return true;
            }

            if (Kind == StationKind.DeliveryHatch)
            {
                var ord = gm.GetCurrentOrder();
                bool readyForNatural = ord.RequiredColor == PencilColor.Natural && item.Stage >= PencilStage.Sanded && item.Color == PencilColor.Natural;
                if (item.PartKind != RawPartKind.PencilWorkpiece || (item.Stage < PencilStage.Completed && !readyForNatural))
                {
                    gm.NotifyToast(ord.RequiredColor == PencilColor.Natural
                        ? "Đơn Ngày 1 cần bút đã mài nhẵn [Mài xong ở Trạm 4]!"
                        : "Chỉ bút chì đã hoàn thiện mới đặt vào cửa giao hàng!", new Color(0.95f, 0.50f, 0.28f));
                    return false;
                }
                if (item.IsAnomalyRed)
                {
                    gm.Profile.KeptRedPencil_Day2 = true;
                    gm.NotifyToast("Quản đốc không phản ứng... nhưng tiếng gõ lại dồn dập hơn.", new Color(0.95f, 0.45f, 0.32f));
                }
                PlaceOnDeliveryTray(item);
                gm.NotifyToast($"Đã xếp lên khay giao hàng ({TrayItems.Count} cây). Bấm [F] kéo cần gạt để gửi!", new Color(0.32f, 0.90f, 0.58f));
                return true;
            }

            if (SlottedItem != null && SlottedItem.PartKind == RawPartKind.PencilWorkpiece)
            {
                if (item.PartKind == RawPartKind.GraphiteRod && SlottedItem.Stage == PencilStage.Grooved)
                {
                    float diff = Mathf.Abs(item.CutLengthRatio - 0.80f);
                    SlottedItem.Quality.LengthAccuracy = Mathf.Clamp(Mathf.RoundToInt(10f - diff * 24f), 2, 10);
                    SlottedItem.Quality.LeadMisaligned = diff > 0.14f;
                    SlottedItem.Quality.CoreAlignment = SlottedItem.Quality.LeadMisaligned ? 11 : 19;
                    SlottedItem.Grade = item.Grade;
                    SlottedItem.IsFromBox7 = SlottedItem.IsFromBox7 || item.IsFromBox7;
                    SlottedItem.Stage = PencilStage.LeadFitted;
                    SlottedItem.RefreshVisuals();
                    Destroy(item.gameObject);
                    PencilRoomAudio.Instance?.PlayWoodBump(0.6f);
                    gm.NotifyToast($"Lắp lõi {SlottedItem.Grade} khít rãnh! Đem sang Trạm 3 (Keo & Ép).", new Color(0.30f, 0.88f, 0.95f));
                    return true;
                }
                if (item.IsTopWoodHalf)
                {
                    if (SlottedItem.Stage == PencilStage.Glued)
                    {
                        SlottedItem.Quality.Straightness = Mathf.Clamp(item.PlanedFlatness, 12, 20);
                        Destroy(item.gameObject);
                        SlottedItem.Stage = PencilStage.Assembled;
                        SlottedItem.LiveGlueFill = 0f;
                        SlottedItem.RefreshVisuals();
                        if (gm.Profile.HasAutoClamp)
                        {
                            _pressClampPending = false;
                            PencilRoomAudio.Instance?.PlayPressClank();
                            gm.Player?.AddCameraImpulse(0.015f);
                            gm.TriggerImpactStamp("KẸP TỰ ĐỘNG ÉP KHÍT!", new Color(0.30f, 0.92f, 0.55f), true);
                            gm.NotifyToast("ÉP NẮP GỖ XONG! Lấy phôi [E] qua Trạm 4 (Mài 360°).", new Color(0.30f, 0.92f, 0.55f));
                        }
                        else
                        {
                            _pressClampPending = true;
                            _pressClampProgress = 0f;
                            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
                            gm.NotifyToast("Đã đặt nắp đã duỗi! Giữ [LMB] hoặc bấm [Space] vặn máy ép xuống!", new Color(0.95f, 0.80f, 0.28f));
                        }
                        return true;
                    }
                    if (SlottedItem.Stage == PencilStage.LeadFitted)
                    {
                        gm.NotifyToast("Chưa bôi keo! Giữ [LMB] + Di chuột bôi keo dọc rãnh trước.", new Color(0.96f, 0.72f, 0.25f));
                        return false;
                    }
                }
                if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.Glued && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock)
                {
                    gm.NotifyToast("Thanh gỗ còn thô cong! Đặt lên [BÀN DUỖI GỖ] duỗi phẳng rồi mới úp lên!", new Color(0.95f, 0.55f, 0.25f));
                    return false;
                }
                if (item.PartKind == RawPartKind.FerruleKit && SlottedItem.Stage == PencilStage.Painted)
                {
                    SlottedItem.Stage = PencilStage.Completed;
                    SlottedItem.Quality.FerruleAndEraser = gm.Profile.HasAutoClamp ? 10 : Random.Range(8, 11);
                    SlottedItem.RefreshVisuals();
                    Destroy(item.gameObject);
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.012f);
                    gm.TriggerImpactStamp("HOÀN THÀNH BÚT!", new Color(0.98f, 0.80f, 0.25f), true);
                    gm.NotifyToast("Gắn tẩy & ferrule xong! Mang qua Khay Kiểm Tra.", new Color(0.98f, 0.80f, 0.25f));
                    return true;
                }
            }

            if (SlottedItem != null)
            {
                gm.NotifyToast(BuildSlottedBusyMessage(SlottedItem), new Color(0.95f, 0.65f, 0.25f));
                return false;
            }

            if (!IsValidPartForStation(item, gm))
            {
                NotifyWrongStation(item, gm);
                return false;
            }

            SlottedItem = item;
            item.IsClamped = true;
            var col = item.GetComponent<Collider>();
            if (col != null) col.enabled = true;
            item.Rb.isKinematic = true;
            item.Rb.useGravity = false;
            item.transform.SetParent(SlotAnchor, false);
            item.transform.localPosition = Vector3.zero;
            item.transform.localRotation = Quaternion.identity;
            ResetMiniState();
            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);

            if (Kind == StationKind.InspectionTray)
                gm.InspectPencilItem(item);

            return true;
        }

        private void ResetMiniState()
        {
            _workProgress = 0f;
            _pressure = 0.55f;
            _trackDrift = 0f;
            _knifePosX = -0.13f;
            _knifeDir = 1f;
            _groovePassesDone = 0;
            _currentPassDist = 0f;
            _deviationCount = 0;
            _knotPosX = Random.Range(-0.04f, 0.05f);

            _cutPos = 0.58f;
            _cutterSpeed = 0.75f;
            _wasInSnapZone = false;
            _chopAnimTimer = 0f;

            _glueLevel = 0f;
            _glueCoverage = 0f;
            _pressClampPending = false;
            _pressClampProgress = 0f;

            _rollAngleDeg = 0f;
            _sectorMask = 0;
            _idleSpotTime = 0f;
            _sandTotalLoad = 0f;

            _paintLoad = 0f;
            _paintFlow = 0.80f;
            _dipAnimTimer = 0f;
            _planeStrokesDone = 0;
            _planeStrokeDist = 0f;
            _planePosX = -0.14f;
            _planeDir = 1f;
            _liveWarning = "";
            _warningTimer = 0f;

            CaptureToolOrigin();
            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                AnimatedLeverOrHead.localPosition = _baseToolLocalPos;
                AnimatedLeverOrHead.localRotation = _baseToolLocalRot;
            }
        }

        private bool IsValidPartForStation(PencilItem item, PencilRoomGameManager gm)
        {
            return Kind switch
            {
                StationKind.WoodPlaner => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock,
                StationKind.ViseAndGroove => item.PartKind == RawPartKind.PencilWorkpiece,
                StationKind.GraphiteCutter => item.PartKind == RawPartKind.GraphiteRod,
                StationKind.GlueAndPress => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.LeadFitted,
                StationKind.TrimAndSand => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.Assembled,
                StationKind.PaintAndFerrule => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.Sanded,
                StationKind.InspectionTray => item.PartKind == RawPartKind.PencilWorkpiece,
                StationKind.GrooveMachine => gm.Profile.HasGrooveMachine && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock,
                StationKind.GraphiteMachine => gm.Profile.HasGraphiteMachine && item.PartKind == RawPartKind.GraphiteRod,
                _ => false
            };
        }

        private static string BuildSlottedBusyMessage(PencilItem slotted)
        {
            if (slotted == null || slotted.PartKind != RawPartKind.PencilWorkpiece)
                return "Trạm đang có phôi! Tay không bấm [E] nhấc phôi ra trước.";

            return slotted.Stage switch
            {
                PencilStage.RawBlock => "Trên trạm đang có gỗ thô — Giữ [LMB] + Kéo chuột cắt 3 đường, hoặc [E] lấy ra.",
                PencilStage.Grooved => "Trên trạm đang có gỗ đã cắt rãnh — cần lắp Thanh Graphite [E]!",
                PencilStage.LeadFitted => "Trên trạm đang có phôi — Giữ [LMB] + Di chuột bôi keo!",
                PencilStage.Glued => "Phôi đã bôi keo — lấy [GỖ CEDAR] qua [BÀN DUỖI GỖ] rồi úp lên!",
                PencilStage.Assembled or PencilStage.Trimmed => "Nắp gỗ ĐÃ ÉP XONG! Thả vật trên tay [E] rồi nhấc phôi qua Trạm 4.",
                PencilStage.Sanded => "Đã mài nhẵn 360° xong! Thả đồ rồi lấy phôi qua Trạm 5 (Sơn).",
                PencilStage.Painted => "Đã sơn xong — hãy lấy [TẨY & VÒNG] bấm [E] gắn vào đuôi bút!",
                _ => "Bút đã xong! Tay không bấm [E] lấy sang Khay Kiểm Tra."
            };
        }

        private void NotifyWrongStation(PencilItem item, PencilRoomGameManager gm)
        {
            string msg;
            if (item.PartKind == RawPartKind.GraphiteRod)
                msg = "Thanh Graphite: Đặt lên Trạm 2 (Cắt Graphite) hoặc lắp vào gỗ đã cắt rãnh ở Trạm 1!";
            else if (item.PartKind == RawPartKind.CedarTopHalf)
                msg = "Nắp Gỗ Đã Duỗi: Bôi keo ở Trạm 3 xong rồi mới úp lên thân bút!";
            else if (item.PartKind == RawPartKind.FerruleKit)
                msg = "Bộ Tẩy & Ferrule: Sơn xong ở Trạm 5 rồi mới gắn vào đuôi bút!";
            else
            {
                msg = item.Stage switch
                {
                    PencilStage.RawBlock => "Thanh gỗ thô: Cắt rãnh ở Trạm 1 HOẶC đặt lên [BÀN DUỖI GỖ] duỗi phẳng làm nắp!",
                    PencilStage.Grooved => "Gỗ đã cắt rãnh: Lấy Thanh Graphite lắp vào ngay ở Trạm 1!",
                    PencilStage.LeadFitted => "Đã lắp lõi chì: Mang qua Trạm 3 (Keo & Ép Nắp)!",
                    PencilStage.Glued => "Đã bôi keo: Cần duỗi 1 thanh gỗ ở [BÀN DUỖI GỖ] rồi úp lên ở Trạm 3!",
                    PencilStage.Assembled or PencilStage.Trimmed => "Thân bút mới ghép: Mang qua Trạm 4 (Mài 360°)!",
                    PencilStage.Sanded => "Thân bút đã mài nhẵn: Mang qua Trạm 5 (Sơn & Gắn Tẩy)!",
                    PencilStage.Painted => "Đã sơn xong: Lấy Bộ Tẩy & Vòng Kim Loại gắn vào Trạm 5!",
                    _ => "Không thể đặt vật phẩm này vào trạm hiện tại."
                };
            }
            gm.NotifyToast(msg, new Color(0.96f, 0.72f, 0.28f));
        }

        private void PlaceOnDeliveryTray(PencilItem item)
        {
            item.IsClamped = true;
            item.Rb.isKinematic = true;
            item.Rb.useGravity = false;
            item.transform.SetParent(SlotAnchor, false);
            int idx = TrayItems.Count;
            item.transform.localPosition = new Vector3((idx % 4) * 0.08f - 0.12f, (idx / 4) * 0.045f, 0f);
            item.transform.localRotation = Quaternion.identity;
            TrayItems.Add(item);
        }

        public void NotifyItemPickedUp(PencilItem item)
        {
            if (SlottedItem == item)
            {
                SlottedItem = null;
                ResetMiniState();
            }
            TrayItems.Remove(item);
        }

        private void SetWarning(string msg, float dur = 1.6f)
        {
            _liveWarning = msg;
            _warningTimer = dur;
        }

        public void OnWorkToolHeld(PlayerController player, Vector2 mouseDelta, float dt, PencilRoomGameManager gm, bool justPressed)
        {
            ProcessStationInput(player, gm, SlotAnchor.position, mouseDelta, 0f, 0f, true, justPressed, false, false, false, false, dt);
        }

        public void ProcessStationInput(
            PlayerController player,
            PencilRoomGameManager gm,
            Vector3 hitWorldPoint,
            Vector2 mouseDelta,
            float scrollSteps,
            float rotateAxis,
            bool lmbHeld,
            bool lmbDown,
            bool lmbUp,
            bool rmbHeld,
            bool rDown,
            bool spaceDown,
            float dt)
        {
            if (Kind == StationKind.LoreClueProp && lmbDown)
            {
                gm.InteractLoreClue(LoreIndex);
                return;
            }
            if (Kind == StationKind.RedTapeDrawer && lmbDown)
            {
                gm.PlayOwnRecordingTapeDay6();
                return;
            }

            if (Kind == StationKind.PaintAndFerrule && SlottedItem == null && Mathf.Abs(scrollSteps) > 0.1f)
            {
                CyclePaintColor(gm, scrollSteps > 0 ? 1 : -1);
                return;
            }

            if (SlottedItem == null) return;

            switch (Kind)
            {
                case StationKind.WoodPlaner:
                    StepWoodPlaner(gm, mouseDelta, scrollSteps, lmbHeld, lmbDown, dt);
                    break;
                case StationKind.ViseAndGroove:
                    StepViseAndGroove(gm, mouseDelta, scrollSteps, lmbHeld, lmbDown, rmbHeld, rDown, spaceDown, dt);
                    break;
                case StationKind.GraphiteCutter:
                    StepGraphiteCutter(gm, hitWorldPoint, mouseDelta, scrollSteps, lmbDown, rmbHeld, dt);
                    break;
                case StationKind.GlueAndPress:
                    StepGlueAndPress(gm, mouseDelta, scrollSteps, lmbHeld, lmbUp, spaceDown, dt);
                    break;
                case StationKind.TrimAndSand:
                    StepTrimAndSand(gm, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, rmbHeld, dt);
                    break;
                case StationKind.PaintAndFerrule:
                    StepPaintAndFerrule(gm, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, lmbUp, rmbHeld, spaceDown, dt);
                    break;
            }
        }

        private void StepWoodPlaner(
            PencilRoomGameManager gm, Vector2 md, float scrollSteps,
            bool lmbHeld, bool lmbDown, float dt)
        {
            if (SlottedItem.PartKind != RawPartKind.PencilWorkpiece)
            {
                if (lmbDown)
                    gm.NotifyToast("Gỗ đã duỗi phẳng thành Nắp Gỗ! Bấm [E] lấy úp lên phôi đã bôi keo ở Trạm 3.", new Color(0.32f, 0.92f, 0.58f));
                return;
            }

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.08f, 0.15f, 1.0f);
                gm.Player?.AddCameraImpulse(0.002f);
            }

            if (!lmbHeld)
            {
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _baseToolLocalPos + new Vector3(_planePosX + 0.14f, 0.018f, 0f), dt * 10f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot, dt * 10f);
                }
                return;
            }

            float primaryDelta = Mathf.Abs(md.x) >= Mathf.Abs(md.y) ? md.x : md.y;
            float dragMag = Mathf.Abs(primaryDelta);
            if (dragMag < 0.75f)
            {
                SetWarning("Hãy ĐẨY/KÉO chuột qua lại để duỗi gỗ!", 0.4f);
                return;
            }

            bool easy = gm.Profile.Day == 1 || gm.Profile.AssistMode;
            float safeMin = easy ? 0.34f : 0.40f;
            bool overForce = _pressure > 0.86f;
            bool underForce = _pressure < safeMin;

            float moveStep = Mathf.Clamp(primaryDelta * 0.0016f, -0.045f, 0.045f);
            if (Mathf.Abs(moveStep) < 0.0005f) moveStep = _planeDir * dt * 0.16f;
            _planePosX = Mathf.Clamp(_planePosX + moveStep, -0.16f, 0.16f);
            if (_planePosX >= 0.158f) _planeDir = -1f;
            if (_planePosX <= -0.158f) _planeDir = 1f;

            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                Vector3 jitter = overForce ? new Vector3(0f, 0f, Random.Range(-0.006f, 0.006f)) : Vector3.zero;
                AnimatedLeverOrHead.localPosition = _baseToolLocalPos + new Vector3(_planePosX + 0.14f, -0.012f - 0.008f * _pressure, 0f) + jitter;
                AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(0f, 0f, -4f * Mathf.Sign(moveStep));
            }

            float forceGain = underForce ? 0.50f : (overForce ? 1.15f : 1.05f);
            _planeStrokeDist += Mathf.Clamp(dragMag / 200f, 0.01f, 0.13f) * forceGain;
            _workProgress = Mathf.Clamp01((_planeStrokesDone + Mathf.Clamp01(_planeStrokeDist)) / 3f);

            SlottedItem.LivePlaneProgress = _workProgress;
            SlottedItem.RefreshVisuals();

            if (overForce)
            {
                SetWarning("BÀO QUÁ MẠNH (>86%) — DỄ LỆCH THỚ! GIẢM SCROLL!", 0.65f);
                if (Random.value < dt * 2.5f) _deviationCount++;
            }
            else if (underForce)
            {
                SetWarning("LỰC BÀO NHẸ — TĂNG SCROLL LÊN!", 0.45f);
            }

            if (Random.value < 0.36f)
            {
                EmitColoredParticles(new Color(0.88f, 0.68f, 0.42f), 2);
                PencilRoomAudio.Instance?.PlaySandRasp(_pressure);
                gm.Player?.AddCameraImpulse(0.002f * _pressure);
            }

            if (_planeStrokeDist >= 1f)
            {
                _planeStrokeDist = 0f;
                _planeStrokesDone++;
                PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                EmitColoredParticles(new Color(0.88f, 0.68f, 0.42f), 6);
                gm.Player?.AddCameraImpulse(0.010f);

                if (_planeStrokesDone < 3)
                    gm.NotifyToast($"Nhát bào {_planeStrokesDone}/3 — kéo thêm để duỗi phẳng nắp!", new Color(0.85f, 0.88f, 0.96f));
            }

            if (_planeStrokesDone >= 3)
            {
                int flatness = Mathf.Clamp(20 - _deviationCount * 2, 13, 20);
                SlottedItem.PartKind = RawPartKind.CedarTopHalf;
                SlottedItem.PlanedFlatness = flatness;
                SlottedItem.LivePlaneProgress = 0f;
                SlottedItem.EnsureVisualHierarchy();
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayConfirmSpace();
                gm.Player?.AddCameraImpulse(0.016f);
                gm.TriggerImpactStamp("ĐÃ DUỖI PHẲNG NẮP GỖ!", new Color(0.32f, 0.94f, 0.60f), true);
                gm.NotifyToast($"Đã duỗi phẳng Nắp Gỗ (Thẳng {flatness}/20)! Bấm [E] lấy mang qua Trạm 3 úp lên!", new Color(0.32f, 0.92f, 0.58f));
            }
        }

        private void StepViseAndGroove(
            PencilRoomGameManager gm, Vector2 md, float scrollSteps,
            bool lmbHeld, bool lmbDown, bool rmbHeld, bool rDown, bool spaceDown, float dt)
        {
            if (SlottedItem.Stage != PencilStage.RawBlock)
            {
                if (lmbDown)
                {
                    gm.NotifyToast(SlottedItem.Stage == PencilStage.Grooved
                        ? "Đã cắt rãnh! Lấy Thanh Graphite lắp thẳng vào đây [E]."
                        : "Phôi này xong bước Trạm 1 rồi! Bấm [E] lấy sang Trạm 3.", new Color(0.95f, 0.78f, 0.30f));
                }
                return;
            }

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.06f, 0.20f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _pressure * 0.55f);
            }

            if (rDown)
            {
                SlottedItem.VisualRollAngleDeg = (SlottedItem.VisualRollAngleDeg + 180f) % 360f;
                _trackDrift *= 0.25f;
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayWoodBump(0.35f);
                SetWarning("Đã xoay lật mặt gỗ", 0.9f);
            }
            else if (rmbHeld)
            {
                SlottedItem.VisualRollAngleDeg = (SlottedItem.VisualRollAngleDeg + md.x * 0.45f) % 360f;
                SlottedItem.RefreshVisuals();
            }

            if (spaceDown && _groovePassesDone >= 2)
            {
                CompleteViseGroove(gm, shallowFinish: true);
                return;
            }

            if (!lmbHeld)
            {
                _trackDrift = Mathf.MoveTowards(_trackDrift, 0f, dt * 1.4f);
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _baseToolLocalPos + new Vector3(_knifePosX, 0.02f, 0f), dt * 12f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot, dt * 12f);
                }
                return;
            }

            float primaryDelta = Mathf.Abs(md.x) >= Mathf.Abs(md.y) ? md.x : md.y;
            float crossDelta = Mathf.Abs(md.x) >= Mathf.Abs(md.y) ? md.y : md.x;
            float dragMag = Mathf.Abs(primaryDelta);

            if (dragMag < 0.75f)
            {
                SetWarning("Hãy KÉO chuột dọc theo thanh gỗ!", 0.4f);
                return;
            }

            bool sharp = gm.Profile.HasSharpKnife;
            bool easy = gm.Profile.Day == 1 || gm.Profile.AssistMode || sharp;
            float safeMin = easy ? 0.34f : 0.40f;

            float speedRatio = dragMag / 14f;
            float targetDrift = (crossDelta * 0.045f) + (speedRatio > 2.2f ? Mathf.Sign(_trackDrift == 0 ? 1 : _trackDrift) * (speedRatio - 2.2f) * 0.35f : 0f);
            float recoverRate = gm.Profile.HasAutoClamp ? 2.6f : 1.5f;
            _trackDrift = Mathf.Clamp(_trackDrift + targetDrift * dt * 8f, -1f, 1f);
            _trackDrift = Mathf.MoveTowards(_trackDrift, 0f, dt * recoverRate);

            bool offTrack = Mathf.Abs(_trackDrift) > (easy ? 0.65f : 0.52f);
            bool overPressure = _pressure > 0.85f && !sharp;
            bool underPressure = _pressure < safeMin;

            float moveStep = Mathf.Clamp(primaryDelta * 0.0014f, -0.04f, 0.04f);
            if (Mathf.Abs(moveStep) < 0.0005f) moveStep = _knifeDir * dt * 0.14f;
            _knifePosX = Mathf.Clamp(_knifePosX + moveStep, -0.14f, 0.14f);
            if (_knifePosX >= 0.138f) _knifeDir = -1f;
            if (_knifePosX <= -0.138f) _knifeDir = 1f;

            // Wood Knot encounter on passes 2 & 3 (gives tactile grain resistance!)
            bool hittingKnot = _groovePassesDone >= 1 && Mathf.Abs(_knifePosX - _knotPosX) < 0.032f;
            if (hittingKnot)
            {
                SetWarning(_pressure > 0.74f ? "VƯỚNG MẮT GỖ! GIẢM ÁP LỰC (SCROLL)!" : "Mắt gỗ cứng — giữ tay êm đi qua!", 0.5f);
                gm.Player?.AddCameraImpulse(0.005f);
                if (_pressure > 0.82f && !sharp && Random.value < dt * 2.2f && !SlottedItem.Quality.WoodCracked)
                {
                    SlottedItem.Quality.WoodCracked = true;
                    SlottedItem.Quality.Intactness = Mathf.Max(3, SlottedItem.Quality.Intactness - 4);
                    SlottedItem.ShowLiveCrackScar = true;
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.Player?.AddCameraImpulse(0.022f);
                    gm.TriggerImpactStamp("NỨT TẠI MẮT GỖ!", new Color(0.88f, 0.24f, 0.20f), false, true);
                }
            }

            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                Vector3 jitter = (offTrack || hittingKnot) ? new Vector3(0f, 0f, Random.Range(-0.007f, 0.007f)) : Vector3.zero;
                AnimatedLeverOrHead.localPosition = _baseToolLocalPos + new Vector3(_knifePosX, -0.042f - 0.015f * _pressure, _trackDrift * 0.025f) + jitter;
                AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(0f, 0f, 14f);
            }

            float knotSlow = hittingKnot ? 0.55f : 1.0f;
            float pressureGain = (underPressure ? 0.45f : (overPressure ? 1.25f : 1.0f)) * knotSlow;
            float distGain = Mathf.Clamp(dragMag / 220f, 0.01f, 0.12f) * pressureGain;
            _currentPassDist += distGain;
            _workProgress = Mathf.Clamp01((_groovePassesDone + Mathf.Clamp01(_currentPassDist)) / 3f);

            SlottedItem.LiveGrooveProgress = _workProgress;
            PencilRoomAudio.Instance?.PlayKnifeCarve(_pressure);
            EmitColoredParticles(new Color(0.84f, 0.65f, 0.40f), _pressure > 0.7f ? 5 : 2);

            if (offTrack)
            {
                _deviationCount++;
                SlottedItem.ShowLiveCrackScar = true;
                SetWarning("LỆCH ĐƯỜNG! Kéo chậm & thẳng tay lại", 0.7f);
            }
            if (overPressure && !hittingKnot)
            {
                SetWarning("ÁP LỰC QUÁ MẠNH (>85%)! Giảm bằng Scroll!", 0.8f);
                if (Random.value < dt * 1.4f && !SlottedItem.Quality.WoodCracked)
                {
                    SlottedItem.Quality.WoodCracked = true;
                    SlottedItem.Quality.Intactness = Mathf.Max(3, SlottedItem.Quality.Intactness - 4);
                    SlottedItem.ShowLiveCrackScar = true;
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.Player?.AddCameraImpulse(0.020f);
                    gm.TriggerImpactStamp("GỖ NỨT!", new Color(0.88f, 0.24f, 0.20f), false, true);
                }
            }

            SlottedItem.RefreshVisuals();

            if (_currentPassDist >= 1f)
            {
                _currentPassDist = 0f;
                _groovePassesDone++;
                PencilRoomAudio.Instance?.PlayConfirmSpace();
                gm.Player?.AddCameraImpulse(0.008f);
                if (_groovePassesDone < 3)
                {
                    SetWarning($"Xong nhát cắt {_groovePassesDone}/3 — kéo tiếp cho đủ độ sâu!", 1.2f);
                }
                else
                {
                    CompleteViseGroove(gm, shallowFinish: false);
                }
            }
        }

        private void CompleteViseGroove(PencilRoomGameManager gm, bool shallowFinish)
        {
            _workProgress = 1f;
            bool cracked = SlottedItem.Quality.WoodCracked;
            int straightPts = Mathf.Clamp(20 - _deviationCount / 4 - (shallowFinish ? 2 : 0), 9, 20);
            SlottedItem.Quality.Straightness = straightPts;
            SlottedItem.Quality.CoreAlignment = cracked ? 13 : (straightPts >= 17 ? 19 : 16);
            SlottedItem.Stage = PencilStage.Grooved;
            SlottedItem.LiveGrooveProgress = 1f;

            if (gm.Profile.Day == 3)
            {
                SlottedItem.HasResidualMemory = true;
                SlottedItem.HasSecretText = true;
                SlottedItem.SecretCarvedText = "TÔI KHÔNG MUỐN QUÊN.";
                gm.Profile.SavedMemoryPencil_Day3 = true;
                gm.Profile.SavedMemoryPencilCount++;
            }
            SlottedItem.RefreshVisuals();
            PencilRoomAudio.Instance?.PlayPressClank();

            if (!cracked && straightPts >= 18)
                gm.TriggerImpactStamp("RÃNH THẲNG HOÀN HẢO!", new Color(0.30f, 0.90f, 0.55f), true);

            if (gm.Profile.Day == 3)
            {
                PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
                gm.NotifyToast("[Mạt chì xếp thành chữ: 'TÔI KHÔNG MUỐN QUÊN.'] \"Con không cần nhớ đâu.\"", new Color(0.88f, 0.72f, 0.98f));
            }
            else if (cracked)
            {
                gm.TriggerMemoryReaction(SlottedItem.Color, true);
            }
            else
            {
                gm.NotifyToast($"Cắt rãnh {(_groovePassesDone)}/3 chuẩn ({straightPts}/20)! Lắp Graphite vào đây [E].", new Color(0.32f, 0.90f, 0.55f));
            }
        }

        private void StepGraphiteCutter(
            PencilRoomGameManager gm, Vector3 hitWorldPoint, Vector2 md, float scrollSteps,
            bool lmbDown, bool rmbHeld, float dt)
        {
            if (SlottedItem.PartKind != RawPartKind.GraphiteRod) return;

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _cutterSpeed = Mathf.Clamp(_cutterSpeed + scrollSteps * 0.15f, 0.30f, 1.50f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _cutterSpeed * 0.45f);
            }

            if (rmbHeld)
            {
                _cutPos = Mathf.Clamp(_cutPos + md.x * 0.0014f * _cutterSpeed, 0.45f, 1.02f);
            }
            else
            {
                Vector3 localHit = SlotAnchor.InverseTransformPoint(hitWorldPoint);
                float hitMapped = Mathf.InverseLerp(-0.18f, 0.18f, localHit.x);
                float hitCut = Mathf.Lerp(0.45f, 1.02f, hitMapped);
                _cutPos = Mathf.Lerp(_cutPos, hitCut, dt * 12f * _cutterSpeed);
            }

            bool hasRuler = gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode;
            float tol = hasRuler ? 0.065f : 0.042f;
            float diff = Mathf.Abs(_cutPos - 0.80f);
            if (diff < tol)
            {
                _cutPos = Mathf.Lerp(_cutPos, 0.80f, dt * (hasRuler ? 14f : 8f));
                if (!_wasInSnapZone)
                {
                    _wasInSnapZone = true;
                    PencilRoomAudio.Instance?.PlayScrollTick(1.38f);
                }
            }
            else
            {
                _wasInSnapZone = false;
            }

            if (AnimatedLeverOrHead != null && _chopAnimTimer <= 0f)
            {
                float xOff = Mathf.Lerp(-0.16f, 0.16f, Mathf.InverseLerp(0.45f, 1.02f, _cutPos));
                AnimatedLeverOrHead.localPosition = _baseToolLocalPos + new Vector3(xOff, 0f, 0f);
            }

            // Single Click LMB physically slams guillotine blade down & sends excess waste piece flying!
            if (lmbDown)
            {
                _chopAnimTimer = 0.24f;
                float finalDiff = Mathf.Abs(_cutPos - 0.80f);
                SlottedItem.CutLengthRatio = _cutPos;
                SlottedItem.RefreshVisuals();
                SpawnChopWasteChip();
                gm.Player?.AddCameraImpulse(0.016f);
                EmitColoredParticles(new Color(0.18f, 0.19f, 0.21f), 10);

                if (finalDiff <= tol)
                {
                    SlottedItem.CutLengthRatio = 0.80f;
                    SlottedItem.RefreshVisuals();
                    PencilRoomAudio.Instance?.PlayGraphiteSnap();
                    gm.TriggerImpactStamp("CHẶT CHUẨN 80%!", new Color(0.30f, 0.94f, 0.62f), true);
                    gm.NotifyToast("PERFECT CHOP! Cắt Graphite chuẩn 80%! Bấm [E] lấy lắp vào Trạm 1.", new Color(0.30f, 0.94f, 0.62f));
                }
                else
                {
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.TriggerImpactStamp("MẺ VẠCH CẮT!", new Color(0.95f, 0.45f, 0.28f), false, true);
                    int cutPct = Mathf.RoundToInt(_cutPos * 100f);
                    gm.NotifyToast($"LỆCH VẠCH! Cắt ở {cutPct}% (Chuẩn là 80% — dễ lệch lõi). Bấm [E] lấy ra.", new Color(0.95f, 0.45f, 0.28f));
                }
            }
        }

        private void SpawnChopWasteChip()
        {
            if (SlotAnchor == null) return;
            var chip = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            chip.name = "GraphiteOffcut";
            chip.transform.position = SlotAnchor.position + new Vector3(0.13f, 0.03f, 0f);
            chip.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            chip.transform.localScale = new Vector3(0.018f, 0.030f, 0.018f);
            var mr = chip.GetComponent<Renderer>();
            if (mr != null && SlottedItem != null)
            {
                var srcR = SlottedItem.GetComponentInChildren<Renderer>();
                if (srcR != null) mr.sharedMaterial = srcR.sharedMaterial;
            }
            var rb = chip.AddComponent<Rigidbody>();
            rb.mass = 0.04f;
            rb.AddForce(new Vector3(Random.Range(0.7f, 1.4f), 1.35f, Random.Range(-0.45f, 0.45f)), ForceMode.Impulse);
            rb.AddTorque(Random.insideUnitSphere * 14f, ForceMode.Impulse);
            Destroy(chip, 2.4f);
        }

        private void StepGlueAndPress(
            PencilRoomGameManager gm, Vector2 md, float scrollSteps,
            bool lmbHeld, bool lmbUp, bool spaceDown, float dt)
        {
            // Phase B: Physical Screw Press Clamping after top cedar lid is placed!
            if (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)
            {
                if (spaceDown) _pressClampProgress = Mathf.Max(_pressClampProgress + 0.48f, 0.55f);
                if (lmbHeld) _pressClampProgress += 1.45f * dt;
                _pressClampProgress = Mathf.Clamp01(_pressClampProgress);

                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    float dropY = Mathf.Lerp(0f, -0.068f, _pressClampProgress);
                    float pulse = (lmbHeld || spaceDown) ? Mathf.Sin(Time.time * 28f) * 0.002f : 0f;
                    AnimatedLeverOrHead.localPosition = _baseToolLocalPos + new Vector3(0f, dropY + pulse, 0f);
                }

                if (_pressClampProgress >= 1f)
                {
                    _pressClampPending = false;
                    _pressClampProgress = 0f;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.020f);
                    EmitColoredParticles(new Color(0.92f, 0.90f, 0.82f), 6);
                    gm.TriggerImpactStamp("ÉP KHÍT NẮP!", new Color(0.32f, 0.94f, 0.60f), true);
                    gm.NotifyToast("ĐÃ VẶN ÉP CHẶT NẮP GỖ! Bấm [E] nhấc qua Trạm 4 (Mài 360°).", new Color(0.32f, 0.92f, 0.58f));
                    if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                        AnimatedLeverOrHead.localPosition = _baseToolLocalPos;
                }
                return;
            }

            if (SlottedItem.Stage == PencilStage.Glued || SlottedItem.Stage == PencilStage.Assembled)
                return;

            if (SlottedItem.Stage != PencilStage.LeadFitted) return;

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.08f, 0.30f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.8f + _pressure * 0.4f);
            }

            if ((lmbUp || spaceDown) && _glueLevel >= 0.22f)
            {
                FinalizeGlueStep(gm);
                return;
            }

            if (!lmbHeld) return;

            if (gm.Profile.GlueStock <= 0)
            {
                gm.NotifyToast("Hết keo! Mua thêm Keo trong [Tab]!", new Color(0.95f, 0.35f, 0.25f));
                return;
            }

            float dragSpeed = md.magnitude;
            float flowRate = Mathf.Lerp(0.24f, 0.62f, _pressure);
            _glueLevel = Mathf.Clamp01(_glueLevel + flowRate * dt);

            if (dragSpeed > 0.8f)
                _glueCoverage = Mathf.Clamp01(_glueCoverage + Mathf.Clamp(dragSpeed / 120f, 0.02f, 0.15f) * 0.42f);
            else
                SetWarning("Di chuột dọc rãnh để trải đều keo!", 0.4f);

            SlottedItem.LiveGlueFill = _glueLevel;
            PencilRoomAudio.Instance?.PlayGlueSquirt(_glueLevel);

            if (_glueLevel > 0.90f)
            {
                SlottedItem.Quality.GlueOverflow = true;
                SetWarning("QUÁ TAY! Keo đang tràn mép — nhả LMB ngay!", 0.7f);
            }
            else if (_glueLevel >= 0.55f && _glueLevel <= 0.85f && _glueCoverage >= 0.72f)
            {
                SetWarning("ĐỦ KEO (SWEET SPOT)! Nhả LMB hoặc [Space] chốt!", 0.5f);
            }

            SlottedItem.RefreshVisuals();

            if (_glueLevel >= 0.995f)
                FinalizeGlueStep(gm);
        }

        private void FinalizeGlueStep(PencilRoomGameManager gm)
        {
            if (gm.Profile.GlueStock <= 0) return;
            gm.Profile.GlueStock--;
            SlottedItem.Stage = PencilStage.Glued;
            SlottedItem.LiveGlueFill = _glueLevel;

            if (_glueLevel > 0.90f)
            {
                SlottedItem.Quality.GlueOverflow = true;
                SlottedItem.Quality.SurfaceSmoothness = Mathf.Max(4, SlottedItem.Quality.SurfaceSmoothness - 3);
                PencilRoomAudio.Instance?.PlayPaintDrip();
                gm.TriggerImpactStamp("KEO TRÀN MÉP!", new Color(0.95f, 0.45f, 0.25f), false, true);
                gm.NotifyToast("KEO TRÀN MÉP! Giờ lấy gỗ duỗi phẳng ở [BÀN DUỖI] rồi úp lên.", new Color(0.95f, 0.45f, 0.25f));
            }
            else if (_glueLevel < 0.50f || _glueCoverage < 0.65f)
            {
                SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 3);
                PencilRoomAudio.Instance?.PlayWoodBump(0.4f);
                gm.TriggerImpactStamp("KEO HƠI THIẾU!", new Color(0.95f, 0.72f, 0.28f), false, true);
                gm.NotifyToast("KEO HƠI THIẾU (-3 Nguyên vẹn). Lấy gỗ duỗi ở [BÀN DUỖI] rồi úp lên.", new Color(0.95f, 0.72f, 0.28f));
            }
            else
            {
                SlottedItem.Quality.GlueOverflow = false;
                PencilRoomAudio.Instance?.PlayConfirmSpace();
                gm.TriggerImpactStamp("KEO VỪA CHUẨN!", new Color(0.32f, 0.92f, 0.58f), true);
                gm.NotifyToast("Bôi keo VỪA CHUẨN! Lấy [GỖ CEDAR] -> duỗi ở [BÀN DUỖI GỖ] rồi úp lên.", new Color(0.32f, 0.92f, 0.58f));
            }
            SlottedItem.RefreshVisuals();
        }

        private void StepTrimAndSand(
            PencilRoomGameManager gm, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool rmbHeld, float dt)
        {
            if (SlottedItem.Stage >= PencilStage.Sanded)
            {
                if (lmbDown)
                    gm.NotifyToast("Đã mài nhẵn 360° xong! Bấm [E] lấy mang qua Trạm 5 (Sơn).", new Color(0.95f, 0.78f, 0.30f));
                return;
            }

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.06f, 0.25f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _pressure * 0.5f);
            }

            float rotInput = (Mathf.Abs(rotateAxis) > 0.05f ? rotateAxis * 220f * dt : 0f)
                + ((lmbHeld || rmbHeld) ? md.x * (rmbHeld ? 0.45f : 0.95f) : 0f)
                + (rmbHeld && Mathf.Abs(md.x) < 0.2f ? 115f * dt : 0f);

            if (Mathf.Abs(rotInput) > 0.05f)
            {
                _rollAngleDeg = (_rollAngleDeg + rotInput + 360f) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
                SlottedItem.RefreshVisuals();
            }

            if (!lmbHeld) return;

            // High-RPM drum spin & subtle mechanical vibration!
            if (AnimatedLeverOrHead != null)
                AnimatedLeverOrHead.Rotate(1400f * dt, 0f, 0f, Space.Self);
            gm.Player?.AddCameraImpulse(0.003f * _pressure);

            bool overPressure = _pressure > 0.85f;
            float spinMag = Mathf.Abs(rotInput);
            if (spinMag > 1.2f)
            {
                _idleSpotTime = 0f;
                int sector = Mathf.Clamp(Mathf.FloorToInt((_rollAngleDeg % 360f) / 45f), 0, 7);
                _sectorMask |= (1 << sector);
            }
            else
            {
                _idleSpotTime += dt;
                int sector = Mathf.Clamp(Mathf.FloorToInt((_rollAngleDeg % 360f) / 45f), 0, 7);
                if (_idleSpotTime > 0.22f) _sectorMask |= (1 << sector);
                SetWarning("Xoay bút (Chuột hoặc A/D) trên trống mài 360°!", 0.45f);
            }

            _sandTotalLoad += dt * Mathf.Lerp(0.45f, 1.35f, _pressure);
            if (overPressure || _idleSpotTime > 1.35f || _sandTotalLoad > 6.5f)
            {
                if (!SlottedItem.Quality.OverSanded)
                {
                    SlottedItem.Quality.OverSanded = true;
                    SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 3);
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.Player?.AddCameraImpulse(0.015f);
                    gm.TriggerImpactStamp("MÀI MỎNG THÂN!", new Color(0.95f, 0.35f, 0.25f), false, true);
                    gm.NotifyToast("MÀI QUÁ MẠNH / LÂU 1 CHỖ! Bút bị mỏng (-3 Nguyên vẹn)", new Color(0.95f, 0.35f, 0.25f));
                }
                SetWarning(overPressure ? "ÁP LỰC >85%! Giảm bằng Scroll!" : "Đang mài lõm 1 chỗ — XOAY ĐỀU BÚT!", 0.7f);
            }

            int covered = CountBits(_sectorMask);
            _workProgress = covered / 8f;

            if (covered >= 5 && SlottedItem.Stage == PencilStage.Assembled)
            {
                SlottedItem.Stage = PencilStage.Trimmed;
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayConfirmSpace();
            }

            PencilRoomAudio.Instance?.PlaySandRasp(_pressure);
            EmitColoredParticles(new Color(0.86f, 0.68f, 0.44f), _pressure > 0.7f ? 6 : 3);

            if (_sectorMask == 0xFF)
            {
                _workProgress = 1f;
                SlottedItem.Stage = PencilStage.Sanded;
                SlottedItem.Quality.SurfaceSmoothness = SlottedItem.Quality.OverSanded ? 9 : 15;
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayPaintShine();
                if (!SlottedItem.Quality.OverSanded)
                    gm.TriggerImpactStamp("MÀI LÁNG 360°!", new Color(0.32f, 0.92f, 0.58f), true);
                gm.NotifyToast(SlottedItem.Quality.OverSanded
                    ? "Mài xong nhưng thân hơi mỏng! Bấm [E] qua Trạm 5 (Sơn)."
                    : "MÀI MỊN 360° HOÀN HẢO! Bấm [E] mang qua Trạm 5 (Sơn).", new Color(0.32f, 0.92f, 0.58f));
            }
        }

        private void StepPaintAndFerrule(
            PencilRoomGameManager gm, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool lmbUp, bool rmbHeld, bool spaceDown, float dt)
        {
            if (SlottedItem.Stage >= PencilStage.Painted)
            {
                if (lmbDown)
                    gm.NotifyToast("Đã sơn xong! Lấy [Tẩy & Ferrule] gắn vào [E], hoặc lấy ra.", new Color(0.32f, 0.92f, 0.58f));
                return;
            }
            if (SlottedItem.Stage != PencilStage.Sanded) return;

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _paintFlow = Mathf.Clamp(_paintFlow + scrollSteps * 0.10f, 0.45f, 1.40f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _paintFlow * 0.45f);
            }

            float rotInput = (Mathf.Abs(rotateAxis) > 0.05f ? rotateAxis * 220f * dt : 0f)
                + ((lmbHeld || rmbHeld) ? md.x * (rmbHeld ? 0.45f : 0.95f) : 0f)
                + (rmbHeld && Mathf.Abs(md.x) < 0.2f ? 115f * dt : 0f);
            if (Mathf.Abs(rotInput) > 0.05f)
            {
                _rollAngleDeg = (_rollAngleDeg + rotInput + 360f) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
                int sector = Mathf.Clamp(Mathf.FloorToInt((_rollAngleDeg % 360f) / 45f), 0, 7);
                if (lmbHeld) _sectorMask |= (1 << sector);
            }
            else if (lmbHeld)
            {
                int sector = Mathf.Clamp(Mathf.FloorToInt((_rollAngleDeg % 360f) / 45f), 0, 7);
                _sectorMask |= (1 << sector);
            }

            if (lmbDown)
            {
                if (gm.Profile.PaintStock <= 0)
                {
                    gm.NotifyToast("Cạn sơn! Mua thêm Sơn trong [Tab]!", new Color(0.95f, 0.35f, 0.25f));
                    return;
                }
                _dipAnimTimer = 0.28f;
                PencilRoomAudio.Instance?.PlayPaintDip();
                EmitColoredParticles(PencilItem.GetUnityColor(_selectedPaint), 6);
            }

            if ((lmbUp || spaceDown) && _paintLoad >= 0.30f)
            {
                int cov = CountBits(_sectorMask);
                if (_paintLoad >= 0.55f || spaceDown || cov >= 6)
                {
                    FinalizePaintStep(gm);
                    return;
                }
                SetWarning("Sơn chưa đủ lớp (60–85%) — giữ LMB & xoay tiếp!", 1.2f);
            }

            if (!lmbHeld || gm.Profile.PaintStock <= 0) return;

            _paintLoad = Mathf.Clamp01(_paintLoad + 0.34f * _paintFlow * dt);
            int covered = CountBits(_sectorMask);
            _workProgress = covered / 8f;

            // Glide brush across the rotating barrel once dip animation finishes
            if (AnimatedLeverOrHead != null && _dipAnimTimer <= 0f)
            {
                float sweepX = Mathf.Sin(Time.time * 7f) * 0.11f;
                AnimatedLeverOrHead.localPosition = new Vector3(sweepX, 0.115f, 0.08f);
            }

            EmitColoredParticles(PencilItem.GetUnityColor(_selectedPaint), 1);

            SlottedItem.Color = _selectedPaint;
            SlottedItem.LivePaintFill = Mathf.Max(_paintLoad, _workProgress * 0.75f);
            SlottedItem.RefreshVisuals();

            if (_paintLoad >= 0.60f && _paintLoad <= 0.85f && covered >= 6)
            {
                SetWarning("ĐỦ SƠN & ĐỀU (60–85%)! Nhả LMB ngay để giữ độ bóng!", 0.5f);
            }
            else if (_paintLoad > 0.90f)
            {
                SlottedItem.Quality.PaintSmudged = true;
                SetWarning("QUÁ LÂU (>90%)! SƠN ĐANG CHẢY!", 0.7f);
            }

            if (_paintLoad >= 0.995f)
                FinalizePaintStep(gm);
        }

        private void FinalizePaintStep(PencilRoomGameManager gm)
        {
            if (gm.Profile.PaintStock <= 0) return;
            gm.Profile.PaintStock--;

            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                AnimatedLeverOrHead.localPosition = new Vector3(GetPotOffsetX(_selectedPaint), _baseToolLocalPos.y, _baseToolLocalPos.z);

            bool triggerDay2Red = gm.Profile.Day == 2 && !gm.Profile.Day2AnomalyTriggered && _selectedPaint == PencilColor.Yellow && gm.Profile.DeliveredToday >= 1;
            if (triggerDay2Red)
            {
                gm.Profile.Day2AnomalyTriggered = true;
                gm.Profile.KeptRedPencil_Day2 = true;
                SlottedItem.Color = PencilColor.Red;
                SlottedItem.IsAnomalyRed = true;
                SlottedItem.MemoryWhisper = "Thoáng tiếng cửa đóng & giọng nữ: \"Đừng đi.\"";
                SlottedItem.Stage = PencilStage.Painted;
                SlottedItem.Quality.PaintCoverage = 15;
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Red, false);
                EmitColoredParticles(PencilItem.GetUnityColor(PencilColor.Red), 12);
                gm.BroadcastForeman("Công nhân #04. Sản phẩm đó đột ngột biến Đỏ — KHÔNG ĐẠT. Bỏ ngay vào Thùng Phế Liệu. Đừng hỏi tại sao.", 8.5f);
                gm.NotifyToast("[Giọng nữ thoảng qua]: \"Đừng đi.\"", new Color(0.96f, 0.35f, 0.35f));
                return;
            }

            int cov = CountBits(_sectorMask);
            bool overDrip = _paintLoad > 0.90f;
            bool underCoat = _paintLoad < 0.50f || cov < 5;

            SlottedItem.Color = _selectedPaint;
            SlottedItem.Stage = PencilStage.Painted;
            SlottedItem.LivePaintFill = 1f;

            if (overDrip)
            {
                SlottedItem.Quality.PaintSmudged = true;
                SlottedItem.Quality.PaintCoverage = 7;
                PencilRoomAudio.Instance?.PlayPaintDrip();
                gm.TriggerImpactStamp("SƠN CHẢY LEM!", new Color(0.95f, 0.35f, 0.25f), false, true);
                gm.NotifyToast("SƠN CHẢY LEM! Giữ quá lâu >90% (-8 điểm sơn). Lấy Tẩy & Ferrule [E].", new Color(0.95f, 0.35f, 0.25f));
            }
            else if (underCoat)
            {
                SlottedItem.Quality.PaintSmudged = false;
                SlottedItem.Quality.PaintCoverage = 9;
                PencilRoomAudio.Instance?.PlayWoodBump(0.4f);
                gm.TriggerImpactStamp("SƠN HƠI MỎNG", new Color(0.96f, 0.72f, 0.28f), false, true);
                gm.NotifyToast($"Sơn hơi mỏng/chưa xoay hết 360° ({cov}/8). Gắn Tẩy & Ferrule [E].", new Color(0.96f, 0.72f, 0.28f));
            }
            else
            {
                SlottedItem.Quality.PaintSmudged = false;
                SlottedItem.Quality.PaintCoverage = 15;
                PencilRoomAudio.Instance?.PlayPaintShine();
                gm.TriggerImpactStamp("SƠN BÓNG SHINE!", new Color(0.32f, 0.95f, 0.62f), true);
                gm.NotifyToast($"SHINE! Sơn {PencilItem.GetColorName(_selectedPaint)} bóng đều 360°! Lấy Tẩy & Ferrule [E].", new Color(0.32f, 0.95f, 0.62f));
            }

            SlottedItem.RefreshVisuals();
            if (gm.Profile.Day >= 3 || _selectedPaint == PencilColor.Red)
                gm.TriggerMemoryReaction(_selectedPaint, false);
        }

        private void EmitColoredParticles(Color col, int count)
        {
            if (DustParticles == null || count <= 0) return;
            var main = DustParticles.main;
            main.startColor = col;
            DustParticles.Emit(count);
        }

        private static float GetPotOffsetX(PencilColor c) => c switch
        {
            PencilColor.Yellow => -0.21f,
            PencilColor.Red => -0.07f,
            PencilColor.Black => 0.07f,
            PencilColor.Teal => 0.21f,
            _ => -0.21f
        };

        private static int CountBits(int mask)
        {
            int c = 0;
            for (int i = 0; i < 8; i++)
                if ((mask & (1 << i)) != 0) c++;
            return c;
        }

        private void CyclePaintColor(PencilRoomGameManager gm, int dir)
        {
            PencilColor[] order = { PencilColor.Yellow, PencilColor.Red, PencilColor.Black, PencilColor.Teal };
            int idx = System.Array.IndexOf(order, _selectedPaint);
            if (idx < 0) idx = 0;
            _selectedPaint = order[(idx + dir + order.Length) % order.Length];
            if (Kind == StationKind.PaintAndFerrule && AnimatedLeverOrHead != null && _capturedToolOrigin)
                AnimatedLeverOrHead.localPosition = new Vector3(GetPotOffsetX(_selectedPaint), _baseToolLocalPos.y, _baseToolLocalPos.z);
            PencilRoomAudio.Instance?.PlayScrollTick(1.1f);
            gm.NotifyToast($"Đổi lọ sơn sang: {PencilItem.GetColorName(_selectedPaint)}", new Color(0.98f, 0.82f, 0.28f));
        }

        public StationHudFeedback GetHudFeedback(PencilRoomGameManager gm)
        {
            var fb = new StationHudFeedback();
            if (SlottedItem == null || gm == null) return fb;

            if (Kind == StationKind.WoodPlaner && SlottedItem.PartKind == RawPartKind.PencilWorkpiece)
            {
                bool easy = gm.Profile.Day == 1 || gm.Profile.AssistMode;
                fb.Active = true;
                fb.Mode = MiniMechanicMode.PlaneWood;
                fb.Title = "BÀN DUỖI GỖ: BÀO PHẲNG NẮP CEDAR";
                fb.VerbHint = "Giữ [LMB] + Đẩy/Kéo chuột qua lại (3 nhát) | [Scroll] Lực bào | [E] Lấy";
                fb.PrimaryProgress = _workProgress;
                fb.GaugeValue = _pressure;
                fb.SweetMin = easy ? 0.34f : 0.40f;
                fb.SweetMax = easy ? 0.78f : 0.72f;
                fb.DangerMin = 0.86f;
                fb.SubStepDone = _planeStrokesDone;
                fb.SubStepTotal = 3;
                fb.IsInSweetSpot = _pressure >= fb.SweetMin && _pressure <= fb.SweetMax;
                fb.StatusWarning = _liveWarning;
            }
            else if (Kind == StationKind.ViseAndGroove && SlottedItem.Stage == PencilStage.RawBlock)
            {
                bool easy = gm.Profile.Day == 1 || gm.Profile.AssistMode || gm.Profile.HasSharpKnife;
                fb.Active = true;
                fb.Mode = MiniMechanicMode.SteadyDragPressure;
                fb.Title = "TRẠM 1: KÉO DAO GỌT RÃNH + MẮT GỖ";
                fb.VerbHint = "Giữ [LMB] + Kéo chuột dọc gỗ (3 nhát) | [Scroll] Áp lực | [R] Lật gỗ";
                fb.PrimaryProgress = _workProgress;
                fb.GaugeValue = _pressure;
                fb.SweetMin = easy ? 0.34f : 0.40f;
                fb.SweetMax = easy ? 0.76f : 0.70f;
                fb.DangerMin = 0.85f;
                fb.TrackDeviation = _trackDrift;
                fb.SubStepDone = _groovePassesDone;
                fb.SubStepTotal = 3;
                fb.IsInSweetSpot = _pressure >= fb.SweetMin && _pressure <= fb.SweetMax && Mathf.Abs(_trackDrift) < 0.52f;
                fb.StatusWarning = _liveWarning;
            }
            else if (Kind == StationKind.GraphiteCutter && SlottedItem.PartKind == RawPartKind.GraphiteRod)
            {
                bool hasRuler = gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode;
                float tol = hasRuler ? 0.065f : 0.042f;
                fb.Active = true;
                fb.Mode = MiniMechanicMode.AlignSnapClick;
                fb.Title = "TRẠM 2: CĂN LƯỠI DAO & CHẶT CHÌ";
                fb.VerbHint = "Di chuột căn vạch 80% | Giữ [RMB] Soi gần | [Scroll] Tốc độ | CLICK [LMB] CHẶT";
                fb.GaugeValue = Mathf.InverseLerp(0.45f, 1.02f, _cutPos);
                fb.PrimaryProgress = fb.GaugeValue;
                fb.SweetMin = Mathf.InverseLerp(0.45f, 1.02f, 0.80f - tol);
                fb.SweetMax = Mathf.InverseLerp(0.45f, 1.02f, 0.80f + tol);
                fb.DangerMin = 1f;
                fb.TrackDeviation = (_cutPos - 0.80f) / 0.22f;
                fb.IsInSweetSpot = Mathf.Abs(_cutPos - 0.80f) <= tol;
                fb.StatusWarning = fb.IsInSweetSpot ? "ĐÚNG VẠCH 80% — CLICK [LMB] CHẶT ĐỨT!" : _liveWarning;
            }
            else if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.LeadFitted)
            {
                fb.Active = true;
                fb.Mode = MiniMechanicMode.GlueJustRight;
                fb.Title = "TRẠM 3: BÔI KEO VỪA ĐỦ (JUST ENOUGH)";
                fb.VerbHint = "Giữ [LMB] + Di chuột dọc rãnh | [Scroll] Lưu lượng | Nhả hoặc [Space] chốt 55–85%";
                fb.PrimaryProgress = _glueCoverage;
                fb.GaugeValue = _glueLevel;
                fb.SweetMin = 0.55f;
                fb.SweetMax = 0.85f;
                fb.DangerMin = 0.90f;
                fb.IsInSweetSpot = _glueLevel >= 0.55f && _glueLevel <= 0.85f && _glueCoverage >= 0.70f;
                fb.StatusWarning = _liveWarning;
            }
            else if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)
            {
                fb.Active = true;
                fb.Mode = MiniMechanicMode.ScrewPressClamp;
                fb.Title = "TRẠM 3: VẶN TRỤC ÉP CHẶT 2 NỬA GỖ";
                fb.VerbHint = "Giữ [LMB] hoặc bấm [Space] để xoay ép bản thép xuống 100%!";
                fb.PrimaryProgress = _pressClampProgress;
                fb.GaugeValue = _pressClampProgress;
                fb.SweetMin = 0.78f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = _pressClampProgress >= 0.78f;
                fb.StatusWarning = "Đang vặn ép nắp gỗ...";
            }
            else if (Kind == StationKind.TrimAndSand && (SlottedItem.Stage == PencilStage.Assembled || SlottedItem.Stage == PencilStage.Trimmed))
            {
                fb.Active = true;
                fb.Mode = MiniMechanicMode.RotateSand360;
                fb.Title = "TRẠM 4: TRỐNG MÀI TỐC ĐỘ CAO 360°";
                fb.VerbHint = "Giữ [LMB] + Xoay bút (Chuột / A-D / RMB) | [Scroll] Áp lực 40–70%";
                fb.PrimaryProgress = CountBits(_sectorMask) / 8f;
                fb.GaugeValue = _pressure;
                fb.SweetMin = 0.40f;
                fb.SweetMax = 0.70f;
                fb.DangerMin = 0.85f;
                fb.SectorMask = _sectorMask;
                fb.SubStepDone = CountBits(_sectorMask);
                fb.SubStepTotal = 8;
                fb.IsInSweetSpot = _pressure >= 0.40f && _pressure <= 0.70f;
                fb.StatusWarning = _liveWarning;
            }
            else if (Kind == StationKind.PaintAndFerrule && SlottedItem.Stage == PencilStage.Sanded)
            {
                fb.Active = true;
                fb.Mode = MiniMechanicMode.PaintRotateTiming;
                fb.Title = $"TRẠM 5: NHÚNG & LĂN SƠN [{PencilItem.GetColorName(_selectedPaint).ToUpper()}] 360°";
                fb.VerbHint = "[F] Đổi lọ màu | Giữ [LMB] nhúng & xoay 360° | Nhả ở vùng 60–85% tránh chảy";
                fb.PrimaryProgress = CountBits(_sectorMask) / 8f;
                fb.GaugeValue = _paintLoad;
                fb.SweetMin = 0.60f;
                fb.SweetMax = 0.85f;
                fb.DangerMin = 0.90f;
                fb.SectorMask = _sectorMask;
                fb.SubStepDone = CountBits(_sectorMask);
                fb.SubStepTotal = 8;
                fb.IsInSweetSpot = _paintLoad >= 0.60f && _paintLoad <= 0.85f && CountBits(_sectorMask) >= 6;
                fb.StatusWarning = _liveWarning;
            }

            return fb;
        }

        public void OnInteractKeyF(PlayerController player, PencilRoomGameManager gm)
        {
            switch (Kind)
            {
                case StationKind.SupplyGraphite:
                    _selectedGrade = (GraphiteGrade)(((int)_selectedGrade + 1) % 3);
                    gm.NotifyToast($"Đổi hộp Graphite sang độ cứng: {_selectedGrade}", new Color(0.45f, 0.88f, 0.98f));
                    break;
                case StationKind.PaintAndFerrule:
                    CyclePaintColor(gm, 1);
                    break;
                case StationKind.DeliveryHatch:
                    gm.SubmitDeliveryCrate(TrayItems);
                    break;
                case StationKind.GrooveMachine:
                    if (!gm.Profile.HasGrooveMachine) gm.NotifyToast("Chưa mua Máy Cắt Rãnh (800 Cr trong [Tab]).", new Color(0.95f, 0.72f, 0.25f));
                    else if (gm.Profile.Day == 5 && gm.Profile.Day5Processing3Paused && !gm.Profile.InterruptedMachine_Day5)
                    {
                        gm.Profile.InterruptedMachine_Day5 = true;
                        gm.Profile.Day5Processing3Paused = false;
                        gm.Profile.BasementHatchOpen = true;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.BroadcastForeman("Công nhân #04. Ông vừa làm gián đoạn quy trình #03. Ông có biết mình vừa làm chậm điều gì không? Đó là lý do ông vẫn an toàn.", 9.5f);
                        gm.NotifyToast("Đã ngắt quy trình #03! Nghe thấy chốt Hầm Tầng Dưới bật mở...", new Color(0.95f, 0.55f, 0.30f));
                    }
                    else
                    {
                        gm.Profile.GrooveMachineJammed = false;
                        gm.Profile.MachineDustLevel = 0;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.NotifyToast("Đã dọn mạt gỗ & thông kẹt Máy Cắt Rãnh!", new Color(0.32f, 0.92f, 0.55f));
                    }
                    break;
                case StationKind.ViseAndGroove:
                case StationKind.InspectionTray:
                    if (gm.Profile.Day >= 7 && gm.Profile.ListenedToOwnRecording_Day6 && SlottedItem != null && SlottedItem.IsFromBox7)
                        gm.TriggerEndingB_CarveOwnName();
                    break;
                case StationKind.RedTapeDrawer:
                    gm.PlayOwnRecordingTapeDay6();
                    break;
                case StationKind.GraphiteMachine:
                    if (!gm.Profile.HasGraphiteMachine) gm.NotifyToast("Chưa mua Máy Cắt Graphite (650 Cr trong [Tab]).", new Color(0.95f, 0.72f, 0.25f));
                    else
                    {
                        gm.Profile.GraphiteMachineJammed = false;
                        gm.Profile.MachineDustLevel = 0;
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.NotifyToast("Đã vệ sinh Máy Cắt Graphite!", new Color(0.32f, 0.92f, 0.55f));
                    }
                    break;
                case StationKind.WallBreaker:
                    gm.ToggleMasterPowerBreaker();
                    break;
                case StationKind.SleepBunk:
                    gm.SleepAndAdvanceDay();
                    break;
                case StationKind.LockedCorridorDoor:
                    gm.TryOpenLockedCorridor();
                    break;
                case StationKind.BasementHatch:
                    gm.TryEnterBasementEnding();
                    break;
                case StationKind.LoreClueProp:
                    gm.InteractLoreClue(LoreIndex);
                    break;
            }
        }

        public string GetPromptText(PlayerController player, PencilRoomGameManager gm)
        {
            return Kind switch
            {
                StationKind.SupplyWood => "[E] Lấy Thanh Gỗ Cedar thô",
                StationKind.SupplyGraphite => $"[E] Lấy Thanh Graphite ({_selectedGrade})  |  [F] Đổi HB/2B/4B",
                StationKind.WoodPlaner => SlottedItem == null
                    ? (player.HeldItem != null && player.HeldItem.Stage == PencilStage.RawBlock ? "[E] Đặt Thanh Gỗ lên Bàn Duỗi" : "Bàn Duỗi Gỗ: Mang [GỖ CEDAR thô] tới [E] bào phẳng thành nắp")
                    : (SlottedItem.IsTopWoodHalf
                        ? $"Nắp Gỗ ĐÃ DUỖI PHẲNG (Thẳng {SlottedItem.PlanedFlatness}/20)  |  [E] Lấy úp lên Trạm 3"
                        : $"[Giữ LMB + Đẩy/Kéo chuột] Bào thẳng {_planeStrokesDone}/3 nhát | [Scroll] Lực {Mathf.RoundToInt(_pressure * 100)}% | [E] Lấy"),
                StationKind.SupplyFerrule => "[E] Lấy Bộ Vòng Kim Loại & Tẩy",
                StationKind.SealedBox7 => gm.Profile.Day >= 7
                    ? "[E] Mở HỘP #07 lấy lõi Graphite Đen 4B đặc biệt"
                    : "Hộp Graphite #07 (Niêm phong băng đen: 'Đã xử lý. Đừng mở.')",
                StationKind.RedTapeDrawer => gm.Profile.Day >= 6
                    ? "[E / F] Mở Ngăn Kéo Tem Đỏ — Nghe Băng Ghi Âm #04"
                    : "Ngăn Kéo Tem Đỏ (Đang khóa)",
                StationKind.ViseAndGroove => SlottedItem == null
                    ? (player.HeldItem != null ? "[E] Kẹp gỗ vào Ê-tô" : "Trạm 1: Kẹp & Cắt Rãnh (Cầm thanh gỗ tới [E])")
                    : (SlottedItem.Stage == PencilStage.RawBlock
                        ? $"[Giữ LMB + Kéo chuột] Cắt {_groovePassesDone}/3 nhát | [Scroll] Áp lực {Mathf.RoundToInt(_pressure * 100)}% | [R] Lật | [E] Lấy"
                        : "[E] Nhấc phôi gỗ ra khỏi Kẹp"),
                StationKind.GraphiteCutter => SlottedItem == null
                    ? "Trạm 2: Căn & Chặt Graphite ([E] đặt thanh chì vào)"
                    : $"[Di chuột / RMB] Căn vạch {Mathf.RoundToInt(_cutPos * 100)}% (Chuẩn 80%) | [CLICK LMB] CHẶT | [Scroll] Tốc độ | [E] Lấy",
                StationKind.GlueAndPress => SlottedItem == null
                    ? $"Trạm 3: Bôi Keo & Máy Ép (Keo còn: {gm.Profile.GlueStock})"
                    : SlottedItem.Stage switch
                    {
                        PencilStage.LeadFitted => $"[Giữ LMB + Di chuột] Bôi keo ({Mathf.RoundToInt(_glueLevel * 100)}% / Chuẩn 55–85%) | [Space] Chốt",
                        PencilStage.Glued => "Đã bôi keo  |  Cầm [Nắp Gỗ đã duỗi] bấm [E] úp lên bàn ép",
                        PencilStage.Assembled => _pressClampPending
                            ? $"[Giữ LMB / Space] VẶN TRỤC ÉP NẮP ({Mathf.RoundToInt(_pressClampProgress * 100)}%)"
                            : "ĐÃ ÉP KHÍT NẮP!  |  Tay không bấm [E] lấy qua Trạm 4 (Trống Mài)",
                        _ => "[E] Nhấc phôi ra"
                    },
                StationKind.TrimAndSand => SlottedItem == null
                    ? "Trạm 4: Trống Mài 360° ([E] đặt phôi mới ghép)"
                    : (SlottedItem.Stage < PencilStage.Sanded
                        ? $"[Giữ LMB + Xoay Chuột/A-D] Phủ {CountBits(_sectorMask)}/8 góc | [Scroll] Áp lực {Mathf.RoundToInt(_pressure * 100)}%"
                        : "[E] Thân bút đã mài láng 360° — Lấy ra mang đi Sơn"),
                StationKind.PaintAndFerrule => SlottedItem == null
                    ? $"Trạm 5: Nhúng & Lăn Sơn [{PencilItem.GetColorName(_selectedPaint)}] (Còn {gm.Profile.PaintStock}) | [F / Scroll] Đổi màu"
                    : (SlottedItem.Stage == PencilStage.Sanded
                        ? $"[Giữ LMB nhúng & xoay 360°] Phủ {CountBits(_sectorMask)}/8 ({Mathf.RoundToInt(_paintLoad * 100)}% / Chuẩn 60–85%) | [F] Đổi màu"
                        : "[E] Gắn [Tẩy & Ferrule] hoặc lấy bút ra"),
                StationKind.InspectionTray => SlottedItem == null
                    ? "Khay Kiểm Tra Chất Lượng ([E] đặt bút lên soi | [Q] Soi nhanh)"
                    : (gm.Profile.Day >= 7 && gm.Profile.ListenedToOwnRecording_Day6 && SlottedItem.IsFromBox7
                        ? $"[E] Lấy bút: {SlottedItem.Quality.TotalScore}/100  |  [F] KHẮC TÊN MÌNH LÊN BÚT (NHỚ LẠI)"
                        : $"[E] Lấy bút: {SlottedItem.Quality.TotalScore}/100 (Hạng {SlottedItem.Quality.Grade}) — {SlottedItem.Quality.BuildDefectSummary()}"),
                StationKind.DeliveryHatch => $"Cửa Giao Hàng (Trên khay: {TrayItems.Count} bút)  |  [E] Đặt/Lấy  |  [F] KÉO CẦN GỬI ĐƠN",
                StationKind.ScrapBin => "[E] Vứt phôi hỏng vào Thùng Phế Liệu",
                StationKind.GrooveMachine => !gm.Profile.HasGrooveMachine
                    ? "Vị trí Máy Cắt Rãnh (Mở trong [Tab] giá 800 Cr)"
                    : (gm.Profile.Day5Processing3Paused ? "[F] MÁY DỪNG: ĐANG XỬ LÝ #03 (62%) — Bấm [F] ngắt quy trình!"
                        : (gm.Profile.GrooveMachineJammed ? "[F] MÁY KẸT! Dọn mạt gỗ ngay!" : $"Máy Cắt Rãnh [Bụi: {gm.Profile.MachineDustLevel}%]  |  [E] Nạp gỗ thô  |  [F] Dọn bụi")),
                StationKind.GraphiteMachine => !gm.Profile.HasGraphiteMachine
                    ? "Vị trí Máy Cắt Graphite (Mở trong [Tab] giá 650 Cr)"
                    : (gm.Profile.GraphiteMachineJammed ? "[F] MÁY KẸT! Sửa ngay!" : $"Máy Cắt Graphite [Bụi: {gm.Profile.MachineDustLevel}%]  |  [E] Nạp thanh chì  |  [F] Dọn bụi"),
                StationKind.SleepBunk => $"Giường Công Nhân  |  [F] Ngủ & Sang Ngày Mới (Ngày {gm.Profile.Day} -> {Mathf.Min(7, gm.Profile.Day + 1)})",
                StationKind.WallBreaker => $"Cầu Dao Tổng Phòng Máy ({(gm.Profile.PowerBreakerOn ? "ĐANG BẬT" : "ĐÃ NGẮT")})  |  [F] Gạt cầu dao",
                StationKind.LockedCorridorDoor => gm.Profile.LockedCorridorOpen
                    ? "Hành lang Kho Lưu Trữ (Đã mở)"
                    : (gm.Profile.Day >= 6 ? "[F] Đẩy cửa Hành Lang Lưu Trữ (Vừa mở khóa!)" : "Cửa Hành Lang Bị Khóa Từ Bên Trong..."),
                StationKind.BasementHatch => gm.Profile.BasementHatchOpen
                    ? "[F] Cửa Hầm Tầng Dưới — Bấm để xuống Tầng Điều Khiển (Ending B / C)"
                    : "Nắp Hầm Tầng Dưới (Bị hàn kín — Chưa tìm thấy chìa/mã)",
                StationKind.LoreClueProp => "[E / F] Kiểm tra hiện vật & Manh mối",
                _ => ""
            };
        }
    }
}
