using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Tactile ASMR &amp; Industrial Synth Audio for Pencil Factory Incremental:
    /// wood sharpening rasp ("rột rột"), tip snap ("tách!"), cedar sawmill ("roẹt"),
    /// lead groove clacks ("cạch-cạch-cạch"), kiln hiss ("phì"), box cash chime, &amp; truck honk.
    /// </summary>
    public class SynthAudio : MonoBehaviour
    {
        public static SynthAudio Instance { get; private set; }

        [Range(0f, 1f)] public float MusicVolume = 0.45f;
        [Range(0f, 1f)] public float SFXVolume = 0.85f;

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private bool _isDucked;
        private float _lastRaspTime;

        private AudioClip _clipRasp;
        private AudioClip _clipTipSnap;
        private AudioClip _clipSawZing;
        private AudioClip _clipLeadClack;
        private AudioClip _clipPressHiss;
        private AudioClip _clipBoxCash;
        private AudioClip _clipTruckHonk;
        private AudioClip _clipUpgrade;
        private AudioClip _clipVictory;
        private AudioClip _clipClick;
        private AudioClip _clipGroove;
        private AudioClip _clipWoodChop;
        private AudioClip _clipTreeFall;
        private AudioClip _clipOreScoop;
        private AudioClip _clipCaveBlast;
        private AudioClip _clipStoryChime;
        private AudioClip _clipPerfectDing;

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
            _ambientSource.clip = _clipGroove;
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
            float duck = _isDucked ? 0.42f : 1f;
            if (_ambientSource != null)
                _ambientSource.volume = MusicVolume * 0.28f * duck;
        }

        private void PlaySfx(AudioClip clip, float gain = 1f, float pitch = 1f, float jitter = 0.04f)
        {
            if (clip == null || _sfxSource == null || SFXVolume <= 0.001f) return;
            _sfxSource.pitch = pitch + Random.Range(-jitter, jitter);
            _sfxSource.PlayOneShot(clip, SFXVolume * gain);
        }

        public void PlaySharpenRasp(bool inSweetSpot)
        {
            if (Time.unscaledTime - _lastRaspTime < 0.085f) return;
            _lastRaspTime = Time.unscaledTime;
            PlaySfx(_clipRasp, inSweetSpot ? 0.80f : 0.58f, inSweetSpot ? 1.12f : 0.94f, 0.05f);
        }

        public void PlayTipSnap() => PlaySfx(_clipTipSnap, 0.95f, 1.0f, 0.03f);
        public void PlaySawmillZing() => PlaySfx(_clipSawZing, 0.80f, 1.0f, 0.05f);
        public void PlayLeadClack() => PlaySfx(_clipLeadClack, 0.78f, 1.0f, 0.04f);
        public void PlayPressHiss() => PlaySfx(_clipPressHiss, 0.72f, 1.0f, 0.03f);
        public void PlayBoxCash() => PlaySfx(_clipBoxCash, 0.82f, 1.0f, 0.02f);
        public void PlayTruckHonk() => PlaySfx(_clipTruckHonk, 0.75f, 1.0f, 0.01f);
        public void PlayUpgradeFanfare() => PlaySfx(_clipUpgrade, 0.85f, 1f, 0f);
        public void PlayVictory() => PlaySfx(_clipVictory, 0.92f, 1f, 0f);
        public void PlayUiClick() => PlaySfx(_clipClick, 0.55f, 1f, 0.05f);
        public void PlayWoodChop() => PlaySfx(_clipWoodChop, 0.90f, 1.0f, 0.07f);
        public void PlayTreeFall() => PlaySfx(_clipTreeFall, 0.95f, 1.0f, 0.03f);
        public void PlayOreScoop() => PlaySfx(_clipOreScoop, 0.85f, 1.0f, 0.06f);
        public void PlayCaveBlast() => PlaySfx(_clipCaveBlast, 0.95f, 1.0f, 0.04f);
        public void PlayStoryChime() => PlaySfx(_clipStoryChime, 0.88f, 1.0f, 0f);
        public void PlayPerfectDing(int streak = 0) => PlaySfx(_clipPerfectDing, 0.90f, 1.0f + Mathf.Min(0.30f, streak * 0.05f), 0.01f);

        private void BuildAllClips()
        {
            _clipRasp = CreateWoodRasp("AsmrWoodRasp", 0.095f);
            _clipTipSnap = CreateTipSnap("PencilTipSnap", 0.11f);
            _clipSawZing = CreateSawZing("SawmillZing", 0.24f);
            _clipLeadClack = CreateClackCascade("LeadClacks", 0.26f);
            _clipPressHiss = CreateHiss("PressHiss", 0.20f);
            _clipBoxCash = CreateTriad("BoxCash", new[] { 659.25f, 987.77f, 1318.51f }, 0.055f, 0.36f);
            _clipTruckHonk = CreateHonk("TruckHonk", 0.26f);
            _clipUpgrade = CreateTriad("UpgradeFanfare", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.075f, 0.40f);
            _clipVictory = CreateTriad("MillionPencils", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.51f }, 0.11f, 0.42f);
            _clipClick = CreateHiss("UiClick", 0.025f);
            _clipGroove = CreateLoFiGroove("WorkshopLoFi", 8.0f);
            _clipWoodChop = CreateWoodChop("WoodChop", 0.14f);
            _clipTreeFall = CreateTreeFall("TreeFall", 0.34f);
            _clipOreScoop = CreateOreScoop("OreScoop", 0.18f);
            _clipCaveBlast = CreateTreeFall("CaveBlast", 0.48f);
            _clipStoryChime = CreateTriad("StoryChime", new[] { 392.00f, 493.88f, 587.33f, 783.99f }, 0.09f, 0.38f);
            _clipPerfectDing = CreateTriad("PerfectDing", new[] { 1046.50f, 1318.51f, 1567.98f }, 0.04f, 0.32f);
        }

        private static void ApplyFade(float[] samples, float fadeSec = 0.003f)
        {
            int n = Mathf.Min(samples.Length / 2, Mathf.RoundToInt(fadeSec * SampleRate));
            for (int i = 0; i < n; i++)
            {
                float w = (float)i / Mathf.Max(1, n);
                samples[i] *= w;
                samples[samples.Length - 1 - i] *= w;
            }
        }

        private static AudioClip CreateWoodRasp(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            var rng = new System.Random(17);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float n = (float)rng.NextDouble() * 2f - 1f;
                float texture = 0.6f + 0.4f * Mathf.Sin(t * 95f);
                float bp = (n - prev * 0.5f) * texture;
                prev = n;
                float env = Mathf.Sin(t * Mathf.PI);
                data[i] = Mathf.Clamp(bp, -1f, 1f) * 0.48f * env;
            }
            ApplyFade(data);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTipSnap(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            var rng = new System.Random(31);
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                phase += 2f * Mathf.PI * Mathf.Lerp(1400f, 340f, t) / SampleRate;
                float n = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 28f);
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.6f + n * 0.7f) * Mathf.Exp(-t * 16f), -1f, 1f) * 0.8f;
            }
            ApplyFade(data, 0.001f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSawZing(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            float phase = 0f;
            var rng = new System.Random(42);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(420f, 680f, Mathf.Sin(t * Mathf.PI));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float saw = (phase % (2f * Mathf.PI)) / Mathf.PI - 1f;
                float dust = ((float)rng.NextDouble() * 2f - 1f) * 0.28f;
                data[i] = (saw * 0.25f + dust) * Mathf.Sin(t * Mathf.PI) * 0.65f;
            }
            ApplyFade(data);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateClackCascade(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            float[] hits = { 0.02f, 0.09f, 0.16f, 0.22f };
            for (int i = 0; i < len; i++)
            {
                float sec = (float)i / SampleRate;
                float val = 0f;
                for (int h = 0; h < hits.Length; h++)
                {
                    float dt = sec - hits[h];
                    if (dt >= 0f && dt < 0.04f)
                    {
                        float f = 780f + h * 110f;
                        val += Mathf.Sin(2f * Mathf.PI * f * dt) * Mathf.Exp(-dt * 90f) * 0.5f;
                    }
                }
                data[i] = Mathf.Clamp(val, -0.95f, 0.95f);
            }
            ApplyFade(data, 0.002f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateHiss(string name, float dur)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            var rng = new System.Random(63);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float w = (float)rng.NextDouble() * 2f - 1f;
                float hp = w - prev * 0.6f;
                prev = w;
                data[i] = Mathf.Clamp(hp, -1f, 1f) * 0.35f * (1f - t);
            }
            ApplyFade(data, 0.002f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateHonk(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Sin(t * Mathf.PI);
                float s = Mathf.Sin(2f * Mathf.PI * 220f * i / SampleRate) * 0.55f
                        + Mathf.Sin(2f * Mathf.PI * 277.18f * i / SampleRate) * 0.45f;
                data[i] = s * 0.42f * env;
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

        private static AudioClip CreateLoFiGroove(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            // Warm Fmaj7 - Em7 - Dm7 - Cmaj7 cozy workshop chords
            float[] roots = { 174.61f, 164.81f, 146.83f, 130.81f };
            float[][] mels =
            {
                new[] { 349.23f, 440.00f, 523.25f, 659.25f },
                new[] { 329.63f, 392.00f, 493.88f, 587.33f },
                new[] { 293.66f, 349.23f, 440.00f, 523.25f },
                new[] { 261.63f, 329.63f, 392.00f, 493.88f },
            };

            int steps = 32;
            int stepLen = len / steps;
            for (int s = 0; s < steps; s++)
            {
                int chord = s / 8;
                int sub = s % 8;
                float bassF = roots[chord] * 0.5f;
                float melF = mels[chord][sub % 4];
                bool bassHit = (sub == 0 || sub == 4);
                bool melHit = (sub % 2 == 0 || sub == 3);

                for (int i = 0; i < stepLen; i++)
                {
                    int idx = s * stepLen + i;
                    if (idx >= len) break;
                    float lt = (float)i / stepLen;
                    float env = Mathf.Sin(Mathf.Min(1f, lt * 10f) * Mathf.PI * 0.5f) * Mathf.Exp(-lt * 3.8f);
                    float sample = 0f;
                    if (bassHit)
                        sample += Mathf.Sin(2f * Mathf.PI * bassF * idx / SampleRate) * 0.25f * Mathf.Exp(-lt * 2.5f);
                    if (melHit)
                        sample += Mathf.Sin(2f * Mathf.PI * melF * idx / SampleRate) * 0.16f * env;
                    data[idx] = sample;
                }
            }

            ApplyFade(data, 0.01f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateWoodChop(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            var rng = new System.Random(91);
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(260f, 85f, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float thud = Mathf.Sin(phase) * Mathf.Exp(-t * 18f);
                float crack = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 32f) * 0.55f;
                data[i] = Mathf.Clamp((thud * 0.75f + crack) * 0.85f, -1f, 1f);
            }
            ApplyFade(data, 0.002f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateTreeFall(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            var rng = new System.Random(103);
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 48f, t) * i / SampleRate) * Mathf.Exp(-t * 8f);
                float rustle = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Sin(t * Mathf.PI) * 0.35f;
                data[i] = Mathf.Clamp((thump * 0.7f + rustle) * 0.85f, -1f, 1f);
            }
            ApplyFade(data, 0.004f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateOreScoop(string name, float dur)
        {
            int len = Mathf.RoundToInt(dur * SampleRate);
            float[] data = new float[len];
            var rng = new System.Random(117);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float n = (float)rng.NextDouble() * 2f - 1f;
                float grit = (n - prev * 0.45f) * (0.7f + 0.3f * Mathf.Sin(t * 70f));
                prev = n;
                float clang = Mathf.Sin(2f * Mathf.PI * 520f * i / SampleRate) * Mathf.Exp(-t * 24f) * 0.28f;
                data[i] = Mathf.Clamp((grit * Mathf.Sin(t * Mathf.PI) * 0.55f + clang), -1f, 1f);
            }
            ApplyFade(data, 0.002f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
