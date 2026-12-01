using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace TangleUntangler.Editor
{
    /// <summary>
    /// Procedural Himalaya &amp; Mount Everest scene builder for Flatten Everest:
    /// - High-altitude snowy valley, distant mountain skyline silhouette, &amp; colorful Base Camp
    /// - Central Deformable Mount Everest Terrain (56x56 heightfield) + Summit Flag (8,848m)
    /// - 3 portable ladders near base slopes
    /// - Player with 6 visibly distinct 3D tools (Spoon -> Shovel -> Jackhammer -> TNT -> Dozer -> Orbital Laser)
    /// </summary>
    public static class EverestSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Flatten Everest/Build Everest Scene")]
        public static void BuildPrototypeScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                Object.DestroyImmediate(root);

            var skyMat = Palette.CreateSkyMaterial();
            if (skyMat != null)
            {
                skyMat.SetColor("_SkyTint", Palette.SkyHimalayaTop);
                skyMat.SetColor("_GroundColor", Palette.ShadowCool);
                RenderSettings.skybox = skyMat;
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyHimalayaTop * 0.78f;
            RenderSettings.ambientEquatorColor = Palette.SkyHimalayaHorizon * 0.72f;
            RenderSettings.ambientGroundColor = Palette.ShadowCool * 0.7f;
            RenderSettings.fog = true;
            RenderSettings.fogColor = Palette.SkyHimalayaHorizon * 0.94f;
            RenderSettings.fogDensity = 0.0045f;

            // Materials
            var matSnow = Palette.CreateLitMaterial("M_HimalayaSnow", Palette.SnowWhite, 0.35f, 0f);
            var matMeadow = Palette.CreateLitMaterial("M_PlainMeadow", Palette.MeadowPlain, 0.25f, 0f);
            var matRock = Palette.CreateLitMaterial("M_DistantRock", Palette.RockGray, 0.22f, 0f);
            var matGranite = Palette.CreateLitMaterial("M_Granite", Palette.GraniteDark, 0.28f, 0.05f);
            var matCampOrange = Palette.CreateLitMaterial("M_CampOrange", Palette.CampOrange, 0.38f, 0.05f);
            var matWood = Palette.CreateLitMaterial("M_CampWood", Palette.PoleWood, 0.30f, 0f);
            var matSteel = Palette.CreateLitMaterial("M_Steel", Palette.Steel, 0.55f, 0.45f);
            var matSteelBright = Palette.CreateLitMaterial("M_SteelBright", Palette.SteelBright, 0.75f, 0.70f);
            var matGrip = Palette.CreateLitMaterial("M_GripBlack", Palette.ToolGripBlack, 0.35f, 0.05f);
            var matDozer = Palette.CreateLitMaterial("M_DozerYellow", Palette.DozerYellow, 0.48f, 0.20f);
            var matSpoon = Palette.CreateLitMaterial("M_PlasticSpoon", Palette.SpoonPink, 0.65f, 0.05f);
            var matTnt = Palette.CreateLitMaterial("M_TntRed", Palette.TntRed, 0.42f, 0.10f);
            var matCeramic = Palette.CreateLitMaterial("M_Ceramic", Palette.Ceramic, 0.70f, 0.10f);
            var matCyanGlow = Palette.CreateLitMaterial("M_CyanGlow", Palette.AccentCyan, 0.85f, 0.20f, Palette.AccentCyan * 1.6f);
            var matFlagRed = Palette.CreateLitMaterial("M_SummitFlag", Palette.FlagRed, 0.35f, 0f, Palette.FlagRed * 0.3f);
            var matLadderY = Palette.CreateLitMaterial("M_LadderYellow", Palette.LadderYellow, 0.45f, 0.15f);
            var matLadderA = Palette.CreateLitMaterial("M_LadderAlum", Palette.LadderAluminum, 0.68f, 0.55f);

            // Sun Light
            var lightGo = new GameObject("SunLight");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = Palette.KeySunWarm;
            dirLight.intensity = 1.72f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(42f, -38f, 0f);

            var world = new GameObject("HimalayaWorld");

            // Vast valley floor
            CreateBox("ValleyGround", world.transform, new Vector3(0f, -0.5f, 6f), new Vector3(220f, 1f, 220f), matSnow);
            CreateBox("BaseCampPad", world.transform, new Vector3(0f, 0.02f, -31f), new Vector3(36f, 0.08f, 16f), matMeadow);

            // Distant Himalaya skyline ring framing the horizon outside gameplay bounds
            BuildDistantSkyline(world.transform, matRock, matSnow, matGranite);

            // Base Camp props (expedition tents, crates, sign, prayer flags) giving epic scale comparison!
            BuildBaseCamp(world.transform, matCampOrange, matDozer, matWood, matSteel, matCyanGlow, matFlagRed, matSnow);

            // Central Deformable Mount Everest Terrain
            var everestGo = new GameObject("MountEverest");
            everestGo.transform.position = new Vector3(0f, 0f, 10f);

            var flagRoot = new GameObject("SummitFlag");
            flagRoot.transform.SetParent(everestGo.transform, false);
            CreateCylinderNoCol("FlagPole", flagRoot.transform, new Vector3(0f, 2.5f, 0f), new Vector3(0.28f, 2.5f, 0.28f), matSteel);
            CreateBoxNoCol("FlagPennant", flagRoot.transform, new Vector3(1.4f, 4.4f, 0f), new Vector3(2.8f, 1.35f, 0.16f), matFlagRed);

            var everest = everestGo.AddComponent<EverestMountainTerrain>();
            everest.SummitFlagPivot = flagRoot.transform;
            everest.GenerateMountain(1);

            // 3 Portable Ladders near lower snow slopes
            CreateLadder(world.transform, "Ladder_BaseWest", new Vector3(-9.5f, 0f, -19.5f), Quaternion.Euler(0f, 18f, 0f), matLadderY, matLadderA);
            CreateLadder(world.transform, "Ladder_BaseEast", new Vector3(9.5f, 0f, -19.5f), Quaternion.Euler(0f, -18f, 0f), matLadderY, matLadderA);
            CreateLadder(world.transform, "Ladder_Camp", new Vector3(-3.8f, 0f, -24.5f), Quaternion.Euler(0f, 0f, 0f), matLadderY, matLadderA);

            // Visual Dig Aura Sphere
            var auraGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            auraGo.name = "DigAuraSphere";
            Object.DestroyImmediate(auraGo.GetComponent<Collider>());
            var auraMat = CreateTransparentUnlit("M_DigAura", new Color(1f, 0.56f, 0.72f, 0.15f));
            auraGo.GetComponent<Renderer>().sharedMaterial = auraMat;
            auraGo.SetActive(false);

            // Visual TNT Fireball Flash Sphere
            var blastGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            blastGo.name = "TntBlastSphere";
            Object.DestroyImmediate(blastGo.GetComponent<Collider>());
            var blastMat = CreateTransparentUnlit("M_TntBlast", new Color(1f, 0.45f, 0.08f, 0.62f));
            blastGo.GetComponent<Renderer>().sharedMaterial = blastMat;
            blastGo.SetActive(false);

            // Visual Orbital Satellite Sky Laser Beam
            var orbitalGo = new GameObject("OrbitalLaserBeam");
            var orbitalBeam = orbitalGo.AddComponent<LineRenderer>();
            orbitalBeam.positionCount = 2;
            orbitalBeam.useWorldSpace = true;
            var laserMat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "M_OrbitalLaserUnlit" };
            laserMat.SetColor("_BaseColor", new Color(0.85f, 0.99f, 1f, 1f));
            orbitalBeam.sharedMaterial = laserMat;
            orbitalBeam.enabled = false;

            // Player + Camera + 6 Held Tool Models
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 1.15f, -33.5f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.36f;
            cc.slopeLimit = 62f;
            cc.stepOffset = 0.85f;
            var fps = playerGo.AddComponent<FirstPersonController>();
            fps.DigAuraSphere = auraGo.transform;
            fps.TntBlastSphere = blastGo.transform;
            fps.OrbitalLaserBeam = orbitalBeam;

            var spoolTarget = new GameObject("SpoolTarget");
            spoolTarget.transform.SetParent(playerGo.transform, false);
            spoolTarget.transform.localPosition = new Vector3(0f, 1.0f, 0.35f);
            fps.SpoolTarget = spoolTarget.transform;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 260f;
            camGo.AddComponent<AudioListener>();
            fps.CameraTransform = camGo.transform;

            var toolRig = new GameObject("ToolRig");
            toolRig.transform.SetParent(camGo.transform, false);
            toolRig.transform.localPosition = new Vector3(0.32f, -0.25f, 0.56f);
            fps.ToolRigPivot = toolRig.transform;

            fps.ToolTierPivots = new Transform[6];
            fps.ToolTierPivots[0] = BuildTier1Spoon(toolRig.transform, matSpoon);
            fps.ToolTierPivots[1] = BuildTier2Shovel(toolRig.transform, matDozer, matSteelBright, matGrip);
            fps.ToolTierPivots[2] = BuildTier3Jackhammer(toolRig.transform, matDozer, matSteel, matGrip);
            fps.ToolTierPivots[3] = BuildTier4Tnt(toolRig.transform, matTnt, matGrip, matDozer);
            fps.ToolTierPivots[4] = BuildTier5Dozer(toolRig.transform, matDozer, matSteel, matSteelBright);
            fps.ToolTierPivots[5] = BuildTier6Laser(toolRig.transform, matCeramic, matSteel, matCyanGlow, matGrip);

            // UI Canvas & EventSystem
            var canvasGo = new GameObject("UI_Canvas");
            var hud = canvasGo.AddComponent<GameHudAndShell>();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // GameSystem
            var sysGo = new GameObject("GameSystem");
            sysGo.AddComponent<SynthAudio>();
            var loop = sysGo.AddComponent<GameLoop>();
            loop.Player = fps;
            loop.Everest = everest;
            loop.Hud = hud;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[EverestSceneBuilder] Rebuilt Flatten Everest 3D scene cleanly.");
        }

        private static Material CreateTransparentUnlit(string name, Color col)
        {
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = name };
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.renderQueue = 3000;
            mat.SetColor("_BaseColor", col);
            return mat;
        }

        private static void BuildDistantSkyline(Transform parent, Material matRock, Material matSnow, Material matGranite)
        {
            var root = new GameObject("DistantHimalayas").transform;
            root.SetParent(parent, false);
            for (int i = 0; i < 16; i++)
            {
                float ang = i * (Mathf.PI * 2f / 16f);
                float dist = 94f + (i % 3) * 16f;
                float px = Mathf.Cos(ang) * dist;
                float pz = 10f + Mathf.Sin(ang) * dist;
                float w = 26f + (i % 4) * 6f;
                float h = 22f + (i % 5) * 5f;

                var peak = new GameObject($"BgPeak_{i}");
                peak.transform.SetParent(root, false);
                peak.transform.position = new Vector3(px, 0f, pz);
                peak.transform.rotation = Quaternion.Euler(0f, i * 27f, 0f);

                // Stepped pyramidal ridge silhouette
                CreateBoxNoCol("Base", peak.transform, new Vector3(0f, h * 0.25f, 0f), new Vector3(w * 1.15f, h * 0.50f, w), i % 2 == 0 ? matRock : matGranite);
                CreateBoxNoCol("Mid", peak.transform, new Vector3(0f, h * 0.62f, 0f), new Vector3(w * 0.72f, h * 0.42f, w * 0.65f), matRock);
                CreateBoxNoCol("SnowCap", peak.transform, new Vector3(0f, h * 0.90f, 0f), new Vector3(w * 0.36f, h * 0.32f, w * 0.34f), matSnow);
            }
        }

        private static void BuildBaseCamp(Transform parent, Material matOrange, Material matYellow, Material matWood, Material matSteel, Material matCyan, Material matRed, Material matSnow)
        {
            var camp = new GameObject("BaseCamp").transform;
            camp.SetParent(parent, false);

            // Two bright expedition tents flanking the camp path
            foreach (float sx in new[] { -11f, 11f })
            {
                var tent = new GameObject($"Tent_{sx}");
                tent.transform.SetParent(camp, false);
                tent.transform.position = new Vector3(sx, 0f, -29.5f);
                tent.transform.rotation = Quaternion.Euler(0f, sx < 0 ? 18f : -18f, 0f);
                CreateBox("Body", tent.transform, new Vector3(0f, 1.0f, 0f), new Vector3(3.8f, 2.0f, 4.4f), matOrange);
                CreateBox("RoofPeak", tent.transform, new Vector3(0f, 2.2f, 0f), new Vector3(2.8f, 0.8f, 4.5f), matYellow, Quaternion.Euler(0f, 0f, 45f));
            }

            // Wooden Signpost behind spawn line
            CreateBox("SignPostL", camp, new Vector3(-8.2f, 1.2f, -27.5f), new Vector3(0.18f, 2.4f, 0.18f), matWood);
            CreateBox("SignPostR", camp, new Vector3(-5.8f, 1.2f, -27.5f), new Vector3(0.18f, 2.4f, 0.18f), matWood);
            CreateBox("SignBoard", camp, new Vector3(-7.0f, 2.0f, -27.5f), new Vector3(3.0f, 1.1f, 0.16f), matYellow);

            // Colorful prayer flags strung high above Base Camp gateway
            CreateCylinder("FlagPostL", camp, new Vector3(-9.5f, 2.6f, -27.0f), new Vector3(0.16f, 2.6f, 0.16f), matSteel);
            CreateCylinder("FlagPostR", camp, new Vector3(9.5f, 2.6f, -27.0f), new Vector3(0.16f, 2.6f, 0.16f), matSteel);
            Material[] flagCols = { matRed, matYellow, matCyan, matSnow, matOrange };
            for (int f = 0; f < 9; f++)
            {
                float t = (f + 0.5f) / 9f;
                float x = Mathf.Lerp(-8.6f, 8.6f, t);
                float sag = Mathf.Sin(t * Mathf.PI) * 0.55f;
                CreateBoxNoCol($"PrayerFlag_{f}", camp, new Vector3(x, 4.75f - sag, -27.0f), new Vector3(0.75f, 0.52f, 0.06f), flagCols[f % flagCols.Length]);
            }

            // Supply Crates
            CreateBox("SupplyCrate1", camp, new Vector3(7.4f, 0.55f, -26.2f), new Vector3(1.2f, 1.1f, 1.2f), matWood);
            CreateBox("SupplyCrate2", camp, new Vector3(8.7f, 0.45f, -25.5f), new Vector3(0.9f, 0.9f, 0.9f), matYellow);
        }

        private static void CreateLadder(Transform parent, string name, Vector3 pos, Quaternion rot, Material railMat, Material rungMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var lad = go.AddComponent<LadderClimbable>();
            lad.Height = 4.5f;
            var tilt = new GameObject("Tilt");
            tilt.transform.SetParent(go.transform, false);
            tilt.transform.localRotation = Quaternion.Euler(lad.LeanAngleDeg, 0f, 0f);

            CreateBox("RailLeft", tilt.transform, new Vector3(-lad.Width * 0.5f, lad.Height * 0.5f, 0f), new Vector3(0.08f, lad.Height, 0.08f), railMat);
            CreateBox("RailRight", tilt.transform, new Vector3(lad.Width * 0.5f, lad.Height * 0.5f, 0f), new Vector3(0.08f, lad.Height, 0.08f), railMat);
            for (int r = 0; r < 11; r++)
            {
                float y = 0.35f + r * ((lad.Height - 0.5f) / 10f);
                CreateBox($"Rung_{r}", tilt.transform, new Vector3(0f, y, 0f), new Vector3(lad.Width, 0.06f, 0.06f), rungMat);
            }
        }

        private static Transform BuildTier1Spoon(Transform parent, Material matSpoon)
        {
            var root = new GameObject("Tier1_PlasticSpoon").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Stem", root, new Vector3(0f, -0.02f, -0.02f), new Vector3(0.035f, 0.022f, 0.28f), matSpoon);
            CreateBoxNoCol("Bowl", root, new Vector3(0f, -0.01f, 0.16f), new Vector3(0.085f, 0.032f, 0.12f), matSpoon, Quaternion.Euler(14f, 0f, 0f));
            return root;
        }

        private static Transform BuildTier2Shovel(Transform parent, Material matHandle, Material matBlade, Material matGrip)
        {
            var root = new GameObject("Tier2_SteelShovel").transform;
            root.SetParent(parent, false);
            CreateCylinderNoCol("Shaft", root, new Vector3(0f, -0.01f, 0.02f), new Vector3(0.042f, 0.24f, 0.042f), matHandle, Quaternion.Euler(90f, 0f, 0f));
            CreateBoxNoCol("HandleD", root, new Vector3(0f, 0.02f, -0.22f), new Vector3(0.11f, 0.04f, 0.05f), matGrip);
            CreateBoxNoCol("Spade", root, new Vector3(0f, -0.02f, 0.32f), new Vector3(0.18f, 0.035f, 0.22f), matBlade, Quaternion.Euler(12f, 0f, 0f));
            return root;
        }

        private static Transform BuildTier3Jackhammer(Transform parent, Material matBody, Material matSteel, Material matGrip)
        {
            var root = new GameObject("Tier3_Jackhammer").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Engine", root, new Vector3(0f, 0.02f, 0.02f), new Vector3(0.13f, 0.15f, 0.26f), matBody);
            CreateBoxNoCol("CrossGrip", root, new Vector3(0f, 0.11f, -0.08f), new Vector3(0.28f, 0.045f, 0.05f), matGrip);
            CreateCylinderNoCol("Chisel", root, new Vector3(0f, -0.01f, 0.28f), new Vector3(0.055f, 0.20f, 0.055f), matSteel, Quaternion.Euler(90f, 0f, 0f));
            return root;
        }

        private static Transform BuildTier4Tnt(Transform parent, Material matTnt, Material matGrip, Material matSpark)
        {
            var root = new GameObject("Tier4_TntPack").transform;
            root.SetParent(parent, false);
            for (int i = -1; i <= 1; i++)
                CreateCylinderNoCol($"Stick_{i}", root, new Vector3(i * 0.055f, -0.02f, 0.08f), new Vector3(0.052f, 0.16f, 0.052f), matTnt, Quaternion.Euler(78f, 0f, 0f));
            CreateBoxNoCol("Tape", root, new Vector3(0f, -0.02f, 0.08f), new Vector3(0.18f, 0.07f, 0.07f), matGrip);
            CreateBoxNoCol("SparkTip", root, new Vector3(0f, 0.09f, 0.20f), new Vector3(0.045f, 0.045f, 0.045f), matSpark);
            return root;
        }

        private static Transform BuildTier5Dozer(Transform parent, Material matYellow, Material matSteel, Material matTeeth)
        {
            var root = new GameObject("Tier5_MegaDozer").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("BladeMain", root, new Vector3(-0.18f, -0.04f, 0.24f), new Vector3(0.58f, 0.26f, 0.10f), matYellow, Quaternion.Euler(14f, 0f, 0f));
            CreateBoxNoCol("ArmL", root, new Vector3(-0.34f, -0.06f, 0.02f), new Vector3(0.07f, 0.08f, 0.34f), matSteel);
            CreateBoxNoCol("ArmR", root, new Vector3(0.02f, -0.06f, 0.02f), new Vector3(0.07f, 0.08f, 0.34f), matSteel);
            for (int t = -2; t <= 2; t++)
                CreateBoxNoCol($"Tooth_{t}", root, new Vector3(-0.18f + t * 0.11f, -0.16f, 0.29f), new Vector3(0.05f, 0.06f, 0.10f), matTeeth);
            return root;
        }

        private static Transform BuildTier6Laser(Transform parent, Material matCeramic, Material matSteel, Material matCyan, Material matGrip)
        {
            var root = new GameObject("Tier6_LaserDesignator").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Chassis", root, new Vector3(0f, 0f, 0.04f), new Vector3(0.12f, 0.13f, 0.36f), matCeramic);
            CreateBoxNoCol("DishLens", root, new Vector3(0f, 0.02f, 0.28f), new Vector3(0.14f, 0.14f, 0.10f), matCyan);
            CreateBoxNoCol("EnergyCore", root, new Vector3(0f, 0.08f, 0.14f), new Vector3(0.13f, 0.05f, 0.18f), matCyan);
            CreateBoxNoCol("Barrel", root, new Vector3(0f, -0.02f, 0.22f), new Vector3(0.07f, 0.07f, 0.24f), matSteel);
            CreateBoxNoCol("Grip", root, new Vector3(0f, -0.11f, -0.05f), new Vector3(0.05f, 0.12f, 0.06f), matGrip);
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

        private static void CreateCylinder(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
        }

        private static void CreateBoxNoCol(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        private static void CreateCylinderNoCol(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat, Quaternion? rot = null)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
            if (rot.HasValue) go.transform.localRotation = rot.Value;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            Object.DestroyImmediate(go.GetComponent<Collider>());
        }
    }
}
