using UnityEngine;

namespace ThePencilRoom.Editor
{
    public static partial class PencilRoomBuilder
    {
        /// <summary>
        /// Builds the complete 1:1 meter Modular Room Architecture Kit ([00_Modular_RoomKit])
        /// and matte-grey clay Hero Asset Blockouts ([06_Hero_Asset_Blockout]) across all
        /// previously bare walls, corners, ceiling bays, and Stations 3-7 / SW / SE / Dorm zones.
        ///
        /// Design goal: Lock room framing and exact real-world Hero Asset volumes first so
        /// every corner reads purposefully filled and you know exactly which 3D models to create next.
        /// </summary>
        private static void BuildModularRoomKitAndHeroBlockout(
            Transform room,
            Transform grpArchLight,
            Material matConcreteWall,
            Material matConcreteDark,
            Material matSteel,
            Material matOak)
        {
            var grpModular = new GameObject("[00_Modular_RoomKit]").transform;
            grpModular.SetParent(room, false);
            grpModular.SetAsFirstSibling();

            var grpHero = new GameObject("[06_Hero_Asset_Blockout]").transform;
            grpHero.SetParent(room, false);

            // Consistent matte clay blockout palette (untextured grey clay so Hero slots stand out cleanly for replacement)
            var matClayPrimary = MakeMat(new Color(0.56f, 0.58f, 0.60f), 0.14f, 0.04f); // Neutral clay
            var matClayTrim    = MakeMat(new Color(0.34f, 0.36f, 0.39f), 0.22f, 0.14f); // Dark slate accent
            var matClayWarm    = MakeMat(new Color(0.64f, 0.61f, 0.56f), 0.12f, 0.02f); // Warm paper/wood clay
            var matBeamSteel   = MakeMat(new Color(0.16f, 0.17f, 0.18f), 0.28f, 0.58f);
            var matBaseboard   = MakeMat(new Color(0.22f, 0.23f, 0.24f), 0.18f, 0.08f);
            var matRubberMat   = MakeMat(new Color(0.11f, 0.11f, 0.12f), 0.22f, 0.05f);
            var matYellowLine  = MakeMat(new Color(0.68f, 0.56f, 0.20f), 0.12f, 0.00f);
            var matCamLed      = MakeMat(new Color(0.95f, 0.16f, 0.12f), 0.55f, 0.00f, new Color(1.0f, 0.16f, 0.12f) * 2.2f);

            // =========================================================================
            // PART A: [00_Modular_RoomKit] — Pilasters, Ceiling I-Beam Grid, Baseboards,
            // South/West Overhead HVAC & Pipes, and Connecting Floor Safety Lanes
            // =========================================================================

            // 1. Modular Concrete Wall Pilasters (0.36m x 2.50m x 0.36m) framing every wall bay
            var pilasterRoot = new GameObject("Modular_WallPilasters").transform;
            pilasterRoot.SetParent(grpModular, false);
            (string name, Vector3 pos)[] pilasters =
            {
                ("Pillar_NE_Corner",      new Vector3( 4.36f, 0f,  4.16f)),
                ("Pillar_South_WestEnd",  new Vector3(-2.62f, 0f, -6.02f)),
                ("Pillar_South_Center",   new Vector3(-0.42f, 0f, -6.02f)), // Divides BenchF1 (St 3-4) & BenchF2 (St 5-6)
                ("Pillar_South_EastMid",  new Vector3( 1.95f, 0f, -6.02f)), // Separates St 6 from SE Storage Bay
                ("Pillar_SE_Corner",      new Vector3( 4.36f, 0f, -6.02f)),
                ("Pillar_West_NorthMid",  new Vector3(-6.16f, 0f,  1.85f)),
                ("Pillar_West_SouthMid",  new Vector3(-6.16f, 0f, -0.58f)),
                ("Pillar_SW_Corner",      new Vector3(-6.16f, 0f, -3.02f)),
                ("Pillar_SW_StepCorner",  new Vector3(-2.82f, 0f, -3.14f)),
                ("Pillar_East_HatchN",    new Vector3( 4.36f, 0f, -0.35f)), // Between Archive Door & Delivery Hatch
                ("Pillar_East_HatchS",    new Vector3( 4.36f, 0f, -2.28f)),
                ("Pillar_East_SouthMid",  new Vector3( 4.36f, 0f, -4.15f)),
            };
            foreach (var (pName, pPos) in pilasters)
            {
                var p = SpawnGlb("Assets/Art/Models/SM_Concrete_Pillar.glb", pilasterRoot, pPos, 2.50f, Quaternion.identity);
                p.name = pName;
                FitObjectToExactBounds(p, 0.34f, 2.50f, 0.34f, 0f);
                ApplyMaterialToAllSlots(p, matConcreteWall);
            }

            // 2. Continuous Ceiling Steel I-Beam Grid across South Bay, East Bay & Archive (Y = 2.41m)
            var beamsRoot = new GameObject("Modular_CeilingIBeamGrid").transform;
            beamsRoot.SetParent(grpModular, false);
            MakeBoxNoCol("Ceiling_IBeam_CenterSouth",    beamsRoot, new Vector3(-1.82f, 2.41f, -4.75f), new Vector3(0.24f, 0.18f,  3.10f), matBeamSteel);
            MakeBoxNoCol("Ceiling_IBeam_EastLong",       beamsRoot, new Vector3( 1.95f, 2.41f, -0.90f), new Vector3(0.24f, 0.18f, 10.65f), matBeamSteel);
            MakeBoxNoCol("Ceiling_IBeam_CrossMidSouth",  beamsRoot, new Vector3(-0.90f, 2.44f, -3.15f), new Vector3(10.85f, 0.12f, 0.20f), matBeamSteel);
            MakeBoxNoCol("Ceiling_IBeam_CrossSouthWall", beamsRoot, new Vector3( 0.90f, 2.44f, -5.78f), new Vector3( 7.35f, 0.12f, 0.18f), matBeamSteel);
            MakeBoxNoCol("Ceiling_IBeam_ArchiveMain",    beamsRoot, new Vector3( 7.00f, 2.42f,  1.40f), new Vector3( 0.20f, 0.16f, 4.00f), matBeamSteel);
            MakeBoxNoCol("Ceiling_IBeam_DormMain",       beamsRoot, new Vector3(-8.40f, 2.42f, -1.20f), new Vector3( 4.00f, 0.16f, 0.20f), matBeamSteel);

            // 3. Modular Concrete Baseboard / Kick-Plinth Trim along all bare concrete walls (0.16m H x 0.06m D)
            var trimRoot = new GameObject("Modular_ConcreteBaseboards").transform;
            trimRoot.SetParent(grpModular, false);
            MakeBoxNoCol("Baseboard_SouthFinish", trimRoot, new Vector3( 0.88f, 0.08f, -6.06f), new Vector3(7.45f, 0.16f, 0.06f), matBaseboard);
            MakeBoxNoCol("Baseboard_SouthWest",   trimRoot, new Vector3(-4.58f, 0.08f, -3.06f), new Vector3(3.60f, 0.16f, 0.06f), matBaseboard);
            MakeBoxNoCol("Baseboard_DelivWest",   trimRoot, new Vector3(-2.66f, 0.08f, -4.68f), new Vector3(0.06f, 0.16f, 3.10f), matBaseboard);
            MakeBoxNoCol("Baseboard_EastSouth",   trimRoot, new Vector3( 4.42f, 0.08f, -4.10f), new Vector3(0.06f, 0.16f, 4.10f), matBaseboard);
            MakeBoxNoCol("Baseboard_WestNorth",   trimRoot, new Vector3(-6.23f, 0.08f,  1.65f), new Vector3(0.06f, 0.16f, 5.20f), matBaseboard);
            MakeBoxNoCol("Baseboard_DormNorth",   trimRoot, new Vector3(-8.40f, 0.08f,  0.66f), new Vector3(3.90f, 0.16f, 0.06f), matBaseboard);
            MakeBoxNoCol("Baseboard_DormSouth",   trimRoot, new Vector3(-8.40f, 0.08f, -3.06f), new Vector3(3.90f, 0.16f, 0.06f), matBaseboard);

            // 4. Overhead HVAC Ducts & Wall Conduit Runs along South & West walls (matching North wall industrial ceiling!)
            var mepRoot = new GameObject("Modular_OverheadMEP").transform;
            mepRoot.SetParent(grpModular, false);
            foreach (float sx in new[] { -1.45f, 1.05f, 3.25f })
            {
                var sDuct = SpawnGlb("Assets/Art/Models/SM_St1_AirDuct.glb", mepRoot, new Vector3(sx, 2.24f, -5.90f), 2.55f, Quaternion.Euler(0f, 180f, 0f));
                sDuct.name = $"HVAC_SouthDuct_{sx:F1}";
                sDuct.transform.localScale = new Vector3(sDuct.transform.localScale.x, sDuct.transform.localScale.y * 0.55f, sDuct.transform.localScale.z * 0.55f);
            }
            var westPipe1 = SpawnGlb("Assets/Art/Models/SM_Pipe_Run.glb", mepRoot, new Vector3(-6.12f, 2.26f, 1.80f), 4.20f, Quaternion.identity);
            westPipe1.name = "OverheadPipe_WestNorth";
            var westPipe2 = SpawnGlb("Assets/Art/Models/SM_Pipe_Run.glb", mepRoot, new Vector3(-6.12f, 2.26f, -1.65f), 2.80f, Quaternion.identity);
            westPipe2.name = "OverheadPipe_WestSouth";
            var eastPipeS = SpawnGlb("Assets/Art/Models/SM_Pipe_Run.glb", mepRoot, new Vector3(4.34f, 2.26f, -3.95f), 4.10f, Quaternion.identity);
            eastPipeS.name = "OverheadPipe_EastSouth";

            var condS1 = SpawnGlb("Assets/Art/Models/SM_Wall_Conduit.glb", mepRoot, new Vector3(-0.42f, 0.78f, -6.02f), 1.65f, Quaternion.identity);
            condS1.name = "WallConduit_SouthCenter";
            var condSE = SpawnGlb("Assets/Art/Models/SM_Wall_Conduit.glb", mepRoot, new Vector3(4.36f, 0.78f, -3.40f), 1.65f, Quaternion.Euler(0f, -90f, 0f));
            condSE.name = "WallConduit_EastSouth";
            var condSW = SpawnGlb("Assets/Art/Models/SM_Wall_Conduit.glb", mepRoot, new Vector3(-4.82f, 0.78f, -3.04f), 1.65f, Quaternion.identity);
            condSW.name = "WallConduit_SouthWest";

            // 5. Connecting Yellow Safety Floor Markings for Delivery Zone, SE Storage Bay & Center Aisle
            var laneRoot = new GameObject("Modular_FloorSafetyLanes").transform;
            laneRoot.SetParent(grpModular, false);
            // SE Storage Bay perimeter yellow line (X +2.45..+4.40, Z -6.05..-2.35)
            MakeBoxNoCol("SafetyLine_SEBay_W",    laneRoot, new Vector3(2.48f, 0.004f, -4.18f), new Vector3(0.062f, 0.004f, 3.65f), matYellowLine);
            MakeBoxNoCol("SafetyLine_SEBay_N",    laneRoot, new Vector3(3.44f, 0.004f, -2.35f), new Vector3(1.96f,  0.004f, 0.062f), matYellowLine);
            // Delivery Hatch standing box (X +3.10..+4.40, Z -2.20..-0.90)
            MakeBoxNoCol("SafetyLine_Delivery_W", laneRoot, new Vector3(3.08f, 0.004f, -1.55f), new Vector3(0.062f, 0.004f, 1.32f), matYellowLine);
            MakeBoxNoCol("SafetyLine_Delivery_N", laneRoot, new Vector3(3.74f, 0.004f, -0.90f), new Vector3(1.36f,  0.004f, 0.062f), matYellowLine);
            // South-West Locker & Wash Sink perimeter (X -6.20..-2.90, Z -2.32)
            MakeBoxNoCol("SafetyLine_SWZone_N",   laneRoot, new Vector3(-4.55f, 0.004f, -2.32f), new Vector3(3.30f, 0.004f, 0.062f), matYellowLine);

            // =========================================================================
            // PART B: [06_Hero_Asset_Blockout] — 20 Exact 1:1m Matte-Grey Clay Hero Slots
            // =========================================================================

            // --- ZONE 1: SOUTH-WEST & WEST WALL (outside Dorm #07) ---
            BuildHeroLockerUnit(grpHero, "HERO_01_WorkerLockers_06_07", new Vector3(-5.38f, 0f, -2.84f), matClayPrimary, matClayTrim);
            BuildHeroWashSink(grpHero, "HERO_02_UtilityWashSink", new Vector3(-4.26f, 0f, -2.82f), matClayPrimary, matClayTrim);
            BuildHeroElectricalCabinet(grpHero, "HERO_03_HighVoltageCabinet", new Vector3(-6.02f, 0f, -0.45f), matClayPrimary, matClayTrim);
            BuildHeroNoticeBoard(grpHero, "HERO_04_FactoryNoticeBoard", new Vector3(-3.35f, 1.52f, -3.05f), Quaternion.identity, matClayWarm, matClayTrim);

            // --- ZONE 2: STATIONS 3 & 4 (Glue Press & Sanding — BenchF1 at X=-1.55, Z=-5.45) ---
            BuildHeroPendantLamp(grpHero, "HERO_05_St34_OverheadPendantLamp", new Vector3(-1.55f, 2.08f, -5.45f), matClayTrim, new Color(0.95f, 0.86f, 0.68f), 2.8f);
            BuildHeroPegboard(grpHero, "HERO_06_St34_WallClampPegboard", new Vector3(-1.55f, 1.44f, -6.04f), 1.45f, 0.74f, matClayWarm, matClayTrim);
            BuildHeroRubberMat(grpHero, "HERO_07_St34_FloorRubberMat", new Vector3(-1.55f, 0f, -4.42f), 1.68f, 0.80f, matRubberMat);
            BuildHeroDustExtractor(grpHero, "HERO_08_St34_DustExtractorDrum", new Vector3(-2.40f, 0f, -4.68f), matClayPrimary, matClayTrim);
            BuildHeroTallRack(grpHero, "HERO_09_St34_GlueSupplyShelf", new Vector3(-2.44f, 0f, -3.82f), Quaternion.Euler(0f, 90f, 0f), 1.02f, 1.82f, 0.44f, 4, matClayPrimary, matClayTrim, matClayWarm);

            // --- ZONE 3: STATIONS 5 & 6 (Paint & Sharpen/Inspect — BenchF2 at X=+0.72, Z=-5.45) ---
            BuildHeroPendantLamp(grpHero, "HERO_10_St56_OverheadPendantLamp", new Vector3(0.72f, 2.08f, -5.45f), matClayTrim, new Color(0.95f, 0.88f, 0.72f), 2.8f);
            BuildHeroWallPaintShelf(grpHero, "HERO_11_St56_WallPaintShelfRack", new Vector3(0.72f, 1.48f, -5.96f), 1.58f, 0.76f, 0.24f, matClayPrimary, matClayTrim, matClayWarm);
            BuildHeroRubberMat(grpHero, "HERO_12_St56_FloorRubberMat", new Vector3(0.72f, 0f, -4.42f), 1.68f, 0.80f, matRubberMat);
            BuildHeroDryingRack(grpHero, "HERO_13_St56_PencilDryingRack", new Vector3(2.24f, 0f, -5.72f), matClayPrimary, matClayTrim, matClayWarm);

            // --- ZONE 4: SOUTH-EAST STORAGE CORNER & DELIVERY HATCH ---
            BuildHeroTallRack(grpHero, "HERO_14_SE_WarehouseRack", new Vector3(3.54f, 0f, -5.76f), Quaternion.identity, 1.52f, 2.02f, 0.58f, 4, matClayPrimary, matClayTrim, matClayWarm);
            BuildHeroCratePallet(grpHero, "HERO_15_SE_ShippingCratePallet", new Vector3(3.96f, 0f, -4.42f), matClayWarm, matClayPrimary);
            BuildHeroDispatchCart(grpHero, "HERO_16_SE_RollingDispatchCart", new Vector3(3.86f, 0f, -2.92f), matClayPrimary, matClayTrim, matClayWarm);
            BuildHeroIntercomBoard(grpHero, "HERO_17_Delivery_IntercomOrderBoard", new Vector3(4.38f, 1.46f, -0.78f), matClayPrimary, matClayTrim, matCamLed);
            BuildHeroRubberMat(grpHero, "HERO_18_Delivery_FloorMat", new Vector3(3.56f, 0f, -1.55f), 0.74f, 1.10f, matRubberMat);

            // --- ZONE 5: OVERHEAD SURVEILLANCE & DORM #07 NORTH WALL ---
            BuildHeroSurveillanceCamera(grpHero, "HERO_19_Ceiling_SurveillanceCamera", new Vector3(-1.82f, 2.26f, -0.35f), matClayTrim, matClayPrimary, matCamLed);
            BuildHeroDormDeskAndLocker(grpHero, "HERO_20_Dorm_DeskAndLocker", new Vector3(-8.20f, 0f, 0.36f), matClayPrimary, matClayTrim, matClayWarm);
        }

