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
    public partial class PencilItem : MonoBehaviour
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


        private const int PaintTexW = 256;
        private const int PaintTexH = 96;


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


    }
}
