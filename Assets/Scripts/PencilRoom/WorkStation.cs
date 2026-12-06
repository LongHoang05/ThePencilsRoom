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
        public bool UsesFreeCursorDrag => IsGluingPhase || (IsPressingPhase && _lidDropT >= 1f) || IsKilnReadyToSet || IsKilnAutoBaking;
        public bool IsKilnReadyToSet => Kind == StationKind.LeadKiln && SlottedItem != null && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod && !_kilnAutoBaking;
        public bool IsKilnAutoBaking => Kind == StationKind.LeadKiln && _kilnAutoBaking;
        public int KilnHeatLevel => _kilnHeatLevel;
        public int KilnTimeLevel => _kilnTimeLevel;
        public float KilnBakeProgress01 => _kilnBakeProgress;
        public bool IsStation2Kneading => Kind == StationKind.GraphiteCutter && SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && _bakeryStage == 0;
        public bool IsStation2Extruding => Kind == StationKind.GraphiteCutter && SlottedItem != null && SlottedItem.PartKind == RawPartKind.PowderPouch && _bakeryStage == 1 && _doughTransferT >= 1f;
        public float Station2KneadProgress01 => _kneadHomogeneity;
        public float Station2ExtrudeProgress01 => _rollProgress;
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

        public bool KeepsFocusActive =>
            SlottedItem != null && (
                (Kind == StationKind.ViseAndGroove && (SlottedItem.Stage == PencilStage.RawBlock || _leadFitAnimActive))
                || (Kind == StationKind.GraphiteCutter && SlottedItem.PartKind == RawPartKind.PowderPouch)
                || (Kind == StationKind.LeadKiln && (SlottedItem.PartKind == RawPartKind.UnfiredLeadRod || _kilnExtractActive))
                || (Kind == StationKind.GlueAndPress && (SlottedItem.Stage == PencilStage.LeadFitted || (SlottedItem.Stage == PencilStage.Assembled && _pressClampPending)))
                || (Kind == StationKind.TrimAndSand && (SlottedItem.Stage == PencilStage.Assembled || SlottedItem.Stage == PencilStage.Trimmed))
                || (Kind == StationKind.PaintAndFerrule && SlottedItem.Stage == PencilStage.Sanded)
                || (Kind == StationKind.InspectionTray && SlottedItem.TipSharpness < 1.0f && (SlottedItem.Stage >= PencilStage.Completed || (SlottedItem.Stage == PencilStage.Sanded && SlottedItem.Color == PencilColor.Natural)))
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
        private float _knifePosX = 0.13f;
        private float _knifeDir = -1f;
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
                    float targetTemp = _kilnHeatLevel == 1 ? 650f : (_kilnHeatLevel == 2 ? 850f : 1050f);
                    float bakeDur = _kilnTimeLevel == 1 ? 3.0f : (_kilnTimeLevel == 2 ? 4.0f : 6.0f);
                    _kilnTempC = Mathf.MoveTowards(_kilnTempC, targetTemp, Time.deltaTime * 340f);
                    _kilnBakeProgress = Mathf.MoveTowards(_kilnBakeProgress, 1f, Time.deltaTime / bakeDur);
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
                    _doughTransferT = Mathf.MoveTowards(_doughTransferT, 1f, Time.deltaTime / 0.85f);
                    _pestlePlunge = 0f;
                }
                if (SlottedItem != null && isPowder)
                {
                    SlottedItem.transform.localScale = Vector3.one * 1.48f;
                    // SlottedItem is parented under SlotAnchor (in the Mortar Bowl on left of Workbench_ZoneB).
                    // Phase 1: inside mortar bowl (0, 0, 0). Transfer: arcs into Ironclad Grinder top funnel on right!
                    // Phase 2: extrudes from Grinder's left brass nozzle onto the benchtop as a lead rod.
                    Vector3 bowlPos = new Vector3(0f, 0.005f, 0f);
                    Vector3 hopperPos = new Vector3(0.96f, 0.36f, 0.18f);
                    Vector3 nozzlePos = new Vector3(0.96f, 0.01f, -0.14f - _rollProgress * 0.18f);
                    Vector3 boardPos = _doughTransferT < 1f ? hopperPos : nozzlePos;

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
                else if (SlottedItem != null && SlottedItem.PartKind == RawPartKind.UnfiredLeadRod)
                {
                    SlottedItem.transform.localScale = Vector3.one;
                    SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, new Vector3(0.96f, -0.170f, -0.36f), Time.deltaTime * 14f);
                }
                if (DiegeticBoardRoot != null)
                {
                    // Hide the empty static catch tray while the filled UnfiredLeadRod ceramic tray is sitting in its exact spot!
                    bool showEmptyCatch = SlottedItem == null || SlottedItem.PartKind != RawPartKind.UnfiredLeadRod;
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
                if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                    AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(_crankAngleDeg, 0f, 0f);
                if (SlottedItem != null && SlottedItem.Stage >= PencilStage.Sanded)
                {
                    Vector3 targetPos = !SlottedItem.IsTipSharpened ? new Vector3(-0.055f, 0.025f, 0f) : Vector3.zero;
                    SlottedItem.transform.localPosition = Vector3.Lerp(SlottedItem.transform.localPosition, targetPos, Time.deltaTime * 12f);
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
            if (Kind == StationKind.TrimAndSand && SlottedItem != null && SlottedItem.Stage < PencilStage.Sanded)
            {
                float zPush = _latheEngaged ? 0.036f : 0f;
                SlottedItem.transform.localPosition = Vector3.Lerp(
                    SlottedItem.transform.localPosition,
                    new Vector3(_sandSlideX, 0f, zPush),
                    Time.deltaTime * 16f);
                _latheEngaged = false;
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
                var outItem = SlottedItem;
                outItem.IsKneadingInBowl = false;
                outItem.IsLatheRounding = false;
                outItem.IsLivePainting = false;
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
                    gm.NotifyToast("Hộp Graphite #07 đang niêm phong băng đen: 'ÂN HẬN — ĐANG XỬ LÝ. ĐỪNG MỞ.'", new Color(0.95f, 0.45f, 0.30f));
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
                gm.NotifyToast("[Bột than chì ẩm #07]: Nỗi ân hận của chính bạn đang khóa bên trong! Đem nhào, nung lò & hoàn thiện cây bút #07!", new Color(0.88f, 0.72f, 0.98f));
                return pouch7;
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
                _mixMoisture = SlottedItem.WaterScoops > 0 ? 0.58f : 0.18f;
                SlottedItem.MixMoisture = _mixMoisture;
                bool addedClay = item.ClayScoops > 0 && item.GraphiteScoops == 0;
                Vector3 pourStartPos = item.transform.position;
                Quaternion pourStartRot = item.transform.rotation;
                int totalInBowl = SlottedItem.GraphiteScoops + SlottedItem.ClayScoops + SlottedItem.WaterScoops;
                Destroy(item.gameObject);
                PlayMortarPourAnimation(gm, pourStartPos, pourStartRot, addingWaterOnly, addedClay, totalInBowl, false);
                string whatAdded = addingWaterOnly ? "Gáo Nước" : (addedClay ? "Đất Sét" : "Than Chì");
                gm.NotifyToast($"Đang đổ {whatAdded} vào cối... ({SlottedItem.GraphiteScoops} Than + {SlottedItem.ClayScoops} Sét + {SlottedItem.WaterScoops} Nước)  |  [F / LMB] Nhào!", new Color(0.32f, 0.90f, 0.95f));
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
                        gm.Player?.EnterFocusMode(this);
                        gm.NotifyToast("Đã gắn tẩy xong! Giờ giữ [LMB] + Xoay chuột chuốt nhọn đầu bút!", new Color(0.32f, 0.94f, 0.60f));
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
            Vector3 preSlotWorldPos = item.transform.position;
            Quaternion preSlotWorldRot = item.transform.rotation;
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
                _mixMoisture = item.WaterScoops > 0 ? 0.58f : 0.18f;
                item.MixMoisture = _mixMoisture;
                _kneadHomogeneity = Mathf.Clamp01(item.MixHomogeneity);
                item.IsKneadingInBowl = true;
                item.LiveKneadSquish = 0.1f;
                item.RefreshVisuals();
                bool firstIsWater = item.WaterScoops > 0 && item.GraphiteScoops == 0 && item.ClayScoops == 0;
                bool firstIsClay = item.ClayScoops > 0 && item.GraphiteScoops == 0;
                int totalInBowl = item.GraphiteScoops + item.ClayScoops + item.WaterScoops;
                PlayMortarPourAnimation(gm, preSlotWorldPos, preSlotWorldRot, firstIsWater, firstIsClay, totalInBowl, true);
                gm.NotifyToast($"Đang đổ vào cối ({item.GraphiteScoops} Than + {item.ClayScoops} Sét + {item.WaterScoops} Nước)! Múc đủ Than, Đất Sét & 1 Gáo Nước rồi bấm [F / LMB] nhào!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.LeadKiln && item.PartKind == RawPartKind.UnfiredLeadRod)
            {
                // 1) Tray slides in -> 2) Door closes immediately -> 3) Zoom straight onto the 2 knobs to set Temp & Time!
                _kilnDoorClosed = true;
                _kilnAutoBaking = false;
                _kilnBakeProgress = 0f;
                _kilnOverheat = 0f;
                _kilnDoneBellPlayed = false;
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Đã bỏ khay & đóng cửa lò! Vặn 2 NÚM chỉnh Nhiệt Độ & Thời Gian rồi bấm nút BẬT LÒ [Click / Space]!", new Color(0.98f, 0.80f, 0.34f));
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
                item.ResetPaintCanvas();
                item.RefreshVisuals();
                _brushSweepX = -0.10f;
                gm.Player?.EnterFocusMode(this);
                gm.NotifyToast($"Trạm 5 (Sơn {PencilItem.GetColorName(_selectedPaint)}): [F/Scroll] đổi màu | Giữ [Chuột trái] + Quét cọ tô trực tiếp lên thân bút!", new Color(0.95f, 0.84f, 0.34f));
            }
            else if (Kind == StationKind.ViseAndGroove)
            {
                if (!item.WoodPropsInitialized)
                    item.InitializeWoodPropertiesForDay(gm.Profile.Day);
                _viseClamped = true;
                item.WoodGrainAngleDeg = 0f;
                item.LiveViseYawOffset = 0f;
                item.RefreshVisuals();
                if (item.Stage == PencilStage.RawBlock)
                    gm.Player?.EnterFocusMode(this);
                gm.NotifyToast("Đã kẹp gỗ tự động: Giữ [Chuột trái] để đục hết thanh gỗ! ([Esc] thoát)", new Color(0.55f, 0.92f, 0.62f));
            }
            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);

            if (Kind == StationKind.InspectionTray)
            {
                if (item.Stage == PencilStage.Painted)
                {
                    gm.NotifyToast("Đã đặt bút lên Bàn 6! Lấy [Bộ Tẩy & Vòng Đồng] bấm [E] gắn vào trước rồi chuốt nhọn!", new Color(0.96f, 0.84f, 0.34f));
                }
                else if (!item.IsTipSharpened && (item.Stage >= PencilStage.Completed || (item.Stage == PencilStage.Sanded && item.Color == PencilColor.Natural)))
                {
                    gm.Player?.EnterFocusMode(this);
                    gm.NotifyToast("Bàn 6: Giữ [LMB] + Xoay chuột/[A-D] quay tay chuốt nhọn đầu bút!", new Color(0.96f, 0.84f, 0.34f));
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
            _knifePosX = 0.13f;
            _knifePosZ = 0f;
            _knifeDir = -1f;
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

            // Simple satisfying hold-LMB auto-carve: blade sweeps cleanly back & forth along entire wood billet
            float sweepSpeed = 0.21f;
            float prevKnifeX = _knifePosX;
            _knifePosX += _knifeDir * sweepSpeed * dt;
            if (_knifePosX <= -0.135f)
            {
                _knifePosX = -0.135f;
                _knifeDir = 1f;
            }
            else if (_knifePosX >= 0.135f)
            {
                _knifePosX = 0.135f;
                _knifeDir = -1f;
            }
            float stepDist = Mathf.Abs(_knifePosX - prevKnifeX);
            _knifePosZ = 0f;
            _bladeAngleDeg = 0f;
            _bladeSpeed = sweepSpeed;
            _bladeStuck = false;
            _bladeVibration = 0.16f;

            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
            {
                float currentDepth = Mathf.Min(1f, SlottedItem.SegDepth[hoverSeg]);
                float plungeZ = _baseToolLocalPos.z + currentDepth * 0.005f + _pressure * 0.004f;
                float vibY = Mathf.Sin(Time.time * 64f) * 0.0005f;
                AnimatedLeverOrHead.localPosition = new Vector3(_baseToolLocalPos.x + _knifePosX, _baseToolLocalPos.y + vibY, plungeZ);
                AnimatedLeverOrHead.localRotation = _baseToolLocalRot * Quaternion.Euler(0f, 0f, _knifeDir * 4f);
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
                Color chipCol = SlottedItem.WoodMoisture > 0.62f ? new Color(0.65f, 0.48f, 0.28f) : new Color(0.86f, 0.68f, 0.42f);
                EmitColoredParticles(chipCol, 2);
                gm.Player?.AddCameraImpulse(0.0018f);

                if (_curlAccum >= 0.20f)
                {
                    _curlAccum = 0f;
                    SpawnWoodCurlNearKnife();
                }
            }

            if (SlottedItem.IsWoodRuined) return;

            deepCount = 0;
            for (int i = 0; i < PencilItem.CarveSegCount; i++)
                if (SlottedItem.SegDepth[i] >= 0.80f) deepCount++;
            _groovePassesDone = Mathf.Clamp(Mathf.FloorToInt((deepCount / 20f) * 3f), 0, 3);

            if (deepCount >= PencilItem.CarveSegCount - 1)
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
            _viseClamped = false;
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

            // Phase 1: Knead scooped graphite + clay + water smoothly into dough
            if (_bakeryStage == 0)
            {
                _mixMoisture = SlottedItem.WaterScoops > 0 ? 0.58f : 0.18f;
                SlottedItem.MixMoisture = _mixMoisture;

                if (SlottedItem.WaterScoops <= 0)
                {
                    SetWarning("BỘT QUÁ KHÔ — Bấm [Esc] ra múc 1 GÁO NƯỚC từ Thùng Gỗ [E] đổ vào cối trước khi nhào!", 0.5f);
                    if (lmbDown)
                        gm.NotifyToast("Bột quá khô không thể nhào dẻo! Hãy múc 1 Gáo Nước từ Thùng Nước Gỗ [E] đổ vào cối.", new Color(0.45f, 0.86f, 0.98f));
                    return;
                }
                if (SlottedItem.GraphiteScoops + SlottedItem.ClayScoops <= 0)
                {
                    SetWarning("Cối mới chỉ có nước — Bấm [Esc] múc Bột Than Chì & Đất Sét đổ vào cối!", 0.5f);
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
                    gm.NotifyToast("Đang đổ khối bột sang thớt cán! Giữ [LMB] + Đẩy LÊN / Kéo XUỐNG để cán thành sợi chì!", new Color(0.32f, 0.90f, 0.58f));
                    return;
                }

                if (lmbHeld)
                {
                    float swirl = Mathf.Clamp(md.magnitude, 0f, 34f);
                    if (swirl < 0.45f)
                    {
                        _pestlePlunge = Mathf.MoveTowards(_pestlePlunge, 0.25f, dt * 6f);
                        SetWarning("Di chuột XOAY TRÒN trong khi giữ [Chuột trái] để nhào bột!", 0.4f);
                    }
                    else
                    {
                        // Decrement angle so pestle orbits CLOCKWISE (+X -> -Z -> -X -> +Z) when viewed from above!
                        _pestleAngle -= Mathf.Min(swirl * 0.14f, 7.5f * dt);
                        _pestlePlunge = 0.55f + Mathf.Abs(Mathf.Sin(_pestleAngle * 1.3f)) * 0.45f;
                        float kneadStep = Mathf.Min(swirl * 0.00022f, 0.30f * dt);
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
                            _doughTransferT = 0f;
                            _doughLandedFxPlayed = false;
                            _rollProgress = 0f;
                            _rollPinOffsetZ = 0f;
                            _rollDropT = 0f;
                            SlottedItem.IsRollingOnBoard = true;
                            PencilRoomAudio.Instance?.PlayConfirmSpace();
                            gm.Player?.AddCameraImpulse(0.006f);
                            gm.TriggerImpactStamp("BỘT NHUYỄN! ĐỔ VÀO MÁY ĐÙN", new Color(0.35f, 0.90f, 0.58f), true);
                            gm.NotifyToast("Đang đổ khối bột vào phễu máy Ironclad Grinder... Giữ [LMB] + Xoay chuột quay tay quay để đùn thanh chì!", new Color(0.95f, 0.84f, 0.34f));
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

            // Phase 2: Crank the Ironclad Grinder — hold LMB (or RMB) + swirl mouse in circles to extrude unfired lead rod!
            if (spaceDown && _rollProgress >= 0.70f)
            {
                CompleteKneadIntoUnfiredRod(gm, player);
                return;
            }

            if (lmbHeld || rmbHeld)
            {
                float swirl = Mathf.Clamp(md.magnitude, 0f, 36f);
                if (swirl < 0.40f)
                {
                    SetWarning("Giữ [Chuột trái] + Xoay chuột vòng tròn để quay tay quay máy đùn chì!", 0.4f);
                }
                else
                {
                    _rollPinPhase += Mathf.Min(swirl * 0.16f, 8.5f * dt);
                    _crankAngleDeg += Mathf.Min(swirl * 12f, 420f * dt);
                    float extrudeStep = Mathf.Min(swirl * 0.00024f, 0.28f * dt);
                    _rollProgress = Mathf.Clamp01(_rollProgress + extrudeStep);
                    SlottedItem.LiveRollStretch = _rollProgress;
                    SlottedItem.LiveKneadSquish = 0.25f + Mathf.Abs(Mathf.Sin(_rollPinPhase)) * 0.35f;
                    SlottedItem.RefreshVisuals();

                    if (Random.value < 0.32f)
                    {
                        PencilRoomAudio.Instance?.PlayMixSquish(0.45f);
                        EmitColoredParticles(new Color(0.22f, 0.22f, 0.25f), 2);
                    }
                    if (gm.Player != null && Random.value < 0.16f) gm.Player.AddCameraImpulse(0.0014f);

                    if (_rollProgress >= 1.0f)
                        CompleteKneadIntoUnfiredRod(gm, player);
                }
            }
            else
            {
                SlottedItem.LiveKneadSquish = Mathf.MoveTowards(SlottedItem.LiveKneadSquish, 0.05f, dt * 4f);
                SlottedItem.RefreshVisuals();
            }
        }

        private void CompleteKneadIntoUnfiredRod(PencilRoomGameManager gm, PlayerController player)
        {
            int gScoops = SlottedItem.GraphiteScoops;
            int cScoops = SlottedItem.ClayScoops;
            SlottedItem.IsKneadingInBowl = false;
            SlottedItem.IsRollingOnBoard = false;
            SlottedItem.LiveRollStretch = 0f;
            SlottedItem.PartKind = RawPartKind.UnfiredLeadRod;
            SlottedItem.GraphiteScoops = gScoops;
            SlottedItem.ClayScoops = cScoops;
            SlottedItem.RemainingLeads = 1;
            SlottedItem.BakeOutcome = LeadBakeOutcome.Raw;
            if (gScoops == 1 && cScoops == 2) SlottedItem.Grade = GraphiteGrade.HB;
            else if (gScoops == 2 && cScoops == 1) SlottedItem.Grade = GraphiteGrade.B2;
            else if (gScoops == 3 && cScoops == 1) SlottedItem.Grade = GraphiteGrade.B4;
            else SlottedItem.Grade = gScoops <= 1 ? GraphiteGrade.HB : (gScoops == 2 ? GraphiteGrade.B2 : GraphiteGrade.B4);
            SlottedItem.MixMoisture = 0.56f;
            SlottedItem.MixHomogeneity = 1f;
            SlottedItem.LeadBurnedOrCracked = false;
            SlottedItem.IsLeadBrittle = false;
            SlottedItem.CutLengthRatio = 0.80f;
            SlottedItem.RefreshVisuals();

            PencilRoomAudio.Instance?.PlayConfirmSpace();
            gm.Player?.AddCameraImpulse(0.010f);
            player?.ExitFocusMode();
            gm.TriggerImpactStamp($"ĐÙN XONG 1 THANH CHÌ ({gScoops} THAN / {cScoops} SÉT)!", new Color(0.32f, 0.88f, 0.94f), true);
            gm.NotifyToast($"Đã đùn xong 1 Thanh Chì Sống nằm trong Khay Gốm ({gScoops} Than + {cScoops} Đất Sét)! Bấm [E] cầm 2 tay mang đi Nung Lò (hoặc đặt lên bất kỳ mặt bàn nào)!", new Color(0.32f, 0.92f, 0.62f));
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
            _kilnDoorClosed = false;
            _kilnPower = 0.0f;
            int gScoops = SlottedItem.GraphiteScoops;
            int cScoops = SlottedItem.ClayScoops;
            bool ratioHB = gScoops == 1 && cScoops == 2;
            bool ratio2B = gScoops == 2 && cScoops == 1;
            bool ratio4B = gScoops == 3 && cScoops == 1;
            int targetHeat = ratioHB ? 3 : (ratio2B ? 2 : 1);
            int targetTime = ratioHB ? 3 : (ratio2B ? 2 : 1);
            bool ratioValid = ratioHB || ratio2B || ratio4B;
            bool formulaValid = ratioValid && _kilnHeatLevel == targetHeat && _kilnTimeLevel == targetTime;

            LeadBakeOutcome outcome;
            if (formulaValid) outcome = LeadBakeOutcome.Ideal;
            else if (_kilnHeatLevel > targetHeat || _kilnTimeLevel > targetTime) outcome = LeadBakeOutcome.Overbaked;
            else outcome = LeadBakeOutcome.Underbaked;

            SlottedItem.PartKind = RawPartKind.GraphiteRod;
            SlottedItem.BakeOutcome = outcome;
            SlottedItem.RemainingLeads = Mathf.Max(1, SlottedItem.RemainingLeads);
            SlottedItem.IsLeadBrittle = !formulaValid;
            SlottedItem.LeadBurnedOrCracked = !formulaValid;
            if (ratioHB) SlottedItem.Grade = GraphiteGrade.HB;
            else if (ratio2B) SlottedItem.Grade = GraphiteGrade.B2;
            else if (ratio4B) SlottedItem.Grade = GraphiteGrade.B4;
            SlottedItem.CutLengthRatio = formulaValid ? 0.80f : 0.65f;
            SlottedItem.RefreshVisuals();

            _kilnExtractActive = true;
            _kilnTraySlideT = 0f;
            _kilnExtractIdeal = formulaValid;

            PencilRoomAudio.Instance?.PlayPressClank();
            gm.Player?.AddCameraImpulse(0.010f);
            if (outcome == LeadBakeOutcome.Overbaked)
                EmitColoredParticles(new Color(0.10f, 0.10f, 0.12f), 18); // Light black burnt smoke puff!
            else
                EmitColoredParticles(new Color(0.86f, 0.88f, 0.92f), 10);

            if (outcome == LeadBakeOutcome.Ideal)
                gm.TriggerImpactStamp($"CHÌ {SlottedItem.Grade} CHÍN CHUẨN! (KHAY 4 SỢI)", new Color(0.32f, 0.94f, 0.58f), true);
            else if (outcome == LeadBakeOutcome.Underbaked)
                gm.TriggerImpactStamp("CHÌ BỞ XÁM XỈN — THIẾU NHIỆT / THIẾU GIỜ!", new Color(0.95f, 0.62f, 0.26f), false, true);
            else
                gm.TriggerImpactStamp("CHÌ CHÁY KHÉT — QUÁ NHIỆT / QUÁ GIỜ!", new Color(0.95f, 0.28f, 0.22f), false, true);
            if (gm.Profile.Day == 3)
                gm.TriggerDay3KilnWarning();
            else
                gm.NotifyToast("Đang mở cửa trượt lõi chì ra ngoài và xì hơi hạ nhiệt...", new Color(0.95f, 0.84f, 0.34f));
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

            _latheEngaged = true;
            // High-RPM lathe spin on both sanding drum & pencil workpiece!
            if (AnimatedLeverOrHead != null)
                AnimatedLeverOrHead.Rotate(1800f * dt, 0f, 0f, Space.Self);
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

            if (!SlottedItem.IsLivePainting)
            {
                SlottedItem.IsLivePainting = true;
                SlottedItem.ResetPaintCanvas();
                SlottedItem.RefreshVisuals();
            }

            // [Scroll] cycles paint color cleanly too!
            if (!lmbHeld && Mathf.Abs(scrollSteps) > 0.1f)
            {
                CyclePaintColor(gm, scrollSteps > 0 ? 1 : -1);
                return;
            }

            // Real stroke-by-stroke painting: brush paints color DIRECTLY onto the pencil barrel where the bristles touch!
            float prevBrushX = _brushSweepX;
            _brushSweepX = Mathf.Clamp(_brushSweepX + md.x * 0.0011f, -0.135f, 0.135f);
            float brushTravel = Mathf.Abs(_brushSweepX - prevBrushX);

            // Allow rotating pencil manually with [A/D] or slowly auto-rotating while brushing!
            if (Mathf.Abs(rotateAxis) > 0.05f)
            {
                _rollAngleDeg = (_rollAngleDeg + rotateAxis * 180f * dt + 360f) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
                SlottedItem.RefreshVisuals();
            }

            if (lmbDown)
            {
                if (gm.Profile.PaintStock <= 0) gm.Profile.PaintStock = 99;
                _dipAnimTimer = 0.20f;
                PencilRoomAudio.Instance?.PlayPaintDip();
                EmitColoredParticles(PencilItem.GetUnityColor(_selectedPaint), 5);
            }

            if (!lmbHeld || gm.Profile.PaintStock <= 0)
            {
                if (AnimatedLeverOrHead != null && _dipAnimTimer <= 0f && player != null && player.IsFocusMode)
                    AnimatedLeverOrHead.localPosition = Vector3.Lerp(AnimatedLeverOrHead.localPosition, new Vector3(_brushSweepX, 0.135f, 0.08f), dt * 14f);
                return;
            }

            // Gently turn pencil while actively brushing so 3-4 strokes coat the whole 360° barrel cleanly
            if (brushTravel > 0.0003f)
            {
                _rollAngleDeg = (_rollAngleDeg + 135f * dt) % 360f;
                SlottedItem.VisualRollAngleDeg = _rollAngleDeg;
            }

            float u01 = Mathf.InverseLerp(-0.135f, 0.135f, _brushSweepX);
            SlottedItem.PaintBrushAt(u01, _rollAngleDeg, PencilItem.GetUnityColor(_selectedPaint));
            _paintLoad = SlottedItem.LivePaintCoverage01;
            _workProgress = _paintLoad;

            if (AnimatedLeverOrHead != null && _dipAnimTimer <= 0f)
            {
                AnimatedLeverOrHead.localPosition = Vector3.Lerp(
                    AnimatedLeverOrHead.localPosition,
                    new Vector3(_brushSweepX, 0.106f, 0.08f),
                    dt * 20f);
            }

            if (brushTravel > 0.0005f)
                EmitColoredParticles(PencilItem.GetUnityColor(_selectedPaint), 2);

            SlottedItem.Color = _selectedPaint;
            SlottedItem.LivePaintFill = _paintLoad;
            SlottedItem.RefreshVisuals();

            if (_paintLoad >= 0.90f || (spaceDown && _paintLoad >= 0.80f))
                FinalizePaintStep(gm, player);
        }

        private void FinalizePaintStep(PencilRoomGameManager gm, PlayerController player)
        {
            if (gm.Profile.PaintStock <= 0) return;
            gm.Profile.PaintStock--;
            SlottedItem.IsLivePainting = false;
            player?.ExitFocusMode();

            if (AnimatedLeverOrHead != null && _capturedToolOrigin)
                AnimatedLeverOrHead.localPosition = new Vector3(GetPotOffsetX(_selectedPaint), _baseToolLocalPos.y, _baseToolLocalPos.z);

            SlottedItem.Color = _selectedPaint;
            SlottedItem.Stage = PencilStage.Painted;
            SlottedItem.LivePaintFill = 1f;
            SlottedItem.Quality.PaintSmudged = false;
            SlottedItem.Quality.PaintCoverage = 15;
            PencilRoomAudio.Instance?.PlayPaintShine();
            gm.TriggerImpactStamp("SƠN BÓNG MỊN!", new Color(0.32f, 0.95f, 0.62f), true);
            gm.NotifyToast($"Đã sơn {PencilItem.GetColorName(_selectedPaint)} bóng đều! Bấm [E] mang sang Bàn 6 (Gắn Tẩy & Chuốt Nhọn).", new Color(0.32f, 0.95f, 0.62f));

            SlottedItem.RefreshVisuals();
            if (gm.Profile.Day == 4)
                gm.TriggerDay4ArtistReflex();
            else if (gm.Profile.Day >= 3 || _selectedPaint == PencilColor.Red)
                gm.TriggerMemoryReaction(_selectedPaint, false);
        }

        private void StepInspectionSharpener(
            PencilRoomGameManager gm, PlayerController player, Vector2 md, float scrollSteps,
            float rotateAxis, bool lmbHeld, bool lmbDown, float dt)
        {
            if (SlottedItem == null || SlottedItem.PartKind != RawPartKind.PencilWorkpiece) return;
            if (SlottedItem.Stage == PencilStage.Painted)
            {
                if (lmbDown)
                    gm.NotifyToast("Gắn [Bộ Tẩy & Vòng Đồng] bằng [E] trước khi chuốt nhọn!", new Color(0.96f, 0.78f, 0.28f));
                return;
            }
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

        private void PlayMortarPourAnimation(
            PencilRoomGameManager gm, Vector3 startWorldPos, Quaternion startWorldRot,
            bool isWater, bool isClay, int newTotalScoops, bool isFirstPour)
        {
            if (SlotAnchor == null) return;

            // 1. Spawn temporary pouring ladle/scoop prop at player's hand position so it doesn't vanish instantly!
            var pourRoot = new GameObject("_TempMortarPourTool");
            pourRoot.transform.SetParent(SlotAnchor, false);
            pourRoot.transform.position = startWorldPos;
            pourRoot.transform.rotation = startWorldRot;

            GameObject prefab = isWater ? gm?.WaterLadlePrefab : gm?.GraphiteScoopPrefab;
            if (prefab != null)
            {
                var vis = Instantiate(prefab, pourRoot.transform);
                vis.transform.localPosition = Vector3.zero;
                vis.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                vis.transform.localScale = Vector3.one * 0.16f;
                foreach (var c in vis.GetComponentsInChildren<Collider>(true)) Destroy(c);
            }

            // Contents inside scoop/ladle that shrink empty while pouring
            var contents = GameObject.CreatePrimitive(isWater ? PrimitiveType.Cylinder : PrimitiveType.Sphere);
            contents.name = "PourContents";
            Destroy(contents.GetComponent<Collider>());
            contents.transform.SetParent(pourRoot.transform, false);
            contents.transform.localPosition = isWater ? new Vector3(0f, 0.020f, 0.055f) : new Vector3(0f, 0.012f, 0.045f);
            contents.transform.localScale = isWater ? new Vector3(0.085f, 0.005f, 0.085f) : new Vector3(0.068f, 0.036f, 0.095f);
            Color streamCol = isWater
                ? new Color(0.58f, 0.88f, 0.98f, 0.82f)
                : (isClay ? new Color(0.847f, 0.831f, 0.784f, 0.94f) : new Color(0.13f, 0.13f, 0.15f, 0.95f));
            var cMat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
            if (cMat.HasProperty("_BaseColor")) cMat.SetColor("_BaseColor", streamCol);
            if (cMat.HasProperty("_Smoothness")) cMat.SetFloat("_Smoothness", isWater ? 0.90f : 0.08f);
            contents.GetComponent<Renderer>().sharedMaterial = cMat;

            // 2. Attach PourPoint right at the front lip with custom stream ParticleSystem (water stream vs dragged powder)
            var pourPt = new GameObject("PourPoint");
            pourPt.transform.SetParent(pourRoot.transform, false);
            pourPt.transform.localPosition = new Vector3(0f, 0.012f, 0.125f);
            pourPt.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var streamPs = pourPt.AddComponent<ParticleSystem>();
            streamPs.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var sm = streamPs.main;
            sm.playOnAwake = false;
            sm.loop = true;
            sm.simulationSpace = ParticleSystemSimulationSpace.World;
            sm.startLifetime = isWater ? 0.36f : 0.62f;
            sm.startSpeed = isWater ? 0.55f : 0.18f;
            sm.startSize = isWater ? new ParticleSystem.MinMaxCurve(0.008f, 0.014f) : new ParticleSystem.MinMaxCurve(0.010f, 0.020f);
            sm.gravityModifier = isWater ? 1.65f : 0.55f;
            sm.startColor = streamCol;
            var sh = streamPs.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = isWater ? 6f : 16f;
            sh.radius = isWater ? 0.008f : 0.018f;
            var em = streamPs.emission;
            em.enabled = true;
            em.rateOverTime = isWater ? 95f : 72f;
            if (!isWater)
            {
                // Gentle air drag on falling fine graphite/clay powder
                var lim = streamPs.limitVelocityOverLifetime;
                lim.enabled = true;
                lim.dampen = 0.28f;
                lim.limit = 0.65f;
            }
            var pr = pourPt.GetComponent<ParticleSystemRenderer>();
            if (pr != null)
            {
                var pMat = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit"));
                if (pMat.HasProperty("_BaseColor")) pMat.SetColor("_BaseColor", streamCol);
                if (pMat.HasProperty("_Color")) pMat.SetColor("_Color", streamCol);
                pr.sharedMaterial = pMat;
            }

            // Prepare mortar dough rising scale (smooth 0.5s rise instead of instant 100% pop)
            var doughTr = SlottedItem != null ? SlottedItem.DoughVisualTransform : null;
            float fill01 = Mathf.Clamp01(0.42f + newTotalScoops * 0.145f);
            Vector3 targetDoughScale = new Vector3(fill01, fill01, fill01);
            if (doughTr != null && isFirstPour)
                doughTr.localScale = new Vector3(0.32f, 0.08f, 0.32f);

            // 3. DOTween Choreography (0.15s move -> 0.42s tilt 70° + stream at >35° + wrist flick -> 0.18s retract)
            Vector3 startLocalPos = pourRoot.transform.localPosition;
            Vector3 overMortarPos = new Vector3(0.05f, 0.23f, -0.09f);
            pourRoot.transform.DOLocalMove(overMortarPos, 0.15f).SetEase(TweenEase.OutCubic);
            pourRoot.transform.DOLocalRotate(new Vector3(12f, 0f, 0f), 0.14f).SetEase(TweenEase.OutCubic).OnComplete(() =>
            {
                if (pourRoot == null) return;
                // Tilt to 70° over 0.36s; halfway through (~0.14s, crossing 35°) trigger stream, splash, audio, camera shake & dough rise!
                pourRoot.transform.DOLocalRotate(new Vector3(70f, 0f, -10f), 0.36f).SetEase(TweenEase.InOutQuad).OnComplete(() =>
                {
                    if (pourRoot == null) return;
                    // Quick wrist shake at end of pour to flick off last grains/drops
                    pourRoot.transform.DOLocalRotate(new Vector3(82f, 0f, -14f), 0.06f).SetEase(TweenEase.OutCubic).OnComplete(() =>
                    {
                        if (pourRoot == null) return;
                        pourRoot.transform.DOLocalRotate(new Vector3(60f, 0f, -6f), 0.06f).SetEase(TweenEase.InOutQuad).OnComplete(() =>
                        {
                            if (streamPs != null) streamPs.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                            if (pourRoot == null) return;
                            pourRoot.transform.DOLocalMove(startLocalPos, 0.18f).SetEase(TweenEase.InCubic);
                            pourRoot.transform.DOLocalRotate(new Vector3(0f, 0f, 0f), 0.18f).SetEase(TweenEase.InCubic).OnComplete(() =>
                            {
                                if (pourRoot != null) Destroy(pourRoot);
                            });
                        });
                    });
                });

                // Trigger stream + splash + wet darkening + rising dough + audio + micro camera shake at tilt > 35° (delay 0.12s)
                contents.transform.DOScale(Vector3.zero, 0.30f).SetDelay(0.12f).SetEase(TweenEase.InOutQuad);
                pourPt.transform.DOScale(Vector3.one, 0.01f).SetDelay(0.12f).OnComplete(() =>
                {
                    if (streamPs != null) streamPs.Play();
                    PencilRoomAudio.Instance?.PlayMixSquish(isWater ? 0.92f : 0.36f);
                    if (Camera.main != null)
                        Camera.main.transform.DOShakePosition(0.18f, 0.005f);
                    if (DustParticles != null)
                    {
                        DustParticles.transform.localPosition = SlotAnchor.localPosition + Vector3.up * 0.03f;
                        EmitColoredParticles(isWater ? new Color(0.75f, 0.95f, 1.0f) : streamCol, isWater ? 14 : 11);
                    }
                    if (SlottedItem != null)
                    {
                        SlottedItem.RefreshVisuals();
                        var dTr = SlottedItem.DoughVisualTransform;
                        if (dTr != null)
                            dTr.DOScale(targetDoughScale, 0.50f).SetEase(TweenEase.OutCubic);
                    }
                });
            });
        }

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
                fb.Title = "ĐỤC RÃNH TỰ ĐỘNG";
                fb.VerbHint = "Giữ [Chuột trái] để tự đục hết thanh gỗ | [Space] Rút dao | [Esc] Thoát";
                fb.GaugeValue = _pressure;
                fb.PrimaryProgress = _workProgress;
                fb.SweetMin = 0.40f;
                fb.SweetMax = 0.70f;
                fb.DangerMin = 0.85f;
                fb.TrackDeviation = 0f;
                fb.ExtraAngleDeg = 0f;
                fb.IsInSweetSpot = true;
                fb.KnotAlert = inKnot;
                fb.ExtraWoodInfo = $"Tiến độ đục: {Mathf.RoundToInt(_workProgress * 100)}%";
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
                    int wSc = SlottedItem.WaterScoops;
                    fb.Title = $"PHA 1 — NHÀO CỐI ({gSc} THAN + {cSc} SÉT + {wSc} NƯỚC) — Mịn: {hPct}%";
                    fb.VerbHint = wSc <= 0
                        ? "THIẾU NƯỚC! Bấm [Esc] múc 1 Gáo Nước từ Thùng Gỗ [E] đổ vào cối"
                        : "Giữ [Chuột trái] + Xoay chuột để nhào bột | [Esc] Thoát để múc thêm";
                    fb.GaugeValue = _kneadHomogeneity;
                    fb.PrimaryProgress = _kneadHomogeneity;
                    fb.SweetMin = 0.85f;
                    fb.SweetMax = 1.00f;
                    fb.DangerMin = 1.00f;
                    fb.TrackDeviation = 0f;
                    fb.IsInSweetSpot = wSc > 0;
                    fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                        ? _liveWarning
                        : $"Đang nhào {gSc} Than + {cSc} Đất Sét + {wSc} Nước ({hPct}%) — Xong sẽ đổ vào máy đùn!";
                }
                else
                {
                    if (_doughTransferT < 1f)
                    {
                        fb.Title = "ĐANG ĐỔ KHỐI BỘT VÀO PHỄU MÁY IRONCLAD GRINDER...";
                        fb.VerbHint = "Chờ khối bột rơi vào phễu xong rồi giữ [LMB] + Xoay chuột quay tay quay!";
                        fb.GaugeValue = _doughTransferT;
                        fb.PrimaryProgress = _doughTransferT;
                        fb.SweetMin = 0f;
                        fb.SweetMax = 1f;
                        fb.DangerMin = 1f;
                        fb.IsInSweetSpot = true;
                        fb.StatusWarning = "Đang đổ bột vào phễu máy đùn...";
                    }
                    else
                    {
                        fb.Title = $"PHA 2 — QUAY MÁY ĐÙN THANH CHÌ ({SlottedItem.GraphiteScoops} THAN + {SlottedItem.ClayScoops} SÉT) — {rPct}%";
                        fb.VerbHint = "Giữ [Chuột trái] + Xoay chuột vòng tròn để quay tay quay đùn Thanh Chì Sống!";
                        fb.GaugeValue = _rollProgress;
                        fb.PrimaryProgress = _rollProgress;
                        fb.SweetMin = 0.85f;
                        fb.SweetMax = 1.00f;
                        fb.DangerMin = 1.0f;
                        fb.TrackDeviation = Mathf.Sin(_rollPinPhase) * 0.45f;
                        fb.IsInSweetSpot = true;
                        fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Đang quay máy đùn thanh chì... {rPct}%";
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
                fb.Active = true;
                fb.Mode = MiniMechanicMode.RotateSand360;
                fb.Title = $"TRẠM 4: TIỆN TRÒN THÂN BÚT ({roundedSegs}/16 ĐOẠN)";
                fb.VerbHint = "Giữ [Chuột trái] quay & áp vào trống mài + Di chuột Trái/Phải (hoặc [A/D]) bào tròn hết thân gỗ!";
                fb.PrimaryProgress = _workProgress;
                fb.GaugeValue = _workProgress;
                fb.SweetMin = 0.85f;
                fb.SweetMax = 1.00f;
                fb.DangerMin = 1.00f;
                fb.IsInSweetSpot = true;
                fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning)
                    ? _liveWarning
                    : $"Đã tiện tròn {roundedSegs}/16 đoạn thân gỗ";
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
            else if (Kind == StationKind.InspectionTray && SlottedItem.Stage >= PencilStage.Sanded && !SlottedItem.IsTipSharpened)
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
                else
                {
                    int shPct = Mathf.RoundToInt(SlottedItem.TipSharpness * 100f);
                    fb.Active = true;
                    fb.Mode = MiniMechanicMode.SharpenTip;
                    fb.Title = $"BÀN 6: CHUỐT NHỌN ĐẦU CHÌ ({shPct}%)";
                    fb.VerbHint = "Giữ [LMB] + Xoay chuột / [A-D] quay tay gọt | [Scroll] Lực đẩy 40–70% (Quá >85% gãy ngòi!)";
                    fb.PrimaryProgress = SlottedItem.TipSharpness;
                    fb.GaugeValue = _pressure;
                    fb.SweetMin = 0.40f;
                    fb.SweetMax = 0.70f;
                    fb.DangerMin = 0.85f;
                    fb.IsInSweetSpot = _pressure >= 0.40f && _pressure <= 0.70f;
                    fb.StatusWarning = !string.IsNullOrEmpty(_liveWarning) ? _liveWarning : $"Độ nhọn đầu bút: {shPct}% (Cần >= 85% để viết & giao)";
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
                    gm.NotifyToast("Bấm [E] múc 1 Gáo Nước từ Thùng Gỗ đổ vào Cối Trạm 2 để trộn ẩm bột!", new Color(0.45f, 0.88f, 0.98f));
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
                    if (_kilnAutoBaking)
                    {
                        gm.NotifyToast("Lò đang nung! Chờ nung xong rồi mới đổi mức nhiệt.", new Color(0.95f, 0.65f, 0.25f));
                        break;
                    }
                    if (IsKilnReadyToSet && player != null && !player.IsFocusMode)
                    {
                        player.EnterFocusMode(this);
                        break;
                    }
                    _kilnHeatLevel = (_kilnHeatLevel % 3) + 1;
                    _kilnTempC = _kilnHeatLevel == 1 ? 650f : (_kilnHeatLevel == 2 ? 850f : 1050f);
                    PencilRoomAudio.Instance?.PlayPressClank();
                    gm.Player?.AddCameraImpulse(0.005f);
                    string hLabel = _kilnHeatLevel == 1 ? "MỨC 1 (THẤP — 650°C)" : (_kilnHeatLevel == 2 ? "MỨC 2 (VỪA — 850°C)" : "MỨC 3 (CAO — 1050°C)");
                    gm.NotifyToast($"Đã chỉnh Lò Nung sang {hLabel}!", new Color(0.98f, 0.74f, 0.30f));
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
                StationKind.SupplyWater => "[E] Múc 1 Gáo Nước (Thùng nước gỗ)",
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
                    ? "Trạm 2: Cối Nhào & Máy Đùn Chì ([E] đổ Than Chì, Đất Sét & 1 Gáo Nước vào cối)"
                    : (SlottedItem.PartKind == RawPartKind.PowderPouch
                        ? (_bakeryStage == 0
                            ? $"[Cối: {SlottedItem.GraphiteScoops} Than + {SlottedItem.ClayScoops} Sét + {SlottedItem.WaterScoops} Nước] [E] Đổ thêm  |  [F / Giữ LMB] Nhào ({Mathf.RoundToInt(_kneadHomogeneity * 100)}%)"
                            : $"[Pha 2: Quay Máy Đùn {Mathf.RoundToInt(_rollProgress * 100)}%] Giữ [LMB] + Xoay chuột để đùn Thanh Chì Sống")
                        : $"[E] Lấy Khay Chì Sống ({SlottedItem.GraphiteScoops} Than / {SlottedItem.ClayScoops} Sét) bỏ vào [Lò Nung]"),
                StationKind.LeadKiln => SlottedItem == null
                    ? $"Lò Nung [Nhiệt: Mức {_kilnHeatLevel} ({(_kilnHeatLevel == 1 ? "Thấp" : (_kilnHeatLevel == 2 ? "Vừa" : "Cao"))}) | Thời gian: {(_kilnTimeLevel == 1 ? "Ngắn 3s" : (_kilnTimeLevel == 2 ? "Vừa 4s" : "Dài 6s"))}]  |  [F] Đổi Nhiệt  |  [R] Đổi Giờ  |  [E] Đặt chì"
                    : (SlottedItem.PartKind == RawPartKind.UnfiredLeadRod
                        ? (_kilnAutoBaking
                            ? $"Lò đang nung (Mức {_kilnHeatLevel}, {(_kilnTimeLevel == 1 ? "3s" : (_kilnTimeLevel == 2 ? "4s" : "6s"))})... {Mathf.RoundToInt(_kilnBakeProgress * 100)}%"
                            : "Khay chì đã trong lò — [F / LMB] Chỉnh 2 núm Nhiệt & Thời gian để bắt đầu nung | [E] Lấy khay ra")
                        : (SlottedItem.IsLeadBrittle
                            ? "[E] Lấy Ruột Chì Đã Nung (có vẻ hơi giòn/bở...)"
                            : $"[E] Lấy Ruột Chì {SlottedItem.Grade} Chuẩn mang sang Trạm 3")),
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
                    ? $"Trạm 5: Quét Sơn Thân Bút [{PencilItem.GetColorName(_selectedPaint)}] | [F / Scroll] Đổi màu"
                    : (SlottedItem.Stage == PencilStage.Sanded
                        ? $"[Giữ LMB + Quét ngang & A/D] Sơn {CountBits(_sectorMask & 0x3F)}/6 mặt ({Mathf.RoundToInt(_paintLoad * 100)}% / 60–85%) | [F] Đổi màu"
                        : "[E] Lấy bút đã sơn mang sang Bàn 6 (Gắn Tẩy & Chuốt Nhọn)"),
                StationKind.InspectionTray => SlottedItem == null
                    ? "Bàn 6: Gắn Tẩy, Chuốt Nhọn & Soi Chất Lượng ([E] đặt bút vào)"
                    : (!SlottedItem.IsTipSharpened && SlottedItem.Stage >= PencilStage.Sanded
                        ? $"[Giữ LMB + Xoay Chuột/A-D] Chuốt nhọn ({Mathf.RoundToInt(SlottedItem.TipSharpness * 100)}%) | [Scroll] Lực {Mathf.RoundToInt(_pressure * 100)}%"
                        : $"[E] Lấy bút: {SlottedItem.Quality.TotalScore}/100 (Hạng {SlottedItem.Quality.Grade}) — {SlottedItem.Quality.BuildDefectSummary()}"),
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
    }
}


