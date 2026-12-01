using UnityEngine;

namespace TangleUntangler
{
    public enum StationType
    {
        CedarTree,           // In Back Forest: Chop -> physically drops 3D DroppedWoodLogs onto grass!
        GoldenCedarTree,     // Deep Forest edge: Giant Golden Cedar (5 hits, x3 wood drops!)
        LeadOrePile,         // Cave Tier 1: Scoop Graphite Ore with Shovel -> CarriedOre
        ColorOrePile,        // Cave Tier 2: Rainbow Mineral Vein (+2 Ore per scoop!)
        DiamondOrePile,      // Cave Tier 3: Ancient Diamond Core Vein (+4 Ore + Cave Tremor!)
        CaveBarrierTier2,    // Cracked Rock Wall blocking Tier 2 (open with Shovel Lv.2 or $90 blast)
        CaveBarrierTier3,    // Cracked Rock Wall blocking Tier 3 (open with Shovel Lv.3 or $300 blast)
        LoreNote,            // Grandpa's Diary Scroll in Forest & Deep Cave!
        OrderBoard,          // Workshop Contract Board showing current client & debt
        ManualCraftBench,    // Starter rustic bench inside empty warehouse: drop carried resources & hand-craft!
        SawmillStation,      // Bought in Shop ($25): appears in warehouse & auto-mills WoodLogs -> WoodSlats!
        LeadKilnStation,     // Bought in Shop ($75): appears in warehouse & auto-smelts LeadOre -> LeadSticks!
        SandwichPressStation,// Bought in Shop ($140): appears in warehouse & auto-presses WoodSlats + LeadSticks -> RawPencils!
        SharpeningBench,     // Starter bench / sharpening station
        PackingTruckBay      // Starter pallet / Sell counter -> upgrades visually as automation grows
    }

    /// <summary>
    /// Interactive 3D Factory &amp; Resource Station in the Pencil Workshop.
    /// Shows empty floor pads until purchased, plus multi-tier cave barriers, lore scrolls, and order board.
    /// </summary>
    public class FactoryStation : MonoBehaviour
    {
        public StationType Type;
        public int MetaIndex; // e.g., LoreNote 0/1/2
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

        private bool _isTreeFalling;
        private float _fallTimer;
        private Vector3 _fallAxis = Vector3.forward;

        private float _animPulse;
        private float _respawnTimer;
        private Vector3 _partBaseLocalPos;
        private Quaternion _partBaseLocalRot;
        private Vector3 _partBaseLocalScale = Vector3.one;
        private Material _beaconMat;
        private bool _hasBaseXform;

        private Transform _worldLabelRoot;
        private TextMesh _worldLabelText;

        private void Awake()
        {
            RecordBaseXform();
            if (StatusBeaconRenderer != null)
                _beaconMat = StatusBeaconRenderer.sharedMaterial;
            EnsureWorldLabel();
        }

