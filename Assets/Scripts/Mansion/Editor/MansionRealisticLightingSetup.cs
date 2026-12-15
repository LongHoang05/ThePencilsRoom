using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ThePencilRoom.Mansion.Editor
{
    /// <summary>
    /// Upgrades MansionMap.unity with a photorealistic URP lighting & PBR foundation:
    /// 1. Generates true PBR Normal Maps (*_Normal.png, TextureImporterType.NormalMap) from the 1950s textures
    ///    and assigns _BumpMap + _BumpScale to all Mansion URP Lit materials.
    /// 2. Marks static architecture & fixed props for ContributeGI / ReflectionProbeStatic / OccludeeStatic
    ///    (keeping dynamic doors, Doctor AI, pickups, and Player non-static).
    /// 3. Configures hero & room lights to Mixed mode with balanced Soft Shadows & realistic attenuation.
    /// 4. Places & bakes 6 Box-Projected ReflectionProbes across Floor 1 & Floor 2 so wood floors, brass,
    ///    tiles, and the Doctor's golden WPS1 sword reflect the actual room interior instead of default sky.
    /// 5. Places subtle URP DecalProjector grime/damp weathering decals & 3D pillar base/capital trim.
    /// 6. Refines Mansion50sPostProfile for crisp photorealistic contrast & subtle film grain (0.15).
    /// Completely isolated to MansionMap.unity — never modifies SampleScene.unity or PC_Renderer.asset.
    /// </summary>
    public static class MansionRealisticLightingSetup
    {
        private const string ScenePath = "Assets/Scenes/MansionMap.unity";
        private const string TexDir = "Assets/Art/Mansion/Textures1950s";
        private const string PostProfilePath = "Assets/Art/Mansion/Mansion50sPostProfile.asset";

        [MenuItem("Tools/The Pencil Room/Setup Realistic Lighting & Bake Probes (MansionMap)")]
        public static void SetupRealisticLightingInMansionMap()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath)
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            // 1. Generate & bind true PBR Normal Maps to all 1950s materials
            GenerateAndAssignNormalMaps();

            // 2. Mark static architectural groups for Baked/Mixed GI & Reflection Probes
            ConfigureStaticFlagsForMansion();

            // 3. Configure realistic Mixed lighting + selective Soft Shadows (balanced for high FPS)
            ConfigureRealisticLights();

            // 4. Create / replace Mansion_RealisticLighting group (6 Box-Projected Reflection Probes + Decals + Pillar Trim)
            var root = GameObject.Find("MansionMap_Root")?.transform;
            var existing = GameObject.Find("Mansion_RealisticLighting");
            if (existing != null) Object.DestroyImmediate(existing);

            var lightRigRoot = new GameObject("Mansion_RealisticLighting").transform;
            if (root != null) lightRigRoot.SetParent(root, false);

            var probes = BuildReflectionProbes(lightRigRoot);
            BuildWeatheringDecals(lightRigRoot);
            BuildFoyerArchitecturalTrim(lightRigRoot);

            // 5. Refine Post-Processing for crisp photorealistic look (lower grain so PBR normals shine!)
            RefinePostProcessingForRealism();

            // 6. Configure LightingSettings for clean GPU/CPU Progressive Lightmap baking whenever user hits Generate Lighting
            ConfigureMansionLightingEnvironment();

            // 7. Bake all 6 Reflection Probes immediately so reflections are live right away!
            BakeReflectionProbes(probes);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"[MansionRealisticLightingSetup] Configured PBR Normal Maps, Static GI, Mixed Soft Shadows, {probes.Length} baked Box-Projected ReflectionProbes, and URP weathering Decals in {ScenePath}!");
        }

        private static void GenerateAndAssignNormalMaps()
        {
            var entries = new (string texName, string[] matPaths, float strength, float bumpScale)[]
            {
                ("T_50s_WallWainscot.png",   new[] { "Assets/Art/Mansion/M_Mansion_Wall.mat", "Assets/Art/Mansion/M_Mansion_OuterWall.mat" }, 3.4f, 0.95f),
                ("T_50s_WallpaperUpper.png", new[] { "Assets/Art/Mansion/M_Mansion_WallUpper.mat" }, 2.2f, 0.70f),
                ("T_50s_WoodParquet.png",    new[] { "Assets/Art/Mansion/M_Mansion_Wood.mat", "Assets/Art/Mansion/M_Mansion_Hall.mat" }, 3.8f, 1.05f),
                ("T_50s_CheckerTile.png",    new[] { "Assets/Art/Mansion/M_Mansion_Floor.mat", "Assets/Art/Mansion/M_Mansion_SafeGreen.mat" }, 4.2f, 1.00f),
                ("T_50s_Linoleum.png",       new[] { "Assets/Art/Mansion/M_Mansion_DangerRed.mat" }, 2.6f, 0.80f),
                ("T_50s_CarpetRunner.png",   new[] { "Assets/Art/Mansion/M_Mansion_CarpetRed.mat" }, 3.0f, 0.85f),
                ("T_50s_CeilingPlaster.png", new[] { "Assets/Art/Mansion/M_Mansion_Ceiling.mat" }, 3.2f, 0.90f),
                ("T_50s_PanelDoor.png",      new[] { "Assets/Art/Mansion/M_Mansion_DoorUnlocked.mat", "Assets/Art/Mansion/M_Mansion_DoorLocked.mat" }, 4.0f, 1.10f),
            };

            foreach (var e in entries)
            {
                string srcAsset = $"{TexDir}/{e.texName}";
                string srcFull = Path.Combine(Directory.GetCurrentDirectory(), srcAsset.Replace('/', Path.DirectorySeparatorChar));
                if (!File.Exists(srcFull)) continue;

                string normName = Path.GetFileNameWithoutExtension(e.texName) + "_Normal.png";
                string normAsset = $"{TexDir}/{normName}";
                string normFull = Path.Combine(Directory.GetCurrentDirectory(), normAsset.Replace('/', Path.DirectorySeparatorChar));

                // Read source PNG bytes directly (no need to make source texture readable in importer)
                var srcTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                srcTex.LoadImage(File.ReadAllBytes(srcFull));
                var normTex = BuildNormalMapFromHeight(srcTex, e.strength);
                File.WriteAllBytes(normFull, normTex.EncodeToPNG());
                Object.DestroyImmediate(srcTex);
                Object.DestroyImmediate(normTex);

                AssetDatabase.ImportAsset(normAsset, ImportAssetOptions.ForceUpdate);
                var imp = AssetImporter.GetAtPath(normAsset) as TextureImporter;
                if (imp != null)
                {
                    imp.textureType = TextureImporterType.NormalMap;
                    imp.wrapModeU = TextureWrapMode.Repeat;
                    imp.wrapModeV = e.texName.Contains("Wainscot") || e.texName.Contains("PanelDoor")
                        ? TextureWrapMode.Clamp
                        : TextureWrapMode.Repeat;
                    imp.anisoLevel = 8;
                    imp.SaveAndReimport();
                }

                var loadedNorm = AssetDatabase.LoadAssetAtPath<Texture2D>(normAsset);
                if (loadedNorm == null) continue;

                foreach (var matPath in e.matPaths)
                {
                    var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                    if (mat == null) continue;
                    mat.EnableKeyword("_NORMALMAP");
                    if (mat.HasProperty("_BumpMap")) mat.SetTexture("_BumpMap", loadedNorm);
                    if (mat.HasProperty("_BumpScale")) mat.SetFloat("_BumpScale", e.bumpScale);
                    EditorUtility.SetDirty(mat);
                }
            }
        }

        private static Texture2D BuildNormalMapFromHeight(Texture2D src, float strength)
        {
            int w = src.width;
            int h = src.height;
            Color[] pixels = src.GetPixels();
            float[] lum = new float[w * h];
            for (int i = 0; i < pixels.Length; i++)
                lum[i] = pixels[i].r * 0.299f + pixels[i].g * 0.587f + pixels[i].b * 0.114f;

            var norm = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var outPx = new Color32[w * h];

            for (int y = 0; y < h; y++)
            {
                int ym = (y - 1 + h) % h;
                int yp = (y + 1) % h;
                for (int x = 0; x < w; x++)
                {
                    int xm = (x - 1 + w) % w;
                    int xp = (x + 1) % w;

                    // Sobel 3x3 gradient for crisp, low-noise PBR normal map
                    float tl = lum[yp * w + xm];
                    float t  = lum[yp * w + x];
                    float tr = lum[yp * w + xp];
                    float l  = lum[y * w + xm];
                    float r  = lum[y * w + xp];
                    float bl = lum[ym * w + xm];
                    float b  = lum[ym * w + x];
                    float br = lum[ym * w + xp];

                    float dx = (tr + 2f * r + br) - (tl + 2f * l + bl);
                    float dy = (tl + 2f * t + tr) - (bl + 2f * b + br);

                    Vector3 n = new Vector3(-dx * strength, -dy * strength, 1.0f).normalized;
                    outPx[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f),
                        255);
                }
            }
            norm.SetPixels32(outPx);
            norm.Apply();
            return norm;
        }

        private static void ConfigureStaticFlagsForMansion()
        {
            string[] staticGroupNames =
            {
                "Shell_F1", "Walls_F1", "Props_F1",
                "Shell_F2", "Walls_F2", "Props_F2",
                "Stairs_Root", "Mansion_1950s_Decor"
            };

            StaticEditorFlags flags = StaticEditorFlags.ContributeGI
                                      | StaticEditorFlags.ReflectionProbeStatic
                                      | StaticEditorFlags.OccluderStatic
                                      | StaticEditorFlags.OccludeeStatic
                                      | StaticEditorFlags.BatchingStatic;

            foreach (var groupName in staticGroupNames)
            {
                var grp = GameObject.Find(groupName);
                if (grp == null) continue;
                foreach (var tr in grp.GetComponentsInChildren<Transform>(true))
                {
                    // Skip flickering lights & global volume
                    if (tr.GetComponent<MansionFlickerLight>() != null || tr.GetComponent<Volume>() != null)
                        continue;
                    GameObjectUtility.SetStaticEditorFlags(tr.gameObject, flags);
                }
            }
        }

        private static void ConfigureRealisticLights()
        {
            var lights = Object.FindObjectsByType<Light>();
            foreach (var lt in lights)
            {
                if (lt == null) continue;
                string n = lt.gameObject.name;

                // Skip player's dynamic flashlight and power switch indicator
                if (n.Contains("Flashlight") || n.Contains("Indicator"))
                    continue;

                // Keep flickering corridor sconces Realtime (no shadow maps so URP 2048 shadow atlas stays razor sharp!)
                if (lt.GetComponent<MansionFlickerLight>() != null)
                {
                    lt.lightmapBakeType = LightmapBakeType.Realtime;
                    lt.shadows = LightShadows.None;
                    continue;
                }

                // Hero Chandeliers & Primary Foyer/Dining Moonlight Windows: Mixed + Soft Shadows
                // (keeps active punctual shadow count lean so URP never downscales the shadow atlas!)
                if (n.Contains("Chandelier") || (n.Contains("Moonlight") && (lt.transform.parent != null && (lt.transform.parent.name.Contains("Foyer") || lt.transform.parent.name.Contains("Balcony")))))
                {
                    lt.lightmapBakeType = LightmapBakeType.Mixed;
                    lt.shadows = LightShadows.Soft;
                    lt.shadowStrength = 0.82f;
                    lt.shadowBias = 0.03f;
                    lt.shadowNormalBias = 0.3f;
                }
                else if (lt.type == LightType.Point || lt.type == LightType.Spot)
                {
                    // Room fill & corridor sconces: Mixed GI + crisp PBR normal specular without flooding the shadow atlas
                    lt.lightmapBakeType = LightmapBakeType.Mixed;
                    lt.shadows = LightShadows.None;
                }
                EditorUtility.SetDirty(lt);
            }
        }

        private static ReflectionProbe[] BuildReflectionProbes(Transform parent)
        {
            var specs = new (string name, Vector3 pos, Vector3 boxSize)[]
            {
                ("ReflProbe_F1_MainFoyer",    new Vector3(  0.0f, 2.0f, -6.5f), new Vector3(17f, 4.4f, 16f)),
                ("ReflProbe_F1_WestWing",     new Vector3(-14.0f, 2.0f,  0.5f), new Vector3(13f, 4.4f, 28f)),
                ("ReflProbe_F1_EastWing",     new Vector3( 14.0f, 2.0f,  0.5f), new Vector3(13f, 4.4f, 28f)),
                ("ReflProbe_F1_NorthCorr",    new Vector3(  0.0f, 2.0f,  8.5f), new Vector3(24f, 4.4f, 12f)),
                ("ReflProbe_F2_GrandGallery", new Vector3(  0.0f, 6.2f, -2.0f), new Vector3(24f, 4.4f, 28f)),
                ("ReflProbe_F2_EastWestWings",new Vector3( 14.5f, 6.2f, -4.0f), new Vector3(13f, 4.4f, 28f)),
            };

            var result = new ReflectionProbe[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var go = new GameObject(specs[i].name);
                go.transform.SetParent(parent, false);
                go.transform.position = specs[i].pos;

                var rp = go.AddComponent<ReflectionProbe>();
                rp.mode = ReflectionProbeMode.Baked;
                rp.boxProjection = true;
                rp.size = specs[i].boxSize;
                rp.resolution = 256;
                rp.hdr = true;
                rp.intensity = 1.0f;
                rp.blendDistance = 1.5f;
                rp.clearFlags = ReflectionProbeClearFlags.SolidColor;
                rp.backgroundColor = new Color(0.03f, 0.035f, 0.045f);
                rp.nearClipPlane = 0.2f;
                rp.farClipPlane = 32f;
                result[i] = rp;
            }
            return result;
        }

        private static void BakeReflectionProbes(ReflectionProbe[] probes)
        {
            string probeDir = "Assets/Art/Mansion/ReflectionProbes";
            EnsureDir(probeDir);

            for (int i = 0; i < probes.Length; i++)
            {
                if (probes[i] == null) continue;
                string exrPath = $"{probeDir}/{probes[i].name}.exr";
                Lightmapping.BakeReflectionProbe(probes[i], exrPath);
            }
            AssetDatabase.Refresh();
        }

        private static void BuildWeatheringDecals(Transform parent)
        {
            var matGrime = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_Decal_GraphiteGrime.mat");
            var matRust  = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Materials/M_Decal_OilRust.mat");
            if (matGrime == null && matRust == null) return;

            var grp = new GameObject("WeatheringDecals_1950s").transform;
            grp.SetParent(parent, false);

            // Subtle floor wear & damp stain decals near entrances, corners, kitchen, and lab
            var placements = new (string name, Vector3 pos, Vector3 euler, Vector3 size, Material mat, float opacity)[]
            {
                ("Decal_FoyerWear",       new Vector3(  0.0f, 0.04f, -12.6f), new Vector3(90f, 15f, 0f),  new Vector3(3.2f, 2.2f, 0.4f), matGrime, 0.42f),
                ("Decal_StairFootWear",   new Vector3(  0.0f, 0.04f,  -6.2f), new Vector3(90f, -8f, 0f),  new Vector3(2.8f, 1.8f, 0.4f), matGrime, 0.38f),
                ("Decal_WestCorrDamp",    new Vector3( -9.4f, 0.04f,  -2.5f), new Vector3(90f, 40f, 0f),  new Vector3(2.4f, 2.4f, 0.4f), matRust,  0.35f),
                ("Decal_EastCorrDamp",    new Vector3(  9.4f, 0.04f,   2.8f), new Vector3(90f, -25f, 0f), new Vector3(2.4f, 2.4f, 0.4f), matRust,  0.35f),
                ("Decal_KitchenGrime",    new Vector3(-16.2f, 0.04f,  11.8f), new Vector3(90f, 12f, 0f),  new Vector3(2.8f, 2.8f, 0.4f), matGrime, 0.45f),
                ("Decal_LabStain",        new Vector3( 15.2f, 4.24f,  -9.8f), new Vector3(90f, 55f, 0f),  new Vector3(3.0f, 2.6f, 0.4f), matRust,  0.50f),
                ("Decal_F2GalleryWear",   new Vector3(  0.0f, 4.24f,   1.6f), new Vector3(90f, 0f, 0f),   new Vector3(2.8f, 2.0f, 0.4f), matGrime, 0.36f),
            };

            foreach (var p in placements)
            {
                if (p.mat == null) continue;
                var dGo = new GameObject(p.name);
                dGo.transform.SetParent(grp, false);
                dGo.transform.position = p.pos;
                dGo.transform.rotation = Quaternion.Euler(p.euler);

                var proj = dGo.AddComponent<DecalProjector>();
                proj.material = p.mat;
                proj.size = p.size;
                proj.fadeFactor = p.opacity;
                proj.drawDistance = 35f;
            }
        }

        private static void BuildFoyerArchitecturalTrim(Transform parent)
        {
            var matDark = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Mansion/M_Mansion_PropDark.mat");
            var matBrass = AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Mansion/M_Mansion_50sBrass.mat");
            if (matDark == null) return;

            var grp = new GameObject("ArchitecturalTrim_Foyer").transform;
            grp.SetParent(parent, false);

            // Add classical plinth bases & ceiling capitals on the 4 Main Foyer stone pillars so edges look beveled & architectural!
            Vector3[] pillarBases =
            {
                new Vector3(-4.2f, 0f,  -6.5f),
                new Vector3( 4.2f, 0f,  -6.5f),
                new Vector3(-4.2f, 0f, -11.2f),
                new Vector3( 4.2f, 0f, -11.2f),
            };

            for (int i = 0; i < pillarBases.Length; i++)
            {
                Vector3 b = pillarBases[i];
                MakeStaticBox($"PillarPlinth_{i}",  grp, b + Vector3.up * 0.22f, new Vector3(0.84f, 0.44f, 0.84f), matDark);
                MakeStaticBox($"PillarTrimB_{i}",   grp, b + Vector3.up * 0.48f, new Vector3(0.74f, 0.08f, 0.74f), matBrass ?? matDark);
                MakeStaticBox($"PillarCapital_{i}", grp, b + Vector3.up * 3.74f, new Vector3(0.86f, 0.30f, 0.86f), matDark);
                MakeStaticBox($"PillarTrimT_{i}",   grp, b + Vector3.up * 3.55f, new Vector3(0.74f, 0.08f, 0.74f), matBrass ?? matDark);
            }

            // Wooden staircase handrail bannisters flanking Grand Central Staircase
            MakeStaticBox("GrandStair_NewelL", grp, new Vector3(-1.62f, 0.58f, -5.50f), new Vector3(0.18f, 1.16f, 0.18f), matDark);
            MakeStaticBox("GrandStair_NewelR", grp, new Vector3( 1.62f, 0.58f, -5.50f), new Vector3(0.18f, 1.16f, 0.18f), matDark);
            MakeStaticBox("GrandStair_CapL",   grp, new Vector3(-1.62f, 1.22f, -5.50f), new Vector3(0.22f, 0.12f, 0.22f), matBrass ?? matDark);
            MakeStaticBox("GrandStair_CapR",   grp, new Vector3( 1.62f, 1.22f, -5.50f), new Vector3(0.22f, 0.12f, 0.22f), matBrass ?? matDark);
        }

        private static void MakeStaticBox(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var pb = ShapeGenerator.GenerateCube(PivotLocation.Center, size);
            pb.name = name;
            pb.transform.SetParent(parent, false);
            pb.transform.position = pos;
            pb.ToMesh();
            pb.Refresh();
            var mr = pb.GetComponent<MeshRenderer>();
            if (mr != null && mat != null) mr.sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(pb.gameObject,
                StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic);
        }

        private static void RefinePostProcessingForRealism()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PostProfilePath);
            if (profile == null) return;

            if (profile.TryGet<FilmGrain>(out var grain))
            {
                // Finer grain so PBR normal maps & reflections stay razor sharp
                grain.intensity.value = 0.15f;
                grain.response.value = 0.80f;
            }
            if (profile.TryGet<ColorAdjustments>(out var col))
            {
                col.postExposure.value = 0.35f;
                col.contrast.value = 16f;
                col.saturation.value = -14f;
            }
            if (profile.TryGet<Bloom>(out var bloom))
            {
                bloom.threshold.value = 1.0f;
                bloom.intensity.value = 0.30f;
            }
            EditorUtility.SetDirty(profile);
        }

        private static void ConfigureMansionLightingEnvironment()
        {
            // Set realistic indoor dark reflection & shadow environment
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1.0f;
            RenderSettings.subtractiveShadowColor = new Color(0.08f, 0.09f, 0.12f);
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
