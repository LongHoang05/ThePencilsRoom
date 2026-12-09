using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom
{
    /// <summary>
    /// Mechanical Bench Vise controller attached to Vise_Base (SM_Station1_BenchVise.fbx):
    /// - Rotates Vise_Handle around ScrewSpinAxis while translating Vise_MovingJaw proportionally (ThreadPitch)
    /// - Strictly clamps jaw travel between MinJawOffset (clamped) and MaxJawOffset (open) so it never clips Vise_Base or detaches
    /// - Provides Workpiece_Socket between the two jaws and HandleGripAnchor for the FPS Right Arm (GripHandle pose)
    /// - Exposes IsClamped property and OnClampStateChanged event for Station1_WoodworkingManager
    /// </summary>
    public class BenchViseController : MonoBehaviour
    {
        [Header("Vise Hierarchy (3-Tier Rig)")]
        public Transform ViseBase;
        public Transform ViseMovingJaw;
        public Transform ViseHandle;

        [Header("Sockets & Anchors")]
        [Tooltip("Điểm neo phôi gỗ nằm giữa hai má kẹp.")]
        public Transform WorkpieceSocket;
        [Tooltip("Điểm bám cho tay phải khi đang vặn tay quay ê-tô.")]
        public Transform HandleGripAnchor;
        [Tooltip("Điểm đặt tay trái giữ cố định thanh gỗ trong lúc tay phải vặn ê-tô.")]
        public Transform WoodSteadyAnchor;

        [Header("Mechanical Axes & Travel (Local Space)")]
        [Tooltip("Trục cục bộ mà Vise_Handle xoay quanh (trục vít).")]
        public Vector3 HandleSpinAxis = Vector3.forward;
        [Tooltip("Trục cục bộ mà Vise_MovingJaw tịnh tiến dọc theo rãnh trượt.")]
        public Vector3 JawSlideAxis = Vector3.forward;
        [Tooltip("Quãng đường tịnh tiến của ngàm (m) ứng với mỗi vòng xoay 360° của tay quay.")]
        public float ThreadPitch = 0.018f;
        [Tooltip("Vị trí ngàm khi siết chặt hoàn toàn (tính từ vị trí gốc ban đầu của MovingJaw).")]
        public float MinJawOffset = 0.0f;
        [Tooltip("Vị trí ngàm khi mở rộng tối đa (tính từ vị trí gốc ban đầu của MovingJaw).")]
        public float MaxJawOffset = 0.095f;
        [Tooltip("Ngưỡng độ siết (0..1, 1 = siết chặt) để xác nhận IsClamped = true.")]
        [Range(0.75f, 0.99f)]
        public float ClampThreshold01 = 0.88f;

        [Header("Interaction Tuning")]
        [Tooltip("Tốc độ xoay tay quay (độ/giây) khi người chơi kéo chuột hoặc giữ phím vặn.")]
        public float DragTurnSensitivity = 2.4f;
        public float KeyTurnSpeedDegPerSec = 260f;

        public float CurrentJawOffset { get; private set; }
        public float CurrentHandleAngle { get; private set; }
        public float ClampProgress01 => MaxJawOffset > MinJawOffset
            ? 1f - Mathf.Clamp01((CurrentJawOffset - MinJawOffset) / (MaxJawOffset - MinJawOffset))
            : 1f;

        public bool IsClamped { get; private set; }
        public bool IsTurningHandle { get; private set; }

        public event Action<bool> OnClampStateChanged;
        public event Action<float> OnClampProgressChanged;

        private Vector3 _jawInitialLocalPos;
        private Quaternion _handleInitialLocalRot;
        private bool _initialized;
        private HandPoseController _grippingHand;
        private float _lastAudioAngle;
        private Coroutine _autoOpenRoutine;

        private void Awake()
        {
            AutoResolveHierarchy();
            InitializeMechanicalState();
        }

        public void AutoResolveHierarchy()
        {
            if (ViseBase == null)
            {
                ViseBase = FindChildContains(transform, "Vise_Base") ?? transform;
            }
            if (ViseMovingJaw == null)
            {
                ViseMovingJaw = FindChildContains(transform, "Vise_MovingJaw")
                    ?? FindChildContains(transform, "MovingJaw");
            }
            if (ViseHandle == null)
            {
                ViseHandle = FindChildContains(transform, "Vise_Handle")
                    ?? FindChildContains(transform, "Handle");
            }

            if (WorkpieceSocket == null)
            {
                var existing = FindChildContains(transform, "Workpiece_Socket");
                if (existing != null)
                {
                    WorkpieceSocket = existing;
                }
                else
                {
                    var sock = new GameObject("Workpiece_Socket").transform;
                    sock.SetParent(ViseBase != null ? ViseBase : transform, false);
                    sock.localPosition = new Vector3(0f, 0.14f, 0f);
                    WorkpieceSocket = sock;
                }
            }

            if (HandleGripAnchor == null && ViseHandle != null)
            {
                var existing = FindChildContains(ViseHandle, "HandleGripAnchor");
                if (existing != null)
                {
                    HandleGripAnchor = existing;
                }
                else
                {
                    var grip = new GameObject("HandleGripAnchor").transform;
                    grip.SetParent(ViseHandle, false);
                    grip.localPosition = new Vector3(0.06f, 0f, 0.04f);
                    HandleGripAnchor = grip;
                }
            }
        }

        private void InitializeMechanicalState()
        {
            if (_initialized) return;
            if (ViseMovingJaw != null) _jawInitialLocalPos = ViseMovingJaw.localPosition;
            if (ViseHandle != null) _handleInitialLocalRot = ViseHandle.localRotation;

            // Start open so player must clamp the wood billet
            CurrentJawOffset = MaxJawOffset;
            ApplyJawAndHandleTransform();
            EvaluateClampState(forceEvent: false);
            _initialized = true;
        }

        /// <summary>
        /// Bắt đầu vặn tay quay ê-tô: gắn tay phải vào HandleGripAnchor với pose GripHandle.
        /// </summary>
        public void BeginTurnHandle(HandPoseController rightHand)
        {
            if (!_initialized) InitializeMechanicalState();
            IsTurningHandle = true;
            _grippingHand = rightHand;

            if (_grippingHand != null && HandleGripAnchor != null)
            {
                _grippingHand.AttachToWorldAnchor(HandleGripAnchor, HandPoseType.GripHandle);
            }
            else if (_grippingHand != null)
            {
                _grippingHand.SetPose(HandPoseType.GripHandle, 0.12f);
            }
        }

        /// <summary>
        /// Kết thúc vặn tay quay: trả tay phải về ArmsHolder với pose Relaxed.
        /// </summary>
        public void EndTurnHandle()
        {
            if (!IsTurningHandle) return;
            IsTurningHandle = false;
            if (_grippingHand != null)
            {
                _grippingHand.ReleaseFromWorldAnchor(HandPoseType.Relaxed);
                _grippingHand = null;
            }
        }

        /// <summary>
        /// Xoay tay quay một góc deltaDegrees (+ = siết chặt, - = nới lỏng) và tịnh tiến ngàm tỷ lệ thuận theo ThreadPitch.
        /// </summary>
        public void TurnHandleByDegrees(float deltaDegrees)
        {
            if (!_initialized) InitializeMechanicalState();
            if (Mathf.Abs(deltaDegrees) < 0.001f) return;

            float deltaOffset = -(deltaDegrees / 360f) * ThreadPitch;
            float clampedOffset = Mathf.Clamp(CurrentJawOffset + deltaOffset, MinJawOffset, MaxJawOffset);
            float actualOffsetDelta = clampedOffset - CurrentJawOffset;

            if (Mathf.Abs(actualOffsetDelta) < 0.00001f) return;

            CurrentJawOffset = clampedOffset;
            float actualAngleDelta = -(actualOffsetDelta / Mathf.Max(0.0001f, ThreadPitch)) * 360f;
            CurrentHandleAngle += actualAngleDelta;

            ApplyJawAndHandleTransform();
            EvaluateClampState(forceEvent: false);

            if (Mathf.Abs(CurrentHandleAngle - _lastAudioAngle) >= 42f)
            {
                _lastAudioAngle = CurrentHandleAngle;
                PencilRoomAudio.Instance?.PlayScrollTick(0.45f);
            }
        }

        /// <summary>
        /// Đặt trực tiếp độ siết (0 = mở rộng hoàn toàn, 1 = siết chặt hoàn toàn).
        /// </summary>
        public void SetClampProgress01(float progress01)
        {
            if (!_initialized) InitializeMechanicalState();
            float clamped = Mathf.Clamp01(progress01);
            float targetOffset = Mathf.Lerp(MaxJawOffset, MinJawOffset, clamped);
            float deltaOffset = targetOffset - CurrentJawOffset;
            CurrentJawOffset = targetOffset;
            CurrentHandleAngle -= (deltaOffset / Mathf.Max(0.0001f, ThreadPitch)) * 360f;
            ApplyJawAndHandleTransform();
            EvaluateClampState(forceEvent: false);
        }

        /// <summary>
        /// Tự động xoay tay quay ngược chiều và lùi ngàm kẹp mở ra mượt mà sau khi đục rãnh xong.
        /// </summary>
        public void AnimateOpen(float duration = 0.85f)
        {
            if (!_initialized) InitializeMechanicalState();
            if (_autoOpenRoutine != null) StopCoroutine(_autoOpenRoutine);
            if (!isActiveAndEnabled)
            {
                SetClampProgress01(0f);
                return;
            }
            _autoOpenRoutine = StartCoroutine(CoAnimateOpen(Mathf.Max(0.15f, duration)));
        }

        private System.Collections.IEnumerator CoAnimateOpen(float duration)
        {
            float startP = ClampProgress01;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                SetClampProgress01(Mathf.Lerp(startP, 0f, t));
                if (Mathf.Abs(CurrentHandleAngle - _lastAudioAngle) >= 55f)
                {
                    _lastAudioAngle = CurrentHandleAngle;
                    PencilRoomAudio.Instance?.PlayScrollTick(0.38f);
                }
                yield return null;
            }
            SetClampProgress01(0f);
            _autoOpenRoutine = null;
        }

        /// <summary>
        /// Cập nhật vặn tay quay trực tiếp từ chuột/bàn phím (New Input System) khi đang giữ tay quay.
        /// </summary>
        public void TickManualTurnInput(float dt)
        {
            if (!IsTurningHandle) return;
            float deltaDeg = 0f;

            if (Mouse.current != null && Mouse.current.leftButton.isPressed)
            {
                Vector2 md = Mouse.current.delta.ReadValue();
                deltaDeg += (md.x - md.y * 0.45f) * DragTurnSensitivity;
                float scrollY = Mouse.current.scroll.ReadValue().y;
                if (Mathf.Abs(scrollY) > 0.01f)
                    deltaDeg += Mathf.Sign(scrollY) * 32f;
            }
            if (Keyboard.current != null)
            {
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                    deltaDeg += KeyTurnSpeedDegPerSec * dt;
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                    deltaDeg -= KeyTurnSpeedDegPerSec * dt;
            }

            if (Mathf.Abs(deltaDeg) > 0.01f)
                TurnHandleByDegrees(deltaDeg);
        }

        private void ApplyJawAndHandleTransform()
        {
            Vector3 slideDir = JawSlideAxis.sqrMagnitude > 0.0001f ? JawSlideAxis.normalized : Vector3.forward;
            Vector3 spinDir = HandleSpinAxis.sqrMagnitude > 0.0001f ? HandleSpinAxis.normalized : Vector3.forward;

            if (ViseMovingJaw != null)
                ViseMovingJaw.localPosition = _jawInitialLocalPos + slideDir * CurrentJawOffset;

            if (ViseHandle != null)
                ViseHandle.localRotation = _handleInitialLocalRot * Quaternion.AngleAxis(CurrentHandleAngle, spinDir);
        }

        private void EvaluateClampState(bool forceEvent)
        {
            float progress = ClampProgress01;
            bool nowClamped = progress >= ClampThreshold01;
            OnClampProgressChanged?.Invoke(progress);

            if (nowClamped != IsClamped || forceEvent)
            {
                IsClamped = nowClamped;
                OnClampStateChanged?.Invoke(IsClamped);
                if (IsClamped)
                    PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
            }
        }

        private static Transform FindChildContains(Transform root, string token)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                if (t.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;
            }
            return null;
        }
    }
}
