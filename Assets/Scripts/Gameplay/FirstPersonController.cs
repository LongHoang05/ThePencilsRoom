using UnityEngine;
using UnityEngine.InputSystem;

namespace TangleUntangler
{
    public enum HandToolMode
    {
        WoodAxe = 1,            // [1] Chop Cedar Trees
        LeadShovel = 2,         // [2] Scoop Graphite Ore
        PencilAndSharpener = 3  // [3] Sharpen Raw Pencils (Tomato-Please reveal)
    }

    /// <summary>
    /// First-Person tactile workshop controller for Pencil Factory Incremental:
    /// - 3 contextual/hotkey Hand Tools: [1] Wood Axe, [2] Lead Scoop Shovel, [3] Hex Pencil + 6 Sharpener Tiers
    /// - Left hand holds 3D Hexagonal Pencil (flat blunt -> peels sleeve -> reveals cedar cone -> sharp lead)
    /// - Raycasts FactoryStations for chopping wood, scooping lead, milling shells, pressing pencils, &amp; selling!
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Core References")]
        public Transform CameraTransform;
        public Transform ToolRigPivot;
        public Transform AxePivot;
        public Transform ShovelPivot;
        public GameObject ShovelOreHeap;
        public Transform CarriedLogsGroup;
        public GameObject[] CarriedLogSlots;
        public Transform HeldPencilPivot;
        public Renderer HeldPencilBodyRenderer;
        public Transform UnsharpenedCollarPivot;
        public Renderer UnsharpenedSleeveRenderer;
        public Transform WoodConePivot;
        public Transform LeadPointPivot;
        public Renderer LeadPointRenderer;
        public Transform[] SharpenerTierPivots = new Transform[6];
        public ParticleSystem ShavingParticles;

        [Header("Movement")]
        public float MoveSpeed = 6.2f;
        public float SprintSpeed = 9.0f;
        public float JumpVelocity = 5.4f;
        public float Gravity = -18f;
        public float MouseSensitivity = 0.16f;

        public FactoryStation HoveredStation { get; private set; }
        public DroppedResource HoveredDrop { get; private set; }
        public HandToolMode ActiveTool { get; private set; } = HandToolMode.WoodAxe;
        public bool IsSharpening { get; private set; }
        public float PencilProgress { get; private set; }   // 0..1
        public float SharpenHeat { get; private set; }      // 0..1 force/speed bar
        public float RedOverheatTimer { get; private set; } // snaps at 0.5s
        public float GreenZoneStart { get; private set; } = 0.25f;
        public float RedZoneStart { get; private set; } = 0.72f;

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private bool _cursorLocked;
        private bool _hasSpawned;

        private int _activeTier = 1;
        private float _toolPopScale = 1f;
        private float _swingAnim;
        private float _gatherCooldown;
        private float _stepBobTimer;
        private Vector3 _rigBaseLocalPos;
        private Vector3 _pencilBaseLocalPos;
        private float _particleEmitAccum;
        private float _shakeTimer;
        private float _shakeIntensity;
        private float _perfectFreezeTimer;
        private int _snapsThisPencil;
        private bool _hitGreenThisPencil;
        private Light _headlampLight;
        private Transform _batchFanRoot;
        private readonly System.Collections.Generic.List<Transform> _batchSlots = new System.Collections.Generic.List<Transform>();
        private float _strokeSmoothed;
        private Vector2 _strokeVec;
        private Camera _mainCam;
        private GameObject[] _benchCurlPool;
        private int _benchCurlCursor;
        private float _benchCurlTimer;
        private readonly Vector3 _camBaseLocalPos = new Vector3(0f, 0.68f, 0f);

        public bool IsPerfectFreezing => _perfectFreezeTimer > 0f;
        public int CurrentSharpenBatchSize => _activeTier >= 6 ? 10 : (_activeTier == 5 ? 5 : 1);
        public bool IsBenchSlicingFocus => IsSharpening && _activeTier <= 3 && HoveredStation != null && HoveredStation.Type == StationType.SharpeningBench;

        private Material _matYellow;
        private Material _matRed;
        private Material _matTeal;
        private Material _matDiamond;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (CameraTransform == null)
            {
                var main = Camera.main;
                if (main != null) CameraTransform = main.transform;
            }
            if (CameraTransform != null)
            {
                _mainCam = CameraTransform.GetComponent<Camera>();
                if (ToolRigPivot == null) ToolRigPivot = CameraTransform.Find("ToolRig");
                if (HeldPencilPivot == null) HeldPencilPivot = CameraTransform.Find("HeldPencil");
            }
            if (ToolRigPivot != null) _rigBaseLocalPos = ToolRigPivot.localPosition;
            if (HeldPencilPivot != null)
            {
                _pencilBaseLocalPos = HeldPencilPivot.localPosition;
                if (HeldPencilBodyRenderer == null)
                {
                    var bodyTf = HeldPencilPivot.Find("Body");
                    if (bodyTf != null) HeldPencilBodyRenderer = bodyTf.GetComponentInChildren<Renderer>();
                }
                if (UnsharpenedCollarPivot == null) UnsharpenedCollarPivot = HeldPencilPivot.Find("UnsharpenedCollarPivot");
                if (UnsharpenedCollarPivot != null && UnsharpenedSleeveRenderer == null)
                {
                    var sl = UnsharpenedCollarPivot.Find("Sleeve");
                    if (sl != null) UnsharpenedSleeveRenderer = sl.GetComponentInChildren<Renderer>();
                }
                if (WoodConePivot == null) WoodConePivot = HeldPencilPivot.Find("WoodConePivot");
                if (LeadPointPivot == null) LeadPointPivot = HeldPencilPivot.Find("LeadPointPivot");
                if (LeadPointPivot != null && LeadPointRenderer == null)
                    LeadPointRenderer = LeadPointPivot.GetComponentInChildren<Renderer>();
            }

