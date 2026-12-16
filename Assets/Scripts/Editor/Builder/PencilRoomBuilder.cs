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
    public static partial class PencilRoomBuilder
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
            // Build Complete 1:1m Modular Room Architecture Kit ([00_Modular_RoomKit]) & 20 Matte-Grey Hero Asset Blockouts ([06_Hero_Asset_Blockout])
            BuildModularRoomKitAndHeroBlockout(room.transform, grpArchLight, matConcreteWall, matConcreteDark, matSteel, matOak);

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


        private static Texture2D _coneGradTex;


    }
}
