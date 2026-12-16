using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ThePencilRoom
{
    /// <summary>
    /// Complete mechanical animation, fire VFX, ash-drawer clue inspection, and firewood fueling controller
    /// for the Station 2 Brick Furnace (SM_Env_Furnace.glb):
    ///   - Furnace_Body (static brick shell)
    ///   - Furnace_Door (left-hinge swing 0° -> 100° in 0.6s with smooth deceleration)
    ///   - Furnace_Latch (right-side door latch lift 0° -> 40° in 0.2s)
    ///   - Furnace_AshDrawer (front linear slide 0m -> 0.30m in 0.5s, revealing Day 3 #06 clue spot)
    ///   - Firebox VFX (flame &amp; ember ParticleSystems + flickering warm orange PointLight + glowing burning logs)
    ///   - Lower arch firewood pile (infinite replenishable log pickup -> feed into open firebox for heat/time boost)
    /// </summary>
    public class FurnaceController : MonoBehaviour
    {
        [Header("1. Mechanical Parts (Auto-wired by Builder)")]
        [SerializeField] private Transform doorHingePivot;
        [SerializeField] private Transform latchPivot;
        [SerializeField] private Transform ashDrawerTransform;
        [SerializeField] private Collider ashClueCollider;
        [SerializeField] private Collider fireboxCollider;

        [Header("2. Animation Angles, Distances &amp; Timings")]
        [SerializeField] private Vector3 latchOpenEuler = new Vector3(0f, 0f, -40f);
        [SerializeField] private float latchOpenDuration = 0.20f;
        [SerializeField] private float latchCloseDuration = 0.20f;

        [SerializeField] private Vector3 doorOpenEuler = new Vector3(0f, 100f, 0f);
        [SerializeField] private float doorOpenDuration = 0.60f;
        [SerializeField] private float doorCloseDuration = 0.50f;

        [Tooltip("Hướng trượt cục bộ của khay tro theo hệ tọa độ cha của khay tro (+Z local = hướng ra mặt trước lò).")]
        [SerializeField] private Vector3 ashSlideLocalDirection = Vector3.forward;
        [SerializeField] private float ashPullDistanceMeters = 0.30f;
        [SerializeField] private float ashSlideDuration = 0.50f;

        [Header("3. Fire VFX, Lighting &amp; Fuel System")]
        [SerializeField] private ParticleSystem fireFlameParticles;
        [SerializeField] private ParticleSystem fireEmberParticles;
        [SerializeField] private Light firePointLight;
        [SerializeField] private Light doorSpillLight;
        [SerializeField] private GameObject[] burningLogObjects;
        [SerializeField] private float baseLightIntensity = 3.2f;
        [SerializeField] private float doorOpenLightBonus = 2.6f;
        [SerializeField] private float fueledLightBonus = 3.8f;
        [SerializeField] private float fuelSecondsPerLog = 45f;
        [SerializeField] private float maxFuelSeconds = 135f;

        [Header("4. Audio Hooks (Assign custom clips in Inspector)")]
        [SerializeField] private AudioSource furnaceAudioSource;
        [SerializeField] private AudioClip latchClickClip;
        [SerializeField] private AudioClip doorCreakClip;
        [SerializeField] private AudioClip ashSlideClip;
        [SerializeField] private AudioClip pickupLogClip;
        [SerializeField] private AudioClip fireFlareClip;

        [Header("5. Gameplay Events &amp; Kiln Link")]
        [SerializeField] private WorkStation linkedKilnStation;
        public UnityEvent OnDoorOpened;
        public UnityEvent OnDoorClosed;
        public UnityEvent OnAshDrawerOpened;
        public UnityEvent OnAshClueInspected;
        public UnityEvent OnFirewoodAdded;

        public bool IsDoorOpen { get; private set; }
        public bool IsAshDrawerOpen { get; private set; }
        public bool IsAnimating { get; private set; }
        public float FuelTimeRemaining { get; private set; }
        public int BurningLogCount { get; private set; }
        public bool IsFueled => FuelTimeRemaining > 0.1f;

        /// <summary>
        /// Bake speed / heat multiplier granted to Station_LeadKiln while stoked with firewood (1.0x base -> up to 1.45x stoked).
        /// </summary>
        public float HeatMultiplier => IsFueled ? Mathf.Lerp(1.15f, 1.45f, Mathf.Clamp01(FuelTimeRemaining / maxFuelSeconds)) : 1.0f;

        private Quaternion _doorClosedRot;
        private Quaternion _latchClosedRot;
        private Vector3 _ashClosedLocalPos;
        private Vector3 _ashOpenLocalPos;
        private float _doorOpen01;
        private float _flarePulse01;
        private float _flickerSeed;
        private bool _initialized;
        private bool _ashClueCheckedOnce;

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;

            if (furnaceAudioSource == null)
                furnaceAudioSource = GetComponent<AudioSource>() ?? gameObject.AddComponent<AudioSource>();
            furnaceAudioSource.playOnAwake = false;
            furnaceAudioSource.spatialBlend = 1f;
            furnaceAudioSource.minDistance = 1.2f;
            furnaceAudioSource.maxDistance = 12f;

            if (linkedKilnStation == null)
                linkedKilnStation = GetComponentInParent<WorkStation>();

            if (doorHingePivot != null)
                _doorClosedRot = doorHingePivot.localRotation;

            if (latchPivot != null)
                _latchClosedRot = latchPivot.localRotation;

            if (ashDrawerTransform != null)
            {
                _ashClosedLocalPos = ashDrawerTransform.localPosition;
                Vector3 dirWorld = ashDrawerTransform.parent != null
                    ? ashDrawerTransform.parent.TransformDirection(ashSlideLocalDirection.normalized)
                    : transform.forward;
                Vector3 deltaLocal = ashDrawerTransform.parent != null
                    ? ashDrawerTransform.parent.InverseTransformVector(dirWorld.normalized * ashPullDistanceMeters)
                    : ashSlideLocalDirection.normalized * ashPullDistanceMeters;
                _ashOpenLocalPos = _ashClosedLocalPos + deltaLocal;
            }

            if (ashClueCollider != null)
                ashClueCollider.enabled = false;

            SetBurningLogsVisible(0);
            _flickerSeed = Random.Range(0f, 100f);
            _initialized = true;
            ApplyFireVisuals(0f);
        }

        private void Update()
        {
            if (!_initialized) return;

            if (FuelTimeRemaining > 0f)
            {
                FuelTimeRemaining = Mathf.Max(0f, FuelTimeRemaining - Time.deltaTime);
                if (FuelTimeRemaining <= 0f && BurningLogCount > 0)
                {
                    BurningLogCount = 0;
                    SetBurningLogsVisible(0);
                }
            }

            if (_flarePulse01 > 0f)
                _flarePulse01 = Mathf.MoveTowards(_flarePulse01, 0f, Time.deltaTime * 0.65f);

            ApplyFireVisuals(Time.time);
        }

        // =========================================================================
        // PUBLIC MECHANICAL API (Blocked while IsAnimating to prevent overlap)
        // =========================================================================

        public void ToggleDoor()
        {
            if (IsAnimating) return;
            if (IsDoorOpen) CloseDoor();
            else OpenDoor();
        }

        public void OpenDoor()
        {
            InitializeIfNeeded();
            if (IsAnimating || IsDoorOpen) return;
            StartCoroutine(CoOpenDoorSequence());
        }

        public void CloseDoor()
        {
            InitializeIfNeeded();
            if (IsAnimating || !IsDoorOpen) return;
            StartCoroutine(CoCloseDoorSequence());
        }

        public void ToggleAshDrawer()
        {
            if (IsAnimating) return;
            if (IsAshDrawerOpen) PushAshDrawer();
            else PullAshDrawer();
        }

        public void PullAshDrawer()
        {
            InitializeIfNeeded();
            if (IsAnimating || IsAshDrawerOpen) return;
            StartCoroutine(CoSlideAshDrawer(open: true));
        }

        public void PushAshDrawer()
        {
            InitializeIfNeeded();
            if (IsAnimating || !IsAshDrawerOpen) return;
            StartCoroutine(CoSlideAshDrawer(open: false));
        }

        // =========================================================================
        // GAMEPLAY INTERACTION & UIMANAGER PROMPTS
        // =========================================================================

        public string GetPromptForPart(FurnacePartType part, PlayerController player)
        {
            if (IsAnimating) return string.Empty;
            bool holdingLog = player != null && player.IsHoldingFirewood;

            switch (part)
            {
                case FurnacePartType.WoodPile:
                    if (holdingLog)
                        return string.Empty;
                    if (player != null && player.HeldItem != null)
                        return "Cất vật phẩm trên tay trước khi lấy củi";
                    return "[E] Lấy thanh củi";

                case FurnacePartType.Firebox:
                    if (holdingLog)
                        return IsDoorOpen ? "[E] Bỏ củi vào lò" : "Cần mở cửa lò trước khi cho củi vào";
                    return string.Empty;

                case FurnacePartType.Door:
                    if (holdingLog)
                        return IsDoorOpen ? "[E] Đóng cửa lò" : "Cần mở cửa lò trước khi cho củi vào";
                    return IsDoorOpen ? "[E] Đóng cửa lò" : "[E] Mở cửa lò";

                case FurnacePartType.Latch:
                    return IsDoorOpen ? "[E] Đóng cửa lò" : "[E] Mở cửa lò";

                case FurnacePartType.AshDrawer:
                    return IsAshDrawerOpen ? "[E] Đẩy khay tro" : "[E] Kéo khay tro";

                case FurnacePartType.AshClue:
                    return IsAshDrawerOpen ? "[E] Kiểm tra khay tro" : string.Empty;

                default:
                    return string.Empty;
            }
        }

        public void InteractPart(FurnacePartType part, PlayerController player)
        {
            if (IsAnimating) return;
            bool holdingLog = player != null && player.IsHoldingFirewood;

            switch (part)
            {
                case FurnacePartType.WoodPile:
                    TryPickupFirewood(player);
                    break;

                case FurnacePartType.Firebox:
                    if (holdingLog)
                        TryFeedFirewood(player);
                    break;

                case FurnacePartType.Door:
                    if (holdingLog && !IsDoorOpen)
                    {
                        UIManager.GetOrCreate().ShowNotification("Cần mở cửa lò trước khi cho củi vào", ToastType.Warning);
                        PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
                        return;
                    }
                    ToggleDoor();
                    break;

                case FurnacePartType.Latch:
                    ToggleDoor();
                    break;

                case FurnacePartType.AshDrawer:
                    ToggleAshDrawer();
                    break;

                case FurnacePartType.AshClue:
                    InspectAshClue();
                    break;
            }
        }

        public void TryPickupFirewood(PlayerController player)
        {
            if (player == null) return;
            if (player.IsHoldingFirewood)
            {
                UIManager.GetOrCreate().ShowNotification("Bạn đang cầm thanh củi trên tay rồi.", ToastType.Info);
                return;
            }
            if (player.HeldItem != null)
            {
                UIManager.GetOrCreate().ShowNotification("Hãy đặt vật phẩm đang cầm xuống trước khi nhặt củi.", ToastType.Warning);
                return;
            }

            if (player.TryPickupFirewoodLog())
            {
                PlaySoundOrFallback(pickupLogClip, fallbackKind: 3);
                UIManager.GetOrCreate().ShowNotification("Đã lấy thanh củi — mở cửa lò rồi bỏ vào buồng đốt.", ToastType.Success);
            }
        }

        public void TryFeedFirewood(PlayerController player)
        {
            if (player == null || !player.IsHoldingFirewood) return;

            if (!IsDoorOpen)
            {
                UIManager.GetOrCreate().ShowNotification("Cần mở cửa lò trước khi cho củi vào", ToastType.Warning);
                PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
                return;
            }

            player.ConsumeHeldFirewood();
            FuelTimeRemaining = Mathf.Min(maxFuelSeconds, FuelTimeRemaining + fuelSecondsPerLog);
            BurningLogCount = Mathf.Min(burningLogObjects != null ? burningLogObjects.Length : 3, BurningLogCount + 1);
            SetBurningLogsVisible(BurningLogCount);
            _flarePulse01 = 1f;

            // Burst hot sparks immediately when the log hits the coals
            if (fireFlameParticles != null) fireFlameParticles.Emit(18);
            if (fireEmberParticles != null) fireEmberParticles.Emit(30);

            PlaySoundOrFallback(fireFlareClip, fallbackKind: 4);
            OnFirewoodAdded?.Invoke();

            int secs = Mathf.RoundToInt(FuelTimeRemaining);
            UIManager.GetOrCreate().ShowNotification($"Đã bỏ củi vào lò! Lửa cháy bùng lên (+Nhiệt, còn {secs}s nhiên liệu).", ToastType.Success, 3.0f);
        }

        public void InspectAshClue()
        {
            if (!IsAshDrawerOpen) return;
            PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
            OnAshClueInspected?.Invoke();

            var gm = PencilRoomGameManager.Instance;
            if (gm != null && gm.Profile.Day >= 3)
            {
                gm.TriggerDay3KilnWarning();
                UIManager.GetOrCreate().ShowSubtitle("Dưới lớp tro nguội có dòng chữ cào vội bằng đinh sắt: \"Đừng giao cây cuối. Coi chừng lão. #06\"", 5.0f, "#07");
                _ashClueCheckedOnce = true;
            }
            else if (!_ashClueCheckedOnce)
            {
                _ashClueCheckedOnce = true;
                UIManager.GetOrCreate().ShowSubtitle("Khay tro đầy bụi than xám và vài mẩu lõi chì vỡ cháy dở... có vết cào mờ ở đáy khay.", 4.5f, "#07");
            }
            else
            {
                UIManager.GetOrCreate().ShowNotification("Đã cào gọn lớp tro trong khay lò nung.", ToastType.Info);
            }
        }

        // =========================================================================
        // COROUTINE MECHANICAL SEQUENCES
        // =========================================================================

        private IEnumerator CoOpenDoorSequence()
        {
            IsAnimating = true;

            // Step 1: Latch_Open (0° -> 40° in 0.2s)
            PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
            if (latchPivot != null)
            {
                Quaternion targetLatch = _latchClosedRot * Quaternion.Euler(latchOpenEuler);
                yield return AnimateLocalRotation(latchPivot, _latchClosedRot, targetLatch, latchOpenDuration, easeOutOnly: false);
            }

            // Step 2: Door_Open (0° -> 100° around left hinge in 0.6s with smooth deceleration at end)
            PlaySoundOrFallback(doorCreakClip, fallbackKind: 1);
            if (doorHingePivot != null)
            {
                Quaternion targetDoor = _doorClosedRot * Quaternion.Euler(doorOpenEuler);
                float t = 0f;
                float dur = Mathf.Max(0.05f, doorOpenDuration);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float easeOut = 1f - Mathf.Pow(1f - u, 3f); // Cubic ease-out deceleration
                    doorHingePivot.localRotation = Quaternion.SlerpUnclamped(_doorClosedRot, targetDoor, easeOut);
                    _doorOpen01 = easeOut;
                    yield return null;
                }
                doorHingePivot.localRotation = targetDoor;
                _doorOpen01 = 1f;
            }

            IsDoorOpen = true;
            IsAnimating = false;
            OnDoorOpened?.Invoke();
        }

        private IEnumerator CoCloseDoorSequence()
        {
            IsAnimating = true;

            // Step 1 (if ash drawer was left pulled out): AshDraw_Push (0.5s) first!
            if (IsAshDrawerOpen)
            {
                if (ashClueCollider != null) ashClueCollider.enabled = false;
                PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
                if (ashDrawerTransform != null)
                    yield return AnimateLocalPosition(ashDrawerTransform, ashDrawerTransform.localPosition, _ashClosedLocalPos, ashSlideDuration);
                IsAshDrawerOpen = false;
            }

            // Step 2: Door_Close (100° -> 0° in 0.5s)
            PlaySoundOrFallback(doorCreakClip, fallbackKind: 1);
            if (doorHingePivot != null)
            {
                Quaternion startDoor = doorHingePivot.localRotation;
                float t = 0f;
                float dur = Mathf.Max(0.05f, doorCloseDuration);
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float ease = u * u * (3f - 2f * u);
                    doorHingePivot.localRotation = Quaternion.SlerpUnclamped(startDoor, _doorClosedRot, ease);
                    _doorOpen01 = 1f - ease;
                    yield return null;
                }
                doorHingePivot.localRotation = _doorClosedRot;
                _doorOpen01 = 0f;
            }

            // Step 3: Latch_Close (40° -> 0° in 0.2s)
            PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
            if (latchPivot != null)
                yield return AnimateLocalRotation(latchPivot, latchPivot.localRotation, _latchClosedRot, latchCloseDuration, easeOutOnly: false);

            IsDoorOpen = false;
            IsAnimating = false;
            OnDoorClosed?.Invoke();
        }

        private IEnumerator CoSlideAshDrawer(bool open)
        {
            IsAnimating = true;
            if (!open && ashClueCollider != null)
                ashClueCollider.enabled = false;

            PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
            if (ashDrawerTransform != null)
            {
                Vector3 target = open ? _ashOpenLocalPos : _ashClosedLocalPos;
                yield return AnimateLocalPosition(ashDrawerTransform, ashDrawerTransform.localPosition, target, ashSlideDuration);
            }

            IsAshDrawerOpen = open;
            if (open && ashClueCollider != null)
                ashClueCollider.enabled = true;

            IsAnimating = false;
            if (open)
                OnAshDrawerOpened?.Invoke();
        }

        private static IEnumerator AnimateLocalRotation(Transform target, Quaternion from, Quaternion to, float duration, bool easeOutOnly)
        {
            float t = 0f;
            float dur = Mathf.Max(0.04f, duration);
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = easeOutOnly ? (1f - Mathf.Pow(1f - u, 3f)) : (u * u * (3f - 2f * u));
                target.localRotation = Quaternion.SlerpUnclamped(from, to, ease);
                yield return null;
            }
            target.localRotation = to;
        }

        private static IEnumerator AnimateLocalPosition(Transform target, Vector3 from, Vector3 to, float duration)
        {
            float t = 0f;
            float dur = Mathf.Max(0.04f, duration);
            while (t < dur)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / dur);
                float ease = u * u * (3f - 2f * u);
                target.localPosition = Vector3.LerpUnclamped(from, to, ease);
                yield return null;
            }
            target.localPosition = to;
        }

        // =========================================================================
        // FIRE VFX & DYNAMIC LIGHT FLICKER
        // =========================================================================

        private void ApplyFireVisuals(float now)
        {
            float fuel01 = Mathf.Clamp01(FuelTimeRemaining / Mathf.Max(1f, maxFuelSeconds));
            float flicker = Mathf.PerlinNoise(_flickerSeed + now * 6.5f, now * 2.1f) * 0.28f
                          + Mathf.Sin(now * 14.3f + _flickerSeed) * 0.08f;

            float boostFactor = 1f + fuel01 * 0.85f + _flarePulse01 * 0.75f;

            if (firePointLight != null)
            {
                float targetIntensity = (baseLightIntensity + _doorOpen01 * doorOpenLightBonus + fuel01 * fueledLightBonus + _flarePulse01 * 3.5f) * (0.86f + flicker);
                firePointLight.intensity = Mathf.Max(0.6f, targetIntensity);
                firePointLight.range = Mathf.Lerp(3.2f, 5.4f, Mathf.Clamp01(_doorOpen01 * 0.6f + fuel01 * 0.4f));
            }

            if (doorSpillLight != null)
            {
                // Warm orange heat spill cast out onto the floor when Furnace_Door swings open
                float spillTarget = _doorOpen01 * (2.2f + fuel01 * 2.4f + _flarePulse01 * 2.5f) * (0.88f + flicker);
                doorSpillLight.intensity = Mathf.Max(0f, spillTarget);
                doorSpillLight.enabled = _doorOpen01 > 0.02f;
            }

            if (fireFlameParticles != null)
            {
                var em = fireFlameParticles.emission;
                em.rateOverTime = 14f * boostFactor + _doorOpen01 * 6f;
                var main = fireFlameParticles.main;
                main.startSizeMultiplier = Mathf.Lerp(0.11f, 0.20f, Mathf.Clamp01(fuel01 * 0.7f + _flarePulse01 * 0.5f));
            }

            if (fireEmberParticles != null)
            {
                var em = fireEmberParticles.emission;
                em.rateOverTime = 8f * boostFactor + _doorOpen01 * 8f;
            }
        }

        private void SetBurningLogsVisible(int count)
        {
            if (burningLogObjects == null) return;
            for (int i = 0; i < burningLogObjects.Length; i++)
            {
                if (burningLogObjects[i] != null)
                    burningLogObjects[i].SetActive(i < count);
            }
        }

        private void PlaySoundOrFallback(AudioClip clip, int fallbackKind)
        {
            if (clip != null && furnaceAudioSource != null)
            {
                furnaceAudioSource.PlayOneShot(clip);
                return;
            }

            var audio = PencilRoomAudio.Instance;
            if (audio == null) return;
            switch (fallbackKind)
            {
                case 0: audio.PlayScrollTick(0.85f); break; // Latch snap
                case 1: audio.PlayPressClank(); break;      // Creaky iron door
                case 2: audio.PlayWoodBump(0.55f); break;   // Metal ash slide
                case 3: audio.PlayWoodBump(0.70f); break;   // Pickup firewood log
                case 4: audio.PlayConfirmSpace(); break;    // Firewood flare
            }
        }

#if UNITY_EDITOR
        /// <summary>
        /// Editor helper invoked by PencilRoomBuilder to bind all generated pivots, VFX, and colliders cleanly.
        /// </summary>
        public void BindFromBuilder(
            Transform doorPivot,
            Transform latch,
            Transform ashDrawer,
            Collider ashClueCol,
            Collider fireboxCol,
            ParticleSystem flamePs,
            ParticleSystem emberPs,
            Light innerFireLight,
            Light spillLight,
            GameObject[] burningLogs,
            WorkStation kilnStation)
        {
            doorHingePivot = doorPivot;
            latchPivot = latch;
            ashDrawerTransform = ashDrawer;
            ashClueCollider = ashClueCol;
            fireboxCollider = fireboxCol;
            fireFlameParticles = flamePs;
            fireEmberParticles = emberPs;
            firePointLight = innerFireLight;
            doorSpillLight = spillLight;
            burningLogObjects = burningLogs;
            linkedKilnStation = kilnStation;
        }
#endif
    }
}
