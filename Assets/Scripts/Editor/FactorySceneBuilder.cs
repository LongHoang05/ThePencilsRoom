using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace TangleUntangler.Editor
{
    /// <summary>
    /// Procedural 3D Workshop &amp; Automated Pencil Factory Scene Builder:
    /// - Cozy warm workshop floor &amp; sunlit skylight windows
    /// - 6 Interactive Stations: Raw Import Crate, Sharpening Bench, Packing &amp; Delivery Truck Bay,
    ///   Sawmill &amp; Groover, Sandwich Press Table, Graphite+Clay 1000°C Lead Kiln
    /// - Spline Conveyor Belt line, Electrostatic Paint Booth, Articulated Packing Robot Arm, &amp; Delivery Truck
    /// - Player with Held 3D Hexagonal Pencil (Left Hand) + 6 Evolving Sharpener Tools (Right Hand) + Wood Shaving Particles
    /// </summary>
    public static class FactorySceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Pencil Factory/Build Workshop Scene")]
        public static void BuildPrototypeScene()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                Object.DestroyImmediate(root);

            var skyMat = Palette.CreateSkyMaterial();
            if (skyMat != null) RenderSettings.skybox = skyMat;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyHorizon * 0.72f;
            RenderSettings.ambientEquatorColor = Palette.BuildingCream * 0.55f;
            RenderSettings.ambientGroundColor = Palette.GroundBounce;
            RenderSettings.fog = true;
            RenderSettings.fogColor = Palette.SkyHorizon * 0.85f;
            RenderSettings.fogDensity = 0.008f;

            // Materials
            var matFloor = Palette.CreateLitMaterial("M_WorkshopFloor", Palette.WorkshopFloor, 0.35f, 0.05f);
            var matWall = Palette.CreateLitMaterial("M_WorkshopWall", Palette.WorkshopWall, 0.25f, 0f);
            var matOak = Palette.CreateLitMaterial("M_WorkbenchOak", Palette.WorkbenchOak, 0.38f, 0f);
            var matCedar = Palette.CreateLitMaterial("M_CedarWood", Palette.CedarWood, 0.35f, 0f);
            var matShaving = Palette.CreateLitMaterial("M_CedarShaving", Palette.CedarShaving, 0.35f, 0f);
            var matSteel = Palette.CreateLitMaterial("M_Steel", Palette.Steel, 0.65f, 0.55f);
            var matSteelBright = Palette.CreateLitMaterial("M_SteelBright", Palette.SteelBright, 0.80f, 0.75f);
            var matGrip = Palette.CreateLitMaterial("M_GripBlack", Palette.ToolGripBlack, 0.35f, 0.05f);
            var matBlue = Palette.CreateLitMaterial("M_MachineBlue", Palette.MachineBlue, 0.50f, 0.20f);
            var matYellow = Palette.CreateLitMaterial("M_PencilYellow", Palette.PencilYellow, 0.55f, 0.10f);
            var matCardboard = Palette.CreateLitMaterial("M_Cardboard", Palette.Cardboard, 0.25f, 0f);
            var matBelt = Palette.CreateLitMaterial("M_ConveyorBelt", Palette.ConveyorBelt, 0.35f, 0.10f);
            var matKilnGlow = Palette.CreateLitMaterial("M_KilnGlow", Palette.KilnOrange, 0.75f, 0.10f, Palette.KilnOrange * 1.8f);
            var matCyanGlow = Palette.CreateLitMaterial("M_CyanGlow", Palette.AccentCyan, 0.80f, 0.20f, Palette.AccentCyan * 1.4f);
            var matGreenGlow = Palette.CreateLitMaterial("M_Beacon", Palette.AccentGreen, 0.75f, 0.10f, Palette.AccentGreen * 1.1f);
            var matEraser = Palette.CreateLitMaterial("M_EraserPink", Palette.EraserPink, 0.35f, 0f);
            var matBrass = Palette.CreateLitMaterial("M_Brass", Palette.BrassFerrule, 0.78f, 0.80f);
            var matLead = Palette.CreateLitMaterial("M_LeadGraphite", Palette.LeadGraphite, 0.30f, 0.15f);
            var matTruck = Palette.CreateLitMaterial("M_TruckGreen", Palette.TruckGreen, 0.55f, 0.20f);
            var matWhite = Palette.CreateLitMaterial("M_WhiteDial", Palette.UiTextMain, 0.35f, 0f);
            var matRed = Palette.CreateLitMaterial("M_ValveRed", Palette.AccentRed, 0.45f, 0.10f);
            var matGlass = Palette.CreateLitMaterial("M_TruckGlass", Palette.WindowGlass, 0.85f, 0.15f);
            var matHeadlight = Palette.CreateLitMaterial("M_Headlight", Palette.WireActive, 0.70f, 0f, Palette.WireActive * 1.2f);
            var matBtnGreen = Palette.CreateLitMaterial("M_BtnGreen", Palette.AccentGreen, 0.50f, 0f, Palette.AccentGreen * 0.6f);
            var matMeadow = Palette.CreateLitMaterial("M_TimberGrass", Palette.MeadowPlain, 0.25f, 0f);
            var matBark = Palette.CreateLitMaterial("M_TreeBark", Palette.PoleWood, 0.22f, 0f);
            var matLeafDark = Palette.CreateLitMaterial("M_TreeLeafDark", Palette.Hex("#357A45"), 0.28f, 0f);
            var matLeafBright = Palette.CreateLitMaterial("M_TreeLeafBright", Palette.Hex("#4FA358"), 0.30f, 0f);
            var matSparkle = Palette.CreateLitMaterial("M_OreSparkle", Palette.Hex("#58657A"), 0.72f, 0.55f);

            var objMatMap = new Dictionary<string, Material>
            {
                { "SharpenerTeal", matBlue }, { "SharpenerSilver", matSteelBright }, { "SharpenerDark", matGrip }, { "SharpenerYellow", matYellow },
                { "SawBlue", matBlue }, { "SawOak", matOak }, { "SawCedar", matCedar }, { "SawYellow", matYellow }, { "SawSteel", matSteelBright }, { "SawDark", matGrip }, { "SawBtnGreen", matBtnGreen }, { "SawBtnRed", matRed },
                { "KilnSlate", matSteel }, { "KilnSteel", matSteelBright }, { "KilnFire", matKilnGlow }, { "KilnValveRed", matRed }, { "KilnGaugeFace", matWhite },
                { "PressSteel", matSteel }, { "PressChrome", matSteelBright }, { "PressBlue", matBlue }, { "PressCedar", matCedar }, { "PressLead", matLead }, { "PressLeverRed", matRed },
                { "TruckGreen", matTruck }, { "TruckYellow", matYellow }, { "TruckGlass", matGlass }, { "TruckTire", matGrip }, { "TruckRim", matSteelBright }, { "TruckHeadlight", matHeadlight },
                { "ElecBlue", matBlue }, { "ElecSilver", matSteelBright }, { "ElecDark", matGrip }, { "ElecCyan", matCyanGlow },
                { "PencilHexBody", matYellow }, { "PencilWoodCone", matCedar }, { "PencilLeadTip", matLead }, { "ShavingCurl", matShaving },
                { "AxeWood", matOak }, { "AxeGrip", matGrip }, { "AxeSteel", matSteel }, { "AxeEdge", matSteelBright },
                { "ShovelWood", matOak }, { "ShovelGrip", matGrip }, { "ShovelSteel", matSteelBright },
                { "TreeBark", matBark }, { "TreeHeart", matCedar }, { "TreeLeafDark", matLeafDark }, { "TreeLeafBright", matLeafBright },
                { "OreWood", matOak }, { "OreGraphite", matLead }, { "OreSparkle", matSparkle }
            };

            // Sun + Fill Light
            var lightGo = new GameObject("SunLight");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = Palette.KeySunWarm;
            dirLight.intensity = 1.60f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(48f, -32f, 0f);

            var room = new GameObject("FactoryWorkshop");

            // Floor & Perimeter Walls with Open Loading Dock Bay on East
            CreateBox("Floor", room.transform, new Vector3(0f, -0.25f, 0f), new Vector3(36f, 0.5f, 32f), matFloor);
            CreateBox("NorthWall", room.transform, new Vector3(0f, 3.8f, 15.5f), new Vector3(36f, 7.6f, 0.6f), matWall);
            CreateBox("WestWall", room.transform, new Vector3(-17.5f, 3.8f, 0f), new Vector3(0.6f, 7.6f, 32f), matWall);
            CreateBox("SouthWall", room.transform, new Vector3(0f, 3.8f, -15.5f), new Vector3(36f, 7.6f, 0.6f), matWall);
            CreateBox("EastHeader", room.transform, new Vector3(17.5f, 6.2f, 0f), new Vector3(0.6f, 2.8f, 32f), matWall);
            CreateBox("BayPillarN", room.transform, new Vector3(17.5f, 2.4f, 10f), new Vector3(1f, 4.8f, 10f), matWall);
            CreateBox("BayPillarS", room.transform, new Vector3(17.5f, 2.4f, -10f), new Vector3(1f, 4.8f, 10f), matWall);

            // Overhead workshop ceiling rafters (keeps open sunlit sky skylights while grounding the room)
            for (float rz = -10f; rz <= 10f; rz += 5f)
                CreateBoxNoCol($"RoofBeam_{rz}", room.transform, new Vector3(0f, 7.3f, rz), new Vector3(35f, 0.35f, 0.55f), matSteel);

            // Centerpiece Workstation 1: Main Sharpening Bench (with Crank Sharpener + Open 12-Pack Tray of Flat Unsharpened Pencils!)
            var bench = CreateStation("Station_SharpeningBench", room.transform, new Vector3(0f, 0f, 1.8f), StationType.SharpeningBench, matOak, matGreenGlow);
            CreateBox("TableTop", bench.transform, new Vector3(0f, 0.95f, 0f), new Vector3(3.2f, 0.16f, 1.5f), matOak);
            CreateBox("LegL", bench.transform, new Vector3(-1.35f, 0.45f, 0f), new Vector3(0.18f, 0.9f, 1.2f), matSteel);
            CreateBox("LegR", bench.transform, new Vector3(1.35f, 0.45f, 0f), new Vector3(0.18f, 0.9f, 1.2f), matSteel);
            var benchSharpener = SpawnStyledObj("Assets/Models/sharpener_crank.obj", bench.transform, new Vector3(0.45f, 1.03f, 0f), Vector3.one * 1.15f, Quaternion.Euler(0f, 180f, 0f), objMatMap);
            CreateBoxNoCol("StaedtlerTray", bench.transform, new Vector3(-0.78f, 1.07f, 0f), new Vector3(1.22f, 0.08f, 0.68f), matWhite);
            for (int rp = 0; rp < 12; rp++)
            {
                float px = -1.26f + rp * 0.086f;
                var rawGo = SpawnStyledObj("Assets/Models/pencil_hex_body.obj", bench.transform, new Vector3(px, 1.24f, 0f), new Vector3(0.72f, 1.00f, 0.72f), Quaternion.identity, objMatMap);
                rawGo.name = $"FlatPencil_{rp}";
                CreateCylinderNoCol($"FlatCap_{rp}", rawGo.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.10f, 0.03f, 0.10f), matGrip);
                CreateCylinderNoCol($"FlatEraser_{rp}", rawGo.transform, new Vector3(0f, -0.21f, 0f), new Vector3(0.092f, 0.024f, 0.092f), matEraser);
                CreateCylinderNoCol($"FlatBluntDot_{rp}", rawGo.transform, new Vector3(0f, 0.172f, 0f), new Vector3(0.034f, 0.004f, 0.034f), matLead);
            }
            bench.AnimatedPart = benchSharpener.transform;
            bench.BurstParticles = CreateShavingParticles(bench.transform, new Vector3(0.45f, 1.28f, 0f), matShaving);

            // Step 1a Resource Yard (South-West): Lush Cedar Grove with 4 Choppable Trees!
            CreateBoxNoCol("TimberYardTurf", room.transform, new Vector3(-11.8f, 0.03f, -5.8f), new Vector3(8.6f, 0.08f, 9.6f), matMeadow);
            CreateBoxNoCol("TimberYardCurb", room.transform, new Vector3(-11.8f, 0.08f, -0.95f), new Vector3(8.8f, 0.14f, 0.25f), matBark);
            Vector3[] treeSpots =
            {
                new Vector3(-14.0f, 0f, -3.2f),
                new Vector3(-9.6f, 0f, -3.6f),
                new Vector3(-13.8f, 0f, -8.2f),
                new Vector3(-9.4f, 0f, -8.0f),
            };
            var stationList = new List<FactoryStation> { bench };
            for (int ti = 0; ti < treeSpots.Length; ti++)
            {
                var treeSt = CreateStation($"Station_CedarTree_{ti}", room.transform, treeSpots[ti], StationType.CedarTree, matMeadow, matGreenGlow);
                var standing = SpawnStyledObj("Assets/Models/cedar_tree.obj", treeSt.transform, Vector3.zero, Vector3.one * 1.15f, Quaternion.Euler(0f, ti * 38f, 0f), objMatMap);
                standing.name = "StandingTree";
                var stump = SpawnStyledObj("Assets/Models/cedar_stump.obj", treeSt.transform, Vector3.zero, Vector3.one * 1.15f, Quaternion.identity, objMatMap);
                stump.name = "CutStump";
                stump.SetActive(false);
                AddStationCollider(treeSt.gameObject, new Vector3(0f, 1.6f, 0f), new Vector3(1.8f, 3.2f, 1.8f));
                treeSt.AnimatedPart = standing.transform;
                treeSt.TreeStandingVisual = standing;
                treeSt.TreeStumpVisual = stump;
                treeSt.BurstParticles = CreateShavingParticles(treeSt.transform, new Vector3(0f, 1.2f, 0f), matShaving);
                var beaconTf = treeSt.transform.Find("StatusBeacon");
                if (beaconTf != null) beaconTf.localPosition = new Vector3(0f, 4.35f, 0f);
                stationList.Add(treeSt);
            }

            // Step 2a Resource Bunker (West-Center): Shimmering Graphite Ore Pile for Scooping!
            var orePile = CreateStation("Station_LeadOrePile", room.transform, new Vector3(-12.2f, 0f, 2.2f), StationType.LeadOrePile, matSteel, matGreenGlow);
            var oreVisual = SpawnStyledObj("Assets/Models/graphite_pile.obj", orePile.transform, Vector3.zero, Vector3.one * 1.18f, Quaternion.Euler(0f, 90f, 0f), objMatMap);
            AddStationCollider(orePile.gameObject, new Vector3(0f, 0.7f, 0f), new Vector3(2.6f, 1.4f, 2.6f));
            orePile.AnimatedPart = oreVisual.transform;
            orePile.BurstParticles = CreateShavingParticles(orePile.transform, new Vector3(0f, 0.9f, 0f), matLead);
            stationList.Add(orePile);

            // Station 3: Packing & Delivery Truck Bay (East side)
            var truckBay = CreateStation("Station_PackingTruckBay", room.transform, new Vector3(6.8f, 0f, 1.8f), StationType.PackingTruckBay, matCardboard, matGreenGlow);
            CreateBox("Pallet", truckBay.transform, new Vector3(0f, 0.25f, 0f), new Vector3(2.2f, 0.5f, 2.2f), matOak);
            var boxStack = CreateBoxNoCol("CartonStack", truckBay.transform, new Vector3(0f, 0.95f, 0f), new Vector3(1.3f, 0.9f, 1.3f), matCardboard);
            truckBay.AnimatedPart = boxStack.transform;

            // Parked Delivery Truck (Stylized OBJ!) just outside East Bay
            var truck = SpawnStyledObj("Assets/Models/delivery_truck.obj", room.transform, new Vector3(12.2f, 0f, 1.8f), Vector3.one, Quaternion.identity, objMatMap);
            truck.name = "DeliveryTruck";

            // Station 4: Sawmill & 8/16/32 Groover (Stylized OBJ — Phase 2 North-Left)
            var sawmill = CreateStation("Station_Sawmill", room.transform, new Vector3(-6.2f, 0f, 8.2f), StationType.SawmillStation, matBlue, matGreenGlow);
            SpawnStyledObj("Assets/Models/sawmill_groover.obj", sawmill.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);
            AddStationCollider(sawmill.gameObject, new Vector3(0f, 0.75f, 0f), new Vector3(2.6f, 1.5f, 1.8f));
            var sawBlade = CreateCylinderNoCol("SpinningSawBlade", sawmill.transform, new Vector3(-0.15f, 1.30f, 0.02f), new Vector3(0.76f, 0.04f, 0.76f), matSteelBright, Quaternion.Euler(90f, 0f, 0f));
            sawmill.AnimatedPart = sawBlade.transform;
            sawmill.BurstParticles = CreateShavingParticles(sawmill.transform, new Vector3(0f, 1.55f, 0f), matShaving);

            // Station 5: Hydraulic Sandwich Press (Stylized OBJ — Phase 2 North-Center)
            var press = CreateStation("Station_SandwichPress", room.transform, new Vector3(0f, 0f, 8.2f), StationType.SandwichPressStation, matSteel, matGreenGlow);
            SpawnStyledObj("Assets/Models/sandwich_press.obj", press.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);
            AddStationCollider(press.gameObject, new Vector3(0f, 1.1f, 0f), new Vector3(2.4f, 2.2f, 1.6f));
            var platen = CreateBoxNoCol("MovingPressPlate", press.transform, new Vector3(0f, 1.56f, 0f), new Vector3(1.56f, 0.14f, 0.94f), matYellow);
            press.AnimatedPart = platen.transform;
            press.BurstParticles = CreateShavingParticles(press.transform, new Vector3(0f, 1.35f, 0f), matShaving);

            // Station 6: Graphite + Clay 1000°C Lead Kiln (Stylized OBJ — Phase 3 North-West)
            var kiln = CreateStation("Station_LeadKiln", room.transform, new Vector3(-11.5f, 0f, 8.2f), StationType.LeadKilnStation, matSteel, matGreenGlow);
            SpawnStyledObj("Assets/Models/lead_kiln.obj", kiln.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);
            AddStationCollider(kiln.gameObject, new Vector3(0f, 1.3f, 0f), new Vector3(2.3f, 2.6f, 2.2f));
            var kilnPtGo = new GameObject("KilnLight");
            kilnPtGo.transform.SetParent(kiln.transform, false);
            kilnPtGo.transform.localPosition = new Vector3(0f, 1.1f, -1.8f);
            var kilnPt = kilnPtGo.AddComponent<Light>();
            kilnPt.type = LightType.Point;
            kilnPt.color = Palette.KilnOrange;
            kilnPt.range = 8f;
            kilnPt.intensity = 0f;
            kiln.AccentLight = kilnPt;

            // Phase 4: Spline Conveyor Belt linking Kiln -> Sawmill -> Sandwich Press -> Truck Bay!
            var convRoot = new GameObject("SplineConveyorRoot");
            convRoot.transform.SetParent(room.transform, false);
            CreateBoxNoCol("BeltNorth", convRoot.transform, new Vector3(-2.4f, 0.95f, 6.2f), new Vector3(18f, 0.16f, 0.9f), matBelt);
            CreateBoxNoCol("BeltEast", convRoot.transform, new Vector3(6.6f, 0.95f, 4.0f), new Vector3(0.9f, 0.16f, 4.8f), matBelt);

            var paintBooth = new GameObject("PaintBooth");
            paintBooth.transform.SetParent(room.transform, false);
            paintBooth.transform.position = new Vector3(3.2f, 1.05f, 6.2f);
            CreateBoxNoCol("ArchL", paintBooth.transform, new Vector3(-0.75f, 0.55f, 0f), new Vector3(0.24f, 1.3f, 1.4f), matBlue);
            CreateBoxNoCol("ArchR", paintBooth.transform, new Vector3(0.75f, 0.55f, 0f), new Vector3(0.24f, 1.3f, 1.4f), matBlue);
            CreateBoxNoCol("ArchSprayTop", paintBooth.transform, new Vector3(0f, 1.25f, 0f), new Vector3(1.8f, 0.28f, 1.4f), matCyanGlow);

            var robotRoot = new GameObject("PackingRobotArm");
            robotRoot.transform.SetParent(room.transform, false);
            robotRoot.transform.position = new Vector3(6.6f, 1.15f, 2.9f);
            CreateCylinderNoCol("Pedestal", robotRoot.transform, Vector3.zero, new Vector3(0.45f, 0.5f, 0.45f), matSteel);
            var armPivot = new GameObject("ArmPivot").transform;
            armPivot.SetParent(robotRoot.transform, false);
            armPivot.localPosition = new Vector3(0f, 0.5f, 0f);
            CreateBoxNoCol("ArmBeam", armPivot, new Vector3(0f, 0.25f, -0.55f), new Vector3(0.22f, 0.22f, 1.25f), matYellow);
            CreateBoxNoCol("Gripper", armPivot, new Vector3(0f, 0.05f, -1.15f), new Vector3(0.32f, 0.25f, 0.25f), matCyanGlow);

            // Waypoints for Spline Conveyor
            Transform[] wps = new Transform[3];
            wps[0] = CreateWaypoint("WP0", convRoot.transform, new Vector3(-11.0f, 1.04f, 6.2f));
            wps[1] = CreateWaypoint("WP1", convRoot.transform, new Vector3(6.6f, 1.04f, 6.2f));
            wps[2] = CreateWaypoint("WP2", convRoot.transform, new Vector3(6.6f, 1.04f, 2.2f));

            // Player + Camera + Held Pencil (Left) + 6 Sharpener Tools (Right)
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 1.08f, -3.4f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.85f;
            cc.radius = 0.34f;
            var fps = playerGo.AddComponent<FirstPersonController>();

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.08f;
            cam.farClipPlane = 120f;
            camGo.AddComponent<AudioListener>();
            fps.CameraTransform = camGo.transform;

            // Left Hand: Tomato-Please Layered Hexagonal Pencil (starts flat & blunt -> peels sleeve -> reveals cedar cone -> exposes sharp lead!)
            var heldPencil = new GameObject("HeldPencil");
            heldPencil.transform.SetParent(camGo.transform, false);
            heldPencil.transform.localPosition = new Vector3(-0.26f, -0.22f, 0.48f);
            heldPencil.transform.localRotation = Quaternion.Euler(28f, 12f, -24f);

            var bodyGo = SpawnStyledObj("Assets/Models/pencil_hex_body.obj", heldPencil.transform, new Vector3(0f, -0.02f, 0f), Vector3.one, Quaternion.identity, objMatMap);
            bodyGo.name = "Body";
            CreateCylinderNoCol("FerruleDark", heldPencil.transform, new Vector3(0f, -0.205f, 0f), new Vector3(0.106f, 0.025f, 0.106f), matGrip);
            CreateCylinderNoCol("FerruleBrass", heldPencil.transform, new Vector3(0f, -0.228f, 0f), new Vector3(0.104f, 0.012f, 0.104f), matBrass);
            CreateCylinderNoCol("Eraser", heldPencil.transform, new Vector3(0f, -0.248f, 0f), new Vector3(0.098f, 0.022f, 0.098f), matEraser);

            // Unsharpened Collar (shrinks from 1 -> 0 as outer painted sleeve is shaved off)
            var collarPivot = new GameObject("UnsharpenedCollarPivot").transform;
            collarPivot.SetParent(heldPencil.transform, false);
            collarPivot.localPosition = new Vector3(0f, 0.15f, 0f);
            var sleeveGo = SpawnStyledObj("Assets/Models/pencil_hex_body.obj", collarPivot, new Vector3(0f, 0.075f, 0f), new Vector3(1.01f, 0.44f, 1.01f), Quaternion.identity, objMatMap);
            sleeveGo.name = "Sleeve";
            CreateCylinderNoCol("BluntLeadDot", collarPivot, new Vector3(0f, 0.151f, 0f), new Vector3(0.032f, 0.002f, 0.032f), matLead);

            // Cedar Wood Cone (hidden at 0%, emerges cleanly as sleeve peels!)
            var woodPivot = new GameObject("WoodConePivot").transform;
            woodPivot.SetParent(heldPencil.transform, false);
            woodPivot.localPosition = new Vector3(0f, 0.15f, 0f);
            woodPivot.localScale = new Vector3(1f, 0.01f, 1f);
            SpawnStyledObj("Assets/Models/pencil_cone_tip.obj", woodPivot, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);

            // Sharp Lead Tip (hidden until ~50%, extends needle-sharp at 100%!)
            var leadPivot = new GameObject("LeadPointPivot").transform;
            leadPivot.SetParent(heldPencil.transform, false);
            leadPivot.localPosition = new Vector3(0f, 0.15f, 0f);
            leadPivot.localScale = new Vector3(1f, 0.01f, 1f);
            SpawnStyledObj("Assets/Models/pencil_lead_point.obj", leadPivot, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);

            fps.HeldPencilPivot = heldPencil.transform;
            fps.HeldPencilBodyRenderer = bodyGo.GetComponentInChildren<Renderer>();
            fps.UnsharpenedCollarPivot = collarPivot;
            fps.UnsharpenedSleeveRenderer = sleeveGo.GetComponentInChildren<Renderer>();
            fps.WoodConePivot = woodPivot;
            fps.LeadPointPivot = leadPivot;
            fps.LeadPointRenderer = leadPivot.GetComponentInChildren<Renderer>();

            // Curled Wood Shaving Mesh Particles attached near the tool tip!
            if (AssetImporter.GetAtPath("Assets/Models/shaving_curl.obj") is ModelImporter curlImp && !curlImp.isReadable)
            {
                curlImp.isReadable = true;
                curlImp.SaveAndReimport();
            }
            var curlPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/shaving_curl.obj");
            Mesh curlMesh = curlPrefab != null ? curlPrefab.GetComponentInChildren<MeshFilter>()?.sharedMesh : null;
            fps.ShavingParticles = CreateShavingParticles(camGo.transform, new Vector3(-0.02f, -0.10f, 0.48f), matShaving, curlMesh);

            // Right Hand: Wood Axe, Lead Scoop Shovel, + 6 Evolving Sharpening Tools
            var toolRig = new GameObject("ToolRig");
            toolRig.transform.SetParent(camGo.transform, false);
            toolRig.transform.localPosition = new Vector3(0.28f, -0.22f, 0.48f);
            fps.ToolRigPivot = toolRig.transform;

            var axeGo = SpawnStyledObj("Assets/Models/wood_axe.obj", toolRig.transform, new Vector3(0.02f, -0.14f, 0.04f), Vector3.one * 0.92f, Quaternion.Euler(8f, -12f, 8f), objMatMap);
            axeGo.name = "Hand_WoodAxe";
            fps.AxePivot = axeGo.transform;

            var shovelGo = SpawnStyledObj("Assets/Models/lead_shovel.obj", toolRig.transform, new Vector3(0.02f, -0.20f, 0.02f), Vector3.one * 0.85f, Quaternion.Euler(14f, -8f, 0f), objMatMap);
            shovelGo.name = "Hand_LeadShovel";
            var oreHeap = CreateCylinderNoCol("ShovelOreHeap", shovelGo.transform, new Vector3(0f, 0.56f, 0.18f), new Vector3(0.13f, 0.045f, 0.13f), matLead, Quaternion.Euler(26f, 0f, 0f));
            oreHeap.SetActive(false);
            fps.ShovelPivot = shovelGo.transform;
            fps.ShovelOreHeap = oreHeap;

            fps.SharpenerTierPivots = new Transform[6];
            fps.SharpenerTierPivots[0] = BuildTier1Knife(toolRig.transform, matYellow, matSteelBright);
            fps.SharpenerTierPivots[1] = BuildTier2MiniSharpener(toolRig.transform, matBlue, matSteelBright);
            fps.SharpenerTierPivots[2] = SpawnStyledObj("Assets/Models/sharpener_crank.obj", toolRig.transform, new Vector3(0f, -0.08f, 0.04f), Vector3.one * 0.48f, Quaternion.Euler(0f, 180f, 0f), objMatMap).transform;
            fps.SharpenerTierPivots[2].name = "Tier3_CrankSharpener";
            fps.SharpenerTierPivots[3] = BuildTier4RotaryDrill(toolRig.transform, matYellow, matSteel, matGrip);
            fps.SharpenerTierPivots[4] = SpawnStyledObj("Assets/Models/electric_sharpener_10hole.obj", toolRig.transform, Vector3.zero, Vector3.one * 0.95f, Quaternion.Euler(0f, 168f, 0f), objMatMap).transform;
            fps.SharpenerTierPivots[4].name = "Tier5_Electric10Hole";
            fps.SharpenerTierPivots[5] = BuildTier6LaserGate(toolRig.transform, matSteel, matCyanGlow, matGrip);

            // UI Canvas & EventSystem
            var canvasGo = new GameObject("UI_Canvas");
            var hud = canvasGo.AddComponent<GameHudAndShell>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // GameSystem & Conveyor Coordinator
            var sysGo = new GameObject("GameSystem");
            sysGo.AddComponent<SynthAudio>();

            var convSys = sysGo.AddComponent<SplineConveyorSystem>();
            convSys.ConveyorRoot = convRoot.transform;
            convSys.PaintBoothVisual = paintBooth.transform;
            convSys.RobotArmPivot = armPivot;
            convSys.TruckRoot = truck.transform;
            convSys.Waypoints = wps;

            stationList.Add(truckBay);
            stationList.Add(sawmill);
            stationList.Add(press);
            stationList.Add(kiln);

            var loop = sysGo.AddComponent<GameLoop>();
            loop.Player = fps;
            loop.Hud = hud;
            loop.Conveyor = convSys;
            loop.Stations = stationList.ToArray();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[FactorySceneBuilder] Built Pencil Factory Incremental workshop cleanly.");
        }

        private static GameObject SpawnStyledObj(string assetPath, Transform parent, Vector3 localPos, Vector3 localScale, Quaternion localRot, Dictionary<string, Material> matMap)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[FactorySceneBuilder] OBJ not found at '{assetPath}', using fallback cube.");
                var fb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fb.transform.SetParent(parent, false);
                fb.transform.localPosition = localPos;
                fb.transform.localScale = localScale;
                Object.DestroyImmediate(fb.GetComponent<Collider>());
                return fb;
            }

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            inst.transform.localPosition = localPos;
            inst.transform.localScale = localScale;
            inst.transform.localRotation = localRot;

            var fallbackMat = Palette.CreateLitMaterial("M_FallbackObj", Palette.Steel, 0.4f, 0.2f);
            foreach (var r in inst.GetComponentsInChildren<Renderer>(true))
            {
                var origMats = r.sharedMaterials;
                var urpMats = new Material[origMats.Length];
                for (int i = 0; i < origMats.Length; i++)
                {
                    string mName = origMats[i] != null ? origMats[i].name : "";
                    if (matMap.TryGetValue(mName, out Material mapped))
                        urpMats[i] = mapped;
                    else
                        urpMats[i] = fallbackMat;
                }
                r.sharedMaterials = urpMats;
            }
            return inst;
        }

        private static void AddStationCollider(GameObject go, Vector3 center, Vector3 size)
        {
            var bc = go.AddComponent<BoxCollider>();
            bc.center = center;
            bc.size = size;
        }

        private static FactoryStation CreateStation(string name, Transform parent, Vector3 pos, StationType type, Material baseMat, Material beaconMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var st = go.AddComponent<FactoryStation>();
            st.Type = type;

            var beacon = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            beacon.name = "StatusBeacon";
            beacon.transform.SetParent(go.transform, false);
            beacon.transform.localPosition = new Vector3(0f, 2.25f, 0f);
            beacon.transform.localScale = Vector3.one * 0.24f;
            var matCopy = new Material(beaconMat);
            beacon.GetComponent<Renderer>().sharedMaterial = matCopy;
            Object.DestroyImmediate(beacon.GetComponent<Collider>());
            st.StatusBeaconRenderer = beacon.GetComponent<Renderer>();
            return st;
        }

        private static ParticleSystem CreateShavingParticles(Transform parent, Vector3 localPos, Material mat, Mesh customMesh = null)
        {
            var go = new GameObject("ShavingParticles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 0.4f;
            main.startLifetime = 0.65f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.1f, 2.6f);
            main.startSize = customMesh != null ? new ParticleSystem.MinMaxCurve(1.4f, 2.5f) : new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
            main.startRotation3D = true;
            main.gravityModifier = 0.85f;

            var rotOver = ps.rotationOverLifetime;
            rotOver.enabled = true;
            rotOver.z = new ParticleSystem.MinMaxCurve(4f, 10f);

            var em = ps.emission;
            em.enabled = false;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 36f;
            shape.radius = 0.05f;

            var psr = go.GetComponent<ParticleSystemRenderer>();
            if (customMesh != null)
            {
                psr.renderMode = ParticleSystemRenderMode.Mesh;
                psr.mesh = customMesh;
            }
            psr.sharedMaterial = mat;
            return ps;
        }

        private static Transform CreateWaypoint(string name, Transform parent, Vector3 worldPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            return go.transform;
        }

        private static Transform BuildTier1Knife(Transform parent, Material matYellow, Material matBlade)
        {
            var root = new GameObject("Tier1_UtilityKnife").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Body", root, new Vector3(0f, 0f, -0.02f), new Vector3(0.045f, 0.075f, 0.22f), matYellow);
            CreateBoxNoCol("Blade", root, new Vector3(0f, 0.01f, 0.14f), new Vector3(0.015f, 0.055f, 0.12f), matBlade);
            return root;
        }

        private static Transform BuildTier2MiniSharpener(Transform parent, Material matBlue, Material matBlade)
        {
            var root = new GameObject("Tier2_MiniSharpener").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Block", root, new Vector3(0f, 0f, 0.05f), new Vector3(0.11f, 0.09f, 0.12f), matBlue);
            CreateBoxNoCol("Razor", root, new Vector3(0f, 0.048f, 0.05f), new Vector3(0.05f, 0.015f, 0.09f), matBlade);
            return root;
        }

        private static Transform BuildTier3CrankSharpener(Transform parent, Material matSteel, Material matBrass, Material matGrip)
        {
            var root = new GameObject("Tier3_CrankSharpener").transform;
            root.SetParent(parent, false);
            CreateCylinderNoCol("Drum", root, new Vector3(0f, 0f, 0.04f), new Vector3(0.14f, 0.09f, 0.14f), matSteel, Quaternion.Euler(90f, 0f, 0f));
            CreateBoxNoCol("CrankArm", root, new Vector3(0.09f, 0.04f, -0.02f), new Vector3(0.12f, 0.03f, 0.03f), matBrass);
            CreateBoxNoCol("Knob", root, new Vector3(0.14f, 0.04f, -0.07f), new Vector3(0.04f, 0.04f, 0.07f), matGrip);
            return root;
        }

        private static Transform BuildTier4RotaryDrill(Transform parent, Material matYellow, Material matSteel, Material matGrip)
        {
            var root = new GameObject("Tier4_RotaryDrill").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Motor", root, new Vector3(0f, 0.02f, 0.02f), new Vector3(0.11f, 0.12f, 0.24f), matYellow);
            CreateCylinderNoCol("Chuck", root, new Vector3(0f, 0.02f, 0.20f), new Vector3(0.08f, 0.08f, 0.08f), matSteel, Quaternion.Euler(90f, 0f, 0f));
            CreateBoxNoCol("Grip", root, new Vector3(0f, -0.09f, -0.04f), new Vector3(0.05f, 0.12f, 0.06f), matGrip);
            return root;
        }

        private static Transform BuildTier5Electric10Hole(Transform parent, Material matBlue, Material matSteel, Material matCyan)
        {
            var root = new GameObject("Tier5_Electric10Hole").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Chassis", root, new Vector3(0f, 0f, 0.05f), new Vector3(0.20f, 0.16f, 0.22f), matBlue);
            CreateBoxNoCol("FacePlate", root, new Vector3(0f, 0f, 0.165f), new Vector3(0.18f, 0.14f, 0.02f), matSteel);
            CreateBoxNoCol("LedStrip", root, new Vector3(0f, 0.09f, 0.08f), new Vector3(0.16f, 0.025f, 0.12f), matCyan);
            return root;
        }

        private static Transform BuildTier6LaserGate(Transform parent, Material matSteel, Material matCyan, Material matGrip)
        {
            var root = new GameObject("Tier6_LaserGate").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("RingL", root, new Vector3(-0.08f, 0f, 0.12f), new Vector3(0.04f, 0.16f, 0.22f), matSteel);
            CreateBoxNoCol("RingR", root, new Vector3(0.08f, 0f, 0.12f), new Vector3(0.04f, 0.16f, 0.22f), matSteel);
            CreateBoxNoCol("LaserCore", root, new Vector3(0f, 0f, 0.14f), new Vector3(0.13f, 0.12f, 0.06f), matCyan);
            CreateBoxNoCol("Grip", root, new Vector3(0f, -0.10f, -0.02f), new Vector3(0.05f, 0.10f, 0.06f), matGrip);
            return root;
        }

        private static void CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static GameObject CreateBoxNoCol(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static GameObject CreateCylinderNoCol(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }
    }
}
