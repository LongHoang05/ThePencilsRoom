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

        // =========================================================================
        // GAMEPLAY INTERACTION & UIMANAGER PROMPTS
        // =========================================================================

        public string GetPromptForPart(FurnacePartType part, PlayerController player)
        {
            if (IsAnimating) return string.Empty;
            bool holdingTongs = player != null && player.IsHoldingTongs;
            bool holdingLog = player != null && player.IsHoldingFirewood;
            bool wearingGloves = player != null && player.IsWearingHeatGloves;
            int tempInt = Mathf.RoundToInt(CurrentTemperatureC);

            switch (part)
            {
                case FurnacePartType.WoodPile:
                    if (holdingLog)
                        return string.Empty;
                    if (player != null && player.HeldItem != null)
                        return "Cất vật phẩm trên tay trước khi lấy củi";
                    if (!holdingTongs)
                        return "[E] Cần lấy Kẹp sắt ở cạnh lò để gắp củi";
                    return "[E] Gắp thanh củi bằng kẹp";

                case FurnacePartType.Firebox:
                    if (!IsDoorOpen)
                    {
                        if (IsHotToTouch && !wearingGloves)
                            return $"[E / F] Mở cửa lò (NÓNG {tempInt}°C — Cần Bao tay chống nóng!)";
                        return $"[E / F] Mở cửa lò ({tempInt}°C)";
                    }
                    if (holdingLog)
                        return $"[E] Bỏ củi vào buồng đốt ({tempInt}°C)";
                    return $"Lò: {tempInt}°C ({GetZoneLabel(CurrentZone)}) | [F] Đóng cửa";

                case FurnacePartType.Door:
                    if (holdingLog)
                        return IsDoorOpen ? $"[E] Bỏ củi vào buồng đốt ({tempInt}°C)" : $"[E / F] Mở cửa lò để bỏ củi ({tempInt}°C)";
                    if (IsHotToTouch && !wearingGloves)
                        return $"[E / F] {(IsDoorOpen ? "Đóng" : "Mở")} cửa lò (NÓNG {tempInt}°C — Cần Bao tay chống nóng!)";
                    return IsDoorOpen ? $"[E / F] Đóng cửa lò ({tempInt}°C)" : $"[E / F] Mở cửa lò ({tempInt}°C)";

                case FurnacePartType.Latch:
                    if (holdingLog)
                        return IsDoorOpen ? $"[E] Bỏ củi vào buồng đốt ({tempInt}°C)" : $"[E / F] Mở cửa lò để bỏ củi ({tempInt}°C)";
                    if (IsHotToTouch && !wearingGloves)
                        return $"[E / F] Gạt chốt cửa lò (NÓNG {tempInt}°C — Cần Bao tay chống nóng!)";
                    return IsDoorOpen ? "[E / F] Đóng cửa lò" : "[E / F] Mở cửa lò";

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
                    if (!IsDoorOpen)
                    {
                        if (!CheckGloveSafetyForHotTouch(player)) return;
                        OpenDoor();
                        return;
                    }
                    if (holdingLog)
                        TryFeedFirewood(player);
                    else
                        UIManager.GetOrCreate().ShowNotification($"Nhiệt lò hiện tại: {Mathf.RoundToInt(CurrentTemperatureC)}°C — {GetZoneLabel(CurrentZone)}", ToastType.Info);
                    break;

                case FurnacePartType.Door:
                    if (holdingLog && IsDoorOpen)
                    {
                        TryFeedFirewood(player);
                        return;
                    }
                    if (!CheckGloveSafetyForHotTouch(player)) return;
                    ToggleDoor();
                    break;

                case FurnacePartType.Latch:
                    if (holdingLog && IsDoorOpen)
                    {
                        TryFeedFirewood(player);
                        return;
                    }
                    if (!CheckGloveSafetyForHotTouch(player)) return;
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

        /// <summary>
        /// Enforces heat-resistant gloves whenever touching the hot furnace door/latch/tray.
        /// If bare-handed, triggers crimson burn screen flash, camera recoil, and cancels interaction.
        /// </summary>
        public bool CheckGloveSafetyForHotTouch(PlayerController player, bool forceHot = false)
        {
            if (player == null) return true;
            if (player.IsWearingHeatGloves) return true;
            if (!forceHot && !IsHotToTouch) return true;

            TriggerBurnHazard(player, "BỎNG TAY! Hãy đeo Bao tay chống nóng trên góc bàn inox trước khi chạm lò nóng!");
            return false;
        }

        public static void TriggerBurnHazard(PlayerController player, string message)
        {
            UIManager.GetOrCreate().TriggerBurnFlash(0.55f);
            UIManager.GetOrCreate().ShowNotification(message, ToastType.Error, 3.2f);
            PencilRoomAudio.Instance?.PlayCrackError();
            if (player != null)
            {
                player.AddCameraImpulse(0.026f);
                player.TriggerHandAction(HandActionAnimType.TossDrop, HandPoseType.OpenReach);
            }
        }

        public void TryPickupFirewood(PlayerController player)
        {
            if (player == null) return;
            if (!player.IsHoldingTongs)
            {
                UIManager.GetOrCreate().ShowNotification("Không được dùng tay trần bốc củi! Hãy lấy Kẹp sắt dựng ở cạnh lò trước.", ToastType.Warning, 3.2f);
                PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
                return;
            }
            if (player.IsHoldingFirewood)
            {
                UIManager.GetOrCreate().ShowNotification("Kẹp sắt đang gắp sẵn một thanh củi rồi — hãy bỏ vào buồng đốt!", ToastType.Info);
                return;
            }
            if (player.HeldItem != null)
            {
                UIManager.GetOrCreate().ShowNotification("Hãy đặt vật phẩm đang cầm xuống trước khi gắp củi.", ToastType.Warning);
                return;
            }

            if (player.TryPickupFirewoodLog())
            {
                PlaySoundOrFallback(pickupLogClip, fallbackKind: 3);
                UIManager.GetOrCreate().ShowNotification("Đã gắp thanh củi bằng kẹp sắt — mở cửa lò rồi bỏ vào buồng đốt!", ToastType.Success);
            }
        }

        public void TryFeedFirewood(PlayerController player)
        {
            if (player == null || !player.IsHoldingFirewood) return;

            if (!IsDoorOpen)
            {
                UIManager.GetOrCreate().ShowNotification("Cần mở cửa lò trước khi bỏ củi vào (bấm [F] hoặc mở cửa lò).", ToastType.Warning);
                PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
                return;
            }

            player.ConsumeHeldFirewood();
            FuelTimeRemaining = Mathf.Min(maxFuelSeconds, FuelTimeRemaining + fuelSecondsPerLog);

            // Step target temperature cleanly up by tempStepPerLog (+140°C/log: 185°C Green -> 325°C Yellow -> 465°C Orange -> 605°C Red)
            // and hold rock-steady for full 20 seconds once reached before gradually cooling down!
            float baseTemp = Mathf.Max(CurrentTemperatureC, _targetHoldTempC);
            _targetHoldTempC = Mathf.Min(maxTempC, baseTemp + tempStepPerLog);
            _tempHoldTimer = tempHoldDurationSeconds;
            CurrentTemperatureC = Mathf.Min(_targetHoldTempC, CurrentTemperatureC + instantTempSurgePerLog);

            BurningLogCount = Mathf.Min(burningLogObjects != null ? burningLogObjects.Length : 3, Mathf.Max(1, BurningLogCount + 1));
            SetBurningLogsVisible(BurningLogCount);
            _flarePulse01 = 1f;

            // Burst hot sparks immediately when the log hits the coals
            if (fireFlameParticles != null) fireFlameParticles.Emit(22);
            if (fireEmberParticles != null) fireEmberParticles.Emit(35);

            PlaySoundOrFallback(fireFlareClip, fallbackKind: 4);
            OnFirewoodAdded?.Invoke();

            int targetInt = Mathf.RoundToInt(_targetHoldTempC);
            var targetZone = GetZoneForTemp(_targetHoldTempC);
            ToastType tt = targetZone == FurnaceTempZone.Overheat_Red ? ToastType.Error : ToastType.Success;
            UIManager.GetOrCreate().ShowNotification($"Đã tiếp củi! Nhiệt tăng lên {targetInt}°C — {GetZoneLabel(targetZone)} (giữ ổn định {Mathf.RoundToInt(tempHoldDurationSeconds)}s)", tt, 3.4f);
        }

        // =========================================================================
        // STAGE 4: CHAINED TRAY INSERT & EXTRACT ANIMATION SEQUENCES
        // =========================================================================

        public void StartChainedTrayInsert(Transform trayTransform, Vector3 startWorldPos, Transform slotAnchor, Action onInsertedAndClosed)
        {
            InitializeIfNeeded();
            if (IsAnimating) return;
            StartCoroutine(CoChainedTrayInsert(trayTransform, startWorldPos, slotAnchor, onInsertedAndClosed));
        }

        public void StartChainedTrayExtract(Transform trayTransform, Transform slotAnchor, Action onExtracted)
        {
            InitializeIfNeeded();
            if (IsAnimating) return;
            StartCoroutine(CoChainedTrayExtract(trayTransform, slotAnchor, onExtracted));
        }

        private IEnumerator CoChainedTrayInsert(Transform trayTr, Vector3 startWorldPos, Transform slotAnchor, Action onComplete)
        {
            IsAnimating = true;

            // 1. Open Latch & Door if currently closed
            if (!IsDoorOpen)
                yield return CoOpenDoorInternal();

            // 2. Gloved hands smoothly slide the lead tray from front of door right onto the 3 horizontal iron rack bars!
            if (trayTr != null && slotAnchor != null)
            {
                Vector3 outsidePos = slotAnchor.position + new Vector3(0f, 0.02f, -0.58f);
                Vector3 insidePos = slotAnchor.position + new Vector3(0f, 0.004f, 0.0f);
                float dur = 0.65f;
                float t = 0f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float ease = u * u * (3f - 2f * u);
                    trayTr.position = Vector3.Lerp(Vector3.Lerp(startWorldPos, outsidePos, Mathf.Clamp01(u * 2.2f)), insidePos, ease);
                    yield return null;
                }
                trayTr.position = insidePos;
            }

            PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
            yield return new WaitForSeconds(0.10f);

            // 3. Close Door & Lock Latch cleanly
            yield return CoCloseDoorInternal();

            IsAnimating = false;
            onComplete?.Invoke();
        }

        private IEnumerator CoChainedTrayExtract(Transform trayTr, Transform slotAnchor, Action onComplete)
        {
            IsAnimating = true;

            // 1. Unlatch & Open Door
            if (!IsDoorOpen)
                yield return CoOpenDoorInternal();

            // 2. Gloved hands pull the baked lead tray smoothly out of firebox
            if (trayTr != null && slotAnchor != null)
            {
                Vector3 insidePos = trayTr.position;
                Vector3 outsidePos = slotAnchor.position + new Vector3(0f, 0.02f, -0.58f);
                PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
                float dur = 0.65f;
                float t = 0f;
                while (t < dur)
                {
                    t += Time.deltaTime;
                    float u = Mathf.Clamp01(t / dur);
                    float ease = 1f - Mathf.Pow(1f - u, 3f);
                    trayTr.position = Vector3.Lerp(insidePos, outsidePos, ease);
                    yield return null;
                }
                trayTr.position = outsidePos;
            }

            onComplete?.Invoke();
            yield return new WaitForSeconds(0.15f);

            // 3. Close Door & Lock Latch cleanly behind the tray
            yield return CoCloseDoorInternal();
            IsAnimating = false;
        }

        private IEnumerator CoOpenDoorInternal()
        {
            PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
            if (latchPivot != null)
            {
                Quaternion targetLatch = _latchClosedRot * Quaternion.Euler(latchOpenEuler);
                yield return AnimateLocalRotation(latchPivot, _latchClosedRot, targetLatch, latchOpenDuration, easeOutOnly: false);
            }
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
                    float easeOut = 1f - Mathf.Pow(1f - u, 3f);
                    doorHingePivot.localRotation = Quaternion.SlerpUnclamped(_doorClosedRot, targetDoor, easeOut);
                    _doorOpen01 = easeOut;
                    yield return null;
                }
                doorHingePivot.localRotation = targetDoor;
                _doorOpen01 = 1f;
            }
            IsDoorOpen = true;
            OnDoorOpened?.Invoke();
        }

        private IEnumerator CoCloseDoorInternal()
        {
            if (IsAshDrawerOpen)
            {
                if (ashClueCollider != null) ashClueCollider.enabled = false;
                PlaySoundOrFallback(ashSlideClip, fallbackKind: 2);
                if (ashDrawerTransform != null)
                    yield return AnimateLocalPosition(ashDrawerTransform, ashDrawerTransform.localPosition, _ashClosedLocalPos, ashSlideDuration);
                IsAshDrawerOpen = false;
            }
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
            PlaySoundOrFallback(latchClickClip, fallbackKind: 0);
            if (latchPivot != null)
                yield return AnimateLocalRotation(latchPivot, latchPivot.localRotation, _latchClosedRot, latchCloseDuration, easeOutOnly: false);
            IsDoorOpen = false;
            OnDoorClosed?.Invoke();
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
            float heat01 = Mathf.InverseLerp(ambientTempC, 580f, CurrentTemperatureC);
            float flicker = Mathf.PerlinNoise(_flickerSeed + now * 6.5f, now * 2.1f) * 0.28f
                          + Mathf.Sin(now * 14.3f + _flickerSeed) * 0.08f;

            float boostFactor = 0.55f + heat01 * 1.45f + _flarePulse01 * 0.85f;

            if (firePointLight != null)
            {
                float targetIntensity = (baseLightIntensity * (0.45f + heat01 * 0.85f) + _doorOpen01 * doorOpenLightBonus + heat01 * fueledLightBonus + _flarePulse01 * 3.5f) * (0.86f + flicker);
                firePointLight.intensity = Mathf.Max(0.45f, targetIntensity);
                firePointLight.range = Mathf.Lerp(2.4f, 4.2f, Mathf.Clamp01(_doorOpen01 * 0.5f + heat01 * 0.5f));
                firePointLight.color = IsOverheating
                    ? Color.Lerp(new Color(1.0f, 0.36f, 0.08f), new Color(1.0f, 0.16f, 0.04f), 0.5f + flicker)
                    : Color.Lerp(new Color(0.96f, 0.42f, 0.10f), new Color(1.0f, 0.58f, 0.16f), heat01);
            }

            if (doorSpillLight != null)
            {
                float spillTarget = _doorOpen01 * (1.6f + heat01 * 3.0f + _flarePulse01 * 2.5f) * (0.88f + flicker);
                doorSpillLight.intensity = Mathf.Max(0f, spillTarget);
                doorSpillLight.enabled = _doorOpen01 > 0.02f;
            }

            if (fireFlameParticles != null)
            {
                var em = fireFlameParticles.emission;
                em.rateOverTime = 12f * boostFactor + _doorOpen01 * 6f;
                var main = fireFlameParticles.main;
                main.startSizeMultiplier = Mathf.Lerp(0.08f, 0.22f, Mathf.Clamp01(heat01 * 0.8f + _flarePulse01 * 0.4f));
            }

            if (fireEmberParticles != null)
            {
                var em = fireEmberParticles.emission;
                em.rateOverTime = 6f * boostFactor + _doorOpen01 * 8f;
            }

            if (overheatSmokeParticles != null)
            {
                var em = overheatSmokeParticles.emission;
                em.rateOverTime = IsOverheating ? Mathf.Lerp(10f, 26f, Mathf.InverseLerp(550f, 635f, CurrentTemperatureC)) : 0f;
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
            WorkStation kilnStation,
            ParticleSystem overheatSmokePs = null)
        {
            doorHingePivot = doorPivot;
            latchPivot = latch;
            ashDrawerTransform = ashDrawer;
            ashClueCollider = ashClueCol;
            fireboxCollider = fireboxCol;
            fireFlameParticles = flamePs;
            fireEmberParticles = emberPs;
            overheatSmokeParticles = overheatSmokePs;
            firePointLight = innerFireLight;
            doorSpillLight = spillLight;
            burningLogObjects = burningLogs;
            linkedKilnStation = kilnStation;
        }
#endif
    }
}
