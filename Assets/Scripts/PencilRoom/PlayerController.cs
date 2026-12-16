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
    public class PlayerController : MonoBehaviour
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

        public bool TryPickupFirewoodLog()
        {
            if (!IsHoldingTongs || IsHoldingFirewood || HeldItem != null) return false;
            if (HeldFirewoodVisual == null && CameraTransform != null)
            {
                var fwTr = CameraTransform.Find("HeldFirewoodLog");
                if (fwTr != null) HeldFirewoodVisual = fwTr.gameObject;
            }
            if (HeldFirewoodVisual == null) return false;

            HeldFirewoodVisual.SetActive(true);
            HeldTongsAnimator?.Clamp();
            TriggerHandAction(HandActionAnimType.ReachGrab, HandPoseType.GrabBlock);
            return true;
        }

        public void ConsumeHeldFirewood()
        {
            if (HeldFirewoodVisual != null)
                HeldFirewoodVisual.SetActive(false);
            HeldTongsAnimator?.Release();
            TriggerHandAction(HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
        }

        public void DropHeldFirewood()
        {
            if (!IsHoldingFirewood) return;
            HeldFirewoodVisual.SetActive(false);
            HeldTongsAnimator?.Release();
            TriggerHandAction(HandActionAnimType.TossDrop, HandPoseType.OpenReach);
            PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
            UIManager.GetOrCreate().ShowNotification("Đã nhả thanh củi khỏi kẹp sắt.", ToastType.Info, 2.0f);
        }

        public void SetHoldingTongs(bool equip, FurnaceTongsAnimator worldStand = null)
        {
            if (worldStand != null) _worldTongsStand = worldStand;
            if (HeldTongsVisual == null && CameraTransform != null)
            {
                var tTr = CameraTransform.Find("HeldFurnaceTongs");
                if (tTr != null)
                {
                    HeldTongsVisual = tTr.gameObject;
                    HeldTongsAnimator = tTr.GetComponent<FurnaceTongsAnimator>();
                }
            }
            if (!equip && IsHoldingFirewood)
                DropHeldFirewood();
            if (equip && IsHoldingWaterCan)
                SetHoldingWaterCan(false);
            if (HeldTongsVisual != null)
                HeldTongsVisual.SetActive(equip);
            if (_worldTongsStand != null)
                _worldTongsStand.SetWorldVisualVisible(!equip);
            if (equip)
                HeldTongsAnimator?.PlayDoubleClack();
            PencilRoomAudio.Instance?.PlayPressClank();
            TriggerHandAction(equip ? HandActionAnimType.ReachGrab : HandActionAnimType.PlaceItem, equip ? HandPoseType.GrabBlock : HandPoseType.OpenReach);
        }

        private void CaptureWaterCanRefs()
        {
            if (HeldWaterCanVisual == null) return;
            if (!_waterCanBaseRotCaptured)
            {
                _waterCanBasePos = HeldWaterCanVisual.transform.localPosition;
                _waterCanBaseRot = HeldWaterCanVisual.transform.localRotation;
                _waterCanBaseRotCaptured = true;
            }
            if (_heldWaterCanCapAnim == null)
            {
                _heldWaterCanCapAnim = HeldWaterCanVisual.GetComponent<WaterCanCapAnimator>();
                if (_heldWaterCanCapAnim == null)
                    _heldWaterCanCapAnim = HeldWaterCanVisual.AddComponent<WaterCanCapAnimator>();
                _heldWaterCanCapAnim.ConfigureForHeldCan();
            }
            if (_waterCanSpoutTransform == null)
            {
                foreach (Transform ch in HeldWaterCanVisual.GetComponentsInChildren<Transform>(true))
                {
                    if (ch.name == "Mesh_0.017" || ch.name.IndexOf("cap", System.StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        // Create a fixed spout marker at the neck of the can so water pours from the neck even after Mesh_0.017 flies off!
                        var neckMarker = HeldWaterCanVisual.transform.Find("WaterSpoutNeckMarker");
                        if (neckMarker == null)
                        {
                            var go = new GameObject("WaterSpoutNeckMarker");
                            go.transform.SetParent(ch.parent, false);
                            go.transform.localPosition = ch.localPosition;
                            go.transform.localRotation = ch.localRotation;
                            neckMarker = go.transform;
                        }
                        _waterCanSpoutTransform = neckMarker;
                        break;
                    }
                }
            }
        }

        private void UpdateWaterPourStreamVisual(bool active, Vector3 bowlWorldPos)
        {
            if (!active || HeldWaterCanVisual == null || !HeldWaterCanVisual.activeSelf || _waterPourTilt01 < 0.25f)
            {
                if (_waterPourStreamTr != null && _waterPourStreamTr.gameObject.activeSelf)
                    _waterPourStreamTr.gameObject.SetActive(false);
                return;
            }

            if (_waterPourStreamTr == null)
            {
                var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                go.name = "WaterPourStreamVFX";
                Destroy(go.GetComponent<Collider>());
                Shader s = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
                _waterPourStreamMat = new Material(s);
                if (_waterPourStreamMat.HasProperty("_Surface")) _waterPourStreamMat.SetFloat("_Surface", 1f);
                if (_waterPourStreamMat.HasProperty("_SrcBlend")) _waterPourStreamMat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                if (_waterPourStreamMat.HasProperty("_DstBlend")) _waterPourStreamMat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                if (_waterPourStreamMat.HasProperty("_ZWrite")) _waterPourStreamMat.SetFloat("_ZWrite", 0f);
                _waterPourStreamMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                _waterPourStreamMat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
                Color wc = new Color(0.46f, 0.84f, 0.98f, 0.78f);
                if (_waterPourStreamMat.HasProperty("_BaseColor")) _waterPourStreamMat.SetColor("_BaseColor", wc);
                if (_waterPourStreamMat.HasProperty("_Color")) _waterPourStreamMat.SetColor("_Color", wc);
                go.GetComponent<Renderer>().sharedMaterial = _waterPourStreamMat;
                _waterPourStreamTr = go.transform;
            }

            if (!_waterPourStreamTr.gameObject.activeSelf)
                _waterPourStreamTr.gameObject.SetActive(true);

            Vector3 spoutPos = _waterCanSpoutTransform != null
                ? _waterCanSpoutTransform.position
                : HeldWaterCanVisual.transform.TransformPoint(new Vector3(-0.08f, 0.14f, 0.04f));

            Vector3 targetPos = bowlWorldPos + Vector3.up * 0.02f;
            Vector3 delta = targetPos - spoutPos;
            float dist = Mathf.Clamp(delta.magnitude, 0.08f, 1.40f);
            Vector3 dir = delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector3.down;

            float pulse = 1f + Mathf.Sin(Time.time * 28f) * 0.16f;
            float radius = Mathf.Lerp(0.005f, 0.013f, _waterPourTilt01) * pulse;
            _waterPourStreamTr.position = spoutPos + dir * (dist * 0.5f);
            _waterPourStreamTr.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            _waterPourStreamTr.localScale = new Vector3(radius, dist * 0.5f, radius);
        }

        public void SetHoldingWaterCan(bool equip)
        {
            if (HeldWaterCanVisual == null && CameraTransform != null)
            {
                var wTr = CameraTransform.Find("HeldWaterCan");
                if (wTr != null)
                    HeldWaterCanVisual = wTr.gameObject;
            }
            if (equip && IsHoldingTongs)
                SetHoldingTongs(false);
            if (HeldWaterCanVisual != null)
            {
                CaptureWaterCanRefs();
                HeldWaterCanVisual.SetActive(equip);
                if (_waterCanBaseRotCaptured)
                {
                    HeldWaterCanVisual.transform.localPosition = _waterCanBasePos;
                    HeldWaterCanVisual.transform.localRotation = _waterCanBaseRot;
                }
                IsHeldWaterCanCapOpen = false;
                _heldWaterCanCapAnim?.CloseCapImmediate();
            }
            _waterPourTilt01 = 0f;
            _waterCanBlockedShake = 0f;
            if (!equip)
            {
                UpdateWaterPourStreamVisual(false, Vector3.zero);
                if (_wasShowingWaterHud)
                {
                    _wasShowingWaterHud = false;
                    ThePencilRoom.UI.WorkshopHUDManager.Instance?.HideProgress();
                }
            }
            TriggerHandAction(equip ? HandActionAnimType.ReachGrab : HandActionAnimType.PlaceItem, equip ? HandPoseType.GrabBlock : HandPoseType.OpenReach);
        }

        public void SetWearingHeatGloves(bool wearing)
        {
            IsWearingHeatGloves = wearing;
            Color gloveTint = wearing ? new Color(0.46f, 0.25f, 0.13f) : new Color(0.58f, 0.56f, 0.52f);
            void TintHand(Transform handTr)
            {
                if (handTr == null) return;
                foreach (var r in handTr.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.material != null)
                    {
                        if (r.material.HasProperty("_BaseColor")) r.material.SetColor("_BaseColor", gloveTint);
                        if (r.material.HasProperty("_Color")) r.material.SetColor("_Color", gloveTint);
                    }
                }
            }
            TintHand(GloveHandTransform);
            TintHand(LeftGloveHandTransform);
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

        private void UpdateRaycast()
        {
            HoveredItem = null;
            HoveredStation = null;
            HoveredDrawer = null;
            HoveredFurnacePart = null;
            HoveredTongs = null;
            HoveredGloves = null;
            if (CameraTransform == null) return;

            Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
            RaycastHit[] hits = Physics.RaycastAll(ray, 3.8f);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

            foreach (var hit in hits)
            {
                if (hit.collider == null) continue;
                var item = hit.collider.GetComponentInParent<PencilItem>();
                if (item != null)
                {
                    if (item == HeldItem) continue;
                    if (HoveredItem == null) HoveredItem = item;
                }

                var furnacePart = hit.collider.GetComponent<FurnaceInteractTrigger>();
                if (furnacePart != null && HoveredFurnacePart == null)
                {
                    HoveredFurnacePart = furnacePart;
                }

                var gloves = hit.collider.GetComponentInParent<FurnaceHeatGlovesPickup>();
                if (gloves != null && HoveredGloves == null)
                {
                    HoveredGloves = gloves;
                }

                var tongs = hit.collider.GetComponentInParent<FurnaceTongsAnimator>();
                if (tongs != null && HoveredTongs == null)
                {
                    HoveredTongs = tongs;
                }

                var drawer = hit.collider.GetComponentInParent<WorkshopDrawerController>();
                if (drawer != null && HoveredDrawer == null)
                {
                    HoveredDrawer = drawer;
                }

                var st = hit.collider.GetComponentInParent<WorkStation>();
                if (st != null && HoveredStation == null)
                {
                    HoveredStation = st;
                    HoveredHitPoint = hit.point;
                }

                // Stop raycast only at solid room walls/floor/door, not held items or workbench surface
                string n = hit.collider.name;
                if (n.StartsWith("Wall_") || n.StartsWith("Floor_") || n == "DoorLeaf")
                    break;
            }

            // Assistive spherecast fallback if crosshair slightly misses small loose parts on floor/desk
            if (HoveredItem == null && HoveredStation == null && HoveredFurnacePart == null && Physics.SphereCast(ray, 0.14f, out RaycastHit sHit, 3.6f))
            {
                var item = sHit.collider.GetComponentInParent<PencilItem>();
                if (item != null && item != HeldItem) HoveredItem = item;
                HoveredStation = sHit.collider.GetComponentInParent<WorkStation>();
                if (HoveredStation != null) HoveredHitPoint = sHit.point;
            }
        }

        private void HandleGrabAndInspect(Keyboard kb, Mouse mouse, PencilRoomGameManager gm)
        {
            IsInspecting = HeldItem != null && mouse != null && mouse.rightButton.isPressed && _cursorLocked;

            if (IsInspecting && mouse != null)
            {
                Vector2 md = mouse.delta.ReadValue();
                float rotMult = gm.Profile.AssistMode ? 0.28f : 0.45f;
                _inspectRotOffset = Quaternion.AngleAxis(-md.x * rotMult, CameraTransform.up)
                    * Quaternion.AngleAxis(md.y * rotMult, CameraTransform.right)
                    * _inspectRotOffset;
            }

            // Stage 1: Must open Blue Water Can cap ([F] or [RMB]) first before tilting & pouring into Station 2 Mixing Bowl ([Hold LMB])!
            if (!IsFocusMode && IsHoldingWaterCan)
            {
                bool openCapPressed = (kb != null && kb.fKey.wasPressedThisFrame)
                    || (mouse != null && mouse.rightButton.wasPressedThisFrame);
                if (openCapPressed && !IsHeldWaterCanCapOpen)
                {
                    CaptureWaterCanRefs();
                    IsHeldWaterCanCapOpen = true;
                    _waterCanCapOpenTime = Time.time;
                    _heldWaterCanCapAnim?.PlayOpenCapAnimation();
                    TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.OpenReach);
                    UIManager.GetOrCreate().ShowNotification("Đã vặn bật nắp can nước! Giữ [Chuột trái] lên Bát trộn Trạm 2 để đổ nước.", ToastType.Success, 3.0f);
                }
            }

            bool lookingAtStation2 = HoveredStation != null && HoveredStation.Kind == StationKind.GraphiteCutter;
            bool capReadyToPour = IsHeldWaterCanCapOpen && (Time.time - _waterCanCapOpenTime >= 0.32f);
            bool tryingPourClosed = !IsFocusMode && IsHoldingWaterCan && !IsHeldWaterCanCapOpen && mouse != null && mouse.leftButton.wasPressedThisFrame && lookingAtStation2;
            if (tryingPourClosed)
            {
                _waterCanBlockedShake = 1f;
                PencilRoomAudio.Instance?.PlayScrollTick(0.75f);
                UIManager.GetOrCreate().ShowNotification("Can nước đang ĐÓNG NẮP! Bấm [F] hoặc [Chuột phải] để mở nắp trước khi đổ!", ToastType.Warning, 3.0f);
            }
            _waterCanBlockedShake = Mathf.MoveTowards(_waterCanBlockedShake, 0f, Time.deltaTime * 4.5f);

            bool pouringWaterNow = !IsFocusMode && IsHoldingWaterCan && capReadyToPour && mouse != null && mouse.leftButton.isPressed && lookingAtStation2;
            _waterPourTilt01 = Mathf.MoveTowards(_waterPourTilt01, pouringWaterNow ? 1f : 0f, Time.deltaTime * 5.8f);
            if (HeldWaterCanVisual != null && HeldWaterCanVisual.activeSelf && _waterCanBaseRotCaptured)
            {
                float slosh = pouringWaterNow ? Mathf.Sin(Time.time * 10.5f) * 3.2f : 0f;
                float shake = _waterCanBlockedShake > 0.01f ? Mathf.Sin(Time.time * 48f) * 9f * _waterCanBlockedShake : 0f;
                Vector3 pourOffset = new Vector3(-0.15f, 0.08f, 0.12f) * _waterPourTilt01;
                HeldWaterCanVisual.transform.localPosition = _waterCanBasePos + pourOffset;
                HeldWaterCanVisual.transform.localRotation = _waterCanBaseRot * Quaternion.Euler(20f * _waterPourTilt01, -18f * _waterPourTilt01, 78f * _waterPourTilt01 + slosh + shake);
            }
            if (pouringWaterNow)
            {
                HoveredStation.PourWaterContinuous(Time.deltaTime, gm);
                UpdateWaterPourStreamVisual(true, HoveredStation.GetStation2MortarWorldPos());
                float m01 = HoveredStation.Station2Moisture01;
                int mPct = Mathf.RoundToInt(m01 * 100f);
                string mTag = m01 < 0.35f ? $"{mPct}% (KHÔ)" : (m01 <= 0.75f ? $"{mPct}% (CHUẨN)" : $"{mPct}% (NHÃO!)");
                ThePencilRoom.UI.WorkshopHUDManager.Instance?.UpdateProgress("Đang đổ nước vào bát trộn...", m01, mTag);
                _wasShowingWaterHud = true;
            }
            else
            {
                UpdateWaterPourStreamVisual(false, Vector3.zero);
                if (_wasShowingWaterHud)
                {
                    _wasShowingWaterHud = false;
                    ThePencilRoom.UI.WorkshopHUDManager.Instance?.HideProgress();
                }
            }

            // Quick stow held tool (Tongs or Water Can) with [Q] so player never gets stuck!
            if (kb != null && kb.qKey.wasPressedThisFrame && !IsFocusMode)
            {
                if (IsHoldingWaterCan)
                {
                    SetHoldingWaterCan(false);
                    UIManager.GetOrCreate().ShowNotification("Đã đặt lại Can nước lên pallet.", ToastType.Info);
                    return;
                }
                if (IsHoldingTongs)
                {
                    SetHoldingTongs(false);
                    UIManager.GetOrCreate().ShowNotification("Đã đặt lại Kẹp sắt cạnh lò nung.", ToastType.Info);
                    return;
                }
            }

            if (kb != null && kb.eKey.wasPressedThisFrame)
            {
                // Never accidentally pick up / exit while actively inside Focus Mode! (Use [Esc] to exit Focus Mode.)
                if (IsFocusMode) return;

                // Heat Gloves pickup/toggle takes priority when looking directly at the leather gloves!
                if (HoveredGloves != null)
                {
                    HoveredGloves.Interact(this);
                    TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.OpenReach);
                    return;
                }

                // World Blacksmith Tongs stand pickup / put back!
                if (HoveredTongs != null && HoveredTongs.IsWorldStandTongs)
                {
                    HoveredTongs.InteractWorldPickup(this);
                    return;
                }

                // Prioritize Furnace per-part triggers (Door, Latch, AshDrawer, AshClue, Firebox, FirewoodPile)
                // unless the player is carrying an UnfiredLeadRod tray OR taking a baked GraphiteRod out of Station_LeadKiln.
                bool carryingLeadForKiln = HeldItem != null && HeldItem.PartKind == RawPartKind.UnfiredLeadRod;
                bool takingBakedTrayFromKiln = HoveredStation != null && HoveredStation.Kind == StationKind.LeadKiln
                    && HoveredStation.SlottedItem != null && HoveredStation.SlottedItem.PartKind == RawPartKind.GraphiteRod
                    && !IsHoldingFirewood && HeldItem == null;
                if (HoveredFurnacePart != null && !carryingLeadForKiln && !takingBakedTrayFromKiln)
                {
                    HoveredFurnacePart.InteractPrimary(this);
                    return;
                }

                if (IsHoldingFirewood)
                {
                    // Generous fallback: if looking anywhere at the Brick Furnace while carrying a firewood log with tongs, feed directly!
                    if (HoveredStation != null && HoveredStation.Kind == StationKind.LeadKiln)
                    {
                        var fCtrl = HoveredStation.GetComponentInChildren<FurnaceController>(true);
                        if (fCtrl != null)
                        {
                            fCtrl.TryFeedFirewood(this);
                            return;
                        }
                    }
                    DropHeldFirewood();
                    return;
                }

                if (IsHoldingWaterCan)
                {
                    if (HoveredStation != null && HoveredStation.Kind == StationKind.GraphiteCutter)
                    {
                        if (!IsHeldWaterCanCapOpen)
                            UIManager.GetOrCreate().ShowNotification("Can nước đang ĐÓNG NẮP! Bấm [F] hoặc [Chuột phải] để mở nắp trước khi đổ!", ToastType.Warning, 2.8f);
                        else
                            UIManager.GetOrCreate().ShowNotification("Giữ [Chuột trái] để nghiêng can đổ nước vào bát! (Bấm [Q] đặt lại can)", ToastType.Info, 2.5f);
                        return;
                    }
                    SetHoldingWaterCan(false);
                    UIManager.GetOrCreate().ShowNotification("Đã đặt lại Can nước lên pallet.", ToastType.Info);
                    return;
                }

                if (IsHoldingTongs)
                {
                    // Allow opening/closing the Brick Furnace door even if player aims at the outer furnace frame while holding tongs!
                    if (HoveredStation != null && HoveredStation.Kind == StationKind.LeadKiln)
                    {
                        var fCtrlT = HoveredStation.GetComponentInChildren<FurnaceController>(true);
                        if (fCtrlT != null)
                        {
                            fCtrlT.InteractPart(FurnacePartType.Door, this);
                            return;
                        }
                    }
                    SetHoldingTongs(false);
                    UIManager.GetOrCreate().ShowNotification("Đã cất Kẹp sắt lại cạnh lò nung.", ToastType.Info);
                    return;
                }

                if (HeldItem != null)
                {
                    // Only combine directly on loose (unclamped) items; items inside a WorkStation MUST go through TryAcceptHeldItem
                    // so Station 3 always triggers Lead Fit / Glue / Screw Press and Station 6 triggers Ferrule Crimp!
                    if (HoveredItem != null && !HoveredItem.IsClamped && HoveredStation == null && TryCombineHeldOntoHovered(gm))
                        return;

                    // Check if placing held item cleanly into a hovered WorkStation slot!
                    if (HoveredStation != null && HoveredStation.TryAcceptHeldItem(HeldItem, gm))
                    {
                        bool isScrap = HoveredStation.Kind == StationKind.ScrapBin;
                        ReleaseHeldReference();
                        TriggerHandAction(isScrap ? HandActionAnimType.TossDrop : HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
                        return;
                    }

                    // Otherwise release physically onto desk/floor
                    DropHeldItem();
                }
                else
                {
                    // Clamp/release non-stand tongs when looking directly at them
                    if (HoveredTongs != null && !HoveredTongs.IsWorldStandTongs && HoveredItem == null)
                    {
                        HoveredTongs.ToggleClamp();
                        TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.OpenReach);
                        return;
                    }

                    // Pick up Blue Water Can directly when interacting with Supply_Water (cap starts CLOSED — open with [F / RMB] before pouring!)
                    if (HoveredStation != null && HoveredStation.Kind == StationKind.SupplyWater)
                    {
                        SetHoldingWaterCan(true);
                        PencilRoomAudio.Instance?.PlayWoodBump(0.65f);
                        UIManager.GetOrCreate().ShowNotification("Đã cầm Can nước xanh (Đang đóng nắp) — Bấm [F] hoặc [Chuột phải] mở nắp rồi giữ [Chuột trái] đổ vào bát!", ToastType.Info, 3.6f);
                        return;
                    }

                    // Open/close wooden workbench drawer when looking directly at it
                    if (HoveredDrawer != null && HoveredItem == null)
                    {
                        HoveredDrawer.ToggleDrawer();
                        TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.OpenReach);
                        return;
                    }

                    // Pick up loose physical item OR ask WorkStation.TryTakeItem (enforces clamp/kiln locks!)
                    if (HoveredItem != null && !HoveredItem.IsClamped)
                    {
                        GrabItem(HoveredItem);
                    }
                    else if (HoveredStation != null)
                    {
                        if (HoveredStation.Kind == StationKind.LeadKiln && HoveredStation.SlottedItem == null)
                        {
                            var fCtrlEmpty = HoveredStation.GetComponentInChildren<FurnaceController>(true);
                            if (fCtrlEmpty != null)
                            {
                                fCtrlEmpty.InteractPart(FurnacePartType.Door, this);
                                return;
                            }
                        }
                        if (HoveredStation.Kind == StationKind.LoreClueProp)
                        {
                            TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.Point);
                            gm.InteractLoreClue(HoveredStation.LoreIndex);
                            return;
                        }
                        bool isScoopSupply = HoveredStation.Kind == StationKind.SupplyGraphite
                            || HoveredStation.Kind == StationKind.SupplyClay
                            || HoveredStation.Kind == StationKind.SupplyWater;
                        var spawned = HoveredStation.TryTakeItem(gm);
                        if (spawned != null)
                            GrabItem(spawned, isScoopSupply ? HandActionAnimType.ScoopAction : HandActionAnimType.ReachGrab);
                    }
                }
            }
        }

        private bool TryCombineHeldOntoHovered(PencilRoomGameManager gm)
        {
            if (HeldItem == null || HoveredItem == null || HoveredItem.IsClamped) return false;
            if (HoveredItem.PartKind != RawPartKind.PencilWorkpiece) return false;

            if (HeldItem.PartKind == RawPartKind.GraphiteRod && HoveredItem.Stage == PencilStage.Grooved)
            {
                if (HoveredItem.IsWoodRuined)
                {
                    gm.NotifyToast("Phôi gỗ đã nứt vỡ hoàn toàn — hãy vứt vào Thùng Phế Liệu [E]!", new Color(0.95f, 0.32f, 0.25f));
                    return true;
                }
                if (HeldItem.IsLeadBrittle)
                {
                    PencilRoomAudio.Instance?.PlayCrackError();
                    AddCameraImpulse(0.015f);
                    gm.TriggerImpactStamp("RẮC!! RUỘT CHÌ GIÒN GÃY VỤN!", new Color(0.96f, 0.24f, 0.20f), false, true);
                    gm.NotifyToast("Ruột chì bị GIÒN/BỞ do sai số muỗng than hoặc mức nhiệt lò! Xem bảng công thức trên tường sau Trạm 2.", new Color(0.98f, 0.36f, 0.26f));
                    Destroy(HeldItem.gameObject);
                    HeldItem = null;
                    return true;
                }
                float lenDiff = Mathf.Abs(HeldItem.CutLengthRatio - 0.80f);
                bool badGroove = HoveredItem.Quality.Straightness < 14 || HoveredItem.Quality.WoodCracked;
                HoveredItem.Quality.LengthAccuracy = Mathf.Clamp(Mathf.RoundToInt(10f - lenDiff * 24f), 2, 10);
                bool badLen = lenDiff > 0.14f || badGroove;
                HoveredItem.Quality.CoreAlignment = badGroove ? Mathf.Min(12, HoveredItem.Quality.CoreAlignment) : (badLen ? 11 : 19);
                HoveredItem.Quality.LeadMisaligned = badLen;
                HoveredItem.Grade = HeldItem.Grade;
                HoveredItem.IsFromBox7 = HoveredItem.IsFromBox7 || HeldItem.IsFromBox7;
                HoveredItem.Stage = PencilStage.LeadFitted;
                HoveredItem.RefreshVisuals();

                PencilRoomAudio.Instance?.PlayWoodBump(badGroove ? 0.85f : 0.6f);
                if (badGroove)
                    gm.NotifyToast("RÃNH BỊ LỆCH/NỨT — Lắp chì bị kênh & lỏng!", new Color(0.96f, 0.55f, 0.25f));
                else
                    gm.NotifyToast($"Đã lắp lõi Graphite {HoveredItem.Grade}! Giờ đem bôi keo & ghép nắp.", new Color(0.30f, 0.86f, 0.95f));
                Destroy(HeldItem.gameObject);
                HeldItem = null;
                TriggerHandAction(HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
                return true;
            }

            if (HeldItem.IsTopWoodHalf && HoveredItem.Stage == PencilStage.Glued)
            {
                HoveredItem.Stage = PencilStage.Assembled;
                HoveredItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.NotifyToast("Đã úp khối gỗ có rãnh lên thân bút! Bấm [E] đặt Trạm 3 ép chặt hoặc qua Trạm 4.", new Color(0.30f, 0.90f, 0.55f));
                Destroy(HeldItem.gameObject);
                HeldItem = null;
                TriggerHandAction(HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
                return true;
            }
            if (HeldItem.PartKind == RawPartKind.PencilWorkpiece && HeldItem.Stage == PencilStage.RawBlock && HoveredItem.Stage == PencilStage.Glued)
            {
                gm.NotifyToast("Khối gỗ chưa tạo rãnh! Mang qua Trạm 1 (Kẹp Ê-tô) cắt rãnh trước rồi mới úp lên!", new Color(0.95f, 0.65f, 0.28f));
                return true;
            }

            if (HeldItem.PartKind == RawPartKind.FerruleKit && HoveredItem.Stage == PencilStage.Painted)
            {
                HoveredItem.Stage = PencilStage.Completed;
                HoveredItem.Quality.FerruleAndEraser = gm.Profile.HasAutoClamp ? 10 : Random.Range(8, 11);
                HoveredItem.RefreshVisuals();
                PencilRoomAudio.Instance?.PlayPressClank();
                gm.NotifyToast("HOÀN THÀNH BÚT CHÌ! Đem đặt lên Khay Kiểm Tra để chấm điểm.", new Color(0.98f, 0.78f, 0.24f));
                Destroy(HeldItem.gameObject);
                HeldItem = null;
                TriggerHandAction(HandActionAnimType.PlaceItem, HandPoseType.OpenReach);
                return true;
            }

            return false;
        }

        private void HandleStationWork(Keyboard kb, Mouse mouse, PencilRoomGameManager gm)
        {
            bool gluingInFocus = IsFocusMode && FocusedStation != null && FocusedStation.IsGluingPhase;
            // While holding the Blue Water Can, [F] is dedicated to opening the cap (never jump into Station Focus Mode!)
            if (IsHoldingWaterCan)
            {
                IsWorkingStation = false;
                IsStationZooming = false;
                return;
            }
            if (kb != null && kb.fKey.wasPressedThisFrame && HoveredFurnacePart != null && !IsFocusMode)
            {
                HoveredFurnacePart.InteractSecondary(this);
                return;
            }
            if (kb != null && kb.fKey.wasPressedThisFrame && HoveredStation != null && !gluingInFocus)
            {
                if (!IsFocusMode)
                    TriggerHandAction(HandActionAnimType.PressInteract, HandPoseType.Point);
                HoveredStation.OnInteractKeyF(this, gm);
                return;
            }
            if (kb != null && kb.rKey.wasPressedThisFrame && HoveredStation != null && !IsFocusMode)
            {
                HoveredStation.OnInteractKeyR(this, gm);
                return;
            }

            if (kb != null && kb.qKey.wasPressedThisFrame)
            {
                if (HoveredStation != null && HoveredStation.SlottedItem != null)
                {
                    gm.InspectPencilItem(HoveredStation.SlottedItem);
                }
                else if (HeldItem != null)
                {
                    gm.InspectPencilItem(HeldItem);
                }
            }

            bool mouseActive = _cursorLocked || UsesFreeCursor;
            bool lmbHeld = mouse != null && mouse.leftButton.isPressed && mouseActive;
            bool lmbDown = mouse != null && mouse.leftButton.wasPressedThisFrame && mouseActive;
            bool lmbUp = mouse != null && mouse.leftButton.wasReleasedThisFrame && mouseActive;
            bool rmbHeld = HeldItem == null && mouse != null && mouse.rightButton.isPressed && mouseActive;
            bool rmbDown = HeldItem == null && mouse != null && mouse.rightButton.wasPressedThisFrame && mouseActive;
            float scrollY = mouse != null && mouseActive ? mouse.scroll.ReadValue().y : 0f;
            float scrollSteps = Mathf.Abs(scrollY) > 0.01f ? Mathf.Sign(scrollY) : 0f;
            Vector2 md = mouse != null && mouseActive ? mouse.delta.ReadValue() : Vector2.zero;

            float rotAxis = 0f;
            float pushAxis = 0f;
            if (kb != null)
            {
                if (kb.dKey.isPressed) rotAxis += 1f;
                if (kb.aKey.isPressed) rotAxis -= 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) pushAxis += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) pushAxis -= 1f;
            }
            MoveForwardAxis = pushAxis;
            ShiftHeld = kb != null && kb.leftShiftKey.isPressed;
            CtrlHeld = kb != null && (kb.leftCtrlKey.isPressed || kb.cKey.isPressed);
            bool rDown = kb != null && kb.rKey.wasPressedThisFrame;
            bool spaceDown = kb != null && kb.spaceKey.wasPressedThisFrame;

            IsStationZooming = !IsFocusMode && rmbHeld && HoveredStation != null && HoveredStation.SlottedItem != null;
            IsWorkingStation = lmbHeld && HoveredStation != null && HoveredStation.SlottedItem != null;

            // Never hijack [LMB] into Station Focus Mode while player is holding Blue Water Can or Blacksmith Tongs!
            if (IsHoldingWaterCan || IsHoldingTongs)
            {
                IsWorkingStation = false;
                IsStationZooming = false;
                return;
            }

            var activeStation = IsFocusMode && FocusedStation != null ? FocusedStation : HoveredStation;
            if (activeStation != null)
            {
                activeStation.ProcessStationInput(
                    this, gm, HoveredHitPoint, md, scrollSteps, rotAxis,
                    lmbHeld, lmbDown, lmbUp, rmbHeld, rmbDown, rDown, spaceDown, Time.deltaTime);
            }
        }

        public void GrabItem(PencilItem item, HandActionAnimType anim = HandActionAnimType.ReachGrab)
        {
            if (item == null) return;
            if (HoveredStation != null) HoveredStation.NotifyItemPickedUp(item);

            HeldItem = item;
            item.IsClamped = false;
            item.transform.SetParent(null, true);
            item.transform.localScale = Vector3.one;
            item.Rb.isKinematic = true;
            item.Rb.useGravity = false;
            var col = item.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            _inspectRotOffset = Quaternion.identity;

            // Render held item in the same FPS_Arms overlay depth buffer as the rigged hands ONLY when FPS arms are visible
            if (ShowFpsArms && RightArmPose != null && _fpsArmsLayer >= 0)
                SetLayerRecursive(item.gameObject, _fpsArmsLayer);

            bool twoHandTray = item.PartKind == RawPartKind.UnfiredLeadRod || item.PartKind == RawPartKind.GraphiteRod;
            if (LeftArmPose != null)
            {
                LeftArmPose.gameObject.SetActive(ShowFpsArms && twoHandTray && !IsFocusMode);
                if (ShowFpsArms && twoHandTray) LeftArmPose.SetPose(HandPoseType.CarryTray, 0.12f);
            }

            TriggerHandAction(anim, GetHoldHandPose(item));
            SyncHeldItemToHandSocket(snapImmediate: true);
            PencilRoomAudio.Instance?.PlayWoodBump(0.25f);
        }

        public void ReleaseHeldReference()
        {
            if (HeldItem != null)
                SetLayerRecursive(HeldItem.gameObject, 0);
            HeldItem = null;
        }

        public void DropHeldItem()
        {
            if (HeldItem == null) return;
            var item = HeldItem;
            HeldItem = null;
            SetLayerRecursive(item.gameObject, 0);
            item.IsClamped = false;
            item.transform.SetParent(null, true);
            var col = item.GetComponent<Collider>();
            if (col != null) col.enabled = true;
            TriggerHandAction(HandActionAnimType.TossDrop, HandPoseType.OpenReach);

            bool isCeramicTray = item.PartKind == RawPartKind.UnfiredLeadRod || item.PartKind == RawPartKind.GraphiteRod;
            if (isCeramicTray && CameraTransform != null)
            {
                // Place the ceramic lead tray neatly flat & upright on ANY aimed surface (workbench, floor, shelf, etc.)!
                Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, 2.8f, ~0, QueryTriggerInteraction.Ignore))
                {
                    item.transform.position = hit.point + Vector3.up * 0.005f;
                    item.transform.rotation = Quaternion.Euler(0f, CameraTransform.eulerAngles.y, 0f);
                }
                else
                {
                    item.transform.position = CameraTransform.position + CameraTransform.forward * 0.75f - Vector3.up * 0.15f;
                    item.transform.rotation = Quaternion.Euler(0f, CameraTransform.eulerAngles.y, 0f);
                }
                item.Rb.isKinematic = false;
                item.Rb.useGravity = true;
                item.Rb.linearVelocity = Vector3.zero;
                item.Rb.angularVelocity = Vector3.zero;
                PencilRoomAudio.Instance?.PlayWoodBump(0.45f);
                return;
            }

            item.Rb.isKinematic = false;
            item.Rb.useGravity = true;
            item.Rb.AddForce(CameraTransform.forward * 1.4f, ForceMode.Impulse);
        }

        private static HandPoseType GetHoldHandPose(PencilItem item)
        {
            if (item == null) return HandPoseType.Relaxed;
            return item.PartKind switch
            {
                RawPartKind.UnfiredLeadRod or RawPartKind.GraphiteRod => HandPoseType.CarryTray,
                RawPartKind.PowderPouch => HandPoseType.GrabTool,
                RawPartKind.FerruleKit => HandPoseType.PinchPencil,
                RawPartKind.PencilWorkpiece when item.Stage >= PencilStage.Sanded => HandPoseType.PinchPencil,
                _ => HandPoseType.GrabBlock
            };
        }

        private static HandHoldPosture GetHoldPosture(PencilItem item)
        {
            if (item == null) return HandHoldPosture.Empty;
            return item.PartKind switch
            {
                RawPartKind.UnfiredLeadRod or RawPartKind.GraphiteRod => HandHoldPosture.CarryingTray,
                RawPartKind.FerruleKit => HandHoldPosture.HoldingSmall,
                RawPartKind.PencilWorkpiece when item.Stage >= PencilStage.Sanded => HandHoldPosture.HoldingSmall,
                _ => HandHoldPosture.HoldingBlock
            };
        }

        private bool IsButtonOrSwitchStation(WorkStation st)
        {
            if (st == null) return false;
            return st.Kind == StationKind.WallBreaker
                || st.Kind == StationKind.LeadKiln
                || st.Kind == StationKind.DeliveryHatch
                || st.Kind == StationKind.LockedCorridorDoor
                || st.Kind == StationKind.BasementHatch
                || st.Kind == StationKind.RedTapeDrawer
                || st.Kind == StationKind.GrooveMachine
                || st.Kind == StationKind.GraphiteMachine;
        }

        private bool IsSupplyOrPickupStation(WorkStation st)
        {
            if (st == null) return false;
            return st.Kind == StationKind.SupplyWood
                || st.Kind == StationKind.SupplyGraphite
                || st.Kind == StationKind.SupplyClay
                || st.Kind == StationKind.SupplyWater
                || st.Kind == StationKind.SupplyFerrule
                || st.SlottedItem != null;
        }

        private void UpdateHeldTransform()
        {
            bool twoHandTray = HeldItem != null && (HeldItem.PartKind == RawPartKind.UnfiredLeadRod || HeldItem.PartKind == RawPartKind.GraphiteRod);
            bool hasRiggedRightArm = RightArmPose != null;
            if (_releaseOpenHandTimer > 0f) _releaseOpenHandTimer -= Time.deltaTime;
            if (_pressPointTimer > 0f) _pressPointTimer -= Time.deltaTime;

            if (ArmsHolderTransform != null)
                ArmsHolderTransform.gameObject.SetActive(ShowFpsArms && !IsFocusMode);

            if (ArmsSway != null)
                ArmsSway.enabled = true;

            if (_wasViseCrankingHands)
            {
                _wasViseCrankingHands = false;
                if (LeftArmPose != null) LeftArmPose.ReleaseFromWorldAnchor(HandPoseType.Relaxed);
                if (RightArmPose != null) RightArmPose.ReleaseFromWorldAnchor(HandPoseType.Relaxed);
            }

            bool nearButton = HeldItem == null && !IsFocusMode && IsButtonOrSwitchStation(HoveredStation);
            bool nearGrabbable = HeldItem == null && !IsFocusMode && ((HoveredItem != null && !HoveredItem.IsClamped) || IsSupplyOrPickupStation(HoveredStation));

            if (ArmsSway != null)
            {
                ArmsSway.SetHoldPosture(GetHoldPosture(HeldItem));
                ArmsSway.SetInspecting(IsInspecting);
                ArmsSway.SetHoverAnticipation(nearGrabbable, nearButton);
            }

            if (hasRiggedRightArm)
            {
                HandPoseType desiredPose;
                if (_pressPointTimer > 0f)
                    desiredPose = HandPoseType.Point;
                else if (_releaseOpenHandTimer > 0f && HeldItem == null)
                    desiredPose = HandPoseType.OpenReach;
                else if (HeldItem != null)
                    desiredPose = GetHoldHandPose(HeldItem);
                else if (nearButton)
                    desiredPose = HandPoseType.Point;
                else if (nearGrabbable)
                    desiredPose = HandPoseType.OpenReach;
                else
                    desiredPose = HandPoseType.Relaxed;

                if (desiredPose != _lastAutoHandPose)
                {
                    _lastAutoHandPose = desiredPose;
                    RightArmPose.SetPose(desiredPose);
                }
            }

            if (LeftArmPose != null)
            {
                bool showLeftRigged = ShowFpsArms && !IsFocusMode && twoHandTray;
                if (LeftArmPose.gameObject.activeSelf != showLeftRigged)
                    LeftArmPose.gameObject.SetActive(showLeftRigged);
                if (showLeftRigged && LeftArmPose.CurrentPose != HandPoseType.CarryTray)
                    LeftArmPose.SetPose(HandPoseType.CarryTray);
            }

            if (GloveHandTransform != null)
            {
                GloveHandTransform.gameObject.SetActive(ShowFpsArms && !IsFocusMode && !hasRiggedRightArm);
                if (ShowFpsArms && !hasRiggedRightArm)
                {
                    Vector3 handTarget = twoHandTray
                        ? new Vector3(0.145f, -0.185f, 0.44f)
                        : (IsInspecting
                            ? new Vector3(0.05f, -0.18f, 0.36f)
                            : (HeldItem != null ? new Vector3(0.20f, -0.17f, 0.42f) : new Vector3(0.24f, -0.24f, 0.38f)));
                    GloveHandTransform.localPosition = Vector3.Lerp(GloveHandTransform.localPosition, handTarget, Time.deltaTime * 14f);
                }
            }
            if (LeftGloveHandTransform != null)
            {
                bool useLegacyLeftGlove = ShowFpsArms && !IsFocusMode && twoHandTray && LeftArmPose == null && !hasRiggedRightArm;
                LeftGloveHandTransform.gameObject.SetActive(useLegacyLeftGlove);
                if (useLegacyLeftGlove)
                {
                    Vector3 leftTarget = new Vector3(-0.145f, -0.185f, 0.44f);
                    LeftGloveHandTransform.localPosition = Vector3.Lerp(LeftGloveHandTransform.localPosition, leftTarget, Time.deltaTime * 14f);
                }
            }

            // Fallback positioning if FPS arms are hidden or no rigged arm is present
            if (!ShowFpsArms || ArmsSway == null)
                SyncHeldItemToHandSocket(false);
        }

        private void SyncHeldItemToHandSocket(bool snapImmediate = false)
        {
            if (HeldItem == null || CameraTransform == null) return;
            bool twoHandTray = HeldItem.PartKind == RawPartKind.UnfiredLeadRod || HeldItem.PartKind == RawPartKind.GraphiteRod;
            Transform rightSocket = ShowFpsArms && RightArmPose != null ? RightArmPose.RightHandSocket : null;
            Transform leftSocket = ShowFpsArms && LeftArmPose != null ? LeftArmPose.RightHandSocket : null;

            // 1. Two-handed Ceramic Lead Tray locked squarely between BOTH rigged Left & Right Hands!
            if (twoHandTray && !IsFocusMode && rightSocket != null && leftSocket != null)
            {
                Vector3 handsRight = (rightSocket.position - leftSocket.position).normalized;
                if (handsRight.sqrMagnitude < 0.01f) handsRight = CameraTransform.right;
                Vector3 trayUp = CameraTransform.up;
                Vector3 trayFwd = Vector3.Cross(handsRight, trayUp).normalized;
                if (trayFwd.sqrMagnitude < 0.01f) trayFwd = CameraTransform.forward;
                trayUp = Vector3.Cross(trayFwd, handsRight).normalized;

                Vector3 midpoint = (leftSocket.position + rightSocket.position) * 0.5f;
                Vector3 targetTrayPos = midpoint - trayUp * 0.018f + trayFwd * 0.018f;
                Quaternion targetTrayRot = IsInspecting
                    ? (CameraTransform.rotation * _inspectRotOffset)
                    : (Quaternion.LookRotation(trayFwd, trayUp) * Quaternion.Euler(14f, 0f, 0f));

                if (snapImmediate)
                {
                    HeldItem.transform.position = targetTrayPos;
                    HeldItem.transform.rotation = targetTrayRot;
                }
                else
                {
                    float follow = IsInspecting ? 18f : 32f;
                    HeldItem.transform.position = Vector3.Lerp(HeldItem.transform.position, targetTrayPos, Time.deltaTime * follow);
                    HeldItem.transform.rotation = Quaternion.Slerp(HeldItem.transform.rotation, targetTrayRot, Time.deltaTime * follow);
                }
                return;
            }

            // 2. All 1-handed items locked directly to RightHandSocket!
            if (rightSocket != null && !IsFocusMode && !twoHandTray)
            {
                // Canonical RightHandSocket basis:
                // +Z = along fingers, +Y = toward thumb (up-left), +X = out back of hand, -X = into palm pocket.
                Vector3 localPosOffset;
                Quaternion localRotOffset;
                switch (HeldItem.PartKind)
                {
                    case RawPartKind.FerruleKit:
                        localPosOffset = new Vector3(-0.022f, 0.022f, 0.010f);
                        localRotOffset = Quaternion.Euler(32f, 0f, 84f);
                        break;
                    case RawPartKind.PowderPouch:
                        // Scoop & copper water ladle: wooden handle held inside the fist, scoop/copper pot upright & facing forward!
                        localPosOffset = new Vector3(-0.026f, -0.006f, 0.066f);
                        localRotOffset = Quaternion.Euler(-8f, 180f, 0f);
                        break;
                    case RawPartKind.PencilWorkpiece when HeldItem.Stage >= PencilStage.Sanded:
                        // Sleek forward-angled pencil grip: cradled snugly inside curled fingers & thumb with zero clipping!
                        localPosOffset = new Vector3(-0.025f, 0.022f, 0.004f);
                        localRotOffset = Quaternion.Euler(42f, -8f, 84f);
                        break;
                    default:
                        // Cedar wood block / top wood half gripped firmly in handshake fist: flush against palm & fingers!
                        localPosOffset = new Vector3(-0.032f, 0.024f, -0.004f);
                        localRotOffset = Quaternion.Euler(26f, 0f, 86f);
                        break;
                }

                Vector3 targetWorldPos = rightSocket.TransformPoint(localPosOffset);
                Quaternion targetWorldRot = IsInspecting
                    ? (CameraTransform.rotation * _inspectRotOffset)
                    : (rightSocket.rotation * localRotOffset);

                if (snapImmediate)
                {
                    HeldItem.transform.position = targetWorldPos;
                    HeldItem.transform.rotation = targetWorldRot;
                }
                else
                {
                    float follow = IsInspecting ? 18f : 32f;
                    HeldItem.transform.position = Vector3.Lerp(HeldItem.transform.position, targetWorldPos, Time.deltaTime * follow);
                    HeldItem.transform.rotation = Quaternion.Slerp(HeldItem.transform.rotation, targetWorldRot, Time.deltaTime * follow);
                }
                return;
            }

            // Fallback without rigged sockets
            float targetDist = twoHandTray ? 0.44f : (IsInspecting ? 0.36f : _holdDistance);
            Vector3 targetPos = twoHandTray
                ? (CameraTransform.position + CameraTransform.forward * targetDist - CameraTransform.up * 0.165f)
                : (CameraTransform.position + CameraTransform.forward * targetDist + CameraTransform.right * (IsInspecting ? 0f : 0.16f) - CameraTransform.up * (IsInspecting ? 0.03f : 0.12f));
            HeldItem.transform.position = Vector3.Lerp(HeldItem.transform.position, targetPos, Time.deltaTime * 18f);
            Quaternion baseRot = twoHandTray
                ? (CameraTransform.rotation * Quaternion.Euler(14f, 0f, 0f))
                : (CameraTransform.rotation * Quaternion.Euler(0f, 90f, 0f));
            HeldItem.transform.rotation = Quaternion.Slerp(HeldItem.transform.rotation, IsInspecting ? (CameraTransform.rotation * _inspectRotOffset) : baseRot, Time.deltaTime * 16f);
        }

        public string GetInteractionPrompt()
        {
            if (HeldItem != null && HoveredItem != null)
            {
                if (HeldItem.PartKind == RawPartKind.GraphiteRod && HoveredItem.Stage == PencilStage.Grooved)
                    return "[E] Nhét lõi Graphite vào rãnh gỗ";
                if (HeldItem.IsTopWoodHalf && HoveredItem.Stage == PencilStage.Glued)
                    return "[E] Úp khối gỗ có rãnh lên thân đã bôi keo";
                if (HeldItem.PartKind == RawPartKind.PencilWorkpiece && HeldItem.Stage == PencilStage.RawBlock && HoveredItem.Stage == PencilStage.Glued)
                    return "Gỗ thô chưa tạo rãnh — mang qua Trạm 1 cắt rãnh trước khi úp!";
                if (HeldItem.PartKind == RawPartKind.FerruleKit && HoveredItem.Stage == PencilStage.Painted)
                    return "[E] Gắn vòng kim loại & tẩy hoàn thiện bút";
            }

            if (HoveredGloves != null)
                return HoveredGloves.GetPromptText(this);

            if (HoveredTongs != null && HoveredTongs.IsWorldStandTongs)
                return HoveredTongs.GetPromptText(this);

            if (IsHoldingWaterCan)
            {
                if (!IsHeldWaterCanCapOpen)
                    return "[F / Chuột phải] Vặn mở nắp Can nước (Mở nắp mới đổ được)  |  [Q] Đặt lại can";
                if (HoveredStation != null && HoveredStation.Kind == StationKind.GraphiteCutter)
                    return HoveredStation.GetWaterPourPrompt();
                return "Can nước đã mở nắp — Nhìn Bát trộn giữ [Chuột trái] để đổ  |  [Q] Đặt lại can";
            }

            bool carryingLeadForKiln = HeldItem != null && HeldItem.PartKind == RawPartKind.UnfiredLeadRod;
            bool takingBakedTrayFromKiln = HoveredStation != null && HoveredStation.Kind == StationKind.LeadKiln
                && HoveredStation.SlottedItem != null && HoveredStation.SlottedItem.PartKind == RawPartKind.GraphiteRod
                && !IsHoldingFirewood && HeldItem == null;
            if (HoveredFurnacePart != null && !carryingLeadForKiln && !takingBakedTrayFromKiln)
            {
                string fPrompt = HoveredFurnacePart.GetPromptText(this);
                if (!string.IsNullOrEmpty(fPrompt))
                    return fPrompt;
            }

            if (HeldItem == null && HoveredTongs != null && !HoveredTongs.IsWorldStandTongs && HoveredItem == null)
                return HoveredTongs.GetPromptText(this);

            if (HeldItem == null && HoveredDrawer != null && HoveredItem == null)
                return HoveredDrawer.GetPromptText();

            if (HoveredStation != null)
                return HoveredStation.GetPromptText(this, PencilRoomGameManager.Instance);

            if (IsHoldingTongs)
                return IsHoldingFirewood ? "[E] Nhả củi | [Q] Cất Kẹp sắt" : "[Q] Cất Kẹp gắp củi";

            if (HeldItem == null && HoveredItem != null)
                return $"[E] Cầm: {HoveredItem.GetDisplayLabel()}";

            return string.Empty;
        }
    }
}
