using UnityEngine;

namespace TangleUntangler
{
    /// <summary>
    /// Procedural PCM ASMR &amp; incremental audio synthesizer:
    /// pentatonic bubble-pop cascades for wire ripping, crisp magnetic pickup chimes,
    /// upgrade fanfares, and upbeat Wiretown synth groove.
    /// </summary>
    public class SynthAudio : MonoBehaviour
    {
        public static SynthAudio Instance { get; private set; }

        [Range(0f, 1f)] public float MusicVolume = 0.50f;
        [Range(0f, 1f)] public float SFXVolume = 0.80f;

        private AudioSource _sfxSource;
        private AudioSource _ambientSource;
        private bool _isDucked;
        private float _lastPopTime;
        private float _lastTingTime;
        private int _popNoteIndex;

        private AudioClip _clipPop;
        private AudioClip _clipSnap;
        private AudioClip _clipTing;
        private AudioClip _clipUpgrade;
        private AudioClip _clipVictory;
        private AudioClip _clipClick;
        private AudioClip _clipLadderStep;
        private AudioClip _clipLadderPlace;
        private AudioClip _clipMusicGroove;
        private AudioClip _clipSnowScoop;
        private AudioClip _clipDrillHit;
        private AudioClip _clipTntBoom;
        private AudioClip _clipDozerRumble;
        private AudioClip _clipOrbitalBeam;

        private const int SampleRate = 22050;
        // C major pentatonic ratios from C5 -> E6 for satisfying ASMR pop cascades
        private static readonly float[] PentatonicPitch = { 1.00f, 1.122f, 1.260f, 1.498f, 1.682f, 2.00f, 2.245f, 2.520f };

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
                _ambientSource.volume = MusicVolume * 0.30f * duck;
        }

        private void PlaySfx(AudioClip clip, float gain = 1f, float pitch = 1f, float pitchJitter = 0.04f)
        {
            if (clip == null || _sfxSource == null || SFXVolume <= 0.001f)
                return;

            _sfxSource.pitch = pitch + Random.Range(-pitchJitter, pitchJitter);
            _sfxSource.PlayOneShot(clip, SFXVolume * gain);
        }

        /// <summary>
        /// Plays a silky ASMR pentatonic pop/snap throttled so rapid multi-cuts sound melodic rather than noisy.
        /// </summary>
        public void PlayAsmrPop(int tier = 1)
        {
            if (Time.unscaledTime - _lastPopTime < 0.045f) return;
            if (Time.unscaledTime - _lastPopTime > 0.65f) _popNoteIndex = 0;
            _lastPopTime = Time.unscaledTime;

            float pitch = PentatonicPitch[_popNoteIndex % PentatonicPitch.Length];
            _popNoteIndex = (_popNoteIndex + 1) % PentatonicPitch.Length;

            PlaySfx(_clipPop, 0.72f, pitch, 0.015f);
            if (tier >= 2)
                PlaySfx(_clipSnap, 0.38f, Mathf.Lerp(0.95f, 1.35f, (tier - 1) / 4f), 0.05f);
        }

        public void PlayMagnetTing(int streak = 1)
        {
            if (Time.unscaledTime - _lastTingTime < 0.04f) return;
            _lastTingTime = Time.unscaledTime;
            float p = Mathf.Min(1.85f, 0.95f + (streak % 8) * 0.09f);
            PlaySfx(_clipTing, 0.55f, p, 0.01f);
        }

        public void PlayUpgradeFanfare() => PlaySfx(_clipUpgrade, 0.85f, 1f, 0f);
        public void PlayVictory() => PlaySfx(_clipVictory, 0.90f, 1f, 0f);
        public void PlayUiClick() => PlaySfx(_clipClick, 0.55f, 1f, 0.05f);
        public void PlayLadderStep() => PlaySfx(_clipLadderStep, 0.50f, 1f, 0.08f);
        public void PlayLadderPlace() => PlaySfx(_clipLadderPlace, 0.72f, 1f, 0.04f);

        /// <summary>
        /// Distinct tactile ASMR / destruction sound per Everest tool tier (1=Spoon .. 6=Orbital Laser).
        /// </summary>
        public void PlayDigSound(int toolTier)
        {
            if (Time.unscaledTime - _lastPopTime < 0.045f) return;
            if (Time.unscaledTime - _lastPopTime > 0.65f) _popNoteIndex = 0;
            _lastPopTime = Time.unscaledTime;

            float pentPitch = PentatonicPitch[_popNoteIndex % PentatonicPitch.Length];
            _popNoteIndex = (_popNoteIndex + 1) % PentatonicPitch.Length;

            switch (toolTier)
            {
                case 1: // Plastic Spoon: light snowy scoop + cute pop
                    PlaySfx(_clipSnowScoop, 0.62f, 1.15f * pentPitch * 0.7f, 0.06f);
                    PlaySfx(_clipPop, 0.35f, pentPitch, 0.02f);
                    break;
                case 2: // Steel Shovel: chunkier snow scrape
                    PlaySfx(_clipSnowScoop, 0.82f, 0.88f, 0.08f);
                    PlaySfx(_clipPop, 0.48f, pentPitch * 0.92f, 0.02f);
                    break;
                case 3: // Jackhammer: punchy mechanical thud
                    PlaySfx(_clipDrillHit, 0.75f, 1.0f, 0.09f);
                    break;
                case 4: // TNT: booming blast + crumble
                    PlaySfx(_clipTntBoom, 0.95f, 1.0f, 0.06f);
                    break;
                case 5: // Mega Bulldozer: heavy earth-moving rumble
                    PlaySfx(_clipDozerRumble, 0.85f, 1.0f, 0.05f);
                    break;
                default: // Tier 6 Orbital Satellite Laser: sci-fi beam surge + crystal pop
                    PlaySfx(_clipOrbitalBeam, 0.88f, 1.0f, 0.04f);
                    PlaySfx(_clipPop, 0.50f, pentPitch, 0.02f);
                    break;
            }
        }

