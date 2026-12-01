using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TangleUntangler.Editor
{
    /// <summary>
    /// Builds the complete greybox/stylized Wiretown street prototype directly into SampleScene.unity
    /// with palette materials, lighting, URP Volume post-processing, 4 utility poles, 5 cable clusters,
    /// CleanWire recycling station, First-Person player + held tools, and UI Canvas.
    /// </summary>
    public static class WiretownSceneBuilder
    {
        public static string BuildPrototypeScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.IsValid())
                scene = EditorSceneManager.OpenScene("Assets/Scenes/SampleScene.unity");

            // Clean old generated objects if rebuilding
            foreach (var name in new[] { "Wiretown_Environment", "Wiretown_Poles", "Wiretown_Ladders", "Wiretown_CableClusters", "Player", "GameSystem", "UI_Canvas" })
            {
                var existing = GameObject.Find(name);
                if (existing != null) Object.DestroyImmediate(existing);
            }

            // Ensure Materials folder exists
            if (!AssetDatabase.IsValidFolder("Assets/Materials"))
                AssetDatabase.CreateFolder("Assets", "Materials");

            var mats = CreatePaletteMaterials();
            SetupLightingAndVolume(mats.Sky);

            // 1. Environment (Road, Sidewalks, Curbs, Buildings, Recycling Drop-off)
            var envRoot = new GameObject("Wiretown_Environment");
            BuildStreetAndBuildings(envRoot.transform, mats);

            // 2. Utility Poles (4 poles along street, each with BreakerSwitch + StreetLamp)
            var polesRoot = new GameObject("Wiretown_Poles");
            var polePositions = new[]
            {
                new Vector3(-3.8f, 0f, -8f),
                new Vector3(3.8f, 0f, -3f),
                new Vector3(-3.8f, 0f, 3f),
                new Vector3(3.8f, 0f, 9f),
            };
            var breakers = new List<BreakerSwitch>();
            for (int i = 0; i < polePositions.Length; i++)
            {
                var brk = BuildUtilityPole($"Pole_0{i + 1}", polesRoot.transform, polePositions[i], i % 2 == 0 ? 90f : -90f, i + 1, mats);
                breakers.Add(brk);
            }

            // 3. Climbable & Portable CleanWire Ladders
            var laddersRoot = new GameObject("Wiretown_Ladders");
            BuildLadder("Ladder_01", laddersRoot.transform, new Vector3(-2.15f, 0f, -8.3f), -78f, mats);
            BuildLadder("Ladder_02", laddersRoot.transform, new Vector3(2.15f, 0f, -3.2f), 82f, mats);
            BuildLadder("Ladder_03", laddersRoot.transform, new Vector3(-2.20f, 0f, 3.2f), -85f, mats);

            // 4. 5 Dense Cable Clusters (with layered locks + breaker-linked wires)
            var clustersRoot = new GameObject("Wiretown_CableClusters");
            BuildCableClusters(clustersRoot.transform, breakers);

            // 4. First Person Player + Held Pliers & Scanner
            var playerGo = BuildPlayer(mats);

            // 5. GameSystem (SynthAudio + GameLoop) & UI Canvas
            var sysGo = new GameObject("GameSystem");
            sysGo.AddComponent<SynthAudio>();
            var loop = sysGo.AddComponent<GameLoop>();

            var uiGo = new GameObject("UI_Canvas");
            var hud = uiGo.AddComponent<GameHudAndShell>();

            loop.Player = playerGo.GetComponent<FirstPersonController>();
            loop.UiShell = hud;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            return "Wiretown Prototype scene built and saved cleanly.";
        }

        private struct MatSet
        {
            public Material Sky, Asphalt, AsphaltMark, Sidewalk, Curb, Cream, Coral, Teal, Mint, Window, Roof;
            public Material Wood, Steel, SteelBright, Ceramic, YellowBox, Concrete, GripBlack, GlowGreen, GlowCyan, GlowRed;
            public Material LadderYellow, LadderAluminum;
        }

        private static MatSet CreatePaletteMaterials()
        {
            Material SaveMat(string fileName, Color col, float smooth = 0.35f, float metal = 0f, Color? em = null)
            {
                string path = $"Assets/Materials/{fileName}.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null) AssetDatabase.DeleteAsset(path);
                var m = Palette.CreateLitMaterial(fileName, col, smooth, metal, em);
                AssetDatabase.CreateAsset(m, path);
                return m;
            }

            Material SaveSky()
            {
                string path = "Assets/Materials/Wiretown_Skybox.mat";
                var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (existing != null) AssetDatabase.DeleteAsset(path);
                var sky = Palette.CreateSkyMaterial();
                if (sky != null) AssetDatabase.CreateAsset(sky, path);
                return sky;
            }

            return new MatSet
            {
                Sky = SaveSky(),
                Asphalt = SaveMat("M_Asphalt", Palette.Asphalt, 0.20f),
                AsphaltMark = SaveMat("M_AsphaltMark", Palette.AsphaltMark, 0.25f),
                Sidewalk = SaveMat("M_Sidewalk", Palette.Sidewalk, 0.22f),
                Curb = SaveMat("M_Curb", Palette.Curb, 0.25f),
                Cream = SaveMat("M_BuildingCream", Palette.BuildingCream, 0.25f),
                Coral = SaveMat("M_BuildingCoral", Palette.BuildingCoral, 0.28f),
                Teal = SaveMat("M_BuildingTeal", Palette.BuildingTeal, 0.28f),
                Mint = SaveMat("M_BuildingMint", Palette.BuildingMint, 0.28f),
                Window = SaveMat("M_WindowGlass", Palette.WindowGlass, 0.85f, 0.1f),
                Roof = SaveMat("M_RoofSlate", Palette.RoofSlate, 0.30f),
                Wood = SaveMat("M_PoleWood", Palette.PoleWood, 0.22f),
                Steel = SaveMat("M_Steel", Palette.Steel, 0.60f, 0.75f),
                SteelBright = SaveMat("M_SteelBright", Palette.SteelBright, 0.75f, 0.85f),
                Ceramic = SaveMat("M_Ceramic", Palette.Ceramic, 0.80f),
                YellowBox = SaveMat("M_YellowBox", Palette.YellowBox, 0.45f, 0.1f),
                Concrete = SaveMat("M_Concrete", Palette.Concrete, 0.20f),
                GripBlack = SaveMat("M_GripBlack", Palette.ToolGripBlack, 0.30f),
                GlowGreen = SaveMat("M_GlowGreen", Palette.AccentGreen, 0.8f, 0f, Palette.AccentGreen * 1.4f),
                GlowCyan = SaveMat("M_GlowCyan", Palette.AccentCyan, 0.8f, 0f, Palette.AccentCyan * 1.6f),
                GlowRed = SaveMat("M_GlowRed", Palette.AccentRed, 0.8f, 0f, Palette.AccentRed * 1.6f),
                LadderYellow = SaveMat("M_LadderYellow", Palette.LadderYellow, 0.42f, 0.1f),
                LadderAluminum = SaveMat("M_LadderAluminum", Palette.LadderAluminum, 0.72f, 0.82f),
            };
        }

        private static void SetupLightingAndVolume(Material skyMat)
        {
            if (skyMat != null)
                RenderSettings.skybox = skyMat;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyTop;
            RenderSettings.ambientEquatorColor = Palette.SkyHorizon;
            RenderSettings.ambientGroundColor = Palette.GroundBounce;

            var dirLight = Object.FindAnyObjectByType<Light>();
            if (dirLight == null)
            {
                var lgo = new GameObject("Directional Light");
                dirLight = lgo.AddComponent<Light>();
                dirLight.type = LightType.Directional;
            }
            dirLight.color = Palette.KeySunWarm;
            dirLight.intensity = 1.25f;
            dirLight.shadows = LightShadows.Soft;
            dirLight.transform.rotation = Quaternion.Euler(42f, -35f, 0f);

            var urp = UniversalRenderPipeline.asset;
            if (urp != null)
            {
                urp.supportsHDR = true;
                urp.shadowDistance = 55f;
            }

            var vol = Object.FindAnyObjectByType<Volume>();
            if (vol == null)
            {
                var vgo = new GameObject("Global Volume");
                vol = vgo.AddComponent<Volume>();
                vol.isGlobal = true;
            }
            vol.enabled = true;

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, "Assets/Settings/SampleSceneProfile.asset");
            }
            vol.sharedProfile = profile;

            if (!profile.TryGet<Tonemapping>(out var tone)) tone = profile.Add<Tonemapping>(true);
            tone.mode.Override(TonemappingMode.ACES);

            if (!profile.TryGet<Bloom>(out var bloom)) bloom = profile.Add<Bloom>(true);
            bloom.intensity.Override(0.32f);
            bloom.threshold.Override(1.05f);

            if (!profile.TryGet<Vignette>(out var vig)) vig = profile.Add<Vignette>(true);
            vig.intensity.Override(0.22f);

            if (!profile.TryGet<ColorAdjustments>(out var ca)) ca = profile.Add<ColorAdjustments>(true);
            ca.saturation.Override(10f);
            ca.contrast.Override(6f);

            EditorUtility.SetDirty(profile);
        }

        private static GameObject MakePart(string name, PrimitiveType type, Transform parent, Vector3 pos, Vector3 scale, Material mat, Vector3? rotEuler = null, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (rotEuler.HasValue) go.transform.localEulerAngles = rotEuler.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            if (!collider)
            {
                var c = go.GetComponent<Collider>();
                if (c != null) Object.DestroyImmediate(c);
            }
            return go;
        }

        private static void BuildStreetAndBuildings(Transform root, MatSet mats)
        {
            // Main asphalt street (42m long, 7.6m wide)
            MakePart("Road_Asphalt", PrimitiveType.Cube, root, new Vector3(0f, -0.1f, 0f), new Vector3(7.6f, 0.2f, 44f), mats.Asphalt);

            // Dashed road center markings
            for (float z = -18f; z <= 18f; z += 3.2f)
            {
                MakePart($"LaneMark_{z:0}", PrimitiveType.Cube, root, new Vector3(0f, 0.01f, z), new Vector3(0.18f, 0.02f, 1.5f), mats.AsphaltMark, null, false);
            }

            // Left & Right Sidewalks + Curbs + Invisible Boundary Walls
            foreach (int side in new[] { -1, 1 })
            {
                MakePart($"Sidewalk_{side}", PrimitiveType.Cube, root, new Vector3(side * 6.0f, 0.06f, 0f), new Vector3(4.4f, 0.16f, 44f), mats.Sidewalk);
                MakePart($"Curb_{side}", PrimitiveType.Cube, root, new Vector3(side * 3.85f, 0.09f, 0f), new Vector3(0.24f, 0.22f, 44f), mats.Curb);
            }
            MakePart("Bound_Front", PrimitiveType.Cube, root, new Vector3(0f, 2f, 21f), new Vector3(18f, 4f, 0.5f), mats.Concrete, null, true).GetComponent<Renderer>().enabled = false;
            MakePart("Bound_Back", PrimitiveType.Cube, root, new Vector3(0f, 2f, -21f), new Vector3(18f, 4f, 0.5f), mats.Concrete, null, true).GetComponent<Renderer>().enabled = false;

            // Stylized Wiretown Buildings along both sides
            var wallMats = new[] { mats.Cream, mats.Coral, mats.Teal, mats.Mint };
            float[] zSlots = { -14f, -6f, 2f, 10f };
            for (int i = 0; i < zSlots.Length; i++)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    float h = 5.2f + ((i + (side > 0 ? 1 : 0)) % 3) * 1.4f;
                    var wMat = wallMats[(i + (side > 0 ? 2 : 0)) % wallMats.Length];
                    var bldg = new GameObject($"Building_{side}_{i}");
                    bldg.transform.SetParent(root, false);
                    bldg.transform.localPosition = new Vector3(side * 10.6f, 0f, zSlots[i]);

                    MakePart("Body", PrimitiveType.Cube, bldg.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(5.6f, h, 6.4f), wMat);
                    MakePart("RoofTrim", PrimitiveType.Cube, bldg.transform, new Vector3(0f, h + 0.18f, 0f), new Vector3(5.9f, 0.36f, 6.7f), mats.Roof);
                    // Windows facing street
                    float xFace = -side * 2.82f;
                    for (int wy = 0; wy < 2; wy++)
                    {
                        for (int wz = -1; wz <= 1; wz += 2)
                        {
                            MakePart($"Win_{wy}_{wz}", PrimitiveType.Cube, bldg.transform, new Vector3(xFace, 2.0f + wy * 2.1f, wz * 1.5f), new Vector3(0.08f, 1.1f, 1.1f), mats.Window, null, false);
                        }
                    }
                }
            }

            // CleanWire Recycling Stations (spawn + mid-street so dumping spools is always quick)
            BuildRecyclerStation("CleanWire_Recycler_Start", root, new Vector3(-4.8f, 0.14f, -15.5f), 0f, mats);
            BuildRecyclerStation("CleanWire_Recycler_Mid", root, new Vector3(4.8f, 0.14f, 1.5f), 180f, mats);
        }

        private static void BuildRecyclerStation(string name, Transform parent, Vector3 pos, float yaw, MatSet mats)
        {
            var rec = new GameObject(name);
            rec.transform.SetParent(parent, false);
            rec.transform.localPosition = pos;
            rec.transform.localEulerAngles = new Vector3(0f, yaw, 0f);
            MakePart("Body", PrimitiveType.Cube, rec.transform, new Vector3(0f, 0.85f, 0f), new Vector3(1.5f, 1.7f, 1.1f), mats.YellowBox);
            var hopper = MakePart("Hopper", PrimitiveType.Cube, rec.transform, new Vector3(0f, 1.85f, 0f), new Vector3(1.65f, 0.3f, 1.25f), mats.Steel);
            var screen = MakePart("Screen", PrimitiveType.Cube, rec.transform, new Vector3(0.76f, 1.15f, 0f), new Vector3(0.05f, 0.48f, 0.64f), mats.GlowCyan, null, false);

            var comp = rec.AddComponent<RecyclerStation>();
            comp.HopperVisual = hopper.transform;
            comp.ScreenRenderer = screen.GetComponent<Renderer>();
        }

        private static BreakerSwitch BuildUtilityPole(string name, Transform parent, Vector3 pos, float yaw, int poleIndex, MatSet mats)
        {
            var pole = new GameObject(name);
            pole.transform.SetParent(parent, false);
            pole.transform.localPosition = pos;
            pole.transform.localEulerAngles = new Vector3(0f, yaw, 0f);

            MakePart("Base", PrimitiveType.Cylinder, pole.transform, new Vector3(0f, 0.25f, 0f), new Vector3(0.55f, 0.25f, 0.55f), mats.Concrete);
            MakePart("Shaft", PrimitiveType.Cylinder, pole.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.28f, 2.3f, 0.28f), mats.Wood);
            MakePart("TopCap", PrimitiveType.Cylinder, pole.transform, new Vector3(0f, 4.82f, 0f), new Vector3(0.32f, 0.05f, 0.32f), mats.Steel, null, false);

            foreach (float ay in new[] { 3.7f, 4.4f })
            {
                MakePart($"CrossArm_{ay}", PrimitiveType.Cube, pole.transform, new Vector3(0f, ay, 0.15f), new Vector3(1.7f, 0.12f, 0.12f), mats.Steel);
                foreach (float ix in new[] { -0.68f, -0.25f, 0.25f, 0.68f })
                {
                    MakePart($"Insulator_{ay}_{ix}", PrimitiveType.Cylinder, pole.transform, new Vector3(ix, ay + 0.14f, 0.15f), new Vector3(0.11f, 0.10f, 0.11f), mats.Ceramic, null, false);
                }
            }

            // Streetlamp arm & controller (lights up when cluster is cleared!)
            MakePart("LampArm", PrimitiveType.Cube, pole.transform, new Vector3(0f, 4.72f, 0.55f), new Vector3(0.08f, 0.08f, 0.95f), mats.Steel, null, false);
            var bulb = MakePart("LampBulb", PrimitiveType.Sphere, pole.transform, new Vector3(0f, 4.62f, 0.96f), new Vector3(0.26f, 0.18f, 0.26f), mats.Steel, null, false);
            var lightGo = new GameObject("LampLight");
            lightGo.transform.SetParent(pole.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 4.35f, 1.05f);
            var ptLight = lightGo.AddComponent<Light>();
            ptLight.type = LightType.Point;
            ptLight.enabled = false;
            var lampCtrl = pole.AddComponent<StreetLampController>();
            lampCtrl.ClusterId = poleIndex;
            lampCtrl.BulbRenderer = bulb.GetComponent<Renderer>();
            lampCtrl.PointLight = ptLight;
            lampCtrl.SetLit(false);

            // Junction box + Breaker Switch at eye level
            var jbox = MakePart("JunctionBox", PrimitiveType.Cube, pole.transform, new Vector3(0f, 1.85f, 0.28f), new Vector3(0.55f, 0.72f, 0.32f), mats.YellowBox);
            var led = MakePart("StatusLed", PrimitiveType.Sphere, pole.transform, new Vector3(-0.14f, 2.08f, 0.45f), new Vector3(0.08f, 0.08f, 0.08f), mats.GlowRed, null, false);

            var leverPivot = new GameObject("BreakerLeverPivot");
            leverPivot.transform.SetParent(jbox.transform, false);
            leverPivot.transform.localPosition = new Vector3(0.26f, 0.08f, 0.52f);
            leverPivot.transform.localEulerAngles = new Vector3(45f, 0f, 0f);
            MakePart("LeverBar", PrimitiveType.Cube, leverPivot.transform, new Vector3(0f, 0.18f, 0f), new Vector3(0.14f, 0.36f, 0.14f), mats.SteelBright, null, false);
            MakePart("LeverHandle", PrimitiveType.Cube, leverPivot.transform, new Vector3(0f, 0.34f, 0.04f), new Vector3(0.28f, 0.12f, 0.20f), mats.GlowRed, null, false);

            var brk = jbox.AddComponent<BreakerSwitch>();
            brk.PoleClusterId = poleIndex;
            brk.LeverPivot = leverPivot.transform;
            brk.StatusLedRenderer = led.GetComponent<Renderer>();
            return brk;
        }

        private static void BuildLadder(string name, Transform parent, Vector3 pos, float yaw, MatSet mats)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localEulerAngles = new Vector3(12f, yaw, 0f);

            var climb = go.AddComponent<LadderClimbable>();
            climb.Height = 3.6f;
            climb.Width = 0.64f;
            climb.LeanAngleDeg = 12f;

            // Left & right fiberglass yellow rails
            foreach (float sx in new[] { -0.30f, 0.30f })
            {
                MakePart($"Rail_{sx}", PrimitiveType.Cube, go.transform, new Vector3(sx, 1.80f, 0f), new Vector3(0.065f, 3.6f, 0.085f), mats.LadderYellow);
                MakePart($"Foot_{sx}", PrimitiveType.Cube, go.transform, new Vector3(sx, 0.05f, 0f), new Vector3(0.09f, 0.10f, 0.13f), mats.GripBlack, null, false);
                MakePart($"Hook_{sx}", PrimitiveType.Cube, go.transform, new Vector3(sx, 3.58f, 0.10f), new Vector3(0.05f, 0.08f, 0.22f), mats.Steel, null, false);
            }

            // 11 aluminum rungs spaced every 0.31m
            for (int r = 0; r < 11; r++)
            {
                float ry = 0.28f + r * 0.31f;
                MakePart($"Rung_{r + 1:00}", PrimitiveType.Cylinder, go.transform, new Vector3(0f, ry, 0f), new Vector3(0.042f, 0.30f, 0.042f), mats.LadderAluminum, new Vector3(0f, 0f, 90f), false);
            }

            // Climb trigger zone
            var zone = new GameObject("ClimbZone");
            zone.transform.SetParent(go.transform, false);
            zone.transform.localPosition = new Vector3(0f, 1.8f, -0.35f);
            var bc = zone.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(1.35f, 4.2f, 1.35f);
        }

        private static void BuildCableClusters(Transform root, List<BreakerSwitch> breakers)
        {
            // 5 Dense Wiretown Tangle Clusters: 29 cleanable wires (5 breaker-powered + 24 initially inactive) + 5 permanent hazards = 34 total
            var specs = new List<(int cluster, Vector3 a, Vector3 b, CableMaterialType mat, bool hazard, bool breaker, bool scanned, float sag, int knot, float knotRad, float knotU, float wave, int blockedBy)>
            {
                // --- CLUSTER 1: Pole 1 nest ---
                (1, new Vector3(-3.65f, 3.7f, -8.3f), new Vector3(-3.45f, 2.0f, -7.7f), CableMaterialType.Copper,  false, false, true,  0.42f, 3, 0.34f, 0.45f, 0.18f, -1),
                (1, new Vector3(-3.65f, 4.4f, -7.8f), new Vector3(-3.45f, 2.0f, -8.2f), CableMaterialType.Plastic, false, false, true,  0.55f, 3, 0.38f, 0.55f, 0.22f, 0),
                (1, new Vector3(-3.65f, 4.4f, -8.4f), new Vector3(-3.45f, 2.1f, -7.6f), CableMaterialType.Fiber,   false, false, false, 0.48f, 2, 0.32f, 0.35f, 0.20f, 0),
                (1, new Vector3(-4.10f, 4.4f, -8.1f), new Vector3(-5.90f, 3.0f, -8.6f), CableMaterialType.Copper,  true,  true,  true,  0.34f, 2, 0.26f, 0.50f, 0.15f, -1),
                (1, new Vector3(-3.55f, 3.7f, -7.5f), new Vector3(-5.90f, 4.2f, -7.4f), CableMaterialType.Plastic, false, false, false, 0.62f, 4, 0.42f, 0.50f, 0.24f, 3),
                (1, new Vector3(-3.85f, 4.5f, -7.9f), new Vector3(-3.55f, 3.6f, -8.5f), CableMaterialType.Fiber,   false, false, false, 0.35f, 3, 0.40f, 0.50f, 0.16f, 2),
                (1, new Vector3(-3.90f, 3.8f, -8.4f), new Vector3(-5.90f, 2.2f, -7.9f), CableMaterialType.Copper,  true,  false, false, 0.44f, 2, 0.24f, 0.60f, 0.14f, -1),

                // --- CLUSTER 2: Cross-street Pole 1 <-> Pole 2 ---
                (2, new Vector3(-3.6f, 3.8f, -7.8f), new Vector3(3.6f, 3.8f, -3.2f), CableMaterialType.Plastic, false, false, false, 1.05f, 3, 0.42f, 0.42f, 0.26f, -1),
                (2, new Vector3(-3.6f, 4.4f, -7.6f), new Vector3(3.6f, 4.4f, -2.8f), CableMaterialType.Copper,  false, false, false, 0.85f, 2, 0.35f, 0.58f, 0.22f, 7),
                (2, new Vector3(-3.6f, 4.4f, -8.2f), new Vector3(3.6f, 3.8f, -3.5f), CableMaterialType.Copper,  true,  true,  false, 0.68f, 2, 0.28f, 0.50f, 0.18f, -1),
                (2, new Vector3(-3.6f, 3.7f, -8.3f), new Vector3(3.6f, 4.5f, -2.7f), CableMaterialType.Fiber,   false, false, false, 1.15f, 4, 0.48f, 0.50f, 0.28f, 7),
                (2, new Vector3(-3.6f, 4.3f, -7.5f), new Vector3(3.6f, 3.7f, -2.9f), CableMaterialType.Plastic, false, false, false, 0.95f, 3, 0.38f, 0.30f, 0.24f, 8),
                (2, new Vector3(-3.6f, 3.9f, -8.0f), new Vector3(3.6f, 4.4f, -3.3f), CableMaterialType.Copper,  true,  false, false, 0.78f, 2, 0.30f, 0.68f, 0.20f, -1),
                (2, new Vector3(-3.5f, 4.2f, -7.9f), new Vector3(-0.2f, 3.2f, -5.6f), CableMaterialType.Fiber,  false, false, false, 0.65f, 3, 0.45f, 0.70f, 0.22f, -1),

                // --- CLUSTER 3: Pole 2 nest + building sag ---
                (3, new Vector3(3.55f, 3.7f, -3.0f), new Vector3(3.55f, 2.0f, -2.7f), CableMaterialType.Copper,  false, false, false, 0.45f, 3, 0.36f, 0.48f, 0.20f, -1),
                (3, new Vector3(3.55f, 4.4f, -3.2f), new Vector3(5.90f, 3.2f, -3.0f), CableMaterialType.Plastic, false, false, false, 0.58f, 3, 0.34f, 0.52f, 0.22f, 14),
                (3, new Vector3(3.55f, 3.7f, -2.5f), new Vector3(3.55f, 2.0f, -3.4f), CableMaterialType.Fiber,   false, false, false, 0.52f, 4, 0.42f, 0.40f, 0.24f, 14),
                (3, new Vector3(3.85f, 4.5f, -2.8f), new Vector3(5.90f, 4.4f, -2.3f), CableMaterialType.Copper,  true,  true,  false, 0.46f, 2, 0.28f, 0.55f, 0.16f, -1),
                (3, new Vector3(3.65f, 4.4f, -3.3f), new Vector3(5.90f, 2.2f, -3.6f), CableMaterialType.Copper,  false, false, false, 0.60f, 3, 0.36f, 0.62f, 0.20f, 17),
                (3, new Vector3(3.90f, 3.8f, -3.1f), new Vector3(3.55f, 4.4f, -2.6f), CableMaterialType.Plastic, true,  false, false, 0.30f, 3, 0.38f, 0.50f, 0.18f, -1),
                (3, new Vector3(3.60f, 3.7f, -3.3f), new Vector3(5.90f, 3.7f, -3.8f), CableMaterialType.Fiber,   false, false, false, 0.50f, 2, 0.32f, 0.44f, 0.18f, -1),

                // --- CLUSTER 4: Mid-street tangled web Pole 2 <-> Pole 3 ---
                (4, new Vector3(3.6f, 3.8f, -2.8f), new Vector3(-3.6f, 3.8f, 2.8f), CableMaterialType.Copper,  false, false, false, 1.10f, 3, 0.44f, 0.48f, 0.26f, -1),
                (4, new Vector3(3.6f, 4.4f, -3.0f), new Vector3(-3.6f, 4.4f, 3.2f), CableMaterialType.Plastic, false, false, false, 0.90f, 3, 0.40f, 0.60f, 0.24f, 21),
                (4, new Vector3(3.6f, 4.4f, -2.5f), new Vector3(-3.6f, 3.8f, 3.4f), CableMaterialType.Copper,  true,  true,  false, 0.72f, 2, 0.30f, 0.50f, 0.18f, -1),
                (4, new Vector3(3.6f, 3.7f, -3.3f), new Vector3(-3.6f, 4.5f, 2.7f), CableMaterialType.Fiber,   false, false, false, 1.22f, 4, 0.50f, 0.38f, 0.28f, 21),
                (4, new Vector3(3.6f, 4.3f, -2.9f), new Vector3(-3.6f, 3.7f, 2.9f), CableMaterialType.Plastic, false, false, false, 0.96f, 3, 0.42f, 0.72f, 0.22f, -1),
                (4, new Vector3(3.6f, 3.9f, -2.6f), new Vector3(-3.6f, 4.4f, 3.3f), CableMaterialType.Copper,  true,  false, false, 0.80f, 2, 0.28f, 0.44f, 0.18f, -1),

                // --- CLUSTER 5: Pole 3 <-> Pole 4 monster tangle ---
                (5, new Vector3(-3.6f, 3.8f, 3.0f), new Vector3(3.6f, 3.8f, 8.8f),  CableMaterialType.Copper,  false, false, false, 1.05f, 4, 0.48f, 0.50f, 0.26f, -1),
                (5, new Vector3(-3.6f, 4.4f, 3.2f), new Vector3(3.6f, 4.4f, 9.2f),  CableMaterialType.Plastic, false, false, false, 0.85f, 3, 0.40f, 0.36f, 0.24f, 27),
                (5, new Vector3(-3.6f, 3.7f, 2.7f), new Vector3(-3.5f, 2.0f, 3.2f), CableMaterialType.Fiber,   false, false, false, 0.48f, 3, 0.36f, 0.52f, 0.20f, -1),
                (5, new Vector3(-3.6f, 4.4f, 2.8f), new Vector3(-5.9f, 3.1f, 3.0f), CableMaterialType.Copper,  false, false, false, 0.52f, 3, 0.34f, 0.45f, 0.20f, 29),
                (5, new Vector3(3.6f, 4.4f, 9.0f),  new Vector3(5.9f, 3.1f, 9.3f),  CableMaterialType.Copper,  true,  true,  false, 0.40f, 2, 0.28f, 0.50f, 0.16f, -1),
                (5, new Vector3(3.6f, 3.7f, 8.8f),  new Vector3(3.5f, 2.0f, 9.1f),  CableMaterialType.Fiber,   false, false, false, 0.48f, 4, 0.42f, 0.50f, 0.22f, 31),
                (5, new Vector3(-3.6f, 4.1f, 3.3f), new Vector3(3.6f, 4.3f, 8.7f),  CableMaterialType.Copper,  true,  false, false, 0.74f, 2, 0.30f, 0.64f, 0.18f, -1),
            };

            var built = new List<CableStrand>(specs.Count);
            for (int i = 0; i < specs.Count; i++)
            {
                var s = specs[i];
                var go = new GameObject($"Cable_C{s.cluster}_{i + 1:00}");
                go.transform.SetParent(root, false);
                Vector3 mid = (s.a + s.b) * 0.5f;
                go.transform.position = mid;

                var strand = go.AddComponent<CableStrand>();
                strand.CableId = $"CBL-{i + 1:000}";
                strand.ClusterId = s.cluster;
                strand.MaterialType = s.mat;
                strand.IsLiveHazard = s.hazard;
                strand.CanDisableViaBreaker = s.breaker;
                strand.StartsScanned = s.scanned;
                strand.Sag = s.sag;
                strand.KnotLevel = s.knot;
                strand.KnotRadius = s.knotRad;
                strand.KnotCenterU = s.knotU;
                strand.ChaoticWaveAmp = s.wave;
                strand.StartLocal = s.a - mid;
                strand.EndLocal = s.b - mid;
                strand.RebuildMesh();
                strand.RefreshVisualColor();
                built.Add(strand);

                if (s.breaker && breakers != null && breakers.Count > 0)
                {
                    int bIdx = Mathf.Clamp(s.cluster - 1, 0, breakers.Count - 1);
                    breakers[bIdx].LinkedCables.Add(strand);
                }
            }

            // Wire layered tangle dependencies so inner cables unlock after cutting outer ones
            for (int i = 0; i < specs.Count; i++)
            {
                int blockerIdx = specs[i].blockedBy;
                if (blockerIdx >= 0 && blockerIdx < built.Count)
                {
                    built[i].BlockingCables.Add(built[blockerIdx]);
                }
            }
        }

        private static GameObject BuildPlayer(MatSet mats)
        {
            var player = new GameObject("Player");
            player.transform.position = new Vector3(0f, 1.1f, -16f);

            var cc = player.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.radius = 0.38f;
            cc.center = new Vector3(0f, 0f, 0f);

            var cam = Camera.main;
            if (cam == null)
            {
                var cgo = new GameObject("Main Camera");
                cgo.tag = "MainCamera";
                cam = cgo.AddComponent<Camera>();
                cgo.AddComponent<AudioListener>();
            }
            cam.transform.SetParent(player.transform, false);
            cam.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            cam.transform.localRotation = Quaternion.Euler(4f, 0f, 0f);

            var uac = cam.GetComponent<UniversalAdditionalCameraData>();
            if (uac == null) uac = cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            uac.renderPostProcessing = true;

            // Held Tool 1: Stylized Pliers
            var pliersPivot = new GameObject("Tool_Pliers");
            pliersPivot.transform.SetParent(cam.transform, false);
            pliersPivot.transform.localPosition = new Vector3(0.32f, -0.18f, 0.50f);
            pliersPivot.transform.localRotation = Quaternion.Euler(-16f, -18f, 6f);
            MakePart("PivotBolt", PrimitiveType.Cylinder, pliersPivot.transform, Vector3.zero, new Vector3(0.06f, 0.03f, 0.06f), mats.Steel, new Vector3(90f, 0f, 0f), false);
            MakePart("HandleL", PrimitiveType.Capsule, pliersPivot.transform, new Vector3(-0.045f, -0.14f, 0f), new Vector3(0.035f, 0.12f, 0.035f), mats.YellowBox, new Vector3(0f, 0f, -14f), false);
            MakePart("HandleR", PrimitiveType.Capsule, pliersPivot.transform, new Vector3(0.045f, -0.14f, 0f), new Vector3(0.035f, 0.12f, 0.035f), mats.YellowBox, new Vector3(0f, 0f, 14f), false);
            MakePart("JawL", PrimitiveType.Cube, pliersPivot.transform, new Vector3(-0.018f, 0.08f, 0f), new Vector3(0.022f, 0.11f, 0.024f), mats.SteelBright, new Vector3(0f, 0f, 10f), false);
            MakePart("JawR", PrimitiveType.Cube, pliersPivot.transform, new Vector3(0.018f, 0.08f, 0f), new Vector3(0.022f, 0.11f, 0.024f), mats.SteelBright, new Vector3(0f, 0f, -10f), false);

            // Held Tool 2: Stylized Scanner Goggles
            var scannerPivot = new GameObject("Tool_Scanner");
            scannerPivot.transform.SetParent(cam.transform, false);
            scannerPivot.transform.localPosition = new Vector3(0.28f, -0.22f, 0.48f);
            scannerPivot.transform.localRotation = Quaternion.Euler(-8f, -20f, 0f);
            MakePart("Frame", PrimitiveType.Cube, scannerPivot.transform, Vector3.zero, new Vector3(0.22f, 0.08f, 0.08f), mats.GripBlack, null, false);
            MakePart("LensL", PrimitiveType.Cylinder, scannerPivot.transform, new Vector3(-0.055f, 0f, 0.04f), new Vector3(0.065f, 0.02f, 0.065f), mats.GlowCyan, new Vector3(90f, 0f, 0f), false);
            MakePart("LensR", PrimitiveType.Cylinder, scannerPivot.transform, new Vector3(0.055f, 0f, 0.04f), new Vector3(0.065f, 0.02f, 0.065f), mats.GlowCyan, new Vector3(90f, 0f, 0f), false);
            MakePart("Antenna", PrimitiveType.Cylinder, scannerPivot.transform, new Vector3(0.11f, 0.08f, 0f), new Vector3(0.012f, 0.06f, 0.012f), mats.SteelBright, null, false);

            var spoolTarget = new GameObject("SpoolTarget");
            spoolTarget.transform.SetParent(cam.transform, false);
            spoolTarget.transform.localPosition = new Vector3(0.32f, -0.20f, 0.55f);

            var fpc = player.AddComponent<FirstPersonController>();
            fpc.CameraRig = cam.transform;
            fpc.PliersPivot = pliersPivot.transform;
            fpc.ScannerPivot = scannerPivot.transform;
            fpc.SpoolTarget = spoolTarget.transform;

            return player;
        }
    }
}
