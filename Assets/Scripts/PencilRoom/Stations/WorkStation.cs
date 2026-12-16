using System.Collections.Generic;
using UnityEngine;

namespace ThePencilRoom
{
    public enum StationKind
    {
        SupplyWood,
        SupplyGraphite,
        SupplyClay,
        SupplyWater,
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
        LeadKiln,
        ArchiveBreakerKey,
        ArchiveFile06,
        ArchiveEmotionSlot,
        ArchiveHideSpot,
        ChaseGlueObstacle,
        ChaseGraphiteObstacle,
        BasementBadge06,
        BasementChainedSon,
        BasementExitDoor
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
    public partial class WorkStation : MonoBehaviour
    {
        public StationKind Kind;
        public int LoreIndex = -1;
        public Transform SlotAnchor;
        public Transform AnimatedLeverOrHead;
        public Transform SecondaryAnimatedPart;
        public Transform PressScrewSpinPivot;
        public float PressStrokeDistance = 0.072f;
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
        public Transform KilnTempKnob;
        public Transform KilnTimeKnob;
        public Transform ExtruderBodyTransform;
        public Transform ExtruderNozzlePoint;
        public Transform[] ExtruderTraySlots;

        public PencilItem SlottedItem { get; private set; }
        public bool IsViseClamped => _viseClamped;
        public bool IsKilnDoorClosed => _kilnDoorClosed;
        public bool IsFittingLeadAnim => _leadFitAnimActive;
        public bool IsKilnExtracting => _kilnExtractActive;
        public bool IsDoughTransferring => _bakeryStage == 1 && _doughTransferT < 1f;
        public bool IsGluingPhase => Kind == StationKind.GlueAndPress && SlottedItem != null && SlottedItem.Stage == PencilStage.LeadFitted && !_leadFitAnimActive;
        public bool IsPressingPhase => Kind == StationKind.GlueAndPress && SlottedItem != null && SlottedItem.Stage == PencilStage.Assembled && _pressClampPending;
        public bool IsPressCuring => IsPressingPhase && _pressState == PressCycleState.CuringGlue;
        public bool IsPressUnclamping => IsPressingPhase && _pressState == PressCycleState.Unclamping;
        public float PressCureProgress01 => _pressCureProgress;
        public bool IsPaintingPhase => Kind == StationKind.PaintAndFerrule && SlottedItem != null && SlottedItem.Stage == PencilStage.Sanded;
        public bool IsHoldingPaintBrush => _isHoldingPaintBrush;
        public bool IsBrushDipping => _brushDippingNow;
        public float BrushInk01 => _brushInkAmount;
        public bool IsBrushOverloaded => _brushInkAmount > 1.03f;
        public int BrushSizeMode => _brushSizeMode;
        public string BrushSizeLabel => _brushSizeMode == 2 ? "Siêu mảnh" : (_brushSizeMode == 1 ? "Mảnh" : "To");
        public bool HasMixedTrayPaint => _hasMixedPaint;
        public Color ActiveBrushColor => _activeBrushColor;
        public float PaintCoverage01 => _paintLoad;
        public PencilColor SelectedPaintColor => _selectedPaint;
        public string HoveredPaintTrayZoneLabel => _hoveredPaintZoneLabel;
        public Vector3 HoveredPaintTrayZoneWorldPos => _hoveredPaintZoneWorldPos;

        public void ToggleFineTipBrush()
        {
            _brushSizeMode = (_brushSizeMode + 1) % 3;
            float pitch = _brushSizeMode == 2 ? 1.48f : (_brushSizeMode == 1 ? 1.22f : 0.92f);
            PencilRoomAudio.Instance?.PlayScrollTick(pitch);
        }

        public void ClearMixingBay()
        {
            _hasMixedPaint = false;
            _mixedColorCount = 0;
            _isMixMuddy = false;
            _mixSessionActive = false;
            if (_mixPuddleTr != null) _mixPuddleTr.gameObject.SetActive(false);
            PencilRoomAudio.Instance?.PlayPaintDip();
        }

        public Vector3 GetWipePadWorldPos() => _paintZonesReady ? transform.TransformPoint(_wipePadLocalPos) : GetPaintPotWorldPos(_selectedPaint);

        public void RotatePaintedPencil(float deltaDeg)
        {
            if (!IsPaintingPhase || SlottedItem == null) return;
            _rollAngleDeg = (_rollAngleDeg + deltaDeg + 360f) % 360f;
            SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
            SlottedItem.RefreshVisuals();
        }

