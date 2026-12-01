using System.Collections.Generic;
using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Procedural Mega Tangle Cocoon / Tower: generates 160-260 layered 3D tangled cables
    /// wrapping around the central Wiretown Spire. Supports high-speed area ripping,
    /// physical WireSpoolPickup ejection, core reveal, and endless Prestige escalation.
    /// </summary>
    public class MegaTangleTower : MonoBehaviour
    {
        public class StrandEntry
        {
            public GameObject Go;
            public Vector3 WorldCenter;
            public Color BaseColor;
            public bool Alive;
        }

        [Header("Spire Visuals")]
        public Transform CoreCrystal;
        public Renderer CoreRenderer;

        public int TotalStrands { get; private set; }
        public int ClearedStrands { get; private set; }
        public bool IsCleared => TotalStrands > 0 && ClearedStrands >= TotalStrands;

        private readonly List<StrandEntry> _strands = new List<StrandEntry>();
        private readonly Queue<WireSpoolPickup> _activePickups = new Queue<WireSpoolPickup>();
        private Material[] _strandMaterials;
        private Material _spoolCopperMat;
        private Material _spoolCyanMat;
        private Material _spoolGoldMat;
        private Mesh _spoolMesh;
        private Transform _strandsRoot;
        private Transform _pickupsRoot;

        private const int MaxLivePickups = 110;

        private void Awake()
        {
            EnsureSharedAssets();
        }

        private void Update()
        {
            if (CoreCrystal != null)
            {
                CoreCrystal.Rotate(0f, 38f * Time.deltaTime, 12f * Time.deltaTime);
                float pulse = 1f + Mathf.Sin(Time.time * 3f) * 0.06f;
                CoreCrystal.localScale = Vector3.one * (1.5f * pulse);
            }
        }

        private void EnsureSharedAssets()
        {
            if (_strandMaterials == null)
            {
                _strandMaterials = new[]
                {
                    Palette.CreateLitMaterial("M_MegaWire_Copper", Palette.WireCopper, 0.42f, 0.15f),
                    Palette.CreateLitMaterial("M_MegaWire_Blue", Palette.WirePlastic, 0.45f, 0.10f),
                    Palette.CreateLitMaterial("M_MegaWire_Fiber", Palette.WireFiber, 0.50f, 0.12f, Palette.WireFiber * 0.25f),
                    Palette.CreateLitMaterial("M_MegaWire_Gold", Palette.WireActive, 0.55f, 0.35f, Palette.WireActive * 0.30f),
                    Palette.CreateLitMaterial("M_MegaWire_Coral", Palette.BuildingCoral, 0.40f, 0.08f),
                };
            }

            if (_spoolCopperMat == null)
            {
                _spoolCopperMat = Palette.CreateLitMaterial("M_Spool_Copper", Palette.WireCopper, 0.65f, 0.65f, Palette.WireCopper * 0.35f);
                _spoolCyanMat = Palette.CreateLitMaterial("M_Spool_Cyan", Palette.AccentCyan, 0.65f, 0.35f, Palette.AccentCyan * 0.45f);
                _spoolGoldMat = Palette.CreateLitMaterial("M_Spool_Gold", Palette.AccentAmber, 0.75f, 0.80f, Palette.AccentAmber * 0.55f);
            }

            if (_spoolMesh == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                _spoolMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
                Destroy(tmp);
            }
        }

        public void GenerateTower(int rank)
        {
            EnsureSharedAssets();

            if (_strandsRoot != null) Destroy(_strandsRoot.gameObject);
            if (_pickupsRoot != null) Destroy(_pickupsRoot.gameObject);
            _strands.Clear();
            _activePickups.Clear();

            _strandsRoot = new GameObject("MegaStrands").transform;
            _strandsRoot.SetParent(transform, false);
            _pickupsRoot = new GameObject("LivePickups").transform;
            _pickupsRoot.SetParent(transform, false);

            // Scale strand count gently per prestige rank (160 -> 200 -> 240 -> 280)
            int count = Mathf.Min(280, 150 + (rank - 1) * 35);
            TotalStrands = count;
            ClearedStrands = 0;

            var rng = new System.Random(2026 + rank * 77);
            for (int i = 0; i < count; i++)
            {
                float layerT = (float)i / count; // 0 = inner core, 1 = outer giant web
                float radA = Mathf.Lerp(0.95f, 3.85f, layerT) + (float)rng.NextDouble() * 0.45f;
                float radB = Mathf.Lerp(0.95f, 3.85f, layerT) + (float)rng.NextDouble() * 0.45f;
                float angA = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float angB = angA + (float)(0.8 + rng.NextDouble() * 2.4) * (rng.NextDouble() > 0.5 ? 1f : -1f);

                float yA = 0.55f + (float)rng.NextDouble() * 9.8f;
                float yB = Mathf.Clamp(yA + (float)(rng.NextDouble() * 4.4 - 2.2), 0.55f, 10.6f);

                Vector3 p0 = new Vector3(Mathf.Cos(angA) * radA, yA, Mathf.Sin(angA) * radA);
                Vector3 p1 = new Vector3(Mathf.Cos(angB) * radB, yB, Mathf.Sin(angB) * radB);

                int matIdx = (i + rank) % _strandMaterials.Length;
                float wireRadius = Mathf.Lerp(0.045f, 0.068f, (float)rng.NextDouble());
                float sag = 0.25f + (float)rng.NextDouble() * 0.75f;
                float wave = 0.16f + (float)rng.NextDouble() * 0.28f;

                var go = BuildLightweightStrand($"MegaStrand_{i:000}", p0, p1, wireRadius, sag, wave, i * 0.41f, _strandMaterials[matIdx], out Vector3 localMid);
                go.transform.SetParent(_strandsRoot, false);

                _strands.Add(new StrandEntry
                {
                    Go = go,
                    WorldCenter = transform.TransformPoint(localMid),
                    BaseColor = _strandMaterials[matIdx].GetColor("_BaseColor"),
                    Alive = true,
                });
            }
        }

        private static GameObject BuildLightweightStrand(string name, Vector3 a, Vector3 b, float radius, float sag, float wave, float seed, Material mat, out Vector3 midOut)
        {
            var go = new GameObject(name);
            var mf = go.AddComponent<MeshFilter>();
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;

            const int lenSegs = 14;
            const int radSegs = 6;
            var pts = new List<Vector3>(lenSegs + 1);
            Vector3 midAcc = Vector3.zero;

            for (int i = 0; i <= lenSegs; i++)
            {
                float u = (float)i / lenSegs;
                Vector3 p = Vector3.Lerp(a, b, u);
                float arc = 4f * u * (1f - u);
                // Push outward slightly around the central spire + chaotic waves
                Vector3 radial = new Vector3(p.x, 0f, p.z);
                if (radial.sqrMagnitude > 0.01f)
                    p += radial.normalized * (0.45f * arc);
                p.y -= sag * arc;
                p.x += Mathf.Sin(u * 9f + seed) * wave * arc;
                p.z += Mathf.Cos(u * 8f + seed) * wave * arc;
                pts.Add(p);
                midAcc += p;
            }
            midOut = midAcc / (lenSegs + 1);

            int ringVerts = radSegs + 1;
            var verts = new Vector3[(lenSegs + 1) * ringVerts];
            var nrms = new Vector3[verts.Length];
            var tris = new List<int>(lenSegs * radSegs * 6);

            for (int i = 0; i <= lenSegs; i++)
            {
                Vector3 c = pts[i];
                Vector3 tang = i == 0 ? (pts[1] - pts[0]).normalized : i == lenSegs ? (pts[i] - pts[i - 1]).normalized : (pts[i + 1] - pts[i - 1]).normalized;
                if (tang.sqrMagnitude < 0.0001f) tang = Vector3.right;
                Vector3 upRef = Mathf.Abs(Vector3.Dot(tang, Vector3.up)) < 0.9f ? Vector3.up : Vector3.forward;
                Vector3 rt = Vector3.Cross(tang, upRef).normalized;
                Vector3 up = Vector3.Cross(rt, tang).normalized;

                for (int j = 0; j <= radSegs; j++)
                {
                    float ang = ((float)j / radSegs) * Mathf.PI * 2f;
                    Vector3 n = rt * Mathf.Cos(ang) + up * Mathf.Sin(ang);
                    int idx = i * ringVerts + j;
                    verts[idx] = c + n * radius;
                    nrms[idx] = n;
                }
            }

            for (int i = 0; i < lenSegs; i++)
            {
                for (int j = 0; j < radSegs; j++)
                {
                    int v0 = i * ringVerts + j;
                    int v1 = (i + 1) * ringVerts + j;
                    int v2 = (i + 1) * ringVerts + j + 1;
                    int v3 = i * ringVerts + j + 1;
                    tris.Add(v0); tris.Add(v1); tris.Add(v3);
                    tris.Add(v1); tris.Add(v2); tris.Add(v3);
                }
            }

            var mesh = new Mesh { name = name };
            mesh.vertices = verts;
            mesh.normals = nrms;
            mesh.triangles = tris.ToArray();
            mesh.RecalculateBounds();
            mf.sharedMesh = mesh;

            var sc = go.AddComponent<SphereCollider>();
            sc.center = midOut;
            sc.radius = Mathf.Max(0.45f, Vector3.Distance(a, b) * 0.25f);
            return go;
        }

        /// <summary>
        /// Rips up to maxCuts strands within radius of worldHit, spawning bouncy physical spools.
        /// </summary>
        public int RipInSphere(Vector3 worldHit, float radius, int maxCuts, int toolTier)
        {
            if (IsCleared) return 0;

            float rSq = radius * radius;
            int cut = 0;
            for (int i = _strands.Count - 1; i >= 0 && cut < maxCuts; i--)
            {
                var s = _strands[i];
                if (!s.Alive) continue;
                if ((s.WorldCenter - worldHit).sqrMagnitude <= rSq)
                {
                    RipSingleStrand(s, toolTier);
                    cut++;
                }
            }
            return cut;
        }

        public bool TryRipClosestTo(Vector3 origin, float maxRange, int maxCuts, out Vector3 hitPoint)
        {
            hitPoint = transform.position + Vector3.up * 4f;
            if (IsCleared) return false;

            float bestSq = maxRange * maxRange;
            StrandEntry best = null;
            for (int i = _strands.Count - 1; i >= 0; i--)
            {
                var s = _strands[i];
                if (!s.Alive) continue;
                float dSq = (s.WorldCenter - origin).sqrMagnitude;
                if (dSq < bestSq)
                {
                    bestSq = dSq;
                    best = s;
                }
            }

            if (best == null) return false;
            hitPoint = best.WorldCenter;
            RipSingleStrand(best, 2);
            return true;
        }

        /// <summary>
        /// Finds the closest alive strand center to a ray (for clean aiming without missed thin meshes).
        /// </summary>
        public bool RaycastStrandPoint(Ray ray, float maxDist, out Vector3 hitPoint)
        {
            hitPoint = Vector3.zero;
            float bestScore = float.MaxValue;
            bool found = false;

            for (int i = 0; i < _strands.Count; i++)
            {
                var s = _strands[i];
                if (!s.Alive) continue;
                Vector3 toCenter = s.WorldCenter - ray.origin;
                float proj = Vector3.Dot(toCenter, ray.direction);
                if (proj < 0.3f || proj > maxDist) continue;
                Vector3 closestOnRay = ray.origin + ray.direction * proj;
                float perpDist = Vector3.Distance(s.WorldCenter, closestOnRay);
                if (perpDist <= 1.45f)
                {
                    float score = proj + perpDist * 1.5f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        hitPoint = s.WorldCenter;
                        found = true;
                    }
                }
            }
            return found;
        }

        private void RipSingleStrand(StrandEntry s, int toolTier)
        {
            s.Alive = false;
            ClearedStrands++;
            if (s.Go != null) s.Go.SetActive(false);

            SynthAudio.Instance?.PlayAsmrPop(toolTier);
            GameLoop.Instance?.OnStrandRipped(s.WorldCenter, s.BaseColor);

            // Spawn 1-2 bouncy physical copper/cyan/gold spools
            int spoolCount = toolTier >= 4 ? 2 : 1;
            for (int k = 0; k < spoolCount; k++)
            {
                SpawnPhysicalSpool(s.WorldCenter, toolTier);
            }
        }

        private void SpawnPhysicalSpool(Vector3 pos, int toolTier)
        {
            while (_activePickups.Count >= MaxLivePickups)
            {
                var oldest = _activePickups.Dequeue();
                if (oldest != null)
                {
                    GameLoop.Instance?.CollectSpool(oldest.BaseCoinValue);
                    Destroy(oldest.gameObject);
                }
            }

            var go = new GameObject("WireSpoolPickup");
            go.transform.SetParent(_pickupsRoot, false);
            go.transform.position = pos + Random.insideUnitSphere * 0.25f;
            go.transform.localScale = new Vector3(0.32f, 0.14f, 0.32f);

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = _spoolMesh;
            var mr = go.AddComponent<MeshRenderer>();

            int roll = Random.Range(0, 10);
            Material mat = roll == 0 ? _spoolGoldMat : (roll <= 3 ? _spoolCyanMat : _spoolCopperMat);
            long baseVal = roll == 0 ? 45 : (roll <= 3 ? 25 : 15);
            mr.sharedMaterial = mat;

            var sc = go.AddComponent<SphereCollider>();
            sc.radius = 0.55f;

            var pickup = go.AddComponent<WireSpoolPickup>();
            Vector3 eject = new Vector3(Random.Range(-3.2f, 3.2f), Random.Range(2.5f, 5.5f), Random.Range(-3.2f, 3.2f));
            pickup.Initialize(baseVal + (toolTier - 1) * 8L, eject);
            _activePickups.Enqueue(pickup);
        }
    }
}
