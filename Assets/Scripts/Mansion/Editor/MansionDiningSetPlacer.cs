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
        private const string CandelabraGlbPath = "Assets/Art/Mansion/Models/Dining/Candelabra.glb";
        private const string WineBottleGlbPath = "Assets/Art/Mansion/Models/Dining/WineBottle.glb";
        private const string CutleryGlbPath    = "Assets/Art/Mansion/Models/Dining/Cutlery.glb";
        private const string WineGlassGlbPath  = "Assets/Art/Mansion/Models/Dining/WineGlass.glb";
        private const string WineGlassFbxPath  = "Assets/Art/Mansion/Models/Dining/WineGlass.fbx";
        private const string TrolleyFbxPath    = "Assets/Art/Mansion/Models/Dining/ServingTrolley.fbx";
        private const string TrolleyTexDir     = "Assets/Art/Mansion/Models/Dining/Textures/ServingTrolley";
        private const string TrolleyWoodMatPath   = "Assets/Art/Mansion/M_Mansion_TrolleyWood.mat";
        private const string TrolleyBrassMatPath  = "Assets/Art/Mansion/M_Mansion_TrolleyBrass.mat";
        private const string TrolleyWheelMatPath  = "Assets/Art/Mansion/M_Mansion_TrolleyWheels.mat";
        private const string TrolleyHandleMatPath = "Assets/Art/Mansion/M_Mansion_TrolleyHandle.mat";

        private const string ClockFbxPath         = "Assets/Art/Mansion/Models/Dining/GrandfatherClock.fbx";
        private const string ClockTexDir          = "Assets/Art/Mansion/Models/Dining/Textures/GrandfatherClock";
        private const string CabinetGlassMatPath  = "Assets/Art/Mansion/M_Mansion_CabinetGlass.mat";
        private const string ClockDialMatPath     = "Assets/Art/Mansion/M_Mansion_ClockDial.mat";
        private const string ClockChainMatPath    = "Assets/Art/Mansion/M_Mansion_ClockChain.mat";
        private const string ClockHandsMatPath    = "Assets/Art/Mansion/M_Mansion_ClockHands.mat";
        private const string ClockPendulumMatPath = "Assets/Art/Mansion/M_Mansion_ClockPendulum.mat";
        private const string ClockWeightsMatPath  = "Assets/Art/Mansion/M_Mansion_ClockWeights.mat";
        private const string ClockPrefabPath      = PrefabDir + "/PF_Dining_GrandfatherClock.prefab";
        private const string ClockInstanceName    = "Prop_Dining_GrandfatherClock";
        private const float ClockTargetHeight     = 2.85f; // Grand 1950s cathedral-scale antique grandfather clock against the 3.90m ceiling!

        private const string PaintingFbxPath         = "Assets/Art/Mansion/Models/Dining/AntiquePainting_Dining.fbx";
        private const string PaintingTexDir          = "Assets/Art/Mansion/Models/Dining/Textures/AntiquePainting";
        private const string PaintingFrameMatPath    = "Assets/Art/Mansion/M_Mansion_PaintingFrameGold.mat";
        private const string PaintingCanvasMatPath   = "Assets/Art/Mansion/M_Mansion_DiningOilPainting.mat";
        private const string PaintingPrefabPath      = PrefabDir + "/PF_Dining_AntiquePainting.prefab";
        private const string PaintingInstanceName    = "Prop_Dining_AntiquePainting";

        private const string NotebookGlbPath         = "Assets/Art/Mansion/Models/Dining/SmallNoteBook.glb";
        private const string NotebookPagesTexPath    = "Assets/Art/Mansion/Models/Dining/Textures/T_ButlerNotebook_Pages_Written.png";
        private const string NotebookPagesMatPath    = "Assets/Art/Mansion/M_Mansion_ButlerNotebookPages.mat";
        private const string NotebookPrefabPath      = PrefabDir + "/PF_Dining_ButlerNotebook.prefab";
        private const string NotebookInstanceName    = "Doc_Dining_ButlerMenu";

        private const string AntiqueKeyGlbPath       = "Assets/Art/Mansion/Models/Dining/AntiqueKey.glb";
        private const string AntiqueKeyPrefabPath    = PrefabDir + "/PF_Dining_AntiqueKey.prefab";
        private const string BrassWeightPrefabPath   = PrefabDir + "/PF_Dining_BrassWeightPickup.prefab";
        private const string BrassWeightInstanceName = "Item_ClockBrassWeight";

        private const string PrefabDir = "Assets/Prefabs/Mansion";
        private const string TablePrefabPath = PrefabDir + "/PF_Dining_WalnutTable.prefab";
        private const string ChairPrefabPath = PrefabDir + "/PF_Dining_WalnutChair.prefab";
        private const string RugPrefabPath   = PrefabDir + "/PF_Dining_PersianRug.prefab";
        private const string ClothPrefabPath = PrefabDir + "/PF_Dining_Tablecloth.prefab";
        private const string CandelabraPrefabPath = PrefabDir + "/PF_Dining_Candelabra.prefab";
        private const string WineBottlePrefabPath = PrefabDir + "/PF_Dining_WineBottle.prefab";
        private const string WineGlassPrefabPath  = PrefabDir + "/PF_Dining_WineGlass.prefab";
        private const string ForkPrefabPath       = PrefabDir + "/PF_Dining_CutleryFork.prefab";
        private const string KnifePrefabPath      = PrefabDir + "/PF_Dining_CutleryKnife.prefab";
        private const string SpoonPrefabPath      = PrefabDir + "/PF_Dining_CutlerySpoon.prefab";
        private const string PlatePrefabPath      = PrefabDir + "/PF_Dining_AntiquePlate.prefab";
        private const string TeapotPrefabPath     = PrefabDir + "/PF_Dining_AntiqueTeapot.prefab";
        private const string TeacupPrefabPath     = PrefabDir + "/PF_Dining_AntiqueTeacup.prefab";
        private const string TrolleyPrefabPath    = PrefabDir + "/PF_Dining_ServingTrolley.prefab";
        private const string TrolleyInstanceName  = "Prop_Dining_ServingTrolley";
        private const string TrolleyDecorGroupName = "ServingTrolley_Decor";
        private const string ChandelierPrefabPath  = PrefabDir + "/PF_Mansion_Chandelier.prefab";
        private const string SconcePrefabPath      = PrefabDir + "/PF_Mansion_WallSconce.prefab";
        private const string DiningAtmosphereGroupName = "DiningRoom_AtmosphereDecor";

        // Group 2 Hero 1950s Furniture & Props (sharing ONE Walnut + ONE Brass texture set across all 5 models!)
        private const string SideboardFbxPath   = "Assets/Art/Mansion/Models/Dining/AntiqueSideboard.fbx";
        private const string MirrorFbxPath      = "Assets/Art/Mansion/Models/Dining/AntiqueMirror.fbx";
        private const string RadioFbxPath       = "Assets/Art/Mansion/Models/Dining/VintageRadio1950s.fbx";
        private const string PedestalFbxPath    = "Assets/Art/Mansion/Models/Dining/PedestalStand.fbx";
        private const string DriedVaseGlbPath   = "Assets/Art/Mansion/Models/Dining/DriedFlowerVase.glb";
        private const string StatueFbxPath      = "Assets/Art/Mansion/Models/Dining/SimplePhilosopherStatue.fbx";
        private const string WindowFbxPath      = "Assets/Art/Mansion/Models/Window_DoubleCasement.fbx";
        private const string SingleDoorGlbPath  = "Assets/Art/Mansion/Models/SingleDoor.glb";
        private const string DoubleDoorGlbPath  = "Assets/Art/Mansion/Models/DoubleDoor.glb";
        private const string Shared1950sTexDir  = "Assets/Art/Mansion/Models/Dining/Textures/Shared1950s";

        private const string DarkWalnutMatPath      = "Assets/Art/Mansion/M_Mansion_DarkWalnut.mat";
        private const string WalnutInsetMatPath     = "Assets/Art/Mansion/M_Mansion_WalnutInset.mat";
        private const string AntiqueBrassMatPath    = "Assets/Art/Mansion/M_Mansion_AntiqueBrass.mat";
        private const string GreenMarbleMatPath     = "Assets/Art/Mansion/M_Mansion_GreenMarble.mat";
        private const string WindowWoodMatPath      = "Assets/Art/Mansion/M_Mansion_WindowWood.mat";
        private const string WindowGlassMatPath     = "Assets/Art/Mansion/M_Mansion_AntiqueWindowGlass.mat";
        private const string WindowBackdropMatPath  = "Assets/Art/Mansion/M_Mansion_WindowBackdrop.mat";
        private const string DoorLockPlateMatPath   = "Assets/Art/Mansion/M_Mansion_DoorLockPlate.mat";
        private const string AgedMirrorMatPath      = "Assets/Art/Mansion/M_Mansion_AgedMirror.mat";
        private const string RadioClothMatPath      = "Assets/Art/Mansion/M_Mansion_RadioSpeakerCloth.mat";
        private const string RadioBakeliteMatPath   = "Assets/Art/Mansion/M_Mansion_RadioBakelite.mat";
        private const string RadioDialGlowMatPath   = "Assets/Art/Mansion/M_Mansion_RadioDialGlow.mat";
        private const string RadioNeedleMatPath     = "Assets/Art/Mansion/M_Mansion_RadioNeedle.mat";
        private const string ExistingPropDarkMatPath = "Assets/Art/Mansion/M_Mansion_PropDark.mat";

        private const string SideboardPrefabPath = PrefabDir + "/PF_Dining_AntiqueSideboard.prefab";
        private const string MirrorPrefabPath    = PrefabDir + "/PF_Dining_AntiqueMirror.prefab";
        private const string RadioPrefabPath     = PrefabDir + "/PF_Dining_VintageRadio1950s.prefab";
        private const string PedestalPrefabPath  = PrefabDir + "/PF_Dining_PedestalStand.prefab";
        private const string DriedVasePrefabPath = PrefabDir + "/PF_Dining_DriedFlowerVase.prefab";
        private const string StatuePrefabPath    = PrefabDir + "/PF_Dining_PhilosopherStatue.prefab";
        private const string WindowPrefabPath    = PrefabDir + "/PF_Mansion_WindowDoubleCasement.prefab";
        private const string DiningGroup2RootName = "DiningRoom_Group2Furniture";

        private const float TrolleyTargetHeight = 1.12f; // Grand 1950s mansion serving trolley (handle ~1.12m, upper serving tray ~0.86m!)

        private const string ClothMatPath    = "Assets/Art/Mansion/M_Mansion_DiningTablecloth.mat";
        private const string WineBottleGlassMatPath  = "Assets/Art/Mansion/M_Mansion_WineBottleGlass.mat";
        private const string CrystalWineGlassMatPath = "Assets/Art/Mansion/M_Mansion_CrystalWineGlass.mat";
        private const string RedWineLiquidMatPath     = "Assets/Art/Mansion/M_Mansion_RedWineLiquid.mat";
        private const string CrystalWineGlassMeshPath = "Assets/Art/Mansion/Models/Dining/Mesh_Mansion_CrystalWineGlass.asset";
        private const string RedWineLiquidMeshPath    = "Assets/Art/Mansion/Models/Dining/Mesh_Mansion_RedWineLiquid.asset";
        private const string BottleWineLiquidMeshPath = "Assets/Art/Mansion/Models/Dining/Mesh_Mansion_BottleWineLiquid.asset";
        private const string BanquetGroupName = "DiningTable_BanquetDecor";
        private const string CandleWaxMatPath  = "Assets/Art/Mansion/M_Mansion_CandleWax.mat";
        private const string CandleWickMatPath = "Assets/Art/Mansion/M_Mansion_CandleWick.mat";
        private const string CandleFlameMatPath = "Assets/Art/Mansion/M_Mansion_CandleFlame.mat";
        private const string CandleHaloMatPath  = "Assets/Art/Mansion/M_Mansion_CandleHalo.mat";
        private const string CandleHaloTexPath  = "Assets/Art/Mansion/TexturesPBR/T_CandleHalo_Soft.png";
        private const string CandleFlameMeshPath = "Assets/Art/Mansion/Models/Dining/Mesh_Mansion_CandleFlame.asset";
        private const string ClothExtractedTexDir = "Assets/Art/Mansion/Models/Dining/Textures";
        private const string DiningSetRootName = "DiningRoom_CenterSet";
        private const string ClothInstanceName = "Prop_Dining_Tablecloth";
        private const string CandelabraInstanceName = "Prop_Dining_Candelabra";

        private const float CandelabraTargetHeight = 0.58f; // Grand 1950s dining centerpiece (~58cm tall including center candle!)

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

            // 6b. Place lit 7-candle Antique Brass Candelabra on the center of the Dining Table if Candelabra.glb exists
            PlaceCandelabraInstance(setRoot, new Vector3(SetCenterXZ.x, tableTopWorldY + ClothTopLift + 0.001f, SetCenterXZ.z + 0.16f));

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

        /// <summary>
        /// Standalone 1-click tool: builds PF_Dining_Candelabra.prefab from Candelabra.glb with aged beeswax candles,
        /// 7 animated 3D URP teardrop flames + soft billboard halos + 1 shared Perlin-flickering warm Point Light
        /// (with [E] blow-out / relight & Doctor-draft flutter!), and places it flush on top of the Dining Tablecloth.
        /// </summary>
        public static void PlaceLitCandelabraOnDiningTable()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi đặt chân nến vào Phòng Ăn để lưu scene sạch sẽ.", "OK");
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

            // Detect exact live Dining Table / Tablecloth top surface so Candelabra sits 100% flush on the cloth!
            GameObject tableGo = GameObject.Find("Prop_Dining_WalnutTable");
            GameObject clothGo = GameObject.Find(ClothInstanceName);
            Transform parent = GameObject.Find(DiningSetRootName)?.transform
                               ?? tableGo?.transform.parent
                               ?? GameObject.Find("Props_F1")?.transform;

            Vector3 placePos = new Vector3(SetCenterXZ.x, FloorTopY + RugThickness + TableHeightY + ClothTopLift + 0.001f, SetCenterXZ.z + 0.16f);
            if (tableGo != null)
            {
                Bounds tb = MeasureBounds(tableGo);
                float topY = tb.max.y + ClothTopLift;
                if (clothGo != null)
                {
                    Bounds cb = MeasureBounds(clothGo);
                    if (cb.size.sqrMagnitude > 1e-4f)
                        topY = Mathf.Max(tb.max.y, cb.max.y);
                }
                placePos = new Vector3(tb.center.x, topY + 0.001f, tb.center.z + 0.16f);
            }

            int flameCount = PlaceCandelabraInstance(parent, placePos);
            if (flameCount <= 0)
            {
                Debug.LogError("[MansionDiningSetPlacer] Không tìm thấy Candelabra.glb tại " + CandelabraGlbPath);
                return;
            }

            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionDiningSetPlacer] DONE! Placed {CandelabraInstanceName} with {flameCount} animated 3D candle flames + soft halos + warm flickering Point Light at {placePos:F2} | Baked {bakedProbes} probes.");
        }

        /// <summary>
        /// 1-click Dining Room banquet decorator:
        /// - Creates realistic URP Forward+ Fresnel glass materials for WineBottle.glb (dark emerald Bordeaux glass, preserving label & cap)
        ///   and Crystal Wine Glasses (auto-uses WineGlass.glb/.fbx if non-empty, otherwise generates a smooth lathe-turned 3D crystal goblet!)
        /// - Splits Cutlery.glb into flat-laid Antique Silver Fork, Knife & Spoon prefabs
        /// - Stages 6 full 1950s abandoned dinner place settings (Plates, Forks, Knives, Spoons, Crystal Wine Glasses with red wine, 3 Wine Bottles —
        ///   with 1 tipped wine glass & 1 tipped bottle for horror storytelling!) flush on top of the Dining Tablecloth.
        /// </summary>
        public static void DecorateDiningTableBanquet()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi trang trí bàn ăn để lưu scene sạch sẽ.", "OK");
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

            Material bottleGlassMat  = GetOrCreateWineBottleGlassMaterial();
            Material crystalGlassMat = GetOrCreateCrystalWineGlassMaterial();
            Material redWineMat      = GetOrCreateRedWineLiquidMaterial();

            GameObject bottlePrefab = BuildWineBottlePrefab(bottleGlassMat, redWineMat);
            GameObject glassPrefab  = BuildWineGlassPrefab(crystalGlassMat, out bool usedCustomGlassModel);
            GameObject forkPrefab   = BuildCutleryPiecePrefab("Cutlery_Fork",  ForkPrefabPath,  "PF_Dining_CutleryFork",  "Nĩa Bạc Cổ",  0.20f, flipFaceUp: true);
            GameObject knifePrefab  = BuildCutleryPiecePrefab("Cutlery_Knife", KnifePrefabPath, "PF_Dining_CutleryKnife", "Dao Bạc Cổ",  0.23f, flipFaceUp: false);
            GameObject spoonPrefab  = BuildCutleryPiecePrefab("Cutlery_Spoon", SpoonPrefabPath, "PF_Dining_CutlerySpoon", "Thìa Bạc Cổ", 0.19f, flipFaceUp: true);
            GameObject platePrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(PlatePrefabPath);

            // Detect live Dining Table + Tablecloth exact center & top Y
            GameObject tableGo = GameObject.Find("Prop_Dining_WalnutTable");
            GameObject clothGo = GameObject.Find(ClothInstanceName);
            Transform parent = GameObject.Find(DiningSetRootName)?.transform
                               ?? tableGo?.transform.parent
                               ?? GameObject.Find("Props_F1")?.transform;

            Vector3 tableCenter = SetCenterXZ;
            float surfaceY = FloorTopY + RugThickness + TableHeightY + ClothTopLift;
            if (tableGo != null)
            {
                Bounds tb = MeasureBounds(tableGo);
                tableCenter = new Vector3(tb.center.x, 0f, tb.center.z);
                surfaceY = tb.max.y + ClothTopLift;
                if (clothGo != null)
                {
                    Bounds cb = MeasureBounds(clothGo);
                    if (cb.size.sqrMagnitude > 1e-4f)
                        surfaceY = Mathf.Max(tb.max.y, cb.max.y);
                }
            }

            GameObject existing = GameObject.Find(BanquetGroupName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            Transform banquetRoot = new GameObject(BanquetGroupName).transform;
            if (parent != null) banquetRoot.SetParent(parent, false);
            banquetRoot.position = Vector3.zero;
            banquetRoot.rotation = Quaternion.identity;
            banquetRoot.localScale = Vector3.one;

            // Keep Key_Mother slightly tucked between center and plate so it never overlaps plates or candelabra
            GameObject keyMother = GameObject.Find("Key_Mother");
            if (keyMother != null)
            {
                keyMother.transform.position = new Vector3(tableCenter.x - 0.14f, surfaceY + 0.035f, tableCenter.z - 0.12f);
                EditorUtility.SetDirty(keyMother.transform);
            }

            int placed = 0;
            float[] zSlots = { -0.92f, 0.00f, +0.92f };
            float seatOffsetX = 0.42f; // comfortably near table edge (half-width = 0.67m)

            // 1. Six full 1950s dining place settings (3 West side facing East, 3 East side facing West)
            for (int side = 0; side < 2; side++)
            {
                bool isWest = side == 0;
                float dirX = isWest ? -1f : 1f;
                // Guest facing direction into the table: West guest faces +X (yaw +90), East guest faces -X (yaw -90)
                float guestYaw = isWest ? 90f : -90f;
                // Guest's RIGHT vector along the table Z axis: West guest's right is -Z, East guest's right is +Z
                float rightZ = isWest ? -1f : 1f;

                for (int i = 0; i < zSlots.Length; i++)
                {
                    string seatTag = (isWest ? "W" : "E") + i;
                    float sx = tableCenter.x + dirX * seatOffsetX;
                    float sz = tableCenter.z + zSlots[i];
                    bool isAbandonedSeat = isWest && i == 1; // Matches the hastily pulled-out chair ChairW_1!

                    // A) Antique Porcelain Plate (breakable!)
                    if (platePrefab != null)
                    {
                        float plateNudge = isAbandonedSeat ? 0.03f : 0f;
                        placed += SpawnOnTableSurface(platePrefab, banquetRoot, $"Banquet_Plate_{seatTag}",
                            new Vector3(sx + dirX * plateNudge, surfaceY, sz),
                            Quaternion.Euler(0f, guestYaw + (i * 11f - 9f), 0f), surfaceY);
                    }

                    // B) Antique Silver Fork (to the guest's LEFT of the plate)
                    if (forkPrefab != null)
                    {
                        float forkTwist = isAbandonedSeat ? 14f : (i - 1) * 2.5f;
                        placed += SpawnOnTableSurface(forkPrefab, banquetRoot, $"Banquet_Fork_{seatTag}",
                            new Vector3(sx, surfaceY, sz - rightZ * 0.185f),
                            Quaternion.Euler(0f, guestYaw + forkTwist, 0f), surfaceY);
                    }

                    // C) Antique Silver Knife (to the guest's RIGHT of the plate)
                    if (knifePrefab != null)
                    {
                        float knifeTwist = isAbandonedSeat ? -18f : (1 - i) * 2f;
                        placed += SpawnOnTableSurface(knifePrefab, banquetRoot, $"Banquet_Knife_{seatTag}",
                            new Vector3(sx, surfaceY, sz + rightZ * 0.180f),
                            Quaternion.Euler(0f, guestYaw + knifeTwist, 0f), surfaceY);
                    }

                    // D) Antique Silver Spoon (outside the knife on the guest's RIGHT)
                    if (spoonPrefab != null)
                    {
                        placed += SpawnOnTableSurface(spoonPrefab, banquetRoot, $"Banquet_Spoon_{seatTag}",
                            new Vector3(sx - dirX * 0.01f, surfaceY, sz + rightZ * 0.245f),
                            Quaternion.Euler(0f, guestYaw + (i - 1) * 3f, 0f), surfaceY);
                    }

                    // E) Crystal Wine Glass (upper-right of the plate; tipped over naturally on its side at the abandoned seat!)
                    if (glassPrefab != null)
                    {
                        Vector3 gPos = new Vector3(sx - dirX * 0.165f, surfaceY, sz + rightZ * 0.165f);
                        Quaternion gRot = isAbandonedSeat
                            ? Quaternion.Euler(0f, guestYaw + 38f, 79f) // natural resting angle where both foot edge & bowl rim touch cloth!
                            : Quaternion.Euler(0f, guestYaw + i * 25f, 0f);
                        GameObject glassInst = SpawnOnTableSurfaceReturn(glassPrefab, banquetRoot, $"Banquet_WineGlass_{seatTag}", gPos, gRot, surfaceY);
                        if (glassInst != null)
                        {
                            placed++;
                            // Add a creepy half-drunk measure of deep crimson red wine inside 3 upright glasses!
                            if (!isAbandonedSeat && (i == 0 || (isWest && i == 2)) && redWineMat != null)
                                AddWineLiquidToGlass(glassInst, redWineMat);
                        }
                    }
                }
            }

            // 2. Three Vintage Bordeaux Wine Bottles (breakable & pickable!) flanking the Candelabra centerpiece
            if (bottlePrefab != null)
            {
                // Upright bottle North-East of Candelabra
                placed += SpawnOnTableSurface(bottlePrefab, banquetRoot, "Banquet_WineBottle_NE",
                    new Vector3(tableCenter.x + 0.14f, surfaceY, tableCenter.z + 0.54f),
                    Quaternion.Euler(0f, -35f, 0f), surfaceY);

                // Upright bottle South-West of Candelabra
                placed += SpawnOnTableSurface(bottlePrefab, banquetRoot, "Banquet_WineBottle_SW",
                    new Vector3(tableCenter.x - 0.16f, surfaceY, tableCenter.z - 0.44f),
                    Quaternion.Euler(0f, 118f, 0f), surfaceY);

                // Tipped-over bottle near the South-East dining edge (subtle 1950s horror storytelling!)
                placed += SpawnOnTableSurface(bottlePrefab, banquetRoot, "Banquet_WineBottle_Tipped",
                    new Vector3(tableCenter.x + 0.10f, surfaceY, tableCenter.z - 0.68f),
                    Quaternion.Euler(0f, 52f, 87f), surfaceY);
            }

            EditorUtility.SetDirty(banquetRoot.gameObject);
            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            string glassNote = usedCustomGlassModel
                ? "used custom WineGlass model"
                : "generated smooth 3D Crystal Goblet (WineGlass.fbx was empty 4KB — re-export from Blender anytime and re-run!)";
            Debug.Log($"[MansionDiningSetPlacer] DONE! Decorated Dining Table with {placed} items (6 place settings: Plates, Forks, Knives, Spoons, Crystal Wine Glasses + 3 Vintage Wine Bottles) | {glassNote} | Baked {bakedProbes} probes.");
        }

        /// <summary>
        /// 1-click tool: imports ServingTrolley.fbx with extracted PBR textures, normalizes to authentic 0.88m height,
        /// auto-detects the exact wooden top & bottom tray elevations (wood_table_001) to add open-shelf colliders,
        /// places Prop_Dining_ServingTrolley beside the Kitchen <-> Dining Room doorway in MansionMap.unity,
        /// decorates BOTH shelves with interactive tea & wine service (Teapot, Teacups, Plates, Wine Bottles, Crystal Glasses, Spoon),
        /// and rebuilds NavMesh + Reflection Probes.
        /// </summary>
        public static void PlaceAndDecorateServingTrolley()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi đặt xe đẩy phục vụ vào Phòng Ăn để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EnsureFolder(PrefabDir);

            // 1. Extract embedded textures, build 4 authentic URP PBR materials & remap them onto ServingTrolley.fbx!
            ConfigureServingTrolleyFbxImport(
                out Material trolleyWoodMat,
                out Material trolleyBrassMat,
                out Material trolleyWheelMat,
                out Material trolleyHandleMat);

            // 2. Build upright, textured Serving Trolley prefab & auto-detect exact horizontal upper & lower wooden trays!
            GameObject trolleyPrefab = BuildServingTrolleyPrefab(
                trolleyWoodMat, trolleyBrassMat, trolleyWheelMat, trolleyHandleMat,
                out Bounds topTrayBounds,
                out bool hasLowerTray,
                out Bounds lowerTrayBounds);

            if (trolleyPrefab == null)
            {
                Debug.LogError("[MansionDiningSetPlacer] Không tìm thấy ServingTrolley.fbx tại " + TrolleyFbxPath);
                return;
            }

            // 3. Open MansionMap.unity if not active
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 4. Place cleanly in North-West Dining Room right beside the Kitchen <-> Dining Room doorway (X=-15, Z=+5)
            //    with generous walkways around the Dining Rug, Table, and Kitchen Door!
            Transform propsF1 = GameObject.Find("Props_F1")?.transform ?? GameObject.Find("MansionMap_Root")?.transform;
            GameObject existing = GameObject.Find(TrolleyInstanceName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            GameObject trolleyInst = (GameObject)PrefabUtility.InstantiatePrefab(trolleyPrefab, propsF1);
            trolleyInst.name = TrolleyInstanceName;
            trolleyInst.transform.position = new Vector3(-17.35f, FloorTopY, 4.05f);
            trolleyInst.transform.rotation = Quaternion.Euler(0f, 152f, 0f); // angled naturally toward the Dining Table!
            trolleyInst.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(trolleyInst);

            // 5. Decorate the Serving Trolley shelves with interactive antique tea & wine service!
            int decorCount = DecorateServingTrolleyShelves(trolleyInst, topTrayBounds, hasLowerTray, lowerTrayBounds);

            // 6. Rebuild NavMesh so Doctor AI navigates cleanly around the trolley
            var navSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
                navSurface.BuildNavMesh();

            // 7. Re-bake Reflection Probes & save scene
            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log($"[MansionDiningSetPlacer] DONE! Placed {TrolleyInstanceName} beside Kitchen doorway with {decorCount} interactive tea & wine props (topShelfY={topTrayBounds.max.y:F3}m, lowerShelf={(hasLowerTray ? lowerTrayBounds.max.y.ToString("F3") + "m" : "none")}) | NavMesh rebuilt | Baked {bakedProbes} probes.");
        }

        private static void ConfigureServingTrolleyFbxImport(
            out Material woodMat,
            out Material brassMat,
            out Material wheelMat,
            out Material handleMat)
        {
            woodMat = brassMat = wheelMat = handleMat = null;

            var mi = AssetImporter.GetAtPath(TrolleyFbxPath) as ModelImporter;
            if (mi == null) return;

            EnsureFolder(TrolleyTexDir);
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.addCollider = false;
            mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;

            try { mi.ExtractTextures(TrolleyTexDir); } catch { /* textures already extracted */ }
            mi.SaveAndReimport();

            // Configure extracted textures (NormalMap on *_nor*, linear on *_rough*, crisp 2K cap!)
            string fullTexDir = Path.GetFullPath(TrolleyTexDir);
            if (Directory.Exists(fullTexDir))
            {
                foreach (var f in Directory.GetFiles(fullTexDir))
                {
                    if (f.EndsWith(".meta")) continue;
                    string lower = Path.GetFileName(f).ToLowerInvariant();
                    string assetPath = TrolleyTexDir + "/" + Path.GetFileName(f);
                    var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (ti == null) continue;

                    bool dirty = false;
                    if (lower.Contains("_nor") || lower.Contains("normal"))
                    {
                        if (ti.textureType != TextureImporterType.NormalMap)
                        {
                            ti.textureType = TextureImporterType.NormalMap;
                            dirty = true;
                        }
                    }
                    else if (lower.Contains("_rough") || lower.Contains("roughness"))
                    {
                        if (ti.sRGBTexture)
                        {
                            ti.sRGBTexture = false;
                            dirty = true;
                        }
                    }
                    if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; dirty = true; }
                    if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
                    if (dirty) ti.SaveAndReimport();
                }
            }

            // Build explicit URP Lit PBR materials wired directly to the 4 extracted texture sets
            Texture2D woodDiff  = LoadFirstTextureMatching(TrolleyTexDir, "wood_table_001_diff");
            Texture2D woodNor   = LoadFirstTextureMatching(TrolleyTexDir, "wood_table_001_nor");
            Texture2D brassTex  = LoadFirstTextureMatching(TrolleyTexDir, "9fa2cb39b3f58842");
            Texture2D wheelTex  = LoadFirstTextureMatching(TrolleyTexDir, "a332c87cc5c8c79b");
            Texture2D handleTex = LoadFirstTextureMatching(TrolleyTexDir, "656ee0fd4c7e993c");

            woodMat   = CreateOrUpdateTrolleyMaterial(TrolleyWoodMatPath,   woodDiff,  woodNor, new Color(0.84f, 0.78f, 0.72f, 1f), metallic: 0.0f,  smoothness: 0.44f, bumpScale: 1.15f);
            brassMat  = CreateOrUpdateTrolleyMaterial(TrolleyBrassMatPath,  brassTex,  null,    new Color(0.95f, 0.90f, 0.80f, 1f), metallic: 0.76f, smoothness: 0.58f, bumpScale: 1.0f);
            wheelMat  = CreateOrUpdateTrolleyMaterial(TrolleyWheelMatPath,  wheelTex,  null,    Color.white,                        metallic: 0.22f, smoothness: 0.36f, bumpScale: 1.0f);
            handleMat = CreateOrUpdateTrolleyMaterial(TrolleyHandleMatPath, handleTex, null,    Color.white,                        metallic: 0.28f, smoothness: 0.48f, bumpScale: 1.0f);

            // Remap all 4 material slots directly on ServingTrolley.fbx
            mi = AssetImporter.GetAtPath(TrolleyFbxPath) as ModelImporter;
            if (mi != null)
            {
                if (woodMat != null)   mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "wood_table_001"), woodMat);
                if (brassMat != null)  mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_Xedong"),     brassMat);
                if (wheelMat != null)  mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "banhxe"),         wheelMat);
                if (handleMat != null) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "CanTayCam"),      handleMat);
                mi.SaveAndReimport();
            }
        }

        private static Texture2D LoadFirstTextureMatching(string assetDir, string substring)
        {
            string fullDir = Path.GetFullPath(assetDir);
            if (!Directory.Exists(fullDir)) return null;
            foreach (var f in Directory.GetFiles(fullDir))
            {
                if (f.EndsWith(".meta")) continue;
                string name = Path.GetFileName(f);
                if (name.IndexOf(substring, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(assetDir + "/" + name);
                    if (tex != null) return tex;
                }
            }
            return null;
        }

        private static Material CreateOrUpdateTrolleyMaterial(
            string matPath,
            Texture2D albedo,
            Texture2D normalMap,
            Color tint,
            float metallic,
            float smoothness,
            float bumpScale)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != urpLit) mat.shader = urpLit;

            mat.SetColor("_BaseColor", tint);
            if (albedo != null)
            {
                mat.SetTexture("_BaseMap", albedo);
                mat.SetTextureScale("_BaseMap", Vector2.one);
                mat.SetTextureOffset("_BaseMap", Vector2.zero);
            }
            if (normalMap != null)
            {
                mat.SetTexture("_BumpMap", normalMap);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildServingTrolleyPrefab(
            Material woodMat,
            Material brassMat,
            Material wheelMat,
            Material handleMat,
            out Bounds topTrayBounds,
            out bool hasLowerTray,
            out Bounds lowerTrayBounds)
        {
            topTrayBounds = new Bounds(new Vector3(0f, 0.72f, 0f), new Vector3(0.55f, 0.02f, 0.85f));
            hasLowerTray = false;
            lowerTrayBounds = new Bounds();

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(TrolleyFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_ServingTrolley");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // 1. Auto-detect TRUE upright axis directly from the 4 wheels (Wheel_Rear* & Caster_Wheel_*) -> trolley center!
            //    Fixes Blender Z-up sideways FBX orientation 100% automatically so all 4 wheels sit on the floor & shelves lie flat!
            Bounds rawAll = MeasureBounds(root);
            Bounds wheelsB = new Bounds();
            bool hasWheels = false;
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                string n = mf.gameObject.name.ToLowerInvariant();
                if (n.Contains("wheel") || n.Contains("caster"))
                {
                    Bounds wb = MeasureSingleMeshWorldBounds(mf);
                    if (wb.size.sqrMagnitude > 1e-6f)
                    {
                        if (!hasWheels) { wheelsB = wb; hasWheels = true; }
                        else wheelsB.Encapsulate(wb);
                    }
                }
            }
            if (hasWheels)
            {
                Vector3 rawUp = rawAll.center - wheelsB.center;
                Vector3 cardinalUp = DominantCardinalAxis(rawUp);
                if (Vector3.Dot(cardinalUp, Vector3.up) < 0.99f)
                {
                    holder.localRotation = Quaternion.FromToRotation(cardinalUp, Vector3.up);
                }
            }

            // 2. Align cart length cleanly along Z while preserving exact upright orientation!
            Bounds uprightB = MeasureBounds(root);
            if (uprightB.size.x > uprightB.size.z * 1.05f)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f) * holder.localRotation;

            // 3. Uniform scale to authentic 0.88m 1950s serving trolley height
            Bounds oriented = MeasureBounds(root);
            float scale = TrolleyTargetHeight / Mathf.Max(0.01f, oriented.size.y);
            holder.localScale = Vector3.one * scale;

            // 4. Pivot cleanly at bottom-center (Y = 0 right where all 4 wheels touch the wooden floor!)
            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            // 5. Explicitly bind our 4 URP PBR materials on every MeshRenderer (guarantees zero white fallback materials!)
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (mn.Contains("wood") && woodMat != null) { mats[i] = woodMat; changed = true; }
                    else if ((mn.Contains("xedong") || mn.Contains("brass")) && brassMat != null) { mats[i] = brassMat; changed = true; }
                    else if ((mn.Contains("banhxe") || mn.Contains("wheel")) && wheelMat != null) { mats[i] = wheelMat; changed = true; }
                    else if ((mn.Contains("taycam") || mn.Contains("handle")) && handleMat != null) { mats[i] = handleMat; changed = true; }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            // 6. Auto-detect exact horizontal upper & lower wooden shelf trays from the wood submesh!
            DetectTrolleyWoodenTrays(root, out topTrayBounds, out hasLowerTray, out lowerTrayBounds);

            // Add clean open-shelf colliders so Player & Doctor AI don't walk through the cart,
            // while BOTH shelves stay 100% open to [E] pickups AND catch placed/dropped dishes accurately!
            Bounds fullB = MeasureBounds(root);
            GameObject colGo = new GameObject("TrolleyColliders");
            colGo.transform.SetParent(root.transform, false);
            colGo.transform.localPosition = Vector3.zero;
            colGo.transform.localRotation = Quaternion.identity;
            colGo.transform.localScale = Vector3.one;

            // Top wooden tray collider
            var topCol = colGo.AddComponent<BoxCollider>();
            float topThick = Mathf.Clamp(topTrayBounds.size.y, 0.016f, 0.045f);
            topCol.center = new Vector3(topTrayBounds.center.x, topTrayBounds.max.y - topThick * 0.5f, topTrayBounds.center.z);
            topCol.size = new Vector3(topTrayBounds.size.x, topThick, topTrayBounds.size.z);

            if (hasLowerTray)
            {
                var lowCol = colGo.AddComponent<BoxCollider>();
                float lowThick = Mathf.Clamp(lowerTrayBounds.size.y, 0.016f, 0.045f);
                lowCol.center = new Vector3(lowerTrayBounds.center.x, lowerTrayBounds.max.y - lowThick * 0.5f, lowerTrayBounds.center.z);
                lowCol.size = new Vector3(lowerTrayBounds.size.x, lowThick, lowerTrayBounds.size.z);
            }

            // Thin wheel/base collider at bottom for solid NavMesh & player foot collision without enclosing the shelves
            var baseCol = colGo.AddComponent<BoxCollider>();
            float baseH = hasLowerTray ? Mathf.Max(0.12f, lowerTrayBounds.min.y) : 0.24f;
            baseCol.center = new Vector3(fullB.center.x, baseH * 0.5f, fullB.center.z);
            baseCol.size = new Vector3(fullB.size.x * 0.88f, baseH, fullB.size.z * 0.88f);

            MarkStaticVisual(holder.gameObject);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, TrolleyPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// Uses an area-weighted Y histogram of flat upward-facing wooden triangles (normal.y > 0.92)
        /// so the TWO largest horizontal surface peaks are ALWAYS the true upper & lower wooden trays
        /// (100% immune to small turned-wood decorative rings on the corner posts!).
        /// </summary>
        private static void DetectTrolleyWoodenTrays(
            GameObject root,
            out Bounds topTray,
            out bool hasLower,
            out Bounds lowerTray)
        {
            Bounds fullB = MeasureBounds(root);
            float h = Mathf.Max(0.2f, fullB.size.y);

            const int numBins = 220; // ~5mm vertical resolution on a 1.12m trolley
            float[] binArea = new float[numBins];
            var flatTris = new List<(Vector3 a, Vector3 b, Vector3 c, float y, float area)>();

            // Collect upward-facing horizontal triangles from the wood submesh first
            CollectUpwardTrayTriangles(root, woodOnly: true, fullB, binArea, flatTris);
            if (flatTris.Count < 8)
            {
                System.Array.Clear(binArea, 0, binArea.Length);
                flatTris.Clear();
                CollectUpwardTrayTriangles(root, woodOnly: false, fullB, binArea, flatTris);
            }

            if (flatTris.Count < 4)
            {
                topTray = new Bounds(new Vector3(fullB.center.x, fullB.min.y + h * 0.76f, fullB.center.z),
                    new Vector3(fullB.size.x * 0.78f, 0.025f, fullB.size.z * 0.74f));
                hasLower = true;
                lowerTray = new Bounds(new Vector3(fullB.center.x, fullB.min.y + h * 0.24f, fullB.center.z),
                    new Vector3(fullB.size.x * 0.76f, 0.025f, fullB.size.z * 0.72f));
                return;
            }

            // Smooth bins slightly with neighbor +/-1 so tiny mesh Y variance merges into one clean tray peak
            float[] smoothArea = new float[numBins];
            for (int i = 0; i < numBins; i++)
            {
                float s = binArea[i];
                if (i > 0) s += binArea[i - 1] * 0.5f;
                if (i < numBins - 1) s += binArea[i + 1] * 0.5f;
                smoothArea[i] = s;
            }

            // Peak 1: largest horizontal wooden area overall
            int peak1 = -1;
            float peak1Val = 0f;
            for (int i = 0; i < numBins; i++)
            {
                if (smoothArea[i] > peak1Val) { peak1Val = smoothArea[i]; peak1 = i; }
            }

            // Peak 2: largest horizontal wooden area at least 22% of trolley height away from Peak 1
            int minSepBins = Mathf.Max(20, Mathf.RoundToInt(numBins * 0.22f));
            int peak2 = -1;
            float peak2Val = 0f;
            for (int i = 0; i < numBins; i++)
            {
                if (Mathf.Abs(i - peak1) < minSepBins) continue;
                if (smoothArea[i] > peak2Val) { peak2Val = smoothArea[i]; peak2 = i; }
            }

            bool foundSecond = peak2 >= 0 && peak2Val >= peak1Val * 0.22f;
            int topBin = peak1;
            int lowBin = peak2;
            if (foundSecond && lowBin > topBin)
            {
                int tmp = topBin; topBin = lowBin; lowBin = tmp;
            }

            float topTargetY = fullB.min.y + ((topBin + 0.5f) / numBins) * h;
            topTray = ComputeTrayBoundsNearY(flatTris, topTargetY, 0.018f, fullB);

            if (foundSecond)
            {
                float lowTargetY = fullB.min.y + ((lowBin + 0.5f) / numBins) * h;
                lowerTray = ComputeTrayBoundsNearY(flatTris, lowTargetY, 0.018f, fullB);
                hasLower = lowerTray.size.x > 0.18f && lowerTray.size.z > 0.18f;
            }
            else
            {
                hasLower = false;
                lowerTray = new Bounds();
            }
        }

        private static void CollectUpwardTrayTriangles(
            GameObject root,
            bool woodOnly,
            Bounds fullB,
            float[] binArea,
            List<(Vector3 a, Vector3 b, Vector3 c, float y, float area)> outTris)
        {
            float h = Mathf.Max(0.2f, fullB.size.y);
            int numBins = binArea.Length;

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                if (m == null || mr == null) continue;

                var mats = mr.sharedMaterials;
                var verts = m.vertices;
                Transform t = mf.transform;

                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    if (woodOnly)
                    {
                        string mName = (sm < mats.Length && mats[sm] != null) ? mats[sm].name.ToLowerInvariant() : "";
                        if (!mName.Contains("wood")) continue;
                    }

                    int[] tris = m.GetTriangles(sm);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        Vector3 a = t.TransformPoint(verts[tris[i]]);
                        Vector3 b = t.TransformPoint(verts[tris[i + 1]]);
                        Vector3 c = t.TransformPoint(verts[tris[i + 2]]);
                        Vector3 cross = Vector3.Cross(b - a, c - a);
                        float mag = cross.magnitude;
                        if (mag < 1e-7f) continue;

                        Vector3 n = cross / mag;
                        if (n.y < 0.92f) continue; // strictly flat horizontal upward-facing shelf tops!

                        float cy = (a.y + b.y + c.y) / 3f;
                        float normY = (cy - fullB.min.y) / h;
                        if (normY < 0.10f || normY > 0.92f) continue;

                        float area = mag * 0.5f;
                        int bin = Mathf.Clamp(Mathf.FloorToInt(normY * numBins), 0, numBins - 1);
                        binArea[bin] += area;
                        outTris.Add((a, b, c, cy, area));
                    }
                }
            }
        }

        private static Bounds ComputeTrayBoundsNearY(
            List<(Vector3 a, Vector3 b, Vector3 c, float y, float area)> flatTris,
            float targetY,
            float toleranceY,
            Bounds fallbackB)
        {
            bool init = false;
            Bounds res = new Bounds();
            double weightedY = 0.0, totalArea = 0.0;

            for (int i = 0; i < flatTris.Count; i++)
            {
                var tr = flatTris[i];
                if (Mathf.Abs(tr.y - targetY) > toleranceY) continue;
                weightedY += tr.y * tr.area;
                totalArea += tr.area;
                if (!init) { res = new Bounds(tr.a, Vector3.zero); init = true; }
                else res.Encapsulate(tr.a);
                res.Encapsulate(tr.b);
                res.Encapsulate(tr.c);
            }

            if (!init)
                return new Bounds(new Vector3(fallbackB.center.x, targetY, fallbackB.center.z),
                    new Vector3(fallbackB.size.x * 0.75f, 0.02f, fallbackB.size.z * 0.72f));

            // Use the exact area-weighted flat tray plane Y as max.y so no raised rim lip skews item height!
            float exactSurfaceY = totalArea > 1e-6 ? (float)(weightedY / totalArea) : targetY;
            Vector3 min = res.min;
            Vector3 max = res.max;
            max.y = exactSurfaceY;
            min.y = exactSurfaceY - 0.022f;
            res.SetMinMax(min, max);
            return res;
        }

        private static int DecorateServingTrolleyShelves(
            GameObject trolleyInst,
            Bounds topTrayLocal,
            bool hasLowerTray,
            Bounds lowerTrayLocal)
        {
            if (trolleyInst == null) return 0;

            // Load (or build if missing) our existing interactive antique tea & wine prefabs!
            Material bottleGlassMat  = GetOrCreateWineBottleGlassMaterial();
            Material crystalGlassMat = GetOrCreateCrystalWineGlassMaterial();
            Material redWineMat      = GetOrCreateRedWineLiquidMaterial();

            GameObject bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WineBottlePrefabPath) ?? BuildWineBottlePrefab(bottleGlassMat, redWineMat);
            GameObject glassPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(WineGlassPrefabPath)  ?? BuildWineGlassPrefab(crystalGlassMat, out _);
            GameObject teapotPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TeapotPrefabPath);
            GameObject teacupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TeacupPrefabPath);
            GameObject platePrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(PlatePrefabPath);
            GameObject spoonPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(SpoonPrefabPath) ?? BuildCutleryPiecePrefab("Cutlery_Spoon", SpoonPrefabPath, "PF_Dining_CutlerySpoon", "Thìa Bạc Cổ", 0.19f, flipFaceUp: true);

            Transform oldGroup = trolleyInst.transform.Find(TrolleyDecorGroupName);
            if (oldGroup != null) UnityEngine.Object.DestroyImmediate(oldGroup.gameObject);

            Transform decorRoot = new GameObject(TrolleyDecorGroupName).transform;
            decorRoot.SetParent(trolleyInst.transform, false);
            decorRoot.localPosition = Vector3.zero;
            decorRoot.localRotation = Quaternion.identity;
            decorRoot.localScale = Vector3.one;

            int count = 0;

            // ===================== UPPER TRAY: Afternoon Tea & Wine Service (clean spacious layout, zero overlap!) =====================
            float topY = topTrayLocal.max.y;
            float tx = topTrayLocal.center.x;
            float tz = topTrayLocal.center.z;
            float halfW = Mathf.Max(0.18f, topTrayLocal.extents.x - 0.10f);
            float halfL = Mathf.Max(0.24f, topTrayLocal.extents.z - 0.11f);

            // 1. Hero Antique Teapot + 2 well-spaced Teacups + Silver Spoon on the front half of the upper tray
            if (teapotPrefab != null)
            {
                count += SpawnOnTrolleyTray(teapotPrefab, decorRoot, trolleyInst.transform, "Trolley_Top_Teapot",
                    new Vector3(tx - halfW * 0.34f, topY, tz + halfL * 0.42f), Quaternion.Euler(0f, -38f, 0f), topY);
            }
            if (teacupPrefab != null)
            {
                count += SpawnOnTrolleyTray(teacupPrefab, decorRoot, trolleyInst.transform, "Trolley_Top_Teacup_1",
                    new Vector3(tx + halfW * 0.52f, topY, tz + halfL * 0.62f), Quaternion.Euler(0f, 32f, 0f), topY);
                count += SpawnOnTrolleyTray(teacupPrefab, decorRoot, trolleyInst.transform, "Trolley_Top_Teacup_2",
                    new Vector3(tx + halfW * 0.56f, topY, tz + halfL * 0.04f), Quaternion.Euler(0f, -65f, 0f), topY);
            }
            if (spoonPrefab != null)
            {
                count += SpawnOnTrolleyTray(spoonPrefab, decorRoot, trolleyInst.transform, "Trolley_Top_Spoon",
                    new Vector3(tx + halfW * 0.08f, topY, tz + halfL * 0.78f), Quaternion.Euler(0f, 76f, 0f), topY);
            }

            // 2. Vintage Bordeaux Wine Bottle (with sloshing wine!) + 2 Crystal Wine Glasses on the back half of the upper tray
            if (bottlePrefab != null)
            {
                count += SpawnOnTrolleyTray(bottlePrefab, decorRoot, trolleyInst.transform, "Trolley_Top_WineBottle",
                    new Vector3(tx - halfW * 0.52f, topY, tz - halfL * 0.48f), Quaternion.Euler(0f, 24f, 0f), topY);
            }
            if (glassPrefab != null)
            {
                GameObject g1 = SpawnOnTrolleyTrayReturn(glassPrefab, decorRoot, trolleyInst.transform, "Trolley_Top_WineGlass_1",
                    new Vector3(tx + halfW * 0.14f, topY, tz - halfL * 0.40f), Quaternion.Euler(0f, 15f, 0f), topY);
                if (g1 != null)
                {
                    count++;
                    if (redWineMat != null) AddWineLiquidToGlass(g1, redWineMat);
                }

                GameObject g2 = SpawnOnTrolleyTrayReturn(glassPrefab, decorRoot, trolleyInst.transform, "Trolley_Top_WineGlass_2",
                    new Vector3(tx + halfW * 0.54f, topY, tz - halfL * 0.66f), Quaternion.Euler(0f, -42f, 0f), topY);
                if (g2 != null) count++;
            }

            // ===================== LOWER TRAY: Spare Wine Reserve & Stacked Plates =====================
            if (hasLowerTray)
            {
                float lowY = lowerTrayLocal.max.y;
                float lx = lowerTrayLocal.center.x;
                float lz = lowerTrayLocal.center.z;
                float lHalfW = Mathf.Max(0.16f, lowerTrayLocal.extents.x - 0.10f);
                float lHalfL = Mathf.Max(0.22f, lowerTrayLocal.extents.z - 0.11f);
                float headroom = topTrayLocal.min.y - lowY;

                // Spare Bordeaux Wine Bottles (stand upright cleanly when headroom >= 0.34m, + 1 laid horizontally!)
                if (bottlePrefab != null)
                {
                    bool canStandBottle = headroom >= 0.34f;
                    count += SpawnOnTrolleyTray(bottlePrefab, decorRoot, trolleyInst.transform, "Trolley_Low_WineBottle_1",
                        new Vector3(lx - lHalfW * 0.52f, lowY, lz - lHalfL * 0.44f),
                        canStandBottle ? Quaternion.Euler(0f, 55f, 0f) : Quaternion.Euler(0f, 18f, 88f), lowY);

                    count += SpawnOnTrolleyTray(bottlePrefab, decorRoot, trolleyInst.transform, "Trolley_Low_WineBottle_2",
                        new Vector3(lx + lHalfW * 0.18f, lowY, lz - lHalfL * 0.50f),
                        Quaternion.Euler(0f, 78f, 88f), lowY);
                }

                // Stack of 3 Antique Porcelain Plates + 1 Teacup spaced cleanly beside them
                if (platePrefab != null)
                {
                    float plateStep = 0.0115f;
                    for (int i = 0; i < 3; i++)
                    {
                        float py = lowY + i * plateStep;
                        count += SpawnOnTrolleyTray(platePrefab, decorRoot, trolleyInst.transform, $"Trolley_Low_PlateStack_{i + 1}",
                            new Vector3(lx + lHalfW * 0.30f, py, lz + lHalfL * 0.42f), Quaternion.Euler(0f, i * 19f, 0f), py);
                    }
                }
                if (teacupPrefab != null)
                {
                    count += SpawnOnTrolleyTray(teacupPrefab, decorRoot, trolleyInst.transform, "Trolley_Low_Teacup",
                        new Vector3(lx - lHalfW * 0.52f, lowY, lz + lHalfL * 0.48f), Quaternion.Euler(0f, -25f, 0f), lowY);
                }
            }

            EditorUtility.SetDirty(decorRoot.gameObject);
            return count;
        }

        private static int SpawnOnTrolleyTray(GameObject prefab, Transform parent, Transform trolleyRoot, string name, Vector3 localPos, Quaternion localRot, float trayLocalY)
        {
            return SpawnOnTrolleyTrayReturn(prefab, parent, trolleyRoot, name, localPos, localRot, trayLocalY) != null ? 1 : 0;
        }

        private static GameObject SpawnOnTrolleyTrayReturn(GameObject prefab, Transform parent, Transform trolleyRoot, string name, Vector3 localPos, Quaternion localRot, float trayLocalY)
        {
            if (prefab == null) return null;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.localPosition = localPos;
            inst.transform.localRotation = localRot;
            inst.transform.localScale = Vector3.one;

            // Snap lowest rendered vertex in trolley local space cleanly onto trayLocalY + 1mm!
            float minLocalY = float.PositiveInfinity;
            foreach (var mf in inst.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Transform t = mf.transform;
                foreach (var v in m.vertices)
                {
                    Vector3 lp = trolleyRoot.InverseTransformPoint(t.TransformPoint(v));
                    if (lp.y < minLocalY) minLocalY = lp.y;
                }
            }
            if (!float.IsInfinity(minLocalY))
            {
                Vector3 lp = inst.transform.localPosition;
                lp.y += (trayLocalY + 0.001f) - minLocalY;
                inst.transform.localPosition = lp;
            }

            EditorUtility.SetDirty(inst);
            return inst;
        }

        private static Vector3 DominantCardinalAxis(Vector3 v)
        {
            float ax = Mathf.Abs(v.x), ay = Mathf.Abs(v.y), az = Mathf.Abs(v.z);
            if (ay >= ax && ay >= az) return v.y >= 0f ? Vector3.up : Vector3.down;
            if (ax >= ay && ax >= az) return v.x >= 0f ? Vector3.right : Vector3.left;
            return v.z >= 0f ? Vector3.forward : Vector3.back;
        }

        /// <summary>
        /// 1-click tool:
        /// 1. Imports GrandfatherClock.fbx, extracts ONLY unique textures & deletes duplicate wood_table_001/MD5 textures.
        /// 2. Shares EXISTING materials directly (wood_table_001 -> M_Mansion_TrolleyWood.mat, Mat_Glass -> M_Mansion_CabinetGlass.mat)
        ///    so zero duplicate wood or glass materials are created.
        /// 3. Builds interactive 2.35m PF_Dining_GrandfatherClock (opening glass hood & trunk doors, swinging pendulum, ticking hands, tick-tock audio).
        /// 4. Places Prop_Dining_GrandfatherClock cleanly in the Dining Room (South-East East wall, balancing China Cabinet across the doorway).
        /// 5. Audits ALL Assets/Art/Mansion/*.mat files, merges 100% identical duplicate materials across MansionMap.unity + Prefabs + FBX remaps,
        ///    and deletes redundant duplicate .mat files (e.g., M_Mansion_WallUpper.mat -> M_Mansion_Wall.mat).
        /// </summary>
        public static void PlaceGrandfatherClockAndDeduplicateMaterials()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi đặt Đồng Hồ Quả Lắc & dọn trùng Material để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EnsureFolder(PrefabDir);

            // 1. Configure GrandfatherClock.fbx, share existing Wood & Glass materials, delete duplicate extracted textures!
            ConfigureGrandfatherClockFbxImport(
                out Material woodMat,
                out Material glassMat,
                out Material dialMat,
                out Material chainMat,
                out Material handsMat,
                out Material pendulumMat,
                out Material weightsMat,
                out List<string> sharedLog,
                out List<string> deletedTexLog);

            // 2. Build upright, interactive 2.35m Grandfather Clock prefab
            GameObject clockPrefab = BuildGrandfatherClockPrefab(
                woodMat, glassMat, dialMat, chainMat, handsMat, pendulumMat, weightsMat,
                out int doorCount, out bool hasPendulum, out bool hasHands);

            if (clockPrefab == null)
            {
                Debug.LogError("[MansionDiningSetPlacer] Không tìm thấy GrandfatherClock.fbx tại " + ClockFbxPath);
                return;
            }

            // 3. Open MansionMap.unity if not active
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            // 4. Place cleanly against Dining Room East wall (South section, flush against 0.08m Rosewood wainscoting,
            //    symmetrically balancing Prop_Dining_ChinaCabinet on the North half across the Z=+0.5 Corridor doorway!)
            Transform propsF1 = GameObject.Find("Props_F1")?.transform ?? GameObject.Find("MansionMap_Root")?.transform;
            GameObject existing = GameObject.Find(ClockInstanceName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            GameObject clockInst = (GameObject)PrefabUtility.InstantiatePrefab(clockPrefab, propsF1);
            clockInst.name = ClockInstanceName;
            clockInst.transform.position = new Vector3(-11.24f, FloorTopY, -2.55f);
            clockInst.transform.rotation = Quaternion.Euler(0f, -90f, 0f); // +Z clock face & glass doors face -X into Dining Room!
            clockInst.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(clockInst);

            // 5. Audit & merge/delete any 100% duplicate .mat files across Assets/Art/Mansion/ (rewiring scene + prefabs + FBXs!)
            List<string> mergedMatLog = DeduplicateMansionMaterials();

            // 6. Rebuild NavMesh around the clock body collider
            var navSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
                navSurface.BuildNavMesh();

            // 7. Re-bake Reflection Probes & save scene
            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log(
                $"[MansionDiningSetPlacer] DONE! Placed {ClockTargetHeight:F2}m {ClockInstanceName} " +
                $"({doorCount} interactive glass doors | pendulum={(hasPendulum ? "animated" : "none")} | hands={(hasHands ? "ticking" : "none")})\n" +
                $"  • Shared existing materials: {(sharedLog.Count > 0 ? string.Join(", ", sharedLog) : "none")}\n" +
                $"  • Deleted duplicate extracted textures ({deletedTexLog.Count}): {(deletedTexLog.Count > 0 ? string.Join(", ", deletedTexLog) : "none")}\n" +
                $"  • Merged & deleted duplicate .mat files ({mergedMatLog.Count}): {(mergedMatLog.Count > 0 ? string.Join("; ", mergedMatLog) : "none")}\n" +
                $"  • NavMesh rebuilt | Baked {bakedProbes} probes.");
        }

        private static void ConfigureGrandfatherClockFbxImport(
            out Material woodMat,
            out Material glassMat,
            out Material dialMat,
            out Material chainMat,
            out Material handsMat,
            out Material pendulumMat,
            out Material weightsMat,
            out List<string> sharedLog,
            out List<string> deletedTexLog)
        {
            woodMat = glassMat = dialMat = chainMat = handsMat = pendulumMat = weightsMat = null;
            sharedLog = new List<string>();
            deletedTexLog = new List<string>();

            var mi = AssetImporter.GetAtPath(ClockFbxPath) as ModelImporter;
            if (mi == null) return;

            EnsureFolder(ClockTexDir);
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.addCollider = false;
            mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;

            try { mi.ExtractTextures(ClockTexDir); } catch { /* textures already extracted */ }
            mi.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // Build MD5 map of ALL existing Dining textures outside ClockTexDir so we never keep duplicate files!
            var existingTexByMd5 = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            string diningTexRootFull = Path.GetFullPath("Assets/Art/Mansion/Models/Dining/Textures");
            string clockTexDirFull = Path.GetFullPath(ClockTexDir);
            if (Directory.Exists(diningTexRootFull))
            {
                foreach (var f in Directory.GetFiles(diningTexRootFull, "*.*", SearchOption.AllDirectories))
                {
                    if (f.EndsWith(".meta")) continue;
                    if (f.StartsWith(clockTexDirFull, System.StringComparison.OrdinalIgnoreCase)) continue;
                    string md5 = ComputeFileMd5(f);
                    if (!string.IsNullOrEmpty(md5) && !existingTexByMd5.ContainsKey(md5))
                    {
                        string relAsset = "Assets" + f.Substring(Path.GetFullPath("Assets").Length).Replace('\\', '/');
                        existingTexByMd5[md5] = relAsset;
                    }
                }
            }

            // First: ensure extensionless extracted images (e.g. Image_0_011, Image_2_010 from Blender FBX) get .png/.jpg
            //        so Unity imports them as Texture2D instead of DefaultAsset!
            if (Directory.Exists(clockTexDirFull))
            {
                bool renamedAny = false;
                foreach (var f in Directory.GetFiles(clockTexDirFull))
                {
                    if (f.EndsWith(".meta")) continue;
                    if (!string.IsNullOrEmpty(Path.GetExtension(f))) continue;

                    string ext = DetectImageExtension(f);
                    if (string.IsNullOrEmpty(ext)) continue;

                    string fileName = Path.GetFileName(f);
                    string srcAsset = ClockTexDir + "/" + fileName;
                    string dstAsset = ClockTexDir + "/" + fileName + ext;
                    if (File.Exists(Path.GetFullPath(dstAsset)))
                    {
                        AssetDatabase.DeleteAsset(srcAsset);
                        renamedAny = true;
                    }
                    else
                    {
                        string err = AssetDatabase.MoveAsset(srcAsset, dstAsset);
                        if (string.IsNullOrEmpty(err)) renamedAny = true;
                    }
                }
                if (renamedAny) AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            }

            // Delete duplicate wood_table_001* & byte-identical extracted textures in ClockTexDir, configure remaining unique textures!
            if (Directory.Exists(clockTexDirFull))
            {
                foreach (var f in Directory.GetFiles(clockTexDirFull))
                {
                    if (f.EndsWith(".meta")) continue;
                    string fileName = Path.GetFileName(f);
                    string lower = fileName.ToLowerInvariant();
                    string assetPath = ClockTexDir + "/" + fileName;

                    // 1. Delete wood_table_001* duplicates (already stored in Textures/ServingTrolley/ for M_Mansion_TrolleyWood!)
                    if (lower.StartsWith("wood_table_001"))
                    {
                        if (AssetDatabase.DeleteAsset(assetPath))
                            deletedTexLog.Add(fileName + " (trùng wood_table_001 của ServingTrolley)");
                        continue;
                    }

                    // 2. Delete any texture whose MD5 is 100% identical to an already-imported Dining texture
                    string md5 = ComputeFileMd5(f);
                    if (!string.IsNullOrEmpty(md5) && existingTexByMd5.TryGetValue(md5, out string existingAsset))
                    {
                        if (AssetDatabase.DeleteAsset(assetPath))
                            deletedTexLog.Add($"{fileName} (MD5 trùng {Path.GetFileName(existingAsset)})");
                        continue;
                    }

                    // 3. Configure unique clock texture
                    var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
                    if (ti == null) continue;
                    bool dirty = false;
                    if (lower.Contains("_nor") || lower.Contains("normal") || lower.Contains("image_2_010") || lower.Contains("image_2.010"))
                    {
                        if (ti.textureType != TextureImporterType.NormalMap)
                        {
                            ti.textureType = TextureImporterType.NormalMap;
                            dirty = true;
                        }
                    }
                    else if (lower.Contains("_rough") || lower.Contains("roughness"))
                    {
                        if (ti.sRGBTexture)
                        {
                            ti.sRGBTexture = false;
                            dirty = true;
                        }
                    }
                    // Enable clean alpha transparency on BOTH clock hands (d525b968981eb846) and chains (d960832333272a25)!
                    if (ti.DoesSourceTextureHaveAlpha() &&
                        (lower.Contains("d960832333272a25") || lower.Contains("d525b968981eb846") || lower.Contains("alpha") || lower.Contains("chain") || lower.Contains("hand")))
                    {
                        if (!ti.alphaIsTransparency)
                        {
                            ti.alphaIsTransparency = true;
                            dirty = true;
                        }
                    }
                    if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; dirty = true; }
                    if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
                    if (dirty) ti.SaveAndReimport();
                }
            }

            // SHARED Material #1: wood_table_001 -> M_Mansion_TrolleyWood.mat (shared with Serving Trolley!)
            woodMat = AssetDatabase.LoadAssetAtPath<Material>(TrolleyWoodMatPath);
            if (woodMat == null)
            {
                ConfigureServingTrolleyFbxImport(out woodMat, out _, out _, out _);
            }
            if (woodMat != null)
                sharedLog.Add("wood_table_001 -> M_Mansion_TrolleyWood.mat");

            // SHARED Material #2: Mat_Glass -> M_Mansion_CabinetGlass.mat (shared with China Cabinet — crystal clear, zero skybox glare!)
            glassMat = AssetDatabase.LoadAssetAtPath<Material>(CabinetGlassMatPath);
            if (glassMat == null)
                glassMat = CreateFallbackAntiqueGlassMaterial(CabinetGlassMatPath);
            if (glassMat != null)
            {
                if (glassMat.HasProperty("_Cull"))
                {
                    glassMat.SetFloat("_Cull", 0f); // Double-sided so opened glass doors stay visible from both sides!
                    EditorUtility.SetDirty(glassMat);
                }
                sharedLog.Add("Mat_Glass -> M_Mansion_CabinetGlass.mat");
            }

            // Unique Clock Materials (only created for textures unique to GrandfatherClock.fbx!)
            Texture2D dialTex        = LoadFirstTextureMatching(ClockTexDir, "f5d6312f92bf49be");
            Texture2D chainTex       = LoadFirstTextureMatching(ClockTexDir, "d960832333272a25");
            Texture2D handsTex       = LoadFirstTextureMatching(ClockTexDir, "d525b968981eb846");
            Texture2D weightsTex     = LoadFirstTextureMatching(ClockTexDir, "39c2a0b365b11782");
            Texture2D pendulumTex    = LoadFirstTextureMatching(ClockTexDir, "Image_0_011")
                                       ?? LoadFirstTextureMatching(ClockTexDir, "Image_0.011")
                                       ?? LoadFirstTextureMatching(ClockTexDir, "Image_0");
            Texture2D pendulumNorTex = LoadFirstTextureMatching(ClockTexDir, "Image_2_010")
                                       ?? LoadFirstTextureMatching(ClockTexDir, "Image_2.010");

            dialMat    = CreateOrUpdateTrolleyMaterial(ClockDialMatPath,    dialTex,    null, new Color(0.95f, 0.92f, 0.85f, 1f), metallic: 0.08f, smoothness: 0.34f, bumpScale: 1.0f);
            chainMat   = CreateOrUpdateTrolleyMaterial(ClockChainMatPath,   chainTex,   null, new Color(0.92f, 0.86f, 0.72f, 1f), metallic: 0.78f, smoothness: 0.56f, bumpScale: 1.0f);
            handsMat   = CreateOrUpdateTrolleyMaterial(ClockHandsMatPath,   handsTex,   null, Color.white,                        metallic: 0.72f, smoothness: 0.52f, bumpScale: 1.0f);
            weightsMat = CreateOrUpdateTrolleyMaterial(ClockWeightsMatPath, weightsTex, null, new Color(0.96f, 0.90f, 0.76f, 1f), metallic: 0.82f, smoothness: 0.64f, bumpScale: 1.0f);

            // Enable crisp AlphaClip cutout on BOTH chains AND clock hands (eliminates any white/gray quad background!)
            EnableAlphaCutoutIfHasAlpha(chainMat, chainTex, cutoff: 0.42f);
            EnableAlphaCutoutIfHasAlpha(handsMat, handsTex, cutoff: 0.40f);

            // Pendulum: use extracted Image_0_011 + 2K embossed NormalMap Image_2_010 if present, otherwise SHARE M_Mansion_TrolleyBrass.mat!
            if (pendulumTex != null)
            {
                pendulumMat = CreateOrUpdateTrolleyMaterial(ClockPendulumMatPath, pendulumTex, pendulumNorTex, new Color(0.98f, 0.92f, 0.76f, 1f), metallic: 0.86f, smoothness: 0.72f, bumpScale: 1.25f);
            }
            else
            {
                pendulumMat = AssetDatabase.LoadAssetAtPath<Material>(TrolleyBrassMatPath) ?? weightsMat;
                if (pendulumMat != null)
                    sharedLog.Add($"Material_0.013 -> {pendulumMat.name}.mat");
            }

            AssetDatabase.SaveAssets();

            // Remap all 7 material slots cleanly on GrandfatherClock.fbx
            mi = AssetImporter.GetAtPath(ClockFbxPath) as ModelImporter;
            if (mi != null)
            {
                if (woodMat != null)     mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "wood_table_001"), woodMat);
                if (glassMat != null)    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_Glass"),      glassMat);
                if (dialMat != null)     mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "matdongho"),      dialMat);
                if (chainMat != null)    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_ClockChain"),   chainMat);
                if (handsMat != null)    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_ClockHands"),   handsMat);
                if (pendulumMat != null) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "Material_0.013"), pendulumMat);
                if (weightsMat != null)  mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "quatadong"),      weightsMat);
                mi.SaveAndReimport();
            }
        }

        private static string DetectImageExtension(string fullPath)
        {
            try
            {
                byte[] header = new byte[4];
                using (var fs = File.OpenRead(fullPath))
                {
                    if (fs.Read(header, 0, 4) < 3) return null;
                }
                if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47) return ".png";
                if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF) return ".jpg";
            }
            catch { }
            return null;
        }

        private static void EnableAlphaCutoutIfHasAlpha(Material mat, Texture2D tex, float cutoff)
        {
            if (mat == null || tex == null) return;
            var ti = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(tex)) as TextureImporter;
            if (ti == null || !ti.DoesSourceTextureHaveAlpha()) return;

            if (!ti.alphaIsTransparency)
            {
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }

            mat.SetFloat("_Surface", 0f);   // Opaque with crisp AlphaClip cutout (casts accurate shadows & zero sorting artifacts behind glass!)
            mat.SetFloat("_AlphaClip", 1f);
            mat.SetFloat("_Cutoff", cutoff);
            mat.SetFloat("_Cull", 0f);      // Double-sided cutout plane
            mat.EnableKeyword("_ALPHATEST_ON");
            BaseShaderGUI.SetupMaterialBlendMode(mat);
            EditorUtility.SetDirty(mat);
        }

        private static Material CreateFallbackAntiqueGlassMaterial(string matPath)
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = new Material(urpLit);
            AssetDatabase.CreateAsset(mat, matPath);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_Cull", 0f);
            mat.SetColor("_BaseColor", new Color(0.84f, 0.88f, 0.85f, 0.14f));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.90f);
            if (mat.HasProperty("_EnvironmentReflections")) mat.SetFloat("_EnvironmentReflections", 0f);
            mat.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            BaseShaderGUI.SetupMaterialBlendMode(mat);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildGrandfatherClockPrefab(
            Material woodMat,
            Material glassMat,
            Material dialMat,
            Material chainMat,
            Material handsMat,
            Material pendulumMat,
            Material weightsMat,
            out int doorCount,
            out bool hasPendulum,
            out bool hasHands)
        {
            doorCount = 0;
            hasPendulum = false;
            hasHands = false;

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ClockFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_GrandfatherClock");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Locate key semantic nodes directly from GrandfatherClock.fbx
            Transform clockDial  = FindChildByExactOrContains(model.transform, "Clock_Dial");
            Transform doorHood   = FindChildByExactOrContains(model.transform, "Door_Hood");
            Transform doorTrunk  = FindChildByExactOrContains(model.transform, "Door_Trunk");
            Transform secretDoor = FindChildByExactOrContains(model.transform, "Secret_Door");
            Transform pendulum   = FindChildByExactOrContains(model.transform, "Pendulum");
            Transform handHour   = FindChildByExactOrContains(model.transform, "Hand_Hour");
            Transform handMinute = FindChildByExactOrContains(model.transform, "Hand_Minute");
            Transform caseBody   = FindChildByExactOrContains(model.transform, "GrandfatherClock");

            // 1. Auto-detect TRUE upright axis (+Y): Clock_Dial / Door_Hood always sits near the TOP of the clock!
            Bounds rawAll = MeasureBounds(root);
            Transform topAnchor = clockDial ?? doorHood;
            if (topAnchor != null)
            {
                Bounds topB = MeasureSubtreeBounds(topAnchor);
                if (topB.size.sqrMagnitude > 1e-6f)
                {
                    Vector3 rawUp = topB.center - rawAll.center;
                    Vector3 cardinalUp = DominantCardinalAxis(rawUp);
                    if (Vector3.Dot(cardinalUp, Vector3.up) < 0.99f)
                        holder.localRotation = Quaternion.FromToRotation(cardinalUp, Vector3.up);
                }
            }

            // 2. Auto-detect TRUE front (+Z): Door_Trunk / Door_Hood / Clock_Dial always sit on the FRONT face of the case!
            Bounds uprightAll = MeasureBounds(root);
            Transform frontAnchor = doorTrunk ?? doorHood ?? clockDial;
            if (frontAnchor != null)
            {
                Bounds frontB = MeasureSubtreeBounds(frontAnchor);
                Bounds refB = caseBody != null ? MeasureSubtreeBounds(caseBody) : uprightAll;
                Vector3 rawFwd = frontB.center - refB.center;
                rawFwd.y = 0f;
                if (rawFwd.sqrMagnitude > 1e-5f)
                {
                    Vector3 cardinalFwd = DominantCardinalAxis(rawFwd);
                    float yaw = Mathf.Round(Vector3.SignedAngle(cardinalFwd, Vector3.forward, Vector3.up) / 90f) * 90f;
                    holder.localRotation = Quaternion.Euler(0f, yaw, 0f) * holder.localRotation;
                }
            }

            // 3. Uniform scale to grand 2.85m cathedral grandfather clock height, BACK-bottom-center pivot (Y = 0, back flush at Z = 0 -> zero wall clipping!)
            Bounds oriented = MeasureBounds(root);
            float scale = ClockTargetHeight / Mathf.Max(0.01f, oriented.size.y);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.min.z);

            // 4. Explicitly bind our shared & unique URP materials on every MeshRenderer (guaranteed zero white fallback!)
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                bool allGlass = mats.Length > 0;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if ((mn.Contains("glass") || mn.Contains("kinh")) && glassMat != null)
                    {
                        mats[i] = glassMat;
                        changed = true;
                        continue;
                    }
                    allGlass = false;

                    if (mn.Contains("wood") && woodMat != null) { mats[i] = woodMat; changed = true; }
                    else if ((mn.Contains("matdongho") || mn.Contains("dial")) && dialMat != null) { mats[i] = dialMat; changed = true; }
                    else if (mn.Contains("chain") && chainMat != null) { mats[i] = chainMat; changed = true; }
                    else if (mn.Contains("hand") && handsMat != null) { mats[i] = handsMat; changed = true; }
                    else if ((mn.Contains("quatadong") || mn.Contains("weight")) && weightsMat != null) { mats[i] = weightsMat; changed = true; }
                    else if ((mn.Contains("material_0.013") || mn.Contains("pendulum")) && pendulumMat != null) { mats[i] = pendulumMat; changed = true; }
                }

                // Node-name fallback if an imported submesh slot kept a generic name
                string nodeLower = mr.gameObject.name.ToLowerInvariant();
                if (!changed && mats.Length == 1)
                {
                    if (nodeLower.Contains("dial") && dialMat != null) { mats[0] = dialMat; changed = true; }
                    else if (nodeLower.Contains("chain") && chainMat != null) { mats[0] = chainMat; changed = true; }
                    else if (nodeLower.Contains("hand") && handsMat != null) { mats[0] = handsMat; changed = true; }
                    else if (nodeLower.Contains("pendulum") && pendulumMat != null) { mats[0] = pendulumMat; changed = true; }
                    else if (nodeLower.Contains("weight") && weightsMat != null) { mats[0] = weightsMat; changed = true; }
                    else if (nodeLower.Contains("clock") && woodMat != null) { mats[0] = woodMat; changed = true; }
                }

                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = allGlass ? ShadowCastingMode.Off : ShadowCastingMode.On;
                mr.receiveShadows = !allGlass;
                if (allGlass) mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            // Measure clean static bounds BEFORE reparenting interactive doors & moving clockwork
            Bounds fullB = MeasureBounds(root);
            Bounds trunkDoorB = doorTrunk != null ? MeasureSubtreeBounds(doorTrunk) : new Bounds();
            Bounds dialB = clockDial != null ? MeasureSubtreeBounds(clockDial) : new Bounds(new Vector3(0f, fullB.size.y * 0.78f, fullB.max.z - 0.08f), Vector3.one * 0.35f);

            // Mark static case visuals FIRST (before creating non-static interactive/animated pivots under root!)
            MarkStaticVisual(holder.gameObject);

            // 5. Wrap BOTH glass doors (Door_Hood & Door_Trunk) in uniform (1,1,1) non-static LEFT-hinged pivots
            //    (matching the FBX's Blender hinge at +X = viewer's LEFT when facing the clock, swinging +102° OUTWARD into +Z!)
            MansionCabinetPart hoodDoorPart = null;
            MansionCabinetPart trunkDoorPart = null;
            if (doorHood != null)
            {
                hoodDoorPart = CreateClockHingedDoorPivot(root.transform, doorHood, "Pivot_Door_Hood", "Cửa Kính Mặt Đồng Hồ", swingMagnitudeDeg: 102f, initialOpen: 0f);
                doorCount++;
            }
            if (doorTrunk != null)
            {
                trunkDoorPart = CreateClockHingedDoorPivot(root.transform, doorTrunk, "Pivot_Door_Trunk", "Cửa Kính Quả Lắc", swingMagnitudeDeg: 102f, initialOpen: 0.06f);
                doorCount++;
            }

            // 5b. Auto-detect the CENTER brass weight among Brass_Weight / Brass_Weight.001 / Brass_Weight.002
            Transform centerWeight = null;
            Bounds centerWeightB = new Bounds();
            float bestWeightDistX = float.PositiveInfinity;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Brass_Weight", System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                Bounds wb = MeasureSubtreeBounds(t);
                if (wb.size.sqrMagnitude < 1e-6f) continue;
                float distX = Mathf.Abs(wb.center.x - fullB.center.x);
                if (distX < bestWeightDistX)
                {
                    bestWeightDistX = distX;
                    centerWeight = t;
                    centerWeightB = wb;
                }
            }
            if (centerWeight != null)
                ClearStaticFlagsRecursive(centerWeight.gameObject);

            // 5c. Wrap Secret_Door (bottom secret compartment door!) in a uniform (1,1,1) non-static hinged pivot
            Transform secretDoorPivot = null;
            float secretDoorOpenAngle = 105f;
            Bounds secretDoorB = new Bounds();
            if (secretDoor != null)
            {
                secretDoorB = MeasureSubtreeBounds(secretDoor);
                if (secretDoorB.size.sqrMagnitude > 1e-6f)
                {
                    Vector3 sOrigin = root.transform.InverseTransformPoint(secretDoor.position);
                    bool sHingeLeft = sOrigin.x >= secretDoorB.center.x - 0.02f;
                    float sHingeX = sHingeLeft ? (secretDoorB.max.x - 0.010f) : (secretDoorB.min.x + 0.010f);
                    secretDoorOpenAngle = sHingeLeft ? 105f : -105f;

                    GameObject sPivotGo = new GameObject("Pivot_Secret_Door");
                    sPivotGo.transform.SetParent(root.transform, false);
                    Vector3 sHingePos = new Vector3(sHingeX, secretDoorB.center.y, secretDoorB.max.z - 0.008f);
                    sPivotGo.transform.localPosition = sHingePos;
                    sPivotGo.transform.localRotation = Quaternion.identity;
                    sPivotGo.transform.localScale = Vector3.one;
                    secretDoor.SetParent(sPivotGo.transform, true);
                    ClearStaticFlagsRecursive(sPivotGo);

                    var sCol = sPivotGo.AddComponent<BoxCollider>();
                    sCol.center = secretDoorB.center - sHingePos;
                    sCol.size = new Vector3(
                        Mathf.Max(0.05f, secretDoorB.size.x),
                        Mathf.Max(0.05f, secretDoorB.size.y),
                        Mathf.Max(0.04f, secretDoorB.size.z));

                    secretDoorPivot = sPivotGo.transform;
                }
            }

            // 6. Wrap Pendulum & Clock Hands in uniform (1,1,1) non-static pivots and attach MansionGrandfatherClock!
            Transform pendulumPivot = null;
            if (pendulum != null)
            {
                Bounds pb = MeasureSubtreeBounds(pendulum);
                pendulumPivot = new GameObject("Pivot_Pendulum").transform;
                pendulumPivot.SetParent(root.transform, false);
                pendulumPivot.localPosition = new Vector3(pb.center.x, pb.max.y, pb.center.z); // top suspension point!
                pendulumPivot.localRotation = Quaternion.identity;
                pendulumPivot.localScale = Vector3.one;
                pendulum.SetParent(pendulumPivot, true);
                ClearStaticFlagsRecursive(pendulumPivot.gameObject);
                hasPendulum = true;
            }

            // Place BOTH hand pivots at their EXACT Blender spindle origin (the white center dot of the Roman circle —
            // NOT dialB.center which is pulled upward by the Moon Phase arch!) and align UV +V straight UP to 12:00 (XII)!
            Transform minutePivot = null;
            if (handMinute != null)
            {
                Vector3 spindleLocal = root.transform.InverseTransformPoint(handMinute.position);
                minutePivot = new GameObject("Pivot_Hand_Minute").transform;
                minutePivot.SetParent(root.transform, false);
                minutePivot.localPosition = spindleLocal;
                minutePivot.localRotation = Quaternion.identity;
                minutePivot.localScale = Vector3.one;
                handMinute.SetParent(minutePivot, true);
                ZeroClockHandToTwelveOClock(minutePivot, handMinute);
                ClearStaticFlagsRecursive(minutePivot.gameObject);
                hasHands = true;
            }

            Transform hourPivot = null;
            if (handHour != null)
            {
                Vector3 spindleLocal = root.transform.InverseTransformPoint(handHour.position);
                hourPivot = new GameObject("Pivot_Hand_Hour").transform;
                hourPivot.SetParent(root.transform, false);
                hourPivot.localPosition = spindleLocal;
                hourPivot.localRotation = Quaternion.identity;
                hourPivot.localScale = Vector3.one;
                handHour.SetParent(hourPivot, true);
                ZeroClockHandToTwelveOClock(hourPivot, handHour);
                ClearStaticFlagsRecursive(hourPivot.gameObject);
                hasHands = true;
            }

            // True center of the circular Roman dial = spindle pin (falls back to dialB.center if hands missing)
            Vector3 trueDialCenter = hourPivot != null
                ? new Vector3(hourPivot.localPosition.x, hourPivot.localPosition.y, dialB.max.z)
                : (minutePivot != null
                    ? new Vector3(minutePivot.localPosition.x, minutePivot.localPosition.y, dialB.max.z)
                    : new Vector3(dialB.center.x, dialB.center.y, dialB.max.z));

            var clockAnim = root.AddComponent<MansionGrandfatherClock>();
            clockAnim.PendulumPivot = pendulumPivot;
            clockAnim.MinuteHandPivot = minutePivot;
            clockAnim.HourHandPivot = hourPivot;
            clockAnim.CenterBrassWeight = centerWeight != null ? centerWeight.gameObject : null;
            clockAnim.SecretDoorPivot = secretDoorPivot;
            clockAnim.SecretDoorOpenAngleDeg = secretDoorOpenAngle;
            clockAnim.HoodDoorPart = hoodDoorPart;
            clockAnim.TrunkDoorPart = trunkDoorPart;
            clockAnim.EnablePuzzleMode = true;
            clockAnim.InitialHourStep = 4;   // 04:50 eerie stuck time
            clockAnim.InitialMinuteStep = 10;
            clockAnim.TargetHourStep = 9;    // 09:20 (IX & IV)
            clockAnim.TargetMinuteStep = 4;
            clockAnim.PendulumMaxAngleDeg = 7.2f;
            clockAnim.PendulumFrequencyHz = 0.5f;
            clockAnim.TimeSpeedMultiplier = 1f;
            clockAnim.ClockwiseSign = 1f;
            clockAnim.EnableTickTockAudio = true;
            clockAnim.TickVolume = 0.16f;
            clockAnim.MaxHearingDistance = 8.0f;

            // 6b. Dial Focus Anchor + Interactive Dial Trigger centered on the true Roman dial spindle!
            GameObject dialAnchorGo = new GameObject("DialFocusAnchor");
            dialAnchorGo.transform.SetParent(root.transform, false);
            dialAnchorGo.transform.localPosition = trueDialCenter + new Vector3(0f, 0f, 0.015f);
            clockAnim.DialFocusAnchor = dialAnchorGo.transform;

            GameObject dialInteractGo = new GameObject("ClockDialInteract");
            dialInteractGo.transform.SetParent(root.transform, false);
            dialInteractGo.transform.localPosition = new Vector3(trueDialCenter.x, trueDialCenter.y, dialB.center.z + 0.01f);
            var dialBox = dialInteractGo.AddComponent<BoxCollider>();
            dialBox.size = new Vector3(Mathf.Max(0.24f, dialB.size.x * 0.92f), Mathf.Max(0.24f, dialB.size.y * 0.92f), 0.06f);
            var dialInteract = dialInteractGo.AddComponent<MansionClockDialInteract>();
            dialInteract.Clock = clockAnim;

            // 6c. Generous Center Weight Hook Trigger inside open Door_Trunk cavity (recessed behind closed Door_Trunk!)
            //     The moment Door_Trunk swings open, aiming ANYWHERE inside the trunk cavity highlights [E] Treo Quả Tạ Đồng!
            GameObject hookGo = new GameObject("ClockWeightHookInteract");
            hookGo.transform.SetParent(root.transform, false);
            float hookCenterZ = trunkDoorB.size.sqrMagnitude > 1e-6f
                ? (trunkDoorB.min.z - 0.11f)
                : (fullB.center.z + fullB.size.z * 0.10f);
            Vector3 hookPos = trunkDoorB.size.sqrMagnitude > 1e-6f
                ? new Vector3(trunkDoorB.center.x, trunkDoorB.center.y + 0.08f, hookCenterZ)
                : (centerWeightB.size.sqrMagnitude > 1e-6f
                    ? centerWeightB.center
                    : new Vector3(fullB.center.x, fullB.size.y * 0.50f, hookCenterZ));
            hookGo.transform.localPosition = hookPos;
            var hookBox = hookGo.AddComponent<BoxCollider>();
            hookBox.isTrigger = true;
            hookBox.size = new Vector3(
                trunkDoorB.size.sqrMagnitude > 1e-6f ? Mathf.Max(0.36f, trunkDoorB.size.x * 0.88f) : 0.36f,
                trunkDoorB.size.sqrMagnitude > 1e-6f ? Mathf.Max(1.06f, trunkDoorB.size.y * 0.96f) : 1.06f,
                0.24f);
            var hookInteract = hookGo.AddComponent<MansionClockWeightHook>();
            hookInteract.Clock = clockAnim;

            // 6d. Secret Compartment Key Anchor inside the tall, shallow Secret_Door niche (~4.5cm deep, authentically dark — no artificial light!)
            Vector3 nichePos = secretDoorB.size.sqrMagnitude > 1e-6f
                ? new Vector3(secretDoorB.center.x, secretDoorB.center.y, secretDoorB.min.z - 0.022f)
                : new Vector3(fullB.center.x, 0.42f, fullB.max.z - 0.05f);

            GameObject keyAnchorGo = new GameObject("SecretKeyAnchor");
            keyAnchorGo.transform.SetParent(root.transform, false);
            keyAnchorGo.transform.localPosition = nichePos;
            clockAnim.SecretNicheGlintLight = null;

            // 7. Open-front structural colliders on the clock case (back + sides + bottom floor plinth) so Player/AI collide cleanly
            //    while glass doors AND the bottom Secret_Door compartment remain 100% openable & reachable via [E]!
            GameObject colGo = new GameObject("ClockBodyColliders");
            colGo.transform.SetParent(root.transform, false);
            Bounds hoodDoorB = doorHood != null ? MeasureSubtreeBounds(doorHood) : new Bounds();
            float wallThick = Mathf.Clamp(fullB.size.x * 0.14f, 0.055f, 0.10f);
            float backThick = Mathf.Clamp(fullB.size.z * 0.24f, 0.08f, 0.14f);

            // 7a. Solid Back wall (full width & height)
            var backCol = colGo.AddComponent<BoxCollider>();
            backCol.center = new Vector3(fullB.center.x, fullB.center.y, fullB.min.z + backThick * 0.5f);
            backCol.size   = new Vector3(fullB.size.x * 0.98f, fullB.size.y, backThick);

            // 7b. Solid Left & Right full-depth outer side walls (recessed only 2.5cm behind front doors)
            float sideDepth = Mathf.Max(0.16f, fullB.size.z - 0.03f);
            float sideCenterZ = fullB.min.z + sideDepth * 0.5f;

            var leftCol = colGo.AddComponent<BoxCollider>();
            leftCol.center = new Vector3(fullB.min.x + wallThick * 0.5f, fullB.center.y, sideCenterZ);
            leftCol.size   = new Vector3(wallThick, fullB.size.y, sideDepth);

            var rightCol = colGo.AddComponent<BoxCollider>();
            rightCol.center = new Vector3(fullB.max.x - wallThick * 0.5f, fullB.center.y, sideCenterZ);
            rightCol.size   = new Vector3(wallThick, fullB.size.y, sideDepth);

            // 7c. Solid Bottom plinth base (below Secret_Door)
            float baseH = secretDoorPivot != null
                ? Mathf.Clamp(secretDoorB.min.y - 0.004f, 0.05f, 0.28f)
                : (trunkDoorB.size.sqrMagnitude > 1e-5f
                    ? Mathf.Clamp(trunkDoorB.min.y - 0.01f, 0.24f, 0.65f)
                    : fullB.size.y * 0.24f);
            var baseCol = colGo.AddComponent<BoxCollider>();
            baseCol.center = new Vector3(fullB.center.x, baseH * 0.5f, fullB.center.z);
            baseCol.size   = new Vector3(fullB.size.x * 0.98f, baseH, fullB.size.z * 0.98f);

            // 7d. Solid Front Plinth body NEXT TO the narrow Secret_Door niche (closes the huge hollow base gap!)
            float trunkFloorY = trunkDoorB.size.sqrMagnitude > 1e-5f ? trunkDoorB.min.y : fullB.size.y * 0.26f;
            if (secretDoorPivot != null && secretDoorB.size.sqrMagnitude > 1e-5f)
            {
                float nicheMinX = secretDoorB.min.x - 0.012f;
                float nicheMaxX = secretDoorB.max.x + 0.012f;
                float plinthMidY0 = baseH;
                float plinthMidY1 = Mathf.Max(baseH + 0.05f, secretDoorB.max.y);
                float plinthMidH  = plinthMidY1 - plinthMidY0;

                if (nicheMinX - fullB.min.x > 0.04f)
                {
                    var plinthLeft = colGo.AddComponent<BoxCollider>();
                    plinthLeft.center = new Vector3((fullB.min.x + nicheMinX) * 0.5f, plinthMidY0 + plinthMidH * 0.5f, fullB.center.z);
                    plinthLeft.size   = new Vector3(nicheMinX - fullB.min.x, plinthMidH, fullB.size.z * 0.96f);
                }
                if (fullB.max.x - nicheMaxX > 0.04f)
                {
                    var plinthRight = colGo.AddComponent<BoxCollider>();
                    plinthRight.center = new Vector3((nicheMaxX + fullB.max.x) * 0.5f, plinthMidY0 + plinthMidH * 0.5f, fullB.center.z);
                    plinthRight.size   = new Vector3(fullB.max.x - nicheMaxX, plinthMidH, fullB.size.z * 0.96f);
                }
                float nicheBackDepth = Mathf.Max(0.06f, (secretDoorB.min.z - 0.055f) - fullB.min.z);
                var nicheBack = colGo.AddComponent<BoxCollider>();
                nicheBack.center = new Vector3(secretDoorB.center.x, plinthMidY0 + plinthMidH * 0.5f, fullB.min.z + nicheBackDepth * 0.5f);
                nicheBack.size   = new Vector3(secretDoorB.size.x + 0.04f, plinthMidH, nicheBackDepth);

                if (trunkFloorY - plinthMidY1 > 0.02f)
                {
                    float shelfH = trunkFloorY - plinthMidY1;
                    var trunkFloorCol = colGo.AddComponent<BoxCollider>();
                    trunkFloorCol.center = new Vector3(fullB.center.x, plinthMidY1 + shelfH * 0.5f, fullB.center.z);
                    trunkFloorCol.size   = new Vector3(fullB.size.x * 0.96f, shelfH, fullB.size.z * 0.94f);
                }
            }

            // 7e. Solid horizontal wooden divider between Door_Trunk (top) and Door_Hood (bottom)
            if (trunkDoorB.size.sqrMagnitude > 1e-5f && hoodDoorB.size.sqrMagnitude > 1e-5f)
            {
                float midY0 = trunkDoorB.max.y;
                float midY1 = hoodDoorB.min.y;
                float midH = Mathf.Max(0.05f, midY1 - midY0);
                var midCol = colGo.AddComponent<BoxCollider>();
                midCol.center = new Vector3(fullB.center.x, (midY0 + midY1) * 0.5f, fullB.center.z);
                midCol.size   = new Vector3(fullB.size.x * 0.96f, midH, fullB.size.z * 0.94f);
            }

            // 7f. Solid Top Crown / Cornice cap above Door_Hood
            if (hoodDoorB.size.sqrMagnitude > 1e-5f && fullB.max.y - hoodDoorB.max.y > 0.03f)
            {
                float topH = fullB.max.y - hoodDoorB.max.y;
                var topCol = colGo.AddComponent<BoxCollider>();
                topCol.center = new Vector3(fullB.center.x, hoodDoorB.max.y + topH * 0.5f, fullB.center.z);
                topCol.size   = new Vector3(fullB.size.x * 0.96f, topH, fullB.size.z * 0.94f);
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ClockPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static MansionCabinetPart CreateClockHingedDoorPivot(
            Transform clockRoot,
            Transform doorTransform,
            string pivotName,
            string partLabel,
            float swingMagnitudeDeg,
            float initialOpen)
        {
            Bounds db = MeasureSubtreeBounds(doorTransform);
            if (db.size.sqrMagnitude < 1e-6f) return null;

            // Clock faces +Z. Standing in front of the clock looking toward -Z:
            //   +X (db.max.x) = viewer's LEFT edge (where GrandfatherClock.fbx has its exact Blender door hinge!), swings +Y OUTWARD toward +Z.
            //   -X (db.min.x) = viewer's RIGHT edge, swings -Y OUTWARD toward +Z.
            Vector3 doorOriginInClock = clockRoot.InverseTransformPoint(doorTransform.position);
            bool hingeOnViewerLeft = doorOriginInClock.x >= db.center.x - 0.02f;

            float hingeX = hingeOnViewerLeft ? (db.max.x - 0.012f) : (db.min.x + 0.012f);
            float swingAngleDeg = hingeOnViewerLeft ? Mathf.Abs(swingMagnitudeDeg) : -Mathf.Abs(swingMagnitudeDeg);

            GameObject pivotGo = new GameObject(pivotName);
            pivotGo.transform.SetParent(clockRoot, false);
            Vector3 hingePos = new Vector3(hingeX, db.center.y, db.max.z - 0.008f);
            pivotGo.transform.localPosition = hingePos;
            pivotGo.transform.localRotation = Quaternion.identity;
            pivotGo.transform.localScale = Vector3.one;

            doorTransform.SetParent(pivotGo.transform, true);
            ClearStaticFlagsRecursive(pivotGo);

            // Fit interactive BoxCollider cleanly around the door in pivot-local space
            var col = pivotGo.AddComponent<BoxCollider>();
            col.center = db.center - hingePos;
            col.size = new Vector3(
                Mathf.Max(0.05f, db.size.x),
                Mathf.Max(0.05f, db.size.y),
                Mathf.Max(0.045f, db.size.z));

            var part = pivotGo.AddComponent<MansionCabinetPart>();
            part.PartLabel = partLabel;
            part.Kind = MansionCabinetPartKind.HingedDoor;
            part.MovingPivot = pivotGo.transform;
            part.SwingAngleDeg = swingAngleDeg;
            part.MoveSpeed = 7.5f;
            part.InitialOpenFraction = initialOpen;
            return part;
        }

        /// <summary>
        /// Uses the hand quad's UV +V axis (spindle ring sits at bottom V, pointed tip sits at top V in the alpha PNG!)
        /// to pre-rotate the child hand mesh around its exact spindle pivot so handPivot.localRotation == identity
        /// ALWAYS points dead-straight UP at 12:00 (XII) with zero corner-skew!
        /// </summary>
        private static void ZeroClockHandToTwelveOClock(Transform handPivot, Transform handMesh)
        {
            if (handPivot == null || handMesh == null) return;

            Vector3 pivotPos = handPivot.position;
            float minV = float.PositiveInfinity, maxV = float.NegativeInfinity;

            // First pass: find UV V range on this hand mesh
            foreach (var mf in handMesh.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null || m.uv == null || m.uv.Length != m.vertexCount) continue;
                var uvs = m.uv;
                for (int i = 0; i < uvs.Length; i++)
                {
                    if (uvs[i].y < minV) minV = uvs[i].y;
                    if (uvs[i].y > maxV) maxV = uvs[i].y;
                }
            }

            Vector3 baseSum = Vector3.zero, tipSum = Vector3.zero;
            int baseCount = 0, tipCount = 0;
            bool hasUvSpan = !float.IsInfinity(minV) && (maxV - minV) > 0.01f;
            float vMid = 0.5f * (minV + maxV);

            if (hasUvSpan)
            {
                foreach (var mf in handMesh.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh m = mf.sharedMesh;
                    if (m == null || m.uv == null || m.uv.Length != m.vertexCount) continue;
                    var verts = m.vertices;
                    var uvs = m.uv;
                    Transform t = mf.transform;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        Vector3 wp = t.TransformPoint(verts[i]);
                        if (uvs[i].y >= vMid) { tipSum += wp; tipCount++; }
                        else { baseSum += wp; baseCount++; }
                    }
                }
            }

            if (tipCount == 0 || baseCount == 0) return;

            Vector3 tipCenter = tipSum / tipCount;
            Vector3 baseCenter = baseSum / baseCount;
            Vector3 dir3 = new Vector3(tipCenter.x - baseCenter.x, tipCenter.y - baseCenter.y, 0f);
            if (dir3.sqrMagnitude < 1e-6f) return;

            float angleToTwelve = Vector3.SignedAngle(dir3.normalized, Vector3.up, Vector3.forward);
            if (Mathf.Abs(angleToTwelve) > 0.25f)
            {
                handMesh.RotateAround(pivotPos, Vector3.forward, angleToTwelve);
            }
        }

        /// <summary>
        /// 1-click Complete Resident Evil 09:20 Dining Room Puzzle Installer:
        /// 1. Rebuilds interactive 2.85m Grandfather Clock (auto-zeroed 12:00 hands, hidden center Brass Weight,
        ///    Dial & Hook triggers, locked Secret_Door with warm glint light, 3-chime Doctor AI Audio Lure).
        /// 2. Hides the missing Center Brass Weight pickup (cloned from GrandfatherClock.fbx!) under the Dining Table.
        /// 3. Places the open Butler's Diary (SmallNoteBook.glb) on the Dining Tablecloth with red-ink "chín" & "hai mươi" clues.
        /// 4. Hangs AntiquePainting_Dining.fbx on the North-East Dining wall with scratched "IX — IV" clue.
        /// 5. Upgrades Key_Mother with 3D AntiqueKey.glb and locks it inside the clock's Secret_Door compartment!
        /// 6. Runs full-shader Material Deduplication, rebuilds NavMesh & Reflection Probes, and saves MansionMap.unity.
        /// </summary>
        [MenuItem("Tools/The Pencil Room/Setup Dining Room 09:20 Clock Puzzle & Props (MansionMap)")]
        public static void SetupDiningClockPuzzleAndProps()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi lắp câu đố Đồng Hồ 09:20 & các prop phòng ăn để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EnsureFolder(PrefabDir);

            // 1. Configure & build upgraded Grandfather Clock prefab (with 09:20 puzzle triggers & auto-zeroed 12:00 hands)
            ConfigureGrandfatherClockFbxImport(
                out Material woodMat,
                out Material glassMat,
                out Material dialMat,
                out Material chainMat,
                out Material handsMat,
                out Material pendulumMat,
                out Material weightsMat,
                out List<string> sharedLog,
                out List<string> deletedTexLog);

            // Give brass weights a crisp golden flashlight sheen so the hidden weight glints under the dining table!
            if (weightsMat != null)
            {
                weightsMat.SetFloat("_Metallic", 0.86f);
                weightsMat.SetFloat("_Smoothness", 0.72f);
                EditorUtility.SetDirty(weightsMat);
            }

            GameObject clockPrefab    = BuildGrandfatherClockPrefab(woodMat, glassMat, dialMat, chainMat, handsMat, pendulumMat, weightsMat, out int doorCount, out bool hasPendulum, out bool hasHands);
            GameObject weightPrefab   = BuildBrassWeightPickupPrefab(weightsMat);
            GameObject paintingPrefab = BuildAntiquePaintingPrefab();
            GameObject notebookPrefab = BuildButlerNotebookPrefab();
            GameObject keyPrefab      = BuildAntiqueKeyPrefab();

            if (clockPrefab == null)
            {
                Debug.LogError("[MansionDiningSetPlacer] Thiếu GrandfatherClock.fbx tại " + ClockFbxPath);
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

            Transform propsF1 = GameObject.Find("Props_F1")?.transform ?? GameObject.Find("MansionMap_Root")?.transform;
            Transform gameplayRoot = GameObject.Find("Gameplay_Mansion")?.transform ?? propsF1;

            // 3. Place Prop_Dining_GrandfatherClock flush against Dining East wall (South section)
            GameObject oldClock = GameObject.Find(ClockInstanceName);
            if (oldClock != null) UnityEngine.Object.DestroyImmediate(oldClock);

            GameObject clockInst = (GameObject)PrefabUtility.InstantiatePrefab(clockPrefab, propsF1);
            clockInst.name = ClockInstanceName;
            clockInst.transform.position = new Vector3(-11.24f, FloorTopY, -2.55f);
            clockInst.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
            clockInst.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(clockInst);

            // 4. Upgrade Key_Mother with 3D AntiqueKey.glb & lock it INSIDE the clock's Secret_Door compartment!
            MansionGrandfatherClock clockComp = clockInst.GetComponent<MansionGrandfatherClock>();
            Transform secretKeyAnchor = FindChildByExactOrContains(clockInst.transform, "SecretKeyAnchor");
            if (keyPrefab != null && secretKeyAnchor != null)
            {
                GameObject oldKey = GameObject.Find("Key_Mother");
                if (oldKey != null) UnityEngine.Object.DestroyImmediate(oldKey);

                GameObject keyInst = (GameObject)PrefabUtility.InstantiatePrefab(keyPrefab, clockInst.transform);
                keyInst.name = "Key_Mother";
                keyInst.transform.position = secretKeyAnchor.position;
                // Hang flat & upright facing directly out of the tall narrow Secret_Door niche!
                keyInst.transform.rotation = clockInst.transform.rotation;
                keyInst.transform.localScale = Vector3.one;

                var keyPickup = keyInst.GetComponent<MansionPickupItem>();
                if (clockComp != null && keyPickup != null)
                {
                    clockComp.SecretKeyPickup = keyPickup;
                    EditorUtility.SetDirty(clockComp);
                }
                EditorUtility.SetDirty(keyInst);
            }

            // 5. Place Missing Brass Weight pickup cleanly INSIDE the empty lower wooden cupboard of Prop_Dining_ChinaCabinet!
            //    (Sits right behind DoorPivot_cuatu01 at local z=0.56m — completely clear of the back collider at z<=0.37m so [E] grabs it effortlessly once the wooden door is opened!)
            if (weightPrefab != null)
            {
                GameObject oldWeight = GameObject.Find(BrassWeightInstanceName);
                if (oldWeight != null) UnityEngine.Object.DestroyImmediate(oldWeight);

                GameObject cabinetObj = GameObject.Find("Prop_Dining_ChinaCabinet");
                if (cabinetObj != null)
                {
                    float lowerShelfLocalY = DetectChinaCabinetLowerShelfY(cabinetObj);
                    Vector3 localPos = new Vector3(-0.22f, lowerShelfLocalY + 0.003f, 0.56f);

                    GameObject weightInst = (GameObject)PrefabUtility.InstantiatePrefab(weightPrefab, gameplayRoot);
                    weightInst.name = BrassWeightInstanceName;
                    weightInst.transform.position = cabinetObj.transform.TransformPoint(localPos);
                    weightInst.transform.rotation = cabinetObj.transform.rotation * Quaternion.Euler(0f, 64f, 0f);
                    weightInst.transform.localScale = Vector3.one;
                    EditorUtility.SetDirty(weightInst);
                }
                else
                {
                    // Fallback beside the China Cabinet if not yet placed
                    GameObject weightInst = (GameObject)PrefabUtility.InstantiatePrefab(weightPrefab, gameplayRoot);
                    weightInst.name = BrassWeightInstanceName;
                    weightInst.transform.position = new Vector3(-12.2f, FloorTopY + 0.003f, 3.10f);
                    weightInst.transform.rotation = Quaternion.Euler(0f, 34f, 0f);
                    weightInst.transform.localScale = Vector3.one;
                    EditorUtility.SetDirty(weightInst);
                }
            }

            // 6. Place open Butler's Diary / Dinner Menu (SmallNoteBook.glb) cleanly on top of the Dining Tablecloth!
            if (notebookPrefab != null)
            {
                GameObject oldBook = GameObject.Find(NotebookInstanceName);
                if (oldBook != null) UnityEngine.Object.DestroyImmediate(oldBook);

                float tableSurfaceY = FloorTopY + RugThickness + TableHeightY + ClothTopLift;
                GameObject clothObj = GameObject.Find(ClothInstanceName);
                if (clothObj != null)
                {
                    Bounds cb = MeasureBounds(clothObj);
                    if (cb.size.sqrMagnitude > 0.01f) tableSurfaceY = cb.max.y + 0.002f;
                }

                GameObject bookInst = (GameObject)PrefabUtility.InstantiatePrefab(notebookPrefab, gameplayRoot);
                bookInst.name = NotebookInstanceName;
                // Placed cleanly on the wide-open North-center head of the Dining Tablecloth (ZERO overlap with plates, glasses, or radio!)
                bookInst.transform.position = new Vector3(SetCenterXZ.x, tableSurfaceY, SetCenterXZ.z + 1.18f);
                bookInst.transform.rotation = Quaternion.Euler(0f, 168f, 0f);
                bookInst.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(bookInst);
            }

            // 7. Hang AntiquePainting_Dining.fbx cleanly on the North-East Dining wall (facing -Z across the table!)
            if (paintingPrefab != null)
            {
                GameObject oldPaint = GameObject.Find(PaintingInstanceName);
                if (oldPaint != null) UnityEngine.Object.DestroyImmediate(oldPaint);

                GameObject paintInst = (GameObject)PrefabUtility.InstantiatePrefab(paintingPrefab, propsF1);
                paintInst.name = PaintingInstanceName;
                // North wall inner face is Z ~ +4.88; center Y=2.28 sits cleanly above 1.20m Rosewood wainscoting!
                paintInst.transform.position = new Vector3(-12.95f, 2.28f, 4.865f);
                paintInst.transform.rotation = Quaternion.Euler(0f, 180f, 0f); // +Z front faces -Z into the Dining Room!
                paintInst.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(paintInst);
            }

            // 8. Deduplicate materials safely (full shader-property signature), rebuild NavMesh & Reflection Probes!
            List<string> mergedMatLog = DeduplicateMansionMaterials();

            var navSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
                navSurface.BuildNavMesh();

            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log(
                $"[MansionDiningSetPlacer] DONE! Installed Complete 09:20 Dining Room Clock Puzzle!\n" +
                $"  • Clock: {ClockInstanceName} ({ClockTargetHeight:F2}m, {doorCount} glass doors, Secret_Door, 12-step auto-zeroed hands, 3-chime Doctor Audio Lure)\n" +
                $"  • Missing Weight: {(weightPrefab != null ? BrassWeightInstanceName + " hidden inside lower China Cabinet cupboard" : "MISSING")}\n" +
                $"  • Butler Diary Clue: {(notebookPrefab != null ? NotebookInstanceName + " on Dining Table" : "MISSING")}\n" +
                $"  • Oil Painting Clue: {(paintingPrefab != null ? PaintingInstanceName + " on North-East Dining wall" : "MISSING")}\n" +
                $"  • Secret Key: {(keyPrefab != null ? "Key_Mother upgraded with AntiqueKey.glb inside Secret_Door!" : "MISSING")}\n" +
                $"  • Shared mats: {(sharedLog.Count > 0 ? string.Join(", ", sharedLog) : "none")} | Deleted dup tex: {deletedTexLog.Count} | Merged dup mats: {mergedMatLog.Count} | Baked {bakedProbes} probes.");
        }

        /// <summary>
        /// Group 1 Immediate Atmosphere Upgrade (zero new 3D models needed — reuses existing mansion prefabs!):
        /// 1. Hangs an Antique Brass Chandelier directly over the Dining Table (zero-leak warm tungsten pool + ceiling fill).
        /// 2. Mounts 3 Antique Brass Wall Sconces on the empty South & North-West Dining walls (1 with subtle horror flicker).
        /// 3. Stages 09:20 panic storytelling: tips over Prop_Dining_ChairW_1 cleanly onto the Persian Rug beside a fallen
        ///    wine glass, rolled Bordeaux bottle, and dropped porcelain plate (all interactive!).
        /// 4. Hides the boxy old placeholder Radio_50s_Dining cube on the tabletop until a real 1950s radio model replaces it.
        /// </summary>
        [MenuItem("Tools/The Pencil Room/Furnish Dining Room Atmosphere (Chandelier, Sconces & Storytelling) (MansionMap)")]
        public static void FurnishDiningRoomAtmosphere()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi lắp đèn & bối cảnh Phòng Ăn để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Transform decorParent = GameObject.Find("Mansion_1950s_Decor")?.transform
                                    ?? GameObject.Find("Props_F1")?.transform
                                    ?? GameObject.Find("MansionMap_Root")?.transform;

            GameObject oldGroup = GameObject.Find(DiningAtmosphereGroupName);
            if (oldGroup != null) UnityEngine.Object.DestroyImmediate(oldGroup);

            Transform atmRoot = new GameObject(DiningAtmosphereGroupName).transform;
            if (decorParent != null) atmRoot.SetParent(decorParent, false);
            atmRoot.position = Vector3.zero;
            atmRoot.rotation = Quaternion.identity;
            atmRoot.localScale = Vector3.one;

            // 1. Hang medium-scaled Antique Brass Chandelier directly above the Dining Table (Y = 3.895m ceiling, bottom ~2.65m!)
            int chandelierPlaced = 0;
            GameObject chandelierPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChandelierPrefabPath);
            if (chandelierPrefab != null)
            {
                GameObject chand = (GameObject)PrefabUtility.InstantiatePrefab(chandelierPrefab, atmRoot);
                chand.name = "Chandelier_DiningRoom";
                chand.transform.position = new Vector3(SetCenterXZ.x, 3.895f, SetCenterXZ.z);
                chand.transform.rotation = Quaternion.Euler(0f, 30f, 0f);
                chand.transform.localScale = Vector3.one * 0.84f; // ~1.24m drop -> hangs gracefully above the 7-candle candelabra!

                // Soft zero-leak warm ambient PointLight inside chandelier center
                GameObject ptGo = new GameObject("DiningChandelier_MainLight");
                ptGo.transform.SetParent(chand.transform, false);
                ptGo.transform.localPosition = new Vector3(0f, -1.05f, 0f);
                Light pt = ptGo.AddComponent<Light>();
                pt.type = LightType.Point;
                pt.color = new Color(1.0f, 0.76f, 0.42f);
                pt.intensity = 1.95f;
                pt.range = 6.2f;
                pt.shadows = LightShadows.Soft;
                pt.shadowStrength = 0.72f;
                pt.shadowResolution = LightShadowResolution.Low;
                pt.shadowBias = 0.055f;
                pt.shadowNormalBias = 0.0f;
                pt.shadowNearPlane = 0.25f;

                // Subtle eerie 1950s tungsten flicker on the dining chandelier
                var flicker = ptGo.AddComponent<MansionFlickerLight>();
                flicker.FlickerAmplitude = 0.14f;
                flicker.FlickerSpeed = 3.2f;
                flicker.OccasionalDipChance = 0.04f;

                // Warm downward SpotLight casting a dramatic pool onto the damask tablecloth & silverware (zero wall bleed!)
                GameObject spGo = new GameObject("DiningChandelier_TablePoolSpot");
                spGo.transform.SetParent(chand.transform, false);
                spGo.transform.localPosition = new Vector3(0f, -1.18f, 0f);
                spGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                Light sp = spGo.AddComponent<Light>();
                sp.type = LightType.Spot;
                sp.color = new Color(1.0f, 0.78f, 0.46f);
                sp.intensity = 2.65f;
                sp.range = 4.4f;
                sp.innerSpotAngle = 28f;
                sp.spotAngle = 72f;
                sp.shadows = LightShadows.None;

                // Short upward brass canopy accent so the antique ceiling hardware glows gently (never bleeds to Floor 2!)
                GameObject upGo = new GameObject("DiningChandelier_UpAccent");
                upGo.transform.SetParent(chand.transform, false);
                upGo.transform.localPosition = new Vector3(0f, -1.00f, 0f);
                upGo.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
                Light up = upGo.AddComponent<Light>();
                up.type = LightType.Spot;
                up.color = new Color(1.0f, 0.74f, 0.38f);
                up.intensity = 1.35f;
                up.range = 2.1f;
                up.innerSpotAngle = 36f;
                up.spotAngle = 98f;
                up.shadows = LightShadows.None;

                chandelierPlaced = 1;
                EditorUtility.SetDirty(chand);
            }

            // 2. Mount 3 Antique Brass Wall Sconces on the empty South & North-West walls of the Dining Room
            int sconcesPlaced = 0;
            GameObject sconcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SconcePrefabPath);
            if (sconcePrefab != null)
            {
                var diningSconces = new (string name, Vector3 pos, float yaw, bool flicker)[]
                {
                    // South wall West (warms empty South-West corner near Servants' door!)
                    ("Sconce_Dining_SouthW", new Vector3(-17.15f, 2.28f, -3.865f),   0f, false),
                    // South wall East (warm amber glow right beside the Grandfather Clock!)
                    ("Sconce_Dining_SouthE", new Vector3(-13.05f, 2.28f, -3.865f),   0f, false),
                    // North wall West (balances the Oil Painting across Kitchen doorway, softly flickering over the Serving Trolley!)
                    ("Sconce_Dining_NorthW", new Vector3(-17.15f, 2.28f,  4.865f), 180f, true)
                };

                foreach (var sc in diningSconces)
                {
                    GameObject sconce = (GameObject)PrefabUtility.InstantiatePrefab(sconcePrefab, atmRoot);
                    sconce.name = sc.name;
                    sconce.transform.position = sc.pos;
                    sconce.transform.rotation = Quaternion.Euler(0f, sc.yaw, 0f);
                    sconce.transform.localScale = Vector3.one;

                    // Downward warm wall-wash SpotLight (zero leak through walls, crisp highlight on blue plaster & rosewood!)
                    GameObject ltGo = new GameObject("SconceLight");
                    ltGo.transform.SetParent(sconce.transform, false);
                    ltGo.transform.localPosition = new Vector3(0f, -0.02f, 0.24f);
                    ltGo.transform.localRotation = Quaternion.Euler(74f, 0f, 0f);
                    Light lt = ltGo.AddComponent<Light>();
                    lt.type = LightType.Spot;
                    lt.color = new Color(1.0f, 0.72f, 0.36f);
                    lt.intensity = 1.85f;
                    lt.range = 4.3f;
                    lt.innerSpotAngle = 22f;
                    lt.spotAngle = 76f;
                    lt.shadows = LightShadows.None;

                    if (sc.flicker)
                    {
                        var fl = ltGo.AddComponent<MansionFlickerLight>();
                        fl.FlickerAmplitude = 0.42f;
                        fl.FlickerSpeed = 6.2f;
                        fl.OccasionalDipChance = 0.12f;
                    }

                    // Soft close wall-glow fill so the brass backplate & wall directly around the bulb glow warmly
                    GameObject glowGo = new GameObject("SconceWallGlow");
                    glowGo.transform.SetParent(sconce.transform, false);
                    glowGo.transform.localPosition = new Vector3(0f, 0.04f, 0.22f);
                    Light gl = glowGo.AddComponent<Light>();
                    gl.type = LightType.Point;
                    gl.color = new Color(1.0f, 0.70f, 0.34f);
                    gl.intensity = 0.55f;
                    gl.range = 1.65f;
                    gl.shadows = LightShadows.None;

                    EditorUtility.SetDirty(sconce);
                    sconcesPlaced++;
                }
            }

            // 3. 09:20 Abandoned Dinner Storytelling: tip over Prop_Dining_ChairW_1 onto the Persian Rug
            //    + drop a fallen wine glass, rolled Bordeaux bottle & dropped plate beside it (all interactive!)
            float rugTopY = FloorTopY + RugThickness + 0.002f;
            bool tippedChair = false;
            GameObject chairW1 = GameObject.Find("Prop_Dining_ChairW_1");
            if (chairW1 != null)
            {
                // Tip backward/sideways away from the dining table onto the West edge of the Persian Rug (clear of walking loop!)
                chairW1.transform.position = new Vector3(SetCenterXZ.x - 1.38f, rugTopY + 0.35f, SetCenterXZ.z + 0.08f);
                chairW1.transform.rotation = Quaternion.Euler(-84f, 114f, 8f);
                SnapObjectLowestVertexToY(chairW1, rugTopY);
                EditorUtility.SetDirty(chairW1);
                tippedChair = true;
            }

            int storyPropsPlaced = 0;
            GameObject glassPrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(WineGlassPrefabPath);
            GameObject bottlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(WineBottlePrefabPath);
            GameObject platePrefab  = AssetDatabase.LoadAssetAtPath<GameObject>(PlatePrefabPath);

            if (glassPrefab != null)
            {
                GameObject fg = (GameObject)PrefabUtility.InstantiatePrefab(glassPrefab, atmRoot);
                fg.name = "Story_Fallen_WineGlass";
                fg.transform.position = new Vector3(SetCenterXZ.x - 1.05f, rugTopY + 0.10f, SetCenterXZ.z + 0.62f);
                fg.transform.rotation = Quaternion.Euler(0f, 42f, 82f);
                SnapObjectLowestVertexToY(fg, rugTopY);
                EditorUtility.SetDirty(fg);
                storyPropsPlaced++;
            }

            if (bottlePrefab != null)
            {
                GameObject fb = (GameObject)PrefabUtility.InstantiatePrefab(bottlePrefab, atmRoot);
                fb.name = "Story_Fallen_WineBottle";
                fb.transform.position = new Vector3(SetCenterXZ.x - 1.24f, rugTopY + 0.10f, SetCenterXZ.z - 0.56f);
                fb.transform.rotation = Quaternion.Euler(0f, -28f, 88f);
                SnapObjectLowestVertexToY(fb, rugTopY);
                EditorUtility.SetDirty(fb);
                storyPropsPlaced++;
            }

            if (platePrefab != null)
            {
                GameObject fp = (GameObject)PrefabUtility.InstantiatePrefab(platePrefab, atmRoot);
                fp.name = "Story_Fallen_Plate";
                fp.transform.position = new Vector3(SetCenterXZ.x - 1.10f, rugTopY + 0.05f, SetCenterXZ.z - 0.34f);
                fp.transform.rotation = Quaternion.Euler(4f, 65f, -3f);
                SnapObjectLowestVertexToY(fp, rugTopY);
                EditorUtility.SetDirty(fp);
                storyPropsPlaced++;
            }

            // 4. Clean up the old boxy black placeholder Radio_50s_Dining cube on the tablecloth
            //    (deactivates cleanly until replaced with a real 1950s VintageRadio GLB!)
            bool hidBoxyRadio = false;
            GameObject oldRadio = GameObject.Find("Radio_50s_Dining");
            if (oldRadio != null && oldRadio.activeSelf)
            {
                oldRadio.SetActive(false);
                EditorUtility.SetDirty(oldRadio);
                hidBoxyRadio = true;
            }

            EditorUtility.SetDirty(atmRoot.gameObject);

            // 5. Rebuild NavMesh around the tipped chair, re-bake Floor 1 West Wing Reflection Probe & save!
            var navSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
                navSurface.BuildNavMesh();

            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log(
                $"[MansionDiningSetPlacer] DONE! Furnished Dining Room Atmosphere (Group 1):\n" +
                $"  • Chandelier: {chandelierPlaced} | Wall Sconces: {sconcesPlaced} (SouthW, SouthE, NorthW flicker)\n" +
                $"  • 09:20 Storytelling: tippedChair={tippedChair}, fallen interactive props={storyPropsPlaced}, hid boxy placeholder Radio={hidBoxyRadio}\n" +
                $"  • NavMesh rebuilt | Baked {bakedProbes} Floor 1 probe(s).");
        }

        private static void SnapObjectLowestVertexToY(GameObject go, float targetFloorY)
        {
            if (go == null) return;
            float minY = float.PositiveInfinity;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Transform t = mf.transform;
                foreach (var v in m.vertices)
                {
                    float wy = t.TransformPoint(v).y;
                    if (wy < minY) minY = wy;
                }
            }
            if (!float.IsInfinity(minY))
            {
                Vector3 p = go.transform.position;
                p.y += targetFloorY - minY;
                go.transform.position = p;
            }
        }

        /// <summary>
        /// 1-click Group 2 Dining Room Hero Furniture & Props Installer + Strict Material/Texture Deduplicator:
        /// 1. Extracts shared WALNUT_IMG.png, Text_Dong.png, Text_Danluoi.png, Text_NhuaBakelite.png ONCE into Textures/Shared1950s/
        ///    (zero duplicate extractions across Sideboard, Mirror, Radio, PedestalStand; deletes any *.001 or MD5-duplicate files!).
        /// 2. Shares ONE DarkWalnut, ONE AntiqueBrass, EXISTING M_Mansion_CabinetGlass (Radio dial glass), and EXISTING M_Mansion_PropDark (keyholes)!
        /// 3. Builds interactive PF_Dining_AntiqueSideboard (4 hinged doors + 3 sliding drawers), PF_Dining_AntiqueMirror,
        ///    interactive PF_Dining_VintageRadio1950s (AM static lure + glowing vacuum-tube dial!), PF_Dining_PedestalStand, & PF_Dining_DriedFlowerVase.
        /// 4. Furnishes South-West wall (Sideboard + Mirror + Radio + Vase, cleanly shifting Sconce_Dining_SouthW beside the Mirror),
        ///    South-East & North-West corners (2 Pedestal Stands + Dried Rose Vases), runs full DeduplicateMansionMaterials(),
        ///    rebuilds NavMesh & Floor 1 Reflection Probe (so the Antique Mirror reflects the real lit Dining Room!), and saves MansionMap.unity.
        /// </summary>
        [MenuItem("Tools/The Pencil Room/Place Group 2 Dining Furniture & Deduplicate (MansionMap)")]
        public static void PlaceGroup2DiningFurnitureAndDeduplicate()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog("Stop Play Mode First",
                    "Hãy tắt Play Mode trước khi lắp nội thất Nhóm 2 & dọn trùng Material để lưu scene sạch sẽ.", "OK");
                return;
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);
            EnsureFolder(PrefabDir);

            // 1. Configure shared 1950s materials & remap ALL FBXs cleanly (ZERO duplicate textures or materials!)
            ConfigureShared1950sFurnitureMaterials(
                out Material walnutMat,
                out Material walnutInsetMat,
                out Material brassMat,
                out Material greenMarbleMat,
                out Material windowWoodMat,
                out Material windowGlassMat,
                out Material windowBackdropMat,
                out Material doorLockPlateMat,
                out Material mirrorMat,
                out Material radioClothMat,
                out Material radioBakeliteMat,
                out Material radioDialGlowMat,
                out Material radioNeedleMat,
                out Material glassMat,
                out Material darkKeyholeMat,
                out List<string> sharedLog,
                out List<string> deletedTexLog);

            // 2. Build all 7 normalized Prefabs
            GameObject sideboardPrefab = BuildAntiqueSideboardPrefab(walnutMat, walnutInsetMat, brassMat, darkKeyholeMat, out int sbDoors, out int sbDrawers, out float sbTopY);
            GameObject mirrorPrefab    = BuildAntiqueMirrorPrefab(walnutMat, brassMat, mirrorMat);
            GameObject radioPrefab     = BuildVintageRadioPrefab(walnutMat, brassMat, radioClothMat, radioBakeliteMat, radioDialGlowMat, radioNeedleMat, glassMat);
            GameObject pedestalPrefab  = BuildPedestalStandPrefab(walnutMat, walnutInsetMat, brassMat, out float pedestalTopY);
            GameObject vasePrefab      = BuildDriedFlowerVasePrefab(brassMat);
            GameObject statuePrefab    = BuildPhilosopherStatuePrefab(brassMat, greenMarbleMat);
            GameObject windowPrefab    = BuildDoubleCasementWindowPrefab(windowWoodMat, brassMat, windowGlassMat, windowBackdropMat);

            // 3. Open MansionMap.unity if not active
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                    return;
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Transform propsF1 = GameObject.Find("Props_F1")?.transform ?? GameObject.Find("MansionMap_Root")?.transform;
            GameObject oldG2 = GameObject.Find(DiningGroup2RootName);
            if (oldG2 != null) UnityEngine.Object.DestroyImmediate(oldG2);

            Transform g2Root = new GameObject(DiningGroup2RootName).transform;
            if (propsF1 != null) g2Root.SetParent(propsF1, false);
            g2Root.position = Vector3.zero;
            g2Root.rotation = Quaternion.identity;
            g2Root.localScale = Vector3.one;

            int placedCount = 0;

            // A) South-West Wall Hero Arrangement (X = -17.28, flush against South wall wainscoting Z = -3.82, facing +Z!)
            const float swX = -17.28f;
            float counterTopWorldY = FloorTopY + sbTopY;
            if (sideboardPrefab != null)
            {
                GameObject sb = (GameObject)PrefabUtility.InstantiatePrefab(sideboardPrefab, g2Root);
                sb.name = "Prop_Dining_AntiqueSideboard";
                sb.transform.position = new Vector3(swX, FloorTopY, -3.815f);
                sb.transform.rotation = Quaternion.identity; // +Z front faces +Z into Dining Room!
                sb.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(sb);
                placedCount++;
            }

            if (mirrorPrefab != null)
            {
                GameObject mir = (GameObject)PrefabUtility.InstantiatePrefab(mirrorPrefab, g2Root);
                mir.name = "Prop_Dining_AntiqueMirror";
                mir.transform.position = new Vector3(swX, 2.22f, -3.865f);
                mir.transform.rotation = Quaternion.identity; // +Z reflective face looks +Z into Dining Room!
                mir.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(mir);
                placedCount++;
            }

            // Shift Sconce_Dining_SouthW slightly East to flank the Antique Mirror cleanly (zero overlap!)
            GameObject sconceSW = GameObject.Find("Sconce_Dining_SouthW");
            if (sconceSW != null)
            {
                sconceSW.transform.position = new Vector3(-16.08f, 2.22f, -3.865f);
                EditorUtility.SetDirty(sconceSW.transform);
            }

            // Interactive 1950s Vacuum-Tube Radio & Dried Rose Vase resting solidly on the Sideboard countertop!
            if (radioPrefab != null)
            {
                GameObject radio = (GameObject)PrefabUtility.InstantiatePrefab(radioPrefab, g2Root);
                radio.name = "Prop_Dining_VintageRadio1950s";
                radio.transform.position = new Vector3(swX - 0.44f, counterTopWorldY + 0.002f, -3.52f);
                radio.transform.rotation = Quaternion.Euler(0f, 14f, 0f);
                radio.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(radio);
                placedCount++;
            }

            if (vasePrefab != null)
            {
                GameObject sbVase = (GameObject)PrefabUtility.InstantiatePrefab(vasePrefab, g2Root);
                sbVase.name = "Prop_Dining_SideboardVase";
                sbVase.transform.position = new Vector3(swX + 0.56f, counterTopWorldY + 0.002f, -3.54f);
                sbVase.transform.rotation = Quaternion.Euler(0f, -32f, 0f);
                sbVase.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(sbVase);
                placedCount++;
            }

            // B) South-East Wall Pedestal + Dried Flower Vase directly under Sconce_Dining_SouthE (between Servants' Door & Grandfather Clock!)
            if (pedestalPrefab != null)
            {
                Vector3 pedSePos = new Vector3(-13.05f, FloorTopY, -3.46f);
                GameObject pedSE = (GameObject)PrefabUtility.InstantiatePrefab(pedestalPrefab, g2Root);
                pedSE.name = "Prop_Dining_PedestalStand_SE";
                pedSE.transform.position = pedSePos;
                pedSE.transform.rotation = Quaternion.Euler(0f, 0f, 0f);
                pedSE.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(pedSE);
                placedCount++;

                if (vasePrefab != null)
                {
                    GameObject vaseSE = (GameObject)PrefabUtility.InstantiatePrefab(vasePrefab, g2Root);
                    vaseSE.name = "Prop_Dining_PedestalVase_SE";
                    vaseSE.transform.position = new Vector3(pedSePos.x, FloorTopY + pedestalTopY + 0.002f, pedSePos.z);
                    vaseSE.transform.rotation = Quaternion.Euler(0f, 24f, 0f);
                    vaseSE.transform.localScale = Vector3.one * 1.08f;
                    EditorUtility.SetDirty(vaseSE);
                    placedCount++;
                }

                // C) North-West Corner Pedestal + Dried Flower Vase (between Window Curtains & Serving Trolley!)
                Vector3 pedNwPos = new Vector3(-18.38f, FloorTopY, 2.55f);
                GameObject pedNW = (GameObject)PrefabUtility.InstantiatePrefab(pedestalPrefab, g2Root);
                pedNW.name = "Prop_Dining_PedestalStand_NW";
                pedNW.transform.position = pedNwPos;
                pedNW.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                pedNW.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(pedNW);
                placedCount++;

                if (vasePrefab != null)
                {
                    GameObject vaseNW = (GameObject)PrefabUtility.InstantiatePrefab(vasePrefab, g2Root);
                    vaseNW.name = "Prop_Dining_PedestalVase_NW";
                    vaseNW.transform.position = new Vector3(pedNwPos.x, FloorTopY + pedestalTopY + 0.002f, pedNwPos.z);
                    vaseNW.transform.rotation = Quaternion.Euler(0f, 118f, 0f);
                    vaseNW.transform.localScale = Vector3.one * 1.08f;
                    EditorUtility.SetDirty(vaseNW);
                    placedCount++;
                }
            }

            // Permanently remove the old boxy ProBuilder Radio_50s_Dining & boxy Hide_F1_Dining closet!
            GameObject oldBoxyRadio = GameObject.Find("Radio_50s_Dining");
            if (oldBoxyRadio != null) UnityEngine.Object.DestroyImmediate(oldBoxyRadio);

            GameObject oldBoxyDiningCloset = GameObject.Find("Hide_F1_Dining");
            if (oldBoxyDiningCloset != null) UnityEngine.Object.DestroyImmediate(oldBoxyDiningCloset);

            // D) Replace deleted boxy West-wall closet (X=-18.4, Z=-1.5) with symmetrical 1950s window-flanking vignette:
            //    Pedestal Stand + Bronze Philosopher Statue on Green Marble Plinth + spare Walnut Accent Chair + Brass Wall Sconce!
            if (pedestalPrefab != null)
            {
                Vector3 pedSwPos = new Vector3(-18.40f, FloorTopY, -1.56f);
                GameObject pedSW = (GameObject)PrefabUtility.InstantiatePrefab(pedestalPrefab, g2Root);
                pedSW.name = "Prop_Dining_PedestalStand_SW";
                pedSW.transform.position = pedSwPos;
                pedSW.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                pedSW.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(pedSW);
                placedCount++;

                if (statuePrefab != null)
                {
                    GameObject pedStatue = (GameObject)PrefabUtility.InstantiatePrefab(statuePrefab, g2Root);
                    pedStatue.name = "Prop_Dining_PhilosopherStatue";
                    pedStatue.transform.position = new Vector3(pedSwPos.x, FloorTopY + pedestalTopY + 0.002f, pedSwPos.z);
                    pedStatue.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                    pedStatue.transform.localScale = Vector3.one;
                    EditorUtility.SetDirty(pedStatue);
                    placedCount++;
                }
            }

            GameObject chairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(ChairPrefabPath);
            if (chairPrefab != null)
            {
                GameObject accentChair = (GameObject)PrefabUtility.InstantiatePrefab(chairPrefab, g2Root);
                accentChair.name = "Prop_Dining_WestAccentChair";
                accentChair.transform.position = new Vector3(-18.38f, FloorTopY, -2.44f);
                accentChair.transform.rotation = Quaternion.Euler(0f, 68f, 0f);
                accentChair.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(accentChair);
                placedCount++;
            }

            GameObject sconcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SconcePrefabPath);
            if (sconcePrefab != null)
            {
                GameObject westSconce = (GameObject)PrefabUtility.InstantiatePrefab(sconcePrefab, g2Root);
                westSconce.name = "Sconce_Dining_WestS";
                westSconce.transform.position = new Vector3(-18.985f, 2.22f, -1.56f);
                westSconce.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                westSconce.transform.localScale = Vector3.one;

                GameObject ltGo = new GameObject("SconceLight");
                ltGo.transform.SetParent(westSconce.transform, false);
                ltGo.transform.localPosition = new Vector3(0f, -0.02f, 0.24f);
                ltGo.transform.localRotation = Quaternion.Euler(74f, 0f, 0f);
                Light lt = ltGo.AddComponent<Light>();
                lt.type = LightType.Spot;
                lt.color = new Color(1.0f, 0.72f, 0.36f);
                lt.intensity = 1.75f;
                lt.range = 4.2f;
                lt.innerSpotAngle = 22f;
                lt.spotAngle = 76f;
                lt.shadows = LightShadows.None;

                GameObject glowGo = new GameObject("SconceWallGlow");
                glowGo.transform.SetParent(westSconce.transform, false);
                glowGo.transform.localPosition = new Vector3(0f, 0.08f, 0.20f);
                Light glow = glowGo.AddComponent<Light>();
                glow.type = LightType.Point;
                glow.color = new Color(1.0f, 0.68f, 0.30f);
                glow.intensity = 0.26f;
                glow.range = 1.15f;
                glow.shadows = LightShadows.None;

                EditorUtility.SetDirty(westSconce);
                placedCount++;
            }

            // E) Upgrade ALL Mansion windows (Window_F1_DiningWest + all other Window_* in Mansion_1950s_Decor)
            //    with 3D Double-Casement windows & aged dusty frosted glass, keeping velvet curtains & moonlight untouched!
            int windowsReplaced = ReplaceAllMansionWindows(windowPrefab);

            // F) Upgrade ALL interactive MansionDoors (SingleDoor.glb for single doors, DoubleDoor.glb for double exit gates)
            //    reusing shared WindowWood, AntiqueBrass, AntiqueWindowGlass, WindowBackdrop, and alpha-cutout DoorLockPlate!
            int doorsReplaced = ReplaceAllMansionDoors(windowWoodMat, brassMat, doorLockPlateMat, windowGlassMat, windowBackdropMat);

            // G) Wire Complete Package 3 Dining Room Multi-Stage Puzzle:
            //    1. Secret Sideboard Key hidden inside a rattling breakable Teapot in China Cabinet (smash -> Doctor lure!)
            //    2. Locked Sideboard Center Drawer holds unbreakable Mother's Gilded Teacup (MotherTeacup)
            //    3. 3-Seat "Last Supper 1954" Dining Table ritual unlocks Sideboard Lower Center Cupboard -> Clock Brass Weight
            //    4. Vintage 1950s Radio broadcasts Hour=IX + Butler Notebook "1/3 clock face" = Minute=IV -> 09:20 Clock Climax!
            ConfigureDiningPackage3Puzzle(g2Root, brassMat);

            EditorUtility.SetDirty(g2Root.gameObject);

            // 4. Run full-shader Material Deduplicator across Assets/Art/Mansion/ + rebuild NavMesh & Floor 1 Reflection Probe!
            List<string> mergedMatLog = DeduplicateMansionMaterials();

            var navSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
                navSurface.BuildNavMesh();

            int bakedProbes = ReBakeReflectionProbes();
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);

            Debug.Log(
                $"[MansionDiningSetPlacer] DONE! Installed Group 2 Dining Furniture ({placedCount} objects: Sideboard [{sbDoors} doors, {sbDrawers} drawers], Mirror, Interactive 1950s Radio, 3 Pedestals, 3 Dried Rose Vases, Philosopher Statue) + Upgraded {windowsReplaced} Windows + {doorsReplaced} Interactive 3D Doors!\n" +
                $"  • Shared materials reused: {string.Join(", ", sharedLog)}\n" +
                $"  • Deleted duplicate textures ({deletedTexLog.Count}): {(deletedTexLog.Count > 0 ? string.Join(", ", deletedTexLog) : "none")}\n" +
                $"  • Merged & deleted duplicate .mat files ({mergedMatLog.Count}): {(mergedMatLog.Count > 0 ? string.Join("; ", mergedMatLog) : "none")}\n" +
                $"  • NavMesh rebuilt | Baked {bakedProbes} Floor 1 probe(s) (Antique Mirror now reflects the Dining Room!).");
        }

        private static void ConfigureShared1950sFurnitureMaterials(
            out Material walnutMat,
            out Material walnutInsetMat,
            out Material brassMat,
            out Material greenMarbleMat,
            out Material windowWoodMat,
            out Material windowGlassMat,
            out Material windowBackdropMat,
            out Material doorLockPlateMat,
            out Material mirrorMat,
            out Material radioClothMat,
            out Material radioBakeliteMat,
            out Material radioDialGlowMat,
            out Material radioNeedleMat,
            out Material glassMat,
            out Material darkKeyholeMat,
            out List<string> sharedLog,
            out List<string> deletedTexLog)
        {
            sharedLog = new List<string>();
            deletedTexLog = new List<string>();
            EnsureFolder(Shared1950sTexDir);

            // Extract embedded textures ONLY from Sideboard (WALNUT_IMG, Text_Dong) and Radio (Text_Danluoi, Text_NhuaBakelite)
            // — skipping duplicate extractions from PedestalStand, AntiqueMirror, SimplePhilosopherStatue & Window_DoubleCasement!
            string[] extractSources = { SideboardFbxPath, RadioFbxPath };
            foreach (string fbxPath in extractSources)
            {
                var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi == null) continue;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importAnimation = false;
                mi.addCollider = false;
                mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                try { mi.ExtractTextures(Shared1950sTexDir); } catch { }
                mi.SaveAndReimport();
            }

            // Configure import settings on PedestalStand, AntiqueMirror, SimplePhilosopherStatue & Window_DoubleCasement WITHOUT extracting duplicate textures!
            foreach (string fbxPath in new[] { PedestalFbxPath, MirrorFbxPath, StatueFbxPath, WindowFbxPath })
            {
                var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (mi == null) continue;
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
                mi.importCameras = false;
                mi.importLights = false;
                mi.importAnimation = false;
                mi.addCollider = false;
                mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;
                mi.SaveAndReimport();
            }

            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // Deduplicate textures in Shared1950sTexDir by filename suffix (*.001*) & MD5 against existing textures
            string sharedFullDir = Path.GetFullPath(Shared1950sTexDir);
            var seenMd5 = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            string diningTexRoot = Path.GetFullPath("Assets/Art/Mansion/Models/Dining/Textures");
            if (Directory.Exists(diningTexRoot))
            {
                foreach (var f in Directory.GetFiles(diningTexRoot, "*.*", SearchOption.AllDirectories))
                {
                    if (f.EndsWith(".meta")) continue;
                    if (f.StartsWith(sharedFullDir, System.StringComparison.OrdinalIgnoreCase)) continue;
                    string md5 = ComputeFileMd5(f);
                    if (!string.IsNullOrEmpty(md5) && !seenMd5.ContainsKey(md5))
                        seenMd5[md5] = Path.GetFileName(f);
                }
            }

            if (Directory.Exists(sharedFullDir))
            {
                var files = Directory.GetFiles(sharedFullDir);
                System.Array.Sort(files, (a, b) => Path.GetFileName(a).Length.CompareTo(Path.GetFileName(b).Length));
                foreach (var f in files)
                {
                    if (f.EndsWith(".meta")) continue;
                    string fn = Path.GetFileName(f);
                    string ap = Shared1950sTexDir + "/" + fn;
                    string md5 = ComputeFileMd5(f);

                    if (fn.Contains(".001") || (!string.IsNullOrEmpty(md5) && seenMd5.TryGetValue(md5, out string origName)))
                    {
                        if (AssetDatabase.DeleteAsset(ap))
                            deletedTexLog.Add(fn);
                        continue;
                    }
                    if (!string.IsNullOrEmpty(md5)) seenMd5[md5] = fn;

                    var ti = AssetImporter.GetAtPath(ap) as TextureImporter;
                    if (ti != null)
                    {
                        bool dirty = false;
                        if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; dirty = true; }
                        if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
                        if (dirty) ti.SaveAndReimport();
                    }
                }
            }

            Texture2D walnutTex      = LoadFirstTextureMatching(Shared1950sTexDir, "WALNUT_IMG");
            Texture2D brassTex       = LoadFirstTextureMatching(Shared1950sTexDir, "Text_Dong");
            Texture2D clothTex       = LoadFirstTextureMatching(Shared1950sTexDir, "Text_Danluoi");
            Texture2D bakeliteTex    = LoadFirstTextureMatching(Shared1950sTexDir, "Text_NhuaBakelite");
            Texture2D greenMarbleTex = LoadFirstTextureMatching(Shared1950sTexDir, "Text_GreenMarble");
            Texture2D windowWoodTex  = LoadFirstTextureMatching(Shared1950sTexDir, "Text_WindowWood");
            Texture2D skyBackdropTex = LoadFirstTextureMatching(Shared1950sTexDir, "T_Window_MoonlitBackdrop");
            Texture2D doorLockTex    = LoadFirstTextureMatching(Shared1950sTexDir, "Text_DoorDetail");

            // Create ONE shared Walnut, ONE Inset Walnut (same texture!), ONE shared Brass, ONE shared Green Marble, ONE shared Window/Door Wood
            walnutMat      = CreateOrUpdateTrolleyMaterial(DarkWalnutMatPath,  walnutTex, null, new Color(0.84f, 0.78f, 0.72f, 1f), metallic: 0.0f,  smoothness: 0.42f, bumpScale: 1.0f);
            walnutInsetMat = CreateOrUpdateTrolleyMaterial(WalnutInsetMatPath, walnutTex, null, new Color(0.62f, 0.56f, 0.50f, 1f), metallic: 0.0f,  smoothness: 0.34f, bumpScale: 1.0f);
            brassMat       = CreateOrUpdateTrolleyMaterial(AntiqueBrassMatPath, brassTex, null, new Color(0.95f, 0.88f, 0.72f, 1f), metallic: 0.84f, smoothness: 0.64f, bumpScale: 1.0f);
            greenMarbleMat = CreateOrUpdateTrolleyMaterial(GreenMarbleMatPath, greenMarbleTex, null, new Color(0.90f, 0.92f, 0.90f, 1f), metallic: 0.04f, smoothness: 0.72f, bumpScale: 1.0f);
            windowWoodMat  = CreateOrUpdateTrolleyMaterial(WindowWoodMatPath,  windowWoodTex,  null, new Color(0.86f, 0.82f, 0.78f, 1f), metallic: 0.0f,  smoothness: 0.32f, bumpScale: 1.0f);
            windowGlassMat = CreateOrUpdateAntiqueWindowGlassMaterial(WindowGlassMatPath);
            windowBackdropMat = CreateOrUpdateWindowBackdropMaterial(WindowBackdropMatPath, skyBackdropTex);
            doorLockPlateMat  = CreateOrUpdateDoorLockPlateMaterial(DoorLockPlateMatPath, doorLockTex);

            sharedLog.Add("WALNUT_IMG -> M_Mansion_DarkWalnut (4 FBXs)");
            sharedLog.Add("Text_Dong -> M_Mansion_AntiqueBrass (9 models incl. Statue, Window, SingleDoor, DoubleDoor)");
            sharedLog.Add("Text_GreenMarble -> M_Mansion_GreenMarble (unique)");
            sharedLog.Add("Text_WindowWood -> M_Mansion_WindowWood (shared by Window + SingleDoor + DoubleDoor!)");
            sharedLog.Add("Text_DoorDetail -> M_Mansion_DoorLockPlate (alpha cutout shared by SingleDoor + DoubleDoor!)");

            // REUSE existing M_Mansion_CabinetGlass.mat for Radio dial glass & M_Mansion_PropDark.mat for Sideboard keyholes!
            glassMat = AssetDatabase.LoadAssetAtPath<Material>(CabinetGlassMatPath) ?? CreateFallbackAntiqueGlassMaterial(CabinetGlassMatPath);
            darkKeyholeMat = AssetDatabase.LoadAssetAtPath<Material>(ExistingPropDarkMatPath)
                             ?? CreateOrUpdateTrolleyMaterial(ExistingPropDarkMatPath, null, null, new Color(0.10f, 0.09f, 0.08f, 1f), metallic: 0.65f, smoothness: 0.38f, bumpScale: 1.0f);
            sharedLog.Add("M_Radio_DialGlass -> M_Mansion_CabinetGlass.mat");
            sharedLog.Add("M_Mansion_KeyholeDark -> M_Mansion_PropDark.mat");

            // Create ONLY genuinely unique materials (Mirror, SpeakerCloth, Bakelite, RadioDialGlow, RedNeedle)
            mirrorMat = CreateOrUpdateTrolleyMaterial(AgedMirrorMatPath, null, null, new Color(0.76f, 0.74f, 0.68f, 1f), metallic: 0.92f, smoothness: 0.86f, bumpScale: 1.0f);
            radioClothMat = CreateOrUpdateTrolleyMaterial(RadioClothMatPath, clothTex, null, new Color(0.86f, 0.80f, 0.70f, 1f), metallic: 0.0f, smoothness: 0.14f, bumpScale: 1.0f);
            radioBakeliteMat = CreateOrUpdateTrolleyMaterial(RadioBakeliteMatPath, bakeliteTex, null, new Color(0.92f, 0.88f, 0.84f, 1f), metallic: 0.05f, smoothness: 0.68f, bumpScale: 1.0f);
            radioDialGlowMat = CreateOrUpdateTrolleyMaterial(RadioDialGlowMatPath, null, null, new Color(0.26f, 0.21f, 0.14f, 1f), metallic: 0.0f, smoothness: 0.35f, bumpScale: 1.0f);
            if (radioDialGlowMat != null)
            {
                radioDialGlowMat.EnableKeyword("_EMISSION");
                radioDialGlowMat.SetColor("_EmissionColor", Color.black); // Driven at runtime by MansionVintageRadio!
                EditorUtility.SetDirty(radioDialGlowMat);
            }
            radioNeedleMat = CreateOrUpdateTrolleyMaterial(RadioNeedleMatPath, null, null, new Color(0.76f, 0.10f, 0.08f, 1f), metallic: 0.12f, smoothness: 0.45f, bumpScale: 1.0f);

            AssetDatabase.SaveAssets();

            // Remap all 4 FBXs directly to the shared URP materials!
            RemapModelSlots(SideboardFbxPath, new Dictionary<string, Material>
            {
                { "M_Mansion_DarkWalnut",  walnutMat },
                { "M_Mansion_WalnutInset", walnutInsetMat },
                { "M_Mansion_AntiqueBrass", brassMat },
                { "M_Mansion_KeyholeDark", darkKeyholeMat }
            });
            RemapModelSlots(PedestalFbxPath, new Dictionary<string, Material>
            {
                { "M_Mansion_DarkWalnut",  walnutMat },
                { "M_Mansion_WalnutInset", walnutInsetMat },
                { "M_Mansion_AntiqueBrass", brassMat }
            });
            RemapModelSlots(MirrorFbxPath, new Dictionary<string, Material>
            {
                { "M_Mansion_AntiqueBrass",  brassMat },
                { "M_Mansion_AgedMirror",    mirrorMat },
                { "M_Mansion_DarkWalnut",    walnutMat },
                { "M_Mansion_DarkWalnut.001", walnutMat }
            });
            RemapModelSlots(RadioFbxPath, new Dictionary<string, Material>
            {
                { "M_Mansion_DarkWalnut",  walnutMat },
                { "M_Mansion_AntiqueBrass", brassMat },
                { "M_Radio_SpeakerCloth",  radioClothMat },
                { "M_Radio_DialGlow",      radioDialGlowMat },
                { "M_Radio_Bakelite",      radioBakeliteMat },
                { "M_Radio_RedNeedle",     radioNeedleMat },
                { "M_Radio_DialGlass",     glassMat }
            });
            RemapModelSlots(StatueFbxPath, new Dictionary<string, Material>
            {
                { "M_SimpleBronze", brassMat },
                { "M_GreenMarble",  greenMarbleMat }
            });
            RemapModelSlots(WindowFbxPath, new Dictionary<string, Material>
            {
                { "M_Mansion_WindowWood",    windowWoodMat },
                { "M_AntiqueBrass_Hardware", brassMat },
                { "M_WindowGlass",           windowGlassMat }
            });
        }

        private static void RemapModelSlots(string fbxPath, Dictionary<string, Material> slotMap)
        {
            var mi = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
            if (mi == null) return;
            foreach (var kv in slotMap)
            {
                if (kv.Value != null)
                    mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            }
            mi.SaveAndReimport();
        }

        private static GameObject BuildAntiqueSideboardPrefab(
            Material walnutMat, Material walnutInsetMat, Material brassMat, Material darkKeyholeMat,
            out int doorCount, out int drawerCount, out float topSurfaceY)
        {
            doorCount = 0; drawerCount = 0; topSurfaceY = 0.95f;
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(SideboardFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_AntiqueSideboard");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Locate doors & drawers
            var doors = new List<Transform>();
            var drawers = new List<Transform>();
            Transform mainBody = null;
            foreach (var t in model.GetComponentsInChildren<Transform>(true))
            {
                string n = t.name;
                if (n.IndexOf("Sideboard_Door", System.StringComparison.OrdinalIgnoreCase) >= 0) doors.Add(t);
                else if (n.IndexOf("Sideboard_Drawer", System.StringComparison.OrdinalIgnoreCase) >= 0) drawers.Add(t);
                else if (n.IndexOf("AntiqueSideboard", System.StringComparison.OrdinalIgnoreCase) >= 0) mainBody = t;
            }

            // 1. Auto-upright (+Y): drawers sit ABOVE doors!
            Bounds rawAll = MeasureBounds(root);
            if (drawers.Count > 0 && doors.Count > 0)
            {
                Bounds drB = MeasureTransformListBounds(drawers);
                Bounds doB = MeasureTransformListBounds(doors);
                Vector3 cardinalUp = DominantCardinalAxis(drB.center - doB.center);
                if (Vector3.Dot(cardinalUp, Vector3.up) < 0.99f)
                    holder.localRotation = Quaternion.FromToRotation(cardinalUp, Vector3.up);
            }

            // 2. Auto-front (+Z): doors & drawers sit on the FRONT face relative to body center!
            if (doors.Count > 0)
            {
                Bounds frontB = MeasureTransformListBounds(doors);
                Bounds bodyB = mainBody != null ? MeasureSubtreeBounds(mainBody) : MeasureBounds(root);
                Vector3 rawFwd = frontB.center - bodyB.center;
                rawFwd.y = 0f;
                if (rawFwd.sqrMagnitude > 1e-5f)
                {
                    Vector3 cardinalFwd = DominantCardinalAxis(rawFwd);
                    float yaw = Mathf.Round(Vector3.SignedAngle(cardinalFwd, Vector3.forward, Vector3.up) / 90f) * 90f;
                    holder.localRotation = Quaternion.Euler(0f, yaw, 0f) * holder.localRotation;
                }
            }

            // 3. Uniform scale to grand 1.85m sideboard width, BACK-BOTTOM-CENTER pivot (Y=0, min.z=0 flush against wall!)
            Bounds oriented = MeasureBounds(root);
            float scale = 1.85f / Mathf.Max(0.01f, oriented.size.x);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.min.z);

            // Bind shared materials explicitly
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (mn.Contains("inset") && walnutInsetMat != null) { mats[i] = walnutInsetMat; changed = true; }
                    else if (mn.Contains("walnut") && walnutMat != null) { mats[i] = walnutMat; changed = true; }
                    else if (mn.Contains("brass") && brassMat != null) { mats[i] = brassMat; changed = true; }
                    else if ((mn.Contains("keyhole") || mn.Contains("dark")) && darkKeyholeMat != null) { mats[i] = darkKeyholeMat; changed = true; }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            Bounds fullB = MeasureBounds(root);
            // Measure the ACTUAL flat countertop surface (excluding the raised wooden backsplash lip at the rear!)
            topSurfaceY = DetectLargestFlatTopSurfaceY(root, 0.68f, 1.00f, fullB.max.y);
            MarkStaticVisual(holder.gameObject);

            // 4. Interactive hinged doors (L1/R1 left-hinged, L2/R2 right-hinged — verified against Blender origin!)
            foreach (var d in doors)
            {
                Bounds db = MeasureSubtreeBounds(d);
                if (db.size.sqrMagnitude < 1e-6f) continue;

                // Read each door's exact Blender hinge origin directly (+X edge -> viewer's LEFT +100°, -X edge -> viewer's RIGHT -100°!)
                // Matches all 4 real brass hinges (L1 & L2 hinge LEFT outward, R1 & R2 hinge RIGHT outward)!
                bool hingeLeft = root.transform.InverseTransformPoint(d.position).x >= db.center.x;

                float hingeX = hingeLeft ? (db.max.x - 0.012f) : (db.min.x + 0.012f);
                float swingDeg = hingeLeft ? 100f : -100f;

                GameObject piv = new GameObject("Pivot_" + d.name);
                piv.transform.SetParent(root.transform, false);
                Vector3 hPos = new Vector3(hingeX, db.center.y, db.max.z - 0.010f);
                piv.transform.localPosition = hPos;
                piv.transform.localRotation = Quaternion.identity;
                piv.transform.localScale = Vector3.one;
                d.SetParent(piv.transform, true);
                ClearStaticFlagsRecursive(piv);

                var col = piv.AddComponent<BoxCollider>();
                col.center = db.center - hPos;
                col.size = new Vector3(Mathf.Max(0.05f, db.size.x), Mathf.Max(0.05f, db.size.y), Mathf.Max(0.045f, db.size.z));

                var part = piv.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Cánh Tủ Búp-phê";
                part.Kind = MansionCabinetPartKind.HingedDoor;
                part.MovingPivot = piv.transform;
                part.SwingAngleDeg = swingDeg;
                part.MoveSpeed = 7.5f;
                doorCount++;
            }

            // 5. Interactive sliding drawers (L, C, R — leave center drawer subtly ajar 14% for horror mood!)
            foreach (var dr in drawers)
            {
                Bounds db = MeasureSubtreeBounds(dr);
                if (db.size.sqrMagnitude < 1e-6f) continue;

                GameObject piv = new GameObject("Pivot_" + dr.name);
                piv.transform.SetParent(root.transform, false);
                piv.transform.localPosition = db.center;
                piv.transform.localRotation = Quaternion.identity;
                piv.transform.localScale = Vector3.one;
                dr.SetParent(piv.transform, true);
                ClearStaticFlagsRecursive(piv);

                // Place BoxCollider ONLY on the front drawer face + handle (not covering the hollow interior!)
                // so the player can cleanly pick up items resting inside the open drawer (e.g., Mother's Gilded Teacup)!
                var col = piv.AddComponent<BoxCollider>();
                float frontFaceDepth = 0.055f;
                col.center = new Vector3(0f, 0f, db.extents.z - frontFaceDepth * 0.45f);
                col.size = new Vector3(Mathf.Max(0.08f, db.size.x), Mathf.Max(0.06f, db.size.y), frontFaceDepth);

                var part = piv.AddComponent<MansionCabinetPart>();
                part.PartLabel = "Ngăn Kéo Tủ Búp-phê";
                part.Kind = MansionCabinetPartKind.SlidingDrawer;
                part.MovingPivot = piv.transform;
                part.SlideDistance = Mathf.Clamp(fullB.size.z * 0.58f, 0.24f, 0.36f);
                part.MoveSpeed = 8.5f;
                if (dr.name.EndsWith("_C", System.StringComparison.OrdinalIgnoreCase))
                    part.InitialOpenFraction = 0.14f;
                drawerCount++;
            }

            // 6. Solid top counter + back/side colliders (recessed behind doors/drawers so [E] works cleanly AND props rest solidly on top!)
            GameObject colGo = new GameObject("SideboardBodyColliders");
            colGo.transform.SetParent(root.transform, false);

            var topCol = colGo.AddComponent<BoxCollider>();
            topCol.center = new Vector3(fullB.center.x, topSurfaceY - 0.025f, fullB.center.z);
            topCol.size   = new Vector3(fullB.size.x, 0.05f, fullB.size.z);

            float backDepth = Mathf.Max(0.18f, fullB.size.z * 0.48f);
            var backCol = colGo.AddComponent<BoxCollider>();
            backCol.center = new Vector3(fullB.center.x, fullB.center.y, fullB.min.z + backDepth * 0.5f);
            backCol.size   = new Vector3(fullB.size.x * 0.98f, fullB.size.y, backDepth);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SideboardPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildAntiqueMirrorPrefab(Material walnutMat, Material brassMat, Material mirrorMat)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(MirrorFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_AntiqueMirror");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Auto-orient flat mirror upright (thinnest axis = Z depth, face pointing +Z!)
            Bounds raw = MeasureBounds(root);
            if (raw.size.y <= raw.size.x && raw.size.y <= raw.size.z)
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            else if (raw.size.x <= raw.size.y && raw.size.x <= raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f);

            float avgNormalZ = MeasureSubmeshAverageNormalZ(root, "mirror", "agedmirror");
            if (avgNormalZ < -0.1f)
                holder.localRotation = Quaternion.Euler(0f, 180f, 0f) * holder.localRotation;

            // Ensure the ornate baroque crest sits proudly at the TOP (+Y), never upside-down at the bottom!
            if (MeasureSubmeshBoundsY(root, "mirror", "agedmirror", out float mirMinY, out float mirMaxY, out float mirAvgY))
            {
                Bounds fullMirB = MeasureBounds(root);
                float topCrestOverhang = fullMirB.max.y - mirMaxY;
                float botCrestOverhang = mirMinY - fullMirB.min.y;
                if (botCrestOverhang > topCrestOverhang + 0.005f)
                {
                    holder.localRotation = Quaternion.Euler(0f, 0f, 180f) * holder.localRotation;
                }
            }

            // Uniform scale to grand 1.20m width, BACK-center pivot (min.z = 0 flush against wall!)
            Bounds oriented = MeasureBounds(root);
            float scale = 1.20f / Mathf.Max(0.01f, oriented.size.x);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.center.y, -scaled.min.z);

            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (mn.Contains("mirror") && mirrorMat != null) { mats[i] = mirrorMat; changed = true; }
                    else if (mn.Contains("brass") && brassMat != null) { mats[i] = brassMat; changed = true; }
                    else if (mn.Contains("walnut") && walnutMat != null) { mats[i] = walnutMat; changed = true; }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }

            Bounds finalB = MeasureBounds(root);
            var col = root.AddComponent<BoxCollider>();
            col.center = finalB.center;
            col.size = new Vector3(finalB.size.x, finalB.size.y, Mathf.Max(0.06f, finalB.size.z));

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, MirrorPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildVintageRadioPrefab(
            Material walnutMat, Material brassMat, Material clothMat, Material bakeliteMat,
            Material dialGlowMat, Material needleMat, Material glassMat)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(RadioFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_VintageRadio1950s");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            Transform knobPower = FindChildByExactOrContains(model.transform, "Knob_Power");
            Transform needle    = FindChildByExactOrContains(model.transform, "Radio_Needle");
            Transform radioBody = FindChildByExactOrContains(model.transform, "VintageRadio");

            var allKnobs = new List<Transform>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Knob", System.StringComparison.OrdinalIgnoreCase) >= 0 && t.GetComponentInChildren<Renderer>(true) != null)
                    allKnobs.Add(t);
            }
            if (allKnobs.Count == 0 && knobPower != null)
                allKnobs.Add(knobPower);

            // 1. Auto-front (+Z): knobs protrude OUTSIDE the front face of the radio body (normalized offset ~1.0+ on front axis!)
            if (allKnobs.Count > 0)
            {
                Bounds knobsB = MeasureTransformListBounds(allKnobs);
                Bounds bodyB  = radioBody != null ? MeasureSubtreeBounds(radioBody) : MeasureBounds(root);
                Vector3 rawDelta = knobsB.center - bodyB.center;
                Vector3 normDelta = new Vector3(
                    rawDelta.x / Mathf.Max(1e-4f, bodyB.extents.x),
                    rawDelta.y / Mathf.Max(1e-4f, bodyB.extents.y),
                    rawDelta.z / Mathf.Max(1e-4f, bodyB.extents.z));
                Vector3 frontAxis = DominantCardinalAxis(normDelta);
                if (Vector3.Dot(frontAxis, Vector3.forward) < -0.99f)
                    holder.localRotation = Quaternion.Euler(0f, 180f, 0f) * holder.localRotation;
                else if (Vector3.Dot(frontAxis, Vector3.forward) < 0.99f)
                    holder.localRotation = Quaternion.FromToRotation(frontAxis, Vector3.forward) * holder.localRotation;

                // 2. Roll around +Z so the 3 knobs form a HORIZONTAL row along X (never stacked vertically!)
                knobsB = MeasureTransformListBounds(allKnobs);
                if (knobsB.size.y > knobsB.size.x * 1.15f)
                    holder.localRotation = Quaternion.Euler(0f, 0f, 90f) * holder.localRotation;

                // 3. Ensure the horizontal knob row sits along the BOTTOM (-Y), with speaker grille & dial ABOVE (+Y)!
                knobsB = MeasureTransformListBounds(allKnobs);
                Bounds fullB = MeasureBounds(root);
                if (knobsB.center.y > fullB.center.y)
                    holder.localRotation = Quaternion.Euler(0f, 0f, 180f) * holder.localRotation;
            }

            // 4. Uniform scale to authentic 0.46m wide 1950s tabletop radio (~0.30m tall), bottom-center pivot (Y = 0)
            Bounds oriented = MeasureBounds(root);
            float scale = 0.46f / Mathf.Max(0.01f, oriented.size.x);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            Renderer dialGlowRend = null;
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (mn.Contains("walnut") && walnutMat != null) { mats[i] = walnutMat; changed = true; }
                    else if (mn.Contains("brass") && brassMat != null) { mats[i] = brassMat; changed = true; }
                    else if (mn.Contains("cloth") && clothMat != null) { mats[i] = clothMat; changed = true; }
                    else if (mn.Contains("bakelite") && bakeliteMat != null) { mats[i] = bakeliteMat; changed = true; }
                    else if (mn.Contains("dialglow") && dialGlowMat != null) { mats[i] = dialGlowMat; dialGlowRend = mr; changed = true; }
                    else if (mn.Contains("needle") && needleMat != null) { mats[i] = needleMat; changed = true; }
                    else if (mn.Contains("glass") && glassMat != null) { mats[i] = glassMat; changed = true; }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            // Wrap PowerKnob & TuningNeedle in clean uniform pivots for smooth runtime motion
            Transform powerKnobPivot = null;
            if (knobPower != null)
            {
                Bounds kb = MeasureSubtreeBounds(knobPower);
                powerKnobPivot = new GameObject("Pivot_PowerKnob").transform;
                powerKnobPivot.SetParent(root.transform, false);
                powerKnobPivot.localPosition = kb.center;
                knobPower.SetParent(powerKnobPivot, true);
            }

            Transform needlePivot = null;
            if (needle != null)
            {
                Bounds nb = MeasureSubtreeBounds(needle);
                needlePivot = new GameObject("Pivot_TuningNeedle").transform;
                needlePivot.SetParent(root.transform, false);
                needlePivot.localPosition = nb.center;
                needle.SetParent(needlePivot, true);
            }

            // Tiny warm amber vacuum-tube dial glow light (enabled only when radio is ON!)
            Bounds finalB = MeasureBounds(root);
            GameObject glowLtGo = new GameObject("RadioDialGlowLight");
            glowLtGo.transform.SetParent(root.transform, false);
            glowLtGo.transform.localPosition = new Vector3(finalB.center.x, finalB.center.y + finalB.size.y * 0.14f, finalB.max.z + 0.05f);
            Light glowLt = glowLtGo.AddComponent<Light>();
            glowLt.type = LightType.Point;
            glowLt.color = new Color(1.0f, 0.72f, 0.28f);
            glowLt.intensity = 0.42f;
            glowLt.range = 0.85f;
            glowLt.shadows = LightShadows.None;
            glowLt.enabled = false;

            var col = root.AddComponent<BoxCollider>();
            col.center = finalB.center;
            col.size = finalB.size;

            var radioComp = root.AddComponent<MansionVintageRadio>();
            radioComp.PowerKnob = powerKnobPivot;
            radioComp.TuningNeedle = needlePivot;
            radioComp.DialGlowRenderer = dialGlowRend;
            radioComp.DialGlowLight = glowLt;
            radioComp.IsTurnedOn = false;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, RadioPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildPedestalStandPrefab(
            Material walnutMat, Material walnutInsetMat, Material brassMat, out float topSurfaceY)
        {
            topSurfaceY = 0.92f;
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(PedestalFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_PedestalStand");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Auto-upright: tallest axis of pedestal column must be +Y!
            Bounds raw = MeasureBounds(root);
            if (raw.size.z >= raw.size.y && raw.size.z >= raw.size.x)
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            else if (raw.size.x >= raw.size.y && raw.size.x >= raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Uniform scale to authentic 0.92m tall antique pedestal stand, bottom-center pivot (Y = 0)
            Bounds oriented = MeasureBounds(root);
            float scale = 0.92f / Mathf.Max(0.01f, oriented.size.y);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (mn.Contains("inset") && walnutInsetMat != null) { mats[i] = walnutInsetMat; changed = true; }
                    else if (mn.Contains("walnut") && walnutMat != null) { mats[i] = walnutMat; changed = true; }
                    else if (mn.Contains("brass") && brassMat != null) { mats[i] = brassMat; changed = true; }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            Bounds finalB = MeasureBounds(root);
            topSurfaceY = DetectLargestFlatTopSurfaceY(root, 0.78f, 1.00f, finalB.max.y);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(finalB.center.x, topSurfaceY * 0.5f, finalB.center.z);
            col.size = new Vector3(finalB.size.x * 0.92f, topSurfaceY, finalB.size.z * 0.92f);

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PedestalPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildDriedFlowerVasePrefab(Material sharedBrassMat)
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(DriedVaseGlbPath);
            if (glb == null) return null;

            GameObject root = new GameObject("PF_Dining_DriedFlowerVase");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Auto-upright: SM_DriedFlower_AlphaCards always sits ABOVE the porcelain vase!
            Transform flowersTr = FindChildByExactOrContains(model.transform, "DriedFlower_Alpha");
            Transform vaseTr    = FindChildByExactOrContains(model.transform, "DriedFlowerVase");
            if (flowersTr != null && vaseTr != null)
            {
                Bounds fB = MeasureSubtreeBounds(flowersTr);
                Bounds vB = MeasureSubtreeBounds(vaseTr);
                Vector3 upDir = DominantCardinalAxis(fB.center - vB.center);
                if (Vector3.Dot(upDir, Vector3.up) < 0.99f)
                    holder.localRotation = Quaternion.FromToRotation(upDir, Vector3.up);
            }

            // Uniform scale to lush 0.68m tall dried bouquet in antique porcelain vase, bottom-center pivot (Y = 0)
            Bounds oriented = MeasureBounds(root);
            float scale = 0.68f / Mathf.Max(0.01f, oriented.size.y);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool isAlphaCard = mr.gameObject.name.IndexOf("Alpha", System.StringComparison.OrdinalIgnoreCase) >= 0;
                if (sharedBrassMat != null)
                {
                    var mats = mr.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        if (mats[i] != null && mats[i].name.IndexOf("AntiqueBrass", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            mats[i] = sharedBrassMat;
                            changed = true;
                        }
                    }
                    if (changed) mr.sharedMaterials = mats;
                }
                // Disable shadow casting on alpha-blended flower cards so dried stems never cast boxy quad shadows!
                mr.shadowCastingMode = isAlphaCard ? ShadowCastingMode.Off : ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            Bounds finalB = MeasureBounds(root);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(finalB.center.x, finalB.size.y * 0.35f, finalB.center.z);
            col.size = new Vector3(finalB.size.x * 0.65f, finalB.size.y * 0.70f, finalB.size.z * 0.65f);

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, DriedVasePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildPhilosopherStatuePrefab(Material sharedBrassMat, Material greenMarbleMat)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(StatueFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_PhilosopherStatue");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Bind shared M_Mansion_AntiqueBrass (reusing Shared1950s/Text_Dong.png!) & M_Mansion_GreenMarble
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if ((mn.Contains("bronze") || mn.Contains("brass")) && sharedBrassMat != null)
                    {
                        mats[i] = sharedBrassMat;
                        changed = true;
                    }
                    else if (mn.Contains("marble") && greenMarbleMat != null)
                    {
                        mats[i] = greenMarbleMat;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            // Standard artist Blender Z-up -> Unity Y-up front (+Z) orientation (matches Sideboard, Mirror, Radio, Pedestal!)
            Bounds raw = MeasureBounds(root);
            if (raw.size.z >= raw.size.y && raw.size.z >= raw.size.x)
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            else if (raw.size.x >= raw.size.y && raw.size.x >= raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f);

            // Verify bronze philosopher sits ABOVE the green marble plinth; flip upright if inverted!
            if (MeasureSubmeshBoundsY(root, "brass", "bronze", out _, out _, out float bronzeAvgY) &&
                MeasureSubmeshBoundsY(root, "marble", "greenmarble", out _, out _, out float marbleAvgY) &&
                bronzeAvgY < marbleAvgY - 0.005f)
            {
                holder.localRotation = Quaternion.Euler(180f, 0f, 0f) * holder.localRotation;
            }

            // Uniform scale to stately 0.56m tall bust/statue (keeping plinth neatly inside the 0.38m Pedestal top!), bottom-center pivot (Y = 0)
            Bounds oriented = MeasureBounds(root);
            float scale = 0.56f / Mathf.Max(0.01f, oriented.size.y);
            float maxFootprint = Mathf.Max(oriented.size.x, oriented.size.z) * scale;
            if (maxFootprint > 0.30f)
                scale *= 0.30f / maxFootprint;
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            Bounds finalB = MeasureBounds(root);
            var col = root.AddComponent<BoxCollider>();
            col.center = finalB.center;
            col.size = new Vector3(finalB.size.x * 0.88f, finalB.size.y, finalB.size.z * 0.88f);

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, StatuePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material CreateOrUpdateAntiqueWindowGlassMaterial(string matPath)
        {
            Shader sh = Shader.Find("Mansion/AntiqueWindowGlass");
            if (sh == null)
            {
                Debug.LogWarning("[MansionDiningSetPlacer] Shader 'Mansion/AntiqueWindowGlass' not found yet; falling back to URP Lit transparent.");
                return CreateFallbackAntiqueGlassMaterial(matPath);
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }

            // Tuned directly against the Blender aged double-casement reference image:
            // dusty frosted pane edges + misty translucent center + subtle hand-blown glass reflection sheen!
            mat.SetColor("_GlassTint", new Color(0.46f, 0.52f, 0.56f, 1f));
            mat.SetColor("_DustColor", new Color(0.58f, 0.55f, 0.49f, 1f));
            mat.SetColor("_SpecColor", new Color(0.95f, 0.97f, 1.0f, 1f));
            mat.SetFloat("_ClearOpacity", 0.22f);
            mat.SetFloat("_DustOpacity", 0.68f);
            mat.SetFloat("_EdgeFrostWidth", 0.24f);
            mat.SetFloat("_EdgeFrostStrength", 0.94f);
            mat.SetFloat("_CloudGrimeStrength", 0.56f);
            mat.SetFloat("_RippleStrength", 0.026f);
            mat.SetFloat("_ReflectionStrength", 0.80f);
            mat.SetFloat("_FresnelPower", 2.75f);
            mat.SetFloat("_GlossClear", 165f);
            mat.SetFloat("_SpecStrength", 1.35f);
            mat.renderQueue = 3005;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateOrUpdateWindowBackdropMaterial(string matPath, Texture2D skyTex)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }

            if (skyTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", skyTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", skyTex);
            }
            // Moody overcast silver-slate night moonlight behind the dusty glass (matches reference without washing out dark horror mood!)
            Color tint = new Color(0.76f, 0.80f, 0.86f, 1f);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject BuildDoubleCasementWindowPrefab(
            Material windowWoodMat, Material sharedBrassMat, Material windowGlassMat, Material backdropMat)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(WindowFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Mansion_WindowDoubleCasement");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Bind shared materials explicitly (WindowWood + shared AntiqueBrass + custom AntiqueWindowGlass!)
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if ((mn.Contains("glass") || mn.Contains("windowglass")) && windowGlassMat != null)
                    {
                        mats[i] = windowGlassMat;
                        changed = true;
                    }
                    else if ((mn.Contains("brass") || mn.Contains("hardware")) && sharedBrassMat != null)
                    {
                        mats[i] = sharedBrassMat;
                        changed = true;
                    }
                    else if ((mn.Contains("wood") || mn.Contains("window")) && windowWoodMat != null)
                    {
                        mats[i] = windowWoodMat;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }

            // 1. Auto-upright: thinnest axis = Z depth, tallest axis = Y height!
            Bounds raw = MeasureBounds(root);
            if (raw.size.y <= raw.size.x && raw.size.y <= raw.size.z)
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            else if (raw.size.x <= raw.size.y && raw.size.x <= raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Ensure height (Y) > width (X) for a tall double-casement window
            Bounds rotB = MeasureBounds(root);
            if (rotB.size.x > rotB.size.y * 1.05f)
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f) * holder.localRotation;

            // 2. Ensure the 2 lower casement sashes (Sash_Left / Sash_Right) sit BELOW the top transom!
            var sashes = new List<Transform>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Sash", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    sashes.Add(t);
            }
            if (sashes.Count > 0)
            {
                Bounds sashB = MeasureTransformListBounds(sashes);
                Bounds fullCheck = MeasureBounds(root);
                if (sashB.center.y > fullCheck.center.y + 0.01f)
                    holder.localRotation = Quaternion.Euler(0f, 0f, 180f) * holder.localRotation;
            }

            // 3. Ensure interior brass hardware (handle & hinges) sits on the +Z FRONT side of the glass panes
            //    (compare against glassAvgZ rather than full frame center, because the deep interior sill projects far forward!)
            if (MeasureSubmeshBoundsZ(root, "brass", "hardware", out _, out _, out float brassAvgZ) &&
                MeasureSubmeshBoundsZ(root, "glass", "windowglass", out _, out _, out float glassAvgZ))
            {
                if (brassAvgZ < glassAvgZ - 0.001f)
                    holder.localRotation = Quaternion.Euler(0f, 180f, 0f) * holder.localRotation;
            }

            // 4. Scale cleanly to fit ALL 8 Mansion windows behind the velvet curtains (2.02m W x 2.56m H, depth <= 0.19m!)
            Bounds oriented = MeasureBounds(root);
            float sx = 2.02f / Mathf.Max(0.01f, oriented.size.x);
            float sy = 2.56f / Mathf.Max(0.01f, oriented.size.y);
            float sz = Mathf.Min(sx, 0.19f / Mathf.Max(0.01f, oriented.size.z));
            holder.localScale = new Vector3(sx, sy, sz);

            // BACK-CENTER pivot (min.z = 0 flush against interior wall!)
            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.center.y, -scaled.min.z);

            // 5. Opaque moonlit stormy night-sky backing tucked cleanly inside the back of the frame behind the glass panes
            //    (prevents the solid mansion wall from bleeding through transparent glass AND creates real 3D parallax!)
            Bounds finalB = MeasureBounds(root);
            GameObject backdrop = GameObject.CreatePrimitive(PrimitiveType.Quad);
            backdrop.name = "WindowNightBackdrop";
            var bdCol = backdrop.GetComponent<Collider>();
            if (bdCol != null) UnityEngine.Object.DestroyImmediate(bdCol);
            backdrop.transform.SetParent(root.transform, false);
            backdrop.transform.localPosition = new Vector3(0f, 0.01f, 0.014f);
            backdrop.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Unity Quad faces -Z -> flip to face +Z!
            backdrop.transform.localScale = new Vector3(finalB.size.x * 0.83f, finalB.size.y * 0.86f, 1f);
            var bdMr = backdrop.GetComponent<MeshRenderer>();
            if (bdMr != null)
            {
                if (backdropMat != null) bdMr.sharedMaterial = backdropMat;
                bdMr.shadowCastingMode = ShadowCastingMode.Off;
                bdMr.receiveShadows = false;
            }

            var col = root.AddComponent<BoxCollider>();
            col.center = finalB.center;
            col.size = new Vector3(finalB.size.x, finalB.size.y, Mathf.Max(0.08f, finalB.size.z));

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WindowPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static int ReplaceAllMansionWindows(GameObject windowPrefab)
        {
            if (windowPrefab == null) return 0;
            GameObject decor = GameObject.Find("Mansion_1950s_Decor");
            if (decor == null) return 0;

            int count = 0;
            foreach (Transform win in decor.transform)
            {
                if (win == null || !win.name.StartsWith("Window_")) continue;

                // Destroy ONLY the old boxy window frame/glass/mullions (preserve velvet curtains, brass rod & MoonlightSpill!)
                for (int i = win.childCount - 1; i >= 0; i--)
                {
                    Transform ch = win.GetChild(i);
                    string cn = ch.name;
                    if (cn == "GlassPane" || cn == "FrameTop" || cn == "FrameBot" ||
                        cn == "FrameL" || cn == "FrameR" || cn == "MullionV" ||
                        cn == "MullionH1" || cn == "MullionH2" || cn == "WindowDoubleCasement_3D")
                    {
                        UnityEngine.Object.DestroyImmediate(ch.gameObject);
                    }
                }

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(windowPrefab, win);
                inst.name = "WindowDoubleCasement_3D";
                inst.transform.localPosition = new Vector3(0f, 0.04f, -0.015f);
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one;
                EditorUtility.SetDirty(inst);
                count++;
            }

            return count;
        }

        private static Material CreateOrUpdateDoorLockPlateMaterial(string matPath, Texture2D lockPlateTex)
        {
            // Ensure alpha cutout is imported cleanly on Text_DoorDetail.png
            if (lockPlateTex != null)
            {
                string texPath = AssetDatabase.GetAssetPath(lockPlateTex);
                var ti = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (ti != null && !ti.alphaIsTransparency)
                {
                    ti.alphaIsTransparency = true;
                    ti.SaveAndReimport();
                    lockPlateTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
                }
            }

            Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else if (mat.shader != sh)
            {
                mat.shader = sh;
            }

            if (lockPlateTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", lockPlateTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", lockPlateTex);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.95f, 0.90f, 0.80f, 1f));
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", 0.84f);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.54f);
            if (mat.HasProperty("_AlphaClip")) mat.SetFloat("_AlphaClip", 1f);
            if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.45f);
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f); // Double-sided lockplate
            mat.EnableKeyword("_ALPHATEST_ON");
            mat.SetOverrideTag("RenderType", "TransparentCutout");
            mat.renderQueue = (int)RenderQueue.AlphaTest;

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ApplyDoorMaterials(
            GameObject root, Material doorWoodMat, Material brassMat, Material lockPlateMat, Material transomGlassMat)
        {
            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool isLockPlateObj = mr.gameObject.name.IndexOf("LockPlate", System.StringComparison.OrdinalIgnoreCase) >= 0;
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if ((isLockPlateObj || mn.Contains("material.005") || mn.Contains("lockplate")) && lockPlateMat != null)
                    {
                        mats[i] = lockPlateMat;
                        changed = true;
                    }
                    else if ((mn.Contains("glass") || mn.Contains("transom")) && transomGlassMat != null)
                    {
                        mats[i] = transomGlassMat;
                        changed = true;
                    }
                    else if ((mn.Contains("brass") || mn.Contains("hardware")) && brassMat != null)
                    {
                        mats[i] = brassMat;
                        changed = true;
                    }
                    else if ((mn.Contains("wood") || mn.Contains("walnut") || mn.Contains("door")) && doorWoodMat != null)
                    {
                        mats[i] = doorWoodMat;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
            }
        }

        private static int ReplaceAllMansionDoors(
            Material doorWoodMat, Material brassMat, Material lockPlateMat, Material transomGlassMat, Material backdropMat)
        {
            GameObject singleGlb = AssetDatabase.LoadAssetAtPath<GameObject>(SingleDoorGlbPath);
            GameObject doubleGlb = AssetDatabase.LoadAssetAtPath<GameObject>(DoubleDoorGlbPath);
            if (singleGlb == null && doubleGlb == null) return 0;

            var allDoors = Object.FindObjectsByType<MansionDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            if (allDoors == null || allDoors.Length == 0) return 0;

            // Remove old boxy Rosewood_DoorCasings generated by MansionWainscotingPlacer so there is NEVER a double frame!
            GameObject oldRosewoodCasings = GameObject.Find("Rosewood_DoorCasings");
            if (oldRosewoodCasings != null)
                UnityEngine.Object.DestroyImmediate(oldRosewoodCasings);

            int replaced = 0;

            foreach (var door in allDoors)
            {
                if (door == null) continue;
                bool isDouble = door.HingePivotRight != null || door.IsEmergencyExit;
                GameObject srcGlb = isDouble ? (doubleGlb ?? singleGlb) : (singleGlb ?? doubleGlb);
                if (srcGlb == null) continue;

                // Ensure HingePivot exists
                if (door.HingePivot == null)
                {
                    var hp = new GameObject("HingePivot").transform;
                    hp.SetParent(door.transform, false);
                    door.HingePivot = hp;
                }

                // For the Grand South Emergency Exit Double Door, raise F1_Outer_South_Lintel* from 2.90m -> 3.86m
                // (sealing 3.86..4.20m under the Floor 2 slab) so the monumental 1950s Double Door reaches ~3.88m cleanly
                // toward the 3.90m Foyer ceiling instead of looking squashed!
                if (isDouble && door.IsEmergencyExit)
                {
                    foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                    {
                        if (mf == null || !mf.gameObject.name.StartsWith("F1_Outer_South_Lintel")) continue;
                        if (mf.sharedMesh == null) continue;
                        float origH = Mathf.Max(0.1f, mf.sharedMesh.bounds.size.y);
                        float newH = 0.34f; // Spans Y = 3.86m .. 4.20m cleanly!
                        mf.transform.localScale = new Vector3(1f, newH / origH, 1f);
                        Vector3 lp = mf.transform.position;
                        mf.transform.position = new Vector3(lp.x, 3.86f + newH * 0.5f, lp.z);
                        EditorUtility.SetDirty(mf.transform);
                    }
                }

                // Exact MansionMap doorway opening dimensions (1.40x2.45m interior single doors; 2.80x3.86m grand double exit gate!)
                float openW = isDouble ? 2.80f : 1.40f;
                float openH = isDouble ? (door.IsEmergencyExit ? 3.86f : 2.90f) : 2.45f;
                // - Interior single doors (0.24m wall + 0.075m wainscoting each side): 0.44m frame depth centered at Z=0.
                // - Exterior South Double Exit Gate (1.00m thick South wall, interior wall at localZ=+0.50m, wainscoting at +0.58m):
                //   mount cleanly at realistic 0.56m depth shifted forward to localZ=+0.44m so vertical pilasters sit at +0.622m
                //   (+4.2cm IN FRONT OF wainscoting & +12cm IN FRONT OF grey stone wall) without stretching the frame 3.7x deep!
                float targetDepth = isDouble ? (door.IsEmergencyExit ? 0.56f : 0.44f) : 0.44f;
                float doorLocalOffsetZ = (isDouble && door.IsEmergencyExit) ? 0.44f : 0f;

                // 1. Instantiate & unpack GLB at world origin for clean, glTFast-invariant measurement
                GameObject tempRoot = new GameObject("TempDoorBuild");
                tempRoot.transform.position = Vector3.zero;
                tempRoot.transform.rotation = Quaternion.identity;
                tempRoot.transform.localScale = Vector3.one;

                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(srcGlb);
                PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                model.transform.SetParent(tempRoot.transform, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                StripColliders(model);
                ApplyDoorMaterials(model, doorWoodMat, brassMat, lockPlateMat, transomGlassMat);

                // Fix DoubleDoor.glb missing front-left handle (Node 0 wasn't parented to Door_LockPlate.001 in Blender export)
                if (isDouble)
                {
                    Transform srcHandle = null;
                    Transform emptyPlate = null;
                    foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                    {
                        if (srcHandle == null && t.name.IndexOf("LeverHandle", System.StringComparison.OrdinalIgnoreCase) >= 0 && t.localPosition.z > 0f)
                            srcHandle = t;
                        if (emptyPlate == null && t.name.IndexOf("LockPlate", System.StringComparison.OrdinalIgnoreCase) >= 0 && t.childCount == 0)
                            emptyPlate = t;
                    }
                    if (emptyPlate != null && srcHandle != null)
                    {
                        GameObject clonedHandle = Object.Instantiate(srcHandle.gameObject, emptyPlate);
                        clonedHandle.name = "Door_LeverHandle_Fixed";
                        clonedHandle.transform.localPosition = srcHandle.localPosition;
                        clonedHandle.transform.localRotation = srcHandle.localRotation;
                        clonedHandle.transform.localScale = new Vector3(-srcHandle.localScale.x, srcHandle.localScale.y, srcHandle.localScale.z);
                    }
                }

                // Locate Frame & Leaf transform(s) — handle glTFast collapsing a single root node (e.g. DoubleDoor.glb's Door_Frame.002 -> "DoubleDoor")!
                Transform frameTr = null;
                Transform leafLeftTr = null;
                Transform leafRightTr = null;
                foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                {
                    string tn = t.name;
                    if (frameTr == null && tn.IndexOf("Door_Frame", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        frameTr = t;
                    else if (tn.IndexOf("Door_Leaf_Left", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        leafLeftTr = t;
                    else if (tn.IndexOf("Door_Leaf_Right", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        leafRightTr = t;
                    else if (!isDouble && leafLeftTr == null && tn.IndexOf("Door_Leaf", System.StringComparison.OrdinalIgnoreCase) >= 0)
                        leafLeftTr = t;
                }

                // Fallback when glTFast renames the root frame mesh (e.g. DoubleDoor.glb single-root Door_Frame.002 imported as "DoubleDoor"):
                if (frameTr == null)
                {
                    foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
                    {
                        Transform t = mr.transform;
                        bool isLeafPart = (leafLeftTr != null && (t == leafLeftTr || t.IsChildOf(leafLeftTr)))
                                       || (leafRightTr != null && (t == leafRightTr || t.IsChildOf(leafRightTr)));
                        if (!isLeafPart)
                        {
                            frameTr = t;
                            break;
                        }
                    }
                }

                if (frameTr == null || leafLeftTr == null)
                {
                    Debug.LogWarning($"[MansionDiningSetPlacer] Could not find Door Frame/Leaf inside '{srcGlb.name}' for '{door.name}'.");
                    UnityEngine.Object.DestroyImmediate(tempRoot);
                    continue;
                }

                // Detach leaves from frame into tempRoot (keeping exact assembled positions) so frame & leaves measure cleanly
                frameTr.SetParent(tempRoot.transform, true);
                leafLeftTr.SetParent(tempRoot.transform, true);
                if (leafRightTr != null) leafRightTr.SetParent(tempRoot.transform, true);
                if (model != null && model.transform != frameTr && model.transform != leafLeftTr && model.transform != leafRightTr)
                    UnityEngine.Object.DestroyImmediate(model);

                // Center frame at X=0, Y_min=0, Z=0
                Bounds rawFrameB = MeasureSubtreeBounds(frameTr);
                Vector3 centerShift = new Vector3(-rawFrameB.center.x, -rawFrameB.min.y, -rawFrameB.center.z);
                frameTr.position += centerShift;
                leafLeftTr.position += centerShift;
                if (leafRightTr != null) leafRightTr.position += centerShift;

                // Ensure glTFast coordinate flip never puts a single door's hinge on the wrong side:
                // GrandMansion40x30Builder expects SingleDoor hinge on LEFT (-X), handle on RIGHT (+X)!
                if (!isDouble)
                {
                    Bounds lb = MeasureSubtreeBounds(leafLeftTr);
                    Transform lp = FindChildByExactOrContains(leafLeftTr, "LockPlate");
                    if (lp != null)
                    {
                        Bounds lpb = MeasureSubtreeBounds(lp);
                        if (lpb.center.x < lb.center.x)
                            tempRoot.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                    }
                }
                else if (leafRightTr != null)
                {
                    // Ensure leafLeft is strictly on -X and leafRight is strictly on +X!
                    if (MeasureSubtreeBounds(leafLeftTr).center.x > MeasureSubtreeBounds(leafRightTr).center.x)
                    {
                        Transform tmp = leafLeftTr;
                        leafLeftTr = leafRightTr;
                        leafRightTr = tmp;
                    }
                }

                // Scale outer casing cleanly to wrap wall edges & wainscoting ends AND hide the lintel underside completely:
                // - DoubleDoor.glb's vertical pilasters are 84.9% of cornice width (0.736/0.867) -> scale cornice to 3.64m (openW + 0.84m)
                //   so vertical pilasters reach +/-1.55m (covering +/-1.51m wainscoting ends) while height rises majestically to 3.88m!
                Bounds orientedFrameB = MeasureSubtreeBounds(frameTr);
                float sx = (openW + (isDouble ? 0.84f : 0.32f)) / Mathf.Max(0.01f, orientedFrameB.size.x);
                float sy = (openH + (isDouble ? (door.IsEmergencyExit ? 0.02f : 0.16f) : 0.13f)) / Mathf.Max(0.01f, orientedFrameB.size.y);
                float frameSz = targetDepth / Mathf.Max(0.01f, orientedFrameB.size.z);
                float leafSz = Mathf.Clamp(frameSz, 1.0f, 1.32f);

                // Apply uniform XY + realistic leafSz to tempRoot first, then adjust ONLY the static Frame along Z!
                tempRoot.transform.localScale = new Vector3(sx, sy, leafSz);
                if (frameSz > leafSz + 0.01f)
                {
                    Vector3 fScl = frameTr.localScale;
                    fScl.z *= frameSz / leafSz;
                    frameTr.localScale = fScl;
                }

                // Tuck DoubleDoor leaves solidly up into the transom divider bar & close the center seam cleanly!
                if (isDouble)
                {
                    Vector3 lScl = leafLeftTr.localScale;
                    lScl.x *= 1.020f;
                    lScl.y *= 1.072f;
                    leafLeftTr.localScale = lScl;

                    if (leafRightTr != null)
                    {
                        Vector3 rScl = leafRightTr.localScale;
                        rScl.x *= 1.020f;
                        rScl.y *= 1.072f;
                        leafRightTr.localScale = rScl;
                    }
                }

                // Re-align exact floor Y=0 & center X/Z after scaling (+ interior wall Z offset for thick exterior exit wall!)
                Bounds scaledFrameB = MeasureSubtreeBounds(frameTr);
                Vector3 postShift = new Vector3(-scaledFrameB.center.x, -scaledFrameB.min.y, -scaledFrameB.center.z + doorLocalOffsetZ);
                frameTr.position += postShift;
                leafLeftTr.position += postShift;
                if (leafRightTr != null) leafRightTr.position += postShift;

                // Measure final real-world leaf bounds in doorway-local coordinates (before moving tempRoot to door!)
                Bounds leafLB = MeasureSubtreeBounds(leafLeftTr);
                Bounds leafRB = leafRightTr != null ? MeasureSubtreeBounds(leafRightTr) : default;

                // Move tempRoot cleanly onto the target MansionDoor's world position & wall orientation
                tempRoot.transform.position = door.transform.position;
                tempRoot.transform.rotation = door.transform.rotation * tempRoot.transform.rotation;

                // 2. Remove old boxy ProBuilder door meshes & any prior 3D door meshes
                DestroyDoorVisualChildren(door.transform);
                DestroyDoorVisualChildren(door.HingePivot);
                if (door.HingePivotRight != null) DestroyDoorVisualChildren(door.HingePivotRight);

                // 3. Attach static Door Frame under door.transform (no blocking collider!)
                frameTr.SetParent(door.transform, true);
                frameTr.name = "DoorFrame_3D";
                MarkStaticVisual(frameTr.gameObject);

                // 3b. For the Exterior Emergency Exit Double Door:
                //     - Mount stormy moonlit night-sky backdrop directly behind the transom glass & closed door opening
                //     - Add a dark solid wood top door-stop reveal tucked cleanly under the transom divider so looking up from
                //       close range NEVER reveals any bright gap above the door leaves!
                if (isDouble && door.IsEmergencyExit)
                {
                    if (backdropMat != null)
                    {
                        GameObject bd = GameObject.CreatePrimitive(PrimitiveType.Quad);
                        bd.name = "DoorFrame_NightBackdrop";
                        var bdCol = bd.GetComponent<Collider>();
                        if (bdCol != null) UnityEngine.Object.DestroyImmediate(bdCol);
                        bd.transform.SetParent(door.transform, false);
                        bd.transform.localPosition = new Vector3(0f, openH * 0.50f, doorLocalOffsetZ - targetDepth * 0.44f);
                        bd.transform.localRotation = Quaternion.Euler(0f, 180f, 0f); // Unity Quad faces -Z -> flip to face +Z into Foyer!
                        bd.transform.localScale = new Vector3(openW * 0.96f, openH * 0.98f, 1f);
                        var bdMr = bd.GetComponent<MeshRenderer>();
                        if (bdMr != null)
                        {
                            bdMr.sharedMaterial = backdropMat;
                            bdMr.shadowCastingMode = ShadowCastingMode.Off;
                            bdMr.receiveShadows = false;
                        }
                        MarkStaticVisual(bd);
                    }

                    // Recessed inner top light-seal baffle tucked strictly INSIDE the pilasters behind the carved transom bar
                    // (completely invisible from the front, never pokes across the vertical pilasters!)
                    float innerClearW = leafRightTr != null ? (leafRB.max.x - leafLB.min.x) : (openW * 0.84f);
                    GameObject stopBar = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    stopBar.name = "DoorFrame_TopStopSeal";
                    var sbCol = stopBar.GetComponent<Collider>();
                    if (sbCol != null) UnityEngine.Object.DestroyImmediate(sbCol);
                    stopBar.transform.SetParent(door.transform, false);
                    stopBar.transform.localPosition = new Vector3(0f, leafLB.max.y + 0.015f, doorLocalOffsetZ - 0.06f);
                    stopBar.transform.localRotation = Quaternion.identity;
                    stopBar.transform.localScale = new Vector3(innerClearW * 0.98f, 0.06f, 0.16f);
                    var sbMr = stopBar.GetComponent<MeshRenderer>();
                    if (sbMr != null && doorWoodMat != null)
                    {
                        sbMr.sharedMaterial = doorWoodMat;
                        sbMr.shadowCastingMode = ShadowCastingMode.On;
                        sbMr.receiveShadows = true;
                    }
                    MarkStaticVisual(stopBar);
                }

                // 4. Attach Left/Main Door Leaf under HingePivot at exact scaled left hinge edge (min.x)!
                door.HingePivot.localPosition = new Vector3(leafLB.min.x, 0f, leafLB.center.z);
                door.HingePivot.localRotation = Quaternion.identity;
                door.HingePivot.localScale = Vector3.one;
                leafLeftTr.SetParent(door.HingePivot, true);
                leafLeftTr.name = isDouble ? "DoorLeaf_Left_3D" : "DoorLeaf_3D";
                ClearStaticFlagsRecursive(door.HingePivot.gameObject);

                var colL = door.HingePivot.GetComponent<BoxCollider>();
                if (colL == null) colL = door.HingePivot.gameObject.AddComponent<BoxCollider>();
                colL.center = new Vector3(leafLB.center.x - leafLB.min.x, leafLB.center.y, 0f);
                colL.size = new Vector3(Mathf.Max(0.10f, leafLB.size.x), Mathf.Max(0.20f, leafLB.size.y), Mathf.Max(0.08f, leafLB.size.z));

                // CRITICAL: Exclude movable door leaf collider from static NavMesh bake so Doctor AI can walk smoothly through unlocked doors!
                var modL = door.HingePivot.GetComponent<NavMeshModifier>();
                if (modL == null) modL = door.HingePivot.gameObject.AddComponent<NavMeshModifier>();
                modL.ignoreFromBuild = true;

                // 5. Attach Right Door Leaf under HingePivotRight at exact scaled right hinge edge (max.x) for Double Doors!
                if (isDouble && door.HingePivotRight != null && leafRightTr != null)
                {
                    door.HingePivotRight.localPosition = new Vector3(leafRB.max.x, 0f, leafRB.center.z);
                    door.HingePivotRight.localRotation = Quaternion.identity;
                    door.HingePivotRight.localScale = Vector3.one;
                    leafRightTr.SetParent(door.HingePivotRight, true);
                    leafRightTr.name = "DoorLeaf_Right_3D";
                    ClearStaticFlagsRecursive(door.HingePivotRight.gameObject);

                    var colR = door.HingePivotRight.GetComponent<BoxCollider>();
                    if (colR == null) colR = door.HingePivotRight.gameObject.AddComponent<BoxCollider>();
                    colR.center = new Vector3(leafRB.center.x - leafRB.max.x, leafRB.center.y, 0f);
                    colR.size = new Vector3(Mathf.Max(0.10f, leafRB.size.x), Mathf.Max(0.20f, leafRB.size.y), Mathf.Max(0.08f, leafRB.size.z));

                    var modR = door.HingePivotRight.GetComponent<NavMeshModifier>();
                    if (modR == null) modR = door.HingePivotRight.gameObject.AddComponent<NavMeshModifier>();
                    modR.ignoreFromBuild = true;
                }

                // 6. Preserve / rebuild NavMeshObstacle on door root so ONLY locked/unpowered doors carve NavMesh dynamically!
                var navObs = door.GetComponent<NavMeshObstacle>();
                if (navObs == null) navObs = door.gameObject.AddComponent<NavMeshObstacle>();
                navObs.shape = NavMeshObstacleShape.Box;
                navObs.center = new Vector3(0f, openH * 0.5f, 0f);
                navObs.size = new Vector3(openW * 0.92f, openH, 0.24f);
                navObs.carving = true;
                navObs.carveOnlyStationary = true;
                navObs.enabled = door.IsLocked || door.RequiresPower;
                door.LockedNavObstacle = navObs;

                UnityEngine.Object.DestroyImmediate(tempRoot);
                EditorUtility.SetDirty(door.gameObject);
                replaced++;
            }

            return replaced;
        }

        private static void DestroyDoorVisualChildren(Transform parent)
        {
            if (parent == null) return;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform ch = parent.GetChild(i);
                string cn = ch.name;
                if (cn.Contains("DoorLeaf") || cn.Contains("DoorFrame") || cn.Contains("_PB"))
                    UnityEngine.Object.DestroyImmediate(ch.gameObject);
            }
        }

        /// <summary>
        /// Wires the complete Package 3 ("Last Supper 1954") multi-stage Dining Room puzzle cleanly in 1 click:
        /// - Stage 1: Hides SideboardDrawerKey inside a rattling breakable Teapot in Prop_Dining_ChinaCabinet.
        /// - Stage 2: Locks Sideboard Center Drawer (keyed) holding unbreakable MotherTeacup; locks Sideboard Lower Center
        ///            Cupboard (mechanism-locked) holding Prop_Dining_BrassWeightPickup.
        /// - Stage 3: Spawns 3 Dining Table ritual seat slots (Father's Wine Glass, Mother's Teacup, Son's Plate) that
        ///            mechanically unlock & crack open the Sideboard Lower Cupboard when restored (3/3).
        /// - Stage 4: Syncs Butler Notebook transcript + enables Radio 1954 9-o'clock broadcast clue (Hour IX + 1/3 face = 09:20).
        /// </summary>
        private static void ConfigureDiningPackage3Puzzle(Transform g2Root, Material brassMat)
        {
            // 0. Sync Butler Notebook transcript on existing scene instance so [T] overlay matches the new 2K handwritten pages!
            GameObject bookObj = GameObject.Find(NotebookInstanceName);
            if (bookObj != null)
            {
                var doc = bookObj.GetComponent<MansionDocument>();
                if (doc != null)
                {
                    doc.BodyText =
                        "\"Bữa tối bắt đầu đúng tiếng chuông báo giờ trong bản tin đêm trên Đài Radio.\n" +
                        "Nhưng chưa đầy một phần ba vòng đồng hồ sau, chẳng còn ai ngồi lại quanh chiếc bàn này nữa...\"\n\n" +
                        "Từ đêm ấy, đồng hồ quả lắc ở góc phòng đã ngừng chạy.\n" +
                        "Quả tạ đồng bị khóa chốt cơ khí trong hộc dưới tủ búp-phê. Muốn bật chốt, hãy bày lại đủ 3 chỗ ngồi còn thiếu trên bàn ăn:\n" +
                        "• Chủ nhà (Bắc-Tây): Ly rượu vang đỏ\n" +
                        "• Phu nhân (Bắc-Đông): Tách trà cổ của Mẹ\n" +
                        "• Cậu chủ (cạnh ghế bị đổ): Đĩa sứ cổ\n\n" +
                        "Chiếc tách của Mẹ được cất trong ngăn kéo giữa tủ búp-phê. Còn chiếc chìa mở ngăn ấy, ta đã vội giấu vào trong một chiếc ấm trà sứ ở tủ chén...\n" +
                        "Đừng nhìn quá lâu vào bức tranh treo trên tường... — Quản gia";
                    EditorUtility.SetDirty(doc);
                }
            }

            // 1. Ensure Vintage Radio broadcasts the 1954 Hour=IX clue while playing!
            GameObject radioObj = GameObject.Find("Prop_Dining_VintageRadio1950s");
            if (radioObj != null)
            {
                var radio = radioObj.GetComponent<MansionVintageRadio>();
                if (radio != null)
                {
                    radio.BroadcastClockHourClue = true;
                    EditorUtility.SetDirty(radio);
                }
            }

            // 2. STAGE 1: Hide SideboardDrawerKey inside 1 rattling breakable Teapot inside Prop_Dining_ChinaCabinet!
            GameObject oldSbKey = GameObject.Find("Prop_Dining_SideboardKeyPickup");
            if (oldSbKey != null) UnityEngine.Object.DestroyImmediate(oldSbKey);

            GameObject chinaCab = GameObject.Find("Prop_Dining_ChinaCabinet");
            MansionBreakableProp secretTeapot = null;
            if (chinaCab != null)
            {
                var teapots = new List<MansionBreakableProp>();
                foreach (var bp in chinaCab.GetComponentsInChildren<MansionBreakableProp>(true))
                {
                    if (bp == null) continue;
                    // Clear any stale hidden reference on cabinet props first
                    if (bp.HiddenSceneObject != null && bp.HiddenSceneObject.name == "Prop_Dining_SideboardKeyPickup")
                        bp.HiddenSceneObject = null;

                    string n = (bp.gameObject.name + " " + bp.PropName).ToLowerInvariant();
                    if (n.Contains("teapot") || n.Contains("ấm"))
                        teapots.Add(bp);
                }
                if (teapots.Count > 0)
                    secretTeapot = teapots[teapots.Count > 1 ? 1 : 0]; // Pick middle/second teapot cleanly!
            }

            // Fallback: search any breakable teapot in scene if China Cabinet hierarchy differed
            if (secretTeapot == null)
            {
                foreach (var bp in Object.FindObjectsByType<MansionBreakableProp>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (bp == null) continue;
                    string n = (bp.gameObject.name + " " + bp.PropName).ToLowerInvariant();
                    if (n.Contains("teapot") || n.Contains("ấm"))
                    {
                        secretTeapot = bp;
                        break;
                    }
                }
            }

            GameObject keyPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(AntiqueKeyPrefabPath);
            if (secretTeapot != null && keyPrefab != null)
            {
                GameObject sbKey = (GameObject)PrefabUtility.InstantiatePrefab(keyPrefab, g2Root);
                sbKey.name = "Prop_Dining_SideboardKeyPickup";
                sbKey.transform.position = secretTeapot.transform.position + Vector3.up * 0.04f;
                sbKey.transform.rotation = Quaternion.Euler(0f, 35f, 90f);
                sbKey.transform.localScale = Vector3.one * 0.78f;

                var pickup = sbKey.GetComponent<MansionPickupItem>();
                if (pickup == null) pickup = sbKey.AddComponent<MansionPickupItem>();
                pickup.ItemId = "SideboardDrawerKey";
                pickup.DisplayName = "Chìa Khóa Ngăn Kéo Búp-phê";
                pickup.PickupToast = "Đã nhặt [Chìa Khóa Ngăn Kéo Búp-phê]! Hãy mở ngăn kéo giữa của Tủ Búp-phê.";
                pickup.AnimateHover = false;

                secretTeapot.HiddenSceneObject = sbKey;
                secretTeapot.RevealOnPickup = false;
                secretTeapot.PlayRattleHintWhenHidden = true;
                secretTeapot.RattleHintToast = "";
                secretTeapot.HiddenRevealToast = "";

                EditorUtility.SetDirty(sbKey);
                EditorUtility.SetDirty(secretTeapot);
            }

            // 3. STAGE 2: Lock Sideboard Center Drawer (holds Mother's Gilded Teacup) & Sideboard Lower Center Doors (holds Clock Brass Weight)!
            var mechLockedDoors = new List<MansionCabinetPart>();
            GameObject sbObj = GameObject.Find("Prop_Dining_AntiqueSideboard");
            if (sbObj != null)
            {
                // Clean any previous MotherTeacup inside drawer
                GameObject oldCup = GameObject.Find("Prop_Dining_MotherTeacup");
                if (oldCup != null) UnityEngine.Object.DestroyImmediate(oldCup);

                Transform centerDrawerPivot = null;
                foreach (var part in sbObj.GetComponentsInChildren<MansionCabinetPart>(true))
                {
                    if (part == null) continue;
                    string pn = part.gameObject.name;

                    if (pn.IndexOf("Drawer_C", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        part.PartLabel = "Ngăn Kéo Giữa Tủ Búp-phê";
                        part.IsLocked = true;
                        part.RequiredKeyId = "SideboardDrawerKey";
                        part.RequiredKeyDisplayName = "Chìa Khóa Ngăn Kéo Búp-phê";
                        part.LockedHintMessage = "";
                        part.InitialOpenFraction = 0f;
                        centerDrawerPivot = part.MovingPivot != null ? part.MovingPivot : part.transform;
                        EditorUtility.SetDirty(part);
                    }
                    else if (pn.IndexOf("Door_L2", System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                             pn.IndexOf("Door_R1", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        part.PartLabel = "Cánh Tủ Giữa Búp-phê";
                        part.IsLocked = true;
                        part.RequiredKeyId = "";
                        part.RequiredKeyDisplayName = "";
                        part.LockedHintMessage = "";
                        part.InitialOpenFraction = 0f;
                        mechLockedDoors.Add(part);
                        EditorUtility.SetDirty(part);
                    }
                    else
                    {
                        part.IsLocked = false;
                        part.RequiredKeyId = "";
                        part.LockedHintMessage = "";
                        EditorUtility.SetDirty(part);
                    }
                }

                // Spawn unbreakable Mother's Gilded Teacup INSIDE the locked Sideboard Center Drawer (moves WITH drawer when pulled open!)
                GameObject teacupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(TeacupPrefabPath);
                if (centerDrawerPivot != null && teacupPrefab != null)
                {
                    GameObject motherCup = (GameObject)PrefabUtility.InstantiatePrefab(teacupPrefab, centerDrawerPivot);
                    motherCup.name = "Prop_Dining_MotherTeacup";
                    motherCup.transform.localPosition = new Vector3(0f, -0.042f, 0.06f);
                    motherCup.transform.localRotation = Quaternion.Euler(0f, 35f, 0f);
                    motherCup.transform.localScale = Vector3.one * 1.12f;

                    var bp = motherCup.GetComponent<MansionBreakableProp>();
                    if (bp == null) bp = motherCup.AddComponent<MansionBreakableProp>();
                    bp.PropName = "Tách Trà Cổ Của Mẹ";
                    bp.PuzzleItemId = "MotherTeacup";
                    bp.CanBreak = false; // Heirloom unbreakable so player can NEVER softlock!
                    bp.HiddenSceneObject = null;
                    EditorUtility.SetDirty(motherCup);
                }

                // Relocate Prop_Dining_BrassWeightPickup INTO the Sideboard's mechanism-locked lower center cupboard!
                GameObject weightObj = GameObject.Find(BrassWeightInstanceName);
                if (weightObj == null)
                {
                    GameObject weightPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(BrassWeightPrefabPath);
                    if (weightPrefab != null)
                    {
                        weightObj = (GameObject)PrefabUtility.InstantiatePrefab(weightPrefab, g2Root);
                        weightObj.name = BrassWeightInstanceName;
                    }
                }
                if (weightObj != null)
                {
                    // Place cleanly on the lower inner cupboard shelf well clear of backCol, directly behind Door_L2 & Door_R1!
                    Vector3 sbWorld = sbObj.transform.TransformPoint(new Vector3(0.0f, 0.145f, 0.36f));
                    weightObj.transform.position = sbWorld;
                    weightObj.transform.rotation = sbObj.transform.rotation * Quaternion.Euler(0f, 76f, 0f);
                    weightObj.SetActive(true);
                    EditorUtility.SetDirty(weightObj);
                }
            }

            // 4. STAGE 3: Spawn 3-Seat "Last Supper 1954" Dining Table Ritual Puzzle!
            GameObject oldPuzzle = GameObject.Find("DiningTablePuzzle_Root");
            if (oldPuzzle != null) UnityEngine.Object.DestroyImmediate(oldPuzzle);

            // Clear the 3 exact props from the Dining Table so those 3 seats are visibly missing & ready to be restored!
            foreach (string clearName in new[] { "Banquet_WineGlass_W2", "Banquet_WineGlass_E2", "Banquet_Plate_W1" })
            {
                GameObject toRemove = GameObject.Find(clearName);
                if (toRemove != null) UnityEngine.Object.DestroyImmediate(toRemove);
            }

            float tableSurfaceY = FloorTopY + RugThickness + TableHeightY + ClothTopLift;
            Vector3 tableCenter = SetCenterXZ;
            GameObject tableGo = GameObject.Find("Prop_Dining_WalnutTable");
            GameObject clothGo = GameObject.Find(ClothInstanceName);
            if (tableGo != null)
            {
                Bounds tb = MeasureBounds(tableGo);
                tableCenter = new Vector3(tb.center.x, 0f, tb.center.z);
                tableSurfaceY = tb.max.y + ClothTopLift;
                if (clothGo != null)
                {
                    Bounds cb = MeasureBounds(clothGo);
                    if (cb.size.sqrMagnitude > 1e-4f)
                        tableSurfaceY = Mathf.Max(tb.max.y, cb.max.y);
                }
            }

            GameObject puzzleRootGo = new GameObject("DiningTablePuzzle_Root");
            puzzleRootGo.transform.SetParent(g2Root, false);
            var puzzleCtrl = puzzleRootGo.AddComponent<MansionDiningTablePuzzle>();
            puzzleCtrl.MechanismLockedParts = mechLockedDoors;
            puzzleCtrl.CrackOpenFraction = 0.52f;

            // Create the 3 physical place-setting ritual slots with subtle brass coaster markers
            puzzleCtrl.Slots.Add(CreateDiningTableSlot(
                puzzleRootGo.transform, puzzleCtrl, brassMat,
                "Slot_Father_Wine", "Chỗ Ngồi Chủ Nhà (Bắc-Tây)", "Ly Rượu Vang Đỏ",
                requiredItemId: "", requiredKeywords: "Rượu|WineGlass",
                worldPos: new Vector3(tableCenter.x - 0.30f, tableSurfaceY + 0.002f, tableCenter.z + 0.72f),
                markerDiameter: 0.11f, snapYaw: 15f));

            puzzleCtrl.Slots.Add(CreateDiningTableSlot(
                puzzleRootGo.transform, puzzleCtrl, brassMat,
                "Slot_Mother_Teacup", "Chỗ Ngồi Phu Nhân (Bắc-Đông)", "Tách Trà Cổ Của Mẹ",
                requiredItemId: "MotherTeacup", requiredKeywords: "",
                worldPos: new Vector3(tableCenter.x + 0.30f, tableSurfaceY + 0.002f, tableCenter.z + 0.72f),
                markerDiameter: 0.13f, snapYaw: -115f));

            puzzleCtrl.Slots.Add(CreateDiningTableSlot(
                puzzleRootGo.transform, puzzleCtrl, brassMat,
                "Slot_Son_Plate", "Chỗ Ngồi Cậu Chủ (cạnh ghế đổ)", "Đĩa Sứ Cổ",
                requiredItemId: "", requiredKeywords: "Đĩa|Plate",
                worldPos: new Vector3(tableCenter.x - 0.42f, tableSurfaceY + 0.002f, tableCenter.z + 0.00f),
                markerDiameter: 0.24f, snapYaw: 90f));

            EditorUtility.SetDirty(puzzleRootGo);
        }

        private static MansionDiningTableSlot CreateDiningTableSlot(
            Transform parent, MansionDiningTablePuzzle controller, Material coasterMat,
            string objName, string seatLabel, string requiredDisplayName,
            string requiredItemId, string requiredKeywords,
            Vector3 worldPos, float markerDiameter, float snapYaw)
        {
            GameObject slotGo = new GameObject(objName);
            slotGo.transform.SetParent(parent, false);
            slotGo.transform.position = worldPos;
            slotGo.transform.rotation = Quaternion.identity;

            var col = slotGo.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 0.055f, 0f);
            col.size = new Vector3(Mathf.Max(0.28f, markerDiameter + 0.10f), 0.12f, Mathf.Max(0.28f, markerDiameter + 0.10f));

            // Subtle antique brass coaster disc marking the missing spot cleanly on the tablecloth
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "CoasterMarker";
            var mCol = marker.GetComponent<Collider>();
            if (mCol != null) UnityEngine.Object.DestroyImmediate(mCol);
            marker.transform.SetParent(slotGo.transform, false);
            marker.transform.localPosition = new Vector3(0f, 0.0015f, 0f);
            marker.transform.localScale = new Vector3(markerDiameter, 0.0015f, markerDiameter);
            var mr = marker.GetComponent<MeshRenderer>();
            if (mr != null && coasterMat != null)
            {
                mr.sharedMaterial = coasterMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = true;
            }

            var slot = slotGo.AddComponent<MansionDiningTableSlot>();
            slot.SeatLabel = seatLabel;
            slot.RequiredDisplayName = requiredDisplayName;
            slot.RequiredPuzzleItemId = requiredItemId;
            slot.RequiredKeywords = requiredKeywords;
            slot.SnapSurfaceOffsetY = 0.003f;
            slot.SnapYawDeg = snapYaw;
            slot.PuzzleController = controller;
            slot.EmptyMarkerVisual = marker;

            return slot;
        }

        private static bool MeasureSubmeshBoundsZ(
            GameObject root, string matKey1, string matKey2,
            out float minZ, out float maxZ, out float avgZ)
        {
            minZ = float.MaxValue;
            maxZ = float.MinValue;
            double sumZ = 0.0;
            int count = 0;
            Transform rootTr = root.transform;

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                if (m == null || mr == null) continue;
                var verts = m.vertices;
                var mats = mr.sharedMaterials;
                Transform t = mf.transform;
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    string mn = (sm < mats.Length && mats[sm] != null) ? mats[sm].name.ToLowerInvariant() : "";
                    if (!mn.Contains(matKey1) && !mn.Contains(matKey2)) continue;
                    int[] tris = m.GetTriangles(sm);
                    for (int i = 0; i < tris.Length; i++)
                    {
                        float z = rootTr.InverseTransformPoint(t.TransformPoint(verts[tris[i]])).z;
                        if (z < minZ) minZ = z;
                        if (z > maxZ) maxZ = z;
                        sumZ += z;
                        count++;
                    }
                }
            }

            if (count <= 0)
            {
                minZ = maxZ = avgZ = 0f;
                return false;
            }
            avgZ = (float)(sumZ / count);
            return true;
        }

        private static Bounds MeasureTransformListBounds(List<Transform> list)
        {
            bool init = false;
            Bounds res = new Bounds();
            for (int i = 0; i < list.Count; i++)
            {
                Bounds b = MeasureSubtreeBounds(list[i]);
                if (b.size.sqrMagnitude < 1e-6f) continue;
                if (!init) { res = b; init = true; }
                else res.Encapsulate(b);
            }
            return res;
        }

        /// <summary>
        /// Scans upward-facing horizontal wooden triangles inside the lower center cupboard of Prop_Dining_ChinaCabinet
        /// (localX in [-0.46..+0.46], localZ in [0.40..0.74], localY in [0.06..0.72]) to find the exact shelf/floor height!
        /// </summary>
        private static float DetectChinaCabinetLowerShelfY(GameObject cabinetObj)
        {
            if (cabinetObj == null) return 0.16f;
            Transform cabTr = cabinetObj.transform;
            Transform bodyTr = cabTr.Find("ModelOffset") ?? cabTr;

            const int numBins = 40;
            float[] binArea = new float[numBins];
            double[] binWeightedY = new double[numBins];

            foreach (var mf in bodyTr.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                var verts = m.vertices;
                Transform t = mf.transform;
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    int[] tris = m.GetTriangles(sm);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        Vector3 a = cabTr.InverseTransformPoint(t.TransformPoint(verts[tris[i]]));
                        Vector3 b = cabTr.InverseTransformPoint(t.TransformPoint(verts[tris[i + 1]]));
                        Vector3 c = cabTr.InverseTransformPoint(t.TransformPoint(verts[tris[i + 2]]));

                        Vector3 cross = Vector3.Cross(b - a, c - a);
                        float mag = cross.magnitude;
                        if (mag < 1e-7f) continue;
                        if ((cross / mag).y < 0.90f) continue; // flat upward-facing wooden surface

                        Vector3 center = (a + b + c) / 3f;
                        if (center.x < -0.46f || center.x > 0.46f) continue;
                        if (center.z < 0.38f || center.z > 0.76f) continue;
                        if (center.y < 0.05f || center.y > 0.74f) continue;

                        float area = mag * 0.5f;
                        int bin = Mathf.Clamp(Mathf.FloorToInt(((center.y - 0.05f) / 0.69f) * numBins), 0, numBins - 1);
                        binArea[bin] += area;
                        binWeightedY[bin] += center.y * area;
                    }
                }
            }

            // Pick the strongest flat wooden floor/shelf bin inside the lower cupboard (preferring middle shelf if substantial, else cupboard floor)
            int bestBin = -1;
            float bestArea = 0.01f;
            for (int b = 0; b < numBins; b++)
            {
                if (binArea[b] > bestArea)
                {
                    bestArea = binArea[b];
                    bestBin = b;
                }
            }

            if (bestBin >= 0 && binArea[bestBin] > 1e-5f)
                return (float)(binWeightedY[bestBin] / binArea[bestBin]);

            return 0.16f;
        }

        private static GameObject BuildBrassWeightPickupPrefab(Material weightsMat)
        {
            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ClockFbxPath);
            if (fbx == null) return null;

            // Measure the exact scale factor used on the 2.85m Grandfather Clock so the pickup weight matches 1:1!
            GameObject tempClock = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            PrefabUtility.UnpackPrefabInstance(tempClock, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            Bounds clockRaw = MeasureBounds(tempClock);
            float maxRawDim = Mathf.Max(clockRaw.size.x, Mathf.Max(clockRaw.size.y, clockRaw.size.z));
            float clockScale = ClockTargetHeight / Mathf.Max(0.01f, maxRawDim);

            // Find the Brass_Weight mesh node
            MeshFilter weightMf = null;
            foreach (var mf in tempClock.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.gameObject.name.IndexOf("Brass_Weight", System.StringComparison.OrdinalIgnoreCase) >= 0 && mf.sharedMesh != null)
                {
                    weightMf = mf;
                    break;
                }
            }

            if (weightMf == null)
            {
                UnityEngine.Object.DestroyImmediate(tempClock);
                return null;
            }

            GameObject root = new GameObject("PF_Dining_BrassWeightPickup");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject meshGo = new GameObject("BrassWeightMesh");
            meshGo.transform.SetParent(holder, false);
            var dstMf = meshGo.AddComponent<MeshFilter>();
            dstMf.sharedMesh = weightMf.sharedMesh;
            var dstMr = meshGo.AddComponent<MeshRenderer>();
            if (weightsMat != null) dstMr.sharedMaterial = weightsMat;
            else
            {
                var srcMr = weightMf.GetComponent<MeshRenderer>();
                if (srcMr != null) dstMr.sharedMaterials = srcMr.sharedMaterials;
            }
            dstMr.shadowCastingMode = ShadowCastingMode.On;
            dstMr.receiveShadows = true;

            // Match the weight's lossy orientation/scale from the FBX, then scale to match the 2.85m clock!
            meshGo.transform.localScale = weightMf.transform.lossyScale * clockScale;
            UnityEngine.Object.DestroyImmediate(tempClock);

            // Lay the cylindrical brass weight naturally ON ITS SIDE (longest axis horizontal along Z!)
            Bounds b0 = MeasureBounds(root);
            if (b0.size.y >= b0.size.x && b0.size.y >= b0.size.z)
                holder.localRotation = Quaternion.Euler(90f, 0f, 0f);
            else if (b0.size.x >= b0.size.y && b0.size.x >= b0.size.z)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Ensure reasonable physical size (~24cm long brass cylinder) in case FBX node scale differed
            Bounds b1 = MeasureBounds(root);
            float longest = Mathf.Max(b1.size.x, Mathf.Max(b1.size.y, b1.size.z));
            if (longest < 0.14f || longest > 0.36f)
            {
                float fix = 0.24f / Mathf.Max(0.001f, longest);
                holder.localScale = Vector3.one * fix;
            }

            Bounds finalB = MeasureBounds(root);
            holder.localPosition = new Vector3(-finalB.center.x, -finalB.min.y, -finalB.center.z);
            finalB = MeasureBounds(root);

            var col = root.AddComponent<BoxCollider>();
            col.center = finalB.center;
            col.size = new Vector3(
                Mathf.Max(0.09f, finalB.size.x * 1.25f),
                Mathf.Max(0.09f, finalB.size.y * 1.25f),
                Mathf.Max(0.14f, finalB.size.z * 1.15f));

            // Use MansionBreakableProp (CanBreak = false, metallic sound!) so player PHYSICALLY HOLDS the brass weight
            // visibly in their right hand (with white hover outline, bobbing/sway, place/drop/throw, AND hangs straight onto the clock hook with [E]!)
            var rb = root.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = true;
            rb.mass = 1.45f;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var holdProp = root.AddComponent<MansionBreakableProp>();
            holdProp.PropName = "Quả Tạ Đồng Cổ";
            holdProp.PuzzleItemId = "ClockBrassWeight";
            holdProp.CanBreak = false;
            holdProp.UseMetallicSound = true;
            holdProp.BreakNoiseRadius = 15.0f;
            holdProp.HoldLocalOffset = new Vector3(0.24f, -0.18f, 0.54f);
            holdProp.HoldLocalEuler = new Vector3(-106f, -12f, 8f); // Held upright with the hanging ring loop cleanly at the TOP!
            holdProp.MaxPlaceDistance = 1.95f;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BrassWeightPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildAntiquePaintingPrefab()
        {
            var mi = AssetImporter.GetAtPath(PaintingFbxPath) as ModelImporter;
            if (mi == null) return null;

            EnsureFolder(PaintingTexDir);
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importAnimation = false;
            mi.addCollider = false;
            mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted;

            try { mi.ExtractTextures(PaintingTexDir); } catch { }
            mi.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceUpdate);

            // Configure extracted textures (2K cap, aniso 8)
            string fullDir = Path.GetFullPath(PaintingTexDir);
            if (Directory.Exists(fullDir))
            {
                foreach (var f in Directory.GetFiles(fullDir))
                {
                    if (f.EndsWith(".meta")) continue;
                    string ap = PaintingTexDir + "/" + Path.GetFileName(f);
                    var ti = AssetImporter.GetAtPath(ap) as TextureImporter;
                    if (ti == null) continue;
                    bool dirty = false;
                    if (ti.maxTextureSize > 2048) { ti.maxTextureSize = 2048; dirty = true; }
                    if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
                    if (dirty) ti.SaveAndReimport();
                }
            }

            // Identify which of the 2 extracted textures belongs to the ornate gold frame vs the oil painting canvas
            Texture2D texA = LoadFirstTextureMatching(PaintingTexDir, "e051b24e9dd63a21");
            Texture2D texB = LoadFirstTextureMatching(PaintingTexDir, "d00a9085c6ff8013");

            // Check embedded FBX material assignment order (M_FrameGold -> first texture, M_OilPainting -> second texture)
            Material frameMat  = CreateOrUpdateTrolleyMaterial(PaintingFrameMatPath,  texA, null, new Color(0.95f, 0.88f, 0.72f, 1f), metallic: 0.72f, smoothness: 0.56f, bumpScale: 1.0f);
            Material canvasMat = CreateOrUpdateTrolleyMaterial(PaintingCanvasMatPath, texB, null, new Color(0.92f, 0.90f, 0.86f, 1f), metallic: 0.0f,  smoothness: 0.24f, bumpScale: 1.0f);

            mi = AssetImporter.GetAtPath(PaintingFbxPath) as ModelImporter;
            if (mi != null)
            {
                if (frameMat != null)  mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_FrameGold"),   frameMat);
                if (canvasMat != null) mi.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), "M_OilPainting"), canvasMat);
                mi.SaveAndReimport();
            }

            GameObject fbx = AssetDatabase.LoadAssetAtPath<GameObject>(PaintingFbxPath);
            if (fbx == null) return null;

            GameObject root = new GameObject("PF_Dining_AntiquePainting");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Auto-orient flat painting upright with thinnest axis (frame depth) along Z and widest horizontal axis along X!
            Bounds raw = MeasureBounds(root);
            if (raw.size.y <= raw.size.x && raw.size.y <= raw.size.z)
            {
                // Lying flat -> stand upright around X
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            }
            else if (raw.size.x <= raw.size.y && raw.size.x <= raw.size.z)
            {
                // Thin along X -> rotate 90 around Y so thin depth runs along Z!
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f);
            }

            // Ensure canvas normals face +Z (front of painting points +Z into the room!)
            Bounds oriented = MeasureBounds(root);
            float avgCanvasNormalZ = MeasureSubmeshAverageNormalZ(root, "oilpainting", "canvas");
            if (avgCanvasNormalZ < -0.1f)
                holder.localRotation = Quaternion.Euler(0f, 180f, 0f) * holder.localRotation;

            // Uniform scale to grand 1.48m gallery painting width, BACK-center pivot (min.z = 0 flush against wall!)
            oriented = MeasureBounds(root);
            float targetWidth = 1.48f;
            float scale = targetWidth / Mathf.Max(0.01f, oriented.size.x);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.center.y, -scaled.min.z);

            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (mn.Contains("frame") && frameMat != null) { mats[i] = frameMat; changed = true; }
                    else if ((mn.Contains("oil") || mn.Contains("painting") || mn.Contains("canvas")) && canvasMat != null) { mats[i] = canvasMat; changed = true; }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            Bounds finalB = MeasureBounds(root);
            var col = root.AddComponent<BoxCollider>();
            col.center = finalB.center;
            col.size = new Vector3(finalB.size.x, finalB.size.y, Mathf.Max(0.08f, finalB.size.z));

            // Pure visual close-up inspection ONLY — NO text spoiler! Let the player observe the Grandfather Clock
            // painted inside the artwork and deduce the time themselves!
            var doc = root.AddComponent<MansionDocument>();
            doc.DocumentTitle = "Tranh Sơn Dầu Phòng Ăn";
            doc.InteractVerb = "Quan sát";
            doc.VisualZoomOnly = true;
            doc.VisualInspectDistance = 1.12f;
            doc.BodyText = "";

            MarkStaticVisual(root);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PaintingPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static float MeasureSubmeshAverageNormalZ(GameObject root, string matKey1, string matKey2)
        {
            double nzSum = 0.0;
            int count = 0;
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                if (m == null || mr == null) continue;
                var verts = m.vertices;
                var mats = mr.sharedMaterials;
                Transform t = mf.transform;
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    string mn = (sm < mats.Length && mats[sm] != null) ? mats[sm].name.ToLowerInvariant() : "";
                    if (!mn.Contains(matKey1) && !mn.Contains(matKey2)) continue;
                    int[] tris = m.GetTriangles(sm);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        Vector3 a = t.TransformPoint(verts[tris[i]]);
                        Vector3 b = t.TransformPoint(verts[tris[i + 1]]);
                        Vector3 c = t.TransformPoint(verts[tris[i + 2]]);
                        Vector3 n = Vector3.Cross(b - a, c - a);
                        if (n.sqrMagnitude > 1e-10f)
                        {
                            nzSum += n.normalized.z;
                            count++;
                        }
                    }
                }
            }
            return count > 0 ? (float)(nzSum / count) : 1f;
        }

        private static bool MeasureSubmeshBoundsY(
            GameObject root, string matKey1, string matKey2,
            out float minY, out float maxY, out float avgY)
        {
            minY = float.MaxValue;
            maxY = float.MinValue;
            double sumY = 0.0;
            int count = 0;

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                var mr = mf.GetComponent<MeshRenderer>();
                if (m == null || mr == null) continue;
                var verts = m.vertices;
                var mats = mr.sharedMaterials;
                Transform t = mf.transform;
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    string mn = (sm < mats.Length && mats[sm] != null) ? mats[sm].name.ToLowerInvariant() : "";
                    if (!mn.Contains(matKey1) && !mn.Contains(matKey2)) continue;
                    int[] tris = m.GetTriangles(sm);
                    for (int i = 0; i < tris.Length; i++)
                    {
                        float y = t.TransformPoint(verts[tris[i]]).y;
                        if (y < minY) minY = y;
                        if (y > maxY) maxY = y;
                        sumY += y;
                        count++;
                    }
                }
            }

            if (count <= 0)
            {
                minY = maxY = avgY = 0f;
                return false;
            }
            avgY = (float)(sumY / count);
            return true;
        }

        /// <summary>
        /// Scans upward-facing horizontal triangles within [minFracY..maxFracY] of root's height and returns the
        /// exact Y of the largest-area flat surface (e.g., sideboard countertop beneath a raised backsplash lip!).
        /// </summary>
        private static float DetectLargestFlatTopSurfaceY(GameObject root, float minFracY, float maxFracY, float fallbackY)
        {
            Bounds b = MeasureBounds(root);
            float yLow  = b.min.y + b.size.y * minFracY;
            float yHigh = b.min.y + b.size.y * maxFracY + 0.005f;
            float span  = Mathf.Max(0.01f, yHigh - yLow);

            const int numBins = 120;
            float[] binArea = new float[numBins];
            double[] binWeightedY = new double[numBins];
            Transform rootTr = root.transform;

            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                var verts = m.vertices;
                Transform t = mf.transform;
                for (int sm = 0; sm < m.subMeshCount; sm++)
                {
                    int[] tris = m.GetTriangles(sm);
                    for (int i = 0; i + 2 < tris.Length; i += 3)
                    {
                        Vector3 va = rootTr.InverseTransformPoint(t.TransformPoint(verts[tris[i]]));
                        Vector3 vb = rootTr.InverseTransformPoint(t.TransformPoint(verts[tris[i + 1]]));
                        Vector3 vc = rootTr.InverseTransformPoint(t.TransformPoint(verts[tris[i + 2]]));

                        Vector3 cross = Vector3.Cross(vb - va, vc - va);
                        float mag = cross.magnitude;
                        if (mag < 1e-7f) continue;
                        if ((cross / mag).y < 0.90f) continue;

                        float cy = (va.y + vb.y + vc.y) / 3f;
                        if (cy < yLow || cy > yHigh) continue;

                        float area = mag * 0.5f;
                        int bin = Mathf.Clamp(Mathf.FloorToInt(((cy - yLow) / span) * numBins), 0, numBins - 1);
                        binArea[bin] += area;
                        binWeightedY[bin] += cy * area;
                    }
                }
            }

            // Merge adjacent +/-1 bins when scoring so slightly faceted/sloped countertops accumulate smoothly
            int bestBin = -1;
            float bestScore = 0.005f;
            for (int i = 0; i < numBins; i++)
            {
                float score = binArea[i]
                    + (i > 0 ? binArea[i - 1] * 0.6f : 0f)
                    + (i + 1 < numBins ? binArea[i + 1] * 0.6f : 0f);
                if (score > bestScore)
                {
                    bestScore = score;
                    bestBin = i;
                }
            }

            if (bestBin >= 0 && binArea[bestBin] > 1e-6f)
                return (float)(binWeightedY[bestBin] / binArea[bestBin]);

            return fallbackY;
        }

        private static GameObject BuildButlerNotebookPrefab()
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(NotebookGlbPath);
            if (glb == null) return null;

            GameObject root = new GameObject("PF_Dining_ButlerNotebook");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            PrefabUtility.UnpackPrefabInstance(model, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Keep ONLY SmallNotebook_Open visible (hide SmallNotebook_Closed!) so the Butler's Diary lies invitingly open on the table!
            Transform closedNode = FindChildByExactOrContains(model.transform, "SmallNotebook_Closed");
            if (closedNode != null)
                UnityEngine.Object.DestroyImmediate(closedNode.gameObject);

            // Ensure the open notebook lies flat (thinnest axis = Y) with the two open pages spread wide along X!
            Bounds raw = MeasureBounds(root);
            if (raw.size.z <= raw.size.x && raw.size.z <= raw.size.y)
                holder.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            else if (raw.size.x <= raw.size.y && raw.size.x <= raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f);

            Bounds flatCheck = MeasureBounds(root);
            if (flatCheck.size.z > flatCheck.size.x * 1.05f)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f) * holder.localRotation;

            // Uniform scale to authentic 0.28m open vintage diary width, bottom-center pivot (Y = 0)
            Bounds flat = MeasureBounds(root);
            float maxHoriz = Mathf.Max(flat.size.x, flat.size.z);
            float scale = 0.28f / Mathf.Max(0.01f, maxHoriz);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            // Configure & bind our crisp 2K handwritten 1954 Vietnamese journal texture onto M_Notebook_Pages!
            Material writtenPagesMat = GetOrCreateButlerNotebookPagesMaterial();
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (writtenPagesMat != null)
                {
                    var mats = mr.sharedMaterials;
                    bool changed = false;
                    for (int i = 0; i < mats.Length; i++)
                    {
                        string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                        if (mn.Contains("notebook_pages") || mn == "m_notebook_pages")
                        {
                            mats[i] = writtenPagesMat;
                            changed = true;
                        }
                    }
                    if (changed) mr.sharedMaterials = mats;
                }
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            Bounds finalB = MeasureBounds(root);
            var col = root.AddComponent<BoxCollider>();
            col.center = finalB.center;
            col.size = new Vector3(
                Mathf.Max(0.24f, finalB.size.x * 1.1f),
                Mathf.Max(0.06f, finalB.size.y * 1.4f),
                Mathf.Max(0.20f, finalB.size.z * 1.1f));

            // Physical Hold-in-Hand Reading: lifts the open 3D handwritten notebook RIGHT-SIDE-UP directly in front of the camera
            // so the player reads the 1954 fountain-pen ink straight off the 3D pages (with optional [Tab] plain-text transcript)!
            var doc = root.AddComponent<MansionDocument>();
            doc.DocumentTitle = "Nhật Ký Quản Gia — 14/11/1954";
            doc.InteractVerb = "Cầm đọc";
            doc.HoldInHandWhileReading = true;
            doc.HoldLocalOffset = new Vector3(0.0f, -0.015f, 0.30f);
            doc.HoldLocalEuler = new Vector3(64f, 180f, 0f);
            doc.BodyText =
                "\"Bữa tối bắt đầu đúng tiếng chuông báo giờ trong bản tin đêm trên Đài Radio.\n" +
                "Nhưng chưa đầy một phần ba vòng đồng hồ sau, chẳng còn ai ngồi lại quanh chiếc bàn này nữa...\"\n\n" +
                "Từ đêm ấy, đồng hồ quả lắc ở góc phòng đã ngừng chạy.\n" +
                "Quả tạ đồng bị khóa chốt cơ khí trong hộc dưới tủ búp-phê. Muốn bật chốt, hãy bày lại đủ 3 chỗ ngồi còn thiếu trên bàn ăn:\n" +
                "• Chủ nhà (Bắc-Tây): Ly rượu vang đỏ\n" +
                "• Phu nhân (Bắc-Đông): Tách trà cổ của Mẹ\n" +
                "• Cậu chủ (cạnh ghế bị đổ): Đĩa sứ cổ\n\n" +
                "Chiếc tách của Mẹ được cất trong ngăn kéo giữa tủ búp-phê. Còn chiếc chìa mở ngăn ấy, ta đã vội giấu vào trong một chiếc ấm trà sứ ở tủ chén...\n" +
                "Đừng nhìn quá lâu vào bức tranh treo trên tường... — Quản gia";

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, NotebookPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Material GetOrCreateButlerNotebookPagesMaterial()
        {
            if (File.Exists(Path.GetFullPath(NotebookPagesTexPath)))
            {
                AssetDatabase.ImportAsset(NotebookPagesTexPath, ImportAssetOptions.ForceUpdate);
                var ti = AssetImporter.GetAtPath(NotebookPagesTexPath) as TextureImporter;
                if (ti != null)
                {
                    bool dirty = false;
                    if (!ti.sRGBTexture) { ti.sRGBTexture = true; dirty = true; }
                    if (ti.maxTextureSize < 2048) { ti.maxTextureSize = 2048; dirty = true; }
                    if (ti.anisoLevel < 8) { ti.anisoLevel = 8; dirty = true; }
                    if (ti.textureCompression != TextureImporterCompression.CompressedHQ)
                    {
                        ti.textureCompression = TextureImporterCompression.CompressedHQ;
                        dirty = true;
                    }
                    if (dirty) ti.SaveAndReimport();
                }
            }

            Texture2D pagesTex = AssetDatabase.LoadAssetAtPath<Texture2D>(NotebookPagesTexPath);
            if (pagesTex == null) return null;

            return CreateOrUpdateTrolleyMaterial(
                NotebookPagesMatPath,
                pagesTex,
                null,
                Color.white,
                metallic: 0.0f,
                smoothness: 0.08f, // matte aged paper — zero plastic glare under flashlight!
                bumpScale: 1.0f);
        }

        private static GameObject BuildAntiqueKeyPrefab()
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(AntiqueKeyGlbPath);
            if (glb == null) return null;

            GameObject root = new GameObject("PF_Dining_AntiqueKey");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            StripColliders(model);

            // Orient key VERTICALLY (longest axis along +Y, thinnest thickness along Z, bow/teeth facing straight out +Z!)
            // so it hangs cleanly inside the tall, narrow, shallow Secret_Door niche without clipping any wall!
            Bounds raw = MeasureBounds(root);
            // Step 1: put longest axis along Y
            if (raw.size.x >= raw.size.y && raw.size.x >= raw.size.z)
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f);
            else if (raw.size.z >= raw.size.y && raw.size.z >= raw.size.x)
                holder.localRotation = Quaternion.Euler(90f, 0f, 0f);

            // Step 2: put thinnest horizontal axis (key flat thickness) along Z so wide bow faces +Z outward!
            Bounds tall = MeasureBounds(root);
            if (tall.size.x < tall.size.z)
                holder.localRotation = Quaternion.Euler(0f, 90f, 0f) * holder.localRotation;

            // Uniform scale to realistic 0.18m antique brass skeleton key height, dead-centered pivot (0,0,0)
            Bounds oriented = MeasureBounds(root);
            float scale = 0.18f / Mathf.Max(0.005f, oriented.size.y);
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.center.y, -scaled.center.z);

            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            Bounds finalB = MeasureBounds(root);
            var col = root.AddComponent<BoxCollider>();
            col.center = finalB.center;
            col.size = new Vector3(
                Mathf.Max(0.09f, finalB.size.x * 1.4f),
                Mathf.Max(0.19f, finalB.size.y * 1.15f),
                Mathf.Max(0.08f, finalB.size.z * 2.2f));

            var pickup = root.AddComponent<MansionPickupItem>();
            pickup.ItemId = "MotherKey";
            pickup.DisplayName = "Chìa khóa Phòng Mẹ";
            pickup.PickupToast = "Đã lấy được Chìa khóa Phòng Mẹ từ ngăn bí mật đồng hồ! Mau ẩn nấp trước khi Giáo sư tới!";
            pickup.AnimateHover = false;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, AntiqueKeyPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Transform FindChildByExactOrContains(Transform root, string name)
        {
            Transform partial = null;
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.Equals(name, System.StringComparison.OrdinalIgnoreCase))
                    return t;
                if (partial == null && t.name.IndexOf(name, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    partial = t;
            }
            return partial;
        }

        private static Bounds MeasureSubtreeBounds(Transform subtree)
        {
            bool init = false;
            Bounds b = new Bounds();
            foreach (var mf in subtree.GetComponentsInChildren<MeshFilter>(true))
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

        private static void ClearStaticFlagsRecursive(GameObject go)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, 0);
        }

        private static string ComputeFileMd5(string fullPath)
        {
            try
            {
                using (var md5 = System.Security.Cryptography.MD5.Create())
                using (var stream = File.OpenRead(fullPath))
                {
                    byte[] hash = md5.ComputeHash(stream);
                    return System.BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant();
                }
            }
            catch { return null; }
        }

        /// <summary>
        /// Audits all Material assets in Assets/Art/Mansion/.
        /// Any materials with 100% identical shader, textures, tiling, colors, PBR params & keywords
        /// are safely merged into a single canonical material across the active scene, all Mansion prefabs,
        /// and all FBX ModelImporter remaps — then the redundant duplicate .mat asset is deleted!
        /// </summary>
        private static List<string> DeduplicateMansionMaterials()
        {
            var mergedLog = new List<string>();
            string[] guids = AssetDatabase.FindAssets("t:Material", new[] { "Assets/Art/Mansion" });
            var groups = new Dictionary<string, List<(string path, Material mat)>>();

            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (string.IsNullOrEmpty(path) || !path.EndsWith(".mat", System.StringComparison.OrdinalIgnoreCase)) continue;
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;

                string sig = BuildMaterialSignature(mat);
                if (!groups.TryGetValue(sig, out var list))
                {
                    list = new List<(string, Material)>();
                    groups[sig] = list;
                }
                list.Add((path, mat));
            }

            // Build duplicate -> canonical replacement table
            var replaceMap = new Dictionary<Material, Material>();
            var duplicatePathsToDelete = new List<(string dupPath, string canonName)>();

            foreach (var kv in groups)
            {
                var list = kv.Value;
                if (list.Count <= 1) continue;

                // Canonical = shortest filename (e.g., M_Mansion_Wall.mat over M_Mansion_WallUpper.mat), then alphabetical
                list.Sort((a, b) =>
                {
                    int lenCmp = Path.GetFileName(a.path).Length.CompareTo(Path.GetFileName(b.path).Length);
                    return lenCmp != 0 ? lenCmp : string.CompareOrdinal(a.path, b.path);
                });

                Material canonical = list[0].mat;
                string canonFileName = Path.GetFileName(list[0].path);

                for (int i = 1; i < list.Count; i++)
                {
                    replaceMap[list[i].mat] = canonical;
                    duplicatePathsToDelete.Add((list[i].path, canonFileName));
                }
            }

            if (replaceMap.Count == 0)
                return mergedLog;

            // 1. Rewire all Renderers in active scene (including inactive objects!)
            var sceneRenderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var r in sceneRenderers)
            {
                if (r == null) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] != null && replaceMap.TryGetValue(mats[i], out Material canon))
                    {
                        mats[i] = canon;
                        changed = true;
                    }
                }
                if (changed)
                {
                    r.sharedMaterials = mats;
                    EditorUtility.SetDirty(r);
                }
            }

            // 2. Rewire all Prefabs under Assets/Prefabs/Mansion
            if (AssetDatabase.IsValidFolder(PrefabDir))
            {
                foreach (string pGuid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabDir }))
                {
                    string pPath = AssetDatabase.GUIDToAssetPath(pGuid);
                    GameObject pRoot = PrefabUtility.LoadPrefabContents(pPath);
                    if (pRoot == null) continue;
                    bool prefabDirty = false;
                    foreach (var r in pRoot.GetComponentsInChildren<Renderer>(true))
                    {
                        var mats = r.sharedMaterials;
                        bool changed = false;
                        for (int i = 0; i < mats.Length; i++)
                        {
                            if (mats[i] != null && replaceMap.TryGetValue(mats[i], out Material canon))
                            {
                                mats[i] = canon;
                                changed = true;
                            }
                        }
                        if (changed) { r.sharedMaterials = mats; prefabDirty = true; }
                    }
                    if (prefabDirty)
                        PrefabUtility.SaveAsPrefabAsset(pRoot, pPath);
                    PrefabUtility.UnloadPrefabContents(pRoot);
                }
            }

            // 3. Rewire any ModelImporter external material remaps under Assets/Art/Mansion
            foreach (string mGuid in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Art/Mansion" }))
            {
                string mPath = AssetDatabase.GUIDToAssetPath(mGuid);
                var importer = AssetImporter.GetAtPath(mPath) as ModelImporter;
                if (importer == null) continue;
                var extMap = importer.GetExternalObjectMap();
                bool impDirty = false;
                foreach (var kv in extMap)
                {
                    if (kv.Value is Material mappedMat && replaceMap.TryGetValue(mappedMat, out Material canon))
                    {
                        importer.AddRemap(kv.Key, canon);
                        impDirty = true;
                    }
                }
                if (impDirty) importer.SaveAndReimport();
            }

            // 4. Safely delete all now-unreferenced duplicate .mat assets!
            foreach (var item in duplicatePathsToDelete)
            {
                string dupName = Path.GetFileName(item.dupPath);
                if (AssetDatabase.DeleteAsset(item.dupPath))
                    mergedLog.Add($"{dupName} -> {item.canonName}");
            }

            return mergedLog;
        }

        private static string BuildMaterialSignature(Material m)
        {
            if (m == null || m.shader == null) return "null";

            var sb = new System.Text.StringBuilder(512);
            sb.Append(m.shader.name);
            sb.Append("|q=").Append(m.renderQueue);

            // Include sorted active shader keywords so e.g. _EMISSION / _ALPHATEST_ON / _ENVIRONMENTREFLECTIONS_OFF are distinguished
            string[] kw = m.shaderKeywords;
            if (kw != null && kw.Length > 0)
            {
                System.Array.Sort(kw, System.StringComparer.Ordinal);
                sb.Append("|kw=").Append(string.Join(",", kw));
            }

            // Inspect EVERY property declared on the shader (works for URP Lit, Unlit, AND all custom shaders like Mansion/CrystalGlass!)
            int propCount = ShaderUtil.GetPropertyCount(m.shader);
            for (int i = 0; i < propCount; i++)
            {
                string propName = ShaderUtil.GetPropertyName(m.shader, i);
                if (!m.HasProperty(propName)) continue;
                var propType = ShaderUtil.GetPropertyType(m.shader, i);
                sb.Append('|').Append(propName).Append('=');

                switch (propType)
                {
                    case ShaderUtil.ShaderPropertyType.Color:
                    {
                        Color c = m.GetColor(propName);
                        sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                            "{0:F3},{1:F3},{2:F3},{3:F3}", c.r, c.g, c.b, c.a);
                        break;
                    }
                    case ShaderUtil.ShaderPropertyType.Vector:
                    {
                        Vector4 v = m.GetVector(propName);
                        sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                            "{0:F3},{1:F3},{2:F3},{3:F3}", v.x, v.y, v.z, v.w);
                        break;
                    }
                    case ShaderUtil.ShaderPropertyType.Float:
                    case ShaderUtil.ShaderPropertyType.Range:
                    {
                        sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                            "{0:F3}", m.GetFloat(propName));
                        break;
                    }
                    case ShaderUtil.ShaderPropertyType.Int:
                    {
                        sb.Append(m.GetInteger(propName));
                        break;
                    }
                    case ShaderUtil.ShaderPropertyType.TexEnv:
                    {
                        Texture tex = m.GetTexture(propName);
                        string texPath = tex != null ? AssetDatabase.GetAssetPath(tex) : "";
                        Vector2 sc = m.GetTextureScale(propName);
                        Vector2 of = m.GetTextureOffset(propName);
                        sb.AppendFormat(System.Globalization.CultureInfo.InvariantCulture,
                            "{0}({1:F3},{2:F3};{3:F3},{4:F3})", texPath, sc.x, sc.y, of.x, of.y);
                        break;
                    }
                }
            }

            return sb.ToString();
        }

        private static GameObject BuildWineBottlePrefab(Material bottleGlassMat, Material redWineMat)
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(WineBottleGlbPath);
            if (glb == null)
            {
                Debug.LogWarning("[MansionDiningSetPlacer] WineBottle.glb not found at " + WineBottleGlbPath);
                return null;
            }

            GameObject root = new GameObject("PF_Dining_WineBottle");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            // IMPORTANT: Do NOT overwrite model.transform.localScale — WineBottle.glb encodes bottle proportions in its root scale!
            StripColliders(model);

            // Uniform scale ONLY on parent holder to authentic 0.31m Bordeaux wine bottle height
            Bounds rawB = MeasureBounds(root);
            float scale = 0.31f / Mathf.Max(0.01f, rawB.size.y);
            holder.localScale = Vector3.one * scale;

            Bounds scaledB = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaledB.center.x, -scaledB.min.y, -scaledB.center.z);

            // Replace ONLY the "Glass" material slot with realistic dark emerald-olive Fresnel wine bottle glass,
            // preserving the vintage paper "labe" texture and deep red "Cap" capsule!
            foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                var mats = mr.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    string mName = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                    if (i == 0 || mName.Contains("glass"))
                    {
                        mats[i] = bottleGlassMat;
                        changed = true;
                    }
                }
                if (changed) mr.sharedMaterials = mats;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            // Build exact inner bottle wine liquid mesh measured directly from WineBottle.glb's inner profile + slosh physics!
            if (redWineMat != null)
            {
                Mesh bottleWineMesh = BuildConformingBottleLiquidMesh(root);
                if (bottleWineMesh != null)
                {
                    GameObject wineGo = new GameObject("BottleWineLiquid");
                    wineGo.transform.SetParent(root.transform, false);
                    wineGo.transform.localPosition = Vector3.zero;
                    wineGo.transform.localRotation = Quaternion.identity;
                    wineGo.transform.localScale = Vector3.one;

                    var wMf = wineGo.AddComponent<MeshFilter>();
                    wMf.sharedMesh = bottleWineMesh;
                    var wMr = wineGo.AddComponent<MeshRenderer>();
                    wMr.sharedMaterial = redWineMat;
                    wMr.shadowCastingMode = ShadowCastingMode.Off;
                    wMr.receiveShadows = true;
                    wMr.reflectionProbeUsage = ReflectionProbeUsage.Off;

                    var wobble = wineGo.AddComponent<MansionLiquidWobble>();
                    wobble.LocalFillHeight = 0.215f;     // Classic Bordeaux fill line right at base of neck (like Photo 2!)
                    wobble.LocalVolumeCenterY = 0.115f;  // Center of bottle body volume when tilted sideways
                    wobble.MaxWobble = 0.42f;
                    wobble.WobbleFrequency = 1.95f;
                    wobble.RecoveryDamping = 2.15f;
                    wobble.LinearImpulseGain = 3.0f;
                    wobble.AngularImpulseGain = 0.90f;
                }
            }

            Bounds finalB = MeasureBounds(root);
            var box = root.AddComponent<BoxCollider>();
            box.center = finalB.center;
            box.size = new Vector3(Mathf.Max(0.07f, finalB.size.x), Mathf.Max(0.10f, finalB.size.y), Mathf.Max(0.07f, finalB.size.z));

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.85f;
            rb.isKinematic = true;
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var prop = root.AddComponent<MansionBreakableProp>();
            prop.PropName = "Chai Rượu Vang Cổ";
            prop.HoldLocalOffset = new Vector3(0.22f, -0.17f, 0.54f);
            prop.BreakImpactSpeed = 1.90f;
            prop.BreakNoiseRadius = 17.5f;
            prop.ShardCount = 12;
            prop.FallbackShardColor = new Color(0.10f, 0.28f, 0.11f, 1f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WineBottlePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildWineGlassPrefab(Material crystalGlassMat, out bool usedCustomModel)
        {
            usedCustomModel = false;
            GameObject customAsset = AssetDatabase.LoadAssetAtPath<GameObject>(WineGlassGlbPath)
                                     ?? AssetDatabase.LoadAssetAtPath<GameObject>(WineGlassFbxPath);

            bool hasValidMesh = false;
            if (customAsset != null)
            {
                foreach (var mf in customAsset.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf != null && mf.sharedMesh != null && mf.sharedMesh.vertexCount > 20)
                    {
                        hasValidMesh = true;
                        break;
                    }
                }
            }

            GameObject root = new GameObject("PF_Dining_WineGlass");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            if (hasValidMesh)
            {
                usedCustomModel = true;
                GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(customAsset);
                model.transform.SetParent(holder, false);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                StripColliders(model);

                Bounds rawB = MeasureBounds(root);
                float scale = 0.21f / Mathf.Max(0.01f, rawB.size.y);
                holder.localScale = Vector3.one * scale;
                Bounds scaledB = MeasureBounds(root);
                holder.localPosition = new Vector3(-scaledB.center.x, -scaledB.min.y, -scaledB.center.z);

                foreach (var mr in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
                    for (int i = 0; i < mats.Length; i++) mats[i] = crystalGlassMat;
                    mr.sharedMaterials = mats;
                    mr.shadowCastingMode = ShadowCastingMode.Off; // delicate clear crystal doesn't cast harsh opaque shadow
                    mr.receiveShadows = false;
                    mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
            }
            else
            {
                // Smooth lathe-turned 3D vintage crystal wine goblet (21cm tall) so Dining Room is ready immediately!
                Mesh gobletMesh = GetOrCreateCrystalWineGlassMesh();
                GameObject meshGo = new GameObject("CrystalGobletMesh");
                meshGo.transform.SetParent(holder, false);
                var mf = meshGo.AddComponent<MeshFilter>();
                mf.sharedMesh = gobletMesh;
                var mr = meshGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = crystalGlassMat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            Bounds finalB = MeasureBounds(root);
            var box = root.AddComponent<BoxCollider>();
            box.center = finalB.center;
            box.size = new Vector3(Mathf.Max(0.075f, finalB.size.x), Mathf.Max(0.14f, finalB.size.y), Mathf.Max(0.075f, finalB.size.z));

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.28f;
            rb.isKinematic = true;
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var prop = root.AddComponent<MansionBreakableProp>();
            prop.PropName = "Ly Rượu Pha Lê";
            prop.HoldLocalOffset = new Vector3(0.19f, -0.15f, 0.48f);
            prop.BreakImpactSpeed = 1.70f;
            prop.BreakNoiseRadius = 15.5f;
            prop.ShardCount = 9;
            prop.FallbackShardColor = new Color(0.88f, 0.94f, 0.92f, 1f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WineGlassPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildCutleryPiecePrefab(string nodeName, string prefabPath, string rootName, string propDisplayName, float targetLength, bool flipFaceUp)
        {
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(CutleryGlbPath);
            if (glb == null)
            {
                Debug.LogWarning("[MansionDiningSetPlacer] Cutlery.glb not found at " + CutleryGlbPath);
                return null;
            }

            // Instantiate temporarily, keep ONLY the requested cutlery node (Fork, Knife, or Spoon)
            GameObject root = new GameObject(rootName);
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject tempModel = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            PrefabUtility.UnpackPrefabInstance(tempModel, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

            Transform foundNode = null;
            foreach (var t in tempModel.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == nodeName)
                {
                    foundNode = t;
                    break;
                }
            }

            if (foundNode == null)
            {
                UnityEngine.Object.DestroyImmediate(tempModel);
                UnityEngine.Object.DestroyImmediate(root);
                return null;
            }

            foundNode.SetParent(holder, false);
            foundNode.localPosition = Vector3.zero;
            foundNode.localRotation = Quaternion.identity;
            UnityEngine.Object.DestroyImmediate(tempModel);
            StripColliders(foundNode.gameObject);

            // Lay flat on table: Cutlery.glb pieces stand vertically along Y (length ~1.2..1.33m), so rotate +90 around X -> length along +Z!
            Bounds rawB = MeasureBounds(root);
            if (rawB.size.y > Mathf.Max(rawB.size.x, rawB.size.z) * 1.8f)
            {
                holder.localRotation = Quaternion.Euler(90f, 0f, 0f);
            }

            // If after laying flat, width along X is thinner than thickness along Y (e.g. knife blade edge-up), roll 90 deg around Z so it lies flat!
            Bounds flatCheck = MeasureBounds(root);
            if (flatCheck.size.y > flatCheck.size.x * 1.35f)
            {
                holder.localRotation = Quaternion.Euler(0f, 0f, 90f) * holder.localRotation;
            }

            // Flip Fork & Spoon face-UP (180 deg roll around Z keeps tip pointing +Z while seating curved back snugly on the tablecloth!)
            if (flipFaceUp)
            {
                holder.localRotation = Quaternion.Euler(0f, 0f, 180f) * holder.localRotation;
            }

            // Physically settle BOTH the front (bowl/tines/blade) AND back (handle tail) onto the exact same Y=0 plane
            // so S-curved spoons & forks never have their handle sticking up in the air!
            SettleTwoPointRestingPitch(root, holder);

            Bounds oriented = MeasureBounds(root);
            float maxHoriz = Mathf.Max(0.01f, Mathf.Max(oriented.size.x, oriented.size.z));
            float scale = targetLength / maxHoriz;
            holder.localScale = Vector3.one * scale;

            Bounds scaled = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaled.center.x, -scaled.min.y, -scaled.center.z);

            foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
            }

            // Interactive silverware (Non-Static!): pick up [E], place down [E]/RMB, drop [Q], throw [G]/LMB (clatters metallically without breaking!)
            Bounds finalB = MeasureBounds(root);
            var box = root.AddComponent<BoxCollider>();
            float colH = Mathf.Max(0.024f, finalB.size.y);
            box.center = new Vector3(finalB.center.x, colH * 0.5f, finalB.center.z);
            box.size = new Vector3(Mathf.Max(0.045f, finalB.size.x), colH, Mathf.Max(0.06f, finalB.size.z));

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 0.16f;
            rb.isKinematic = true;
            rb.useGravity = true;
            rb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var prop = root.AddComponent<MansionBreakableProp>();
            prop.PropName = propDisplayName;
            prop.CanBreak = false;
            prop.UseMetallicSound = true;
            prop.HoldLocalOffset = new Vector3(0.20f, -0.15f, 0.46f);
            prop.HoldLocalEuler = new Vector3(8f, -25f, 0f);
            prop.BreakNoiseRadius = 11.5f;

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void AddWineLiquidToGlass(GameObject glassInst, Material redWineMat)
        {
            if (glassInst == null || redWineMat == null) return;

            // Full inner-bowl wine volume mesh sliced dynamically by Mansion/LiquidWobble + MansionLiquidWobble.cs!
            // Stays horizontal with gravity and sloshes organically inside the crystal goblet when carried/tilted/shaken!
            Mesh wineMesh = GetOrCreateRedWineLiquidMesh();
            if (wineMesh == null) return;

            GameObject wineGo = new GameObject("RedWineLiquid");
            wineGo.transform.SetParent(glassInst.transform, false);
            wineGo.transform.localPosition = Vector3.zero;
            wineGo.transform.localRotation = Quaternion.identity;
            wineGo.transform.localScale = Vector3.one;

            var mf = wineGo.AddComponent<MeshFilter>();
            mf.sharedMesh = wineMesh;
            var mr = wineGo.AddComponent<MeshRenderer>();
            mr.sharedMaterial = redWineMat;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = true;
            mr.reflectionProbeUsage = ReflectionProbeUsage.Off;

            var wobble = wineGo.AddComponent<MansionLiquidWobble>();
            wobble.LocalFillHeight = 0.150f;    // Half-drunk generous pour in the middle of the crystal bowl
            wobble.LocalVolumeCenterY = 0.136f; // Gravity pivot center inside bowl
            wobble.MaxWobble = 0.46f;
            wobble.WobbleFrequency = 2.25f;
            wobble.RecoveryDamping = 2.25f;
            wobble.LinearImpulseGain = 3.5f;
            wobble.AngularImpulseGain = 1.05f;
        }

        private static int SpawnOnTableSurface(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot, float surfaceY)
        {
            return SpawnOnTableSurfaceReturn(prefab, parent, name, pos, rot, surfaceY) != null ? 1 : 0;
        }

        private static GameObject SpawnOnTableSurfaceReturn(GameObject prefab, Transform parent, string name, Vector3 pos, Quaternion rot, float surfaceY)
        {
            if (prefab == null) return null;
            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = name;
            inst.transform.position = pos;
            inst.transform.rotation = rot;
            inst.transform.localScale = Vector3.one;

            // Snap lowest rendered vertex (works for upright AND tipped-over glasses/bottles!) snug onto the soft linen cloth!
            Bounds wb = MeasureBounds(inst);
            if (wb.size.sqrMagnitude > 1e-6f)
            {
                Vector3 p = inst.transform.position;
                p.y += (surfaceY - 0.0005f) - wb.min.y;
                inst.transform.position = p;
            }

            EditorUtility.SetDirty(inst);
            return inst;
        }

        /// <summary>
        /// Computes the exact 2-point gravity resting pitch around X so BOTH the front (spoon bowl / fork neck)
        /// and the back (handle tail) touch the exact same Y=0 tabletop plane — zero floating handle!
        /// </summary>
        private static void SettleTwoPointRestingPitch(GameObject root, Transform holder)
        {
            for (int iter = 0; iter < 3; iter++)
            {
                Bounds b = MeasureBounds(root);
                float midZ = b.center.z;
                float spanZ = Mathf.Max(0.01f, b.size.z);

                float frontMinY = float.PositiveInfinity, frontZ = midZ;
                float backMinY  = float.PositiveInfinity, backZ  = midZ;

                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    Mesh m = mf.sharedMesh;
                    if (m == null) continue;
                    Transform t = mf.transform;
                    foreach (var v in m.vertices)
                    {
                        Vector3 wp = t.TransformPoint(v);
                        // Split cleanly into front half (z > mid + 10% span) and back half (z < mid - 10% span)
                        if (wp.z > midZ + spanZ * 0.08f)
                        {
                            if (wp.y < frontMinY) { frontMinY = wp.y; frontZ = wp.z; }
                        }
                        else if (wp.z < midZ - spanZ * 0.08f)
                        {
                            if (wp.y < backMinY) { backMinY = wp.y; backZ = wp.z; }
                        }
                    }
                }

                if (float.IsInfinity(frontMinY) || float.IsInfinity(backMinY)) break;
                float dz = frontZ - backZ;
                if (Mathf.Abs(dz) < 1e-4f) break;

                float pitchDeg = Mathf.Atan2(frontMinY - backMinY, dz) * Mathf.Rad2Deg;
                if (Mathf.Abs(pitchDeg) < 0.08f) break;

                holder.localRotation = Quaternion.Euler(pitchDeg, 0f, 0f) * holder.localRotation;
            }
        }

        private static Material GetOrCreateWineBottleGlassMaterial()
        {
            Shader glassShader = Shader.Find("Mansion/CrystalGlass") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(WineBottleGlassMatPath);
            if (mat == null)
            {
                mat = new Material(glassShader);
                AssetDatabase.CreateAsset(mat, WineBottleGlassMatPath);
            }
            else if (mat.shader != glassShader) mat.shader = glassShader;

            // Matches Reference Photo 2: rich antique olive-amber-green glass bottle, translucent enough to clearly see
            // the sloshing dark red wine level inside the neck & shoulders + crisp vertical glossy reflection streaks & light dust!
            mat.SetColor("_GlassColor", new Color(0.24f, 0.29f, 0.08f, 1.0f));
            mat.SetColor("_EdgeColor", new Color(0.05f, 0.07f, 0.02f, 1.0f));
            mat.SetColor("_SpecColor", new Color(1.0f, 0.97f, 0.88f, 1.0f));
            mat.SetFloat("_BodyDensity", 0.56f);
            mat.SetFloat("_EdgeStrength", 0.80f);
            mat.SetFloat("_RefractionStrength", 0.032f);
            mat.SetFloat("_ChromaticDispersion", 0.0008f);
            mat.SetFloat("_FresnelPower", 2.3f);
            mat.SetFloat("_GlossPrimary", 220f);
            mat.SetFloat("_GlossSecondary", 24f);
            mat.SetFloat("_SpecStrength", 2.4f);
            mat.SetFloat("_DustAmount", 0.14f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateCrystalWineGlassMaterial()
        {
            Shader glassShader = Shader.Find("Mansion/CrystalGlass") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CrystalWineGlassMatPath);
            if (mat == null)
            {
                mat = new Material(glassShader);
                AssetDatabase.CreateAsset(mat, CrystalWineGlassMatPath);
            }
            else if (mat.shader != glassShader) mat.shader = glassShader;

            // Matches Reference Photo 3: crystal-clear refracted bowl center + unmistakable crisp dark grey/silver
            // total-internal-reflection rim, stem & foot contours + gleaming candlelight specular highlights!
            mat.SetColor("_GlassColor", new Color(0.92f, 0.95f, 0.94f, 1.0f));
            mat.SetColor("_EdgeColor", new Color(0.16f, 0.18f, 0.20f, 1.0f));
            mat.SetColor("_SpecColor", new Color(1.0f, 0.98f, 0.92f, 1.0f));
            mat.SetFloat("_BodyDensity", 0.06f);
            mat.SetFloat("_EdgeStrength", 0.78f);
            mat.SetFloat("_RefractionStrength", 0.032f);
            mat.SetFloat("_ChromaticDispersion", 0.0016f);
            mat.SetFloat("_FresnelPower", 2.4f);
            mat.SetFloat("_GlossPrimary", 280f);
            mat.SetFloat("_GlossSecondary", 32f);
            mat.SetFloat("_SpecStrength", 2.4f);
            mat.SetFloat("_DustAmount", 0.0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateRedWineLiquidMaterial()
        {
            Shader liquidShader = Shader.Find("Mansion/LiquidWobble") ?? Shader.Find("Universal Render Pipeline/Lit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(RedWineLiquidMatPath);
            if (mat == null)
            {
                mat = new Material(liquidShader);
                AssetDatabase.CreateAsset(mat, RedWineLiquidMatPath);
            }
            else if (mat.shader != liquidShader) mat.shader = liquidShader;

            // Deep vintage ruby-garnet red wine with dynamic gravity-level cut plane, surface ripples & glowing crimson meniscus!
            mat.SetColor("_SideColor", new Color(0.28f, 0.012f, 0.035f, 1f));
            mat.SetColor("_SurfaceColor", new Color(0.46f, 0.025f, 0.06f, 1f));
            mat.SetColor("_RimGlowColor", new Color(0.76f, 0.045f, 0.10f, 1f));
            mat.SetColor("_MeniscusColor", new Color(0.88f, 0.14f, 0.20f, 1f));
            mat.SetFloat("_MeniscusWidth", 0.0045f);
            mat.SetFloat("_GlossPower", 128f);
            mat.SetFloat("_SpecStrength", 1.45f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Mesh GetOrCreateCrystalWineGlassMesh()
        {
            // High-resolution silky-smooth blown crystal wine goblet (21cm tall, 40 radial slices, smooth curved bowl & flared foot!)
            Vector2[] profile =
            {
                new Vector2(0.000f, 0.000f),
                new Vector2(0.0355f, 0.000f),
                new Vector2(0.0365f, 0.0020f),
                new Vector2(0.0340f, 0.0042f),
                new Vector2(0.0260f, 0.0068f),
                new Vector2(0.0170f, 0.0102f),
                new Vector2(0.0102f, 0.0148f),
                new Vector2(0.0066f, 0.0215f),
                new Vector2(0.0050f, 0.0320f),
                new Vector2(0.0046f, 0.0560f),
                new Vector2(0.0048f, 0.0800f),
                new Vector2(0.0060f, 0.0940f),
                new Vector2(0.0105f, 0.1015f),
                new Vector2(0.0185f, 0.1080f),
                new Vector2(0.0270f, 0.1160f),
                new Vector2(0.0342f, 0.1255f),
                new Vector2(0.0392f, 0.1365f),
                new Vector2(0.0416f, 0.1485f),
                new Vector2(0.0418f, 0.1610f),
                new Vector2(0.0404f, 0.1740f),
                new Vector2(0.0382f, 0.1870f),
                new Vector2(0.0356f, 0.1995f),
                new Vector2(0.0338f, 0.2090f),
                new Vector2(0.0326f, 0.2102f), // thin smooth rim lip
                new Vector2(0.0316f, 0.2088f),
                new Vector2(0.0334f, 0.1992f),
                new Vector2(0.0360f, 0.1865f),
                new Vector2(0.0382f, 0.1735f),
                new Vector2(0.0396f, 0.1605f),
                new Vector2(0.0394f, 0.1485f),
                new Vector2(0.0370f, 0.1368f),
                new Vector2(0.0320f, 0.1262f),
                new Vector2(0.0246f, 0.1174f),
                new Vector2(0.0156f, 0.1112f),
                new Vector2(0.0072f, 0.1082f),
                new Vector2(0.000f,  0.1072f)
            };

            return BuildLatheMesh(profile, radialSegs: 40, "Mesh_Mansion_CrystalWineGlass", CrystalWineGlassMeshPath);
        }

        private static Mesh GetOrCreateRedWineLiquidMesh()
        {
            // Full inner-bowl volume (inset 1.5mm inside the crystal glass from bottom up to near the rim!)
            // Mansion/LiquidWobble slices this volume dynamically along the gravity + slosh plane so wine can climb up
            // the curved glass wall smoothly when tilted or shaken without EVER poking outside!
            Vector2[] profile =
            {
                new Vector2(0.0000f, 0.1086f),
                new Vector2(0.0068f, 0.1095f),
                new Vector2(0.0145f, 0.1122f),
                new Vector2(0.0232f, 0.1182f),
                new Vector2(0.0305f, 0.1268f),
                new Vector2(0.0354f, 0.1372f),
                new Vector2(0.0378f, 0.1485f),
                new Vector2(0.0380f, 0.1605f),
                new Vector2(0.0366f, 0.1735f),
                new Vector2(0.0344f, 0.1865f),
                new Vector2(0.0318f, 0.1990f),
                new Vector2(0.0300f, 0.2050f),
                new Vector2(0.0000f, 0.2050f) // closed top cap (clipped away by LiquidWobble shader)
            };

            return BuildLatheMesh(profile, radialSegs: 40, "Mesh_Mansion_RedWineLiquid", RedWineLiquidMeshPath);
        }

        /// <summary>
        /// Measures the exact radial profile of WineBottle.glb across 18 vertical slices, insets by 3.5mm for glass wall thickness,
        /// and builds a smooth conforming inner liquid volume mesh so sloshing wine fills the bottle cleanly without ever poking out!
        /// </summary>
        private static Mesh BuildConformingBottleLiquidMesh(GameObject bottleRoot)
        {
            Bounds b = MeasureBounds(bottleRoot);
            float minY = b.min.y + 0.014f; // above thick glass punt at bottom
            float maxY = b.max.y - 0.048f; // up into the neck just below the red foil capsule!
            if (maxY <= minY + 0.05f) return null;

            const int slices = 18;
            float[] maxRadii = new float[slices];
            for (int i = 0; i < slices; i++) maxRadii[i] = 0f;

            float cx = b.center.x, cz = b.center.z;
            foreach (var mf in bottleRoot.GetComponentsInChildren<MeshFilter>(true))
            {
                Mesh m = mf.sharedMesh;
                if (m == null) continue;
                Transform t = mf.transform;
                foreach (var v in m.vertices)
                {
                    Vector3 wp = t.TransformPoint(v);
                    float ny = (wp.y - minY) / (maxY - minY);
                    if (ny < -0.04f || ny > 1.04f) continue;
                    int idx = Mathf.Clamp(Mathf.RoundToInt(ny * (slices - 1)), 0, slices - 1);
                    float r = Mathf.Sqrt((wp.x - cx) * (wp.x - cx) + (wp.z - cz) * (wp.z - cz));
                    if (r > maxRadii[idx]) maxRadii[idx] = r;
                }
            }

            // Fill any empty slice by linear neighbor interpolation & inset by 3.8mm glass wall thickness
            for (int i = 0; i < slices; i++)
            {
                if (maxRadii[i] < 0.005f)
                {
                    float prev = i > 0 ? maxRadii[i - 1] : 0.038f;
                    float next = i < slices - 1 && maxRadii[i + 1] > 0.005f ? maxRadii[i + 1] : prev;
                    maxRadii[i] = (prev + next) * 0.5f;
                }
            }

            var profile = new List<Vector2>(slices + 2);
            profile.Add(new Vector2(0f, minY));
            for (int i = 0; i < slices; i++)
            {
                float y = Mathf.Lerp(minY, maxY, (float)i / (slices - 1));
                float innerR = Mathf.Max(0.008f, maxRadii[i] - 0.0038f);
                profile.Add(new Vector2(innerR, y));
            }
            profile.Add(new Vector2(0f, maxY));

            return BuildLatheMesh(profile.ToArray(), radialSegs: 36, "Mesh_Mansion_BottleWineLiquid", BottleWineLiquidMeshPath);
        }

        private static Mesh BuildLatheMesh(Vector2[] profile, int radialSegs, string meshName, string assetPath)
        {
            int rings = profile.Length;
            var verts = new List<Vector3>(rings * radialSegs);
            var uvs   = new List<Vector2>(rings * radialSegs);
            var tris  = new List<int>((rings - 1) * radialSegs * 6);

            for (int r = 0; r < rings; r++)
            {
                float rad = profile[r].x;
                float y   = profile[r].y;
                float v   = (float)r / (rings - 1);
                for (int s = 0; s < radialSegs; s++)
                {
                    float ang = (float)s / radialSegs * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, y, Mathf.Sin(ang) * rad));
                    uvs.Add(new Vector2((float)s / radialSegs, v));
                }
            }

            for (int r = 0; r < rings - 1; r++)
            {
                int rowA = r * radialSegs;
                int rowB = (r + 1) * radialSegs;
                for (int s = 0; s < radialSegs; s++)
                {
                    int next = (s + 1) % radialSegs;
                    tris.Add(rowA + s);
                    tris.Add(rowB + s);
                    tris.Add(rowB + next);

                    tris.Add(rowA + s);
                    tris.Add(rowB + next);
                    tris.Add(rowA + next);
                }
            }

            Mesh mesh = new Mesh { name = meshName };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private static int PlaceCandelabraInstance(Transform parent, Vector3 worldPos)
        {
            GameObject prefab = BuildCandelabraPrefab(out int flameCount);
            if (prefab == null) return 0;

            GameObject existing = GameObject.Find(CandelabraInstanceName);
            if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

            GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.name = CandelabraInstanceName;
            inst.transform.position = worldPos;
            inst.transform.rotation = Quaternion.Euler(0f, 15f, 0f);
            inst.transform.localScale = Vector3.one;
            EditorUtility.SetDirty(inst);
            return flameCount;
        }

        private static GameObject BuildCandelabraPrefab(out int flameCount)
        {
            flameCount = 0;
            GameObject glb = AssetDatabase.LoadAssetAtPath<GameObject>(CandelabraGlbPath);
            if (glb == null) return null;

            Material waxMat   = GetOrCreateCandleWaxMaterial();
            Material wickMat  = GetOrCreateCandleWickMaterial();
            Material flameMat = GetOrCreateCandleFlameMaterial();
            Material haloMat  = GetOrCreateCandleHaloMaterial();
            Mesh flameMesh    = GetOrCreateTeardropFlameMesh();

            GameObject root = new GameObject("PF_Dining_Candelabra");
            Transform holder = new GameObject("ModelOffset").transform;
            holder.SetParent(root.transform, false);

            GameObject model = (GameObject)PrefabUtility.InstantiatePrefab(glb);
            model.transform.SetParent(holder, false);
            model.transform.localPosition = Vector3.zero;
            model.transform.localRotation = Quaternion.identity;
            model.transform.localScale = Vector3.one;
            StripColliders(model);

            // Uniform scale to grand 0.58m antique dining centerpiece height, bottom-center pivot (Y = 0)
            Bounds rawB = MeasureBounds(root);
            float scale = CandelabraTargetHeight / Mathf.Max(0.01f, rawB.size.y);
            holder.localScale = Vector3.one * scale;

            Bounds scaledB = MeasureBounds(root);
            holder.localPosition = new Vector3(-scaledB.center.x, -scaledB.min.y, -scaledB.center.z);

            // Apply warm aged beeswax material to the 7 untextured candle meshes while preserving brass textures on stem/arms!
            var candleMeshFilters = new List<MeshFilter>();
            foreach (var mf in model.GetComponentsInChildren<MeshFilter>(true))
            {
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null) continue;
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;

                string n = mf.gameObject.name;
                if (n == "Candle" || n.StartsWith("Candle."))
                {
                    candleMeshFilters.Add(mf);
                    if (waxMat != null)
                    {
                        var mats = new Material[Mathf.Max(1, mr.sharedMaterials.Length)];
                        for (int i = 0; i < mats.Length; i++) mats[i] = waxMat;
                        mr.sharedMaterials = mats;
                    }
                }
            }

            // Build charred wick + animated 3D teardrop flame + soft billboard halo right on top of EVERY candle!
            Transform flamesGroup = new GameObject("CandleFlames").transform;
            flamesGroup.SetParent(root.transform, false);

            var flameRenderers = new List<Renderer>();
            var haloTransforms = new List<Transform>();
            Vector3 flameCenterSum = Vector3.zero;
            float maxFlameY = 0f;

            for (int i = 0; i < candleMeshFilters.Count; i++)
            {
                MeshFilter cmf = candleMeshFilters[i];
                Bounds cb = MeasureSingleMeshWorldBounds(cmf);
                if (cb.size.sqrMagnitude < 1e-6f) continue;

                bool isHeroCenter = cmf.gameObject.name == "Candle";
                Vector3 tipPos = new Vector3(cb.center.x, cb.max.y, cb.center.z);

                // 1. Charred candle wick poking out of wax
                GameObject wickGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wickGo.name = $"Wick_{cmf.gameObject.name}";
                wickGo.transform.SetParent(flamesGroup, false);
                wickGo.transform.localPosition = tipPos + Vector3.up * 0.0045f;
                wickGo.transform.localScale = new Vector3(0.0026f, 0.0055f, 0.0026f);
                UnityEngine.Object.DestroyImmediate(wickGo.GetComponent<Collider>());
                var wMr = wickGo.GetComponent<MeshRenderer>();
                if (wMr != null)
                {
                    if (wickMat != null) wMr.sharedMaterial = wickMat;
                    wMr.shadowCastingMode = ShadowCastingMode.Off;
                    wMr.receiveShadows = false;
                }

                // 2. Animated 3D Teardrop Flame (Mansion/CandleFlame URP shader)
                GameObject flameGo = new GameObject($"Flame_{cmf.gameObject.name}");
                flameGo.transform.SetParent(flamesGroup, false);
                flameGo.transform.localPosition = tipPos + Vector3.up * 0.006f;
                float fw = isHeroCenter ? 0.020f : 0.017f;
                float fh = isHeroCenter ? 0.056f : 0.048f;
                flameGo.transform.localScale = new Vector3(fw, fh, fw);

                var fMf = flameGo.AddComponent<MeshFilter>();
                fMf.sharedMesh = flameMesh;
                var fMr = flameGo.AddComponent<MeshRenderer>();
                if (flameMat != null) fMr.sharedMaterial = flameMat;
                fMr.shadowCastingMode = ShadowCastingMode.Off;
                fMr.receiveShadows = false;
                fMr.lightProbeUsage = LightProbeUsage.Off;
                fMr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                flameRenderers.Add(fMr);

                // 3. Soft warm Additive Billboard Halo surrounding the flame core
                GameObject haloGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
                haloGo.name = $"Halo_{cmf.gameObject.name}";
                haloGo.transform.SetParent(flamesGroup, false);
                haloGo.transform.localPosition = tipPos + Vector3.up * (fh * 0.56f);
                float hs = isHeroCenter ? 0.14f : 0.115f;
                haloGo.transform.localScale = new Vector3(hs, hs, hs);
                UnityEngine.Object.DestroyImmediate(haloGo.GetComponent<Collider>());
                var hMr = haloGo.GetComponent<MeshRenderer>();
                if (hMr != null)
                {
                    if (haloMat != null) hMr.sharedMaterial = haloMat;
                    hMr.shadowCastingMode = ShadowCastingMode.Off;
                    hMr.receiveShadows = false;
                    hMr.lightProbeUsage = LightProbeUsage.Off;
                    hMr.reflectionProbeUsage = ReflectionProbeUsage.Off;
                }
                haloTransforms.Add(haloGo.transform);

                flameCenterSum += tipPos + Vector3.up * (fh * 0.6f);
                if (tipPos.y + fh > maxFlameY) maxFlameY = tipPos.y + fh;
                flameCount++;
            }

            // 4. Single shared warm flickering Point Light (high FPS + gorgeous dancing shadows across tablecloth & porcelain!)
            GameObject lightGo = new GameObject("CandleClusterLight");
            lightGo.transform.SetParent(root.transform, false);
            Vector3 lightPos = flameCount > 0
                ? new Vector3(flameCenterSum.x / flameCount, maxFlameY + 0.04f, flameCenterSum.z / flameCount)
                : new Vector3(0f, CandelabraTargetHeight + 0.05f, 0f);
            lightGo.transform.localPosition = lightPos;

            Light lt = lightGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1.0f, 0.66f, 0.28f); // authentic 1950s warm amber candlelight
            lt.intensity = 2.65f;
            lt.range = 5.5f;
            lt.shadows = LightShadows.Soft;
            lt.shadowStrength = 0.78f;
            lt.shadowResolution = LightShadowResolution.Low;
            // Pure light-direction depth bias (normalBias = 0) prevents blackening on double-sided porcelain nearby!
            lt.shadowBias = 0.05f;
            lt.shadowNormalBias = 0.0f;
            lt.shadowNearPlane = 0.16f;

            // 5. Fitted BoxCollider + MansionCandleFlameRig ([E] blow out / relight + Perlin flicker + Doctor draft!)
            Bounds finalB = MeasureBounds(root);
            var box = root.AddComponent<BoxCollider>();
            box.center = finalB.center;
            box.size = new Vector3(finalB.size.x * 0.85f, finalB.size.y, finalB.size.z * 0.85f);

            var rig = root.AddComponent<MansionCandleFlameRig>();
            rig.PropLabel = "Chân Nến Đồng Cổ";
            rig.IsLit = true;
            rig.AllowToggleInteract = true;
            rig.SharedPointLight = lt;
            rig.BaseLightIntensity = 2.65f;
            rig.FlickerAmplitude = 0.17f;
            rig.FlickerSpeed = 5.6f;
            rig.LightDriftMeters = 0.008f;
            rig.FlameRenderers = flameRenderers.ToArray();
            rig.HaloBillboards = haloTransforms.ToArray();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CandelabraPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static Bounds MeasureSingleMeshWorldBounds(MeshFilter mf)
        {
            Bounds b = new Bounds();
            if (mf == null || mf.sharedMesh == null) return b;
            Transform t = mf.transform;
            var verts = mf.sharedMesh.vertices;
            bool init = false;
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 wp = t.TransformPoint(verts[i]);
                if (!init) { b = new Bounds(wp, Vector3.zero); init = true; }
                else b.Encapsulate(wp);
            }
            return b;
        }

        private static Material GetOrCreateCandleWaxMaterial()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CandleWaxMatPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, CandleWaxMatPath);
            }
            else if (mat.shader != urpLit) mat.shader = urpLit;

            mat.SetColor("_BaseColor", new Color(0.91f, 0.86f, 0.74f, 1f)); // warm aged ivory beeswax
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.42f);
            // Subtle warm inner wax glow (simulates light scattering through translucent beeswax!)
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(0.20f, 0.11f, 0.03f));
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateCandleWickMaterial()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CandleWickMatPath);
            if (mat == null)
            {
                mat = new Material(urpLit);
                AssetDatabase.CreateAsset(mat, CandleWickMatPath);
            }
            else if (mat.shader != urpLit) mat.shader = urpLit;

            mat.SetColor("_BaseColor", new Color(0.09f, 0.07f, 0.06f, 1f));
            mat.SetFloat("_Metallic", 0f);
            mat.SetFloat("_Smoothness", 0.08f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateCandleFlameMaterial()
        {
            Shader flameShader = Shader.Find("Mansion/CandleFlame") ?? Shader.Find("Universal Render Pipeline/Unlit");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CandleFlameMatPath);
            if (mat == null)
            {
                mat = new Material(flameShader);
                AssetDatabase.CreateAsset(mat, CandleFlameMatPath);
            }
            else if (mat.shader != flameShader) mat.shader = flameShader;

            mat.SetColor("_BaseBlueColor", new Color(0.18f, 0.36f, 1.0f, 0.78f));
            mat.SetColor("_CoreColor", new Color(2.8f, 2.35f, 1.55f, 1.0f));
            mat.SetColor("_TipColor", new Color(2.1f, 0.72f, 0.10f, 0.92f));
            mat.SetFloat("_FlickerSpeed", 5.2f);
            mat.SetFloat("_SwayAmount", 0.14f);
            mat.SetFloat("_StretchAmount", 0.08f);
            mat.SetFloat("_Brightness", 1.0f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material GetOrCreateCandleHaloMaterial()
        {
            EnsureFolder("Assets/Art/Mansion/TexturesPBR");
            GenerateSoftRadialHaloTexture(CandleHaloTexPath, 128);
            Texture2D haloTex = AssetDatabase.LoadAssetAtPath<Texture2D>(CandleHaloTexPath);

            Shader urpUnlit = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(CandleHaloMatPath);
            if (mat == null)
            {
                mat = new Material(urpUnlit);
                AssetDatabase.CreateAsset(mat, CandleHaloMatPath);
            }
            else if (mat.shader != urpUnlit) mat.shader = urpUnlit;

            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 2f);   // Additive glow
            mat.SetFloat("_AlphaClip", 0f);
            mat.SetFloat("_Cull", 0f);    // Off (double sided)
            if (haloTex != null) mat.SetTexture("_BaseMap", haloTex);
            mat.SetColor("_BaseColor", new Color(1.0f, 0.56f, 0.16f, 0.44f));

            BaseShaderGUI.SetupMaterialBlendMode(mat);
            mat.SetShaderPassEnabled("ShadowCaster", false);
            mat.renderQueue = (int)RenderQueue.Transparent + 25;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void GenerateSoftRadialHaloTexture(string assetPath, int size)
        {
            Color32[] px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                float dy = ((y + 0.5f) / size - 0.5f) * 2f;
                for (int x = 0; x < size; x++)
                {
                    float dx = ((x + 0.5f) / size - 0.5f) * 2f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Smooth double-layer Gaussian glow fading strictly to 0 before edge r=1 -> zero hard quad corners!
                    float edgeKill = Mathf.Clamp01(1f - Mathf.InverseLerp(0.70f, 0.98f, r));
                    float glow = (Mathf.Exp(-r * r * 6.5f) * 0.65f + Mathf.Exp(-r * r * 1.9f) * 0.35f) * edgeKill;
                    byte a = (byte)Mathf.Clamp(Mathf.RoundToInt(glow * 255f), 0, 255);
                    px[y * size + x] = new Color32(255, 224, 165, a);
                }
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(assetPath), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var ti = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (ti != null)
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 256;
                ti.SaveAndReimport();
            }
        }

        private static Mesh GetOrCreateTeardropFlameMesh()
        {
            const int radialSegs = 12;
            const int heightRings = 10;

            var verts = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            // Bottom center vertex at (0, 0, 0)
            verts.Add(Vector3.zero);
            uvs.Add(new Vector2(0.5f, 0f));

            // Intermediate rings
            for (int r = 1; r < heightRings; r++)
            {
                float v = (float)r / heightRings;
                // Plump teardrop belly around v=0.30 tapering cleanly to a sharp flame tip at v=1.0
                float rad = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Pow(v, 0.72f)), 1.08f) * 0.50f;
                for (int s = 0; s < radialSegs; s++)
                {
                    float ang = (float)s / radialSegs * Mathf.PI * 2f;
                    verts.Add(new Vector3(Mathf.Cos(ang) * rad, v, Mathf.Sin(ang) * rad));
                    uvs.Add(new Vector2((float)s / radialSegs, v));
                }
            }

            // Sharp top tip vertex at (0, 1, 0)
            int tipIdx = verts.Count;
            verts.Add(new Vector3(0f, 1f, 0f));
            uvs.Add(new Vector2(0.5f, 1f));

            // Bottom cap triangles
            for (int s = 0; s < radialSegs; s++)
            {
                int next = (s + 1) % radialSegs;
                tris.Add(0);
                tris.Add(1 + s);
                tris.Add(1 + next);
            }

            // Body quads
            for (int r = 0; r < heightRings - 2; r++)
            {
                int rowA = 1 + r * radialSegs;
                int rowB = rowA + radialSegs;
                for (int s = 0; s < radialSegs; s++)
                {
                    int next = (s + 1) % radialSegs;
                    tris.Add(rowA + s);
                    tris.Add(rowB + s);
                    tris.Add(rowB + next);

                    tris.Add(rowA + s);
                    tris.Add(rowB + next);
                    tris.Add(rowA + next);
                }
            }

            // Top tip cone triangles
            int lastRow = 1 + (heightRings - 2) * radialSegs;
            for (int s = 0; s < radialSegs; s++)
            {
                int next = (s + 1) % radialSegs;
                tris.Add(lastRow + s);
                tris.Add(tipIdx);
                tris.Add(lastRow + next);
            }

            Mesh mesh = new Mesh { name = "Mesh_Mansion_CandleFlame" };
            mesh.SetVertices(verts);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();

            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(CandleFlameMeshPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }

            AssetDatabase.CreateAsset(mesh, CandleFlameMeshPath);
            return mesh;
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
            EditorUtility.UnloadUnusedAssetsImmediate();

            var probes = Object.FindObjectsByType<ReflectionProbe>(FindObjectsSortMode.None);
            int baked = 0;
            foreach (var p in probes)
            {
                if (p == null) continue;
                // Only re-bake the Floor 1 West Wing / Dining probe when editing Dining Room props
                // (avoids touching Floor 2 .exr files and prevents transient Windows user-mapped file-lock popups!)
                string pn = p.gameObject.name;
                if (pn.IndexOf("WestWing", System.StringComparison.OrdinalIgnoreCase) < 0 &&
                    pn.IndexOf("Dining", System.StringComparison.OrdinalIgnoreCase) < 0)
                    continue;

                string exr = probeDir + "/" + pn + ".exr";
                try
                {
                    if (Lightmapping.BakeReflectionProbe(p, exr))
                        baked++;
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"[MansionDiningSetPlacer] Skipped locked probe {pn}: {e.Message}");
                }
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
