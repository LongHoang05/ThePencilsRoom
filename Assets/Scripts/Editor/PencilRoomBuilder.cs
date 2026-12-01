using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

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
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                Object.DestroyImmediate(root);

            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.14f, 0.15f, 0.17f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(0.06f, 0.07f, 0.08f);
            RenderSettings.fogDensity = 0.028f;

            var matConcreteFloor = MakeMat(new Color(0.24f, 0.25f, 0.26f), 0.18f);
            var matConcreteWall = MakeMat(new Color(0.32f, 0.31f, 0.29f), 0.14f);
            var matCeiling = MakeMat(new Color(0.18f, 0.19f, 0.20f), 0.10f);
            var matOak = MakeMat(new Color(0.48f, 0.33f, 0.21f), 0.35f);
            var matSteel = MakeMat(new Color(0.34f, 0.38f, 0.42f), 0.55f, 0.65f);
            var matPipe = MakeMat(new Color(0.26f, 0.29f, 0.27f), 0.50f, 0.70f);
            var matYellow = MakeMat(new Color(0.92f, 0.72f, 0.16f), 0.50f);
            var matRed = MakeMat(new Color(0.80f, 0.20f, 0.18f), 0.50f);
            var matBed = MakeMat(new Color(0.30f, 0.38f, 0.34f), 0.15f);
            var matTubeGlow = MakeMat(new Color(0.86f, 0.94f, 0.92f), 0.9f, 0f, new Color(0.85f, 0.95f, 0.90f) * 1.4f);

            var room = new GameObject("ThePencilRoom");

            // Enclosed Subterranean Bunker (Main Hall X: -8..8, Z: -6..5 + North Archive Corridor Z: 5..10)
            MakeBox("Floor_Main", room.transform, new Vector3(0f, -0.25f, -0.5f), new Vector3(16.6f, 0.5f, 11.6f), matConcreteFloor);
            MakeBox("Floor_Corridor", room.transform, new Vector3(-2.5f, -0.25f, 7.8f), new Vector3(5.6f, 0.5f, 5.4f), matConcreteFloor);
            MakeBox("Ceiling_Main", room.transform, new Vector3(0f, 4.15f, -0.5f), new Vector3(16.6f, 0.4f, 11.6f), matCeiling);
            MakeBox("Ceiling_Corridor", room.transform, new Vector3(-2.5f, 4.15f, 7.8f), new Vector3(5.6f, 0.4f, 5.4f), matCeiling);

            // Perimeter Walls
            MakeBox("Wall_South", room.transform, new Vector3(0f, 2.0f, -6.2f), new Vector3(16.6f, 4.2f, 0.4f), matConcreteWall);
            MakeBox("Wall_West", room.transform, new Vector3(-8.2f, 2.0f, 1.5f), new Vector3(0.4f, 4.2f, 17.0f), matConcreteWall);
            MakeBox("Wall_East", room.transform, new Vector3(8.2f, 2.0f, -0.5f), new Vector3(0.4f, 4.2f, 11.6f), matConcreteWall);
            MakeBox("Wall_NorthL", room.transform, new Vector3(-6.4f, 2.0f, 5.2f), new Vector3(3.6f, 4.2f, 0.4f), matConcreteWall);
            MakeBox("Wall_NorthR", room.transform, new Vector3(3.6f, 2.0f, 5.2f), new Vector3(9.4f, 4.2f, 0.4f), matConcreteWall);
            MakeBox("Wall_NorthHeader", room.transform, new Vector3(-2.5f, 3.4f, 5.2f), new Vector3(4.2f, 1.4f, 0.4f), matConcreteWall);
            MakeBox("Wall_CorridorE", room.transform, new Vector3(0.2f, 2.0f, 7.8f), new Vector3(0.4f, 4.2f, 5.4f), matConcreteWall);
            MakeBox("Wall_CorridorEnd", room.transform, new Vector3(-2.5f, 2.0f, 10.4f), new Vector3(5.6f, 4.2f, 0.4f), matConcreteWall);

            // Industrial Ceiling Pipes & Flickering Fluorescents
            for (float px = -6f; px <= 6f; px += 4f)
                MakeBoxNoCol($"Pipe_{px}", room.transform, new Vector3(px, 3.72f, -0.5f), new Vector3(0.16f, 0.16f, 11.0f), matPipe);

            var lightsList = new List<Light>();
            Vector3[] lightSpots = {
                new Vector3(-4.5f, 3.80f, -2.0f),
                new Vector3(0.5f, 3.80f, -0.5f),
                new Vector3(5.0f, 3.80f, -1.2f),
                new Vector3(-3.8f, 3.80f, 2.8f),
                new Vector3(4.8f, 3.80f, 2.6f),
                new Vector3(-2.5f, 3.80f, 7.6f)
            };
            for (int li = 0; li < lightSpots.Length; li++)
            {
                MakeBoxNoCol($"TubeFixture_{li}", room.transform, lightSpots[li] + Vector3.up * 0.1f, new Vector3(1.8f, 0.08f, 0.24f), matTubeGlow);
                var lGo = new GameObject($"Fluorescent_{li}");
                lGo.transform.SetParent(room.transform, false);
                lGo.transform.position = lightSpots[li] + Vector3.down * 0.25f;
                var lt = lGo.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = li == lightSpots.Length - 1 ? new Color(0.85f, 0.65f, 0.60f) : new Color(0.90f, 0.95f, 0.90f);
                lt.range = 11.8f;
                lt.intensity = 2.35f;
                lightsList.Add(lt);
            }

            // Locked Corridor Door (opens Day 6)
            var corridorDoor = SpawnStation("Door_LockedCorridor", room.transform, new Vector3(-2.5f, 0f, 5.2f), StationKind.LockedCorridorDoor, "", new Vector3(2.2f, 2.6f, 0.4f));
            var doorLeaf = MakeBox("DoorLeaf", corridorDoor.transform, new Vector3(0f, 1.35f, 0f), new Vector3(2.2f, 2.7f, 0.2f), matSteel);
            CreateSign(corridorDoor.transform, new Vector3(0f, 2.2f, -0.18f), "KHO LƯU TRỮ [KHOA]");

            // Basement Hatch (opens Day 7 -> Ending B)
            var hatchSt = SpawnStation("Hatch_Basement", room.transform, new Vector3(-6.2f, 0f, 3.4f), StationKind.BasementHatch, "HẦM TẦNG DƯỚI", new Vector3(1.6f, 0.6f, 1.6f));
            var hatchLid = MakeBox("HatchLid", hatchSt.transform, new Vector3(0f, 0.06f, 0f), new Vector3(1.4f, 0.12f, 1.4f), matSteel);

            // Dorm Corner (West Side): Worker Bunk + Locker + Intercom Speaker
            var bunkSt = SpawnStation("Station_SleepBunk", room.transform, new Vector3(-6.8f, 0f, -4.4f), StationKind.SleepBunk, "GIƯỜNG NGỦ [F]", new Vector3(1.4f, 1.0f, 2.4f));
            MakeBoxNoCol("BedFrame", bunkSt.transform, new Vector3(0f, 0.25f, 0f), new Vector3(1.2f, 0.5f, 2.2f), matSteel);
            MakeBoxNoCol("Mattress", bunkSt.transform, new Vector3(0f, 0.56f, 0f), new Vector3(1.1f, 0.16f, 2.05f), matBed);
            MakeBoxNoCol("Locker", room.transform, new Vector3(-7.5f, 1.0f, -1.6f), new Vector3(0.7f, 2.0f, 0.9f), matSteel);
            MakeBoxNoCol("IntercomBox", room.transform, new Vector3(-7.9f, 2.2f, -0.3f), new Vector3(0.18f, 0.36f, 0.36f), matRed);

            // Supply Crates (North-West Wall + Sealed Box #7 + Red Tape Drawer inside Archive)
            CreateSupplyCrate("Supply_Wood", room.transform, new Vector3(-3.6f, 0f, 3.5f), StationKind.SupplyWood, "GỖ CEDAR [E]", "Assets/Models/CC0/wooden_crate.glb");
            CreateSupplyCrate("Supply_Graphite", room.transform, new Vector3(-1.4f, 0f, 3.5f), StationKind.SupplyGraphite, "GRAPHITE [E/F]", "Assets/Models/CC0/wooden_crate.glb");
            CreateSupplyCrate("Supply_Box7_Sealed", room.transform, new Vector3(-5.0f, 0f, 3.5f), StationKind.SealedBox7, "HỘP #07 [NIÊM PHONG]", "Assets/Models/CC0/wooden_crate.glb");
            CreateSupplyCrate("Supply_TopHalf", room.transform, new Vector3(0.8f, 0f, 3.5f), StationKind.SupplyTopHalf, "NẮP GỖ [E]", "Assets/Models/CC0/cardboard_box.glb");
            CreateSupplyCrate("Supply_Ferrule", room.transform, new Vector3(2.8f, 0f, 3.5f), StationKind.SupplyFerrule, "TẨY & VÒNG [E]", "Assets/Models/CC0/cardboard_box.glb");

            var drawerSt = SpawnStation("Archive_RedTapeDrawer", room.transform, new Vector3(-3.8f, 0f, 8.8f), StationKind.RedTapeDrawer, "NGĂN KÉO TEM ĐỎ [E/F]", new Vector3(1.1f, 1.3f, 0.9f));
            MakeBoxNoCol("DrawerCabinet", drawerSt.transform, new Vector3(0f, 0.6f, 0f), new Vector3(0.95f, 1.2f, 0.7f), matSteel);
            MakeBoxNoCol("RedSeal", drawerSt.transform, new Vector3(0f, 0.85f, -0.36f), new Vector3(0.45f, 0.14f, 0.04f), matRed);

            // Chained Extra Chairs at MainWorkbench (#01-#03 historical seats)
            MakeBoxNoCol("ChainedChair_02", room.transform, new Vector3(-1.8f, 0.25f, -3.1f), new Vector3(0.46f, 0.50f, 0.46f), matSteel);
            MakeBoxNoCol("ChainedChair_03", room.transform, new Vector3(1.8f, 0.25f, -3.1f), new Vector3(0.46f, 0.50f, 0.46f), matSteel);

            // Main Long Assembly Workbench (5 Tactile Stations along Center-South!)
            MakeBox("MainWorkbench", room.transform, new Vector3(0f, 0.46f, -2.0f), new Vector3(9.4f, 0.92f, 1.25f), matOak);

            var viseSt = CreateBenchStation("Station_ViseGroove", room.transform, new Vector3(-3.6f, 0.92f, -2.0f), StationKind.ViseAndGroove, "1. KẸP & DAO RÃNH");
            SpawnGlb("Assets/Models/CC0/tool_knife.glb", viseSt.transform, new Vector3(0.28f, 0.04f, -0.2f), 0.24f, Quaternion.Euler(90f, 25f, 0f));

            CreateBenchStation("Station_GraphiteCut", room.transform, new Vector3(-1.8f, 0.92f, -2.0f), StationKind.GraphiteCutter, "2. CẮT GRAPHITE");
            CreateBenchStation("Station_GluePress", room.transform, new Vector3(0.0f, 0.92f, -2.0f), StationKind.GlueAndPress, "3. KEO & ÉP NẮP");
            CreateBenchStation("Station_TrimSand", room.transform, new Vector3(1.8f, 0.92f, -2.0f), StationKind.TrimAndSand, "4. CẮT & MÀI");

            var paintSt = CreateBenchStation("Station_PaintFerrule", room.transform, new Vector3(3.6f, 0.92f, -2.0f), StationKind.PaintAndFerrule, "5. SƠN & GẮN TẨY");
            MakeBoxNoCol("PotY", paintSt.transform, new Vector3(-0.22f, 0.08f, 0.25f), new Vector3(0.14f, 0.16f, 0.14f), matYellow);
            MakeBoxNoCol("PotR", paintSt.transform, new Vector3(0.0f, 0.08f, 0.25f), new Vector3(0.14f, 0.16f, 0.14f), matRed);

            // Inspection Desk (Warm Desk Lamp + Quality Tray + Scrap Bin)
            MakeBox("InspectDesk", room.transform, new Vector3(5.6f, 0.46f, -4.4f), new Vector3(2.2f, 0.92f, 1.2f), matOak);
            var inspSt = CreateBenchStation("Station_InspectTray", room.transform, new Vector3(5.4f, 0.92f, -4.4f), StationKind.InspectionTray, "6. SOI KIỂM TRA 0-100");
            SpawnGlb("Assets/Models/CC0/desk_lamp.glb", inspSt.transform, new Vector3(0.5f, 0f, 0.35f), 0.45f, Quaternion.Euler(0f, -135f, 0f));
            var inspLightGo = new GameObject("InspectSpot");
            inspLightGo.transform.SetParent(inspSt.transform, false);
            inspLightGo.transform.localPosition = new Vector3(0.25f, 0.55f, 0.15f);
            var il = inspLightGo.AddComponent<Light>();
            il.type = LightType.Point; il.color = new Color(1f, 0.88f, 0.62f); il.range = 4.2f; il.intensity = 2.6f;

            var scrapSt = SpawnStation("Station_ScrapBin", room.transform, new Vector3(3.8f, 0f, -4.4f), StationKind.ScrapBin, "PHẾ LIỆU [E]", new Vector3(0.8f, 0.8f, 0.8f));
            SpawnGlb("Assets/Models/CC0/wooden_crate.glb", scrapSt.transform, Vector3.zero, 0.65f, Quaternion.identity);

            // East Wall: Delivery Hatch + Wall Master Breaker
            var delivSt = SpawnStation("Station_DeliveryHatch", room.transform, new Vector3(7.4f, 0f, -1.6f), StationKind.DeliveryHatch, "7. CỬA GIAO HÀNG [F]", new Vector3(1.4f, 1.8f, 1.8f));
            MakeBoxNoCol("ChuteShelf", delivSt.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.1f, 0.12f, 1.3f), matSteel);
            MakeBoxNoCol("ChuteDoor", delivSt.transform, new Vector3(0.55f, 1.45f, 0f), new Vector3(0.14f, 1.0f, 1.1f), matRed);
            delivSt.SlotAnchor.localPosition = new Vector3(-0.1f, 0.96f, 0f);

            var breakerSt = SpawnStation("Station_Breaker", room.transform, new Vector3(7.9f, 0f, 2.2f), StationKind.WallBreaker, "CẦU DAO TỔNG [F]", new Vector3(0.6f, 1.6f, 0.8f));
            MakeBoxNoCol("BreakerBox", breakerSt.transform, new Vector3(0f, 1.45f, 0f), new Vector3(0.22f, 0.65f, 0.45f), matSteel);
            var bLamp = CreateLampBead("BreakerLed", breakerSt.transform, new Vector3(-0.15f, 1.65f, 0f));
            breakerSt.StatusLampRenderer = bLamp;

            // North-East Machine Corner (Groove Machine $800 + Graphite Machine $650)
            var grooveMachSt = SpawnStation("Station_GrooveMachine", room.transform, new Vector3(5.6f, 0f, 3.0f), StationKind.GrooveMachine, "MÁY CẮT RÃNH", new Vector3(1.8f, 1.6f, 1.6f));
            var grooveVis = SpawnGlb("Assets/Models/CC0/sawmill_base.glb", grooveMachSt.transform, Vector3.zero, 1.45f, Quaternion.identity);
            var grooveHead = SpawnGlb("Assets/Models/CC0/saw_cog.glb", grooveVis.transform, new Vector3(0f, 1.32f, 0f), 0.62f, Quaternion.Euler(90f, 0f, 0f));
            grooveMachSt.AnimatedLeverOrHead = grooveHead.transform;
            grooveMachSt.StatusLampRenderer = CreateLampBead("GrooveLed", grooveMachSt.transform, new Vector3(0f, 1.85f, -0.5f));

            var graphMachSt = SpawnStation("Station_GraphiteMachine", room.transform, new Vector3(3.2f, 0f, 1.2f), StationKind.GraphiteMachine, "MÁY CẮT GRAPHITE", new Vector3(1.5f, 1.5f, 1.4f));
            var graphVis = SpawnGlb("Assets/Models/CC0/sandwich_press.glb", graphMachSt.transform, Vector3.zero, 1.55f, Quaternion.identity);
            graphMachSt.StatusLampRenderer = CreateLampBead("GraphiteLed", graphMachSt.transform, new Vector3(0f, 1.80f, -0.5f));

            // Persistent Loop Carving on MainWorkbench (visible after Ending A cycle!)
            var carveTm = CreateSign(room.transform, new Vector3(-2.8f, 0.935f, -1.55f), "Lần thứ 5. Đừng quên cô ấy.", 0.009f);
            carveTm.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            carveTm.color = new Color(0.86f, 0.20f, 0.18f);
            carveTm.gameObject.SetActive(false);

            // 6 Physical Lore Clues (Progressive 3-tier reveal across Days 1-7)
            var loreObjs = new GameObject[6];
            loreObjs[0] = SpawnLoreProp("Lore_0_ChuteNote", room.transform, new Vector3(6.8f, 0.35f, 0.2f), 0, "GIẤY CỬA GIAO HÀNG #1");
            loreObjs[1] = SpawnLoreProp("Lore_1_BenchLabel", room.transform, new Vector3(-4.85f, 0.96f, -2.0f), 1, "NHÃN HÀNG RÁCH #2");
            loreObjs[2] = SpawnLoreProp("Lore_2_OldPencil", room.transform, new Vector3(6.2f, 0.96f, -4.6f), 2, "BÚT #03 (37 LẦN)");
            loreObjs[3] = SpawnLoreProp("Lore_3_LockerCarve", room.transform, new Vector3(-7.0f, 1.15f, -1.6f), 3, "VẾT KHẮC TỦ SẮT #4");
            loreObjs[4] = SpawnLoreProp("Lore_4_Radio", room.transform, new Vector3(-1.4f, 0.85f, 7.5f), 4, "BĂNG RADIO #5");
            loreObjs[5] = SpawnLoreProp("Lore_5_CorridorFile", room.transform, new Vector3(-2.5f, 0.85f, 8.8f), 5, "HỒ SƠ #04 (GRAPHITE)");

            // Player + Camera + Systems
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(-5.8f, 0.9f, -4.5f);
            playerGo.transform.rotation = Quaternion.Euler(0f, 36f, 0f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.75f; cc.radius = 0.32f;
            var pc = playerGo.AddComponent<PlayerController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 68f; cam.nearClipPlane = 0.05f; cam.farClipPlane = 60f;
            camGo.AddComponent<AudioListener>();
            pc.CameraTransform = camGo.transform;

            var sysGo = new GameObject("PencilRoomSystem");
            sysGo.AddComponent<PencilRoomAudio>();

            var uiGo = new GameObject("UI_Canvas");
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
            gm.GrooveMachineVisual = grooveVis;
            gm.GraphiteMachineVisual = graphVis;
            gm.LorePropObjects = loreObjs;
            gm.BenchCarvingTextMesh = carveTm;
            gm.DeliveryReturnSpawn = delivSt.SlotAnchor;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[PencilRoomBuilder] Built Underground The Pencil Room scene cleanly.");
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

            if (!string.IsNullOrEmpty(label))
                CreateSign(go.transform, new Vector3(0f, colSize.y + 0.18f, 0f), label);
            return ws;
        }

        private static WorkStation CreateBenchStation(string name, Transform parent, Vector3 pos, StationKind kind, string label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, 0.22f, 0f);
            bc.size = new Vector3(1.65f, 0.65f, 1.35f);

            var slot = new GameObject("SlotAnchor").transform;
            slot.SetParent(go.transform, false);
            slot.localPosition = new Vector3(0f, 0.04f, 0f);

            var matPad = MakeMat(new Color(0.22f, 0.24f, 0.27f), 0.35f);
            MakeBoxNoCol("WorkMat", go.transform, new Vector3(0f, 0.01f, 0f), new Vector3(1.1f, 0.02f, 0.72f), matPad);

            var ws = go.AddComponent<WorkStation>();
            ws.Kind = kind;
            ws.SlotAnchor = slot;
            ws.DustParticles = CreateDustEmitter(go.transform);
            var benchSign = CreateSign(go.transform, new Vector3(0f, 0.10f, -0.45f), label, 0.011f);
            benchSign.transform.localRotation = Quaternion.Euler(32f, 0f, 0f);
            return ws;
        }

        private static void CreateSupplyCrate(string name, Transform parent, Vector3 pos, StationKind kind, string label, string glbPath)
        {
            var ws = SpawnStation(name, parent, pos, kind, label, new Vector3(1.2f, 1.0f, 1.2f));
            SpawnGlb(glbPath, ws.transform, Vector3.zero, 0.85f, Quaternion.identity);
        }

        private static GameObject SpawnLoreProp(string name, Transform parent, Vector3 pos, int idx, string label)
        {
            var ws = SpawnStation(name, parent, pos, StationKind.LoreClueProp, "", new Vector3(0.6f, 0.45f, 0.6f));
            ws.LoreIndex = idx;
            SpawnGlb("Assets/Models/CC0/lore_scroll.glb", ws.transform, Vector3.zero, 0.22f, Quaternion.identity);
            var sign = CreateSign(ws.transform, new Vector3(0f, 0.18f, 0f), label, 0.0055f);
            sign.color = new Color(0.95f, 0.65f, 0.48f);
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
            go.transform.localPosition = new Vector3(0f, 0.08f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false; m.loop = false;
            m.startLifetime = 0.45f; m.startSpeed = 0.9f; m.startSize = 0.025f;
            m.startColor = new Color(0.84f, 0.66f, 0.42f);
            var em = ps.emission; em.enabled = false;
            return ps;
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
                inst.transform.localScale = Vector3.one * sc;
                Bounds sb = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
                Vector3 lc = holder.transform.InverseTransformPoint(sb.center);
                float by = holder.transform.InverseTransformPoint(new Vector3(sb.center.x, sb.min.y, sb.center.z)).y;
                inst.transform.localPosition += new Vector3(-lc.x, -by, -lc.z);
            }
            return holder;
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private static GameObject MakeBoxNoCol(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = MakeBox(name, parent, pos, scale, mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Material MakeMat(Color col, float smooth = 0.25f, float metal = 0f, Color? emission = null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(s);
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
    }
}
