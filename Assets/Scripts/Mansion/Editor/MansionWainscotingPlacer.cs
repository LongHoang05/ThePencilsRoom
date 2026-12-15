using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Applies the 2K Rosewood Veneer PBR material to Wainscoting_Panel.fbx and Wainscoting_Corner.fbx,
    /// builds normalized collider-free prefabs (auto-aligned from mesh normals & bounds),
    /// tiles 3D wainscoting + outside 90-degree corners + archway end-cap wraps seamlessly along all walls,
    /// and frames every MansionDoor opening with solid Rosewood door casings so zero hollow panel ends show.
    /// Isolated to Assets/Scenes/MansionMap.unity (never touches SampleScene.unity).
    /// </summary>
    public static class MansionWainscotingPlacer
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string TexDir = "Assets/Art/Mansion/TexturesPBR/RosewoodVeneer02";
        private const string MatPath = "Assets/Art/Mansion/M_Mansion_WainscotingRosewood.mat";
        private const string PanelFbxPath = "Assets/Art/Mansion/Models/Wainscoting/Wainscoting_Panel.fbx";
        private const string CornerFbxPath = "Assets/Art/Mansion/Models/Wainscoting/Wainscoting_Corner.fbx";
        private const string PrefabDir = "Assets/Prefabs/Mansion";
        private const string PanelPrefabPath = PrefabDir + "/PF_Wainscoting_Panel.prefab";
        private const string CornerPrefabPath = PrefabDir + "/PF_Wainscoting_Corner.prefab";
        private const string RootObjectName = "Mansion_Wainscoting_Root";

        // Classic 1950s chair-rail wainscoting height (meters); uniform scale keeps 45-degree corner miter exact.
        private const float TargetWainscotHeight = 1.18f;
        // Recesses the back top-lip overhang (~3.1cm raw scaled) cleanly into the wall so the vertical panel & baseboard hug the wall tightly.
        private const float WallEmbedDepth = 0.022f;
        // Width of solid Rosewood door casing jamb on the wall face (covers hollow wainscoting end completely).
        private const float DoorCasingFaceWidth = 0.11f;

        private struct WallBox
        {
            public string Name;
            public Bounds Bounds;
            public int Floor; // 1 or 2
            public float FloorY;
            public bool IsOuter;
        }

        private struct DoorInfo
        {
            public Transform Root;
            public Vector3 CenterFloor;
            public bool AlongX; // true = opening runs along X, wall thick along Z
            public float Width;
            public float Height;
            public float WallThick;
            public int Floor;
            public Bounds OpeningBounds;
        }

        private struct Interval
        {
            public float Min;
            public float Max;
            public Interval(float min, float max) { Min = min; Max = max; }
        }

        private struct CornerKey : IEquatable<CornerKey>
        {
            public int X;
            public int Z;
            public int Floor;
            public int Sx;
            public int Sz;

            public CornerKey(float x, float z, int floor, int sx, int sz)
            {
                X = Mathf.RoundToInt(x * 20f); // 5cm grid dedup
                Z = Mathf.RoundToInt(z * 20f);
                Floor = floor;
                Sx = sx;
                Sz = sz;
            }

            public bool Equals(CornerKey other) =>
                X == other.X && Z == other.Z && Floor == other.Floor && Sx == other.Sx && Sz == other.Sz;

            public override bool Equals(object obj) => obj is CornerKey k && Equals(k);
            public override int GetHashCode() => (X * 73856093) ^ (Z * 19349663) ^ (Floor * 83492791) ^ (Sx * 31) ^ (Sz * 17);
        }

        private struct EndCapKey : IEquatable<EndCapKey>
        {
            public int X;
            public int Z;
            public int Floor;
            public int Dir; // 0=+X, 1=-X, 2=+Z, 3=-Z

            public EndCapKey(float x, float z, int floor, int dir)
            {
                X = Mathf.RoundToInt(x * 20f);
                Z = Mathf.RoundToInt(z * 20f);
                Floor = floor;
                Dir = dir;
            }

            public bool Equals(EndCapKey other) =>
                X == other.X && Z == other.Z && Floor == other.Floor && Dir == other.Dir;

            public override bool Equals(object obj) => obj is EndCapKey k && Equals(k);
            public override int GetHashCode() => (X * 73856093) ^ (Z * 19349663) ^ (Floor * 83492791) ^ (Dir * 13);
        }

        [MenuItem("Tools/The Pencil Room/Apply Rosewood & Build 3D Wainscoting (MansionMap)")]
        public static void ApplyRosewoodAndBuildWainscoting()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi chạy công cụ ốp chân tường để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 1. Configure Rosewood 2K PBR textures & create URP Lit material
            Material rosewoodMat = SetupRosewoodPbrMaterial();
            if (rosewoodMat == null)
            {
                Debug.LogError("[MansionWainscotingPlacer] Failed to create Rosewood PBR material. Check textures in " + TexDir);
                return;
            }

            // 2. Remap the Rosewood PBR material directly onto BOTH FBX assets
            RemapFbxMaterial(PanelFbxPath, rosewoodMat);
            RemapFbxMaterial(CornerFbxPath, rosewoodMat);

            // 3. Build normalized, collider-free prefabs (auto-aligned from exact mesh normals & bounds)
            EnsureFolder(PrefabDir);
            if (!BuildNormalizedPrefabs(rosewoodMat, out GameObject panelPrefab, out GameObject cornerPrefab,
                out float panelWidth, out float panelDepth, out float cornerWingLen))
            {
                Debug.LogError("[MansionWainscotingPlacer] Failed to build wainscoting prefabs. Check FBX files.");
                return;
            }

            float frontProjection = panelDepth - WallEmbedDepth;
            Debug.Log($"[MansionWainscotingPlacer] Prefabs ready | Height={TargetWainscotHeight:F2}m, PanelW={panelWidth:F3}m, FrontProj={frontProjection:F3}m, CornerWing={cornerWingLen:F3}m");

            // 4. Open MansionMap.unity if not already active
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 5. Place 3D Wainscoting panels, outside corners, archway end-cap wraps, and Rosewood door casings
            PlaceWainscotingInMansion(
                panelPrefab, cornerPrefab, rosewoodMat,
                panelWidth, frontProjection, cornerWingLen,
                out int panelCount, out int cornerCount, out int endCapCount, out int casingCount);

            // 6. Re-bake Reflection Probes so reflections pick up the new warm rosewood woodwork
            int bakedProbes = ReBakeReflectionProbes();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionWainscotingPlacer] DONE! Placed {panelCount} panels + {cornerCount} corners + {endCapCount} archway end-wraps + {casingCount} Rosewood door casings | Baked {bakedProbes} probes.");
        }

        [MenuItem("Tools/The Pencil Room/Remove 3D Wainscoting (MansionMap)")]
        public static void RemoveWainscoting()
        {
            if (EditorApplication.isPlaying) return;
            var existing = GameObject.Find(RootObjectName);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing);
                EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
                EditorSceneManager.SaveOpenScenes();
                Debug.Log("[MansionWainscotingPlacer] Removed " + RootObjectName);
            }
        }

        // =========================================================================
        // 1. ROSEWOOD 2K PBR MATERIAL SETUP
        // =========================================================================
        private static Material SetupRosewoodPbrMaterial()
        {
            string diffPath = TexDir + "/rosewood_veneer_02_diff_2k.jpg";
            string norPath = TexDir + "/rosewood_veneer_02_nor_gl_2k.jpg";
            string aoPath = TexDir + "/rosewood_veneer_02_ao_2k.jpg";
            string roughPath = TexDir + "/rosewood_veneer_02_rough_2k.jpg";
            string metSmoothPath = TexDir + "/rosewood_veneer_02_metsmooth.png";

            if (!File.Exists(Path.GetFullPath(metSmoothPath)) && File.Exists(Path.GetFullPath(roughPath)))
            {
                GenerateMetSmoothFromRoughness(roughPath, metSmoothPath, 1024);
                AssetDatabase.ImportAsset(metSmoothPath, ImportAssetOptions.ForceUpdate);
            }

            ConfigureTextureImporter(diffPath, TextureImporterType.Default, srgb: true, maxSize: 2048, hasAlpha: false);
            ConfigureTextureImporter(norPath, TextureImporterType.NormalMap, srgb: false, maxSize: 2048, hasAlpha: false);
            ConfigureTextureImporter(aoPath, TextureImporterType.Default, srgb: false, maxSize: 2048, hasAlpha: false);
            ConfigureTextureImporter(metSmoothPath, TextureImporterType.Default, srgb: false, maxSize: 1024, hasAlpha: true);

            Texture2D diff = AssetDatabase.LoadAssetAtPath<Texture2D>(diffPath);
            Texture2D nor = AssetDatabase.LoadAssetAtPath<Texture2D>(norPath);
            Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(aoPath);
            Texture2D met = AssetDatabase.LoadAssetAtPath<Texture2D>(metSmoothPath);

            if (diff == null) return null;

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, MatPath);
            }

            mat.SetTexture("_BaseMap", diff);
            mat.SetColor("_BaseColor", new Color(0.74f, 0.64f, 0.58f, 1f));
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);

            if (nor != null)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.SetFloat("_BumpScale", 1.1f);
                mat.EnableKeyword("_NORMALMAP");
            }

            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", 0.85f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }

            if (met != null)
            {
                mat.SetTexture("_MetallicGlossMap", met);
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.90f);
                if (mat.HasProperty("_SmoothnessTextureChannel"))
                    mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.36f);
            }

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static void GenerateMetSmoothFromRoughness(string roughAssetPath, string outAssetPath, int dstSize)
        {
            byte[] bytes = File.ReadAllBytes(Path.GetFullPath(roughAssetPath));
            Texture2D src = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
            src.LoadImage(bytes);
            int rw = src.width, rh = src.height;
            Color32[] sp = src.GetPixels32();
            Color32[] dp = new Color32[dstSize * dstSize];

            for (int y = 0; y < dstSize; y++)
            {
                int sy = (int)((long)y * rh / dstSize);
                int sy2 = Mathf.Min(sy + 1, rh - 1);
                for (int x = 0; x < dstSize; x++)
                {
                    int sx = (int)((long)x * rw / dstSize);
                    int sx2 = Mathf.Min(sx + 1, rw - 1);
                    int r = (sp[sy * rw + sx].r + sp[sy * rw + sx2].r +
                             sp[sy2 * rw + sx].r + sp[sy2 * rw + sx2].r) / 4;
                    byte smooth = (byte)Mathf.Clamp(255 - r, 0, 255);
                    dp[y * dstSize + x] = new Color32(0, 0, 0, smooth);
                }
            }

            Texture2D dst = new Texture2D(dstSize, dstSize, TextureFormat.RGBA32, false, true);
            dst.SetPixels32(dp);
            dst.Apply();
            File.WriteAllBytes(Path.GetFullPath(outAssetPath), dst.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(src);
            UnityEngine.Object.DestroyImmediate(dst);
        }

        private static void ConfigureTextureImporter(string path, TextureImporterType type, bool srgb, int maxSize, bool hasAlpha)
        {
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) return;
            ti.textureType = type;
            if (type == TextureImporterType.Default)
            {
                ti.sRGBTexture = srgb;
                ti.alphaSource = hasAlpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                ti.alphaIsTransparency = false;
            }
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 8;
            ti.maxTextureSize = maxSize;
            ti.mipmapEnabled = true;
            ti.SaveAndReimport();
        }

        private static void RemapFbxMaterial(string fbxPath, Material targetMat)
        {
            var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null) return;

            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.addCollider = false;

            var subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
            bool remappedAny = false;
            foreach (var sub in subAssets)
            {
                if (sub is Material subMat)
                {
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), subMat.name), targetMat);
                    remappedAny = true;
                }
            }

            if (!remappedAny)
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Material"), targetMat);

            mi.SaveAndReimport();
        }

        // =========================================================================
        // 2. AUTO-NORMALIZE FBX PREFABS (EXACT ORIENTATION, PIVOT & UNIFORM SCALE)
        // =========================================================================
        private static bool BuildNormalizedPrefabs(
            Material rosewoodMat,
            out GameObject panelPrefab,
            out GameObject cornerPrefab,
            out float panelWidth,
            out float panelDepth,
            out float cornerWingLen)
        {
            panelPrefab = null;
            cornerPrefab = null;
            panelWidth = 0.65f;
            panelDepth = 0.105f;
            cornerWingLen = 0.056f;

            GameObject panelFbx = AssetDatabase.LoadAssetAtPath<GameObject>(PanelFbxPath);
            GameObject cornerFbx = AssetDatabase.LoadAssetAtPath<GameObject>(CornerFbxPath);
            if (panelFbx == null || cornerFbx == null) return false;

            // --- Build PF_Wainscoting_Panel ---
            GameObject pRoot = new GameObject("PF_Wainscoting_Panel");
            Transform pHolder = new GameObject("ModelOffset").transform;
            pHolder.SetParent(pRoot.transform, false);

            GameObject pModel = (GameObject)PrefabUtility.InstantiatePrefab(panelFbx);
            pModel.transform.SetParent(pHolder, false);
            ZeroImportedRootTranslation(pModel);
            StripCollidersAndAssignMat(pModel, rosewoodMat);

            Vector3 panelFront = MeasureAverageNormalXZ(pRoot);
            float panelYaw = SnapAngleTo90(Vector3.SignedAngle(panelFront, Vector3.forward, Vector3.up));
            pHolder.localRotation = Quaternion.Euler(0f, panelYaw, 0f);

            Bounds pRawBounds = MeasureVertexBounds(pRoot);
            float uniformScale = TargetWainscotHeight / Mathf.Max(0.01f, pRawBounds.size.y);
            pHolder.localScale = Vector3.one * uniformScale;

            Bounds pScaled = MeasureVertexBounds(pRoot);
            // Center X = 0, Bottom Y = 0, Back Lip = -WallEmbedDepth (so main molding sits snugly flush against wall!)
            pHolder.localPosition = new Vector3(
                -pScaled.center.x,
                -pScaled.min.y,
                -pScaled.min.z - WallEmbedDepth);

            Bounds pFinal = MeasureVertexBounds(pRoot);
            panelWidth = pFinal.size.x;
            panelDepth = pFinal.size.z;

            MarkStaticVisual(pRoot);
            panelPrefab = PrefabUtility.SaveAsPrefabAsset(pRoot, PanelPrefabPath);
            UnityEngine.Object.DestroyImmediate(pRoot);

            // --- Build PF_Wainscoting_Corner ---
            GameObject cRoot = new GameObject("PF_Wainscoting_Corner");
            Transform cHolder = new GameObject("ModelOffset").transform;
            cHolder.SetParent(cRoot.transform, false);

            GameObject cModel = (GameObject)PrefabUtility.InstantiatePrefab(cornerFbx);
            cModel.transform.SetParent(cHolder, false);
            ZeroImportedRootTranslation(cModel);
            StripCollidersAndAssignMat(cModel, rosewoodMat);

            Vector3 cornerOut = MeasureAverageNormalXZ(cRoot);
            Vector3 targetBisector = new Vector3(1f, 0f, 1f).normalized;
            float cornerYaw = SnapAngleTo90(Vector3.SignedAngle(cornerOut, targetBisector, Vector3.up));
            cHolder.localRotation = Quaternion.Euler(0f, cornerYaw, 0f);
            cHolder.localScale = Vector3.one * uniformScale;

            Bounds cScaled = MeasureVertexBounds(cRoot);
            float frontReach = panelDepth - WallEmbedDepth;
            cHolder.localPosition = new Vector3(
                frontReach - cScaled.max.x,
                -cScaled.min.y,
                frontReach - cScaled.max.z);

            Bounds cFinal = MeasureVertexBounds(cRoot);
            cornerWingLen = Mathf.Max(0.01f, Mathf.Max(-cFinal.min.x, -cFinal.min.z));

            MarkStaticVisual(cRoot);
            cornerPrefab = PrefabUtility.SaveAsPrefabAsset(cRoot, CornerPrefabPath);
            UnityEngine.Object.DestroyImmediate(cRoot);

            return panelPrefab != null && cornerPrefab != null;
        }

        private static void ZeroImportedRootTranslation(GameObject fbxInstance)
        {
            fbxInstance.transform.localPosition = Vector3.zero;
            if (fbxInstance.transform.childCount == 1)
                fbxInstance.transform.GetChild(0).localPosition = Vector3.zero;
        }

        private static void StripCollidersAndAssignMat(GameObject go, Material mat)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = mat;
                mr.sharedMaterials = mats;
            }
        }

        private static Vector3 MeasureAverageNormalXZ(GameObject root)
        {
            Vector3 sum = Vector3.zero;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Vector3[] verts = m.vertices;
                Vector3[] norms = m.normals;
                int[] tris = m.triangles;
                Transform t = mf.transform;
                if (norms == null || norms.Length != verts.Length) continue;

                for (int i = 0; i + 2 < tris.Length; i += 3)
                {
                    int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
                    Vector3 a = t.TransformPoint(verts[i0]);
                    Vector3 b = t.TransformPoint(verts[i1]);
                    Vector3 c = t.TransformPoint(verts[i2]);
                    float area = Vector3.Cross(b - a, c - a).magnitude;
                    Vector3 avgTriNorm = t.TransformDirection((norms[i0] + norms[i1] + norms[i2]) / 3f).normalized;
                    avgTriNorm.y = 0f;
                    sum += avgTriNorm * area;
                }
            }
            if (sum.sqrMagnitude < 1e-6f) return Vector3.forward;
            return sum.normalized;
        }

        private static Bounds MeasureVertexBounds(GameObject root)
        {
            bool init = false;
            Bounds b = new Bounds();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Transform t = mf.transform;
                foreach (var v in m.vertices)
                {
                    Vector3 wp = t.TransformPoint(v);
                    if (!init) { b = new Bounds(wp, Vector3.zero); init = true; }
                    else b.Encapsulate(wp);
                }
            }
            return b;
        }

        private static float SnapAngleTo90(float deg) => Mathf.Round(deg / 90f) * 90f;

        private static void MarkStaticVisual(GameObject root)
        {
            StaticEditorFlags flags =
                StaticEditorFlags.ContributeGI |
                StaticEditorFlags.BatchingStatic |
                StaticEditorFlags.OccludeeStatic |
                StaticEditorFlags.ReflectionProbeStatic;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }

        // =========================================================================
        // 3. SMART MANSION WALL, ARCHWAY END-CAP & ROSEWOOD DOOR CASING PLACEMENT
        // =========================================================================
        private static void PlaceWainscotingInMansion(
            GameObject panelPrefab,
            GameObject cornerPrefab,
            Material rosewoodMat,
            float panelWidth,
            float frontProjection,
            float cornerWingLen,
            out int placedPanels,
            out int placedCorners,
            out int placedEndCaps,
            out int placedCasings)
        {
            placedPanels = 0;
            placedCorners = 0;
            placedEndCaps = 0;
            placedCasings = 0;

            GameObject mansionRoot = GameObject.Find("MansionMap_Root");
            GameObject oldRoot = GameObject.Find(RootObjectName);
            if (oldRoot != null) UnityEngine.Object.DestroyImmediate(oldRoot);

            Transform wainRoot = new GameObject(RootObjectName).transform;
            if (mansionRoot != null) wainRoot.SetParent(mansionRoot.transform, false);

            Transform f1Group = new GameObject("Wainscoting_Floor1").transform;
            f1Group.SetParent(wainRoot, false);
            Transform f2Group = new GameObject("Wainscoting_Floor2").transform;
            f2Group.SetParent(wainRoot, false);
            Transform casingGroup = new GameObject("Rosewood_DoorCasings").transform;
            casingGroup.SetParent(wainRoot, false);

            // 1. Align all 1950s Moonlight Windows so their bottom sill (FrameBot) rests flush ON TOP of the 1.18m Rosewood chair rail!
            //    This lets full-height 1.18m wainscoting run 100% continuously under every window with perfectly aligned baseboard & molding lines!
            AlignWindowsOntoChairRail();

            // 2. Gather all solid wall segments
            var walls = new List<WallBox>();

            foreach (var mr in UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                if (mr == null || !mr.gameObject.activeInHierarchy) continue;
                string n = mr.gameObject.name;

                if (mr.GetComponentInParent<MansionDoor>() != null) continue;
                if (!n.Contains("_Seg") || n.Contains("_Lintel")) continue;

                bool isF1 = n.StartsWith("F1_");
                bool isF2 = n.StartsWith("F2_");
                if (!isF1 && !isF2) continue;

                Bounds b = mr.bounds;
                if (b.size.y < 2.2f) continue;

                walls.Add(new WallBox
                {
                    Name = n,
                    Bounds = b,
                    Floor = isF1 ? 1 : 2,
                    FloorY = isF1 ? 0.0f : 4.2f,
                    IsOuter = n.Contains("_Outer_")
                });
            }

            // 2b. Detect centerline-to-centerline 90-degree L-corner notches (0.12m x 0.12m gap where an X-wall meets a Z-wall)
            Material wallMat = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Mansion/M_Mansion_Wall.mat");
            ResolveLCornerNotches(walls, f1Group, f2Group, wallMat);

            // 3. Gather all MansionDoors (using exact geometric opening width/height — works even if door is open or closed!)
            var doors = CollectDoors(walls);

            // 4. Build solid Rosewood Door Casings around every MansionDoor (hides bare blue wall edge + caps hollow panel ends!)
            foreach (var d in doors)
            {
                BuildRosewoodDoorCasing(d, casingGroup, rosewoodMat, frontProjection);
                placedCasings++;
            }

            var placedCornerKeys = new HashSet<CornerKey>();
            var placedEndCapKeys = new HashSet<EndCapKey>();

            // 5. Tile wainscoting along all wall faces, place outside corners, and wrap exposed archway ends seamlessly!
            foreach (var w in walls)
            {
                Transform floorParent = w.Floor == 1 ? f1Group : f2Group;
                bool alongX = w.Bounds.size.x >= w.Bounds.size.z;

                if (alongX)
                {
                    bool doPosZ = !w.IsOuter || w.Bounds.center.z < 0f;
                    bool doNegZ = !w.IsOuter || w.Bounds.center.z > 0f;

                    if (doPosZ)
                        ProcessWallFace(w, alongX: true, normalSign: +1, walls, doors,
                            placedCornerKeys, panelPrefab, cornerPrefab, panelWidth, cornerWingLen, floorParent,
                            ref placedPanels, ref placedCorners);
                    if (doNegZ)
                        ProcessWallFace(w, alongX: true, normalSign: -1, walls, doors,
                            placedCornerKeys, panelPrefab, cornerPrefab, panelWidth, cornerWingLen, floorParent,
                            ref placedPanels, ref placedCorners);

                    // Wrap exposed short wall ends (at minX facing -X and maxX facing +X) on interior walls!
                    if (!w.IsOuter)
                    {
                        TryWrapArchwayEnd(w, alongX: true, endSign: -1, walls, doors, placedEndCapKeys,
                            panelPrefab, panelWidth, cornerWingLen, floorParent, ref placedEndCaps);
                        TryWrapArchwayEnd(w, alongX: true, endSign: +1, walls, doors, placedEndCapKeys,
                            panelPrefab, panelWidth, cornerWingLen, floorParent, ref placedEndCaps);
                    }
                }
                else
                {
                    bool doPosX = !w.IsOuter || w.Bounds.center.x < 0f;
                    bool doNegX = !w.IsOuter || w.Bounds.center.x > 0f;

                    if (doPosX)
                        ProcessWallFace(w, alongX: false, normalSign: +1, walls, doors,
                            placedCornerKeys, panelPrefab, cornerPrefab, panelWidth, cornerWingLen, floorParent,
                            ref placedPanels, ref placedCorners);
                    if (doNegX)
                        ProcessWallFace(w, alongX: false, normalSign: -1, walls, doors,
                            placedCornerKeys, panelPrefab, cornerPrefab, panelWidth, cornerWingLen, floorParent,
                            ref placedPanels, ref placedCorners);

                    // Wrap exposed short wall ends (at minZ facing -Z and maxZ facing +Z) on interior walls!
                    if (!w.IsOuter)
                    {
                        TryWrapArchwayEnd(w, alongX: false, endSign: -1, walls, doors, placedEndCapKeys,
                            panelPrefab, panelWidth, cornerWingLen, floorParent, ref placedEndCaps);
                        TryWrapArchwayEnd(w, alongX: false, endSign: +1, walls, doors, placedEndCapKeys,
                            panelPrefab, panelWidth, cornerWingLen, floorParent, ref placedEndCaps);
                    }
                }
            }
        }

        /// <summary>
        /// Places every 1950s Moonlight Window so its bottom sill (FrameBot at localY = -1.20) rests cleanly on top of
        /// TargetWainscotHeight (1.18m) while CurtainRod stays ~13cm below the 3.90m ceiling — matching real 1950s architecture!
        /// </summary>
        private static void AlignWindowsOntoChairRail()
        {
            var decor = GameObject.Find("Mansion_1950s_Decor");
            if (decor == null) return;

            float desiredLocalOffsetY = TargetWainscotHeight + 1.22f; // 2.40m above floor -> FrameBot spans 1.14..1.26m, Glass starts 1.225m!
            foreach (Transform child in decor.transform)
            {
                if (child == null || !child.name.StartsWith("Window_")) continue;
                float floorY = child.name.StartsWith("Window_F2_") || child.position.y > 4.0f ? 4.2f : 0.0f;
                Vector3 p = child.position;
                p.y = floorY + desiredLocalOffsetY;
                child.position = p;
                EditorUtility.SetDirty(child);
            }
        }

        /// <summary>
        /// In GrandMansion40x30Builder, perpendicular interior walls meet centerline-to-centerline (e.g. X wall ends at ±7.50
        /// while Z wall spans X=[-7.62..-7.38]), creating a 12cm x 12cm stepped notch at every 90-degree outside L-corner.
        /// This fills each notch cleanly up to ceiling height AND extends both wall bounds to the true outer corner vertex
        /// so PF_Wainscoting_Corner & PF_Wainscoting_Panel wrap seamlessly with zero bare blue corner strip!
        /// </summary>
        private static void ResolveLCornerNotches(List<WallBox> walls, Transform f1Group, Transform f2Group, Material wallMat)
        {
            var addedNotches = new HashSet<string>();

            for (int i = 0; i < walls.Count; i++)
            {
                WallBox a = walls[i];
                if (a.IsOuter) continue;
                bool aAlongX = a.Bounds.size.x >= a.Bounds.size.z;
                if (!aAlongX) continue; // pair each X-wall (a) with each Z-wall (b) on the same floor

                for (int j = 0; j < walls.Count; j++)
                {
                    if (i == j) continue;
                    WallBox b = walls[j];
                    if (b.IsOuter || b.Floor != a.Floor) continue;
                    bool bAlongX = b.Bounds.size.x >= b.Bounds.size.z;
                    if (bAlongX) continue;

                    float halfThickA = a.Bounds.size.z * 0.5f; // ~0.12m
                    float halfThickB = b.Bounds.size.x * 0.5f; // ~0.12m

                    // Check if X-wall 'a' ends at Z-wall 'b' centerline (X) AND Z-wall 'b' ends at X-wall 'a' centerline (Z)
                    int endSignA = 0; // -1 if a.min.x meets b.center.x, +1 if a.max.x meets b.center.x
                    if (Mathf.Abs(a.Bounds.min.x - b.Bounds.center.x) < 0.05f) endSignA = -1;
                    else if (Mathf.Abs(a.Bounds.max.x - b.Bounds.center.x) < 0.05f) endSignA = +1;
                    else continue;

                    int endSignB = 0; // -1 if b.min.z meets a.center.z, +1 if b.max.z meets a.center.z
                    if (Mathf.Abs(b.Bounds.min.z - a.Bounds.center.z) < 0.05f) endSignB = -1;
                    else if (Mathf.Abs(b.Bounds.max.z - a.Bounds.center.z) < 0.05f) endSignB = +1;
                    else continue;

                    // Extend X-wall 'a' outward by halfThickB on its touching end, and Z-wall 'b' outward by halfThickA on its touching end
                    Bounds ba = a.Bounds;
                    if (endSignA < 0) ba.Encapsulate(new Vector3(b.Bounds.min.x, ba.center.y, ba.center.z));
                    else              ba.Encapsulate(new Vector3(b.Bounds.max.x, ba.center.y, ba.center.z));
                    a.Bounds = ba;
                    walls[i] = a;

                    Bounds bb = b.Bounds;
                    if (endSignB < 0) bb.Encapsulate(new Vector3(bb.center.x, bb.center.y, a.Bounds.min.z));
                    else              bb.Encapsulate(new Vector3(bb.center.x, bb.center.y, a.Bounds.max.z));
                    b.Bounds = bb;
                    walls[j] = b;

                    // Fill the missing 12cm x 12cm vertical wall notch (from floor to wall top) so upper blue plaster also forms a crisp 90-deg corner!
                    float notchMinX = endSignA < 0 ? b.Bounds.min.x : b.Bounds.center.x;
                    float notchMaxX = endSignA < 0 ? b.Bounds.center.x : b.Bounds.max.x;
                    float notchMinZ = endSignB < 0 ? a.Bounds.min.z : a.Bounds.center.z;
                    float notchMaxZ = endSignB < 0 ? a.Bounds.center.z : a.Bounds.max.z;

                    float nx = (notchMinX + notchMaxX) * 0.5f;
                    float nz = (notchMinZ + notchMaxZ) * 0.5f;
                    string key = $"{a.Floor}_{Mathf.RoundToInt(nx * 20)}_{Mathf.RoundToInt(nz * 20)}";
                    if (addedNotches.Add(key) && wallMat != null)
                    {
                        float wallH = Mathf.Min(a.Bounds.size.y, b.Bounds.size.y);
                        Transform floorParent = a.Floor == 1 ? f1Group : f2Group;
                        Vector3 fillSize = new Vector3(Mathf.Max(0.02f, notchMaxX - notchMinX), wallH, Mathf.Max(0.02f, notchMaxZ - notchMinZ));
                        var pb = UnityEngine.ProBuilder.ShapeGenerator.GenerateCube(UnityEngine.ProBuilder.PivotLocation.Center, fillSize);
                        pb.name = $"WallCornerFill_{key}";
                        pb.transform.SetParent(floorParent, false);
                        pb.transform.position = new Vector3(nx, a.FloorY + wallH * 0.5f, nz);
                        pb.ToMesh();
                        pb.Refresh();
                        var fillMr = pb.GetComponent<MeshRenderer>();
                        if (fillMr != null) fillMr.sharedMaterial = wallMat;
                        MarkStaticVisual(pb.gameObject);
                    }
                }
            }
        }

        private static List<DoorInfo> CollectDoors(List<WallBox> walls)
        {
            var result = new List<DoorInfo>();
            var allDoors = UnityEngine.Object.FindObjectsByType<MansionDoor>(FindObjectsSortMode.None);
            foreach (var md in allDoors)
            {
                if (md == null || !md.gameObject.activeInHierarchy) continue;

                Vector3 pos = md.transform.position;
                int floor = pos.y > 2.1f ? 2 : 1;
                float floorY = floor == 1 ? 0.0f : 4.2f;

                // Determine orientation from transform.right (opening runs along door's local X axis)
                bool alongX = Mathf.Abs(md.transform.right.x) > 0.5f;

                // Determine opening width from HingePivot local X (always exact even if door is swung open!)
                float width = 1.40f;
                if (md.HingePivot != null)
                {
                    float hx = Mathf.Abs(md.HingePivot.localPosition.x);
                    if (hx > 0.25f) width = hx * 2f;
                }

                // Determine opening height from leaf mesh height (+ 4cm top/bottom clearance)
                float height = md.IsEmergencyExit ? 2.90f : 2.45f;
                var leafMr = md.GetComponentInChildren<MeshRenderer>();
                if (leafMr != null && leafMr.bounds.size.y > 1.5f)
                    height = leafMr.bounds.size.y + 0.04f;

                // Detect wall thickness from nearest wall segment touching either edge of this door opening
                float wallThick = md.IsEmergencyExit ? 1.00f : 0.24f;
                foreach (var w in walls)
                {
                    if (w.Floor != floor) continue;
                    bool wAlongX = w.Bounds.size.x >= w.Bounds.size.z;
                    if (wAlongX != alongX) continue;
                    float perpDist = alongX ? Mathf.Abs(w.Bounds.center.z - pos.z) : Mathf.Abs(w.Bounds.center.x - pos.x);
                    float runDist = alongX
                        ? Mathf.Min(Mathf.Abs(w.Bounds.min.x - pos.x), Mathf.Abs(w.Bounds.max.x - pos.x))
                        : Mathf.Min(Mathf.Abs(w.Bounds.min.z - pos.z), Mathf.Abs(w.Bounds.max.z - pos.z));
                    if (perpDist < 0.15f && runDist < width * 0.5f + 0.35f)
                    {
                        wallThick = alongX ? w.Bounds.size.z : w.Bounds.size.x;
                        break;
                    }
                }

                // Exact world opening bounding box (expanded slightly in depth & by DoorCasingFaceWidth along opening axis)
                Vector3 center = new Vector3(pos.x, floorY + height * 0.5f, pos.z);
                Vector3 size = alongX
                    ? new Vector3(width + 0.20f, height + 0.20f, wallThick + 0.32f)
                    : new Vector3(wallThick + 0.32f, height + 0.20f, width + 0.20f);

                result.Add(new DoorInfo
                {
                    Root = md.transform,
                    CenterFloor = new Vector3(pos.x, floorY, pos.z),
                    AlongX = alongX,
                    Width = width,
                    Height = height,
                    WallThick = wallThick,
                    Floor = floor,
                    OpeningBounds = new Bounds(center, size)
                });
            }
            return result;
        }

        private static void BuildRosewoodDoorCasing(DoorInfo d, Transform parent, Material rosewoodMat, float frontProjection)
        {
            GameObject frameGo = new GameObject($"DoorCasing_F{d.Floor}_{d.Root.name}");
            frameGo.transform.SetParent(parent, false);
            frameGo.transform.position = d.CenterFloor;
            frameGo.transform.rotation = d.AlongX ? Quaternion.identity : Quaternion.Euler(0f, 90f, 0f);

            // Casing wraps full wall thickness + slightly proud of wainscoting front so panel ends bury cleanly inside solid Rosewood!
            float casingDepth = d.WallThick + (frontProjection + 0.012f) * 2f;
            float jambW = DoorCasingFaceWidth;
            float halfOpenW = d.Width * 0.5f;

            // Left & Right vertical jamb casings (sit outside opening [halfOpenW .. halfOpenW + jambW], plus 1.2cm inner reveal)
            float jambTotalW = jambW + 0.012f;
            float jambCenterX = halfOpenW - 0.012f + jambTotalW * 0.5f;
            float jambH = d.Height + jambW;

            MakeSolidWoodBox("Jamb_L", frameGo.transform,
                new Vector3(-jambCenterX, jambH * 0.5f, 0f),
                new Vector3(jambTotalW, jambH, casingDepth), rosewoodMat);

            MakeSolidWoodBox("Jamb_R", frameGo.transform,
                new Vector3(jambCenterX, jambH * 0.5f, 0f),
                new Vector3(jambTotalW, jambH, casingDepth), rosewoodMat);

            // Top Header casing spanning across both jambs
            float headerW = d.Width + jambW * 2f + 0.04f;
            MakeSolidWoodBox("Header_Top", frameGo.transform,
                new Vector3(0f, d.Height + jambW * 0.5f, 0f),
                new Vector3(headerW, jambW, casingDepth + 0.02f), rosewoodMat);

            // Inner top soffit reveal lining the blue lintel underside
            MakeSolidWoodBox("Header_Soffit", frameGo.transform,
                new Vector3(0f, d.Height - 0.008f, 0f),
                new Vector3(d.Width, 0.018f, d.WallThick + 0.01f), rosewoodMat);

            MarkStaticVisual(frameGo);
        }

        private static void MakeSolidWoodBox(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = size;

            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);

            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null) mr.sharedMaterial = mat;
        }

        /// <summary>
        /// Wraps the exposed short end (0.24m thick) of an interior wall segment at an open archway or free corridor end
        /// with a connecting PF_Wainscoting_Panel strip between the two outside corners — eliminating any bare blue wall gap!
        /// </summary>
        private static void TryWrapArchwayEnd(
            WallBox w,
            bool alongX,
            int endSign, // -1 = min end, +1 = max end
            List<WallBox> allWalls,
            List<DoorInfo> doors,
            HashSet<EndCapKey> placedEndCapKeys,
            GameObject panelPrefab,
            float panelWidth,
            float cornerWingLen,
            Transform parent,
            ref int placedEndCaps)
        {
            float endCoord = alongX
                ? (endSign > 0 ? w.Bounds.max.x : w.Bounds.min.x)
                : (endSign > 0 ? w.Bounds.max.z : w.Bounds.min.z);
            float midPerp = alongX ? w.Bounds.center.z : w.Bounds.center.x;
            float wallThick = alongX ? w.Bounds.size.z : w.Bounds.size.x;
            float halfThick = wallThick * 0.5f;

            // Check that the end face is genuinely open air (not touching a perpendicular wall and not a MansionDoor opening!)
            float probeX = alongX ? endCoord + endSign * 0.06f : midPerp;
            float probeZ = alongX ? midPerp : endCoord + endSign * 0.06f;
            if (PointInsideAnyWall(probeX, probeZ, w.Floor, allWalls))
                return;

            // Check both sides of the wall near the end are also open (true free archway pier end, not an L-junction)
            float sideA_X = alongX ? endCoord - endSign * 0.06f : midPerp + halfThick + 0.06f;
            float sideA_Z = alongX ? midPerp + halfThick + 0.06f : endCoord - endSign * 0.06f;
            float sideB_X = alongX ? endCoord - endSign * 0.06f : midPerp - halfThick - 0.06f;
            float sideB_Z = alongX ? midPerp - halfThick - 0.06f : endCoord - endSign * 0.06f;
            bool sideAOpen = !PointInsideAnyWall(sideA_X, sideA_Z, w.Floor, allWalls);
            bool sideBOpen = !PointInsideAnyWall(sideB_X, sideB_Z, w.Floor, allWalls);
            if (!sideAOpen && !sideBOpen) return;

            // Skip if this end is framed by a Rosewood Door Casing
            if (IsNearDoorOpening(alongX, endCoord, midPerp, w.FloorY, doors))
                return;

            int dirCode = alongX ? (endSign > 0 ? 0 : 1) : (endSign > 0 ? 2 : 3);
            var key = new EndCapKey(alongX ? endCoord : midPerp, alongX ? midPerp : endCoord, w.Floor, dirCode);
            if (!placedEndCapKeys.Add(key)) return;

            // Span the exact space between the two outside corners (if both corners exist, pull back by cornerWingLen on each side;
            // slight 0.01m overlap ensures zero hairline crack!)
            float pullA = sideAOpen ? Mathf.Max(0f, cornerWingLen - 0.006f) : 0f;
            float pullB = sideBOpen ? Mathf.Max(0f, cornerWingLen - 0.006f) : 0f;
            float minPerp = (midPerp - halfThick) + pullB;
            float maxPerp = (midPerp + halfThick) - pullA;
            float span = maxPerp - minPerp;
            if (span < 0.03f) return;

            float centerPerp = (minPerp + maxPerp) * 0.5f;
            Vector3 pos = alongX
                ? new Vector3(endCoord, w.FloorY, centerPerp)
                : new Vector3(centerPerp, w.FloorY, endCoord);

            // Facing outward along endSign!
            float yaw = alongX
                ? (endSign > 0 ? 90f : 270f)
                : (endSign > 0 ? 0f : 180f);

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(panelPrefab, parent);
            inst.name = $"WE_{w.Name}_{(endSign > 0 ? "Max" : "Min")}";
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            inst.transform.localScale = new Vector3(span / panelWidth, 1f, 1f);
            placedEndCaps++;
        }

        private static void ProcessWallFace(
            WallBox w,
            bool alongX,
            int normalSign,
            List<WallBox> allWalls,
            List<DoorInfo> doors,
            HashSet<CornerKey> placedCornerKeys,
            GameObject panelPrefab,
            GameObject cornerPrefab,
            float panelWidth,
            float cornerWingLen,
            Transform parent,
            ref int placedPanels,
            ref int placedCorners)
        {
            float uMin = alongX ? w.Bounds.min.x : w.Bounds.min.z;
            float uMax = alongX ? w.Bounds.max.x : w.Bounds.max.z;
            float faceCoord = alongX
                ? (normalSign > 0 ? w.Bounds.max.z : w.Bounds.min.z)
                : (normalSign > 0 ? w.Bounds.max.x : w.Bounds.min.x);

            var spans = new List<Interval> { new Interval(uMin, uMax) };

            // 1. Clamp outer perimeter edges inside mansion interior X[-19..19], Z[-14..14]
            float interiorMin = alongX ? -19.0f : -14.0f;
            float interiorMax = alongX ? 19.0f : 14.0f;
            spans = ClampSpans(spans, interiorMin, interiorMax);

            // 2. Subtract intersecting perpendicular walls on the same floor
            float probeCoord = faceCoord + normalSign * 0.05f;
            foreach (var other in allWalls)
            {
                if (other.Floor != w.Floor || other.Name == w.Name) continue;
                float oPerpMin = alongX ? other.Bounds.min.z : other.Bounds.min.x;
                float oPerpMax = alongX ? other.Bounds.max.z : other.Bounds.max.x;
                if (probeCoord < oPerpMin - 0.01f || probeCoord > oPerpMax + 0.01f) continue;

                float oRunMin = alongX ? other.Bounds.min.x : other.Bounds.min.z;
                float oRunMax = alongX ? other.Bounds.max.x : other.Bounds.max.z;
                spans = SubtractInterval(spans, oRunMin - 0.005f, oRunMax + 0.005f);
            }

            // Note: Moonlight Window sills are aligned onto TargetWainscotHeight (1.18m), so full-height wainscoting
            // runs 100% continuously under every window sill and behind curtains with perfectly aligned molding lines!
            float panelYaw = alongX
                ? (normalSign > 0 ? 0f : 180f)
                : (normalSign > 0 ? 90f : 270f);

            foreach (var span in spans)
            {
                float sMin = span.Min;
                float sMax = span.Max;
                if (sMax - sMin < 0.14f) continue;

                // Start end: either mate with an outside corner OR tuck cleanly into a Rosewood Door Casing!
                if (TryPlaceOutsideCorner(w.Floor, w.FloorY, alongX, normalSign, sMin, endSign: -1, faceCoord,
                    allWalls, doors, placedCornerKeys, cornerPrefab, parent, ref placedCorners))
                {
                    sMin += Mathf.Max(0f, cornerWingLen - 0.004f);
                }
                else if (IsNearDoorOpening(alongX, sMin, faceCoord, w.FloorY, doors))
                {
                    // Tuck 2cm into the 11cm solid Rosewood door casing so zero hollow edge ever shows!
                    sMin += DoorCasingFaceWidth - 0.02f;
                }

                // End end:
                if (TryPlaceOutsideCorner(w.Floor, w.FloorY, alongX, normalSign, sMax, endSign: +1, faceCoord,
                    allWalls, doors, placedCornerKeys, cornerPrefab, parent, ref placedCorners))
                {
                    sMax -= Mathf.Max(0f, cornerWingLen - 0.004f);
                }
                else if (IsNearDoorOpening(alongX, sMax, faceCoord, w.FloorY, doors))
                {
                    sMax -= DoorCasingFaceWidth - 0.02f;
                }

                float length = sMax - sMin;
                if (length < 0.10f) continue;

                int count = Mathf.Max(1, Mathf.RoundToInt(length / panelWidth));
                float tileW = length / count;
                float scaleX = tileW / panelWidth;

                for (int i = 0; i < count; i++)
                {
                    float centerU = sMin + (i + 0.5f) * tileW;
                    Vector3 pos = alongX
                        ? new Vector3(centerU, w.FloorY, faceCoord)
                        : new Vector3(faceCoord, w.FloorY, centerU);

                    GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(panelPrefab, parent);
                    inst.name = $"WP_{w.Name}_{(normalSign > 0 ? "P" : "N")}_{i}";
                    inst.transform.position = pos;
                    inst.transform.rotation = Quaternion.Euler(0f, panelYaw, 0f);
                    inst.transform.localScale = new Vector3(scaleX, 1f, 1f);
                    placedPanels++;
                }
            }
        }

        private static bool TryPlaceOutsideCorner(
            int floor,
            float floorY,
            bool alongX,
            int normalSign,
            float endU,
            int endSign,
            float faceCoord,
            List<WallBox> allWalls,
            List<DoorInfo> doors,
            HashSet<CornerKey> placedCornerKeys,
            GameObject cornerPrefab,
            Transform parent,
            ref int placedCorners)
        {
            float cx = alongX ? endU : faceCoord;
            float cz = alongX ? faceCoord : endU;
            int sx = alongX ? endSign : normalSign;
            int sz = alongX ? normalSign : endSign;

            if (IsNearDoorOpening(alongX, endU, faceCoord, floorY, doors))
                return false;

            const float e = 0.06f;
            bool backSolid = PointInsideAnyWall(cx - sx * e, cz - sz * e, floor, allWalls);
            bool side1Open = !PointInsideAnyWall(cx + sx * e, cz - sz * e, floor, allWalls);
            bool side2Open = !PointInsideAnyWall(cx - sx * e, cz + sz * e, floor, allWalls);
            bool diagOpen  = !PointInsideAnyWall(cx + sx * e, cz + sz * e, floor, allWalls);

            if (!(backSolid && side1Open && side2Open && diagOpen))
                return false;

            var key = new CornerKey(cx, cz, floor, sx, sz);
            if (!placedCornerKeys.Add(key))
                return true;

            float yaw = 0f;
            if (sx > 0 && sz > 0) yaw = 0f;
            else if (sx > 0 && sz < 0) yaw = 90f;
            else if (sx < 0 && sz < 0) yaw = 180f;
            else yaw = 270f;

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(cornerPrefab, parent);
            inst.name = $"WC_F{floor}_{Mathf.RoundToInt(cx * 10)}_{Mathf.RoundToInt(cz * 10)}";
            inst.transform.position = new Vector3(cx, floorY, cz);
            inst.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            placedCorners++;
            return true;
        }

        private static bool PointInsideAnyWall(float x, float z, int floor, List<WallBox> walls)
        {
            foreach (var w in walls)
            {
                if (w.Floor != floor) continue;
                if (x >= w.Bounds.min.x - 0.005f && x <= w.Bounds.max.x + 0.005f &&
                    z >= w.Bounds.min.z - 0.005f && z <= w.Bounds.max.z + 0.005f)
                    return true;
            }
            return false;
        }

        private static bool IsNearDoorOpening(bool alongX, float endU, float faceCoord, float floorY, List<DoorInfo> doors)
        {
            Vector3 p = alongX
                ? new Vector3(endU, floorY + 0.8f, faceCoord)
                : new Vector3(faceCoord, floorY + 0.8f, endU);
            foreach (var d in doors)
            {
                if (d.OpeningBounds.Contains(p)) return true;
            }
            return false;
        }

        private static List<Interval> ClampSpans(List<Interval> spans, float minVal, float maxVal)
        {
            var res = new List<Interval>();
            foreach (var s in spans)
            {
                float a = Mathf.Max(s.Min, minVal);
                float b = Mathf.Min(s.Max, maxVal);
                if (b > a + 0.05f) res.Add(new Interval(a, b));
            }
            return res;
        }

        private static List<Interval> SubtractInterval(List<Interval> spans, float cutMin, float cutMax)
        {
            var res = new List<Interval>();
            foreach (var s in spans)
            {
                if (cutMax <= s.Min || cutMin >= s.Max)
                {
                    res.Add(s);
                }
                else
                {
                    if (cutMin > s.Min + 0.02f) res.Add(new Interval(s.Min, cutMin));
                    if (cutMax < s.Max - 0.02f) res.Add(new Interval(cutMax, s.Max));
                }
            }
            return res;
        }

        private static int ReBakeReflectionProbes()
        {
            string probeDir = "Assets/Art/Mansion/ReflectionProbes";
            if (!Directory.Exists(probeDir)) Directory.CreateDirectory(probeDir);
            var probes = UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None);
            int baked = 0;
            foreach (var p in probes)
            {
                string exr = probeDir + "/" + p.gameObject.name + ".exr";
                if (Lightmapping.BakeReflectionProbe(p, exr))
                    baked++;
            }
            return baked;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath)) return;
            string[] parts = assetPath.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }
    }
}