        private void EnsureWorldLabel()
        {
            bool showLabel = Type == StationType.ManualCraftBench
                || Type == StationType.SawmillStation
                || Type == StationType.LeadKilnStation
                || Type == StationType.SandwichPressStation
                || Type == StationType.SharpeningBench
                || Type == StationType.PackingTruckBay
                || Type == StationType.OrderBoard;
            if (!showLabel || _worldLabelRoot != null) return;

            var root = new GameObject("WorldStatusLabel").transform;
            root.SetParent(transform, false);
            float yOff = Type switch
            {
                StationType.LeadKilnStation => 3.35f,
                StationType.SandwichPressStation => 2.55f,
                StationType.SawmillStation => 2.20f,
                StationType.OrderBoard => 2.40f,
                _ => 1.78f
            };
            root.localPosition = new Vector3(0f, yOff, 0f);

            var txtGo = new GameObject("Text");
            txtGo.transform.SetParent(root, false);
            var tm = txtGo.AddComponent<TextMesh>();
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.characterSize = 0.028f;
            tm.fontSize = 40;
            tm.color = new Color(0.96f, 0.98f, 1f, 1f);
            tm.fontStyle = FontStyle.Bold;

            _worldLabelRoot = root;
            _worldLabelText = tm;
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

            if (Type == StationType.CedarTree || Type == StationType.GoldenCedarTree)
            {
                if (_isTreeFalling && AnimatedPart != null)
                {
                    _fallTimer += Time.deltaTime / 0.42f;
                    float fallT = Mathf.Clamp01(_fallTimer);
                    float angle = fallT * fallT * 84f;
                    AnimatedPart.localRotation = _partBaseLocalRot * Quaternion.AngleAxis(angle, _fallAxis);
                    if (fallT >= 1f)
                    {
                        _isTreeFalling = false;
                        AnimatedPart.localRotation = _partBaseLocalRot;
                        if (TreeStandingVisual != null) TreeStandingVisual.SetActive(false);
                        if (TreeStumpVisual != null) TreeStumpVisual.SetActive(true);
                    }
                }
                else if (IsTreeFelled)
                {
                    _respawnTimer -= Time.deltaTime;
                    if (_respawnTimer <= 0f)
                    {
                        IsTreeFelled = false;
                        _isTreeFalling = false;
                        TreeHitsRemaining = Type == StationType.GoldenCedarTree ? 5 : 3;
                        if (TreeStandingVisual != null) TreeStandingVisual.SetActive(true);
                        if (TreeStumpVisual != null) TreeStumpVisual.SetActive(false);
                        _animPulse = 0.8f;
                    }
                }
            }

            UpdateWorldStatusLabel(g, unlocked);

            if (Type == StationType.CaveBarrierTier2 && g.Profile.CaveTier2Unlocked)
                gameObject.SetActive(false);
            else if (Type == StationType.CaveBarrierTier3 && g.Profile.CaveTier3Unlocked)
                gameObject.SetActive(false);
            else if (Type == StationType.LoreNote && g.IsLoreNoteCollected(MetaIndex))
                gameObject.SetActive(false);

            if (AnimatedPart == null) return;
            RecordBaseXform();

            if (_animPulse > 0f)
                _animPulse = Mathf.MoveTowards(_animPulse, 0f, Time.deltaTime * 2.4f);

            switch (Type)
            {
                case StationType.CedarTree:
                case StationType.GoldenCedarTree:
                    if (!IsTreeFelled && !_isTreeFalling)
                    {
                        float sway = Mathf.Sin(_animPulse * Mathf.PI * 3f) * _animPulse * 9f;
                        AnimatedPart.localRotation = _partBaseLocalRot * Quaternion.Euler(sway, 0f, -sway * 0.6f);
                        float pop = 1f + Mathf.Sin(_animPulse * Mathf.PI) * 0.08f;
                        AnimatedPart.localScale = _partBaseLocalScale * pop;
                    }
                    break;
                case StationType.LeadOrePile:
                case StationType.ColorOrePile:
                case StationType.DiamondOrePile:
                    float squish = Mathf.Sin(_animPulse * Mathf.PI) * 0.14f;
                    AnimatedPart.localScale = new Vector3(_partBaseLocalScale.x * (1f + squish * 0.4f),
                        _partBaseLocalScale.y * (1f - squish),
                        _partBaseLocalScale.z * (1f + squish * 0.4f));
                    break;
                case StationType.LoreNote:
                    AnimatedPart.Rotate(0f, 75f * Time.deltaTime, 0f, Space.World);
                    AnimatedPart.localPosition = _partBaseLocalPos + Vector3.up * (Mathf.Sin(Time.time * 2.5f) * 0.10f);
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
            if ((Type != StationType.CedarTree && Type != StationType.GoldenCedarTree) || IsTreeFelled || _isTreeFalling) return false;
            TreeHitsRemaining--;
            TriggerActionPulse(Palette.CedarShaving);
            if (TreeHitsRemaining <= 0)
            {
                IsTreeFelled = true;
                _isTreeFalling = true;
                _fallTimer = 0f;
                float ang = Random.Range(0f, Mathf.PI * 2f);
                _fallAxis = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                _respawnTimer = Type == StationType.GoldenCedarTree ? 7.0f : 4.2f;
                return true; // Felled!
            }
            return false;
        }

        public void ResetVisualState()
        {
            IsTreeFelled = false;
            _isTreeFalling = false;
            _fallTimer = 0f;
            if (AnimatedPart != null && _hasBaseXform) AnimatedPart.localRotation = _partBaseLocalRot;
            TreeHitsRemaining = Type == StationType.GoldenCedarTree ? 5 : 3;
            if (TreeStandingVisual != null) TreeStandingVisual.SetActive(true);
            if (TreeStumpVisual != null) TreeStumpVisual.SetActive(false);
            gameObject.SetActive(true);
        }

        private void UpdateWorldStatusLabel(GameLoop g, bool unlocked)
        {
            if (_worldLabelRoot == null || _worldLabelText == null || g.Profile == null) return;
            var cam = Camera.main;
            bool visible = false;
            if (cam != null)
            {
                Vector3 toCam = cam.transform.position - _worldLabelRoot.position;
                bool hovered = g.Player != null && g.Player.HoveredStation == this;
                bool slicingNow = g.Player != null && (g.Player.IsSharpening || g.Player.IsPerfectFreezing);
                visible = !slicingNow && (hovered || toCam.sqrMagnitude < 13.5f);
                if (_worldLabelText.gameObject.activeSelf != visible)
                    _worldLabelText.gameObject.SetActive(visible);
                toCam.y = 0f;
                if (toCam.sqrMagnitude > 0.01f)
                    _worldLabelRoot.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
            }
            if (!visible) return;

            var p = g.Profile;
            int bars = Mathf.Clamp(Mathf.RoundToInt(g.AutoMachineProgress01 * 5f), 0, 5);
            string meter = new string('#', bars) + new string('-', 5 - bars);

            switch (Type)
            {
                case StationType.ManualCraftBench:
                    _worldLabelText.text = $"BÀN THỦ CÔNG\nGỗ:{p.WoodLogs} Vỏ:{p.WoodSlats} | Than:{p.LeadOre} Ruột:{p.LeadSticks}";
                    _worldLabelText.color = Palette.AccentCyan;
                    break;
                case StationType.SawmillStation:
                    _worldLabelText.text = unlocked
                        ? $"MÁY XẺ [{meter}]\nGỗ:{p.WoodLogs} -> Vỏ:{p.WoodSlats}"
                        : "MÁY XẺ ($25 [B])";
                    _worldLabelText.color = unlocked ? (p.WoodLogs > 0 ? Palette.AccentGreen : Palette.AccentAmber) : Palette.UiTextMuted;
                    break;
                case StationType.LeadKilnStation:
                    _worldLabelText.text = unlocked
                        ? $"LÒ ĐÚC [{meter}]\nThan:{p.LeadOre} -> Ruột:{p.LeadSticks}"
                        : "LÒ ĐÚC ($75 [B])";
                    _worldLabelText.color = unlocked ? (p.LeadOre > 0 ? Palette.KilnOrange : Palette.AccentAmber) : Palette.UiTextMuted;
                    break;
                case StationType.SandwichPressStation:
                    _worldLabelText.text = unlocked
                        ? $"MÁY ÉP [{meter}]\nVỏ:{p.WoodSlats}+Ruột:{p.LeadSticks} -> Thô:{p.RawPencils}"
                        : "MÁY ÉP ($140 [B])";
                    _worldLabelText.color = unlocked ? ((p.WoodSlats > 0 && p.LeadSticks > 0) ? Palette.AccentGreen : Palette.AccentAmber) : Palette.UiTextMuted;
                    break;
                case StationType.SharpeningBench:
                    string streakTxt = p.SharpenComboStreak > 0 ? $" | x{1f + p.SharpenComboStreak * 0.2f:0.#}" : "";
                    _worldLabelText.text = $"BÀN GỌT\nThô:{p.RawPencils} | Gọt:{p.SharpenedLoose}{streakTxt}";
                    _worldLabelText.color = Palette.PencilYellow;
                    break;
                case StationType.PackingTruckBay:
                    _worldLabelText.text = $"XUẤT HÀNG\nHộp:{p.PackedBoxes} Lẻ:{p.SharpenedLoose}";
                    _worldLabelText.color = (p.PackedBoxes > 0 || p.SharpenedLoose > 0) ? Palette.AccentGreen : Palette.UiTextMain;
                    break;
                case StationType.OrderBoard:
                    var c = g.GetCurrentContract();
                    _worldLabelText.text = $"BẢNG ĐƠN [O]\n{p.ContractProgress}/{c.RequiredCount}";
                    _worldLabelText.color = Palette.AccentAmber;
                    break;
            }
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
                StationType.ColorOrePile => p.CaveTier2Unlocked,
                StationType.DiamondOrePile => p.CaveTier3Unlocked,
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