        public void RequestFinishPainting(PencilRoomGameManager gm, PlayerController player)
        {
            if (IsPaintingPhase && _paintLoad >= 0.80f)
                FinalizePaintStep(gm, player);
        }
        public bool CanUseSharpener => Kind == StationKind.InspectionTray && SlottedItem != null
            && (SlottedItem.Stage >= PencilStage.Completed || (SlottedItem.Stage == PencilStage.Sanded && SlottedItem.Color == PencilColor.Natural));
        public bool IsSharpenerPhase
        {
            get
            {
                if (!CanUseSharpener) return false;
                var p = PencilRoomGameManager.Instance?.Player;
                return p != null && p.IsFocusMode && p.FocusedStation == this;
            }
        }
        public bool IsSharpenerPencilInserted => _sharpenerInserted;
        public float SharpenerProgress01 => SlottedItem != null ? SlottedItem.TipSharpness : 0f;
        public float SharpenerCrankAngleDeg => _crankAngleDeg;
        public float SharpenerStress01 => _sharpenerTipStress;
        public float SharpenerPressure01 => _pressure;
        public float SharpenerRpmDeg => _sharpenerRpmDeg;
        public float SharpenerLengthCm => SlottedItem != null ? SlottedItem.CurrentLengthCm : 18.0f;
        public string SharpenerFeelCue => _sharpenerFeelCue;
        public string GetSharpenerVisualTipLabel()
        {
            if (SlottedItem == null) return "";
            if (SlottedItem.LeadTipSnapped) return "GÃY NGÒI CHÌ — cần gọt lại!";
            if (SlottedItem.TipSharpness < 0.12f) return "Đầu phẳng (chưa gọt)";
            if (SlottedItem.TipSharpness < 0.48f) return "Mới lộ gỗ, đầu còn rất tù";
            if (SlottedItem.TipSharpness < 0.78f) return "Đầu chì hơi tù";
            if (SlottedItem.TipSharpness < 0.92f) return "Khá nhọn (chưa thật sắc)";
            if (SlottedItem.TipSymmetry < 0.80f) return "Nhọn nhưng vát gỗ hơi lệch";
            return "Mũi chì NHỌN SẮC & ĐỀU!";
        }
        public Vector3 GetSharpenerHoleWorldPos()
        {
            Transform sharpRoot = GetSharpenerRoot();
            if (sharpRoot != null)
                return sharpRoot.TransformPoint(new Vector3(0.1273f, 0.2094f, 0.3577f));
            return SlotAnchor != null ? SlotAnchor.position + Vector3.up * 0.06f : transform.position;
        }
        public Vector3 GetSharpenerCrankWorldPos()
        {
            Transform sharpRoot = GetSharpenerRoot();
            if (sharpRoot != null)
                return sharpRoot.TransformPoint(new Vector3(0.1273f, 0.2094f, -0.58f));
            return AnimatedLeverOrHead != null ? AnimatedLeverOrHead.position : transform.position;
        }
        public bool UsesFreeCursorDrag => IsViseCrankingPhase || IsGluingPhase || (IsPressingPhase && _lidDropT >= 1f) || IsKilnReadyToSet || IsKilnAutoBaking || IsPaintingPhase || IsSharpenerPhase;
        public bool IsKilnReadyToSet => Kind == StationKind.LeadKiln && SlottedItem != null && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod && !_kilnAutoBaking;
        public bool IsKilnAutoBaking => Kind == StationKind.LeadKiln && _kilnAutoBaking;
        public int KilnHeatLevel => _kilnHeatLevel;
        public int KilnTimeLevel => _kilnTimeLevel;
        public float KilnBakeProgress01 => _kilnBakeProgress;
        public bool IsStation2Kneading => Kind == StationKind.GraphiteCutter && SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && _bakeryStage == 0;
        public bool IsStation2Extruding => Kind == StationKind.GraphiteCutter && SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && _bakeryStage == 1 && _doughTransferT >= 1f;
        public float Station2KneadProgress01 => _kneadHomogeneity;
        public float Station2ExtrudeProgress01 => _rollProgress;
        public float Station2Moisture01 => _mixMoisture;
        public float Station2CrankAngleDeg => _crankAngleDeg;
        public bool IsStation2MissingWater => IsStation2Kneading && SlottedItem != null && SlottedItem.WaterScoops <= 0;

        public Vector3 GetStation2MortarWorldPos() => SlotAnchor != null ? SlotAnchor.position + Vector3.up * 0.06f : transform.position;
        public Vector3 GetStation2CrankWorldPos() => SecondaryAnimatedPart != null ? SecondaryAnimatedPart.position : transform.position + new Vector3(0.40f, 0.25f, 0.26f);
        public Vector3 GetKilnTempKnobWorldPos() => KilnTempKnob != null ? KilnTempKnob.position : transform.position + new Vector3(0.24f, 1.05f, -0.35f);
        public Vector3 GetKilnTimeKnobWorldPos() => KilnTimeKnob != null ? KilnTimeKnob.position : transform.position + new Vector3(0.42f, 1.05f, -0.35f);
        public Vector3 GetKilnDoorHandleWorldPos() => KilnTimeKnob != null ? KilnTimeKnob.position + Vector3.up * 0.21f : transform.position + new Vector3(0.42f, 1.24f, -0.35f);
        public bool IsHoldingGlueBottle => _isHoldingGlueBottle;
        public bool IsGrabbingPressHandle => _isGrabbingPressHandle;
        public float PressHandleGrabAngleDeg => _lastHandleMouseAngleDeg;
        public float PressWeight01 => (Kind == StationKind.GlueAndPress && _pressClampPending && _lidDropT >= 1f) ? _pressClampProgress : 0f;

        public Vector3 GetGlueBottleWorldPos()
        {
            if (SecondaryAnimatedPart != null)
            {
                var r = SecondaryAnimatedPart.GetComponentInChildren<Renderer>();
                if (r != null) return r.bounds.center;
                return SecondaryAnimatedPart.position;
            }
            return SlotAnchor != null ? SlotAnchor.position - transform.right * 0.42f + Vector3.up * 0.12f : transform.position;
        }

