using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ThePencilRoom.UI
{
    /// <summary>
    /// Ví dụ minh họa cách chiếu Raycast từ Camera chính vào trạm làm việc
    /// và điều khiển WorkshopHUDManager (Prompt, Progress Bar khi giữ [E], và Skill Check với [Space]).
    /// Gắn script này lên Player hoặc Main Camera để thử nghiệm nhanh.
    /// </summary>
    public class WorkstationInteractExample : MonoBehaviour
    {
        [Header("Cấu hình Raycast")]
        [SerializeField] private Camera playerCamera;
        [SerializeField] private float interactDistance = 3.0f;
        [SerializeField] private LayerMask workstationLayer = ~0;

        [Header("Thông số chế tác mẫu")]
        [SerializeField] private string promptKey = "E";
        [SerializeField] private string promptAction = "Giữ để đục rãnh gỗ";
        [SerializeField] private string progressLabel = "Đang đục gỗ...";
        [SerializeField] private float craftDuration = 3.0f;
        [Tooltip("Hiển thị thời gian đếm ngược (VD: 2.4s) thay vì phần trăm (%).")]
        [SerializeField] private bool showCountdownSeconds = false;

        [Header("Thông số Skill Check mẫu")]
        [Tooltip("Bật Skill Check căn lực ở giữa quá trình (50%).")]
        [SerializeField] private bool enableMidCraftSkillCheck = true;
        [SerializeField] private float skillZoneCenter = 0.5f;
        [SerializeField] private float skillZoneWidth = 0.22f;
        [SerializeField] private float skillNeedleSpeed = 1.35f;

        private Transform _currentTarget;
        private float _craftProgress;
        private bool _triggeredSkillCheck;

        private void Start()
        {
            if (playerCamera == null)
                playerCamera = Camera.main;
        }

        private void Update()
        {
            var hud = WorkshopHUDManager.Instance;
            if (hud == null || playerCamera == null)
                return;

            // 1. Chiếu Raycast từ chính giữa màn hình (Crosshair)
            Ray ray = playerCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            bool hitStation = Physics.Raycast(ray, out RaycastHit hit, interactDistance, workstationLayer);

            if (!hitStation)
            {
                ResetInteraction(hud);
                return;
            }

            // Nếu đổi sang nhìn trạm khác thì reset tiến độ cũ
            if (_currentTarget != hit.transform)
            {
                ResetInteraction(hud);
                _currentTarget = hit.transform;
            }

            // 2. Nếu đang mở Skill Check: chờ người chơi bấm [Space] để chốt lực
            if (hud.IsSkillCheckActive)
            {
                hud.ShowPrompt("SPACE", "Bấm đúng vùng xanh để chốt lực", showCallout: false);

                if (IsSkillConfirmPressedDown())
                {
                    bool success = hud.EvaluateSkillCheck();
                    if (success)
                    {
                        Debug.Log("[WorkstationInteractExample] Căn lực CHUẨN! Cộng thêm +20% tiến độ.");
                        _craftProgress = Mathf.Min(1f, _craftProgress + 0.20f);
                    }
                    else
                    {
                        Debug.Log("[WorkstationInteractExample] Trượt nhịp! Lùi nhẹ -15% tiến độ.");
                        _craftProgress = Mathf.Max(0f, _craftProgress - 0.15f);
                    }
                }
                return;
            }

            // 3. Hiện Interaction Prompt khi đang nhìn vào trạm
            hud.ShowPrompt(promptKey, promptAction, showCallout: true);

            // 4. Khi người chơi GIỮ phím [E]: chạy Progress Bar
            if (IsInteractHeld())
            {
                _craftProgress = Mathf.Clamp01(_craftProgress + Time.deltaTime / Mathf.Max(0.1f, craftDuration));

                string rightText = showCountdownSeconds
                    ? $"{Mathf.Max(0f, (1f - _craftProgress) * craftDuration):0.0}s"
                    : string.Empty; // Để trống -> HUD tự hiển thị "75%"

                hud.UpdateProgress(progressLabel, _craftProgress, rightText);

                // Kích hoạt Skill Check 1 lần khi chạm mốc 50%
                if (enableMidCraftSkillCheck && !_triggeredSkillCheck && _craftProgress >= 0.50f)
                {
                    _triggeredSkillCheck = true;
                    hud.StartSkillCheck(skillZoneCenter, skillZoneWidth, skillNeedleSpeed);
                    return;
                }

                // Hoàn tất công đoạn
                if (_craftProgress >= 1f)
                {
                    Debug.Log($"[WorkstationInteractExample] Hoàn tất chế tác tại {_currentTarget.name}!");
                    _craftProgress = 0f;
                    _triggeredSkillCheck = false;
                    hud.HideProgress();
                }
            }
            else if (_craftProgress > 0f)
            {
                // Thả phím [E] giữa chừng -> ẩn thanh tiến trình
                _craftProgress = 0f;
                _triggeredSkillCheck = false;
                hud.HideProgress();
            }
        }

        private void ResetInteraction(WorkshopHUDManager hud)
        {
            if (_currentTarget == null && _craftProgress <= 0f && !hud.IsSkillCheckActive)
                return;

            _currentTarget = null;
            _craftProgress = 0f;
            _triggeredSkillCheck = false;

            hud.HidePrompt();
            hud.HideProgress();
            hud.CancelSkillCheck();
        }

        private static bool IsInteractHeld()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.eKey.isPressed;
#else
            return Input.GetKey(KeyCode.E);
#endif
        }

        private static bool IsSkillConfirmPressedDown()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }
    }
}
