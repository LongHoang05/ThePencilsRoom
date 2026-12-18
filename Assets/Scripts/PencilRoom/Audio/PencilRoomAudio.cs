using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Procedural underground industrial audio &amp; atmospheric horror soundscape for The Pencil Room:
    /// - Old exhaust fan &amp; fluorescent hum
    /// - Tactile wood bumps, knife groove rasping, graphite snap, press clank, sanding rasp, paint roll
    /// - Intercom speaker chime/static, mysterious wall knocks, and machine jam buzzers
    /// </summary>
    public class PencilRoomAudio : MonoBehaviour
    {
        public static PencilRoomAudio Instance { get; private set; }

        [Range(0f, 1f)] public float AmbientVolume = 0.45f;
        [Range(0f, 1f)] public float SfxVolume = 0.85f;

        private AudioSource _sfx;
        private AudioSource _ambient;
        private AudioClip _clipAmbient;
        private AudioClip _clipBump;
        private AudioClip _clipKnife;
        private AudioClip _clipSnap;
        private AudioClip _clipClank;
        private AudioClip _clipSand;
        private AudioClip _clipBell;
        private AudioClip _clipChute;
        private AudioClip _clipIntercom;
        private AudioClip _clipWallKnock;
        private AudioClip _clipJamBuzz;
        private AudioClip _clipEchoFear;
        private AudioClip _clipEchoNostalgia;
        private AudioClip _clipEchoSilence;
        private AudioClip _clipEchoCrack;
        private AudioClip _clipReturnChute;
        private AudioClip _clipTick;
        private AudioClip _clipGlue;
        private AudioClip _clipDrip;

        private float _lastRasp;
        private const int SR = 22050;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            _sfx = gameObject.AddComponent<AudioSource>();
            _sfx.playOnAwake = false;
            _ambient = gameObject.AddComponent<AudioSource>();
            _ambient.loop = true;

            BuildClips();
            _ambient.clip = _clipAmbient;
            _ambient.volume = AmbientVolume * 0.25f;
            _ambient.Play();
        }

        private void Play(AudioClip clip, float gain = 0.8f, float pitch = 1f, float jitter = 0.05f)
        {
            if (clip == null || _sfx == null || SfxVolume <= 0.01f) return;
            _sfx.pitch = pitch + Random.Range(-jitter, jitter);
            _sfx.PlayOneShot(clip, gain * SfxVolume);
        }

        public void PlayWoodBump(float power) => Play(_clipBump, 0.3f + power * 0.55f, 0.9f + power * 0.2f);
        public void PlayKnifeCarve(float pressure = 0.55f, float moisture = 0.4f, float crossGrain01 = 0f)
        {
            if (Time.unscaledTime - _lastRasp < 0.08f) return;
            _lastRasp = Time.unscaledTime;
            float pitch = Mathf.Lerp(0.86f, 1.24f, pressure) * Mathf.Lerp(1.08f, 0.80f, moisture) * (1f + crossGrain01 * 0.16f);
            Play(_clipKnife, Mathf.Lerp(0.42f, 0.92f, pressure), pitch, 0.06f);
        }
        public void PlayKnotTick() => Play(_clipTick, 0.55f, 1.48f, 0.03f);
        public void PlayKnotPop() => Play(_clipBell, 0.55f, 1.42f, 0.02f);
        public void PlayBladeWithdraw() => Play(_clipSand, 0.62f, 1.38f, 0.03f);
        public void PlaySandRasp(float pressure = 0.55f)
        {
            if (Time.unscaledTime - _lastRasp < 0.09f) return;
            _lastRasp = Time.unscaledTime;
            Play(_clipSand, Mathf.Lerp(0.38f, 0.88f, pressure), Mathf.Lerp(0.88f, 1.22f, pressure), 0.05f);
        }
        public void PlayScrollTick(float pitch = 1f) => Play(_clipTick, 0.38f, Mathf.Clamp(pitch, 0.7f, 1.5f), 0.01f);
        public void PlayGlueSquirt(float fill = 0.5f)
        {
            if (Time.unscaledTime - _lastRasp < 0.14f) return;
            _lastRasp = Time.unscaledTime;
            Play(_clipGlue, 0.52f, Mathf.Lerp(0.82f, 1.28f, fill), 0.04f);
        }
        public void PlayPaintDip() => Play(_clipGlue, 0.55f, 0.95f, 0.03f);
        public void PlayPaintShine() => Play(_clipBell, 0.72f, 1.28f, 0.02f);
        public void PlayPaintDrip() => Play(_clipDrip, 0.78f, 0.92f, 0.04f);
        public void PlayCrackError() => Play(_clipEchoCrack, 0.92f, 0.85f, 0.04f);
        public void PlayMixSquish(float moisture = 0.55f)
        {
            if (Time.unscaledTime - _lastRasp < 0.11f) return;
            _lastRasp = Time.unscaledTime;
            Play(_clipGlue, Mathf.Lerp(0.38f, 0.72f, moisture), Mathf.Lerp(0.75f, 1.15f, moisture), 0.06f);
        }
        public void PlayKilnCrackle(float heat01 = 0.5f)
        {
            if (Time.unscaledTime - _lastRasp < 0.22f) return;
            _lastRasp = Time.unscaledTime;
            Play(_clipSand, Mathf.Lerp(0.22f, 0.55f, heat01), Mathf.Lerp(0.65f, 1.05f, heat01), 0.08f);
        }
        public void PlayConfirmSpace() => Play(_clipClank, 0.75f, 1.18f, 0.02f);
        public void PlayGraphiteSnap() => Play(_clipSnap, 0.90f, 1.0f, 0.05f);
        public void PlayPressClank() => Play(_clipClank, 0.85f, 0.95f, 0.03f);
        public void PlayInspectBell(bool passed) => Play(_clipBell, 0.85f, passed ? 1.15f : 0.72f, 0f);
        public void PlayDeliveryChute() => Play(_clipChute, 0.90f, 1f, 0.02f);
        public void PlayIntercomStatic() => Play(_clipIntercom, 0.78f, 1f, 0.02f);
        public void PlayCreepyKnock() => Play(_clipWallKnock, 0.95f, 0.88f, 0.03f);
        public void PlayJamBuzzer() => Play(_clipJamBuzz, 0.75f, 1f, 0f);
        public void PlayReturnDropChute() => Play(_clipReturnChute, 0.95f, 1f, 0.02f);

        public void PlayMemoryEcho(PencilColor color, bool cracked)
        {
            if (cracked)
            {
                Play(_clipEchoCrack, 0.85f, 1f, 0.04f);
                return;
            }
            switch (color)
            {
                case PencilColor.Red: Play(_clipEchoFear, 0.85f, 1f, 0.02f); break;
                case PencilColor.Teal: Play(_clipEchoNostalgia, 0.78f, 1f, 0.01f); break;
                case PencilColor.Black: Play(_clipEchoSilence, 0.85f, 1f, 0.01f); break;
                default: Play(_clipEchoNostalgia, 0.55f, 0.92f, 0.02f); break;
            }
        }

        private void BuildClips()
        {
            _clipAmbient = MakeRoomHum(6.0f);
            _clipBump = MakePulseNoise("Bump", 0.08f, 160f, 0.9f);
            _clipKnife = MakeRasp("Knife", 0.09f, 950f);
            _clipSand = MakeRasp("Sand", 0.11f, 1400f);
            _clipSnap = MakePulseNoise("Snap", 0.07f, 680f, 1.0f);
            _clipClank = MakePulseNoise("Clank", 0.18f, 220f, 0.7f);
            _clipBell = MakeChime("Bell", new[] { 784f, 1174.66f }, 0.25f);
            _clipChute = MakeSlide("Chute", 0.42f);
            _clipIntercom = MakeChime("Intercom", new[] { 440f, 554.37f }, 0.18f);
            _clipWallKnock = MakeKnocks();
            _clipJamBuzz = MakeBuzz(0.32f);
            _clipEchoFear = MakePulseNoise("EchoFear", 0.38f, 75f, 0.5f);
            _clipEchoNostalgia = MakeChime("EchoNostalgia", new[] { 523.25f, 659.25f, 587.33f }, 0.34f);
            _clipEchoSilence = MakeSlide("EchoSilence", 0.65f);
            _clipEchoCrack = MakeRasp("EchoCrack", 0.24f, 2400f);
            _clipReturnChute = MakeKnocks();
            _clipTick = MakePulseNoise("ScrollTick", 0.025f, 1180f, 1.8f);
            _clipGlue = MakePulseNoise("GlueSquirt", 0.09f, 340f, 1.1f);
            _clipDrip = MakeSlide("PaintDrip", 0.22f);
        }

        private static AudioClip MakeRoomHum(float dur)
        {
            int n = Mathf.RoundToInt(dur * SR);
            var d = new float[n];
            var rng = new System.Random(11);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                float white = (float)rng.NextDouble() * 2f - 1f;
                lp = lp * 0.92f + white * 0.08f;
                float hum = Mathf.Sin(t * Mathf.PI * 2f * 60f) * 0.18f + Mathf.Sin(t * Mathf.PI * 2f * 120f) * 0.08f;
                d[i] = (lp * 0.55f + hum) * 0.6f;
            }
            var c = AudioClip.Create("RoomHum", n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        private static AudioClip MakePulseNoise(string name, float dur, float freq, float decay)
        {
            int n = Mathf.RoundToInt(dur * SR);
            var d = new float[n];
            var rng = new System.Random(name.Length * 31);
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float env = Mathf.Exp(-p * 6f * decay);
                float noise = ((float)rng.NextDouble() * 2f - 1f) * 0.45f;
                float tone = Mathf.Sin((float)i / SR * Mathf.PI * 2f * freq * (1f - p * 0.3f)) * 0.55f;
                d[i] = (noise + tone) * env * 0.8f;
            }
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        private static AudioClip MakeRasp(string name, float dur, float centerHz)
        {
            int n = Mathf.RoundToInt(dur * SR);
            var d = new float[n];
            var rng = new System.Random(name.Length * 17);
            float prev = 0f;
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float x = (float)rng.NextDouble() * 2f - 1f;
                float hp = x - prev * 0.7f;
                prev = x;
                float mod = Mathf.Sin((float)i / SR * Mathf.PI * 2f * centerHz) * 0.35f + 0.65f;
                d[i] = Mathf.Clamp(hp * mod * Mathf.Sin(p * Mathf.PI) * 0.65f, -0.8f, 0.8f);
            }
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        private static AudioClip MakeChime(string name, float[] freqs, float dur)
        {
            int total = Mathf.RoundToInt(dur * freqs.Length * SR);
            var d = new float[total];
            int step = Mathf.RoundToInt(dur * SR);
            for (int k = 0; k < freqs.Length; k++)
            {
                int off = k * step;
                for (int i = 0; i < step && off + i < total; i++)
                {
                    float p = (float)i / step;
                    d[off + i] = Mathf.Sin((float)i / SR * Mathf.PI * 2f * freqs[k]) * Mathf.Exp(-p * 4.5f) * 0.45f;
                }
            }
            var c = AudioClip.Create(name, total, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        private static AudioClip MakeSlide(string name, float dur)
        {
            int n = Mathf.RoundToInt(dur * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float p = (float)i / n;
                float f = Mathf.Lerp(260f, 80f, p);
                d[i] = Mathf.Sin((float)i / SR * Mathf.PI * 2f * f) * (1f - p) * 0.6f;
            }
            var c = AudioClip.Create(name, n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        private static AudioClip MakeKnocks()
        {
            int n = Mathf.RoundToInt(0.95f * SR);
            var d = new float[n];
            float[] times = { 0.05f, 0.28f, 0.56f };
            foreach (float kt in times)
            {
                int start = Mathf.RoundToInt(kt * SR);
                for (int i = 0; i < Mathf.RoundToInt(0.11f * SR) && start + i < n; i++)
                {
                    float p = (float)i / (0.11f * SR);
                    d[start + i] += Mathf.Sin((float)i / SR * Mathf.PI * 2f * 95f * (1f - p * 0.4f)) * Mathf.Exp(-p * 8f) * 0.85f;
                }
            }
            var c = AudioClip.Create("WallKnock", n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }

        private static AudioClip MakeBuzz(float dur)
        {
            int n = Mathf.RoundToInt(dur * SR);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / SR;
                d[i] = (Mathf.Sign(Mathf.Sin(t * Mathf.PI * 2f * 135f)) * 0.35f) * Mathf.Sin((float)i / n * Mathf.PI);
            }
            var c = AudioClip.Create("JamBuzz", n, 1, SR, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