        public Vector3 GetPaintBrushWorldPos()
        {
            if (AnimatedLeverOrHead != null)
            {
                var r = AnimatedLeverOrHead.GetComponentInChildren<Renderer>();
                if (r != null) return r.bounds.center;
                return AnimatedLeverOrHead.position;
            }
            return transform.TransformPoint(new Vector3(0.30f, 0.05f, 0.07f));
        }

        public Vector3 GetPaintPotWorldPos(PencilColor color)
        {
            int idx = System.Array.IndexOf(PaintPotOrder, color);
            if (idx < 0) idx = 0;
            if (_paintPotsInitialized && idx < _paintPotLocalPos.Length)
                return transform.TransformPoint(_paintPotLocalPos[idx]);
            return transform.TransformPoint(new Vector3(-0.24f, 0.085f, 0.04f));
        }
        public float PressResistance01
        {
            get
            {
                if (!IsPressingPhase || _lidDropT < 1f) return 0f;
                if (_pressState == PressCycleState.CuringGlue || _pressState == PressCycleState.Unclamping) return 0f;
                if (_pressClampProgress < 0.48f) return 0f;
                if (_pressClampProgress < 0.66f) return Mathf.Lerp(0.05f, 0.48f, Mathf.InverseLerp(0.48f, 0.66f, _pressClampProgress));
                if (_pressClampProgress <= 0.82f) return Mathf.Lerp(0.68f, 0.90f, Mathf.InverseLerp(0.66f, 0.82f, _pressClampProgress));
                return 1f;
            }
        }

        public bool IsPlayerOnFrontWorkSide(PlayerController player)
        {
            if (player == null) return true;
            // Front working side of MainWorkbench (Station 3) is along -transform.forward (the chair side, -Z)
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            return Vector3.Dot(toPlayer, transform.forward) <= -0.25f;
        }

        public Vector3 GetPressHandleWorldPos()
        {
            if (PressScrewSpinPivot != null)
            {
                var r = PressScrewSpinPivot.GetComponentInChildren<Renderer>();
                if (r != null)
                {
                    Bounds b = r.bounds;
                    return new Vector3(b.center.x, Mathf.Lerp(b.min.y, b.max.y, 0.88f), b.center.z);
                }
                return PressScrewSpinPivot.position + Vector3.up * 0.25f;
            }
            if (AnimatedLeverOrHead != null) return AnimatedLeverOrHead.position + Vector3.up * 0.14f;
            return SlotAnchor != null ? SlotAnchor.position + Vector3.up * 0.24f : transform.position + Vector3.up * 0.30f;
        }
        public readonly List<PencilItem> TrayItems = new List<PencilItem>();
        private readonly Queue<GameObject> _curlPool = new Queue<GameObject>();

        public BenchViseController BenchVise => GetBenchVise();
        public bool IsViseCrankingPhase =>
            Kind == StationKind.ViseAndGroove && SlottedItem != null
            && ((SlottedItem.Stage == PencilStage.RawBlock && !_viseClamped)
                || (SlottedItem.Stage == PencilStage.Grooved && _viseClamped));
        public bool IsViseLooseningPhase =>
            Kind == StationKind.ViseAndGroove && SlottedItem != null && SlottedItem.Stage == PencilStage.Grooved && _viseClamped;
        public float ViseClampProgress01 => GetBenchVise() != null ? GetBenchVise().ClampProgress01 : (_viseClamped ? 1f : 0f);
        public float ViseHandleAngleDeg => GetBenchVise() != null ? GetBenchVise().CurrentHandleAngle : 0f;
        public Vector3 GetViseHandleWorldPos()
        {
            var bv = GetBenchVise();
            if (bv != null && bv.ViseHandle != null) return bv.ViseHandle.position;
            return SlotAnchor != null ? SlotAnchor.position + new Vector3(0f, -0.10f, -0.24f) : transform.position;
        }
        private bool _viseDragActive;
        private float _visePrevMouseAngle;

        public bool KeepsFocusActive =>
            SlottedItem != null && (
                (Kind == StationKind.ViseAndGroove && (SlottedItem.Stage == PencilStage.RawBlock || (SlottedItem.Stage == PencilStage.Grooved && _viseClamped) || _leadFitAnimActive))
                || (Kind == StationKind.GraphiteCutter && SlottedItem.PartKind == RawPartKind.PowderPouch)
                || (Kind == StationKind.GlueAndPress && (SlottedItem.Stage == PencilStage.LeadFitted || (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)))
                || (Kind == StationKind.TrimAndSand && (SlottedItem.Stage == PencilStage.Assembled || SlottedItem.Stage == PencilStage.Trimmed))
                || (Kind == StationKind.PaintAndFerrule && SlottedItem.Stage == PencilStage.Sanded)
                || CanUseSharpener
            );

        public bool LocksCameraWhileWorking =>
            SlottedItem != null && (
                Kind == StationKind.ViseAndGroove
                || Kind == StationKind.GraphiteCutter
                || Kind == StationKind.LeadKiln
                || Kind == StationKind.GlueAndPress
                || Kind == StationKind.TrimAndSand
                || (Kind == StationKind.PaintAndFerrule && (SlottedItem.Stage == PencilStage.Sanded || _crimpPending))
                || CanUseSharpener
            );

