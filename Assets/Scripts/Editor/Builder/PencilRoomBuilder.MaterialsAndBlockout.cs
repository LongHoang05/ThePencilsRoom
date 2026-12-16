using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ThePencilRoom;
using ThePencilRoom.UI;

namespace ThePencilRoom.Editor
{
    public static partial class PencilRoomBuilder
    {
        private static void ConfigurePbrTextureImporters()
        {
            string[] readablePaths =
            {
                "Assets/Art/Textures/T_CedarWood_Base.png",
                "Assets/Resources/Art/T_CedarWood_Base.png"
            };
            foreach (var p in readablePaths)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null && !ti.isReadable)
                {
                    ti.isReadable = true;
                    ti.SaveAndReimport();
                }
            }

            string[] normalPaths =
            {
                "Assets/Art/Textures/T_ConcreteWall_Normal.png",
                "Assets/Art/Textures/T_ConcreteFloor_Normal.png",
                "Assets/Art/Textures/T_CedarWood_Normal.png",
                "Assets/Resources/Art/T_CedarWood_Normal.png",
                "Assets/Art/Textures/T_BenchWood_Normal.png",
                "Assets/Art/Textures/T_BrushedSteel_Normal.png",
                "Assets/Art/Textures/T_RustyIron_Normal.png",
                "Assets/Art/Textures/T_KilnBrick_Normal.png",
                "Assets/Art/Textures/T_ViseArm_Normal.png",
                "Assets/Art/Textures/T_Glove_Normal.png"
            };
            foreach (var p in normalPaths)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null && ti.textureType != TextureImporterType.NormalMap)
                {
                    ti.textureType = TextureImporterType.NormalMap;
                    ti.SaveAndReimport();
                }
            }

            string[] maskPaths =
            {
                "Assets/Art/Textures/T_ConcreteWall_Mask.png",
                "Assets/Art/Textures/T_ConcreteFloor_Mask.png",
                "Assets/Art/Textures/T_CedarWood_Mask.png",
                "Assets/Resources/Art/T_CedarWood_Mask.png",
                "Assets/Art/Textures/T_BenchWood_Mask.png",
                "Assets/Art/Textures/T_BrushedSteel_Mask.png",
                "Assets/Art/Textures/T_RustyIron_Mask.png",
                "Assets/Art/Textures/T_KilnBrick_Mask.png"
            };
            foreach (var p in maskPaths)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null && ti.sRGBTexture)
                {
                    ti.sRGBTexture = false;
                    ti.SaveAndReimport();
                }
            }

            string[] decalPaths =
            {
                "Assets/Art/Textures/T_Decal_GraphiteGrime.png",
                "Assets/Art/Textures/T_Decal_OilRust.png"
            };
            foreach (var p in decalPaths)
            {
                var ti = AssetImporter.GetAtPath(p) as TextureImporter;
                if (ti != null && (!ti.alphaIsTransparency || ti.wrapMode != TextureWrapMode.Clamp))
                {
                    ti.alphaIsTransparency = true;
                    ti.wrapMode = TextureWrapMode.Clamp;
                    ti.SaveAndReimport();
                }
            }

            EnsureFbxEmbeddedTextures("Assets/Art/Models/SM_Station3_GluePress.fbx", "Assets/Art/Textures/Station3_GluePress");
        }

        private static void EnsureFbxEmbeddedTextures(string fbxPath, string texFolder)
        {
            var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null)
            {
                AssetDatabase.ImportAsset(fbxPath, ImportAssetOptions.ForceSynchronousImport);
                mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            }
            if (mi == null) return;
            if (!AssetDatabase.IsValidFolder(texFolder))
            {
                string parent = System.IO.Path.GetDirectoryName(texFolder).Replace('\\', '/');
                string leaf = System.IO.Path.GetFileName(texFolder);
                AssetDatabase.CreateFolder(parent, leaf);
            }
            string[] existing = AssetDatabase.FindAssets("t:Texture2D", new[] { texFolder });
            if (existing == null || existing.Length == 0)
            {
                mi.ExtractTextures(texFolder);
                mi.SaveAndReimport();
            }
        }

        private static void ApplyStation3FbxMaterial(GameObject holder)
        {
            if (holder == null) return;
            const string texFolder = "Assets/Art/Textures/Station3_GluePress";
            const string matPath = "Assets/Art/Materials/M_Station3_GluePress.mat";
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { texFolder });
            Texture2D tex = (guids != null && guids.Length > 0)
                ? AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GUIDToAssetPath(guids[0]))
                : null;
            if (tex == null) return;

            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.name = "M_Station3_GluePress";
                AssetDatabase.CreateAsset(mat, matPath);
            }
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
            if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", tex);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", Color.white);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.32f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.36f);
            EditorUtility.SetDirty(mat);

            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
                r.sharedMaterial = mat;
        }

        private static void ApplyAgedGlueGlassMaterial(GameObject holder)
        {
            if (holder == null) return;
            const string matPath = "Assets/Art/Materials/M_GlueBottle_GlassAged.mat";
            Color cloudyTint = new Color(0.84f, 0.79f, 0.68f, 0.72f);
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) continue;
                    if (src.name.Contains("GlueBottle_Glass") || src.name.Contains("Glass"))
                    {
                        var aged = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                        if (aged == null)
                        {
                            aged = new Material(src);
                            aged.name = "M_GlueBottle_GlassAged";
                            AssetDatabase.CreateAsset(aged, matPath);
                        }
                        if (aged.HasProperty("baseColorFactor")) aged.SetColor("baseColorFactor", cloudyTint);
                        if (aged.HasProperty("roughnessFactor")) aged.SetFloat("roughnessFactor", 0.78f);
                        if (aged.HasProperty("_BaseColor")) aged.SetColor("_BaseColor", cloudyTint);
                        if (aged.HasProperty("_Color")) aged.SetColor("_Color", cloudyTint);
                        if (aged.HasProperty("_Smoothness")) aged.SetFloat("_Smoothness", 0.24f);
                        EditorUtility.SetDirty(aged);
                        mats[i] = aged;
                        changed = true;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        private static void EnsureUrpRealisticSettings()
        {
            var rpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (rpAsset != null)
            {
                var soRp = new SerializedObject(rpAsset);
                var addLim = soRp.FindProperty("m_AdditionalLightsPerObjectLimit");
                if (addLim != null) addLim.intValue = 8;
                var shDist = soRp.FindProperty("m_ShadowDistance");
                if (shDist != null) shDist.floatValue = 36f;
                var probeSys = soRp.FindProperty("m_LightProbeSystem");
                if (probeSys != null) probeSys.intValue = 1; // Enable Adaptive Probe Volumes (APV)
                soRp.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(rpAsset);
            }

            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (rendererData != null)
            {
                bool hasDecal = false;
                foreach (var f in rendererData.rendererFeatures)
                {
                    if (f == null) continue;
                    if (f is DecalRendererFeature) hasDecal = true;
                    if (f.GetType().Name.Contains("AmbientOcclusion"))
                    {
                        var soAo = new SerializedObject(f);
                        var sets = soAo.FindProperty("m_Settings");
                        if (sets != null)
                        {
                            var inten = sets.FindPropertyRelative("Intensity");
                            var dirStr = sets.FindPropertyRelative("DirectLightingStrength");
                            var rad = sets.FindPropertyRelative("Radius");
                            if (inten != null) inten.floatValue = 0.78f;
                            if (dirStr != null) dirStr.floatValue = 0.40f;
                            if (rad != null) rad.floatValue = 0.34f;
                            soAo.ApplyModifiedPropertiesWithoutUndo();
                            EditorUtility.SetDirty(f);
                        }
                    }
                }
                if (!hasDecal)
                {
                    var decalFeat = ScriptableObject.CreateInstance<DecalRendererFeature>();
                    decalFeat.name = "DecalRendererFeature";
                    AssetDatabase.AddObjectToAsset(decalFeat, rendererData);
                    rendererData.rendererFeatures.Add(decalFeat);
                    EditorUtility.SetDirty(rendererData);
                }
                AssetDatabase.SaveAssets();
            }
        }

        private static void SpawnGrimeDecals(Transform room)
        {
            var texGraph = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_Decal_GraphiteGrime.png");
            var texOil = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_Decal_OilRust.png");
            Shader decShader = Shader.Find("Shader Graphs/Decal") ?? Shader.Find("Universal Render Pipeline/Decal");
            if (decShader == null || (texGraph == null && texOil == null)) return;

            if (!AssetDatabase.IsValidFolder("Assets/Art/Materials"))
                AssetDatabase.CreateFolder("Assets/Art", "Materials");

            Material LoadOrCreateDecalMat(string matAssetPath, Texture2D tex)
            {
                var mat = AssetDatabase.LoadAssetAtPath<Material>(matAssetPath);
                if (mat == null)
                {
                    mat = new Material(decShader);
                    AssetDatabase.CreateAsset(mat, matAssetPath);
                }
                else if (mat.shader != decShader)
                {
                    mat.shader = decShader;
                }
                if (tex != null)
                {
                    if (mat.HasProperty("Base_Map")) mat.SetTexture("Base_Map", tex);
                    if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
                }
                EditorUtility.SetDirty(mat);
                return mat;
            }

            var matGraph = LoadOrCreateDecalMat("Assets/Art/Materials/M_Decal_GraphiteGrime.mat", texGraph);
            var matOil = LoadOrCreateDecalMat("Assets/Art/Materials/M_Decal_OilRust.mat", texOil);
            AssetDatabase.SaveAssets();

            void AddDecal(string dname, Vector3 pos, Vector3 euler, Vector3 size, Material mat, float opacity = 0.85f)
            {
                var go = new GameObject(dname);
                go.transform.SetParent(room, false);
                go.transform.position = pos;
                go.transform.rotation = Quaternion.Euler(euler);
                var dp = go.AddComponent<DecalProjector>();
                dp.material = mat;
                dp.size = size;
                dp.fadeFactor = opacity;
            }

            // Graphite dust smears around Station 1/2, Floor under Kiln, Machine Bay oil, Scrap & Inspect desk
            AddDecal("Decal_BenchMixerGrime", new Vector3(-1.45f, 1.06f, -2.02f), new Vector3(90f, 12f, 0f), new Vector3(1.15f, 0.72f, 0.35f), matGraph, 0.88f);
            AddDecal("Decal_BenchViseGrime", new Vector3(-2.88f, 1.06f, -2.02f), new Vector3(90f, -8f, 0f), new Vector3(0.95f, 0.65f, 0.35f), matOil, 0.72f);
            AddDecal("Decal_InspectGrime", new Vector3(5.15f, 1.06f, -3.42f), new Vector3(90f, 22f, 0f), new Vector3(0.88f, 0.58f, 0.35f), matGraph, 0.82f);
            AddDecal("Decal_KilnFloorScorch", new Vector3(-4.55f, 0.14f, -1.95f), new Vector3(90f, 28f, 0f), new Vector3(1.55f, 1.35f, 0.35f), matGraph, 0.90f);
            AddDecal("Decal_MachineOil", new Vector3(4.35f, 0.14f, 2.35f), new Vector3(90f, -18f, 0f), new Vector3(2.3f, 1.9f, 0.35f), matOil, 0.88f);
            AddDecal("Decal_WallWaterStainW", new Vector3(-7.88f, 0.85f, -1.5f), new Vector3(0f, -90f, 0f), new Vector3(3.4f, 1.7f, 0.35f), matOil, 0.68f);
            AddDecal("Decal_WallWaterStainN", new Vector3(-0.8f, 0.85f, 4.90f), new Vector3(0f, 0f, 0f), new Vector3(3.6f, 1.7f, 0.35f), matOil, 0.65f);
        }

        private static void EnhanceGlbPbrMaterials(
            GameObject room,
            Texture2D cedarNrm, Texture2D cedarMask,
            Texture2D steelNrm, Texture2D steelMask,
            Texture2D concreteNrm, Texture2D concreteMask)
        {
            if (room == null) return;
            foreach (var r in room.GetComponentsInChildren<Renderer>(true))
            {
                if (r == null) continue;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null || !m.HasProperty("_BumpMap")) continue;
                    string texName = m.HasProperty("_BaseMap") && m.GetTexture("_BaseMap") != null ? m.GetTexture("_BaseMap").name : "";
                    string matName = m.name ?? "";
                    if ((texName.Contains("Cedar") || matName.Contains("Oak") || matName.Contains("Wood") || matName.Contains("Walnut")) && cedarNrm != null)
                    {
                        m.SetTexture("_BumpMap", cedarNrm);
                        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.85f);
                        m.EnableKeyword("_NORMALMAP");
                        if (cedarMask != null && m.HasProperty("_MetallicGlossMap"))
                        {
                            m.SetTexture("_MetallicGlossMap", cedarMask);
                            m.EnableKeyword("_METALLICSPECGLOSSMAP");
                        }
                        if (cedarMask != null && m.HasProperty("_OcclusionMap"))
                        {
                            m.SetTexture("_OcclusionMap", cedarMask);
                            if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.85f);
                        }
                    }
                    else if ((texName.Contains("BrushedSteel") || texName.Contains("RustyIron") || matName.Contains("Steel") || matName.Contains("Iron") || matName.Contains("Cast") || matName.Contains("Arm")) && !matName.Contains("Knife") && !matName.Contains("Blade") && !matName.Contains("Vise") && !matName.Contains("Piston") && steelNrm != null)
                    {
                        m.SetTexture("_BumpMap", steelNrm);
                        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.75f);
                        m.EnableKeyword("_NORMALMAP");
                        if (steelMask != null && m.HasProperty("_MetallicGlossMap"))
                        {
                            m.SetTexture("_MetallicGlossMap", steelMask);
                            m.EnableKeyword("_METALLICSPECGLOSSMAP");
                        }
                    }
                    else if ((texName.Contains("Concrete") || matName.Contains("Concrete") || matName.Contains("Brick")) && concreteNrm != null)
                    {
                        m.SetTexture("_BumpMap", concreteNrm);
                        if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0.95f);
                        m.EnableKeyword("_NORMALMAP");
                    }
                }
            }
        }

        private static void MarkArchitecturalStaticGI(GameObject room)
        {
            if (room == null) return;
            var giFlags = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
            foreach (Transform t in room.GetComponentsInChildren<Transform>(true))
            {
                if (t == null) continue;
                string n = t.name;
                bool isStaticEnv = n.StartsWith("Floor_") || n.StartsWith("Ceiling_") || n.StartsWith("Wall_")
                    || n.StartsWith("Stain_") || n.Contains("Pillar") || n.Contains("Pipe_Run") || n.Contains("HVAC_AirDuct")
                    || n.Contains("ShelfRack") || n.Contains("PosterBoard") || n.Contains("Dorm_");
                if (!isStaticEnv) continue;
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, giFlags);
            }
        }

        /// <summary>
        /// Spawns Assets/Models/CC0/shop_shelf.glb with its cartoon CC0 carton/box sub-meshes disabled
        /// so only the clean multi-tier shelf frame remains, scaled to exact W x H x D and returning
        /// the world Y heights of its lower and upper shelf surfaces for flush prop placement!
        /// </summary>
        private static void ApplyMaterialToAllSlots(GameObject go, Material mat)
        {
            if (go == null || mat == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var arr = r.sharedMaterials;
                if (arr == null || arr.Length <= 1) { r.sharedMaterial = mat; continue; }
                for (int i = 0; i < arr.Length; i++) arr[i] = mat;
                r.sharedMaterials = arr;
            }
        }

        private static GameObject SpawnCleanShelf(
            string name, Transform parent, Vector3 worldPos,
            float targetW, float targetH, float targetD, Quaternion rot, Material woodMat,
            out float lowerSurfaceY, out float upperSurfaceY)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.position = worldPos;
            holder.transform.rotation = Quaternion.identity;

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/CC0/shop_shelf.glb");
            if (prefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
                // Hide built-in CC0 cartons/boxes & apply weathered dark wood material so shelf matches workshop aesthetic!
                foreach (Transform ch in inst.GetComponentsInChildren<Transform>(true))
                {
                    if (ch == inst.transform) continue;
                    string cn = ch.name.ToLowerInvariant();
                    if (cn.Contains("carton") || cn.Contains("box"))
                        ch.gameObject.SetActive(false);
                }
                var activeRends = new List<Renderer>();
                foreach (var r in inst.GetComponentsInChildren<Renderer>(false))
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    if (woodMat != null) r.sharedMaterial = woodMat;
                    activeRends.Add(r);
                }

                if (activeRends.Count > 0)
                {
                    Bounds b = activeRends[0].bounds;
                    for (int i = 1; i < activeRends.Count; i++) b.Encapsulate(activeRends[i].bounds);
                    float sx = b.size.x > 0.001f ? targetW / b.size.x : 1f;
                    float sy = b.size.y > 0.001f ? targetH / b.size.y : 1f;
                    float sz = b.size.z > 0.001f ? targetD / b.size.z : 1f;
                    holder.transform.localScale = new Vector3(sx, sy, sz);

                    Bounds sb = activeRends[0].bounds;
                    for (int i = 1; i < activeRends.Count; i++) sb.Encapsulate(activeRends[i].bounds);
                    inst.transform.position += new Vector3(
                        holder.transform.position.x - sb.center.x,
                        holder.transform.position.y - sb.min.y,
                        holder.transform.position.z - sb.center.z);
                }
            }
            holder.transform.rotation = rot;
            lowerSurfaceY = worldPos.y + targetH * 0.23f;
            upperSurfaceY = worldPos.y + targetH * 0.69f;
            return holder;
        }

        /// <summary>
        /// Builds Station 1 ([02_Station1_Woodworking]) using 100% real project models:
        /// overhead industrial green lamp (wall_lamp.glb), centered Tool Pegboard, lower-shelf planks & toolbox,
        /// tabletop chisels/gouges/planks/sawdust grounded flush at benchTopY, and perforated floor rubber mat.
        /// </summary>
        private static void BuildStation1GreyBlockout(Transform grpStation1, float benchTopY)
        {
            var matGreenEnam = MakeMat(new Color(0.10f, 0.25f, 0.16f), 0.55f, 0.12f);
            var matRubberMat = MakeMat(new Color(0.11f, 0.11f, 0.12f), 0.22f, 0.05f);

            // 1. Overhead Industrial Green Enamel Pendant Lamp (Assets/Models/CC0/wall_lamp.glb flattened into industrial dome)
            var pendant = new GameObject("St1_OverheadIndustrialLamp").transform;
            pendant.SetParent(grpStation1, false);
            pendant.position = new Vector3(-3.35f, 2.22f, 3.55f);
            var lampVis = SpawnGlb("Assets/Models/CC0/wall_lamp.glb", pendant, Vector3.zero, 0.42f, Quaternion.Euler(180f, 0f, 0f));
            lampVis.name = "St1_LampFixtureMesh";
            FitObjectToExactBounds(lampVis, 0.40f, 0.11f, 0.40f, 2.20f);
            ApplyMaterialToAllSlots(lampVis, matGreenEnam);

            var pSpotGo = new GameObject("St1_PendantWarmSpot");
            pSpotGo.transform.SetParent(pendant, false);
            pSpotGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            pSpotGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var pSpot = pSpotGo.AddComponent<Light>();
            pSpot.type = LightType.Spot; pSpot.lightmapBakeType = LightmapBakeType.Realtime;
            pSpot.color = new Color(1.0f, 0.87f, 0.64f);
            pSpot.range = 5.8f; pSpot.spotAngle = 82f; pSpot.innerSpotAngle = 42f; pSpot.intensity = 10.0f;
            pSpot.shadows = LightShadows.Soft;

            var pFillGo = new GameObject("St1_PendantWarmFill");
            pFillGo.transform.SetParent(pendant, false);
            pFillGo.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            var pFill = pFillGo.AddComponent<Light>();
            pFill.type = LightType.Point; pFill.lightmapBakeType = LightmapBakeType.Realtime;
            pFill.color = new Color(1.0f, 0.85f, 0.62f);
            pFill.range = 4.6f; pFill.intensity = 1.8f;
            pFill.shadows = LightShadows.None;

            // 2. Real Woodworker's Tool Pegboard (SM_St1_ToolPegboard.glb) centered above Workbench_ZoneA!
            var peg = SpawnGlb("Assets/Art/Models/SM_St1_ToolPegboard.glb", grpStation1, new Vector3(-3.35f, 1.22f, 4.24f), 1.12f, Quaternion.Euler(0f, 180f, 0f));
            peg.name = "St1_ToolPegboard";

            // 3. Lower Shelf Stock on Workbench_ZoneA (grounded cleanly ON lower shelf at Y=0.23m!)
            var shelfWood = new GameObject("St1_LowerShelfProps").transform;
            shelfWood.SetParent(grpStation1, false);
            shelfWood.position = new Vector3(-3.35f, 0.23f, 3.55f);
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 5; col++)
                {
                    if (row == 2 && (col == 0 || col == 4)) continue;
                    var sp = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", shelfWood,
                        new Vector3(-0.62f + col * 0.088f, row * 0.056f, 0f),
                        0.48f, Quaternion.Euler(90f, 0f, 0f));
                    sp.name = $"ShelfPlank_{row}_{col}";
                }
            var toolbox = SpawnGlb("Assets/Art/Models/SM_St1_ToolboxChest.fbx", shelfWood, new Vector3(0.42f, 0f, 0f), 0.44f, Quaternion.Euler(0f, 180f, 0f));
            toolbox.name = "St1_LowerShelfToolbox";
            FitObjectUniformAndGround(toolbox, 0.44f, 0.23f, useHeightOnly: false);

            // 4. Tabletop Props — 100% Real Models grounded flush at benchTopY (bounds.min.y = benchTopY)!
            var topProps = new GameObject("St1_TabletopProps").transform;
            topProps.SetParent(grpStation1, false);
            topProps.position = new Vector3(-3.35f, benchTopY, 3.55f);

            var chiselSet = SpawnGlb("Assets/Art/Models/SM_St1_ChiselSet.glb", topProps, new Vector3(0.02f, 0f, -0.06f), 0.30f, Quaternion.Euler(0f, 74f, 0f));
            chiselSet.name = "St1_TableChiselSet";
            var chiselRends = chiselSet.GetComponentsInChildren<Renderer>(true);
            Vector3[] scatterWorldOffsets = {
                new Vector3(-0.24f, 0f, -0.04f),
                new Vector3(-0.02f, 0f, -0.16f),
                new Vector3( 0.14f, 0f,  0.04f),
                new Vector3( 0.28f, 0f, -0.18f)
            };
            float[] scatterYaws = { 16f, -22f, 42f, -34f };
            for (int ci = 0; ci < chiselRends.Length && ci < scatterWorldOffsets.Length; ci++)
            {
                var tr = chiselRends[ci].transform;
                tr.position = topProps.TransformPoint(scatterWorldOffsets[ci]);
                tr.rotation = Quaternion.Euler(0f, scatterYaws[ci], 0f);
                FitObjectUniformAndGround(tr.gameObject, 0.28f, benchTopY, useHeightOnly: false);
            }
            var looseGougeA = SpawnGlb("Assets/Art/Models/SM_Tool_WoodcarvingGouge.glb", topProps, new Vector3(-0.12f, 0f, 0.09f), 0.28f, Quaternion.Euler(0f, -14f, 0f));
            looseGougeA.name = "St1_LooseGouge_A";
            FitObjectUniformAndGround(looseGougeA, 0.28f, benchTopY, useHeightOnly: false);
            var looseGougeB = SpawnGlb("Assets/Art/Models/SM_Tool_WoodcarvingGouge.glb", topProps, new Vector3(0.36f, 0f, -0.04f), 0.26f, Quaternion.Euler(0f, 128f, 0f));
            looseGougeB.name = "St1_LooseGouge_B";
            FitObjectUniformAndGround(looseGougeB, 0.26f, benchTopY, useHeightOnly: false);

            var benchTools = SpawnRawGlb("Assets/Art/Models/SM_Clutter_BenchTools.glb", topProps, new Vector3(-0.48f, 0f, 0.18f), 1.0f, Quaternion.Euler(0f, 18f, 0f));
            benchTools.name = "St1_BenchTools";
            FitObjectUniformAndGround(benchTools, 0.28f, benchTopY, useHeightOnly: false);

            var backPlankA = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", topProps, new Vector3(-0.02f, 0f, 0.24f), 0.24f, Quaternion.Euler(0f, 4f, 90f));
            backPlankA.name = "St1_BackWoodPlank_A";
            FitObjectUniformAndGround(backPlankA, 0.24f, benchTopY, useHeightOnly: false);
            var backPlankB = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", topProps, new Vector3(0.22f, 0f, 0.16f), 0.22f, Quaternion.Euler(0f, -14f, 90f));
            backPlankB.name = "St1_BackWoodPlank_B";
            FitObjectUniformAndGround(backPlankB, 0.22f, benchTopY, useHeightOnly: false);

            var rightPlankA = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", topProps, new Vector3(0.74f, 0f, 0.14f), 0.24f, Quaternion.Euler(0f, 3f, 90f));
            rightPlankA.name = "St1_RightWoodPlank_A";
            FitObjectUniformAndGround(rightPlankA, 0.24f, benchTopY, useHeightOnly: false);
            float rightPlankATop = GetVisualTopY(rightPlankA, benchTopY + 0.032f);
            var rightPlankB = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", topProps, new Vector3(0.76f, rightPlankATop, 0.12f), 0.22f, Quaternion.Euler(0f, -8f, 90f));
            rightPlankB.name = "St1_RightWoodPlank_B";
            FitObjectUniformAndGround(rightPlankB, 0.22f, rightPlankATop, useHeightOnly: false);

            // Real 3D Sawdust / Wood Shavings scattered on Station 1 tabletop
            var benchShavings = SpawnRawGlb("Assets/Art/Models/SM_Clutter_WoodShavingsPatch.glb", topProps, new Vector3(0.56f, 0f, -0.18f), 1.0f, Quaternion.Euler(0f, 15f, 0f));
            benchShavings.name = "St1_TabletopSawdust";
            FitObjectUniformAndGround(benchShavings, 0.34f, benchTopY, useHeightOnly: false);

            // 5. Real Perforated Black Rubber Floor Mat (SM_St1_RubberMat.fbx) + Sawdust in front of Workbench!
            var rubberMatGo = SpawnGlb("Assets/Art/Models/SM_St1_RubberMat.fbx", grpStation1, new Vector3(-3.35f, 0.002f, 2.68f), 1.38f, Quaternion.identity);
            rubberMatGo.name = "St1_RubberFloorMat";
            FitObjectUniformAndGround(rubberMatGo, 1.38f, 0.002f, useHeightOnly: false);
            foreach (var r in rubberMatGo.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.mainTexture == null)
                    r.sharedMaterial = matRubberMat;
            }
            float matTopY = GetVisualTopY(rubberMatGo, 0.015f);
            var floorShavings = SpawnRawGlb("Assets/Art/Models/SM_Clutter_WoodShavingsPatch.glb", grpStation1, new Vector3(-3.28f, matTopY, 2.66f), 1.0f, Quaternion.Euler(0f, 32f, 0f));
            floorShavings.name = "St1_FloorMatSawdust";
            FitObjectUniformAndGround(floorShavings, 0.44f, matTopY, useHeightOnly: false);
        }

        /// <summary>
        /// Builds Station 2 ([04_Station2_Furnace]) overhead lamp, real lower-shelf props
        /// (SM_Station2_Mortar bowls, SM_Supply_WaterBucket, CC0 cardboard_box), and front rubber floor mat.
        /// Zero Cube/Cylinder primitive substitutes!
        /// </summary>
        private static void BuildStation2Blockout(Transform grpStation2, Material matGrey, Material matGreyDark, Material matGreyLight, Material matSteel)
        {
            var matGreenEnam = MakeMat(new Color(0.10f, 0.25f, 0.16f), 0.55f, 0.12f);
            var matRubberMat = MakeMat(new Color(0.11f, 0.11f, 0.12f), 0.22f, 0.05f);

            // 1. Industrial Green Enamel Overhead Lamp (Assets/Models/CC0/wall_lamp.glb flattened into dome shade)
            var pendant = new GameObject("St2_OverheadIndustrialLamp").transform;
            pendant.SetParent(grpStation2, false);
            pendant.position = new Vector3(0.92f, 2.22f, 3.60f);
            var lampVis = SpawnGlb("Assets/Models/CC0/wall_lamp.glb", pendant, Vector3.zero, 0.42f, Quaternion.Euler(180f, 0f, 0f));
            lampVis.name = "St2_LampFixtureMesh";
            FitObjectToExactBounds(lampVis, 0.40f, 0.11f, 0.40f, 2.20f);
            ApplyMaterialToAllSlots(lampVis, matGreenEnam);

            var spotGo = new GameObject("St2_PendantWarmSpot");
            spotGo.transform.SetParent(pendant, false);
            spotGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            spotGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var sp = spotGo.AddComponent<Light>();
            sp.type = LightType.Spot; sp.lightmapBakeType = LightmapBakeType.Realtime;
            sp.color = new Color(1.0f, 0.88f, 0.66f);
            sp.range = 5.6f; sp.spotAngle = 80f; sp.innerSpotAngle = 40f; sp.intensity = 9.5f;
            sp.shadows = LightShadows.Soft;

            var fillGo = new GameObject("St2_PendantWarmFill");
            fillGo.transform.SetParent(pendant, false);
            fillGo.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            var fl = fillGo.AddComponent<Light>();
            fl.type = LightType.Point; fl.lightmapBakeType = LightmapBakeType.Realtime;
            fl.color = new Color(1.0f, 0.85f, 0.62f);
            fl.range = 4.4f; fl.intensity = 1.6f;
            fl.shadows = LightShadows.None;

            // 2. Prep Table Lower Shelf Props (Y=0.24m — 100% Real Models with authentic weathered materials!)
            float lowerShelfY = 0.24f;
            var matCardboard = MakeMat(new Color(0.46f, 0.34f, 0.22f), 0.10f, 0f);
            var matCeramicBowl = MakeMat(new Color(0.68f, 0.66f, 0.60f), 0.28f, 0.04f);
            var lowerShelf = new GameObject("St2_LowerShelfProps").transform;
            lowerShelf.SetParent(grpStation2, false);
            lowerShelf.position = new Vector3(0.92f, lowerShelfY, 3.64f);

            var lbA = SpawnGlb("Assets/Art/Models/SM_Station2_Mortar.glb", lowerShelf, new Vector3(-0.56f, 0f, -0.06f), 0.26f, Quaternion.Euler(0f, 22f, 0f));
            lbA.name = "St2_LowerMixingBowl_A";
            FitObjectUniformAndGround(lbA, 0.26f, lowerShelfY, useHeightOnly: false);
            foreach (var r in lbA.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = matCeramicBowl;

            var lbB = SpawnGlb("Assets/Art/Models/SM_Station2_Mortar.glb", lowerShelf, new Vector3(-0.22f, 0f, 0.02f), 0.22f, Quaternion.Euler(0f, -35f, 0f));
            lbB.name = "St2_LowerMixingBowl_B";
            FitObjectUniformAndGround(lbB, 0.22f, lowerShelfY, useHeightOnly: false);
            foreach (var r in lbB.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = matCeramicBowl;

            var lowerBucket = SpawnGlb("Assets/Art/Models/SM_Supply_WaterBucket.glb", lowerShelf, new Vector3(0.12f, 0f, 0.04f), 0.30f, Quaternion.Euler(0f, 18f, 0f));
            lowerBucket.name = "St2_LowerMetalBucket";
            FitObjectUniformAndGround(lowerBucket, 0.30f, lowerShelfY, useHeightOnly: false);

            var lowerCardboard = SpawnGlb("Assets/Models/CC0/cardboard_box.glb", lowerShelf, new Vector3(0.50f, 0f, -0.02f), 0.36f, Quaternion.Euler(0f, -12f, 0f));
            lowerCardboard.name = "St2_LowerCardboardBox";
            FitObjectToExactBounds(lowerCardboard, 0.36f, 0.26f, 0.30f, lowerShelfY);
            foreach (var r in lowerCardboard.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = matCardboard;

            // 3. Real Perforated Rubber Floor Mat (SM_St1_RubberMat.fbx) snugly in front of Station 2 Prep Table!
            var st2Mat = SpawnGlb("Assets/Art/Models/SM_St1_RubberMat.fbx", grpStation2, new Vector3(0.92f, 0.002f, 2.68f), 1.44f, Quaternion.identity);
            st2Mat.name = "St2_RubberFloorMat";
            FitObjectUniformAndGround(st2Mat, 1.44f, 0.002f, useHeightOnly: false);
            foreach (var r in st2Mat.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.mainTexture == null)
                    r.sharedMaterial = matRubberMat;
            }
        }

        /// <summary>
        /// Builds [05_Side_And_Foreground] using 100% real project models:
        /// - Far-left alcove metal bucket against West wall (clean space left for future metal sink model)
        /// - Left foreground outside yellow line: 1 large wood crate + 2 toolboxes + curved black floor cable
        /// - Right wall (perpendicular to main wall, north of Archive Door): stacked oil drum / crates / jerrycan + wheeled metal cart + 2 wood wall shelves holding glass jars & tin cans
        /// - Right foreground outside yellow line: perforated rubber mat + wood shavings
        /// </summary>
        private static void BuildSideAndForegroundZones(Transform grpSideFg, Material matDarkWood)
        {
            var matRubberMat = MakeMat(new Color(0.11f, 0.11f, 0.12f), 0.22f, 0.05f);
            var matDrumBlue  = MakeMat(new Color(0.16f, 0.24f, 0.32f), 0.32f, 0.55f);
            var matGenYellow = MakeMat(new Color(0.58f, 0.44f, 0.14f), 0.32f, 0.42f);

            // 1. Far-Left Alcove (X=-5.88, Z=+1.55 against West wall) — Metal Bucket flush on y=0, zero wall clip!
            var leftBucket = SpawnGlb("Assets/Art/Models/SM_Supply_WaterBucket.glb", grpSideFg, new Vector3(-5.88f, 0f, 1.55f), 0.38f, Quaternion.Euler(0f, 24f, 0f));
            leftBucket.name = "LeftAlcove_MetalBucket";
            FitObjectUniformAndGround(leftBucket, 0.38f, 0f, useHeightOnly: false);

            // 2. Left Foreground (outside yellow safety line: Z=+0.75..+1.38) — 1 Large Crate + 2 Toolboxes + Black Curved Floor Cable
            var fgCrateL = SpawnGlb("Assets/Art/Models/SM_Supply_WoodCrate.glb", grpSideFg, new Vector3(-5.30f, 0f, 0.92f), 0.84f, Quaternion.Euler(0f, 8f, 0f));
            fgCrateL.name = "LeftFG_LargeWoodenCrate";
            FitObjectToExactBounds(fgCrateL, 0.82f, 0.60f, 0.64f, 0f);

            var fgTool1 = SpawnGlb("Assets/Art/Models/SM_St1_ToolboxChest.fbx", grpSideFg, new Vector3(-4.56f, 0f, 0.76f), 0.46f, Quaternion.Euler(0f, 16f, 0f));
            fgTool1.name = "LeftFG_Toolbox_A";
            FitObjectUniformAndGround(fgTool1, 0.46f, 0f, useHeightOnly: false);

            var fgTool2 = SpawnGlb("Assets/Art/Models/SM_St1_ToolboxChest.fbx", grpSideFg, new Vector3(-4.18f, 0f, 1.10f), 0.44f, Quaternion.Euler(0f, -24f, 0f));
            fgTool2.name = "LeftFG_Toolbox_B";
            FitObjectUniformAndGround(fgTool2, 0.44f, 0f, useHeightOnly: false);

            var fgCable = SpawnGlb("Assets/Art/Models/SM_Clutter_FloorCable.glb", grpSideFg, new Vector3(-4.68f, 0f, 1.38f), 1.65f, Quaternion.Euler(0f, 12f, 0f));
            fgCable.name = "LeftFG_CurvedPowerCable";
            FitObjectUniformAndGround(fgCable, 1.65f, 0f, useHeightOnly: false);

            // 3. Right Wall (X=+3.60..+4.36, Z=+1.85..+4.05 — perpendicular to Main Wall, completely clear of Archive Door at Z=+0.95!)
            var rightOilDrum = SpawnGlb("Assets/Art/Models/SM_Clutter_OilDrum.glb", grpSideFg, new Vector3(3.98f, 0f, 3.85f), 0.92f, Quaternion.Euler(0f, -20f, 0f));
            rightOilDrum.name = "RightWall_IndustrialDrum";
            FitObjectUniformAndGround(rightOilDrum, 0.92f, 0f, useHeightOnly: true);
            ApplyMaterialToAllSlots(rightOilDrum, matDrumBlue);

            var rightCrateBase = SpawnGlb("Assets/Art/Models/SM_Supply_WoodCrate.glb", grpSideFg, new Vector3(4.02f, 0f, 3.02f), 0.72f, Quaternion.Euler(0f, 90f, 0f));
            rightCrateBase.name = "RightWall_StackedCrateBase";
            FitObjectToExactBounds(rightCrateBase, 0.56f, 0.50f, 0.72f, 0f);
            float rightCrateTopY = GetVisualTopY(rightCrateBase, 0.50f);

            var rightStackedCan = SpawnGlb("Assets/Art/Models/SM_Supply_WaterJerrycan.glb", grpSideFg, new Vector3(4.02f, rightCrateTopY, 3.02f), 0.40f, Quaternion.Euler(0f, -72f, 0f));
            rightStackedCan.name = "RightWall_StackedPlasticCan";
            FitObjectUniformAndGround(rightStackedCan, 0.40f, rightCrateTopY, useHeightOnly: true);

            var rightScrapCrate = SpawnGlb("Assets/Art/Models/SM_Clutter_WoodScrapCrate.glb", grpSideFg, new Vector3(4.08f, 0f, 2.38f), 0.48f, Quaternion.Euler(0f, -84f, 0f));
            rightScrapCrate.name = "RightWall_IndustrialContainer";
            FitObjectUniformAndGround(rightScrapCrate, 0.48f, 0f, useHeightOnly: false);

            // Wheeled Industrial Frame Cart tinted weathered yellow-frame matching concept art's wheeled generator!
            var rightWheeledCart = SpawnGlb("Assets/Art/Models/SM_Tool_Cart.glb", grpSideFg, new Vector3(3.60f, 0f, 2.15f), 0.88f, Quaternion.Euler(0f, -112f, 0f));
            rightWheeledCart.name = "RightWall_WheeledIndustrialCart";
            FitObjectUniformAndGround(rightWheeledCart, 0.88f, 0f, useHeightOnly: false);
            ApplyMaterialToAllSlots(rightWheeledCart, matGenYellow);

            // 2 Horizontal Dark-Wood Shelves mounted on Right Wall (X=+4.26, Z=+2.72) holding Glass Jars & Tin Cans!
            var shelfLow = SpawnCleanShelf("RightWall_Shelf_Lower", grpSideFg, new Vector3(4.26f, 1.18f, 2.72f), 0.90f, 0.34f, 0.28f, Quaternion.Euler(0f, -90f, 0f), matDarkWood, out _, out float shelfLowTop);
            float lowY = shelfLowTop;
            var jar1 = SpawnRawGlb("Assets/Art/Models/SM_Tool_GlueBottle.glb", shelfLow.transform, Vector3.zero, 1.0f, Quaternion.Euler(0f, 20f, 0f));
            jar1.name = "RightShelf_GlassJar_A";
            jar1.transform.position = new Vector3(4.24f, lowY, 2.44f);
            FitObjectUniformAndGround(jar1, 0.15f, lowY, useHeightOnly: true);

            var jar2 = SpawnRawGlb("Assets/Art/Models/SM_Tool_GlueBottle.glb", shelfLow.transform, Vector3.zero, 1.0f, Quaternion.Euler(0f, -35f, 0f));
            jar2.name = "RightShelf_GlassJar_B";
            jar2.transform.position = new Vector3(4.24f, lowY, 2.62f);
            FitObjectUniformAndGround(jar2, 0.14f, lowY, useHeightOnly: true);

            var tin1 = SpawnGlb("Assets/Art/Models/SM_Tool_PaintCan.glb", shelfLow.transform, Vector3.zero, 0.13f, Quaternion.Euler(0f, 40f, 0f));
            tin1.name = "RightShelf_TinCan_A";
            tin1.transform.position = new Vector3(4.24f, lowY, 2.84f);
            FitObjectUniformAndGround(tin1, 0.13f, lowY, useHeightOnly: true);

            var tin2 = SpawnGlb("Assets/Art/Models/SM_Tool_PaintCan.glb", shelfLow.transform, Vector3.zero, 0.12f, Quaternion.Euler(0f, 130f, 0f));
            tin2.name = "RightShelf_TinCan_B";
            tin2.transform.position = new Vector3(4.24f, lowY, 3.00f);
            FitObjectUniformAndGround(tin2, 0.12f, lowY, useHeightOnly: true);

            var shelfHigh = SpawnCleanShelf("RightWall_Shelf_Upper", grpSideFg, new Vector3(4.26f, 1.66f, 2.72f), 0.90f, 0.34f, 0.28f, Quaternion.Euler(0f, -90f, 0f), matDarkWood, out _, out float shelfHighTop);
            float highY = shelfHighTop;
            var oilTin = SpawnRawGlb("Assets/Art/Models/SM_Clutter_OilCan.glb", shelfHigh.transform, Vector3.zero, 1.0f, Quaternion.Euler(0f, -65f, 0f));
            oilTin.name = "RightShelf_OilTin";
            oilTin.transform.position = new Vector3(4.24f, highY, 2.48f);
            FitObjectUniformAndGround(oilTin, 0.15f, highY, useHeightOnly: true);

            var mugTin = SpawnRawGlb("Assets/Art/Models/SM_Clutter_ShopMug.glb", shelfHigh.transform, Vector3.zero, 1.0f, Quaternion.Euler(0f, 30f, 0f));
            mugTin.name = "RightShelf_MetalMug";
            mugTin.transform.position = new Vector3(4.24f, highY, 2.70f);
            FitObjectUniformAndGround(mugTin, 0.11f, highY, useHeightOnly: true);

            var tin3 = SpawnGlb("Assets/Art/Models/SM_Tool_PaintCan.glb", shelfHigh.transform, Vector3.zero, 0.13f, Quaternion.Euler(0f, -15f, 0f));
            tin3.name = "RightShelf_TinCan_C";
            tin3.transform.position = new Vector3(4.24f, highY, 2.94f);
            FitObjectUniformAndGround(tin3, 0.13f, highY, useHeightOnly: true);

            // 4. Right Foreground (outside yellow safety line) — Perforated Rubber Mat + Wood Shavings Patch
            var rightFgMat = SpawnGlb("Assets/Art/Models/SM_St1_RubberMat.fbx", grpSideFg, new Vector3(2.60f, 0.002f, 1.08f), 1.34f, Quaternion.Euler(0f, -6f, 0f));
            rightFgMat.name = "RightFG_RubberFloorMat";
            FitObjectUniformAndGround(rightFgMat, 1.34f, 0.002f, useHeightOnly: false);
            foreach (var r in rightFgMat.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.mainTexture == null)
                    r.sharedMaterial = matRubberMat;
            }
            float rMatTopY = GetVisualTopY(rightFgMat, 0.015f);
            var rightFgShavings = SpawnRawGlb("Assets/Art/Models/SM_Clutter_WoodShavingsPatch.glb", grpSideFg, new Vector3(2.55f, rMatTopY, 1.12f), 1.0f, Quaternion.Euler(0f, -24f, 0f));
            rightFgShavings.name = "RightFG_SawdustPatch";
            FitObjectUniformAndGround(rightFgShavings, 0.42f, rMatTopY, useHeightOnly: false);
        }

        private static Texture2D GetOrCreateWarmConcreteTex(string srcPath, string dstPath, Color warmTint)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(dstPath);
            if (existing != null) return existing;

            var src = AssetDatabase.LoadAssetAtPath<Texture2D>(srcPath);
            if (src == null) return null;

            // Read pixels cleanly via RenderTexture so even non-readable source textures work!
            var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var dst = new Texture2D(src.width, src.height, TextureFormat.RGB24, false);
            dst.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);

            var pixels = dst.GetPixels32();
            for (int i = 0; i < pixels.Length; i++)
            {
                // Strip the green-teal hue completely -> luminance-driven warm weathered olive-taupe concrete!
                float lum = (pixels[i].r * 0.299f + pixels[i].g * 0.587f + pixels[i].b * 0.114f) / 255f;
                lum = Mathf.Clamp01(lum * 1.18f + 0.05f);
                pixels[i] = new Color32(
                    (byte)Mathf.Clamp(Mathf.RoundToInt(lum * warmTint.r * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(lum * warmTint.g * 255f), 0, 255),
                    (byte)Mathf.Clamp(Mathf.RoundToInt(lum * warmTint.b * 255f), 0, 255),
                    255);
            }
            dst.SetPixels32(pixels);
            dst.Apply();
            System.IO.File.WriteAllBytes(dstPath, dst.EncodeToPNG());
            Object.DestroyImmediate(dst);
            AssetDatabase.ImportAsset(dstPath, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(dstPath);
        }

        private static void SpawnWorkshopClutter(Transform room)
        {
            var clutter = new GameObject("WorkshopClutter_SouthFinishing").transform;
            clutter.SetParent(room, false);

            // Clean micro-props on South Finishing Line grounded accurately at exact tabletop height Y=0.800m!
            var ct2 = SpawnRawGlb("Assets/Art/Models/SM_Clutter_BenchTools.glb", clutter, new Vector3(-0.42f, 0.80f, -5.80f), 1.0f, Quaternion.Euler(0f, -14f, 0f));
            FitObjectUniformAndGround(ct2, 0.28f, 0.80f, useHeightOnly: false);
            var oilCan = SpawnRawGlb("Assets/Art/Models/SM_Clutter_OilCan.glb", clutter, new Vector3(-1.55f, 0.80f, -5.80f), 1.0f, Quaternion.Euler(0f, 128f, 0f));
            FitObjectUniformAndGround(oilCan, 0.14f, 0.80f, useHeightOnly: true);
            var shopMug = SpawnRawGlb("Assets/Art/Models/SM_Clutter_ShopMug.glb", clutter, new Vector3(0.72f, 0.80f, -5.80f), 1.0f, Quaternion.Euler(0f, -22f, 0f));
            FitObjectUniformAndGround(shopMug, 0.11f, 0.80f, useHeightOnly: true);
            var sh3 = SpawnRawGlb("Assets/Art/Models/SM_Clutter_WoodShavingsPatch.glb", clutter, new Vector3(0.60f, 0.0f, -4.55f), 1.0f, Quaternion.Euler(0f, -18f, 0f));
            FitObjectUniformAndGround(sh3, 0.42f, 0.002f, useHeightOnly: false);
        }

        private static Material CreateHazardStripeMat()
        {
            const string path = "Assets/Art/Textures/T_HazardStripe.png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (tex == null)
            {
                int sz = 64;
                tex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                Color y = new Color(0.86f, 0.68f, 0.14f, 1f);
                Color b = new Color(0.14f, 0.14f, 0.15f, 1f);
                for (int py = 0; py < sz; py++)
                {
                    for (int px = 0; px < sz; px++)
                    {
                        bool isYellow = ((px + py) / 16) % 2 == 0;
                        tex.SetPixel(px, py, isYellow ? y : b);
                    }
                }
                tex.Apply();
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                if (ti != null)
                {
                    ti.wrapMode = TextureWrapMode.Repeat;
                    ti.SaveAndReimport();
                }
                tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }
            return MakeMat(Color.white, 0.18f, 0f, null, tex, new Vector2(12f, 1f));
        }
    }
}
