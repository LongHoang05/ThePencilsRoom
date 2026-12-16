using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Applies a varnished 2K Rosewood PBR material to ChinaCabinet.fbx, creates a crystal-clear URP Transparent glass material
    /// (initialized via Unity's BaseShaderGUI.SetupMaterialBlendMode so interior shelves are clearly visible through the glass),
    /// scales the cabinet to a grand 2.65m 1950s mansion height, sets up uniform (1,1,1) non-static pivots on ALL 8 hinged doors
    /// (with glass panes parented to the 4 upper doors so glass swings open together with each door!) and ALL 4 sliding drawers
    /// using MansionCabinetPart ([E] interactable), places it cleanly in the Dining Room of Assets/Scenes/MansionMap.unity,
    /// and updates NavMesh + Reflection Probes (never touches SampleScene.unity).
    /// </summary>
    public static class MansionDiningCabinetPlacer
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string FbxPath = "Assets/Art/Mansion/Models/Dining/ChinaCabinet.fbx";
        private const string RosewoodTexDir = "Assets/Art/Mansion/TexturesPBR/RosewoodVeneer02";
        private const string AgedTexDir = "Assets/Art/Mansion/TexturesPBR/AgedCabinet";
        private const string CabinetWoodMatPath = "Assets/Art/Mansion/M_Mansion_CabinetRosewood.mat";
        private const string CabinetGlassMatPath = "Assets/Art/Mansion/M_Mansion_CabinetGlass.mat";
        private const string PrefabDir = "Assets/Prefabs/Mansion";
        private const string CabinetPrefabPath = PrefabDir + "/PF_Dining_ChinaCabinet.prefab";
        private const string InstanceName = "Prop_Dining_ChinaCabinet";

        // Grand 1950s mansion proportion against the 3.90m high ceiling (~2.65m tall, ~2.23m wide, ~0.82m deep)
        private const float TargetHeight = 2.65f;

        [MenuItem("Tools/The Pencil Room/Place China Cabinet in Dining Room (MansionMap)")]
        public static void PlaceChinaCabinetInDiningRoom()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi đặt tủ vào Phòng Ăn để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 1. Create / update varnished Rosewood PBR material (standard single-sided since FBX normals/thickness are fixed in Blender!)
            //    and crystal-clear indoor URP transparent glass material.
            Material woodMat = GetOrCreateCabinetWoodMaterial(CabinetWoodMatPath, doubleSided: false);
            Material glassMat = GetOrCreateAntiqueGlassMaterial();
            if (woodMat == null)
            {
                Debug.LogError("[MansionDiningCabinetPlacer] Failed to create cabinet wood material.");
                return;
            }

            // 2. Remap Material.004 directly on the new ChinaCabinet.fbx
            RemapFbxMaterial(FbxPath, woodMat);

            // 3. Build normalized interactive prefab (8 hinged doors + 4 sliding drawers + split transparent glass)
            EnsureFolder(PrefabDir);
            GameObject prefab = BuildInteractiveCabinetPrefab(woodMat, glassMat, out int doorCount, out int drawerCount);
            if (prefab == null)
            {
                Debug.LogError("[MansionDiningCabinetPlacer] Failed to load/build prefab from " + FbxPath);
                return;
            }

            // 4. Open MansionMap.unity if not active
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 5. Place cleanly against Dining Room East wall (North section, flush against 0.08m Rosewood wainscoting)
            Transform propsF1 = GameObject.Find("Props_F1")?.transform ?? GameObject.Find("MansionMap_Root")?.transform;
            GameObject existing = GameObject.Find(InstanceName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, propsF1);
            inst.name = InstanceName;
            inst.transform.position = new Vector3(-11.205f, 0.0f, 3.10f);
            inst.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // +Z front faces -X into the Dining Room!
            inst.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(inst);

            // 6. Rebuild NavMesh around the cabinet body collider
            var navSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
                navSurface.BuildNavMesh();

            // 7. Re-bake Reflection Probes & save scene
            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionDiningCabinetPlacer] DONE! Placed grand {TargetHeight:F2}m {InstanceName} ({doorCount} hinged doors + {drawerCount} sliding drawers + clear transparent glass) | NavMesh rebuilt | Baked {bakedProbes} probes.");
        }

        private static Material GetOrCreateCabinetWoodMaterial(string matPath, bool doubleSided)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            // Generate aged/weathered 1950s Rosewood textures (desaturated dark patina + grime stains + micro-scratches + patchy worn varnish!)
            EnsureFolder(AgedTexDir);
            string agedDiffPath = AgedTexDir + "/T_CabinetRosewood_Aged_Albedo.png";
            string agedMetPath = AgedTexDir + "/T_CabinetRosewood_Aged_MetSmooth.png";
            GenerateAgedWoodTextures(
                RosewoodTexDir + "/rosewood_veneer_02_diff_2k.jpg",
                RosewoodTexDir + "/rosewood_veneer_02_rough_2k.jpg",
                agedDiffPath,
                agedMetPath);

            Texture2D diff = AssetDatabase.LoadAssetAtPath<Texture2D>(agedDiffPath)
                             ?? AssetDatabase.LoadAssetAtPath<Texture2D>(RosewoodTexDir + "/rosewood_veneer_02_diff_2k.jpg");
            Texture2D nor = AssetDatabase.LoadAssetAtPath<Texture2D>(RosewoodTexDir + "/rosewood_veneer_02_nor_gl_2k.jpg");
            Texture2D ao = AssetDatabase.LoadAssetAtPath<Texture2D>(RosewoodTexDir + "/rosewood_veneer_02_ao_2k.jpg");
            Texture2D met = AssetDatabase.LoadAssetAtPath<Texture2D>(agedMetPath)
                            ?? AssetDatabase.LoadAssetAtPath<Texture2D>(RosewoodTexDir + "/rosewood_veneer_02_metsmooth.png");

            // Weathered antique 1950s dark rosewood patina (muted saturation, deep shadows in crevices, patchy worn satin varnish)
            mat.SetColor("_BaseColor", new Color(0.56f, 0.50f, 0.45f, 1f));
            if (diff != null)
            {
                mat.SetTexture("_BaseMap", diff);
                mat.SetTextureScale("_BaseMap", new Vector2(1.5f, 1.5f));
                mat.SetTextureOffset("_BaseMap", Vector2.zero);
            }

            if (nor != null)
            {
                mat.SetTexture("_BumpMap", nor);
                mat.SetFloat("_BumpScale", 1.35f); // deeper antique wood grain & worn edges under flashlight
                mat.EnableKeyword("_NORMALMAP");
            }

            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", 1.0f);
                mat.EnableKeyword("_OCCLUSIONMAP");
            }

            if (met != null)
            {
                mat.SetTexture("_MetallicGlossMap", met);
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.62f); // aged dull varnish (patchy satin vs matte dust) instead of shiny showroom gloss!
                if (mat.HasProperty("_SmoothnessTextureChannel"))
                    mat.SetFloat("_SmoothnessTextureChannel", 0f);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
            }
            else
            {
                mat.SetFloat("_Metallic", 0.0f);
                mat.SetFloat("_Smoothness", 0.30f);
            }

            if (mat.HasProperty("_Cull"))
                mat.SetFloat("_Cull", doubleSided ? 0f : 2f);

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static Material GetOrCreateAntiqueGlassMaterial()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CabinetGlassMatPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, CabinetGlassMatPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            // Generate subtle dusty antique glass texture (clear center ~6% alpha so shelves show clearly, dusty grime buildup around frame corners!)
            EnsureFolder(AgedTexDir);
            string dustyGlassPath = AgedTexDir + "/T_CabinetGlass_Dusty.png";
            GenerateDustyGlassTexture(dustyGlassPath, 512);
            Texture2D dustyTex = AssetDatabase.LoadAssetAtPath<Texture2D>(dustyGlassPath);

            mat.SetFloat("_Surface", 1f); // 1 = Transparent
            mat.SetFloat("_Blend", 0f);   // 0 = Alpha
            if (mat.HasProperty("_BlendModePreserveSpecular"))
                mat.SetFloat("_BlendModePreserveSpecular", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_Cull", 2f);

            mat.SetTexture("_BaseMap", dustyTex);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", 0.78f); // slightly dulled antique glass
            if (mat.HasProperty("_SpecularHighlights")) mat.SetFloat("_SpecularHighlights", 1f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");

            BaseShaderGUI.SetupMaterialBlendMode(mat);
            mat.SetShaderPassEnabled("ShadowCaster", false);

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        /// <summary>
        /// Derives an aged 1950s weathered Rosewood Albedo + patchy worn-varnish MetallicSmoothness map
        /// directly from the existing 2K Rosewood PBR source (non-destructive: leaves originals untouched!).
        /// </summary>
        private static void GenerateAgedWoodTextures(string srcDiffAsset, string srcRoughAsset, string outDiffAsset, string outMetAsset)
        {
            string fullSrcDiff = Path.GetFullPath(srcDiffAsset);
            string fullSrcRough = Path.GetFullPath(srcRoughAsset);
            if (!File.Exists(fullSrcDiff)) return;

            const int size = 1024;
            Texture2D srcDiff = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            srcDiff.LoadImage(File.ReadAllBytes(fullSrcDiff));
            Color32[] diffPx = srcDiff.GetPixels32();
            int dw = srcDiff.width, dh = srcDiff.height;

            Texture2D srcRough = null;
            Color32[] roughPx = null;
            int rw = 1, rh = 1;
            if (File.Exists(fullSrcRough))
            {
                srcRough = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                srcRough.LoadImage(File.ReadAllBytes(fullSrcRough));
                roughPx = srcRough.GetPixels32();
                rw = srcRough.width; rh = srcRough.height;
            }

            Color32[] outDiff = new Color32[size * size];
            Color32[] outMet = new Color32[size * size];

            // Pre-generate deterministic subtle scratch lines for worn antique wood
            var rng = new System.Random(1954);
            int scratchCount = 42;
            float[] sx0 = new float[scratchCount], sy0 = new float[scratchCount], sx1 = new float[scratchCount], sy1 = new float[scratchCount];
            for (int k = 0; k < scratchCount; k++)
            {
                sx0[k] = (float)rng.NextDouble();
                sy0[k] = (float)rng.NextDouble();
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float len = 0.03f + (float)rng.NextDouble() * 0.11f;
                sx1[k] = sx0[k] + Mathf.Cos(ang) * len;
                sy1[k] = sy0[k] + Mathf.Sin(ang) * len;
            }

            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                int sy = (int)((long)y * dh / size);
                int rsy = (int)((long)y * rh / size);
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    int sx = (int)((long)x * dw / size);
                    int rsx = (int)((long)x * rw / size);

                    Color32 c = diffPx[sy * dw + sx];
                    float r = c.r / 255f, g = c.g / 255f, b = c.b / 255f;

                    // 1. Subtle antique desaturation (aged 70 years — less bright orange, more muted walnut/mahogany patina)
                    float lum = r * 0.299f + g * 0.587f + b * 0.114f;
                    r = Mathf.Lerp(r, lum * 0.96f, 0.34f);
                    g = Mathf.Lerp(g, lum * 0.90f, 0.34f);
                    b = Mathf.Lerp(b, lum * 0.84f, 0.34f);

                    // 2. Layered seamless-feel FBM grime & water-stain patches + dusty pale-grey patches
                    float n1 = Mathf.PerlinNoise(u * 5.0f + 1.3f, v * 5.0f + 4.7f);
                    float n2 = Mathf.PerlinNoise(u * 14.0f + 8.1f, v * 14.0f + 2.4f);
                    float n3 = Mathf.PerlinNoise(u * 34.0f + 3.9f, v * 34.0f + 9.2f);
                    float grime = n1 * 0.55f + n2 * 0.30f + n3 * 0.15f;

                    // Dark damp/oil patina where grime is low (< 0.42)
                    if (grime < 0.44f)
                    {
                        float darken = Mathf.InverseLerp(0.44f, 0.15f, grime) * 0.42f;
                        r *= (1f - darken);
                        g *= (1f - darken * 1.04f);
                        b *= (1f - darken * 1.08f);
                    }
                    // Subtle pale grey-ochre dust veil where grime is high (> 0.62)
                    float dustAmt = Mathf.InverseLerp(0.60f, 0.92f, grime) * 0.24f;
                    r = Mathf.Lerp(r, 0.36f, dustAmt);
                    g = Mathf.Lerp(g, 0.34f, dustAmt);
                    b = Mathf.Lerp(b, 0.30f, dustAmt);

                    // 3. Subtle pale wood micro-scratches exposing raw lighter wood underneath old varnish
                    float scratchMask = 0f;
                    for (int k = 0; k < scratchCount; k++)
                    {
                        float dist = DistToSegment(u, v, sx0[k], sy0[k], sx1[k], sy1[k]);
                        if (dist < 0.0014f)
                        {
                            scratchMask = Mathf.Max(scratchMask, (1f - dist / 0.0014f) * 0.45f);
                        }
                    }
                    if (scratchMask > 0f)
                    {
                        r = Mathf.Lerp(r, 0.56f, scratchMask);
                        g = Mathf.Lerp(g, 0.44f, scratchMask);
                        b = Mathf.Lerp(b, 0.33f, scratchMask);
                    }

                    outDiff[y * size + x] = new Color32(
                        (byte)Mathf.Clamp(Mathf.RoundToInt(r * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(g * 255f), 0, 255),
                        (byte)Mathf.Clamp(Mathf.RoundToInt(b * 255f), 0, 255),
                        255);

                    // 4. Patchy worn-varnish Smoothness: dusty & scratched areas become rough/matte, rubbed spots retain antique satin sheen!
                    float baseSmooth = roughPx != null ? (1f - roughPx[rsy * rw + rsx].r / 255f) : 0.45f;
                    float wornSmooth = baseSmooth * Mathf.Lerp(0.35f, 1.05f, 1f - dustAmt * 2.4f) * (1f - scratchMask * 0.8f);
                    wornSmooth = Mathf.Clamp01(wornSmooth * (0.65f + 0.35f * n2));
                    outMet[y * size + x] = new Color32(0, 0, 0, (byte)Mathf.RoundToInt(wornSmooth * 255f));
                }
            }

            Texture2D dstDiff = new Texture2D(size, size, TextureFormat.RGBA32, false);
            dstDiff.SetPixels32(outDiff);
            dstDiff.Apply();
            File.WriteAllBytes(Path.GetFullPath(outDiffAsset), dstDiff.EncodeToPNG());

            Texture2D dstMet = new Texture2D(size, size, TextureFormat.RGBA32, false, true);
            dstMet.SetPixels32(outMet);
            dstMet.Apply();
            File.WriteAllBytes(Path.GetFullPath(outMetAsset), dstMet.EncodeToPNG());

            UnityEngine.Object.DestroyImmediate(srcDiff);
            if (srcRough != null) UnityEngine.Object.DestroyImmediate(srcRough);
            UnityEngine.Object.DestroyImmediate(dstDiff);
            UnityEngine.Object.DestroyImmediate(dstMet);

            AssetDatabase.ImportAsset(outDiffAsset, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(outMetAsset, ImportAssetOptions.ForceUpdate);

            ConfigureTex(outDiffAsset, srgb: true, hasAlpha: false, wrap: TextureWrapMode.Repeat);
            ConfigureTex(outMetAsset, srgb: false, hasAlpha: true, wrap: TextureWrapMode.Repeat);
        }

        private static void GenerateDustyGlassTexture(string outAssetPath, int size)
        {
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                float edgeV = Mathf.Max(0f, 1f - Mathf.Min(v, 1f - v) * 6.5f); // dust accumulates along top/bottom wooden rails
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float edgeU = Mathf.Max(0f, 1f - Mathf.Min(u, 1f - u) * 6.5f); // dust along left/right stiles
                    float edgeDust = Mathf.Clamp01(Mathf.Max(edgeU, edgeV) + edgeU * edgeV * 0.6f);

                    float n1 = Mathf.PerlinNoise(u * 6.5f + 2.1f, v * 9.5f + 5.3f);
                    float n2 = Mathf.PerlinNoise(u * 22.0f + 7.4f, v * 28.0f + 1.9f);
                    float smudge = Mathf.InverseLerp(0.48f, 0.88f, n1 * 0.65f + n2 * 0.35f);

                    // Crystal-clear center (6% alpha so shelves & props are clearly visible!), smoky dusty edge corners (~24% alpha)
                    float alpha = Mathf.Clamp01(0.055f + smudge * 0.085f + edgeDust * (0.14f + n1 * 0.10f));
                    // Warm vintage dusty grey-green tint
                    float r = Mathf.Lerp(0.74f, 0.56f, edgeDust);
                    float g = Mathf.Lerp(0.80f, 0.58f, edgeDust);
                    float b = Mathf.Lerp(0.78f, 0.52f, edgeDust);

                    px[y * size + x] = new Color32(
                        (byte)Mathf.RoundToInt(r * 255f),
                        (byte)Mathf.RoundToInt(g * 255f),
                        (byte)Mathf.RoundToInt(b * 255f),
                        (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(outAssetPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(outAssetPath, ImportAssetOptions.ForceUpdate);
            ConfigureTex(outAssetPath, srgb: true, hasAlpha: true, wrap: TextureWrapMode.Clamp);
        }

        private static void ConfigureTex(string assetPath, bool srgb, bool hasAlpha, TextureWrapMode wrap)
        {
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = srgb;
            ti.alphaSource = hasAlpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = srgb && hasAlpha;
            ti.wrapMode = wrap;
            ti.anisoLevel = 8;
            ti.maxTextureSize = 1024;
            ti.SaveAndReimport();
        }

        private static float DistToSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float abx = bx - ax, aby = by - ay;
            float lenSq = abx * abx + aby * aby;
            float t = lenSq > 1e-8f ? Mathf.Clamp01(((px - ax) * abx + (py - ay) * aby) / lenSq) : 0f;
            float dx = px - (ax + abx * t);
            float dy = py - (ay + aby * t);
            return Mathf.Sqrt(dx * dx + dy * dy);
        }

        private static void RemapFbxMaterial(string fbxPath, Material woodMat)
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
            bool remapped = false;
            foreach (var sub in subAssets)
            {
                if (sub is Material subMat)
                {
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), subMat.name), woodMat);
                    remapped = true;
                }
            }
            if (!remapped)
                mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Material.004"), woodMat);

            mi.SaveAndReimport();
        }

        private static GameObject BuildInteractiveCabinetPrefab(
            Material woodMat,
            Material glassMat,
            out int doorCount,
            out int drawerCount)
        {
            doorCount = 0;
            drawerCount = 0;

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(FbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_ChinaCabinet");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            // Unpack FBX instance so we can cleanly reparent the 12 moving doors/drawers into uniform (1,1,1) pivots (zero shear!)
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            foreach (var col in model.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = woodMat;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            // 1. Auto-detect exact front direction from body center -> doors/drawers so FRONT always faces +Z!
            Bounds fullRaw = MeasureBounds(root);
            Vector3 frontSum = Vector3.zero;
            int frontCnt = 0;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("cua01") || t.name.StartsWith("cua02") || t.name.StartsWith("Ngankeo"))
                {
                    Bounds db = MeasureBounds(t.gameObject);
                    if (db.size.sqrMagnitude > 1e-5f)
                    {
                        frontSum += db.center;
                        frontCnt++;
                    }
                }
            }
            if (frontCnt > 0)
            {
                Vector3 dir = (frontSum / frontCnt) - fullRaw.center;
                dir.y = 0f;
                if (dir.sqrMagnitude > 1e-5f)
                {
                    float yaw = Mathf.Round(Vector3.SignedAngle(dir.normalized, Vector3.forward, Vector3.up) / 90f) * 90f;
                    holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
                }
            }

            // 2. Uniform scale to grand TargetHeight (2.65m tall)
            Bounds oriented = MeasureBounds(root);
            float scale = TargetHeight / Mathf.Max(0.01f, oriented.size.y);
            holder.localScale = Vector3.one * scale;

            // 3. Pivot at BOTTOM-CENTER-BACK (Y=0 at floor, X=0 centered, Z=0 at cabinet back!)
            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.min.z);

            // Collect moving door & drawer transforms before reparenting
            var doorTransforms = new List<Transform>();
            var drawerTransforms = new List<Transform>();
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("cua01") || t.name.StartsWith("cua02") || t.name.StartsWith("cuatu01"))
                    doorTransforms.Add(t);
                else if (t.name.StartsWith("Ngankeo"))
                    drawerTransforms.Add(t);
            }

            Transform interactiveGroup = new GameObject("InteractiveParts").transform;
            interactiveGroup.SetParent(root.transform, false);

            // 4. Convert all 8 doors into uniform (1,1,1) non-static hinged pivots (so Blender non-uniform parent scale NEVER shears them!)
            foreach (var doorTr in doorTransforms)
            {
                Bounds db = MeasureBounds(doorTr.gameObject);
                if (db.size.sqrMagnitude < 1e-5f) continue;

                bool isGlassDoor = doorTr.name.StartsWith("cua01") || doorTr.name.StartsWith("cua02");

                // Door pivot in FBX is already on the hinge edge! Verify whether door leaf extends right (+X) or left (-X) of hinge:
                Vector3 hingeWorldPos = doorTr.position;
                bool hingeOnLeft = db.center.x >= hingeWorldPos.x;
                // In Unity left-handed Y-up:
                //   hinge on LEFT (leaf extends +X): rotating -95 deg around +Y swings leaf OUTWARD toward +Z!
                //   hinge on RIGHT (leaf extends -X): rotating +95 deg around +Y swings leaf OUTWARD toward +Z!
                float swingAngle = hingeOnLeft ? -98f : 98f;

                GameObject pivotGo = new GameObject("DoorPivot_" + doorTr.name);
                pivotGo.transform.SetParent(interactiveGroup, false);
                pivotGo.transform.position = hingeWorldPos;
                pivotGo.transform.rotation = Quaternion.identity;
                pivotGo.transform.localScale = Vector3.one; // uniform scale = zero shear when swinging!

                // Reparent door mesh under uniform pivot preserving exact world geometry
                doorTr.SetParent(pivotGo.transform, worldPositionStays: true);

                // For the 4 upper display doors (cua01* / cua02*): the FBX door mesh ALREADY contains both front & back quads
                // filling the center window opening (under the single wood material). Split those exact center-pane triangles
                // into Submesh 1 and assign our crystal-clear M_Mansion_CabinetGlass.mat so there is ZERO wooden wall behind the glass!
                // For the 4 lower wooden doors (cuatu01*): keep original clean beveled wood mesh untouched (with _Cull = 2)!
                if (isGlassDoor && glassMat != null)
                {
                    SplitUpperDoorGlassSubmesh(doorTr.gameObject, db, woodMat, glassMat);
                }

                // Fitted BoxCollider on pivotGo (in uniform local space!) so [E] crosshair easily targets each individual door
                var dBox = pivotGo.AddComponent<BoxCollider>();
                dBox.center = pivotGo.transform.InverseTransformPoint(db.center);
                dBox.size = new Vector3(db.size.x, db.size.y, Mathf.Max(0.05f, db.size.z));

                var part = pivotGo.AddComponent<MansionCabinetPart>();
                part.PartLabel = isGlassDoor ? "Cánh Tủ Kính" : "Cánh Tủ Gỗ";
                part.Kind = MansionCabinetPartKind.HingedDoor;
                part.MovingPivot = pivotGo.transform;
                part.SwingAngleDeg = swingAngle;
                part.MoveSpeed = 7.5f;
                // Subtle 1950s horror storytelling: leave 1 upper display door eerily cracked ~12 deg ajar!
                if (doorTr.name == "cua01")
                    part.InitialOpenFraction = 0.13f;

                doorCount++;
            }

            // 5. Convert all 4 drawers into uniform (1,1,1) non-static sliding pivots (slide 0.42m outward along +Z!)
            foreach (var drawerTr in drawerTransforms)
            {
                Bounds db = MeasureBounds(drawerTr.gameObject);
                if (db.size.sqrMagnitude < 1e-5f) continue;

                GameObject pivotGo = new GameObject("DrawerPivot_" + drawerTr.name);
                pivotGo.transform.SetParent(interactiveGroup, false);
                pivotGo.transform.position = db.center;
                pivotGo.transform.rotation = Quaternion.identity;
                pivotGo.transform.localScale = Vector3.one;

                drawerTr.SetParent(pivotGo.transform, worldPositionStays: true);

                var dBox = pivotGo.AddComponent<BoxCollider>();
                dBox.center = Vector3.zero;
                dBox.size = new Vector3(db.size.x, db.size.y, Mathf.Max(0.10f, db.size.z));

                var part = pivotGo.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Ngăn Kéo Tủ";
                part.Kind = MansionCabinetPartKind.SlidingDrawer;
                part.MovingPivot = pivotGo.transform;
                part.SlideDistance = Mathf.Clamp(db.size.z * 0.68f, 0.28f, 0.48f);
                part.MoveSpeed = 8.5f;
                // Subtle horror detail: leave 1 drawer slightly pulled out ~6cm like someone rummaged in a hurry!
                if (drawerTr.name == "Ngankeo01.001")
                    part.InitialOpenFraction = 0.16f;

                drawerCount++;
            }

            // 6. Stationary cabinet body: mark ONLY stationary body Static (keep interactive doors/drawers NON-STATIC so they animate!)
            //    (No artificial CabinetBackPanel cube needed now that the FBX body has solid recalculated walls from Blender!)
            Bounds bodyBounds = MeasureBounds(holder.gameObject);
            MarkStaticVisual(holder.gameObject);

            // Add a back-half structural BoxCollider so Player & Doctor AI cannot walk through the cabinet,
            // while leaving BOTH the protruding center doors/drawers AND stepped-back side doors/drawers 100% open to [E] raycasts!
            GameObject bodyColGo = new GameObject("CabinetBodyCollider");
            bodyColGo.transform.SetParent(root.transform, false);
            bodyColGo.transform.localPosition = Vector3.zero;
            bodyColGo.transform.localRotation = Quaternion.identity;
            bodyColGo.transform.localScale = Vector3.one;
            var bodyBox = bodyColGo.AddComponent<BoxCollider>();
            float colDepth = Mathf.Max(0.22f, bodyBounds.size.z * 0.45f);
            bodyBox.center = new Vector3(bodyBounds.center.x, bodyBounds.center.y, bodyBounds.min.z + colDepth * 0.5f);
            bodyBox.size = new Vector3(bodyBounds.size.x, bodyBounds.size.y, colDepth);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CabinetPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// Splits the built-in center glass-pane quads (both front & back faces inside cua01*/cua02*) into Submesh 1
        /// so the wooden door frame stays Submesh 0 (M_Mansion_CabinetRosewood) and the center window becomes genuine
        /// crystal-clear transparent glass (M_Mansion_CabinetGlass) with zero opaque wood left behind it!
        /// Saves the split mesh permanently as an asset so PF_Dining_ChinaCabinet keeps it across sessions.
        /// </summary>
        private static void SplitUpperDoorGlassSubmesh(GameObject doorGo, Bounds doorWorldBounds, Material woodMat, Material glassMat)
        {
            var mf = doorGo.GetComponentInChildren<MeshFilter>(true);
            var mr = doorGo.GetComponentInChildren<MeshRenderer>(true);
            if (mf == null || mr == null || mf.sharedMesh == null) return;

            Mesh src = mf.sharedMesh;
            Transform t = mf.transform;
            Vector3[] verts = src.vertices;
            int[] allTris = src.triangles;

            float doorFrontalArea = Mathf.Max(0.01f, doorWorldBounds.size.x * doorWorldBounds.size.y);
            var woodTris = new List<int>(allTris.Length);
            var glassTris = new List<int>(16);

            for (int i = 0; i + 2 < allTris.Length; i += 3)
            {
                int i0 = allTris[i], i1 = allTris[i + 1], i2 = allTris[i + 2];
                Vector3 a = t.TransformPoint(verts[i0]);
                Vector3 b = t.TransformPoint(verts[i1]);
                Vector3 c = t.TransformPoint(verts[i2]);

                Vector3 cross = Vector3.Cross(b - a, c - a);
                float triArea = cross.magnitude * 0.5f;
                Vector3 norm = cross.sqrMagnitude > 1e-10f ? cross.normalized : Vector3.zero;
                Vector3 centroid = (a + b + c) / 3f;

                bool flatFrontOrBack = Mathf.Abs(norm.z) > 0.90f;
                bool bigPaneTri = triArea > doorFrontalArea * 0.16f;
                bool insideCenter =
                    Mathf.Abs(centroid.x - doorWorldBounds.center.x) < doorWorldBounds.size.x * 0.36f &&
                    Mathf.Abs(centroid.y - doorWorldBounds.center.y) < doorWorldBounds.size.y * 0.36f;

                if (flatFrontOrBack && bigPaneTri && insideCenter)
                {
                    glassTris.Add(i0);
                    glassTris.Add(i1);
                    glassTris.Add(i2);
                }
                else
                {
                    woodTris.Add(i0);
                    woodTris.Add(i1);
                    woodTris.Add(i2);
                }
            }

            if (glassTris.Count == 0)
            {
                Debug.LogWarning($"[MansionDiningCabinetPlacer] No center glass triangles found in {doorGo.name}; keeping original mesh.");
                return;
            }

            Mesh splitMesh = UnityEngine.Object.Instantiate(src);
            string safeName = doorGo.name.Replace('.', '_').Replace(' ', '_');
            splitMesh.name = "Mesh_GlassDoor_" + safeName;
            splitMesh.subMeshCount = 2;
            splitMesh.SetTriangles(woodTris, 0);
            splitMesh.SetTriangles(glassTris, 1);

            string meshAssetPath = $"Assets/Art/Mansion/Models/Dining/Mesh_GlassDoor_{safeName}.asset";
            var existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshAssetPath);
            if (existingMesh != null)
            {
                EditorUtility.CopySerialized(splitMesh, existingMesh);
                UnityEngine.Object.DestroyImmediate(splitMesh);
                splitMesh = existingMesh;
                EditorUtility.SetDirty(splitMesh);
            }
            else
            {
                AssetDatabase.CreateAsset(splitMesh, meshAssetPath);
            }

            mf.sharedMesh = splitMesh;
            mr.sharedMaterials = new[] { woodMat, glassMat };
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off; // keep indoor glass 100% free of daytime skybox glare!
        }

        private static Bounds MeasureBounds(GameObject root)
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

        private static int ReBakeReflectionProbes()
        {
            string probeDir = "Assets/Art/Mansion/ReflectionProbes";
            if (!Directory.Exists(probeDir)) Directory.CreateDirectory(probeDir);
            var probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None);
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
