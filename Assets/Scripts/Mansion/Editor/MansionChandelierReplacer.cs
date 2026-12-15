using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Normalizes Assets/Art/Mansion/Models/Props/AntiqueBrassChandelier.glb into a clean, collider-free,
    /// ceiling-mounted prefab (shadow casting disabled on the 131k-tri brass mesh for clean self-lighting & high FPS),
    /// replaces both old boxy chandeliers (Chandelier_GrandFoyer & Chandelier_Floor2Gallery) in Assets/Scenes/MansionMap.unity,
    /// and builds a realistic 3-layer zero-leak tungsten lighting rig (shadow-casting room PointLight + downward pool SpotLight
    /// + short-range upward brass/canopy accent SpotLight that never bleeds into Floor 2).
    /// </summary>
    public static class MansionChandelierReplacer
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string GlbPath = "Assets/Art/Mansion/Models/Props/AntiqueBrassChandelier.glb";
        private const string PrefabDir = "Assets/Prefabs/Mansion";
        private const string ChandelierPrefabPath = PrefabDir + "/PF_Mansion_Chandelier.prefab";
        private const string LanternGlassMatPath = "Assets/Art/Mansion/M_Mansion_ChandelierLanternGlass.mat";
        private const string LanternFlameMatPath = "Assets/Art/Mansion/M_Mansion_ChandelierFlame.mat";

        // Canonical prefab height (meters) from ceiling canopy top (Y=0) down to bottom finial (-CanonicalHeight)
        private const float CanonicalHeight = 1.48f;
        private const float GrandFoyerHeight = 1.48f; // Grand antique chandelier proportion (bottom at 2.42m)
        private const float F2GalleryHeight = 1.28f;  // Floor 2 gallery chandelier proportion
        private const float CeilingEmbed = 0.015f;

        [MenuItem("Tools/The Pencil Room/Replace Chandeliers with Antique Brass GLB (MansionMap)")]
        public static void ReplaceAllChandeliers()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi thay đèn chùm để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 1. Build clean ceiling-pivoted Prefab from AntiqueBrassChandelier.glb
            EnsureFolder(PrefabDir);
            GameObject chandelierPrefab = BuildNormalizedChandelierPrefab();
            if (chandelierPrefab == null)
            {
                Debug.LogError("[MansionChandelierReplacer] Failed to load " + GlbPath +
                    ". Hãy đợi Unity import xong file .glb (16MB) rồi chạy lại!");
                return;
            }

            // 2. Open MansionMap.unity if not already active
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 3. Replace both Chandelier_* objects under Mansion_1950s_Decor & build realistic zero-leak lighting
            int replaced = ReplaceChandeliersInScene(chandelierPrefab);

            // 4. Re-bake Reflection Probes & save scene
            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionChandelierReplacer] DONE! Replaced {replaced} chandeliers with AntiqueBrassChandelier.glb + realistic 3-layer zero-leak tungsten lighting | Baked {bakedProbes} probes.");
        }

        private static GameObject BuildNormalizedChandelierPrefab()
        {
            GameObject glbAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GlbPath);
            if (glbAsset == null) return null;

            GameObject root = new GameObject("PF_Mansion_Chandelier");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glbAsset);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            // Remove colliders and disable shadow casting on the dense 131k-tri fixture itself so its arms never self-occlude its lights
            foreach (var col in model.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }

            Bounds raw = MeasureBounds(root);
            float scale = CanonicalHeight / Mathf.Max(0.01f, raw.size.y);
            holder.localScale = Vector3.one * scale;

            // Pivot at TOP-CENTER of ceiling canopy (Y = +CeilingEmbed so canopy seats flush into ceiling slab with zero gap!)
            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.max.y + CeilingEmbed, -scaled.center.z);

            // Detect all 6 outer Gothic brass lantern cages directly from imported mesh geometry and place glowing
            // frosted-amber lantern glass + bright tungsten flame cores cleanly inside every cage!
            AddGlowingLanternCores(root);

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ChandelierPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AddGlowingLanternCores(GameObject chandelierRoot)
        {
            Material glassMat = GetOrCreateEmissiveMat(
                LanternGlassMatPath,
                baseColor: new Color(1.0f, 0.88f, 0.62f, 1f),
                emissionColor: new Color(1.0f, 0.68f, 0.26f) * 3.4f,
                smoothness: 0.65f);

            Material flameMat = GetOrCreateEmissiveMat(
                LanternFlameMatPath,
                baseColor: new Color(1.0f, 0.96f, 0.82f, 1f),
                emissionColor: new Color(1.0f, 0.86f, 0.46f) * 6.8f,
                smoothness: 0.85f);

            // Measure the 6 symmetric Gothic lantern clusters in chandelierRoot local space
            // (Expected angles: 0, 50, 130, 180, 230, 310 deg; Y band around -0.78..-1.12m below ceiling canopy)
            Bounds full = MeasureBounds(chandelierRoot);
            float yBandMin = full.min.y + full.size.y * 0.24f;
            float yBandMax = full.min.y + full.size.y * 0.56f;
            float minRadius = Mathf.Max(full.extents.x, full.extents.z) * 0.52f;

            // 6 angular sector targets matching the exact 6-lantern chandelier layout
            float[] sectorDeg = { 0f, 50f, 130f, 180f, 230f, 310f };
            Vector3[] sums = new Vector3[6];
            int[] counts = new int[6];

            foreach (var mf in chandelierRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Transform t = mf.transform;
                Vector3[] verts = m.vertices;
                for (int i = 0; i < verts.Length; i += 2)
                {
                    Vector3 wp = t.TransformPoint(verts[i]);
                    if (wp.y < yBandMin || wp.y > yBandMax) continue;
                    float r = Mathf.Sqrt(wp.x * wp.x + wp.z * wp.z);
                    if (r < minRadius) continue;

                    float ang = Mathf.Atan2(wp.z, wp.x) * Mathf.Rad2Deg;
                    if (ang < 0f) ang += 360f;

                    int bestSector = 0;
                    float bestDiff = 999f;
                    for (int s = 0; s < 6; s++)
                    {
                        float diff = Mathf.Abs(Mathf.DeltaAngle(ang, sectorDeg[s]));
                        if (diff < bestDiff) { bestDiff = diff; bestSector = s; }
                    }
                    if (bestDiff < 22f)
                    {
                        sums[bestSector] += wp;
                        counts[bestSector]++;
                    }
                }
            }

            Transform lanternsGroup = new GameObject("GlowingLanterns").transform;
            lanternsGroup.SetParent(chandelierRoot.transform, false);

            for (int s = 0; s < 6; s++)
            {
                Vector3 center;
                if (counts[s] > 50)
                {
                    center = sums[s] / counts[s];
                }
                else
                {
                    // Fallback exact symmetric position if cluster count was low
                    float rad = sectorDeg[s] * Mathf.Deg2Rad;
                    float rFallback = (s == 0 || s == 3) ? full.extents.x * 0.86f : full.extents.x * 0.79f;
                    center = new Vector3(Mathf.Cos(rad) * rFallback, full.min.y + full.size.y * 0.36f, Mathf.Sin(rad) * rFallback);
                }

                // Slightly nudge Y down by 1.5cm so core sits dead-center inside the perforated filigree window panes
                center.y -= 0.015f;

                // Outer slender warm amber bulb glass fitting delicately inside the hollow Gothic cage
                GameObject glass = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                glass.name = $"LanternGlass_{s}";
                glass.transform.SetParent(lanternsGroup, false);
                glass.transform.localPosition = center;
                glass.transform.localScale = new Vector3(0.044f, 0.046f, 0.044f); // delicate slender vintage candle-bulb core
                StripColliderAndDisableShadow(glass, glassMat);

                // Inner slender tungsten filament/flame tip for soft warm Bloom
                GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                flame.name = $"LanternFlame_{s}";
                flame.transform.SetParent(lanternsGroup, false);
                flame.transform.localPosition = center;
                flame.transform.localScale = new Vector3(0.024f, 0.032f, 0.024f);
                StripColliderAndDisableShadow(flame, flameMat);
            }
        }

        private static void StripColliderAndDisableShadow(GameObject go, Material mat)
        {
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        private static Material GetOrCreateEmissiveMat(string path, Color baseColor, Color emissionColor, float smoothness)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetColor("_EmissionColor", emissionColor);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
        }

        private static int ReplaceChandeliersInScene(GameObject chandelierPrefab)
        {
            GameObject decor = GameObject.Find("Mansion_1950s_Decor");
            if (decor == null)
            {
                Debug.LogWarning("[MansionChandelierReplacer] Could not find Mansion_1950s_Decor in active scene.");
                return 0;
            }

            int replaced = 0;
            foreach (Transform ch in decor.transform)
            {
                if (ch == null || !ch.name.StartsWith("Chandelier_")) continue;

                bool isF2 = ch.name.Contains("Floor2") || ch.position.y > 5.0f;
                float ceilingY = isF2 ? 8.10f : 3.90f; // Exact underside of F2_Roof_Full (8.10) / F2_Slab_MidSouth (3.90)
                float targetH = isF2 ? F2GalleryHeight : GrandFoyerHeight;
                float scaleFactor = targetH / CanonicalHeight;

                // Seat chandelier mount flush against the exact ceiling underside
                Vector3 mountPos = ch.position;
                mountPos.y = ceilingY;
                ch.position = mountPos;

                // Clear old boxy Chain, Hub, Arm_*, Bulb_* and any previous 3D chandelier / extra lights (keep ChandelierLight)
                for (int i = ch.childCount - 1; i >= 0; i--)
                {
                    Transform child = ch.GetChild(i);
                    string cn = child.name;
                    if (cn == "ChandelierLight") continue;
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }

                // 1. Instantiate the sculpted Antique Brass Chandelier 3D Prefab
                GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(chandelierPrefab, ch);
                modelInst.name = "ChandelierModel_3D";
                modelInst.transform.localPosition = Vector3.zero;
                modelInst.transform.localRotation = Quaternion.identity;
                modelInst.transform.localScale = Vector3.one * scaleFactor;

                // 2. Primary ChandelierLight: Warm tungsten PointLight centered right among the chandelier arms with tight zero-leak shadows!
                Transform mainLtTr = ch.Find("ChandelierLight");
                if (mainLtTr == null)
                {
                    var go = new GameObject("ChandelierLight");
                    go.transform.SetParent(ch, false);
                    mainLtTr = go.transform;
                }
                mainLtTr.localPosition = new Vector3(0f, -targetH * 0.643f, 0f);
                mainLtTr.localRotation = Quaternion.identity;

                Light mainLt = mainLtTr.GetComponent<Light>();
                if (mainLt == null) mainLt = mainLtTr.gameObject.AddComponent<Light>();
                mainLt.type = LightType.Point;
                mainLt.color = new Color(1.0f, 0.78f, 0.44f);
                mainLt.intensity = isF2 ? 4.2f : 5.4f;
                mainLt.range = isF2 ? 11.0f : 12.2f;
                ConfigureTightUrpSoftShadow(mainLt, bias: 0.025f, normalBias: 0.18f, nearPlane: 0.25f);
                EditorUtility.SetDirty(mainLt);

                // 3. Downward Hero Pool SpotLight: Bathes the Grand Staircase, red velvet carpet & wood floorboards in warm golden light!
                GameObject downGo = new GameObject("ChandelierDownSpot");
                downGo.transform.SetParent(ch, false);
                downGo.transform.localPosition = new Vector3(0f, -targetH * 0.88f, 0f);
                downGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Light downLt = downGo.AddComponent<Light>();
                downLt.type = LightType.Spot;
                downLt.spotAngle = 128f;
                downLt.innerSpotAngle = 52f;
                downLt.color = new Color(1.0f, 0.80f, 0.48f);
                downLt.intensity = isF2 ? 2.4f : 3.4f;
                downLt.range = 6.5f;
                ConfigureTightUrpSoftShadow(downLt, bias: 0.02f, normalBias: 0.16f, nearPlane: 0.18f);

                // 4. Short-range Upward Brass & Canopy Accent: Lights the chandelier's sculpted brass arms & softly warms the ceiling
                //    Range strictly <= (targetH * 0.85 + 0.18) so it stops INSIDE the 30cm ceiling slab and NEVER leaks to Floor 2!
                GameObject upGo = new GameObject("ChandelierUpGlow");
                upGo.transform.SetParent(ch, false);
                upGo.transform.localPosition = new Vector3(0f, -targetH * 0.84f, 0f);
                upGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                Light upLt = upGo.AddComponent<Light>();
                upLt.type = LightType.Spot;
                upLt.spotAngle = 118f;
                upLt.innerSpotAngle = 45f;
                upLt.color = new Color(1.0f, 0.78f, 0.42f);
                upLt.intensity = isF2 ? 1.4f : 1.7f;
                upLt.range = targetH * 0.84f + 0.16f; // reaches ceiling underside cleanly, never crosses 30cm slab above!
                upLt.shadows = LightShadows.None;

                EditorUtility.SetDirty(ch);
                replaced++;
            }

            return replaced;
        }

        private static void ConfigureTightUrpSoftShadow(Light lt, float bias, float normalBias, float nearPlane)
        {
            lt.shadows = LightShadows.Soft;
            lt.shadowStrength = 1.0f;
            lt.shadowResolution = LightShadowResolution.Low;
            lt.shadowBias = bias;
            lt.shadowNormalBias = normalBias;
            lt.shadowNearPlane = nearPlane;

            var urpLt = lt.GetComponent<UniversalAdditionalLightData>();
            if (urpLt == null) urpLt = lt.gameObject.AddComponent<UniversalAdditionalLightData>();

            var so = new SerializedObject(urpLt);
            var pPipe = so.FindProperty("m_UsePipelineSettings");
            if (pPipe != null) pPipe.boolValue = false;
            var pTier = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if (pTier != null) pTier.intValue = UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urpLt);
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
