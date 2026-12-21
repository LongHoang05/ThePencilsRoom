using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Physically plausible Half-Life: Alyx style spring-damper sloshing liquid controller.
    /// Drives Mansion/LiquidWobble via MaterialPropertyBlock (zero GC / zero material leaks) so wine inside
    /// a Wine Glass or Wine Bottle always stays horizontal with gravity and sloshes organically when
    /// picked up, carried, tilted, shaken, or set down!
    /// </summary>
    [ExecuteAlways]
    [DefaultExecutionOrder(20)]
    public class MansionLiquidWobble : MonoBehaviour
    {
        private static readonly int PivotWsId     = Shader.PropertyToID("_PivotWS");
        private static readonly int FillWorldYId  = Shader.PropertyToID("_FillWorldY");
        private static readonly int WobbleXId     = Shader.PropertyToID("_WobbleX");
        private static readonly int WobbleZId     = Shader.PropertyToID("_WobbleZ");
        private static readonly int SloshEnergyId = Shader.PropertyToID("_SloshEnergy");

        [Header("Mực Rượu (Liquid Fill Level)")]
        [Tooltip("Vị trí tâm mực rượu theo trục Y local của ly/chai (m).")]
        public float LocalFillHeight = 0.145f;
        [Tooltip("Tâm thể tích chất lỏng theo trục Y local để giữ thể tích tự nhiên khi nghiêng ly/chai.")]
        public float LocalVolumeCenterY = 0.132f;

        [Header("Vật Lý Sóng Sánh (Spring-Damper Slosh)")]
        [Range(0.05f, 0.85f)] public float MaxWobble = 0.42f;
        [Range(0.5f, 5.0f)]   public float WobbleFrequency = 2.15f;
        [Range(0.5f, 6.0f)]   public float RecoveryDamping = 2.35f;
        [Range(0.5f, 8.0f)]   public float LinearImpulseGain = 3.2f;
        [Range(0.1f, 3.0f)]   public float AngularImpulseGain = 0.85f;

        private Renderer _renderer;
        private MaterialPropertyBlock _mpb;

        private Vector3 _lastPos;
        private Vector3 _lastUp;
        private float _wobbleAmpX;
        private float _wobbleAmpZ;
        private float _pulseTime;
        private bool _initialized;

        private void OnEnable()
        {
            _renderer = GetComponent<Renderer>();
            if (_mpb == null) _mpb = new MaterialPropertyBlock();
            _lastPos = transform.position;
            _lastUp = transform.up;
            _initialized = true;
            PushShaderProperties(0f, 0f, 0f);
        }

        private void LateUpdate()
        {
            if (_renderer == null)
            {
                _renderer = GetComponent<Renderer>();
                if (_renderer == null) return;
            }
            if (_mpb == null) _mpb = new MaterialPropertyBlock();

            if (!Application.isPlaying)
            {
                // Keep exact level preview cleanly visible in Edit Mode!
                PushShaderProperties(0f, 0f, 0f);
                return;
            }

            float dt = Mathf.Clamp(Time.deltaTime, 0.0001f, 0.05f);
            Vector3 pos = transform.position;
            Vector3 up = transform.up;

            if (!_initialized)
            {
                _lastPos = pos;
                _lastUp = up;
                _initialized = true;
            }

            // 1. Exponential damping back to calm flat surface
            float decay = Mathf.Exp(-RecoveryDamping * dt);
            _wobbleAmpX *= decay;
            _wobbleAmpZ *= decay;

            // 2. Measure true world linear velocity & rotational tilt velocity
            Vector3 vel = (pos - _lastPos) / dt;
            Vector3 upVel = (up - _lastUp) / dt;
            _lastPos = pos;
            _lastUp = up;

            // Inertia pushes liquid OPPOSITE to acceleration/movement!
            float addX = (-vel.x * LinearImpulseGain + upVel.x * AngularImpulseGain) * dt;
            float addZ = (-vel.z * LinearImpulseGain + upVel.z * AngularImpulseGain) * dt;

            // Vertical bobbing (walking footsteps / lifting glass up) also excites gentle slosh!
            if (Mathf.Abs(vel.y) > 0.15f)
            {
                addX += Mathf.Sin(Time.time * 13f) * Mathf.Abs(vel.y) * 0.45f * dt;
                addZ += Mathf.Cos(Time.time * 11f) * Mathf.Abs(vel.y) * 0.45f * dt;
            }

            _wobbleAmpX = Mathf.Clamp(_wobbleAmpX + addX, -MaxWobble, MaxWobble);
            _wobbleAmpZ = Mathf.Clamp(_wobbleAmpZ + addZ, -MaxWobble, MaxWobble);

            // 3. Harmonic wave oscillation (sloshes smoothly back & forth before settling!)
            _pulseTime += dt * WobbleFrequency * Mathf.PI * 2f;
            float waveX = _wobbleAmpX * Mathf.Sin(_pulseTime);
            float waveZ = _wobbleAmpZ * Mathf.Cos(_pulseTime * 0.92f);
            float sloshEnergy = Mathf.Clamp01((Mathf.Abs(_wobbleAmpX) + Mathf.Abs(_wobbleAmpZ)) * 3.5f);

            PushShaderProperties(waveX, waveZ, sloshEnergy);
        }

        private void PushShaderProperties(float wobbleX, float wobbleZ, float sloshEnergy)
        {
            if (_renderer == null) return;

            // Compute gravity-aware world fill Y:
            // When upright (up.y == 1), liquid level sits at LocalFillHeight.
            // When tilted sideways (up.y -> 0), liquid level smoothly settles toward LocalVolumeCenterY so it still fills the lower side naturally!
            Vector3 fillPtWS = transform.TransformPoint(new Vector3(0f, LocalFillHeight, 0f));
            Vector3 centerPtWS = transform.TransformPoint(new Vector3(0f, LocalVolumeCenterY, 0f));
            float uprightness = Mathf.Clamp01(Mathf.Abs(transform.up.y));
            float fillWorldY = Mathf.Lerp(centerPtWS.y, fillPtWS.y, uprightness);

            _renderer.GetPropertyBlock(_mpb);
            _mpb.SetVector(PivotWsId, new Vector4(centerPtWS.x, centerPtWS.y, centerPtWS.z, 1f));
            _mpb.SetFloat(FillWorldYId, fillWorldY);
            _mpb.SetFloat(WobbleXId, wobbleX);
            _mpb.SetFloat(WobbleZId, wobbleZ);
            _mpb.SetFloat(SloshEnergyId, sloshEnergy);
            _renderer.SetPropertyBlock(_mpb);
        }
    }
}
