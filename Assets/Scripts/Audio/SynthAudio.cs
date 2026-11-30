using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Procedural PCM audio synthesizer so every action has immediate audio feedback with zero external audio assets.
    /// Exposes MusicVolume / SFXVolume for the settings sliders and applies pause ducking independently.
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
        private AudioClip _clipAmbient;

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
            _ambientSource.clip = _clipAmbient;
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
            float duck = _isDucked ? 0.5f : 1f;
            if (_ambientSource != null)
                _ambientSource.volume = MusicVolume * 0.22f * duck;
        }

        private void PlaySfx(AudioClip clip, float gain = 1f, float pitchJitter = 0.08f)
        {
            if (clip == null || _sfxSource == null || SFXVolume <= 0.001f)
                return;

            _sfxSource.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, SFXVolume * gain);
        }

        public void PlayScan() => PlaySfx(_clipScan, 0.7f, 0.04f);
        public void PlayCutSnap() => PlaySfx(_clipSnap, 0.9f, 0.08f);
        public void PlaySpoolReel() => PlaySfx(_clipSpool, 0.65f, 0.06f);
        public void PlayCoin() => PlaySfx(_clipCoin, 0.75f, 0.05f);
        public void PlayZap() => PlaySfx(_clipZap, 0.85f, 0.03f);
        public void PlayVictory() => PlaySfx(_clipVictory, 0.85f, 0f);
        public void PlayFail() => PlaySfx(_clipFail, 0.8f, 0f);
        public void PlayUiClick() => PlaySfx(_clipClick, 0.6f, 0.06f);
        public void PlayLadderStep() => PlaySfx(_clipLadderStep, 0.55f, 0.09f);
        public void PlayLadderPlace() => PlaySfx(_clipLadderPlace, 0.75f, 0.04f);

        private void BuildAllClips()
        {
            _clipScan = CreateSweep("ScanSweep", 0.14f, 640f, 1320f, 0.35f, false);
            _clipSnap = CreateSnap("CutSnap", 0.11f);
            _clipSpool = CreateSweep("SpoolReel", 0.24f, 240f, 520f, 0.30f, true);
            _clipCoin = CreateTriad("CoinChime", new[] { 987.77f, 1318.51f }, 0.085f, 0.35f);
            _clipZap = CreateZap("SafeZap", 0.26f);
            _clipVictory = CreateTriad("VictorySting", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.13f, 0.40f);
            _clipFail = CreateTriad("ShiftEndSting", new[] { 392f, 349.23f, 293.66f }, 0.16f, 0.35f);
            _clipClick = CreateClick("UiClick", 0.025f);
            _clipLadderStep = CreateSweep("LadderStep", 0.055f, 380f, 220f, 0.28f, false);
            _clipLadderPlace = CreateSnap("LadderPlace", 0.14f);
            _clipAmbient = CreateAmbientBed("CityBed", 4.0f);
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
                float freq = Mathf.Lerp(520f, 140f, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Exp(-t * 14f);
                float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 28f) * 0.45f;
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

        private static AudioClip CreateAmbientBed(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            var rng = new System.Random(2026);
            float brown = 0f;
            for (int i = 0; i < len; i++)
            {
                float w = (float)rng.NextDouble() * 2f - 1f;
                brown = Mathf.Clamp(brown * 0.985f + w * 0.055f, -0.5f, 0.5f);
                float swell = 0.06f * Mathf.Sin(2f * Mathf.PI * i / len);
                data[i] = brown * 0.5f + swell;
            }
            // Cross-fade loop seam
            int seam = SampleRate / 10;
            for (int i = 0; i < seam; i++)
            {
                float a = (float)i / seam;
                data[i] = Mathf.Lerp(data[len - seam + i], data[i], a);
            }
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
