using System.Collections;
using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Procedural scissor-hinge animation controller for the Blacksmith Furnace Tongs
    /// (unpacked from SM_St2_FurnaceTongsGloves.glb: rivet pin Mesh_0.031 -> jaws Mesh_0.021 & Mesh_0.022).
    /// Supports interactive [E] clamping/releasing, double-clack test snap, metallic spring recoil,
    /// and AudioSource hook for metallic iron clank sound.
    /// </summary>
    public class FurnaceTongsAnimator : MonoBehaviour
    {
        [Header("Hinge Pivots (Centered on Rivet Pin Mesh_0.031)")]
        [SerializeField] private Transform armAPivot;
        [SerializeField] private Transform armBPivot;
        [SerializeField] private Vector3 hingeAxis = Vector3.up;

        [Header("Clamp Angles (Degrees around Hinge Axis)")]
        [SerializeField] private float armACloseAngle = -5.6f;
        [SerializeField] private float armBCloseAngle = 8.4f;

        [Header("Animation Timings")]
        [SerializeField] private float clampDuration = 0.16f;
        [SerializeField] private float openDuration = 0.24f;
        [SerializeField] private float recoilDegrees = 2.2f;

        [Header("Audio Hook")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clankClip;

        [Header("World Pickup Mode")]
        [SerializeField] private bool isWorldStandTongs = true;

        public bool IsClamped { get; private set; }
        public bool IsAnimating { get; private set; }
        public bool IsWorldStandTongs => isWorldStandTongs;

        private Quaternion _armAOpenRot;
        private Quaternion _armBOpenRot;
        private float _currentBlend; // 0 = open, 1 = clamped
        private bool _initialized;
        private Coroutine _animRoutine;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void BindFromBuilder(Transform pivotA, Transform pivotB, Vector3 axis, float closeA, float closeB, bool worldStand = true)
        {
            armAPivot = pivotA;
            armBPivot = pivotB;
            hingeAxis = axis.sqrMagnitude > 0.0001f ? axis.normalized : Vector3.up;
            armACloseAngle = closeA;
            armBCloseAngle = closeB;
            isWorldStandTongs = worldStand;
            _initialized = false;
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;
            if (armAPivot == null) armAPivot = transform.Find("TongsArmA_Pivot");
            if (armBPivot == null) armBPivot = transform.Find("TongsArmB_Pivot");

            if (armAPivot != null) _armAOpenRot = armAPivot.localRotation;
            if (armBPivot != null) _armBOpenRot = armBPivot.localRotation;
            if (audioSource == null) audioSource = GetComponent<AudioSource>();
            _initialized = true;
        }

        public string GetPromptText(PlayerController player = null)
        {
            if (isWorldStandTongs && player != null)
            {
                if (player.IsHoldingTongs) return "[E] Đặt lại Kẹp gắp củi";
                if (player.HeldItem != null || player.IsHoldingWaterCan)
                    return "Cất vật phẩm trên tay trước khi lấy Kẹp gắp củi";
                return "[E] Lấy Kẹp gắp củi";
            }
            if (IsAnimating) return string.Empty;
            return IsClamped ? "[E] Thả kẹp lò" : "[E] Bóp kẹp lò";
        }

        public void SetWorldVisualVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                r.enabled = visible;
        }

        public void InteractWorldPickup(PlayerController player)
        {
            if (player == null) return;
            if (!isWorldStandTongs)
            {
                ToggleClamp();
                return;
            }
            if (player.IsHoldingTongs)
            {
                player.SetHoldingTongs(false, this);
                UIManager.GetOrCreate().ShowNotification("Đã đặt lại Kẹp sắt cạnh lò nung.", ToastType.Info);
            }
            else
            {
                if (player.HeldItem != null || player.IsHoldingWaterCan)
                {
                    UIManager.GetOrCreate().ShowNotification("Hãy cất vật phẩm đang cầm trước khi lấy Kẹp gắp củi!", ToastType.Warning);
                    return;
                }
                player.SetHoldingTongs(true, this);
                UIManager.GetOrCreate().ShowNotification("Đã cầm Kẹp sắt — nhìn hộc củi gầm lò bấm [E] để gắp củi tiếp lửa!", ToastType.Success);
            }
        }

        public void ToggleClamp()
        {
            InitializeIfNeeded();
            if (IsAnimating) return;
            if (IsClamped) Release();
            else PlayDoubleClackAndHold();
        }

        public void Clamp()
        {
            InitializeIfNeeded();
            if (IsAnimating || IsClamped) return;
            StartAnim(ClampRoutine(holdClosed: true));
        }

        public void Release()
        {
            InitializeIfNeeded();
            if (IsAnimating || !IsClamped) return;
            StartAnim(OpenRoutine());
        }

        /// <summary>
        /// Authentic blacksmith tongs double-snap: quick test clack -> crisp clamp closed with iron recoil.
        /// </summary>
        public void PlayDoubleClack()
        {
            InitializeIfNeeded();
            if (IsAnimating) return;
            StartAnim(DoubleClackRoutine(endClamped: false));
        }

        public void PlayDoubleClackAndHold()
        {
            InitializeIfNeeded();
            if (IsAnimating) return;
            StartAnim(DoubleClackRoutine(endClamped: true));
        }

        private void StartAnim(IEnumerator routine)
        {
            if (_animRoutine != null) StopCoroutine(_animRoutine);
            _animRoutine = StartCoroutine(routine);
        }

        private IEnumerator DoubleClackRoutine(bool endClamped)
        {
            IsAnimating = true;

            // 1. Crisp first snap shut
            yield return AnimateBlend(_currentBlend, 1f, clampDuration * 0.78f, true);
            PlayClankSfx(1.06f, 0.75f);

            // 2. Quick spring bounce open (~55%)
            yield return AnimateBlend(1f, 0.42f, openDuration * 0.55f, false);

            if (endClamped)
            {
                // 3. Firm second clamp shut with metallic impact recoil
                yield return AnimateBlend(0.42f, 1f, clampDuration * 0.85f, true);
                PlayClankSfx(0.96f, 0.92f);
                yield return RecoilRoutine();
                IsClamped = true;
            }
            else
            {
                // 3. Second clack then return cleanly to resting open pose
                yield return AnimateBlend(0.42f, 1f, clampDuration * 0.78f, true);
                PlayClankSfx(0.98f, 0.85f);
                yield return new WaitForSeconds(0.08f);
                yield return AnimateBlend(1f, 0f, openDuration, false);
                IsClamped = false;
            }

            IsAnimating = false;
            _animRoutine = null;
        }

        private IEnumerator ClampRoutine(bool holdClosed)
        {
            IsAnimating = true;
            yield return AnimateBlend(_currentBlend, 1f, clampDuration, true);
            PlayClankSfx(1.0f, 0.85f);
            yield return RecoilRoutine();
            IsClamped = holdClosed;
            if (!holdClosed)
                yield return AnimateBlend(1f, 0f, openDuration, false);
            IsAnimating = false;
            _animRoutine = null;
        }

        private IEnumerator OpenRoutine()
        {
            IsAnimating = true;
            PlayClankSfx(0.84f, 0.45f);
            yield return AnimateBlend(_currentBlend, 0f, openDuration, false);
            IsClamped = false;
            IsAnimating = false;
            _animRoutine = null;
        }

        private IEnumerator AnimateBlend(float from, float to, float duration, bool snappyClose)
        {
            float elapsed = 0f;
            float dur = Mathf.Max(0.03f, duration);
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                // Snappy accelerating shut vs smooth springy release
                float eased = snappyClose
                    ? (u * u * (2.4f - 1.4f * u))
                    : (1f - Mathf.Pow(1f - u, 3f));
                ApplyBlend(Mathf.Lerp(from, to, eased), 0f);
                yield return null;
            }
            ApplyBlend(to, 0f);
        }

        private IEnumerator RecoilRoutine()
        {
            float dur = 0.09f;
            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float u = Mathf.Clamp01(elapsed / dur);
                float bounce = Mathf.Sin(u * Mathf.PI) * (1f - u) * recoilDegrees;
                ApplyBlend(1f, bounce);
                yield return null;
            }
            ApplyBlend(1f, 0f);
        }

        private void ApplyBlend(float blend01, float recoilDeg)
        {
            _currentBlend = Mathf.Clamp01(blend01);
            Vector3 ax = hingeAxis.sqrMagnitude > 0.0001f ? hingeAxis.normalized : Vector3.up;
            float aDeg = armACloseAngle * _currentBlend + recoilDeg * Mathf.Sign(-armACloseAngle);
            float bDeg = armBCloseAngle * _currentBlend + recoilDeg * Mathf.Sign(-armBCloseAngle);

            if (armAPivot != null)
                armAPivot.localRotation = _armAOpenRot * Quaternion.AngleAxis(aDeg, ax);
            if (armBPivot != null)
                armBPivot.localRotation = _armBOpenRot * Quaternion.AngleAxis(bDeg, ax);
        }

        private void PlayClankSfx(float pitch, float volume)
        {
            if (audioSource != null && clankClip != null)
            {
                audioSource.pitch = pitch;
                audioSource.PlayOneShot(clankClip, volume);
                return;
            }
            if (PencilRoomAudio.Instance != null)
                PencilRoomAudio.Instance.PlayPressClank();
        }
    }
}
