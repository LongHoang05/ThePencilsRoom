using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Builds the 2-floor ProBuilder greybox map from the blueprint in an isolated scene:
    /// Assets/Scenes/MansionMap.unity.
    /// Does NOT touch SampleScene.unity or any existing workshop scripts.
    /// </summary>
    public static class MansionMapBuilder
    {
        public const string ScenePath = "Assets/Scenes/MansionMap.unity";

        private const float Floor1Y = 0f;
        private const float Floor2Y = 3.4f;
        private const float Ceiling2Y = 6.8f;
        private const float SlabThick = 0.2f;
        private const float WallThick = 0.2f;
        private const float WallHeight = 3.2f;
        private const float DoorWidth = 1.25f;
        private const float DoorHeight = 2.3f;

        private struct DoorCut
        {
            public float CenterCoord;
            public float Width;
            public string Label;
            public bool Locked;
            public string KeyId;
            public string KeyDisplayName;
            public bool RequiresPower;
            public bool IsEmergencyExit;
            public bool DoubleDoor;
            public float SwingAngleDeg;
        }

        [MenuItem("Tools/The Pencil Room/Build MansionMap (ProBuilder)")]
        public static void BuildMansionMapScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            EnsureDir("Assets/Art/Mansion");
            EnsureDir("Assets/Prefabs/Mansion");

            Material matFloorNeutral = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Floor.mat", new Color(0.24f, 0.25f, 0.28f), 0.18f);
            Material matFloorHall = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Hall.mat", new Color(0.29f, 0.27f, 0.25f), 0.24f);
            Material matFloorWood = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Wood.mat", new Color(0.35f, 0.24f, 0.16f), 0.28f);
            Material matSafeGreen = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_SafeGreen.mat", new Color(0.14f, 0.38f, 0.20f), 0.22f);
            Material matDangerRed = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_DangerRed.mat", new Color(0.38f, 0.10f, 0.11f), 0.22f);
            Material matWall = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Wall.mat", new Color(0.56f, 0.55f, 0.52f), 0.12f);
            Material matCeiling = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Ceiling.mat", new Color(0.38f, 0.39f, 0.41f), 0.10f);
            Material matDoorYellow = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_DoorUnlocked.mat", new Color(0.86f, 0.68f, 0.18f), 0.35f);
            Material matDoorRed = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_DoorLocked.mat", new Color(0.76f, 0.16f, 0.16f), 0.38f);
            Material matStair = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_Stairs.mat", new Color(0.42f, 0.33f, 0.24f), 0.20f);
            Material matPropDark = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_PropDark.mat", new Color(0.22f, 0.22f, 0.24f), 0.25f);
            Material matFrameGold = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_FrameGold.mat", new Color(0.68f, 0.52f, 0.22f), 0.45f);
            Material matPaperNote = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_PaperNote.mat", new Color(0.92f, 0.88f, 0.74f), 0.10f);
            Material matKeyGold = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_KeyGold.mat", new Color(0.96f, 0.78f, 0.18f), 0.75f);
            Material matClosetHide = GetOrCreateMat("Assets/Art/Mansion/M_Mansion_HidingCloset.mat", new Color(0.24f, 0.17f, 0.12f), 0.25f);

            var root = new GameObject("MansionMap_Root").transform;
            root.gameObject.AddComponent<MansionGameState>();
            var f1Root = new GameObject("Floor1_Root").transform; f1Root.SetParent(root, false);
            var f1Walls = new GameObject("Walls_F1").transform; f1Walls.SetParent(f1Root, false);
            var f1Doors = new GameObject("Doors_F1").transform; f1Doors.SetParent(f1Root, false);
            var f1Zones = new GameObject("Zones_F1").transform; f1Zones.SetParent(f1Root, false);
            var f1Props = new GameObject("Props_F1").transform; f1Props.SetParent(f1Root, false);
            var f1Lights = new GameObject("Lights_F1").transform; f1Lights.SetParent(f1Root, false);
            var gameplayRoot = new GameObject("Gameplay_Interactables").transform; gameplayRoot.SetParent(root, false);

            var f2Root = new GameObject("Floor2_Root").transform; f2Root.SetParent(root, false);
            var f2Walls = new GameObject("Walls_F2").transform; f2Walls.SetParent(f2Root, false);
            var f2Doors = new GameObject("Doors_F2").transform; f2Doors.SetParent(f2Root, false);
            var f2Zones = new GameObject("Zones_F2").transform; f2Zones.SetParent(f2Root, false);
            var f2Props = new GameObject("Props_F2").transform; f2Props.SetParent(f2Root, false);
            var f2Lights = new GameObject("Lights_F2").transform; f2Lights.SetParent(f2Root, false);

            var stairsRoot = new GameObject("Stairs_Root").transform; stairsRoot.SetParent(root, false);

            var sunGo = new GameObject("Mansion_DirectionalFill");
            sunGo.transform.SetParent(root, false);
            sunGo.transform.rotation = Quaternion.Euler(52f, -32f, 0f);
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 0.45f;
            sun.color = new Color(0.84f, 0.88f, 0.96f);
            sun.shadows = LightShadows.Soft;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.26f, 0.28f, 0.32f);

            // =========================================================
            // FLOOR 1 (Y = 0.0) — 18m (X: -9..+9) x 14m (Z: -7..+7)
            // =========================================================
            BuildSlabPB("F1_Floor_Kitchen", f1Walls, -9.0f, -3.5f, 0.5f, 7.0f, Floor1Y - SlabThick, SlabThick, matFloorNeutral);
            BuildSlabPB("F1_Floor_Dining", f1Walls, -9.0f, -3.5f, -7.0f, 0.5f, Floor1Y - SlabThick, SlabThick, matFloorWood);
            BuildSlabPB("F1_Floor_Washroom_SAFE", f1Walls, -3.5f, 0.0f, 3.2f, 7.0f, Floor1Y - SlabThick, SlabThick, matSafeGreen);
            BuildSlabPB("F1_Floor_StorageCloset", f1Walls, 0.0f, 3.5f, 3.2f, 7.0f, Floor1Y - SlabThick, SlabThick, matFloorNeutral);
            BuildSlabPB("F1_Floor_NorthHallway", f1Walls, -3.5f, 3.5f, 0.5f, 3.2f, Floor1Y - SlabThick, SlabThick, matFloorHall);
            BuildSlabPB("F1_Floor_MainHall", f1Walls, -3.5f, 3.5f, -7.0f, 0.5f, Floor1Y - SlabThick, SlabThick, matFloorHall);
            BuildSlabPB("F1_Floor_GrandLibrary", f1Walls, 3.5f, 9.0f, -0.5f, 7.0f, Floor1Y - SlabThick, SlabThick, matFloorWood);
            BuildSlabPB("F1_Floor_ControlTask", f1Walls, 3.5f, 9.0f, -7.0f, -0.5f, Floor1Y - SlabThick, SlabThick, matFloorNeutral);

            // FLOOR 1 Walls & Doors (Matched cleanly to Floor 1 Blueprint!)
            BuildWallPB_X("F1_Wall_North", f1Walls, f1Doors, -9.0f, 9.0f, 7.0f, Floor1Y, matWall, matDoorYellow, matDoorRed);
            BuildWallPB_X("F1_Wall_South", f1Walls, f1Doors, -9.0f, 9.0f, -7.0f, Floor1Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = 0.0f, Width = 2.2f, Label = "CỬA THOÁT HIỂM (MAIN EXIT)", Locked = true, KeyId = "MainGateKey", KeyDisplayName = "Chìa khóa Cửa Thoát Hiểm", RequiresPower = true, IsEmergencyExit = true, DoubleDoor = true, SwingAngleDeg = -92f });
            BuildWallPB_Z("F1_Wall_West", f1Walls, f1Doors, -7.0f, 7.0f, -9.0f, Floor1Y, matWall, matDoorYellow, matDoorRed);
            BuildWallPB_Z("F1_Wall_East", f1Walls, f1Doors, -7.0f, 7.0f, 9.0f, Floor1Y, matWall, matDoorYellow, matDoorRed);

            BuildWallPB_X("F1_Wall_Kitchen_Dining", f1Walls, f1Doors, -9.0f, -3.5f, 0.5f, Floor1Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = -6.25f, Width = DoorWidth, Label = "Bếp <-> Phòng Ăn", Locked = false, SwingAngleDeg = -92f });

            BuildWallPB_Z("F1_Wall_LeftDivider", f1Walls, f1Doors, -7.0f, 7.0f, -3.5f, Floor1Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = -3.2f, Width = DoorWidth, Label = "Phòng Ăn <-> Đại Sảnh", Locked = false, SwingAngleDeg = 92f },
                new DoorCut { CenterCoord = 1.85f, Width = DoorWidth, Label = "Bếp <-> Hành Lang Bắc", Locked = false, SwingAngleDeg = 92f });

            BuildWallPB_Z("F1_Wall_Washroom_Storage", f1Walls, f1Doors, 3.2f, 7.0f, 0.0f, Floor1Y, matWall, matDoorYellow, matDoorRed);

            BuildWallPB_X("F1_Wall_WashStorage_South", f1Walls, f1Doors, -3.5f, 3.5f, 3.2f, Floor1Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = -1.75f, Width = DoorWidth, Label = "Nhà Vệ Sinh (An Toàn)", Locked = false, SwingAngleDeg = -92f },
                new DoorCut { CenterCoord = 1.75f, Width = DoorWidth, Label = "Kho Nhỏ", Locked = false, SwingAngleDeg = -92f });

            // Main Hall & North Hallway are open to each other per blueprint (no partition wall/door cutting the lobby!)

            BuildWallPB_Z("F1_Wall_RightDivider", f1Walls, f1Doors, -7.0f, 7.0f, 3.5f, Floor1Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = -5.55f, Width = DoorWidth, Label = "Phòng Giao Việc", Locked = false, SwingAngleDeg = -92f },
                new DoorCut { CenterCoord = 1.85f, Width = DoorWidth, Label = "Thư Viện", Locked = true, KeyId = "LibraryKey", KeyDisplayName = "Chìa khóa Thư Viện", SwingAngleDeg = -92f });

            BuildWallPB_X("F1_Wall_Library_Control", f1Walls, f1Doors, 3.5f, 9.0f, -0.5f, Floor1Y, matWall, matDoorYellow, matDoorRed);

            // =========================================================
            // STAIRS UP / DOWN (X: +1.85..+3.35, Z: -4.9..-1.2, Y: 0..3.4)
            // Leaves a spacious 1.7m wide landing at Z = -1.2..+0.5 in Floor 2 Hallway!
            // =========================================================
            BuildStaircasePB("Stairs_MainHall_To_Floor2", stairsRoot, new Vector3(2.60f, 0f, -3.05f), new Vector3(1.5f, 3.4f, 3.7f), 14, matStair);

            // =========================================================
            // FLOOR 2 (Y = 3.4) — Split cleanly around Stairwell Cutout X [+1.80..+3.40], Z [-5.0..-1.2]
            // =========================================================
            BuildSlabPB("F2_Floor_MotherRoom", f2Walls, -9.0f, -3.5f, 0.5f, 7.0f, Floor2Y - SlabThick, SlabThick, matFloorWood);
            BuildSlabPB("F2_Floor_DoctorBedroom_DANGER", f2Walls, -9.0f, -3.5f, -7.0f, 0.5f, Floor2Y - SlabThick, SlabThick, matDangerRed);
            BuildSlabPB("F2_Floor_PortraitGallery", f2Walls, -3.5f, 3.5f, 0.5f, 7.0f, Floor2Y - SlabThick, SlabThick, matFloorWood);

            BuildSlabPB("F2_Floor_Hallway_West", f2Walls, -3.5f, 1.80f, -7.0f, 0.5f, Floor2Y - SlabThick, SlabThick, matFloorHall);
            BuildSlabPB("F2_Floor_Hallway_SouthLanding", f2Walls, 1.80f, 3.5f, -7.0f, -5.0f, Floor2Y - SlabThick, SlabThick, matFloorHall);
            BuildSlabPB("F2_Floor_Hallway_TopLanding", f2Walls, 1.80f, 3.5f, -1.2f, 0.5f, Floor2Y - SlabThick, SlabThick, matFloorHall);

            // Stairwell safety guardrail on Floor 2 (West edge & South edge of stairwell cutout)
            BuildBoxPB("F2_Stair_RailingWest", stairsRoot, new Vector3(1.76f, Floor2Y + 0.48f, -3.1f), new Vector3(0.08f, 0.96f, 3.88f), matPropDark, addCollider: true);
            BuildBoxPB("F2_Stair_RailingSouth", stairsRoot, new Vector3(2.58f, Floor2Y + 0.48f, -5.04f), new Vector3(1.66f, 0.96f, 0.08f), matPropDark, addCollider: true);

            BuildSlabPB("F2_Floor_SonLockedRoom", f2Walls, 3.5f, 9.0f, 0.5f, 7.0f, Floor2Y - SlabThick, SlabThick, matFloorNeutral);
            BuildSlabPB("F2_Floor_ResearchLab_DANGER", f2Walls, 3.5f, 9.0f, -7.0f, 0.5f, Floor2Y - SlabThick, SlabThick, matDangerRed);

            // Floor 2 Ceiling / Roof (Y = 6.6..6.8)
            BuildSlabPB("F2_Roof_Full", f2Walls, -9.0f, 9.0f, -7.0f, 7.0f, Ceiling2Y - SlabThick, SlabThick, matCeiling);

            // FLOOR 2 Walls & Doors
            BuildWallPB_X("F2_Wall_North", f2Walls, f2Doors, -9.0f, 9.0f, 7.0f, Floor2Y, matWall, matDoorYellow, matDoorRed);
            BuildWallPB_X("F2_Wall_South", f2Walls, f2Doors, -9.0f, 9.0f, -7.0f, Floor2Y, matWall, matDoorYellow, matDoorRed);
            BuildWallPB_Z("F2_Wall_West", f2Walls, f2Doors, -7.0f, 7.0f, -9.0f, Floor2Y, matWall, matDoorYellow, matDoorRed);
            BuildWallPB_Z("F2_Wall_East", f2Walls, f2Doors, -7.0f, 7.0f, 9.0f, Floor2Y, matWall, matDoorYellow, matDoorRed);

            BuildWallPB_X("F2_Wall_Mother_Doctor", f2Walls, f2Doors, -9.0f, -3.5f, 0.5f, Floor2Y, matWall, matDoorYellow, matDoorRed);

            BuildWallPB_Z("F2_Wall_LeftDivider", f2Walls, f2Doors, -7.0f, 7.0f, -3.5f, Floor2Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = -0.8f, Width = DoorWidth, Label = "Phòng Giáo Sư (Nguy Hiểm)", Locked = true, KeyId = "DoctorKey", KeyDisplayName = "Chìa khóa Phòng Giáo Sư", SwingAngleDeg = -92f },
                new DoorCut { CenterCoord = 1.8f, Width = DoorWidth, Label = "Phòng Cũ Người Mẹ", Locked = true, KeyId = "MotherKey", KeyDisplayName = "Chìa khóa Phòng Mẹ", SwingAngleDeg = -92f });

            BuildWallPB_X("F2_Wall_Gallery_Hallway", f2Walls, f2Doors, -3.5f, 3.5f, 0.5f, Floor2Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = 0.0f, Width = DoorWidth, Label = "Hành Lang Tranh", Locked = false, SwingAngleDeg = 92f });

            BuildWallPB_Z("F2_Wall_RightDivider", f2Walls, f2Doors, -7.0f, 7.0f, 3.5f, Floor2Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = -0.3f, Width = DoorWidth, Label = "Phòng Thí Nghiệm (Nguy Hiểm)", Locked = true, KeyId = "LabKey", KeyDisplayName = "Chìa khóa Phòng Thí Nghiệm", SwingAngleDeg = 92f });

            BuildWallPB_X("F2_Wall_SonRoom_Lab", f2Walls, f2Doors, 3.5f, 9.0f, 0.5f, Floor2Y, matWall, matDoorYellow, matDoorRed,
                new DoorCut { CenterCoord = 4.8f, Width = DoorWidth, Label = "Phòng Con Trai", Locked = true, KeyId = "SonRoomKey", KeyDisplayName = "Chìa khóa Phòng Con Trai", SwingAngleDeg = 92f });

            // =========================================================
            // ZONES, LIGHTS, FLOOR STENCIL LABELS & LANDMARK GREYBOXES
            // =========================================================
            AddZoneAndLabel(f1Zones, f1Lights, "Kitchen & Pantry", 1, MansionZoneKind.StartHatch, -9.0f, -3.5f, 0.5f, 7.0f, Floor1Y, new Color(0.95f, 0.90f, 0.78f), 2.2f);
            AddZoneAndLabel(f1Zones, f1Lights, "Washroom (Safe Room)", 1, MansionZoneKind.SafeRoom, -3.5f, 0.0f, 3.2f, 7.0f, Floor1Y, new Color(0.55f, 0.96f, 0.65f), 2.5f);
            AddZoneAndLabel(f1Zones, f1Lights, "Storage Closet", 1, MansionZoneKind.Room, 0.0f, 3.5f, 3.2f, 7.0f, Floor1Y, new Color(0.88f, 0.84f, 0.72f), 1.8f);
            AddZoneAndLabel(f1Zones, f1Lights, "North Hallway", 1, MansionZoneKind.Room, -3.5f, 3.5f, 0.5f, 3.2f, Floor1Y, new Color(0.90f, 0.88f, 0.80f), 2.0f);
            AddZoneAndLabel(f1Zones, f1Lights, "Grand Library", 1, MansionZoneKind.Room, 3.5f, 9.0f, -0.5f, 7.0f, Floor1Y, new Color(0.96f, 0.84f, 0.62f), 2.6f);
            AddZoneAndLabel(f1Zones, f1Lights, "Dining Room", 1, MansionZoneKind.Room, -9.0f, -3.5f, -7.0f, 0.5f, Floor1Y, new Color(0.95f, 0.85f, 0.66f), 2.4f);
            AddZoneAndLabel(f1Zones, f1Lights, "Main Hall", 1, MansionZoneKind.Room, -3.5f, 3.5f, -7.0f, 0.5f, Floor1Y, new Color(0.94f, 0.90f, 0.82f), 2.8f);
            AddZoneAndLabel(f1Zones, f1Lights, "Control & Task Room", 1, MansionZoneKind.Room, 3.5f, 9.0f, -7.0f, -0.5f, Floor1Y, new Color(0.75f, 0.90f, 0.96f), 2.2f);

            AddZoneAndLabel(f2Zones, f2Lights, "Mother's Old Room", 2, MansionZoneKind.Room, -9.0f, -3.5f, 0.5f, 7.0f, Floor2Y, new Color(0.92f, 0.86f, 0.74f), 2.2f);
            AddZoneAndLabel(f2Zones, f2Lights, "Doctor's Bedroom", 2, MansionZoneKind.DangerZone, -9.0f, -3.5f, -7.0f, 0.5f, Floor2Y, new Color(0.95f, 0.34f, 0.30f), 2.4f);
            AddZoneAndLabel(f2Zones, f2Lights, "Portrait Gallery", 2, MansionZoneKind.Room, -3.5f, 3.5f, 0.5f, 7.0f, Floor2Y, new Color(0.95f, 0.88f, 0.70f), 2.6f);
            AddZoneAndLabel(f2Zones, f2Lights, "Floor 2 Hallway", 2, MansionZoneKind.Room, -3.5f, 3.5f, -7.0f, 0.5f, Floor2Y, new Color(0.88f, 0.86f, 0.82f), 2.4f);
            AddZoneAndLabel(f2Zones, f2Lights, "Son's Locked Room", 2, MansionZoneKind.Room, 3.5f, 9.0f, 0.5f, 7.0f, Floor2Y, new Color(0.76f, 0.84f, 0.96f), 2.0f);
            AddZoneAndLabel(f2Zones, f2Lights, "Research Lab", 2, MansionZoneKind.DangerZone, 3.5f, 9.0f, -7.0f, 0.5f, Floor2Y, new Color(0.95f, 0.32f, 0.28f), 2.4f);

            // =========================================================
            // FLOOR 1 PROBUILDER FURNITURE BLOCKOUTS (Matching Floor 1 Clay Blueprint!)
            // =========================================================
            // 1. Kitchen & Pantry (X: -9..-3.5, Z: 0.5..7.0)
            BuildBoxPB("Prop_Start_WorkshopHatch", f1Props, new Vector3(-6.25f, Floor1Y + 0.06f, 5.15f), new Vector3(1.2f, 0.12f, 1.2f), matSafeGreen, addCollider: true);
            BuildBoxPB("Prop_Kitchen_Counter_W", f1Props, new Vector3(-8.45f, Floor1Y + 0.45f, 3.85f), new Vector3(0.85f, 0.90f, 5.4f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Kitchen_Counter_N", f1Props, new Vector3(-6.60f, Floor1Y + 0.45f, 6.45f), new Vector3(3.4f, 0.90f, 0.85f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Kitchen_Stove", f1Props, new Vector3(-6.25f, Floor1Y + 0.48f, 6.40f), new Vector3(1.05f, 0.96f, 0.90f), matWall, addCollider: true);
            BuildBoxPB("Prop_Kitchen_RangeHood", f1Props, new Vector3(-6.25f, Floor1Y + 2.35f, 6.45f), new Vector3(1.15f, 0.65f, 0.72f), matPropDark, addCollider: false);
            BuildBoxPB("Prop_Kitchen_Fridge", f1Props, new Vector3(-4.25f, Floor1Y + 1.05f, 6.35f), new Vector3(0.95f, 2.10f, 0.90f), matWall, addCollider: true);

            // 2. Dining Room (X: -9..-3.5, Z: -7.0..0.5): Long table + 8 chairs + sideboard
            BuildBoxPB("Prop_Dining_Table", f1Props, new Vector3(-6.25f, Floor1Y + 0.42f, -3.2f), new Vector3(1.55f, 0.84f, 3.0f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Dining_Sideboard_W", f1Props, new Vector3(-8.52f, Floor1Y + 0.50f, -3.2f), new Vector3(0.65f, 1.0f, 2.2f), matFloorWood, addCollider: true);
            for (int ci = -1; ci <= 1; ci++)
            {
                float cz = -3.2f + ci * 0.95f;
                BuildChairPB($"Prop_Dining_ChairL_{ci + 2}", f1Props, new Vector3(-7.35f, Floor1Y, cz), 90f, matPropDark);
                BuildChairPB($"Prop_Dining_ChairR_{ci + 2}", f1Props, new Vector3(-5.15f, Floor1Y, cz), -90f, matPropDark);
            }
            BuildChairPB("Prop_Dining_ChairN", f1Props, new Vector3(-6.25f, Floor1Y, -1.30f), 180f, matPropDark);
            BuildChairPB("Prop_Dining_ChairS", f1Props, new Vector3(-6.25f, Floor1Y, -5.10f), 0f, matPropDark);

            // 3. Washroom / Safe Room (X: -3.5..0.0, Z: 3.2..7.0): Toilet + Sink Vanity
            BuildBoxPB("Prop_Bath_ToiletTank", f1Props, new Vector3(-2.75f, Floor1Y + 0.55f, 6.60f), new Vector3(0.46f, 0.82f, 0.24f), matWall, addCollider: true);
            BuildBoxPB("Prop_Bath_ToiletBowl", f1Props, new Vector3(-2.75f, Floor1Y + 0.24f, 6.22f), new Vector3(0.42f, 0.44f, 0.52f), matWall, addCollider: true);
            BuildBoxPB("Prop_Bath_SinkVanity", f1Props, new Vector3(-0.52f, Floor1Y + 0.44f, 5.40f), new Vector3(0.68f, 0.88f, 1.15f), matWall, addCollider: true);

            // 4. Storage Closet (X: 0.0..3.5, Z: 3.2..7.0): Shelving racks + stacked crates
            BuildBoxPB("Prop_Storage_Rack_N", f1Props, new Vector3(1.75f, Floor1Y + 1.05f, 6.55f), new Vector3(2.8f, 2.10f, 0.55f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Storage_Rack_E", f1Props, new Vector3(3.05f, Floor1Y + 1.05f, 4.95f), new Vector3(0.55f, 2.10f, 2.2f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Storage_Crate1", f1Props, new Vector3(0.85f, Floor1Y + 0.35f, 4.85f), new Vector3(0.75f, 0.70f, 0.75f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Storage_Crate2", f1Props, new Vector3(0.95f, Floor1Y + 0.95f, 4.90f), new Vector3(0.55f, 0.50f, 0.55f), matFloorWood, addCollider: true);

            // 5. Grand Library (X: 3.5..9.0, Z: -0.5..7.0): Tall shelves + central reading table + 4 chairs + corner armchair
            BuildBoxPB("Prop_Library_Shelf_N", f1Props, new Vector3(6.25f, Floor1Y + 1.15f, 6.55f), new Vector3(4.6f, 2.3f, 0.55f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Library_Shelf_E", f1Props, new Vector3(8.55f, Floor1Y + 1.15f, 3.25f), new Vector3(0.55f, 2.3f, 6.2f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Library_Shelf_S", f1Props, new Vector3(6.25f, Floor1Y + 1.15f, -0.05f), new Vector3(4.6f, 2.3f, 0.55f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Library_ReadingTable", f1Props, new Vector3(6.15f, Floor1Y + 0.40f, 3.25f), new Vector3(1.45f, 0.80f, 2.20f), matFloorWood, addCollider: true);
            BuildChairPB("Prop_Library_ChairL1", f1Props, new Vector3(5.10f, Floor1Y, 2.70f), 90f, matPropDark);
            BuildChairPB("Prop_Library_ChairL2", f1Props, new Vector3(5.10f, Floor1Y, 3.80f), 90f, matPropDark);
            BuildChairPB("Prop_Library_ChairR1", f1Props, new Vector3(7.20f, Floor1Y, 2.70f), -90f, matPropDark);
            BuildChairPB("Prop_Library_ChairR2", f1Props, new Vector3(7.20f, Floor1Y, 3.80f), -90f, matPropDark);
            BuildBoxPB("Prop_Library_ArmchairNE", f1Props, new Vector3(7.60f, Floor1Y + 0.45f, 5.55f), new Vector3(0.95f, 0.90f, 0.95f), matPropDark, addCollider: true);

            // 6. Control & Task Office (X: 3.5..9.0, Z: -7.0..-0.5): 2 office desks + chairs + 2 tall filing cabinets
            BuildBoxPB("Prop_Office_DeskN", f1Props, new Vector3(5.85f, Floor1Y + 0.40f, -2.05f), new Vector3(1.85f, 0.80f, 0.95f), matFloorWood, addCollider: true);
            BuildChairPB("Prop_Office_ChairN", f1Props, new Vector3(5.85f, Floor1Y, -2.90f), 0f, matPropDark);
            BuildBoxPB("Prop_Office_DeskS", f1Props, new Vector3(5.95f, Floor1Y + 0.40f, -5.05f), new Vector3(1.85f, 0.80f, 0.95f), matFloorWood, addCollider: true);
            BuildChairPB("Prop_Office_ChairS", f1Props, new Vector3(5.95f, Floor1Y, -5.90f), 0f, matPropDark);
            BuildBoxPB("Prop_Office_FilingCab1", f1Props, new Vector3(7.85f, Floor1Y + 0.80f, -1.15f), new Vector3(0.65f, 1.60f, 0.72f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Office_FilingCab2", f1Props, new Vector3(8.55f, Floor1Y + 0.80f, -1.15f), new Vector3(0.65f, 1.60f, 0.72f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Office_CredenzaE", f1Props, new Vector3(8.52f, Floor1Y + 0.45f, -4.40f), new Vector3(0.62f, 0.90f, 2.20f), matFloorWood, addCollider: true);

            // =========================================================
            // FLOOR 2 PROBUILDER FURNITURE BLOCKOUTS (Matching Floor 2 Clay Blueprint!)
            // =========================================================
            // 1. Mother's Old Bedroom (X: -9..-3.5, Z: 0.5..7.0): Double bed + nightstands + tall wardrobe
            BuildBoxPB("Prop_Mother_BedFrame", f2Props, new Vector3(-7.45f, Floor2Y + 0.30f, 3.65f), new Vector3(2.25f, 0.60f, 1.85f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Mother_Headboard", f2Props, new Vector3(-8.62f, Floor2Y + 0.72f, 3.65f), new Vector3(0.18f, 1.44f, 1.92f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Mother_NightstandN", f2Props, new Vector3(-8.40f, Floor2Y + 0.32f, 5.05f), new Vector3(0.55f, 0.64f, 0.55f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Mother_NightstandS", f2Props, new Vector3(-8.40f, Floor2Y + 0.32f, 2.25f), new Vector3(0.55f, 0.64f, 0.55f), matPropDark, addCollider: true);
            // (Mother's tall wardrobe is spawned as interactive Hide_F2_MotherWardrobe below)

            // 2. Professor's Office / Doctor's Bedroom (X: -9..-3.5, Z: -7.0..0.5): Executive desk + bookshelves + fireplace + corner safe!
            BuildBoxPB("Prop_Prof_Fireplace", f2Props, new Vector3(-6.25f, Floor2Y + 0.65f, 0.05f), new Vector3(1.45f, 1.30f, 0.62f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Prof_BookshelfNW", f2Props, new Vector3(-8.00f, Floor2Y + 1.15f, 0.08f), new Vector3(1.65f, 2.30f, 0.52f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Prof_BookshelfNE", f2Props, new Vector3(-4.50f, Floor2Y + 1.15f, 0.08f), new Vector3(1.65f, 2.30f, 0.52f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_Prof_ExecutiveDesk", f2Props, new Vector3(-6.25f, Floor2Y + 0.42f, -3.55f), new Vector3(1.15f, 0.84f, 2.15f), matFloorWood, addCollider: true);
            BuildChairPB("Prop_Prof_DeskChair", f2Props, new Vector3(-7.20f, Floor2Y, -3.55f), 90f, matPropDark);
            BuildBoxPB("Prop_Prof_CornerSafe", f2Props, new Vector3(-8.35f, Floor2Y + 0.55f, -6.30f), new Vector3(0.90f, 1.10f, 0.85f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Prof_ArmchairSE", f2Props, new Vector3(-4.55f, Floor2Y + 0.45f, -5.85f), new Vector3(0.95f, 0.90f, 0.95f), matPropDark, addCollider: true);

            // 3. Portrait Gallery (X: -3.5..3.5, Z: 0.5..7.0): Gold frames
            BuildBoxPB("Prop_Gallery_Frame_N1", f2Props, new Vector3(-1.8f, Floor2Y + 1.65f, 6.84f), new Vector3(1.0f, 0.85f, 0.08f), matFrameGold, addCollider: false);
            BuildBoxPB("Prop_Gallery_Frame_N2", f2Props, new Vector3(0.0f, Floor2Y + 1.75f, 6.84f), new Vector3(1.4f, 1.05f, 0.08f), matFrameGold, addCollider: false);
            BuildBoxPB("Prop_Gallery_Frame_N3", f2Props, new Vector3(1.8f, Floor2Y + 1.65f, 6.84f), new Vector3(1.0f, 0.85f, 0.08f), matFrameGold, addCollider: false);
            BuildBoxPB("Prop_Gallery_Frame_W", f2Props, new Vector3(-3.34f, Floor2Y + 1.65f, 4.5f), new Vector3(0.08f, 0.95f, 1.1f), matFrameGold, addCollider: false);
            BuildBoxPB("Prop_Gallery_Frame_E", f2Props, new Vector3(3.34f, Floor2Y + 1.65f, 4.5f), new Vector3(0.08f, 0.95f, 1.1f), matFrameGold, addCollider: false);

            // 4. Son's Locked Room (X: 3.5..9.0, Z: 0.5..7.0): Single bed + desk + chair + stool
            BuildBoxPB("Prop_SonRoom_Bed", f2Props, new Vector3(7.65f, Floor2Y + 0.30f, 5.25f), new Vector3(1.25f, 0.60f, 2.25f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_SonRoom_Headboard", f2Props, new Vector3(7.65f, Floor2Y + 0.65f, 6.45f), new Vector3(1.30f, 1.30f, 0.14f), matFloorWood, addCollider: true);
            BuildBoxPB("Prop_SonRoom_Desk", f2Props, new Vector3(8.25f, Floor2Y + 0.38f, 2.25f), new Vector3(0.95f, 0.76f, 1.45f), matFloorWood, addCollider: true);
            BuildChairPB("Prop_SonRoom_Chair", f2Props, new Vector3(7.35f, Floor2Y, 2.25f), 90f, matPropDark);
            BuildBoxPB("Prop_SonRoom_StoolW", f2Props, new Vector3(4.35f, Floor2Y + 0.28f, 5.65f), new Vector3(0.48f, 0.56f, 0.48f), matFloorWood, addCollider: true);

            // 5. Research Lab (X: 3.5..9.0, Z: -7.0..0.5): Equipment rack + perimeter lab benches + central work table
            BuildBoxPB("Prop_Lab_EquipmentRackNW", f2Props, new Vector3(4.45f, Floor2Y + 1.05f, -0.05f), new Vector3(1.25f, 2.10f, 0.60f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Lab_BenchN", f2Props, new Vector3(7.10f, Floor2Y + 0.45f, -0.10f), new Vector3(3.10f, 0.90f, 0.85f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Lab_BenchE", f2Props, new Vector3(8.45f, Floor2Y + 0.45f, -3.75f), new Vector3(0.85f, 0.90f, 4.40f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Lab_BenchS", f2Props, new Vector3(6.35f, Floor2Y + 0.45f, -6.45f), new Vector3(2.80f, 0.90f, 0.85f), matPropDark, addCollider: true);
            BuildBoxPB("Prop_Lab_Table", f2Props, new Vector3(6.25f, Floor2Y + 0.45f, -3.40f), new Vector3(1.50f, 0.90f, 2.10f), matPropDark, addCollider: true);

            // =========================================================
            // CHAPTER 7 STEP 1: KEYS, LORE DOCUMENTS, POWER BREAKER & HIDING SPOTS
            // =========================================================
            // --- 6 Key Items (Bible Progression) ---
            SpawnKeyPickup(gameplayRoot, "Key_Library", "LibraryKey", "Chìa khóa Thư Viện",
                new Vector3(5.85f, Floor1Y + 0.90f, -2.05f), matKeyGold,
                "Đã nhặt [Chìa khóa Thư Viện] — Mở cửa Thư Viện ở phía Đông Hành Lang Tầng 1.");
            SpawnKeyPickup(gameplayRoot, "Key_MotherRoom", "MotherKey", "Chìa khóa Phòng Mẹ",
                new Vector3(-6.25f, Floor1Y + 0.94f, -2.55f), matKeyGold,
                "Đã nhặt [Chìa khóa Phòng Mẹ] — Mở phòng phía Tây Bắc Tầng 2.");
            SpawnKeyPickup(gameplayRoot, "Key_ResearchLab", "LabKey", "Chìa khóa Phòng Thí Nghiệm",
                new Vector3(6.15f, Floor1Y + 0.90f, 3.25f), matKeyGold,
                "Đã nhặt [Chìa khóa Phòng Thí Nghiệm] — Lên Tầng 2 để khôi phục nguồn điện!");
            SpawnKeyPickup(gameplayRoot, "Key_DoctorOffice", "DoctorKey", "Chìa khóa Phòng Giáo Sư",
                new Vector3(-8.40f, Floor2Y + 0.74f, 5.05f), matKeyGold,
                "Đã nhặt [Chìa khóa Phòng Giáo Sư] — Tìm chìa khóa Cửa Thoát Hiểm bên trong!");
            SpawnKeyPickup(gameplayRoot, "Key_SonRoom", "SonRoomKey", "Chìa khóa Phòng Con Trai",
                new Vector3(7.10f, Floor2Y + 1.00f, -0.10f), matKeyGold,
                "Đã nhặt [Chìa khóa Phòng Con Trai] — Mở căn phòng bí ẩn ở góc Đông Bắc Tầng 2.");
            SpawnKeyPickup(gameplayRoot, "Key_MainExitGate", "MainGateKey", "Chìa khóa Cửa Thoát Hiểm",
                new Vector3(-8.35f, Floor2Y + 1.20f, -6.30f), matKeyGold,
                "ĐÃ TÌM THẤY [Chìa khóa Cửa Thoát Hiểm]! Đảm bảo đã bật điện ở Lab rồi chạy xuống Đại Sảnh Tầng 1!");

            // --- Power Breaker in Research Lab (Floor 2) ---
            SpawnPowerSwitch(gameplayRoot, new Vector3(3.66f, Floor2Y + 1.45f, -2.20f), 90f, matPropDark, matDoorRed);

            // --- 6 Lore Documents & #06 Warnings (Game Bible) ---
            SpawnDocument(gameplayRoot, "Doc_01_KitchenWarning", "Lời cảnh báo của #06 (Bếp)", "Đọc",
                new Vector3(-8.15f, Floor1Y + 0.93f, 3.85f), matPaperNote,
                "Gửi người đến sau (#07),\n\nNếu bạn đã lên được tới khu nhà này, nghĩa là bạn đã từ chối giao cây bút chì cuối cùng.\n\nCửa chính ở Đại Sảnh bị khóa bằng CẢ chìa khóa lẫn khóa điện.\n1. Tìm chìa khóa Phòng Thí Nghiệm trong Thư Viện.\n2. Lên Tầng 2 khôi phục cầu dao điện trong Phòng Thí Nghiệm.\n3. Lấy Chìa khóa Thoát Hiểm trong Phòng Giáo Sư.\n\nĐừng để ông ta nghe thấy tiếng chạy. Bấm [C] để cúi lén lút, [F] để bật/tắt đèn pin.\n— #06");

            SpawnDocument(gameplayRoot, "Doc_02_WashroomNote", "Ghi chú ở Phòng Tắm (Safe Room)", "Đọc",
                new Vector3(-0.62f, Floor1Y + 0.91f, 5.40f), matPaperNote,
                "Phòng tắm này có chốt trong — Giáo sư không kiểm tra bên trong.\n\nNgoài hành lang có các tủ gỗ cao để ẩn nấp ([E]). Khi ẩn nấp nhớ tắt đèn pin.\n\nLên tầng trên, hãy tìm chiếc chìa khóa trong Phòng Cũ Người Mẹ trước khi vào văn phòng Giáo sư.\n— #06");

            SpawnDocument(gameplayRoot, "Doc_03_DiningAudioLog", "Băng ghi âm trên Bàn Ăn", "Nghe",
                new Vector3(-6.25f, Floor1Y + 0.87f, -3.95f), matFrameGold,
                "[BĂNG GHI ÂM — NHẬT KÝ GIÁO SƯ]\n\n\"Hôm nay thằng bé lại nhìn vào bức tranh mà không có bất kỳ phản ứng nào. Sau tai nạn của mẹ nó, tôi không thể để nó sống vô cảm như vậy được...\n\nNếu sáu cảm xúc cơ bản là chưa đủ, tôi cần một cảm xúc sâu sắc hơn: SỰ HỐI HẬN THỰC SỰ.\nĐối tượng #07 — chàng họa sĩ từng vẽ bằng bút chì — sẽ là mảnh ghép cuối cùng.\"");

            SpawnDocument(gameplayRoot, "Doc_04_OfficeDossier", "Hồ sơ Phân Công (#01 – #07)", "Đọc",
                new Vector3(5.95f, Floor1Y + 0.83f, -5.05f), matPaperNote,
                "DANH SÁCH ĐỐI TƯỢNG TRÍCH XUẤT LÕI GRAPHITE:\n\n• #01 — Joy (Niềm vui): Hoàn thành\n• #02 — Sadness (Nỗi buồn): Hoàn thành\n• #03 — Anger (Tức giận): Hoàn thành\n• #04 — Fear (Nỗi sợ): Hoàn thành\n• #05 — Disgust (Ghê tởm): Hoàn thành\n• #06 — Surprise (Ngạc nhiên): THẤT BẠI (Đột nhập Archive)\n• #07 — Remorse (Sự hối hận): ĐANG XỬ LÝ\n\nGhi chú: Tờ rơi 'XÓA KÝ ỨC – MIỄN PHÍ' đã mang lại nguồn đối tượng ổn định.");

            SpawnDocument(gameplayRoot, "Doc_05_AccidentFile", "Hồ sơ Tai Nạn của #07", "Đọc",
                new Vector3(-6.25f, Floor2Y + 0.87f, -3.55f), matPaperNote,
                "HỒ SƠ ĐỐI TƯỢNG #07 (HỌA SĨ):\n\nVụ tai nạn giao thông trong đêm mưa khiến bạn gái đối tượng qua đời. Kết luận điều tra xác định đối tượng KHÔNG phải nguyên nhân duy nhất, nhưng mặc cảm tội lỗi khiến anh ta tự nguyện ký đơn 'Xóa Ký Ức Miễn Phí'.\n\n[Ký ức đang trở lại...] Bạn không muốn quên cô ấy nữa. Bạn chọn giữ lại ký ức và thoát khỏi nơi này.");

            SpawnDocument(gameplayRoot, "Doc_06_SonSketchbook", "Hộp Bút Chì Cảm Xúc & Tranh Vẽ", "Xem",
                new Vector3(8.25f, Floor2Y + 0.79f, 2.25f), matPaperNote,
                "Trên bàn là sáu cây bút chì cảm xúc (#01 đến #06) xếp ngay ngắn bên cạnh một ô trống đề nhãn [#07 – REMORSE].\n\nXung quanh tường dán đầy những bức phác họa nguệch ngoạc về một người phụ nữ và một gia đình tan vỡ. Cậu bé cũng chỉ là nạn nhân của sự ám ảnh từ chính cha mình.\n\nBạn không thể cứu cậu ấy lúc này — hãy thoát ra và báo cảnh sát.");

            // --- 5 Stealth Hiding Spots (Closets / Wardrobes) ---
            SpawnHidingSpot(gameplayRoot, "Hide_F1_MainHall", "Tủ gỗ Đại Sảnh",
                new Vector3(-2.85f, Floor1Y, -5.85f), 90f, matClosetHide);
            SpawnHidingSpot(gameplayRoot, "Hide_F1_Library", "Tủ góc Thư Viện",
                new Vector3(4.15f, Floor1Y, 5.85f), 90f, matClosetHide);
            SpawnHidingSpot(gameplayRoot, "Hide_F2_MotherWardrobe", "Tủ quần áo Phòng Mẹ",
                new Vector3(-4.55f, Floor2Y, 6.42f), 180f, matClosetHide);
            SpawnHidingSpot(gameplayRoot, "Hide_F2_ProfCloset", "Tủ ẩn nấp Phòng Giáo Sư",
                new Vector3(-8.40f, Floor2Y, -1.65f), 90f, matClosetHide);
            SpawnHidingSpot(gameplayRoot, "Hide_F2_GalleryCabinet", "Tủ Hành Lang Tranh",
                new Vector3(-2.75f, Floor2Y, 1.35f), 0f, matClosetHide);

            // =========================================================
            // ISOLATED TEST PLAYER (Starts at Kitchen Workshop Hatch)
            // =========================================================
            BuildTestPlayer(root, new Vector3(-6.25f, 0.95f, 5.15f), 180f);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[MansionMapBuilder] Built 2-floor ProBuilder map cleanly at {ScenePath} without touching SampleScene!");
        }

        private static void BuildChairPB(string name, Transform parent, Vector3 floorPos, float yawDeg, Material mat)
        {
            var root = new GameObject(name).transform;
            root.SetParent(parent, false);
            root.position = floorPos;
            root.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var seat = BuildBoxPB("Seat", root, floorPos + Vector3.up * 0.24f, new Vector3(0.48f, 0.48f, 0.48f), mat, addCollider: true);
            seat.transform.localPosition = new Vector3(0f, 0.24f, 0f);
            seat.transform.localRotation = Quaternion.identity;

            var back = BuildBoxPB("Back", root, floorPos + Vector3.up * 0.70f, new Vector3(0.48f, 0.50f, 0.08f), mat, addCollider: false);
            back.transform.localPosition = new Vector3(0f, 0.70f, -0.20f);
            back.transform.localRotation = Quaternion.identity;
        }

        private static ProBuilderMesh BuildBoxPB(string name, Transform parent, Vector3 center, Vector3 size, Material mat, bool addCollider)
        {
            var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            pb.name = name;
            pb.transform.SetParent(parent, false);
            pb.transform.position = center;
            pb.ToMesh();
            pb.Refresh();
            var mr = pb.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            if (addCollider) pb.gameObject.AddComponent<BoxCollider>();
            return pb;
        }

        private static void BuildSlabPB(string name, Transform parent, float minX, float maxX, float minZ, float maxZ, float bottomY, float thick, Material mat)
        {
            Vector3 center = new Vector3((minX + maxX) * 0.5f, bottomY + thick * 0.5f, (minZ + maxZ) * 0.5f);
            Vector3 size = new Vector3(maxX - minX, thick, maxZ - minZ);
            BuildBoxPB(name, parent, center, size, mat, addCollider: true);
        }

        private static void BuildStaircasePB(string name, Transform parent, Vector3 center, Vector3 size, int steps, Material mat)
        {
            var pb = ShapeGenerator.GenerateStair(PivotLocation.Center, size, steps, true);
            pb.name = name;
            pb.transform.SetParent(parent, false);
            pb.transform.position = center + Vector3.up * (size.y * 0.5f);
            pb.ToMesh();
            pb.Refresh();
            var mr = pb.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;

            var ramp = new GameObject(name + "_SmoothCollider");
            ramp.transform.SetParent(parent, false);
            float diagLen = Mathf.Sqrt(size.y * size.y + size.z * size.z);
            float slopeDeg = Mathf.Atan2(size.y, size.z) * Mathf.Rad2Deg;
            ramp.transform.position = center + Vector3.up * (size.y * 0.5f - 0.04f);
            ramp.transform.rotation = Quaternion.Euler(-slopeDeg, 0f, 0f);
            var box = ramp.AddComponent<BoxCollider>();
            box.size = new Vector3(size.x, 0.14f, diagLen);
        }

        private static void BuildWallPB_X(
            string prefix, Transform wallParent, Transform doorParent,
            float minX, float maxX, float z, float floorY,
            Material matWall, Material matYellow, Material matRed,
            params DoorCut[] doors)
        {
            var sorted = new List<DoorCut>(doors);
            sorted.Sort((a, b) => a.CenterCoord.CompareTo(b.CenterCoord));

            float curX = minX;
            int idx = 0;
            foreach (var d in sorted)
            {
                float dLeft = Mathf.Clamp(d.CenterCoord - d.Width * 0.5f, minX, maxX);
                float dRight = Mathf.Clamp(d.CenterCoord + d.Width * 0.5f, minX, maxX);
                if (dLeft - curX > 0.05f)
                {
                    BuildBoxPB($"{prefix}_Seg{idx++}", wallParent,
                        new Vector3((curX + dLeft) * 0.5f, floorY + WallHeight * 0.5f, z),
                        new Vector3(dLeft - curX, WallHeight, WallThick), matWall, addCollider: true);
                }

                float headerH = WallHeight - DoorHeight;
                if (headerH > 0.05f)
                {
                    BuildBoxPB($"{prefix}_Lintel{idx++}", wallParent,
                        new Vector3((dLeft + dRight) * 0.5f, floorY + DoorHeight + headerH * 0.5f, z),
                        new Vector3(dRight - dLeft, headerH, WallThick), matWall, addCollider: true);
                }

                SpawnDoor(doorParent, d, new Vector3((dLeft + dRight) * 0.5f, floorY, z), true, matYellow, matRed);
                curX = dRight;
            }
            if (maxX - curX > 0.05f)
            {
                BuildBoxPB($"{prefix}_Seg{idx}", wallParent,
                    new Vector3((curX + maxX) * 0.5f, floorY + WallHeight * 0.5f, z),
                    new Vector3(maxX - curX, WallHeight, WallThick), matWall, addCollider: true);
            }
        }

        private static void BuildWallPB_Z(
            string prefix, Transform wallParent, Transform doorParent,
            float minZ, float maxZ, float x, float floorY,
            Material matWall, Material matYellow, Material matRed,
            params DoorCut[] doors)
        {
            var sorted = new List<DoorCut>(doors);
            sorted.Sort((a, b) => a.CenterCoord.CompareTo(b.CenterCoord));

            float curZ = minZ;
            int idx = 0;
            foreach (var d in sorted)
            {
                float dBot = Mathf.Clamp(d.CenterCoord - d.Width * 0.5f, minZ, maxZ);
                float dTop = Mathf.Clamp(d.CenterCoord + d.Width * 0.5f, minZ, maxZ);
                if (dBot - curZ > 0.05f)
                {
                    BuildBoxPB($"{prefix}_Seg{idx++}", wallParent,
                        new Vector3(x, floorY + WallHeight * 0.5f, (curZ + dBot) * 0.5f),
                        new Vector3(WallThick, WallHeight, dBot - curZ), matWall, addCollider: true);
                }

                float headerH = WallHeight - DoorHeight;
                if (headerH > 0.05f)
                {
                    BuildBoxPB($"{prefix}_Lintel{idx++}", wallParent,
                        new Vector3(x, floorY + DoorHeight + headerH * 0.5f, (dBot + dTop) * 0.5f),
                        new Vector3(WallThick, headerH, dTop - dBot), matWall, addCollider: true);
                }

                SpawnDoor(doorParent, d, new Vector3(x, floorY, (dBot + dTop) * 0.5f), false, matYellow, matRed);
                curZ = dTop;
            }
            if (maxZ - curZ > 0.05f)
            {
                BuildBoxPB($"{prefix}_Seg{idx}", wallParent,
                    new Vector3(x, floorY + WallHeight * 0.5f, (curZ + maxZ) * 0.5f),
                    new Vector3(WallThick, WallHeight, maxZ - curZ), matWall, addCollider: true);
            }
        }

        private static void SpawnDoor(Transform parent, DoorCut d, Vector3 centerFloor, bool alongX, Material matYellow, Material matRed)
        {
            var doorGo = new GameObject($"Door_{(d.Locked ? "RED_" : "YELLOW_")}{d.Label}");
            doorGo.transform.SetParent(parent, false);
            doorGo.transform.position = centerFloor;
            if (!alongX) doorGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

            float leafH = DoorHeight - 0.04f;
            Material leafMat = d.Locked ? matRed : matYellow;

            var hingeLeft = new GameObject("HingePivot").transform;
            hingeLeft.SetParent(doorGo.transform, false);
            hingeLeft.localPosition = new Vector3(-d.Width * 0.5f, 0f, 0f);

            Transform hingeRight = null;

            if (d.DoubleDoor)
            {
                float halfW = d.Width * 0.5f - 0.03f;
                var leafL = BuildBoxPB("DoorLeaf_Left_PB", hingeLeft, hingeLeft.TransformPoint(new Vector3(d.Width * 0.25f, leafH * 0.5f, 0f)),
                    new Vector3(halfW, leafH, 0.08f), leafMat, addCollider: true);
                leafL.transform.rotation = doorGo.transform.rotation;

                hingeRight = new GameObject("HingePivotRight").transform;
                hingeRight.SetParent(doorGo.transform, false);
                hingeRight.localPosition = new Vector3(d.Width * 0.5f, 0f, 0f);

                var leafR = BuildBoxPB("DoorLeaf_Right_PB", hingeRight, hingeRight.TransformPoint(new Vector3(-d.Width * 0.25f, leafH * 0.5f, 0f)),
                    new Vector3(halfW, leafH, 0.08f), leafMat, addCollider: true);
                leafR.transform.rotation = doorGo.transform.rotation;
            }
            else
            {
                float leafW = d.Width - 0.04f;
                var leaf = BuildBoxPB("DoorLeaf_PB", hingeLeft, hingeLeft.TransformPoint(new Vector3(d.Width * 0.5f, leafH * 0.5f, 0f)),
                    new Vector3(leafW, leafH, 0.08f), leafMat, addCollider: true);
                leaf.transform.rotation = doorGo.transform.rotation;
            }

            var comp = doorGo.AddComponent<MansionDoor>();
            comp.DoorLabel = d.Label;
            comp.IsLocked = d.Locked;
            comp.RequiredKeyId = d.KeyId ?? "";
            comp.RequiredKeyDisplayName = d.KeyDisplayName ?? "";
            comp.RequiresPower = d.RequiresPower;
            comp.IsEmergencyExit = d.IsEmergencyExit;
            comp.SwingAngleDeg = d.SwingAngleDeg;
            comp.HingePivot = hingeLeft;
            comp.HingePivotRight = hingeRight;
        }

        private static void SpawnKeyPickup(Transform parent, string goName, string keyId, string displayName, Vector3 worldPos, Material matKey, string toast)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            // Key bow + shaft silhouette
            var bow = BuildBoxPB("KeyBow", go.transform, worldPos + new Vector3(-0.06f, 0f, 0f), new Vector3(0.08f, 0.03f, 0.08f), matKey, addCollider: false);
            bow.transform.localPosition = new Vector3(-0.06f, 0f, 0f);
            var shaft = BuildBoxPB("KeyShaft", go.transform, worldPos + new Vector3(0.04f, 0f, 0f), new Vector3(0.14f, 0.025f, 0.03f), matKey, addCollider: false);
            shaft.transform.localPosition = new Vector3(0.04f, 0f, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.36f, 0.28f, 0.36f);
            col.isTrigger = true;

            var glow = go.AddComponent<Light>();
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.84f, 0.32f);
            glow.range = 1.6f;
            glow.intensity = 0.85f;

            var pickup = go.AddComponent<MansionPickupItem>();
            pickup.ItemId = keyId;
            pickup.DisplayName = displayName;
            pickup.PickupToast = toast;
        }

        private static void SpawnDocument(Transform parent, string goName, string title, string verb, Vector3 worldPos, Material matPaper, string bodyText)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;

            var sheet = BuildBoxPB("PaperSheet", go.transform, worldPos, new Vector3(0.28f, 0.02f, 0.36f), matPaper, addCollider: false);
            sheet.transform.localPosition = Vector3.zero;
            sheet.transform.localRotation = Quaternion.Euler(0f, 14f, 0f);

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.42f, 0.22f, 0.46f);
            col.isTrigger = true;

            var doc = go.AddComponent<MansionDocument>();
            doc.DocumentTitle = title;
            doc.InteractVerb = verb;
            doc.BodyText = bodyText;
        }

        private static void SpawnPowerSwitch(Transform parent, Vector3 wallPos, float yawDeg, Material matBox, Material matIndicatorRed)
        {
            var go = new GameObject("PowerSwitch_ResearchLab");
            go.transform.SetParent(parent, false);
            go.transform.position = wallPos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var panel = BuildBoxPB("BreakerBox", go.transform, wallPos, new Vector3(0.42f, 0.56f, 0.14f), matBox, addCollider: true);
            panel.transform.localPosition = Vector3.zero;
            panel.transform.localRotation = Quaternion.identity;

            var leverPivot = new GameObject("LeverPivot").transform;
            leverPivot.SetParent(go.transform, false);
            leverPivot.localPosition = new Vector3(0f, -0.02f, 0.08f);
            var lever = BuildBoxPB("LeverHandle", leverPivot, wallPos, new Vector3(0.06f, 0.22f, 0.06f), matIndicatorRed, addCollider: false);
            lever.transform.localPosition = new Vector3(0f, 0.10f, 0.05f);
            lever.transform.localRotation = Quaternion.identity;

            var lamp = BuildBoxPB("StatusLamp", go.transform, wallPos, new Vector3(0.10f, 0.10f, 0.08f), matIndicatorRed, addCollider: false);
            lamp.transform.localPosition = new Vector3(0f, 0.18f, 0.07f);
            lamp.transform.localRotation = Quaternion.identity;

            var lightGo = new GameObject("StatusLight");
            lightGo.transform.SetParent(go.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.18f, 0.20f);
            var pt = lightGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = new Color(0.98f, 0.22f, 0.20f);
            pt.range = 2.4f;
            pt.intensity = 1.4f;

            var col = go.AddComponent<BoxCollider>();
            col.size = new Vector3(0.65f, 0.75f, 0.45f);
            col.isTrigger = true;

            var sw = go.AddComponent<MansionPowerSwitch>();
            sw.LeverPivot = leverPivot;
            sw.IndicatorLight = pt;
            sw.IndicatorRenderer = lamp.GetComponent<MeshRenderer>();
        }

        private static void SpawnHidingSpot(Transform parent, string goName, string label, Vector3 floorPos, float yawDeg, Material matCloset)
        {
            var go = new GameObject(goName);
            go.transform.SetParent(parent, false);
            go.transform.position = floorPos;
            go.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            // Hollow-feel wardrobe shell (back, left, right, top) with front peek slit
            var back = BuildBoxPB("Back", go.transform, floorPos, new Vector3(0.95f, 2.15f, 0.08f), matCloset, addCollider: true);
            back.transform.localPosition = new Vector3(0f, 1.075f, -0.38f);
            back.transform.localRotation = Quaternion.identity;

            var left = BuildBoxPB("SideL", go.transform, floorPos, new Vector3(0.08f, 2.15f, 0.80f), matCloset, addCollider: true);
            left.transform.localPosition = new Vector3(-0.44f, 1.075f, 0f);
            left.transform.localRotation = Quaternion.identity;

            var right = BuildBoxPB("SideR", go.transform, floorPos, new Vector3(0.08f, 2.15f, 0.80f), matCloset, addCollider: true);
            right.transform.localPosition = new Vector3(0.44f, 1.075f, 0f);
            right.transform.localRotation = Quaternion.identity;

            var top = BuildBoxPB("Top", go.transform, floorPos, new Vector3(0.95f, 0.08f, 0.80f), matCloset, addCollider: false);
            top.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            top.transform.localRotation = Quaternion.identity;

            // Front slatted doors leaving narrow center slit to peek out
            var doorL = BuildBoxPB("DoorL", go.transform, floorPos, new Vector3(0.36f, 2.10f, 0.06f), matCloset, addCollider: true);
            doorL.transform.localPosition = new Vector3(-0.24f, 1.05f, 0.38f);
            doorL.transform.localRotation = Quaternion.identity;

            var doorR = BuildBoxPB("DoorR", go.transform, floorPos, new Vector3(0.36f, 2.10f, 0.06f), matCloset, addCollider: true);
            doorR.transform.localPosition = new Vector3(0.24f, 1.05f, 0.38f);
            doorR.transform.localRotation = Quaternion.identity;

            var hidePt = new GameObject("HidePoint").transform;
            hidePt.SetParent(go.transform, false);
            hidePt.localPosition = new Vector3(0f, 0.95f, 0.02f);
            hidePt.localRotation = Quaternion.identity;

            var exitPt = new GameObject("ExitPoint").transform;
            exitPt.SetParent(go.transform, false);
            exitPt.localPosition = new Vector3(0f, 0.95f, 1.05f);
            exitPt.localRotation = Quaternion.identity;

            var col = go.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, 1.05f, 0.42f);
            col.size = new Vector3(0.95f, 2.10f, 0.35f);
            col.isTrigger = true;

            var spot = go.AddComponent<MansionHidingSpot>();
            spot.SpotLabel = label;
            spot.HidePoint = hidePt;
            spot.ExitPoint = exitPt;
        }

        private static void AddZoneAndLabel(
            Transform zonesParent, Transform lightsParent,
            string title, int floor, MansionZoneKind kind,
            float minX, float maxX, float minZ, float maxZ, float floorY,
            Color lightCol, float intensity)
        {
            Vector3 ctr = new Vector3((minX + maxX) * 0.5f, floorY, (minZ + maxZ) * 0.5f);
            Vector3 size = new Vector3(maxX - minX - 0.25f, 2.8f, maxZ - minZ - 0.25f);

            var zGo = new GameObject($"Zone_F{floor}_{title}");
            zGo.transform.SetParent(zonesParent, false);
            zGo.transform.position = ctr + Vector3.up * 1.4f;
            var box = zGo.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = size;
            var zt = zGo.AddComponent<MansionZoneTrigger>();
            zt.RoomTitle = title;
            zt.FloorNumber = floor;
            zt.ZoneKind = kind;

            // Floor-painted stencil label (sits cleanly 1.5cm above floor surface so it never floats on ceilings!)
            var lblGo = new GameObject("FloorLabel");
            lblGo.transform.SetParent(zGo.transform, false);
            lblGo.transform.position = ctr + Vector3.up * 0.015f;
            lblGo.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            var tm = lblGo.AddComponent<TextMesh>();
            tm.text = title.ToUpper();
            tm.characterSize = 0.065f;
            tm.fontSize = 36;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = kind == MansionZoneKind.SafeRoom
                ? new Color(0.68f, 0.98f, 0.74f, 0.85f)
                : (kind == MansionZoneKind.DangerZone ? new Color(0.98f, 0.56f, 0.52f, 0.85f) : new Color(0.92f, 0.90f, 0.84f, 0.70f));

            var lGo = new GameObject($"Light_F{floor}_{title}");
            lGo.transform.SetParent(lightsParent, false);
            lGo.transform.position = ctr + Vector3.up * 2.85f;
            var lt = lGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = lightCol;
            lt.range = Mathf.Max(maxX - minX, maxZ - minZ) * 1.45f;
            lt.intensity = intensity;
        }

        private static void BuildTestPlayer(Transform root, Vector3 spawnPos, float yawDeg)
        {
            var pGo = new GameObject("MansionTestPlayer");
            pGo.transform.SetParent(root, false);
            pGo.transform.position = spawnPos;
            pGo.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var cc = pGo.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.radius = 0.32f;
            cc.stepOffset = 0.42f;
            cc.slopeLimit = 50f;
            cc.center = Vector3.zero;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(pGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 72f;
            cam.nearClipPlane = 0.05f;
            cam.backgroundColor = new Color(0.04f, 0.05f, 0.06f);
            camGo.AddComponent<AudioListener>();

            // Flashlight SpotLight attached to Main Camera ([F] to toggle)
            var flashGo = new GameObject("PlayerFlashlight");
            flashGo.transform.SetParent(camGo.transform, false);
            flashGo.transform.localPosition = new Vector3(0.14f, -0.10f, 0.12f);
            flashGo.transform.localRotation = Quaternion.identity;
            var flash = flashGo.AddComponent<Light>();
            flash.type = LightType.Spot;
            flash.spotAngle = 54f;
            flash.innerSpotAngle = 24f;
            flash.range = 16f;
            flash.intensity = 4.2f;
            flash.color = new Color(1.0f, 0.95f, 0.84f);
            flash.shadows = LightShadows.Soft;
            flash.enabled = false;

            var tp = pGo.AddComponent<MansionTestPlayer>();
            tp.CameraTransform = camGo.transform;
            tp.Flashlight = flash;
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
