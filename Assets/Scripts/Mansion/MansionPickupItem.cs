using UnityEngine;

namespace ThePencilRoom.Mansion
{
    /// <summary>
    /// Collectible key or access card inside MansionMap.unity.
    /// </summary>
    public class MansionPickupItem : MonoBehaviour, IMansionInteractable
    {
        [Header("Item Info")]
        public string ItemId = "LabKey";
        public string DisplayName = "Chìa khóa Phòng Thí Nghiệm";
        [TextArea(2, 4)]
        public string PickupToast = "";

        [Header("Idle Visual")]
        public bool AnimateHover = true;
        public float SpinSpeed = 55f;
        public float BobAmplitude = 0.03f;
        public float BobSpeed = 2.4f;

        private Vector3 _basePos;

        private void Start()
        {
            _basePos = transform.position;
        }

        private void Update()
        {
            if (!AnimateHover) return;
            transform.Rotate(Vector3.up, SpinSpeed * Time.deltaTime, Space.World);
            float dy = Mathf.Sin(Time.time * BobSpeed) * BobAmplitude;
            transform.position = _basePos + Vector3.up * dy;
        }

        public string GetInteractPrompt(MansionTestPlayer player)
        {
            return $"[E] Nhặt: {DisplayName}";
        }

        public void Interact(MansionTestPlayer player)
        {
            if (player == null) return;
            player.AddKey(ItemId, DisplayName);

            string msg = string.IsNullOrEmpty(PickupToast)
                ? $"Đã nhặt [{DisplayName}]!"
                : PickupToast;
            player.ShowToast(msg, 3.2f);

            if (MansionGameState.Instance != null)
                MansionGameState.Instance.RefreshObjective(player);

            gameObject.SetActive(false);
        }
    }
}