        // =========================================================================
        // CLEAN SILHOUETTE GREYBOX HERO BUILDERS (1:1 REAL-WORLD METER SCALE)
        // =========================================================================

        private static void BuildHeroLockerUnit(Transform parent, string name, Vector3 pos, Material clay, Material trim)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // 0.92m W x 1.92m H x 0.48m D double worker locker (#06 / #07)
            MakeBox("LockerBody", root, new Vector3(0f, 0.96f, 0f), new Vector3(0.92f, 1.92f, 0.48f), clay);
            MakeBoxNoCol("LockerPlinth", root, new Vector3(0f, 0.05f, 0.01f), new Vector3(0.94f, 0.10f, 0.49f), trim);
            MakeBoxNoCol("LockerDoorDivider", root, new Vector3(0f, 0.98f, 0.245f), new Vector3(0.025f, 1.80f, 0.015f), trim);
            foreach (float dx in new[] { -0.22f, 0.22f })
            {
                // Louver vents top & bottom + recessed handle + number plaque
                MakeBoxNoCol("VentTop", root, new Vector3(dx, 1.66f, 0.245f), new Vector3(0.28f, 0.14f, 0.012f), trim);
                MakeBoxNoCol("VentBot", root, new Vector3(dx, 0.28f, 0.245f), new Vector3(0.28f, 0.12f, 0.012f), trim);
                MakeBoxNoCol("Handle",  root, new Vector3(dx + (dx < 0 ? 0.14f : -0.14f), 1.05f, 0.255f), new Vector3(0.028f, 0.14f, 0.03f), trim);
            }
        }

