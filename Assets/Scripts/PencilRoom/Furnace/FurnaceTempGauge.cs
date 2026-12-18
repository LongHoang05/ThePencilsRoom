using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Controls the physical 3D dial needle (Mesh_0.022) of SM_Furnace_TempGauge.glb (ex-dongho.glb)
    /// mounted on the front face of the Station 2 Brick Furnace.
    /// Dial face calibration (local +Z points outward toward viewer -> positive angle = clockwise in Unity):
    ///   - 0°C   (Cold Blue start, 7:30)  = -135°
    ///   - 100°C (Blue/Green, 9:00)       = -90°
    ///   - 200°C (Green LOW, 10:30)       = -45°
    ///   - 300°C (Yellow MED, 12:00)      = 0°
    ///   - 400°C (Yellow/Orange, 1:30)    = +45°
    ///   - 500°C (Orange/Red, 3:00)       = +90°
    ///   - 600°C (Red OVERHEAT, 4:30)     = +135°
    /// </summary>
    public class FurnaceTempGauge : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private FurnaceController furnace;
        [SerializeField] private Transform needleTransform;

        [Header("Dial Angle Mapping (Degrees around local axis)")]
        [SerializeField] private Vector3 needleAxis = Vector3.forward;
        [SerializeField] private float minTempC = 0f;
        [SerializeField] private float maxTempC = 600f;
        [SerializeField] private float angleAtMinTemp = -135f;
        [SerializeField] private float angleAtMaxTemp = 135f;
        [SerializeField] private float overheatMaxAngle = 152f;

        [Header("Motion Feel")]
        [SerializeField] private float smoothTime = 0.22f;
        [SerializeField] private float overheatTremorDegrees = 2.4f;

        [Header("Serialized Zero-Point Calibration (12:00 = 300°C)")]
        [SerializeField] private Quaternion needleZeroLocalRotation = Quaternion.identity;
        [SerializeField] private bool hasCapturedZeroRot;

        private float _currentAngle;
        private float _angleVelocity;
        private bool _initialized;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void BindFromBuilder(FurnaceController controller, Transform needle)
        {
            furnace = controller;
            needleTransform = needle;
            if (needleTransform != null)
            {
                needleZeroLocalRotation = needleTransform.localRotation;
                hasCapturedZeroRot = true;
            }
            _initialized = false;
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            if (furnace == null)
                furnace = GetComponentInParent<FurnaceController>();
            if (needleTransform == null)
            {
                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Mesh_0.022" || t.name.IndexOf("Needle", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        needleTransform = t;
                        break;
                    }
                }
            }

            if (needleTransform != null && !hasCapturedZeroRot)
            {
                needleZeroLocalRotation = needleTransform.localRotation;
                hasCapturedZeroRot = true;
            }

            _currentAngle = ComputeTargetAngle(furnace != null ? furnace.CurrentTemperatureC : 45f);
            ApplyNeedleAngle(_currentAngle);
            _initialized = true;
        }

        private void LateUpdate()
        {
            if (!_initialized) InitializeIfNeeded();
            if (needleTransform == null || furnace == null) return;

            float tempC = furnace.CurrentTemperatureC;
            float targetAngle = ComputeTargetAngle(tempC);
            _currentAngle = Mathf.SmoothDamp(_currentAngle, targetAngle, ref _angleVelocity, smoothTime);

            float tremor = 0f;
            if (tempC > 480f)
            {
                float over01 = Mathf.InverseLerp(480f, 620f, tempC);
                tremor = (Mathf.PerlinNoise(Time.time * 18f, 3.7f) - 0.5f) * 2f * overheatTremorDegrees * over01;
            }
            else if (tempC > 120f)
            {
                tremor = Mathf.Sin(Time.time * 6.5f) * 0.45f;
            }

            ApplyNeedleAngle(_currentAngle + tremor);
        }

        public float ComputeTargetAngle(float tempC)
        {
            if (tempC <= maxTempC)
            {
                float t = Mathf.InverseLerp(minTempC, maxTempC, tempC);
                return Mathf.Lerp(angleAtMinTemp, angleAtMaxTemp, t);
            }
            float extra = Mathf.InverseLerp(maxTempC, maxTempC + 60f, tempC);
            return Mathf.Lerp(angleAtMaxTemp, overheatMaxAngle, extra);
        }

        private void ApplyNeedleAngle(float deg)
        {
            if (needleTransform == null) return;
            Vector3 ax = needleAxis.sqrMagnitude > 0.0001f ? needleAxis.normalized : Vector3.forward;
            needleTransform.localRotation = needleZeroLocalRotation * Quaternion.AngleAxis(deg, ax);
        }
    }
}
