using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public enum StationKind
    {
        SupplyWood,
        SupplyGraphite,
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
        RedTapeDrawer,
        LeadKiln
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
        public Transform SecondaryAnimatedPart;
        public GameObject WoodCurlPrefab;
        public Renderer StatusLampRenderer;
        public ParticleSystem DustParticles;
        public GameObject StationSign;
        public GameObject DiegeticBoardRoot;
        public Transform DiegeticAngleNeedle;
        public Transform DiegeticPressNeedle;
        public Transform DiegeticDepthSlider;
        public GameObject FocusGloveHand;
        public Transform LiveBladeCurl;
        public Light KilnGlowLight;

        public PencilItem SlottedItem { get; private set; }
        public bool IsViseClamped => _viseClamped;
        public ChiselProfile ActiveChiselProfile => _chiselProfile;
        public bool IsKilnDoorClosed => _kilnDoorClosed;

        public void SelectChiselProfile(ChiselProfile profile)
        {
            if (_chiselProfile == profile) return;
            _chiselProfile = profile;
            PencilRoomAudio.Instance?.PlayScrollTick(profile == ChiselProfile.FlatWide ? 0.72f : (profile == ChiselProfile.RoundGouge ? 1.0f : 1.30f));
        }

        public static string GetChiselLabel(ChiselProfile p) => p switch
        {
            ChiselProfile.FlatWide => "1: Dẹt Phá",
            ChiselProfile.DetailPoint => "3: Nhọn Tỉa",
            _ => "2: Mũi U"
        };
        public readonly List<PencilItem> TrayItems = new List<PencilItem>();
        private readonly Queue<GameObject> _curlPool = new Queue<GameObject>();

        public bool KeepsFocusActive =>
            SlottedItem != null && (
                (Kind == StationKind.ViseAndGroove && SlottedItem.Stage == PencilStage.RawBlock)
                || (Kind == StationKind.GraphiteCutter && SlottedItem.PartKind == RawPartKind.PowderPouch)
                || (Kind == StationKind.LeadKiln && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
                || (Kind == StationKind.GlueAndPress && (SlottedItem.Stage == PencilStage.LeadFitted || (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)))
                || (Kind == StationKind.TrimAndSand && (SlottedItem.Stage == PencilStage.Assembled || SlottedItem.Stage == PencilStage.Trimmed))
                || (Kind == StationKind.PaintAndFerrule && (SlottedItem.Stage == PencilStage.Sanded || (SlottedItem.Stage == PencilStage.Painted && _crimpPending)))
                || (Kind == StationKind.InspectionTray && SlottedItem.TipSharpness < 1.0f && SlottedItem.Stage >= PencilStage.Sanded)
            );

        public bool LocksCameraWhileWorking =>
            SlottedItem != null && (
                Kind == StationKind.ViseAndGroove
                || Kind == StationKind.GraphiteCutter
                || Kind == StationKind.LeadKiln
                || Kind == StationKind.GlueAndPress
                || Kind == StationKind.TrimAndSand
                || (Kind == StationKind.PaintAndFerrule && (SlottedItem.Stage == PencilStage.Sanded || _crimpPending))
                || (Kind == StationKind.InspectionTray && SlottedItem.TipSharpness < 1.0f && SlottedItem.Stage >= PencilStage.Sanded)
            );

        // Shared & per-station tactile state
        private float _workProgress;
        private float _pressure = 0.55f;
        private float _basePressure = 0.55f;
        private float _knifePosX = -0.13f;
        private float _knifeDir = 1f;
        private float _bladeAngleDeg;
        private float _bladeSpeed;
        private float _bladeVibration;
        private int _warnedKnotSeg = -1;
        private float _lastKnotTickTime;
        private float _knotOverload;
        private float _weakOverload;
        private float _dampTearAccum;
        private float _slipWarnCooldown;
        private bool _bladeStuck;
        private int _groovePassesDone;
        private int _deviationCount;
        private float _knotPosX = 0.02f;
        private bool _viseClamped;
        private ChiselProfile _chiselProfile = ChiselProfile.RoundGouge;
        private bool _activelyCuttingWood;
        private float _knifePosZ;
        private float _curlAccum;
        private Vector3 _baseSecondaryPos;
        private bool _capturedSecondaryOrigin;

        private float _mixGraphiteRatio = 0.56f;
        private float _mixMoisture = 0.30f;
        private float _kneadHomogeneity;
        private float _pestleAngle;
        private float _pestlePlunge;

        private bool _kilnDoorClosed;
        private float _kilnTempC = 220f;
        private float _kilnPower = 0.35f;
        private float _kilnBakeProgress;
        private float _kilnOverheat;
        private bool _kilnDoneBellPlayed;

        private float _glueLevel;
        private float _glueCoverage;
        private float _glueNozzleX;
        private int _glueSegMask;
        private bool _pressClampPending;
        private float _pressClampProgress;

        private float _rollAngleDeg;
        private int _sectorMask;
        private float _sandSlideX;
        private float _idleSpotTime;
        private float _sandTotalLoad;

        private float _paintLoad;
        private float _paintFlow = 0.80f;
        private float _brushSweepX;
        private float _dipAnimTimer;
        private bool _crimpPending;
        private float _crimpPos;
        private float _crankAngleDeg;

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
            if (SecondaryAnimatedPart != null && !_capturedSecondaryOrigin)
            {
                _baseSecondaryPos = SecondaryAnimatedPart.localPosition;
                _capturedSecondaryOrigin = true;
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
            if (Kind == StationKind.ViseAndGroove)
            {
                if (SecondaryAnimatedPart != null && _capturedSecondaryOrigin)
                {
                    float targetJawDeg = (_viseClamped && SlottedItem != null) ? -2f : 16f;
                    SecondaryAnimatedPart.localRotation = Quaternion.Slerp(
                        SecondaryAnimatedPart.localRotation,
                        Quaternion.Euler(0f, 0f, targetJawDeg),
                        Time.deltaTime * 14f);
                }

                var gm = PencilRoomGameManager.Instance;
                var pl = gm != null ? gm.Player : null;
                bool inFocus = pl != null && pl.IsFocusMode && pl.FocusedStation == this && SlottedItem != null && SlottedItem.Stage == PencilStage.RawBlock;
                if (FocusGloveHand != null) FocusGloveHand.SetActive(inFocus);
                if (StationSign != null) StationSign.SetActive(!inFocus);
                if (DiegeticBoardRoot != null) DiegeticBoardRoot.SetActive(SlottedItem != null && SlottedItem.Stage == PencilStage.RawBlock);

                if (DiegeticAngleNeedle != null)
                    DiegeticAngleNeedle.localRotation = Quaternion.Euler(0f, 0f, -_bladeAngleDeg * 3.2f);
                if (DiegeticPressNeedle != null)
                    DiegeticPressNeedle.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(120f, -120f, _pressure));
                if (DiegeticDepthSlider != null)
                    DiegeticDepthSlider.localPosition = new Vector3(-0.03468f, Mathf.Lerp(-0.02176f, 0.02176f, Mathf.Clamp01(_workProgress)), 0f);

                if (LiveBladeCurl != null)
                {
                    if (!_activelyCuttingWood)
                        _curlAccum = Mathf.MoveTowards(_curlAccum, 0f, Time.deltaTime * 0.55f);
                    bool showCurl = inFocus && _curlAccum > 0.014f;
                    LiveBladeCurl.gameObject.SetActive(showCurl);
                    if (showCurl)
                    {
                        float profileMult = _chiselProfile == ChiselProfile.FlatWide ? 1.24f : (_chiselProfile == ChiselProfile.DetailPoint ? 0.68f : 1.0f);
                        float s = Mathf.Lerp(0.35f, 1.15f, Mathf.Clamp01(_curlAccum / 0.24f)) * profileMult;
                        LiveBladeCurl.localScale = Vector3.one * s;
                    }
                }
                _activelyCuttingWood = false;
            }

            if (Kind == StationKind.LeadKiln)
            {
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    float doorTargetY = _kilnDoorClosed ? 0f : -72f;
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(
                        AnimatedLeverOrHead.localRotation,
                        _baseToolLocalRot * Quaternion.Euler(0f, doorTargetY, 0f),
                        Time.deltaTime * 10f);
                }
                if (SecondaryAnimatedPart != null)
                {
                    float temp01 = Mathf.InverseLerp(200f, 1200f, _kilnTempC);
                    SecondaryAnimatedPart.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(125f, -125f, temp01));
                }
                if (KilnGlowLight != null)
                {
                    float heat01 = Mathf.InverseLerp(220f, 1100f, _kilnTempC);
                    KilnGlowLight.intensity = Mathf.Lerp(0.35f, 4.8f, heat01) + Mathf.Sin(Time.time * 14f) * (0.25f * heat01);
                    KilnGlowLight.color = Color.Lerp(new Color(0.85f, 0.35f, 0.12f), new Color(1.0f, 0.65f, 0.22f), heat01);
                }
            }

            if (Kind == StationKind.GraphiteCutter)
            {
                if (DiegeticAngleNeedle != null)
                {
                    float rPos = Mathf.Lerp(-0.044f, 0.044f, Mathf.InverseLerp(0.40f, 0.90f, _mixGraphiteRatio));
                    DiegeticAngleNeedle.localPosition = new Vector3(rPos, 0.015f, -0.002f);
                }
                if (DiegeticPressNeedle != null)
                {
                    float mPos = Mathf.Lerp(-0.044f, 0.044f, Mathf.InverseLerp(0.10f, 0.95f, _mixMoisture));
                    DiegeticPressNeedle.localPosition = new Vector3(mPos, -0.014f, -0.002f);
                }
            }
            if (Kind == StationKind.InspectionTray)
            {
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                    AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(_crankAngleDeg, 0f, 0f);
                if (SlottedItem != null && SlottedItem.Stage >= PencilStage.Sanded)
                {
                    Vector3 targetPos = !SlottedItem.IsTipSharpened ? new Vector3(-0.055f, 0.025f, 0f) : Vector3.zero;
                    SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, targetPos, Time.deltaTime * 12f);
                }
            }
            if (Kind == StationKind.GlueAndPress && SecondaryAnimatedPart != null && _capturedSecondaryOrigin)
            {
                bool showNozzle = SlottedItem != null && SlottedItem.Stage == PencilStage.LeadFitted;
                SecondaryAnimatedPart.gameObject.SetActive(showNozzle);
                if (showNozzle)
                {
                    float nozY = _baseSecondaryPos.y;
                    SecondaryAnimatedPart.localPosition = Vector3.Lerp(
                        SecondaryAnimatedPart.localPosition,
                        new Vector3(_baseSecondaryPos.x + _glueNozzleX, nozY, _baseSecondaryPos.z),
                        Time.deltaTime * 18f);
                }
            }
            if (Kind == StationKind.TrimAndSand && SlottedItem != null && SlottedItem.Stage < PencilStage.Sanded)
            {
                SlottedItem.transform.localPosition = Vector3.Lerp(
                    SlottedItem.transform.localPosition,
                    new Vector3(_sandSlideX, 0f, 0f),
                    Time.deltaTime * 16f);
            }

            if (AnimatedLeverOrHead == null || !_capturedToolOrigin) return;

            if (Kind == StationKind.GraphiteCutter)
            {
                bool kneading = SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch;
                if (kneading)
                {
                    float r = 0.036f * (1f - _pestlePlunge * 0.3f);
                    float px = Mathf.Cos(_pestleAngle) * r;
                    float pz = Mathf.Sin(_pestleAngle) * r;
                    float py = -_pestlePlunge * 0.028f;
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _baseToolLocalPos + new Vector3(px, py, pz), Time.deltaTime * 18f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot * Quaternion.Euler(Mathf.Sin(_pestleAngle) * 14f, 0f, -Mathf.Cos(_pestleAngle) * 14f), Time.deltaTime * 16f);
                }
                else
                {
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _baseToolLocalPos, Time.deltaTime * 10f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot, Time.deltaTime * 10f);
                }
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
                else if (Kind == StationKind.GraphiteMachine && (item.PartKind == RawPartKind.PowderPouch || item.PartKind == RawPartKind.UnfiredLeadRod || item.PartKind == RawPartKind.GraphiteRod))
                {
                    item.PartKind = RawPartKind.GraphiteRod;
                    item.IsKneadingInBowl = false;
                    item.CutLengthRatio = 0.80f;
                    item.MixHomogeneity = 1f;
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
            if (Kind == StationKind.LeadKiln && SlottedItem != null && _kilnDoorClosed && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
            {
                gm.NotifyToast("Lò đang đóng kín! Bấm [F] mở cửa lò (hoặc nung xong bấm [Space]) trước khi lấy!", new Color(0.96f, 0.72f, 0.25f));
                return null;
            }
            if (SlottedItem != null)
            {
                if (Kind == StationKind.GlueAndPress && _pressClampPending)
                {
                    gm.NotifyToast("Chưa vặn ép nắp! Giữ [LMB] hoặc [Space] ép chặt 2 nửa gỗ trước!", new Color(0.96f, 0.72f, 0.25f));
                    return null;
                }
                var outItem = SlottedItem;
                outItem.IsKneadingInBowl = false;
                outItem.RefreshVisuals();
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
                var pouch = gm.SpawnItem(RawPartKind.PowderPouch, SlotAnchor.position + Vector3.up * 0.2f);
                pouch.Grade = _selectedGrade;
                pouch.GraphiteRatio = _selectedGrade == GraphiteGrade.B4 ? 0.72f : (_selectedGrade == GraphiteGrade.B2 ? 0.63f : 0.54f);
                pouch.MixMoisture = 0.28f;
                pouch.MixHomogeneity = 0f;
                pouch.RefreshVisuals();
                return pouch;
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
                if (!item.IsTipSharpened)
                {
                    gm.NotifyToast("Đầu bút chưa chuốt nhọn! Mang qua Bàn 6 (Gọt & Soi) [E] chuốt nhọn trước khi giao!", new Color(0.95f, 0.52f, 0.28f));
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
                    if (SlottedItem.IsWoodRuined)
                    {
                        gm.NotifyToast("Phôi gỗ đã nứt vỡ — hãy lấy ra vứt vào Thùng Phế Liệu [E]!", new Color(0.95f, 0.30f, 0.25f));
                        return false;
                    }
                    float diff = Mathf.Abs(item.CutLengthRatio - 0.80f);
                    bool badGroove = SlottedItem.Quality.Straightness < 14 || SlottedItem.Quality.WoodCracked;
                    SlottedItem.Quality.LengthAccuracy = Mathf.Clamp(Mathf.RoundToInt(10f - diff * 24f), 2, 10);
                    SlottedItem.Quality.LeadMisaligned = diff > 0.14f || badGroove;
                    SlottedItem.Quality.CoreAlignment = badGroove
                        ? Mathf.Min(12, SlottedItem.Quality.CoreAlignment)
                        : (SlottedItem.Quality.LeadMisaligned ? 11 : 19);
                    SlottedItem.Grade = item.Grade;
                    SlottedItem.IsFromBox7 = SlottedItem.IsFromBox7 || item.IsFromBox7;
                    SlottedItem.Stage = PencilStage.LeadFitted;
                    SlottedItem.RefreshVisuals();
                    Destroy(item.gameObject);
                    PencilRoomAudio.Instance?.PlayWoodBump(badGroove ? 0.85f : 0.6f);
                    if (badGroove)
                        gm.NotifyToast("RÃNH BỊ LỆCH/NỨT — Lắp chì bị kênh & lỏng! Mang sang Trạm 3.", new Color(0.96f, 0.55f, 0.25f));
                    else
                        gm.NotifyToast($"Lắp lõi {SlottedItem.Grade} khít rãnh! Đem sang Trạm 3 (Keo & Ép).", new Color(0.30f, 0.88f, 0.95f));
                    return true;
                }
                if (item.IsTopWoodHalf)
                {
                    if (SlottedItem.Stage == PencilStage.Glued)
                    {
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
                            gm.Player?.EnterFocusMode(this);
                            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
                            gm.NotifyToast("Đã úp nắp gỗ! Focus Mode: Giữ [LMB]+Xoay chuột/A-D (hoặc [Space]) vặn ép!", new Color(0.95f, 0.80f, 0.28f));
                        }
                        return true;
                    }
                    if (SlottedItem.Stage == PencilStage.LeadFitted)
                    {
                        gm.NotifyToast("Chưa bôi keo! Giữ [LMB] + Kéo vòi keo dọc rãnh trước.", new Color(0.96f, 0.72f, 0.25f));
                        return false;
                    }
                }
                if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.Glued && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock)
                {
                    gm.NotifyToast("Khối gỗ chưa tạo rãnh! Đem lên Trạm 1 (Kẹp Ê-tô) cắt rãnh trước rồi mới úp lên!", new Color(0.95f, 0.55f, 0.25f));
                    return false;
                }
                if (item.PartKind == RawPartKind.FerruleKit && SlottedItem.Stage == PencilStage.Painted)
                {
                    Destroy(item.gameObject);
                    if (gm.Profile.HasAutoClamp)
                    {
                        SlottedItem.Stage = PencilStage.Completed;
                        SlottedItem.Quality.FerruleAndEraser = 10;
                        SlottedItem.RefreshVisuals();
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.Player?.AddCameraImpulse(0.012f);
                        gm.TriggerImpactStamp("HOÀN THÀNH BÚT!", new Color(0.98f, 0.80f, 0.25f), true);
                        gm.NotifyToast("Kẹp tự động dập tẩy & ferrule 10/10! Mang qua Khay Kiểm Tra.", new Color(0.98f, 0.80f, 0.25f));
                    }
                    else
                    {
                        _crimpPending = true;
                        _crimpPos = -0.55f;
                        gm.Player?.EnterFocusMode(this);
                        PencilRoomAudio.Instance?.PlayWoodBump(0.4f);
                        gm.NotifyToast("Đã lồng vòng đồng & tẩy lên đuôi bút! Di chuột Trái/Phải căn tâm rồi CLICK [LMB]/[Space] dập khít!", new Color(0.96f, 0.84f, 0.34f));
                    }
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
            if (Kind == StationKind.GraphiteCutter && item.PartKind == RawPartKind.PowderPouch)
            {
                _selectedGrade = item.Grade;
                _mixGraphiteRatio = Mathf.Clamp(item.GraphiteRatio, 0.40f, 0.90f);
                _mixMoisture = Mathf.Clamp(item.MixMoisture, 0.15f, 0.92f);
                _kneadHomogeneity = Mathf.Clamp01(item.MixHomogeneity);
                item.IsKneadingInBowl = true;
                item.LiveKneadSquish = 0.1f;
                item.RefreshVisuals();
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast($"Đổ bột vào cối ({_selectedGrade}): [A/D] Cân Than/Sét | [Scroll] Nước | Giữ [LMB]+Xoay chuột nhào!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.LeadKiln && item.PartKind == RawPartKind.UnfiredLeadRod)
            {
                _kilnDoorClosed = false;
                _kilnTempC = Mathf.Max(_kilnTempC, 240f);
                _kilnBakeProgress = 0f;
                _kilnOverheat = 0f;
                _kilnDoneBellPlayed = false;
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Đã đặt Thanh Chì Sống vào Lò Nung! Bấm [F] ĐÓNG CỬA & ĐỐT LÒ (Canh 820–980°C)!", new Color(0.98f, 0.68f, 0.28f));
            }
            else if (Kind == StationKind.GlueAndPress && item.Stage == PencilStage.LeadFitted)
            {
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Focus Mode: Di chuột Trái/Phải đưa vòi keo + giữ [LMB] rải đều 55–85% dọc rãnh!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.TrimAndSand && (item.Stage == PencilStage.Assembled || item.Stage == PencilStage.Trimmed))
            {
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Focus Mode: Giữ [LMB] + Trượt Trái/Phải & Xoay [A/D / Chuột Y] mài 6 mặt lục giác!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.PaintAndFerrule && item.Stage == PencilStage.Sanded)
            {
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast($"Focus Mode: [F] Chọn màu ({PencilItem.GetColorName(_selectedPaint)}) | Giữ [LMB]+Kéo ngang quét cọ & [A/D] xoay 6 mặt!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.ViseAndGroove)
            {
                if (!item.WoodPropsInitialized)
                    item.InitializeWoodPropertiesForDay(gm.Profile.Day);
                _viseClamped = gm.Profile.HasAutoClamp;
                item.LiveViseYawOffset = _viseClamped ? 0f : 3.2f;
                item.RefreshVisuals();
                if (item.Stage == PencilStage.RawBlock)
                    gm.Player?.EnterFocusMode(this);
                if (!_viseClamped)
                    gm.NotifyToast($"Focus Mode: Gỗ [Vân {item.WoodGrainAngleDeg:+0.0;-0.0;0.0}° | {item.GetMoistureShortLabel()}]. [A/D] căn vân -> [F] siết Ê-tô! ([Esc] thoát)", new Color(0.95f, 0.82f, 0.32f));
                else
                    gm.NotifyToast($"Focus Mode: Ê-tô đã siết [Vân {item.WoodGrainAngleDeg:+0.0;-0.0;0.0}° | {item.GetMoistureShortLabel()}]. Di chuột đục rãnh! ([Esc] thoát)", new Color(0.55f, 0.92f, 0.62f));
            }
            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);

            if (Kind == StationKind.InspectionTray)
            {
                if (!item.IsTipSharpened && item.Stage >= PencilStage.Sanded)
                {
                    gm.Player?.EnterFocusMode(this);
                    gm.NotifyToast("Focus Mode: Đút bút vào đồ chuốt! Giữ [LMB]+Xoay chuột/[A-D] quay tay gọt ([Scroll] lực đẩy)!", new Color(0.96f, 0.84f, 0.34f));
                }
                else
                {
                    gm.InspectPencilItem(item);
                }
            }

            return true;
        }

        private void ResetMiniState()
        {
            _workProgress = 0f;
            _pressure = 0.55f;
            _basePressure = 0.55f;
            _knifePosX = 0.09f;
            _knifePosZ = 0f;
            _knifeDir = 1f;
            _bladeAngleDeg = 0f;
            _bladeSpeed = 0f;
            _bladeVibration = 0f;
            _warnedKnotSeg = -1;
            _lastKnotTickTime = 0f;
            _knotOverload = 0f;
            _weakOverload = 0f;
            _dampTearAccum = 0f;
            _slipWarnCooldown = 0f;
            _bladeStuck = false;
            _groovePassesDone = 0;
            _deviationCount = 0;
            _viseClamped = false;
            _chiselProfile = ChiselProfile.RoundGouge;
            _activelyCuttingWood = false;
            _curlAccum = 0f;
            _knotPosX = Random.Range(-0.04f, 0.05f);

            _mixGraphiteRatio = 0.56f;
            _mixMoisture = 0.30f;
            _kneadHomogeneity = 0f;
            _pestleAngle = 0f;
            _pestlePlunge = 0f;

            _kilnDoorClosed = false;
            _kilnTempC = 220f;
            _kilnPower = 0.35f;
            _kilnBakeProgress = 0f;
            _kilnOverheat = 0f;
            _kilnDoneBellPlayed = false;

            _glueLevel = 0f;
            _glueCoverage = 0f;
            _glueNozzleX = -0.10f;
            _glueSegMask = 0;
            _pressClampPending = false;
            _pressClampProgress = 0f;

            _rollAngleDeg = 0f;
            _sectorMask = 0;
            _sandSlideX = 0f;
            _idleSpotTime = 0f;
            _sandTotalLoad = 0f;

            _paintLoad = 0f;
            _paintFlow = 0.80f;
            _brushSweepX = 0f;
            _dipAnimTimer = 0f;
            _crimpPending = false;
            _crimpPos = 0f;
            _crankAngleDeg = 0f;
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
                StationKind.ViseAndGroove => item.PartKind == RawPartKind.PencilWorkpiece,
                StationKind.GraphiteCutter => item.PartKind == RawPartKind.PowderPouch,
                StationKind.LeadKiln => item.PartKind == RawPartKind.UnfiredLeadRod,
                StationKind.GlueAndPress => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.LeadFitted,
                StationKind.TrimAndSand => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.Assembled,
                StationKind.PaintAndFerrule => item.PartKind == RawPartKind.PencilWorkpiece && item.Stage >= PencilStage.Sanded,
                StationKind.InspectionTray => item.PartKind == RawPartKind.PencilWorkpiece,
                StationKind.GrooveMachine => gm.Profile.HasGrooveMachine && item.PartKind == RawPartKind.PencilWorkpiece && item.Stage == PencilStage.RawBlock,
                StationKind.GraphiteMachine => gm.Profile.HasGraphiteMachine && (item.PartKind == RawPartKind.PowderPouch || item.PartKind == RawPartKind.UnfiredLeadRod),
                _ => false
            };
        }

        private static string BuildSlottedBusyMessage(PencilItem slotted)
        {
            if (slotted == null) return "Trạm đang bận! Tay không bấm [E] nhấc ra trước.";
            if (slotted.PartKind == RawPartKind.PowderPouch)
                return "Cối đang có bột nhào! Nhào xong bấm [Space], hoặc tay không [E] lấy ra.";
            if (slotted.PartKind == RawPartKind.UnfiredLeadRod)
                return "Lò đang có Thanh Chì Sống! Bấm [F] đốt lò & nung chín 820–980°C!";
            if (slotted.PartKind != RawPartKind.PencilWorkpiece)
                return "Trạm đang có phôi! Tay không bấm [E] nhấc phôi ra trước.";

            return slotted.Stage switch
            {
                PencilStage.RawBlock => "Trên trạm đang có gỗ thô — Giữ [LMB] + Kéo chuột cắt 3 đường, hoặc [E] lấy ra.",
                PencilStage.Grooved => "Trên trạm đang có gỗ đã cắt rãnh — cần lắp Thanh Graphite [E]!",
                PencilStage.LeadFitted => "Trên trạm đang có phôi — Giữ [LMB] + Di chuột bôi keo!",
                PencilStage.Glued => "Phôi đã bôi keo — lấy [GỖ CEDAR], tạo rãnh ở Trạm 1 rồi úp lên!",
                PencilStage.Assembled or PencilStage.Trimmed => "Nắp gỗ ĐÃ ÉP XONG! Thả vật trên tay [E] rồi nhấc phôi qua Trạm 4.",
                PencilStage.Sanded => "Đã mài nhẵn 360° xong! Thả đồ rồi lấy phôi qua Trạm 5 (Sơn).",
                PencilStage.Painted => "Đã sơn xong — hãy lấy [TẨY & VÒNG] bấm [E] gắn vào đuôi bút!",
                _ => "Bút đã xong! Tay không bấm [E] lấy sang Khay Kiểm Tra."
            };
        }

        private void NotifyWrongStation(PencilItem item, PencilRoomGameManager gm)
        {
            string msg;
            if (item.PartKind == RawPartKind.PowderPouch)
                msg = "Gói Bột Chì & Đất Sét: Đặt vào cối Trạm 2 (Nhào & Nặn Chì) bằng [E]!";
            else if (item.PartKind == RawPartKind.UnfiredLeadRod)
                msg = "Thanh Chì Sống chưa nung! Đặt vào [Lò Nung Chì] bên trái bàn để nung chín!";
            else if (item.PartKind == RawPartKind.GraphiteRod)
                msg = "Thanh Graphite đã nung: Lắp thẳng vào gỗ đã tạo rãnh ở Trạm 1 (hoặc cầm rãnh gỗ trên bàn)!";
            else if (item.PartKind == RawPartKind.FerruleKit)
                msg = "Bộ Tẩy & Ferrule: Sơn xong ở Trạm 5 rồi mới gắn vào đuôi bút!";
            else
            {
                msg = item.Stage switch
                {
                    PencilStage.RawBlock => "Khối gỗ thô: Cần cắt rãnh ở Trạm 1 (Kẹp Ê-tô) trước!",
                    PencilStage.Grooved => "Gỗ đã tạo rãnh: Lắp lõi chì vào đây HOẶC đem úp làm nắp lên phôi đã bôi keo ở Trạm 3!",
                    PencilStage.LeadFitted => "Đã lắp lõi chì: Mang qua Trạm 3 (Keo & Ép Nắp)!",
                    PencilStage.Glued => "Đã bôi keo: Lấy khối gỗ tạo rãnh ở Trạm 1 rồi đem úp lên ở Trạm 3!",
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
                case StationKind.ViseAndGroove:
                    StepViseAndGroove(gm, player, hitWorldPoint, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, rmbHeld, rDown, spaceDown, dt);
                    break;
                case StationKind.GraphiteCutter:
                    StepKneadAndMix(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, spaceDown, dt);
                    break;
                case StationKind.LeadKiln:
                    StepLeadKiln(gm, player, scrollSteps, lmbHeld, lmbDown, spaceDown, dt);
                    break;
                case StationKind.GlueAndPress:
                    StepGlueAndPress(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbUp, spaceDown, dt);
                    break;
                case StationKind.TrimAndSand:
                    StepTrimAndSand(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, rmbHeld, dt);
                    break;
                case StationKind.PaintAndFerrule:
                    StepPaintAndFerrule(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, lmbUp, rmbHeld, spaceDown, dt);
                    break;
                case StationKind.InspectionTray:
                    StepInspectionSharpener(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, dt);
                    break;
            }
        }

        private void StepViseAndGroove(
            PencilRoomGameManager gm, PlayerController player, Vector3 hitWorldPoint, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, bool rmbHeld, bool rDown, bool spaceDown, float dt)
        {
            if (SlottedItem.Stage != PencilStage.RawBlock)
            {
                SlottedItem.SetKnotAlertVisual(false, -1, false);
                if (lmbDown)
                {
                    gm.NotifyToast(SlottedItem.IsWoodRuined
                        ? "Phôi gỗ đã nứt vỡ — bấm [E] nhấc vứt Thùng Phế Liệu!"
                        : (SlottedItem.Stage == PencilStage.Grooved
                            ? "Đã đục rãnh xong! Bấm [E] lấy gỗ lắp chì hoặc mang úp lên Trạm 3."
                            : "Phôi này xong bước Trạm 1 rồi! Bấm [E] lấy sang Trạm 3."), new Color(0.95f, 0.78f, 0.30f));
                }
                return;
            }

            if (SlottedItem.IsWoodRuined)
            {
                SlottedItem.SetKnotAlertVisual(false, -1, false);
                if (lmbDown)
                {
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.NotifyToast("Phôi gỗ ĐÃ NỨT VỠ (mất nguyên liệu) — Bấm [E] lấy vứt Thùng Phế Liệu!", new Color(0.95f, 0.30f, 0.25f));
                }
                return;
            }

            if (lmbDown && player != null && !player.IsFocusMode)
                player.EnterFocusMode(this);

            // Adjust baseline pressure via Scroll, and temporary feathering via Shift / Ctrl
            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _basePressure = Mathf.Clamp(_basePressure + scrollSteps * 0.06f, 0.18f, 1.00f);
                _pressure = _basePressure;
                PencilRoomAudio.Instance?.PlayScrollTick(0.70f + _basePressure * 0.60f);
            }
            bool shiftHeld = player != null && player.ShiftHeld;
            bool ctrlHeld = player != null && player.CtrlHeld;
            float targetP = _basePressure;
            if (shiftHeld) targetP = Mathf.Clamp(targetP + 0.24f, 0.18f, 1.00f);
            if (ctrlHeld) targetP = Mathf.Clamp(targetP - 0.28f, 0.14f, 0.90f);
            _pressure = Mathf.MoveTowards(_pressure, targetP, dt * 3.6f);

            // [A]/[D] Rotates cedar block gently in the vise to align wood grain with the guide
            if (Mathf.Abs(rotateAxis) > 0.1f)
            {
                float rotSpeed = _viseClamped ? 12f : 22f;
                SlottedItem.WoodGrainAngleDeg = Mathf.Clamp(SlottedItem.WoodGrainAngleDeg + rotateAxis * rotSpeed * dt, -18f, 18f);
                SlottedItem.RefreshVisuals();
            }

            if (rDown)
            {
                SlottedItem.VisualRollAngleDeg = (SlottedItem.VisualRollAngleDeg + 180f) % 360f;
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayWoodBump(0.35f);
            }
            else if (rmbHeld)
            {
                SlottedItem.VisualRollAngleDeg = (SlottedItem.VisualRollAngleDeg + md.x * 0.35f) % 360f;
                SlottedItem.RefreshVisuals();
            }

            // Compute carved segment count from real 20 physical segments
            int deepCount = 0;
            float depthSum = 0f;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
            {
                depthSum += Mathf.Min(1f, SlottedItem.SegDepth[i]);
                if (SlottedItem.SegDepth[i] >= 0.80f) deepCount++;
            }
            _workProgress = depthSum / PencilItem.CarveSegCount;

            // Evaluate closest uncleared knot, weak spot & warning ring
            float segLen = 0.298f / PencilItem.CarveSegCount;
            int hoverSeg = Mathf.Clamp(Mathf.FloorToInt((_knifePosX + 0.149f) / segLen), 0, PencilItem.CarveSegCount - 1);
            int nearKnotSeg = -1;
            int minDistKnot = 99;
            if (!SlottedItem.Knot1Cleared)
            {
                int d1 = Mathf.Abs(hoverSeg - SlottedItem.KnotSeg);
                if (d1 <= 2) { minDistKnot = d1; nearKnotSeg = SlottedItem.KnotSeg; }
            }
            if (SlottedItem.KnotSeg2 >= 0 && !SlottedItem.Knot2Cleared)
            {
                int d2 = Mathf.Abs(hoverSeg - SlottedItem.KnotSeg2);
                if (d2 <= 2 && d2 < minDistKnot) { minDistKnot = d2; nearKnotSeg = SlottedItem.KnotSeg2; }
            }
            bool nearKnotZone = nearKnotSeg >= 0;
            bool hittingKnot = nearKnotZone && minDistKnot <= 1;
            bool nearWeakSpot = SlottedItem.WeakSeg >= 0 && Mathf.Abs(hoverSeg - SlottedItem.WeakSeg) <= 1;
            bool sharp = gm.Profile.HasSharpKnife;
            float knotDangerP = sharp ? 0.78f : (gm.Profile.Day <= 2 ? 0.72f : 0.68f);

            SlottedItem.SetKnotAlertVisual(nearKnotZone, nearKnotSeg, nearKnotZone && _pressure > knotDangerP);
            if (nearKnotZone && _warnedKnotSeg != nearKnotSeg && Time.unscaledTime - _lastKnotTickTime > 0.45f)
            {
                _warnedKnotSeg = nearKnotSeg;
                _lastKnotTickTime = Time.unscaledTime;
                PencilRoomAudio.Instance?.PlayKnotTick();
                SetWarning("SẮP TỚI MẮT GỖ — HẠ ÁP LỰC [Ctrl / Scroll↓] ĐỂ TRÁNH KẸT & NỨT!", 1.3f);
            }
            else if (!nearKnotZone)
            {
                _warnedKnotSeg = -1;
            }

            if (spaceDown)
            {
                PencilRoomAudio.Instance?.PlayBladeWithdraw();
                _bladeStuck = false;
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                    AnimatedLeverOrHead.localPosition = new Vector3(_baseToolLocalPos.x + _knifePosX, _baseToolLocalPos.y - _knifePosZ, _baseToolLocalPos.z - 0.024f);

                if (deepCount >= 14 || SlottedItem.CarveMatch01 >= 0.72f)
                {
                    CompleteViseGroove(gm, shallowFinish: deepCount < 18 && SlottedItem.CarveMatch01 < 0.86f);
                    player?.ExitFocusMode();
                }
                else
                {
                    gm.NotifyToast($"Đã rút dao ('Shhk!'). Khớp mẫu {Mathf.RoundToInt(SlottedItem.CarveMatch01 * 100)}% ({deepCount}/20 đoạn) — gọt thêm chút nữa!", new Color(0.95f, 0.70f, 0.28f));
                }
                return;
            }

            float angleSens = gm.Profile.HasAutoClamp ? 0.055f : 0.070f;
            float toolPitchBias = _chiselProfile == ChiselProfile.FlatWide ? -7f : (_chiselProfile == ChiselProfile.DetailPoint ? 8f : 0f);

            // Wood Turning 3D Direct Pointer Tracking (hover moves freely over the face X/Y to line up with the blueprint!)
            if (!lmbHeld)
            {
                _bladeStuck = false;
                _activelyCuttingWood = false;
                _bladeSpeed = Mathf.MoveTowards(_bladeSpeed, 0f, dt * 4f);
                _bladeVibration = Mathf.MoveTowards(_bladeVibration, 0f, dt * 6f);
                _knotOverload = Mathf.MoveTowards(_knotOverload, 0f, dt * 1.4f);
                _weakOverload = Mathf.MoveTowards(_weakOverload, 0f, dt * 1.4f);

                if (player != null && player.IsFocusMode)
                {
                    float pushHover = md.x * 0.00145f;
                    _knifePosX = Mathf.Clamp(_knifePosX + pushHover, -0.146f, 0.146f);
                    _knifePosZ = Mathf.Clamp(_knifePosZ - md.y * 0.00072f, -0.020f, 0.020f);
                    float nextAngle = _bladeAngleDeg + player.MoveForwardAxis * 16f * dt;
                    if (Mathf.Abs(player.MoveForwardAxis) < 0.1f)
                        nextAngle = Mathf.MoveTowards(nextAngle, 0f, dt * 3.5f);
                    _bladeAngleDeg = Mathf.Clamp(nextAngle, -15f, 15f);
                }
                else if (SlotAnchor != null && hitWorldPoint.sqrMagnitude > 0.01f)
                {
                    Vector3 loc = SlotAnchor.InverseTransformPoint(hitWorldPoint);
                    _knifePosX = Mathf.Clamp(loc.x, -0.145f, 0.145f);
                    _knifePosZ = Mathf.Clamp(loc.z, -0.020f, 0.020f);
                }

                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    Vector3 hoverPos = new Vector3(_baseToolLocalPos.x + _knifePosX, _baseToolLocalPos.y - _knifePosZ, _baseToolLocalPos.z - 0.012f);
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, hoverPos, dt * 18f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(
                        AnimatedLeverOrHead.localRotation,
                        _baseToolLocalRot * Quaternion.Euler(_bladeAngleDeg * 0.6f, -_bladeAngleDeg * 0.5f, toolPitchBias),
                        dt * 14f);
                }
                return;
            }

            // Cannot carve cleanly if the steel vise jaw hasn't been clamped!
            if (!_viseClamped)
            {
                SlottedItem.LiveViseYawOffset = 3.2f + Mathf.Sin(Time.time * 42f) * 2.5f;
                SlottedItem.RefreshVisuals();
                if (lmbDown)
                {
                    PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                    gm.Player?.AddCameraImpulse(0.005f);
                    gm.NotifyToast("Khối gỗ bị trượt vì chưa siết kẹp! Bấm [F] khóa chặt hàm Ê-tô trước!", new Color(0.96f, 0.50f, 0.25f));
                }
                return;
            }

            // Physical Chisel Control while holding LMB:
            // - Mouse X + [W]/[S] slide blade horizontally along the clamped cedar block
            // - Mouse Y gently steers blade angle (-15..+15 deg), cross-grain pulls blade off course
            float crossGrain01 = Mathf.Clamp01(Mathf.Abs(SlottedItem.WoodGrainAngleDeg) / 14f);
            float grainPullDeg = crossGrain01 > 0.22f
                ? Mathf.Sign(SlottedItem.WoodGrainAngleDeg) * crossGrain01 * 3.2f * dt
                : 0f;
            float nextCarveAngle = _bladeAngleDeg + (player != null ? player.MoveForwardAxis * 16f * dt : 0f) + grainPullDeg;
            if ((player == null || Mathf.Abs(player.MoveForwardAxis) < 0.1f) && crossGrain01 <= 0.22f)
                nextCarveAngle = Mathf.MoveTowards(nextCarveAngle, 0f, dt * 3.5f);
            _bladeAngleDeg = Mathf.Clamp(nextCarveAngle, -15f, 15f);

            float dayDiff01 = Mathf.Clamp01((gm.Profile.Day - 1) / 6f);
            float angleSafeDeg = (gm.Profile.Day <= 1 || gm.Profile.AssistMode) ? 8.5f : Mathf.Lerp(6.5f, 4.2f, dayDiff01);
            float angleSlipDeg = (gm.Profile.Day <= 1 || gm.Profile.AssistMode) ? 14.5f : Mathf.Lerp(13.8f, 10.8f, dayDiff01);

            bool generalOverPressure = _pressure > (sharp ? 0.91f : (gm.Profile.Day <= 2 ? 0.87f : 0.83f));
            bool knotOverPressure = hittingKnot && _pressure > knotDangerP;
            bool overPressure = knotOverPressure || generalOverPressure;
            bool underPressure = _pressure < 0.38f;

            // Blade literally snags inside dense knot when pushed with excess pressure (DetailPoint [3] glides safest!)
            _bladeStuck = knotOverPressure && _chiselProfile != ChiselProfile.DetailPoint;
            float knotResist = _bladeStuck ? 0.15f : (hittingKnot ? (_chiselProfile == ChiselProfile.DetailPoint ? 0.82f : 0.50f) : 1.0f);
            float dampResist = SlottedItem.WoodMoisture > 0.60f
                ? Mathf.Lerp(0.88f, 0.58f, Mathf.InverseLerp(0.60f, 0.90f, SlottedItem.WoodMoisture))
                : 1.0f;
            float hardFactor = 1.0f / Mathf.Clamp(SlottedItem.WoodHardness, 0.78f, 1.42f);

            float pushInputX = md.x * (player != null && player.IsFocusMode ? 0.00145f : 0.00095f);
            float prevKnifeX = _knifePosX;
            _knifePosX = Mathf.Clamp(_knifePosX + pushInputX * knotResist, -0.146f, 0.146f);
            float stepDist = Mathf.Abs(_knifePosX - prevKnifeX);

            if (player != null && player.IsFocusMode)
                _knifePosZ = Mathf.Clamp(_knifePosZ - md.y * 0.00072f, -0.020f, 0.020f);
            float stepDistZ = Mathf.Abs(md.y) * 0.00072f;
            float moveDist = Mathf.Sqrt(stepDist * stepDist + stepDistZ * stepDistZ);

            _bladeSpeed = Mathf.Lerp(_bladeSpeed, moveDist / Mathf.Max(0.001f, dt), dt * 12f);
            if (Mathf.Abs(pushInputX) > 0.0002f) _knifeDir = Mathf.Sign(pushInputX);

            // Blade angle & cross-grain pull gently nudge lateral Z drift
            float autoStab = gm.Profile.HasAutoClamp ? 0.55f : (gm.Profile.AssistMode ? 0.72f : 1.0f);
            float angleDrift = Mathf.Abs(_bladeAngleDeg) > angleSafeDeg
                ? Mathf.Sin(_bladeAngleDeg * Mathf.Deg2Rad) * (_bladeSpeed * 0.14f + 0.004f) * dt * autoStab
                : 0f;
            float grainSidePull = crossGrain01 > 0.30f ? Mathf.Sign(SlottedItem.WoodGrainAngleDeg) * crossGrain01 * _bladeSpeed * 0.030f * dt : 0f;
            _knifePosZ = Mathf.Clamp(_knifePosZ + angleDrift + grainSidePull, -0.020f, 0.020f);

            bool angleSlip = Mathf.Abs(_bladeAngleDeg) >= angleSlipDeg;
            bool dampTooFast = SlottedItem.WoodMoisture > 0.62f && _bladeSpeed > 0.24f;

            _bladeVibration = (_bladeStuck ? 0.92f : (hittingKnot ? 0.55f : 0.08f))
                + (overPressure ? 0.25f : 0f)
                + (angleSlip ? 0.40f : 0f)
                + crossGrain01 * 0.18f;

            // Update horizontal carving knife & gloved hand plunge depth on the front face
            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                float currentDepth = Mathf.Min(1f, SlottedItem.SegDepth[hoverSeg]);
                float plungeZ = _baseToolLocalPos.z + currentDepth * 0.005f + _pressure * 0.005f;
                float vibAmp = _bladeVibration * 0.0020f;
                float vibY = Mathf.Sin(Time.time * 68f) * vibAmp;
                float vibZ = Mathf.Cos(Time.time * 54f) * vibAmp * 0.35f;
                AnimatedLeverOrHead.localPosition = new Vector3(_baseToolLocalPos.x + _knifePosX, _baseToolLocalPos.y - _knifePosZ + vibY, plungeZ + vibZ);
                AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(_bladeAngleDeg * 0.6f, -_bladeAngleDeg * 0.5f, toolPitchBias + _knifeDir * 4f);
            }

            if (_slipWarnCooldown > 0f) _slipWarnCooldown -= dt;
            if (angleSlip && moveDist > 0.0005f)
            {
                _deviationCount++;
                _knifePosZ = Mathf.Clamp(_knifePosZ + Mathf.Sign(_bladeAngleDeg) * 0.0025f, -0.020f, 0.020f);
                if (_slipWarnCooldown <= 0f)
                {
                    _slipWarnCooldown = 0.55f;
                    PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                    gm.Player?.AddCameraImpulse(0.005f);
                    SetWarning($"LỆCH GÓC {_bladeAngleDeg:+0;-0}° — DAO BỊ TRƯỢT RÃNH!", 0.9f);
                }
            }
            else if (_bladeStuck)
            {
                SetWarning("DAO BỊ KẸT Ở MẮT GỖ — ĐỔI MŨI NHỌN [3] HOẶC HẠ LỰC [Scroll↓]!", 0.8f);
            }
            else if (dampTooFast && moveDist > 0.0005f)
            {
                SetWarning("GỖ ẨM DÍNH — KÉO CHẬM LẠI ĐỂ TRÁNH TƯỚC THỚ!", 0.8f);
            }

            // Require actual blade motion to cut (holding LMB stationary does NOT fill progress!)
            if (moveDist < 0.00018f && !_bladeStuck) return;

            // Cut formula tuned cleanly for Wood Turning 3D tactile strokes
            float pressureFactor = underPressure
                ? Mathf.Lerp(0.25f, 0.55f, _pressure / 0.38f)
                : Mathf.Lerp(0.85f, 1.42f, Mathf.InverseLerp(0.38f, 0.90f, _pressure));
            float grainFactor = Mathf.Lerp(1.02f, 0.62f, crossGrain01);
            float baseCut = Mathf.Clamp(moveDist / 0.052f, 0.010f, 0.50f);
            float carveAmount = baseCut * pressureFactor * (hittingKnot ? 0.55f : 1f) * dampResist * hardFactor * grainFactor;
            if (angleSlip) carveAmount *= 0.35f;
            if (_bladeStuck) carveAmount *= 0.25f;

            int minS = Mathf.Max(0, hoverSeg - 1);
            int maxS = Mathf.Min(PencilItem.CarveSegCount - 1, hoverSeg + 1);
            bool meshDirty = false;

            float toolStrainMult = _chiselProfile == ChiselProfile.DetailPoint ? 0.45f : (_chiselProfile == ChiselProfile.FlatWide ? 1.35f : 1.0f);

            // 100% Deterministic strain accumulators
            if (_bladeStuck)
                _knotOverload += dt * 4.0f * toolStrainMult + carveAmount * 2.2f * toolStrainMult;
            else
                _knotOverload = Mathf.MoveTowards(_knotOverload, 0f, dt * 1.4f);

            if (nearWeakSpot && (_pressure > 0.78f || crossGrain01 > 0.55f))
                _weakOverload += dt * 2.6f * toolStrainMult + moveDist * 5f * toolStrainMult;
            else
                _weakOverload = Mathf.MoveTowards(_weakOverload, 0f, dt * 1.2f);

            if (dampTooFast)
                _dampTearAccum += dt * 2.5f;
            else
                _dampTearAccum = Mathf.MoveTowards(_dampTearAccum, 0f, dt * 1.5f);

            void ApplyDeterministicSplinter(int segIdx, string reasonStamp)
            {
                if (SlottedItem.SegSplintered[segIdx]) return;
                SlottedItem.SegSplintered[segIdx] = true;
                SlottedItem.Quality.WoodCracked = true;
                SlottedItem.Quality.Intactness = Mathf.Max(2, SlottedItem.Quality.Intactness - 2);
                float spX = -0.149f + (segIdx + 0.5f) * segLen;
                SlottedItem.ApplyCarveBrush(spX, SlottedItem.SegOffsetZ[segIdx], 0.02f, true);
                meshDirty = true;
                PencilRoomAudio.Instance?.PlayCrackError();
                gm.Player?.AddCameraImpulse(0.012f);

                int totalSp = 0;
                for (int k = 0; k < PencilItem.CarveSegCount; k++)
                    if (SlottedItem.SegSplintered[k]) totalSp++;
                if (totalSp >= 3)
                {
                    SlottedItem.IsWoodRuined = true;
                    gm.TriggerImpactStamp("PHÔI NỨT VỠ — MẤT NGUYÊN LIỆU!", new Color(0.95f, 0.22f, 0.18f), false, true);
                    gm.NotifyToast("Gỗ nứt vỡ quá nặng! Bấm [E] lấy phôi hỏng vứt vào Thùng Phế Liệu.", new Color(0.95f, 0.28f, 0.22f));
                }
                else
                {
                    gm.TriggerImpactStamp(reasonStamp, new Color(0.90f, 0.24f, 0.18f), false, true);
                }
            }

            if (_knotOverload >= 0.34f && !SlottedItem.SegSplintered[hoverSeg])
            {
                _knotOverload = 0f;
                ApplyDeterministicSplinter(hoverSeg, "NỨT TẠI MẮT GỖ!");
            }
            if (_weakOverload >= 0.26f && !SlottedItem.SegSplintered[hoverSeg])
            {
                _weakOverload = 0f;
                ApplyDeterministicSplinter(hoverSeg, "NỨT TẠI ĐIỂM YẾU THỚ GỖ!");
            }
            if (_dampTearAccum >= 0.26f && !SlottedItem.SegSplintered[hoverSeg])
            {
                _dampTearAccum = 0f;
                ApplyDeterministicSplinter(hoverSeg, "GỖ ẨM TƯỚC THỚ!");
            }

            if (SlottedItem.ApplyCarveBrush(_knifePosX, _knifePosZ, carveAmount, SlottedItem.SegSplintered[hoverSeg], _chiselProfile))
            {
                _curlAccum = Mathf.Min(0.30f, _curlAccum + carveAmount * 1.35f);
                _activelyCuttingWood = true;
                meshDirty = true;
            }
            for (int s = minS; s <= maxS; s++)
            {
                // Deterministic over-depth split when carving past safe groove floor (> 1.12f)
                if (SlottedItem.SegDepth[s] > 1.12f && !SlottedItem.SegSplintered[s])
                    ApplyDeterministicSplinter(s, "CẮT QUÁ SÂU — NỨT ĐÁY GỖ!");
            }

            // Reward clean low-pressure passing across knots!
            if (nearKnotZone && _pressure <= knotDangerP && SlottedItem.SegDepth[nearKnotSeg] >= 0.72f && !SlottedItem.SegSplintered[nearKnotSeg])
            {
                if (nearKnotSeg == SlottedItem.KnotSeg && !SlottedItem.Knot1Cleared)
                {
                    SlottedItem.Knot1Cleared = true;
                    gm.Profile.Credits += 10;
                    PencilRoomAudio.Instance?.PlayKnotPop();
                    gm.TriggerImpactStamp("QUA MẮT GỖ ÊM! +10 Cr", new Color(0.32f, 0.92f, 0.56f), true);
                    gm.NotifyToast("Xử lý mắt gỗ chuẩn xác ('Pop!') +10 Cr!", new Color(0.32f, 0.92f, 0.56f));
                }
                else if (nearKnotSeg == SlottedItem.KnotSeg2 && !SlottedItem.Knot2Cleared)
                {
                    SlottedItem.Knot2Cleared = true;
                    gm.Profile.Credits += 10;
                    PencilRoomAudio.Instance?.PlayKnotPop();
                    gm.TriggerImpactStamp("QUA MẮT GỖ #2! +10 Cr", new Color(0.32f, 0.92f, 0.56f), true);
                    gm.NotifyToast("Vượt mắt gỗ thứ 2 mượt mà ('Pop!') +10 Cr!", new Color(0.32f, 0.92f, 0.56f));
                }
            }

            if (meshDirty)
            {
                SlottedItem.RebuildCarvedMesh();
                PencilRoomAudio.Instance?.PlayKnifeCarve(_pressure, SlottedItem.WoodMoisture, crossGrain01);
                int particleCount = crossGrain01 > 0.45f ? 3 : 2;
                Color chipCol = SlottedItem.WoodMoisture > 0.62f ? new Color(0.65f, 0.48f, 0.28f) : new Color(0.86f, 0.68f, 0.42f);
                EmitColoredParticles(chipCol, particleCount);
                gm.Player?.AddCameraImpulse(_bladeStuck ? 0.005f : 0.0025f);

                if (_curlAccum >= 0.24f)
                {
                    _curlAccum = 0f;
                    SpawnWoodCurlNearKnife();
                }
            }

            if (SlottedItem.IsWoodRuined) return;

            // Recompute deep segments -> complete cleanly once 19/20 segments reach target depth (or on Space)!
            deepCount = 0;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
                if (SlottedItem.SegDepth[i] >= 0.80f) deepCount++;
            _groovePassesDone = Mathf.Clamp(Mathf.FloorToInt((deepCount / 20f) * 3f), 0, 3);

            if (deepCount >= PencilItem.CarveSegCount - 1 || (SlottedItem.CarveMatch01 >= 0.90f && deepCount >= PencilItem.CarveSegCount - 2))
            {
                CompleteViseGroove(gm, shallowFinish: false);
                player?.ExitFocusMode();
            }
        }

        private void SpawnWoodCurlNearKnife()
        {
            if (WoodCurlPrefab == null || SlotAnchor == null) return;
            var go = Instantiate(WoodCurlPrefab, transform, false);
            float xOff = _capturedToolOrigin ? _baseToolLocalPos.x : 0.045f;
            go.transform.localPosition = new Vector3(
                Mathf.Clamp(xOff + _knifePosX + Random.Range(-0.04f, 0.04f), -0.35f, 0.35f),
                0.022f,
                Random.Range(-0.12f, 0.08f));
            go.transform.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-10f, 10f));
            go.transform.localScale = Vector3.one * Random.Range(0.9f, 1.35f);
            _curlPool.Enqueue(go);
            while (_curlPool.Count > 18)
            {
                var old = _curlPool.Dequeue();
                if (old != null) Destroy(old);
            }
        }

        private void CompleteViseGroove(PencilRoomGameManager gm, bool shallowFinish)
        {
            SlottedItem.SetKnotAlertVisual(false, -1, false);
            if (SlottedItem.IsWoodRuined)
            {
                gm.NotifyToast("Phôi gỗ ĐÃ NỨT VỠ — không thể hoàn tất! Lấy ra vứt Thùng Phế Liệu [E].", new Color(0.95f, 0.30f, 0.25f));
                return;
            }
            _workProgress = 1f;
            float absOff = 0f;
            int carvedCount = 0;
            int splinters = 0;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
            {
                if (SlottedItem.SegDepth[i] >= 0.80f) carvedCount++;
                absOff += Mathf.Abs(SlottedItem.SegOffsetZ[i]);
                if (SlottedItem.SegSplintered[i]) splinters++;
            }
            float avgOff = absOff / PencilItem.CarveSegCount;
            int grainPenalty = Mathf.Abs(SlottedItem.WoodGrainAngleDeg) > 6.5f ? 2 : 0;
            int matchBonus = Mathf.RoundToInt(SlottedItem.CarveMatch01 * 5f) - Mathf.RoundToInt(SlottedItem.OverCarve01 * 4f);
            int straightPts = Mathf.Clamp(20 - Mathf.RoundToInt(avgOff * 850f) - splinters * 2 - grainPenalty - (shallowFinish ? 2 : 0) + Mathf.Clamp(matchBonus - 3, -3, 2), 6, 20);
            int alignPts = Mathf.Clamp(20 - (PencilItem.CarveSegCount - carvedCount) - splinters * 2 - Mathf.RoundToInt(SlottedItem.OverCarve01 * 4f), 6, 20);

            bool cracked = SlottedItem.Quality.WoodCracked || splinters > 0;
            SlottedItem.Quality.Straightness = straightPts;
            SlottedItem.Quality.CoreAlignment = cracked ? Mathf.Min(14, alignPts) : alignPts;
            SlottedItem.Stage = PencilStage.Grooved;
            SlottedItem.LiveGrooveProgress = 1f;
            SlottedItem.WoodGrainAngleDeg = 0f;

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

            if (!cracked && (straightPts >= 18 || SlottedItem.CarveMatch01 >= 0.85f))
            {
                gm.Profile.Credits += 15;
                gm.TriggerImpactStamp($"RÃNH HOÀN HẢO (Khớp {Mathf.RoundToInt(SlottedItem.CarveMatch01 * 100f)}%)! +15 Cr", new Color(0.30f, 0.90f, 0.55f), true);
            }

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
                gm.NotifyToast($"Gọt rãnh xong (Khớp mẫu {Mathf.RoundToInt(SlottedItem.CarveMatch01 * 100f)}%, {straightPts}/20)! Bấm [F] mở Ê-tô -> [E] lấy lắp chì.", new Color(0.32f, 0.90f, 0.55f));
            }
        }

        private static float GetTargetRatioForGrade(GraphiteGrade g) => g switch
        {
            GraphiteGrade.B2 => 0.71f,
            GraphiteGrade.B4 => 0.81f,
            _ => 0.60f
        };

        private static GraphiteGrade ClassifyGradeFromRatio(float ratio)
        {
            if (ratio <= 0.655f) return GraphiteGrade.HB;
            if (ratio <= 0.760f) return GraphiteGrade.B2;
            return GraphiteGrade.B4;
        }

        private void StepKneadAndMix(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, bool spaceDown, float dt)
        {
            if (SlottedItem.PartKind != RawPartKind.PowderPouch) return;

            SlottedItem.IsKneadingInBowl = true;

            // [A/D]: adjust Charcoal Graphite vs Kaolin Clay powder mix ratio
            if (Mathf.Abs(rotateAxis) > 0.05f)
            {
                _mixGraphiteRatio = Mathf.Clamp(_mixGraphiteRatio + rotateAxis * 0.16f * dt, 0.40f, 0.90f);
                SlottedItem.GraphiteRatio = _mixGraphiteRatio;
            }

            // [Scroll] or [Shift/Ctrl]: add / blot water moisture (ideal 45%..68%)
            float wetDelta = 0f;
            if (Mathf.Abs(scrollSteps) > 0.1f) wetDelta += scrollSteps * 0.045f;
            if (player != null && player.ShiftHeld) wetDelta += 0.22f * dt;
            if (player != null && player.CtrlHeld) wetDelta -= 0.22f * dt;
            if (Mathf.Abs(wetDelta) > 0.0005f)
            {
                _mixMoisture = Mathf.Clamp(_mixMoisture + wetDelta, 0.10f, 0.95f);
                SlottedItem.MixMoisture = _mixMoisture;
                if (Mathf.Abs(scrollSteps) > 0.1f)
                    PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _mixMoisture * 0.55f);
            }

            if (_mixMoisture < 0.35f)
                SetWarning("BỘT QUÁ KHÔ — Cuộn [Scroll↑ / Shift] thêm nước để nhào mịn!", 0.4f);
            else if (_mixMoisture > 0.78f)
                SetWarning("BỘT QUÁ NHÃO — Cuộn [Scroll↓ / Ctrl] bớt ẩm kẻo cong khi nung!", 0.4f);

            // Finish kneading -> extrude/roll into UnfiredLeadRod when Homogeneity >= 85%
            if (spaceDown)
            {
                if (_kneadHomogeneity < 0.85f)
                {
                    gm.NotifyToast($"Bột mới nhào {Mathf.RoundToInt(_kneadHomogeneity * 100)}% — giữ [LMB] + Xoay chuột nhào tới >= 85%!", new Color(0.95f, 0.65f, 0.28f));
                    return;
                }
                CompleteKneadIntoUnfiredRod(gm, player);
                return;
            }

            // Physical kneading requires actual mouse swirl/drag while holding LMB
            if (lmbHeld)
            {
                float motion = md.magnitude + (player != null ? Mathf.Abs(player.MoveForwardAxis) * 8f : 0f);
                _pestlePlunge = Mathf.Lerp(_pestlePlunge, motion > 0.4f ? 1f : 0.45f, dt * 14f);
                if (motion > 0.35f)
                {
                    _pestleAngle += (Mathf.Abs(md.x) + Mathf.Abs(md.y) + 1.5f) * 0.11f;
                    float wetEff = (_mixMoisture >= 0.42f && _mixMoisture <= 0.72f)
                        ? 1.0f
                        : (_mixMoisture < 0.35f ? 0.38f : 0.72f);
                    float gain = Mathf.Clamp(motion * 0.0055f, 0.004f, 0.042f) * wetEff;
                    _kneadHomogeneity = Mathf.Clamp01(_kneadHomogeneity + gain);
                    SlottedItem.MixHomogeneity = _kneadHomogeneity;
                    SlottedItem.LiveKneadSquish = 0.55f + Mathf.Sin(_pestleAngle * 2f) * 0.45f;
                    SlottedItem.RefreshVisuals();

                    PencilRoomAudio.Instance?.PlayMixSquish(_mixMoisture);
                    EmitColoredParticles(_mixMoisture < 0.45f ? new Color(0.22f, 0.23f, 0.25f) : new Color(0.45f, 0.44f, 0.42f), 2);
                    if (gm.Player != null && Random.value < 0.25f) gm.Player.AddCameraImpulse(0.002f);

                    if (_kneadHomogeneity >= 1f)
                        SetWarning("BỘT ĐÃ NHUYỄN DẺO 100%! Bấm [Space] nặn thành Thanh Chì Sống!", 1.0f);
                }
                else
                {
                    SlottedItem.LiveKneadSquish = Mathf.MoveTowards(SlottedItem.LiveKneadSquish, 0.2f, dt * 2f);
                    SlottedItem.RefreshVisuals();
                    if (lmbDown)
                        SetWarning("Hãy xoay/kéo chuột qua lại để chày nhào trộn đều bột!", 1.2f);
                }
            }
            else
            {
                _pestlePlunge = Mathf.MoveTowards(_pestlePlunge, 0f, dt * 8f);
                SlottedItem.LiveKneadSquish = Mathf.MoveTowards(SlottedItem.LiveKneadSquish, 0.1f, dt * 4f);
                SlottedItem.RefreshVisuals();
            }
        }

        private void CompleteKneadIntoUnfiredRod(PencilRoomGameManager gm, PlayerController player)
        {
            var finalGrade = ClassifyGradeFromRatio(_mixGraphiteRatio);
            float targetR = GetTargetRatioForGrade(finalGrade);
            float ratioErr = Mathf.Abs(_mixGraphiteRatio - targetR);
            bool calib = gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode;
            float wMin = calib ? 0.38f : 0.42f;
            float wMax = calib ? 0.76f : 0.72f;
            float rTol = calib ? 0.085f : 0.06f;
            bool goodWet = _mixMoisture >= wMin && _mixMoisture <= wMax;
            bool crackedDry = _mixMoisture < 0.30f;

            SlottedItem.IsKneadingInBowl = false;
            SlottedItem.PartKind = RawPartKind.UnfiredLeadRod;
            SlottedItem.Grade = finalGrade;
            SlottedItem.GraphiteRatio = _mixGraphiteRatio;
            SlottedItem.MixMoisture = _mixMoisture;
            SlottedItem.MixHomogeneity = _kneadHomogeneity;
            SlottedItem.LeadBurnedOrCracked = crackedDry;
            SlottedItem.CutLengthRatio = (goodWet && _kneadHomogeneity >= 0.90f && ratioErr <= rTol) ? 0.80f : 0.72f;
            SlottedItem.RefreshVisuals();

            PencilRoomAudio.Instance?.PlayConfirmSpace();
            gm.Player?.AddCameraImpulse(0.010f);
            player?.ExitFocusMode();
            gm.TriggerImpactStamp($"NẶN CHÌ SỐNG ({finalGrade})!", new Color(0.32f, 0.88f, 0.94f), true);
            gm.NotifyToast($"Đã nặn Thanh Chì Sống ({finalGrade})! Bấm [E] lấy bỏ vào [LÒ NUNG CHÌ] bên trái để nung chín!", new Color(0.32f, 0.92f, 0.62f));
        }

        private void StepLeadKiln(
            PencilRoomGameManager gm, PlayerController player, float scrollSteps,
            bool lmbHeld, bool lmbDown, bool spaceDown, float dt)
        {
            if (SlottedItem.PartKind != RawPartKind.UnfiredLeadRod) return;

            // Scroll / W-S / LMB controls burner heat power
            float pwrDelta = 0f;
            if (Mathf.Abs(scrollSteps) > 0.1f) pwrDelta += scrollSteps * 0.09f;
            if (player != null) pwrDelta += player.MoveForwardAxis * 0.55f * dt;
            if (lmbHeld) pwrDelta += 0.48f * dt;
            if (Mathf.Abs(pwrDelta) > 0.001f)
            {
                _kilnPower = Mathf.Clamp(_kilnPower + pwrDelta, 0.05f, 1.0f);
                if (Mathf.Abs(scrollSteps) > 0.1f)
                    PencilRoomAudio.Instance?.PlayScrollTick(0.70f + _kilnPower * 0.65f);
            }
            else if (_kilnDoorClosed)
            {
                // Natural cooling bias when valve released so player pulses LMB or trims Scroll
                _kilnPower = Mathf.MoveTowards(_kilnPower, 0.25f, dt * 0.14f);
            }

            if (!_kilnDoorClosed)
            {
                // Door open cools down fast
                _kilnTempC = Mathf.MoveTowards(_kilnTempC, 220f, dt * 210f);
                if (lmbDown)
                    gm.NotifyToast("Cửa lò đang mở! Bấm [F] ĐÓNG CỬA LÒ trước khi đốt nhiệt!", new Color(0.96f, 0.68f, 0.28f));
                return;
            }

            // Closed chamber thermal simulation (220°C -> 1200°C)
            float targetTemp = Mathf.Lerp(240f, 1200f, _kilnPower);
            float rate = targetTemp > _kilnTempC ? 245f : 165f;
            _kilnTempC = Mathf.MoveTowards(_kilnTempC, targetTemp, dt * rate);

            float heat01 = Mathf.InverseLerp(220f, 1150f, _kilnTempC);
            if (_kilnTempC > 480f)
                PencilRoomAudio.Instance?.PlayKilnCrackle(heat01);

            bool calib = gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode;
            float kSweetLo = calib ? 790f : 820f;
            float kSweetHi = calib ? 1010f : 980f;
            float kOverHeatC = calib ? 1065f : 1040f;

            if (_kilnTempC >= 760f && _kilnTempC <= kOverHeatC)
            {
                float sweetMult = (_kilnTempC >= kSweetLo && _kilnTempC <= kSweetHi) ? 1.0f : 0.65f;
                _kilnBakeProgress = Mathf.Clamp01(_kilnBakeProgress + dt * 0.24f * sweetMult);
                _kilnOverheat = Mathf.MoveTowards(_kilnOverheat, 0f, dt * 0.35f);
                if (_kilnBakeProgress >= 1f && !_kilnDoneBellPlayed)
                {
                    _kilnDoneBellPlayed = true;
                    PencilRoomAudio.Instance?.PlayInspectBell(true);
                    gm.TriggerImpactStamp("NUNG CHÍN! BẤM [SPACE]!", new Color(0.32f, 0.94f, 0.56f), true);
                    gm.NotifyToast("LÕI CHÌ ĐÃ CHÍN ĐỀU 100%! Bấm [Space] tắt lò & mở cửa lấy ngay kẻo cháy!", new Color(0.32f, 0.94f, 0.58f));
                }
            }
            else if (_kilnTempC > kOverHeatC)
            {
                _kilnOverheat += dt * (calib ? 0.36f : 0.52f);
                SetWarning($"QUÁ NHIỆT (>{Mathf.RoundToInt(kOverHeatC)}°C)! THẢ CHUỘT / CUỘN XUỐNG HẠ LỬA KẺO CHÁY CONG!", 0.4f);
                if (_kilnOverheat >= 1.0f && !SlottedItem.LeadBurnedOrCracked)
                {
                    SlottedItem.LeadBurnedOrCracked = true;
                    SlottedItem.CutLengthRatio = 0.62f;
                    SlottedItem.RefreshVisuals();
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.Player?.AddCameraImpulse(0.014f);
                    EmitColoredParticles(new Color(0.15f, 0.14f, 0.14f), 10);
                    gm.TriggerImpactStamp("CHÁY NỨT RUỘT CHÌ!", new Color(0.96f, 0.24f, 0.20f), false, true);
                }
            }
            else
            {
                SetWarning("Nhiệt còn thấp (<780°C) — Giữ [LMB] hoặc cuộn [Scroll↑] tăng lửa tới 820–980°C!", 0.4f);
            }

            // Over-baking inside hot kiln after 100% also risks scorching
            if (_kilnBakeProgress >= 1f && _kilnTempC > 850f)
            {
                _kilnOverheat += dt * 0.22f;
                if (_kilnOverheat >= 1.2f && !SlottedItem.LeadBurnedOrCracked)
                {
                    SlottedItem.LeadBurnedOrCracked = true;
                    SlottedItem.CutLengthRatio = 0.64f;
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.NotifyToast("Để quên trong lò nóng quá lâu — ruột chì bị cong nứt!", new Color(0.95f, 0.35f, 0.22f));
                }
            }

            if (spaceDown)
            {
                if (_kilnBakeProgress < 0.85f)
                {
                    gm.NotifyToast($"Chì mới chín {Mathf.RoundToInt(_kilnBakeProgress * 100)}% — giữ nhiệt 820–980°C tới 100% rồi mới lấy!", new Color(0.95f, 0.72f, 0.28f));
                    return;
                }
                CompleteKilnBaking(gm, player);
            }
        }

        private void CompleteKilnBaking(PencilRoomGameManager gm, PlayerController player)
        {
            _kilnDoorClosed = false;
            _kilnPower = 0.10f;
            bool idealMix = SlottedItem.MixMoisture >= 0.40f && SlottedItem.MixMoisture <= 0.74f && SlottedItem.MixHomogeneity >= 0.85f;
            bool cleanFire = !SlottedItem.LeadBurnedOrCracked && _kilnBakeProgress >= 0.96f;

            SlottedItem.PartKind = RawPartKind.GraphiteRod;
            SlottedItem.CutLengthRatio = (idealMix && cleanFire) ? 0.80f : (SlottedItem.LeadBurnedOrCracked ? 0.62f : 0.71f);
            SlottedItem.RefreshVisuals();

            PencilRoomAudio.Instance?.PlayGraphiteSnap();
            gm.Player?.AddCameraImpulse(0.012f);
            EmitColoredParticles(new Color(0.24f, 0.25f, 0.26f), 8);
            player?.ExitFocusMode();

            if (idealMix && cleanFire)
            {
                gm.TriggerImpactStamp("CHÌ CHÍN CHUẨN 100%!", new Color(0.32f, 0.94f, 0.58f), true);
                gm.NotifyToast($"Lõi {SlottedItem.Grade} chín bóng hoàn hảo! Bấm [E] lấy lắp thẳng vào rãnh gỗ Trạm 1!", new Color(0.32f, 0.94f, 0.58f));
            }
            else
            {
                gm.TriggerImpactStamp("RUỘT CHÌ HƠI CONG!", new Color(0.95f, 0.56f, 0.28f), false, true);
                gm.NotifyToast($"Đã lấy lõi {SlottedItem.Grade} (hơi giòn/cong do bột hoặc nhiệt lò). Bấm [E] lấy lắp vào Trạm 1.", new Color(0.95f, 0.60f, 0.28f));
            }
        }

        private void StepGlueAndPress(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbUp, bool spaceDown, float dt)
        {
            // Phase B: Physical Screw Press Cramping after top grooved cedar lid is placed!
            if (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)
            {
                float crankEffort = 0f;
                if (spaceDown) crankEffort += 0.42f;
                if (lmbHeld)
                {
                    float spin = Mathf.Abs(md.x) * 0.015f + Mathf.Abs(md.y) * 0.010f + Mathf.Abs(rotateAxis) * 1.15f * dt;
                    crankEffort += (spin > 0.002f ? Mathf.Min(spin, 1.85f * dt) : 0.42f * dt);
                }
                else if (Mathf.Abs(rotateAxis) > 0.05f)
                {
                    crankEffort += Mathf.Abs(rotateAxis) * 0.75f * dt;
                }
                _pressClampProgress = Mathf.Clamp01(_pressClampProgress + crankEffort);

                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    float dropY = Mathf.Lerp(0f, -0.068f, _pressClampProgress);
                    float pulse = (crankEffort > 0.001f) ? Mathf.Sin(Time.time * 28f) * 0.002f : 0f;
                    AnimatedLeverOrHead.localPosition = _baseToolLocalPos + new Vector3(0f, dropY + pulse, 0f);
                }

                if (_pressClampProgress >= 1f)
                {
                    _pressClampPending = false;
                    _pressClampProgress = 0f;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.020f);
                    EmitColoredParticles(new Color(0.92f, 0.90f, 0.82f), 6);
                    player?.ExitFocusMode();
                    gm.TriggerImpactStamp("ÉP KHÍT NẮP!", new Color(0.32f, 0.94f, 0.60f), true);
                    gm.NotifyToast("ĐÃ VẶN ÉP CHẶT 2 NỬA GỖ! Bấm [E] nhấc qua Trạm 4 (Gọt & Mài 6 mặt).", new Color(0.32f, 0.92f, 0.58f));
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

            // Mouse X + [W/S] physically moves the glue bottle nozzle left/right along the pencil groove!
            float nozDelta = md.x * 0.0011f + (player != null ? player.MoveForwardAxis * 0.22f * dt : 0f);
            float prevNozX = _glueNozzleX;
            _glueNozzleX = Mathf.Clamp(_glueNozzleX + nozDelta, -0.135f, 0.135f);
            float nozTravel = Mathf.Abs(_glueNozzleX - prevNozX);

            if ((lmbUp || spaceDown) && _glueLevel >= 0.22f)
            {
                FinalizeGlueStep(gm, player);
                return;
            }

            if (!lmbHeld) return;

            if (gm.Profile.GlueStock <= 0)
            {
                gm.NotifyToast("Hết keo! Mua thêm Keo trong [Tab]!", new Color(0.95f, 0.35f, 0.25f));
                return;
            }

            float flowRate = Mathf.Lerp(0.18f, 0.55f, _pressure);
            // Moving nozzle spreads glue cleanly; holding still in 1 spot pools glue without covering segments!
            if (nozTravel > 0.0005f)
            {
                _glueLevel = Mathf.Clamp01(_glueLevel + Mathf.Clamp(nozTravel * 1.45f, 0.004f, 0.065f) * (flowRate * 3.8f));
                int gSeg = Mathf.Clamp(Mathf.FloorToInt(Mathf.InverseLerp(-0.135f, 0.135f, _glueNozzleX) * 10f), 0, 9);
                _glueSegMask |= (1 << gSeg);
                _glueCoverage = CountBits(_glueSegMask) / 10f;
            }
            else
            {
                _glueLevel = Mathf.Clamp01(_glueLevel + flowRate * 1.15f * dt);
                SetWarning("ĐANG ĐỌNG KEO 1 CHỖ! Kéo chuột Trái/Phải rải đều dọc rãnh!", 0.4f);
            }

            SlottedItem.LiveGlueFill = _glueLevel;
            PencilRoomAudio.Instance?.PlayGlueSquirt(_glueLevel);

            if (_glueLevel > 0.90f)
            {
                SlottedItem.Quality.GlueOverflow = true;
                SetWarning("QUÁ TAY! Keo đang tràn mép — nhả LMB ngay!", 0.7f);
            }
            else if (_glueLevel >= 0.55f && _glueLevel <= 0.85f && _glueCoverage >= 0.70f)
            {
                SetWarning("KEO PHỦ ĐỀU (SWEET SPOT)! Nhả LMB hoặc [Space] chốt!", 0.5f);
            }

            SlottedItem.RefreshVisuals();

            if (_glueLevel >= 0.995f)
                FinalizeGlueStep(gm, player);
        }

        private void FinalizeGlueStep(PencilRoomGameManager gm, PlayerController player)
        {
            if (gm.Profile.GlueStock <= 0) return;
            gm.Profile.GlueStock--;
            SlottedItem.Stage = PencilStage.Glued;
            SlottedItem.LiveGlueFill = _glueLevel;
            player?.ExitFocusMode();

            if (_glueLevel > 0.90f)
            {
                SlottedItem.Quality.GlueOverflow = true;
                SlottedItem.Quality.SurfaceSmoothness = Mathf.Max(4, SlottedItem.Quality.SurfaceSmoothness - 3);
                PencilRoomAudio.Instance?.PlayPaintDrip();
                gm.TriggerImpactStamp("KEO TRÀN MÉP!", new Color(0.95f, 0.45f, 0.25f), false, true);
                gm.NotifyToast("KEO TRÀN MÉP! Lấy gỗ tạo rãnh ở Trạm 1 rồi úp lên.", new Color(0.95f, 0.45f, 0.25f));
            }
            else if (_glueLevel < 0.50f || _glueCoverage < 0.60f)
            {
                SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 3);
                PencilRoomAudio.Instance?.PlayWoodBump(0.4f);
                gm.TriggerImpactStamp("KEO HƠI THIẾU!", new Color(0.95f, 0.72f, 0.28f), false, true);
                gm.NotifyToast($"KEO CHƯA PHỦ ĐỦ DỌC RÃNH ({Mathf.RoundToInt(_glueCoverage * 100)}%, -3 Nguyên vẹn). Lấy nắp gỗ úp lên.", new Color(0.95f, 0.72f, 0.28f));
            }
            else if (SlottedItem.WoodMoisture > 0.80f)
            {
                SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 4);
                PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
                gm.TriggerImpactStamp("GỖ QUÁ ẨM — KEO KHÓ BÁM!", new Color(0.95f, 0.55f, 0.25f), false, true);
                gm.NotifyToast($"GỖ QUÁ ẨM ({Mathf.RoundToInt(SlottedItem.WoodMoisture * 100)}%) — Keo không bám chặt (-4 Nguyên vẹn)!", new Color(0.95f, 0.55f, 0.25f));
            }
            else
            {
                SlottedItem.Quality.GlueOverflow = false;
                PencilRoomAudio.Instance?.PlayConfirmSpace();
                gm.TriggerImpactStamp("KEO VỪA CHUẨN!", new Color(0.32f, 0.92f, 0.58f), true);
                gm.NotifyToast("Rải keo VỪA CHUẨN! Lấy [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi đem úp lên.", new Color(0.32f, 0.92f, 0.58f));
            }
            SlottedItem.RefreshVisuals();
        }

        private void StepTrimAndSand(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool rmbHeld, float dt)
        {
            if (SlottedItem.Stage >= PencilStage.Sanded)
            {
                if (lmbDown)
                    gm.NotifyToast("Đã mài nhẵn 6 mặt lục giác xong! Bấm [E] lấy qua Trạm 5 (Sơn & Dập tẩy).", new Color(0.95f, 0.78f, 0.30f));
                return;
            }

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.06f, 0.25f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _pressure * 0.5f);
            }

            // Mouse X slides pencil longitudinally across abrasive drum; [A/D] or Mouse Y rotates across 6 hex faces!
            float prevSlideX = _sandSlideX;
            if (lmbHeld || (player != null && player.IsFocusMode))
                _sandSlideX = Mathf.Clamp(_sandSlideX + md.x * 0.00085f + (player != null ? player.MoveForwardAxis * 0.20f * dt : 0f), -0.085f, 0.085f);
            float slideDist = Mathf.Abs(_sandSlideX - prevSlideX);

            float rotInput = (Mathf.Abs(rotateAxis) > 0.05f ? rotateAxis * 220f * dt : 0f)
                + ((lmbHeld || rmbHeld || (player != null && player.IsFocusMode)) ? md.y * 0.85f : 0f)
                + (rmbHeld && Mathf.Abs(md.y) < 0.2f ? 115f * dt : 0f);

            if (Mathf.Abs(rotInput) > 0.05f)
            {
                _rollAngleDeg = (_rollAngleDeg + rotInput + 360f) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
                SlottedItem.RefreshVisuals();
            }

            if (!lmbHeld) return;

            // High-RPM drum spin & subtle mechanical vibration!
            if (AnimatedLeverOrHead != null)
                AnimatedLeverOrHead.Rotate(1650f * dt, 0f, 0f, Space.Self);
            gm.Player?.AddCameraImpulse(0.003f * _pressure);

            bool overPressure = _pressure > 0.85f;
            bool underPressure = _pressure < 0.35f;
            float spinMag = Mathf.Abs(rotInput);
            if (!underPressure && (spinMag > 0.9f || slideDist > 0.0012f))
            {
                _idleSpotTime = 0f;
                int face = Mathf.Clamp(Mathf.FloorToInt((_rollAngleDeg % 360f) / 60f), 0, 5);
                _sectorMask |= (1 << face);
            }
            else
            {
                _idleSpotTime += dt;
                SetWarning(underPressure
                    ? "ÉP QUÁ NHẸ (<35%) — Cuộn [Scroll↑] tăng lực ép vào trống mài!"
                    : "Đừng ấn lì 1 chỗ! Kéo chuột Trái/Phải & Xoay [A/D / Chuột Y] 6 mặt!", 0.45f);
            }

            _sandTotalLoad += dt * Mathf.Lerp(0.45f, 1.35f, _pressure);
            if (overPressure || _idleSpotTime > 0.95f || _sandTotalLoad > 7.5f)
            {
                if (!SlottedItem.Quality.OverSanded)
                {
                    SlottedItem.Quality.OverSanded = true;
                    SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 3);
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.Player?.AddCameraImpulse(0.015f);
                    gm.TriggerImpactStamp("CHÁY XÉM / LÕM THÂN!", new Color(0.95f, 0.35f, 0.25f), false, true);
                    gm.NotifyToast("ÉP QUÁ MẠNH HOẶC ĐỨNG LÌ 1 CHỖ! Bút bị mài lõm (-3 Nguyên vẹn)", new Color(0.95f, 0.35f, 0.25f));
                }
                SetWarning(overPressure ? "ÁP LỰC >85%! Giảm bằng Scroll!" : "Đang cháy xém 1 mặt — TRƯỢT & XOAY BÚT!", 0.7f);
            }

            int covered = CountBits(_sectorMask & 0x3F);
            _workProgress = covered / 6f;

            if (covered >= 3 && SlottedItem.Stage == PencilStage.Assembled)
            {
                SlottedItem.Stage = PencilStage.Trimmed;
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayConfirmSpace();
            }

            PencilRoomAudio.Instance?.PlaySandRasp(_pressure);
            EmitColoredParticles(new Color(0.86f, 0.68f, 0.44f), _pressure > 0.7f ? 6 : 3);

            if ((_sectorMask & 0x3F) == 0x3F)
            {
                _workProgress = 1f;
                SlottedItem.Stage = PencilStage.Sanded;
                SlottedItem.Quality.SurfaceSmoothness = SlottedItem.Quality.OverSanded ? 9 : 15;
                SlottedItem.transform.localPosition = Vector3.zero;
                SlottedItem.RefreshVisuals();
                player?.ExitFocusMode();
                PencilRoomAudio.Instance?.PlayPaintShine();
                if (!SlottedItem.Quality.OverSanded)
                    gm.TriggerImpactStamp("MÀI LỤC GIÁC 6 MẶT!", new Color(0.32f, 0.92f, 0.58f), true);
                gm.NotifyToast(SlottedItem.Quality.OverSanded
                    ? "Mài xong 6 mặt nhưng thân hơi mỏng! Bấm [E] qua Trạm 5 (Sơn)."
                    : "GỌT & MÀI 6 MẶT LỤC GIÁC HOÀN HẢO! Bấm [E] mang qua Trạm 5 (Sơn).", new Color(0.32f, 0.92f, 0.58f));
            }
        }

        private void StepPaintAndFerrule(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool lmbUp, bool rmbHeld, bool spaceDown, float dt)
        {
            // Ferrule & Eraser Tail Crimp Micro-Interaction
            if (SlottedItem.Stage == PencilStage.Painted && _crimpPending)
            {
                float drift = Mathf.Sin(Time.time * 2.1f) * 0.22f * dt;
                _crimpPos = Mathf.Clamp(_crimpPos + md.x * 0.0024f + rotateAxis * 0.85f * dt + drift, -0.95f, 0.95f);

                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(
                        AnimatedLeverOrHead.localPosition,
                        new Vector3(0.14f + _crimpPos * 0.035f, 0.13f, 0.08f),
                        Time.deltaTime * 16f);
                }

                if (lmbDown || spaceDown)
                {
                    _crimpPending = false;
                    bool bullsEye = Mathf.Abs(_crimpPos) <= 0.22f;
                    SlottedItem.Stage = PencilStage.Completed;
                    SlottedItem.Quality.FerruleAndEraser = bullsEye ? 10 : 6;
                    SlottedItem.RefreshVisuals();
                    player?.ExitFocusMode();
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.014f);
                    if (bullsEye)
                    {
                        gm.TriggerImpactStamp("DẬP KHÍT TẨY 10/10!", new Color(0.98f, 0.80f, 0.25f), true);
                        gm.NotifyToast("Dập vòng đồng & tẩy chuẩn 10/10! Đem qua Khay Kiểm Tra.", new Color(0.98f, 0.80f, 0.25f));
                    }
                    else
                    {
                        gm.TriggerImpactStamp("VÒNG ĐỒNG HƠI LỆCH!", new Color(0.95f, 0.55f, 0.28f), false, true);
                        gm.NotifyToast("Dập hơi lệch tâm (-4 điểm Tẩy)! Đem qua Khay Kiểm Tra.", new Color(0.95f, 0.55f, 0.28f));
                    }
                }
                return;
            }

            if (SlottedItem.Stage >= PencilStage.Painted)
            {
                if (lmbDown)
                    gm.NotifyToast("Đã sơn xong! Lấy [Tẩy & Ferrule] gắn vào [E], hoặc lấy ra.", new Color(0.32f, 0.92f, 0.58f));
                return;
            }
            if (SlottedItem.Stage != PencilStage.Sanded) return;

            if (!lmbHeld && Mathf.Abs(scrollSteps) > 0.1f)
            {
                _paintFlow = Mathf.Clamp(_paintFlow + scrollSteps * 0.10f, 0.45f, 1.40f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _paintFlow * 0.45f);
            }

            // Mouse X sweeps brush along the barrel; [A/D] or Mouse Y rotates across 6 hex faces!
            float prevBrushX = _brushSweepX;
            if (lmbHeld || (player != null && player.IsFocusMode))
                _brushSweepX = Mathf.Clamp(_brushSweepX + md.x * 0.0011f, -0.125f, 0.125f);
            float brushTravel = Mathf.Abs(_brushSweepX - prevBrushX);

            float rotInput = (Mathf.Abs(rotateAxis) > 0.05f ? rotateAxis * 220f * dt : 0f)
                + ((lmbHeld || rmbHeld || (player != null && player.IsFocusMode)) ? md.y * 0.90f : 0f)
                + (rmbHeld && Mathf.Abs(md.y) < 0.2f ? 115f * dt : 0f);
            if (Mathf.Abs(rotInput) > 0.05f)
            {
                _rollAngleDeg = (_rollAngleDeg + rotInput + 360f) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
                int face = Mathf.Clamp(Mathf.FloorToInt((_rollAngleDeg % 360f) / 60f), 0, 5);
                if (lmbHeld) _sectorMask |= (1 << face);
            }
            else if (lmbHeld && brushTravel > 0.0012f)
            {
                int face = Mathf.Clamp(Mathf.FloorToInt((_rollAngleDeg % 360f) / 60f), 0, 5);
                _sectorMask |= (1 << face);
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
                int cov = CountBits(_sectorMask & 0x3F);
                if (_paintLoad >= 0.55f || spaceDown || cov >= 5)
                {
                    FinalizePaintStep(gm, player);
                    return;
                }
                SetWarning("Sơn chưa đủ lớp (60–85%) — kéo cọ & xoay tiếp 6 mặt!", 1.2f);
            }

            if (!lmbHeld || gm.Profile.PaintStock <= 0)
            {
                if (AnimatedLeverOrHead != null && _dipAnimTimer <= 0f && player != null && player.IsFocusMode)
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, new Vector3(_brushSweepX, 0.135f, 0.08f), dt * 14f);
                return;
            }

            if (brushTravel > 0.0005f || Mathf.Abs(rotInput) > 0.6f)
            {
                _paintLoad = Mathf.Clamp01(_paintLoad + Mathf.Clamp(brushTravel * 0.72f + Mathf.Abs(rotInput) * 0.0012f, 0.003f, 0.028f) * _paintFlow);
            }
            else
            {
                _paintLoad = Mathf.Clamp01(_paintLoad + 0.42f * _paintFlow * dt);
                SetWarning("CỌ ĐANG ĐỨNG YÊN — Quét Trái/Phải & Xoay [A/D] kẻo đọng giọt chảy!", 0.4f);
            }

            int covered = CountBits(_sectorMask & 0x3F);
            _workProgress = covered / 6f;

            // Brush tracks player's real Mouse X sweep across barrel once dip finishes!
            if (AnimatedLeverOrHead != null && _dipAnimTimer <= 0f)
            {
                AnimatedLeverOrHead.localPosition = Vector3.Lerp(
                    AnimatedLeverOrHead.localPosition,
                    new Vector3(_brushSweepX, 0.112f, 0.08f),
                    dt * 18f);
            }

            EmitColoredParticles(PencilItem.GetUnityColor(_selectedPaint), 1);

            SlottedItem.Color = _selectedPaint;
            SlottedItem.LivePaintFill = Mathf.Max(_paintLoad, _workProgress * 0.75f);
            SlottedItem.RefreshVisuals();

            if (_paintLoad >= 0.60f && _paintLoad <= 0.85f && covered >= 5)
            {
                SetWarning("ĐỦ SƠN & BÓNG ĐỀU (60–85%)! Nhả LMB ngay để hoàn tất!", 0.5f);
            }
            else if (_paintLoad > 0.90f)
            {
                SlottedItem.Quality.PaintSmudged = true;
                SetWarning("QUÁ TAY (>90%)! SƠN ĐANG CHẢY!", 0.7f);
            }

            if (_paintLoad >= 0.995f)
                FinalizePaintStep(gm, player);
        }

        private void FinalizePaintStep(PencilRoomGameManager gm, PlayerController player)
        {
            if (gm.Profile.PaintStock <= 0) return;
            gm.Profile.PaintStock--;
            player?.ExitFocusMode();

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

            int cov = CountBits(_sectorMask & 0x3F);
            bool overDrip = _paintLoad > 0.90f;
            bool underCoat = _paintLoad < 0.50f || cov < 4;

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
                gm.NotifyToast($"Sơn hơi mỏng/chưa đủ 6 mặt ({cov}/6). Gắn Tẩy & Ferrule [E].", new Color(0.96f, 0.72f, 0.28f));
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

        private void StepInspectionSharpener(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, float dt)
        {
            if (SlottedItem == null || SlottedItem.PartKind != RawPartKind.PencilWorkpiece) return;
            if (SlottedItem.Stage < PencilStage.Sanded || SlottedItem.TipSharpness >= 1.0f) return;

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.07f, 0.25f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _pressure * 0.45f);
            }
            if (player != null && player.ShiftHeld) _pressure = Mathf.Clamp(_pressure + 0.38f * dt, 0.25f, 1.0f);
            if (player != null && player.CtrlHeld) _pressure = Mathf.Clamp(_pressure - 0.38f * dt, 0.25f, 1.0f);

            if (!lmbHeld) return;

            float motion = md.magnitude + Mathf.Abs(rotateAxis) * 14f;
            if (motion < 0.35f)
            {
                if (lmbDown)
                    SetWarning("Hãy xoay chuột hoặc [A/D] để quay tay gọt bút!", 1.1f);
                return;
            }

            // Crank rotation & physical wood shavings
            float crankDelta = Mathf.Clamp(motion * 2.8f, 4f, 45f);
            _crankAngleDeg = (_crankAngleDeg + crankDelta) % 360f;
            EmitColoredParticles(new Color(0.84f, 0.64f, 0.38f), 2);
            PencilRoomAudio.Instance?.PlayKnifeCarve(_pressure, 0.25f, 0f);

            if (_pressure > 0.85f)
            {
                if (!SlottedItem.LeadTipSnapped)
                {
                    SlottedItem.LeadTipSnapped = true;
                    SlottedItem.TipSharpness = Mathf.Max(0f, SlottedItem.TipSharpness - 0.30f);
                    SlottedItem.Quality.LengthAccuracy = Mathf.Max(5, SlottedItem.Quality.LengthAccuracy - 1);
                    SlottedItem.Quality.Intactness = Mathf.Max(5, SlottedItem.Quality.Intactness - 1);
                    SlottedItem.RefreshVisuals();
                    PencilRoomAudio.Instance?.PlayGraphiteSnap();
                    gm.Player?.AddCameraImpulse(0.015f);
                    gm.TriggerImpactStamp("GÃY ĐẦU CHÌ!", new Color(0.95f, 0.32f, 0.24f), false, true);
                    SetWarning("ĐẨY QUÁ MẠNH (>85%) — GÃY MŨI CHÌ! Cuộn [Scroll↓] rồi chuốt lại!", 1.6f);
                }
                return;
            }

            if (SlottedItem.LeadTipSnapped && SlottedItem.TipSharpness >= 0.45f)
                SlottedItem.LeadTipSnapped = false;

            float eff = _pressure < 0.38f ? 0.45f : 1.0f;
            SlottedItem.TipSharpness = Mathf.Clamp01(SlottedItem.TipSharpness + Mathf.Clamp(motion * 0.0042f, 0.004f, 0.036f) * eff);
            SlottedItem.RefreshVisuals();

            if (SlottedItem.TipSharpness >= 1.0f)
            {
                SlottedItem.LeadTipSnapped = false;
                SlottedItem.RefreshVisuals();
                player?.ExitFocusMode();
                PencilRoomAudio.Instance?.PlayConfirmSpace();
                gm.TriggerImpactStamp("CHUỐT NHỌN HOÀN HẢO!", new Color(0.32f, 0.94f, 0.60f), true);
                gm.InspectPencilItem(SlottedItem);
            }
        }

        private static Material _urpParticleMat;

        private void EmitColoredParticles(Color col, int count)
        {
            if (DustParticles == null || count <= 0) return;
            var pr = DustParticles.GetComponent<ParticleSystemRenderer>();
            if (pr != null && (pr.sharedMaterial == null || pr.sharedMaterial.shader == null
                || !pr.sharedMaterial.shader.isSupported
                || pr.sharedMaterial.shader.name.Contains("Error")
                || !pr.sharedMaterial.shader.name.Contains("Universal Render Pipeline")))
            {
                if (_urpParticleMat == null)
                {
                    Shader psShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Universal Render Pipeline/Lit")
                        ?? Shader.Find("Standard");
                    _urpParticleMat = new Material(psShader);
                    if (_urpParticleMat.HasProperty("_BaseColor")) _urpParticleMat.SetColor("_BaseColor", Color.white);
                    if (_urpParticleMat.HasProperty("_Color")) _urpParticleMat.SetColor("_Color", Color.white);
                }
                pr.sharedMaterial = _urpParticleMat;
            }
            var main = DustParticles.main;
            if (Kind == StationKind.ViseAndGroove && SlotAnchor != null)
            {
                DustParticles.transform.position = SlotAnchor.TransformPoint(new Vector3(_knifePosX, 0.015f, _knifePosZ));
                main.startSize = 0.008f;
                main.startSpeed = 0.28f;
            }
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

            if (Kind == StationKind.ViseAndGroove && SlottedItem.Stage == PencilStage.RawBlock)
            {
                float segLen = 0.298f / PencilItem.CarveSegCount;
                int hoverSeg = Mathf.Clamp(Mathf.FloorToInt((_knifePosX + 0.149f) / segLen), 0, PencilItem.CarveSegCount - 1);
                bool inKnot = (!SlottedItem.Knot1Cleared && Mathf.Abs(hoverSeg - SlottedItem.KnotSeg) <= 2)
                           || (SlottedItem.KnotSeg2 >= 0 && !SlottedItem.Knot2Cleared && Mathf.Abs(hoverSeg - SlottedItem.KnotSeg2) <= 2);

                fb.Active = true;
                fb.Mode = MiniMechanicMode.PhysicalChisel;
                fb.Title = _viseClamped ? "ĐỤC RÃNH VẬT LÝ (CÁNH TAY KẸP KHÓA)" : "CHƯA KHÓA KẸP — BẤM [F] TRƯỚC!";
                fb.VerbHint = "[Giữ LMB + Kéo Chuột Trái/Phải] Đục | [Chuột Lên/Xuống] Góc | [Scroll] Lực | [A/D] Vân | [Space] Rút dao";
                fb.GaugeValue = _pressure;
                fb.PrimaryProgress = Mathf.Max(_workProgress, SlottedItem.CarveMatch01);
                fb.SweetMin = 0.40f;
                fb.SweetMax = 0.70f;
                fb.DangerMin = 0.85f;
                fb.TrackDeviation = Mathf.Clamp(_bladeAngleDeg / 15f, -1f, 1f);
                fb.ExtraAngleDeg = _bladeAngleDeg;
                fb.IsInSweetSpot = _pressure >= 0.40f && _pressure <= 0.70f && Mathf.Abs(_bladeAngleDeg) <= 5.5f;
                fb.KnotAlert = inKnot;
                fb.ExtraWoodInfo = $"Mũi: {GetChiselLabel(_chiselProfile)} | Khớp: {Mathf.RoundToInt(SlottedItem.CarveMatch01 * 100)}% | Lẹm: {Mathf.RoundToInt(SlottedItem.OverCarve01 * 100)}%";
                fb.StatusWarning = SlottedItem.IsWoodRuined
                    ? "PHÔI ĐÃ NỨT VỠ — [E] VỨT THÙNG PHẾ LIỆU!"
                    : (!_viseClamped
                        ? "BẤM [F] SIẾT Ê-TÔ & FOCUS!"
                        : (_bladeStuck
                            ? "DAO KẸT MẮT GỖ — HẠ ÁP LỰC [Ctrl/Scroll↓]!"
                            : (inKnot ? (_pressure > 0.72f ? "NGUY HIỂM MẮT GỖ — HẠ ÁP LỰC [Ctrl]!" : "GẶP MẮT GỖ — GIỮ NHẸ ĐỂ QUA!") : _liveWarning)));
            }
            else if (Kind == StationKind.GraphiteCutter && SlottedItem.PartKind == RawPartKind.PowderPouch)
            {
                bool calib = gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode;
                float wMin = calib ? 0.38f : 0.42f;
                float wMax = calib ? 0.76f : 0.72f;
                float rTol = calib ? 0.085f : 0.055f;
                float targetR = GetTargetRatioForGrade(_selectedGrade);
                int gPct = Mathf.RoundToInt(_mixGraphiteRatio * 100f);
                int cPct = 100 - gPct;
                int mPct = Mathf.RoundToInt(_mixMoisture * 100f);
                int hPct = Mathf.RoundToInt(_kneadHomogeneity * 100f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.KneadAndExtrude;
                fb.Title = $"TRẠM 2: NHÀO BỘT [{_selectedGrade} mục tiêu {Mathf.RoundToInt(targetR * 100)}% Than] — Mịn: {hPct}%";
                fb.VerbHint = $"[A/D] Cân Than/Sét | [Scroll] Nước ({Mathf.RoundToInt(wMin * 100)}–{Mathf.RoundToInt(wMax * 100)}%) | [LMB+Xoay] Nhào | [Space] Nặn";
                fb.GaugeValue = _mixMoisture;
                fb.PrimaryProgress = _kneadHomogeneity;
                fb.SweetMin = wMin;
                fb.SweetMax = wMax;
                fb.DangerMin = 0.80f;
                fb.TrackDeviation = Mathf.Clamp((_mixGraphiteRatio - targetR) * 6.5f, -1f, 1f);
                fb.IsInSweetSpot = _mixMoisture >= wMin && _mixMoisture <= wMax && Mathf.Abs(_mixGraphiteRatio - targetR) <= rTol;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                    ? _liveWarning
                    : $"Tỷ lệ: {gPct}% Than / {cPct}% Sét (=>{ClassifyGradeFromRatio(_mixGraphiteRatio)}) | Ẩm: {mPct}% | Nhào: {hPct}%";
            }
            else if (Kind == StationKind.LeadKiln && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
            {
                bool calib = gm.Profile.HasGraphiteRuler || gm.Profile.AssistMode;
                float kLo = calib ? 790f : 820f;
                float kHi = calib ? 1010f : 980f;
                float kDanger = calib ? 1065f : 1040f;
                int tempInt = Mathf.RoundToInt(_kilnTempC);
                int bakePct = Mathf.RoundToInt(_kilnBakeProgress * 100f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.KilnFiring;
                fb.Title = _kilnDoorClosed
                    ? $"LÒ NUNG CHÌ: {tempInt}°C (Chuẩn {Mathf.RoundToInt(kLo)}–{Mathf.RoundToInt(kHi)}°C) — Chín: {bakePct}%"
                    : "LÒ NUNG CHÌ (CỬA MỞ) — BẤM [F] ĐÓNG CỬA & ĐỐT LÒ!";
                fb.VerbHint = _kilnDoorClosed
                    ? "Giữ [LMB] / [Scroll↑] Tăng lửa | Thả để nguội | Đạt 100% bấm [Space] mở lò lấy"
                    : "[F] Đóng cửa & đốt lò | [E] Lấy thanh chì sống ra | [Esc] Thoát Focus";
                fb.GaugeValue = Mathf.InverseLerp(200f, 1200f, _kilnTempC);
                fb.PrimaryProgress = _kilnBakeProgress;
                fb.SweetMin = Mathf.InverseLerp(200f, 1200f, kLo);
                fb.SweetMax = Mathf.InverseLerp(200f, 1200f, kHi);
                fb.DangerMin = Mathf.InverseLerp(200f, 1200f, kDanger);
                fb.IsInSweetSpot = _kilnTempC >= kLo && _kilnTempC <= kHi;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                    ? _liveWarning
                    : (_kilnBakeProgress >= 1f ? "ĐÃ CHÍN 100%! Bấm [Space] mở lò lấy ruột chì ngay!" : $"Nhiệt lò: {tempInt}°C | Độ chín kết tinh: {bakePct}%");
            }
            else if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.LeadFitted)
            {
                fb.Active = true;
                fb.Mode = MiniMechanicMode.GlueJustRight;
                fb.Title = $"TRẠM 3: RẢI VÒI KEO DỌC RÃNH ({Mathf.RoundToInt(_glueCoverage * 100)}% dài)";
                fb.VerbHint = "Giữ [LMB] + Kéo Chuột Trái/Phải dọc rãnh | [Scroll] Lưu lượng | Nhả / [Space] ở 55–85%";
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
                fb.VerbHint = "Giữ [LMB] + Xoay chuột/[A-D] (hoặc [Space]) ép chặt bản thép xuống 100%!";
                fb.PrimaryProgress = _pressClampProgress;
                fb.GaugeValue = _pressClampProgress;
                fb.SweetMin = 0.78f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = _pressClampProgress >= 0.78f;
                fb.StatusWarning = "Đang vặn lực ép nắp gỗ...";
            }
            else if (Kind == StationKind.TrimAndSand && (SlottedItem.Stage == PencilStage.Assembled || SlottedItem.Stage == PencilStage.Trimmed))
            {
                int hexCovered = CountBits(_sectorMask & 0x3F);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.RotateSand360;
                fb.Title = $"TRẠM 4: GỌT & MÀI 6 MẶT LỤC GIÁC ({hexCovered}/6)";
                fb.VerbHint = "Giữ [LMB] + Kéo Trái/Phải mài & [A/D / Chuột Y] xoay 6 mặt | [Scroll] Lực 40–70%";
                fb.PrimaryProgress = hexCovered / 6f;
                fb.GaugeValue = _pressure;
                fb.SweetMin = 0.40f;
                fb.SweetMax = 0.70f;
                fb.DangerMin = 0.85f;
                fb.SectorMask = _sectorMask & 0x3F;
                fb.SubStepDone = hexCovered;
                fb.SubStepTotal = 6;
                fb.IsInSweetSpot = _pressure >= 0.40f && _pressure <= 0.70f;
                fb.StatusWarning = _liveWarning;
            }
            else if (Kind == StationKind.PaintAndFerrule && SlottedItem.Stage == PencilStage.Sanded)
            {
                int hexPainted = CountBits(_sectorMask & 0x3F);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.PaintRotateTiming;
                fb.Title = $"TRẠM 5: QUÉT CỌ SƠN [{PencilItem.GetColorName(_selectedPaint).ToUpper()}] 6 MẶT ({hexPainted}/6)";
                fb.VerbHint = "[F] Đổi màu | Giữ [LMB]+Kéo ngang quét cọ & [A/D/Y] xoay 6 mặt | Nhả ở 60–85%";
                fb.PrimaryProgress = hexPainted / 6f;
                fb.GaugeValue = _paintLoad;
                fb.SweetMin = 0.60f;
                fb.SweetMax = 0.85f;
                fb.DangerMin = 0.90f;
                fb.SectorMask = _sectorMask & 0x3F;
                fb.SubStepDone = hexPainted;
                fb.SubStepTotal = 6;
                fb.IsInSweetSpot = _paintLoad >= 0.60f && _paintLoad <= 0.85f && hexPainted >= 5;
                fb.StatusWarning = _liveWarning;
            }
            else if (Kind == StationKind.PaintAndFerrule && SlottedItem.Stage == PencilStage.Painted && _crimpPending)
            {
                fb.Active = true;
                fb.Mode = MiniMechanicMode.FerruleCrimp;
                fb.Title = "TRẠM 5: CĂN VÒNG ĐỒNG & DẬP TẨY";
                fb.VerbHint = "Di chuột Trái/Phải [X] căn vòng đồng vào tâm xanh rồi CLICK [LMB] / [Space] dập!";
                fb.PrimaryProgress = 1f - Mathf.Clamp01(Mathf.Abs(_crimpPos));
                fb.GaugeValue = (_crimpPos + 1f) * 0.5f;
                fb.SweetMin = 0.39f;
                fb.SweetMax = 0.61f;
                fb.DangerMin = 1f;
                fb.TrackDeviation = _crimpPos;
                fb.IsInSweetSpot = Mathf.Abs(_crimpPos) <= 0.22f;
                fb.StatusWarning = fb.IsInSweetSpot ? "ĐÚNG TÂM — CLICK [LMB] HOẶC [Space] DẬP KHÍT!" : "Chỉnh vòng đồng vào vùng tâm xanh...";
            }

            else if (Kind == StationKind.InspectionTray && SlottedItem.Stage >= PencilStage.Sanded && !SlottedItem.IsTipSharpened)
            {
                int shPct = Mathf.RoundToInt(SlottedItem.TipSharpness * 100f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.SharpenTip;
                fb.Title = $"TRẠM 6: CHUỐT NHỌN ĐẦU CHÌ ({shPct}%)";
                fb.VerbHint = "Giữ [LMB] + Xoay chuột / [A-D] quay tay gọt | [Scroll] Lực đẩy 40–70% (Quá >85% gãy ngòi!)";
                fb.PrimaryProgress = SlottedItem.TipSharpness;
                fb.GaugeValue = _pressure;
                fb.SweetMin = 0.40f;
                fb.SweetMax = 0.70f;
                fb.DangerMin = 0.85f;
                fb.IsInSweetSpot = _pressure >= 0.40f && _pressure <= 0.70f;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Độ nhọn đầu bút: {shPct}% (Cần >= 85% để viết & giao)";
            }

            return fb;
        }

        public void OnInteractKeyF(PlayerController player, PencilRoomGameManager gm)
        {
            switch (Kind)
            {
                case StationKind.SupplyGraphite:
                    _selectedGrade = (GraphiteGrade)(((int)_selectedGrade + 1) % 3);
                    gm.NotifyToast($"Chọn gói bột công thức: {_selectedGrade}", new Color(0.45f, 0.88f, 0.98f));
                    break;
                case StationKind.GraphiteCutter:
                    _selectedGrade = (GraphiteGrade)(((int)_selectedGrade + 1) % 3);
                    if (SlottedItem != null) SlottedItem.Grade = _selectedGrade;
                    gm.NotifyToast($"Đổi công thức mục tiêu sang {_selectedGrade} ({Mathf.RoundToInt(GetTargetRatioForGrade(_selectedGrade) * 100)}% Than chì)", new Color(0.45f, 0.88f, 0.98f));
                    break;
                case StationKind.LeadKiln:
                    _kilnDoorClosed = !_kilnDoorClosed;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.006f);
                    if (_kilnDoorClosed && SlottedItem != null && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
                        player?.EnterFocusMode(this);
                    gm.NotifyToast(_kilnDoorClosed
                        ? "Đã ĐÓNG cửa lò & bật thanh nhiệt! Giữ [LMB] / [Scroll↑] giữ 820–980°C!"
                        : "Đã MỞ cửa lò nung.", _kilnDoorClosed ? new Color(0.98f, 0.68f, 0.28f) : new Color(0.84f, 0.84f, 0.84f));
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
                    if (gm.Profile.Day >= 7 && gm.Profile.ListenedToOwnRecording_Day6 && SlottedItem != null && SlottedItem.IsFromBox7)
                    {
                        gm.TriggerEndingB_CarveOwnName();
                    }
                    else if (SlottedItem != null)
                    {
                        _viseClamped = !_viseClamped;
                        SlottedItem.LiveViseYawOffset = _viseClamped ? 0f : 3.2f;
                        SlottedItem.RefreshVisuals();
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.Player?.AddCameraImpulse(0.006f);
                        if (_viseClamped && SlottedItem.Stage == PencilStage.RawBlock)
                            player?.EnterFocusMode(this);
                        gm.NotifyToast(_viseClamped
                            ? "Focus Mode: Đã SIẾT Ê-tô! Di chuột gọt theo nét xanh | [1/2/3] Đổi mũi đục | [Esc] thoát."
                            : "Đã mở kẹp Ê-tô.", _viseClamped ? new Color(0.32f, 0.90f, 0.58f) : new Color(0.85f, 0.85f, 0.85f));
                    }
                    break;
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
                StationKind.SupplyGraphite => $"[E] Lấy Gói Bột Than Chì & Đất Sét ({_selectedGrade})  |  [F] Đổi HB/2B/4B",
                StationKind.SupplyFerrule => "[E] Lấy Bộ Vòng Kim Loại & Tẩy",
                StationKind.SealedBox7 => gm.Profile.Day >= 7
                    ? "[E] Mở HỘP #07 lấy lõi Graphite Đen 4B đặc biệt"
                    : "Hộp Graphite #07 (Niêm phong băng đen: 'Đã xử lý. Đừng mở.')",
                StationKind.RedTapeDrawer => gm.Profile.Day >= 6
                    ? "[E / F] Mở Ngăn Kéo Tem Đỏ — Nghe Băng Ghi Âm #04"
                    : "Ngăn Kéo Tem Đỏ (Đang khóa)",
                StationKind.ViseAndGroove => SlottedItem == null
                    ? (player.HeldItem != null ? "[E] Đặt gỗ vào hàm kẹp Ê-tô" : "Trạm 1: Kẹp & Đục Rãnh Vật Lý (Cầm thanh gỗ tới [E])")
                    : (SlottedItem.IsWoodRuined
                        ? "[E] PHÔI ĐÃ NỨT VỠ — Lấy ra vứt vào Thùng Phế Liệu"
                        : (SlottedItem.Stage == PencilStage.RawBlock
                            ? (!_viseClamped
                                ? "[A/D] Căn vân | [F] KHÓA CÁNH TAY KẸP | [E] Lấy ra | [Esc] Thoát Focus"
                                : $"[{GetChiselLabel(_chiselProfile)}] [Giữ LMB + Di chuột] Gọt theo vạch | [1/2/3] Đổi mũi | [Scroll] Lực {Mathf.RoundToInt(_pressure * 100)}% | Khớp {Mathf.RoundToInt(SlottedItem.CarveMatch01 * 100)}% | [Space] Xong")
                            : "[E] Nhấc phôi gỗ ra khỏi Kẹp")),
                StationKind.GraphiteCutter => SlottedItem == null
                    ? "Trạm 2: Nhào Bột & Nặn Ruột Chì ([E] đổ gói bột vào cối)"
                    : (SlottedItem.PartKind == RawPartKind.PowderPouch
                        ? $"[A/D] Than {Mathf.RoundToInt(_mixGraphiteRatio * 100)}% | [Scroll] Nước {Mathf.RoundToInt(_mixMoisture * 100)}% | [LMB+Xoay] Nhào {Mathf.RoundToInt(_kneadHomogeneity * 100)}% | [Space] Nặn"
                        : "[E] Lấy Thanh Chì Sống (chưa nung) đem qua [Lò Nung]"),
                StationKind.LeadKiln => SlottedItem == null
                    ? "Lò Nung Ruột Chì: Đặt [Thanh Chì Sống] vào lò bằng [E]"
                    : (SlottedItem.PartKind == RawPartKind.UnfiredLeadRod
                        ? (!_kilnDoorClosed
                            ? "[F] ĐÓNG CỬA & ĐỐT LÒ | [E] Lấy chì sống ra | [Esc] Thoát Focus"
                            : $"[Giữ LMB / Scroll] {Mathf.RoundToInt(_kilnTempC)}°C (Chuẩn 820–980°C) | Chín {Mathf.RoundToInt(_kilnBakeProgress * 100)}% | [Space] Mở lấy | [F] Mở cửa")
                        : "[E] Lấy Thanh Graphite Đã Nung ra lắp vào rãnh gỗ Trạm 1"),
                StationKind.GlueAndPress => SlottedItem == null
                    ? $"Trạm 3: Bôi Keo & Máy Ép (Keo còn: {gm.Profile.GlueStock})"
                    : SlottedItem.Stage switch
                    {
                        PencilStage.LeadFitted => $"[Giữ LMB + Trái/Phải] Rải vòi keo ({Mathf.RoundToInt(_glueLevel * 100)}% / Dài {Mathf.RoundToInt(_glueCoverage * 100)}%) | [Space] Chốt",
                        PencilStage.Glued => "Đã bôi keo  |  Cầm [Gỗ đã đục rãnh] bấm [E] úp lên bàn ép",
                        PencilStage.Assembled => _pressClampPending
                            ? $"[Giữ LMB + Xoay / Space] VẶN TRỤC ÉP NẮP ({Mathf.RoundToInt(_pressClampProgress * 100)}%)"
                            : "ĐÃ ÉP KHÍT NẮP!  |  Tay không bấm [E] lấy qua Trạm 4 (Mài 6 mặt)",
                        _ => "[E] Nhấc phôi ra"
                    },
                StationKind.TrimAndSand => SlottedItem == null
                    ? "Trạm 4: Gọt & Mài Lục Giác 6 Mặt ([E] đặt phôi mới ghép)"
                    : (SlottedItem.Stage < PencilStage.Sanded
                        ? $"[Giữ LMB + Trượt X & A/D/Y] Mài {CountBits(_sectorMask & 0x3F)}/6 mặt | [Scroll] Lực {Mathf.RoundToInt(_pressure * 100)}%"
                        : "[E] Thân bút đã mài 6 mặt lục giác — Lấy ra mang đi Sơn"),
                StationKind.PaintAndFerrule => SlottedItem == null
                    ? $"Trạm 5: Quét Sơn & Dập Tẩy [{PencilItem.GetColorName(_selectedPaint)}] (Còn {gm.Profile.PaintStock}) | [F / Scroll] Đổi màu"
                    : (SlottedItem.Stage == PencilStage.Sanded
                        ? $"[Giữ LMB + Quét ngang & A/D] Sơn {CountBits(_sectorMask & 0x3F)}/6 mặt ({Mathf.RoundToInt(_paintLoad * 100)}% / 60–85%) | [F] Đổi màu"
                        : (_crimpPending
                            ? "[Chuột X] Căn vòng đồng vào tâm xanh -> CLICK [LMB] / [Space] DẬP TẨY!"
                            : "[E] Gắn [Tẩy & Ferrule] hoặc lấy bút ra")),
                StationKind.InspectionTray => SlottedItem == null
                    ? "Bàn 6: Chuốt Nhọn Đầu Bút & Soi Chất Lượng ([E] đặt bút vào gọt)"
                    : (!SlottedItem.IsTipSharpened && SlottedItem.Stage >= PencilStage.Sanded
                        ? $"[Giữ LMB + Xoay Chuột/A-D] Chuốt nhọn ({Mathf.RoundToInt(SlottedItem.TipSharpness * 100)}%) | [Scroll] Lực {Mathf.RoundToInt(_pressure * 100)}%"
                        : (gm.Profile.Day >= 7 && gm.Profile.ListenedToOwnRecording_Day6 && SlottedItem.IsFromBox7
                            ? $"[E] Lấy bút: {SlottedItem.Quality.TotalScore}/100  |  [F] KHẮC TÊN MÌNH LÊN BÚT (NHỚ LẠI)"
                            : $"[E] Lấy bút: {SlottedItem.Quality.TotalScore}/100 (Hạng {SlottedItem.Quality.Grade}) — {SlottedItem.Quality.BuildDefectSummary()}")),
                StationKind.DeliveryHatch => $"Cửa Giao Hàng (Trên khay: {TrayItems.Count} bút)  |  [E] Đặt/Lấy  |  [F] KÉO CẦN GỬI ĐƠN",
                StationKind.ScrapBin => "[E] Vứt phôi hỏng vào Thùng Phế Liệu",
                StationKind.GrooveMachine => !gm.Profile.HasGrooveMachine
                    ? "Vị trí Máy Cắt Rãnh (Mở trong [Tab] giá 800 Cr)"
                    : (gm.Profile.Day5Processing3Paused ? "[F] MÁY DỪNG: ĐANG XỬ LÝ #03 (62%) — Bấm [F] ngắt quy trình!"
                        : (gm.Profile.GrooveMachineJammed ? "[F] MÁY KẸT! Dọn mạt gỗ ngay!" : $"Máy Cắt Rãnh [Bụi: {gm.Profile.MachineDustLevel}%]  |  [E] Nạp gỗ thô  |  [F] Dọn bụi")),
                StationKind.GraphiteMachine => !gm.Profile.HasGraphiteMachine
                    ? "Vị trí Máy Ép & Nung Chì (Mở trong [Tab] giá 650 Cr)"
                    : (gm.Profile.GraphiteMachineJammed ? "[F] MÁY KẸT! Sửa ngay!" : $"Máy Ép & Nung Chì [Bụi: {gm.Profile.MachineDustLevel}%]  |  [E] Nạp bột / chì sống  |  [F] Dọn bụi"),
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
