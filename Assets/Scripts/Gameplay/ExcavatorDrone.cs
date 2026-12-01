using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Autonomous Himalaya Excavator Drone that orbits Mount Everest,
    /// zaps the highest remaining peaks with a laser beam, and showers snow/gold chunks down the slope.
    /// </summary>
    public class ExcavatorDrone : MonoBehaviour
    {
        public int DroneIndex = 0;
        public float OrbitRadius = 18f;
        public float OrbitHeight = 24f;
        public float OrbitSpeed = 0.65f;
        public float FireInterval = 0.95f;

        private LineRenderer _beam;
        private float _angle;
        private float _fireTimer;
        private float _beamShowTimer;

        public void Setup(int index, Material bodyMat, Material eyeMat, Material beamMat)
        {
            DroneIndex = index;
            _angle = index * (Mathf.PI * 2f / 8f);
            OrbitHeight = 20f + (index % 4) * 4.5f;
            OrbitRadius = 17f + (index % 3) * 4.5f;
            _fireTimer = 0.4f + (index % 5) * 0.18f;

            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            body.name = "Body";
            body.transform.SetParent(transform, false);
            body.transform.localScale = new Vector3(0.85f, 0.58f, 0.85f);
            body.GetComponent<Renderer>().sharedMaterial = bodyMat;
            Destroy(body.GetComponent<Collider>());

            var eye = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            eye.name = "Eye";
            eye.transform.SetParent(transform, false);
            eye.transform.localPosition = new Vector3(0f, 0f, 0.36f);
            eye.transform.localScale = new Vector3(0.32f, 0.32f, 0.22f);
            eye.GetComponent<Renderer>().sharedMaterial = eyeMat;
            Destroy(eye.GetComponent<Collider>());

            foreach (float sx in new[] { -0.62f, 0.62f })
            {
                var pod = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pod.name = $"Rotor_{sx}";
                pod.transform.SetParent(transform, false);
                pod.transform.localPosition = new Vector3(sx, 0.26f, 0f);
                pod.transform.localScale = new Vector3(0.36f, 0.05f, 0.36f);
                pod.GetComponent<Renderer>().sharedMaterial = eyeMat;
                Destroy(pod.GetComponent<Collider>());
            }

            _beam = gameObject.AddComponent<LineRenderer>();
            _beam.positionCount = 2;
            _beam.startWidth = 0.14f;
            _beam.endWidth = 0.06f;
            _beam.sharedMaterial = beamMat;
            _beam.enabled = false;
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null || g.State != GameState.Playing || g.Everest == null || g.Everest.IsFlattened)
            {
                if (_beam != null && _beam.enabled) _beam.enabled = false;
                return;
            }

            _angle += OrbitSpeed * Time.deltaTime;
            Vector3 center = g.Everest.transform.position;
            float bob = Mathf.Sin(Time.time * 2.8f + DroneIndex) * 0.65f;
            float dynamicHeight = Mathf.Max(8f, g.Everest.CurrentPeakMeters * 0.0028f + (DroneIndex % 4) * 3.2f);
            Vector3 targetPos = center + new Vector3(Mathf.Cos(_angle) * OrbitRadius, dynamicHeight + bob, Mathf.Sin(_angle) * OrbitRadius);

            transform.position = Vector3.Lerp(transform.position, targetPos, Time.deltaTime * 5f);
            transform.LookAt(center + Vector3.up * (dynamicHeight * 0.65f));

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
                if (g.Everest.TryDigHighestPeak(2.2f, 0.65f, out Vector3 hitPoint))
                {
                    if (_beam != null)
                    {
                        _beam.SetPosition(0, transform.position + transform.forward * 0.4f);
                        _beam.SetPosition(1, hitPoint);
                        _beam.enabled = true;
                        _beamShowTimer = 0.16f;
                    }
                }
            }
        }
    }
}
