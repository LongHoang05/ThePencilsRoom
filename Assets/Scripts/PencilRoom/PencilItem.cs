using UnityEngine;

namespace ThePencilRoom
{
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
        public bool LeadBurnedOrCracked;    // True if kiln overheated or clay-mix cracked
        public float LiveKneadSquish;       // Live knead pulse while mixing inside mortar bowl
        public bool IsKneadingInBowl;       // Hides pouch wrapper & reveals dough blob in mortar bowl
        public float TipSharpness;          // 0..1 physical sharpening at Station 6 (>=0.85 = ready to write/deliver)
        public bool LeadTipSnapped;         // True if excessive feed force snapped lead tip while sharpening
        public bool IsTipSharpened => TipSharpness >= 0.85f;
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
        public int KnotSeg = 11;
        public int KnotSeg2 = -1;
        public int WeakSeg = -1; // Fiber weak spot (Day 2+)
        public bool Knot1Cleared;
        public bool Knot2Cleared;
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
        private Transform _paintCoat;
        private Transform _woodCone;
        private Transform _leadTip;
        private Transform _ferrule;
        private Transform _eraser;
        private Transform _visualRoot;
        private Transform _doughBlob;
        private Material _matDough;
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
            KnotSeg = day <= 1 ? Random.Range(7, 13) : Random.Range(5, 11);
            KnotSeg2 = day >= 3 ? Random.Range(12, 17) : -1;
            WeakSeg = day >= 2 ? (KnotSeg > 6 ? 3 : 16) : -1;
            Knot1Cleared = false;
            Knot2Cleared = false;
            float maxGrain = Mathf.Lerp(7.5f, 15.5f, Mathf.Clamp01((day - 1) / 6f));
            WoodGrainAngleDeg = (Random.value > 0.5f ? 1f : -1f) * Random.Range(3.5f, maxGrain);
            WoodMoisture = day <= 1
                ? Random.Range(0.30f, 0.52f)
                : Mathf.Clamp(Random.Range(0.16f, 0.70f + (day - 1) * 0.03f), 0.14f, 0.88f);
            WoodHardness = Mathf.Clamp(Random.Range(0.86f, 1.05f + (day - 1) * 0.05f), 0.82f, 1.38f);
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
            _matWood = CreateMat(cedarTex != null ? new Color(0.96f, 0.90f, 0.84f) : new Color(0.76f, 0.56f, 0.36f), 0.28f, 0f, cedarTex, cedarNrm, 0.85f, cedarMask);
            _matDarkGroove = CreateMat(cedarTex != null ? new Color(0.58f, 0.42f, 0.30f) : new Color(0.46f, 0.29f, 0.16f), 0.16f, 0f, cedarTex, cedarNrm, 0.90f, cedarMask);
            _matCrack = CreateMat(new Color(0.28f, 0.11f, 0.09f), 0.10f);
            _matKnotWarn = CreateMat(new Color(0.95f, 0.62f, 0.14f), 0.35f);
            _matWeakSpot = CreateMat(new Color(0.88f, 0.74f, 0.52f), 0.18f);
            _matMoisture = CreateMat(new Color(0.28f, 0.32f, 0.30f), 0.72f);
            _matGrainThread = CreateMat(new Color(0.55f, 0.38f, 0.22f), 0.18f);
            _matGlue = CreateMat(new Color(0.94f, 0.94f, 0.88f), 0.72f);
            _matBrass = CreateMat(new Color(0.64f, 0.68f, 0.72f), 0.75f, 0.85f);
            _matEraser = CreateMat(new Color(0.79f, 0.48f, 0.42f), 0.22f);
            _matGraphite = CreateMat(new Color(0.16f, 0.17f, 0.18f), 0.52f, 0.30f);
            _matPaintDynamic = CreateMat(new Color(0.61f, 0.41f, 0.25f), 0.38f, 0.05f);

            var root = new GameObject("VisualRoot").transform;
            root.SetParent(transform, false);
            _visualRoot = root;

