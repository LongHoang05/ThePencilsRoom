using UnityEngine;
using UnityEngine.Events;

namespace ThePencilRoom
{
    /// <summary>
    /// Procedural physics-driven animation &amp; state controller for the Service Hatch (SM_Station7_ServiceHatch.glb):
    /// - RingBell(): Pulls Hatch_BellRope down 2-3cm with elastic rebound + additive damped harmonic swing on
    ///   Hatch_BellClapper (18-25 deg) and Hatch_Bell (5-8 deg) + rope gravity counter-rotation &amp; RopeSpringChain impulse.
    /// - OpenShutter() / CloseShutter() / ToggleShutter(): Heavy metallic SmoothDamp slide with scrape &amp; thud SFX.
    /// - Exposes IsOpen, IsMoving, OnBellRung, OnShutterOpened, OnShutterClosed for gameplay integration.
    /// </summary>
    public class ServiceHatchController : MonoBehaviour
    {
        [Header("Hierarchy References")]
        [SerializeField] private Transform hatchFrame;
        [SerializeField] private Transform hatchShutterDoor;
        [SerializeField] private Transform hatchBell;
        [SerializeField] private Transform hatchBellClapper;
        [SerializeField] private Transform hatchBellRope;
        [SerializeField] private RopeSpringChain ropeSpringChain;

        [Header("Shutter Door Motion (Cửa sập thép)")]
        [Tooltip("Trục trượt cục bộ của Hatch_ShutterDoor (mặc định +Y trượt lên).")]
        [SerializeField] private Vector3 slideAxis = Vector3.up;
        [Tooltip("Khoảng cách trượt mở tối đa (m).")]
        [SerializeField] private float openDistance = 0.44f;
        [Tooltip("Thời gian tăng/giảm tốc SmoothDamp tạo cảm giác cửa sắt nặng.")]
        [SerializeField] private float shutterSmoothTime = 0.24f;
        [Tooltip("Vận tốc trượt tối đa (m/s).")]
        [SerializeField] private float shutterMaxSpeed = 1.65f;

        [Header("Bell &amp; Clapper Oscillation (Chuông đồng &amp; Quả lắc)")]
        [Tooltip("Trục xoay ngang cục bộ của chuông và quả lắc.")]
        [SerializeField] private Vector3 swingAxis = Vector3.right;
        [Tooltip("Xung lực văng góc cho quả lắc mỗi lần giật dây (tạo biên độ ~18-25 độ).")]
        [SerializeField] private float clapperImpulseDegPerSec = 260f;
        [SerializeField] private float clapperMaxAngleDeg = 26f;
        [SerializeField] private float clapperSpringStiffness = 115f;
        [SerializeField] private float clapperSpringDamping = 3.2f;

        [Tooltip("Xung lực văng góc cho vỏ chuông đồng mỗi lần giật dây (tạo biên độ ~5-8 độ).")]
        [SerializeField] private float bellImpulseDegPerSec = 78f;
        [SerializeField] private float bellMaxAngleDeg = 9f;
        [SerializeField] private float bellSpringStiffness = 92f;
        [SerializeField] private float bellSpringDamping = 2.8f;

        [Header("Bell Rope Pull (Giật dây chuông)")]
        [Tooltip("Khoảng tụt dây xuống dưới khi giật (m, mặc định 2.5 cm).")]
        [SerializeField] private float ropePullDistance = 0.025f;
        [Tooltip("Thời gian kéo tụt dây xuống (giây).")]
        [SerializeField] private float ropePullDuration = 0.12f;
        [Tooltip("Hệ số xoay bù ngược để dây rủ mềm theo trọng lực khi chuông lắc.")]
        [SerializeField, Range(0f, 1.2f)] private float ropeGravityCounterFactor = 0.72f;

