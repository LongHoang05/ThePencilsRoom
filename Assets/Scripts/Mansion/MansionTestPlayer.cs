using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Chapter 7 First-Person Stealth & Exploration controller strictly for MansionMap.unity.
    /// Combines Walk, Sprint, Crouch, Flashlight [F], Interact/Hide [E], Key Inventory, Lore Document Reader,
    /// MansionNoiseBus emission (PlayerFootstep, ObjectDrop [G], PocketWatch [T], DoorSlam [Shift+E]),
    /// live Doctor AI Debug HUD [H], and 4-phase cinematic Impale Stab FX when caught by the Doctor.
    /// Does not touch SampleScene.unity, PencilRoomGameManager, or PlayerController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class MansionTestPlayer : MonoBehaviour
    {
        [Header("Camera & Flashlight")]
        public Transform CameraTransform;
        public Light Flashlight;

        [Header("Movement & Stealth")]
        public float WalkSpeed = 4.2f;
        public float SprintSpeed = 6.8f;
        public float CrouchSpeed = 2.2f;
        public float StandHeight = 1.75f;
        public float CrouchHeight = 1.05f;
        public float StandCamY = 0.72f;
        public float CrouchCamY = 0.28f;
        public float MouseSensitivity = 0.14f;
        public float InteractRange = 2.35f;
        [Tooltip("Tầm với tay để nhặt đồ nhỏ (đồ sứ, chìa khóa, tài liệu) — gần và thực tế hơn tầm mở cửa.")]
        public float ItemPickupRange = 1.85f;

        [Header("Footstep Noise Intervals")]
        public float WalkStepInterval = 0.54f;
        public float SprintStepInterval = 0.32f;

        [Header("Cinematic Death Sequence")]
        [SerializeField] [Range(0.03f, 0.12f)] private float HitStopDuration = 0.07f;
        [SerializeField] [Range(0.01f, 0.15f)] private float HitStopTimeScale = 0.04f;
        [SerializeField] [Range(4f, 24f)] private float CatchZoomFovOffset = 15f;
        [SerializeField] [Range(2f, 20f)] private float ImpactFovPunch = 11f;
        [SerializeField] [Range(0.05f, 0.35f)] private float ImpactShakeIntensity = 0.21f;
        [SerializeField] [Range(0.05f, 0.35f)] private float PulloutShakeIntensity = 0.23f;
        [SerializeField] [Range(0.3f, 1.0f)] private float VignetteMaxAlpha = 0.92f;
        [SerializeField] [Range(0.8f, 4.0f)] private float HeartbeatSpeed = 2.35f;
        [SerializeField] [Range(0.2f, 2.0f)] private float BlackoutDelayAfterPullout = 0.72f;
        [SerializeField] [Range(0.6f, 3.5f)] private float BlackoutDuration = 1.65f;
        [SerializeField] [Range(0.5f, 0.95f)] private float TitleStartBlackAlpha = 0.75f;
        [SerializeField] [Range(0.3f, 2.0f)] private float TitleFadeDuration = 0.85f;
        [SerializeField] [Range(0.1f, 1.5f)] private float PromptDelayAfterTitle = 0.50f;
        [SerializeField] [Range(0.2f, 1.5f)] private float PromptFadeDuration = 0.60f;

        [Header("Death Audio Post-Effect")]
        [SerializeField] [Range(200f, 1500f)] private float LowPassTargetCutoff = 450f;
        [SerializeField] [Range(1f, 12f)] private float LowPassLerpSpeed = 4.5f;
        [SerializeField] [Range(0.0f, 0.25f)] private float BlackoutAudioVolume = 0.05f;

        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsSlamModifierHeld { get; private set; }
        public bool IsHidden => CurrentHidingSpot != null;
        public bool IsReadingDocument { get; private set; }
        public bool IsInClockPuzzle => _activeClockPuzzle != null;
        public bool IsInspectingVisual => _activeVisualInspect != null;
        public bool IsFlashlightOn { get; private set; }
        public MansionHidingSpot CurrentHidingSpot { get; private set; }
        private MansionGrandfatherClock _activeClockPuzzle;
        private MansionDocument _activeVisualInspect;
        private MansionDocument _activeHeldDocument;

        private CharacterController _cc;
        private Camera _playerCam;
        private AudioLowPassFilter _audioLowPass;
        private float _baseListenerVolume = 1f;
        private float _baseFov = 72f;
        private float _yaw;
        private float _pitch;
        private float _hideBaseYaw;
        private float _verticalVel;
        private float _stepTimer;
        private bool _cursorLocked = true;

        private MansionZoneTrigger _currentZone;
        private IMansionInteractable _hoveredInteractable;

        private string _docTitle = "";
        private string _docBody = "";
        private bool _showHeldDocTranscript = false;

        private readonly Dictionary<string, string> _keys = new Dictionary<string, string>();
        private readonly List<string> _keyOrder = new List<string>();

        // Capture & 4-phase Cinematic Impale / Blackout / Eyelids FX state
        private bool _isCaught;
        private bool _stabImpacted;
        private bool _stabPulledOut;
        private bool _canRespawnAfterDeath;
        private float _caughtTimer;
        private float _impactTimer;
        private float _pulloutTimer;
        private float _hitStopRemaining;
        private float _fovKick;
        private float _shakeIntensity;
        private float _currentRollDeg;
        private float _collapseOffsetY;
        private float _blackoutTimer;
        private float _blackAlpha;
        private float _eyelidProgress;
        private float _titleAlpha;
        private float _postTitleTimer;
        private float _promptAlpha;
        private float _lowPassCutoff = 22000f;
        private Texture2D _bloodVignetteTex;
        private Texture2D _blackPixelTex;
        private Texture2D _softBandTex;

        private bool _showAiDebugHud = true;
        private DoctorAIController _trackedDoctor;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector3 _preHidePosition;
        private bool _hasPreHidePosition;
        private MansionInteractHighlighter _highlighter;
        private bool _hasValidPlacementPose;
        private Vector3 _placementPos;
        private Quaternion _placementRot;
        private string _debugAimHitText = "Không";
        private string _minimalPromptText = "";

        private GUIStyle _centeredBold;
        private GUIStyle _docTitleStyle;
        private GUIStyle _docBodyStyle;
        private GUIStyle _smallLabel;
        private GUIStyle _gameOverTitleStyle;
        private GUIStyle _gameOverPromptStyle;
        private GUIStyle _minimalPromptStyle;
        private GUIStyle _minimalKeyStyle;
        private Texture2D _pixelTex;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (CameraTransform == null && Camera.main != null)
                CameraTransform = Camera.main.transform;
            if (CameraTransform != null)
            {
                _playerCam = CameraTransform.GetComponent<Camera>();
                if (_playerCam != null) _baseFov = _playerCam.fieldOfView;

                _audioLowPass = CameraTransform.GetComponent<AudioLowPassFilter>();
                if (_audioLowPass == null)
                    _audioLowPass = CameraTransform.gameObject.AddComponent<AudioLowPassFilter>();
                _audioLowPass.cutoffFrequency = 22000f;
                _audioLowPass.enabled = false;
            }
            if (Flashlight == null && CameraTransform != null)
                Flashlight = CameraTransform.GetComponentInChildren<Light>(true);

            _baseListenerVolume = AudioListener.volume > 0.01f ? AudioListener.volume : 1f;

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            _yaw = transform.eulerAngles.y;
            if (CameraTransform != null)
                _pitch = CameraTransform.localEulerAngles.x;

            if (Flashlight != null)
            {
                IsFlashlightOn = false;
                Flashlight.enabled = false;
                // Use pure light-direction depth bias (shadowNormalBias = 0) so double-sided GLBs with
                // inverted Blender normals (porcelain teacup body & plate center) have ZERO zebra acne
                // AND ZERO self-shadow blackening while still casting crisp shadows onto tables/walls!
                Flashlight.shadowBias = 0.055f;
                Flashlight.shadowNormalBias = 0.0f;
                Flashlight.shadowNearPlane = 0.25f;
            }

            BuildDeathOverlayTextures();

            _highlighter = GetComponent<MansionInteractHighlighter>();
            if (_highlighter == null)
                _highlighter = gameObject.AddComponent<MansionInteractHighlighter>();
        }

        private void OnDisable()
        {
            RestoreGlobalTimeAndAudio();
        }

        private void OnDestroy()
        {
            RestoreGlobalTimeAndAudio();
            if (_bloodVignetteTex != null) Destroy(_bloodVignetteTex);
            if (_blackPixelTex != null) Destroy(_blackPixelTex);
            if (_softBandTex != null) Destroy(_softBandTex);
        }

        private void RestoreGlobalTimeAndAudio()
        {
            if (Time.timeScale != 1f)
                Time.timeScale = 1f;
            AudioListener.volume = _baseListenerVolume;
            if (_audioLowPass != null)
            {
                _audioLowPass.cutoffFrequency = 22000f;
                _audioLowPass.enabled = false;
            }
        }

        private void Start()
        {
            _trackedDoctor = FindAnyObjectByType<DoctorAIController>();
            SetCursorLocked(true);
            if (MansionGameState.Instance != null)
                MansionGameState.Instance.RefreshObjective(this);

            ShowToast("Chapter 7: [WASD] Đi | [Shift] Chạy | [C] Cúi | [F] Đèn | [E] Tương tác/Ẩn | [G] Rơi đồ | [T] Đồng hồ | [H] HUD AI", 7f);
        }

        public bool HasKey(string keyId) => !string.IsNullOrEmpty(keyId) && _keys.ContainsKey(keyId);

        public void AddKey(string keyId, string displayName)
        {
            if (string.IsNullOrEmpty(keyId)) return;
            if (!_keys.ContainsKey(keyId))
            {
                _keys[keyId] = string.IsNullOrEmpty(displayName) ? keyId : displayName;
                _keyOrder.Add(keyId);
            }
        }

        public bool RemoveKey(string keyId)
        {
            if (string.IsNullOrEmpty(keyId) || !_keys.ContainsKey(keyId)) return false;
            _keys.Remove(keyId);
            _keyOrder.Remove(keyId);
            return true;
        }

        public void EnterClockPuzzle(MansionGrandfatherClock clock)
        {
            if (clock == null || _isCaught || IsHidden) return;
            if (MansionBreakableProp.ActiveHeldProp != null)
                MansionBreakableProp.ActiveHeldProp.ReleaseFromHand(throwHard: false);
            IsReadingDocument = false;
            _activeClockPuzzle = clock;
            IsSprinting = false;
            SetCursorLocked(true);
        }

        public void ExitClockPuzzle()
        {
            if (_activeClockPuzzle == null) return;
            var prev = _activeClockPuzzle;
            _activeClockPuzzle = null;
            prev.OnExitPuzzleFocus();

            // Immediately restore first-person camera so player can spin around and flee in 0ms!
            if (CameraTransform != null)
            {
                CameraTransform.localPosition = new Vector3(0f, IsCrouching ? CrouchCamY : StandCamY, 0f);
                CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        public void SetCurrentZone(MansionZoneTrigger z) => _currentZone = z;

        public void ClearCurrentZone(MansionZoneTrigger z)
        {
            if (_currentZone == z) _currentZone = null;
        }

        public void ShowToast(string msg, float sec = 2.6f)
        {
            if (string.IsNullOrWhiteSpace(msg)) return;
            string up = msg.ToUpperInvariant();
            ToastType type = (up.Contains("KHÓA!") || up.Contains("MẤT ĐIỆN") || up.Contains("NGUY HIỂM"))
                ? ToastType.Error
                : ((up.Contains("ĐÃ NHẶT") || up.Contains("ĐÃ MỞ") || up.Contains("ĐÃ KHÔI PHỤC") || up.Contains("THOÁT"))
                    ? ToastType.Success
                    : ToastType.Info);
            UIManager.GetOrCreate().ShowNotification(msg, type, Mathf.Clamp(sec, 2.2f, 4.0f));
        }

        public void ShowSubtitle(string text, float sec = -1f, string speaker = "#07")
        {
            UIManager.GetOrCreate().ShowSubtitle(text, sec, speaker);
        }

        public void OpenDocument(string title, string body, MansionDocument heldDoc = null)
        {
            ExitVisualInspect();
            if (_activeHeldDocument != null && _activeHeldDocument != heldDoc)
                _activeHeldDocument.EndHoldInHand();

            if (heldDoc != null && MansionBreakableProp.ActiveHeldProp != null)
                MansionBreakableProp.ActiveHeldProp.ReleaseFromHand(throwHard: false);

            _activeHeldDocument = heldDoc;
            _showHeldDocTranscript = false;
            _docTitle = title;
            _docBody = body;
            IsReadingDocument = true;
        }

        public void CloseDocument()
        {
            if (_activeHeldDocument != null)
            {
                _activeHeldDocument.EndHoldInHand();
                _activeHeldDocument = null;
            }
            IsReadingDocument = false;
        }

        public void EnterVisualInspect(MansionDocument visualDoc)
        {
            if (visualDoc == null || _isCaught || IsHidden) return;
            CloseDocument();
            ExitClockPuzzle();
            _activeVisualInspect = visualDoc;
            IsSprinting = false;
            SetCursorLocked(true);
        }

        public void ExitVisualInspect()
        {
            if (_activeVisualInspect == null) return;
            _activeVisualInspect = null;
            if (CameraTransform != null)
            {
                CameraTransform.localPosition = new Vector3(0f, IsCrouching ? CrouchCamY : StandCamY, 0f);
                CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        public void EnterHiding(MansionHidingSpot spot)
        {
            if (spot == null) return;
            if (MansionBreakableProp.ActiveHeldProp != null)
                MansionBreakableProp.ActiveHeldProp.ReleaseFromHand(throwHard: false);
            _preHidePosition = transform.position;
            _hasPreHidePosition = true;

            CurrentHidingSpot = spot;
            IsCrouching = false;
            IsSprinting = false;
            _verticalVel = 0f;

            // Turn off flashlight automatically while hiding for stealth immersion
            if (Flashlight != null && IsFlashlightOn)
            {
                IsFlashlightOn = false;
                Flashlight.enabled = false;
            }

            _cc.enabled = false;
            _cc.height = StandHeight;

            Vector3 hidePos = spot.GetHidePosition();
            // Spot origin / HidePoint is placed on the floor surface; lift to CharacterController center height
            float footToCenter = (StandHeight * 0.5f) - _cc.center.y;
            if (spot.HidePoint == null || Mathf.Abs(hidePos.y - spot.transform.position.y) < 0.25f)
                hidePos.y = spot.transform.position.y + footToCenter + 0.04f;

            transform.position = hidePos;
            _hideBaseYaw = spot.GetHideRotation().eulerAngles.y;
            _yaw = _hideBaseYaw;
            _pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (CameraTransform != null)
                CameraTransform.localPosition = new Vector3(0f, StandCamY - 0.12f, 0f);
            Physics.SyncTransforms();

            ShowToast($"Đang ẩn nấp trong {spot.SpotLabel}. Bấm [E] để bước ra.", 2.6f);
        }

        public void ExitHiding()
        {
            if (CurrentHidingSpot == null) return;
            MansionHidingSpot spot = CurrentHidingSpot;
            string label = spot.SpotLabel;
            spot.ForceReleaseOccupant();
            CurrentHidingSpot = null;

            PlacePlayerSafelyOutsideSpot(spot);
            ShowToast($"Đã bước ra khỏi {label}.", 2.0f);
        }

        private void PlacePlayerSafelyOutsideSpot(MansionHidingSpot spot)
        {
            _cc.enabled = false;
            _cc.height = StandHeight;
            _verticalVel = 0f;

            Vector3 safePos = ResolveSafeExitPosition(spot);
            transform.position = safePos;
            if (CameraTransform != null)
                CameraTransform.localPosition = new Vector3(0f, StandCamY, 0f);
            Physics.SyncTransforms();
            _cc.enabled = true;
        }

        private Vector3 ResolveSafeExitPosition(MansionHidingSpot spot)
        {
            float footToCenter = (StandHeight * 0.5f) - _cc.center.y;
            float baseFloorY = spot != null ? spot.transform.position.y : transform.position.y - footToCenter;

            // 1) Try the spot's explicit ExitPoint (or forward offset), lifted safely onto the floor surface
            if (spot != null)
            {
                Vector3 candidate = spot.GetExitPosition();
                if (TrySnapStandingPositionToFloor(candidate, baseFloorY, footToCenter, spot.transform, out Vector3 snapped))
                    return snapped;
            }

            // 2) Fallback: the exact spot where the player was safely standing right before pressing [E] to hide
            if (_hasPreHidePosition)
            {
                if (TrySnapStandingPositionToFloor(_preHidePosition, baseFloorY, footToCenter, spot != null ? spot.transform : null, out Vector3 preSnapped))
                    return preSnapped;
                return new Vector3(_preHidePosition.x, Mathf.Max(_preHidePosition.y, baseFloorY + footToCenter + 0.08f), _preHidePosition.z);
            }

            return new Vector3(transform.position.x, baseFloorY + footToCenter + 0.08f, transform.position.z);
        }

        private bool TrySnapStandingPositionToFloor(Vector3 xzPos, float expectedFloorY, float footToCenter, Transform ignoreRoot, out Vector3 result)
        {
            result = new Vector3(xzPos.x, expectedFloorY + footToCenter + 0.08f, xzPos.z);

            // Raycast downward from waist/head height to verify there is solid floor underneath
            Vector3 rayStart = new Vector3(xzPos.x, expectedFloorY + 1.5f, xzPos.z);
            var hits = Physics.RaycastAll(rayStart, Vector3.down, 2.5f, ~0, QueryTriggerInteraction.Ignore);
            float bestFloorY = float.NegativeInfinity;
            for (int i = 0; i < hits.Length; i++)
            {
                Transform h = hits[i].transform;
                if (h == null || h == transform || h.IsChildOf(transform)) continue;
                if (ignoreRoot != null && (h == ignoreRoot || h.IsChildOf(ignoreRoot))) continue;
                if (hits[i].point.y <= expectedFloorY + 0.45f && hits[i].point.y > bestFloorY)
                    bestFloorY = hits[i].point.y;
            }

            if (float.IsNegativeInfinity(bestFloorY))
                return false;

            Vector3 standCenter = new Vector3(xzPos.x, bestFloorY + footToCenter + 0.08f, xzPos.z);

            // Check that the standing capsule does not overlap a wall or closet collider
            float capRadius = Mathf.Max(0.22f, _cc.radius - 0.04f);
            Vector3 pBottom = standCenter - Vector3.up * (StandHeight * 0.5f - capRadius - 0.04f);
            Vector3 pTop = standCenter + Vector3.up * (StandHeight * 0.5f - capRadius - 0.04f);
            var overlaps = Physics.OverlapCapsule(pBottom, pTop, capRadius, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < overlaps.Length; i++)
            {
                Transform o = overlaps[i].transform;
                if (o == null || o == transform || o.IsChildOf(transform)) continue;
                return false;
            }

            result = standCenter;
            return true;
        }

        public void OnCaughtByDoctor(DoctorAIController doctor)
        {
            // If player was caught inside a hiding spot, pull them safely onto the floor facing the Doctor's stab!
            if (CurrentHidingSpot != null)
            {
                MansionHidingSpot spot = CurrentHidingSpot;
                spot.ForceReleaseOccupant();
                CurrentHidingSpot = null;
                PlacePlayerSafelyOutsideSpot(spot);
            }

            if (MansionBreakableProp.ActiveHeldProp != null)
                MansionBreakableProp.ActiveHeldProp.ReleaseFromHand(throwHard: false);

            ExitClockPuzzle();
            ExitVisualInspect();
            CloseDocument();
            _trackedDoctor = doctor;
            _isCaught = true;
            _stabImpacted = false;
            _stabPulledOut = false;
            _canRespawnAfterDeath = false;
            _caughtTimer = 0f;
            _impactTimer = 0f;
            _pulloutTimer = 0f;
            _hitStopRemaining = 0f;
            _fovKick = 0f;
            _shakeIntensity = 0.018f;
            _currentRollDeg = 0f;
            _collapseOffsetY = 0f;
            _blackoutTimer = 0f;
            _blackAlpha = 0f;
            _eyelidProgress = 0f;
            _titleAlpha = 0f;
            _postTitleTimer = 0f;
            _promptAlpha = 0f;
            _lowPassCutoff = 22000f;
            RestoreGlobalTimeAndAudio();
            SetCursorLocked(false);
        }

        public void OnDoctorStabImpact(DoctorAIController doctor)
        {
            if (!_isCaught) return;
            _stabImpacted = true;
            _impactTimer = 0f;
            _shakeIntensity = ImpactShakeIntensity;
            _fovKick = ImpactFovPunch;

            // Brief cinematic hit-stop (~0.07s) — DoctorAnimationDriver uses Time.deltaTime so stab & pullout stay 100% in sync!
            if (HitStopDuration > 0.005f)
            {
                _hitStopRemaining = HitStopDuration;
                Time.timeScale = HitStopTimeScale;
            }

            // Enable muffled stunned hearing low-pass filter on main camera
            if (_audioLowPass != null)
            {
                _lowPassCutoff = 22000f;
                _audioLowPass.cutoffFrequency = _lowPassCutoff;
                _audioLowPass.enabled = true;
            }

            SpawnBloodBurst3D(isPullout: false);
        }

        public void OnDoctorStabPullout(DoctorAIController doctor)
        {
            if (!_isCaught) return;
            _stabPulledOut = true;
            _pulloutTimer = 0f;
            _shakeIntensity = PulloutShakeIntensity;
            _fovKick = ImpactFovPunch * 0.55f;
            SpawnBloodBurst3D(isPullout: true);
        }

        private void RespawnPlayerAndDoctor()
        {
            if (MansionBreakableProp.ActiveHeldProp != null)
                MansionBreakableProp.ActiveHeldProp.ReleaseFromHand(throwHard: false);

            if (CurrentHidingSpot != null)
            {
                CurrentHidingSpot.ForceReleaseOccupant();
                CurrentHidingSpot = null;
            }

            ExitClockPuzzle();
            ExitVisualInspect();
            CloseDocument();
            RestoreGlobalTimeAndAudio();

            _isCaught = false;
            _stabImpacted = false;
            _stabPulledOut = false;
            _canRespawnAfterDeath = false;
            _caughtTimer = 0f;
            _impactTimer = 0f;
            _pulloutTimer = 0f;
            _hitStopRemaining = 0f;
            _fovKick = 0f;
            _shakeIntensity = 0f;
            _currentRollDeg = 0f;
            _collapseOffsetY = 0f;
            _blackoutTimer = 0f;
            _blackAlpha = 0f;
            _eyelidProgress = 0f;
            _titleAlpha = 0f;
            _postTitleTimer = 0f;
            _promptAlpha = 0f;
            _lowPassCutoff = 22000f;
            IsCrouching = false;
            IsSprinting = false;
            IsReadingDocument = false;

            _cc.enabled = false;
            _cc.height = StandHeight;
            transform.position = _spawnPosition;
            transform.rotation = _spawnRotation;
            _yaw = _spawnRotation.eulerAngles.y;
            _pitch = 0f;
            _verticalVel = 0f;
            _cc.enabled = true;

            if (CameraTransform != null)
            {
                CameraTransform.localPosition = new Vector3(0f, StandCamY, 0f);
                CameraTransform.localRotation = Quaternion.identity;
            }
            if (_playerCam != null)
                _playerCam.fieldOfView = _baseFov;

            if (_trackedDoctor == null) _trackedDoctor = FindAnyObjectByType<DoctorAIController>();
            if (_trackedDoctor != null) _trackedDoctor.ResetAI();

            SetCursorLocked(true);
            ShowToast("Đã đặt lại vị trí Người chơi và Giáo sư!", 2.5f);
        }

        private void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (_trackedDoctor == null)
                _trackedDoctor = FindAnyObjectByType<DoctorAIController>();

            if (kb != null && kb.hKey.wasPressedThisFrame)
                _showAiDebugHud = !_showAiDebugHud;

            if (_isCaught)
            {
                if (_highlighter != null)
                {
                    _highlighter.ClearHighlight();
                    _highlighter.ClearPlacementGhost();
                }
                UIManager.Instance?.HideInteractPrompt();
                UpdateCaughtStabSequence(Time.unscaledDeltaTime);
                if (_canRespawnAfterDeath && kb != null && kb.rKey.wasPressedThisFrame)
                    RespawnPlayerAndDoctor();
                return;
            }

            if (kb != null && kb.rKey.wasPressedThisFrame && !IsReadingDocument && _activeClockPuzzle == null && _activeVisualInspect == null)
            {
                RespawnPlayerAndDoctor();
                return;
            }

            // Pure visual close-up inspection (e.g., Dining Oil Painting — NO text popup, player observes artwork themselves!)
            if (_activeVisualInspect != null)
            {
                if (_highlighter != null)
                {
                    _highlighter.ClearHighlight();
                    _highlighter.ClearPlacementGhost();
                }
                UIManager.Instance?.HideInteractPrompt();

                if (kb != null && kb.fKey.wasPressedThisFrame && Flashlight != null)
                {
                    IsFlashlightOn = !IsFlashlightOn;
                    Flashlight.enabled = IsFlashlightOn;
                }

                if (CameraTransform != null)
                {
                    _activeVisualInspect.GetVisualInspectCameraPose(out Vector3 targetCamPos, out Quaternion targetCamRot);
                    CameraTransform.position = Vector3.Lerp(CameraTransform.position, targetCamPos, Time.deltaTime * 10f);
                    CameraTransform.rotation = Quaternion.Slerp(CameraTransform.rotation, targetCamRot, Time.deltaTime * 10f);
                }

                bool exitInspect = (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)) ||
                                   (mouse != null && mouse.rightButton.wasPressedThisFrame);
                if (exitInspect)
                    ExitVisualInspect();
                return;
            }

            // Real-time Grandfather Clock dial focus mode (NO time freeze — Doctor AI keeps moving!)
            if (_activeClockPuzzle != null)
            {
                if (_highlighter != null)
                {
                    _highlighter.ClearHighlight();
                    _highlighter.ClearPlacementGhost();
                }
                UIManager.Instance?.HideInteractPrompt();

                // Allow [F] flashlight toggle even while inspecting the dial in the dark!
                if (kb != null && kb.fKey.wasPressedThisFrame && Flashlight != null)
                {
                    IsFlashlightOn = !IsFlashlightOn;
                    Flashlight.enabled = IsFlashlightOn;
                }

                // Smoothly frame camera onto the oblique close-up of Clock_Dial
                if (CameraTransform != null)
                {
                    _activeClockPuzzle.GetPuzzleCameraPose(out Vector3 targetCamPos, out Quaternion targetCamRot);
                    CameraTransform.position = Vector3.Lerp(CameraTransform.position, targetCamPos, Time.deltaTime * 11f);
                    CameraTransform.rotation = Quaternion.Slerp(CameraTransform.rotation, targetCamRot, Time.deltaTime * 11f);
                }

                _activeClockPuzzle.UpdatePuzzleInput(kb, mouse);
                return;
            }

            // Reading document (supports holding physical 3D notebook in hand right in front of the camera!)
            if (IsReadingDocument)
            {
                if (_highlighter != null)
                {
                    _highlighter.ClearHighlight();
                    _highlighter.ClearPlacementGhost();
                }
                UIManager.Instance?.HideInteractPrompt();

                if (kb != null && kb.fKey.wasPressedThisFrame && Flashlight != null)
                {
                    IsFlashlightOn = !IsFlashlightOn;
                    Flashlight.enabled = IsFlashlightOn;
                }

                if (_activeHeldDocument != null && kb != null && kb.tabKey.wasPressedThisFrame)
                    _showHeldDocTranscript = !_showHeldDocTranscript;

                if (_activeHeldDocument != null && CameraTransform != null)
                    _activeHeldDocument.UpdateHeldTransform(CameraTransform, Time.deltaTime);

                bool closeDoc = (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) ||
                                (mouse != null && mouse.rightButton.wasPressedThisFrame);
                if (closeDoc)
                    CloseDocument();
                return;
            }

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                SetCursorLocked(!_cursorLocked);
            if (!_cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);

            // Flashlight toggle [F]
            if (kb != null && kb.fKey.wasPressedThisFrame && Flashlight != null && !IsHidden)
            {
                IsFlashlightOn = !IsFlashlightOn;
                Flashlight.enabled = IsFlashlightOn;
            }

            // Held breakable porcelain controls: [G] or Left Click throws & smashes; [Q] drops freely; Right Click places down if valid surface
            if (MansionBreakableProp.ActiveHeldProp != null && !IsHidden)
            {
                if ((kb != null && kb.gKey.wasPressedThisFrame) || (_cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame))
                {
                    MansionBreakableProp.ActiveHeldProp.ReleaseFromHand(throwHard: true);
                    _hasValidPlacementPose = false;
                    if (_highlighter != null) _highlighter.ClearPlacementGhost();
                }
                else if (kb != null && kb.qKey.wasPressedThisFrame)
                {
                    MansionBreakableProp.ActiveHeldProp.ReleaseFromHand(throwHard: false);
                    _hasValidPlacementPose = false;
                    if (_highlighter != null) _highlighter.ClearPlacementGhost();
                }
                else if (_cursorLocked && mouse != null && mouse.rightButton.wasPressedThisFrame && _hasValidPlacementPose)
                {
                    MansionBreakableProp.ActiveHeldProp.PlaceOnSurface(_placementPos, _placementRot);
                    _hasValidPlacementPose = false;
                    if (_highlighter != null) _highlighter.ClearPlacementGhost();
                }
            }
            // [G] emit ObjectDrop sound for testing Hearing Detection (when not holding a porcelain prop)
            else if (kb != null && kb.gKey.wasPressedThisFrame && !IsHidden)
            {
                Vector3 dropPos = transform.position + transform.forward * 1.1f;
                MansionNoiseBus.ObjectDrop(dropPos, gameObject);
                if (MansionGameState.Instance != null) MansionGameState.Instance.EmitNoise(dropPos, 15f);
                ShowToast("Phát tiếng ĐỒ VẬT RƠI (ObjectDrop)!", 2.2f);
            }

            // [T] emit PocketWatch sound for testing Hearing Detection
            if (kb != null && kb.tKey.wasPressedThisFrame)
            {
                MansionNoiseBus.PocketWatch(transform.position, gameObject);
                if (MansionGameState.Instance != null) MansionGameState.Instance.EmitNoise(transform.position, 16f);
                ShowToast("Phát tiếng ĐỒNG HỒ QUẢ QUÝT (PocketWatch)!", 2.2f);
            }

            // Debug shortcut [K] to test all doors quickly
            if (kb != null && kb.kKey.wasPressedThisFrame)
            {
                AddKey("LibraryKey", "Chìa khóa Thư Viện");
                AddKey("MotherKey", "Chìa khóa Phòng Mẹ");
                AddKey("DoctorKey", "Chìa khóa Phòng Giáo Sư");
                AddKey("LabKey", "Chìa khóa Phòng Thí Nghiệm");
                AddKey("SonRoomKey", "Chìa khóa Phòng Con Trai");
                AddKey("MainGateKey", "Chìa khóa Cửa Thoát Hiểm");
                if (MansionGameState.Instance != null) MansionGameState.Instance.RefreshObjective(this);
                ShowToast("[TEST] Đã cấp toàn bộ 6 Chìa Khóa!", 3f);
            }

            // Camera Look
            if (_cursorLocked && mouse != null)
            {
                Vector2 md = mouse.delta.ReadValue();
                _yaw += md.x * MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - md.y * MouseSensitivity, -80f, 80f);

                if (IsHidden)
                {
                    float delta = Mathf.DeltaAngle(_hideBaseYaw, _yaw);
                    delta = Mathf.Clamp(delta, -42f, 42f);
                    _yaw = _hideBaseYaw + delta;
                    _pitch = Mathf.Clamp(_pitch, -28f, 28f);
                }

                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                if (CameraTransform != null)
                    CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            // If hidden inside closet/wardrobe, only allow [E] to exit
            if (IsHidden)
            {
                if (_highlighter != null)
                {
                    _highlighter.ClearHighlight();
                    _highlighter.ClearPlacementGhost();
                }
                _hoveredInteractable = CurrentHidingSpot;
                UIManager.Instance?.HideInteractPrompt();
                _minimalPromptText = CleanMinimalPrompt(CurrentHidingSpot.GetInteractPrompt(this));
                if (kb != null && kb.eKey.wasPressedThisFrame)
                    CurrentHidingSpot.Interact(this);
                return;
            }

            // Crouch toggle [C] or [Left Ctrl]
            if (kb != null && (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame))
                IsCrouching = !IsCrouching;

            float targetHeight = IsCrouching ? CrouchHeight : StandHeight;
            _cc.height = Mathf.Lerp(_cc.height, targetHeight, Time.deltaTime * 10f);
            if (CameraTransform != null)
            {
                float targetCamY = IsCrouching ? CrouchCamY : StandCamY;
                Vector3 lp = CameraTransform.localPosition;
                lp.x = Mathf.Lerp(lp.x, 0f, Time.deltaTime * 12f);
                lp.y = Mathf.Lerp(lp.y, targetCamY, Time.deltaTime * 10f);
                lp.z = Mathf.Lerp(lp.z, 0f, Time.deltaTime * 12f);
                CameraTransform.localPosition = lp;
            }

            // Movement
            Vector2 move = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;
            }

            bool isMoving = move.sqrMagnitude > 0.01f;
            IsSlamModifierHeld = kb != null && kb.leftShiftKey.isPressed;
            IsSprinting = !IsCrouching && isMoving && IsSlamModifierHeld;

            Vector3 moveDir = transform.forward * move.y + transform.right * move.x;
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
            float spd = IsCrouching ? CrouchSpeed : (IsSprinting ? SprintSpeed : WalkSpeed);

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel -= 18f * Time.deltaTime;
            _cc.Move((moveDir * spd + Vector3.up * _verticalVel) * Time.deltaTime);

            // Emit footstep noise for Doctor Hearing Detection (silent when crouching!)
            if (isMoving && _cc.isGrounded && !IsCrouching)
            {
                _stepTimer -= Time.deltaTime;
                if (_stepTimer <= 0f)
                {
                    _stepTimer = IsSprinting ? SprintStepInterval : WalkStepInterval;
                    MansionNoiseBus.PlayerFootstep(transform.position, isRunning: IsSprinting, source: gameObject);
                    if (IsSprinting && MansionGameState.Instance != null)
                        MansionGameState.Instance.EmitNoise(transform.position, 10.5f);
                }
            }
            else
            {
                _stepTimer = 0.12f;
            }

            // Smart interactable targeting (exact center raycast + gentle magnetic aim-assist for small props on shelves!)
            _hoveredInteractable = FindHoveredInteractable();

            // Update white outline hover highlight & live translucent placement ghost
            UpdateHoverOutlineAndPlacementGhost();

            // Render ultra-minimal AAA horror prompt directly below crosshair (NEVER show clunky grey UIManager pill!)
            UIManager.Instance?.HideInteractPrompt();
            _minimalPromptText = "";

            var activeHeldPrompt = MansionBreakableProp.ActiveHeldProp;
            if (activeHeldPrompt != null)
            {
                bool isDirectMechanism = _hoveredInteractable is MansionClockWeightHook ||
                                         _hoveredInteractable is MansionClockDialInteract ||
                                         _hoveredInteractable is MansionDiningTableSlot ||
                                         _hoveredInteractable is MansionVintageRadio ||
                                         _hoveredInteractable is MansionCabinetPart ||
                                         _hoveredInteractable is MansionDoor;
                if (isDirectMechanism)
                    _minimalPromptText = CleanMinimalPrompt(_hoveredInteractable.GetInteractPrompt(this));
            }
            else if (_hoveredInteractable != null)
            {
                _minimalPromptText = CleanMinimalPrompt(_hoveredInteractable.GetInteractPrompt(this));
            }

            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                var heldProp = MansionBreakableProp.ActiveHeldProp;
                if (heldProp != null)
                {
                    // While carrying a prop (including Quả Tạ Đồng!), allow [E] to hang it on the clock hook,
                    // open/close doors or cabinet doors; otherwise [E] places cleanly on a flat surface or drops gently!
                    if (_hoveredInteractable is MansionClockWeightHook ||
                        _hoveredInteractable is MansionClockDialInteract ||
                        _hoveredInteractable is MansionDiningTableSlot ||
                        _hoveredInteractable is MansionVintageRadio ||
                        _hoveredInteractable is MansionCabinetPart ||
                        _hoveredInteractable is MansionDoor)
                    {
                        _hoveredInteractable.Interact(this);
                        _hasValidPlacementPose = false;
                        if (_highlighter != null) _highlighter.ClearPlacementGhost();
                    }
                    else if (_hasValidPlacementPose)
                    {
                        heldProp.PlaceOnSurface(_placementPos, _placementRot);
                        _hasValidPlacementPose = false;
                        if (_highlighter != null) _highlighter.ClearPlacementGhost();
                    }
                    else
                    {
                        heldProp.ReleaseFromHand(throwHard: false);
                    }
                }
                else if (_hoveredInteractable != null)
                {
                    _hoveredInteractable.Interact(this);
                    if (_highlighter != null) _highlighter.ClearHighlight();
                }
            }
        }

        private IMansionInteractable FindHoveredInteractable()
        {
            _debugAimHitText = "Không";
            if (CameraTransform == null) return null;

            Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
            float doorMaxDist = Mathf.Clamp(InteractRange, 1.5f, 2.45f);
            float itemMaxDist = Mathf.Clamp(ItemPickupRange, 1.2f, doorMaxDist);

            // 1. Multi-hit center raycast sorted by distance:
            //    skips player self-colliders & non-interactable triggers (like room Zone triggers!)
            //    so invisible triggers can NEVER block picking up items on shelves.
            var directHits = Physics.RaycastAll(ray, doorMaxDist, ~0, QueryTriggerInteraction.Collide);
            if (directHits != null && directHits.Length > 0)
            {
                System.Array.Sort(directHits, (a, b) => a.distance.CompareTo(b.distance));
                for (int i = 0; i < directHits.Length; i++)
                {
                    Collider c = directHits[i].collider;
                    if (c == null) continue;
                    Transform t = c.transform;
                    if (t == transform || t.IsChildOf(transform)) continue;

                    var inter = c.GetComponentInParent<IMansionInteractable>();
                    if (inter is MansionBreakableProp bpSelf && (bpSelf.IsHeld || bpSelf.IsBroken))
                        continue;

                    // Ignore invisible non-interactable triggers (room zone triggers, audio triggers, etc.)
                    if (c.isTrigger && inter == null)
                        continue;

                    _debugAimHitText = $"{c.gameObject.name} ({directHits[i].distance:F2}m)";

                    if (inter != null)
                    {
                        bool isSmallItem = inter is MansionBreakableProp ||
                                           inter is MansionPickupItem ||
                                           inter is MansionDocument;
                        if (isSmallItem && directHits[i].distance > itemMaxDist)
                            return null; // Too far to pick up by hand — walk closer!
                        return inter;
                    }

                    // Hit a solid non-interactable surface (e.g. wooden shelf or cabinet backwall); fall through to aim-assist!
                    break;
                }
            }

            // 2. Magnetic SphereCast aim-assist for small props (teacups, thin plates, teapots, keys, notes)
            //    strictly within arm's-length ItemPickupRange!
            var sphereHits = Physics.SphereCastAll(ray, 0.10f, itemMaxDist, ~0, QueryTriggerInteraction.Collide);
            if (sphereHits == null || sphereHits.Length == 0) return null;

            IMansionInteractable best = null;
            float bestScore = float.PositiveInfinity;

            for (int i = 0; i < sphereHits.Length; i++)
            {
                Collider col = sphereHits[i].collider;
                if (col == null) continue;
                Transform ct = col.transform;
                if (ct == transform || ct.IsChildOf(transform)) continue;

                var interactable = col.GetComponentInParent<IMansionInteractable>();
                if (interactable == null) continue;

                bool isSmallProp = interactable is MansionBreakableProp ||
                                   interactable is MansionPickupItem ||
                                   interactable is MansionDocument;
                if (!isSmallProp) continue;

                if (interactable is MansionBreakableProp bp && (bp.IsHeld || bp.IsBroken)) continue;

                Vector3 targetCenter = col.bounds.center;
                Vector3 toTarget = targetCenter - ray.origin;
                float dist = toTarget.magnitude;
                if (dist > itemMaxDist || dist < 0.05f) continue;

                float angle = Vector3.Angle(ray.direction, toTarget / dist);
                if (angle > 9.5f) continue;

                // Clean line-of-sight check: blocks grabbing through closed cabinet doors or solid walls,
                // while ignoring triggers, player capsule, thin shelf lips, and neighboring cups.
                if (IsBlockedByClosedDoorOrWall(ray.origin, toTarget / dist, dist, interactable))
                    continue;

                float score = angle * 1.3f + dist * 0.55f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = interactable;
                }
            }

            if (best is Component bestComp)
                _debugAimHitText = $"[Hỗ trợ] {bestComp.gameObject.name}";

            return best;
        }

        private bool IsBlockedByClosedDoorOrWall(Vector3 origin, Vector3 dir, float targetDist, IMansionInteractable target)
        {
            var hits = Physics.RaycastAll(origin, dir, targetDist, ~0, QueryTriggerInteraction.Ignore);
            if (hits == null || hits.Length == 0) return false;
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            for (int i = 0; i < hits.Length; i++)
            {
                Collider c = hits[i].collider;
                if (c == null) continue;
                Transform t = c.transform;
                if (t == transform || t.IsChildOf(transform)) continue;

                var owner = c.GetComponentInParent<IMansionInteractable>();
                if (ReferenceEquals(owner, target))
                    return false; // Reached target cleanly!

                // Closed glass/wood cabinet door or closed room door strictly blocks grabbing items behind it
                if (owner is MansionCabinetPart cabPart)
                {
                    if (!cabPart.IsOpen) return true;
                    continue;
                }
                if (owner is MansionDoor door)
                {
                    if (!door.IsOpen) return true;
                    continue;
                }

                // Adjacent small breakable prop does not falsely hide another prop right behind it
                if (owner is MansionBreakableProp)
                    continue;

                // If it's a solid wall/structure well in front of target (more than 12cm before target), block it
                if (hits[i].distance < targetDist - 0.12f)
                    return true;
            }

            return false;
        }

        private void UpdateHoverOutlineAndPlacementGhost()
        {
            if (_highlighter == null) return;

            var heldProp = MansionBreakableProp.ActiveHeldProp;
            if (heldProp != null)
            {
                _highlighter.ClearHighlight();

                bool aimingDoor = _hoveredInteractable is MansionCabinetPart ||
                                  _hoveredInteractable is MansionDoor ||
                                  _hoveredInteractable is MansionDiningTableSlot ||
                                  _hoveredInteractable is MansionClockWeightHook;
                if (!aimingDoor && heldProp.TryGetPlacementPose(CameraTransform, transform, out _placementPos, out _placementRot))
                {
                    _hasValidPlacementPose = true;
                    _highlighter.UpdatePlacementGhost(heldProp, true, _placementPos, _placementRot);
                }
                else
                {
                    _hasValidPlacementPose = false;
                    _highlighter.ClearPlacementGhost();
                }
                return;
            }

            _hasValidPlacementPose = false;
            _highlighter.ClearPlacementGhost();

            // Crisp white silhouette outline when hovering pickable/breakable items (porcelain, keys, notes, switches)
            GameObject outlineTarget = null;
            if (_hoveredInteractable is Component comp)
            {
                if (_hoveredInteractable is MansionBreakableProp ||
                    _hoveredInteractable is MansionPickupItem ||
                    _hoveredInteractable is MansionDocument ||
                    _hoveredInteractable is MansionPowerSwitch)
                {
                    outlineTarget = comp.gameObject;
                }
            }
            _highlighter.SetHighlightedTarget(outlineTarget);
        }

        private void UpdateCaughtStabSequence(float unscaledDt)
        {
            // 1. Release crisp hit-stop using unscaled time
            if (_hitStopRemaining > 0f)
            {
                _hitStopRemaining -= unscaledDt;
                if (_hitStopRemaining <= 0f)
                {
                    _hitStopRemaining = 0f;
                    Time.timeScale = 1f;
                }
            }

            _caughtTimer += unscaledDt;
            if (_stabImpacted) _impactTimer += unscaledDt;
            if (_stabPulledOut) _pulloutTimer += unscaledDt;

            // 2. Audio post-effect: drop LowPass cutoff to ~450Hz (muffled stunned hearing) after impact
            if (_stabImpacted && _audioLowPass != null)
            {
                _lowPassCutoff = Mathf.Lerp(_lowPassCutoff, LowPassTargetCutoff, unscaledDt * LowPassLerpSpeed);
                _audioLowPass.cutoffFrequency = _lowPassCutoff;
            }

            // 3. Blackout, Eyelid Closing (with subtle faint re-open flutter), Volume Dim & Game Over Text Rhythm
            if (_stabPulledOut && _pulloutTimer >= BlackoutDelayAfterPullout)
            {
                _canRespawnAfterDeath = true;
                _blackoutTimer += unscaledDt;
                float rawT = Mathf.Clamp01(_blackoutTimer / Mathf.Max(0.25f, BlackoutDuration));

                // Smooth fade to pure black
                _blackAlpha = Mathf.SmoothStep(0f, 1f, rawT);

                // Eyelid curve: closes to ~0.58 (0..0.40), faintly flutters back to ~0.42 (0.40..0.56), then seals shut to 1.0 (0.56..1.0)
                if (rawT < 0.40f)
                {
                    _eyelidProgress = Mathf.SmoothStep(0f, 0.58f, rawT / 0.40f);
                }
                else if (rawT < 0.56f)
                {
                    float f = (rawT - 0.40f) / 0.16f;
                    _eyelidProgress = Mathf.Lerp(0.58f, 0.42f, Mathf.Sin(f * Mathf.PI * 0.5f));
                }
                else
                {
                    float f = (rawT - 0.56f) / 0.44f;
                    _eyelidProgress = Mathf.SmoothStep(0.42f, 1.0f, f);
                }

                // Fade ambient/world audio down to eerie near-silence as darkness seals in
                float targetVol = Mathf.Lerp(_baseListenerVolume, BlackoutAudioVolume, _blackAlpha);
                AudioListener.volume = Mathf.Lerp(AudioListener.volume, targetVol, unscaledDt * 5f);

                // Fade in main title ONLY after blackout reaches >= 75%
                if (_blackAlpha >= TitleStartBlackAlpha)
                {
                    _titleAlpha = Mathf.MoveTowards(_titleAlpha, 1f, unscaledDt / Mathf.Max(0.15f, TitleFadeDuration));
                    if (_titleAlpha >= 0.99f)
                    {
                        _postTitleTimer += unscaledDt;
                        if (_postTitleTimer >= PromptDelayAfterTitle)
                            _promptAlpha = Mathf.MoveTowards(_promptAlpha, 1f, unscaledDt / Mathf.Max(0.15f, PromptFadeDuration));
                    }
                }
            }

            if (CameraTransform == null) return;

            // 4. Camera FOV: tight suffocating zoom on catch -> violent punch on stab/pullout -> settle during collapse
            _fovKick = Mathf.Lerp(_fovKick, 0f, unscaledDt * 9.5f);
            if (_playerCam != null)
            {
                float targetBaseFov = _stabPulledOut
                    ? (_baseFov - 7f)
                    : (_stabImpacted ? (_baseFov - 2f) : (_baseFov - CatchZoomFovOffset));
                float desiredFov = Mathf.Clamp(targetBaseFov + _fovKick, 38f, 96f);
                _playerCam.fieldOfView = Mathf.Lerp(_playerCam.fieldOfView, desiredFov, unscaledDt * 11f);
            }

            // 5. Floor collapse with 1 realistic damped head bounce on impact with the ground
            if (_stabPulledOut)
            {
                float fallDuration = 0.44f;
                float floorDrop = -0.80f;
                if (_pulloutTimer < fallDuration)
                {
                    float u = _pulloutTimer / fallDuration;
                    float easeIn = u * u; // accelerating fall
                    _collapseOffsetY = Mathf.Lerp(-0.14f, floorDrop, easeIn);
                }
                else
                {
                    float bt = _pulloutTimer - fallDuration;
                    // Single soft damped head bounce when hitting the floor (amplitude ~0.11m, settles smoothly)
                    float bounce = Mathf.Abs(Mathf.Sin(bt * 9.5f)) * Mathf.Exp(-bt * 6.5f) * 0.11f;
                    _collapseOffsetY = floorDrop + bounce;
                }
            }
            else
            {
                float targetDrop = _stabImpacted ? -0.14f : -0.02f;
                _collapseOffsetY = Mathf.Lerp(_collapseOffsetY, targetDrop, unscaledDt * 6.5f);
            }

            // 6. Camera shake & roll tilt (sharper on impact & pullout)
            _shakeIntensity = Mathf.Lerp(_shakeIntensity, 0f, unscaledDt * 4.8f);
            float targetRoll = _stabPulledOut ? 34f : (_stabImpacted ? 10f : -3.5f);
            _currentRollDeg = Mathf.Lerp(_currentRollDeg, targetRoll, unscaledDt * (_stabPulledOut ? 5.8f : 8.5f));

            float noiseT = Time.unscaledTime;
            Vector3 shakeOffset = new Vector3(
                (Mathf.PerlinNoise(noiseT * 52f, 0.3f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(0.7f, noiseT * 56f) - 0.5f) * 2f,
                (_stabImpacted && _impactTimer < 0.14f) ? -0.13f : 0f
            ) * _shakeIntensity;

            CameraTransform.localPosition = new Vector3(0f, StandCamY + _collapseOffsetY, 0f) + shakeOffset;

            // 7. Camera framing: face on catch -> chest blade on pierce -> stare UP at Doctor while collapsing on floor
            if (_trackedDoctor != null)
            {
                Vector3 focusTarget;
                if (_stabImpacted && !_stabPulledOut && _impactTimer < 0.62f)
                {
                    Vector3 chestEntry = transform.position + Vector3.up * 0.22f + (_trackedDoctor.transform.position - transform.position).normalized * 0.32f;
                    focusTarget = chestEntry;
                }
                else if (_stabPulledOut)
                {
                    focusTarget = _trackedDoctor.transform.position + Vector3.up * 1.56f;
                }
                else
                {
                    focusTarget = _trackedDoctor.transform.position + Vector3.up * 1.42f;
                }

                Vector3 dir = focusTarget - CameraTransform.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, _currentRollDeg);
                    CameraTransform.rotation = Quaternion.Slerp(CameraTransform.rotation, lookRot, unscaledDt * 10f);
                }
            }
        }

        private void SpawnBloodBurst3D(bool isPullout)
        {
            if (CameraTransform == null) return;
            Vector3 toDoc = _trackedDoctor != null
                ? (_trackedDoctor.transform.position - transform.position).normalized
                : transform.forward;
            toDoc.y = 0f;
            if (toDoc.sqrMagnitude < 0.001f) toDoc = transform.forward;

            Vector3 woundPos = transform.position + Vector3.up * 0.34f + toDoc * 0.22f;

            var psGo = new GameObject(isPullout ? "FX_StabPulloutBlood" : "FX_StabPierceBlood");
            psGo.transform.position = woundPos;
            psGo.transform.rotation = Quaternion.LookRotation(isPullout ? toDoc : -toDoc);

            var ps = psGo.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false;
            main.duration = 0.75f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.85f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(isPullout ? 1.8f : 1.2f, isPullout ? 4.2f : 3.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.028f, 0.085f);
            main.startColor = new ParticleSystem.MinMaxGradient(
                new Color(0.62f, 0.015f, 0.025f, 0.96f),
                new Color(0.24f, 0.005f, 0.01f, 0.96f));
            main.gravityModifier = 1.25f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, isPullout ? 55 : 46) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 42f;
            shape.radius = 0.06f;

            var rend = psGo.GetComponent<ParticleSystemRenderer>();
            Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit")
                        ?? Shader.Find("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Sprites/Default");
            if (sh != null)
            {
                var mat = new Material(sh);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", new Color(0.65f, 0.02f, 0.03f, 1f));
                if (mat.HasProperty("_Color")) mat.SetColor("_Color", new Color(0.65f, 0.02f, 0.03f, 1f));
                rend.material = mat;
            }
            ps.Play();
        }

        private void BuildDeathOverlayTextures()
        {
            // 1) Clean Radial Red Vignette: crystal-clear center so player sees blade & Doctor, dark crimson-black edges!
            const int sz = 256;
            _bloodVignetteTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[sz * sz];
            for (int y = 0; y < sz; y++)
            {
                float ny = (y + 0.5f) / sz;
                for (int x = 0; x < sz; x++)
                {
                    float nx = (x + 0.5f) / sz;
                    float dx = (nx - 0.5f) * 2f;
                    float dy = (ny - 0.5f) * 2f;
                    float radial = Mathf.Sqrt(dx * dx + dy * dy);

                    // Clear inside radius 0.42, rich dark crimson buildup toward 1.15, darkening into shadow at outer corners
                    float edgeT = Mathf.SmoothStep(0.42f, 1.18f, radial);
                    float cornerDark = Mathf.SmoothStep(0.78f, 1.36f, radial);

                    byte rCol = (byte)Mathf.RoundToInt(Mathf.Lerp(135f, 42f, cornerDark));
                    byte gCol = (byte)Mathf.RoundToInt(Mathf.Lerp(8f, 2f, cornerDark));
                    byte bCol = (byte)Mathf.RoundToInt(Mathf.Lerp(10f, 3f, cornerDark));
                    byte aCol = (byte)Mathf.RoundToInt(Mathf.Clamp01(edgeT * 0.94f) * 255f);
                    pixels[y * sz + x] = new Color32(rCol, gCol, bCol, aCol);
                }
            }
            _bloodVignetteTex.SetPixels32(pixels);
            _bloodVignetteTex.Apply();

            // 2) Pure black 2x2 pixel for Eyelid Bars & BlackFade
            _blackPixelTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var blk = new Color32(0, 0, 0, 255);
            _blackPixelTex.SetPixels32(new[] { blk, blk, blk, blk });
            _blackPixelTex.Apply();

            // 3) Soft horizontal atmospheric gradient band behind Game Over title (no harsh box borders)
            const int bandH = 64;
            _softBandTex = new Texture2D(2, bandH, TextureFormat.RGBA32, false)
            {
                wrapMode = TextureWrapMode.Clamp
            };
            var bandPixels = new Color32[2 * bandH];
            for (int y = 0; y < bandH; y++)
            {
                float v = (y + 0.5f) / bandH;
                float bell = Mathf.Sin(v * Mathf.PI);
                float a = bell * bell * 0.58f;
                var c = new Color32(18, 2, 3, (byte)Mathf.RoundToInt(a * 255f));
                bandPixels[y * 2] = c;
                bandPixels[y * 2 + 1] = c;
            }
            _softBandTex.SetPixels32(bandPixels);
            _softBandTex.Apply();
        }

        private void EnsureStyles()
        {
            if (_centeredBold == null)
            {
                _centeredBold = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 14
                };
            }
            if (_docTitleStyle == null)
            {
                _docTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 18
                };
            }
            if (_docBodyStyle == null)
            {
                _docBodyStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.UpperLeft,
                    wordWrap = true,
                    fontSize = 15,
                    richText = true
                };
            }
            if (_smallLabel == null)
            {
                _smallLabel = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    wordWrap = true
                };
            }
            if (_gameOverTitleStyle == null)
            {
                _gameOverTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    fontSize = 32
                };
            }
            if (_gameOverPromptStyle == null)
            {
                _gameOverPromptStyle = new GUIStyle(GUI.skin.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Normal,
                    fontSize = 16
                };
            }
        }

        private void OnGUI()
        {
            EnsureStyles();

            // Cinematic 4-phase Death, Radial Red Vignette, Eyelid Closing, BlackFade & Game Over Typography
            if (_isCaught)
            {
                // Layer 1: Radial Red Vignette pulsing slowly like a fading heartbeat (center stays clear!)
                if (_stabImpacted && _bloodVignetteTex != null && _blackAlpha < 0.99f)
                {
                    float fadeIn = Mathf.Clamp01(_impactTimer * 7f);
                    // Slow double-thump heartbeat wave
                    float hb = 0.5f + 0.5f * Mathf.Sin(_impactTimer * HeartbeatSpeed * Mathf.PI * 2f);
                    float pulse = Mathf.Lerp(0.68f, 1.0f, hb * hb);
                    float vignetteAlpha = fadeIn * pulse * VignetteMaxAlpha * (1f - _blackAlpha * 0.85f);

                    if (vignetteAlpha > 0.01f)
                    {
                        GUI.color = new Color(1f, 1f, 1f, vignetteAlpha);
                        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _bloodVignetteTex, ScaleMode.StretchToFill);
                    }
                }

                // Layer 2: Smooth Fade to Pure Black + Top/Bottom Eyelids closing inward
                if (_blackPixelTex != null)
                {
                    if (_blackAlpha > 0.005f)
                    {
                        GUI.color = new Color(1f, 1f, 1f, _blackAlpha);
                        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _blackPixelTex, ScaleMode.StretchToFill);
                    }

                    if (_eyelidProgress > 0.005f)
                    {
                        float lidHeight = (Screen.height * 0.52f) * _eyelidProgress;
                        GUI.color = Color.white;
                        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, lidHeight), _blackPixelTex, ScaleMode.StretchToFill);
                        GUI.DrawTexture(new Rect(0f, Screen.height - lidHeight, Screen.width, lidHeight), _blackPixelTex, ScaleMode.StretchToFill);
                    }
                }

                // Layer 3: Rhythmic Game Over Typography (ONLY after blackout >= 75%, drawn ON TOP of black & eyelids)
                if (_titleAlpha > 0.01f)
                {
                    float centerY = Screen.height * 0.44f;

                    // Soft horizontal atmospheric shadow band behind text (no rigid box border)
                    if (_softBandTex != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, _titleAlpha);
                        GUI.DrawTexture(new Rect(0f, centerY - 26f, Screen.width, 128f), _softBandTex, ScaleMode.StretchToFill);
                    }

                    string titleText = "BẠN ĐÃ BỊ GIÁO SƯ ĐÂM XUYÊN NGƯỜI!";
                    Rect titleRect = new Rect(0f, centerY, Screen.width, 48f);

                    // Soft multi-pass drop shadow
                    GUI.color = new Color(0f, 0f, 0f, 0.72f * _titleAlpha);
                    GUI.Label(new Rect(titleRect.x + 2f, titleRect.y + 3f, titleRect.width, titleRect.height), titleText, _gameOverTitleStyle);
                    GUI.color = new Color(0.18f, 0.0f, 0.02f, 0.55f * _titleAlpha);
                    GUI.Label(new Rect(titleRect.x - 1f, titleRect.y + 1f, titleRect.width, titleRect.height), titleText, _gameOverTitleStyle);

                    // Deep blood-crimson main title
                    GUI.color = new Color(0.76f, 0.11f, 0.13f, _titleAlpha);
                    GUI.Label(titleRect, titleText, _gameOverTitleStyle);

                    // Delayed [R] Respawn prompt with gentle breathing alpha pulse
                    if (_promptAlpha > 0.01f)
                    {
                        float breathe = 0.62f + 0.38f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.8f));
                        float finalPromptAlpha = _promptAlpha * breathe;
                        string promptText = "Bấm [R] để đặt lại vị trí và thử lại";
                        Rect promptRect = new Rect(0f, centerY + 58f, Screen.width, 32f);

                        GUI.color = new Color(0f, 0f, 0f, 0.65f * finalPromptAlpha);
                        GUI.Label(new Rect(promptRect.x + 1f, promptRect.y + 2f, promptRect.width, promptRect.height), promptText, _gameOverPromptStyle);
                        GUI.color = new Color(0.86f, 0.82f, 0.80f, finalPromptAlpha);
                        GUI.Label(promptRect, promptText, _gameOverPromptStyle);
                    }
                }

                GUI.color = Color.white;
                return;
            }

            int floorGuess = transform.position.y >= 2.6f ? 2 : 1;
            string roomName = _currentZone != null ? _currentZone.RoomTitle : (floorGuess == 2 ? "Tầng 2" : "Tầng 1");
            string zoneTag = "";
            Color badgeCol = new Color(0.10f, 0.12f, 0.16f, 0.86f);
            if (_currentZone != null)
            {
                if (_currentZone.ZoneKind == MansionZoneKind.SafeRoom)
                {
                    zoneTag = " [PHÒNG AN TOÀN]";
                    badgeCol = new Color(0.10f, 0.34f, 0.18f, 0.90f);
                }
                else if (_currentZone.ZoneKind == MansionZoneKind.DangerZone)
                {
                    zoneTag = " [KHU VỰC NGUY HIỂM]";
                    badgeCol = new Color(0.42f, 0.09f, 0.11f, 0.90f);
                }
            }

            // 1. Top-Left Room, Objective & Stance HUD
            string stance = IsHidden ? "TRẠNG THÁI: ĐANG ẨN NẤP" : (IsCrouching ? "Tư thế: CÚI (Êm)" : (IsSprinting ? "Tư thế: CHẠY (Ồn)" : "Tư thế: Đứng"));
            string flashTxt = IsFlashlightOn ? "Đèn pin: BẬT" : "Đèn pin: TẮT";
            string pwrTxt = (MansionGameState.Instance != null && MansionGameState.Instance.PowerRestored) ? "Điện Thoát Hiểm: BẬT" : "Điện Thoát Hiểm: TẮT";
            string objTxt = MansionGameState.Instance != null ? MansionGameState.Instance.CurrentObjective : "";

            GUI.color = badgeCol;
            GUI.Box(new Rect(18f, 16f, 520f, 82f), "");
            GUI.color = Color.white;
            GUI.Label(new Rect(28f, 20f, 500f, 20f), $"TẦNG {floorGuess} — {roomName}{zoneTag}");
            GUI.color = new Color(0.95f, 0.86f, 0.52f);
            GUI.Label(new Rect(28f, 40f, 500f, 34f), $"Mục tiêu: {objTxt}", _smallLabel);
            GUI.color = new Color(0.80f, 0.85f, 0.90f);
            GUI.Label(new Rect(28f, 74f, 500f, 20f), $"{stance}  |  {flashTxt} [F]  |  {pwrTxt}", _smallLabel);
            GUI.color = Color.white;

            // 1B. Top-Right Doctor AI Live Debug Panel (toggle with [H])
            if (_showAiDebugHud && _trackedDoctor != null)
            {
                float panelW = 330f;
                float panelH = 132f;
                float x = Screen.width - panelW - 18f;
                GUI.color = new Color(0.10f, 0.11f, 0.15f, 0.88f);
                GUI.Box(new Rect(x, 16f, panelW, panelH), "");
                GUI.color = Color.white;

                string stName = _trackedDoctor.CurrentState.ToString().ToUpper();
                float detPct = _trackedDoctor.Vision != null ? _trackedDoctor.Vision.DetectionProgress * 100f : 0f;
                bool see = _trackedDoctor.Vision != null && _trackedDoctor.Vision.CanSeePlayer;
                string soundStr = (_trackedDoctor.Hearing != null && _trackedDoctor.Hearing.HasHeardRecentSound)
                    ? _trackedDoctor.Hearing.LastHeardEvent.GetDisplayName()
                    : "Không";

                GUI.color = _trackedDoctor.CurrentState == DoctorAIState.Chase ? new Color(1f, 0.35f, 0.35f) :
                    (_trackedDoctor.CurrentState == DoctorAIState.Suspicious || _trackedDoctor.CurrentState == DoctorAIState.Investigate ? new Color(1f, 0.85f, 0.35f) : new Color(0.55f, 0.92f, 1f));
                GUI.Label(new Rect(x + 12f, 22f, panelW - 24f, 22f), $"GIÁO SƯ AI: [{stName}]");
                GUI.color = Color.white;
                GUI.Label(new Rect(x + 12f, 44f, panelW - 24f, 20f), $"Chi tiết: {_trackedDoctor.StateDetailText}", _smallLabel);
                GUI.Label(new Rect(x + 12f, 64f, panelW - 24f, 20f), $"Thị giác: {(see ? "NHÌN THẤY" : "Mất dấu")} | Phát hiện: {detPct:F0}%", _smallLabel);
                GUI.Label(new Rect(x + 12f, 84f, panelW - 24f, 20f), $"Âm thanh nghe gần nhất: {soundStr}", _smallLabel);
                GUI.Label(new Rect(x + 12f, 104f, panelW - 24f, 20f), $"Tâm ngắm: {_debugAimHitText}", _smallLabel);
                GUI.Label(new Rect(x + 12f, 124f, panelW - 24f, 18f), "[G] Rơi đồ | [T] Đồng hồ | [H] Ẩn bảng | [R] Reset", _smallLabel);
            }

            // 2. Bottom-Left Compact Key Inventory
            if (_keyOrder.Count > 0)
            {
                float invH = 26f + _keyOrder.Count * 20f;
                float invY = Screen.height - invH - 18f;
                GUI.color = new Color(0.08f, 0.10f, 0.13f, 0.84f);
                GUI.Box(new Rect(18f, invY, 270f, invH), "");
                GUI.color = new Color(0.96f, 0.82f, 0.36f);
                GUI.Label(new Rect(28f, invY + 4f, 250f, 20f), $"Vật phẩm quan trọng ({_keyOrder.Count}):", _smallLabel);
                GUI.color = Color.white;
                for (int i = 0; i < _keyOrder.Count; i++)
                {
                    string name = _keys[_keyOrder[i]];
                    GUI.Label(new Rect(34f, invY + 24f + i * 20f, 244f, 20f), $"• {name}", _smallLabel);
                }
            }

            // 3A. Pure Visual Close-Up Inspection (e.g., Oil Painting — ZERO spoiler text, only subtle bottom exit hint!)
            if (_activeVisualInspect != null)
            {
                float hw = 360f;
                float hx = (Screen.width - hw) * 0.5f;
                float hy = Screen.height - 56f;
                GUI.color = new Color(0.05f, 0.05f, 0.06f, 0.72f);
                GUI.Box(new Rect(hx, hy, hw, 32f), "");
                GUI.color = new Color(0.88f, 0.88f, 0.86f, 0.95f);
                GUI.Label(new Rect(hx, hy + 4f, hw, 24f), "[F] Đèn pin   •   [E / Chuột phải / Esc] Rời mắt", _centeredBold);
                GUI.color = Color.white;
                return;
            }

            // 3B. Document Reader Modal (when holding physical 3D handwritten notebook, read directly off the 3D pages; [Tab] toggles optional plain-text transcript!)
            if (IsReadingDocument)
            {
                if (_activeHeldDocument != null)
                {
                    if (_showHeldDocTranscript)
                    {
                        float mw = Mathf.Min(660f, Screen.width - 70f);
                        float mh = 236f;
                        float mx = (Screen.width - mw) * 0.5f;
                        float my = Screen.height - mh - 58f;

                        GUI.color = new Color(0.06f, 0.05f, 0.04f, 0.86f);
                        GUI.Box(new Rect(mx, my, mw, mh), "");
                        GUI.color = new Color(0.95f, 0.87f, 0.64f);
                        GUI.Label(new Rect(mx + 20f, my + 12f, mw - 40f, 28f), _docTitle, _docTitleStyle);
                        GUI.color = new Color(0.93f, 0.91f, 0.86f);
                        GUI.Label(new Rect(mx + 26f, my + 46f, mw - 52f, mh - 64f), _docBody, _docBodyStyle);
                    }

                    float hw = 520f;
                    float hx = (Screen.width - hw) * 0.5f;
                    float hy = Screen.height - 48f;
                    GUI.color = new Color(0.05f, 0.05f, 0.06f, 0.74f);
                    GUI.Box(new Rect(hx, hy, hw, 32f), "");
                    GUI.color = new Color(0.88f, 0.88f, 0.86f, 0.95f);
                    string tabHint = _showHeldDocTranscript ? "[Tab] Ẩn phụ đề" : "[Tab] Hiện phụ đề chữ";
                    GUI.Label(new Rect(hx, hy + 4f, hw, 24f), $"[F] Đèn pin   •   {tabHint}   •   [E / Chuột phải / Esc] Đặt sổ xuống", _centeredBold);
                    GUI.color = Color.white;
                    return;
                }

                float dw = Mathf.Min(640f, Screen.width - 80f);
                float dh = Mathf.Min(420f, Screen.height - 100f);
                float dx = (Screen.width - dw) * 0.5f;
                float dy = (Screen.height - dh) * 0.5f;

                GUI.color = new Color(0.07f, 0.07f, 0.08f, 0.95f);
                GUI.Box(new Rect(dx, dy, dw, dh), "");
                GUI.color = new Color(0.96f, 0.86f, 0.56f);
                GUI.Label(new Rect(dx + 20f, dy + 16f, dw - 40f, 32f), _docTitle, _docTitleStyle);
                GUI.color = new Color(0.92f, 0.91f, 0.86f);
                GUI.Label(new Rect(dx + 28f, dy + 60f, dw - 56f, dh - 110f), _docBody, _docBodyStyle);
                GUI.color = new Color(0.75f, 0.78f, 0.82f);
                GUI.Label(new Rect(dx + 20f, dy + dh - 38f, dw - 40f, 26f), "[E] hoặc [Esc] để đóng tài liệu", _centeredBold);
                GUI.color = Color.white;
                return;
            }

            // 4. Escape Banner
            if (MansionGameState.Instance != null && MansionGameState.Instance.HasEscaped)
            {
                float bw = 580f;
                GUI.color = new Color(0.08f, 0.30f, 0.16f, 0.92f);
                GUI.Box(new Rect((Screen.width - bw) * 0.5f, 118f, bw, 56f), "");
                GUI.color = Color.white;
                GUI.Label(new Rect((Screen.width - bw) * 0.5f, 124f, bw, 44f),
                    "TRUE ENDING PREVIEW — BẠN ĐÃ THOÁT KHỎI KHU NHÀ GIÁO SƯ!\n(#08 – PENDING)", _centeredBold);
            }

            // Channels 1 (Interact Prompt) and 2 (Toast) are rendered centrally via UIManager (1920x1080 Canvas) — no OnGUI duplicates!

            // 4B. Real-time Clock Puzzle subtle vignette & bottom control bar
            if (_activeClockPuzzle != null)
            {
                _activeClockPuzzle.DrawPuzzleHud();
                return;
            }

            // 5. Subtle Center Crosshair Dot + Ultra-Minimal Resident Evil Style [E] Prompt (ZERO grey box clutter!)
            if (!IsHidden)
            {
                bool hasInteract = !string.IsNullOrEmpty(_minimalPromptText);
                GUI.color = hasInteract ? new Color(0.98f, 0.88f, 0.56f, 0.92f) : new Color(1f, 1f, 1f, 0.62f);
                GUI.Box(new Rect(Screen.width * 0.5f - 2f, Screen.height * 0.5f - 2f, 4f, 4f), "");
                GUI.color = Color.white;
            }

            if (!string.IsNullOrEmpty(_minimalPromptText) && !IsReadingDocument && _activeVisualInspect == null && _activeClockPuzzle == null)
            {
                DrawMinimalHorrorPrompt(_minimalPromptText);
            }
        }

        private static string CleanMinimalPrompt(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = raw.Trim();
            if (s.StartsWith("[E] ", System.StringComparison.OrdinalIgnoreCase))
                s = s.Substring(4).Trim();
            else if (s.StartsWith("[E]", System.StringComparison.OrdinalIgnoreCase))
                s = s.Substring(3).Trim();
            return s;
        }

        private void DrawMinimalHorrorPrompt(string actionText)
        {
            if (_pixelTex == null)
            {
                _pixelTex = new Texture2D(1, 1);
                _pixelTex.SetPixel(0, 0, Color.white);
                _pixelTex.Apply();
            }
            if (_minimalKeyStyle == null)
            {
                _minimalKeyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter
                };
                _minimalKeyStyle.normal.textColor = new Color(0.96f, 0.93f, 0.86f, 0.96f);
            }
            if (_minimalPromptStyle == null)
            {
                _minimalPromptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Normal,
                    alignment = TextAnchor.MiddleLeft
                };
                _minimalPromptStyle.normal.textColor = new Color(0.94f, 0.91f, 0.85f, 0.95f);
            }

            const float keySize = 22f;
            const float gap = 8f;
            Vector2 txtSize = _minimalPromptStyle.CalcSize(new GUIContent(actionText));
            float totalW = keySize + gap + txtSize.x;
            float startX = Screen.width * 0.5f - totalW * 0.5f;
            float y = Screen.height * 0.5f + 26f;

            // Delicate translucent 1px keycap outline (no clunky dark pill!)
            Rect keyRect = new Rect(startX, y, keySize, keySize);
            GUI.color = new Color(0f, 0f, 0f, 0.34f);
            GUI.DrawTexture(keyRect, _pixelTex);
            GUI.color = new Color(0.94f, 0.90f, 0.80f, 0.78f);
            GUI.DrawTexture(new Rect(keyRect.x, keyRect.y, keyRect.width, 1f), _pixelTex);
            GUI.DrawTexture(new Rect(keyRect.x, keyRect.yMax - 1f, keyRect.width, 1f), _pixelTex);
            GUI.DrawTexture(new Rect(keyRect.x, keyRect.y, 1f, keyRect.height), _pixelTex);
            GUI.DrawTexture(new Rect(keyRect.xMax - 1f, keyRect.y, 1f, keyRect.height), _pixelTex);
            GUI.color = Color.white;
            GUI.Label(keyRect, "E", _minimalKeyStyle);

            // Crisp text with soft 1px drop shadow directly next to [E]
            Rect txtRect = new Rect(startX + keySize + gap, y - 1f, txtSize.x + 8f, keySize + 2f);
            Color prev = _minimalPromptStyle.normal.textColor;
            _minimalPromptStyle.normal.textColor = new Color(0f, 0f, 0f, 0.80f);
            GUI.Label(new Rect(txtRect.x + 1f, txtRect.y + 1f, txtRect.width, txtRect.height), actionText, _minimalPromptStyle);
            _minimalPromptStyle.normal.textColor = prev;
            GUI.Label(txtRect, actionText, _minimalPromptStyle);
        }
    }
}