            if (PartKind == RawPartKind.GraphiteRod)
            {
                _baseWood = SpawnArtPart("Art/SM_Part_GraphiteRod", "BaseWood", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.022f, 0.16f, 0.022f), _matGraphite, true);
                EnsureBoxCollider(new Vector3(0.32f, 0.036f, 0.036f));
            }
            else if (PartKind == RawPartKind.PowderPouch)
            {
                _baseWood = SpawnArtPart("Art/SM_Part_PowderPouch", "BaseWood", root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.13f, 0.045f, 0.09f), _matWood);
                _matDough = CreateMat(new Color(0.28f, 0.27f, 0.26f), 0.22f, 0.12f);
                _doughBlob = CreatePrim(PrimitiveType.Sphere, "DoughBlob", root, new Vector3(0f, 0.018f, 0f), new Vector3(0.11f, 0.055f, 0.11f), _matDough);
                _doughBlob.gameObject.SetActive(false);
                EnsureBoxCollider(new Vector3(0.16f, 0.06f, 0.12f));
            }
            else if (PartKind == RawPartKind.UnfiredLeadRod)
            {
                _baseWood = SpawnArtPart("Art/SM_Part_UnfiredLeadRod", "BaseWood", root, PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.024f, 0.13f, 0.024f), _matWood, true);
                EnsureBoxCollider(new Vector3(0.28f, 0.038f, 0.038f));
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
                    baseRend.sharedMaterial.SetTexture("_BaseMap", cedarTex);
                _matCedarMatch = _matWood;

                var carveGo = new GameObject("CarveTopSlab");
                carveGo.transform.SetParent(root, false);
                _carveMf = carveGo.AddComponent<MeshFilter>();
                _carveMr = carveGo.AddComponent<MeshRenderer>();
                _carveMr.sharedMaterials = new[] { _matCedarMatch, _matDarkGroove, _matCrack };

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
                _topWood = SpawnArtPart("Art/SM_Pencil_TopWood", "TopWood", root, PrimitiveType.Cube, Vector3.zero, new Vector3(0.30f, 0.022f, 0.046f), _matWood);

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
            if (cm != null) { _carveMf = cm.GetComponent<MeshFilter>(); _carveMr = cm.GetComponent<MeshRenderer>(); }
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

        public void RefreshVisuals()
        {
            EnsureVisualHierarchy();
            if (PartKind == RawPartKind.PowderPouch)
            {
                if (_baseWood != null) _baseWood.gameObject.SetActive(!IsKneadingInBowl);
                if (_doughBlob != null)
                {
                    _doughBlob.gameObject.SetActive(IsKneadingInBowl);
                    if (IsKneadingInBowl)
                    {
                        float sq = Mathf.Clamp(LiveKneadSquish, 0f, 1f);
                        float wet = Mathf.Clamp01(MixMoisture);
                        float g = Mathf.Clamp01((GraphiteRatio - 0.40f) / 0.50f);
                        _doughBlob.localScale = new Vector3(0.105f + sq * 0.028f, 0.056f - sq * 0.018f, 0.105f + sq * 0.028f);
                        if (_matDough != null)
                        {
                            var dryCol = UnityEngine.Color.Lerp(new UnityEngine.Color(0.56f, 0.53f, 0.47f), new UnityEngine.Color(0.18f, 0.19f, 0.21f), g);
                            var wetCol = dryCol * Mathf.Lerp(1.0f, 0.62f, wet);
                            SetMatStyle(_matDough, wetCol, Mathf.Lerp(0.12f, 0.68f, wet), Mathf.Lerp(0.05f, 0.24f, g));
                        }
                    }
                }
                return;
            }
            if (PartKind == RawPartKind.UnfiredLeadRod)
            {
                if (_baseWood != null)
                    _baseWood.localScale = new Vector3(Mathf.Clamp(CutLengthRatio, 0.55f, 1.05f), 1f, 1f);
                return;
            }
            if (PartKind == RawPartKind.GraphiteRod)
            {
                if (_baseWood != null)
                    _baseWood.localScale = new Vector3(Mathf.Clamp(CutLengthRatio, 0.35f, 1.05f), 1f, 1f);
                return;
            }
            if (PartKind != RawPartKind.PencilWorkpiece) return;
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (_visualRoot != null)
            {
                float grainVisualYaw = Stage == PencilStage.RawBlock ? WoodGrainAngleDeg * 0.55f : 0f;
                _visualRoot.localRotation = Quaternion.Euler(VisualRollAngleDeg, LiveViseYawOffset + grainVisualYaw, 0f);
            }

            bool hasGroove = Stage >= PencilStage.Grooved || LiveGrooveProgress > 0.12f;
            if (Stage >= PencilStage.Grooved && !HasAnyCarvedSegments)
            {
                for (int i = 0; i < CarveSegCount; i++) { SegDepth[i] = 1f; SegOffsetZ[i] = 0f; }
            }
            bool isShapedPencil = Stage >= PencilStage.Trimmed; // Trimmed / Sanded / Painted / Completed use sharpened hex pencil geometry!
            bool showCarveBody = !isShapedPencil;
            bool showLead = Stage >= PencilStage.LeadFitted && !isShapedPencil;
            bool showGlue = (Stage >= PencilStage.Glued || LiveGlueFill > 0.04f) && Stage < PencilStage.Assembled;
            bool showTop = Stage == PencilStage.Assembled;
            bool showCoat = isShapedPencil || LivePaintFill > 0.05f;
            bool showCompleted = Stage >= PencilStage.Completed;

            float radScale = Quality.OverSanded ? 0.80f : 1.0f;

            if (_baseWood != null)
            {
                _baseWood.gameObject.SetActive(showCarveBody);
                if (showCarveBody)
                {
                    _baseWood.localPosition = new Vector3(0f, -0.005f, 0f);
                    _baseWood.localScale = new Vector3(1f, 0.65f, 1f);
                    ApplyCrackTint(_baseWood, Quality.WoodCracked || ShowLiveCrackScar);
                }
            }
            if (_carveMr != null)
            {
                _carveMr.gameObject.SetActive(showCarveBody);
                if (showCarveBody) RebuildCarvedMesh();
            }
            if (_guideLine != null)
                _guideLine.gameObject.SetActive(showCarveBody && Stage == PencilStage.RawBlock && !HasAnyCarvedSegments);
            if (_knotMarker != null)
            {
                _knotMarker.gameObject.SetActive(showCarveBody && Stage < PencilStage.Assembled);
                float knotX = -0.149f + (KnotSeg + 0.5f) * (0.298f / CarveSegCount);
                _knotMarker.localPosition = new Vector3(knotX, 0.0146f, 0.002f);
            }
            if (_knotMarker2 != null)
            {
                bool showK2 = showCarveBody && Stage < PencilStage.Assembled && KnotSeg2 >= 0;
                _knotMarker2.gameObject.SetActive(showK2);
                if (showK2)
                {
                    float knotX2 = -0.149f + (KnotSeg2 + 0.5f) * (0.298f / CarveSegCount);
                    _knotMarker2.localPosition = new Vector3(knotX2, 0.0146f, -0.002f);
                }
            }
            if (_weakMarker != null)
            {
                bool showWeak = showCarveBody && Stage == PencilStage.RawBlock && WeakSeg >= 0;
                _weakMarker.gameObject.SetActive(showWeak);
                if (showWeak)
                {
                    float wx = -0.149f + (WeakSeg + 0.5f) * (0.298f / CarveSegCount);
                    _weakMarker.localPosition = new Vector3(wx, 0.0145f, 0f);
                }
            }
            if (_grainStreakA != null) _grainStreakA.gameObject.SetActive(showCarveBody && Stage < PencilStage.Assembled);
            if (_grainStreakB != null) _grainStreakB.gameObject.SetActive(showCarveBody && Stage < PencilStage.Assembled);
            if (_moisturePatch != null)
            {
                bool showDamp = showCarveBody && Stage < PencilStage.Assembled && WoodMoisture > 0.58f;
                _moisturePatch.gameObject.SetActive(showDamp);
                if (showDamp)
                {
                    float patchScale = Mathf.Lerp(0.45f, 1.0f, Mathf.InverseLerp(0.58f, 0.90f, WoodMoisture));
                    _moisturePatch.localScale = new Vector3(0.24f * patchScale, 0.0006f, 0.036f);
                }
            }
            if (_grooveCut != null)
                _grooveCut.gameObject.SetActive(false);
            if (_leadCore != null)
            {
                _leadCore.gameObject.SetActive(showLead);
                if (showLead)
                {
                    float xShift = Quality.LeadMisaligned ? 0.018f : 0f;
                    _leadCore.localPosition = new Vector3(xShift, 0f, Quality.LeadMisaligned ? 0.006f : 0f);
                }
            }
            if (_glueBead != null)
            {
                _glueBead.gameObject.SetActive(showGlue);
                if (showGlue)
                {
                    float fill = Stage >= PencilStage.Glued ? (Quality.GlueOverflow ? 1.25f : 0.85f) : Mathf.Clamp01(LiveGlueFill);
                    float w = Quality.GlueOverflow ? 1.75f : Mathf.Lerp(0.6f, 1.1f, fill);
                    _glueBead.localScale = new Vector3(Mathf.Clamp(fill + 0.18f, 0.2f, 1f), Quality.GlueOverflow ? 1.6f : 1.0f, w);
                }
            }
            if (_topWood != null)
            {
                _topWood.gameObject.SetActive(showTop);
                if (showTop) _topWood.localScale = new Vector3(1f, radScale, radScale);
            }

            if (_paintCoat != null)
            {
                _paintCoat.gameObject.SetActive(showCoat);
                if (showCoat)
                {
                    float paintRad = radScale * (Quality.PaintSmudged ? 1.06f : 1.0f);
                    float paintLen = (Stage >= PencilStage.Painted || LivePaintFill <= 0.05f) ? 1f : Mathf.Clamp(LivePaintFill, 0.25f, 1f);
                    _paintCoat.localScale = new Vector3(paintLen, paintRad, paintRad);

                    bool hasPaintCol = Stage >= PencilStage.Painted || LivePaintFill > 0.05f;
                    Color col = hasPaintCol ? GetUnityColor(Color) : new Color(0.61f, 0.41f, 0.25f);
                    if (Quality.PaintSmudged) col = UnityEngine.Color.Lerp(col, new Color(0.24f, 0.18f, 0.18f), 0.42f);
                    SetMatStyle(_matPaintDynamic, col, hasPaintCol ? (Quality.PaintSmudged ? 0.22f : 0.82f) : 0.34f, hasPaintCol ? 0.08f : 0f);
                    foreach (var mr in _paintCoat.GetComponentsInChildren<Renderer>(true))
                        mr.sharedMaterial = _matPaintDynamic;
                }
            }
            bool showTipCone = isShapedPencil && TipSharpness >= 0.20f;
            float tipLen = showTipCone ? Mathf.Lerp(0.32f, 1.0f, Mathf.InverseLerp(0.20f, 1.0f, TipSharpness)) : 0f;
            if (_woodCone != null)
            {
                _woodCone.gameObject.SetActive(showTipCone);
                if (showTipCone) _woodCone.localScale = new Vector3(tipLen, radScale, radScale);
            }
            if (_leadTip != null)
            {
                _leadTip.gameObject.SetActive(showTipCone && !LeadTipSnapped);
                if (showTipCone) _leadTip.localScale = new Vector3(tipLen, radScale, radScale);
            }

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
            _knotWarningRing.localPosition = new Vector3(kx, 0.0147f, kz);
            _knotWarningRing.localScale = new Vector3(0.036f * pulse, 0.0006f, 0.026f * pulse);
            if (_matKnotWarn != null)
                SetMatStyle(_matKnotWarn, danger ? new Color(0.95f, 0.24f, 0.14f) : new Color(0.98f, 0.72f, 0.16f), 0.45f, 0f);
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
            if (PartKind == RawPartKind.PowderPouch) return $"Gói Bột Than Chì & Đất Sét ({Grade})";
            if (PartKind == RawPartKind.UnfiredLeadRod) return LeadBurnedOrCracked
                ? $"[CHÌ SỨT MẺ] Thanh Chì Sống ({Grade}) — Vứt Phế Liệu [E]"
                : $"Thanh Chì Sống Chưa Nung ({Grade}) — Đem Nung Lò";
            if (PartKind == RawPartKind.GraphiteRod) return LeadBurnedOrCracked
                ? $"Thanh Graphite ({Grade}) [BỊ CHÁY/CONG]{boxTag}"
                : $"Thanh Graphite Đã Nung ({Grade}){boxTag}";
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
            PencilColor.Teal => "Xanh",
            _ => "Gỗ thô"
        };

        public static Color GetUnityColor(PencilColor c) => c switch
        {
            PencilColor.Yellow => new Color(0.97f, 0.78f, 0.14f),
            PencilColor.Red => new Color(0.84f, 0.22f, 0.20f),
            PencilColor.Black => new Color(0.14f, 0.15f, 0.17f),
            PencilColor.Teal => new Color(0.18f, 0.68f, 0.72f),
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

        public void RebuildCarvedMesh()
        {
            if (_carveMf == null) return;
            var mesh = _carveMf.sharedMesh;
            if (mesh == null) { mesh = new Mesh { name = "CarvedWoodSlab" }; _carveMf.sharedMesh = mesh; }
            mesh.Clear();

            var verts = new System.Collections.Generic.List<Vector3>();
            var uvs = new System.Collections.Generic.List<Vector2>();
            var tWood = new System.Collections.Generic.List<int>();
            var tGroove = new System.Collections.Generic.List<int>();
            var tSplinter = new System.Collections.Generic.List<int>();

            void AddQuad(System.Collections.Generic.List<int> tris, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int v = verts.Count;
                verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
                uvs.Add(new Vector2(a.x * 3.3f + 0.5f, (a.z + a.y * 0.4f) * 8.5f + 0.5f));
                uvs.Add(new Vector2(b.x * 3.3f + 0.5f, (b.z + b.y * 0.4f) * 8.5f + 0.5f));
                uvs.Add(new Vector2(c.x * 3.3f + 0.5f, (c.z + c.y * 0.4f) * 8.5f + 0.5f));
                uvs.Add(new Vector2(d.x * 3.3f + 0.5f, (d.z + d.y * 0.4f) * 8.5f + 0.5f));
                tris.Add(v); tris.Add(v + 1); tris.Add(v + 2);
                tris.Add(v); tris.Add(v + 2); tris.Add(v + 3);
            }

            float len = 0.298f;
            float dx = len / CarveSegCount;
            float botY = 0.0040f;
            float topY = 0.0145f;
            float halfW = 0.0230f;

            for (int i = 0; i < CarveSegCount; i++)
            {
                float x0 = -0.149f + i * dx;
                float x1 = x0 + dx;
                float d = Mathf.Clamp(SegDepth[i], 0f, 1.20f);
                bool sp = SegSplintered[i] || d > 1.05f;

                // Outer Z side skirts
                AddQuad(tWood, new Vector3(x0, botY, -halfW), new Vector3(x0, topY, -halfW), new Vector3(x1, topY, -halfW), new Vector3(x1, botY, -halfW));
                AddQuad(tWood, new Vector3(x1, botY, halfW), new Vector3(x1, topY, halfW), new Vector3(x0, topY, halfW), new Vector3(x0, botY, halfW));

                if (d <= 0.02f)
                {
                    AddQuad(tWood, new Vector3(x0, topY, -halfW), new Vector3(x0, topY, halfW), new Vector3(x1, topY, halfW), new Vector3(x1, topY, -halfW));
                    continue;
                }

                float cz = Mathf.Clamp(SegOffsetZ[i], -0.013f, 0.013f);
                float hw = 0.0068f + (sp ? 0.0028f : 0f);
                float zl = Mathf.Max(-halfW + 0.0018f, cz - hw);
                float zr = Mathf.Min(halfW - 0.0018f, cz + hw);
                float fl = zl + 0.0016f;
                float fr = zr - 0.0016f;
                float fy = d > 1f
                    ? Mathf.Lerp(0.0050f, 0.0026f, Mathf.Clamp01((d - 1f) * 5f))
                    : Mathf.Lerp(0.0138f, 0.0050f, d);

                var chTris = sp ? tSplinter : tGroove;
                // Left & right flat cedar rims
                AddQuad(tWood, new Vector3(x0, topY, -halfW), new Vector3(x0, topY, zl), new Vector3(x1, topY, zl), new Vector3(x1, topY, -halfW));
                AddQuad(tWood, new Vector3(x0, topY, zr), new Vector3(x0, topY, halfW), new Vector3(x1, topY, halfW), new Vector3(x1, topY, zr));
                // Carved sloped side walls + flat channel floor
                AddQuad(chTris, new Vector3(x0, topY, zl), new Vector3(x0, fy, fl), new Vector3(x1, fy, fl), new Vector3(x1, topY, zl));
                AddQuad(chTris, new Vector3(x0, fy, fl), new Vector3(x0, fy, fr), new Vector3(x1, fy, fr), new Vector3(x1, fy, fl));
                AddQuad(chTris, new Vector3(x0, fy, fr), new Vector3(x0, topY, zr), new Vector3(x1, topY, zr), new Vector3(x1, fy, fr));
                // Close trench ends smoothly against adjacent segments
                float dPrev = i > 0 ? Mathf.Clamp01(SegDepth[i - 1]) : 0f;
                float dNext = i < CarveSegCount - 1 ? Mathf.Clamp01(SegDepth[i + 1]) : 0f;
                if (d > dPrev + 0.02f)
                    AddQuad(chTris, new Vector3(x0, fy, fl), new Vector3(x0, topY, fl), new Vector3(x0, topY, fr), new Vector3(x0, fy, fr));
                if (d > dNext + 0.02f)
                    AddQuad(chTris, new Vector3(x1, fy, fr), new Vector3(x1, topY, fr), new Vector3(x1, topY, fl), new Vector3(x1, fy, fl));
            }

            mesh.subMeshCount = 3;
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tWood, 0);
            mesh.SetTriangles(tGroove, 1);
            mesh.SetTriangles(tSplinter, 2);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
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
    }
}
