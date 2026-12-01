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
            var matCaveRock = Palette.CreateLitMaterial("M_CaveRock", Palette.RockGray, 0.20f, 0f);
            var matCaveDark = Palette.CreateLitMaterial("M_CaveDark", Palette.ToolGripBlack, 0.12f, 0f);
            var matPadOutline = Palette.CreateLitMaterial("M_PadOutline", Palette.UiPanelBorder, 0.25f, 0f);
            var matColorPink = Palette.CreateLitMaterial("M_OrePink", Palette.SpoonPink, 0.6f, 0.1f, Palette.SpoonPink * 0.4f);
            var matColorTeal = Palette.CreateLitMaterial("M_OreTeal", Palette.PencilTeal, 0.6f, 0.1f, Palette.PencilTeal * 0.4f);
            var matColorGold = Palette.CreateLitMaterial("M_OreGold", Palette.CoreGold, 0.7f, 0.2f, Palette.CoreGold * 0.4f);
            var matDiamondOre = Palette.CreateLitMaterial("M_OreDiamond", Palette.PencilDiamond, 0.85f, 0.3f, Palette.PencilDiamond * 0.85f);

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
                { "OreWood", matOak }, { "OreGraphite", matLead }, { "OreSparkle", matSparkle },
                { "CaveRock", matCaveRock }, { "CaveDark", matCaveDark },
                { "TntRed", matRed }, { "ColorPink", matColorPink }, { "ColorTeal", matColorTeal }, { "ColorGold", matColorGold }, { "DiamondCrystal", matDiamondOre }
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

            // Warehouse Floor (x: -10..10, z: -12..4.2) + Backyard Forest Grass (x: -27..27, z: 4.2..40) + Side Grass Borders!
            CreateBox("Floor", room.transform, new Vector3(0f, -0.25f, -3.9f), new Vector3(21f, 0.5f, 16.2f), matFloor);
            CreateBox("BackForestGround", room.transform, new Vector3(0f, -0.25f, 22.1f), new Vector3(54f, 0.5f, 35.8f), matMeadow);
            CreateBox("SideGrassW", room.transform, new Vector3(-18.2f, -0.25f, -3.9f), new Vector3(15.4f, 0.5f, 16.2f), matMeadow);
            CreateBox("SideGrassE", room.transform, new Vector3(18.2f, -0.25f, -3.9f), new Vector3(15.4f, 0.5f, 16.2f), matMeadow);

            // Warehouse Perimeter Walls with Wide Open Back Door (z = 4.2, x: -3.6..3.6 open!) & East Loading Bay!
            CreateBox("SouthWall", room.transform, new Vector3(0f, 3.2f, -12.0f), new Vector3(21f, 6.4f, 0.6f), matWall);
            CreateBox("WestWall", room.transform, new Vector3(-10.5f, 3.2f, -3.9f), new Vector3(0.6f, 6.4f, 16.2f), matWall);
            CreateBox("BackWallL", room.transform, new Vector3(-7.0f, 3.2f, 4.2f), new Vector3(7.0f, 6.4f, 0.55f), matWall);
            CreateBox("BackWallR", room.transform, new Vector3(7.0f, 3.2f, 4.2f), new Vector3(7.0f, 6.4f, 0.55f), matWall);
            CreateBox("BackDoorHeader", room.transform, new Vector3(0f, 5.2f, 4.2f), new Vector3(7.2f, 2.4f, 0.55f), matWall);
            CreateBox("EastHeader", room.transform, new Vector3(10.5f, 5.2f, -3.9f), new Vector3(0.6f, 2.4f, 16.2f), matWall);
            CreateBox("BayPillarN", room.transform, new Vector3(10.5f, 2.0f, 1.5f), new Vector3(0.8f, 4.0f, 5.4f), matWall);
            CreateBox("BayPillarS", room.transform, new Vector3(10.5f, 2.0f, -9.2f), new Vector3(0.8f, 4.0f, 5.6f), matWall);

            for (float rz = -9f; rz <= 3f; rz += 4f)
                CreateBoxNoCol($"RoofBeam_{rz}", room.transform, new Vector3(0f, 6.2f, rz), new Vector3(20.6f, 0.32f, 0.45f), matSteel);

            var stationList = new List<FactoryStation>();

            // STARTER STATION A: Rustic Manual Workbench (Always present in empty starter warehouse!)
            var manualBench = CreateStation("Station_ManualCraftBench", room.transform, new Vector3(-2.6f, 0f, -0.4f), StationType.ManualCraftBench, matOak, matGreenGlow);
            var manualVisual = SpawnStyledObj("Assets/Models/manual_bench.obj", manualBench.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);
            AddStationCollider(manualBench.gameObject, new Vector3(0f, 0.55f, 0f), new Vector3(2.8f, 1.1f, 1.4f));
            manualBench.AnimatedPart = manualVisual.transform;
            manualBench.BurstParticles = CreateShavingParticles(manualBench.transform, new Vector3(0f, 1.15f, 0f), matShaving);
            stationList.Add(manualBench);

            // STARTER STATION B: Sharpening Bench (with Open 12-Pack Tray of Flat Unsharpened Pencils!)
            var bench = CreateStation("Station_SharpeningBench", room.transform, new Vector3(2.0f, 0f, -0.4f), StationType.SharpeningBench, matOak, matGreenGlow);
            CreateBox("TableTop", bench.transform, new Vector3(0f, 0.95f, 0f), new Vector3(2.8f, 0.16f, 1.3f), matOak);
            CreateBox("LegL", bench.transform, new Vector3(-1.15f, 0.45f, 0f), new Vector3(0.16f, 0.9f, 1.0f), matSteel);
            CreateBox("LegR", bench.transform, new Vector3(1.15f, 0.45f, 0f), new Vector3(0.16f, 0.9f, 1.0f), matSteel);
            var benchSharpener = SpawnStyledObj("Assets/Models/sharpener_crank.obj", bench.transform, new Vector3(0.55f, 1.03f, 0f), Vector3.one * 1.10f, Quaternion.Euler(0f, 180f, 0f), objMatMap);
            CreateBoxNoCol("StaedtlerTray", bench.transform, new Vector3(-0.62f, 1.07f, 0f), new Vector3(1.15f, 0.08f, 0.65f), matWhite);
            for (int rp = 0; rp < 12; rp++)
            {
                float px = -1.08f + rp * 0.082f;
                var rawGo = SpawnStyledObj("Assets/Models/pencil_hex_body.obj", bench.transform, new Vector3(px, 1.24f, 0f), new Vector3(0.70f, 0.98f, 0.70f), Quaternion.identity, objMatMap);
                rawGo.name = $"FlatPencil_{rp}";
                CreateCylinderNoCol($"FlatCap_{rp}", rawGo.transform, new Vector3(0f, -0.18f, 0f), new Vector3(0.098f, 0.03f, 0.098f), matGrip);
                CreateCylinderNoCol($"FlatEraser_{rp}", rawGo.transform, new Vector3(0f, -0.21f, 0f), new Vector3(0.090f, 0.024f, 0.090f), matEraser);
                CreateCylinderNoCol($"FlatBluntDot_{rp}", rawGo.transform, new Vector3(0f, 0.172f, 0f), new Vector3(0.032f, 0.004f, 0.032f), matLead);
            }
            bench.AnimatedPart = benchSharpener.transform;
            bench.BurstParticles = CreateShavingParticles(bench.transform, new Vector3(0.55f, 1.28f, 0f), matShaving);
            stationList.Add(bench);

            // STARTER STATION C: Packing & Sell Bay (Simple Pallet at start; Delivery Truck appears outside after buying machines!)
            var truckBay = CreateStation("Station_PackingTruckBay", room.transform, new Vector3(6.6f, 0f, -3.5f), StationType.PackingTruckBay, matCardboard, matGreenGlow);
            CreateBox("Pallet", truckBay.transform, new Vector3(0f, 0.20f, 0f), new Vector3(2.2f, 0.4f, 2.2f), matOak);
            var boxStack = CreateBoxNoCol("CartonStack", truckBay.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.2f, 0.9f, 1.2f), matCardboard);
            truckBay.AnimatedPart = boxStack.transform;
            stationList.Add(truckBay);

            var truck = SpawnStyledObj("Assets/Models/delivery_truck.obj", room.transform, new Vector3(13.8f, 0f, -3.5f), Vector3.one, Quaternion.identity, objMatMap);
            truck.name = "DeliveryTruck";

            // STARTER STATION D: Workshop Contract Board (beside Sell Bay)
            var boardSt = CreateStation("Station_OrderBoard", room.transform, new Vector3(4.8f, 0f, -0.6f), StationType.OrderBoard, matOak, matGreenGlow);
            SpawnStyledObj("Assets/Models/order_board.obj", boardSt.transform, Vector3.zero, Vector3.one, Quaternion.Euler(0f, -25f, 0f), objMatMap);
            AddStationCollider(boardSt.gameObject, new Vector3(0f, 1.1f, 0f), new Vector3(1.8f, 2.0f, 0.9f));
            stationList.Add(boardSt);

            // BACKYARD FOREST (14 Stylized Cedar Trees + 2 Giant Golden Cedar Trees!)
            Vector3[] treeSpots =
            {
                new Vector3(-16.5f, 0f, 8.0f), new Vector3(-11.2f, 0f, 7.6f), new Vector3(-6.4f, 0f, 9.4f),
                new Vector3(-18.2f, 0f, 14.0f), new Vector3(-12.6f, 0f, 13.8f), new Vector3(-6.2f, 0f, 15.8f),
                new Vector3(-16.8f, 0f, 21.0f), new Vector3(-10.0f, 0f, 21.5f), new Vector3(-2.5f, 0f, 21.0f),
                new Vector3(4.2f, 0f, 19.8f), new Vector3(6.8f, 0f, 11.2f), new Vector3(12.8f, 0f, 8.6f),
                new Vector3(18.6f, 0f, 10.4f), new Vector3(-1.2f, 0f, 13.4f),
            };
            for (int ti = 0; ti < treeSpots.Length; ti++)
            {
                var treeSt = CreateStation($"Station_CedarTree_{ti}", room.transform, treeSpots[ti], StationType.CedarTree, matMeadow, matGreenGlow);
                float treeScale = 1.05f + (ti % 3) * 0.14f;
                var standing = SpawnStyledObj("Assets/Models/cedar_tree.obj", treeSt.transform, Vector3.zero, Vector3.one * treeScale, Quaternion.Euler(0f, ti * 37f, 0f), objMatMap);
                standing.name = "StandingTree";
                var stump = SpawnStyledObj("Assets/Models/cedar_stump.obj", treeSt.transform, Vector3.zero, Vector3.one * treeScale, Quaternion.identity, objMatMap);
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

            Vector3[] goldSpots = { new Vector3(-20.0f, 0f, 23.0f), new Vector3(1.5f, 0f, 25.0f) };
            for (int gi = 0; gi < goldSpots.Length; gi++)
            {
                var goldTree = CreateStation($"Station_GoldenCedar_{gi}", room.transform, goldSpots[gi], StationType.GoldenCedarTree, matColorGold, matGreenGlow);
                var standing = SpawnStyledObj("Assets/Models/cedar_tree.obj", goldTree.transform, Vector3.zero, Vector3.one * 1.45f, Quaternion.Euler(0f, gi * 45f, 0f), objMatMap);
                standing.name = "StandingTree";
                foreach (var r in standing.GetComponentsInChildren<Renderer>(true))
                    if (r.sharedMaterial == matLeafBright || r.sharedMaterial == matLeafDark)
                        r.sharedMaterial = matColorGold;
                var stump = SpawnStyledObj("Assets/Models/cedar_stump.obj", goldTree.transform, Vector3.zero, Vector3.one * 1.45f, Quaternion.identity, objMatMap);
                stump.name = "CutStump";
                stump.SetActive(false);
                AddStationCollider(goldTree.gameObject, new Vector3(0f, 2.0f, 0f), new Vector3(2.2f, 4.0f, 2.2f));
                goldTree.AnimatedPart = standing.transform;
                goldTree.TreeStandingVisual = standing;
                goldTree.TreeStumpVisual = stump;
                goldTree.BurstParticles = CreateShavingParticles(goldTree.transform, new Vector3(0f, 1.4f, 0f), matYellow);
                var beaconTf = goldTree.transform.Find("StatusBeacon");
                if (beaconTf != null) beaconTf.localPosition = new Vector3(0f, 5.4f, 0f);
                stationList.Add(goldTree);
            }

            // 3-TIER DEEP GRAPHITE CAVE (Opening at z = 18.5, running back to z = 36.5!)
            var caveRoot = SpawnStyledObj("Assets/Models/graphite_cave.obj", room.transform, new Vector3(14.5f, 0f, 21.5f), Vector3.one * 1.15f, Quaternion.identity, objMatMap);
            caveRoot.name = "GraphiteCave";
            for (int lz = 0; lz < 3; lz++)
            {
                var cavePtGo = new GameObject($"CaveLanternLight_{lz}");
                cavePtGo.transform.SetParent(caveRoot.transform, false);
                cavePtGo.transform.localPosition = new Vector3(0f, 2.5f, -1.5f + lz * 6.0f);
                var caveLight = cavePtGo.AddComponent<Light>();
                caveLight.type = LightType.Point;
                caveLight.color = lz == 2 ? Palette.PencilDiamond : (lz == 1 ? Palette.SpoonPink : Palette.KilnOrange);
                caveLight.range = 10f;
                caveLight.intensity = 2.8f;
            }

            // Cave Tier 1: Graphite Ore Pile
            var orePile = CreateStation("Station_LeadOrePile", room.transform, new Vector3(14.5f, 0f, 20.6f), StationType.LeadOrePile, matSteel, matGreenGlow);
            var oreVisual = SpawnStyledObj("Assets/Models/graphite_pile.obj", orePile.transform, Vector3.zero, Vector3.one * 1.08f, Quaternion.identity, objMatMap);
            AddStationCollider(orePile.gameObject, new Vector3(0f, 0.7f, 0f), new Vector3(2.4f, 1.5f, 2.2f));
            orePile.AnimatedPart = oreVisual.transform;
            orePile.BurstParticles = CreateShavingParticles(orePile.transform, new Vector3(0f, 0.9f, 0f), matLead);
            stationList.Add(orePile);

            // Barrier Tier 2 (z = 23.6) + Tier 2 Color Ore Vein (z = 26.8)
            var bar2 = CreateStation("Station_CaveBarrierTier2", room.transform, new Vector3(14.5f, 0f, 23.8f), StationType.CaveBarrierTier2, matCaveRock, matGreenGlow);
            SpawnStyledObj("Assets/Models/cave_barrier.obj", bar2.transform, Vector3.zero, Vector3.one * 1.15f, Quaternion.identity, objMatMap);
            AddStationCollider(bar2.gameObject, new Vector3(0f, 1.7f, 0f), new Vector3(4.2f, 3.4f, 1.3f));
            stationList.Add(bar2);

            var colorPile = CreateStation("Station_ColorOrePile", room.transform, new Vector3(14.5f, 0f, 27.0f), StationType.ColorOrePile, matColorPink, matGreenGlow);
            var colorVis = SpawnStyledObj("Assets/Models/color_ore_pile.obj", colorPile.transform, Vector3.zero, Vector3.one * 1.15f, Quaternion.identity, objMatMap);
            AddStationCollider(colorPile.gameObject, new Vector3(0f, 0.7f, 0f), new Vector3(2.4f, 1.6f, 2.2f));
            colorPile.AnimatedPart = colorVis.transform;
            colorPile.BurstParticles = CreateShavingParticles(colorPile.transform, new Vector3(0f, 0.9f, 0f), matColorPink);
            stationList.Add(colorPile);

            // Barrier Tier 3 (z = 30.2) + Tier 3 Diamond Core Vein (z = 33.4)
            var bar3 = CreateStation("Station_CaveBarrierTier3", room.transform, new Vector3(14.5f, 0f, 30.2f), StationType.CaveBarrierTier3, matCaveRock, matGreenGlow);
            SpawnStyledObj("Assets/Models/cave_barrier.obj", bar3.transform, Vector3.zero, Vector3.one * 1.15f, Quaternion.identity, objMatMap);
            AddStationCollider(bar3.gameObject, new Vector3(0f, 1.7f, 0f), new Vector3(4.2f, 3.4f, 1.3f));
            stationList.Add(bar3);

            var diamondPile = CreateStation("Station_DiamondOrePile", room.transform, new Vector3(14.5f, 0f, 33.4f), StationType.DiamondOrePile, matDiamondOre, matGreenGlow);
            var diamondVis = SpawnStyledObj("Assets/Models/diamond_ore_pile.obj", diamondPile.transform, Vector3.zero, Vector3.one * 1.25f, Quaternion.identity, objMatMap);
            AddStationCollider(diamondPile.gameObject, new Vector3(0f, 0.8f, 0f), new Vector3(2.4f, 1.8f, 2.2f));
            diamondPile.AnimatedPart = diamondVis.transform;
            diamondPile.BurstParticles = CreateShavingParticles(diamondPile.transform, new Vector3(0f, 1.0f, 0f), matDiamondOre);
            stationList.Add(diamondPile);

            // 3 Grandpa Diary Lore Scrolls (Forest + Cave Tier 2 + Cave Tier 3!)
            Vector3[] loreSpots =
            {
                new Vector3(-16.0f, 0.35f, 23.5f),
                new Vector3(13.0f, 0.35f, 25.4f),
                new Vector3(15.8f, 0.35f, 34.4f),
            };
            for (int li = 0; li < loreSpots.Length; li++)
            {
                var lore = CreateStation($"Station_LoreNote_{li}", room.transform, loreSpots[li], StationType.LoreNote, matColorGold, matGreenGlow);
                lore.MetaIndex = li;
                var scrollVis = SpawnStyledObj("Assets/Models/lore_scroll.obj", lore.transform, Vector3.zero, Vector3.one * 1.25f, Quaternion.identity, objMatMap);
                AddStationCollider(lore.gameObject, new Vector3(0f, 0.45f, 0f), new Vector3(1.1f, 1.1f, 1.1f));
                lore.AnimatedPart = scrollVis.transform;
                var bTf = lore.transform.Find("StatusBeacon");
                if (bTf != null) bTf.localPosition = new Vector3(0f, 1.25f, 0f);
                stationList.Add(lore);
            }

            // PURCHASABLE MACHINES (Start EMPTY as floor outlines until bought in Shop [B]!)
            var sawmill = CreateStation("Station_Sawmill", room.transform, new Vector3(-6.8f, 0f, 1.8f), StationType.SawmillStation, matBlue, matGreenGlow);
            var sawPad = CreateBoxNoCol("UnpurchasedPad", sawmill.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.4f, 0.05f, 1.6f), matPadOutline);
            var sawVis = new GameObject("PurchasedVisual");
            sawVis.transform.SetParent(sawmill.transform, false);
            SpawnStyledObj("Assets/Models/sawmill_groover.obj", sawVis.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);
            var sawBlade = CreateCylinderNoCol("SpinningSawBlade", sawVis.transform, new Vector3(-0.15f, 1.30f, 0.02f), new Vector3(0.76f, 0.04f, 0.76f), matSteelBright, Quaternion.Euler(90f, 0f, 0f));
            AddStationCollider(sawmill.gameObject, new Vector3(0f, 0.75f, 0f), new Vector3(2.6f, 1.5f, 1.8f));
            sawmill.PurchasedVisualRoot = sawVis;
            sawmill.UnpurchasedPadRoot = sawPad;
            sawmill.AnimatedPart = sawBlade.transform;
            sawmill.BurstParticles = CreateShavingParticles(sawmill.transform, new Vector3(0f, 1.55f, 0f), matShaving);
            stationList.Add(sawmill);

            var press = CreateStation("Station_SandwichPress", room.transform, new Vector3(5.6f, 0f, 1.8f), StationType.SandwichPressStation, matSteel, matGreenGlow);
            var pressPad = CreateBoxNoCol("UnpurchasedPad", press.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.2f, 0.05f, 1.5f), matPadOutline);
            var pressVis = new GameObject("PurchasedVisual");
            pressVis.transform.SetParent(press.transform, false);
            SpawnStyledObj("Assets/Models/sandwich_press.obj", pressVis.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);
            var platen = CreateBoxNoCol("MovingPressPlate", pressVis.transform, new Vector3(0f, 1.56f, 0f), new Vector3(1.56f, 0.14f, 0.94f), matYellow);
            AddStationCollider(press.gameObject, new Vector3(0f, 1.1f, 0f), new Vector3(2.4f, 2.2f, 1.6f));
            press.PurchasedVisualRoot = pressVis;
            press.UnpurchasedPadRoot = pressPad;
            press.AnimatedPart = platen.transform;
            press.BurstParticles = CreateShavingParticles(press.transform, new Vector3(0f, 1.35f, 0f), matShaving);
            stationList.Add(press);

            var kiln = CreateStation("Station_LeadKiln", room.transform, new Vector3(-7.0f, 0f, -3.5f), StationType.LeadKilnStation, matSteel, matGreenGlow);
            var kilnPad = CreateBoxNoCol("UnpurchasedPad", kiln.transform, new Vector3(0f, 0.03f, 0f), new Vector3(2.2f, 0.05f, 2.0f), matPadOutline);
            var kilnVis = new GameObject("PurchasedVisual");
            kilnVis.transform.SetParent(kiln.transform, false);
            SpawnStyledObj("Assets/Models/lead_kiln.obj", kilnVis.transform, Vector3.zero, Vector3.one, Quaternion.Euler(0f, 90f, 0f), objMatMap);
            var kilnPtGo = new GameObject("KilnLight");
            kilnPtGo.transform.SetParent(kilnVis.transform, false);
            kilnPtGo.transform.localPosition = new Vector3(1.8f, 1.1f, 0f);
            var kilnPt = kilnPtGo.AddComponent<Light>();
            kilnPt.type = LightType.Point;
            kilnPt.color = Palette.KilnOrange;
            kilnPt.range = 8f;
            kilnPt.intensity = 0f;
            AddStationCollider(kiln.gameObject, new Vector3(0f, 1.3f, 0f), new Vector3(2.3f, 2.6f, 2.2f));
            kiln.PurchasedVisualRoot = kilnVis;
            kiln.UnpurchasedPadRoot = kilnPad;
            kiln.AccentLight = kilnPt;
            stationList.Add(kiln);

            // Auto-Gatherer Visual Bots (Stylized OBJs — hidden until AutoGatherUnlocked!)
            var loggerBot = SpawnStyledObj("Assets/Models/auto_logger_bot.obj", room.transform, new Vector3(-6.4f, 0f, 11.4f), Vector3.one * 1.1f, Quaternion.Euler(0f, 20f, 0f), objMatMap);
            loggerBot.name = "AutoLoggerBot";
            loggerBot.SetActive(false);

            var minerBot = SpawnStyledObj("Assets/Models/auto_miner_cart.obj", room.transform, new Vector3(11.6f, 0f, 17.5f), Vector3.one * 1.1f, Quaternion.Euler(0f, -15f, 0f), objMatMap);
            minerBot.name = "AutoMinerBot";
            minerBot.SetActive(false);

            // Phase 4: Spline Conveyor Belt linking Sawmill -> Sandwich Press -> Truck Bay!
            var convRoot = new GameObject("SplineConveyorRoot");
            convRoot.transform.SetParent(room.transform, false);
            CreateBoxNoCol("BeltNorth", convRoot.transform, new Vector3(-0.6f, 0.95f, 1.8f), new Vector3(13.6f, 0.16f, 0.85f), matBelt);
            CreateBoxNoCol("BeltEast", convRoot.transform, new Vector3(6.6f, 0.95f, -0.8f), new Vector3(0.85f, 0.16f, 5.2f), matBelt);

            var paintBooth = SpawnStyledObj("Assets/Models/paint_booth.obj", room.transform, new Vector3(1.2f, 1.05f, 1.8f), Vector3.one, Quaternion.identity, objMatMap);
            paintBooth.name = "PaintBooth";

            var robotRoot = new GameObject("PackingRobotArm");
            robotRoot.transform.SetParent(room.transform, false);
            robotRoot.transform.position = new Vector3(6.6f, 1.15f, -2.0f);
            CreateCylinderNoCol("Pedestal", robotRoot.transform, Vector3.zero, new Vector3(0.45f, 0.5f, 0.45f), matSteel);
            var armPivot = new GameObject("ArmPivot").transform;
            armPivot.SetParent(robotRoot.transform, false);
            armPivot.localPosition = new Vector3(0f, 0.5f, 0f);
            SpawnStyledObj("Assets/Models/packing_robot.obj", armPivot, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap);

            Transform[] wps = new Transform[3];
            wps[0] = CreateWaypoint("WP0", convRoot.transform, new Vector3(-6.8f, 1.04f, 1.8f));
            wps[1] = CreateWaypoint("WP1", convRoot.transform, new Vector3(6.6f, 1.04f, 1.8f));
            wps[2] = CreateWaypoint("WP2", convRoot.transform, new Vector3(6.6f, 1.04f, -3.0f));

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
            fps.SharpenerTierPivots[0] = SpawnStyledObj("Assets/Models/tier1_knife.obj", toolRig.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap).transform;
            fps.SharpenerTierPivots[0].name = "Tier1_UtilityKnife";
            fps.SharpenerTierPivots[1] = SpawnStyledObj("Assets/Models/tier2_mini_sharpener.obj", toolRig.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap).transform;
            fps.SharpenerTierPivots[1].name = "Tier2_MiniSharpener";
            fps.SharpenerTierPivots[2] = SpawnStyledObj("Assets/Models/sharpener_crank.obj", toolRig.transform, new Vector3(0f, -0.08f, 0.04f), Vector3.one * 0.48f, Quaternion.Euler(0f, 180f, 0f), objMatMap).transform;
            fps.SharpenerTierPivots[2].name = "Tier3_CrankSharpener";
            fps.SharpenerTierPivots[3] = SpawnStyledObj("Assets/Models/tier4_rotary_drill.obj", toolRig.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap).transform;
            fps.SharpenerTierPivots[3].name = "Tier4_RotaryDrill";
            fps.SharpenerTierPivots[4] = SpawnStyledObj("Assets/Models/electric_sharpener_10hole.obj", toolRig.transform, Vector3.zero, Vector3.one * 0.95f, Quaternion.Euler(0f, 168f, 0f), objMatMap).transform;
            fps.SharpenerTierPivots[4].name = "Tier5_Electric10Hole";
            fps.SharpenerTierPivots[5] = SpawnStyledObj("Assets/Models/tier6_laser_gate.obj", toolRig.transform, Vector3.zero, Vector3.one, Quaternion.identity, objMatMap).transform;
            fps.SharpenerTierPivots[5].name = "Tier6_LaserGate";

            // Carried Wood Logs stack in player's left arm (shows 1..5 logs as you carry them back to warehouse!)
            var carryGroup = new GameObject("CarriedLogsGroup");
            carryGroup.transform.SetParent(camGo.transform, false);
            carryGroup.transform.localPosition = new Vector3(-0.34f, -0.26f, 0.44f);
            carryGroup.transform.localRotation = Quaternion.Euler(8f, 18f, -10f);
            var carrySlots = new GameObject[5];
            for (int ci = 0; ci < 5; ci++)
            {
                Vector3 off = new Vector3((ci % 2) * 0.14f, (ci / 2) * 0.12f, 0f);
                var clog = SpawnStyledObj("Assets/Models/dropped_log.obj", carryGroup.transform, off, Vector3.one * 0.52f, Quaternion.Euler(0f, 90f, 0f), objMatMap);
                clog.name = $"CarriedLog_{ci}";
                clog.SetActive(false);
                carrySlots[ci] = clog;
            }
            carryGroup.SetActive(false);
            fps.CarriedLogsGroup = carryGroup.transform;
            fps.CarriedLogSlots = carrySlots;

            // GameSystem & Inactive Pickup Templates for physical Wood Log & Graphite Ore drops
            var sysGo = new GameObject("GameSystem");
            sysGo.AddComponent<SynthAudio>();

            var dropLogTpl = SpawnStyledObj("Assets/Models/dropped_log.obj", sysGo.transform, Vector3.zero, Vector3.one * 1.1f, Quaternion.identity, objMatMap);
            dropLogTpl.name = "DroppedLogTemplate";
            dropLogTpl.SetActive(false);

            var dropOreTpl = SpawnStyledObj("Assets/Models/dropped_ore.obj", sysGo.transform, Vector3.zero, Vector3.one * 1.25f, Quaternion.identity, objMatMap);
            dropOreTpl.name = "DroppedOreTemplate";
            dropOreTpl.SetActive(false);

            // UI Canvas & EventSystem
            var canvasGo = new GameObject("UI_Canvas");
            var hud = canvasGo.AddComponent<GameHudAndShell>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            var convSys = sysGo.AddComponent<SplineConveyorSystem>();
            convSys.ConveyorRoot = convRoot.transform;
            convSys.PaintBoothVisual = paintBooth.transform;
            convSys.RobotArmPivot = armPivot;
            convSys.TruckRoot = truck.transform;
            convSys.Waypoints = wps;

            var loop = sysGo.AddComponent<GameLoop>();
            loop.Player = fps;
            loop.Hud = hud;
            loop.Conveyor = convSys;
            loop.Stations = stationList.ToArray();
            loop.DroppedLogTemplate = dropLogTpl;
            loop.DroppedOreTemplate = dropOreTpl;
            loop.AutoLoggerVisual = loggerBot;
            loop.AutoMinerVisual = minerBot;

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
