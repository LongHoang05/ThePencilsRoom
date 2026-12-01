using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Phase 4 Factory Automation:
    /// - Spline-based Pencil Conveyor flow (zero Rigidbody physics per pencil -> smooth 60+ FPS with hundreds of moving units!)
    /// - Articulated Packing Robot Arm swinging boxes onto the Carton pallet
    /// - Autonomous Delivery Truck departing every 10s when AutoTruckUnlocked
    /// </summary>
    public class SplineConveyorSystem : MonoBehaviour
    {
        public Transform[] Waypoints;
        public Transform ConveyorRoot;
        public Transform PaintBoothVisual;
        public Transform RobotArmPivot;
        public Transform TruckRoot;

        private const int PoolSize = 48;
        private Transform[] _pencilTransforms;
        private Renderer[] _pencilRenderers;
        private GameObject[] _pencilCones;
        private GameObject[] _pencilLeads;
        private float[] _tProgress;
        private bool[] _activeSlots;

        private float _spawnTimer;
        private float _autoBoxTimer;
        private float _autoTruckTimer = 10f;
        private float _truckDriveAnim;
        private Vector3 _truckHomePos;
        private bool _truckPosRecorded;

        private Material _matUnpainted;
        private Material _matWoodCone;
        private Material _matPaintedYellow;
        private Material _matPaintedTeal;
        private Material _matPaintedDiamond;
        private Material _matLeadTip;
        private Transform _autoSharpenerGate;
        private float _botPatrolPhase;

        private void Awake()
        {
            if (TruckRoot != null)
            {
                _truckHomePos = TruckRoot.localPosition;
                _truckPosRecorded = true;
            }
            EnsurePool();
        }

        private void EnsurePool()
        {
            if (_pencilTransforms != null) return;

            _matUnpainted = Palette.CreateLitMaterial("M_ConvCedar", Palette.CedarWood, 0.35f, 0f);
            _matWoodCone = Palette.CreateLitMaterial("M_ConvCone", Palette.CedarShaving, 0.35f, 0f);
            _matPaintedYellow = Palette.CreateLitMaterial("M_ConvYellow", Palette.PencilYellow, 0.65f, 0.10f);
            _matPaintedTeal = Palette.CreateLitMaterial("M_ConvTeal", Palette.PencilTeal, 0.65f, 0.10f);
            _matPaintedDiamond = Palette.CreateLitMaterial("M_ConvDiamond", Palette.PencilDiamond, 0.85f, 0.25f, Palette.PencilDiamond * 0.8f);
            _matLeadTip = Palette.CreateLitMaterial("M_ConvLead", Palette.LeadGraphite, 0.55f, 0.25f);

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Mesh bodyMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);

            _pencilTransforms = new Transform[PoolSize];
            _pencilRenderers = new Renderer[PoolSize];
            _pencilCones = new GameObject[PoolSize];
            _pencilLeads = new GameObject[PoolSize];
            _tProgress = new float[PoolSize];
            _activeSlots = new bool[PoolSize];

            Transform parent = ConveyorRoot != null ? ConveyorRoot : transform;

            // Build Auto-Sharpener Gate arch on the east belt just before RobotPacker!
            if (_autoSharpenerGate == null && ConveyorRoot != null)
            {
                var gate = new GameObject("AutoSharpenerGate").transform;
                gate.SetParent(ConveyorRoot, false);
                gate.position = new Vector3(6.6f, 1.04f, -0.45f);
                var matGate = Palette.CreateLitMaterial("M_AutoSharpGate", Palette.AccentCyan, 0.6f, 0.2f, Palette.AccentCyan * 0.45f);
                var matFrame = Palette.CreateLitMaterial("M_AutoSharpFrame", Palette.Steel, 0.5f, 0.5f);
                var arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
                arch.transform.SetParent(gate, false);
                arch.transform.localPosition = new Vector3(0f, 0.46f, 0f);
                arch.transform.localScale = new Vector3(1.1f, 0.26f, 0.42f);
                Destroy(arch.GetComponent<Collider>());
                arch.GetComponent<Renderer>().sharedMaterial = matFrame;
                var strip = GameObject.CreatePrimitive(PrimitiveType.Cube);
                strip.transform.SetParent(gate, false);
                strip.transform.localPosition = new Vector3(0f, 0.36f, -0.22f);
                strip.transform.localScale = new Vector3(0.85f, 0.08f, 0.04f);
                Destroy(strip.GetComponent<Collider>());
                strip.GetComponent<Renderer>().sharedMaterial = matGate;
                _autoSharpenerGate = gate;
            }

            for (int i = 0; i < PoolSize; i++)
            {
                var root = new GameObject($"ConvPencil_{i}").transform;
                root.SetParent(parent, false);
                root.localRotation = Quaternion.Euler(0f, 0f, 90f);

                var bodyGo = new GameObject("Body");
                bodyGo.transform.SetParent(root, false);
                bodyGo.transform.localScale = new Vector3(0.085f, 0.22f, 0.085f);
                bodyGo.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
                var mr = bodyGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _matUnpainted;

                var coneGo = new GameObject("Cone");
                coneGo.transform.SetParent(root, false);
                coneGo.transform.localPosition = new Vector3(0f, 0.24f, 0f);
                coneGo.transform.localScale = new Vector3(0.062f, 0.045f, 0.062f);
                coneGo.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
                coneGo.AddComponent<MeshRenderer>().sharedMaterial = _matWoodCone;
                coneGo.SetActive(false);

                var leadGo = new GameObject("Lead");
                leadGo.transform.SetParent(root, false);
                leadGo.transform.localPosition = new Vector3(0f, 0.295f, 0f);
                leadGo.transform.localScale = new Vector3(0.025f, 0.032f, 0.025f);
                leadGo.AddComponent<MeshFilter>().sharedMesh = bodyMesh;
                leadGo.AddComponent<MeshRenderer>().sharedMaterial = _matLeadTip;
                leadGo.SetActive(false);

                root.gameObject.SetActive(false);
                _pencilTransforms[i] = root;
                _pencilRenderers[i] = mr;
                _pencilCones[i] = coneGo;
                _pencilLeads[i] = leadGo;
            }
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            var p = g.Profile;
            if (ConveyorRoot != null) ConveyorRoot.gameObject.SetActive(p.ConveyorsUnlocked);
            if (PaintBoothVisual != null) PaintBoothVisual.gameObject.SetActive(p.PaintBoothUnlocked);
            if (RobotArmPivot != null) RobotArmPivot.gameObject.SetActive(p.RobotPackerUnlocked);
            if (TruckRoot != null) TruckRoot.gameObject.SetActive(p.PressUnlocked || p.ConveyorsUnlocked || p.AutoTruckUnlocked);

            if (g.State != GameState.Playing) return;

            if (p.ConveyorsUnlocked && Waypoints != null && Waypoints.Length >= 2)
                UpdateSplineFlow(g, p);

            if (p.RobotPackerUnlocked)
            {
                if (RobotArmPivot != null)
                {
                    float swing = Mathf.Sin(Time.time * 3.8f) * 42f;
                    RobotArmPivot.localRotation = Quaternion.Euler(0f, swing, 0f);
                }

                _autoBoxTimer -= Time.deltaTime;
                if (_autoBoxTimer <= 0f)
                {
                    _autoBoxTimer = 0.65f;
                    g.AutoPackFromPipeline();
                }
            }

            if (p.AutoTruckUnlocked)
            {
                _autoTruckTimer -= Time.deltaTime;
                if (_autoTruckTimer <= 0f)
                {
                    _autoTruckTimer = 10f;
                    if (g.DispatchTruck(true) > 0)
                        _truckDriveAnim = 1f;
                }
            }

            AnimateTruck();
            AnimateAutonomousBots(g, p);
        }

        private void AnimateAutonomousBots(GameLoop g, PencilFactoryProfile p)
        {
            if (!p.AutoGatherUnlocked) return;
            _botPatrolPhase += Time.deltaTime * 0.32f;

            if (g.AutoLoggerVisual != null && g.AutoLoggerVisual.activeSelf)
            {
                float ping = Mathf.PingPong(_botPatrolPhase, 1f);
                Vector3 a = new Vector3(-2.5f, 0f, 5.2f);
                Vector3 b = new Vector3(-6.4f, 0f, 11.4f);
                Vector3 c = new Vector3(-11.2f, 0f, 8.4f);
                Vector3 pos = ping < 0.5f ? Vector3.Lerp(a, b, ping * 2f) : Vector3.Lerp(b, c, (ping - 0.5f) * 2f);
                Vector3 prev = g.AutoLoggerVisual.transform.position;
                Vector3 dir = pos - prev; dir.y = 0f;
                if (dir.sqrMagnitude > 0.00001f)
                    g.AutoLoggerVisual.transform.rotation = Quaternion.Slerp(g.AutoLoggerVisual.transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 6f);
                pos.y = Mathf.Abs(Mathf.Sin(Time.time * 8f)) * 0.06f;
                g.AutoLoggerVisual.transform.position = pos;
            }

            if (g.AutoMinerVisual != null && g.AutoMinerVisual.activeSelf)
            {
                float ping = Mathf.PingPong(_botPatrolPhase * 0.85f + 0.3f, 1f);
                Vector3 cavePos = new Vector3(14.5f, 0f, 19.6f);
                Vector3 midPos = new Vector3(11.6f, 0f, 12.0f);
                Vector3 bayPos = new Vector3(9.0f, 0f, 5.5f);
                Vector3 pos = ping < 0.5f ? Vector3.Lerp(cavePos, midPos, ping * 2f) : Vector3.Lerp(midPos, bayPos, (ping - 0.5f) * 2f);
                Vector3 prev = g.AutoMinerVisual.transform.position;
                Vector3 dir = pos - prev; dir.y = 0f;
                if (dir.sqrMagnitude > 0.00001f)
                    g.AutoMinerVisual.transform.rotation = Quaternion.Slerp(g.AutoMinerVisual.transform.rotation, Quaternion.LookRotation(dir.normalized), Time.deltaTime * 5f);
                g.AutoMinerVisual.transform.position = pos;
            }
        }

        public void TriggerTruckDepartureVisual()
        {
            _truckDriveAnim = 1f;
        }

        private void AnimateTruck()
        {
            if (TruckRoot == null) return;
            if (!_truckPosRecorded)
            {
                _truckHomePos = TruckRoot.localPosition;
                _truckPosRecorded = true;
            }

            if (_truckDriveAnim > 0f)
            {
                _truckDriveAnim = Mathf.MoveTowards(_truckDriveAnim, 0f, Time.deltaTime * 0.9f);
                float slide = Mathf.Sin(_truckDriveAnim * Mathf.PI) * 5.5f;
                TruckRoot.localPosition = _truckHomePos + Vector3.right * slide;
            }
        }

        private void UpdateSplineFlow(GameLoop g, PencilFactoryProfile p)
        {
            // Spawn pooled pencil silhouettes gliding along the spline without physics colliders
            float rate = p.PaintBoothUnlocked ? 0.32f : 0.55f;
            _spawnTimer -= Time.deltaTime;
            if (_spawnTimer <= 0f && p.RawPencils > 0)
            {
                _spawnTimer = rate;
                for (int i = 0; i < PoolSize; i++)
                {
                    if (!_activeSlots[i])
                    {
                        _activeSlots[i] = true;
                        _tProgress[i] = 0f;
                        _pencilTransforms[i].gameObject.SetActive(true);
                        _pencilRenderers[i].sharedMaterial = _matUnpainted;
                        if (_pencilCones[i] != null) _pencilCones[i].SetActive(false);
                        if (_pencilLeads[i] != null) _pencilLeads[i].SetActive(false);
                        break;
                    }
                }
            }

            float speed = p.PaintBoothUnlocked ? 0.36f : 0.24f;
            for (int i = 0; i < PoolSize; i++)
            {
                if (!_activeSlots[i]) continue;
                _tProgress[i] += speed * Time.deltaTime;

                if (_tProgress[i] >= 1f)
                {
                    _activeSlots[i] = false;
                    _pencilTransforms[i].gameObject.SetActive(false);
                    g.OnConveyorPencilCompleted();
                    continue;
                }

                // Stage 2 & 3: Switch paint coat cleanly after Paint Booth (t > 0.48)
                float t = _tProgress[i];
                if (p.PaintBoothUnlocked && t > 0.48f)
                {
                    var recipe = (PencilRecipe)p.ActiveRecipe;
                    _pencilRenderers[i].sharedMaterial = recipe == PencilRecipe.Diamond
                        ? _matPaintedDiamond
                        : (recipe == PencilRecipe.Color ? _matPaintedTeal : _matPaintedYellow);
                }

                // Stage 4: Emerge from AutoSharpenerGate (t > 0.78) with sharp wood cone & exposed lead!
                bool sharpened = t > 0.78f;
                if (_pencilCones[i] != null && _pencilCones[i].activeSelf != sharpened) _pencilCones[i].SetActive(sharpened);
                if (_pencilLeads[i] != null && _pencilLeads[i].activeSelf != sharpened) _pencilLeads[i].SetActive(sharpened);

                _pencilTransforms[i].position = SampleSpline(t);
                _pencilTransforms[i].localRotation = t > 0.68f ? Quaternion.Euler(90f, 0f, 0f) : Quaternion.Euler(0f, 0f, 90f);
            }
        }

        private Vector3 SampleSpline(float t)
        {
            int segs = Waypoints.Length - 1;
            float scaled = Mathf.Clamp01(t) * segs;
            int idx = Mathf.Min(segs - 1, Mathf.FloorToInt(scaled));
            float localT = scaled - idx;
            return Vector3.Lerp(Waypoints[idx].position, Waypoints[idx + 1].position, localT) + Vector3.up * 0.14f;
        }
    }
}