        // Shared & per-station tactile state
        private float _workProgress;
        private float _pressure = 0.55f;
        private float _basePressure = 0.55f;
        private float _knifePosX = 0.13f;
        private float _knifeDir = -1f;
        private float _carvePauseTimer;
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
        private BenchViseController _benchVise;
        private BenchViseController GetBenchVise() => _benchVise != null ? _benchVise : (_benchVise = GetComponentInChildren<BenchViseController>(true));
        private bool _activelyCuttingWood;
        private float _knifePosZ;
        private float _curlAccum;
        private Vector3 _baseSecondaryPos;
        private bool _capturedSecondaryOrigin;

        private float _mixGraphiteRatio = 0.60f;
        private float _mixMoisture = 0.50f;
        private float _kneadHomogeneity;
        private int _bakeryStage; // 0 = Knead dough in bowl, 1 = Roll rod with rolling pin on board
        private float _rollProgress;
        private float _rollPinPhase;
        private float _rollPinOffsetZ;
        private float _rollDropT;
        private float _doughTransferT = 1f;
        private bool _doughLandedFxPlayed;

        private bool _kilnAutoBaking;
        private bool _kilnExtractActive;
        private float _kilnTraySlideT;
        private bool _kilnExtractIdeal;
        private float _kilnBakeDurationSec = 18f;
        private float _kilnBakeElapsed;
        private float _kilnInTargetZoneSec;
        private float _kilnOverheatSec;
        private bool _kilnInsertingWithAnim;
        private bool _kilnExtractingWithAnim;
        private float _waterPourSoundTimer;
        private Transform _bowlWaterDiscTr;
        private Material _bowlWaterDiscMat;

        private bool _leadFitAnimActive;
        private float _leadFitAnimT;
        private bool _leadFitSnapped;
        private bool _leadFitBadGroove;
        private float _pestleAngle;
        private float _pestlePlunge;

        private bool _kilnDoorClosed;
        private float _kilnTempC = 220f;
        private float _kilnPower = 0.35f;
        private float _kilnBakeProgress;
        private float _kilnOverheat;
        private int _kilnHeatLevel = 1; // 1 = Thấp (7:30, 0°), 2 = Vừa (12:00, -135° CW), 3 = Cao (4:30, -270° CW)
        private int _kilnTimeLevel = 1; // 1 = Ngắn 3s (7:30, 0°), 2 = Vừa 4s (12:00, -135° CW), 3 = Dài 6s (4:30, -270° CW)
        private float _kilnTempAngleZ;
        private float _kilnTimeAngleZ;
        private int _kilnDoorTweenState = -1; // -1 = uninit, 0 = open, 1 = closed (drives Ease.OutCubic DOLocalRotate)
        private int _supplyScoopCount;
        private PencilItem _catchTrayItem; // Holds extruded unfired lead rods on the ceramic tray
        private Transform _currentExtrudingCore;
        private float _extrudeProgress;
        private int _extrudedRodsInBatch;
        private float _extruderShakeCooldown;
        private bool _kilnDoneBellPlayed;

        private float _glueLevel;
        private float _glueCoverage;
        private float _glueNozzleX;
        private float _glueNozzleZ;
        private int _glueSegMask;
        private bool _isHoldingGlueBottle;
        private bool _isSqueezingGlue;
        private bool _isSqueezingInAir;
        private float _glueStream01;
        private float _glueGravityShift;
        private float _glueBottleFillVisual = 0.78f;
        private float _glueStreamLagX;
        private float _glueStreamLagZ;
        private bool _glueLagInitialized;
        private Transform _glueStreamTr;
        private Mesh _glueStreamMesh;
        private Vector3[] _glueStreamVerts;
        private Transform _glueTipBeadTr;
        private Transform _glueImpactMoundTr;
        private Transform _glueInteriorTr;
        private Transform _glueInteriorCapTr;
        private Material _matGlossyGlue;
        private Vector3 _glueRestLocalPos;
        private Quaternion _glueRestLocalRot = Quaternion.identity;
        private Vector3 _glueWorkBaseLocalPos;
        private bool _glueAnchorsInitialized;
        private enum PressCycleState
        {
            None = 0,
            Tightening = 1,
            CuringGlue = 2,
            Unclamping = 3
        }

        private bool _pressClampPending;
        private PressCycleState _pressState = PressCycleState.None;
        private float _pressClampProgress;
        private float _pressLockedForce;
        private float _pressCureProgress;
        private const float PressCureDurationSec = 5.0f;
        private float _pressVisualProgress;
        private float _pressHoldImpactTimer;
        private float _autoClampTimer;
        private float _pressRumbleAmp;
        private bool _isGrabbingPressHandle;
        private float _lastHandleMouseAngleDeg;
        private bool _pressHeavyCuePlayed;
        private bool _pressCrackWarnPlayed;
        private float _lidDropT = 1f;
        private bool _lidDroppedFx;
        private bool _pressWasHeld;

        private float _rollAngleDeg;
        private int _sectorMask;
        private float _sandSlideX;
        private bool _latheEngaged;
        private bool _sanderMotorOn;
        private float _sanderRpm01;
        private float _idleSpotTime;
        private float _sandTotalLoad;

