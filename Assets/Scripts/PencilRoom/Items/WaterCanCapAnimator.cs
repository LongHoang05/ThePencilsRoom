using System.Collections;
using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Procedural cap animation for thungnuoc.glb (water jerrycan):
    ///   Phase 1 — Rapid unscrewing spin (xoay vòng tháo ren) while lifting up off the bottle neck.
    ///   Phase 2 — Crisp pop & parabolic fly-off (bay ra ngoài) with mid-air tumble spin.
    ///   Phase 3 — Optional smooth return & screw-back after a brief delay so repeated scoops replay cleanly.
    /// All tuning parameters are exposed in the Inspector.
    /// </summary>
    public class WaterCanCapAnimator : MonoBehaviour
    {
        [Header("Target Cap Reference (Auto-resolved to Mesh_0.017)")]
        [SerializeField] private Transform capTransform;

        [Header("Phase 1: Xoay vòng tháo nắp (Unscrew Spin)")]
        [SerializeField] private float unscrewDuration = 0.42f;
        [SerializeField] private float unscrewTurns = 2.75f;
        [SerializeField] private float unscrewRiseLocal = 0.14f;

        [Header("Phase 2: Bật nắp bay ra ngoài (Pop & Fly Off)")]
        [SerializeField] private float flyDuration = 0.68f;
        [SerializeField] private float flyApexHeightLocal = 0.78f;
        [SerializeField] private Vector3 flyLandingOffsetLocal = new Vector3(-0.38f, -1.28f, 0.72f);
        [SerializeField] private Vector3 flySpinDegrees = new Vector3(380f, 1080f, 260f);

        [Header("Phase 3: Tự đóng lại để có thể mở lại nhiều lần")]
        [SerializeField] private bool autoCloseAfterOpen = true;
        [SerializeField] private float autoCloseDelay = 2.0f;
        [SerializeField] private float closeReturnDuration = 0.48f;

        public bool IsCapOpen { get; private set; }
        public bool IsAnimating { get; private set; }

        private Vector3 _closedLocalPos;
        private Quaternion _closedLocalRot;
        private bool _initialized;
        private Coroutine _animRoutine;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized && capTransform != null) return;

            if (capTransform == null)
            {
                foreach (Transform t in GetComponentsInChildren<Transform>(true))
                {
                    if (t == transform) continue;
                    string n = t.name;
                    if (n == "Mesh_0.017"
                        || n.IndexOf("cap", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || n.IndexOf("lid", System.StringComparison.OrdinalIgnoreCase) >= 0
                        || n.IndexOf("nap", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        capTransform = t;
                        break;
                    }
                }
            }

            if (capTransform != null)
            {
                _closedLocalPos = capTransform.localPosition;
                _closedLocalRot = capTransform.localRotation;
                _initialized = true;
            }
        }

        /// <summary>
        /// Triggers the full unscrew-spin and fly-off cap animation.
        /// If already animating or open, smoothly resets and replays cleanly.
        /// </summary>
        public void PlayOpenCapAnimation()
        {
            InitializeIfNeeded();
            if (capTransform == null) return;

            if (_animRoutine != null)
                StopCoroutine(_animRoutine);

            capTransform.localPosition = _closedLocalPos;
            capTransform.localRotation = _closedLocalRot;
            IsCapOpen = false;
            _animRoutine = StartCoroutine(CoSpinAndFlyOff());
        }

        public void CloseCapImmediate()
        {
            InitializeIfNeeded();
            if (_animRoutine != null)
            {
                StopCoroutine(_animRoutine);
                _animRoutine = null;
            }
            if (capTransform != null)
            {
                capTransform.gameObject.SetActive(true);
                if (capTransform.TryGetComponent<Renderer>(out var r)) r.enabled = true;
                capTransform.localPosition = _closedLocalPos;
                capTransform.localRotation = _closedLocalRot;
            }
            IsCapOpen = false;
            IsAnimating = false;
        }

        public void ConfigureForHeldCan()
        {
            autoCloseAfterOpen = false;
            InitializeIfNeeded();
        }

        public void ToggleCap()
        {
            if (IsCapOpen && !IsAnimating)
            {
                if (_animRoutine != null) StopCoroutine(_animRoutine);
                _animRoutine = StartCoroutine(CoReturnAndClose());
            }
            else
            {
                PlayOpenCapAnimation();
            }
        }

        private IEnumerator CoSpinAndFlyOff()
        {
            IsAnimating = true;

            // Phase 1: Rapid unscrewing spin around Y axis while lifting cleanly off the threads
            float t = 0f;
            float dur1 = Mathf.Max(0.12f, unscrewDuration);
            float totalUnscrewYaw = unscrewTurns * 360f;
            Vector3 topNeckPos = _closedLocalPos + Vector3.up * unscrewRiseLocal;
            int lastTickStep = -1;

            while (t < dur1)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur1);
                // Smooth acceleration (ease-in-out) for realistic twist momentum
                float ease = u * u * (3f - 2f * u);
                float yaw = totalUnscrewYaw * ease;

                capTransform.localPosition = Vector3.LerpUnclamped(_closedLocalPos, topNeckPos, ease);
                capTransform.localRotation = _closedLocalRot * Quaternion.Euler(0f, yaw, 0f);

                int tickStep = Mathf.FloorToInt(ease * 4f);
                if (tickStep > lastTickStep)
                {
                    lastTickStep = tickStep;
                    PencilRoomAudio.Instance?.PlayScrollTick(1.1f + tickStep * 0.14f);
                }
                yield return null;
            }

            capTransform.localPosition = topNeckPos;
            Quaternion launchRot = _closedLocalRot * Quaternion.Euler(0f, totalUnscrewYaw, 0f);
            capTransform.localRotation = launchRot;
            PencilRoomAudio.Instance?.PlayConfirmSpace();

            // Phase 2: Pop upward & fly out along a clean parabolic arc while tumbling in mid-air
            Vector3 landingPos = _closedLocalPos + flyLandingOffsetLocal;
            float dur2 = Mathf.Max(0.15f, flyDuration);
            t = 0f;

            while (t < dur2)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur2);
                // Horizontal ease-out, vertical parabolic arc peaking cleanly above the can
                float horiz = 1f - Mathf.Pow(1f - u, 2f);
                Vector3 linearPos = Vector3.LerpUnclamped(topNeckPos, landingPos, horiz);
                float arcY = 4f * u * (1f - u) * flyApexHeightLocal;

                capTransform.localPosition = linearPos + Vector3.up * arcY;
                capTransform.localRotation = launchRot * Quaternion.Euler(
                    flySpinDegrees.x * u,
                    flySpinDegrees.y * u,
                    flySpinDegrees.z * u);
                yield return null;
            }

            capTransform.localPosition = landingPos;
            PencilRoomAudio.Instance?.PlayWoodBump(0.32f);

            IsCapOpen = true;
            IsAnimating = false;

            if (autoCloseAfterOpen)
            {
                yield return new WaitForSeconds(Mathf.Max(0.4f, autoCloseDelay));
                yield return CoReturnAndClose();
            }

            _animRoutine = null;
        }

        private IEnumerator CoReturnAndClose()
        {
            if (capTransform == null) yield break;
            IsAnimating = true;

            Vector3 startPos = capTransform.localPosition;
            Quaternion startRot = capTransform.localRotation;
            Vector3 topNeckPos = _closedLocalPos + Vector3.up * unscrewRiseLocal;

            // Smoothly arc back onto neck
            float dur = Mathf.Max(0.15f, closeReturnDuration);
            float t = 0f;
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = u * u * (3f - 2f * u);
                Vector3 p = Vector3.Lerp(startPos, topNeckPos, ease);
                p.y += 4f * u * (1f - u) * (flyApexHeightLocal * 0.45f);
                capTransform.localPosition = p;
                capTransform.localRotation = Quaternion.Slerp(startRot, _closedLocalRot * Quaternion.Euler(0f, 360f, 0f), ease);
                yield return null;
            }

            // Quick screw-down twist back to sealed position
            t = 0f;
            const float screwBackDur = 0.22f;
            while (t < screwBackDur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / screwBackDur);
                capTransform.localPosition = Vector3.Lerp(topNeckPos, _closedLocalPos, u);
                capTransform.localRotation = _closedLocalRot * Quaternion.Euler(0f, Mathf.Lerp(360f, 0f, u), 0f);
                yield return null;
            }

            capTransform.localPosition = _closedLocalPos;
            capTransform.localRotation = _closedLocalRot;
            IsCapOpen = false;
            IsAnimating = false;
            _animRoutine = null;
        }
    }
}
