using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace ThePencilRoom
{
    public enum FurnaceTempZone
    {
        Cold_Blue = 0,       // 0°C - 100°C: Chưa đủ nhiệt
        Soft_Green = 1,      // 100°C - 250°C: Chì mềm (4B - 6B)
        Standard_Yellow = 2, // 250°C - 400°C: Chì chuẩn (HB)
        Hard_Orange = 3,     // 400°C - 550°C: Chì cứng (2H - 4H)
        Overheat_Red = 4     // > 550°C: Quá nhiệt (Nguy hiểm - Cháy giòn + Khói đen)
    }

    /// <summary>
    /// Complete mechanical animation, firewood thermal simulation (5-zone circular dial),
    /// tongs fueling enforcement, heat-gloves burn hazard, overheat black smoke VFX,
    /// ash-drawer Day 3 clue inspection, and Stage 4 chained tray insert/extract controller
    /// for the Station 2 Brick Furnace (SM_Env_Furnace.glb + SM_Furnace_TempGauge.glb).
    /// </summary>
    public partial class FurnaceController : MonoBehaviour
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

        [Header("3. Fire VFX, Lighting, Overheat Smoke & Thermal Model")]
        [SerializeField] private ParticleSystem fireFlameParticles;
        [SerializeField] private ParticleSystem fireEmberParticles;
        [SerializeField] private ParticleSystem overheatSmokeParticles;
        [SerializeField] private Light firePointLight;
        [SerializeField] private Light doorSpillLight;
        [SerializeField] private GameObject[] burningLogObjects;
        [SerializeField] private float baseLightIntensity = 2.6f;
        [SerializeField] private float doorOpenLightBonus = 2.6f;
        [SerializeField] private float fueledLightBonus = 4.2f;
        [SerializeField] private float fuelSecondsPerLog = 45f;
        [SerializeField] private float maxFuelSeconds = 180f;

        [Header("3b. Firewood Temperature Physics (0°C - 635°C | Hold 20s -> Slow Cool)")]
        [SerializeField] private float ambientTempC = 45f;
        [SerializeField] private float maxTempC = 635f;
        [SerializeField] private float instantTempSurgePerLog = 35f;
        [SerializeField] private float tempStepPerLog = 140f;
        [SerializeField] private float tempHoldDurationSeconds = 20f;
        [SerializeField] private float heatRiseRatePerSec = 42f;
        [SerializeField] private float naturalCoolRatePerSec = 4.5f;
        [SerializeField] private float doorOpenExtraCoolRate = 2.5f;
        [SerializeField] private float burnHazardThresholdC = 120f;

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

        /// <summary>Live firebox temperature in °C driven purely by firewood stoking &amp; natural ember decay.</summary>
        public float CurrentTemperatureC { get; private set; } = 45f;
        public float TargetHoldTemperatureC => _targetHoldTempC;
        public float HoldTimeRemaining => _tempHoldTimer;
        public FurnaceTempZone CurrentZone => GetZoneForTemp(CurrentTemperatureC);
        public bool IsHotToTouch => CurrentTemperatureC >= burnHazardThresholdC;
        public bool IsOverheating => CurrentTemperatureC > 550f;

        /// <summary>
        /// Bake speed / heat multiplier granted to Station_LeadKiln while stoked with firewood.
        /// </summary>
        public float HeatMultiplier => IsFueled ? Mathf.Lerp(1.10f, 1.45f, Mathf.Clamp01(FuelTimeRemaining / maxFuelSeconds)) : 1.0f;

        private Quaternion _doorClosedRot;
        private Quaternion _latchClosedRot;
        private Vector3 _ashClosedLocalPos;
        private Vector3 _ashOpenLocalPos;
        private float _doorOpen01;
        private float _flarePulse01;
        private float _flickerSeed;
        private float _targetHoldTempC = 45f;
        private float _tempHoldTimer;
        private bool _initialized;
        private bool _ashClueCheckedOnce;

        public static FurnaceTempZone GetZoneForTemp(float tempC)
        {
            if (tempC < 100f) return FurnaceTempZone.Cold_Blue;
            if (tempC < 250f) return FurnaceTempZone.Soft_Green;
            if (tempC < 400f) return FurnaceTempZone.Standard_Yellow;
            if (tempC <= 550f) return FurnaceTempZone.Hard_Orange;
            return FurnaceTempZone.Overheat_Red;
        }

        public static string GetZoneLabel(FurnaceTempZone zone)
        {
            return zone switch
            {
                FurnaceTempZone.Cold_Blue => "XANH DƯƠNG (0-100°C: Lò nguội)",
                FurnaceTempZone.Soft_Green => "XANH LÁ (100-250°C: Chì mềm 4B-6B)",
                FurnaceTempZone.Standard_Yellow => "VÀNG (250-400°C: Chì chuẩn HB)",
                FurnaceTempZone.Hard_Orange => "CAM (400-550°C: Chì cứng 2H-4H)",
                _ => "ĐỎ (>550°C: QUÁ NHIỆT NGUY HIỂM!)"
            };
        }

        public static FurnaceTempZone GetTargetZoneForFormula(int graphiteScoops, int clayScoops)
        {
            if (graphiteScoops > clayScoops) return FurnaceTempZone.Soft_Green;   // 4B - 6B
            if (clayScoops > graphiteScoops && clayScoops >= 2) return FurnaceTempZone.Hard_Orange; // 2H - 4H
            return FurnaceTempZone.Standard_Yellow; // 1:1 balanced -> HB
        }

        private void Awake()
        {
            InitializeIfNeeded();
        }

        public void InitializeIfNeeded()
        {
            if (_initialized) return;

            if (furnaceAudioSource == null)
            {
                furnaceAudioSource = GetComponent<AudioSource>();
                if (furnaceAudioSource == null)
                    furnaceAudioSource = gameObject.AddComponent<AudioSource>();
            }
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
            CurrentTemperatureC = ambientTempC;
            _targetHoldTempC = ambientTempC;
            _tempHoldTimer = 0f;
            _flickerSeed = UnityEngine.Random.Range(0f, 100f);
            _initialized = true;
            ApplyFireVisuals(0f);
        }

        private void Update()
        {
            if (!_initialized) return;

            float dt = Time.deltaTime;
            if (FuelTimeRemaining > 0f)
            {
                FuelTimeRemaining = Mathf.Max(0f, FuelTimeRemaining - dt);
                if (FuelTimeRemaining <= 0f && BurningLogCount > 0)
                {
                    BurningLogCount = 0;
                    SetBurningLogsVisible(0);
                }
            }

            // 3-Phase Thermal Curve:
            //   Phase 1 (Rise):  Climb smoothly up to _targetHoldTempC without draining hold timer yet.
            //   Phase 2 (Hold):  Stay rock-steady at _targetHoldTempC for full tempHoldDurationSeconds (20s).
            //   Phase 3 (Cool):  Only after the 20s hold finishes, cool gradually back toward ambientTempC.
            if (CurrentTemperatureC < _targetHoldTempC - 0.5f)
            {
                CurrentTemperatureC = Mathf.MoveTowards(CurrentTemperatureC, _targetHoldTempC, heatRiseRatePerSec * dt);
            }
            else if (_tempHoldTimer > 0f)
            {
                _tempHoldTimer = Mathf.Max(0f, _tempHoldTimer - dt);
                CurrentTemperatureC = Mathf.MoveTowards(CurrentTemperatureC, _targetHoldTempC, heatRiseRatePerSec * dt);
            }
            else if (_targetHoldTempC > ambientTempC || CurrentTemperatureC > ambientTempC)
            {
                float coolRate = naturalCoolRatePerSec + (IsDoorOpen ? doorOpenExtraCoolRate : 0f);
                _targetHoldTempC = Mathf.MoveTowards(_targetHoldTempC, ambientTempC, coolRate * dt);
                CurrentTemperatureC = Mathf.MoveTowards(CurrentTemperatureC, _targetHoldTempC, coolRate * dt);
            }

            // Update visual burning logs proportionally to heat above ambient
            if (burningLogObjects != null && burningLogObjects.Length > 0)
            {
                float aboveAmbient = Mathf.Max(0f, CurrentTemperatureC - ambientTempC);
                int desiredLogs = aboveAmbient <= 15f ? 0
                    : (aboveAmbient < 180f ? 1 : (aboveAmbient < 330f ? 2 : 3));
                if (desiredLogs != BurningLogCount)
                {
                    BurningLogCount = desiredLogs;
                    SetBurningLogsVisible(BurningLogCount);
                }
            }

            if (_flarePulse01 > 0f)
                _flarePulse01 = Mathf.MoveTowards(_flarePulse01, 0f, dt * 0.65f);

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

    }
}