        private float _paintLoad;
        private float _paintFlow = 0.80f;
        private float _brushSweepX;
        private float _dipAnimTimer;
        private bool _isHoldingPaintBrush;
        private float _brushInkAmount;
        private Color _activeBrushColor = new Color(0.97f, 0.78f, 0.14f);
        private int _brushSizeMode; // 0 = Wide, 1 = Fine, 2 = Ultra-Fine
        private bool _brushUsingMixedColor;
        private bool _usedCustomMixedPaint;
        private float _paintedSpiralTravel;
        private int _paintDripCount;
        private float _paintDripCooldown;
        private Vector3 _brushCursorLocalPos;
        private float _brushVelX;
        private float _brushPress01;
        private bool _brushDippingNow;
        private int _brushDipPotIdx = -1;
        private Vector3 _brushActionLocalPos;
        private int _brushActionMode; // 0 = none, 1 = can dip, 2 = mix bay, 3 = rinse well, 4 = wipe pad
        private float _brushDryWarnCooldown;
        private bool _paintBrushInitialized;
        private bool _paintPotsInitialized;
        private bool _paintZonesReady;
        private Vector3 _mixBayLocalPos;
        private Vector3 _rinseWellLocalPos;
        private Vector3 _wipePadLocalPos;
        private string _hoveredPaintZoneLabel = "";
        private Vector3 _hoveredPaintZoneWorldPos;

        // #1 Mixing Bay visual state
        private bool _hasMixedPaint;
        private int _mixedColorCount;
        private bool _isMixMuddy;
        private bool _mixSessionActive;
        private float _mixHoldRatio;
        private Color _mixBaseColor = Color.white;
        private Color _mixIncomingColor = Color.white;
        private Color _mixedPaintColor = new Color(0.55f, 0.32f, 0.48f);
        private Color _mixedPrevColor = new Color(0.84f, 0.22f, 0.20f);
        private float _mixSwirlPhase;
        private Transform _mixPuddleTr;
        private Material _mixPuddleMat;
        private Texture2D _mixPuddleTex;
        private Color32[] _mixPuddlePixels;

        // #2 Rinse Water Well & Wipe Sponge Pad visual state
        private Color _rinseWaterColor = new Color(0.70f, 0.88f, 0.94f, 0.56f);
        private float _rinseWaterMurkiness;
        private Material _rinseWaterMat;
        private Texture2D _wipePadTex;
        private Color32[] _wipePadPixels;
        private Transform _overloadDropTr;
        private Material _overloadDropMat;

        private Color _lastBristleTexRgb = Color.clear;
        private readonly Vector3[] _paintPotLocalPos = new Vector3[6];
        private static readonly PencilColor[] PaintPotOrder =
        {
            PencilColor.Yellow, PencilColor.Red, PencilColor.White,
            PencilColor.Green,  PencilColor.Teal, PencilColor.Black
        };
        private Vector3 _paintBrushRestLocalPos = new Vector3(0.30f, 0.032f, 0.02f);
        private Quaternion _paintBrushRestLocalRot = Quaternion.Euler(0f, -12f, -82f);
        private Transform _brushBristlesTransform;
        private Vector3 _brushBristlesBaseScale = Vector3.one;
        private Mesh _softBristleMesh;
        private Vector3[] _softBristleRestVerts;
        private Vector3[] _softBristleLiveVerts;
        private float[] _softBristleT;
        private float _softBristleLen = 0.022f;
        private float _bristleBendX;
        private float _bristleBendZ;
        private float _lastBrushLocX;
        private float _lastBrushLocZ;
        private Material _brushBristleMat;
        private Texture2D _brushBristleTex;
        private Color32[] _brushBristlePixels;
        private float _lastBristleTexInk = -1f;
        private Transform _paintRippleRing;
        private Material _paintRippleMat;
        private float _paintRippleT = 1f;
        private Color _paintRippleColor = Color.yellow;
        private bool _crimpPending;
        private float _crimpPos;
        private float _crankAngleDeg;

        // Station 6 interactive cast-iron PencilSharpener.glb state (realistic free-form insert / crank / pull-out inspect!)
        private bool _sharpenerInserted;
        private float _sharpenerInsertT;
        private bool _sharpenerDragActive;
        private float _sharpenerPrevMouseAngle;
        private float _sharpenerVibeTimer;
        private float _sharpenerTipStress;
        private float _sharpenerRpmDeg;
        private float _sharpenerInspectRoll;
        private string _sharpenerFeelCue = "";
        private int _sharpenerBaseIntactness;
        private int _sharpenerBaseLength;
        private int _sharpenerBaseSmoothness;
        private bool _sharpenerBaseCaptured;
        private Transform _sharpenerRootCache;
        private Vector3 _sharpenerTrayBaseLocalPos;
        private bool _sharpenerTrayCaptured;

        private Transform GetSharpenerRoot()
        {
            if (_sharpenerRootCache == null)
                _sharpenerRootCache = transform.Find("SM_Station6_PencilSharpener");
            return _sharpenerRootCache;
        }

