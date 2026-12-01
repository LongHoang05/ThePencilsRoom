using UnityEngine;

namespace TangleUntangler
{
    public enum StationType
    {
        CedarTree,           // In Back Forest: Chop -> physically drops 3D DroppedWoodLogs onto grass!
        LeadOrePile,         // Inside Graphite Cave: Scoop with Shovel -> fills CarriedOre + knocks loose DroppedOre chunks!
        ManualCraftBench,    // Starter rustic bench inside empty warehouse: drop carried resources & hand-craft!
        SawmillStation,      // Bought in Shop ($35): appears in warehouse & auto-mills WoodLogs -> WoodSlats!
        LeadKilnStation,     // Bought in Shop ($75): appears in warehouse & auto-smelts LeadOre -> LeadSticks!
        SandwichPressStation,// Bought in Shop ($140): appears in warehouse & auto-presses WoodSlats + LeadSticks -> RawPencils!
        SharpeningBench,     // Starter bench / sharpening station
        PackingTruckBay      // Starter pallet / Sell counter -> upgrades visually as automation grows
    }

    /// <summary>
    /// Interactive 3D Factory &amp; Resource Station in the Pencil Workshop.
    /// Shows empty floor pads until purchased, then activates 3D machinery, spinning saws, hydraulic presses, and glowing kilns.
    /// </summary>
    public class FactoryStation : MonoBehaviour
    {
        public StationType Type;
        public Transform AnimatedPart;
        public GameObject PurchasedVisualRoot;
        public GameObject UnpurchasedPadRoot;
        public GameObject TreeStandingVisual;
        public GameObject TreeStumpVisual;
        public Renderer StatusBeaconRenderer;
        public Light AccentLight;
        public ParticleSystem BurstParticles;

        public bool IsTreeFelled { get; private set; }
        public int TreeHitsRemaining { get; private set; } = 3;

        private float _animPulse;
        private float _respawnTimer;
        private Vector3 _partBaseLocalPos;
        private Quaternion _partBaseLocalRot;
        private Vector3 _partBaseLocalScale = Vector3.one;
        private Material _beaconMat;
        private bool _hasBaseXform;

        private void Awake()
        {
            RecordBaseXform();
            if (StatusBeaconRenderer != null)
                _beaconMat = StatusBeaconRenderer.sharedMaterial;
        }

        private void RecordBaseXform()
        {
            if (_hasBaseXform || AnimatedPart == null) return;
            _partBaseLocalPos = AnimatedPart.localPosition;
            _partBaseLocalRot = AnimatedPart.localRotation;
            _partBaseLocalScale = AnimatedPart.localScale;
            _hasBaseXform = true;
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            bool unlocked = IsUnlocked(g);
            UpdateBeacon(unlocked);

            if (PurchasedVisualRoot != null && PurchasedVisualRoot.activeSelf != unlocked)
                PurchasedVisualRoot.SetActive(unlocked);
            if (UnpurchasedPadRoot != null && UnpurchasedPadRoot.activeSelf == unlocked)
                UnpurchasedPadRoot.SetActive(!unlocked);

            if (Type == StationType.CedarTree && IsTreeFelled)
            {
                _respawnTimer -= Time.deltaTime;
                if (_respawnTimer <= 0f)
                {
                    IsTreeFelled = false;
                    TreeHitsRemaining = 3;
                    if (TreeStandingVisual != null) TreeStandingVisual.SetActive(true);
                    if (TreeStumpVisual != null) TreeStumpVisual.SetActive(false);
                    _animPulse = 0.8f;
                }
            }

            if (AnimatedPart == null) return;
            RecordBaseXform();

            if (_animPulse > 0f)
                _animPulse = Mathf.MoveTowards(_animPulse, 0f, Time.deltaTime * 2.4f);

            switch (Type)
            {
                case StationType.CedarTree:
                    if (!IsTreeFelled)
                    {
                        float sway = Mathf.Sin(_animPulse * Mathf.PI * 3f) * _animPulse * 9f;
                        AnimatedPart.localRotation = _partBaseLocalRot * Quaternion.Euler(sway, 0f, -sway * 0.6f);
                        float pop = 1f + Mathf.Sin(_animPulse * Mathf.PI) * 0.08f;
                        AnimatedPart.localScale = _partBaseLocalScale * pop;
                    }
                    break;
                case StationType.LeadOrePile:
                    float squish = Mathf.Sin(_animPulse * Mathf.PI) * 0.14f;
                    AnimatedPart.localScale = new Vector3(_partBaseLocalScale.x * (1f + squish * 0.4f),
                        _partBaseLocalScale.y * (1f - squish),
                        _partBaseLocalScale.z * (1f + squish * 0.4f));
                    break;
                case StationType.SawmillStation:
                    if (unlocked)
                        AnimatedPart.Rotate(0f, 0f, (280f + _animPulse * 720f) * Time.deltaTime, Space.Self);
                    break;
                case StationType.SandwichPressStation:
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
                    AnimatedPart.localScale = _partBaseLocalScale * scale;
                    break;
            }
        }

        public bool RegisterTreeChopHit()
        {
            if (Type != StationType.CedarTree || IsTreeFelled) return false;
            TreeHitsRemaining--;
            TriggerActionPulse(Palette.CedarShaving);
            if (TreeHitsRemaining <= 0)
            {
                IsTreeFelled = true;
                _respawnTimer = 4.2f;
                if (TreeStandingVisual != null) TreeStandingVisual.SetActive(false);
                if (TreeStumpVisual != null) TreeStumpVisual.SetActive(true);
                return true; // Felled!
            }
            return false;
        }

        public bool IsUnlocked(GameLoop g)
        {
            if (g == null || g.Profile == null) return true;
            var p = g.Profile;
            return Type switch
            {
                StationType.SawmillStation => p.SawmillUnlocked,
                StationType.LeadKilnStation => p.KilnUnlocked,
                StationType.SandwichPressStation => p.PressUnlocked,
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
