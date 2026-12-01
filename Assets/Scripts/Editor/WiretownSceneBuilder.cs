using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

namespace TangleUntangler.Editor
{
    /// <summary>
    /// Procedural Wiretown scene builder for the 3D First-Person Incremental Wire-Untangling game.
    /// Builds the sunlit Wiretown plaza, Central Spire + MegaTangleTower, 4 StreetLamps, 3 climbable Ladders,
    /// Player with 5 visibly evolving 3D tool models, AimAuraSphere, GameSystem, and UI Canvas.
    /// </summary>
    public static class WiretownSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/SampleScene.unity";

        [MenuItem("Tangle Untangler/Build Wiretown Prototype")]
        public static void BuildPrototypeScene()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects())
                Object.DestroyImmediate(root);

            RenderSettings.skybox = Palette.CreateSkyMaterial();
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = Palette.SkyTop * 0.72f;
            RenderSettings.ambientEquatorColor = Palette.SkyHorizon * 0.65f;
            RenderSettings.ambientGroundColor = Palette.GroundBounce;
            RenderSettings.fog = true;
            RenderSettings.fogColor = Palette.SkyHorizon * 0.92f;
            RenderSettings.fogDensity = 0.008f;

            // Materials
            var matAsphalt = Palette.CreateLitMaterial("M_Asphalt", Palette.Asphalt, 0.25f, 0.0f);
            var matMark = Palette.CreateLitMaterial("M_AsphaltMark", Palette.AsphaltMark, 0.25f, 0.0f);
            var matSidewalk = Palette.CreateLitMaterial("M_Sidewalk", Palette.Sidewalk, 0.30f, 0.0f);
            var matCurb = Palette.CreateLitMaterial("M_Curb", Palette.Curb, 0.30f, 0.05f);
            var matConcrete = Palette.CreateLitMaterial("M_Concrete", Palette.Concrete, 0.28f, 0.05f);
            var matSteel = Palette.CreateLitMaterial("M_Steel", Palette.Steel, 0.55f, 0.45f);
            var matSteelBright = Palette.CreateLitMaterial("M_SteelBright", Palette.SteelBright, 0.72f, 0.65f);
            var matCeramic = Palette.CreateLitMaterial("M_Ceramic", Palette.Ceramic, 0.68f, 0.10f);
            var matYellow = Palette.CreateLitMaterial("M_YellowBox", Palette.YellowBox, 0.45f, 0.15f);
            var matGrip = Palette.CreateLitMaterial("M_GripBlack", Palette.ToolGripBlack, 0.35f, 0.05f);
            var matCopper = Palette.CreateLitMaterial("M_Copper", Palette.WireCopper, 0.60f, 0.55f);
            var matCyanGlow = Palette.CreateLitMaterial("M_CyanGlow", Palette.AccentCyan, 0.75f, 0.20f, Palette.AccentCyan * 1.3f);
            var matPlasmaGlow = Palette.CreateLitMaterial("M_PlasmaGlow", new Color(1f, 0.32f, 0.85f), 0.75f, 0.25f, new Color(1f, 0.32f, 0.85f) * 1.5f);
            var matCoreGlow = Palette.CreateLitMaterial("M_CoreCrystal", Palette.AccentCyan, 0.85f, 0.25f, Palette.AccentCyan * 1.6f);
            var matRoof = Palette.CreateLitMaterial("M_RoofSlate", Palette.RoofSlate, 0.30f, 0.05f);
            var matWindow = Palette.CreateLitMaterial("M_WindowGlass", Palette.WindowGlass, 0.82f, 0.15f, Palette.WindowGlass * 0.20f);
            var matLadderYellow = Palette.CreateLitMaterial("M_LadderYellow", Palette.LadderYellow, 0.45f, 0.15f);
            var matLadderAlum = Palette.CreateLitMaterial("M_LadderAlum", Palette.LadderAluminum, 0.68f, 0.55f);

            var wallMats = new[]
            {
                Palette.CreateLitMaterial("M_WallCream", Palette.BuildingCream, 0.28f, 0.0f),
                Palette.CreateLitMaterial("M_WallCoral", Palette.BuildingCoral, 0.28f, 0.0f),
                Palette.CreateLitMaterial("M_WallTeal", Palette.BuildingTeal, 0.28f, 0.0f),
                Palette.CreateLitMaterial("M_WallMint", Palette.BuildingMint, 0.28f, 0.0f),
            };

            // Sun Light
            var lightGo = new GameObject("SunLight");
            var dirLight = lightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = Palette.KeySunWarm;
            dirLight.intensity = 1.65f;
            dirLight.shadows = LightShadows.Soft;
            lightGo.transform.rotation = Quaternion.Euler(46f, -34f, 0f);

            // World Root
            var world = new GameObject("WiretownWorld");

            // Plaza & Road
            CreateBox("PlazaGround", world.transform, new Vector3(0f, -0.25f, 4f), new Vector3(68f, 0.5f, 76f), matSidewalk);
            CreateBox("MainRoad", world.transform, new Vector3(0f, -0.02f, 4f), new Vector3(16f, 0.08f, 68f), matAsphalt);
            CreateBox("PlazaCircleBase", world.transform, new Vector3(0f, 0.02f, 6f), new Vector3(13f, 0.10f, 13f), matCurb);
            for (float z = -22f; z <= 28f; z += 5.5f)
            {
                if (Mathf.Abs(z - 6f) < 6f) continue;
                CreateBox($"LaneDash_{z}", world.transform, new Vector3(0f, 0.03f, z), new Vector3(0.28f, 0.03f, 2.5f), matMark);
            }

            // Perimeter Stylized Buildings framing the central Spire
            BuildPerimeterBuildings(world.transform, wallMats, matRoof, matWindow, matConcrete);

            // Central Wiretown Spire + MegaTangleTower
            var spireGo = new GameObject("WiretownSpire");
            spireGo.transform.position = new Vector3(0f, 0f, 6f);
            CreateBox("Pedestal", spireGo.transform, new Vector3(0f, 0.45f, 0f), new Vector3(3.4f, 0.9f, 3.4f), matConcrete);
            CreateCylinder("SpireMast", spireGo.transform, new Vector3(0f, 7.6f, 0f), new Vector3(0.55f, 7.2f, 0.55f), matSteel);
            CreateBox("CrossArmLow", spireGo.transform, new Vector3(0f, 4.2f, 0f), new Vector3(3.2f, 0.24f, 0.24f), matSteelBright);
            CreateBox("CrossArmMid", spireGo.transform, new Vector3(0f, 8.2f, 0f), new Vector3(2.8f, 0.24f, 0.24f), matSteelBright);
            CreateBox("CrossArmHigh", spireGo.transform, new Vector3(0f, 12.2f, 0f), new Vector3(2.2f, 0.24f, 0.24f), matSteelBright);

            var crystalGo = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crystalGo.name = "CoreCrystal";
            crystalGo.transform.SetParent(spireGo.transform, false);
            crystalGo.transform.localPosition = new Vector3(0f, 15.1f, 0f);
            crystalGo.transform.localScale = Vector3.one * 1.45f;
            crystalGo.GetComponent<Renderer>().sharedMaterial = matCoreGlow;
            Object.DestroyImmediate(crystalGo.GetComponent<Collider>());

            var megaTower = spireGo.AddComponent<MegaTangleTower>();
            megaTower.CoreCrystal = crystalGo.transform;
            megaTower.CoreRenderer = crystalGo.GetComponent<Renderer>();

            // 4 StreetLamps around plaza
            var lampsList = new List<StreetLampController>();
            Vector3[] lampPositions =
            {
                new Vector3(-9.2f, 0f, -2.5f),
                new Vector3(9.2f, 0f, -2.5f),
                new Vector3(-9.2f, 0f, 14.5f),
                new Vector3(9.2f, 0f, 14.5f)
            };
            for (int i = 0; i < lampPositions.Length; i++)
            {
                lampsList.Add(CreateStreetLamp(world.transform, $"StreetLamp_{i + 1}", lampPositions[i], matSteel, matCeramic));
            }

            // 3 Climbable Portable Ladders around the tower
            CreateLadder(world.transform, "Ladder_South", new Vector3(-2.4f, 0f, 2.2f), Quaternion.Euler(0f, 22f, 0f), matLadderYellow, matLadderAlum);
            CreateLadder(world.transform, "Ladder_East", new Vector3(3.5f, 0f, 6.2f), Quaternion.Euler(0f, -85f, 0f), matLadderYellow, matLadderAlum);
            CreateLadder(world.transform, "Ladder_West", new Vector3(-3.5f, 0f, 7.8f), Quaternion.Euler(0f, 95f, 0f), matLadderYellow, matLadderAlum);

            // Aim Aura Sphere (3D area-ripping visual sphere)
            var auraGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            auraGo.name = "AimAuraSphere";
            Object.DestroyImmediate(auraGo.GetComponent<Collider>());
            var auraMat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            auraMat.name = "M_AimAuraSphere";
            auraMat.SetFloat("_Surface", 1f);
            auraMat.SetFloat("_Blend", 0f);
            auraMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            auraMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            auraMat.SetInt("_ZWrite", 0);
            auraMat.renderQueue = 3000;
            auraMat.SetColor("_BaseColor", new Color(0.22f, 0.90f, 0.95f, 0.22f));
            auraGo.GetComponent<Renderer>().sharedMaterial = auraMat;
            auraGo.SetActive(false);

            // Player + Camera + 5-Tier 3D Tool Models
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 1.08f, -8.5f);
            var cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.9f;
            cc.radius = 0.36f;
            cc.center = Vector3.zero;
            var fps = playerGo.AddComponent<FirstPersonController>();
            fps.AimAuraSphere = auraGo.transform;

            var spoolTarget = new GameObject("SpoolTarget");
            spoolTarget.transform.SetParent(playerGo.transform, false);
            spoolTarget.transform.localPosition = new Vector3(0f, 0.95f, 0.35f);
            fps.SpoolTarget = spoolTarget.transform;

            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            camGo.transform.SetParent(playerGo.transform, false);
            camGo.transform.localPosition = new Vector3(0f, 0.68f, 0f);
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 68f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 180f;
            camGo.AddComponent<AudioListener>();
            fps.CameraTransform = camGo.transform;

            var toolRig = new GameObject("ToolRig");
            toolRig.transform.SetParent(camGo.transform, false);
            toolRig.transform.localPosition = new Vector3(0.32f, -0.26f, 0.56f);
            fps.ToolRigPivot = toolRig.transform;

            fps.ToolTierPivots = new Transform[5];
            fps.ToolTierPivots[0] = BuildTier1Gloves(toolRig.transform, matYellow, matGrip, matCeramic);
            fps.ToolTierPivots[1] = BuildTier2Pliers(toolRig.transform, matYellow, matSteelBright, matGrip);
            fps.ToolTierPivots[2] = BuildTier3Vacuum(toolRig.transform, matSteel, matCyanGlow, matYellow, matGrip);
            fps.ToolTierPivots[3] = BuildTier4Laser(toolRig.transform, matCeramic, matSteel, matCyanGlow, matGrip);
            fps.ToolTierPivots[4] = BuildTier5Plasma(toolRig.transform, matSteel, matCopper, matPlasmaGlow, matGrip);

            var beamMat = Palette.CreateLitMaterial("M_ToolBeam", Palette.AccentCyan, 0.8f, 0.1f, Palette.AccentCyan * 1.8f);
            var beam = toolRig.AddComponent<LineRenderer>();
            beam.positionCount = 2;
            beam.sharedMaterial = beamMat;
            beam.enabled = false;
            fps.ToolBeam = beam;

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
            loop.MegaTower = megaTower;
            loop.Hud = hud;
            loop.StreetLamps = lampsList.ToArray();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[WiretownSceneBuilder] Rebuilt incremental 3D Wiretown scene cleanly.");
        }

        private static void BuildPerimeterBuildings(Transform parent, Material[] wallMats, Material matRoof, Material matWindow, Material matConcrete)
        {
            Vector4[] buildings =
            {
                new Vector4(-19f, -10f, 9f, 11f),
                new Vector4(-19f, 5f, 10f, 14f),
                new Vector4(-19f, 20f, 9f, 10f),
                new Vector4(19f, -10f, 9f, 12f),
                new Vector4(19f, 5f, 10f, 13f),
                new Vector4(19f, 20f, 9f, 11f),
                new Vector4(-9f, 27f, 10f, 15f),
                new Vector4(9f, 27f, 10f, 12f),
                new Vector4(0f, 29f, 11f, 17f)
            };

            for (int i = 0; i < buildings.Length; i++)
            {
                var b = buildings[i];
                float h = b.w;
                float w = b.z;
                var wallMat = wallMats[i % wallMats.Length];
                var bGo = new GameObject($"Building_{i + 1}");
                bGo.transform.SetParent(parent, false);
                bGo.transform.position = new Vector3(b.x, 0f, b.y);

                CreateBox("Body", bGo.transform, new Vector3(0f, h * 0.5f, 0f), new Vector3(w, h, w), wallMat);
                CreateBox("Roof", bGo.transform, new Vector3(0f, h + 0.35f, 0f), new Vector3(w + 0.6f, 0.7f, w + 0.6f), matRoof);
                CreateBox("BaseTrim", bGo.transform, new Vector3(0f, 0.45f, 0f), new Vector3(w + 0.3f, 0.9f, w + 0.3f), matConcrete);

                float faceOffset = w * 0.5f + 0.05f;
                for (float wy = 2.8f; wy < h - 1.5f; wy += 3.1f)
                {
                    CreateBox($"Win_{wy}", bGo.transform, new Vector3(0f, wy, -faceOffset), new Vector3(w * 0.62f, 1.4f, 0.1f), matWindow);
                    CreateBox($"WinSide_{wy}", bGo.transform, new Vector3(b.x < 0 ? faceOffset : -faceOffset, wy, 0f), new Vector3(0.1f, 1.4f, w * 0.62f), matWindow);
                }
            }
        }

        private static StreetLampController CreateStreetLamp(Transform parent, string name, Vector3 pos, Material matPole, Material matCeramic)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            CreateCylinder("Post", go.transform, new Vector3(0f, 2.4f, 0f), new Vector3(0.18f, 2.4f, 0.18f), matPole);
            var bulbGo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            bulbGo.name = "Bulb";
            bulbGo.transform.SetParent(go.transform, false);
            bulbGo.transform.localPosition = new Vector3(0f, 4.95f, 0f);
            bulbGo.transform.localScale = Vector3.one * 0.55f;
            var bulbMat = Palette.CreateLitMaterial($"M_{name}_Bulb", Palette.Ceramic, 0.7f, 0.1f);
            var r = bulbGo.GetComponent<Renderer>();
            r.sharedMaterial = bulbMat;
            Object.DestroyImmediate(bulbGo.GetComponent<Collider>());

            var ptGo = new GameObject("PointLight");
            ptGo.transform.SetParent(go.transform, false);
            ptGo.transform.localPosition = new Vector3(0f, 4.7f, 0f);
            var pt = ptGo.AddComponent<Light>();
            pt.type = LightType.Point;
            pt.color = Palette.KeySunWarm;
            pt.range = 13f;
            pt.intensity = 0f;

            var ctrl = go.AddComponent<StreetLampController>();
            ctrl.BulbRenderer = r;
            ctrl.PointLight = pt;
            return ctrl;
        }

        private static void CreateLadder(Transform parent, string name, Vector3 pos, Quaternion rot, Material railMat, Material rungMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = rot;

            var lad = go.AddComponent<LadderClimbable>();
            var tilt = new GameObject("Tilt");
            tilt.transform.SetParent(go.transform, false);
            tilt.transform.localRotation = Quaternion.Euler(lad.LeanAngleDeg, 0f, 0f);

            CreateBox("RailLeft", tilt.transform, new Vector3(-lad.Width * 0.5f, lad.Height * 0.5f, 0f), new Vector3(0.08f, lad.Height, 0.08f), railMat);
            CreateBox("RailRight", tilt.transform, new Vector3(lad.Width * 0.5f, lad.Height * 0.5f, 0f), new Vector3(0.08f, lad.Height, 0.08f), railMat);
            for (int r = 0; r < 10; r++)
            {
                float y = 0.35f + r * ((lad.Height - 0.5f) / 9f);
                CreateBox($"Rung_{r}", tilt.transform, new Vector3(0f, y, 0f), new Vector3(lad.Width, 0.06f, 0.06f), rungMat);
            }
        }

        private static Transform BuildTier1Gloves(Transform parent, Material matYellow, Material matGrip, Material matCeramic)
        {
            var root = new GameObject("Tier1_Gloves").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Cuff", root, new Vector3(0f, -0.02f, -0.10f), new Vector3(0.11f, 0.08f, 0.14f), matYellow);
            CreateBoxNoCol("Palm", root, new Vector3(0f, 0.0f, 0.02f), new Vector3(0.12f, 0.07f, 0.13f), matGrip);
            CreateBoxNoCol("Knuckles", root, new Vector3(0f, 0.01f, 0.11f), new Vector3(0.12f, 0.06f, 0.07f), matCeramic);
            return root;
        }

        private static Transform BuildTier2Pliers(Transform parent, Material matYellow, Material matSteel, Material matGrip)
        {
            var root = new GameObject("Tier2_HeavyPliers").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("HandleL", root, new Vector3(-0.04f, -0.02f, -0.04f), new Vector3(0.045f, 0.045f, 0.22f), matYellow, Quaternion.Euler(0f, -8f, 0f));
            CreateBoxNoCol("HandleR", root, new Vector3(0.04f, -0.02f, -0.04f), new Vector3(0.045f, 0.045f, 0.22f), matYellow, Quaternion.Euler(0f, 8f, 0f));
            CreateBoxNoCol("Pivot", root, new Vector3(0f, 0f, 0.09f), new Vector3(0.08f, 0.05f, 0.07f), matGrip);
            CreateBoxNoCol("JawL", root, new Vector3(-0.025f, 0f, 0.20f), new Vector3(0.035f, 0.06f, 0.16f), matSteel, Quaternion.Euler(0f, 10f, 0f));
            CreateBoxNoCol("JawR", root, new Vector3(0.025f, 0f, 0.20f), new Vector3(0.035f, 0.06f, 0.16f), matSteel, Quaternion.Euler(0f, -10f, 0f));
            return root;
        }

        private static Transform BuildTier3Vacuum(Transform parent, Material matSteel, Material matCyan, Material matYellow, Material matGrip)
        {
            var root = new GameObject("Tier3_VacuumCannon").transform;
            root.SetParent(parent, false);
            CreateCylinderNoCol("Body", root, new Vector3(0f, 0f, 0.02f), new Vector3(0.15f, 0.16f, 0.15f), matYellow, Quaternion.Euler(90f, 0f, 0f));
            CreateCylinderNoCol("Nozzle", root, new Vector3(0f, 0f, 0.24f), new Vector3(0.18f, 0.10f, 0.18f), matCyan, Quaternion.Euler(90f, 0f, 0f));
            CreateBoxNoCol("Handle", root, new Vector3(0f, -0.10f, -0.05f), new Vector3(0.06f, 0.13f, 0.07f), matGrip);
            CreateBoxNoCol("TopRail", root, new Vector3(0f, 0.09f, 0.05f), new Vector3(0.06f, 0.04f, 0.22f), matSteel);
            return root;
        }

        private static Transform BuildTier4Laser(Transform parent, Material matCeramic, Material matSteel, Material matCyan, Material matGrip)
        {
            var root = new GameObject("Tier4_LaserCutter").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Frame", root, new Vector3(0f, 0f, 0.04f), new Vector3(0.10f, 0.11f, 0.34f), matCeramic);
            CreateBoxNoCol("Barrel", root, new Vector3(0f, 0.01f, 0.28f), new Vector3(0.06f, 0.06f, 0.24f), matSteel);
            CreateBoxNoCol("EnergyCore", root, new Vector3(0f, 0.05f, 0.14f), new Vector3(0.115f, 0.045f, 0.16f), matCyan);
            CreateBoxNoCol("Grip", root, new Vector3(0f, -0.10f, -0.05f), new Vector3(0.05f, 0.12f, 0.06f), matGrip);
            return root;
        }

        private static Transform BuildTier5Plasma(Transform parent, Material matSteel, Material matCopper, Material matPlasma, Material matGrip)
        {
            var root = new GameObject("Tier5_PlasmaShredder").transform;
            root.SetParent(parent, false);
            CreateBoxNoCol("Chassis", root, new Vector3(0f, 0f, 0.06f), new Vector3(0.16f, 0.16f, 0.38f), matSteel);
            CreateCylinderNoCol("CoilTop", root, new Vector3(0f, 0.09f, 0.22f), new Vector3(0.09f, 0.16f, 0.09f), matPlasma, Quaternion.Euler(90f, 0f, 0f));
            CreateBoxNoCol("SideCoilL", root, new Vector3(-0.10f, 0f, 0.26f), new Vector3(0.045f, 0.07f, 0.24f), matCopper);
            CreateBoxNoCol("SideCoilR", root, new Vector3(0.10f, 0f, 0.26f), new Vector3(0.045f, 0.07f, 0.24f), matCopper);
            CreateBoxNoCol("Grip", root, new Vector3(0f, -0.12f, -0.06f), new Vector3(0.06f, 0.14f, 0.07f), matGrip);
            return root;
        }

        private static void CreateBox(string name, Transform parent, Vector3 localPos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = scale;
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
