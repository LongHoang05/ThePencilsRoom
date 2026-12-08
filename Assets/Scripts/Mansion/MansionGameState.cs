using System;
using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Tracks Chapter 7 (Professor's House) progression, power state, objectives, and noise events.
    /// Completely isolated to MansionMap.unity so SampleScene.unity is never affected.
    /// </summary>
    public class MansionGameState : MonoBehaviour
    {
        public static MansionGameState Instance { get; private set; }

        public bool PowerRestored { get; private set; }
        public bool HasEscaped { get; private set; }
        public string CurrentObjective { get; private set; } =
            "Khám phá Tầng 1, tìm manh mối của #06 và chìa khóa lên khu vực khóa.";

        /// <summary>
        /// Broadcasts world-space noise (origin, radius) when player sprints or slams a door.
        /// Ready for ProfessorAI (Step 2) to subscribe to.
        /// </summary>
        public event Action<Vector3, float> OnNoiseEmitted;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void EmitNoise(Vector3 position, float radius)
        {
            OnNoiseEmitted?.Invoke(position, radius);
        }

        public void SetPowerRestored()
        {
            if (PowerRestored) return;
            PowerRestored = true;
            RefreshObjective(null);
        }

        public void TriggerEscape()
        {
            HasEscaped = true;
            CurrentObjective = "ĐÃ THOÁT KHỎI KHU NHÀ GIÁO SƯ!";
        }

        public void RefreshObjective(MansionTestPlayer player)
        {
            if (HasEscaped)
            {
                CurrentObjective = "ĐÃ THOÁT KHỎI KHU NHÀ GIÁO SƯ!";
                return;
            }

            bool hasMainKey = player != null && player.HasKey("MainGateKey");
            bool hasLabKey = player != null && player.HasKey("LabKey");
            bool hasDoctorKey = player != null && player.HasKey("DoctorKey");

            if (hasMainKey && PowerRestored)
            {
                CurrentObjective = "Mở CỬA THOÁT HIỂM (Main Exit Gate) ở Đại Sảnh Tầng 1 để trốn thoát!";
            }
            else if (hasMainKey && !PowerRestored)
            {
                CurrentObjective = "Lên Phòng Thí Nghiệm (Tầng 2) gạt cầu dao khôi phục nguồn điện cho cửa thoát hiểm.";
            }
            else if (PowerRestored && !hasMainKey)
            {
                CurrentObjective = "Vào Phòng Giáo Sư (Tầng 2) tìm Chìa khóa Cửa Thoát Hiểm.";
            }
            else if (hasLabKey || hasDoctorKey)
            {
                CurrentObjective = "Lên Tầng 2: khôi phục nguồn điện (Phòng Thí Nghiệm) & tìm Chìa khóa Thoát Hiểm (Phòng Giáo Sư).";
            }
            else
            {
                CurrentObjective = "Khám phá Tầng 1: tìm chìa khóa Thư Viện, Phòng Thí Nghiệm và dấu vết của #06.";
            }
        }
    }
}
