using System.Collections.Generic;
using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Procedural 3D Deformable Mount Everest Heightfield Terrain.
    /// Players visibly carve craters and shrink the 8,848m peak down to a flat plain (0m),
    /// exposing layered Snow -> Ice -> Himalaya Rock -> Granite -> Core Gold veins,
    /// while physical chunks cascade down the slopes.
    /// </summary>
    public class EverestMountainTerrain : MonoBehaviour
    {
        public const int GridRes = 57;
        public const float WorldSpan = 68f;

        [Header("Visual Refs")]
        public Transform SummitFlagPivot;

        public float ClearedPercent { get; private set; }
        public float CurrentPeakMeters { get; private set; } = 8848f;
        public float DisplayMaxMeters { get; private set; } = 8848f;
        public bool IsFlattened { get; private set; }

        private MeshFilter _mf;
        private MeshRenderer _mr;
        private MeshCollider _mc;
        private Mesh _mesh;

        private Vector3[] _verts;
        private Color[] _colors;
        private float[] _heights;
        private float[] _origHeights;
        private int[] _tris;

        private float _totalOrigVolume;
        private float _remainingVolume;
        private float _maxOrigHeight;
        private float _currentMaxHeight;
        private float _lastColliderUpdate;
        private bool _colliderDirty;

        private readonly Queue<DebrisChunkPickup> _activeChunks = new Queue<DebrisChunkPickup>();
        private Transform _chunksRoot;
        private Mesh _chunkMesh;
        private Material _snowChunkMat;
        private Material _rockChunkMat;
        private Material _goldChunkMat;
        private const int MaxLiveChunks = 110;

        private void Awake()
        {
            EnsureComponentsAndAssets();
        }

        private void Update()
        {
            if (_colliderDirty && Time.time - _lastColliderUpdate >= 0.08f)
            {
                RefreshColliderImmediate();
            }
        }

        private void EnsureComponentsAndAssets()
        {
            _mf = GetComponent<MeshFilter>();
            if (_mf == null) _mf = gameObject.AddComponent<MeshFilter>();
            _mr = GetComponent<MeshRenderer>();
            if (_mr == null) _mr = gameObject.AddComponent<MeshRenderer>();
            _mc = GetComponent<MeshCollider>();
            if (_mc == null) _mc = gameObject.AddComponent<MeshCollider>();

            Shader terrainShader = Shader.Find("TangleUntangler/EverestTerrain");
            if (terrainShader == null)
            {
                Debug.LogWarning("[EverestMountainTerrain] EverestTerrain shader not found; falling back to URP Lit.");
                _mr.sharedMaterial = Palette.CreateLitMaterial("M_EverestFallback", Palette.SnowWhite, 0.25f, 0f);
            }
            else if (_mr.sharedMaterial == null || _mr.sharedMaterial.shader != terrainShader)
            {
                var mat = new Material(terrainShader) { name = "M_EverestTerrain" };
                _mr.sharedMaterial = mat;
            }

            if (_snowChunkMat == null)
            {
                _snowChunkMat = Palette.CreateLitMaterial("M_Chunk_Snow", Palette.SnowWhite, 0.35f, 0f);
                _rockChunkMat = Palette.CreateLitMaterial("M_Chunk_Rock", Palette.RockGray, 0.28f, 0.05f);
                _goldChunkMat = Palette.CreateLitMaterial("M_Chunk_Gold", Palette.CoreGold, 0.78f, 0.85f, Palette.CoreGold * 0.45f);
            }

            if (_chunkMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _chunkMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                SafeDestroy(tmp);
            }

            if (_chunksRoot == null)
            {
                var existing = transform.Find("DebrisChunks");
                if (existing != null)
                    _chunksRoot = existing;
                else
                {
                    var go = new GameObject("DebrisChunks");
                    go.transform.SetParent(transform, false);
                    _chunksRoot = go.transform;
                }
            }
        }

        public void GenerateMountain(int rank)
        {
            EnsureComponentsAndAssets();
            ClearAllLiveChunks();

            IsFlattened = false;
            ClearedPercent = 0f;
            DisplayMaxMeters = 8848f + (rank - 1) * 2000f;

            float peakScale = Mathf.Min(44f, 32f + (rank - 1) * 2.5f);
            float seed = rank * 1.37f;

            int vCount = GridRes * GridRes;
            _verts = new Vector3[vCount];
            _colors = new Color[vCount];
            _heights = new float[vCount];
            _origHeights = new float[vCount];
            _tris = new int[(GridRes - 1) * (GridRes - 1) * 6];

            _totalOrigVolume = 0f;
            _maxOrigHeight = 0f;

            float half = WorldSpan * 0.5f;
            float step = WorldSpan / (GridRes - 1);

            for (int z = 0; z < GridRes; z++)
            {
                for (int x = 0; x < GridRes; x++)
                {
                    int idx = z * GridRes + x;
                    float wx = -half + x * step;
                    float wz = -half + z * step;

                    float nx = wx / half;
                    float nz = wz / half;
                    float r = Mathf.Sqrt(nx * nx + nz * nz);
                    float env = Mathf.Clamp01(1f - Mathf.Pow(r / 0.94f, 1.4f));

                    float h = 0f;
                    if (env > 0.001f)
                    {
                        float r1 = 0.24f * Mathf.Abs(Mathf.Sin(nx * 5.0f + nz * 3.2f + seed));
                        float r2 = 0.15f * Mathf.Abs(Mathf.Cos(nx * 9.1f - nz * 7.4f + seed * 1.7f));
                        float shoulder = Mathf.Exp(-((nx - 0.22f) * (nx - 0.22f) + (nz + 0.16f) * (nz + 0.16f)) * 5.2f) * 0.34f;
                        float shoulder2 = Mathf.Exp(-((nx + 0.26f) * (nx + 0.26f) + (nz - 0.12f) * (nz - 0.12f)) * 6.0f) * 0.26f;

                        h = peakScale * (Mathf.Pow(env, 1.25f) * (0.76f + r1 + r2) + (shoulder + shoulder2) * env);
                    }

                    _heights[idx] = h;
                    _origHeights[idx] = h;
                    _verts[idx] = new Vector3(wx, h, wz);
                    _totalOrigVolume += h;
                    if (h > _maxOrigHeight) _maxOrigHeight = h;
                }
            }

            _remainingVolume = _totalOrigVolume;
            _currentMaxHeight = _maxOrigHeight;
            CurrentPeakMeters = DisplayMaxMeters;

            int t = 0;
            for (int z = 0; z < GridRes - 1; z++)
            {
                for (int x = 0; x < GridRes - 1; x++)
                {
                    int i0 = z * GridRes + x;
                    int i1 = i0 + 1;
                    int i2 = i0 + GridRes;
                    int i3 = i2 + 1;

                    _tris[t++] = i0; _tris[t++] = i2; _tris[t++] = i1;
                    _tris[t++] = i1; _tris[t++] = i2; _tris[t++] = i3;
                }
            }

            if (_mesh == null)
            {
                _mesh = new Mesh { name = "EverestDeformableMesh" };
                _mesh.MarkDynamic();
            }
            else
            {
                _mesh.Clear();
            }

            _mesh.vertices = _verts;
            _mesh.triangles = _tris;
            UpdateColorsAndSummit();
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
            _mf.sharedMesh = _mesh;
            RefreshColliderImmediate();
        }

        private void ClearAllLiveChunks()
        {
            while (_activeChunks.Count > 0)
            {
                var c = _activeChunks.Dequeue();
                if (c != null) SafeDestroy(c.gameObject);
            }
        }

        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }

        private void UpdateColorsAndSummit()
        {
            _currentMaxHeight = 0f;
            float peakX = 0f;
            float peakZ = 0f;
            float invMax = 1f / Mathf.Max(1f, _maxOrigHeight);

            for (int i = 0; i < _verts.Length; i++)
            {
                float h = _heights[i];
                if (h > _currentMaxHeight)
                {
                    _currentMaxHeight = h;
                    peakX = _verts[i].x;
                    peakZ = _verts[i].z;
                }

                float ratio = h * invMax;
                float origRatio = _origHeights[i] * invMax;
                bool excavated = (_origHeights[i] - h) > 0.35f;
                Color c;
                if (h <= 0.08f)
                {
                    c = Palette.MeadowPlain;
                }
                else if (excavated && ratio < 0.26f)
                {
                    // Excavated deep core reveals dark granite & rich gold veins!
                    bool goldVein = ((i * 17 + (int)(h * 9f)) % 5) == 0;
                    c = goldVein ? Palette.CoreGold : Palette.GraniteDark;
                }
                else if (excavated && ratio < 0.55f)
                {
                    c = Color.Lerp(Palette.GraniteDark, Palette.RockGray, (ratio - 0.26f) / 0.29f);
                }
                else if (origRatio < 0.14f)
                {
                    // Outer mountain foot blends softly from snow-dust to valley rock
                    c = Color.Lerp(Palette.RockGray, Palette.SnowWhite, 0.72f);
                }
                else if (ratio < 0.42f)
                {
                    c = Color.Lerp(Palette.RockGray, Palette.IceBlue, ratio / 0.42f);
                }
                else
                {
                    c = Color.Lerp(Palette.IceBlue, Palette.SnowWhite, Mathf.Clamp01((ratio - 0.42f) / 0.28f));
                }

                _colors[i] = c;
            }

            _mesh.colors = _colors;

            if (SummitFlagPivot != null)
            {
                bool showFlag = _currentMaxHeight > 0.35f;
                SummitFlagPivot.gameObject.SetActive(showFlag);
                if (showFlag)
                    SummitFlagPivot.localPosition = new Vector3(peakX, _currentMaxHeight, peakZ);
            }

            ClearedPercent = _totalOrigVolume > 0.01f
                ? Mathf.Clamp01(1f - (_remainingVolume / _totalOrigVolume)) * 100f
                : 100f;
            CurrentPeakMeters = Mathf.Max(0f, (_currentMaxHeight * invMax) * DisplayMaxMeters);
        }

        private void RefreshColliderImmediate()
        {
            if (_mc == null || _mesh == null) return;
            _mc.sharedMesh = null;
            _mc.sharedMesh = _mesh;
            _lastColliderUpdate = Time.time;
            _colliderDirty = false;
        }

        public bool TryGetSurfaceHeight(Vector3 worldPos, out float worldY)
        {
            worldY = 0f;
            if (_heights == null) return false;
            Vector3 local = transform.InverseTransformPoint(worldPos);
            float half = WorldSpan * 0.5f;
            float u = (local.x + half) / WorldSpan;
            float v = (local.z + half) / WorldSpan;
            if (u < 0f || u > 1f || v < 0f || v > 1f) return false;

            float fx = u * (GridRes - 1);
            float fz = v * (GridRes - 1);
            int x0 = Mathf.Clamp(Mathf.FloorToInt(fx), 0, GridRes - 2);
            int z0 = Mathf.Clamp(Mathf.FloorToInt(fz), 0, GridRes - 2);
            float tx = fx - x0;
            float tz = fz - z0;

            float h00 = _heights[z0 * GridRes + x0];
            float h10 = _heights[z0 * GridRes + x0 + 1];
            float h01 = _heights[(z0 + 1) * GridRes + x0];
            float h11 = _heights[(z0 + 1) * GridRes + x0 + 1];
            float h = Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz);
            worldY = transform.position.y + h;
            return true;
        }

        public bool RaycastMountain(Ray ray, float maxDist, out Vector3 hitPoint)
        {
            hitPoint = Vector3.zero;
            if (IsFlattened || _mc == null) return false;

            if (_mc.Raycast(ray, out RaycastHit hit, maxDist))
            {
                // Require non-flattened terrain or any mountain surface hit above ground
                if (hit.point.y >= 0.03f)
                {
                    hitPoint = hit.point;
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Carves down Everest inside a 3D sphere, updating the mesh &amp; collider live
        /// and spitting physical snow/rock/gold chunks down the slope.
        /// </summary>
        public float DigInSphere(Vector3 worldHit, float radius, float depthPower, int toolTier)
        {
            if (IsFlattened || _verts == null) return 0f;

            Vector3 localHit = transform.InverseTransformPoint(worldHit);
            float rSq = radius * radius;
            float volumeDug = 0f;
            float avgHeightSum = 0f;
            int hitVerts = 0;

            for (int i = 0; i < _verts.Length; i++)
            {
                if (_heights[i] <= 0.001f) continue;

                float dx = _verts[i].x - localHit.x;
                float dz = _verts[i].z - localHit.z;
                float dSq2D = dx * dx + dz * dz;
                if (dSq2D > rSq) continue;

                float dy = _verts[i].y - localHit.y;
                // Allow vertical column carving slightly taller for huge tools (TNT, Dozer, Orbital Laser)
                float vertAllowance = toolTier >= 4 ? radius * 2.4f : radius * 1.45f;
                if (Mathf.Abs(dy) > vertAllowance && _verts[i].y < localHit.y - radius) continue;

                float distNorm = Mathf.Sqrt(dSq2D) / Mathf.Max(0.1f, radius);
                float falloff = Mathf.Cos(distNorm * Mathf.PI * 0.5f);
                falloff = Mathf.Max(0.12f, falloff);

                float oldH = _heights[i];
                float newH = Mathf.Max(0f, oldH - depthPower * falloff);
                float delta = oldH - newH;

                if (delta > 0.0005f)
                {
                    _heights[i] = newH;
                    _verts[i].y = newH;
                    _remainingVolume -= delta;
                    volumeDug += delta;
                    avgHeightSum += oldH;
                    hitVerts++;
                }
            }

            if (volumeDug <= 0.0001f) return 0f;

            if (_remainingVolume < 0f) _remainingVolume = 0f;
            float clearanceCheck = _totalOrigVolume > 0.01f ? 1f - (_remainingVolume / _totalOrigVolume) : 1f;
            if (clearanceCheck >= 0.985f)
            {
                // Auto-level tiny edge crumbs so flattening reaches clean 100% / 0m
                for (int i = 0; i < _heights.Length; i++)
                {
                    _heights[i] = 0f;
                    _verts[i].y = 0f;
                }
                _remainingVolume = 0f;
                IsFlattened = true;
            }

            _mesh.vertices = _verts;
            UpdateColorsAndSummit();
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();

            if (toolTier >= 4 || IsFlattened)
                RefreshColliderImmediate();
            else
                _colliderDirty = true;

            SynthAudio.Instance?.PlayDigSound(toolTier);

            float avgRatio = (hitVerts > 0 ? (avgHeightSum / hitVerts) : worldHit.y) / Mathf.Max(1f, _maxOrigHeight);
            int spawnCount = toolTier switch
            {
                1 => 1,
                2 => 2,
                3 => 2,
                4 => 6,
                5 => 7,
                _ => 10
            };
            for (int c = 0; c < spawnCount; c++)
                SpawnPhysicalChunk(worldHit, avgRatio, toolTier);

            GameLoop.Instance?.OnMountainCarved(volumeDug, IsFlattened);
            return volumeDug;
        }

        /// <summary>
        /// Used by autonomous Excavator Drones to chip down the highest accessible ridge of Everest.
        /// </summary>
        public bool TryDigHighestPeak(float radius, float depthPower, out Vector3 hitPoint)
        {
            hitPoint = Vector3.zero;
            if (IsFlattened || _verts == null) return false;

            float bestH = 0.05f;
            int bestIdx = -1;
            // Sample stride to spread drone strikes across high peaks organically
            int offset = Random.Range(0, 7);
            for (int i = offset; i < _verts.Length; i += 3)
            {
                if (_heights[i] > bestH)
                {
                    bestH = _heights[i];
                    bestIdx = i;
                }
            }
            if (bestIdx < 0)
            {
                for (int i = 0; i < _verts.Length; i++)
                {
                    if (_heights[i] > bestH)
                    {
                        bestH = _heights[i];
                        bestIdx = i;
                    }
                }
            }

            if (bestIdx < 0) return false;
            hitPoint = transform.TransformPoint(_verts[bestIdx]);
            DigInSphere(hitPoint, radius, depthPower, 3);
            return true;
        }

        private void SpawnPhysicalChunk(Vector3 pos, float heightRatio, int toolTier)
        {
            while (_activeChunks.Count >= MaxLiveChunks)
            {
                var oldest = _activeChunks.Dequeue();
                if (oldest != null)
                {
                    GameLoop.Instance?.CollectChunk(oldest.BaseCoinValue);
                    Destroy(oldest.gameObject);
                }
            }

            var go = new GameObject("DebrisChunk");
            go.transform.SetParent(_chunksRoot, false);
            go.transform.position = pos + new Vector3(Random.Range(-0.45f, 0.45f), 0.35f, Random.Range(-0.45f, 0.45f));
            float s = Random.Range(0.24f, toolTier >= 4 ? 0.56f : 0.38f);
            go.transform.localScale = new Vector3(s, s * 0.78f, s * 0.92f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _chunkMesh;
            var mr = go.AddComponent<MeshRenderer>();

            Material mat;
            long baseVal;
            bool goldChance = heightRatio < 0.25f ? (Random.value < 0.35f) : (Random.value < 0.08f);
            if (goldChance)
            {
                mat = _goldChunkMat;
                baseVal = 45;
            }
            else if (heightRatio < 0.55f)
            {
                mat = _rockChunkMat;
                baseVal = 20;
            }
            else
            {
                mat = _snowChunkMat;
                baseVal = 12;
            }
            mr.sharedMaterial = mat;

            var bc = go.AddComponent<BoxCollider>();
            bc.size = Vector3.one * 0.9f;

            var pickup = go.AddComponent<DebrisChunkPickup>();
            Vector3 outward = new Vector3(Random.Range(-3.6f, 3.6f), Random.Range(2.8f, toolTier >= 4 ? 8.2f : 5.2f), Random.Range(-4.5f, 2.5f));
            pickup.Initialize(baseVal + (toolTier - 1) * 10L, outward);
            _activeChunks.Enqueue(pickup);
        }
    }
}
