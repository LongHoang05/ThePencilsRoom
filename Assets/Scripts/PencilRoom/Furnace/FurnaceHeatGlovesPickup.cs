using UnityEngine;

namespace ThePencilRoom
{
    /// <summary>
    /// Interactive station pickup for the thick leather heat-resistant gloves
    /// (unpacked from SM_St2_FurnaceTongsGloves.glb) placed at the corner of the Station 2 prep bench.
    /// Players must wear heat gloves before touching the hot furnace door/latch or inserting/extracting baking trays.
    /// </summary>
    public class FurnaceHeatGlovesPickup : MonoBehaviour
    {
        [SerializeField] private GameObject visualRoot;

        private void Awake()
        {
            if (visualRoot == null)
                visualRoot = gameObject;
        }

        public string GetPromptText(PlayerController player)
        {
            if (player == null) return string.Empty;
            return player.IsWearingHeatGloves
                ? "[E] Đặt lại Bao tay chống nóng"
                : "[E] Đeo Bao tay chống nóng";
        }

        public void Interact(PlayerController player)
        {
            if (player == null) return;
            bool equip = !player.IsWearingHeatGloves;
            player.SetWearingHeatGloves(equip);
            SetWorldVisualVisible(!equip);

            PencilRoomAudio.Instance?.PlayWoodBump(0.55f);
            if (equip)
                UIManager.GetOrCreate().ShowNotification("Đã đeo Bao tay chống nóng — an toàn thao tác cửa lò & khay chì nóng.", ToastType.Success);
            else
                UIManager.GetOrCreate().ShowNotification("Đã tháo Bao tay chống nóng đặt lại lên bàn.", ToastType.Info);
        }

        public void SetWorldVisualVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<Renderer>(true))
                r.enabled = visible;
        }
    }
}
