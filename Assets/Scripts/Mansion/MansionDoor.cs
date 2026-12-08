using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Standalone door controller for MansionMap.unity (Yellow = Unlocked, Red = Locked).
    /// Supports key locks, power-gated Emergency Exit, and noise emission for Stealth AI.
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

        public bool IsOpen { get; private set; }
        private Quaternion _closedRot;
        private Quaternion _openRot;
        private Quaternion _closedRotRight;
        private Quaternion _openRotRight;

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
        }

        private void Update()
        {
            if (HingePivot != null)
            {
                Quaternion target = IsOpen ? _openRot : _closedRot;
                HingePivot.localRotation = Quaternion.Slerp(HingePivot.localRotation, target, Time.deltaTime * OpenSpeed);
            }
            if (HingePivotRight != null)
            {
                Quaternion targetR = IsOpen ? _openRotRight : _closedRotRight;
                HingePivotRight.localRotation = Quaternion.Slerp(HingePivotRight.localRotation, targetR, Time.deltaTime * OpenSpeed);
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
            string res = TryInteract(player);
            if (player != null && !string.IsNullOrEmpty(res))
                player.ShowToast(res, 2.6f);
        }

        public string GetPrompt(MansionTestPlayer player)
        {
            bool powerOk = IsPowerSatisfied();
            if (!IsLocked && powerOk)
                return IsOpen ? $"[E] Đóng: {DoorLabel}" : $"[E] Mở: {DoorLabel}";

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

        public string TryInteract(MansionTestPlayer player)
        {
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
                    EmitDoorNoise(player, 6f);
                    if (IsEmergencyExit && MansionGameState.Instance != null)
                    {
                        MansionGameState.Instance.TriggerEscape();
                        return "CỬA THOÁT HIỂM ĐÃ MỞ! Bạn đã thoát khỏi khu nhà Giáo sư!";
                    }
                    return $"Đã mở khóa {DoorLabel} bằng [{GetKeyLabel()}]!";
                }
                return $"{DoorLabel} đang KHÓA! Cần tìm [{GetKeyLabel()}].";
            }

            IsOpen = !IsOpen;
            EmitDoorNoise(player, player != null && player.IsSprinting ? 9f : 3.5f);

            if (IsEmergencyExit && IsOpen && MansionGameState.Instance != null)
            {
                MansionGameState.Instance.TriggerEscape();
                return "CỬA THOÁT HIỂM ĐÃ MỞ! Bạn đã thoát khỏi khu nhà Giáo sư!";
            }

            return IsOpen ? $"Đã mở {DoorLabel}." : $"Đã đóng {DoorLabel}.";
        }

        private void EmitDoorNoise(MansionTestPlayer player, float radius)
        {
            if (MansionGameState.Instance != null)
                MansionGameState.Instance.EmitNoise(transform.position, radius);
        }
    }
}
