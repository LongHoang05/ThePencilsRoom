using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Animates a multi-candle candelabra (or single candle) with:
    /// - Smooth PerlinNoise warm PointLight flicker + subtle shadow-dancing micro-drift (1 shared light = high FPS!)
    /// - Camera-facing soft warm Halo billboards around every flame
    /// - Per-candle randomized sway phase via MaterialPropertyBlock (zero material leaks!)
    /// - Horror draft reaction: flames flutter nervously when the Doctor AI or a sprinting player passes nearby
    /// - Optional [E] interaction to blow out / relight the candles for stealth gameplay!
    /// </summary>
    public class MansionCandleFlameRig : MonoBehaviour, IMansionInteractable
    {
        private static readonly int PhaseOffsetId = Shader.PropertyToID("_PhaseOffset");
        private static readonly int WindBoostId = Shader.PropertyToID("_WindBoost");
        private static readonly int BrightnessId = Shader.PropertyToID("_Brightness");

        [Header("Trạng Thái Nến (Candle State)")]
        public string PropLabel = "Chân Nến Đồng Cổ";
        public bool IsLit = true;
        public bool AllowToggleInteract = true;

        [Header("Tham Chiếu (Auto-Wired by Placer)")]
        public Light SharedPointLight;
        public Renderer[] FlameRenderers;
        public Transform[] HaloBillboards;

        [Header("Ánh Sáng Nhấp Nháy (Perlin Flicker)")]
        [Min(0f)] public float BaseLightIntensity = 2.65f;
        [Range(0f, 0.5f)] public float FlickerAmplitude = 0.17f;
        [Range(1f, 15f)] public float FlickerSpeed = 5.6f;
        [Tooltip("Dịch chuyển đèn nhẹ vài mm giúp bóng nến trên khăn trải bàn rung rinh tự nhiên.")]
        [Range(0f, 0.025f)] public float LightDriftMeters = 0.008f;

        [Header("Hiệu Ứng Gió Lùa Kinh Dị (Horror Draft)")]
        [Tooltip("Khi Giáo sư hoặc người chơi chạy ngang qua trong bán kính này, ngọn lửa sẽ chao đảo mạnh hơn.")]
        public float DraftDetectRadius = 3.8f;

        private Vector3 _baseLightLocalPos;
        private Vector3[] _baseHaloScales;
        private float[] _flamePhases;
        private MaterialPropertyBlock _mpb;
        private float _noiseSeed;
        private float _currentLitBlend;
        private float _currentWindBoost;
        private Transform _cachedDoctor;
        private Transform _cachedPlayer;
        private float _nextActorCheckTime;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            _noiseSeed = Mathf.Abs(transform.position.x * 13.7f + transform.position.z * 7.3f) % 97f;
            _currentLitBlend = IsLit ? 1f : 0f;

            if (SharedPointLight != null)
                _baseLightLocalPos = SharedPointLight.transform.localPosition;

            if (FlameRenderers != null && FlameRenderers.Length > 0)
            {
                _flamePhases = new float[FlameRenderers.Length];
                for (int i = 0; i < FlameRenderers.Length; i++)
                    _flamePhases[i] = _noiseSeed + i * 2.37f;
            }

            if (HaloBillboards != null && HaloBillboards.Length > 0)
            {
                _baseHaloScales = new Vector3[HaloBillboards.Length];
                for (int i = 0; i < HaloBillboards.Length; i++)
                    _baseHaloScales[i] = HaloBillboards[i] != null ? HaloBillboards[i].localScale : Vector3.one * 0.11f;
            }

            ApplyFlameVisuals(0f, _currentLitBlend);
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            if (!AllowToggleInteract) return string.Empty;
            return IsLit ? $"[E] Thổi tắt: {PropLabel}" : $"[E] Thắp sáng: {PropLabel}";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (!AllowToggleInteract) return;
            IsLit = !IsLit;
            if (player != null)
            {
                player.ShowToast(IsLit
                    ? $"Đã thắp lại {PropLabel}."
                    : $"Đã thổi tắt {PropLabel} — căn phòng chìm vào bóng tối...", 2.4f);
            }
        }

        private void Update()
        {
            float targetLit = IsLit ? 1f : 0f;
            _currentLitBlend = Mathf.MoveTowards(_currentLitBlend, targetLit, Time.deltaTime * 5.5f);

            // Detect nearby Doctor AI or sprinting player for atmospheric candle draft flutter!
            float targetWind = ComputeDraftIntensity();
            _currentWindBoost = Mathf.Lerp(_currentWindBoost, targetWind, Time.deltaTime * 4.5f);

            // Smooth PerlinNoise light flicker
            float t = Time.time * FlickerSpeed;
            float n1 = Mathf.PerlinNoise(_noiseSeed, t);
            float n2 = Mathf.PerlinNoise(_noiseSeed + 31.4f, t * 2.3f);
            float flickerWave = (n1 * 0.65f + n2 * 0.35f) * 2f - 1f; // [-1 .. +1]
            float dynamicAmp = FlickerAmplitude * (1f + _currentWindBoost * 0.9f);

            if (SharedPointLight != null)
            {
                bool lightActive = _currentLitBlend > 0.01f;
                if (SharedPointLight.enabled != lightActive)
                    SharedPointLight.enabled = lightActive;

                if (lightActive)
                {
                    SharedPointLight.intensity = Mathf.Max(0f, BaseLightIntensity * (1f + flickerWave * dynamicAmp) * _currentLitBlend);
                    if (LightDriftMeters > 0.0001f)
                    {
                        float dx = (Mathf.PerlinNoise(_noiseSeed + 5.1f, t * 0.9f) - 0.5f) * 2f * LightDriftMeters * (1f + _currentWindBoost);
                        float dz = (Mathf.PerlinNoise(_noiseSeed + 19.7f, t * 0.9f) - 0.5f) * 2f * LightDriftMeters * (1f + _currentWindBoost);
                        SharedPointLight.transform.localPosition = _baseLightLocalPos + new Vector3(dx, 0f, dz);
                    }
                }
            }

            ApplyFlameVisuals(flickerWave, _currentLitBlend);
        }

        private void LateUpdate()
        {
            // Keep soft warm halo quads smoothly facing the active camera
            if (HaloBillboards == null || HaloBillboards.Length == 0 || _currentLitBlend <= 0.01f) return;
            Camera cam = Camera.main;
            if (cam == null) return;
            Quaternion camRot = cam.transform.rotation;

            float haloPulse = 1f + Mathf.Sin(Time.time * 6.4f + _noiseSeed) * 0.06f;
            for (int i = 0; i < HaloBillboards.Length; i++)
            {
                Transform h = HaloBillboards[i];
                if (h == null) continue;
                h.rotation = camRot;
                if (_baseHaloScales != null && i < _baseHaloScales.Length)
                    h.localScale = _baseHaloScales[i] * (haloPulse * _currentLitBlend);
            }
        }

        private void ApplyFlameVisuals(float flickerWave, float litBlend)
        {
            bool visible = litBlend > 0.01f;

            if (FlameRenderers != null)
            {
                for (int i = 0; i < FlameRenderers.Length; i++)
                {
                    Renderer r = FlameRenderers[i];
                    if (r == null) continue;
                    if (r.enabled != visible) r.enabled = visible;
                    if (!visible) continue;

                    float phase = (_flamePhases != null && i < _flamePhases.Length) ? _flamePhases[i] : i * 2.1f;
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetFloat(PhaseOffsetId, phase);
                    _mpb.SetFloat(WindBoostId, _currentWindBoost);
                    _mpb.SetFloat(BrightnessId, litBlend * (1f + flickerWave * 0.08f));
                    r.SetPropertyBlock(_mpb);
                }
            }

            if (HaloBillboards != null)
            {
                for (int i = 0; i < HaloBillboards.Length; i++)
                {
                    Transform h = HaloBillboards[i];
                    if (h == null) continue;
                    if (h.gameObject.activeSelf != visible)
                        h.gameObject.SetActive(visible);
                }
            }
        }

        private float ComputeDraftIntensity()
        {
            if (Time.time >= _nextActorCheckTime)
            {
                _nextActorCheckTime = Time.time + 1.5f;
                if (_cachedDoctor == null)
                {
                    var doc = FindAnyObjectByType<DoctorAIController>();
                    if (doc != null) _cachedDoctor = doc.transform;
                }
                if (_cachedPlayer == null)
                {
                    var pl = FindAnyObjectByType<MansionTestPlayer>();
                    if (pl != null) _cachedPlayer = pl.transform;
                }
            }

            float draft = 0f;
            float rSq = DraftDetectRadius * DraftDetectRadius;
            Vector3 myPos = transform.position;

            if (_cachedDoctor != null)
            {
                float dSq = (_cachedDoctor.position - myPos).sqrMagnitude;
                if (dSq < rSq)
                    draft = Mathf.Max(draft, (1f - Mathf.Sqrt(dSq) / DraftDetectRadius) * 1.45f);
            }

            if (_cachedPlayer != null)
            {
                float dSq = (_cachedPlayer.position - myPos).sqrMagnitude;
                if (dSq < rSq * 0.55f)
                {
                    var tp = _cachedPlayer.GetComponent<MansionTestPlayer>();
                    float factor = (tp != null && tp.IsSprinting) ? 1.2f : 0.35f;
                    draft = Mathf.Max(draft, (1f - Mathf.Sqrt(dSq) / (DraftDetectRadius * 0.74f)) * factor);
                }
            }

            return Mathf.Clamp(draft, 0f, 1.8f);
        }
    }
}
