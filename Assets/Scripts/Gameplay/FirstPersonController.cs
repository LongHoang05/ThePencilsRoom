using UnityEngine;
using UnityEngine.InputSystem;

namespace TangleUntangler
{
    /// <summary>
    /// First-Person controller for Flatten Everest:
    /// - 6 visibly transforming held tools (Plastic Spoon -> Steel Shovel -> Jackhammer -> TNT -> Mega Dozer -> Orbital Satellite Laser)
    /// - Live 3D DigAuraSphere preview + TNT fireball blast + Orbital Sky Laser beam
    /// - Uphill mountain scrambling + [E] portable ladder carry &amp; climbing
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("Core References")]
        public Transform CameraTransform;
        public Transform SpoolTarget;
        public Transform ToolRigPivot;
        public Transform[] ToolTierPivots = new Transform[6];
        public Transform DigAuraSphere;
        public Transform TntBlastSphere;
        public LineRenderer OrbitalLaserBeam;

        [Header("Movement")]
        public float MoveSpeed = 8.4f;
        public float SprintSpeed = 13.8f;
        public float ClimbSpeed = 4.6f;
        public float JumpVelocity = 7.2f;
        public float Gravity = -21f;
        public float MouseSensitivity = 0.16f;

        public bool IsClimbing => _climbingLadder != null;
        public LadderClimbable CarriedLadder => _carriedLadder;
        public LadderClimbable NearbyLadder => _nearbyLadder;
        public bool IsAimingAtMountain { get; private set; }
        public Vector3 CurrentAimPoint { get; private set; }
        public float CurrentDigRadius { get; private set; }
        public float CurrentDigRange { get; private set; }
        public float CurrentDigDepth { get; private set; }

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private bool _cursorLocked;
        private bool _hasSpawned;

        private float _digCooldownTimer;
        private float _beamFlashTimer;
        private float _blastFlashTimer;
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

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (_cc != null)
            {
                _cc.slopeLimit = 62f;
                _cc.stepOffset = 0.85f;
            }

            if (CameraTransform == null)
            {
                var main = Camera.main;
                if (main != null) CameraTransform = main.transform;
            }
            if (CameraTransform != null && ToolRigPivot == null)
                ToolRigPivot = CameraTransform.Find("ToolRig");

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
                    st.transform.localPosition = new Vector3(0f, 1.0f, 0.35f);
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
                "Tier1_PlasticSpoon",
                "Tier2_SteelShovel",
                "Tier3_Jackhammer",
                "Tier4_TntPack",
                "Tier5_MegaDozer",
                "Tier6_LaserDesignator"
            };
            for (int i = 0; i < ToolTierPivots.Length; i++)
            {
                if (ToolTierPivots[i] == null)
                    ToolTierPivots[i] = ToolRigPivot.Find(names[i]);
            }
        }

        private void EnsureVisualHelpers()
        {
            if (DigAuraSphere == null)
            {
                var existing = GameObject.Find("DigAuraSphere");
                if (existing != null) DigAuraSphere = existing.transform;
            }
            if (DigAuraSphere != null)
            {
                var r = DigAuraSphere.GetComponent<Renderer>();
                if (r != null) _auraMaterial = r.sharedMaterial;
                DigAuraSphere.gameObject.SetActive(false);
            }

            if (TntBlastSphere == null)
            {
                var existingBlast = GameObject.Find("TntBlastSphere");
                if (existingBlast != null) TntBlastSphere = existingBlast.transform;
            }
            if (TntBlastSphere != null)
                TntBlastSphere.gameObject.SetActive(false);

            if (OrbitalLaserBeam == null)
            {
                var beamGo = GameObject.Find("OrbitalLaserBeam");
                if (beamGo != null) OrbitalLaserBeam = beamGo.GetComponent<LineRenderer>();
            }
            if (OrbitalLaserBeam != null)
                OrbitalLaserBeam.enabled = false;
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
            _activeTier = Mathf.Clamp(tier, 1, 6);
            BindTierPivotsIfMissing();

            for (int i = 0; i < ToolTierPivots.Length; i++)
            {
                if (ToolTierPivots[i] != null)
                    ToolTierPivots[i].gameObject.SetActive(i == _activeTier - 1);
            }

            _toolPopScale = 1.40f;
            UpdateTierStats();
            UpdateAuraColors();
        }

        private void UpdateTierStats()
        {
            switch (_activeTier)
            {
                case 1: CurrentDigRange = 9.0f;  CurrentDigRadius = 0.95f;  CurrentDigDepth = 0.42f; break; // Plastic Spoon
                case 2: CurrentDigRange = 11.5f; CurrentDigRadius = 1.85f;  CurrentDigDepth = 0.85f; break; // Steel Shovel
                case 3: CurrentDigRange = 14.5f; CurrentDigRadius = 2.75f;  CurrentDigDepth = 0.78f; break; // Jackhammer
                case 4: CurrentDigRange = 28.0f; CurrentDigRadius = 5.00f;  CurrentDigDepth = 2.40f; break; // TNT
                case 5: CurrentDigRange = 18.0f; CurrentDigRadius = 8.20f;  CurrentDigDepth = 2.25f; break; // Mega Dozer
                default: CurrentDigRange = 85.0f; CurrentDigRadius = 13.50f; CurrentDigDepth = 4.00f; break; // Orbital Laser
            }
        }

        private void UpdateAuraColors()
        {
            if (_auraMaterial == null) return;
            Color col = _activeTier switch
            {
                1 => Palette.SpoonPink,
                2 => Palette.AccentGreen,
                3 => Palette.DozerYellow,
                4 => Palette.TntRed,
                5 => Palette.AccentAmber,
                _ => Palette.AccentCyan
            };
            Color baseCol = new Color(col.r, col.g, col.b, 0.15f);
            if (_auraMaterial.HasProperty("_BaseColor")) _auraMaterial.SetColor("_BaseColor", baseCol);
            if (_auraMaterial.HasProperty("_Color")) _auraMaterial.SetColor("_Color", baseCol);
        }

        private void Update()
        {
            var g = GameLoop.Instance;
            if (g == null) return;

            UpdateVisualFlashes();

            if (g.State != GameState.Playing)
            {
                if (DigAuraSphere != null && DigAuraSphere.gameObject.activeSelf)
                    DigAuraSphere.gameObject.SetActive(false);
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
            HandleAimAndDigging(mouse);
            AnimateToolRig();
        }

        private void UpdateVisualFlashes()
        {
            if (_beamFlashTimer > 0f)
            {
                _beamFlashTimer -= Time.deltaTime;
                if (_beamFlashTimer <= 0f && OrbitalLaserBeam != null)
                    OrbitalLaserBeam.enabled = false;
            }

            if (_blastFlashTimer > 0f && TntBlastSphere != null)
            {
                _blastFlashTimer -= Time.deltaTime;
                float t = 1f - Mathf.Clamp01(_blastFlashTimer / 0.28f);
                TntBlastSphere.localScale = Vector3.one * Mathf.Lerp(1.5f, CurrentDigRadius * 2.15f, Ease.OutCubic(t));
                if (_blastFlashTimer <= 0f)
                    TntBlastSphere.gameObject.SetActive(false);
            }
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
            float bestDist = 3.4f;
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
                var lad = _carriedLadder;
                _carriedLadder = null;
                lad.transform.SetParent(null, true);
                lad.transform.localScale = Vector3.one;

                Vector3 flatForward = new Vector3(transform.forward.x, 0f, transform.forward.z).normalized;
                if (flatForward.sqrMagnitude < 0.01f) flatForward = Vector3.forward;

                Vector3 placePos = transform.position + flatForward * 1.55f;
                placePos.y = Mathf.Max(0f, transform.position.y - 0.9f);
                lad.transform.position = placePos;
                lad.transform.rotation = Quaternion.LookRotation(flatForward, Vector3.up);
                lad.SetCarriedState(false);
                SynthAudio.Instance?.PlayLadderPlace();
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
                Vector3 side = transform.right * (moveInput.x * 1.8f);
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
                _verticalVel = -2.6f;

            if (jumpPressed && _cc.isGrounded)
                _verticalVel = JumpVelocity;

            _verticalVel += Gravity * Time.deltaTime;
            _cc.Move((horiz + Vector3.up * _verticalVel) * Time.deltaTime);

            Vector3 clamped = transform.position;
            clamped.x = Mathf.Clamp(clamped.x, -46f, 46f);
            clamped.z = Mathf.Clamp(clamped.z, -48f, 48f);
            var g = GameLoop.Instance;
            if (g != null && g.Everest != null && g.Everest.TryGetSurfaceHeight(clamped, out float surfY))
            {
                if (clamped.y < surfY + 0.96f)
                {
                    clamped.y = surfY + 1.02f;
                    if (_verticalVel < 0f) _verticalVel = 0f;
                }
            }
            if ((clamped - transform.position).sqrMagnitude > 0.0001f)
                transform.position = clamped;

            if (_cc.isGrounded && horiz.sqrMagnitude > 1f)
                _stepBobTimer += Time.deltaTime * (sprint ? 12.5f : 8.5f);
        }

        private void HandleAimAndDigging(Mouse mouse)
        {
            UpdateTierStats();
            var g = GameLoop.Instance;
            if (g == null || g.Everest == null || CameraTransform == null)
            {
                IsAimingAtMountain = false;
                if (DigAuraSphere != null) DigAuraSphere.gameObject.SetActive(false);
                return;
            }

            Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
            bool hit = g.Everest.RaycastMountain(ray, CurrentDigRange, out Vector3 hitPoint);
            IsAimingAtMountain = hit;
            CurrentAimPoint = hit ? hitPoint : ray.origin + ray.direction * Mathf.Min(CurrentDigRange, 10f);

            if (DigAuraSphere != null)
            {
                DigAuraSphere.gameObject.SetActive(hit);
                if (hit)
                {
                    DigAuraSphere.position = Vector3.Lerp(DigAuraSphere.position, hitPoint, Time.deltaTime * 30f);
                    float pulse = 1f + Mathf.Sin(Time.time * 7.5f) * 0.04f;
                    DigAuraSphere.localScale = Vector3.one * (CurrentDigRadius * 2f * pulse);
                }
            }

            _digCooldownTimer -= Time.deltaTime;
            bool triggerHeld = mouse != null && mouse.leftButton.isPressed && _cursorLocked;
            if (triggerHeld && _digCooldownTimer <= 0f)
            {
                TriggerDigBurst();
            }
        }

        /// <summary>
        /// Triggers an excavation strike with the currently equipped tool tier.
        /// Public so PlayMode verification scripts can also invoke strikes directly.
        /// </summary>
        public float TriggerDigBurst()
        {
            var g = GameLoop.Instance;
            if (g == null || g.Everest == null || CameraTransform == null) return 0f;

            UpdateTierStats();
            _digCooldownTimer = _activeTier switch
            {
                1 => 0.22f,
                2 => 0.20f,
                3 => 0.09f,
                4 => 0.46f,
                5 => 0.22f,
                _ => 0.18f
            };
            _recoilPunch = 1f;

            Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
            if (!g.Everest.RaycastMountain(ray, CurrentDigRange, out Vector3 hitPoint))
                return 0f;

            float carved = g.Everest.DigInSphere(hitPoint, CurrentDigRadius, CurrentDigDepth, _activeTier);

            if (carved > 0f && _activeTier == 4 && TntBlastSphere != null)
            {
                TntBlastSphere.position = hitPoint;
                TntBlastSphere.localScale = Vector3.one * 1.5f;
                TntBlastSphere.gameObject.SetActive(true);
                _blastFlashTimer = 0.28f;
            }
            else if (carved > 0f && _activeTier == 6 && OrbitalLaserBeam != null)
            {
                OrbitalLaserBeam.SetPosition(0, hitPoint + Vector3.up * 135f);
                OrbitalLaserBeam.SetPosition(1, hitPoint);
                OrbitalLaserBeam.startWidth = 4.5f;
                OrbitalLaserBeam.endWidth = 7.0f;
                OrbitalLaserBeam.enabled = true;
                _beamFlashTimer = 0.45f;
            }

            return carved;
        }

        private void AnimateToolRig()
        {
            if (ToolRigPivot == null) return;

            _recoilPunch = Mathf.MoveTowards(_recoilPunch, 0f, Time.deltaTime * 6.5f);
            _toolPopScale = Mathf.MoveTowards(_toolPopScale, 1f, Time.deltaTime * 3.5f);

            float bobY = Mathf.Sin(_stepBobTimer) * 0.015f;
            float bobX = Mathf.Cos(_stepBobTimer * 0.5f) * 0.012f;

            // Jackhammer vibrates, Spoon/Shovel/Dozer lunge forward, TNT/Laser kick back
            float thrustZ = _activeTier == 3
                ? Mathf.Sin(Time.time * 55f) * _recoilPunch * 0.05f
                : (_activeTier <= 2 || _activeTier == 5 ? _recoilPunch * 0.16f : -_recoilPunch * 0.08f);
            float kickPitch = _activeTier <= 2 ? _recoilPunch * 16f : -_recoilPunch * 9f;

            ToolRigPivot.localPosition = _rigBaseLocalPos + new Vector3(bobX, bobY, thrustZ);
            ToolRigPivot.localRotation = Quaternion.Euler(-4f + kickPitch, -8f, 0f);
            ToolRigPivot.localScale = Vector3.one * _toolPopScale;
        }
    }
}
