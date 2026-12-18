using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom
{
    /// <summary>
    /// First-person controller + Rigidbody Grab &amp; Inspect system for The Pencil Room (GDD Section 9):
    /// - WASD Move, Shift Sprint, Ctrl Crouch, Mouse Look
    /// - [E] Grab / Drop physical Rigidbody item OR place cleanly onto hovered WorkStation
    /// - Hold [RMB] Two-hand close inspection &amp; smooth slow rotation
    /// - Hold/Drag [LMB] Execute tactile knife/sand/glue/paint tool action at station
    /// - [F] Interact machine / sleep bunk / flip breaker / clear jam / inspect clue
    /// - [Tab] Toggle Order &amp; Upgrade Clipboard
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public partial class PlayerController : MonoBehaviour
    {
        public Transform CameraTransform;
        public Transform GloveHandTransform;
        public Transform LeftGloveHandTransform;
        public Transform ArmsHolderTransform;
        public HandPoseController RightArmPose;
        public HandPoseController LeftArmPose;
        public FPSHandSway ArmsSway;
        [Header("FPS Arms Visibility")]
        [Tooltip("Bật để hiện 2 cánh tay FPS; tắt để ẩn tay (cầm vật phẩm trực tiếp gọn mắt).")]
        public bool ShowFpsArms = false;
        public float MoveSpeed = 4.4f;
        public float SprintSpeed = 6.6f;
        public float CrouchSpeed = 2.4f;
        public float MouseSensitivity = 0.15f;

        public PencilItem HeldItem { get; private set; }
        public PencilItem HoveredItem { get; private set; }
        public WorkStation HoveredStation { get; private set; }
        public WorkshopDrawerController HoveredDrawer { get; private set; }
        public FurnaceInteractTrigger HoveredFurnacePart { get; private set; }
        public FurnaceTongsAnimator HoveredTongs { get; private set; }
        public FurnaceHeatGlovesPickup HoveredGloves { get; private set; }
        public Vector3 HoveredHitPoint { get; private set; }
        public GameObject HeldFirewoodVisual;
        public GameObject HeldTongsVisual;
        public FurnaceTongsAnimator HeldTongsAnimator;
        public GameObject HeldWaterCanVisual;
        public bool IsHoldingFirewood => HeldFirewoodVisual != null && HeldFirewoodVisual.activeSelf;
        public bool IsHoldingTongs => HeldTongsVisual != null && HeldTongsVisual.activeSelf;
        public bool IsHoldingWaterCan => HeldWaterCanVisual != null && HeldWaterCanVisual.activeSelf;
        public bool IsWearingHeatGloves { get; private set; }
        private FurnaceTongsAnimator _worldTongsStand;
        private Vector3 _waterCanBasePos;
        private Quaternion _waterCanBaseRot = Quaternion.identity;
        private bool _waterCanBaseRotCaptured;
        private Transform _waterCanSpoutTransform;
        private WaterCanCapAnimator _heldWaterCanCapAnim;
        public bool IsHeldWaterCanCapOpen { get; private set; }
        private float _waterCanCapOpenTime;
        private float _waterCanBlockedShake;
        private Transform _waterPourStreamTr;
        private Material _waterPourStreamMat;
        private bool _wasShowingWaterHud;
        private float _waterPourTilt01;
        public bool IsInspecting { get; private set; }
        public bool IsWorkingStation { get; private set; }
        public bool IsStationZooming { get; private set; }
        public WorkStation FocusedStation { get; private set; }
        public bool IsFocusMode => FocusedStation != null;
        public bool UsesFreeCursor => IsFocusMode && FocusedStation != null && FocusedStation.UsesFreeCursorDrag;
        public float MoveForwardAxis { get; private set; }
        public bool ShiftHeld { get; private set; }
        public bool CtrlHeld { get; private set; }

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private bool _isCrouching;
        private HandPoseType _lastAutoHandPose = HandPoseType.Relaxed;
        private float _holdDistance = 0.48f; // Art Bible Section 8: 0.35-0.55m
        private Quaternion _inspectRotOffset = Quaternion.identity;
        private bool _cursorLocked = true;
        private bool _wasUsingFreeCursor;
        private float _eyeHeight = 1.60f;
        private float _headBobTimer;
        private float _baseFov = 65f;
        private float _shakeIntensity;
        private Vector3 _leanOffset;
        private Camera _cam;
        private Camera _armsCam;
        private int _fpsArmsLayer = -1;
        private float _releaseOpenHandTimer;
        private float _pressPointTimer;
        private bool _wasViseCrankingHands;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (CameraTransform == null && Camera.main != null)
                CameraTransform = Camera.main.transform;
            if (CameraTransform != null)
            {
                _cam = CameraTransform.GetComponent<Camera>();
                if (_cam != null && _cam.fieldOfView > 40f) _baseFov = _cam.fieldOfView;
                var armsCamTr = CameraTransform.Find("ArmsCamera");
                if (armsCamTr != null) _armsCam = armsCamTr.GetComponent<Camera>();
                if (ArmsHolderTransform == null)
                    ArmsHolderTransform = CameraTransform.Find("ArmsHolder");
            }
            if (ArmsSway == null && ArmsHolderTransform != null)
                ArmsSway = ArmsHolderTransform.GetComponent<FPSHandSway>();
            if (ArmsHolderTransform != null)
            {
                if (RightArmPose == null)
                {
                    var rt = ArmsHolderTransform.Find("Right_Arm");
                    if (rt != null) RightArmPose = rt.GetComponent<HandPoseController>();
                }
                if (LeftArmPose == null)
                {
                    var lt = ArmsHolderTransform.Find("Left_Arm");
                    if (lt != null) LeftArmPose = lt.GetComponent<HandPoseController>();
                }
            }
            if (RightArmPose == null && ArmsHolderTransform != null)
                RightArmPose = ArmsHolderTransform.GetComponentInChildren<HandPoseController>(true);
            _fpsArmsLayer = LayerMask.NameToLayer("FPS_Arms");
            if (HeldFirewoodVisual == null && CameraTransform != null)
            {
                var fwTr = CameraTransform.Find("HeldFirewoodLog");
                if (fwTr != null) HeldFirewoodVisual = fwTr.gameObject;
            }
            if (HeldTongsVisual == null && CameraTransform != null)
            {
                var tTr = CameraTransform.Find("HeldFurnaceTongs");
                if (tTr != null)
                {
                    HeldTongsVisual = tTr.gameObject;
                    HeldTongsAnimator = tTr.GetComponent<FurnaceTongsAnimator>();
                }
            }
            if (HeldWaterCanVisual == null && CameraTransform != null)
            {
                var wTr = CameraTransform.Find("HeldWaterCan");
                if (wTr != null) HeldWaterCanVisual = wTr.gameObject;
            }
            if (HeldFirewoodVisual != null) HeldFirewoodVisual.SetActive(false);
            if (HeldTongsVisual != null) HeldTongsVisual.SetActive(false);
            if (HeldWaterCanVisual != null)
            {
                CaptureWaterCanRefs();
                HeldWaterCanVisual.SetActive(false);
            }

            if (ArmsSway != null)
                ArmsSway.OnAfterArmsUpdated += OnAfterArmsUpdatedSync;
        }

        private void OnDestroy()
        {
            if (ArmsSway != null)
                ArmsSway.OnAfterArmsUpdated -= OnAfterArmsUpdatedSync;
        }

        private void OnAfterArmsUpdatedSync() => SyncHeldItemToHandSocket(false);

        private static void SetLayerRecursive(GameObject go, int layer)
        {
            if (go == null || layer < 0) return;
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayerRecursive(child.gameObject, layer);
        }

        public void TriggerHandAction(HandActionAnimType anim, HandPoseType? tempPose = null)
        {
            ArmsSway?.PlayActionAnim(anim);
            if (anim == HandActionAnimType.PressInteract)
                _pressPointTimer = 0.28f;
            else if (anim == HandActionAnimType.PlaceItem || anim == HandActionAnimType.TossDrop)
                _releaseOpenHandTimer = 0.24f;
            if (tempPose.HasValue && RightArmPose != null)
            {
                _lastAutoHandPose = tempPose.Value;
                RightArmPose.SetPose(tempPose.Value, 0.10f);
            }
        }

        public void InitializeSpawn(Vector3 pos, float yaw, float pitch)
        {
            if (_cc != null) _cc.enabled = false;
            transform.position = pos;
            if (_cc != null) _cc.enabled = true;
            _yaw = yaw;
            _pitch = pitch;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (CameraTransform != null)
                CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        public void SetCursorLocked(bool locked)
        {
            _cursorLocked = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }

        private void Update()
        {
            var gm = PencilRoomGameManager.Instance;
            if (gm == null || !gm.IsGameplayActive)
            {
                IsWorkingStation = false;
                IsInspecting = false;
                IsStationZooming = false;
                UIManager.Instance?.HideInteractPrompt();
                return;
            }

            var kb = Keyboard.current;
            var mouse = Mouse.current;

            if (FocusedStation != null && !FocusedStation.KeepsFocusActive)
                FocusedStation = null;

            bool freeCur = UsesFreeCursor;
            if (freeCur)
            {
                if (_cursorLocked || Cursor.lockState != CursorLockMode.None || !Cursor.visible)
                    SetCursorLocked(false);
                _wasUsingFreeCursor = true;
            }
            else if (_wasUsingFreeCursor)
            {
                SetCursorLocked(true);
                _wasUsingFreeCursor = false;
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame && !_cursorLocked && !freeCur)
                SetCursorLocked(true);

            if (kb != null && kb.escapeKey.wasPressedThisFrame && IsFocusMode)
            {
                if (FocusedStation != null && FocusedStation.Kind == StationKind.InspectionTray)
                    FocusedStation.OnSharpenerFocusExited(gm);
                ExitFocusMode();
                IsWorkingStation = false;
                IsStationZooming = false;
                PencilRoomAudio.Instance?.PlayScrollTick(0.65f);
                UIManager.GetOrCreate().ShowNotification("Đã thoát Focus Mode — nhìn vào trạm bấm [F] để tiếp tục.", ToastType.Info, 2.5f);
                return;
            }

            if (kb != null && gm.IsPlayerHidingInArchive && (kb.fKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame || kb.cKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame))
            {
                gm.ExitArchiveHideSpot();
                return;
            }

            HandleMovementAndCrouch(kb);
            UpdateRaycast();
            if (FocusedStation != null) HoveredStation = FocusedStation;
            HandleGrabAndInspect(kb, mouse, gm);
            HandleStationWork(kb, mouse, gm);
            HandleLook(mouse);
            UpdateHeldTransform();
            SyncInteractionPromptUI();
        }

        private void SyncInteractionPromptUI()
        {
            bool inSharpener = IsFocusMode && FocusedStation != null && FocusedStation.IsSharpenerPhase;
            bool hasTarget = HoveredStation != null || HoveredItem != null || HoveredDrawer != null || HoveredFurnacePart != null || HoveredTongs != null || HoveredGloves != null;
            if (inSharpener || (!IsFocusMode && !hasTarget && !IsHoldingWaterCan && !IsHoldingTongs))
            {
                UIManager.Instance?.HideInteractPrompt();
                return;
            }

            string prompt = GetInteractionPrompt();
            if (string.IsNullOrWhiteSpace(prompt))
                UIManager.Instance?.HideInteractPrompt();
            else
                UIManager.GetOrCreate().ShowInteractPrompt(prompt);
        }


        public void EnterFocusMode(WorkStation station)
        {
            if (station == null) return;
            FocusedStation = station;
        }

        public void ExitFocusMode()
        {
            FocusedStation = null;
            if (_wasUsingFreeCursor)
            {
                _wasUsingFreeCursor = false;
                var gm = PencilRoomGameManager.Instance;
                if (gm != null && gm.IsGameplayActive)
                    SetCursorLocked(true);
            }
        }

        public void AddCameraImpulse(float intensity)
        {
            _shakeIntensity = Mathf.Min(0.015f, Mathf.Max(_shakeIntensity, intensity));
        }

        private Vector3 GetFocusCameraOffset(WorkStation st)
        {
            return st.Kind switch
            {
                StationKind.ViseAndGroove when st.IsFittingLeadAnim => new Vector3(0.01f, 0.145f, -0.255f),
                StationKind.ViseAndGroove when st.IsViseCrankingPhase => new Vector3(-0.42f, 0.22f, -0.66f),
                StationKind.ViseAndGroove => new Vector3(0.00f, 0.44f, -0.46f),
                StationKind.GlueAndPress when st.IsFittingLeadAnim => st.transform.TransformDirection(new Vector3(0.00f, 0.165f, -0.235f)),
                StationKind.GlueAndPress when st.IsPressingPhase => st.transform.TransformDirection(new Vector3(0.00f, 0.86f, -0.94f)),
                StationKind.GraphiteCutter when st.IsStation2Extruding => new Vector3(0.86f, 0.44f, -0.92f),
                StationKind.GraphiteCutter when st.IsDoughTransferring => new Vector3(0.46f, 0.62f, -1.06f),
                StationKind.GraphiteCutter => new Vector3(0.00f, 0.46f, -0.58f),
                StationKind.LeadKiln when (st.IsKilnAutoBaking || st.IsKilnExtracting) => st.transform.TransformDirection(new Vector3(0.02f, 0.02f, -0.92f)),
                StationKind.LeadKiln => ((st.GetKilnTempKnobWorldPos() + st.GetKilnTimeKnobWorldPos()) * 0.5f + Vector3.up * 0.06f - st.transform.forward * 0.52f) - st.SlotAnchor.position,
                StationKind.GlueAndPress => st.transform.TransformDirection(new Vector3(-0.14f, 0.38f, -0.62f)),
                StationKind.TrimAndSand => st.transform.TransformDirection(new Vector3(0f, 0.26f, -0.36f)),
                StationKind.PaintAndFerrule => st.transform.TransformDirection(new Vector3(-0.13f, 0.50f, -0.72f)),
                StationKind.InspectionTray => st.transform.TransformDirection(new Vector3(0.32f, 0.22f, -0.70f)),
                _ => new Vector3(-0.005f, 0.008f, -0.340f)
            };
        }

        private void HandleMovementAndCrouch(Keyboard kb)
        {
            Vector2 move = Vector2.zero;
            bool sprint = false;
            bool crouch = false;

            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1f;
                sprint = kb.leftShiftKey.isPressed;
                crouch = kb.leftCtrlKey.isPressed || kb.cKey.isPressed;
            }

            bool hidingInArchive = PencilRoomGameManager.Instance != null && PencilRoomGameManager.Instance.IsPlayerHidingInArchive;
            _isCrouching = hidingInArchive || (!IsFocusMode && crouch);
            float targetEye = hidingInArchive ? 0.94f : (_isCrouching ? 0.98f : 1.60f);
            _eyeHeight = Mathf.Lerp(_eyeHeight, targetEye, Time.deltaTime * 10f);

            if (move.sqrMagnitude > 1f) move.Normalize();
            bool isMoving = !IsFocusMode && move.sqrMagnitude > 0.05f && _cc.isGrounded;
            if (isMoving) _headBobTimer += Time.deltaTime * (sprint ? 12.5f : 8.5f);
            float bobY = isMoving ? Mathf.Sin(_headBobTimer) * 0.024f : 0f;
            float bobX = isMoving ? Mathf.Cos(_headBobTimer * 0.5f) * 0.014f : 0f;

            bool leaningAtBench = IsFocusMode || ((IsWorkingStation || IsStationZooming) && HoveredStation != null && HoveredStation.LocksCameraWhileWorking);
            bool closeVise = IsFocusMode || (leaningAtBench && HoveredStation != null && HoveredStation.Kind == StationKind.ViseAndGroove);
            Vector3 targetLean = closeVise ? new Vector3(0f, -0.24f, 0.30f) : (leaningAtBench ? new Vector3(0f, -0.09f, 0.22f) : Vector3.zero);
            _leanOffset = Vector3.Lerp(_leanOffset, targetLean, Time.deltaTime * 9f);

            _shakeIntensity = Mathf.MoveTowards(_shakeIntensity, 0f, Time.deltaTime * 0.085f);
            Vector3 shakeVec = _shakeIntensity > 0.0005f
                ? new Vector3(Random.Range(-1f, 1f), Random.Range(-1f, 1f), 0f) * _shakeIntensity
                : Vector3.zero;

            if (CameraTransform != null)
            {
                if (IsFocusMode && FocusedStation != null && FocusedStation.SlotAnchor != null)
                {
                    Vector3 targetFocusWorld = FocusedStation.SlotAnchor.position + GetFocusCameraOffset(FocusedStation);
                    CameraTransform.position = Vector3.Lerp(CameraTransform.position, targetFocusWorld, Time.deltaTime * 9f) + shakeVec;
                }
                else
                {
                    CameraTransform.localPosition = Vector3.Lerp(
                        CameraTransform.localPosition,
                        new Vector3(bobX, _eyeHeight - 0.875f + bobY, 0f) + _leanOffset,
                        Time.deltaTime * 12f) + shakeVec;
                }
            }

            // Lock WASD while hiding, in Focus Mode, or actively holding a station tool
            if (hidingInArchive || IsFocusMode || ((IsWorkingStation || IsStationZooming) && HoveredStation != null && HoveredStation.LocksCameraWhileWorking))
                move = Vector2.zero;

            float spd = _isCrouching ? CrouchSpeed : (sprint ? SprintSpeed : MoveSpeed);
            Vector3 horiz = (transform.forward * move.y + transform.right * move.x) * spd;

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel += -16f * Time.deltaTime;
            if (_cc.enabled)
                _cc.Move((horiz + Vector3.up * _verticalVel) * Time.deltaTime);
        }

        private void HandleLook(Mouse mouse)
        {
            if (_cam != null)
            {
                bool isPressing = IsFocusMode && FocusedStation != null && FocusedStation.IsPressingPhase;
                bool isGluing = IsFocusMode && FocusedStation != null && FocusedStation.IsGluingPhase;
                bool isPainting = IsFocusMode && FocusedStation != null && FocusedStation.IsPaintingPhase;
                float pressPunch = isPressing ? FocusedStation.PressResistance01 * 4.5f : 0f;
                bool isStation2 = IsFocusMode && FocusedStation != null && (FocusedStation.Kind == StationKind.GraphiteCutter || FocusedStation.Kind == StationKind.ViseAndGroove);
                float baseFocusFov = isPressing ? 56f : (isPainting ? 56f : (isStation2 ? 52f : (isGluing ? 50f : 44f)));
                float targetFov = IsFocusMode ? (baseFocusFov - pressPunch) : ((IsInspecting || IsStationZooming) ? (_baseFov - 13f) : _baseFov);
                _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, targetFov, Time.deltaTime * 10f);
                if (_armsCam != null) _armsCam.fieldOfView = _cam.fieldOfView;
            }
            if (mouse == null || (!_cursorLocked && !UsesFreeCursor)) return;

            if (IsFocusMode && FocusedStation != null && FocusedStation.SlotAnchor != null && CameraTransform != null)
            {
                Vector3 lookOffset = FocusedStation.Kind switch
                {
                    StationKind.ViseAndGroove when FocusedStation.IsFittingLeadAnim => new Vector3(0f, 0.008f, 0f),
                    StationKind.ViseAndGroove when FocusedStation.IsViseCrankingPhase => new Vector3(-0.18f, -0.08f, 0.00f),
                    StationKind.ViseAndGroove => new Vector3(0f, -0.02f, 0.00f),
                    StationKind.GlueAndPress when FocusedStation.IsFittingLeadAnim => FocusedStation.transform.TransformDirection(new Vector3(0f, 0.006f, 0f)),
                    StationKind.GlueAndPress when FocusedStation.IsPressingPhase => FocusedStation.transform.TransformDirection(new Vector3(0f, 0.36f, 0f)),
                    StationKind.GraphiteCutter when FocusedStation.IsStation2Extruding => new Vector3(0.84f, 0.04f, -0.08f),
                    StationKind.GraphiteCutter when FocusedStation.IsDoughTransferring => new Vector3(0.46f, 0.16f, 0.08f),
                    StationKind.GraphiteCutter => new Vector3(0.00f, -0.02f, 0.00f),
                    StationKind.LeadKiln when (FocusedStation.IsKilnAutoBaking || FocusedStation.IsKilnExtracting) => new Vector3(0.02f, 0.02f, 0f),
                    StationKind.LeadKiln => ((FocusedStation.GetKilnTempKnobWorldPos() + FocusedStation.GetKilnTimeKnobWorldPos()) * 0.5f + Vector3.up * 0.06f) - FocusedStation.SlotAnchor.position,
                    StationKind.GlueAndPress => FocusedStation.transform.TransformDirection(new Vector3(-0.12f, 0.04f, -0.02f)),
                    StationKind.TrimAndSand => FocusedStation.transform.TransformDirection(new Vector3(0f, 0.01f, 0.03f)),
                    StationKind.PaintAndFerrule => FocusedStation.transform.TransformDirection(new Vector3(-0.11f, -0.02f, -0.04f)),
                    StationKind.InspectionTray => FocusedStation.transform.TransformDirection(new Vector3(0.24f, 0.11f, 0.02f)),
                    _ => new Vector3(0.005f, -0.010f, 0f)
                };
                // Compute aim vector from the final focus camera anchor so approaching from the back/opposite side of the bench
                // rotates cleanly in one smooth arc straight onto the workpiece (never stuck staring away at the chair!).
                Vector3 targetCamPos = FocusedStation.SlotAnchor.position + GetFocusCameraOffset(FocusedStation);
                Vector3 toSlot = (FocusedStation.SlotAnchor.position + lookOffset) - targetCamPos;
                if (toSlot.sqrMagnitude > 0.001f)
                {
                    Vector3 flat = new Vector3(toSlot.x, 0f, toSlot.z);
                    if (flat.sqrMagnitude > 0.001f)
                    {
                        float targetYaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
                        _yaw = Mathf.LerpAngle(_yaw, targetYaw, Time.deltaTime * 10f);
                        transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                    }
                    Vector3 dir = toSlot.normalized;
                    float maxPitch = (FocusedStation.Kind == StationKind.ViseAndGroove
                        || FocusedStation.Kind == StationKind.GraphiteCutter
                        || FocusedStation.Kind == StationKind.GlueAndPress
                        || FocusedStation.Kind == StationKind.PaintAndFerrule) ? 56f : 42f;
                    float targetPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(dir.y, -0.95f, 0.95f)) * Mathf.Rad2Deg, 2f, maxPitch);
                    _pitch = Mathf.Lerp(_pitch, targetPitch, Time.deltaTime * 10f);
                    CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                }
                return;
            }
            
            if (IsInspecting || (HoveredStation != null && HoveredStation.LocksCameraWhileWorking && (IsWorkingStation || IsStationZooming)))
            {
                if (HoveredStation != null && HoveredStation.Kind == StationKind.ViseAndGroove && IsWorkingStation && CameraTransform != null)
                {
                    _pitch = Mathf.Lerp(_pitch, 40f, Time.deltaTime * 6f);
                    CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
                }
                return;
            }
            
            Vector2 d = mouse.delta.ReadValue();
            float sens = PencilRoomGameManager.Instance != null && PencilRoomGameManager.Instance.Profile.AssistMode
                ? MouseSensitivity * 0.68f
                : MouseSensitivity;
            _yaw += d.x * sens;
            _pitch = Mathf.Clamp(_pitch - d.y * sens, -82f, 82f);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (CameraTransform != null)
                CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }


    }
}
