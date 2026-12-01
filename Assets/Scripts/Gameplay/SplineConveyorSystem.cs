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
        private float[] _tProgress;
        private bool[] _activeSlots;

        private float _spawnTimer;
        private float _autoBoxTimer;
        private float _autoTruckTimer = 10f;
        private float _truckDriveAnim;
        private Vector3 _truckHomePos;
        private bool _truckPosRecorded;

        private Material _matUnpainted;
        private Material _matPaintedYellow;
        private Material _matPaintedTeal;
        private Material _matPaintedDiamond;
        private Mesh _hexMesh;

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
            _matPaintedYellow = Palette.CreateLitMaterial("M_ConvYellow", Palette.PencilYellow, 0.65f, 0.10f);
            _matPaintedTeal = Palette.CreateLitMaterial("M_ConvTeal", Palette.PencilTeal, 0.65f, 0.10f);
            _matPaintedDiamond = Palette.CreateLitMaterial("M_ConvDiamond", Palette.PencilDiamond, 0.85f, 0.25f, Palette.PencilDiamond * 0.8f);

            var tmp = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            _hexMesh = tmp.GetComponent<MeshFilter>().sharedMesh;
            Destroy(tmp);

            _pencilTransforms = new Transform[PoolSize];
            _pencilRenderers = new Renderer[PoolSize];
            _tProgress = new float[PoolSize];
            _activeSlots = new bool[PoolSize];

            Transform parent = ConveyorRoot != null ? ConveyorRoot : transform;
            for (int i = 0; i < PoolSize; i++)
            {
                var go = new GameObject($"ConvPencil_{i}");
                go.transform.SetParent(parent, false);
                go.transform.localScale = new Vector3(0.08f, 0.42f, 0.08f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                var mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = _hexMesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = _matUnpainted;

                go.SetActive(false);
                _pencilTransforms[i] = go.transform;
                _pencilRenderers[i] = mr;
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

                // Switch material halfway when passing through the Electrostatic Paint Booth
                if (p.PaintBoothUnlocked && _tProgress[i] > 0.48f)
                {
                    var recipe = (PencilRecipe)p.ActiveRecipe;
                    _pencilRenderers[i].sharedMaterial = recipe == PencilRecipe.Diamond
                        ? _matPaintedDiamond
                        : (recipe == PencilRecipe.Color ? _matPaintedTeal : _matPaintedYellow);
                }

                _pencilTransforms[i].position = SampleSpline(_tProgress[i]);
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
