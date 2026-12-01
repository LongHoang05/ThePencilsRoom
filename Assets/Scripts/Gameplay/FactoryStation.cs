using UnityEngine;

namespace TangleUntangler
{
    public enum StationType
    {
        RawImportCrate,      // Phase 1: Order / Grab 12 raw pencils
        SharpeningBench,     // Phase 1: Hold LMB to sharpen + ASMR shavings + sweet-spot gauge
        PackingTruckBay,     // Phase 1: Pack boxes (12/box) & Dispatch Truck for Cash
        SawmillStation,      // Phase 2: Saw cedar logs & mill 8/16/32 grooved slats ("roet roet")
        SandwichPressStation,// Phase 2: Spread glue, clack leads ("cach-cach-cach"), press & slice
        LeadKilnStation      // Phase 3: Mix Graphite/Clay formula (HB/6B/2H/Color/Diamond) & bake cores
    }

    /// <summary>
    /// Interactive 3D Factory Station in the Pencil Workshop.
    /// Animates spinning saws, hydraulic presses, glowing kiln doors, and status beacons.
    /// </summary>
    public class FactoryStation : MonoBehaviour
    {
        public StationType Type;
        public Transform AnimatedPart;
        public Renderer StatusBeaconRenderer;
        public Light AccentLight;
        public ParticleSystem BurstParticles;

        private float _animPulse;
        private Vector3 _partBaseLocalPos;
        private Material _beaconMat;
        private bool _hasBasePos;

        private void Awake()
        {
            if (AnimatedPart != null)
            {
                _partBaseLocalPos = AnimatedPart.localPosition;
                _hasBasePos = true;
            }
            if (StatusBeaconRenderer != null)
                _beaconMat = StatusBeaconRenderer.sharedMaterial;
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            bool unlocked = IsUnlocked(g);
            UpdateBeacon(unlocked);

            if (AnimatedPart == null) return;
            if (!_hasBasePos)
            {
                _partBaseLocalPos = AnimatedPart.localPosition;
                _hasBasePos = true;
            }

            if (_animPulse > 0f)
                _animPulse = Mathf.MoveTowards(_animPulse, 0f, Time.deltaTime * 2.4f);

            switch (Type)
            {
                case StationType.SawmillStation:
                    // Circular saw spins constantly when unlocked, faster on pulse
                    if (unlocked)
                        AnimatedPart.Rotate(0f, 0f, (280f + _animPulse * 720f) * Time.deltaTime, Space.Self);
                    break;
                case StationType.SandwichPressStation:
                    // Hydraulic press stamps down cleanly on pulse
                    float pressY = -Mathf.Sin(_animPulse * Mathf.PI) * 0.28f;
                    AnimatedPart.localPosition = _partBaseLocalPos + Vector3.up * pressY;
                    break;
                case StationType.LeadKilnStation:
                    if (AccentLight != null)
                        AccentLight.intensity = unlocked ? (2.2f + Mathf.Sin(Time.time * 4f) * 0.4f + _animPulse * 2f) : 0f;
                    break;
                case StationType.SharpeningBench:
                    if (_animPulse > 0.01f)
                        AnimatedPart.Rotate(0f, 540f * Time.deltaTime, 0f, Space.Self);
                    break;
                case StationType.PackingTruckBay:
                    float scale = 1f + Mathf.Sin(_animPulse * Mathf.PI) * 0.12f;
                    AnimatedPart.localScale = Vector3.one * scale;
                    break;
            }
        }

        public bool IsUnlocked(GameLoop g)
        {
            var p = g.Profile;
            return Type switch
            {
                StationType.SawmillStation => p.SawmillUnlocked,
                StationType.SandwichPressStation => p.SawmillUnlocked,
                StationType.LeadKilnStation => p.KilnUnlocked,
                _ => true
            };
        }

        public void TriggerActionPulse(Color? particleTint = null)
        {
            _animPulse = 1f;
            if (BurstParticles != null)
            {
                if (particleTint.HasValue)
                {
                    var main = BurstParticles.main;
                    main.startColor = particleTint.Value;
                }
                BurstParticles.Play();
            }
        }

        private void UpdateBeacon(bool unlocked)
        {
            if (_beaconMat == null) return;
            Color col = unlocked ? Palette.AccentGreen : Palette.AccentRed;
            if (_beaconMat.HasProperty("_BaseColor")) _beaconMat.SetColor("_BaseColor", col);
            if (_beaconMat.HasProperty("_EmissionColor")) _beaconMat.SetColor("_EmissionColor", col * (unlocked ? 1.2f : 0.4f));
        }
    }
}
