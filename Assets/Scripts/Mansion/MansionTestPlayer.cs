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
        public float InteractRange = 2.85f;

        [Header("Footstep Noise Intervals")]
        public float WalkStepInterval = 0.54f;
        public float SprintStepInterval = 0.32f;

        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsSlamModifierHeld { get; private set; }
        public bool IsHidden => CurrentHidingSpot != null;
        public bool IsReadingDocument { get; private set; }
        public bool IsFlashlightOn { get; private set; }
        public MansionHidingSpot CurrentHidingSpot { get; private set; }

        private CharacterController _cc;
        private Camera _playerCam;
        private float _baseFov = 72f;
        private float _yaw;
        private float _pitch;
        private float _hideBaseYaw;
        private float _verticalVel;
        private float _stepTimer;
        private bool _cursorLocked = true;

        private MansionZoneTrigger _currentZone;
        private IMansionInteractable _hoveredInteractable;
        private string _toastText = "";
        private float _toastTimer;

        private string _docTitle = "";
        private string _docBody = "";

        private readonly Dictionary<string, string> _keys = new Dictionary<string, string>();
        private readonly List<string> _keyOrder = new List<string>();

        // Capture & 4-phase Impale Stab FX state
        private bool _isCaught;
        private bool _stabImpacted;
        private bool _stabPulledOut;
        private float _caughtTimer;
        private float _impactTimer;
        private float _pulloutTimer;
        private float _shakeIntensity;
        private float _currentRollDeg;
        private float _collapseOffsetY;
        private Texture2D _bloodVignetteTex;
        private Texture2D _bloodFlashTex;

        private bool _showAiDebugHud = true;
        private DoctorAIController _trackedDoctor;
        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation;
        private Vector3 _preHidePosition;
        private bool _hasPreHidePosition;

        private GUIStyle _centeredBold;
        private GUIStyle _docTitleStyle;
        private GUIStyle _docBodyStyle;
        private GUIStyle _smallLabel;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (CameraTransform == null && Camera.main != null)
                CameraTransform = Camera.main.transform;
            if (CameraTransform != null)
            {
                _playerCam = CameraTransform.GetComponent<Camera>();
                if (_playerCam != null) _baseFov = _playerCam.fieldOfView;
            }
            if (Flashlight == null && CameraTransform != null)
                Flashlight = CameraTransform.GetComponentInChildren<Light>(true);

            _spawnPosition = transform.position;
            _spawnRotation = transform.rotation;

            _yaw = transform.eulerAngles.y;
            if (CameraTransform != null)
                _pitch = CameraTransform.localEulerAngles.x;

            if (Flashlight != null)
            {
                IsFlashlightOn = false;
                Flashlight.enabled = false;
            }

            BuildBloodOverlayTextures();
        }

        private void OnDestroy()
        {
            if (_bloodVignetteTex != null) Destroy(_bloodVignetteTex);
            if (_bloodFlashTex != null) Destroy(_bloodFlashTex);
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

        public void SetCurrentZone(MansionZoneTrigger z) => _currentZone = z;

        public void ClearCurrentZone(MansionZoneTrigger z)
        {
            if (_currentZone == z) _currentZone = null;
        }

        public void ShowToast(string msg, float sec = 2.6f)
        {
            _toastText = msg;
            _toastTimer = sec;
        }

        public void OpenDocument(string title, string body)
        {
            _docTitle = title;
            _docBody = body;
            IsReadingDocument = true;
        }

        public void CloseDocument()
        {
            IsReadingDocument = false;
        }

        public void EnterHiding(MansionHidingSpot spot)
        {
            if (spot == null) return;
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

            IsReadingDocument = false;
            _trackedDoctor = doctor;
            _isCaught = true;
            _stabImpacted = false;
            _stabPulledOut = false;
            _caughtTimer = 0f;
            _impactTimer = 0f;
            _pulloutTimer = 0f;
            _shakeIntensity = 0.015f;
            _currentRollDeg = 0f;
            _collapseOffsetY = 0f;
            SetCursorLocked(false);
        }

        public void OnDoctorStabImpact(DoctorAIController doctor)
        {
            if (!_isCaught) return;
            _stabImpacted = true;
            _impactTimer = 0f;
            _shakeIntensity = 0.14f;
            SpawnBloodBurst3D(isPullout: false);
        }

        public void OnDoctorStabPullout(DoctorAIController doctor)
        {
            if (!_isCaught) return;
            _stabPulledOut = true;
            _pulloutTimer = 0f;
            _shakeIntensity = 0.16f;
            SpawnBloodBurst3D(isPullout: true);
        }

        private void RespawnPlayerAndDoctor()
        {
            if (CurrentHidingSpot != null)
            {
                CurrentHidingSpot.ForceReleaseOccupant();
                CurrentHidingSpot = null;
            }

            _isCaught = false;
            _stabImpacted = false;
            _stabPulledOut = false;
            _caughtTimer = 0f;
            _impactTimer = 0f;
            _pulloutTimer = 0f;
            _shakeIntensity = 0f;
            _currentRollDeg = 0f;
            _collapseOffsetY = 0f;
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

            if (_toastTimer > 0f) _toastTimer -= Time.deltaTime;

            if (kb != null && kb.hKey.wasPressedThisFrame)
                _showAiDebugHud = !_showAiDebugHud;

            if (_isCaught)
            {
                UpdateCaughtStabSequence(Time.deltaTime);
                if (kb != null && kb.rKey.wasPressedThisFrame)
                    RespawnPlayerAndDoctor();
                return;
            }

            if (kb != null && kb.rKey.wasPressedThisFrame && !IsReadingDocument)
            {
                RespawnPlayerAndDoctor();
                return;
            }

            // Reading document modal takes priority
            if (IsReadingDocument)
            {
                if (kb != null && (kb.eKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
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

            // [G] emit ObjectDrop sound for testing Hearing Detection
            if (kb != null && kb.gKey.wasPressedThisFrame && !IsHidden)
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
                _hoveredInteractable = CurrentHidingSpot;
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

            // Raycast any IMansionInteractable
            _hoveredInteractable = null;
            if (CameraTransform != null)
            {
                Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, InteractRange, ~0, QueryTriggerInteraction.Collide))
                    _hoveredInteractable = hit.collider.GetComponentInParent<IMansionInteractable>();
            }

            if (_hoveredInteractable != null && kb != null && kb.eKey.wasPressedThisFrame)
                _hoveredInteractable.Interact(this);
        }

        private void UpdateCaughtStabSequence(float dt)
        {
            _caughtTimer += dt;
            if (_stabImpacted) _impactTimer += dt;
            if (_stabPulledOut) _pulloutTimer += dt;

            if (CameraTransform == null) return;

            if (_playerCam != null)
            {
                float targetFov = _stabPulledOut
                    ? (_baseFov - 6f)
                    : (_stabImpacted ? (_baseFov + 4f) : (_baseFov - 14f));
                _playerCam.fieldOfView = Mathf.Lerp(_playerCam.fieldOfView, targetFov, dt * 8f);
            }

            float targetDrop = _stabPulledOut ? -0.78f : (_stabImpacted ? -0.14f : -0.02f);
            _collapseOffsetY = Mathf.Lerp(_collapseOffsetY, targetDrop, dt * (_stabPulledOut ? 5.2f : 6f));

            _shakeIntensity = Mathf.Lerp(_shakeIntensity, 0f, dt * 4.0f);
            float targetRoll = _stabPulledOut ? 34f : (_stabImpacted ? 9f : -3f);
            _currentRollDeg = Mathf.Lerp(_currentRollDeg, targetRoll, dt * (_stabPulledOut ? 5.5f : 8f));

            Vector3 shakeOffset = new Vector3(
                (Mathf.PerlinNoise(Time.time * 44f, 0.3f) - 0.5f) * 2f,
                (Mathf.PerlinNoise(0.7f, Time.time * 48f) - 0.5f) * 2f,
                (_stabImpacted && _impactTimer < 0.16f) ? -0.11f : 0f
            ) * _shakeIntensity;

            CameraTransform.localPosition = new Vector3(0f, StandCamY + _collapseOffsetY, 0f) + shakeOffset;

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
                    focusTarget = _trackedDoctor.transform.position + Vector3.up * 1.48f;
                }
                else
                {
                    focusTarget = _trackedDoctor.transform.position + Vector3.up * 1.38f;
                }

                Vector3 dir = focusTarget - CameraTransform.position;
                if (dir.sqrMagnitude > 0.001f)
                {
                    Quaternion lookRot = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0f, 0f, _currentRollDeg);
                    CameraTransform.rotation = Quaternion.Slerp(CameraTransform.rotation, lookRot, dt * 10f);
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

        private void BuildBloodOverlayTextures()
        {
            const int sz = 256;
            _bloodVignetteTex = new Texture2D(sz, sz, TextureFormat.RGBA32, false);
            var rng = new System.Random(9001);
            var splats = new Vector3[18];
            for (int i = 0; i < splats.Length; i++)
            {
                float ang = (float)(rng.NextDouble() * Mathf.PI * 2.0);
                float rad = Mathf.Lerp(0.32f, 0.92f, (float)rng.NextDouble());
                float x = 0.5f + Mathf.Cos(ang) * rad * 0.5f;
                float y = 0.5f + Mathf.Sin(ang) * rad * 0.5f;
                float r = Mathf.Lerp(0.028f, 0.095f, (float)rng.NextDouble());
                splats[i] = new Vector3(x, y, r);
            }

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
                    float edgeAlpha = Mathf.SmoothStep(0.38f, 1.25f, radial) * 0.88f;

                    float slashDist = Mathf.Abs((nx - 0.5f) * 0.85f + (ny - 0.5f) * 0.52f);
                    float slashAlpha = Mathf.SmoothStep(0.055f, 0.008f, slashDist) * 0.52f;

                    float splatAlpha = 0f;
                    for (int s = 0; s < splats.Length; s++)
                    {
                        float sd = Vector2.Distance(new Vector2(nx, ny), new Vector2(splats[s].x, splats[s].y));
                        if (sd < splats[s].z)
                        {
                            float a = Mathf.SmoothStep(splats[s].z, splats[s].z * 0.35f, sd) * 0.72f;
                            if (a > splatAlpha) splatAlpha = a;
                        }
                    }

                    float alpha = Mathf.Clamp01(Mathf.Max(edgeAlpha, Mathf.Max(splatAlpha, slashAlpha)));
                    byte rCol = (byte)Mathf.RoundToInt(Mathf.Lerp(95f, 165f, splatAlpha + slashAlpha));
                    pixels[y * sz + x] = new Color32(rCol, 6, 8, (byte)Mathf.RoundToInt(alpha * 255f));
                }
            }
            _bloodVignetteTex.SetPixels32(pixels);
            _bloodVignetteTex.Apply();

            _bloodFlashTex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            var fcol = new Color32(175, 10, 12, 255);
            _bloodFlashTex.SetPixels32(new[] { fcol, fcol, fcol, fcol });
            _bloodFlashTex.Apply();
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
                    fontSize = 14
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
        }

        private void OnGUI()
        {
            EnsureStyles();

            // Stabbed / Game Over full-screen blood sequence
            if (_isCaught)
            {
                if (_stabImpacted)
                {
                    float pulse = 0.84f + Mathf.Sin(_impactTimer * 5.2f) * 0.12f;
                    float fadeIn = Mathf.Clamp01(_impactTimer * 6f);
                    if (_bloodVignetteTex != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, fadeIn * pulse);
                        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _bloodVignetteTex, ScaleMode.StretchToFill);
                    }

                    float flashAlpha = Mathf.Clamp01(1f - _impactTimer / 0.32f) * 0.65f;
                    if (flashAlpha > 0.01f && _bloodFlashTex != null)
                    {
                        GUI.color = new Color(1f, 1f, 1f, flashAlpha);
                        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _bloodFlashTex, ScaleMode.StretchToFill);
                    }

                    float bannerAlpha = _stabPulledOut ? Mathf.Clamp01(_pulloutTimer / 0.50f) : 0f;
                    if (bannerAlpha > 0.01f)
                    {
                        GUI.color = new Color(0.08f, 0.01f, 0.02f, 0.72f * bannerAlpha);
                        GUI.Box(new Rect(0f, Screen.height * 0.68f, Screen.width, 104f), "");
                        GUI.color = new Color(1f, 0.24f, 0.24f, bannerAlpha);
                        var bigStyle = new GUIStyle(GUI.skin.label)
                        {
                            alignment = TextAnchor.MiddleCenter,
                            fontSize = 28,
                            fontStyle = FontStyle.Bold
                        };
                        GUI.Label(new Rect(0f, Screen.height * 0.68f + 14f, Screen.width, 42f), "BẠN ĐÃ BỊ GIÁO SƯ ĐÂM XUYÊN NGƯỜI!", bigStyle);
                        GUI.color = new Color(1f, 0.92f, 0.92f, bannerAlpha);
                        var subStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16 };
                        GUI.Label(new Rect(0f, Screen.height * 0.68f + 60f, Screen.width, 30f), "Bấm [R] để đặt lại vị trí và thử lại", subStyle);
                    }
                    GUI.color = Color.white;
                }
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
                float panelH = 114f;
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
                GUI.Label(new Rect(x + 12f, 104f, panelW - 24f, 18f), "[G] Rơi đồ | [T] Đồng hồ | [H] Ẩn bảng | [R] Reset", _smallLabel);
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

            // 3. Document Reader Modal
            if (IsReadingDocument)
            {
                float mw = Mathf.Min(640f, Screen.width - 80f);
                float mh = Mathf.Min(420f, Screen.height - 100f);
                float mx = (Screen.width - mw) * 0.5f;
                float my = (Screen.height - mh) * 0.5f;

                GUI.color = new Color(0.07f, 0.07f, 0.08f, 0.95f);
                GUI.Box(new Rect(mx, my, mw, mh), "");
                GUI.color = new Color(0.96f, 0.86f, 0.56f);
                GUI.Label(new Rect(mx + 20f, my + 16f, mw - 40f, 32f), _docTitle, _docTitleStyle);
                GUI.color = new Color(0.92f, 0.91f, 0.86f);
                GUI.Label(new Rect(mx + 28f, my + 60f, mw - 56f, mh - 110f), _docBody, _docBodyStyle);
                GUI.color = new Color(0.75f, 0.78f, 0.82f);
                GUI.Label(new Rect(mx + 20f, my + mh - 38f, mw - 40f, 26f), "[E] hoặc [Esc] để đóng tài liệu", _centeredBold);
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

            // 5. Contextual Interaction Prompt
            if (_hoveredInteractable != null)
            {
                string prompt = _hoveredInteractable.GetInteractPrompt(this);
                float w = 520f;
                GUI.color = new Color(0.07f, 0.08f, 0.10f, 0.90f);
                GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, 36f), "");
                GUI.color = Color.white;
                GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 76f, w, 36f), prompt, _centeredBold);
            }

            // 6. Toast Banner
            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
            {
                float w = 680f;
                GUI.color = new Color(0.09f, 0.11f, 0.14f, 0.90f);
                GUI.Box(new Rect((Screen.width - w) * 0.5f, 106f, w, 32f), "");
                GUI.color = new Color(0.98f, 0.88f, 0.46f);
                GUI.Label(new Rect((Screen.width - w) * 0.5f, 106f, w, 32f), _toastText, _centeredBold);
                GUI.color = Color.white;
            }

            // 7. Subtle Center Crosshair Dot
            if (!IsHidden)
            {
                GUI.color = _hoveredInteractable != null ? new Color(0.98f, 0.86f, 0.42f, 0.95f) : new Color(1f, 1f, 1f, 0.7f);
                GUI.Box(new Rect(Screen.width * 0.5f - 2.5f, Screen.height * 0.5f - 2.5f, 5f, 5f), "");
                GUI.color = Color.white;
            }
        }
    }
}
