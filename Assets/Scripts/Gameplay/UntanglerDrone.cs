using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Autonomous CleanWire helper drone that orbits the Mega Tangle Tower,
    /// zaps tangled cables with a visible cyan laser beam, and rains physical spools onto the street.
    /// </summary>
    public class UntanglerDrone : MonoBehaviour
    {
        public int DroneIndex = 0;
        public float OrbitRadius = 7.2f;
        public float OrbitHeight = 5.5f;
        public float OrbitSpeed = 0.85f;
        public float FireInterval = 0.95f;

        private LineRenderer _beam;
        private float _angle;
        private float _fireTimer;
        private float _beamShowTimer;

        public void Setup(int index, Material bodyMat, Material eyeMat, Material beamMat)
        {
            DroneIndex = index;
            _angle = index * (Mathf.PI * 2f / 8f);
            OrbitHeight = 3.2f + (index % 4) * 1.9f;
            OrbitRadius = 6.2f + (index % 3) * 1.3f;
            _fireTimer = 0.35f + (index % 5) * 0.18f;

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localScale = new Vector3(0.55f, 0.42f, 0.55f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Destroy(body.GetComponent<Collider>());

            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Eye";
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0f, 0f, 0.24f);
            eye.transform.localScale = new Vector3(0.22f, 0.22f, 0.14f);
            eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
            Destroy(eye.GetComponent<Collider>());

            foreach (float sx in new[] { -0.40f, 0.40f })
            {
                var pod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pod.name = $"Rotor_{sx}";
                pod.transform.SetParent(transform, false);
                pod.transform.localPosition = new Vector3(sx, 0.18f, 0f);
                pod.transform.localScale = new Vector3(0.24f, 0.04f, 0.24f);
                pod.GetComponent<Renderer>().sharedMaterial = eyeMat;
                Destroy(pod.GetComponent<Collider>());
            }

            _beam = gameObject.AddComponent<LineRenderer>();
            _beam.positionCount = 2;
            _beam.startWidth = 0.07f;
            _beam.endWidth = 0.03f;
            _beam.sharedMaterial = beamMat;
            _beam.enabled = false;
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null || g.State != GameState.Playing || g.MegaTower == null)
                return;

            _angle += OrbitSpeed * Time.deltaTime;
            Vector3 center = g.MegaTower.transform.position;
            float bob = Mathf.Sin(Time.time * 3.2f + DroneIndex) * 0.35f;
            Vector3 targetPos = center + new Vector3(Mathf.Cos(_angle) * OrbitRadius, OrbitHeight + bob, Mathf.Sin(_angle) * OrbitRadius);
            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 6f);
            transform.LookAt(center + Vector3.up * OrbitHeight);

            if (_beamShowTimer > 0f)
            {
                _beamShowTimer -= Time.deltaTime;
                if (_beamShowTimer <= 0f && _beam != null)
                    _beam.enabled = false;
            }

            _fireTimer -= Time.deltaTime;
            if (_fireTimer <= 0f)
            {
                _fireTimer = FireInterval;
                if (g.MegaTower.TryRipClosestTo(transform.position, 22f, 1, out Vector3 hitPoint))
                {
                    if (_beam != null)
                    {
                        _beam.SetPosition(0, transform.position + transform.forward * 0.3f);
                        _beam.SetPosition(1, hitPoint);
                        _beam.enabled = true;
                        _beamShowTimer = 0.14f;
                    }
                }
            }
        }
    }
}
