using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom
{
    /// <summary>
    /// Procedural first-person hand inertia &amp; breathing attached to ArmsHolder:
    /// - Mouse Sway (positional lag + subtle rotational tilt/bank when looking around)
    /// - Idle Breathing Bob (gentle figure-8 breathing when standing still)
    /// - Walk / Sprint Bob (rhythmic hand bob synced with player movement)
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

        private void Awake()
        {
            CaptureBasePose();
            if (PlayerCharacterController == null)
                PlayerCharacterController = GetComponentInParent<CharacterController>();
        }

        /// <summary>
        /// Ghi nhớ vị trí &amp; góc xoay gốc của ArmsHolder làm tâm dao động.
        /// </summary>
        public void CaptureBasePose()
        {
            _baseLocalPos = transform.localPosition;
            _baseLocalRot = transform.localRotation;
            _initialized = true;
        }

        private void LateUpdate()
        {
            if (!_initialized) CaptureBasePose();
            float dt = Time.deltaTime;
            if (dt <= 0.00001f) return;

            // 1. Mouse Sway (New Input System)
            Vector3 targetSwayPos = Vector3.zero;
            Quaternion targetSwayRot = Quaternion.identity;

            if (EnableMouseSway && Cursor.lockState == CursorLockMode.Locked && Mouse.current != null)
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

            float targetMoveBlend = EnableWalkBob ? Mathf.Clamp01(horizontalSpeed / 3.8f) : 0f;
            _moveBlend = Mathf.Lerp(_moveBlend, targetMoveBlend, 1f - Mathf.Exp(-BobBlendSmoothness * dt));

            // 3. Idle Breathing + Walk Bob offset
            Vector3 bobOffset = Vector3.zero;
            if (EnableIdleBob)
            {
                float tIdle = Time.time * IdleBobSpeed;
                bobOffset.x += Mathf.Cos(tIdle * 0.5f) * IdleBobAmountX * (1f - _moveBlend * 0.6f);
                bobOffset.y += Mathf.Sin(tIdle) * IdleBobAmountY * (1f - _moveBlend * 0.6f);
            }

            if (EnableWalkBob && _moveBlend > 0.01f)
            {
                float mult = isSprinting ? SprintBobMultiplier : 1f;
                _bobTimer += dt * WalkBobSpeed * mult;
                bobOffset.x += Mathf.Cos(_bobTimer * 0.5f) * WalkBobAmountX * mult * _moveBlend;
                bobOffset.y += Mathf.Abs(Mathf.Sin(_bobTimer)) * -WalkBobAmountY * mult * _moveBlend;
            }

            // Apply final procedural transform
            transform.localPosition = _baseLocalPos + _currentSwayPos + bobOffset;
            transform.localRotation = _baseLocalRot * _currentSwayRot;
        }
    }
}
