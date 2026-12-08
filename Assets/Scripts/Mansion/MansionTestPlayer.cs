using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Standalone first-person walk/interact tester strictly for MansionMap.unity.
    /// Does not touch SampleScene.unity, PencilRoomGameManager, or PlayerController.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class MansionTestPlayer : MonoBehaviour
    {
        public Transform CameraTransform;
        public float WalkSpeed = 4.6f;
        public float SprintSpeed = 7.2f;
        public float MouseSensitivity = 0.14f;
        public float InteractRange = 2.8f;

        private CharacterController _cc;
        private float _yaw;
        private float _pitch;
        private float _verticalVel;
        private bool _cursorLocked = true;
        private MansionZoneTrigger _currentZone;
        private MansionDoor _hoveredDoor;
        private string _toastText = "";
        private float _toastTimer;
        private readonly HashSet<string> _keys = new HashSet<string>();

        private void Awake()
        {
            _cc = GetComponent<CharacterController>();
            if (CameraTransform == null && Camera.main != null)
                CameraTransform = Camera.main.transform;
            _yaw = transform.eulerAngles.y;
            if (CameraTransform != null)
                _pitch = CameraTransform.localEulerAngles.x;
        }

        private void Start()
        {
            SetCursorLocked(true);
            ShowToast("Test Map Tầng 1 & 2: [WASD] Đi | [Shift] Chạy | [E/F] Mở cửa | [K] Lấy đủ chìa test | [Esc] Con trỏ", 7f);
        }

        public bool HasKey(string keyId) => _keys.Contains(keyId);

        public void SetCurrentZone(MansionZoneTrigger z) => _currentZone = z;

        public void ClearCurrentZone(MansionZoneTrigger z)
        {
            if (_currentZone == z) _currentZone = null;
        }

        public void ShowToast(string msg, float sec = 2.5f)
        {
            _toastText = msg;
            _toastTimer = sec;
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

            if (kb != null && kb.escapeKey.wasPressedThisFrame)
                SetCursorLocked(!_cursorLocked);
            if (!_cursorLocked && mouse != null && mouse.leftButton.wasPressedThisFrame)
                SetCursorLocked(true);

            // Press [K] in test mode to grant all mansion test keys so you can test locked red doors immediately
            if (kb != null && kb.kKey.wasPressedThisFrame)
            {
                _keys.Add("LibraryKey");
                _keys.Add("MotherKey");
                _keys.Add("DoctorKey");
                _keys.Add("LabKey");
                _keys.Add("SonRoomKey");
                _keys.Add("MainGateKey");
                ShowToast("Đã cấp toàn bộ 6 Chìa Khóa Test (có thể mở mọi Cửa Khóa Đỏ)!", 3f);
            }

            if (_toastTimer > 0f) _toastTimer -= Time.deltaTime;

            if (_cursorLocked && mouse != null)
            {
                Vector2 md = mouse.delta.ReadValue();
                _yaw += md.x * MouseSensitivity;
                _pitch = Mathf.Clamp(_pitch - md.y * MouseSensitivity, -82f, 82f);
                transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
                if (CameraTransform != null)
                    CameraTransform.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            Vector2 move = Vector2.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed) move.y += 1f;
                if (kb.sKey.isPressed) move.y -= 1f;
                if (kb.dKey.isPressed) move.x += 1f;
                if (kb.aKey.isPressed) move.x -= 1f;
            }
            bool sprint = kb != null && kb.leftShiftKey.isPressed;
            Vector3 moveDir = (transform.forward * move.y + transform.right * move.x);
            if (moveDir.sqrMagnitude > 1f) moveDir.Normalize();
            float spd = sprint ? SprintSpeed : WalkSpeed;

            if (_cc.isGrounded && _verticalVel < 0f) _verticalVel = -2f;
            _verticalVel -= 18f * Time.deltaTime;
            Vector3 vel = moveDir * spd + Vector3.up * _verticalVel;
            _cc.Move(vel * Time.deltaTime);

            // Raycast hovered door
            _hoveredDoor = null;
            if (CameraTransform != null)
            {
                Ray ray = new Ray(CameraTransform.position, CameraTransform.forward);
                if (Physics.Raycast(ray, out RaycastHit hit, InteractRange, ~0, QueryTriggerInteraction.Collide))
                    _hoveredDoor = hit.collider.GetComponentInParent<MansionDoor>();
            }

            if (_hoveredDoor != null && kb != null && (kb.eKey.wasPressedThisFrame || kb.fKey.wasPressedThisFrame))
            {
                string res = _hoveredDoor.TryInteract(this);
                ShowToast(res, 2.2f);
            }
        }

        private void OnGUI()
        {
            int floorGuess = transform.position.y >= 2.6f ? 2 : 1;
            string roomName = _currentZone != null ? _currentZone.RoomTitle : (floorGuess == 2 ? "Floor 2" : "Floor 1");
            string zoneTag = "";
            Color badgeCol = new Color(0.15f, 0.17f, 0.22f, 0.85f);
            if (_currentZone != null)
            {
                if (_currentZone.ZoneKind == MansionZoneKind.SafeRoom)
                {
                    zoneTag = " [SAFE ROOM - AN TOÀN]";
                    badgeCol = new Color(0.12f, 0.42f, 0.22f, 0.88f);
                }
                else if (_currentZone.ZoneKind == MansionZoneKind.DangerZone)
                {
                    zoneTag = " [DANGER ZONE - NGUY HIỂM]";
                    badgeCol = new Color(0.48f, 0.10f, 0.12f, 0.88f);
                }
            }

            GUI.color = badgeCol;
            GUI.Box(new Rect(18f, 16f, 430f, 52f), "");
            GUI.color = Color.white;
            GUI.Label(new Rect(28f, 22f, 410f, 22f), $"TẦNG {floorGuess}  —  {roomName}{zoneTag}");
            GUI.Label(new Rect(28f, 42f, 410f, 20f), "[WASD] Đi | [Shift] Chạy | [E/F] Cửa | [K] Cấp đủ chìa test | [Esc] Chuột");

            if (_hoveredDoor != null)
            {
                string prompt = _hoveredDoor.GetPrompt(this);
                float w = 440f;
                GUI.color = new Color(0.08f, 0.09f, 0.11f, 0.88f);
                GUI.Box(new Rect((Screen.width - w) * 0.5f, Screen.height - 74f, w, 34f), "");
                GUI.color = Color.white;
                var style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect((Screen.width - w) * 0.5f, Screen.height - 74f, w, 34f), prompt, style);
            }

            if (_toastTimer > 0f && !string.IsNullOrEmpty(_toastText))
            {
                float w = 640f;
                GUI.color = new Color(0.10f, 0.12f, 0.15f, 0.88f);
                GUI.Box(new Rect((Screen.width - w) * 0.5f, 78f, w, 30f), "");
                GUI.color = new Color(0.98f, 0.88f, 0.46f);
                var st = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                GUI.Label(new Rect((Screen.width - w) * 0.5f, 78f, w, 30f), _toastText, st);
                GUI.color = Color.white;
            }

            // Center crosshair dot
            GUI.Box(new Rect(Screen.width * 0.5f - 2f, Screen.height * 0.5f - 2f, 4f, 4f), "");
        }
    }
}
