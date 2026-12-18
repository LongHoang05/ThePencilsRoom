using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom
{
    public enum HandHoldPosture
    {
        Empty = 0,
        HoldingSmall = 1,   // Pencil, ferrule kit, small parts
        HoldingBlock = 2,   // Cedar wood slat, powder scoop
        CarryingTray = 3    // Ceramic lead baking tray
    }

    public enum HandActionAnimType
    {
        None = 0,
        ReachGrab = 1,
        PlaceItem = 2,
        TossDrop = 3,
        PressInteract = 4,
        ScoopAction = 5
    }

    /// <summary>
    /// Procedural first-person hand inertia, breathing, posture blending & interactive action animations on ArmsHolder:
    /// - Mouse Sway (positional lag + rotational tilt/bank)
    /// - Idle Breathing Bob + Walk / Sprint Bob
    /// - Contextual Hold Postures (Empty / Small Pencil / Wood Block / Ceramic Tray) + Inspect Close-Up + Hover Anticipation
    /// - One-shot tactile Action Animations: ReachGrab, PlaceItem, TossDrop, PressInteract, ScoopAction
    /// </summary>
    public class FPSHandSway : MonoBehaviour
    {
        [Header("Mouse Sway (Quán tính lia chuột)")]
        public bool EnableMouseSway = true;
        [Tooltip("Biên độ dịch chuyển tay ngược chiều lia chuột.")]
        public float SwayPositionAmount = 0.018f;
        [Tooltip("Giới hạn dịch chuyển tối đa của tay.")]
        public float MaxSwayPosition = 0.045f;
        [Tooltip("Góc nghiêng (Pitch/Yaw) khi lia chuột (độ).")]
        public float SwayRotationAmount = 2.6f;
        [Tooltip("Góc lật cổ tay (Roll) khi xoay ngang (độ).")]
        public float SwayTiltAmount = 3.2f;
        [Tooltip("Độ mượt khi tay bắt kịp chuột (càng lớn càng bám sát).")]
        public float SwaySmoothness = 9.5f;

        [Header("Idle Breathing (Nhịp thở đứng yên)")]
        public bool EnableIdleBob = true;
        public float IdleBobSpeed = 1.65f;
        public float IdleBobAmountX = 0.0025f;
        public float IdleBobAmountY = 0.0045f;

        [Header("Movement Bob (Nhún tay khi di chuyển)")]
        public bool EnableWalkBob = true;
        public float WalkBobSpeed = 8.8f;
        public float WalkBobAmountX = 0.010f;
        public float WalkBobAmountY = 0.012f;
        public float SprintBobMultiplier = 1.45f;
        public float BobBlendSmoothness = 8.0f;

        [Header("References (Tự tìm nếu để trống)")]
        public CharacterController PlayerCharacterController;

        private Vector3 _baseLocalPos;
        private Quaternion _baseLocalRot;
        private Vector3 _currentSwayPos;
        private Quaternion _currentSwayRot = Quaternion.identity;
        private float _bobTimer;
        private float _moveBlend;
        private bool _initialized;

        // Contextual continuous arm posture
        private HandHoldPosture _holdPosture = HandHoldPosture.Empty;
        private bool _isInspecting;
        private bool _hoverGrabbable;
        private bool _hoverButton;
        private Vector3 _posturePos;
        private Quaternion _postureRot = Quaternion.identity;

        // One-shot procedural action animation state
        private HandActionAnimType _activeAnim = HandActionAnimType.None;
        private float _animTimer;
        private float _animDuration = 0.30f;

        public bool IsPlayingActionAnim => _activeAnim != HandActionAnimType.None;
        public HandActionAnimType ActiveActionAnim => _activeAnim;
        public event System.Action OnAfterArmsUpdated;

        private void Awake()
        {
            CaptureBasePose();
            if (PlayerCharacterController == null)
                PlayerCharacterController = GetComponentInParent<CharacterController>();
        }

        public void CaptureBasePose()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
            _initialized = true;
        }

        public void SetHoldPosture(HandHoldPosture posture) => _holdPosture = posture;

        public void SetInspecting(bool inspecting) => _isInspecting = inspecting;

        public void SetHoverAnticipation(bool nearGrabbable, bool nearButton)
        {
            _hoverGrabbable = nearGrabbable;
            _hoverButton = nearButton;
        }

        public void PlayActionAnim(HandActionAnimType anim)
        {
            _activeAnim = anim;
            _animTimer = 0f;
            _animDuration = anim switch
            {
                HandActionAnimType.ReachGrab => 0.34f,
                HandActionAnimType.PlaceItem => 0.32f,
                HandActionAnimType.TossDrop => 0.28f,
                HandActionAnimType.PressInteract => 0.26f,
                HandActionAnimType.ScoopAction => 0.42f,
                _ => 0.25f
            };
        }

        private void LateUpdate()
        {
            if (!_initialized) CaptureBasePose();
            float dt = Time.deltaTime;
            if (dt <= 0.00001f) return;

            // 1. Mouse Sway (New Input System — damped during inspect so object stays steady!)
            Vector3 targetSwayPos = Vector3.zero;
            Quaternion targetSwayRot = Quaternion.identity;

            if (EnableMouseSway && !_isInspecting && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
            {
                Vector2 lookDelta = Mouse.current.delta.ReadValue() * 0.08f;
                float moveX = Mathf.Clamp(-lookDelta.x * SwayPositionAmount, -MaxSwayPosition, MaxSwayPosition);
                float moveY = Mathf.Clamp(-lookDelta.y * SwayPositionAmount, -MaxSwayPosition, MaxSwayPosition);
                targetSwayPos = new Vector3(moveX, moveY, 0f);

                float rotX = Mathf.Clamp(lookDelta.y * SwayRotationAmount, -7f, 7f);
                float rotY = Mathf.Clamp(-lookDelta.x * SwayRotationAmount, -8f, 8f);
                float rotZ = Mathf.Clamp(-lookDelta.x * SwayTiltAmount, -9f, 9f);
                targetSwayRot = Quaternion.Euler(rotX, rotY, rotZ);
            }

            float swayLerp = 1f - Mathf.Exp(-Mathf.Max(0.5f, SwaySmoothness) * dt);
            _currentSwayPos = Vector3.Lerp(_currentSwayPos, targetSwayPos, swayLerp);
            _currentSwayRot = Quaternion.Slerp(_currentSwayRot, targetSwayRot, swayLerp);

            // 2. Movement speed detection
            float horizontalSpeed = 0f;
            bool isSprinting = false;
            if (PlayerCharacterController != null && PlayerCharacterController.isGrounded)
            {
                Vector3 vel = PlayerCharacterController.velocity;
                vel.y = 0f;
                horizontalSpeed = vel.magnitude;
                isSprinting = horizontalSpeed > 5.0f;
            }
            else if (Keyboard.current != null)
            {
                bool moving = Keyboard.current.wKey.isPressed || Keyboard.current.sKey.isPressed
                           || Keyboard.current.aKey.isPressed || Keyboard.current.dKey.isPressed;
                horizontalSpeed = moving ? 4.0f : 0f;
                isSprinting = moving && Keyboard.current.leftShiftKey.isPressed;
            }

            float targetMoveBlend = EnableWalkBob && !_isInspecting ? Mathf.Clamp01(horizontalSpeed / 3.8f) : 0f;
            _moveBlend = Mathf.Lerp(_moveBlend, targetMoveBlend, 1f - Mathf.Exp(-BobBlendSmoothness * dt));

            // 3. Idle Breathing + Walk Bob offset
            Vector3 bobOffset = Vector3.zero;
            if (EnableIdleBob)
            {
                float tIdle = Time.time * IdleBobSpeed;
                float idleScale = _isInspecting ? 0.35f : (1f - _moveBlend * 0.6f);
                bobOffset.x += Mathf.Cos(tIdle * 0.5f) * IdleBobAmountX * idleScale;
                bobOffset.y += Mathf.Sin(tIdle) * IdleBobAmountY * idleScale;
            }

            if (EnableWalkBob && _moveBlend > 0.01f)
            {
                float mult = isSprinting ? SprintBobMultiplier : 1f;
                _bobTimer += dt * WalkBobSpeed * mult;
                bobOffset.x += Mathf.Cos(_bobTimer * 0.5f) * WalkBobAmountX * mult * _moveBlend;
                bobOffset.y += Mathf.Abs(Mathf.Sin(_bobTimer)) * -WalkBobAmountY * mult * _moveBlend;
            }

            // 4. Contextual Hold Posture + Inspect Close-up + Hover Anticipation
            Vector3 targetPosturePos = Vector3.zero;
            Quaternion targetPostureRot = Quaternion.identity;

            if (_isInspecting && _holdPosture != HandHoldPosture.Empty)
            {
                // Raise hand smoothly toward center-front so player can inspect the held item closely!
                targetPosturePos = new Vector3(-0.17f, 0.12f, 0.02f);
                targetPostureRot = Quaternion.Euler(-12f, -24f, 14f);
            }
            else
            {
                switch (_holdPosture)
                {
                    case HandHoldPosture.HoldingSmall:
                        // Natural thumb-up handshake angle so curled fingers & thumb visibly hug the pencil!
                        targetPosturePos = new Vector3(-0.052f, 0.052f, 0.058f);
                        targetPostureRot = Quaternion.Euler(0f, -16f, -22f);
                        break;
                    case HandHoldPosture.HoldingBlock:
                        // Upright handshake grip so all 4 gloved fingers wrap cleanly around the cedar wood block!
                        targetPosturePos = new Vector3(-0.048f, 0.048f, 0.055f);
                        targetPostureRot = Quaternion.Euler(4f, -14f, -26f);
                        break;
                    case HandHoldPosture.CarryingTray:
                        // Center BOTH Left_Arm & Right_Arm symmetrically around screen center (level, zero uneven tilt!)
                        targetPosturePos = new Vector3(-0.025f, 0.012f, 0.055f);
                        targetPostureRot = Quaternion.Euler(4f, 0f, 0f);
                        break;
                    case HandHoldPosture.Empty:
                        if (_hoverButton)
                        {
                            // Ready to press button / flip switch!
                            targetPosturePos = new Vector3(-0.02f, 0.038f, 0.055f);
                            targetPostureRot = Quaternion.Euler(-6f, -8f, 0f);
                        }
                        else if (_hoverGrabbable)
                        {
                            // Subtle reach anticipation when aiming at a pickup!
                            targetPosturePos = new Vector3(-0.015f, 0.026f, 0.042f);
                            targetPostureRot = Quaternion.Euler(-5f, -5f, -6f);
                        }
                        break;
                }
            }

            float postureLerp = 1f - Mathf.Exp(-10.5f * dt);
            _posturePos = Vector3.Lerp(_posturePos, targetPosturePos, postureLerp);
            _postureRot = Quaternion.Slerp(_postureRot, targetPostureRot, postureLerp);

            // 5. One-shot Tactile Action Animations (Grab / Place / Toss / Press / Scoop)
            Vector3 animPos = Vector3.zero;
            Quaternion animRot = Quaternion.identity;

            if (_activeAnim != HandActionAnimType.None)
            {
                _animTimer += dt;
                float u = Mathf.Clamp01(_animTimer / Mathf.Max(0.05f, _animDuration));
                EvaluateActionAnim(_activeAnim, u, out animPos, out animRot);
                if (u >= 1f)
                    _activeAnim = HandActionAnimType.None;
            }

            // Apply combined procedural transform cleanly!
            transform.localPosition = _baseLocalPos + _posturePos + _currentSwayPos + bobOffset + animPos;
            transform.localRotation = _baseLocalRot * _postureRot * _currentSwayRot * animRot;
            OnAfterArmsUpdated?.Invoke();
        }

        private static void EvaluateActionAnim(HandActionAnimType anim, float u, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero;
            rot = Quaternion.identity;

            switch (anim)
            {
                case HandActionAnimType.ReachGrab:
                {
                    // Quick reach forward (0..0.38), tactile weighted pull-back & settle (0.38..1.0)
                    float reach = u < 0.38f
                        ? Mathf.Sin((u / 0.38f) * Mathf.PI * 0.5f)
                        : Mathf.Cos(((u - 0.38f) / 0.62f) * Mathf.PI * 0.5f);
                    float recoil = u > 0.38f ? Mathf.Sin(((u - 0.38f) / 0.62f) * Mathf.PI) * -0.022f : 0f;
                    pos = new Vector3(-0.03f * reach, -0.015f * reach + recoil * 0.5f, 0.135f * reach + recoil);
                    rot = Quaternion.Euler(10f * reach, -8f * reach, -12f * reach);
                    break;
                }
                case HandActionAnimType.PlaceItem:
                {
                    // Smooth forward-down placement arc (0..0.45), crisp open-hand release & retract (0.45..1.0)
                    float arc = Mathf.Sin(u * Mathf.PI);
                    float dip = Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI);
                    pos = new Vector3(-0.025f * arc, -0.055f * dip, 0.125f * arc);
                    rot = Quaternion.Euler(20f * dip, -5f * arc, -6f * arc);
                    break;
                }
                case HandActionAnimType.TossDrop:
                {
                    // Snappy forward wrist flick
                    float thrust = Mathf.Sin(u * Mathf.PI);
                    float flick = Mathf.Sin(u * Mathf.PI * 1.5f);
                    pos = new Vector3(0f, 0.025f * thrust, 0.11f * thrust);
                    rot = Quaternion.Euler(-14f * flick, 0f, -10f * thrust);
                    break;
                }
                case HandActionAnimType.PressInteract:
                {
                    // Decisive index-finger poke/push forward & crisp return
                    float poke = u < 0.35f
                        ? Mathf.SmoothStep(0f, 1f, u / 0.35f)
                        : Mathf.SmoothStep(1f, 0f, (u - 0.35f) / 0.65f);
                    pos = new Vector3(-0.02f * poke, 0.022f * poke, 0.145f * poke);
                    rot = Quaternion.Euler(-6f * poke, -4f * poke, 0f);
                    break;
                }
                case HandActionAnimType.ScoopAction:
                {
                    // Realistic downward scoop sweep -> upward lift
                    float fwd = Mathf.Sin(u * Mathf.PI);
                    float vert = -Mathf.Sin(u * Mathf.PI * 2f) * 0.048f; // dips down first half, lifts up second half!
                    float roll = Mathf.Sin(u * Mathf.PI * 2f) * 24f;
                    pos = new Vector3(-0.02f * fwd, vert, 0.12f * fwd);
                    rot = Quaternion.Euler(16f * fwd, -6f * fwd, roll);
                    break;
                }
            }
        }
    }
}
