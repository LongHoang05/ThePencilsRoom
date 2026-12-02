using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Physical Rigidbody workpiece in The Pencil Room (Raw Wood Block, Graphite Rod, Cedar Top Half,
    /// or full Assembled Pencil with layered meshes, paint smudges, defects, and 0-100 QualityReport).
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
        public bool HasSecretText;
        public string SecretCarvedText = "";
        public bool IsReturnedEvidence;
        public string MemoryWhisper = "";
        public bool IsFromBox7;
        public bool IsAnomalyRed;
        public bool HasResidualMemory;

        public Rigidbody Rb { get; private set; }
        public bool IsClamped { get; set; }
        public bool IsTopWoodHalf => PartKind == RawPartKind.CedarTopHalf
            || (PartKind == RawPartKind.PencilWorkpiece && (Stage == PencilStage.RawBlock || Stage == PencilStage.Grooved));

        public bool ShowLiveCrackScar;
        public float LiveGrooveProgress; // 0..1 visual depth/length feedback while grooving
        public float LiveGlueFill;       // 0..1 live glue amount preview
        public float LivePaintFill;      // 0..1 live paint coat preview
        public float VisualRollAngleDeg; // 0..360 rotation while sanding/painting

        private Transform _baseWood;
        private Transform _grooveCut;
        private Transform _leadCore;
        private Transform _topWood;
        private Transform _glueBead;
        private Transform _paintCoat;
        private Transform _ferrule;
        private Transform _eraser;
        private Transform _visualRoot;
        private TextMesh _secretLabel;

        private Material _matWood;
        private Material _matDarkGroove;
        private Material _matGlue;
        private Material _matBrass;
        private Material _matEraser;
        private Material _matGraphite;
        private Material _matPaintDynamic;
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
            }

            EnsureVisualHierarchy();
            RefreshVisuals();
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

            // Dropping hard onto the floor dents workpiece integrity!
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

            _matWood = CreateMat(new Color(0.76f, 0.56f, 0.36f), 0.25f);
            _matDarkGroove = CreateMat(new Color(0.45f, 0.30f, 0.18f), 0.15f);
            _matGlue = CreateMat(new Color(0.94f, 0.94f, 0.88f), 0.72f);
            _matBrass = CreateMat(new Color(0.84f, 0.68f, 0.26f), 0.78f, 0.75f);
            _matEraser = CreateMat(new Color(0.92f, 0.50f, 0.56f), 0.22f);
            _matGraphite = CreateMat(new Color(0.18f, 0.20f, 0.24f), 0.45f, 0.2f);
            _matPaintDynamic = CreateMat(new Color(0.76f, 0.56f, 0.36f), 0.72f, 0.08f);

            var root = new GameObject("VisualRoot").transform;
            root.SetParent(transform, false);
            _visualRoot = root;

            if (PartKind == RawPartKind.GraphiteRod)
            {
                var rod = CreatePrim(PrimitiveType.Cylinder, "BaseWood", root, Vector3.zero, new Vector3(0.022f, 0.16f, 0.022f), _matGraphite);
                rod.localRotation = Quaternion.Euler(0f, 0f, 90f);
                EnsureBoxCollider(new Vector3(0.32f, 0.036f, 0.036f));
            }
            else if (PartKind == RawPartKind.CedarTopHalf)
            {
                CreatePrim(PrimitiveType.Cube, "BaseWood", root, Vector3.zero, new Vector3(0.30f, 0.024f, 0.044f), _matWood);
                EnsureBoxCollider(new Vector3(0.30f, 0.030f, 0.046f));
            }
            else if (PartKind == RawPartKind.FerruleKit)
            {
                CreatePrim(PrimitiveType.Cylinder, "Ferrule", root, new Vector3(-0.015f, 0f, 0f), new Vector3(0.032f, 0.024f, 0.032f), _matBrass).localRotation = Quaternion.Euler(0f, 0f, 90f);
                CreatePrim(PrimitiveType.Cylinder, "Eraser", root, new Vector3(0.022f, 0f, 0f), new Vector3(0.028f, 0.018f, 0.028f), _matEraser).localRotation = Quaternion.Euler(0f, 0f, 90f);
                EnsureBoxCollider(new Vector3(0.08f, 0.045f, 0.045f));
            }
            else
            {
                // Full multi-layer Pencil Workpiece aligned along X axis (~0.30m long for crisp tactile handling!)
                _baseWood = CreatePrim(PrimitiveType.Cube, "BaseWood", root, Vector3.zero, new Vector3(0.30f, 0.028f, 0.046f), _matWood);
                _grooveCut = CreatePrim(PrimitiveType.Cube, "GrooveCut", root, new Vector3(0f, 0.011f, 0f), new Vector3(0.296f, 0.010f, 0.014f), _matDarkGroove);
                _leadCore = CreatePrim(PrimitiveType.Cylinder, "LeadCore", root, new Vector3(0f, 0.013f, 0f), new Vector3(0.012f, 0.142f, 0.012f), _matGraphite);
                _leadCore.localRotation = Quaternion.Euler(0f, 0f, 90f);
                _glueBead = CreatePrim(PrimitiveType.Cube, "GlueBead", root, new Vector3(0f, 0.015f, 0f), new Vector3(0.28f, 0.006f, 0.018f), _matGlue);
                _topWood = CreatePrim(PrimitiveType.Cube, "TopWood", root, new Vector3(0f, 0.024f, 0f), new Vector3(0.30f, 0.022f, 0.046f), _matWood);

                _paintCoat = CreatePrim(PrimitiveType.Cylinder, "PaintCoat", root, new Vector3(0f, 0.011f, 0f), new Vector3(0.044f, 0.135f, 0.044f), _matWood);
                _paintCoat.localRotation = Quaternion.Euler(0f, 0f, 90f);

                _ferrule = CreatePrim(PrimitiveType.Cylinder, "Ferrule", root, new Vector3(0.145f, 0.011f, 0f), new Vector3(0.046f, 0.018f, 0.046f), _matBrass);
                _ferrule.localRotation = Quaternion.Euler(0f, 0f, 90f);

                _eraser = CreatePrim(PrimitiveType.Cylinder, "Eraser", root, new Vector3(0.168f, 0.011f, 0f), new Vector3(0.040f, 0.016f, 0.040f), _matEraser);
                _eraser.localRotation = Quaternion.Euler(0f, 0f, 90f);

                // Secret carved message hidden inside faulty/4B wood (visible under close RMB inspect!)
                var txtGo = new GameObject("SecretCarvedText");
                txtGo.transform.SetParent(root, false);
                txtGo.transform.localPosition = new Vector3(0f, 0.036f, 0f);
                txtGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                _secretLabel = txtGo.AddComponent<TextMesh>();
                _secretLabel.characterSize = 0.008f;
                _secretLabel.fontSize = 26;
                _secretLabel.anchor = TextAnchor.MiddleCenter;
                _secretLabel.alignment = TextAlignment.Center;
                _secretLabel.color = new Color(0.85f, 0.15f, 0.15f, 1f);
                _secretLabel.gameObject.SetActive(false);

                EnsureBoxCollider(new Vector3(0.34f, 0.056f, 0.056f));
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
            _grooveCut = root.Find("GrooveCut");
            _leadCore = root.Find("LeadCore");
            _glueBead = root.Find("GlueBead");
            _topWood = root.Find("TopWood");
            _paintCoat = root.Find("PaintCoat");
            _ferrule = root.Find("Ferrule");
            _eraser = root.Find("Eraser");
            var st = root.Find("SecretCarvedText");
            if (st != null) _secretLabel = st.GetComponent<TextMesh>();
        }

        public void RefreshVisuals()
        {
            if (PartKind == RawPartKind.GraphiteRod)
            {
                if (_baseWood != null)
                    _baseWood.localScale = new Vector3(0.022f, 0.16f * Mathf.Clamp(CutLengthRatio, 0.35f, 1.05f), 0.022f);
                return;
            }
            if (PartKind != RawPartKind.PencilWorkpiece) return;
            EnsureVisualHierarchy();

            if (_visualRoot != null)
                _visualRoot.localRotation = Quaternion.Euler(VisualRollAngleDeg, 0f, 0f);

            bool showGroove = (Stage >= PencilStage.Grooved || LiveGrooveProgress > 0.05f) && Stage < PencilStage.Assembled;
            bool showLead = Stage >= PencilStage.LeadFitted && Stage < PencilStage.Painted;
            bool showGlue = (Stage >= PencilStage.Glued || LiveGlueFill > 0.04f) && Stage < PencilStage.Assembled;
            bool showTop = Stage >= PencilStage.Assembled && Stage < PencilStage.Painted;
            bool showCoat = Stage >= PencilStage.Painted || LivePaintFill > 0.05f;
            bool showCompleted = Stage >= PencilStage.Completed;

            float radScale = Quality.OverSanded ? 0.80f : 1.0f;

            if (_baseWood != null)
            {
                _baseWood.gameObject.SetActive(!showCoat || LivePaintFill < 0.85f);
                _baseWood.localScale = new Vector3(0.30f, 0.028f * radScale, 0.046f * radScale);
                if (_matWood != null)
                {
                    Color wCol = (Quality.WoodCracked || ShowLiveCrackScar)
                        ? new Color(0.56f, 0.25f, 0.18f)
                        : (Stage >= PencilStage.Sanded ? new Color(0.84f, 0.65f, 0.44f) : new Color(0.76f, 0.56f, 0.36f));
                    SetMatStyle(_matWood, wCol, Stage >= PencilStage.Sanded ? 0.48f : 0.22f, 0f);
                }
            }
            if (_grooveCut != null)
            {
                _grooveCut.gameObject.SetActive(showGroove);
                if (showGroove)
                {
                    float gProg = Stage >= PencilStage.Grooved ? 1f : Mathf.Clamp01(LiveGrooveProgress);
                    _grooveCut.localScale = new Vector3(0.296f * Mathf.Max(0.15f, gProg), 0.010f, ShowLiveCrackScar ? 0.020f : 0.014f);
                    if (_matDarkGroove != null)
                        SetMatStyle(_matDarkGroove, ShowLiveCrackScar ? new Color(0.68f, 0.16f, 0.14f) : new Color(0.38f, 0.24f, 0.14f), 0.15f, 0f);
                }
            }
            if (_leadCore != null)
            {
                _leadCore.gameObject.SetActive(showLead);
                if (showLead)
                {
                    float xShift = Quality.LeadMisaligned ? 0.018f : 0f;
                    _leadCore.localPosition = new Vector3(xShift, 0.013f, Quality.LeadMisaligned ? 0.006f : 0f);
                }
            }
            if (_glueBead != null)
            {
                _glueBead.gameObject.SetActive(showGlue);
                if (showGlue)
                {
                    float fill = Stage >= PencilStage.Glued ? (Quality.GlueOverflow ? 1.15f : 0.78f) : Mathf.Clamp01(LiveGlueFill);
                    float w = Quality.GlueOverflow ? 0.038f : Mathf.Lerp(0.010f, 0.024f, fill);
                    _glueBead.localScale = new Vector3(0.28f * Mathf.Clamp(fill + 0.18f, 0.2f, 1f), Quality.GlueOverflow ? 0.012f : 0.006f, w);
                    if (_matGlue != null)
                        SetMatStyle(_matGlue, Quality.GlueOverflow ? new Color(0.96f, 0.96f, 0.90f) : new Color(0.94f, 0.94f, 0.88f), 0.82f, 0f);
                }
            }
            if (_topWood != null)
            {
                _topWood.gameObject.SetActive(showTop);
                _topWood.localScale = new Vector3(0.30f, 0.022f * radScale, 0.046f * radScale);
            }

            if (_paintCoat != null)
            {
                _paintCoat.gameObject.SetActive(showCoat);
                if (showCoat)
                {
                    float paintRad = 0.044f * radScale * (Quality.PaintSmudged ? 1.07f : 1.0f);
                    float paintLen = Stage >= PencilStage.Painted ? 0.135f : 0.135f * Mathf.Clamp(LivePaintFill, 0.25f, 1f);
                    _paintCoat.localScale = new Vector3(paintRad, paintLen, paintRad);
                    var mr = _paintCoat.GetComponent<Renderer>();
                    if (mr != null && _matPaintDynamic != null)
                    {
                        Color col = GetUnityColor(Color);
                        if (Quality.PaintSmudged) col = UnityEngine.Color.Lerp(col, new Color(0.24f, 0.18f, 0.18f), 0.40f);
                        SetMatStyle(_matPaintDynamic, col, Quality.PaintSmudged ? 0.22f : 0.82f, 0.08f);
                        mr.sharedMaterial = _matPaintDynamic;
                    }
                }
            }

            if (_ferrule != null) _ferrule.gameObject.SetActive(showCompleted);
            if (_eraser != null) _eraser.gameObject.SetActive(showCompleted);

            if (_secretLabel != null)
            {
                _secretLabel.gameObject.SetActive(HasSecretText && !string.IsNullOrEmpty(SecretCarvedText));
                if (HasSecretText) _secretLabel.text = SecretCarvedText;
            }
        }

        public string GetDisplayLabel()
        {
            if (IsReturnedEvidence) return $"[VẬT TRẢ VỀ] Bút {GetColorName(Color)} {Grade} — Soi [Chuột phải] / Đọc [E]";
            string boxTag = IsFromBox7 ? " [HỘP #07]" : "";
            if (PartKind == RawPartKind.GraphiteRod) return $"Thanh Graphite ({Grade}){boxTag}";
            if (PartKind == RawPartKind.CedarTopHalf) return "Nửa Gỗ Cedar (Nắp trên)";
            if (PartKind == RawPartKind.FerruleKit) return "Bộ Vòng Kim Loại & Tẩy";

            string stageStr = Stage switch
            {
                PencilStage.RawBlock => "Thanh gỗ Cedar thô",
                PencilStage.Grooved => "Gỗ đã cắt rãnh",
                PencilStage.LeadFitted => $"Gỗ đã lắp lõi ({Grade})",
                PencilStage.Glued => "Gỗ đã bôi keo",
                PencilStage.Assembled => "Phôi bút vừa ghép",
                PencilStage.Trimmed => "Phôi bút đã cắt chuẩn",
                PencilStage.Sanded => "Thân bút đã mài nhẵn",
                PencilStage.Painted => $"Bút đã sơn ({GetColorName(Color)})",
                _ => $"Bút chì {GetColorName(Color)} {Grade}{boxTag} [Điểm {Quality.TotalScore} - Hạng {Quality.Grade}]"
            };
            return stageStr;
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

        private static Material CreateMat(Color col, float smooth = 0.3f, float metal = 0f)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(s);
            SetMatStyle(m, col, smooth, metal);
            return m;
        }
    }
}
