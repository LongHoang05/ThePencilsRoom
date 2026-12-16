using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Normalizes the 3 Dining Room 3D GLB assets (DiningTable_Walnut.glb, DiningChair_Walnut.glb, VintagePersianRug.glb)
    /// into clean prefabs (auto-laying the vertical rug flat on the floor, auto-orienting chair backrests so all 6 chairs
    /// face inward toward the table, scaling table to 0.78m height & chairs to 1.04m height),
    /// removes the old ProBuilder placeholder Dining Table & 10 placeholder chairs in Assets/Scenes/MansionMap.unity,
    /// places the Persian Rug + Walnut Table + 6 Dining Chairs with natural 1950s horror staging,
    /// snaps Key_Mother & Radio_50s_Dining cleanly onto the new tabletop, and rebuilds NavMesh + Reflection Probes.
    /// </summary>
    public static class MansionDiningSetPlacer
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string TableGlbPath = "Assets/Art/Mansion/Models/Dining/DiningTable_Walnut.glb";
        private const string ChairGlbPath = "Assets/Art/Mansion/Models/Dining/DiningChair_Walnut.glb";
        private const string RugGlbPath   = "Assets/Art/Mansion/Models/Dining/VintagePersianRug.glb";
        private const string ClothFbxPath = "Assets/Art/Mansion/Models/Dining/Tablecloth.fbx";

        private const string PrefabDir = "Assets/Prefabs/Mansion";
        private const string TablePrefabPath = PrefabDir + "/PF_Dining_WalnutTable.prefab";
        private const string ChairPrefabPath = PrefabDir + "/PF_Dining_WalnutChair.prefab";
        private const string RugPrefabPath   = PrefabDir + "/PF_Dining_PersianRug.prefab";
        private const string ClothPrefabPath = PrefabDir + "/PF_Dining_Tablecloth.prefab";
        private const string ClothMatPath    = "Assets/Art/Mansion/M_Mansion_DiningTablecloth.mat";
        private const string ClothExtractedTexDir = "Assets/Art/Mansion/Models/Dining/Textures";
        private const string DiningSetRootName = "DiningRoom_CenterSet";
        private const string ClothInstanceName = "Prop_Dining_Tablecloth";

        private const float ClothTopLift = 0.010f; // sits 1cm cleanly over walnut tabletop -> zero Z-fighting!

        // Dining Room floor top Y: F1_Tile_Dining sits at bottom -0.02 + thick 0.025 = +0.005m
        private const float FloorTopY = 0.005f;
        private const float RugThickness = 0.012f;
        private const float RugWidthX = 3.60f;
        private const float RugLengthZ = 4.90f;

        // Grand 6-seater antique walnut table proportions (matches GLB's ~2.32:1 length:width ratio cleanly!)
        private const float TableWidthX = 1.34f;
        private const float TableHeightY = 0.78f;
        private const float TableLengthZ = 3.15f;

        // Authentic 1950s high-back dining chair height (~1.04m tall, seat ~0.46m)
        private const float ChairTargetHeight = 1.04f;

        // Centered cleanly in Dining Room with generous 1.6m..2.1m stealth loop clearance around China Cabinet & Hiding Closet
        private static readonly Vector3 SetCenterXZ = new Vector3(-15.25f, 0f, 0.35f);

        [MenuItem("Tools/The Pencil Room/Replace Dining Table, 6 Chairs & Rug (MansionMap)")]
        public static void ReplaceDiningCenterSet()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi thay bộ bàn ghế & thảm phòng ăn để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EnsureFolder(PrefabDir);

            // 1. Build clean normalized Prefabs from the 3 GLBs
            GameObject rugPrefab   = BuildRugPrefab();
            GameObject tablePrefab = BuildTablePrefab();
            GameObject chairPrefab = BuildChairPrefab();

            if (rugPrefab == null || tablePrefab == null || chairPrefab == null)
            {
                Debug.LogError("[MansionDiningSetPlacer] Missing one or more GLBs! Hãy đợi Unity import xong 3 file .glb trong Assets/Art/Mansion/Models/Dining/ rồi chạy lại.");
                return;
            }

            // 2. Open MansionMap.unity if not active
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 3. Remove old ProBuilder placeholder Dining table & 10 placeholder chairs (+ any previous DiningRoom_CenterSet)
            RemoveOldDiningPlaceholders();

            // 4. Place Persian Rug + Walnut Table + 6 Walnut Chairs cleanly in Dining Room
            Transform propsF1 = GameObject.Find("Props_F1")?.transform ?? GameObject.Find("MansionMap_Root")?.transform;
            Transform setRoot = new GameObject(DiningSetRootName).transform;
            if (propsF1 != null) setRoot.SetParent(propsF1, false);
            setRoot.position = Vector3.zero;

            float rugBottomY = FloorTopY + 0.002f; // 2mm above F1_Tile_Dining top -> zero Z-fighting!
            float furnitureBaseY = rugBottomY + RugThickness - 0.002f; // legs sit solidly onto rug surface!

            // A) Vintage Persian Rug underneath
            GameObject rugInst = (GameObject)PrefabUtility.InstantiatePrefab(rugPrefab, setRoot);
            rugInst.name = "Prop_Dining_PersianRug";
            rugInst.transform.position = new Vector3(SetCenterXZ.x, rugBottomY, SetCenterXZ.z);
            rugInst.transform.rotation = Quaternion.identity;

            // B) Classic Walnut Dining Table centered on the rug (long axis along Z = North-South)
            GameObject tableInst = (GameObject)PrefabUtility.InstantiatePrefab(tablePrefab, setRoot);
            tableInst.name = "Prop_Dining_WalnutTable";
            tableInst.transform.position = new Vector3(SetCenterXZ.x, furnitureBaseY, SetCenterXZ.z);
            tableInst.transform.rotation = Quaternion.identity;

            // C) 6 Dining Chairs (3 on West side facing East +90, 3 on East side facing West -90)
            //    Subtle 1950s horror storytelling: 2 chairs slightly pulled out & angled as if dinner was abandoned!
            float[] zSlots = { -0.96f, 0.00f, +0.96f };
            float baseOffsetX = TableWidthX * 0.5f + 0.22f; // ~0.89m from table center (front of seat tucks gracefully near table edge)

            // West side (3 chairs facing East = +90 deg)
            PlaceChair(chairPrefab, setRoot, "Prop_Dining_ChairW_0",
                new Vector3(SetCenterXZ.x - baseOffsetX, furnitureBaseY, SetCenterXZ.z + zSlots[0]), 90f - 3f);
            PlaceChair(chairPrefab, setRoot, "Prop_Dining_ChairW_1",
                // Pulled slightly back & turned toward the doorway like someone stood up hastily!
                new Vector3(SetCenterXZ.x - (baseOffsetX + 0.24f), furnitureBaseY, SetCenterXZ.z + zSlots[1] + 0.05f), 90f + 18f);
            PlaceChair(chairPrefab, setRoot, "Prop_Dining_ChairW_2",
                new Vector3(SetCenterXZ.x - (baseOffsetX + 0.04f), furnitureBaseY, SetCenterXZ.z + zSlots[2]), 90f + 4f);

            // East side (3 chairs facing West = -90 deg)
            PlaceChair(chairPrefab, setRoot, "Prop_Dining_ChairE_0",
                new Vector3(SetCenterXZ.x + (baseOffsetX + 0.03f), furnitureBaseY, SetCenterXZ.z + zSlots[0]), -90f + 4f);
            PlaceChair(chairPrefab, setRoot, "Prop_Dining_ChairE_1",
                new Vector3(SetCenterXZ.x + baseOffsetX, furnitureBaseY, SetCenterXZ.z + zSlots[1]), -90f - 2f);
            PlaceChair(chairPrefab, setRoot, "Prop_Dining_ChairE_2",
                // Slightly nudged out & angled for lived-in realism
                new Vector3(SetCenterXZ.x + (baseOffsetX + 0.16f), furnitureBaseY, SetCenterXZ.z + zSlots[2] - 0.04f), -90f - 13f);

            // 5. Drape the 3D Tablecloth cleanly onto the exact walnut tabletop!
            float tableTopWorldY = furnitureBaseY + TableHeightY;
            Material clothMat = GetOrCreateAgedTableclothMaterial();
            GameObject clothPrefab = BuildTableclothPrefab(clothMat, TableWidthX, TableLengthZ);
            if (clothPrefab != null)
            {
                PlaceClothOnTable(clothPrefab, setRoot, new Vector3(SetCenterXZ.x, tableTopWorldY + ClothTopLift, SetCenterXZ.z), Quaternion.identity);
            }

            // 6. Snap existing tabletop gameplay items (Key_Mother & Radio_50s_Dining) cleanly ON TOP of the tablecloth!
            SnapTabletopItems(tableTopWorldY + ClothTopLift + 0.005f);

            // 7. Rebuild NavMesh around the new walnut table & 6 chairs
            var navSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
                navSurface.BuildNavMesh();

            // 8. Re-bake Reflection Probes & save scene
            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionDiningSetPlacer] DONE! Placed Persian Rug + Walnut Table + Aged Linen Tablecloth + 6 Walnut Chairs | Snapped Key_Mother & Radio | NavMesh rebuilt | Baked {bakedProbes} probes.");
        }

        /// <summary>
        /// Standalone 1-click tool: drapes Tablecloth.fbx (with aged 1950s linen PBR material) directly onto whichever
        /// Prop_Dining_WalnutTable is currently in MansionMap.unity — preserving any manual chair/table tweaks you made!
        /// </summary>
        [MenuItem("Tools/The Pencil Room/Add Tablecloth to Dining Table (MansionMap)")]
        public static void AddTableclothOnly()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi phủ khăn trải bàn để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EnsureFolder(PrefabDir);

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // Locate existing dining table and measure its exact current world bounds & rotation!
            GameObject tableGo = GameObject.Find("Prop_Dining_WalnutTable") ?? GameObject.Find("Prop_Dining_BanquetTable");
            Vector3 clothTopPos;
            Quaternion tableRot = Quaternion.identity;
            float fitWidthX = TableWidthX;
            float fitLengthZ = TableLengthZ;
            Transform parent = GameObject.Find(DiningSetRootName)?.transform ?? GameObject.Find("Props_F1")?.transform;

            if (tableGo != null)
            {
                Bounds tb = MeasureBounds(tableGo);
                tableRot = tableGo.transform.rotation;
                // Account for rotation when reading local width/length
                bool rotated90 = Mathf.Abs(Mathf.DeltaAngle(tableGo.transform.eulerAngles.y, 90f)) < 45f ||
                                 Mathf.Abs(Mathf.DeltaAngle(tableGo.transform.eulerAngles.y, 270f)) < 45f;
                fitWidthX = rotated90 ? tb.size.z : tb.size.x;
                fitLengthZ = rotated90 ? tb.size.x : tb.size.z;
                clothTopPos = new Vector3(tb.center.x, tb.max.y + ClothTopLift, tb.center.z);
                if (tableGo.transform.parent != null) parent = tableGo.transform.parent;
            }
            else
            {
                clothTopPos = new Vector3(SetCenterXZ.x, FloorTopY + RugThickness + TableHeightY + ClothTopLift, SetCenterXZ.z);
            }

            Material clothMat = GetOrCreateAgedTableclothMaterial();
            GameObject clothPrefab = BuildTableclothPrefab(clothMat, fitWidthX, fitLengthZ);
            if (clothPrefab == null)
            {
                Debug.LogError("[MansionDiningSetPlacer] Failed to load Tablecloth.fbx at " + ClothFbxPath);
                return;
            }

            var oldCloth = GameObject.Find(ClothInstanceName);
            if (oldCloth != null) UnityEngine.Object.DestroyImmediate(oldCloth);

            PlaceClothOnTable(clothPrefab, parent, clothTopPos, tableRot);

            // Lift Key_Mother & Radio_50s_Dining gently so they rest cleanly ON TOP of the tablecloth
            SnapTabletopItemsToTable(clothTopPos.x, clothTopPos.y + 0.005f, clothTopPos.z);

            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionDiningSetPlacer] DONE! Draped aged 1950s Tablecloth ({fitWidthX:F2}x{fitLengthZ:F2}m) at {clothTopPos:F2} | Baked {bakedProbes} probes.");
        }

        private static void PlaceClothOnTable(GameObject clothPrefab, Transform parent, Vector3 topCenterPos, Quaternion rot)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(clothPrefab, parent);
            inst.name = ClothInstanceName;
            inst.transform.position = topCenterPos;
            inst.transform.rotation = rot;
            inst.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(inst);
        }

        private static Material GetOrCreateAgedTableclothMaterial()
        {
            // 1. Configure Tablecloth.fbx with silky-smooth 180-deg normals AND extract the user's EXACT embedded texture!
            EnsureFolder(ClothExtractedTexDir);
            var mi = AssetImporter.GetAtPath(ClothFbxPath) as ModelImporter;
            if (mi != null)
            {
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importAnimation = false;
                mi.addCollider = false;

                // Force silky-smooth Blender "Shade Smooth" cloth normals
                mi.importNormals = ModelImporterNormals.Calculate;
                mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                mi.normalSmoothingAngle = 180f;
                mi.importTangents = ModelImporterTangents.CalculateMikk;

                mi.ExtractTextures(ClothExtractedTexDir);
                mi.SaveAndReimport();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // Find the exact embedded texture extracted from Tablecloth.fbx
            Texture2D originalTex = null;
            string[] texGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { ClothExtractedTexDir });
            foreach (string guid in texGuids)
            {
                string tp = AssetDatabase.GUIDToAssetPath(guid);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(tp);
                if (t != null)
                {
                    originalTex = t;
                    var ti = AssetImporter.GetAtPath(tp) as TextureImporter;
                    if (ti != null)
                    {
                        ti.sRGBTexture = true;
                        ti.anisoLevel = 8;
                        ti.maxTextureSize = 2048;
                        ti.SaveAndReimport();
                    }
                    break;
                }
            }

            // 2. Build clean URP Lit cloth material using 100% the user's exact original texture (Color.white, double-sided!)
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(ClothMatPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, ClothMatPath);
            }
            else if (mat.shader != urpLit)
            {
                mat.shader = urpLit;
            }

            mat.SetTexture("_BaseMap", originalTex);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetTextureScale("_BaseMap", Vector2.one);
            mat.SetTextureOffset("_BaseMap", Vector2.zero);
            mat.SetTexture("_BumpMap", null);
            mat.DisableKeyword("_NORMALMAP");
            mat.SetTexture("_OcclusionMap", null);
            mat.DisableKeyword("_OCCLUSIONMAP");
            mat.SetFloat("_Metallic", 0.0f);
            mat.SetFloat("_Smoothness", 0.12f); // soft natural cloth finish
            if (mat.HasProperty("_Cull"))
                mat.SetFloat("_Cull", 0f); // Double-sided cloth sheet so skirt underside stays visible!

            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();

            // Remap Material.008 inside Tablecloth.fbx to this clean original-texture URP material
            if (mi != null)
            {
                bool remapped = false;
                foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(ClothFbxPath))
                {
                    if (sub is Material sm)
                    {
                        mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), sm.name), mat);
                        remapped = true;
                    }
                }
                if (!remapped)
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Material.008"), mat);
                mi.SaveAndReimport();
            }

            return mat;
        }

        private static GameObject BuildTableclothPrefab(Material clothMat, float tableW, float tableL)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ClothFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_Tablecloth");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            StripColliders(model);

            // Keep user's exact tablecloth texture; disable Cast Shadows on paper-thin cloth so folds never get jagged black self-shadow acne!
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
                for (int i = 0; i < mats.Length; i++) mats[i] = clothMat;
                mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }

            // 1. Ensure longest horizontal axis runs along Z (North-South matching Prop_Dining_WalnutTable!)
            Bounds raw = MeasureBounds(root);
            if (raw.size.x > raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // 2. Fit the flat tabletop area cleanly onto the walnut table while preserving the cloth's natural hanging drop!
            Bounds orientedFull = MeasureBounds(root);
            Bounds topFlat = MeasureTopBandBounds(root, orientedFull, topFraction: 0.05f);
            float flatX = Mathf.Max(0.2f, topFlat.size.x);
            float flatZ = Mathf.Max(0.2f, topFlat.size.z);
            float rawDropY = Mathf.Max(0.1f, orientedFull.size.y);

            float sx = (tableW + 0.03f) / flatX;
            float sz = (tableL + 0.03f) / flatZ;
            // Preserve the FBX's natural hanging fold proportions (clamped so hem never hits the floor at 0.78m!)
            float naturalDrop = Mathf.Clamp(rawDropY * ((sx + sz) * 0.5f), 0.35f, 0.58f);
            float sy = naturalDrop / rawDropY;

            Transform scaleWrap = new GameObject("ScaleWrap").transform;
            scaleWrap.SetParent(root.transform, false);
            holder.SetParent(scaleWrap, true);
            scaleWrap.localScale = new Vector3(sx, sy, sz);

            // 3. Pivot at TOP-CENTER of flat tabletop surface (max.y = 0, centered on topFlat X/Z!)
            Bounds scaledFull = MeasureBounds(root);
            Bounds scaledTop = MeasureTopBandBounds(root, scaledFull, topFraction: 0.05f);
            scaleWrap.localPosition = new Vector3(-scaledTop.center.x, -scaledFull.max.y, -scaledTop.center.z);

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ClothPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Bounds MeasureTopBandBounds(GameObject root, Bounds fullBounds, float topFraction)
        {
            float yCut = fullBounds.max.y - fullBounds.size.y * topFraction;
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
                    if (wp.y >= yCut)
                    {
                        if (!init) { b = new Bounds(wp, Vector3.zero); init = true; }
                        else b.Encapsulate(wp);
                    }
                }
            }
            return init ? b : fullBounds;
        }

        private static void SnapTabletopItemsToTable(float cx, float topY, float cz)
        {
            GameObject keyMother = GameObject.Find("Key_Mother");
            if (keyMother != null)
            {
                Vector3 kp = keyMother.transform.position;
                kp.y = topY + 0.035f;
                keyMother.transform.position = kp;
                EditorUtility.SetDirty(keyMother.transform);
            }

            GameObject radio = GameObject.Find("Radio_50s_Dining");
            if (radio != null)
            {
                Vector3 rp = radio.transform.position;
                rp.y = topY;
                radio.transform.position = rp;
                EditorUtility.SetDirty(radio.transform);
            }
        }

        private static GameObject BuildRugPrefab()
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(RugGlbPath);
            if (glb == null) return null;

            GameObject root = new GameObject("PF_Dining_PersianRug");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            StripColliders(model);

            // VintagePersianRug.glb node 'tham' has +90 deg X rotation in glTF -> rotate -90 deg X to undo it so original top faces +Y UP!
            Bounds raw = MeasureBounds(root);
            if (raw.size.z <= raw.size.x && raw.size.z <= raw.size.y)
            {
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            else if (raw.size.x <= raw.size.y && raw.size.x <= raw.size.z)
            {
                // Thin along X -> lay flat by rotating +90 around Z!
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            // Ensure longer horizontal axis runs along Z (North-South matching dining table)
            Bounds flat = MeasureBounds(root);
            if (flat.size.x > flat.size.z * 1.05f)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f) * holder.localRotation;

            Bounds oriented = MeasureBounds(root);
            float sx = RugWidthX / Mathf.Max(0.01f, oriented.size.x);
            float sy = RugThickness / Mathf.Max(0.002f, oriented.size.y);
            float sz = RugLengthZ / Mathf.Max(0.01f, oriented.size.z);
            // Scale cleanly in root space via a uniform scale wrapper so rotation & non-uniform axis scaling don't skew!
            Transform scaleWrap = new GameObject("ScaleWrap").transform;
            scaleWrap.SetParent(root.transform, false);
            holder.SetParent(scaleWrap, true);
            scaleWrap.localScale = new Vector3(sx, sy, sz);

            // Pivot at bottom-center (min.y = 0, center.x = 0, center.z = 0)
            Bounds scaled = MeasureBounds(root);
            scaleWrap.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            // Flat rug should receive crisp shadows from table & chair legs, never cast floating shadows or block walking
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, RugPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildTablePrefab()
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(TableGlbPath);
            if (glb == null) return null;

            GameObject root = new GameObject("PF_Dining_WalnutTable");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            StripColliders(model);

            // Orient longest horizontal axis along Z (North-South down the Dining Room!)
            Bounds raw = MeasureBounds(root);
            if (raw.size.x > raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f);

            Bounds oriented = MeasureBounds(root);
            Transform scaleWrap = new GameObject("ScaleWrap").transform;
            scaleWrap.SetParent(root.transform, false);
            holder.SetParent(scaleWrap, true);
            scaleWrap.localScale = new Vector3(
                TableWidthX / Mathf.Max(0.01f, oriented.size.x),
                TableHeightY / Mathf.Max(0.01f, oriented.size.y),
                TableLengthZ / Mathf.Max(0.01f, oriented.size.z));

            // Pivot at bottom-center (Y = 0 at feet, tabletop at exact Y = TableHeightY)
            Bounds scaled = MeasureBounds(root);
            scaleWrap.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            // One clean BoxCollider matching exact tabletop bounds (smooth Player movement & clean NavMesh carving!)
            Bounds finalB = MeasureBounds(root);
            var box = root.AddComponent<BoxCollider>();
            box.center = finalB.center;
            box.size = finalB.size;

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TablePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildChairPrefab()
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(ChairGlbPath);
            if (glb == null) return null;

            GameObject root = new GameObject("PF_Dining_WalnutChair");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            StripColliders(model);

            // Auto-detect backrest side (top 35% of vertices) and rotate so SEAT FACES +Z (backrest at -Z)!
            Bounds raw = MeasureBounds(root);
            Vector3 backOffset = MeasureTopBandOffsetXZ(root, raw, topFraction: 0.35f);
            if (backOffset.sqrMagnitude > 1e-5f)
            {
                Vector3 seatForward = (-backOffset).normalized;
                float yaw = Mathf.Round(Vector3.SignedAngle(seatForward, Vector3.forward, Vector3.up) / 90f) * 90f;
                holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            }

            // Uniform scale to authentic 1.04m high-back dining chair height (preserves exact Meshy chair proportions!)
            Bounds oriented = MeasureBounds(root);
            float uniformScale = ChairTargetHeight / Mathf.Max(0.01f, oriented.size.y);
            holder.localScale = Vector3.one * uniformScale;

            // Pivot at bottom-center (Y = 0 at chair legs)
            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            // Compact BoxCollider so Player & Doctor AI don't clip through chairs without blocking walkways
            Bounds finalB = MeasureBounds(root);
            var box = root.AddComponent<BoxCollider>();
            box.center = finalB.center;
            box.size = new Vector3(finalB.size.x * 0.88f, finalB.size.y * 0.92f, finalB.size.z * 0.88f);

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ChairPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void PlaceChair(GameObject chairPrefab, Transform parent, string name, Vector3 pos, float yawDeg)
        {
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab, parent);
            inst.name = name;
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one;
        }

        private static void RemoveOldDiningPlaceholders()
        {
            var oldSet = GameObject.Find(DiningSetRootName);
            if (oldSet != null) UnityEngine.Object.DestroyImmediate(oldSet);

            var oldTable = GameObject.Find("Prop_Dining_BanquetTable");
            if (oldTable != null) UnityEngine.Object.DestroyImmediate(oldTable);

            // Remove all old placeholder chairs (Prop_Dining_ChairW_* and Prop_Dining_ChairE_*)
            var allTransforms = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None);
            for (int i = allTransforms.Length - 1; i >= 0; i--)
            {
                Transform t = allTransforms[i];
                if (t == null) continue;
                string n = t.name;
                if (n.StartsWith("Prop_Dining_ChairW_") || n.StartsWith("Prop_Dining_ChairE_"))
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
        }

        private static void SnapTabletopItems(float tableTopY)
        {
            // Snap Key_Mother cleanly onto the new walnut dining table (near the pulled-out West chair!)
            GameObject keyMother = GameObject.Find("Key_Mother");
            if (keyMother != null)
            {
                keyMother.transform.position = new Vector3(SetCenterXZ.x - 0.18f, tableTopY + 0.04f, SetCenterXZ.z + 0.12f);
                EditorUtility.SetDirty(keyMother.transform);
            }

            // Snap 1950s Vintage Radio cleanly onto the south end of the new walnut table
            GameObject radio = GameObject.Find("Radio_50s_Dining");
            if (radio != null)
            {
                radio.transform.position = new Vector3(SetCenterXZ.x + 0.05f, tableTopY + 0.005f, SetCenterXZ.z - 1.15f);
                EditorUtility.SetDirty(radio.transform);
            }
        }

        private static Vector3 MeasureTopBandOffsetXZ(GameObject root, Bounds fullBounds, float topFraction)
        {
            float yCut = fullBounds.max.y - fullBounds.size.y * topFraction;
            Vector3 sum = Vector3.zero;
            int cnt = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Transform t = mf.transform;
                foreach (var v in m.vertices)
                {
                    Vector3 wp = t.TransformPoint(v);
                    if (wp.y >= yCut)
                    {
                        sum += wp;
                        cnt++;
                    }
                }
            }
            if (cnt == 0) return Vector3.zero;
            Vector3 avg = sum / cnt;
            Vector3 offset = avg - fullBounds.center;
            offset.y = 0f;
            return offset;
        }

        private static void StripColliders(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                UnityEngine.Object.DestroyImmediate(col);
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
