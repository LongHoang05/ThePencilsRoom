using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Applies the 2K Velour Velvet PBR material (double-sided) to Curtain.fbx and antique brass to CurtainTieback.fbx
    /// (which is an ornate horizontal curtain rod with finials), builds clean collider-free prefabs,
    /// and replaces all boxy CurtainL/CurtainR/CurtainRod meshes inside every Window_* of Assets/Scenes/MansionMap.unity.
    /// </summary>
    public static class MansionCurtainReplacer
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string CurtainFbxPath = "Assets/Art/Mansion/Models/Curtains/Curtain.fbx";
        private const string RodFbxPath = "Assets/Art/Mansion/Models/Curtains/CurtainTieback.fbx";
        private const string VelvetMatPath = "Assets/Art/Mansion/M_Mansion_50sCurtain.mat";
        private const string BrassMatPath = "Assets/Art/Mansion/M_Mansion_50sBrass.mat";
        private const string PrefabDir = "Assets/Prefabs/Mansion";
        private const string CurtainPrefabPath = PrefabDir + "/PF_Mansion_Curtain.prefab";
        private const string RodPrefabPath = PrefabDir + "/PF_Mansion_CurtainRod.prefab";

        // Target dimensions matching 1950s Mansion windows (aligned at FloorY + 2.40m, rod at localY +1.34m -> worldY 3.74m)
        private const float CurtainWidth = 0.64f;
        private const float CurtainHeight = 3.66f; // drapes smoothly from rod (3.74m) down to 8cm above floor!
        private const float CurtainDepth = 0.095f;
        private const float RodLength = 3.05f;
        private const float RodDiameter = 0.075f;
        private const float RodLocalY = 1.34f;
        private const float RodLocalZ = 0.215f; // clears FrameBot sill (0.16) & Rosewood wainscoting cleanly!
        private const float CurtainTopOffsetY = 0.038f; // rises slightly above rod shaft top so velvet covers the rod cleanly
        private const float CurtainFrontOffsetZ = 0.068f; // sits cleanly in front of rod shaft so brass never pokes through pleats
        private const float CurtainOffsetX = 1.15f;

        [MenuItem("Tools/The Pencil Room/Apply Velvet & Replace Window Curtains (MansionMap)")]
        public static void ApplyVelvetAndReplaceCurtains()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi thay rèm cửa để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // 1. Configure 2K Velour Velvet material for double-sided cloth rendering (Curtain.fbx is a single-sided pleated sheet)
            Material velvetMat = ConfigureVelvetMaterial();
            Material brassMat = AssetDatabase.LoadAssetAtPath<Material>(BrassMatPath);
            if (velvetMat == null)
            {
                Debug.LogError("[MansionCurtainReplacer] Missing velvet material at " + VelvetMatPath);
                return;
            }
            if (brassMat == null)
                brassMat = velvetMat;

            // 2. Remap materials directly onto BOTH FBX assets so dragging them into any scene already shows the right material!
            RemapFbxMaterial(CurtainFbxPath, velvetMat);
            RemapFbxMaterial(RodFbxPath, brassMat);

            // 3. Build clean normalized collider-free prefabs
            EnsureFolder(PrefabDir);
            GameObject curtainPrefab = BuildCurtainPrefab(velvetMat);
            GameObject rodPrefab = BuildRodPrefab(brassMat);
            if (curtainPrefab == null || rodPrefab == null)
            {
                Debug.LogError("[MansionCurtainReplacer] Failed to build curtain/rod prefabs. Check FBX files.");
                return;
            }

            // 4. Open MansionMap.unity if needed
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 5. Replace curtains & rods on every Window_* in Mansion_1950s_Decor
            int replacedWindows = ReplaceAllWindowCurtains(curtainPrefab, rodPrefab, brassMat);

            // 6. Re-bake Reflection Probes & save scene
            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionCurtainReplacer] DONE! Upgraded {replacedWindows} windows with 3D velvet curtains + ornate brass rods | Baked {bakedProbes} probes.");
        }

        private static Material ConfigureVelvetMaterial()
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(VelvetMatPath);
            if (mat == null) return null;

            // Render both sides of single-sided cloth pleats cleanly in URP Lit
            if (mat.HasProperty("_Cull"))
                mat.SetFloat("_Cull", 0f); // 0 = Off (Both faces)
            if (mat.HasProperty("_DoubleSidedEnable"))
                mat.SetFloat("_DoubleSidedEnable", 1f);

            // Proportional tiling for a 0.64m x 3.66m pleated drape (UV 0..1)
            mat.SetTextureScale("_BaseMap", new Vector2(1.4f, 3.4f));
            mat.SetTextureOffset("_BaseMap", Vector2.zero);
            mat.SetColor("_BaseColor", new Color(0.68f, 0.56f, 0.58f, 1f));
            if (mat.HasProperty("_BumpScale"))
                mat.SetFloat("_BumpScale", 1.25f);

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
            return mat;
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

        private static GameObject BuildCurtainPrefab(Material velvetMat)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(CurtainFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Mansion_Curtain");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            ZeroImportedTranslation(model);
            StripCollidersAndAssignMat(model, velvetMat);

            // Rotate around Y so front normals face +Z (into the room)
            Vector3 front = MeasureAverageNormalXZ(root);
            float yaw = Mathf.Round(Vector3.SignedAngle(front, Vector3.forward, Vector3.up) / 90f) * 90f;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);

            Bounds raw = MeasureVertexBounds(root);
            float sx = CurtainWidth / Mathf.Max(0.01f, raw.size.x);
            float sy = CurtainHeight / Mathf.Max(0.01f, raw.size.y);
            float sz = CurtainDepth / Mathf.Max(0.01f, raw.size.z);
            holder.localScale = new Vector3(sx, sy, sz);

            // Pivot at TOP-CENTER (Y=0 at rod top, hanging down to -CurtainHeight, centered in X & Z)
            Bounds scaled = MeasureVertexBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.max.y, -scaled.center.z);

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CurtainPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildRodPrefab(Material brassMat)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(RodFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Mansion_CurtainRod");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            ZeroImportedTranslation(model);
            StripCollidersAndAssignMat(model, brassMat);

            // Ensure longest horizontal pole axis runs along X
            Bounds raw = MeasureVertexBounds(root);
            if (raw.size.z > raw.size.x && raw.size.z >= raw.size.y)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f);
            else if (raw.size.y > raw.size.x && raw.size.y > raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f);

            Bounds oriented = MeasureVertexBounds(root);
            float sx = RodLength / Mathf.Max(0.01f, oriented.size.x);
            float sy = RodDiameter / Mathf.Max(0.01f, oriented.size.y);
            float sz = RodDiameter / Mathf.Max(0.01f, oriented.size.z);
            holder.localScale = new Vector3(sx, sy, sz);

            Bounds scaled = MeasureVertexBounds(root);
            holder.localPosition = -scaled.center;

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, RodPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static int ReplaceAllWindowCurtains(GameObject curtainPrefab, GameObject rodPrefab, Material brassMat)
        {
            GameObject decor = GameObject.Find("Mansion_1950s_Decor");
            if (decor == null)
            {
                Debug.LogWarning("[MansionCurtainReplacer] Could not find Mansion_1950s_Decor in active scene.");
                return 0;
            }

            int count = 0;
            foreach (Transform win in decor.transform)
            {
                if (win == null || !win.name.StartsWith("Window_")) continue;

                // Remove old boxy CurtainL, CurtainR, CurtainRod (and any previously generated 3D curtain parts)
                for (int i = win.childCount - 1; i >= 0; i--)
                {
                    Transform ch = win.GetChild(i);
                    string cn = ch.name;
                    if (cn == "CurtainL" || cn == "CurtainR" || cn == "CurtainRod" ||
                        cn == "CurtainL_3D" || cn == "CurtainR_3D" || cn == "CurtainRod_3D" ||
                        cn == "RodBracket_L" || cn == "RodBracket_R")
                    {
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    }
                }

                // Compute exact height from curtain top (slightly above rod shaft to conceal it) down to 6cm above floor
                float floorY = win.name.StartsWith("Window_F2_") || win.position.y > 4.0f ? 4.2f : 0.0f;
                float curtainLocalY = RodLocalY + CurtainTopOffsetY;
                float curtainLocalZ = RodLocalZ + CurtainFrontOffsetZ;
                float curtainTopWorldY = win.position.y + curtainLocalY;
                float availableHeight = Mathf.Max(2.2f, (curtainTopWorldY - floorY) - 0.06f);
                float heightScale = availableHeight / CurtainHeight;

                // 1. Ornate Brass Curtain Rod (CurtainTieback.fbx)
                GameObject rod = (GameObject)PrefabUtility.InstantiatePrefab(rodPrefab, win);
                rod.name = "CurtainRod_3D";
                rod.transform.localPosition = new Vector3(0f, RodLocalY, RodLocalZ);
                rod.transform.localRotation = Quaternion.identity;
                rod.transform.localScale = Vector3.one;

                // 2. Two sleek wall-mount brass brackets anchoring the rod back into the wall
                CreateRodBracket("RodBracket_L", win, new Vector3(-1.26f, RodLocalY, (RodLocalZ - 0.06f) * 0.5f), RodLocalZ + 0.06f, brassMat);
                CreateRodBracket("RodBracket_R", win, new Vector3( 1.26f, RodLocalY, (RodLocalZ - 0.06f) * 0.5f), RodLocalZ + 0.06f, brassMat);

                // 3. Left & Right 3D Pleated Velvet Curtains (shifted slightly up & forward to conceal the rod shaft cleanly!)
                GameObject cL = (GameObject)PrefabUtility.InstantiatePrefab(curtainPrefab, win);
                cL.name = "CurtainL_3D";
                cL.transform.localPosition = new Vector3(-CurtainOffsetX, curtainLocalY, curtainLocalZ);
                cL.transform.localRotation = Quaternion.identity;
                cL.transform.localScale = new Vector3(1f, heightScale, 1f);

                GameObject cR = (GameObject)PrefabUtility.InstantiatePrefab(curtainPrefab, win);
                cR.name = "CurtainR_3D";
                cR.transform.localPosition = new Vector3(CurtainOffsetX, curtainLocalY, curtainLocalZ);
                cR.transform.localRotation = Quaternion.identity;
                cR.transform.localScale = new Vector3(1f, heightScale, 1f);

                count++;
            }

            return count;
        }

        private static void CreateRodBracket(string name, Transform parent, Vector3 localPos, float depthZ, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = new Vector3(0.028f, 0.042f, depthZ);
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            MarkStaticVisual(go);
        }

        private static void ZeroImportedTranslation(GameObject fbxInstance)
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
                    float area = Vector3.Cross(t.TransformPoint(verts[i1]) - t.TransformPoint(verts[i0]),
                                               t.TransformPoint(verts[i2]) - t.TransformPoint(verts[i0])).magnitude;
                    Vector3 n = t.TransformDirection((norms[i0] + norms[i1] + norms[i2]) / 3f).normalized;
                    n.y = 0f;
                    sum += n * area;
                }
            }
            return sum.sqrMagnitude < 1e-6f ? Vector3.forward : sum.normalized;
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
