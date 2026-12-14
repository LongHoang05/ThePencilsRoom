using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Transforms the 40m x 30m 2-floor MansionMap.unity into an authentic 1950s Horror Mansion:
    /// - Procedural 512x512 1950s PBR textures: Two-tone Wood Wainscoting + Striped Vintage Wallpaper,
    ///   Herringbone Dark Wood Parquet, 1950s Kitchen/Washroom Checkered Mint-Cream Tile, Institutional Linoleum,
    ///   Burgundy-Gold Woven Carpet Runner, 6-Panel Wood Doors, Aged Coffered Plaster Ceiling.
    /// - 1950s Architectural Details: Grand Foyer Brass Chandelier, Warm Tungsten Wall Sconces (with flicker),
    ///   Deep Moonlight Mullion Windows with heavy curtains, Staircase Red Carpet Runner, Banker's Green Lamps,
    ///   Grandfather Clock, Tube Radio, and existing project vintage .glb props (Tape Recorder, Archive Drawers,
    ///   Linh Paintings, Iron Dorm Beds, Inspect Lamps, Old Books).
    /// - URP Global Volume Post-Processing (Film Grain, ACES Tonemapping, Sepia-shifted Desaturation, Vignette, Bloom)
    ///   + enables renderPostProcessing on MansionTestPlayer's Main Camera.
    /// Isolated to MansionMap.unity — never touches SampleScene.unity.
    /// </summary>
    public static class Mansion1950sStyleBuilder
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string TexDir = "Assets/Art/Mansion/Textures1950s";
        private const string PostProfilePath = "Assets/Art/Mansion/Mansion50sPostProfile.asset";

        private const float Floor1Y = 0.0f;
        private const float Floor2Y = 4.2f;

        [MenuItem("Tools/The Pencil Room/Apply 1950s Horror Style to MansionMap")]
        public static void Apply1950sStyleToMansionMap()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            EnsureDir("Assets/Art/Mansion");
            EnsureDir(TexDir);

            // 1. Generate all 1950s 512x512 PNG textures
            var texWallWainscot = CreateAndLoadTexture("T_50s_WallWainscot.png", GenerateWallWainscotTex(512, 512), repeatV: false);
            var texWallUpper    = CreateAndLoadTexture("T_50s_WallpaperUpper.png", GenerateUpperWallpaperTex(512, 512), repeatV: true);
            var texWoodParquet  = CreateAndLoadTexture("T_50s_WoodParquet.png", GenerateHerringboneWoodTex(512, 512), repeatV: true);
            var texCheckerTile  = CreateAndLoadTexture("T_50s_CheckerTile.png", GenerateCheckerTileTex(512, 512), repeatV: true);
            var texLinoleum     = CreateAndLoadTexture("T_50s_Linoleum.png", GenerateLinoleumTex(512, 512), repeatV: true);
            var texCarpet       = CreateAndLoadTexture("T_50s_CarpetRunner.png", GenerateCarpetRunnerTex(512, 512), repeatV: true);
            var texCeiling      = CreateAndLoadTexture("T_50s_CeilingPlaster.png", GenerateCeilingPlasterTex(512, 512), repeatV: true);
            var texPanelDoor    = CreateAndLoadTexture("T_50s_PanelDoor.png", GeneratePanelDoorTex(512, 512), repeatV: false);

            // 2. Upgrade Mansion URP Materials with authentic 1950s PBR settings & exact UV scaling
            // Wall UV vertical span is -1.45..+2.45 (3.90m tall): scaleY = 1/3.90, offsetY = 1.45/3.90 -> wainscoting sits 0..1.1m!
            var matWall       = ConfigureMat("Assets/Art/Mansion/M_Mansion_Wall.mat", Color.white, 0.16f, 0.0f, texWallWainscot, new Vector2(0.32f, 1f / 3.90f), new Vector2(0f, 1.45f / 3.90f));
            var matWallUpper  = ConfigureMat("Assets/Art/Mansion/M_Mansion_WallUpper.mat", Color.white, 0.12f, 0.0f, texWallUpper, new Vector2(0.32f, 0.36f), Vector2.zero);
            var matOuterWall  = ConfigureMat("Assets/Art/Mansion/M_Mansion_OuterWall.mat", new Color(0.86f, 0.84f, 0.80f), 0.15f, 0.0f, texWallWainscot, new Vector2(0.28f, 1f / 4.05f), new Vector2(0f, 1.52f / 4.05f));
            var matFloorWood  = ConfigureMat("Assets/Art/Mansion/M_Mansion_Wood.mat", Color.white, 0.34f, 0.04f, texWoodParquet, new Vector2(0.45f, 0.45f), Vector2.zero);
            var matFloorHall  = ConfigureMat("Assets/Art/Mansion/M_Mansion_Hall.mat", new Color(0.82f, 0.78f, 0.74f), 0.30f, 0.04f, texWoodParquet, new Vector2(0.42f, 0.42f), Vector2.zero);
            var matFloorStone = ConfigureMat("Assets/Art/Mansion/M_Mansion_Floor.mat", Color.white, 0.36f, 0.05f, texCheckerTile, new Vector2(0.55f, 0.55f), Vector2.zero);
            var matSafeGreen  = ConfigureMat("Assets/Art/Mansion/M_Mansion_SafeGreen.mat", new Color(0.68f, 0.90f, 0.74f), 0.38f, 0.04f, texCheckerTile, new Vector2(0.60f, 0.60f), Vector2.zero);
            var matDangerRed  = ConfigureMat("Assets/Art/Mansion/M_Mansion_DangerRed.mat", new Color(0.76f, 0.36f, 0.36f), 0.28f, 0.05f, texLinoleum, new Vector2(0.50f, 0.50f), Vector2.zero);
            var matCeiling    = ConfigureMat("Assets/Art/Mansion/M_Mansion_Ceiling.mat", new Color(0.82f, 0.80f, 0.76f), 0.08f, 0.0f, texCeiling, new Vector2(0.35f, 0.35f), Vector2.zero);
            var matCarpet     = ConfigureMat("Assets/Art/Mansion/M_Mansion_CarpetRed.mat", Color.white, 0.10f, 0.0f, texCarpet, new Vector2(1.0f, 0.45f), Vector2.zero);
            var matDoorYellow = ConfigureMat("Assets/Art/Mansion/M_Mansion_DoorUnlocked.mat", new Color(0.86f, 0.72f, 0.54f), 0.28f, 0.05f, texPanelDoor, new Vector2(0.72f, 0.41f), new Vector2(0.14f, 0.29f));
            var matDoorRed    = ConfigureMat("Assets/Art/Mansion/M_Mansion_DoorLocked.mat", new Color(0.76f, 0.24f, 0.22f), 0.30f, 0.08f, texPanelDoor, new Vector2(0.72f, 0.41f), new Vector2(0.14f, 0.29f));
            var matBrass      = ConfigureMat("Assets/Art/Mansion/M_Mansion_50sBrass.mat", new Color(0.78f, 0.62f, 0.28f), 0.68f, 0.86f, null, Vector2.one, Vector2.zero);
            var matBulbWarm   = CreateEmissiveMat("Assets/Art/Mansion/M_Mansion_50sBulbWarm.mat", new Color(1.0f, 0.86f, 0.56f), new Color(1.0f, 0.72f, 0.32f) * 3.2f);
            var matMoonGlass  = CreateEmissiveMat("Assets/Art/Mansion/M_Mansion_50sMoonGlass.mat", new Color(0.42f, 0.58f, 0.82f), new Color(0.38f, 0.58f, 0.88f) * 1.65f);
            var matBankerGreen = CreateEmissiveMat("Assets/Art/Mansion/M_Mansion_50sBankerGreen.mat", new Color(0.12f, 0.48f, 0.22f), new Color(0.18f, 0.65f, 0.28f) * 1.1f);
            var matCurtain    = ConfigureMat("Assets/Art/Mansion/M_Mansion_50sCurtain.mat", new Color(0.24f, 0.11f, 0.12f), 0.08f, 0.0f, null, Vector2.one, Vector2.zero);
            var matDarkWood   = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Mansion/M_Mansion_PropDark.mat");

            // 3. Assign Upper-Wallpaper material to all doorway Lintels so wood wainscoting never floats above doors!
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>())
            {
                if (mr == null) continue;
                if (mr.gameObject.name.Contains("_Lintel"))
                    mr.sharedMaterial = matWallUpper;
            }

            // 4. Retune existing room lighting for authentic moody 1950s tungsten contrast
            Retune1950sRoomLighting();

            // 5. Build / replace dedicated 1950s Architecture & Vintage Props group cleanly
            var root = GameObject.Find("MansionMap_Root")?.transform;
            var existing50s = GameObject.Find("Mansion_1950s_Decor");
            if (existing50s != null) Object.DestroyImmediate(existing50s);

            var decorRoot = new GameObject("Mansion_1950s_Decor").transform;
            if (root != null) decorRoot.SetParent(root, false);

            // A) Grand Foyer Brass Chandelier (6 glowing tungsten bulbs + warm centerpiece pool)
            BuildChandelier(decorRoot, "Chandelier_GrandFoyer", new Vector3(0f, Floor1Y + 3.85f, -9.2f), matBrass, matBulbWarm, intensity: 4.5f, range: 16f);
            BuildChandelier(decorRoot, "Chandelier_Floor2Gallery", new Vector3(0f, Floor2Y + 3.85f, -9.5f), matBrass, matBulbWarm, intensity: 3.6f, range: 15f);

            // B) Warm 1950s Brass Wall Sconces along Loop Corridors (with eerie flickering on 3 key sconces!)
            var sconceSpots = new (string name, Vector3 pos, float yaw, bool flicker)[]
            {
                ("Sconce_F1_WestCorrN",  new Vector3(-10.84f, Floor1Y + 2.35f,  3.2f),  90f, false),
                ("Sconce_F1_WestCorrS",  new Vector3(-10.84f, Floor1Y + 2.35f, -3.0f),  90f, true),
                ("Sconce_F1_EastCorrN",  new Vector3( 10.84f, Floor1Y + 2.35f,  3.2f), -90f, false),
                ("Sconce_F1_EastCorrS",  new Vector3( 10.84f, Floor1Y + 2.35f, -3.5f), -90f, true),
                ("Sconce_F1_NorthCorrW", new Vector3( -4.2f,  Floor1Y + 2.35f,  7.34f), 180f, false),
                ("Sconce_F1_NorthCorrE", new Vector3(  5.2f,  Floor1Y + 2.35f,  7.34f), 180f, false),
                ("Sconce_F2_WestCorr",   new Vector3(-10.84f, Floor2Y + 2.35f,  2.8f),  90f, true),
                ("Sconce_F2_EastCorr",   new Vector3( 10.84f, Floor2Y + 2.35f,  2.8f), -90f, false),
                ("Sconce_F2_Gallery",    new Vector3(  6.2f,  Floor2Y + 2.35f, 13.84f), 180f, false),
            };
            foreach (var sc in sconceSpots)
                BuildWallSconce(decorRoot, sc.name, sc.pos, sc.yaw, matBrass, matBulbWarm, sc.flicker);

            // C) Tall 1950s Mullion Windows with heavy burgundy curtains & cold blue moonlight beams!
            BuildMoonlightWindow(decorRoot, "Window_F1_FoyerSouthW",  new Vector3(-5.2f, Floor1Y + 2.05f, -13.94f),   0f, matDarkWood, matMoonGlass, matCurtain);
            BuildMoonlightWindow(decorRoot, "Window_F1_FoyerSouthE",  new Vector3( 5.2f, Floor1Y + 2.05f, -13.94f),   0f, matDarkWood, matMoonGlass, matCurtain);
            BuildMoonlightWindow(decorRoot, "Window_F1_DiningWest",   new Vector3(-18.94f, Floor1Y + 2.05f, 0.5f),   90f, matDarkWood, matMoonGlass, matCurtain);
            BuildMoonlightWindow(decorRoot, "Window_F1_LibraryEast",  new Vector3( 18.94f, Floor1Y + 2.05f, 8.0f),  -90f, matDarkWood, matMoonGlass, matCurtain);
            BuildMoonlightWindow(decorRoot, "Window_F2_BalconySouthW",new Vector3(-5.2f, Floor2Y + 2.05f, -13.94f),   0f, matDarkWood, matMoonGlass, matCurtain);
            BuildMoonlightWindow(decorRoot, "Window_F2_BalconySouthE",new Vector3( 5.2f, Floor2Y + 2.05f, -13.94f),   0f, matDarkWood, matMoonGlass, matCurtain);
            BuildMoonlightWindow(decorRoot, "Window_F2_DoctorWest",   new Vector3(-18.94f, Floor2Y + 2.05f, -9.0f),  90f, matDarkWood, matMoonGlass, matCurtain);
            BuildMoonlightWindow(decorRoot, "Window_F2_LabEast",      new Vector3( 18.94f, Floor2Y + 2.05f, -9.0f), -90f, matDarkWood, matMoonGlass, matCurtain);

            // D) Classic 1950s Banker's Green-Shade Desk Lamps, Vintage Tube Radio & Grandfather Clock Dial
            BuildBankersLamp(decorRoot, "Lamp_50s_Library",    new Vector3( 14.2f, Floor1Y + 0.90f,  8.2f), matBrass, matBankerGreen);
            BuildBankersLamp(decorRoot, "Lamp_50s_DoctorDesk", new Vector3(-14.6f, Floor2Y + 0.92f, -9.0f), matBrass, matBankerGreen);
            BuildBankersLamp(decorRoot, "Lamp_50s_Control",    new Vector3( 14.6f, Floor1Y + 0.92f,-10.3f), matBrass, matBankerGreen);
            BuildVintageRadio(decorRoot, "Radio_50s_Dining",   new Vector3(-15.0f, Floor1Y + 0.88f, -1.3f), matDarkWood, matBrass, matBulbWarm);
            BuildClockDial(decorRoot, "ClockDial_50s",         new Vector3( 18.02f, Floor1Y + 2.05f, -0.4f), matBrass, matBulbWarm);

            // E) Authentic Project Vintage .glb Props (Tape Recorders, Steel Archive Drawers, Oil Paintings, Old Books, Iron Beds)
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Lore_TapeRecorder.glb",  "Prop50s_TapeRec_Control",   new Vector3( 16.0f, Floor1Y + 0.92f, -10.4f), 0.42f, 25f);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Lore_TapeRecorder.glb",  "Prop50s_TapeRec_Lab",       new Vector3( 14.4f, Floor2Y + 0.92f,  -8.7f), 0.42f, -20f);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Archive_Drawer.glb",     "Prop50s_FileCab_Archive1",  new Vector3(  8.2f, Floor1Y,         13.2f), 1.25f, 180f, addCollider: true);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Archive_Drawer.glb",     "Prop50s_FileCab_Archive2",  new Vector3(  9.4f, Floor1Y,         13.2f), 1.25f, 180f, addCollider: true);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Archive_Drawer.glb",     "Prop50s_FileCab_Lab",       new Vector3( 12.2f, Floor2Y,        -13.1f), 1.25f, 0f, addCollider: true);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Lore_OldInspectBook.glb","Prop50s_Book_Library",      new Vector3( 15.5f, Floor1Y + 0.90f,   7.8f), 0.36f, 12f);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Lore_OldInspectBook.glb","Prop50s_Book_Doctor",       new Vector3(-15.7f, Floor2Y + 0.92f,  -9.4f), 0.36f, -18f);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Linh_Painting.glb",      "Prop50s_Painting_Foyer",    new Vector3(  0.0f, Floor1Y + 2.35f,   3.84f), 1.45f, 180f);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Inspect_Lamp.glb",       "Prop50s_Lamp_Lab",          new Vector3( 16.2f, Floor2Y + 0.92f,  -8.9f), 0.45f, 45f);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Dorm_Nightstand.glb",    "Prop50s_Nightstand_Mother", new Vector3(-18.2f, Floor2Y,           9.8f), 0.80f, 90f, addCollider: true);
            SpawnVintageGlb(decorRoot, "Assets/Art/Models/SM_Dorm_Nightstand.glb",    "Prop50s_Nightstand_Son",    new Vector3( 18.2f, Floor2Y,           9.8f), 0.80f, -90f, addCollider: true);

            // 6. Setup 1950s URP Global Post-Processing Volume (Film Grain, ACES, Sepia Desat, Vignette, Bloom)
            BuildOrUpdate1950sPostVolume(decorRoot);

            // 7. Enable renderPostProcessing on MansionTestPlayer's Main Camera!
            var player = Object.FindAnyObjectByType<MansionTestPlayer>();
            if (player != null && player.CameraTransform != null)
            {
                var cam = player.CameraTransform.GetComponent<Camera>();
                if (cam != null)
                {
                    var ucd = cam.GetComponent<UniversalAdditionalCameraData>();
                    if (ucd == null) ucd = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
                    ucd.renderPostProcessing = true;
                    EditorUtility.SetDirty(ucd);
                }
            }

            // 8. Re-bake NavMeshSurface cleanly around any new filing cabinets/nightstands!
            var navSurface = Object.FindAnyObjectByType<NavMeshSurface>();
            if (navSurface != null)
                navSurface.BuildNavMesh();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("[Mansion1950sStyleBuilder] Applied 1950s Horror Mansion styling (wainscoting wallpaper, parquet/checker floors, chandelier, sconces, moonlight windows, vintage props, URP Film Grain Volume) cleanly to MansionMap.unity!");
        }

        private static void Retune1950sRoomLighting()
        {
            // Darker moody ambient so flashlight [F] and warm tungsten pools shine dramatically without crushing visibility
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.13f, 0.135f, 0.15f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.045f, 0.05f, 0.065f);
            RenderSettings.fogDensity = 0.020f;

            var sun = GameObject.Find("Mansion_DirectionalFill")?.GetComponent<Light>();
            if (sun != null)
            {
                sun.intensity = 0.16f;
                sun.color = new Color(0.58f, 0.68f, 0.85f);
            }

            // Soften ceiling lights to warm 1950s dim tungsten so corners hold suspenseful shadows
            var lights = Object.FindObjectsByType<Light>();
            foreach (var lt in lights)
            {
                if (lt == null || lt.type != LightType.Point) continue;
                string n = lt.gameObject.name;
                if (!n.StartsWith("Light_F")) continue;

                if (n.Contains("Thí Nghiệm") || n.Contains("Giáo Sư"))
                {
                    lt.color = new Color(0.95f, 0.34f, 0.24f);
                    lt.intensity = 2.0f;
                }
                else if (n.Contains("An Toàn"))
                {
                    lt.color = new Color(0.58f, 0.90f, 0.66f);
                    lt.intensity = 2.1f;
                }
                else
                {
                    lt.color = new Color(1.0f, 0.78f, 0.48f); // warm 1950s incandescent tungsten
                    lt.intensity = Mathf.Min(lt.intensity, 1.9f);
                }
            }
        }

        private static void BuildOrUpdate1950sPostVolume(Transform parent)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PostProfilePath);
            }

            // ACES Tonemapping
            if (!profile.TryGet<Tonemapping>(out var tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.overrideState = true;
            tone.mode.value = TonemappingMode.ACES;

            // 1950s Film Grain
            if (!profile.TryGet<FilmGrain>(out var grain)) grain = profile.Add<FilmGrain>(true);
            grain.type.overrideState = true;
            grain.type.value = FilmGrainLookup.Medium1;
            grain.intensity.overrideState = true;
            grain.intensity.value = 0.26f;
            grain.response.overrideState = true;
            grain.response.value = 0.75f;

            // Vintage Sepia-shifted Color Grading (subtle desaturation + balanced horror exposure)
            if (!profile.TryGet<ColorAdjustments>(out var col)) col = profile.Add<ColorAdjustments>(true);
            col.postExposure.overrideState = true;
            col.postExposure.value = 0.38f;
            col.contrast.overrideState = true;
            col.contrast.value = 14f;
            col.saturation.overrideState = true;
            col.saturation.value = -18f;
            col.colorFilter.overrideState = true;
            col.colorFilter.value = new Color(1.0f, 0.96f, 0.89f);

            // Soft Bloom for warm bulbs & moonlight windows
            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 0.95f;
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.36f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.65f;

            // Subtle horror Vignette
            if (!profile.TryGet<Vignette>(out var vig)) vig = profile.Add<Vignette>(true);
            vig.color.overrideState = true;
            vig.color.value = new Color(0.03f, 0.025f, 0.02f);
            vig.intensity.overrideState = true;
            vig.intensity.value = 0.32f;
            vig.smoothness.overrideState = true;
            vig.smoothness.value = 0.44f;

            EditorUtility.SetDirty(profile);

            var volGo = new GameObject("GlobalVolume_1950sPost");
            volGo.transform.SetParent(parent, false);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        // =========================================================================
        // 1950s ARCHITECTURAL DETAILS & VINTAGE PROPS
        // =========================================================================
        private static void BuildChandelier(Transform parent, string name, Vector3 ceilingPos, Material matBrass, Material matBulb, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = ceilingPos;

            // Central brass chain/rod
            MakeBoxNoCol("Stem", go.transform, new Vector3(0f, -0.45f, 0f), new Vector3(0.06f, 0.90f, 0.06f), matBrass);
            MakeBoxNoCol("Hub", go.transform, new Vector3(0f, -0.92f, 0f), new Vector3(0.24f, 0.14f, 0.24f), matBrass);

            // 6 radiating arms with glowing tungsten candle bulbs
            for (int i = 0; i < 6; i++)
            {
                float ang = i * 60f * Mathf.Deg2Rad;
                Vector3 dir = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                var arm = MakeBoxNoCol($"Arm_{i}", go.transform, dir * 0.38f + Vector3.up * -0.90f, new Vector3(0.04f, 0.04f, 0.72f), matBrass);
                arm.transform.localRotation = Quaternion.Euler(0f, -i * 60f + 90f, 0f);
                MakeBoxNoCol($"Bulb_{i}", go.transform, dir * 0.72f + Vector3.up * -0.78f, new Vector3(0.09f, 0.16f, 0.09f), matBulb);
            }

            var ltGo = new GameObject("ChandelierLight");
            ltGo.transform.SetParent(go.transform, false);
            ltGo.transform.localPosition = new Vector3(0f, -1.05f, 0f);
            var lt = ltGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1.0f, 0.76f, 0.42f);
            lt.intensity = intensity;
            lt.range = range;
            lt.shadows = LightShadows.Soft;
        }

        private static void BuildWallSconce(Transform parent, string name, Vector3 pos, float yaw, Material matBrass, Material matBulb, bool flicker)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            MakeBoxNoCol("Backplate", go.transform, new Vector3(0f, 0f, 0.03f), new Vector3(0.14f, 0.28f, 0.05f), matBrass);
            MakeBoxNoCol("Arm",       go.transform, new Vector3(0f, -0.04f, 0.14f), new Vector3(0.04f, 0.04f, 0.20f), matBrass);
            MakeBoxNoCol("Globe",     go.transform, new Vector3(0f, 0.06f, 0.22f), new Vector3(0.14f, 0.18f, 0.14f), matBulb);

            var ltGo = new GameObject("SconceLight");
            ltGo.transform.SetParent(go.transform, false);
            ltGo.transform.localPosition = new Vector3(0f, 0.08f, 0.34f);
            var lt = ltGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(1.0f, 0.74f, 0.40f);
            lt.intensity = 2.4f;
            lt.range = 8.5f;

            if (flicker)
            {
                var fl = ltGo.AddComponent<MansionFlickerLight>();
                fl.FlickerAmplitude = 0.24f;
                fl.FlickerSpeed = 8.5f;
                fl.OccasionalDipChance = 0.12f;
            }
        }

        private static void BuildMoonlightWindow(Transform parent, string name, Vector3 pos, float yaw, Material matFrame, Material matGlass, Material matCurtain)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            // Glowing frosted moonlight glass pane
            MakeBoxNoCol("GlassPane", go.transform, new Vector3(0f, 0f, 0.02f), new Vector3(1.85f, 2.35f, 0.03f), matGlass);
            // Wood perimeter frame + classic 1950s 6-pane cross mullions
            MakeBoxNoCol("FrameTop",    go.transform, new Vector3(0f,  1.20f, 0.06f), new Vector3(2.05f, 0.12f, 0.12f), matFrame);
            MakeBoxNoCol("FrameBot",    go.transform, new Vector3(0f, -1.20f, 0.08f), new Vector3(2.12f, 0.12f, 0.16f), matFrame);
            MakeBoxNoCol("FrameL",      go.transform, new Vector3(-0.96f, 0f, 0.06f), new Vector3(0.10f, 2.40f, 0.12f), matFrame);
            MakeBoxNoCol("FrameR",      go.transform, new Vector3( 0.96f, 0f, 0.06f), new Vector3(0.10f, 2.40f, 0.12f), matFrame);
            MakeBoxNoCol("MullionV",    go.transform, new Vector3(0f, 0f, 0.05f),     new Vector3(0.05f, 2.35f, 0.06f), matFrame);
            MakeBoxNoCol("MullionH1",   go.transform, new Vector3(0f,  0.40f, 0.05f), new Vector3(1.85f, 0.05f, 0.06f), matFrame);
            MakeBoxNoCol("MullionH2",   go.transform, new Vector3(0f, -0.40f, 0.05f), new Vector3(1.85f, 0.05f, 0.06f), matFrame);
            // Heavy burgundy curtains flanking both sides
            MakeBoxNoCol("CurtainRod",  go.transform, new Vector3(0f, 1.34f, 0.14f),  new Vector3(2.65f, 0.05f, 0.05f), matFrame);
            MakeBoxNoCol("CurtainL",    go.transform, new Vector3(-1.12f, -0.10f, 0.14f), new Vector3(0.36f, 2.85f, 0.14f), matCurtain);
            MakeBoxNoCol("CurtainR",    go.transform, new Vector3( 1.12f, -0.10f, 0.14f), new Vector3(0.36f, 2.85f, 0.14f), matCurtain);

            // Cold blue moonlight spilling inward onto the mansion floor
            var ltGo = new GameObject("MoonlightSpill");
            ltGo.transform.SetParent(go.transform, false);
            ltGo.transform.localPosition = new Vector3(0f, 0.25f, 0.45f);
            ltGo.transform.localRotation = Quaternion.Euler(28f, 0f, 0f);
            var lt = ltGo.AddComponent<Light>();
            lt.type = LightType.Spot;
            lt.spotAngle = 72f;
            lt.innerSpotAngle = 32f;
            lt.range = 10.5f;
            lt.intensity = 3.2f;
            lt.color = new Color(0.48f, 0.66f, 0.94f);
        }

        private static void BuildBankersLamp(Transform parent, string name, Vector3 basePos, Material matBrass, Material matGreenShade)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;

            MakeBoxNoCol("Base",  go.transform, new Vector3(0f, 0.02f, 0f), new Vector3(0.18f, 0.04f, 0.18f), matBrass);
            MakeBoxNoCol("Stem",  go.transform, new Vector3(0f, 0.19f, 0f), new Vector3(0.035f, 0.30f, 0.035f), matBrass);
            MakeBoxNoCol("Shade", go.transform, new Vector3(0f, 0.35f, 0f), new Vector3(0.28f, 0.11f, 0.16f), matGreenShade);

            var ltGo = new GameObject("BankerLight");
            ltGo.transform.SetParent(go.transform, false);
            ltGo.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            var lt = ltGo.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.color = new Color(0.86f, 0.96f, 0.68f);
            lt.intensity = 1.6f;
            lt.range = 4.2f;
        }

        private static void BuildVintageRadio(Transform parent, string name, Vector3 basePos, Material matWood, Material matBrass, Material matDial)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = basePos;

            MakeBoxNoCol("Cabinet", go.transform, new Vector3(0f, 0.16f, 0f), new Vector3(0.42f, 0.32f, 0.24f), matWood);
            MakeBoxNoCol("SpeakerGrille", go.transform, new Vector3(-0.07f, 0.17f, 0.125f), new Vector3(0.18f, 0.18f, 0.02f), matBrass);
            MakeBoxNoCol("TunerDial", go.transform, new Vector3(0.11f, 0.20f, 0.125f), new Vector3(0.12f, 0.06f, 0.02f), matDial);
            MakeBoxNoCol("Knob1", go.transform, new Vector3(0.08f, 0.10f, 0.13f), new Vector3(0.04f, 0.04f, 0.03f), matBrass);
            MakeBoxNoCol("Knob2", go.transform, new Vector3(0.14f, 0.10f, 0.13f), new Vector3(0.04f, 0.04f, 0.03f), matBrass);
        }

        private static void BuildClockDial(Transform parent, string name, Vector3 pos, Material matBrass, Material matFace)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            MakeBoxNoCol("DialFace", go.transform, Vector3.zero, new Vector3(0.04f, 0.42f, 0.42f), matFace);
            MakeBoxNoCol("Pendulum", go.transform, new Vector3(0f, -0.78f, 0f), new Vector3(0.03f, 0.72f, 0.14f), matBrass);
        }

        private static void SpawnVintageGlb(Transform parent, string assetPath, string name, Vector3 pos, float targetMaxDim, float yawDeg, bool addCollider = false)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null) return;

            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            inst.name = name;
            inst.transform.SetParent(parent, false);
            inst.transform.position = pos;
            inst.transform.rotation = Quaternion.Euler(0f, yawDeg, 0f);

            var rends = inst.GetComponentsInChildren<Renderer>();
            if (rends.Length > 0)
            {
                Bounds b = rends[0].bounds;
                for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
                if (maxDim > 0.001f)
                {
                    float s = targetMaxDim / maxDim;
                    inst.transform.localScale *= s;
                    // Re-seat bottom cleanly at pos.y
                    Bounds b2 = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b2.Encapsulate(rends[i].bounds);
                    float dy = pos.y - b2.min.y;
                    inst.transform.position += Vector3.up * dy;
                }
            }

            if (addCollider && inst.GetComponentInChildren<Collider>() == null)
            {
                var bc = inst.AddComponent<BoxCollider>();
                if (rends.Length > 0)
                {
                    Bounds b = rends[0].bounds;
                    for (int i = 1; i < rends.Length; i++) b.Encapsulate(rends[i].bounds);
                    bc.center = inst.transform.InverseTransformPoint(b.center);
                    Vector3 ls = inst.transform.lossyScale;
                    bc.size = new Vector3(b.size.x / Mathf.Max(0.01f, ls.x), b.size.y / Mathf.Max(0.01f, ls.y), b.size.z / Mathf.Max(0.01f, ls.z));
                }
            }
        }

        private static GameObject MakeBoxNoCol(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            pb.name = name;
            pb.transform.SetParent(parent, false);
            pb.transform.localPosition = localPos;
            pb.transform.localRotation = Quaternion.identity;
            pb.ToMesh();
            pb.Refresh();
            var mr = pb.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            return pb.gameObject;
        }

        // =========================================================================
        // PROCEDURAL 1950s TEXTURE GENERATORS (512x512 PNGs)
        // =========================================================================
        private static Texture2D GenerateWallWainscotTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h; // 0 = floor, 1 = ceiling
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    Color c;
                    if (v < 0.045f)
                    {
                        // Dark walnut baseboard molding
                        float shade = Mathf.Lerp(0.75f, 1.05f, v / 0.045f);
                        c = new Color(0.14f, 0.09f, 0.06f) * shade;
                    }
                    else if (v < 0.275f)
                    {
                        // 1950s Dark Walnut Wood Wainscoting with vertical panel recesses
                        float panelU = (u * 4f) % 1f;
                        float panelV = (v - 0.045f) / 0.23f;
                        bool inRecess = panelU > 0.14f && panelU < 0.86f && panelV > 0.14f && panelV < 0.86f;
                        bool onBevel = (Mathf.Abs(panelU - 0.14f) < 0.025f || Mathf.Abs(panelU - 0.86f) < 0.025f ||
                                        Mathf.Abs(panelV - 0.14f) < 0.03f || Mathf.Abs(panelV - 0.86f) < 0.03f);
                        float grain = Mathf.PerlinNoise(u * 38f, v * 5f) * 0.10f;
                        c = new Color(0.22f + grain * 0.5f, 0.14f + grain * 0.3f, 0.09f + grain * 0.2f);
                        if (inRecess) c *= 0.84f;
                        if (onBevel) c *= 0.62f;
                    }
                    else if (v < 0.302f)
                    {
                        // Horizontal wooden Chair Rail trim
                        float bevel = Mathf.Sin(((v - 0.275f) / 0.027f) * Mathf.PI);
                        c = new Color(0.18f, 0.11f, 0.07f) * (0.75f + 0.45f * bevel);
                    }
                    else if (v > 0.955f)
                    {
                        // Top Crown Molding
                        float bevel = Mathf.Sin(((v - 0.955f) / 0.045f) * Mathf.PI);
                        c = new Color(0.24f, 0.21f, 0.18f) * (0.72f + 0.35f * bevel);
                    }
                    else
                    {
                        // 1950s Aged Striped Damask Wallpaper (muted dusty olive-ochre + subtle ceiling damp grime)
                        c = SampleVintageWallpaperPixel(u, v);
                    }
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateUpperWallpaperTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    px[y * w + x] = SampleVintageWallpaperPixel(u, Mathf.Lerp(0.35f, 0.92f, v));
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Color SampleVintageWallpaperPixel(float u, float v)
        {
            float stripe = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 16f);
            float fineStripe = 0.5f + 0.5f * Mathf.Sin(u * Mathf.PI * 64f);
            float diamond = Mathf.Abs(Mathf.Sin(u * Mathf.PI * 8f) * Mathf.Sin(v * Mathf.PI * 10f));
            float grime = Mathf.PerlinNoise(u * 7.5f + 2.1f, v * 7.5f + 4.3f);
            float dampTop = Mathf.SmoothStep(0.74f, 0.96f, v) * grime * 0.30f;

            Color baseA = new Color(0.42f, 0.41f, 0.33f); // aged 1950s dusty sage-cream
            Color baseB = new Color(0.34f, 0.34f, 0.27f); // muted olive stripe
            Color c = Color.Lerp(baseB, baseA, stripe * 0.72f + fineStripe * 0.14f);
            c *= (0.94f + diamond * 0.08f);
            c *= (0.86f + grime * 0.22f);
            c -= new Color(dampTop * 0.6f, dampTop * 0.55f, dampTop * 0.45f, 0f);
            c.a = 1f;
            return c;
        }

        private static Texture2D GenerateHerringboneWoodTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    int plankY = Mathf.FloorToInt(v * 8f);
                    float localV = (v * 8f) % 1f;
                    float shift = (plankY % 2 == 0) ? 0f : 0.5f;
                    float shiftedU = (u * 2f + shift) % 1f;
                    int plankId = plankY * 7 + Mathf.FloorToInt(u * 2f + shift);

                    bool seam = localV < 0.04f || shiftedU < 0.015f;
                    float toneVar = ((plankId * 37) % 10) * 0.012f;
                    float grain = Mathf.PerlinNoise(u * 6f + plankId * 1.7f, v * 48f) * 0.09f;
                    Color c = new Color(0.24f + toneVar + grain * 0.6f, 0.15f + toneVar * 0.7f + grain * 0.35f, 0.09f + toneVar * 0.4f + grain * 0.2f);
                    if (seam) c *= 0.35f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCheckerTileTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            const int tiles = 8;
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h * tiles;
                int ty = Mathf.FloorToInt(v);
                float fv = v - ty;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w * tiles;
                    int tx = Mathf.FloorToInt(u);
                    float fu = u - tx;

                    bool grout = fu < 0.045f || fu > 0.955f || fv < 0.045f || fv > 0.955f;
                    bool dark = ((tx + ty) & 1) == 0;
                    float wear = Mathf.PerlinNoise(u * 1.6f + 3f, v * 1.6f + 7f) * 0.12f;
                    Color c = dark
                        ? new Color(0.18f, 0.24f, 0.22f) // 1950s muted charcoal-mint tile
                        : new Color(0.68f, 0.65f, 0.56f); // aged 1950s cream tile
                    c *= (0.90f + wear);
                    if (grout) c = new Color(0.10f, 0.10f, 0.09f);
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateLinoleumTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float fu = (u * 4f) % 1f;
                    float fv = (v * 4f) % 1f;
                    bool seam = fu < 0.02f || fv < 0.02f;
                    float speckle = Mathf.PerlinNoise(u * 42f, v * 42f);
                    float grime = Mathf.PerlinNoise(u * 6f, v * 6f);
                    Color c = new Color(0.32f, 0.30f, 0.28f) * (0.82f + grime * 0.25f);
                    if (speckle > 0.72f) c *= 1.18f;
                    if (seam) c *= 0.55f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCarpetRunnerTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float weave = Mathf.PerlinNoise(u * 60f, v * 60f) * 0.10f;
                    bool goldOuter = (u > 0.05f && u < 0.09f) || (u > 0.91f && u < 0.95f);
                    bool goldInner = (u > 0.115f && u < 0.135f) || (u > 0.865f && u < 0.885f);
                    float motif = Mathf.Sin(u * Mathf.PI * 10f) * Mathf.Sin(v * Mathf.PI * 10f);

                    Color c = new Color(0.36f + weave * 0.5f, 0.07f + weave * 0.2f, 0.08f + weave * 0.2f);
                    if (motif > 0.55f) c = Color.Lerp(c, new Color(0.46f, 0.12f, 0.11f), 0.4f);
                    if (goldOuter || goldInner) c = new Color(0.66f, 0.50f, 0.20f) * (0.88f + weave);
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D GenerateCeilingPlasterTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float fu = (u * 2f) % 1f;
                    float fv = (v * 2f) % 1f;
                    bool cofferRim = fu < 0.06f || fu > 0.94f || fv < 0.06f || fv > 0.94f;
                    float plaster = Mathf.PerlinNoise(u * 14f, v * 14f) * 0.14f;
                    Color c = new Color(0.30f, 0.29f, 0.26f) * (0.86f + plaster);
                    if (cofferRim) c *= 0.72f;
                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D GeneratePanelDoorTex(int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                float v = (float)y / h;
                for (int x = 0; x < w; x++)
                {
                    float u = (float)x / w;
                    float grain = Mathf.PerlinNoise(u * 40f, v * 6f) * 0.12f;
                    Color c = new Color(0.32f + grain * 0.5f, 0.22f + grain * 0.35f, 0.14f + grain * 0.2f);

                    // Classic 1950s 6-panel recessed rectangles
                    bool colL = u > 0.14f && u < 0.44f;
                    bool colR = u > 0.56f && u < 0.86f;
                    bool row1 = v > 0.08f && v < 0.34f;
                    bool row2 = v > 0.40f && v < 0.66f;
                    bool row3 = v > 0.72f && v < 0.92f;
                    if ((colL || colR) && (row1 || row2 || row3)) c *= 0.78f;

                    // Brass doorknob plate on right edge
                    if (Vector2.Distance(new Vector2(u, v), new Vector2(0.88f, 0.46f)) < 0.032f)
                        c = new Color(0.82f, 0.66f, 0.26f);

                    px[y * w + x] = c;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateAndLoadTexture(string fileName, Texture2D source, bool repeatV)
        {
            string assetPath = $"{TexDir}/{fileName}";
            string fullPath = Path.Combine(Directory.GetCurrentDirectory(), assetPath.Replace('/', Path.DirectorySeparatorChar));
            File.WriteAllBytes(fullPath, source.EncodeToPNG());
            Object.DestroyImmediate(source);

            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            var imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (imp != null)
            {
                imp.wrapModeU = TextureWrapMode.Repeat;
                imp.wrapModeV = repeatV ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
                imp.anisoLevel = 8;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
        }

        private static Material ConfigureMat(string path, Color tint, float smoothness, float metallic, Texture2D baseMap, Vector2 scale, Vector2 offset)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", tint);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", tint);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", baseMap);
                mat.SetTextureScale("_BaseMap", scale);
                mat.SetTextureOffset("_BaseMap", offset);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material CreateEmissiveMat(string path, Color baseCol, Color emissionCol)
        {
            var mat = ConfigureMat(path, baseCol, 0.35f, 0.0f, null, Vector2.one, Vector2.zero);
            mat.EnableKeyword("_EMISSION");
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", emissionCol);
            EditorUtility.SetDirty(mat);
            return mat;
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
    }
}
