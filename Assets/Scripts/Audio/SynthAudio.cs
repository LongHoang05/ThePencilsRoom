using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Procedural PCM audio synthesizer: upbeat C-G-Am-F background groove plus tactile gameplay SFX
    /// (tension pull, snap, combo chimes, breaker clack, recycler crunch, cluster clear sting).
    /// </summary>
    public class SynthAudio : MonoBehaviour
    {
        public static SynthAudio Instance { get; private set; }

        [Range(0f, 1f)] public float MusicVolume = 0.55f;
        [Range(0f, 1f)] public float SFXVolume = 0.80f;

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private bool _isDucked;

        private AudioClip _clipScan;
        private AudioClip _clipSnap;
        private AudioClip _clipSpool;
        private AudioClip _clipCoin;
        private AudioClip _clipZap;
        private AudioClip _clipVictory;
        private AudioClip _clipFail;
        private AudioClip _clipClick;
        private AudioClip _clipLadderStep;
        private AudioClip _clipLadderPlace;
        private AudioClip _clipBreaker;
        private AudioClip _clipRecycle;
        private AudioClip _clipTension;
        private AudioClip _clipMusicGroove;

        private const int SampleRate = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _ambientSource = gameObject.AddComponent<AudioSource>();
            _ambientSource.loop = true;
            _ambientSource.spatialBlend = 0f;

            BuildAllClips();
            _ambientSource.clip = _clipMusicGroove;
            UpdateVolumes();
            _ambientSource.Play();
        }

        public void SetPausedDuck(bool paused)
        {
            _isDucked = paused;
            UpdateVolumes();
        }

        public void SetMusicVolume(float v)
        {
            MusicVolume = Mathf.Clamp01(v);
            UpdateVolumes();
        }

        public void SetSFXVolume(float v)
        {
            SFXVolume = Mathf.Clamp01(v);
            UpdateVolumes();
        }

        private void UpdateVolumes()
        {
            float duck = _isDucked ? 0.45f : 1f;
            if (_ambientSource != null)
                _ambientSource.volume = MusicVolume * 0.34f * duck;
        }

        private void PlaySfx(AudioClip clip, float gain = 1f, float pitch = 1f, float pitchJitter = 0.05f)
        {
            if (clip == null || _sfxSource == null || SFXVolume <= 0.001f)
                return;

            _sfxSource.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, SFXVolume * gain);
        }

        public void PlayScan() => PlaySfx(_clipScan, 0.72f, 1f, 0.04f);
        public void PlayCutSnap() => PlaySfx(_clipSnap, 0.95f, 1f, 0.08f);
        public void PlaySpoolReel() => PlaySfx(_clipSpool, 0.65f, 1f, 0.06f);
        public void PlayCoin() => PlaySfx(_clipCoin, 0.75f, 1f, 0.05f);
        public void PlayComboCoin(int combo) => PlaySfx(_clipCoin, 0.80f, Mathf.Min(1.55f, 1f + (combo - 1) * 0.11f), 0.01f);
        public void PlayZap() => PlaySfx(_clipZap, 0.85f, 1f, 0.03f);
        public void PlayVictory() => PlaySfx(_clipVictory, 0.85f, 1f, 0f);
        public void PlayClusterClear() => PlaySfx(_clipVictory, 0.75f, 1.12f, 0f);
        public void PlayFail() => PlaySfx(_clipFail, 0.80f, 1f, 0f);
        public void PlayUiClick() => PlaySfx(_clipClick, 0.55f, 1f, 0.06f);
        public void PlayLadderStep() => PlaySfx(_clipLadderStep, 0.55f, 1f, 0.09f);
        public void PlayLadderPlace() => PlaySfx(_clipLadderPlace, 0.75f, 1f, 0.04f);
        public void PlayBreakerFlip() => PlaySfx(_clipBreaker, 0.90f, 1f, 0.03f);
        public void PlayRecycleDump() => PlaySfx(_clipRecycle, 0.88f, 1f, 0.04f);
        public void PlayTensionTick(float norm) => PlaySfx(_clipTension, 0.38f, Mathf.Lerp(0.85f, 1.65f, norm), 0.01f);

        private void BuildAllClips()
        {
            _clipScan = CreateSweep("ScanSweep", 0.14f, 640f, 1320f, 0.35f, false);
            _clipSnap = CreateSnap("CutSnap", 0.12f);
            _clipSpool = CreateSweep("SpoolReel", 0.24f, 240f, 520f, 0.30f, true);
            _clipCoin = CreateTriad("CoinChime", new[] { 987.77f, 1318.51f }, 0.085f, 0.35f);
            _clipZap = CreateZap("SafeZap", 0.26f);
            _clipVictory = CreateTriad("VictorySting", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.12f, 0.40f);
            _clipFail = CreateTriad("ShiftEndSting", new[] { 392f, 349.23f, 293.66f }, 0.16f, 0.35f);
            _clipClick = CreateClick("UiClick", 0.025f);
            _clipLadderStep = CreateSweep("LadderStep", 0.055f, 380f, 220f, 0.28f, false);
            _clipLadderPlace = CreateSnap("LadderPlace", 0.14f);
            _clipBreaker = CreateSweep("BreakerFlip", 0.11f, 280f, 110f, 0.50f, false);
            _clipRecycle = CreateTriad("RecycleDump", new[] { 329.63f, 440f, 659.25f, 880f }, 0.08f, 0.38f);
            _clipTension = CreateSweep("TensionTick", 0.045f, 320f, 440f, 0.28f, false);
            _clipMusicGroove = CreateUpbeatGroove("WiretownGroove", 8.0f);
        }

        private static void ApplyFade(float[] samples, float fadeSeconds = 0.005f)
        {
            int fadeCount = Mathf.Min(samples.Length / 2, Mathf.RoundToInt(fadeSeconds * SampleRate));
            for (int i = 0; i < fadeCount; i++)
            {
                float w = (float)i / Mathf.Max(1, fadeCount);
                samples[i] *= w;
                samples[samples.Length - 1 - i] *= w;
            }
        }

        private static AudioClip CreateSweep(string name, float dur, float f0, float f1, float amp, bool mod)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = 1f - t * 0.7f;
                float s = Mathf.Sin(phase) * (mod ? (0.65f + 0.35f * Mathf.Sin(t * 50f)) : 1f);
                data[i] = s * amp * env;
            }
            ApplyFade(data);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSnap(string name, float dur)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            var rng = new System.Random(101);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(560f, 130f, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Exp(-t * 13f);
                float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 25f) * 0.5f;
                data[i] = (Mathf.Sin(phase) * 0.55f + noise) * env;
            }
            ApplyFade(data, 0.003f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateZap(string name, float dur)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            var rng = new System.Random(42);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = 145f + Mathf.Sin(t * 95f) * 35f;
                phase += freq / SampleRate;
                float saw = (phase % 1f) * 2f - 1f;
                float buzz = ((float)rng.NextDouble() * 2f - 1f) * 0.25f;
                float env = 1f - t * 0.65f;
                data[i] = Mathf.Clamp((saw * 0.45f + buzz) * env * 0.65f, -0.8f, 0.8f);
            }
            ApplyFade(data);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTriad(string name, float[] freqs, float noteDur, float amp)
        {
            int noteLen = Mathf.RoundToInt(noteDur * SampleRate);
            int total = noteLen * freqs.Length;
            float[] data = new float[total];
            for (int n = 0; n < freqs.Length; n++)
            {
                float f = freqs[n];
                int start = n * noteLen;
                for (int i = 0; i < noteLen; i++)
                {
                    float t = (float)i / noteLen;
                    float env = Mathf.Sin(Mathf.Min(1f, t * 8f) * Mathf.PI * 0.5f) * (1f - t * 0.65f);
                    float s = Mathf.Sin(2f * Mathf.PI * f * i / SampleRate) * 0.75f
                            + Mathf.Sin(4f * Mathf.PI * f * i / SampleRate) * 0.18f;
                    data[start + i] = s * amp * env;
                }
            }
            ApplyFade(data);
            var clip = AudioClip.Create(name, total, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateClick(string name, float dur)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            var rng = new System.Random(7);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float w = (float)rng.NextDouble() * 2f - 1f;
                prev = prev * 0.65f + w * 0.35f;
                data[i] = prev * (1f - t) * 0.45f;
            }
            ApplyFade(data, 0.002f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateUpbeatGroove(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            // 16 steps across 8 seconds (120 BPM half-second bars): C - G - Am - F upbeat marimba-like plucks
            float[] bassRoots = { 130.81f, 98.00f, 110.00f, 87.31f };
            float[][] arpNotes =
            {
                new[] { 261.63f, 329.63f, 392.00f, 523.25f },
                new[] { 196.00f, 246.94f, 293.66f, 392.00f },
                new[] { 220.00f, 261.63f, 329.63f, 440.00f },
                new[] { 174.61f, 220.00f, 261.63f, 349.23f },
            };

            int steps = 32; // 4 chords x 8 eighth-notes
            int stepLen = len / steps;
            for (int s = 0; s < steps; s++)
            {
                int chord = s / 8;
                int sub = s % 8;
                float bassF = bassRoots[chord];
                float arpF = arpNotes[chord][(sub % 4)];
                bool playBass = (sub == 0 || sub == 3 || sub == 6);
                bool playArp = (sub % 2 == 0 || sub == 5);

                for (int i = 0; i < stepLen; i++)
                {
                    int idx = s * stepLen + i;
                    if (idx >= len) break;
                    float lt = (float)i / stepLen;
                    float env = Mathf.Sin(Mathf.Min(1f, lt * 12f) * Mathf.PI * 0.5f) * Mathf.Exp(-lt * 4.5f);
                    float sample = 0f;
                    if (playBass)
                        sample += Mathf.Sin(2f * Mathf.PI * bassF * idx / SampleRate) * 0.28f * Mathf.Exp(-lt * 3.0f);
                    if (playArp)
                        sample += Mathf.Sin(2f * Mathf.PI * arpF * idx / SampleRate) * 0.18f * env;
                    data[idx] = sample;
                }
            }

            ApplyFade(data, 0.01f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
