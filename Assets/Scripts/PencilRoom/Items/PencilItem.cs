using UnityEngine;

namespace ThePencilRoom
{
    public enum LeadBakeOutcome
    {
        Raw,
        Underbaked,
        Ideal,
        Overbaked
    }

    /// <summary>
    /// Physical Rigidbody workpiece in The Pencil Room (Raw Wood Block, Graphite Rod, Cedar Top Half,
    /// or full Assembled Pencil with Blender-authored beveled meshes, baked PBR textures, and 0-100 QualityReport).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PencilItem : MonoBehaviour
    {
        public RawPartKind PartKind = RawPartKind.PencilWorkpiece;
        public PencilStage Stage = PencilStage.RawBlock;
        public PencilColor Color = PencilColor.Natural;
        public GraphiteGrade Grade = GraphiteGrade.HB;
        public QualityReport Quality;

        public float CutLengthRatio = 1f; // 0..1 target ~0.80 when cut cleanly
        public float MixHomogeneity = 1f;   // 0..1 kneading smoothness
        public float MixMoisture = 0.55f;   // 0..1 water ratio during kneading
        public float GraphiteRatio = 0.60f; // ~0.60 HB, ~0.71 2B, ~0.81 4B
        public int GraphiteScoops = 1;      // Scooped from Supply_Graphite into mortar
        public int ClayScoops = 0;          // Scooped from Supply_Clay (white barrel) into mortar
        public int WaterScoops = 0;         // Scooped from Supply_Water (wooden bucket + copper ladle) into mortar
        public int RemainingLeads = 1;      // 1 extruded lead rod per grind (can hold up to 4 on tray)
        public LeadBakeOutcome BakeOutcome = LeadBakeOutcome.Raw;
        public bool IsLeadBrittle;          // True if wrong scoop ratio or wrong kiln heat/time -> snaps when fitted!
        public bool LeadBurnedOrCracked;    // True if kiln overheated or clay-mix cracked
        public float LiveKneadSquish;       // Live knead pulse while mixing inside mortar bowl
        public float LiveRollStretch;       // 0..1 rolling out from round dough ball -> slender lead rod
        public bool IsKneadingInBowl;       // Hides pouch wrapper & reveals deformable dough mesh
        public bool IsRollingOnBoard;       // Shifts dough onto pastry rolling board
        public readonly float[] GlueSegFill = new float[10]; // Per-segment 3D glue beads at Station 3
        public bool IsLatheRounding;        // Live 16-segment square-to-round wood lathe mesh at Station 4
        public readonly float[] LatheSegRound = new float[16]; // 0 = square block, 1 = rounded pencil barrel
        public bool IsLivePainting;         // Live stroke-by-stroke texture painting on clean UV barrel at Station 5
        public bool HasCustomPaintedTexture { get; private set; } // Preserves exact hand-painted colors/patterns after Station 5!
        public float LivePaintCoverage01 { get; private set; }
        public float TipSharpness;          // 0..1 physical sharpening at Station 6 (>=0.85 = usable, >=0.92 = needle-sharp!)
        public float SharpenedLengthLoss;   // 0..0.58 physical wood shaved off from the front (0 = 18.0cm, 0.58 = ~7.6cm stub!)
        public float TipSymmetry = 1f;      // 0..1 concentricity of the shaved cone (jerky/overspeed cranking chips collar!)
        public int TipSnapCount;            // Number of times the graphite point broke during sharpening
        public bool LeadTipSnapped;         // True if excessive force or overspeed snapped lead tip while sharpening
        public bool IsTipSharpened => TipSharpness >= 0.65f && !LeadTipSnapped;
        public bool IsSharpenedToStub => SharpenedLengthLoss >= 0.56f;
        public float CurrentLengthCm => Mathf.Lerp(18.0f, 7.6f, Mathf.Clamp01(SharpenedLengthLoss / 0.58f));
        public float GetCollarLocalX()
        {
            float shortenX = Mathf.Clamp(SharpenedLengthLoss, 0f, 0.58f) * 0.19f;
            if (TipSharpness < 0.02f)
                return Mathf.Min(0.075f, -0.148f + shortenX);
            float coneLen = Mathf.Lerp(0.006f, 0.056f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(TipSharpness / 0.92f)));
            return Mathf.Min(0.075f, -0.148f + coneLen + shortenX);
        }
        public float GetFrontTipLocalX()
        {
            float collarX = GetCollarLocalX();
            if (TipSharpness < 0.02f)
                return collarX;
            float coneLen = Mathf.Lerp(0.006f, 0.056f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(TipSharpness / 0.92f)));
            float woodTipX = collarX - coneLen;
            if (TipSharpness < 0.25f)
                return woodTipX;
            if (LeadTipSnapped)
                return woodTipX - 0.0045f;
            float leadLen = Mathf.Lerp(0.003f, 0.028f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1.0f, TipSharpness)));
            return woodTipX - leadLen;
        }
        public bool HasSecretText;
        public string SecretCarvedText = "";
        public bool IsReturnedEvidence;
        public string MemoryWhisper = "";
        public bool IsFromBox7;
        public bool IsAnomalyRed;
        public bool HasResidualMemory;

        public Rigidbody Rb { get; private set; }
        public bool IsClamped { get; set; }
        public bool IsTopWoodHalf => PartKind == RawPartKind.PencilWorkpiece && Stage == PencilStage.Grooved;

        public bool ShowLiveCrackScar;
        public float LiveGrooveProgress; // 0..1 visual depth/length feedback while grooving
        public float LiveGlueFill;       // 0..1 live glue amount preview
        public float LivePaintFill;      // 0..1 live paint coat preview
        public float VisualRollAngleDeg; // 0..360 rotation while sanding/painting

        public const int CarveSegCount = 20;
        public float[] SegDepth = new float[CarveSegCount];
        public float[] SegOffsetZ = new float[CarveSegCount];
        public bool[] SegSplintered = new bool[CarveSegCount];
        public int KnotSeg = -1;
        public int KnotSeg2 = -1;
        public int WeakSeg = -1;
        public bool Knot1Cleared = true;
        public bool Knot2Cleared = true;
        public bool IsWoodRuined;
        public float WoodGrainAngleDeg; // -16..+16 deg; 0 deg = aligned with groove cut
        public float WoodMoisture = 0.40f; // 0..1 (<0.25 dry/brittle, 0.25..0.60 ideal, >0.62 damp/sticky, >0.80 bad glue)
        public float WoodHardness = 1.0f;  // 0.80..1.38
        public bool WoodPropsInitialized;
        public float LiveViseYawOffset;

        public bool HasAnyCarvedSegments
        {
            get
            {
                for (int i = 0; i < CarveSegCount; i++)
                    if (SegDepth[i] > 0.02f) return true;
                return false;
            }
        }

        private Transform _baseWood;
        private Transform _grooveCut;
        private MeshFilter _carveMf;
        private MeshRenderer _carveMr;
        private MeshCollider _carveCol;
        private Mesh _carveMesh;
        private Vector3[] _carveVerts;
        private Vector2[] _carveUvs;
        private int[] _carveTris;
        private float[,] _heightGrid;
        private bool[,] _splinterGrid;
        private bool _carveGridInitialized;
        private bool _hasHeightGridEdits;
        private const int GridX = 120;
        private const int GridZ = 28;

        private Texture2D _runtimeWoodTex;
        private Color32[] _woodPixels;
        private Color32[] _woodBaseClean;
        private const int WoodTexW = 1024;
        private const int WoodTexH = 256;

        private Transform _guideLine;
        private Transform _knotMarker;
        private Transform _knotMarker2;
        private Transform _weakMarker;
        private Transform _knotWarningRing;
        private Transform _moisturePatch;
        private Transform _grainStreakA;
        private Transform _grainStreakB;
        private Transform _leadCore;
        private Transform _topWood;
        private Transform _glueBead;
        private Transform _glueRibbonTr;
        private Mesh _glueRibbonMesh;
        private Vector3[] _glueRibbonVerts;
        private readonly Transform[] _glueBeadSegs = new Transform[10];
        private readonly Transform[] _glueGuideSegs = new Transform[10];
        private Material _matGlueGuide;
        private Transform _paintCoat;
        private Transform _woodCone;
        private Transform _leadTip;
        private Transform _ferrule;
        private Transform _eraser;
        private Transform _visualRoot;
        private Transform _doughBlob;
        private Mesh _doughMesh;
        private Vector3[] _doughBaseDirs;
        private Vector3[] _doughVerts;
        private Transform _latheBody;
        private Mesh _latheMesh;
        private Vector3[] _latheVerts;
        private Transform _paintCanvasBarrel;
        private Mesh _paintCanvasMesh;
        private Vector3[] _paintCanvasVerts;
        private Vector2[] _paintCanvasUvs;
        private Texture2D _paintCanvasTex;
        private Color32[] _paintCanvasPixels;
        private bool[] _paintCanvasMask;
        private int _paintCanvasPaintedCount;
        private Material _matPaintCanvas;
        private Transform _procConeTr;
        private Mesh _procConeMesh;
        private Vector3[] _procConeVerts;
        private Material _matProcCone;
        private Transform _procLeadTr;
        private Mesh _procLeadMesh;
        private Vector3[] _procLeadVerts;
        private Material _matProcLead;
        private Material _matDough;
        private Material _matTrayLeads;
        private readonly GameObject[] _trayLeadRods = new GameObject[4];
        private GameObject _waterLadleVisual;
        private GameObject _clayPaddleVisual;
        private Transform _ladleWaterTr;
        private Material _matLadleWater;
        private bool _sloshInitialized;
        private Vector3 _sloshPrevPos;
        private Vector3 _sloshPrevVel;
        private Vector2 _sloshTilt;
        private Vector2 _sloshVel;
        private float _sloshAgitation;
        private Transform _mortarWaterPool;
        private Material _matMortarWater;
        private float _mortarSloshPhase;
        private float _mortarSloshAgitation;
        private float _lastMortarMixSeen;
        private Texture2D _doughTex;
        private Color32[] _doughTexPixels;
        private float _lastDoughTexMix = -1f;
        private float _lastDoughTexGraphite = -1f;
        private float _lastDoughTexWet = -1f;
        private TextMesh _secretLabel;

        private Material _matWood;
        private Material _matCedarMatch;
        private Material _matDarkGroove;
        private Material _matCrack;
        private Material _matKnotWarn;
        private Material _matWeakSpot;
        private Material _matMoisture;
        private Material _matGrainThread;
        private Material _matGlue;
        private Material _matBrass;
        private Material _matEraser;
        private Material _matGraphite;
        private Material _matPaintDynamic;
        private MaterialPropertyBlock _mpb;
        private RawPartKind _builtKind = (RawPartKind)(-1);

        private float _lastBumpSfxTime;

        private void LateUpdate()
        {
            // 1. Live mortar water slosh & ripple while swirling the pestle at Station 2 (glass-still when untouched!)
            if (_mortarWaterPool != null && _mortarWaterPool.gameObject.activeInHierarchy && _matMortarWater != null)
            {
                float dtM = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
                float mixDelta = Mathf.Abs(MixHomogeneity - _lastMortarMixSeen);
                _lastMortarMixSeen = MixHomogeneity;
                bool stirring = LiveKneadSquish > 0.04f || mixDelta > 0.0005f;
                float targetAg = stirring ? Mathf.Clamp01(0.45f + LiveKneadSquish * 0.75f + mixDelta * 35f) : 0f;
                _mortarSloshAgitation = Mathf.Lerp(_mortarSloshAgitation, targetAg, dtM * (stirring ? 10f : 3.2f));
                if (_mortarSloshAgitation < 0.004f) _mortarSloshAgitation = 0f;

                if (_mortarSloshAgitation > 0.001f)
                {
                    _mortarSloshPhase += dtM * (6.8f + _mortarSloshAgitation * 4.5f);
                    float sx = Mathf.Cos(_mortarSloshPhase) * 0.009f * _mortarSloshAgitation;
                    float sz = Mathf.Sin(_mortarSloshPhase) * 0.009f * _mortarSloshAgitation;
                    if (_matMortarWater.HasProperty("_Slosh"))
                        _matMortarWater.SetVector("_Slosh", new Vector4(sx, 0f, sz, _mortarSloshAgitation * 0.9f));
                }
                else if (_matMortarWater.HasProperty("_Slosh"))
                {
                    _matMortarWater.SetVector("_Slosh", Vector4.zero);
                }
            }

            // 2. Live inertial liquid slosh inside the held Copper Water Ladle
            if (_waterLadleVisual == null || !_waterLadleVisual.activeInHierarchy || _ladleWaterTr == null || _matLadleWater == null)
            {
                _sloshInitialized = false;
                return;
            }

            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
            Vector3 curPos = _ladleWaterTr.position;

            if (!_sloshInitialized)
            {
                _sloshPrevPos = curPos;
                _sloshPrevVel = Vector3.zero;
                _sloshInitialized = true;
            }

            Vector3 curVel = (curPos - _sloshPrevPos) / dt;
            Vector3 worldAcc = (curVel - _sloshPrevVel) / dt;
            // Clamp spikes (e.g. instant grab snap) so slosh stays physically natural inside the copper rim
            if (worldAcc.sqrMagnitude > 225f) worldAcc = worldAcc.normalized * 15f;
            _sloshPrevPos = curPos;
            _sloshPrevVel = Vector3.Lerp(_sloshPrevVel, curVel, Mathf.Clamp01(dt * 18f));

            // Project gravity + inertial acceleration into the ladle's local horizontal XZ plane
            Vector3 localDown = _ladleWaterTr.InverseTransformDirection(Vector3.down);
            Vector3 localAcc = _ladleWaterTr.InverseTransformDirection(worldAcc);
            Vector3 localVel = _ladleWaterTr.InverseTransformDirection(curVel);

            // Equilibrium tilt: water levels against gravity AND surges opposite to ladle acceleration & sway!
            float targetX = Mathf.Clamp(localDown.x * 0.022f - localAcc.x * 0.0024f - localVel.x * 0.0030f, -0.024f, 0.024f);
            float targetZ = Mathf.Clamp(localDown.z * 0.022f - localAcc.z * 0.0024f - localVel.z * 0.0030f, -0.024f, 0.024f);

            // 2D damped harmonic oscillator (authentic liquid wave inertia & settling!)
            const float stiffness = 52f;
            const float damping = 4.4f;
            _sloshVel.x += ((targetX - _sloshTilt.x) * stiffness - _sloshVel.x * damping) * dt;
            _sloshVel.y += ((targetZ - _sloshTilt.y) * stiffness - _sloshVel.y * damping) * dt;
            _sloshTilt.x = Mathf.Clamp(_sloshTilt.x + _sloshVel.x * dt, -0.026f, 0.026f);
            _sloshTilt.y = Mathf.Clamp(_sloshTilt.y + _sloshVel.y * dt, -0.026f, 0.026f);

            // Agitation excites capillary surface ripples & wet rim glint while moving, decaying smoothly to 0 when still
            float energy = Mathf.Clamp01(_sloshVel.magnitude * 6.5f + _sloshTilt.magnitude * 18f);
            _sloshAgitation = Mathf.Lerp(_sloshAgitation, energy, dt * (energy > _sloshAgitation ? 14f : 4.5f));
            if (_sloshAgitation < 0.004f) _sloshAgitation = 0f;

            if (_matLadleWater.HasProperty("_Slosh"))
                _matLadleWater.SetVector("_Slosh", new Vector4(_sloshTilt.x, 0f, _sloshTilt.y, _sloshAgitation));
        }

        private static Mesh CreateSubdividedHorizontalWaterMesh(float widthX, float depthZ, int segX, int segZ)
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

            var mesh = new Mesh { name = "LadleWaterSurfaceMesh" };
            mesh.vertices = verts;
            mesh.normals = norms;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateBounds();
            return mesh;
        }

        private void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            Rb.mass = PartKind == RawPartKind.GraphiteRod ? 0.08f : 0.16f;
            Rb.linearDamping = 1.6f;
            Rb.angularDamping = 2.0f;
            Rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;

            if (PartKind == RawPartKind.PencilWorkpiece && Quality.Intactness == 0)
            {
                Quality.Intactness = 10;
                Quality.Straightness = 14;
                Quality.CoreAlignment = 0;
                Quality.SurfaceSmoothness = 6;
                Quality.PaintCoverage = 0;
                Quality.LengthAccuracy = 6;
                Quality.FerruleAndEraser = 0;
                int day = PencilRoomGameManager.Instance != null ? PencilRoomGameManager.Instance.Profile.Day : 1;
                InitializeWoodPropertiesForDay(day);
            }

            EnsureVisualHierarchy();
            RefreshVisuals();
        }

        public void InitializeWoodPropertiesForDay(int day)
        {
            WoodPropsInitialized = true;
            IsWoodRuined = false;
            KnotSeg = -1;
            KnotSeg2 = -1;
            WeakSeg = -1;
            Knot1Cleared = true;
            Knot2Cleared = true;
            float maxGrain = Mathf.Lerp(7.5f, 15.5f, Mathf.Clamp01((day - 1) / 6f));
            WoodGrainAngleDeg = (Random.value > 0.5f ? 1f : -1f) * Random.Range(3.5f, maxGrain);
            WoodMoisture = day <= 1
                ? Random.Range(0.30f, 0.52f)
                : Mathf.Clamp(Random.Range(0.16f, 0.70f + (day - 1) * 0.03f), 0.14f, 0.88f);
            WoodHardness = Mathf.Clamp(Random.Range(0.86f, 1.05f + (day - 1) * 0.05f), 0.82f, 1.38f);
            if (_carveGridInitialized) RepaintWoodBaseDetails();
        }

        private void OnCollisionEnter(Collision col)
        {
            if (IsClamped) return;
            float speed = col.relativeVelocity.magnitude;
            if (speed < 1.2f) return;

            if (Time.unscaledTime - _lastBumpSfxTime > 0.12f)
            {
                _lastBumpSfxTime = Time.unscaledTime;
                PencilRoomAudio.Instance?.PlayWoodBump(Mathf.Clamp01(speed / 6f));
            }

            if (speed > 4.2f && PartKind == RawPartKind.PencilWorkpiece && Quality.Intactness > 2)
            {
                Quality.Intactness = Mathf.Max(2, Quality.Intactness - 3);
                if (speed > 6.5f)
                {
                    Quality.WoodCracked = true;
                    PencilRoomGameManager.Instance?.NotifyToast("RƠI MẠNH! Thanh gỗ bị nứt nhẹ (-3 Nguyên vẹn)", new Color(0.95f, 0.45f, 0.30f));
                }
            }
        }

        public void EnsureVisualHierarchy()
        {
            var existing = transform.Find("VisualRoot");
            if (existing != null)
            {
                if (_builtKind == PartKind)
                {
                    BindChildRefs();
                    return;
                }
                DestroyImmediate(existing.gameObject);
            }
            _builtKind = PartKind;
            if (Rb != null) Rb.mass = PartKind == RawPartKind.GraphiteRod ? 0.08f : 0.16f;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            var cedarTex = Resources.Load<Texture2D>("Art/T_CedarWood_Base");
            var cedarNrm = Resources.Load<Texture2D>("Art/T_CedarWood_Normal");
            var cedarMask = Resources.Load<Texture2D>("Art/T_CedarWood_Mask");
            _matWood = CreateMat(cedarTex != null ? new Color(0.98f, 0.94f, 0.88f) : new Color(0.76f, 0.56f, 0.36f), 0.24f, 0f, cedarTex, cedarNrm, 0.90f, cedarMask);
            _matDarkGroove = CreateMat(cedarTex != null ? new Color(0.62f, 0.45f, 0.32f) : new Color(0.46f, 0.29f, 0.16f), 0.16f, 0f, cedarTex, cedarNrm, 0.95f, cedarMask);
            _matCrack = CreateMat(new Color(0.28f, 0.11f, 0.09f), 0.10f);
            _matKnotWarn = CreateMat(new Color(0.95f, 0.62f, 0.14f), 0.35f);
            _matWeakSpot = CreateMat(new Color(0.88f, 0.74f, 0.52f), 0.18f);
            _matMoisture = CreateMat(new Color(0.28f, 0.32f, 0.30f), 0.72f);
            _matGrainThread = CreateMat(new Color(0.55f, 0.38f, 0.22f), 0.18f);
            _matGlue = CreateAmberGlueMat(true, 0.85f);
            _matBrass = CreateMat(new Color(0.64f, 0.68f, 0.72f), 0.75f, 0.85f);
            _matEraser = CreateMat(new Color(0.79f, 0.48f, 0.42f), 0.22f);
            _matGraphite = CreateMat(new Color(0.16f, 0.17f, 0.18f), 0.52f, 0.30f);
            _matPaintDynamic = CreateMat(new Color(0.61f, 0.41f, 0.25f), 0.38f, 0.05f);

            var root = new GameObject("VisualRoot").transform;
            root.SetParent(transform, false);
            // Chuẩn hóa chiều dài bút chì / phôi gỗ / lõi chì về đúng 0.22m (22cm) theo quy chuẩn 1 unit = 1 mét
            if (PartKind == RawPartKind.PencilWorkpiece || PartKind == RawPartKind.CedarTopHalf || PartKind == RawPartKind.GraphiteRod)
                root.localScale = Vector3.one * (0.22f / 0.298f);
            _visualRoot = root;

            if (PartKind == RawPartKind.GraphiteRod || PartKind == RawPartKind.UnfiredLeadRod)
            {
                BuildCeramicLeadTrayVisual(root);
            }
            else if (PartKind == RawPartKind.PowderPouch)
            {
                var scoopPrefab = PencilRoomGameManager.Instance != null ? PencilRoomGameManager.Instance.GraphiteScoopPrefab : null;
                if (scoopPrefab != null)
                {
                    var holder = new GameObject("BaseWood");
                    holder.transform.SetParent(root, false);
                    var inst = Instantiate(scoopPrefab, holder.transform);
                    inst.transform.localPosition = Vector3.zero;
                    inst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    inst.transform.localScale = Vector3.one * 0.16f;
                    foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);
                    // Small graphite/clay powder heap resting dead-center inside the metal scoop bowl (-Z end of SM_Tool_PowderScoop!)
                    var mound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    mound.name = "ScoopPowderHeap";
                    Destroy(mound.GetComponent<Collider>());
                    mound.transform.SetParent(holder.transform, false);
                    mound.transform.localPosition = new Vector3(0f, 0.005f, -0.082f);
                    mound.transform.localScale = new Vector3(0.066f, 0.028f, 0.092f);
                    mound.GetComponent<Renderer>().sharedMaterial = (ClayScoops > 0 && GraphiteScoops == 0)
                        ? CreateMat(new Color(0.88f, 0.86f, 0.80f), 0.12f, 0f)
                        : _matGraphite;
                    _baseWood = holder.transform;
                }
                else
                {
                    _baseWood = SpawnArtPart("Art/SM_Part_PowderPouch", "BaseWood", root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.13f, 0.045f, 0.09f), _matWood);
                }
                // Optional Antique Copper Saucepan Ladle visual shown when holding a pure Water scoop
                var ladlePrefab = PencilRoomGameManager.Instance != null ? PencilRoomGameManager.Instance.WaterLadlePrefab : null;
                if (ladlePrefab != null)
                {
                    var ladleHolder = new GameObject("WaterLadleVisual");
                    ladleHolder.transform.SetParent(root, false);
                    var lInst = Instantiate(ladlePrefab, ladleHolder.transform);
                    lInst.transform.localPosition = Vector3.zero;
                    lInst.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    lInst.transform.localScale = Vector3.one * 0.16f;
                    foreach (var c in lInst.GetComponentsInChildren<Collider>(true)) Destroy(c);

                    // Subdivided horizontal circular water surface dead-center inside the copper pot bowl (-Z = -0.084, diameter 0.114)
                    // Horizontal XZ mesh (localRotation = identity) so shader vertex slosh posOS.y tilts strictly along ladle UP!
                    var waterDisc = new GameObject("LadleWaterSurface");
                    waterDisc.transform.SetParent(ladleHolder.transform, false);
                    waterDisc.transform.localPosition = new Vector3(0f, 0.012f, -0.084f);
                    waterDisc.transform.localRotation = Quaternion.identity;
                    waterDisc.transform.localScale = Vector3.one;
                    var waterMf = waterDisc.AddComponent<MeshFilter>();
                    waterMf.sharedMesh = CreateSubdividedHorizontalWaterMesh(0.114f, 0.114f, 14, 14);
                    var waterMr = waterDisc.AddComponent<MeshRenderer>();
                    waterMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var waterMatAsset = Resources.Load<Material>("Art/M_BucketWater") ?? Resources.Load<Material>("Art/M_PaintRinseWater");
                    Shader waterShader = Shader.Find("ThePencilRoom/URP_PaintRinseWater");
                    _matLadleWater = waterMatAsset != null
                        ? new Material(waterMatAsset)
                        : (waterShader != null ? new Material(waterShader) : CreateMat(new Color(0.24f, 0.56f, 0.68f), 0.90f, 0.08f));
                    if (_matLadleWater.HasProperty("_CircularMask")) _matLadleWater.SetFloat("_CircularMask", 1f);
                    if (_matLadleWater.HasProperty("_WaterColor")) _matLadleWater.SetColor("_WaterColor", new Color(0.54f, 0.80f, 0.88f, 0.42f));
                    if (_matLadleWater.HasProperty("_Murkiness")) _matLadleWater.SetFloat("_Murkiness", 0f);
                    if (_matLadleWater.HasProperty("_DipTime")) _matLadleWater.SetFloat("_DipTime", Time.time);
                    if (_matLadleWater.HasProperty("_DipStrength")) _matLadleWater.SetFloat("_DipStrength", 0.85f);
                    waterMr.sharedMaterial = _matLadleWater;
                    _ladleWaterTr = waterDisc.transform;
                    _sloshVel = new Vector2(0.065f, -0.055f); // Initial slosh right after scooping water!
                    _sloshAgitation = 0.75f;
                    ladleHolder.SetActive(false);
                    _waterLadleVisual = ladleHolder;
                }

                // Real Clay-Stained Wooden Paddle (Mesh_0.142 unpacked from SM_Supply_ClayBucket.glb) shown when scooping Clay!
                var clayPrefab = PencilRoomGameManager.Instance != null ? PencilRoomGameManager.Instance.ClayPaddlePrefab : null;
                if (clayPrefab != null)
                {
                    var clayHolder = new GameObject("ClayPaddleVisual");
                    clayHolder.transform.SetParent(root, false);
                    var cInst = Instantiate(clayPrefab, clayHolder.transform);
                    cInst.transform.localPosition = Vector3.zero;
                    cInst.transform.localRotation = Quaternion.identity;
                    cInst.transform.localScale = Vector3.one;
                    foreach (var c in cInst.GetComponentsInChildren<Collider>(true)) Destroy(c);

                    Transform paddleMesh = null;
                    foreach (Transform ch in cInst.GetComponentsInChildren<Transform>(true))
                    {
                        if (ch.name == "Mesh_0.142")
                            paddleMesh = ch;
                        else if (ch.name == "Mesh_0.141")
                            ch.gameObject.SetActive(false); // Hide bucket — keep ONLY the clay paddle!
                    }
                    if (paddleMesh != null && paddleMesh.TryGetComponent<Renderer>(out var pr))
                    {
                        // Center & orient wooden clay paddle along -Z (blade forward out of hand, ~0.29m long!)
                        var paddlePivot = new GameObject("ClayPaddlePivot");
                        paddlePivot.transform.SetParent(clayHolder.transform, false);
                        paddlePivot.transform.localPosition = Vector3.zero;
                        paddlePivot.transform.localRotation = Quaternion.Euler(0f, -45f, 0f);
                        Bounds pb = pr.bounds;
                        float maxLen = Mathf.Max(0.05f, Mathf.Max(pb.size.x, Mathf.Max(pb.size.y, pb.size.z)));
                        float sc = 0.29f / maxLen;
                        paddleMesh.SetParent(paddlePivot.transform, true);
                        paddleMesh.position += (paddlePivot.transform.position - pb.center);
                        paddlePivot.transform.localScale = Vector3.one * sc;
                        // White clay heap sitting right on the paddle tip
                        var clayMound = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                        clayMound.name = "ClayPaddleHeap";
                        Destroy(clayMound.GetComponent<Collider>());
                        clayMound.transform.SetParent(clayHolder.transform, false);
                        clayMound.transform.localPosition = new Vector3(0f, 0.012f, -0.095f);
                        clayMound.transform.localScale = new Vector3(0.058f, 0.024f, 0.082f);
                        clayMound.GetComponent<Renderer>().sharedMaterial = CreateMat(new Color(0.90f, 0.88f, 0.82f), 0.12f, 0f);
                    }
                    Destroy(cInst);
                    clayHolder.SetActive(false);
                    _clayPaddleVisual = clayHolder;
                }
                _matDough = CreateMat(new Color(0.28f, 0.27f, 0.26f), 0.22f, 0.12f);
                var doughGo = new GameObject("DoughBlob");
                doughGo.transform.SetParent(root, false);
                doughGo.transform.localPosition = Vector3.zero;
                var mf = doughGo.AddComponent<MeshFilter>();
                var mr = doughGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _matDough;
                BuildDeformableDoughMesh(mf);
                _doughBlob = doughGo.transform;
                _doughBlob.gameObject.SetActive(false);

                // Dedicated circular URP water surface inside the mortar bowl (clear glass-still when poured, ripples & turns to graphite slurry while kneading!)
                var waterPoolGo = new GameObject("MortarWaterPool");
                waterPoolGo.transform.SetParent(root, false);
                waterPoolGo.transform.localPosition = new Vector3(0f, -0.012f, 0f);
                waterPoolGo.transform.localRotation = Quaternion.identity;
                waterPoolGo.transform.localScale = new Vector3(0.22f, 1f, 0.22f);
                var poolMf = waterPoolGo.AddComponent<MeshFilter>();
                poolMf.sharedMesh = CreateSubdividedHorizontalWaterMesh(1f, 1f, 16, 16);
                var poolMr = waterPoolGo.AddComponent<MeshRenderer>();
                poolMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var poolMatAsset = Resources.Load<Material>("Art/M_BucketWater") ?? Resources.Load<Material>("Art/M_PaintRinseWater");
                Shader poolWaterShader = Shader.Find("ThePencilRoom/URP_PaintRinseWater");
                _matMortarWater = poolMatAsset != null
                    ? new Material(poolMatAsset)
                    : (poolWaterShader != null ? new Material(poolWaterShader) : CreateMat(new Color(0.54f, 0.80f, 0.88f, 0.40f), 0.92f, 0.04f));
                if (_matMortarWater.HasProperty("_CircularMask")) _matMortarWater.SetFloat("_CircularMask", 1f);
                if (_matMortarWater.HasProperty("_WaterColor")) _matMortarWater.SetColor("_WaterColor", new Color(0.54f, 0.80f, 0.88f, 0.36f));
                if (_matMortarWater.HasProperty("_DeepColor")) _matMortarWater.SetColor("_DeepColor", new Color(0.18f, 0.20f, 0.21f, 0.86f));
                if (_matMortarWater.HasProperty("_Murkiness")) _matMortarWater.SetFloat("_Murkiness", 0f);
                poolMr.sharedMaterial = _matMortarWater;
                _mortarWaterPool = waterPoolGo.transform;
                _mortarWaterPool.gameObject.SetActive(false);

                EnsureBoxCollider(new Vector3(0.16f, 0.06f, 0.12f));
            }
            else if (PartKind == RawPartKind.CedarTopHalf)
            {
                _baseWood = SpawnArtPart("Art/SM_Pencil_TopWood", "BaseWood", root, PrimitiveType.Cube, new Vector3(0f, -0.02f, 0f), new Vector3(0.30f, 0.024f, 0.044f), _matWood);
                EnsureBoxCollider(new Vector3(0.30f, 0.030f, 0.046f));
            }
            else if (PartKind == RawPartKind.FerruleKit)
            {
                SpawnArtPart("Art/SM_Part_FerruleKit", "FerruleKit", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.032f, 0.024f, 0.032f), _matBrass, true);
                EnsureBoxCollider(new Vector3(0.08f, 0.045f, 0.045f));
            }
            else
            {
                _baseWood = SpawnArtPart("Art/SM_Pencil_BaseWood", "BaseWood", root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.30f, 0.028f, 0.046f), _matWood);
                var baseRend = _baseWood.GetComponentInChildren<Renderer>(true);
                if (cedarTex != null && baseRend != null && baseRend.sharedMaterial != null && baseRend.sharedMaterial.HasProperty("_BaseMap"))
                {
                    baseRend.sharedMaterial.SetTexture("_BaseMap", cedarTex);
                    if (cedarNrm != null && baseRend.sharedMaterial.HasProperty("_BumpMap"))
                    {
                        baseRend.sharedMaterial.SetTexture("_BumpMap", cedarNrm);
                        baseRend.sharedMaterial.EnableKeyword("_NORMALMAP");
                    }
                }
                _matCedarMatch = CreateMat(new Color(0.98f, 0.95f, 0.90f), 0.24f, 0f, cedarTex, cedarNrm, 0.95f, cedarMask);

                var carveGo = new GameObject("CarveTopSlab");
                carveGo.transform.SetParent(root, false);
                _carveMf = carveGo.AddComponent<MeshFilter>();
                _carveMr = carveGo.AddComponent<MeshRenderer>();
                _carveMr.sharedMaterial = _matCedarMatch;
                _carveCol = carveGo.AddComponent<MeshCollider>();
                _carveCol.enabled = false;

                EnsureDenseCarveMesh(cedarTex);

                _guideLine = CreatePrim(PrimitiveType.Cube, "GuideLine", root, new Vector3(0f, 0.0146f, 0f), new Vector3(0.296f, 0.0008f, 0.0018f), _matGraphite);
                float knotX = -0.149f + (KnotSeg + 0.5f) * (0.298f / CarveSegCount);
                _knotMarker = CreatePrim(PrimitiveType.Cylinder, "KnotMarker", root, new Vector3(knotX, 0.0146f, 0.002f), new Vector3(0.020f, 0.0007f, 0.014f), _matCrack);
                _knotMarker2 = CreatePrim(PrimitiveType.Cylinder, "KnotMarker2", root, new Vector3(0.05f, 0.0146f, -0.002f), new Vector3(0.019f, 0.0007f, 0.013f), _matCrack);
                _weakMarker = CreatePrim(PrimitiveType.Cube, "WeakMarker", root, new Vector3(-0.08f, 0.0145f, 0f), new Vector3(0.022f, 0.0005f, 0.032f), _matWeakSpot);
                _weakMarker.gameObject.SetActive(false);
                _knotWarningRing = CreatePrim(PrimitiveType.Cylinder, "KnotWarningRing", root, new Vector3(knotX, 0.0148f, 0.002f), new Vector3(0.036f, 0.0006f, 0.026f), _matKnotWarn);
                _knotWarningRing.gameObject.SetActive(false);
                _moisturePatch = CreatePrim(PrimitiveType.Cube, "MoisturePatch", root, new Vector3(0.01f, 0.0144f, 0f), new Vector3(0.24f, 0.0006f, 0.036f), _matMoisture);
                _moisturePatch.gameObject.SetActive(false);
                _grainStreakA = CreatePrim(PrimitiveType.Cube, "GrainStreakA", root, new Vector3(0f, 0.0146f, 0.011f), new Vector3(0.285f, 0.0005f, 0.0014f), _matGrainThread);
                _grainStreakB = CreatePrim(PrimitiveType.Cube, "GrainStreakB", root, new Vector3(0f, 0.0146f, -0.011f), new Vector3(0.285f, 0.0005f, 0.0014f), _matGrainThread);

                _grooveCut = SpawnArtPart("Art/SM_Pencil_BaseGrooved", "GrooveCut", root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.296f, 0.010f, 0.014f), _matDarkGroove);
                _leadCore = SpawnArtPart("Art/SM_Pencil_LeadCore", "LeadCore", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.012f, 0.142f, 0.012f), _matGraphite, true);
                _glueBead = SpawnArtPart("Art/SM_Pencil_GlueBead", "GlueBead", root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.28f, 0.006f, 0.018f), _matGlue);
                _matGlueGuide = CreateMat(new Color(1.0f, 0.72f, 0.14f), 0.2f, 0f);
                if (_matGlueGuide.HasProperty("_EmissionColor"))
                {
                    _matGlueGuide.EnableKeyword("_EMISSION");
                    _matGlueGuide.SetColor("_EmissionColor", new Color(1.0f, 0.65f, 0.12f) * 1.6f);
                }
                for (int gi = 0; gi < 10; gi++)
                {
                    float gx = Mathf.Lerp(-0.128f, 0.128f, gi / 9f);
                    var seg = CreatePrim(PrimitiveType.Sphere, $"GlueBeadSeg_{gi}", root, new Vector3(gx, 0.0175f, 0.0f), new Vector3(0.034f, 0.008f, 0.014f), _matGlue);
                    seg.gameObject.SetActive(false);
                    _glueBeadSegs[gi] = seg;
                    var guide = CreatePrim(PrimitiveType.Cylinder, $"GlueGuideSeg_{gi}", root, new Vector3(gx, 0.0156f, 0.0f), new Vector3(0.013f, 0.0012f, 0.013f), _matGlueGuide);
                    guide.gameObject.SetActive(false);
                    _glueGuideSegs[gi] = guide;
                }
                BuildGluePuddleRibbon(root);
                _topWood = SpawnArtPart("Art/SM_Pencil_TopWood", "TopWood", root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.30f, 0.022f, 0.046f), _matCedarMatch);
                if (_matCedarMatch != null && _topWood != null)
                {
                    foreach (var r in _topWood.GetComponentsInChildren<Renderer>(true))
                        r.sharedMaterial = _matCedarMatch;
                }
                BuildLatheBodyMesh(root);
                BuildPaintCanvasBarrel(root);
                BuildProceduralShavedTip(root);

                _paintCoat = SpawnArtPart("Art/SM_Pencil_HexBarrel", "PaintCoat", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.044f, 0.135f, 0.044f), _matPaintDynamic, true);
                _woodCone = SpawnArtPart("Art/SM_Pencil_WoodCone", "WoodCone", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.032f, 0.032f, 0.032f), _matWood, true);
                _leadTip = SpawnArtPart("Art/SM_Pencil_LeadTip", "LeadTip", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.012f, 0.015f, 0.012f), _matGraphite, true);
                _ferrule = SpawnArtPart("Art/SM_Pencil_Ferrule", "Ferrule", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.046f, 0.018f, 0.046f), _matBrass, true);
                _eraser = SpawnArtPart("Art/SM_Pencil_Eraser", "Eraser", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.040f, 0.016f, 0.040f), _matEraser, true);

                var txtGo = new GameObject("SecretCarvedText");
                txtGo.transform.SetParent(root, false);
                txtGo.transform.localPosition = new Vector3(0f, 0.038f, 0f);
                txtGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                _secretLabel = txtGo.AddComponent<TextMesh>();
                _secretLabel.characterSize = 0.008f;
                _secretLabel.fontSize = 26;
                _secretLabel.anchor = TextAnchor.MiddleCenter;
                _secretLabel.alignment = TextAlignment.Center;
                _secretLabel.color = new Color(0.85f, 0.15f, 0.15f, 1f);
                _secretLabel.gameObject.SetActive(false);

                EnsureBoxCollider(new Vector3(0.35f, 0.056f, 0.056f));
            }
        }

        private void EnsureBoxCollider(Vector3 size)
        {
            var b = GetComponent<BoxCollider>();
            if (b == null) b = gameObject.AddComponent<BoxCollider>();
            b.size = size;
        }

        private void BindChildRefs()
        {
            var root = transform.Find("VisualRoot");
            if (root == null) return;
            _visualRoot = root;
            _baseWood = root.Find("BaseWood");
            _doughBlob = root.Find("DoughBlob");
            var cm = root.Find("CarveTopSlab");
            if (cm != null)
            {
                _carveMf = cm.GetComponent<MeshFilter>();
                _carveMr = cm.GetComponent<MeshRenderer>();
                _carveCol = cm.GetComponent<MeshCollider>();
            }
            _guideLine = root.Find("GuideLine");
            _knotMarker = root.Find("KnotMarker");
            _knotMarker2 = root.Find("KnotMarker2");
            _weakMarker = root.Find("WeakMarker");
            _knotWarningRing = root.Find("KnotWarningRing");
            _moisturePatch = root.Find("MoisturePatch");
            _grainStreakA = root.Find("GrainStreakA");
            _grainStreakB = root.Find("GrainStreakB");
            _grooveCut = root.Find("GrooveCut");
            _leadCore = root.Find("LeadCore");
            _glueBead = root.Find("GlueBead");
            _topWood = root.Find("TopWood");
            _paintCoat = root.Find("PaintCoat");
            _woodCone = root.Find("WoodCone");
            _leadTip = root.Find("LeadTip");
            _ferrule = root.Find("Ferrule");
            _eraser = root.Find("Eraser");
            var st = root.Find("SecretCarvedText");
            if (st != null) _secretLabel = st.GetComponent<TextMesh>();
        }

        private void BuildCeramicLeadTrayVisual(Transform root)
        {
            var holder = new GameObject("BaseWood");
            holder.transform.SetParent(root, false);
            _baseWood = holder.transform;

            var trayPrefab = PencilRoomGameManager.Instance != null ? PencilRoomGameManager.Instance.LeadBakingTrayPrefab : null;
            if (trayPrefab != null)
            {
                var inst = Instantiate(trayPrefab, holder.transform);
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Destroy(c);

                // Normalize tray to 0.38m width, pivot centered at bottom (0, 0, 0) BEFORE scaling!
                var rends = inst.GetComponentsInChildren<Renderer>(true);
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    Vector3 localCenter = holder.transform.InverseTransformPoint(b.center);
                    Vector3 localMin = holder.transform.InverseTransformPoint(b.min);
                    float maxHoriz = Mathf.Max(0.01f, Mathf.Max(b.size.x, b.size.z));
                    float s = 0.38f / maxHoriz;
                    inst.transform.localScale = Vector3.one * s;
                    inst.transform.localPosition = new Vector3(-localCenter.x * s, -localMin.y * s, -localCenter.z * s);
                }
            }
            else
            {
                var fallback = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fallback.name = "FallbackCeramicTray";
                Destroy(fallback.GetComponent<Collider>());
                fallback.transform.SetParent(holder.transform, false);
                fallback.transform.localPosition = new Vector3(0f, 0.025f, 0f);
                fallback.transform.localScale = new Vector3(0.38f, 0.05f, 0.36f);
                fallback.GetComponent<Renderer>().sharedMaterial = CreateMat(new Color(0.84f, 0.80f, 0.72f), 0.18f, 0f);
            }

            // 4 slender parallel Cylinder lead rods nestled cleanly inside the 4 U-grooves (never overhanging rims)
            _matTrayLeads = CreateMat(new Color(0.18f, 0.18f, 0.20f), 0.16f, 0.0f);
            float[] xSlots = { -0.092f, -0.031f, 0.031f, 0.092f };
            for (int i = 0; i < 4; i++)
            {
                var rod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                rod.name = $"TrayLeadRod_{i}";
                Destroy(rod.GetComponent<Collider>());
                rod.transform.SetParent(holder.transform, false);
                rod.transform.localPosition = new Vector3(xSlots[i], 0.044f, 0f);
                rod.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                rod.transform.localScale = new Vector3(0.016f, 0.132f, 0.016f);
                rod.GetComponent<Renderer>().sharedMaterial = _matTrayLeads;
                _trayLeadRods[i] = rod;
            }
            EnsureBoxCollider(new Vector3(0.40f, 0.09f, 0.38f));
            var trayCol = GetComponent<BoxCollider>();
            if (trayCol != null) trayCol.center = new Vector3(0f, 0.045f, 0f);
        }

        private void RefreshCeramicLeadTrayVisuals()
        {
            int count = Mathf.Clamp(RemainingLeads, 0, 4);
            for (int i = 0; i < 4; i++)
            {
                if (_trayLeadRods[i] != null)
                    _trayLeadRods[i].SetActive(i < count);
            }
            if (_matTrayLeads != null)
            {
                if (PartKind == RawPartKind.UnfiredLeadRod || BakeOutcome == LeadBakeOutcome.Raw)
                {
                    // Raw unbaked matte charcoal lead rods
                    SetMatStyle(_matTrayLeads, new Color(0.20f, 0.20f, 0.22f), 0.14f, 0.0f);
                }
                else if (BakeOutcome == LeadBakeOutcome.Underbaked)
                {
                    // Underbaked / crumbly: dull grey (Roughness 0.90 -> Smoothness 0.10, Metallic 0.0)
                    SetMatStyle(_matTrayLeads, new Color(0.42f, 0.42f, 0.45f), 0.10f, 0.0f);
                }
                else if (BakeOutcome == LeadBakeOutcome.Overbaked)
                {
                    // Overbaked / burnt brittle: charred soot black (Roughness 0.95 -> Smoothness 0.05, Metallic 0.0)
                    SetMatStyle(_matTrayLeads, new Color(0.05f, 0.05f, 0.06f), 0.05f, 0.0f);
                }
                else
                {
                    // Ideal baked HB / 2B / 4B: rich metallic charcoal (Roughness 0.45 -> Smoothness 0.55, Metallic 0.35)
                    SetMatStyle(_matTrayLeads, new Color(0.13f, 0.135f, 0.15f), 0.55f, 0.35f);
                }
            }
        }

        public void RefreshVisuals()
        {
            EnsureVisualHierarchy();
            if (PartKind == RawPartKind.PowderPouch)
            {
                bool isWaterOnly = WaterScoops > 0 && GraphiteScoops == 0 && ClayScoops == 0;
                bool isClayOnly = ClayScoops > 0 && GraphiteScoops == 0 && WaterScoops == 0;
                if (_waterLadleVisual != null)
                    _waterLadleVisual.SetActive(!IsKneadingInBowl && isWaterOnly);
                if (_clayPaddleVisual != null)
                    _clayPaddleVisual.SetActive(!IsKneadingInBowl && isClayOnly);
                if (_baseWood != null)
                {
                    _baseWood.gameObject.SetActive(!IsKneadingInBowl && (!isWaterOnly || _waterLadleVisual == null) && (!isClayOnly || _clayPaddleVisual == null));
                    var heap = _baseWood.Find("ScoopPowderHeap");
                    if (heap != null)
                    {
                        var hr = heap.GetComponent<Renderer>();
                        if (hr != null)
                        {
                            Color heapCol = isWaterOnly
                                ? new Color(0.24f, 0.56f, 0.68f)
                                : ((ClayScoops > 0 && GraphiteScoops == 0)
                                    ? new Color(0.88f, 0.86f, 0.80f)
                                    : new Color(0.14f, 0.14f, 0.16f));
                            SetMatStyle(hr.material, heapCol, isWaterOnly ? 0.85f : 0.12f, 0.04f);
                        }
                    }
                }
                int dryTotal = GraphiteScoops + ClayScoops;
                bool hasWater = WaterScoops > 0;
                if (_mortarWaterPool != null)
                {
                    // Real circular URP water surface inside the mortar (clear when pure water, clouds to graphite/clay slurry as you knead!)
                    float absorb01 = dryTotal > 0 ? Mathf.Clamp01(MixHomogeneity / 0.65f) : 0f;
                    bool showPool = IsKneadingInBowl && !IsRollingOnBoard && hasWater && absorb01 < 0.98f;
                    bool justShown = showPool && !_mortarWaterPool.gameObject.activeSelf;
                    _mortarWaterPool.gameObject.SetActive(showPool);
                    if (showPool)
                    {
                        float poolSize = Mathf.Lerp(dryTotal == 0 ? 0.22f : 0.24f, 0.11f, absorb01);
                        float poolY = dryTotal == 0 ? (-0.016f + Mathf.Clamp(WaterScoops, 1, 2) * 0.012f) : Mathf.Lerp(-0.008f, -0.024f, absorb01);
                        _mortarWaterPool.localPosition = new Vector3(0f, poolY, 0f);
                        _mortarWaterPool.localScale = new Vector3(poolSize, 1f, poolSize);
                        if (_matMortarWater != null)
                        {
                            float fade = 1f - absorb01 * 0.85f;
                            if (_matMortarWater.HasProperty("_WaterColor"))
                            {
                                _matMortarWater.SetColor("_WaterColor", new Color(0.54f, 0.80f, 0.88f, 0.36f * fade));
                                Color slurryCol = UnityEngine.Color.Lerp(new Color(0.68f, 0.66f, 0.60f, 0.86f * fade), new Color(0.14f, 0.15f, 0.16f, 0.88f * fade), GraphiteRatio);
                                _matMortarWater.SetColor("_DeepColor", slurryCol);
                                float murk = dryTotal > 0 ? Mathf.Clamp01(0.18f + absorb01 * 0.82f) : 0f;
                                _matMortarWater.SetFloat("_Murkiness", murk);
                                if (justShown)
                                {
                                    _matMortarWater.SetFloat("_DipTime", Time.time);
                                    _matMortarWater.SetFloat("_DipStrength", 1.15f);
                                }
                            }
                            else
                            {
                                Color waterCol = new Color(0.54f, 0.80f, 0.88f, 0.42f * fade);
                                SetMatStyle(_matMortarWater, waterCol, 0.92f, 0.06f);
                            }
                        }
                    }
                }
                if (_doughBlob != null)
                {
                    // Hide dough lump completely when ONLY water is in the mortar!
                    bool showDough = IsKneadingInBowl && dryTotal > 0;
                    _doughBlob.gameObject.SetActive(showDough);
                    if (showDough)
                    {
                        UpdateDoughDeformation();
                        float wet = Mathf.Clamp01(MixMoisture);
                        if (_matDough != null)
                        {
                            float gFrac = Mathf.Clamp01(GraphiteScoops / (float)Mathf.Max(1, dryTotal));
                            UpdateDoughMarbleTexture(gFrac, wet, Mathf.Clamp01(MixHomogeneity));
                            // Muted warm dusty clay (#C6C0B2 — never harsh pure white!) <-> Charcoal Graphite (#1C1C20)
                            Color dustyClay = new Color(0.776f, 0.753f, 0.698f);
                            Color charcoal = new Color(0.11f, 0.11f, 0.125f);
                            Color dryCol = UnityEngine.Color.Lerp(dustyClay, charcoal, gFrac);
                            // Water absorption reaction: darken color by 25% & raise smoothness from 0.06 -> 0.26..0.40!
                            Color finalCol = hasWater ? (dryCol * 0.75f) : dryCol;
                            finalCol.a = 1f;
                            float smooth = hasWater ? Mathf.Lerp(0.26f, 0.40f, Mathf.Clamp01(MixHomogeneity)) : 0.06f;
                            SetMatStyle(_matDough, finalCol, smooth, hasWater ? 0.05f : 0.0f);
                        }
                    }
                }
                return;
            }
            if (PartKind == RawPartKind.UnfiredLeadRod || PartKind == RawPartKind.GraphiteRod)
            {
                RefreshCeramicLeadTrayVisuals();
                return;
            }
            if (PartKind != RawPartKind.PencilWorkpiece) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (_visualRoot != null)
            {
                float grainVisualYaw = Stage == PencilStage.RawBlock ? WoodGrainAngleDeg * 0.10f : 0f;
                // Spin concentrically around the unified pencil centerline Y = +0.010 (zero wobble during Lathe & Paint!)
                Quaternion rot = Quaternion.Euler(VisualRollAngleDeg, LiveViseYawOffset + grainVisualYaw, 0f);
                Vector3 centerPivot = new Vector3(0f, 0.010f, 0f);
                _visualRoot.localRotation = rot;
                _visualRoot.localPosition = centerPivot - rot * centerPivot;
            }

            bool hasGroove = Stage >= PencilStage.Grooved || LiveGrooveProgress > 0.12f;
            if (Stage >= PencilStage.Grooved && !HasAnyCarvedSegments)
            {
                for (int i = 0; i < CarveSegCount; i++) { SegDepth[i] = 1f; SegOffsetZ[i] = 0f; }
            }
            bool isShapedPencil = Stage >= PencilStage.Trimmed; // Trimmed / Sanded / Painted / Completed
            bool showPaintCanvas = (IsLivePainting && Stage == PencilStage.Sanded)
                || (HasCustomPaintedTexture && Stage >= PencilStage.Sanded);
            // Keep the exact same cedar LatheBody seamlessly from Pressed (once unclamped/picked up after Glue Press!) -> Lathe Rounding -> Sanded (before Paint)!
            bool showSandedLathe = Stage == PencilStage.Sanded && !showPaintCanvas && LivePaintFill <= 0.05f;
            bool showPressedLathe = Stage == PencilStage.Assembled && !IsClamped;
            bool showLathe = (IsLatheRounding && (Stage == PencilStage.Assembled || Stage == PencilStage.Trimmed))
                || showPressedLathe || showSandedLathe;
            bool showCarveBody = !isShapedPencil && !showLathe;
            bool showLead = Stage >= PencilStage.LeadFitted && (showCarveBody || ((showLathe || showPaintCanvas) && TipSharpness < 0.08f));
            bool showGlue = (Stage >= PencilStage.Glued && Stage < PencilStage.Assembled) || (LiveGlueFill > 0.04f && Stage <= PencilStage.Assembled && !showLathe);
            bool showTop = Stage == PencilStage.Assembled && !showLathe;
            bool showCoat = (isShapedPencil || LivePaintFill > 0.05f) && !showLathe && !showPaintCanvas;
            bool showCompleted = Stage >= PencilStage.Completed;

            float radScale = Quality.OverSanded ? 0.80f : 1.0f;

            if (_latheBody != null)
            {
                _latheBody.gameObject.SetActive(showLathe);
                if (showLathe)
                {
                    if (showSandedLathe)
                    {
                        for (int i = 0; i < LatheSegRound.Length; i++)
                            if (LatheSegRound[i] < 1f) LatheSegRound[i] = 1f;
                    }
                    UpdateLatheDeformation();
                }
            }
            if (_paintCanvasBarrel != null)
            {
                _paintCanvasBarrel.gameObject.SetActive(showPaintCanvas);
                if (showPaintCanvas)
                {
                    // Exact 1:1 silhouette with Station 4 LatheBody (per-segment LatheSegRound radii, NO global 0.80x shrink jump!)
                    float smudgeScale = Quality.PaintSmudged ? 1.04f : 1.0f;
                    float collarX = GetCollarLocalX();
                    float crookedAmp = TipSharpness >= 0.08f ? (1f - Mathf.Clamp01(TipSymmetry)) * 0.014f : 0f;
                    // True vertex + world-locked UV trimming: NO X-scaling squish! Paint strokes near the tip are literally shaved off!
                    _paintCanvasBarrel.localPosition = new Vector3(0f, 0.010f * (1f - smudgeScale), 0f);
                    _paintCanvasBarrel.localScale = new Vector3(1f, smudgeScale, smudgeScale);
                    UpdatePaintBarrelTrim(collarX, Stage >= PencilStage.Completed ? 0.132f : 0.150f, crookedAmp);
                    if (_matPaintCanvas != null)
                    {
                        // Seamless matte cedar (0.24) before painting -> satin/glossy lacquer (0.62) as paint covers the barrel!
                        float gloss = Mathf.Lerp(0.24f, Quality.PaintSmudged ? 0.28f : 0.62f, Mathf.Clamp01(LivePaintCoverage01));
                        SetMatStyle(_matPaintCanvas, UnityEngine.Color.white, gloss, Mathf.Lerp(0.0f, 0.05f, LivePaintCoverage01));
                    }
                }
            }

            if (_baseWood != null)
            {
                _baseWood.gameObject.SetActive(showCarveBody);
                if (showCarveBody)
                {
                    // Align BaseWood flush under CarveTopSlab with exact 0.044 width & -0.013..+0.002 base height (no overhang step!)
                    _baseWood.localPosition = new Vector3(0f, -0.003f, 0f);
                    _baseWood.localScale = new Vector3(1f, 0.72f, 1f);
                    ApplyCrackTint(_baseWood, Quality.WoodCracked || ShowLiveCrackScar);
                }
            }
            if (_carveMr != null)
            {
                _carveMr.gameObject.SetActive(showCarveBody);
                if (_carveCol != null) _carveCol.enabled = showCarveBody && IsClamped && Stage == PencilStage.RawBlock;
                if (showCarveBody)
                {
                    // Keep CarveTopSlab width (0.052) flush with BaseWood/TopWood (0.044) once capped/pressed!
                    float zFit = Stage >= PencilStage.Assembled ? (0.022f / 0.026f) : 1.0f;
                    _carveMr.transform.localScale = new Vector3(1f, 1f, zFit);
                    RebuildCarvedMesh();
                }
            }
            // Hide legacy primitive strips so runtime PBR texture-painted knots, moisture, grain, and pencil line render natively!
            if (_guideLine != null) _guideLine.gameObject.SetActive(false);
            if (_knotMarker != null) _knotMarker.gameObject.SetActive(false);
            if (_knotMarker2 != null) _knotMarker2.gameObject.SetActive(false);
            if (_weakMarker != null) _weakMarker.gameObject.SetActive(false);
            if (_grainStreakA != null) _grainStreakA.gameObject.SetActive(false);
            if (_grainStreakB != null) _grainStreakB.gameObject.SetActive(false);
            if (_moisturePatch != null) _moisturePatch.gameObject.SetActive(false);
            if (_grooveCut != null)
                _grooveCut.gameObject.SetActive(false);
            if (_leadCore != null)
            {
                _leadCore.gameObject.SetActive(showLead);
                if (showLead)
                {
                    float xShift = Quality.LeadMisaligned ? 0.018f : 0f;
                    _leadCore.localPosition = new Vector3(xShift, 0f, Quality.LeadMisaligned ? 0.006f : 0f);
                    _leadCore.localRotation = Quaternion.identity;
                    // Extend 3% past +/-0.150 during Lathe/Sanded/LivePaint so dark graphite core dots show cleanly on both flat ends!
                    _leadCore.localScale = (showLathe || (showPaintCanvas && Stage < PencilStage.Completed)) ? new Vector3(1.032f, 1f, 1f) : Vector3.one;
                }
            }
            if (_glueBead != null)
            {
                bool anySeg = false;
                bool showGuides = Stage == PencilStage.LeadFitted && !showLathe;
                for (int gi = 0; gi < 10; gi++)
                {
                    if (_glueBeadSegs[gi] == null && _visualRoot != null)
                        _glueBeadSegs[gi] = _visualRoot.Find($"GlueBeadSeg_{gi}");
                    if (_glueGuideSegs[gi] == null && _visualRoot != null)
                        _glueGuideSegs[gi] = _visualRoot.Find($"GlueGuideSeg_{gi}");
                    float f = GlueSegFill[gi];
                    if (showGlue && f > 0.04f) anySeg = true;
                    // Continuous organic golden puddle ribbon replaces separate round beads
                    if (_glueBeadSegs[gi] != null)
                        _glueBeadSegs[gi].gameObject.SetActive(false);
                    if (_glueGuideSegs[gi] != null)
                        _glueGuideSegs[gi].gameObject.SetActive(showGuides && f < 0.18f);
                }

                if (_glueRibbonTr != null)
                {
                    bool showRibbon = showGlue && (anySeg || Stage >= PencilStage.Glued || LiveGlueFill > 0.04f);
                    _glueRibbonTr.gameObject.SetActive(showRibbon);
                    if (showRibbon) UpdateGluePuddleRibbon(anySeg);
                }

                _glueBead.gameObject.SetActive(false);
            }
            if (_topWood != null)
            {
                _topWood.gameObject.SetActive(showTop);
                if (showTop)
                {
                    // Seat TopWood flush onto the carved bottom half (exact 0.044 x 0.044 pressed block matching LatheBody roundT=0!)
                    _topWood.localPosition = new Vector3(0f, -0.001f, 0f);
                    _topWood.localRotation = Quaternion.identity;
                    _topWood.localScale = new Vector3(1f, 1.0f, 1.0f);
                }
            }

            float tipCollarX = GetCollarLocalX();

            if (_paintCoat != null)
            {
                _paintCoat.gameObject.SetActive(showCoat);
                if (showCoat)
                {
                    float paintRad = radScale * (Quality.PaintSmudged ? 1.06f : 1.0f);
                    float baseLen = (Stage >= PencilStage.Painted || LivePaintFill <= 0.05f) ? 1f : Mathf.Clamp(LivePaintFill, 0.25f, 1f);
                    float shortenScale = Mathf.Clamp((0.130f - tipCollarX) / 0.220f, 0.14f, 1.25f);
                    float paintLen = baseLen * shortenScale;
                    // Keep back edge (+0.130) pinned flush against Ferrule while front collar meets tipCollarX!
                    float coatPosX = 0.130f * (1f - paintLen);
                    _paintCoat.localPosition = new Vector3(coatPosX, 0.010f * (1f - paintRad), 0f);
                    _paintCoat.localScale = new Vector3(paintLen, paintRad, paintRad);

                    bool hasPaintCol = Stage >= PencilStage.Painted || LivePaintFill > 0.05f;
                    Color col = hasPaintCol ? GetUnityColor(Color) : new Color(0.61f, 0.41f, 0.25f);
                    if (Quality.PaintSmudged) col = UnityEngine.Color.Lerp(col, new Color(0.24f, 0.18f, 0.18f), 0.42f);
                    SetMatStyle(_matPaintDynamic, col, hasPaintCol ? (Quality.PaintSmudged ? 0.22f : 0.82f) : 0.34f, hasPaintCol ? 0.08f : 0f);
                    foreach (var mr in _paintCoat.GetComponentsInChildren<Renderer>(true))
                        mr.sharedMaterial = _matPaintDynamic;
                }
            }

            // Use seamless procedural shaved cedar cone & progressive/broken graphite tip (0.00mm flush with round barrel!)
            if (_woodCone != null) _woodCone.gameObject.SetActive(false);
            if (_leadTip != null) _leadTip.gameObject.SetActive(false);

            bool showProcTip = isShapedPencil && TipSharpness >= 0.02f;
            if (_procConeTr != null)
            {
                _procConeTr.gameObject.SetActive(showProcTip);
                if (showProcTip)
                {
                    float tipRad = radScale * (showPaintCanvas && Quality.PaintSmudged ? 1.06f : 1.0f);
                    _procConeTr.localPosition = new Vector3(0f, 0.010f * (1f - tipRad), 0f);
                    _procConeTr.localScale = new Vector3(1f, tipRad, tipRad);
                }
            }
            if (_procLeadTr != null)
            {
                _procLeadTr.gameObject.SetActive(showProcTip);
                if (showProcTip)
                {
                    float tipRad = radScale * (showPaintCanvas && Quality.PaintSmudged ? 1.06f : 1.0f);
                    _procLeadTr.localPosition = new Vector3(0f, 0.010f * (1f - tipRad), 0f);
                    _procLeadTr.localScale = new Vector3(1f, tipRad, tipRad);
                }
            }
            if (showProcTip)
                UpdateProceduralShavedTip(tipCollarX);

            if (_ferrule != null) _ferrule.gameObject.SetActive(showCompleted);
            if (_eraser != null) _eraser.gameObject.SetActive(showCompleted);

            if (_secretLabel != null)
            {
                _secretLabel.gameObject.SetActive(HasSecretText && !string.IsNullOrEmpty(SecretCarvedText));
                if (HasSecretText) _secretLabel.text = SecretCarvedText;
            }
        }

        private void ApplyCrackTint(Transform target, bool cracked)
        {
            if (target == null || _mpb == null) return;
            Color tint = cracked ? new Color(0.75f, 0.32f, 0.26f, 1f) : UnityEngine.Color.white;
            foreach (var r in target.GetComponentsInChildren<Renderer>(true))
            {
                r.GetPropertyBlock(_mpb);
                _mpb.SetColor("_BaseColor", tint);
                _mpb.SetColor("baseColorFactor", tint);
                r.SetPropertyBlock(_mpb);
            }
        }

        public void SetKnotAlertVisual(bool active, int seg, bool danger)
        {
            if (_knotWarningRing == null) return;
            _knotWarningRing.gameObject.SetActive(active && Stage == PencilStage.RawBlock);
            if (!active) return;

            float kx = -0.149f + (seg + 0.5f) * (0.298f / CarveSegCount);
            float kz = seg == KnotSeg2 ? -0.002f : 0.002f;
            float pulse = 1.0f + 0.14f * Mathf.Sin(Time.time * 16f);
            _knotWarningRing.localPosition = new Vector3(kx, 0.0148f, kz);
            _knotWarningRing.localScale = new Vector3(0.016f * pulse, 0.0005f, 0.012f * pulse);
            if (_matKnotWarn != null)
                SetMatStyle(_matKnotWarn, danger ? new Color(0.82f, 0.18f, 0.12f) : new Color(0.76f, 0.42f, 0.14f), 0.25f, 0f);
        }

        public string GetMoistureShortLabel()
        {
            if (WoodMoisture < 0.25f) return "Khô giòn";
            if (WoodMoisture <= 0.60f) return "Chuẩn khô";
            if (WoodMoisture <= 0.78f) return "Ẩm nhẹ";
            return "ẨM CAO (KÉM KEO!)";
        }

        public string GetDisplayLabel()
        {
            if (IsReturnedEvidence) return $"[VẬT TRẢ VỀ] Bút {GetColorName(Color)} {Grade} — Soi [Chuột phải] / Đọc [E]";
            string boxTag = IsFromBox7 ? " [HỘP #07]" : "";
            if (PartKind == RawPartKind.PowderPouch)
            {
                if (WaterScoops > 0 && GraphiteScoops == 0 && ClayScoops == 0) return $"Gáo Nước ({WaterScoops} gáo)";
                if (ClayScoops > 0 && GraphiteScoops == 0 && WaterScoops == 0) return $"Que Múc Bột Đất Sét Trắng ({ClayScoops} muỗng)";
                if (GraphiteScoops > 0 && ClayScoops == 0 && WaterScoops == 0) return $"Muỗng Bột Than Chì ({GraphiteScoops} muỗng)";
                return $"Hỗn hợp Bột ({GraphiteScoops} Than + {ClayScoops} Đất Sét + {WaterScoops} Nước)";
            }
            if (PartKind == RawPartKind.UnfiredLeadRod) return $"Khay Gốm Chì Sống ({Mathf.Clamp(RemainingLeads, 1, 4)} sợi — {GraphiteScoops} Than / {ClayScoops} Sét) — Đem Nung Lò";
            if (PartKind == RawPartKind.GraphiteRod)
            {
                string stateTag = BakeOutcome switch
                {
                    LeadBakeOutcome.Underbaked => " [CHÌ BỞ — THIẾU NHIỆT/GIỜ]",
                    LeadBakeOutcome.Overbaked => " [CHÌ CHÁY GIÒN — QUÁ NHIỆT/GIỜ]",
                    _ => ""
                };
                return $"Khay Gốm Ruột Chì {Grade} (còn {Mathf.Clamp(RemainingLeads, 0, 4)}/4 sợi){stateTag}{boxTag}";
            }
            if (PartKind == RawPartKind.CedarTopHalf) return "Nắp Gỗ Cedar (Đã duỗi phẳng)";
            if (PartKind == RawPartKind.FerruleKit) return "Bộ Vòng Kim Loại & Tẩy";

            return Stage switch
            {
                PencilStage.RawBlock => IsWoodRuined
                    ? "[PHÔI NỨT VỠ - HỎNG] Vứt vào Thùng Phế Liệu [E]"
                    : $"Gỗ Cedar thô [Vân {WoodGrainAngleDeg:+0.0;-0.0;0.0}° | {GetMoistureShortLabel()} | Cứng {WoodHardness:0.0}x]",
                PencilStage.Grooved => IsWoodRuined
                    ? "[PHÔI NỨT VỠ - HỎNG] Vứt vào Thùng Phế Liệu [E]"
                    : "Gỗ đã tạo rãnh (Lắp chì / Làm nắp úp)",
                PencilStage.LeadFitted => $"Gỗ đã lắp lõi ({Grade})",
                PencilStage.Glued => "Gỗ đã bôi keo",
                PencilStage.Assembled => "Phôi bút vừa ghép",
                PencilStage.Trimmed => "Phôi bút đang mài thân",
                PencilStage.Sanded => IsTipSharpened ? "Bút gỗ mộc đã chuốt nhọn" : "Bút gỗ mộc đã mài (Chưa chuốt nhọn)",
                PencilStage.Painted => $"Bút đã sơn ({GetColorName(Color)})",
                _ => $"Bút chì {GetColorName(Color)} {Grade}{boxTag}{(IsTipSharpened ? "" : " (Chưa chuốt)")} [Điểm {Quality.TotalScore} - Hạng {Quality.Grade}]"
            };
        }

        public static string GetColorName(PencilColor c) => c switch
        {
            PencilColor.Yellow => "Vàng",
            PencilColor.Red => "Đỏ",
            PencilColor.Black => "Đen",
            PencilColor.Teal => "Xanh Ngọc",
            PencilColor.Green => "Xanh Lá",
            PencilColor.Orange => "Cam",
            PencilColor.White => "Trắng",
            _ => "Gỗ thô"
        };

        public static Color GetUnityColor(PencilColor c) => c switch
        {
            PencilColor.Yellow => new Color(0.97f, 0.78f, 0.14f),
            PencilColor.Red => new Color(0.84f, 0.22f, 0.20f),
            PencilColor.Black => new Color(0.14f, 0.15f, 0.17f),
            PencilColor.Teal => new Color(0.18f, 0.68f, 0.72f),
            PencilColor.Green => new Color(0.20f, 0.62f, 0.30f),
            PencilColor.Orange => new Color(0.92f, 0.44f, 0.12f),
            PencilColor.White => new Color(0.94f, 0.93f, 0.89f),
            _ => new Color(0.76f, 0.56f, 0.36f)
        };

        private static Transform SpawnArtPart(
            string resPath, string name, Transform parent, PrimitiveType fallbackType,
            Vector3 fallbackPos, Vector3 fallbackScale, Material fallbackMat, bool rotZ90 = false)
        {
            var prefab = Resources.Load<GameObject>(resPath);
            if (prefab != null)
            {
                var inst = Instantiate(prefab, parent, false);
                inst.name = name;
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                foreach (var c in inst.GetComponentsInChildren<Collider>(true))
                    Destroy(c);
                return inst.transform;
            }
            var tr = CreatePrim(fallbackType, name, parent, fallbackPos, fallbackScale, fallbackMat);
            if (rotZ90) tr.localRotation = Quaternion.Euler(0f, 0f, 90f);
            return tr;
        }

        private void OnDestroy()
        {
            if (_runtimeWoodTex != null) Destroy(_runtimeWoodTex);
            if (_carveMesh != null) Destroy(_carveMesh);
        }

        private void EnsureDenseCarveMesh(Texture2D cedarSrc)
        {
            if (_carveMf == null || _carveGridInitialized) return;
            _carveGridInitialized = true;
            _heightGrid = new float[GridX + 1, GridZ + 1];
            _splinterGrid = new bool[GridX + 1, GridZ + 1];

            const float botY = 0.0040f;
            const float topY = 0.0145f;
            const float halfW = 0.0260f;

            int topCount = (GridX + 1) * (GridZ + 1);
            int skirtSideVerts = (GridX + 1) * 4;
            int skirtEndVerts = (GridZ + 1) * 4;
            int totalVerts = topCount + skirtSideVerts + skirtEndVerts;

            _carveVerts = new Vector3[totalVerts];
            _carveUvs = new Vector2[totalVerts];

            for (int ix = 0; ix <= GridX; ix++)
            {
                float u = ix / (float)GridX;
                float x = Mathf.Lerp(-0.149f, 0.149f, u);
                for (int iz = 0; iz <= GridZ; iz++)
                {
                    float v = iz / (float)GridZ;
                    float z = Mathf.Lerp(-halfW, halfW, v);
                    int idx = ix * (GridZ + 1) + iz;
                    _carveVerts[idx] = new Vector3(x, topY, z);
                    _carveUvs[idx] = new Vector2(u, v);
                }
            }

            var tris = new System.Collections.Generic.List<int>(GridX * GridZ * 6 + (GridX + GridZ) * 12);
            for (int ix = 0; ix < GridX; ix++)
            {
                for (int iz = 0; iz < GridZ; iz++)
                {
                    int v00 = ix * (GridZ + 1) + iz;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * (GridZ + 1) + iz;
                    int v11 = v10 + 1;
                    tris.Add(v00); tris.Add(v01); tris.Add(v11);
                    tris.Add(v00); tris.Add(v11); tris.Add(v10);
                }
            }

            // Two watertight Z side skirts (-halfW and +halfW)
            int cursor = topCount;
            for (int side = 0; side < 2; side++)
            {
                float z = side == 0 ? -halfW : halfW;
                int sBase = cursor;
                for (int ix = 0; ix <= GridX; ix++)
                {
                    float u = ix / (float)GridX;
                    float x = Mathf.Lerp(-0.149f, 0.149f, u);
                    _carveVerts[cursor] = new Vector3(x, botY, z);
                    _carveUvs[cursor] = new Vector2(u, 0.05f);
                    cursor++;
                    _carveVerts[cursor] = new Vector3(x, topY, z);
                    _carveUvs[cursor] = new Vector2(u, 0.25f);
                    cursor++;
                }
                for (int ix = 0; ix < GridX; ix++)
                {
                    int b0 = sBase + ix * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                    if (side == 0) { tris.Add(b0); tris.Add(t0); tris.Add(t1); tris.Add(b0); tris.Add(t1); tris.Add(b1); }
                    else { tris.Add(b0); tris.Add(t1); tris.Add(t0); tris.Add(b0); tris.Add(b1); tris.Add(t1); }
                }
            }

            // Two watertight X end caps (-0.149 and +0.149)
            for (int end = 0; end < 2; end++)
            {
                float x = end == 0 ? -0.149f : 0.149f;
                float uEdge = end == 0 ? 0.02f : 0.98f;
                int eBase = cursor;
                for (int iz = 0; iz <= GridZ; iz++)
                {
                    float v = iz / (float)GridZ;
                    float z = Mathf.Lerp(-halfW, halfW, v);
                    _carveVerts[cursor] = new Vector3(x, botY, z);
                    _carveUvs[cursor] = new Vector2(uEdge, v);
                    cursor++;
                    _carveVerts[cursor] = new Vector3(x, topY, z);
                    _carveUvs[cursor] = new Vector2(uEdge, v);
                    cursor++;
                }
                for (int iz = 0; iz < GridZ; iz++)
                {
                    int b0 = eBase + iz * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
                    if (end == 0) { tris.Add(b0); tris.Add(t1); tris.Add(t0); tris.Add(b0); tris.Add(b1); tris.Add(t1); }
                    else { tris.Add(b0); tris.Add(t0); tris.Add(t1); tris.Add(b0); tris.Add(t1); tris.Add(b1); }
                }
            }

            _carveTris = tris.ToArray();
            _carveMesh = new Mesh { name = "CarvedWoodDenseGrid" };
            _carveMesh.MarkDynamic();
            _carveMesh.vertices = _carveVerts;
            _carveMesh.uv = _carveUvs;
            _carveMesh.triangles = _carveTris;
            _carveMesh.RecalculateNormals();
            _carveMesh.RecalculateTangents();
            _carveMesh.RecalculateBounds();
            _carveMf.sharedMesh = _carveMesh;
            if (_carveCol != null) _carveCol.sharedMesh = _carveMesh;

            // Runtime 1024x256 wood wear texture (knots, grain slant, moisture, center pencil guide, freshly carved wood)
            _runtimeWoodTex = new Texture2D(WoodTexW, WoodTexH, TextureFormat.RGBA32, true)
            {
                filterMode = FilterMode.Trilinear,
                wrapMode = TextureWrapMode.Clamp,
                anisoLevel = 16,
                mipMapBias = -0.35f
            };
            _woodPixels = new Color32[WoodTexW * WoodTexH];
            _woodBaseClean = new Color32[WoodTexW * WoodTexH];
            BuildCleanWoodBaseBuffer(cedarSrc);
            RepaintWoodBaseDetails();
            if (_matCedarMatch != null)
            {
                if (_matCedarMatch.HasProperty("_BaseMap")) _matCedarMatch.SetTexture("_BaseMap", _runtimeWoodTex);
                _matCedarMatch.mainTexture = _runtimeWoodTex;
            }
        }

        private void BuildCleanWoodBaseBuffer(Texture2D src)
        {
            Color32[] srcPx = null;
            int sw = 0, sh = 0;
            if (src != null && src.isReadable)
            {
                srcPx = src.GetPixels32();
                sw = src.width;
                sh = src.height;
            }
            float ang = WoodGrainAngleDeg * 0.45f * Mathf.Deg2Rad;
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);

            for (int y = 0; y < WoodTexH; y++)
            {
                float v = y / (float)(WoodTexH - 1);
                for (int x = 0; x < WoodTexW; x++)
                {
                    float u = x / (float)(WoodTexW - 1);
                    Color c;
                    if (srcPx != null && sw > 0 && sh > 0)
                    {
                        float rx = (u - 0.5f) * ca - (v - 0.5f) * sa * 0.25f + 0.5f;
                        float ry = (u - 0.5f) * sa * 1.4f + (v - 0.5f) * ca * 0.45f + 0.5f;
                        int sx = Mathf.Clamp(Mathf.RoundToInt(Mathf.Repeat(rx, 1f) * (sw - 1)), 0, sw - 1);
                        int sy = Mathf.Clamp(Mathf.RoundToInt(Mathf.Repeat(ry, 1f) * (sh - 1)), 0, sh - 1);
                        c = srcPx[sy * sw + sx];
                    }
                    else
                    {
                        float gWave = Mathf.Sin((v * 26f + u * Mathf.Tan(ang) * 4f) + Mathf.Sin(u * 14f) * 0.6f);
                        float shade = 0.88f + 0.12f * gWave;
                        c = new Color(0.76f * shade, 0.54f * shade, 0.36f * shade, 1f);
                    }
                    _woodBaseClean[y * WoodTexW + x] = c;
                }
            }
        }

        private void RepaintWoodBaseDetails()
        {
            if (_woodBaseClean == null || _woodPixels == null || _runtimeWoodTex == null) return;
            System.Array.Copy(_woodBaseClean, _woodPixels, _woodPixels.Length);

            void PaintKnot(int seg, float zBias)
            {
                if (seg < 0 || seg >= CarveSegCount) return;
                float cu = (seg + 0.5f) / CarveSegCount;
                float cv = 0.5f + zBias;
                for (int y = 0; y < WoodTexH; y++)
                {
                    float dv = (y / (float)(WoodTexH - 1) - cv) / 0.18f;
                    for (int x = 0; x < WoodTexW; x++)
                    {
                        float du = (x / (float)(WoodTexW - 1) - cu) / 0.042f;
                        float d = Mathf.Sqrt(du * du + dv * dv);
                        if (d >= 1.35f) continue;
                        float core = Mathf.Clamp01(1f - d / 0.55f);
                        float rings = Mathf.Clamp01(1f - d / 1.35f) * (0.55f + 0.45f * Mathf.Sin(d * 18f));
                        float w = Mathf.Clamp01(core * 0.85f + rings * 0.42f);
                        Color32 src = _woodPixels[y * WoodTexW + x];
                        Color knotCol = UnityEngine.Color.Lerp(new Color(0.36f, 0.21f, 0.12f), new Color(0.20f, 0.11f, 0.07f), core);
                        _woodPixels[y * WoodTexW + x] = UnityEngine.Color.Lerp(src, knotCol, w * 0.82f);
                    }
                }
            }

            if (KnotSeg >= 0) PaintKnot(KnotSeg, 0.22f);
            if (KnotSeg2 >= 0) PaintKnot(KnotSeg2, -0.04f);

            // Weak fiber pale patch
            if (WeakSeg >= 0)
            {
                float cu = (WeakSeg + 0.5f) / CarveSegCount;
                for (int y = 0; y < WoodTexH; y++)
                {
                    float dv = (y / (float)(WoodTexH - 1) - 0.5f) / 0.34f;
                    for (int x = 0; x < WoodTexW; x++)
                    {
                        float du = (x / (float)(WoodTexW - 1) - cu) / 0.045f;
                        float d = Mathf.Sqrt(du * du + dv * dv);
                        if (d < 1.0f)
                        {
                            float w = (1f - d) * 0.36f;
                            _woodPixels[y * WoodTexW + x] = UnityEngine.Color.Lerp(_woodPixels[y * WoodTexW + x], new Color(0.88f, 0.78f, 0.62f), w);
                        }
                    }
                }
            }

            // Damp moisture stain blotch
            if (WoodMoisture > 0.56f)
            {
                float dampStr = Mathf.Lerp(0.18f, 0.52f, Mathf.InverseLerp(0.56f, 0.90f, WoodMoisture));
                for (int y = 0; y < WoodTexH; y++)
                {
                    float v = y / (float)(WoodTexH - 1);
                    float dv = (v - 0.5f) / 0.42f;
                    for (int x = 0; x < WoodTexW; x++)
                    {
                        float u = x / (float)(WoodTexW - 1);
                        float du = (u - 0.52f) / 0.40f;
                        float d = Mathf.Sqrt(du * du + dv * dv);
                        if (d < 1.0f)
                        {
                            float w = (1f - d * d) * dampStr;
                            _woodPixels[y * WoodTexW + x] = UnityEngine.Color.Lerp(_woodPixels[y * WoodTexW + x], new Color(0.24f, 0.21f, 0.18f), w);
                        }
                    }
                }
            }

            // Thin subtle carpenter's graphite center guide line
            int midY = WoodTexH / 2;
            for (int x = 10; x < WoodTexW - 10; x++)
            {
                int idx = midY * WoodTexW + x;
                _woodPixels[idx] = UnityEngine.Color.Lerp(_woodPixels[idx], new Color(0.25f, 0.25f, 0.27f), 0.52f);
            }

            _runtimeWoodTex.SetPixels32(_woodPixels);
            _runtimeWoodTex.Apply(true, false);
        }

        public bool ApplyCarveBrush(float knifeLocalX, float knifeLocalZ, float addDepth, bool splintered)
        {
            if (!_carveGridInitialized) EnsureDenseCarveMesh(Resources.Load<Texture2D>("Art/T_CedarWood_Base"));
            if (_heightGrid == null) return false;
            _hasHeightGridEdits = true;

            const float halfLen = 0.149f;
            const float halfW = 0.0260f;
            float rx = 0.0155f;
            float rz = splintered ? 0.0094f : 0.0074f;

            int ixMin = Mathf.Max(0, Mathf.FloorToInt(((knifeLocalX - rx + halfLen) / (halfLen * 2f)) * GridX));
            int ixMax = Mathf.Min(GridX, Mathf.CeilToInt(((knifeLocalX + rx + halfLen) / (halfLen * 2f)) * GridX));
            int izMin = Mathf.Max(0, Mathf.FloorToInt(((knifeLocalZ - rz + halfW) / (halfW * 2f)) * GridZ));
            int izMax = Mathf.Min(GridZ, Mathf.CeilToInt(((knifeLocalZ + rz + halfW) / (halfW * 2f)) * GridZ));

            bool changed = false;
            for (int ix = ixMin; ix <= ixMax; ix++)
            {
                float vx = Mathf.Lerp(-halfLen, halfLen, ix / (float)GridX);
                float tx = Mathf.Abs(vx - knifeLocalX) / rx;
                if (tx >= 1f) continue;
                float wx = 1f - tx * tx * (3f - 2f * tx);

                for (int iz = izMin; iz <= izMax; iz++)
                {
                    float vz = Mathf.Lerp(-halfW, halfW, iz / (float)GridZ);
                    float tz = Mathf.Abs(vz - knifeLocalZ) / rz;
                    if (tz >= 1f) continue;
                    // Concave smooth U-channel cross-section
                    float wz = 1f - tz * tz * (3f - 2f * tz);

                    float prev = _heightGrid[ix, iz];
                    float next = Mathf.Clamp(prev + addDepth * wx * wz, 0f, 1.20f);
                    if (next > prev + 0.001f || (splintered && !_splinterGrid[ix, iz]))
                    {
                        _heightGrid[ix, iz] = next;
                        if (splintered) _splinterGrid[ix, iz] = true;
                        changed = true;
                    }
                }
            }

            if (!changed) return false;

            // Sync logical CarveSegCount (20 segments) from the dense heightmap so all scoring/UI stays 100% intact
            int colsPerSeg = GridX / CarveSegCount;
            for (int s = 0; s < CarveSegCount; s++)
            {
                int c0 = s * colsPerSeg;
                int c1 = (s == CarveSegCount - 1) ? GridX : (s + 1) * colsPerSeg;
                float peakDepth = 0f;
                float weightedZ = 0f;
                float weightSum = 0f;
                bool anySp = false;

                for (int ix = c0; ix <= c1; ix++)
                {
                    for (int iz = 0; iz <= GridZ; iz++)
                    {
                        float d = _heightGrid[ix, iz];
                        if (d > peakDepth) peakDepth = d;
                        if (d > 0.05f)
                        {
                            float vz = Mathf.Lerp(-halfW, halfW, iz / (float)GridZ);
                            weightedZ += vz * d;
                            weightSum += d;
                        }
                        if (_splinterGrid[ix, iz] && d > 0.12f) anySp = true;
                    }
                }
                SegDepth[s] = peakDepth;
                if (weightSum > 0.001f) SegOffsetZ[s] = Mathf.Clamp(weightedZ / weightSum, -0.013f, 0.013f);
                if (anySp) SegSplintered[s] = true;
            }

            // Paint fresh carved inner wood & shadow shading directly onto affected texture strip
            PaintWoodPixelsFromGrid(
                Mathf.FloorToInt((ixMin / (float)GridX) * (WoodTexW - 1)),
                Mathf.CeilToInt((ixMax / (float)GridX) * (WoodTexW - 1)),
                Mathf.FloorToInt((izMin / (float)GridZ) * (WoodTexH - 1)),
                Mathf.CeilToInt((izMax / (float)GridZ) * (WoodTexH - 1))
            );
            ApplyHeightGridToMeshVertices();
            return true;
        }

        private void PaintWoodPixelsFromGrid(int px0, int px1, int py0, int py1)
        {
            if (_woodPixels == null || _woodBaseClean == null || _runtimeWoodTex == null) return;
            px0 = Mathf.Clamp(px0, 0, WoodTexW - 1);
            px1 = Mathf.Clamp(px1, 0, WoodTexW - 1);
            py0 = Mathf.Clamp(py0, 0, WoodTexH - 1);
            py1 = Mathf.Clamp(py1, 0, WoodTexH - 1);

            for (int y = py0; y <= py1; y++)
            {
                float fz = (y / (float)(WoodTexH - 1)) * GridZ;
                int iz0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, GridZ - 1);
                float tz = fz - iz0;
                for (int x = px0; x <= px1; x++)
                {
                    float fx = (x / (float)(WoodTexW - 1)) * GridX;
                    int ix0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, GridX - 1);
                    float tx = fx - ix0;

                    float d00 = _heightGrid[ix0, iz0];
                    float d10 = _heightGrid[ix0 + 1, iz0];
                    float d01 = _heightGrid[ix0, iz0 + 1];
                    float d11 = _heightGrid[ix0 + 1, iz0 + 1];
                    float d = Mathf.Lerp(Mathf.Lerp(d00, d10, tx), Mathf.Lerp(d01, d11, tx), tz);
                    if (d <= 0.02f) continue;

                    bool sp = _splinterGrid[ix0, iz0] || _splinterGrid[ix0 + 1, iz0] || d > 1.04f;
                    int idx = y * WoodTexW + x;
                    UnityEngine.Color baseCol = _woodPixels[idx];
                    if (sp)
                    {
                        UnityEngine.Color tearCol = new UnityEngine.Color(0.26f, 0.13f, 0.09f);
                        _woodPixels[idx] = UnityEngine.Color.Lerp(baseCol, tearCol, Mathf.Clamp01(0.55f + (d - 0.5f) * 0.4f));
                    }
                    else
                    {
                        // Deep shadowed center trench + warm golden lower bevel lip
                        Color coreShadow = new Color(0.22f, 0.11f, 0.06f);
                        Color lowerLip = new Color(0.86f, 0.62f, 0.36f);
                        float lipFactor = Mathf.SmoothStep(0f, 1f, 1f - Mathf.Abs(d - 0.28f) / 0.28f);
                        Color grooveTint = UnityEngine.Color.Lerp(coreShadow, lowerLip, lipFactor * 0.72f);
                        _woodPixels[idx] = UnityEngine.Color.Lerp(baseCol, grooveTint, Mathf.Clamp01(0.45f + d * 0.50f));
                    }
                }
            }
            _runtimeWoodTex.SetPixels32(_woodPixels);
            _runtimeWoodTex.Apply(true, false);
        }

        private void ApplyHeightGridToMeshVertices()
        {
            if (_carveMesh == null || _carveVerts == null || _heightGrid == null) return;
            const float topY = 0.0145f;
            const float targetFloorY = 0.0022f;
            const float overFloorY = 0.0026f;

            for (int ix = 0; ix <= GridX; ix++)
            {
                for (int iz = 0; iz <= GridZ; iz++)
                {
                    float d = Mathf.Clamp(_heightGrid[ix, iz], 0f, 1.20f);
                    float y = d > 1f
                        ? Mathf.Lerp(targetFloorY, overFloorY, Mathf.Clamp01((d - 1f) * 5f))
                        : Mathf.Lerp(topY, targetFloorY, d);
                    int idx = ix * (GridZ + 1) + iz;
                    var v = _carveVerts[idx];
                    v.y = y;
                    _carveVerts[idx] = v;
                }
            }

            _carveMesh.vertices = _carveVerts;
            _carveMesh.RecalculateNormals();
            _carveMesh.RecalculateTangents();
            _carveMesh.RecalculateBounds();
            if (_carveCol != null && _carveCol.enabled)
            {
                _carveCol.sharedMesh = null;
                _carveCol.sharedMesh = _carveMesh;
            }
        }

        public void RebuildCarvedMesh()
        {
            if (_carveMf == null) return;
            if (!_carveGridInitialized) EnsureDenseCarveMesh(Resources.Load<Texture2D>("Art/T_CedarWood_Base"));

            // If SegDepth was mutated externally (e.g. Stage >= Grooved or automated script), project smoothly into dense grid
            if (!_hasHeightGridEdits && HasAnyCarvedSegments)
            {
                const float halfLen = 0.149f;
                const float halfW = 0.0260f;
                for (int ix = 0; ix <= GridX; ix++)
                {
                    float vx = Mathf.Lerp(-halfLen, halfLen, ix / (float)GridX);
                    float fs = ((vx + halfLen) / (halfLen * 2f)) * (CarveSegCount - 1);
                    int s0 = Mathf.Clamp(Mathf.FloorToInt(fs), 0, CarveSegCount - 1);
                    int s1 = Mathf.Min(CarveSegCount - 1, s0 + 1);
                    float t = fs - s0;
                    float segD = Mathf.Lerp(SegDepth[s0], SegDepth[s1], t);
                    float segZ = Mathf.Lerp(SegOffsetZ[s0], SegOffsetZ[s1], t);
                    bool sp = SegSplintered[s0] || SegSplintered[s1];
                    float rz = sp ? 0.0094f : 0.0074f;

                    for (int iz = 0; iz <= GridZ; iz++)
                    {
                        float vz = Mathf.Lerp(-halfW, halfW, iz / (float)GridZ);
                        float tz = Mathf.Abs(vz - segZ) / rz;
                        if (tz < 1f && segD > 0.02f)
                        {
                            float wz = 1f - tz * tz * (3f - 2f * tz);
                            _heightGrid[ix, iz] = segD * wz;
                            _splinterGrid[ix, iz] = sp;
                        }
                        else
                        {
                            _heightGrid[ix, iz] = 0f;
                            _splinterGrid[ix, iz] = false;
                        }
                    }
                }
                PaintWoodPixelsFromGrid(0, WoodTexW - 1, 0, WoodTexH - 1);
            }

            ApplyHeightGridToMeshVertices();
        }

        private void BuildDeformableDoughMesh(MeshFilter mf)
        {
            const int rings = 16;
            const int sectors = 24;
            int vertCount = (rings + 1) * (sectors + 1);
            _doughBaseDirs = new Vector3[vertCount];
            _doughVerts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            var tris = new System.Collections.Generic.List<int>(rings * sectors * 6);

            for (int r = 0; r <= rings; r++)
            {
                float v = r / (float)rings;
                float phi = v * Mathf.PI;
                for (int s = 0; s <= sectors; s++)
                {
                    float u = s / (float)sectors;
                    float theta = u * Mathf.PI * 2f;
                    // Unit sphere direction (aligned along X for rolling elongation!)
                    float nx = Mathf.Cos(phi);
                    float sinPhi = Mathf.Sin(phi);
                    float ny = sinPhi * Mathf.Sin(theta);
                    float nz = sinPhi * Mathf.Cos(theta);
                    int idx = r * (sectors + 1) + s;
                    _doughBaseDirs[idx] = new Vector3(nx, ny, nz);
                    _doughVerts[idx] = _doughBaseDirs[idx] * 0.045f;
                    uvs[idx] = new Vector2(u, v);
                }
            }
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < sectors; s++)
                {
                    int v00 = r * (sectors + 1) + s;
                    int v01 = v00 + 1;
                    int v10 = (r + 1) * (sectors + 1) + s;
                    int v11 = v10 + 1;
                    tris.Add(v00); tris.Add(v11); tris.Add(v10);
                    tris.Add(v00); tris.Add(v01); tris.Add(v11);
                }
            }

            _doughMesh = new Mesh { name = "BakeryDoughSoftMesh" };
            _doughMesh.MarkDynamic();
            _doughMesh.vertices = _doughVerts;
            _doughMesh.uv = uvs;
            _doughMesh.triangles = tris.ToArray();
            _doughMesh.RecalculateNormals();
            _doughMesh.RecalculateBounds();
            mf.sharedMesh = _doughMesh;
        }

        private void UpdateDoughDeformation()
        {
            if (_doughMesh == null || _doughBaseDirs == null || _doughVerts == null) return;
            float sq = Mathf.Clamp01(LiveKneadSquish);
            float roll = Mathf.Clamp01(LiveRollStretch);
            float lumpAmt = (1f - Mathf.Clamp01(MixHomogeneity)) * (1f - roll);
            float phase = Time.time * 5.2f;

            // Morph smoothly from chubby baker's dough ball (radius ~0.044) -> slender cylindrical lead rod (halfLen 0.128, rad 0.0115)
            float cyl = Mathf.SmoothStep(0f, 1f, roll);
            float halfLenX = Mathf.Lerp(0.046f, 0.126f, cyl);
            float radYZ = Mathf.Lerp(0.042f, 0.0125f, cyl);
            float sqY = 1f - sq * (roll > 0.05f ? 0.22f : 0.36f);
            float sqZ = 1f / Mathf.Sqrt(Mathf.Max(0.50f, sqY));

            for (int i = 0; i < _doughBaseDirs.Length; i++)
            {
                Vector3 d = _doughBaseDirs[i];
                float lump = lumpAmt > 0.01f
                    ? (Mathf.Sin(d.x * 9f + phase) * Mathf.Cos(d.z * 8f - phase * 0.7f) + Mathf.Sin(d.y * 11f)) * 0.0048f * lumpAmt
                    : 0f;

                // Clean pinch-free capsule puff along X during rolling (no singularity at poles!)
                float barrelPuff = Mathf.Lerp(1f, 1f + 0.28f * (1f - d.x * d.x), cyl);
                float endPush = Mathf.Lerp(d.x, Mathf.Sign(d.x) * Mathf.Sqrt(Mathf.Abs(d.x)), cyl * 0.55f);

                float vx = endPush * halfLenX * Mathf.Lerp(1f, sqZ, 1f - cyl) + lump;
                float vy = d.y * radYZ * barrelPuff * sqY + lump * 0.6f;
                float vz = d.z * radYZ * barrelPuff * sqZ + lump;

                // Ground bottom cleanly onto bowl/pastry board surface
                float floorY = -radYZ * 0.80f;
                if (vy < floorY) vy = Mathf.Lerp(vy, floorY, 0.75f);
                _doughVerts[i] = new Vector3(vx, vy, vz);
            }

            _doughMesh.vertices = _doughVerts;
            _doughMesh.RecalculateNormals();
            _doughMesh.RecalculateBounds();
        }

        private void UpdateDoughMarbleTexture(float g01, float wet01, float mix01)
        {
            if (_matDough == null) return;
            if (_doughTex != null
                && Mathf.Abs(mix01 - _lastDoughTexMix) < 0.025f
                && Mathf.Abs(g01 - _lastDoughTexGraphite) < 0.025f
                && Mathf.Abs(wet01 - _lastDoughTexWet) < 0.04f)
                return;

            const int size = 64;
            if (_doughTex == null)
            {
                _doughTex = new Texture2D(size, size, TextureFormat.RGBA32, false)
                {
                    name = "DoughMarbleTex",
                    wrapMode = TextureWrapMode.Repeat,
                    filterMode = FilterMode.Bilinear
                };
                _doughTexPixels = new Color32[size * size];
                if (_matDough.HasProperty("_BaseMap")) _matDough.SetTexture("_BaseMap", _doughTex);
                if (_matDough.HasProperty("_MainTex")) _matDough.SetTexture("_MainTex", _doughTex);
            }

            _lastDoughTexMix = mix01;
            _lastDoughTexGraphite = g01;
            _lastDoughTexWet = wet01;

            // Unmixed: distinct black charcoal graphite + white kaolin clay swirls
            // Mixed (mix01 -> 1): smoothly blends into uniform cool graphite-clay GREY (no warm yellow tint!)
            float greyBase = Mathf.Lerp(0.54f, 0.23f, g01) * Mathf.Lerp(1.0f, 0.74f, wet01);
            float blackVal = 0.07f * Mathf.Lerp(1.0f, 0.75f, wet01);
            float whiteVal = 0.88f * Mathf.Lerp(1.0f, 0.80f, wet01);
            float splitThreshold = Mathf.Lerp(0.38f, 0.68f, g01);
            float blendToGrey = Mathf.SmoothStep(0f, 1f, mix01);

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float swirl = Mathf.Sin((u * 3.0f + Mathf.Sin(v * 6.283f) * 0.45f) * 6.283f) * 0.5f + 0.5f;
                    float fine = Mathf.Sin((u * 9.0f - v * 7.0f) * 6.283f) * 0.22f
                               + Mathf.Cos((u * 13.0f + v * 11.0f) * 6.283f) * 0.14f;
                    float n = Mathf.Clamp01(swirl + fine);
                    float rawBW = n < splitThreshold ? blackVal : whiteVal;
                    float streak = Mathf.Lerp(rawBW, greyBase, blendToGrey);
                    // Subtle cool-neutral graphite grey (tiny blue bias so warm workshop light keeps it crisp grey!)
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(streak * 246f), 0, 255);
                    byte gr = (byte)Mathf.Clamp(Mathf.RoundToInt(streak * 250f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(streak * 255f), 0, 255);
                    _doughTexPixels[y * size + x] = new Color32(r, gr, b, 255);
                }
            }
            _doughTex.SetPixels32(_doughTexPixels);
            _doughTex.Apply(false, false);
        }

        public void SetLeadCoreAnimOffset(float liftY, float pullOutZ, float tiltZDeg)
        {
            if (_leadCore == null) return;
            float xShift = Quality.LeadMisaligned ? 0.018f : 0f;
            float zShift = (Quality.LeadMisaligned ? 0.006f : 0f) + pullOutZ;
            _leadCore.localPosition = new Vector3(xShift, liftY, zShift);
            _leadCore.localRotation = Quaternion.Euler(0f, 0f, tiltZDeg);
        }

        public void SetTopWoodAnimOffset(float liftY, float tiltXDeg)
        {
            if (_topWood == null) return;
            _topWood.localPosition = new Vector3(0f, liftY, 0f);
            _topWood.localRotation = Quaternion.Euler(tiltXDeg, 0f, 0f);
        }

        public void ResetGlueSegs()
        {
            for (int i = 0; i < GlueSegFill.Length; i++) GlueSegFill[i] = 0f;
        }

        public void ResetLatheSegs()
        {
            for (int i = 0; i < LatheSegRound.Length; i++) LatheSegRound[i] = 0f;
        }

        private void BuildLatheBodyMesh(Transform parent)
        {
            var go = new GameObject("LatheBody");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _matCedarMatch != null ? _matCedarMatch : _matWood;

            const int segsX = 16;
            const int segsR = 24; // Multiple of 8 -> hits exact 45/135/225/315 deg square corners cleanly at roundT=0!
            int ringStride = segsR + 1;
            int bodyVerts = (segsX + 1) * ringStride;
            // +2 center cap vertices so both ends are solid
            _latheVerts = new Vector3[bodyVerts + 2];
            var uvs = new Vector2[bodyVerts + 2];
            var tris = new System.Collections.Generic.List<int>();

            for (int ix = 0; ix <= segsX; ix++)
            {
                float u = (float)ix / segsX;
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float v = (float)ir / segsR;
                    // Continuous 0..1 wood grain along full pencil length (zero mid-barrel UV seam!)
                    uvs[ix * ringStride + ir] = new Vector2(u, v);
                }
            }
            uvs[bodyVerts] = new Vector2(0.5f, 0.5f);
            uvs[bodyVerts + 1] = new Vector2(0.5f, 0.5f);

            for (int ix = 0; ix < segsX; ix++)
            {
                for (int ir = 0; ir < segsR; ir++)
                {
                    int v00 = ix * ringStride + ir;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * ringStride + ir;
                    int v11 = v10 + 1;
                    tris.Add(v00); tris.Add(v10); tris.Add(v11);
                    tris.Add(v00); tris.Add(v11); tris.Add(v01);
                }
            }
            // Left cap (-X) and Right cap (+X)
            int leftCenter = bodyVerts;
            int rightCenter = bodyVerts + 1;
            int rightRingStart = segsX * ringStride;
            for (int ir = 0; ir < segsR; ir++)
            {
                tris.Add(leftCenter); tris.Add(ir); tris.Add(ir + 1);
                tris.Add(rightCenter); tris.Add(rightRingStart + ir + 1); tris.Add(rightRingStart + ir);
            }

            _latheMesh = new Mesh { name = "LatheBodyMesh" };
            _latheMesh.MarkDynamic();
            _latheMesh.vertices = _latheVerts;
            _latheMesh.uv = uvs;
            _latheMesh.triangles = tris.ToArray();
            mf.sharedMesh = _latheMesh;
            _latheBody = go.transform;
            _latheBody.gameObject.SetActive(false);
            UpdateLatheDeformation();
        }

        private void UpdateLatheDeformation()
        {
            if (_latheMesh == null || _latheVerts == null) return;
            const int segsX = 16;
            const int segsR = 24;
            int ringStride = segsR + 1;
            int bodyVerts = (segsX + 1) * ringStride;
            // Exact length of pressed wood block (-0.150..+0.150); trims front collar cleanly without squishing as wood is shaved off!
            float minX = TipSharpness >= 0.02f ? GetCollarLocalX() : (-0.150f + Mathf.Clamp(SharpenedLengthLoss, 0f, 0.58f) * 0.19f);
            float maxX = 0.150f;
            float crookedAmp = TipSharpness >= 0.08f ? (1f - Mathf.Clamp01(TipSymmetry)) * 0.014f : 0f;

            for (int ix = 0; ix <= segsX; ix++)
            {
                float tX = (float)ix / segsX;
                float rLeft = LatheSegRound[Mathf.Clamp(ix - 1, 0, segsX - 1)];
                float rRight = LatheSegRound[Mathf.Clamp(ix, 0, segsX - 1)];
                float roundT = Mathf.Clamp01(0.5f * (rLeft + rRight));
                float overThin = Mathf.Max(0f, 0.5f * (rLeft + rRight) - 1f);
                float targetRad = Mathf.Max(0.0145f, 0.0195f - overThin * 0.0055f);
                float smoothT = Mathf.SmoothStep(0f, 1f, roundT);
                // Seamless vertical centerline: matches pressed BaseWood+TopWood (+0.009) -> rounded WoodCone/Ferrule (+0.010)!
                float centerY = Mathf.Lerp(0.009f, 0.010f, smoothT);

                for (int ir = 0; ir <= segsR; ir++)
                {
                    float ang = ((float)ir / segsR) * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang);
                    float sa = Mathf.Sin(ang);
                    float ringMinX = minX + Mathf.Sin(ang + 0.7f) * crookedAmp;
                    float x = Mathf.Lerp(ringMinX, maxX, tX);
                    // At roundT=0: exact crisp 90-deg pressed cedar block (0.044 H x 0.044 W, Y=[-0.013..+0.031], Z=[-0.022..+0.022])!
                    // At roundT=1: exact rounded cedar barrel (radius 0.0195, diameter 0.0390) matching Station 5 & Station 6!
                    float maxAxis = Mathf.Max(Mathf.Abs(ca), Mathf.Abs(sa));
                    float sqY = (sa / Mathf.Max(0.001f, maxAxis)) * 0.022f;
                    float sqZ = (ca / Mathf.Max(0.001f, maxAxis)) * 0.022f;
                    float rdY = sa * targetRad;
                    float rdZ = ca * targetRad;
                    _latheVerts[ix * ringStride + ir] = new Vector3(x, centerY + Mathf.Lerp(sqY, rdY, smoothT), Mathf.Lerp(sqZ, rdZ, smoothT));
                }
            }
            float capY = Mathf.Lerp(0.009f, 0.010f, Mathf.Clamp01(LatheSegRound[0]));
            _latheVerts[bodyVerts] = new Vector3(minX, capY, 0f);
            _latheVerts[bodyVerts + 1] = new Vector3(maxX, capY, 0f);

            _latheMesh.vertices = _latheVerts;
            _latheMesh.RecalculateNormals();
            _latheMesh.RecalculateBounds();
        }

        private const int PaintTexW = 256;
        private const int PaintTexH = 96;

        private void BuildPaintCanvasBarrel(Transform parent)
        {
            var go = new GameObject("PaintCanvasBarrel");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = Vector3.zero;
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();

            const int segsX = 24;
            const int segsR = 24;
            const float halfLen = 0.150f;
            const float rad = 0.0195f;
            const float centerY = 0.010f;
            int ringStride = segsR + 1;
            int bodyVerts = (segsX + 1) * ringStride;
            var verts = new Vector3[bodyVerts + 2];
            var uvs = new Vector2[bodyVerts + 2];
            var tris = new System.Collections.Generic.List<int>();

            for (int ix = 0; ix <= segsX; ix++)
            {
                float u = (float)ix / segsX;
                float x = Mathf.Lerp(-halfLen, halfLen, u);
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float v = (float)ir / segsR;
                    float ang = v * Mathf.PI * 2f;
                    // v=0.25 -> top (+Y facing brush), centered on unified pencil axis Y = +0.010!
                    verts[ix * ringStride + ir] = new Vector3(x, centerY + Mathf.Sin(ang) * rad, Mathf.Cos(ang) * rad);
                    uvs[ix * ringStride + ir] = new Vector2(u, v);
                }
            }
            verts[bodyVerts] = new Vector3(-halfLen, centerY, 0f);
            verts[bodyVerts + 1] = new Vector3(halfLen, centerY, 0f);
            uvs[bodyVerts] = new Vector2(0f, 0.5f);
            uvs[bodyVerts + 1] = new Vector2(1f, 0.5f);

            for (int ix = 0; ix < segsX; ix++)
            {
                for (int ir = 0; ir < segsR; ir++)
                {
                    int v00 = ix * ringStride + ir;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * ringStride + ir;
                    int v11 = v10 + 1;
                    tris.Add(v00); tris.Add(v10); tris.Add(v11);
                    tris.Add(v00); tris.Add(v11); tris.Add(v01);
                }
            }
            int rightStart = segsX * ringStride;
            for (int ir = 0; ir < segsR; ir++)
            {
                tris.Add(bodyVerts); tris.Add(ir); tris.Add(ir + 1);
                tris.Add(bodyVerts + 1); tris.Add(rightStart + ir + 1); tris.Add(rightStart + ir);
            }

            var mesh = new Mesh { name = "PaintCanvasBarrelMesh" };
            mesh.MarkDynamic();
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;
            _paintCanvasMesh = mesh;
            _paintCanvasVerts = verts;
            _paintCanvasUvs = uvs;

            _paintCanvasTex = new Texture2D(PaintTexW, PaintTexH, TextureFormat.RGBA32, false)
            {
                name = "LivePaintTex",
                wrapModeU = TextureWrapMode.Clamp,
                wrapModeV = TextureWrapMode.Repeat,
                filterMode = FilterMode.Bilinear
            };
            _paintCanvasPixels = new Color32[PaintTexW * PaintTexH];
            _paintCanvasMask = new bool[PaintTexW * PaintTexH];
            _matPaintCanvas = CreateMat(UnityEngine.Color.white, 0.24f, 0.0f);
            if (_matPaintCanvas.HasProperty("_BaseMap")) _matPaintCanvas.SetTexture("_BaseMap", _paintCanvasTex);
            if (_matPaintCanvas.HasProperty("_MainTex")) _matPaintCanvas.SetTexture("_MainTex", _paintCanvasTex);
            mr.sharedMaterial = _matPaintCanvas;

            _paintCanvasBarrel = go.transform;
            _paintCanvasBarrel.gameObject.SetActive(false);
            ResetPaintCanvas();
        }

        private float SampleSandedBarrelRadiusAtU(float u01)
        {
            float segF = Mathf.Clamp01(u01) * 15f;
            int s0 = Mathf.Clamp(Mathf.FloorToInt(segF), 0, 15);
            int s1 = Mathf.Clamp(s0 + 1, 0, 15);
            float segRound = Mathf.Lerp(LatheSegRound[s0], LatheSegRound[s1], segF - s0);
            float overThin = Mathf.Max(0f, segRound - 1f);
            return Mathf.Max(0.0145f, 0.0195f - overThin * 0.0055f);
        }

        private void UpdatePaintBarrelTrim(float collarX, float rightX, float crookedAmp)
        {
            if (_paintCanvasMesh == null || _paintCanvasVerts == null || _paintCanvasUvs == null) return;
            const int segsX = 24;
            const int segsR = 24;
            const float halfLen = 0.150f;
            const float centerY = 0.010f;
            int ringStride = segsR + 1;
            int bodyVerts = (segsX + 1) * ringStride;

            float safeRight = Mathf.Max(collarX + 0.014f, rightX);
            for (int ix = 0; ix <= segsX; ix++)
            {
                float tx = (float)ix / segsX;
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float v = (float)ir / segsR;
                    float ang = v * Mathf.PI * 2f;
                    float ringLeft = Mathf.Min(safeRight - 0.012f, collarX + Mathf.Sin(ang + 0.7f) * crookedAmp);
                    float x = Mathf.Lerp(ringLeft, safeRight, tx);
                    // World-locked UV: paint strokes NEVER squish or shrink — front paint is physically shaved off!
                    float u = Mathf.Clamp01(Mathf.InverseLerp(-halfLen, halfLen, x));
                    float rad = SampleSandedBarrelRadiusAtU(u);
                    int idx = ix * ringStride + ir;
                    _paintCanvasVerts[idx] = new Vector3(x, centerY + Mathf.Sin(ang) * rad, Mathf.Cos(ang) * rad);
                    _paintCanvasUvs[idx] = new Vector2(u, v);
                }
            }
            _paintCanvasVerts[bodyVerts] = new Vector3(collarX, centerY, 0f);
            _paintCanvasVerts[bodyVerts + 1] = new Vector3(safeRight, centerY, 0f);
            _paintCanvasUvs[bodyVerts] = new Vector2(Mathf.Clamp01(Mathf.InverseLerp(-halfLen, halfLen, collarX)), 0.5f);
            _paintCanvasUvs[bodyVerts + 1] = new Vector2(Mathf.Clamp01(Mathf.InverseLerp(-halfLen, halfLen, safeRight)), 0.5f);

            _paintCanvasMesh.vertices = _paintCanvasVerts;
            _paintCanvasMesh.uv = _paintCanvasUvs;
            _paintCanvasMesh.RecalculateNormals();
            _paintCanvasMesh.RecalculateBounds();
        }

        private void BuildProceduralShavedTip(Transform parent)
        {
            const int segsR = 20;
            int ringStride = segsR + 1;

            // 1. Freshly Shaved Cedar Wood Cone (6 rings from paint collar -> graphite collar, 0.00mm flush with PaintCanvasBarrel!)
            const int coneRings = 6;
            int coneBodyVerts = (coneRings + 1) * ringStride;
            _procConeVerts = new Vector3[coneBodyVerts + 1];
            var cUvs = new Vector2[coneBodyVerts + 1];
            var cTris = new System.Collections.Generic.List<int>();
            for (int ix = 0; ix <= coneRings; ix++)
            {
                float u = (float)ix / coneRings;
                for (int ir = 0; ir <= segsR; ir++)
                    cUvs[ix * ringStride + ir] = new Vector2(u, (float)ir / segsR);
            }
            cUvs[coneBodyVerts] = new Vector2(1f, 0.5f);

            for (int ix = 0; ix < coneRings; ix++)
            {
                for (int ir = 0; ir < segsR; ir++)
                {
                    int v00 = ix * ringStride + ir;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * ringStride + ir;
                    int v11 = v10 + 1;
                    cTris.Add(v00); cTris.Add(v11); cTris.Add(v10);
                    cTris.Add(v00); cTris.Add(v01); cTris.Add(v11);
                }
            }
            // Front cap closing the wood cone end
            int tipRingStart = coneRings * ringStride;
            for (int ir = 0; ir < segsR; ir++)
            {
                cTris.Add(coneBodyVerts);
                cTris.Add(tipRingStart + ir);
                cTris.Add(tipRingStart + ir + 1);
            }

            _procConeMesh = new Mesh { name = "ProceduralShavedCone" };
            _procConeMesh.MarkDynamic();
            _procConeMesh.vertices = _procConeVerts;
            _procConeMesh.uv = cUvs;
            _procConeMesh.triangles = cTris.ToArray();

            var coneGo = new GameObject("ProceduralWoodCone");
            coneGo.transform.SetParent(parent, false);
            coneGo.AddComponent<MeshFilter>().sharedMesh = _procConeMesh;
            var coneMr = coneGo.AddComponent<MeshRenderer>();
            var cedarTex = new Texture2D(128, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            var px = new Color32[128 * 64];
            for (int y = 0; y < 64; y++)
            {
                float ringGrain = Mathf.Sin(y * 1.45f) * 0.045f + Mathf.Sin(y * 3.7f) * 0.025f;
                for (int x = 0; x < 128; x++)
                {
                    float u = x / 127f;
                    float fiber = Mathf.Sin(x * 0.32f + y * 0.9f) * 0.022f;
                    float shade = Mathf.Lerp(0.92f, 1.05f, u) + ringGrain + fiber;
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt(0.76f * shade * 255f), 0, 255);
                    byte g = (byte)Mathf.Clamp(Mathf.RoundToInt(0.56f * shade * 255f), 0, 255);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(0.36f * shade * 255f), 0, 255);
                    px[y * 128 + x] = new Color32(r, g, b, 255);
                }
            }
            cedarTex.SetPixels32(px);
            cedarTex.Apply(false, false);
            _matProcCone = CreateMat(UnityEngine.Color.white, 0.24f, 0.0f);
            if (_matProcCone.HasProperty("_BaseMap")) _matProcCone.SetTexture("_BaseMap", cedarTex);
            if (_matProcCone.HasProperty("_MainTex")) _matProcCone.SetTexture("_MainTex", cedarTex);
            coneMr.sharedMaterial = _matProcCone;
            coneGo.SetActive(false);
            _procConeTr = coneGo.transform;

            // 2. Live Graphite Core Tip (blunt embedded core -> sleek needle point OR jagged snapped stump!)
            const int leadRings = 4;
            int leadBodyVerts = (leadRings + 1) * ringStride;
            _procLeadVerts = new Vector3[leadBodyVerts + 1];
            var lUvs = new Vector2[leadBodyVerts + 1];
            var lTris = new System.Collections.Generic.List<int>();
            for (int ix = 0; ix <= leadRings; ix++)
                for (int ir = 0; ir <= segsR; ir++)
                    lUvs[ix * ringStride + ir] = new Vector2((float)ix / leadRings, (float)ir / segsR);
            lUvs[leadBodyVerts] = new Vector2(1f, 0.5f);

            for (int ix = 0; ix < leadRings; ix++)
            {
                for (int ir = 0; ir < segsR; ir++)
                {
                    int v00 = ix * ringStride + ir;
                    int v01 = v00 + 1;
                    int v10 = (ix + 1) * ringStride + ir;
                    int v11 = v10 + 1;
                    lTris.Add(v00); lTris.Add(v11); lTris.Add(v10);
                    lTris.Add(v00); lTris.Add(v01); lTris.Add(v11);
                }
            }
            int leadTipStart = leadRings * ringStride;
            for (int ir = 0; ir < segsR; ir++)
            {
                lTris.Add(leadBodyVerts);
                lTris.Add(leadTipStart + ir);
                lTris.Add(leadTipStart + ir + 1);
            }

            _procLeadMesh = new Mesh { name = "ProceduralGraphiteTip" };
            _procLeadMesh.MarkDynamic();
            _procLeadMesh.vertices = _procLeadVerts;
            _procLeadMesh.uv = lUvs;
            _procLeadMesh.triangles = lTris.ToArray();

            var leadGo = new GameObject("ProceduralLeadTip");
            leadGo.transform.SetParent(parent, false);
            leadGo.AddComponent<MeshFilter>().sharedMesh = _procLeadMesh;
            var leadMr = leadGo.AddComponent<MeshRenderer>();
            _matProcLead = CreateMat(new Color(0.14f, 0.145f, 0.16f), 0.52f, 0.25f);
            leadMr.sharedMaterial = _matProcLead;
            leadGo.SetActive(false);
            _procLeadTr = leadGo.transform;
        }

        private void UpdateProceduralShavedTip(float collarX)
        {
            if (_procConeMesh == null || _procConeVerts == null || _procLeadMesh == null || _procLeadVerts == null) return;
            const int segsR = 20;
            const int coneRings = 6;
            const int leadRings = 4;
            int ringStride = segsR + 1;
            float baseRad = SampleSandedBarrelRadiusAtU(Mathf.InverseLerp(-0.150f, 0.150f, collarX));
            const float coreRad = 0.0046f;
            const float centerY = 0.010f;

            float coneT = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(TipSharpness / 0.92f));
            float coneLen = Mathf.Lerp(0.006f, 0.056f, coneT);
            float woodTipX = collarX - coneLen;
            // Blunt wood narrows continuously from full barrel radius down to graphite core radius as you crank!
            float woodEndRad = Mathf.Lerp(0.0178f, coreRad, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(TipSharpness / 0.62f)));
            float crookedAmp = TipSharpness >= 0.08f ? (1f - Mathf.Clamp01(TipSymmetry)) * 0.014f : 0f;

            for (int ix = 0; ix <= coneRings; ix++)
            {
                float t = (float)ix / coneRings;
                float r = Mathf.Lerp(baseRad, woodEndRad, t);
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float ang = ((float)ir / segsR) * Mathf.PI * 2f;
                    // Back collar follows the exact wavy/straight barrel trim; tapers smoothly into concentric woodTipX!
                    float ringCollarX = collarX + Mathf.Sin(ang + 0.7f) * crookedAmp;
                    float x = Mathf.Lerp(ringCollarX, woodTipX, t);
                    _procConeVerts[ix * ringStride + ir] = new Vector3(x, centerY + Mathf.Sin(ang) * r, Mathf.Cos(ang) * r);
                }
            }
            _procConeVerts[(coneRings + 1) * ringStride] = new Vector3(woodTipX, centerY, 0f);
            _procConeMesh.vertices = _procConeVerts;
            _procConeMesh.RecalculateNormals();
            _procConeMesh.RecalculateBounds();

            // Update graphite tip: embedded flat dot -> blunt nub -> sleek needle OR jagged broken graphite stump!
            float leadBaseX = woodTipX + 0.0012f; // 1.2mm tuck inside wood collar for zero seam
            float leadLen;
            float leadEndRad;
            if (TipSharpness < 0.25f)
            {
                leadLen = 0.0018f;
                leadEndRad = coreRad * 0.96f;
            }
            else if (LeadTipSnapped)
            {
                // Jagged broken graphite stump protruding slightly from wood cone!
                leadLen = 0.0048f;
                leadEndRad = coreRad * 0.78f;
            }
            else
            {
                float lt = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1.0f, TipSharpness));
                leadLen = Mathf.Lerp(0.003f, 0.028f, lt);
                leadEndRad = Mathf.Lerp(coreRad * 0.88f, 0.00065f, lt);
            }

            float leadTipX = woodTipX - leadLen;
            for (int ix = 0; ix <= leadRings; ix++)
            {
                float t = (float)ix / leadRings;
                float r = Mathf.Lerp(coreRad, leadEndRad, t);
                for (int ir = 0; ir <= segsR; ir++)
                {
                    float ang = ((float)ir / segsR) * Mathf.PI * 2f;
                    float chip = LeadTipSnapped ? (Mathf.Sin(ang * 2f + 0.6f) * 0.0016f * t) : 0f;
                    float x = Mathf.Lerp(leadBaseX, leadTipX, t) + chip;
                    _procLeadVerts[ix * ringStride + ir] = new Vector3(x, centerY + Mathf.Sin(ang) * r, Mathf.Cos(ang) * r);
                }
            }
            _procLeadVerts[(leadRings + 1) * ringStride] = new Vector3(leadTipX + (LeadTipSnapped ? 0.0008f : 0f), centerY, 0f);
            _procLeadMesh.vertices = _procLeadVerts;
            _procLeadMesh.RecalculateNormals();
            _procLeadMesh.RecalculateBounds();
        }

        public void ResetPaintCanvas()
        {
            if (_paintCanvasTex == null || _paintCanvasPixels == null || _paintCanvasMask == null) return;
            _paintCanvasPaintedCount = 0;
            LivePaintCoverage01 = 0f;
            HasCustomPaintedTexture = false;
            bool hasWoodBase = _woodBaseClean != null && _woodBaseClean.Length == WoodTexW * WoodTexH;
            for (int y = 0; y < PaintTexH; y++)
            {
                int srcY = Mathf.Clamp(Mathf.RoundToInt(((float)y / (PaintTexH - 1)) * (WoodTexH - 1)), 0, WoodTexH - 1);
                float grain = Mathf.Sin(y * 1.15f) * 0.035f;
                for (int x = 0; x < PaintTexW; x++)
                {
                    int idx = y * PaintTexW + x;
                    if (hasWoodBase)
                    {
                        // Copy exact cedar woodgrain from Station 1-4 (_woodBaseClean) so placing onto Station 5 is 100% seamless!
                        int srcX = Mathf.Clamp(Mathf.RoundToInt(((float)x / (PaintTexW - 1)) * (WoodTexW - 1)), 0, WoodTexW - 1);
                        _paintCanvasPixels[idx] = _woodBaseClean[srcY * WoodTexW + srcX];
                    }
                    else
                    {
                        float g2 = Mathf.Sin((x * 0.14f + y * 0.45f)) * 0.025f;
                        byte r = (byte)Mathf.Clamp(Mathf.RoundToInt((0.64f + grain + g2) * 255f), 0, 255);
                        byte g = (byte)Mathf.Clamp(Mathf.RoundToInt((0.44f + grain * 0.8f + g2) * 255f), 0, 255);
                        byte b = (byte)Mathf.Clamp(Mathf.RoundToInt((0.27f + grain * 0.6f) * 255f), 0, 255);
                        _paintCanvasPixels[idx] = new Color32(r, g, b, 255);
                    }
                    _paintCanvasMask[idx] = false;
                }
            }
            _paintCanvasTex.SetPixels32(_paintCanvasPixels);
            _paintCanvasTex.Apply(false, false);
        }

        public void PaintBrushAt(float u01, float rollAngleDeg, Color paintColor, float inkLoad01 = 1f, int brushSizeMode = 0)
        {
            if (_paintCanvasTex == null || _paintCanvasPixels == null || _paintCanvasMask == null) return;
            inkLoad01 = Mathf.Clamp01(inkLoad01);
            if (inkLoad01 <= 0.01f) return;

            // Top-front face visible directly under the overhead brush & camera corresponds to v = (0.375 - rollAngleDeg/360) mod 1
            float topV = ((0.375f - (rollAngleDeg / 360f)) % 1f + 1f) % 1f;
            int cx = Mathf.Clamp(Mathf.RoundToInt(u01 * (PaintTexW - 1)), 0, PaintTexW - 1);
            // 3 brush sizes: 0 = Wide (base coat), 1 = Fine (stripes/bands), 2 = Ultra-Fine (razor-thin detailing & delicate spirals!)
            float widthScale = Mathf.Lerp(0.58f, 1.05f, Mathf.SmoothStep(0f, 1f, inkLoad01));
            float baseRx = brushSizeMode == 2 ? 0.012f : (brushSizeMode == 1 ? 0.034f : 0.082f);
            float baseRy = brushSizeMode == 2 ? 0.036f : (brushSizeMode == 1 ? 0.100f : 0.230f);
            int radX = Mathf.Max(1, Mathf.RoundToInt(PaintTexW * baseRx * widthScale));
            int radY = Mathf.Max(1, Mathf.RoundToInt(PaintTexH * baseRy * Mathf.Lerp(0.65f, 1.04f, inkLoad01)));
            bool crispEdge = brushSizeMode >= 1;

            int xMin = Mathf.Max(0, cx - radX);
            int xMax = Mathf.Min(PaintTexW - 1, cx + radX);
            int cy = Mathf.RoundToInt(topV * PaintTexH) % PaintTexH;
            float baseOpacity = Mathf.Lerp(0.28f, 0.98f, Mathf.SmoothStep(0f, 0.45f, inkLoad01));

            for (int dy = -radY; dy <= radY; dy++)
            {
                int py = (cy + dy + PaintTexH) % PaintTexH;
                float ny = (float)dy / radY;
                // Subtle bristle fiber streaks — much more visible when ink runs low (authentic dry-brush look!)
                float bristleFiber = 0.5f + 0.5f * Mathf.Sin(py * 2.35f + u01 * 5.0f);
                if (inkLoad01 < 0.32f && bristleFiber < Mathf.Lerp(0.72f, 0.15f, inkLoad01 / 0.32f))
                    continue;

                for (int px = xMin; px <= xMax; px++)
                {
                    float nx = (float)(px - cx) / Mathf.Max(1, radX);
                    float distSq = nx * nx + ny * ny;
                    if (distSq > 1.12f) continue;

                    // Slight soft brush edge + micro bristle sheen variation
                    float edgeFade = crispEdge ? Mathf.Clamp01(1.30f - distSq * 0.92f) : Mathf.Clamp01(1.15f - distSq * 0.72f);
                    float alpha = Mathf.Clamp01(baseOpacity * edgeFade);
                    float sheen = 0.94f + bristleFiber * 0.10f;
                    byte pr = (byte)Mathf.Clamp(Mathf.RoundToInt(paintColor.r * sheen * 255f), 0, 255);
                    byte pg = (byte)Mathf.Clamp(Mathf.RoundToInt(paintColor.g * sheen * 255f), 0, 255);
                    byte pb = (byte)Mathf.Clamp(Mathf.RoundToInt(paintColor.b * sheen * 255f), 0, 255);

                    int idx = py * PaintTexW + px;
                    if (alpha >= 0.92f)
                    {
                        _paintCanvasPixels[idx] = new Color32(pr, pg, pb, 255);
                    }
                    else
                    {
                        Color32 cur = _paintCanvasPixels[idx];
                        _paintCanvasPixels[idx] = new Color32(
                            (byte)Mathf.RoundToInt(Mathf.Lerp(cur.r, pr, alpha)),
                            (byte)Mathf.RoundToInt(Mathf.Lerp(cur.g, pg, alpha)),
                            (byte)Mathf.RoundToInt(Mathf.Lerp(cur.b, pb, alpha)),
                            255);
                    }

                    if (!_paintCanvasMask[idx] && alpha >= 0.42f)
                    {
                        _paintCanvasMask[idx] = true;
                        _paintCanvasPaintedCount++;
                    }
                }
            }
            HasCustomPaintedTexture = true;
            LivePaintCoverage01 = (float)_paintCanvasPaintedCount / (PaintTexW * PaintTexH);
            _paintCanvasTex.SetPixels32(_paintCanvasPixels);
            _paintCanvasTex.Apply(false, false);
        }

        public void PaintDripBlobAt(float u01, float rollAngleDeg, Color paintColor)
        {
            if (_paintCanvasTex == null || _paintCanvasPixels == null || _paintCanvasMask == null) return;
            // Overloaded brush leaves a messy thick gravity run/blob dripping sideways down the barrel!
            float topV = ((0.375f - (rollAngleDeg / 360f)) % 1f + 1f) % 1f;
            int cx = Mathf.Clamp(Mathf.RoundToInt(u01 * (PaintTexW - 1)), 2, PaintTexW - 3);
            int cy = Mathf.RoundToInt(topV * PaintTexH) % PaintTexH;
            int dripLen = Mathf.Max(6, Mathf.RoundToInt(PaintTexH * 0.28f));

            Color thickDark = paintColor * 0.72f;
            for (int step = 0; step <= dripLen; step++)
            {
                float t = step / (float)dripLen;
                int py = (cy + step + PaintTexH) % PaintTexH;
                // Slightly wider bulbous droplet at bottom of the drip run
                int halfW = t > 0.72f ? 4 : (t < 0.22f ? 3 : 2);
                for (int dx = -halfW; dx <= halfW; dx++)
                {
                    int px = Mathf.Clamp(cx + dx, 0, PaintTexW - 1);
                    float edge = Mathf.Abs(dx) / (float)Mathf.Max(1, halfW);
                    Color c = UnityEngine.Color.Lerp(paintColor * 1.05f, thickDark, edge * 0.85f);
                    int idx = py * PaintTexW + px;
                    _paintCanvasPixels[idx] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(c.b * 255f), 0, 255),
                        255);
                    if (!_paintCanvasMask[idx])
                    {
                        _paintCanvasMask[idx] = true;
                        _paintCanvasPaintedCount++;
                    }
                }
            }
            HasCustomPaintedTexture = true;
            LivePaintCoverage01 = (float)_paintCanvasPaintedCount / (PaintTexW * PaintTexH);
            _paintCanvasTex.SetPixels32(_paintCanvasPixels);
            _paintCanvasTex.Apply(false, false);
        }

        public int GetDistinctPaintedColorCount()
        {
            if (_paintCanvasPixels == null || _paintCanvasMask == null || _paintCanvasPaintedCount < 40)
                return 0;

            // Bucket painted pixels into coarse 4x4x4 RGB color bins to detect genuine multi-color / pattern work
            var bins = new System.Collections.Generic.Dictionary<int, int>();
            for (int idx = 0; idx < _paintCanvasPixels.Length; idx++)
            {
                if (!_paintCanvasMask[idx]) continue;
                Color32 c = _paintCanvasPixels[idx];
                int key = ((c.r >> 6) << 4) | ((c.g >> 6) << 2) | (c.b >> 6);
                bins.TryGetValue(key, out int cur);
                bins[key] = cur + 1;
            }
            int threshold = Mathf.Max(24, Mathf.RoundToInt(_paintCanvasPaintedCount * 0.085f));
            int distinct = 0;
            foreach (var kv in bins)
                if (kv.Value >= threshold) distinct++;
            return distinct;
        }

        public PencilColor GetDominantPaintedColor(PencilColor fallback)
        {
            if (_paintCanvasPixels == null || _paintCanvasMask == null || _paintCanvasPaintedCount <= 0)
                return fallback;

            PencilColor[] palette = { PencilColor.Yellow, PencilColor.Red, PencilColor.White, PencilColor.Green, PencilColor.Teal, PencilColor.Black };
            Color[] paletteRgb = new Color[palette.Length];
            int[] counts = new int[palette.Length];
            for (int i = 0; i < palette.Length; i++) paletteRgb[i] = GetUnityColor(palette[i]);

            for (int idx = 0; idx < _paintCanvasPixels.Length; idx++)
            {
                if (!_paintCanvasMask[idx]) continue;
                Color32 c = _paintCanvasPixels[idx];
                float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;
                int best = 0;
                float bestDist = float.MaxValue;
                for (int p = 0; p < palette.Length; p++)
                {
                    float dr = r - paletteRgb[p].r;
                    float dg = g - paletteRgb[p].g;
                    float db = b - paletteRgb[p].b;
                    float d = dr * dr + dg * dg + db * db;
                    if (d < bestDist)
                    {
                        bestDist = d;
                        best = p;
                    }
                }
                counts[best]++;
            }

            int topIdx = 0;
            for (int p = 1; p < counts.Length; p++)
                if (counts[p] > counts[topIdx]) topIdx = p;
            return counts[topIdx] > 0 ? palette[topIdx] : fallback;
        }

        private static Transform CreatePrim(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static void SetMatStyle(Material m, Color col, float smooth, float metal)
        {
            if (m == null) return;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
        }

        private static Material CreateMat(
            Color col, float smooth = 0.3f, float metal = 0f, Texture2D tex = null,
            Texture2D normalTex = null, float bumpScale = 0.85f, Texture2D maskTex = null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(s);
            if (tex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
                m.mainTexture = tex;
            }
            if (normalTex != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normalTex);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (maskTex != null && m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", maskTex);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                smooth = Mathf.Clamp(smooth * 1.45f, 0.45f, 0.78f);
            }
            SetMatStyle(m, col, smooth, metal);
            return m;
        }

        private const int GlueRibbonSlices = 36;
        private const int GlueRibbonProfile = 9;

        private void BuildGluePuddleRibbon(Transform root)
        {
            var go = new GameObject("GluePuddleRibbon");
            go.transform.SetParent(root, false);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = _matGlue;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            _glueRibbonMesh = new Mesh { name = "GluePuddleRibbonMesh" };
            _glueRibbonMesh.MarkDynamic();
            int vertCount = GlueRibbonSlices * GlueRibbonProfile;
            _glueRibbonVerts = new Vector3[vertCount];
            var uvs = new Vector2[vertCount];
            for (int ix = 0; ix < GlueRibbonSlices; ix++)
            {
                float u = ix / (float)(GlueRibbonSlices - 1);
                for (int iz = 0; iz < GlueRibbonProfile; iz++)
                {
                    float v = iz / (float)(GlueRibbonProfile - 1);
                    uvs[ix * GlueRibbonProfile + iz] = new Vector2(u, v);
                }
            }

            var tris = new int[(GlueRibbonSlices - 1) * (GlueRibbonProfile - 1) * 6];
            int ti = 0;
            for (int ix = 0; ix < GlueRibbonSlices - 1; ix++)
            {
                for (int iz = 0; iz < GlueRibbonProfile - 1; iz++)
                {
                    int a = ix * GlueRibbonProfile + iz;
                    int b = (ix + 1) * GlueRibbonProfile + iz;
                    int c = (ix + 1) * GlueRibbonProfile + iz + 1;
                    int d = ix * GlueRibbonProfile + iz + 1;
                    tris[ti++] = a; tris[ti++] = d; tris[ti++] = b;
                    tris[ti++] = b; tris[ti++] = d; tris[ti++] = c;
                }
            }
            _glueRibbonMesh.vertices = _glueRibbonVerts;
            _glueRibbonMesh.uv = uvs;
            _glueRibbonMesh.triangles = tris;
            mf.sharedMesh = _glueRibbonMesh;
            _glueRibbonTr = go.transform;
            go.SetActive(false);
        }

        private void UpdateGluePuddleRibbon(bool useSegs)
        {
            if (_glueRibbonMesh == null || _glueRibbonVerts == null) return;
            float baseTopY = 0.0142f;
            float fallbackFill = Stage >= PencilStage.Glued ? (Quality.GlueOverflow ? 1.25f : 0.88f) : Mathf.Clamp01(LiveGlueFill);

            for (int ix = 0; ix < GlueRibbonSlices; ix++)
            {
                float u = ix / (float)(GlueRibbonSlices - 1);
                float x = Mathf.Lerp(-0.138f, 0.138f, u);
                float f;
                if (useSegs)
                {
                    float segF = u * 9f;
                    int s0 = Mathf.Clamp(Mathf.FloorToInt(segF), 0, 9);
                    int s1 = Mathf.Clamp(s0 + 1, 0, 9);
                    float frac = segF - s0;
                    // Smooth cubic blend between neighboring segments for continuous wet honey pooling
                    float st = frac * frac * (3f - 2f * frac);
                    f = Mathf.Lerp(GlueSegFill[s0], GlueSegFill[s1], st);
                }
                else
                {
                    float endTaper = Mathf.Sin(u * Mathf.PI);
                    f = fallbackFill * Mathf.Clamp01(endTaper * 3.2f);
                }

                // Natural organic puddle width & gentle meander like hand-poured wood glue
                float organicW = 1f + 0.16f * Mathf.Sin(u * 23f + 0.7f) + 0.09f * Mathf.Cos(u * 41f);
                float zCenter = Mathf.Sin(u * 17f + 0.3f) * 0.0020f * Mathf.Clamp01(f * 1.4f);
                float active = Mathf.Clamp01((f - 0.02f) / 0.14f);
                float halfW = Mathf.Clamp(0.0055f + f * 0.0115f, 0.004f, 0.022f) * organicW * active;
                float peakH = Mathf.Clamp(0.0024f + f * 0.0054f, 0.0012f, 0.0105f) * active;

                for (int iz = 0; iz < GlueRibbonProfile; iz++)
                {
                    float s = (iz / (float)(GlueRibbonProfile - 1)) * 2f - 1f; // -1 .. +1
                    float z = zCenter + s * halfW;
                    // Wet surface-tension meniscus dome: steep curved edges + glossy rounded top!
                    float dome = Mathf.Pow(Mathf.Max(0f, 1f - s * s), 0.55f);
                    float y = baseTopY + (active > 0.01f ? dome * peakH : -0.0025f);
                    _glueRibbonVerts[ix * GlueRibbonProfile + iz] = new Vector3(x, y, z);
                }
            }

            _glueRibbonMesh.vertices = _glueRibbonVerts;
            _glueRibbonMesh.RecalculateNormals();
            _glueRibbonMesh.RecalculateBounds();
        }

        private static Material CreateAmberGlueMat(bool translucent, float alpha)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(s);
            Color col = translucent
                ? new Color(0.90f, 0.62f, 0.10f, alpha)
                : new Color(0.84f, 0.55f, 0.08f, 1f);
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.96f);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.0f);
            if (m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", new Color(0.24f, 0.14f, 0.01f));
            }
            if (translucent)
            {
                if (m.HasProperty("_Surface")) m.SetFloat("_Surface", 1f);
                if (m.HasProperty("_Blend")) m.SetFloat("_Blend", 0f);
                if (m.HasProperty("_SrcBlend")) m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (m.HasProperty("_DstBlend")) m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (m.HasProperty("_ZWrite")) m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = 3000;
            }
            return m;
        }
    }
}
