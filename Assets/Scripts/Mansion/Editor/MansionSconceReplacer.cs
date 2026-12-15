using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Normalizes Assets/Art/Mansion/Models/Props/AntiqueBrassWallSconce.glb into a clean, collider-free,
    /// properly scaled (0.46m tall) & wall-flush prefab with warm tungsten bulb emission,
    /// and replaces the old boxy Backplate/Arm/Globe on all 9 Sconce_* wall lamps in Assets/Scenes/MansionMap.unity
    /// while preserving every SconceLight and MansionFlickerLight component.
    /// </summary>
    public static class MansionSconceReplacer
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string GlbPath = "Assets/Art/Mansion/Models/Props/AntiqueBrassWallSconce.glb";
        private const string PrefabDir = "Assets/Prefabs/Mansion";
        private const string SconcePrefabPath = PrefabDir + "/PF_Mansion_WallSconce.prefab";
        private const string BulbGlowMatPath = "Assets/Art/Mansion/M_Mansion_SconceBulbGlow.mat";

        // Authentic 1950s antique brass wall sconce height (~46cm tall, ~28cm projection from wall)
        private const float TargetSconceHeight = 0.46f;
        private const float BackplateWallEmbed = 0.005f;

        [MenuItem("Tools/The Pencil Room/Replace Wall Sconces with Antique Brass GLB (MansionMap)")]
        public static void ReplaceAllWallSconces()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi thay đèn tường để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 1. Build normalized Prefab from AntiqueBrassWallSconce.glb & measure exact local bulb position
            EnsureFolder(PrefabDir);
            if (!BuildNormalizedSconcePrefab(out GameObject sconcePrefab, out Vector3 bulbLocalCenter))
            {
                Debug.LogError("[MansionSconceReplacer] Failed to load or build prefab from " + GlbPath +
                    ". Hãy đợi Unity import xong file .glb rồi chạy lại!");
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

            // 3. Replace all 9 Sconce_* fixtures under Mansion_1950s_Decor (keeping SconceLight & MansionFlickerLight!)
            int replaced = ReplaceSconcesInScene(sconcePrefab, bulbLocalCenter);

            // 4. Re-bake Reflection Probes & save scene
            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionSconceReplacer] DONE! Replaced {replaced} wall sconces with AntiqueBrassWallSconce.glb (bulbLocal={bulbLocalCenter:F2}) | Baked {bakedProbes} probes.");
        }

        private static bool BuildNormalizedSconcePrefab(out GameObject prefab, out Vector3 bulbLocalCenter)
        {
            prefab = null;
            bulbLocalCenter = new Vector3(0f, 0.02f, 0.24f);

            GameObject glbAsset = AssetDatabase.LoadAssetAtPath<GameObject>(GlbPath);
            if (glbAsset == null) return false;

            GameObject root = new GameObject("PF_Mansion_WallSconce");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glbAsset);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;

            // Remove any colliders from imported GLB
            foreach (var col in model.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);

            // Locate backplate & bulb sub-objects by name to auto-determine exact facing (+Z) & mounting backplane!
            Transform backplateTr = FindChildContaining(model.transform, "backlate");
            Transform bulbTr = FindChildContaining(model.transform, "LightBulb");

            Bounds fullBounds = MeasureBounds(root);
            Bounds backBounds = backplateTr != null ? MeasureBounds(backplateTr.gameObject) : fullBounds;
            Bounds bulbBounds = bulbTr != null ? MeasureBounds(bulbTr.gameObject) : fullBounds;

            // 1. Auto-rotate around Y so direction (backplate -> bulb) points along +Z (out from wall into room)
            Vector3 outDir = bulbBounds.center - backBounds.center;
            outDir.y = 0f;
            float yaw = 0f;
            if (outDir.sqrMagnitude > 1e-5f)
                yaw = Mathf.Round(Vector3.SignedAngle(outDir.normalized, Vector3.forward, Vector3.up) / 90f) * 90f;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);

            // 2. Uniformly scale so total height matches authentic 1950s sconce (~0.46m tall)
            Bounds orientedFull = MeasureBounds(root);
            float scale = TargetSconceHeight / Mathf.Max(0.01f, orientedFull.size.y);
            holder.localScale = Vector3.one * scale;

            // 3. Position pivot (0, 0, 0) flush at center-back of the brass backplate (recessed 5mm into wall)
            Bounds scaledFull = MeasureBounds(root);
            Bounds scaledBack = backplateTr != null ? MeasureBounds(backplateTr.gameObject) : scaledFull;
            holder.localPosition = new Vector3(
                -scaledBack.center.x,
                -scaledBack.center.y,
                -scaledBack.min.z - BackplateWallEmbed);

            // 4. Measure final bulb bottom tip for realistic downward bell-shade lighting & apply glowing URP Lit bulb material
            if (bulbTr != null)
            {
                Bounds finalBulb = MeasureBounds(bulbTr.gameObject);
                bulbLocalCenter = new Vector3(finalBulb.center.x, finalBulb.min.y, finalBulb.center.z);
                ApplyWarmBulbGlow(bulbTr.gameObject);
            }
            else
            {
                Bounds finalFull = MeasureBounds(root);
                bulbLocalCenter = new Vector3(0f, finalFull.min.y + 0.08f, finalFull.max.z - 0.04f);
            }

            MarkStaticVisual(root);
            prefab = PrefabUtility.SaveAsPrefabAsset(root, SconcePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab != null;
        }

        private static void ApplyWarmBulbGlow(GameObject bulbGo)
        {
            var mr = bulbGo.GetComponentInChildren<MeshRenderer>(true);
            if (mr == null) return;

            // Always use pure URP Lit shader (NOT glTFast's dark metallic shader) so the glass bulb genuinely glows warm tungsten!
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material glowMat = AssetDatabase.LoadAssetAtPath<Material>(BulbGlowMatPath);
            if (glowMat == null)
            {
                glowMat = new Material(urpLit);
                AssetDatabase.CreateAsset(glowMat, BulbGlowMatPath);
            }
            else if (glowMat.shader != urpLit)
            {
                glowMat.shader = urpLit;
            }

            Color warmBase = new Color(1.0f, 0.93f, 0.74f, 1f);
            Color warmEmission = new Color(1.0f, 0.78f, 0.36f) * 3.8f;

            glowMat.SetTexture("_BaseMap", null);
            glowMat.SetColor("_BaseColor", warmBase);
            glowMat.SetFloat("_Metallic", 0.0f);
            glowMat.SetFloat("_Smoothness", 0.72f);
            glowMat.SetTexture("_EmissionMap", null);
            glowMat.SetColor("_EmissionColor", warmEmission);
            glowMat.EnableKeyword("_EMISSION");
            glowMat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            EditorUtility.SetDirty(glowMat);
            AssetDatabase.SaveAssets();

            var mats = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
            for (int i = 0; i < mats.Length; i++) mats[i] = glowMat;
            mr.sharedMaterials = mats;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static int ReplaceSconcesInScene(GameObject sconcePrefab, Vector3 bulbBottomLocal)
        {
            GameObject decor = GameObject.Find("Mansion_1950s_Decor");
            if (decor == null)
            {
                Debug.LogWarning("[MansionSconceReplacer] Could not find Mansion_1950s_Decor in active scene.");
                return 0;
            }

            int replaced = 0;
            foreach (Transform sconce in decor.transform)
            {
                if (sconce == null || !sconce.name.StartsWith("Sconce_")) continue;

                // Snap sconce mount point cleanly onto the actual wall behind it (fixes 4cm..16cm legacy box offsets!)
                SnapMountOntoWallBehind(sconce);

                // Remove old boxy visual meshes & any previous 3D sconce / fill light (KEEP SconceLight & MansionFlickerLight!)
                for (int i = sconce.childCount - 1; i >= 0; i--)
                {
                    Transform ch = sconce.GetChild(i);
                    string cn = ch.name;
                    if (cn == "Backplate" || cn == "Arm" || cn == "Globe" || cn == "SconceModel_3D" || cn == "SconceAmbientBounce")
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                }

                // Instantiate the normalized Antique Brass Wall Sconce 3D Prefab
                GameObject modelInst = (GameObject)PrefabUtility.InstantiatePrefab(sconcePrefab, sconce);
                modelInst.name = "SconceModel_3D";
                modelInst.transform.localPosition = Vector3.zero;
                modelInst.transform.localRotation = Quaternion.identity;
                modelInst.transform.localScale = Vector3.one;

                // 1. Primary SconceLight: Realistic downward bell-shade SpotLight with tight URP Soft Shadows (zero bleed behind wall!)
                Transform lightTr = sconce.Find("SconceLight");
                if (lightTr != null)
                {
                    lightTr.localPosition = bulbBottomLocal + new Vector3(0f, 0.015f, 0.005f);
                    lightTr.localRotation = Quaternion.Euler(78f, 0f, 0f); // downward, angled 12 deg outward into corridor
                    var lt = lightTr.GetComponent<Light>();
                    if (lt != null)
                    {
                        lt.type = LightType.Spot;
                        lt.spotAngle = 130f;
                        lt.innerSpotAngle = 50f;
                        lt.color = new Color(1.0f, 0.76f, 0.40f);
                        lt.intensity = 4.6f;
                        lt.range = 7.0f;
                        lt.shadows = LightShadows.Soft;
                        lt.shadowStrength = 1.0f;
                        lt.shadowResolution = UnityEngine.Rendering.LightShadowResolution.Low;
                        lt.shadowBias = 0.02f;
                        lt.shadowNormalBias = 0.16f;
                        lt.shadowNearPlane = 0.12f;

                        var urpLt = lt.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
                        if (urpLt == null) urpLt = lt.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalLightData>();
                        var so = new SerializedObject(urpLt);
                        var pPipe = so.FindProperty("m_UsePipelineSettings");
                        if (pPipe != null) pPipe.boolValue = false;
                        var pTier = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
                        if (pTier != null) pTier.intValue = UnityEngine.Rendering.Universal.UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;
                        so.ApplyModifiedPropertiesWithoutUndo();
                        EditorUtility.SetDirty(urpLt);
                        EditorUtility.SetDirty(lt);
                    }
                    EditorUtility.SetDirty(lightTr);
                }

                EditorUtility.SetDirty(sconce);
                replaced++;
            }

            return replaced;
        }

        private static void SnapMountOntoWallBehind(Transform sconce)
        {
            // Raycast backward (-sconce.forward) from slightly in front of the sconce to hit the solid wall collider directly behind it
            Vector3 backDir = -sconce.forward;
            Vector3 origin = sconce.position + sconce.forward * 0.25f;
            if (Physics.Raycast(origin, backDir, out RaycastHit hit, 0.85f, ~0, QueryTriggerInteraction.Ignore))
            {
                Vector3 snapped = hit.point;
                snapped.y = sconce.position.y; // preserve exact mounting height
                sconce.position = snapped;
            }
        }

        private static Transform FindChildContaining(Transform root, string partialName)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf(partialName, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;
            }
            return null;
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
