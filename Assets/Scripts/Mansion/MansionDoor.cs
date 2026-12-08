using UnityEngine;
using UnityEngine.AI;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Standalone door controller for MansionMap.unity (Yellow = Unlocked, Red = Locked).
    /// Integrated with MansionNoiseBus (DoorOpen / DoorSlam) and NavMeshObstacle carving for locked doors.
    /// Completely isolated from SampleScene.unity and PencilRoomGameManager.
    /// </summary>
    public class MansionDoor : MonoBehaviour
    {
        [Header("Door Config")]
        public string DoorLabel = "Cửa Phòng";
        public bool IsLocked;
        public string RequiredKeyId = "";
        public float SwingAngleDeg = 92f;
        public float OpenSpeed = 7f;
        public Transform HingePivot;
        [Tooltip("Optional NavMeshObstacle enabled only while this door is locked so AI cannot path through locked doors.")]
        public NavMeshObstacle LockedNavObstacle;

        public bool IsOpen { get; private set; }
        private Quaternion _closedRot;
        private Quaternion _openRot;
        private float _activeSpeed;

        private void Awake()
        {
            if (HingePivot == null) HingePivot = transform;
            _closedRot = HingePivot.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, SwingAngleDeg, 0f);
            _activeSpeed = OpenSpeed;

            if (LockedNavObstacle == null)
                LockedNavObstacle = GetComponentInChildren<NavMeshObstacle>();
            SyncNavObstacle();
        }

        private void Update()
        {
            if (HingePivot == null) return;
            Quaternion target = IsOpen ? _openRot : _closedRot;
            HingePivot.localRotation = Quaternion.Slerp(HingePivot.localRotation, target, Time.deltaTime * _activeSpeed);
        }

        public string GetPrompt(MansionTestPlayer player)
        {
            if (!IsLocked)
                return IsOpen
                    ? $"[E] Đóng: {DoorLabel}  |  [Shift+E] Đóng mạnh"
                    : $"[E] Mở: {DoorLabel}";
            if (player != null && !string.IsNullOrEmpty(RequiredKeyId) && player.HasKey(RequiredKeyId))
                return $"[E] Dùng chìa [{RequiredKeyId}] mở khóa: {DoorLabel}";
            string keyTxt = string.IsNullOrEmpty(RequiredKeyId) ? "Chìa khóa" : RequiredKeyId;
            return $"[KHÓA ĐỎ] {DoorLabel} (Cần: {keyTxt})";
        }

        public string TryInteract(MansionTestPlayer player, bool slam = false)
        {
            GameObject src = player != null ? player.gameObject : gameObject;
            if (IsLocked)
            {
                if (player != null && !string.IsNullOrEmpty(RequiredKeyId) && player.HasKey(RequiredKeyId))
                {
                    IsLocked = false;
                    IsOpen = true;
                    _activeSpeed = OpenSpeed;
                    SyncNavObstacle();
                    MansionNoiseBus.DoorSound(transform.position, isSlam: false, source: src);
                    return $"Đã mở khóa {DoorLabel} bằng [{RequiredKeyId}]!";
                }
                string keyTxt = string.IsNullOrEmpty(RequiredKeyId) ? "Chìa khóa" : RequiredKeyId;
                return $"{DoorLabel} đang KHÓA! Cần tìm [{keyTxt}].";
            }

            bool wasOpen = IsOpen;
            IsOpen = !IsOpen;
            bool isSlam = slam && wasOpen && !IsOpen;
            _activeSpeed = isSlam ? OpenSpeed * 2.4f : OpenSpeed;

            MansionNoiseBus.DoorSound(transform.position, isSlam: isSlam, source: src);
            if (isSlam) return $"Đóng sầm {DoorLabel}! (Gây tiếng động lớn)";
            return IsOpen ? $"Đã mở {DoorLabel}." : $"Đã đóng {DoorLabel}.";
        }

        /// <summary>
        /// Called by DoctorAIController when navigating through an unlocked closed door.
        /// Passes aiActor as source so the Doctor does not alert itself.
        /// </summary>
        public void OpenByAI(GameObject aiActor)
        {
            if (IsLocked || IsOpen) return;
            IsOpen = true;
            _activeSpeed = OpenSpeed * 1.15f;
            MansionNoiseBus.DoorSound(transform.position, isSlam: false, source: aiActor);
        }

        private void SyncNavObstacle()
        {
            if (LockedNavObstacle != null)
                LockedNavObstacle.enabled = IsLocked;
        }
    }
}
