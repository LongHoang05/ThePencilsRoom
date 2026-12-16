using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace ThePencilRoom.Editor
{
    /// <summary>
    /// Builds the Underground "The Pencil Room" Scene cleanly into Assets/Scenes/SampleScene.unity:
    /// - Enclosed subterranean bunker: concrete floor, stained walls, full ceiling, pipes &amp; flickering fluorescents
    /// - Worker Dorm corner (Sleep Bunk + Locker + Lore #1)
    /// - Supply Crates + 7-Step Physical Craft Workbench + Inspection Lamp Tray + Delivery Hatch
    /// - Machine Room (Groove Machine + Graphite Machine + Master Wall Breaker + Scrap Bin)
    /// - Locked Archive Corridor (opens Day 6) &amp; Basement Hatch (Ending B)
    /// </summary>
    public static class PencilRoomBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("The Pencil Room/Build Underground Workshop Scene")]
        public static void BuildScene()
        {
            ConfigurePbrTextureImporters();
            EnsureUrpRealisticSettings();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                Object.DestroyImmediate(root);

            // Low moody enclosed bunker ambient (zero sky bleed, deep shadowed corners matching concept art!)
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.11f, 0.105f, 0.095f);
            RenderSettings.ambientIntensity = 0.25f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.08f, 0.078f, 0.070f);         // Deep moody concrete haze
            RenderSettings.fogDensity = 0.012f;

            // Load 1024px PBR Texture Suites (Albedo + Normal + Metallic/Smoothness Mask)
            var texFloorBase = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_ConcreteFloor_Base.png");
            var texFloorNrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_ConcreteFloor_Normal.png");
            var texFloorMask = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_ConcreteFloor_Mask.png");

            var texWallBase = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_ConcreteWall_Base.png");
            var texWallNrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_ConcreteWall_Normal.png");
            var texWallMask = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_ConcreteWall_Mask.png");

            var texCedarBase = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_CedarWood_Base.png");
            var texCedarNrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_CedarWood_Normal.png");
            var texCedarMask = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_CedarWood_Mask.png");

            var texBenchBase = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_BenchWood_Base.png");
            var texBenchNrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_BenchWood_Normal.png");
            var texBenchMask = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_BenchWood_Mask.png");

            var texSteelBase = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_BrushedSteel_Base.png");
            var texSteelNrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_BrushedSteel_Normal.png");
            var texSteelMask = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_BrushedSteel_Mask.png");

            // Desaturate green-teal baked concrete textures into warm weathered olive-taupe concrete matching Station 1 concept art!
            var texFloorWarm = GetOrCreateWarmConcreteTex("Assets/Art/Textures/T_ConcreteFloor_Base.png", "Assets/Art/Textures/T_ConcreteFloor_Warm.png", new Color(0.76f, 0.74f, 0.66f));
            var texWallWarm  = GetOrCreateWarmConcreteTex("Assets/Art/Textures/T_ConcreteWall_Base.png",  "Assets/Art/Textures/T_ConcreteWall_Warm.png",  new Color(0.84f, 0.81f, 0.72f));

            // Seamless matte poured concrete (remove legacy tiled panel normal maps so zero fake grid lines appear!)
            var matConcreteFloor = MakeMat(new Color(0.50f, 0.50f, 0.48f), 0.26f, 0f, null, texFloorWarm, new Vector2(2.0f, 1.6f));
            var matConcreteDark  = MakeMat(new Color(0.36f, 0.36f, 0.35f), 0.14f, 0f, null, texWallWarm,  new Vector2(1.4f, 1.0f));
            var matConcreteWall  = MakeMat(new Color(0.54f, 0.54f, 0.51f), 0.12f, 0f, null, texWallWarm,  new Vector2(1.4f, 1.0f));
            var matCeiling       = MakeMat(new Color(0.38f, 0.38f, 0.36f), 0.10f, 0f, null, texWallWarm,  new Vector2(1.6f, 1.4f));
            var matOak = MakeMat(new Color(0.95f, 0.90f, 0.85f), 0.42f, 0f, null, texBenchBase != null ? texBenchBase : texCedarBase, new Vector2(1.8f, 1.2f), texBenchNrm != null ? texBenchNrm : texCedarNrm, 0.95f, texBenchMask != null ? texBenchMask : texCedarMask);
            var matSteel = MakeMat(new Color(0.85f, 0.88f, 0.90f), 0.78f, 0.72f, null, texSteelBase, null, texSteelNrm, 0.85f, texSteelMask);
            var matGraphite = MakeMat(new Color(0.165f, 0.165f, 0.173f), 0.22f, 0.1f);// #2A2A2C Graphite Dust
            var matPaper = MakeMat(new Color(0.847f, 0.804f, 0.706f), 0.18f);         // #D8CDB4 Old Paper
            var matYellow = MakeMat(new Color(0.92f, 0.72f, 0.16f), 0.50f);
            var matRed = MakeMat(new Color(0.698f, 0.227f, 0.180f), 0.42f);           // #B23A2E Rust Warning Red
            var matBed = MakeMat(new Color(0.357f, 0.431f, 0.478f), 0.15f);           // #5B6E7A Slate Fabric
            var matTeal = MakeMat(new Color(0.18f, 0.58f, 0.64f), 0.45f);
            var matTubeGlow = MakeMat(new Color(0.851f, 0.851f, 0.651f), 0.9f, 0f, new Color(0.851f, 0.851f, 0.651f) * 1.45f); // #D9D9A6

            var room = new GameObject("ThePencilRoom");

            // 5 Clean Top-Level Workshop Hierarchy Groups (Left-to-Right Spatial Organization)
            var grpArchLight    = new GameObject("[01_Architecture_Lighting]").transform;
            var grpStation1     = new GameObject("[02_Station1_Woodworking]").transform;
            var grpCenterBridge = new GameObject("[03_Center_Bridge]").transform;
            var grpStation2     = new GameObject("[04_Station2_Furnace]").transform;
            var grpSideFg       = new GameObject("[05_Side_And_Foreground]").transform;
            grpArchLight.SetParent(room.transform, false);
            grpStation1.SetParent(room.transform, false);
            grpCenterBridge.SetParent(room.transform, false);
            grpStation2.SetParent(room.transform, false);
            grpSideFg.SetParent(room.transform, false);

            // =========================================================================
            // EXACT 1:1 TOP-DOWN BLUEPRINT FLOORPLAN
            // West Wing: Phòng Nghỉ #07 (X: -10.4..-6.4, Z: -3.2..+0.8)
            // Main Hall: X: -6.4..+4.6, Z: -3.2..+4.4 + South Bay X: -2.8..+4.6, Z: -6.2..-3.2
            // East-North: Kho Lưu Trữ Archive (X: +4.6..+9.4, Z: -0.6..+3.4)
            // East-South: Cầu Thang Lên Nhà (X: +4.6..+10.6, Z: -2.6..-0.6, climbing +X!)
            // =========================================================================
            // 1. Floors
            MakeBox("Floor_Dorm", grpArchLight, new Vector3(-8.40f, -0.25f, -1.20f), new Vector3(4.2f, 0.5f, 4.2f), matConcreteDark);
            MakeBox("Floor_MainUpper", grpArchLight, new Vector3(-0.90f, -0.25f, 0.60f), new Vector3(11.2f, 0.5f, 7.8f), matConcreteFloor);
            MakeBox("Floor_MainSouthBay", grpArchLight, new Vector3(0.90f, -0.25f, -4.70f), new Vector3(7.6f, 0.5f, 3.2f), matConcreteFloor);
            MakeBox("Floor_Archive", grpArchLight, new Vector3(7.00f, -0.25f, 1.40f), new Vector3(5.0f, 0.5f, 4.2f), matConcreteDark);
            MakeBox("Floor_StairsBase", grpArchLight, new Vector3(7.60f, -0.25f, -1.60f), new Vector3(6.2f, 0.5f, 2.2f), matConcreteDark);

            var ceilingGroup = new GameObject("Ceiling_Group").transform;
            ceilingGroup.SetParent(grpArchLight, false);
            // Trần xưởng ngầm chuẩn thực tế cao đúng 2.50m so với mặt sàn (bounds.min.y = 2.500m)
            MakeBox("Ceiling_Main", ceilingGroup, new Vector3(0.0f, 2.70f, -0.8f), new Vector3(21.6f, 0.40f, 11.4f), matCeiling);
            // Heavy Matte Dark Steel Ceiling Structural I-Beams running North-South aligned with pillars (exact match to concept art!)
            var matCeilingBeam = MakeMat(new Color(0.16f, 0.17f, 0.18f), 0.28f, 0.58f);
            MakeBoxNoCol("Ceiling_IBeam_Center", ceilingGroup, new Vector3(-1.82f, 2.41f, 0.60f), new Vector3(0.24f, 0.18f, 7.60f), matCeilingBeam);
            MakeBoxNoCol("Ceiling_IBeam_West", ceilingGroup, new Vector3(-6.08f, 2.41f, 0.60f), new Vector3(0.22f, 0.18f, 7.60f), matCeilingBeam);
            MakeBoxNoCol("Ceiling_IBeam_CrossN", ceilingGroup, new Vector3(-0.90f, 2.44f, 0.60f), new Vector3(10.8f, 0.12f, 0.18f), matCeilingBeam);

            // 2. Perimeter Concrete Walls (Exact 2.50m height, Doorways 2.05m tall x 0.95m wide!)
            // --- Phòng Nghỉ #07 (West Wing: X -10.4..-6.4, Z -3.2..+0.8) ---
            MakeBox("Wall_Dorm_West", grpArchLight, new Vector3(-10.45f, 1.25f, -1.20f), new Vector3(0.32f, 2.50f, 4.3f), matConcreteWall);
            MakeBox("Wall_Dorm_North", grpArchLight, new Vector3(-8.40f, 1.25f, 0.85f), new Vector3(4.3f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Wall_Dorm_South", grpArchLight, new Vector3(-8.40f, 1.25f, -3.25f), new Vector3(4.3f, 2.50f, 0.32f), matConcreteWall);
            // Dorm East Divider Wall at X = -6.40 with Doorway 0.95m wide x 2.05m tall at Z = -1.55 (opening Z -2.025..-1.075)
            MakeBox("Wall_Dorm_EastS", grpArchLight, new Vector3(-6.40f, 1.25f, -2.6375f), new Vector3(0.28f, 2.50f, 1.225f), matConcreteWall);
            MakeBox("Wall_Dorm_EastN", grpArchLight, new Vector3(-6.40f, 1.25f, 1.6875f), new Vector3(0.28f, 2.50f, 5.525f), matConcreteWall);
            MakeBox("Wall_Dorm_DoorLintel", grpArchLight, new Vector3(-6.40f, 2.275f, -1.55f), new Vector3(0.28f, 0.45f, 0.99f), matConcreteWall);
            var dormDoorLeaf = MakeBoxNoCol("Dorm_OpenDoorLeaf", grpArchLight, new Vector3(-6.62f, 1.025f, -2.42f), new Vector3(0.95f, 2.05f, 0.06f), matOak);
            dormDoorLeaf.transform.localRotation = Quaternion.Euler(0f, 82f, 0f);
            // Industrial dark steel Dorm doorway frame (0.95m wide x 2.05m tall)
            var matDormFrame = MakeMat(new Color(0.24f, 0.25f, 0.26f), 0.32f, 0.55f);
            MakeBoxNoCol("Dorm_DoorGlowL", grpArchLight, new Vector3(-6.24f, 1.025f, -2.025f), new Vector3(0.06f, 2.05f, 0.06f), matDormFrame);
            MakeBoxNoCol("Dorm_DoorGlowR", grpArchLight, new Vector3(-6.24f, 1.025f, -1.075f), new Vector3(0.06f, 2.05f, 0.06f), matDormFrame);
            MakeBoxNoCol("Dorm_DoorGlowTop", grpArchLight, new Vector3(-6.24f, 2.075f, -1.55f), new Vector3(0.06f, 0.06f, 1.01f), matDormFrame);
            CreatePointLight("DormDoorWarmGlow", grpArchLight, new Vector3(-6.85f, 1.80f, -1.55f), new Color(0.84f, 0.88f, 0.90f), 3.6f, 1.1f, LightmapBakeType.Baked);

            // --- Main Hall North & South Stepped Walls (2.50m ceiling height) ---
            MakeBox("Wall_Main_North", grpArchLight, new Vector3(-0.90f, 1.25f, 4.45f), new Vector3(11.3f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Wall_Main_SouthWest", grpArchLight, new Vector3(-4.60f, 1.25f, -3.25f), new Vector3(3.8f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Wall_Delivery_West", grpArchLight, new Vector3(-2.85f, 1.25f, -4.75f), new Vector3(0.32f, 2.50f, 3.2f), matConcreteWall);
            MakeBox("Wall_Main_SouthFinish", grpArchLight, new Vector3(0.90f, 1.25f, -6.25f), new Vector3(7.8f, 2.50f, 0.32f), matConcreteWall);

            // --- Main Hall East Wall at X = +4.60 with Archive Door (0.95m x 2.05m at Z=+0.95) & Pass-Through Opening for Delivery Hatch (Z=-1.55)! ---
            MakeBox("Wall_East_NorthSeg", grpArchLight, new Vector3(4.60f, 1.25f, 2.9375f), new Vector3(0.30f, 2.50f, 3.025f), matConcreteWall);
            MakeBox("Wall_East_ArchiveHeader", grpArchLight, new Vector3(4.60f, 2.275f, 0.95f), new Vector3(0.30f, 0.45f, 0.98f), matConcreteWall);
            MakeBox("Wall_East_NorthOfHatch", grpArchLight, new Vector3(4.60f, 1.25f, -0.3525f), new Vector3(0.30f, 2.50f, 1.655f), matConcreteWall);
            MakeBox("Wall_East_SouthOfHatch", grpArchLight, new Vector3(4.60f, 1.25f, -4.085f), new Vector3(0.30f, 2.50f, 4.33f), matConcreteWall);
            MakeBox("Wall_East_BelowHatch", grpArchLight, new Vector3(4.60f, 0.45f, -1.55f), new Vector3(0.30f, 0.90f, 0.76f), matConcreteWall);
            MakeBox("Wall_East_AboveHatch", grpArchLight, new Vector3(4.60f, 2.05f, -1.55f), new Vector3(0.30f, 0.90f, 0.76f), matConcreteWall);

            // --- Archive Room Outer Walls (2.50m tall, Staircase Doorway 0.95m x 2.05m at X=+5.55, Z=-0.60!) ---
            MakeBox("Wall_Archive_North", grpArchLight, new Vector3(7.00f, 1.25f, 3.45f), new Vector3(5.0f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Wall_Archive_East", grpArchLight, new Vector3(9.45f, 1.25f, 1.40f), new Vector3(0.32f, 2.50f, 4.3f), matConcreteWall);
            MakeBox("Wall_Archive_SouthL", grpArchLight, new Vector3(4.8375f, 1.25f, -0.60f), new Vector3(0.475f, 2.50f, 0.28f), matConcreteWall);
            MakeBox("Wall_Archive_SouthR", grpArchLight, new Vector3(7.7375f, 1.25f, -0.60f), new Vector3(3.425f, 2.50f, 0.28f), matConcreteWall);
            MakeBox("Wall_Archive_StairsHeader", grpArchLight, new Vector3(5.55f, 2.275f, -0.60f), new Vector3(0.98f, 0.45f, 0.28f), matConcreteWall);

            // --- Staircase Up to Mansion (East-South: X +4.6..+10.6, Z -2.6..-0.6, landing at X 4.7..6.2 then 12 steps climbing EAST +X!) ---
            var stairsUpRoot = new GameObject("Stairwell_UpToMansion").transform;
            stairsUpRoot.SetParent(grpArchLight, false);
            MakeBox("Stairwell_WallS", stairsUpRoot, new Vector3(7.60f, 1.25f, -2.60f), new Vector3(6.2f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Stairwell_WallE", stairsUpRoot, new Vector3(10.65f, 1.65f, -1.60f), new Vector3(0.32f, 3.30f, 2.3f), matConcreteWall);
            MakeBoxNoCol("Stairwell_Handrail", stairsUpRoot, new Vector3(8.15f, 1.85f, -0.82f), new Vector3(4.0f, 0.06f, 0.06f), matSteel);
            for (int si = 0; si < 12; si++)
            {
                float sx = 6.35f + si * 0.34f;
                float sy = 0.14f + si * 0.25f;
                MakeBox($"StairStep_{si}", stairsUpRoot, new Vector3(sx, sy, -1.60f), new Vector3(0.36f, 0.25f, 1.72f), matConcreteDark);
            }

            // Weathered Dark Industrial Steel Door Frame on Archive Door
            var matDoorIronFrame = MakeMat(new Color(0.18f, 0.19f, 0.20f), 0.34f, 0.62f);
            var matRedGlow = MakeMat(new Color(0.75f, 0.16f, 0.12f), 0.7f, 0f, new Color(0.85f, 0.14f, 0.10f) * 1.4f);
            MakeBoxNoCol("Archive_DoorRedGlowL", grpArchLight, new Vector3(4.42f, 1.025f, 0.475f), new Vector3(0.06f, 2.05f, 0.06f), matDoorIronFrame);
            MakeBoxNoCol("Archive_DoorRedGlowR", grpArchLight, new Vector3(4.42f, 1.025f, 1.425f), new Vector3(0.06f, 2.05f, 0.06f), matDoorIronFrame);
            MakeBoxNoCol("Archive_DoorRedGlowTop", grpArchLight, new Vector3(4.42f, 2.06f, 0.95f), new Vector3(0.06f, 0.06f, 1.01f), matDoorIronFrame);
            MakeBoxNoCol("Archive_DoorLockLED", grpArchLight, new Vector3(4.40f, 2.13f, 0.95f), new Vector3(0.03f, 0.03f, 0.08f), matRedGlow);
            CreatePointLight("ArchiveDoorRedLight", grpArchLight, new Vector3(4.15f, 2.05f, 0.95f), new Color(0.90f, 0.22f, 0.16f), 1.6f, 0.55f, LightmapBakeType.Baked);

            var stairsDoorHolder = new GameObject("Door_StairsToMansion").transform;
            stairsDoorHolder.SetParent(grpArchLight, false);
            stairsDoorHolder.position = new Vector3(5.55f, 0f, -0.58f);
            stairsDoorHolder.rotation = Quaternion.identity; // Faces North (+Z) cleanly inside Archive!
            var stairsDoorMesh = SpawnGlb("Assets/Art/Models/SM_Door_Corridor.glb", stairsDoorHolder, Vector3.zero, 2.05f, Quaternion.identity);
            FitObjectToExactBounds(stairsDoorMesh, 0.95f, 2.05f, 0.14f, 0f);
            MakeBoxNoCol("StairsDoorRedGlowL", stairsDoorHolder, new Vector3(-0.475f, 1.025f, 0.12f), new Vector3(0.04f, 2.05f, 0.04f), matRedGlow);
            MakeBoxNoCol("StairsDoorRedGlowR", stairsDoorHolder, new Vector3(0.475f, 1.025f, 0.12f), new Vector3(0.04f, 2.05f, 0.04f), matRedGlow);
            MakeBoxNoCol("StairsDoorRedGlowTop", stairsDoorHolder, new Vector3(0f, 2.06f, 0.12f), new Vector3(0.99f, 0.04f, 0.04f), matRedGlow);
            CreatePointLight("StairsDoorRedLight", grpArchLight, new Vector3(5.55f, 1.95f, -0.05f), new Color(0.96f, 0.18f, 0.14f), 3.4f, 1.8f, LightmapBakeType.Baked);
            var stairsSign = CreateSign(grpArchLight, new Vector3(5.55f, 2.24f, -0.42f), "CẦU THANG LÊN NHÀ (KHÓA)", 0.009f);
            stairsSign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            stairsSign.color = new Color(0.96f, 0.34f, 0.28f);

            // 3. Clean Single-Line Weathered Yellow Safety Floor Markings (matching concept art!)
            var safetyLinesRoot = new GameObject("YellowSafetyLines").transform;
            safetyLinesRoot.SetParent(grpArchLight, false);
            var matHazardStripe = CreateHazardStripeMat();
            var matYellowFloorLine = MakeMat(new Color(0.68f, 0.56f, 0.20f), 0.12f, 0f);
            // Left Foreground / Station 1 L-line (separating left foreground crates from center walkway)
            MakeBoxNoCol("SafetyLine_LeftFG_N", safetyLinesRoot, new Vector3(-4.65f, 0.004f, 1.62f), new Vector3(2.90f, 0.004f, 0.062f), matYellowFloorLine);
            MakeBoxNoCol("SafetyLine_LeftFG_E", safetyLinesRoot, new Vector3(-3.20f, 0.004f, 0.92f), new Vector3(0.062f, 0.004f, 1.46f), matYellowFloorLine);
            // Station 2 & Furnace Single Clean Yellow Perimeter Line (Z=2.02 + divider returning to North wall beside pallet)
            MakeBoxNoCol("SafetyLine_Station2_S", safetyLinesRoot, new Vector3(1.52f, 0.004f, 2.02f), new Vector3(5.65f, 0.004f, 0.062f), matYellowFloorLine);
            MakeBoxNoCol("SafetyLine_Station2_W", safetyLinesRoot, new Vector3(-0.12f, 0.004f, 3.12f), new Vector3(0.062f, 0.004f, 2.24f), matYellowFloorLine);
            void AddFloorZoneFrame(string fname, float cx, float cz, float w, float d)
            {
                float t = 0.11f;
                MakeBoxNoCol(fname + "_N", safetyLinesRoot, new Vector3(cx, 0.005f, cz + d * 0.5f), new Vector3(w, 0.006f, t), matHazardStripe);
                MakeBoxNoCol(fname + "_S", safetyLinesRoot, new Vector3(cx, 0.005f, cz - d * 0.5f), new Vector3(w, 0.006f, t), matHazardStripe);
                MakeBoxNoCol(fname + "_W", safetyLinesRoot, new Vector3(cx - w * 0.5f, 0.005f, cz), new Vector3(t, 0.006f, d), matHazardStripe);
                MakeBoxNoCol(fname + "_E", safetyLinesRoot, new Vector3(cx + w * 0.5f, 0.005f, cz), new Vector3(t, 0.006f, d), matHazardStripe);
            }
            AddFloorZoneFrame("HazardZone_Stations3to6", -0.42f, -4.65f, 4.65f, 2.25f);

            // 5. Continuous Overhead HVAC Air Ducts (SM_St1_AirDuct.glb) & Wall Electrical Conduits (SM_Wall_Conduit.glb) along North & Side Walls!
            var hvacRoot = new GameObject("Overhead_HVAC_DuctRun").transform;
            hvacRoot.SetParent(grpArchLight, false);
            float[] ductXs = { -4.60f, -1.65f, 1.25f, 3.20f };
            float[] ductLens = { 3.10f, 3.00f, 3.00f, 2.40f };
            for (int di = 0; di < ductXs.Length; di++)
            {
                var dObj = SpawnGlb("Assets/Art/Models/SM_St1_AirDuct.glb", hvacRoot, new Vector3(ductXs[di], 2.24f, 4.10f), ductLens[di], Quaternion.identity);
                dObj.name = $"HVAC_AirDuct_{di:00}";
                dObj.transform.localScale = new Vector3(dObj.transform.localScale.x, dObj.transform.localScale.y * 0.55f, dObj.transform.localScale.z * 0.55f);
            }
            // Real exposed wall conduits along North & East walls (SM_Wall_Conduit.glb — zero Cube conduits!)
            var condN1 = SpawnGlb("Assets/Art/Models/SM_Wall_Conduit.glb", grpArchLight, new Vector3(-2.10f, 0.72f, 4.24f), 1.65f, Quaternion.Euler(0f, 180f, 0f));
            condN1.name = "WallConduit_NorthCenter";
            var condN2 = SpawnGlb("Assets/Art/Models/SM_Wall_Conduit.glb", grpArchLight, new Vector3(1.90f, 0.72f, 4.24f), 1.65f, Quaternion.Euler(0f, 180f, 0f));
            condN2.name = "WallConduit_NorthEast";
            var condE = SpawnGlb("Assets/Art/Models/SM_Wall_Conduit.glb", grpArchLight, new Vector3(4.38f, 0.72f, 3.15f), 1.65f, Quaternion.Euler(0f, -90f, 0f));
            condE.name = "WallConduit_EastWall";
            var eastPipe = SpawnGlb("Assets/Art/Models/SM_Pipe_Run.glb", grpArchLight, new Vector3(4.32f, 2.28f, 2.40f), 3.40f, Quaternion.identity);
            eastPipe.name = "WallPipe_East_Run";

            // 6. Hanging Linear Fluorescents & Caged Ceiling Lamps mounted cleanly under 2.50m ceiling
            var lightsList = new List<Light>();
            Vector3[] lightSpots = {
                new Vector3(-0.42f, 2.36f, -4.55f), // Over 2 merged Finishing Tables (St 3-4 & St 5-6)
                new Vector3(7.00f, 2.36f, 1.40f),   // Inside Archive
                new Vector3(-8.40f, 2.36f, -1.20f), // Inside Dorm #07
                new Vector3(3.45f, 2.36f, -1.55f)   // Over Delivery Hatch (East wall Z=-1.55)
            };
            for (int li = 0; li < lightSpots.Length; li++)
            {
                SpawnGlb("Assets/Art/Models/SM_Tube_Fixture.glb", grpArchLight, lightSpots[li] + Vector3.up * 0.04f, 1.84f, Quaternion.identity);
                var lGo = new GameObject($"Fluorescent_{li}");
                lGo.transform.SetParent(grpArchLight, false);
                lGo.transform.position = lightSpots[li] + Vector3.down * 0.22f;
                var lt = lGo.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.lightmapBakeType = LightmapBakeType.Mixed;
                lt.color = new Color(0.94f, 0.92f, 0.84f);
                lt.range = 9.5f;
                lt.intensity = 4.2f;
                lt.shadows = LightShadows.Soft;
                lt.shadowStrength = 0.55f;
                lightsList.Add(lt);
            }
            // Small Caged Industrial Ceiling Lamps flush under 2.50m concrete ceiling (dark cast-iron + subtle warm-white glow!)
            var matCageIron = MakeMat(new Color(0.18f, 0.19f, 0.20f), 0.35f, 0.65f);
            foreach (float cx in new[] { -4.40f, 0.92f })
            {
                var cageLamp = SpawnGlb("Assets/Models/CC0/wall_lamp.glb", grpArchLight, new Vector3(cx, 2.43f, 0.60f), 0.18f, Quaternion.Euler(180f, 0f, 0f));
                cageLamp.name = $"Ceiling_CagedLamp_{cx:F1}";
                foreach (var r in cageLamp.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = matCageIron;
                CreatePointLight($"CeilingCagedGlow_{cx:F1}", grpArchLight, new Vector3(cx, 2.30f, 0.60f), new Color(0.92f, 0.94f, 0.90f), 5.5f, 1.4f, LightmapBakeType.Baked);
            }
            CreateAmbientDustMotes("FluorescentDustMotes", grpArchLight, new Vector3(-0.5f, 2.35f, 0.2f), new Vector3(5.0f, 0.9f, 3.5f), new Color(0.76f, 0.92f, 0.80f, 0.22f), 24);

            // Adaptive Probe Volume (APV) covering the entire Workshop, Archive & Sub-Basement for dynamic GI bounce
            var apvGo = new GameObject("AdaptiveProbeVolume_Workshop");
            apvGo.transform.SetParent(grpArchLight, false);
            apvGo.transform.position = new Vector3(0.5f, -0.8f, 2.0f);
            var apv = apvGo.AddComponent<ProbeVolume>();
            apv.mode = ProbeVolume.Mode.Local;
            apv.size = new Vector3(22f, 12f, 22f);

            // Room Reflection Probe (gives steel, brass, and wet floors subtle interior specular highlights)
            var probeGo = new GameObject("WorkshopReflectionProbe");
            probeGo.transform.SetParent(grpArchLight, false);
            probeGo.transform.position = new Vector3(0f, 1.75f, 1.2f);
            var rp = probeGo.AddComponent<ReflectionProbe>();
            rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            rp.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            rp.boxProjection = true;
            rp.size = new Vector3(18f, 4.2f, 18f);
            rp.intensity = 1.15f;
            rp.resolution = 128;

            // Zone Accent & Fill Lights (Baked — keeps realtime light budget strictly for active desk lamps & dynamic objects!)
            CreatePointLight("DormWarmLight", grpArchLight, new Vector3(-8.4f, 2.30f, -1.2f), new Color(1.0f, 0.72f, 0.36f), 6.5f, 3.0f, LightmapBakeType.Baked);
            CreatePointLight("CorridorObsLight", grpArchLight, new Vector3(7.0f, 2.00f, 1.4f), new Color(0.45f, 0.72f, 0.76f), 7.5f, 3.0f, LightmapBakeType.Baked);
            CreatePointLight("DeliveryAccentLight", grpArchLight, new Vector3(3.65f, 2.25f, -1.55f), new Color(0.96f, 0.68f, 0.36f), 6.2f, 2.8f, LightmapBakeType.Baked);
            CreatePointLight("SouthAisleFill", grpArchLight, new Vector3(1.3f, 2.60f, -2.2f), new Color(0.55f, 0.68f, 0.66f), 9.0f, 1.8f, LightmapBakeType.Baked);

            // Locked Archive Door (East Wall at X=4.56, Z=+0.95 — exact 0.95m wide x 2.05m tall!)
            var corridorDoor = SpawnStation("Door_LockedCorridor", grpArchLight, new Vector3(4.56f, 0f, 0.95f), StationKind.LockedCorridorDoor, "", new Vector3(0.4f, 2.05f, 0.95f));
            corridorDoor.transform.localRotation = Quaternion.identity;
            var doorLeaf = new GameObject("DoorLeaf");
            doorLeaf.transform.SetParent(corridorDoor.transform, false);
            doorLeaf.transform.localPosition = new Vector3(-0.475f, 0f, 0f);
            var doorCol = doorLeaf.AddComponent<BoxCollider>();
            doorCol.center = new Vector3(0.475f, 1.025f, 0f);
            doorCol.size = new Vector3(0.95f, 2.05f, 0.16f);
            var archiveDoorMesh = SpawnGlb("Assets/Art/Models/SM_Door_Corridor.glb", doorLeaf.transform, new Vector3(0.475f, 0f, 0f), 2.05f, Quaternion.identity);
            FitObjectToExactBounds(archiveDoorMesh, 0.95f, 2.05f, 0.14f, 0f);
            // Rotate entire door assembly -90° Y AFTER exact axis-aligned fitting so width=0.95m lies along Z cleanly!
            corridorDoor.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);

            // Basement Hatch (kept hidden on floor so user can decorate freely, while preserving Day 7 Ending B reference)
            var hatchSt = SpawnStation("Hatch_Basement", grpArchLight, new Vector3(3.55f, 0f, -0.65f), StationKind.BasementHatch, "HẦM TẦNG DƯỚI", new Vector3(1.2f, 0.4f, 1.2f));
            var hatchLid = new GameObject("HatchLid");
            hatchLid.transform.SetParent(hatchSt.transform, false);
            SpawnGlb("Assets/Art/Models/SM_Hatch_Basement.glb", hatchLid.transform, Vector3.zero, 1.12f, Quaternion.identity);
            hatchSt.gameObject.SetActive(false);

            // PHÒNG NGHỈ #07 (West Wing X: -10.4..-6.4, Z: -3.2..+0.8): 2-Tier Bunk Bed, Wooden Stool, Olive-Green Military Trunk!
            var bunkSt = SpawnStation("Station_SleepBunk", grpArchLight, new Vector3(-9.55f, 0f, -1.20f), StationKind.SleepBunk, "GIƯỜNG TẦNG #07 [F]", new Vector3(1.4f, 2.1f, 2.3f));
            BuildBunkBed2Tier(bunkSt.transform, matSteel, matBed, matPaper);
            var stool = new GameObject("Dorm_WoodenStool").transform;
            stool.SetParent(grpArchLight, false);
            stool.position = new Vector3(-7.20f, 0f, 0.15f);
            MakeBox("StoolTop", stool, new Vector3(0f, 0.48f, 0f), new Vector3(0.42f, 0.06f, 0.42f), matOak);
            foreach (var lx in new[] { -0.15f, 0.15f })
                foreach (var lz in new[] { -0.15f, 0.15f })
                    MakeBoxNoCol("StoolLeg", stool, new Vector3(lx, 0.23f, lz), new Vector3(0.05f, 0.46f, 0.05f), matOak);
            var matMilitaryGreen = MakeMat(new Color(0.24f, 0.30f, 0.22f), 0.28f, 0.15f);
            MakeBox("Dorm_MilitaryTrunk", grpArchLight, new Vector3(-7.45f, 0.28f, -2.65f), new Vector3(1.18f, 0.56f, 0.54f), matMilitaryGreen);
            MakeBoxNoCol("Dorm_TrunkLidRim", grpArchLight, new Vector3(-7.45f, 0.54f, -2.65f), new Vector3(1.22f, 0.05f, 0.58f), matSteel);
            SpawnGlb("Assets/Art/Models/SM_Intercom_Speaker.glb", grpArchLight, new Vector3(-8.20f, 2.02f, 0.62f), 0.36f, Quaternion.Euler(0f, 180f, 0f));

            // Dorm Environmental Props ("NGÀY LÀM VIỆC 01." + folded uniform + #04 ID card)
            var dormWallSign = CreateSign(grpArchLight, new Vector3(-10.25f, 1.85f, -1.2f), "NGÀY LÀM VIỆC 01.", 0.015f);
            dormWallSign.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            dormWallSign.color = new Color(0.847f, 0.804f, 0.706f);
            SpawnGlb("Assets/Art/Models/SM_Uniform_Folded.glb", grpArchLight, new Vector3(-7.45f, 0.58f, -2.65f), 0.34f, Quaternion.Euler(0f, 90f, 0f));
            SpawnGlb("Assets/Art/Models/SM_IDCard_04.glb", grpArchLight, new Vector3(-7.20f, 0.52f, 0.15f), 0.11f, Quaternion.Euler(0f, 22f, 0f));

            // Archive Plaque above East Red Door (X=4.40, Z=+0.95) & Observation Window
            var archivePlaque = CreateSign(grpArchLight, new Vector3(4.40f, 2.32f, 0.95f), "KHO LƯU TRỮ (ARCHIVE)", 0.011f);
            archivePlaque.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            archivePlaque.color = new Color(0.95f, 0.38f, 0.32f);
            SpawnGlb("Assets/Art/Models/SM_Noah_ObsWindow.glb", grpArchLight, new Vector3(9.26f, 0.90f, 1.40f), 1.60f, Quaternion.identity);

            // Real URP DecalProjector grime & wear stains on Workbench, Kiln plinth, Floor & Walls
            SpawnGrimeDecals(grpArchLight);

            // Linh's Memory Leaking Props (Art Bible v2.0 Section 3 & 4)
            var linhPainting = new GameObject("LinhPaintingProp");
            linhPainting.transform.SetParent(grpArchLight, false);
            linhPainting.transform.position = new Vector3(-7.92f, 1.05f, 1.2f);
            SpawnGlb("Assets/Art/Models/SM_Linh_Painting.glb", linhPainting.transform, Vector3.zero, 1.24f, Quaternion.Euler(0f, 180f, 0f));
            var linhLtGo = new GameObject("LinhMemoryLight");
            linhLtGo.transform.SetParent(grpArchLight, false);
            linhLtGo.transform.position = new Vector3(-7.1f, 2.2f, 1.2f);
            var linhLt = linhLtGo.AddComponent<Light>();
            linhLt.type = LightType.Point;
            linhLt.color = new Color(0.949f, 0.851f, 0.553f); // #F2D98D Afternoon Sunlight
            linhLt.range = 6.5f;
            linhLt.intensity = 1.6f;

            var flowerProp = new GameObject("MemoryFlowerProp");
            flowerProp.transform.SetParent(grpArchLight, false);
            flowerProp.transform.position = new Vector3(-7.65f, 0.0f, 0.90f);
            SpawnGlb("Assets/Art/Models/SM_Memory_Flower.glb", flowerProp.transform, Vector3.zero, 0.34f, Quaternion.identity);

            // Dorm & Archive Wall Details (Corkboard & Bunker Clock)
            SpawnGlb("Assets/Art/Models/SM_Wall_PosterBoard.glb", grpArchLight, new Vector3(9.26f, 1.50f, 1.65f), 1.15f, Quaternion.Euler(0f, -90f, 0f));
            SpawnGlb("Assets/Art/Models/SM_Wall_Clock.glb", grpArchLight, new Vector3(-0.42f, 2.35f, -6.05f), 0.48f, Quaternion.identity);

            // =========================================================================
            // [02_Station1_Woodworking] — Far-Left Corner Crates (3 stacked 2-tier) + Wood Pallet & Slatted Crate
            // =========================================================================
            var nwPillar = SpawnGlb("Assets/Art/Models/SM_Concrete_Pillar.glb", grpStation1, new Vector3(-6.08f, 0f, 4.10f), 2.50f, Quaternion.identity);
            nwPillar.name = "St1_CornerPillarNW";
            FitObjectToExactBounds(nwPillar, 0.36f, 2.50f, 0.36f, 0f);
            ApplyMaterialToAllSlots(nwPillar, matConcreteWall);

            var crateA = SpawnGlb("Assets/Art/Models/SM_St1_CornerCrate.fbx", grpStation1, new Vector3(-5.60f, 0f, 3.86f), 0.78f, Quaternion.Euler(0f, 3f, 0f));
            crateA.name = "Prop_St1_CrateStackA";
            FitObjectUniformAndGround(crateA, 0.78f, 0f, useHeightOnly: false);
            float crateATopY = GetVisualTopY(crateA, 0.56f);

            var crateC = SpawnGlb("Assets/Art/Models/SM_St1_CornerCrate.fbx", grpStation1, new Vector3(-4.88f, 0f, 3.76f), 0.76f, Quaternion.Euler(0f, -5f, 0f));
            crateC.name = "Prop_St1_CrateStackC";
            FitObjectUniformAndGround(crateC, 0.76f, 0f, useHeightOnly: false);

            var crateB = SpawnGlb("Assets/Art/Models/SM_St1_CornerCrate.fbx", grpStation1, new Vector3(-5.52f, crateATopY, 3.84f), 0.74f, Quaternion.Euler(0f, 6f, 0f));
            crateB.name = "Prop_St1_CrateStackB";
            FitObjectUniformAndGround(crateB, 0.74f, crateATopY, useHeightOnly: false);

            var cornerCrateCol = MakeBox("Prop_St1_CrateStackCollider", grpStation1, new Vector3(-5.24f, 0.56f, 3.80f), new Vector3(1.44f, 1.14f, 0.80f), matConcreteDark);
            cornerCrateCol.GetComponent<Renderer>().enabled = false;

            var supplyLightGo = new GameObject("SupplyBayLight");
            supplyLightGo.transform.SetParent(grpArchLight, false);
            supplyLightGo.transform.position = new Vector3(-0.6f, 2.38f, 3.0f);
            var slt = supplyLightGo.AddComponent<Light>();
            slt.type = LightType.Point; slt.lightmapBakeType = LightmapBakeType.Baked; slt.color = new Color(0.78f, 0.88f, 0.80f); slt.range = 8.5f; slt.intensity = 2.4f;

            // Zone A Supply_Wood: Low Wood Pallet (bounds.min.y=0) + Open Slatted Crate (0.40m) + 12 Upright Cedar Planks!
            var woodSt = SpawnStation("Supply_Wood", grpStation1, new Vector3(-5.48f, 0f, 2.78f), StationKind.SupplyWood, "GỖ CEDAR [E]", new Vector3(1.10f, 0.86f, 0.94f));
            var st1Pallet = SpawnGlb("Assets/Art/Models/SM_St1_WoodPallet.fbx", woodSt.transform, Vector3.zero, 1.08f, Quaternion.Euler(0f, 90f, 0f));
            FitObjectUniformAndGround(st1Pallet, 1.08f, 0f, useHeightOnly: false);
            float palletTopY = GetVisualTopY(st1Pallet, 0.14f);
            var st1CrateGo = SpawnGlb("Assets/Art/Models/SM_St1_SlattedCrate.fbx", woodSt.transform, new Vector3(0f, palletTopY, 0f), 0.72f, Quaternion.identity);
            FitObjectUniformAndGround(st1CrateGo, 0.40f, palletTopY, useHeightOnly: true);
            var woodStackRoot = new GameObject("CedarBilletStack").transform;
            woodStackRoot.SetParent(woodSt.transform, false);
            woodStackRoot.localPosition = new Vector3(0f, palletTopY + 0.04f, 0f);
            Vector3[] plankOffsets = {
                new Vector3(-0.22f, 0f, -0.07f), new Vector3(-0.14f, 0f,  0.02f), new Vector3(-0.06f, 0f, -0.05f),
                new Vector3( 0.02f, 0f,  0.03f), new Vector3( 0.10f, 0f, -0.04f), new Vector3( 0.18f, 0f,  0.02f),
                new Vector3(-0.17f, 0f,  0.08f), new Vector3(-0.02f, 0f,  0.09f), new Vector3( 0.13f, 0f,  0.08f),
                new Vector3(-0.10f, 0f, -0.10f), new Vector3( 0.07f, 0f, -0.09f), new Vector3( 0.21f, 0f, -0.03f)
            };
            for (int pi = 0; pi < plankOffsets.Length; pi++)
            {
                float leanX = -8f + Mathf.Sin(pi * 2.3f) * 7f;
                float leanZ = 15f + Mathf.Cos(pi * 1.9f) * 9f;
                float yaw = Mathf.Sin(pi * 3.7f) * 24f;
                var pl = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", woodStackRoot, plankOffsets[pi], 0.62f, Quaternion.Euler(leanX, yaw, leanZ));
                pl.name = $"CedarPlank_{pi}";
            }

            // =========================================================================
            // [03_Center_Bridge] — Central Concrete Pillar (X=-1.82) + Multi-Tier Wood Shelf beside Pillar (Pencil Trays)
            // + Wall Clipboard + Iron Drum + 3 Upright Leaning Burlap Sacks + Small Wood Pallet (Blue Jerrycan + White Clay Bucket)
            // =========================================================================
            var centerPillar = SpawnGlb("Assets/Art/Models/SM_Concrete_Pillar.glb", grpCenterBridge, new Vector3(-1.82f, 0f, 4.10f), 2.50f, Quaternion.identity);
            centerPillar.name = "CenterBridge_ConcretePillar";
            FitObjectToExactBounds(centerPillar, 0.38f, 2.50f, 0.38f, 0f);
            ApplyMaterialToAllSlots(centerPillar, matConcreteWall);

            // Multi-tier dark weathered wood shelf mounted cleanly on the wall right beside the center concrete pillar!
            var bridgeShelf = SpawnCleanShelf("CenterBridge_TrayShelf", grpCenterBridge, new Vector3(-1.38f, 1.18f, 4.14f), 0.46f, 0.66f, 0.24f, Quaternion.Euler(0f, 180f, 0f), matOak, out float bridgeShelfY1, out float bridgeShelfY2);
            var bridgeTray1 = SpawnGlb("Assets/Art/Models/SM_St2_LeadBakingTray.glb", bridgeShelf.transform, Vector3.zero, 0.34f, Quaternion.identity);
            bridgeTray1.name = "BridgeShelf_GrooveTray_Lower";
            bridgeTray1.transform.position = new Vector3(-1.38f, bridgeShelfY1, 4.14f);
            FitObjectUniformAndGround(bridgeTray1, 0.34f, bridgeShelfY1, useHeightOnly: false);
            var bridgeTray2 = SpawnGlb("Assets/Art/Models/SM_St2_LeadBakingTray.glb", bridgeShelf.transform, Vector3.zero, 0.34f, Quaternion.Euler(0f, 6f, 0f));
            bridgeTray2.name = "BridgeShelf_GrooveTray_Upper";
            bridgeTray2.transform.position = new Vector3(-1.38f, bridgeShelfY2, 4.14f);
            FitObjectUniformAndGround(bridgeTray2, 0.34f, bridgeShelfY2, useHeightOnly: false);
            for (int gi = 0; gi < 3; gi++)
            {
                var pSlot = SpawnGlb("Assets/Resources/Art/SM_Pencil_BaseGrooved.glb", bridgeShelf.transform, Vector3.zero, 0.20f, Quaternion.Euler(0f, 90f, 0f));
                pSlot.name = $"BridgeShelf_GroovedSlat_{gi}";
                pSlot.transform.position = new Vector3(-1.38f + (gi - 1) * 0.05f, bridgeShelfY2 + 0.02f, 4.14f);
                FitObjectUniformAndGround(pSlot, 0.20f, bridgeShelfY2 + 0.018f, useHeightOnly: false);
            }

            // Wall Clipboard (Real SM_Lore_ClipboardNote.glb) mounted at eye level right of the wood shelf!
            var wallClip = SpawnGlb("Assets/Art/Models/SM_Lore_ClipboardNote.glb", grpCenterBridge, new Vector3(-0.76f, 1.46f, 4.26f), 0.36f, Quaternion.Euler(90f, 180f, 0f));
            wallClip.name = "CenterBridge_WallClipboard";
            var fTm = CreateSign(grpCenterBridge, new Vector3(-0.76f, 1.64f, 4.212f),
                "TỶ LỆ & VÙNG NHIỆT\n" +
                "──────────────\n" +
                "4B/6B: 2-3 THAN : 1 SÉT\n" +
                " -> XANH LÁ (100-250°C)\n" +
                "HB:    1 THAN : 1 SÉT\n" +
                " -> VÀNG (250-400°C)\n" +
                "2H:    1 THAN : 2 SÉT\n" +
                " -> CAM (400-550°C)\n" +
                "──────────────\n" +
                "ẨM 35-75% | ĐỎ >550°C!",
                0.0024f);
            fTm.color = new Color(0.12f, 0.10f, 0.09f);
            fTm.gameObject.name = "FormulaChartText";

            // 1. Iron Drum against back wall at foot of Center Pillar (Supply_Graphite, bounds.min.y=0)
            var graphSt = SpawnStation("Supply_Graphite", grpCenterBridge, new Vector3(-1.34f, 0f, 3.78f), StationKind.SupplyGraphite, "THÙNG BỘT THAN CHÌ [E]", new Vector3(0.76f, 0.96f, 0.76f));
            graphSt.transform.localRotation = Quaternion.identity;
            var graphDrum = SpawnGlb("Assets/Art/Models/SM_Supply_GraphiteBarrel.glb", graphSt.transform, Vector3.zero, 0.88f, Quaternion.identity);
            FitObjectUniformAndGround(graphDrum, 0.88f, 0f, useHeightOnly: true);
            var graphScoopPivot = new GameObject("SupplyToolPivot").transform;
            graphScoopPivot.SetParent(graphSt.transform, false);
            graphScoopPivot.localPosition = new Vector3(0.06f, 0.78f, -0.06f);
            graphScoopPivot.localRotation = Quaternion.Euler(14f, 35f, -8f);
            SpawnGlb("Assets/Art/Models/SM_Tool_PowderScoop.glb", graphScoopPivot, Vector3.zero, 0.32f, Quaternion.identity);
            graphSt.AnimatedLeverOrHead = graphScoopPivot;
            graphSt.DustParticles = CreateDustEmitter(graphSt.transform);
            graphSt.DustParticles.transform.localPosition = new Vector3(0f, 0.82f, 0f);

            // 2. Three Tall Upright Tied Burlap Sacks leaning together in front of the Iron Drum (matching reference photo silhouette!)
            var sacksRoot = new GameObject("CenterBridge_BurlapSacks").transform;
            sacksRoot.SetParent(grpCenterBridge, false);
            GameObject PlaceBridgeSack(string sName, Vector3 worldXZ, float groundY, float targetX, float targetY, float targetZ, Vector3 rotEuler)
            {
                var sack = SpawnGlb("Assets/Art/Models/SM_St2_BurlapSack.glb", sacksRoot, new Vector3(worldXZ.x, groundY, worldXZ.z), targetY, Quaternion.Euler(rotEuler));
                sack.name = sName;
                FitObjectToExactBounds(sack, targetX, targetY, targetZ, groundY);
                return sack;
            }
            // Two plump standing upright sacks side-by-side leaning slightly inward + 3rd sack resting diagonally behind/on top!
            var sackA = PlaceBridgeSack("Prop_Bridge_BurlapSack_A", new Vector3(-1.58f, 0f, 3.16f), 0f, 0.42f, 0.62f, 0.38f, new Vector3(84f, 18f, -8f));
            var sackB = PlaceBridgeSack("Prop_Bridge_BurlapSack_B", new Vector3(-1.18f, 0f, 3.12f), 0f, 0.44f, 0.66f, 0.40f, new Vector3(82f, -20f, 6f));
            float sackTopY = Mathf.Min(GetVisualTopY(sackA, 0.62f), GetVisualTopY(sackB, 0.66f));
            PlaceBridgeSack("Prop_Bridge_BurlapSack_C", new Vector3(-1.36f, 0f, 3.38f), sackTopY - 0.14f, 0.56f, 0.30f, 0.42f, new Vector3(12f, -8f, 6f));

            // 3. Small Wood Pallet immediately right of the sacks holding Blue Jerrycan (Supply_Water) & White Clay Bucket (Supply_Clay)!
            var bridgePallet = SpawnGlb("Assets/Art/Models/SM_Wood_Pallet.glb", grpCenterBridge, new Vector3(-0.56f, 0f, 3.52f), 0.86f, Quaternion.identity);
            bridgePallet.name = "CenterBridge_SmallPallet";
            FitObjectToExactBounds(bridgePallet, 0.86f, 0.13f, 0.78f, 0f);
            float bridgePalletTopY = GetVisualTopY(bridgePallet, 0.13f);

            var waterSt = SpawnStation("Supply_Water", grpCenterBridge, new Vector3(-0.72f, 0f, 3.34f), StationKind.SupplyWater, "", new Vector3(0.50f, 0.68f, 0.50f));
            waterSt.transform.localRotation = Quaternion.identity;
            var jerrycan = SpawnGlb("Assets/Art/Models/SM_Supply_WaterJerrycan.glb", waterSt.transform, new Vector3(0f, bridgePalletTopY, 0f), 0.42f, Quaternion.Euler(0f, -22f, 0f));
            FitObjectUniformAndGround(jerrycan, 0.42f, bridgePalletTopY, useHeightOnly: true);
            jerrycan.name = "Prop_Supply_WaterJerrycan";
            var capAnim = jerrycan.AddComponent<WaterCanCapAnimator>();
            capAnim.InitializeIfNeeded();
            var ladlePivot = new GameObject("SupplyToolPivot").transform;
            ladlePivot.SetParent(waterSt.transform, false);
            ladlePivot.localPosition = new Vector3(0.06f, bridgePalletTopY + 0.44f, -0.04f);
            ladlePivot.localRotation = Quaternion.Euler(10f, 40f, -12f);
            waterSt.AnimatedLeverOrHead = ladlePivot;
            waterSt.DustParticles = CreateDustEmitter(waterSt.transform);
            waterSt.DustParticles.transform.localPosition = new Vector3(0f, bridgePalletTopY + 0.48f, 0f);

            // New White Clay Bucket + Clay-Stained Wooden Mixing Paddle unpacked cleanly from SM_Supply_ClayBucket.glb (ex-ThungDatSet.glb)!
            var claySt = SpawnStation("Supply_Clay", grpCenterBridge, new Vector3(-0.36f, 0f, 3.66f), StationKind.SupplyClay, "", new Vector3(0.58f, 0.82f, 0.58f));
            claySt.transform.localRotation = Quaternion.identity;
            var clayScoopPivot = new GameObject("SupplyToolPivot").transform;
            clayScoopPivot.SetParent(claySt.transform, false);
            clayScoopPivot.localPosition = new Vector3(0.02f, bridgePalletTopY + 0.36f, -0.02f);
            clayScoopPivot.localRotation = Quaternion.Euler(14f, -24f, 16f);

            var clayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Supply_ClayBucket.glb");
            if (clayPrefab != null)
            {
                var clayInst = (GameObject)PrefabUtility.InstantiatePrefab(clayPrefab, claySt.transform);
                PrefabUtility.UnpackPrefabInstance(clayInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                clayInst.name = "SM_Supply_ClayBucket_Root";
                foreach (var c in clayInst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                Transform bucketMesh = null, scoopMesh = null;
                foreach (Transform ch in clayInst.GetComponentsInChildren<Transform>(true))
                {
                    if (ch.name == "Mesh_0.141") bucketMesh = ch;
                    else if (ch.name == "Mesh_0.142") scoopMesh = ch;
                }

                if (bucketMesh != null)
                {
                    var bucketHolder = new GameObject("ClayBucket_Body");
                    bucketHolder.transform.SetParent(claySt.transform, false);
                    bucketHolder.transform.localPosition = new Vector3(0f, bridgePalletTopY, 0f);
                    bucketHolder.transform.localRotation = Quaternion.Euler(0f, 22f, 0f);
                    bucketMesh.SetParent(bucketHolder.transform, true);
                    if (bucketMesh.TryGetComponent<Renderer>(out var br))
                    {
                        Bounds bb = br.bounds;
                        bucketMesh.position += new Vector3(
                            bucketHolder.transform.position.x - bb.center.x,
                            bucketHolder.transform.position.y - bb.min.y,
                            bucketHolder.transform.position.z - bb.center.z);
                    }
                    FitObjectUniformAndGround(bucketHolder, 0.48f, bridgePalletTopY, useHeightOnly: true);
                }

                if (scoopMesh != null)
                {
                    // Center & scale the clay-stained wooden mixing paddle cleanly upright inside the wet clay bucket!
                    var scoopHolder = new GameObject("ClayScoop_Paddle");
                    scoopHolder.transform.SetParent(clayScoopPivot, false);
                    scoopHolder.transform.localPosition = Vector3.zero;
                    scoopHolder.transform.localRotation = Quaternion.identity;
                    scoopMesh.SetParent(scoopHolder.transform, true);
                    if (scoopMesh.TryGetComponent<Renderer>(out var sr))
                    {
                        Bounds sb = sr.bounds;
                        scoopMesh.position += (scoopHolder.transform.position - sb.center);
                    }
                    // Stand paddle vertically so blade dips into wet clay and handle sticks neatly out of the rim!
                    scoopHolder.transform.localRotation = Quaternion.Euler(0f, 20f, 78f);
                    FitObjectUniformAndGround(scoopHolder, 0.44f, bridgePalletTopY + 0.16f, useHeightOnly: false);
                }
                Object.DestroyImmediate(clayInst);
            }
            else
            {
                var clayBucket = SpawnGlb("Assets/Art/Models/SM_Supply_ClayBarrel.glb", claySt.transform, new Vector3(0f, bridgePalletTopY, 0f), 0.52f, Quaternion.Euler(0f, 25f, 0f));
                FitObjectUniformAndGround(clayBucket, 0.52f, bridgePalletTopY, useHeightOnly: true);
                SpawnGlb("Assets/Art/Models/SM_Tool_PowderScoop.glb", clayScoopPivot, Vector3.zero, 0.30f, Quaternion.identity);
            }
            claySt.AnimatedLeverOrHead = clayScoopPivot;
            claySt.DustParticles = CreateDustEmitter(claySt.transform);
            claySt.DustParticles.transform.localPosition = new Vector3(0f, bridgePalletTopY + 0.44f, 0f);

            var matSt2Grey = MakeMat(new Color(0.36f, 0.36f, 0.37f), 0.16f, 0.15f);
            var matSt2GreyDark = MakeMat(new Color(0.22f, 0.23f, 0.24f), 0.22f, 0.35f);
            var matSt2GreyLight = MakeMat(new Color(0.54f, 0.54f, 0.55f), 0.26f, 0.25f);
            var matSootDust = MakeMat(new Color(0.06f, 0.06f, 0.07f, 0.62f), 0.04f, 0f);
            var ferruleSt = SpawnStation("Supply_Ferrule", grpArchLight, new Vector3(2.50f, 0f, -5.45f), StationKind.SupplyFerrule, "TẨY & VÒNG [E]", new Vector3(1.2f, 1.15f, 1.2f));
            SpawnGlb("Assets/Art/Models/SM_Wood_Pallet.glb", ferruleSt.transform, Vector3.zero, 1.18f, Quaternion.identity);
            FerruleCrateMeshBuilder.PopulateSupplyFerruleVisuals(ferruleSt.transform);
            CreateSupplyCrate("Supply_Box7_Sealed", grpArchLight, new Vector3(5.30f, 0f, 2.75f), StationKind.SealedBox7, "HỘP #07 [NIÊM PHONG]", "Assets/Art/Models/SM_Box07_Sealed.glb", Quaternion.Euler(0f, 180f, 0f));

            var drawerSt = SpawnStation("Archive_RedTapeDrawer", grpArchLight, new Vector3(5.25f, 0f, 2.15f), StationKind.RedTapeDrawer, "NGĂN KÉO TEM ĐỎ — NHẬT KÝ [E/F]", new Vector3(1.0f, 1.3f, 0.9f));
            SpawnGlb("Assets/Art/Models/SM_Archive_RustDrawer.glb", drawerSt.transform, Vector3.zero, 1.15f, Quaternion.Euler(0f, 90f, 0f));

            // Day 6 Archive Interior (East-North Room X: 4.6..9.4, Z: -0.6..+3.4 — Rack on North Wall, Desk on South!)
            BuildArchiveInterior(grpArchLight, matSteel, matOak, matPaper, matRed, matYellow);
            var profStealth = BuildProfessorSilhouette(grpArchLight);
            BuildDay7ChaseObstacles(grpArchLight, matYellow, matGraphite, matSteel, out var glueBarrel, out var gluePuddle, out var graphSack, out var graphCloud);
            BuildBasementClimaxRoom(grpArchLight, matConcreteDark, matConcreteWall, matSteel, matPaper, matRed, matGraphite, out var sonChains, out var basementBulb, out var exitLight);

            SpawnWorkshopClutter(grpArchLight);

            // =========================================================================
            // [02_Station1_Woodworking] — Station 1 Wooden Workbench (X=-3.35, Z=+3.55, Exact 0.80m H, facing -Z!)
            // =========================================================================
            const string workshopTablePath = "Assets/Art/Models/SM_Env_WorkshopTable.glb";
            var benchACol = MakeBox("Workbench_ZoneA", grpStation1, new Vector3(-3.35f, 0.40f, 3.55f), new Vector3(2.20f, 0.80f, 1.15f), matOak);
            benchACol.GetComponent<Renderer>().enabled = false;
            var benchAVis = SpawnFittedBench(workshopTablePath, grpStation1, new Vector3(-3.35f, 0f, 3.55f), 2.20f, 0.80f, 1.15f, Quaternion.identity);
            float benchATopY = GetVisualTopY(benchAVis, 0.80f);

            // =========================================================================
            // [04_Station2_Furnace] — Station 2 Industrial Prep Bench (Real SM_Env_WorkshopBench.glb — 1.74m x 0.80m x 0.88m, facing -Z!)
            // =========================================================================
            var benchBCol = MakeBox("Workbench_ZoneB", grpStation2, new Vector3(0.92f, 0.40f, 3.64f), new Vector3(1.74f, 0.80f, 0.88f), matSteel);
            benchBCol.GetComponent<Renderer>().enabled = false;
            var benchBVis = SpawnFittedBench("Assets/Art/Models/SM_Env_WorkshopBench.glb", grpStation2, new Vector3(0.92f, 0f, 3.64f), 1.74f, 0.80f, 0.88f, Quaternion.identity);
            benchBVis.name = "Station2_PrepTable";
            float benchBTopY = GetVisualTopY(benchBVis, 0.80f);

            // Zone C+D Compact 2-Table Finishing Line FLUSH AGAINST SOUTH WALL — Exact 0.80m real-world bench height!
            var benchColGo = MakeBox("MainWorkbench", grpArchLight, new Vector3(-0.42f, 0.40f, -5.45f), new Vector3(4.45f, 0.80f, 1.18f), matOak);
            benchColGo.GetComponent<Renderer>().enabled = false;
            var benchF1Vis = SpawnFittedBench(workshopTablePath, grpArchLight, new Vector3(-1.55f, 0f, -5.45f), 2.15f, 0.80f, 1.18f, Quaternion.Euler(0f, 180f, 0f));
            var benchF2Vis = SpawnFittedBench(workshopTablePath, grpArchLight, new Vector3(0.72f, 0f, -5.45f), 2.15f, 0.80f, 1.18f, Quaternion.Euler(0f, 180f, 0f));
            float benchF1TopY = GetVisualTopY(benchF1Vis, 0.80f);
            float benchF2TopY = GetVisualTopY(benchF2Vis, 0.80f);
            SpawnGlb("Assets/Art/Models/SM_Workbench_Lamp.glb", grpArchLight, new Vector3(-1.55f, benchF1TopY, -5.96f), 0.56f, Quaternion.identity);
            SpawnGlb("Assets/Art/Models/SM_Workbench_Lamp.glb", grpArchLight, new Vector3(0.72f, benchF2TopY, -5.96f), 0.56f, Quaternion.identity);
            foreach (float lpx in new[] { -1.55f, 0.72f })
            {
                var spotGo = new GameObject($"BenchSpot_{lpx}");
                spotGo.transform.SetParent(grpArchLight, false);
                spotGo.transform.position = new Vector3(lpx, 1.98f, -5.78f);
                spotGo.transform.LookAt(new Vector3(lpx, 0.80f, -5.40f));
                var sp = spotGo.AddComponent<Light>();
                sp.type = LightType.Spot; sp.lightmapBakeType = LightmapBakeType.Mixed;
                sp.color = new Color(1.0f, 0.714f, 0.345f);
                sp.range = 4.6f; sp.spotAngle = 72f; sp.innerSpotAngle = 34f; sp.intensity = 4.2f;
                sp.shadows = LightShadows.Soft;
                CreateLightCone($"BenchCone_{lpx}", grpArchLight, new Vector3(lpx, 1.48f, -5.72f), Quaternion.Euler(-14f, 0f, 0f), 0.08f, 0.56f, 0.62f, new Color(1.0f, 0.78f, 0.42f, 0.075f));
            }
            CreateAmbientDustMotes("BenchDustMotes", grpArchLight, new Vector3(-0.42f, 1.38f, -5.40f), new Vector3(4.2f, 0.65f, 0.95f), new Color(1.0f, 0.82f, 0.50f, 0.34f), 24);

            // Station 1 Vise mounted SIDEWAYS (+90° Y) seated flush at benchATopY (0.80m), Bench_Vise exact ~0.27m tall (0.25-0.30m spec)!
            var viseSt = CreateBenchStation("Station_ViseGroove", grpStation1, new Vector3(-4.08f, benchATopY, 3.38f), StationKind.ViseAndGroove, "1. KẸP & ĐỤC RÃNH");
            viseSt.transform.localScale = Vector3.one * 1.40f;
            viseSt.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);

            // Mount Bench_Vise squarely on the left edge of Workbench_ZoneA so the full cast-iron base rests on wood and ONLY Vise_Handle overhangs left!
            var benchViseHolder = new GameObject("Bench_Vise");
            benchViseHolder.transform.SetParent(viseSt.transform, false);
            benchViseHolder.transform.localPosition = new Vector3(-0.04f, 0.0f, -0.04f);
            benchViseHolder.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            benchViseHolder.transform.localScale = Vector3.one * 0.40f;
            var viseGlbAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Station1_BenchVise.glb");
            if (viseGlbAsset != null)
            {
                var viseInst = (GameObject)PrefabUtility.InstantiatePrefab(viseGlbAsset, benchViseHolder.transform);
                viseInst.name = "SM_Station1_BenchVise";
                foreach (var c in viseInst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }
            var benchViseCtrl = benchViseHolder.AddComponent<BenchViseController>();
            benchViseCtrl.HandleSpinAxis = Vector3.right;
            benchViseCtrl.JawSlideAxis = Vector3.right;
            benchViseCtrl.ThreadPitch = 0.058f;
            benchViseCtrl.MinJawOffset = -0.22f;
            benchViseCtrl.MaxJawOffset = 0.0f;
            benchViseCtrl.AutoResolveHierarchy();
            if (benchViseCtrl.HandleGripAnchor != null)
            {
                // Right knob of T-handle (+Z in Bench_Vise local space -> +X world = right side for Right Hand!)
                benchViseCtrl.HandleGripAnchor.localPosition = new Vector3(0.06f, 0f, 0.36f);
                benchViseCtrl.HandleGripAnchor.localRotation = Quaternion.Euler(0f, -90f, 0f);
            }
            // Left-hand steady anchor resting on the left side of the horizontal wood slat during vise clamping
            var woodSteady = new GameObject("WoodSteadyAnchor").transform;
            woodSteady.SetParent(viseSt.transform, false);
            woodSteady.localPosition = new Vector3(-0.15f, 0.148f, 0.010f);
            woodSteady.localRotation = Quaternion.Euler(22f, 28f, -12f);
            benchViseCtrl.WoodSteadyAnchor = woodSteady;

            viseSt.SecondaryAnimatedPart = benchViseCtrl.ViseMovingJaw != null ? benchViseCtrl.ViseMovingJaw : benchViseHolder.transform;
            // Lay the wood slat FLAT HORIZONTALLY dead-center between both silver jaw plates!
            viseSt.SlotAnchor.localPosition = new Vector3(-0.058f, 0.145f, -0.150f);
            viseSt.SlotAnchor.localRotation = Quaternion.identity;

            // New Woodcarving Gouge (SM_Tool_WoodcarvingGouge.glb wrapped so local +Z points directly out of Blade_Tip!)
            var gougeRestAnchor = new GameObject("Gouge_RestAnchor").transform;
            gougeRestAnchor.SetParent(viseSt.transform, false);
            gougeRestAnchor.localPosition = new Vector3(0.28f, 0.020f, -0.14f);
            gougeRestAnchor.localRotation = Quaternion.Euler(0f, -18f, 0f);

            var viseChiselPivot = new GameObject("Woodcarving_Gouge").transform;
            viseChiselPivot.SetParent(viseSt.transform, false);
            viseChiselPivot.localPosition = gougeRestAnchor.localPosition;
            viseChiselPivot.localRotation = gougeRestAnchor.localRotation;
            // -90° Y puts the SHARP STEEL BLADE along local +Z (carving into wood) and wooden handle along -Z!
            var gougeVis = SpawnGlb("Assets/Art/Models/SM_Tool_WoodcarvingGouge.glb", viseChiselPivot, Vector3.zero, 0.22f, Quaternion.Euler(0f, -90f, 0f));
            gougeVis.name = "Gouge_Mesh";
            var gougeTool = viseChiselPivot.gameObject.AddComponent<WoodGougeTool>();
            gougeTool.RestAnchor = gougeRestAnchor;
            gougeTool.EnsureBladeTip();
            gougeTool.BladeTip.localPosition = new Vector3(0f, 0f, 0.11f);

            // No legacy floating balloon glove or giant white cartoon wood curls — use fine cedar sawdust particles at Blade_Tip!
            viseSt.FocusGloveHand = null;
            viseSt.LiveBladeCurl = null;
            viseSt.AnimatedLeverOrHead = viseChiselPivot;
            viseSt.WoodCurlPrefab = null;
            viseSt.DustParticles = CreateDustEmitter(viseSt.transform);

            // Station 1 State Machine Manager (Empty -> WoodPlaced -> Clamped -> Carving -> Processed -> ReadyToCollect)
            var st1Mgr = viseSt.gameObject.AddComponent<Station1_WoodworkingManager>();
            st1Mgr.BenchVise = benchViseCtrl;
            st1Mgr.GougeTool = gougeTool;
            st1Mgr.LinkedWorkStation = viseSt;
            st1Mgr.ShavingsParticles = CreateDustEmitter(viseSt.transform);
            // Station 1 Warm Amber Desk Lamp (Mixed for real-time shadows on moving hands/wood + baked bounce)
            var viseSpotGo = new GameObject("ViseWorkLight");
            viseSpotGo.transform.SetParent(viseSt.transform, false);
            viseSpotGo.transform.localPosition = new Vector3(0.42f, 0.62f, 0.14f);
            viseSpotGo.transform.LookAt(viseSt.transform.position + new Vector3(0.02f, 0.12f, 0f));
            var vsp = viseSpotGo.AddComponent<Light>();
            vsp.type = LightType.Spot; vsp.lightmapBakeType = LightmapBakeType.Mixed;
            vsp.color = new Color(1.0f, 0.714f, 0.345f); vsp.range = 3.8f; vsp.spotAngle = 72f; vsp.innerSpotAngle = 34f;
            vsp.intensity = 4.2f; vsp.shadows = LightShadows.Soft;
            CreatePointLight("ViseLeftFillLight", viseSt.transform, new Vector3(-0.24f, 0.28f, -0.32f), new Color(0.74f, 0.88f, 0.80f), 2.8f, 1.2f, LightmapBakeType.Baked);
            CreateAmbientDustMotes("ViseDustMotes", viseSt.transform, new Vector3(0.10f, 0.35f, 0.05f), new Vector3(0.95f, 0.55f, 0.70f), new Color(1.0f, 0.82f, 0.48f, 0.32f), 20);

            // Articulated Metal Desk Lamp (SM_St1_DeskLamp.glb) on left side of Station 1 Workbench, grounded flush at benchATopY!
            var focusLamp = SpawnGlb("Assets/Art/Models/SM_St1_DeskLamp.glb", grpStation1, new Vector3(-3.84f, benchATopY, 3.84f), 0.78f, Quaternion.Euler(0f, 142f, 0f));
            focusLamp.name = "Station1_LeftDeskLamp";
            FitObjectUniformAndGround(focusLamp, 0.78f, benchATopY, useHeightOnly: false);
            foreach (Transform t in focusLamp.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("LightBulb", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    t.gameObject.SetActive(false);
            }
            var deskLampGlow = new GameObject("DeskLampWarmSpot");
            deskLampGlow.transform.SetParent(focusLamp.transform, false);
            deskLampGlow.transform.localPosition = new Vector3(0.08f, 0.44f, 0.12f);
            deskLampGlow.transform.LookAt(new Vector3(-3.35f, benchATopY, 3.45f));
            var dlSpot = deskLampGlow.AddComponent<Light>();
            dlSpot.type = LightType.Spot; dlSpot.lightmapBakeType = LightmapBakeType.Mixed;
            dlSpot.color = new Color(1.0f, 0.84f, 0.56f); dlSpot.range = 2.6f; dlSpot.spotAngle = 72f; dlSpot.intensity = 2.8f;

            // Legacy DiegeticBoard removed so it doesn't clip into the new cast-iron Bench Vise
            viseSt.DiegeticBoardRoot = null;

            // =========================================================================
            // [04_Station2_Furnace] — Station 2 Prep Tabletop Props (100% Real Models, bounds.min.y = benchBTopY!)
            // =========================================================================
            var cutSt = CreateBenchStation("Station_GraphiteCut", grpStation2, new Vector3(0.92f, benchBTopY, 3.64f), StationKind.GraphiteCutter, "2. NHÀO & NẶN CHÌ");
            if (cutSt.TryGetComponent<BoxCollider>(out var cutBc))
            {
                cutBc.center = new Vector3(0f, 0.22f, 0.04f);
                cutBc.size = new Vector3(1.68f, 0.50f, 0.80f);
            }

            // Left of Prep Table: Large Stainless Mixing Bowl (SM_Station2_Mortar.glb scaled 0.32m, brushed steel) + Ladle resting inside rim!
            var largeMixBowl = SpawnGlb("Assets/Art/Models/SM_Station2_Mortar.glb", cutSt.transform, new Vector3(-0.62f, 0f, 0.08f), 0.32f, Quaternion.Euler(0f, 35f, 0f));
            largeMixBowl.name = "St2_LargeMixingBowl";
            FitObjectUniformAndGround(largeMixBowl, 0.32f, benchBTopY, useHeightOnly: false);
            foreach (var r in largeMixBowl.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = matSteel;
            var mixLadle = SpawnGlb("Assets/Art/Models/SM_Tool_WaterLadle.glb", cutSt.transform, new Vector3(-0.62f, 0.04f, 0.08f), 0.28f, Quaternion.Euler(14f, 38f, -135f));
            mixLadle.name = "St2_MixingLadle";
            FitObjectUniformAndGround(mixLadle, 0.28f, benchBTopY + 0.045f, useHeightOnly: false);

            // Overhead dust motes under the Station 2 industrial pendant
            CreateAmbientDustMotes("Station2_DustMotes", cutSt.transform, new Vector3(0.0f, 0.48f, 0.02f), new Vector3(1.65f, 0.55f, 0.84f), new Color(1.0f, 0.90f, 0.72f, 0.22f), 18);

            // Center-left of Prep Table: Stone Mortar (0.19m) + Pestle right beside Large Mixing Bowl
            var mortarGo = SpawnGlb("Assets/Art/Models/SM_Station2_Mortar.glb", cutSt.transform, new Vector3(-0.22f, 0f, 0.02f), 0.19f, Quaternion.Euler(0f, 180f, 0f));
            FitObjectUniformAndGround(mortarGo, 0.19f, benchBTopY, useHeightOnly: false);
            cutSt.SlotAnchor.localPosition = new Vector3(-0.22f, 0.064f, 0.02f);
            var pestlePivot = new GameObject("KneadPestlePivot").transform;
            pestlePivot.SetParent(cutSt.transform, false);
            pestlePivot.localPosition = new Vector3(-0.22f, 0.088f, 0.02f);
            SpawnGlb("Assets/Art/Models/SM_Tool_MortarPestle.glb", pestlePivot, Vector3.zero, 0.17f, Quaternion.identity);
            cutSt.AnimatedLeverOrHead = pestlePivot;
            // Center-right of prep table: Cast-Iron Lead Extruder (0.36m tall, grounded flush at benchBTopY = 0.80m!)
            var grinderHolder = SpawnGlb("Assets/Art/Models/SM_Station2_LeadExtruder.glb", cutSt.transform, new Vector3(0.18f, 0f, 0.08f), 0.42f, Quaternion.Euler(0f, 90f, 0f));
            FitObjectUniformAndGround(grinderHolder, 0.36f, benchBTopY, useHeightOnly: true);
            // Locate separated gear + crank mesh (Mesh_0.007), unpack prefab so we can reparent it under a true axle pivot!
            Transform gearMesh = null;
            foreach (Transform t in grinderHolder.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Mesh_0.007") { gearMesh = t; break; }
            }
            if (gearMesh != null)
            {
                var prefabRoot = PrefabUtility.GetNearestPrefabInstanceRoot(gearMesh.gameObject);
                if (prefabRoot != null)
                    PrefabUtility.UnpackPrefabInstance(prefabRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                var gearRend = gearMesh.GetComponent<Renderer>();
                if (gearRend != null)
                {
                    Bounds gb = gearRend.bounds;
                    // Grinder is rotated +90Y, so gear wheel lies in world YZ plane (width along Z, axle along X).
                    // Top of wheel is gb.max.y, wheel diameter is gb.size.z, so exact axle center Y = max.y - diameter * 0.5!
                    float wheelDiam = gb.size.z;
                    Vector3 axleWorldPos = new Vector3(gb.center.x, gb.max.y - wheelDiam * 0.5f, gb.center.z);
                    var gearPivot = new GameObject("GrinderGearPivot").transform;
                    gearPivot.SetParent(grinderHolder.transform, false);
                    gearPivot.position = axleWorldPos;
                    gearPivot.rotation = grinderHolder.transform.rotation; // local Z = exact gear axle!
                    gearMesh.SetParent(gearPivot, true);
                    cutSt.SecondaryAnimatedPart = gearPivot;
                }
            }
            var catchTray = SpawnGlb("Assets/Art/Models/SM_St2_LeadBakingTray.glb", cutSt.transform, new Vector3(0.62f, 0f, 0.08f), 0.38f, Quaternion.identity);
            catchTray.name = "CatchTrayVisual";
            FitObjectUniformAndGround(catchTray, 0.38f, benchBTopY, useHeightOnly: false);
            cutSt.DiegeticBoardRoot = catchTray;
            cutSt.ExtruderBodyTransform = grinderHolder.transform;

            // NozzlePoint aligned with Lead Extruder nozzle on right half of prep table
            var nozzlePt = new GameObject("ExtruderNozzlePoint").transform;
            nozzlePt.SetParent(cutSt.transform, false);
            nozzlePt.localPosition = new Vector3(0.20f, 0.155f, -0.14f);
            nozzlePt.localRotation = Quaternion.Euler(0f, 180f, 0f);
            cutSt.ExtruderNozzlePoint = nozzlePt;

            // 3 Ceramic Tray Slots (Slot_1, Slot_2, Slot_3) aligned over the baking tray
            float[] traySlotXs = { 0.60f - 0.082f, 0.60f, 0.60f + 0.082f };
            var slotArr = new Transform[3];
            for (int si = 0; si < 3; si++)
            {
                var stSlot = new GameObject($"Slot_{si + 1}").transform;
                stSlot.SetParent(cutSt.transform, false);
                stSlot.localPosition = new Vector3(traySlotXs[si], 0.044f, 0.02f);
                stSlot.localRotation = Quaternion.Euler(0f, 180f, 0f);
                slotArr[si] = stSlot;
            }
            cutSt.ExtruderTraySlots = slotArr;

            // === [04_Station2_Furnace] RIGHT SIDE: Enlarged Interactive Brick Furnace (SM_Env_Furnace.glb — 1.35m W x 1.70m H x 1.24m D) ===
            var kilnSt = SpawnStation("Station_LeadKiln", grpStation2, new Vector3(2.64f, 0f, 3.60f), StationKind.LeadKiln, "LÒ NUNG CHÌ [E]", new Vector3(1.40f, 1.74f, 1.28f));
            kilnSt.transform.localRotation = Quaternion.identity;
            if (kilnSt.TryGetComponent<BoxCollider>(out var kilnOuterBc))
                kilnOuterBc.isTrigger = true; // Physical blocking handled by Furnace_Body; per-part triggers handle Door/Latch/AshDrawer/Firebox/WoodPile!

            var furnacePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Env_Furnace.glb");
            var furnaceRoot = new GameObject("Furnace_Assembly").transform;
            furnaceRoot.SetParent(kilnSt.transform, false);
            furnaceRoot.localPosition = Vector3.zero;
            furnaceRoot.localRotation = Quaternion.Euler(0f, 180f, 0f); // Front face (+Z in GLB) rotates to -Z world (central walkway!)

            Transform furnaceBodyTr = null;
            Transform furnaceDoorTr = null;
            Transform furnaceLatchTr = null;
            Transform furnaceAshTr = null;
            float brickKilnTopY = 1.70f;
            float furnaceFrontWorldZ = kilnSt.transform.position.z - 0.60f;

            if (furnacePrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(furnacePrefab, furnaceRoot);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = "Furnace_Body";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 1.18f; // Enlarged: 1.35m W x 1.70m H x 1.24m D — spacious firebox & firewood arch!
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                // Ground bottom of Furnace_Body flush to y=0.000m and center horizontally on kilnSt!
                var bodyRend = inst.GetComponent<Renderer>();
                if (bodyRend != null)
                {
                    Bounds bb = bodyRend.bounds;
                    Vector3 worldShift = new Vector3(kilnSt.transform.position.x - bb.center.x, -bb.min.y, kilnSt.transform.position.z - bb.center.z);
                    inst.transform.position += worldShift;
                    brickKilnTopY = bodyRend.bounds.max.y;
                    furnaceFrontWorldZ = bodyRend.bounds.min.z;
                }

                furnaceBodyTr = inst.transform;
                foreach (Transform ch in inst.GetComponentsInChildren<Transform>(true))
                {
                    if (ch == furnaceBodyTr) continue;
                    if (ch.name == "Furnace_Door") furnaceDoorTr = ch;
                    else if (ch.name == "Cube.001" || ch.name == "Furnace_Latch") { ch.name = "Furnace_Latch"; furnaceLatchTr = ch; }
                    else if (ch.name == "Furnace_AshDrawer" || ch.name == "Furnace_AshDraw") { ch.name = "Furnace_AshDraw"; furnaceAshTr = ch; }
                }
            }

            // Add solid physical collider on Furnace_Body brick shell (leaves front face open for per-part Raycasts)
            if (furnaceBodyTr != null && furnaceBodyTr.TryGetComponent<Renderer>(out var fbRend))
            {
                var bodyColHolder = new GameObject("Furnace_BodyCollider");
                bodyColHolder.transform.SetParent(kilnSt.transform, false);
                bodyColHolder.transform.position = fbRend.bounds.center;
                var bCol = bodyColHolder.AddComponent<BoxCollider>();
                bCol.size = new Vector3(fbRend.bounds.size.x * 0.96f, fbRend.bounds.size.y * 0.98f, fbRend.bounds.size.z * 0.88f);
            }

            // Build clean zero-rotation mechanical pivots: DoorHingePivot (left hinge) -> LatchPivot (right edge of door)
            Transform doorHingePivot = null;
            Transform latchPivot = null;
            var furnaceCtrl = kilnSt.gameObject.AddComponent<FurnaceController>();

            if (furnaceDoorTr != null)
            {
                doorHingePivot = new GameObject("DoorHingePivot").transform;
                doorHingePivot.SetParent(furnaceRoot, false);
                doorHingePivot.position = furnaceDoorTr.position; // Exact left-edge hinge position from GLB!
                doorHingePivot.rotation = furnaceRoot.rotation;   // Aligned cleanly so local Y = vertical hinge axis (+100° swings outward!)
                furnaceDoorTr.SetParent(doorHingePivot, true);

                // Per-part Trigger Collider for Furnace_Door (proud forward so rays ALWAYS hit Door before inner Firebox!)
                var doorColGo = new GameObject("Collider_Furnace_Door");
                doorColGo.transform.SetParent(doorHingePivot, false);
                if (furnaceDoorTr.TryGetComponent<Renderer>(out var drRend))
                {
                    doorColGo.transform.position = new Vector3(drRend.bounds.center.x, drRend.bounds.center.y, drRend.bounds.min.z + 0.02f);
                    doorColGo.transform.rotation = Quaternion.identity;
                    var dc = doorColGo.AddComponent<BoxCollider>();
                    dc.isTrigger = true;
                    dc.size = new Vector3(drRend.bounds.size.x + 0.08f, drRend.bounds.size.y + 0.08f, Mathf.Max(0.18f, drRend.bounds.size.z + 0.08f));
                }
                doorColGo.AddComponent<FurnaceInteractTrigger>().Configure(furnaceCtrl, FurnacePartType.Door);

                if (furnaceLatchTr != null)
                {
                    latchPivot = new GameObject("LatchPivot").transform;
                    latchPivot.SetParent(doorHingePivot, false); // Child of door hinge so latch swings WITH door!
                    latchPivot.position = furnaceLatchTr.position;
                    latchPivot.rotation = furnaceRoot.rotation;  // Aligned cleanly so local Z rotates handle +40° upward!
                    furnaceLatchTr.SetParent(latchPivot, true);

                    var latchColGo = new GameObject("Collider_Furnace_Latch");
                    latchColGo.transform.SetParent(latchPivot, false);
                    latchColGo.transform.localPosition = Vector3.zero;
                    var lc = latchColGo.AddComponent<BoxCollider>();
                    lc.isTrigger = true;
                    lc.size = new Vector3(0.20f, 0.14f, 0.12f);
                    latchColGo.AddComponent<FurnaceInteractTrigger>().Configure(furnaceCtrl, FurnacePartType.Latch);
                }
            }

            // Ash Drawer Trigger Collider + Hidden Day 3 #06 Clue Spot revealed only when Ash Drawer slides 0.30m forward!
            Collider ashClueCol = null;
            if (furnaceAshTr != null)
            {
                furnaceAshTr.SetParent(furnaceRoot, true); // Local +Z = straight forward toward central walkway!
                var ashColGo = new GameObject("Collider_Furnace_AshDraw");
                ashColGo.transform.SetParent(furnaceAshTr, false);
                if (furnaceAshTr.TryGetComponent<Renderer>(out var ashRend))
                {
                    ashColGo.transform.position = ashRend.bounds.center;
                    ashColGo.transform.rotation = Quaternion.identity;
                    var ac = ashColGo.AddComponent<BoxCollider>();
                    ac.isTrigger = true;
                    ac.size = new Vector3(ashRend.bounds.size.x + 0.04f, ashRend.bounds.size.y + 0.04f, ashRend.bounds.size.z + 0.04f);
                }
                ashColGo.AddComponent<FurnaceInteractTrigger>().Configure(furnaceCtrl, FurnacePartType.AshDrawer);

                // Day 3 #06 scratched clue plate inside the ash drawer trough
                var ashClueGo = new GameObject("Furnace_AshClueSpot");
                ashClueGo.transform.SetParent(furnaceAshTr, false);
                if (furnaceAshTr.TryGetComponent<Renderer>(out var ar2))
                    ashClueGo.transform.position = new Vector3(ar2.bounds.center.x, ar2.bounds.max.y + 0.02f, ar2.bounds.center.z - 0.08f);
                ashClueGo.transform.rotation = Quaternion.identity;
                var clueBox = ashClueGo.AddComponent<BoxCollider>();
                clueBox.isTrigger = true;
                clueBox.size = new Vector3(0.32f, 0.14f, 0.34f);
                clueBox.enabled = false; // Enabled by FurnaceController ONLY when pulled fully out!
                ashClueCol = clueBox;
                ashClueGo.AddComponent<FurnaceInteractTrigger>().Configure(furnaceCtrl, FurnacePartType.AshClue);
            }

            // Spacious Firebox Interior Trigger recessed cleanly BEHIND Furnace_Door (never steals rays from closed door!)
            var fireboxGo = new GameObject("Furnace_Firebox");
            fireboxGo.transform.SetParent(kilnSt.transform, false);
            fireboxGo.transform.localPosition = new Vector3(0f, 0.94f, -0.06f);
            var fireboxCol = fireboxGo.AddComponent<BoxCollider>();
            fireboxCol.isTrigger = true;
            fireboxCol.size = new Vector3(0.76f, 0.56f, 0.48f);
            fireboxGo.AddComponent<FurnaceInteractTrigger>().Configure(furnaceCtrl, FurnacePartType.Firebox);

            // 3 Real Burning Firewood Log Meshes inside the enlarged Firebox (SM_Env_WoodLogStack.glb)
            var matCharredEmber = MakeMat(new Color(0.10f, 0.06f, 0.05f, 1f), 0.12f, 0f, new Color(2.8f, 0.72f, 0.08f, 1f));
            var burningLogs = new GameObject[3];
            Vector3[] burnLogPos = { new Vector3(-0.11f, 0.74f, -0.14f), new Vector3(0.11f, 0.75f, -0.09f), new Vector3(0.00f, 0.82f, -0.15f) };
            Vector3[] burnLogRot = { new Vector3(4f, 22f, 6f), new Vector3(-5f, -18f, -4f), new Vector3(8f, 6f, 12f) };
            for (int bi = 0; bi < 3; bi++)
            {
                var bLog = SpawnGlb("Assets/Art/Models/SM_Env_WoodLogStack.glb", kilnSt.transform, burnLogPos[bi], 0.45f, Quaternion.Euler(burnLogRot[bi]));
                bLog.name = $"Furnace_BurningLog_{bi}";
                foreach (var r in bLog.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = matCharredEmber;
                bLog.SetActive(false);
                burningLogs[bi] = bLog;
            }

            // Glowing coal bed & real ParticleSystem Flames + Rising Embers inside Firebox behind Furnace_Door!
            var matCoalBed = MakeMat(new Color(0.22f, 0.05f, 0.02f, 1f), 0.15f, 0f, new Color(2.4f, 0.58f, 0.06f, 1f));
            var coalBed = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coalBed.name = "Furnace_CoalBed";
            Object.DestroyImmediate(coalBed.GetComponent<Collider>());
            coalBed.transform.SetParent(kilnSt.transform, false);
            coalBed.transform.localPosition = new Vector3(0f, 0.69f, -0.10f);
            coalBed.transform.localScale = new Vector3(0.60f, 0.045f, 0.48f);
            coalBed.GetComponent<Renderer>().sharedMaterial = matCoalBed;

            CreateFurnaceFireVFX(kilnSt.transform, new Vector3(0f, 0.76f, -0.10f), out var flamePs, out var emberPs, out var overheatSmokePs);

            // 3 Horizontal Forged Cast-Iron Tray Rack Bars above the firewood bed (supports Prop_LeadTray solidly over the fire!)
            var trayRackRoot = new GameObject("Furnace_TrayRack").transform;
            trayRackRoot.SetParent(kilnSt.transform, false);
            trayRackRoot.localPosition = Vector3.zero;
            var matRackIron = MakeMat(new Color(0.14f, 0.135f, 0.13f, 1f), 0.34f, 0.78f);
            // Left & right side ledge brackets anchored into inner masonry firebox walls
            MakeBoxNoCol("Furnace_RackRail_Left",  trayRackRoot, new Vector3(-0.405f, 0.916f, -0.22f), new Vector3(0.026f, 0.024f, 0.38f), matRackIron);
            MakeBoxNoCol("Furnace_RackRail_Right", trayRackRoot, new Vector3( 0.405f, 0.916f, -0.22f), new Vector3(0.026f, 0.024f, 0.38f), matRackIron);
            // 3 sturdy horizontal iron crossbars spanning left-to-right above the flames (front, center, back)
            float[] rackBarZs = { -0.35f, -0.22f, -0.09f };
            for (int rbi = 0; rbi < rackBarZs.Length; rbi++)
            {
                MakeBoxNoCol($"Furnace_TrayRackBar_{rbi}", trayRackRoot,
                    new Vector3(0f, 0.928f, rackBarZs[rbi]),
                    new Vector3(0.82f, 0.022f, 0.024f),
                    matRackIron);
            }

            // 12 Real Stacked Firewood Logs (SM_Env_WoodLogStack.glb — 0.45-0.49m long) inside spacious lower hollow arch (y=0.00..0.33m)!
            var woodPileGo = new GameObject("Furnace_FirewoodPile");
            woodPileGo.transform.SetParent(kilnSt.transform, false);
            woodPileGo.transform.localPosition = Vector3.zero;
            var pileCol = woodPileGo.AddComponent<BoxCollider>();
            pileCol.isTrigger = true;
            pileCol.center = new Vector3(0f, 0.17f, -0.34f);
            pileCol.size = new Vector3(0.86f, 0.34f, 0.78f);
            woodPileGo.AddComponent<FurnaceInteractTrigger>().Configure(furnaceCtrl, FurnacePartType.WoodPile);

            var logRng = new System.Random(202607);
            float[][] layerXs = {
                new[] { -0.275f, -0.138f, 0.00f, 0.138f, 0.275f }, // Layer 1 (5 logs flush on y=0.000m)
                new[] { -0.205f, -0.068f, 0.068f, 0.205f },         // Layer 2 (4 logs cradled at y~0.098m)
                new[] { -0.134f, 0.00f, 0.134f }                    // Layer 3 (3 logs pyramid top at y~0.192m, maxY < 0.30m < AshDrawer!)
            };
            float[] layerBaseYs = { 0.000f, 0.098f, 0.192f };
            int logIdx = 0;
            for (int li = 0; li < layerXs.Length; li++)
            {
                for (int xi = 0; xi < layerXs[li].Length; xi++)
                {
                    float lenM = 0.45f + (float)logRng.NextDouble() * 0.04f;
                    float yawJitter = ((float)logRng.NextDouble() - 0.5f) * 9f;
                    float rollJitter = ((float)logRng.NextDouble() - 0.5f) * 28f;
                    float zJitter = ((float)logRng.NextDouble() - 0.5f) * 0.05f;
                    // SM_Env_WoodLogStack length is along local X -> rotate 90° Y so cut log ends face straight out (-Z) toward player!
                    Quaternion logRot = Quaternion.Euler(rollJitter, 90f + yawJitter, 0f);
                    var logGo = SpawnGlb("Assets/Art/Models/SM_Env_WoodLogStack.glb", woodPileGo.transform,
                        new Vector3(layerXs[li][xi], layerBaseYs[li], -0.16f + zJitter), lenM, logRot);
                    logGo.name = $"Prop_FirewoodLog_{logIdx:00}";
                    FitObjectUniformAndGround(logGo, lenM, layerBaseYs[li], useHeightOnly: false);
                    logIdx++;
                }
            }

            // Small Metal Toolbox resting flush on the floor right beside the enlarged Furnace's right leg (bounds.min.y = 0)
            var furnaceToolbox = SpawnGlb("Assets/Art/Models/SM_St1_ToolboxChest.fbx", grpStation2, new Vector3(3.54f, 0f, 3.44f), 0.36f, Quaternion.Euler(0f, -14f, 0f));
            furnaceToolbox.name = "Furnace_RightMetalToolbox";
            FitObjectUniformAndGround(furnaceToolbox, 0.36f, 0f, useHeightOnly: false);
            float furnaceToolboxTopY = GetVisualTopY(furnaceToolbox, 0.175f);

            // Real Blacksmith Furnace Tongs (with procedural scissor-clamp animation around rivet pin Mesh_0.031!) + Leather Heat Gloves (SM_St2_FurnaceTongsGloves.glb)
            var tongsGlovesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_St2_FurnaceTongsGloves.glb");
            if (tongsGlovesPrefab != null)
            {
                var tgRaw = (GameObject)PrefabUtility.InstantiatePrefab(tongsGlovesPrefab, grpStation2);
                PrefabUtility.UnpackPrefabInstance(tgRaw, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                tgRaw.transform.position = Vector3.zero;
                tgRaw.transform.rotation = Quaternion.identity;
                tgRaw.transform.localScale = Vector3.one;
                foreach (var c in tgRaw.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                Transform rivetTr = null, armATr = null, armBTr = null, glove1Tr = null, glove2Tr = null;
                foreach (Transform ch in tgRaw.GetComponentsInChildren<Transform>(true))
                {
                    if (ch.name == "Mesh_0.031") rivetTr = ch;
                    else if (ch.name == "Mesh_0.021") armATr = ch;
                    else if (ch.name == "Mesh_0.022") armBTr = ch;
                    else if (ch.name == "Mesh_0.047") glove1Tr = ch;
                    else if (ch.name == "Mesh_0.058") glove2Tr = ch;
                }

                // 1. Animated Blacksmith Tongs standing upright against RIGHT front brick cheek of Furnace (Stage 3 Pickup!)
                if (rivetTr != null && armATr != null && armBTr != null)
                {
                    var tongsRoot = new GameObject("Furnace_BlacksmithTongs");
                    tongsRoot.transform.SetParent(grpStation2, false);
                    Vector3 rivetCenter = rivetTr.TryGetComponent<Renderer>(out var rr) ? rr.bounds.center : rivetTr.position;
                    tongsRoot.transform.position = rivetCenter;
                    tongsRoot.transform.rotation = Quaternion.identity;

                    // Create clean zero-rotation scissor pivots right on the exact rivet pin center (local Y = scissor hinge axis!)
                    var armAPivot = new GameObject("TongsArmA_Pivot").transform;
                    armAPivot.SetParent(tongsRoot.transform, false);
                    armAPivot.position = rivetCenter;
                    armAPivot.rotation = Quaternion.identity;
                    armATr.SetParent(armAPivot, true);

                    var armBPivot = new GameObject("TongsArmB_Pivot").transform;
                    armBPivot.SetParent(tongsRoot.transform, false);
                    armBPivot.position = rivetCenter;
                    armBPivot.rotation = Quaternion.identity;
                    armBTr.SetParent(armBPivot, true);

                    rivetTr.SetParent(tongsRoot.transform, true);

                    // Stand tongs upright leaning against the RIGHT front cheek of the enlarged Furnace (handles on y=0, jaws up)
                    tongsRoot.transform.position = new Vector3(3.40f, 0.48f, 3.04f);
                    tongsRoot.transform.rotation = Quaternion.Euler(-76f, -24f, -8f);
                    FitObjectUniformAndGround(tongsRoot, 0.74f, 0f, useHeightOnly: false);

                    // Add trigger collider centered on tongs bounds + FurnaceTongsAnimator (worldStand=true) + AudioSource
                    var tRends = tongsRoot.GetComponentsInChildren<Renderer>(true);
                    if (tRends.Length > 0)
                    {
                        Bounds tb = tRends[0].bounds;
                        for (int i = 1; i < tRends.Length; i++) tb.Encapsulate(tRends[i].bounds);
                        var colGo = new GameObject("Collider_FurnaceTongs");
                        colGo.transform.SetParent(tongsRoot.transform, false);
                        colGo.transform.position = tb.center;
                        colGo.transform.rotation = Quaternion.identity;
                        var bc = colGo.AddComponent<BoxCollider>();
                        bc.isTrigger = true;
                        bc.size = new Vector3(Mathf.Max(0.26f, tb.size.x + 0.10f), Mathf.Max(0.58f, tb.size.y + 0.10f), Mathf.Max(0.26f, tb.size.z + 0.10f));
                    }
                    var tAudio = tongsRoot.AddComponent<AudioSource>();
                    tAudio.spatialBlend = 1f;
                    tAudio.playOnAwake = false;
                    var tongsAnim = tongsRoot.AddComponent<FurnaceTongsAnimator>();
                    tongsAnim.BindFromBuilder(armAPivot, armBPivot, Vector3.up, -5.6f, 8.4f, worldStand: true);
                }

                // 2. Pair of Heat-Resistant Leather Gloves resting cleanly on front-right corner of Station 2 Stainless Prep Table!
                if (glove1Tr != null || glove2Tr != null)
                {
                    var glovesGroup = new GameObject("Furnace_HeatGloves");
                    glovesGroup.transform.SetParent(grpStation2, false);
                    Vector3 glovesCornerPos = new Vector3(1.56f, benchBTopY, 3.36f);
                    glovesGroup.transform.position = glovesCornerPos;

                    if (glove1Tr != null)
                    {
                        var g1Holder = new GameObject("HeatGlove_Left");
                        g1Holder.transform.SetParent(glovesGroup.transform, false);
                        g1Holder.transform.localPosition = new Vector3(-0.052f, 0f, 0.01f);
                        g1Holder.transform.localRotation = Quaternion.Euler(0f, 165f, 0f);
                        glove1Tr.SetParent(g1Holder.transform, true);
                        if (glove1Tr.TryGetComponent<Renderer>(out var gr1))
                            glove1Tr.position += (g1Holder.transform.position - gr1.bounds.center);
                        FitObjectUniformAndGround(g1Holder, 0.25f, benchBTopY, useHeightOnly: false);
                    }
                    if (glove2Tr != null)
                    {
                        var g2Holder = new GameObject("HeatGlove_Right");
                        g2Holder.transform.SetParent(glovesGroup.transform, false);
                        g2Holder.transform.localPosition = new Vector3(0.052f, 0f, -0.01f);
                        g2Holder.transform.localRotation = Quaternion.Euler(0f, 198f, 0f);
                        glove2Tr.SetParent(g2Holder.transform, true);
                        if (glove2Tr.TryGetComponent<Renderer>(out var gr2))
                            glove2Tr.position += (g2Holder.transform.position - gr2.bounds.center);
                        FitObjectUniformAndGround(g2Holder, 0.25f, benchBTopY, useHeightOnly: false);
                    }

                    // Trigger collider + FurnaceHeatGlovesPickup component so player can equip/unequip with [E]!
                    var gCol = glovesGroup.AddComponent<BoxCollider>();
                    gCol.isTrigger = true;
                    gCol.center = new Vector3(0f, 0.05f, 0f);
                    gCol.size = new Vector3(0.32f, 0.16f, 0.30f);
                    glovesGroup.AddComponent<FurnaceHeatGlovesPickup>();
                }

                Object.DestroyImmediate(tgRaw);
            }

            // Circular Analog Temperature Gauge (SM_Furnace_TempGauge.glb, ex-dongho.glb) mounted on upper front brick rim!
            var gaugePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Furnace_TempGauge.glb");
            if (gaugePrefab != null)
            {
                var gaugeInst = (GameObject)PrefabUtility.InstantiatePrefab(gaugePrefab, kilnSt.transform);
                PrefabUtility.UnpackPrefabInstance(gaugeInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                gaugeInst.name = "Furnace_TempGauge";
                foreach (var c in gaugeInst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                // Face straight toward the central walkway (-Z world) on the front masonry band above the enlarged iron door (eye level!)
                gaugeInst.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                gaugeInst.transform.position = new Vector3(kilnSt.transform.position.x, 1.52f, furnaceFrontWorldZ - 0.015f);
                FitObjectUniformAndGround(gaugeInst, 0.26f, 1.38f, useHeightOnly: true);

                // Center horizontally on Furnace_Body & push flush against front brick face (dial back sits cleanly at furnaceFrontWorldZ + 0.012m)
                var gRends = gaugeInst.GetComponentsInChildren<Renderer>(true);
                if (gRends.Length > 0)
                {
                    Bounds gb = gRends[0].bounds;
                    for (int i = 1; i < gRends.Length; i++) gb.Encapsulate(gRends[i].bounds);
                    float dx = kilnSt.transform.position.x - gb.center.x;
                    float dz = (furnaceFrontWorldZ + 0.012f) - gb.max.z;
                    gaugeInst.transform.position += new Vector3(dx, 0f, dz);
                }

                Transform needleTr = null;
                foreach (Transform ch in gaugeInst.GetComponentsInChildren<Transform>(true))
                {
                    if (ch.name == "Mesh_0.022" || ch.name.IndexOf("Needle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        needleTr = ch;
                        break;
                    }
                }
                var gaugeCtrl = gaugeInst.AddComponent<FurnaceTempGauge>();
                gaugeCtrl.BindFromBuilder(furnaceCtrl, needleTr);
            }

            // Real Chimney Flue (Assets/Models/CC0/kiln_chimney.glb) rising from enlarged Furnace top into overhead HVAC duct!
            float pipeBaseY = Mathf.Max(1.60f, brickKilnTopY - 0.05f);
            float pipeTopY = 2.38f;
            var pipeMat = MakeMat(new Color(0.20f, 0.21f, 0.22f), 0.36f, 0.68f);
            var chimneyGo = SpawnGlb("Assets/Models/CC0/kiln_chimney.glb", kilnSt.transform, new Vector3(0f, pipeBaseY, 0.04f), pipeTopY - pipeBaseY, Quaternion.identity);
            chimneyGo.name = "Furnace_ChimneyFlue";
            FitObjectToExactBounds(chimneyGo, 0.28f, pipeTopY - pipeBaseY, 0.28f, pipeBaseY);
            foreach (var cr in chimneyGo.GetComponentsInChildren<Renderer>(true))
                cr.sharedMaterial = pipeMat;

            // Tray rests squarely on top of the 3 horizontal forged iron rack bars (Y = 0.928 + halfBar 0.011 = 0.939m)!
            kilnSt.SlotAnchor.localPosition = new Vector3(0f, 0.946f, -0.22f);

            // Inner Firebox Flickering Orange Light + Door-Open Warm Spill Light (calibrated to enlarged furnace height!)
            var kilnGlowGo = new GameObject("KilnGlowLight");
            kilnGlowGo.transform.SetParent(kilnSt.transform, false);
            kilnGlowGo.transform.localPosition = new Vector3(0f, 0.96f, -0.14f);
            var kl = kilnGlowGo.AddComponent<Light>();
            kl.type = LightType.Point; kl.lightmapBakeType = LightmapBakeType.Realtime;
            kl.color = new Color(1.0f, 0.44f, 0.10f); kl.range = 3.2f; kl.intensity = 3.0f;
            kilnSt.KilnGlowLight = kl;

            var spillGo = new GameObject("FurnaceDoorSpillLight");
            spillGo.transform.SetParent(kilnSt.transform, false);
            spillGo.transform.localPosition = new Vector3(0f, 0.96f, -0.78f);
            var spillLt = spillGo.AddComponent<Light>();
            spillLt.type = LightType.Point; spillLt.lightmapBakeType = LightmapBakeType.Realtime;
            spillLt.color = new Color(1.0f, 0.48f, 0.12f); spillLt.range = 4.2f; spillLt.intensity = 0f;
            spillLt.enabled = false;

            furnaceCtrl.BindFromBuilder(
                doorHingePivot, latchPivot, furnaceAshTr, ashClueCol, fireboxCol,
                flamePs, emberPs, kl, spillLt, burningLogs, kilnSt, overheatSmokePs);

            // Build Station 2 Real Lower-Shelf Props + Overhead Green Lamp + Rubber Mat (inside [04_Station2_Furnace])
            BuildStation2Blockout(grpStation2, matSt2Grey, matSt2GreyDark, matSt2GreyLight, matSteel);
            // Build Left Alcove / Left Foreground / Right Wall / Right Foreground (inside [05_Side_And_Foreground])
            BuildSideAndForegroundZones(grpSideFg, matOak);

            // Table 1 Left: Station 3 (Glue & Press) — Exact 0.42m tall manual press (0.35-0.45m spec) + 0.145m glue bottle (0.13-0.15m spec), seated flush at benchF1TopY (0.80m)!
            var glueSt = CreateBenchStation("Station_GluePress", grpArchLight, new Vector3(-2.05f, benchF1TopY, -5.45f), StationKind.GlueAndPress, "3. KEO & ÉP NẮP");
            glueSt.transform.localScale = Vector3.one;
            glueSt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (glueSt.TryGetComponent<BoxCollider>(out var glueBc)) glueBc.size = new Vector3(0.65f, 0.55f, 0.72f);
            var gluePressHolder = SpawnGlb("Assets/Art/Models/SM_Station3_GluePress.fbx", glueSt.transform, new Vector3(0f, 0.0f, 0.03f), 0.52f, Quaternion.identity);
            ApplyStation3FbxMaterial(gluePressHolder);
            FitObjectUniformAndGround(gluePressHolder, 0.41f, benchF1TopY, useHeightOnly: true);

            // Unpack FBX instance so we can separate PressBase (static), PressPlate (vertical clamp), and PressScrew (spin + descend)!
            Transform fbxPressBase = null, fbxPressPlate = null, fbxPressScrew = null;
            foreach (Transform t in gluePressHolder.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "PressBase") fbxPressBase = t;
                else if (t.name == "PressPlate") fbxPressPlate = t;
                else if (t.name == "PressScrew") fbxPressScrew = t;
            }

            Vector3 glueSlotLocal = new Vector3(0f, 0.062f, 0.02f);
            if (fbxPressBase != null && fbxPressPlate != null)
            {
                var prefabRoot = PrefabUtility.GetNearestPrefabInstanceRoot(fbxPressPlate.gameObject);
                if (prefabRoot != null)
                    PrefabUtility.UnpackPrefabInstance(prefabRoot, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                var baseRend = fbxPressBase.GetComponent<Renderer>();
                var plateRend = fbxPressPlate.GetComponent<Renderer>();
                var screwRend = fbxPressScrew != null ? fbxPressScrew.GetComponent<Renderer>() : null;

                if (baseRend != null && plateRend != null)
                {
                    Bounds baseB = baseRend.bounds;
                    Bounds plateB = plateRend.bounds;
                    // Exact C-frame bed top & top-arm underside ratios from PressBase mesh geometry (height = 1.7044 units: bed top = +0.21, bridge underside = +1.31)
                    float bedTopWorldY = baseB.min.y + baseB.size.y * (0.21f / 1.7044f);
                    float bridgeBottomWorldY = baseB.min.y + baseB.size.y * (1.31f / 1.7044f);

                    // Place SlotAnchor dead-center underneath PressPlate, resting flush on top of PressBase anvil (+0.014 local = half cedar BaseWood thickness)
                    Vector3 plateCenterLocal = glueSt.transform.InverseTransformPoint(plateB.center);
                    float bedTopLocalY = glueSt.transform.InverseTransformPoint(new Vector3(plateB.center.x, bedTopWorldY, plateB.center.z)).y;
                    glueSlotLocal = new Vector3(plateCenterLocal.x, bedTopLocalY + 0.014f, plateCenterLocal.z);
                    glueSt.SlotAnchor.localPosition = glueSlotLocal;

                    // Raise PressPlate + PressScrew into clean OPEN resting pose just below the overhanging top bridge
                    float openPlateTopWorldY = bridgeBottomWorldY - baseB.size.y * 0.06f;
                    float raiseDeltaWorldY = Mathf.Max(0f, openPlateTopWorldY - plateB.max.y);
                    fbxPressPlate.position += Vector3.up * raiseDeltaWorldY;
                    if (fbxPressScrew != null) fbxPressScrew.position += Vector3.up * raiseDeltaWorldY;

                    Bounds raisedPlateB = plateRend.bounds;
                    Vector3 axisWorldXZ = screwRend != null ? screwRend.bounds.center : raisedPlateB.center;

                    // Carriage pivot moves straight down along Y (holds PressPlate + PressScrewPivot)
                    var pressCarriagePivot = new GameObject("PressCarriagePivot").transform;
                    pressCarriagePivot.SetParent(glueSt.transform, false);
                    pressCarriagePivot.position = new Vector3(axisWorldXZ.x, raisedPlateB.center.y, axisWorldXZ.z);
                    pressCarriagePivot.rotation = glueSt.transform.rotation;
                    fbxPressPlate.SetParent(pressCarriagePivot, true);
                    glueSt.AnimatedLeverOrHead = pressCarriagePivot;

                    if (fbxPressScrew != null && screwRend != null)
                    {
                        Bounds raisedScrewB = screwRend.bounds;
                        // Screw spin pivot sits on the exact vertical axle of the screw shaft (local Y = spin axis)
                        var pressScrewPivot = new GameObject("PressScrewPivot").transform;
                        pressScrewPivot.SetParent(pressCarriagePivot, false);
                        pressScrewPivot.position = new Vector3(raisedScrewB.center.x, raisedScrewB.min.y, raisedScrewB.center.z);
                        pressScrewPivot.rotation = glueSt.transform.rotation;
                        fbxPressScrew.SetParent(pressScrewPivot, true);
                        glueSt.PressScrewSpinPivot = pressScrewPivot;
                    }

                    // Calibrate exact downward stroke so 75% sweet-spot kisses assembled wood top (slotY + 0.042) and 100% clamps tightly to slotY + 0.032
                    float openPlateBottomLocalY = glueSt.transform.InverseTransformPoint(new Vector3(raisedPlateB.center.x, raisedPlateB.min.y, raisedPlateB.center.z)).y;
                    float targetClampedBottomLocalY = glueSlotLocal.y + 0.032f;
                    glueSt.PressStrokeDistance = Mathf.Clamp(openPlateBottomLocalY - targetClampedBottomLocalY, 0.040f, 0.140f);
                }
            }
            else
            {
                glueSt.SlotAnchor.localPosition = glueSlotLocal;
                var pressPlate = SpawnGlb("Assets/Art/Models/SM_Tool_PressPlate.glb", glueSt.transform, new Vector3(0f, 0.140f, 0.03f), 0.29f, Quaternion.identity);
                glueSt.AnimatedLeverOrHead = pressPlate.transform;
            }

            var glueNozzlePivot = new GameObject("GlueNozzlePivot").transform;
            glueNozzlePivot.SetParent(glueSt.transform, false);
            // Rest upright on workbench (exact 0.145m tall per 0.13-0.15m spec, grounded flush at benchF1TopY = 0.80m!)
            glueNozzlePivot.localPosition = new Vector3(glueSlotLocal.x - 0.30f, 0.145f, glueSlotLocal.z - 0.10f);
            glueNozzlePivot.localRotation = Quaternion.Euler(180f, 0f, 0f);
            var glueBottleObj = SpawnRawGlb("Assets/Art/Models/SM_Tool_GlueBottle.glb", glueNozzlePivot, new Vector3(0f, 0.0725f, 0f), 0.060f, Quaternion.Euler(180f, 0f, 0f));
            ApplyAgedGlueGlassMaterial(glueBottleObj);
            FitObjectUniformAndGround(glueNozzlePivot.gameObject, 0.145f, benchF1TopY, useHeightOnly: true);
            glueNozzlePivot.gameObject.SetActive(true);
            glueSt.SecondaryAnimatedPart = glueNozzlePivot;

            // Table 1 Right: Station 4 (Trim & Sand Mini Lathe) — Exact 0.60m long (0.55-0.65m spec), seated flush at benchF1TopY (0.80m)!
            var sandSt = CreateBenchStation("Station_TrimSand", grpArchLight, new Vector3(-1.02f, benchF1TopY, -5.45f), StationKind.TrimAndSand, "4. TIỆN TRÒN BÚT");
            sandSt.transform.localScale = Vector3.one;
            sandSt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (sandSt.TryGetComponent<BoxCollider>(out var sandBc)) sandBc.size = new Vector3(0.68f, 0.55f, 0.72f);
            var sanderHolder = SpawnGlb("Assets/Art/Models/SM_Station4_SandingMachine.glb", sandSt.transform, new Vector3(0f, 0.0f, 0.12f), 0.60f, Quaternion.Euler(0f, -90f, 0f));
            FitObjectUniformAndGround(sanderHolder, 0.60f, benchF1TopY, useHeightOnly: false);
            sanderHolder.name = "SandingMachine";
            Transform sanderDrum = null;
            foreach (Transform t in sanderHolder.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Sander_Drum", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    sanderDrum = t;
                    break;
                }
            }
            sandSt.AnimatedLeverOrHead = sanderDrum != null ? sanderDrum : sanderHolder.transform;
            sandSt.SlotAnchor.localPosition = new Vector3(0f, 0.155f, -0.095f);
            sandSt.DustParticles = CreateDustEmitter(sandSt.transform);

            // Table 2 Left: Station 5 (Paint) — Paint cans exact 0.12m tall (0.10-0.14m spec), seated flush at benchF2TopY (0.80m)!
            var paintSt = CreateBenchStation("Station_PaintFerrule", grpArchLight, new Vector3(0.18f, benchF2TopY, -5.45f), StationKind.PaintAndFerrule, "5. SƠN BÚT CHÌ");
            paintSt.transform.localScale = Vector3.one * 1.35f;
            paintSt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (paintSt.TryGetComponent<BoxCollider>(out var paintBc)) paintBc.size = new Vector3(0.62f, 0.55f, 0.72f);
            var trayRoot = new GameObject("PaintTrayGroup").transform;
            trayRoot.SetParent(paintSt.transform, false);
            trayRoot.localPosition = new Vector3(-0.20f, 0.0f, 0.02f);
            trayRoot.localRotation = Quaternion.Euler(0f, -108f, 0f);
            var paintTrayMesh = SpawnGlb("Assets/Art/Models/SM_Station_PaintTray.glb", trayRoot, Vector3.zero, 0.46f, Quaternion.identity);
            FitObjectUniformAndGround(paintTrayMesh, 0.46f, benchF2TopY, useHeightOnly: false);

            string[] canNames =
            {
                "PaintCan_Yellow", "PaintCan_Red",
                "PaintCan_White",  "PaintCan_Green",
                "PaintCan_Teal",   "PaintCan_Black"
            };
            Vector3[] canOffsets =
            {
                new Vector3(0.038f, 0.006f,  0.048f),
                new Vector3(0.088f, 0.006f,  0.048f),
                new Vector3(0.038f, 0.006f,  0.000f),
                new Vector3(0.088f, 0.006f,  0.000f),
                new Vector3(0.038f, 0.006f, -0.048f),
                new Vector3(0.088f, 0.006f, -0.048f),
            };
            float[] canYaws = { 18f, 105f, 245f, 62f, 302f, 195f };
            for (int ci = 0; ci < canNames.Length; ci++)
            {
                var canGo = SpawnGlb("Assets/Art/Models/SM_Tool_PaintCan.glb", trayRoot, canOffsets[ci], 0.12f, Quaternion.identity);
                canGo.name = canNames[ci];
                canGo.transform.localRotation = Quaternion.Euler(0f, canYaws[ci], 0f);
                FitObjectUniformAndGround(canGo, 0.120f, benchF2TopY + 0.008f, useHeightOnly: true);
            }

            // Tabletop Ferrule & Eraser Wooden Component Bin (exact 0.30m wide x 0.12m tall x 0.20m deep per spec!)
            var ferruleBin = SpawnGlb("Assets/Art/Models/SM_Supply_WoodenCrate.fbx", grpArchLight, new Vector3(0.72f, benchF2TopY, -5.75f), 0.30f, Quaternion.identity);
            ferruleBin.name = "Prop_TabletopFerruleBin";
            FitObjectToExactBounds(ferruleBin, 0.30f, 0.12f, 0.20f, benchF2TopY);

            paintSt.SlotAnchor.localPosition = new Vector3(0.14f, 0.068f, 0.06f);
            var brushPivot = new GameObject("PaintBrushTool").transform;
            brushPivot.SetParent(paintSt.transform, false);
            brushPivot.localPosition = new Vector3(0.33f, 0.032f, 0.03f);
            brushPivot.localRotation = Quaternion.Euler(0f, -12f, -82f);
            SpawnGlb("Assets/Art/Models/SM_Tool_PaintBrush.glb", brushPivot, Vector3.zero, 0.18f, Quaternion.identity);
            paintSt.AnimatedLeverOrHead = brushPivot;

            // Table 2 Right: Station 6 (Inspect & Sharpen) seated flush at benchF2TopY (0.80m)!
            var inspSt = CreateBenchStation("Station_InspectTray", grpArchLight, new Vector3(1.25f, benchF2TopY, -5.45f), StationKind.InspectionTray, "6. GẮN TẨY, CHUỐT & SOI");
            inspSt.transform.localScale = Vector3.one * 1.15f;
            inspSt.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            if (inspSt.TryGetComponent<BoxCollider>(out var inspBc)) inspBc.size = new Vector3(0.62f, 0.55f, 0.72f);
            inspSt.SlotAnchor.localPosition = new Vector3(-0.08f, 0.025f, 0.02f);
            inspSt.DustParticles = CreateDustEmitter(inspSt.transform);
            var sharpPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Station6_PencilSharpener.glb");
            if (sharpPrefab != null)
            {
                var sharpGo = (GameObject)PrefabUtility.InstantiatePrefab(sharpPrefab, inspSt.transform);
                sharpGo.name = "SM_Station6_PencilSharpener";
                sharpGo.transform.localPosition = new Vector3(0.08f, 0.1057f, 0.03f);
                sharpGo.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
                sharpGo.transform.localScale = Vector3.one * 0.195f;
                FitObjectUniformAndGround(sharpGo, 0.22f, benchF2TopY, useHeightOnly: true);
                var crankTr = sharpGo.transform.Find("CrankHandle");
                var trayTr = sharpGo.transform.Find("ShavingsTray");
                inspSt.AnimatedLeverOrHead = crankTr != null ? crankTr : sharpGo.transform;
                inspSt.SecondaryAnimatedPart = trayTr;
            }
            SpawnGlb("Assets/Art/Models/SM_Inspect_Lamp.glb", inspSt.transform, new Vector3(0.50f, 0.0f, 0.35f), 0.44f, Quaternion.Euler(0f, -130f, 0f));
            SpawnGlb("Assets/Art/Models/SM_Inspect_Loupe.glb", inspSt.transform, new Vector3(-0.48f, 0.02f, 0.30f), 0.25f, Quaternion.Euler(0f, 24f, 0f));
            var inspLightGo = new GameObject("InspectSpot");
            inspLightGo.transform.SetParent(inspSt.transform, false);
            inspLightGo.transform.localPosition = new Vector3(0.32f, 0.72f, 0.22f);
            inspLightGo.transform.LookAt(inspSt.transform.position + new Vector3(0f, 0.04f, 0f));
            var il = inspLightGo.AddComponent<Light>();
            il.type = LightType.Spot; il.lightmapBakeType = LightmapBakeType.Mixed;
            il.color = new Color(1.0f, 0.72f, 0.36f); il.range = 3.8f; il.spotAngle = 62f; il.innerSpotAngle = 28f; il.intensity = 7.4f;
            il.shadows = LightShadows.Soft;
            CreateLightCone("InspectCone", inspSt.transform, new Vector3(0.36f, 0.36f, 0.22f), Quaternion.Euler(-22f, -130f, 0f), 0.05f, 0.36f, 0.40f, new Color(1.0f, 0.78f, 0.42f, 0.075f));
            CreatePointLight("InspectSpillLight", inspSt.transform, new Vector3(0.15f, 0.55f, 0.1f), new Color(1f, 0.76f, 0.42f), 3.4f, 1.25f, LightmapBakeType.Baked);
            CreateAmbientDustMotes("InspectDustMotes", inspSt.transform, new Vector3(0.15f, 0.38f, 0.10f), new Vector3(0.85f, 0.50f, 0.85f), new Color(1.0f, 0.82f, 0.48f, 0.30f), 18);

            // Unobstructed Trash Bin placed out in the open near South-West corner (-3.35, -2.75) per user layout!
            var scrapSt = SpawnStation("Station_ScrapBin", grpArchLight, new Vector3(-3.35f, 0f, -2.75f), StationKind.ScrapBin, "PHẾ LIỆU [E]", new Vector3(0.85f, 0.95f, 0.85f));
            SpawnGlb("Assets/Art/Models/SM_Scrap_Bin.glb", scrapSt.transform, Vector3.zero, 0.72f, Quaternion.Euler(0f, 155f, 0f));

            // East Wall (X = +4.45, Z = -1.55): Service Hatch moved right into the former staircase door spot, facing WEST (-X)!
            var delivSt = SpawnStation("Station_DeliveryHatch", grpArchLight, new Vector3(4.12f, 0f, -1.55f), StationKind.DeliveryHatch, "7. CỬA GIAO HÀNG [F]", new Vector3(0.95f, 1.65f, 1.35f));
            var hatchAsset = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Station7_ServiceHatch.glb");
            var hatchRoot = new GameObject("Service_Hatch");
            hatchRoot.transform.SetParent(delivSt.transform, false);
            // Mounted flush into East wall (X=+4.45) at chest height, rotated -90° Y so front bell & shutter face -X cleanly into the room!
            hatchRoot.transform.localPosition = new Vector3(0.32f, 1.38f, 0f);
            hatchRoot.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            hatchRoot.transform.localScale = Vector3.one * 1.25f;
            if (hatchAsset != null)
            {
                var hatchInst = (GameObject)PrefabUtility.InstantiatePrefab(hatchAsset, hatchRoot.transform);
                hatchInst.name = "SM_Station7_ServiceHatch";
                foreach (var c in hatchInst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                var hatchCtrl = hatchRoot.AddComponent<ServiceHatchController>();
                Transform bellRopeTr = null, shutterTr = null;
                foreach (Transform t in hatchInst.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name.IndexOf("Hatch_BellRope", System.StringComparison.OrdinalIgnoreCase) >= 0) bellRopeTr = t;
                    else if (t.name.IndexOf("Hatch_ShutterDoor", System.StringComparison.OrdinalIgnoreCase) >= 0) shutterTr = t;
                }
                if (bellRopeTr != null)
                {
                    var spring = bellRopeTr.gameObject.AddComponent<RopeSpringChain>();
                    spring.CollectBoneChain();
                    var ropeCol = bellRopeTr.gameObject.AddComponent<BoxCollider>();
                    ropeCol.isTrigger = true;
                    ropeCol.center = new Vector3(0f, -0.35f, 0f);
                    ropeCol.size = new Vector3(0.14f, 0.45f, 0.14f);
                    var ropeTrig = bellRopeTr.gameObject.AddComponent<HatchInteractTrigger>();
                    ropeTrig.Configure(hatchCtrl, HatchTriggerPart.BellRope);
                }
                if (shutterTr != null)
                {
                    // Seat shutter 5cm deeper into wall pocket so rigid upward slide disappears cleanly inside Wall_East_AboveHatch (never poking behind bell!)
                    shutterTr.localPosition += new Vector3(0f, 0f, -0.055f);
                    var shutterDoorCol = shutterTr.gameObject.AddComponent<BoxCollider>();
                    shutterDoorCol.isTrigger = true;
                    shutterDoorCol.center = new Vector3(0f, 0.25f, 0f);
                    shutterDoorCol.size = new Vector3(0.62f, 0.54f, 0.14f);
                    var doorTrig = shutterTr.gameObject.AddComponent<HatchInteractTrigger>();
                    doorTrig.Configure(hatchCtrl, HatchTriggerPart.ShutterDoor);
                }
                // TRUE Pitch-Black Unlit Interior Chute Box recessed deep inside the wall cutout (pure black void for creepy hand!)
                var unlitBlack = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color"));
                if (unlitBlack.HasProperty("_BaseColor")) unlitBlack.SetColor("_BaseColor", Color.black);
                if (unlitBlack.HasProperty("_Color")) unlitBlack.SetColor("_Color", Color.black);
                MakeBoxNoCol("Hatch_DarkShaft_Back", hatchRoot.transform, new Vector3(0f, -0.02f, -0.64f), new Vector3(0.76f, 0.78f, 0.04f), unlitBlack);
                MakeBoxNoCol("Hatch_DarkShaft_Left", hatchRoot.transform, new Vector3(-0.36f, -0.02f, -0.34f), new Vector3(0.04f, 0.78f, 0.64f), unlitBlack);
                MakeBoxNoCol("Hatch_DarkShaft_Right", hatchRoot.transform, new Vector3(0.36f, -0.02f, -0.34f), new Vector3(0.04f, 0.78f, 0.64f), unlitBlack);
                MakeBoxNoCol("Hatch_DarkShaft_Top", hatchRoot.transform, new Vector3(0f, 0.35f, -0.34f), new Vector3(0.76f, 0.04f, 0.64f), unlitBlack);
                MakeBoxNoCol("Hatch_DarkShaft_Bottom", hatchRoot.transform, new Vector3(0f, -0.36f, -0.34f), new Vector3(0.76f, 0.04f, 0.64f), unlitBlack);

                // Creepy dark-sleeved delivery hand hidden deep inside the pitch-black chute (reaches cleanly OUT along +Z when bell rings!)
                var deliveryHandPivot = new GameObject("DeliveryHandPivot").transform;
                deliveryHandPivot.SetParent(hatchRoot.transform, false);
                deliveryHandPivot.localPosition = new Vector3(0f, -0.20f, -0.58f);
                deliveryHandPivot.localRotation = Quaternion.identity;
                var handPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/Right_Arm_Rigged.prefab");
                if (handPrefab != null)
                {
                    var handInst = (GameObject)PrefabUtility.InstantiatePrefab(handPrefab, deliveryHandPivot);
                    handInst.name = "DeliveryHand_Arm";
                    handInst.transform.localPosition = new Vector3(0f, 0f, -0.24f);
                    handInst.transform.localRotation = Quaternion.Euler(0f, 0f, -15f);
                    handInst.transform.localScale = Vector3.one * 0.85f;
                    // Render on Default layer 0 so it sits physically inside the world chute behind the shutter
                    foreach (Transform ht in handInst.GetComponentsInChildren<Transform>(true))
                        ht.gameObject.layer = 0;
                    foreach (var hc in handInst.GetComponentsInChildren<Collider>(true))
                        Object.DestroyImmediate(hc);
                }
                deliveryHandPivot.gameObject.SetActive(false);

                hatchCtrl.AutoResolveHierarchy();
            }
            // Rest delivered pencils & lore note directly on the built-in wooden sill of SM_Station7_ServiceHatch.glb!
            delivSt.SlotAnchor.localPosition = new Vector3(0.14f, 0.965f, 0f);
            SpawnGlb("Assets/Art/Models/SM_Quota_Board.glb", grpArchLight, new Vector3(-4.55f, 1.45f, -3.05f), 1.25f, Quaternion.Euler(0f, -90f, 0f));

            // West Wall: Master Circuit Breaker (X=-6.22, Z=0.45)
            var breakerSt = SpawnStation("Station_Breaker", grpArchLight, new Vector3(-6.22f, 0f, 0.45f), StationKind.WallBreaker, "CẦU DAO TỔNG [F]", new Vector3(0.6f, 1.6f, 0.8f));
            SpawnGlb("Assets/Art/Models/SM_Wall_BreakerBox.glb", breakerSt.transform, new Vector3(0f, 1.15f, 0f), 0.73f, Quaternion.identity);
            SpawnGlb("Assets/Art/Models/SM_Wall_Conduit.glb", grpArchLight, new Vector3(-6.26f, 1.45f, 0.45f), 1.68f, Quaternion.Euler(0f, 90f, 0f));
            var bLamp = CreateLampBead("BreakerLed", breakerSt.transform, new Vector3(0.18f, 1.65f, 0f));
            breakerSt.StatusLampRenderer = bLamp;

            // North Wall Industrial Exhaust Fan + Spinning Blades (upper-left of Station 1, inside [02_Station1_Woodworking])
            SpawnGlb("Assets/Art/Models/SM_Wall_ExhaustFan.glb", grpStation1, new Vector3(-5.25f, 1.66f, 4.24f), 0.56f, Quaternion.Euler(0f, 180f, 0f));
            var fanSpinPivot = new GameObject("FanSpinPivot").transform;
            fanSpinPivot.SetParent(grpStation1, false);
            fanSpinPivot.position = new Vector3(-5.25f, 1.94f, 4.175f);
            fanSpinPivot.rotation = Quaternion.Euler(0f, 180f, 0f);
            SpawnGlb("Assets/Art/Models/SM_Wall_FanBlades.glb", fanSpinPivot, new Vector3(0f, -0.20f, 0f), 0.40f, Quaternion.identity);

            // Station 1 Real Model Dressing seated accurately on exact measured benchATopY (inside [02_Station1_Woodworking])!
            BuildStation1GreyBlockout(grpStation1, benchATopY);

            // Persistent Loop Carving on MainWorkbench (visible after Ending A cycle!)
            var carveTm = CreateSign(grpArchLight, new Vector3(0.6f, 0.935f, -5.05f), "Lần thứ 5. Đừng quên cô ấy.", 0.009f);
            carveTm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            carveTm.color = new Color(0.86f, 0.20f, 0.18f);
            carveTm.gameObject.SetActive(false);

            // 6 Physical Lore Clues (Progressive 3-tier reveal across Days 1-7)
            var loreObjs = new GameObject[6];
            loreObjs[0] = SpawnLoreProp("Lore_0_ChuteNote", grpArchLight, new Vector3(4.24f, 0.965f, -1.45f), 0, "GIẤY CỬA GIAO HÀNG #1");
            loreObjs[1] = SpawnLoreProp("Lore_1_BenchLabel", grpStation1, new Vector3(-3.85f, benchATopY + 0.015f, 3.55f), 1, "NHÃN HÀNG RÁCH #2");
            loreObjs[2] = SpawnLoreProp("Lore_2_OldPencil", grpArchLight, new Vector3(1.55f, benchF2TopY + 0.015f, -5.15f), 2, "BÚT #03 (37 LẦN)");
            loreObjs[3] = SpawnLoreProp("Lore_3_LockerCarve", grpArchLight, new Vector3(-7.45f, 0.58f, -2.40f), 3, "VẾT KHẮC HÒM ĐỒ #4");
            loreObjs[4] = SpawnLoreProp("Lore_4_Radio", grpArchLight, new Vector3(7.10f, 0.85f, 0.20f), 4, "BĂNG RADIO #5");
            loreObjs[5] = SpawnLoreProp("Lore_5_CorridorFile", grpArchLight, new Vector3(5.25f, 0.85f, 2.15f), 5, "HỒ SƠ #04 (GRAPHITE)");

            // Player + Camera + Systems (Height=1.75m, Eye Height=1.60m above floor, Camera FOV=65!)
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(-8.2f, 0.875f, -1.2f);
            playerGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.32f;
            var pc = playerGo.AddComponent<PlayerController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.725f, 0f); // 0.875 + 0.725 = exact 1.60m eye height!
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 65f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
            var uac = camGo.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;
            uac.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            uac.antialiasingQuality = AntialiasingQuality.High;
            camGo.AddComponent<AudioListener>();
            pc.CameraTransform = camGo.transform;

            // Real Firewood Log held in the jaws of HeldFurnaceTongs when player picks up a log from beneath the Brick Furnace!
            var heldLogGo = SpawnGlb("Assets/Art/Models/SM_Env_WoodLogStack.glb", camGo.transform, new Vector3(0.22f, -0.18f, 0.72f), 0.30f, Quaternion.Euler(14f, 68f, -12f));
            heldLogGo.name = "HeldFirewoodLog";
            heldLogGo.SetActive(false);
            pc.HeldFirewoodVisual = heldLogGo;

            // 1st-Person Blue Water Can carried when pouring water continuously into Station 2 Mixing Bowl ([F/RMB] open cap -> [Hold LMB] pour)
            var heldWaterCanGo = SpawnGlb("Assets/Art/Models/SM_Supply_WaterJerrycan.glb", camGo.transform, new Vector3(0.29f, -0.24f, 0.48f), 0.28f, Quaternion.Euler(8f, -35f, 4f));
            heldWaterCanGo.name = "HeldWaterCan";
            foreach (var c in heldWaterCanGo.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            var heldCapAnim = heldWaterCanGo.AddComponent<WaterCanCapAnimator>();
            heldCapAnim.ConfigureForHeldCan();
            heldWaterCanGo.SetActive(false);
            pc.HeldWaterCanVisual = heldWaterCanGo;

            // 1st-Person Animated Blacksmith Tongs carried while stoking firewood into Brick Furnace!
            var heldTongsPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_St2_FurnaceTongsGloves.glb");
            if (heldTongsPrefab != null)
            {
                var htRaw = (GameObject)PrefabUtility.InstantiatePrefab(heldTongsPrefab, camGo.transform);
                PrefabUtility.UnpackPrefabInstance(htRaw, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                htRaw.transform.localPosition = Vector3.zero;
                htRaw.transform.localRotation = Quaternion.identity;
                htRaw.transform.localScale = Vector3.one;
                foreach (var c in htRaw.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                Transform hRivet = null, hArmA = null, hArmB = null;
                foreach (Transform ch in htRaw.GetComponentsInChildren<Transform>(true))
                {
                    if (ch.name == "Mesh_0.031") hRivet = ch;
                    else if (ch.name == "Mesh_0.021") hArmA = ch;
                    else if (ch.name == "Mesh_0.022") hArmB = ch;
                }

                if (hRivet != null && hArmA != null && hArmB != null)
                {
                    var heldTongsRoot = new GameObject("HeldFurnaceTongs");
                    heldTongsRoot.transform.SetParent(camGo.transform, false);
                    Vector3 hRivetCenter = hRivet.TryGetComponent<Renderer>(out var hrr) ? hrr.bounds.center : hRivet.position;
                    heldTongsRoot.transform.position = hRivetCenter;
                    heldTongsRoot.transform.rotation = camGo.transform.rotation;

                    var hArmAPivot = new GameObject("TongsArmA_Pivot").transform;
                    hArmAPivot.SetParent(heldTongsRoot.transform, false);
                    hArmAPivot.position = hRivetCenter;
                    hArmAPivot.rotation = heldTongsRoot.transform.rotation;
                    hArmA.SetParent(hArmAPivot, true);

                    var hArmBPivot = new GameObject("TongsArmB_Pivot").transform;
                    hArmBPivot.SetParent(heldTongsRoot.transform, false);
                    hArmBPivot.position = hRivetCenter;
                    hArmBPivot.rotation = heldTongsRoot.transform.rotation;
                    hArmB.SetParent(hArmBPivot, true);

                    hRivet.SetParent(heldTongsRoot.transform, true);

                    // Scale to 0.54m long & pose extending cleanly forward in right-hand FPS view
                    var hRends = heldTongsRoot.GetComponentsInChildren<Renderer>(true);
                    if (hRends.Length > 0)
                    {
                        Bounds hb = hRends[0].bounds;
                        for (int i = 1; i < hRends.Length; i++) hb.Encapsulate(hRends[i].bounds);
                        float maxD = Mathf.Max(0.01f, Mathf.Max(hb.size.x, Mathf.Max(hb.size.y, hb.size.z)));
                        heldTongsRoot.transform.localScale = Vector3.one * (0.54f / maxD);
                    }
                    heldTongsRoot.transform.localPosition = new Vector3(0.24f, -0.22f, 0.56f);
                    heldTongsRoot.transform.localRotation = Quaternion.Euler(10f, 168f, -8f);

                    var htAudio = heldTongsRoot.AddComponent<AudioSource>();
                    htAudio.spatialBlend = 0f;
                    htAudio.playOnAwake = false;
                    var htAnim = heldTongsRoot.AddComponent<FurnaceTongsAnimator>();
                    htAnim.BindFromBuilder(hArmAPivot, hArmBPivot, Vector3.up, -5.6f, 8.4f, worldStand: false);

                    heldTongsRoot.SetActive(false);
                    pc.HeldTongsVisual = heldTongsRoot;
                    pc.HeldTongsAnimator = htAnim;
                }
                Object.DestroyImmediate(htRaw);
            }

            // Worker Glove Right Hand (Art Bible Section 12: Blender-modeled brown/grey industrial glove)
            var gloveGo = new GameObject("WorkerGloveHand");
            gloveGo.transform.SetParent(camGo.transform, false);
            gloveGo.transform.localPosition = new Vector3(0.24f, -0.24f, 0.38f);
            SpawnGlb("Assets/Art/Models/SM_WorkerGloveHand.glb", gloveGo.transform, Vector3.zero, 0.24f, Quaternion.Euler(-10f, 0f, 0f));
            pc.GloveHandTransform = gloveGo.transform;

            var leftGloveGo = new GameObject("LeftWorkerGloveHand");
            leftGloveGo.transform.SetParent(camGo.transform, false);
            leftGloveGo.transform.localPosition = new Vector3(-0.145f, -0.185f, 0.44f);
            leftGloveGo.transform.localScale = new Vector3(-1f, 1f, 1f);
            SpawnGlb("Assets/Art/Models/SM_WorkerGloveHand.glb", leftGloveGo.transform, Vector3.zero, 0.24f, Quaternion.Euler(-10f, 0f, 0f));
            leftGloveGo.SetActive(false);
            pc.LeftGloveHandTransform = leftGloveGo.transform;

            // Rigged FPS Right Arm (Right_Arm.fbx) + URP Overlay ArmsCamera Stack + FPSHandSway + HandPoseController
            FpsArmsSetupTool.SetupFpsArmsOnCamera(cam);

            // Two URP Global Post-Processing Volumes: Gameplay (Priority 0) & FocusMode (Priority 1, adds Depth of Field!)
            var volGo = new GameObject("PostProcessVolume_Gameplay");
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 0f;
            vol.weight = 1f;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, "Assets/Scenes/PencilRoomPostProfile_Gameplay.asset");
            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.value = TonemappingMode.ACES;
            AssetDatabase.AddObjectToAsset(tonemap, profile);
            var split = profile.Add<SplitToning>(true);
            split.shadows.value = new Color(0.24f, 0.23f, 0.19f);    // Warm weathered concrete olive-grey shadows
            split.highlights.value = new Color(0.98f, 0.86f, 0.66f); // Warm tungsten highlights
            split.balance.value = 0f;
            AssetDatabase.AddObjectToAsset(split, profile);
            var bloom = profile.Add<Bloom>(true);
            bloom.intensity.value = 0.20f; bloom.threshold.value = 1.40f; bloom.scatter.value = 0.54f;
            bloom.tint.value = new Color(1.0f, 0.92f, 0.76f);
            AssetDatabase.AddObjectToAsset(bloom, profile);
            var vignette = profile.Add<Vignette>(true);
            vignette.intensity.value = 0.16f; vignette.smoothness.value = 0.45f; vignette.color.value = new Color(0.04f, 0.06f, 0.08f);
            AssetDatabase.AddObjectToAsset(vignette, profile);
            var grain = profile.Add<FilmGrain>(true);
            grain.intensity.value = 0.05f; grain.type.value = FilmGrainLookup.Thin1;
            AssetDatabase.AddObjectToAsset(grain, profile);
            var colAdj = profile.Add<ColorAdjustments>(true);
            colAdj.postExposure.value = 0.55f; colAdj.contrast.value = 10f; colAdj.saturation.value = -8f;
            AssetDatabase.AddObjectToAsset(colAdj, profile);
            var chrom = profile.Add<ChromaticAberration>(true);
            chrom.intensity.value = 0.01f;
            AssetDatabase.AddObjectToAsset(chrom, profile);
            EditorUtility.SetDirty(profile);
            vol.sharedProfile = profile;

            var focusVolGo = new GameObject("PostProcessVolume_FocusMode");
            var focusVol = focusVolGo.AddComponent<Volume>();
            focusVol.isGlobal = true;
            focusVol.priority = 1f;
            focusVol.weight = 0f;
            var focusProfile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(focusProfile, "Assets/Scenes/PencilRoomPostProfile_FocusMode.asset");
            var fDof = focusProfile.Add<DepthOfField>(true);
            fDof.mode.value = DepthOfFieldMode.Gaussian;
            fDof.gaussianStart.value = 0.70f; fDof.gaussianEnd.value = 2.35f; fDof.gaussianMaxRadius.value = 0.72f;
            AssetDatabase.AddObjectToAsset(fDof, focusProfile);
            var fColAdj = focusProfile.Add<ColorAdjustments>(true);
            fColAdj.postExposure.value = 1.05f; fColAdj.contrast.value = 8f; fColAdj.saturation.value = -6f;
            AssetDatabase.AddObjectToAsset(fColAdj, focusProfile);
            var fVig = focusProfile.Add<Vignette>(true);
            fVig.intensity.value = 0.20f; fVig.smoothness.value = 0.46f; fVig.color.value = new Color(0.04f, 0.06f, 0.08f);
            AssetDatabase.AddObjectToAsset(fVig, focusProfile);
            EditorUtility.SetDirty(focusProfile);
            AssetDatabase.SaveAssets();
            focusVol.sharedProfile = focusProfile;

            var sysGo = new GameObject("PencilRoomSystem");
            sysGo.AddComponent<PencilRoomAudio>();

            var uiGo = new GameObject("UI_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var uiCanvas = uiGo.GetComponent<Canvas>();
            uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            uiCanvas.sortingOrder = 20;
            var uiScaler = uiGo.GetComponent<CanvasScaler>();
            uiScaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            uiScaler.referenceResolution = new Vector2(1920f, 1080f);
            uiScaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            uiScaler.matchWidthOrHeight = 0.5f;
            uiGo.AddComponent<UIManager>();
            var hud = uiGo.AddComponent<PencilRoomHud>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var gm = sysGo.AddComponent<PencilRoomGameManager>();
            gm.Player = pc;
            gm.Hud = hud;
            gm.CeilingFluorescents = lightsList.ToArray();
            gm.CorridorDoorLeaf = doorLeaf;
            gm.BasementHatchLid = hatchLid;
            gm.LorePropObjects = loreObjs;
            gm.BenchCarvingTextMesh = carveTm;
            gm.DeliveryReturnSpawn = delivSt.SlotAnchor;
            gm.GlobalPostVolume = vol;
            gm.FocusModePostVolume = focusVol;
            gm.LinhPaintingProp = linhPainting;
            gm.LinhMemoryLight = linhLt;
            gm.MemoryFlowerProp = flowerProp;
            gm.ExhaustFanBlades = fanSpinPivot;
            gm.ProfessorStealth = profStealth;
            gm.ChaseGlueBarrelProp = glueBarrel;
            gm.ChaseGluePuddleVisual = gluePuddle;
            gm.ChaseGraphiteSackProp = graphSack;
            gm.ChaseGraphiteCloudVisual = graphCloud;
            gm.BasementSonChains = sonChains;
            gm.BasementBulbLight = basementBulb;
            gm.BasementExitLight = exitLight;
            gm.GraphiteScoopPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Tool_PowderScoop.glb");
            gm.ClayPaddlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Supply_ClayBucket.glb");
            gm.WaterLadlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Tool_WaterLadle.glb");
            gm.LeadBakingTrayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_St2_LeadBakingTray.glb");

            EnhanceGlbPbrMaterials(room, texCedarNrm, texCedarMask, texSteelNrm, texSteelMask, texWallNrm, texWallMask);
            MarkArchitecturalStaticGI(room);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[PencilRoomBuilder] Built Underground The Pencil Room scene cleanly.");
        }

        public static void BuildAndCaptureCutaway()
        {
            BuildScene();
            var ceil = GameObject.Find("Ceiling_Group");
            if (ceil != null) ceil.SetActive(false);

            var camGo = new GameObject("TempCutawayCam");
            camGo.transform.position = new Vector3(0.0f, 24.5f, -3.5f);
            camGo.transform.LookAt(new Vector3(0.0f, 0.5f, -0.8f));
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 36f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.06f, 0.08f, 0.11f, 1f);
            cam.nearClipPlane = 0.2f;
            cam.farClipPlane = 80f;

            // Add soft top fill directional light for cutaway readability
            var fillGo = new GameObject("TempCutawayFill");
            fillGo.transform.rotation = Quaternion.Euler(58f, -25f, 0f);
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.intensity = 1.15f;
            fill.color = new Color(0.95f, 0.96f, 1.0f);

            int w = 1440, h = 810;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(fillGo);

            const string outPath = @"C:\Users\clgam\.gemini\antigravity\brain\f344384b-1b2e-4c8c-87e4-c351f24ca79c\workshop_cutaway_verify.png";
            System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);

            if (ceil != null) ceil.SetActive(true);
            var scene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[PencilRoomBuilder] Captured cutaway preview at: " + outPath);
        }

        [MenuItem("The Pencil Room/Bake Workshop Lighting")]
        public static void BakeWorkshopLighting()
        {
            var scene = EditorSceneManager.GetActiveScene();
            const string lsPath = "Assets/Settings/WorkshopLighting.lighting";
            var ls = AssetDatabase.LoadAssetAtPath<LightingSettings>(lsPath);
            if (ls == null)
            {
                ls = new LightingSettings { name = "WorkshopLighting" };
                AssetDatabase.CreateAsset(ls, lsPath);
            }
#pragma warning disable CS0618
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
#pragma warning restore CS0618
            ls.lightmapResolution = 16f;
            ls.maxBounces = 2;
            ls.mixedBakeMode = MixedLightingMode.Shadowmask;
            ls.ao = true;
            ls.aoMaxDistance = 1.4f;
            ls.aoExponentDirect = 0.35f;
            ls.aoExponentIndirect = 1.25f;
            ls.filteringMode = LightingSettings.FilterMode.Auto;
            ls.bakedGI = true;
            EditorUtility.SetDirty(ls);
            AssetDatabase.SaveAssets();

            Lightmapping.SetLightingSettingsForScene(scene, ls);
            Lightmapping.Clear();
            Lightmapping.Bake();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[PencilRoomBuilder] Baked Workshop Lightmaps successfully.");
        }

        private static WorkStation SpawnStation(string name, Transform parent, Vector3 pos, StationKind kind, string label, Vector3 colSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, colSize.y * 0.5f, 0f);
            bc.size = colSize;

            var slot = new GameObject("SlotAnchor").transform;
            slot.SetParent(go.transform, false);
            slot.localPosition = new Vector3(0f, 0.96f, 0f);

            var ws = go.AddComponent<WorkStation>();
            ws.Kind = kind;
            ws.SlotAnchor = slot;
            // Diegetic UI: no floating 3D signs above stations; player sees HUD prompt on look + physical wall boards.
            return ws;
        }

        private static WorkStation CreateBenchStation(string name, Transform parent, Vector3 pos, StationKind kind, string label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true; // Raycast-only interaction trigger; physical blocking is handled strictly by the Workbench collider so player can stand flush at the table!
            bc.center = new Vector3(0f, 0.22f, 0f);
            bc.size = new Vector3(1.30f, 0.56f, 1.05f);

            var slot = new GameObject("SlotAnchor").transform;
            slot.SetParent(go.transform, false);
            slot.localPosition = new Vector3(0f, 0.04f, 0f);

            var ws = go.AddComponent<WorkStation>();
            ws.Kind = kind;
            ws.SlotAnchor = slot;
            ws.DustParticles = CreateDustEmitter(go.transform);
            // Diegetic UI: no floating 3D bench signs; rely on HUD interact prompt when looking at the station.
            return ws;
        }

        private static GameObject SpawnRawGlb(string path, Transform parent, Vector3 localPos, float scale, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return MakeBoxNoCol("FallbackRaw", parent, localPos, Vector3.one * 0.02f, MakeMat(Color.gray));
            var holder = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = rot;
            holder.transform.localScale = Vector3.one * scale;
            PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            return holder;
        }

        private static void CreateSupplyCrate(string name, Transform parent, Vector3 pos, StationKind kind, string label, string glbPath, Quaternion? rot = null)
        {
            var ws = SpawnStation(name, parent, pos, kind, label, new Vector3(1.2f, 1.15f, 1.2f));
            SpawnGlb("Assets/Art/Models/SM_Wood_Pallet.glb", ws.transform, Vector3.zero, 1.18f, Quaternion.identity);
            SpawnGlb(glbPath, ws.transform, new Vector3(0f, 0.14f, 0f), 0.85f, rot ?? Quaternion.identity);
        }

        private static GameObject SpawnLoreProp(string name, Transform parent, Vector3 pos, int idx, string label)
        {
            var ws = SpawnStation(name, parent, pos, StationKind.LoreClueProp, "", new Vector3(0.6f, 0.45f, 0.6f));
            ws.LoreIndex = idx;
            string glb = idx switch
            {
                0 or 1 => "Assets/Art/Models/SM_Lore_BurntPhotoNote.glb",
                2 => "Assets/Art/Models/SM_Lore_OldInspectBook.glb",
                3 => "Assets/Art/Models/SM_Lore_ClipboardNote.glb",
                4 => "Assets/Art/Models/SM_Lore_TapeRecorder.glb",
                _ => "Assets/Art/Models/SM_Lore_DossierFolder.glb"
            };
            float sz = idx switch { 2 => 0.34f, 3 or 4 => 0.30f, 5 => 0.28f, _ => 0.24f };
            SpawnGlb(glb, ws.transform, Vector3.zero, sz, Quaternion.Euler(0f, 180f, 0f));
            return ws.gameObject;
        }

        private static Renderer CreateLampBead(string name, Transform parent, Vector3 localPos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * 0.16f;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MakeMat(Color.green, 0.8f, 0f, Color.green);
            return r;
        }

        private static ParticleSystem CreateDustEmitter(Transform parent)
        {
            var go = new GameObject("DustParticles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false; m.loop = false;
            m.startLifetime = 0.52f; m.startSpeed = 1.45f; m.startSize = 0.018f;
            m.gravityModifier = 0.78f;
            m.startColor = new Color(0.84f, 0.66f, 0.42f);
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 36f;
            sh.radius = 0.04f;
            var em = ps.emission; em.enabled = false;
            return ps;
        }

        private static void CreateFurnaceFireVFX(Transform parent, Vector3 localPos, out ParticleSystem flamePs, out ParticleSystem emberPs, out ParticleSystem overheatSmokePs)
        {
            // Persistent soft radial glow particle texture + URP Particles/Unlit additive material
            const string texPath = "Assets/Art/Textures/T_SoftFireParticle.png";
            var glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (glowTex == null)
            {
                const int sz = 64;
                var t2d = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                float half = (sz - 1) * 0.5f;
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                        float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                        px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                t2d.SetPixels32(px);
                t2d.Apply();
                System.IO.Directory.CreateDirectory("Assets/Art/Textures");
                System.IO.File.WriteAllBytes(texPath, t2d.EncodeToPNG());
                Object.DestroyImmediate(t2d);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp != null) { imp.alphaIsTransparency = true; imp.SaveAndReimport(); }
                glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            // Force URP Particle shader on flameMat in case an old cached Built-in shader material existed on disk!
            const string matPath = "Assets/Art/Materials/M_FurnaceFlameParticle.mat";
            var flameMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                          ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (flameMat == null)
            {
                flameMat = new Material(pShader);
                System.IO.Directory.CreateDirectory("Assets/Art/Materials");
                AssetDatabase.CreateAsset(flameMat, matPath);
            }
            if (pShader != null && flameMat.shader != pShader)
                flameMat.shader = pShader;
            if (flameMat.HasProperty("_Surface")) flameMat.SetFloat("_Surface", 1f);
            if (flameMat.HasProperty("_Blend")) flameMat.SetFloat("_Blend", 1f); // Additive
            if (flameMat.HasProperty("_SrcBlend")) flameMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (flameMat.HasProperty("_DstBlend")) flameMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (flameMat.HasProperty("_ZWrite")) flameMat.SetFloat("_ZWrite", 0f);
            flameMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            flameMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            flameMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (glowTex != null)
            {
                if (flameMat.HasProperty("_BaseMap")) flameMat.SetTexture("_BaseMap", glowTex);
                if (flameMat.HasProperty("_MainTex")) flameMat.SetTexture("_MainTex", glowTex);
            }
            if (flameMat.HasProperty("_BaseColor")) flameMat.SetColor("_BaseColor", Color.white);
            if (flameMat.HasProperty("_Color")) flameMat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(flameMat);
            AssetDatabase.SaveAssets();

            // 1. Rising warm orange-yellow flame wisps inside firebox
            var fGo = new GameObject("Furnace_FlameVFX");
            fGo.transform.SetParent(parent, false);
            fGo.transform.localPosition = localPos;
            flamePs = fGo.AddComponent<ParticleSystem>();
            var fMain = flamePs.main;
            fMain.loop = true;
            fMain.playOnAwake = true;
            fMain.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            fMain.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.52f);
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            fMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.72f, 0.18f, 0.88f), new Color(1.0f, 0.34f, 0.05f, 0.82f));
            fMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            fMain.maxParticles = 80;
            var fEm = flamePs.emission;
            fEm.rateOverTime = 16f;
            var fShape = flamePs.shape;
            fShape.shapeType = ParticleSystemShapeType.Box;
            fShape.scale = new Vector3(0.32f, 0.04f, 0.24f);
            var fSol = flamePs.sizeOverLifetime;
            fSol.enabled = true;
            fSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.0f, 1f, 0.15f));
            var fRend = fGo.GetComponent<ParticleSystemRenderer>();
            fRend.sharedMaterial = flameMat;

            // 2. Tiny glowing orange-gold rising embers & sparks
            var eGo = new GameObject("Furnace_EmberVFX");
            eGo.transform.SetParent(parent, false);
            eGo.transform.localPosition = localPos + new Vector3(0f, 0.04f, -0.02f);
            emberPs = eGo.AddComponent<ParticleSystem>();
            var eMain = emberPs.main;
            eMain.loop = true;
            eMain.playOnAwake = true;
            eMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            eMain.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            eMain.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            eMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.85f, 0.35f, 1f), new Color(1.0f, 0.35f, 0.06f, 0.95f));
            eMain.gravityModifier = -0.06f;
            eMain.simulationSpace = ParticleSystemSimulationSpace.World;
            eMain.maxParticles = 60;
            var eEm = emberPs.emission;
            eEm.rateOverTime = 9f;
            var eShape = emberPs.shape;
            eShape.shapeType = ParticleSystemShapeType.Box;
            eShape.scale = new Vector3(0.34f, 0.06f, 0.22f);
            var eNoise = emberPs.noise;
            eNoise.enabled = true;
            eNoise.strength = 0.22f;
            eNoise.frequency = 1.4f;
            var eRend = eGo.GetComponent<ParticleSystemRenderer>();
            eRend.sharedMaterial = flameMat;

            // 3. Dark Black Overheat Smoke billowing out of door slats whenever temperature exceeds 550°C (Red Zone!)
            const string smokeMatPath = "Assets/Art/Materials/M_FurnaceOverheatSmoke.mat";
            var smokeMat = AssetDatabase.LoadAssetAtPath<Material>(smokeMatPath);
            if (smokeMat == null)
            {
                Shader sShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                              ?? Shader.Find("Particles/Standard Unlit")
                              ?? Shader.Find("Sprites/Default");
                smokeMat = new Material(sShader);
                if (smokeMat.HasProperty("_Surface")) smokeMat.SetFloat("_Surface", 1f);
                if (smokeMat.HasProperty("_Blend")) smokeMat.SetFloat("_Blend", 0f); // Alpha blend for dark smoke!
                if (smokeMat.HasProperty("_SrcBlend")) smokeMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (smokeMat.HasProperty("_DstBlend")) smokeMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (smokeMat.HasProperty("_ZWrite")) smokeMat.SetFloat("_ZWrite", 0f);
                smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                smokeMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (glowTex != null)
                {
                    if (smokeMat.HasProperty("_BaseMap")) smokeMat.SetTexture("_BaseMap", glowTex);
                    if (smokeMat.HasProperty("_MainTex")) smokeMat.SetTexture("_MainTex", glowTex);
                }
                if (smokeMat.HasProperty("_BaseColor")) smokeMat.SetColor("_BaseColor", Color.white);
                if (smokeMat.HasProperty("_Color")) smokeMat.SetColor("_Color", Color.white);
                AssetDatabase.CreateAsset(smokeMat, smokeMatPath);
                AssetDatabase.SaveAssets();
            }

            var sGo = new GameObject("Furnace_OverheatSmokeVFX");
            sGo.transform.SetParent(parent, false);
            sGo.transform.localPosition = localPos + new Vector3(0f, 0.34f, -0.34f);
            overheatSmokePs = sGo.AddComponent<ParticleSystem>();
            var sMain = overheatSmokePs.main;
            sMain.loop = true;
            sMain.playOnAwake = true;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.5f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.24f, 0.55f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            sMain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.08f, 0.08f, 0.09f, 0.78f), new Color(0.18f, 0.16f, 0.15f, 0.55f));
            sMain.gravityModifier = -0.14f;
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.maxParticles = 90;
            var sEm = overheatSmokePs.emission;
            sEm.rateOverTime = 0f; // Activated dynamically by FurnaceController when CurrentTemperatureC > 550°C
            var sShape = overheatSmokePs.shape;
            sShape.shapeType = ParticleSystemShapeType.Box;
            sShape.scale = new Vector3(0.42f, 0.14f, 0.08f);
            var sSol = overheatSmokePs.sizeOverLifetime;
            sSol.enabled = true;
            sSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.65f, 1f, 2.1f));
            var sRend = sGo.GetComponent<ParticleSystemRenderer>();
            sRend.sharedMaterial = smokeMat;
        }

        private static TextMesh CreateSign(Transform parent, Vector3 localPos, string txt, float charSize = 0.013f)
        {
            var go = new GameObject("Sign_" + txt);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = txt;
            tm.characterSize = charSize;
            tm.fontSize = 34;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.95f, 0.88f, 0.62f);
            tm.fontStyle = FontStyle.Bold;
            return tm;
        }

        private static float GetVisualTopY(GameObject go, float fallbackY)
        {
            if (go == null) return fallbackY;
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs == null || rs.Length == 0) return fallbackY;
            float maxY = rs[0].bounds.max.y;
            for (int i = 1; i < rs.Length; i++)
                if (rs[i].bounds.max.y > maxY) maxY = rs[i].bounds.max.y;
            return maxY;
        }

        private static GameObject SpawnFittedBench(string path, Transform parent, Vector3 localPos, float targetW, float targetH, float targetD, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return MakeBoxNoCol("FallbackBench", parent, localPos + Vector3.up * (targetH * 0.5f), new Vector3(targetW, targetH, targetD), MakeMat(Color.gray));
            var holder = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = Quaternion.identity;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                // Scale on axis-aligned holder (identity rot) so Blender -90° X child rotation NEVER swaps Y/Z axes!
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                float sx = b.size.x > 0.001f ? targetW / b.size.x : 1f;
                float sy = b.size.y > 0.001f ? targetH / b.size.y : 1f;
                float sz = b.size.z > 0.001f ? targetD / b.size.z : 1f;
                holder.transform.localScale = new Vector3(sx, sy, sz);

                Bounds sb = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
                inst.transform.position += new Vector3(
                    holder.transform.position.x - sb.center.x,
                    holder.transform.position.y - sb.min.y,
                    holder.transform.position.z - sb.center.z);
            }
            // Rotate 180Y so Workbench_Drawer faces OUTWARD toward the player on every bench!
            holder.transform.localRotation = rot * Quaternion.Euler(0f, 180f, 0f);

            // Wire interactive wooden drawer animation (WorkshopDrawerController) + trigger collider on Workbench_Drawer!
            Transform drawerTr = null;
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Workbench_Drawer", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    drawerTr = t;
                    break;
                }
            }
            if (drawerTr != null)
            {
                var drawerCol = drawerTr.gameObject.AddComponent<BoxCollider>();
                drawerCol.isTrigger = true;
                var ctrl = holder.AddComponent<WorkshopDrawerController>();
                ctrl.AutoResolveDrawer();
            }

            return holder;
        }

        private static GameObject SpawnGlb(string path, Transform parent, Vector3 localPos, float targetHeight, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return MakeBoxNoCol("Fallback", parent, localPos, Vector3.one * targetHeight, MakeMat(Color.gray));
            var holder = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = rot;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                float maxDim = Mathf.Max(0.001f, b.size.x, b.size.y, b.size.z);
                float sc = targetHeight / maxDim;
                inst.transform.localScale *= sc;
                Bounds sb = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
                inst.transform.position += new Vector3(
                    holder.transform.position.x - sb.center.x,
                    holder.transform.position.y - sb.min.y,
                    holder.transform.position.z - sb.center.z);
            }
            return holder;
        }

        /// <summary>
        /// Căn chỉnh kích thước thực tế qua Renderer.bounds.size về đúng kích thước X/Y/Z mục tiêu (m)
        /// và đặt đáy vật thể (bounds.min.y) chạm khít mặt sàn/bàn groundWorldY.
        /// </summary>
        private static void FitObjectToExactBounds(GameObject go, float targetX, float targetY, float targetZ, float groundWorldY)
        {
            if (go == null) return;
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float sx = (targetX > 0f && b.size.x > 0.0005f) ? targetX / b.size.x : 1f;
            float sy = (targetY > 0f && b.size.y > 0.0005f) ? targetY / b.size.y : 1f;
            float sz = (targetZ > 0f && b.size.z > 0.0005f) ? targetZ / b.size.z : 1f;
            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(sx, sy, sz));
            Bounds sb = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
            go.transform.position += new Vector3(0f, groundWorldY - sb.min.y, 0f);
        }

        /// <summary>
        /// Scale đồng đều theo CẠNH DÀI NHẤT (Max) hoặc theo chiều cao Y (useHeightOnly=true),
        /// sau đó căn đáy vật thể (bounds.min.y) chạm khít groundWorldY.
        /// </summary>
        private static void FitObjectUniformAndGround(GameObject go, float targetMeters, float groundWorldY, bool useHeightOnly = false)
        {
            if (go == null) return;
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float current = useHeightOnly ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (current > 0.0005f)
            {
                float factor = targetMeters / current;
                go.transform.localScale *= factor;
            }
            Bounds sb = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
            go.transform.position += new Vector3(0f, groundWorldY - sb.min.y, 0f);
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        private static GameObject MakeBoxNoCol(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = MakeBox(name, parent, pos, scale, mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Light CreatePointLight(string name, Transform parent, Vector3 pos, Color col, float range, float intensity, LightmapBakeType bakeType = LightmapBakeType.Mixed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.lightmapBakeType = bakeType;
            lt.color = col;
            lt.range = range;
            lt.intensity = intensity;
            return lt;
        }

        private static Texture2D _coneGradTex;

        private static Texture2D GetOrCreateConeGradientTex()
        {
            if (_coneGradTex != null) return _coneGradTex;
            const string path = "Assets/Art/Textures/T_LightCone_Grad.png";
            _coneGradTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (_coneGradTex != null) return _coneGradTex;

            var tex = new Texture2D(1, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                float t = y / 31f; // y=0 bottom edge (alpha=0), y=31 top near bulb (alpha=1)
                float a = Mathf.Pow(t, 1.85f);
                tex.SetPixel(0, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            _coneGradTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return _coneGradTex;
        }

        private static void CreateLightCone(string name, Transform parent, Vector3 localPos, Quaternion rot, float topRadius, float bottomRadius, float height, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;

            int segs = 20;
            var mesh = new Mesh();
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float ang = i * (2f * Mathf.PI / segs);
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                float u = i / (float)segs;
                verts[i] = new Vector3(c * topRadius, 0f, s * topRadius);
                verts[i + segs + 1] = new Vector3(c * bottomRadius, -height, s * bottomRadius);
                uvs[i] = new Vector2(u, 0.92f);
                uvs[i + segs + 1] = new Vector2(u, 0f);
            }
            for (int i = 0; i < segs; i++)
            {
                int t = i * 6;
                tris[t] = i; tris[t + 1] = i + 1; tris[t + 2] = i + segs + 1;
                tris[t + 3] = i + 1; tris[t + 4] = i + segs + 2; tris[t + 5] = i + segs + 1;
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            var mat = new Material(sh);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // Additive
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var grad = GetOrCreateConeGradientTex();
            if (grad != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", grad);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(col.r, col.g, col.b, col.a * 0.48f));
            mr.sharedMaterial = mat;
        }

        private static void CreateAmbientDustMotes(string name, Transform parent, Vector3 pos, Vector3 boxSize, Color? tint = null, int maxParticles = 28)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var r = ps.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            var mMat = new Material(sh);
            mMat.SetFloat("_Surface", 1f);
            mMat.SetFloat("_Blend", 0f);
            mMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mMat.SetInt("_ZWrite", 0);
            mMat.SetOverrideTag("RenderType", "Transparent");
            mMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Color dustCol = tint ?? new Color(1f, 0.84f, 0.52f, 0.30f);
            if (mMat.HasProperty("_BaseColor")) mMat.SetColor("_BaseColor", dustCol);
            r.sharedMaterial = mMat;

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.015f, 0.045f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.007f, 0.016f);
            main.startColor = dustCol;
            main.gravityModifier = -0.003f;
            var shMod = ps.shape;
            shMod.enabled = true;
            shMod.shapeType = ParticleSystemShapeType.Box;
            shMod.scale = boxSize;
            var em = ps.emission;
            em.rateOverTime = Mathf.Max(3.5f, maxParticles * 0.16f);
        }

        private static Material MakeMat(
            Color col, float smooth = 0.25f, float metal = 0f, Color? emission = null,
            Texture2D mainTex = null, Vector2? texScale = null,
            Texture2D normalTex = null, float bumpScale = 1.0f, Texture2D maskTex = null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(s);
            if (mainTex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", mainTex);
                m.mainTexture = mainTex;
                if (texScale.HasValue)
                {
                    if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", texScale.Value);
                    m.mainTextureScale = texScale.Value;
                }
            }
            if (normalTex != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normalTex);
                if (texScale.HasValue) m.SetTextureScale("_BumpMap", texScale.Value);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (maskTex != null && m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", maskTex);
                if (texScale.HasValue) m.SetTextureScale("_MetallicGlossMap", texScale.Value);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                // Keep caller's `smooth` as URP's Smoothness multiplier over _MetallicGlossMap.a
            }
            if (maskTex != null && m.HasProperty("_OcclusionMap"))
            {
                m.SetTexture("_OcclusionMap", maskTex);
                if (texScale.HasValue) m.SetTextureScale("_OcclusionMap", texScale.Value);
                if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.85f);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (emission.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }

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

        private static void BuildWoodTrolley(Transform parent, Vector3 pos, Material matSteel, Material matOak)
        {
            var root = new GameObject("Prop_WoodTrolley").transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(0f, -18f, 0f);

            // Flatbed metal deck + 4 caster wheels + push handle
            MakeBox("TrolleyDeck", root, new Vector3(0f, 0.20f, 0f), new Vector3(1.15f, 0.08f, 0.72f), matSteel);
            foreach (float wx in new[] { -0.46f, 0.46f })
                foreach (float wz in new[] { -0.28f, 0.28f })
                    MakeBoxNoCol("Wheel", root, new Vector3(wx, 0.08f, wz), new Vector3(0.14f, 0.16f, 0.08f), matSteel);
            MakeBoxNoCol("HandlePostL", root, new Vector3(0.54f, 0.62f, -0.28f), new Vector3(0.04f, 0.80f, 0.04f), matSteel);
            MakeBoxNoCol("HandlePostR", root, new Vector3(0.54f, 0.62f, 0.28f), new Vector3(0.04f, 0.80f, 0.04f), matSteel);
            MakeBoxNoCol("HandleBar", root, new Vector3(0.54f, 1.00f, 0f), new Vector3(0.04f, 0.04f, 0.60f), matSteel);

            // Neatly stacked cedar wood planks on trolley
            for (int layer = 0; layer < 4; layer++)
                MakeBoxNoCol($"TimberLayer_{layer}", root, new Vector3(-0.04f, 0.28f + layer * 0.095f, 0f), new Vector3(0.96f, 0.082f, 0.58f), matOak);
        }

        private static void BuildBunkBed2Tier(Transform parent, Material matSteel, Material matBed, Material matPillow)
        {
            // 4 corner steel posts (2.05m tall)
            foreach (float px in new[] { -0.52f, 0.52f })
                foreach (float pz in new[] { -1.02f, 1.02f })
                    MakeBox("BunkPost", parent, new Vector3(px, 1.02f, pz), new Vector3(0.06f, 2.04f, 0.06f), matSteel);

            // Lower bunk frame + mattress + pillow (Y = 0.42m)
            MakeBox("LowerFrame", parent, new Vector3(0f, 0.36f, 0f), new Vector3(1.06f, 0.08f, 2.06f), matSteel);
            MakeBox("LowerMattress", parent, new Vector3(0f, 0.48f, 0f), new Vector3(0.98f, 0.16f, 1.96f), matBed);
            MakeBoxNoCol("LowerPillow", parent, new Vector3(0f, 0.60f, 0.72f), new Vector3(0.68f, 0.11f, 0.36f), matPillow);

            // Upper bunk frame + mattress + pillow + safety rail (Y = 1.44m)
            MakeBox("UpperFrame", parent, new Vector3(0f, 1.38f, 0f), new Vector3(1.06f, 0.08f, 2.06f), matSteel);
            MakeBox("UpperMattress", parent, new Vector3(0f, 1.50f, 0f), new Vector3(0.98f, 0.16f, 1.96f), matBed);
            MakeBoxNoCol("UpperPillow", parent, new Vector3(0f, 1.62f, 0.72f), new Vector3(0.68f, 0.11f, 0.36f), matPillow);
            MakeBoxNoCol("UpperGuardRail", parent, new Vector3(0.52f, 1.72f, 0.15f), new Vector3(0.04f, 0.05f, 1.35f), matSteel);

            // Side metal climbing ladder on +X side
            MakeBoxNoCol("LadderRailA", parent, new Vector3(0.56f, 0.92f, -0.52f), new Vector3(0.04f, 1.84f, 0.04f), matSteel);
            MakeBoxNoCol("LadderRailB", parent, new Vector3(0.56f, 0.92f, -0.92f), new Vector3(0.04f, 1.84f, 0.04f), matSteel);
            for (int r = 0; r < 5; r++)
                MakeBoxNoCol($"LadderRung_{r}", parent, new Vector3(0.56f, 0.28f + r * 0.32f, -0.72f), new Vector3(0.04f, 0.04f, 0.40f), matSteel);
        }

        private static void BuildArchiveInterior(Transform room, Material matSteel, Material matOak, Material matPaper, Material matRed, Material matYellow)
        {
            // Archive Room spans East-North X: +4.6..+9.4, Z: -0.6..+3.4 (Exact Top-Down Blueprint: Rack on North Wall, Desk on South!)
            var archRoot = new GameObject("Archive_Interior").transform;
            archRoot.SetParent(room, false);

            var matDarkSteel = MakeMat(new Color(0.20f, 0.22f, 0.25f), 0.45f, 0.65f);
            var matBrass = MakeMat(new Color(0.86f, 0.68f, 0.26f), 0.72f, 0.85f, new Color(0.28f, 0.20f, 0.05f));

            // 1. North-Wall 3-Tier Metal Emotion Shelf (X=7.20, Z=2.92) holding 6 Sealed Emotion Boxes (#01-#06) + Empty #07 Slot!
            var shelfSt = SpawnStation("Archive_EmotionShelf", archRoot, new Vector3(7.20f, 0f, 2.92f), StationKind.ArchiveEmotionSlot,
                "KỆ CẢM XÚC #01–#07 [E/F]", new Vector3(3.10f, 1.90f, 0.75f));
            foreach (float sx in new[] { -1.45f, 1.45f })
                foreach (float sz in new[] { -0.26f, 0.26f })
                    MakeBoxNoCol("ShelfPost", shelfSt.transform, new Vector3(sx, 0.92f, sz), new Vector3(0.05f, 1.84f, 0.05f), matDarkSteel);
            foreach (float sy in new[] { 0.14f, 0.82f, 1.48f })
                MakeBox("ShelfTier", shelfSt.transform, new Vector3(0f, sy, 0f), new Vector3(2.96f, 0.04f, 0.56f), matSteel);

            string[] boxLabels = { "#01 VUI", "#02 BUỒN", "#03 GIẬN DỮ", "#04 SỢ HÃI", "#05 GHÊ TỞM", "#06 NGẠC NHIÊN" };
            Color[] boxColors =
            {
                new Color(0.88f, 0.74f, 0.26f),
                new Color(0.32f, 0.50f, 0.72f),
                new Color(0.72f, 0.22f, 0.20f),
                new Color(0.46f, 0.36f, 0.58f),
                new Color(0.34f, 0.52f, 0.32f),
                new Color(0.82f, 0.48f, 0.22f)
            };
            Vector3[] boxLocalPos =
            {
                new Vector3(-1.00f, 1.66f, -0.02f),
                new Vector3(-0.30f, 1.66f, -0.02f),
                new Vector3( 0.40f, 1.66f, -0.02f),
                new Vector3(-1.00f, 1.00f, -0.02f),
                new Vector3(-0.30f, 1.00f, -0.02f),
                new Vector3( 0.40f, 1.00f, -0.02f)
            };
            for (int i = 0; i < 6; i++)
            {
                var boxMat = MakeMat(new Color(0.62f, 0.50f, 0.34f), 0.22f, 0.05f);
                var bandMat = MakeMat(boxColors[i], 0.35f, 0.05f);
                // Archive Cardboard Boxes #01-#06: exact 0.38m wide (0.35-0.40m spec) x 0.30m tall x 0.32m deep!
                var boxGo = MakeBoxNoCol($"EmotionBox_{i + 1:00}", shelfSt.transform, boxLocalPos[i], new Vector3(0.38f, 0.30f, 0.32f), boxMat);
                if (i == 5) boxGo.transform.localRotation = Quaternion.Euler(0f, 9f, 0f);
                MakeBoxNoCol("SealTape", boxGo.transform, new Vector3(0f, 0f, -0.165f), new Vector3(0.35f, 0.07f, 0.012f), bandMat);
                var tm = CreateSign(boxGo.transform, new Vector3(0f, 0.04f, -0.180f), boxLabels[i], 0.009f);
                tm.color = boxColors[i];
            }

            // Empty Slot #07 — ÂN HẬN (ĐANG XỬ LÝ) on right side of shelf with pulsing red LED
            var slot7Plaque = MakeBoxNoCol("Archive_EmotionSlot07", shelfSt.transform, new Vector3(1.08f, 1.66f, -0.22f), new Vector3(0.54f, 0.22f, 0.03f), matDarkSteel);
            var tm7 = CreateSign(slot7Plaque.transform, new Vector3(0f, 0f, -0.025f), "#07 — ÂN HẬN\n(ĐANG XỬ LÝ)", 0.0095f);
            tm7.color = new Color(0.98f, 0.32f, 0.26f);
            var slot7Led = CreateLampBead("Slot07Led", shelfSt.transform, new Vector3(1.08f, 1.82f, -0.25f));
            if (slot7Led != null)
            {
                var lm = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                lm.SetColor("_BaseColor", new Color(0.98f, 0.24f, 0.20f));
                lm.EnableKeyword("_EMISSION");
                lm.SetColor("_EmissionColor", new Color(0.98f, 0.24f, 0.20f) * 2.4f);
                slot7Led.sharedMaterial = lm;
            }

            // 2. South Study Desk (exact 0.80m height!) + Industrial Chair + Monitor (0.52m) + Keyboard (0.42m) + Breaker Key (0.11m) + A4 File #06 (0.21x0.30m)
            var archDeskCol = MakeBox("Archive_NorthDesk", archRoot, new Vector3(7.10f, 0.40f, -0.02f), new Vector3(1.45f, 0.80f, 0.85f), matOak);
            archDeskCol.GetComponent<Renderer>().enabled = false;
            var archDeskVis = SpawnFittedBench("Assets/Art/Models/SM_Env_WorkshopTable.glb", archRoot, new Vector3(7.10f, 0f, -0.02f), 1.45f, 0.80f, 0.85f, Quaternion.Euler(0f, 180f, 0f));
            float archTopY = GetVisualTopY(archDeskVis, 0.80f);
            SpawnGlb("Assets/Art/Models/SM_Chair_Industrial.glb", archRoot, new Vector3(7.10f, 0f, 0.85f), 0.82f, Quaternion.Euler(0f, 180f, 0f));

            // Archive Computer Monitor (exact 0.52m wide per 0.50-0.55m spec) & Keyboard (exact 0.42m wide) grounded flush at archTopY (0.80m)!
            var monitorRoot = new GameObject("Archive_Monitor").transform;
            monitorRoot.SetParent(archRoot, false);
            monitorRoot.position = new Vector3(7.10f, archTopY, -0.24f);
            MakeBoxNoCol("MonitorBase", monitorRoot, new Vector3(0f, 0.010f, 0f), new Vector3(0.22f, 0.020f, 0.16f), matDarkSteel);
            MakeBoxNoCol("MonitorStand", monitorRoot, new Vector3(0f, 0.070f, -0.03f), new Vector3(0.06f, 0.11f, 0.05f), matDarkSteel);
            MakeBoxNoCol("MonitorBezel", monitorRoot, new Vector3(0f, 0.265f, 0f), new Vector3(0.52f, 0.32f, 0.05f), matDarkSteel);
            MakeBoxNoCol("MonitorScreen", monitorRoot, new Vector3(0f, 0.265f, 0.026f), new Vector3(0.47f, 0.27f, 0.004f), MakeMat(new Color(0.08f, 0.18f, 0.14f), 0.7f, 0.1f, new Color(0.10f, 0.34f, 0.22f) * 0.9f));

            var keyboardGo = MakeBoxNoCol("Archive_Keyboard", archRoot, new Vector3(7.10f, archTopY + 0.012f, 0.02f), new Vector3(0.42f, 0.024f, 0.15f), matDarkSteel);

            // Breaker Key: exact 0.11m longest length (0.08-0.12m spec!), grounded flush at archTopY (0.80m)!
            var keySt = SpawnStation("Archive_BreakerKey", archRoot, new Vector3(7.52f, archTopY, 0.10f), StationKind.ArchiveBreakerKey,
                "CHÌA KHÓA CẦU DAO [E/F]", new Vector3(0.32f, 0.25f, 0.32f));
            MakeBoxNoCol("KeyBow", keySt.transform, new Vector3(-0.022f, 0.008f, 0f), new Vector3(0.032f, 0.012f, 0.032f), matBrass);
            MakeBoxNoCol("KeyBlade", keySt.transform, new Vector3(0.024f, 0.008f, 0f), new Vector3(0.064f, 0.008f, 0.014f), matBrass);
            MakeBoxNoCol("KeyTag", keySt.transform, new Vector3(-0.052f, 0.007f, 0.012f), new Vector3(0.036f, 0.008f, 0.024f), matYellow);
            FitObjectUniformAndGround(keySt.gameObject, 0.11f, archTopY, useHeightOnly: false);

            // File #06: exact A4 footprint (0.21m x 0.30m), grounded flush at archTopY (0.80m)!
            var fileSt = SpawnStation("Archive_File06", archRoot, new Vector3(6.62f, archTopY, 0.04f), StationKind.ArchiveFile06,
                "HỒ SƠ #06 — ĐÃ XỬ LÝ [E/F]", new Vector3(0.40f, 0.25f, 0.40f));
            MakeBoxNoCol("FolderBase", fileSt.transform, new Vector3(0f, 0.012f, 0f), new Vector3(0.21f, 0.024f, 0.30f), matPaper);
            MakeBoxNoCol("RedStampStripe", fileSt.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.16f, 0.004f, 0.045f), matRed);

            // 3. Tall Grey Metal Filing Cabinet on South-East corner + 2 Hiding Spots
            MakeBox("Archive_TallCabinetE", archRoot, new Vector3(8.80f, 0.78f, 0.25f), new Vector3(0.62f, 1.56f, 0.72f), matDarkSteel);
            SpawnStation("Archive_HideCabinet_W", archRoot, new Vector3(5.35f, 0f, 2.25f), StationKind.ArchiveHideSpot,
                "CHỖ NẤP GÓC TƯỜNG [F / Ctrl]", new Vector3(0.95f, 1.60f, 0.95f));
            SpawnStation("Archive_HideDesk_E", archRoot, new Vector3(8.55f, 0f, 1.85f), StationKind.ArchiveHideSpot,
                "CHỖ NẤP SAU TỦ HỒ SƠ [F / Ctrl]", new Vector3(0.95f, 1.60f, 0.95f));
        }

        private static ProfessorStealthController BuildProfessorSilhouette(Transform room)
        {
            var profGo = new GameObject("Professor_Silhouette");
            profGo.transform.SetParent(room, false);
            profGo.transform.position = new Vector3(5.6f, 0f, 4.15f);

            var matCoat = MakeMat(new Color(0.06f, 0.07f, 0.09f), 0.18f, 0.05f);
            var matGlasses = MakeMat(new Color(0.85f, 0.92f, 0.98f), 0.95f, 0.1f, new Color(0.55f, 0.68f, 0.78f) * 1.6f);

            // Tall backlit silhouette (1.88m): long coat, shoulders, head, subtle glinting glasses
            MakeBoxNoCol("CoatLower", profGo.transform, new Vector3(0f, 0.56f, 0f), new Vector3(0.46f, 1.12f, 0.30f), matCoat);
            MakeBoxNoCol("Torso", profGo.transform, new Vector3(0f, 1.32f, 0f), new Vector3(0.52f, 0.52f, 0.28f), matCoat);
            var headPivot = new GameObject("HeadAndLightPivot").transform;
            headPivot.SetParent(profGo.transform, false);
            headPivot.localPosition = new Vector3(0f, 1.72f, 0f);
            MakeBoxNoCol("Head", headPivot, Vector3.zero, new Vector3(0.24f, 0.28f, 0.24f), matCoat);
            MakeBoxNoCol("GlassesL", headPivot, new Vector3(-0.055f, 0.02f, 0.125f), new Vector3(0.065f, 0.032f, 0.015f), matGlasses);
            MakeBoxNoCol("GlassesR", headPivot, new Vector3(0.055f, 0.02f, 0.125f), new Vector3(0.065f, 0.032f, 0.015f), matGlasses);

            // Sweeping Flashlight SpotLight
            var flashGo = new GameObject("ProfessorFlashlight");
            flashGo.transform.SetParent(headPivot, false);
            flashGo.transform.localPosition = new Vector3(0.22f, -0.35f, 0.24f);
            flashGo.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.color = new Color(0.95f, 0.92f, 0.76f);
            flash.range = 8.5f;
            flash.spotAngle = 48f;
            flash.innerSpotAngle = 22f;
            flash.intensity = 9.0f;
            flash.shadows = LightShadows.Soft;

            // Eerie cool backlit rim light behind shoulders
            var rimGo = new GameObject("ProfessorRimLight");
            rimGo.transform.SetParent(profGo.transform, false);
            rimGo.transform.localPosition = new Vector3(0f, 1.55f, -0.42f);
            var rim = rimGo.AddComponent<Light>();
            rim.type = LightType.Point;
            rim.color = new Color(0.52f, 0.72f, 0.88f);
            rim.range = 2.6f;
            rim.intensity = 2.2f;

            var ctrl = profGo.AddComponent<ProfessorStealthController>();
            ctrl.HeadAndLightPivot = headPivot;
            ctrl.Flashlight = flash;
            ctrl.BacklitRimLight = rim;
            return ctrl;
        }

        private static void BuildDay7ChaseObstacles(
            Transform room, Material matYellow, Material matGraphite, Material matSteel,
            out GameObject glueBarrel, out GameObject gluePuddle, out GameObject graphSack, out GameObject graphCloud)
        {
            var chaseRoot = new GameObject("Day7_ChaseObstacles").transform;
            chaseRoot.SetParent(room, false);
            chaseRoot.gameObject.SetActive(false); // Hidden from workshop floor (removes yellow cylinder & black sphere placeholders)

            // Obstacle 1: Industrial Glue Drum in center-west aisle (-2.55, 0, 0.65) -> spills sticky amber puddle!
            var glueSt = SpawnStation("Chase_GlueBarrel", chaseRoot, new Vector3(-2.55f, 0f, 0.65f), StationKind.ChaseGlueObstacle,
                "THÙNG KEO [E/F]", new Vector3(0.95f, 1.15f, 0.95f));
            var matAmberGlue = MakeMat(new Color(0.92f, 0.66f, 0.16f), 0.78f, 0.05f, new Color(0.28f, 0.16f, 0.02f));
            glueBarrel = new GameObject("GlueBarrelVisual");
            glueBarrel.transform.SetParent(glueSt.transform, false);
            var drum = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            drum.name = "GlueDrumCyl";
            drum.transform.SetParent(glueBarrel.transform, false);
            drum.transform.localPosition = new Vector3(0f, 0.44f, 0f);
            drum.transform.localScale = new Vector3(0.56f, 0.44f, 0.56f);
            UnityEngine.Object.DestroyImmediate(drum.GetComponent<Collider>());
            drum.GetComponent<Renderer>().sharedMaterial = matYellow;
            MakeBoxNoCol("GlueRim", glueBarrel.transform, new Vector3(0f, 0.88f, 0f), new Vector3(0.58f, 0.04f, 0.58f), matSteel);

            gluePuddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            gluePuddle.name = "GluePuddleVisual";
            gluePuddle.transform.SetParent(glueSt.transform, false);
            gluePuddle.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            gluePuddle.transform.localScale = new Vector3(2.55f, 0.012f, 2.35f);
            UnityEngine.Object.DestroyImmediate(gluePuddle.GetComponent<Collider>());
            gluePuddle.GetComponent<Renderer>().sharedMaterial = matAmberGlue;
            gluePuddle.SetActive(false);

            // Obstacle 2: Graphite Powder Sack near Zone B/D aisle (1.45, 0, 1.35) -> bursts blinding dust cloud!
            var graphSt = SpawnStation("Chase_GraphiteSack", chaseRoot, new Vector3(1.45f, 0f, 1.35f), StationKind.ChaseGraphiteObstacle,
                "BAO BỘT CHÌ [E/F]", new Vector3(0.95f, 1.05f, 0.95f));
            var matDustCloud = MakeMat(new Color(0.14f, 0.14f, 0.16f), 0.05f, 0f);
            graphSack = new GameObject("GraphiteSackVisual");
            graphSack.transform.SetParent(graphSt.transform, false);
            var sack = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sack.name = "SackBody";
            sack.transform.SetParent(graphSack.transform, false);
            sack.transform.localPosition = new Vector3(0f, 0.36f, 0f);
            sack.transform.localScale = new Vector3(0.68f, 0.72f, 0.58f);
            UnityEngine.Object.DestroyImmediate(sack.GetComponent<Collider>());
            sack.GetComponent<Renderer>().sharedMaterial = matGraphite;

            graphCloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            graphCloud.name = "GraphiteCloudVisual";
            graphCloud.transform.SetParent(graphSt.transform, false);
            graphCloud.transform.localPosition = new Vector3(0f, 1.15f, 0f);
            graphCloud.transform.localScale = new Vector3(2.8f, 1.9f, 2.8f);
            UnityEngine.Object.DestroyImmediate(graphCloud.GetComponent<Collider>());
            graphCloud.GetComponent<Renderer>().sharedMaterial = matDustCloud;
            graphCloud.SetActive(false);
        }

        private static void BuildBasementClimaxRoom(
            Transform room, Material matFloor, Material matWall, Material matSteel, Material matPaper, Material matRed, Material matGraphite,
            out GameObject sonChains, out Light basementBulb, out Light exitLight)
        {
            // Sub-basement directly underneath the North-East zone (Floor Y = -5.50m, Ceiling Y = -2.30m)
            var baseRoot = new GameObject("Basement_Room").transform;
            baseRoot.SetParent(room, false);
            const float floorY = -5.50f;

            MakeBox("Basement_Floor", baseRoot, new Vector3(3.8f, floorY - 0.25f, 3.6f), new Vector3(8.2f, 0.5f, 7.6f), matFloor);
            MakeBox("Basement_Ceiling", baseRoot, new Vector3(3.8f, floorY + 3.20f, 3.6f), new Vector3(8.2f, 0.4f, 7.6f), matWall);
            MakeBox("Basement_WallS", baseRoot, new Vector3(3.8f, floorY + 1.6f, -0.15f), new Vector3(8.2f, 3.4f, 0.4f), matWall);
            MakeBox("Basement_WallN", baseRoot, new Vector3(3.8f, floorY + 1.6f, 7.35f), new Vector3(8.2f, 3.4f, 0.4f), matWall);
            MakeBox("Basement_WallW", baseRoot, new Vector3(-0.25f, floorY + 1.6f, 3.6f), new Vector3(0.4f, 3.4f, 7.6f), matWall);
            MakeBox("Basement_WallE", baseRoot, new Vector3(7.85f, floorY + 1.6f, 3.6f), new Vector3(0.4f, 3.4f, 7.6f), matWall);

            // Overhead locked hatch frame (where the Professor bangs from above)
            MakeBoxNoCol("Basement_LockedHatchOverhead", baseRoot, new Vector3(3.8f, floorY + 2.98f, 1.35f), new Vector3(1.5f, 0.12f, 1.5f), matSteel);

            // Dim cold ceiling bulb (warms up when #07 pencil is snapped!)
            var bulbGo = new GameObject("BasementBulbLight");
            bulbGo.transform.SetParent(baseRoot, false);
            bulbGo.transform.position = new Vector3(3.8f, floorY + 2.75f, 4.1f);
            basementBulb = bulbGo.AddComponent<Light>();
            basementBulb.type = LightType.Point;
            basementBulb.color = new Color(0.72f, 0.80f, 0.88f);
            basementBulb.range = 10.5f;
            basementBulb.intensity = 4.6f;

            // Scribbled graphite & red drawings plastered across North & West walls
            for (int i = 0; i < 6; i++)
            {
                float px = 1.0f + i * 1.12f;
                float py = floorY + 1.25f + (i % 2 == 0 ? 0.25f : -0.18f);
                var sheet = MakeBoxNoCol($"Basement_WallDrawing_N{i}", baseRoot, new Vector3(px, py, 7.12f), new Vector3(0.72f, 0.54f, 0.02f), matPaper);
                sheet.transform.localRotation = Quaternion.Euler(0f, 0f, (i % 2 == 0 ? 4f : -6f));
                // Scribbled charcoal/red lines on the paper
                MakeBoxNoCol("ScribbleA", sheet.transform, new Vector3(0f, 0.05f, -0.014f), new Vector3(0.48f, 0.04f, 0.005f), i >= 3 ? matRed : matGraphite);
                MakeBoxNoCol("ScribbleB", sheet.transform, new Vector3(-0.08f, -0.08f, -0.014f), new Vector3(0.36f, 0.03f, 0.005f), matGraphite);
            }
            for (int i = 0; i < 3; i++)
            {
                var sheetW = MakeBoxNoCol($"Basement_WallDrawing_W{i}", baseRoot, new Vector3(-0.02f, floorY + 1.35f + (i == 1 ? 0.22f : -0.1f), 2.4f + i * 1.6f), new Vector3(0.02f, 0.56f, 0.74f), matPaper);
                MakeBoxNoCol("ScribbleW", sheetW.transform, new Vector3(0.014f, 0f, 0f), new Vector3(0.005f, 0.04f, 0.48f), matRed);
            }

            // 1. Cracked #06 Worker Badge on the floor near entry (2.55, floorY, 2.35)
            var badgeSt = SpawnStation("Basement_Badge06", baseRoot, new Vector3(2.55f, floorY, 2.35f), StationKind.BasementBadge06,
                "THẺ CÔNG NHÂN #06 (NỨT VỠ) [E/F]", new Vector3(0.55f, 0.45f, 0.55f));
            MakeBoxNoCol("BadgeCard", badgeSt.transform, new Vector3(0f, 0.015f, 0f), new Vector3(0.16f, 0.012f, 0.22f), matPaper);
            MakeBoxNoCol("BadgeCrack", badgeSt.transform, new Vector3(0f, 0.024f, 0f), new Vector3(0.14f, 0.006f, 0.02f), matRed);

            // 2. Chained Frightened Teenage Son huddled on a chair near North Wall (3.8, floorY, 5.65)
            var sonSt = SpawnStation("Basement_ChainedSon", baseRoot, new Vector3(3.8f, floorY, 5.65f), StationKind.BasementChainedSon,
                "CẬU THIẾU NIÊN BỊ XÍCH [E/F]", new Vector3(1.45f, 1.65f, 1.45f));
            // Industrial chair facing -Z (SM_Chair_Industrial backrest is on +Z, so identity faces -Z toward the player!)
            var sonChairPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Chair_Industrial.glb");
            if (sonChairPrefab != null)
            {
                var chairGo = (GameObject)PrefabUtility.InstantiatePrefab(sonChairPrefab, sonSt.transform);
                chairGo.name = "Basement_SonChair";
                chairGo.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                chairGo.transform.localRotation = Quaternion.identity;
                chairGo.transform.localScale = Vector3.one * 1.05f;
                foreach (var c in chairGo.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);
            }
            // Rigged Dung.glb character posed deeply slumped forward on the chair
            var sonPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Basement_Son.glb");
            if (sonPrefab != null)
            {
                var sonModel = (GameObject)PrefabUtility.InstantiatePrefab(sonPrefab, sonSt.transform);
                sonModel.name = "SM_Basement_Son";
                sonModel.transform.localPosition = new Vector3(0f, 0f, 0.04f);
                sonModel.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                sonModel.transform.localScale = Vector3.one * 0.86f;
                var poseCtrl = sonModel.AddComponent<BasementSonPoseController>();
                poseCtrl.ResolveAndCaptureBind();
                poseCtrl.ApplySlumpedPose(0f, false);
            }

            // Iron Chain linking ankle to North wall anchor (hidden when unlocked!)
            sonChains = new GameObject("Basement_SonChains");
            sonChains.transform.SetParent(sonSt.transform, false);
            MakeBoxNoCol("WallAnchorRing", sonChains.transform, new Vector3(0.35f, 0.22f, 1.35f), new Vector3(0.14f, 0.14f, 0.10f), matSteel);
            var chainBar = MakeBoxNoCol("ChainLinkLine", sonChains.transform, new Vector3(0.24f, 0.14f, 0.62f), new Vector3(0.05f, 0.05f, 1.48f), matSteel);
            chainBar.transform.localRotation = Quaternion.Euler(4f, 10f, 0f);
            MakeBoxNoCol("AnkleCuff", sonChains.transform, new Vector3(0.14f, 0.10f, -0.10f), new Vector3(0.12f, 0.08f, 0.12f), matSteel);

            // 3. Basement Emergency Exit Door on East Wall (7.55, floorY, 3.60)
            var exitSt = SpawnStation("Basement_ExitDoor", baseRoot, new Vector3(7.55f, floorY, 3.60f), StationKind.BasementExitDoor,
                "CỬA THOÁT HIỂM TẦNG HẦM [E/F]", new Vector3(0.55f, 2.35f, 1.45f));
            MakeBoxNoCol("ExitDoorFrame", exitSt.transform, new Vector3(0.06f, 1.15f, 0f), new Vector3(0.12f, 2.30f, 1.28f), matSteel);
            var exitLtGo = new GameObject("BasementExitLight");
            exitLtGo.transform.SetParent(exitSt.transform, false);
            exitLtGo.transform.localPosition = new Vector3(-0.35f, 2.45f, 0f);
            exitLight = exitLtGo.AddComponent<Light>();
            exitLight.type = LightType.Point;
            exitLight.color = new Color(0.95f, 0.24f, 0.20f); // Red until unlocked, turns bright green when chains unlocked!
            exitLight.range = 4.2f;
            exitLight.intensity = 2.6f;
        }
    }
}