        private PencilColor _selectedPaint = PencilColor.Yellow;
        private GraphiteGrade _selectedGrade = GraphiteGrade.HB;
        private float _machineTimer;
        private string _liveWarning = "";
        private float _warningTimer;
        private Vector3 _baseToolLocalPos;
        private Quaternion _baseToolLocalRot;
        private bool _capturedToolOrigin;
        private Quaternion _baseScrewLocalRot = Quaternion.identity;
        private bool _capturedScrewOrigin;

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
            if (Kind == StationKind.GlueAndPress && SecondaryAnimatedPart != null && !_glueAnchorsInitialized)
            {
                Vector3 slotPos = SlotAnchor != null ? SlotAnchor.localPosition : new Vector3(0f, 0.05f, 0.02f);
                // Bottle sits upright on the workbench to the front-left of the glue press (total height = 0.140 local = 0.24m world)
                _glueRestLocalPos = new Vector3(slotPos.x - 0.27f, 0.140f, slotPos.z - 0.09f);
                _glueRestLocalRot = Quaternion.Euler(180f, 0f, 0f);
                _glueWorkBaseLocalPos = new Vector3(slotPos.x, slotPos.y + 0.036f, slotPos.z);
                _glueAnchorsInitialized = true;
                SecondaryAnimatedPart.gameObject.SetActive(true);
                SecondaryAnimatedPart.localPosition = _glueRestLocalPos;
                SecondaryAnimatedPart.localRotation = _glueRestLocalRot;
                SecondaryAnimatedPart.localScale = Vector3.one;
                EnsureGlueStreamVisuals();
            }
            if (PressScrewSpinPivot != null && !_capturedScrewOrigin)
            {
                _baseScrewLocalRot = PressScrewSpinPivot.localRotation;
                _capturedScrewOrigin = true;
            }
            if (Kind == StationKind.PaintAndFerrule && !_paintBrushInitialized)
                EnsurePaintBrushSetup();
        }


