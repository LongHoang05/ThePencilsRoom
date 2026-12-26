using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Interactive 1950s Vacuum-Tube Table Radio for MansionMap.unity:
    /// - [E] turns the radio ON/OFF with a crisp mechanical rotary power-knob click.
    /// - Warm amber vacuum-tube dial glow + subtle jittering red tuning needle.
    /// - Synthesizes authentic 1950s AM static + ghostly distant broadcast warble (or plays CustomRadioLoopClip if assigned).
    /// - Acts as a tactical Stealth Decoy: while ON, emits MansionNoiseBus alerts every few seconds to lure the Doctor AI!
    /// </summary>
    public class MansionVintageRadio : MonoBehaviour, IMansionInteractable
    {
        [Header("Radio Moving Parts")]
        public Transform PowerKnob;
        public Transform TuningNeedle;
        public Renderer DialGlowRenderer;
        public Light DialGlowLight;

        [Header("State & Lure Settings")]
        public bool IsTurnedOn = false;
        public float NoiseRadius = 16.5f;
        public float NoiseEmitInterval = 4.5f;

        [Header("Spatial Audio")]
        [Range(0f, 1f)] public float RadioVolume = 0.34f;
        public float MaxHearingDistance = 11.5f;
        [Tooltip("Tùy chọn: Kéo file .mp3/.wav nhạc radio 1950s hoặc tiếng rè thật vào đây (để trống sẽ tự mô phỏng AM static).")]
        public AudioClip CustomRadioLoopClip;

        [Header("1954 Night Broadcast Clue (Dining Clock Hour IX)")]
        public bool BroadcastClockHourClue = true;
        public float BroadcastCueInterval = 9.5f;
        public string[] BroadcastSubtitles =
        {
            "♪ [Đài Radio 1954 — rè sóng]: \"...Bản tin đêm... tiếng chuông thứ CHÍN vừa điểm...\" ♪",
            "♪ [Đài Radio 1954 — rè sóng]: \"...Đúng 9 giờ tối... sương dày phủ kín Dinh thự...\" ♪"
        };

        private Quaternion _knobOffRot;
        private Quaternion _knobOnRot;
        private Vector3 _needleBasePos;
        private float _knobT;
        private float _glowT;
        private float _noiseTimer;
        private float _broadcastTimer;
        private int _broadcastIndex;
        private MansionTestPlayer _cachedPlayer;

        private MaterialPropertyBlock _dialMpb;
        private AudioSource _loopSource;
        private AudioSource _sfxSource;
        private AudioClip _proceduralStaticClip;
        private AudioClip _switchClickClip;
        private AudioClip _broadcastChimeClip;

        private void Awake()
        {
            if (PowerKnob != null)
            {
                _knobOffRot = PowerKnob.localRotation;
                _knobOnRot = _knobOffRot * Quaternion.Euler(0f, 0f, 42f);
            }
            if (TuningNeedle != null)
                _needleBasePos = TuningNeedle.localPosition;

            _dialMpb = new MaterialPropertyBlock();
            SetupAudio();

            _knobT = IsTurnedOn ? 1f : 0f;
            _glowT = _knobT;
            ApplyVisualsImmediate();
            if (IsTurnedOn) StartRadioLoop();
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            return IsTurnedOn ? "Tắt" : "Bật";
        }

        public void Interact(MansionTestPlayer player)
        {
            IsTurnedOn = !IsTurnedOn;
            if (_sfxSource != null && _switchClickClip != null)
            {
                _sfxSource.pitch = IsTurnedOn ? 1.06f : 0.90f;
                _sfxSource.PlayOneShot(_switchClickClip, 0.72f);
            }

            if (IsTurnedOn)
            {
                StartRadioLoop();
                _noiseTimer = 0.6f; // Emit initial lure shortly after turning on
                _broadcastTimer = 2.2f; // Reveal eerie 1954 9-o'clock broadcast clue after tube warm-up!
                if (player != null) _cachedPlayer = player;
                player?.ShowToast("Đài Radio 1950s đang ấm bóng đèn & dò sóng — tiếng ồn có thể thu hút Giáo sư!", 2.8f);
            }
            else
            {
                StopRadioLoop();
                player?.ShowToast("Đã tắt Đài Radio.", 1.8f);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            float target = IsTurnedOn ? 1f : 0f;
            if (Mathf.Abs(_knobT - target) > 0.001f)
            {
                _knobT = Mathf.MoveTowards(_knobT, target, dt * 8f);
                if (PowerKnob != null)
                    PowerKnob.localRotation = Quaternion.Slerp(_knobOffRot, _knobOnRot, _knobT);
            }

            // Vacuum-tube warm-up glow (takes ~0.7s to warm up like authentic 1950s tubes!)
            if (Mathf.Abs(_glowT - target) > 0.001f || IsTurnedOn)
            {
                _glowT = Mathf.MoveTowards(_glowT, target, dt * (IsTurnedOn ? 1.4f : 2.6f));
                ApplyVisualsImmediate();
            }

            if (IsTurnedOn)
            {
                // Subtle ghostly tuning needle tremble
                if (TuningNeedle != null)
                {
                    float jitter = (Mathf.PerlinNoise(Time.time * 2.4f, 1.7f) - 0.5f) * 0.006f;
                    TuningNeedle.localPosition = _needleBasePos + Vector3.right * jitter;
                }

                // Periodically emit stealth lure noise to Doctor AI while radio plays
                _noiseTimer -= dt;
                if (_noiseTimer <= 0f)
                {
                    _noiseTimer = NoiseEmitInterval;
                    MansionNoiseBus.Emit(transform.position, MansionSoundType.PocketWatch, gameObject, radiusOverride: NoiseRadius);
                    if (MansionGameState.Instance != null)
                        MansionGameState.Instance.EmitNoise(transform.position, NoiseRadius);
                }

                // Ghostly 1954 night broadcast cue revealing Hour = IX (9h) while player is within hearing range!
                if (BroadcastClockHourClue && BroadcastSubtitles != null && BroadcastSubtitles.Length > 0)
                {
                    _broadcastTimer -= dt;
                    if (_broadcastTimer <= 0f)
                    {
                        _broadcastTimer = BroadcastCueInterval;
                        if (_cachedPlayer == null) _cachedPlayer = FindAnyObjectByType<MansionTestPlayer>();
                        if (_cachedPlayer != null &&
                            Vector3.Distance(_cachedPlayer.transform.position, transform.position) <= MaxHearingDistance)
                        {
                            if (_sfxSource != null && _broadcastChimeClip != null)
                            {
                                _sfxSource.pitch = 1f;
                                _sfxSource.PlayOneShot(_broadcastChimeClip, 0.52f);
                            }
                            string line = BroadcastSubtitles[_broadcastIndex % BroadcastSubtitles.Length];
                            _broadcastIndex++;
                            _cachedPlayer.ShowToast(line, 4.6f);
                        }
                    }
                }
            }
            else if (TuningNeedle != null)
            {
                TuningNeedle.localPosition = Vector3.Lerp(TuningNeedle.localPosition, _needleBasePos, dt * 8f);
            }
        }

        private void ApplyVisualsImmediate()
        {
            float flicker = IsTurnedOn ? (0.90f + 0.10f * Mathf.PerlinNoise(Time.time * 9.5f, 3.1f)) : 1f;
            float g = _glowT * flicker;

            if (DialGlowLight != null)
            {
                DialGlowLight.enabled = g > 0.02f;
                DialGlowLight.intensity = 0.42f * g;
            }

            if (DialGlowRenderer != null)
            {
                DialGlowRenderer.GetPropertyBlock(_dialMpb);
                Color baseCol = Color.Lerp(new Color(0.18f, 0.15f, 0.10f, 1f), new Color(1.0f, 0.78f, 0.34f, 1f), g);
                Color emCol = new Color(1.35f, 0.76f, 0.18f) * g;
                _dialMpb.SetColor("_BaseColor", baseCol);
                _dialMpb.SetColor("_EmissionColor", emCol);
                DialGlowRenderer.SetPropertyBlock(_dialMpb);
            }
        }

        private void StartRadioLoop()
        {
            if (_loopSource == null) return;
            _loopSource.clip = CustomRadioLoopClip != null ? CustomRadioLoopClip : _proceduralStaticClip;
            _loopSource.volume = RadioVolume;
            if (!_loopSource.isPlaying && _loopSource.clip != null)
                _loopSource.Play();
        }

        private void StopRadioLoop()
        {
            if (_loopSource != null && _loopSource.isPlaying)
                _loopSource.Stop();
        }

        private void SetupAudio()
        {
            _loopSource = gameObject.AddComponent<AudioSource>();
            _loopSource.playOnAwake = false;
            _loopSource.loop = true;
            _loopSource.spatialBlend = 1f;
            _loopSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _loopSource.minDistance = 1.2f;
            _loopSource.maxDistance = MaxHearingDistance;
            _loopSource.dopplerLevel = 0f;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.loop = false;
            _sfxSource.spatialBlend = 1f;
            _sfxSource.rolloffMode = AudioRolloffMode.Logarithmic;
            _sfxSource.minDistance = 1.0f;
            _sfxSource.maxDistance = 7.0f;
            _sfxSource.dopplerLevel = 0f;

            _switchClickClip = CreateSwitchClickClip();
            _proceduralStaticClip = CreateVintageAmStaticClip();
            _broadcastChimeClip = CreateBroadcastTimePipClip();
        }

        private static AudioClip CreateBroadcastTimePipClip()
        {
            // Eerie 1950s AM BBC-style 3-pip radio time-signal + muffled hollow chime!
            const int sr = 22050;
            const float dur = 1.65f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            uint seed = 0x195409u;
            float[] pips = { 0.05f, 0.42f, 0.79f };
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                seed = seed * 1664525u + 1013904223u;
                float n = ((seed & 0xFFFF) / 32768f) - 1f;
                float s = 0f;
                for (int p = 0; p < pips.Length; p++)
                {
                    float dt = t - pips[p];
                    float pipDur = (p == 2) ? 0.48f : 0.14f;
                    if (dt >= 0f && dt < pipDur)
                    {
                        float env = Mathf.Sin((dt / pipDur) * Mathf.PI);
                        float freq = (p == 2) ? 880f : 1000f;
                        // Band-limited AM warble
                        float tone = Mathf.Sin(2f * Mathf.PI * freq * dt + Mathf.Sin(2f * Mathf.PI * 5f * t) * 0.4f);
                        s += tone * env * (0.42f + 0.15f * n);
                    }
                }
                data[i] = Mathf.Clamp(s * 0.72f, -1f, 1f);
            }
            AudioClip c = AudioClip.Create("Radio_1954_TimeSignal", len, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip CreateSwitchClickClip()
        {
            const int sr = 22050;
            int len = Mathf.RoundToInt(sr * 0.055f);
            float[] data = new float[len];
            uint seed = 0x1954B4u;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                seed = seed * 1664525u + 1013904223u;
                float n = ((seed & 0xFFFF) / 32768f) - 1f;
                float snap = Mathf.Sin(2f * Mathf.PI * 1900f * t) * 0.5f * Mathf.Exp(-t * 140f);
                float body = Mathf.Sin(2f * Mathf.PI * 480f * t) * 0.4f * Mathf.Exp(-t * 75f);
                data[i] = Mathf.Clamp((snap + body + n * 0.35f * Mathf.Exp(-t * 180f)) * 0.85f, -1f, 1f);
            }
            AudioClip c = AudioClip.Create("Radio_PowerClick", len, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private static AudioClip CreateVintageAmStaticClip()
        {
            const int sr = 22050;
            const float dur = 4.0f;
            int len = Mathf.RoundToInt(sr * dur);
            float[] data = new float[len];
            uint seed = 0xA1950C3u;
            float lp = 0f;

            for (int i = 0; i < len; i++)
            {
                float t = (float)i / sr;
                seed = seed * 1664525u + 1013904223u;
                float white = ((seed & 0xFFFF) / 32768f) - 1f;

                // Warm band-limited AM tube hiss
                lp += 0.24f * (white - lp);
                float hiss = lp * 0.42f;

                // Occasional vinyl/AM crackle pops
                seed = seed * 1664525u + 1013904223u;
                float pop = ((seed & 0xFFFF) < 42) ? ((((seed >> 16) & 1) == 0 ? 1f : -1f) * 0.65f) : 0f;

                // Faint 60 Hz tube mains hum + eerie drifting AM heterodyne carrier whistle
                float hum = Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.08f;
                float drift = Mathf.Sin(2f * Mathf.PI * 0.25f * t); // seamless 4s loop!
                float carrier = Mathf.Sin(2f * Mathf.PI * (640f + 18f * drift) * t) * 0.045f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.5f * t));

                data[i] = Mathf.Clamp(hiss + pop + hum + carrier, -1f, 1f);
            }

            AudioClip c = AudioClip.Create("Radio_1950s_AMStatic", len, 1, sr, false);
            c.SetData(data, 0);
            return c;
        }

        private void OnDestroy()
        {
            if (_proceduralStaticClip != null) Destroy(_proceduralStaticClip);
            if (_switchClickClip != null) Destroy(_switchClickClip);
        }
    }
}
