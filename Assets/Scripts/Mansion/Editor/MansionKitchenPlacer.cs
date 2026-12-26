using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Builds deduplicated shared URP materials & interactive 1950s prefabs for all 6 Kitchen Batch 1 GLBs
    /// (CellarHatch, CounterSink, VintageStove, VintageFridge, PantryCloset, ButcherIsland) at true unified
    /// 1:1 mansion proportions (~0.97m matching counter/stove/island height),
    /// stages a tight L-shaped 1950s manor kitchen in Assets/Scenes/MansionMap.unity enriched with existing
    /// Mansion 1950s architectural & tabletop prefabs (Double-Casement Moonlit Window, Brass Wall Sconces,
    /// Prep Sideboard, Serving Trolley, Porcelain Dishes, Wine Bottles, Cutlery, Warm Island Work Light),
    /// upgrades Hide_F1_Kitchen into the 3D animated Pantry Closet, rebuilds NavMesh, and saves the scene.
    /// </summary>
    public static class MansionKitchenPlacer
    {
        private const string ScenePath          = "Assets/Scenes/MansionMap.unity";
        private const string Shared1950sTexDir  = "Assets/Art/Mansion/Models/Dining/Textures/Shared1950s";
        private const string KitchenModelDir    = "Assets/Art/Mansion/Models/Kitchen";
        private const string PrefabDir          = "Assets/Prefabs/Mansion";
        private const string KitchenRootName    = "Kitchen_Batch1Furniture";
        private const float  FloorTopY          = 0.005f;

        // Unified 1:1 Mansion architectural scale (matches Dining Table, Doors 2.45m, Ceilings 3.90m!)
        // Raw Blender models already share exact 0.90m counter height -> 1.08x = unified 0.97m height across Sink, Stove & Island!
        private const float UnifiedKitchenScale = 1.08f;

        // Repacked lean GLB paths (all 15 embedded PNG blobs stripped; geometry/UVs/material names preserved)
        private const string HatchGlbPath       = KitchenModelDir + "/Kitchen_CellarHatch.glb";
        private const string CounterGlbPath     = KitchenModelDir + "/Kitchen_CounterSink.glb";
        private const string StoveGlbPath       = KitchenModelDir + "/Kitchen_VintageStove.glb";
        private const string FridgeGlbPath      = KitchenModelDir + "/Kitchen_VintageFridge.glb";
        private const string PantryGlbPath      = KitchenModelDir + "/Kitchen_PantryCloset.glb";
        private const string ButcherGlbPath     = KitchenModelDir + "/Kitchen_ButcherIsland.glb";

        // Reused existing shared materials (ZERO duplicate textures!)
        private const string DarkWalnutMatPath      = "Assets/Art/Mansion/M_Mansion_DarkWalnut.mat";
        private const string AntiqueBrassMatPath    = "Assets/Art/Mansion/M_Mansion_AntiqueBrass.mat";

        // 4 genuinely unique new textured materials + 3 lightweight untextured materials
        private const string KitchenWalnutMatPath   = "Assets/Art/Mansion/M_Mansion_KitchenDarkWalnut.mat";
        private const string AgedPorcelainMatPath   = "Assets/Art/Mansion/M_Mansion_AgedPorcelain.mat";
        private const string CastIronMatPath        = "Assets/Art/Mansion/M_Mansion_CastIron.mat";
        private const string StoveBurnerMatPath     = "Assets/Art/Mansion/M_Mansion_StoveBurner.mat";
        private const string FridgeInteriorMatPath  = "Assets/Art/Mansion/M_Mansion_FridgeInterior.mat";
        private const string FridgeGasketMatPath    = "Assets/Art/Mansion/M_Mansion_FridgeGasket.mat";
        private const string OvenGlassMatPath       = "Assets/Art/Mansion/M_Mansion_OvenGlass.mat";

        // Output Kitchen Batch 1 Prefabs
        private const string HatchPrefabPath    = PrefabDir + "/PF_Kitchen_CellarHatch.prefab";
        private const string CounterPrefabPath  = PrefabDir + "/PF_Kitchen_CounterSink.prefab";
        private const string StovePrefabPath    = PrefabDir + "/PF_Kitchen_VintageStove.prefab";
        private const string FridgePrefabPath   = PrefabDir + "/PF_Kitchen_VintageFridge.prefab";
        private const string PantryPrefabPath   = PrefabDir + "/PF_Kitchen_PantryCloset.prefab";
        private const string ButcherPrefabPath  = PrefabDir + "/PF_Kitchen_ButcherIsland.prefab";

        // Existing 1950s Mansion Prefabs reused to dress the Kitchen richly with ZERO new textures!
        private const string WindowPrefabPath    = PrefabDir + "/PF_Mansion_WindowDoubleCasement.prefab";
        private const string ChandelierPrefabPath = PrefabDir + "/PF_Mansion_Chandelier.prefab";
        private const string CurtainPrefabPath   = PrefabDir + "/PF_Mansion_Curtain.prefab";
        private const string CurtainRodPath      = PrefabDir + "/PF_Mansion_CurtainRod.prefab";
        private const string SconcePrefabPath    = PrefabDir + "/PF_Mansion_WallSconce.prefab";
        private const string SideboardPrefabPath = PrefabDir + "/PF_Dining_AntiqueSideboard.prefab";
        private const string TrolleyPrefabPath   = PrefabDir + "/PF_Dining_ServingTrolley.prefab";
        private const string ChairPrefabPath     = PrefabDir + "/PF_Dining_WalnutChair.prefab";
        private const string PlatePrefabPath     = PrefabDir + "/PF_Dining_AntiquePlate.prefab";
        private const string TeapotPrefabPath    = PrefabDir + "/PF_Dining_AntiqueTeapot.prefab";
        private const string TeacupPrefabPath    = PrefabDir + "/PF_Dining_AntiqueTeacup.prefab";
        private const string WineBottlePrefab    = PrefabDir + "/PF_Dining_WineBottle.prefab";
        private const string WineGlassPrefab     = PrefabDir + "/PF_Dining_WineGlass.prefab";
        private const string KnifePrefabPath     = PrefabDir + "/PF_Dining_CutleryKnife.prefab";
        private const string SpoonPrefabPath     = PrefabDir + "/PF_Dining_CutlerySpoon.prefab";
        private const string PedestalPrefabPath  = PrefabDir + "/PF_Dining_PedestalStand.prefab";
        private const string DriedVasePrefabPath = PrefabDir + "/PF_Dining_DriedFlowerVase.prefab";
        private const string PersianRugPrefab    = PrefabDir + "/PF_Dining_PersianRug.prefab";

        private struct KitchenMatPalette
        {
            public Material DarkWalnut;       // Reused M_Mansion_DarkWalnut (WALNUT_IMG)
            public Material AntiqueBrass;     // Reused M_Mansion_AntiqueBrass (Text_Dong)
            public Material KitchenWalnut;    // Shared PantryCloset + CellarHatch (Text_DarkWalnut)
            public Material AgedPorcelain;    // Shared Fridge + Stove + CounterSink (Text_AgedPorcelain)
            public Material CastIron;         // Stove Cast Iron (Text_Gang)
            public Material StoveBurner;      // Stove Burner Grate (Text_LoixBep)
            public Material FridgeInterior;   // Solid warm cream enamel
            public Material FridgeGasket;     // Solid dark rubber gasket
            public Material OvenGlass;        // Transparent smoky glass
        }

        [MenuItem("Tools/The Pencil Room/Place Kitchen Batch 1 Furniture (MansionMap)")]
        public static void PlaceKitchenBatch1()
        {
            EnsureFolder(PrefabDir);

            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid() || scene.path != ScenePath)
            {
                if (!File.Exists(ScenePath))
                {
                    Debug.LogError("[MansionKitchenPlacer] Scene not found: " + ScenePath);
                    return;
                }
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 1. Configure extracted unique textures & build/reuse shared materials
            KitchenMatPalette mats = PrepareKitchenMaterials();

            // 2. Build all 6 normalized 1:1 scale prefabs (matching ~0.97m counter/stove/island heights!)
            GameObject hatchPrefab   = BuildCellarHatchPrefab(mats);
            GameObject counterPrefab = BuildCounterSinkPrefab(mats, out int counterDoors, out int counterDrawers, out float counterTopY);
            GameObject stovePrefab   = BuildVintageStovePrefab(mats);
            GameObject fridgePrefab  = BuildVintageFridgePrefab(mats);
            GameObject pantryPrefab  = BuildPantryClosetPrefab(mats);
            GameObject butcherPrefab = BuildButcherIslandPrefab(mats, out int islandDrawers, out float islandTopY);

            AssetDatabase.SaveAssets();

            // 3. Remove old Kitchen ProBuilder blockouts & previous Kitchen_Batch1Furniture
            RemoveOldKitchenPlaceholders();

            Transform propsF1 = GameObject.Find("Props_F1")?.transform;
            if (propsF1 == null) propsF1 = GameObject.Find("MansionMap_Root")?.transform;

            GameObject kitRoot = new GameObject(KitchenRootName);
            if (propsF1 != null) kitRoot.transform.SetParent(propsF1, false);
            kitRoot.transform.localPosition = Vector3.zero;
            kitRoot.transform.localRotation = Quaternion.identity;

            // =========================================================================
            // 4. COHESIVE L-SHAPED 1950s MANOR KITCHEN STAGING (X: -19..-11, Z: 5..14)
            //    Wall faces: West X=-19.00, North Z=14.00, East X=-11.12, South Z=5.12
            //    Doors: South Dining Door X=-15.0 (Z=5.12), East Corridor Door Z=6.0 (X=-11.12)
            //    Player spawn: (-16.5, 0.95, 11.2) facing yaw 145 deg (SE)
            // =========================================================================

            // A) Cellar Hatch in NW corner right behind player spawn (1.23m x 1.35m, opens back toward North wall!)
            PlacePrefab(hatchPrefab, "Prop_Kitchen_CellarHatch", kitRoot.transform,
                new Vector3(-17.70f, FloorTopY, 12.75f), 180f);

            // B) Counter + Porcelain Sink flush against North Wall (Z=13.98), centered under the Moonlit Window!
            //    Width ~1.78m (X = -15.49 .. -13.71), Countertop Y = ~0.97m
            Vector3 counterPos = new Vector3(-14.60f, FloorTopY, 13.98f);
            PlacePrefab(counterPrefab, "Prop_Kitchen_CounterSink", kitRoot.transform, counterPos, 180f);

            // C) 1950s Vintage Fridge tucked cleanly right next to CounterSink on North-East Wall (Z=13.98, X=-12.12), facing South (180)!
            //    Gives >1.05m clear swing arc for the left-hinged fridge door without touching CounterSink or East wall!
            PlacePrefab(fridgePrefab, "Prop_Kitchen_VintageFridge", kitRoot.transform,
                new Vector3(-12.12f, FloorTopY, 13.98f), 180f);

            // D) 1950s Vintage Stove flush against East Wall (X=-11.14) at Z=11.05, facing West (-90) — right near Fridge & Island!
            PlacePrefab(stovePrefab, "Prop_Kitchen_VintageStove", kitRoot.transform,
                new Vector3(-11.14f, FloorTopY, 11.05f), -90f);

            // E) Heavy Walnut Butcher Island centered in the workspace (X=-14.65, Z=10.25), drawers facing South (180)
            //    Tabletop Y = ~0.97m (exact height match with CounterSink & VintageStove!), 1.8m..2.5m stealth loops around it!
            Vector3 islandPos = new Vector3(-14.65f, FloorTopY, 10.25f);
            PlacePrefab(butcherPrefab, "Prop_Kitchen_ButcherIsland", kitRoot.transform, islandPos, 180f);

            // F) Upgrade Hide_F1_Kitchen in Gameplay_Interactables into our 3D interactive Pantry Closet!
            //    Flush against West Wall (X=-18.98) at Z=9.20, facing East (+90)
            UpgradeKitchenHidingCloset(pantryPrefab, new Vector3(-18.98f, FloorTopY, 9.20f), 90f);

            // G) Snap Doc_01_HatchWarning cleanly onto the Butcher Island as a realistic paper sheet!
            SnapKitchenDocument(islandPos, islandTopY);

            // =========================================================================
            // 5. ARCHITECTURAL DRESSING, LIGHTING & REUSED 1950s PROPS (Eliminates emptiness!)
            // =========================================================================
            int decorCount = FurnishKitchenAtmosphereAndProps(kitRoot.transform, mats, counterPos, counterTopY, islandPos, islandTopY);

            // 6. Rebuild NavMeshSurface (skip forced .exr ReflectionProbe overwrite to avoid Windows file-lock dialogs)
            int navCount = RebuildNavMeshes();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log(
                $"[MansionKitchenPlacer] DONE! Placed all 6 Kitchen Batch 1 models at unified 1:1 scale ({UnifiedKitchenScale:F2}x) + {decorCount} atmosphere/prop items:\n" +
                $"  • CounterSink ({counterDoors} doors, {counterDrawers} drawers, counterY={counterTopY:F2}m), ButcherIsland ({islandDrawers} drawers, topY={islandTopY:F2}m),\n" +
                $"  • VintageStove (drop-down oven + smoky glass), VintageFridge (warm enamel + flickering interior bulb),\n" +
                $"  • PantryCloset (Hide_F1_Kitchen w/ dual animated doors), CellarHatch (interactive lid),\n" +
                $"  • Added North Moonlit Window, 3 Brass Wall Sconces, Warm Island Work Light, Prep Sideboard, Serving Trolley & kitchen dishes.\n" +
                $"  • Rebuilt {navCount} NavMeshSurface(s).");
        }

        // =========================================================================
        // 1. SHARED MATERIALS & TEXTURE IMPORT CONFIG
        // =========================================================================

        private static KitchenMatPalette PrepareKitchenMaterials()
        {
            ConfigureTexture(Shared1950sTexDir + "/Text_DarkWalnut.png");
            ConfigureTexture(Shared1950sTexDir + "/Text_AgedPorcelain.png");
            ConfigureTexture(Shared1950sTexDir + "/Text_Gang.png");
            ConfigureTexture(Shared1950sTexDir + "/Text_LoixBep.png");

            Texture2D darkWalnutTex = AssetDatabase.LoadAssetAtPath<Texture2D>(Shared1950sTexDir + "/Text_DarkWalnut.png");
            Texture2D porcelainTex  = AssetDatabase.LoadAssetAtPath<Texture2D>(Shared1950sTexDir + "/Text_AgedPorcelain.png");
            Texture2D castIronTex   = AssetDatabase.LoadAssetAtPath<Texture2D>(Shared1950sTexDir + "/Text_Gang.png");
            Texture2D burnerTex     = AssetDatabase.LoadAssetAtPath<Texture2D>(Shared1950sTexDir + "/Text_LoixBep.png");

            var p = new KitchenMatPalette
            {
                DarkWalnut     = AssetDatabase.LoadAssetAtPath<Material>(DarkWalnutMatPath),
                AntiqueBrass   = AssetDatabase.LoadAssetAtPath<Material>(AntiqueBrassMatPath),
                KitchenWalnut  = CreateOrUpdateLitMat(KitchenWalnutMatPath, darkWalnutTex, new Color(0.86f, 0.80f, 0.74f, 1f), 0.0f, 0.34f),
                // Warm vintage 1950s cream porcelain enamel (lower smoothness 0.46 so it never looks like chrome in dark rooms!)
                AgedPorcelain  = CreateOrUpdateLitMat(AgedPorcelainMatPath, porcelainTex,  new Color(0.96f, 0.92f, 0.84f, 1f), 0.0f, 0.46f),
                CastIron       = CreateOrUpdateLitMat(CastIronMatPath,      castIronTex,   new Color(0.84f, 0.84f, 0.86f, 1f), 0.65f, 0.32f),
                StoveBurner    = CreateOrUpdateLitMat(StoveBurnerMatPath,   burnerTex,     new Color(0.80f, 0.78f, 0.76f, 1f), 0.45f, 0.34f),
                FridgeInterior = CreateOrUpdateLitMat(FridgeInteriorMatPath, null, new Color(0.88f, 0.85f, 0.80f, 1f), 0.0f, 0.50f),
                FridgeGasket   = CreateOrUpdateLitMat(FridgeGasketMatPath,   null, new Color(0.18f, 0.17f, 0.16f, 1f), 0.0f, 0.24f),
                OvenGlass      = CreateOrUpdateSmokyGlassMat(OvenGlassMatPath)
            };

            return p;
        }

        private static void ConfigureTexture(string assetPath)
        {
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti == null) return;
            bool dirty = false;
            if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; dirty = true; }
            if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }

        private static Material CreateOrUpdateLitMat(string path, Texture2D baseTex, Color tint, float metallic, float smoothness)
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

            if (baseTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", baseTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", baseTex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Glossiness")) mat.SetFloat("_Glossiness", smoothness);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateSmokyGlassMat(string path)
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

            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            mat.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            mat.SetFloat("_ZWrite", 0f);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;

            Color smoky = new Color(0.08f, 0.09f, 0.10f, 0.54f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", smoky);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", smoky);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.08f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.88f);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void BindSharedMaterials(GameObject model, KitchenMatPalette mats, bool useKitchenDarkWalnut)
        {
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var arr = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < arr.Length; i++)
                {
                    string mn = arr[i] != null ? arr[i].name.ToLowerInvariant() : "";
                    Material target = null;
                    if (mn.Contains("brass") || mn.Contains("hardware"))
                        target = mats.AntiqueBrass;
                    else if (mn.Contains("walnut"))
                        target = useKitchenDarkWalnut ? mats.KitchenWalnut : mats.DarkWalnut;
                    else if (mn.Contains("porcelain"))
                        target = mats.AgedPorcelain;
                    else if (mn.Contains("castiron") || mn.Contains("gang"))
                        target = mats.CastIron;
                    else if (mn == "t_ll" || mn.Contains("burner") || mn.Contains("loix"))
                        target = mats.StoveBurner;
                    else if (mn.Contains("interior"))
                        target = mats.FridgeInterior;
                    else if (mn.Contains("gasket"))
                        target = mats.FridgeGasket;
                    else if (mn.Contains("ovenglass") || mn.Contains("glass"))
                        target = mats.OvenGlass;

                    if (target != null && arr[i] != target)
                    {
                        arr[i] = target;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = arr;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }
        }

        // =========================================================================
        // 2. PREFAB BUILDERS (TRUE UNIFIED 1:1 PROPORTIONS)
        // =========================================================================

        private static GameObject InstantiateModel(string glbPath, string prefabName, out GameObject root, out Transform holder)
        {
            root = new GameObject(prefabName);
            holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(glbPath);
            if (asset == null)
            {
                Debug.LogError("[MansionKitchenPlacer] Missing GLB asset: " + glbPath);
                return null;
            }

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(asset);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            StripColliders(model);
            return model;
        }

        private static GameObject BuildCellarHatchPrefab(KitchenMatPalette mats)
        {
            GameObject model = InstantiateModel(HatchGlbPath, "PF_Kitchen_CellarHatch", out GameObject root, out Transform holder);
            if (model == null) { Object.DestroyImmediate(root); return null; }

            BindSharedMaterials(model, mats, useKitchenDarkWalnut: true);

            Transform lid = FindChildContaining(model.transform, "Lid");
            Transform frame = FindChildContaining(model.transform, "Frame");

            Bounds raw = MeasureBounds(root);
            if (raw.size.z < raw.size.y && raw.size.z < raw.size.x)
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            else if (raw.size.x < raw.size.y && raw.size.x < raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f);

            if (lid != null && frame != null)
            {
                Bounds lb = MeasureSubtreeBounds(lid);
                Bounds fb = MeasureSubtreeBounds(frame);
                if (lb.center.y < fb.center.y - 0.01f)
                    holder.localRotation = Quaternion.Euler(180f, 0f, 0f) * holder.localRotation;
            }

            // Realistic cellar hatch ~1.25m x 1.37m (comfortable climb-out opening!)
            holder.localScale = Vector3.one * 1.24f;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            MarkStaticVisual(holder.gameObject);

            if (lid != null)
            {
                Bounds lb = MeasureSubtreeBounds(lid);
                GameObject piv = new GameObject("Pivot_CellarHatch_Lid");
                piv.transform.SetParent(root.transform, false);
                Vector3 hPos = root.transform.InverseTransformPoint(lid.position);
                piv.transform.localPosition = hPos;
                piv.transform.localRotation = Quaternion.identity;
                lid.SetParent(piv.transform, true);
                ClearStaticFlagsRecursive(piv);

                var col = piv.AddComponent<BoxCollider>();
                col.center = lb.center - hPos;
                col.size = new Vector3(Mathf.Max(0.2f, lb.size.x), Mathf.Max(0.06f, lb.size.y), Mathf.Max(0.2f, lb.size.z));

                var part = piv.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Nắp Hầm";
                part.Kind = MansionCabinetPartKind.HingedLidX;
                part.MovingPivot = piv.transform;
                part.SwingAngleDeg = -78f;
                part.MoveSpeed = 5.5f;
                part.InitialOpenFraction = 0.14f;
            }

            Bounds finalB = MeasureBounds(root);
            var baseCol = root.AddComponent<BoxCollider>();
            baseCol.center = new Vector3(finalB.center.x, finalB.min.y + 0.03f, finalB.center.z);
            baseCol.size = new Vector3(finalB.size.x, 0.06f, finalB.size.z);

            return SaveAndDestroy(root, HatchPrefabPath);
        }

        private static GameObject BuildCounterSinkPrefab(KitchenMatPalette mats, out int doorCount, out int drawerCount, out float topY)
        {
            doorCount = 0; drawerCount = 0; topY = 0.97f;
            GameObject model = InstantiateModel(CounterGlbPath, "PF_Kitchen_CounterSink", out GameObject root, out Transform holder);
            if (model == null) { Object.DestroyImmediate(root); return null; }

            BindSharedMaterials(model, mats, useKitchenDarkWalnut: false);

            var doors = FindChildrenContaining(model.transform, "Door");
            var drawers = FindChildrenContaining(model.transform, "Drawer");
            Transform body = FindChildContaining(model.transform, "Body");

            var frontParts = new List<Transform>();
            frontParts.AddRange(doors);
            frontParts.AddRange(drawers);
            OrientFrontToPlusZ(root, holder, frontParts, body);

            // TRUE 1:1 unified mansion scale (1.08x -> 1.78m W, 0.97m counter height, 1.30m faucet top!)
            holder.localScale = Vector3.one * UnifiedKitchenScale;

            // BACK-BOTTOM-CENTER pivot (Y=0, min.z=0 flush against North wall!)
            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.min.z);

            Bounds fullB = MeasureBounds(root);
            // Raw Blender counter surface is 0.90m (while arched faucet reaches 1.205m -> 0.90 / 1.205 = 0.747)
            topY = fullB.size.y * 0.747f;
            MarkStaticVisual(holder.gameObject);

            foreach (var d in doors)
            {
                Bounds db = MeasureSubtreeBounds(d);
                if (db.size.sqrMagnitude < 1e-6f) continue;

                bool hingeOnPlusX = DetectHingeOnPlusX(root.transform, d, db);
                float swingDeg = hingeOnPlusX ? 98f : -98f;

                GameObject piv = new GameObject("Pivot_" + d.name);
                piv.transform.SetParent(root.transform, false);
                Vector3 hPos = root.transform.InverseTransformPoint(d.position);
                piv.transform.localPosition = hPos;
                piv.transform.localRotation = Quaternion.identity;
                d.SetParent(piv.transform, true);
                ClearStaticFlagsRecursive(piv);

                var col = piv.AddComponent<BoxCollider>();
                col.center = db.center - hPos;
                col.size = new Vector3(Mathf.Max(0.05f, db.size.x), Mathf.Max(0.05f, db.size.y), Mathf.Max(0.045f, db.size.z));

                var part = piv.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Cánh Tủ Bếp";
                part.Kind = MansionCabinetPartKind.HingedDoor;
                part.MovingPivot = piv.transform;
                part.SwingAngleDeg = swingDeg;
                part.MoveSpeed = 7.5f;
                doorCount++;
            }

            foreach (var dr in drawers)
            {
                Bounds db = MeasureSubtreeBounds(dr);
                if (db.size.sqrMagnitude < 1e-6f) continue;

                GameObject piv = new GameObject("Pivot_" + dr.name);
                piv.transform.SetParent(root.transform, false);
                piv.transform.localPosition = db.center;
                piv.transform.localRotation = Quaternion.identity;
                dr.SetParent(piv.transform, true);
                ClearStaticFlagsRecursive(piv);

                var col = piv.AddComponent<BoxCollider>();
                float frontFaceDepth = 0.055f;
                col.center = new Vector3(0f, 0f, db.extents.z - frontFaceDepth * 0.45f);
                col.size = new Vector3(Mathf.Max(0.08f, db.size.x), Mathf.Max(0.06f, db.size.y), frontFaceDepth);

                var part = piv.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Ngăn Kéo Bếp";
                part.Kind = MansionCabinetPartKind.SlidingDrawer;
                part.MovingPivot = piv.transform;
                part.SlideDistance = Mathf.Clamp(fullB.size.z * 0.56f, 0.28f, 0.40f);
                part.MoveSpeed = 8.5f;
                if (dr.name.Contains("02")) part.InitialOpenFraction = 0.12f;
                drawerCount++;
            }

            GameObject colGo = new GameObject("CounterBodyColliders");
            colGo.transform.SetParent(root.transform, false);

            AddBoxCol(colGo, new Vector3(fullB.center.x, topY - 0.03f, fullB.center.z),
                             new Vector3(fullB.size.x, 0.06f, fullB.size.z));

            float backDepth = Mathf.Max(0.24f, fullB.size.z * 0.62f);
            AddBoxCol(colGo, new Vector3(fullB.center.x, topY * 0.5f, fullB.min.z + backDepth * 0.5f),
                             new Vector3(fullB.size.x * 0.98f, topY, backDepth));

            return SaveAndDestroy(root, CounterPrefabPath);
        }

        private static GameObject BuildVintageStovePrefab(KitchenMatPalette mats)
        {
            GameObject model = InstantiateModel(StoveGlbPath, "PF_Kitchen_VintageStove", out GameObject root, out Transform holder);
            if (model == null) { Object.DestroyImmediate(root); return null; }

            BindSharedMaterials(model, mats, useKitchenDarkWalnut: false);

            Transform ovenDoor = FindChildContaining(model.transform, "OvenDoor");
            var knobs = FindChildrenContaining(model.transform, "Knob");
            Transform body = FindChildContaining(model.transform, "VintageStove_Body");

            var frontParts = new List<Transform>();
            if (ovenDoor != null) frontParts.Add(ovenDoor);
            frontParts.AddRange(knobs);
            OrientFrontToPlusZ(root, holder, frontParts, body);

            // TRUE 1:1 unified mansion scale (1.08x -> 1.04m W, ~0.97m cooking top, 1.22m backsplash!)
            holder.localScale = Vector3.one * UnifiedKitchenScale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.min.z);

            Bounds fullB = MeasureBounds(root);
            MarkStaticVisual(holder.gameObject);

            if (ovenDoor != null)
            {
                Bounds ob = MeasureSubtreeBounds(ovenDoor);
                GameObject piv = new GameObject("Pivot_VintageStove_OvenDoor");
                piv.transform.SetParent(root.transform, false);
                Vector3 hPos = root.transform.InverseTransformPoint(ovenDoor.position);
                piv.transform.localPosition = hPos;
                piv.transform.localRotation = Quaternion.identity;
                ovenDoor.SetParent(piv.transform, true);
                ClearStaticFlagsRecursive(piv);

                var col = piv.AddComponent<BoxCollider>();
                col.center = ob.center - hPos;
                col.size = new Vector3(Mathf.Max(0.10f, ob.size.x), Mathf.Max(0.10f, ob.size.y), Mathf.Max(0.05f, ob.size.z));

                var part = piv.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Cửa Lò Nướng";
                part.Kind = MansionCabinetPartKind.HingedLidX;
                part.MovingPivot = piv.transform;
                part.SwingAngleDeg = 80f;
                part.MoveSpeed = 6.5f;
            }

            GameObject colGo = new GameObject("StoveBodyCollider");
            colGo.transform.SetParent(root.transform, false);
            float bodyDepth = Mathf.Max(0.28f, fullB.size.z * 0.80f);
            AddBoxCol(colGo, new Vector3(fullB.center.x, fullB.center.y, fullB.min.z + bodyDepth * 0.5f),
                             new Vector3(fullB.size.x, fullB.size.y, bodyDepth));

            return SaveAndDestroy(root, StovePrefabPath);
        }

        private static GameObject BuildVintageFridgePrefab(KitchenMatPalette mats)
        {
            GameObject model = InstantiateModel(FridgeGlbPath, "PF_Kitchen_VintageFridge", out GameObject root, out Transform holder);
            if (model == null) { Object.DestroyImmediate(root); return null; }

            BindSharedMaterials(model, mats, useKitchenDarkWalnut: false);

            Transform door = FindChildContaining(model.transform, "Door");
            Transform body = FindChildContaining(model.transform, "VintageFridge_Body");
            if (door != null)
                OrientFrontToPlusZ(root, holder, new List<Transform> { door }, body);

            // Tall grand 1950s fridge (1.14x -> 0.98m W x 1.85m H x 0.99m D!)
            holder.localScale = Vector3.one * 1.14f;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.min.z);

            Bounds fullB = MeasureBounds(root);
            MarkStaticVisual(holder.gameObject);

            // Warm 1950s tungsten bulb positioned right under the top-left interior lamp housing (no white blowout!)
            GameObject lightGo = new GameObject("Fridge_InteriorLight");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(fullB.center.x + 0.16f, fullB.min.y + fullB.size.y * 0.85f, fullB.center.z + 0.06f);
            var ptLight = lightGo.AddComponent<Light>();
            ptLight.type = LightType.Point;
            ptLight.color = new Color(1.00f, 0.84f, 0.56f);
            ptLight.intensity = 0.92f;
            ptLight.range = 2.8f;
            ptLight.shadows = LightShadows.None;
            ptLight.enabled = false;

            if (door != null)
            {
                Bounds db = MeasureSubtreeBounds(door);
                bool hingeOnPlusX = DetectHingeOnPlusX(root.transform, door, db);
                float swingDeg = hingeOnPlusX ? 100f : -100f;

                // Use the EXACT Blender hinge pivot directly (door.position sits dead-center on the brass hinge pins — ZERO detachment gap!)
                GameObject piv = new GameObject("Pivot_VintageFridge_Door");
                piv.transform.SetParent(root.transform, false);
                Vector3 hPos = root.transform.InverseTransformPoint(door.position);
                piv.transform.localPosition = hPos;
                piv.transform.localRotation = Quaternion.identity;
                door.SetParent(piv.transform, true);
                ClearStaticFlagsRecursive(piv);

                var col = piv.AddComponent<BoxCollider>();
                col.center = db.center - hPos;
                col.size = new Vector3(Mathf.Max(0.12f, db.size.x), Mathf.Max(0.20f, db.size.y), Mathf.Max(0.07f, db.size.z));

                var part = piv.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Tủ Lạnh Cổ";
                part.Kind = MansionCabinetPartKind.HingedDoor;
                part.MovingPivot = piv.transform;
                part.SwingAngleDeg = swingDeg;
                part.MoveSpeed = 6.2f;
                part.InteriorLight = ptLight;
                part.InteriorLightIntensity = 0.92f;
                part.FlickerInteriorLight = true;
            }

            // Wire the internal Freezer Compartment Door (VintageFridge_Body.001) on its EXACT Blender hinge pivot!
            Transform freezerDoor = FindChildContaining(model.transform, "VintageFridge_Body.001");
            if (freezerDoor != null)
            {
                Bounds fb = MeasureSubtreeBounds(freezerDoor);
                bool fHingePlusX = DetectHingeOnPlusX(root.transform, freezerDoor, fb);
                float fSwingDeg = fHingePlusX ? 96f : -96f;

                GameObject fpiv = new GameObject("Pivot_VintageFridge_FreezerDoor");
                fpiv.transform.SetParent(root.transform, false);
                Vector3 fhPos = root.transform.InverseTransformPoint(freezerDoor.position);
                fpiv.transform.localPosition = fhPos;
                fpiv.transform.localRotation = Quaternion.identity;
                freezerDoor.SetParent(fpiv.transform, true);
                ClearStaticFlagsRecursive(fpiv);

                var fcol = fpiv.AddComponent<BoxCollider>();
                fcol.center = fb.center - fhPos;
                fcol.size = new Vector3(Mathf.Max(0.08f, fb.size.x), Mathf.Max(0.08f, fb.size.y), Mathf.Max(0.04f, fb.size.z));

                var fpart = fpiv.AddComponent<MansionCabinetPart>();
                fpart.PartLabel = "Cửa Ngăn Đá";
                fpart.Kind = MansionCabinetPartKind.HingedDoor;
                fpart.MovingPivot = fpiv.transform;
                fpart.SwingAngleDeg = fSwingDeg;
                fpart.MoveSpeed = 7.5f;
            }

            GameObject colGo = new GameObject("FridgeShellColliders");
            colGo.transform.SetParent(root.transform, false);
            float wallT = 0.08f;
            float shellDepth = Mathf.Max(0.25f, fullB.size.z * 0.78f);

            AddBoxCol(colGo, new Vector3(fullB.center.x, fullB.center.y, fullB.min.z + wallT * 0.5f),
                             new Vector3(fullB.size.x, fullB.size.y, wallT));
            AddBoxCol(colGo, new Vector3(fullB.min.x + wallT * 0.5f, fullB.center.y, fullB.min.z + shellDepth * 0.5f),
                             new Vector3(wallT, fullB.size.y, shellDepth));
            AddBoxCol(colGo, new Vector3(fullB.max.x - wallT * 0.5f, fullB.center.y, fullB.min.z + shellDepth * 0.5f),
                             new Vector3(wallT, fullB.size.y, shellDepth));
            AddBoxCol(colGo, new Vector3(fullB.center.x, fullB.max.y - wallT * 0.5f, fullB.min.z + shellDepth * 0.5f),
                             new Vector3(fullB.size.x, wallT, shellDepth));

            return SaveAndDestroy(root, FridgePrefabPath);
        }

        private static GameObject BuildPantryClosetPrefab(KitchenMatPalette mats)
        {
            GameObject model = InstantiateModel(PantryGlbPath, "PF_Kitchen_PantryCloset", out GameObject root, out Transform holder);
            if (model == null) { Object.DestroyImmediate(root); return null; }

            BindSharedMaterials(model, mats, useKitchenDarkWalnut: true);

            Transform doorL = FindChildContaining(model.transform, "Door_Left");
            Transform doorR = FindChildContaining(model.transform, "Door_Right");
            Transform body = FindChildContaining(model.transform, "Body");

            var doors = new List<Transform>();
            if (doorL != null) doors.Add(doorL);
            if (doorR != null) doors.Add(doorR);
            OrientFrontToPlusZ(root, holder, doors, body);

            // Tall 2.38m hiding pantry closet (1.08x uniform mansion scale!)
            holder.localScale = Vector3.one * UnifiedKitchenScale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.min.z);

            Bounds fullB = MeasureBounds(root);
            MarkStaticVisual(holder.gameObject);

            Transform leftPiv = CreateHingePivotForDoor(root.transform, doorL, "Pivot_PantryDoor_Left", out float leftSwing);
            Transform rightPiv = CreateHingePivotForDoor(root.transform, doorR, "Pivot_PantryDoor_Right", out float rightSwing);

            GameObject colGo = new GameObject("PantryShellColliders");
            colGo.transform.SetParent(root.transform, false);
            float wallT = 0.07f;
            float depth = fullB.size.z;
            AddBoxCol(colGo, new Vector3(fullB.center.x, fullB.center.y, fullB.min.z + wallT * 0.5f),
                             new Vector3(fullB.size.x, fullB.size.y, wallT));
            AddBoxCol(colGo, new Vector3(fullB.min.x + wallT * 0.5f, fullB.center.y, fullB.center.z),
                             new Vector3(wallT, fullB.size.y, depth));
            AddBoxCol(colGo, new Vector3(fullB.max.x - wallT * 0.5f, fullB.center.y, fullB.center.z),
                             new Vector3(wallT, fullB.size.y, depth));
            AddBoxCol(colGo, new Vector3(fullB.center.x, fullB.max.y - wallT * 0.5f, fullB.center.z),
                             new Vector3(fullB.size.x, wallT, depth));

            var interactCol = root.AddComponent<BoxCollider>();
            interactCol.center = new Vector3(fullB.center.x, fullB.center.y, fullB.max.z - 0.04f);
            interactCol.size   = new Vector3(fullB.size.x * 0.94f, fullB.size.y * 0.92f, 0.14f);
            interactCol.isTrigger = false;

            GameObject hidePt = new GameObject("HidePoint");
            hidePt.transform.SetParent(root.transform, false);
            hidePt.transform.localPosition = new Vector3(0f, 0.05f, fullB.center.z + 0.02f);
            hidePt.transform.localRotation = Quaternion.identity;

            GameObject exitPt = new GameObject("ExitPoint");
            exitPt.transform.SetParent(root.transform, false);
            exitPt.transform.localPosition = new Vector3(0f, 0.05f, fullB.max.z + 0.72f);
            exitPt.transform.localRotation = Quaternion.identity;

            var spot = root.AddComponent<MansionHidingSpot>();
            spot.SpotLabel = "Tủ Đồ Khô";
            spot.HidePoint = hidePt.transform;
            spot.ExitPoint = exitPt.transform;
            spot.InspectStandPoint = exitPt.transform;
            spot.LookTarget = hidePt.transform;
            spot.LeftDoorPivot = leftPiv;
            spot.RightDoorPivot = rightPiv;
            spot.LeftDoorSwingDeg = leftSwing;
            spot.RightDoorSwingDeg = rightSwing;
            spot.OccupiedPeekFraction = 0.14f;

            return SaveAndDestroy(root, PantryPrefabPath);
        }

        private static GameObject BuildButcherIslandPrefab(KitchenMatPalette mats, out int drawerCount, out float topY)
        {
            drawerCount = 0; topY = 0.97f;
            GameObject model = InstantiateModel(ButcherGlbPath, "PF_Kitchen_ButcherIsland", out GameObject root, out Transform holder);
            if (model == null) { Object.DestroyImmediate(root); return null; }

            BindSharedMaterials(model, mats, useKitchenDarkWalnut: false);

            var drawers = FindChildrenContaining(model.transform, "Drawer");
            Transform body = FindChildContaining(model.transform, "Body");
            OrientFrontToPlusZ(root, holder, drawers, body);

            // TRUE 1:1 unified mansion scale (1.08x -> 1.60m W x 0.97m H x 0.86m D — exact match to CounterSink & Stove!)
            holder.localScale = Vector3.one * UnifiedKitchenScale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            Bounds fullB = MeasureBounds(root);
            topY = fullB.max.y;
            MarkStaticVisual(holder.gameObject);

            foreach (var dr in drawers)
            {
                Bounds db = MeasureSubtreeBounds(dr);
                if (db.size.sqrMagnitude < 1e-6f) continue;

                GameObject piv = new GameObject("Pivot_" + dr.name);
                piv.transform.SetParent(root.transform, false);
                piv.transform.localPosition = db.center;
                piv.transform.localRotation = Quaternion.identity;
                dr.SetParent(piv.transform, true);
                ClearStaticFlagsRecursive(piv);

                var col = piv.AddComponent<BoxCollider>();
                float frontFaceDepth = 0.055f;
                col.center = new Vector3(0f, 0f, db.extents.z - frontFaceDepth * 0.45f);
                col.size = new Vector3(Mathf.Max(0.08f, db.size.x), Mathf.Max(0.06f, db.size.y), frontFaceDepth);

                var part = piv.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Ngăn Kéo Bàn Đảo";
                part.Kind = MansionCabinetPartKind.SlidingDrawer;
                part.MovingPivot = piv.transform;
                part.SlideDistance = Mathf.Clamp(fullB.size.z * 0.45f, 0.24f, 0.36f);
                part.MoveSpeed = 8.5f;
                drawerCount++;
            }

            GameObject colGo = new GameObject("IslandBodyColliders");
            colGo.transform.SetParent(root.transform, false);

            AddBoxCol(colGo, new Vector3(fullB.center.x, fullB.max.y - 0.045f, fullB.center.z),
                             new Vector3(fullB.size.x, 0.09f, fullB.size.z));
            float lowerDepth = Mathf.Max(0.24f, fullB.size.z * 0.76f);
            AddBoxCol(colGo, new Vector3(fullB.center.x, fullB.max.y * 0.46f, fullB.center.z - fullB.size.z * 0.08f),
                             new Vector3(fullB.size.x * 0.94f, fullB.max.y * 0.88f, lowerDepth));

            return SaveAndDestroy(root, ButcherPrefabPath);
        }

        // =========================================================================
        // 3. ATMOSPHERE, LIGHTING & REUSED 1950s PROPS (Fills the 8m x 9m Kitchen!)
        // =========================================================================

        private static int FurnishKitchenAtmosphereAndProps(
            Transform kitRoot, KitchenMatPalette mats, Vector3 counterPos, float counterTopY, Vector3 islandPos, float islandTopY)
        {
            int count = 0;
            Transform decorRoot = new GameObject("Kitchen_DecorAndLighting").transform;
            decorRoot.SetParent(kitRoot, false);

            // Disable the old bare-ceiling default zone bulb so there is ZERO disembodied orange hotspot on the wooden ceiling!
            GameObject oldZoneLight = GameObject.Find("Light_F1_Nhà Bếp & Nắp Hầm");
            if (oldZoneLight != null)
            {
                var zl = oldZoneLight.GetComponent<Light>();
                if (zl != null) zl.enabled = false;
                EditorUtility.SetDirty(oldZoneLight);
            }

            // A) Part A Manor Architecture: Exposed Dark Walnut Coffered Ceiling Beams + Crown Moulding!
            count += BuildKitchenCeilingArchitecture(decorRoot, mats);

            // B) Moonlit Double-Casement Window right above the North CounterSink + Tailored 1950s Velvet Curtains!
            GameObject winPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WindowPrefabPath);
            if (winPrefab != null)
            {
                GameObject winGroup = new GameObject("Window_F1_KitchenNorth_Group");
                winGroup.transform.SetParent(decorRoot, false);
                winGroup.transform.position = new Vector3(counterPos.x, 2.50f, 13.97f);
                winGroup.transform.rotation = Quaternion.Euler(0f, 180f, 0f);

                GameObject win = (GameObject)PrefabUtility.InstantiatePrefab(winPrefab, winGroup.transform);
                win.name = "Window_F1_KitchenNorth";
                win.transform.localPosition = Vector3.zero;
                win.transform.localRotation = Quaternion.identity;
                win.transform.localScale = new Vector3(0.92f, 0.84f, 1f);
                count++;

                // Brass curtain rod + brackets + shortened kitchen-length curtains (hang neatly above countertop!)
                GameObject rodPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CurtainRodPath);
                if (rodPrefab != null)
                {
                    GameObject rod = (GameObject)PrefabUtility.InstantiatePrefab(rodPrefab, winGroup.transform);
                    rod.name = "KitchenWin_CurtainRod";
                    rod.transform.localPosition = new Vector3(0f, 1.12f, 0.21f);
                    rod.transform.localRotation = Quaternion.identity;
                    rod.transform.localScale = new Vector3(0.92f, 1f, 1f);
                    count++;
                }

                GameObject curtainPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CurtainPrefabPath);
                if (curtainPrefab != null)
                {
                    GameObject cL = (GameObject)PrefabUtility.InstantiatePrefab(curtainPrefab, winGroup.transform);
                    cL.name = "KitchenWin_CurtainL";
                    cL.transform.localPosition = new Vector3(-1.05f, 1.15f, 0.27f);
                    cL.transform.localRotation = Quaternion.identity;
                    cL.transform.localScale = new Vector3(0.84f, 0.56f, 0.90f); // Short café-drape length -> stops cleanly above sink!

                    GameObject cR = (GameObject)PrefabUtility.InstantiatePrefab(curtainPrefab, winGroup.transform);
                    cR.name = "KitchenWin_CurtainR";
                    cR.transform.localPosition = new Vector3( 1.05f, 1.15f, 0.27f);
                    cR.transform.localRotation = Quaternion.identity;
                    cR.transform.localScale = new Vector3(-0.84f, 0.56f, 0.90f);
                    count += 2;
                }

                // Directional silver-blue Moonlight SpotLight spilling DOWN & INWARD onto the porcelain sink & Butcher Island (zero ceiling spill!)
                GameObject moonGo = new GameObject("Light_Kitchen_WindowMoonlight");
                moonGo.transform.SetParent(decorRoot, false);
                moonGo.transform.position = new Vector3(counterPos.x, 2.65f, 13.72f);
                moonGo.transform.rotation = Quaternion.Euler(36f, 180f, 0f);
                var ml = moonGo.AddComponent<Light>();
                ml.type = LightType.Spot;
                ml.color = new Color(0.62f, 0.76f, 0.98f);
                ml.intensity = 3.1f;
                ml.range = 8.5f;
                ml.spotAngle = 86f;
                ml.innerSpotAngle = 32f;
                ml.shadows = LightShadows.None;
            }

            // C) Real Physical Hanging Brass Fixture above Butcher Island + Downward Work SpotLight (zero ugly bare-ceiling blotch!)
            GameObject chandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChandelierPrefabPath);
            if (chandPrefab != null)
            {
                GameObject fixture = (GameObject)PrefabUtility.InstantiatePrefab(chandPrefab, decorRoot);
                fixture.name = "Kitchen_CenterPendant";
                fixture.transform.position = new Vector3(islandPos.x, 3.895f, islandPos.z);
                fixture.transform.rotation = Quaternion.Euler(0f, 15f, 0f);
                fixture.transform.localScale = Vector3.one * 0.64f;
                count++;

                GameObject spotGo = new GameObject("KitchenPendant_DownSpot");
                spotGo.transform.SetParent(fixture.transform, false);
                spotGo.transform.localPosition = new Vector3(0f, -1.15f, 0f);
                spotGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                var sp = spotGo.AddComponent<Light>();
                sp.type = LightType.Spot;
                sp.color = new Color(1.00f, 0.78f, 0.48f);
                sp.intensity = 4.2f;
                sp.range = 6.8f;
                sp.spotAngle = 118f;
                sp.innerSpotAngle = 46f;
                sp.shadows = LightShadows.None;

                GameObject fillGo = new GameObject("KitchenPendant_SoftFill");
                fillGo.transform.SetParent(fixture.transform, false);
                fillGo.transform.localPosition = new Vector3(0f, -1.20f, 0f);
                var fl = fillGo.AddComponent<Light>();
                fl.type = LightType.Point;
                fl.color = new Color(1.00f, 0.74f, 0.42f);
                fl.intensity = 1.05f;
                fl.range = 6.2f;
                fl.shadows = LightShadows.None;
            }

            // D) 4 Antique Brass Wall Sconces with REAL downward warm SpotLights + close wall glow (NW Hatch, East Stove, South Door, West Pantry!)
            GameObject sconcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SconcePrefabPath);
            if (sconcePrefab != null)
            {
                (string name, Vector3 pos, float yaw, bool flicker)[] sconces =
                {
                    ("Sconce_Kitchen_NorthHatch", new Vector3(-17.40f, 2.24f, 13.97f), 180f, false),
                    ("Sconce_Kitchen_EastStove",  new Vector3(-11.15f, 2.24f, 10.05f), -90f, false),
                    ("Sconce_Kitchen_SouthDoor",  new Vector3(-13.35f, 2.24f,  5.14f),   0f, true),
                    ("Sconce_Kitchen_WestWall",   new Vector3(-18.97f, 2.24f,  7.10f),  90f, false)
                };
                foreach (var sc in sconces)
                {
                    GameObject inst = PlacePrefab(sconcePrefab, sc.name, decorRoot, sc.pos, sc.yaw);
                    if (inst == null) continue;

                    GameObject ltGo = new GameObject("SconceLight");
                    ltGo.transform.SetParent(inst.transform, false);
                    ltGo.transform.localPosition = new Vector3(0f, -0.02f, 0.24f);
                    ltGo.transform.localRotation = Quaternion.Euler(74f, 0f, 0f);
                    var lt = ltGo.AddComponent<Light>();
                    lt.type = LightType.Spot;
                    lt.color = new Color(1.00f, 0.72f, 0.36f);
                    lt.intensity = 2.05f;
                    lt.range = 4.6f;
                    lt.spotAngle = 98f;
                    lt.innerSpotAngle = 28f;
                    lt.shadows = LightShadows.None;

                    if (sc.flicker)
                    {
                        var flk = ltGo.AddComponent<MansionFlickerLight>();
                        flk.FlickerAmplitude = 0.24f;
                        flk.FlickerSpeed = 7.5f;
                        flk.OccasionalDipChance = 0.08f;
                    }

                    GameObject glowGo = new GameObject("SconceWallGlow");
                    glowGo.transform.SetParent(inst.transform, false);
                    glowGo.transform.localPosition = new Vector3(0f, 0.04f, 0.22f);
                    var gl = glowGo.AddComponent<Light>();
                    gl.type = LightType.Point;
                    gl.color = new Color(1.00f, 0.68f, 0.32f);
                    gl.intensity = 0.52f;
                    gl.range = 1.65f;
                    gl.shadows = LightShadows.None;

                    EditorUtility.SetDirty(inst);
                    count++;
                }
            }

            // D) Prep Sideboard along East Wall (between Vintage Stove & East Corridor Door!)
            //    Fills the empty East wall + provides extra interactive kitchen storage!
            GameObject sideboardPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SideboardPrefabPath);
            Vector3 sideboardPos = new Vector3(-11.15f, FloorTopY, 8.55f);
            if (sideboardPrefab != null)
            {
                GameObject sb = PlacePrefab(sideboardPrefab, "Prop_Kitchen_PrepSideboard", decorRoot, sideboardPos, -90f);
                if (sb != null) count++;
            }

            // E) Serving Trolley parked beside the South-West Dining Room doorway (loaded for dinner service!)
            GameObject trolleyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TrolleyPrefabPath);
            Vector3 trolleyPos = new Vector3(-17.35f, FloorTopY, 5.85f);
            if (trolleyPrefab != null)
            {
                GameObject tr = PlacePrefab(trolleyPrefab, "Prop_Kitchen_ServiceTrolley", decorRoot, trolleyPos, 18f);
                if (tr != null) count++;
            }

            // F) Staff corner South-East of Dining Door: Walnut Chair + Pedestal + Dried Vase (balances the South half!)
            GameObject chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChairPrefabPath);
            if (chairPrefab != null)
            {
                PlacePrefab(chairPrefab, "Prop_Kitchen_StaffChair", decorRoot, new Vector3(-13.10f, FloorTopY, 5.78f), 22f);
                count++;
            }
            GameObject pedPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PedestalPrefabPath);
            GameObject vasePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(DriedVasePrefabPath);
            if (pedPrefab != null)
            {
                Vector3 pedPos = new Vector3(-18.35f, FloorTopY, 5.75f);
                GameObject ped = PlacePrefab(pedPrefab, "Prop_Kitchen_CornerPedestal", decorRoot, pedPos, 45f);
                if (ped != null) count++;
                if (vasePrefab != null && ped != null)
                {
                    Bounds pb = MeasureRendererBounds(ped);
                    PlacePrefab(vasePrefab, "Prop_Kitchen_CornerVase", decorRoot, new Vector3(pedPos.x, pb.max.y, pedPos.z), 30f);
                    count++;
                }
            }

            // G) Lived-in 1950s Tabletop Props on Butcher Island, CounterSink & Prep Sideboard!
            GameObject platePf  = AssetDatabase.LoadAssetAtPath<GameObject>(PlatePrefabPath);
            GameObject teapotPf = AssetDatabase.LoadAssetAtPath<GameObject>(TeapotPrefabPath);
            GameObject teacupPf = AssetDatabase.LoadAssetAtPath<GameObject>(TeacupPrefabPath);
            GameObject bottlePf = AssetDatabase.LoadAssetAtPath<GameObject>(WineBottlePrefab);
            GameObject glassPf  = AssetDatabase.LoadAssetAtPath<GameObject>(WineGlassPrefab);
            GameObject knifePf  = AssetDatabase.LoadAssetAtPath<GameObject>(KnifePrefabPath);
            GameObject spoonPf  = AssetDatabase.LoadAssetAtPath<GameObject>(SpoonPrefabPath);

            float islandSurfY = FloorTopY + islandTopY;
            float islandShelfY = FloorTopY + 0.235f; // Lower wooden slatted shelf on Butcher Island!
            float counterSurfY = FloorTopY + counterTopY;
            float sideboardSurfY = FloorTopY + 0.945f;

            // Butcher Island Tabletop (abandoned dinner prep!)
            count += PlaceTableProp(platePf,  "Kit_Island_Plate1",  decorRoot, new Vector3(islandPos.x + 0.34f, islandSurfY, islandPos.z + 0.08f), 12f);
            count += PlaceTableProp(platePf,  "Kit_Island_Plate2",  decorRoot, new Vector3(islandPos.x + 0.34f, islandSurfY + 0.026f, islandPos.z + 0.08f), 45f);
            count += PlaceTableProp(knifePf,  "Kit_Island_Knife",   decorRoot, new Vector3(islandPos.x + 0.08f, islandSurfY + 0.008f, islandPos.z - 0.16f), 78f);
            count += PlaceTableProp(bottlePf, "Kit_Island_Bottle",  decorRoot, new Vector3(islandPos.x + 0.56f, islandSurfY, islandPos.z - 0.18f), -25f);
            count += PlaceTableProp(glassPf,  "Kit_Island_Glass",   decorRoot, new Vector3(islandPos.x + 0.42f, islandSurfY, islandPos.z - 0.24f), 0f);
            count += PlaceTableProp(teacupPf, "Kit_Island_Teacup",  decorRoot, new Vector3(islandPos.x - 0.54f, islandSurfY, islandPos.z - 0.14f), 140f);

            // Butcher Island Lower Slatted Shelf (short stacked dishes only — tall bottles go on Serving Trolley!)
            count += PlaceTableProp(platePf,  "Kit_IslandShelf_Plate1",  decorRoot, new Vector3(islandPos.x - 0.30f, islandShelfY, islandPos.z), 0f);
            count += PlaceTableProp(platePf,  "Kit_IslandShelf_Plate2",  decorRoot, new Vector3(islandPos.x - 0.30f, islandShelfY + 0.026f, islandPos.z), 20f);
            count += PlaceTableProp(platePf,  "Kit_IslandShelf_Plate3",  decorRoot, new Vector3(islandPos.x + 0.28f, islandShelfY, islandPos.z + 0.05f), 55f);
            count += PlaceTableProp(teacupPf, "Kit_IslandShelf_Teacup",  decorRoot, new Vector3(islandPos.x + 0.02f, islandShelfY, islandPos.z - 0.08f), 115f);

            // Serving Trolley Trays (prepped right beside the Dining Room doorway!)
            float trolleyTopY = FloorTopY + 0.855f;
            float trolleyBotY = FloorTopY + 0.285f;
            count += PlaceTableProp(teapotPf, "Kit_Trolley_Teapot",  decorRoot, new Vector3(trolleyPos.x - 0.14f, trolleyTopY, trolleyPos.z + 0.04f), 35f);
            count += PlaceTableProp(teacupPf, "Kit_Trolley_Teacup",  decorRoot, new Vector3(trolleyPos.x + 0.14f, trolleyTopY, trolleyPos.z - 0.05f), -20f);
            count += PlaceTableProp(glassPf,  "Kit_Trolley_Glass",   decorRoot, new Vector3(trolleyPos.x + 0.06f, trolleyTopY, trolleyPos.z + 0.14f), 0f);
            count += PlaceTableProp(bottlePf, "Kit_Trolley_Bottle1", decorRoot, new Vector3(trolleyPos.x - 0.12f, trolleyBotY, trolleyPos.z - 0.06f), 18f);
            count += PlaceTableProp(bottlePf, "Kit_Trolley_Bottle2", decorRoot, new Vector3(trolleyPos.x + 0.05f, trolleyBotY, trolleyPos.z + 0.04f), -42f);
            count += PlaceTableProp(platePf,  "Kit_Trolley_Plate",   decorRoot, new Vector3(trolleyPos.x + 0.18f, trolleyBotY, trolleyPos.z - 0.04f), 10f);

            // CounterSink Left Drainboard (dishes stacked beside the porcelain sink!)
            count += PlaceTableProp(platePf,  "Kit_Sink_Plate1",  decorRoot, new Vector3(counterPos.x - 0.62f, counterSurfY, counterPos.z - 0.34f), 5f);
            count += PlaceTableProp(platePf,  "Kit_Sink_Plate2",  decorRoot, new Vector3(counterPos.x - 0.62f, counterSurfY + 0.026f, counterPos.z - 0.34f), 32f);
            count += PlaceTableProp(teacupPf, "Kit_Sink_Teacup",  decorRoot, new Vector3(counterPos.x - 0.36f, counterSurfY, counterPos.z - 0.28f), 85f);
            count += PlaceTableProp(spoonPf,  "Kit_Sink_Spoon",   decorRoot, new Vector3(counterPos.x - 0.48f, counterSurfY + 0.008f, counterPos.z - 0.52f), 110f);

            // Prep Sideboard beside Stove (tea & wine staging!)
            count += PlaceTableProp(teapotPf, "Kit_Sideboard_Teapot",  decorRoot, new Vector3(sideboardPos.x - 0.30f, sideboardSurfY, sideboardPos.z + 0.38f), -75f);
            count += PlaceTableProp(teacupPf, "Kit_Sideboard_Teacup1", decorRoot, new Vector3(sideboardPos.x - 0.26f, sideboardSurfY, sideboardPos.z + 0.08f), -40f);
            count += PlaceTableProp(platePf,  "Kit_Sideboard_Plate1",  decorRoot, new Vector3(sideboardPos.x - 0.28f, sideboardSurfY, sideboardPos.z - 0.24f), 0f);
            count += PlaceTableProp(platePf,  "Kit_Sideboard_Plate2",  decorRoot, new Vector3(sideboardPos.x - 0.28f, sideboardSurfY + 0.026f, sideboardPos.z - 0.24f), 25f);
            count += PlaceTableProp(bottlePf, "Kit_Sideboard_Bottle1", decorRoot, new Vector3(sideboardPos.x - 0.24f, sideboardSurfY, sideboardPos.z - 0.64f), 10f);
            count += PlaceTableProp(bottlePf, "Kit_Sideboard_Bottle2", decorRoot, new Vector3(sideboardPos.x - 0.36f, sideboardSurfY, sideboardPos.z - 0.52f), -50f);

            // H) Part A Wall Shelving (2-tier Dark Walnut + Brass bracketed plate rack right above the East Prep Sideboard!)
            count += BuildEastWallDishShelf(decorRoot, mats, sideboardPos, platePf, teacupPf, bottlePf, glassPf);

            // I) Vintage Woven Kitchen Runner Rugs (breaks up the flat checkerboard tile in front of Sink & Stove!)
            GameObject rugPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PersianRugPrefab);
            if (rugPrefab != null)
            {
                GameObject rugSink = PlacePrefab(rugPrefab, "Prop_Kitchen_SinkRunner", decorRoot, new Vector3(counterPos.x, FloorTopY + 0.002f, 12.60f), 90f);
                if (rugSink != null) { rugSink.transform.localScale = new Vector3(0.26f, 0.85f, 0.36f); count++; }

                GameObject rugStove = PlacePrefab(rugPrefab, "Prop_Kitchen_StoveRunner", decorRoot, new Vector3(-12.55f, FloorTopY + 0.002f, 9.85f), 0f);
                if (rugStove != null) { rugStove.transform.localScale = new Vector3(0.24f, 0.85f, 0.44f); count++; }
            }

            return count;
        }

        private static int BuildKitchenCeilingArchitecture(Transform parent, KitchenMatPalette mats)
        {
            if (mats.DarkWalnut == null) return 0;
            Transform archRoot = new GameObject("Kitchen_CeilingBeams_And_Moulding").transform;
            archRoot.SetParent(parent, false);
            int created = 0;

            const float ceilY = 3.90f;
            const float minX = -19.00f, maxX = -11.12f;
            const float minZ = 5.12f,   maxZ = 14.00f;
            float spanX = maxX - minX; // 7.88m
            float spanZ = maxZ - minZ; // 8.88m
            float midX  = (minX + maxX) * 0.5f;
            float midZ  = (minZ + maxZ) * 0.5f;

            // 1. 4 Heavy Transverse Dark Walnut Ceiling Beams (East-West) + brass end straps!
            float[] beamZs = { 6.75f, 8.95f, 11.45f, 13.25f };
            for (int i = 0; i < beamZs.Length; i++)
            {
                float z = beamZs[i];
                CreateArchBox($"CeilingBeam_EW_{i + 1}", archRoot,
                    new Vector3(midX, ceilY - 0.11f, z),
                    new Vector3(spanX, 0.22f, 0.22f), mats.DarkWalnut);
                // Stepped lower trim strip along beam soffit
                CreateArchBox($"CeilingBeam_EW_{i + 1}_Trim", archRoot,
                    new Vector3(midX, ceilY - 0.225f, z),
                    new Vector3(spanX, 0.03f, 0.26f), mats.KitchenWalnut ?? mats.DarkWalnut);
                // Antique brass iron-strap bands near both wall corbels
                if (mats.AntiqueBrass != null)
                {
                    CreateArchBox($"CeilingBeam_EW_{i + 1}_StrapW", archRoot,
                        new Vector3(minX + 0.35f, ceilY - 0.12f, z),
                        new Vector3(0.06f, 0.25f, 0.25f), mats.AntiqueBrass);
                    CreateArchBox($"CeilingBeam_EW_{i + 1}_StrapE", archRoot,
                        new Vector3(maxX - 0.35f, ceilY - 0.12f, z),
                        new Vector3(0.06f, 0.25f, 0.25f), mats.AntiqueBrass);
                }
                created++;
            }

            // 2. 2 Longitudinal Coffer Cross-Beams (North-South, framing the center chandelier bay!)
            float[] crossXs = { -16.75f, -13.15f };
            for (int i = 0; i < crossXs.Length; i++)
            {
                CreateArchBox($"CeilingBeam_NS_{i + 1}", archRoot,
                    new Vector3(crossXs[i], ceilY - 0.085f, midZ),
                    new Vector3(0.18f, 0.17f, spanZ), mats.DarkWalnut);
                created++;
            }

            // 3. Perimeter Crown Moulding around all 4 Kitchen walls (Y = 3.83m)
            CreateArchBox("CrownMoulding_North", archRoot, new Vector3(midX, ceilY - 0.065f, maxZ - 0.06f), new Vector3(spanX, 0.13f, 0.12f), mats.DarkWalnut);
            CreateArchBox("CrownMoulding_South", archRoot, new Vector3(midX, ceilY - 0.065f, minZ + 0.06f), new Vector3(spanX, 0.13f, 0.12f), mats.DarkWalnut);
            CreateArchBox("CrownMoulding_West",  archRoot, new Vector3(minX + 0.06f, ceilY - 0.065f, midZ), new Vector3(0.12f, 0.13f, spanZ), mats.DarkWalnut);
            CreateArchBox("CrownMoulding_East",  archRoot, new Vector3(maxX - 0.06f, ceilY - 0.065f, midZ), new Vector3(0.12f, 0.13f, spanZ), mats.DarkWalnut);
            created += 4;

            MarkStaticVisual(archRoot.gameObject);
            return created;
        }

        private static int BuildEastWallDishShelf(
            Transform parent, KitchenMatPalette mats, Vector3 sideboardPos,
            GameObject platePf, GameObject teacupPf, GameObject bottlePf, GameObject glassPf)
        {
            if (mats.DarkWalnut == null) return 0;
            Transform shelfRoot = new GameObject("Kitchen_EastWall_DishRack").transform;
            shelfRoot.SetParent(parent, false);
            int created = 0;

            float wallX = -11.14f;
            float shelfZ = sideboardPos.z; // Centered cleanly over the East Prep Sideboard (Z = 8.55)!
            float shelfLen = 1.62f;
            float shelfDepth = 0.28f;
            float[] tierYs = { 1.66f, 2.12f };

            for (int t = 0; t < tierYs.Length; t++)
            {
                float y = tierYs[t];
                // Walnut plank (keep solid BoxCollider so interactive dishes/bottles sit solidly on the shelf!)
                CreateArchBox($"WallShelf_Tier{t + 1}_Plank", shelfRoot,
                    new Vector3(wallX - shelfDepth * 0.5f, y, shelfZ),
                    new Vector3(shelfDepth, 0.036f, shelfLen), mats.DarkWalnut, keepCollider: true);
                // Rear gallery rail molding
                CreateArchBox($"WallShelf_Tier{t + 1}_BackTrim", shelfRoot,
                    new Vector3(wallX - 0.015f, y + 0.045f, shelfZ),
                    new Vector3(0.03f, 0.075f, shelfLen), mats.KitchenWalnut ?? mats.DarkWalnut);
                // 3 Antique Brass scroll brackets underneath each tier
                if (mats.AntiqueBrass != null)
                {
                    float[] bOffsets = { -0.62f, 0f, 0.62f };
                    foreach (float bz in bOffsets)
                    {
                        CreateArchBox($"WallShelf_T{t + 1}_Bracket_{bz:F1}", shelfRoot,
                            new Vector3(wallX - shelfDepth * 0.45f, y - 0.09f, shelfZ + bz),
                            new Vector3(shelfDepth * 0.85f, 0.15f, 0.032f), mats.AntiqueBrass);
                    }
                }
                created++;
            }
            MarkStaticVisual(shelfRoot.gameObject);

            // Dress both walnut tiers with dishes, cups, bottles & crystal glasses!
            float t1Top = tierYs[0] + 0.019f;
            float t2Top = tierYs[1] + 0.019f;
            float propX = wallX - 0.15f;

            created += PlaceTableProp(platePf,  "Shelf_T1_Plate1",  shelfRoot, new Vector3(propX, t1Top,          shelfZ - 0.48f), 0f);
            created += PlaceTableProp(platePf,  "Shelf_T1_Plate2",  shelfRoot, new Vector3(propX, t1Top + 0.026f, shelfZ - 0.48f), 25f);
            created += PlaceTableProp(platePf,  "Shelf_T1_Plate3",  shelfRoot, new Vector3(propX, t1Top + 0.052f, shelfZ - 0.48f), 50f);
            created += PlaceTableProp(teacupPf, "Shelf_T1_Cup1",    shelfRoot, new Vector3(propX, t1Top,          shelfZ - 0.12f), -90f);
            created += PlaceTableProp(teacupPf, "Shelf_T1_Cup2",    shelfRoot, new Vector3(propX, t1Top,          shelfZ + 0.10f), -60f);
            created += PlaceTableProp(glassPf,  "Shelf_T1_Glass1",  shelfRoot, new Vector3(propX, t1Top,          shelfZ + 0.36f), 0f);
            created += PlaceTableProp(glassPf,  "Shelf_T1_Glass2",  shelfRoot, new Vector3(propX, t1Top,          shelfZ + 0.52f), 0f);

            created += PlaceTableProp(bottlePf, "Shelf_T2_Bottle1", shelfRoot, new Vector3(propX, t2Top,          shelfZ - 0.52f), 10f);
            created += PlaceTableProp(bottlePf, "Shelf_T2_Bottle2", shelfRoot, new Vector3(propX, t2Top,          shelfZ - 0.36f), -35f);
            created += PlaceTableProp(bottlePf, "Shelf_T2_Bottle3", shelfRoot, new Vector3(propX, t2Top,          shelfZ - 0.20f), 42f);
            created += PlaceTableProp(platePf,  "Shelf_T2_Plate1",  shelfRoot, new Vector3(propX, t2Top,          shelfZ + 0.18f), 0f);
            created += PlaceTableProp(platePf,  "Shelf_T2_Plate2",  shelfRoot, new Vector3(propX, t2Top + 0.026f, shelfZ + 0.18f), 18f);
            created += PlaceTableProp(teacupPf, "Shelf_T2_Cup",     shelfRoot, new Vector3(propX, t2Top,          shelfZ + 0.50f), -110f);

            return created;
        }

        private static GameObject CreateArchBox(string name, Transform parent, Vector3 worldPos, Vector3 size, Material mat, bool keepCollider = false)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!keepCollider)
            {
                var col = go.GetComponent<Collider>();
                if (col != null) Object.DestroyImmediate(col);
            }
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            go.transform.localScale = size;
            var mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }
            return go;
        }

        private static int PlaceTableProp(GameObject prefab, string name, Transform parent, Vector3 pos, float yawDeg)
        {
            if (prefab == null) return 0;
            GameObject inst = PlacePrefab(prefab, name, parent, pos, yawDeg);
            return inst != null ? 1 : 0;
        }

        // =========================================================================
        // 4. SCENE PLACEMENT & CLEANUP
        // =========================================================================

        private static void RemoveOldKitchenPlaceholders()
        {
            string[] toRemove =
            {
                KitchenRootName,
                "Prop_Start_WorkshopHatch",
                "Prop_Kitchen_CounterN",
                "Prop_Kitchen_Island"
            };
            foreach (string name in toRemove)
            {
                GameObject go = GameObject.Find(name);
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        private static GameObject PlacePrefab(GameObject prefab, string instanceName, Transform parent, Vector3 worldPos, float yawDeg)
        {
            if (prefab == null) return null;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = instanceName;
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(inst);
            return inst;
        }

        private static void UpgradeKitchenHidingCloset(GameObject pantryPrefab, Vector3 worldPos, float yawDeg)
        {
            if (pantryPrefab == null) return;

            Transform parent = GameObject.Find("Gameplay_Interactables")?.transform;
            if (parent == null) parent = GameObject.Find("MansionMap_Root")?.transform;

            GameObject oldHide = GameObject.Find("Hide_F1_Kitchen");
            if (oldHide != null)
            {
                parent = oldHide.transform.parent ?? parent;
                Object.DestroyImmediate(oldHide);
            }

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(pantryPrefab, parent);
            inst.name = "Hide_F1_Kitchen";
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            inst.transform.localScale = Vector3.one;

            var spotCol = inst.GetComponent<BoxCollider>();
            if (spotCol != null) spotCol.isTrigger = false;

            EditorUtility.SetDirty(inst);
        }

        private static void SnapKitchenDocument(Vector3 islandPos, float islandTopY)
        {
            GameObject doc = GameObject.Find("Doc_01_HatchWarning");
            if (doc == null) return;
            doc.transform.position = new Vector3(islandPos.x - 0.24f, FloorTopY + islandTopY + 0.008f, islandPos.z + 0.14f);
            doc.transform.rotation = Quaternion.Euler(0f, 16f, 0f);
            // Keep realistic vintage A5 paper scale instead of chunky blockout box!
            doc.transform.localScale = new Vector3(0.24f, 0.008f, 0.30f);
            EditorUtility.SetDirty(doc.transform);
        }

        // =========================================================================
        // 5. GEOMETRY, PIVOT & NAVMESH HELPERS
        // =========================================================================

        private static Transform CreateHingePivotForDoor(Transform root, Transform door, string pivName, out float swingDeg)
        {
            swingDeg = 85f;
            if (door == null) return null;
            Bounds db = MeasureSubtreeBounds(door);
            if (db.size.sqrMagnitude < 1e-6f) return null;

            bool hingeOnPlusX = DetectHingeOnPlusX(root, door, db);
            swingDeg = hingeOnPlusX ? 88f : -88f;

            GameObject piv = new GameObject(pivName);
            piv.transform.SetParent(root, false);
            Vector3 hPos = root.InverseTransformPoint(door.position);
            piv.transform.localPosition = hPos;
            piv.transform.localRotation = Quaternion.identity;
            door.SetParent(piv.transform, true);
            ClearStaticFlagsRecursive(piv);
            return piv.transform;
        }

        private static bool DetectHingeOnPlusX(Transform root, Transform door, Bounds doorBoundsInRoot)
        {
            float originX = root.InverseTransformPoint(door.position).x;
            float offsetFromCenter = originX - doorBoundsInRoot.center.x;
            if (Mathf.Abs(offsetFromCenter) > doorBoundsInRoot.extents.x * 0.25f)
                return offsetFromCenter >= 0f;

            string dn = door.name.ToLowerInvariant();
            if (dn.Contains("right")) return false;
            if (dn.Contains("left")) return true;
            return doorBoundsInRoot.center.x >= 0f;
        }

        private static void OrientFrontToPlusZ(GameObject root, Transform holder, List<Transform> frontParts, Transform body)
        {
            if (frontParts == null || frontParts.Count == 0) return;
            Bounds frontB = MeasureTransformListBounds(frontParts);
            Bounds bodyB = body != null ? MeasureSubtreeBounds(body) : MeasureBounds(root);
            Vector3 rawFwd = frontB.center - bodyB.center;
            rawFwd.y = 0f;
            if (rawFwd.sqrMagnitude > 1e-5f)
            {
                Vector3 cardinalFwd = DominantCardinalAxis(rawFwd);
                float yaw = Mathf.Round(Vector3.SignedAngle(cardinalFwd, Vector3.forward, Vector3.up) / 90f) * 90f;
                holder.localRotation = Quaternion.Euler(0f, yaw, 0f) * holder.localRotation;
            }
        }

        private static Vector3 DominantCardinalAxis(Vector3 v)
        {
            float ax = Mathf.Abs(v.x), ay = Mathf.Abs(v.y), az = Mathf.Abs(v.z);
            if (ax >= ay && ax >= az) return v.x >= 0f ? Vector3.right : Vector3.left;
            if (ay >= ax && ay >= az) return v.y >= 0f ? Vector3.up : Vector3.down;
            return v.z >= 0f ? Vector3.forward : Vector3.back;
        }

        private static Transform FindChildContaining(Transform root, string substr)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                if (t.name.IndexOf(substr, System.StringComparison.OrdinalIgnoreCase) >= 0 && t.GetComponent<MeshFilter>() != null)
                    return t;
            }
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                if (t.name.IndexOf(substr, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;
            }
            return null;
        }

        private static List<Transform> FindChildrenContaining(Transform root, string substr)
        {
            var list = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                if (t.name.IndexOf(substr, System.StringComparison.OrdinalIgnoreCase) >= 0 && t.GetComponent<MeshFilter>() != null)
                    list.Add(t);
            }
            return list;
        }

        private static void AddBoxCol(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
        }

        private static GameObject SaveAndDestroy(GameObject root, string prefabPath)
        {
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void StripColliders(GameObject go)
        {
            foreach (var col in go.GetComponentsInChildren<Collider>(true))
                Object.DestroyImmediate(col);
        }

        private static Bounds MeasureRendererBounds(GameObject root)
        {
            bool init = false;
            Bounds b = new Bounds(root.transform.position, Vector3.zero);
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!init) { b = r.bounds; init = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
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
                if (m.isReadable)
                {
                    foreach (var v in m.vertices)
                    {
                        Vector3 wp = t.TransformPoint(v);
                        if (!init) { b = new Bounds(wp, Vector3.zero); init = true; }
                        else b.Encapsulate(wp);
                    }
                }
                else
                {
                    var r = mf.GetComponent<Renderer>();
                    if (r != null)
                    {
                        if (!init) { b = r.bounds; init = true; }
                        else b.Encapsulate(r.bounds);
                    }
                }
            }
            return b;
        }

        private static Bounds MeasureSubtreeBounds(Transform sub)
        {
            return MeasureTransformListBounds(new List<Transform> { sub });
        }

        private static Bounds MeasureTransformListBounds(List<Transform> list)
        {
            bool init = false;
            Bounds b = new Bounds();
            foreach (var tr in list)
            {
                if (tr == null) continue;
                foreach (var mf in tr.GetComponentsInChildren<MeshFilter>(true))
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

        private static void ClearStaticFlagsRecursive(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        private static int RebuildNavMeshes()
        {
            var surfaces = Object.FindObjectsByType<NavMeshSurface>();
            int count = 0;
            foreach (var s in surfaces)
            {
                if (s == null || !s.isActiveAndEnabled) continue;
                s.BuildNavMesh();
                EditorUtility.SetDirty(s);
                count++;
            }
            return count;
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
