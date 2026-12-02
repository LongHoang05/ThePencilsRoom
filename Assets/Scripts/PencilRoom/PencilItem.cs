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
        public bool HasSecretText;
        public string SecretCarvedText = "";
        public bool IsReturnedEvidence;
        public string MemoryWhisper = "";
        public bool IsFromBox7;
        public bool IsAnomalyRed;
        public bool HasResidualMemory;

        public Rigidbody Rb { get; private set; }
        public bool IsClamped { get; set; }
        public bool IsTopWoodHalf => PartKind == RawPartKind.CedarTopHalf;
        public int PlanedFlatness = 18;

        public bool ShowLiveCrackScar;
        public float LiveGrooveProgress; // 0..1 visual depth/length feedback while grooving
        public float LiveGlueFill;       // 0..1 live glue amount preview
        public float LivePaintFill;      // 0..1 live paint coat preview
        public float LivePlaneProgress;  // 0..1 flattening feedback while planing
        public float VisualRollAngleDeg; // 0..360 rotation while sanding/painting

        private Transform _baseWood;
        private Transform _grooveCut;
        private Transform _leadCore;
        private Transform _topWood;
        private Transform _glueBead;
        private Transform _paintCoat;
        private Transform _woodCone;
        private Transform _leadTip;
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

            _matWood = CreateMat(new Color(0.76f, 0.56f, 0.36f), 0.25f);
            _matDarkGroove = CreateMat(new Color(0.45f, 0.30f, 0.18f), 0.15f);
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
            if (PartKind == RawPartKind.GraphiteRod)
            {
                if (_baseWood != null)
                    _baseWood.localScale = new Vector3(Mathf.Clamp(CutLengthRatio, 0.35f, 1.05f), 1f, 1f);
                return;
            }
            if (PartKind != RawPartKind.PencilWorkpiece) return;
            EnsureVisualHierarchy();
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (_visualRoot != null)
                _visualRoot.localRotation = Quaternion.Euler(VisualRollAngleDeg, 0f, 0f);

            bool hasGroove = Stage >= PencilStage.Grooved || LiveGrooveProgress > 0.12f;
            bool isShapedPencil = Stage >= PencilStage.Trimmed; // Trimmed / Sanded / Painted / Completed use sharpened hex pencil geometry!
            bool showBaseRaw = !hasGroove && !isShapedPencil;
            bool showGrooveSlat = hasGroove && !isShapedPencil;
            bool showLead = Stage >= PencilStage.LeadFitted && !isShapedPencil;
            bool showGlue = (Stage >= PencilStage.Glued || LiveGlueFill > 0.04f) && Stage < PencilStage.Assembled;
            bool showTop = Stage == PencilStage.Assembled;
            bool showCoat = isShapedPencil || LivePaintFill > 0.05f;
            bool showCompleted = Stage >= PencilStage.Completed;

            float radScale = Quality.OverSanded ? 0.80f : 1.0f;

            if (_baseWood != null)
            {
                _baseWood.gameObject.SetActive(showBaseRaw);
                if (showBaseRaw)
                {
                    if (LivePlaneProgress > 0.01f)
                    {
                        _baseWood.localScale = new Vector3(1f, Mathf.Lerp(1.12f, 0.86f, LivePlaneProgress), 1f);
                        _baseWood.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(2.4f, 0f, LivePlaneProgress));
                    }
                    else
                    {
                        _baseWood.localScale = Vector3.one;
                        _baseWood.localRotation = Quaternion.identity;
                    }
                    ApplyCrackTint(_baseWood, Quality.WoodCracked || ShowLiveCrackScar);
                }
            }
            if (_grooveCut != null)
            {
                _grooveCut.gameObject.SetActive(showGrooveSlat);
                if (showGrooveSlat)
                {
                    _grooveCut.localScale = new Vector3(1f, radScale, radScale);
                    ApplyCrackTint(_grooveCut, Quality.WoodCracked || ShowLiveCrackScar);
                }
            }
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
            if (_woodCone != null)
            {
                _woodCone.gameObject.SetActive(isShapedPencil);
                if (isShapedPencil) _woodCone.localScale = new Vector3(1f, radScale, radScale);
            }
            if (_leadTip != null)
            {
                _leadTip.gameObject.SetActive(isShapedPencil);
                if (isShapedPencil) _leadTip.localScale = new Vector3(1f, radScale, radScale);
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

        public string GetDisplayLabel()
        {
            if (IsReturnedEvidence) return $"[VẬT TRẢ VỀ] Bút {GetColorName(Color)} {Grade} — Soi [Chuột phải] / Đọc [E]";
            string boxTag = IsFromBox7 ? " [HỘP #07]" : "";
            if (PartKind == RawPartKind.GraphiteRod) return $"Thanh Graphite ({Grade}){boxTag}";
            if (PartKind == RawPartKind.CedarTopHalf) return "Nắp Gỗ Cedar (Đã duỗi phẳng)";
            if (PartKind == RawPartKind.FerruleKit) return "Bộ Vòng Kim Loại & Tẩy";

            return Stage switch
            {
                PencilStage.RawBlock => "Thanh Gỗ Cedar thô",
                PencilStage.Grooved => "Gỗ đã cắt rãnh",
                PencilStage.LeadFitted => $"Gỗ đã lắp lõi ({Grade})",
                PencilStage.Glued => "Gỗ đã bôi keo",
                PencilStage.Assembled => "Phôi bút vừa ghép",
                PencilStage.Trimmed => "Phôi bút đang mài thân",
                PencilStage.Sanded => "Bút gỗ mộc đã gọt nhẵn",
                PencilStage.Painted => $"Bút đã sơn ({GetColorName(Color)})",
                _ => $"Bút chì {GetColorName(Color)} {Grade}{boxTag} [Điểm {Quality.TotalScore} - Hạng {Quality.Grade}]"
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
