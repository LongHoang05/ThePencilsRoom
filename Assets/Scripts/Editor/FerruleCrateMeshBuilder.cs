using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ThePencilRoom.Editor
{
    /// <summary>
    /// Builds the weathered WoodenCrate + overflowing pile of ridged hollow brass ferrules with pink erasers
    /// (Mesh_FerruleCratePile.asset) and applies it to Supply_Ferrule in SampleScene.unity.
    /// </summary>
    public static class FerruleCrateMeshBuilder
    {
        public const string CrateFbxPath = "Assets/Art/Models/SM_Supply_WoodenCrate.fbx";
        public const string CrateMatPath = "Assets/Art/Materials/M_Supply_WoodenCrate.mat";
        public const string CrateTexPath = "Assets/Art/Textures/WoodenCrate/Gemini_Generated_Image_zf4389zf4389zf43.png";

        public const string PileMeshPath = "Assets/Art/Models/Mesh_FerruleCratePile.asset";
        public const string BrassMatPath = "Assets/Art/Materials/M_Ferrule_Brass.mat";
        public const string EraserMatPath = "Assets/Art/Materials/M_Ferrule_PinkEraser.mat";
        public const string HollowMatPath = "Assets/Art/Materials/M_Ferrule_InnerHollow.mat";

        // Display scale applied to SM_Supply_WoodenCrate (native 2.02 x 0.554 x 1.151) -> 0.99m x 0.49m x 0.90m
        public static readonly Vector3 CrateDisplayScale = new Vector3(0.49f, 0.88f, 0.78f);

        // Exact scaled inner cavity dimensions (in meters)
        private const float InnerHalfX = 0.937f * 0.49f; // ~0.459m
        private const float InnerHalfZ = 0.501f * 0.78f; // ~0.391m
        private const float RimHeightY = 0.553f * 0.88f; // ~0.487m

        [MenuItem("Tools/The Pencil Room/Rebuild Ferrule WoodenCrate & Eraser Pile")]
        public static void ApplyToActiveSampleScene()
        {
            EnsureAssetsBuilt(forceRebuildMesh: true);

            var supplyFerrule = GameObject.Find("Supply_Ferrule");
            if (supplyFerrule == null)
            {
                Debug.LogWarning("[FerruleCrateMeshBuilder] Supply_Ferrule not found in active scene.");
                return;
            }

            PopulateSupplyFerruleVisuals(supplyFerrule.transform);

            var activeScene = EditorSceneManager.GetActiveScene();
            EditorSceneManager.MarkSceneDirty(activeScene);
            EditorSceneManager.SaveScene(activeScene);
            Debug.Log("[FerruleCrateMeshBuilder] Replaced Supply_Ferrule with SM_Supply_WoodenCrate + overflowing ferrule/eraser pile and saved scene.");
        }

        /// <summary>
        /// Replaces old SM_Supply_FerruleBox visuals inside Supply_Ferrule with WoodenCrate + overflowing ferrule/eraser pile,
        /// leaving SM_Wood_Pallet, SlotAnchor, BoxCollider, and WorkStation intact.
        /// </summary>
        public static void PopulateSupplyFerruleVisuals(Transform supplyFerruleRoot)
        {
            EnsureAssetsBuilt(forceRebuildMesh: false);

            // Remove old ferrule box / previous crate visuals while preserving SM_Wood_Pallet & SlotAnchor
            var toDestroy = new List<GameObject>();
            for (int i = 0; i < supplyFerruleRoot.childCount; i++)
            {
                Transform child = supplyFerruleRoot.GetChild(i);
                string n = child.name;
                if (n.Contains("FerruleBox") || n.Contains("WoodenCrate") || n.Contains("FerruleEraserPile"))
                    toDestroy.Add(child.gameObject);
            }
            foreach (var go in toDestroy)
                Object.DestroyImmediate(go);

            // 1. Instantiate SM_Supply_WoodenCrate inside a clean holder so the FBX's native
            //    Blender rotation (270,0,0) and scale (100, 56.54, 100) are preserved intact!
            var cratePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CrateFbxPath);
            var crateMat = AssetDatabase.LoadAssetAtPath<Material>(CrateMatPath);
            if (cratePrefab != null)
            {
                var holderGo = new GameObject("WoodenCrate_Holder");
                holderGo.transform.SetParent(supplyFerruleRoot, false);
                holderGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                holderGo.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                holderGo.transform.localScale = CrateDisplayScale;

                var crateGo = (GameObject)PrefabUtility.InstantiatePrefab(cratePrefab);
                crateGo.name = "SM_Supply_WoodenCrate";
                crateGo.transform.SetParent(holderGo.transform, false);
                crateGo.transform.localPosition = Vector3.zero;
                // Keep crateGo's native FBX localRotation & localScale untouched!

                if (crateMat != null)
                {
                    foreach (var r in crateGo.GetComponentsInChildren<Renderer>())
                        r.sharedMaterial = crateMat;
                }
                foreach (var c in crateGo.GetComponentsInChildren<Collider>())
                    Object.DestroyImmediate(c);
            }

            // 2. Attach overflowing Brass Ferrule & Pink Eraser pile mesh (unscaled 1:1 so cylinders stay perfectly round)
            var pileMesh = AssetDatabase.LoadAssetAtPath<Mesh>(PileMeshPath);
            var matBrass = AssetDatabase.LoadAssetAtPath<Material>(BrassMatPath);
            var matEraser = AssetDatabase.LoadAssetAtPath<Material>(EraserMatPath);
            var matHollow = AssetDatabase.LoadAssetAtPath<Material>(HollowMatPath);

            if (pileMesh != null)
            {
                var pileGo = new GameObject("FerruleEraserPile");
                pileGo.transform.SetParent(supplyFerruleRoot, false);
                pileGo.transform.localPosition = new Vector3(0f, 0.12f, 0f);
                pileGo.transform.localRotation = Quaternion.identity;
                pileGo.transform.localScale = Vector3.one;

                var mf = pileGo.AddComponent<MeshFilter>();
                mf.sharedMesh = pileMesh;

                var mr = pileGo.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { matBrass, matEraser, matHollow };
            }
        }

        public static void EnsureAssetsBuilt(bool forceRebuildMesh)
        {
            EnsureCrateMaterialAndRemap();
            GetOrCreateUrpMaterial(BrassMatPath, new Color(0.76f, 0.61f, 0.30f, 1f), metallic: 0.88f, smoothness: 0.58f);
            GetOrCreateUrpMaterial(EraserMatPath, new Color(0.80f, 0.49f, 0.51f, 1f), metallic: 0.0f, smoothness: 0.14f);
            GetOrCreateUrpMaterial(HollowMatPath, new Color(0.08f, 0.06f, 0.045f, 1f), metallic: 0.25f, smoothness: 0.15f);

            var existingMesh = AssetDatabase.LoadAssetAtPath<Mesh>(PileMeshPath);
            if (existingMesh == null || forceRebuildMesh)
            {
                if (existingMesh != null)
                    AssetDatabase.DeleteAsset(PileMeshPath);
                Mesh built = GenerateFerrulePileMesh();
                AssetDatabase.CreateAsset(built, PileMeshPath);
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
            }
        }

        private static void EnsureCrateMaterialAndRemap()
        {
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(CrateTexPath);
            var mat = GetOrCreateUrpMaterial(CrateMatPath, new Color(0.86f, 0.82f, 0.78f, 1f), metallic: 0.06f, smoothness: 0.20f);
            if (tex != null && mat.HasProperty("_BaseMap"))
            {
                mat.SetTexture("_BaseMap", tex);
                EditorUtility.SetDirty(mat);
            }

            var imp = AssetImporter.GetAtPath(CrateFbxPath) as ModelImporter;
            if (imp != null)
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), "Mat_WoodenCrate");
                var map = imp.GetExternalObjectMap();
                if (!map.TryGetValue(id, out var existing) || existing != mat)
                {
                    imp.AddRemap(id, mat);
                    imp.SaveAndReimport();
                }
            }
        }

        private static Material GetOrCreateUrpMaterial(string path, Color color, float metallic, float smoothness)
        {
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader sh = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(sh);
                AssetDatabase.CreateAsset(mat, path);
            }
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", color);
            if (mat.HasProperty("_Metallic")) mat.SetFloat("_Metallic", metallic);
            if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static float SampleDomeHeight(float x, float z)
        {
            float nx = x / InnerHalfX;
            float nz = z / InnerHalfZ;
            float r2 = Mathf.Clamp01(nx * nx * 0.88f + nz * nz * 0.88f);
            // Heaped dome matching reference photo: rises smoothly to just under rim in center, lower at walls
            return Mathf.Lerp(RimHeightY - 0.052f, RimHeightY - 0.165f, r2);
        }

        private static Mesh GenerateFerrulePileMesh()
        {
            var verts = new List<Vector3>(36000);
            var norms = new List<Vector3>(36000);
            var uvs = new List<Vector2>(36000);
            var trisBrass = new List<int>(46000);
            var trisEraser = new List<int>(24000);
            var trisHollow = new List<int>(24000);

            // 1. Recessed dark mound base bed so zero empty crate floor ever peeks through gaps
            AddMoundBed(verts, norms, uvs, trisHollow);

            // 2. Build dense jumbled ribbed brass ferrules with pink erasers in 2 overlapping layers
            var rng = new System.Random(20261208);

            // Layer 1: Dense base fill across the whole crate interior (10 x 9 jittered grid = 90 pieces)
            int cols1 = 10, rows1 = 9;
            for (int r = 0; r < rows1; r++)
            {
                for (int c = 0; c < cols1; c++)
                {
                    float tx = (c + 0.5f) / cols1;
                    float tz = (r + 0.5f) / rows1;
                    float x = Mathf.Lerp(-InnerHalfX + 0.055f, InnerHalfX - 0.055f, tx) + RandRange(rng, -0.020f, 0.020f);
                    float z = Mathf.Lerp(-InnerHalfZ + 0.055f, InnerHalfZ - 0.055f, tz) + RandRange(rng, -0.020f, 0.020f);
                    float y = SampleDomeHeight(x, z) + RandRange(rng, 0.002f, 0.018f);

                    float yaw = RandRange(rng, 0f, 360f);
                    float pitch = RandRange(rng, -24f, 24f);
                    float roll = RandRange(rng, 0f, 360f);
                    float scale = RandRange(rng, 0.78f, 0.88f);

                    PlaceClampedFerrule(x, y, z, yaw, pitch, roll, scale, verts, norms, uvs, trisBrass, trisEraser, trisHollow);
                }
            }

            // Layer 2: Overflowing hero top mound (spaced with gentle min-distance separation so pieces look crisp & natural!)
            var topPlaced = new List<Vector3>(110);
            for (int attempt = 0; attempt < 900 && topPlaced.Count < 88; attempt++)
            {
                float x = RandRange(rng, -InnerHalfX + 0.065f, InnerHalfX - 0.065f);
                float z = RandRange(rng, -InnerHalfZ + 0.065f, InnerHalfZ - 0.065f);

                float nx = x / InnerHalfX;
                float nz = z / InnerHalfZ;
                float centerWeight = Mathf.Clamp01(1f - (nx * nx + nz * nz) * 0.78f);
                float y = SampleDomeHeight(x, z) + Mathf.Lerp(0.022f, 0.064f, centerWeight) + RandRange(rng, -0.008f, 0.014f);

                Vector3 cand = new Vector3(x, y, z);
                bool tooClose = false;
                for (int k = 0; k < topPlaced.Count; k++)
                {
                    if ((topPlaced[k] - cand).sqrMagnitude < 0.056f * 0.056f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;
                topPlaced.Add(cand);

                float yaw = RandRange(rng, 0f, 360f);
                float roll = RandRange(rng, 0f, 360f);
                float pitch;
                double pRoll = rng.NextDouble();
                if (pRoll < 0.14)
                    pitch = RandRange(rng, 52f, 78f);   // Hollow open brass end angled up toward camera!
                else if (pRoll < 0.28)
                    pitch = RandRange(rng, -68f, -42f); // Pink eraser tip angled up!
                else
                    pitch = RandRange(rng, -28f, 28f);  // Resting diagonally across the mound!

                float scale = RandRange(rng, 0.80f, 0.90f);
                PlaceClampedFerrule(x, y, z, yaw, pitch, roll, scale, verts, norms, uvs, trisBrass, trisEraser, trisHollow);
            }

            // Crown pieces on top of the central mound for the exact overflowing silhouette in the photo
            var crownPlaced = new List<Vector3>(20);
            for (int attempt = 0; attempt < 250 && crownPlaced.Count < 18; attempt++)
            {
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float rad = Mathf.Sqrt((float)rng.NextDouble()) * 0.24f;
                float x = Mathf.Cos(ang) * rad * 1.15f;
                float z = Mathf.Sin(ang) * rad * 0.90f;
                float y = SampleDomeHeight(x, z) + RandRange(rng, 0.064f, 0.088f);

                Vector3 cand = new Vector3(x, y, z);
                bool tooClose = false;
                for (int k = 0; k < crownPlaced.Count; k++)
                {
                    if ((crownPlaced[k] - cand).sqrMagnitude < 0.068f * 0.068f)
                    {
                        tooClose = true;
                        break;
                    }
                }
                if (tooClose) continue;
                crownPlaced.Add(cand);

                float yaw = RandRange(rng, 0f, 360f);
                float pitch = RandRange(rng, -22f, 26f);
                float roll = RandRange(rng, 0f, 360f);
                float scale = RandRange(rng, 0.80f, 0.90f);

                PlaceClampedFerrule(x, y, z, yaw, pitch, roll, scale, verts, norms, uvs, trisBrass, trisEraser, trisHollow);
            }

            var mesh = new Mesh
            {
                name = "Mesh_FerruleCratePile",
                indexFormat = UnityEngine.Rendering.IndexFormat.UInt32
            };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = 3;
            mesh.SetTriangles(trisBrass, 0);
            mesh.SetTriangles(trisEraser, 1);
            mesh.SetTriangles(trisHollow, 2);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void PlaceClampedFerrule(
            float x, float y, float z,
            float yawDeg, float pitchDeg, float rollDeg, float scale,
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs,
            List<int> trisBrass, List<int> trisEraser, List<int> trisHollow)
        {
            Quaternion rot = Quaternion.Euler(pitchDeg, yawDeg, rollDeg);
            Vector3 axis = rot * Vector3.forward;
            float halfLen = 0.068f * scale;
            float maxX = InnerHalfX - 0.026f;
            float maxZ = InnerHalfZ - 0.026f;

            // Clamp center so NEITHER end of the ferrule+eraser ever clips through the wooden walls
            float projX = Mathf.Abs(axis.x) * halfLen + 0.024f * scale;
            float projZ = Mathf.Abs(axis.z) * halfLen + 0.024f * scale;
            x = Mathf.Clamp(x, -(maxX - projX), maxX - projX);
            z = Mathf.Clamp(z, -(maxZ - projZ), maxZ - projZ);

            Matrix4x4 mtx = Matrix4x4.TRS(new Vector3(x, y, z), rot, Vector3.one * scale);
            AppendFerruleUnit(mtx, verts, norms, uvs, trisBrass, trisEraser, trisHollow);
        }

        /// <summary>
        /// Appends one high-detail brass ferrule + pink rubber eraser piece (14 radial segments):
        /// - Submesh 0: Ribbed antique brass cylinder with 3 raised crimp rings & open lip
        /// - Submesh 1: Matte dusty-pink beveled rubber eraser emerging from the front crimp
        /// - Submesh 2: Dark hollow inner cylinder bore visible from the open back end
        /// </summary>
        private static void AppendFerruleUnit(
            Matrix4x4 mtx,
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs,
            List<int> trisBrass, List<int> trisEraser, List<int> trisHollow)
        {
            const int segs = 14;
            const float rOuter = 0.0235f;
            const float rRidge = 0.0258f;
            const float rGroove = 0.0218f;
            const float rInner = 0.0195f;
            const float rEraser = 0.0214f;

            // 1) Brass exterior profile (open lip at z = -0.066 -> crimped front collar at z = +0.022)
            var brassProfile = new (float z, float r)[]
            {
                (-0.066f, rInner),
                (-0.066f, rOuter),
                (-0.056f, rOuter),
                (-0.051f, rRidge),  // Crimp ring 1
                (-0.045f, rGroove),
                (-0.036f, rOuter),
                (-0.024f, rOuter),
                (-0.019f, rRidge),  // Crimp ring 2
                (-0.013f, rGroove),
                (-0.004f, rOuter),
                ( 0.006f, rOuter),
                ( 0.011f, rRidge),  // Crimp ring 3 (eraser clasp)
                ( 0.018f, rGroove),
                ( 0.022f, rEraser),
            };
            AppendLathe(mtx, brassProfile, segs, invertNormals: false, verts, norms, uvs, trisBrass);

            // 2) Dark hollow interior bore (z = -0.066 inward to -0.016 + closed dark floor)
            var hollowProfile = new (float z, float r)[]
            {
                (-0.066f, rInner),
                (-0.018f, rInner * 0.92f),
                (-0.016f, 0.0001f),
            };
            AppendLathe(mtx, hollowProfile, segs, invertNormals: true, verts, norms, uvs, trisHollow);

            // 3) Matte dusty-pink rubber eraser (z = +0.020 -> +0.066 beveled flat dome)
            var eraserProfile = new (float z, float r)[]
            {
                (0.020f, rEraser),
                (0.056f, rEraser),
                (0.062f, rEraser * 0.86f),
                (0.0655f, rEraser * 0.45f),
                (0.0665f, 0.0001f),
            };
            AppendLathe(mtx, eraserProfile, segs, invertNormals: false, verts, norms, uvs, trisEraser);
        }

        private static void AppendLathe(
            Matrix4x4 mtx,
            (float z, float r)[] profile,
            int segs,
            bool invertNormals,
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs,
            List<int> tris)
        {
            int ringCount = profile.Length;
            int stride = segs + 1;
            int baseVert = verts.Count;

            for (int p = 0; p < ringCount; p++)
            {
                float z = profile[p].z;
                float r = profile[p].r;

                // Estimate tangent along profile for smooth lathe normal
                float dz, dr;
                if (p == 0)
                {
                    dz = profile[1].z - z;
                    dr = profile[1].r - r;
                }
                else if (p == ringCount - 1)
                {
                    dz = z - profile[p - 1].z;
                    dr = r - profile[p - 1].r;
                }
                else
                {
                    dz = profile[p + 1].z - profile[p - 1].z;
                    dr = profile[p + 1].r - profile[p - 1].r;
                }

                // Outward normal in (r, z) plane is (dz, -dr)
                float nr = dz;
                float nz = -dr;
                float nLen = Mathf.Sqrt(nr * nr + nz * nz);
                if (nLen > 1e-5f) { nr /= nLen; nz /= nLen; }
                else { nr = 1f; nz = 0f; }

                if (invertNormals) { nr = -nr; nz = -nz; }

                float vCoord = (float)p / Mathf.Max(1, ringCount - 1);
                for (int s = 0; s <= segs; s++)
                {
                    float uCoord = (float)s / segs;
                    float ang = uCoord * Mathf.PI * 2f;
                    float ca = Mathf.Cos(ang);
                    float sa = Mathf.Sin(ang);

                    Vector3 localPos = new Vector3(ca * r, sa * r, z);
                    Vector3 localNorm = new Vector3(ca * nr, sa * nr, nz);

                    verts.Add(mtx.MultiplyPoint3x4(localPos));
                    norms.Add(mtx.MultiplyVector(localNorm).normalized);
                    uvs.Add(new Vector2(uCoord, vCoord));
                }
            }

            for (int p = 0; p < ringCount - 1; p++)
            {
                int row0 = baseVert + p * stride;
                int row1 = baseVert + (p + 1) * stride;
                for (int s = 0; s < segs; s++)
                {
                    int a = row0 + s;
                    int b = row0 + s + 1;
                    int c = row1 + s;
                    int d = row1 + s + 1;

                    if (!invertNormals)
                    {
                        tris.Add(a); tris.Add(b); tris.Add(c);
                        tris.Add(b); tris.Add(d); tris.Add(c);
                    }
                    else
                    {
                        tris.Add(a); tris.Add(c); tris.Add(b);
                        tris.Add(b); tris.Add(c); tris.Add(d);
                    }
                }
            }
        }

        private static void AddMoundBed(List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris)
        {
            const int gx = 10;
            const int gz = 8;
            int baseVert = verts.Count;
            float maxX = InnerHalfX - 0.008f;
            float maxZ = InnerHalfZ - 0.008f;

            for (int iz = 0; iz <= gz; iz++)
            {
                float tz = (float)iz / gz;
                float z = Mathf.Lerp(-maxZ, maxZ, tz);
                for (int ix = 0; ix <= gx; ix++)
                {
                    float tx = (float)ix / gx;
                    float x = Mathf.Lerp(-maxX, maxX, tx);
                    float y = SampleDomeHeight(x, z) - 0.012f;
                    verts.Add(new Vector3(x, y, z));
                    norms.Add(Vector3.up);
                    uvs.Add(new Vector2(tx, tz));
                }
            }

            int stride = gx + 1;
            for (int iz = 0; iz < gz; iz++)
            {
                for (int ix = 0; ix < gx; ix++)
                {
                    int a = baseVert + iz * stride + ix;
                    int b = a + 1;
                    int c = a + stride;
                    int d = c + 1;
                    tris.Add(a); tris.Add(c); tris.Add(b);
                    tris.Add(b); tris.Add(c); tris.Add(d);
                }
            }
        }

        private static float RandRange(System.Random rng, float min, float max)
        {
            return min + (float)rng.NextDouble() * (max - min);
        }
    }
}
