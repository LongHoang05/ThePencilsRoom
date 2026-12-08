using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Chapter 7 First-Person Stealth & Exploration controller strictly for MansionMap.unity.
    /// Supports Walk, Sprint (with noise), Crouch (stealth), Flashlight [F], Interact [E],
    /// Key Inventory, Lore Document Reader, and Hiding Spots.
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

        public bool IsCrouching { get; private set; }
        public bool IsSprinting { get; private set; }
        public bool IsHidden => CurrentHidingSpot != null;
        public bool IsReadingDocument { get; private set; }
        public bool IsFlashlightOn { get; private set; }
        public MansionHidingSpot CurrentHidingSpot { get; private set; }

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _hideBaseYaw;
        private float _verticalVel;
        private float _noiseTimer;
        private bool _cursorLocked = true;

        private MansionZoneTrigger _currentZone;
        private IMansionInteractable _hoveredInteractable;
        private string _toastText = "";
        private float _toastTimer;

        private string _docTitle = "";
        private string _docBody = "";

        private readonly Dictionary<string, string> _keys = new Dictionary<string, string>();
        private readonly List<string> _keyOrder = new List<string>();

        private GUIStyle _centeredBold;
        private GUIStyle _docTitleStyle;
        private GUIStyle _docBodyStyle;
        private GUIStyle _smallLabel;

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (CameraTransform == null && Camera.main != null)
                CameraTransform = Camera.main.transform;
            if (Flashlight == null && CameraTransform != null)
                Flashlight = CameraTransform.GetComponentInChildren<Light>(true);

            _yaw = transform.eulerAngles.y;
            if (CameraTransform != null)
                _pitch = CameraTransform.localEulerAngles.x;

            if (Flashlight != null)
            {
                IsFlashlightOn = false;
                Flashlight.enabled = false;
            }
        }

        private void Start()
        {
            SetCursorLocked(true);
            if (MansionGameState.Instance != null)
                MansionGameState.Instance.RefreshObjective(this);

            ShowToast("Chapter 7: [WASD] Đi | [Shift] Chạy | [C/Ctrl] Cúi | [F] Đèn pin | [E] Tương tác / Ẩn nấp", 6.5f);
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
            CurrentHidingSpot = spot;
            IsCrouching = false;
            IsSprinting = false;

            // Turn off flashlight automatically while hiding for stealth immersion
            if (Flashlight != null && IsFlashlightOn)
            {
                IsFlashlightOn = false;
                Flashlight.enabled = false;
            }

            _cc.enabled = false;
            transform.position = spot.GetHidePosition();
            _hideBaseYaw = spot.GetHideRotation().eulerAngles.y;
            _yaw = _hideBaseYaw;
            _pitch = 0f;
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (CameraTransform != null)
                CameraTransform.localPosition = new Vector3(0f, StandCamY - 0.12f, 0f);

            ShowToast($"Đang ẩn nấp trong {spot.SpotLabel}. Bấm [E] để bước ra.", 2.6f);
        }

        public void ExitHiding()
        {
            if (CurrentHidingSpot == null) return;
            Vector3 exitPos = CurrentHidingSpot.GetExitPosition();
            string label = CurrentHidingSpot.SpotLabel;
            CurrentHidingSpot = null;

            transform.position = exitPos;
            _cc.enabled = true;
            ShowToast($"Đã bước ra khỏi {label}.", 2.0f);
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

            if (_toastTimer > 0f) _toastTimer -= Time.deltaTime;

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

            // Crouch toggle [C] or hold/toggle [Left Ctrl]
            if (kb != null && (kb.cKey.wasPressedThisFrame || kb.leftCtrlKey.wasPressedThisFrame))
            {
                IsCrouching = !IsCrouching;
            }

            float targetHeight = IsCrouching ? CrouchHeight : StandHeight;
            _cc.height = Mathf.Lerp(_cc.height, targetHeight, Time.deltaTime * 10f);
            if (CameraTransform != null)
            {
                float targetCamY = IsCrouching ? CrouchCamY : StandCamY;
                Vector3 lp = CameraTransform.localPosition;
                lp.y = Mathf.Lerp(lp.y, targetCamY, Time.deltaTime * 10f);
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
            IsSprinting = !IsCrouching && isMoving && kb != null && kb.leftShiftKey.isPressed;

            Vector3 moveDir = transform.forward * move.y + transform.right * move.x;
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
            float spd = IsCrouching ? CrouchSpeed : (IsSprinting ? SprintSpeed : WalkSpeed);

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel -= 18f * Time.deltaTime;
            _cc.Move((moveDir * spd + Vector3.up * _verticalVel) * Time.deltaTime);

            // Emit footstep noise when sprinting (ready for Professor AI Step 2)
            if (IsSprinting)
            {
                _noiseTimer -= Time.deltaTime;
                if (_noiseTimer <= 0f)
                {
                    _noiseTimer = 0.45f;
                    if (MansionGameState.Instance != null)
                        MansionGameState.Instance.EmitNoise(transform.position, 10.5f);
                }
            }
            else
            {
                _noiseTimer = 0f;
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
            {
                _hoveredInteractable.Interact(this);
            }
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

            int floorGuess = transform.position.y >= 2.6f ? 2 : 1;
            string roomName = _currentZone != null ? _currentZone.RoomTitle : (floorGuess == 2 ? "Tầng 2" : "Tầng 1");
            string zoneTag = "";
            Color badgeCol = new Color(0.10f, 0.12f, 0.16f, 0.86f);
            if (_currentZone != null)
            {
                if (_currentZone.ZoneKind == MansionZoneKind.SafeRoom)
                {
                    zoneTag = " [AN TOÀN]";
                    badgeCol = new Color(0.10f, 0.36f, 0.18f, 0.88f);
                }
                else if (_currentZone.ZoneKind == MansionZoneKind.DangerZone)
                {
                    zoneTag = " [NGUY HIỂM]";
                    badgeCol = new Color(0.45f, 0.10f, 0.12f, 0.88f);
                }
            }

            // 1. Minimalist Top-Left Location & Objective Panel (Bible 8.5)
            string stance = IsHidden ? "ĐANG ẨN NẤP" : (IsCrouching ? "CÚI (Lén lút)" : (IsSprinting ? "CHẠY (Gây tiếng động)" : "Đi bộ"));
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

            // 2. Bottom-Left Compact Key Inventory (only shows collected keys)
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

            // 4. Escape Banner (when Main Exit Gate unlocked & opened)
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