            _matYellow = Palette.CreateLitMaterial("M_HandPencil_Yellow", Palette.PencilYellow, 0.6f, 0.05f);
            _matRed = Palette.CreateLitMaterial("M_HandPencil_6B", Palette.PencilRed, 0.55f, 0.05f);
            _matTeal = Palette.CreateLitMaterial("M_HandPencil_Color", Palette.PencilTeal, 0.65f, 0.05f);
            _matDiamond = Palette.CreateLitMaterial("M_HandPencil_Diamond", Palette.PencilDiamond, 0.85f, 0.25f, Palette.PencilDiamond * 0.75f);

            BindTierPivotsIfMissing();
            EnsureHeadlamp();
        }

        private void EnsureHeadlamp()
        {
            if (CameraTransform == null || _headlampLight != null) return;
            var go = new GameObject("CaveHeadlamp");
            go.transform.SetParent(CameraTransform, false);
            go.transform.localPosition = new Vector3(0f, 0.14f, 0.08f);
            var lt = go.AddComponent<Light>();
            lt.type = LightType.Spot;
            lt.color = new Color(1.0f, 0.96f, 0.85f);
            lt.range = 28f;
            lt.spotAngle = 62f;
            lt.intensity = 3.6f;
            lt.shadows = LightShadows.None;
            _headlampLight = lt;
        }

        private void EnsureBatchFan()
        {
            if (_batchFanRoot != null || HeldPencilPivot == null) return;
            var root = new GameObject("BatchFanRoot").transform;
            root.SetParent(HeldPencilPivot, false);
            _batchFanRoot = root;

            for (int i = 0; i < 9; i++)
            {
                var slot = new GameObject($"BatchPencil_{i}").transform;
                slot.SetParent(root, false);
                float side = (i % 2 == 0 ? 1f : -1f) * ((i / 2) + 1) * 0.032f;
                float tilt = (i % 2 == 0 ? 1f : -1f) * ((i / 2) + 1) * 5.5f;
                slot.localPosition = new Vector3(side, -Mathf.Abs(side) * 0.25f, ((i / 2) + 1) * 0.012f);
                slot.localRotation = Quaternion.Euler(0f, 0f, -tilt);
                slot.localScale = Vector3.one * 0.92f;

                var bodySrc = HeldPencilPivot.Find("Body");
                if (bodySrc != null) Instantiate(bodySrc.gameObject, slot, false).name = "Body";
                var cap = HeldPencilPivot.Find("FerruleDark");
                if (cap != null) Instantiate(cap.gameObject, slot, false).name = "FerruleDark";
                var cone = HeldPencilPivot.Find("WoodConePivot");
                if (cone != null) Instantiate(cone.gameObject, slot, false).name = "WoodConePivot";
                var lead = HeldPencilPivot.Find("LeadPointPivot");
                if (lead != null) Instantiate(lead.gameObject, slot, false).name = "LeadPointPivot";

                slot.gameObject.SetActive(false);
                _batchSlots.Add(slot);
            }
        }

        private void BindTierPivotsIfMissing()
        {
            if (ToolRigPivot == null) return;
            if (AxePivot == null) AxePivot = ToolRigPivot.Find("Hand_WoodAxe");
            if (ShovelPivot == null) ShovelPivot = ToolRigPivot.Find("Hand_LeadShovel");
            if (ShovelPivot != null && ShovelOreHeap == null)
            {
                var heap = ShovelPivot.Find("ShovelOreHeap");
                if (heap != null) ShovelOreHeap = heap.gameObject;
            }
            string[] names =
            {
                "Tier1_UtilityKnife",
                "Tier2_MiniSharpener",
                "Tier3_CrankSharpener",
                "Tier4_RotaryDrill",
                "Tier5_Electric10Hole",
                "Tier6_LaserGate"
            };
            for (int i = 0; i < SharpenerTierPivots.Length; i++)
            {
                if (SharpenerTierPivots[i] == null)
                    SharpenerTierPivots[i] = ToolRigPivot.Find(names[i]);
            }
        }

        public void SetHandToolMode(HandToolMode mode)
        {
            if (ActiveTool != mode)
            {
                ActiveTool = mode;
                _toolPopScale = 1.24f;
            }
            BindTierPivotsIfMissing();
            if (AxePivot != null) AxePivot.gameObject.SetActive(ActiveTool == HandToolMode.WoodAxe);
            if (ShovelPivot != null) ShovelPivot.gameObject.SetActive(ActiveTool == HandToolMode.LeadShovel);
            for (int i = 0; i < SharpenerTierPivots.Length; i++)
            {
                if (SharpenerTierPivots[i] != null)
                    SharpenerTierPivots[i].gameObject.SetActive(ActiveTool == HandToolMode.PencilAndSharpener && i == _activeTier - 1);
            }
            var g = GameLoop.Instance;
            if (HeldPencilPivot != null)
                HeldPencilPivot.gameObject.SetActive(ActiveTool == HandToolMode.PencilAndSharpener && g != null && g.Profile.RawPencils > 0 && g.Profile.CarriedLogs == 0);
            if (ShovelOreHeap != null && g != null)
                ShovelOreHeap.SetActive(g.Profile.CarriedOre > 0);
        }

        public void TriggerToolSwing() => _swingAnim = 1f;

        public void TriggerCameraShake(float intensity, float duration)
        {
            _shakeIntensity = Mathf.Max(_shakeIntensity, intensity);
            _shakeTimer = Mathf.Max(_shakeTimer, duration);
        }

        public void InitializeAtSpawn(Vector3 pos, float yaw, float pitch)
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = pos;
            if (_cc != null) _cc.enabled = true;
            _verticalVel = 0f;
            SetRotation(yaw, pitch);
            _hasSpawned = true;
        }

        public void SetRotation(float yaw, float pitch)
        {
            _yaw = yaw;
            _pitch = Mathf.Clamp(pitch, -80f, 80f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (CameraTransform != null)
                CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        public void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        public void SetToolTier(int tier)
        {
            _activeTier = Mathf.Clamp(tier, 1, 6);
            SetHandToolMode(ActiveTool);
            _toolPopScale = 1.38f;
            RefreshSweetSpotZones();
        }

        public void RefreshSweetSpotZones()
        {
            var g = GameLoop.Instance;
            int stab = g != null ? g.Profile.StabilityLevel : 1;
            GreenZoneStart = 0.22f;
            // Higher stability & electric/laser tools widen the safe sweet-spot!
            RedZoneStart = _activeTier >= 5 ? 0.99f : Mathf.Min(0.92f, 0.68f + (stab - 1) * 0.055f);
        }

        public void SyncHeldPencilAppearance(PencilRecipe recipe)
        {
            Material mat = recipe switch
            {
                PencilRecipe.Art6B => _matRed,
                PencilRecipe.Color => _matTeal,
                PencilRecipe.Diamond => _matDiamond,
                _ => _matYellow
            };
            if (HeldPencilBodyRenderer != null) HeldPencilBodyRenderer.sharedMaterial = mat;
            if (UnsharpenedSleeveRenderer != null) UnsharpenedSleeveRenderer.sharedMaterial = mat;
        }

        public void UpdatePencilRevealVisual(float progress)
        {
            PencilProgress = Mathf.Clamp01(progress);
            ApplyTomatoPleaseReveal(PencilProgress);
        }

        private void ApplyTomatoPleaseReveal(float p)
        {
            // Phase A (0 -> 0.45): Flat painted outer sleeve peels back & disappears fast
            float peel = Mathf.Clamp01(p / 0.45f);
            if (UnsharpenedCollarPivot != null)
            {
                bool showCollar = peel < 0.98f;
                UnsharpenedCollarPivot.gameObject.SetActive(showCollar);
                if (showCollar)
                    UnsharpenedCollarPivot.localScale = new Vector3(1f, Mathf.Max(0.02f, 1f - peel), 1f);
            }

            // Phase B (0.05 -> 0.72): Tapered hexagonal cedar wood cone emerges clearly above the peeling sleeve!
            float woodT = Mathf.Clamp01(p / 0.72f);
            if (WoodConePivot != null)
            {
                WoodConePivot.gameObject.SetActive(woodT > 0.04f);
                WoodConePivot.localPosition = new Vector3(0f, Mathf.Lerp(0.16f, 0.15f, woodT), 0f);
                WoodConePivot.localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1.05f, woodT), 1f);
            }

            // Phase C (0.45 -> 1.0): Sharp graphite / color / diamond tip pushes out of the wood cone!
            float tipT = Mathf.Clamp01((p - 0.45f) / 0.55f);
            if (LeadPointPivot != null)
            {
                LeadPointPivot.gameObject.SetActive(tipT > 0.02f);
                LeadPointPivot.localPosition = new Vector3(0f, 0.15f + 0.142f * woodT, 0f);
                LeadPointPivot.localScale = new Vector3(1f, Mathf.Lerp(0.01f, 1.05f, tipT), 1f);
            }

            // Sync multi-pencil batch fan when Tier >= 5 (Electric 5-batch or Laser 10-batch!)
            var g = GameLoop.Instance;
            if (g != null && _activeTier >= 5 && g.Profile.RawPencils > 1)
            {
                EnsureBatchFan();
                int extraCount = Mathf.Min(_batchSlots.Count, Mathf.Min(CurrentSharpenBatchSize, g.Profile.RawPencils) - 1);
                var rec = (PencilRecipe)g.Profile.ActiveRecipe;
                Material bMat = rec switch
                {
                    PencilRecipe.Art6B => _matRed,
                    PencilRecipe.Color => _matTeal,
                    PencilRecipe.Diamond => _matDiamond,
                    _ => _matYellow
                };
                for (int i = 0; i < _batchSlots.Count; i++)
                {
                    var slot = _batchSlots[i];
                    bool vis = i < extraCount;
                    if (slot.gameObject.activeSelf != vis) slot.gameObject.SetActive(vis);
                    if (!vis) continue;

                    var br = slot.Find("Body")?.GetComponentInChildren<Renderer>();
                    if (br != null) br.sharedMaterial = bMat;
                    var wc = slot.Find("WoodConePivot");
                    if (wc != null)
                    {
                        wc.gameObject.SetActive(woodT > 0.04f);
                        wc.localPosition = new Vector3(0f, Mathf.Lerp(0.16f, 0.15f, woodT), 0f);
                        wc.localScale = new Vector3(1f, Mathf.Lerp(0.15f, 1.05f, woodT), 1f);
                    }
                    var lp = slot.Find("LeadPointPivot");
                    if (lp != null)
                    {
                        lp.gameObject.SetActive(tipT > 0.02f);
                        lp.localPosition = new Vector3(0f, 0.15f + 0.142f * woodT, 0f);
                        lp.localScale = new Vector3(1f, Mathf.Lerp(0.01f, 1.05f, tipT), 1f);
                    }
                }
            }
            else if (_batchFanRoot != null)
            {
                for (int i = 0; i < _batchSlots.Count; i++)
                    if (_batchSlots[i].gameObject.activeSelf) _batchSlots[i].gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            if (g.State != GameState.Playing || g.IsStoryPopupOpen || g.IsOrderBoardOpen)
            {
                IsSharpening = false;
                return;
            }

            if (!_hasSpawned)
            {
                _yaw = transform.eulerAngles.y;
                _hasSpawned = true;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (kb != null && kb.fKey.wasPressedThisFrame)
            {
                g.Profile.HeadlampOn = !g.Profile.HeadlampOn;
                SynthAudio.Instance?.PlayUiClick();
                g.Hud?.ShowToast(g.Profile.HeadlampOn ? "Đèn đội đầu: BẬT [F]" : "Đèn đội đầu: TẮT [F]", Palette.AccentCyan);
            }
            if (_headlampLight != null)
            {
                bool inCaveArea = transform.position.z > 16f && transform.position.x > 8f;
                _headlampLight.enabled = g.Profile.HeadlampOn && (inCaveArea || transform.position.z > 4f);
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !_cursorLocked)
                SetCursorLocked(true);

            HandleLook(mouse);
            HandleMovement(kb);
            DetectHoveredStation();
            CheckAutoDeposit(g);
            UpdateHandToolSelection(kb, g);
            HandleInteractionInput(kb, mouse, g);
            UpdateSharpeningLoop(mouse, g);
            AnimateHeldProps(g);
        }

        private void CheckAutoDeposit(GameLoop g)
        {
            if (g.Profile.CarriedLogs <= 0 && g.Profile.CarriedOre <= 0) return;
            if (g.Stations == null) return;

            Vector3 myPos = transform.position;
            foreach (var st in g.Stations)
            {
                if (st == null) continue;
                bool isDropTarget = st.Type == StationType.ManualCraftBench
                    || (st.Type == StationType.SawmillStation && g.Profile.SawmillUnlocked)
                    || (st.Type == StationType.LeadKilnStation && g.Profile.KilnUnlocked);
                if (!isDropTarget) continue;

                Vector3 d = st.transform.position - myPos;
                d.y = 0f;
                if (d.magnitude <= 2.9f)
                {
                    g.DepositCarriedResources();
                    st.TriggerActionPulse(Palette.CedarShaving);
                    break;
                }
            }
        }

        private void UpdateHandToolSelection(Keyboard kb, GameLoop g)
        {
            if (kb != null)
            {
                if (kb.digit1Key.wasPressedThisFrame) SetHandToolMode(HandToolMode.WoodAxe);
                else if (kb.digit2Key.wasPressedThisFrame) SetHandToolMode(HandToolMode.LeadShovel);
                else if (kb.digit3Key.wasPressedThisFrame) SetHandToolMode(HandToolMode.PencilAndSharpener);
            }

            // Smart contextual auto-switch when looking directly at a gather or sharpening station!
            if (HoveredStation != null)
            {
                if (HoveredStation.Type == StationType.CedarTree || HoveredStation.Type == StationType.GoldenCedarTree)
                    SetHandToolMode(HandToolMode.WoodAxe);
                else if (HoveredStation.Type == StationType.LeadOrePile || HoveredStation.Type == StationType.ColorOrePile || HoveredStation.Type == StationType.DiamondOrePile)
                    SetHandToolMode(HandToolMode.LeadShovel);
                else if (HoveredStation.Type == StationType.SharpeningBench)
                    SetHandToolMode(HandToolMode.PencilAndSharpener);
            }
        }

        private void HandleLook(Mouse mouse)
        {
            if (CameraTransform != null)
            {
                if (_shakeTimer > 0f)
                {
                    _shakeTimer -= Time.deltaTime;
                    CameraTransform.localPosition = _camBaseLocalPos + Random.insideUnitSphere * _shakeIntensity;
                }
                else
                {
                    CameraTransform.localPosition = _camBaseLocalPos;
                    _shakeIntensity = 0f;
                }
            }
            if (_mainCam != null)
            {
                float targetFov = IsBenchSlicingFocus || _perfectFreezeTimer > 0f ? 56f : 68f;
                _mainCam.fieldOfView = Mathf.Lerp(_mainCam.fieldOfView, targetFov, Time.deltaTime * 10f);
            }
            if (mouse == null || !_cursorLocked) return;
            if (IsBenchSlicingFocus) return; // Lock FPS camera while slicing at the workbench so mouse strokes slice the pencil!
            Vector2 delta = mouse.delta.ReadValue();
            if (delta.sqrMagnitude > 0.0001f)
            {
                _yaw += delta.x * MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - delta.y * MouseSensitivity, -80f, 80f);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                if (CameraTransform != null)
                    CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void HandleMovement(Keyboard kb)
        {
            Vector2 move = Vector2.zero;
            bool sprint = false;
            bool jump = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                jump = kb.spaceKey.wasPressedThisFrame;
            }
            if (move.sqrMagnitude > 1f) move.Normalize();

            float spd = sprint ? SprintSpeed : MoveSpeed;
            Vector3 horiz = (transform.forward * move.y + transform.right * move.x) * spd;

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2.2f;
            if (jump && _cc.isGrounded) _verticalVel = JumpVelocity;

            _verticalVel += Gravity * Time.deltaTime;
            _cc.Move((horiz + Vector3.up * _verticalVel) * Time.deltaTime);

            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, -24.5f, 24.5f);
            p.z = Mathf.Clamp(p.z, -11.5f, 38.5f);
            if ((p - transform.position).sqrMagnitude > 0.0001f)
                transform.position = p;

            if (_cc.isGrounded && horiz.sqrMagnitude > 0.6f)
                _stepBobTimer += Time.deltaTime * (sprint ? 11.5f : 8f);
        }

        private void DetectHoveredStation()
        {
            HoveredStation = null;
            HoveredDrop = null;
            if (CameraTransform == null) return;

            Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, 5.2f))
            {
                HoveredDrop = hit.collider.GetComponentInParent<DroppedResource>();
                if (HoveredDrop == null)
                    HoveredStation = hit.collider.GetComponentInParent<FactoryStation>();
            }
        }

        private void HandleInteractionInput(Keyboard kb, Mouse mouse, GameLoop g)
        {
            if (_gatherCooldown > 0f)
                _gatherCooldown = Mathf.Max(0f, _gatherCooldown - Time.deltaTime);

            bool ePressed = kb != null && kb.eKey.wasPressedThisFrame;
            bool lmbPressed = mouse != null && mouse.leftButton.wasPressedThisFrame && _cursorLocked;

            if (HoveredDrop != null)
            {
                if (ePressed || lmbPressed)
                    HoveredDrop.Collect(g);
                return;
            }

            if (HoveredStation == null) return;

            bool isGather = HoveredStation.Type == StationType.CedarTree
                || HoveredStation.Type == StationType.GoldenCedarTree
                || HoveredStation.Type == StationType.LeadOrePile
                || HoveredStation.Type == StationType.ColorOrePile
                || HoveredStation.Type == StationType.DiamondOrePile;
            bool lmbHeldGather = isGather && mouse != null && mouse.leftButton.isPressed && _cursorLocked && _gatherCooldown <= 0f;

            if (isGather)
            {
                if (ePressed || lmbPressed || lmbHeldGather)
                {
                    TriggerToolSwing();
                    _gatherCooldown = Mathf.Max(0.16f, 0.32f - (g.Profile.GatherToolLevel - 1) * 0.035f);
                    g.InteractWithStation(HoveredStation);
                }
            }
            else if (HoveredStation.Type != StationType.SharpeningBench)
            {
                if (ePressed || lmbPressed)
                    g.InteractWithStation(HoveredStation);
            }
        }

        private void UpdateSharpeningLoop(Mouse mouse, GameLoop g)
        {
            RefreshSweetSpotZones();
            if (_perfectFreezeTimer > 0f)
            {
                _perfectFreezeTimer -= Time.deltaTime;
                IsSharpening = false;
                SharpenHeat = Mathf.MoveTowards(SharpenHeat, 0.45f, Time.deltaTime * 0.6f);
                if (_perfectFreezeTimer <= 0f)
                {
                    PencilProgress = 0f;
                    _snapsThisPencil = 0;
                    _hitGreenThisPencil = false;
                }
                return;
            }

            bool hoveringNonBench = HoveredStation != null && HoveredStation.Type != StationType.SharpeningBench;
            bool holdingTrigger = mouse != null && mouse.leftButton.isPressed && _cursorLocked && !hoveringNonBench;
            string blockReason = null;

            if (holdingTrigger && g.CanSharpenCurrentRecipe(out blockReason))
            {
                SetHandToolMode(HandToolMode.PencilAndSharpener);
                Vector2 mDelta = mouse.delta.ReadValue();
                _strokeVec = Vector2.Lerp(_strokeVec, Vector2.ClampMagnitude(mDelta, 35f), Time.deltaTime * 16f);
                _strokeSmoothed = Mathf.Lerp(_strokeSmoothed, mDelta.magnitude, Time.deltaTime * 14f);
                float mouseBoost = (HoveredStation != null && HoveredStation.Type == StationType.SharpeningBench && _activeTier <= 3)
                    ? Mathf.Clamp(_strokeSmoothed / 8f, 0.25f, 2.2f)
                    : -1f;
                StepManualSharpening(Time.deltaTime, g, mouseBoost);
            }
            else
            {
                if (holdingTrigger && !string.IsNullOrEmpty(blockReason) && mouse.leftButton.wasPressedThisFrame)
                    g.Hud?.ShowToast(blockReason, Palette.AccentAmber);

                IsSharpening = false;
                _strokeSmoothed = 0f;
                _strokeVec = Vector2.zero;
                SharpenHeat = Mathf.MoveTowards(SharpenHeat, 0f, Time.deltaTime * 0.95f);
                RedOverheatTimer = Mathf.Max(0f, RedOverheatTimer - Time.deltaTime * 1.5f);
            }
        }

        /// <summary>
        /// Advances one sharpening step. Public so automated verification can also drive tactile sharpening.
        /// Pass strokeFactor &lt; 0 for standard cadence, or &gt;= 0 when driven directly by live mouse slicing strokes.
        /// </summary>
        public void StepManualSharpening(float dt, GameLoop g, float strokeFactor = -1f)
        {
            if (_perfectFreezeTimer > 0f)
            {
                _perfectFreezeTimer = Mathf.Max(0f, _perfectFreezeTimer - dt);
                if (_perfectFreezeTimer <= 0f)
                {
                    PencilProgress = 0f;
                    _snapsThisPencil = 0;
                    _hitGreenThisPencil = false;
                }
                return;
            }

            IsSharpening = true;
            RefreshSweetSpotZones();
            var recipe = (PencilRecipe)g.Profile.ActiveRecipe;

            float strokeMult = strokeFactor >= 0f ? strokeFactor : 1.0f;

            // Heat rises while slicing; frantic mouse whipping or long holding pushes Heat into Red Zone!
            if (_activeTier >= 5)
            {
                SharpenHeat = Mathf.MoveTowards(SharpenHeat, 0.62f, dt * 1.5f);
            }
            else
            {
                float heatRate = (recipe == PencilRecipe.Art6B ? 0.48f : 0.32f) * Mathf.Clamp(strokeMult, 0.4f, 1.85f);
                float stabDamp = 1f - (g.Profile.StabilityLevel - 1) * 0.12f;
                float heatDelta = strokeMult < 0.35f ? -0.25f * dt : heatRate * stabDamp * dt;
                SharpenHeat = Mathf.Clamp01(SharpenHeat + heatDelta);
            }

            bool inGreen = SharpenHeat >= GreenZoneStart && SharpenHeat < RedZoneStart;
            bool inRed = SharpenHeat >= RedZoneStart && recipe != PencilRecipe.Tech2H && _activeTier < 5;
            if (inGreen) _hitGreenThisPencil = true;

            if (inRed)
            {
                RedOverheatTimer += dt;
                if (RedOverheatTimer >= 0.50f)
                {
                    // Risk & Reward: Tip Snapped! Breaks Combo & risks Defective pencil!
                    RedOverheatTimer = 0f;
                    SharpenHeat = 0.18f;
                    PencilProgress = Mathf.Max(0f, PencilProgress - 0.15f);
                    _snapsThisPencil++;
                    g.Profile.SharpenComboStreak = 0;
                    SynthAudio.Instance?.PlayTipSnap();
                    g.Hud?.ShowToast("TÁCH! Gãy ngòi (Mất Combo) — Nhả nhẹ chuột khi gần vùng Đỏ!", Palette.AccentRed);
                    return;
                }
            }
            else
            {
                RedOverheatTimer = Mathf.Max(0f, RedOverheatTimer - dt);
            }

            // Deliberate Tomato-Please speed curve: Low tiers take ~2.0-3.2s so you see the sleeve peel & tip emerge!
            float baseRate = _activeTier switch
            {
                1 => 0.28f, // ~1.8s in Green Sweet Spot
                2 => 0.38f, // ~1.3s in Green Sweet Spot
                3 => 0.54f, // ~0.95s in Green Sweet Spot
                4 => 0.85f, // ~0.6s Rotary Drill
                5 => 0.92f, // 5-Pencil Batch Electric!
                _ => 1.55f  // 10-Pencil Batch Instant Laser!
            };

            float recipeFactor = recipe == PencilRecipe.Tech2H ? 0.72f : 1.0f;
            float sweetMult = inGreen ? 2.0f : 1.0f;
            PencilProgress += baseRate * recipeFactor * sweetMult * Mathf.Clamp(strokeMult, 0.25f, 2.0f) * dt;

            if (strokeMult >= 0.30f)
            {
                SynthAudio.Instance?.PlaySharpenRasp(inGreen);
                EmitShavingChip(recipe, dt);
            }

            if (HoveredStation != null && HoveredStation.Type == StationType.SharpeningBench)
                HoveredStation.TriggerActionPulse();

            if (PencilProgress >= 1f)
            {
                PencilProgress = 1f;
                ApplyTomatoPleaseReveal(1f);

                // Determine Quality Grade + Combo Multiplier!
                float qualityBase = _snapsThisPencil >= 2 ? 0.60f : (_snapsThisPencil == 0 ? 1.30f : 1.0f);
                if (_snapsThisPencil == 0 && _hitGreenThisPencil)
                    g.Profile.SharpenComboStreak = Mathf.Min(5, g.Profile.SharpenComboStreak + 1);
                else if (_snapsThisPencil >= 2)
                    g.Profile.SharpenComboStreak = 0;

                float comboMult = 1.0f + g.Profile.SharpenComboStreak * 0.20f; // 1.2x .. 2.0x!
                float finalMult = qualityBase * comboMult;

                int batchDone = g.CompleteManualSharpenedBatch(CurrentSharpenBatchSize, finalMult);
                if (batchDone > 0)
                {
                    SynthAudio.Instance?.PlayPerfectDing(g.Profile.SharpenComboStreak);
                    if (ShavingParticles != null)
                    {
                        var pm = ShavingParticles.main;
                        pm.startColor = _snapsThisPencil == 0 ? Palette.PencilYellow : Palette.CedarShaving;
                        ShavingParticles.Emit(14);
                    }
                    string gradeMsg = _snapsThisPencil >= 2
                        ? $"BÚT LỖI (Gãy ngòi -40%) x{batchDone}"
                        : (_snapsThisPencil == 0
                            ? $"PERFECT +30%! {(g.Profile.SharpenComboStreak > 0 ? $"Combo x{comboMult:0.#}" : "")} (+{batchDone} cây)"
                            : $"CHUẨN! (+{batchDone} cây)");
                    Color col = _snapsThisPencil >= 2 ? Palette.AccentAmber : Palette.AccentGreen;
                    g.Hud?.ShowToast(gradeMsg, col);

                    // Hold gleaming sharp tip for 0.18s ("Perfect Freeze") before starting next pencil!
                    _perfectFreezeTimer = 0.18f;
                    IsSharpening = false;
                }
                else
                {
                    PencilProgress = 0f;
                }
            }
        }

        private void EmitShavingChip(PencilRecipe recipe, float dt)
        {
            if (ShavingParticles == null) return;
            _particleEmitAccum += dt * (18f + _activeTier * 6f);
            if (_particleEmitAccum >= 1f)
            {
                int count = Mathf.FloorToInt(_particleEmitAccum);
                _particleEmitAccum -= count;
                var main = ShavingParticles.main;
                if (recipe == PencilRecipe.Color)
                {
                    Color[] rainbow = { Palette.PencilRed, Palette.PencilYellow, Palette.PencilTeal, Palette.AccentGreen, Palette.SpoonPink };
                    main.startColor = rainbow[Random.Range(0, rainbow.Length)];
                }
                else
                {
                    main.startColor = Palette.CedarShaving;
                }
                ShavingParticles.Emit(count);
            }

            // Drop persistent 3D wood shaving curls onto the Sharpening Bench surface!
            _benchCurlTimer -= dt;
            if (_benchCurlTimer <= 0f && HoveredStation != null && HoveredStation.Type == StationType.SharpeningBench)
            {
                _benchCurlTimer = 0.22f;
                SpawnBenchShavingCurl(HoveredStation.transform);
            }
        }

        private void SpawnBenchShavingCurl(Transform benchTf)
        {
            if (benchTf == null || ShavingParticles == null) return;
            var psr = ShavingParticles.GetComponent<ParticleSystemRenderer>();
            if (psr == null || psr.mesh == null) return;

            if (_benchCurlPool == null)
                _benchCurlPool = new GameObject[24];

            GameObject go = _benchCurlPool[_benchCurlCursor];
            if (go == null)
            {
                go = new GameObject($"BenchCurl_{_benchCurlCursor}");
                go.transform.SetParent(benchTf, false);
                go.AddComponent<MeshFilter>().sharedMesh = psr.mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = psr.sharedMaterial;
                _benchCurlPool[_benchCurlCursor] = go;
            }
            go.SetActive(true);
            go.transform.localPosition = new Vector3(Random.Range(0.22f, 0.78f), 1.00f + (_benchCurlCursor / 12) * 0.012f, Random.Range(-0.28f, 0.26f));
            go.transform.localRotation = Quaternion.Euler(Random.Range(-14f, 14f), Random.Range(0f, 360f), Random.Range(-18f, 18f));
            go.transform.localScale = Vector3.one * Random.Range(1.4f, 2.2f);
            _benchCurlCursor = (_benchCurlCursor + 1) % _benchCurlPool.Length;
        }

        private void AnimateHeldProps(GameLoop g)
        {
            _toolPopScale = Mathf.MoveTowards(_toolPopScale, 1f, Time.deltaTime * 3.5f);
            if (_swingAnim > 0f)
                _swingAnim = Mathf.MoveTowards(_swingAnim, 0f, Time.deltaTime * 4.2f);

            if (ShovelOreHeap != null)
            {
                bool showHeap = g.Profile.CarriedOre > 0;
                if (ShovelOreHeap.activeSelf != showHeap)
                    ShovelOreHeap.SetActive(showHeap);
                if (showHeap)
                {
                    float s = Mathf.Lerp(0.85f, 1.45f, Mathf.Clamp01(g.Profile.CarriedOre / (float)g.GetMaxCarry()));
                    ShovelOreHeap.transform.localScale = new Vector3(0.13f * s, 0.048f * s, 0.13f * s);
                }
            }

            if (CarriedLogsGroup != null)
            {
                bool showCarryLogs = g.Profile.CarriedLogs > 0;
                if (CarriedLogsGroup.gameObject.activeSelf != showCarryLogs)
                    CarriedLogsGroup.gameObject.SetActive(showCarryLogs);

                if (showCarryLogs && CarriedLogSlots != null)
                {
                    for (int i = 0; i < CarriedLogSlots.Length; i++)
                    {
                        if (CarriedLogSlots[i] != null)
                            CarriedLogSlots[i].SetActive(i < g.Profile.CarriedLogs);
                    }
                    float walkBob = Mathf.Sin(_stepBobTimer) * 0.012f;
                    CarriedLogsGroup.localPosition = new Vector3(-0.34f, -0.26f + walkBob, 0.44f);
                }
            }

            if (ToolRigPivot != null)
            {
                float bobY = Mathf.Sin(_stepBobTimer) * 0.014f;
                float bobX = Mathf.Cos(_stepBobTimer * 0.5f) * 0.010f;
                float workShake = IsSharpening ? Mathf.Sin(Time.time * 42f) * 0.014f : 0f;
                float swingArc = Mathf.Sin(_swingAnim * Mathf.PI);

                Vector3 targetToolPos;
                Quaternion targetRot;

                if (IsSharpening && ActiveTool == HandToolMode.PencilAndSharpener)
                {
                    // Tactile low-tier knife/mini blade follows mouse slicing strokes + rasp vibration!
                    float raspMag = _activeTier <= 2 ? 0.022f : 0.010f;
                    float rotVib = _activeTier <= 2 ? Mathf.Sin(Time.time * 52f) * 14f : Mathf.Sin(Time.time * 30f) * 6f;
                    float handX = Mathf.Clamp(_strokeVec.x * 0.0024f, -0.055f, 0.055f);
                    float handY = Mathf.Clamp(-_strokeVec.y * 0.0018f, -0.04f, 0.04f);
                    targetToolPos = new Vector3(0.06f + handX + workShake + Mathf.Cos(Time.time * 48f) * raspMag, -0.17f + handY + Mathf.Sin(Time.time * 56f) * raspMag * 0.5f, 0.46f);
                    targetRot = Quaternion.Euler(-4f + rotVib + _strokeVec.y * 0.8f, -28f + _strokeVec.x * 0.9f, _activeTier <= 2 ? Mathf.Sin(Time.time * 44f) * 10f : 0f);
                }
                else if (ActiveTool == HandToolMode.WoodAxe)
                {
                    targetToolPos = _rigBaseLocalPos + new Vector3(bobX - swingArc * 0.14f, bobY - swingArc * 0.08f, swingArc * 0.16f);
                    targetRot = Quaternion.Euler(14f + swingArc * 56f, -14f + swingArc * 18f, swingArc * 24f);
                }
                else if (ActiveTool == HandToolMode.LeadShovel)
                {
                    targetToolPos = _rigBaseLocalPos + new Vector3(bobX - 0.06f - swingArc * 0.08f, bobY + 0.04f - swingArc * 0.10f, swingArc * 0.18f);
                    targetRot = Quaternion.Euler(-10f - swingArc * 38f, -24f, 16f);
                }
                else
                {
                    targetToolPos = _rigBaseLocalPos + new Vector3(bobX, bobY, 0f);
                    targetRot = Quaternion.Euler(-4f, -10f, 0f);
                }

                ToolRigPivot.localPosition = Vector3.Lerp(ToolRigPivot.localPosition, targetToolPos, Time.deltaTime * 18f);
                ToolRigPivot.localRotation = Quaternion.Slerp(ToolRigPivot.localRotation, targetRot, Time.deltaTime * 18f);
                ToolRigPivot.localScale = Vector3.one * _toolPopScale;
            }

            if (HeldPencilPivot != null)
            {
                bool showPencil = ActiveTool == HandToolMode.PencilAndSharpener && (g.Profile.RawPencils > 0 || _perfectFreezeTimer > 0f) && g.Profile.CarriedLogs == 0;
                if (HeldPencilPivot.gameObject.activeSelf != showPencil)
                    HeldPencilPivot.gameObject.SetActive(showPencil);

                if (showPencil)
                {
                    SyncHeldPencilAppearance((PencilRecipe)g.Profile.ActiveRecipe);
                    ApplyTomatoPleaseReveal(_perfectFreezeTimer > 0f ? 1f : PencilProgress);
                    Vector3 targetPenPos = _perfectFreezeTimer > 0f
                        ? new Vector3(-0.04f, -0.14f, 0.42f) // Showcase finished sharp tip!
                        : (IsSharpening ? new Vector3(-0.08f, -0.22f, 0.46f) : _pencilBaseLocalPos);
                    HeldPencilPivot.localPosition = Vector3.Lerp(HeldPencilPivot.localPosition, targetPenPos, Time.deltaTime * 18f);
                    if (_perfectFreezeTimer > 0f)
                    {
                        HeldPencilPivot.localRotation = Quaternion.Euler(18f, 8f, -14f);
                    }
                    else if (IsSharpening)
                    {
                        HeldPencilPivot.localRotation = Quaternion.Euler(34f, 16f, -34f);
                        Transform bodyOnly = HeldPencilPivot.Find("Body");
                        if (bodyOnly != null) bodyOnly.Rotate(0f, 540f * Time.deltaTime, 0f, Space.Self);
                    }
                    else
                    {
                        HeldPencilPivot.localRotation = Quaternion.Euler(28f, 12f, -24f);
                    }
                }
            }
        }
    }
}
