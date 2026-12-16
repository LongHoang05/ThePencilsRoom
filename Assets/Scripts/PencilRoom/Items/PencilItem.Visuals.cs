using UnityEngine;

namespace ThePencilRoom
{
    public partial class PencilItem : MonoBehaviour
    {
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
