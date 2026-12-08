using UnityEngine;
using UnityEngine.AI;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Standalone door controller for MansionMap.unity (Yellow = Unlocked, Red = Locked).
    /// Combines Chapter 7 key locks, power-gated Emergency Exit, double-door HingePivotRight,
    /// MansionNoiseBus (DoorOpen / DoorSlam), AI auto-open (OpenByAI), and NavMeshObstacle carving when locked.
    /// Completely isolated from SampleScene.unity and PencilRoomGameManager.
    /// </summary>
    public class MansionDoor : MonoBehaviour, IMansionInteractable
    {
        [Header("Door Config")]
        public string DoorLabel = "Cửa Phòng";
        public bool IsLocked;
        public string RequiredKeyId = "";
        public string RequiredKeyDisplayName = "";
        public bool RequiresPower;
        public bool IsEmergencyExit;
        public float SwingAngleDeg = 92f;
        public float OpenSpeed = 7f;
        public Transform HingePivot;
        public Transform HingePivotRight;
        [Tooltip("Optional NavMeshObstacle(s) enabled only while this door is locked or unpowered so AI cannot path through it.")]
        public NavMeshObstacle LockedNavObstacle;

        public bool IsOpen { get; private set; }
        private Quaternion _closedRot;
        private Quaternion _openRot;
        private Quaternion _closedRotRight;
        private Quaternion _openRotRight;
        private float _activeSpeed;
        private NavMeshObstacle[] _allNavObstacles;

        private void Awake()
        {
            if (HingePivot == null) HingePivot = transform;
            _closedRot = HingePivot.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, SwingAngleDeg, 0f);
            if (HingePivotRight != null)
            {
                _closedRotRight = HingePivotRight.localRotation;
                _openRotRight = _closedRotRight * Quaternion.Euler(0f, -SwingAngleDeg, 0f);
            }
            _activeSpeed = OpenSpeed;

            _allNavObstacles = GetComponentsInChildren<NavMeshObstacle>(true);
            if (LockedNavObstacle == null && _allNavObstacles.Length > 0)
                LockedNavObstacle = _allNavObstacles[0];
            SyncNavObstacles();
        }

        private void Update()
        {
            if (HingePivot != null)
            {
                Quaternion target = IsOpen ? _openRot : _closedRot;
                HingePivot.localRotation = Quaternion.Slerp(HingePivot.localRotation, target, Time.deltaTime * _activeSpeed);
            }
            if (HingePivotRight != null)
            {
                Quaternion targetR = IsOpen ? _openRotRight : _closedRotRight;
                HingePivotRight.localRotation = Quaternion.Slerp(HingePivotRight.localRotation, targetR, Time.deltaTime * _activeSpeed);
            }
        }

        private string GetKeyLabel()
        {
            if (!string.IsNullOrEmpty(RequiredKeyDisplayName)) return RequiredKeyDisplayName;
            return string.IsNullOrEmpty(RequiredKeyId) ? "Chìa khóa" : RequiredKeyId;
        }

        private bool IsPowerSatisfied()
        {
            if (!RequiresPower) return true;
            return MansionGameState.Instance != null && MansionGameState.Instance.PowerRestored;
        }

        public string GetInteractPrompt(MansionTestPlayer player) => GetPrompt(player);

        public void Interact(MansionTestPlayer player)
        {
            bool slam = player != null && player.IsSlamModifierHeld;
            string res = TryInteract(player, slam);
            if (player != null && !string.IsNullOrEmpty(res))
                player.ShowToast(res, 2.6f);
        }

        public string GetPrompt(MansionTestPlayer player)
        {
            bool powerOk = IsPowerSatisfied();
            if (!IsLocked && powerOk)
                return IsOpen
                    ? $"[E] Đóng: {DoorLabel}  |  [Shift+E] Đóng mạnh"
                    : $"[E] Mở: {DoorLabel}";

            if (RequiresPower && !powerOk)
            {
                if (IsLocked && (player == null || !player.HasKey(RequiredKeyId)))
                    return $"[KHÓA ĐIỆN] {DoorLabel} (Cần: Khôi phục nguồn điện & {GetKeyLabel()})";
                return $"[MẤT ĐIỆN] {DoorLabel} (Cần gạt cầu dao điện ở Phòng Thí Nghiệm Tầng 2)";
            }

            if (player != null && !string.IsNullOrEmpty(RequiredKeyId) && player.HasKey(RequiredKeyId))
                return $"[E] Dùng [{GetKeyLabel()}] mở khóa: {DoorLabel}";

            return $"[KHÓA ĐỎ] {DoorLabel} (Cần: {GetKeyLabel()})";
        }

        public string TryInteract(MansionTestPlayer player, bool slam = false)
        {
            GameObject src = player != null ? player.gameObject : gameObject;

            if (RequiresPower && !IsPowerSatisfied())
            {
                return $"{DoorLabel} đang MẤT ĐIỆN! Hãy lên Phòng Thí Nghiệm (Tầng 2) khôi phục nguồn điện trước.";
            }

            if (IsLocked)
            {
                if (player != null && !string.IsNullOrEmpty(RequiredKeyId) && player.HasKey(RequiredKeyId))
                {
                    IsLocked = false;
                    IsOpen = true;
                    _activeSpeed = OpenSpeed;
                    SyncNavObstacles();
                    EmitDoorNoise(src, isSlam: false, legacyRadius: 6f);
                    if (IsEmergencyExit && MansionGameState.Instance != null)
                    {
                        MansionGameState.Instance.TriggerEscape();
                        return "CỬA THOÁT HIỂM ĐÃ MỞ! Bạn đã thoát khỏi khu nhà Giáo sư!";
                    }
                    return $"Đã mở khóa {DoorLabel} bằng [{GetKeyLabel()}]!";
                }
                return $"{DoorLabel} đang KHÓA! Cần tìm [{GetKeyLabel()}].";
            }

            bool wasOpen = IsOpen;
            IsOpen = !IsOpen;
            bool isSlam = (slam || (player != null && player.IsSprinting)) && wasOpen && !IsOpen;
            _activeSpeed = isSlam ? OpenSpeed * 2.4f : OpenSpeed;
            EmitDoorNoise(src, isSlam, isSlam ? 14f : 5f);

            if (IsEmergencyExit && IsOpen && MansionGameState.Instance != null)
            {
                MansionGameState.Instance.TriggerEscape();
                return "CỬA THOÁT HIỂM ĐÃ MỞ! Bạn đã thoát khỏi khu nhà Giáo sư!";
            }

            if (isSlam) return $"Đóng sầm {DoorLabel}! (Gây tiếng động lớn)";
            return IsOpen ? $"Đã mở {DoorLabel}." : $"Đã đóng {DoorLabel}.";
        }

        /// <summary>
        /// Called by DoctorAIController when navigating through an unlocked closed door.
        /// Passes aiActor as source so the Doctor does not alert its own hearing sensor.
        /// </summary>
        public void OpenByAI(GameObject aiActor)
        {
            if (IsLocked || RequiresPower || IsOpen) return;
            IsOpen = true;
            _activeSpeed = OpenSpeed * 1.15f;
            MansionNoiseBus.DoorSound(transform.position, isSlam: false, source: aiActor);
        }

        private void EmitDoorNoise(GameObject source, bool isSlam, float legacyRadius)
        {
            MansionNoiseBus.DoorSound(transform.position, isSlam, source);
            if (MansionGameState.Instance != null)
                MansionGameState.Instance.EmitNoise(transform.position, legacyRadius);
        }

        private void SyncNavObstacles()
        {
            bool shouldBlock = IsLocked || (RequiresPower && !IsPowerSatisfied());
            if (_allNavObstacles != null && _allNavObstacles.Length > 0)
            {
                for (int i = 0; i < _allNavObstacles.Length; i++)
                {
                    if (_allNavObstacles[i] != null)
                        _allNavObstacles[i].enabled = shouldBlock;
                }
            }
            else if (LockedNavObstacle != null)
            {
                LockedNavObstacle.enabled = shouldBlock;
            }
        }
    }
}
