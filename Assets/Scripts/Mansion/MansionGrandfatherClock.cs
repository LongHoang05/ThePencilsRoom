using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Animates a 1950s antique Grandfather Clock:
    /// - Smooth gravity-like pendulum swing (1 beat per second around local Z)
    /// - Slow eerie clockwise rotation on Minute & Hour hands around local Z
    /// - Subtle procedural 3D spatial tick-tock escapement sound (zero external audio asset required)
    /// </summary>
    public class MansionGrandfatherClock : MonoBehaviour
    {
        [Header("Clock Moving Pivots (Uniform 1,1,1 Pivots)")]
        public Transform PendulumPivot;
        public Transform MinuteHandPivot;
        public Transform HourHandPivot;

        [Header("Pendulum Motion")]
        [Tooltip("Maximum half-swing angle in degrees.")]
        public float PendulumMaxAngleDeg = 7.5f;

        [Tooltip("Full swing cycles per second (0.5 Hz = classic 1-second tick-tock grandfather pendulum).")]
        public float PendulumFrequencyHz = 0.5f;

        [Header("Clock Hands")]
        [Tooltip("1 = real time (1 min/min); higher values give an eerie slow-creeping horror feel.")]
        public float TimeSpeedMultiplier = 1f;

        [Tooltip("Direction of clockwise rotation around the hand pivot's local Z axis (+1 = clockwise when clock faces +Z).")]
        public float ClockwiseSign = 1f;

        [Header("Spatial Tick-Tock Audio")]
        public bool EnableTickTockAudio = true;

        [Range(0f, 1f)]
        public float TickVolume = 0.16f;

        public float MaxHearingDistance = 7.5f;

        private Quaternion _pendulumBaseRot;
        private Quaternion _minuteBaseRot;
        private Quaternion _hourBaseRot;
        private float _phase;
        private float _elapsedMinutes;
        private int _lastHalfBeat = -1;

        private AudioSource _audioSource;
        private AudioClip _tickClip;
        private AudioClip _tockClip;

        private void Awake()
        {
            if (PendulumPivot != null) _pendulumBaseRot = PendulumPivot.localRotation;
            if (MinuteHandPivot != null) _minuteBaseRot = MinuteHandPivot.localRotation;
            if (HourHandPivot != null) _hourBaseRot = HourHandPivot.localRotation;

            // Slight deterministic phase offset so multiple clocks never sound robotically synced
            _phase = (transform.position.x * 0.37f + transform.position.z * 0.19f) % (Mathf.PI * 2f);

            if (EnableTickTockAudio)
                SetupProceduralTickAudio();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // 1. Classic long-case pendulum swing (1 full back-and-forth every 2 seconds = 1 tick per second)
            _phase += dt * PendulumFrequencyHz * Mathf.PI * 2f;
            float swing = Mathf.Sin(_phase) * PendulumMaxAngleDeg;

            if (PendulumPivot != null)
                PendulumPivot.localRotation = _pendulumBaseRot * Quaternion.Euler(0f, 0f, swing);

            // 2. Clockwise hand progression
            _elapsedMinutes += (dt / 60f) * TimeSpeedMultiplier;
            float minuteDeg = _elapsedMinutes * 6f * ClockwiseSign; // 360 deg / 60 min
            float hourDeg = (_elapsedMinutes / 60f) * 30f * ClockwiseSign; // 360 deg / 12 hr

            if (MinuteHandPivot != null)
                MinuteHandPivot.localRotation = _minuteBaseRot * Quaternion.Euler(0f, 0f, minuteDeg);
            if (HourHandPivot != null)
                HourHandPivot.localRotation = _hourBaseRot * Quaternion.Euler(0f, 0f, hourDeg);

            // 3. Spatial tick-tock escapement click at every pendulum zero-crossing (once per second)
            if (EnableTickTockAudio && _audioSource != null)
            {
                int halfBeat = Mathf.FloorToInt(_phase / Mathf.PI);
                if (halfBeat != _lastHalfBeat)
                {
                    _lastHalfBeat = halfBeat;
                    AudioClip clip = (Mathf.Abs(halfBeat) % 2 == 0) ? _tickClip : _tockClip;
                    if (clip != null)
                    {
                        _audioSource.pitch = Random.Range(0.985f, 1.015f);
                        _audioSource.PlayOneShot(clip, TickVolume);
                    }
                }
            }
        }

        private void SetupProceduralTickAudio()
        {
            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null) _audioSource = gameObject.AddComponent<AudioSource>();
            _audioSource.playOnAwake = false;
            _audioSource.loop = false;
            _audioSource.spatialBlend = 1f;
            _audioSource.rolloffMode = AudioRolloffMode.Linear;
            _audioSource.minDistance = 0.8f;
            _audioSource.maxDistance = MaxHearingDistance;
            _audioSource.volume = 1f;
            _audioSource.dopplerLevel = 0f;

            _tickClip = CreateEscapementClickClip("GrandfatherClock_Tick", primaryHz: 1180f, woodBodyHz: 310f, decay: 46f);
            _tockClip = CreateEscapementClickClip("GrandfatherClock_Tock", primaryHz: 920f, woodBodyHz: 245f, decay: 40f);
        }

        private static AudioClip CreateEscapementClickClip(string clipName, float primaryHz, float woodBodyHz, float decay)
        {
            const int sampleRate = 22050;
            int length = Mathf.RoundToInt(sampleRate * 0.085f);
            float[] data = new float[length];

            // Deterministic crisp wooden-brass mechanical click with subtle hollow cabinet resonance
            uint seed = (uint)(primaryHz * 13f);
            for (int i = 0; i < length; i++)
            {
                float t = (float)i / sampleRate;
                float fastEnv = Mathf.Exp(-t * decay * 1.9f);
                float bodyEnv = Mathf.Exp(-t * decay * 0.65f);

                // Simple LCG micro-noise for mechanical transient
                seed = seed * 1664525u + 1013904223u;
                float noise = ((seed & 0xFFFF) / 32768f) - 1f;

                float click = Mathf.Sin(2f * Mathf.PI * primaryHz * t) * 0.50f * fastEnv;
                float wood  = Mathf.Sin(2f * Mathf.PI * woodBodyHz * t) * 0.42f * bodyEnv;
                float snap  = noise * 0.25f * Mathf.Exp(-t * 190f);

                data[i] = Mathf.Clamp((click + wood + snap) * 0.72f, -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(clipName, length, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private void OnDestroy()
        {
            if (_tickClip != null) Destroy(_tickClip);
            if (_tockClip != null) Destroy(_tockClip);
        }
    }
}
