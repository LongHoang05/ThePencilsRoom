using UnityEngine;
using UnityEngine.InputSystem;

namespace TangleUntangler
{
    /// <summary>
    /// Snappy First-Person controller built for 3D Incremental Wire Ripping:
    /// - Hold Left Mouse anywhere toward the Mega Tangle Tower to rip bundles in a visible 3D Aura Sphere
    /// - 5 visibly transforming held tool models + vacuum/laser/plasma muzzle beam
    /// - Smooth ladder climbing &amp; [E] portable ladder carry/reposition around the tower
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Core References")]
        public Transform CameraTransform;
        public Transform SpoolTarget;
        public Transform ToolRigPivot;
        public Transform[] ToolTierPivots = new Transform[5];
        public Transform AimAuraSphere;
        public LineRenderer ToolBeam;

        [Header("Movement")]
        public float MoveSpeed = 6.8f;
        public float SprintSpeed = 9.8f;
        public float ClimbSpeed = 4.4f;
        public float JumpVelocity = 5.8f;
        public float Gravity = -19.5f;
        public float MouseSensitivity = 0.16f;

        public bool IsClimbing => _climbingLadder != null;
        public LadderClimbable CarriedLadder => _carriedLadder;
        public LadderClimbable NearbyLadder => _nearbyLadder;
        public bool IsAimingAtWire { get; private set; }
        public Vector3 CurrentAimPoint { get; private set; }
        public float CurrentRipRadius { get; private set; }
        public float CurrentRipRange { get; private set; }
        public int CurrentMaxCuts { get; private set; }

        private CharacterController _cc;
        private Camera _cam;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private bool _cursorLocked;
        private bool _hasSpawned;

        private float _ripCooldownTimer;
        private float _beamFlashTimer;
        private float _recoilPunch;
        private float _toolPopScale = 1f;
        private int _activeTier = 1;

        private LadderClimbable _climbingLadder;
        private LadderClimbable _carriedLadder;
        private LadderClimbable _nearbyLadder;
        private float _climbSoundTimer;
        private float _stepBobTimer;

