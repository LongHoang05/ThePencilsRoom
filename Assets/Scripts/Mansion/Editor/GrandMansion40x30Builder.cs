using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.ProBuilder;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Builds a monumental 40m x 30m, 2-floor (~4m ceiling, 1m thick exterior shell) Stealth-Horror Mansion
    /// based on the user's structural proportions, featuring:
    /// - Continuous outer & figure-8 inner loop corridors on both floors for kiting & breaking Doctor LOS
    /// - 20+ distinct interconnected rooms & wings
    /// - Twin staircases (Grand Central Staircase + Back Service Staircase) for vertical stealth loops
    /// - Full ProBuilder furniture, 10 interactive MansionHidingSpot closets, 24+ MansionDoors (unlocked, locked, double Exit Gate)
    /// - Full Chapter 7 progression (6 keys, 6 lore notes, Research Lab Power Switch, MansionGameState, Player Flashlight)
    /// - Integrated Doctor AI (WPS1 sword, 5 systems, 8-state FSM, 4 multi-floor Patrol Routes) + baked NavMeshSurface
    /// Completely isolated to Assets/Scenes/MansionMap.unity (does NOT touch SampleScene.unity).
    /// </summary>
    public static class GrandMansion40x30Builder
    {
        public const string ScenePath = "Assets/Scenes/MansionMap.unity";

        // Matches user's monumental shell proportions: 40m (X: -20..+20) x 30m (Z: -15..+15), ~4.0m ceilings, 1.0m outer walls
        private const float HalfW = 20.0f;
        private const float HalfD = 15.0f;
        private const float OuterWallThick = 1.0f;
        private const float InnerWallThick = 0.24f;
        private const float Floor1Y = 0.0f;
        private const float Floor2Y = 4.2f;
        private const float RoofY = 8.4f;
        private const float SlabThick = 0.30f;
        private const float ClearWallHeight = 3.90f;
        private const float DoorW = 1.40f;
        private const float DoorH = 2.45f;
        private const float ArchW = 2.60f;
        private const float ArchH = 3.10f;

        private struct WallCut
        {
            public float Center;
            public float Width;
            public float Height;
            public bool IsArchway;
            public string Label;
            public bool Locked;
            public string KeyId;
            public string KeyName;
            public bool RequiresPower;
            public bool IsEmergencyExit;
            public bool DoubleDoor;
            public float SwingDeg;
        }

        [MenuItem("Tools/The Pencil Room/Build Grand Mansion 40x30 (ProBuilder)")]
        public static void BuildGrandMansion40x30()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EnsureDir("Assets/Art/Mansion");
            EnsureDir("Assets/Prefabs/Mansion");

            // Load / create moody horror mansion URP materials
            Material matFloorStone   = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Floor.mat", new Color(0.22f, 0.23f, 0.26f), 0.20f);
            Material matFloorHall    = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Hall.mat", new Color(0.27f, 0.24f, 0.22f), 0.26f);
            Material matFloorWood    = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Wood.mat", new Color(0.32f, 0.21f, 0.14f), 0.30f);
            Material matSafeGreen    = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_SafeGreen.mat", new Color(0.14f, 0.36f, 0.20f), 0.22f);
            Material matDangerRed    = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_DangerRed.mat", new Color(0.38f, 0.10f, 0.11f), 0.24f);
            Material matWall         = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Wall.mat", new Color(0.46f, 0.44f, 0.41f), 0.12f);
            Material matOuterWall    = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_OuterWall.mat", new Color(0.30f, 0.30f, 0.32f), 0.10f);
            Material matCeiling      = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Ceiling.mat", new Color(0.28f, 0.29f, 0.31f), 0.08f);
            Material matDoorYellow   = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_DoorUnlocked.mat", new Color(0.76f, 0.56f, 0.20f), 0.32f);
            Material matDoorRed      = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_DoorLocked.mat", new Color(0.68f, 0.14f, 0.14f), 0.36f);
            Material matStair        = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Stairs.mat", new Color(0.36f, 0.25f, 0.17f), 0.22f);
            Material matPropDark     = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_PropDark.mat", new Color(0.18f, 0.18f, 0.20f), 0.26f);
            Material matFrameGold    = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_FrameGold.mat", new Color(0.70f, 0.54f, 0.22f), 0.48f);
            Material matCloset       = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_HidingCloset.mat", new Color(0.26f, 0.17f, 0.11f), 0.25f);
            Material matKeyGold      = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_KeyGold.mat", new Color(0.96f, 0.78f, 0.22f), 0.75f);
            Material matPaper        = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_PaperNote.mat", new Color(0.92f, 0.88f, 0.76f), 0.10f);
            Material matCarpet       = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_CarpetRed.mat", new Color(0.45f, 0.11f, 0.12f), 0.12f);

            var root = new GameObject("MansionMap_Root").transform;
            var gameState = root.gameObject.AddComponent<MansionGameState>();

            var f1Root   = MakeGroup("Floor1_Root", root);
            var f1Shell  = MakeGroup("Shell_F1", f1Root);
            var f1Walls  = MakeGroup("Walls_F1", f1Root);
            var f1Doors  = MakeGroup("Doors_F1", f1Root);
            var f1Zones  = MakeGroup("Zones_F1", f1Root);
            var f1Props  = MakeGroup("Props_F1", f1Root);
            var f1Lights = MakeGroup("Lights_F1", f1Root);

            var f2Root   = MakeGroup("Floor2_Root", root);
            var f2Shell  = MakeGroup("Shell_F2", f2Root);
            var f2Walls  = MakeGroup("Walls_F2", f2Root);
            var f2Doors  = MakeGroup("Doors_F2", f2Root);
            var f2Zones  = MakeGroup("Zones_F2", f2Root);
            var f2Props  = MakeGroup("Props_F2", f2Root);
            var f2Lights = MakeGroup("Lights_F2", f2Root);

            var stairsRoot = MakeGroup("Stairs_Root", root);
            var gameplayRoot = MakeGroup("Gameplay_Interactables", root);

            // Moody Horror Lighting Setup
            var sunGo = new GameObject("Mansion_DirectionalFill");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.Euler(50f, -35f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.28f;
            sun.color = new Color(0.70f, 0.76f, 0.88f);
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.20f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.05f, 0.06f, 0.08f);
            RenderSettings.fogDensity = 0.018f;

            // =========================================================================
            // 1. MONUMENTAL 40m x 30m OUTER SHELL (1.0m thick walls, ~4.0m ceilings)
            // =========================================================================
            // Floor 1 Base Slabs (40m x 30m, colored by zone)
            BuildSlab("F1_Floor_BaseFoundation", f1Shell, -20f, 20f, -15f, 15f, Floor1Y - 0.50f, 0.50f, matFloorHall);
            // Zone decorative floor overlays (1cm flush inlay or direct zone slabs — use separate non-overlapping floor tiles at Y = -0.02..0.00? Better: exact non-overlapping top slabs!)
            BuildSlab("F1_Tile_Kitchen",       f1Shell, -19f, -11f,   5f,  14f, Floor1Y - 0.02f, 0.025f, matFloorStone);
            BuildSlab("F1_Tile_Dining",        f1Shell, -19f, -11f,  -4f,   5f, Floor1Y - 0.02f, 0.025f, matFloorWood);
            BuildSlab("F1_Tile_Servants",      f1Shell, -19f, -11f, -14f,  -4f, Floor1Y - 0.02f, 0.025f, matFloorWood);
            BuildSlab("F1_Tile_Washroom_SAFE", f1Shell, -11f,  -4.5f, 7.5f, 14f, Floor1Y - 0.02f, 0.025f, matSafeGreen);
            BuildSlab("F1_Tile_Library",       f1Shell,  11f,  19f,   2f,  14f, Floor1Y - 0.02f, 0.025f, matFloorWood);
            BuildSlab("F1_Tile_ClockRoom",     f1Shell,  11f,  19f,  -6f,   2f, Floor1Y - 0.02f, 0.025f, matFloorWood);
            BuildSlab("F1_Tile_ControlRoom",   f1Shell,  11f,  19f, -14f,  -6f, Floor1Y - 0.02f, 0.025f, matFloorStone);
            // Grand Red Carpet runner in Main Foyer & Corridors
            BuildBoxPB("F1_Carpet_MainFoyer", f1Props, new Vector3(0f, Floor1Y + 0.012f, -9.8f), new Vector3(3.2f, 0.015f, 7.8f), matCarpet, false);
            BuildBoxPB("F1_Carpet_NorthCorr", f1Props, new Vector3(0f, Floor1Y + 0.012f,  5.75f), new Vector3(20.0f, 0.015f, 1.5f), matCarpet, false);

            // Floor 1 Exterior Walls (1.0m thick, 4.2m high covering slab edge seamlessly)
            BuildWallX("F1_Outer_North", f1Shell, f1Doors, -20f, 20f,  14.5f, Floor1Y, OuterWallThick, Floor2Y - Floor1Y, matOuterWall, matDoorYellow, matDoorRed);
            BuildWallX("F1_Outer_South", f1Shell, f1Doors, -20f, 20f, -14.5f, Floor1Y, OuterWallThick, Floor2Y - Floor1Y, matOuterWall, matDoorYellow, matDoorRed,
                new WallCut
                {
                    Center = 0f, Width = 2.8f, Height = 2.9f, Label = "CỬA THOÁT HIỂM CHÍNH",
                    Locked = true, KeyId = "MainGateKey", KeyName = "Chìa khóa Cửa Thoát Hiểm",
                    RequiresPower = true, IsEmergencyExit = true, DoubleDoor = true, SwingDeg = 92f
                });
            BuildWallZ("F1_Outer_West",  f1Shell, f1Doors, -14f, 14f, -19.5f, Floor1Y, OuterWallThick, Floor2Y - Floor1Y, matOuterWall, matDoorYellow, matDoorRed);
            BuildWallZ("F1_Outer_East",  f1Shell, f1Doors, -14f, 14f,  19.5f, Floor1Y, OuterWallThick, Floor2Y - Floor1Y, matOuterWall, matDoorYellow, matDoorRed);

            // Floor 2 Slab (Y = 3.90..4.20) split cleanly around TWO Stairwell Cutouts:
            //   Cutout A (Grand Central Stairs): X [-1.7..+1.7], Z [-5.6..-0.2]
            //   Cutout B (Back Service Stairs):  X [-3.3..-1.1], Z [+8.3..+13.5]
            BuildSlab("F2_Slab_WestFull",        f2Shell, -20.0f, -3.3f, -15.0f,  15.0f, Floor2Y - SlabThick, SlabThick, matFloorHall);
            BuildSlab("F2_Slab_EastFull",        f2Shell,   1.7f, 20.0f, -15.0f,  15.0f, Floor2Y - SlabThick, SlabThick, matFloorHall);
            BuildSlab("F2_Slab_MidSouth",        f2Shell,  -3.3f,  1.7f, -15.0f,  -5.6f, Floor2Y - SlabThick, SlabThick, matFloorHall);
            BuildSlab("F2_Slab_GrandStairWest",  f2Shell,  -3.3f, -1.7f,  -5.6f,  -0.2f, Floor2Y - SlabThick, SlabThick, matFloorHall);
            BuildSlab("F2_Slab_MidCenter",       f2Shell,  -3.3f,  1.7f,  -0.2f,   8.3f, Floor2Y - SlabThick, SlabThick, matFloorHall);
            BuildSlab("F2_Slab_BackStairEast",   f2Shell,  -1.1f,  1.7f,   8.3f,  13.5f, Floor2Y - SlabThick, SlabThick, matFloorHall);
            BuildSlab("F2_Slab_MidNorthRim",     f2Shell,  -3.3f,  1.7f,  13.5f,  15.0f, Floor2Y - SlabThick, SlabThick, matFloorHall);

            // Floor 2 Decorative Zone Overlays
            BuildSlab("F2_Tile_MotherRoom",       f2Shell, -19f, -11f,   4f,  14f, Floor2Y - 0.02f, 0.025f, matFloorWood);
            BuildSlab("F2_Tile_GuestRoom",        f2Shell, -19f, -11f,  -4f,   4f, Floor2Y - 0.02f, 0.025f, matFloorWood);
            BuildSlab("F2_Tile_DoctorBed_DANGER", f2Shell, -19f, -11f, -14f,  -4f, Floor2Y - 0.02f, 0.025f, matDangerRed);
            BuildSlab("F2_Tile_PortraitGallery",  f2Shell,  1.5f, 11f,  7.5f, 14f, Floor2Y - 0.02f, 0.025f, matFloorWood);
            BuildSlab("F2_Tile_SonRoom",          f2Shell,  11f,  19f,   4f,  14f, Floor2Y - 0.02f, 0.025f, matFloorStone);
            BuildSlab("F2_Tile_SpecimenRoom",     f2Shell,  11f,  19f,  -4f,   4f, Floor2Y - 0.02f, 0.025f, matFloorWood);
            BuildSlab("F2_Tile_Lab_DANGER",       f2Shell,  11f,  19f, -14f,  -4f, Floor2Y - 0.02f, 0.025f, matDangerRed);
            BuildBoxPB("F2_Carpet_SouthBalcony", f2Props, new Vector3(0f, Floor2Y + 0.012f, -10.75f), new Vector3(19.5f, 0.015f, 1.6f), matCarpet, false);

            // Floor 2 Exterior Walls (1.0m thick) & Full Roof (Y = 8.10..8.40)
            BuildWallX("F2_Outer_North", f2Shell, f2Doors, -20f, 20f,  14.5f, Floor2Y, OuterWallThick, ClearWallHeight, matOuterWall, matDoorYellow, matDoorRed);
            BuildWallX("F2_Outer_South", f2Shell, f2Doors, -20f, 20f, -14.5f, Floor2Y, OuterWallThick, ClearWallHeight, matOuterWall, matDoorYellow, matDoorRed);
            BuildWallZ("F2_Outer_West",  f2Shell, f2Doors, -14f, 14f, -19.5f, Floor2Y, OuterWallThick, ClearWallHeight, matOuterWall, matDoorYellow, matDoorRed);
            BuildWallZ("F2_Outer_East",  f2Shell, f2Doors, -14f, 14f,  19.5f, Floor2Y, OuterWallThick, ClearWallHeight, matOuterWall, matDoorYellow, matDoorRed);
            BuildSlab("F2_Roof_Full",    f2Shell, -20f, 20f, -15f, 15f, RoofY - SlabThick, SlabThick, matCeiling);

            // =========================================================================
            // 2. TWIN STAIRCASES (Both 38-40 deg slope -> smooth Player & Doctor AI vertical loops!)
            // =========================================================================
            // Staircase A: Grand Central Staircase (X: -1.6..+1.6, Z: -5.5..-0.2, ascending North to Y = 4.2)
            BuildStaircasePB("Stairs_GrandCentral_F1_To_F2", stairsRoot,
                new Vector3(0f, Floor1Y, -2.85f), new Vector3(3.15f, Floor2Y - Floor1Y, 5.30f), 18, matStair, yawDeg: 0f);
            // Grand Stairwell Guardrails on Floor 2 (West, East, South — open North landing at Z = -0.2!)
            BuildBoxPB("F2_GrandRail_West",  stairsRoot, new Vector3(-1.74f, Floor2Y + 0.52f, -2.90f), new Vector3(0.10f, 1.04f, 5.50f), matPropDark, true);
            BuildBoxPB("F2_GrandRail_East",  stairsRoot, new Vector3( 1.74f, Floor2Y + 0.52f, -2.90f), new Vector3(0.10f, 1.04f, 5.50f), matPropDark, true);
            BuildBoxPB("F2_GrandRail_South", stairsRoot, new Vector3( 0.00f, Floor2Y + 0.52f, -5.64f), new Vector3(3.58f, 1.04f, 0.10f), matPropDark, true);

            // Staircase B: Back Service Staircase (X: -3.2..-1.2, Z: +8.4..+13.4, ascending SOUTH from Z=13.4 to Z=8.4 -> exits straight onto F2 North Corridor!)
            BuildStaircasePB("Stairs_BackService_F1_To_F2", stairsRoot,
                new Vector3(-2.20f, Floor1Y, 10.90f), new Vector3(1.95f, Floor2Y - Floor1Y, 5.00f), 18, matStair, yawDeg: 180f);
            // Back Stairwell Guardrails on Floor 2 (West, East, North — open South landing at Z = +8.3!)
            BuildBoxPB("F2_BackRail_West",  stairsRoot, new Vector3(-3.34f, Floor2Y + 0.52f, 10.90f), new Vector3(0.10f, 1.04f, 5.30f), matPropDark, true);
            BuildBoxPB("F2_BackRail_East",  stairsRoot, new Vector3(-1.06f, Floor2Y + 0.52f, 10.90f), new Vector3(0.10f, 1.04f, 5.30f), matPropDark, true);
            BuildBoxPB("F2_BackRail_North", stairsRoot, new Vector3(-2.20f, Floor2Y + 0.52f, 13.54f), new Vector3(2.38f, 1.04f, 0.10f), matPropDark, true);

            // =========================================================================
            // 3. FLOOR 1 INTERIOR WALLS, LOOP CORRIDORS & DOORS
            // =========================================================================
            // West Wing Divider (X = -11.0, Z: -14..+14)
            BuildWallZ("F1_Wall_WestCorridorOuter", f1Walls, f1Doors, -14f, 14f, -11.0f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -10.5f, Width = DoorW, Height = DoorH, Label = "Phòng Người Hầu <-> Sảnh Tây", SwingDeg = 92f },
                new WallCut { Center =  -6.0f, Width = DoorW, Height = DoorH, Label = "Phòng Người Hầu <-> Hành Lang Tây", SwingDeg = -92f },
                new WallCut { Center =   0.5f, Width = DoorW, Height = DoorH, Label = "Phòng Ăn <-> Hành Lang Tây", SwingDeg = 92f },
                new WallCut { Center =   6.0f, Width = DoorW, Height = DoorH, Label = "Nhà Bếp <-> Hành Lang Bắc", SwingDeg = -92f });

            // West Wing Internal Room Dividers (Kitchen / Dining / Servants' Study — connected so player can loop through rooms!)
            BuildWallX("F1_Wall_Kitchen_Dining", f1Walls, f1Doors, -19f, -11f,  5.0f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -15.0f, Width = DoorW, Height = DoorH, Label = "Nhà Bếp <-> Phòng Ăn", SwingDeg = 92f });
            BuildWallX("F1_Wall_Dining_Servants", f1Walls, f1Doors, -19f, -11f, -4.0f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -15.0f, Width = DoorW, Height = DoorH, Label = "Phòng Ăn <-> Phòng Người Hầu", SwingDeg = 92f });

            // East Wing Divider (X = +11.0, Z: -14..+14)
            BuildWallZ("F1_Wall_EastCorridorOuter", f1Walls, f1Doors, -14f, 14f, 11.0f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -10.0f, Width = DoorW, Height = DoorH, Label = "Phòng Điều Khiển <-> Sảnh Đông", SwingDeg = -92f },
                new WallCut { Center =  -1.8f, Width = DoorW, Height = DoorH, Label = "Phòng Đồng Hồ <-> Hành Lang Đông", SwingDeg = 92f },
                new WallCut
                {
                    Center = 5.8f, Width = DoorW, Height = DoorH, Label = "Thư Viện Lớn",
                    Locked = true, KeyId = "LibraryKey", KeyName = "Chìa khóa Thư Viện", SwingDeg = 92f
                },
                new WallCut
                {
                    Center = 10.8f, Width = DoorW, Height = DoorH, Label = "Cửa Phụ Thư Viện",
                    Locked = true, KeyId = "LibraryKey", KeyName = "Chìa khóa Thư Viện", SwingDeg = -92f
                });

            // East Wing Internal Dividers
            BuildWallX("F1_Wall_Library_Clock", f1Walls, f1Doors, 11f, 19f,  2.0f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);
            BuildWallX("F1_Wall_Clock_Control", f1Walls, f1Doors, 11f, 19f, -6.0f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = 15.0f, Width = DoorW, Height = DoorH, Label = "Phòng Đồng Hồ <-> Phòng Điều Khiển", SwingDeg = 92f });

            // North Wing South Wall (Z = +7.5, X: -11..+11) separating North Rooms from North Corridor
            BuildWallX("F1_Wall_NorthRoomsSouth", f1Walls, f1Doors, -11f, 11f, 7.5f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -7.8f, Width = DoorW, Height = DoorH, Label = "Phòng Rửa (Safe Room)", SwingDeg = 92f },
                new WallCut { Center =  0.2f, Width = 2.0f,  Height = ArchH, IsArchway = true }, // Open passage to Back Service Stairwell!
                new WallCut { Center =  4.0f, Width = DoorW, Height = DoorH, Label = "Kho Đồ Vải", SwingDeg = 92f },
                new WallCut { Center =  8.8f, Width = DoorW, Height = DoorH, Label = "Hốc Lưu Trữ", SwingDeg = -92f });

            // North Wing Dividers (Z: +7.5..+14.0)
            BuildWallZ("F1_Wall_Wash_BackStair",   f1Walls, f1Doors, 7.5f, 14f, -4.5f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);
            BuildWallZ("F1_Wall_BackStair_Linen",  f1Walls, f1Doors, 7.5f, 14f,  1.5f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);
            BuildWallZ("F1_Wall_Linen_Archive",    f1Walls, f1Doors, 7.5f, 14f,  6.5f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);

            // Inner Central Atrium Ring (creates the signature Stealth Loop Corridors around the Grand Atrium!)
            // North Atrium Wall (Z = +4.0, X: -7.5..+7.5) with twin wide archways into North Corridor
            BuildWallX("F1_Wall_AtriumNorth", f1Walls, f1Doors, -7.5f, 7.5f, 4.0f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -4.2f, Width = ArchW, Height = ArchH, IsArchway = true },
                new WallCut { Center =  4.2f, Width = ArchW, Height = ArchH, IsArchway = true });
            // West & East Atrium Colonade Walls (X = ±7.5, Z: -7.5..+4.0) with wide archways + solid middle pillars for breaking Doctor LOS!
            BuildWallZ("F1_Wall_AtriumWest", f1Walls, f1Doors, -7.5f, 4.0f, -7.5f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -4.5f, Width = ArchW, Height = ArchH, IsArchway = true },
                new WallCut { Center =  1.2f, Width = ArchW, Height = ArchH, IsArchway = true });
            BuildWallZ("F1_Wall_AtriumEast", f1Walls, f1Doors, -7.5f, 4.0f,  7.5f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -4.5f, Width = ArchW, Height = ArchH, IsArchway = true },
                new WallCut { Center =  1.2f, Width = ArchW, Height = ArchH, IsArchway = true });
            // Reception Parlor Separators (Z = -7.5, X: -11..-7.5 and +7.5..+11) with archways completing the outer loop!
            BuildWallX("F1_Wall_ParlorWestArch", f1Walls, f1Doors, -11f, -7.5f, -7.5f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -9.25f, Width = 2.2f, Height = ArchH, IsArchway = true });
            BuildWallX("F1_Wall_ParlorEastArch", f1Walls, f1Doors,  7.5f, 11f,  -7.5f, Floor1Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center =  9.25f, Width = 2.2f, Height = ArchH, IsArchway = true });

            // =========================================================================
            // 4. FLOOR 2 INTERIOR WALLS, LOOP CORRIDORS & LOCKED DANGER WINGS
            // =========================================================================
            // Floor 2 West Wing Wall (X = -11.0, Z: -14..+14)
            BuildWallZ("F2_Wall_WestWing", f2Walls, f2Doors, -14f, 14f, -11.0f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut
                {
                    Center = -10.5f, Width = DoorW, Height = DoorH, Label = "Phòng Giáo Sư (Cửa Nam)",
                    Locked = true, KeyId = "DoctorKey", KeyName = "Chìa khóa Phòng Giáo Sư", SwingDeg = 92f
                },
                new WallCut
                {
                    Center = -6.0f, Width = DoorW, Height = DoorH, Label = "Phòng Giáo Sư (Cửa Chính)",
                    Locked = true, KeyId = "DoctorKey", KeyName = "Chìa khóa Phòng Giáo Sư", SwingDeg = -92f
                },
                new WallCut { Center = 0.0f, Width = DoorW, Height = DoorH, Label = "Phòng Khách Tầng 2", SwingDeg = 92f },
                new WallCut
                {
                    Center = 6.2f, Width = DoorW, Height = DoorH, Label = "Phòng Cũ Của Mẹ",
                    Locked = true, KeyId = "MotherKey", KeyName = "Chìa khóa Phòng Mẹ", SwingDeg = -92f
                });
            BuildWallX("F2_Wall_Mother_Guest",  f2Walls, f2Doors, -19f, -11f,  4.0f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);
            BuildWallX("F2_Wall_Guest_Doctor",  f2Walls, f2Doors, -19f, -11f, -4.0f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);

            // Floor 2 East Wing Wall (X = +11.0, Z: -14..+14)
            BuildWallZ("F2_Wall_EastWing", f2Walls, f2Doors, -14f, 14f, 11.0f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut
                {
                    Center = -10.5f, Width = DoorW, Height = DoorH, Label = "Phòng Thí Nghiệm (Cửa Nam)",
                    Locked = true, KeyId = "LabKey", KeyName = "Chìa khóa Phòng Thí Nghiệm", SwingDeg = -92f
                },
                new WallCut
                {
                    Center = -6.0f, Width = DoorW, Height = DoorH, Label = "Phòng Thí Nghiệm (Danger)",
                    Locked = true, KeyId = "LabKey", KeyName = "Chìa khóa Phòng Thí Nghiệm", SwingDeg = 92f
                },
                new WallCut { Center = 0.0f, Width = DoorW, Height = DoorH, Label = "Phòng Mẫu Vật", SwingDeg = -92f },
                new WallCut
                {
                    Center = 6.2f, Width = DoorW, Height = DoorH, Label = "Phòng Khóa Của Con Trai",
                    Locked = true, KeyId = "SonRoomKey", KeyName = "Chìa khóa Phòng Con Trai", SwingDeg = 92f
                });
            BuildWallX("F2_Wall_Son_Specimen", f2Walls, f2Doors, 11f, 19f,  4.0f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);
            BuildWallX("F2_Wall_Specimen_Lab", f2Walls, f2Doors, 11f, 19f, -4.0f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);

            // Floor 2 North Wing Wall (Z = +7.5, X: -11..+11)
            BuildWallX("F2_Wall_NorthRooms", f2Walls, f2Doors, -11f, 11f, 7.5f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -7.5f, Width = DoorW, Height = DoorH, Label = "Phòng May Vá", SwingDeg = 92f },
                new WallCut { Center = -2.2f, Width = 2.1f,  Height = ArchH, IsArchway = true }, // Exit from Back Service Stairs!
                new WallCut { Center =  5.5f, Width = ArchW, Height = ArchH, IsArchway = true }); // Wide entrance to Portrait Gallery!
            BuildWallZ("F2_Wall_Sewing_BackStair",  f2Walls, f2Doors, 7.5f, 14f, -3.5f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);
            BuildWallZ("F2_Wall_BackStair_Gallery", f2Walls, f2Doors, 7.5f, 14f,  1.5f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed);

            // Floor 2 Inner Gallery Columns/Partition Walls (X = ±7.0, Z: -7.5..+4.0) creating sightline-breaking stealth loops!
            BuildWallZ("F2_Wall_InnerWest", f2Walls, f2Doors, -7.5f, 4.0f, -7.0f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -4.2f, Width = ArchW, Height = ArchH, IsArchway = true },
                new WallCut { Center =  1.2f, Width = ArchW, Height = ArchH, IsArchway = true });
            BuildWallZ("F2_Wall_InnerEast", f2Walls, f2Doors, -7.5f, 4.0f,  7.0f, Floor2Y, InnerWallThick, ClearWallHeight, matWall, matDoorYellow, matDoorRed,
                new WallCut { Center = -4.2f, Width = ArchW, Height = ArchH, IsArchway = true },
                new WallCut { Center =  1.2f, Width = ArchW, Height = ArchH, IsArchway = true });

            // =========================================================================
            // 5. ROOM ZONES, FLOOR STENCIL LABELS & ATMOSPHERIC POINT LIGHTS
            // =========================================================================
            // Floor 1 Zones
            AddZoneAndLight(f1Zones, f1Lights, "Nhà Bếp & Nắp Hầm", 1, MansionZoneKind.StartHatch, -19f, -11f, 5f, 14f, Floor1Y, new Color(0.95f, 0.88f, 0.72f), 3.2f);
            AddZoneAndLight(f1Zones, f1Lights, "Phòng Ăn Lớn", 1, MansionZoneKind.Room, -19f, -11f, -4f, 5f, Floor1Y, new Color(0.96f, 0.82f, 0.62f), 3.0f);
            AddZoneAndLight(f1Zones, f1Lights, "Phòng Người Hầu", 1, MansionZoneKind.Room, -19f, -11f, -14f, -4f, Floor1Y, new Color(0.86f, 0.80f, 0.68f), 2.6f);
            AddZoneAndLight(f1Zones, f1Lights, "Phòng Rửa (An Toàn)", 1, MansionZoneKind.SafeRoom, -11f, -4.5f, 7.5f, 14f, Floor1Y, new Color(0.45f, 0.96f, 0.62f), 3.0f);
            AddZoneAndLight(f1Zones, f1Lights, "Cầu Thang Phụ", 1, MansionZoneKind.Room, -4.5f, 1.5f, 7.5f, 14f, Floor1Y, new Color(0.84f, 0.82f, 0.74f), 2.5f);
            AddZoneAndLight(f1Zones, f1Lights, "Kho Đồ Vải", 1, MansionZoneKind.Room, 1.5f, 6.5f, 7.5f, 14f, Floor1Y, new Color(0.85f, 0.78f, 0.65f), 2.2f);
            AddZoneAndLight(f1Zones, f1Lights, "Hốc Lưu Trữ", 1, MansionZoneKind.Room, 6.5f, 11f, 7.5f, 14f, Floor1Y, new Color(0.90f, 0.84f, 0.70f), 2.4f);
            AddZoneAndLight(f1Zones, f1Lights, "Hành Lang Bắc T1", 1, MansionZoneKind.Room, -11f, 11f, 4f, 7.5f, Floor1Y, new Color(0.92f, 0.84f, 0.70f), 3.2f);
            AddZoneAndLight(f1Zones, f1Lights, "Đại Sảnh & Cầu Thang Chính", 1, MansionZoneKind.Room, -7.5f, 7.5f, -14f, 4f, Floor1Y, new Color(0.98f, 0.86f, 0.68f), 4.2f);
            AddZoneAndLight(f1Zones, f1Lights, "Thư Viện Lớn", 1, MansionZoneKind.Room, 11f, 19f, 2f, 14f, Floor1Y, new Color(0.96f, 0.82f, 0.58f), 3.4f);
            AddZoneAndLight(f1Zones, f1Lights, "Phòng Đồng Hồ & Cúp", 1, MansionZoneKind.Room, 11f, 19f, -6f, 2f, Floor1Y, new Color(0.92f, 0.84f, 0.66f), 2.8f);
            AddZoneAndLight(f1Zones, f1Lights, "Phòng Điều Khiển", 1, MansionZoneKind.Room, 11f, 19f, -14f, -6f, Floor1Y, new Color(0.68f, 0.88f, 0.96f), 3.0f);

            // Floor 2 Zones
            AddZoneAndLight(f2Zones, f2Lights, "Phòng Cũ Của Mẹ", 2, MansionZoneKind.Room, -19f, -11f, 4f, 14f, Floor2Y, new Color(0.92f, 0.84f, 0.72f), 2.8f);
            AddZoneAndLight(f2Zones, f2Lights, "Phòng Khách Tầng 2", 2, MansionZoneKind.Room, -19f, -11f, -4f, 4f, Floor2Y, new Color(0.90f, 0.84f, 0.74f), 2.8f);
            AddZoneAndLight(f2Zones, f2Lights, "Phòng Ngủ Giáo Sư", 2, MansionZoneKind.DangerZone, -19f, -11f, -14f, -4f, Floor2Y, new Color(0.96f, 0.30f, 0.28f), 3.2f);
            AddZoneAndLight(f2Zones, f2Lights, "Phòng May Vá", 2, MansionZoneKind.Room, -11f, -3.5f, 7.5f, 14f, Floor2Y, new Color(0.88f, 0.84f, 0.74f), 2.6f);
            AddZoneAndLight(f2Zones, f2Lights, "Phòng Tranh Chân Dung", 2, MansionZoneKind.Room, 1.5f, 11f, 7.5f, 14f, Floor2Y, new Color(0.96f, 0.86f, 0.64f), 3.4f);
            AddZoneAndLight(f2Zones, f2Lights, "Hành Lang Lớn Tầng 2", 2, MansionZoneKind.Room, -11f, 11f, -14f, 7.5f, Floor2Y, new Color(0.88f, 0.84f, 0.76f), 4.0f);
            AddZoneAndLight(f2Zones, f2Lights, "Phòng Khóa Của Con Trai", 2, MansionZoneKind.Room, 11f, 19f, 4f, 14f, Floor2Y, new Color(0.68f, 0.82f, 0.98f), 2.8f);
            AddZoneAndLight(f2Zones, f2Lights, "Phòng Mẫu Vật", 2, MansionZoneKind.Room, 11f, 19f, -4f, 4f, Floor2Y, new Color(0.86f, 0.84f, 0.72f), 2.8f);
            AddZoneAndLight(f2Zones, f2Lights, "Phòng Thí Nghiệm", 2, MansionZoneKind.DangerZone, 11f, 19f, -14f, -4f, Floor2Y, new Color(0.96f, 0.28f, 0.26f), 3.4f);

            // Extra corridor sconce lights for dramatic horror pools of light
            AddPointLight(f1Lights, "Light_F1_WestCorr", new Vector3(-9.25f, Floor1Y + 3.4f, -1.5f), new Color(0.95f, 0.82f, 0.62f), 11f, 2.4f);
            AddPointLight(f1Lights, "Light_F1_EastCorr", new Vector3( 9.25f, Floor1Y + 3.4f, -1.5f), new Color(0.95f, 0.82f, 0.62f), 11f, 2.4f);
            AddPointLight(f2Lights, "Light_F2_SouthHall", new Vector3(0f, Floor2Y + 3.4f, -10.8f), new Color(0.92f, 0.82f, 0.68f), 14f, 2.8f);
            AddPointLight(f2Lights, "Light_F2_WestCorr", new Vector3(-9.0f, Floor2Y + 3.4f, 0.0f), new Color(0.92f, 0.82f, 0.68f), 11f, 2.4f);
            AddPointLight(f2Lights, "Light_F2_EastCorr", new Vector3( 9.0f, Floor2Y + 3.4f, 0.0f), new Color(0.92f, 0.82f, 0.68f), 11f, 2.4f);

            // =========================================================================
            // 6. RICH PROBUILDER INTERIOR FURNITURE & STEALTH COVER PROPS
            // =========================================================================
            BuildFloor1Furniture(f1Props, matFloorWood, matPropDark, matSafeGreen, matFrameGold, matOuterWall);
            BuildFloor2Furniture(f2Props, matFloorWood, matPropDark, matFrameGold, matCarpet, matOuterWall);

            // =========================================================================
            // 7. INTERACTIVE CHAPTER 7 GAMEPLAY: 10 HIDING CLOSETS, 6 KEYS, 6 DOCS, POWER SWITCH
            // =========================================================================
            // 10 Interactive Hiding Closets (placed flush against walls, facing inward cleanly into rooms/corridors)
            BuildHidingCloset(gameplayRoot, "Hide_F1_Kitchen",     "Tủ Bếp",                  new Vector3(-18.4f, Floor1Y,  8.5f),  90f, matCloset, matPropDark);
            BuildHidingCloset(gameplayRoot, "Hide_F1_Dining",      "Tủ Phòng Ăn",             new Vector3(-18.4f, Floor1Y, -1.5f),  90f, matCloset, matPropDark);
            BuildHidingCloset(gameplayRoot, "Hide_F1_Washroom",    "Tủ Phòng Rửa An Toàn",    new Vector3( -5.2f, Floor1Y, 13.3f), 180f, matCloset, matPropDark);
            BuildHidingCloset(gameplayRoot, "Hide_F1_MainFoyer",   "Tủ Gỗ Đại Sảnh",          new Vector3( -6.8f, Floor1Y,-13.3f),   0f, matCloset, matPropDark);
            BuildHidingCloset(gameplayRoot, "Hide_F1_Library",     "Tủ Góc Thư Viện",         new Vector3( 18.4f, Floor1Y, 12.2f), -90f, matCloset, matPropDark);
            BuildHidingCloset(gameplayRoot, "Hide_F1_ClockRoom",   "Tủ Phòng Đồng Hồ",        new Vector3( 18.4f, Floor1Y, -3.5f), -90f, matCloset, matPropDark);

            BuildHidingCloset(gameplayRoot, "Hide_F2_SouthHall",   "Tủ Hành Lang Nam T2",     new Vector3(  0.0f, Floor2Y,-13.3f),   0f, matCloset, matPropDark);
            BuildHidingCloset(gameplayRoot, "Hide_F2_GuestRoom",   "Tủ Phòng Khách T2",       new Vector3(-18.4f, Floor2Y,  1.8f),  90f, matCloset, matPropDark);
            BuildHidingCloset(gameplayRoot, "Hide_F2_Gallery",     "Tủ Phòng Tranh",          new Vector3( 10.3f, Floor2Y, 12.6f), -90f, matCloset, matPropDark);
            BuildHidingCloset(gameplayRoot, "Hide_F2_Specimen",    "Tủ Phòng Mẫu Vật",        new Vector3( 18.4f, Floor2Y,  2.0f), -90f, matCloset, matPropDark);

            // 6 Collectible Keys (logical stealth exploration progression across 40x30m!)
            BuildKeyPickup(gameplayRoot, "Key_Library",  "LibraryKey",  "Chìa khóa Thư Viện",          new Vector3( 15.2f, Floor1Y + 0.98f, -10.5f), matKeyGold, "Nhặt được Chìa khóa Thư Viện trên bàn điều khiển!");
            BuildKeyPickup(gameplayRoot, "Key_Mother",   "MotherKey",   "Chìa khóa Phòng Mẹ",          new Vector3(-15.0f, Floor1Y + 0.96f,   0.5f), matKeyGold, "Nhặt được Chìa khóa Phòng Cũ Của Mẹ trên bàn ăn!");
            BuildKeyPickup(gameplayRoot, "Key_Lab",      "LabKey",      "Chìa khóa Phòng Thí Nghiệm",  new Vector3( 15.2f, Floor1Y + 1.00f,   8.0f), matKeyGold, "Nhặt được Chìa khóa Phòng Thí Nghiệm trong Thư Viện!");
            BuildKeyPickup(gameplayRoot, "Key_Doctor",   "DoctorKey",   "Chìa khóa Phòng Giáo Sư",     new Vector3( 15.0f, Floor2Y + 0.98f,   0.0f), matKeyGold, "Nhặt được Chìa khóa Phòng Giáo Sư trong Phòng Mẫu Vật!");
            BuildKeyPickup(gameplayRoot, "Key_SonRoom",  "SonRoomKey",  "Chìa khóa Phòng Con Trai",    new Vector3(-15.2f, Floor2Y + 0.98f,   9.0f), matKeyGold, "Nhặt được Chìa khóa Phòng Con Trai trong Phòng Mẹ!");
            BuildKeyPickup(gameplayRoot, "Key_MainGate", "MainGateKey", "Chìa khóa Cửa Thoát Hiểm",    new Vector3(-15.2f, Floor2Y + 0.98f,  -9.2f), matKeyGold, "NHẶT ĐƯỢC CHÌA KHÓA CỬA THOÁT HIỂM! Mau xuống Tầng 1!");

            // 6 Atmospheric Lore Documents
            BuildLoreDocument(gameplayRoot, "Doc_01_HatchWarning", "Ghi chú của #06 (Nhà Bếp)",
                "Nếu ngươi chui lên từ nắp hầm này, nghe kỹ:\nDinh thự này rộng 40 mét, hành lang vòng quanh Đại Sảnh.\nĐừng chạy thành đường thẳng — hãy rẽ qua các phòng phụ, cúi thấp [C] và chui vào tủ [E] khi nghe bước chân Giáo sư!",
                new Vector3(-14.0f, Floor1Y + 0.96f, 11.2f), matPaper);
            BuildLoreDocument(gameplayRoot, "Doc_02_ControlLog", "Nhật ký An Ninh Tầng 1",
                "Cửa Thoát Hiểm ở Đại Sảnh Nam bị khóa kép:\n1. Phải gạt Cầu dao điện trong Phòng Thí Nghiệm (Tầng 2 Đông Nam).\n2. Phải có Chìa khóa Thoát Hiểm cất trong Phòng Ngủ Giáo Sư (Tầng 2 Tây Nam).",
                new Vector3(16.8f, Floor1Y + 0.98f, -10.5f), matPaper);
            BuildLoreDocument(gameplayRoot, "Doc_03_LibraryMemo", "Hồ sơ Thư Viện",
                "Giáo sư luôn mang theo thanh kiếm vàng khi đi tuần.\nHắn rất nhạy tiếng chạy, tiếng đóng cửa mạnh và tiếng đồ rơi.\nCầu thang phụ ở phía Bắc giúp cắt đuôi hắn giữa 2 tầng.",
                new Vector3(13.8f, Floor1Y + 1.00f, 8.0f), matPaper);
            BuildLoreDocument(gameplayRoot, "Doc_04_GalleryNote", "Tấm thẻ Phòng Tranh",
                "Những bức chân dung trên Tầng 2 đều là các đối tượng trước đây...\n#04, #05, #06... Đừng để tên ngươi trở thành bức tiếp theo.",
                new Vector3(6.0f, Floor2Y + 0.72f, 11.0f), matPaper);
            BuildLoreDocument(gameplayRoot, "Doc_05_MotherDiary", "Nhật ký Phòng Mẹ",
                "Ông ấy nhốt thằng bé ở căn phòng góc Đông Bắc Tầng 2.\nChìa khóa phòng nó ta giấu ngay trong này.",
                new Vector3(-16.5f, Floor2Y + 0.98f, 9.0f), matPaper);
            BuildLoreDocument(gameplayRoot, "Doc_06_LabReport", "Báo cáo Thí Nghiệm #07",
                "Hệ thống nguồn cửa thoát hiểm nối thẳng vào cầu dao tường phía Đông Phòng Thí Nghiệm.\nCảnh báo: Gạt cầu dao sẽ phát tiếng nổ điện rất lớn thu hút Giáo sư!",
                new Vector3(15.2f, Floor2Y + 0.98f, -8.8f), matPaper);

            // Wall-mounted Power Breaker Switch in Floor 2 Research Lab (East wall)
            BuildPowerSwitch(gameplayRoot, new Vector3(18.75f, Floor2Y + 1.45f, -9.2f), Quaternion.Euler(0f, -90f, 0f), matPropDark, matDoorRed);

            // =========================================================================
            // 8. FIRST-PERSON PLAYER (Spawns in Kitchen near Workshop Hatch, with Flashlight!)
            // =========================================================================
            BuildPlayer(root, new Vector3(-16.5f, Floor1Y + 0.95f, 11.2f), yawDeg: 145f);

            // =========================================================================
            // 9. ATTACH DOCTOR AI (WPS1 SWORD + 5 SYSTEMS + 8-STATE FSM) & BAKE 40x30 NAVMESH!
            // =========================================================================
            MansionDoctorSetup.SetupDoctorInActiveScene(
                desiredSpawnPos: new Vector3(0.0f, Floor1Y, -8.5f),
                customRouteFactory: BuildGrand40x30PatrolRoutes,
                saveScene: false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // Automatically apply the 1950s Horror Mansion textures, lighting, chandelier, windows, props & URP post-processing!
            Mansion1950sStyleBuilder.Apply1950sStyleToMansionMap();

            Debug.Log($"[GrandMansion40x30Builder] Built monumental 40m x 30m 2-floor 1950s Horror Mansion at {ScenePath}!");
        }

        private static List<MansionPatrolRoute> BuildGrand40x30PatrolRoutes(Transform routesParent)
        {
            var routes = new List<MansionPatrolRoute>();

            // Route 1: Floor 1 Grand Perimeter Stealth Loop (Main Foyer -> East Corridor -> North Corridor -> West Corridor -> Parlors)
            routes.Add(CreateRoute(routesParent, "Route1_F1_GrandLoop", pingPong: false, new Color(0.20f, 0.88f, 1f, 0.95f), new[]
            {
                ("F1 Main Foyer",        new Vector3(  0.0f, Floor1Y, -9.0f)),
                ("F1 East Parlor",       new Vector3(  9.2f, Floor1Y, -9.5f)),
                ("F1 East Corridor Mid", new Vector3(  9.2f, Floor1Y, -1.5f)),
                ("F1 North-East Corner", new Vector3(  9.2f, Floor1Y,  5.7f)),
                ("F1 North Corridor",    new Vector3(  0.0f, Floor1Y,  5.7f)),
                ("F1 North-West Corner", new Vector3( -9.2f, Floor1Y,  5.7f)),
                ("F1 West Corridor Mid", new Vector3( -9.2f, Floor1Y, -1.5f)),
                ("F1 West Parlor",       new Vector3( -9.2f, Floor1Y, -9.5f)),
            }));

            // Route 2: Vertical Twin-Staircase 2-Floor Loop (Up Grand Central Stairs -> F2 Gallery & Wings -> Down Back Service Stairs -> F1 North Corridor!)
            routes.Add(CreateRoute(routesParent, "Route2_Vertical_TwinStairs", pingPong: false, new Color(1f, 0.72f, 0.18f, 0.95f), new[]
            {
                ("F1 Grand Stair Foot",  new Vector3(  0.0f, Floor1Y, -7.2f)),
                ("F2 Grand Landing",     new Vector3(  0.0f, Floor2Y,  1.2f)),
                ("F2 East Corridor",     new Vector3(  9.0f, Floor2Y,  0.5f)),
                ("F2 South Balcony",     new Vector3(  0.0f, Floor2Y, -10.5f)),
                ("F2 West Corridor",     new Vector3( -9.0f, Floor2Y,  0.5f)),
                ("F2 Portrait Gallery",  new Vector3(  5.5f, Floor2Y,  9.8f)),
                ("F2 Back Stair Top",    new Vector3( -2.2f, Floor2Y,  7.6f)),
                ("F1 Back Stair Base",   new Vector3(  0.2f, Floor1Y,  8.6f)),
                ("F1 North Corridor",    new Vector3(  4.2f, Floor1Y,  5.7f)),
                ("F1 Atrium East",       new Vector3(  4.2f, Floor1Y, -2.5f)),
            }));

            // Route 3: Floor 1 Side Rooms Sweep (Dining Hall -> Servants Study -> Control Room -> Clock Room)
            routes.Add(CreateRoute(routesParent, "Route3_F1_RoomsSweep", pingPong: true, new Color(0.45f, 0.96f, 0.45f, 0.95f), new[]
            {
                ("F1 Dining Hall",       new Vector3(-13.2f, Floor1Y,  0.5f)),
                ("F1 Servants Study",    new Vector3(-14.5f, Floor1Y, -8.5f)),
                ("F1 Main Foyer West",   new Vector3( -4.5f, Floor1Y, -9.5f)),
                ("F1 Control Room",      new Vector3( 14.0f, Floor1Y, -9.8f)),
                ("F1 Clock Room",        new Vector3( 14.0f, Floor1Y, -1.8f)),
            }));

            // Route 4: Floor 2 Wing Inspection (Guest Room -> Specimen Room -> Gallery -> Sewing Room)
            routes.Add(CreateRoute(routesParent, "Route4_F2_UpperSweep", pingPong: true, new Color(0.95f, 0.40f, 0.85f, 0.95f), new[]
            {
                ("F2 Guest Bedroom",     new Vector3(-14.2f, Floor2Y,  0.0f)),
                ("F2 North-West Corr",   new Vector3( -8.5f, Floor2Y,  5.6f)),
                ("F2 Sewing Room",       new Vector3( -7.5f, Floor2Y, 10.2f)),
                ("F2 Portrait Gallery",  new Vector3(  6.2f, Floor2Y, 10.5f)),
                ("F2 Specimen Room",     new Vector3( 14.0f, Floor2Y,  0.0f)),
            }));

            return routes;
        }

        private static MansionPatrolRoute CreateRoute(Transform parent, string name, bool pingPong, Color color, (string label, Vector3 pos)[] pts)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var route = go.AddComponent<MansionPatrolRoute>();
            route.RouteName = name;
            route.PingPong = pingPong;
            route.GizmoColor = color;

            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 pos = pts[i].pos;
                if (NavMesh.SamplePosition(pos, out NavMeshHit hit, 2.0f, NavMesh.AllAreas))
                    pos = hit.position;

                var pGo = new GameObject($"WP_{i + 1:00}_{pts[i].label}");
                pGo.transform.SetParent(go.transform, false);
                pGo.transform.position = pos;
                var wp = pGo.AddComponent<MansionPatrolPoint>();
                wp.PointLabel = pts[i].label;
                wp.WaitTimeMin = 2.0f;
                wp.WaitTimeMax = 3.0f;
                wp.LookAround = true;
                wp.LookAroundAngle = 68f;
                route.Waypoints.Add(wp);
            }
            return route;
        }

        // =========================================================================
        // FURNITURE BUILDERS (Stealth cover, visual landmarks, generous walkways!)
        // =========================================================================
        private static void BuildFloor1Furniture(Transform parent, Material matWood, Material matDark, Material matSafe, Material matGold, Material matStone)
        {
            // Kitchen & Workshop Hatch (Start)
            BuildBoxPB("Prop_Start_WorkshopHatch", parent, new Vector3(-16.5f, Floor1Y + 0.08f, 12.8f), new Vector3(1.6f, 0.16f, 1.6f), matSafe, true);
            BuildBoxPB("Prop_Kitchen_CounterN",    parent, new Vector3(-14.2f, Floor1Y + 0.46f, 13.3f), new Vector3(4.2f, 0.92f, 0.9f), matWood, true);
            BuildBoxPB("Prop_Kitchen_Island",      parent, new Vector3(-14.4f, Floor1Y + 0.46f, 10.6f), new Vector3(2.4f, 0.92f, 1.2f), matWood, true);

            // Dining Hall (Long banquet table to crouch/loop around!)
            BuildBoxPB("Prop_Dining_BanquetTable", parent, new Vector3(-15.0f, Floor1Y + 0.44f,  0.5f), new Vector3(2.2f, 0.88f, 5.2f), matWood, true);
            for (int i = -2; i <= 2; i++)
            {
                BuildBoxPB($"Prop_Dining_ChairW_{i}", parent, new Vector3(-16.4f, Floor1Y + 0.30f, 0.5f + i * 0.95f), new Vector3(0.45f, 0.60f, 0.45f), matDark, true);
                BuildBoxPB($"Prop_Dining_ChairE_{i}", parent, new Vector3(-13.6f, Floor1Y + 0.30f, 0.5f + i * 0.95f), new Vector3(0.45f, 0.60f, 0.45f), matDark, true);
            }

            // Servants' Study
            BuildBoxPB("Prop_Servants_Desk",       parent, new Vector3(-17.2f, Floor1Y + 0.45f, -9.2f), new Vector3(1.5f, 0.90f, 2.8f), matWood, true);
            BuildBoxPB("Prop_Servants_ShelfS",     parent, new Vector3(-15.0f, Floor1Y + 1.20f,-13.4f), new Vector3(4.2f, 2.40f, 0.7f), matWood, true);

            // Washroom (Safe Room)
            BuildBoxPB("Prop_Wash_SinkCounter",    parent, new Vector3(-10.2f, Floor1Y + 0.45f, 11.2f), new Vector3(0.9f, 0.90f, 3.4f), matStone, true);

            // Grand Foyer Architectural Pillars (great LOS-breakers!)
            BuildBoxPB("Prop_Foyer_PillarNW",      parent, new Vector3(-4.2f, Floor1Y + 1.95f, -6.5f), new Vector3(0.65f, 3.9f, 0.65f), matStone, true);
            BuildBoxPB("Prop_Foyer_PillarNE",      parent, new Vector3( 4.2f, Floor1Y + 1.95f, -6.5f), new Vector3(0.65f, 3.9f, 0.65f), matStone, true);
            BuildBoxPB("Prop_Foyer_PillarSW",      parent, new Vector3(-4.2f, Floor1Y + 1.95f,-11.2f), new Vector3(0.65f, 3.9f, 0.65f), matStone, true);
            BuildBoxPB("Prop_Foyer_PillarSE",      parent, new Vector3( 4.2f, Floor1Y + 1.95f,-11.2f), new Vector3(0.65f, 3.9f, 0.65f), matStone, true);

            // Grand Library (Parallel tall bookshelves creating stealth aisles!)
            BuildBoxPB("Prop_Lib_WallShelfN",      parent, new Vector3(15.0f, Floor1Y + 1.35f, 13.4f), new Vector3(6.6f, 2.70f, 0.65f), matWood, true);
            BuildBoxPB("Prop_Lib_WallShelfE",      parent, new Vector3(18.5f, Floor1Y + 1.35f,  7.0f), new Vector3(0.65f, 2.70f, 8.2f), matWood, true);
            BuildBoxPB("Prop_Lib_AisleShelf1",     parent, new Vector3(14.8f, Floor1Y + 1.25f, 10.6f), new Vector3(4.2f, 2.50f, 0.55f), matWood, true);
            BuildBoxPB("Prop_Lib_AisleShelf2",     parent, new Vector3(14.8f, Floor1Y + 1.25f,  5.2f), new Vector3(4.2f, 2.50f, 0.55f), matWood, true);
            BuildBoxPB("Prop_Lib_ReadingTable",    parent, new Vector3(14.8f, Floor1Y + 0.45f,  8.0f), new Vector3(2.8f, 0.90f, 1.3f), matWood, true);

            // Clock & Trophy Room
            BuildBoxPB("Prop_Clock_Grandfather",   parent, new Vector3(18.4f, Floor1Y + 1.30f, -0.4f), new Vector3(0.7f, 2.60f, 0.9f), matDark, true);
            BuildBoxPB("Prop_Clock_Pedestal",      parent, new Vector3(15.0f, Floor1Y + 0.55f, -1.8f), new Vector3(1.4f, 1.10f, 1.4f), matWood, true);
            BuildBoxPB("Prop_Clock_TrophyGold",    parent, new Vector3(15.0f, Floor1Y + 1.28f, -1.8f), new Vector3(0.42f, 0.36f, 0.42f), matGold, false);

            // Control & Task Room
            BuildBoxPB("Prop_Control_MainDesk",    parent, new Vector3(15.8f, Floor1Y + 0.46f,-10.5f), new Vector3(3.6f, 0.92f, 1.3f), matDark, true);
            BuildBoxPB("Prop_Control_MonitorBank", parent, new Vector3(18.3f, Floor1Y + 1.15f,-10.5f), new Vector3(0.5f, 1.80f, 4.4f), matDark, true);
        }

        private static void BuildFloor2Furniture(Transform parent, Material matWood, Material matDark, Material matGold, Material matCarpet, Material matStone)
        {
            // Mother's Old Room
            BuildBoxPB("Prop_Mother_Bed",          parent, new Vector3(-16.8f, Floor2Y + 0.40f, 11.8f), new Vector3(2.4f, 0.80f, 2.2f), matWood, true);
            BuildBoxPB("Prop_Mother_Vanity",       parent, new Vector3(-15.8f, Floor2Y + 0.46f,  9.0f), new Vector3(2.4f, 0.92f, 1.0f), matWood, true);

            // Guest Bedroom
            BuildBoxPB("Prop_Guest_Bed",           parent, new Vector3(-16.8f, Floor2Y + 0.38f, -1.2f), new Vector3(2.4f, 0.76f, 1.8f), matWood, true);
            BuildBoxPB("Prop_Guest_Table",         parent, new Vector3(-14.5f, Floor2Y + 0.44f,  2.4f), new Vector3(1.6f, 0.88f, 1.1f), matWood, true);

            // Doctor's Bedroom (Danger Zone — holds MainGateKey!)
            BuildBoxPB("Prop_Doc_FourPosterBed",   parent, new Vector3(-17.0f, Floor2Y + 0.45f,-11.5f), new Vector3(2.8f, 0.90f, 2.4f), matDark, true);
            BuildBoxPB("Prop_Doc_StudyDesk",       parent, new Vector3(-15.2f, Floor2Y + 0.46f, -9.2f), new Vector3(2.4f, 0.92f, 1.2f), matWood, true);
            BuildBoxPB("Prop_Doc_Bookcase",        parent, new Vector3(-15.0f, Floor2Y + 1.35f, -4.6f), new Vector3(4.5f, 2.70f, 0.65f), matDark, true);

            // Portrait Gallery (Gold-framed portraits + velvet bench)
            for (int i = 0; i < 4; i++)
                BuildBoxPB($"Prop_Gallery_FrameN_{i}", parent, new Vector3(2.8f + i * 2.1f, Floor2Y + 2.0f, 13.85f), new Vector3(1.35f, 1.25f, 0.10f), matGold, false);
            BuildBoxPB("Prop_Gallery_Bench",       parent, new Vector3( 6.0f, Floor2Y + 0.32f, 11.0f), new Vector3(3.2f, 0.64f, 1.0f), matCarpet, true);

            // Upper Sewing Room
            BuildBoxPB("Prop_Sewing_Table",        parent, new Vector3(-7.5f, Floor2Y + 0.44f, 11.8f), new Vector3(2.6f, 0.88f, 1.2f), matWood, true);

            // Son's Locked Room
            BuildBoxPB("Prop_Son_IronBed",         parent, new Vector3(17.2f, Floor2Y + 0.38f, 11.8f), new Vector3(2.2f, 0.76f, 1.3f), matDark, true);
            BuildBoxPB("Prop_Son_Desk",            parent, new Vector3(15.2f, Floor2Y + 0.44f,  6.2f), new Vector3(1.8f, 0.88f, 1.0f), matWood, true);

            // Specimen & Storage Room
            BuildBoxPB("Prop_Spec_CenterTable",    parent, new Vector3(15.0f, Floor2Y + 0.46f,  0.0f), new Vector3(2.6f, 0.92f, 1.4f), matWood, true);
            BuildBoxPB("Prop_Spec_ShelfS",         parent, new Vector3(15.0f, Floor2Y + 1.20f, -3.4f), new Vector3(4.4f, 2.40f, 0.65f), matDark, true);

            // Research Lab (Danger Zone — holds Power Switch!)
            BuildBoxPB("Prop_Lab_Bench1",          parent, new Vector3(15.2f, Floor2Y + 0.46f, -8.8f), new Vector3(3.4f, 0.92f, 1.3f), matStone, true);
            BuildBoxPB("Prop_Lab_Bench2",          parent, new Vector3(15.2f, Floor2Y + 0.46f,-12.2f), new Vector3(3.4f, 0.92f, 1.1f), matStone, true);
        }

        // =========================================================================
        // INTERACTABLE BUILDERS
        // =========================================================================
        private static void BuildHidingCloset(Transform parent, string name, string label, Vector3 floorPos, float yawDeg, Material matWood, Material matTrim)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = floorPos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Wardrobe shell (open slight slit in front, collider on box so player can aim [E] at it)
            BuildBoxPB("ClosetBody", go.transform, floorPos + Vector3.up * 1.15f, new Vector3(1.10f, 2.30f, 0.85f), matWood, true);
            // Match rotation properly by keeping local transforms
            var body = go.transform.Find("ClosetBody");
            body.localPosition = new Vector3(0f, 1.15f, 0f);
            body.localRotation = Quaternion.identity;

            var trimL = BuildBoxPB("DoorTrimL", go.transform, Vector3.zero, new Vector3(0.46f, 2.08f, 0.06f), matTrim, false);
            trimL.transform.localPosition = new Vector3(-0.26f, 1.15f, 0.43f);
            trimL.transform.localRotation = Quaternion.identity;

            var trimR = BuildBoxPB("DoorTrimR", go.transform, Vector3.zero, new Vector3(0.46f, 2.08f, 0.06f), matTrim, false);
            trimR.transform.localPosition = new Vector3( 0.26f, 1.15f, 0.43f);
            trimR.transform.localRotation = Quaternion.identity;

            var hidePt = new GameObject("HidePoint").transform;
            hidePt.SetParent(go.transform, false);
            hidePt.localPosition = new Vector3(0f, 0.95f, 0.05f);
            hidePt.localRotation = Quaternion.identity;

            var exitPt = new GameObject("ExitPoint").transform;
            exitPt.SetParent(go.transform, false);
            exitPt.localPosition = new Vector3(0f, 0.0f, 1.15f);
            exitPt.localRotation = Quaternion.identity;

            var spot = go.AddComponent<MansionHidingSpot>();
            spot.SpotLabel = label;
            spot.HidePoint = hidePt;
            spot.ExitPoint = exitPt;
            spot.InspectStandPoint = exitPt;
            spot.CheckDuration = 2.4f;
            spot.RevealRadius = 1.65f;
        }

        private static void BuildKeyPickup(Transform parent, string name, string id, string displayName, Vector3 pos, Material matGold, string toast)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            // Key bow + shaft visual
            var bow = BuildBoxPB("KeyBow", go.transform, Vector3.zero, new Vector3(0.14f, 0.04f, 0.14f), matGold, false);
            bow.transform.localPosition = new Vector3(0f, 0f, -0.10f);
            var shaft = BuildBoxPB("KeyShaft", go.transform, Vector3.zero, new Vector3(0.05f, 0.03f, 0.26f), matGold, false);
            shaft.transform.localPosition = new Vector3(0f, 0f, 0.08f);

            var col = go.AddComponent<SphereCollider>();
            col.radius = 0.26f;
            col.isTrigger = true;

            var item = go.AddComponent<MansionPickupItem>();
            item.ItemId = id;
            item.DisplayName = displayName;
            item.PickupToast = toast;
        }

        private static void BuildLoreDocument(Transform parent, string name, string title, string body, Vector3 pos, Material matPaper)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            var sheet = BuildBoxPB("PaperSheet", go.transform, Vector3.zero, new Vector3(0.32f, 0.015f, 0.42f), matPaper, false);
            sheet.transform.localPosition = Vector3.zero;
            sheet.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.45f, 0.22f, 0.50f);
            col.isTrigger = true;

            var doc = go.AddComponent<MansionDocument>();
            doc.DocumentTitle = title;
            doc.BodyText = body;
        }

        private static void BuildPowerSwitch(Transform parent, Vector3 pos, Quaternion rot, Material matDark, Material matRed)
        {
            var go = new GameObject("PowerSwitch_ResearchLab");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var box = BuildBoxPB("BreakerBox", go.transform, Vector3.zero, new Vector3(0.55f, 0.72f, 0.20f), matDark, true);
            box.transform.localPosition = Vector3.zero;
            box.transform.localRotation = Quaternion.identity;

            var leverPivot = new GameObject("LeverPivot").transform;
            leverPivot.SetParent(go.transform, false);
            leverPivot.localPosition = new Vector3(0f, -0.05f, 0.11f);
            leverPivot.localRotation = Quaternion.Euler(42f, 0f, 0f);

            var handle = BuildBoxPB("LeverHandle", leverPivot, Vector3.zero, new Vector3(0.08f, 0.30f, 0.06f), matRed, false);
            handle.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            handle.transform.localRotation = Quaternion.identity;

            var lamp = BuildBoxPB("IndicatorLamp", go.transform, Vector3.zero, new Vector3(0.14f, 0.14f, 0.08f), matRed, false);
            lamp.transform.localPosition = new Vector3(0f, 0.22f, 0.11f);
            lamp.transform.localRotation = Quaternion.identity;

            var ltGo = new GameObject("IndicatorLight");
            ltGo.transform.SetParent(go.transform, false);
            ltGo.transform.localPosition = new Vector3(0f, 0.22f, 0.25f);
            var lt = ltGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1f, 0.18f, 0.15f);
            lt.range = 4.0f;
            lt.intensity = 2.0f;

            var sw = go.AddComponent<MansionPowerSwitch>();
            sw.LeverPivot = leverPivot;
            sw.IndicatorLight = lt;
            sw.IndicatorRenderer = lamp.GetComponent<Renderer>();
        }

        private static void BuildPlayer(Transform root, Vector3 spawnPos, float yawDeg)
        {
            var pGo = new GameObject("MansionTestPlayer");
            pGo.transform.SetParent(root, false);
            pGo.transform.position = spawnPos;
            pGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var cc = pGo.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.32f;
            cc.stepOffset = 0.44f;
            cc.slopeLimit = 50f;
            cc.center = Vector3.zero;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            cam.nearClipPlane = 0.05f;
            cam.backgroundColor = new Color(0.03f, 0.04f, 0.05f);
            camGo.AddComponent<AudioListener>();

            // Horror Flashlight attached to camera ([F] to toggle)
            var flashGo = new GameObject("PlayerFlashlight");
            flashGo.transform.SetParent(camGo.transform, false);
            flashGo.transform.localPosition = new Vector3(0.18f, -0.14f, 0.15f);
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.spotAngle = 56f;
            flash.innerSpotAngle = 28f;
            flash.range = 24f;
            flash.intensity = 5.5f;
            flash.color = new Color(1.0f, 0.95f, 0.84f);
            flash.shadows = LightShadows.Soft;
            flash.enabled = false;

            var tp = pGo.AddComponent<MansionTestPlayer>();
            tp.CameraTransform = camGo.transform;
            tp.Flashlight = flash;
        }

        // =========================================================================
        // PROBUILDER GEOMETRY & WALL/DOOR HELPERS
        // =========================================================================
        private static Transform MakeGroup(string name, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static ProBuilderMesh BuildBoxPB(string name, Transform parent, Vector3 worldCenter, Vector3 size, Material mat, bool addCollider)
        {
            var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            pb.name = name;
            pb.transform.SetParent(parent, false);
            pb.transform.position = worldCenter;
            pb.ToMesh();
            pb.Refresh();
            var mr = pb.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            if (addCollider) pb.gameObject.AddComponent<BoxCollider>();
            return pb;
        }

        private static void BuildSlab(string name, Transform parent, float minX, float maxX, float minZ, float maxZ, float bottomY, float thick, Material mat)
        {
            Vector3 center = new Vector3((minX + maxX) * 0.5f, bottomY + thick * 0.5f, (minZ + maxZ) * 0.5f);
            Vector3 size = new Vector3(maxX - minX, thick, maxZ - minZ);
            BuildBoxPB(name, parent, center, size, mat, addCollider: true);
        }

        private static void BuildStaircasePB(string name, Transform parent, Vector3 bottomCenter, Vector3 size, int steps, Material mat, float yawDeg)
        {
            var pb = ShapeGenerator.GenerateStair(PivotLocation.Center, size, steps, true);
            pb.name = name;
            pb.transform.SetParent(parent, false);
            pb.transform.position = bottomCenter + new Vector3(0f, size.y * 0.5f, 0f);
            pb.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);
            pb.ToMesh();
            pb.Refresh();
            var mr = pb.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            var mc = pb.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = pb.GetComponent<MeshFilter>().sharedMesh;
        }

        private static void BuildWallX(
            string prefix, Transform wallParent, Transform doorParent,
            float minX, float maxX, float zPos, float floorY, float thick, float wallH,
            Material matWall, Material matYellow, Material matRed, params WallCut[] cuts)
        {
            var list = new List<WallCut>(cuts);
            list.Sort((a, b) => a.Center.CompareTo(b.Center));

            float curX = minX;
            int idx = 0;
            foreach (var c in list)
            {
                float cMin = c.Center - c.Width * 0.5f;
                float cMax = c.Center + c.Width * 0.5f;
                if (cMin > curX + 0.04f)
                {
                    BuildBoxPB($"{prefix}_Seg{idx++}", wallParent,
                        new Vector3((curX + cMin) * 0.5f, floorY + wallH * 0.5f, zPos),
                        new Vector3(cMin - curX, wallH, thick), matWall, true);
                }

                float lintelH = wallH - c.Height;
                if (lintelH > 0.05f)
                {
                    BuildBoxPB($"{prefix}_Lintel{idx++}", wallParent,
                        new Vector3(c.Center, floorY + c.Height + lintelH * 0.5f, zPos),
                        new Vector3(c.Width, lintelH, thick), matWall, true);
                }

                if (!c.IsArchway)
                    SpawnDoor(doorParent, c, new Vector3(c.Center, floorY, zPos), alongX: true, matYellow, matRed);

                curX = Mathf.Max(curX, cMax);
            }

            if (curX < maxX - 0.04f)
            {
                BuildBoxPB($"{prefix}_Seg{idx}", wallParent,
                    new Vector3((curX + maxX) * 0.5f, floorY + wallH * 0.5f, zPos),
                    new Vector3(maxX - curX, wallH, thick), matWall, true);
            }
        }

        private static void BuildWallZ(
            string prefix, Transform wallParent, Transform doorParent,
            float minZ, float maxZ, float xPos, float floorY, float thick, float wallH,
            Material matWall, Material matYellow, Material matRed, params WallCut[] cuts)
        {
            var list = new List<WallCut>(cuts);
            list.Sort((a, b) => a.Center.CompareTo(b.Center));

            float curZ = minZ;
            int idx = 0;
            foreach (var c in list)
            {
                float cMin = c.Center - c.Width * 0.5f;
                float cMax = c.Center + c.Width * 0.5f;
                if (cMin > curZ + 0.04f)
                {
                    BuildBoxPB($"{prefix}_Seg{idx++}", wallParent,
                        new Vector3(xPos, floorY + wallH * 0.5f, (curZ + cMin) * 0.5f),
                        new Vector3(thick, wallH, cMin - curZ), matWall, true);
                }

                float lintelH = wallH - c.Height;
                if (lintelH > 0.05f)
                {
                    BuildBoxPB($"{prefix}_Lintel{idx++}", wallParent,
                        new Vector3(xPos, floorY + c.Height + lintelH * 0.5f, c.Center),
                        new Vector3(thick, lintelH, c.Width), matWall, true);
                }

                if (!c.IsArchway)
                    SpawnDoor(doorParent, c, new Vector3(xPos, floorY, c.Center), alongX: false, matYellow, matRed);

                curZ = Mathf.Max(curZ, cMax);
            }

            if (curZ < maxZ - 0.04f)
            {
                BuildBoxPB($"{prefix}_Seg{idx}", wallParent,
                    new Vector3(xPos, floorY + wallH * 0.5f, (curZ + maxZ) * 0.5f),
                    new Vector3(thick, wallH, maxZ - curZ), matWall, true);
            }
        }

        private static void SpawnDoor(Transform parent, WallCut c, Vector3 centerFloor, bool alongX, Material matYellow, Material matRed)
        {
            var doorGo = new GameObject($"Door_{(c.Locked ? "RED_" : "YELLOW_")}{c.Label}");
            doorGo.transform.SetParent(parent, false);
            doorGo.transform.position = centerFloor;
            if (!alongX) doorGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            var comp = doorGo.AddComponent<MansionDoor>();
            comp.DoorLabel = c.Label;
            comp.IsLocked = c.Locked;
            comp.RequiredKeyId = c.KeyId ?? "";
            comp.RequiredKeyDisplayName = c.KeyName ?? "";
            comp.RequiresPower = c.RequiresPower;
            comp.IsEmergencyExit = c.IsEmergencyExit;
            comp.SwingAngleDeg = c.SwingDeg == 0f ? 92f : c.SwingDeg;

            Material mat = c.Locked ? matRed : matYellow;
            float leafH = c.Height - 0.04f;

            if (!c.DoubleDoor)
            {
                var hinge = new GameObject("HingePivot").transform;
                hinge.SetParent(doorGo.transform, false);
                hinge.localPosition = new Vector3(-c.Width * 0.5f, 0f, 0f);

                float leafW = c.Width - 0.04f;
                var leaf = BuildBoxPB("DoorLeaf_PB", hinge, hinge.TransformPoint(new Vector3(c.Width * 0.5f, leafH * 0.5f, 0f)),
                    new Vector3(leafW, leafH, 0.10f), mat, true);
                leaf.transform.rotation = doorGo.transform.rotation;
                comp.HingePivot = hinge;
            }
            else
            {
                float halfW = c.Width * 0.5f;
                float leafW = halfW - 0.03f;

                var hingeL = new GameObject("HingePivot").transform;
                hingeL.SetParent(doorGo.transform, false);
                hingeL.localPosition = new Vector3(-halfW, 0f, 0f);
                var leafL = BuildBoxPB("DoorLeaf_Left_PB", hingeL, hingeL.TransformPoint(new Vector3(halfW * 0.5f, leafH * 0.5f, 0f)),
                    new Vector3(leafW, leafH, 0.12f), mat, true);
                leafL.transform.rotation = doorGo.transform.rotation;

                var hingeR = new GameObject("HingePivotRight").transform;
                hingeR.SetParent(doorGo.transform, false);
                hingeR.localPosition = new Vector3(halfW, 0f, 0f);
                var leafR = BuildBoxPB("DoorLeaf_Right_PB", hingeR, hingeR.TransformPoint(new Vector3(-halfW * 0.5f, leafH * 0.5f, 0f)),
                    new Vector3(leafW, leafH, 0.12f), mat, true);
                leafR.transform.rotation = doorGo.transform.rotation;

                comp.HingePivot = hingeL;
                comp.HingePivotRight = hingeR;
            }
        }

        private static void AddZoneAndLight(
            Transform zonesParent, Transform lightsParent,
            string title, int floor, MansionZoneKind kind,
            float minX, float maxX, float minZ, float maxZ, float floorY,
            Color lightCol, float intensity)
        {
            Vector3 ctr = new Vector3((minX + maxX) * 0.5f, floorY, (minZ + maxZ) * 0.5f);
            Vector3 size = new Vector3(maxX - minX - 0.30f, ClearWallHeight - 0.2f, maxZ - minZ - 0.30f);

            var zGo = new GameObject($"Zone_F{floor}_{title}");
            zGo.transform.SetParent(zonesParent, false);
            zGo.transform.position = ctr + Vector3.up * (size.y * 0.5f);
            var box = zGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;

            var zt = zGo.AddComponent<MansionZoneTrigger>();
            zt.RoomTitle = title;
            zt.FloorNumber = floor;
            zt.ZoneKind = kind;

            float range = Mathf.Clamp(Mathf.Max(maxX - minX, maxZ - minZ) * 1.15f, 8f, 18f);
            AddPointLight(lightsParent, $"Light_F{floor}_{title}", ctr + Vector3.up * (ClearWallHeight - 0.45f), lightCol, range, intensity);
        }

        private static void AddPointLight(Transform parent, string name, Vector3 pos, Color col, float range, float intensity)
        {
            var lGo = new GameObject(name);
            lGo.transform.SetParent(parent, false);
            lGo.transform.position = pos;
            var lt = lGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = col;
            lt.range = range;
            lt.intensity = intensity;
        }

        private static void EnsureDir(string assetDir)
        {
            if (AssetDatabase.IsValidFolder(assetDir)) return;
            string[] parts = assetDir.Split('/');
            string cur = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = cur + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(cur, parts[i]);
                cur = next;
            }
        }

        private static Material GetOrCreateMat(string path, Color col, float smoothness)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;

            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = new Material(shader);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", col);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }
    }
}
