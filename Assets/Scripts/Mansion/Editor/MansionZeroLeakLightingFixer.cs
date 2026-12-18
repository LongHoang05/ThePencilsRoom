using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Eliminates all light bleeding through interior walls and Floor 2 slabs in Assets/Scenes/MansionMap.unity
    /// WITHOUT modifying any PBR textures/materials, PC_RPAsset, or SampleScene.unity:
    /// - Sets TwoSided shadow casting on all structural walls, slabs, ceilings, stairs, and closed doors.
    /// - Converts shadowless omnidirectional room PointLights into downward ceiling SpotLights with Soft Shadows (1 atlas tile each!)
    ///   and room-contained ranges so Floor 1 lights NEVER bleed up into Floor 2 or across walls.
    /// - Removes shadowless SconceAmbientBounce lights and enables tight Soft Shadows on all 9 SconceLights,
    ///   all 8 Moonlight Window Spots, 2 Grand Chandeliers, 3 Banker's Desk Lamps, and Player Flashlight.
    /// - Overrides per-light URP shadow bias (usePipelineSettings = false, bias = 0.02, normalBias = 0.16)
    ///   to prevent peter-panning light leaks at thin 0.24m wall corners.
    /// </summary>
    public static class MansionZeroLeakLightingFixer
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";

        [MenuItem("Tools/The Pencil Room/Fix Realistic Shadows & Stop Light Leaks (MansionMap)")]
        public static void FixZeroLeakRealisticLighting()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi cập nhật hệ thống đổ bóng ánh sáng để lưu scene sạch sẽ.", "OK");
                return;
            }

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 1. Force TwoSided shadow casting on every structural wall, floor slab, ceiling, stair, and door leaf
            int shadowBlockers = EnableTwoSidedWallAndSlabShadows();

            // 2. Remove any shadowless bounce lights that bleed through thin 0.24m walls
            int removedLeakers = RemoveShadowlessBounceLights();

            // 3. Upgrade every Mansion light to realistic, room-contained, zero-leak Soft Shadows
            //    Total shadow tiles across entire 40x30 mansion < 58 (fits cleanly inside existing 2048x2048 URP atlas at 256px/tile!)
            int fixedRoomLights = 0, fixedSconces = 0, fixedWindows = 0, fixedChandeliers = 0, fixedOther = 0;

            var allZones = Object.FindObjectsByType<MansionZoneTrigger>(FindObjectsSortMode.None);
            var allLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);

            foreach (var lt in allLights)
            {
                if (lt == null) continue;
                string n = lt.gameObject.name;
                string parentName = lt.transform.parent != null ? lt.transform.parent.name : "";

                // A) Room Ceiling Lights (Light_F1_*, Light_F2_*) -> Downward Ceiling SpotLights with Soft Shadows!
                if (n.StartsWith("Light_F1_") || n.StartsWith("Light_F2_"))
                {
                    bool isF2 = n.StartsWith("Light_F2_");
                    float floorY = isF2 ? 4.2f : 0.0f;

                    // Keep light safely 25cm below ceiling, pointing STRAIGHT DOWN so zero light ever bleeds up through F2 slab!
                    Vector3 p = lt.transform.position;
                    p.y = floorY + 3.65f;
                    lt.transform.position = p;
                    lt.transform.rotation = Quaternion.Euler(90f, 0f, 0f);

                    // Compute tight range from matching room zone bounds (if found) so light stays inside its room!
                    float tightRange = ComputeRoomContainedRange(lt.transform.position, allZones);

                    lt.type = LightType.Spot;
                    lt.spotAngle = 134f;
                    lt.innerSpotAngle = 56f;
                    lt.range = tightRange;

                    // Balanced atmospheric 1950s tungsten / room mood intensity
                    if (n.Contains("Thí Nghiệm") || n.Contains("Giáo Sư"))
                    {
                        lt.color = new Color(0.95f, 0.34f, 0.24f);
                        lt.intensity = 2.8f;
                    }
                    else if (n.Contains("An Toàn"))
                    {
                        lt.color = new Color(0.58f, 0.90f, 0.66f);
                        lt.intensity = 2.8f;
                    }
                    else if (n.Contains("Đại Sảnh") || n.Contains("Hành Lang Lớn"))
                    {
                        // Atrium & F2 Gallery already have Grand Chandeliers + Sconces -> keep subtle fill only
                        lt.color = new Color(1.0f, 0.78f, 0.48f);
                        lt.intensity = 1.8f;
                    }
                    else
                    {
                        lt.color = new Color(1.0f, 0.78f, 0.48f);
                        lt.intensity = 2.6f;
                    }

                    ConfigureTightUrpSoftShadow(lt, LightShadowResolution.Low, bias: 0.02f, normalBias: 0.16f, nearPlane: 0.22f);
                    EditorUtility.SetDirty(lt.transform);
                    EditorUtility.SetDirty(lt);
                    fixedRoomLights++;
                    continue;
                }

                // B) Wall Sconces (SconceLight) -> Downward Bell-Shade SpotLight with Soft Shadows (blocks bleed behind wall!)
                if (n == "SconceLight" || parentName.StartsWith("Sconce_"))
                {
                    lt.type = LightType.Spot;
                    lt.transform.localRotation = Quaternion.Euler(78f, 0f, 0f); // angled 12 deg outward into corridor
                    lt.spotAngle = 130f;
                    lt.innerSpotAngle = 50f;
                    lt.color = new Color(1.0f, 0.76f, 0.40f);
                    lt.intensity = 4.6f;
                    lt.range = 7.0f;
                    ConfigureTightUrpSoftShadow(lt, LightShadowResolution.Low, bias: 0.02f, normalBias: 0.16f, nearPlane: 0.12f);
                    EditorUtility.SetDirty(lt.transform);
                    EditorUtility.SetDirty(lt);
                    fixedSconces++;
                    continue;
                }

                // C) Moonlight Window Spills -> Crisp Shadow-Casting SpotLights blocked by interior walls & doors!
                if (n == "MoonlightSpill" || parentName.StartsWith("Window_"))
                {
                    lt.type = LightType.Spot;
                    lt.transform.localPosition = new Vector3(0f, 0.22f, 0.38f);
                    lt.transform.localRotation = Quaternion.Euler(26f, 0f, 0f);
                    lt.spotAngle = 76f;
                    lt.innerSpotAngle = 34f;
                    lt.color = new Color(0.48f, 0.68f, 0.96f);
                    lt.intensity = 3.6f;
                    lt.range = 9.0f;
                    ConfigureTightUrpSoftShadow(lt, LightShadowResolution.Low, bias: 0.02f, normalBias: 0.16f, nearPlane: 0.25f);
                    EditorUtility.SetDirty(lt.transform);
                    EditorUtility.SetDirty(lt);
                    fixedWindows++;
                    continue;
                }

                // D) Grand Chandeliers -> Shadow-Casting Point Lights with tight atrium range!
                if (n == "ChandelierLight" || parentName.StartsWith("Chandelier_"))
                {
                    lt.type = LightType.Point;
                    lt.color = new Color(1.0f, 0.76f, 0.42f);
                    bool isF1Grand = parentName.Contains("GrandFoyer");
                    lt.intensity = isF1Grand ? 4.4f : 3.4f;
                    lt.range = isF1Grand ? 11.5f : 10.5f;
                    ConfigureTightUrpSoftShadow(lt, LightShadowResolution.Low, bias: 0.025f, normalBias: 0.18f, nearPlane: 0.25f);
                    EditorUtility.SetDirty(lt);
                    fixedChandeliers++;
                    continue;
                }

                // E) Banker's Green Desk Lamps -> Focused Downward SpotLight with Soft Shadows!
                if (n == "BankerLight" || parentName.StartsWith("Lamp_50s_"))
                {
                    lt.type = LightType.Spot;
                    lt.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    lt.spotAngle = 115f;
                    lt.innerSpotAngle = 45f;
                    lt.range = 3.2f;
                    lt.intensity = 2.6f;
                    ConfigureTightUrpSoftShadow(lt, LightShadowResolution.Low, bias: 0.015f, normalBias: 0.12f, nearPlane: 0.10f);
                    EditorUtility.SetDirty(lt.transform);
                    EditorUtility.SetDirty(lt);
                    fixedOther++;
                    continue;
                }

                // F) Player Flashlight -> Crisp Medium Soft Shadows using pure depth bias (normalBias=0 prevents blackening on double-sided GLBs!)
                if (n == "PlayerFlashlight")
                {
                    ConfigureTightUrpSoftShadow(lt, LightShadowResolution.Medium, bias: 0.055f, normalBias: 0.0f, nearPlane: 0.25f);
                    EditorUtility.SetDirty(lt);
                    fixedOther++;
                    continue;
                }

                // G) Directional Moon Fill -> Ultra-subtle nocturnal tint with soft shadows so it never leaks inside
                if (lt.type == LightType.Directional)
                {
                    lt.intensity = 0.04f;
                    lt.color = new Color(0.55f, 0.66f, 0.86f);
                    lt.shadows = LightShadows.Soft;
                    EditorUtility.SetDirty(lt);
                    fixedOther++;
                }
            }

            // 4. Deepen indoor ambient slightly so unlit rooms feel genuinely dark & scary instead of flatly lit
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.085f, 0.09f, 0.105f);

            // 5. Re-bake Reflection Probes to match the crisp, zero-leak lighting!
            int bakedProbes = ReBakeReflectionProbes();

            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionZeroLeakLightingFixer] DONE! TwoSided blockers={shadowBlockers}, removedBounce={removedLeakers} | " +
                      $"Fixed: {fixedRoomLights} room ceiling spots, {fixedSconces} sconces, {fixedWindows} moonlight windows, " +
                      $"{fixedChandeliers} chandeliers, {fixedOther} other | Baked {bakedProbes} probes.");
        }

        private static int EnableTwoSidedWallAndSlabShadows()
        {
            string[] blockerGroups =
            {
                "Shell_F1", "Walls_F1", "Doors_F1",
                "Shell_F2", "Walls_F2", "Doors_F2",
                "Stairs_Root"
            };

            int count = 0;
            foreach (string grpName in blockerGroups)
            {
                GameObject grp = GameObject.Find(grpName);
                if (grp == null) continue;
                foreach (var mr in grp.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (mr == null) continue;
                    mr.shadowCastingMode = ShadowCastingMode.TwoSided;
                    mr.receiveShadows = true;
                    EditorUtility.SetDirty(mr);
                    count++;
                }
            }
            return count;
        }

        private static int RemoveShadowlessBounceLights()
        {
            int removed = 0;
            var allLights = Object.FindObjectsByType<Light>(FindObjectsSortMode.None);
            foreach (var lt in allLights)
            {
                if (lt != null && lt.gameObject.name == "SconceAmbientBounce")
                {
                    Object.DestroyImmediate(lt.gameObject);
                    removed++;
                }
            }
            return removed;
        }

        private static float ComputeRoomContainedRange(Vector3 lightPos, MansionZoneTrigger[] zones)
        {
            foreach (var z in zones)
            {
                if (z == null) continue;
                var box = z.GetComponent<BoxCollider>();
                if (box == null) continue;
                Bounds b = box.bounds;
                if (b.Contains(new Vector3(lightPos.x, b.center.y, lightPos.z)) &&
                    Mathf.Abs(lightPos.y - b.max.y) < 1.5f)
                {
                    float halfDiag = Mathf.Sqrt(b.extents.x * b.extents.x + b.extents.z * b.extents.z);
                    float diag3D = Mathf.Sqrt(halfDiag * halfDiag + 3.65f * 3.65f);
                    return Mathf.Clamp(diag3D + 0.5f, 5.5f, 9.5f);
                }
            }
            return 7.5f;
        }

        private static void ConfigureTightUrpSoftShadow(
            Light lt,
            LightShadowResolution resolution,
            float bias,
            float normalBias,
            float nearPlane)
        {
            lt.shadows = LightShadows.Soft;
            lt.shadowStrength = 1.0f;
            lt.shadowResolution = resolution;
            lt.shadowBias = bias;
            lt.shadowNormalBias = normalBias;
            lt.shadowNearPlane = nearPlane;

            var urpLight = lt.GetComponent<UniversalAdditionalLightData>();
            if (urpLight == null) urpLight = lt.gameObject.AddComponent<UniversalAdditionalLightData>();
            int tier = resolution == LightShadowResolution.Medium
                ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium
                : UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierLow;

            // In Edit Mode, URP forbids calling the runtime property setter directly -> use SerializedObject cleanly!
            var so = new SerializedObject(urpLight);
            var propUsePipeline = so.FindProperty("m_UsePipelineSettings");
            if (propUsePipeline != null) propUsePipeline.boolValue = false;
            var propTier = so.FindProperty("m_AdditionalLightsShadowResolutionTier");
            if (propTier != null) propTier.intValue = tier;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urpLight);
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
    }
}