        private void BuildAllClips()
        {
            _clipPop = CreateBubblePop("AsmrPop", 0.095f);
            _clipSnap = CreateSnap("CutSnap", 0.085f);
            _clipTing = CreateBell("MagnetTing", 0.14f, 1046.5f);
            _clipUpgrade = CreateTriad("UpgradeFanfare", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.075f, 0.40f);
            _clipVictory = CreateTriad("TowerClear", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.51f }, 0.11f, 0.42f);
            _clipClick = CreateClick("UiClick", 0.025f);
            _clipLadderStep = CreateSweep("LadderStep", 0.055f, 380f, 220f, 0.28f);
            _clipLadderPlace = CreateSnap("LadderPlace", 0.13f);
            _clipMusicGroove = CreateUpbeatGroove("HimalayaGroove", 8.0f);
            _clipSnowScoop = CreateNoiseCrunch("SnowScoop", 0.10f, 0.42f);
            _clipDrillHit = CreateSweep("DrillHit", 0.075f, 240f, 85f, 0.48f);
            _clipTntBoom = CreateExplosion("TntBoom", 0.42f);
            _clipDozerRumble = CreateExplosion("DozerRumble", 0.22f);
            _clipOrbitalBeam = CreateSweep("OrbitalBeam", 0.24f, 920f, 320f, 0.44f);
        }

        private static AudioClip CreateNoiseCrunch(string name, float dur, float amp)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            var rng = new System.Random(55);
            float prev = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float n = (float)rng.NextDouble() * 2f - 1f;
                float hp = n - prev * 0.55f;
                prev = n;
                float env = Mathf.Sin(Mathf.Min(1f, t * 5f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 5.2f);
                data[i] = Mathf.Clamp(hp, -1f, 1f) * amp * env;
            }
            ApplyFade(data, 0.002f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateExplosion(string name, float dur)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            var rng = new System.Random(99);
            float phase = 0f;
            float lp = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(115f, 36f, Mathf.Sqrt(t));
                phase += 2f * Mathf.PI * freq / SampleRate;
                float n = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.80f + n * 0.20f;
                float env = Mathf.Exp(-t * 4.2f);
                data[i] = Mathf.Clamp((Mathf.Sin(phase) * 0.65f + lp * 0.75f) * env, -0.95f, 0.95f);
            }
            ApplyFade(data, 0.003f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static void ApplyFade(float[] samples, float fadeSeconds = 0.004f)
        {
            int fadeCount = Mathf.Min(samples.Length / 2, Mathf.RoundToInt(fadeSeconds * SampleRate));
            for (int i = 0; i < fadeCount; i++)
            {
                float w = (float)i / Mathf.Max(1, fadeCount);
                samples[i] *= w;
                samples[samples.Length - 1 - i] *= w;
            }
        }

        private static AudioClip CreateBubblePop(string name, float dur)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                // Crisp upward bubble-pop pitch bend
                float freq = Mathf.Lerp(260f, 680f, t * t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                float env = Mathf.Sin(Mathf.Min(1f, t * 6f) * Mathf.PI * 0.5f) * Mathf.Exp(-t * 6.5f);
                data[i] = Mathf.Sin(phase) * 0.55f * env;
            }
            ApplyFade(data, 0.002f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateBell(string name, float dur, float freq)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float env = Mathf.Exp(-t * 8.5f);
                float s = Mathf.Sin(2f * Mathf.PI * freq * i / SampleRate) * 0.65f
                        + Mathf.Sin(4f * Mathf.PI * freq * i / SampleRate) * 0.25f;
                data[i] = s * 0.45f * env;
            }
            ApplyFade(data, 0.002f);
            var clip = AudioClip.Create(name, len, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSweep(string name, float dur, float f0, float f1, float amp)
        {
            int len = Mathf.Max(64, Mathf.RoundToInt(dur * SampleRate));
            float[] data = new float[len];
            float phase = 0f;
            for (int i = 0; i < len; i++)
            {
                float t = (float)i / len;
                float freq = Mathf.Lerp(f0, f1, t);
                phase += 2f * Mathf.PI * freq / SampleRate;
                data[i] = Mathf.Sin(phase) * amp * (1f - t * 0.7f);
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
                float env = Mathf.Exp(-t * 14f);
                float noise = ((float)rng.NextDouble() * 2f - 1f) * Mathf.Exp(-t * 25f) * 0.45f;
                data[i] = (Mathf.Sin(phase) * 0.55f + noise) * env;
            }
            ApplyFade(data, 0.002f);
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
            float[] bassRoots = { 130.81f, 98.00f, 110.00f, 87.31f };
            float[][] arpNotes =
            {
                new[] { 261.63f, 329.63f, 392.00f, 523.25f },
                new[] { 196.00f, 246.94f, 293.66f, 392.00f },
                new[] { 220.00f, 261.63f, 329.63f, 440.00f },
                new[] { 174.61f, 220.00f, 261.63f, 349.23f },
            };

            int steps = 32;
            int stepLen = len / steps;
            for (int s = 0; s < steps; s++)
            {
                int chord = s / 8;
                int sub = s % 8;
                float bassF = bassRoots[chord];
                float arpF = arpNotes[chord][sub % 4];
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
