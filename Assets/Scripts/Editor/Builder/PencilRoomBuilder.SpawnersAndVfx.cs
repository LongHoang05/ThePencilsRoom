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
        private static WorkStation SpawnStation(string name, Transform parent, Vector3 pos, StationKind kind, string label, Vector3 colSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0f, colSize.y * 0.5f, 0f);
            bc.size = colSize;

            var slot = new GameObject("SlotAnchor").transform;
            slot.SetParent(go.transform, false);
            slot.localPosition = new Vector3(0f, 0.96f, 0f);

            var ws = go.AddComponent<WorkStation>();
            ws.Kind = kind;
            ws.SlotAnchor = slot;
            // Diegetic UI: no floating 3D signs above stations; player sees HUD prompt on look + physical wall boards.
            return ws;
        }

        private static WorkStation CreateBenchStation(string name, Transform parent, Vector3 pos, StationKind kind, string label)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var bc = go.AddComponent<BoxCollider>();
            bc.isTrigger = true; // Raycast-only interaction trigger; physical blocking is handled strictly by the Workbench collider so player can stand flush at the table!
            bc.center = new Vector3(0f, 0.22f, 0f);
            bc.size = new Vector3(1.30f, 0.56f, 1.05f);

            var slot = new GameObject("SlotAnchor").transform;
            slot.SetParent(go.transform, false);
            slot.localPosition = new Vector3(0f, 0.04f, 0f);

            var ws = go.AddComponent<WorkStation>();
            ws.Kind = kind;
            ws.SlotAnchor = slot;
            ws.DustParticles = CreateDustEmitter(go.transform);
            // Diegetic UI: no floating 3D bench signs; rely on HUD interact prompt when looking at the station.
            return ws;
        }

        private static GameObject SpawnRawGlb(string path, Transform parent, Vector3 localPos, float scale, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return MakeBoxNoCol("FallbackRaw", parent, localPos, Vector3.one * 0.02f, MakeMat(Color.gray));
            var holder = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = rot;
            holder.transform.localScale = Vector3.one * scale;
            PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            return holder;
        }

        private static void CreateSupplyCrate(string name, Transform parent, Vector3 pos, StationKind kind, string label, string glbPath, Quaternion? rot = null)
        {
            var ws = SpawnStation(name, parent, pos, kind, label, new Vector3(1.2f, 1.15f, 1.2f));
            SpawnGlb("Assets/Art/Models/SM_Wood_Pallet.glb", ws.transform, Vector3.zero, 1.18f, Quaternion.identity);
            SpawnGlb(glbPath, ws.transform, new Vector3(0f, 0.14f, 0f), 0.85f, rot ?? Quaternion.identity);
        }

        private static GameObject SpawnLoreProp(string name, Transform parent, Vector3 pos, int idx, string label)
        {
            var ws = SpawnStation(name, parent, pos, StationKind.LoreClueProp, "", new Vector3(0.6f, 0.45f, 0.6f));
            ws.LoreIndex = idx;
            string glb = idx switch
            {
                0 or 1 => "Assets/Art/Models/SM_Lore_BurntPhotoNote.glb",
                2 => "Assets/Art/Models/SM_Lore_OldInspectBook.glb",
                3 => "Assets/Art/Models/SM_Lore_ClipboardNote.glb",
                4 => "Assets/Art/Models/SM_Lore_TapeRecorder.glb",
                _ => "Assets/Art/Models/SM_Lore_DossierFolder.glb"
            };
            float sz = idx switch { 2 => 0.34f, 3 or 4 => 0.30f, 5 => 0.28f, _ => 0.24f };
            SpawnGlb(glb, ws.transform, Vector3.zero, sz, Quaternion.Euler(0f, 180f, 0f));
            return ws.gameObject;
        }

        private static Renderer CreateLampBead(string name, Transform parent, Vector3 localPos)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = Vector3.one * 0.16f;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = MakeMat(Color.green, 0.8f, 0f, Color.green);
            return r;
        }

        private static ParticleSystem CreateDustEmitter(Transform parent)
        {
            var go = new GameObject("DustParticles");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.09f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main;
            m.playOnAwake = false; m.loop = false;
            m.startLifetime = 0.52f; m.startSpeed = 1.45f; m.startSize = 0.018f;
            m.gravityModifier = 0.78f;
            m.startColor = new Color(0.84f, 0.66f, 0.42f);
            var sh = ps.shape;
            sh.enabled = true;
            sh.shapeType = ParticleSystemShapeType.Cone;
            sh.angle = 36f;
            sh.radius = 0.04f;
            var em = ps.emission; em.enabled = false;
            return ps;
        }

        private static void CreateFurnaceFireVFX(Transform parent, Vector3 localPos, out ParticleSystem flamePs, out ParticleSystem emberPs, out ParticleSystem overheatSmokePs)
        {
            // Persistent soft radial glow particle texture + URP Particles/Unlit additive material
            const string texPath = "Assets/Art/Textures/T_SoftFireParticle.png";
            var glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            if (glowTex == null)
            {
                const int sz = 64;
                var t2d = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
                float half = (sz - 1) * 0.5f;
                var px = new Color32[sz * sz];
                for (int y = 0; y < sz; y++)
                {
                    for (int x = 0; x < sz; x++)
                    {
                        float d = Vector2.Distance(new Vector2(x, y), new Vector2(half, half)) / half;
                        float a = Mathf.Pow(Mathf.Clamp01(1f - d), 2.1f);
                        px[y * sz + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
                    }
                }
                t2d.SetPixels32(px);
                t2d.Apply();
                System.IO.Directory.CreateDirectory("Assets/Art/Textures");
                System.IO.File.WriteAllBytes(texPath, t2d.EncodeToPNG());
                Object.DestroyImmediate(t2d);
                AssetDatabase.ImportAsset(texPath, ImportAssetOptions.ForceSynchronousImport);
                var imp = AssetImporter.GetAtPath(texPath) as TextureImporter;
                if (imp != null) { imp.alphaIsTransparency = true; imp.SaveAndReimport(); }
                glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            }

            // Force URP Particle shader on flameMat in case an old cached Built-in shader material existed on disk!
            const string matPath = "Assets/Art/Materials/M_FurnaceFlameParticle.mat";
            var flameMat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            Shader pShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                          ?? Shader.Find("Universal Render Pipeline/Unlit");
            if (flameMat == null)
            {
                flameMat = new Material(pShader);
                System.IO.Directory.CreateDirectory("Assets/Art/Materials");
                AssetDatabase.CreateAsset(flameMat, matPath);
            }
            if (pShader != null && flameMat.shader != pShader)
                flameMat.shader = pShader;
            if (flameMat.HasProperty("_Surface")) flameMat.SetFloat("_Surface", 1f);
            if (flameMat.HasProperty("_Blend")) flameMat.SetFloat("_Blend", 1f); // Additive
            if (flameMat.HasProperty("_SrcBlend")) flameMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (flameMat.HasProperty("_DstBlend")) flameMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.One);
            if (flameMat.HasProperty("_ZWrite")) flameMat.SetFloat("_ZWrite", 0f);
            flameMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            flameMat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            flameMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            if (glowTex != null)
            {
                if (flameMat.HasProperty("_BaseMap")) flameMat.SetTexture("_BaseMap", glowTex);
                if (flameMat.HasProperty("_MainTex")) flameMat.SetTexture("_MainTex", glowTex);
            }
            if (flameMat.HasProperty("_BaseColor")) flameMat.SetColor("_BaseColor", Color.white);
            if (flameMat.HasProperty("_Color")) flameMat.SetColor("_Color", Color.white);
            EditorUtility.SetDirty(flameMat);
            AssetDatabase.SaveAssets();

            // 1. Rising warm orange-yellow flame wisps inside firebox
            var fGo = new GameObject("Furnace_FlameVFX");
            fGo.transform.SetParent(parent, false);
            fGo.transform.localPosition = localPos;
            flamePs = fGo.AddComponent<ParticleSystem>();
            var fMain = flamePs.main;
            fMain.loop = true;
            fMain.playOnAwake = true;
            fMain.startLifetime = new ParticleSystem.MinMaxCurve(0.42f, 0.78f);
            fMain.startSpeed = new ParticleSystem.MinMaxCurve(0.22f, 0.52f);
            fMain.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            fMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.72f, 0.18f, 0.88f), new Color(1.0f, 0.34f, 0.05f, 0.82f));
            fMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            fMain.maxParticles = 80;
            var fEm = flamePs.emission;
            fEm.rateOverTime = 16f;
            var fShape = flamePs.shape;
            fShape.shapeType = ParticleSystemShapeType.Box;
            fShape.scale = new Vector3(0.32f, 0.04f, 0.24f);
            var fSol = flamePs.sizeOverLifetime;
            fSol.enabled = true;
            fSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1.0f, 1f, 0.15f));
            var fRend = fGo.GetComponent<ParticleSystemRenderer>();
            fRend.sharedMaterial = flameMat;

            // 2. Tiny glowing orange-gold rising embers & sparks
            var eGo = new GameObject("Furnace_EmberVFX");
            eGo.transform.SetParent(parent, false);
            eGo.transform.localPosition = localPos + new Vector3(0f, 0.04f, -0.02f);
            emberPs = eGo.AddComponent<ParticleSystem>();
            var eMain = emberPs.main;
            eMain.loop = true;
            eMain.playOnAwake = true;
            eMain.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            eMain.startSpeed = new ParticleSystem.MinMaxCurve(0.18f, 0.45f);
            eMain.startSize = new ParticleSystem.MinMaxCurve(0.012f, 0.028f);
            eMain.startColor = new ParticleSystem.MinMaxGradient(new Color(1.0f, 0.85f, 0.35f, 1f), new Color(1.0f, 0.35f, 0.06f, 0.95f));
            eMain.gravityModifier = -0.06f;
            eMain.simulationSpace = ParticleSystemSimulationSpace.World;
            eMain.maxParticles = 60;
            var eEm = emberPs.emission;
            eEm.rateOverTime = 9f;
            var eShape = emberPs.shape;
            eShape.shapeType = ParticleSystemShapeType.Box;
            eShape.scale = new Vector3(0.34f, 0.06f, 0.22f);
            var eNoise = emberPs.noise;
            eNoise.enabled = true;
            eNoise.strength = 0.22f;
            eNoise.frequency = 1.4f;
            var eRend = eGo.GetComponent<ParticleSystemRenderer>();
            eRend.sharedMaterial = flameMat;

            // 3. Dark Black Overheat Smoke billowing out of door slats whenever temperature exceeds 550°C (Red Zone!)
            const string smokeMatPath = "Assets/Art/Materials/M_FurnaceOverheatSmoke.mat";
            var smokeMat = AssetDatabase.LoadAssetAtPath<Material>(smokeMatPath);
            if (smokeMat == null)
            {
                Shader sShader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                              ?? Shader.Find("Particles/Standard Unlit")
                              ?? Shader.Find("Sprites/Default");
                smokeMat = new Material(sShader);
                if (smokeMat.HasProperty("_Surface")) smokeMat.SetFloat("_Surface", 1f);
                if (smokeMat.HasProperty("_Blend")) smokeMat.SetFloat("_Blend", 0f); // Alpha blend for dark smoke!
                if (smokeMat.HasProperty("_SrcBlend")) smokeMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (smokeMat.HasProperty("_DstBlend")) smokeMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (smokeMat.HasProperty("_ZWrite")) smokeMat.SetFloat("_ZWrite", 0f);
                smokeMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                smokeMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                if (glowTex != null)
                {
                    if (smokeMat.HasProperty("_BaseMap")) smokeMat.SetTexture("_BaseMap", glowTex);
                    if (smokeMat.HasProperty("_MainTex")) smokeMat.SetTexture("_MainTex", glowTex);
                }
                if (smokeMat.HasProperty("_BaseColor")) smokeMat.SetColor("_BaseColor", Color.white);
                if (smokeMat.HasProperty("_Color")) smokeMat.SetColor("_Color", Color.white);
                AssetDatabase.CreateAsset(smokeMat, smokeMatPath);
                AssetDatabase.SaveAssets();
            }

            var sGo = new GameObject("Furnace_OverheatSmokeVFX");
            sGo.transform.SetParent(parent, false);
            sGo.transform.localPosition = localPos + new Vector3(0f, 0.34f, -0.34f);
            overheatSmokePs = sGo.AddComponent<ParticleSystem>();
            var sMain = overheatSmokePs.main;
            sMain.loop = true;
            sMain.playOnAwake = true;
            sMain.startLifetime = new ParticleSystem.MinMaxCurve(1.4f, 2.5f);
            sMain.startSpeed = new ParticleSystem.MinMaxCurve(0.24f, 0.55f);
            sMain.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.30f);
            sMain.startColor = new ParticleSystem.MinMaxGradient(new Color(0.08f, 0.08f, 0.09f, 0.78f), new Color(0.18f, 0.16f, 0.15f, 0.55f));
            sMain.gravityModifier = -0.14f;
            sMain.simulationSpace = ParticleSystemSimulationSpace.World;
            sMain.maxParticles = 90;
            var sEm = overheatSmokePs.emission;
            sEm.rateOverTime = 0f; // Activated dynamically by FurnaceController when CurrentTemperatureC > 550°C
            var sShape = overheatSmokePs.shape;
            sShape.shapeType = ParticleSystemShapeType.Box;
            sShape.scale = new Vector3(0.42f, 0.14f, 0.08f);
            var sSol = overheatSmokePs.sizeOverLifetime;
            sSol.enabled = true;
            sSol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.65f, 1f, 2.1f));
            var sRend = sGo.GetComponent<ParticleSystemRenderer>();
            sRend.sharedMaterial = smokeMat;
        }

        private static TextMesh CreateSign(Transform parent, Vector3 localPos, string txt, float charSize = 0.013f)
        {
            var go = new GameObject("Sign_" + txt);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.text = txt;
            tm.characterSize = charSize;
            tm.fontSize = 34;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.95f, 0.88f, 0.62f);
            tm.fontStyle = FontStyle.Bold;
            return tm;
        }

        private static float GetVisualTopY(GameObject go, float fallbackY)
        {
            if (go == null) return fallbackY;
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs == null || rs.Length == 0) return fallbackY;
            float maxY = rs[0].bounds.max.y;
            for (int i = 1; i < rs.Length; i++)
                if (rs[i].bounds.max.y > maxY) maxY = rs[i].bounds.max.y;
            return maxY;
        }

        private static GameObject SpawnFittedBench(string path, Transform parent, Vector3 localPos, float targetW, float targetH, float targetD, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return MakeBoxNoCol("FallbackBench", parent, localPos + Vector3.up * (targetH * 0.5f), new Vector3(targetW, targetH, targetD), MakeMat(Color.gray));
            var holder = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = Quaternion.identity;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(c);

            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                // Scale on axis-aligned holder (identity rot) so Blender -90° X child rotation NEVER swaps Y/Z axes!
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                float sx = b.size.x > 0.001f ? targetW / b.size.x : 1f;
                float sy = b.size.y > 0.001f ? targetH / b.size.y : 1f;
                float sz = b.size.z > 0.001f ? targetD / b.size.z : 1f;
                holder.transform.localScale = new Vector3(sx, sy, sz);

                Bounds sb = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
                inst.transform.position += new Vector3(
                    holder.transform.position.x - sb.center.x,
                    holder.transform.position.y - sb.min.y,
                    holder.transform.position.z - sb.center.z);
            }
            // Rotate 180Y so Workbench_Drawer faces OUTWARD toward the player on every bench!
            holder.transform.localRotation = rot * Quaternion.Euler(0f, 180f, 0f);

            // Wire interactive wooden drawer animation (WorkshopDrawerController) + trigger collider on Workbench_Drawer!
            Transform drawerTr = null;
            foreach (Transform t in inst.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Workbench_Drawer", System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    drawerTr = t;
                    break;
                }
            }
            if (drawerTr != null)
            {
                var drawerCol = drawerTr.gameObject.AddComponent<BoxCollider>();
                drawerCol.isTrigger = true;
                var ctrl = holder.AddComponent<WorkshopDrawerController>();
                ctrl.AutoResolveDrawer();
            }

            return holder;
        }

        private static GameObject SpawnGlb(string path, Transform parent, Vector3 localPos, float targetHeight, Quaternion rot)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return MakeBoxNoCol("Fallback", parent, localPos, Vector3.one * targetHeight, MakeMat(Color.gray));
            var holder = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = rot;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, holder.transform);
            var rs = inst.GetComponentsInChildren<Renderer>(true);
            if (rs.Length > 0)
            {
                Bounds b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                float maxDim = Mathf.Max(0.001f, b.size.x, b.size.y, b.size.z);
                float sc = targetHeight / maxDim;
                inst.transform.localScale *= sc;
                Bounds sb = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
                inst.transform.position += new Vector3(
                    holder.transform.position.x - sb.center.x,
                    holder.transform.position.y - sb.min.y,
                    holder.transform.position.z - sb.center.z);
            }
            return holder;
        }

        /// <summary>
        /// Căn chỉnh kích thước thực tế qua Renderer.bounds.size về đúng kích thước X/Y/Z mục tiêu (m)
        /// và đặt đáy vật thể (bounds.min.y) chạm khít mặt sàn/bàn groundWorldY.
        /// </summary>
        private static void FitObjectToExactBounds(GameObject go, float targetX, float targetY, float targetZ, float groundWorldY)
        {
            if (go == null) return;
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float sx = (targetX > 0f && b.size.x > 0.0005f) ? targetX / b.size.x : 1f;
            float sy = (targetY > 0f && b.size.y > 0.0005f) ? targetY / b.size.y : 1f;
            float sz = (targetZ > 0f && b.size.z > 0.0005f) ? targetZ / b.size.z : 1f;
            go.transform.localScale = Vector3.Scale(go.transform.localScale, new Vector3(sx, sy, sz));
            Bounds sb = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
            go.transform.position += new Vector3(0f, groundWorldY - sb.min.y, 0f);
        }

        /// <summary>
        /// Scale đồng đều theo CẠNH DÀI NHẤT (Max) hoặc theo chiều cao Y (useHeightOnly=true),
        /// sau đó căn đáy vật thể (bounds.min.y) chạm khít groundWorldY.
        /// </summary>
        private static void FitObjectUniformAndGround(GameObject go, float targetMeters, float groundWorldY, bool useHeightOnly = false)
        {
            if (go == null) return;
            var rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0) return;
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float current = useHeightOnly ? b.size.y : Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (current > 0.0005f)
            {
                float factor = targetMeters / current;
                go.transform.localScale *= factor;
            }
            Bounds sb = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) sb.Encapsulate(rs[i].bounds);
            go.transform.position += new Vector3(0f, groundWorldY - sb.min.y, 0f);
        }

        private static GameObject MakeBox(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic);
            return go;
        }

        private static GameObject MakeBoxNoCol(string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = MakeBox(name, parent, pos, scale, mat);
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Light CreatePointLight(string name, Transform parent, Vector3 pos, Color col, float range, float intensity, LightmapBakeType bakeType = LightmapBakeType.Mixed)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Point;
            lt.lightmapBakeType = bakeType;
            lt.color = col;
            lt.range = range;
            lt.intensity = intensity;
            return lt;
        }

        private static Texture2D GetOrCreateConeGradientTex()
        {
            if (_coneGradTex != null) return _coneGradTex;
            const string path = "Assets/Art/Textures/T_LightCone_Grad.png";
            _coneGradTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (_coneGradTex != null) return _coneGradTex;

            var tex = new Texture2D(1, 32, TextureFormat.RGBA32, false);
            for (int y = 0; y < 32; y++)
            {
                float t = y / 31f; // y=0 bottom edge (alpha=0), y=31 top near bulb (alpha=1)
                float a = Mathf.Pow(t, 1.85f);
                tex.SetPixel(0, y, new Color(1f, 1f, 1f, a));
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti != null)
            {
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.alphaIsTransparency = true;
                ti.SaveAndReimport();
            }
            _coneGradTex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            return _coneGradTex;
        }

        private static void CreateLightCone(string name, Transform parent, Vector3 localPos, Quaternion rot, float topRadius, float bottomRadius, float height, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rot;

            int segs = 20;
            var mesh = new Mesh();
            var verts = new Vector3[(segs + 1) * 2];
            var uvs = new Vector2[verts.Length];
            var tris = new int[segs * 6];
            for (int i = 0; i <= segs; i++)
            {
                float ang = i * (2f * Mathf.PI / segs);
                float c = Mathf.Cos(ang), s = Mathf.Sin(ang);
                float u = i / (float)segs;
                verts[i] = new Vector3(c * topRadius, 0f, s * topRadius);
                verts[i + segs + 1] = new Vector3(c * bottomRadius, -height, s * bottomRadius);
                uvs[i] = new Vector2(u, 0.92f);
                uvs[i + segs + 1] = new Vector2(u, 0f);
            }
            for (int i = 0; i < segs; i++)
            {
                int t = i * 6;
                tris[t] = i; tris[t + 1] = i + 1; tris[t + 2] = i + segs + 1;
                tris[t + 3] = i + 1; tris[t + 4] = i + segs + 2; tris[t + 5] = i + segs + 1;
            }
            mesh.vertices = verts;
            mesh.uv = uvs;
            mesh.triangles = tris;
            mesh.RecalculateNormals();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;

            var mr = go.AddComponent<MeshRenderer>();
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            Shader sh = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Transparent");
            var mat = new Material(sh);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 2f); // Additive
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.One);
            mat.SetInt("_ZWrite", 0);
            mat.SetInt("_Cull", (int)UnityEngine.Rendering.CullMode.Off);
            mat.SetOverrideTag("RenderType", "Transparent");
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            var grad = GetOrCreateConeGradientTex();
            if (grad != null && mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", grad);
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(col.r, col.g, col.b, col.a * 0.48f));
            mr.sharedMaterial = mat;
        }

        private static void CreateAmbientDustMotes(string name, Transform parent, Vector3 pos, Vector3 boxSize, Color? tint = null, int maxParticles = 28)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var ps = go.AddComponent<ParticleSystem>();
            var r = ps.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Particles/Standard Unlit");
            var mMat = new Material(sh);
            mMat.SetFloat("_Surface", 1f);
            mMat.SetFloat("_Blend", 0f);
            mMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mMat.SetInt("_ZWrite", 0);
            mMat.SetOverrideTag("RenderType", "Transparent");
            mMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            Color dustCol = tint ?? new Color(1f, 0.84f, 0.52f, 0.30f);
            if (mMat.HasProperty("_BaseColor")) mMat.SetColor("_BaseColor", dustCol);
            r.sharedMaterial = mMat;

            var main = ps.main;
            main.loop = true;
            main.playOnAwake = true;
            main.maxParticles = maxParticles;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.015f, 0.045f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.007f, 0.016f);
            main.startColor = dustCol;
            main.gravityModifier = -0.003f;
            var shMod = ps.shape;
            shMod.enabled = true;
            shMod.shapeType = ParticleSystemShapeType.Box;
            shMod.scale = boxSize;
            var em = ps.emission;
            em.rateOverTime = Mathf.Max(3.5f, maxParticles * 0.16f);
        }

        private static Material MakeMat(
            Color col, float smooth = 0.25f, float metal = 0f, Color? emission = null,
            Texture2D mainTex = null, Vector2? texScale = null,
            Texture2D normalTex = null, float bumpScale = 1.0f, Texture2D maskTex = null)
        {
            Shader s = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var m = new Material(s);
            if (mainTex != null)
            {
                if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", mainTex);
                m.mainTexture = mainTex;
                if (texScale.HasValue)
                {
                    if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", texScale.Value);
                    m.mainTextureScale = texScale.Value;
                }
            }
            if (normalTex != null && m.HasProperty("_BumpMap"))
            {
                m.SetTexture("_BumpMap", normalTex);
                if (texScale.HasValue) m.SetTextureScale("_BumpMap", texScale.Value);
                if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", bumpScale);
                m.EnableKeyword("_NORMALMAP");
            }
            if (maskTex != null && m.HasProperty("_MetallicGlossMap"))
            {
                m.SetTexture("_MetallicGlossMap", maskTex);
                if (texScale.HasValue) m.SetTextureScale("_MetallicGlossMap", texScale.Value);
                m.EnableKeyword("_METALLICSPECGLOSSMAP");
                // Keep caller's `smooth` as URP's Smoothness multiplier over _MetallicGlossMap.a
            }
            if (maskTex != null && m.HasProperty("_OcclusionMap"))
            {
                m.SetTexture("_OcclusionMap", maskTex);
                if (texScale.HasValue) m.SetTextureScale("_OcclusionMap", texScale.Value);
                if (m.HasProperty("_OcclusionStrength")) m.SetFloat("_OcclusionStrength", 0.85f);
            }
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", col);
            if (m.HasProperty("_Color")) m.SetColor("_Color", col);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
            if (emission.HasValue && m.HasProperty("_EmissionColor"))
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
            }
            return m;
        }
    }
}
