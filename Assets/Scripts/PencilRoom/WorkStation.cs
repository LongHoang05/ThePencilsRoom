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
    public class WorkStation : MonoBehaviour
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

        private void EnsurePaintBrushSetup()
        {
            _paintBrushInitialized = true;
            Shader litShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // 0 & 1. New metallic PaintTrayGroup + 6 individual PaintCan cans!
            // Reference layout (Image 2): angled left (-108 deg), 6 paint cans across top, Mixing Bay bottom-left, Rinse & Wipe bottom-right!
            var trayGroup = transform.Find("PaintTrayGroup");
            if (trayGroup != null)
            {
                trayGroup.localPosition = new Vector3(-0.20f, 0.008f, 0.02f);
                trayGroup.localRotation = Quaternion.Euler(0f, -108f, 0f);
                if (SlotAnchor != null)
                    SlotAnchor.localPosition = new Vector3(0.14f, 0.068f, 0.06f);
                SetupUsedMetallicPaintCans(trayGroup, litShader);
            }
            else
            {
                // Legacy scene fallback (before running "The Pencil Room -> Build Underground Workshop Scene")
                var trayTr = transform.Find("SM_Station_PaintTray");
                if (trayTr != null)
                {
                    trayTr.localPosition = new Vector3(-0.20f, 0.02f, 0.10f);
                    trayTr.localRotation = Quaternion.Euler(0f, -52f, 0f);
                    var trayRs = trayTr.GetComponentsInChildren<Renderer>(true);
                    if (trayRs.Length > 0)
                    {
                        Bounds tb = trayRs[0].bounds;
                        for (int i = 1; i < trayRs.Length; i++) tb.Encapsulate(trayRs[i].bounds);
                        float curMaxWorld = Mathf.Max(0.001f, tb.size.x, tb.size.y, tb.size.z);
                        float targetWorld = 0.35f * transform.lossyScale.x;
                        if (Mathf.Abs(curMaxWorld - targetWorld) > 0.02f)
                            trayTr.localScale *= (targetWorld / curMaxWorld);
                    }
                }
                if (SlotAnchor != null)
                    SlotAnchor.localPosition = new Vector3(0.06f, 0.062f, 0.04f);

                _paintPotLocalPos[0] = new Vector3(-0.26f, 0.085f, -0.01f);
                _paintPotLocalPos[1] = new Vector3(-0.22f, 0.085f, 0.06f);
                _paintPotLocalPos[2] = new Vector3(-0.17f, 0.085f, 0.13f);
                _paintPotLocalPos[3] = new Vector3(-0.12f, 0.085f, 0.20f);

                var mfs = GetComponentsInChildren<MeshFilter>(true);
                foreach (var mf in mfs)
                {
                    if (mf == null || mf.sharedMesh == null) continue;
                    var mr = mf.GetComponent<MeshRenderer>();
                    if (mr == null || mr.sharedMaterials == null) continue;
                    var mats = mr.sharedMaterials;
                    var mesh = mf.sharedMesh;
                    if (!mesh.isReadable) continue;

                    var verts = mesh.vertices;
                    for (int s = 0; s < mats.Length && s < mesh.subMeshCount; s++)
                    {
                        if (mats[s] == null) continue;
                        string mn = mats[s].name;
                        int potIdx = -1;
                        if (mn.Contains("PotYellow")) potIdx = 0;
                        else if (mn.Contains("PotRed")) potIdx = 1;
                        else if (mn.Contains("PotBlack")) potIdx = 2;
                        else if (mn.Contains("PotTeal")) potIdx = 3;
                        if (potIdx < 0) continue;

                        var tris = mesh.GetTriangles(s);
                        if (tris == null || tris.Length == 0) continue;
                        Vector3 minV = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
                        Vector3 maxV = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                        for (int t = 0; t < tris.Length; t++)
                        {
                            Vector3 v = verts[tris[t]];
                            if (v.x < minV.x) minV.x = v.x;
                            if (v.y < minV.y) minV.y = v.y;
                            if (v.z < minV.z) minV.z = v.z;
                            if (v.x > maxV.x) maxV.x = v.x;
                            if (v.y > maxV.y) maxV.y = v.y;
                            if (v.z > maxV.z) maxV.z = v.z;
                        }
                        Vector3 topCenterMesh = new Vector3((minV.x + maxV.x) * 0.5f, maxV.y, (minV.z + maxV.z) * 0.5f);
                        Vector3 worldTop = mf.transform.TransformPoint(topCenterMesh);
                        _paintPotLocalPos[potIdx] = transform.InverseTransformPoint(worldTop);
                        _paintPotsInitialized = true;
                    }
                }
                if (!_paintPotsInitialized)
                    _paintPotsInitialized = true;
            }

            // 2. Normalize SM_Tool_PaintBrush inside AnimatedLeverOrHead so bristle tip sits at exact local (0,0,0)!
            if (AnimatedLeverOrHead == null) return;

            _paintBrushRestLocalPos = new Vector3(0.33f, 0.032f, 0.03f);
            _paintBrushRestLocalRot = Quaternion.Euler(0f, -12f, -82f);
            _baseToolLocalPos = _paintBrushRestLocalPos;
            _baseToolLocalRot = _paintBrushRestLocalRot;
            _capturedToolOrigin = true;

            // Reset pivot temporarily to identity so world-bounds normalization is exact
            AnimatedLeverOrHead.localPosition = Vector3.zero;
            AnimatedLeverOrHead.localRotation = Quaternion.identity;
            AnimatedLeverOrHead.localScale = Vector3.one;

            if (AnimatedLeverOrHead.childCount > 0)
            {
                Transform holder = AnimatedLeverOrHead.GetChild(0);
                holder.localPosition = Vector3.zero;
                holder.localRotation = Quaternion.identity;
                holder.localScale = Vector3.one;

                var rs = holder.GetComponentsInChildren<Renderer>(true);
                if (rs.Length > 0)
                {
                    Bounds wb = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) wb.Encapsulate(rs[i].bounds);
                    Vector3 localMin = AnimatedLeverOrHead.InverseTransformPoint(wb.min);
                    Vector3 localMax = AnimatedLeverOrHead.InverseTransformPoint(wb.max);
                    Vector3 localSize = new Vector3(
                        Mathf.Abs(localMax.x - localMin.x),
                        Mathf.Abs(localMax.y - localMin.y),
                        Mathf.Abs(localMax.z - localMin.z));
                    float maxDim = Mathf.Max(0.001f, localSize.x, localSize.y, localSize.z);
                    float targetLen = 0.165f;
                    float sc = targetLen / maxDim;
                    holder.localScale = Vector3.one * sc;

                    // Recompute after scaling and snap bristle tip (min.y) cleanly to local (0,0,0)
                    Bounds sb = rs[0].bounds;
                    for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
                    Vector3 cLoc = AnimatedLeverOrHead.InverseTransformPoint(sb.center);
                    float minYLoc = AnimatedLeverOrHead.InverseTransformPoint(new Vector3(sb.center.x, sb.min.y, sb.center.z)).y;
                    holder.localPosition += new Vector3(-cLoc.x, -minYLoc, -cLoc.z);

                    // Polish handle & replace flat stubby GLB bristle cylinder with a sculpted, bendable soft artist bristle tuft!
                    float ferruleBottomY = 0.0115f;
                    float ferruleRadius = 0.0062f;

                    foreach (var r in rs)
                    {
                        if (r == null) continue;
                        string rn = r.name;
                        if (rn.Contains("Bristle") || (r.sharedMaterial != null && r.sharedMaterial.name.Contains("BrushTip")))
                        {
                            // Measure exact ferrule junction from the original bristle mesh, then hide the rigid stubby cylinder
                            Bounds brb = r.bounds;
                            Vector3 bTopLoc = AnimatedLeverOrHead.InverseTransformPoint(new Vector3(brb.center.x, brb.max.y, brb.center.z));
                            Vector3 bMinLoc = AnimatedLeverOrHead.InverseTransformPoint(brb.min);
                            Vector3 bMaxLoc = AnimatedLeverOrHead.InverseTransformPoint(brb.max);
                            ferruleBottomY = Mathf.Max(0.008f, bTopLoc.y);
                            ferruleRadius = Mathf.Clamp(Mathf.Abs(bMaxLoc.x - bMinLoc.x) * 0.44f, 0.0045f, 0.0085f);
                            r.enabled = false;
                        }
                        else
                        {
                            var instMat = new Material(r.sharedMaterial);
                            r.sharedMaterial = instMat;
                            // Matte vintage workshop wood handle (not shiny plastic!)
                            SetGlbRoughness(instMat, 0.80f);
                            if (instMat.HasProperty("metallicFactor")) instMat.SetFloat("metallicFactor", 0f);
                            if (instMat.HasProperty("_Metallic")) instMat.SetFloat("_Metallic", 0f);
                        }
                    }

                    // Lift handle slightly so our sculpted soft bristles have natural artist-brush length (~2.3cm local)
                    // while keeping the very tip of the soft bristles anchored cleanly at local (0, 0, 0)!
                    _softBristleLen = 0.023f;
                    float liftDelta = _softBristleLen - ferruleBottomY;
                    holder.localPosition += new Vector3(0f, liftDelta, 0f);

                    BuildSoftBendableBristles(litShader, _softBristleLen, ferruleRadius);
                }
            }

            // 3. Create paint surface ripple ring for realistic dipping feedback on the 4 pots
            Shader ripShader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var ripGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ripGo.name = "PaintPotRippleRing";
            Destroy(ripGo.GetComponent<Collider>());
            ripGo.transform.SetParent(transform, false);
            ripGo.transform.localScale = Vector3.zero;
            _paintRippleMat = new Material(ripShader);
            if (_paintRippleMat.HasProperty("_Surface")) _paintRippleMat.SetFloat("_Surface", 1f);
            if (_paintRippleMat.HasProperty("_Smoothness")) _paintRippleMat.SetFloat("_Smoothness", 0.95f);
            _paintRippleMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            _paintRippleMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            _paintRippleMat.SetInt("_ZWrite", 0);
            _paintRippleMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _paintRippleMat.renderQueue = 3000;
            ripGo.GetComponent<Renderer>().sharedMaterial = _paintRippleMat;
            ripGo.SetActive(false);
            _paintRippleRing = ripGo.transform;

            // Place brush in resting pose on workbench
            AnimatedLeverOrHead.localPosition = _paintBrushRestLocalPos;
            AnimatedLeverOrHead.localRotation = _paintBrushRestLocalRot;
            UpdatePaintBrushTipVisuals();
        }

        private void SetupUsedMetallicPaintCans(Transform trayGroup, Shader litShader)
        {
            // 1. Upgrade metal PaintTray sheen (bright brushed steel workshop tray — metallic 0.58 avoids going black in dark room!)
            var trayMeshRoot = trayGroup.Find("SM_Station_PaintTray");
            if (trayMeshRoot != null)
            {
                foreach (var r in trayMeshRoot.GetComponentsInChildren<Renderer>(true))
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    var tMat = new Material(r.sharedMaterial);
                    r.sharedMaterial = tMat;
                    SetGlbMetallicAndRoughness(tMat, 0.58f, 0.36f);
                }
            }

            string[] canNames =
            {
                "PaintCan_Yellow", "PaintCan_Red", "PaintCan_White",
                "PaintCan_Green",  "PaintCan_Teal", "PaintCan_Black"
            };
            int[] seeds = { 13, 37, 59, 71, 109, 149 };

            // Exact laser-measured inner bay slots for the 6 chunky cans inside SM_Station_PaintTray (X: 0.016..0.126, Z: -0.084..0.084, floor Y=0.005)
            Vector3[] exactCanSlots =
            {
                new Vector3(0.0435f, 0.006f,  0.0555f),
                new Vector3(0.0985f, 0.006f,  0.0555f),
                new Vector3(0.0435f, 0.006f,  0.0000f),
                new Vector3(0.0985f, 0.006f,  0.0000f),
                new Vector3(0.0435f, 0.006f, -0.0555f),
                new Vector3(0.0985f, 0.006f, -0.0555f)
            };

            for (int i = 0; i < canNames.Length; i++)
            {
                var canTr = trayGroup.Find(canNames[i]);
                if (canTr == null && i == 2) canTr = trayGroup.Find("PaintCan_Orange"); // Works immediately before scene rebuild!
                if (canTr == null) continue;

                // Enforce exact snug non-clipping position & target chunky radius (0.0244 = max safe fit inside 0.110 bay!)
                canTr.localPosition = exactCanSlots[i];

                Color paintCol = PencilItem.GetUnityColor(PaintPotOrder[i]);
                float canH = 0.056f;
                float canR = 0.0244f;

                // Measure EXACT unrotated cylinder height & radius from Mesh.bounds (NEVER rotated world AABB which inflates by sqrt(2)!)
                var canMf = canTr.GetComponentInChildren<MeshFilter>(true);
                if (canMf != null && canMf.sharedMesh != null)
                {
                    Bounds mb = canMf.sharedMesh.bounds;
                    float relScaleY = Mathf.Abs(canMf.transform.lossyScale.y) / Mathf.Max(0.0001f, Mathf.Abs(canTr.lossyScale.y));
                    float relScaleX = Mathf.Abs(canMf.transform.lossyScale.x) / Mathf.Max(0.0001f, Mathf.Abs(canTr.lossyScale.x));
                    float rawR = mb.size.x * relScaleX * 0.5f;
                    if (rawR > 0.001f && Mathf.Abs(rawR - 0.0244f) > 0.0005f)
                    {
                        float factor = 0.0244f / rawR;
                        canTr.localScale *= factor;
                        relScaleX *= factor;
                        relScaleY *= factor;
                    }
                    canH = Mathf.Clamp(mb.size.y * relScaleY, 0.032f, 0.095f);
                    canR = Mathf.Clamp(mb.size.x * relScaleX * 0.5f, 0.015f, 0.026f);
                }

                // Bright silvery galvanized tin metal (metallic 0.64 + roughness 0.30 keeps crisp metallic highlights without turning black in underground lighting!)
                var canRs = canTr.GetComponentsInChildren<Renderer>(true);
                foreach (var r in canRs)
                {
                    if (r == null || r.sharedMaterial == null) continue;
                    var m = new Material(r.sharedMaterial);
                    r.sharedMaterial = m;
                    SetGlbMetallicAndRoughness(m, 0.64f, 0.30f);
                    Color tinTint = new Color(0.96f, 0.97f, 0.99f, 1f);
                    if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", tinTint);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tinTint);
                }

                float innerR = canR * 0.775f;
                float liquidY = canH * 0.855f;

                // 2. Rich glossy swirled liquid paint pool inside the tin can!
                var liqGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                liqGo.name = "PaintLiquidSurface";
                Destroy(liqGo.GetComponent<Collider>());
                liqGo.transform.SetParent(canTr, false);
                liqGo.transform.localPosition = new Vector3(0f, liquidY, 0f);
                liqGo.transform.localScale = new Vector3(innerR * 2.02f, 0.0018f, innerR * 2.02f);
                var liqMat = new Material(litShader);
                var liqTex = CreateLiquidPaintSwirlTex(paintCol, seeds[i]);
                if (liqMat.HasProperty("_BaseMap")) liqMat.SetTexture("_BaseMap", liqTex);
                if (liqMat.HasProperty("_MainTex")) liqMat.SetTexture("_MainTex", liqTex);
                if (liqMat.HasProperty("_BaseColor")) liqMat.SetColor("_BaseColor", Color.white);
                if (liqMat.HasProperty("_Metallic")) liqMat.SetFloat("_Metallic", 0.02f);
                if (liqMat.HasProperty("_Smoothness")) liqMat.SetFloat("_Smoothness", 0.78f);
                liqGo.GetComponent<Renderer>().sharedMaterial = liqMat;

                // 3. Used-can effects: exact-fit organic paint drips running down the tin wall + subtle wiped rim!
                BuildUsedPaintCanDrips(canTr, litShader, canH, canR, paintCol, seeds[i]);

                // 4. Subtle dried paint stain ring on the tray floor underneath each used can!
                var stainGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                stainGo.name = $"TrayStain_{i}";
                Destroy(stainGo.GetComponent<Collider>());
                stainGo.transform.SetParent(trayGroup, false);
                float offX = Mathf.Sin(seeds[i] * 1.7f) * 0.004f;
                float offZ = Mathf.Cos(seeds[i] * 2.3f) * 0.004f;
                stainGo.transform.localPosition = new Vector3(canTr.localPosition.x + offX, canTr.localPosition.y + 0.0005f, canTr.localPosition.z + offZ);
                stainGo.transform.localScale = new Vector3(canR * 2.25f, 0.0005f, canR * 2.20f);
                var stainMat = CreateTransparentUrpLit(litShader, 0.36f);
                var stainTex = CreateTrayStainTex(paintCol, seeds[i]);
                if (stainMat.HasProperty("_BaseMap")) stainMat.SetTexture("_BaseMap", stainTex);
                if (stainMat.HasProperty("_MainTex")) stainMat.SetTexture("_MainTex", stainTex);
                if (stainMat.HasProperty("_BaseColor")) stainMat.SetColor("_BaseColor", Color.white);
                stainGo.GetComponent<Renderer>().sharedMaterial = stainMat;

                // Record exact brush dip coordinate at liquid surface center!
                Vector3 worldDip = canTr.TransformPoint(new Vector3(0f, liquidY, 0f));
                _paintPotLocalPos[i] = transform.InverseTransformPoint(worldDip);
            }
            _paintPotsInitialized = true;

            // 5. Build the 3 interactive LEFT-TRAY crafting compartments (#1 Color Mixing Bay, #2 Rinse Water Well & Wipe Sponge Pad)!
            SetupLeftTrayCraftingZones(trayGroup, litShader);
        }

        private void SetupLeftTrayCraftingZones(Transform trayGroup, Shader litShader)
        {
            // Exact laser-measured cavity centers of SM_Station_PaintTray.glb (in PaintTrayGroup local space):
            // - Upper-left big bay (Color Mixing):   X [-0.122..-0.008] (ctr -0.065), Z [-0.028..+0.076] (ctr +0.024), floor y=0.015
            // - Lower-left small bay 1 (Rinse Water): X [-0.118..-0.070] (ctr -0.094), Z [-0.078..-0.038] (ctr -0.058), floor y=0.015
            // - Lower-left small bay 2 (Wipe Sponge): X [-0.058..-0.008] (ctr -0.033), Z [-0.080..-0.036] (ctr -0.058), floor y=0.015
            Vector3 mixLocalInTray = new Vector3(-0.065f, 0.0168f, 0.024f);
            Vector3 rinseLocalInTray = new Vector3(-0.094f, 0.0268f, -0.058f);
            Vector3 wipeLocalInTray = new Vector3(-0.033f, 0.0218f, -0.058f);

            _mixBayLocalPos = transform.InverseTransformPoint(trayGroup.TransformPoint(mixLocalInTray));
            _rinseWellLocalPos = transform.InverseTransformPoint(trayGroup.TransformPoint(rinseLocalInTray));
            _wipePadLocalPos = transform.InverseTransformPoint(trayGroup.TransformPoint(wipeLocalInTray));
            _paintZonesReady = true;

            // A. #1 Color Mixing Puddle (hidden until first color is deposited, grows & swirls live as colors mix!)
            var mixGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mixGo.name = "ColorMixPuddle";
            Destroy(mixGo.GetComponent<Collider>());
            mixGo.transform.SetParent(trayGroup, false);
            mixGo.transform.localPosition = mixLocalInTray;
            mixGo.transform.localScale = new Vector3(0.094f, 0.0020f, 0.084f);
            _mixPuddleTex = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _mixPuddlePixels = new Color32[64 * 64];
            _mixPuddleMat = CreateTransparentUrpLit(litShader, 0.84f);
            if (_mixPuddleMat.HasProperty("_BaseMap")) _mixPuddleMat.SetTexture("_BaseMap", _mixPuddleTex);
            if (_mixPuddleMat.HasProperty("_MainTex")) _mixPuddleMat.SetTexture("_MainTex", _mixPuddleTex);
            if (_mixPuddleMat.HasProperty("_BaseColor")) _mixPuddleMat.SetColor("_BaseColor", Color.white);
            mixGo.GetComponent<Renderer>().sharedMaterial = _mixPuddleMat;
            mixGo.SetActive(false);
            _mixPuddleTr = mixGo.transform;

            // B. #2 Rinse Water Well — real animated URP water surface shader (ripples, Fresnel shine, interactive brush-dip rings & murkiness!)
            var waterGo = new GameObject("RinseWaterWell");
            waterGo.transform.SetParent(trayGroup, false);
            waterGo.transform.localPosition = rinseLocalInTray;
            waterGo.transform.localRotation = Quaternion.identity;
            waterGo.transform.localScale = Vector3.one;
            var waterMf = waterGo.AddComponent<MeshFilter>();
            waterMf.sharedMesh = CreateSubdividedWaterSurfaceMesh(0.050f, 0.042f, 18, 18);
            var waterMr = waterGo.AddComponent<MeshRenderer>();
            waterMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            waterMr.receiveShadows = true;

            var waterMatAsset = Resources.Load<Material>("Art/M_PaintRinseWater");
            Shader waterShader = Shader.Find("ThePencilRoom/URP_PaintRinseWater");
            if (waterMatAsset != null)
                _rinseWaterMat = new Material(waterMatAsset);
            else if (waterShader != null)
                _rinseWaterMat = new Material(waterShader);
            else
                _rinseWaterMat = CreateTransparentUrpLit(litShader, 0.94f);

            _rinseWaterColor = new Color(0.56f, 0.84f, 0.90f, 0.36f);
            if (_rinseWaterMat.HasProperty("_WaterColor")) _rinseWaterMat.SetColor("_WaterColor", _rinseWaterColor);
            if (_rinseWaterMat.HasProperty("_DeepColor")) _rinseWaterMat.SetColor("_DeepColor", new Color(0.20f, 0.36f, 0.40f, 0.84f));
            if (_rinseWaterMat.HasProperty("_Murkiness")) _rinseWaterMat.SetFloat("_Murkiness", 0f);
            if (_rinseWaterMat.HasProperty("_DipTime")) _rinseWaterMat.SetFloat("_DipTime", -20f);
            if (_rinseWaterMat.HasProperty("_DipStrength")) _rinseWaterMat.SetFloat("_DipStrength", 0f);
            if (_rinseWaterMat.HasProperty("_BaseColor")) _rinseWaterMat.SetColor("_BaseColor", _rinseWaterColor);
            waterMr.sharedMaterial = _rinseWaterMat;

            // C. #2 Wipe Sponge / Rag Pad — dead-center inside mid-left square well with clean margin on all 4 walls!
            var padGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            padGo.name = "WipeSpongePad";
            Destroy(padGo.GetComponent<Collider>());
            padGo.transform.SetParent(trayGroup, false);
            padGo.transform.localPosition = wipeLocalInTray;
            padGo.transform.localScale = new Vector3(0.045f, 0.013f, 0.039f);
            _wipePadTex = new Texture2D(64, 64, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _wipePadPixels = new Color32[64 * 64];
            ResetWipePadTexture();
            var padMat = new Material(litShader);
            if (padMat.HasProperty("_BaseMap")) padMat.SetTexture("_BaseMap", _wipePadTex);
            if (padMat.HasProperty("_MainTex")) padMat.SetTexture("_MainTex", _wipePadTex);
            if (padMat.HasProperty("_BaseColor")) padMat.SetColor("_BaseColor", Color.white);
            if (padMat.HasProperty("_Smoothness")) padMat.SetFloat("_Smoothness", 0.14f);
            if (padMat.HasProperty("_Metallic")) padMat.SetFloat("_Metallic", 0f);
            padGo.GetComponent<Renderer>().sharedMaterial = padMat;
        }

        private static Mesh CreateSubdividedWaterSurfaceMesh(float widthX, float depthZ, int segX, int segZ)
        {
            int vx = segX + 1;
            int vz = segZ + 1;
            var verts = new Vector3[vx * vz];
            var norms = new Vector3[vx * vz];
            var uvs = new Vector2[vx * vz];
            var tris = new int[segX * segZ * 6];

            for (int iz = 0; iz < vz; iz++)
            {
                float v = iz / (float)segZ;
                float z = (v - 0.5f) * depthZ;
                for (int ix = 0; ix < vx; ix++)
                {
                    float u = ix / (float)segX;
                    float x = (u - 0.5f) * widthX;
                    int idx = iz * vx + ix;
                    verts[idx] = new Vector3(x, 0f, z);
                    norms[idx] = Vector3.up;
                    uvs[idx] = new Vector2(u, v);
                }
            }

            int ti = 0;
            for (int iz = 0; iz < segZ; iz++)
            {
                for (int ix = 0; ix < segX; ix++)
                {
                    int i00 = iz * vx + ix;
                    int i10 = i00 + 1;
                    int i01 = i00 + vx;
                    int i11 = i01 + 1;
                    tris[ti++] = i00; tris[ti++] = i01; tris[ti++] = i10;
                    tris[ti++] = i10; tris[ti++] = i01; tris[ti++] = i11;
                }
            }

            var mesh = new Mesh { name = "RinseWaterSurfaceMesh" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void ResetWipePadTexture()
        {
            if (_wipePadTex == null || _wipePadPixels == null) return;
            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    // Aged linen/sponge weave texture
                    float weave = ((x + y) % 2 == 0 ? 0.025f : -0.025f) + Mathf.Sin(x * 0.7f) * Mathf.Cos(y * 0.7f) * 0.03f;
                    float edge = Mathf.Min(Mathf.Min(x, 63 - x), Mathf.Min(y, 63 - y)) / 10f;
                    float ao = Mathf.Lerp(0.84f, 1.0f, Mathf.Clamp01(edge));
                    float r = Mathf.Clamp01((0.76f + weave) * ao);
                    float g = Mathf.Clamp01((0.71f + weave) * ao);
                    float b = Mathf.Clamp01((0.61f + weave) * ao);
                    _wipePadPixels[y * 64 + x] = new Color32(
                        (byte)Mathf.RoundToInt(r * 255f),
                        (byte)Mathf.RoundToInt(g * 255f),
                        (byte)Mathf.RoundToInt(b * 255f),
                        255);
                }
            }
            _wipePadTex.SetPixels32(_wipePadPixels);
            _wipePadTex.Apply(false, false);
        }

        private void SmearColorOnWipePad(Color col)
        {
            if (_wipePadTex == null || _wipePadPixels == null) return;
            int cx = Random.Range(14, 50);
            int cy = Random.Range(14, 50);
            int radX = Random.Range(7, 13);
            int radY = Random.Range(5, 10);
            for (int dy = -radY; dy <= radY; dy++)
            {
                int py = Mathf.Clamp(cy + dy, 0, 63);
                float ny = dy / (float)radY;
                for (int dx = -radX; dx <= radX; dx++)
                {
                    int px = Mathf.Clamp(cx + dx, 0, 63);
                    float nx = dx / (float)radX;
                    float d2 = nx * nx + ny * ny;
                    if (d2 > 1.05f) continue;
                    float a = Mathf.Clamp01((1.05f - d2) * 0.72f);
                    int idx = py * 64 + px;
                    Color32 cur = _wipePadPixels[idx];
                    _wipePadPixels[idx] = new Color32(
                        (byte)Mathf.RoundToInt(Mathf.Lerp(cur.r, col.r * 235f, a)),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(cur.g, col.g * 235f, a)),
                        (byte)Mathf.RoundToInt(Mathf.Lerp(cur.b, col.b * 235f, a)),
                        255);
                }
            }
            _wipePadTex.SetPixels32(_wipePadPixels);
            _wipePadTex.Apply(false, false);
        }

        private void RefreshMixPuddleVisual()
        {
            if (_mixPuddleTr == null || _mixPuddleTex == null || _mixPuddlePixels == null) return;
            _mixPuddleTr.gameObject.SetActive(_hasMixedPaint);
            if (!_hasMixedPaint) return;

            const int sz = 64;
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float edgeR = 0.86f + 0.09f * Mathf.Sin(ang * 3f + 0.8f) + 0.05f * Mathf.Cos(ang * 5f - 1.1f);
                    float alpha = Mathf.Clamp01((edgeR - r) * 9.5f);
                    // Swirling ribbon between previous deposited color & newly blended color!
                    float swirl = 0.5f + 0.5f * Mathf.Sin(r * 10f - ang * 2f + _mixSwirlPhase);
                    Color c = Color.Lerp(_mixedPaintColor, _mixedPrevColor, swirl * 0.28f) * Mathf.Lerp(1.05f, 0.88f, r);
                    _mixPuddlePixels[y * sz + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 242f), 0, 255));
                }
            }
            _mixPuddleTex.SetPixels32(_mixPuddlePixels);
            _mixPuddleTex.Apply(false, false);
        }

        private static void SetGlbMetallicAndRoughness(Material mat, float metallic, float roughness)
        {
            if (mat == null) return;
            if (mat.HasProperty("metallicFactor")) mat.SetFloat("metallicFactor", metallic);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            SetGlbRoughness(mat, roughness);
        }

        private static Material CreateTransparentUrpLit(Shader litShader, float smoothness)
        {
            var mat = new Material(litShader);
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f);
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", 0f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = 3000;
            return mat;
        }

        private static Texture2D CreateLiquidPaintSwirlTex(Color baseCol, int seed)
        {
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    // Gentle stirred paint swirl + darker meniscus shadow near tin wall
                    float swirl = Mathf.Sin(r * 13f - ang * 2f + seed * 0.7f) * 0.055f + Mathf.Cos(r * 21f + ang * 3f + seed) * 0.03f;
                    float wallAo = Mathf.Lerp(1.04f, 0.74f, Mathf.SmoothStep(0.55f, 1.0f, r));
                    float mul = Mathf.Clamp(wallAo + swirl, 0.55f, 1.15f);
                    px[y * sz + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.r * mul * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.g * mul * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(baseCol.b * mul * 255f), 0, 255),
                        255);
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static Texture2D CreateTrayStainTex(Color paintCol, int seed)
        {
            const int sz = 64;
            var tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[sz * sz];
            float half = (sz - 1) * 0.5f;
            Color dried = paintCol * 0.78f;
            for (int y = 0; y < sz; y++)
            {
                for (int x = 0; x < sz; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float ang = Mathf.Atan2(dy, dx);
                    float wobble = 0.82f + 0.14f * Mathf.Sin(ang * 3f + seed) + 0.07f * Mathf.Cos(ang * 7f - seed * 0.6f);
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(r - wobble) * 5.5f) * 0.62f;
                    float blotch = (r < wobble && Mathf.Sin(ang * 5f + seed * 1.4f) > 0.35f) ? 0.32f : 0f;
                    float a = Mathf.Clamp01(Mathf.Max(ring, blotch)) * (r < 0.98f ? 1f : 0f);
                    px[y * sz + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(dried.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(dried.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(dried.b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(a * 255f), 0, 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);
            return tex;
        }

        private static void BuildUsedPaintCanDrips(Transform canTr, Shader litShader, float canH, float canR, Color paintCol, int seed)
        {
            // A. Outer metallic-wall used-paint sleeve: organic paint drips running down from the top rim + dried splatters + lower grime
            var sleeveGo = new GameObject("UsedPaintDripSleeve");
            sleeveGo.transform.SetParent(canTr, false);
            sleeveGo.transform.localPosition = Vector3.zero;
            sleeveGo.transform.localRotation = Quaternion.identity;

            var mf = sleeveGo.AddComponent<MeshFilter>();
            var mr = sleeveGo.AddComponent<MeshRenderer>();

            const int segs = 32;
            const int rings = 2; // bottom -> top
            int stride = segs + 1;
            var verts = new Vector3[(rings + 1) * stride];
            var uvs = new Vector2[verts.Length];
            var tris = new List<int>(rings * segs * 6);
            float sleeveR = canR + 0.00055f;
            float yBot = canH * 0.06f;
            float yTop = canH * 0.995f;

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float y = Mathf.Lerp(yBot, yTop, v);
                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    int idx = r * stride + s;
                    verts[idx] = new Vector3(Mathf.Cos(ang) * sleeveR, y, Mathf.Sin(ang) * sleeveR);
                    uvs[idx] = new Vector2(u, v);
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * stride + s;
                    int b = a + 1;
                    int c = (r + 1) * stride + s;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
            var mesh = new Mesh { name = "UsedPaintDripMesh" };
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mf.sharedMesh = mesh;

            // Procedural 128x96 RGBA texture with realistic gravity paint drips, messy wiped rim, brush smudges & faint tin wear!
            const int tw = 128;
            const int th = 96;
            var tex = new Texture2D(tw, th, TextureFormat.RGBA32, false)
            {
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            var px = new Color32[tw * th];

            // Pre-generate 6 distinct drips around the can circumference
            const int dripCount = 6;
            float[] dripU = new float[dripCount];
            float[] dripLen = new float[dripCount];
            float[] dripW = new float[dripCount];
            for (int d = 0; d < dripCount; d++)
            {
                float h1 = Mathf.Abs(Mathf.Sin((seed + d * 17.3f) * 12.9898f) * 43758.5453f) % 1f;
                float h2 = Mathf.Abs(Mathf.Sin((seed + d * 31.7f) * 78.233f) * 19341.123f) % 1f;
                float h3 = Mathf.Abs(Mathf.Sin((seed + d * 53.1f) * 39.425f) * 28413.711f) % 1f;
                dripU[d] = (d + 0.15f + h1 * 0.70f) / dripCount;
                dripLen[d] = Mathf.Lerp(0.16f, 0.62f, h2 * h2); // Mix of short thick rim tears and 1-2 long dramatic drips!
                dripW[d] = Mathf.Lerp(0.018f, 0.042f, h3);
            }

            Color driedPaint = Color.Lerp(paintCol, paintCol * 0.86f, 0.45f);
            Color grimeCol = new Color(0.24f, 0.17f, 0.12f);

            for (int y = 0; y < th; y++)
            {
                float v = y / (float)(th - 1); // 0 = bottom of can, 1 = top metal rim
                for (int x = 0; x < tw; x++)
                {
                    float u = x / (float)tw;
                    float ang = u * Mathf.PI * 2f;

                    // 1. Irregular caked rim collar where artist wipes excess paint off the brush
                    float rimDrop = 0.90f - 0.045f * Mathf.Sin(ang * 4f + seed) - 0.025f * Mathf.Cos(ang * 9f - seed * 1.3f);
                    float paintMask = Mathf.Clamp01((v - rimDrop) / 0.032f);
                    float shade = 1.0f;

                    // 2. Gravity paint drips with bulbous rounded teardrop tips!
                    for (int d = 0; d < dripCount; d++)
                    {
                        float du = Mathf.Abs(u - dripU[d]);
                        if (du > 0.5f) du = 1f - du;
                        float topV = 0.96f;
                        float botV = topV - dripLen[d];
                        if (v >= botV - 0.04f && v <= topV)
                        {
                            float tDown = Mathf.Clamp01((topV - v) / Mathf.Max(0.02f, dripLen[d]));
                            // Narrow waist mid-drip, slightly swollen rounded bead at the very bottom!
                            float bulb = tDown > 0.75f ? Mathf.Lerp(1.0f, 1.32f, Mathf.Sin(((tDown - 0.75f) / 0.25f) * Mathf.PI)) : Mathf.Lerp(1.15f, 0.82f, tDown);
                            float halfW = dripW[d] * bulb * (1f - Mathf.Pow(Mathf.Max(0f, (botV - v) / 0.035f), 2f));
                            if (halfW > 0.001f && du < halfW)
                            {
                                float edge = Mathf.Clamp01((halfW - du) / (halfW * 0.35f));
                                if (edge > paintMask)
                                {
                                    paintMask = edge;
                                    // Subtle 3D ridge highlight down the center of the thick paint drip
                                    float centerNorm = 1f - (du / halfW);
                                    shade = Mathf.Lerp(0.82f, 1.12f, centerNorm);
                                }
                            }
                        }
                    }

                    // 3. Scattered organic paint smudges on the tin wall (no regular dotted grid!)
                    float smA = Mathf.Sin(ang * 3.0f + v * 5.0f + seed * 1.7f) * Mathf.Cos(ang * 5.0f - v * 7.0f + seed * 0.8f);
                    float smB = Mathf.Sin(ang * 7.0f - v * 11.0f + seed * 2.3f);
                    if (v > 0.30f && v < 0.84f && smA > 0.72f && smB > 0.55f)
                    {
                        float sm = Mathf.Clamp01((smA - 0.72f) * 5f) * 0.82f;
                        if (sm > paintMask) { paintMask = sm; shade = 0.94f; }
                    }

                    // 4. Faint workshop patina near the bottom rim
                    float grimeNoise = Mathf.Sin(ang * 5f + seed * 0.9f) * Mathf.Cos(ang * 9f + v * 13f);
                    float grimeMask = (v < 0.16f && grimeNoise > 0.48f) ? Mathf.Clamp01((0.16f - v) * 4.5f) * 0.32f : 0f;

                    Color c;
                    float alpha;
                    if (paintMask >= grimeMask)
                    {
                        c = new Color(
                            Mathf.Clamp01(driedPaint.r * shade),
                            Mathf.Clamp01(driedPaint.g * shade),
                            Mathf.Clamp01(driedPaint.b * shade),
                            1f);
                        alpha = paintMask * 0.95f;
                    }
                    else
                    {
                        c = grimeCol;
                        alpha = grimeMask;
                    }

                    px[y * tw + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(alpha * 255f), 0, 255));
                }
            }
            tex.SetPixels32(px);
            tex.Apply(false, true);

            var dripMat = CreateTransparentUrpLit(litShader, 0.58f);
            if (dripMat.HasProperty("_BaseMap")) dripMat.SetTexture("_BaseMap", tex);
            if (dripMat.HasProperty("_MainTex")) dripMat.SetTexture("_MainTex", tex);
            if (dripMat.HasProperty("_BaseColor")) dripMat.SetColor("_BaseColor", Color.white);
            mr.sharedMaterial = dripMat;

            // B. Uneven caked paint crust right on top of the metal rim lip (where brushes are wiped!)
            var rimGo = new GameObject("UsedRimPaintCrust");
            rimGo.transform.SetParent(canTr, false);
            rimGo.transform.localPosition = new Vector3(0f, canH * 0.985f, 0f);
            var rmf = rimGo.AddComponent<MeshFilter>();
            var rmr = rimGo.AddComponent<MeshRenderer>();
            const int rSegs = 28;
            var rVerts = new Vector3[(rSegs + 1) * 2];
            var rTris = new List<int>(rSegs * 6);
            for (int s = 0; s <= rSegs; s++)
            {
                float u = s / (float)rSegs;
                float ang = u * Mathf.PI * 2f;
                // Tight uneven messy paint crust right along the metal rim lip (never protruding past canR!)
                float mess = Mathf.Clamp01(0.45f + 0.45f * Mathf.Sin(ang * 2f + seed) + 0.25f * Mathf.Cos(ang * 5f - seed));
                float rIn = canR * Mathf.Lerp(0.84f, 0.775f, mess);
                float rOut = canR * Mathf.Lerp(0.93f, 1.002f, mess);
                float bumpY = mess * 0.0010f;
                rVerts[s * 2] = new Vector3(Mathf.Cos(ang) * rIn, bumpY, Mathf.Sin(ang) * rIn);
                rVerts[s * 2 + 1] = new Vector3(Mathf.Cos(ang) * rOut, bumpY * 0.6f, Mathf.Sin(ang) * rOut);
            }
            for (int s = 0; s < rSegs; s++)
            {
                int i0 = s * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                rTris.Add(i0); rTris.Add(i2); rTris.Add(i1);
                rTris.Add(i1); rTris.Add(i2); rTris.Add(i3);
            }
            var rMesh = new Mesh { name = "UsedRimCrustMesh" };
            rMesh.vertices = rVerts;
            rMesh.triangles = rTris.ToArray();
            rMesh.RecalculateNormals();
            rmf.sharedMesh = rMesh;

            var crustMat = new Material(litShader);
            if (crustMat.HasProperty("_BaseColor")) crustMat.SetColor("_BaseColor", driedPaint);
            if (crustMat.HasProperty("_Color")) crustMat.SetColor("_Color", driedPaint);
            if (crustMat.HasProperty("_Smoothness")) crustMat.SetFloat("_Smoothness", 0.56f);
            if (crustMat.HasProperty("_Metallic")) crustMat.SetFloat("_Metallic", 0f);
            if (crustMat.HasProperty("_Cull")) crustMat.SetFloat("_Cull", 0f);
            rmr.sharedMaterial = crustMat;
        }

        private void BuildSoftBendableBristles(Shader litShader, float bristleLen, float rRoot)
        {
            var go = new GameObject("SoftBendableBristles");
            go.transform.SetParent(AnimatedLeverOrHead, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();

            const int rings = 12; // 0 = ferrule root (y = bristleLen + overlap), rings = tapered soft tip (y = 0)
            const int segs = 24;
            int ringStride = segs + 1;
            int bodyCount = (rings + 1) * ringStride;
            int tipCenterIdx = bodyCount;
            int totalVerts = bodyCount + 1;

            _softBristleRestVerts = new Vector3[totalVerts];
            _softBristleLiveVerts = new Vector3[totalVerts];
            _softBristleT = new float[totalVerts];
            var uvs = new Vector2[totalVerts];
            var tris = new List<int>(rings * segs * 6 + segs * 3);

            float rootY = bristleLen + 0.0022f; // Slight overlap into ferrule collar so there's zero seam gap
            for (int r = 0; r <= rings; r++)
            {
                float t = r / (float)rings; // 0 = root at ferrule, 1 = soft brush tip
                float yBase = Mathf.Lerp(rootY, 0f, t);

                // Realistic filbert / flat-tapered painter's brush silhouette:
                // Full & round at ferrule, subtly flat-oval belly, tapering smoothly to a chisel-soft tip!
                float belly = 1f + 0.14f * Mathf.Sin(t * Mathf.PI);
                float rx = rRoot * belly * (1f - 0.56f * t * t);
                float rz = rRoot * Mathf.Lerp(0.95f, 0.14f, Mathf.Pow(t, 1.35f));

                for (int s = 0; s <= segs; s++)
                {
                    float u = s / (float)segs;
                    float ang = u * Mathf.PI * 2f;
                    // Subtle 3D bristle fiber fluting along the tuft + organic uneven hair tips
                    float flute = 1f + (0.045f * Mathf.Sin(ang * 18f) + 0.025f * Mathf.Sin(ang * 37f + 0.9f)) * Mathf.SmoothStep(0.1f, 0.95f, t);
                    float tipJaggedY = t > 0.7f ? (Mathf.Sin(ang * 11f) * 0.0007f + Mathf.Sin(ang * 23f + 1.4f) * 0.0004f) * ((t - 0.7f) / 0.3f) : 0f;

                    float vx = Mathf.Cos(ang) * rx * flute;
                    float vz = Mathf.Sin(ang) * rz * flute;
                    float vy = Mathf.Max(0f, yBase + tipJaggedY);

                    int idx = r * ringStride + s;
                    _softBristleRestVerts[idx] = new Vector3(vx, vy, vz);
                    _softBristleLiveVerts[idx] = _softBristleRestVerts[idx];
                    _softBristleT[idx] = t;
                    // v = 0 at brush tip, v = 1 at ferrule root (matches DynamicBrushBristleTex!)
                    uvs[idx] = new Vector2(u, 1f - t);
                }
            }

            _softBristleRestVerts[tipCenterIdx] = Vector3.zero;
            _softBristleLiveVerts[tipCenterIdx] = Vector3.zero;
            _softBristleT[tipCenterIdx] = 1f;
            uvs[tipCenterIdx] = new Vector2(0.5f, 0f);

            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segs; s++)
                {
                    int a = r * ringStride + s;
                    int b = a + 1;
                    int c = (r + 1) * ringStride + s;
                    int d = c + 1;
                    // Outward-facing triangles (Unity left-handed, top-to-bottom rings, CCW angle)
                    tris.Add(a); tris.Add(b); tris.Add(c);
                    tris.Add(b); tris.Add(d); tris.Add(c);
                }
            }
            int lastRing = rings * ringStride;
            for (int s = 0; s < segs; s++)
            {
                tris.Add(lastRing + s);
                tris.Add(lastRing + s + 1);
                tris.Add(tipCenterIdx);
            }

            _softBristleMesh = new Mesh { name = "SoftBendableBristlesMesh" };
            _softBristleMesh.MarkDynamic();
            _softBristleMesh.vertices = _softBristleLiveVerts;
            _softBristleMesh.uv = uvs;
            _softBristleMesh.triangles = tris.ToArray();
            _softBristleMesh.RecalculateNormals();
            _softBristleMesh.RecalculateBounds();
            mf.sharedMesh = _softBristleMesh;

            _brushBristleTex = new Texture2D(128, 128, TextureFormat.RGBA32, false)
            {
                name = "DynamicBrushBristleTex",
                wrapModeU = TextureWrapMode.Repeat,
                wrapModeV = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            _brushBristlePixels = new Color32[128 * 128];
            _brushBristleMat = new Material(litShader);
            if (_brushBristleMat.HasProperty("_BaseMap")) _brushBristleMat.SetTexture("_BaseMap", _brushBristleTex);
            if (_brushBristleMat.HasProperty("_MainTex")) _brushBristleMat.SetTexture("_MainTex", _brushBristleTex);
            if (_brushBristleMat.HasProperty("_BaseColor")) _brushBristleMat.SetColor("_BaseColor", Color.white);
            if (_brushBristleMat.HasProperty("_Metallic")) _brushBristleMat.SetFloat("_Metallic", 0f);
            SetGlbRoughness(_brushBristleMat, 0.86f);
            mr.sharedMaterial = _brushBristleMat;

            _brushBristlesTransform = go.transform;
            _brushBristlesBaseScale = Vector3.one;

            // Tiny sleek overload paint droplet right at the soft tip (ONLY visible when brush is overloaded > 103% — signals player to blot on Wipe Pad!)
            var dropGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            dropGo.name = "OverloadTipDroplet";
            Destroy(dropGo.GetComponent<Collider>());
            dropGo.transform.SetParent(AnimatedLeverOrHead, false);
            dropGo.transform.localPosition = new Vector3(0f, -0.0018f, 0f);
            dropGo.transform.localScale = Vector3.zero;
            _overloadDropMat = new Material(litShader);
            if (_overloadDropMat.HasProperty("_Smoothness")) _overloadDropMat.SetFloat("_Smoothness", 0.78f);
            if (_overloadDropMat.HasProperty("_Metallic")) _overloadDropMat.SetFloat("_Metallic", 0f);
            dropGo.GetComponent<Renderer>().sharedMaterial = _overloadDropMat;
            dropGo.SetActive(false);
            _overloadDropTr = dropGo.transform;
        }

        private static void SetGlbRoughness(Material mat, float roughness)
        {
            if (mat == null) return;
            if (mat.HasProperty("roughnessFactor")) mat.SetFloat("roughnessFactor", roughness);
            if (mat.HasProperty("_Roughness")) mat.SetFloat("_Roughness", roughness);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 1f - roughness);
        }

        private void TriggerPaintPotRipple(int potIdx, Color col)
        {
            if (potIdx < 0 || potIdx >= _paintPotLocalPos.Length) return;
            TriggerPaintRippleAt(_paintPotLocalPos[potIdx] + new Vector3(0f, 0.002f, 0f), col);
        }

        private void TriggerPaintRippleAt(Vector3 localPos, Color col)
        {
            if (_paintRippleRing == null) return;
            _paintRippleRing.localPosition = localPos;
            _paintRippleRing.gameObject.SetActive(true);
            _paintRippleT = 0f;
            _paintRippleColor = Color.Lerp(col, Color.white, 0.35f);
        }

        private void UpdatePaintBrushTipVisuals()
        {
            Color pCol = _activeBrushColor;
            float ink = Mathf.Clamp01(_brushInkAmount);
            bool colChanged = Mathf.Abs(pCol.r - _lastBristleTexRgb.r) + Mathf.Abs(pCol.g - _lastBristleTexRgb.g) + Mathf.Abs(pCol.b - _lastBristleTexRgb.b) > 0.03f;

            if (_brushBristleTex != null && _brushBristlePixels != null
                && (Mathf.Abs(ink - _lastBristleTexInk) > 0.025f || colChanged))
            {
                _lastBristleTexInk = ink;
                _lastBristleTexRgb = pCol;

                // Crisp 128x128 organic horsehair bristle fibers with natural capillary paint wicking from tip (v=0) up toward ferrule (v=1)!
                const int w = 128;
                const int h = 128;
                Color dryRootCol = new Color(0.14f, 0.10f, 0.08f);
                Color dryTipCol = new Color(0.28f, 0.22f, 0.16f);
                for (int x = 0; x < w; x++)
                {
                    float u = x / (float)w;
                    float ang = u * Mathf.PI * 2f;
                    // Fine individual hair strands + clumps
                    float strand = 0.5f + 0.28f * Mathf.Sin(ang * 34f) + 0.16f * Mathf.Sin(ang * 79f + 1.1f) + 0.06f * Mathf.Sin(ang * 131f);
                    float clump = 0.5f * Mathf.Sin(ang * 6f + 0.5f) + 0.35f * Mathf.Sin(ang * 15f + 2.3f) + 0.15f * Mathf.Sin(ang * 31f);
                    // Height up the bristles that paint has soaked (0 = dry, ~0.68 = freshly dipped — always leaving natural dark hairs near ferrule!)
                    float dipHeight = ink > 0.01f
                        ? Mathf.Clamp01(0.14f + ink * 0.48f + clump * 0.12f)
                        : 0f;

                    for (int y = 0; y < h; y++)
                    {
                        float v = y / (float)(h - 1); // 0 = brush tip, 1 = ferrule root
                        float fineHair = 0.78f + strand * 0.34f + Mathf.Sin(v * 20f + ang * 23f) * 0.03f;
                        // Darken right under the ferrule collar for natural ambient occlusion
                        float rootAo = Mathf.Lerp(1.0f, 0.62f, Mathf.SmoothStep(0.75f, 1.0f, v));
                        Color dryC = Color.Lerp(dryTipCol, dryRootCol, Mathf.SmoothStep(0f, 0.85f, v)) * (fineHair * rootAo);

                        Color finalC = dryC;
                        if (dipHeight > 0.005f)
                        {
                            // Feathered capillary soak along individual hair fibers
                            float soak = 1f - Mathf.SmoothStep(dipHeight - 0.18f, dipHeight + 0.05f, v);
                            float paintGroove = Mathf.Lerp(0.78f, 1.04f, strand) * Mathf.Lerp(1.03f, 0.88f, v);
                            Color wetC = new Color(
                                Mathf.Clamp01(pCol.r * paintGroove),
                                Mathf.Clamp01(pCol.g * paintGroove),
                                Mathf.Clamp01(pCol.b * paintGroove),
                                1f);
                            float strength = soak * Mathf.Lerp(0.40f, 0.96f, Mathf.SmoothStep(0f, 0.35f, ink));
                            finalC = Color.Lerp(dryC, wetC, strength);
                        }

                        _brushBristlePixels[y * w + x] = new Color32(
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.r * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.g * 255f), 0, 255),
                            (byte)Mathf.Clamp(Mathf.RoundToInt(finalC.b * 255f), 0, 255),
                            255);
                    }
                }
                _brushBristleTex.SetPixels32(_brushBristlePixels);
                _brushBristleTex.Apply(false, false);
            }

            if (_brushBristleMat != null)
            {
                // Keep bristles realistic matte-to-soft-satin (NO harsh plastic specular glare!)
                SetGlbRoughness(_brushBristleMat, Mathf.Lerp(0.88f, 0.56f, ink));
            }

            // Show subtle hanging droplet right at the tip ONLY when brush is overloaded (>103% paint)
            if (_overloadDropTr != null)
            {
                bool showOverload = _isHoldingPaintBrush && _brushInkAmount > 1.03f && !_brushDippingNow && _brushPress01 < 0.15f;
                if (_overloadDropTr.gameObject.activeSelf != showOverload)
                    _overloadDropTr.gameObject.SetActive(showOverload);
                if (showOverload)
                {
                    float over01 = Mathf.Clamp01((_brushInkAmount - 1.03f) / 0.19f);
                    float bob = Mathf.Sin(Time.time * 6.5f) * 0.0012f;
                    float s = Mathf.Lerp(0.0034f, 0.0052f, over01);
                    _overloadDropTr.localPosition = new Vector3(_bristleBendX, -0.0016f + bob, _bristleBendZ);
                    _overloadDropTr.localScale = new Vector3(s, s * 1.45f, s);
                    if (_overloadDropMat != null)
                    {
                        if (_overloadDropMat.HasProperty("_BaseColor")) _overloadDropMat.SetColor("_BaseColor", pCol);
                        if (_overloadDropMat.HasProperty("_Color")) _overloadDropMat.SetColor("_Color", pCol);
                    }
                }
            }

            // Real-time physical bristle bending! The soft tip trails and curves naturally opposite to stroke motion when pressed!
            if (_softBristleMesh != null && _softBristleRestVerts != null && AnimatedLeverOrHead != null)
            {
                float dt = Mathf.Max(0.004f, Time.deltaTime);
                Vector3 curPos = AnimatedLeverOrHead.localPosition;
                float vx = (curPos.x - _lastBrushLocX) / dt;
                float vz = (curPos.z - _lastBrushLocZ) / dt;
                _lastBrushLocX = curPos.x;
                _lastBrushLocZ = curPos.z;

                float targetBendX = 0f;
                float targetBendZ = 0f;
                if (_brushPress01 > 0.05f)
                {
                    // Trailing drag opposite stroke direction + gentle natural forward-sweep flex when pressed on the cylinder!
                    targetBendX = Mathf.Clamp(-vx * 0.016f, -0.0105f, 0.0105f);
                    targetBendZ = Mathf.Clamp(-vz * 0.014f + 0.0055f * _brushPress01, -0.0095f, 0.0095f);
                }
                else if (_brushDippingNow)
                {
                    float freq = _brushActionMode == 3 ? 20f : 13f;
                    targetBendX = Mathf.Sin(Time.time * freq) * 0.0052f;
                    targetBendZ = Mathf.Cos(Time.time * freq) * 0.0052f;
                }

                // Spring-damped bristle memory: bends smoothly on stroke, rebounds softly when lifted
                float bendLerp = (_brushPress01 > 0.05f || _brushDippingNow) ? 16f : 11f;
                _bristleBendX = Mathf.Lerp(_bristleBendX, targetBendX, Time.deltaTime * bendLerp);
                _bristleBendZ = Mathf.Lerp(_bristleBendZ, targetBendZ, Time.deltaTime * bendLerp);

                float bendMagSq = _bristleBendX * _bristleBendX + _bristleBendZ * _bristleBendZ;
                float fineMult = _brushSizeMode == 2 ? 0.36f : (_brushSizeMode == 1 ? 0.62f : 1.0f);
                float fanSpread = (1f + _brushPress01 * 0.16f - ink * 0.06f) * fineMult;

                for (int i = 0; i < _softBristleRestVerts.Length; i++)
                {
                    Vector3 rv = _softBristleRestVerts[i];
                    float t = _softBristleT[i]; // 0 = root (fixed at ferrule), 1 = soft tip (maximum flex!)
                    float t2 = t * t;
                    // Arc preservation: bending sideways lifts tip slightly along a circular arc instead of stretching or squashing!
                    float arcLiftY = Mathf.Min(_softBristleLen * 0.30f, bendMagSq * 16f * t2 + _brushPress01 * 0.0022f * t2);
                    float x = rv.x * Mathf.Lerp(1f, fanSpread, t) + _bristleBendX * t2;
                    float z = rv.z * Mathf.Lerp(1f, 1f + _brushPress01 * 0.12f, t) + _bristleBendZ * t2;
                    float y = rv.y + arcLiftY;
                    _softBristleLiveVerts[i] = new Vector3(x, y, z);
                }

                _softBristleMesh.vertices = _softBristleLiveVerts;
                _softBristleMesh.RecalculateNormals();
            }
        }

        private const int GlueStreamRings = 14;
        private const int GlueStreamRad = 12;

        private void EnsureGlueStreamVisuals()
        {
            if (_glueStreamTr != null) return;
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

            // Translucent golden-amber honey wood glue material (high gloss wet specular highlights!)
            _matGlossyGlue = new Material(shader);
            Color amberStreamCol = new Color(0.94f, 0.67f, 0.12f, 0.86f);
            if (_matGlossyGlue.HasProperty("_BaseColor")) _matGlossyGlue.SetColor("_BaseColor", amberStreamCol);
            if (_matGlossyGlue.HasProperty("_Color")) _matGlossyGlue.SetColor("_Color", amberStreamCol);
            if (_matGlossyGlue.HasProperty("_Smoothness")) _matGlossyGlue.SetFloat("_Smoothness", 0.96f);
            if (_matGlossyGlue.HasProperty("_Metallic")) _matGlossyGlue.SetFloat("_Metallic", 0.0f);
            if (_matGlossyGlue.HasProperty("_EmissionColor"))
            {
                _matGlossyGlue.EnableKeyword("_EMISSION");
                _matGlossyGlue.SetColor("_EmissionColor", new Color(0.28f, 0.16f, 0.01f));
            }
            if (_matGlossyGlue.HasProperty("_Surface")) _matGlossyGlue.SetFloat("_Surface", 1f);
            if (_matGlossyGlue.HasProperty("_Blend")) _matGlossyGlue.SetFloat("_Blend", 0f);
            if (_matGlossyGlue.HasProperty("_SrcBlend")) _matGlossyGlue.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (_matGlossyGlue.HasProperty("_DstBlend")) _matGlossyGlue.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (_matGlossyGlue.HasProperty("_ZWrite")) _matGlossyGlue.SetFloat("_ZWrite", 0f);
            _matGlossyGlue.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            _matGlossyGlue.renderQueue = 3000;

            // Procedural curved viscous hourglass stream mesh (clings to nozzle mouth -> slender waist -> flares onto puddle!)
            var streamGo = new GameObject("GlueStreamVisual");
            streamGo.transform.SetParent(transform, false);
            var smf = streamGo.AddComponent<MeshFilter>();
            var smr = streamGo.AddComponent<MeshRenderer>();
            smr.sharedMaterial = _matGlossyGlue;
            smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _glueStreamMesh = new Mesh { name = "ViscousAmberGlueStream" };
            _glueStreamMesh.MarkDynamic();
            int vCount = GlueStreamRings * GlueStreamRad;
            _glueStreamVerts = new Vector3[vCount];
            var uvs = new Vector2[vCount];
            for (int r = 0; r < GlueStreamRings; r++)
            {
                float v = r / (float)(GlueStreamRings - 1);
                for (int c = 0; c < GlueStreamRad; c++)
                    uvs[r * GlueStreamRad + c] = new Vector2(c / (float)GlueStreamRad, v);
            }
            var tris = new int[(GlueStreamRings - 1) * GlueStreamRad * 6];
            int ti = 0;
            for (int r = 0; r < GlueStreamRings - 1; r++)
            {
                for (int c = 0; c < GlueStreamRad; c++)
                {
                    int cn = (c + 1) % GlueStreamRad;
                    int a = r * GlueStreamRad + c;
                    int b = r * GlueStreamRad + cn;
                    int d = (r + 1) * GlueStreamRad + c;
                    int e = (r + 1) * GlueStreamRad + cn;
                    tris[ti++] = a; tris[ti++] = b; tris[ti++] = d;
                    tris[ti++] = b; tris[ti++] = e; tris[ti++] = d;
                }
            }
            _glueStreamMesh.vertices = _glueStreamVerts;
            _glueStreamMesh.uv = uvs;
            _glueStreamMesh.triangles = tris;
            smf.sharedMesh = _glueStreamMesh;
            streamGo.SetActive(false);
            _glueStreamTr = streamGo.transform;

            var beadGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beadGo.name = "GlueTipBeadVisual";
            Destroy(beadGo.GetComponent<Collider>());
            beadGo.transform.SetParent(transform, false);
            beadGo.GetComponent<Renderer>().sharedMaterial = _matGlossyGlue;
            beadGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            beadGo.SetActive(false);
            _glueTipBeadTr = beadGo.transform;

            // Glossy pooling mound right where the honey-amber stream hits the wood
            var moundGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            moundGo.name = "GlueImpactMoundVisual";
            Destroy(moundGo.GetComponent<Collider>());
            moundGo.transform.SetParent(transform, false);
            moundGo.GetComponent<Renderer>().sharedMaterial = _matGlossyGlue;
            moundGo.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            moundGo.SetActive(false);
            _glueImpactMoundTr = moundGo.transform;

            // Rich deep golden-amber PVA wood glue inside the translucent glass bottle cavity (Opaque so URP sorts behind glass cleanly!)
            if (SecondaryAnimatedPart != null && _glueInteriorTr == null)
            {
                var matInside = new Material(shader);
                Color innerCol = new Color(0.84f, 0.55f, 0.08f, 1f);
                if (matInside.HasProperty("_BaseColor")) matInside.SetColor("_BaseColor", innerCol);
                if (matInside.HasProperty("_Color")) matInside.SetColor("_Color", innerCol);
                if (matInside.HasProperty("_Smoothness")) matInside.SetFloat("_Smoothness", 0.92f);
                if (matInside.HasProperty("_Metallic")) matInside.SetFloat("_Metallic", 0.0f);
                if (matInside.HasProperty("_EmissionColor"))
                {
                    matInside.EnableKeyword("_EMISSION");
                    matInside.SetColor("_EmissionColor", new Color(0.26f, 0.14f, 0.01f));
                }

                var innerGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                innerGo.name = "GlueLiquidInside";
                Destroy(innerGo.GetComponent<Collider>());
                innerGo.transform.SetParent(SecondaryAnimatedPart, false);
                innerGo.GetComponent<Renderer>().sharedMaterial = matInside;
                _glueInteriorTr = innerGo.transform;

                var capGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                capGo.name = "GlueLiquidMeniscus";
                Destroy(capGo.GetComponent<Collider>());
                capGo.transform.SetParent(SecondaryAnimatedPart, false);
                capGo.GetComponent<Renderer>().sharedMaterial = matInside;
                _glueInteriorCapTr = capGo.transform;

                UpdateGlueInteriorLiquid(false);
                ApplyAgedCloudyGlassLook();
            }
        }

        private void ApplyAgedCloudyGlassLook()
        {
            if (SecondaryAnimatedPart == null) return;
            // Slightly yellowed, dusty, frosted cloudy glass/plastic (Art Bible Pillar #1: "Cũ kỹ")
            Color cloudyTint = new Color(0.84f, 0.79f, 0.68f, 0.72f);
            foreach (var r in SecondaryAnimatedPart.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.materials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    if (m.name.Contains("GlueBottle_Glass") || m.name.Contains("Glass"))
                    {
                        // glTFast PBR shader properties
                        if (m.HasProperty("baseColorFactor")) m.SetColor("baseColorFactor", cloudyTint);
                        if (m.HasProperty("roughnessFactor")) m.SetFloat("roughnessFactor", 0.78f);
                        // URP/Lit fallback properties
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cloudyTint);
                        if (m.HasProperty("_Color")) m.SetColor("_Color", cloudyTint);
                        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.24f);
                        changed = true;
                    }
                }
                if (changed) r.materials = mats;
            }
        }

        private void UpdateGlueInteriorLiquid(bool activelySqueezing)
        {
            if (_glueInteriorTr == null) return;

            var gm = PencilRoomGameManager.Instance;
            int stock = gm != null && gm.Profile != null ? gm.Profile.GlueStock : 10;
            float baseStockFill = Mathf.Clamp(0.28f + (Mathf.Clamp(stock, 1, 14) / 14f) * 0.56f, 0.28f, 0.84f);
            float targetFill = Mathf.Clamp(baseStockFill - _glueLevel * 0.24f, 0.16f, 0.86f);
            _glueBottleFillVisual = Mathf.MoveTowards(_glueBottleFillVisual, targetFill, Time.deltaTime * 0.65f);

            // Thick PVA glue slowly settles toward the base when upright (0) or toward the nozzle shoulder when inverted (1)
            float targetGrav = _isHoldingGlueBottle ? 1f : 0f;
            _glueGravityShift = Mathf.MoveTowards(_glueGravityShift, targetGrav, Time.deltaTime * 2.4f);
            float gravT = Mathf.SmoothStep(0f, 1f, _glueGravityShift);

            // Exact inner glass cavity of SM_Tool_GlueBottle.glb (scaled 0.0595, flipped nozzle-down):
            // Shoulder = Y 0.0655, Flat base = Y 0.1375, safe inner diameter = 0.0410 (inside 0.0451 glass wall)
            const float cavMinY = 0.0655f;
            const float cavMaxY = 0.1375f;
            const float cavH = cavMaxY - cavMinY;
            const float innerDiam = 0.0405f;

            float squeezeSlosh = activelySqueezing ? Mathf.Sin(Time.time * 20f) * 0.0014f : 0f;
            float liqH = Mathf.Clamp(cavH * _glueBottleFillVisual + squeezeSlosh, 0.010f, cavH - 0.002f);

            float centerUpright = cavMaxY - liqH * 0.5f;
            float centerInverted = cavMinY + liqH * 0.5f;
            float centerY = Mathf.Lerp(centerUpright, centerInverted, gravT);

            _glueInteriorTr.localPosition = new Vector3(0f, centerY, 0f);
            _glueInteriorTr.localRotation = Quaternion.identity;
            _glueInteriorTr.localScale = new Vector3(innerDiam, liqH * 0.5f, innerDiam);

            if (_glueInteriorCapTr != null)
            {
                // Rounded glossy meniscus on the free air-facing surface of the liquid
                float surfUpright = cavMaxY - liqH;
                float surfInverted = cavMinY + liqH;
                float surfY = Mathf.Lerp(surfUpright, surfInverted, gravT);
                _glueInteriorCapTr.localPosition = new Vector3(0f, surfY, 0f);
                _glueInteriorCapTr.localRotation = Quaternion.identity;
                _glueInteriorCapTr.localScale = new Vector3(innerDiam * 0.99f, 0.0075f + Mathf.Abs(squeezeSlosh), innerDiam * 0.99f);
            }
        }

        private void UpdateGlueStreamVisuals(bool activelySqueezing, bool hittingGroove)
        {
            UpdateGlueInteriorLiquid(activelySqueezing);
            if (_glueStreamTr == null || _glueStreamMesh == null || SecondaryAnimatedPart == null) return;

            Vector3 tipLocal = SecondaryAnimatedPart.localPosition;
            if (!_glueLagInitialized || !_isHoldingGlueBottle)
            {
                _glueStreamLagX = tipLocal.x;
                _glueStreamLagZ = tipLocal.z;
                _glueLagInitialized = _isHoldingGlueBottle;
            }
            else
            {
                // Viscous liquid trailing lag: landing point trails gently behind moving nozzle like thick honey!
                _glueStreamLagX = Mathf.Lerp(_glueStreamLagX, tipLocal.x, Time.deltaTime * 11f);
                _glueStreamLagZ = Mathf.Lerp(_glueStreamLagZ, tipLocal.z, Time.deltaTime * 11f);
            }

            bool showStream = _glueStream01 > 0.02f && _isHoldingGlueBottle;
            _glueStreamTr.gameObject.SetActive(showStream);

            float woodTopLocalY = (SlotAnchor != null ? SlotAnchor.localPosition.y : 0.05f) + 0.0148f;
            float targetEndY = hittingGroove ? woodTopLocalY : (tipLocal.y - 0.046f);
            float startY = tipLocal.y + 0.003f; // Clings slightly up into nozzle mouth
            float curEndY = Mathf.Lerp(startY - 0.006f, targetEndY, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_glueStream01 * 1.25f)));

            if (showStream)
            {
                Vector3 p0 = new Vector3(tipLocal.x, startY, tipLocal.z);
                Vector3 p2 = new Vector3(_glueStreamLagX, curEndY, _glueStreamLagZ);
                Vector3 p1 = new Vector3(
                    Mathf.Lerp(p0.x, p2.x, 0.35f),
                    Mathf.Lerp(p0.y, p2.y, 0.55f),
                    Mathf.Lerp(p0.z, p2.z, 0.35f));

                float pressureScale = Mathf.Lerp(0.80f, 1.25f, _pressure);
                // When stopping, the middle waist pinches thin like real viscous honey before snapping cleanly!
                float pinchFactor = Mathf.Pow(_glueStream01, 1.35f);

                for (int r = 0; r < GlueStreamRings; r++)
                {
                    float t = r / (float)(GlueStreamRings - 1);
                    float omt = 1f - t;
                    // Quadratic Bezier center curve
                    Vector3 center = omt * omt * p0 + 2f * omt * t * p1 + t * t * p2;

                    // Hourglass viscous honey profile: wide at nozzle mouth (t=0) -> slender glossy waist (t~0.5) -> wide wet pool flare (t=1)
                    float topFlare = Mathf.Exp(-t * 6.5f) * 0.0034f;
                    float botFlare = (hittingGroove ? Mathf.Exp(-(1f - t) * 7.0f) * 0.0046f : 0f) * _glueStream01;
                    float waist = 0.0024f * pressureScale * pinchFactor;
                    float wave = 1f + Mathf.Sin(t * 9.5f - Time.time * 12f) * 0.11f;
                    float rad = Mathf.Max(0.0005f, (waist + topFlare + botFlare) * wave);

                    for (int c = 0; c < GlueStreamRad; c++)
                    {
                        float ang = (c / (float)GlueStreamRad) * Mathf.PI * 2f;
                        float cx = Mathf.Cos(ang) * rad;
                        float cz = Mathf.Sin(ang) * rad;
                        _glueStreamVerts[r * GlueStreamRad + c] = new Vector3(center.x + cx, center.y, center.z + cz);
                    }
                }
                _glueStreamMesh.vertices = _glueStreamVerts;
                _glueStreamMesh.RecalculateNormals();
                _glueStreamMesh.RecalculateBounds();
            }

            if (_glueTipBeadTr != null)
            {
                bool showBead = _isHoldingGlueBottle;
                _glueTipBeadTr.gameObject.SetActive(showBead);
                if (showBead)
                {
                    float bSz = Mathf.Lerp(0.0068f, 0.0108f, _glueStream01);
                    _glueTipBeadTr.localPosition = new Vector3(tipLocal.x, tipLocal.y - bSz * 0.22f, tipLocal.z);
                    _glueTipBeadTr.localScale = new Vector3(bSz, bSz * 1.18f, bSz);
                }
            }

            if (_glueImpactMoundTr != null)
            {
                bool showMound = showStream && hittingGroove && _glueStream01 > 0.25f;
                _glueImpactMoundTr.gameObject.SetActive(showMound);
                if (showMound)
                {
                    float pulse = 1f + Mathf.Sin(Time.time * 16f) * 0.10f;
                    float mw = 0.0175f * Mathf.Lerp(0.85f, 1.25f, _pressure) * _glueStream01 * pulse;
                    float mh = 0.0068f * _glueStream01;
                    _glueImpactMoundTr.localPosition = new Vector3(_glueStreamLagX, woodTopLocalY + mh * 0.28f, _glueStreamLagZ);
                    _glueImpactMoundTr.localScale = new Vector3(mw * 1.25f, mh, mw);
                }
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
                if (SecondaryAnimatedPart != null && _capturedSecondaryOrigin && GetComponentInChildren<BenchViseController>() == null)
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
                if (AnimatedLeverOrHead != null) AnimatedLeverOrHead.gameObject.SetActive(!_leadFitAnimActive && (SlottedItem == null || SlottedItem.Stage == PencilStage.RawBlock));
                if (StationSign != null) StationSign.SetActive(!inFocus && !_leadFitAnimActive);
                if (DiegeticBoardRoot != null) DiegeticBoardRoot.SetActive(SlottedItem != null && SlottedItem.Stage == PencilStage.RawBlock);

                if (_leadFitAnimActive && SlottedItem != null && SlottedItem.Stage == PencilStage.LeadFitted)
                {
                    _leadFitAnimT = Mathf.MoveTowards(_leadFitAnimT, 1f, Time.deltaTime / 1.15f);
                    float dropT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_leadFitAnimT / 0.55f));
                    SlottedItem.SetLeadCoreAnimOffset((1f - dropT) * 0.018f, -(1f - dropT) * 0.048f, (1f - dropT) * 4f);
                    if (!_leadFitSnapped && _leadFitAnimT >= 0.55f)
                    {
                        _leadFitSnapped = true;
                        SlottedItem.SetLeadCoreAnimOffset(0f, 0f, 0f);
                        PencilRoomAudio.Instance?.PlayWoodBump(_leadFitBadGroove ? 0.85f : 0.6f);
                        gm?.Player?.AddCameraImpulse(0.006f);
                        EmitColoredParticles(new Color(0.24f, 0.25f, 0.27f), 5);
                        if (_leadFitBadGroove)
                            gm?.TriggerImpactStamp("LẮP CHÌ HƠI LỆCH!", new Color(0.96f, 0.55f, 0.25f), false);
                        else
                            gm?.TriggerImpactStamp("LẮP LÕI CHÌ KHÍT RÃNH!", new Color(0.30f, 0.88f, 0.95f), true);
                    }
                    if (_leadFitAnimT >= 1f)
                    {
                        _leadFitAnimActive = false;
                        SlottedItem.SetLeadCoreAnimOffset(0f, 0f, 0f);
                        if (pl != null && pl.IsFocusMode && pl.FocusedStation == this)
                            pl.ExitFocusMode();
                    }
                }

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
                        float s = Mathf.Lerp(0.42f, 1.15f, Mathf.Clamp01(_curlAccum / 0.24f));
                        LiveBladeCurl.localScale = Vector3.one * s;
                    }
                }
                _activelyCuttingWood = false;
            }

            if (Kind == StationKind.LeadKiln)
            {
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    // DOTween-style smooth OutCubic furnace door rotation (90° open in 0.55s, 0° closed in 0.42s)
                    int desiredState = _kilnDoorClosed ? 1 : 0;
                    if (_kilnDoorTweenState != desiredState)
                    {
                        bool wasClosed = _kilnDoorTweenState == 1;
                        _kilnDoorTweenState = desiredState;
                        Vector3 baseEul = _baseToolLocalRot.eulerAngles;
                        if (_kilnDoorClosed)
                        {
                            AnimatedLeverOrHead.DOLocalRotate(new Vector3(baseEul.x, baseEul.y, baseEul.z), 0.42f)
                                .SetEase(TweenEase.InOutQuad);
                        }
                        else
                        {
                            AnimatedLeverOrHead.DOLocalRotate(new Vector3(baseEul.x, baseEul.y + 90f, baseEul.z), 0.55f)
                                .SetEase(TweenEase.OutCubic);
                        }
                    }
                }
                if (KilnTempKnob != null)
                {
                    // Sculpted pointer rests at 7:30 (0°) = Level 1 (Lowest), rotates CLOCKWISE (-Z) to 12:00 (-135°) = Level 2, 4:30 (-270°) = Level 3!
                    float targetTempZ = _kilnHeatLevel == 1 ? 0f : (_kilnHeatLevel == 2 ? -135f : -270f);
                    _kilnTempAngleZ = Mathf.Lerp(_kilnTempAngleZ, targetTempZ, Time.deltaTime * 14f);
                    KilnTempKnob.localRotation = Quaternion.Euler(0f, 0f, _kilnTempAngleZ);
                }
                if (KilnTimeKnob != null)
                {
                    float setTimeZ = _kilnTimeLevel == 1 ? 0f : (_kilnTimeLevel == 2 ? -135f : -270f);
                    // While baking, timer knob winds counter-clockwise smoothly back to 0° (7:30 = OFF)!
                    float targetTimeZ = _kilnAutoBaking ? Mathf.Lerp(setTimeZ, 0f, _kilnBakeProgress) : setTimeZ;
                    _kilnTimeAngleZ = Mathf.Lerp(_kilnTimeAngleZ, targetTimeZ, Time.deltaTime * 14f);
                    KilnTimeKnob.localRotation = Quaternion.Euler(0f, 0f, _kilnTimeAngleZ);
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
                if (StatusLampRenderer != null)
                {
                    var smat = StatusLampRenderer.material;
                    if (_kilnAutoBaking)
                    {
                        Color greenCol = new Color(0.18f, 0.96f, 0.42f);
                        if (smat.HasProperty("_BaseColor")) smat.SetColor("_BaseColor", greenCol);
                        if (smat.HasProperty("_Color")) smat.SetColor("_Color", greenCol);
                        if (smat.HasProperty("_EmissionColor"))
                        {
                            smat.EnableKeyword("_EMISSION");
                            smat.SetColor("_EmissionColor", greenCol * 3.2f);
                        }
                    }
                    else
                    {
                        Color offCol = new Color(0.28f, 0.14f, 0.12f);
                        if (smat.HasProperty("_BaseColor")) smat.SetColor("_BaseColor", offCol);
                        if (smat.HasProperty("_Color")) smat.SetColor("_Color", offCol);
                        if (smat.HasProperty("_EmissionColor"))
                        {
                            smat.EnableKeyword("_EMISSION");
                            smat.SetColor("_EmissionColor", new Color(0.18f, 0.04f, 0.03f));
                        }
                    }
                }
                if (_kilnAutoBaking && SlottedItem != null && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
                {
                    _kilnDoorClosed = true;
                    var fCtrl = GetComponentInChildren<FurnaceController>(true);
                    float liveTemp = fCtrl != null ? fCtrl.CurrentTemperatureC : _kilnTempC;
                    _kilnTempC = liveTemp;
                    FurnaceTempZone targetZone = FurnaceController.GetTargetZoneForFormula(SlottedItem.GraphiteScoops, SlottedItem.ClayScoops);
                    FurnaceTempZone curZone = FurnaceController.GetZoneForTemp(liveTemp);

                    _kilnBakeElapsed += Time.deltaTime;
                    if (curZone == targetZone)
                        _kilnInTargetZoneSec += Time.deltaTime;
                    if (curZone == FurnaceTempZone.Overheat_Red)
                        _kilnOverheatSec += Time.deltaTime;

                    _kilnBakeProgress = Mathf.Clamp01(_kilnBakeElapsed / Mathf.Max(5f, _kilnBakeDurationSec));
                    if (_kilnBakeProgress >= 1f)
                    {
                        _kilnAutoBaking = false;
                        PencilRoomAudio.Instance?.PlayInspectBell(true);
                        CompleteKilnBaking(PencilRoomGameManager.Instance, null);
                    }
                }
                if (_kilnExtractActive)
                {
                    _kilnTraySlideT = Mathf.MoveTowards(_kilnTraySlideT, 1f, Time.deltaTime / 1.25f);
                    _kilnTempC = Mathf.MoveTowards(_kilnTempC, 230f, Time.deltaTime * 620f);
                    if (_kilnTraySlideT < 0.75f && Random.value < 0.28f)
                        EmitColoredParticles(new Color(0.84f, 0.86f, 0.90f), 2);
                    if (_kilnTraySlideT >= 1f)
                    {
                        _kilnExtractActive = false;
                        var gmK = PencilRoomGameManager.Instance;
                        if (gmK != null && gmK.Player != null && gmK.Player.IsFocusMode && gmK.Player.FocusedStation == this)
                            gmK.Player.ExitFocusMode();
                        if (gmK != null && SlottedItem != null)
                        {
                            if (_kilnExtractIdeal)
                                gmK.NotifyToast($"Lõi {SlottedItem.Grade} đã trượt ra cửa lò & hạ nhiệt! Bấm [E] lấy lắp vào Trạm 1.", new Color(0.32f, 0.94f, 0.58f));
                            else
                                gmK.NotifyToast($"Lõi {SlottedItem.Grade} đã ra ngoài (hơi giòn/cong do bột hoặc nhiệt lò). Bấm [E] lấy sang Trạm 1.", new Color(0.95f, 0.60f, 0.28f));
                        }
                    }
                }
                if (SlottedItem != null)
                {
                    bool slidOut = SlottedItem.PartKind == RawPartKind.GraphiteRod;
                    float slideAmt = slidOut ? Mathf.SmoothStep(0f, 1f, _kilnExtractActive ? _kilnTraySlideT : 1f) : 0f;
                    Vector3 rodPos = new Vector3(0f, Mathf.Lerp(0f, -0.015f, slideAmt), Mathf.Lerp(0f, -0.25f, slideAmt));
                    SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, rodPos, Time.deltaTime * 14f);
                }
            }

            if (Kind == StationKind.GraphiteCutter)
            {
                bool isPowder = SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch;
                bool isRolling = isPowder && _bakeryStage == 1;
                if (isRolling && _doughTransferT < 1f)
                {
                    _doughTransferT = Mathf.MoveTowards(_doughTransferT, 1f, Time.deltaTime / 1.05f);
                    _pestlePlunge = 0f;
                }
                if (SlottedItem != null && isPowder)
                {
                    SlottedItem.transform.localScale = Vector3.one * 1.48f;
                    // SlottedItem is parented under SlotAnchor (-0.56, 0.170, 0.08).
                    // Phase 1: inside mortar bowl. Transfer: arcs visibly into top funnel hopper (0.282, 0.440, 0.280)!
                    Vector3 bowlPos = new Vector3(0f, 0.005f, 0f);
                    Vector3 hopperPos = new Vector3(0.842f, 0.270f, 0.200f);
                    Vector3 boardPos = hopperPos;

                    if (isRolling && _doughTransferT >= 1f)
                    {
                        float remain01 = Mathf.Clamp01(1f - (_extrudedRodsInBatch + _extrudeProgress) / 3f);
                        float hScale = Mathf.Lerp(0.18f, 1.25f, remain01);
                        SlottedItem.transform.localScale = new Vector3(hScale, hScale * 0.85f, hScale);
                        SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, hopperPos - Vector3.up * ((1f - remain01) * 0.10f), Time.deltaTime * 12f);
                    }

                    if (isRolling && _doughTransferT < 1f)
                    {
                        float arcT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((_doughTransferT - 0.12f) / 0.74f));
                        Vector3 arcPos = Vector3.Lerp(bowlPos, boardPos, arcT);
                        arcPos.y += Mathf.Sin(arcT * Mathf.PI) * 0.18f;
                        SlottedItem.transform.localPosition = arcPos;
                        SlottedItem.transform.localRotation = Quaternion.Euler(0f, 0f, -arcT * 180f);
                        if (arcT >= 0.99f && !_doughLandedFxPlayed)
                        {
                            _doughLandedFxPlayed = true;
                            SlottedItem.transform.localRotation = Quaternion.identity;
                            SlottedItem.LiveKneadSquish = 0.72f;
                            SlottedItem.RefreshVisuals();
                            PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                            EmitColoredParticles(new Color(0.92f, 0.92f, 0.90f), 8);
                        }
                    }
                    else
                    {
                        Vector3 doughTarget = isRolling ? boardPos : bowlPos;
                        SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, doughTarget, Time.deltaTime * 14f);
                        SlottedItem.transform.localRotation = Quaternion.Slerp(SlottedItem.transform.localRotation, Quaternion.identity, Time.deltaTime * 14f);
                    }
                }
                if (_catchTrayItem != null)
                {
                    _catchTrayItem.transform.localScale = Vector3.one;
                    _catchTrayItem.transform.localPosition = Vector3.Lerp(_catchTrayItem.transform.localPosition, new Vector3(0.842f, -0.170f, -0.420f), Time.deltaTime * 14f);
                }
                if (DiegeticBoardRoot != null)
                {
                    // Hide the empty static catch tray while the filled ceramic tray (1..4 rods) sits in its exact spot!
                    bool showEmptyCatch = _catchTrayItem == null;
                    if (DiegeticBoardRoot.activeSelf != showEmptyCatch) DiegeticBoardRoot.SetActive(showEmptyCatch);
                }
                if (SecondaryAnimatedPart != null)
                {
                    // Spin the separated Grinder gear wheel + hand crank smoothly around its true axle (local Z)!
                    SecondaryAnimatedPart.localRotation = Quaternion.Euler(0f, 0f, -_crankAngleDeg);
                }
            }
            if (Kind == StationKind.InspectionTray)
            {
                Transform sharpRoot = GetSharpenerRoot();
                if (sharpRoot != null)
                {
                    if (AnimatedLeverOrHead == null)
                        AnimatedLeverOrHead = sharpRoot.Find("CrankHandle");
                    if (SecondaryAnimatedPart == null)
                        SecondaryAnimatedPart = sharpRoot.Find("ShavingsTray");
                    if (!_capturedToolOrigin && AnimatedLeverOrHead != null)
                        CaptureToolOrigin();
                    if (!_sharpenerTrayCaptured && SecondaryAnimatedPart != null)
                    {
                        _sharpenerTrayBaseLocalPos = SecondaryAnimatedPart.localPosition;
                        _sharpenerTrayCaptured = true;
                    }
                }

                // Spin CrankHandle cleanly around its exact Blender local Z axle!
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    if (sharpRoot != null)
                        AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(0f, 0f, -_crankAngleDeg);
                    else
                        AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(_crankAngleDeg, 0f, 0f);
                }

                if (_sharpenerVibeTimer > 0f)
                {
                    _sharpenerVibeTimer = Mathf.Max(0f, _sharpenerVibeTimer - Time.deltaTime);
                    if (_sharpenerTrayCaptured && SecondaryAnimatedPart != null)
                    {
                        float j = _sharpenerVibeTimer > 0.01f ? Mathf.Sin(Time.time * 62f) * 0.008f : 0f;
                        SecondaryAnimatedPart.localPosition = _sharpenerTrayBaseLocalPos + new Vector3(j, 0f, j * 0.5f);
                    }
                }
                else if (_sharpenerTrayCaptured && SecondaryAnimatedPart != null)
                {
                    SecondaryAnimatedPart.localPosition = Vector3.Lerp(SecondaryAnimatedPart.localPosition, _sharpenerTrayBaseLocalPos, Time.deltaTime * 16f);
                }

                if (SlottedItem != null && SlottedItem.Stage >= PencilStage.Sanded)
                {
                    if (sharpRoot != null && IsSharpenerPhase)
                    {
                        // Smoothly animate pencil insertion into the real open circular hole on +Z face of SM_Station6_PencilSharpener!
                        float targetInsert = _sharpenerInserted ? 1f : 0f;
                        _sharpenerInsertT = Mathf.MoveTowards(_sharpenerInsertT, targetInsert, Time.deltaTime * 2.8f);
                        float eased = Mathf.SmoothStep(0f, 1f, _sharpenerInsertT);

                        Vector3 holeRimWorld = sharpRoot.TransformPoint(new Vector3(0.1273f, 0.2094f, 0.3577f));
                        Vector3 holeOutDir = sharpRoot.forward; // +Z extends outward from the circular pencil hole
                        Vector3 sharpUp = sharpRoot.up;

                        // Dynamic front-tip distance based on real physical shortening & cone length!
                        float itemScale = Mathf.Max(0.25f, SlottedItem.transform.lossyScale.x);
                        float frontTipAbsX = Mathf.Abs(SlottedItem.GetFrontTipLocalX());
                        float shortenX = Mathf.Clamp(SlottedItem.SharpenedLengthLoss, 0f, 0.58f) * 0.19f;
                        // Pulled out: real physical front tip hovers cleanly ~5.5cm outside the hole so player can visually inspect the freshly shaved cone & needle!
                        float outDistWaiting = (frontTipAbsX + 0.036f) * itemScale;
                        // Inserted: barrel feeds deeper inside the steel blades as wood is shaved off (ferrule visibly approaches the sharpener mouth!)
                        float outDistInserted = Mathf.Max(-0.075f, (0.090f - shortenX - 0.036f - SlottedItem.TipSharpness * 0.014f)) * itemScale;
                        float vibe = _sharpenerVibeTimer > 0.01f ? Mathf.Sin(Time.time * 58f) * (0.0018f + _sharpenerTipStress * 0.0024f) : 0f;
                        Vector3 targetWorldPos = holeRimWorld + holeOutDir * (Mathf.Lerp(outDistWaiting, outDistInserted, eased) + vibe) - sharpUp * (0.010f * itemScale);
                        Quaternion targetWorldRot = sharpRoot.rotation * Quaternion.Euler(0f, -90f, 0f);

                        SlottedItem.transform.position = Vector3.Lerp(SlottedItem.transform.position, targetWorldPos, Time.deltaTime * 16f);
                        SlottedItem.transform.rotation = Quaternion.Slerp(SlottedItem.transform.rotation, targetWorldRot, Time.deltaTime * 16f);
                        if (_sharpenerInserted)
                        {
                            // Tactile blade chatter while cranking (vibrates harder as stress climbs toward snapping!)
                            float chatterAmp = 2.4f + _sharpenerTipStress * 8.0f;
                            SlottedItem.VisualRollAngleDeg = _sharpenerVibeTimer > 0.01f ? Mathf.Sin(Time.time * 48f) * chatterAmp : 0f;
                        }
                        else
                        {
                            // Slow gentle rotation when pulled out so player can inspect 360 deg of the cone & lead tip (plus RMB drag!)
                            _sharpenerInspectRoll = (_sharpenerInspectRoll + Time.deltaTime * 28f) % 360f;
                            SlottedItem.VisualRollAngleDeg = _sharpenerInspectRoll;
                        }
                    }
                    else
                    {
                        // Resting horizontally on the inspection desk mat (waiting for FerruleKit OR freshly sharpened & pulled out!)
                        _sharpenerInsertT = Mathf.MoveTowards(_sharpenerInsertT, 0f, Time.deltaTime * 3.5f);
                        SlottedItem.VisualRollAngleDeg = Mathf.Lerp(SlottedItem.VisualRollAngleDeg, 0f, Time.deltaTime * 10f);
                        SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, Vector3.zero, Time.deltaTime * 10f);
                        SlottedItem.transform.localRotation = Quaternion.Slerp(SlottedItem.transform.localRotation, Quaternion.identity, Time.deltaTime * 10f);
                    }
                }
            }
            if (Kind == StationKind.GlueAndPress)
            {
                if (_leadFitAnimActive && SlottedItem != null && SlottedItem.Stage == PencilStage.LeadFitted)
                {
                    _leadFitAnimT = Mathf.MoveTowards(_leadFitAnimT, 1f, Time.deltaTime / 1.05f);
                    float dropT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_leadFitAnimT / 0.58f));
                    SlottedItem.SetLeadCoreAnimOffset((1f - dropT) * 0.055f, 0f, (1f - dropT) * 5f);
                    if (!_leadFitSnapped && _leadFitAnimT >= 0.58f)
                    {
                        _leadFitSnapped = true;
                        SlottedItem.SetLeadCoreAnimOffset(0f, 0f, 0f);
                        PencilRoomAudio.Instance?.PlayWoodBump(_leadFitBadGroove ? 0.85f : 0.6f);
                        var gmG = PencilRoomGameManager.Instance;
                        gmG?.Player?.AddCameraImpulse(0.006f);
                        EmitColoredParticles(new Color(0.24f, 0.25f, 0.27f), 5);
                        if (_leadFitBadGroove)
                            gmG?.TriggerImpactStamp("LẮP CHÌ HƠI LỆCH!", new Color(0.96f, 0.55f, 0.25f), false);
                        else
                            gmG?.TriggerImpactStamp("LẮP LÕI CHÌ KHÍT RÃNH!", new Color(0.30f, 0.88f, 0.95f), true);
                    }
                    if (_leadFitAnimT >= 1f)
                    {
                        _leadFitAnimActive = false;
                        SlottedItem.SetLeadCoreAnimOffset(0f, 0f, 0f);
                        var gmEnd = PencilRoomGameManager.Instance;
                        if (gmEnd != null && !IsPlayerOnFrontWorkSide(gmEnd.Player))
                            gmEnd.NotifyToast("Đã lắp chì xong! Đi vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) rồi bấm [F / LMB] để tra keo!", new Color(0.95f, 0.78f, 0.30f));
                        else
                            gmEnd?.NotifyToast("Pha 2: Click [Chuột trái] cầm lọ keo trên bàn, rồi giữ [Chuột phải / F] bóp keo đủ 10/10 đốt!", new Color(0.95f, 0.84f, 0.34f));
                    }
                }
                if (_pressClampPending && SlottedItem != null && SlottedItem.Stage == PencilStage.Assembled)
                {
                    if (_lidDropT < 1f)
                    {
                        _lidDropT = Mathf.MoveTowards(_lidDropT, 1f, Time.deltaTime / 0.55f);
                        float ld = Mathf.SmoothStep(0f, 1f, _lidDropT);
                        // Drop onto a visibly UNPRESSED loose gap (liftY=0.018, tilt=4.2 deg) until the screw press physically crushes it shut!
                        SlottedItem.SetTopWoodAnimOffset(Mathf.Lerp(0.072f, 0.018f, ld), Mathf.Lerp(14f, 4.2f, ld));
                        if (_lidDropT >= 1f && !_lidDroppedFx)
                        {
                            _lidDroppedFx = true;
                            PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                            PencilRoomGameManager.Instance?.Player?.AddCameraImpulse(0.006f);
                            EmitColoredParticles(new Color(0.94f, 0.92f, 0.86f), 5);
                        }
                    }
                    else
                    {
                        // Physically close the unpressed wood gap as the PressPlate cranks down;
                        // once locked to cure / dry, keep the glued top wood seated shut while the metal plate rises off!
                        float effectiveClose = (_pressState == PressCycleState.CuringGlue || _pressState == PressCycleState.Unclamping)
                            ? Mathf.Max(_pressVisualProgress, _pressLockedForce)
                            : _pressVisualProgress;
                        float closeT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.82f, effectiveClose));
                        SlottedItem.SetTopWoodAnimOffset(Mathf.Lerp(0.018f, 0f, closeT), Mathf.Lerp(4.2f, 0f, closeT));
                    }
                }
                if (SecondaryAnimatedPart != null && _glueAnchorsInitialized)
                {
                    var gmNoz = PencilRoomGameManager.Instance;
                    bool focusedGlue = gmNoz != null && gmNoz.Player != null && gmNoz.Player.IsFocusMode && gmNoz.Player.FocusedStation == this
                        && SlottedItem != null && SlottedItem.Stage == PencilStage.LeadFitted && !_leadFitAnimActive;
                    if (!focusedGlue)
                    {
                        _isHoldingGlueBottle = false;
                        _isSqueezingGlue = false;
                        _isSqueezingInAir = false;
                    }

                    // Glue bottle ALWAYS stays physically visible on the workbench (never vanishes!)
                    if (!SecondaryAnimatedPart.gameObject.activeSelf)
                        SecondaryAnimatedPart.gameObject.SetActive(true);

                    bool activelySqueezing = _isHoldingGlueBottle && focusedGlue && (_isSqueezingGlue || _isSqueezingInAir);
                    _glueStream01 = Mathf.MoveTowards(_glueStream01, activelySqueezing ? 1f : 0f, Time.deltaTime * (activelySqueezing ? 12f : 9f));

                    if (_isHoldingGlueBottle && focusedGlue)
                    {
                        // Hover slightly higher when aiming, dip close & visibly squish bottle inward when squeezing glue out!
                        float liftY = activelySqueezing ? 0.008f : 0.032f;
                        Vector3 targetPos = new Vector3(
                            _glueWorkBaseLocalPos.x + _glueNozzleX,
                            _glueWorkBaseLocalPos.y + liftY,
                            _glueWorkBaseLocalPos.z + _glueNozzleZ);
                        float pulse = activelySqueezing ? Mathf.Sin(Time.time * 22f) * 0.025f : 0f;
                        Quaternion targetRot = activelySqueezing
                            ? Quaternion.Euler(9f + pulse * 40f, 0f, 10f)
                            : Quaternion.Euler(0f, 0f, 14f);
                        Vector3 targetScale = activelySqueezing
                            ? new Vector3(0.78f - pulse, 1.07f + pulse, 0.80f - pulse)
                            : Vector3.one;

                        SecondaryAnimatedPart.localPosition = Vector3.Lerp(SecondaryAnimatedPart.localPosition, targetPos, Time.deltaTime * 18f);
                        SecondaryAnimatedPart.localRotation = Quaternion.Slerp(SecondaryAnimatedPart.localRotation, targetRot, Time.deltaTime * 16f);
                        SecondaryAnimatedPart.localScale = Vector3.Lerp(SecondaryAnimatedPart.localScale, targetScale, Time.deltaTime * 18f);
                    }
                    else
                    {
                        // Smoothly return upright onto the workbench beside the glue press
                        SecondaryAnimatedPart.localPosition = Vector3.Lerp(SecondaryAnimatedPart.localPosition, _glueRestLocalPos, Time.deltaTime * 11f);
                        SecondaryAnimatedPart.localRotation = Quaternion.Slerp(SecondaryAnimatedPart.localRotation, _glueRestLocalRot, Time.deltaTime * 11f);
                        SecondaryAnimatedPart.localScale = Vector3.Lerp(SecondaryAnimatedPart.localScale, Vector3.one, Time.deltaTime * 12f);
                    }

                    UpdateGlueStreamVisuals(activelySqueezing, _isSqueezingGlue && focusedGlue);
                    _isSqueezingGlue = false;
                    _isSqueezingInAir = false;
                }
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    // Tick background glue curing timer even when player leaves Focus Mode to multitask!
                    if (_pressClampPending && _pressState == PressCycleState.CuringGlue && SlottedItem != null)
                    {
                        _pressCureProgress = Mathf.MoveTowards(_pressCureProgress, 1f, Time.deltaTime / PressCureDurationSec);
                        if (_pressCureProgress >= 1f)
                        {
                            _pressState = PressCycleState.Unclamping;
                            PencilRoomAudio.Instance?.PlayInspectBell(true);
                            PencilRoomGameManager.Instance?.NotifyToast("KEO ĐÃ KHÔ 100%! Vào Trạm 3 [F / Chuột trái] rồi xoay NGƯỢC chiều kim đồng hồ mở kẹp!", new Color(0.32f, 0.94f, 0.62f));
                        }
                    }

                    if (_pressClampPending && _lidDropT >= 1f)
                    {
                        _pressVisualProgress = Mathf.MoveTowards(_pressVisualProgress, _pressClampProgress, Time.deltaTime * 6.5f);
                    }
                    else if (_autoClampTimer > 0f)
                    {
                        _autoClampTimer = Mathf.Max(0f, _autoClampTimer - Time.deltaTime);
                        float norm = 1f - (_autoClampTimer / 0.55f); // 0..1
                        // Quick screw down (0..0.42), brief lock (0.42..0.58), smooth unscrew up (0.58..1.0)
                        if (norm < 0.42f)
                            _pressVisualProgress = Mathf.SmoothStep(0f, 0.80f, norm / 0.42f);
                        else if (norm < 0.58f)
                            _pressVisualProgress = 0.80f;
                        else
                            _pressVisualProgress = Mathf.SmoothStep(0.80f, 0f, (norm - 0.58f) / 0.42f);
                    }
                    else if (_pressHoldImpactTimer > 0f)
                    {
                        _pressHoldImpactTimer = Mathf.Max(0f, _pressHoldImpactTimer - Time.deltaTime);
                    }
                    else if (_pressVisualProgress > 0f)
                    {
                        // Smooth mechanical unscrew & lift back to resting open height
                        _pressVisualProgress = Mathf.MoveTowards(_pressVisualProgress, 0f, Time.deltaTime * 2.25f);
                    }

                    _pressRumbleAmp = Mathf.MoveTowards(_pressRumbleAmp, 0f, Time.deltaTime * 9f);
                    float stroke = PressStrokeDistance > 0.001f ? PressStrokeDistance : 0.072f;
                    float eased = Mathf.SmoothStep(0f, 1f, _pressVisualProgress);
                    float dropY = -stroke * eased;
                    float rumble = _pressRumbleAmp > 0.001f ? Mathf.Sin(Time.time * 48f) * 0.0024f * _pressRumbleAmp : 0f;
                    AnimatedLeverOrHead.localPosition = _baseToolLocalPos + new Vector3(rumble * 0.65f, dropY + rumble, 0f);

                    if (PressScrewSpinPivot != null && _capturedScrewOrigin)
                    {
                        // 2.5 full clockwise turns (900 deg) synced with vertical screw travel + tactile strain jitter when heavy
                        float strainJitter = _pressRumbleAmp > 0.55f ? Mathf.Sin(Time.time * 58f) * 1.4f * _pressRumbleAmp : 0f;
                        float screwSpinDeg = eased * 900f + strainJitter;
                        PressScrewSpinPivot.localRotation = _baseScrewLocalRot * Quaternion.Euler(0f, screwSpinDeg, 0f);
                    }
                }
            }
            if (Kind == StationKind.TrimAndSand)
            {
                float rpmTarget = _sanderMotorOn ? 1f : 0f;
                float rpmRate = _sanderMotorOn ? 1.55f : 0.90f;
                _sanderRpm01 = Mathf.MoveTowards(_sanderRpm01, rpmTarget, Time.deltaTime * rpmRate);
                if (_sanderRpm01 > 0.01f && AnimatedLeverOrHead != null)
                {
                    // Spin Sander_Drum smoothly around its true cylinder axis (local Z)!
                    AnimatedLeverOrHead.Rotate(0f, 0f, 1650f * _sanderRpm01 * Time.deltaTime, Space.Self);
                }

                if (SlottedItem != null && SlottedItem.Stage < PencilStage.Sanded)
                {
                    float zPush = _latheEngaged ? 0.036f : 0f;
                    SlottedItem.transform.localPosition = Vector3.Lerp(
                        SlottedItem.transform.localPosition,
                        new Vector3(_sandSlideX, 0f, zPush),
                        Time.deltaTime * 16f);
                    _latheEngaged = false;
                }
            }

            if (AnimatedLeverOrHead == null || !_capturedToolOrigin) return;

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
                bool kneading = SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && _bakeryStage == 0;
                if (kneading)
                {
                    float r = 0.032f * (1f - _pestlePlunge * 0.25f);
                    float px = Mathf.Cos(_pestleAngle) * r;
                    float pz = Mathf.Sin(_pestleAngle) * r;
                    float py = -_pestlePlunge * 0.026f;
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _baseToolLocalPos + new Vector3(px, py, pz), Time.deltaTime * 18f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot * Quaternion.Euler(Mathf.Sin(_pestleAngle) * 14f, 0f, -Mathf.Cos(_pestleAngle) * 14f), Time.deltaTime * 16f);
                }
                else
                {
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _baseToolLocalPos + new Vector3(0f, 0.055f, 0f), Time.deltaTime * 10f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot, Time.deltaTime * 10f);
                }
            }
            else if (Kind == StationKind.PaintAndFerrule)
            {
                var gmP = PencilRoomGameManager.Instance;
                bool focusedPaint = gmP != null && gmP.Player != null && gmP.Player.IsFocusMode && gmP.Player.FocusedStation == this
                    && SlottedItem != null && SlottedItem.Stage == PencilStage.Sanded;
                if (!focusedPaint)
                {
                    _isHoldingPaintBrush = false;
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, Time.deltaTime * 10f);
                    _brushDippingNow = false;
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, Time.deltaTime * 10f);
                }

                if (_paintRippleRing != null && _paintRippleRing.gameObject.activeSelf)
                {
                    _paintRippleT += Time.deltaTime * 2.2f;
                    if (_paintRippleT >= 1f)
                    {
                        _paintRippleRing.gameObject.SetActive(false);
                    }
                    else
                    {
                        float r = Mathf.Lerp(0.012f, 0.056f, Mathf.SmoothStep(0f, 1f, _paintRippleT));
                        _paintRippleRing.localScale = new Vector3(r, 0.0010f, r);
                        if (_paintRippleMat != null)
                        {
                            Color rc = _paintRippleColor;
                            rc.a = (1f - _paintRippleT) * 0.24f;
                            if (_paintRippleMat.HasProperty("_BaseColor")) _paintRippleMat.SetColor("_BaseColor", rc);
                            if (_paintRippleMat.HasProperty("_Color")) _paintRippleMat.SetColor("_Color", rc);
                        }
                    }
                }

                if (!_isHoldingPaintBrush && !_crimpPending)
                {
                    // Rest naturally beside the paint tray on the workbench
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, _paintBrushRestLocalPos, Time.deltaTime * 10f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _paintBrushRestLocalRot, Time.deltaTime * 10f);
                }
                else if (_isHoldingPaintBrush && focusedPaint)
                {
                    Vector3 targetPos;
                    Quaternion targetRot;
                    if (_brushDippingNow && _brushActionMode > 0)
                    {
                        Vector3 actPos = _brushActionMode == 1 && _brushDipPotIdx >= 0 && _brushDipPotIdx < _paintPotLocalPos.Length
                            ? _paintPotLocalPos[_brushDipPotIdx]
                            : _brushActionLocalPos;
                        float freq = _brushActionMode == 3 ? 21f : (_brushActionMode == 2 ? 11f : 13f);
                        float rad = _brushActionMode == 2 ? 0.014f : (_brushActionMode == 4 ? 0.011f : 0.006f);
                        float depthY = _brushActionMode == 4 ? 0.002f : (_brushActionMode == 2 ? 0.001f : -0.012f);
                        float swirlX = Mathf.Cos(Time.time * freq) * rad;
                        float swirlZ = Mathf.Sin(Time.time * freq) * rad;
                        targetPos = new Vector3(actPos.x + swirlX, actPos.y + depthY, actPos.z + swirlZ);
                        float tilt = _brushActionMode == 4 ? 26f : 9f;
                        targetRot = Quaternion.Euler(tilt + Mathf.Sin(Time.time * freq) * 4f, 0f, -12f + Mathf.Cos(Time.time * freq) * 5f);
                    }
                    else
                    {
                        float hoverY = _brushPress01 > 0.1f
                            ? (SlotAnchor != null ? SlotAnchor.localPosition.y + 0.0175f : 0.080f)
                            : _brushCursorLocalPos.y;
                        targetPos = new Vector3(_brushCursorLocalPos.x, hoverY, _brushCursorLocalPos.z);
                        // Natural hand-held artist brush posture: leans with horizontal stroke drag!
                        float dragLeanZ = Mathf.Clamp(_brushVelX * 190f, -24f, 24f);
                        float pressPitch = Mathf.Lerp(22f, 34f, _brushPress01);
                        targetRot = Quaternion.Euler(pressPitch, -8f, -18f + dragLeanZ);
                    }
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, targetPos, Time.deltaTime * 22f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, targetRot, Time.deltaTime * 18f);
                }

                UpdatePaintBrushTipVisuals();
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

        /// <summary>
        /// Stage 1 continuous water pouring while holding the Blue Water Can and holding [LMB] over the Station 2 mixing bowl.
        /// Moisture sweet spot: 35% - 75%. Under 35% = too dry/cracks; Over 75% = too wet/mushy (add dry powder to rescue!).
        /// </summary>
        public void PourWaterContinuous(float dt, PencilRoomGameManager gm)
        {
            if (Kind != StationKind.GraphiteCutter || _bakeryStage != 0 || gm == null) return;

            if (SlottedItem == null)
            {
                var pouch = gm.SpawnItem(RawPartKind.PowderPouch, SlotAnchor.position);
                pouch.Grade = GraphiteGrade.HB;
                pouch.GraphiteScoops = 0;
                pouch.ClayScoops = 0;
                pouch.WaterScoops = 1;
                pouch.GraphiteRatio = 0.50f;
                pouch.MixMoisture = 0.16f;
                pouch.MixHomogeneity = 0f;
                pouch.IsClamped = true;
                pouch.Rb.isKinematic = true;
                pouch.Rb.useGravity = false;
                pouch.transform.SetParent(SlotAnchor, false);
                pouch.transform.localPosition = Vector3.zero;
                pouch.transform.localRotation = Quaternion.identity;
                pouch.IsKneadingInBowl = true;
                SlottedItem = pouch;
                _mixMoisture = 0.16f;
            }

            if (SlottedItem.PartKind != RawPartKind.PowderPouch) return;

            float prevM = _mixMoisture;
            _mixMoisture = Mathf.Clamp01(_mixMoisture + dt * 0.24f);
            SlottedItem.MixMoisture = _mixMoisture;
            if (_mixMoisture >= 0.35f && SlottedItem.WaterScoops <= 0)
                SlottedItem.WaterScoops = 1;
            SlottedItem.RefreshVisuals();

            _waterPourSoundTimer -= dt;
            if (_waterPourSoundTimer <= 0f)
            {
                _waterPourSoundTimer = 0.16f;
                PencilRoomAudio.Instance?.PlayMixSquish(Mathf.Lerp(0.75f, 1.15f, _mixMoisture));
                EmitColoredParticles(new Color(0.32f, 0.72f, 0.90f), 4);
            }

            if (prevM < 0.35f && _mixMoisture >= 0.35f)
                UIManager.GetOrCreate().ShowNotification("Độ ẩm đã vào vùng CHUẨN (35%–75%)! Có thể nhả chuột và nhào hỗn hợp.", ToastType.Success, 2.8f);
            else if (prevM <= 0.75f && _mixMoisture > 0.75f)
                UIManager.GetOrCreate().ShowNotification("Đổ quá tay — bột bị NHÃO (>75%)! Múc thêm Than chì hoặc Đất sét khô vào bát để chữa cháy!", ToastType.Warning, 3.2f);

            UpdateBowlWaterVisual();
        }

        private void UpdateBowlWaterVisual()
        {
            if (Kind != StationKind.GraphiteCutter || SlotAnchor == null) return;
            bool showWater = SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && _bakeryStage == 0 && _mixMoisture > 0.18f;
            if (!showWater)
            {
                if (_bowlWaterDiscTr != null && _bowlWaterDiscTr.gameObject.activeSelf)
                    _bowlWaterDiscTr.gameObject.SetActive(false);
                return;
            }

            if (_bowlWaterDiscTr == null)
            {
                var disc = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                disc.name = "BowlWaterSurfaceVisual";
                Destroy(disc.GetComponent<Collider>());
                disc.transform.SetParent(SlotAnchor, false);
                Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                _bowlWaterDiscMat = new Material(s);
                if (_bowlWaterDiscMat.HasProperty("_Surface")) _bowlWaterDiscMat.SetFloat("_Surface", 1f);
                if (_bowlWaterDiscMat.HasProperty("_SrcBlend")) _bowlWaterDiscMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (_bowlWaterDiscMat.HasProperty("_DstBlend")) _bowlWaterDiscMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_bowlWaterDiscMat.HasProperty("_ZWrite")) _bowlWaterDiscMat.SetFloat("_ZWrite", 0f);
                _bowlWaterDiscMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _bowlWaterDiscMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (_bowlWaterDiscMat.HasProperty("_Smoothness")) _bowlWaterDiscMat.SetFloat("_Smoothness", 0.92f);
                disc.GetComponent<Renderer>().sharedMaterial = _bowlWaterDiscMat;
                _bowlWaterDiscTr = disc.transform;
            }

            if (!_bowlWaterDiscTr.gameObject.activeSelf)
                _bowlWaterDiscTr.gameObject.SetActive(true);

            float fill01 = Mathf.InverseLerp(0.18f, 1.0f, _mixMoisture);
            float diameter = Mathf.Lerp(0.14f, 0.25f, fill01);
            float yHeight = Mathf.Lerp(0.025f, 0.095f, fill01);
            _bowlWaterDiscTr.localPosition = new Vector3(0f, yHeight, 0f);
            _bowlWaterDiscTr.localScale = new Vector3(diameter, 0.004f, diameter);

            bool hasDarkPowder = SlottedItem.GraphiteScoops > 0;
            Color waterCol = hasDarkPowder
                ? Color.Lerp(new Color(0.14f, 0.24f, 0.30f, 0.65f), new Color(0.22f, 0.42f, 0.56f, 0.80f), fill01)
                : new Color(0.36f, 0.72f, 0.88f, Mathf.Lerp(0.55f, 0.82f, fill01));
            if (_bowlWaterDiscMat != null)
            {
                if (_bowlWaterDiscMat.HasProperty("_BaseColor")) _bowlWaterDiscMat.SetColor("_BaseColor", waterCol);
                if (_bowlWaterDiscMat.HasProperty("_Color")) _bowlWaterDiscMat.SetColor("_Color", waterCol);
            }
        }

        public string GetWaterPourPrompt()
        {
            if (Kind != StationKind.GraphiteCutter) return "[Q] Đặt lại Can nước lên pallet";
            if (_bakeryStage != 0) return "Đang ở công đoạn ép khuôn — [Q] Đặt lại Can nước";
            int mPct = Mathf.RoundToInt(_mixMoisture * 100f);
            string state = _mixMoisture < 0.35f ? "KHÔ" : (_mixMoisture <= 0.75f ? "CHUẨN" : "QUÁ NHÃO — Thêm bột khô!");
            return $"[Giữ Chuột trái] Đổ nước vào bát (Độ ẩm: {mPct}% — {state})  |  [Q] Đặt can";
        }

        public bool TryAcceptHeldItem(PencilItem item, PencilRoomGameManager gm)
        {
            if (item == null) return false;

            if (Kind == StationKind.ScrapBin)
            {
                if (item.IsReturnedEvidence && gm.Profile.Day >= 5)
                {
                    gm.TriggerDay5ScrapDiscovery();
                }
                else if (item.IsReturnedEvidence && gm.Profile.Day == 2)
                {
                    gm.NotifyToast("Đã vứt bức vẽ nguệch ngoạc vô hồn vào Thùng Phế Liệu.", new Color(0.85f, 0.68f, 0.30f));
                }
                else if (item.IsAnomalyRed)
                {
                    gm.Profile.KeptRedPencil_Day2 = false;
                    gm.BroadcastForeman("Tốt lắm, #07. Sản phẩm lỗi đã được tiêu hủy. Tiếp tục ca làm việc.", 5.5f);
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
                if (item.TipSharpness < 0.15f)
                {
                    gm.NotifyToast("Đầu bút chưa gọt! Mang qua Bàn 6 (Gọt & Soi) [E] gọt nhọn trước khi giao!", new Color(0.95f, 0.52f, 0.28f));
                    return false;
                }
                if (item.IsAnomalyRed)
                {
                    gm.Profile.KeptRedPencil_Day2 = true;
                    UIManager.GetOrCreate().ShowSubtitle("Quản đốc không phản ứng... nhưng tiếng gõ dưới sàn lại dồn dập hơn.", 4.2f, "#07");
                }
                PlaceOnDeliveryTray(item);
                if (!item.IsTipSharpened)
                    gm.NotifyToast($"Đã xếp lên khay ({TrayItems.Count} cây) — LƯU Ý: đầu chì {(item.LeadTipSnapped ? "bị gãy ngòi" : "còn cùn")} dễ bị từ chối! [F] Gửi đơn", new Color(0.96f, 0.72f, 0.28f));
                else
                    gm.NotifyToast($"Đã xếp lên khay giao hàng ({TrayItems.Count} cây). Bấm [F] kéo cần gạt để gửi!", new Color(0.32f, 0.90f, 0.58f));
                return true;
            }

            // Allow scooping multiple graphite, white clay, and water scoops into the Station 2 mortar before kneading!
            if (Kind == StationKind.GraphiteCutter && SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && item.PartKind == RawPartKind.PowderPouch && _bakeryStage == 0)
            {
                bool addingWaterOnly = item.WaterScoops > 0 && item.GraphiteScoops == 0 && item.ClayScoops == 0;
                if (addingWaterOnly && SlottedItem.WaterScoops >= 2)
                {
                    gm.NotifyToast("Cối đã đủ nước rồi! Bấm [F] hoặc giữ [LMB] để nhào bột trong cối.", new Color(0.45f, 0.88f, 0.98f));
                    return false;
                }
                int dryScoops = SlottedItem.GraphiteScoops + SlottedItem.ClayScoops;
                if (!addingWaterOnly && dryScoops >= 6)
                {
                    gm.NotifyToast("Cối đã đầy 6 muỗng bột! Đổ thêm nước [E] (nếu chưa có) rồi bấm [F] / giữ [LMB] nhào.", new Color(0.95f, 0.72f, 0.28f));
                    return false;
                }
                SlottedItem.GraphiteScoops += Mathf.Max(0, item.GraphiteScoops);
                SlottedItem.ClayScoops += Mathf.Max(0, item.ClayScoops);
                SlottedItem.WaterScoops += Mathf.Max(0, item.WaterScoops);
                SlottedItem.IsFromBox7 = SlottedItem.IsFromBox7 || item.IsFromBox7;
                float gRatio = SlottedItem.GraphiteScoops / (float)Mathf.Max(1, SlottedItem.GraphiteScoops + SlottedItem.ClayScoops);
                SlottedItem.GraphiteRatio = Mathf.Clamp(gRatio, 0.15f, 0.92f);
                _mixGraphiteRatio = SlottedItem.GraphiteRatio;
                bool rescuedWet = false;
                if (addingWaterOnly)
                {
                    _mixMoisture = Mathf.Clamp01(_mixMoisture + 0.34f);
                }
                else
                {
                    if (_mixMoisture > 0.75f)
                    {
                        _mixMoisture = Mathf.Max(0.45f, _mixMoisture - 0.18f);
                        rescuedWet = true;
                    }
                    else if (_mixMoisture > 0.22f)
                    {
                        _mixMoisture = Mathf.Max(0.18f, _mixMoisture - 0.04f);
                    }
                }
                SlottedItem.MixMoisture = _mixMoisture;
                SlottedItem.RefreshVisuals();
                UpdateBowlWaterVisual();
                bool addedClay = item.ClayScoops > 0 && item.GraphiteScoops == 0;
                Destroy(item.gameObject);
                PencilRoomAudio.Instance?.PlayMixSquish(addingWaterOnly ? 0.85f : 0.55f);
                EmitColoredParticles(addingWaterOnly ? new Color(0.32f, 0.72f, 0.88f) : (addedClay ? new Color(0.90f, 0.88f, 0.82f) : new Color(0.15f, 0.15f, 0.17f)), addingWaterOnly ? 9 : 6);
                string whatAdded = addingWaterOnly ? "Nước" : (addedClay ? "Đất Sét" : "Than Chì");
                int mPctNow = Mathf.RoundToInt(_mixMoisture * 100f);
                if (rescuedWet)
                    gm.NotifyToast($"Đã thêm {whatAdded} khô chữa nhão! Độ ẩm giảm còn {mPctNow}% ({SlottedItem.GraphiteScoops} Than : {SlottedItem.ClayScoops} Sét).", new Color(0.32f, 0.94f, 0.62f));
                else
                    gm.NotifyToast($"Đã đổ thêm {whatAdded} vào bát! ({SlottedItem.GraphiteScoops} Than : {SlottedItem.ClayScoops} Sét | Ẩm: {mPctNow}%) — [F / LMB] Nhào!", new Color(0.32f, 0.90f, 0.95f));
                return true;
            }

            if (SlottedItem != null && SlottedItem.PartKind == RawPartKind.PencilWorkpiece)
            {
                if (item.PartKind == RawPartKind.GraphiteRod && SlottedItem.Stage == PencilStage.Grooved)
                {
                    if (Kind == StationKind.ViseAndGroove)
                    {
                        gm.NotifyToast("Hãy bấm [E] lấy gỗ đã đục mang sang Trạm 3 (Keo & Ép) đặt trước rồi mới gắn ruột chì!", new Color(0.96f, 0.72f, 0.28f));
                        return false;
                    }
                    if (SlottedItem.IsWoodRuined)
                    {
                        gm.NotifyToast("Phôi gỗ đã nứt vỡ — hãy lấy ra vứt vào Thùng Phế Liệu [E]!", new Color(0.95f, 0.30f, 0.25f));
                        return false;
                    }
                    if (item.IsLeadBrittle)
                    {
                        item.RemainingLeads = Mathf.Max(0, item.RemainingLeads - 1);
                        bool trayEmpty = item.RemainingLeads <= 0;
                        if (trayEmpty) Destroy(item.gameObject);
                        else item.RefreshVisuals();
                        PencilRoomAudio.Instance?.PlayCrackError();
                        gm.Player?.AddCameraImpulse(0.015f);
                        EmitColoredParticles(item.BakeOutcome == LeadBakeOutcome.Underbaked ? new Color(0.45f, 0.45f, 0.48f) : new Color(0.08f, 0.08f, 0.10f), 14);
                        if (item.BakeOutcome == LeadBakeOutcome.Underbaked)
                        {
                            gm.TriggerImpactStamp("CHÌ BỞ NÁT VỤN! (THIẾU NHIỆT/GIỜ)", new Color(0.96f, 0.42f, 0.22f), false, true);
                            gm.NotifyToast($"Chì nung thiếu nhiệt hoặc thiếu giờ nên bở nát vụn! {(trayEmpty ? "Khay đã hết chì." : $"Còn {item.RemainingLeads}/4 sợi trên khay — vứt thùng phế liệu [E]!")}", new Color(0.98f, 0.45f, 0.26f));
                        }
                        else
                        {
                            gm.TriggerImpactStamp("RẮC!! CHÌ CHÁY GIÒN GÃY VỤN!", new Color(0.96f, 0.24f, 0.20f), false, true);
                            gm.NotifyToast($"Chì bị quá nhiệt / quá giờ hoặc sai tỷ lệ nên giòn gãy! {(trayEmpty ? "Khay đã hết chì." : $"Còn {item.RemainingLeads}/4 sợi — vứt thùng phế liệu [E]!")}", new Color(0.98f, 0.36f, 0.26f));
                        }
                        return trayEmpty;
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
                    SlottedItem.ResetGlueSegs();
                    SlottedItem.RefreshVisuals();
                    SlottedItem.SetLeadCoreAnimOffset(0.055f, 0f, 5f);
                    item.RemainingLeads = Mathf.Max(0, item.RemainingLeads - 1);
                    bool consumedAllLeads = item.RemainingLeads <= 0;
                    if (consumedAllLeads) Destroy(item.gameObject);
                    else item.RefreshVisuals();
                    _leadFitAnimActive = true;
                    _leadFitAnimT = 0f;
                    _leadFitSnapped = false;
                    _leadFitBadGroove = badGroove;
                    _glueLevel = 0f;
                    _glueCoverage = 0f;
                    _glueNozzleX = -0.12f;
                    _glueSegMask = 0;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.008f);
                    EmitColoredParticles(new Color(0.22f, 0.22f, 0.24f), 6);
                    bool onFrontSide = IsPlayerOnFrontWorkSide(gm.Player);
                    if (consumedAllLeads)
                    {
                        if (onFrontSide)
                        {
                            gm.NotifyToast("Đã rút sợi chì cuối cùng đặt vào rãnh gỗ! Bôi keo [LMB] rồi úp nắp.", new Color(0.32f, 0.90f, 0.62f));
                            gm.Player?.EnterFocusMode(this);
                        }
                        else
                        {
                            gm.NotifyToast("Đã lắp lõi chì vào rãnh! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) rồi bấm [F / LMB] để tra keo!", new Color(0.95f, 0.78f, 0.30f));
                        }
                    }
                    else
                    {
                        gm.NotifyToast($"Đã rút 1 sợi chì {SlottedItem.Grade} đặt vào rãnh gỗ! (Khay trên tay còn {item.RemainingLeads}/4 sợi)", new Color(0.32f, 0.90f, 0.62f));
                    }
                    return consumedAllLeads;
                }
                if (item.IsTopWoodHalf)
                {
                    if (SlottedItem.Stage == PencilStage.Glued)
                    {
                        Destroy(item.gameObject);
                        SlottedItem.Stage = PencilStage.Assembled;
                        if (gm.Profile.HasAutoClamp)
                        {
                            SlottedItem.LiveGlueFill = 0f;
                            SlottedItem.ResetGlueSegs();
                            SlottedItem.RefreshVisuals();
                            _pressClampPending = false;
                            _lidDropT = 1f;
                            _autoClampTimer = 0.55f;
                            SlottedItem.SetTopWoodAnimOffset(0f, 0f);
                            PencilRoomAudio.Instance?.PlayPressClank();
                            gm.Player?.AddCameraImpulse(0.015f);
                            EmitColoredParticles(new Color(0.92f, 0.90f, 0.82f), 10);
                            gm.TriggerImpactStamp("KẸP TỰ ĐỘNG ÉP KHÍT!", new Color(0.30f, 0.92f, 0.55f), true);
                            gm.NotifyToast("ÉP NẮP GỖ XONG! Lấy phôi [E] qua Trạm 4 (Tiện tròn bút chì).", new Color(0.30f, 0.92f, 0.55f));
                        }
                        else
                        {
                            // Keep white glue visible inside the unpressed gap until the player actually cranks the press down!
                            SlottedItem.LiveGlueFill = Mathf.Max(0.75f, SlottedItem.LiveGlueFill);
                            SlottedItem.RefreshVisuals();
                            SlottedItem.SetTopWoodAnimOffset(0.072f, 14f);
                            _pressClampPending = true;
                            _pressState = PressCycleState.Tightening;
                            _pressClampProgress = 0f;
                            _pressLockedForce = 0f;
                            _pressCureProgress = 0f;
                            _pressWasHeld = false;
                            _pressHeavyCuePlayed = false;
                            _pressCrackWarnPlayed = false;
                            _lidDropT = 0f;
                            _lidDroppedFx = false;
                            PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                            if (IsPlayerOnFrontWorkSide(gm.Player))
                            {
                                gm.TriggerImpactStamp("ÚP NẮP GỖ! QUAY TAY CẦM ÉP", new Color(0.32f, 0.92f, 0.58f), true);
                                gm.Player?.EnterFocusMode(this);
                                gm.NotifyToast("Pha 3: Nắm TAY CẦM xoay theo chiều kim đồng hồ -> thấy NẶNG CHẮC TAY thì bấm [Space] khóa kẹp chờ keo khô!", new Color(0.95f, 0.84f, 0.34f));
                            }
                            else
                            {
                                gm.TriggerImpactStamp("NẮP ĐẶT HỜ (CHƯA ÉP) — RA MẶT TRƯỚC!", new Color(0.96f, 0.72f, 0.24f), false);
                                gm.NotifyToast("2 nửa gỗ mới đặt hờ chưa ép! Chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) rồi bấm [F / LMB] để quay tay cầm ép!", new Color(0.95f, 0.78f, 0.30f));
                            }
                        }
                        return true;
                    }
                    if (SlottedItem.Stage == PencilStage.LeadFitted)
                    {
                        gm.NotifyToast("Chưa bôi keo! Giữ [LMB] + Di chuột Trái/Phải rải keo dọc rãnh trước.", new Color(0.96f, 0.72f, 0.25f));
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
                    if (Kind != StationKind.InspectionTray)
                    {
                        gm.NotifyToast("Đem bút đã sơn sang Bàn 6 (Gắn Tẩy, Chuốt & Soi) đặt trước rồi mới gắn vòng đồng & tẩy!", new Color(0.96f, 0.72f, 0.28f));
                        return false;
                    }
                    Destroy(item.gameObject);
                    SlottedItem.Stage = PencilStage.Completed;
                    SlottedItem.Quality.FerruleAndEraser = 10;
                    SlottedItem.RefreshVisuals();
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.012f);
                    EmitColoredParticles(new Color(0.95f, 0.82f, 0.32f), 8);
                    gm.TriggerImpactStamp("GẮN TẨY & VÒNG ĐỒNG 10/10!", new Color(0.98f, 0.80f, 0.25f), true);
                    if (!SlottedItem.IsTipSharpened)
                    {
                        _sharpenerInserted = false;
                        _sharpenerInsertT = 0f;
                        _sharpenerDragActive = false;
                        _sharpenerTipStress = 0f;
                        _sharpenerRpmDeg = 0f;
                        _sharpenerBaseCaptured = false;
                        CaptureSharpenerBaseline(SlottedItem);
                        gm.Player?.EnterFocusMode(this);
                        gm.NotifyToast("Đã gắn tẩy xong! [LMB / Space] đút bút vào lỗ, quay tay gọt thỏa thích, [Space / RMB] rút ra soi, [F] Xong!", new Color(0.32f, 0.94f, 0.60f));
                    }
                    else
                    {
                        gm.InspectPencilItem(SlottedItem);
                    }
                    return true;
                }
            }

            if (SlottedItem != null)
            {
                gm.NotifyToast(BuildSlottedBusyMessage(SlottedItem), new Color(0.95f, 0.65f, 0.25f));
                return false;
            }

            if (Kind == StationKind.GraphiteCutter && item.PartKind == RawPartKind.PowderPouch && _catchTrayItem != null && _catchTrayItem.RemainingLeads >= 4)
            {
                gm.NotifyToast("Khay gốm đã đầy 4/4 thanh chì sống! Tay không bấm [E] nhấc khay 2 tay đem vào [Lò Nung] trước.", new Color(0.96f, 0.72f, 0.25f));
                return false;
            }

            if (!IsValidPartForStation(item, gm))
            {
                NotifyWrongStation(item, gm);
                return false;
            }

            // Stage 4: Putting Prop_LeadTray into Brick Furnace requires Heat-Resistant Gloves!
            if (Kind == StationKind.LeadKiln && item.PartKind == RawPartKind.UnfiredLeadRod)
            {
                if (gm != null && gm.Player != null && !gm.Player.IsWearingHeatGloves)
                {
                    FurnaceController.TriggerBurnHazard(gm.Player, "BỎNG TAY! Hãy đeo Bao tay chống nóng trên góc bàn inox trước khi đưa khay chì vào lò!");
                    return false;
                }
                var fCtrlPre = GetComponentInChildren<FurnaceController>(true);
                if (fCtrlPre != null && fCtrlPre.IsAnimating)
                    return false;
            }

            Vector3 trayStartWorldPos = item.transform.position;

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
                float gRatio = item.GraphiteScoops / (float)Mathf.Max(1, item.GraphiteScoops + item.ClayScoops);
                _mixGraphiteRatio = Mathf.Clamp(gRatio, 0.15f, 0.92f);
                item.GraphiteRatio = _mixGraphiteRatio;
                _mixMoisture = item.WaterScoops > 0 ? Mathf.Clamp(item.MixMoisture, 0.45f, 0.65f) : 0.14f;
                item.MixMoisture = _mixMoisture;
                _kneadHomogeneity = Mathf.Clamp01(item.MixHomogeneity);
                item.IsKneadingInBowl = true;
                item.LiveKneadSquish = 0.1f;
                item.RefreshVisuals();
                int mPctInit = Mathf.RoundToInt(_mixMoisture * 100f);
                gm.NotifyToast($"Đã đổ vào bát ({item.GraphiteScoops} Than : {item.ClayScoops} Sét | Ẩm: {mPctInit}%)! Cầm Can nước đổ đủ ẩm (35%–75%) rồi [F / LMB] nhào!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.LeadKiln && item.PartKind == RawPartKind.UnfiredLeadRod)
            {
                _kilnBakeProgress = 0f;
                _kilnBakeElapsed = 0f;
                _kilnInTargetZoneSec = 0f;
                _kilnOverheatSec = 0f;
                _kilnOverheat = 0f;
                _kilnDoneBellPlayed = false;
                var targetZone = FurnaceController.GetTargetZoneForFormula(item.GraphiteScoops, item.ClayScoops);
                var fCtrl = GetComponentInChildren<FurnaceController>(true);
                if (fCtrl != null)
                {
                    _kilnInsertingWithAnim = true;
                    _kilnAutoBaking = false;
                    item.transform.position = trayStartWorldPos;
                    fCtrl.StartChainedTrayInsert(item.transform, trayStartWorldPos, SlotAnchor, () =>
                    {
                        _kilnInsertingWithAnim = false;
                        _kilnDoorClosed = true;
                        _kilnAutoBaking = true;
                        UIManager.GetOrCreate().ShowNotification($"Đã đưa khay vào lò & chốt cửa! Giữ kim nhiệt trong vùng {FurnaceController.GetZoneLabel(targetZone)} trong 18 giây (≥70%)!", ToastType.Info, 3.8f);
                    });
                }
                else
                {
                    _kilnDoorClosed = true;
                    _kilnAutoBaking = true;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    UIManager.GetOrCreate().ShowNotification($"Bắt đầu nung 18s! Giữ kim nhiệt trong vùng {FurnaceController.GetZoneLabel(targetZone)}!", ToastType.Info, 3.5f);
                }
            }
            else if (Kind == StationKind.GlueAndPress && item.Stage == PencilStage.Grooved)
            {
                gm.NotifyToast("Đã đặt gỗ có rãnh lên Trạm 3! Mang [Lõi Chì đã nung] lại bấm [E] để gắn vào rãnh.", new Color(0.30f, 0.88f, 0.95f));
            }
            else if (Kind == StationKind.GlueAndPress && item.Stage == PencilStage.LeadFitted)
            {
                item.ResetGlueSegs();
                _glueNozzleX = -0.12f;
                if (IsPlayerOnFrontWorkSide(gm.Player))
                {
                    gm.Player?.EnterFocusMode(this);
                    gm.NotifyToast("Pha 2: Giữ [LMB] + Di chuột Trái/Phải rải keo phủ đủ 10/10 đốt!", new Color(0.95f, 0.84f, 0.34f));
                }
                else
                {
                    gm.NotifyToast("Đã đặt phôi lên Trạm 3! Chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) rồi bấm [F / LMB] để tra keo!", new Color(0.95f, 0.78f, 0.30f));
                }
            }
            else if (Kind == StationKind.TrimAndSand && (item.Stage == PencilStage.Assembled || item.Stage == PencilStage.Trimmed))
            {
                item.IsLatheRounding = true;
                item.ResetLatheSegs();
                item.RefreshVisuals();
                _sandSlideX = -0.11f;
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Trạm 4 (Tiện tròn): Giữ [Chuột trái] quay bút + Di chuột Trái/Phải bào tròn hết thân gỗ!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.PaintAndFerrule && item.Stage == PencilStage.Sanded)
            {
                item.IsLivePainting = true;
                if (!item.HasCustomPaintedTexture)
                    item.ResetPaintCanvas();
                _paintLoad = item.LivePaintCoverage01;
                item.RefreshVisuals();
                _brushSweepX = 0f;
                _isHoldingPaintBrush = false;
                _brushInkAmount = 0f;
                _brushPress01 = 0f;
                _brushDippingNow = false;
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Trạm 5: Click [Chuột trái] cầm CỌ SƠN bên phải -> Nhúng vào 1 trong 6 LON MÀU bên trái rồi tô lên thân bút!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.ViseAndGroove)
            {
                if (!item.WoodPropsInitialized)
                    item.InitializeWoodPropertiesForDay(gm.Profile.Day);
                _viseClamped = false;
                item.IsClamped = false;
                var bv = GetBenchVise();
                if (bv != null) bv.SetClampProgress01(0f);
                item.WoodGrainAngleDeg = 0f;
                item.LiveViseYawOffset = 0f;
                item.RefreshVisuals();
                if (item.Stage == PencilStage.RawBlock)
                    gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Đã đặt gỗ ngang lên Ê-tô! Giữ [Chuột trái] (hoặc [D]) vặn tay quay siết chặt kẹp trước khi đục!", new Color(0.95f, 0.84f, 0.34f));
            }
            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);

            if (Kind == StationKind.InspectionTray)
            {
                if (item.Stage == PencilStage.Painted)
                {
                    gm.NotifyToast("Đã đặt bút lên Bàn 6! Lấy [Bộ Tẩy & Vòng Đồng] bấm [E] gắn vào trước rồi chuốt nhọn!", new Color(0.96f, 0.84f, 0.34f));
                }
                else if (CanUseSharpener)
                {
                    _sharpenerInserted = false;
                    _sharpenerInsertT = 0f;
                    _sharpenerDragActive = false;
                    _sharpenerTipStress = 0f;
                    _sharpenerRpmDeg = 0f;
                    _sharpenerBaseCaptured = false;
                    CaptureSharpenerBaseline(item);
                    gm.Player?.EnterFocusMode(this);
                    gm.NotifyToast("Bàn 6: Click [LMB / Space] đút bút vào lỗ, quay tay gọt thỏa thích, [Space / RMB] rút ra soi, [F] Xong!", new Color(0.96f, 0.84f, 0.34f));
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
            _sharpenerInserted = false;
            _sharpenerInsertT = 0f;
            _sharpenerDragActive = false;
            _sharpenerVibeTimer = 0f;
            _sharpenerTipStress = 0f;
            _sharpenerRpmDeg = 0f;
            _sharpenerFeelCue = "";
            _sharpenerBaseCaptured = false;
            _knifePosX = 0.13f;
            _knifePosZ = 0f;
            _knifeDir = -1f;
            _carvePauseTimer = 0f;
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
            _activelyCuttingWood = false;
            _curlAccum = 0f;
            _knotPosX = Random.Range(-0.04f, 0.05f);

            _mixGraphiteRatio = 0.60f;
            _mixMoisture = 0.50f;
            _kneadHomogeneity = 0f;
            _bakeryStage = 0;
            _rollProgress = 0f;
            _rollPinPhase = 0f;
            _rollPinOffsetZ = 0f;
            _rollDropT = 0f;
            _doughTransferT = 1f;
            _doughLandedFxPlayed = false;
            _kilnAutoBaking = false;
            _kilnExtractActive = false;
            _kilnTraySlideT = 0f;
            _kilnBakeElapsed = 0f;
            _kilnInTargetZoneSec = 0f;
            _kilnOverheatSec = 0f;
            _kilnInsertingWithAnim = false;
            _kilnExtractingWithAnim = false;
            if (_bowlWaterDiscTr != null) _bowlWaterDiscTr.gameObject.SetActive(false);
            _leadFitAnimActive = false;
            _leadFitAnimT = 0f;
            _leadFitSnapped = false;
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
            _glueNozzleZ = 0f;
            _glueSegMask = 0;
            _isHoldingGlueBottle = false;
            _isSqueezingGlue = false;
            _isSqueezingInAir = false;
            _glueStream01 = 0f;
            _pressClampPending = false;
            _pressState = PressCycleState.None;
            _pressClampProgress = 0f;
            _pressLockedForce = 0f;
            _pressCureProgress = 0f;
            _pressVisualProgress = 0f;
            _pressHoldImpactTimer = 0f;
            _autoClampTimer = 0f;
            _pressRumbleAmp = 0f;
            _isGrabbingPressHandle = false;
            _pressHeavyCuePlayed = false;
            _pressCrackWarnPlayed = false;
            _lidDropT = 1f;
            _lidDroppedFx = false;
            _pressWasHeld = false;

            _rollAngleDeg = 0f;
            _sectorMask = 0;
            _sandSlideX = 0f;
            _idleSpotTime = 0f;
            _sandTotalLoad = 0f;

            _paintLoad = 0f;
            _paintFlow = 0.80f;
            _brushSweepX = 0f;
            _dipAnimTimer = 0f;
            _isHoldingPaintBrush = false;
            _brushInkAmount = 0f;
            _brushPress01 = 0f;
            _brushVelX = 0f;
            _brushDippingNow = false;
            _brushDipPotIdx = -1;
            _brushActionMode = 0;
            _mixSessionActive = false;
            _brushUsingMixedColor = false;
            _usedCustomMixedPaint = false;
            _paintedSpiralTravel = 0f;
            _paintDripCount = 0;
            _paintDripCooldown = 0f;
            _hoveredPaintZoneLabel = "";
            _crimpPending = false;
            _crimpPos = 0f;
            _crankAngleDeg = 0f;
            _sharpenerInserted = false;
            _sharpenerInsertT = 0f;
            _sharpenerDragActive = false;
            _sharpenerVibeTimer = 0f;
            _liveWarning = "";
            _warningTimer = 0f;

            CaptureToolOrigin();
            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                AnimatedLeverOrHead.localPosition = _baseToolLocalPos;
                AnimatedLeverOrHead.localRotation = _baseToolLocalRot;
            }
            if (PressScrewSpinPivot != null && _capturedScrewOrigin)
                PressScrewSpinPivot.localRotation = _baseScrewLocalRot;
        }

        private bool IsValidPartForStation(PencilItem item, PencilRoomGameManager gm)
        {
            return Kind switch
            {
                StationKind.ViseAndGroove => item.PartKind == RawPartKind.PencilWorkpiece,
                StationKind.GraphiteCutter => item.PartKind == RawPartKind.PowderPouch,
                StationKind.LeadKiln => item.PartKind == RawPartKind.UnfiredLeadRod,
                StationKind.GlueAndPress => item.PartKind == RawPartKind.PencilWorkpiece && !item.IsWoodRuined && item.Stage >= PencilStage.Grooved,
                StationKind.TrimAndSand => item.PartKind == RawPartKind.PencilWorkpiece && !item.IsWoodRuined && item.Stage >= PencilStage.Assembled,
                StationKind.PaintAndFerrule => item.PartKind == RawPartKind.PencilWorkpiece && !item.IsWoodRuined && item.Stage >= PencilStage.Sanded,
                StationKind.InspectionTray => item.PartKind == RawPartKind.PencilWorkpiece && !item.IsWoodRuined,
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
            if (item.IsWoodRuined)
                msg = "Phôi bút đã bị ép nát vỡ / hỏng! Hãy mang vứt vào Thùng Phế Liệu (màu xanh) bằng [E]!";
            else if (item.PartKind == RawPartKind.PowderPouch)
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
            // Pencils are 0.30m long along X -> arrange parallel side-by-side along Z so multiple finished pencils NEVER overlap!
            int row = idx % 6;
            int stack = idx / 6;
            item.transform.localPosition = new Vector3(0f, stack * 0.048f, -0.145f + row * 0.058f);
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

        private float ComputeViseCircularDragDelta(bool lmbHeld, bool lmbDown, bool tighten, float rotateAxis, float scrollSteps, float dt)
        {
            float deltaDeg = 0f;
            if (lmbHeld && UnityEngine.InputSystem.Mouse.current != null && Camera.main != null)
            {
                Vector3 sp = Camera.main.WorldToScreenPoint(GetViseHandleWorldPos());
                Vector2 mPos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                Vector2 diff = mPos - new Vector2(sp.x, sp.y);
                if (diff.sqrMagnitude > 36f)
                {
                    float curAng = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;
                    if (!_viseDragActive || lmbDown)
                    {
                        _visePrevMouseAngle = curAng;
                        _viseDragActive = true;
                    }
                    else
                    {
                        float dAng = Mathf.DeltaAngle(_visePrevMouseAngle, curAng);
                        _visePrevMouseAngle = curAng;
                        // Clockwise = negative screen angle (tighten), counter-clockwise = positive (loosen)
                        float directed = tighten ? -dAng : dAng;
                        if (directed > 0.15f)
                            deltaDeg += Mathf.Clamp(directed * 1.35f, 0f, 38f);
                    }
                }
            }
            else
            {
                _viseDragActive = false;
            }

            // Optional keyboard / scroll fallback
            if (tighten && (rotateAxis > 0.1f || scrollSteps > 0.1f))
                deltaDeg += 260f * dt;
            else if (!tighten && (rotateAxis < -0.1f || scrollSteps < -0.1f))
                deltaDeg += 280f * dt;

            return deltaDeg;
        }

        private void StepViseAndGroove(
            PencilRoomGameManager gm, PlayerController player, Vector3 hitWorldPoint, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, bool rmbHeld, bool rDown, bool spaceDown, float dt)
        {
            var bv = GetBenchVise();

            // Phase 3: After carving 100%, player rotates the diegetic circle ring counter-clockwise to loosen vise!
            if (SlottedItem.Stage == PencilStage.Grooved && _viseClamped)
            {
                if (lmbDown && player != null && !player.IsFocusMode)
                    player.EnterFocusMode(this);

                float deltaDeg = ComputeViseCircularDragDelta(lmbHeld, lmbDown, tighten: false, rotateAxis, scrollSteps, dt);
                if (Mathf.Abs(deltaDeg) > 0.01f)
                {
                    if (bv != null)
                    {
                        bv.TurnHandleByDegrees(-Mathf.Abs(deltaDeg));
                        if (bv.ClampProgress01 <= 0.10f)
                        {
                            _viseClamped = false;
                            _viseDragActive = false;
                            SlottedItem.IsClamped = false;
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                            gm.NotifyToast("Đã nới lỏng ê-tô! Bấm [E] lấy phôi gỗ đã đục rãnh.", new Color(0.35f, 0.92f, 0.58f));
                            player?.ExitFocusMode();
                        }
                    }
                    else
                    {
                        _viseClamped = false;
                        SlottedItem.IsClamped = false;
                        player?.ExitFocusMode();
                    }
                }
                return;
            }

            if (SlottedItem.Stage != PencilStage.RawBlock)
            {
                SlottedItem.SetKnotAlertVisual(false, -1, false);
                if (lmbDown)
                {
                    gm.NotifyToast(SlottedItem.IsWoodRuined
                        ? "Phôi gỗ đã nứt vỡ — bấm [E] nhấc vứt Thùng Phế Liệu!"
                        : (SlottedItem.Stage == PencilStage.Grooved
                            ? "Đã đục rãnh & mở kẹp xong! Bấm [E] lấy gỗ sang Trạm 3."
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

            // Phase 1: Mandatory Vise Cranking — rotate the diegetic circle ring clockwise to clamp wood tight!
            if (!_viseClamped)
            {
                float deltaDeg = ComputeViseCircularDragDelta(lmbHeld, lmbDown, tighten: true, rotateAxis, scrollSteps, dt);
                if (Mathf.Abs(deltaDeg) > 0.01f)
                {
                    if (bv != null)
                    {
                        bv.TurnHandleByDegrees(Mathf.Abs(deltaDeg));
                        if (bv.IsClamped)
                        {
                            _viseClamped = true;
                            _viseDragActive = false;
                            SlottedItem.IsClamped = true;
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                            gm.NotifyToast("Đã siết chặt ê-tô! Giữ [Chuột trái] để đục rãnh phôi gỗ.", new Color(0.35f, 0.92f, 0.58f));
                        }
                    }
                    else
                    {
                        _viseClamped = true;
                        SlottedItem.IsClamped = true;
                    }
                }
                return;
            }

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

            // Auto-aligned straight wood block — no manual [A/D] or [F] required
            SlottedItem.WoodGrainAngleDeg = 0f;
            SlottedItem.LiveViseYawOffset = 0f;

            // Compute carved segment count from real 20 physical segments
            int deepCount = 0;
            float depthSum = 0f;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
            {
                depthSum += Mathf.Min(1f, SlottedItem.SegDepth[i]);
                if (SlottedItem.SegDepth[i] >= 0.80f) deepCount++;
            }
            _workProgress = depthSum / PencilItem.CarveSegCount;

            // Wood knot mechanic removed — smooth uninterrupted carving across the entire cedar slat
            float segLen = 0.298f / PencilItem.CarveSegCount;
            int hoverSeg = Mathf.Clamp(Mathf.FloorToInt((_knifePosX + 0.149f) / segLen), 0, PencilItem.CarveSegCount - 1);
            int nearKnotSeg = -1;
            bool nearKnotZone = false;
            bool hittingKnot = false;
            bool nearWeakSpot = false;
            bool sharp = gm.Profile.HasSharpKnife;
            float knotDangerP = 1f;

            SlottedItem.SetKnotAlertVisual(false, -1, false);

            if (spaceDown)
            {
                PencilRoomAudio.Instance?.PlayBladeWithdraw();
                _bladeStuck = false;
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                    AnimatedLeverOrHead.localPosition = new Vector3(_baseToolLocalPos.x + _knifePosX, _baseToolLocalPos.y, _baseToolLocalPos.z - 0.024f);

                if (deepCount >= 14)
                {
                    CompleteViseGroove(gm, shallowFinish: deepCount < 18);
                    player?.ExitFocusMode();
                }
                else
                {
                    gm.NotifyToast($"Đã rút dao ('Shhk!'). Mới đạt {deepCount}/20 đoạn — giữ [LMB] đục thêm!", new Color(0.95f, 0.70f, 0.28f));
                }
                return;
            }

            // Idle when not holding LMB: hover smoothly ready at current position
            if (!lmbHeld)
            {
                _bladeStuck = false;
                _activelyCuttingWood = false;
                _bladeSpeed = Mathf.MoveTowards(_bladeSpeed, 0f, dt * 4f);
                _bladeVibration = Mathf.MoveTowards(_bladeVibration, 0f, dt * 6f);
                _bladeAngleDeg = Mathf.MoveTowards(_bladeAngleDeg, 0f, dt * 8f);
                _knifePosZ = Mathf.MoveTowards(_knifePosZ, 0f, dt * 0.25f);
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    Vector3 hoverPos = new Vector3(_baseToolLocalPos.x + _knifePosX, _baseToolLocalPos.y, _baseToolLocalPos.z - 0.012f);
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, hoverPos, dt * 14f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, _baseToolLocalRot, dt * 14f);
                }
                return;
            }

            // Auto-clamp vise on LMB press so player can simply hold LMB right away!
            if (!_viseClamped)
            {
                _viseClamped = true;
                SlottedItem.LiveViseYawOffset = 0f;
                SlottedItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.AddCameraImpulse(0.006f);
            }

            // One-direction carving pass (+0.135 -> -0.135), then rest ~1.0s while lifting & resetting to start, then carve the same direction again!
            _knifeDir = -1f;
            if (_carvePauseTimer > 0f)
            {
                _carvePauseTimer = Mathf.Max(0f, _carvePauseTimer - dt);
                _activelyCuttingWood = false;
                _bladeSpeed = 0f;
                _bladeVibration = 0f;

                if (AnimatedLeverOrHead != null && SlotAnchor != null)
                {
                    float pauseProgress = 1f - (_carvePauseTimer / 1.0f); // 0 -> 1 over 1.0s
                    // Smooth arc back above the wood billet without flipping the gouge orientation
                    float returnT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((pauseProgress - 0.15f) / 0.65f));
                    float liftArc = Mathf.Sin(Mathf.Clamp01(pauseProgress / 0.90f) * Mathf.PI) * 0.055f;
                    float visualX = Mathf.Lerp(-0.135f, 0.135f, returnT);
                    Vector3 slotPos = SlotAnchor.localPosition;
                    float handleTrailX = 0.095f;
                    Vector3 restHoverPos = new Vector3(
                        slotPos.x + visualX + handleTrailX,
                        slotPos.y + 0.058f + liftArc,
                        slotPos.z);
                    Quaternion restRot = Quaternion.Euler(18f, -90f, 0f);
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, restHoverPos, dt * 16f);
                    AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, restRot, dt * 14f);
                }

                if (_carvePauseTimer <= 0f)
                    _knifePosX = 0.135f;
                return;
            }

            float sweepSpeed = 0.21f;
            float prevKnifeX = _knifePosX;
            _knifePosX += _knifeDir * sweepSpeed * dt;
            if (_knifePosX <= -0.135f)
            {
                _knifePosX = -0.135f;
                _carvePauseTimer = 1.0f;
            }
            float stepDist = Mathf.Abs(_knifePosX - prevKnifeX);
            _knifePosZ = 0f;
            _bladeAngleDeg = 0f;
            _bladeSpeed = sweepSpeed;
            _bladeStuck = false;
            _bladeVibration = 0.16f;

            if (AnimatedLeverOrHead != null && SlotAnchor != null)
            {
                float currentDepth = Mathf.Min(1f, SlottedItem.SegDepth[hoverSeg]);
                float vibY = Mathf.Sin(Time.time * 64f) * 0.0006f;
                // Position Woodcarving_Gouge so its steel Blade_Tip (+Z) digs DEAD-CENTER along the horizontal wood slat groove!
                Vector3 slotPos = SlotAnchor.localPosition;
                float handleTrailX = -_knifeDir * 0.095f;
                Vector3 targetPos = new Vector3(
                    slotPos.x + _knifePosX + handleTrailX,
                    slotPos.y + 0.052f - currentDepth * 0.005f + vibY,
                    slotPos.z);
                Quaternion targetRot = Quaternion.Euler(22f, _knifeDir < 0f ? -90f : 90f, 0f);
                AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, targetPos, dt * 24f);
                AnimatedLeverOrHead.localRotation = Quaternion.Slerp(AnimatedLeverOrHead.localRotation, targetRot, dt * 18f);
            }

            float carveAmount = Mathf.Clamp((stepDist / 0.042f) * Mathf.Lerp(0.85f, 1.35f, _pressure), 0.01f, 0.55f);
            bool meshDirty = false;
            if (SlottedItem.ApplyCarveBrush(_knifePosX, 0f, carveAmount, false))
            {
                _curlAccum = Mathf.Min(0.30f, _curlAccum + carveAmount * 1.45f);
                _activelyCuttingWood = true;
                meshDirty = true;
            }

            // Reward clean passing across knots automatically! (Day 1: hitting wood knot vibrates chains below floor!)
            if (nearKnotZone && SlottedItem.SegDepth[nearKnotSeg] >= 0.72f)
            {
                if (gm.Profile.Day == 1) gm.TriggerDay1KnotChains();
                if (nearKnotSeg == SlottedItem.KnotSeg && !SlottedItem.Knot1Cleared)
                {
                    SlottedItem.Knot1Cleared = true;
                    gm.Profile.Credits += 10;
                    PencilRoomAudio.Instance?.PlayKnotPop();
                    gm.TriggerImpactStamp("QUA MẮT GỖ ÊM! +10 Cr", new Color(0.32f, 0.92f, 0.56f), true);
                }
                else if (nearKnotSeg == SlottedItem.KnotSeg2 && !SlottedItem.Knot2Cleared)
                {
                    SlottedItem.Knot2Cleared = true;
                    gm.Profile.Credits += 10;
                    PencilRoomAudio.Instance?.PlayKnotPop();
                }
            }

            if (meshDirty)
            {
                SlottedItem.RebuildCarvedMesh();
                PencilRoomAudio.Instance?.PlayKnifeCarve(_pressure, SlottedItem.WoodMoisture, 0f);
                if (DustParticles != null && SlotAnchor != null)
                    DustParticles.transform.position = SlotAnchor.TransformPoint(new Vector3(_knifePosX, 0.016f, 0f));
                Color chipCol = new Color(0.74f, 0.52f, 0.28f);
                EmitColoredParticles(chipCol, 4);
                gm.Player?.AddCameraImpulse(0.0014f);
            }

            if (SlottedItem.IsWoodRuined) return;

            deepCount = 0;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
                if (SlottedItem.SegDepth[i] >= 0.80f) deepCount++;
            _groovePassesDone = Mathf.Clamp(Mathf.FloorToInt((deepCount / 20f) * 3f), 0, 3);

            if (deepCount >= PencilItem.CarveSegCount - 1)
            {
                CompleteViseGroove(gm, shallowFinish: false);
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                {
                    AnimatedLeverOrHead.DOLocalMove(_baseToolLocalPos, 0.25f).SetEase(TweenEase.OutCubic);
                    AnimatedLeverOrHead.DOLocalRotate(_baseToolLocalRot.eulerAngles, 0.25f).SetEase(TweenEase.OutCubic);
                }
                if (!_viseClamped)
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
            _viseClamped = false;
            SlottedItem.IsClamped = false;
            GetBenchVise()?.AnimateOpen(0.85f);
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
            int straightPts = Mathf.Clamp(20 - Mathf.RoundToInt(avgOff * 850f) - splinters * 2 - grainPenalty - (shallowFinish ? 2 : 0), 6, 20);
            int alignPts = Mathf.Clamp(20 - (PencilItem.CarveSegCount - carvedCount) - splinters * 2, 6, 20);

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

            if (!cracked && straightPts >= 18)
            {
                gm.Profile.Credits += 15;
                gm.TriggerImpactStamp("RÃNH HOÀN HẢO! +15 Cr", new Color(0.30f, 0.90f, 0.55f), true);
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
                gm.NotifyToast($"Đã đục rãnh xong ({straightPts}/20 thẳng)! Bấm [E] lấy gỗ đặt sang Trạm 3 (Keo & Ép) trước rồi mới gắn ruột chì.", new Color(0.32f, 0.90f, 0.55f));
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
            float rotateAxis, bool lmbHeld, bool lmbDown, bool rmbHeld, bool rmbDown, bool spaceDown, float dt)
        {
            if (SlottedItem.PartKind != RawPartKind.PowderPouch) return;

            SlottedItem.IsKneadingInBowl = true;
            SlottedItem.IsRollingOnBoard = _bakeryStage == 1;

            if (lmbDown && player != null && !player.IsFocusMode)
                player.EnterFocusMode(this);

            // Phase 1: Knead scooped graphite + clay + water smoothly into dough (moisture sweet spot 35% - 75%)
            if (_bakeryStage == 0)
            {
                SlottedItem.MixMoisture = _mixMoisture;
                int mPct = Mathf.RoundToInt(_mixMoisture * 100f);

                if (SlottedItem.GraphiteScoops + SlottedItem.ClayScoops <= 0)
                {
                    SetWarning("Bát mới chỉ có nước — Bấm [Esc] múc Bột Than Chì & Đất Sét đổ vào bát!", 0.5f);
                    return;
                }
                if (_mixMoisture < 0.35f)
                {
                    SetWarning($"BỘT QUÁ KHÔ ({mPct}% < 35%) — Bấm [Esc], cầm Can nước [E] rồi giữ [Chuột trái] đổ nước vào bát!", 0.5f);
                    if (lmbDown)
                        gm.NotifyToast($"Bột khô nứt không ép được ({mPct}%)! Cầm Can nước xanh [E] rồi giữ [LMB] đổ nước vào bát.", new Color(0.45f, 0.86f, 0.98f));
                    return;
                }
                if (_mixMoisture > 0.75f)
                {
                    SetWarning($"BỘT QUÁ NHÃO ({mPct}% > 75%) — Bấm [Esc], múc thêm bột Than chì hoặc Đất sét khô đổ vào chữa cháy!", 0.5f);
                    if (lmbDown)
                        gm.NotifyToast($"Hỗn hợp bị nhão ({mPct}%)! Múc thêm bột Than chì hoặc Đất sét khô đổ vào bát để giảm ẩm.", new Color(0.96f, 0.65f, 0.28f));
                    return;
                }

                if (spaceDown && _kneadHomogeneity >= 0.85f)
                {
                    _bakeryStage = 1;
                    _doughTransferT = 0f;
                    _doughLandedFxPlayed = false;
                    _rollProgress = 0f;
                    _rollDropT = 0f;
                    SlottedItem.IsRollingOnBoard = true;
                    PencilRoomAudio.Instance?.PlayConfirmSpace();
                    gm.NotifyToast("Đã cho khối bột vào máy ép! Giữ [E] hoặc giữ [LMB] + Xoay chuột để ép khuôn ruột chì!", new Color(0.32f, 0.90f, 0.58f));
                    return;
                }

                bool eKneadHeld = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.isPressed;
                if (lmbHeld || eKneadHeld)
                {
                    float swirl = eKneadHeld ? 16f : Mathf.Clamp(md.magnitude, 0f, 34f);
                    if (!eKneadHeld && swirl < 0.45f)
                    {
                        _pestlePlunge = Mathf.MoveTowards(_pestlePlunge, 0.25f, dt * 6f);
                        SetWarning("Giữ [E] hoặc giữ [Chuột trái] + Xoay chuột vòng tròn để nhào bột!", 0.4f);
                    }
                    else
                    {
                        // Decrement angle so pestle orbits CLOCKWISE (+X -> -Z -> -X -> +Z) when viewed from above!
                        _pestleAngle -= Mathf.Min(swirl * 0.14f, 7.5f * dt);
                        _pestlePlunge = 0.55f + Mathf.Abs(Mathf.Sin(_pestleAngle * 1.3f)) * 0.45f;
                        float kneadStep = eKneadHeld ? (0.29f * dt) : Mathf.Min(swirl * 0.00024f, 0.30f * dt);
                        _kneadHomogeneity = Mathf.Clamp01(_kneadHomogeneity + kneadStep);
                        SlottedItem.MixHomogeneity = _kneadHomogeneity;
                        SlottedItem.LiveKneadSquish = _pestlePlunge;
                        SlottedItem.LiveRollStretch = 0f;
                        SlottedItem.RefreshVisuals();

                        if (Random.value < 0.35f)
                        {
                            PencilRoomAudio.Instance?.PlayMixSquish(0.56f);
                            EmitColoredParticles(new Color(0.24f, 0.24f, 0.26f), 2);
                        }
                        if (gm.Player != null && Random.value < 0.18f) gm.Player.AddCameraImpulse(0.0016f);

                        if (_kneadHomogeneity >= 1.0f)
                        {
                            _bakeryStage = 1;
                            UpdateBowlWaterVisual();
                            _doughTransferT = 0f;
                            _doughLandedFxPlayed = false;
                            _rollProgress = 0f;
                            _rollPinOffsetZ = 0f;
                            _rollDropT = 0f;
                            SlottedItem.IsRollingOnBoard = true;
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                            gm.Player?.AddCameraImpulse(0.006f);
                            gm.TriggerImpactStamp("BỘT NHUYỄN! NẠP VÀO MÁY ÉP", new Color(0.35f, 0.90f, 0.58f), true);
                            gm.NotifyToast("Đang nạp khối bột chì dẻo vào phễu Máy Ép... Giữ [E] hoặc giữ [LMB] + Xoay chuột để ép khuôn ruột chì!", new Color(0.95f, 0.84f, 0.34f));
                        }
                    }
                }
                else
                {
                    _pestlePlunge = Mathf.MoveTowards(_pestlePlunge, 0f, dt * 8f);
                    SlottedItem.LiveKneadSquish = Mathf.MoveTowards(SlottedItem.LiveKneadSquish, 0.08f, dt * 4f);
                    SlottedItem.RefreshVisuals();
                }
                return;
            }

            // Phase 2: Crank-Synchronized Extrusion — Hold [E] OR Hold [LMB] + Swirl Mouse!
            int trayCount = _catchTrayItem != null ? _catchTrayItem.RemainingLeads : 0;
            bool hasDough = SlottedItem != null && _extrudedRodsInBatch < 3;
            if (!hasDough || trayCount >= 3)
            {
                if (trayCount >= 3)
                    CompleteExtruderBatch(gm, player);
                return;
            }

            if (_doughTransferT < 1f) return;

            bool eCrankHeld = UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.eKey.isPressed;
            if (lmbHeld || rmbHeld || eCrankHeld)
            {
                float swirl = eCrankHeld ? 24f : Mathf.Clamp(md.magnitude, 0f, 36f);
                if (!eCrankHeld && swirl < 0.40f)
                {
                    SetWarning("Giữ [E] hoặc giữ [Chuột trái] + Xoay chuột để quay tay trục máy ép!", 0.4f);
                }
                else
                {
                    float deltaAngle = eCrankHeld ? (340f * dt) : Mathf.Min(swirl * 12f, 420f * dt);
                    _crankAngleDeg += deltaAngle;
                    _rollPinPhase += deltaAngle * Mathf.Deg2Rad;

                    // Spawn currentCore (PhoiRuotBut) with pivot at root, growing along local +Z out of nozzlePoint
                    if (_currentExtrudingCore == null)
                        _currentExtrudingCore = SpawnExtrudingCoreVisual();

                    _extrudeProgress = Mathf.Clamp01(_extrudeProgress + (deltaAngle / 360f) * 0.58f);
                    if (_currentExtrudingCore != null)
                        _currentExtrudingCore.localScale = new Vector3(1f, 1f, Mathf.Max(0.02f, _extrudeProgress));

                    _rollProgress = Mathf.Clamp01((_extrudedRodsInBatch + _extrudeProgress) / 3f);

                    // Subtle machine body vibration (DOShakePosition 0.003) & mechanical grinding sound synced to crank speed
                    _extruderShakeCooldown -= dt;
                    if (_extruderShakeCooldown <= 0f)
                    {
                        _extruderShakeCooldown = 0.11f;
                        if (ExtruderBodyTransform != null)
                            ExtruderBodyTransform.DOShakePosition(0.09f, 0.003f);
                        float pitch = Mathf.Lerp(0.45f, 0.95f, Mathf.InverseLerp(2f, 28f, swirl));
                        PencilRoomAudio.Instance?.PlayMixSquish(pitch);
                        if (ExtruderNozzlePoint != null && DustParticles != null)
                        {
                            DustParticles.transform.position = ExtruderNozzlePoint.position;
                            EmitColoredParticles(new Color(0.18f, 0.18f, 0.21f), 2);
                        }
                    }

                    // Rod reached 100% length -> cut, DOPunchScale, DOJump + DORotateQuaternion into next tray slot!
                    if (_extrudeProgress >= 1f)
                    {
                        CutAndDropCoreToTray(gm, player);
                    }
                }
            }
        }

        private Transform SpawnExtrudingCoreVisual()
        {
            Transform parent = ExtruderNozzlePoint != null ? ExtruderNozzlePoint : transform;
            var root = new GameObject("PhoiRuotBut").transform;
            root.SetParent(parent, false);
            root.localPosition = Vector3.zero;
            root.localRotation = Quaternion.identity;
            root.localScale = new Vector3(1f, 1f, 0.02f);

            // Cylinder mesh offset +0.132 along local +Z so root pivot is at nozzle mouth and scales cleanly outward along +Z!
            var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            rod.name = "CoreMesh";
            Destroy(rod.GetComponent<Collider>());
            rod.transform.SetParent(root, false);
            rod.transform.localPosition = new Vector3(0f, 0f, 0.132f);
            rod.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            rod.transform.localScale = new Vector3(0.016f, 0.132f, 0.016f);
            var mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.16f, 0.16f, 0.18f));
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.16f);
            rod.GetComponent<Renderer>().sharedMaterial = mat;
            return root;
        }

        private void CutAndDropCoreToTray(PencilRoomGameManager gm, PlayerController player)
        {
            int gScoops = SlottedItem != null ? SlottedItem.GraphiteScoops : 1;
            int cScoops = SlottedItem != null ? SlottedItem.ClayScoops : 1;
            bool isBox7 = SlottedItem != null && SlottedItem.IsFromBox7;
            GraphiteGrade grade = (gScoops == 1 && cScoops == 2) ? GraphiteGrade.HB
                : ((gScoops == 2 && cScoops == 1) ? GraphiteGrade.B2
                : ((gScoops == 3 && cScoops == 1) ? GraphiteGrade.B4
                : (gScoops <= 1 ? GraphiteGrade.HB : (gScoops == 2 ? GraphiteGrade.B2 : GraphiteGrade.B4))));

            int currentTrayCount = _catchTrayItem != null ? _catchTrayItem.RemainingLeads : 0;
            int slotIdx = Mathf.Clamp(currentTrayCount, 0, 2);
            Transform targetSlot = (ExtruderTraySlots != null && slotIdx < ExtruderTraySlots.Length) ? ExtruderTraySlots[slotIdx] : null;
            Vector3 jumpTarget = targetSlot != null ? targetSlot.position : (SlotAnchor.TransformPoint(new Vector3(0.96f, -0.12f, -0.36f)));
            Quaternion rotTarget = targetSlot != null ? targetSlot.rotation : Quaternion.identity;

            // Cut sound + DOPunchScale + DOJump + DORotateQuaternion into ceramic tray slot!
            PencilRoomAudio.Instance?.PlayPressClank();
            gm.Player?.AddCameraImpulse(0.006f);
            var flyingCore = _currentExtrudingCore;
            _currentExtrudingCore = null;
            _extrudeProgress = 0f;
            _extrudedRodsInBatch++;

            bool batchDone = _extrudedRodsInBatch >= 3 || (currentTrayCount + 1) >= 3;

            if (flyingCore != null)
            {
                flyingCore.SetParent(null, true);
                flyingCore.DOPunchScale(new Vector3(0.22f, 0.22f, -0.08f), 0.14f);
                flyingCore.DORotateQuaternion(rotTarget, 0.35f).SetEase(TweenEase.OutCubic);
                flyingCore.DOJump(jumpTarget, 0.04f, 1, 0.35f).OnComplete(() =>
                {
                    if (flyingCore != null) Destroy(flyingCore.gameObject);
                    AddOneRodToCatchTray(gm, gScoops, cScoops, grade, isBox7);
                });
            }
            else
            {
                AddOneRodToCatchTray(gm, gScoops, cScoops, grade, isBox7);
            }

            if (batchDone)
                CompleteExtruderBatch(gm, player);
            else
                gm.NotifyToast($"Đã cắt phôi {_extrudedRodsInBatch}/3 thả vào khay gốm! Tiếp tục quay tay cầm để đùn thanh tiếp theo.", new Color(0.32f, 0.90f, 0.95f));
        }

        private void AddOneRodToCatchTray(PencilRoomGameManager gm, int gScoops, int cScoops, GraphiteGrade grade, bool isBox7)
        {
            if (_catchTrayItem == null)
            {
                var tray = gm.SpawnItem(RawPartKind.UnfiredLeadRod, SlotAnchor.TransformPoint(new Vector3(0.842f, -0.170f, -0.420f)));
                tray.IsClamped = true;
                tray.Rb.isKinematic = true;
                tray.Rb.useGravity = false;
                tray.transform.SetParent(SlotAnchor, false);
                tray.transform.localPosition = new Vector3(0.842f, -0.170f, -0.420f);
                tray.transform.localRotation = Quaternion.identity;
                tray.GraphiteScoops = gScoops;
                tray.ClayScoops = cScoops;
                tray.RemainingLeads = 1;
                tray.BakeOutcome = LeadBakeOutcome.Raw;
                tray.Grade = grade;
                tray.IsFromBox7 = isBox7;
                tray.MixMoisture = 0.56f;
                tray.MixHomogeneity = 1f;
                tray.LeadBurnedOrCracked = false;
                tray.IsLeadBrittle = false;
                tray.CutLengthRatio = 0.80f;
                tray.RefreshVisuals();
                _catchTrayItem = tray;
            }
            else
            {
                _catchTrayItem.RemainingLeads = Mathf.Min(3, _catchTrayItem.RemainingLeads + 1);
                _catchTrayItem.GraphiteScoops = gScoops;
                _catchTrayItem.ClayScoops = cScoops;
                _catchTrayItem.Grade = grade;
                _catchTrayItem.IsFromBox7 = _catchTrayItem.IsFromBox7 || isBox7;
                _catchTrayItem.RefreshVisuals();
            }
        }

        private void CompleteExtruderBatch(PencilRoomGameManager gm, PlayerController player)
        {
            if (SlottedItem != null)
            {
                Destroy(SlottedItem.gameObject);
                SlottedItem = null;
            }
            if (_currentExtrudingCore != null)
            {
                Destroy(_currentExtrudingCore.gameObject);
                _currentExtrudingCore = null;
            }
            _extrudeProgress = 0f;
            _extrudedRodsInBatch = 0;
            ResetMiniState();
            PencilRoomAudio.Instance?.PlayConfirmSpace();
            gm.Player?.AddCameraImpulse(0.010f);
            player?.ExitFocusMode();
            gm.TriggerImpactStamp("ĐẦY KHAY 3/3 THANH CHÌ! BÊ SANG LÒ NUNG!", new Color(0.32f, 0.94f, 0.62f), true);
            gm.NotifyToast("Đã đùn xong 3 thanh phôi ruột chì nằm gọn trên khay gốm! Bấm [E] bê khay 2 tay sang [Lò Nung]!", new Color(0.32f, 0.94f, 0.62f));
        }

        private void StepLeadKiln(
            PencilRoomGameManager gm, PlayerController player, float scrollSteps,
            bool lmbHeld, bool lmbDown, bool spaceDown, float dt)
        {
            if (SlottedItem == null || SlottedItem.PartKind != RawPartKind.UnfiredLeadRod) return;

            if (_kilnAutoBaking)
            {
                // Currently baking — player can watch the mechanical timer knob wind down or press [Esc] to do other work
                return;
            }

            var cam = Camera.main;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            Vector2 mousePos = mouse != null ? mouse.position.ReadValue() : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            bool clickedTemp = false;
            bool clickedTime = false;
            bool clickedDoor = false;
            int scrollDir = scrollSteps > 0.1f ? 1 : (scrollSteps < -0.1f ? -1 : 0);

            if (cam != null)
            {
                Vector3 spTemp = cam.WorldToScreenPoint(GetKilnTempKnobWorldPos());
                Vector3 spTime = cam.WorldToScreenPoint(GetKilnTimeKnobWorldPos());
                Vector3 spDoor = cam.WorldToScreenPoint(GetKilnDoorHandleWorldPos());

                float dTemp = spTemp.z > 0.05f ? Vector2.Distance(mousePos, new Vector2(spTemp.x, spTemp.y)) : 9999f;
                float dTime = spTime.z > 0.05f ? Vector2.Distance(mousePos, new Vector2(spTime.x, spTime.y)) : 9999f;
                float dDoor = spDoor.z > 0.05f ? Vector2.Distance(mousePos, new Vector2(spDoor.x, spDoor.y)) : 9999f;

                if (dTemp <= 78f && (lmbDown || scrollDir != 0)) clickedTemp = true;
                else if (dTime <= 78f && (lmbDown || scrollDir != 0)) clickedTime = true;
                else if (dDoor <= 72f && lmbDown) clickedDoor = true;
            }

            if (clickedTemp)
            {
                int step = scrollDir < 0 ? 2 : 1;
                _kilnHeatLevel = ((_kilnHeatLevel - 1 + step) % 3) + 1;
                _kilnTempC = _kilnHeatLevel == 1 ? 650f : (_kilnHeatLevel == 2 ? 850f : 1050f);
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.AddCameraImpulse(0.004f);
                string hLabel = _kilnHeatLevel == 1 ? "MỨC 1 (THẤP — 650°C)" : (_kilnHeatLevel == 2 ? "MỨC 2 (VỪA — 850°C)" : "MỨC 3 (CAO — 1050°C)");
                gm.NotifyToast($"Đã vặn Núm Nhiệt Độ sang {hLabel}!", new Color(0.98f, 0.74f, 0.30f));
                return;
            }

            if (clickedTime)
            {
                int step = scrollDir < 0 ? 2 : 1;
                _kilnTimeLevel = ((_kilnTimeLevel - 1 + step) % 3) + 1;
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.AddCameraImpulse(0.004f);
                string tLabel = _kilnTimeLevel == 1 ? "NGẮN (3s)" : (_kilnTimeLevel == 2 ? "VỪA (4s)" : "DÀI (6s)");
                gm.NotifyToast($"Đã vặn Núm Thời Gian sang {tLabel}!", new Color(0.42f, 0.90f, 0.98f));
                return;
            }

            if (spaceDown || clickedDoor)
            {
                _kilnDoorClosed = true;
                _kilnAutoBaking = true;
                _kilnTempC = _kilnHeatLevel == 1 ? 650f : (_kilnHeatLevel == 2 ? 850f : 1050f);
                _kilnPower = _kilnHeatLevel == 1 ? 0.35f : (_kilnHeatLevel == 2 ? 0.68f : 0.96f);
                _kilnBakeProgress = 0f;
                _kilnOverheat = 0f;
                _kilnDoneBellPlayed = false;
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.AddCameraImpulse(0.008f);
                string lvlName = _kilnHeatLevel == 1 ? "Mức 1 (Thấp)" : (_kilnHeatLevel == 2 ? "Mức 2 (Vừa)" : "Mức 3 (Cao)");
                string timeName = _kilnTimeLevel == 1 ? "3s" : (_kilnTimeLevel == 2 ? "4s" : "6s");
                gm.NotifyToast($"Đã đóng cửa & bật lò ở {lvlName} — {timeName}! ([Esc] có thể đi làm việc khác trong lúc chờ)", new Color(0.98f, 0.68f, 0.28f));
            }
        }

        private void CompleteKilnBaking(PencilRoomGameManager gm, PlayerController player)
        {
            _kilnDoorClosed = true;
            _kilnPower = 0.0f;
            int gScoops = SlottedItem.GraphiteScoops;
            int cScoops = SlottedItem.ClayScoops;

            // Classify resulting lead grade from Graphite : Clay ratio
            if (gScoops >= 3 && cScoops <= 1) SlottedItem.Grade = GraphiteGrade.B4;
            else if (gScoops > cScoops) SlottedItem.Grade = GraphiteGrade.B2;
            else SlottedItem.Grade = GraphiteGrade.HB; // 1:1 balanced (Yellow) or high-clay hard 2H (Orange)

            float totalTime = Mathf.Max(0.1f, _kilnBakeElapsed);
            float inZoneRatio = Mathf.Clamp01(_kilnInTargetZoneSec / totalTime);
            float overheatRatio = Mathf.Clamp01(_kilnOverheatSec / totalTime);
            int inZonePct = Mathf.RoundToInt(inZoneRatio * 100f);

            // Stage 4 Rule: Needle must stay inside matching color zone for >= 70% of bake time, and not overheat in Red (>=25%)!
            LeadBakeOutcome outcome;
            if (overheatRatio >= 0.25f)
                outcome = LeadBakeOutcome.Overbaked;
            else if (inZoneRatio >= 0.70f)
                outcome = LeadBakeOutcome.Ideal;
            else
                outcome = LeadBakeOutcome.Underbaked;

            bool passed = outcome == LeadBakeOutcome.Ideal;

            SlottedItem.PartKind = RawPartKind.GraphiteRod;
            SlottedItem.BakeOutcome = outcome;
            SlottedItem.RemainingLeads = Mathf.Max(1, SlottedItem.RemainingLeads);
            SlottedItem.IsLeadBrittle = !passed;
            SlottedItem.LeadBurnedOrCracked = !passed;
            SlottedItem.CutLengthRatio = passed ? 0.80f : 0.65f;
            SlottedItem.RefreshVisuals();

            _kilnExtractActive = false;
            _kilnTraySlideT = 0f;
            _kilnExtractIdeal = passed;

            PencilRoomAudio.Instance?.PlayInspectBell(passed);
            if (gm != null) gm.Player?.AddCameraImpulse(0.010f);
            if (outcome == LeadBakeOutcome.Overbaked)
                EmitColoredParticles(new Color(0.10f, 0.10f, 0.12f), 20);
            else
                EmitColoredParticles(new Color(0.86f, 0.88f, 0.92f), 10);

            if (gm != null)
            {
                if (outcome == LeadBakeOutcome.Ideal)
                    gm.TriggerImpactStamp($"NUNG HOÀN HẢO ({inZonePct}% ĐÚNG VÙNG) — CHÌ {SlottedItem.Grade}!", new Color(0.32f, 0.94f, 0.58f), true);
                else if (outcome == LeadBakeOutcome.Overbaked)
                    gm.TriggerImpactStamp("CHÌ QUÁ NHIỆT (>550°C) — CHÁY GIÒN GÃY VỤN!", new Color(0.95f, 0.24f, 0.20f), false, true);
                else
                    gm.TriggerImpactStamp($"THIẾU NHIỆT / LỆCH VÙNG ({inZonePct}% < 70%) — CHÌ CHƯA CHÍN!", new Color(0.95f, 0.62f, 0.26f), false, true);

                if (gm.Profile.Day == 3)
                    gm.TriggerDay3KilnWarning();
                else
                    UIManager.GetOrCreate().ShowNotification($"Chuông báo nung xong! ({inZonePct}% trong vùng mục tiêu) — Đeo Bao tay chống nóng và bấm [E] lấy khay chì ra!", passed ? ToastType.Success : ToastType.Warning, 4.0f);
            }
        }

        private void StepGlueAndPress(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool lmbUp, bool rmbHeld, bool rmbDown, bool spaceDown, float dt)
        {
            // Phase 3: Lid Drop + Diegetic Heavy-Resistance Screw-Press Handle Crank (No Progress Bar!)
            if (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)
            {
                if (_lidDropT < 1f) return;

                // Must stand on the front working side of the bench to operate the press handle!
                if (player != null && !IsPlayerOnFrontWorkSide(player))
                {
                    if (lmbDown || spaceDown)
                        gm.NotifyToast("Bạn đang đứng ngược phía bàn! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để quay tay cầm ép!", new Color(0.95f, 0.72f, 0.25f));
                    return;
                }

                // If player pressed [Esc] earlier or walked around from the back side, clicking Station 3 enters Focus Mode cleanly!
                if (player != null && (!player.IsFocusMode || player.FocusedStation != this))
                {
                    if (lmbDown)
                        player.EnterFocusMode(this);
                    return;
                }

                // Dry/brittle cedar breaks slightly sooner (0.90 vs 0.94) for authentic woodworking depth!
                float breakLimit = (SlottedItem != null && SlottedItem.WoodMoisture < 0.28f) ? 0.90f : 0.94f;

                // 5-stage physical torque feel:
                // 0..48%: light free spin -> 48..66%: touching wood -> 66..82%: HEAVY sweet spot
                // -> 82..breakLimit: CRACKING DANGER (glue ooze + crack sounds + scar!) -> >=breakLimit: CRUSHED & RUINED!
                float speedMult;
                if (_pressClampProgress < 0.48f)
                    speedMult = 1.45f;
                else if (_pressClampProgress < 0.66f)
                    speedMult = Mathf.Lerp(1.00f, 0.45f, Mathf.InverseLerp(0.48f, 0.66f, _pressClampProgress));
                else if (_pressClampProgress <= 0.82f)
                    speedMult = 0.18f;
                else
                    speedMult = 0.11f;

                float crankDelta = 0f;

                var cam = Camera.main;
                Vector2 mousePos = UnityEngine.InputSystem.Mouse.current != null
                    ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                    : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
                Vector3 handleScreen3 = cam != null
                    ? cam.WorldToScreenPoint(GetPressHandleWorldPos())
                    : new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 1f);
                Vector2 handleScreen = new Vector2(handleScreen3.x, handleScreen3.y);
                Vector2 rel = mousePos - handleScreen;

                if (lmbDown)
                {
                    float grabRadiusPx = Mathf.Max(230f, Screen.height * 0.38f);
                    if (handleScreen3.z > 0f && rel.magnitude <= grabRadiusPx)
                    {
                        _isGrabbingPressHandle = true;
                        _pressWasHeld = true;
                        _lastHandleMouseAngleDeg = Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg;
                        PencilRoomAudio.Instance?.PlayScrollTick(1.18f);
                    }
                    else
                    {
                        SetWarning("Hãy đưa con trỏ chuột lên TAY CẦM TRỤC VÍT (vòng tròn) rồi giữ [Chuột trái] xoay theo chiều kim đồng hồ!", 1.1f);
                    }
                }

                bool isUnclampOrCure = _pressState == PressCycleState.CuringGlue || _pressState == PressCycleState.Unclamping;

                if (lmbHeld && _isGrabbingPressHandle)
                {
                    if (rel.magnitude >= 16f)
                    {
                        float curAngle = Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg;
                        float deltaAngle = Mathf.DeltaAngle(_lastHandleMouseAngleDeg, curAngle);
                        _lastHandleMouseAngleDeg = curAngle;
                        // Screen space (+Y up): clockwise drag has negative deltaAngle -> positive cwDeg screws DOWN (+Y Unity)
                        float cwDeg = Mathf.Clamp(-deltaAngle, -36f, 36f);
                        if (Mathf.Abs(cwDeg) > 0.05f)
                        {
                            if (isUnclampOrCure)
                            {
                                // When locked/cured, block accidental clockwise crushing and make counter-clockwise unscrewing crisp & responsive!
                                if (cwDeg < 0f)
                                {
                                    float breakStatic = _pressClampProgress > (_pressLockedForce - 0.08f) ? 0.85f : 1.65f;
                                    crankDelta += (cwDeg / 900f) * breakStatic;
                                }
                                else
                                {
                                    SetWarning("Kẹp đã khóa! Hãy xoay NGƯỢC chiều kim đồng hồ (↺) để mở kẹp ra!", 0.65f);
                                }
                            }
                            else
                            {
                                crankDelta += cwDeg > 0f
                                    ? (cwDeg / 900f) * speedMult
                                    : (cwDeg / 900f) * 0.95f;
                            }
                        }
                    }
                    else if (Mathf.Abs(rotateAxis) < 0.1f && Mathf.Abs(scrollSteps) < 0.1f)
                    {
                        SetWarning(isUnclampOrCure
                            ? "Kéo chuột rộng ra vòng ngoài tay cầm rồi xoay NGƯỢC chiều kim đồng hồ (↺) để mở kẹp!"
                            : "Kéo chuột rộng ra vòng ngoài tay cầm rồi xoay theo chiều kim đồng hồ!", 0.45f);
                    }
                }

                if (lmbUp)
                    _isGrabbingPressHandle = false;

                // Keyboard [D]/[A] or Mouse [Scroll] also work cleanly
                if (rotateAxis > 0.1f && !isUnclampOrCure)
                {
                    _pressWasHeld = true;
                    crankDelta += 0.34f * speedMult * dt;
                }
                else if (rotateAxis < -0.1f)
                {
                    crankDelta -= (isUnclampOrCure ? 0.52f : 0.34f) * dt;
                }

                if (scrollSteps > 0.1f && !isUnclampOrCure)
                {
                    _pressWasHeld = true;
                    crankDelta += 0.042f * speedMult;
                }
                else if (scrollSteps < -0.1f)
                {
                    crankDelta -= isUnclampOrCure ? 0.055f : 0.036f;
                }

                if (Mathf.Abs(crankDelta) > 0.0001f)
                {
                    float prevPct = _pressClampProgress;
                    _pressClampProgress = Mathf.Clamp01(_pressClampProgress + crankDelta);
                    _pressVisualProgress = _pressClampProgress;
                    if (crankDelta > 0f)
                    {
                        float res = PressResistance01;
                        _pressRumbleAmp = res;

                        // Distinct tactile seat thump the instant the plate hits the heavy sweet-spot threshold (~66%)!
                        if (!_pressHeavyCuePlayed && _pressClampProgress >= 0.66f)
                        {
                            _pressHeavyCuePlayed = true;
                            PencilRoomAudio.Instance?.PlayWoodBump(0.88f);
                            gm.Player?.AddCameraImpulse(0.014f);
                            EmitColoredParticles(new Color(0.86f, 0.78f, 0.62f), 5);
                        }

                        // Cracking danger warning (~82%): audible wood crack + visible crack scar + golden honey glue oozing!
                        if (!_pressCrackWarnPlayed && _pressClampProgress >= 0.82f)
                        {
                            _pressCrackWarnPlayed = true;
                            PencilRoomAudio.Instance?.PlayKnotTick();
                            PencilRoomAudio.Instance?.PlayWoodBump(0.95f);
                            gm.Player?.AddCameraImpulse(0.020f);
                            if (SlottedItem != null)
                            {
                                SlottedItem.ShowLiveCrackScar = true;
                                SlottedItem.RefreshVisuals();
                            }
                            EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 6);
                            SetWarning("RĂNG RẮC!! GỖ SẮP VỠ — XOAY NGƯỢC LẠI NGAY KẺO NÁT PHÔI!", 1.2f);
                        }

                        // Lower, heavier mechanical pitch as torque increases
                        if (Mathf.FloorToInt(_pressClampProgress * 22f) != Mathf.FloorToInt(prevPct * 22f))
                            PencilRoomAudio.Instance?.PlayScrollTick(Mathf.Lerp(1.18f, 0.54f, res));

                        if (_pressClampProgress >= 0.48f && Random.value < (0.18f + res * 0.28f))
                            PencilRoomAudio.Instance?.PlayWoodBump(0.32f + res * 0.62f);

                        if (gm.Player != null && res > 0.10f)
                            gm.Player.AddCameraImpulse(0.0046f * res);

                        // Rapid wood-creak ticks + golden amber glue squeezing out in the cracking zone (>82%)!
                        if (_pressClampProgress >= 0.82f)
                        {
                            if (Random.value < 0.36f)
                            {
                                EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 3);
                                PencilRoomAudio.Instance?.PlayPaintDrip();
                            }
                            if (Random.value < 0.24f)
                                PencilRoomAudio.Instance?.PlayKnotTick();
                        }
                    }
                    else
                    {
                        if (_pressClampProgress < 0.64f) _pressHeavyCuePlayed = false;
                        if (_pressClampProgress < 0.80f)
                        {
                            _pressCrackWarnPlayed = false;
                            if (SlottedItem != null && !SlottedItem.IsWoodRuined && SlottedItem.ShowLiveCrackScar)
                            {
                                SlottedItem.ShowLiveCrackScar = false;
                                SlottedItem.RefreshVisuals();
                            }
                        }
                        if (Mathf.FloorToInt(_pressClampProgress * 22f) != Mathf.FloorToInt(prevPct * 22f))
                            PencilRoomAudio.Instance?.PlayScrollTick(1.05f);
                    }
                }

                if (SlottedItem != null)
                {
                    // Compress the wood only after the descending PressPlate physically makes contact (~48% stroke)
                    float contactT = Mathf.InverseLerp(0.48f, 1.0f, _pressClampProgress);
                    float squash = 1f - contactT * 0.22f;
                    SlottedItem.transform.localScale = new Vector3(1f, squash, 1f + contactT * 0.08f);
                }

                // === CASE A: Unclamping (after glue dries OR player forces open early during CuringGlue) ===
                if (isUnclampOrCure)
                {
                    // Plate has been unscrewed cleanly off the pencil (<= 14% stroke) -> finish Phase 3 & evaluate!
                    if (_pressClampProgress <= 0.14f)
                    {
                        bool openedEarly = _pressCureProgress < 1f;
                        bool overPressed = _pressLockedForce >= 0.82f;
                        bool sweetSpot = _pressLockedForce >= 0.66f && _pressLockedForce < 0.82f;

                        _pressVisualProgress = _pressClampProgress;
                        _pressHoldImpactTimer = 0f;
                        _pressRumbleAmp = 0f;
                        _isGrabbingPressHandle = false;
                        _pressHeavyCuePlayed = false;
                        _pressCrackWarnPlayed = false;
                        _pressClampPending = false;
                        _pressState = PressCycleState.None;
                        _pressWasHeld = false;
                        _pressClampProgress = 0f;

                        if (SlottedItem != null)
                        {
                            SlottedItem.transform.localScale = Vector3.one;
                            SlottedItem.transform.localRotation = Quaternion.identity;
                            SlottedItem.LiveGlueFill = 0f;
                            SlottedItem.ResetGlueSegs();
                            SlottedItem.SetTopWoodAnimOffset(0f, 0f);
                        }
                        PencilRoomAudio.Instance?.PlayPressClank();
                        gm.Player?.AddCameraImpulse(0.018f);
                        EmitColoredParticles(overPressed ? new Color(0.92f, 0.65f, 0.14f) : new Color(0.92f, 0.88f, 0.78f), 10);
                        player?.ExitFocusMode();

                        if (openedEarly)
                        {
                            SlottedItem.Quality.Intactness = Mathf.Max(3, SlottedItem.Quality.Intactness - 4);
                            gm.TriggerImpactStamp("MỞ KẸP SỚM — KEO CHƯA KHÔ!", new Color(0.95f, 0.58f, 0.22f), false, true);
                            gm.NotifyToast("Mở kẹp khi keo chưa kịp khô khiến mép dính yếu! Bấm [E] lấy phôi qua Trạm 4.", new Color(0.95f, 0.65f, 0.25f));
                        }
                        else if (sweetSpot)
                        {
                            gm.Profile.Credits += 15;
                            SlottedItem.Quality.Intactness = Mathf.Min(10, SlottedItem.Quality.Intactness + 1);
                            gm.TriggerImpactStamp("ÉP KHÍT & KHÔ KEO HOÀN HẢO! +15 Cr", new Color(0.32f, 0.94f, 0.60f), true);
                            gm.NotifyToast("Ép chuẩn lực & chờ keo khô hoàn hảo! Bấm [E] lấy phôi qua Trạm 4 (Tiện tròn thân bút).", new Color(0.32f, 0.92f, 0.58f));
                        }
                        else if (overPressed)
                        {
                            SlottedItem.Quality.GlueOverflow = true;
                            SlottedItem.Quality.SurfaceSmoothness = Mathf.Max(3, SlottedItem.Quality.SurfaceSmoothness - 3);
                            SlottedItem.Quality.Intactness = Mathf.Max(3, SlottedItem.Quality.Intactness - 3);
                            gm.TriggerImpactStamp("VẶN QUÁ TAY — NỨT MÉP & XÌ KEO!", new Color(0.95f, 0.45f, 0.25f), false, true);
                            gm.NotifyToast("Lúc khóa kẹp vặn hơi quá tay làm xì keo & rạn mép gỗ! Bấm [E] lấy qua Trạm 4 mài lại.", new Color(0.95f, 0.55f, 0.25f));
                        }
                        else
                        {
                            SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 3);
                            gm.TriggerImpactStamp("ÉP HƠI NON!", new Color(0.95f, 0.76f, 0.28f), false);
                            gm.NotifyToast("Lúc khóa kẹp lực hơi lỏng — nắp chưa ép sát hẳn. Bấm [E] mang qua Trạm 4.", new Color(0.95f, 0.76f, 0.28f));
                        }
                        SlottedItem.RefreshVisuals();
                    }
                    return;
                }

                // === CASE B: Tightening — releasing [LMB] NEVER auto-locks! Only [Space] locks & starts 5s glue cure,
                // while forcing past breakLimit CRUSHES & RUINS the pencil immediately! ===
                if (_pressClampProgress >= breakLimit)
                {
                    _pressVisualProgress = _pressClampProgress;
                    _pressHoldImpactTimer = 0.22f;
                    _pressRumbleAmp = 0f;
                    _isGrabbingPressHandle = false;
                    _pressHeavyCuePlayed = false;
                    _pressCrackWarnPlayed = false;
                    _pressClampPending = false;
                    _pressState = PressCycleState.None;
                    _pressWasHeld = false;
                    _pressClampProgress = 0f;

                    if (SlottedItem != null)
                    {
                        SlottedItem.IsWoodRuined = true;
                        SlottedItem.ShowLiveCrackScar = true;
                        SlottedItem.Quality.WoodCracked = true;
                        SlottedItem.Quality.LeadMisaligned = true;
                        SlottedItem.Quality.GlueOverflow = true;
                        SlottedItem.Quality.Intactness = 1;
                        SlottedItem.Quality.Straightness = 2;
                        SlottedItem.LiveGlueFill = 0f;
                        SlottedItem.ResetGlueSegs();
                        SlottedItem.SetTopWoodAnimOffset(0f, 0f);
                        // Visibly crushed, flattened, and twisted wreck under the press!
                        SlottedItem.transform.localScale = new Vector3(1.04f, 0.56f, 1.24f);
                        SlottedItem.transform.localRotation = Quaternion.Euler(0f, 8f, -5f);
                        SlottedItem.RefreshVisuals();
                    }
                    PencilRoomAudio.Instance?.PlayCrackError();
                    PencilRoomAudio.Instance?.PlayGraphiteSnap();
                    gm.Player?.AddCameraImpulse(0.045f);
                    EmitColoredParticles(new Color(0.56f, 0.36f, 0.20f), 14); // Brown cedar splinters
                    EmitColoredParticles(new Color(0.14f, 0.14f, 0.16f), 10); // Snapped black graphite core
                    EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 10); // Burst golden honey glue
                    player?.ExitFocusMode();
                    gm.TriggerImpactStamp("RẮC!! ÉP QUÁ CHẶT — NÁT VỠ PHÔI BÚT!", new Color(0.96f, 0.20f, 0.16f), false, true);
                    gm.NotifyToast("Ép quá chặt làm gãy nát lõi chì & vỡ toác gỗ! Bấm [E] lấy phôi hỏng vứt vào Thùng Phế Liệu (màu xanh)!", new Color(0.98f, 0.32f, 0.24f));
                    return;
                }

                if (spaceDown)
                {
                    if (_pressClampProgress < 0.48f)
                    {
                        SetWarning("Tấm ép chưa chạm chặt nắp gỗ! Hãy nắm tay cầm xoay theo chiều kim đồng hồ cho đến khi NẶNG CHẮC TAY rồi bấm [Space]!", 1.2f);
                        return;
                    }
                    // Lock the screw clamp at current torque & start 5s background glue curing (player free to multitask!)
                    _pressLockedForce = _pressClampProgress;
                    _pressCureProgress = 0f;
                    _pressState = PressCycleState.CuringGlue;
                    _isGrabbingPressHandle = false;
                    _pressRumbleAmp = 0f;
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.016f);
                    EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 5);
                    player?.ExitFocusMode();
                    gm.TriggerImpactStamp("ĐÃ KHÓA KẸP — CHỜ KEO KHÔ (5s)!", new Color(0.32f, 0.88f, 0.96f), true);
                    gm.NotifyToast("Đã khóa kẹp chờ keo khô (~5 giây)! Bạn có thể đi làm việc khác rồi quay lại xoay NGƯỢC tay cầm mở kẹp!", new Color(0.45f, 0.90f, 0.98f));
                }
                return;
            }

            if (SlottedItem.Stage == PencilStage.Grooved)
            {
                if (lmbHeld)
                    gm.NotifyToast("Chưa gắn ruột chì! Mang [Lõi Chì đã nung] lại bấm [E] gắn vào rãnh trước.", new Color(0.95f, 0.78f, 0.30f));
                return;
            }

            if (SlottedItem.Stage == PencilStage.Glued || SlottedItem.Stage == PencilStage.Assembled)
                return;

            if (SlottedItem.Stage != PencilStage.LeadFitted || _leadFitAnimActive) return;

            // Must stand on the front working side of the bench to apply glue!
            if (player != null && !IsPlayerOnFrontWorkSide(player))
            {
                if (lmbDown || spaceDown)
                    gm.NotifyToast("Bạn đang đứng ngược phía bàn! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để tra keo!", new Color(0.95f, 0.72f, 0.25f));
                return;
            }
            if (player != null && (!player.IsFocusMode || player.FocusedStation != this))
            {
                if (lmbDown)
                    player.EnterFocusMode(this);
                return;
            }

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.08f, 0.30f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.8f + _pressure * 0.4f);
            }

            if (spaceDown && _glueCoverage >= 0.70f)
            {
                FinalizeGlueStep(gm, player);
                return;
            }

            var glueCam = Camera.main;
            Vector2 glueMousePos = UnityEngine.InputSystem.Mouse.current != null
                ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // Step A: Glue bottle rests upright on the workbench until the player clicks it with the mouse to pick it up!
            if (!_isHoldingGlueBottle)
            {
                if (lmbDown)
                {
                    Vector3 bottleWorld = GetGlueBottleWorldPos();
                    Vector3 bottleScreen = glueCam != null
                        ? glueCam.WorldToScreenPoint(bottleWorld)
                        : new Vector3(Screen.width * 0.35f, Screen.height * 0.5f, 1f);
                    float distPx = Vector2.Distance(glueMousePos, new Vector2(bottleScreen.x, bottleScreen.y));
                    float grabRadiusPx = Mathf.Max(150f, Screen.height * 0.24f);
                    if (bottleScreen.z > 0f && distPx <= grabRadiusPx)
                    {
                        _isHoldingGlueBottle = true;
                        PencilRoomAudio.Instance?.PlayWoodBump(0.42f);
                        PencilRoomAudio.Instance?.PlayScrollTick(1.18f);
                        gm.NotifyToast("Đã cầm lọ keo! Di chuột dọc các CHẤM VÀNG + Giữ [Chuột phải] (hoặc [F]) để bóp keo ra!", new Color(0.32f, 0.92f, 0.62f));
                    }
                    else
                    {
                        SetWarning("Hãy đưa chuột CLICK [Chuột trái] vào LỌ KEO đặt trên bàn bên trái để cầm lên!", 1.1f);
                    }
                }
                return;
            }

            // [Chuột trái] is ONLY for picking up / putting down the glue bottle
            if (lmbDown)
            {
                _isHoldingGlueBottle = false;
                _isSqueezingGlue = false;
                _isSqueezingInAir = false;
                PencilRoomAudio.Instance?.PlayWoodBump(0.35f);
                return;
            }

            // Step B: Move the held 3D glue bottle 1:1 with the mouse cursor projected onto the wood groove plane!
            if (glueCam != null && SlotAnchor != null)
            {
                Ray mRay = glueCam.ScreenPointToRay(glueMousePos);
                Plane workPlane = new Plane(Vector3.up, SlotAnchor.position + Vector3.up * 0.024f);
                if (workPlane.Raycast(mRay, out float enterDist))
                {
                    Vector3 hitWorld = mRay.GetPoint(enterDist);
                    Vector3 hitLocal = transform.InverseTransformPoint(hitWorld);
                    _glueNozzleX = Mathf.Clamp(hitLocal.x - _glueWorkBaseLocalPos.x, -0.25f, 0.19f);
                    _glueNozzleZ = Mathf.Clamp(hitLocal.z - _glueWorkBaseLocalPos.z, -0.11f, 0.11f);
                }
            }
            if (Mathf.Abs(rotateAxis) > 0.1f)
                _glueNozzleX = Mathf.Clamp(_glueNozzleX + rotateAxis * 0.24f * dt, -0.14f, 0.14f);

            // Dedicated squeeze button: hold [Chuột phải] (RMB) or [F] to squeeze glue out!
            bool squeezeHeld = rmbHeld || (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.fKey.isPressed);
            if (!squeezeHeld) return;

            bool overGroove = _glueNozzleX >= -0.148f && _glueNozzleX <= 0.148f && Mathf.Abs(_glueNozzleZ) <= 0.056f;
            if (!overGroove)
            {
                _isSqueezingInAir = true;
                PencilRoomAudio.Instance?.PlayGlueSquirt(0.35f);
                SetWarning("Đưa đầu vòi lọ keo vào sát các CHẤM VÀNG dọc rãnh gỗ rồi giữ [Chuột phải / F] bóp keo!", 0.45f);
                return;
            }

            _isSqueezingGlue = true;
            if (gm.Profile.GlueStock <= 0) gm.Profile.GlueStock = 99;

            int gSeg = Mathf.Clamp(Mathf.FloorToInt(Mathf.InverseLerp(-0.132f, 0.132f, _glueNozzleX) * 10f), 0, 9);
            float flowRate = Mathf.Lerp(3.2f, 4.8f, _pressure);
            SlottedItem.GlueSegFill[gSeg] = Mathf.Clamp(SlottedItem.GlueSegFill[gSeg] + flowRate * dt, 0f, 1.45f);
            if (SlottedItem.GlueSegFill[gSeg] >= 0.18f)
                _glueSegMask |= (1 << gSeg);
            // Soft brush feathering so a brisk continuous mouse sweep leaves no accidental gaps
            if (gSeg > 0 && SlottedItem.GlueSegFill[gSeg - 1] < 0.55f)
            {
                SlottedItem.GlueSegFill[gSeg - 1] = Mathf.Min(0.75f, SlottedItem.GlueSegFill[gSeg - 1] + flowRate * 0.45f * dt);
                if (SlottedItem.GlueSegFill[gSeg - 1] >= 0.18f) _glueSegMask |= (1 << (gSeg - 1));
            }
            if (gSeg < 9 && SlottedItem.GlueSegFill[gSeg + 1] < 0.55f)
            {
                SlottedItem.GlueSegFill[gSeg + 1] = Mathf.Min(0.75f, SlottedItem.GlueSegFill[gSeg + 1] + flowRate * 0.45f * dt);
                if (SlottedItem.GlueSegFill[gSeg + 1] >= 0.18f) _glueSegMask |= (1 << (gSeg + 1));
            }

            int covered = CountBits(_glueSegMask);
            _glueCoverage = covered / 10f;
            float sum = 0f;
            bool anyOver = false;
            for (int i = 0; i < 10; i++)
            {
                sum += Mathf.Min(1.2f, SlottedItem.GlueSegFill[i]);
                if (SlottedItem.GlueSegFill[i] > 1.22f) anyOver = true;
            }
            _glueLevel = Mathf.Clamp01(sum / 10f);
            SlottedItem.LiveGlueFill = _glueLevel;
            PencilRoomAudio.Instance?.PlayGlueSquirt(_glueLevel);
            if (Random.value < 0.18f)
                EmitColoredParticles(new Color(0.92f, 0.65f, 0.14f), 1);

            if (anyOver)
            {
                SlottedItem.Quality.GlueOverflow = true;
                SetWarning("ĐỌNG KEO Ở ĐỐT NÀY! Di chuột lướt sang đốt trống bên cạnh!", 0.45f);
            }
            else if (covered >= 7 && covered < 10)
            {
                SetWarning($"Đã rải đều {covered}/10 đốt — bôi nốt cho kín 10/10 hoặc bấm [Space]!", 0.4f);
            }

            SlottedItem.RefreshVisuals();

            if (covered >= 9)
                FinalizeGlueStep(gm, player);
        }

        private void FinalizeGlueStep(PencilRoomGameManager gm, PlayerController player)
        {
            if (gm.Profile.GlueStock <= 0) return;
            gm.Profile.GlueStock--;

            _isHoldingGlueBottle = false;
            _isSqueezingGlue = false;
            // Keep Stage = Glued & white glue beads visible so player brings the 2nd grooved wood half to cap it!
            SlottedItem.Stage = PencilStage.Glued;
            SlottedItem.LiveGlueFill = Mathf.Max(0.75f, _glueLevel);
            SlottedItem.RefreshVisuals();
            player?.ExitFocusMode();

            if (SlottedItem.Quality.GlueOverflow)
            {
                SlottedItem.Quality.SurfaceSmoothness = Mathf.Max(4, SlottedItem.Quality.SurfaceSmoothness - 2);
                PencilRoomAudio.Instance?.PlayPaintDrip();
                gm.TriggerImpactStamp("KEO HƠI TRÀN MÉP!", new Color(0.95f, 0.48f, 0.25f), false, true);
                gm.NotifyToast("Đã bôi keo! Lấy thêm 1 [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi mang sang Trạm 3 [E] úp nắp lên!", new Color(0.95f, 0.65f, 0.28f));
            }
            else if (_glueCoverage < 0.80f)
            {
                SlottedItem.Quality.Intactness = Mathf.Max(4, SlottedItem.Quality.Intactness - 2);
                PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
                gm.TriggerImpactStamp("KEO HƠI THIẾU!", new Color(0.95f, 0.72f, 0.28f), false);
                gm.NotifyToast("Đã bôi keo! Lấy thêm 1 [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi mang sang Trạm 3 [E] úp nắp lên!", new Color(0.95f, 0.72f, 0.28f));
            }
            else
            {
                gm.Profile.Credits += 10;
                PencilRoomAudio.Instance?.PlayConfirmSpace();
                gm.TriggerImpactStamp("RẢI KEO ĐỀU CHUẨN! +10 Cr", new Color(0.32f, 0.92f, 0.58f), true);
                gm.NotifyToast("Keo đã rải đều! Lấy thêm 1 [GỖ CEDAR] -> đục rãnh ở Trạm 1 rồi đem về Trạm 3 [E] úp nắp!", new Color(0.32f, 0.92f, 0.58f));
            }
        }

        private void StepTrimAndSand(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps, float rotateAxis,
            bool lmbHeld, bool lmbDown, bool rmbHeld, float dt)
        {
            if (SlottedItem.Stage >= PencilStage.Sanded)
            {
                if (lmbDown)
                    gm.NotifyToast("Đã tiện tròn bút chì xong! Bấm [E] lấy qua Trạm 5 (Sơn & Dập tẩy).", new Color(0.95f, 0.78f, 0.30f));
                return;
            }

            if (!SlottedItem.IsLatheRounding)
            {
                SlottedItem.IsLatheRounding = true;
                SlottedItem.RefreshVisuals();
            }

            // Simple tactile wood-lathe rounding: move Mouse X (or A/D) to slide pencil along the spinning drum; hold [LMB] to press & shave square wood into a sleek round pencil!
            _sandSlideX = Mathf.Clamp(_sandSlideX + md.x * 0.0011f + rotateAxis * 0.26f * dt, -0.132f, 0.132f);

            if (!lmbHeld)
            {
                _latheEngaged = false;
                return;
            }

            // Require Sander_Drum spindle to be powered on and spinning before sanding!
            if (_sanderRpm01 < 0.55f)
            {
                _latheEngaged = false;
                if (lmbDown)
                {
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.NotifyToast(_sanderMotorOn
                        ? "Trục mài đang tăng tốc — chờ 1 giây cho trục xoay đủ vòng rồi mài!"
                        : "Trục máy mài CHƯA QUAY! Bấm [F] bật công tắc cho trục xoay tròn trước khi mài!", new Color(0.96f, 0.72f, 0.25f));
                }
                return;
            }

            _latheEngaged = true;
            // Spin pencil workpiece against the rotating Sander_Drum (drum itself spins in Update around local Z)!
            _rollAngleDeg = (_rollAngleDeg + 780f * dt) % 360f;
            SlottedItem.VisualRollAngleDeg = _rollAngleDeg;

            // Map drum contact position (-_sandSlideX on the sliding pencil) across 16 live deformable segments!
            float contactLocalX = Mathf.Clamp(-_sandSlideX, -0.140f, 0.140f);
            int seg = Mathf.Clamp(Mathf.FloorToInt(Mathf.InverseLerp(-0.140f, 0.140f, contactLocalX) * 16f), 0, 15);

            float shaveRate = 2.6f * dt;
            SlottedItem.LatheSegRound[seg] = Mathf.Clamp(SlottedItem.LatheSegRound[seg] + shaveRate, 0f, 1.45f);
            if (seg > 0) SlottedItem.LatheSegRound[seg - 1] = Mathf.Clamp(SlottedItem.LatheSegRound[seg - 1] + shaveRate * 0.65f, 0f, 1.35f);
            if (seg < 15) SlottedItem.LatheSegRound[seg + 1] = Mathf.Clamp(SlottedItem.LatheSegRound[seg + 1] + shaveRate * 0.65f, 0f, 1.35f);

            int roundedCount = 0;
            bool overShaved = false;
            float sum = 0f;
            for (int i = 0; i < 16; i++)
            {
                float v = SlottedItem.LatheSegRound[i];
                sum += Mathf.Min(1f, v);
                if (v >= 0.88f) roundedCount++;
                if (v >= 1.38f) overShaved = true;
            }
            _workProgress = sum / 16f;
            SlottedItem.RefreshVisuals();

            gm.Player?.AddCameraImpulse(0.0022f);
            PencilRoomAudio.Instance?.PlaySandRasp(0.60f);
            EmitColoredParticles(new Color(0.86f, 0.68f, 0.44f), 4);

            if (overShaved)
            {
                if (!SlottedItem.Quality.OverSanded)
                {
                    SlottedItem.Quality.OverSanded = true;
                    SlottedItem.Quality.Intactness = Mathf.Max(5, SlottedItem.Quality.Intactness - 2);
                    PencilRoomAudio.Instance?.PlayCrackError();
                    gm.TriggerImpactStamp("MÀI HƠI MỎNG 1 ĐOẠN!", new Color(0.95f, 0.48f, 0.25f), false);
                }
                SetWarning("Đừng giữ lì 1 đoạn quá lâu — di chuột lướt sang đoạn gỗ còn vuông!", 0.45f);
            }

            if (roundedCount >= 15)
            {
                _workProgress = 1f;
                _latheEngaged = false;
                _sanderMotorOn = false;
                for (int i = 0; i < 16; i++)
                    if (SlottedItem.LatheSegRound[i] < 1f) SlottedItem.LatheSegRound[i] = 1f;
                SlottedItem.IsLatheRounding = false;
                SlottedItem.Stage = PencilStage.Sanded;
                SlottedItem.Quality.SurfaceSmoothness = SlottedItem.Quality.OverSanded ? 10 : 15;
                SlottedItem.transform.localPosition = Vector3.zero;
                SlottedItem.RefreshVisuals();
                player?.ExitFocusMode();
                PencilRoomAudio.Instance?.PlayPaintShine();
                if (!SlottedItem.Quality.OverSanded)
                {
                    gm.Profile.Credits += 15;
                    gm.TriggerImpactStamp("TIỆN TRÒN MƯỢT HOÀN HẢO! +15 Cr", new Color(0.32f, 0.94f, 0.60f), true);
                }
                gm.NotifyToast(SlottedItem.Quality.OverSanded
                    ? "Tiện tròn xong (hơi mỏng 1 đoạn)! Bấm [E] lấy qua Trạm 5 (Sơn)."
                    : "TIỆN TRÒN BÚT CHÌ HOÀN HẢO! Bấm [E] mang qua Trạm 5 (Sơn & Dập tẩy).", new Color(0.32f, 0.92f, 0.58f));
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
                    gm.NotifyToast("Đã sơn xong! Bấm [E] lấy mang sang Bàn 6 (Gắn Tẩy, Chuốt & Soi).", new Color(0.32f, 0.92f, 0.58f));
                return;
            }
            if (SlottedItem.Stage != PencilStage.Sanded) return;

            if (player != null && (!player.IsFocusMode || player.FocusedStation != this))
            {
                if (lmbDown)
                    player.EnterFocusMode(this);
                return;
            }

            if (!SlottedItem.IsLivePainting)
            {
                SlottedItem.IsLivePainting = true;
                if (!SlottedItem.HasCustomPaintedTexture)
                    SlottedItem.ResetPaintCanvas();
                _paintLoad = SlottedItem.LivePaintCoverage01;
                SlottedItem.RefreshVisuals();
            }

            var paintCam = Camera.main;
            Vector2 mousePos = UnityEngine.InputSystem.Mouse.current != null
                ? UnityEngine.InputSystem.Mouse.current.position.ReadValue()
                : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

            // Allow clicking on-screen HUD buttons (e.g. Rotate Pencil Left/Right) without painting/dipping underneath!
            bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

            // Step A: Paint brush rests beside the front-right paint pots until player clicks it with [LMB] to pick it up!
            if (!_isHoldingPaintBrush)
            {
                if (lmbDown && !pointerOverUi)
                {
                    Vector3 brushWorld = GetPaintBrushWorldPos();
                    Vector3 brushScreen = paintCam != null
                        ? paintCam.WorldToScreenPoint(brushWorld)
                        : new Vector3(Screen.width * 0.65f, Screen.height * 0.5f, 1f);
                    float distPx = Vector2.Distance(mousePos, new Vector2(brushScreen.x, brushScreen.y));
                    float grabRadiusPx = Mathf.Max(150f, Screen.height * 0.24f);
                    if (brushScreen.z > 0f && distPx <= grabRadiusPx)
                    {
                        _isHoldingPaintBrush = true;
                        _brushCursorLocalPos = new Vector3(_paintBrushRestLocalPos.x, 0.135f, _paintBrushRestLocalPos.z);
                        PencilRoomAudio.Instance?.PlayWoodBump(0.38f);
                        PencilRoomAudio.Instance?.PlayScrollTick(1.22f);
                        gm.NotifyToast("Đã cầm cọ! Nhúng vào 1 trong 6 LON MÀU bên trái + [Chuột trái] rồi quét lên thân bút! (Xoay bút: [W / S] hoặc nút trên màn hình)", new Color(0.32f, 0.92f, 0.62f));
                    }
                    else
                    {
                        SetWarning("Hãy đưa chuột CLICK [Chuột trái] vào cây CỌ SƠN đặt bên phải bàn để cầm lên!", 1.2f);
                    }
                }
                return;
            }

            // Toggle Fine-Tip brush mode cleanly with [C] key (for #5 stripes & spiral patterns!)
            if (UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current.cKey.wasPressedThisFrame)
                ToggleFineTipBrush();

            // Rotate the pencil barrel cleanly with [W / S] (plus on-screen buttons, [Scroll], or [RMB]) — hold [W/S] while dragging to paint spirals!
            float manualRoll = 0f;
            if (player != null && Mathf.Abs(player.MoveForwardAxis) > 0.05f) manualRoll += player.MoveForwardAxis * 185f * dt;
            if (Mathf.Abs(scrollSteps) > 0.1f) manualRoll += scrollSteps * 32f;
            if (rmbHeld) manualRoll += 160f * dt;
            if (Mathf.Abs(manualRoll) > 0.01f)
            {
                _rollAngleDeg = (_rollAngleDeg + manualRoll + 360f) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
                SlottedItem.RefreshVisuals();
            }

            if (spaceDown && _paintLoad >= 0.80f)
            {
                FinalizePaintStep(gm, player);
                return;
            }

            if (pointerOverUi)
            {
                _brushDippingNow = false;
                _brushActionMode = 0;
                _hoveredPaintZoneLabel = "";
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 14f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);
                return;
            }

            // Step B: Project mouse cursor 1:1 onto the workbench painting plane (covers left-tray zones, 6 paint cans & centered pencil!)
            Vector3 slotLoc = SlotAnchor != null ? SlotAnchor.localPosition : new Vector3(0.14f, 0.068f, 0.06f);
            float prevBrushX = _brushSweepX;
            float localX = _brushCursorLocalPos.x;
            float localZ = _brushCursorLocalPos.z;
            if (paintCam != null)
            {
                Ray mRay = paintCam.ScreenPointToRay(mousePos);
                Plane workPlane = new Plane(Vector3.up, transform.TransformPoint(new Vector3(0f, slotLoc.y + 0.025f, slotLoc.z)));
                if (workPlane.Raycast(mRay, out float enterDist))
                {
                    Vector3 hitLocal = transform.InverseTransformPoint(mRay.GetPoint(enterDist));
                    localX = Mathf.Clamp(hitLocal.x, -0.42f, 0.42f);
                    localZ = Mathf.Clamp(hitLocal.z, -0.22f, 0.26f);
                }
            }

            _hoveredPaintZoneLabel = "";

            // Step B2: Check the 3 interactive LEFT-TRAY crafting zones using an exact raycast onto the tray-floor height plane (zero parallax offset!)
            if (_paintZonesReady)
            {
                float trayX = localX;
                float trayZ = localZ;
                if (paintCam != null)
                {
                    Ray tRay = paintCam.ScreenPointToRay(mousePos);
                    Plane trayPlane = new Plane(Vector3.up, transform.TransformPoint(_mixBayLocalPos));
                    if (trayPlane.Raycast(tRay, out float tEnter))
                    {
                        Vector3 tHit = transform.InverseTransformPoint(tRay.GetPoint(tEnter));
                        trayX = tHit.x;
                        trayZ = tHit.z;
                    }
                }
                float dMix = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_mixBayLocalPos.x, _mixBayLocalPos.z));
                float dRinse = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_rinseWellLocalPos.x, _rinseWellLocalPos.z));
                float dWipe = Vector2.Distance(new Vector2(trayX, trayZ), new Vector2(_wipePadLocalPos.x, _wipePadLocalPos.z));

                // 1) #2 RINSE WATER WELL (lower-left square well 1): washes brush clean; water clouds with washed color!
                if (dRinse <= 0.036f && dRinse <= dWipe && dRinse <= dMix)
                {
                    _hoveredPaintZoneLabel = "Ô NƯỚC RỬA CỌ [Giữ Chuột trái]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_rinseWellLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_rinseWellLocalPos.x, _rinseWellLocalPos.y + 0.034f, _rinseWellLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 3;
                        _brushActionLocalPos = _rinseWellLocalPos;
                        if (lmbDown)
                        {
                            PencilRoomAudio.Instance?.PlayPaintDip();
                            TriggerPaintRippleAt(_rinseWellLocalPos + Vector3.up * 0.004f, _rinseWaterColor);
                            if (_rinseWaterMat != null)
                            {
                                if (_rinseWaterMat.HasProperty("_DipTime")) _rinseWaterMat.SetFloat("_DipTime", Time.time);
                                if (_rinseWaterMat.HasProperty("_DipStrength")) _rinseWaterMat.SetFloat("_DipStrength", 1.25f);
                                if (_rinseWaterMat.HasProperty("_DipCenter")) _rinseWaterMat.SetVector("_DipCenter", new Vector4(0.5f, 0.5f, 0f, 0f));
                            }
                        }
                        if (_brushInkAmount > 0.01f)
                        {
                            // Tint rinse water murkier with the pigment being washed off & drive custom water shader swirls!
                            _rinseWaterMurkiness = Mathf.Clamp01(_rinseWaterMurkiness + dt * 0.24f);
                            _rinseWaterColor = Color.Lerp(_rinseWaterColor, new Color(_activeBrushColor.r, _activeBrushColor.g, _activeBrushColor.b, 0.84f), dt * 0.65f);
                            if (_rinseWaterMat != null)
                            {
                                if (_rinseWaterMat.HasProperty("_Murkiness")) _rinseWaterMat.SetFloat("_Murkiness", _rinseWaterMurkiness);
                                if (_rinseWaterMat.HasProperty("_DeepColor")) _rinseWaterMat.SetColor("_DeepColor", new Color(_rinseWaterColor.r, _rinseWaterColor.g, _rinseWaterColor.b, 0.86f));
                                if (_rinseWaterMat.HasProperty("_BaseColor")) _rinseWaterMat.SetColor("_BaseColor", _rinseWaterColor);
                                if (_rinseWaterMat.HasProperty("_Color")) _rinseWaterMat.SetColor("_Color", _rinseWaterColor);
                            }
                            _brushInkAmount = Mathf.MoveTowards(_brushInkAmount, 0f, dt * 3.8f);
                            if (Random.value < 0.08f)
                                EmitColoredParticles(_rinseWaterColor, 2);
                            if (_brushInkAmount <= 0.01f)
                            {
                                _brushUsingMixedColor = false;
                                gm.NotifyToast("Đã rửa sạch cọ! Giờ nhúng sang màu mới sẽ tinh khiết không bị dây màu.", new Color(0.55f, 0.90f, 0.98f));
                            }
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                    }
                    return;
                }

                // 2) #2 WIPE SPONGE PAD (lower-left square well 2): blots excess paint off overloaded brush (>100%) to prevent drips!
                if (dWipe <= 0.036f && dWipe <= dMix)
                {
                    _hoveredPaintZoneLabel = _brushInkAmount > 1.03f
                        ? "Ô GIẺ GẠT SƠN THỪA [Click gạt bớt!]"
                        : "Ô GIẺ GẠT SƠN THỪA [Chuột trái]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_wipePadLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_wipePadLocalPos.x, _wipePadLocalPos.y + 0.034f, _wipePadLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 4;
                        _brushActionLocalPos = _wipePadLocalPos;
                        if (lmbDown)
                        {
                            PencilRoomAudio.Instance?.PlayWoodBump(0.24f);
                            if (_brushInkAmount > 0.05f)
                            {
                                SmearColorOnWipePad(_activeBrushColor);
                                bool wasOverloaded = _brushInkAmount > 1.03f;
                                _brushInkAmount = wasOverloaded ? 0.95f : Mathf.Max(0.25f, _brushInkAmount - 0.20f);
                                if (wasOverloaded)
                                    gm.NotifyToast("Đã gạt bớt sơn thừa! Lượng sơn trên cọ vừa chuẩn mịn — tô lên bút sẽ không chảy giọt!", new Color(0.32f, 0.94f, 0.62f));
                            }
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                    }
                    return;
                }

                // 3) #1 COLOR MIXING BAY (rotation-invariant distance check so Image-2 rotated tray hits 100% accurately!)
                if (dMix <= 0.056f)
                {
                    _hoveredPaintZoneLabel = _hasMixedPaint
                        ? (_isMixMuddy
                            ? "MÀU BỊ XỈN BÙN! (Bấm [RỬA KHAY PHA] ở dưới)"
                            : (_brushInkAmount > 0.08f && !_brushUsingMixedColor
                                ? "Ô PHA MÀU [Giữ càng lâu càng đậm màu mới!]"
                                : "Ô PHA MÀU [Click lấy màu đã pha]"))
                        : "Ô PHA MÀU TRỐNG [Đưa cọ có sơn vào đổ màu 1]";
                    _hoveredPaintZoneWorldPos = transform.TransformPoint(_mixBayLocalPos + Vector3.up * 0.022f);
                    _brushCursorLocalPos = new Vector3(_mixBayLocalPos.x, _mixBayLocalPos.y + 0.036f, _mixBayLocalPos.z);
                    _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                    _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                    if (lmbHeld)
                    {
                        _brushDippingNow = true;
                        _brushActionMode = 2;
                        _brushActionLocalPos = _mixBayLocalPos;

                        // Start a continuous hold-to-mix session on click when bringing a fresh color from a can!
                        if (lmbDown && _brushInkAmount > 0.08f && !_brushUsingMixedColor)
                        {
                            if (!_hasMixedPaint)
                            {
                                _hasMixedPaint = true;
                                _mixedColorCount = 1;
                                _isMixMuddy = false;
                                _mixedPaintColor = _activeBrushColor;
                                _mixedPrevColor = _activeBrushColor;
                                _mixSessionActive = false;
                                RefreshMixPuddleVisual();
                                PencilRoomAudio.Instance?.PlayPaintDip();
                                TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixedPaintColor);
                                gm.NotifyToast("Đã đổ màu 1 vào Ô PHA MÀU! Rửa cọ -> lấy màu 2 rồi GIỮ chuột khuấy (càng lâu càng đậm màu mới)!", _mixedPaintColor);
                            }
                            else
                            {
                                float diff = Mathf.Abs(_mixedPaintColor.r - _activeBrushColor.r)
                                           + Mathf.Abs(_mixedPaintColor.g - _activeBrushColor.g)
                                           + Mathf.Abs(_mixedPaintColor.b - _activeBrushColor.b);
                                if (diff > 0.12f)
                                {
                                    _mixSessionActive = true;
                                    _mixBaseColor = _mixedPaintColor;
                                    _mixIncomingColor = _activeBrushColor;
                                    _mixedPrevColor = _mixedPaintColor;
                                    _mixHoldRatio = 0.16f;
                                    _mixedColorCount++;

                                    PencilRoomAudio.Instance?.PlayPaintDip();
                                    TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixIncomingColor);
                                    EmitColoredParticles(_mixIncomingColor, 5);

                                    // Mixing 4+ colors into the same puddle degrades into muddy brown-gray just like real paint!
                                    if (_mixedColorCount >= 4)
                                    {
                                        _isMixMuddy = true;
                                        Color mudCol = new Color(0.31f, 0.27f, 0.22f);
                                        _mixedPaintColor = Color.Lerp(_mixBaseColor, mudCol, 0.68f);
                                        PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                                        gm.NotifyToast("PHA QUÁ 4 MÀU — SƠN BỊ XỈN BÙN! Bấm [RỬA KHAY PHA] ở phía dưới để pha lại màu tươi!", mudCol);
                                    }
                                    else
                                    {
                                        _mixedPaintColor = Color.Lerp(_mixBaseColor, _mixIncomingColor, _mixHoldRatio);
                                        gm.NotifyToast($"Đang khuấy pha màu ({Mathf.RoundToInt(_mixHoldRatio * 100)}% màu mới) — Giữ chuột khuấy thêm để đậm màu mới hơn!", _mixedPaintColor);
                                    }
                                    RefreshMixPuddleVisual();
                                }
                            }
                        }
                        else if (_mixSessionActive)
                        {
                            // Continuous stirring while holding [LMB]: smoothly deepens ratio of incoming color up to 88%!
                            _mixSwirlPhase += dt * 8.5f;
                            _mixHoldRatio = Mathf.MoveTowards(_mixHoldRatio, 0.88f, dt * 0.42f);
                            if (_isMixMuddy)
                            {
                                Color mudCol = new Color(0.28f, 0.24f, 0.20f);
                                _mixedPaintColor = Color.Lerp(_mixedPaintColor, mudCol, dt * 1.4f);
                            }
                            else
                            {
                                _mixedPaintColor = Color.Lerp(_mixBaseColor, _mixIncomingColor, _mixHoldRatio);
                            }
                            RefreshMixPuddleVisual();
                        }
                        else if (_hasMixedPaint)
                        {
                            // Reload already-mixed paint from the bay onto a clean/dry brush!
                            _mixSwirlPhase += dt * 5f;
                            if (lmbDown)
                            {
                                PencilRoomAudio.Instance?.PlayPaintDip();
                                TriggerPaintRippleAt(_mixBayLocalPos + Vector3.up * 0.004f, _mixedPaintColor);
                                RefreshMixPuddleVisual();
                            }
                        }

                        if (_hasMixedPaint)
                        {
                            _activeBrushColor = _mixedPaintColor;
                            _brushUsingMixedColor = _mixedColorCount >= 2 && !_isMixMuddy;
                            _brushInkAmount = 0.96f;
                        }
                    }
                    else
                    {
                        _brushDippingNow = false;
                        _brushActionMode = 0;
                        _mixSessionActive = false;
                    }
                    return;
                }
            }

            // Check if mouse/brush is hovering over any of the 6 Paint Cans (pinpoint radius so all 6 cans pick cleanly!)
            int hoveredPot = -1;
            float bestPotScore = float.MaxValue;
            float potScreenRadius = Mathf.Max(34f, Screen.height * 0.046f);
            for (int i = 0; i < _paintPotLocalPos.Length; i++)
            {
                Vector3 potLoc = _paintPotLocalPos[i];
                float dxz = Vector2.Distance(new Vector2(localX, localZ), new Vector2(potLoc.x, potLoc.z));
                float dScr = float.MaxValue;
                if (paintCam != null)
                {
                    Vector3 psp = paintCam.WorldToScreenPoint(transform.TransformPoint(potLoc));
                    if (psp.z > 0.05f) dScr = Vector2.Distance(mousePos, new Vector2(psp.x, psp.y));
                }
                if (dxz <= 0.028f || dScr <= potScreenRadius)
                {
                    float score = Mathf.Min(dxz / 0.028f, dScr / potScreenRadius);
                    if (score < bestPotScore)
                    {
                        bestPotScore = score;
                        hoveredPot = i;
                    }
                }
            }

            // Step C: Dipping into one of the 6 paint cans!
            if (hoveredPot >= 0)
            {
                Vector3 potTop = _paintPotLocalPos[hoveredPot];
                _hoveredPaintZoneLabel = $"LON MÀU {PencilItem.GetColorName(PaintPotOrder[hoveredPot]).ToUpper()} [Chuột trái]";
                _hoveredPaintZoneWorldPos = transform.TransformPoint(potTop + Vector3.up * 0.025f);
                _brushCursorLocalPos = new Vector3(potTop.x, potTop.y + 0.036f, potTop.z);
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 16f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);

                if (lmbHeld)
                {
                    if (gm.Profile.PaintStock <= 0) gm.Profile.PaintStock = 99;
                    PencilColor chosen = PaintPotOrder[hoveredPot];
                    Color pureCanCol = PencilItem.GetUnityColor(chosen);
                    bool switchedColor = _selectedPaint != chosen;
                    _selectedPaint = chosen;
                    _brushDippingNow = true;
                    _brushActionMode = 1;
                    _brushDipPotIdx = hoveredPot;

                    if (lmbDown || switchedColor)
                    {
                        // #2 Dirty Brush Contamination: if switching to a DIFFERENT color while brush still carries old paint (>16%), muddy the color slightly!
                        float colorDiff = Mathf.Abs(pureCanCol.r - _activeBrushColor.r)
                                        + Mathf.Abs(pureCanCol.g - _activeBrushColor.g)
                                        + Mathf.Abs(pureCanCol.b - _activeBrushColor.b);
                        bool contaminated = _brushInkAmount > 0.16f && colorDiff > 0.30f;
                        _activeBrushColor = contaminated ? Color.Lerp(pureCanCol, _activeBrushColor, 0.32f) : pureCanCol;
                        _brushUsingMixedColor = false;

                        // Dipping loads rich paint (>1.08 = slightly overloaded so player can wipe excess on Wipe Pad for spotless strokes!)
                        _brushInkAmount = Mathf.Max(_brushInkAmount, 1.12f);
                        PencilRoomAudio.Instance?.PlayPaintDip();
                        TriggerPaintPotRipple(hoveredPot, _activeBrushColor);
                        EmitColoredParticles(_activeBrushColor, 6);

                        if (contaminated)
                            gm.NotifyToast($"Cọ còn dính màu cũ nên bị DÂY MÀU! Nhúng Ô NƯỚC RỬA (dưới-trái) trước khi đổi lon màu!", _activeBrushColor);
                        else
                            gm.NotifyToast($"Đã nhúng màu {PencilItem.GetColorName(chosen)} (đẫm sơn)! Gạt nhẹ vào Ô GIẺ (dưới-trái) cho khỏi chảy giọt, hoặc tô ngay!", _activeBrushColor);
                    }
                    else
                    {
                        _brushInkAmount = Mathf.MoveTowards(_brushInkAmount, 1.22f, dt * 1.4f);
                    }
                }
                else
                {
                    _brushDippingNow = false;
                    _brushActionMode = 0;
                }
                return;
            }

            _brushDippingNow = false;
            _brushActionMode = 0;
            bool nearLeftPots = localX < slotLoc.x - 0.17f;
            float idleHoverY = nearLeftPots ? (slotLoc.y + 0.068f) : (slotLoc.y + 0.048f);
            bool overPencil = Mathf.Abs(localX - slotLoc.x) <= 0.165f && Mathf.Abs(localZ - slotLoc.z) <= 0.072f;
            _brushSweepX = Mathf.Clamp(localX - slotLoc.x, -0.138f, 0.138f);
            float brushTravel = Mathf.Abs(_brushSweepX - prevBrushX);

            if (!lmbHeld || !overPencil)
            {
                _brushCursorLocalPos = new Vector3(localX, idleHoverY, localZ);
                _brushPress01 = Mathf.MoveTowards(_brushPress01, 0f, dt * 14f);
                _brushVelX = Mathf.Lerp(_brushVelX, 0f, dt * 12f);
                return;
            }

            // Step D: Actively stroking the pencil barrel with the held brush!
            _brushCursorLocalPos = new Vector3(slotLoc.x + _brushSweepX, slotLoc.y + 0.021f, Mathf.Lerp(localZ, slotLoc.z, 0.72f));
            _brushPress01 = Mathf.MoveTowards(_brushPress01, 1f, dt * 18f);
            _brushVelX = Mathf.Lerp(_brushVelX, (_brushSweepX - prevBrushX) / Mathf.Max(0.005f, dt), dt * 18f);

            if (_brushInkAmount <= 0.01f)
            {
                _brushDryWarnCooldown -= dt;
                if (_brushDryWarnCooldown <= 0f)
                {
                    _brushDryWarnCooldown = 0.85f;
                    PencilRoomAudio.Instance?.PlayWoodBump(0.18f);
                    SetWarning("Cọ đang KHÔ SƠN! Đưa cọ sang 1 trong 6 LON MÀU (hoặc Ô PHA MÀU) bên trái rồi bấm [Chuột trái]!", 1.4f);
                }
                return;
            }

            float u01 = Mathf.InverseLerp(-0.138f, 0.138f, _brushSweepX);

            // #2 Overload Drip: if brush is overloaded (>103%) and player didn't blot it on the Wipe Pad first, drop a paint drip run!
            if (_paintDripCooldown > 0f) _paintDripCooldown -= dt;
            if (_brushInkAmount > 1.03f && _paintDripCooldown <= 0f)
            {
                _paintDripCooldown = 0.55f;
                _paintDripCount++;
                SlottedItem.PaintDripBlobAt(u01, _rollAngleDeg, _activeBrushColor);
                _brushInkAmount = 0.94f; // Excess glob fell off onto the wood; remaining paint strokes smoothly!
                PencilRoomAudio.Instance?.PlayPaintDrip();
                EmitColoredParticles(_activeBrushColor, 5);
                SetWarning("Cọ quá đẫm làm CHẢY GIỌT SƠN! Lần sau gạt nhẹ vào Ô GIẺ (dưới-trái) trước khi tô!", 1.6f);
            }

            // #5 Spiral Pattern detection: stroking horizontally WHILE spinning the pencil with [W/S] draws crisp helix stripes!
            if (Mathf.Abs(manualRoll) > 0.05f && brushTravel > 0.0002f)
                _paintedSpiralTravel += brushTravel;
            if (_brushUsingMixedColor)
                _usedCustomMixedPaint = true;

            SlottedItem.PaintBrushAt(u01, _rollAngleDeg, _activeBrushColor, Mathf.Clamp01(_brushInkAmount), _brushSizeMode);
            float drainMult = _brushSizeMode == 2 ? 0.50f : (_brushSizeMode == 1 ? 0.85f : 1.38f);
            _brushInkAmount = Mathf.Max(0f, _brushInkAmount - (brushTravel * drainMult + dt * 0.042f));

            _paintLoad = SlottedItem.LivePaintCoverage01;
            _workProgress = _paintLoad;

            if (brushTravel > 0.0005f && _brushInkAmount > 0.18f)
                EmitColoredParticles(_activeBrushColor, 2);

            SlottedItem.Color = SlottedItem.GetDominantPaintedColor(_selectedPaint);
            SlottedItem.LivePaintFill = _paintLoad;
            SlottedItem.RefreshVisuals();

            if (_paintLoad >= 0.92f || (spaceDown && _paintLoad >= 0.80f))
                FinalizePaintStep(gm, player);
        }

        private void FinalizePaintStep(PencilRoomGameManager gm, PlayerController player)
        {
            if (gm.Profile.PaintStock <= 0) gm.Profile.PaintStock = 99;
            gm.Profile.PaintStock--;
            _isHoldingPaintBrush = false;
            _brushDippingNow = false;
            _brushActionMode = 0;
            _brushPress01 = 0f;
            _hoveredPaintZoneLabel = "";
            SlottedItem.IsLivePainting = false;
            player?.ExitFocusMode();

            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                AnimatedLeverOrHead.localPosition = _paintBrushRestLocalPos;
                AnimatedLeverOrHead.localRotation = _paintBrushRestLocalRot;
            }

            PencilColor dominantCol = SlottedItem.GetDominantPaintedColor(_selectedPaint);
            int distinctColors = SlottedItem.GetDistinctPaintedColorCount();
            bool isSpiral = _paintedSpiralTravel >= 0.12f;
            bool isCustomMix = _usedCustomMixedPaint;
            bool drippedALot = _paintDripCount >= 3;

            _selectedPaint = dominantCol;
            SlottedItem.Color = dominantCol;
            SlottedItem.Stage = PencilStage.Painted;
            SlottedItem.LivePaintFill = 1f;
            SlottedItem.Quality.PaintSmudged = drippedALot;
            SlottedItem.Quality.PaintCoverage = drippedALot ? 12 : 15;
            PencilRoomAudio.Instance?.PlayPaintShine();

            if (isSpiral)
            {
                gm.Profile.Credits += 30;
                gm.TriggerImpactStamp("HỌA TIẾT XOẮN ỐC TUYỆT ĐẸP! +30 Cr", new Color(0.98f, 0.82f, 0.28f), true);
                gm.NotifyToast($"Bút họa tiết xoắn ốc cực nghệ (+30 Cr)! Đã lưu nguyên nét vẽ — bấm [E] sang Bàn 6.", new Color(0.98f, 0.82f, 0.28f));
            }
            else if (isCustomMix)
            {
                gm.Profile.Credits += 25;
                gm.TriggerImpactStamp("MÀU PHA ĐỘC BẢN! +25 Cr", _mixedPaintColor, true);
                gm.NotifyToast($"Bút sơn màu pha độc bản (+25 Cr)! Đã lưu nguyên màu tự pha — bấm [E] sang Bàn 6.", new Color(0.38f, 0.94f, 0.72f));
            }
            else if (distinctColors >= 2)
            {
                gm.Profile.Credits += 20;
                gm.TriggerImpactStamp("PHỐI MÀU NGHỆ THUẬT! +20 Cr", new Color(0.42f, 0.92f, 0.96f), true);
                gm.NotifyToast($"Bút phối {distinctColors} màu cực đẹp (+20 Cr)! Bấm [E] mang sang Bàn 6.", new Color(0.42f, 0.92f, 0.96f));
            }
            else if (drippedALot)
            {
                gm.TriggerImpactStamp("SƠN HƠI LEM GIỌT!", new Color(0.95f, 0.58f, 0.24f), false, true);
                gm.NotifyToast("Sơn xong (hơi lem giọt vì quên gạt sơn thừa ở Ô Giẻ)! Bấm [E] sang Bàn 6.", new Color(0.95f, 0.65f, 0.26f));
            }
            else
            {
                gm.TriggerImpactStamp("SƠN BÓNG MỊN!", new Color(0.32f, 0.95f, 0.62f), true);
                gm.NotifyToast($"Đã lưu màu sơn thân bút (chủ đạo: {PencilItem.GetColorName(dominantCol)})! Bấm [E] mang sang Bàn 6.", new Color(0.32f, 0.95f, 0.62f));
            }

            SlottedItem.RefreshVisuals();
            if (gm.Profile.Day == 4)
                gm.TriggerDay4ArtistReflex();
            else if (gm.Profile.Day >= 3 || _selectedPaint == PencilColor.Red)
                gm.TriggerMemoryReaction(_selectedPaint, false);
        }

        private void CaptureSharpenerBaseline(PencilItem item)
        {
            if (item == null || _sharpenerBaseCaptured) return;
            _sharpenerBaseIntactness = Mathf.Clamp(item.Quality.Intactness, 5, 10);
            _sharpenerBaseLength = Mathf.Clamp(item.Quality.LengthAccuracy, 5, 10);
            _sharpenerBaseSmoothness = Mathf.Clamp(item.Quality.SurfaceSmoothness, 6, 15);
            _sharpenerBaseCaptured = true;
        }

        public void EvaluateSharpeningQuality(PencilItem item)
        {
            if (item == null) return;
            CaptureSharpenerBaseline(item);

            // 1. Physical length accuracy (full 18cm = 10/10; grinding down to stub or wasting wood after repeated snaps penalizes!)
            float loss = item.SharpenedLengthLoss;
            int lenScore;
            if (loss <= 0.145f) lenScore = 10;
            else if (loss <= 0.21f) lenScore = 9;
            else if (loss <= 0.28f) lenScore = 8;
            else if (loss <= 0.36f) lenScore = 6;
            else if (loss <= 0.45f) lenScore = 4;
            else lenScore = 2;
            item.Quality.LengthAccuracy = Mathf.Min(_sharpenerBaseLength, lenScore);

            // 2. Tip sharpness & intactness (strict sweet spot >= 0.92 unbroken & concentric for full marks!)
            bool snapped = item.LeadTipSnapped;
            float sharp = item.TipSharpness;
            int intactCap;
            if (snapped)
            {
                item.Quality.TipBluntOrSnapped = true;
                intactCap = 4;
            }
            else if (sharp < 0.65f)
            {
                item.Quality.TipBluntOrSnapped = true;
                intactCap = 5;
            }
            else if (sharp < 0.80f)
            {
                item.Quality.TipBluntOrSnapped = false;
                intactCap = 7;
            }
            else if (sharp < 0.92f)
            {
                item.Quality.TipBluntOrSnapped = false;
                intactCap = 8;
            }
            else
            {
                item.Quality.TipBluntOrSnapped = false;
                intactCap = Mathf.Max(6, 10 - item.TipSnapCount);
            }
            item.Quality.Intactness = Mathf.Min(_sharpenerBaseIntactness, intactCap);

            // 3. Concentricity of shaved collar (jerky/overspeed cranking leaves an uneven chipped cone!)
            if (item.TipSymmetry < 0.78f && sharp >= 0.20f)
            {
                item.Quality.TipUneven = true;
                item.Quality.SurfaceSmoothness = Mathf.Max(5, _sharpenerBaseSmoothness - 2);
            }
            else
            {
                item.Quality.TipUneven = false;
                item.Quality.SurfaceSmoothness = _sharpenerBaseSmoothness;
            }
        }

        public void RequestSharpenerToggleInsert(PencilRoomGameManager gm)
        {
            if (!IsSharpenerPhase || SlottedItem == null) return;
            CaptureSharpenerBaseline(SlottedItem);
            if (!_sharpenerInserted)
            {
                if (SlottedItem.IsSharpenedToStub)
                {
                    PencilRoomAudio.Instance?.PlayPressClank();
                    SetWarning("Bút đã gọt cụt sát vòng đồng (7.6cm) — bấm Xong để nghiệm thu!", 1.8f);
                    return;
                }
                _sharpenerInserted = true;
                _sharpenerDragActive = false;
                _sharpenerTipStress = 0f;
                _sharpenerFeelCue = SlottedItem.TipSharpness < 0.70f ? "Đưa vào lưỡi cắt — giữ chuột xoay tay quay..." : "Đầu đã mảnh — quay thật nhẹ & đều tay!";
                PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                gm?.Player?.AddCameraImpulse(0.005f);
            }
            else
            {
                _sharpenerInserted = false;
                _sharpenerDragActive = false;
                _sharpenerVibeTimer = 0f;
                _sharpenerTipStress = 0f;
                _sharpenerRpmDeg = 0f;
                EvaluateSharpeningQuality(SlottedItem);
                PencilRoomAudio.Instance?.PlayWoodBump(0.38f);
            }
        }

        public void RequestSharpenerAdjustPressure(float delta)
        {
            if (!IsSharpenerPhase) return;
            _pressure = Mathf.Clamp(_pressure + delta, 0.20f, 1.00f);
            PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _pressure * 0.45f);
        }

        public void RequestSharpenerSpinInspect(float deltaDeg)
        {
            if (!IsSharpenerPhase || _sharpenerInserted) return;
            _sharpenerInspectRoll = (_sharpenerInspectRoll + deltaDeg) % 360f;
        }

        public void RequestFinishSharpening(PencilRoomGameManager gm, PlayerController player)
        {
            if (!IsSharpenerPhase) return;
            OnSharpenerFocusExited(gm);
            player?.ExitFocusMode();
            PencilRoomAudio.Instance?.PlayConfirmSpace();
        }

        public void OnSharpenerFocusExited(PencilRoomGameManager gm)
        {
            if (Kind != StationKind.InspectionTray) return;
            _sharpenerInserted = false;
            _sharpenerDragActive = false;
            _sharpenerVibeTimer = 0f;
            _sharpenerTipStress = 0f;
            _sharpenerRpmDeg = 0f;
            _sharpenerFeelCue = "";
            if (SlottedItem != null && CanUseSharpener)
            {
                SlottedItem.VisualRollAngleDeg = 0f;
                EvaluateSharpeningQuality(SlottedItem);
                SlottedItem.RefreshVisuals();
                gm?.InspectPencilItem(SlottedItem);
            }
        }

        private void StepInspectionSharpener(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, bool rmbHeld, bool rmbDown, bool spaceDown, float dt)
        {
            if (SlottedItem == null || SlottedItem.PartKind != RawPartKind.PencilWorkpiece) return;
            if (SlottedItem.Stage == PencilStage.Painted)
            {
                if (lmbDown)
                    gm.NotifyToast("Gắn [Bộ Tẩy & Vòng Đồng] bằng [E] trước khi chuốt nhọn!", new Color(0.96f, 0.78f, 0.28f));
                return;
            }
            if (!CanUseSharpener) return;
            if (player == null || !player.IsFocusMode || player.FocusedStation != this)
            {
                if (lmbDown)
                    player?.EnterFocusMode(this);
                return;
            }

            CaptureSharpenerBaseline(SlottedItem);

            // [Space] finishes sharpening & triggers quality inspection immediately!
            if (spaceDown)
            {
                RequestFinishSharpening(gm, player);
                return;
            }

            // Prevent clicks on the docked Station 6 HUD buttons from also triggering world-space insert or cranking!
            bool pointerOverUi = UnityEngine.EventSystems.EventSystem.current != null
                && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
            if (pointerOverUi)
            {
                lmbDown = false;
                rmbDown = false;
                if (!_sharpenerDragActive) lmbHeld = false;
            }

            // Step 1: Pencil pulled out in front of the sharpener — inspect 3D tip, spin with [RMB], or click [LMB] to insert!
            if (!_sharpenerInserted)
            {
                _sharpenerTipStress = Mathf.MoveTowards(_sharpenerTipStress, 0f, dt * 1.4f);
                _sharpenerRpmDeg = Mathf.MoveTowards(_sharpenerRpmDeg, 0f, dt * 360f);
                if (rmbHeld)
                    _sharpenerInspectRoll = (_sharpenerInspectRoll + md.x * 1.15f) % 360f;

                if (lmbDown)
                {
                    if (SlottedItem.IsSharpenedToStub)
                    {
                        PencilRoomAudio.Instance?.PlayPressClank();
                        SetWarning("Bút đã gọt cụt sát vòng đồng (7.6cm) — bấm [Space] hoặc nút XONG để nghiệm thu.", 1.8f);
                        return;
                    }
                    _sharpenerInserted = true;
                    _sharpenerDragActive = false;
                    _sharpenerTipStress = 0f;
                    _sharpenerFeelCue = SlottedItem.TipSharpness < 0.70f ? "Đưa vào lưỡi cắt..." : "Đầu đã khá mảnh — quay thật nhẹ & đều tay!";
                    PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
                    gm.Player?.AddCameraImpulse(0.005f);
                }
                return;
            }

            // Pure-mouse pull-out: click directly on the pencil barrel sticking out on the left OR right-click anywhere!
            bool clickedLeftPencil = false;
            if (lmbDown && Camera.main != null && UnityEngine.InputSystem.Mouse.current != null)
            {
                Vector2 mPos = UnityEngine.InputSystem.Mouse.current.position.ReadValue();
                Vector3 holeSp = Camera.main.WorldToScreenPoint(GetSharpenerHoleWorldPos());
                if (holeSp.z > 0.05f && mPos.x < holeSp.x - 24f && Mathf.Abs(mPos.y - holeSp.y) < 95f)
                    clickedLeftPencil = true;
            }
            if (clickedLeftPencil || rmbDown)
            {
                _sharpenerInserted = false;
                _sharpenerDragActive = false;
                _sharpenerVibeTimer = 0f;
                _sharpenerTipStress = 0f;
                _sharpenerRpmDeg = 0f;
                EvaluateSharpeningQuality(SlottedItem);
                PencilRoomAudio.Instance?.PlayWoodBump(0.38f);
                return;
            }

            // Wait briefly for the pencil insert glide animation to seat into the blades
            if (_sharpenerInsertT < 0.75f) return;

            if (Mathf.Abs(scrollSteps) > 0.1f)
            {
                _pressure = Mathf.Clamp(_pressure + scrollSteps * 0.06f, 0.20f, 1.00f);
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f + _pressure * 0.45f);
            }

            // Step 2: Pure-mouse circular cranking around the 3D CrankHandle (no A/D keyboard crank!)
            float rawCrankDelta = 0f;
            if (lmbHeld)
            {
                Camera cam = Camera.main;
                var mouse = UnityEngine.InputSystem.Mouse.current;
                if (cam != null && mouse != null)
                {
                    Vector2 mPos = mouse.position.ReadValue();
                    Vector3 csp = cam.WorldToScreenPoint(GetSharpenerCrankWorldPos());
                    Vector2 dir = mPos - new Vector2(csp.x, csp.y);
                    float curAngle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
                    if (!_sharpenerDragActive || lmbDown)
                    {
                        _sharpenerDragActive = true;
                        _sharpenerPrevMouseAngle = curAngle;
                    }
                    else
                    {
                        float dAng = Mathf.DeltaAngle(_sharpenerPrevMouseAngle, curAngle);
                        _sharpenerPrevMouseAngle = curAngle;
                        if (dir.magnitude > 16f && Mathf.Abs(dAng) > 0.20f)
                            rawCrankDelta = Mathf.Clamp(Mathf.Abs(dAng) * 1.35f, 0f, 620f * dt);
                        else if (md.magnitude > 0.4f)
                            rawCrankDelta = Mathf.Clamp(md.magnitude * 2.1f, 0f, 520f * dt);
                    }
                }
                else if (md.magnitude > 0.35f)
                {
                    rawCrankDelta = Mathf.Clamp(md.magnitude * 2.5f, 4f, 45f);
                }
            }
            else
            {
                _sharpenerDragActive = false;
            }

            if (rawCrankDelta < 0.25f)
            {
                _sharpenerRpmDeg = Mathf.MoveTowards(_sharpenerRpmDeg, 0f, dt * 420f);
                _sharpenerTipStress = Mathf.MoveTowards(_sharpenerTipStress, 0f, dt * 0.45f);
                return;
            }

            // Hit metal ferrule stub limit!
            if (SlottedItem.IsSharpenedToStub)
            {
                _sharpenerVibeTimer = 0.08f;
                PencilRoomAudio.Instance?.PlayPressClank();
                SetWarning("CẠCH! Đã gọt sát vòng đồng (7.6cm) — bấm [Space/RMB] rút bút ra!", 1.5f);
                return;
            }

            // Realistic mechanical blade bite: blunt wood resists heavier; razor-sharp point glides smoother & lighter!
            float biteFactor = Mathf.Lerp(1.0f, 0.26f, Mathf.SmoothStep(0f, 1f, SlottedItem.TipSharpness));
            float resistScale = Mathf.Lerp(0.76f, 1.08f, 1f - biteFactor);
            float crankDelta = rawCrankDelta * resistScale;
            float instantRpm = crankDelta / Mathf.Max(0.004f, dt);
            _sharpenerRpmDeg = Mathf.Lerp(_sharpenerRpmDeg, instantRpm, Mathf.Clamp01(dt * 10f));

            // Crank rotation, cutter vibration, real cedar wood shavings & graphite dust around ShavingsTray!
            _crankAngleDeg = (_crankAngleDeg + crankDelta) % 360f;
            _sharpenerVibeTimer = 0.14f;
            if (DustParticles != null)
            {
                Transform sharpRoot = GetSharpenerRoot();
                if (sharpRoot != null)
                    DustParticles.transform.position = sharpRoot.TransformPoint(new Vector3(0.12f, -0.22f, 0.05f));
            }
            // Wood curls while biting wood; transitions to fine graphite dust as the point finishes!
            if (Random.value < Mathf.Lerp(0.82f, 0.28f, SlottedItem.TipSharpness))
                EmitColoredParticles(new Color(0.88f, 0.67f, 0.40f), SlottedItem.TipSharpness < 0.72f ? 2 : 1);
            if (SlottedItem.TipSharpness > 0.62f && Random.value < Mathf.Lerp(0.18f, 0.62f, SlottedItem.TipSharpness))
                EmitColoredParticles(new Color(0.16f, 0.17f, 0.19f), 1);

            // Realistic shaving acoustics: heavier woody crunch when blunt -> crisp whisper as tip nears razor-sharp!
            float audioIntensity = Mathf.Clamp01(_pressure * Mathf.Lerp(1.05f, 0.58f, SlottedItem.TipSharpness));
            float audioGritty = Mathf.Lerp(0.36f, 0.06f, SlottedItem.TipSharpness);
            PencilRoomAudio.Instance?.PlayKnifeCarve(audioIntensity, audioGritty, _sharpenerTipStress * 0.45f);

            // Real physical wood consumption: EVERY turn shortens the pencil! Over-sharpening eats wood faster!
            float overEatMult = SlottedItem.TipSharpness >= 0.94f ? 1.35f : 1.0f;
            float woodEat = (crankDelta / 360f) * Mathf.Lerp(0.020f, 0.048f, _pressure) * overEatMult;
            SlottedItem.SharpenedLengthLoss = Mathf.Clamp(SlottedItem.SharpenedLengthLoss + woodEat, 0f, 0.58f);

            // Real skill physics: thin graphite point is fragile! Overspeed, excess feed force, or over-grinding snaps the tip!
            float fragility = Mathf.Lerp(0.22f, 1.75f, Mathf.SmoothStep(0.30f, 1.0f, SlottedItem.TipSharpness));
            float forceExcess = Mathf.Max(0f, _pressure - 0.70f) * 3.8f;
            float speedExcess = Mathf.Max(0f, (_sharpenerRpmDeg - 295f) / 145f);
            float overGrindStress = SlottedItem.TipSharpness >= 0.97f ? (0.42f + Mathf.Max(0f, _pressure - 0.52f) * 1.6f) : 0f;

            if (forceExcess > 0.01f || speedExcess > 0.01f || overGrindStress > 0.01f)
            {
                _sharpenerTipStress = Mathf.Clamp01(_sharpenerTipStress + (forceExcess + speedExcess * 1.15f + overGrindStress) * fragility * dt);
                // Erratic overspeed / jammed feed force chips & tilts the shaved wood collar!
                if (speedExcess > 0.15f || forceExcess > 0.25f)
                    SlottedItem.TipSymmetry = Mathf.Clamp01(SlottedItem.TipSymmetry - (speedExcess * 0.14f + forceExcess * 0.08f) * dt);
            }
            else
            {
                // Steady smooth rhythm at gentle pressure relieves blade stress and polishes cone symmetry!
                _sharpenerTipStress = Mathf.MoveTowards(_sharpenerTipStress, 0f, dt * 0.65f);
                if (_pressure >= 0.36f && _pressure <= 0.68f && _sharpenerRpmDeg >= 85f && _sharpenerRpmDeg <= 275f)
                    SlottedItem.TipSymmetry = Mathf.MoveTowards(SlottedItem.TipSymmetry, 1.0f, dt * 0.16f);
            }

            // Instant hard snap if force > 88% on a forming point OR cumulative stress hits 100%!
            if (_sharpenerTipStress >= 1.0f || (_pressure > 0.88f && SlottedItem.TipSharpness > 0.35f))
            {
                SlottedItem.LeadTipSnapped = true;
                SlottedItem.TipSnapCount++;
                SlottedItem.TipSharpness = Mathf.Min(SlottedItem.TipSharpness, 0.24f);
                SlottedItem.TipSymmetry = Mathf.Max(0.45f, SlottedItem.TipSymmetry - 0.18f);
                _sharpenerTipStress = 0f;
                EvaluateSharpeningQuality(SlottedItem);
                SlottedItem.RefreshVisuals();
                EmitColoredParticles(new Color(0.14f, 0.14f, 0.16f), 6);
                PencilRoomAudio.Instance?.PlayGraphiteSnap();
                gm.Player?.AddCameraImpulse(0.018f);
                gm.TriggerImpactStamp("RẮC! GÃY NGÒI CHÌ!", new Color(0.95f, 0.30f, 0.22f), false, true);
                SetWarning("GÃY MŨI CHÌ! Giảm lực [Scroll↓] & quay đều tay hơn — tiếp tục quay để gọt lại mũi mới!", 2.2f);
                _sharpenerFeelCue = "RẮC! Gãy ngòi bên trong — cần gọt lại!";
                return;
            }

            // Advance tip sharpness (~3.8 smooth turns from flat -> needle-sharp, NEVER auto-ejects!)
            float eff = _pressure < 0.32f ? 0.45f : (_pressure > 0.72f ? 1.12f : 1.0f);
            SlottedItem.TipSharpness = Mathf.Clamp01(SlottedItem.TipSharpness + (crankDelta / 1380f) * eff);

            // Once you shave past the snapped stump cleanly, a fresh unbroken graphite point emerges!
            if (SlottedItem.LeadTipSnapped && SlottedItem.TipSharpness >= 0.48f)
            {
                SlottedItem.LeadTipSnapped = false;
                _sharpenerFeelCue = "Ngòi mới đang lộ ra";
            }
            else if (_sharpenerTipStress >= 0.55f)
            {
                _sharpenerFeelCue = "Rung mạnh — giảm lực / quay chậm!";
            }
            else if (SlottedItem.TipSharpness < 0.40f)
            {
                _sharpenerFeelCue = "Lưỡi đang ăn gỗ dày...";
            }
            else if (SlottedItem.TipSharpness < 0.78f)
            {
                _sharpenerFeelCue = "Đang bào chóp gỗ...";
            }
            else if (SlottedItem.TipSharpness < 0.93f)
            {
                _sharpenerFeelCue = "Tay quay nhẹ dần — sắp nhọn";
            }
            else
            {
                _sharpenerFeelCue = "Lưỡi quay trơn êm — chuột phải rút ra soi";
            }

            EvaluateSharpeningQuality(SlottedItem);
            SlottedItem.RefreshVisuals();
        }

        private static Material _urpParticleMat;

        private void PlaySupplyScoopFeedback(PencilRoomGameManager gm, Color dustCol, float squishPitch)
        {
            CaptureToolOrigin();
            PencilRoomAudio.Instance?.PlayMixSquish(squishPitch);
            EmitColoredParticles(dustCol, 14);
            gm?.Player?.AddCameraImpulse(0.005f);

            // 1. Plunge & lift the resting scoop/ladle on the barrel rim using smooth OutCubic / OutBack tweens!
            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                Vector3 dipPos = _baseToolLocalPos + new Vector3(-0.04f, -0.14f, 0.04f);
                Vector3 baseEul = _baseToolLocalRot.eulerAngles;
                Vector3 dipEul = new Vector3(baseEul.x + 38f, baseEul.y, baseEul.z - 14f);
                AnimatedLeverOrHead.DOLocalMove(dipPos, 0.22f).SetEase(TweenEase.OutCubic).OnComplete(() =>
                {
                    if (AnimatedLeverOrHead != null)
                        AnimatedLeverOrHead.DOLocalMove(_baseToolLocalPos, 0.28f).SetEase(TweenEase.OutBack);
                });
                AnimatedLeverOrHead.DOLocalRotate(dipEul, 0.22f).SetEase(TweenEase.OutCubic).OnComplete(() =>
                {
                    if (AnimatedLeverOrHead != null)
                        AnimatedLeverOrHead.DOLocalRotate(baseEul, 0.28f).SetEase(TweenEase.OutBack);
                });
            }

            // 2. Smoothly lower the Water_Surface / Graphite_Level / Clay_Level on each scoop (refills cleanly after 6 scoops)
            if (SecondaryAnimatedPart != null && _capturedSecondaryOrigin)
            {
                _supplyScoopCount = (_supplyScoopCount + 1) % 7;
                float dropY = _supplyScoopCount * 0.026f;
                SecondaryAnimatedPart.DOLocalMoveY(_baseSecondaryPos.y - dropY, 0.35f).SetEase(TweenEase.OutCubic);
            }
        }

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
            for (int i = 0; i < 16; i++)
                if ((mask & (1 << i)) != 0) c++;
            return c;
        }

        private void CyclePaintColor(PencilRoomGameManager gm, int dir)
        {
            int idx = System.Array.IndexOf(PaintPotOrder, _selectedPaint);
            if (idx < 0) idx = 0;
            _selectedPaint = PaintPotOrder[(idx + dir + PaintPotOrder.Length) % PaintPotOrder.Length];
            PencilRoomAudio.Instance?.PlayScrollTick(1.1f);
            gm.NotifyToast($"Màu gợi ý: {PencilItem.GetColorName(_selectedPaint)}", new Color(0.98f, 0.82f, 0.28f));
        }

        public StationHudFeedback GetHudFeedback(PencilRoomGameManager gm)
        {
            var fb = new StationHudFeedback();
            if (SlottedItem == null || gm == null) return fb;

            if (Kind == StationKind.ViseAndGroove && (SlottedItem.Stage == PencilStage.RawBlock || (SlottedItem.Stage == PencilStage.Grooved && _viseClamped)))
            {
                var bv = GetBenchVise();
                float clampP = bv != null ? bv.ClampProgress01 : (_viseClamped ? 1f : 0f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.PhysicalChisel;
                if (SlottedItem.Stage == PencilStage.RawBlock && !_viseClamped)
                {
                    fb.Title = "1. VẶN Ê-TÔ KẸP GỖ";
                    fb.VerbHint = "Giữ [Chuột trái] hoặc [D] để vặn tay quay siết chặt phôi gỗ | [Esc] Thoát";
                    fb.GaugeValue = clampP;
                    fb.PrimaryProgress = clampP;
                    fb.ExtraWoodInfo = $"Độ siết ê-tô: {Mathf.RoundToInt(clampP * 100)}%";
                }
                else if (SlottedItem.Stage == PencilStage.Grooved && _viseClamped)
                {
                    fb.Title = "3. NỚI LỎNG Ê-TÔ";
                    fb.VerbHint = "Giữ [Chuột trái] hoặc [A] để xoay mở ngàm kẹp lấy gỗ ra | [Esc] Thoát";
                    fb.GaugeValue = 1f - clampP;
                    fb.PrimaryProgress = 1f - clampP;
                    fb.ExtraWoodInfo = $"Đang mở kẹp: {Mathf.RoundToInt((1f - clampP) * 100)}%";
                }
                else
                {
                    fb.Title = "2. ĐỤC RÃNH PHÔI GỖ";
                    fb.VerbHint = "Giữ [Chuột trái] để đục rãnh dọc thanh gỗ | [Space] Rút dao | [Esc] Thoát";
                    fb.GaugeValue = _pressure;
                    fb.PrimaryProgress = _workProgress;
                    fb.ExtraWoodInfo = $"Tiến độ đục: {Mathf.RoundToInt(_workProgress * 100)}%";
                }
                fb.SweetMin = 0.40f;
                fb.SweetMax = 0.70f;
                fb.DangerMin = 0.85f;
                fb.TrackDeviation = 0f;
                fb.ExtraAngleDeg = 0f;
                fb.IsInSweetSpot = true;
                fb.KnotAlert = false;
                fb.StatusWarning = SlottedItem.IsWoodRuined
                    ? "PHÔI ĐÃ NỨT VỠ — [E] VỨT THÙNG PHẾ LIỆU!"
                    : _liveWarning;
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
                int rPct = Mathf.RoundToInt(_rollProgress * 100f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.KneadAndExtrude;
                if (_bakeryStage == 0)
                {
                    int gSc = SlottedItem.GraphiteScoops;
                    int cSc = SlottedItem.ClayScoops;
                    bool moistOk = _mixMoisture >= 0.35f && _mixMoisture <= 0.75f;
                    string moistState = _mixMoisture < 0.35f ? "KHÔ" : (_mixMoisture <= 0.75f ? "CHUẨN" : "NHÃO");
                    fb.Title = $"GIAI ĐOẠN 1 — NHÀO BỘT ({gSc} THAN : {cSc} SÉT | ẨM {mPct}% {moistState}) — Mịn: {hPct}%";
                    fb.VerbHint = _mixMoisture < 0.35f
                        ? "THIẾU NƯỚC! Bấm [Esc], cầm Can nước [E] rồi giữ [Chuột trái] đổ nước vào bát"
                        : (_mixMoisture > 0.75f
                            ? "QUÁ NHÃO! Bấm [Esc], múc thêm bột Than chì hoặc Đất sét khô vào bát chữa cháy"
                            : "Giữ [E] hoặc giữ [Chuột trái] + Xoay chuột để nhào bột | [Esc] Thoát");
                    fb.GaugeValue = _mixMoisture;
                    fb.PrimaryProgress = _kneadHomogeneity;
                    fb.SweetMin = 0.35f;
                    fb.SweetMax = 0.75f;
                    fb.DangerMin = 0.76f;
                    fb.TrackDeviation = 0f;
                    fb.IsInSweetSpot = moistOk;
                    fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                        ? _liveWarning
                        : $"Độ ẩm {mPct}% ({moistState}) | Độ mịn nhào: {hPct}% — Nhuyễn sẽ nạp vào Máy Ép!";
                }
                else
                {
                    if (_doughTransferT < 1f)
                    {
                        fb.Title = "ĐANG NẠP KHỐI BỘT DẺO VÀO PHỄU MÁY ÉP...";
                        fb.VerbHint = "Chờ khối bột rơi vào phễu xong rồi giữ [E] hoặc giữ [LMB] + Xoay chuột!";
                        fb.GaugeValue = _doughTransferT;
                        fb.PrimaryProgress = _doughTransferT;
                        fb.SweetMin = 0f;
                        fb.SweetMax = 1f;
                        fb.DangerMin = 1f;
                        fb.IsInSweetSpot = true;
                        fb.StatusWarning = "Đang nạp bột vào phễu máy ép...";
                    }
                    else
                    {
                        fb.Title = $"GIAI ĐOẠN 2 — ÉP KHUÔN RUỘT CHÌ ({SlottedItem.GraphiteScoops} THAN : {SlottedItem.ClayScoops} SÉT) — {rPct}%";
                        fb.VerbHint = "Giữ [E] hoặc giữ [Chuột trái] + Xoay chuột để quay trục ép sợi ruột chì ra khay!";
                        fb.GaugeValue = _rollProgress;
                        fb.PrimaryProgress = _rollProgress;
                        fb.SweetMin = 0.85f;
                        fb.SweetMax = 1.00f;
                        fb.DangerMin = 1.0f;
                        fb.TrackDeviation = Mathf.Sin(_rollPinPhase) * 0.45f;
                        fb.IsInSweetSpot = true;
                        fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Đang ép khuôn ruột chì... {rPct}%";
                    }
                }
            }
            else if (Kind == StationKind.LeadKiln && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
            {
                // Diegetic 3D rotary knob rings & green start lamp handle Furnace UI cleanly without cluttering the bottom of the screen!
                fb.Active = false;
                return fb;
            }
            else if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.LeadFitted)
            {
                if (gm != null && gm.Player != null && !IsPlayerOnFrontWorkSide(gm.Player))
                    return fb;
                int covCount = CountBits(_glueSegMask);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.GlueJustRight;
                fb.Title = _leadFitAnimActive
                    ? "PHA 1 — ĐANG LẮP LÕI CHÌ VÀO RÃNH GỖ..."
                    : $"PHA 2 — RẢI HẠT KEO DỌC RÃNH ({covCount}/10 ĐỐT)";
                fb.VerbHint = _leadFitAnimActive
                    ? "Đang hạ ruột chì vào rãnh..."
                    : (!_isHoldingGlueBottle
                        ? "Click [Chuột trái] vào LỌ KEO đặt trên bàn bên trái để cầm lên!"
                        : "Di chuột dọc các CHẤM VÀNG + Giữ [Chuột phải / F] để BÓP KEO! ([Chuột trái] đặt lọ xuống)");
                fb.PrimaryProgress = _glueCoverage;
                fb.GaugeValue = _glueCoverage;
                fb.SweetMin = 0.70f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = covCount >= 7;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Đã rải keo {covCount}/10 đốt dọc rãnh";
            }
            else if (Kind == StationKind.GlueAndPress && SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)
            {
                fb.Active = true;
                fb.Mode = MiniMechanicMode.ScrewPressClamp;
                fb.Title = _lidDropT < 1f
                    ? "PHA 3 — ĐANG ÚP NỬA NẮP GỖ LÊN RÃNH..."
                    : "PHA 3 — QUAY TRỤC VÍT ÉP VÀO VÙNG XANH (65–88%)";
                fb.VerbHint = _lidDropT < 1f
                    ? "Chờ nắp gỗ hạ khít..."
                    : "Đưa chuột NẮM TAY CẦM trên máy ép + giữ [LMB] xoay theo chiều kim đồng hồ -> THẢ ở VÙNG XANH!";
                fb.PrimaryProgress = _pressClampProgress;
                fb.GaugeValue = _pressClampProgress;
                fb.SweetMin = 0.65f;
                fb.SweetMax = 0.88f;
                fb.DangerMin = 0.92f;
                fb.IsInSweetSpot = _pressClampProgress >= 0.65f && _pressClampProgress <= 0.88f;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                    ? _liveWarning
                    : (_pressClampProgress >= 0.65f && _pressClampProgress <= 0.88f
                        ? "VÙNG XANH! THẢ CHUỘT / BẤM [SPACE] NGAY!"
                        : $"Áp lực ép: {Mathf.RoundToInt(_pressClampProgress * 100)}%");
            }
            else if (Kind == StationKind.TrimAndSand && (SlottedItem.Stage == PencilStage.Assembled || SlottedItem.Stage == PencilStage.Trimmed))
            {
                int roundedSegs = 0;
                for (int i = 0; i < 16; i++) if (SlottedItem.LatheSegRound[i] >= 0.88f) roundedSegs++;
                bool drumReady = _sanderRpm01 >= 0.55f;
                fb.Active = true;
                fb.Mode = MiniMechanicMode.RotateSand360;
                fb.Title = drumReady
                    ? $"TRẠM 4: TIỆN TRÒN THÂN BÚT ({roundedSegs}/16 ĐOẠN)"
                    : "TRẠM 4: BẬT TRỤC MÁY MÀI [F]";
                fb.VerbHint = drumReady
                    ? "Giữ [Chuột trái] áp vào trống mài + Di chuột Trái/Phải (hoặc [A/D]) bào tròn hết thân gỗ | [F] Tắt máy"
                    : "Bấm [F] bật công tắc cho trục mài xoay tròn trước khi giữ [Chuột trái] mài bút!";
                fb.PrimaryProgress = drumReady ? _workProgress : _sanderRpm01;
                fb.GaugeValue = drumReady ? _workProgress : _sanderRpm01;
                fb.SweetMin = 0.85f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = drumReady;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                    ? _liveWarning
                    : (drumReady
                        ? $"Trục đang quay — đã tiện tròn {roundedSegs}/16 đoạn thân gỗ"
                        : (_sanderMotorOn ? "Trục đang tăng tốc..." : "Máy đang TẮT — bấm [F] để bật trục xoay!"));
            }
            else if (Kind == StationKind.PaintAndFerrule && SlottedItem.Stage == PencilStage.Sanded)
            {
                int paintPct = Mathf.RoundToInt(_paintLoad * 100f);
                fb.Active = true;
                fb.Mode = MiniMechanicMode.PaintRotateTiming;
                fb.Title = $"TRẠM 5: SƠN MÀU [{PencilItem.GetColorName(_selectedPaint).ToUpper()}] ({paintPct}%)";
                fb.VerbHint = "[F / Scroll] Đổi màu sơn | Giữ [Chuột trái] + Kéo chuột Trái/Phải quét cọ đều dọc thân bút!";
                fb.PrimaryProgress = _paintLoad;
                fb.GaugeValue = _paintLoad;
                fb.SweetMin = 0.85f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = true;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Độ phủ sơn bóng: {paintPct}%";
            }
            else if (Kind == StationKind.InspectionTray && SlottedItem.Stage >= PencilStage.Sanded)
            {
                if (SlottedItem.Stage == PencilStage.Painted)
                {
                    fb.Active = true;
                    fb.Mode = MiniMechanicMode.FerruleCrimp;
                    fb.Title = "BÀN 6: GẮN TẨY & VÒNG ĐỒNG TRƯỚC KHI CHUỐT";
                    fb.VerbHint = "Lấy [Bộ Tẩy & Vòng Đồng] bấm [E] gắn vào đuôi bút rồi chuốt nhọn!";
                    fb.PrimaryProgress = 0f;
                    fb.GaugeValue = 0f;
                    fb.IsInSweetSpot = true;
                    fb.StatusWarning = "Chưa gắn tẩy & vòng đồng!";
                }
                else if (IsSharpenerPhase)
                {
                    fb.Active = true;
                    fb.Mode = MiniMechanicMode.SharpenTip;
                    if (_sharpenerInserted)
                    {
                        fb.Title = $"BÀN 6: GỌT BÚT THỦ CÔNG — Dài: {SlottedItem.CurrentLengthCm:0.0} cm";
                        fb.VerbHint = "Giữ [LMB] xoay tay cầm / [A-D] gọt | [Scroll] Lực đẩy 38–68% | [Space / RMB] Rút ra soi | [F] Xong";
                        // No cheat % spoiler while tip is inside the steel housing — show blade stress vs feed force!
                        fb.PrimaryProgress = 1f - Mathf.Clamp01(SlottedItem.SharpenedLengthLoss / 0.58f);
                        fb.GaugeValue = _pressure;
                        fb.SweetMin = 0.38f;
                        fb.SweetMax = 0.68f;
                        fb.DangerMin = 0.78f;
                        fb.IsInSweetSpot = _pressure >= 0.38f && _pressure <= 0.68f && _sharpenerTipStress < 0.45f;
                        fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                            ? _liveWarning
                            : (!string.IsNullOrEmpty(_sharpenerFeelCue) ? _sharpenerFeelCue : "Quay đều tay & lắng nghe tiếng lưỡi cắt...");
                    }
                    else
                    {
                        fb.Title = $"BÀN 6: SOI ĐẦU BÚT — Dài: {SlottedItem.CurrentLengthCm:0.0} cm";
                        fb.VerbHint = "Click [LMB / Space] Đút vào gọt tiếp | Giữ [RMB] Xoay soi đầu chì 360° | [F] Xong & Nghiệm thu";
                        fb.PrimaryProgress = 1f - Mathf.Clamp01(SlottedItem.SharpenedLengthLoss / 0.58f);
                        fb.GaugeValue = _pressure;
                        fb.SweetMin = 0.38f;
                        fb.SweetMax = 0.68f;
                        fb.DangerMin = 0.78f;
                        fb.IsInSweetSpot = !SlottedItem.LeadTipSnapped && SlottedItem.TipSharpness >= 0.92f;
                        fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Quan sát thực tế: {GetSharpenerVisualTipLabel()}";
                    }
                }
            }

            return fb;
        }

        public void OnInteractKeyF(PlayerController player, PencilRoomGameManager gm)
        {
            switch (Kind)
            {
                case StationKind.SupplyGraphite:
                    gm.NotifyToast("Bấm [E] múc 1 muỗng Bột Than Chì đổ vào Cối Trạm 2! Xem bảng công thức trên tường để trộn đúng tỷ lệ Than + Đất Sét.", new Color(0.45f, 0.88f, 0.98f));
                    break;
                case StationKind.SupplyClay:
                    gm.NotifyToast("Bấm [E] múc 1 muỗng Bột Đất Sét Trắng đổ vào Cối Trạm 2! Xem bảng công thức trên tường.", new Color(0.95f, 0.92f, 0.82f));
                    break;
                case StationKind.SupplyWater:
                    var waterCap = GetComponentInChildren<WaterCanCapAnimator>(true);
                    if (waterCap != null) waterCap.PlayOpenCapAnimation();
                    UIManager.GetOrCreate().ShowNotification("Đã bật nắp can nước! Bấm [E] lấy nước đổ vào Cối Trạm 2.", ToastType.Info);
                    break;
                case StationKind.TrimAndSand:
                    _sanderMotorOn = !_sanderMotorOn;
                    PencilRoomAudio.Instance?.PlayConfirmSpace();
                    if (_sanderMotorOn)
                    {
                        if (SlottedItem != null && SlottedItem.Stage < PencilStage.Sanded)
                            player?.EnterFocusMode(this);
                        gm.NotifyToast("ĐÃ BẬT MÁY MÀI — Trục đang xoay tròn! Giữ [Chuột trái] + Di chuột Trái/Phải để mài tròn bút.", new Color(0.32f, 0.92f, 0.62f));
                    }
                    else
                    {
                        gm.NotifyToast("Đã tắt công tắc máy mài.", new Color(0.84f, 0.84f, 0.78f));
                    }
                    break;
                case StationKind.GraphiteCutter:
                    if (SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch)
                        player?.EnterFocusMode(this);
                    else
                        gm.NotifyToast("Hãy múc bột than từ thùng bên cạnh [E] đổ vào cối trước!", new Color(0.95f, 0.72f, 0.28f));
                    break;
                case StationKind.GlueAndPress:
                    if (SlottedItem != null && (SlottedItem.Stage == PencilStage.LeadFitted || (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)))
                    {
                        if (IsPlayerOnFrontWorkSide(player))
                            player?.EnterFocusMode(this);
                        else
                            gm.NotifyToast("Bạn đang đứng ngược phía bàn! Hãy chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để tra keo / ép nắp!", new Color(0.95f, 0.72f, 0.25f));
                    }
                    else if (SlottedItem == null)
                        gm.NotifyToast("Hãy đặt thanh gỗ đã đục rãnh lên Trạm 3 bằng [E] trước!", new Color(0.95f, 0.72f, 0.28f));
                    break;
                case StationKind.LeadKiln:
                    var kilnCtrl = GetComponentInChildren<FurnaceController>(true);
                    if (kilnCtrl != null)
                    {
                        if (!kilnCtrl.CheckGloveSafetyForHotTouch(player)) break;
                        kilnCtrl.ToggleDoor();
                        break;
                    }
                    break;
                case StationKind.PaintAndFerrule:
                    if (SlottedItem != null && SlottedItem.Stage == PencilStage.Sanded)
                        player?.EnterFocusMode(this);
                    else if (SlottedItem == null)
                        gm.NotifyToast("Hãy đặt thân bút đã tiện tròn lên Trạm 5 bằng [E] trước khi sơn!", new Color(0.95f, 0.72f, 0.28f));
                    break;
                case StationKind.DeliveryHatch:
                    var hatch = GetComponentInChildren<ServiceHatchController>(true);
                    if (hatch != null)
                    {
                        hatch.TriggerDeliverySequence(() =>
                        {
                            if (TrayItems.Count > 0)
                                gm.SubmitDeliveryCrate(TrayItems);
                        });
                    }
                    else if (TrayItems.Count > 0)
                    {
                        gm.SubmitDeliveryCrate(TrayItems);
                    }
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
                    break;
                case StationKind.InspectionTray:
                    if (CanUseSharpener)
                    {
                        if (player != null && player.IsFocusMode && player.FocusedStation == this)
                        {
                            OnSharpenerFocusExited(gm);
                            player.ExitFocusMode();
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                        }
                        else if (player != null)
                        {
                            _sharpenerInserted = false;
                            _sharpenerDragActive = false;
                            _sharpenerTipStress = 0f;
                            CaptureSharpenerBaseline(SlottedItem);
                            player.EnterFocusMode(this);
                            gm.NotifyToast("Vào máy gọt! [LMB/Space] Đút bút vào lỗ | Quay tay gọt | [Space/RMB] Rút ra soi | [F] Xong!", new Color(0.40f, 0.90f, 0.98f));
                        }
                    }
                    break;
                case StationKind.RedTapeDrawer:
                    gm.InteractArchiveDiary(transform.position);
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
                case StationKind.ArchiveBreakerKey:
                    gm.CollectArchiveBreakerKey(gameObject);
                    break;
                case StationKind.ArchiveFile06:
                    gm.CollectArchiveFile06(gameObject);
                    break;
                case StationKind.ArchiveEmotionSlot:
                    gm.InspectArchiveEmotionShelf();
                    break;
                case StationKind.ArchiveHideSpot:
                    gm.ToggleArchiveHideSpot(transform.position);
                    break;
                case StationKind.ChaseGlueObstacle:
                    gm.TriggerChaseGlueSpill(gameObject);
                    break;
                case StationKind.ChaseGraphiteObstacle:
                    gm.TriggerChaseGraphiteThrow(gameObject);
                    break;
                case StationKind.BasementBadge06:
                    gm.InspectBasementBadge06();
                    break;
                case StationKind.BasementChainedSon:
                    gm.InteractBasementSon();
                    break;
                case StationKind.BasementExitDoor:
                    gm.TryUseBasementExitDoor();
                    break;
            }
        }

        public void OnInteractKeyR(PlayerController player, PencilRoomGameManager gm)
        {
            if (Kind != StationKind.LeadKiln) return;
            if (_kilnAutoBaking)
            {
                gm.NotifyToast("Lò đang nung! Chờ nung xong rồi mới đổi thời gian.", new Color(0.95f, 0.65f, 0.25f));
                return;
            }
            _kilnTimeLevel = (_kilnTimeLevel % 3) + 1;
            PencilRoomAudio.Instance?.PlayPressClank();
            gm.Player?.AddCameraImpulse(0.005f);
            string tLabel = _kilnTimeLevel == 1 ? "NGẮN (3 giây — 4B)" : (_kilnTimeLevel == 2 ? "VỪA (4 giây — 2B)" : "DÀI (6 giây — HB)");
            gm.NotifyToast($"Đã vặn núm Thời Gian Lò Nung sang: {tLabel}!", new Color(0.42f, 0.90f, 0.98f));
        }

        public string GetPromptText(PlayerController player, PencilRoomGameManager gm)
        {
            return Kind switch
            {
                StationKind.SupplyWood => "[E] Lấy Thanh Gỗ Cedar thô",
                StationKind.SupplyGraphite => "[E] Múc 1 muỗng Bột Than Chì (Thùng đen)",
                StationKind.SupplyClay => "[E] Múc 1 muỗng Bột Đất Sét Trắng (Hũ trắng)",
                StationKind.SupplyWater => "[E] Cầm Can nước xanh (Giữ [LMB] đổ vào Bát trộn) | [F] Bật nắp",
                StationKind.SupplyFerrule => "[E] Lấy Bộ Vòng Kim Loại & Tẩy",
                StationKind.SealedBox7 => gm.Profile.Day >= 7
                    ? "[E] Mở HỘP #07 lấy lõi Graphite Đen 4B đặc biệt"
                    : "Hộp Graphite #07 (Niêm phong băng đen: 'Đã xử lý. Đừng mở.')",
                StationKind.RedTapeDrawer => gm.Profile.Day >= 6
                    ? (gm.Profile.HasDiary
                        ? "[E / F] Đọc lại Nhật Ký Giáo Sư (Ngăn kéo tem đỏ)"
                        : "[E / F] Lục Ngăn Kéo Tem Đỏ — Nhật Ký Giáo Sư (Gây tiếng động!)")
                    : "Ngăn Kéo Tem Đỏ (Đang khóa)",
                StationKind.ArchiveBreakerKey => gm.Profile.HasBreakerKey
                    ? "Chìa Khóa Hộp Cầu Dao (Đã nhặt)"
                    : "[E / F] Nhặt Chìa Khóa Hộp Cầu Dao (Bắt buộc cho Ngày 7!)",
                StationKind.ArchiveFile06 => gm.Profile.HasFile06
                    ? "[E / F] Xem lại Hồ Sơ #06 (Đã thu thập)"
                    : "[E / F] Thu thập Hồ Sơ #06 (Bằng chứng — Gây tiếng động!)",
                StationKind.ArchiveEmotionSlot => "[E / F] Kiểm tra Kệ 6 Hộp Cảm Xúc (#01–#06) & Ô Trống #07 — ÂN HẬN",
                StationKind.ArchiveHideSpot => gm.IsPlayerHidingInArchive
                    ? "[F / Ctrl] Bước ra khỏi chỗ nấp"
                    : "[F / Ctrl] Nấp sau tủ hồ sơ (Tránh tầm nhìn Giáo sư)",
                StationKind.ChaseGlueObstacle => gm.IsDay7ChaseActive
                    ? (gm.IsChaseGlueSpilled ? "Vũng keo đã đổ tràn sàn!" : "[E / F] ĐÁ ĐỔ THÙNG KEO — Làm chậm Giáo sư!")
                    : "Thùng Keo Công Nghiệp",
                StationKind.ChaseGraphiteObstacle => gm.IsDay7ChaseActive
                    ? (gm.IsChaseGraphiteThrown ? "Đám mây bụi than chì đã tung ra!" : "[E / F] HẤT BỘT THAN CHÌ — Làm mù Giáo sư!")
                    : "Bao Bột Than Chì Dự Phòng",
                StationKind.BasementBadge06 => "[E / F] Kiểm tra Thẻ Công Nhân #06 bị nứt vỡ trên sàn",
                StationKind.BasementChainedSon => !gm.HasSnappedPencil07
                    ? "Cậu thiếu niên đang run rẩy — [GIỮ CHUỘT TRÁI 2 GIÂY] để tự tay BẺ GÃY ĐÔI cây bút #07!"
                    : (!gm.HasUnlockedSonChains
                        ? "[E / F] Mở khóa xích sắt giải thoát cho cậu thiếu niên"
                        : "Cậu thiếu niên đã được mở xích — Chạy ra Cửa Thoát Hiểm bên phải!"),
                StationKind.BasementExitDoor => !gm.HasSnappedPencil07
                    ? "Cửa Thoát Hiểm — Hãy giữ [Chuột Trái] bẻ gãy cây bút #07 trước!"
                    : (!gm.HasUnlockedSonChains
                        ? "Cửa Thoát Hiểm — Hãy mở khóa xích cho cậu thiếu niên trước khi rời đi!"
                        : "[E / F] MỞ CỬA THOÁT HIỂM — Chạy đi báo cảnh sát (TRUE ENDING: ĐỐI DIỆN)"),
                StationKind.ViseAndGroove => SlottedItem == null
                    ? (player.HeldItem != null ? "[E] Đặt gỗ vào hàm kẹp Ê-tô" : "Trạm 1: Kẹp & Đục Rãnh Vật Lý (Cầm thanh gỗ tới [E])")
                    : (SlottedItem.IsWoodRuined
                        ? "[E] PHÔI ĐÃ NỨT VỠ — Lấy ra vứt vào Thùng Phế Liệu"
                        : (SlottedItem.Stage == PencilStage.RawBlock
                            ? $"Giữ [Chuột trái] để tự đục hết thanh gỗ ({Mathf.RoundToInt(_workProgress * 100)}%) | [Space] Rút dao | [Esc] Thoát"
                            : "[E] Nhấc phôi gỗ ra khỏi Kẹp")),
                StationKind.GraphiteCutter => SlottedItem == null
                    ? (_catchTrayItem != null
                        ? (_catchTrayItem.RemainingLeads >= 4
                            ? "Khay chì đã đầy! Tay không bấm [E] nhấc Khay Ruột Chì đưa vào [Lò Nung]"
                            : $"Khay có {_catchTrayItem.RemainingLeads} sợi chì sống — [E] Lấy khay đem nung  |  hoặc đổ thêm bột ép tiếp!")
                        : "Trạm 2: Bát Trộn & Máy Ép Ruột Chì ([E] đổ Than chì, Đất sét & cầm Can nước giữ [LMB] đổ nước)")
                    : (SlottedItem.PartKind == RawPartKind.PowderPouch
                        ? (_bakeryStage == 0
                            ? $"[Bát: {SlottedItem.GraphiteScoops} Than : {SlottedItem.ClayScoops} Sét | Ẩm: {Mathf.RoundToInt(_mixMoisture * 100)}%] [E] Đổ thêm  |  [F / LMB] Nhào ({Mathf.RoundToInt(_kneadHomogeneity * 100)}%)"
                            : $"[Máy Ép Ruột Chì: {Mathf.RoundToInt(_rollProgress * 100)}%] Giữ [E] hoặc [LMB]+Xoay chuột để ép khuôn")
                        : $"[E] Lấy Khay Chì Sống ({SlottedItem.GraphiteScoops} Than : {SlottedItem.ClayScoops} Sét) đem vào [Lò Nung]"),
                StationKind.LeadKiln => GetLeadKilnPromptText(player),
                StationKind.GlueAndPress => SlottedItem == null
                    ? $"Trạm 3: Lắp Chì, Bôi Keo & Máy Ép (Keo còn: {gm.Profile.GlueStock})"
                    : SlottedItem.Stage switch
                    {
                        PencilStage.Grooved => "Gỗ đã đục rãnh — Cầm [Lõi Chì đã nung] bấm [E] gắn vào rãnh!",
                        PencilStage.LeadFitted => !IsPlayerOnFrontWorkSide(player)
                            ? "Đang đứng ngược phía bàn — Chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để tra keo!"
                            : (player != null && player.IsFocusMode && player.FocusedStation == this
                                ? (!_isHoldingGlueBottle
                                    ? "[Pha 2] Click [Chuột trái] cầm LỌ KEO đặt trên bàn bên trái!"
                                    : $"[Pha 2: Bôi keo {CountBits(_glueSegMask)}/10 đốt] Giữ [Chuột phải / F] bóp keo | [Chuột trái] đặt lọ xuống")
                                : "[F / Chuột trái] Vào bàn để cầm lọ keo & tra keo dọc rãnh"),
                        PencilStage.Glued => "Đã bôi keo — Lấy thêm 1 [Gỗ đã đục rãnh] mang lại bấm [E] úp làm nắp trên!",
                        PencilStage.Assembled => SlottedItem.IsWoodRuined
                            ? "[E] PHÔI ĐÃ ÉP NÁT VỠ — Lấy ra vứt vào Thùng Phế Liệu (màu xanh)!"
                            : (_pressClampPending
                                ? (!IsPlayerOnFrontWorkSide(player)
                                    ? (_pressState == PressCycleState.CuringGlue
                                        ? $"Đang kẹp chờ keo khô ({Mathf.RoundToInt(_pressCureProgress * 100)}%) — Ra MẶT TRƯỚC BÀN để mở kẹp khi khô!"
                                        : (_pressState == PressCycleState.Unclamping
                                            ? "KEO ĐÃ KHÔ! Ra MẶT TRƯỚC BÀN (phía ghế ngồi) bấm [F / LMB] xoay NGƯỢC mở kẹp!"
                                            : "Đang đứng ngược phía bàn — Chạy vòng ra MẶT TRƯỚC BÀN (phía ghế ngồi) để quay tay cầm ép!"))
                                    : (player != null && player.IsFocusMode && player.FocusedStation == this
                                        ? (_pressState == PressCycleState.CuringGlue
                                            ? $"⏳ Đang chờ keo khô ({Mathf.RoundToInt(_pressCureProgress * 100)}%) — [Esc] đi làm việc khác, hoặc ↺ xoay ngược mở sớm"
                                            : (_pressState == PressCycleState.Unclamping
                                                ? "KEO ĐÃ KHÔ! Nắm TAY CẦM xoay NGƯỢC chiều kim đồng hồ (↺) để mở kẹp ra!"
                                                : "Nắm TAY CẦM xoay thuận chiều (↻) -> thấy NẶNG CHẮC TAY bấm [Space] khóa kẹp!"))
                                        : (_pressState == PressCycleState.CuringGlue
                                            ? $"⏳ Đang kẹp chờ keo khô ({Mathf.RoundToInt(_pressCureProgress * 100)}%)... | [F / Chuột trái] Xem / Mở kẹp"
                                            : (_pressState == PressCycleState.Unclamping
                                                ? "✓ KEO ĐÃ KHÔ! [F / Chuột trái] Vào bàn xoay NGƯỢC tay cầm mở kẹp!"
                                                : "[F / Chuột trái] Vào bàn ép để quay tay cầm ép nắp gỗ"))))
                                : "ĐÃ ÉP & MỞ KẸP XONG!  |  Tay không bấm [E] lấy qua Trạm 4 (Tiện tròn)"),
                        _ => "[E] Nhấc phôi ra"
                    },
                StationKind.TrimAndSand => SlottedItem == null
                    ? "Trạm 4: Máy Tiện Tròn Thân Bút ([E] đặt phôi mới ép)"
                    : (SlottedItem.Stage < PencilStage.Sanded
                        ? $"[Tiện tròn {Mathf.RoundToInt(_workProgress * 100)}%] Giữ [Chuột trái] + Di chuột Trái/Phải bào tròn thân gỗ"
                        : "[E] Thân bút đã tiện tròn mượt — Lấy ra mang đi Sơn"),
                StationKind.PaintAndFerrule => SlottedItem == null
                    ? "Trạm 5: Bàn Sơn Bút Chì ([E] đặt thân bút đã tiện tròn lên giá)"
                    : (SlottedItem.Stage == PencilStage.Sanded
                        ? (player != null && player.IsFocusMode && player.FocusedStation == this
                            ? (!_isHoldingPaintBrush
                                ? "Click [Chuột trái] vào CỌ SƠN bên phải bàn để cầm cọ lên!"
                                : (_brushInkAmount <= 0.05f
                                    ? $"[Cọ hết sơn | Đã phủ {Mathf.RoundToInt(_paintLoad * 100)}%] Nhúng 6 LON MÀU hoặc Ô PHA MÀU bên trái!"
                                    : (_brushInkAmount > 1.03f
                                        ? $"[CỌ ĐẪM SƠN! | Phủ {Mathf.RoundToInt(_paintLoad * 100)}%] Gạt nhẹ vào Ô GIẺ khỏi chảy giọt | [C] Nét {BrushSizeLabel}"
                                        : $"[Phủ {Mathf.RoundToInt(_paintLoad * 100)}% | Mực {Mathf.RoundToInt(_brushInkAmount * 100)}% | Nét {BrushSizeLabel}] Giữ [LMB] tô + [W/S] vẽ xoắn ốc | [C] đổi nét")))
                            : "[F / Chuột trái] Vào bàn để cầm cọ, pha màu & sơn thân bút")
                        : "[E] Lấy bút đã sơn mang sang Bàn 6 (Gắn Tẩy & Chuốt Nhọn)"),
                StationKind.InspectionTray => SlottedItem == null
                    ? "Bàn 6: Gắn Tẩy, Chuốt Nhọn & Soi Chất Lượng ([E] đặt bút vào)"
                    : (SlottedItem.Stage == PencilStage.Painted
                        ? "Bàn 6: Lấy [Bộ Tẩy & Vòng Đồng] bấm [E] gắn vào đuôi bút trước khi gọt!"
                        : (IsSharpenerPhase
                            ? (_sharpenerInserted
                                ? $"[Giữ LMB + Xoay / A-D] Gọt tự do (Dài {SlottedItem.CurrentLengthCm:0.0}cm) | [Space / RMB] Rút ra soi | [F] Xong"
                                : $"[LMB / Space] Đút bút vào lỗ gọt | [RMB] Xoay soi đầu chì | [F] Xong & Nghiệm thu")
                            : $"[F] Gọt bút thêm ({SlottedItem.CurrentLengthCm:0.0}cm)  |  [E] Lấy bút: {SlottedItem.Quality.TotalScore}/100 (Hạng {SlottedItem.Quality.Grade})")),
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
                StationKind.WallBreaker => gm.Profile.Day >= 7
                    ? (gm.Profile.HasBreakerKey
                        ? (gm.Profile.PowerBreakerOn
                            ? "[F] DÙNG CHÌA KHÓA NGẮT CẦU DAO TỔNG (Mở khóa Hầm Tầng Dưới!)"
                            : "Cầu Dao Tổng ĐÃ NGẮT — Đèn khẩn cấp bật đỏ, Hầm Tầng Dưới đã mở!")
                        : "Hộp Cầu Dao Tổng ĐANG KHÓA! (Cần Chìa Khóa Cầu Dao từ Kho Lưu Trữ)")
                    : $"Cầu Dao Tổng Phòng Máy ({(gm.Profile.PowerBreakerOn ? "ĐANG BẬT" : "ĐÃ NGẮT")})  |  [F] Gạt cầu dao",
                StationKind.LockedCorridorDoor => gm.Profile.Day >= 6
                    ? (gm.Profile.LockedCorridorOpen
                        ? "[F] Khép cửa Kho Lưu Trữ (Có vết cạy mới từ #06)"
                        : "[F] Đẩy mở cửa Kho Lưu Trữ (Ổ khóa bị #06 cạy hỏng!)")
                    : "Cửa Kho Lưu Trữ (Bị khóa chặt từ bên trong...)",
                StationKind.BasementHatch => gm.Profile.BasementHatchOpen
                    ? "[F] NHẢY XUỐNG HẦM TẦNG DƯỚI & GẠT CHỐT KHÓA NẮP TỪ BÊN TRONG!"
                    : "Nắp Hầm Tầng Dưới (Khóa chốt điện — Cần ngắt Cầu Dao Tổng vào Ngày 7)",
                StationKind.LoreClueProp => "[E / F] Kiểm tra hiện vật & Manh mối",
                _ => ""
            };
        }

        private string GetLeadKilnPromptText(PlayerController player)
        {
            var fCtrl = GetComponentInChildren<FurnaceController>(true);
            float tempC = fCtrl != null ? fCtrl.CurrentTemperatureC : _kilnTempC;
            int tempInt = Mathf.RoundToInt(tempC);
            var curZone = FurnaceController.GetZoneForTemp(tempC);
            bool gloves = player != null && player.IsWearingHeatGloves;

            if (_kilnInsertingWithAnim) return "Đang gạt chốt, mở cửa và đưa khay ruột chì vào lò...";
            if (_kilnExtractingWithAnim) return "Đang mở cửa lấy khay ruột chì đã nung ra khỏi lò...";

            if (SlottedItem == null)
            {
                bool holdingUnfired = player != null && player.HeldItem != null && player.HeldItem.PartKind == RawPartKind.UnfiredLeadRod;
                if (holdingUnfired)
                {
                    if (!gloves)
                        return $"[E] Đưa khay chì vào lò (Cần đeo Bao tay chống nóng trên bàn inox!) | Lò: {tempInt}°C";
                    return $"[E] Đưa khay chì vào lò ({tempInt}°C — {FurnaceController.GetZoneLabel(curZone)})";
                }
                return $"Lò Nung: {tempInt}°C — {FurnaceController.GetZoneLabel(curZone)}  |  [E / F] {(fCtrl != null && fCtrl.IsDoorOpen ? "Đóng" : "Mở")} cửa lò";
            }

            if (SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
            {
                if (_kilnAutoBaking)
                {
                    int pct = Mathf.RoundToInt(_kilnBakeProgress * 100f);
                    int rem = Mathf.CeilToInt(Mathf.Max(0f, _kilnBakeDurationSec - _kilnBakeElapsed));
                    int inZonePct = _kilnBakeElapsed > 0.2f ? Mathf.RoundToInt((_kilnInTargetZoneSec / _kilnBakeElapsed) * 100f) : 100;
                    var targetZone = FurnaceController.GetTargetZoneForFormula(SlottedItem.GraphiteScoops, SlottedItem.ClayScoops);
                    return $"ĐANG NUNG {pct}% (còn {rem}s) | Nhiệt: {tempInt}°C | Đúng vùng {FurnaceController.GetZoneLabel(targetZone)}: {inZonePct}%";
                }
                return $"Khay chì đang trong lò ({tempInt}°C)";
            }

            // Baked GraphiteRod ready to extract!
            if (!gloves)
                return $"[E] Lấy khay chì đã nung (NÓNG! Cần đeo Bao tay chống nóng trên góc bàn inox!)";
            return SlottedItem.IsLeadBrittle
                ? "[E] Lấy khay Ruột Chì đã nung (hỏng/giòn do sai nhiệt độ)"
                : $"[E] Lấy khay Ruột Chì {SlottedItem.Grade} đã nung ra khỏi lò";
        }
    }
}