        [Header("Audio Clips (Tùy chọn — tự fallback sang PencilRoomAudio nếu trống)")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip bellAudioClip;
        [SerializeField] private AudioClip shutterSlideClip;
        [SerializeField] private AudioClip shutterThudClip;

        [Header("Gameplay Events")]
        public UnityEvent OnBellRung;
        public UnityEvent OnShutterOpened;
        public UnityEvent OnShutterClosed;

        public bool IsOpen { get; private set; }
        public bool IsMoving { get; private set; }

        // Cached rest transforms
        private Vector3 _shutterRestLocalPos;
        private Quaternion _bellRestLocalRot;
        private Quaternion _clapperRestLocalRot;
        private Vector3 _ropeRestLocalPos;
        private Quaternion _ropeRestLocalRot;
        private bool _initialized;

        // Shutter SmoothDamp state
        private float _shutterCurrentOffset;
        private float _shutterTargetOffset;
        private float _shutterVelocity;

        // Bell & Clapper damped harmonic oscillator state (additive impulses!)
        private float _bellAngleDeg;
        private float _bellAngVel;
        private float _clapperAngleDeg;
        private float _clapperAngVel;
        private float _swingDirectionSign = 1f;

        // Rope pull spring state
        private float _ropePullTimer = -1f;
        private float _ropeCurrentDrop;
        private float _ropeDropVel;

        private void Awake()
        {
            AutoResolveHierarchy();
            CaptureRestTransforms();
        }

        [ContextMenu("Tự Động Nhận Diện Cấu Trúc Cửa (Auto Resolve Hierarchy)")]
        public void AutoResolveHierarchy()
        {
            if (hatchFrame == null)
                hatchFrame = FindChildContains(transform, "Hatch_Frame") ?? transform;
            if (hatchShutterDoor == null)
                hatchShutterDoor = FindChildContains(transform, "Hatch_ShutterDoor");
            if (hatchBell == null)
                hatchBell = FindChildContains(transform, "Hatch_Bell");
            if (hatchBellClapper == null)
                hatchBellClapper = FindChildContains(transform, "Hatch_BellClapper");
            if (hatchBellRope == null)
                hatchBellRope = FindChildContains(transform, "Hatch_BellRope");
            if (ropeSpringChain == null && hatchBellRope != null)
                ropeSpringChain = hatchBellRope.GetComponent<RopeSpringChain>();
        }

        private void CaptureRestTransforms()
        {
            if (_initialized) return;
            if (hatchShutterDoor != null) _shutterRestLocalPos = hatchShutterDoor.localPosition;
            if (hatchBell != null) _bellRestLocalRot = hatchBell.localRotation;
            if (hatchBellClapper != null) _clapperRestLocalRot = hatchBellClapper.localRotation;
            if (hatchBellRope != null)
            {
                _ropeRestLocalPos = hatchBellRope.localPosition;
                _ropeRestLocalRot = hatchBellRope.localRotation;
            }
            _initialized = true;
        }

        // =========================================================================
        // PUBLIC API: RING BELL &amp; SHUTTER DOOR CONTROLS
        // =========================================================================

        /// <summary>
        /// Giật dây rung chuông: cộng dồn xung lực dao động tắt dần (không reset cứng về 0) và phát tiếng chuông.
        /// </summary>
        [ContextMenu("Test: RingBell()")]
        public void RingBell()
        {
            if (!_initialized) CaptureRestTransforms();

            // Alternate impulse direction slightly if already swinging so consecutive pulls amplify energy naturally!
            if (Mathf.Abs(_clapperAngVel) < 25f)
                _swingDirectionSign = -_swingDirectionSign;
            else
                _swingDirectionSign = Mathf.Sign(_clapperAngVel);

            // Additive angular impulses on Clapper (18-25 deg) &amp; Bell (5-8 deg)
            _clapperAngVel = Mathf.Clamp(_clapperAngVel + _swingDirectionSign * clapperImpulseDegPerSec, -520f, 520f);
            _bellAngVel = Mathf.Clamp(_bellAngVel + _swingDirectionSign * bellImpulseDegPerSec, -180f, 180f);

            // Trigger 0.12s downward rope pull + spring chain impulse
            _ropePullTimer = 0f;
            if (ropeSpringChain != null)
                ropeSpringChain.AddImpulse(Vector3.down * 1.4f + transform.right * (_swingDirectionSign * 0.65f));

            PlayBellSound();
            OnBellRung?.Invoke();
        }

        [ContextMenu("Test: OpenShutter()")]
        public void OpenShutter()
        {
            if (!_initialized) CaptureRestTransforms();
            if (IsOpen && !IsMoving) return;
            _shutterTargetOffset = openDistance;
            BeginShutterSlide();
        }

        [ContextMenu("Test: CloseShutter()")]
        public void CloseShutter()
        {
            if (!_initialized) CaptureRestTransforms();
            if (!IsOpen && !IsMoving) return;
            _shutterTargetOffset = 0f;
            BeginShutterSlide();
        }

        [ContextMenu("Test: ToggleShutter()")]
        public void ToggleShutter()
        {
            if (IsOpen || _shutterTargetOffset > openDistance * 0.5f)
                CloseShutter();
            else
                OpenShutter();
        }

        private void BeginShutterSlide()
        {
            bool wasMoving = IsMoving;
            IsMoving = true;
            if (!wasMoving)
                PlayShutterSlideSound();
        }

        private void Update()
        {
            if (!_initialized) return;
            float dt = Mathf.Min(Time.deltaTime, 0.033f);
            if (dt <= 0.00001f) return;

            UpdateShutterMotion(dt);
            UpdateBellAndClapperPhysics(dt);
            UpdateRopePullAndGravityCounter(dt);
        }

        private void UpdateShutterMotion(float dt)
        {
            if (hatchShutterDoor == null || !IsMoving) return;

            _shutterCurrentOffset = Mathf.SmoothDamp(
                _shutterCurrentOffset,
                _shutterTargetOffset,
                ref _shutterVelocity,
                Mathf.Max(0.04f, shutterSmoothTime),
                shutterMaxSpeed,
                dt);

            Vector3 dir = slideAxis.sqrMagnitude > 0.0001f ? slideAxis.normalized : Vector3.up;
            hatchShutterDoor.localPosition = _shutterRestLocalPos + dir * _shutterCurrentOffset;

            if (Mathf.Abs(_shutterCurrentOffset - _shutterTargetOffset) <= 0.0025f)
            {
                _shutterCurrentOffset = _shutterTargetOffset;
                _shutterVelocity = 0f;
                hatchShutterDoor.localPosition = _shutterRestLocalPos + dir * _shutterCurrentOffset;
                IsMoving = false;

                bool nowOpen = _shutterTargetOffset > openDistance * 0.5f;
                IsOpen = nowOpen;
                PlayShutterThudSound();

                if (IsOpen) OnShutterOpened?.Invoke();
                else OnShutterClosed?.Invoke();
            }
        }

        private void UpdateBellAndClapperPhysics(float dt)
        {
            Vector3 axis = swingAxis.sqrMagnitude > 0.0001f ? swingAxis.normalized : Vector3.right;

            // Damped harmonic oscillator for Hatch_BellClapper
            if (Mathf.Abs(_clapperAngleDeg) > 0.01f || Mathf.Abs(_clapperAngVel) > 0.05f)
            {
                float accel = -clapperSpringStiffness * _clapperAngleDeg - clapperSpringDamping * _clapperAngVel;
                _clapperAngVel += accel * dt;
                _clapperAngleDeg += _clapperAngVel * dt;

                // Soft bounce if clapper hits inner bell rim (maxAngle)
                if (Mathf.Abs(_clapperAngleDeg) > clapperMaxAngleDeg)
                {
                    _clapperAngleDeg = Mathf.Sign(_clapperAngleDeg) * clapperMaxAngleDeg;
                    _clapperAngVel = -_clapperAngVel * 0.52f;
                }

                if (hatchBellClapper != null)
                    hatchBellClapper.localRotation = _clapperRestLocalRot * Quaternion.AngleAxis(_clapperAngleDeg, axis);
            }

            // Damped harmonic oscillator for Hatch_Bell (smaller amplitude, synced)
            if (Mathf.Abs(_bellAngleDeg) > 0.01f || Mathf.Abs(_bellAngVel) > 0.05f)
            {
                float accel = -bellSpringStiffness * _bellAngleDeg - bellSpringDamping * _bellAngVel;
                _bellAngVel += accel * dt;
                _bellAngleDeg += _bellAngVel * dt;
                _bellAngleDeg = Mathf.Clamp(_bellAngleDeg, -bellMaxAngleDeg, bellMaxAngleDeg);

                if (hatchBell != null)
                    hatchBell.localRotation = _bellRestLocalRot * Quaternion.AngleAxis(_bellAngleDeg, axis);
            }
        }

        private void UpdateRopePullAndGravityCounter(float dt)
        {
            if (hatchBellRope == null) return;

            // Downward pull over ropePullDuration (~0.12s), then elastic spring rebound back to 0
            if (_ropePullTimer >= 0f)
            {
                _ropePullTimer += dt;
                float pullT = Mathf.Clamp01(_ropePullTimer / Mathf.Max(0.03f, ropePullDuration));
                float eased = 1f - (1f - pullT) * (1f - pullT);
                _ropeCurrentDrop = Mathf.Lerp(0f, ropePullDistance, eased);
                if (pullT >= 1f)
                {
                    _ropePullTimer = -1f;
                    _ropeDropVel = -0.35f; // Crisp upward elastic rebound
                }
            }
            else if (Mathf.Abs(_ropeCurrentDrop) > 0.0002f || Mathf.Abs(_ropeDropVel) > 0.001f)
            {
                float springAccel = -180f * _ropeCurrentDrop - 14f * _ropeDropVel;
                _ropeDropVel += springAccel * dt;
                _ropeCurrentDrop += _ropeDropVel * dt;
            }
            else
            {
                _ropeCurrentDrop = 0f;
                _ropeDropVel = 0f;
            }

            hatchBellRope.localPosition = _ropeRestLocalPos + Vector3.down * _ropeCurrentDrop;

            // Subtle counter-rotation against parent bell + clapper angle so rope hangs naturally under gravity
            Vector3 axis = swingAxis.sqrMagnitude > 0.0001f ? swingAxis.normalized : Vector3.right;
            float counterDeg = -(_bellAngleDeg + _clapperAngleDeg) * ropeGravityCounterFactor;
            hatchBellRope.localRotation = _ropeRestLocalRot * Quaternion.AngleAxis(counterDeg, axis);
        }

        private void PlayBellSound()
        {
            if (audioSource != null && bellAudioClip != null)
                audioSource.PlayOneShot(bellAudioClip, 0.9f);
            else
                PencilRoomAudio.Instance?.PlayPaintShine();
        }

        private void PlayShutterSlideSound()
        {
            if (audioSource != null && shutterSlideClip != null)
                audioSource.PlayOneShot(shutterSlideClip, 0.75f);
            else
                PencilRoomAudio.Instance?.PlaySandRasp(0.45f);
        }

        private void PlayShutterThudSound()
        {
            if (audioSource != null && shutterThudClip != null)
                audioSource.PlayOneShot(shutterThudClip, 0.85f);
            else
                PencilRoomAudio.Instance?.PlayConfirmSpace();
        }

        private static Transform FindChildContains(Transform root, string token)
        {
            if (root == null) return null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == root) continue;
                if (t.name.IndexOf(token, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    return t;
            }
            return null;
        }
    }
}
