using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using ThePencilRoom;
using ThePencilRoom.UI;

namespace ThePencilRoom.Editor
{
    public static partial class PencilRoomBuilder
    {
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