        private Vector3 _rigBaseLocalPos;
        private Material _auraMaterial;
        private Material _beamMaterial;
        private Renderer _auraRenderer;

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
                _cam = CameraTransform.GetComponent<Camera>();
                if (ToolRigPivot == null) ToolRigPivot = CameraTransform.Find("ToolRig");
            }
            if (ToolRigPivot != null)
                _rigBaseLocalPos = ToolRigPivot.localPosition;

            if (SpoolTarget == null)
            {
                var existingTarget = transform.Find("SpoolTarget");
                if (existingTarget != null)
                    SpoolTarget = existingTarget;
                else
                {
                    var st = new GameObject("SpoolTarget");
                    st.transform.SetParent(transform, false);
                    st.transform.localPosition = new Vector3(0f, 1.05f, 0.3f);
                    SpoolTarget = st.transform;
                }
            }

            BindTierPivotsIfMissing();
            EnsureVisualHelpers();
        }

        private void BindTierPivotsIfMissing()
        {
            if (ToolRigPivot == null) return;
            string[] names =
            {
                "Tier1_Gloves",
                "Tier2_HeavyPliers",
                "Tier3_VacuumCannon",
                "Tier4_LaserCutter",
                "Tier5_PlasmaShredder"
            };
            for (int i = 0; i < 5; i++)
            {
                if (ToolTierPivots[i] == null)
                    ToolTierPivots[i] = ToolRigPivot.Find(names[i]);
            }
        }

        private void EnsureVisualHelpers()
        {
            if (AimAuraSphere == null)
            {
                var existing = GameObject.Find("AimAuraSphere");
                if (existing != null) AimAuraSphere = existing.transform;
            }
            if (AimAuraSphere != null)
            {
                _auraRenderer = AimAuraSphere.GetComponent<Renderer>();
                if (_auraRenderer != null)
                    _auraMaterial = _auraRenderer.sharedMaterial;
                AimAuraSphere.gameObject.SetActive(false);
            }

            if (ToolBeam == null && ToolRigPivot != null)
                ToolBeam = ToolRigPivot.GetComponentInChildren<LineRenderer>(true);

            if (ToolBeam != null)
            {
                _beamMaterial = ToolBeam.sharedMaterial;
                ToolBeam.enabled = false;
            }
        }

        public void InitializeAtSpawn(Vector3 pos, float yaw, float pitch)
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = pos;
            if (_cc != null) _cc.enabled = true;
            _verticalVel = 0f;
            _climbingLadder = null;
            if (_carriedLadder != null)
            {
                _carriedLadder.SetCarriedState(false);
                _carriedLadder = null;
            }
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
            _activeTier = Mathf.Clamp(tier, 1, 5);
            BindTierPivotsIfMissing();

            for (int i = 0; i < ToolTierPivots.Length; i++)
            {
                if (ToolTierPivots[i] != null)
                    ToolTierPivots[i].gameObject.SetActive(i == _activeTier - 1);
            }

            _toolPopScale = 1.38f;
            UpdateTierStats();
            UpdateAuraAndBeamColors();
        }

        private void UpdateTierStats()
        {
            switch (_activeTier)
            {
                case 1: CurrentRipRange = 7.2f; CurrentRipRadius = 1.05f; CurrentMaxCuts = 1; break;
                case 2: CurrentRipRange = 9.0f; CurrentRipRadius = 1.75f; CurrentMaxCuts = 3; break;
                case 3: CurrentRipRange = 12.0f; CurrentRipRadius = 2.75f; CurrentMaxCuts = 6; break;
                case 4: CurrentRipRange = 16.5f; CurrentRipRadius = 4.10f; CurrentMaxCuts = 11; break;
                default: CurrentRipRange = 24.0f; CurrentRipRadius = 6.40f; CurrentMaxCuts = 20; break;
            }
        }

        private void UpdateAuraAndBeamColors()
        {
            Color col = _activeTier switch
            {
                1 => Palette.AccentGreen,
                2 => Palette.YellowBox,
                3 => Palette.AccentCyan,
                4 => new Color(0.25f, 0.95f, 1f, 1f),
                _ => new Color(1f, 0.38f, 0.88f, 1f)
            };

            if (_auraMaterial != null)
            {
                Color baseCol = new Color(col.r, col.g, col.b, 0.24f);
                if (_auraMaterial.HasProperty("_BaseColor")) _auraMaterial.SetColor("_BaseColor", baseCol);
                if (_auraMaterial.HasProperty("_Color")) _auraMaterial.SetColor("_Color", baseCol);
                if (_auraMaterial.HasProperty("_EmissionColor")) _auraMaterial.SetColor("_EmissionColor", col * 0.85f);
            }

            if (_beamMaterial != null)
            {
                if (_beamMaterial.HasProperty("_BaseColor")) _beamMaterial.SetColor("_BaseColor", col);
                if (_beamMaterial.HasProperty("_EmissionColor")) _beamMaterial.SetColor("_EmissionColor", col * 1.6f);
            }
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            if (g.State != GameState.Playing)
            {
                if (AimAuraSphere != null && AimAuraSphere.gameObject.activeSelf)
                    AimAuraSphere.gameObject.SetActive(false);
                if (ToolBeam != null && ToolBeam.enabled)
                    ToolBeam.enabled = false;
                return;
            }

            if (!_hasSpawned)
            {
                _yaw = transform.eulerAngles.y;
                _hasSpawned = true;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            HandleCursorClickLock(mouse);
            HandleLook(mouse);
            FindNearbyLadder();
            HandleLadderCarryInput(kb);
            HandleMovement(kb);
            HandleAimAndRipping(mouse);
            AnimateToolRig();
        }

        private void HandleCursorClickLock(Mouse mouse)
        {
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !_cursorLocked)
                SetCursorLocked(true);
        }

        private void HandleLook(Mouse mouse)
        {
            if (mouse == null || !_cursorLocked) return;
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

        private void FindNearbyLadder()
        {
            _nearbyLadder = null;
            if (_carriedLadder != null || CameraTransform == null) return;

            var all = FindObjectsByType<LadderClimbable>();
            float bestDist = 3.2f;
            for (int i = 0; i < all.Length; i++)
            {
                var lad = all[i];
                if (lad == null || !lad.gameObject.activeInHierarchy) continue;
                float d = Vector3.Distance(transform.position, lad.GetClosestClimbPoint(transform.position, out _));
                if (d < bestDist)
                {
                    bestDist = d;
                    _nearbyLadder = lad;
                }
            }
        }

        private void HandleLadderCarryInput(Keyboard kb)
        {
            if (kb == null || !kb.eKey.wasPressedThisFrame) return;

            if (_carriedLadder != null)
            {
                PlaceCarriedLadder();
            }
            else if (_nearbyLadder != null)
            {
                if (_climbingLadder == _nearbyLadder) _climbingLadder = null;
                _carriedLadder = _nearbyLadder;
                _carriedLadder.SetCarriedState(true);
                _carriedLadder.transform.SetParent(CameraTransform != null ? CameraTransform : transform, false);
                _carriedLadder.transform.localPosition = new Vector3(-0.62f, -0.58f, 0.85f);
                _carriedLadder.transform.localRotation = Quaternion.Euler(14f, -18f, 8f);
                _carriedLadder.transform.localScale = Vector3.one * 0.42f;
                SynthAudio.Instance?.PlayLadderPlace();
            }
        }

        private void PlaceCarriedLadder()
        {
            var lad = _carriedLadder;
            _carriedLadder = null;
            lad.transform.SetParent(null, true);
            lad.transform.localScale = Vector3.one;

            Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
            if (flatForward.sqrMagnitude < 0.01f) flatForward = Vector3.forward;

            Vector3 placePos = transform.position + flatForward * 1.45f;
            placePos.y = 0f;
            lad.transform.position = placePos;
            // Face the ladder toward the player so climbing forward walks smoothly up it
            lad.transform.rotation = Quaternion.LookRotation(flatForward, Vector3.up);
            lad.SetCarriedState(false);
            SynthAudio.Instance?.PlayLadderPlace();
        }

        private void HandleMovement(Keyboard kb)
        {
            Vector2 moveInput = Vector2.zero;
            bool sprint = false;
            bool jumpPressed = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveInput.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveInput.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveInput.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveInput.x -= 1f;
                sprint = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                jumpPressed = kb.spaceKey.wasPressedThisFrame;
            }
            if (moveInput.sqrMagnitude > 1f) moveInput.Normalize();

            // Check ladder climb attachment
            if (_climbingLadder == null && _carriedLadder == null && _nearbyLadder != null && Mathf.Abs(moveInput.y) > 0.1f)
            {
                if (_nearbyLadder.IsPlayerNearClimbZone(transform.position))
                {
                    _climbingLadder = _nearbyLadder;
                    _verticalVel = 0f;
                }
            }

            if (_climbingLadder != null)
            {
                if (jumpPressed)
                {
                    _climbingLadder = null;
                    _verticalVel = JumpVelocity * 0.9f;
                    return;
                }

                Vector3 climbDir = Vector3.up * (moveInput.y * ClimbSpeed);
                Vector3 side = transform.right * (moveInput.x * 1.6f);
                Vector3 closest = _climbingLadder.GetClosestClimbPoint(transform.position, out float normH);
                Vector3 pullCenter = new Vector3(closest.x - transform.position.x, 0f, closest.z - transform.position.z) * 4.5f;
                _cc.Move((climbDir + side + pullCenter) * Time.deltaTime);

                if (Mathf.Abs(moveInput.y) > 0.2f)
                {
                    _climbSoundTimer -= Time.deltaTime;
                    if (_climbSoundTimer <= 0f)
                    {
                        _climbSoundTimer = 0.24f;
                        SynthAudio.Instance?.PlayLadderStep();
                    }
                }

                if (!_climbingLadder.IsPlayerNearClimbZone(transform.position) || (normH <= 0.02f && moveInput.y < -0.1f))
                    _climbingLadder = null;

                return;
            }

            float speed = sprint ? SprintSpeed : MoveSpeed;
            Vector3 horiz = (transform.forward * moveInput.y + transform.right * moveInput.x) * speed;

            if (_cc.isGrounded && _verticalVel < 0f)
                _verticalVel = -2.2f;

            if (jumpPressed && _cc.isGrounded)
                _verticalVel = JumpVelocity;

            _verticalVel += Gravity * Time.deltaTime;

            Vector3 motion = horiz + Vector3.up * _verticalVel;
            _cc.Move(motion * Time.deltaTime);

            // Clamp safely inside Wiretown plaza
            Vector3 clamped = transform.position;
            clamped.x = Mathf.Clamp(clamped.x, -26f, 26f);
            clamped.z = Mathf.Clamp(clamped.z, -24f, 34f);
            if ((clamped - transform.position).sqrMagnitude > 0.0001f)
                transform.position = clamped;

            if (_cc.isGrounded && horiz.sqrMagnitude > 1f)
                _stepBobTimer += Time.deltaTime * (sprint ? 12.5f : 8.5f);
        }

        private void HandleAimAndRipping(Mouse mouse)
        {
            UpdateTierStats();

            if (_beamFlashTimer > 0f)
            {
                _beamFlashTimer -= Time.deltaTime;
                if (_beamFlashTimer <= 0f && ToolBeam != null)
                    ToolBeam.enabled = false;
            }

            var g = GameLoop.Instance;
            if (g == null || g.MegaTower == null || CameraTransform == null)
            {
                IsAimingAtWire = false;
                if (AimAuraSphere != null) AimAuraSphere.gameObject.SetActive(false);
                return;
            }

            Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
            bool hitWire = g.MegaTower.RaycastStrandPoint(ray, CurrentRipRange, out Vector3 hitPoint);
            IsAimingAtWire = hitWire;
            CurrentAimPoint = hitWire ? hitPoint : ray.origin + ray.direction * Mathf.Min(CurrentRipRange, 7.5f);

            if (AimAuraSphere != null)
            {
                AimAuraSphere.gameObject.SetActive(hitWire);
                if (hitWire)
                {
                    AimAuraSphere.position = Vector3.Lerp(AimAuraSphere.position, hitPoint, Time.deltaTime * 28f);
                    float pulse = 1f + Mathf.Sin(Time.time * 8f) * 0.04f;
                    AimAuraSphere.localScale = Vector3.one * (CurrentRipRadius * 2f * pulse);
                }
            }

            _ripCooldownTimer -= Time.deltaTime;
            bool triggerHeld = mouse != null && mouse.leftButton.isPressed && _cursorLocked;
            if (triggerHeld && _ripCooldownTimer <= 0f)
            {
                TriggerRipBurst();
            }
        }

        /// <summary>
        /// Fires a single rip burst using the current tool tier's sphere radius, cuts, and cooldown.
        /// Public so PlayMode verification scripts can also invoke bursts directly.
        /// </summary>
        public int TriggerRipBurst()
        {
            var g = GameLoop.Instance;
            if (g == null || g.MegaTower == null || CameraTransform == null) return 0;

            UpdateTierStats();
            float cooldown = _activeTier switch
            {
                1 => 0.22f,
                2 => 0.17f,
                3 => 0.13f,
                4 => 0.10f,
                _ => 0.08f
            };
            _ripCooldownTimer = cooldown;
            _recoilPunch = 1f;

            Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
            if (!g.MegaTower.RaycastStrandPoint(ray, CurrentRipRange, out Vector3 hitPoint))
                return 0;

            int cutCount = g.MegaTower.RipInSphere(hitPoint, CurrentRipRadius, CurrentMaxCuts, _activeTier);

            if (ToolBeam != null && _activeTier >= 3)
            {
                Vector3 muzzlePos = ToolRigPivot != null
                    ? ToolRigPivot.TransformPoint(new Vector3(0f, 0.03f, 0.42f))
                    : CameraTransform.position + CameraTransform.forward * 0.6f;
                ToolBeam.SetPosition(0, muzzlePos);
                ToolBeam.SetPosition(1, hitPoint);
                ToolBeam.startWidth = _activeTier == 5 ? 0.20f : (_activeTier == 4 ? 0.10f : 0.14f);
                ToolBeam.endWidth = _activeTier == 5 ? 0.34f : 0.08f;
                ToolBeam.enabled = true;
                _beamFlashTimer = 0.09f;
            }

            return cutCount;
        }

        private void AnimateToolRig()
        {
            if (ToolRigPivot == null) return;

            _recoilPunch = Mathf.MoveTowards(_recoilPunch, 0f, Time.deltaTime * 6.5f);
            _toolPopScale = Mathf.MoveTowards(_toolPopScale, 1f, Time.deltaTime * 3.5f);

            float bobY = Mathf.Sin(_stepBobTimer) * 0.015f;
            float bobX = Mathf.Cos(_stepBobTimer * 0.5f) * 0.012f;
            float thrustZ = _activeTier <= 2 ? _recoilPunch * 0.14f : -_recoilPunch * 0.07f;
            float kickPitch = _activeTier <= 2 ? _recoilPunch * 14f : -_recoilPunch * 8f;

            ToolRigPivot.localPosition = _rigBaseLocalPos + new Vector3(bobX, bobY, thrustZ);
            ToolRigPivot.localRotation = Quaternion.Euler(-4f + kickPitch, -8f, 0f);
            ToolRigPivot.localScale = Vector3.one * _toolPopScale;
        }
    }
}