        private const int GlueStreamRings = 14;
        private const int GlueStreamRad = 12;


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
                    UIManager.GetOrCreate().ShowSubtitle("\"Tôi đã làm việc này trước ông.\"", 4.2f, "MÁY CẮT RÃNH");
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
            if (Kind == StationKind.LeadKiln && SlottedItem != null)
            {
                if (_kilnInsertingWithAnim || _kilnExtractingWithAnim)
                    return null;

                if (_kilnAutoBaking && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
                {
                    int pct = Mathf.RoundToInt(_kilnBakeProgress * 100f);
                    int rem = Mathf.CeilToInt(Mathf.Max(0f, _kilnBakeDurationSec - _kilnBakeElapsed));
                    UIManager.GetOrCreate().ShowNotification($"Lò đang nung ({pct}% — còn {rem}s)! Chờ chuông báo chín xong rồi mới lấy khay.", ToastType.Warning);
                    return null;
                }

                // Stage 4: Must wear Heat-Resistant Gloves to extract hot lead tray from furnace!
                if (gm != null && gm.Player != null && !gm.Player.IsWearingHeatGloves)
                {
                    FurnaceController.TriggerBurnHazard(gm.Player, "BỎNG TAY! Hãy đeo Bao tay chống nóng đặt trên góc bàn inox trước khi lấy khay chì nóng!");
                    return null;
                }

                var fCtrl = GetComponentInChildren<FurnaceController>(true);
                if (fCtrl != null)
                {
                    if (fCtrl.IsAnimating) return null;
                    _kilnExtractingWithAnim = true;
                    var trayItem = SlottedItem;
                    fCtrl.StartChainedTrayExtract(trayItem.transform, SlotAnchor, () =>
                    {
                        _kilnExtractingWithAnim = false;
                        if (SlottedItem == trayItem) SlottedItem = null;
                        ResetMiniState();
                        trayItem.IsKneadingInBowl = false;
                        trayItem.IsLatheRounding = false;
                        trayItem.IsLivePainting = false;
                        trayItem.RefreshVisuals();
                        if (gm != null && gm.Player != null)
                            gm.Player.GrabItem(trayItem, HandActionAnimType.ReachGrab);
                        UIManager.GetOrCreate().ShowNotification($"Đã lấy khay Ruột Chì {trayItem.Grade} đã nung ra khỏi lò!", ToastType.Success, 3.0f);
                    });
                    return null;
                }
            }
            if (Kind == StationKind.LeadKiln && _kilnExtractActive && _kilnTraySlideT < 0.85f)
            {
                gm.NotifyToast("Đang mở cửa trượt lõi chì ra ngoài & hạ nhiệt — chờ một chút kẻo bỏng!", new Color(0.96f, 0.65f, 0.28f));
                return null;
            }
            if (SlottedItem != null)
            {
                if (Kind == StationKind.GlueAndPress && _pressClampPending)
                {
                    string msg;
                    if (_pressState == PressCycleState.CuringGlue)
                        msg = $"Keo đang kẹp chờ khô ({Mathf.RoundToInt(_pressCureProgress * 100)}%) — đợi khô xong rồi vào Trạm 3 [F / LMB] xoay ngược mở kẹp!";
                    else if (_pressState == PressCycleState.Unclamping)
                        msg = !IsPlayerOnFrontWorkSide(gm.Player)
                            ? "Keo đã khô nhưng kẹp vẫn đang khóa! Ra MẶT TRƯỚC BÀN bấm [F / LMB] xoay NGƯỢC tay cầm mở kẹp!"
                            : "Keo đã khô! Bấm [F / Chuột trái] nắm tay cầm xoay NGƯỢC chiều kim đồng hồ để mở kẹp ra trước khi lấy!";
                    else
                        msg = !IsPlayerOnFrontWorkSide(gm.Player)
                            ? "2 nửa gỗ CHƯA ÉP! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) quay tay cầm máy ép trước khi lấy!"
                            : "Chưa ép & khóa kẹp! Bấm [F / Chuột trái] xoay tay cầm xuống rồi bấm [Space] khóa kẹp cho keo khô!";
                    gm.NotifyToast(msg, new Color(0.96f, 0.72f, 0.25f));
                    return null;
                }
                if (Kind == StationKind.ViseAndGroove && _viseClamped)
                {
                    gm.NotifyToast("Phôi gỗ vẫn đang bị kẹp chặt! Bấm [F / Chuột trái] vặn nới lỏng ê-tô trước khi nhấc ra!", new Color(0.96f, 0.72f, 0.25f));
                    PencilRoomAudio.Instance?.PlayCrackError();
                    return null;
                }
                var outItem = SlottedItem;
                outItem.IsKneadingInBowl = false;
                outItem.IsLatheRounding = false;
                outItem.IsLivePainting = false;
                outItem.RefreshVisuals();
                SlottedItem = null;
                ResetMiniState();
                return outItem;
            }

            if (Kind == StationKind.GraphiteCutter && _catchTrayItem != null)
            {
                var tray = _catchTrayItem;
                _catchTrayItem = null;
                tray.IsKneadingInBowl = false;
                tray.RefreshVisuals();
                return tray;
            }

            if (Kind == StationKind.DeliveryHatch && TrayItems.Count > 0)
            {
                int last = TrayItems.Count - 1;
                var item = TrayItems[last];
                TrayItems.RemoveAt(last);
                return item;
            }

            if (Kind == StationKind.RedTapeDrawer) { gm.InteractArchiveDiary(transform.position); return null; }
            if (Kind == StationKind.ArchiveBreakerKey) { gm.CollectArchiveBreakerKey(gameObject); return null; }
            if (Kind == StationKind.ArchiveFile06) { gm.CollectArchiveFile06(gameObject); return null; }
            if (Kind == StationKind.ArchiveEmotionSlot) { gm.InspectArchiveEmotionShelf(); return null; }
            if (Kind == StationKind.ArchiveHideSpot) { gm.ToggleArchiveHideSpot(transform.position); return null; }
            if (Kind == StationKind.ChaseGlueObstacle) { gm.TriggerChaseGlueSpill(gameObject); return null; }
            if (Kind == StationKind.ChaseGraphiteObstacle) { gm.TriggerChaseGraphiteThrow(gameObject); return null; }
            if (Kind == StationKind.BasementBadge06) { gm.InspectBasementBadge06(); return null; }
            if (Kind == StationKind.BasementChainedSon) { gm.InteractBasementSon(); return null; }
            if (Kind == StationKind.BasementExitDoor) { gm.TryUseBasementExitDoor(); return null; }
            if (Kind == StationKind.SupplyWood) return gm.SpawnItem(RawPartKind.PencilWorkpiece, SlotAnchor.position + Vector3.up * 0.2f);
            if (Kind == StationKind.SupplyGraphite)
            {
                PlaySupplyScoopFeedback(gm, new Color(0.16f, 0.16f, 0.19f), 0.35f);
                var pouch = gm.SpawnItem(RawPartKind.PowderPouch, SlotAnchor.position + Vector3.up * 0.2f);
                pouch.Grade = GraphiteGrade.HB;
                pouch.GraphiteScoops = 1;
                pouch.ClayScoops = 0;
                pouch.GraphiteRatio = 0.85f;
                pouch.MixMoisture = 0.56f;
                pouch.MixHomogeneity = 0f;
                pouch.RefreshVisuals();
                return pouch;
            }
            if (Kind == StationKind.SupplyClay)
            {
                PlaySupplyScoopFeedback(gm, new Color(0.92f, 0.90f, 0.84f), 0.38f);
                var pouch = gm.SpawnItem(RawPartKind.PowderPouch, SlotAnchor.position + Vector3.up * 0.2f);
                pouch.Grade = GraphiteGrade.HB;
                pouch.GraphiteScoops = 0;
                pouch.ClayScoops = 1;
                pouch.WaterScoops = 0;
                pouch.GraphiteRatio = 0.20f;
                pouch.MixMoisture = 0.18f;
                pouch.MixHomogeneity = 0f;
                pouch.RefreshVisuals();
                return pouch;
            }
            if (Kind == StationKind.SupplyWater)
            {
                PlaySupplyScoopFeedback(gm, new Color(0.72f, 0.92f, 0.98f), 0.92f);
                var capAnim = GetComponentInChildren<WaterCanCapAnimator>(true);
                if (capAnim != null) capAnim.PlayOpenCapAnimation();
                var wsTr = transform.Find("Water_Surface");
                var wsMr = wsTr != null ? wsTr.GetComponent<Renderer>() : null;
                if (wsMr != null && wsMr.material != null && wsMr.material.HasProperty("_DipTime"))
                {
                    wsMr.material.SetFloat("_DipTime", Time.time);
                    wsMr.material.SetFloat("_DipStrength", 1.15f);
                }
                var pouch = gm.SpawnItem(RawPartKind.PowderPouch, SlotAnchor.position + Vector3.up * 0.2f);
                pouch.Grade = GraphiteGrade.HB;
                pouch.GraphiteScoops = 0;
                pouch.ClayScoops = 0;
                pouch.WaterScoops = 1;
                pouch.GraphiteRatio = 0.50f;
                pouch.MixMoisture = 0.90f;
                pouch.MixHomogeneity = 0f;
                pouch.RefreshVisuals();
                return pouch;
            }
            if (Kind == StationKind.SupplyFerrule) return gm.SpawnItem(RawPartKind.FerruleKit, SlotAnchor.position + Vector3.up * 0.2f);
            if (Kind == StationKind.SealedBox7)
            {
                if (gm.Profile.Day < 7)
                {
                    UIManager.GetOrCreate().ShowSubtitle("Hộp Graphite #07 đang niêm phong băng đen: \"ÂN HẬN — ĐANG XỬ LÝ. ĐỪNG MỞ.\"", 4.2f, "#07");
                    return null;
                }
                // Day 7 FINAL script: Box #07 holds special moist graphite powder locking your remorse/memory -> must knead, roll, kiln-bake & craft!
                var pouch7 = gm.SpawnItem(RawPartKind.PowderPouch, SlotAnchor.position + Vector3.up * 0.2f);
                pouch7.Grade = GraphiteGrade.B4;
                pouch7.GraphiteScoops = 3;
                pouch7.ClayScoops = 1;
                pouch7.WaterScoops = 1;
                pouch7.GraphiteRatio = 0.81f;
                pouch7.MixMoisture = 0.62f;
                pouch7.MixHomogeneity = 0f;
                pouch7.IsFromBox7 = true;
                pouch7.HasResidualMemory = true;
                pouch7.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayMemoryEcho(PencilColor.Black, false);
                UIManager.GetOrCreate().ShowSubtitle("Bột than chì ẩm #07 — nỗi ân hận của chính mình đang bị khóa bên trong... Đem nhào, nung lò và hoàn thiện cây bút #07.", 4.8f, "#07");
                return pouch7;
            }
            if (Kind == StationKind.RedTapeDrawer)
            {
                gm.PlayOwnRecordingTapeDay6();
                return null;
            }

            return null;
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
            ProcessStationInput(player, gm, SlotAnchor != null ? SlotAnchor.position : transform.position, mouseDelta, 0f, 0f, true, justPressed, false, false, false, false, false, dt);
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
            bool rmbDown,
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
                gm.InteractArchiveDiary(transform.position);
                return;
            }
            if (Kind == StationKind.ArchiveBreakerKey && lmbDown)
            {
                gm.CollectArchiveBreakerKey(gameObject);
                return;
            }
            if (Kind == StationKind.ArchiveFile06 && lmbDown)
            {
                gm.CollectArchiveFile06(gameObject);
                return;
            }
            if (Kind == StationKind.ArchiveEmotionSlot && lmbDown)
            {
                gm.InspectArchiveEmotionShelf();
                return;
            }
            if (Kind == StationKind.ArchiveHideSpot && lmbDown)
            {
                gm.ToggleArchiveHideSpot(transform.position);
                return;
            }
            if (Kind == StationKind.ChaseGlueObstacle && lmbDown)
            {
                gm.TriggerChaseGlueSpill(gameObject);
                return;
            }
            if (Kind == StationKind.ChaseGraphiteObstacle && lmbDown)
            {
                gm.TriggerChaseGraphiteThrow(gameObject);
                return;
            }
            if (Kind == StationKind.BasementBadge06 && lmbDown)
            {
                gm.InspectBasementBadge06();
                return;
            }
            if (Kind == StationKind.BasementChainedSon && lmbDown && gm.HasSnappedPencil07)
            {
                gm.InteractBasementSon();
                return;
            }
            if (Kind == StationKind.BasementExitDoor && lmbDown && gm.HasSnappedPencil07)
            {
                gm.TryUseBasementExitDoor();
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
                    StepKneadAndMix(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, rmbHeld, rmbDown, spaceDown, dt);
                    break;
                case StationKind.LeadKiln:
                    StepLeadKiln(gm, player, scrollSteps, lmbHeld, lmbDown, spaceDown, dt);
                    break;
                case StationKind.GlueAndPress:
                    StepGlueAndPress(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, lmbUp, rmbHeld, rmbDown, spaceDown, dt);
                    break;
                case StationKind.TrimAndSand:
                    StepTrimAndSand(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, rmbHeld, dt);
                    break;
                case StationKind.PaintAndFerrule:
                    StepPaintAndFerrule(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, lmbUp, rmbHeld, spaceDown, dt);
                    break;
                case StationKind.InspectionTray:
                    StepInspectionSharpener(gm, player, mouseDelta, scrollSteps, rotateAxis, lmbHeld, lmbDown, rmbHeld, rmbDown, spaceDown, dt);
                    break;
            }
        }


        private static Material _urpParticleMat;


    }
}


