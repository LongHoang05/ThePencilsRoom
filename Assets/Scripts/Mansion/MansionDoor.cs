using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Standalone door controller for MansionMap.unity (Yellow = Unlocked, Red = Locked).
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

        public bool IsOpen { get; private set; }
        private Quaternion _closedRot;
        private Quaternion _openRot;

        private void Awake()
        {
            if (HingePivot == null) HingePivot = transform;
            _closedRot = HingePivot.localRotation;
            _openRot = _closedRot * Quaternion.Euler(0f, SwingAngleDeg, 0f);
        }

        private void Update()
        {
            if (HingePivot == null) return;
            Quaternion target = IsOpen ? _openRot : _closedRot;
            HingePivot.localRotation = Quaternion.Slerp(HingePivot.localRotation, target, Time.deltaTime * OpenSpeed);
        }

        public string GetPrompt(MansionTestPlayer player)
        {
            if (!IsLocked)
                return IsOpen ? $"[E] Đóng: {DoorLabel}" : $"[E] Mở: {DoorLabel}";
            if (player != null && !string.IsNullOrEmpty(RequiredKeyId) && player.HasKey(RequiredKeyId))
                return $"[E] Dùng chìa [{RequiredKeyId}] mở khóa: {DoorLabel}";
            string keyTxt = string.IsNullOrEmpty(RequiredKeyId) ? "Chìa khóa" : RequiredKeyId;
            return $"[KHÓA ĐỎ] {DoorLabel} (Cần: {keyTxt})";
        }

        public string TryInteract(MansionTestPlayer player)
        {
            if (IsLocked)
            {
                if (player != null && !string.IsNullOrEmpty(RequiredKeyId) && player.HasKey(RequiredKeyId))
                {
                    IsLocked = false;
                    IsOpen = true;
                    return $"Đã mở khóa {DoorLabel} bằng [{RequiredKeyId}]!";
                }
                string keyTxt = string.IsNullOrEmpty(RequiredKeyId) ? "Chìa khóa" : RequiredKeyId;
                return $"{DoorLabel} đang KHÓA! Cần tìm [{keyTxt}].";
            }

            IsOpen = !IsOpen;
            return IsOpen ? $"Đã mở {DoorLabel}." : $"Đã đóng {DoorLabel}.";
        }
    }
}