        private static void BuildHeroWashSink(Transform parent, string name, Vector3 pos, Material clay, Material trim)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // 0.78m W x 0.90m H x 0.52m D industrial utility wash sink + wall backsplash + mirror
            MakeBox("SinkBasin", root, new Vector3(0f, 0.76f, 0f), new Vector3(0.78f, 0.26f, 0.52f), clay);
            MakeBoxNoCol("SinkHollow", root, new Vector3(0f, 0.895f, 0.02f), new Vector3(0.68f, 0.015f, 0.40f), trim);
            MakeBoxNoCol("Backsplash", root, new Vector3(0f, 1.02f, -0.24f), new Vector3(0.78f, 0.28f, 0.04f), clay);
            MakeBoxNoCol("FaucetStem", root, new Vector3(0f, 1.02f, -0.18f), new Vector3(0.04f, 0.22f, 0.04f), trim);
            MakeBoxNoCol("FaucetSpout", root, new Vector3(0f, 1.12f, -0.09f), new Vector3(0.035f, 0.035f, 0.20f), trim);
            foreach (float lx in new[] { -0.34f, 0.34f })
                foreach (float lz in new[] { -0.21f, 0.21f })
                    MakeBoxNoCol("SinkLeg", root, new Vector3(lx, 0.32f, lz), new Vector3(0.045f, 0.64f, 0.045f), trim);
            MakeBoxNoCol("DrainPipe", root, new Vector3(0f, 0.32f, -0.10f), new Vector3(0.06f, 0.62f, 0.06f), trim);
            // Wall cabinet / mirror silhouette above sink
            MakeBoxNoCol("MirrorFrame", root, new Vector3(0f, 1.54f, -0.24f), new Vector3(0.56f, 0.62f, 0.05f), trim);
            MakeBoxNoCol("MirrorGlass", root, new Vector3(0f, 1.54f, -0.21f), new Vector3(0.48f, 0.54f, 0.015f), clay);
        }

        private static void BuildHeroElectricalCabinet(Transform parent, string name, Vector3 pos, Material clay, Material trim)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // 0.46m D (X) x 1.18m H x 0.58m W (Z) floor junction transformer cabinet against West wall
            MakeBox("CabinetBody", root, new Vector3(0f, 0.59f, 0f), new Vector3(0.46f, 1.18f, 0.58f), clay);
            MakeBoxNoCol("CabinetBase", root, new Vector3(0f, 0.05f, 0f), new Vector3(0.48f, 0.10f, 0.60f), trim);
            MakeBoxNoCol("CabinetDoorLip", root, new Vector3(0.235f, 0.62f, 0f), new Vector3(0.02f, 1.00f, 0.50f), trim);
            MakeBoxNoCol("TopConduitStubA", root, new Vector3(-0.08f, 1.48f, -0.14f), new Vector3(0.05f, 0.62f, 0.05f), trim);
            MakeBoxNoCol("TopConduitStubB", root, new Vector3(-0.08f, 1.48f,  0.14f), new Vector3(0.05f, 0.62f, 0.05f), trim);
        }

        private static void BuildHeroNoticeBoard(Transform parent, string name, Vector3 pos, Quaternion rot, Material warmClay, Material trim)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = rot;

            // 1.15m W x 0.88m H x 0.06m D framed factory quota / safety notice board
            MakeBoxNoCol("BoardFrame", root, Vector3.zero, new Vector3(1.18f, 0.90f, 0.05f), trim);
            MakeBoxNoCol("BoardCork",  root, new Vector3(0f, 0f, 0.022f), new Vector3(1.08f, 0.80f, 0.02f), warmClay);
            // Pinned document silhouettes
            MakeBoxNoCol("SheetA", root, new Vector3(-0.30f,  0.12f, 0.036f), new Vector3(0.24f, 0.32f, 0.008f), MakeMat(new Color(0.76f, 0.75f, 0.72f), 0.1f, 0f));
            MakeBoxNoCol("SheetB", root, new Vector3( 0.04f,  0.08f, 0.036f), new Vector3(0.28f, 0.36f, 0.008f), MakeMat(new Color(0.74f, 0.73f, 0.70f), 0.1f, 0f));
            MakeBoxNoCol("SheetC", root, new Vector3( 0.34f, -0.10f, 0.036f), new Vector3(0.22f, 0.28f, 0.008f), MakeMat(new Color(0.76f, 0.75f, 0.72f), 0.1f, 0f));
        }

        private static void BuildHeroPendantLamp(Transform parent, string name, Vector3 pos, Material trim, Color lightColor, float intensity)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // Cord up to 2.50m ceiling + real industrial enamel lamp silhouette
            float cordLen = Mathf.Max(0.10f, 2.50f - pos.y);
            MakeBoxNoCol("LampCord", root, new Vector3(0f, cordLen * 0.5f, 0f), new Vector3(0.022f, cordLen, 0.022f), trim);
            var dome = SpawnGlb("Assets/Models/CC0/wall_lamp.glb", root, new Vector3(0f, -0.02f, 0f), 0.40f, Quaternion.Euler(180f, 0f, 0f));
            dome.name = "LampDomeShade";
            ApplyMaterialToAllSlots(dome, trim);
            CreatePointLight(name + "_Light", root, new Vector3(0f, -0.14f, 0f), lightColor, 4.6f, intensity, LightmapBakeType.Baked);
        }

        private static void BuildHeroPegboard(Transform parent, string name, Vector3 pos, float width, float height, Material warmClay, Material trim)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            MakeBoxNoCol("PegFrame", root, Vector3.zero, new Vector3(width + 0.06f, height + 0.06f, 0.04f), trim);
            MakeBoxNoCol("PegBoard", root, new Vector3(0f, 0f, 0.018f), new Vector3(width, height, 0.02f), warmClay);
            // Hanging bar-clamp & tool silhouettes
            for (int i = 0; i < 6; i++)
            {
                float x = -width * 0.38f + i * (width * 0.76f / 5f);
                float h = (i % 2 == 0) ? 0.34f : 0.24f;
                MakeBoxNoCol($"ToolSilhouette_{i}", root, new Vector3(x, 0.04f, 0.045f), new Vector3(0.045f, h, 0.028f), trim);
            }
        }

        private static void BuildHeroRubberMat(Transform parent, string name, Vector3 pos, float widthX, float depthZ, Material matRubber)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            MakeBoxNoCol("MatBody", root, new Vector3(0f, 0.008f, 0f), new Vector3(widthX, 0.016f, depthZ), matRubber);
        }

        private static void BuildHeroDustExtractor(Transform parent, string name, Vector3 pos, Material clay, Material trim)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // 0.44m x 0.90m x 0.44m sanding dust collector canister + motor head + hose stub
            MakeBox("CanisterBase", root, new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.64f, 0.42f), clay);
            MakeBoxNoCol("MotorHead", root, new Vector3(0f, 0.74f, 0f), new Vector3(0.36f, 0.20f, 0.36f), trim);
            MakeBoxNoCol("HosePort",  root, new Vector3(0.18f, 0.56f, -0.10f), new Vector3(0.14f, 0.09f, 0.09f), trim);
        }

        private static void BuildHeroWallPaintShelf(Transform parent, string name, Vector3 pos, float w, float h, float d, Material clay, Material trim, Material warmClay)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // 2-tier wall shelf with placeholder paint cans & solvent jugs
            MakeBoxNoCol("Shelf_Bottom", root, new Vector3(0f, -h * 0.24f, 0f), new Vector3(w, 0.035f, d), trim);
            MakeBoxNoCol("Shelf_Top",    root, new Vector3(0f,  h * 0.24f, 0f), new Vector3(w, 0.035f, d), trim);
            foreach (float bx in new[] { -w * 0.42f, 0f, w * 0.42f })
                MakeBoxNoCol("WallBracket", root, new Vector3(bx, 0f, -d * 0.44f), new Vector3(0.04f, h * 0.78f, 0.04f), trim);
            for (int c = 0; c < 5; c++)
            {
                float cx = -w * 0.36f + c * (w * 0.72f / 4f);
                MakeBoxNoCol($"PaintCanSlot_{c}", root, new Vector3(cx, -h * 0.24f + 0.09f, 0.01f), new Vector3(0.11f, 0.14f, 0.11f), clay);
            }
            for (int b = 0; b < 3; b++)
            {
                float bx = -w * 0.30f + b * (w * 0.30f);
                MakeBoxNoCol($"SolventBoxSlot_{b}", root, new Vector3(bx, h * 0.24f + 0.10f, 0.01f), new Vector3(0.26f, 0.16f, 0.16f), warmClay);
            }
        }

        private static void BuildHeroDryingRack(Transform parent, string name, Vector3 pos, Material clay, Material trim, Material warmClay)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // 0.72m W x 1.54m H x 0.56m D multi-tier pencil drying rack
            MakeBox("DryingRackCollider", root, new Vector3(0f, 0.77f, 0f), new Vector3(0.72f, 1.54f, 0.56f), clay).GetComponent<Renderer>().enabled = false;
            foreach (float px in new[] { -0.34f, 0.34f })
                foreach (float pz in new[] { -0.25f, 0.25f })
                    MakeBoxNoCol("RackPost", root, new Vector3(px, 0.77f, pz), new Vector3(0.04f, 1.54f, 0.04f), trim);
            for (int t = 0; t < 5; t++)
            {
                float ty = 0.22f + t * 0.29f;
                MakeBoxNoCol($"DryTray_{t}", root, new Vector3(0f, ty, 0f), new Vector3(0.68f, 0.03f, 0.50f), clay);
                if (t < 3)
                    MakeBoxNoCol($"PencilBatch_{t}", root, new Vector3(0f, ty + 0.045f, 0f), new Vector3(0.54f, 0.06f, 0.24f), warmClay);
            }
        }

        private static void BuildHeroTallRack(
            Transform parent, string name, Vector3 pos, Quaternion rot,
            float w, float h, float d, int tiers,
            Material clay, Material trim, Material warmClay)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = rot;

            MakeBox("RackCollider", root, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, d), clay).GetComponent<Renderer>().enabled = false;
            foreach (float px in new[] { -w * 0.48f, w * 0.48f })
                foreach (float pz in new[] { -d * 0.46f, d * 0.46f })
                    MakeBoxNoCol("RackPost", root, new Vector3(px, h * 0.5f, pz), new Vector3(0.045f, h, 0.045f), trim);

            for (int t = 0; t < tiers; t++)
            {
                float ty = 0.14f + t * ((h - 0.30f) / Mathf.Max(1, tiers - 1));
                MakeBoxNoCol($"Shelf_{t}", root, new Vector3(0f, ty, 0f), new Vector3(w, 0.035f, d), trim);
                // Blockout cargo cartons / supply crates resting on each shelf
                if (t < tiers - 1)
                {
                    MakeBoxNoCol($"CargoBoxL_{t}", root, new Vector3(-w * 0.24f, ty + 0.16f, 0f), new Vector3(w * 0.38f, 0.28f, d * 0.76f), (t % 2 == 0) ? warmClay : clay);
                    MakeBoxNoCol($"CargoBoxR_{t}", root, new Vector3( w * 0.22f, ty + 0.14f, 0f), new Vector3(w * 0.34f, 0.24f, d * 0.72f), (t % 2 == 0) ? clay : warmClay);
                }
            }
        }

        private static void BuildHeroCratePallet(Transform parent, string name, Vector3 pos, Material warmClay, Material clay)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // 0.88m x 1.14m x 1.24m wood pallet + 2 stacked export crates
            MakeBox("PalletBase", root, new Vector3(0f, 0.07f, 0f), new Vector3(0.88f, 0.14f, 1.24f), warmClay);
            MakeBox("CrateLowA",  root, new Vector3(0f, 0.41f, -0.28f), new Vector3(0.76f, 0.54f, 0.56f), clay);
            MakeBox("CrateLowB",  root, new Vector3(0f, 0.37f,  0.30f), new Vector3(0.74f, 0.46f, 0.52f), warmClay);
            MakeBox("CrateTop",   root, new Vector3(0.02f, 0.89f, -0.20f), new Vector3(0.66f, 0.44f, 0.50f), clay);
        }

        private static void BuildHeroDispatchCart(Transform parent, string name, Vector3 pos, Material clay, Material trim, Material warmClay)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // 0.62m W x 0.86m H x 0.96m L rolling steel dispatch cart
            MakeBox("CartCollider", root, new Vector3(0f, 0.43f, 0f), new Vector3(0.62f, 0.86f, 0.96f), clay).GetComponent<Renderer>().enabled = false;
            MakeBoxNoCol("CartBottomDeck", root, new Vector3(0f, 0.18f, 0f), new Vector3(0.58f, 0.04f, 0.90f), clay);
            MakeBoxNoCol("CartTopDeck",    root, new Vector3(0f, 0.78f, 0f), new Vector3(0.58f, 0.04f, 0.90f), clay);
            foreach (float px in new[] { -0.27f, 0.27f })
                foreach (float pz in new[] { -0.43f, 0.43f })
                {
                    MakeBoxNoCol("CartPost",  root, new Vector3(px, 0.48f, pz), new Vector3(0.035f, 0.64f, 0.035f), trim);
                    MakeBoxNoCol("CartWheel", root, new Vector3(px, 0.08f, pz), new Vector3(0.06f,  0.14f, 0.14f),  trim);
                }
            MakeBoxNoCol("PushHandle", root, new Vector3(0f, 0.92f, 0.46f), new Vector3(0.58f, 0.035f, 0.035f), trim);
            MakeBoxNoCol("DispatchBoxPlaceholder", root, new Vector3(0f, 0.90f, -0.08f), new Vector3(0.42f, 0.20f, 0.48f), warmClay);
        }

        private static void BuildHeroIntercomBoard(Transform parent, string name, Vector3 pos, Material clay, Material trim, Material ledMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // Mounted on East wall (X=+4.38) facing -X toward workshop
            MakeBoxNoCol("BackPlate",    root, Vector3.zero, new Vector3(0.04f, 0.88f, 0.62f), trim);
            MakeBoxNoCol("SpeakerBox",   root, new Vector3(-0.06f, 0.22f, 0f), new Vector3(0.10f, 0.30f, 0.36f), clay);
            MakeBoxNoCol("OrderClipBox", root, new Vector3(-0.04f, -0.20f, 0f), new Vector3(0.06f, 0.36f, 0.44f), clay);
            MakeBoxNoCol("IntercomLED",  root, new Vector3(-0.115f, 0.32f, 0.12f), new Vector3(0.015f, 0.025f, 0.025f), ledMat);
        }

        private static void BuildHeroSurveillanceCamera(Transform parent, string name, Vector3 pos, Material trim, Material clay, Material ledMat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;
            root.rotation = Quaternion.Euler(22f, 32f, 0f);

            MakeBoxNoCol("MountStem", root, new Vector3(0f, 0.12f, 0f), new Vector3(0.05f, 0.20f, 0.05f), trim);
            MakeBoxNoCol("CamBody",   root, Vector3.zero, new Vector3(0.14f, 0.12f, 0.28f), clay);
            MakeBoxNoCol("CamLens",   root, new Vector3(0f, 0f, 0.155f), new Vector3(0.08f, 0.08f, 0.05f), trim);
            MakeBoxNoCol("CamRecLED", root, new Vector3(0.045f, 0.035f, 0.145f), new Vector3(0.018f, 0.018f, 0.012f), ledMat);
        }

        private static void BuildHeroDormDeskAndLocker(Transform parent, string name, Vector3 pos, Material clay, Material trim, Material warmClay)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = pos;

            // Worker #07 personal sketch desk (1.15m W x 0.78m H x 0.56m D) + small tall locker on Dorm North wall
            MakeBox("DormDeskCol", root, new Vector3(-0.22f, 0.39f, 0f), new Vector3(1.15f, 0.78f, 0.56f), clay).GetComponent<Renderer>().enabled = false;
            MakeBoxNoCol("DeskTop", root, new Vector3(-0.22f, 0.76f, 0f), new Vector3(1.15f, 0.04f, 0.56f), warmClay);
            foreach (float lx in new[] { -0.75f, 0.31f })
                foreach (float lz in new[] { -0.24f, 0.24f })
                    MakeBoxNoCol("DeskLeg", root, new Vector3(lx, 0.37f, lz), new Vector3(0.05f, 0.74f, 0.05f), trim);
            MakeBoxNoCol("SketchbookPlaceholder", root, new Vector3(-0.25f, 0.79f, -0.02f), new Vector3(0.30f, 0.022f, 0.22f), clay);

            // Narrow personal locker right of desk
            MakeBox("DormPersonalLocker", root, new Vector3(0.72f, 0.90f, 0.04f), new Vector3(0.50f, 1.80f, 0.48f), clay);
            MakeBoxNoCol("DormLockerDoor", root, new Vector3(0.72f, 0.92f, -0.205f), new Vector3(0.44f, 1.68f, 0.015f), trim);
        }
    }
}
