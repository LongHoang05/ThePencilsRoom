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

            // =========================================================================
            // EXACT 1:1 TOP-DOWN BLUEPRINT FLOORPLAN
            // West Wing: Phòng Nghỉ #07 (X: -10.4..-6.4, Z: -3.2..+0.8)
            // Main Hall: X: -6.4..+4.6, Z: -3.2..+4.4 + South Bay X: -2.8..+4.6, Z: -6.2..-3.2
            // East-North: Kho Lưu Trữ Archive (X: +4.6..+9.4, Z: -0.6..+3.4)
            // East-South: Cầu Thang Lên Nhà (X: +4.6..+10.6, Z: -2.6..-0.6, climbing +X!)
            // =========================================================================
            // 1. Floors
            MakeBox("Floor_Dorm", room.transform, new Vector3(-8.40f, -0.25f, -1.20f), new Vector3(4.2f, 0.5f, 4.2f), matConcreteDark);
            MakeBox("Floor_MainUpper", room.transform, new Vector3(-0.90f, -0.25f, 0.60f), new Vector3(11.2f, 0.5f, 7.8f), matConcreteFloor);
            MakeBox("Floor_MainSouthBay", room.transform, new Vector3(0.90f, -0.25f, -4.70f), new Vector3(7.6f, 0.5f, 3.2f), matConcreteFloor);
            MakeBox("Floor_Archive", room.transform, new Vector3(7.00f, -0.25f, 1.40f), new Vector3(5.0f, 0.5f, 4.2f), matConcreteDark);
            MakeBox("Floor_StairsBase", room.transform, new Vector3(7.60f, -0.25f, -1.60f), new Vector3(6.2f, 0.5f, 2.2f), matConcreteDark);

            var ceilingGroup = new GameObject("Ceiling_Group").transform;
            ceilingGroup.SetParent(room.transform, false);
            // Trần xưởng ngầm chuẩn thực tế cao đúng 2.50m so với mặt sàn (bounds.min.y = 2.500m)
            MakeBox("Ceiling_Main", ceilingGroup, new Vector3(0.0f, 2.70f, -0.8f), new Vector3(21.6f, 0.40f, 11.4f), matCeiling);

            // 2. Perimeter Concrete Walls (Exact 2.50m height, Doorways 2.05m tall x 0.95m wide!)
            // --- Phòng Nghỉ #07 (West Wing: X -10.4..-6.4, Z -3.2..+0.8) ---
            MakeBox("Wall_Dorm_West", room.transform, new Vector3(-10.45f, 1.25f, -1.20f), new Vector3(0.32f, 2.50f, 4.3f), matConcreteWall);
            MakeBox("Wall_Dorm_North", room.transform, new Vector3(-8.40f, 1.25f, 0.85f), new Vector3(4.3f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Wall_Dorm_South", room.transform, new Vector3(-8.40f, 1.25f, -3.25f), new Vector3(4.3f, 2.50f, 0.32f), matConcreteWall);
            // Dorm East Divider Wall at X = -6.40 with Doorway 0.95m wide x 2.05m tall at Z = -1.55 (opening Z -2.025..-1.075)
            MakeBox("Wall_Dorm_EastS", room.transform, new Vector3(-6.40f, 1.25f, -2.6375f), new Vector3(0.28f, 2.50f, 1.225f), matConcreteWall);
            MakeBox("Wall_Dorm_EastN", room.transform, new Vector3(-6.40f, 1.25f, 1.6875f), new Vector3(0.28f, 2.50f, 5.525f), matConcreteWall);
            MakeBox("Wall_Dorm_DoorLintel", room.transform, new Vector3(-6.40f, 2.275f, -1.55f), new Vector3(0.28f, 0.45f, 0.99f), matConcreteWall);
            var dormDoorLeaf = MakeBoxNoCol("Dorm_OpenDoorLeaf", room.transform, new Vector3(-6.62f, 1.025f, -2.42f), new Vector3(0.95f, 2.05f, 0.06f), matOak);
            dormDoorLeaf.transform.localRotation = Quaternion.Euler(0f, 82f, 0f);
            // Industrial dark steel Dorm doorway frame (0.95m wide x 2.05m tall)
            var matDormFrame = MakeMat(new Color(0.24f, 0.25f, 0.26f), 0.32f, 0.55f);
            MakeBoxNoCol("Dorm_DoorGlowL", room.transform, new Vector3(-6.24f, 1.025f, -2.025f), new Vector3(0.06f, 2.05f, 0.06f), matDormFrame);
            MakeBoxNoCol("Dorm_DoorGlowR", room.transform, new Vector3(-6.24f, 1.025f, -1.075f), new Vector3(0.06f, 2.05f, 0.06f), matDormFrame);
            MakeBoxNoCol("Dorm_DoorGlowTop", room.transform, new Vector3(-6.24f, 2.075f, -1.55f), new Vector3(0.06f, 0.06f, 1.01f), matDormFrame);
            CreatePointLight("DormDoorWarmGlow", room.transform, new Vector3(-6.85f, 1.80f, -1.55f), new Color(0.84f, 0.88f, 0.90f), 3.6f, 1.1f, LightmapBakeType.Baked);

            // --- Main Hall North & South Stepped Walls (2.50m ceiling height) ---
            MakeBox("Wall_Main_North", room.transform, new Vector3(-0.90f, 1.25f, 4.45f), new Vector3(11.3f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Wall_Main_SouthWest", room.transform, new Vector3(-4.60f, 1.25f, -3.25f), new Vector3(3.8f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Wall_Delivery_West", room.transform, new Vector3(-2.85f, 1.25f, -4.75f), new Vector3(0.32f, 2.50f, 3.2f), matConcreteWall);
            MakeBox("Wall_Main_SouthFinish", room.transform, new Vector3(0.90f, 1.25f, -6.25f), new Vector3(7.8f, 2.50f, 0.32f), matConcreteWall);

            // --- Main Hall East Wall at X = +4.60 with Archive Door (0.95m x 2.05m at Z=+0.95) & Pass-Through Opening for Delivery Hatch (Z=-1.55)! ---
            MakeBox("Wall_East_NorthSeg", room.transform, new Vector3(4.60f, 1.25f, 2.9375f), new Vector3(0.30f, 2.50f, 3.025f), matConcreteWall);
            MakeBox("Wall_East_ArchiveHeader", room.transform, new Vector3(4.60f, 2.275f, 0.95f), new Vector3(0.30f, 0.45f, 0.98f), matConcreteWall);
            MakeBox("Wall_East_NorthOfHatch", room.transform, new Vector3(4.60f, 1.25f, -0.3525f), new Vector3(0.30f, 2.50f, 1.655f), matConcreteWall);
            MakeBox("Wall_East_SouthOfHatch", room.transform, new Vector3(4.60f, 1.25f, -4.085f), new Vector3(0.30f, 2.50f, 4.33f), matConcreteWall);
            MakeBox("Wall_East_BelowHatch", room.transform, new Vector3(4.60f, 0.45f, -1.55f), new Vector3(0.30f, 0.90f, 0.76f), matConcreteWall);
            MakeBox("Wall_East_AboveHatch", room.transform, new Vector3(4.60f, 2.05f, -1.55f), new Vector3(0.30f, 0.90f, 0.76f), matConcreteWall);

            // --- Archive Room Outer Walls (2.50m tall, Staircase Doorway 0.95m x 2.05m at X=+5.55, Z=-0.60!) ---
            MakeBox("Wall_Archive_North", room.transform, new Vector3(7.00f, 1.25f, 3.45f), new Vector3(5.0f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Wall_Archive_East", room.transform, new Vector3(9.45f, 1.25f, 1.40f), new Vector3(0.32f, 2.50f, 4.3f), matConcreteWall);
            MakeBox("Wall_Archive_SouthL", room.transform, new Vector3(4.8375f, 1.25f, -0.60f), new Vector3(0.475f, 2.50f, 0.28f), matConcreteWall);
            MakeBox("Wall_Archive_SouthR", room.transform, new Vector3(7.7375f, 1.25f, -0.60f), new Vector3(3.425f, 2.50f, 0.28f), matConcreteWall);
            MakeBox("Wall_Archive_StairsHeader", room.transform, new Vector3(5.55f, 2.275f, -0.60f), new Vector3(0.98f, 0.45f, 0.28f), matConcreteWall);

            // --- Staircase Up to Mansion (East-South: X +4.6..+10.6, Z -2.6..-0.6, landing at X 4.7..6.2 then 12 steps climbing EAST +X!) ---
            var stairsUpRoot = new GameObject("Stairwell_UpToMansion").transform;
            stairsUpRoot.SetParent(room.transform, false);
            MakeBox("Stairwell_WallS", stairsUpRoot, new Vector3(7.60f, 1.25f, -2.60f), new Vector3(6.2f, 2.50f, 0.32f), matConcreteWall);
            MakeBox("Stairwell_WallE", stairsUpRoot, new Vector3(10.65f, 1.65f, -1.60f), new Vector3(0.32f, 3.30f, 2.3f), matConcreteWall);
            MakeBoxNoCol("Stairwell_Handrail", stairsUpRoot, new Vector3(8.15f, 1.85f, -0.82f), new Vector3(4.0f, 0.06f, 0.06f), matSteel);
            for (int si = 0; si < 12; si++)
            {
                float sx = 6.35f + si * 0.34f;
                float sy = 0.14f + si * 0.25f;
                MakeBox($"StairStep_{si}", stairsUpRoot, new Vector3(sx, sy, -1.60f), new Vector3(0.36f, 0.25f, 1.72f), matConcreteDark);
            }

            // Weathered Dark Industrial Steel Door Frame on Archive Door (replaces harsh neon-red glow so Station 2 corner matches gritty concrete bunker!)
            var matDoorIronFrame = MakeMat(new Color(0.18f, 0.19f, 0.20f), 0.34f, 0.62f);
            var matRedGlow = MakeMat(new Color(0.75f, 0.16f, 0.12f), 0.7f, 0f, new Color(0.85f, 0.14f, 0.10f) * 1.4f);
            MakeBoxNoCol("Archive_DoorRedGlowL", room.transform, new Vector3(4.42f, 1.025f, 0.475f), new Vector3(0.06f, 2.05f, 0.06f), matDoorIronFrame);
            MakeBoxNoCol("Archive_DoorRedGlowR", room.transform, new Vector3(4.42f, 1.025f, 1.425f), new Vector3(0.06f, 2.05f, 0.06f), matDoorIronFrame);
            MakeBoxNoCol("Archive_DoorRedGlowTop", room.transform, new Vector3(4.42f, 2.06f, 0.95f), new Vector3(0.06f, 0.06f, 1.01f), matDoorIronFrame);
            MakeBoxNoCol("Archive_DoorLockLED", room.transform, new Vector3(4.40f, 2.13f, 0.95f), new Vector3(0.03f, 0.03f, 0.08f), matRedGlow);
            CreatePointLight("ArchiveDoorRedLight", room.transform, new Vector3(4.15f, 2.05f, 0.95f), new Color(0.90f, 0.22f, 0.16f), 1.6f, 0.55f, LightmapBakeType.Baked);

            var stairsDoorHolder = new GameObject("Door_StairsToMansion").transform;
            stairsDoorHolder.SetParent(room.transform, false);
            stairsDoorHolder.position = new Vector3(5.55f, 0f, -0.58f);
            stairsDoorHolder.rotation = Quaternion.identity; // Faces North (+Z) cleanly inside Archive!
            var stairsDoorMesh = SpawnGlb("Assets/Art/Models/SM_Door_Corridor.glb", stairsDoorHolder, Vector3.zero, 2.05f, Quaternion.identity);
            FitObjectToExactBounds(stairsDoorMesh, 0.95f, 2.05f, 0.14f, 0f);
            MakeBoxNoCol("StairsDoorRedGlowL", stairsDoorHolder, new Vector3(-0.475f, 1.025f, 0.12f), new Vector3(0.04f, 2.05f, 0.04f), matRedGlow);
            MakeBoxNoCol("StairsDoorRedGlowR", stairsDoorHolder, new Vector3(0.475f, 1.025f, 0.12f), new Vector3(0.04f, 2.05f, 0.04f), matRedGlow);
            MakeBoxNoCol("StairsDoorRedGlowTop", stairsDoorHolder, new Vector3(0f, 2.06f, 0.12f), new Vector3(0.99f, 0.04f, 0.04f), matRedGlow);
            CreatePointLight("StairsDoorRedLight", room.transform, new Vector3(5.55f, 1.95f, -0.05f), new Color(0.96f, 0.18f, 0.14f), 3.4f, 1.8f, LightmapBakeType.Baked);
            var stairsSign = CreateSign(room.transform, new Vector3(5.55f, 2.24f, -0.42f), "CẦU THANG LÊN NHÀ (KHÓA)", 0.009f);
            stairsSign.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            stairsSign.color = new Color(0.96f, 0.34f, 0.28f);

            // 3. Diagonal Yellow-Black Hazard Floor Stripes (Exact Top-Down Blueprint Zones!)
            var matHazardStripe = CreateHazardStripeMat();
            void AddFloorZoneFrame(string fname, float cx, float cz, float w, float d)
            {
                float t = 0.11f;
                MakeBoxNoCol(fname + "_N", room.transform, new Vector3(cx, 0.005f, cz + d * 0.5f), new Vector3(w, 0.006f, t), matHazardStripe);
                MakeBoxNoCol(fname + "_S", room.transform, new Vector3(cx, 0.005f, cz - d * 0.5f), new Vector3(w, 0.006f, t), matHazardStripe);
                MakeBoxNoCol(fname + "_W", room.transform, new Vector3(cx - w * 0.5f, 0.005f, cz), new Vector3(t, 0.006f, d), matHazardStripe);
                MakeBoxNoCol(fname + "_E", room.transform, new Vector3(cx + w * 0.5f, 0.005f, cz), new Vector3(t, 0.006f, d), matHazardStripe);
            }
            AddFloorZoneFrame("HazardZone_Station1", -3.35f, 3.30f, 2.55f, 1.65f);
            // Station 2 weathered yellow painted safety line (thin & understated, matching Station 2 reference photo!)
            var matYellowFloorLine = MakeMat(new Color(0.68f, 0.56f, 0.20f), 0.12f, 0f);
            MakeBoxNoCol("FloorLine_Station2_S", room.transform, new Vector3(1.55f, 0.004f, 1.85f), new Vector3(5.60f, 0.004f, 0.065f), matYellowFloorLine);
            MakeBoxNoCol("FloorLine_Station2_W", room.transform, new Vector3(-0.42f, 0.004f, 2.95f), new Vector3(0.065f, 0.004f, 2.25f), matYellowFloorLine);
            AddFloorZoneFrame("HazardZone_Stations3to6", -0.42f, -4.65f, 4.65f, 2.25f);

            // (Floor space in front of East Red Doors kept clean for custom decoration!)

            // 5. Exposed Overhead Wall Pipe running down East wall (beneath 2.50m ceiling!)
            MakeBoxNoCol("WallPipe_East_Run", room.transform, new Vector3(4.32f, 2.28f, 2.60f), new Vector3(0.12f, 0.12f, 3.20f), matSteel);

            // 6. Hanging Linear Fluorescents mounted cleanly under 2.50m ceiling (Y=2.36m)
            var lightsList = new List<Light>();
            Vector3[] lightSpots = {
                new Vector3(-0.42f, 2.36f, -4.55f), // Over 2 merged Finishing Tables (St 3-4 & St 5-6)
                new Vector3(7.00f, 2.36f, 1.40f),   // Inside Archive
                new Vector3(-8.40f, 2.36f, -1.20f), // Inside Dorm #07
                new Vector3(3.45f, 2.36f, -1.55f)   // Over Delivery Hatch (East wall Z=-1.55)
            };
            for (int li = 0; li < lightSpots.Length; li++)
            {
                SpawnGlb("Assets/Art/Models/SM_Tube_Fixture.glb", room.transform, lightSpots[li] + Vector3.up * 0.04f, 1.84f, Quaternion.identity);
                var lGo = new GameObject($"Fluorescent_{li}");
                lGo.transform.SetParent(room.transform, false);
                lGo.transform.position = lightSpots[li] + Vector3.down * 0.22f;
                var lt = lGo.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.lightmapBakeType = LightmapBakeType.Mixed;
                lt.color = new Color(0.94f, 0.92f, 0.84f); // Warm-neutral industrial light matching weathered concrete concept
                lt.range = 9.5f;
                lt.intensity = 4.2f;
                lt.shadows = LightShadows.Soft;
                lt.shadowStrength = 0.55f;
                lightsList.Add(lt);
            }
            CreateAmbientDustMotes("FluorescentDustMotes", room.transform, new Vector3(-0.5f, 2.35f, 0.2f), new Vector3(5.0f, 0.9f, 3.5f), new Color(0.76f, 0.92f, 0.80f, 0.22f), 24);

            // Adaptive Probe Volume (APV) covering the entire Workshop, Archive & Sub-Basement for dynamic GI bounce
            var apvGo = new GameObject("AdaptiveProbeVolume_Workshop");
            apvGo.transform.SetParent(room.transform, false);
            apvGo.transform.position = new Vector3(0.5f, -0.8f, 2.0f);
            var apv = apvGo.AddComponent<ProbeVolume>();
            apv.mode = ProbeVolume.Mode.Local;
            apv.size = new Vector3(22f, 12f, 22f);

            // Room Reflection Probe (gives steel, brass, and wet floors subtle interior specular highlights)
            var probeGo = new GameObject("WorkshopReflectionProbe");
            probeGo.transform.SetParent(room.transform, false);
            probeGo.transform.position = new Vector3(0f, 1.75f, 1.2f);
            var rp = probeGo.AddComponent<ReflectionProbe>();
            rp.mode = UnityEngine.Rendering.ReflectionProbeMode.Realtime;
            rp.refreshMode = UnityEngine.Rendering.ReflectionProbeRefreshMode.OnAwake;
            rp.boxProjection = true;
            rp.size = new Vector3(18f, 4.2f, 18f);
            rp.intensity = 1.15f;
            rp.resolution = 128;

            // Zone Accent & Fill Lights (Baked — keeps realtime light budget strictly for active desk lamps & dynamic objects!)
            CreatePointLight("DormWarmLight", room.transform, new Vector3(-8.4f, 2.30f, -1.2f), new Color(1.0f, 0.72f, 0.36f), 6.5f, 3.0f, LightmapBakeType.Baked);
            CreatePointLight("CorridorObsLight", room.transform, new Vector3(7.0f, 2.00f, 1.4f), new Color(0.45f, 0.72f, 0.76f), 7.5f, 3.0f, LightmapBakeType.Baked);
            CreatePointLight("DeliveryAccentLight", room.transform, new Vector3(3.65f, 2.25f, -1.55f), new Color(0.96f, 0.68f, 0.36f), 6.2f, 2.8f, LightmapBakeType.Baked);
            CreatePointLight("SouthAisleFill", room.transform, new Vector3(1.3f, 2.60f, -2.2f), new Color(0.55f, 0.68f, 0.66f), 9.0f, 1.8f, LightmapBakeType.Baked);

            // Locked Archive Door (East Wall at X=4.56, Z=+0.95 — exact 0.95m wide x 2.05m tall!)
            var corridorDoor = SpawnStation("Door_LockedCorridor", room.transform, new Vector3(4.56f, 0f, 0.95f), StationKind.LockedCorridorDoor, "", new Vector3(0.4f, 2.05f, 0.95f));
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
            var hatchSt = SpawnStation("Hatch_Basement", room.transform, new Vector3(3.55f, 0f, -0.65f), StationKind.BasementHatch, "HẦM TẦNG DƯỚI", new Vector3(1.2f, 0.4f, 1.2f));
            var hatchLid = new GameObject("HatchLid");
            hatchLid.transform.SetParent(hatchSt.transform, false);
            SpawnGlb("Assets/Art/Models/SM_Hatch_Basement.glb", hatchLid.transform, Vector3.zero, 1.12f, Quaternion.identity);
            hatchSt.gameObject.SetActive(false);

            // PHÒNG NGHỈ #07 (West Wing X: -10.4..-6.4, Z: -3.2..+0.8): 2-Tier Bunk Bed, Wooden Stool, Olive-Green Military Trunk!
            var bunkSt = SpawnStation("Station_SleepBunk", room.transform, new Vector3(-9.55f, 0f, -1.20f), StationKind.SleepBunk, "GIƯỜNG TẦNG #07 [F]", new Vector3(1.4f, 2.1f, 2.3f));
            BuildBunkBed2Tier(bunkSt.transform, matSteel, matBed, matPaper);
            // Wooden stool tucked cleanly in North-East corner of Dorm #07 (exact top-down spot!)
            var stool = new GameObject("Dorm_WoodenStool").transform;
            stool.SetParent(room.transform, false);
            stool.position = new Vector3(-7.20f, 0f, 0.15f);
            MakeBox("StoolTop", stool, new Vector3(0f, 0.48f, 0f), new Vector3(0.42f, 0.06f, 0.42f), matOak);
            foreach (var lx in new[] { -0.15f, 0.15f })
                foreach (var lz in new[] { -0.15f, 0.15f })
                    MakeBoxNoCol("StoolLeg", stool, new Vector3(lx, 0.23f, lz), new Vector3(0.05f, 0.46f, 0.05f), matOak);
            // Olive-green military footlocker chest against South wall (exact top-down spot!)
            var matMilitaryGreen = MakeMat(new Color(0.24f, 0.30f, 0.22f), 0.28f, 0.15f);
            MakeBox("Dorm_MilitaryTrunk", room.transform, new Vector3(-7.45f, 0.28f, -2.65f), new Vector3(1.18f, 0.56f, 0.54f), matMilitaryGreen);
            MakeBoxNoCol("Dorm_TrunkLidRim", room.transform, new Vector3(-7.45f, 0.54f, -2.65f), new Vector3(1.22f, 0.05f, 0.58f), matSteel);
            SpawnGlb("Assets/Art/Models/SM_Intercom_Speaker.glb", room.transform, new Vector3(-8.20f, 2.02f, 0.62f), 0.36f, Quaternion.Euler(0f, 180f, 0f));

            // Dorm Environmental Props ("NGÀY LÀM VIỆC 01." + folded uniform + #04 ID card)
            var dormWallSign = CreateSign(room.transform, new Vector3(-10.25f, 1.85f, -1.2f), "NGÀY LÀM VIỆC 01.", 0.015f);
            dormWallSign.transform.localRotation = Quaternion.Euler(0f, -90f, 0f);
            dormWallSign.color = new Color(0.847f, 0.804f, 0.706f);
            SpawnGlb("Assets/Art/Models/SM_Uniform_Folded.glb", room.transform, new Vector3(-7.45f, 0.58f, -2.65f), 0.34f, Quaternion.Euler(0f, 90f, 0f));
            SpawnGlb("Assets/Art/Models/SM_IDCard_04.glb", room.transform, new Vector3(-7.20f, 0.52f, 0.15f), 0.11f, Quaternion.Euler(0f, 22f, 0f));

            // Archive Plaque above East Red Door (X=4.40, Z=+0.95) & Observation Window
            var archivePlaque = CreateSign(room.transform, new Vector3(4.40f, 2.82f, 0.95f), "KHO LƯU TRỮ (ARCHIVE)", 0.012f);
            archivePlaque.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            archivePlaque.color = new Color(0.95f, 0.38f, 0.32f);
            SpawnGlb("Assets/Art/Models/SM_Noah_ObsWindow.glb", room.transform, new Vector3(9.26f, 0.90f, 1.40f), 1.60f, Quaternion.identity);

            // Real URP DecalProjector grime & wear stains on Workbench, Kiln plinth, Floor & Walls
            SpawnGrimeDecals(room.transform);

            // Linh's Memory Leaking Props (Art Bible v2.0 Section 3 & 4)
            var linhPainting = new GameObject("LinhPaintingProp");
            linhPainting.transform.SetParent(room.transform, false);
            linhPainting.transform.position = new Vector3(-7.92f, 1.05f, 1.2f);
            SpawnGlb("Assets/Art/Models/SM_Linh_Painting.glb", linhPainting.transform, Vector3.zero, 1.24f, Quaternion.Euler(0f, 180f, 0f));
            var linhLtGo = new GameObject("LinhMemoryLight");
            linhLtGo.transform.SetParent(room.transform, false);
            linhLtGo.transform.position = new Vector3(-7.1f, 2.2f, 1.2f);
            var linhLt = linhLtGo.AddComponent<Light>();
            linhLt.type = LightType.Point;
            linhLt.color = new Color(0.949f, 0.851f, 0.553f); // #F2D98D Afternoon Sunlight
            linhLt.range = 6.5f;
            linhLt.intensity = 1.6f;

            var flowerProp = new GameObject("MemoryFlowerProp");
            flowerProp.transform.SetParent(room.transform, false);
            flowerProp.transform.position = new Vector3(-7.65f, 0.0f, 0.90f);
            SpawnGlb("Assets/Art/Models/SM_Memory_Flower.glb", flowerProp.transform, Vector3.zero, 0.34f, Quaternion.identity);

            // Dorm & Archive Wall Details (Corkboard & Bunker Clock)
            SpawnGlb("Assets/Art/Models/SM_Wall_PosterBoard.glb", room.transform, new Vector3(9.26f, 1.50f, 1.65f), 1.15f, Quaternion.Euler(0f, -90f, 0f));
            // Move Bunker Clock to South wall above Finishing Line so Station 2 wall behind pendant stays clean like reference photo!
            SpawnGlb("Assets/Art/Models/SM_Wall_Clock.glb", room.transform, new Vector3(-0.42f, 2.35f, -6.05f), 0.48f, Quaternion.identity);

            // Firewood Log Stack + Cast-Iron Heating Stove in South-West corner + 3 LARGE Chunky Wooden Stacked Crates in NW corner!
            SpawnGlb("Assets/Art/Models/SM_Env_WoodLogStack.glb", room.transform, new Vector3(-4.65f, 0f, -2.75f), 1.15f, Quaternion.identity);
            var castStove = SpawnGlb("Assets/Art/Models/SM_Env_CastIronStove.glb", room.transform, new Vector3(-5.68f, 0f, -2.62f), 1.18f, Quaternion.Euler(0f, 32f, 0f));
            castStove.name = "Prop_Workshop_CastIronStove";
            var crateA = SpawnGlb("Assets/Art/Models/SM_St1_CornerCrate.fbx", room.transform, new Vector3(-5.50f, 0f, 3.88f), 0.86f, Quaternion.Euler(0f, 3f, 0f));
            crateA.name = "Prop_St1_CrateStackA";
            float crateATopY = GetVisualTopY(crateA, 0.61f);
            var crateC = SpawnGlb("Assets/Art/Models/SM_St1_CornerCrate.fbx", room.transform, new Vector3(-4.84f, 0f, 3.44f), 0.86f, Quaternion.Euler(0f, -5f, 0f));
            crateC.name = "Prop_St1_CrateStackC";
            var crateB = SpawnGlb("Assets/Art/Models/SM_St1_CornerCrate.fbx", room.transform, new Vector3(-5.42f, crateATopY, 3.84f), 0.84f, Quaternion.Euler(0f, 6f, 0f));
            crateB.name = "Prop_St1_CrateStackB";
            var cornerCrateCol = MakeBox("Prop_St1_CrateStackCollider", room.transform, new Vector3(-5.22f, 0.60f, 3.68f), new Vector3(1.48f, 1.22f, 0.88f), matConcreteDark);
            cornerCrateCol.GetComponent<Renderer>().enabled = false;

            var supplyLightGo = new GameObject("SupplyBayLight");
            supplyLightGo.transform.SetParent(room.transform, false);
            supplyLightGo.transform.position = new Vector3(-0.6f, 2.65f, 3.0f);
            var slt = supplyLightGo.AddComponent<Light>();
            slt.type = LightType.Point; slt.lightmapBakeType = LightmapBakeType.Baked; slt.color = new Color(0.78f, 0.88f, 0.80f); slt.range = 8.5f; slt.intensity = 2.4f;

            // Zone A Supply_Wood: Pallet + Slatted Crate (0.40m tall) + Upright Cedar Planks!
            var woodSt = SpawnStation("Supply_Wood", room.transform, new Vector3(-5.55f, 0f, 2.75f), StationKind.SupplyWood, "GỖ CEDAR [E]", new Vector3(1.12f, 0.86f, 0.96f));
            var st1Pallet = SpawnGlb("Assets/Art/Models/SM_St1_WoodPallet.fbx", woodSt.transform, Vector3.zero, 1.12f, Quaternion.Euler(0f, 90f, 0f));
            float palletTopY = GetVisualTopY(st1Pallet, 0.14f);
            var st1CrateGo = SpawnGlb("Assets/Art/Models/SM_St1_SlattedCrate.fbx", woodSt.transform, new Vector3(0f, palletTopY, 0f), 0.72f, Quaternion.identity);
            FitObjectUniformAndGround(st1CrateGo, 0.40f, palletTopY, useHeightOnly: true);
            var woodStackRoot = new GameObject("CedarBilletStack").transform;
            woodStackRoot.SetParent(woodSt.transform, false);
            woodStackRoot.localPosition = new Vector3(0f, palletTopY + 0.04f, 0f);
            // Organic bundle of upright leaning cedar planks sticking out of the slatted crate (matching Station 1 concept art!)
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

            // === ZONE B LEFT WING: Shared Wooden Pallet holding Graphite Barrel (back-left), White Clay Bucket (back-right), Blue Water Jerrycan (front-right), & Grey Blockout Powder Sacks (left)! ===
            var supplyWing = new GameObject("ZoneB_SupplyCluster").transform;
            supplyWing.SetParent(room.transform, false);
            supplyWing.position = new Vector3(-0.98f, 0f, 3.42f);
            supplyWing.rotation = Quaternion.identity;

            // Shared wide Wooden Pallet (SM_St1_WoodPallet.fbx) matching Station 2 reference photo!
            var st2Pallet = SpawnGlb("Assets/Art/Models/SM_St1_WoodPallet.fbx", supplyWing, new Vector3(0.02f, 0f, -0.06f), 1.42f, Quaternion.Euler(0f, 90f, 0f));
            st2Pallet.name = "ZoneB_SharedSupplyPallet";
            float st2PalletTopY = GetVisualTopY(st2Pallet, 0.14f);

            // 1. Supply_Graphite (Dark steel barrel proportioned to ~0.98m total height — level with 0.92m prep table!)
            var graphSt = SpawnStation("Supply_Graphite", supplyWing, supplyWing.TransformPoint(new Vector3(-0.24f, 0f, 0.12f)), StationKind.SupplyGraphite, "THÙNG BỘT THAN CHÌ [E]", new Vector3(0.88f, 1.05f, 0.88f));
            graphSt.transform.localRotation = Quaternion.identity;
            SpawnGlb("Assets/Art/Models/SM_Supply_GraphiteBarrel.glb", graphSt.transform, new Vector3(0f, st2PalletTopY, 0f), 0.84f, Quaternion.identity);
            var graphScoopPivot = new GameObject("SupplyToolPivot").transform;
            graphScoopPivot.SetParent(graphSt.transform, false);
            graphScoopPivot.localPosition = new Vector3(0.06f, st2PalletTopY + 0.74f, -0.06f);
            graphScoopPivot.localRotation = Quaternion.Euler(14f, 35f, -8f);
            SpawnGlb("Assets/Art/Models/SM_Tool_PowderScoop.glb", graphScoopPivot, Vector3.zero, 0.34f, Quaternion.identity);
            graphSt.AnimatedLeverOrHead = graphScoopPivot;
            graphSt.DustParticles = CreateDustEmitter(graphSt.transform);
            graphSt.DustParticles.transform.localPosition = new Vector3(0f, st2PalletTopY + 0.78f, 0f);

            // 2. Supply_Clay (White clay bucket standing directly on back-right of pallet, shorter than Graphite barrel!)
            var matCrateWood = MakeMat(new Color(0.46f, 0.32f, 0.19f), 0.16f, 0f);
            var matCrateTrim = MakeMat(new Color(0.30f, 0.20f, 0.12f), 0.14f, 0f);
            var claySt = SpawnStation("Supply_Clay", supplyWing, supplyWing.TransformPoint(new Vector3(0.34f, 0f, 0.16f)), StationKind.SupplyClay, "", new Vector3(0.68f, 0.88f, 0.68f));
            claySt.transform.localRotation = Quaternion.identity;
            SpawnGlb("Assets/Art/Models/SM_Supply_ClayBarrel.glb", claySt.transform, new Vector3(0f, st2PalletTopY, 0f), 0.60f, Quaternion.Euler(0f, 25f, 0f));
            var clayScoopPivot = new GameObject("SupplyToolPivot").transform;
            clayScoopPivot.SetParent(claySt.transform, false);
            clayScoopPivot.localPosition = new Vector3(0.04f, st2PalletTopY + 0.34f, -0.04f);
            clayScoopPivot.localRotation = Quaternion.Euler(14f, -28f, 6f);
            SpawnGlb("Assets/Art/Models/SM_Tool_PowderScoop.glb", clayScoopPivot, Vector3.zero, 0.30f, Quaternion.identity);
            claySt.AnimatedLeverOrHead = clayScoopPivot;
            claySt.DustParticles = CreateDustEmitter(claySt.transform);
            claySt.DustParticles.transform.localPosition = new Vector3(0f, st2PalletTopY + 0.50f, 0f);

            // 3. Supply_Water (Renamed SM_Supply_WaterJerrycan.glb — exact 0.42m tall + procedural cap spin-and-fly animation!)
            var waterSt = SpawnStation("Supply_Water", supplyWing, supplyWing.TransformPoint(new Vector3(0.32f, 0f, -0.26f)), StationKind.SupplyWater, "", new Vector3(0.56f, 0.74f, 0.56f));
            waterSt.transform.localRotation = Quaternion.identity;
            var jerrycan = SpawnGlb("Assets/Art/Models/SM_Supply_WaterJerrycan.glb", waterSt.transform, new Vector3(0f, st2PalletTopY, 0f), 0.42f, Quaternion.Euler(0f, -24f, 0f));
            FitObjectUniformAndGround(jerrycan, 0.42f, st2PalletTopY, useHeightOnly: true);
            jerrycan.name = "Prop_Supply_WaterJerrycan";
            var capAnim = jerrycan.AddComponent<WaterCanCapAnimator>();
            capAnim.InitializeIfNeeded();
            var ladlePivot = new GameObject("SupplyToolPivot").transform;
            ladlePivot.SetParent(waterSt.transform, false);
            ladlePivot.localPosition = new Vector3(0.06f, st2PalletTopY + 0.44f, -0.04f);
            ladlePivot.localRotation = Quaternion.Euler(10f, 40f, -12f);
            waterSt.AnimatedLeverOrHead = ladlePivot;
            waterSt.DustParticles = CreateDustEmitter(waterSt.transform);
            waterSt.DustParticles.transform.localPosition = new Vector3(0f, st2PalletTopY + 0.48f, 0f);

            // Real Weathered Burlap Powder Sacks (SM_St2_BurlapSack.glb) stacked cleanly on pallet & floor!
            var matSt2Grey = MakeMat(new Color(0.36f, 0.36f, 0.37f), 0.16f, 0.15f);
            var matSt2GreyDark = MakeMat(new Color(0.22f, 0.23f, 0.24f), 0.22f, 0.35f);
            var matSt2GreyLight = MakeMat(new Color(0.54f, 0.54f, 0.55f), 0.26f, 0.25f);
            GameObject PlaceBurlapSack(string sName, Vector3 localXZ, float groundY, float lengthM, Vector3 rotEuler)
            {
                var sack = SpawnGlb("Assets/Art/Models/SM_St2_BurlapSack.glb", supplyWing, new Vector3(localXZ.x, groundY, localXZ.z), lengthM, Quaternion.Euler(rotEuler));
                sack.name = sName;
                FitObjectUniformAndGround(sack, lengthM, groundY, useHeightOnly: false);
                return sack;
            }
            var palletSackA = PlaceBurlapSack("Prop_St2_PalletSackA", new Vector3(-0.34f, 0f, -0.30f), st2PalletTopY, 0.52f, new Vector3(0f, 14f, 0f));
            float palletSackATop = GetVisualTopY(palletSackA, st2PalletTopY + 0.15f);
            PlaceBurlapSack("Prop_St2_PalletSackB", new Vector3(-0.32f, 0f, -0.28f), palletSackATop - 0.015f, 0.48f, new Vector3(2f, -8f, -2f));

            var floorSackA = PlaceBurlapSack("Prop_St2_FloorSackA", new Vector3(-0.90f, 0f, 0.02f), 0.0f, 0.56f, new Vector3(0f, -12f, 0f));
            float floorSackATop = GetVisualTopY(floorSackA, 0.16f);
            var floorSackB = PlaceBurlapSack("Prop_St2_FloorSackB", new Vector3(-0.88f, 0f, 0.04f), floorSackATop - 0.015f, 0.52f, new Vector3(-2f, 8f, 2f));
            float floorSackBTop = GetVisualTopY(floorSackB, 0.31f);
            PlaceBurlapSack("Prop_St2_FloorSackC", new Vector3(-0.90f, 0f, 0.03f), floorSackBTop - 0.015f, 0.49f, new Vector3(1f, -5f, -2f));
            var floorScoop = SpawnGlb("Assets/Art/Models/SM_Tool_PowderScoop.glb", supplyWing, new Vector3(-0.76f, 0.02f, -0.34f), 0.32f, Quaternion.Euler(14f, 28f, 0f));
            floorScoop.name = "Prop_St2_FloorScoop";

            // Grounding & Storytelling Set Dressing: Contact Charcoal Dust, Wet Concrete Splash Puddles & Leaning Broom!
            var matSootDust = MakeMat(new Color(0.06f, 0.06f, 0.07f, 0.62f), 0.04f, 0f);
            if (matSootDust.HasProperty("_Surface")) matSootDust.SetFloat("_Surface", 1f);
            if (matSootDust.HasProperty("_SrcBlend")) matSootDust.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (matSootDust.HasProperty("_DstBlend")) matSootDust.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (matSootDust.HasProperty("_ZWrite")) matSootDust.SetFloat("_ZWrite", 0f);
            matSootDust.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            matSootDust.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var sootFloor = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            sootFloor.name = "ContactDirt_GraphiteFloor";
            Object.DestroyImmediate(sootFloor.GetComponent<Collider>());
            sootFloor.transform.SetParent(graphSt.transform, false);
            sootFloor.transform.localPosition = new Vector3(0.08f, 0.004f, -0.18f);
            sootFloor.transform.localScale = new Vector3(1.18f, 0.002f, 1.05f);
            sootFloor.GetComponent<Renderer>().sharedMaterial = matSootDust;

            var matWetPuddle = MakeMat(new Color(0.06f, 0.13f, 0.16f, 0.42f), 0.95f, 0.08f);
            if (matWetPuddle.HasProperty("_Surface")) matWetPuddle.SetFloat("_Surface", 1f);
            if (matWetPuddle.HasProperty("_SrcBlend")) matWetPuddle.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (matWetPuddle.HasProperty("_DstBlend")) matWetPuddle.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            if (matWetPuddle.HasProperty("_ZWrite")) matWetPuddle.SetFloat("_ZWrite", 0f);
            matWetPuddle.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            matWetPuddle.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            foreach (var pOff in new[] { new Vector3(0.28f, 0.004f, -0.22f), new Vector3(-0.24f, 0.004f, -0.34f) })
            {
                var puddle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                puddle.name = "WetConcretePuddle";
                Object.DestroyImmediate(puddle.GetComponent<Collider>());
                puddle.transform.SetParent(waterSt.transform, false);
                puddle.transform.localPosition = pOff;
                puddle.transform.localScale = new Vector3(0.56f, 0.002f, 0.44f);
                puddle.GetComponent<Renderer>().sharedMaterial = matWetPuddle;
            }

            // Leaning Workshop Broom tucked cleanly behind the Graphite Barrel against the back wall (never clips thungnuoc.glb!)
            var matBroomStraw = MakeMat(new Color(0.56f, 0.45f, 0.27f), 0.08f, 0f);
            var broomGo = new GameObject("Prop_WorkshopBroom");
            broomGo.transform.SetParent(graphSt.transform, false);
            broomGo.transform.localPosition = new Vector3(-0.46f, 0.0f, 0.34f);
            broomGo.transform.localRotation = Quaternion.Euler(-10f, 24f, -8f);
            var bHandle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(bHandle.GetComponent<Collider>());
            bHandle.transform.SetParent(broomGo.transform, false);
            bHandle.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            bHandle.transform.localScale = new Vector3(0.028f, 0.58f, 0.028f);
            bHandle.GetComponent<Renderer>().sharedMaterial = matCrateWood;
            MakeBoxNoCol("BroomHead", broomGo.transform, new Vector3(0f, 0.14f, 0f), new Vector3(0.26f, 0.06f, 0.06f), matCrateTrim);
            MakeBoxNoCol("BroomBristles", broomGo.transform, new Vector3(0f, 0.05f, 0f), new Vector3(0.28f, 0.12f, 0.055f), matBroomStraw);
            var ferruleSt = SpawnStation("Supply_Ferrule", room.transform, new Vector3(2.50f, 0f, -5.45f), StationKind.SupplyFerrule, "TẨY & VÒNG [E]", new Vector3(1.2f, 1.15f, 1.2f));
            SpawnGlb("Assets/Art/Models/SM_Wood_Pallet.glb", ferruleSt.transform, Vector3.zero, 1.18f, Quaternion.identity);
            FerruleCrateMeshBuilder.PopulateSupplyFerruleVisuals(ferruleSt.transform);
            CreateSupplyCrate("Supply_Box7_Sealed", room.transform, new Vector3(5.30f, 0f, 2.75f), StationKind.SealedBox7, "HỘP #07 [NIÊM PHONG]", "Assets/Art/Models/SM_Box07_Sealed.glb", Quaternion.Euler(0f, 180f, 0f));

            var drawerSt = SpawnStation("Archive_RedTapeDrawer", room.transform, new Vector3(5.25f, 0f, 2.15f), StationKind.RedTapeDrawer, "NGĂN KÉO TEM ĐỎ — NHẬT KÝ [E/F]", new Vector3(1.0f, 1.3f, 0.9f));
            SpawnGlb("Assets/Art/Models/SM_Archive_RustDrawer.glb", drawerSt.transform, Vector3.zero, 1.15f, Quaternion.Euler(0f, 90f, 0f));

            // Day 6 Archive Interior (East-North Room X: 4.6..9.4, Z: -0.6..+3.4 — Rack on North Wall, Desk on South!)
            BuildArchiveInterior(room.transform, matSteel, matOak, matPaper, matRed, matYellow);
            var profStealth = BuildProfessorSilhouette(room.transform);
            BuildDay7ChaseObstacles(room.transform, matYellow, matGraphite, matSteel, out var glueBarrel, out var gluePuddle, out var graphSack, out var graphCloud);
            BuildBasementClimaxRoom(room.transform, matConcreteDark, matConcreteWall, matSteel, matPaper, matRed, matGraphite, out var sonChains, out var basementBulb, out var exitLight);

            SpawnWorkshopClutter(room.transform);

            // Zone A Workbench (Station 1: Vise & Groove) — Exact 0.80m real-world bench height!
            const string workshopTablePath = "Assets/Art/Models/SM_Env_WorkshopTable.glb";
            var benchACol = MakeBox("Workbench_ZoneA", room.transform, new Vector3(-3.35f, 0.40f, 3.55f), new Vector3(2.20f, 0.80f, 1.15f), matOak);
            benchACol.GetComponent<Renderer>().enabled = false;
            var benchAVis = SpawnFittedBench(workshopTablePath, room.transform, new Vector3(-3.35f, 0f, 3.55f), 2.20f, 0.80f, 1.15f, Quaternion.identity);
            float benchATopY = GetVisualTopY(benchAVis, 0.80f);

            // Zone B Prep Table (X=+0.90, Z=+3.58) — Compact weathered brushed stainless steel 2-tier worktable (1.78m x 0.80m x 0.86m) matching Station 2 reference photo!
            var benchBCol = MakeBox("Workbench_ZoneB", room.transform, new Vector3(0.90f, 0.40f, 3.58f), new Vector3(1.78f, 0.80f, 0.86f), matOak);
            benchBCol.GetComponent<Renderer>().enabled = false;
            float benchBTopY = 0.80f;
            var matSt2TableGrey = MakeMat(new Color(0.52f, 0.54f, 0.55f), 0.48f, 0.62f);
            var matSt2TableDark = MakeMat(new Color(0.32f, 0.34f, 0.36f), 0.38f, 0.55f);
            var st2TableRoot = new GameObject("Blockout_St2_SteelPrepTable").transform;
            st2TableRoot.SetParent(room.transform, false);
            st2TableRoot.position = new Vector3(0.90f, 0f, 3.58f);
            // Tabletop top surface at exact Y = 0.800m + rear backsplash lip + 4 slim square legs + lower shelf at Y=0.24m
            MakeBoxNoCol("PrepTable_Top", st2TableRoot, new Vector3(0f, 0.778f, 0f), new Vector3(1.78f, 0.044f, 0.86f), matSt2TableGrey);
            MakeBoxNoCol("PrepTable_Backsplash", st2TableRoot, new Vector3(0f, 0.860f, 0.415f), new Vector3(1.78f, 0.12f, 0.030f), matSt2TableGrey);
            MakeBoxNoCol("PrepTable_LowerShelf", st2TableRoot, new Vector3(0f, 0.24f, 0f), new Vector3(1.68f, 0.032f, 0.78f), matSt2TableDark);
            foreach (float lx in new[] { -0.84f, 0.84f })
                foreach (float lz in new[] { -0.38f, 0.38f })
                    MakeBoxNoCol($"PrepTable_Leg_{lx}_{lz}", st2TableRoot, new Vector3(lx, 0.39f, lz), new Vector3(0.048f, 0.78f, 0.048f), matSt2TableDark);

            // Zone C+D Compact 2-Table Finishing Line FLUSH AGAINST SOUTH WALL — Exact 0.80m real-world bench height!
            var benchColGo = MakeBox("MainWorkbench", room.transform, new Vector3(-0.42f, 0.40f, -5.45f), new Vector3(4.45f, 0.80f, 1.18f), matOak);
            benchColGo.GetComponent<Renderer>().enabled = false;
            var benchF1Vis = SpawnFittedBench(workshopTablePath, room.transform, new Vector3(-1.55f, 0f, -5.45f), 2.15f, 0.80f, 1.18f, Quaternion.Euler(0f, 180f, 0f));
            var benchF2Vis = SpawnFittedBench(workshopTablePath, room.transform, new Vector3(0.72f, 0f, -5.45f), 2.15f, 0.80f, 1.18f, Quaternion.Euler(0f, 180f, 0f));
            float benchF1TopY = GetVisualTopY(benchF1Vis, 0.80f);
            float benchF2TopY = GetVisualTopY(benchF2Vis, 0.80f);
            SpawnGlb("Assets/Art/Models/SM_Workbench_Lamp.glb", room.transform, new Vector3(-1.55f, benchF1TopY, -5.96f), 0.56f, Quaternion.identity);
            SpawnGlb("Assets/Art/Models/SM_Workbench_Lamp.glb", room.transform, new Vector3(0.72f, benchF2TopY, -5.96f), 0.56f, Quaternion.identity);
            foreach (float lpx in new[] { -1.55f, 0.72f })
            {
                var spotGo = new GameObject($"BenchSpot_{lpx}");
                spotGo.transform.SetParent(room.transform, false);
                spotGo.transform.position = new Vector3(lpx, 1.98f, -5.78f);
                spotGo.transform.LookAt(new Vector3(lpx, 0.80f, -5.40f));
                var sp = spotGo.AddComponent<Light>();
                sp.type = LightType.Spot; sp.lightmapBakeType = LightmapBakeType.Mixed;
                sp.color = new Color(1.0f, 0.714f, 0.345f);
                sp.range = 4.6f; sp.spotAngle = 72f; sp.innerSpotAngle = 34f; sp.intensity = 4.2f;
                sp.shadows = LightShadows.Soft;
                CreateLightCone($"BenchCone_{lpx}", room.transform, new Vector3(lpx, 1.48f, -5.72f), Quaternion.Euler(-14f, 0f, 0f), 0.08f, 0.56f, 0.62f, new Color(1.0f, 0.78f, 0.42f, 0.075f));
            }
            CreateAmbientDustMotes("BenchDustMotes", room.transform, new Vector3(-0.42f, 1.38f, -5.40f), new Vector3(4.2f, 0.65f, 0.95f), new Color(1.0f, 0.82f, 0.50f, 0.34f), 24);

            // Station 1 Vise mounted SIDEWAYS (+90° Y) seated flush at benchATopY (0.80m), Bench_Vise exact ~0.27m tall (0.25-0.30m spec)!
            var viseSt = CreateBenchStation("Station_ViseGroove", room.transform, new Vector3(-4.08f, benchATopY, 3.38f), StationKind.ViseAndGroove, "1. KẸP & ĐỤC RÃNH");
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

            // New Articulated Desk Lamp (SM_St1_DeskLamp.glb) scaled to tall 0.78m matching Station 1 reference photo!
            var focusLamp = SpawnGlb("Assets/Art/Models/SM_St1_DeskLamp.glb", room.transform, new Vector3(-3.84f, benchATopY, 3.84f), 0.78f, Quaternion.Euler(0f, 142f, 0f));
            focusLamp.name = "Station1_LeftDeskLamp";
            // Remove misplaced floating LightBulb sub-mesh from Blender export so it never floats in mid-air!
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

            var cutSt = CreateBenchStation("Station_GraphiteCut", room.transform, new Vector3(0.90f, benchBTopY, 3.58f), StationKind.GraphiteCutter, "2. NHÀO & NẶN CHÌ");
            // Anti-slip rubber mat + contact graphite dust ring under Mortar Bowl
            MakeBoxNoCol("Prop_MortarAntiSlipMat", cutSt.transform, new Vector3(-0.22f, 0.003f, 0.02f), new Vector3(0.28f, 0.005f, 0.28f), MakeMat(new Color(0.10f, 0.10f, 0.11f), 0.18f, 0f));
            var benchSoot = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            benchSoot.name = "ContactDirt_MortarBench";
            Object.DestroyImmediate(benchSoot.GetComponent<Collider>());
            benchSoot.transform.SetParent(cutSt.transform, false);
            benchSoot.transform.localPosition = new Vector3(-0.22f, 0.006f, 0.02f);
            benchSoot.transform.localScale = new Vector3(0.36f, 0.002f, 0.34f);
            benchSoot.GetComponent<Renderer>().sharedMaterial = matSootDust;

            // Left of stainless table: Brushed Stainless Mixing Bowl (0.30m wide x 0.14m tall) + dark paste inside + wooden paddle!
            var matStainlessBowl = MakeMat(new Color(0.68f, 0.70f, 0.72f), 0.76f, 0.85f);
            var matBowlPaste = MakeMat(new Color(0.16f, 0.16f, 0.17f), 0.12f, 0f);
            var matPaddleWood = MakeMat(new Color(0.56f, 0.40f, 0.24f), 0.18f, 0f);
            var mixBowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mixBowl.name = "Blockout_St2_MixingBowl";
            Object.DestroyImmediate(mixBowl.GetComponent<Collider>());
            mixBowl.transform.SetParent(cutSt.transform, false);
            mixBowl.transform.localPosition = new Vector3(-0.62f, 0.070f, 0.10f);
            mixBowl.transform.localScale = new Vector3(0.30f, 0.070f, 0.30f);
            mixBowl.GetComponent<Renderer>().sharedMaterial = matStainlessBowl;
            var mixPaste = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mixPaste.name = "MixingBowl_PasteFill";
            Object.DestroyImmediate(mixPaste.GetComponent<Collider>());
            mixPaste.transform.SetParent(cutSt.transform, false);
            mixPaste.transform.localPosition = new Vector3(-0.62f, 0.126f, 0.10f);
            mixPaste.transform.localScale = new Vector3(0.265f, 0.016f, 0.265f);
            mixPaste.GetComponent<Renderer>().sharedMaterial = matBowlPaste;
            var stirStick = MakeBoxNoCol("Blockout_St2_StirStick", cutSt.transform, new Vector3(-0.70f, 0.18f, 0.11f), new Vector3(0.022f, 0.28f, 0.014f), matPaddleWood);
            stirStick.transform.localRotation = Quaternion.Euler(8f, 0f, 32f);

            // Small Graphite Powder Cup (0.11m wide x 0.10m tall) + tabletop hand scrapers matching reference photo
            var powderCup = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            powderCup.name = "Blockout_St2_GraphiteCup";
            Object.DestroyImmediate(powderCup.GetComponent<Collider>());
            powderCup.transform.SetParent(cutSt.transform, false);
            powderCup.transform.localPosition = new Vector3(-0.46f, 0.050f, -0.22f);
            powderCup.transform.localScale = new Vector3(0.11f, 0.050f, 0.11f);
            powderCup.GetComponent<Renderer>().sharedMaterial = matSt2TableDark;
            MakeBoxNoCol("St2_FrontHandToolA", cutSt.transform, new Vector3(-0.64f, 0.010f, -0.22f), new Vector3(0.20f, 0.018f, 0.024f), matSt2TableDark).transform.localRotation = Quaternion.Euler(0f, 16f, 0f);
            MakeBoxNoCol("St2_FrontWoodBlock", cutSt.transform, new Vector3(-0.24f, 0.012f, -0.26f), new Vector3(0.24f, 0.022f, 0.075f), matPaddleWood).transform.localRotation = Quaternion.Euler(0f, -6f, 0f);

            // Overhead dust motes under the Station 2 green dome pendant
            CreateAmbientDustMotes("Station2_DustMotes", cutSt.transform, new Vector3(0.0f, 0.48f, 0.02f), new Vector3(1.65f, 0.55f, 0.84f), new Color(1.0f, 0.90f, 0.72f, 0.22f), 18);

            // Center-left of prep table: Stone Mortar Bowl (0.19m wide) + Pestle right beside Stainless Bowl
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
            var catchTray = SpawnGlb("Assets/Art/Models/SM_Material_LeadBakingTray.glb", cutSt.transform, new Vector3(0.62f, 0f, 0.00f), 0.38f, Quaternion.identity);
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

            // Compact Vertical Wall Mixing Ratio Clipboard (A4 0.21m x 0.30m paper on clipboard, mounted cleanly under 2.50m ceiling!)
            var matClipPaper = MakeMat(new Color(0.76f, 0.72f, 0.62f), 0.10f, 0f);
            var matClipBoard = MakeMat(new Color(0.32f, 0.24f, 0.16f), 0.18f, 0f);
            var formulaBoard = MakeBoxNoCol("Wall_FormulaChart", room.transform, new Vector3(-0.22f, 1.56f, 4.26f), new Vector3(0.21f, 0.30f, 0.015f), matClipPaper);
            MakeBoxNoCol("Wall_FormulaBackboard", room.transform, new Vector3(-0.22f, 1.56f, 4.272f), new Vector3(0.24f, 0.34f, 0.015f), matClipBoard);
            MakeBoxNoCol("Wall_FormulaMetalClip", room.transform, new Vector3(-0.22f, 1.72f, 4.25f), new Vector3(0.09f, 0.035f, 0.025f), matSteel);
            var fTm = CreateSign(room.transform, new Vector3(-0.22f, 1.57f, 4.248f),
                "TỶ LỆ TRỘN CHÌ\n" +
                "──────────\n" +
                "HB: 1 THAN + 2 SÉT\n" +
                "2B: 2 THAN + 1 SÉT\n" +
                "4B: 3 THAN + 1 SÉT\n" +
                "+ 1 GÁO NƯỚC\n" +
                "──────────\n" +
                "LÒ: CAO / VỪA / THẤP",
                0.0028f);
            fTm.color = new Color(0.12f, 0.10f, 0.09f);
            fTm.gameObject.name = "FormulaChartText";

            // === ZONE B RIGHT WING: Complete Interactive Brick Furnace (SM_Env_Furnace.glb — 1.03m W x 1.30m H x 0.95m D, flush y=0) ===
            var kilnSt = SpawnStation("Station_LeadKiln", room.transform, new Vector3(2.46f, 0f, 3.66f), StationKind.LeadKiln, "LÒ NUNG CHÌ [E]", new Vector3(1.06f, 1.34f, 0.96f));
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
            float brickKilnTopY = 1.30f;

            if (furnacePrefab != null)
            {
                var inst = (GameObject)PrefabUtility.InstantiatePrefab(furnacePrefab, furnaceRoot);
                PrefabUtility.UnpackPrefabInstance(inst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                inst.name = "Furnace_Body";
                inst.transform.localPosition = Vector3.zero;
                inst.transform.localRotation = Quaternion.identity;
                inst.transform.localScale = Vector3.one * 0.90f; // 1.144*0.90 = 1.030m W, 1.445*0.90 = 1.301m H (exact spec!)
                foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

                // Ground bottom of Furnace_Body flush to y=0.000m and center horizontally on kilnSt!
                var bodyRend = inst.GetComponent<Renderer>();
                if (bodyRend != null)
                {
                    Bounds bb = bodyRend.bounds;
                    Vector3 worldShift = new Vector3(kilnSt.transform.position.x - bb.center.x, -bb.min.y, kilnSt.transform.position.z - bb.center.z);
                    inst.transform.position += worldShift;
                    brickKilnTopY = bodyRend.bounds.max.y;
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

                // Per-part Trigger Collider for Furnace_Door
                var doorColGo = new GameObject("Collider_Furnace_Door");
                doorColGo.transform.SetParent(doorHingePivot, false);
                if (furnaceDoorTr.TryGetComponent<Renderer>(out var drRend))
                {
                    doorColGo.transform.position = drRend.bounds.center;
                    doorColGo.transform.rotation = Quaternion.identity;
                    var dc = doorColGo.AddComponent<BoxCollider>();
                    dc.isTrigger = true;
                    dc.size = new Vector3(drRend.bounds.size.x, drRend.bounds.size.y, Mathf.Max(0.10f, drRend.bounds.size.z + 0.04f));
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

            // Firebox Interior Trigger behind Furnace_Door (for feeding firewood logs when door is open!)
            var fireboxGo = new GameObject("Furnace_Firebox");
            fireboxGo.transform.SetParent(kilnSt.transform, false);
            fireboxGo.transform.localPosition = new Vector3(0f, 0.72f, -0.14f);
            var fireboxCol = fireboxGo.AddComponent<BoxCollider>();
            fireboxCol.isTrigger = true;
            fireboxCol.size = new Vector3(0.58f, 0.44f, 0.44f);
            fireboxGo.AddComponent<FurnaceInteractTrigger>().Configure(furnaceCtrl, FurnacePartType.Firebox);

            // 3 Real Burning Firewood Log Meshes inside the Firebox (SM_Env_WoodLogStack.glb with glowing charred ember material)
            var matCharredEmber = MakeMat(new Color(0.10f, 0.06f, 0.05f), 0.12f, 0f, new Color(1.0f, 0.32f, 0.04f) * 3.4f);
            var burningLogs = new GameObject[3];
            Vector3[] burnLogPos = { new Vector3(-0.08f, 0.56f, -0.10f), new Vector3(0.08f, 0.57f, -0.06f), new Vector3(0.00f, 0.63f, -0.11f) };
            Vector3[] burnLogRot = { new Vector3(4f, 22f, 6f), new Vector3(-5f, -18f, -4f), new Vector3(8f, 6f, 12f) };
            for (int bi = 0; bi < 3; bi++)
            {
                var bLog = SpawnGlb("Assets/Art/Models/SM_Env_WoodLogStack.glb", kilnSt.transform, burnLogPos[bi], 0.34f, Quaternion.Euler(burnLogRot[bi]));
                bLog.name = $"Furnace_BurningLog_{bi}";
                foreach (var r in bLog.GetComponentsInChildren<Renderer>(true))
                    r.sharedMaterial = matCharredEmber;
                bLog.SetActive(false);
                burningLogs[bi] = bLog;
            }

            // Glowing coal bed & real ParticleSystem Flames + Rising Embers inside Firebox behind Furnace_Door!
            var matCoalBed = MakeMat(new Color(0.18f, 0.05f, 0.02f), 0.15f, 0f, new Color(1.0f, 0.34f, 0.03f) * 2.8f);
            var coalBed = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            coalBed.name = "Furnace_CoalBed";
            Object.DestroyImmediate(coalBed.GetComponent<Collider>());
            coalBed.transform.SetParent(kilnSt.transform, false);
            coalBed.transform.localPosition = new Vector3(0f, 0.53f, -0.08f);
            coalBed.transform.localScale = new Vector3(0.46f, 0.035f, 0.38f);
            coalBed.GetComponent<Renderer>().sharedMaterial = matCoalBed;

            CreateFurnaceFireVFX(kilnSt.transform, new Vector3(0f, 0.58f, -0.08f), out var flamePs, out var emberPs);

            // 12 Real Stacked Firewood Logs (SM_Env_WoodLogStack.glb — 0.38-0.42m long x 0.082-0.095m dia) inside lower hollow arch (y=0.00..0.24m)!
            var woodPileGo = new GameObject("Furnace_FirewoodPile");
            woodPileGo.transform.SetParent(kilnSt.transform, false);
            woodPileGo.transform.localPosition = Vector3.zero;
            var pileCol = woodPileGo.AddComponent<BoxCollider>();
            pileCol.isTrigger = true;
            pileCol.center = new Vector3(0f, 0.125f, -0.16f);
            pileCol.size = new Vector3(0.60f, 0.25f, 0.54f);
            woodPileGo.AddComponent<FurnaceInteractTrigger>().Configure(furnaceCtrl, FurnacePartType.WoodPile);

            var logRng = new System.Random(202607);
            float[][] layerXs = {
                new[] { -0.21f, -0.105f, 0.00f, 0.105f, 0.21f }, // Layer 1 (5 logs flush on y=0.000m)
                new[] { -0.155f, -0.052f, 0.052f, 0.155f },       // Layer 2 (4 logs cradled at y~0.080m)
                new[] { -0.102f, 0.00f, 0.102f }                  // Layer 3 (3 logs pyramid top at y~0.156m, maxY < 0.248m < AshDrawer 0.264m!)
            };
            float[] layerBaseYs = { 0.000f, 0.078f, 0.152f };
            int logIdx = 0;
            for (int li = 0; li < layerXs.Length; li++)
            {
                for (int xi = 0; xi < layerXs[li].Length; xi++)
                {
                    float lenM = 0.38f + (float)logRng.NextDouble() * 0.04f; // 0.38m - 0.42m (exact 0.35-0.45m spec!)
                    float yawJitter = ((float)logRng.NextDouble() - 0.5f) * 9f;
                    float rollJitter = ((float)logRng.NextDouble() - 0.5f) * 28f;
                    float zJitter = ((float)logRng.NextDouble() - 0.5f) * 0.04f;
                    // SM_Env_WoodLogStack length is along local X -> rotate 90° Y so cut log ends face straight out (-Z) toward player!
                    Quaternion logRot = Quaternion.Euler(rollJitter, 90f + yawJitter, 0f);
                    var logGo = SpawnGlb("Assets/Art/Models/SM_Env_WoodLogStack.glb", woodPileGo.transform,
                        new Vector3(layerXs[li][xi], layerBaseYs[li], -0.12f + zJitter), lenM, logRot);
                    logGo.name = $"Prop_FirewoodLog_{logIdx:00}";
                    FitObjectUniformAndGround(logGo, lenM, layerBaseYs[li], useHeightOnly: false);
                    logIdx++;
                }
            }

            // Iron Hot-Tray Tongs leaning flush against both sides of the Brick Furnace
            for (int side = -1; side <= 1; side += 2)
            {
                var tongA = MakeBoxNoCol($"Prop_HotTongsA_{side}", kilnSt.transform, new Vector3(side * 0.54f, 0.35f, -0.24f), new Vector3(0.016f, 0.70f, 0.016f), matSt2TableDark);
                tongA.transform.localRotation = Quaternion.Euler(8f, 0f, -side * 7f);
                var tongB = MakeBoxNoCol($"Prop_HotTongsB_{side}", kilnSt.transform, new Vector3(side * 0.565f, 0.35f, -0.24f), new Vector3(0.016f, 0.70f, 0.016f), matSt2TableDark);
                tongB.transform.localRotation = Quaternion.Euler(8f, 0f, -side * 3f);
            }

            // Compact functional Kiln Control Panel seated flush on front upper brick rim (above arched door)
            var tempKnobPivot = new GameObject("FurnaceKnobTempPivot").transform;
            tempKnobPivot.SetParent(kilnSt.transform, false);
            tempKnobPivot.localPosition = new Vector3(-0.34f, 1.12f, -0.45f);
            var tkVis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(tkVis.GetComponent<Collider>());
            tkVis.transform.SetParent(tempKnobPivot, false);
            tkVis.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tkVis.transform.localScale = new Vector3(0.052f, 0.018f, 0.052f);
            tkVis.GetComponent<Renderer>().sharedMaterial = matSteel;
            kilnSt.KilnTempKnob = tempKnobPivot;

            var timeKnobPivot = new GameObject("FurnaceKnobTimePivot").transform;
            timeKnobPivot.SetParent(kilnSt.transform, false);
            timeKnobPivot.localPosition = new Vector3(0.34f, 1.12f, -0.45f);
            var tmkVis = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(tmkVis.GetComponent<Collider>());
            tmkVis.transform.SetParent(timeKnobPivot, false);
            tmkVis.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tmkVis.transform.localScale = new Vector3(0.052f, 0.018f, 0.052f);
            tmkVis.GetComponent<Renderer>().sharedMaterial = matSteel;
            kilnSt.KilnTimeKnob = timeKnobPivot;

            var lampGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            lampGo.name = "FurnaceStatusLamp";
            Object.DestroyImmediate(lampGo.GetComponent<Collider>());
            lampGo.transform.SetParent(kilnSt.transform, false);
            lampGo.transform.localPosition = new Vector3(0.0f, 1.16f, -0.46f);
            lampGo.transform.localScale = new Vector3(0.034f, 0.034f, 0.020f);
            var lampRend = lampGo.GetComponent<Renderer>();
            lampRend.sharedMaterial = MakeMat(new Color(0.28f, 0.14f, 0.12f), 0.75f, 0.1f, new Color(0.18f, 0.04f, 0.03f));
            kilnSt.StatusLampRenderer = lampRend;

            // Tall Dark Iron Stovepipe seated squarely onto SM_Env_Furnace top collar and connecting straight into overhead HVAC Duct!
            float pipeBaseY = Mathf.Max(1.24f, brickKilnTopY - 0.04f);
            float pipeTopY = 2.34f;
            var pipeMat = MakeMat(new Color(0.20f, 0.21f, 0.22f), 0.36f, 0.68f);
            var collar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            collar.name = "Furnace_ChimneyCollar";
            Object.DestroyImmediate(collar.GetComponent<Collider>());
            collar.transform.SetParent(kilnSt.transform, false);
            collar.transform.localPosition = new Vector3(0.0f, pipeBaseY + 0.03f, 0.0f);
            collar.transform.localScale = new Vector3(0.25f, 0.05f, 0.25f);
            collar.GetComponent<Renderer>().sharedMaterial = pipeMat;

            var riserPipe = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            riserPipe.name = "Furnace_ExhaustRiser";
            Object.DestroyImmediate(riserPipe.GetComponent<Collider>());
            riserPipe.transform.SetParent(kilnSt.transform, false);
            riserPipe.transform.localPosition = new Vector3(0.0f, (pipeBaseY + pipeTopY) * 0.5f, 0.0f);
            riserPipe.transform.localScale = new Vector3(0.20f, (pipeTopY - pipeBaseY) * 0.5f, 0.20f);
            riserPipe.GetComponent<Renderer>().sharedMaterial = pipeMat;

            var elbowBall = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            elbowBall.name = "Furnace_ExhaustElbow";
            Object.DestroyImmediate(elbowBall.GetComponent<Collider>());
            elbowBall.transform.SetParent(kilnSt.transform, false);
            elbowBall.transform.localPosition = new Vector3(0.0f, pipeTopY, 0.02f);
            elbowBall.transform.localScale = Vector3.one * 0.23f;
            elbowBall.GetComponent<Renderer>().sharedMaterial = pipeMat;

            var wallDuct = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wallDuct.name = "Furnace_ExhaustWallDuct";
            Object.DestroyImmediate(wallDuct.GetComponent<Collider>());
            wallDuct.transform.SetParent(kilnSt.transform, false);
            wallDuct.transform.localPosition = new Vector3(0.0f, pipeTopY, 0.24f);
            wallDuct.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            wallDuct.transform.localScale = new Vector3(0.20f, 0.24f, 0.20f);
            wallDuct.GetComponent<Renderer>().sharedMaterial = pipeMat;

            kilnSt.SlotAnchor.localPosition = new Vector3(0f, 0.72f, -0.24f);

            // Inner Firebox Flickering Orange Light + Door-Open Warm Spill Light
            var kilnGlowGo = new GameObject("KilnGlowLight");
            kilnGlowGo.transform.SetParent(kilnSt.transform, false);
            kilnGlowGo.transform.localPosition = new Vector3(0f, 0.74f, -0.10f);
            var kl = kilnGlowGo.AddComponent<Light>();
            kl.type = LightType.Point; kl.lightmapBakeType = LightmapBakeType.Realtime;
            kl.color = new Color(1.0f, 0.46f, 0.12f); kl.range = 4.2f; kl.intensity = 3.4f;
            kilnSt.KilnGlowLight = kl;

            var spillGo = new GameObject("FurnaceDoorSpillLight");
            spillGo.transform.SetParent(kilnSt.transform, false);
            spillGo.transform.localPosition = new Vector3(0f, 0.74f, -0.62f);
            var spillLt = spillGo.AddComponent<Light>();
            spillLt.type = LightType.Point; spillLt.lightmapBakeType = LightmapBakeType.Realtime;
            spillLt.color = new Color(1.0f, 0.50f, 0.14f); spillLt.range = 4.6f; spillLt.intensity = 0f;
            spillLt.enabled = false;

            furnaceCtrl.BindFromBuilder(
                doorHingePivot, latchPivot, furnaceAshTr, ashClueCol, fireboxCol,
                flamePs, emberPs, kl, spillLt, burningLogs, kilnSt);

            // Build all Station 2 Grey Blockout Props + Overhead Air Duct + Exhaust Fan + Green Dome Pendant + Right Cooling Stand!
            BuildStation2Blockout(room.transform, matSt2Grey, matSt2GreyDark, matSt2GreyLight, matSteel);

            // Table 1 Left: Station 3 (Glue & Press) — Exact 0.42m tall manual press (0.35-0.45m spec) + 0.145m glue bottle (0.13-0.15m spec), seated flush at benchF1TopY (0.80m)!
            var glueSt = CreateBenchStation("Station_GluePress", room.transform, new Vector3(-2.05f, benchF1TopY, -5.45f), StationKind.GlueAndPress, "3. KEO & ÉP NẮP");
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
            var sandSt = CreateBenchStation("Station_TrimSand", room.transform, new Vector3(-1.02f, benchF1TopY, -5.45f), StationKind.TrimAndSand, "4. TIỆN TRÒN BÚT");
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
            var paintSt = CreateBenchStation("Station_PaintFerrule", room.transform, new Vector3(0.18f, benchF2TopY, -5.45f), StationKind.PaintAndFerrule, "5. SƠN BÚT CHÌ");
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
            var ferruleBin = SpawnGlb("Assets/Art/Models/SM_Supply_WoodenCrate.fbx", room.transform, new Vector3(0.72f, benchF2TopY, -5.75f), 0.30f, Quaternion.identity);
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
            var inspSt = CreateBenchStation("Station_InspectTray", room.transform, new Vector3(1.25f, benchF2TopY, -5.45f), StationKind.InspectionTray, "6. GẮN TẨY, CHUỐT & SOI");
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
            var scrapSt = SpawnStation("Station_ScrapBin", room.transform, new Vector3(-3.35f, 0f, -2.75f), StationKind.ScrapBin, "PHẾ LIỆU [E]", new Vector3(0.85f, 0.95f, 0.85f));
            SpawnGlb("Assets/Art/Models/SM_Scrap_Bin.glb", scrapSt.transform, Vector3.zero, 0.72f, Quaternion.Euler(0f, 155f, 0f));

            // East Wall (X = +4.45, Z = -1.55): Service Hatch moved right into the former staircase door spot, facing WEST (-X)!
            var delivSt = SpawnStation("Station_DeliveryHatch", room.transform, new Vector3(4.12f, 0f, -1.55f), StationKind.DeliveryHatch, "7. CỬA GIAO HÀNG [F]", new Vector3(0.95f, 1.65f, 1.35f));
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
            SpawnGlb("Assets/Art/Models/SM_Quota_Board.glb", room.transform, new Vector3(-4.55f, 1.45f, -3.05f), 1.25f, Quaternion.Euler(0f, -90f, 0f));

            // West Wall: Master Circuit Breaker (X=-6.22, Z=0.45)
            var breakerSt = SpawnStation("Station_Breaker", room.transform, new Vector3(-6.22f, 0f, 0.45f), StationKind.WallBreaker, "CẦU DAO TỔNG [F]", new Vector3(0.6f, 1.6f, 0.8f));
            SpawnGlb("Assets/Art/Models/SM_Wall_BreakerBox.glb", breakerSt.transform, new Vector3(0f, 1.15f, 0f), 0.73f, Quaternion.identity);
            SpawnGlb("Assets/Art/Models/SM_Wall_Conduit.glb", room.transform, new Vector3(-6.26f, 1.45f, 0.45f), 1.68f, Quaternion.Euler(0f, 90f, 0f));
            var bLamp = CreateLampBead("BreakerLed", breakerSt.transform, new Vector3(0.18f, 1.65f, 0f));
            breakerSt.StatusLampRenderer = bLamp;

            // North Wall Industrial Exhaust Fan + Spinning Blades (fitted cleanly beneath 2.50m ceiling!)
            SpawnGlb("Assets/Art/Models/SM_Wall_ExhaustFan.glb", room.transform, new Vector3(-5.15f, 1.56f, 4.24f), 0.56f, Quaternion.Euler(0f, 180f, 0f));
            var fanSpinPivot = new GameObject("FanSpinPivot").transform;
            fanSpinPivot.SetParent(room.transform, false);
            fanSpinPivot.position = new Vector3(-5.15f, 1.84f, 4.175f);
            fanSpinPivot.rotation = Quaternion.Euler(0f, 180f, 0f);
            SpawnGlb("Assets/Art/Models/SM_Wall_FanBlades.glb", fanSpinPivot, new Vector3(0f, -0.20f, 0f), 0.40f, Quaternion.identity);

            // Station 1 Grey Clay Blockout Props seated accurately on exact measured benchATopY!
            BuildStation1GreyBlockout(room.transform, benchATopY);

            // Persistent Loop Carving on MainWorkbench (visible after Ending A cycle!)
            var carveTm = CreateSign(room.transform, new Vector3(0.6f, 0.935f, -5.05f), "Lần thứ 5. Đừng quên cô ấy.", 0.009f);
            carveTm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            carveTm.color = new Color(0.86f, 0.20f, 0.18f);
            carveTm.gameObject.SetActive(false);

            // 6 Physical Lore Clues (Progressive 3-tier reveal across Days 1-7)
            var loreObjs = new GameObject[6];
            loreObjs[0] = SpawnLoreProp("Lore_0_ChuteNote", room.transform, new Vector3(4.24f, 0.965f, -1.45f), 0, "GIẤY CỬA GIAO HÀNG #1");
            loreObjs[1] = SpawnLoreProp("Lore_1_BenchLabel", room.transform, new Vector3(-3.85f, benchATopY + 0.015f, 3.55f), 1, "NHÃN HÀNG RÁCH #2");
            loreObjs[2] = SpawnLoreProp("Lore_2_OldPencil", room.transform, new Vector3(1.55f, benchF2TopY + 0.015f, -5.15f), 2, "BÚT #03 (37 LẦN)");
            loreObjs[3] = SpawnLoreProp("Lore_3_LockerCarve", room.transform, new Vector3(-7.45f, 0.58f, -2.40f), 3, "VẾT KHẮC HÒM ĐỒ #4");
            loreObjs[4] = SpawnLoreProp("Lore_4_Radio", room.transform, new Vector3(7.10f, 0.85f, 0.20f), 4, "BĂNG RADIO #5");
            loreObjs[5] = SpawnLoreProp("Lore_5_CorridorFile", room.transform, new Vector3(5.25f, 0.85f, 2.15f), 5, "HỒ SƠ #04 (GRAPHITE)");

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

            // Real Firewood Log carried in right hand when player picks up a log from beneath the Brick Furnace!
            var heldLogGo = SpawnGlb("Assets/Art/Models/SM_Env_WoodLogStack.glb", camGo.transform, new Vector3(0.24f, -0.21f, 0.44f), 0.36f, Quaternion.Euler(14f, 68f, -12f));
            heldLogGo.name = "HeldFirewoodLog";
            heldLogGo.SetActive(false);
            pc.HeldFirewoodVisual = heldLogGo;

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
            gm.WaterLadlePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Tool_WaterLadle.glb");
            gm.LeadBakingTrayPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Art/Models/SM_Material_LeadBakingTray.glb");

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

        private static void CreateFurnaceFireVFX(Transform parent, Vector3 localPos, out ParticleSystem flamePs, out ParticleSystem emberPs)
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

            const string matPath = "Assets/Art/Materials/M_FurnaceFlameParticle.mat";
            var flameMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (flameMat == null)
            {
                Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                              ?? Shader.Find("Particles/Standard Unlit")
                              ?? Shader.Find("Sprites/Default");
                flameMat = new Material(pShader);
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
                System.IO.Directory.CreateDirectory("Assets/Art/Materials");
                AssetDatabase.CreateAsset(flameMat, matPath);
                AssetDatabase.SaveAssets();
            }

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
            foreach (Transform child in room.transform)
            {
                if (child == null) continue;
                string n = child.name;
                bool isStaticEnv = n.StartsWith("Floor_") || n.StartsWith("Ceiling_") || n.StartsWith("Wall_")
                    || n.StartsWith("Stain_") || n.Contains("Pillar") || n.Contains("Pipe_Run")
                    || n.Contains("ShelfRack") || n.Contains("Workbench_Table") || n.Contains("Inspect_Desk")
                    || n.Contains("PosterBoard") || n.Contains("Dorm_") || n == "WorkshopClutter";
                if (!isStaticEnv) continue;
                foreach (var t in child.GetComponentsInChildren<Transform>(true))
                    GameObjectUtility.SetStaticEditorFlags(t.gameObject, giFlags);
            }
        }

        /// <summary>
        /// Builds matte-grey clay blockout placeholder props around Station 1 matching the user's
        /// Station 1 concept art 1:1 (PVC strip curtain, conduits, concrete pilasters, overhead HVAC duct,
        /// dome pendant lamp, wall tool pegboard with tools, lower-shelf wood & toolbox, mallet, and rubber floor mat).
        /// Grouped under Station1_GreyBlockout so each piece can be swapped cleanly with final models later.
        /// </summary>
        private static void BuildStation1GreyBlockout(Transform room, float benchTopY)
        {
            var root = new GameObject("Station1_GreyBlockout").transform;
            root.SetParent(room, false);

            // Authentic weathered industrial workshop materials matching Station 1 reference photo!
            var texConcreteW = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/T_ConcreteWall_Warm.png");
            var texWarmWood  = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/St1_Extracted/Untitled2.png");
            var texCrateWood = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Textures/St1_Extracted/Te_Thunggo.png");
            var matPilaster  = MakeMat(new Color(0.54f, 0.52f, 0.49f), 0.12f, 0f, null, texConcreteW, new Vector2(0.4f, 1.0f));
            var matDuctSteel = MakeMat(new Color(0.42f, 0.44f, 0.45f), 0.36f, 0.55f);
            var matDarkIron  = MakeMat(new Color(0.20f, 0.21f, 0.22f), 0.34f, 0.65f);
            var matGreenEnam = MakeMat(new Color(0.10f, 0.25f, 0.16f), 0.55f, 0.12f);
            var matPegWood   = MakeMat(new Color(0.76f, 0.62f, 0.46f), 0.18f, 0f, null, texWarmWood, new Vector2(1.4f, 1.0f));
            var matPegFrame  = MakeMat(new Color(0.46f, 0.35f, 0.24f), 0.20f, 0f, null, texCrateWood, new Vector2(1.0f, 1.0f));
            var matToolWood  = MakeMat(new Color(0.68f, 0.52f, 0.36f), 0.26f, 0f, null, texWarmWood, new Vector2(1.0f, 1.0f));
            var matToolSteel = MakeMat(new Color(0.62f, 0.64f, 0.66f), 0.58f, 0.82f);
            var matPaperNote = MakeMat(new Color(0.84f, 0.78f, 0.64f), 0.10f, 0f);
            var matRubberMat = MakeMat(new Color(0.11f, 0.11f, 0.12f), 0.22f, 0.05f);
            var matStripPvc  = MakeMat(new Color(0.55f, 0.58f, 0.58f), 0.65f, 0.05f);

            // 1. Dorm Doorway PVC Strip Curtain (0.95m wide x 2.05m tall at X = -6.30, Z = -1.55)
            var curtainRoot = new GameObject("Blockout_Dorm_StripCurtain").transform;
            curtainRoot.SetParent(root, false);
            curtainRoot.position = new Vector3(-6.30f, 0f, -1.55f);
            MakeBoxNoCol("CurtainRail", curtainRoot, new Vector3(0f, 2.04f, 0f), new Vector3(0.06f, 0.06f, 0.96f), matDarkIron);
            for (int i = 0; i < 5; i++)
            {
                float sz = -0.38f + i * 0.19f;
                MakeBoxNoCol($"PVCStrip_{i}", curtainRoot, new Vector3(0f, 1.015f, sz), new Vector3(0.015f, 2.03f, 0.17f), matStripPvc);
            }

            // 2. Structural Concrete Pilasters & Upper West I-Beam fitted cleanly to 2.50m ceiling!
            MakeBox("Blockout_St1_PilasterNW", root, new Vector3(-6.12f, 1.25f, 4.16f), new Vector3(0.36f, 2.50f, 0.34f), matPilaster);
            MakeBox("Blockout_St1_PilasterNE", root, new Vector3(-1.82f, 1.25f, 4.16f), new Vector3(0.38f, 2.50f, 0.36f), matPilaster);
            MakeBoxNoCol("Blockout_St1_WestIBeam", root, new Vector3(-6.14f, 2.38f, 1.20f), new Vector3(0.22f, 0.22f, 5.80f), matDarkIron);

            // 3. Real Weathered Metal Overhead HVAC Air Duct (SM_St1_AirDuct.glb) tucked snugly against 2.50m ceiling (above 2.26m)!
            var ductRoot = SpawnGlb("Assets/Art/Models/SM_St1_AirDuct.glb", root, new Vector3(-3.35f, 2.24f, 4.10f), 3.65f, Quaternion.identity);
            ductRoot.name = "Blockout_St1_OverheadHVACDuct";
            ductRoot.transform.localScale = new Vector3(ductRoot.transform.localScale.x, ductRoot.transform.localScale.y * 0.55f, ductRoot.transform.localScale.z * 0.55f);

            // 4. Dual Conduits on West Wall + Twin Vertical Pipes on Right Pilaster (2.50m ceiling height!)
            var pipeRoot = new GameObject("Blockout_St1_WallPipes").transform;
            pipeRoot.SetParent(root, false);
            MakeBoxNoCol("BreakerConduitTop", pipeRoot, new Vector3(-6.22f, 2.22f, -0.60f), new Vector3(0.05f, 0.05f, 2.20f), matDarkIron);
            MakeBoxNoCol("BreakerConduitDropA", pipeRoot, new Vector3(-6.22f, 0.60f, 0.42f), new Vector3(0.04f, 1.15f, 0.04f), matDarkIron);
            MakeBoxNoCol("BreakerConduitDropB", pipeRoot, new Vector3(-6.22f, 0.60f, 0.50f), new Vector3(0.04f, 1.15f, 0.04f), matDarkIron);
            MakeBoxNoCol("RightPilasterPipeA", pipeRoot, new Vector3(-1.88f, 1.25f, 3.96f), new Vector3(0.05f, 2.50f, 0.05f), matDarkIron);
            MakeBoxNoCol("RightPilasterPipeB", pipeRoot, new Vector3(-1.76f, 1.25f, 3.96f), new Vector3(0.05f, 2.50f, 0.05f), matDarkIron);
            MakeBoxNoCol("FloorCableA", pipeRoot, new Vector3(-2.35f, 0.015f, 3.55f), new Vector3(1.15f, 0.03f, 0.04f), matDarkIron);

            // 5. Hanging Industrial Forest-Green Enamel Dome Pendant Lamp — high overhead at Y=2.28m (0.68m above 1.60m eyes & 0.53m above 1.75m head!)
            var pendant = new GameObject("Blockout_St1_DomePendant").transform;
            pendant.SetParent(root, false);
            pendant.position = new Vector3(-3.35f, 2.28f, 3.48f);
            MakeBoxNoCol("PendantCord", pendant, new Vector3(0f, 0.13f, 0f), new Vector3(0.016f, 0.24f, 0.016f), matDarkIron);
            var capCyl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            capCyl.name = "PendantNeck";
            Object.DestroyImmediate(capCyl.GetComponent<Collider>());
            capCyl.transform.SetParent(pendant, false);
            capCyl.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            capCyl.transform.localScale = new Vector3(0.10f, 0.045f, 0.10f);
            capCyl.GetComponent<Renderer>().sharedMaterial = matGreenEnam;
            var domeUpper = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            domeUpper.name = "PendantDomeUpper";
            Object.DestroyImmediate(domeUpper.GetComponent<Collider>());
            domeUpper.transform.SetParent(pendant, false);
            domeUpper.transform.localPosition = new Vector3(0f, 0.042f, 0f);
            domeUpper.transform.localScale = new Vector3(0.27f, 0.034f, 0.27f);
            domeUpper.GetComponent<Renderer>().sharedMaterial = matGreenEnam;
            var dome = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            dome.name = "PendantShade";
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.transform.SetParent(pendant, false);
            dome.transform.localPosition = Vector3.zero;
            dome.transform.localScale = new Vector3(0.42f, 0.024f, 0.42f);
            dome.GetComponent<Renderer>().sharedMaterial = matGreenEnam;
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulb.name = "PendantBulb";
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.transform.SetParent(pendant, false);
            bulb.transform.localPosition = new Vector3(0f, -0.025f, 0f);
            bulb.transform.localScale = Vector3.one * 0.068f;
            bulb.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(1f, 0.96f, 0.84f), 0.7f, 0f, new Color(1f, 0.88f, 0.62f) * 2.4f);
            var pSpotGo = new GameObject("PendantWarmSpot");
            pSpotGo.transform.SetParent(pendant, false);
            pSpotGo.transform.localPosition = new Vector3(0f, -0.06f, 0f);
            pSpotGo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var pSpot = pSpotGo.AddComponent<Light>();
            pSpot.type = LightType.Spot; pSpot.lightmapBakeType = LightmapBakeType.Realtime;
            pSpot.color = new Color(1.0f, 0.87f, 0.64f);
            pSpot.range = 5.8f; pSpot.spotAngle = 82f; pSpot.innerSpotAngle = 42f; pSpot.intensity = 10.0f;
            pSpot.shadows = LightShadows.Soft;
            var pFillGo = new GameObject("PendantWarmFill");
            pFillGo.transform.SetParent(pendant, false);
            pFillGo.transform.localPosition = new Vector3(0f, -0.10f, 0f);
            var pFill = pFillGo.AddComponent<Light>();
            pFill.type = LightType.Point; pFill.lightmapBakeType = LightmapBakeType.Realtime;
            pFill.color = new Color(1.0f, 0.85f, 0.62f);
            pFill.range = 4.6f; pFill.intensity = 1.8f;
            pFill.shadows = LightShadows.None;

            // 6. Real Meshy AI Woodworker's Tool Pegboard (mounted cleanly beneath 2.50m ceiling & above 0.80m bench!)
            var peg = SpawnGlb("Assets/Art/Models/SM_St1_ToolPegboard.glb", root, new Vector3(-2.66f, 1.16f, 4.24f), 1.10f, Quaternion.Euler(0f, 180f, 0f));
            peg.name = "Blockout_St1_ToolPegboard";

            // 7. Lower Shelf Clutter on Workbench_ZoneA (seated cleanly ON lower shelf at Y=0.23m for 0.80m bench!)
            var shelfWood = new GameObject("Blockout_St1_LowerShelfProps").transform;
            shelfWood.SetParent(root, false);
            shelfWood.position = new Vector3(-3.35f, 0.23f, 3.55f);
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < 5; col++)
                {
                    if (row == 2 && (col == 0 || col == 4)) continue;
                    var sp = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", shelfWood,
                        new Vector3(-0.62f + col * 0.088f, row * 0.058f, 0f),
                        0.48f, Quaternion.Euler(90f, 0f, 0f));
                    sp.name = $"ShelfPlank_{row}_{col}";
                }
            var toolbox = SpawnGlb("Assets/Art/Models/SM_St1_ToolboxChest.fbx", shelfWood, new Vector3(0.42f, 0f, 0f), 0.44f, Quaternion.Euler(0f, 180f, 0f));
            toolbox.name = "LowerShelfToolbox";

            // 8. Tabletop Props — Calibrated to exact 1:1 real-world meters (tools 0.25-0.32m, A4 paper 0.21x0.30m) grounded flush at benchTopY (0.80m)!
            var topProps = new GameObject("Blockout_St1_TabletopProps").transform;
            topProps.SetParent(root, false);
            topProps.position = new Vector3(-3.35f, benchTopY, 3.55f);

            // Real Chisel Set: each individual chisel calibrated to ~0.28m long (0.25-0.32m spec) & grounded flush at benchTopY!
            var chiselSet = SpawnGlb("Assets/Art/Models/SM_St1_ChiselSet.glb", topProps, new Vector3(0.02f, 0f, -0.06f), 0.30f, Quaternion.Euler(0f, 74f, 0f));
            chiselSet.name = "TableChiselSet";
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
            // Loose woodcarving gouges calibrated to 0.28m & 0.26m (0.25-0.32m spec), grounded flush at benchTopY!
            var looseGougeA = SpawnGlb("Assets/Art/Models/SM_Tool_WoodcarvingGouge.glb", topProps, new Vector3(-0.12f, 0f, 0.09f), 0.28f, Quaternion.Euler(0f, -14f, 0f));
            looseGougeA.name = "LooseTableGouge_A";
            FitObjectUniformAndGround(looseGougeA, 0.28f, benchTopY, useHeightOnly: false);
            var looseGougeB = SpawnGlb("Assets/Art/Models/SM_Tool_WoodcarvingGouge.glb", topProps, new Vector3(0.36f, 0f, -0.04f), 0.26f, Quaternion.Euler(0f, 128f, 0f));
            looseGougeB.name = "LooseTableGouge_B";
            FitObjectUniformAndGround(looseGougeB, 0.26f, benchTopY, useHeightOnly: false);

            // 2 Spare Cedar Planks near back-center (grounded flush at benchTopY!)
            var backPlankA = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", topProps, new Vector3(-0.02f, 0f, 0.24f), 0.24f, Quaternion.Euler(0f, 4f, 90f));
            backPlankA.name = "BackWoodPlank_A";
            var backPlankB = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", topProps, new Vector3(0.22f, 0f, 0.16f), 0.22f, Quaternion.Euler(0f, -14f, 90f));
            backPlankB.name = "BackWoodPlank_B";

            // Textured Cylindrical Wooden Mallet — exact 0.29m longest length (0.25-0.32m spec), grounded flush at benchTopY!
            var mallet = new GameObject("Blockout_St1_WoodenMallet").transform;
            mallet.SetParent(topProps, false);
            mallet.localPosition = new Vector3(0.48f, 0.042f, 0.05f);
            mallet.localRotation = Quaternion.Euler(0f, 24f, 0f);
            var mHead = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mHead.name = "MalletHead";
            Object.DestroyImmediate(mHead.GetComponent<Collider>());
            mHead.transform.SetParent(mallet, false);
            mHead.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            mHead.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            mHead.transform.localScale = new Vector3(0.084f, 0.062f, 0.084f);
            mHead.GetComponent<Renderer>().sharedMaterial = matToolWood;
            var mHandle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            mHandle.name = "MalletHandle";
            Object.DestroyImmediate(mHandle.GetComponent<Collider>());
            mHandle.transform.SetParent(mallet, false);
            mHandle.transform.localPosition = new Vector3(-0.125f, -0.010f, 0f);
            mHandle.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            mHandle.transform.localScale = new Vector3(0.024f, 0.125f, 0.024f);
            mHandle.GetComponent<Renderer>().sharedMaterial = matPegWood;
            FitObjectUniformAndGround(mallet.gameObject, 0.29f, benchTopY, useHeightOnly: false);

            // 2 Stacked Wood Planks on far-right + Exact A4 Paper Note Sheet (0.21m x 0.30m) grounded flush at benchTopY!
            var rightPlankA = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", topProps, new Vector3(0.76f, 0f, 0.14f), 0.24f, Quaternion.Euler(0f, 3f, 90f));
            rightPlankA.name = "RightWoodPlank_A";
            var rightPlankB = SpawnGlb("Assets/Art/Models/SM_St1_WoodPlank.fbx", topProps, new Vector3(0.78f, 0.036f, 0.12f), 0.22f, Quaternion.Euler(0f, -8f, 90f));
            rightPlankB.name = "RightWoodPlank_B";
            var noteSheet = MakeBoxNoCol("TableNoteSheet", topProps, new Vector3(0.70f, 0.002f, -0.18f), new Vector3(0.21f, 0.004f, 0.30f), matPaperNote);
            noteSheet.transform.localRotation = Quaternion.Euler(0f, 10f, 0f);

            // 9. Real Perforated Anti-Fatigue Rubber Floor Mat (SM_St1_RubberMat.fbx) snugly tucked right against Station 1 Workbench front legs!
            var rubberMatGo = SpawnGlb("Assets/Art/Models/SM_St1_RubberMat.fbx", root, new Vector3(-3.35f, 0.004f, 2.74f), 1.38f, Quaternion.identity);
            rubberMatGo.name = "Blockout_St1_RubberFloorMat";
            foreach (var r in rubberMatGo.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.mainTexture == null)
                    r.sharedMaterial = matRubberMat;
            }
        }

        /// <summary>
        /// Station 2 (Zone B) Set Dressing & Matte-Grey Clay Blockout matching the Station 2 concept art 1:1.
        /// Real models used where available (AirDuct, ExhaustFan, RubberMat, BakingTrays, CornerCrate);
        /// remaining props are clean matte-grey blockouts grouped under Station2_GreyBlockout for easy swapping.
        /// </summary>
        private static void BuildStation2Blockout(Transform room, Material matGrey, Material matGreyDark, Material matGreyLight, Material matSteel)
        {
            var root = new GameObject("Station2_GreyBlockout").transform;
            root.SetParent(room, false);

            var matGreenEnam = MakeMat(new Color(0.10f, 0.25f, 0.16f), 0.55f, 0.12f);
            var matRubberMat = MakeMat(new Color(0.11f, 0.11f, 0.12f), 0.22f, 0.05f);

            // 1. Overhead Weathered Metal HVAC Air Duct (SM_St1_AirDuct.glb) tucked snugly against 2.50m ceiling!
            var st2DuctL = SpawnGlb("Assets/Art/Models/SM_St1_AirDuct.glb", root, new Vector3(-0.35f, 2.24f, 4.10f), 3.10f, Quaternion.identity);
            st2DuctL.name = "St2_OverheadAirDuct_L";
            st2DuctL.transform.localScale = new Vector3(st2DuctL.transform.localScale.x, st2DuctL.transform.localScale.y * 0.55f, st2DuctL.transform.localScale.z * 0.55f);
            var st2DuctR = SpawnGlb("Assets/Art/Models/SM_St1_AirDuct.glb", root, new Vector3(2.65f, 2.24f, 4.10f), 3.10f, Quaternion.identity);
            st2DuctR.name = "St2_OverheadAirDuct_R";
            st2DuctR.transform.localScale = new Vector3(st2DuctR.transform.localScale.x, st2DuctR.transform.localScale.y * 0.55f, st2DuctR.transform.localScale.z * 0.55f);

            // 2. Industrial Wall Exhaust Fan above Graphite Barrel (fitted cleanly below HVAC duct)
            SpawnGlb("Assets/Art/Models/SM_Wall_ExhaustFan.glb", root, new Vector3(-1.08f, 1.66f, 4.24f), 0.52f, Quaternion.Euler(0f, 180f, 0f));
            var st2FanPivot = new GameObject("St2_FanSpinPivot").transform;
            st2FanPivot.SetParent(root, false);
            st2FanPivot.position = new Vector3(-1.08f, 1.92f, 4.175f);
            st2FanPivot.rotation = Quaternion.Euler(0f, 180f, 0f);
            SpawnGlb("Assets/Art/Models/SM_Wall_FanBlades.glb", st2FanPivot, new Vector3(0f, -0.18f, 0f), 0.36f, Quaternion.identity);

            // 3. Forest-Green Enamel Hanging Dome Pendant Lamp — high overhead at Y=2.28m (well above 1.75m player head, zero blinding glare!)
            var pendant = new GameObject("St2_DomePendant").transform;
            pendant.SetParent(root, false);
            pendant.position = new Vector3(0.90f, 2.28f, 3.52f);
            MakeBoxNoCol("St2_PendantCord", pendant, new Vector3(0f, 0.13f, 0f), new Vector3(0.016f, 0.24f, 0.016f), matGreyDark);
            var neck = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(neck.GetComponent<Collider>());
            neck.transform.SetParent(pendant, false);
            neck.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            neck.transform.localScale = new Vector3(0.10f, 0.045f, 0.10f);
            neck.GetComponent<Renderer>().sharedMaterial = matGreenEnam;
            var upper = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(upper.GetComponent<Collider>());
            upper.transform.SetParent(pendant, false);
            upper.transform.localPosition = new Vector3(0f, 0.042f, 0f);
            upper.transform.localScale = new Vector3(0.27f, 0.034f, 0.27f);
            upper.GetComponent<Renderer>().sharedMaterial = matGreenEnam;
            var shade = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(shade.GetComponent<Collider>());
            shade.transform.SetParent(pendant, false);
            shade.transform.localPosition = Vector3.zero;
            shade.transform.localScale = new Vector3(0.42f, 0.024f, 0.42f);
            shade.GetComponent<Renderer>().sharedMaterial = matGreenEnam;
            var bulb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Object.DestroyImmediate(bulb.GetComponent<Collider>());
            bulb.transform.SetParent(pendant, false);
            bulb.transform.localPosition = new Vector3(0f, -0.025f, 0f);
            bulb.transform.localScale = Vector3.one * 0.068f;
            bulb.GetComponent<Renderer>().sharedMaterial = MakeMat(new Color(1f, 0.96f, 0.84f), 0.7f, 0f, new Color(1f, 0.88f, 0.62f) * 2.2f);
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

            // 4. Triple Wall Conduits + Junction Box + East Wall Switch Box (matches Station 2 concept art)
            var conduitRoot = new GameObject("Blockout_St2_WallConduits").transform;
            conduitRoot.SetParent(root, false);
            MakeBoxNoCol("St2_JunctionBox", conduitRoot, new Vector3(1.94f, 1.88f, 4.24f), new Vector3(0.16f, 0.16f, 0.07f), matGreyDark);
            MakeBoxNoCol("St2_WallOutlet", conduitRoot, new Vector3(1.74f, 1.18f, 4.25f), new Vector3(0.11f, 0.14f, 0.05f), matGrey);
            for (int ci = 0; ci < 3; ci++)
            {
                float cy = 1.82f + ci * 0.055f;
                MakeBoxNoCol($"St2_NorthConduit_{ci}", conduitRoot, new Vector3(3.16f, cy, 4.25f), new Vector3(2.45f, 0.022f, 0.022f), matGreyDark);
                MakeBoxNoCol($"St2_EastConduit_{ci}", conduitRoot, new Vector3(4.42f, cy, 3.65f), new Vector3(0.022f, 0.022f, 1.25f), matGreyDark);
            }
            MakeBoxNoCol("St2_EastSwitchBox", conduitRoot, new Vector3(4.41f, 1.38f, 3.05f), new Vector3(0.08f, 0.20f, 0.13f), matGreyDark);
            MakeBoxNoCol("St2_EastSwitchDrop", conduitRoot, new Vector3(4.42f, 1.62f, 3.05f), new Vector3(0.028f, 0.44f, 0.028f), matGreyDark);

            // 5. Prep Table Lower Shelf Clutter — Off-White Ceramic Bowls with Paste + Tin + Open Brown Cardboard Box (matches concept art!)
            var matCeramicBowl = MakeMat(new Color(0.68f, 0.66f, 0.60f), 0.28f, 0.04f);
            var matPasteInner = MakeMat(new Color(0.22f, 0.23f, 0.24f), 0.12f, 0f);
            var matCardboard = MakeMat(new Color(0.46f, 0.34f, 0.22f), 0.10f, 0f);
            var matCardboardDark = MakeMat(new Color(0.28f, 0.20f, 0.13f), 0.08f, 0f);
            var matWoodStir = MakeMat(new Color(0.54f, 0.38f, 0.22f), 0.16f, 0f);
            var lowerShelf = new GameObject("Blockout_St2_LowerShelfProps").transform;
            lowerShelf.SetParent(root, false);
            lowerShelf.position = new Vector3(0.90f, 0.256f, 3.58f);

            var lbA = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lbA.name = "LowerCeramicBowl_A";
            Object.DestroyImmediate(lbA.GetComponent<Collider>());
            lbA.transform.SetParent(lowerShelf, false);
            lbA.transform.localPosition = new Vector3(-0.56f, 0.085f, -0.08f);
            lbA.transform.localScale = new Vector3(0.28f, 0.085f, 0.28f);
            lbA.GetComponent<Renderer>().sharedMaterial = matCeramicBowl;
            var lbAFill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(lbAFill.GetComponent<Collider>());
            lbAFill.transform.SetParent(lowerShelf, false);
            lbAFill.transform.localPosition = new Vector3(-0.56f, 0.158f, -0.08f);
            lbAFill.transform.localScale = new Vector3(0.245f, 0.015f, 0.245f);
            lbAFill.GetComponent<Renderer>().sharedMaterial = matPasteInner;

            var lbB = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lbB.name = "LowerCeramicBowl_B";
            Object.DestroyImmediate(lbB.GetComponent<Collider>());
            lbB.transform.SetParent(lowerShelf, false);
            lbB.transform.localPosition = new Vector3(-0.18f, 0.095f, -0.04f);
            lbB.transform.localScale = new Vector3(0.32f, 0.095f, 0.32f);
            lbB.GetComponent<Renderer>().sharedMaterial = matCeramicBowl;
            var lbBFill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(lbBFill.GetComponent<Collider>());
            lbBFill.transform.SetParent(lowerShelf, false);
            lbBFill.transform.localPosition = new Vector3(-0.18f, 0.178f, -0.04f);
            lbBFill.transform.localScale = new Vector3(0.28f, 0.015f, 0.28f);
            lbBFill.GetComponent<Renderer>().sharedMaterial = matPasteInner;
            MakeBoxNoCol("LowerBowlStirStick", lowerShelf, new Vector3(-0.26f, 0.22f, -0.04f), new Vector3(0.018f, 0.24f, 0.014f), matWoodStir).transform.localRotation = Quaternion.Euler(0f, 0f, 34f);

            var lbTin = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            lbTin.name = "LowerMetalTin";
            Object.DestroyImmediate(lbTin.GetComponent<Collider>());
            lbTin.transform.SetParent(lowerShelf, false);
            lbTin.transform.localPosition = new Vector3(0.14f, 0.11f, 0.14f);
            lbTin.transform.localScale = new Vector3(0.18f, 0.11f, 0.18f);
            lbTin.GetComponent<Renderer>().sharedMaterial = matSteel;

            // Open Brown Cardboard Box with folded flaps on lower right shelf
            var cardBoxRoot = new GameObject("LowerCardboardBox").transform;
            cardBoxRoot.SetParent(lowerShelf, false);
            cardBoxRoot.localPosition = new Vector3(0.50f, 0f, -0.02f);
            cardBoxRoot.localRotation = Quaternion.Euler(0f, -10f, 0f);
            MakeBoxNoCol("BoxBody", cardBoxRoot, new Vector3(0f, 0.11f, 0f), new Vector3(0.42f, 0.22f, 0.34f), matCardboard);
            MakeBoxNoCol("BoxInterior", cardBoxRoot, new Vector3(0f, 0.215f, 0f), new Vector3(0.39f, 0.018f, 0.31f), matCardboardDark);
            var flapL = MakeBoxNoCol("BoxFlapL", cardBoxRoot, new Vector3(-0.22f, 0.25f, 0f), new Vector3(0.14f, 0.012f, 0.33f), matCardboard);
            flapL.transform.localRotation = Quaternion.Euler(0f, 0f, -40f);
            var flapR = MakeBoxNoCol("BoxFlapR", cardBoxRoot, new Vector3(0.22f, 0.25f, 0f), new Vector3(0.14f, 0.012f, 0.33f), matCardboard);
            flapR.transform.localRotation = Quaternion.Euler(0f, 0f, 36f);

            // 6. Real Perforated Rubber Floor Mat (SM_St1_RubberMat.fbx) snugly in front of Station 2 Prep Table!
            var st2Mat = SpawnGlb("Assets/Art/Models/SM_St1_RubberMat.fbx", root, new Vector3(0.90f, 0.004f, 2.74f), 1.48f, Quaternion.identity);
            st2Mat.name = "St2_RubberFloorMat";
            foreach (var r in st2Mat.GetComponentsInChildren<Renderer>(true))
            {
                if (r.sharedMaterial == null || r.sharedMaterial.mainTexture == null)
                    r.sharedMaterial = matRubberMat;
            }

            // 7. Far-Right Cooling Side Stand (0.78m x 0.72m x 0.58m dark metal stand + 2 sleek stacked metal baking pans + crate + leather gloves + ash bucket!)
            var matDarkPan = MakeMat(new Color(0.24f, 0.25f, 0.27f), 0.45f, 0.72f);
            var matLeatherGlove = MakeMat(new Color(0.36f, 0.25f, 0.17f), 0.22f, 0f);
            var matGalvBucket = MakeMat(new Color(0.42f, 0.43f, 0.44f), 0.42f, 0.68f);
            var sideStand = new GameObject("Blockout_St2_RightCoolingStand").transform;
            sideStand.SetParent(root, false);
            sideStand.position = new Vector3(3.58f, 0f, 3.60f);
            MakeBox("CoolingStand_Top", sideStand, new Vector3(0f, 0.70f, 0f), new Vector3(0.78f, 0.036f, 0.58f), matGreyDark);
            foreach (float lx in new[] { -0.36f, 0.36f })
                foreach (float lz in new[] { -0.26f, 0.26f })
                    MakeBoxNoCol($"CoolingStand_Leg_{lx}_{lz}", sideStand, new Vector3(lx, 0.35f, lz), new Vector3(0.038f, 0.70f, 0.038f), matGreyDark);
            // 2 clean thin stacked dark-steel sheet pans on top (replaces bulky white pile!)
            for (int pi = 0; pi < 2; pi++)
            {
                float py = 0.726f + pi * 0.028f;
                var panRoot = new GameObject($"CoolingSheetPan_{pi}").transform;
                panRoot.SetParent(sideStand, false);
                panRoot.localPosition = new Vector3(pi * 0.015f, py, -pi * 0.012f);
                panRoot.localRotation = Quaternion.Euler(0f, pi == 0 ? 3f : -4f, 0f);
                MakeBoxNoCol("PanBase", panRoot, Vector3.zero, new Vector3(0.56f, 0.014f, 0.38f), matDarkPan);
                MakeBoxNoCol("PanRimN", panRoot, new Vector3(0f, 0.012f, 0.184f), new Vector3(0.56f, 0.022f, 0.012f), matDarkPan);
                MakeBoxNoCol("PanRimS", panRoot, new Vector3(0f, 0.012f, -0.184f), new Vector3(0.56f, 0.022f, 0.012f), matDarkPan);
                MakeBoxNoCol("PanRimW", panRoot, new Vector3(-0.274f, 0.012f, 0f), new Vector3(0.012f, 0.022f, 0.38f), matDarkPan);
                MakeBoxNoCol("PanRimE", panRoot, new Vector3(0.274f, 0.012f, 0f), new Vector3(0.012f, 0.022f, 0.38f), matDarkPan);
            }
            // Real Wooden Crate underneath cooling stand + weathered brown leather heat gloves draped on top
            var underCrate = SpawnGlb("Assets/Art/Models/SM_St1_CornerCrate.fbx", sideStand, new Vector3(0.02f, 0f, 0.02f), 0.56f, Quaternion.Euler(0f, 6f, 0f));
            float underCrateTopY = GetVisualTopY(underCrate, 0.42f);
            var gloveA = MakeBoxNoCol("St2_HeatGloveL", sideStand, new Vector3(-0.14f, underCrateTopY + 0.022f, -0.06f), new Vector3(0.14f, 0.036f, 0.24f), matLeatherGlove);
            gloveA.transform.localRotation = Quaternion.Euler(0f, 18f, 6f);
            var gloveB = MakeBoxNoCol("St2_HeatGloveR", sideStand, new Vector3(-0.04f, underCrateTopY + 0.042f, -0.02f), new Vector3(0.14f, 0.034f, 0.23f), matLeatherGlove);
            gloveB.transform.localRotation = Quaternion.Euler(0f, -12f, -8f);
            // Galvanized Metal Ash Bucket on floor beside cooling stand (with dark hollow interior)
            var ashBucket = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ashBucket.name = "Blockout_St2_MetalAshBucket";
            Object.DestroyImmediate(ashBucket.GetComponent<Collider>());
            ashBucket.transform.SetParent(sideStand, false);
            ashBucket.transform.localPosition = new Vector3(0.52f, 0.19f, -0.36f);
            ashBucket.transform.localScale = new Vector3(0.32f, 0.19f, 0.32f);
            ashBucket.GetComponent<Renderer>().sharedMaterial = matGalvBucket;
            var ashInner = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Object.DestroyImmediate(ashInner.GetComponent<Collider>());
            ashInner.transform.SetParent(sideStand, false);
            ashInner.transform.localPosition = new Vector3(0.52f, 0.372f, -0.36f);
            ashInner.transform.localScale = new Vector3(0.28f, 0.012f, 0.28f);
            ashInner.GetComponent<Renderer>().sharedMaterial = matPasteInner;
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
            var clutter = new GameObject("WorkshopClutter").transform;
            clutter.SetParent(room, false);

            // Clean micro-props grounded accurately at exact tabletop height Y=0.800m & calibrated to real-world metric sizes!
            var ct1 = SpawnRawGlb("Assets/Art/Models/SM_Clutter_BenchTools.glb", clutter, new Vector3(-3.85f, 0.80f, 3.75f), 1.0f, Quaternion.Euler(0f, 18f, 0f));
            FitObjectUniformAndGround(ct1, 0.28f, 0.80f, useHeightOnly: false);
            var ct2 = SpawnRawGlb("Assets/Art/Models/SM_Clutter_BenchTools.glb", clutter, new Vector3(-0.42f, 0.80f, -5.80f), 1.0f, Quaternion.Euler(0f, -14f, 0f));
            FitObjectUniformAndGround(ct2, 0.28f, 0.80f, useHeightOnly: false);
            var oilCan = SpawnRawGlb("Assets/Art/Models/SM_Clutter_OilCan.glb", clutter, new Vector3(-1.55f, 0.80f, -5.80f), 1.0f, Quaternion.Euler(0f, 128f, 0f));
            FitObjectUniformAndGround(oilCan, 0.14f, 0.80f, useHeightOnly: true);
            var shopMug = SpawnRawGlb("Assets/Art/Models/SM_Clutter_ShopMug.glb", clutter, new Vector3(0.72f, 0.80f, -5.80f), 1.0f, Quaternion.Euler(0f, -22f, 0f));
            FitObjectUniformAndGround(shopMug, 0.11f, 0.80f, useHeightOnly: true);

            // 3D Wood Shavings Patches grounded cleanly on Station 1 bench (Y=0.80m) & floor (Y=0.00m)
            var sh1 = SpawnRawGlb("Assets/Art/Models/SM_Clutter_WoodShavingsPatch.glb", clutter, new Vector3(-2.75f, 0.80f, 3.35f), 1.0f, Quaternion.Euler(0f, 15f, 0f));
            FitObjectUniformAndGround(sh1, 0.32f, 0.80f, useHeightOnly: false);
            var sh2 = SpawnRawGlb("Assets/Art/Models/SM_Clutter_WoodShavingsPatch.glb", clutter, new Vector3(-3.25f, 0.0f, 2.65f), 1.0f, Quaternion.Euler(0f, 32f, 0f));
            FitObjectUniformAndGround(sh2, 0.42f, 0.002f, useHeightOnly: false);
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
